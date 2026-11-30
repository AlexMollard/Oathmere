import importlib.util
from pathlib import Path
import tempfile
import unittest
import sys
import argparse
import json
import functools
import threading
import urllib.request
import urllib.error
from html.parser import HTMLParser
from unittest.mock import patch

sys.dont_write_bytecode = True

module_path = Path(__file__).resolve().parents[2] / "tools" / "host_world.py"
spec = importlib.util.spec_from_file_location("host_world", module_path)
host = importlib.util.module_from_spec(spec)
spec.loader.exec_module(host)


class HostingBoundaries(unittest.TestCase):
    def test_runtime_receipt_read_retries_transient_permission_error(self):
        with tempfile.TemporaryDirectory() as temporary:
            path = Path(temporary) / "runtime.json"
            value = {"pid": 123, "birth": "identity", "ready": True, "stopToken": "fixture"}
            path.write_text(json.dumps(value), encoding="utf-8")
            original = Path.read_text
            attempts = []
            def sharing_conflict(target, *args, **kwargs):
                attempts.append(target)
                if len(attempts) == 1:
                    raise PermissionError(13, "sharing conflict", str(target))
                return original(target, *args, **kwargs)
            with patch.object(Path, "read_text", sharing_conflict), patch.object(host.time, "sleep"):
                self.assertEqual(host.read_runtime_record(path), value)
            self.assertEqual(len(attempts), 2)

    def test_runtime_receipt_read_does_not_hide_permanent_or_malformed_errors(self):
        path = Path("unused-private-runtime.json")
        denied = PermissionError(13, "permanent denial", str(path))
        with patch.object(Path, "read_text", side_effect=denied) as read, patch.object(host.time, "sleep"):
            with self.assertRaises(PermissionError) as raised:
                host.read_runtime_record(path)
            self.assertIs(raised.exception, denied)
            self.assertEqual(read.call_count, host.RECEIPT_IO_ATTEMPTS)
        with patch.object(Path, "read_text", return_value="{bad"), patch.object(host.time, "sleep") as sleep:
            with self.assertRaises(json.JSONDecodeError):
                host.read_runtime_record(path)
            sleep.assert_not_called()
        with patch.object(Path, "read_text", side_effect=FileNotFoundError):
            self.assertIsNone(host.read_runtime_record(path))

    def test_atomic_receipt_replace_retries_sharing_conflict(self):
        with tempfile.TemporaryDirectory() as temporary:
            path = Path(temporary) / "runtime.json"
            host.atomic_json(path, {"ready": False})
            original = host.os.replace
            attempts = []
            def sharing_conflict(source, target):
                attempts.append((source, target))
                if len(attempts) == 1:
                    self.assertEqual(json.loads(path.read_text()), {"ready": False})
                    raise PermissionError(13, "reader holds receipt", str(target))
                return original(source, target)
            with patch.object(host.os, "replace", sharing_conflict), patch.object(host.time, "sleep"):
                host.atomic_json(path, {"ready": True, "stopToken": "fixture"})
            self.assertEqual(json.loads(path.read_text()), {"ready": True, "stopToken": "fixture"})
            self.assertEqual(len(attempts), 2)
            self.assertEqual(list(path.parent.iterdir()), [path])

    def test_atomic_receipt_concurrent_writers_use_distinct_complete_temporaries(self):
        with tempfile.TemporaryDirectory() as temporary:
            path = Path(temporary) / "runtime.json"
            barrier = threading.Barrier(2)
            original = host.os.replace
            sources, errors, contents = [], [], []
            local = threading.local()
            def synchronized_replace(source, target):
                if not getattr(local, "arrived", False):
                    local.arrived = True
                    sources.append(str(source))
                    barrier.wait(timeout=5)
                    contents.append(json.loads(Path(source).read_text()))
                return original(source, target)
            values = [{"pid": index, "birth": str(index), "ready": True, "stopToken": "fixture-"+str(index)} for index in (1, 2)]
            def write(value):
                try:
                    host.atomic_json(path, value)
                except Exception as error:
                    errors.append(error)
            with patch.object(host.os, "replace", synchronized_replace):
                threads = [threading.Thread(target=write, args=(value,)) for value in values]
                for thread in threads:
                    thread.start()
                for thread in threads:
                    thread.join(timeout=10)
                self.assertTrue(all(not thread.is_alive() for thread in threads))
            self.assertEqual(errors, [])
            self.assertEqual(len(set(sources)), 2, "Each writer must own its own staging file")
            self.assertCountEqual(contents, values)
            self.assertIn(json.loads(path.read_text()), values)
            self.assertEqual(list(path.parent.iterdir()), [path])

    @unittest.skipUnless(host.os.name == "nt", "Windows receipt sharing semantics")
    def test_atomic_receipt_waits_for_real_windows_reader_handle(self):
        from ctypes import wintypes
        with tempfile.TemporaryDirectory() as temporary:
            path = Path(temporary) / "runtime.json"
            host.atomic_json(path, {"ready": False})
            kernel = host.ctypes.WinDLL("kernel32", use_last_error=True)
            kernel.CreateFileW.argtypes = (wintypes.LPCWSTR, wintypes.DWORD, wintypes.DWORD, host.ctypes.c_void_p, wintypes.DWORD, wintypes.DWORD, wintypes.HANDLE)
            kernel.CreateFileW.restype = wintypes.HANDLE
            kernel.CloseHandle.argtypes = (wintypes.HANDLE,)
            # A real reader that does not share deletion reproduces the Windows
            # os.replace conflict without changing permissions or touching live data.
            reader = kernel.CreateFileW(str(path), 0x80000000, 1, None, 3, 0x80, None)
            self.assertNotEqual(reader, host.ctypes.c_void_p(-1).value)
            original = host.os.replace
            blocked, errors = threading.Event(), []
            def replace(source, target):
                try:
                    return original(source, target)
                except PermissionError:
                    blocked.set()
                    raise
            def write():
                try:
                    host.atomic_json(path, {"ready": True})
                except Exception as error:
                    errors.append(error)
            thread = threading.Thread(target=write)
            with patch.object(host.os, "replace", replace):
                try:
                    thread.start()
                    self.assertTrue(blocked.wait(timeout=2), "Held reader must exercise a real sharing conflict")
                finally:
                    kernel.CloseHandle(reader)
                    thread.join(timeout=5)
            self.assertFalse(thread.is_alive())
            self.assertEqual(errors, [])
            self.assertEqual(json.loads(path.read_text()), {"ready": True})

    def test_atomic_receipt_permanent_denial_keeps_previous_record_and_fails(self):
        with tempfile.TemporaryDirectory() as temporary:
            path = Path(temporary) / "runtime.json"
            host.atomic_json(path, {"pid": 123, "birth": "fixture", "ready": False})
            denied = PermissionError(13, "permanent denial", str(path))
            with patch.object(host.os, "replace", side_effect=denied) as replace, patch.object(host.time, "sleep"):
                with self.assertRaises(PermissionError) as raised:
                    host.atomic_json(path, {"ready": True})
                self.assertIs(raised.exception, denied)
                self.assertEqual(replace.call_count, host.RECEIPT_IO_ATTEMPTS)
            self.assertEqual(json.loads(path.read_text()), {"pid": 123, "birth": "fixture", "ready": False})
            self.assertEqual(list(path.parent.iterdir()), [path])

    def test_start_ready_poll_recovers_from_receipt_read_sharing_conflict(self):
        with tempfile.TemporaryDirectory() as temporary:
            root = Path(temporary)
            args = argparse.Namespace(state_dir=root, log_dir=root)
            state_path = root / "runtime.json"
            ready = {"pid": 123, "birth": "fixture", "ready": True, **{key: "fixture" for key in ("webUrl", "gatewayUrl", "nativeHost", "nativePort", "webRoot", "worldFile", "worldSha256", "dataDirectory", "logDirectory")}}
            attempts, spawned = [], []
            original = Path.read_text
            def read(path, *args, **kwargs):
                if path == state_path and spawned:
                    attempts.append(path)
                    if len(attempts) == 1:
                        raise PermissionError(13, "replacement in progress", str(path))
                return original(path, *args, **kwargs)
            def spawn(*args, **kwargs):
                spawned.append(True)
                state_path.write_text(json.dumps(ready))
                return argparse.Namespace(pid=123, poll=lambda: None)
            with patch.object(host, "resolved_options", return_value=args), patch.object(host, "matches_process", return_value=True), patch.object(host.subprocess, "Popen", side_effect=spawn) as process, patch.object(Path, "read_text", read), patch.object(host.time, "sleep"), patch("builtins.print"):
                host.start(args, [])
            process.assert_called_once()
            self.assertEqual(len(attempts), 2)
            self.assertEqual(json.loads(state_path.read_text()), ready)

    def test_existing_owned_host_start_does_not_spawn_another_supervisor(self):
        with tempfile.TemporaryDirectory() as temporary:
            root = Path(temporary)
            args = argparse.Namespace(state_dir=root, log_dir=root)
            value = {"pid": 123, "birth": "fixture", "ready": True}
            (root / "runtime.json").write_text(json.dumps(value))
            with patch.object(host, "resolved_options", return_value=args), patch.object(host, "matches_process", return_value=True), patch.object(host.subprocess, "Popen") as spawn:
                with self.assertRaisesRegex(ValueError, "already running"):
                    host.start(args, [])
                spawn.assert_not_called()

    def test_stale_receipt_stop_does_not_signal_any_process(self):
        with tempfile.TemporaryDirectory() as temporary:
            root = Path(temporary)
            (root / "runtime.json").write_text(json.dumps({"pid": 123, "birth": "stale", "controlPort": 1, "stopToken": "fixture"}))
            with patch.object(host, "matches_process", return_value=False), patch.object(host.urllib.request, "urlopen") as request:
                with self.assertRaisesRegex(RuntimeError, "stale; no process was signalled"):
                    host.stop(argparse.Namespace(state_dir=root))
                request.assert_not_called()

    def test_branded_shell_over_http_preserves_runtime_and_security(self):
        original = '''<!doctype html><html lang="en"><head><meta charset="utf-8"><title>AetherCore · Play</title>
<style>:root{--accent:#ff9429}.stage{aspect-ratio:16/9}</style></head><body data-state="loading">
<header class="masthead"><div class="brand"><img id="brand-icon" src="aethercore-icon.png" alt="" aria-hidden="true">AetherCore</div><span id="status-label">Loading</span></header>
<main class="shell"><div class="heading"><p class="eyebrow">AetherCore · Browser player</p><h1 id="game-title">Game preview</h1></div>
<div class="layout"><div class="player"><div class="stage" id="stage"><canvas id="canvas" tabindex="0" aria-label="Game canvas"></canvas><div id="loading"><p id="loading-label">Loading</p></div></div>
<div class="toolbar"><button id="start" disabled>Loading…</button><button id="stop" disabled>Stop</button><button id="capture" hidden>Capture</button><button id="reload">Restart</button><button id="fullscreen" aria-label="Enter fullscreen">Fullscreen</button></div></div>
<p id="instructions">Play</p><p id="result" role="status" aria-live="polite">Loading</p><section id="error" role="alert" hidden><h2 id="error-title"></h2><p id="error-message"></p><div id="local-help" hidden><code id="local-command"></code></div><button id="retry">Retry</button></section>
<details><summary>Technical details</summary><pre id="diagnostics"></pre></details></div></main>
<script src="project.js"></script><script>const canvas=document.getElementById('canvas');document.getElementById('start').onclick=()=>globalThis.aetherPlatform.start();</script><script src="platform.js"></script></body></html>'''

        class Elements(HTMLParser):
            def __init__(self):
                super().__init__()
                self.ids = {}
                self.details = []
                self.active_details = []
                self.disclosure_parents = {}
            def handle_starttag(self, tag, attributes):
                attributes = dict(attributes)
                if tag == "details":
                    self.details.append({"attributes": attributes, "text": ""})
                    self.active_details.append(len(self.details) - 1)
                if "id" in attributes:
                    self.ids[attributes["id"]] = (tag, attributes)
                    self.disclosure_parents[attributes["id"]] = tuple(self.active_details)
            def handle_endtag(self, tag):
                if tag == "details":
                    self.active_details.pop()
            def handle_data(self, value):
                for index in self.active_details:
                    self.details[index]["text"] += value

        with tempfile.TemporaryDirectory() as temporary:
            root = Path(temporary)
            web = root / "export"
            web.mkdir()
            index = web / "index.html"
            index.write_text(original, encoding="utf-8")
            (web / "project.js").write_text("old-export-configuration", encoding="utf-8")
            (web / "runtime.wasm").write_bytes(b"wasm-fixture")
            (web / "runtime.mjs").write_text("export const ready=true;", encoding="utf-8")
            (web / "folder").mkdir()
            (root / "private.json").write_text("private-fixture", encoding="utf-8")
            injected = b"globalThis.aetherProject={\"name\":\"Oathmere\",\"network\":{}};"
            handler = functools.partial(host.StaticHandler, directory=str(web), project_source=injected)
            server = host.http.server.ThreadingHTTPServer(("127.0.0.1", 0), handler)
            thread = threading.Thread(target=server.serve_forever, daemon=True)
            thread.start()
            base = f"http://127.0.0.1:{server.server_address[1]}"
            try:
                served = None
                for route in ("/", "/index.html", "/index.html?refresh=1"):
                    with urllib.request.urlopen(base + route) as response:
                        body = response.read()
                        self.assertEqual(response.headers["Content-Type"], "text/html; charset=utf-8")
                        self.assertEqual(response.headers["Content-Length"], str(len(body)))
                        self.assertEqual(response.headers["Cross-Origin-Opener-Policy"], "same-origin")
                        self.assertEqual(response.headers["Cross-Origin-Embedder-Policy"], "require-corp")
                        self.assertEqual(response.headers["Cache-Control"], "no-cache")
                        self.assertIn(b'id="oathmere-host-theme"', body)
                        self.assertIn(b">Oathmere</div>", body)
                        self.assertNotIn("AetherCore · Browser player".encode(), body)
                        self.assertIn(b"Powered by AetherCore", body)
                        self.assertIn(b"--accent:#c7ab6b", body)
                        if served is not None:
                            self.assertEqual(body, served)
                        served = body
                parsed_original, parsed_served = Elements(), Elements()
                parsed_original.feed(original)
                parsed_served.feed(served.decode())
                # Every runtime node and accessibility attribute survives unchanged.
                for key, element in parsed_original.ids.items():
                    self.assertEqual(parsed_served.ids[key], element)
                help_parents = parsed_served.disclosure_parents["instructions"]
                self.assertEqual(len(help_parents), 1, "long instructions belong to their own disclosure")
                help_section = parsed_served.details[help_parents[0]]
                self.assertIn("Controls & help", help_section["text"])
                self.assertNotIn("open", help_section["attributes"], "help starts collapsed")
                self.assertNotIn("hidden", help_section["attributes"], "help remains keyboard accessible")
                self.assertEqual(parsed_served.disclosure_parents["result"], (), "live runtime status stays outside disclosures")
                self.assertNotIn("hidden", parsed_served.ids["result"][1])
                self.assertEqual(parsed_served.disclosure_parents["error"], (), "runtime errors stay outside disclosures")
                technical_parents = parsed_served.disclosure_parents["diagnostics"]
                self.assertEqual(len(technical_parents), 1)
                self.assertNotEqual(help_parents, technical_parents)
                self.assertIn("Technical details", parsed_served.details[technical_parents[0]]["text"])
                self.assertIn("Powered by AetherCore", parsed_served.details[technical_parents[0]]["text"])
                self.assertEqual(served.decode().split('<script src="project.js">')[1], original.split('<script src="project.js">')[1])
                with urllib.request.urlopen(urllib.request.Request(base + "/", method="HEAD")) as response:
                    self.assertEqual(response.headers["Content-Length"], str(len(served)))
                    self.assertEqual(response.read(), b"")
                for path, mime, expected in (("project.js", "text/javascript; charset=utf-8", injected), ("runtime.wasm", "application/wasm", b"wasm-fixture"), ("runtime.mjs", "text/javascript", b"export const ready=true;")):
                    with urllib.request.urlopen(base + "/" + path) as response:
                        self.assertEqual(response.headers["Content-Type"], mime)
                        self.assertEqual(response.read(), expected)
                for route in ("/folder/", "/../private.json", "/%2e%2e/private.json", "/private.json"):
                    with self.assertRaises(urllib.error.HTTPError) as rejected:
                        urllib.request.urlopen(base + route)
                    self.assertIn(rejected.exception.code, (403, 404))
                self.assertEqual(index.read_text(encoding="utf-8"), original)
                self.assertEqual((web / "project.js").read_text(), "old-export-configuration")
            finally:
                server.shutdown()
                server.server_close()
                thread.join()

    def test_defaults_use_external_game_and_engine_layout(self):
        parser = argparse.ArgumentParser()
        host.options(parser)
        args = parser.parse_args([])
        root = module_path.parents[1]
        self.assertEqual(Path(args.web_root), root / "game/Builds/Web/Oathmere")
        self.assertEqual(Path(args.world_file), root / "game/assets/world/world.json")
        self.assertEqual(Path(args.engine_dir), root / "engine/AetherCore")
        self.assertEqual(Path(args.server_build), root / ("out/server-win" if host.os.name == "nt" else "out/server-linux"))
        self.assertEqual(args.config, "Release")
        self.assertEqual(args.gateway_config, "Debug")
        self.assertEqual(args.gateway_token, "oathmere-local")
        self.assertEqual(args.server_port, 27056)
        self.assertEqual(args.gateway_port, 8789)

    def test_explicit_engine_and_build_paths_resolve_independently(self):
        with tempfile.TemporaryDirectory() as temporary:
            root = Path(temporary)
            web = root / "export"
            web.mkdir()
            (web / "index.html").write_text("ready")
            (web / "project.js").write_text('globalThis.aetherProject={"schemaVersion":1,"network":{}};')
            server_build = root / "standalone/server/Release"
            server_build.mkdir(parents=True)
            (server_build / ("OathmereServer.exe" if host.os.name == "nt" else "OathmereServer")).touch()
            gateway_dir = root / "engine-build/tools/net-gateway/Debug/managed"
            gateway_dir.mkdir(parents=True)
            (gateway_dir / "NetGateway.dll").touch()
            (gateway_dir / ("aether_net_gateway.dll" if host.os.name == "nt" else "libaether_net_gateway.so")).touch()
            parser = argparse.ArgumentParser()
            host.options(parser)
            frozen_world = root / "frozen world.json"
            frozen_world.write_text('{"frozen":true}')
            args = parser.parse_args(["--engine-dir", str(root / "engine source"), "--engine-build", str(root / "engine-build"), "--server-build", str(root / "standalone"), "--web-root", str(web), "--world", str(frozen_world)])
            with patch.object(host.shutil, "which", return_value="dotnet"):
                args = host.resolved_options(args)
            self.assertEqual(args.server, server_build / ("OathmereServer.exe" if host.os.name == "nt" else "OathmereServer"))
            self.assertEqual(args.gateway, gateway_dir / "NetGateway.dll")
            self.assertEqual(args.world_file, frozen_world)
            self.assertEqual(args.world_sha256, __import__('hashlib').sha256(frozen_world.read_bytes()).hexdigest())
    def test_private_directories_cannot_be_served(self):
        with tempfile.TemporaryDirectory() as temporary:
            root = Path(temporary)
            web = root / "web"
            web.mkdir()
            with self.assertRaises(ValueError):
                host.validate_private_paths(web, [web / "credentials"])
            with self.assertRaises(ValueError):
                host.validate_private_paths(web, [root])
            host.validate_private_paths(web, [root / "private"])

    def test_process_birth_identity_distinguishes_unowned_process(self):
        import os
        current = host.process_identity(os.getpid())
        self.assertTrue(current)
        self.assertFalse(host.matches_process({"pid": os.getpid(), "birth": "forged"}))
        self.assertTrue(host.matches_process({"pid": os.getpid(), "birth": current}))

    def test_wasm_mime_is_explicit(self):
        self.assertEqual(host.StaticHandler.extensions_map[".wasm"], "application/wasm")

    def test_module_mime_over_http(self):
        import functools
        import threading
        import urllib.request
        with tempfile.TemporaryDirectory() as temporary:
            (Path(temporary) / "runtime.mjs").write_text("export const ready = true;", encoding="utf-8")
            handler = functools.partial(host.StaticHandler, directory=temporary)
            server = host.http.server.ThreadingHTTPServer(("127.0.0.1", 0), handler)
            thread = threading.Thread(target=server.serve_forever, daemon=True)
            thread.start()
            try:
                with urllib.request.urlopen(f"http://127.0.0.1:{server.server_address[1]}/runtime.mjs") as response:
                    self.assertEqual(response.headers["Content-Type"], "text/javascript")
                    self.assertEqual(response.read(), b"export const ready = true;")
            finally:
                server.shutdown()
                server.server_close()
                thread.join()

    def test_runtime_gateway_configuration_preserves_export(self):
        import json
        with tempfile.TemporaryDirectory() as temporary:
            path = Path(temporary) / "project.js"
            original = 'globalThis.aetherProject={"schemaVersion":1,"name":"Willowmere","network":{"gatewayUrl":"ws://127.0.0.1:8788/net","authToken":"old","targetAlias":"old"}};\n'
            path.write_text(original, encoding="utf-8")
            served = host.runtime_project_source(path.parent, "ws://192.168.1.8:8790/net", "test-token", 27056)
            value = json.loads(served.decode().removeprefix("globalThis.aetherProject=").strip().removesuffix(";"))
            self.assertEqual(value["network"], {"gatewayUrl": "ws://192.168.1.8:8790/net", "authToken": "test-token", "targetAlias": "oathmere", "serverPort": 27056})
            self.assertEqual(path.read_text(encoding="utf-8"), original)

    def test_tls_public_urls_are_a_strict_pair(self):
        for web, gateway in (
            ("https://village.example", ""),
            ("", "wss://village.example/net"),
            ("http://village.example", "wss://village.example/net"),
            ("https://village.example", "ws://village.example/net"),
            ("https://village.example/path", "wss://village.example/net"),
            ("https://user:secret@village.example", "wss://village.example/net"),
            ("https://village.example", "wss://village.example/other"),
            ("https://village.example", "wss://village.example/net?token=x"),
            ("https://village.example:99999", "wss://village.example/net"),
        ):
            with self.subTest(web=web, gateway=gateway):
                with self.assertRaises(ValueError):
                    host.public_urls(web, gateway, allow_lan=True)
        with self.assertRaises(ValueError):
            host.public_urls("https://village.example", "wss://village.example/net", allow_lan=False)
        self.assertEqual(host.public_urls("https://Village.example:443/", "wss://gateway.example:9443/net", allow_lan=True),
                         ("https://village.example/", "wss://gateway.example:9443/net", "https://village.example"))
        self.assertEqual(host.public_urls("", "", allow_lan=False), None)


if __name__ == "__main__":
    unittest.main()
