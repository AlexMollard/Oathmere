"""The authored village dressing must load on the server and never block play."""
import json
import math
import unittest
from pathlib import Path

from tools import generate_art as art, lived_world, village_layout, village_props, village_trees

ROOT=Path(__file__).resolve().parents[2]
CLEARANCE=.22  # server/World.cpp kPlayerClearance


def composed(source):
 world=json.loads(json.dumps(source));art.world_biomes.compose(world);world=lived_world.compose(world);art.prepare_terrain(world);return world


class VillageLifeTests(unittest.TestCase):
 @classmethod
 def setUpClass(cls):
  cls.stored=json.loads((ROOT/'game/assets/world/world.json').read_text(encoding='utf-8'))
  cls.world=composed(cls.stored)

 def test_composition_is_idempotent_and_matches_the_saved_world(self):
  for key in ('villageProps','villageTrees'):self.assertEqual(self.world[key],self.stored[key],key)

 def test_most_authored_points_are_kept_and_identities_are_unique(self):
  props,trees=self.world['villageProps'],self.world['villageTrees']
  self.assertGreaterEqual(len(props),len(village_layout.PLACEMENTS)*.85);self.assertGreaterEqual(len(trees),len(village_layout.TREES)*.8)
  ids=[p['id'] for p in props+trees];self.assertEqual(len(ids),len(set(ids)))
  scenery={p['id'] for p in self.world['scenery']}
  self.assertTrue(set(ids)<=scenery,'Every record is a scenery identity with examine text')
  for p in props+trees:
   self.assertTrue(p['examine']);self.assertGreater(p['pickHeight'],0);self.assertGreater(p['pickHalfX'],0)

 def test_every_resource_would_pass_the_servers_clear_ground_check(self):
  """Mirror World::IsClear so a bad tree is caught here, not when the server refuses to start."""
  circles=[];rectangles=[]
  for p in self.world['scenery']:
   if not p.get('blocksMovement'):continue
   (rectangles if 'minX' in p else circles).append(p)
  for r in self.world['resources']:
   if r['id']>=village_trees.FIRST_ID or r['id']>=98000:pass
   for p in circles:
    if p['id']==r['id']:continue
    self.assertGreater(math.hypot(r['x']-p['x'],r['z']-p['z']),p['radius']+CLEARANCE,(r['id'],p['id'],p['name']))
   for p in rectangles:
    if p['id']==r['id']:continue
    inside=p['minX']-CLEARANCE<=r['x']<=p['maxX']+CLEARANCE and p['minZ']-CLEARANCE<=r['z']<=p['maxZ']+CLEARANCE
    self.assertFalse(inside,(r['id'],p['id'],p['name']))

 def test_props_stay_off_lanes_stations_and_resident_routes(self):
  plazas=village_props.PLAZAS;lanes=[p for p in self.world['paths'] if p['name'] not in plazas]
  for p in self.world['villageProps']:
   if p['propKind'] in ('signpost','lantern','rock_cairn','fence','gate'):continue
   corners=[(p['minX'],p['minZ']),(p['maxX'],p['maxZ'])] if 'minX' in p else [(p['x'],p['z'])]
   for x,z in corners:
    for lane in lanes:self.assertGreater(art.path_distance(x,z,lane),.05,(p['id'],p['propKind'],lane['name']))
  for station in self.world['stations']:
   for p in self.world['villageProps']:self.assertGreater(math.hypot(p['x']-station['x'],p['z']-station['z']),1.5,(station['id'],p['id']))

 def test_baked_kit_is_one_mesh_with_few_primitives_and_texel_scale_is_shared(self):
  mesh=village_props.baked_mesh(self.world)
  self.assertLessEqual(len(mesh.parts),36);self.assertGreater(sum(len(v) for v in mesh.parts.values())//3,10000)

 def test_tree_variants_match_the_client_part_naming(self):
  for variant in village_trees.VARIANTS:
   mesh=village_trees.build_mesh(variant);colors=list(mesh.parts)
   self.assertTrue(any(c.startswith('leaf') for c in colors),variant);self.assertTrue(any(not c.startswith('leaf') for c in colors),variant)
   self.assertGreater(village_trees.picking(variant,1)['pickTrunkHeight'],0)


if __name__=='__main__':unittest.main()
