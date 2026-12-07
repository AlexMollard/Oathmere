"""Curated copses, outcrops and banks, sharing the existing licensed model meshes."""
import math

# Each ellipse is a composed patch, not a global scatter field. Open gaps between
# patches preserve views of settlements, trade routes and quarry work.
COPSES=(
 ('Rookwood western shelter',-110,-103,13,12,24),('Rookwood old stand',-80,-108,18,11,28),
 ('Rookwood ridge',-54,-99,11,16,24),('Rookwood working edge',-66,-52,17,10,26),
 ('Rookwood pool shelter',-107,-80,10,13,20),('Fen western thicket',-111,25,10,12,22),
 ('Fen upland edge',-61,29,17,9,26),('Fen southern shelter',-113,-31,9,13,22),
 ('Fen dry ridge',-53,-24,9,12,20),('Briar west wood',-109,57,10,14,24),
 ('Briar far shelter',-108,105,10,11,22),('Briar north edge',-62,108,18,9,28),
 ('Briar croft shelter',-47,73,8,17,24),('King road eastern copse',27,112,10,7,20),
 ('King road western shelter',-27,95,10,17,24),('King road meadow edge',-13,72,12,11,22),
 ('Greywatch western ridge',-48,-65,9,13,20),('Greywatch far shelter',17,-112,15,7,24),
 ('Eastmere upper wood',58,27,13,10,24),('Eastmere eastern edge',111,34,7,13,20),
 ('Eastmere south edge',51,-29,9,10,20),('Slate western shelter',51,-106,8,12,20),
 ('Slate eastern shelter',113,-76,6,16,18),('Blackmere northern shelter',61,104,12,12,24),
 ('Blackmere eastern shelter',113,64,6,17,20),('Blackmere road shelter',59,63,11,8,22),
)
VILLAGE_POCKETS=(
 ('Willowmere west hedge',-30,-20,6,5,4),('Cottage shelter',28,26,6,5,4),
 ('Willowmere north hedge',-10,27,6,5,4),('Willowmere south yard',28,-18,6,5,4),
)
OUTCROPS=(
 ('Slate broken ridge',104,-105,12,8),('Slate copper scree',89,-84,11,8),
 ('Slate eastern ledge',113,-48,6,10),('Slate old cutting',48,-70,7,14),
 ('Eastmere quarry lip',70,28,9,8),('Eastmere worked stone',108,20,6,9),
 ('Greywatch worn crest',8,-89,10,8),('Greywatch western stones',-35,-106,10,8),
 ('Rookwood lichen stones',-63,-85,9,7),('Briar field stones',-48,101,7,10),
 ('Fen dry-bank stones',-108,13,7,8),('Blackmere shore stones',67,84,7,11),
)

def _stencil(rx,rz,spacing):
 """Staggered, locally bent rows make an irregular copse with a scalloped edge."""
 result=[]
 for row in range(-math.ceil(rz/spacing),math.ceil(rz/spacing)+1):
  for col in range(-math.ceil(rx/spacing),math.ceil(rx/spacing)+1):
   x=(col+(row%2)*.5)*spacing+.38*math.sin(row*1.7+col*.9)
   z=row*spacing*.88+.33*math.sin(col*1.3-row*.7)
   r=(x/rx)**2+(z/rz)**2
   if r<.96+.09*math.sin(row+col*1.9):result.append((x,z))
 return sorted(result,key=lambda p:(round((p[0]/rx)**2+(p[1]/rz)**2,5),p[1],p[0]))

def _hash(*values):
 """Deterministic 0..1 noise, so regeneration stays byte-identical."""
 return math.sin(sum(v*k for v,k in zip(values,(12.9898,78.233,37.719,4.581))))*43758.5453%1

def _scatter(props,fits,spacing,seed):
 """Every patch shares one stencil, so nudge each placed prop off it. A move that
 doesn't fit keeps the stencil spot, and identities never change."""
 for p in props:
  angle=_hash(seed,p['id'],1)*math.tau;distance=spacing*(.12+.3*_hash(seed,p['id'],2))
  x,z=round(p['x']+math.cos(angle)*distance,3),round(p['z']+math.sin(angle)*distance,3)
  if fits(p,x,z):p['x'],p['z']=x,z

def _segment_distance(x,z,a,b):
 dx,dz=b[0]-a[0],b[1]-a[1];length=dx*dx+dz*dz
 t=max(0,min(1,((x-a[0])*dx+(z-a[1])*dz)/length)) if length else 0
 return math.hypot(x-a[0]-t*dx,z-a[1]-t*dz)

def compose(world):
 if __package__:from .generate_art import path_distance,rectangle_distance,village
 else:from generate_art import path_distance,rectangle_distance,village
 # Clear only owned identities. Old canonical scene labels may survive until
 # generate_world refreshes them, so do not let yesterday's density block itself.
 world['resources']=[r for r in world['resources'] if not r.get('harvestTree')]
 world['dressing']=[p for p in world.get('dressing',[]) if not p.get('density')]
 world['scenery']=[p for p in world.get('scenery',[]) if not 10000<=p['id']<50000]
 world['densityFoliage']=[];world['densityAreas']=[]
 # scenery is generated output, so rebuild its historical prop blockers from
 # the same authored label pass even on a fresh world whose scenery is empty.
 canonical_scenery=[p for p in village(world,scenery_only=True).scenery if not p.get('composition')]
 fixed=list(world['dressing'])+[{**r,'radius':r.get('collisionRadius',.45)} for r in world['resources']]
 rectangles=world['water']+world['buildings']+[p for p in canonical_scenery if p.get('blocksMovement') and 'minX' in p]
 circles=[p for p in canonical_scenery if p.get('blocksMovement') and 'minX' not in p]+fixed
 routes=[]
 for resident in world.get('residents',[]):
  stops=[(p['x'],p['z']) for p in resident.get('routine',[resident])]
  routes.extend(zip(stops,stops[1:]+stops[:1]))
 bounds=world['bounds']
 def clear(x,z,radius,road_margin,village=False,ignore=None):
  if not village and max(abs(x),abs(z))<=44:return False
  if not bounds['minX']+radius+2<x<bounds['maxX']-radius-2 or not bounds['minZ']+radius+2<z<bounds['maxZ']-radius-2:return False
  if any(path_distance(x,z,p)<=road_margin for p in world['paths']):return False
  if any(rectangle_distance(x,z,p)<=radius+(4 if p in world['buildings'] else .5) for p in rectangles):return False
  if any(math.hypot(x-p['x'],z-p['z'])<=radius+p.get('radius',.5)+.8 for p in circles if p is not ignore):return False
  if any(math.hypot(x-p['x'],z-p['z'])<=radius+2 for p in world['resources']):return False
  if any(_segment_distance(x,z,a,b)<=radius+1.6 for a,b in routes):return False
  return True
 for index,(name,cx,cz,rx,rz,quota) in enumerate(COPSES+VILLAGE_POCKETS):
  count=0
  for candidate,(dx,dz) in enumerate(_stencil(rx,rz,3.7)):
   x,z=round(cx+dx,3),round(cz+dz,3)
   if not clear(x,z,.55,1.8,village=index>=len(COPSES)):continue
   prop=dict(id=10000+index*256+candidate,name=name+' tree',model='tree_single_A' if (candidate+index)%3 else 'tree_single_B',x=x,z=z,
    scale=4.2+((candidate*7+index*3)%10)*.18,yaw=(candidate*71+index*39)%360,radius=.55,kind='tree',density=True,
    description='Old dry-ground woodland shelters the road and the people who work here. Worn gaps mark the routes of carts and loggers.')
   world['dressing'].append(prop);circles.append(prop);count+=1
   if count==quota:break
  if count:world['densityAreas'].append(dict(id=40000+index,name=name,x=cx,z=cz,radius=3,description='An old woodland stand, with a clear path left for carts and woodland workers.'))
 # Village pockets keep their stencil spots, since village props are laid out around them
 _scatter([p for p in world['dressing'] if p.get('density') and p['id']<10000+len(COPSES)*256],lambda p,x,z:clear(x,z,p['radius'],1.8,ignore=p),3.7,1)
 for index,(name,cx,cz,rx,rz) in enumerate(OUTCROPS):
  count=0
  for candidate,(dx,dz) in enumerate(_stencil(rx,rz,2.8)):
   x,z=round(cx+dx,3),round(cz+dz,3);scale=round(4.4+_hash(index,candidate,3)*2.6,3);radius=.19*scale
   if not clear(x,z,radius,radius+.5):continue
   prop=dict(id=20000+index*256+candidate,name=name,model='rock_single_A' if _hash(index,candidate,4)<.33 else 'rock_single_B',x=x,z=z,scale=scale,
    yaw=(candidate*53+index*31)%360,radius=radius,kind='prop',density=True,sink=.12,
    description='Weathered stone left above the worked ground. Carts keep to the clear road around the outcrop.')
   world['dressing'].append(prop);circles.append(prop);count+=1
   if count==12:break
  _scatter(world['dressing'][-count:] if count else [],lambda p,x,z:clear(x,z,p['radius'],p['radius']+.5,ignore=p),2.8,2)
  if count:world['densityAreas'].append(dict(id=40100+index,name=name,x=cx,z=cz,radius=3,description='Broken stone and lichen mark the edge of the worked hillside.'))
 # Reed/low-leaf banks remain beside water, never painted onto dry hilltops.
 # They are nonblocking shared instances, not hundreds of tiny interaction targets.
 patches=[]
 for water in world['water']:
  cx=(water['minX']+water['maxX'])/2;cz=(water['minZ']+water['maxZ'])/2
  rx=(water['maxX']-water['minX'])/2;rz=(water['maxZ']-water['minZ'])/2
  patches.extend([(water['name']+' west reeds',water['minX']-2,cz,1.4,rz),
   (water['name']+' east reeds',water['maxX']+2,cz,1.4,rz),
   (water['name']+' south reeds',cx,water['minZ']-2,rx,1.4),
   (water['name']+' north reeds',cx,water['maxZ']+2,rx,1.4)])
 for index,(name,cx,cz,rx,rz) in enumerate(patches):
  count=0
  for candidate,(dx,dz) in enumerate(_stencil(rx,rz,1.05)):
   x,z=round(cx+dx,3),round(cz+dz,3)
   if not clear(x,z,.08,.6,village=max(abs(cx),abs(cz))<40):continue
   world['densityFoliage'].append(dict(id=30000+index*256+candidate,name=name+' undergrowth',model='waterplant_A',x=x,z=z,scale=2.0+(candidate%4)*.24,yaw=(candidate*101+index*47)%360))
   count+=1
   if count==24:break
 # Dry understory grows in existing copses and sheltered village pockets.
 # Shared opaque models stay nonblocking and use the existing group examine areas.
 # No added per-plant scenery labels or resource/save identities are required.
 for index,(name,cx,cz,rx,rz,_) in enumerate(COPSES+VILLAGE_POCKETS):
  count=0;village=index>=len(COPSES)
  for candidate,(dx,dz) in enumerate(_stencil(rx*.92,rz*.92,1.7)):
   x,z=round(cx+dx,3),round(cz+dz,3)
   if not clear(x,z,.22,1.1,village=village):continue
   choice=int(_hash(index,candidate,5)*10);variation=int(_hash(index,candidate,6)*5)
   if choice<6:model='grass_leafs';scale=2.0+variation*.45
   elif choice<8:model='plant_bushSmall';scale=1.6+variation*.25
   else:model='grass';scale=1.2+variation*.2
   tint=((.19,.27,.12),(.17,.24,.105),(.21,.28,.13),(.18,.25,.11))[variation%4]
   world['densityFoliage'].append(dict(id=50000+index*1024+candidate,name=name+' woodland floor',assetVendor='kenney',
    model=model,x=x,z=z,scale=round(scale,3),yaw=(candidate*83+index*61)%360,tint=list(tint),habitat='dry'))
   count+=1
   if count==(6 if village else 16):break
  if not village and count:_scatter(world['densityFoliage'][-count:],lambda p,x,z:clear(x,z,.22,1.1) and ((x-cx)/rx)**2+((z-cz)/rz)**2<1.05,1.7,3)
 # One tall, broad anchor gives each fieldstone group a readable silhouette.
 # Append after all existing composition so no old trunk/stone/plant identity
 # moves to make room. The reviewed B mesh is .134585471m high and its
 # centred horizontal bounding circle is .190081194m before scaling.
 for index,(name,cx,cz,rx,rz) in enumerate(OUTCROPS):
  scale=round((1.5+(index%3)*.3)/.13458547092929019,4)
  radius=round(scale*.19008119397759776,6)
  for dx,dz in _stencil(rx+5,rz+5,3.6):
   x,z=round(cx+dx,3),round(cz+dz,3)
   if not clear(x,z,radius,radius+.6):continue
   if any(math.hypot(x-p['x'],z-p['z'])<=radius+1.1 for p in world['densityFoliage']):continue
   prop=dict(id=24000+index,name=name+' anchor boulder',model='rock_single_B',x=x,z=z,scale=scale,
    yaw=(index*67+23)%360,radius=radius,kind='prop',density=True,anchor=True,sink=.15,
    description='A large weathered boulder anchors the old stone outcrop. The road and working gaps pass safely around it.')
   world['dressing'].append(prop);circles.append(prop);break
 # Built-in surface grass replaces only upright imported grass tufts. Keep all
 # surviving shrub/leaf/reed IDs and the existing anchor-placement decisions.
 world['densityFoliage']=[p for p in world['densityFoliage'] if not (p.get('assetVendor')=='kenney' and p['model']=='grass')]
 if __package__:from .tree_interactions import promote
 else:from tree_interactions import promote
 return promote(world,canonical_scenery)
