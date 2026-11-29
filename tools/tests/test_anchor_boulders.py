import copy
import json
import math
from pathlib import Path
import unittest
from tools import world_density as density,generate_art as art

ROOT=Path(__file__).resolve().parents[2]

class AnchorBoulderChecks(unittest.TestCase):
 def test_anchors_preserve_existing_content_and_have_real_clearance(self):
  original=json.loads((ROOT/'game/assets/world/world.json').read_text());world=density.compose(copy.deepcopy(original))
  existing={p['id']:p for p in original['dressing'] if not p.get('anchor')}
  current={p['id']:p for p in world['dressing']}
  for identifier,p in existing.items():self.assertEqual(p,current[identifier])
  self.assertEqual(world,density.compose(copy.deepcopy(world)))
  anchors=[p for p in world['dressing'] if p.get('anchor')]
  self.assertEqual(len(anchors),len(density.OUTCROPS))
  self.assertEqual({p['id'] for p in anchors},set(range(24000,24000+len(density.OUTCROPS))))
  manifest=json.loads((ROOT/'game/assets/vendor/kaykit/import-manifest.json').read_text())
  b=next(p for p in manifest['environmentBounds'] if p['model']=='rock_single_B.gltf')
  extent=math.hypot((b['max'][0]-b['min'][0])/2,(b['max'][2]-b['min'][2])/2)
  for p in anchors:
   self.assertAlmostEqual(p['radius'],extent*p['scale'],places=5)
   self.assertTrue(1.2<(b['max'][1]-b['min'][1])*p['scale']-p['sink']<2)
   for path in world['paths']:self.assertGreater(art.path_distance(p['x'],p['z'],path),p['radius']+.6)
   for rect in world['water']+world['buildings']:self.assertGreater(art.rectangle_distance(p['x'],p['z'],rect),p['radius']+.5)
   for resident in world['residents']:
    stops=[(s['x'],s['z']) for s in resident.get('routine',[resident])]
    for a,c in zip(stops,stops[1:]+stops[:1]):self.assertGreater(density._segment_distance(p['x'],p['z'],a,c),p['radius']+1.6)

if __name__=='__main__':unittest.main()
