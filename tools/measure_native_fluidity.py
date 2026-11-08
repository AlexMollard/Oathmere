"""Measure an owned, hidden Windows package using existing native timing hooks.

FrameReport is unclamped producer wall cadence. Optional PresentMon records real
ETW presentation events for this PID. Neither hidden-window measurement proves
visible display cadence. No executable, package data, or live host is modified.
"""
from pathlib import Path
import argparse
import csv
import ctypes
from ctypes import wintypes
import hashlib
import json
import math
import os
import re
import subprocess
import sys
import time

import host_world


def inventory(directory):
    result = {}
    for path in directory.rglob('*'):
        if path.is_file():
            digest = hashlib.sha256()
            with path.open('rb') as source:
                for block in iter(lambda: source.read(1024*1024), b''):
                    digest.update(block)
            result[path.relative_to(directory).as_posix()] = digest.hexdigest()
    return result


def statistics(values):
    ordered = sorted(values)
    def at(fraction):
        return ordered[min(len(ordered)-1, math.floor((len(ordered)-1)*fraction+.5))]
    longest = current = 0
    for value in values:
        current = current+1 if value > 100 else 0
        longest = max(longest, current)
    return {'frames': len(values), 'averageMs': sum(values)/len(values), 'medianMs': at(.5), 'p95Ms': at(.95), 'p99Ms': at(.99), 'maxMs': max(values), 'over100ms': sum(v > 100 for v in values), 'longestConsecutiveOver100ms': longest}


def owned_window(process, birth):
    assert process.poll() is None and host_world.process_identity(process.pid) == birth, 'Owned process identity changed'
    user = ctypes.WinDLL('user32', use_last_error=True)
    callback_type = ctypes.WINFUNCTYPE(wintypes.BOOL, wintypes.HWND, wintypes.LPARAM)
    user.GetWindowThreadProcessId.argtypes = [wintypes.HWND, ctypes.POINTER(wintypes.DWORD)]
    user.GetClassNameW.argtypes = [wintypes.HWND, wintypes.LPWSTR, ctypes.c_int]
    user.GetClientRect.argtypes = [wintypes.HWND, ctypes.POINTER(wintypes.RECT)]
    user.IsWindowVisible.argtypes = [wintypes.HWND]
    found = []
    @callback_type
    def visitor(hwnd, _):
        pid = wintypes.DWORD()
        user.GetWindowThreadProcessId(hwnd, ctypes.byref(pid))
        if pid.value == process.pid:
            name = ctypes.create_unicode_buffer(256)
            user.GetClassNameW(hwnd, name, 256)
            if name.value == 'GLFW30':
                found.append(hwnd)
        return True
    user.EnumWindows(visitor, 0)
    assert len(found) == 1, ('Owned hidden GLFW window', len(found))
    rect = wintypes.RECT()
    assert user.GetClientRect(found[0], ctypes.byref(rect))
    assert not user.IsWindowVisible(found[0]), 'Measurement may not expose a visible user window'
    return user, found[0], [rect.right-rect.left, rect.bottom-rect.top]


def close_owned(process, birth):
    if process.poll() is not None:
        return
    user, hwnd, _ = owned_window(process, birth)
    user.PostMessageW.argtypes = [wintypes.HWND, wintypes.UINT, wintypes.WPARAM, wintypes.LPARAM]
    assert user.PostMessageW(hwnd, 0x0010, 0, 0), 'WM_CLOSE failed for owned window'
    process.wait(timeout=30)


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('--bundle', type=Path, default=Path(__file__).resolve().parents[1]/'game/Builds/Windows/Oathmere')
    parser.add_argument('--report-dir', type=Path, default=Path(__file__).resolve().parents[1]/'logs/oathmere/polish-loop/native-baseline')
    parser.add_argument('--presentmon', type=Path)
    parser.add_argument('--seconds', type=int, default=30)
    parser.add_argument('--warmup', type=int, default=6)
    args = parser.parse_args()
    assert os.name == 'nt' and args.seconds >= 10 and args.warmup >= 6
    bundle, output = args.bundle.resolve(), args.report_dir.resolve()
    output.mkdir(parents=True, exist_ok=True)
    run = output/('private-runtime-'+str(time.time_ns()))
    run.mkdir()
    (run/'UserSettings.toml').write_text('[window]\nwidth=1280\nheight=720\nmode="windowed"\n', encoding='utf-8')
    before = inventory(bundle)
    environment = {k:v for k,v in os.environ.items() if not k.startswith(('AETHER_', 'AETHERCORE_', 'DOTNET_'))}
    environment.update(AETHER_USER_DATA_DIR=str(run), AETHER_AGENT_SESSION='1', AETHER_AGENT_NAME='oathmere-native-fluidity', AETHER_AGENT_BACKGROUND='1', AETHER_CONTROL_PORT='off', AETHER_FRAME_REPORT='2', AETHER_SCREENSHOT=str(output/'native-1280x720.png'), AETHER_SCREENSHOT_FRAME='200', DOTNET_ROOT=str(bundle/'dotnet'), DOTNET_MULTILEVEL_LOOKUP='0')
    windows = os.environ.get('SystemRoot', r'C:\Windows')
    environment['PATH']=str(bundle)+';'+windows+'/System32;'+windows
    report = {'status': 'failed', 'scope': 'Hidden shipped Vulkan runtime; unclamped producer wall cadence and optional PID-filtered ETW present cadence, not visible-display FPS.', 'bundle': str(bundle), 'resolution': [1280,720], 'warmupSeconds': args.warmup, 'requestedMeasurementSeconds': args.seconds, 'reportWindows': []}
    process = None
    try:
        with (run/'stdout.log').open('wb') as stdout:
            process = subprocess.Popen([str(bundle/'AetherGame.exe')], cwd=bundle, env=environment, stdin=subprocess.DEVNULL, stdout=stdout, stderr=subprocess.STDOUT, creationflags=subprocess.CREATE_NO_WINDOW)
        birth = host_world.process_identity(process.pid)
        assert birth
        report['process']={'pid':process.pid, 'birth':birth}
        log=run/'logs/AetherGame.log'
        deadline=time.monotonic()+60
        while time.monotonic()<deadline:
            assert process.poll() is None, 'Runtime exited before readiness'
            if log.exists() and "Startup scene 'Willowmere' loaded" in log.read_text(errors='replace'):
                break
            time.sleep(.1)
        else:
            raise RuntimeError('Startup scene readiness timed out')
        _, _, client_size=owned_window(process,birth)
        assert client_size == [1280,720], ('Actual client render dimensions',client_size)
        report['actualClientSize']=client_size
        ready=time.monotonic()
        while time.monotonic()-ready < args.warmup:
            assert process.poll() is None
            time.sleep(.1)
        presentmon=None
        if args.presentmon:
            csv_path=output/'presentmon.csv'
            command=[str(args.presentmon.resolve()),'--process_id',str(process.pid),'--timed',str(args.seconds),'--terminate_after_timed','--no_console_stats','--session_name','OathmereNativeQA'+str(process.pid),'--output_file',str(csv_path),'--v1_metrics']
            with (output/'presentmon.log').open('wb') as capture_log:
                presentmon=subprocess.Popen(command,stdin=subprocess.DEVNULL,stdout=capture_log,stderr=subprocess.STDOUT,creationflags=subprocess.CREATE_NO_WINDOW)
            report['presentmonCommand']=command
        pattern=re.compile(r'FrameReport n=(\d+) avg=([\d.]+) median=([\d.]+) p95=([\d.]+) p99=([\d.]+) max=([\d.]+)')
        seen=set()
        end=time.monotonic()+args.seconds+2
        while time.monotonic()<end:
            assert process.poll() is None
            elapsed=time.monotonic()-ready
            for line in log.read_text(errors='replace').splitlines():
                if line in seen or 'FrameReport n=' not in line:
                    continue
                seen.add(line)
                match=pattern.search(line)
                if not match:
                    continue
                n=int(match[1]);avg=float(match[2])
                # Rolling600 windows overlap. Keep each as a separate sample;
                # never pool window quantiles or include initial asset warmup.
                if elapsed-args.warmup < n*avg/1000+2:
                    continue
                report['reportWindows'].append({'observedAfterReadySeconds':elapsed,'n':n,'averageMs':avg,'medianMs':float(match[3]),'p95Ms':float(match[4]),'p99Ms':float(match[5]),'maxMs':float(match[6]),'engineLine':line})
            time.sleep(.2)
        if presentmon:
            presentmon.wait(timeout=15)
            report['presentmonExitCode']=presentmon.returncode
            report['presentmonCaptureStatus']='Trace completed without recorded frame events; no present/display cadence proven'
            if csv_path.exists():
                rows=list(csv.DictReader(csv_path.open(encoding='utf-8-sig',newline='')))
                chains={}
                for row in rows:
                    if str(row.get('ProcessID')) != str(process.pid):
                        continue
                    chains.setdefault(row.get('SwapChainAddress','unknown'),[]).append(row)
                if chains:
                    chain,frames=max(chains.items(),key=lambda pair:len(pair[1]))
                    values=[float(row['MsBetweenPresents']) for row in frames if row.get('MsBetweenPresents') and float(row['MsBetweenPresents'])>0]
                    if values:
                        report['etwPresentCadence']={**statistics(values),'swapChain':chain,'runtime':frames[0].get('Runtime'),'scope':'Real Vulkan/DXGK presents for owned PID; hidden window, so not displayed-frame cadence.'}
                        report['presentmonCaptureStatus']='PID-filtered presentation events captured'
        windows=report['reportWindows']
        assert windows and all(w['n']>=300 for w in windows), 'Insufficient warmed native frame samples'
        report['producerCriteriaPassed']=all(w['medianMs']<=18.5 and w['p95Ms']<=25 and w['p99Ms']<=50 and w['maxMs']<=100 for w in windows)
        report['producerSummary']={'windows':len(windows),'framesPerRollingWindow':min(w['n'] for w in windows),'worstMedianMs':max(w['medianMs'] for w in windows),'worstP95Ms':max(w['p95Ms'] for w in windows),'worstP99Ms':max(w['p99Ms'] for w in windows),'worstMaxMs':max(w['maxMs'] for w in windows)}
        report['limitation']='Hidden/focus=0 window: these are producer/GPU-backpressure measurements, not a proof of visible display cadence.'
        report['displayCriteriaProven']=False
        close_owned(process,birth)
        assert process.returncode==0, process.returncode
        assert 'Application shutdown complete.' in log.read_text(errors='replace')
        report['exitCode']=process.returncode
        report['bundleUnchanged']=inventory(bundle)==before
        assert report['bundleUnchanged']
        report['status']='measured'
    except Exception as error:
        report['error']=repr(error)
        if process and process.poll() is None:
            try:
                close_owned(process,birth)
            except Exception as cleanup_error:
                report['cleanupError']=repr(cleanup_error)
                report['ownedProcessMayRemain']=report.get('process')
    finally:
        (output/'native-fluidity.json').write_text(json.dumps(report,indent=2),encoding='utf-8')
    print(json.dumps(report,indent=2))
    return 0 if report['status']=='measured' else 1


if __name__=='__main__':
    raise SystemExit(main())
