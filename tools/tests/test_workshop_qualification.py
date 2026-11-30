"""Ordinary workshop route orchestration, no running renderer or game state injection."""
import copy
import json
from pathlib import Path
from types import SimpleNamespace
import subprocess
import unittest
from unittest.mock import patch
from tools import workshop_native_route as route

ROOT=Path(__file__).resolve().parents[2]

class WorkshopQualification(unittest.TestCase):
 def test_browser_route_controls_and_receipts(self):
  result=subprocess.run(['node','--test',str(ROOT/'tools/tests/workshop_browser_route.test.mjs')],cwd=ROOT,text=True,capture_output=True,timeout=30)
  self.assertEqual(result.returncode,0,result.stdout+result.stderr)

 def test_native_ordinary_smelt_orbit_and_exterior_state(self):
  current=dict(AdventureStage=1,InsideHouseId=0,HiddenRoofCount=0,CurrentAction='idle',ActionTarget=0,ActionPhase='idle',ActionProgressTicks=0,ActionTotalTicks=40,ServerTick=20,PlayerX=12,PlayerZ=-3,AnimationPose='Work',AnimationClip=7,AnimationClipCount=10,AnimationTime=.5,AnimationTransitions=1,Logs=1,Ore=2,CopperBars=0,Experience=100,Coins=5,CameraYaw=225,CommandSequence=0,Ticks=20,HudWidth=1280,HudHeight=720,PartyMemberCount=0,PartyRosterOpen=False,PartySummary='PARTY 0/4 (* leader)\nRight-click player: Invite',PartyToggleX=1,PartyToggleY=2,ContextOpen=False)
  calls=[];report={};world={'buildings':[dict(id=303,name='Village Store',enterable=True,facing='west',minX=9,maxX=15,minZ=-6,maxZ=0)],'stations':[dict(id=601,name='Village furnace',x=13,z=-4.5)]}
  world['recipes']=[dict(id='copper_bar',target=601,command='interact')]
  current.update(RecipeOpen=False,RecipeStation=0,SelectedRecipe='',RecipeVisibleRows=3,RecipeFirstRow=0,RecipeRowX=100,RecipeRowY=120,RecipeRowStep=32,RecipeCraftX=150,RecipeCraftY=190)
  def wait(predicate):
   if not predicate(current) and current['CurrentAction']=='interact':current.update(CopperBars=1,Logs=0,Ore=0,Experience=120,CurrentAction='idle')
   self.assertTrue(predicate(current));return copy.deepcopy(current)
  def walk(point,radius=4):current['InsideHouseId']=303 if point[0]==13 else 0;current['HiddenRoofCount']=4 if point[0]==13 else 0;calls.append('walk')
  def click(point,button='left'):
   if button=='right':current.update(ContextOpen=True,ContextTitle='Village Store',ContextActions='Walk here | Examine | Cancel');return
   current.update(RecipeOpen=True,RecipeStation=601)
  def key(name,duration):
   calls.append(name)
   if name=='right':current['CameraYaw']=(current['CameraYaw']+duration*90)%360
   if name=='escape':current['PartyRosterOpen']=False
  def stop():current['CurrentAction']='idle'
  def call(method,params=None):
   calls.append(method)
   if method=='render.textures':return {'textures':[{'name':'PostProcess.FinalColor','width':2560,'height':1421,'format':37}]}
   if method=='camera.info':return {'position':[20.371103,12.884352,6.477905]}
   self.assertEqual(method,'render.capture_texture');self.assertEqual(params['name'],'PostProcess.FinalColor');self.assertTrue(Path(params['path']).is_absolute())
   if 'settled-smelt' in params['path']:current['ServerTick']+=2;current['ActionProgressTicks']+=2;current['AnimationTime']+=.1
  def pixel(point):
   if point==[100,120]:current.update(SelectedRecipe='copper_bar',RecipeDetail=True)
   elif point==[150,190]:
    current.update(RecipeOpen=False,CurrentAction='interact',ActionTarget=601,ActionPhase='active',ActionProgressTicks=10,CommandSequence=current['CommandSequence']+1);calls.append('interact601')
   else:current['PartyRosterOpen']=not current['PartyRosterOpen']
  api=dict(state=lambda:copy.deepcopy(current),wait=wait,click=click,walk_near=walk,key=key,pixel=pixel,menu_action=lambda label:current.update(ContextOpen=False),record=lambda *args:None,call=call,world=world,report=report,args=SimpleNamespace(report_dir=Path('recorded')))
  with patch.object(route,'adventure_actions',return_value=(stop,None,lambda *args:calls.append('gather'))):
   result=route.qualify(api)
  self.assertEqual(result['status'],'passed');self.assertEqual(result['smelt']['after']['Experience'],120)
  self.assertEqual([value['label'] for value in result['captures']],['empty-party','exterior-before','interior-default','settled-smelt','interior-opposite','lower-wall-examine-menu','exterior-restored'])
  self.assertIn('right',calls);self.assertNotIn('scene.set',calls);self.assertEqual(result['lowerWall']['menu']['ContextTitle'],'Village Store')
  self.assertEqual(result['lowerWall']['point'],(15,.3,-3))
  self.assertEqual(result['captureSource']['textureName'],'PostProcess.FinalColor');self.assertEqual(result['captureSource']['extent'],[2560,1421])
  self.assertTrue(all(value['captureSource']==result['captureSource'] for value in result['captures']))
  self.assertNotIn('viewport.screenshot',calls)
  self.assertLess(calls.index('render.textures'),calls.index('interact601'),'Texture inventory is read before the active work cycle, never during the guarded capture')

 def test_recorded_old_west_wall_ray_hits_anvil_before_house_but_new_east_lower_wall_is_clear(self):
  world=json.loads((ROOT/'game/assets/world/world.json').read_text());house=next(value for value in world['buildings'] if value['id']==303);anvil=next(value for value in world['scenery'] if value['id']==602)
  origin=(20.371103,12.884352,6.477905)
  def hit(target,low,high):
   near,far=0,float('inf')
   for axis in range(3):
    direction=target[axis]-origin[axis]
    if abs(direction)<1e-12:
     if not low[axis]<=origin[axis]<=high[axis]:return None
     continue
    a,b=sorted(((low[axis]-origin[axis])/direction,(high[axis]-origin[axis])/direction));near=max(near,a);far=min(far,b)
    if far<near:return None
   return near
  low=(anvil['x']-anvil['pickHalfX'],anvil['pickBaseY'],anvil['z']-anvil['pickHalfZ']);high=(anvil['x']+anvil['pickHalfX'],anvil['pickBaseY']+anvil['pickHeight'],anvil['z']+anvil['pickHalfZ'])
  old=(house['minX'],.3,house['minZ']+1);anvil_entry=hit(old,low,high);west_entry=hit(old,(9,0,-6),(9.24,2.6,-3.7))
  self.assertIsNotNone(anvil_entry);self.assertLess(anvil_entry,west_entry)
  new=route.lower_wall_point(house,origin);east_entry=hit(new,(14.76,0,-5.76),(15,.75,-.24))
  self.assertIsNone(hit(new,low,high));self.assertAlmostEqual(east_entry,1,places=8)

 def test_native_opposite_orbit_adapts_and_stops_if_camera_does_not_respond(self):
  for rate in (60,90,120):
   current={'CameraYaw':225,'CommandSequence':1};api={'state':lambda:dict(current),'key':lambda name,duration:current.update(CameraYaw=(current['CameraYaw']+(1 if name=='right' else -1)*duration*rate)%360)}
   result=route.opposite_orbit(api);self.assertTrue(170<=(result['after']['CameraYaw']-225)%360<=190);self.assertLessEqual(len(result['gestures']),24)
  with self.assertRaises(AssertionError):route.opposite_orbit({'state':lambda:dict(CameraYaw=225,CommandSequence=1),'key':lambda *args:None})

if __name__=='__main__':unittest.main()
