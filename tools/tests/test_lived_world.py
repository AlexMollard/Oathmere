import copy
import json
import math
from pathlib import Path
import unittest
from unittest.mock import patch
from tools import generate_art as art, house_interiors, lived_world

ROOT=Path(__file__).resolve().parents[2]


class LivedWorldChecks(unittest.TestCase):
 @classmethod
 def setUpClass(cls):
  cls.original=json.loads((ROOT/'game/assets/world/world.json').read_text(encoding='utf-8'))
  cls.world=lived_world.compose(copy.deepcopy(cls.original))

 def test_idempotence_preserves_core_identities(self):
  self.assertEqual(self.world,lived_world.compose(copy.deepcopy(self.world)))
  self.assertEqual(self.original['resources'],self.world['resources'])
  self.assertEqual([b for b in self.original['buildings'] if b['id']<310],[b for b in self.world['buildings'] if b['id']<310])
  self.assertEqual([p for p in self.original['paths'] if not p.get('livedWorld')],[p for p in self.world['paths'] if not p.get('livedWorld')])
  self.assertEqual([r for r in self.original['residents'] if r['id']==102],[r for r in self.world['residents'] if r['id']==102])

 def test_homes_have_flat_furnished_reachable_rooms(self):
  homes=[b for b in self.world['buildings'] if b['id'] in lived_world.HOUSE_IDS]
  furniture=house_interiors.furniture_records(self.world)
  self.assertEqual(len(homes),7)
  self.assertEqual(len(furniture),41)
  for b in homes:
   x=(b['minX']+b['maxX'])/2;z=(b['minZ']+b['maxZ'])/2
   self.assertTrue(b['enterable']);self.assertEqual((b['maxX']-b['minX'],b['maxZ']-b['minZ']),(6,6))
   items=[p for p in furniture if p.get('houseId')==b['id']]
   self.assertEqual(len(items),4)
   structure,_=house_interiors.meshes(b)
   for index,item in enumerate(items):
    self.assertTrue(any(v[4]>.99 and .3<v[1]<2 and item['minX']-x-1e-6<=v[0]<=item['maxX']-x+1e-6 and
                        item['minZ']-z-1e-6<=v[2]<=item['maxZ']-z+1e-6 for part in structure.parts.values() for v in part),item['name'])
    for other in items[index+1:]:
     self.assertFalse(item['minX']<other['maxX'] and item['maxX']>other['minX'] and item['minZ']<other['maxZ'] and item['maxZ']>other['minZ'])
   for dx in (-3,-1,0,1,3):
    for dz in (-3,-1,0,1,3):self.assertAlmostEqual(art.terrain_height(x+dx,z+dz,self.world),b['baseHeight'],places=5)
   for dz in (0,.5,1,1.5,2,2.5,3,3.5,4):
    self.assertTrue(lived_world._blocks(self.world)(x,z+dz),(b['id'],dz))
    self.assertFalse(any(p['minX']-.22<=x<=p['maxX']+.22 and p['minZ']-.22<=z+dz<=p['maxZ']+.22 for p in items))

 def test_pad_boundaries_water_and_sample_budget(self):
  xs,zs=art.terrain_axes(self.world)
  self.assertLessEqual(len(xs)*len(zs),262144)
  for pad in self.world['terrain']['pads']:
   for axis,center in ((xs,pad['x']),(zs,pad['z'])):
    edge=pad['width']/2+pad['feather']
    for d in (-edge,-4,-3,3,4,edge):
     if axis[0]<=center+d<=axis[-1]:self.assertIn(center+d,axis)
  for water in self.world.get('water',[]):
   for x in (water['minX'],(water['minX']+water['maxX'])/2,water['maxX']):
    for z in (water['minZ'],(water['minZ']+water['maxZ'])/2,water['maxZ']):self.assertEqual(art.terrain_height(x,z,self.world),0)
  baseline=copy.deepcopy(self.world);baseline['terrain'].pop('pads',None)
  for x,z in ((0,0),(15,10),(-25,-25)):self.assertEqual(art.terrain_height(x,z,self.world),art.terrain_height(x,z,baseline))

 def test_residents_and_paths_are_clear(self):
  for x in range(-120,121):
   for z in range(-120,121):
    dx=(art.terrain_height(x+.01,z,self.world)-art.terrain_height(x-.01,z,self.world))/.02
    dz=(art.terrain_height(x,z+.01,self.world)-art.terrain_height(x,z-.01,self.world))/.02
    self.assertLess(math.hypot(dx,dz),.6,(x,z))
  clear=lived_world._blocks(self.world)
  names=['Iven','Wren','Oren','Jory','Bran','Hedd','Tovin','Nessa','Sella','Edda','Tamsin','Hale','Ada','Fenn']
  residents=[r for r in self.world['residents'] if r['id'] in lived_world.RESIDENT_IDS]
  self.assertEqual([(r['id'],r['name']) for r in residents],list(zip(range(103,117),names)))
  for r in residents:
   self.assertLessEqual(len(r['dialogue']),256);self.assertTrue(2<=len(r['routine'])<=4)
   for stop in r['routine']:
    self.assertTrue(clear(stop['x'],stop['z']),(r['name'],stop))
    self.assertIn(stop['activity'],('idle','work','gather'));self.assertGreater(stop['seconds'],0)
    self.assertIn(stop.get('kind',''),('','tree','ore','smith'))
  for path in self.world['paths']:
   if not path.get('livedWorld'):continue
   for a,b in zip(path['points'],path['points'][1:]):
    n=max(1,math.ceil(math.dist(a,b)/.1))
    for i in range(n+1):self.assertTrue(clear(a[0]+(b[0]-a[0])*i/n,a[1]+(b[1]-a[1])*i/n),(path['name'],i))

 def test_story_contract_and_authored_purpose(self):
  expected={
   'empty_hearth':(102,10,25,'woodcutting',[('find_carter',105,{}),('feed_team',105,{'bread':2}),('return_hearth',102,{})]),
   'safe_cutting':(104,18,60,'mining',[('hear_foreman',108,{}),('hear_miner',109,{}),('bring_supplies',108,{'log':4,'copper_bar':1}),('report_safe',104,{})]),
   'names_in_stone':(112,12,40,'smithing',[('hear_reeds',110,{}),('hear_charcoal',107,{}),('light_memorial',112,{'log':2,'copper_bar':1})])}
  stories={s['id']:s for s in self.world['localStories']}
  for key,(giver,coins,xp,skill,steps) in expected.items():
   s=stories[key];self.assertEqual((s['giver'],s['rewardCoins'],s['rewardXp'],s['rewardSkill']),(giver,coins,xp,skill))
   self.assertEqual([(t['id'],t['resident'],t['items']) for t in s['steps']],steps)
   self.assertLessEqual(len(s['intro']),512)
   for step in s['steps']:self.assertLessEqual(len(step['text']),350)
  for prop in self.world['dressing']:
   if prop.get('livedWorld'):self.assertGreater(len(prop['description']),35)
  self.assertEqual(len([p for p in self.world['dressing'] if p.get('livedWorld')]),11)
  self.assertEqual(len(self.world['storyClues']),6);self.assertEqual(len(self.world['gardens']),1)

 def test_generated_labels_do_not_duplicate_or_renumber_originals(self):
  # Exercise authoring/labels without producing mesh assets or touching canonical files.
  def triangle(mesh,a,b,c,color,*args,**kwargs):mesh.parts.setdefault(color,[])
  with patch.object(art.Mesh,'triangle',triangle),patch.object(art,'triangulated_ground_height',return_value=0):
   old=art.village(self.original);new=art.village(self.world)
  old_records={p['id']:p for p in old.scenery if p['id'] not in range(310,317) and p['id'] not in range(7400,7428) and p['id'] not in range(8500,8511) and p['id'] not in range(9300,9306) and p['id']!=9400 and p['id']!=8137}
  new_records={p['id']:p for p in new.scenery}
  self.assertEqual(len(new_records),len(new.scenery))
  for identifier,value in old_records.items():self.assertEqual(value,new_records[identifier],identifier)
  for identifier in list(range(310,317))+list(range(7400,7428))+list(range(9300,9306))+[9400]:self.assertIn(identifier,new_records)


if __name__=='__main__':unittest.main()
