"""Actual world hover/context dispatch with authored bounds and real projection."""
from pathlib import Path
import subprocess
import tempfile
import unittest
from tools.tests.test_enemy_interest_dispatch import method

ROOT=Path(__file__).resolve().parents[2]


class WorldPickingDispatchTests(unittest.TestCase):
 def test_actual_nearest_world_pick_and_context(self):
  client=(ROOT/'game/scripts/OathmereClient.cs').read_text()
  inventory=(ROOT/'game/scripts/OathmereInventory.cs').read_text()
  self.assertIn('InteractionTarget=ReadSceneryInteractionTarget(value,root)',inventory)
  houses=(ROOT/'game/scripts/OathmereHouses.cs').read_text()
  fixture=(ROOT/'tools/tests/fixtures/WorldPickingHarness.cs').read_text()
  foes=(ROOT/'game/scripts/OathmereFoes.cs').read_text(encoding='utf-8')
  replacements={
   'FOES':'\n'.join(next(line for line in foes.splitlines() if start in line) for start in ('Vector3 BeastBody=','List<Foe> foes=','private bool EnemyAlive('))+'\n'+method(foes,'private bool TryFoe(')+'\n'+method(foes,'private bool DescribeFoe(')+'\n'+'\n'.join(next(line for line in client.splitlines() if start in line) for start in ('static string GatherVerb(','static string SpentText(')),
   'PICK':next(line for line in client.splitlines() if 'HumanBody=' in line)+'\n'+method(client,'private void Pick()'),
   'MENU':method(inventory,'private void OpenWorldMenu()'),
   'SCENERY_PICK':method(inventory,'private SceneryInfo? PickSceneryVolume()'),
   'WALL_PICK':method(houses,'private bool TryWorkshopWallPick'),
   'HOUSE_TYPES':method(houses,'private sealed class HouseWall')+'\n'+method(houses,'private sealed class VillageHouse'),
   'SOCIAL_BODY':method((ROOT/'game/scripts/OathmereSocialMap.cs').read_text(),'private bool TrySocialPlayer('),
  }
  for name,value in replacements.items():fixture=fixture.replace('/* '+name+' */',value)
  with tempfile.TemporaryDirectory(prefix='world-picking-dispatch-',dir=ROOT/'.temp') as directory:
   folder=Path(directory);(folder/'Program.cs').write_text('using System.Diagnostics.CodeAnalysis;\n'+fixture,encoding='utf-8')
   paths=['game/scripts/PerspectiveCameraMath.cs','game/scripts/WorldInteractionMath.cs']
   if (ROOT/'game/scripts/OathmereWorldPicking.cs').exists():paths.append('game/scripts/OathmereWorldPicking.cs')
   links=''.join(f'<Compile Include="{(ROOT/path).as_posix()}" />' for path in paths)
   (folder/'Picking.csproj').write_text('<Project Sdk="Microsoft.NET.Sdk"><PropertyGroup><OutputType>Exe</OutputType><TargetFramework>net10.0</TargetFramework><ImplicitUsings>enable</ImplicitUsings><Nullable>enable</Nullable><NoWarn>CS0649;CS0414;CS8618;CS8602</NoWarn></PropertyGroup><ItemGroup>'+links+'</ItemGroup></Project>')
   result=subprocess.run(['dotnet','run','--project',str(folder/'Picking.csproj'),'--',str(ROOT/'game/assets/world/world.json')],capture_output=True,text=True,timeout=120)
   self.assertEqual(result.returncode,0,result.stdout+result.stderr)
   self.assertIn('Actual nearest world picking',result.stdout)
   print(result.stdout.strip())


if __name__=='__main__':unittest.main()
