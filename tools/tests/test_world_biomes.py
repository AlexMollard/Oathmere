"""Climate-chart examples and the authored local ecotones, without a terrain oracle."""
import copy
import json
import math
from pathlib import Path
import unittest

from tools import world_biomes as biomes

ROOT=Path(__file__).resolve().parents[2]


class WorldBiomeTests(unittest.TestCase):
 @classmethod
 def setUpClass(cls):
  cls.original=json.loads((ROOT/'game/assets/world/world.json').read_text())
  cls.world=biomes.compose(copy.deepcopy(cls.original))

 def test_chart_families_follow_latitude_and_wetness(self):
  cases=((3,.95,'tropical_wet_forest'),(8,.60,'tropical_dry_forest'),(12,.4,'tropical_woodland'),
         (15,.25,'tropical_scrub'),(27,.9,'subtropical_forest'),(28,.55,'subtropical_woodland'),
         (27,.3,'subtropical_scrub'),(27,.12,'desert'),(27,.02,'extreme_desert'),
         (48,.95,'temperate_wet_forest'),(48,.65,'temperate_woodland'),(48,.3,'steppe'),
         (48,.1,'cold_desert'),(60,.7,'boreal_forest'),(70,.6,'tundra'),(82,.6,'ice_cap'),
         (72,.05,'polar_desert'))
  for latitude,wetness,expected in cases:
   with self.subTest(latitude=latitude,wetness=wetness):
    self.assertEqual(biomes.classify(latitude,0,wetness,continentality=0)['biomeId'],expected)
    self.assertEqual(biomes.classify(-latitude,0,wetness,continentality=0)['biomeId'],expected)
  self.assertEqual(biomes.classify(36,0,.45,continentality=0,coast='west')['biomeId'],'mediterranean')

 def test_altitude_and_rain_shadow_have_physical_direction_without_latitude_teleport(self):
  low=biomes.classify(48,350,.7,continentality=.35)
  high=biomes.classify(48,3000,.7,continentality=.35)
  snow=biomes.classify(3,8000,.9)
  lee=biomes.classify(48,350,.7,continentality=.35,rain_shadow=.9)
  self.assertLess(high['temperature'],low['temperature']-10)
  self.assertIn(high['biomeId'],('boreal_forest','tundra'))
  self.assertEqual(snow['biomeId'],'ice_cap')
  self.assertLess(lee['moisture'],low['moisture']-.4)
  self.assertNotEqual(lee['biomeId'],low['biomeId'])
  self.assertGreater(biomes.classify(48,0,.65,coast='west')['moisture'],biomes.classify(48,0,.65,coast='inland')['moisture'])

 def test_wetlands_retain_their_latitudinal_base_climate(self):
  for latitude,expected in ((5,'tropical_wetland'),(28,'subtropical_wetland'),(48,'temperate_wetland'),(68,'polar_wetland')):
   ordinary=biomes.classify(latitude,0,.7)
   wet=biomes.classify(latitude,0,.7,wetland=True)
   self.assertEqual(wet['biomeId'],expected)
   self.assertEqual(wet['baseBiomeId'],ordinary['biomeId'])
  self.assertEqual(biomes.classify(82,0,.7,wetland=True)['biomeId'],'ice_cap')

 def test_compose_is_idempotent_and_leaves_all_existing_world_records_untouched(self):
  for key,value in self.original.items():
   if key not in ('biomeClimate','biomeRegions'):self.assertEqual(self.world[key],value,key)
  second=biomes.compose(copy.deepcopy(self.world))
  self.assertEqual(second,self.world)
  custom=copy.deepcopy(self.world);custom['biomeRegions'].append({'id':'author:future','layer':'reserved'})
  self.assertIn({'id':'author:future','layer':'reserved'},biomes.compose(custom)['biomeRegions'])
  ids=[region['id'] for region in self.world['biomeRegions']]
  self.assertEqual(len(ids),len(set(ids)))
  self.assertEqual(self.world['biomeClimate']['latitude'],48)
  self.assertEqual(self.world['biomeClimate']['baseElevation'],350)

 def test_current_map_stays_temperate_and_quarries_are_exposure_not_fake_deserts(self):
  for region in self.original['regions']:
   b=region['bounds'];result=biomes.sample(self.world,(b['minX']+b['maxX'])/2,(b['minZ']+b['maxZ'])/2,12)
   self.assertTrue(result['baseBiomeId'].startswith('temperate_'),(region['name'],result))
   self.assertEqual(result['latitude'],48)
   self.assertAlmostEqual(result['elevation'],362)
  quarry=biomes.sample(self.world,80,-76,15)
  self.assertEqual(quarry['habitatId'],'exposed_pine_heath')
  self.assertEqual(quarry['treeFamily'],'B')
  self.assertNotIn('desert',quarry['biomeId'])
  self.assertEqual(biomes.sample(self.world,0,0,0)['habitatId'],'cultivated_village')

 def test_wetland_requires_real_shore_and_accessible_water_table(self):
  water=self.original['water'][0];x=water['maxX']+.5;z=(water['minZ']+water['maxZ'])/2
  low=biomes.sample(self.world,x,z,0)
  high=biomes.sample(self.world,x,z,5)
  dry=biomes.sample(self.world,x+25,z,0)
  self.assertGreater(low['wetlandWeight'],.85)
  self.assertEqual(low['biomeId'],'temperate_wetland')
  self.assertEqual(low['habitatId'],'riparian_wetland')
  self.assertEqual(high['wetlandWeight'],0)
  self.assertEqual(dry['wetlandWeight'],0)

 def test_fantasy_is_a_causal_local_overlay_and_never_changes_base_climate(self):
  w=self.original['warden'];inside=biomes.sample(self.world,w['x'],w['z'],0)
  ordinary=copy.deepcopy(self.world);ordinary['biomeRegions']=[r for r in ordinary['biomeRegions'] if r.get('layer')!='fantasy']
  base=biomes.sample(ordinary,w['x'],w['z'],0)
  self.assertEqual(inside['fantasyId'],'mirebound')
  self.assertEqual(inside['treeFamily'],'D')
  for key in ('baseBiomeId','biomeId','temperature','moisture'):self.assertEqual(inside[key],base[key],key)
  for x,z in ((w['x']+15,w['z']),(0,0),(-100,-50)):
   self.assertNotEqual(biomes.sample(self.world,x,z,0)['treeFamily'],'D')
  fantasies={r['fantasyId'] for r in self.world['biomeRegions'] if r.get('layer')=='fantasy'}
  self.assertEqual(fantasies,{'warded_grove','oathscar','mirebound'})
  self.assertTrue(all(r.get('cause') for r in self.world['biomeRegions']))

 def test_numeric_ecotones_are_continuous_across_region_and_water_boundaries(self):
  # x=-40 is the existing Willowfen/Willowmere edge. There must be no hard tint
  # or growth seam even though the dominant human-readable habitat may change.
  pairs=[((-40-.001,z),(-40+.001,z)) for z in (-20,0,20)]
  water=self.original['water'][0]
  pairs.extend((((water['maxX']+d-.001,8),(water['maxX']+d+.001,8)) for d in (0,2,5,8)))
  for left,right in pairs:
   a=biomes.sample(self.world,*left,0);b=biomes.sample(self.world,*right,0)
   for key in ('moisture','grassDensity','wetlandWeight'):
    self.assertLess(abs(a[key]-b[key]),.002,(key,left))
   self.assertLess(max(abs(x-y) for x,y in zip(a['terrainTint'],b['terrainTint'])),.002)

 def test_every_local_sample_is_finite_bounded_and_normalized(self):
  for x in range(-120,121,12):
   for z in range(-120,121,12):
    result=biomes.sample(self.world,x,z,10)
    for key in ('temperature','moisture','grassDensity','wetlandWeight','fantasyWeight'):self.assertTrue(math.isfinite(result[key]))
    for key in ('moisture','grassDensity','wetlandWeight','fantasyWeight'):self.assertTrue(0<=result[key]<=1)
    self.assertTrue(all(.5<=v<=1.25 for v in result['terrainTint']))
    self.assertAlmostEqual(sum(result['regionWeights'].values()),1,places=12)
    self.assertAlmostEqual(sum(result['treeWeights'].values()),1,places=12)

 def test_invalid_public_inputs_reject_nonfinite_values_and_have_deterministic_fallbacks(self):
  for value in (math.nan,math.inf,-math.inf):
   with self.assertRaises(ValueError):biomes.sample(self.world,value,0,0)
   with self.assertRaises(ValueError):biomes.sample(self.world,0,0,value)
   with self.assertRaises(ValueError):biomes.classify(48,0,value)
  outside=biomes.sample(self.world,1000,1000,20)
  self.assertEqual(outside['regionWeights'],{'climate':1})
  self.assertEqual(outside['fantasyId'],None)
  self.assertEqual(outside,biomes.sample(self.world,1000,1000,20))

 def test_local_habitat_preferences_cannot_grow_village_grass_on_an_ice_cap(self):
  polar=copy.deepcopy(self.world);polar['biomeClimate']['latitude']=82
  water=polar['water'][0]
  result=biomes.sample(polar,water['maxX']+.5,(water['minZ']+water['maxZ'])/2,0)
  self.assertEqual(result['biomeId'],'ice_cap')
  self.assertEqual(result['treeFamily'],'none')
  self.assertEqual(result['grassDensity'],0)
  self.assertEqual(result['wetlandWeight'],0)
  boreal=copy.deepcopy(self.world);boreal['biomeClimate']['latitude']=61
  conifers=biomes.sample(boreal,-80,-80,0)
  self.assertEqual(conifers['baseBiomeId'],'boreal_forest')
  self.assertIn(conifers['treeFamily'],('A','B'))

 def test_hand_authored_wetland_polygon_edge_feathers_even_when_it_cuts_across_a_shore(self):
  custom=copy.deepcopy(self.world);water=custom['water'][0];edge=water['maxX']+3
  hydro=next(r for r in custom['biomeRegions'] if r.get('waterId')==water['id'])
  hydro['bounds']['maxX']=edge;hydro['blendMetres']=2
  z=(water['minZ']+water['maxZ'])/2
  a=biomes.sample(custom,edge-.001,z,0);b=biomes.sample(custom,edge+.001,z,0)
  self.assertLess(abs(a['wetlandWeight']-b['wetlandWeight']),.002)
  self.assertLess(max(abs(x-y) for x,y in zip(a['terrainTint'],b['terrainTint'])),.002)

 def test_sampler_obeys_only_the_supplied_height_and_supports_uncomposed_climate(self):
  tampered=copy.deepcopy(self.world);tampered['terrain']={'heights':[math.nan,10000]}
  self.assertEqual(biomes.sample(tampered,20,20,12),biomes.sample(self.world,20,20,12))
  raw={**self.original,'latitude':61,'baseElevation':500}
  composed=biomes.compose(copy.deepcopy(raw))
  # Without authored regions both queries still share the exact same climate.
  before=biomes.sample(raw,0,0,10);after=biomes.sample(composed,0,0,10)
  for key in ('latitude','elevation','temperature','baseBiomeId'):self.assertEqual(before[key],after[key],key)


if __name__=='__main__':unittest.main()
