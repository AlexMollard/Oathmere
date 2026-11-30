import copy
import json
import math
import collections
import re
import tomllib
from pathlib import Path
import unittest
from tools import world_density as density,generate_art as art,presentation_scene

ROOT=Path(__file__).resolve().parents[2]

class WorldDensityTests(unittest.TestCase):
 @classmethod
 def setUpClass(cls):
  cls.original=json.loads((ROOT/'game/assets/world/world.json').read_text())
  cls.world=density.compose(copy.deepcopy(cls.original))
  cls.added=[p for p in cls.world['dressing'] if p.get('density')]

 def test_density_is_substantial_and_identities_are_stable(self):
  self.assertTrue(400<=sum(p['kind']=='tree' for p in self.added)<=600)
  self.assertTrue(100<=sum(p['kind']=='prop' for p in self.added)<=200)
  wet=[p for p in self.world['densityFoliage'] if p.get('assetVendor')!='kenney']
  dry=[p for p in self.world['densityFoliage'] if p.get('assetVendor')=='kenney']
  self.assertTrue(300<=len(wet)<=700,'Bank reeds retain their own population')
  self.assertTrue(300<=len(dry)<=450,'Authored dry patches add substantial low understory')
  self.assertTrue(650<=len(wet)+len(dry)<=1000)
  records=self.world['dressing']+self.world['densityFoliage']+self.world['densityAreas']
  self.assertEqual(len(records),len({p['id'] for p in records}))
  self.assertEqual(self.world,density.compose(copy.deepcopy(self.world)))
  self.assertEqual([r for r in self.original['resources'] if not r.get('harvestTree')],[r for r in self.world['resources'] if not r.get('harvestTree')])
  for key in ('buildings','residents','paths','localStories'):
   self.assertEqual(self.original[key],self.world[key])
  self.assertEqual([p for p in self.original['dressing'] if not p.get('density')],[p for p in self.world['dressing'] if not p.get('density')])

 def test_all_density_respects_routes_homes_water_and_work(self):
  for p in self.added:
   if max(abs(p['x']),abs(p['z']))<=44:self.assertTrue(any(math.hypot(p['x']-x,p['z']-z)<9 for _,x,z,*_ in density.VILLAGE_POCKETS))
   for route in self.world['paths']:self.assertGreater(art.path_distance(p['x'],p['z'],route),p['radius']+.22,(p['id'],route['name']))
   for rect in self.world['water']+self.world['buildings']:
    self.assertGreater(art.rectangle_distance(p['x'],p['z'],rect),p['radius']+.22,(p['id'],rect['id']))
   for resource in self.world['resources']:
    if resource.get('harvestTree'):continue
    self.assertGreater(math.hypot(p['x']-resource['x'],p['z']-resource['z']),p['radius']+2,(p['id'],resource['id']))
   for resident in self.world['residents']:
    stops=[(s['x'],s['z']) for s in resident.get('routine',[resident])]
    for a,b in zip(stops,stops[1:]+stops[:1]):
     self.assertGreater(density._segment_distance(p['x'],p['z'],a,b),p['radius']+1.6,(p['id'],resident['id']))

 def test_models_stay_shared_and_at_human_scale(self):
  for plant in self.world['densityFoliage']:
   if plant.get('assetVendor')=='kenney':continue
   self.assertLess(min(art.rectangle_distance(plant['x'],plant['z'],water) for water in self.world['water']),4)
  manifest=json.loads((ROOT/'game/assets/vendor/kaykit/import-manifest.json').read_text())
  bounds={p['model']:p for p in manifest['environmentBounds']}
  nature=json.loads((ROOT/'game/assets/vendor/kenney_nature/import-manifest.json').read_text())
  bounds.update({p['model']:p for p in nature['models']})
  woodland=json.loads((ROOT/'game/assets/vendor/quaternius_nature/import-manifest.json').read_text())
  bounds.update({p['model']:p for p in woodland['models']})
  for p in self.added+self.world['densityFoliage']:
   b=bounds[p['model']+'.gltf'];height=(b['max'][1]-b['min'][1])*p['scale']
   if p.get('kind')=='tree':self.assertTrue(4.8<height<7.3)
   elif p.get('anchor'):self.assertTrue(1.2<height-p.get('sink',0)<2)
   elif p.get('kind')=='prop':self.assertTrue(.25<height<1.1)
   elif p.get('assetVendor')=='kenney':self.assertTrue(.25<=height<=.6)
   else:self.assertLess(height,.4)
  placements=presentation_scene.placements(ROOT/'game/assets',self.world)
  self.assertLess(len(placements),2600)
  scene=tomllib.loads(presentation_scene.scene_additions(ROOT/'game/assets',self.world))
  visible=[e for e in scene.get('entities',[]) if 'mesh'in e and e.get('mesh_renderer_visible',True)]
  unbanded=[e for e in visible if 'lod_level'not in e];trees=collections.defaultdict(dict)
  for entity in visible:
   if 'lod_level'not in entity:continue
   role,identity=re.sub(r'_LOD[12]$','',entity['name']).split('_',1)
   self.assertIn(role,('Trunk','Canopy'))
   level=entity['lod_level'];band=(level['min_distance'],level['max_distance'])
   self.assertNotIn(role,trees[identity].setdefault(band,{}),'Each tree has one primitive per role and band')
   trees[identity][band][role]=entity
  for identity,bands in trees.items():
   self.assertEqual(set(bands),{(0,32),(32,64),(64,0)})
   for band,parts in bands.items():
    self.assertEqual(set(parts),{'Trunk','Canopy'})
    for field in ('position','euler','scale'):
     self.assertEqual(parts['Trunk'][field],parts['Canopy'][field])
     self.assertEqual(parts['Trunk'][field],bands[(0,32)]['Trunk'][field],'Every level uses the same distance centre/transform')
   # Hierarchy.hpp uses min-inclusive/max-exclusive 3D squared distance.
   for distance in (0,31.999,32,63.999,64,1000):
    active=[parts for (low,high),parts in bands.items() if distance>=low and (high==0 or distance<high)]
    self.assertEqual(len(active),1,'No doubled representation or transition gap')
  # Conservative before-frustum bound: every unbanded mesh and every tree could
  # be in view, but only one paired LOD per tree; hidden cut stumps do not render.
  active_upper=len(unbanded)+sum(max(map(len,bands.values())) for bands in trees.values())
  self.assertLess(active_upper,2600,'Retain the approved active primitive ceiling without counting hidden stumps or all LODs')
  # Eight-metre grid plus its half-diagonal encloses every possible32m near disk,
  # regardless of camera height, throughout the playable map and camera offset.
  centers=[bands[(0,32)]['Trunk']['position'] for bands in trees.values()]
  radius=32+math.sqrt(2)*4
  local_near=max(2*sum((p[0]-x)**2+(p[2]-z)**2<radius**2 for p in centers)
                 for x in range(-160,161,8) for z in range(-160,161,8))
  self.assertLess(len(unbanded)+local_near,2600,'Worst conservative local near-detail budget retains the original ceiling')
  print(f'Density budget: {len(unbanded)} unbanded + {len(trees)} exclusive trunk/canopy pairs = {active_upper} active upper bound; local near upper bound {local_near}.')
  self.assertGreaterEqual(len(placements),len(self.added)+len(self.world['densityFoliage']))
  self.assertTrue(all(p['model'] in bounds for p in placements))
  self.assertLess(len(json.dumps(self.world).encode()),4*1024*1024)
  self.assertLess(len(self.world['scenery'])+len(self.added)+len(self.world['densityAreas']),4096)

 def test_dry_understory_is_grouped_clear_nonblocking_and_visually_varied(self):
  dry=[p for p in self.world['densityFoliage'] if p.get('assetVendor')=='kenney']
  counts={model:sum(p['model']==model for p in dry)for model in ('grass_leafs','plant_bushSmall','grass')}
  self.assertTrue(.70<=counts['grass_leafs']/len(dry)<=.80)
  self.assertTrue(.20<=counts['plant_bushSmall']/len(dry)<=.30)
  self.assertEqual(counts['grass'],0,'Built-in surface grass replaces upright imported tufts')
  self.assertGreater(len({tuple(p['tint'])for p in dry}),2)
  scenery_ids={p['id']for p in art.village(self.world,scenery_only=True).scenery}
  for p in dry:
   x,z=p['x'],p['z']
   self.assertGreaterEqual(p['id'],50000);self.assertIn(p['id'],scenery_ids)
   self.assertEqual(p['habitat'],'dry');self.assertFalse(p.get('blocksMovement',False))
   self.assertTrue(any(((x-cx)/rx)**2+((z-cz)/rz)**2<1.1 for _,cx,cz,rx,rz,_ in density.COPSES+density.VILLAGE_POCKETS),'Dry plants stay in authored patches')
   for path in self.world['paths']:self.assertGreater(art.path_distance(x,z,path),1.1)
   for rect in self.world['water']:self.assertGreater(art.rectangle_distance(x,z,rect),.72)
   for rect in self.world['buildings']:self.assertGreater(art.rectangle_distance(x,z,rect),4.22)
   for resource in (r for r in self.world['resources'] if not r.get('harvestTree')):
    self.assertGreater(math.hypot(x-resource['x'],z-resource['z']),2.22)
   for trunk in self.added:
    self.assertGreater(math.hypot(x-trunk['x'],z-trunk['z']),trunk['radius']+1.02)
   for resident in self.world['residents']:
    stops=[(stop['x'],stop['z'])for stop in resident.get('routine',[resident])]
    for a,b in zip(stops,stops[1:]+stops[:1]):self.assertGreater(density._segment_distance(x,z,a,b),1.82)

 def test_density_clearance_is_independent_of_generated_scenery_input(self):
  fresh=copy.deepcopy(self.original);fresh['scenery']=[]
  first=density.compose(fresh)
  regenerated=copy.deepcopy(first);regenerated['scenery']=art.village(first,scenery_only=True).scenery
  second=density.compose(regenerated)
  for key in ('dressing','densityFoliage','densityAreas'):
   self.assertEqual(first[key],second[key],key)
  first_scenery=art.village(first,scenery_only=True).scenery
  self.assertEqual(first_scenery,art.village(second,scenery_only=True).scenery)
  # Original hard-coded village oaks, quarry rocks, walls and furniture remain
  # real clearance obstacles even when no prior generated scenery was supplied.
  canonical={p['id']:p for p in first_scenery if p.get('blocksMovement')}
  base=copy.deepcopy(first);base['dressing']=[p for p in base['dressing']if not p.get('density')];base['densityAreas']=[]
  blockers=[p for p in art.village(base,scenery_only=True).scenery if p.get('blocksMovement')]
  self.assertTrue(any(p['name']=='Oak tree'for p in blockers))
  self.assertTrue(any(p['name']=='Quarry boulder'for p in blockers))
  for prop in first['dressing']:
   if not prop.get('density'):continue
   self.assertIn(prop['id'],canonical)
   for obstacle in blockers:
    if 'minX'in obstacle:self.assertGreater(art.rectangle_distance(prop['x'],prop['z'],obstacle),prop['radius']+.5)
    else:self.assertGreater(math.hypot(prop['x']-obstacle['x'],prop['z']-obstacle['z']),prop['radius']+obstacle.get('radius',.5)+.8)

if __name__=='__main__':unittest.main()
