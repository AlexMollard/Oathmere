"""Exercise current integration methods directly with recording render backends."""
from pathlib import Path
import subprocess
import tempfile
import unittest

ROOT = Path(__file__).resolve().parents[2]


def method(path, signature):
    source = path.read_text(encoding="utf-8")
    start = source.index(signature)
    end = source.index("{", start) + 1
    depth = 1
    while depth:
        depth += (source[end] == "{") - (source[end] == "}")
        end += 1
    return source[start:end]


class CombatAnimationDispatchTests(unittest.TestCase):
    def test_receive_sets_exact_packet_position_before_combat_boundary(self):
        receive = method(ROOT / "game/scripts/OathmereClient.cs", "private void Receive(")
        target = receive.index("actor.Target = position;")
        observe_position = receive.index("actor.Positions.Observe(tick,position);", target)
        mark_player = receive.index("actor.Player=true;", observe_position)
        observe_combat = receive.index("ObserveCombat(actor,tick,actor.Hp>0,p);", mark_player)
        self.assertLess(target, observe_position)
        self.assertLess(observe_position, mark_player)
        self.assertLess(mark_player, observe_combat)

    def test_actual_animation_and_sample_dispatch(self):
        fixture = (ROOT / "tools/tests/fixtures/CombatAnimationDispatchHarness.cs").read_text(encoding="utf-8")
        fixture = fixture.replace("/* ACTUAL_UPDATE_ANIMATION */", method(ROOT / "game/scripts/OathmereClient.cs", "private void UpdateAnimation("))
        fixture = fixture.replace("/* ACTUAL_SAMPLE_COMBAT */", method(ROOT / "game/scripts/OathmereCombatPresentation.cs", "private void SampleCombat("))
        presentation = ROOT / "game/scripts/OathmereCombatPresentation.cs"
        for marker, signature in (("OBSERVE_COMBAT", "private void ObserveCombat("), ("DRAIN_COMBAT", "private void DrainCombat("), ("SHOW_IMPACT", "private void ShowImpact(")):
            fixture = fixture.replace(f"/* ACTUAL_{marker} */", method(presentation, signature))
        helpers = ""
        for signature in ("private double CombatPresentationTick(", "private void ClearRecoveredBadges("):
            if signature in presentation.read_text():
                helpers += method(presentation, signature)
        fixture = fixture.replace("/* RECOVERY_HELPERS */", helpers)
        with tempfile.TemporaryDirectory(prefix="combat-animation-dispatch-", dir=ROOT / ".temp") as directory:
            target = Path(directory)
            (target / "Program.cs").write_text(fixture, encoding="utf-8")
            links = "".join(f'<Compile Include="{(ROOT / "game/scripts" / name).as_posix()}" />' for name in ("ActorCombatTimeline.cs", "CharacterAnimationState.cs", "AuthoritativeMotion.cs"))
            (target / "CombatDispatch.csproj").write_text(f'<Project Sdk="Microsoft.NET.Sdk"><PropertyGroup><OutputType>Exe</OutputType><TargetFramework>net10.0</TargetFramework><Nullable>enable</Nullable><NoWarn>CS0649;CS0414;CS0169</NoWarn></PropertyGroup><ItemGroup>{links}</ItemGroup></Project>', encoding="utf-8")
            result = subprocess.run(["dotnet", "run", "--project", str(target / "CombatDispatch.csproj")], capture_output=True, text=True, timeout=120)
            self.assertEqual(result.returncode, 0, result.stdout + result.stderr)
            self.assertIn("Actual combat animation/sample dispatch", result.stdout)


if __name__ == "__main__":
    unittest.main()
