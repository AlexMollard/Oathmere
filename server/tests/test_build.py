import json
import os
from pathlib import Path
import subprocess
import sys
import tempfile
import unittest

ROOT = Path(__file__).resolve().parents[2]


class BuildCommands(unittest.TestCase):
    def plan(self, action, *arguments):
        result = subprocess.run([sys.executable, str(ROOT / "tools/build.py"), action, "--dry-run", *arguments], capture_output=True, text=True)
        self.assertEqual(result.returncode, 0, result.stderr)
        return json.loads(result.stdout)

    def test_server_is_configured_as_root_without_engine_subdirectory(self):
        plan = self.plan("build-server")
        self.assertEqual(plan["commands"][0][0:3], ["cmake", "-S", str(ROOT)])
        self.assertIn("Release", plan["commands"][1])
        self.assertIn("OathmereServer", plan["commands"][1])

    def test_external_engine_paths_with_spaces_reach_pipeline_environment(self):
        with tempfile.TemporaryDirectory(prefix="oathmere paths ") as temporary:
            engine, build = Path(temporary) / "engine source", Path(temporary) / "compiled engine"
            plan = self.plan("publish-web", "--engine-dir", str(engine), "--engine-build", str(build), "--engine-config", "Debug")
            self.assertEqual(plan["environment"]["AETHER_BUILD_DIR"], str(build))
            self.assertEqual(plan["environment"]["AetherCoreRoot"], str(engine))
            self.assertEqual(Path(plan["environment"]["AETHER_PROJECT_TOOL"]).parent, build / ("src/app/Debug" if os.name == "nt" else "src/app"))
            self.assertEqual(plan["request"]["project"], str(ROOT / "game"))
            self.assertEqual(plan["request"]["operation"], "publish")
            self.assertEqual(plan["request"]["target"], "web")
            self.assertEqual(plan["commands"][0][1], str(engine / "tools/project/gameplay_jobs.py"))

    def test_editor_cwd_is_engine_build_root(self):
        plan = self.plan("editor")
        self.assertEqual(plan["cwd"], str(ROOT / "engine/AetherCore/build" / ("vs2026-msvc" if sys.platform == "win32" else "linux-clang")))
        self.assertEqual(plan["commands"][0][-2:], ["--project", str(ROOT / "game")])

    def test_missing_engine_fails_preflight_with_actionable_diagnostic(self):
        with tempfile.TemporaryDirectory() as temporary:
            result = subprocess.run([sys.executable, str(ROOT / "tools/build.py"), "inspect", "--engine-dir", str(Path(temporary) / "missing engine")], capture_output=True, text=True)
            self.assertEqual(result.returncode, 1)
            self.assertIn("Engine gameplay pipeline is missing", result.stderr)
            self.assertIn("--engine-dir", result.stderr)

    def test_operator_python_override_and_bounded_engine_jobs(self):
        environment = {**os.environ, "AETHER_PYTHON": str(ROOT / "python tools/python.exe")}
        result = subprocess.run([sys.executable, str(ROOT / "tools/build.py"), "publish-web", "--dry-run"], env=environment, capture_output=True, text=True)
        self.assertEqual(result.returncode, 0, result.stderr)
        self.assertEqual(json.loads(result.stdout)["commands"][0][0], environment["AETHER_PYTHON"])
        build = self.plan("build-engine", "--jobs", "4")
        parallel = build["commands"][1].index("--parallel")
        self.assertEqual(build["commands"][1][parallel + 1], "4")

    @unittest.skipIf(sys.version_info >= (3, 12), "Current Python satisfies the Web publisher requirement")
    def test_old_web_interpreter_fails_before_starting_pipeline(self):
        with tempfile.TemporaryDirectory() as temporary:
            engine = Path(temporary) / "engine"
            pipeline = engine / "tools/project/gameplay_jobs.py"
            pipeline.parent.mkdir(parents=True)
            pipeline.write_text("raise RuntimeError('must not launch')")
            tool = Path(temporary) / "aether-project"
            tool.touch()
            environment = {**os.environ, "AETHER_PYTHON": sys.executable}
            result = subprocess.run([sys.executable, str(ROOT / "tools/build.py"), "publish-web", "--engine-dir", str(engine), "--project-tool", str(tool)], env=environment, capture_output=True, text=True)
            self.assertEqual(result.returncode, 1)
            self.assertIn("requires Python 3.12", result.stderr)
            self.assertNotIn("must not launch", result.stderr)


if __name__ == "__main__":
    unittest.main()
