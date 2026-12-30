"""Geometry contracts: catch seams, holes, hard edges, lost alpha and stale scenes."""
import importlib.util
import json
import math
from pathlib import Path
import struct
import tempfile
import tomllib
import unittest
from tools import world_biomes

ROOT = Path(__file__).resolve().parents[2]
spec = importlib.util.spec_from_file_location('generate_art', ROOT / 'tools/generate_art.py')
art = importlib.util.module_from_spec(spec)
spec.loader.exec_module(art)


def coplanar_material_overlaps(mesh):
 """Intersect real triangles in their common plane; shared edges have zero area."""
 planes = {}
 for material,vertices in mesh.parts.items():
  for i in range(0,len(vertices),3):
   triangle=vertices[i:i+3]; normal=triangle[0][3:6]
   distance=sum(normal[j]*triangle[0][j] for j in range(3))
   key=tuple(round(v,6) for v in (*normal,distance))
   dominant=max(range(3),key=lambda j:abs(normal[j]))
   axes=[j for j in range(3) if j!=dominant]
   polygon=[tuple(v[j] for j in axes) for v in triangle]
   planes.setdefault(key,[]).append((material,polygon))
 def cross(a,b,c):return (b[0]-a[0])*(c[1]-a[1])-(b[1]-a[1])*(c[0]-a[0])
 def area(p):return abs(sum(a[0]*b[1]-a[1]*b[0] for a,b in zip(p,p[1:]+p[:1])))/2
 overlaps=[]
 for plane,triangles in planes.items():
  for i,(left,a) in enumerate(triangles):
   for right,b in triangles[i+1:]:
    if left==right:continue
    if any(min(p[j] for p in a)>=max(p[j] for p in b)-1e-8 or
           min(p[j] for p in b)>=max(p[j] for p in a)-1e-8 for j in (0,1)):continue
    polygon=list(a); orientation=1 if cross(*b)>0 else -1
    for u,v in zip(b,b[1:]+b[:1]):
     result=[]
     for p,q in zip(polygon,polygon[1:]+polygon[:1]):
      dp=orientation*cross(u,v,p); dq=orientation*cross(u,v,q)
      if dp>=-1e-8:result.append(p)
      if (dp>1e-8 and dq<-1e-8) or (dp<-1e-8 and dq>1e-8):
       t=dp/(dp-dq); result.append(tuple(p[j]+t*(q[j]-p[j]) for j in (0,1)))
     polygon=result
     if not polygon:break
    if polygon and area(polygon)>1e-7:overlaps.append((left,right,plane,area(polygon)))
 return overlaps


class TerrainTests(unittest.TestCase):
 @classmethod
 def setUpClass(cls):
  cls.world = json.loads((ROOT / 'game/assets/world/world.json').read_text())
  world_biomes.compose(cls.world);art.prepare_terrain(cls.world)
  cls.mesh = art.village(cls.world)

 def terrain(self):
  parts = {name: vertices for name, vertices in self.mesh.parts.items()
           if name in ('grass', 'terrain_earth', 'terrain_path')}
  self.assertEqual(set(parts), {'grass', 'terrain_earth', 'terrain_path'},
                   'Land needs one smooth grass substrate and two feathered surface layers')
  return parts

 def test_landscape_palette_is_muted_with_readable_paths_and_landmarks(self):
  def luminance(rgb):return sum(c*w for c,w in zip(rgb,(.2126,.7152,.0722)))
  palette=art.PALETTE
  self.assertTrue(.21<luminance(palette['grass'])<.34,
                  'Grass must read as a deep natural green, not pale daylight lime')
  self.assertTrue(.24<luminance(palette['terrain_path'])<.43)
  self.assertGreater(luminance(palette['terrain_path']),luminance(palette['terrain_earth'])+.05)
  self.assertGreater(luminance(palette['plaster']),luminance(palette['leaf'])+.25,
                     'Buildings must remain identifiable against the darker trees')
  self.assertTrue(.15<luminance(palette['water'])<.30)
  self.assertGreater(luminance(palette['waterlight']),luminance(palette['water'])+.06)

 def test_wet_bank_and_paths_have_continuous_nonuniform_color(self):
  earth={(v[0],v[2]):v[8:11] for v in self.terrain()['terrain_earth']}
  path={(v[0],v[2]):v[8:11] for v in self.terrain()['terrain_path']}
  self.assertGreater(len(set(earth.values())),100)
  self.assertGreater(len(set(path.values())),100)
  # Compare the same earth layer on the actual willow bank and dry village lane.
  self.assertLess(sum(earth[(-23.5,9.5)]),sum(earth[(0,-9.5)])*.88,
                  'Damp banks should be visibly darker than the dry brown lanes')
  for vertices in self.terrain().values():
   for a,b,c in zip(vertices[::3],vertices[1::3],vertices[2::3]):
    for left,right in ((a,b),(b,c),(c,a)):
     length=math.hypot(left[0]-right[0],left[2]-right[2])
     self.assertLess(max(abs(left[i]-right[i]) for i in range(8,11)),.20*length+1e-8)

 def test_water_and_atmosphere_preserve_color_and_shadow_readability(self):
  water=art.Mesh(); art.pond(water,self.world['water'][0])
  self.assertTrue(all(len(v)==12 for v in water.parts['water']))
  self.assertGreater(len({v[8:11] for v in water.parts['water']}),1)
  for v in water.parts['water']:
   self.assertTrue(all(.55<=c<=1.05 for c in v[8:11]))
   self.assertEqual(v[11],1)
  scene=tomllib.loads((ROOT/'game/scenes/Willowmere.scene.toml').read_text())
  environment=scene['environment']
  self.assertTrue(3<environment['sun_intensity']<6 and environment['sun_direction'][1]<.4,
                  'A low dusk sun carries the scene; a high strong one washes it out')
  self.assertTrue(all(.08<c<.32 for c in environment['ambient']))
  self.assertGreater(environment['ambient'][2],environment['ambient'][0])
  sky=next(e['sky'] for e in scene['entities'] if 'sky' in e)
  self.assertEqual(sky['ambient_color'],environment['ambient'])
  self.assertEqual(sky['horizon_color'],environment['sky_horizon'])
  graphics=tomllib.loads((ROOT/'game/ProjectSettings.toml').read_text())['graphics']
  self.assertFalse(graphics['autoExposure']); self.assertTrue(0<=graphics['bloomStrength']<=.12)

 def test_shared_land_vertices_have_identical_tint_and_continuous_world_uvs(self):
  parts = self.terrain()
  self.assertFalse({'grasslight', 'grassdark', 'grassdry'} & self.mesh.parts.keys())
  samples = {}
  for v in parts['grass']:
   self.assertEqual(len(v), 12, 'Terrain must carry interpolated RGBA COLOR_0')
   key = (v[0], v[2])
   self.assertEqual(v[6:8], (v[0]/3, v[2]/3))
   self.assertEqual(v[11], 1)
   if key in samples:self.assertEqual(samples[key], v[8:12])
   samples[key] = v[8:12]
  self.assertGreater(len({v[8:11] for v in parts['grass']}), 100)
  for a,b,c in zip(parts['grass'][::3],parts['grass'][1::3],parts['grass'][2::3]):
   for left,right in ((a,b),(b,c),(c,a)):
     # The authored grid mixes half-metre village and two-metre countryside
     # cells. Bound the colour gradient in world metres, not per arbitrary edge.
     distance=math.hypot(left[0]-right[0],left[2]-right[2])
     self.assertLess(max(abs(left[i]-right[i]) for i in range(8,11)),.08*distance+1e-8)

 def test_opaque_substrate_covers_all_land_without_covering_the_mere(self):
  vertices = self.terrain()['grass']; area = 0
  for a,b,c in zip(vertices[::3],vertices[1::3],vertices[2::3]):
   area += abs((b[0]-a[0])*(c[2]-a[2])-(c[0]-a[0])*(b[2]-a[2]))/2
   x,z = (sum(p[i] for p in (a,b,c))/3 for i in (0,2))
   self.assertFalse(any(water['minX']<x<water['maxX'] and water['minZ']<z<water['maxZ'] for water in self.world['water']))
   for v in (a,b,c):self.assertAlmostEqual(v[1],round(art.terrain_height(v[0],v[2],self.world),6))
  bounds=self.world['bounds']
  self.assertAlmostEqual(area,(bounds['maxX']-bounds['minX'])*(bounds['maxZ']-bounds['minZ'])-
                             sum((water['maxX']-water['minX'])*(water['maxZ']-water['minZ']) for water in self.world['water']))

 def test_feather_alpha_has_shared_edges_and_a_visible_transition_band(self):
  parts = self.terrain()
  for name,scale in (('terrain_earth',4),('terrain_path',4)):
   samples = {}
   for v in parts[name]:
    self.assertEqual(len(v),12)
    self.assertGreater(v[1],0)
    self.assertGreaterEqual(v[11],0); self.assertLessEqual(v[11],1)
    self.assertEqual(v[6:8],(v[0]/scale,v[2]/scale))
    key=(v[0],v[2])
    if key in samples:self.assertEqual(samples[key],v[8:12])
    samples[key]=v[8:12]
   self.assertGreater(sum(0<v[3]<1 for v in samples.values()),100)
   self.assertIn(0,{v[3] for v in samples.values()})
   self.assertIn(1,{v[3] for v in samples.values()})
  path={(v[0],v[2]):v[11] for v in parts['terrain_path']}
  self.assertEqual(path[(8,-3)],1)
  self.assertGreater(path[(9,-3)],.2)
  self.assertLess(path[(9,-3)],.9)
  self.assertEqual(path[(10,-3)],0)
  self.assertLess(sum(len(p)//3 for p in self.mesh.parts.values()),320000)

 def test_rolling_ground_retains_level_working_pads_and_matches_mesh_triangles(self):
  axes=art.terrain_axes(self.world)
  for axis in axes:
   self.assertIn(-120,axis);self.assertIn(120,axis);self.assertIn(-40,axis);self.assertIn(40,axis)
   self.assertTrue(all(b-a<=.5 for a,b in zip(axis,axis[1:]) if -40<=a<40))
   self.assertTrue(all(b-a<=2 for a,b in zip(axis,axis[1:])))
  for building in self.world['buildings']:
   if building['id'] not in (301,302,303):continue
   for x in range(int(building['minX'])-1,int(building['maxX'])+2):
    for z in range(int(building['minZ'])-1,int(building['maxZ'])+2):self.assertEqual(art.terrain_height(x,z,self.world),0)
  self.assertGreater(max(art.terrain_height(x,z,self.world) for x in range(-39,40) for z in range(-39,40)),.65)
  self.assertGreater(max(v[1] for v in self.terrain()['grass']),1)
  for vertices in self.terrain().values():
   for triangle in zip(vertices[::3],vertices[1::3],vertices[2::3]):
    x=sum(v[0] for v in triangle)/3;z=sum(v[2] for v in triangle)/3
    offset={'grass':0,'terrain_earth':.012,'terrain_path':.024}[next(name for name,part in self.terrain().items() if part is vertices)]
    self.assertAlmostEqual(art.triangulated_ground_height(x,z,self.world,axes)+offset,sum(v[1] for v in triangle)/3)

 def test_hill_slopes_are_walkable_and_pond_feathers_are_flat_and_continuous(self):
  for water in self.world['water']:
   for x,z in ((water['minX'],water['minZ']),((water['minX']+water['maxX'])/2,(water['minZ']+water['maxZ'])/2),(water['maxX'],water['maxZ'])):
    self.assertEqual(art.terrain_height(x,z,self.world),0)
  for x in range(-120,121,2):
   for z in range(-120,121,2):
    dx=(art.terrain_height(x+.01,z,self.world)-art.terrain_height(x-.01,z,self.world))/.02
    dz=(art.terrain_height(x,z+.01,self.world)-art.terrain_height(x,z-.01,self.world))/.02
    self.assertLess(math.hypot(dx,dz),.6)

 def test_terrain_regeneration_is_deterministic_and_preserves_world_and_images(self):
  self.terrain()
  original_assets,original_scenes = art.ASSETS,art.SCENES
  with tempfile.TemporaryDirectory() as directory:
   try:
    art.ASSETS=Path(directory)/'assets'; art.SCENES=Path(directory)/'scenes'
    (art.ASSETS/'world').mkdir(parents=True)
    world_bytes=(ROOT/'game/assets/world/world.json').read_bytes()
    (art.ASSETS/'world/world.json').write_bytes(world_bytes)
    art.generate_terrain()
    first={p.relative_to(directory).as_posix():p.read_bytes() for p in Path(directory).rglob('*') if p.is_file()}
    art.generate_terrain()
    second={p.relative_to(directory).as_posix():p.read_bytes() for p in Path(directory).rglob('*') if p.is_file()}
    self.assertEqual(first,second)
    self.assertEqual((art.ASSETS/'world/world.json').read_bytes(),world_bytes)
    expected={'assets/world/world.json','assets/models/Village.gltf',
              'assets/models/Village.bin','assets/models/CountrysideHorizon.gltf','assets/models/CountrysideHorizon.bin','scenes/Willowmere.scene.toml'}
    for identifier in (b['id'] for b in self.world['buildings']):
     expected.add(f'assets/prefabs/WillowmereHouse{identifier}.prefab.toml')
     for part in ('Structure','Roof'):
      for extension in ('gltf','bin'):expected.add(f'assets/models/WillowmereHouse{identifier}{part}.{extension}')
    expected.update(f'assets/models/WillowmereHouse303Cutaway_{side}.{extension}'
                    for side in ('West','East','North','South') for extension in ('gltf','bin'))
    expected.update('assets/models/'+name+'.'+extension for name in ('GrassGrowth','GrassExclusions','VillageOak') for extension in ('gltf','bin'))
    expected.add('assets/prefabs/VillageOak.prefab.toml')
    expected.update('assets/models/'+name+'.'+extension for name in ('GreywatchBeacon','WardenWestWard','WardenEastWard') for extension in ('gltf','bin'))
    expected.update('assets/vendor/kenney_castle/'+name for name in ('License.txt','CREDITS.txt','import-manifest.json'))
    # The baked village kit and each tree shape in use, with the textures the kit copies beside it.
    expected.update(f'assets/models/VillageDressing.{extension}' for extension in ('gltf','bin'))
    dressing=json.loads(first['assets/models/VillageDressing.gltf'])
    first_village={Path(p).name for p in first if p.startswith('assets/village/')}
    self.assertLessEqual({Path(image['uri']).name for image in dressing['images']},first_village)
    expected.update('assets/village/'+name for name in first_village)
    for variant in {t['variant'] for t in self.world['villageTrees']}|{'oak_broad','oak_tall','oak_old'}:
     name='VillageOak' if variant=='oak' else 'VillageTree_'+''.join(p.capitalize() for p in variant.split('_'))
     expected.update([f'assets/models/{name}.gltf',f'assets/models/{name}.bin',f'assets/prefabs/{name}.prefab.toml'])
    # Each textured house part also carries a trim mesh, and the willow is generated with the village.
    expected.update(p.replace(part+'.','%sTrim.'%part) for p in list(expected) for part in ('Structure','Cutaway_West','Cutaway_East','Cutaway_North','Cutaway_South') if p.startswith('assets/models/WillowmereHouse') and part+'.' in p)
    expected.difference_update(f'assets/models/WillowmereHouse303StructureTrim.{e}' for e in ('gltf','bin'))
    expected.update(f'assets/{p}' for p in ('models/CopperRock.gltf','models/CopperRock.bin','prefabs/CopperRock.prefab.toml'))
    expected.update(['assets/models/WillowTree.gltf','assets/models/WillowTree.bin','assets/prefabs/WillowTree.prefab.toml'])
    self.assertEqual(set(first),expected)
    doc=json.loads(first['assets/models/Village.gltf'])
    blob=first['assets/models/Village.bin']
    scene=tomllib.loads(first['scenes/Willowmere.scene.toml'].decode())
    for name in ('grass','terrain_earth','terrain_path'):
     mesh=next(mesh for mesh in doc['meshes'] if mesh['name']==name)
     primitive=mesh['primitives'][0]
     accessor=doc['accessors'][primitive['attributes']['COLOR_0']]
     self.assertEqual(accessor['type'],'VEC4')
     view=doc['bufferViews'][accessor['bufferView']]
     offset=view['byteOffset']+accessor['byteOffset']
     alphas=[struct.unpack_from('<4f',blob,offset+i*view['byteStride'])[3] for i in range(accessor['count'])]
     material=doc['materials'][primitive['material']]
     self.assertEqual(material.get('alphaMode','OPAQUE'),'OPAQUE' if name=='grass' else 'BLEND')
     self.assertTrue(all(math.isfinite(a) and 0<=a<=1 for a in alphas))
     entity=next(entity for entity in scene['entities'] if entity['name']=='Village '+name)
     self.assertTrue(entity['material']['vertex_color'])
     if name!='grass':
      self.assertTrue(entity['material']['alpha_blend'])
      self.assertFalse(entity['mesh_renderer_cast_shadows'])
   finally:
    art.ASSETS,art.SCENES=original_assets,original_scenes

 def test_shared_lattice_is_z_major_rounded_and_samples_actual_diagonal(self):
  import copy
  world=copy.deepcopy(self.world);art.prepare_terrain(world);t=world['terrain'];nx=len(t['xs'])
  self.assertEqual(len(t['heights']),nx*len(t['zs']))
  for j,z in enumerate(t['zs']):
   for i,x in enumerate(t['xs']):self.assertEqual(t['heights'][j*nx+i],round(art.terrain_height(x,z,world),6))
  previous=copy.deepcopy(t);art.prepare_terrain(world);self.assertEqual(t,previous)
  fixture={'bounds':dict(minX=0,maxX=2,minZ=0,maxZ=2),'terrain':{'xs':[0,2],'zs':[0,2],'heights':[0,4,8,2]}}
  self.assertEqual(art.triangulated_ground_height(.5,1.5,fixture),4.5)
  self.assertEqual(art.triangulated_ground_height(1.5,.5,fixture),2.5)

 def test_actual_walkable_triangle_grades_stay_below_cliff_slopes(self):
  self.assertLess(max(math.hypot(v[3],v[5])/v[4] for v in self.terrain()['grass'][::3]),.6)

 def test_building_materials_do_not_overlap_on_the_same_outward_plane(self):
  # A full-height plaster box behind a same-size foundation creates two skins.
  # Check actual triangle intersection, including partial overlap, for all houses.
  # Historical closed-shell fallback only; enterable shells are checked separately.
  for building in (b for b in self.world['buildings'] if b['id'] in (301,302,303)):
   mesh=art.Mesh(); art.building(mesh,building)
   overlaps=coplanar_material_overlaps(mesh)
   self.assertEqual(overlaps,[],f"Building {building['id']} has overlapping material faces: {overlaps[:8]}")
   # Removing a competing skin must not leave holes in any exterior wall.
   height={301:3.6,302:2.85,303:3.15}[building['id']]
   for axis,plane,width in ((0,building['minX'],6),(0,building['maxX'],6),
                            (2,building['minZ'],6),(2,building['maxZ'],6)):
    area=0
    for material in ('plaster','stonedark'):
     vertices=mesh.parts[material]
     for i in range(0,len(vertices),3):
      a,b,c=vertices[i:i+3]
      if all(abs(v[axis]-plane)<1e-8 for v in (a,b,c)):
       u=[b[j]-a[j] for j in range(3)]; v=[c[j]-a[j] for j in range(3)]
       area+=math.sqrt(sum(n*n for n in (u[1]*v[2]-u[2]*v[1],u[2]*v[0]-u[0]*v[2],u[0]*v[1]-u[1]*v[0])))/2
    self.assertAlmostEqual(area,width*height)
   # Side rails must join the corner posts, whose centres sit 2 cm beyond the
   # front/back wall. Check actual beam coverage, not its generator expression.
   cx=(building['minX']+building['maxX'])/2; cz=(building['minZ']+building['maxZ'])/2
   def unrotate(x,z):
    return {'north':(x,z),'east':(-z,x),'south':(-x,-z),'west':(z,-x)}[building.get('facing','north')]
   local=[]
   for v in mesh.parts['wood']:
    x,z=unrotate(v[0]-cx,v[2]-cz); nx,nz=unrotate(v[3],v[5])
    local.append((x,v[1],z,nx,v[4],nz,*v[6:]))
   for y in (.60,height-.12):
    side=[]; vertices=local
    for i in range(0,len(vertices),3):
     triangle=vertices[i:i+3]
     if (all(abs(v[0]-3.115)<1e-8 for v in triangle) and
         abs(min(v[1] for v in triangle)-(y-.095))<1e-8 and
         abs(max(v[1] for v in triangle)-(y+.095))<1e-8):side.extend(triangle)
    self.assertTrue(side)
    self.assertLess(min(v[2] for v in side),-3.005,
                    'Side rail must penetrate the rear corner post')
    self.assertGreater(max(v[2] for v in side),3.005,
                       'Side rail must penetrate the front corner post')


if __name__=='__main__':unittest.main()
