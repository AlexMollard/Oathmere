"""Compile the actual game camera method with fake platform input, never an app."""
from pathlib import Path
import subprocess
import tempfile
import unittest

ROOT = Path(__file__).resolve().parents[2]


class CameraDensityDispatchTests(unittest.TestCase):
    def test_actual_update_camera_receives_effective_display_density(self):
        source = (ROOT / "game/scripts/OathmereClient.cs").read_text(encoding="utf-8")
        start = source.index("\tprivate void UpdateCamera(float deltaTime)")
        body = source.index("{", start)
        depth = 1
        end = body + 1
        while depth:
            depth += (source[end] == "{") - (source[end] == "}")
            end += 1
        method = source[start:end]
        self.assertEqual(method.count("private void UpdateCamera("), 1)
        fixture = (ROOT / "tools/tests/fixtures/CameraDensityHarness.cs").read_text(encoding="utf-8")
        pointer = next(line.strip() for line in source.splitlines() if line.strip().startswith("private bool PointerOnHud()"))
        fixture = fixture.replace("/* ACTUAL_POINTER_ON_HUD */", pointer)
        visible = next(line.strip() for line in source.splitlines() if line.strip().startswith("private bool VisibleHudPointer()"))
        fixture = fixture.replace("/* ACTUAL_VISIBLE_HUD_POINTER */", visible)
        self.assertEqual(fixture.count("/* ACTUAL_UPDATE_CAMERA */"), 1)
        temporary_root = ROOT / ".temp"
        temporary_root.mkdir(exist_ok=True)
        with tempfile.TemporaryDirectory(prefix="camera-density-dispatch-", dir=temporary_root) as directory:
            target = Path(directory)
            (target / "Program.cs").write_text(fixture.replace("/* ACTUAL_UPDATE_CAMERA */", method), encoding="utf-8")
            math = (ROOT / "game/scripts/PerspectiveCameraMath.cs").as_posix()
            layout = (ROOT / "game/scripts/HudLayout.cs").as_posix()
            minimap = (ROOT / "game/scripts/VillageMapLayout.cs").as_posix()
            (target / "CameraDispatch.csproj").write_text(f'<Project Sdk="Microsoft.NET.Sdk"><PropertyGroup><OutputType>Exe</OutputType><TargetFramework>net10.0</TargetFramework><Nullable>enable</Nullable><NoWarn>CS0649;CS0414</NoWarn></PropertyGroup><ItemGroup><Compile Include="{math}" /><Compile Include="{layout}" /><Compile Include="{minimap}" /></ItemGroup></Project>', encoding="utf-8")
            result = subprocess.run(["dotnet", "run", "--project", str(target / "CameraDispatch.csproj")], capture_output=True, text=True, timeout=120)
            self.assertEqual(result.returncode, 0, result.stdout + result.stderr)
            self.assertIn("Actual UpdateCamera dispatch", result.stdout)


if __name__ == "__main__":
    unittest.main()
