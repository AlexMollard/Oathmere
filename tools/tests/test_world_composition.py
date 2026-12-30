import copy
import json
import math
from pathlib import Path
import unittest
from tools import generate_art as art, ground_grass, lived_world, presentation_scene, progression

ROOT=Path(__file__).resolve().parents[2]


class WorldCompositionTests(unittest.TestCase):
 @classmethod
 def setUpClass(cls):
  cls.original=json.loads((ROOT/'game/assets/world/world.json').read_text())
  cls.world=progression.grade(lived_world.compose(copy.deepcopy(cls.original)))

 def test_authored_destinations_and_working_vignettes_have_real_meshes_and_examines(self):
  props=self.world['compositionProps']
  self.assertGreaterEqual(len(props),20)
  for theme in ('ration','netmaker','carter','Greywatch','Warden','bank'):
   self.assertTrue(any(theme.lower() in p['name'].lower() for p in props),theme)
  labels={p['id']:p for p in art.village(self.world,scenery_only=True).scenery}
  meshes={p['instanceKey']:p for p in presentation_scene.placements(ROOT/'game/assets',self.world)}
  for p in props:
   self.assertIn(p['id'],labels)
   self.assertIn(p['id'],meshes)
   self.assertEqual(p['description'],labels[p['id']]['examine'])
   self.assertTrue((ROOT/'game/assets/vendor/kaykit/environment'/meshes[p['id']]['model']).is_file())

 def test_composition_leaves_roads_routines_water_and_existing_identities_alone(self):
  base={**self.world,'scenery':[p for p in self.world['scenery'] if not p.get('composition')]}
  clear=lived_world._blocks(base)
  reed_clear=lived_world._blocks({**base,'water':[]})
  for p in self.world['compositionProps']:
   clearance=reed_clear if p['model']=='waterplant_A' else clear
   for i in range(12):
    t=i*math.tau/12
    self.assertTrue(clearance(p['x']+math.cos(t)*p['radius'],p['z']+math.sin(t)*p['radius']),p['name'])
   for path in self.world['paths']:
    self.assertGreater(art.path_distance(p['x'],p['z'],path),p['radius']+.35,p['name'])
   for resident in self.world['residents']:
    stops=resident.get('routine',[resident])
    for a,b in zip(stops,stops[1:]+stops[:1]):
     self.assertGreater(lived_world._segment_clearance(p['x'],p['z'],a,b),p['radius']+.8,p['name'])
   self.assertGreater(math.hypot(p['x']-29,p['z']+29),9.5+p['radius'],p['name'])
   for station in self.world['stations']:
    self.assertGreater(math.hypot(p['x']-station['x'],p['z']-station['z']),p['radius']+2,p['name'])
  old={p['id']:p for p in self.original['resources']}
  self.assertEqual(old,{p['id']:p for p in self.world['resources']})
  self.assertEqual(self.original['water'],self.world['water'])
  self.assertEqual(self.original['terrain']['hills'],self.world['terrain']['hills'])

 def test_surface_roles_are_continuous_and_leave_ground_height_unchanged(self):
  quarry=art.surface_composition(80,-78,self.world)
  meadow=art.surface_composition(0,30,self.world)
  arena=art.surface_composition(29,-29,self.world)
  self.assertGreater(quarry[2],meadow[2])
  self.assertGreater(arena[1],meadow[1])
  self.assertLess(ground_grass.growth(29,-29,self.world)[0],ground_grass.growth(0,30,self.world)[0]*.5)
  for x,z in ((80,-78),(29,-29),(-10,-80)):
   a=art.surface_composition(x,z,self.world)
   b=art.surface_composition(x+.001,z,self.world)
   self.assertLess(max(abs(u-v) for u,v in zip(a,b)),.001)
   self.assertEqual(art.terrain_height(x,z,self.original),art.terrain_height(x,z,self.world))

 def test_quarry_exposure_uses_existing_natural_rock_not_paving(self):
  world={'bounds':dict(minX=78,maxX=84,minZ=-81,maxZ=-75),'terrain':{'hills':[]},'water':[],'paths':[]}
  mesh=art.Mesh();art.terrain(mesh,world)
  self.assertIn('terrain_rock',mesh.parts)
  self.assertEqual(art.TEXTURES['terrain_rock'],'rock')
  self.assertNotEqual(art.TEXTURES['terrain_rock'],art.TEXTURES['terrain_path'])
  samples={}
  for vertex in mesh.parts['terrain_rock']:
   self.assertTrue(all(math.isfinite(v) for v in vertex))
   self.assertAlmostEqual(vertex[1],art.terrain_height(vertex[0],vertex[2],world)+.036)
   key=(vertex[0],vertex[2])
   self.assertEqual(samples.setdefault(key,vertex[8:12]),vertex[8:12])


if __name__=='__main__':unittest.main()
