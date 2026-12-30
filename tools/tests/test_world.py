"""Canonical layout, connected destinations, horizon and portable atmosphere."""
import collections
import functools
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
  self.assertEqual(len([r for r in world['resources'] if not r.get('harvestTree')]),51)
  # 733 gathering resources across the regions plus the choppable trees added to the village.
  self.assertEqual(len(world['resources']),733+len(world['villageTrees']))
  self.assertEqual(len(world['regions']),9)
  self.assertEqual(world['bounds'],dict(minX=-120,maxX=120,minZ=-120,maxZ=120,cellSize=1))
  self.assertEqual({b['id'] for b in world['buildings']},{301,302,303,*range(310,317)})
  self.assertEqual((world['guide']['id'],world['slime']['id']),(101,201))
  tiers={metal+'_'+kind for metal in ('copper','iron','steel') for kind in ('bar','sword','mace','dagger','axe','pickaxe','shield','helm','body','legs','gauntlets','boots','charm')}|{hide+'_'+kind for hide in ('ranger','hound','boar') for kind in ('hood','body','legs','gloves','boots')}
  self.assertEqual({i['id'] for i in world['items']},tiers|{'log','oak_log','ore','iron_ore','coin','bread','bronze_axe','bronze_pickaxe','bronze_sword','reed_rod','tempered_sword','warden_blade','rat_hide','hound_hide','leather','hound_leather','ghoul_tooth','raw_minnow','minnow','raw_perch','perch','coal','elm_log','boar_hide','boar_leather','wight_bone','fish_stew','raw_pike','pike','raw_boar','roast_boar','pike_pie','bound_rod','elm_rod','knife','needle','tinderbox','arrow_shaft','softwood_bow','oak_bow','elm_bow'}|{metal+'_'+kind for metal in ('copper','iron','steel') for kind in ('arrow','arrowhead')})
  self.assertGreaterEqual(len(world.get('paths',[])),12)
  names={p['name'].lower() for p in world['landmarks']}
  self.assertTrue({'arrival','market green','willow bank','quarry','slime meadow'}<=names)
  ore=[r for r in world['resources'] if r['kind']=='ore']
  self.assertTrue(all(math.hypot(r['x']-world['slime']['x'],r['z']-world['slime']['z'])>24 for r in ore))
  for tree in (r for r in world['resources'] if r['kind']=='tree' and not r.get('harvestTree')):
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
  obstacles=[('building',o) for o in world['buildings']]+[('water',o) for o in world['water']]
  obstacles += [('scenery',o) for o in world['scenery'] if o.get('blocksMovement',False)]
  obstacles += [('resource',o) for o in world['resources']]
  def blocks(x,z,kind,o):
   if kind=='building':return building_blocks(x,z,o)
   if 'minX' in o:return inside(x,z,o)
   radius=o.get('collisionRadius',.5) if kind=='resource' else o['radius']
   return math.hypot(x-o['x'],z-o['z'])<radius+clearance
  bins=collections.defaultdict(list)
  probes=[]
  for kind,o in obstacles:
   if 'minX' in o:x0,x1,z0,z1=o['minX']-clearance,o['maxX']+clearance,o['minZ']-clearance,o['maxZ']+clearance
   else:
    radius=(o.get('collisionRadius',.5) if kind=='resource' else o['radius'])+clearance
    x0,x1,z0,z1=o['x']-radius,o['x']+radius,o['z']-radius,o['z']+radius
   for ix in range(math.floor(x0/8),math.floor(x1/8)+1):
    for iz in range(math.floor(z0/8),math.floor(z1/8)+1):bins[ix,iz].append((kind,o))
   probes.extend(((x0,(z0+z1)/2),(x1,(z0+z1)/2),((x0+x1)/2,z0),((x0+x1)/2,z1)))
  @functools.lru_cache(maxsize=None)
  def blocked(x,z):
   return any(blocks(x,z,kind,o) for kind,o in bins.get((math.floor(x/8),math.floor(z/8)),()))
  # Independent brute-force equivalence checks protect bin edges and strict
  # circular/inclusive rectangle padding without coupling to engine pathfinding.
  probes += [(world['bounds']['minX']+(i*.61803398875%1)*240,world['bounds']['minZ']+(i*.41421356237%1)*240) for i in range(100)]
  probes += [(float(x),float(z)) for x in range(-120,121,8) for z in range(-120,121,8)]
  for x,z in probes:self.assertEqual(blocked(x,z),any(blocks(x,z,kind,o) for kind,o in obstacles),(x,z))
  bounds=world['bounds']; start=(round((world['spawn']['x']-.25)*2),round((world['spawn']['z']-.25)*2))
  seen={start}; pending=collections.deque([start])
  while pending:
   x,z=pending.popleft()
   for dx,dz in ((1,0),(-1,0),(0,1),(0,-1)):
    p=(x+dx,z+dz)
    if p not in seen and bounds['minX']<=p[0]/2+.25<bounds['maxX'] and bounds['minZ']<=p[1]/2+.25<bounds['maxZ'] and not blocked(p[0]/2+.25,p[1]/2+.25):
     seen.add(p); pending.append(p)
  self.assertFalse(blocked(start[0]/2+.25,start[1]/2+.25))
  def near(target,reach):
   # A lattice proves access to the surrounding ground. If its centres miss
   # a narrow interaction annulus, prove a continuous final segment exactly.
   def clear_segment(a,b):
    dx,dz=b[0]-a[0],b[1]-a[1];length2=dx*dx+dz*dz
    for kind,o in obstacles:
     if 'minX' not in o:
      t=max(0,min(1,((o['x']-a[0])*dx+(o['z']-a[1])*dz)/length2)) if length2 else 0
      if blocks(a[0]+t*dx,a[1]+t*dz,kind,o):return False
      continue
     # Rectangle and enterable-wall predicates change only at these planes.
     xs=[o['minX']-clearance,o['maxX']+clearance];zs=[o['minZ']-clearance,o['maxZ']+clearance]
     if kind=='building' and o.get('enterable'):
      inset=o['wallThickness']+clearance;half=o['doorWidth']/2-clearance
      xs += [o['minX']+inset,o['maxX']-inset,(o['minX']+o['maxX'])/2-half,(o['minX']+o['maxX'])/2+half]
      zs += [o['minZ']+inset,o['maxZ']-inset,(o['minZ']+o['maxZ'])/2-half,(o['minZ']+o['maxZ'])/2+half]
     cuts={0.,1.}
     if dx:cuts.update((x-a[0])/dx for x in xs if 0<(x-a[0])/dx<1)
     if dz:cuts.update((z-a[1])/dz for z in zs if 0<(z-a[1])/dz<1)
     ordered=sorted(cuts);cuts.update((l+r)/2 for l,r in zip(ordered,ordered[1:]))
     if any(blocks(a[0]+t*dx,a[1]+t*dz,kind,o) for t in cuts):return False
    return True
   for ix in range(math.floor((target['x']-reach-.25)*2),math.ceil((target['x']+reach-.25)*2)+1):
    for iz in range(math.floor((target['z']-reach-.25)*2),math.ceil((target['z']+reach-.25)*2)+1):
     if (ix,iz) in seen and math.hypot(ix/2+.25-target['x'],iz/2+.25-target['z'])<=reach:return True
   for ix in range(math.floor((target['x']-reach-1-.25)*2),math.ceil((target['x']+reach+1-.25)*2)+1):
    for iz in range(math.floor((target['z']-reach-1-.25)*2),math.ceil((target['z']+reach+1-.25)*2)+1):
     if (ix,iz) not in seen:continue
     a=(ix/2+.25,iz/2+.25);distance=math.hypot(a[0]-target['x'],a[1]-target['z'])
     ratio=(reach-1e-6)/distance
     b=(target['x']+(a[0]-target['x'])*ratio,target['z']+(a[1]-target['z'])*ratio)
     if not blocked(*b) and math.hypot(b[0]-target['x'],b[1]-target['z'])<=reach and clear_segment(a,b):return True
   return False
  for target in [world['guide'],world['slime'],world['warden'],*world.get('residents',[]),*world['stations'],*world['resources']]:
   self.assertTrue(near(target,max(1.6,target.get('collisionRadius',0)+.37) if target.get('harvestTree') else 1.6),target)
  for target in world['landmarks']:
   self.assertTrue(near(target,2.1),target)

 def test_skill_definitions_and_unlock_recipes_share_valid_catalog_references(self):
  progression=self.world['progression']
  self.assertEqual(progression['maxLevel'],50)
  self.assertEqual(progression['xpThresholds'],[25*(level-1)*level for level in range(1,51)],'Old saves keep their levels only on this curve')
  skills={skill['id']:skill for skill in progression['skills']}
  self.assertEqual(set(skills),{'woodcutting','mining','fishing','cooking','smithing','leatherworking','fletching','firemaking','combat'})
  items={item['id']:item for item in self.world['items']}
  stations={station['id']:station['kind'] for station in self.world['stations']}
  recipes={recipe['id']:recipe for recipe in self.world['recipes']}
  self.assertEqual(len(recipes),len(self.world['recipes']))
  bench=dict(smithing={'furnace','anvil','contract'},cooking={'hearth'},leatherworking={'tannery'})
  hands=dict(fletching='knife',leatherworking='needle',firemaking='tinderbox')
  for id,recipe in recipes.items():
   with self.subTest(recipe=id):
    self.assertIn(recipe['command'],('interact','work'))
    if recipe['target']==0:self.assertEqual((recipe['command'],recipe['tool']),('work',hands[recipe['requiredSkill']]));self.assertIn(recipe['tool'],items)
    else:self.assertIn(stations[recipe['target']],bench[recipe['requiredSkill']])
    self.assertTrue(1<=recipe['requiredLevel']<=50);self.assertGreater(recipe['xp'],0)
    self.assertTrue(recipe['inputs'] and set(recipe['inputs'])<=set(items));self.assertTrue(all(count>0 for count in recipe['inputs'].values()))
    self.assertEqual('fireSeconds' in recipe,'output' not in recipe)
    if 'fireSeconds' in recipe:self.assertEqual(recipe['target'],0);continue
    self.assertIn(recipe['output']['item'],items);self.assertGreater(recipe['output']['count'],0)
    self.assertNotIn(recipe['output']['item'],recipe['inputs'])
  # Clicking the furnace or anvil must keep making what the first quest asks for.
  for id,target in (('copper_bar',601),('copper_sword',602)):self.assertEqual((recipes[id]['command'],recipes[id]['target'],recipes[id]['requiredLevel']),('interact',target,1))
  self.assertEqual((recipes['artisan_contract']['requiredLevel'],recipes['artisan_contract']['requiredAdventureStage']),(3,4))
  aliases={entry['id']:entry['interactionTarget'] for entry in self.world['scenery'] if 'interactionTarget' in entry}
  self.assertEqual(aliases,{7010:602,7011:601,7020:605,7021:606})
  # Everything a player can need has a source: gathered, dropped, bought, made or given at the start.
  have={'coin','bronze_axe','bronze_pickaxe','bronze_sword','bread'}|{rule['item'] for rule in self.world['gathering']}|{row['item'] for row in self.world['shop']['stock']}|{drop['item'] for enemy in self.world['enemies'] for drop in enemy['drops']}|{recipe['output']['item'] for recipe in recipes.values() if 'output' in recipe}
  self.assertEqual(set(items)-have,set(),'items nobody can obtain')
  for rule in self.world['gathering']:
   self.assertTrue(any(node['kind']==rule['kind'] and node.get('tier',1)==rule['tier'] for node in self.world['resources']),rule)
   self.assertTrue(any(item['tool'] and item.get('tier',1)>=rule['toolTier'] and item['tool']=={'tree':'axe','ore':'pickaxe','fish':'rod'}[rule['kind']] for item in items.values()),rule)
  for slot in ('weapon','offhand','head','body','hands','legs','feet','trinket'):
   worn=[item for item in items.values() if item['equipmentSlot']==slot];self.assertGreaterEqual(len(worn),2,slot)
   if slot not in ('weapon','trinket'):
    # A higher tier of the same weight always protects better.
    best=[max(i.get('block',0) for i in worn if i['id'].startswith(metal+'_')) for metal in ('copper','iron','steel')];self.assertEqual(best,sorted(set(best)),slot)
  best=sum(max((i.get('block',0) for i in items.values() if i['equipmentSlot']==slot),default=0) for slot in ('offhand','head','body','hands','legs','feet','trinket'))
  self.assertLess(best,60,'Later tiers need room below the 75% cap')

 def test_scene_instantiates_three_independent_houses_on_the_same_map(self):
  from tools.presentation_scene import scene_preamble,scene_additions
  scene=tomllib.loads(scene_preamble()+scene_additions(ROOT/'game/assets',self.world))
  instances=[p for p in scene['prefab_instances'] if p['name'].startswith('House_')]
  self.assertEqual({p['name'] for p in instances},{'House_'+str(b['id']) for b in self.world['buildings']})
  for instance in instances:
   identifier=int(instance['name'].split('_')[1]);building=next(b for b in self.world['buildings'] if b['id']==identifier)
   self.assertEqual(instance['prefab'],'WillowmereHouse'+str(identifier))
   self.assertEqual(instance['position'],[(building['minX']+building['maxX'])/2,building.get('baseHeight',0),(building['minZ']+building['maxZ'])/2])

 def test_distant_landscape_surrounds_authoritative_playable_ground_without_a_close_edge(self):
  mesh=art.village(self.world)
  self.assertTrue('landscape' in mesh.parts,'The village needs a surrounding distant landscape')
  vertices=mesh.parts['landscape']
  for axis in (0,2):
   self.assertLessEqual(min(v[axis] for v in vertices),-200)
   self.assertGreaterEqual(max(v[axis] for v in vertices),200)
  self.assertGreater(max(v[1] for v in vertices),3)
  terrain=self.world['terrain'];nx=len(terrain['xs']);bounds=self.world['bounds']
  # Independently index the serialized z-major lattice consumed by the client.
  samples={(x,z):terrain['heights'][j*nx+i] for j,z in enumerate(terrain['zs']) for i,x in enumerate(terrain['xs'])}
  playable=[v for v in mesh.parts['grass'] if bounds['minX']<=v[0]<=bounds['maxX'] and bounds['minZ']<=v[2]<=bounds['maxZ']]
  self.assertTrue(playable)
  for vertex in playable:
   self.assertIn((vertex[0],vertex[2]),samples)
   # Ten micrometres covers float32 export rounding of the metre-scale heights.
   self.assertAlmostEqual(vertex[1],samples[(vertex[0],vertex[2])],delta=1e-5)
  self.assertGreater(max(v[1] for v in playable if abs(v[0])<=40 and abs(v[2])<=40),.1,
                     'Authored interior shoulders must remain visibly non-flat')
  self.assertGreater(max(v[1] for v in mesh.parts['grass']),1)
  self.assertLess(sum(len(v)//3 for v in mesh.parts.values()),320000)

 def test_low_arrival_camera_has_open_upper_sightlines_through_the_actual_landscape(self):
  # Hand-derived from focus(.5,.8,-9.5), yaw45, pitch15, distance18, FOV45.
  # Cast against the actual distant terrain triangles, rather than merely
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
  self.assertGreaterEqual(sum(clear),2,'An upper patch of sky must remain visible above distant terrain')

 def test_exported_scene_uses_portable_dusk_gradient_sky_clouds_and_haze(self):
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
    self.assertFalse(sky['physical_sky'],'Authored dusk gradient should remain visible behind the town')
    self.assertGreater(sky['cloud_coverage'],.1)
    self.assertGreater(sky['fog_density'],0)
    self.assertGreater(sky['zenith_color'][2],sky['zenith_color'][0])
    self.assertGreater(sky['horizon_color'][0],sky['zenith_color'][0]*2,'A warm dusk horizon under a cold zenith')
    doc=json.loads((art.ASSETS/'models/Village.gltf').read_text())
    self.assertTrue(doc.get('images'),'Curated restrained surface wear must survive world export')
    self.assertTrue(all('/village/' in image['uri'] for image in doc['images']))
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
                     {('WillowTree leafwillow',1)})
    self.assertTrue(all(e['mesh_renderer'] for e in leaves))
    # The village dressing avoids the saved scenery, so the first pass from an empty scenery list
    # settles the world; regeneration must then be a fixed point.
    art.generate_world()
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
    expected.update(f'assets/models/WillowmereHouse303Cutaway_{side}.{extension}'
                    for side in ('West','East','North','South') for extension in ('gltf','bin'))
    expected.add('assets/textures/world-paths.png')
    expected.update('assets/models/'+name+'.'+extension for name in ('GrassGrowth','GrassExclusions','VillageOak') for extension in ('gltf','bin'))
    expected.add('assets/prefabs/VillageOak.prefab.toml')
    expected.update('assets/models/'+name+'.'+extension for name in ('GreywatchBeacon','WardenWestWard','WardenEastWard') for extension in ('gltf','bin'))
    expected.update('assets/vendor/kenney_castle/'+name for name in ('License.txt','CREDITS.txt','import-manifest.json'))
    expected.update(p for p in first if p.startswith('assets/village/'))
    # The procedural village kit: one baked dressing mesh, one model and prefab per tree shape, and the textures they use.
    expected.update('assets/models/'+name+'.'+extension for name in ('VillageDressing','VillageTree_Apple','VillageTree_Ash','VillageTree_Birch','VillageTree_Fir','VillageTree_OakBroad','VillageTree_OakOld','VillageTree_OakTall') for extension in ('gltf','bin'))
    expected.update('assets/prefabs/'+name+'.prefab.toml' for name in ('VillageTree_Apple','VillageTree_Ash','VillageTree_Birch','VillageTree_Fir','VillageTree_OakBroad','VillageTree_OakOld','VillageTree_OakTall'))
    # Each textured house part also carries a trim mesh.
    expected.update(p.replace(part+'.',part+'Trim.') for p in list(expected) for part in ('Structure','Cutaway_West','Cutaway_East','Cutaway_North','Cutaway_South') if p.startswith('assets/models/WillowmereHouse') and part+'.' in p and '303Structure' not in p)
    self.assertEqual(set(first),expected)
   finally:art.ASSETS,art.SCENES=assets,scenes


if __name__=='__main__':unittest.main()
