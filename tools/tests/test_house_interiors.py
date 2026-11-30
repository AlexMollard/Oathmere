"""Real passage, metric furniture and separately removable roofs on the same map."""
import json
from pathlib import Path
import tempfile
import tomllib
import unittest

from tools import house_interiors as houses

ROOT=Path(__file__).resolve().parents[2]

def covers(mesh,axis,plane,u,v):
 axes=[i for i in range(3) if i!=axis]
 for vertices in mesh.parts.values():
  for index in range(0,len(vertices),3):
   face=vertices[index:index+3]
   if not all(abs(p[axis]-plane)<1e-6 for p in face):continue
   points=[(p[axes[0]],p[axes[1]]) for p in face]
   cross=lambda a,b,c:(b[0]-a[0])*(c[1]-a[1])-(b[1]-a[1])*(c[0]-a[0])
   sides=[cross(a,b,(u,v)) for a,b in zip(points,points[1:]+points[:1])]
   if min(sides)>=-1e-7 or max(sides)<=1e-7:return True
 return False

class HouseInteriorTests(unittest.TestCase):
 def setUp(self):self.world=json.loads((ROOT/'game/assets/world/world.json').read_text())

 def test_all_facings_have_clear_adult_door_and_hollow_room(self):
  for facing,axis,plane in (('north',2,3),('east',0,3),('south',2,-3),('west',0,-3)):
   building={**self.world['buildings'][0],'facing':facing}
   structure,roof=houses.meshes(building)
   for across in (-.65,0,.65):
    self.assertFalse(covers(structure,axis,plane,across,1) if axis==2 else covers(structure,axis,plane,1,across),facing)
   # Roof removal must leave open headroom over a clear room centre.
   self.assertFalse(any(abs(v[0])<.6 and abs(v[2])<.6 and .1<v[1]<2.1 for part in structure.parts.values() for v in part))
   self.assertTrue(roof.parts)

 def test_doorway_lintel_and_floor_are_not_missing_with_roof_hidden(self):
  building={**self.world['buildings'][0],'facing':'north'}
  structure,_=houses.meshes(building)
  self.assertTrue(covers(structure,2,3,0,2.3))
  self.assertTrue(covers(structure,1,.04,0,0))

 def test_room_floor_is_above_opaque_terrain_to_prevent_z_fighting(self):
  # Grass remains at0 and the highest feathered path overlay is .024 beneath
  # doorway margins. Every upward-facing room floor clears both.
  for building in self.world['buildings']:
   structure,_=houses.meshes(building)
   floor=[v for v in structure.parts['woodlight'] if v[4]>.999 and
          abs(v[0])>2.7 and abs(v[2])>2.7 and v[1]<.1]
   self.assertTrue(floor)
   self.assertTrue(all(.034<=v[1]<=.05 for v in floor),
                   'room floor must clear terrain without lifting furniture/boots appreciably')

 def test_furniture_matches_authoritative_nonoverlapping_room_obstacles(self):
  records=houses.furniture_records();self.assertEqual(len(records),13)
  self.assertEqual(len({r['id'] for r in records}),13)
  for record in records:
   self.assertTrue(record['blocksMovement'])
   self.assertLess(record['minX'],record['maxX']);self.assertLess(record['minZ'],record['maxZ'])
  # Adult bed is a two-metre bed; chairs are genuinely seat-sized.
  bed=next(r for r in records if r['id']==7006)
  self.assertAlmostEqual(bed['maxZ']-bed['minZ'],2)
  chair=next(r for r in records if r['id']==7002)
  self.assertAlmostEqual(chair['maxX']-chair['minX'],.45)

 def test_crafting_collision_proxies_have_explicit_interaction_aliases_only(self):
  records=houses.furniture_records()
  self.assertEqual({r['id']:r['interactionTarget'] for r in records if 'interactionTarget' in r},{7010:602,7011:601})
  for record,authored in zip(records,houses.FURNITURE):
   identifier,house,name,x0,x1,z0,z1=authored
   self.assertEqual((record['id'],record['minX'],record['maxX'],record['minZ'],record['maxZ']),(identifier,x0,x1,z0,z1))
   self.assertTrue(record['blocksMovement'])

 def test_export_roof_children_are_independently_named_and_prefabs_grounded(self):
  with tempfile.TemporaryDirectory() as directory:
   houses.generate(Path(directory),self.world)
   for identifier in (301,302,303):
    prefab=tomllib.loads((Path(directory)/f'prefabs/WillowmereHouse{identifier}.prefab.toml').read_text())
    entities=prefab['entities'];self.assertEqual(entities[0]['name'],f'House_{identifier}')
    self.assertTrue(any(e['name'].startswith('Roof_') for e in entities))
    self.assertTrue(any(e['name'].startswith('Structure_') for e in entities))
    for entity in entities[1:]:
     self.assertEqual(entity['parent'],0)
     self.assertEqual(entity['position'],[0,0,0])
     self.assertTrue(entity.get('mesh_renderer',False),
                     'SDK visibility requires an explicit MeshRendererComponent; implicit meshes cannot be hidden')

if __name__=='__main__':unittest.main()
