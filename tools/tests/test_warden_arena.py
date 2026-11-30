"""Warden wall relocation: stable world identity, authored footing and sightline."""
import copy
import json
import math
import struct
from pathlib import Path
import unittest
from unittest.mock import patch

from tools import generate_art as art

ROOT=Path(__file__).resolve().parents[2]
OLD_WALL=(29,-25,34,-25)
NEW_WALL=(29,-31,34,-31)
OLD_PAD=dict(minX=27.95,maxX=35.05,minZ=-26.05,maxZ=-23.95)


class WardenArenaTests(unittest.TestCase):
 @classmethod
 def setUpClass(cls):
  cls.world=json.loads((ROOT/'game/assets/world/world.json').read_text())

 def test_authored_wall_moves_to_perimeter_and_keeps_old_level_footing(self):
  self.assertEqual(art.village_relief.BOUNDARY_WALLS[-1],NEW_WALL,
                   'The wall backdrop crosses the Warden silhouette at its old position')
  self.assertIn(OLD_PAD,art.village_relief.RIGID_FOUNDATIONS,
                'Moving masonry must not raise the previous arena shoulder')

 def test_canonical_collision_moves_only_the_existing_wall_identity(self):
  wall=next(p for p in self.world['scenery'] if p['id']==5035)
  self.assertEqual((wall['x'],wall['z']),(31.5,-31))
  self.assertEqual(tuple(wall[k] for k in ('minX','maxX','minZ','maxZ')),(28.5,34.5,-31.5,-30.5))
  self.assertTrue(wall['blocksMovement'])
  self.assertEqual((self.world['warden']['x'],self.world['warden']['z']),(31.5,-26.5))
  self.assertEqual(self.world['bounds'],dict(minX=-120,maxX=120,minZ=-120,maxZ=120,cellSize=1))
  # Existing windup centre, spawn and ordinary dodge endpoint remain clear.
  for x,z in ((30.03,-25.87),(31.5,-26.5),(30.75,-27.75)):
   distance=math.hypot(max(wall['minX']-x,x-wall['maxX'],0),max(wall['minZ']-z,z-wall['maxZ'],0))
   self.assertGreater(distance,2.5,'Relocated wall must clear the actual fight/dodge space')

 def test_other_generated_scenery_ids_and_payloads_do_not_move(self):
  walls=art.village_relief.BOUNDARY_WALLS
  with patch.object(art.village_relief,'BOUNDARY_WALLS',(*walls[:-1],OLD_WALL)):
   before=art.village(copy.deepcopy(self.world),scenery_only=True).scenery
  with patch.object(art.village_relief,'BOUNDARY_WALLS',(*walls[:-1],NEW_WALL)):
   after=art.village(copy.deepcopy(self.world),scenery_only=True).scenery
  self.assertEqual([p for p in before if p['id']!=5035],[p for p in after if p['id']!=5035])
  self.assertEqual(len(before),len(after))

 def test_terrain_pad_preserves_existing_sampled_heights(self):
  walls=art.village_relief.BOUNDARY_WALLS
  pads=tuple(p for p in art.village_relief.RIGID_FOUNDATIONS if p!=OLD_PAD)
  coordinates=[(x/2,z/2) for x in range(40,83) for z in range(-79,-33)]
  with patch.object(art.village_relief,'BOUNDARY_WALLS',(*walls[:-1],OLD_WALL)),patch.object(art.village_relief,'RIGID_FOUNDATIONS',pads):
   before=[round(art.village_relief.height(x,z,self.world),6) for x,z in coordinates]
  after=[round(art.village_relief.height(x,z,self.world),6) for x,z in coordinates]
  self.assertEqual(before,after,'Relocation must leave the authored half-metre terrain samples unchanged')

 def test_actual_wall_geometry_clears_warden_projection_at_default_orbit(self):
  wall=art.Mesh();art.boundary_wall(wall,*art.village_relief.BOUNDARY_WALLS[-1])
  root=(31.5,-26.5)
  # Read the actual current Warden POSITION extents, not a guessed capsule.
  doc=json.loads((ROOT/'game/assets/models/MireWarden.gltf').read_text())
  accessors=[doc['accessors'][p['attributes']['POSITION']] for m in doc['meshes'] for p in m['primitives']]
  bounds=[(min(a['min'][i] for a in accessors),max(a['max'][i] for a in accessors)) for i in range(3)]
  forward=(math.sqrt(.5)*math.cos(math.radians(42)),-math.sin(math.radians(42)),math.sqrt(.5)*math.cos(math.radians(42)))
  right=(-math.sqrt(.5),0,math.sqrt(.5))
  for player_x,player_z in ((29.75,-25.75),(30.75,-27.75)):
   focus=(player_x,.8,player_z);camera=tuple(focus[i]-18*forward[i] for i in range(3))
   def project_x(point):
    relative=tuple(point[i]-camera[i] for i in range(3))
    return sum(relative[i]*right[i] for i in range(3))/sum(relative[i]*forward[i] for i in range(3))
   body=[project_x((root[0]+x,y,root[1]+z)) for x in bounds[0] for y in bounds[1] for z in bounds[2]]
   masonry=[project_x(v[:3]) for vertices in wall.parts.values() for v in vertices]
   self.assertGreater(min(body)-max(masonry),.02,
                      'Actual masonry must leave a visible horizontal gap from the full Warden asset projection')

 def test_exported_village_moves_the_masonry_out_of_the_old_backdrop(self):
  path=ROOT/'game/assets/models/Village.gltf';doc=json.loads(path.read_text())
  buffers=[(path.parent/b['uri']).read_bytes() for b in doc['buffers']]
  positions=[]
  for mesh in doc['meshes']:
   for primitive in mesh['primitives']:
    accessor=doc['accessors'][primitive['attributes']['POSITION']];view=doc['bufferViews'][accessor['bufferView']]
    for i in range(accessor['count']):
     offset=view.get('byteOffset',0)+accessor.get('byteOffset',0)+i*view.get('byteStride',12)
     positions.append(struct.unpack_from('<fff',buffers[view['buffer']],offset))
  def slab(z):return [v for v in positions if 28.99<=v[0]<=34.01 and .73<=v[1]<=.851 and z-.326<=v[2]<=z+.326]
  self.assertEqual(len(slab(-25)),0,'The old gray masonry backdrop must be absent from actual exported vertices')
  self.assertGreater(len(slab(-31)),200,'The actual exported wall remains present at the new perimeter')


if __name__=='__main__':unittest.main()
