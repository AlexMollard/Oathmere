import json
from pathlib import Path
import tomllib
import unittest
from tools.presentation_scene import scene_additions

ROOT=Path(__file__).resolve().parents[2]

class WoodlandMaterialChecks(unittest.TestCase):
 def test_canopy_material_is_muted_without_changing_trunk_assets(self):
  world=json.loads((ROOT/'game/assets/world/world.json').read_text())
  entities=tomllib.loads(scene_additions(ROOT/'game/assets',world))['entities']
  trunks={p['name'].removeprefix('Trunk_'):p for p in entities if p['name'].startswith('Trunk_')}
  canopies={p['name'].removeprefix('Canopy_'):p for p in entities if p['name'].startswith('Canopy_')}
  self.assertEqual(trunks.keys(),canopies.keys());self.assertGreater(len(canopies),600)
  for key,canopy in canopies.items():
   trunk=trunks[key]
   self.assertEqual(trunk['position'],canopy['position']);self.assertEqual(trunk['scale'],canopy['scale'])
   self.assertEqual(trunk['mesh']['path'],canopy['mesh']['path'])
   self.assertEqual((trunk['mesh']['index'],canopy['mesh']['index']),(0,1))
   self.assertIn('albedo',trunk['material']);self.assertNotIn('albedo',canopy['material'])
   r,g,b,a=canopy['material']['base_color'];self.assertTrue(0<b<r<g<.25);self.assertLess(g/r,1.6);self.assertEqual(a,1)
  self.assertEqual(scene_additions(ROOT/'game/assets',world),scene_additions(ROOT/'game/assets',world))

if __name__=='__main__':unittest.main()
