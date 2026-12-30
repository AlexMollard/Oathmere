import copy
import json
from pathlib import Path
import tempfile
import tomllib
import unittest
from tools import generate_art as art,world_density,tree_interactions,presentation_scene

ROOT=Path(__file__).resolve().parents[2]

class TreeInteractionChecks(unittest.TestCase):
 @classmethod
 def setUpClass(cls):
  cls.old=json.loads((ROOT/'game/assets/world/world.json').read_text())
  cls.world=world_density.compose(copy.deepcopy(cls.old))
  cls.labels=art.village(cls.world,scenery_only=True).scenery

 def test_biome_art_keeps_every_authored_tree_envelope_and_identity(self):
  from tools import world_biomes
  world=world_biomes.compose(copy.deepcopy(self.world));before=copy.deepcopy(world)
  old=[p for p in world['dressing'] if p['model'] in ('tree_single_A','tree_single_B')]
  for prop in old:
   visual=tree_interactions.woodland_visual(prop,world)
   self.assertEqual(visual['id'],prop['id']);self.assertEqual((visual['x'],visual['z'],visual['radius']),(prop['x'],prop['z'],prop['radius']))
   expected=world_biomes.sample(world,prop['x'],prop['z'],art.triangulated_ground_height(prop['x'],prop['z'],world))['treeFamily']
   self.assertEqual(visual['model'],'WoodlandTree'+expected)
   for key,value in tree_interactions.picking(prop).items():self.assertAlmostEqual(tree_interactions.picking(visual)[key],value,places=6,msg=str(prop['id'])+'/'+key)
  self.assertEqual(world,before,'Habitat presentation must not mutate authored world records')

 def test_authored_woodland_requires_a_tree_supporting_biome(self):
  from unittest.mock import patch
  prop=next(p for p in self.world['dressing'] if p['model'] in ('tree_single_A','tree_single_B'))
  for family in ('none','unknown'):
   with patch('tools.world_biomes.sample',return_value={'treeFamily':family}):
    with self.assertRaisesRegex(ValueError,'Authored woodland tree .*treeless or unsupported biome'):tree_interactions.woodland_visual(prop,self.world)

 def test_standing_and_depleted_trees_share_the_exact_ground_anchor(self):
  import math
  assets=ROOT/'game/assets';world=self.world
  placements=[p for p in presentation_scene.placements(assets,world) if p['assetVendor']=='woodland']
  scene=tomllib.loads(presentation_scene.scene_additions(assets,world));entities={e['name']:e for e in scene['entities']}
  old={p['id']:p for p in world['dressing']}
  stump=tree_interactions._catalog('kaykit')['tree_single_A_cut.gltf']
  for p in placements:
   id=p['instanceKey'];e=entities['Stump_'+str(id)];scale=e['scale'][0]
   self.assertFalse(e['mesh_renderer_visible']);self.assertTrue(e['mesh_renderer']);self.assertAlmostEqual((stump['max'][1]-stump['min'][1])*scale,.45)
   self.assertAlmostEqual(e['position'][1]+stump['min'][1]*scale,art.triangulated_ground_height(old[id]['x'],old[id]['z'],world),places=6)
   angle=math.radians(e['euler'][1]);c,s=math.cos(angle),math.sin(angle);cx=(stump['min'][0]+stump['max'][0])/2;cz=(stump['min'][2]+stump['max'][2])/2
   self.assertAlmostEqual(e['position'][0]+scale*(c*cx+s*cz),old[id]['x'],places=6);self.assertAlmostEqual(e['position'][2]+scale*(-s*cx+c*cz),old[id]['z'],places=6)

 def test_all_playable_tree_identities_are_authoritative_resources(self):
  self.assertEqual([r for r in self.old['resources'] if not r.get('harvestTree')],[r for r in self.world['resources'] if not r.get('harvestTree')])
  new=[r for r in self.world['resources'] if r.get('harvestTree')]
  self.assertEqual(len(new),682);self.assertEqual(self.world['retiredResources'],[16912]);self.assertEqual(self.world['resourceRevision'],5)
  ids={r['id'] for r in new}
  self.assertEqual(ids,{p['id'] for p in self.world['dressing'] if p['model'] in ('tree_single_A','tree_single_B')}|{p['id'] for p in self.labels if p['name']=='Oak tree'})
  for r in new:
   self.assertTrue(r['name'] and r['examine']);self.assertEqual(r['kind'],'tree');self.assertEqual(r['introducedResourceRevision'],3)
   self.assertTrue(0<r['pickTrunkHeight']<r['pickHeight']);self.assertGreater(r['pickRadius'],0)
   self.assertTrue(0<r['pickTrunkHalfX']<=r['pickHalfX']);self.assertTrue(0<r['pickTrunkHalfZ']<=r['pickHalfZ'])
  self.assertEqual(self.world['resources'],world_density.compose(copy.deepcopy(self.world))['resources'])

 def test_each_imported_plant_has_examine_and_backdrop_trees_are_removed(self):
  labels={p['id']:p for p in self.labels}
  for p in self.world['densityFoliage']:
   self.assertIn(p['id'],labels);self.assertTrue(labels[p['id']]['examine']);self.assertGreater(labels[p['id']]['pickHeight'],0)
  for p in tree_interactions.shore_records(self.world):
   self.assertIn(p['id'],labels);self.assertLessEqual(p['pickBaseY'],-.068)
   for key,value in p.items():
    if key.startswith('pick'):self.assertEqual(labels[p['id']][key],value,(p['id'],key))
   self.assertGreater(p['pickHalfX'],0);self.assertGreater(p['pickHalfZ'],0);self.assertGreater(p['pickHeight'],0)
  for area in self.world['densityAreas']:self.assertEqual(labels[area['id']]['kind'],'ground')
  self.assertEqual(len(labels),len(self.labels))
  placements=presentation_scene.placements(ROOT/'game/assets',self.world)
  self.assertFalse(any(str(p.get('instanceKey','')).startswith('Backdrop_') for p in placements))
  scene=tomllib.loads(presentation_scene.scene_additions(ROOT/'game/assets',self.world))
  # The twenty original oaks keep their entities; each now takes one of several oak shapes.
  self.assertEqual(sum(p['name'].startswith('VillageOak_') for p in scene['prefab_instances']),20)

 def test_shore_pick_volumes_enclose_actual_scene_model_vertices(self):
  from tools.import_kaykit import Asset
  import math
  placements=[p for p in presentation_scene.placements(ROOT/'game/assets',self.world) if p['name'].startswith(('KayKit water lily ','KayKit bank plants '))]
  records=tree_interactions.shore_records(self.world)
  self.assertEqual(len(placements),len(records));self.assertEqual(len(records),50)
  meshes={}
  for placement,record in zip(placements,records):
   model=placement['model']
   if model not in meshes:
    asset=Asset.load(ROOT/'game/assets/vendor/kaykit/environment'/model)
    meshes[model]=[point for mesh in asset.doc['meshes'] for primitive in mesh['primitives'] for point in asset.read(primitive['attributes']['POSITION'])]
   angle=math.radians(placement['yaw']);c,s=math.cos(angle),math.sin(angle);scale=placement['scale'];px,py,pz=placement['position']
   for x,y,z in meshes[model]:
    wx=px+scale*(c*x+s*z);wz=pz+scale*(-s*x+c*z);wy=py+scale*y
    self.assertLessEqual(abs(wx-record['x']),record['pickHalfX']+1e-6)
    self.assertLessEqual(abs(wz-record['z']),record['pickHalfZ']+1e-6)
    self.assertGreaterEqual(wy,record['pickBaseY']-1e-6)
    self.assertLessEqual(wy,record['pickBaseY']+record['pickHeight']+1e-6)

 def test_distant_landscape_contains_no_unreachable_tree_geometry(self):
  mesh=art.Mesh();art.landscape(mesh,self.world)
  self.assertEqual(set(mesh.parts),{'landscape'})
  self.assertTrue(mesh.parts['landscape'])

 def test_trunk_bounds_match_referenced_geometry_at_oblique_yaw(self):
  from tools.import_kaykit import Asset
  for model in ('tree_single_A','tree_single_B'):
   asset=Asset.load(ROOT/'game/assets/vendor/kaykit/environment'/(model+'.gltf'))
   primitive=asset.doc['meshes'][0]['primitives'][0]
   vertices=asset.read(primitive['attributes']['POSITION']);indices=asset.read(primitive['indices'])
   b=tree_interactions._catalog('kaykit')[model+'.gltf'];cx=(b['min'][0]+b['max'][0])/2;cz=(b['min'][2]+b['max'][2])/2
   import math
   for yaw in (0,37,90,219):
    angle=math.radians(yaw);c,s=math.cos(angle),math.sin(angle);scale=4.3
    points=[vertices[i[0]] for i in indices];actual=tree_interactions.trunk_picking(dict(model=model,scale=scale,yaw=yaw))
    self.assertAlmostEqual(actual['pickTrunkHalfX'],max(abs(c*(v[0]-cx)+s*(v[2]-cz)) for v in points)*scale)
    self.assertAlmostEqual(actual['pickTrunkHalfZ'],max(abs(-s*(v[0]-cx)+c*(v[2]-cz)) for v in points)*scale)
  log=next(i for i in self.world['items'] if i['id']=='log');self.assertEqual(log['name'],'Logs')
  for key in ('items','stations','progression','localStories'):
   self.assertNotIn('willow log',json.dumps(self.world[key]).lower())

 def test_shared_village_oak_has_independent_cuttable_canopy_and_trunk(self):
  with tempfile.TemporaryDirectory() as folder:
   tree_interactions.generate_village_oak(Path(folder),self.world)
   prefab=tomllib.loads((Path(folder)/'prefabs/VillageOak.prefab.toml').read_text())
   children=prefab['entities'][1:]
   self.assertTrue(any(p['name'].startswith('Canopy_') for p in children));self.assertTrue(any(p['name'].startswith('Trunk_') for p in children))
   self.assertTrue(all(p['mesh_renderer'] for p in children))

if __name__=='__main__':unittest.main()
