import hashlib
import json
from pathlib import Path
import tomllib
import unittest

from tools.presentation_scene import atmosphere, placements, scene_preamble, scene_additions

ROOT=Path(__file__).resolve().parents[2]

class PresentationChecks(unittest.TestCase):
 def test_imported_dressing_leaves_metric_buildings_to_authored_geometry(self):
  world_path=ROOT/'game/assets/world/world.json';before=hashlib.sha256(world_path.read_bytes()).digest()
  world=json.loads(world_path.read_text());assets=ROOT/'game/assets';models=placements(assets,world)
  buildings=[m for m in models if m.get('plot')]
  self.assertEqual(len(buildings),0)
  self.assertFalse(any(m['model'].startswith('building_') for m in models))
  self.assertEqual(before,hashlib.sha256(world_path.read_bytes()).digest())
 def test_atmosphere_has_warm_key_cool_fill_and_bounded_depth(self):
  a=atmosphere();self.assertGreater(a['sun_color'][0],a['sun_color'][2]*1.3)
  self.assertGreater(a['ambient'][2],a['ambient'][0]);self.assertLess(max(a['ambient']),.3)
  self.assertTrue(.002<=a['fog_density']<=.02 and 0<a['fog_max_opacity']<.9)
  self.assertTrue(a['volumetric_fog'] and 0<a['volumetric_intensity']<=4)
  self.assertTrue(0<a['cloud_coverage']<.8)
 def test_scene_uses_portable_textures_and_finite_sparse_lights(self):
  assets=ROOT/'game/assets';world=json.loads((assets/'world/world.json').read_text())
  scene=tomllib.loads(scene_preamble()+scene_additions(assets,world))
  lights=[e for e in scene['entities'] if 'point_light' in e]
  homes=[b for b in world['buildings'] if 310<=b['id']<=316 and b.get('enterable')]
  lanterns=[e for e in lights if e['name'].startswith('Warm lantern ')]
  self.assertEqual(len(lights)-len(lanterns),5+len(homes),'Five village lights and one small doorway light per countryside home')
  self.assertTrue(0<len(lanterns)<=20,'Every lit lantern post casts one light, within the browser budget')
  for e in scene['entities']:
   if 'mesh' in e:
    path=e['mesh']['path'];self.assertTrue(path.startswith(('project://assets/vendor/kaykit/','project://assets/vendor/kenney_nature/','project://assets/vendor/quaternius_nature/')) or path in {'project://assets/models/'+n+'.gltf' for n in ('WoodlandTreeB_Lod1','GreywatchBeacon','WardenWestWard','WardenEastWard','VillageDressing')})
    self.assertTrue((ROOT/'game'/path.removeprefix('project://')).is_file())
    material=e['material']
    if '/quaternius_nature/' in path:
     self.assertEqual(material.get('foliage',False),e['name'].startswith('Canopy_'));self.assertFalse(material.get('baked_lighting',False))
     self.assertTrue(material['vertex_color']);self.assertTrue(material['alpha_mask']);self.assertTrue(material['double_sided']);self.assertAlmostEqual(material['alpha_cutoff'],.2,places=6)
     self.assertIn('albedo',material);self.assertTrue((ROOT/'game'/material['albedo'].removeprefix('project://')).is_file())
    elif '/kenney_nature/' in path or e['name'].startswith('Canopy_'):
     self.assertEqual(material['metallic'],0);self.assertGreaterEqual(material['roughness'],.88)
     self.assertNotIn('albedo',material,'Canopy and Kenney foliage use opaque, texture-free materials')
    else:
     if e['name'].startswith('Stump_'):self.assertFalse(material.get('foliage',False))
     if not path.endswith('/VillageDressing.gltf'):self.assertIn('albedo',material)
     if 'albedo' in material:self.assertTrue((ROOT/'game'/material['albedo'].removeprefix('project://')).is_file())
   if 'point_light' in e:
    self.assertTrue(0<e['point_light']['radius']<=8 and not e['point_light']['shadow'])

if __name__=='__main__':unittest.main()
