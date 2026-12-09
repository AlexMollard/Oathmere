"""Authored inhabitants and places in the same persistent Willowmere landscape."""
import math
import json
from pathlib import Path

HOUSE_SITES=(
 (310,'Rookwood Lodge',-95,-48,'Wren keeps the logging crew warm while timber waits for the road.'),
 (311,"King's Rest",-16,41,'Oren shelters the hungry cart team stranded by the winter flood.'),
 (312,'Briar Croft',-57,43,'Jory grows the food that still reaches Willowmere by handcart.'),
 (313,'Eastmere Office',82,19,'Hedd records the village ore shortage and the cost of unsafe cutting.'),
 (314,'Greywatch Wardens',-24,-80,'Hale and Edda keep watch over the road and the names of its dead.'),
 (315,"Nessa's Netmaker House",-73,16,'Nessa repairs nets and watches the winter water marks.'),
 (316,'Blackmere Ferry House',102,106,'Fenn keeps the landing ready while the trade road remains broken.'),
)
HOUSE_IDS={entry[0] for entry in HOUSE_SITES}
RESIDENT_IDS=set(range(103,117))


def _segment_clearance(x,z,a,b):
 dx,dz=b['x']-a['x'],b['z']-a['z'];length=dx*dx+dz*dz
 t=max(0,min(1,((x-a['x'])*dx+(z-a['z'])*dz)/length)) if length else 0
 return math.hypot(x-a['x']-t*dx,z-a['z']-t*dz)


def compose_vignettes(world):
 """Append hand-placed work and destination groups without moving old content."""
 art=_art()
 catalog=json.loads((Path(__file__).resolve().parents[1]/'game/assets/vendor/kaykit/import-manifest.json').read_text())
 bounds={p['model']:p for p in catalog['environmentBounds']}
 base={**world,'scenery':[p for p in world.get('scenery',[]) if not p.get('composition')]}
 clear=_blocks(base)
 reed_clear=_blocks({**base,'water':[]})
 props=[]
 # Coordinates are deliberate arrangement points, never a scatter or relocation
 # search. A blocked point is omitted rather than pushing a road or old tree.
 sites=[
  ('Ration delivery','sack',8,10,.40,13,'Dry grain is stacked above the winter flood line. Tamsin is saving these sacks for the village ovens.'),
  ('Ration delivery','sack',9.4,10.3,.32,71,'A smaller flour sack waits beside the ration stores. Every loaf begins with a counted handful.'),
  ('Ration water barrel','barrel',8.4,11.6,.72,4,'Rainwater for the ration kitchen. The barrel is kept apart from the spoiled floodwater.'),
  ('Smiths shoring bundle','resource_lumber',12,-9,.32,82,'Short shoring timbers wait for copper fittings. The quarry cannot cut safely without them.'),
  ('Smiths charcoal barrel','barrel',13.5,-10.3,.68,6,'Dry charcoal is kept under a lid, ready for the next copper firing.'),
  ('Carters repair load','wheelbarrow',-23,43,.65,32,'Oren has laid out a smaller load for the repaired road. The village still depends on these wheels.'),
  ('Carters spare timber','resource_lumber',-24.5,44.5,.30,15,'Axle lengths and wheel braces are sorted beside the stranded cart team.'),
  ('Carters empty grain sack','sack',-22.5,42,.34,67,'The last of the flour was carried by hand. Mud still marks the bottom of the empty sack.'),
  ('Netmaker drying weights','rock_single_A',-79,23,.30,23,'Smooth stones weigh down Nessa\'s drying nets while the winter wind crosses the mere.'),
  ('Netmaker twine stores','sack',-79.4,24.2,.36,34,'Dry twine and mending scraps are kept above the water marks, ready for the next safe crossing.'),
  ('Netmaker rain barrel','barrel',-76.6,23.6,.68,11,'Nessa washes mud from the nets here. The water gauge records why she no longer uses the old landing.'),
  ('Greywatch memorial stone','rock_single_B',-17,-94,1.0,9,'A weathered stone watches the old crossing. Oil, timber and remembered names keep this place from being forgotten.'),
  ('Greywatch companion stone','rock_single_B',-13,-96,.9,67,'A lower stone turns toward the village. Rain has worn a shallow channel down its face.'),
  ('Greywatch lantern reserve','barrel',-11,-87,.68,18,'Edda keeps a little lamp oil beside the memorial. No name should be lost to the dark.'),
  ('Greywatch road shoulder','rock_single_A',-7,-79,.46,17,'Cart wheels have polished the edge of this stone on the road to the watch.'),
  ('Warden approach stone','rock_single_B',19,-37,1.1,38,'Old ward stones face inward. The ground beyond them has been trampled bare by the restless Warden.'),
  ('Warden broken ward','rock_single_B',38,-36,1.35,111,'A broken ward marks the eastern edge of the clearing. Its paired stone once guarded the road.'),
  ('Warden western threshold','rock_single_A',18,-25,.52,76,'A low stone marks the last safe turn before the Warden\'s clearing.'),
  ('Warden eastern threshold','rock_single_A',41,-26,.56,12,'Scrapes on the exposed stone point back toward the Warden\'s worn ground.'),
 ]
 for water in world['water']:
  x0,x1,z0,z1=(water[k] for k in ('minX','maxX','minZ','maxZ'))
  # Unequal corner groups break the rectangular water silhouette; the middle
  # of each bank stays open for jetties, gathering and existing resident routes.
  sites.extend([
   (water['name']+' bank stone','rock_single_B',x0-1.3,z0-1.1,.38,31,'Floodwater left this lichen-covered stone above the bank. The open landing is kept clear for working feet.'),
   (water['name']+' bank reeds','waterplant_A',x0-2.1,z0-.3,.58,79,'Reeds collect silt at the corner of the bank. The village leaves the working landing open.'),
   (water['name']+' bank stone','rock_single_A',x1+1.5,z1+1.3,.32,122,'A low bank stone catches the flood debris before it reaches the path.'),
   (water['name']+' bank reeds','waterplant_A',x1+.9,z1+2.2,.46,17,'Low reeds grow where water drains back from the winter flood line.'),
   (water['name']+' sheltered bank reeds','waterplant_A',x0+.8,z0+3.8,.60,93,'A sheltered reed clump breaks the waterline. The centre of the bank remains open for nets and working boats.'),
   (water['name']+' sheltered bank reeds','waterplant_A',x0+1.5,z0+5.7,.40,12,'Short new reeds grow behind the older clump, away from the landing.'),
  ])
 for index,(name,model,x,z,height,yaw,description) in enumerate(sites):
  b=bounds[model+'.gltf'];scale=height/(b['max'][1]-b['min'][1])
  radius=math.hypot(b['max'][0]-b['min'][0],b['max'][2]-b['min'][2])*scale/2
  clearance=reed_clear if model=='waterplant_A' else clear
  if any(not clearance(x+math.cos(i*math.tau/12)*(radius+.08),z+math.sin(i*math.tau/12)*(radius+.08)) for i in range(12)):continue
  if any(art.path_distance(x,z,p)<=radius+.4 for p in world['paths']):continue
  if any(math.hypot(x-p['x'],z-p['z'])<=radius+2 for p in world.get('stations',[])):continue
  if any(math.hypot(x-p['x'],z-p['z'])<=radius+p['radius']+.35 for p in props):continue
  if math.hypot(x-29,z+29)<=9.5+radius:continue
  if any(_segment_clearance(x,z,a,b)<=radius+.9 for r in world.get('residents',[]) for stops in [r.get('routine',[r])] for a,b in zip(stops,stops[1:]+stops[:1])):continue
  props.append(dict(id=98000+index,name=name,model=model,x=x,z=z,scale=round(scale,6),yaw=yaw,radius=round(radius,6),
   kind='prop',description=description,composition=True,blocksMovement=model!='waterplant_A'))
 world['compositionProps']=props
 return world


def _art():
 if __package__:from . import generate_art
 else:import generate_art
 return generate_art


def _door(building,distance=3.8):
 x=(building['minX']+building['maxX'])/2;z=(building['minZ']+building['maxZ'])/2
 return x,z+distance


def _blocks(world):
 """Match the server's static XZ clearance, including room walls and furniture."""
 rectangles=list(world.get('water',[]));circles=[];pad=.22
 def wall(x0,x1,z0,z1):rectangles.append(dict(minX=x0,maxX=x1,minZ=z0,maxZ=z1))
 for b in world['buildings']:
  if not b.get('enterable'):rectangles.append(b);continue
  x0,x1,z0,z1=(b[k] for k in ('minX','maxX','minZ','maxZ'));t=b['wallThickness'];door=b['doorWidth'];cx=(x0+x1)/2;cz=(z0+z1)/2;f=b['facing']
  for side in ('north','south'):
   z=z1-t if side=='north' else z0
   if f==side:wall(x0,cx-door/2,z,z+t);wall(cx+door/2,x1,z,z+t)
   else:wall(x0,x1,z,z+t)
  for side in ('east','west'):
   x=x1-t if side=='east' else x0
   if f==side:wall(x,x+t,z0,cz-door/2);wall(x,x+t,cz+door/2,z1)
   else:wall(x,x+t,z0,z1)
 dressing_ids={p['id'] for p in world.get('dressing',[])}
 for p in world.get('scenery',[]):
  if p.get('blocksMovement') and p['id'] not in dressing_ids and p['id'] not in range(7400,7428) and not p.get('livedWorld'):
   (rectangles if 'minX' in p else circles).append(p)
 for p in world.get('dressing',[]):circles.append(p)
 for p in world.get('resources',[]):circles.append({**p,'radius':p.get('collisionRadius',.45)})
 for p in world.get('storyClues',[]):
  if p.get('blocksMovement'):circles.append(p)
 for p in world.get('gardens',[]):
  if p.get('blocksMovement'):rectangles.append(p)
 def clear(x,z):
  b=world['bounds']
  return (math.isfinite(x) and math.isfinite(z) and b['minX']<=x<b['maxX'] and b['minZ']<=z<b['maxZ']
          and not any(r['minX']-pad<=x<=r['maxX']+pad and r['minZ']-pad<=z<=r['maxZ']+pad for r in rectangles)
          and not any(math.hypot(x-p['x'],z-p['z'])<=p['radius']+pad for p in circles))
 return clear


def _adjust_stop(stop,clear):
 if clear(stop['x'],stop['z']):return stop
 # Resolve only a short authored routine stop, never a house, resource, road or ID.
 for radius in (.5,1,1.5,2):
  for dx,dz in ((1,0),(-1,0),(0,1),(0,-1),(1,1),(-1,1),(1,-1),(-1,-1)):
   x=stop['x']+dx*radius;z=stop['z']+dz*radius
   if clear(x,z):return {**stop,'x':x,'z':z}
 raise ValueError('No clear routine stop near '+repr(stop))


def compose(world):
 """Idempotent content composition; originals and existing resource identities survive."""
 art=_art();terrain=world.setdefault('terrain',{})
 ungraded={**world,'terrain':{k:v for k,v in terrain.items() if k not in ('pads','xs','zs','heights')}}
 heights={identifier:round(art.terrain_height(x,z,ungraded),6) for identifier,_,x,z,_ in HOUSE_SITES}
 world['buildings']=[b for b in world['buildings'] if b['id'] not in HOUSE_IDS]
 terrain['pads']=[p for p in terrain.get('pads',[]) if p.get('building') not in HOUSE_IDS]
 for identifier,name,x,z,description in HOUSE_SITES:
  world['buildings'].append(dict(id=identifier,name=name,minX=x-3,maxX=x+3,minZ=z-3,maxZ=z+3,
   facing='north',enterable=True,doorWidth=1.4,wallThickness=.24,wallHeight=2.5,floorHeight=.04,
   baseHeight=heights[identifier],description=description,livedWorld=True))
  terrain['pads'].append(dict(building=identifier,x=x,z=z,width=8,depth=8,feather=24,height=heights[identifier]))
 world['paths']=[p for p in world['paths'] if not p.get('livedWorld')]
 paths=(
  ('Rookwood lodge',[( -95,-44.2),(-97,-43),(-102,-43),(-105.75,-43)]),
  ("King's Rest",[(-16,44.2),(-17,46.5),(-16,49.33)]),
  ('Briar croft',[(-57,46.2),(-59,49),(-60,55.5)]),
  ('Eastmere office',[(82,22.2),(88,23),(98,18),(104,7)]),
  ('Greywatch wardens',[(-24,-76.8),(-21,-74),(-12.5,-74)]),
  ('Willowfen netmaker',[(-73,19.2),(-68,20),(-67,8),(-67,-11),(-70,-14)]),
  ('Blackmere ferry',[(102,109.2),(96,110),(93,106),(96,101)]),
 )
 for name,points in paths:world['paths'].append(dict(name='Lived '+name,points=[list(p) for p in points],width=1.8,surface='earth',livedWorld=True))
 # Keep IDs stable when moving this otherwise decorative tree out of the new room.
 for prop in world.get('dressing',[]):
  if prop['id']==8137:prop.update(x=104,z=111)
 world['dressing']=[p for p in world.get('dressing',[]) if not p.get('livedWorld')]
 props=(
  ('Ration sacks','sack',7,3,4.2,15,'Tamsin counts the last dry grain. Floodwater spoiled the winter reserve.'),
  ('Carters empty water barrel','barrel',-21,45,3.4,0,'Oren has water for the stranded crew, but no bread for the road.'),
  ('Broken trade handcart','wheelbarrow',23,66,3.2,79,'A failed axle ended this load. The winter sluice flood washed out the cart road.'),
  ('Stranded trade timber','resource_lumber',25,66.5,2.3,12,'Willowmere paid for these timbers before the road failed.'),
  ('Unclaimed road supplies','sack',22.5,64,4.2,4,'The flour never reached Mara. The sacks are empty now.'),
  ('Croft water barrel','barrel',-61.5,48.5,3.4,0,'Jory carries water by hand to keep the village garden alive.'),
  ('Charcoal workers timber','resource_lumber',-69,86,2.2,18,'Bran burns only what the village can spare; the winter stores are gone.'),
  ('Quarry safety timber','resource_lumber',85,25,2.3,75,'Hedd has marked these beams for the unstable Copper Scar supports.'),
  ('Netmakers supplies','sack',-78,21,4.0,9,'Nessa dries twine here and keeps a record of the rising water.'),
  ('Memorial lantern stores','barrel',-29,-75,3.2,0,'Edda saves oil for the memorial. The names must not disappear in the dark.'),
  ('Ferry emergency timber','resource_lumber',99,112,2.1,4,'Fenn keeps timber ready for the ferry landing, not for another unsafe crossing.'),
 )
 for i,(name,model,x,z,scale,yaw,description) in enumerate(props):
  radius={'sack':.095,'barrel':.145,'wheelbarrow':.27,'resource_lumber':.38}[model]*scale
  world['dressing'].append(dict(id=8500+i,name=name,model=model,x=x,z=z,scale=scale,yaw=yaw,radius=radius,kind='prop',description=description,livedWorld=True))
 world['storyClues']=[p for p in world.get('storyClues',[]) if not p.get('livedWorld')]
 clues=(
  ('Winter flood mark',6,19,'The winter sluice failed here. Grain spoiled, carts stopped, and Willowmere has not recovered.'),
  ('Carters ledger',-20,46.2,'Oren owes Mara bread, Wren a clear road, and Tamsin an honest count of the missing stores.'),
  ('Unsafe cutting notice',77,-72,'Hedd: No deeper cutting until the timber is replaced. Tovin has already paid for one bad support.'),
  ('Reed water gauge',-77,12,'Nessa cut these marks before the flood. The highest notch records the night the sluice failed.'),
  ('Names in stone',-11,-84,'These names remember the last hurried crossing. Edda asks the living to repair what they use.'),
  ('Ferry landing ledger',96.5,104,'Fenn carries people, not loaded carts. The ferry cannot replace the lost trade road.'),
 )
 for i,(name,x,z,text) in enumerate(clues):world['storyClues'].append(dict(id=9300+i,name=name,x=x,z=z,text=text,radius=.43,blocksMovement=i!=0,livedWorld=True))
 world['gardens']=[p for p in world.get('gardens',[]) if not p.get('livedWorld')]
 world['gardens'].append(dict(id=9400,name='Briar kitchen garden',x=-64,z=46,minX=-65.6,maxX=-62.4,minZ=45,maxZ=47,
  description='Jory tends beans and roots for Mara. Every basket matters while the trade road is broken.',blocksMovement=True,livedWorld=True))
 def stop(x,z,activity='idle',seconds=12,kind=''):
  value=dict(x=x,z=z,seconds=seconds,activity=activity)
  if kind:value['kind']=kind
  return value
 people=(
  (103,'Iven','smith',"The furnace still burns. Hedd needs shoring, Mara needs bread, and every new blade costs the same scarce copper.",[stop(11.2,-2.1,'work',12,'smith'),stop(13,-2.5,'work',10,'smith'),stop(9.9,-2.2)]),
  (104,'Wren','logger',"I cut timber at Rookwood. Oren cannot move a cart without a safe road, and Hedd cannot cut safely without our beams.",[stop(-99,-60,'gather',14,'tree'),stop(-95,-43.5),stop(-97.6,-80,'gather',12,'tree')]),
  (105,'Oren','carter',"Mara kept my crew fed until the winter flood broke the road. Find us at King's Rest. Empty sacks do not pull a cart.",[stop(-16,45.5),stop(-12,47,'work'),stop(-22,47)]),
  (106,'Jory','crofter',"The seed was nearly lost in the flood. I grow what I can for Mara; Bran keeps the frost off the young beds.",[stop(-57,47.5),stop(-61,46,'work'),stop(-64,48.5,'work')]),
  (107,'Bran','charcoal worker',"I knew people named at Greywatch. When haste takes the timber and the river takes the road, someone always pays.",[stop(-68,81,'work'),stop(-64,85),stop(-78.4,84,'gather',12,'tree')]),
  (108,'Hedd','quarry foreman',"Willowmere needs copper, but I will not lose another miner to the Scar. Ask Tovin why the old support failed.",[stop(84,15,'work'),stop(82,23.5),stop(88,8,'gather',10,'ore')]),
  (109,'Tovin','wounded miner',"Hedd heard the roof shift a moment too late. My arm will heal. Timber first; then copper. Tell Wren we remember.",[stop(75,-72),stop(77,-75,'idle',18),stop(79,-70)]),
  (110,'Nessa','reed keeper',"I mend nets and read the water marks. The flood carried more than flour away. Edda keeps the names; I keep the river's warning.",[stop(-73,20.5,'work'),stop(-77,13),stop(-78.4,4,'gather',10,'tree')]),
  (111,'Sella','herb keeper',"Jory sends roots; I dry what the wet banks will grow. Fenn brings people over gently. The quarry crews need care, not another rushed crossing.",[stop(94,93.7),stop(100,88,'work'),stop(95,95)]),
  (112,'Edda','memorial keeper',"The stones at Greywatch hold the names of the last hurried crossing. Hear Nessa and Bran before you promise that haste will save us.",[stop(-24,-75.5),stop(-4,-85.5,'work'),stop(-8,-85)]),
  (113,'Tamsin','quartermaster',"Elowen keeps the village together. I count what is left: wet grain, delayed timber, and ore that should never cost a miner's life.",[stop(5.5,4,'work'),stop(4.8,3.6),stop(7,2,'work')]),
  (114,'Hale','road warden',"Oren's carts wait at King's Rest. Edda's stones remind me what a road is for: bringing people home, not spending them.",[stop(-20,-79),stop(-19,-82,'work'),stop(-17,-88)]),
  (115,'Ada','inn helper',"Mara will feed a stranger before herself. I carry the bowls; Tamsin counts the flour. Ask Oren how his crew is managing.",[stop(-10.2,-3,'work'),stop(-11.6,-1.6),stop(-8,-2.5)]),
  (116,'Fenn','ferry keeper',"People can cross at Blackmere. Loaded carts cannot. Sella keeps the tired travellers warm while I watch the sluice water.",[stop(102,110.5),stop(103,96,'work'),stop(96,102)]),
 )
 world['residents']=[p for p in world.get('residents',[]) if p['id'] not in RESIDENT_IDS]
 clear=_blocks(world)
 for index,(identifier,name,role,dialogue,routine) in enumerate(people):
  routine=[_adjust_stop(s,clear) for s in routine];first=routine[0]
  world['residents'].append(dict(id=identifier,name=name,role=role,x=first['x'],z=first['z'],dialogue=dialogue,routine=routine,
   appearance=dict(bodyType=index%2,hair=(index+1)%6,skin=index%4,hairColor=(index//2)%4,clothing=index%2,beard=index%3==0),livedWorld=True))
 def step(identifier,resident,text,items=None):return dict(id=identifier,resident=resident,text=text,items=items or {})
 stories=[
  dict(id='empty_hearth',title='An Empty Hearth',giver=102,intro='The winter sluice flood spoiled our stores and stranded Oren on the trade road. Find his crew at King\'s Rest. No one should haul supplies on an empty stomach.',rewardCoins=10,rewardXp=25,rewardSkill='woodcutting',steps=[
   step('find_carter',105,'Find Oren at King\'s Rest and ask what happened to Mara\'s winter delivery.'),
   step('feed_team',105,'Bring two loaves of bread to Oren so the stranded cart team can eat.',{'bread':2}),
   step('return_hearth',102,'Return to Mara at the Copper Kettle and tell her the cart team has eaten.')]),
  dict(id='safe_cutting',title='A Safer Cutting',giver=104,intro='We cannot feed the village by burying its workers. Hear Hedd and Tovin, then help replace the supports before another cart of copper leaves the Scar.',rewardCoins=18,rewardXp=60,rewardSkill='mining',steps=[
   step('hear_foreman',108,'Ask Hedd at Eastmere why the Copper Scar work has become unsafe.'),
   step('hear_miner',109,'Speak with Tovin at the Copper Scar about the failed support.'),
   step('bring_supplies',108,'Bring Hedd four willow logs for fuel and binding splints, and one copper bar for the oak shoring fittings.',{'log':4,'copper_bar':1}),
   step('report_safe',104,'Return to Wren at Rookwood and report that the quarry has its replacement supports.')]),
  dict(id='names_in_stone',title='Names in Stone',giver=112,intro='Greywatch remembers the last hurried crossing. Hear the people who kept watch on water and fire, then help me light the names before winter returns.',rewardCoins=12,rewardXp=40,rewardSkill='smithing',steps=[
   step('hear_reeds',110,'Hear Nessa at Willowfen describe the winter water marks.'),
   step('hear_charcoal',107,'Ask Bran in Briar Downs what Greywatch\'s memorial means to the workers.'),
   step('light_memorial',112,'Bring Edda two willow logs and one copper bar to restore the memorial light.',{'log':2,'copper_bar':1})]),
 ]
 story_ids={s['id'] for s in stories};world['localStories']=[s for s in world.get('localStories',[]) if s['id'] not in story_ids]+stories
 world['landmarks']=[p for p in world.get('landmarks',[]) if not p.get('livedWorld')]
 for b in world['buildings']:
  if b['id'] in HOUSE_IDS:
   x,z=_door(b);world['landmarks'].append(dict(name=b['name'],x=x,z=z,description=b['description'],target=b['id'],livedWorld=True))
 for p in world['residents']:
  if p['id'] in RESIDENT_IDS:world['landmarks'].append(dict(name=p['name']+' / '+p['role'],x=p['x'],z=p['z'],description=p['dialogue'],target=p['id'],livedWorld=True))
 for p in world['storyClues']:world['landmarks'].append(dict(name=p['name'],x=p['x'],z=p['z'],description=p['text'],livedWorld=True))
 # Refreshing the lattice is owned by generate_world, never by content composition.
 for key in ('xs','zs','heights'):terrain.pop(key,None)
 if __package__:from .world_density import compose as densify
 else:from world_density import compose as densify
 if __package__:from .world_landmarks import compose as landmarks
 else:from world_landmarks import compose as landmarks
 if __package__:from .village_props import compose as village_life
 else:from village_props import compose as village_life
 return landmarks(village_life(compose_vignettes(densify(world))))
