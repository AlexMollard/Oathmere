"""Authored landforms share the actual gameplay triangles and retain level foundations."""
import copy
import json
import math
import importlib.util
from pathlib import Path
import subprocess
import sys
import unittest

from tools import generate_art as art, ground_grass
from tools import village_relief as relief

ROOT=Path(__file__).resolve().parents[2]


class VillageReliefTests(unittest.TestCase):
 @classmethod
 def setUpClass(cls):
  cls.original=json.loads((ROOT/'game/assets/world/world.json').read_text())
  cls.world=copy.deepcopy(cls.original)
  art.prepare_terrain(cls.world)

 def test_import_contract_supports_package_direct_script_and_file_loader(self):
  path=ROOT/'tools/generate_art.py'
  spec=importlib.util.spec_from_file_location('standalone_relief_art',path)
  loaded=importlib.util.module_from_spec(spec);spec.loader.exec_module(loaded)
  self.assertEqual(loaded.terrain_height(-16,-23,self.world),art.terrain_height(-16,-23,self.world))
  for command in ((sys.executable,str(path),'--help'),(sys.executable,'-m','tools.generate_art','--help')):
   result=subprocess.run(command,cwd=ROOT,capture_output=True,text=True,timeout=15)
   self.assertEqual(result.returncode,0,result.stderr)
   self.assertIn('--terrain-only',result.stdout)

 def test_named_landforms_make_meaningful_rises_without_relocating_the_world(self):
  values=[art.terrain_height(x,z,self.world) for x in range(-39,40) for z in range(-39,40)]
  self.assertGreater(max(values),.65)
  self.assertGreater(sum(h>.25 for h in values),450)
  self.assertTrue(all(0<=h<1.75 for h in values))
  self.assertGreaterEqual(len(relief.RISES),4)
  self.assertTrue(all(isinstance(p[0],str) and p[0] for p in relief.RISES))
  for key in self.original:
   if key!='terrain':self.assertEqual(self.original[key],self.world[key],key)
  self.assertEqual(self.original['terrain']['xs'],self.world['terrain']['xs'])
  self.assertEqual(self.original['terrain']['zs'],self.world['terrain']['zs'])

 def assert_level(self,x,z):
  self.assertEqual(art.terrain_height(x,z,self.world),0,(x,z))
  self.assertAlmostEqual(art.triangulated_ground_height(x,z,self.world),0,places=6,msg=str((x,z)))

 def test_height_is_independent_of_missing_or_stale_generated_scenery(self):
  empty={**self.world,'scenery':[]}
  stale={**self.world,'scenery':[dict(name='Village well',x=27,z=-10,radius=100)]}
  for x in range(-39,40,2):
   for z in range(-39,40,2):
    expected=art.terrain_height(x,z,self.world)
    self.assertEqual(art.terrain_height(x,z,empty),expected)
    self.assertEqual(art.terrain_height(x,z,stale),expected)

 def test_complete_starter_houses_and_full_door_approaches_stay_level(self):
  for b in self.world['buildings']:
   if b['id'] not in (301,302,303):continue
   for i in range(17):
    for j in range(17):self.assert_level(b['minX']-1+i*.5,b['minZ']-1+j*.5)
   cx=(b['minX']+b['maxX'])/2;cz=(b['minZ']+b['maxZ'])/2
   dx,dz={'north':(0,1),'south':(0,-1),'east':(1,0),'west':(-1,0)}[b['facing']]
   for along in (0,.5,1,1.5,2,2.5,3):
    for across in (-1.4,-.7,0,.7,1.4):self.assert_level(cx+dx*(3+along)-dz*across,cz+dz*(3+along)+dx*across)

 def test_workstations_paths_and_bank_willows_keep_their_working_surface(self):
  for station in self.world['stations']:
   for i in range(16):
    angle=i*math.tau/16
    self.assert_level(station['x']+2*math.cos(angle),station['z']+2*math.sin(angle))
  for water in self.world['water'][:1]:
   for i in range(25):
    x=water['minX']+(water['maxX']-water['minX'])*i/24
    for z in (water['minZ']-2,water['minZ'],water['maxZ'],water['maxZ']+2):self.assert_level(x,z)
  for resource in self.world['resources']:
   if resource.get('visual')=='village_oak' or resource['id']<=3:
    for dx,dz in ((0,0),(.4,.4),(-.4,-.4)):
     x,z=resource['x']+dx,resource['z']+dz
     # Trees added later stand on the old shoulders' faint outer edge; under three centimetres their roots hide it.
     if resource.get('villageTree'):self.assertLess(art.terrain_height(x,z,self.world),.03,(x,z))
     else:self.assert_level(x,z)
  for path in self.world['paths']:
   points=path.get('points')
   if not points:points=[(path['minX'],path['minZ']),(path['maxX'],path['maxZ'])]
   for a,b in zip(points,points[1:]):
    for i in range(11):
     x=a[0]+(b[0]-a[0])*i/10;z=a[1]+(b[1]-a[1])*i/10
     if abs(x)<38 and abs(z)<38:self.assert_level(x,z)

 def test_authored_surface_is_continuous_and_has_bounded_real_triangle_slopes(self):
  maximum=0
  terrain=self.world['terrain'];xs,zs=terrain['xs'],terrain['zs'];hs=terrain['heights'];nx=len(xs)
  for j,(z,z1) in enumerate(zip(zs,zs[1:])):
   for i,(x,x1) in enumerate(zip(xs,xs[1:])):
    if max(abs(x),abs(x1),abs(z),abs(z1))>40:continue
    a,b,c,d=(hs[v*nx+u] for u,v in ((i,j),(i,j+1),(i+1,j+1),(i+1,j)))
    maximum=max(maximum,math.hypot((c-b)/(x1-x),(b-a)/(z1-z)),math.hypot((d-a)/(x1-x),(c-d)/(z1-z)))
    for xx,zz in ((x,z),(x1,z1),(x+.00001,z+.00001)):
     left=art.triangulated_ground_height(xx-.000001,zz,self.world)
     right=art.triangulated_ground_height(xx+.000001,zz,self.world)
     self.assertLess(abs(left-right),.000002)
  self.assertLess(maximum,.6,maximum)

 def test_grass_and_rendered_terrain_use_the_serialized_lattice(self):
  mesh=art.Mesh();art.terrain(mesh,self.world)
  offsets={'grass':0,'terrain_earth':.012,'terrain_path':.024,'terrain_rock':.036}
  for material,vertices in mesh.parts.items():
   if material not in offsets:continue
   for vertex in vertices:self.assertAlmostEqual(vertex[1]-offsets[material],art.triangulated_ground_height(vertex[0],vertex[2],self.world),places=6)
  vertices,_,_=ground_grass.surface(self.world)
  self.assertTrue(any(y>.65 and abs(x)<40 and abs(z)<40 for x,y,z in vertices))
  for x,y,z in vertices:self.assertAlmostEqual(y,art.triangulated_ground_height(x,z,self.world),places=12)

 def test_real_baked_props_keep_full_foundations_and_decor_moves_as_rigid_groups(self):
  for name,x,z,size in (('barrel',14.7,-.8,.8),('well',-2.5,.5,1.4),('crate',8.42,-.85,.9),('sign',14,6.8,.6)):
   for dx in (-size,0,size):
    for dz in (-size,0,size):self.assert_level(x+dx,z+dz)
  flat=copy.deepcopy(self.world);terrain=flat['terrain'];nx=len(terrain['xs'])
  for j,z in enumerate(terrain['zs']):
   for i,x in enumerate(terrain['xs']):
    if abs(x)<=40 and abs(z)<=40:terrain['heights'][j*nx+i]=0
  raised=art.village(self.world);baseline=art.village(flat)
  for material,vertices in raised.parts.items():
   if material not in ('grass','terrain_earth','terrain_path','terrain_rock','leaflight','flower','sedge'):
    self.assertEqual(vertices,baseline.parts[material],material+' must retain its complete rigid level foundation')
    for vertex in set(v[:3] for v in vertices if v[1]<=.25 and abs(v[0])<40 and abs(v[2])<40):
     self.assertAlmostEqual(art.triangulated_ground_height(vertex[0],vertex[2],self.world),0,places=6,
                            msg=str((material,vertex))+' must not acquire floating or buried footing vertices')
  moved=0;highest=0
  for material in ('leaflight','flower','sedge'):
   self.assertEqual(len(raised.parts.get(material,[])),len(baseline.parts.get(material,[])))
   for a,b in zip(raised.parts.get(material,[]),baseline.parts.get(material,[])):
    self.assertEqual((a[0],a[2],a[3:]),(b[0],b[2],b[3:]))
    dy=a[1]-b[1];self.assertGreaterEqual(dy,-1e-8);highest=max(highest,dy);moved+=dy>.05
  self.assertGreater(moved,100);self.assertGreater(highest,.25)
  patch=art.Mesh();patch.box((20,.5,20),(1,1,1),'stone');original=copy.deepcopy(patch.parts)
  target=art.Mesh();relief.ground_patch(target,patch,.75)
  for material,vertices in original.items():
   for before,after in zip(vertices,target.parts[material]):
    self.assertAlmostEqual(after[1]-before[1],.75)
    self.assertEqual((before[0],before[2],before[3:]),(after[0],after[2],after[3:]))


if __name__=='__main__':unittest.main()
