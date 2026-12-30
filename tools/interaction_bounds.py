"""Picking volumes for authored composite geometry, separate from navigation footprints."""
from functools import lru_cache

def _art():
 if __package__:from . import generate_art
 else:import generate_art
 return generate_art

def _bounds(mesh):
 points=[v for vertices in mesh.parts.values() for v in vertices]
 return tuple(min(v[i] for v in points) for i in range(3)),tuple(max(v[i] for v in points) for i in range(3))

@lru_cache(maxsize=64)
def _prototype(name,size=1,phase=0):
 art=_art();mesh=art.Mesh()
 if name=='Barrel':art.barrel(mesh,0,0)
 elif name=='Crate':art.crate(mesh,0,0,size)
 elif name=='Village well':art.well(mesh,0,0)
 elif name=='Trail sign':art.trail_sign(mesh,0,0,'')
 elif name=='Quarry boulder':mesh.rock((0,.5*size,0),(size,.85*size,.85*size),'stonedark',6,phase=phase)
 elif name=='Bank stone':mesh.rock((0,.17,0),(.45,.27,.36),'stone',6,phase=phase)
 elif name in ('Meadow plants','Meadow flowers'):
  mesh.rock((0,.10,0),(.25,.15,.23),'leaflight',5)
  if name=='Meadow flowers':mesh.rock((.12,.23,0),(.07,.07,.07),'flower',5)
 return _bounds(mesh)

def _apply(record,minimum,maximum,base=0):
 # Keep the semantic identity's centre stable, including asymmetric models.
 record.update(pickHalfX=max(abs(minimum[0]),abs(maximum[0])),pickHalfZ=max(abs(minimum[2]),abs(maximum[2])),
               pickBaseY=base+minimum[1],pickHeight=maximum[1]-minimum[1])
 record.setdefault('radius',max(record['pickHalfX'],record['pickHalfZ']))

def apply(world,records):
 art=_art()
 if __package__:from .house_interiors import meshes,exterior;from . import pick_shells,village_props
 else:from house_interiors import meshes,exterior;import pick_shells,village_props
 if __package__:from . import generate_adventure_art as adventure
 else:import generate_adventure_art as adventure
 if __package__:from . import progression_art as bodies
 else:import progression_art as bodies
 for station in world.get('stations',[]):
  if any(r['id']==station['id'] for r in records):continue
  record=dict(id=station['id'],kind='prop',name=station['name'],examine=station['description'],x=station['x'],z=station['z'],blocksMovement=False)
  factory={'furnace':adventure.furnace,'anvil':adventure.anvil,'baker':adventure.baker,'contract':adventure.board,'hearth':bodies.hearth,'tannery':bodies.tanning_racks}[station['kind']]
  _apply(record,*_bounds(factory()),art.triangulated_ground_height(station['x'],station['z'],world))
  records.append(record)
 # These twelve bank clumps predate individual plant metadata. Append explicit
 # identities here so none of the historical automatic IDs is renumbered.
 if world.get('water'):
  import math
  water=world['water'][0]
  for i in range(12):
   if any(r['id']==96000+i for r in records):continue
   records.append(dict(id=96000+i,kind='prop',name='Bank moss',examine='Low moss holds damp soil along the old willow bank.',
    x=water['minX']+.7+i*.88,z=water['maxZ']-.20-.08*math.sin(i*1.7),radius=.34,blocksMovement=False,
    pickHalfX=.34,pickHalfZ=.18,pickBaseY=-.0245,pickHeight=.1045))
 houses={};shells={}
 for building in world['buildings']:
  structure,roof=meshes(building);combined=art.Mesh()
  sides={};plain,_=meshes(building,cutaways=sides);drawn,trims=exterior(building,roof,sides)
  shells[building['id']]=dict(x=(building['minX']+building['maxX'])/2,y=building.get('baseHeight',0),z=(building['minZ']+building['maxZ'])/2,
                              **pick_shells.shell([plain,*sides.values(),*(mesh for _,mesh in trims)],[drawn]))
  for mesh in (structure,roof):
   for color,vertices in mesh.parts.items():combined.parts.setdefault(color,[]).extend(vertices)
  houses[building['id']]=(_bounds(combined),building.get('baseHeight',0))
 heights={7001:.76,7002:.47,7003:.47,7004:1.26,7005:1.5,7006:.85,7007:1.78,7008:.76,7009:.47,7012:1.7,7013:.76}
 # The station proxies retain their asymmetric physical XZ footprints. Their
 # tops follow the same authored meshes as the serialized station prefabs.
 for identifier,factory in ((7010,adventure.anvil),(7011,adventure.furnace)):
  minimum,maximum=_bounds(factory());heights[identifier]=maximum[1]-minimum[1]
 for record in records:
  if record.get('propKind') and record['pickHeight']>3:
   # Tall props are seen past and through, so one box around them would swallow clicks.
   placed=village_props.baked_mesh({'villageProps':[dict(record,x=0,baseY=0,z=0)]})
   record['pickShell']=dict(x=record['x'],y=record['baseY'],z=record['z'],cell=pick_shells.CELL,walls=pick_shells.boxes(pick_shells.cells([placed])),roof=[])
  name=record['name'];identifier=record['id']
  if record['kind']=='building' and identifier in houses:
   bounds,base=houses[identifier];_apply(record,*bounds,base);record['pickShell']=shells[identifier]
  elif name in ('Barrel','Crate','Village well','Trail sign','Quarry boulder','Bank stone'):
   size=record['radius']/(.75 if name=='Crate' else .95) if name in ('Crate','Quarry boulder') else 1
   _apply(record,*_prototype(name,size,record['x'] if name in ('Quarry boulder','Bank stone') else 0))
  elif name=='Market stall':_apply(record,(-1.1,0,-.75),(1.1,2.35,.55))
  elif name=='Reeds':_apply(record,(-.5,-.081,-.3),(.5,1.02,.3))
  elif name=='Old jetty':record.update(pickHalfX=.75,pickHalfZ=.76,pickBaseY=-.2,pickHeight=.75)
  elif 90000<=identifier<90035 and name in ('Meadow plants','Meadow flowers'):
   # Rigid clumps follow their centre's terrain elevation. Their lower leaves
   # can remain visible below that elevation on a slope; keep both endpoints.
   minimum,maximum=_prototype(name)
   record.update(pickBaseY=art.triangulated_ground_height(record['x'],record['z'],world)+minimum[1],pickHeight=maximum[1]-minimum[1])
  elif record['kind']=='water':record.update(pickBaseY=-.075,pickHeight=.075)
  elif identifier in {garden['id'] for garden in world.get('gardens',[])}:
   import math
   x0,x1,z0,z1=(record[key] for key in ('minX','maxX','minZ','maxZ'))
   nx,nz=max(1,math.ceil((x1-x0)/.4)),max(1,math.ceil((z1-z0)/.4))
   heights_here=[art.triangulated_ground_height(x0+(x1-x0)*ix/nx,z0+(z1-z0)*iz/nz,world) for ix in range(nx+1) for iz in range(nz+1)]
   record.update(pickHalfX=(x1-x0)/2+.05,pickHalfZ=(z1-z0)/2+.05,pickBaseY=min(heights_here),pickHeight=max(heights_here)-min(heights_here)+.4)
  elif identifier in heights:
   # The cupboard doors project 3cm past the authored collision footprint.
   record.update(pickHalfX=(record['maxX']-record['minX'])/2,pickHalfZ=(record['maxZ']-record['minZ'])/2+(.03 if identifier==7007 else 0),pickBaseY=0,pickHeight=heights[identifier])
  elif 7400<=identifier<7428:
   building=next(b for b in world['buildings'] if b['id']==record['houseId'])
   record.update(pickHalfX=(record['maxX']-record['minX'])/2,pickHalfZ=(record['maxZ']-record['minZ'])/2,
                 pickBaseY=building.get('baseHeight',0),pickHeight=(.85,.98,1.03,1.74)[(identifier-7400)%4])
  elif record.get('livedWorld') and identifier in {clue['id'] for clue in world.get('storyClues',[])}:
   _apply(record,*_prototype('Trail sign'),art.triangulated_ground_height(record['x'],record['z'],world))
 return records
