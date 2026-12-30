"""Run actual enemy snapshot dispatch/visibility methods with real combat history."""
from pathlib import Path
import subprocess
import tempfile
import unittest

ROOT = Path(__file__).resolve().parents[2]


def method(source, signature, optional=False):
 if optional and signature not in source:return ''
 start=source.index(signature);body=source.index('{',start);depth=1;end=body+1
 while depth:
  depth+=(source[end]=='{')-(source[end]=='}');end+=1
 return source[start:end]


class EnemyInterestDispatchTests(unittest.TestCase):
 def test_actual_enemy_omission_and_reentry_dispatch(self):
  client=(ROOT/'game/scripts/OathmereClient.cs').read_text(encoding='utf-8')
  adventure=(ROOT/'game/scripts/OathmereClientAdventure.cs').read_text(encoding='utf-8')
  presentation=(ROOT/'game/scripts/OathmereCombatPresentation.cs').read_text(encoding='utf-8')
  start=client.index('\t\tslimeAlive=false;',client.index('private void Receive('))
  slime=client[start:client.index('\t\tLastMessage=',start)]
  fixture=(ROOT/'tools/tests/fixtures/EnemyInterestHarness.cs').read_text(encoding='utf-8')
  foes=(ROOT/'game/scripts/OathmereFoes.cs').read_text(encoding='utf-8')
  replacements={
   '/* ACTUAL_FOES */':method(foes,'private bool TryFoe(')+method(foes,'private void ReadFoeSnapshot('),
   '/* ACTUAL_SLIME_DISPATCH */':slime,
   '/* ACTUAL_WARDEN_DISPATCH */':method(adventure,'private void ReadAdventureSnapshot(JsonElement root)'),
   '/* ACTUAL_OBSERVE_COMBAT */':method(presentation,'private void ObserveCombat(Actor actor,int tick,bool alive,JsonElement source)'),
   '/* ACTUAL_SAMPLE_COMBAT */':method(presentation,'private void SampleCombat(Actor actor)'),
   '/* ACTUAL_VISIBILITY */':method(presentation,'private bool EnemyCombatVisible(Actor actor,bool authoritativeAlive)'),
   '/* ACTUAL_RESET_INTEREST */':method(presentation,'private void ResetEnemyCombatInterest(Actor actor)',optional=True),
  }
  for marker,value in replacements.items():
   self.assertEqual(fixture.count(marker),1);fixture=fixture.replace(marker,value)
  with tempfile.TemporaryDirectory(prefix='enemy-interest-dispatch-',dir=ROOT/'.temp')as directory:
   folder=Path(directory);(folder/'Program.cs').write_text('using System.Diagnostics.CodeAnalysis;\n'+fixture,encoding='utf-8')
   links=''.join(f'<Compile Include="{(ROOT/path).as_posix()}" />'for path in ('game/scripts/ActorCombatTimeline.cs','game/scripts/CharacterAnimationState.cs','game/scripts/AuthoritativeMotion.cs'))
   (folder/'EnemyInterest.csproj').write_text('<Project Sdk="Microsoft.NET.Sdk"><PropertyGroup><OutputType>Exe</OutputType><TargetFramework>net10.0</TargetFramework><ImplicitUsings>enable</ImplicitUsings><Nullable>enable</Nullable><NoWarn>CS0649;CS0414</NoWarn></PropertyGroup><ItemGroup>'+links+'</ItemGroup></Project>',encoding='utf-8')
   result=subprocess.run(['dotnet','run','--project',str(folder/'EnemyInterest.csproj')],capture_output=True,text=True,timeout=120)
   self.assertEqual(result.returncode,0,result.stdout+result.stderr)
   self.assertIn('Actual enemy snapshot dispatch',result.stdout)


if __name__=='__main__':unittest.main()
