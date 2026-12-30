"""Physical work/house roof silhouettes without changing playable room geometry."""
import json
import hashlib
from pathlib import Path
import tempfile
import tomllib
import unittest

from tools import house_interiors as houses

ROOT=Path(__file__).resolve().parents[2]


def heights(mesh,x,z):
 result=[]
 for vertices in mesh.parts.values():
  for start in range(0,len(vertices),3):
   a,b,c=vertices[start:start+3]
   denominator=(b[2]-c[2])*(a[0]-c[0])+(c[0]-b[0])*(a[2]-c[2])
   if abs(denominator)<1e-9:continue
   u=((b[2]-c[2])*(x-c[0])+(c[0]-b[0])*(z-c[2]))/denominator
   v=((c[2]-a[2])*(x-c[0])+(a[0]-c[0])*(z-c[2]))/denominator
   if u>=-1e-7 and v>=-1e-7 and u+v<=1+1e-7:result.append(u*a[1]+v*b[1]+(1-u-v)*c[1])
 return result


class BuildingSilhouetteTests(unittest.TestCase):
 @classmethod
 def setUpClass(cls):
  cls.world=json.loads((ROOT/'game/assets/world/world.json').read_text())
  # Local north-facing coordinates expose the actual authored roof geometry.
  cls.buildings={b['id']:{**b,'facing':'north'} for b in cls.world['buildings'] if b['id'] in (301,302,303)}

 def test_inn_has_hearth_chimney_and_sheltered_bakery_frontage(self):
  structure,roof=houses.meshes(self.buildings[301])
  rim=max(heights(roof,-2.85,-1.7))
  self.assertGreater(rim,5.1,'inn hearth needs a recognizable chimney silhouette')
  self.assertLess(max(heights(roof,-2.53,-1.7)),rim-.1,'open masonry rim must leave a recessed chimney mouth')
  canopy=heights(roof,0,3.8)
  self.assertTrue(canopy,'bakery frontage needs real projecting shelter')
  self.assertTrue(all(2.35<y<3.2 for y in canopy),'shelter must preserve adult doorway/work clearance')
  self.assertFalse(any(v[2]>3.3 for part in structure.parts.values() for v in part),'no new ground posts or collision outside the original shell')

 def test_inn_chimney_tracks_existing_world_hearth_at_the_real_facing(self):
  building=next(b for b in self.world['buildings'] if b['id']==301)
  _,roof=houses.meshes(building)
  hearth=next(f for f in houses.furniture_records() if f['id']==7004)
  x=(hearth['minX']+hearth['maxX']-building['minX']-building['maxX'])/2
  z=(hearth['minZ']+hearth['maxZ']-building['minZ']-building['maxZ'])/2
  self.assertGreater(max(heights(roof,x,z)),5,'chimney must actually rise above the authored hearth after shell rotation')

 def test_existing_playable_shell_and_furniture_positions_are_unchanged(self):
  original={301:'bd70aeec87e88d85a8aec8e74f59221be65fdc6f7a05baacea1bf6e119e77655',
            302:'aa8a7e3a0ec758820b0645a2d31fc1f7d3191ba66d3962f8a05283dca6324592',
            303:'c723f7cb0f0207397b1cbdaa889fcaa81311837a20f810c9e3ab100f9f787213'}
  for building in self.world['buildings']:
   if building['id'] not in original:continue
   structure,_=houses.meshes(building)
   points=sorted(v[:3] for vertices in structure.parts.values() for v in vertices)
   self.assertEqual(hashlib.sha256(repr(points).encode()).hexdigest(),original[building['id']],
                    'walls, door gaps, floor and furniture must retain baseline physical geometry')

 def test_forge_has_open_ridge_vent_and_dark_masonry_identity(self):
  structure,roof=houses.meshes(self.buildings[303])
  central=heights(roof,0,0)
  self.assertTrue(central)
  self.assertGreater(max(central),4.1,'raised workshop ridge must change the silhouette')
  self.assertFalse(any(3.4<y<3.9 for y in central),'ridge vent must open the main roof, not sit on a sealed gable')
  self.assertNotIn('plaster',structure.parts,'forge walls must read as weathered masonry')
  self.assertIn('stonedark',structure.parts)

 def test_cottage_has_low_hipped_ends_not_the_shared_gable(self):
  _,roof=houses.meshes(self.buildings[302])
  front=max(heights(roof,0,3.0));middle=max(heights(roof,0,0))
  self.assertLess(front,2.85,'domestic roof must slope down toward the front eave')
  self.assertGreater(middle-front,.6)
  self.assertLess(middle,3.7)

 def test_overhead_additions_all_export_as_removable_roof_children(self):
  with tempfile.TemporaryDirectory() as folder:
   houses.generate(Path(folder),{'buildings':list(self.buildings.values())})
   for identifier,b in self.buildings.items():
    prefab=tomllib.loads((Path(folder)/f'prefabs/WillowmereHouse{identifier}.prefab.toml').read_text())
    root,children=prefab['entities'][0],prefab['entities'][1:]
    self.assertEqual(root['name'],f'House_{identifier}')
    for entity in children:
     self.assertTrue(entity['name'].startswith(('Structure_','Roof_','Cutaway_')))
     self.assertEqual(entity['parent'],0)
     self.assertTrue(entity['mesh_renderer'])
     self.assertEqual('Roof_' in entity['name'],'Roof' in entity['mesh']['path'])
    structure,roof=houses.meshes(b)
    height={301:2.55,302:2.45,303:2.60}[identifier]
    self.assertLessEqual(max(v[1]for part in structure.parts.values()for v in part),height+.001)
    self.assertTrue(all(abs(v[0])<3.5 and abs(v[2])<4.2 for part in roof.parts.values()for v in part))

 def test_faces_are_finite_and_have_real_area(self):
  import math
  for b in self.buildings.values():
   for mesh in houses.meshes(b):
    for vertices in mesh.parts.values():
     for start in range(0,len(vertices),3):
      a,b,c=vertices[start:start+3]
      self.assertTrue(all(math.isfinite(n)for v in(a,b,c)for n in v))
      u=[b[i]-a[i]for i in range(3)];v=[c[i]-a[i]for i in range(3)]
      self.assertGreater(sum(n*n for n in(u[1]*v[2]-u[2]*v[1],u[2]*v[0]-u[0]*v[2],u[0]*v[1]-u[1]*v[0])),1e-14)

 def test_all_raised_tile_courses_face_the_sky(self):
  for building in self.buildings.values():
   _,roof=houses.meshes(building)
   for color in ('roof','rooflight'):
    self.assertTrue(all(v[4]>.05 for v in roof.parts[color]),'backface culling must not erase one roof slope')


 def test_plaster_and_boards_wind_the_way_they_face(self):
  # A face wound against its normal is skipped by backface culling and leaves a hole in the house.
  import random
  from tools import gothic_village as gothic
  from tools.generate_art import Mesh
  gable=Mesh();gothic.gable(gable,random.Random(1),7.,4.,3.,5.2,True)
  for mesh in [gable,*(mesh for b in self.buildings.values() for mesh in houses.meshes(b))]:
   for color in ('limewash','planking'):
    vertices=mesh.parts.get(color,())
    for start in range(0,len(vertices),3):
     a,b,c=vertices[start:start+3];u=[b[i]-a[i] for i in range(3)];v=[c[i]-a[i] for i in range(3)]
     cross=(u[1]*v[2]-u[2]*v[1],u[2]*v[0]-u[0]*v[2],u[0]*v[1]-u[1]*v[0])
     self.assertGreater(sum(cross[i]*a[3+i] for i in range(3)),0,(color,a[:3]))


if __name__=='__main__':unittest.main()
