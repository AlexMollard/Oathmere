"""Local Oathmere process owner; standard library only, no installs or cloud actions."""
from __future__ import annotations

import argparse
import ctypes
import functools
import hashlib
import hmac
import http.server
import ipaddress
import io
import json
import os
import re
from pathlib import Path
import secrets
import shutil
import signal
import socket
import subprocess
import sys
import tempfile
import threading
import time
import urllib.error
import urllib.request
import urllib.parse

REPOSITORY = Path(__file__).resolve().parents[1]
PROJECT = REPOSITORY / "game"
ENGINE = REPOSITORY / "engine/AetherCore"
ENGINE_PRESET = "vs2026-msvc" if os.name == "nt" else "linux-clang"
SERVER_PRESET = "server-win" if os.name == "nt" else "server-linux"


def oathmere_shell_source(source):
    """Adapt only the served wrapper; preserve export bytes and runtime scripts.

    The downloadable standalone engine ZIP deliberately retains its generic shell.
    This theme belongs to Oathmere's self-hosted response, not the engine template.
    """
    html = source.decode("utf-8")
    if 'id="canvas"' not in html or 'id="oathmere-host-theme"' in html or "</head>" not in html:
        return source
    # All changes precede the runtime scripts. IDs, event wiring, loading/error
    # nodes, accessibility attributes and technical disclosure remain intact.
    markup, separator, scripts = html.partition("<script")
    markup = re.sub(r"<title>[^<]*</title>", "<title>Oathmere · Willowmere</title>", markup, count=1)
    markup = re.sub(r'(<div class="brand">.*?</div>)',
                    lambda match: match.group(0).replace("AetherCore</div>", "Oathmere</div>"),
                    markup, count=1, flags=re.DOTALL)
    markup = markup.replace("AetherCore · Browser player", "Willowmere")
    markup = re.sub(r'(<p\b[^>]*\bid="instructions"[^>]*>.*?</p>)',
                    lambda match: '<details class="oathmere-controls"><summary>Controls &amp; help</summary>' + match.group(0) + '</details>',
                    markup, count=1, flags=re.DOTALL)
    markup = markup.replace('<pre id="diagnostics">', '<p class="oathmere-attribution">Powered by AetherCore</p><pre id="diagnostics">', 1)
    css = (REPOSITORY / "tools/web/oathmere-shell.css").read_text(encoding="utf-8")
    markup = markup.replace("</head>", '<style id="oathmere-host-theme">\n' + css + "\n</style>\n</head>", 1)
    return (markup + separator + scripts).encode("utf-8")


def public_urls(web, gateway, allow_lan):
    if not web and not gateway:
        return None
    if not web or not gateway:
        raise ValueError("--public-web-url and --public-gateway-url must be supplied together")

    def normalize(value, scheme, paths):
        if not value.isascii() or "?" in value or "#" in value or any(character.isspace() or ord(character) < 32 for character in value):
            raise ValueError("Public URLs must be ASCII without whitespace or control characters")
        parsed = urllib.parse.urlsplit(value)
        if parsed.scheme != scheme or not parsed.hostname or parsed.username is not None or parsed.password is not None or parsed.query or parsed.fragment or parsed.path not in paths:
            raise ValueError("Public Web URL must be an HTTPS origin; public gateway URL must be WSS ending in /net, without credentials/query/fragment")
        hostname = parsed.hostname.lower()
        try:
            address = ipaddress.ip_address(hostname)
            loopback = address.is_loopback
            hostname = f"[{hostname}]" if address.version == 6 else hostname
        except ValueError:
            if not re.fullmatch(r"[a-z0-9](?:[a-z0-9.-]*[a-z0-9])?", hostname) or any(not label or len(label) > 63 or label.startswith("-") or label.endswith("-") for label in hostname.split(".")):
                raise ValueError("Public URL hostname is invalid")
            loopback = hostname == "localhost"
        if not loopback and not allow_lan:
            raise ValueError("Non-loopback public URLs require explicit --allow-lan")
        if parsed.netloc.endswith(":"):
            raise ValueError("Public URL port must not be empty")
        port = parsed.port
        if port == 0:
            raise ValueError("Public URL port must be 1..65535")
        authority = hostname + (f":{port}" if port and port != 443 else "")
        return f"{scheme}://{authority}"

    web_origin = normalize(web, "https", ("", "/"))
    gateway_origin = normalize(gateway, "wss", ("/net",))
    return web_origin + "/", gateway_origin + "/net", web_origin


def process_identity(pid):
    """A PID alone is insufficient: include the OS process creation identity."""
    try:
        if os.name == "nt":
            from ctypes import wintypes
            kernel = ctypes.WinDLL("kernel32", use_last_error=True)
            kernel.OpenProcess.argtypes = (wintypes.DWORD, wintypes.BOOL, wintypes.DWORD)
            kernel.OpenProcess.restype = wintypes.HANDLE
            kernel.GetProcessTimes.argtypes = (wintypes.HANDLE,) + (ctypes.POINTER(wintypes.FILETIME),) * 4
            kernel.CloseHandle.argtypes = (wintypes.HANDLE,)
            handle = kernel.OpenProcess(0x1000, False, int(pid))
            if not handle:
                return None
            try:
                creation, exit_time, kernel_time, user_time = (wintypes.FILETIME() for _ in range(4))
                if not kernel.GetProcessTimes(handle, creation, exit_time, kernel_time, user_time):
                    return None
                return str((creation.dwHighDateTime << 32) | creation.dwLowDateTime)
            finally:
                kernel.CloseHandle(handle)
        stat = Path(f"/proc/{int(pid)}/stat").read_text()
        return stat[stat.rfind(")") + 2:].split()[19]
    except (OSError, ValueError, IndexError):
        return None


def matches_process(record):
    birth = process_identity(record.get("pid", 0))
    return bool(birth and hmac.compare_digest(birth, str(record.get("birth", ""))))


def validate_private_paths(web_root, private_paths):
    web_root = Path(web_root).resolve()
    for private in private_paths:
        private = Path(private).resolve()
        if private == web_root or private.is_relative_to(web_root) or web_root.is_relative_to(private):
            raise ValueError(f"Private state/data/log directories must not overlap the published Web root: {private}")


class StaticHandler(http.server.SimpleHTTPRequestHandler):
    extensions_map = {**http.server.SimpleHTTPRequestHandler.extensions_map,
                      ".wasm": "application/wasm", ".js": "text/javascript", ".mjs": "text/javascript",
                      ".json": "application/json", ".data": "application/octet-stream"}

    def __init__(self, *args, project_source=None, **kwargs):
        self.project_source = project_source
        super().__init__(*args, **kwargs)

    def end_headers(self):
        self.send_header("Cross-Origin-Opener-Policy", "same-origin")
        self.send_header("Cross-Origin-Embedder-Policy", "require-corp")
        self.send_header("Cache-Control", "no-cache")
        super().end_headers()

    def send_head(self):
        if urllib.parse.urlsplit(self.path).path == "/project.js" and self.project_source is not None:
            self.send_response(200)
            self.send_header("Content-Type", "text/javascript; charset=utf-8")
            self.send_header("Content-Length", str(len(self.project_source)))
            self.end_headers()
            return io.BytesIO(self.project_source)
        resolved = Path(self.translate_path(self.path)).resolve()
        root = Path(self.directory).resolve()
        if not resolved.is_relative_to(root):
            self.send_error(403, "Path leaves the published root")
            return None
        index = (root / "index.html").resolve()
        if (resolved == root or resolved == index) and index.is_file():
            if not index.is_relative_to(root):
                self.send_error(403, "Path leaves the published root")
                return None
            source = oathmere_shell_source(index.read_bytes())
            self.send_response(200)
            self.send_header("Content-Type", "text/html; charset=utf-8")
            self.send_header("Content-Length", str(len(source)))
            self.send_header("Last-Modified", self.date_time_string(index.stat().st_mtime))
            self.end_headers()
            return io.BytesIO(source)
        return super().send_head()

    def list_directory(self, path):
        self.send_error(403, "Directory listing is disabled")
        return None


def runtime_project_source(web_root, gateway_url, token, server_port):
    path = Path(web_root) / "project.js"
    if not path.is_file() or path.stat().st_size > 256 * 1024:
        raise ValueError("Published project.js is missing or oversized")
    source = path.read_text(encoding="utf-8").strip()
    prefix = "globalThis.aetherProject="
    if not source.startswith(prefix) or not source.endswith(";"):
        raise ValueError("Published project.js must use the engine's JSON assignment format")
    config = json.loads(source[len(prefix):-1])
    if config.get("schemaVersion") != 1 or not isinstance(config.get("network"), dict):
        raise ValueError("Published Oathmere export lacks its versioned network configuration")
    config["network"].update(gatewayUrl=gateway_url, authToken=token, targetAlias="oathmere", serverPort=server_port)
    return (prefix + json.dumps(config, ensure_ascii=True) + ";\n").encode("utf-8")


RECEIPT_IO_ATTEMPTS = 10


def receipt_io(operation):
    # Windows can briefly deny opening/replacing a receipt while another process
    # reads it or its replaced directory entry is pending deletion. Retry only
    # that sharing/permission failure, for at most 775ms; real denial still fails.
    for attempt in range(RECEIPT_IO_ATTEMPTS):
        try:
            return operation()
        except PermissionError:
            if attempt == RECEIPT_IO_ATTEMPTS-1:
                raise
            time.sleep(min(.025 * 2**attempt, .1))


def read_runtime_record(path):
    try:
        source = receipt_io(lambda: path.read_text(encoding="utf-8"))
    except FileNotFoundError:
        return None
    return json.loads(source)


def atomic_json(path, value):
    # Each writer owns a same-filesystem staging file; no caller can truncate or
    # replace a second writer's staged receipt. Only complete, fsynced JSON wins.
    fd, name = tempfile.mkstemp(prefix=f".{path.name}.{os.getpid()}.", suffix=".tmp", dir=path.parent)
    temporary = Path(name)
    try:
        with os.fdopen(fd, "w", encoding="utf-8") as file:
            json.dump(value, file, indent=2)
            file.flush()
            os.fsync(file.fileno())
        receipt_io(lambda: os.replace(temporary, path))
    finally:
        temporary.unlink(missing_ok=True)


def private_directory(path):
    path.mkdir(parents=True, exist_ok=True)
    if os.name != "nt":
        path.chmod(0o700)


def endpoint_free(host, port, kind):
    with socket.socket(socket.AF_INET, kind) as test:
        if os.name == "nt":
            test.setsockopt(socket.SOL_SOCKET, socket.SO_EXCLUSIVEADDRUSE, 1)
        test.bind((host, port))


def options(parser):
    parser.add_argument("--web-root", default=str(PROJECT / "Builds/Web/Oathmere"))
    parser.add_argument("--world", dest="world_file", default=str(PROJECT / "assets/world/world.json"), help="Frozen authored world input; persistent saves remain under --data-dir")
    parser.add_argument("--engine-dir", default=str(ENGINE))
    parser.add_argument("--engine-build", "--build-root", dest="engine_build", default="")
    parser.add_argument("--server-build", default=str(REPOSITORY / "out" / SERVER_PRESET))
    parser.add_argument("--config", "--configuration", default="Release", help="Server configuration")
    parser.add_argument("--gateway-config", default="Debug", help="Engine gateway configuration")
    parser.add_argument("--server", default="")
    parser.add_argument("--gateway", default="")
    parser.add_argument("--data-dir", default=str(REPOSITORY / ".temp/oathmere-host/data"))
    parser.add_argument("--state-dir", default=str(REPOSITORY / ".temp/oathmere-host/runtime"))
    parser.add_argument("--log-dir", default=str(REPOSITORY / "logs/oathmere/selfhost"))
    parser.add_argument("--bind", default="127.0.0.1")
    parser.add_argument("--public-host", default="")
    parser.add_argument("--public-web-url", default="")
    parser.add_argument("--public-gateway-url", default="")
    parser.add_argument("--allow-lan", action="store_true")
    parser.add_argument("--origins", default="")
    parser.add_argument("--gateway-token", default="oathmere-local")
    parser.add_argument("--server-port", type=int, default=27056)
    parser.add_argument("--max-peers", type=int, default=64, help="Dedicated server ENet admission limit (1..128)")
    parser.add_argument("--gateway-port", type=int, default=8789)
    parser.add_argument("--web-port", type=int, default=18991)


def resolved_options(args):
    if not 1 <= args.max_peers <= 128:
        raise ValueError("Peer limit must be 1..128")
    for name in ("web_root", "engine_dir", "server_build", "data_dir", "state_dir", "log_dir"):
        setattr(args, name, Path(getattr(args, name)).resolve())
    args.world_file = Path(args.world_file).resolve()
    if not args.world_file.is_file():
        raise ValueError(f"Authored world input is missing: {args.world_file}")
    args.world_sha256 = hashlib.sha256(args.world_file.read_bytes()).hexdigest()
    args.engine_build = Path(args.engine_build).resolve() if args.engine_build else args.engine_dir / "build" / ENGINE_PRESET
    validate_private_paths(args.web_root, [args.data_dir, args.state_dir, args.log_dir])
    if not (args.web_root / "index.html").is_file():
        raise ValueError(f"Publish the Web client first; index.html is missing from {args.web_root}. Use --web-root for an existing export.")
    tls_urls = public_urls(args.public_web_url, args.public_gateway_url, args.allow_lan)
    bind_address = ipaddress.ip_address(args.bind)
    if bind_address.version != 4:
        raise ValueError("This ENet host recipe requires an IPv4 bind address")
    if not bind_address.is_loopback and not args.allow_lan:
        raise ValueError("A non-loopback --bind requires explicit --allow-lan")
    if not bind_address.is_loopback and not args.public_host and tls_urls is None:
        raise ValueError("LAN hosting requires --public-host with the host's reachable LAN IP/name")
    for port in (args.server_port, args.gateway_port, args.web_port):
        if not 1 <= port <= 65535:
            raise ValueError("Ports must be between 1 and 65535")
    if args.gateway_port == args.web_port:
        raise ValueError("Gateway and Web TCP ports must differ")
    executable = "OathmereServer.exe" if os.name == "nt" else "OathmereServer"
    candidates = [args.server_build / "server" / args.config / executable,
                  args.server_build / "server" / executable,
                  args.server_build / args.config / executable,
                  args.server_build / executable]
    args.server = Path(args.server).resolve() if args.server else next((p for p in candidates if p.is_file()), candidates[0])
    gateway_candidates = [args.engine_build / "tools/net-gateway" / args.gateway_config / "managed/NetGateway.dll",
                          args.engine_build / "tools/net-gateway/managed/NetGateway.dll"]
    args.gateway = Path(args.gateway).resolve() if args.gateway else next((p for p in gateway_candidates if p.is_file()), gateway_candidates[0])
    if not args.server.is_file():
        raise ValueError(f"Dedicated server is not built: {args.server}; use --server or build OathmereServer")
    if not args.gateway.is_file():
        raise ValueError(f"Gateway is not built: {args.gateway}; use --gateway or build NetGateway")
    native = "aether_net_gateway.dll" if os.name == "nt" else "libaether_net_gateway.so"
    if not (args.gateway.parent / native).is_file():
        raise ValueError(f"Gateway native ENet library is missing: {args.gateway.parent / native}")
    if not shutil.which("dotnet"):
        raise ValueError("dotnet is required to run the already-built NetGateway; nothing will be installed")
    if not args.gateway_token:
        raise ValueError("Gateway admission token must be nonempty")
    local_host = "127.0.0.1" if args.bind == "0.0.0.0" else args.bind
    public_host = args.public_host or local_host
    args.public_web_url = tls_urls[0] if tls_urls else f"http://{public_host}:{args.web_port}/"
    args.public_gateway_url = tls_urls[1] if tls_urls else f"ws://{public_host}:{args.gateway_port}/net"
    public_origin = tls_urls[2] if tls_urls else f"http://{public_host}:{args.web_port}"
    args.allowed_origins = args.origins or ",".join(dict.fromkeys([public_origin, f"http://127.0.0.1:{args.web_port}", f"http://localhost:{args.web_port}"]))
    if public_origin not in [origin.strip() for origin in args.allowed_origins.split(",")]:
        raise ValueError("Explicit --origins must include the advertised public Web origin")
    args.project_source = runtime_project_source(args.web_root, args.public_gateway_url, args.gateway_token, args.server_port)
    return args


def child_record(name, process, command):
    return {"name": name, "pid": process.pid, "birth": process_identity(process.pid), "command": command}


def world_command(args, stop_file):
    return [str(args.server), "--world", str(args.world_file),
            "--data-dir", str(args.data_dir), "--port", str(args.server_port),
            "--stop-file", str(stop_file), "--bind", args.bind,
            "--max-peers", str(args.max_peers)]


def supervise(args):
    args = resolved_options(args)
    private_directory(args.state_dir)
    private_directory(args.data_dir)
    args.log_dir.mkdir(parents=True, exist_ok=True)
    lock = args.state_dir / "owner.lock"
    if lock.exists():
        previous = json.loads(lock.read_text())
        if matches_process(previous):
            raise ValueError("This Oathmere host is already running")
        lock.unlink()
    fd = os.open(lock, os.O_CREAT | os.O_EXCL | os.O_WRONLY, 0o600)
    with os.fdopen(fd, "w") as file:
        json.dump({"pid": os.getpid(), "birth": process_identity(os.getpid())}, file)
    state_path = args.state_dir / "runtime.json"
    stop_file = args.state_dir / ("stop-" + secrets.token_hex(12))
    stop_event = threading.Event()
    token = secrets.token_hex(32)
    children, streams, servers = [], [], []
    record = {"pid": os.getpid(), "birth": process_identity(os.getpid()), "ready": False,
              "children": [], "stopToken": token, "stopFile": str(stop_file)}

    class ControlHandler(http.server.BaseHTTPRequestHandler):
        def do_POST(self):
            if self.path != "/stop" or not hmac.compare_digest(self.headers.get("Authorization", ""), "Bearer " + token):
                self.send_error(403)
                return
            self.send_response(200)
            self.end_headers()
            self.wfile.write(b'{"stopping":true}')
            stop_event.set()

        def log_message(self, format, *values):
            pass

    def launch(name, command, environment=None):
        log = (args.log_dir / (name + ".log")).open("wb", buffering=0)
        streams.append(log)
        creationflags = subprocess.CREATE_NO_WINDOW if os.name == "nt" else 0
        process = subprocess.Popen(command, cwd=REPOSITORY, stdin=subprocess.DEVNULL,
                                   stdout=log, stderr=subprocess.STDOUT, env=environment,
                                   creationflags=creationflags)
        children.append((name, process))
        record["children"].append(child_record(name, process, command))
        atomic_json(state_path, record)
        return process

    try:
        endpoint_free(args.bind, args.server_port, socket.SOCK_DGRAM)
        endpoint_free(args.bind, args.gateway_port, socket.SOCK_STREAM)
        endpoint_free(args.bind, args.web_port, socket.SOCK_STREAM)
        control = http.server.ThreadingHTTPServer(("127.0.0.1", 0), ControlHandler)
        record["controlPort"] = control.server_address[1]
        servers.append(control)
        threading.Thread(target=control.serve_forever, daemon=True).start()
        game = launch("world", world_command(args, stop_file))
        local_host = "127.0.0.1" if args.bind == "0.0.0.0" else args.bind
        public_host = args.public_host or local_host
        environment = {key: value for key, value in os.environ.items() if not key.startswith("Gateway__")}
        environment.update({"Gateway__Token": args.gateway_token, "Gateway__Origins": args.allowed_origins,
                            "Gateway__Listen": f"http://{args.bind}:{args.gateway_port}",
                            "Gateway__AllowPublic": str(args.allow_lan).lower(),
                            "Gateway__Targets__oathmere__Host": local_host,
                            "Gateway__Targets__oathmere__Port": str(args.server_port)})
        gateway = launch("gateway", [shutil.which("dotnet"), str(args.gateway)], environment)
        handler = functools.partial(StaticHandler, directory=str(args.web_root), project_source=args.project_source)
        web = http.server.ThreadingHTTPServer((args.bind, args.web_port), handler)
        servers.append(web)
        threading.Thread(target=web.serve_forever, daemon=True).start()
        deadline = time.monotonic() + 15
        while True:
            if game.poll() is not None or gateway.poll() is not None:
                raise RuntimeError(f"A child exited during startup; inspect {args.log_dir}")
            world_started = b"Oathmere listening on " in (args.log_dir / "world.log").read_bytes()[-8192:]
            try:
                with socket.create_connection((local_host, args.gateway_port), timeout=.25):
                    gateway_ready = True
            except OSError:
                gateway_ready = False
            if world_started and gateway_ready:
                break
            if time.monotonic() > deadline:
                raise RuntimeError("Timed out waiting for world/gateway readiness")
            time.sleep(.1)
        record.update({"ready": True, "webUrl": args.public_web_url, "gatewayUrl": args.public_gateway_url,
                       "nativeHost": public_host, "nativePort": args.server_port,
                       "worldFile": str(args.world_file), "worldSha256": args.world_sha256,
                       "webRoot": str(args.web_root), "dataDirectory": str(args.data_dir), "logDirectory": str(args.log_dir)})
        atomic_json(state_path, record)
        for sig in (signal.SIGTERM, signal.SIGINT):
            signal.signal(sig, lambda *_: stop_event.set())
        while not stop_event.wait(.25):
            for name, child in children:
                if child.poll() is not None:
                    raise RuntimeError(f"{name} exited unexpectedly with {child.returncode}; stopping the owned host")
    finally:
        stop_file.touch()
        for name, child in children:
            if name == "world" and child.poll() is None:
                try:
                    child.wait(timeout=10)
                except subprocess.TimeoutExpired:
                    print("World did not acknowledge graceful stop within ten seconds", flush=True)
        for name, child in reversed(children):
            if child.poll() is None:
                child.terminate()
                try:
                    child.wait(timeout=5)
                except subprocess.TimeoutExpired:
                    child.kill()
                    child.wait()
        for server in servers:
            server.shutdown()
            server.server_close()
        for stream in streams:
            stream.close()
        stop_file.unlink(missing_ok=True)
        state_path.unlink(missing_ok=True)
        lock.unlink(missing_ok=True)


def start(args, argv):
    args = resolved_options(args)
    private_directory(args.state_dir)
    args.log_dir.mkdir(parents=True, exist_ok=True)
    state_path = args.state_dir / "runtime.json"
    previous = read_runtime_record(state_path)
    if previous is not None:
        if matches_process(previous):
            raise ValueError("This host is already running; use stop before changing its configuration")
    logfile = (args.log_dir / "supervisor.log").open("ab", buffering=0)
    flags = subprocess.CREATE_NO_WINDOW | subprocess.DETACHED_PROCESS if os.name == "nt" else 0
    process = subprocess.Popen([sys.executable, str(Path(__file__).resolve()), "_serve", *argv],
                               stdin=subprocess.DEVNULL, stdout=logfile, stderr=subprocess.STDOUT,
                               cwd=REPOSITORY, creationflags=flags, start_new_session=os.name != "nt")
    logfile.close()
    deadline = time.monotonic() + 20
    while time.monotonic() < deadline:
        if process.poll() is not None:
            raise RuntimeError(f"Host startup failed; inspect {args.log_dir / 'supervisor.log'}")
        state = read_runtime_record(state_path)
        if state is not None:
            if state.get("ready") and state.get("pid") == process.pid and matches_process(state):
                print(json.dumps({key: state[key] for key in ("webUrl", "gatewayUrl", "nativeHost", "nativePort", "webRoot", "worldFile", "worldSha256", "dataDirectory", "logDirectory")}, indent=2))
                return
        time.sleep(.1)
    raise RuntimeError("Host startup timed out; inspect its logs and use stop to clean up")


def stop(args):
    state_path = Path(args.state_dir).resolve() / "runtime.json"
    state = read_runtime_record(state_path)
    if state is None:
        print("Oathmere host is already stopped")
        return
    if not matches_process(state):
        raise RuntimeError("Recorded supervisor identity is stale; no process was signalled. Inspect the private runtime record.")
    request = urllib.request.Request(f"http://127.0.0.1:{int(state['controlPort'])}/stop", data=b"",
                                     headers={"Authorization": "Bearer " + state["stopToken"]}, method="POST")
    with urllib.request.urlopen(request, timeout=3) as response:
        if response.status != 200:
            raise RuntimeError("Owned supervisor refused stop")
    deadline = time.monotonic() + 20
    while matches_process(state) and time.monotonic() < deadline:
        time.sleep(.1)
    if state_path.exists():
        raise RuntimeError("Supervisor has not finished stopping; inspect its log. No unrelated process was signalled.")
    print("Stopped the owned Oathmere world, gateway and Web server")


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    subparsers = parser.add_subparsers(dest="action", required=True)
    for action in ("start", "_serve"):
        options(subparsers.add_parser(action))
    stop_parser = subparsers.add_parser("stop")
    stop_parser.add_argument("--state-dir", default=str(REPOSITORY / ".temp/oathmere-host/runtime"))
    args = parser.parse_args()
    try:
        if args.action == "start":
            start(args, sys.argv[2:])
        elif args.action == "_serve":
            supervise(args)
        else:
            stop(args)
        return 0
    except (OSError, ValueError, RuntimeError, urllib.error.URLError) as error:
        print(f"Oathmere hosting failed: {error}", file=sys.stderr)
        return 1


if __name__ == "__main__":
    raise SystemExit(main())
