"""Exercise actual authored pin construction and ordinary objective/Travel dispatch."""
from pathlib import Path
import subprocess
import tempfile
import unittest
from test_combat_animation_dispatch import method

ROOT = Path(__file__).resolve().parents[2]


class JourneyNavigationDispatchTests(unittest.TestCase):
    def test_actual_slime_supply_objective_and_travel(self):
        fixture = (ROOT / "tools/tests/fixtures/JourneyNavigationHarness.cs").read_text()
        for marker, path, signature in (
            ("BUILD_MAP", "OathmereMap.cs", "private void BuildMinimap("),
            ("MAP_INPUT", "OathmereMap.cs", "private bool HandleMapInput("),
            ("MAP_EXPANDED", "OathmereMap.cs", "private void SetMapExpanded("),
            ("SELECT_DESTINATION", "OathmereMap.cs", "private void SelectMapDestination("),
            ("MAIN_JOURNEY", "OathmereJourney.cs", "private JourneyGoal MainJourney("),
            ("JOURNEY_DESTINATION", "OathmereJourney.cs", "private bool TryJourneyDestination("),
            ("SHOW_JOURNEY", "OathmereJourney.cs", "private void ShowJourneyOnMap("),
        ):
            fixture = fixture.replace(f"/* {marker} */", method(ROOT / "game/scripts" / path, signature))
        with tempfile.TemporaryDirectory(prefix="journey-navigation-", dir=ROOT / ".temp") as directory:
            target = Path(directory)
            (target / "Program.cs").write_text(fixture)
            links = "".join(f'<Compile Include="{(ROOT / "game/scripts" / name).as_posix()}" />' for name in ("AdventureUiLogic.cs", "InventoryUiLogic.cs", "HudLayout.cs", "VillageMapLayout.cs", "WorldMapView.cs", "PerspectiveCameraMath.cs"))
            (target / "Test.csproj").write_text(f'<Project Sdk="Microsoft.NET.Sdk"><PropertyGroup><OutputType>Exe</OutputType><TargetFramework>net10.0</TargetFramework><ImplicitUsings>enable</ImplicitUsings><Nullable>enable</Nullable><NoWarn>CS0649;CS0414</NoWarn></PropertyGroup><ItemGroup>{links}</ItemGroup></Project>')
            result = subprocess.run(["dotnet", "run", "--project", str(target / "Test.csproj"), "--", str(ROOT / "game/assets/world/world.json")], capture_output=True, text=True, timeout=120)
            self.assertEqual(result.returncode, 0, result.stdout + result.stderr)
            self.assertIn("Actual slime objective pin and ordinary map Travel dispatch passed", result.stdout)


if __name__ == "__main__":
    unittest.main()
