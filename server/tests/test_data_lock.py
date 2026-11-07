"""Real-process ownership checks for the authoritative save directory."""
import argparse
import json
import os
from pathlib import Path
import socket
import subprocess
import tempfile
import time
import unittest

parser = argparse.ArgumentParser()
parser.add_argument("--server", required=True)
parser.add_argument("--probe", required=True)
parser.add_argument("--world", required=True)
args, unittest_args = parser.parse_known_args()


def udp_port():
    with socket.socket(socket.AF_INET, socket.SOCK_DGRAM) as endpoint:
        endpoint.bind(("127.0.0.1", 0))
        return endpoint.getsockname()[1]


class DataOwnership(unittest.TestCase):
    def directory(self, prefix):
        temporary = tempfile.TemporaryDirectory(prefix=prefix)
        self.addCleanup(temporary.cleanup)
        return Path(temporary.name)

    def launch(self, root, name, data):
        port = udp_port()
        log_path = root / (name + ".log")
        stop = root / (name + ".stop")
        stream = log_path.open("wb")
        process = subprocess.Popen([args.server, "--world", args.world, "--data-dir", str(data), "--port", str(port), "--stop-file", str(stop), "--run-seconds", "30"],
            stdin=subprocess.DEVNULL, stdout=stream, stderr=subprocess.STDOUT,
            creationflags=subprocess.CREATE_NO_WINDOW if os.name == "nt" else 0)
        stream.close()
        self.addCleanup(self.cleanup, process, stop)
        deadline = time.monotonic() + 8
        while time.monotonic() < deadline:
            if b"Oathmere listening on " in log_path.read_bytes():
                return process, stop, port
            if process.poll() is not None:
                self.fail("Server did not become ready: " + log_path.read_text())
            time.sleep(.05)
        self.fail("Server readiness timed out: " + log_path.read_text())

    @staticmethod
    def cleanup(process, stop):
        if process.poll() is None:
            stop.touch()
            try:
                process.wait(timeout=5)
            except subprocess.TimeoutExpired:
                process.kill()
                process.wait(timeout=5)

    def test_second_owner_rejected_first_keeps_serving_and_graceful_restart_reacquires(self):
        root = self.directory("oathmere ownership ")
        data = root / "private world"
        first, stop, port = self.launch(root, "first", data)
        before = (data / "world.json").read_bytes()
        second_port = udp_port()
        while second_port == port:
            second_port = udp_port()
        second = subprocess.run([args.server, "--world", args.world, "--data-dir", str(data), "--port", str(second_port), "--run-seconds", "1"],
            stdin=subprocess.DEVNULL, capture_output=True, text=True, timeout=5,
            creationflags=subprocess.CREATE_NO_WINDOW if os.name == "nt" else 0)
        self.assertNotEqual(second.returncode, 0, "Second server unexpectedly shared the save directory")
        self.assertIn("data directory is already locked", second.stderr.lower())
        self.assertIsNone(first.poll(), "The original owner was disturbed")
        self.assertEqual((data / "world.json").read_bytes(), before, "Rejected process must not load/save the owned world")
        probe = subprocess.run([args.probe, "--port", str(port), "--clients", "1", "--seconds", "2"], capture_output=True, text=True, timeout=8)
        self.assertEqual(probe.returncode, 0, probe.stderr)
        self.assertTrue(json.loads(probe.stdout)["passed"], "Original owner must keep serving after rejection")
        stop.touch()
        self.assertEqual(first.wait(timeout=8), 0)
        saved = json.loads((data / "world.json").read_text())
        self.assertGreater(saved["tick"], 0)
        restarted, stop_again, new_port = self.launch(root, "restarted", data)
        stop_again.touch()
        self.assertEqual(restarted.wait(timeout=8), 0)
        self.assertGreaterEqual(json.loads((data / "world.json").read_text())["tick"], saved["tick"])

    def test_process_termination_releases_os_lock(self):
        root = self.directory("oathmere crash ownership ")
        data = root / "private world"
        first, stop, port = self.launch(root, "killed", data)
        first.kill()
        first.wait(timeout=8)
        restarted, stop_again, new_port = self.launch(root, "recovered", data)
        stop_again.touch()
        self.assertEqual(restarted.wait(timeout=8), 0, "OS must release ownership after process death")


if __name__ == "__main__":
    unittest.main(argv=[__file__, *unittest_args])
