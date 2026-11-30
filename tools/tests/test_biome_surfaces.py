"""Biome data must change actual terrain vertices and grass controls coherently."""
import copy
import json
import math
from pathlib import Path
import unittest

from tools import generate_art as art, ground_grass, world_biomes
from tools.expand_world import expand

ROOT=Path(__file__).resolve().parents[2]


class BiomeSurfaceTests(unittest.TestCase):
 @classmethod
 def setUpClass(cls):
  cls.original=json.loads((ROOT/'game/assets/world/world.json').read_text())
  cls.world=world_biomes.compose(copy.deepcopy(cls.original))

 def crop(self,x,z,elevation=0):
  world=copy.deepcopy(self.world)
  world['bounds']=dict(minX=x-.5,maxX=x+.5,minZ=z-.5,maxZ=z+.5,cellSize=1)
  xs,zs=art.terrain_axes(world)
  world['terrain'].update(xs=xs,zs=zs,heights=[elevation]*(len(xs)*len(zs)))
  return world

 def mesh(self,world):
  mesh=art.Mesh();art.terrain(mesh,world);return mesh

 def test_full_authored_expansion_composes_biomes_after_regions_and_water(self):
  expanded=expand(copy.deepcopy(self.original))
  self.assertIn('biomeClimate',expanded)
  primary=[r for r in expanded['biomeRegions'] if r['layer']=='habitat']
  self.assertEqual({r['name'] for r in primary},{r['name'] for r in expanded['regions']})
  self.assertEqual({r['waterId'] for r in expanded['biomeRegions'] if r['layer']=='hydrology'},
                   {r['id'] for r in expanded['water']})
  self.assertEqual(expand(copy.deepcopy(expanded)),expanded)

 def test_real_terrain_vertex_colors_reflect_exposed_temperate_quarry(self):
  world=self.crop(80,-76,15);plain=copy.deepcopy(world);plain.pop('biomeRegions')
  styled=self.mesh(world);baseline=self.mesh(plain)
  self.assertEqual(set(styled.parts),set(baseline.parts))
  color_change=0
  for material,vertices in styled.parts.items():
   for a,b in zip(vertices,baseline.parts[material]):
    self.assertEqual(a[:8],b[:8]);self.assertEqual(a[11],b[11])
    color_change=max(color_change,max(abs(a[i]-b[i]) for i in range(8,11)))
  self.assertGreater(color_change,.025)
  self.assertNotIn('desert',world_biomes.sample(world,80,-76,15)['biomeId'])

 def test_actual_grass_density_uses_exposure_without_changing_positions_or_indices(self):
  world=self.crop(80,-76,15);plain=copy.deepcopy(world);plain.pop('biomeRegions')
  vertices,colors,indices=ground_grass.surface(world)
  old_vertices,old_colors,old_indices=ground_grass.surface(plain)
  self.assertEqual(vertices,old_vertices);self.assertEqual(indices,old_indices)
  self.assertTrue(all(a[0]<b[0]*.7 for a,b in zip(colors,old_colors)))

 def test_water_table_changes_actual_terrain_and_grass_through_serialized_height(self):
  water=self.world['water'][0];x=water['maxX']+1;z=(water['minZ']+water['maxZ'])/2
  low=self.crop(x,z,0);high=self.crop(x,z,4)
  ground=self.mesh(low).parts['grass'];raised=self.mesh(high).parts['grass']
  self.assertGreater(max(abs(a[i]-b[i]) for a,b in zip(ground,raised) for i in range(8,11)),.025)
  lp,lc,li=ground_grass.surface(low);hp,hc,hi=ground_grass.surface(high)
  self.assertEqual(li,hi);self.assertTrue(all(a[1]==0 and b[1]==4 for a,b in zip(lp,hp)))
  self.assertTrue(all(a[0]>b[0]*1.3 for a,b in zip(lc,hc)))
  self.assertTrue(all(a[2]<b[2]-.02 for a,b in zip(lc,hc)))

 def test_actual_surface_fields_stay_finite_and_continuous_at_ecotones(self):
  world=self.crop(-40,20,0);world['bounds'].update(minX=-42,maxX=-38,minZ=19,maxZ=21)
  xs,zs=art.terrain_axes(world);world['terrain'].update(xs=xs,zs=zs,heights=[0]*(len(xs)*len(zs)))
  mesh=self.mesh(world)
  for vertices in mesh.parts.values():
   for a,b,c in zip(vertices[::3],vertices[1::3],vertices[2::3]):
    self.assertTrue(all(math.isfinite(v) for p in (a,b,c) for v in p))
    for left,right in ((a,b),(b,c),(c,a)):
     distance=math.hypot(left[0]-right[0],left[2]-right[2])
     self.assertLess(max(abs(left[i]-right[i]) for i in range(8,11)),.20*distance+1e-8)
  _,colors,_=ground_grass.surface(world)
  self.assertTrue(all(math.isfinite(v) and 0<=v<=1 for color in colors for v in color))

 def test_legacy_geometry_fixture_can_sample_climate_without_hydrology_identities(self):
  world=self.crop(80,-76,15);world.pop('biomeRegions')
  for water in world['water']:water.pop('id',None)
  mesh=self.mesh(world)
  self.assertTrue(mesh.parts['grass'])
  self.assertTrue(all(math.isfinite(v) for p in mesh.parts['grass'] for v in p))


if __name__=='__main__':unittest.main()
