"""Author Oathmere's connected countryside, preserving every starter-village identity."""
import json
from pathlib import Path

ROOT=Path(__file__).resolve().parents[1]

def expand(world):
 world['bounds']=dict(minX=-120,maxX=120,minZ=-120,maxZ=120,cellSize=1)

 world['resourceRevision']=2
 regions=[('Rookwood','woodland',-120,-40,-120,-40,'Old woodland above the fen.'),
          ('Greywatch Reach','highland',-40,40,-120,-40,'Rolling heights along the northern road.'),
          ('Slate Hills','quarry',40,120,-120,-40,'Wind-worn hills and copper outcrops.'),
          ('Willowfen','wetland',-120,-40,-40,40,'Willow banks and quiet black water.'),
          ('Willowmere','village',-40,40,-40,40,'A warm hearth and a place to begin.'),
          ('Eastmere Quarry','quarry',40,120,-40,40,'Copper seams beneath low grassy ridges.'),
          ('Briar Downs','woodland',-120,-40,40,120,'A long green rise above the southern mere.'),
          ("Old King's Road",'highland',-40,40,40,120,'An old trade road through the downs.'),
          ('Blackmere','wetland',40,120,40,120,'Reed beds and dark pools beyond the village.')]
 world['regions']=[dict(name=n,biome=biome,bounds=dict(minX=x0,maxX=x1,minZ=z0,maxZ=z1),description=desc) for n,biome,x0,x1,z0,z1,desc in regions]
 # Authored placements frame particular paths and views; there is no scatter RNG.
 trees=[(-105,-88,4.7),(-103,-77,5.1),(-82,-61,4.4),(-74,-57,5.0),(-65,-70,4.6),(-69,-88,4.8),
        (-44,-92,4.3),(-33,-104,4.8),(21,-105,4.6),(37,-84,5.1),
        (61,-102,4.6),(69,-104,4.3),(105,-84,4.5),(110,-72,5.0),
        (-106,-27,4.8),(-103,-17,4.2),(-65,-16,4.6),(-61,13,5.0),(-68,22,4.4),
        (61,-21,4.5),(65,-25,5.0),(106,24,4.7),(111,30,4.3),
        (-106,60,4.8),(-103,67,4.4),(-68,69,5.1),(-62,78,4.6),(-70,97,4.9),(-88,107,4.4),
        (-35,66,4.5),(-29,70,5.0),(28,96,4.7),(35,91,4.2),
        (59,58,4.6),(65,55,4.3),(104,71,4.8),(109,83,5.0),(101,105,4.5)]
 rocks=[(-9,-91,12),(-6,-87,9),(0,-94,11),(5,-89,10),
        (68,-72,7),(72,-68,9),(89,-87,8),(98,-61,7),
        (69,6,7),(73,12,9),(99,7,8),(-64,88,7),(64,92,7)]
 world['dressing']=[dict(id=8100+i,name='Rookwood oak' if z< -40 and x< -40 else 'Old field oak',model='tree_single_A' if i%2 else 'tree_single_B',x=x,z=z,scale=scale,yaw=(i*47)%360,radius=.55,kind='tree') for i,(x,z,scale) in enumerate(trees)]
 world['dressing'] += [dict(id=8200+i,name='Greywatch standing stone' if i<4 else 'Weathered outcrop',model='rock_single_B',x=x,z=z,scale=scale,yaw=(i*37)%360,radius=scale*.145,kind='rock') for i,(x,z,scale) in enumerate(rocks)]
 world['terrain']=dict(flatBounds=dict(minX=-40,maxX=40,minZ=-40,maxZ=40),hills=[
  dict(x=-78,z=-75,height=9,radius=47),dict(x=0,z=-89,height=12,radius=54),
  dict(x=84,z=-76,height=15,radius=53),dict(x=88,z=4,height=11,radius=46),
  dict(x=-87,z=4,height=7,radius=46),dict(x=-76,z=82,height=10,radius=53),
  dict(x=0,z=88,height=9,radius=47),dict(x=83,z=84,height=8,radius=51)])
 world['water']=world['water'][:1]+[
  dict(id=402,name='Fenwater',minX=-96,maxX=-80,minZ=-6,maxZ=10),
  dict(id=403,name='Rook Pool',minX=-96,maxX=-84,minZ=-86,maxZ=-74),
  dict(id=404,name='Briar Mere',minX=-96,maxX=-80,minZ=72,maxZ=88),
  dict(id=405,name='Blackmere Pool',minX=76,maxX=92,minZ=76,maxZ=92)]
 world['resources']=[r for r in world['resources'] if r['id']<=5]
 extra=[('tree',-96.5,-2),('tree',-79.5,4),('tree',-88,10.5),
        ('tree',-96.5,-80),('tree',-83.5,-78),('tree',-90,-73.5),
        ('tree',-96.5,78),('tree',-79.5,84),('tree',-86,88.5),
        ('tree',75.5,82),('tree',92.5,86),('tree',84,92.5),
        ('ore',74,-78),('ore',80,-84),('ore',92,-66),('ore',78,5),('ore',86,10),('ore',96,1)]
 for identifier,(kind,x,z) in enumerate(extra,6):
  world['resources'].append(dict(id=identifier,kind=kind,x=x,z=z,capacity=5 if kind=='tree' else 4,respawnSeconds=12 if kind=='tree' else 15,collisionRadius=.5,introducedResourceRevision=2))
 world['landmarks']=[p for p in world['landmarks'] if not p.get('target') and not p.get('countryside')]
 def pin(name,x,z,description,target=0):world['landmarks'].append(dict(name=name,x=x,z=z,description=description,target=target,countryside=True))
 for name,_,x0,x1,z0,z1,desc in regions:
  if name!='Willowmere':
   x,z=(x0+x1)/2,(z0+z1)/2
   for pond in world['water']:
    if pond['minX']-.22<=x<=pond['maxX']+.22 and pond['minZ']-.22<=z<=pond['maxZ']+.22:x=pond['maxX']+4
   pin(name+' trail',x,z,desc)
 # Waypoints sit beside the object, never inside its collision footprint.
 for r in world['resources']:
  if r['kind']=='tree':
   closest=min(world['water'],key=lambda p:max(p['minX']-r['x'],0,r['x']-p['maxX'])**2+max(p['minZ']-r['z'],0,r['z']-p['maxZ'])**2)
   cx=(closest['minX']+closest['maxX'])/2;cz=(closest['minZ']+closest['maxZ'])/2
   dx,dz=r['x']-cx,r['z']-cz
   x,z=(r['x']+(1 if dx>0 else -1),r['z']) if abs(dx)>abs(dz) else (r['x'],r['z']+(1 if dz>0 else -1))
  else:x,z=r['x'],r['z']-1
  pin(('Willow bank' if r['kind']=='tree' else 'Copper outcrop')+' '+str(r['id']),x,z,'Chop willows beside the water.' if r['kind']=='tree' else 'Mine copper for village smithing.',r['id'])
 pin('Elowen',2.5,0,'Village guide and supply shop.',101)
 pin('Furnace',13,-3,'Smelt 2 ore + 1 log into a copper bar.',601)
 pin('Anvil',10.8,-3,'Forge a blade from copper bars.',602)
 # Indoor bakery approach is the open aisle, away from its counter.
 baker=next(s for s in world['stations'] if s['id']==603)
 pin('Bakery',baker['x'],baker['z']+1.4,'Bread costs 2 coins and restores 25 health.',603)
 board=next(s for s in world['stations'] if s['id']==604)
 pin('Supply board',board['x'],board['z']-1.3,'Deliver village supply orders.',604)
 warden=world['warden'];pin('Mire Warden approach',warden['x'],warden['z']-2,'Bring a blade and food.',warden['id'])
 for name,x,z,description in [('Greywatch stones',-2,-87,'Four worn stones crown the old northern road.'),('Copper Scar',75,-71,'A sheltered copper cutting beneath the Slate Hills.'),('Rook Pool',-88,-70,'Willows shelter a quiet pool below the old woodland.'),('Briar grove',-68,83,'A grove above the southern mere.'),('Blackmere shore',95,94,'The road rises above dark reed beds.')]:pin(name,x,z,description)
 if __package__:from .countryside import compose
 else:from countryside import compose
 world=compose(world)
 if __package__:from .lived_world import compose as live
 else:from lived_world import compose as live
 if __package__:from .world_biomes import compose as biomes
 else:from world_biomes import compose as biomes
 return live(biomes(world))

if __name__=='__main__':
 path=ROOT/'game/assets/world/world.json'
 world=expand(json.loads(path.read_text(encoding='utf-8')))
 path.write_text(json.dumps(world,indent=2)+'\n',encoding='utf-8')
 print('Authored 240 x 240 m, 9 regions,',len(world['resources']),'resources and',len(world['water']),'water bodies.')
