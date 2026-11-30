"""Workshop-only upper shell separation and the actual baseline hearth sight ray."""
import json
import math
from pathlib import Path
import unittest

from tools import house_interiors as houses
from tools import generate_adventure_art as adventure
from tools.tests.test_house_interiors import covers

ROOT=Path(__file__).resolve().parents[2]


def hit(mesh,origin,target):
 direction=[target[i]-origin[i] for i in range(3)]
 def cross(a,b):return [a[1]*b[2]-a[2]*b[1],a[2]*b[0]-a[0]*b[2],a[0]*b[1]-a[1]*b[0]]
 def dot(a,b):return sum(x*y for x,y in zip(a,b))
 for part in mesh.parts.values():
  for index in range(0,len(part),3):
   a,b,c=part[index:index+3];e=[b[i]-a[i] for i in range(3)];f=[c[i]-a[i] for i in range(3)]
   p=cross(direction,f);det=dot(e,p)
   if abs(det)<1e-9:continue
   t=[origin[i]-a[i] for i in range(3)];u=dot(t,p)/det;q=cross(t,e);v=dot(direction,q)/det
   distance=dot(f,q)/det
   if u>=0 and v>=0 and u+v<=1 and 1e-6<distance<1-1e-6:return True
 return False


class WorkshopCutawayTests(unittest.TestCase):
 def setUp(self):
  self.world=json.loads((ROOT/'game/assets/world/world.json').read_text())
  self.building=next(b for b in self.world['buildings'] if b['id']==303)

 def test_workshop_split_preserves_exterior_and_floor_but_clears_baseline_ray(self):
  full,_=houses.meshes(self.building)
  sides={};lower,_=houses.meshes(self.building,cutaways=sides)
  self.assertEqual(set(sides),{'West','East','North','South'})
  self.assertTrue(covers(lower,1,.04,0,0))
  # Scan actual outer wall planes above/below cut: the visible union keeps the
  # same openings/exterior, while the lower wall alone stops at seated height.
  for axis in (0,2):
   for plane in (-3,3):
    for along in (-2,-1,0,1,2):
     for y in (.14,.5,1,1.8,2.4):
      u,v=(y,along) if axis==0 else (along,y)
      self.assertEqual(covers(full,axis,plane,u,v),any(covers(m,axis,plane,u,v) for m in (lower,*sides.values())))
  self.assertTrue(all(v[1]>=.75-1e-7 for mesh in sides.values() for part in mesh.parts.values() for v in part))
  # Actual settled-smelt camera/coal ray in house-local coordinates, not an
  # assumed frontal camera. Before hits the near upper wall; after does not.
  origin=(-9.9293202045,12.8843509145,-10.3284181339)
  target=(1,.32,-1.36)
  self.assertTrue(hit(full,origin,target))
  self.assertFalse(any(hit(m,origin,target) for m in (lower,sides['East'],sides['South'])))
  coals=adventure.furnace().parts['gold']
  target=tuple(sum(v[i] for v in coals)/len(coals)+(1,0,-1.5)[i] for i in range(3))
  self.assertFalse(any(hit(m,origin,target) for m in (lower,sides['East'],sides['South'])),
                   'the actual rotated coal landmark must clear the retained shell too')
  other={};houses.meshes({**self.building,'id':302},cutaways=other)
  self.assertEqual(other,{})

 def test_west_facing_hearth_stays_in_existing_collision_and_tray_is_fixed(self):
  mesh=adventure.furnace();points=[v for p in mesh.parts.values() for v in p]
  for v in points:
   self.assertTrue(all(math.isfinite(x) for x in v))
   self.assertTrue(-.710001<=v[0]<=1.115001 and -.630001<=v[2]<=.560001)
  # The actual arch front faces west (toward the worker), at readable height.
  self.assertTrue(any(v[0]<-.6 and .6<v[1]<1.1 and v[3]<-.9 for v in mesh.parts['stone']))
  self.assertLess(sum(v[0] for v in mesh.parts['gold'])/len(mesh.parts['gold']),-.15)
  tray=mesh.parts['woodlight']
  self.assertAlmostEqual(min(v[0] for v in tray),.765)
  self.assertAlmostEqual(max(v[0] for v in tray),1.115)


if __name__=='__main__':unittest.main()
