"""Catch toy-scale stations and visible/authoritative scenery divergence."""
import json
from pathlib import Path
import unittest
import tempfile
import tomllib

from tools import generate_art as art, generate_adventure_art as adventure
from tools.presentation_scene import placements

ROOT = Path(__file__).resolve().parents[2]

def vertices(mesh):
 return [v for part in mesh.parts.values() for v in part]

class MetricWorldTests(unittest.TestCase):
 def test_full_physical_catalogue_stays_in_adult_scale_bands(self):
  # Independent physical bands catch accidental centimetre/metre imports and
  # oversized silhouette edits, while allowing normal art iteration within them.
  catalogue=[]
  for name,make,bands in (
    ('barrel',lambda m:art.barrel(m,0,0),((.60,.80),(.70,.90),(.60,.80))),
    ('crate',lambda m:art.crate(m,0,0),((.60,.85),(.60,.85),(.60,.95))),
    ('trail sign',lambda m:art.trail_sign(m,0,0,'test'),((.75,1.0),(1.2,1.6),(.08,.20))),
    ('boundary wall',lambda m:art.boundary_wall(m,0,0,5,0),((4.9,5.5),(.7,1.0),(.8,1.0))),
    ('village well',lambda m:art.well(m,0,0),((2.2,2.6),(2.5,3.0),(1.2,2.0))),
    ('village oak',lambda m:art.oak(m,0,0),((3.0,4.8),(4.5,5.5),(3.0,4.8))),
    ('quarry boulder',lambda m:m.rock((0,.8,0),(1.6,1.36,1.36),'stone'),((2.7,3.6),(2.0,2.7),(2.3,3.2))),
    ('bank stone',lambda m:m.rock((0,.17,0),(.45,.27,.36),'stone'),((.7,1.1),(.4,.6),(.6,.9))),
    ('bread loaf',lambda m:adventure.loaf(m,0,0,0),((.25,.36),(.1,.2),(.14,.23))),
  ):
   mesh=art.Mesh();make(mesh);catalogue.append((name,mesh,bands))
  for name,mesh,bands in (
    ('furnace',adventure.furnace(),((1.6,2.0),(1.4,1.7),(1.0,1.4))),
    ('anvil and bench',adventure.anvil(),((2.0,2.5),(1.1,1.3),(.6,.9))),
    ('bakery counter',adventure.baker(),((1.8,2.2),(1.5,2.0),(.9,1.2))),
    ('contract board',adventure.board(),((1.4,1.7),(1.7,2.0),(.4,.7))),
    ('meadow slime',adventure.slime(),((1.2,1.6),(.6,1.0),(.9,1.3))),
    ('mire warden',adventure.warden(),((1.1,1.6),(1.65,1.95),(.45,.8))),
    ('willow',art.willow(),((3.4,4.2),(5.0,6.0),(3.4,4.2))),
  ):catalogue.append((name,mesh,bands))
  for name,mesh,bands in catalogue:
   points=vertices(mesh)
   for axis,(minimum,maximum) in enumerate(bands):
    extent=max(v[axis] for v in points)-min(v[axis] for v in points)
    self.assertTrue(minimum<=extent<=maximum,f'{name} axis {axis}: {extent:.3f}m outside {minimum}..{maximum}m')
 def test_furnace_keeps_open_mouth_below_adult_eye_level(self):
  mesh=adventure.furnace(); points=vertices(mesh)
  self.assertAlmostEqual(max(v[1] for v in points),1.6,places=5)
  self.assertTrue(any(.6<v[1]<1.1 and v[0]<-.6 for v in mesh.parts['stone']))

 def test_anvil_face_is_at_knuckle_height_and_bench_stays_usable(self):
  mesh=adventure.anvil()
  face=[v for v in mesh.parts['stonelight'] if v[0]<.5]
  self.assertAlmostEqual(max(v[1] for v in face),.96,places=5)
  bench=[v for v in mesh.parts['woodlight'] if v[0]>.6]
  self.assertAlmostEqual(max(v[1] for v in bench),.885,places=5)

 def test_indoor_bakery_counter_is_at_adult_working_height(self):
  mesh=adventure.baker()
  top=[v for v in mesh.parts['woodlight'] if v[2]>-.4]
  self.assertAlmostEqual(max(v[1] for v in top),.95)
  self.assertTrue(all(v[1]<2 for v in vertices(mesh)))

 def test_ore_boulder_fits_existing_half_metre_obstacle(self):
  captured={}; original=art.prefab
  try:
   art.prefab=lambda name,mesh:captured.update({name:mesh})
   art.static_world_prefabs()
  finally:art.prefab=original
  points=vertices(captured['CopperRock'])
  self.assertLessEqual(max((v[0]**2+v[2]**2)**.5 for v in points),.51)
  self.assertTrue(.7<=max(v[1] for v in points)<=.9)

 def test_imported_decor_does_not_reintroduce_toy_buildings(self):
  world=json.loads((ROOT/'game/assets/world/world.json').read_text())
  self.assertFalse(any(p.get('plot') for p in placements(ROOT/'game/assets',world)))

 def test_pond_jetty_reeds_and_imported_foliage_use_metric_dimensions(self):
  assets=ROOT/'game/assets';world=json.loads((assets/'world/world.json').read_text())
  pond=world['water'][0];mesh=art.Mesh();art.pond(mesh,pond)
  self.assertEqual((pond['maxX']-pond['minX'],pond['maxZ']-pond['minZ']),(12,12))
  deck=[v for color in ('wood','woodlight') for v in mesh.parts[color] if .06<v[1]<.20]
  self.assertTrue(all(.06<v[1]<.20 for v in deck))
  self.assertAlmostEqual(max(v[0] for v in deck)-min(v[0] for v in deck),1.45)
  self.assertAlmostEqual(max(v[2] for v in deck)-min(v[2] for v in deck),1.41)
  self.assertTrue(.8<max(v[1] for v in mesh.parts['reed'])<1.1)
  bounds={('kaykit',r['model']):r for r in json.loads((assets/'vendor/kaykit/import-manifest.json').read_text())['environmentBounds']}
  bounds.update({('kenney',r['model']):r for r in json.loads((assets/'vendor/kenney_nature/import-manifest.json').read_text())['models']})
  bounds.update({('woodland',r['model']):r for r in json.loads((assets/'vendor/quaternius_nature/import-manifest.json').read_text())['models']})
  dressing={p['id']:p for key in ('dressing','densityFoliage','compositionProps') for p in world.get(key,[])}
  for prop in placements(assets,world):
   box=bounds[(prop.get('assetVendor','kaykit'),prop['model'])]
   height=(box['max'][1]-box['min'][1])*prop['axisScale'][1];authored=dressing.get(prop.get('instanceKey'),{})
   if prop['model']=='tree_single_A_cut.gltf':self.assertTrue(.4<=height<=.8)
   elif prop['model'].startswith(('tree_single_','WoodlandTree')):self.assertTrue(4.5<=height<=8)
   elif authored.get('anchor'):self.assertTrue(1.2<=height-authored.get('sink',0)<=2)
   elif prop['model'].startswith('rock_single_'):
    minimum=.25 if authored.get('density') or authored.get('composition') else .4
    maximum=1.1 if authored.get('density') else 2
    self.assertTrue(minimum-1e-6<=height<=maximum+1e-6,f"{prop['name']}: {height}m")
   elif prop.get('assetVendor')=='kenney':self.assertTrue(.25<=height<=.6)
   elif prop['model']=='waterplant_A.gltf':self.assertTrue(.25-1e-6<=height<=.6+1e-6)
   elif 'water lily' in prop['name']:self.assertTrue(.02<=height<=.1)
   elif prop['model'] in ('barrel.gltf','wheelbarrow.gltf','resource_lumber.gltf','tree_single_A_cut.gltf'):self.assertTrue(.3-1e-6<=height<=1+1e-6)
   elif prop['model']=='sack.gltf':self.assertTrue(.2-1e-6<=height<=.4+1e-6)
   else:self.assertTrue(.3<=height<=.6)

 def test_authored_house_and_legacy_prop_have_visible_mass(self):
  world=json.loads((ROOT/'game/assets/world/world.json').read_text()); mesh=art.village(world)
  from tools.house_interiors import meshes
  self.assertNotIn('plaster',set(mesh.parts),'house shells must be removable independent prefabs')
  for building in world['buildings']:
   structure,_=meshes(building)
   self.assertTrue(structure.parts.get('stonedark' if building['id']==303 else 'plaster'))
  for x,z in ((-8.42,-.85),(8.42,-.85),(14.7,-.8)):
   self.assertTrue(any(abs(v[0]-x)<.4 and abs(v[2]-z)<.4 and .3<v[1]<.8 for v in mesh.parts['woodlight']))
  self.assertEqual(mesh.scenery,world['scenery'])

 def test_doorway_lights_have_small_visible_lantern_sources(self):
  from tools.house_interiors import meshes
  world=json.loads((ROOT/'game/assets/world/world.json').read_text())
  for building in world['buildings']:
   glass=[v for v in meshes(building)[0].parts['ember'] if v[1]>1.6]
   self.assertTrue(all(1.6<v[1]<2.1 for v in glass))
   self.assertEqual(len(glass),36,'Each doorway has one small lantern source')

 def test_willow_canopy_grows_without_widening_trunk_roots(self):
  mesh=art.willow(); self.assertTrue(5<=max(v[1] for v in vertices(mesh))<=6)
  self.assertLess(max(abs(v[0]) for v in vertices(mesh) if v[1]<.4),.55)

 def test_moss_dressing_stays_at_damp_mere_margins(self):
  world=json.loads((ROOT/'game/assets/world/world.json').read_text());mesh=art.village(world)
  self.assertIn('moss',set(mesh.parts))
  self.assertTrue(all(-25.5<v[0]<-12.5 and 9.5<v[2]<22.5 and v[1]<.35 for v in mesh.parts['moss']))

 def test_path_shoulder_does_not_double_lane_width(self):
  world={'bounds':{'minX':-3,'maxX':4,'minZ':-3,'maxZ':4},
         'water':[{'minX':30,'maxX':32,'minZ':30,'maxZ':32}],
         'paths':[{'minX':-1,'maxX':1,'minZ':-3,'maxZ':4,'surface':'stone'}]}
  mesh=art.Mesh(); art.terrain(mesh,world)
  self.assertFalse(any(v[11]>0 for v in mesh.parts['terrain_earth'] if v[0]==2 and v[2]==0))

 def test_weathering_and_grass_export_portable_source_paths(self):
  mesh=art.Mesh();mesh.box((0,1,0),(2,2,2),'plaster');mesh.box((4,1,0),(2,2,2),'wood')
  original=art.ASSETS
  try:
   with tempfile.TemporaryDirectory() as folder:
    art.ASSETS=Path(folder);mesh.save('Weathering')
    model=json.loads((Path(folder)/'models/Weathering.gltf').read_text())
    self.assertEqual(len(model.get('images',[])),2)
    self.assertTrue(all('vendor/polyhaven/' in image['uri'] for image in model['images']))
    entities=tomllib.loads('[scene]\nversion=16\n'+art.mesh_entities('Weathering',['plaster','wood']))['entities']
    self.assertTrue(all('vendor/polyhaven/' in e['material']['albedo'] for e in entities))
    self.assertEqual(art.texture_uri('grass'),'vendor/polyhaven/grass_ground.png')
    self.assertEqual(art.TEXTURE_METRES[art.TEXTURES['grass']],4)
    self.assertTrue(all(0<value<=1 for value in art.material_color('grass')))
  finally:art.ASSETS=original

if __name__=='__main__':unittest.main()
