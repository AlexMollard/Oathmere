"""Compile actual social and context handlers together across compact modals."""
from pathlib import Path
import subprocess
import tempfile
import unittest
import xml.etree.ElementTree as ET
from test_combat_animation_dispatch import method

ROOT = Path(__file__).resolve().parents[2]


class ContextSocialDispatchTests(unittest.TestCase):
    def test_compact_context_enter_and_explicit_chat_ownership(self):
        fixture = (ROOT / "tools/tests/fixtures/ContextSocialHarness.cs").read_text(encoding="utf-8")
        social = ROOT / "game/scripts/OathmereSocialUi.cs"
        fixture = fixture.replace("/* ACTUAL_SOCIAL_INPUT */", method(social, "private bool HandleSocialInput("))
        fixture = fixture.replace("/* ACTUAL_CLOSE_ALL_PANELS */", method(social, "private void CloseAllPanels("))
        fixture = fixture.replace("/* ACTUAL_RESUME_CHAT */", method(social, "private void ResumeSocialChat("))
        fixture = fixture.replace("/* ACTUAL_SCROLL_CHAT */", method(social, "private void ScrollChat("))
        project = ROOT / "client-tests/inventory-dispatch/InventoryDispatchTests.csproj"
        links = []
        for element in ET.parse(project).iter("Compile"):
            if "Include" in element.attrib:
                source = (project.parent / element.attrib["Include"]).resolve()
                links.append(f'<Compile Include="{source.as_posix()}" />')
        links.append(f'<Compile Include="{(project.parent / "*.cs").as_posix()}" />')
        with tempfile.TemporaryDirectory(prefix="context-social-", dir=ROOT / ".temp") as directory:
            target = Path(directory)
            (target / "SocialContext.cs").write_text(fixture, encoding="utf-8")
            (target / "Test.csproj").write_text('<Project Sdk="Microsoft.NET.Sdk"><PropertyGroup><OutputType>Exe</OutputType><TargetFramework>net10.0</TargetFramework><ImplicitUsings>enable</ImplicitUsings><Nullable>enable</Nullable><NoWarn>CS0649;CS0414;CS0169</NoWarn></PropertyGroup><ItemGroup>'+"".join(links)+'</ItemGroup></Project>', encoding="utf-8")
            result = subprocess.run(["dotnet", "run", "--project", str(target / "Test.csproj")], capture_output=True, text=True, timeout=120)
            self.assertEqual(result.returncode, 0, result.stdout + result.stderr)
            self.assertIn("Actual integrated compact Bag/Gear social-to-context keys", result.stdout)


if __name__ == "__main__":
    unittest.main()
