"""Canonical layout, connected destinations, horizon and portable atmosphere."""
import collections
import importlib.util
import json
import math
from pathlib import Path
import tempfile
import tomllib
import unittest

ROOT=Path(__file__).resolve().parents[2]
spec=importlib.util.spec_from_file_location('world_art',ROOT/'tools/generate_art.py')
art=importlib.util.module_from_spec(spec); spec.loader.exec_module(art)


class WorldTests(unittest.TestCase):
 @classmethod
 def setUpClass(cls):
  cls.world=json.loads((ROOT/'game/assets/world/world.json').read_text())

 def test_dynamic_adventure_assets_are_declared_for_web_publication(self):
  settings=tomllib.loads((ROOT/'game/ProjectSettings.toml').read_text())
  declared=set(settings['publish']['web']['additional_assets'])
  required={item['icon'] for item in self.world['items']}
  required.update('project://assets/prefabs/'+station['prefab']+'.prefab.toml' for station in self.world['stations'])
  required.add('project://assets/prefabs/MireWarden.prefab.toml')
  self.assertTrue(required<=declared,'Missing Web runtime asset roots: '+repr(sorted(required-declared)))

 def test_settlement_has_distinct_connected_arrival_bank_quarry_and_meadow(self):
  world=self.world
  self.assertGreaterEqual(world['bounds']['maxX']-world['bounds']['minX'],80)
  self.assertTrue({1,2,3,4,5}<={r['id'] for r in world['resources']})
  self.assertEqual(len(world['resources']),23)
  self.assertEqual(len(world['regions']),9)
  self.assertEqual(world['bounds'],dict(minX=-120,maxX=120,minZ=-120,maxZ=120,cellSize=1))
  self.assertEqual({b['id'] for b in world['buildings']},{301,302,303,*range(310,317)})
  self.assertEqual((world['guide']['id'],world['slime']['id']),(101,201))
  self.assertEqual({i['id'] for i in world['items']},{'log','ore','coin','bronze_axe','bronze_pickaxe','bronze_sword','copper_bar','copper_sword','bread','tempered_sword','warden_blade','ranger_hood','ranger_body','ranger_legs','ranger_boots'})
  self.assertGreaterEqual(len(world.get('paths',[])),12)
  names={p['name'].lower() for p in world['landmarks']}
  self.assertTrue({'arrival','market green','willow bank','quarry','slime meadow'}<=names)
  ore=[r for r in world['resources'] if r['kind']=='ore']
  self.assertTrue(all(math.hypot(r['x']-world['slime']['x'],r['z']-world['slime']['z'])>24 for r in ore))
  for tree in (r for r in world['resources'] if r['kind']=='tree'):
   distance=min(math.hypot(max(water['minX']-tree['x'],0,tree['x']-water['maxX']),max(water['minZ']-tree['z'],0,tree['z']-water['maxZ'])) for water in world['water'])
   self.assertGreater(distance,0)
   self.assertLessEqual(distance,1)
  clearance=.22
  def inside(x,z,o,padding=clearance):
   return o['minX']-padding<=x<=o['maxX']+padding and o['minZ']-padding<=z<=o['maxZ']+padding
  def building_blocks(x,z,b):
   if not inside(x,z,b):return False
   if not b.get('enterable'):return True
   thickness=b['wallThickness'];inset=thickness+clearance
   if b['minX']+inset<x<b['maxX']-inset and b['minZ']+inset<z<b['maxZ']-inset:return False
   cx=(b['minX']+b['maxX'])/2;cz=(b['minZ']+b['maxZ'])/2
   facing=b['facing'];half=b['doorWidth']/2-clearance
   if facing in ('east','west'):
    across=abs(z-cz);towards=x if facing=='east' else -x;edge=b['maxX'] if facing=='east' else -b['minX']
   else:
    across=abs(x-cx);towards=z if facing=='north' else -z;edge=b['maxZ'] if facing=='north' else -b['minZ']
   return not (across<half and towards>edge-inset)
  def blocked(x,z):
   return any(building_blocks(x,z,b) for b in world['buildings']) or any(inside(x,z,o) for o in world['water']) or any(
    o.get('blocksMovement',False) and (inside(x,z,o) if 'minX' in o else math.hypot(x-o['x'],z-o['z'])<o['radius']+clearance)
    for o in world['scenery']) or any(math.hypot(x-r['x'],z-r['z'])<r.get('collisionRadius',.5)+clearance for r in world['resources'])
  bounds=world['bounds']; start=(round((world['spawn']['x']-.25)*2),round((world['spawn']['z']-.25)*2))
  seen={start}; pending=collections.deque([start])
  while pending:
   x,z=pending.popleft()
   for dx,dz in ((1,0),(-1,0),(0,1),(0,-1)):
    p=(x+dx,z+dz)
    if p not in seen and bounds['minX']<=p[0]/2+.25<bounds['maxX'] and bounds['minZ']<=p[1]/2+.25<bounds['maxZ'] and not blocked(p[0]/2+.25,p[1]/2+.25):
     seen.add(p); pending.append(p)
  self.assertFalse(blocked(start[0]/2+.25,start[1]/2+.25))
  for target in [world['guide'],world['slime'],world['warden'],*world.get('residents',[]),*world['stations'],*world['resources']]:
   self.assertTrue(any(math.hypot(x/2+.25-target['x'],z/2+.25-target['z'])<=1.6 for x,z in seen),target)
  for target in world['landmarks']:
   self.assertTrue(any(math.hypot(x/2+.25-target['x'],z/2+.25-target['z'])<=2.1 for x,z in seen),target)

 def test_skill_definitions_and_unlock_recipes_share_valid_catalog_references(self):
  progression=self.world['progression']
  self.assertEqual(progression['maxLevel'],20)
  self.assertEqual(progression['xpThresholds'],[25*(level-1)*level for level in range(1,21)])
  skills={skill['id']:skill for skill in progression['skills']}
  self.assertEqual(set(skills),{'woodcutting','mining','smithing','combat'})
  items={item['id']:item for item in self.world['items']}
  stations={station['id'] for station in self.world['stations']}
  recipes={recipe['id']:recipe for recipe in self.world['recipes']}
  self.assertEqual(set(recipes),{'tempered_sword','warden_blade','artisan_contract'})
  for id,level,damage in [('tempered_sword',2,14),('warden_blade',5,18)]:
   self.assertEqual(items[id]['requiredCombatLevel'],level)
   self.assertEqual(items[id]['attackDamage'],damage)
   self.assertEqual(items[id]['equipmentSlot'],'weapon')
   self.assertEqual(recipes[id]['requiredLevel'],level)
  for recipe in recipes.values():
   self.assertIn(recipe['target'],stations)
   self.assertIn(recipe['requiredSkill'],skills)
   self.assertGreater(recipe['xp'],0)
   self.assertTrue(set(recipe['inputs'])<=set(items))
   self.assertIn(recipe['output']['item'],items)
   self.assertTrue(all(count>0 for count in recipe['inputs'].values()))
   self.assertGreater(recipe['output']['count'],0)
  self.assertEqual((recipes['artisan_contract']['requiredLevel'],recipes['artisan_contract']['requiredAdventureStage']),(3,4))
  for id,xp in [('woodcutting',10),('mining',15)]:
   self.assertEqual(skills[id]['xpPerUnit'],xp)
   self.assertEqual([(p['level'],p['intervalTicks'],p['yield']) for p in skills[id]['gatherPerks']],[(1,20,1),(2,16,1),(5,16,2),(10,12,2)])

 def test_scene_instantiates_three_independent_houses_on_the_same_map(self):
  from tools.presentation_scene import scene_preamble,scene_additions
  scene=tomllib.loads(scene_preamble()+scene_additions(ROOT/'game/assets',self.world))
  instances=scene['prefab_instances']
  self.assertEqual({p['name'] for p in instances},{'House_'+str(b['id']) for b in self.world['buildings']})
  for instance in instances:
   identifier=int(instance['name'].split('_')[1]);building=next(b for b in self.world['buildings'] if b['id']==identifier)
   self.assertEqual(instance['prefab'],'WillowmereHouse'+str(identifier))
   self.assertEqual(instance['position'],[(building['minX']+building['maxX'])/2,building.get('baseHeight',0),(building['minZ']+building['maxZ'])/2])

 def test_distant_landscape_surrounds_flat_playable_ground_without_a_close_edge(self):
  mesh=art.village(self.world)
  self.assertTrue('landscape' in mesh.parts,'The village needs a surrounding distant landscape')
  vertices=mesh.parts['landscape']
  for axis in (0,2):
   self.assertLessEqual(min(v[axis] for v in vertices),-200)
   self.assertGreaterEqual(max(v[axis] for v in vertices),200)
  self.assertGreater(max(v[1] for v in vertices),3)
  self.assertTrue(all(v[1]==0 for v in mesh.parts['grass'] if abs(v[0])<=40 and abs(v[2])<=40))
  self.assertGreater(max(v[1] for v in mesh.parts['grass']),1)
  self.assertLess(sum(len(v)//3 for v in mesh.parts.values()),320000)

 def test_low_arrival_camera_has_open_upper_sightlines_through_the_actual_landscape(self):
  # Hand-derived from focus(.5,.8,-9.5), yaw45, pitch15, distance18, FOV45.
  # Cast against generated triangles, including forest, rather than merely
  # asserting that a Sky component exists behind an opaque wall of hills.
  origin=(12.7942286341,5.4587428118,2.7942286341)
  forward=(-.6830127019,-.2588190451,-.6830127019)
  up=(-.1830127019,.9659258263,-.1830127019)
  right=(.7071067812,0,-.7071067812)
  mesh=art.Mesh(); art.landscape(mesh,self.world)
  def sub(a,b):return tuple(a[i]-b[i] for i in range(3))
  def dot(a,b):return sum(a[i]*b[i] for i in range(3))
  def cross(a,b):return (a[1]*b[2]-a[2]*b[1],a[2]*b[0]-a[0]*b[2],a[0]*b[1]-a[1]*b[0])
  clear=[]
  for screen_x in (0,-.2,.2):
   ray=tuple(forward[i]+up[i]*math.tan(math.pi/8)+right[i]*screen_x*(16/9)*math.tan(math.pi/8) for i in range(3))
   length=math.sqrt(dot(ray,ray)); ray=tuple(v/length for v in ray)
   nearest=1000
   for vertices in mesh.parts.values():
    for i in range(0,len(vertices),3):
     a,b,c=vertices[i:i+3]; e1=sub(b,a); e2=sub(c,a); p=cross(ray,e2); det=dot(e1,p)
     if abs(det)<1e-9:continue
     t=sub(origin,a); u=dot(t,p)/det
     if u<0 or u>1:continue
     q=cross(t,e1); v=dot(ray,q)/det
     if v<0 or u+v>1:continue
     distance=dot(e2,q)/det
     if 0<distance<nearest:nearest=distance
   clear.append(nearest==1000)
  self.assertTrue(clear[0],'The centre-top ray must reach blue sky instead of a near mountain wall')
  self.assertGreaterEqual(sum(clear),2,'An upper patch of sky must remain visible between forest silhouettes')

 def test_exported_scene_uses_portable_blue_gradient_sky_clouds_and_haze(self):
  assets,scenes=art.ASSETS,art.SCENES
  with tempfile.TemporaryDirectory() as directory:
   try:
    art.ASSETS=Path(directory)/'assets'; art.SCENES=Path(directory)/'scenes'
    (art.ASSETS/'world').mkdir(parents=True)
    (art.ASSETS/'world/world.json').write_text(json.dumps(self.world))
    art.generate_terrain()
    scene=tomllib.loads((art.SCENES/'Willowmere.scene.toml').read_text())
    self.assertEqual(scene['entities'][0]['scripts'][0]['type'],'OathmereClient')
    skies=[e['sky'] for e in scene['entities'] if 'sky' in e]
    self.assertEqual(len(skies),1)
    sky=skies[0]
    self.assertFalse(sky['physical_sky'],'Authored cool gradient should remain visible behind the town')
    self.assertGreater(sky['cloud_coverage'],.1)
    self.assertGreater(sky['fog_density'],0)
    self.assertGreater(sky['zenith_color'][2],sky['zenith_color'][0])
    self.assertGreater(sky['horizon_color'][2],sky['horizon_color'][0])
    doc=json.loads((art.ASSETS/'models/Village.gltf').read_text())
    self.assertTrue(doc.get('images'),'Curated restrained surface wear must survive world export')
    self.assertTrue(all('/vendor/polyhaven/' in image['uri'] for image in doc['images']))
   finally:art.ASSETS,art.SCENES=assets,scenes

 def test_world_regeneration_preserves_actors_and_exposes_leaf_only_visibility(self):
  assets,scenes=art.ASSETS,art.SCENES
  with tempfile.TemporaryDirectory() as directory:
   try:
    art.ASSETS=Path(directory)/'assets'; art.SCENES=Path(directory)/'scenes'
    (art.ASSETS/'world').mkdir(parents=True)
    world={**self.world,'scenery':[]}
    (art.ASSETS/'world/world.json').write_text(json.dumps(world))
    actors=art.ASSETS/'models/characters/TravellerAnimated.bin'; actors.parent.mkdir(parents=True)
    actors.write_bytes(b'actor owned by another generator')
    art.generate_world()
    self.assertEqual(actors.read_bytes(),b'actor owned by another generator')
    regenerated=json.loads((art.ASSETS/'world/world.json').read_text())
    self.assertGreater(len(regenerated['scenery']),30)
    self.assertEqual(regenerated['resources'],self.world['resources'])
    self.assertEqual(regenerated['items'],self.world['items'])
    prefab=tomllib.loads((art.ASSETS/'prefabs/WillowTree.prefab.toml').read_text())
    leaves=[e for e in prefab['entities'] if e['name'].startswith('WillowTree leaf')]
    self.assertEqual({(e['name'],e['mesh']['index']) for e in leaves},
                     {('WillowTree leaflight',2),('WillowTree leaf',3),('WillowTree leafdark',4)})
    self.assertTrue(all(e['mesh_renderer'] for e in leaves))
    first={p.relative_to(directory).as_posix():p.read_bytes() for p in Path(directory).rglob('*') if p.is_file()}
    art.generate_world()
    second={p.relative_to(directory).as_posix():p.read_bytes() for p in Path(directory).rglob('*') if p.is_file()}
    self.assertEqual(first,second)
    expected={'assets/world/world.json','assets/models/Village.gltf','assets/models/Village.bin',
     'assets/models/CountrysideHorizon.gltf','assets/models/CountrysideHorizon.bin',
     'assets/models/WillowTree.gltf','assets/models/WillowTree.bin','assets/models/CopperRock.gltf','assets/models/CopperRock.bin',
     'assets/prefabs/WillowTree.prefab.toml','assets/prefabs/CopperRock.prefab.toml','scenes/Willowmere.scene.toml',
     'assets/models/characters/TravellerAnimated.bin'}
    for identifier in (b['id'] for b in self.world['buildings']):
     expected.add(f'assets/prefabs/WillowmereHouse{identifier}.prefab.toml')
     for part in ('Structure','Roof'):
      for extension in ('gltf','bin'):expected.add(f'assets/models/WillowmereHouse{identifier}{part}.{extension}')
    expected.add('assets/textures/world-paths.png')
    self.assertEqual(set(first),expected)
   finally:art.ASSETS,art.SCENES=assets,scenes


if __name__=='__main__':unittest.main()
