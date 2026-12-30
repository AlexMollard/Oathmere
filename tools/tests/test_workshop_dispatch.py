"""Compile the actual house lifecycle and production station/context pick methods."""
from pathlib import Path
import subprocess
import tempfile
import unittest
from tools.tests.test_enemy_interest_dispatch import method

ROOT=Path(__file__).resolve().parents[2]


class WorkshopDispatchTests(unittest.TestCase):
 def test_actual_visibility_lifecycle_and_picking(self):
  houses=(ROOT/'game/scripts/OathmereHouses.cs').read_text()
  client=(ROOT/'game/scripts/OathmereClient.cs').read_text()
  inventory=(ROOT/'game/scripts/OathmereInventory.cs').read_text()
  fixture=(ROOT/'tools/tests/fixtures/WorkshopCutawayHarness.cs').read_text()
  occupancy=method(houses,'private void UpdateHouses(float deltaTime,float simulationDeltaTime)')
  occupancy=occupancy[occupancy.index('{')+1:occupancy.index('\t\tResidentMovingCount=')]
  foes=(ROOT/'game/scripts/OathmereFoes.cs').read_text(encoding='utf-8')
  replacements={
   'FOES':'\n'.join(next(line for line in foes.splitlines() if start in line) for start in ('Vector3 BeastBody=','List<Foe> foes=','private bool EnemyAlive('))+'\n'+method(foes,'private bool TryFoe(')+'\n'+method(foes,'private bool DescribeFoe(')+'\n'+'\n'.join(next(line for line in client.splitlines() if start in line) for start in ('static string GatherVerb(','static string SpentText(')),
   'HOUSE_TYPES':method(houses,'private sealed class HouseWall')+'\n'+method(houses,'private sealed class VillageHouse'),
   'HOUSE_CONSTANTS':next(line for line in houses.splitlines() if 'const float RoofHysteresis' in line),
   'DISCOVER':method(houses,'private static void DiscoverHouseRoof'),
   'CUTAWAYS':method(houses,'private void UpdateHouseCutaways'),
   'WALL_PICK':method(houses,'private bool TryWorkshopWallPick'),
   'RESET':method(houses,'private void ResetHouses'),
   'PICK':next(line for line in client.splitlines() if 'HumanBody=' in line)+'\n'+method(client,'private void Pick()'),
   'SOCIAL_BODY':method((ROOT/'game/scripts/OathmereSocialMap.cs').read_text(),'private bool TrySocialPlayer('),
   'SCENERY_PICK':method(inventory,'private SceneryInfo? PickSceneryVolume'),
   'OCCUPANCY':occupancy,
  }
  for key,value in replacements.items():fixture=fixture.replace('/* '+key+' */',value)
  self.assertIn('UpdateCamera(deltaTime);\n\t\tUpdateHouseCutaways();\n\t\tUpdateCanopies',client)
  with tempfile.TemporaryDirectory(prefix='workshop-dispatch-',dir=ROOT/'.temp') as directory:
   folder=Path(directory);(folder/'Program.cs').write_text('using System.Diagnostics.CodeAnalysis;\n'+fixture,encoding='utf-8')
   links=''.join(f'<Compile Include="{(ROOT/path).as_posix()}" />' for path in ('game/scripts/PerspectiveCameraMath.cs','game/scripts/WorldInteractionMath.cs','game/scripts/OathmereWorldPicking.cs'))
   (folder/'Workshop.csproj').write_text('<Project Sdk="Microsoft.NET.Sdk"><PropertyGroup><OutputType>Exe</OutputType><TargetFramework>net10.0</TargetFramework><ImplicitUsings>enable</ImplicitUsings><Nullable>enable</Nullable><NoWarn>CS0649;CS0414</NoWarn></PropertyGroup><ItemGroup>'+links+'</ItemGroup></Project>')
   result=subprocess.run(['dotnet','run','--project',str(folder/'Workshop.csproj')],capture_output=True,text=True,timeout=120)
   self.assertEqual(result.returncode,0,result.stdout+result.stderr)
   self.assertIn('Actual workshop visibility/picking:',result.stdout)


if __name__=='__main__':unittest.main()
