"""Authored visual extents never silently become a navigation obstacle."""
import copy
import json
from pathlib import Path
import unittest
from tools import generate_art as art,interaction_bounds as bounds,house_interiors
ROOT=Path(__file__).resolve().parents[2]

EAVES=.26 # Leaning roofs and torn awnings may overhang the box a pointer has to hit.

class InteractionBoundsChecks(unittest.TestCase):
 def test_crafting_proxy_vertical_bounds_match_serialized_mesh_without_footprint_changes(self):
  import struct
  world=json.loads((ROOT/'game/assets/world/world.json').read_text())
  records=copy.deepcopy([r for r in world['scenery'] if r['id'] in (7010,7011)])
  before=copy.deepcopy(records);bounds.apply(world,records)
  for identifier,model in ((7010,'VillageAnvil'),(7011,'VillageFurnace')):
   doc=json.loads((ROOT/f'game/assets/models/{model}.gltf').read_text())
   data=(ROOT/'game/assets/models'/doc['buffers'][0]['uri']).read_bytes();points=[]
   for mesh in doc['meshes']:
    for primitive in mesh['primitives']:
     accessor=doc['accessors'][primitive['attributes']['POSITION']];view=doc['bufferViews'][accessor['bufferView']]
     self.assertEqual((accessor['componentType'],accessor['type']),(5126,'VEC3'))
     start=view.get('byteOffset',0)+accessor.get('byteOffset',0);stride=view.get('byteStride',12)
     points.extend(struct.unpack_from('<3f',data,start+i*stride) for i in range(accessor['count']))
   record=next(r for r in records if r['id']==identifier);original=next(r for r in before if r['id']==identifier)
   # Generated doubles serialize as float32 vertices: one float32 rounding error.
   self.assertAlmostEqual(record['pickBaseY'],min(p[1] for p in points),delta=1e-7)
   self.assertAlmostEqual(record['pickBaseY']+record['pickHeight'],max(p[1] for p in points),delta=1e-7)
   self.assertEqual({k:v for k,v in record.items() if not k.startswith('pick')},{k:v for k,v in original.items() if not k.startswith('pick')})
   for key in ('pickHalfX','pickHalfZ'):self.assertEqual(record[key],original[key])

 def test_all_legacy_archetype_vertices_fit_semantic_pick_volumes(self):
  world=json.loads((ROOT/'game/assets/world/world.json').read_text())
  for name,size in (('Barrel',1),('Crate',.72),('Village well',1),('Trail sign',1),('Quarry boulder',1.6),('Bank stone',1)):
   mesh=art.Mesh()
   if name=='Barrel':art.barrel(mesh,0,0)
   elif name=='Crate':art.crate(mesh,0,0,size)
   elif name=='Village well':art.well(mesh,0,0)
   elif name=='Trail sign':art.trail_sign(mesh,0,0,'')
   elif name=='Quarry boulder':mesh.rock((0,.5*size,0),(size,.85*size,.85*size),'stonedark',6);mesh.label(name,'Stone',0,0,size*.95)
   else:mesh.rock((0,.17,0),(.45,.27,.36),'stone',6);mesh.label(name,'Stone',0,0,.5)
   original=copy.deepcopy(mesh.scenery);bounds.apply(world,mesh.scenery);record=mesh.scenery[0]
   self.assertEqual([{k:v for k,v in r.items() if not k.startswith('pick')}for r in mesh.scenery[:len(original)]],original)
   for vertices in mesh.parts.values():
    for v in vertices:self.assert_enclosed(record,v)

 def assert_enclosed(self,record,v,offset=(0,0,0)):
  self.assertLessEqual(abs(v[0]+offset[0]-record['x']),record['pickHalfX']+1e-6)
  self.assertLessEqual(abs(v[2]+offset[2]-record['z']),record['pickHalfZ']+1e-6)
  self.assertGreaterEqual(v[1]+offset[1],record['pickBaseY']-1e-6)
  self.assertLessEqual(v[1]+offset[1],record['pickBaseY']+record['pickHeight']+1e-6)

 def test_roof_eaves_windows_and_furniture_are_inside_house_composite(self):
  world=json.loads((ROOT/'game/assets/world/world.json').read_text())
  for house in world['buildings']:
   cx=(house['minX']+house['maxX'])/2;cz=(house['minZ']+house['maxZ'])/2
   record=dict(id=house['id'],kind='building',name=house['name'],x=cx,z=cz)
   bounds.apply(world,[record])
   for mesh in house_interiors.meshes(house):
    for vertices in mesh.parts.values():
     for v in vertices:self.assert_enclosed(record,v,(cx,house.get('baseHeight',0),cz))

 def test_sloped_meadow_clumps_cover_lower_leaves_and_upper_flower_without_collision_changes(self):
  world=json.loads((ROOT/'game/assets/world/world.json').read_text())
  for identifier,name,flower in ((90004,'Meadow plants',False),(90006,'Meadow flowers',True)):
   record=copy.deepcopy(next(r for r in world['scenery'] if r['id']==90004))
   record.update(id=identifier,name=name,pickHeight=.3);record.pop('pickBaseY',None);before=copy.deepcopy(record)
   mesh=art.Mesh();mesh.rock((0,.10,0),(.25,.15,.23),'leaflight',5)
   if flower:mesh.rock((.12,.23,0),(.07,.07,.07),'flower',5)
   base=art.triangulated_ground_height(record['x'],record['z'],world)
   bounds.apply(world,[record])
   self.assertLess(record['pickBaseY'],base)
   for vertices in mesh.parts.values():
    for v in vertices:
     self.assertGreaterEqual(v[1]+base,record['pickBaseY']-1e-6)
     self.assertLessEqual(v[1]+base,record['pickBaseY']+record['pickHeight']+1e-6)
     self.assertLessEqual(v[0]*v[0]+v[2]*v[2],record['radius']**2)
   self.assertEqual({k:v for k,v in record.items() if not k.startswith('pick')},{k:v for k,v in before.items() if not k.startswith('pick')})

 def test_every_visible_legacy_village_vertex_has_non_ground_semantic_coverage(self):
  from unittest.mock import patch
  import collections,math
  world=json.loads((ROOT/'game/assets/world/world.json').read_text())
  # Terrain/grass share Ground. Everything else must resolve to its prop or
  # authored composite; omit terrain generation, never prop generation.
  with patch.object(art,'terrain'),patch.object(art,'landscape'):mesh=art.village(world)
  bins=collections.defaultdict(list)
  for record in mesh.scenery:
   if record['kind']=='ground':continue
   x,z=record['x'],record['z'];radius=record.get('radius',1)
   x0,x1=(x-record['pickHalfX'],x+record['pickHalfX']) if 'pickHalfX'in record else (record.get('minX',x-radius),record.get('maxX',x+radius))
   z0,z1=(z-record['pickHalfZ'],z+record['pickHalfZ']) if 'pickHalfZ'in record else (record.get('minZ',z-radius),record.get('maxZ',z+radius))
   y0=record.get('pickBaseY',art.triangulated_ground_height(x,z,world));y1=y0+record.get('pickHeight',1.5)
   for ix in range(math.floor(x0/4),math.floor(x1/4)+1):
    for iz in range(math.floor(z0/4),math.floor(z1/4)+1):bins[ix,iz].append((x0,x1,y0,y1,z0,z1,record['name']))
  missing=[]
  for color,vertices in mesh.parts.items():
   if color in ('bank','silt','sedge'):continue # Shore earth and loose sedge answer as Ground, like grass.
   for v in vertices:
    x,y,z=v[:3]
    surface=art.triangulated_ground_height(x,z,world)
    if any(w['minX']<=x<=w['maxX'] and w['minZ']<=z<=w['maxZ'] for w in world['water']):surface=min(surface,-.075)
    if y<surface-1e-6:continue # Hidden foundations below opaque ground/water.
    # Loose rim stones belong to the shore, which answers as Ground or water.
    if color=='mossrock' and any(w['minX']-2.4<=x<=w['maxX']+2.4 and w['minZ']-2.4<=z<=w['maxZ']+2.4 for w in world['water']):continue
    if not any(x0-EAVES<=x<=x1+EAVES and y0-1e-6<=y<=y1+EAVES and z0-EAVES<=z<=z1+EAVES for x0,x1,y0,y1,z0,z1,_ in bins[math.floor(x/4),math.floor(z/4)]):
     if len(missing)<12:missing.append((color,v[:3]))
  self.assertEqual(missing,[])

if __name__=='__main__':unittest.main()
