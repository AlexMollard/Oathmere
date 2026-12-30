"""Exercise production Party layout, state changes and ordinary pointer dispatch."""
from pathlib import Path
import subprocess
import tempfile
import unittest
from test_combat_animation_dispatch import method

ROOT = Path(__file__).resolve().parents[2]


class PartyLayoutDispatchTests(unittest.TestCase):
    def test_actual_layout_and_empty_state_input(self):
        program = ROOT / "client-tests/social-ui/Program.cs"
        social = ROOT / "game/scripts/OathmereSocial.cs"
        fixture = program.read_text(encoding="utf-8").replace(
            method(program, "private void LayoutSocialHud("),
            method(social, "private void LayoutSocialHud("))
        signature = "private bool SocialContainsPointer()=>"
        original = next(line.strip() for line in fixture.splitlines() if line.strip().startswith(signature))
        actual = next(line.strip() for line in social.read_text(encoding="utf-8").splitlines() if line.strip().startswith(signature))
        fixture = fixture.replace(original, actual)
        with tempfile.TemporaryDirectory(prefix="party-layout-dispatch-", dir=ROOT / ".temp") as directory:
            target = Path(directory)
            (target / "Program.cs").write_text(fixture, encoding="utf-8")
            names = ("OathmereIcons.cs", "OathmereSocialUi.cs", "ChatUiLogic.cs", "SocialState.cs", "HudLayout.cs", "VillageMapLayout.cs", "HudTheme.cs", "PartyPanelLayout.cs", "ActivityUiLogic.cs", "InventoryUiLogic.cs", "AdventureUiLogic.cs", "SkillUiLogic.cs", "SkillPanelLayout.cs")
            links = "".join(f'<Compile Include="{(ROOT / "game/scripts" / name).as_posix()}" />' for name in names)
            links += f'<Compile Include="{(ROOT / "tools/hud-layout/FontMetrics.cs").as_posix()}" />'
            (target / "Test.csproj").write_text(f'<Project Sdk="Microsoft.NET.Sdk"><PropertyGroup><OutputType>Exe</OutputType><TargetFramework>net10.0</TargetFramework><ImplicitUsings>enable</ImplicitUsings><Nullable>enable</Nullable><NoWarn>CS0649;CS0414</NoWarn></PropertyGroup><ItemGroup>{links}</ItemGroup></Project>', encoding="utf-8")
            result = subprocess.run(["dotnet", "run", "--project", str(target / "Test.csproj")], capture_output=True, text=True, timeout=120)
            self.assertEqual(result.returncode, 0, result.stdout + result.stderr)
            self.assertIn("Actual empty-party open/help/close dispatch, Party chat, Close, invite Accept/Decline/Next and countdown passed", result.stdout)


if __name__ == "__main__":
    unittest.main()
