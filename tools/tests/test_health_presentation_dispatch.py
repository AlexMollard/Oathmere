"""Run the current HUD dispatch against a recording UI backend."""
from pathlib import Path
import subprocess
import tempfile
import unittest
from test_combat_animation_dispatch import method

ROOT = Path(__file__).resolve().parents[2]


class HealthPresentationDispatchTests(unittest.TestCase):
    def test_enemy_fallback_dispatch_uses_presented_life(self):
        client = (ROOT / "game/scripts/OathmereClient.cs").read_text()
        adventure = (ROOT / "game/scripts/OathmereClientAdventure.cs").read_text()
        for source, variable, alive, name in ((client, "slime", "slimeAlive", "Meadow Slime"), (adventure, "warden", "WardenAlive", "Mire Warden")):
            line = next(line for line in source.splitlines() if f"{variable}.Label.Track({variable}.Target" in line)
            self.assertIn(f'EnemyHealthLabel({variable},{alive},"{name}")', line)
            self.assertNotIn(f"&& {alive} &&", line)

    def test_actual_health_dispatch(self):
        fixture = (ROOT / "tools/tests/fixtures/HealthPresentationHarness.cs").read_text()
        client = ROOT / "game/scripts/OathmereClient.cs"
        social = ROOT / "game/scripts/OathmereSocialLabels.cs"
        source = social.read_text()
        signature = "private string PlayerLabelText("
        start = source.index(signature)
        label = source[start:source.index(";", start)+1] if "=>" in source[start:source.index("\n", start)] else method(social, signature)
        fixture = fixture.replace("/* HUD */", method(client, "private void UpdateHud("))
        fixture = fixture.replace("/* HEADER */", method(ROOT / "game/scripts/OathmereHudTheme.cs", "private void LayoutPlayerHeader("))
        fixture = fixture.replace("/* LABEL */", label)
        helpers = ""
        for signature in ("private static (int Hp,int MaxHp) PresentedHealth(", "private (int Hp,int MaxHp) LocalPresentedHealth(", "private static string EnemyHealthLabel("):
            if signature in client.read_text():
                helpers += method(client, signature)
        fixture = fixture.replace("/* HELPERS */", helpers)
        with tempfile.TemporaryDirectory(prefix="health-dispatch-", dir=ROOT / ".temp") as directory:
            target = Path(directory)
            (target / "Program.cs").write_text(fixture)
            (target / "Test.csproj").write_text('<Project Sdk="Microsoft.NET.Sdk"><PropertyGroup><OutputType>Exe</OutputType><TargetFramework>net10.0</TargetFramework><NoWarn>CS0649;CS0414</NoWarn></PropertyGroup></Project>')
            result = subprocess.run(["dotnet", "run", "--project", str(target / "Test.csproj")], capture_output=True, text=True, timeout=120)
            self.assertEqual(result.returncode, 0, result.stdout + result.stderr)
            self.assertIn("Actual health presentation dispatch passed", result.stdout)


if __name__ == "__main__":
    unittest.main()
