"""Metric same-map rooms. Roof_ children are the complete removable roof set."""
import math
from pathlib import Path

if __package__:
 from . import generate_art as art,gothic_village as gothic
else:
 import generate_art as art,gothic_village as gothic

# Stable world-space obstacles, shared verbatim with dedicated-world navigation.
FURNITURE=(
 (7001,301,'Inn table',-14.1,-13.1,-1.8,-1.0),
 (7002,301,'Inn chair',-13.825,-13.375,-2.325,-1.875),
 (7003,301,'Inn chair',-13.025,-12.575,-1.625,-1.175),
 (7004,301,'Inn hearth',-14.76,-14.30,-5.3,-4.1),
 (7005,301,'Bakery counter',-13,-11,-4.55,-3.45),
 (7006,302,'Cottage bed',-2.15,-1.05,13.4,15.4),
 (7007,302,'Cottage cupboard',1.35,2.25,15,15.6),
 (7008,302,'Cottage writing table',1.35,2.15,12.35,13.05),
 (7009,302,'Cottage stool',1.5,1.9,11.6,12),
 (7010,303,'Forge anvil and bench',9.91,12.175,-4.875,-4.125),
 (7011,303,'Village furnace',12.29,14.115,-5.13,-3.94),
 (7012,303,'Forge lumber rack',13.2,14.4,-1.25,-.75),
 (7013,303,'Forge tool table',10.3,11.7,-1.35,-.65),
)

# Room furnishings are authored in the same doorway-relative coordinates as the shell.
# Each footprint leaves clearance around the walls and an open route down the middle.
COUNTRYSIDE_FURNITURE=(
 ('bed',1.42,2.52,-.54,1.46,'A wool blanket is folded back over a narrow bed.'),
 ('table',-2.45,-.90,1.40,2.22,'A stout table with an oil lamp and room for the day\'s work.'),
 ('chair',-1.99,-1.47,.30,.82,'A chair pulled out from the table.'),
 ('cupboard',1.56,2.45,-2.52,-1.88,'A latched cupboard keeps supplies dry.'),
)


def rotate_for_door(point,facing):
 x,y,z=point
 return {'north':(x,y,z),'east':(z,y,-x),'south':(-x,y,-z),'west':(-z,y,x)}[facing]


def furniture_records(world=None):
 records=[dict(id=identifier,kind='prop',name=name,examine={
  7001:'A worn inn table.',7002:'A sturdy wooden chair.',7003:'A sturdy wooden chair.',
  7004:'A small stone hearth warms the inn.',7005:'Mara sells bread from this counter.',
  7006:'A full-sized bed with a worn wool blanket.',7007:'A tall cupboard for clothes and linen.',
  7008:'A small writing table.',7009:'A low wooden stool.',7010:'A working anvil and a smith\u0027s bench.',
  7011:'The village furnace stands against the forge wall.',7012:'Seasoned wood waits on a rack.',
  7013:'A work table holds the smith\u0027s tools.'}[identifier],
  x=(x0+x1)/2,z=(z0+z1)/2,radius=math.hypot(x1-x0,z1-z0)/2,
  minX=x0,maxX=x1,minZ=z0,maxZ=z1,blocksMovement=True)
  for identifier,house,name,x0,x1,z0,z1 in FURNITURE]
 for record in records:
  if record['id'] in (7010,7011):record['interactionTarget']={7010:602,7011:601}[record['id']]
 for building in (world or {}).get('buildings',[]):
  house=building['id']
  if not 310<=house<=316 or not building.get('enterable'):continue
  cx=(building['minX']+building['maxX'])/2
  cz=(building['minZ']+building['maxZ'])/2
  facing=building.get('facing','north')
  for index,(name,x0,x1,z0,z1,examine) in enumerate(COUNTRYSIDE_FURNITURE):
   corners=[rotate_for_door((x,0,z),facing) for x in (x0,x1) for z in (z0,z1)]
   min_x,max_x=min(p[0] for p in corners)+cx,max(p[0] for p in corners)+cx
   min_z,max_z=min(p[2] for p in corners)+cz,max(p[2] for p in corners)+cz
   records.append(dict(id=7400+4*(house-310)+index,houseId=house,kind='prop',name=building['name']+' '+name,examine=examine,
                       x=(min_x+max_x)/2,z=(min_z+max_z)/2,radius=math.hypot(max_x-min_x,max_z-min_z)/2,
                       minX=min_x,maxX=max_x,minZ=min_z,maxZ=max_z,blocksMovement=True))
 return records


def furnish_countryside_room(structure):
 for name,x0,x1,z0,z1,_ in COUNTRYSIDE_FURNITURE:
  x,z=(x0+x1)/2,(z0+z1)/2
  w,d=x1-x0,z1-z0
  if name=='bed':
   structure.box((x,.24,z),(w-.08,.40,d-.12),'wood')
   structure.box((x,.49,z),(w-.07,.16,d-.08),'cream')
   structure.box((x,.59,z+.30),(w-.06,.06,d-.65),'blue')
   structure.box((x,.61,z-.71),(w-.20,.16,.40),'cream')
   for zz in (-d/2+.04,d/2-.04):structure.box((x,.45,z+zz),(w,.8,.08),'wood')
  elif name=='table':
   structure.box((x,.72,z),(w,.08,d),'woodlight')
   for dx in (-w/2+.08,w/2-.08):
    for dz in (-d/2+.08,d/2-.08):structure.box((x+dx,.36,z+dz),(.09,.64,.09),'wood')
   structure.box((x-.45,.80,z+.15),(.21,.08,.19),'iron')
   structure.box((x-.45,.91,z+.15),(.095,.14,.09),'ember')
  elif name=='chair':
   structure.box((x,.43,z),(w,.08,d),'woodlight')
   for dx in (-w/2+.06,w/2-.06):
    for dz in (-d/2+.06,d/2-.06):structure.box((x+dx,.22,z+dz),(.07,.36,.07),'wood')
   structure.box((x,.73,z+d/2-.045),(w-.04,.60,.07),'wood')
  elif name=='cupboard':
   structure.box((x,.89,z-.02),(w,1.70,d-.04),'wood')
   for dx in (-w/4,w/4):structure.box((x+dx,.90,z+d/2-.02),(w/2-.025,1.56,.035),'woodlight')

def roof_panel(roof,points,color='roof',rows=4,columns=6):
 """Opaque roof skin with raised, separated tile courses on its real plane."""
 def up(a,b,c):return (b[2]-a[2])*(c[0]-a[0])-(b[0]-a[0])*(c[2]-a[2])
 if up(*points[:3])+up(points[0],points[2],points[3])<0:points=list(reversed(points))
 roof.quad(*points,'roofdark');roof.quad(*reversed(points),'roofdark')
 a,b,c,d=points
 def at(u,v):return tuple((1-u)*((1-v)*a[k]+v*b[k])+u*((1-v)*d[k]+v*c[k])+(0.018 if k==1 else 0) for k in range(3))
 for row in range(rows):
  for column in range(columns):
   u0=row/rows;u1=(row+1)/rows-.007;v0=column/columns;v1=(column+1)/columns-.007
   roof.quad(at(u0,v0),at(u0,v1),at(u1,v1),at(u1,v0),'rooflight' if (row+column)%5==0 else color)


def cottage_roof(roof,height):
 # A short ridge and four sloping hips read as a home, without vertical gables.
 peak=height+1.05
 for sign in (-1,1):
  roof_panel(roof,[(0,peak,-1.25),(0,peak,1.25),(sign*3.25,height,3.25),(sign*3.25,height,-3.25)])
 for sign in (-1,1):
  # Two half-panels meet on the hip; their shared upper edge collapses to a point.
  for side in (-1,1):
   roof_panel(roof,[(0,peak,sign*1.25),(0,peak,sign*1.25),(side*3.25,height,sign*3.25),(0,height,sign*3.25)],rows=4,columns=3)
 roof.beam((0,peak+.035,-1.28),(0,peak+.035,1.28),.07,'roofdark',6)


def workshop_roof(roof,height):
 peak=height+1.05
 for z in (-3,3):
  points=[(-3,height,z),(3,height,z),(0,peak,z)]
  roof.triangle(*points,'stonedark');roof.triangle(*reversed(points),'stonedark')
 # Leave a genuine opening below the raised monitor, not a cap on a sealed roof.
 for sign in (-1,1):
  for x0,x1,z0,z1 in ((0,.52,-3.25,-1.5),(0,.52,1.5,3.25),(.52,3.25,-3.25,3.25)):
   def point(x,z):return(sign*x,peak-(peak-height)*x/3.25,z)
   roof_panel(roof,[point(x0,z0),point(x0,z1),point(x1,z1),point(x1,z0)],rows=1 if x0==0 else 4,columns=2 if x0==0 else 8)
 for x in (-.48,.48):
  for z in (-1.45,0,1.45):roof.box((x,3.89,z),(.09,.58,.10),'wood')
  roof.box((x,4.15,0),(.12,.12,3.15),'wood')
 for sign in (-1,1):
  roof_panel(roof,[(0,4.43,-1.8),(0,4.43,1.8),(sign*.78,4.15,1.8),(sign*.78,4.15,-1.8)],rows=2,columns=5)
 roof.beam((0,4.46,-1.86),(0,4.46,1.86),.07,'roofdark',6)


def inn_roof_details(roof,height,building):
 # The chimney rises from the existing rear hearth. Its open mouth has four
 # masonry rim blocks rather than a coplanar black sticker or a sealed cap.
 hearth=next(f for f in FURNITURE if f[0]==7004)
 cx=(building['minX']+building['maxX'])/2;cz=(building['minZ']+building['maxZ'])/2
 inverse={'north':'north','east':'west','south':'south','west':'east'}[building.get('facing','north')]
 x,_,z=rotate_for_door(((hearth[3]+hearth[4])/2-cx,0,(hearth[5]+hearth[6])/2-cz),inverse)
 roof.box((x,(height+5.05)/2,z),(.62,5.05-height,.76),'stonedark')
 for dx in (-.34,.34):roof.box((x+dx,5.13,z),(.14,.20,.94),'stone')
 for dz in (-.40,.40):roof.box((x,5.13,z+dz),(.54,.20,.14),'stone')
 # Suspended brackets keep all ground-level bakery/door approaches unchanged.
 roof_panel(roof,[(-2.5,2.98,2.94),(2.5,2.98,2.94),(2.5,2.59,4.03),(-2.5,2.59,4.03)],rows=2,columns=7)
 roof.box((0,2.58,4.03),(5.12,.14,.13),'wood')
 for x in (-2.43,2.43):roof.beam((x,2.36,2.96),(x,2.62,3.96),.055,'wood',6)


class _WorkshopShell(art.Mesh):
 """Split only perimeter boxes, retaining the authored solid below seated height."""
 def __init__(self,cutaways):
  super().__init__();self.cutaways=cutaways;self.shell=True

 def box(self,center,size,color,**kwargs):
  x,y,z=center;bottom=y-size[1]/2;top=y+size[1]/2
  if not self.shell or max(abs(x),abs(z))<2.7 or top<=.75:
   return super().box(center,size,color,**kwargs)
  side=('East' if x>0 else 'West') if abs(x)>abs(z) else ('North' if z<0 else 'South')
  if bottom<.75:super().box((x,(bottom+.75)/2,z),(size[0],.75-bottom,size[2]),color,**kwargs)
  low=max(bottom,.75)
  self.cutaways.setdefault(side,art.Mesh()).box((x,(low+top)/2,z),(size[0],top-low,size[2]),color,**kwargs)


def meshes(building,cutaways=None):
 """Rotate the shell and new furnishings together. Legacy furniture is in world coordinates."""
 identifier=building['id']
 split=identifier==303 and cutaways is not None
 local_sides={}
 structure=_WorkshopShell(local_sides) if split else art.Mesh();roof=art.Mesh()
 height={301:2.55,302:2.45,303:2.60}.get(identifier,building.get('wallHeight',2.5));peak=height+(1.60 if identifier==301 else 1.35)
 # The scene places the root at the foundation height. The local floor still
 # clears the grass, earth and path layers at the doorstep.
 structure.box((0,.03,0),(5.50,.02,5.50),'woodlight')
 # Foundation and plaster are stacked solids, with no hidden second wall skin.
 wall_bottom=.28;wall_center=(height+wall_bottom)/2;wall_height=height-wall_bottom
 structure.box((0,wall_center,-2.88),(6,wall_height,.24),'plaster')
 for x in (-2.88,2.88):structure.box((x,wall_center,0),(.24,wall_height,5.52),'plaster')
 for x in (-1.85,1.85):structure.box((x,wall_center,2.88),(2.30,wall_height,.24),'plaster')
 structure.box((0,(height+2.10)/2,2.88),(1.40,height-2.10,.24),'plaster')
 # Low stone skirting follows the actual wall segments, never spans the door.
 for x in (-2.88,2.88):structure.box((x,.14,0),(.24,.28,5.52),'stonedark')
 structure.box((0,.14,-2.88),(6,.28,.24),'stonedark')
 for x in (-1.85,1.85):structure.box((x,.14,2.88),(2.30,.28,.24),'stonedark')
 for x in (-2.77,2.77):
  for z in (-2.77,2.77):structure.box((x,(height-.02)/2,z),(.15,height-.02,.15),'wood')
 for z in (-2.74,2.74):structure.box((0,height-.12,z),(5.52,.18,.13),'wood')
 # Door is folded flat onto the outer wall, leaving the entire passage clear.
 structure.box((1.38,1.025,3.055),(1.30,2.05,.085),'woodlight')
 for y in (.45,1.55):structure.box((1.38,y,3.11),(1.12,.055,.035),'iron')
 structure.box((1.93,1.02,3.14),(.045,.09,.035),'iron')
 # Lantern placed clear of both doorway and open door leaf.
 structure.box((-.95,1.85,3.10),(.18,.25,.12),'ember')
 for y in (1.67,2.03):structure.box((-.95,y,3.10),(.25,.08,.21),'iron')
 for x in (-1.055,-.845):structure.box((x,1.85,3.185),(.035,.32,.035),'iron')
 # Distinct windows on both sides; worn inset frames, no opaque centre box.
 for sign in (-1,1):
  structure.box((sign*3.006,1.48,0),(.012,.88,1.02),'wood')
  structure.box((sign*3.018,1.48,0),(.012,.65,.79),'eye')
  # Joined mullions are separate from the glass and from each other.
  structure.box((sign*3.034,1.48,0),(.012,.61,.045),'woodlight')
  for z in (-(.79+.045)/4,(.79+.045)/4):
   structure.box((sign*3.034,1.48,z),(.012,.045,(.79-.045)/2),'woodlight')
 # Both gables belong to Roof_: hidden ceilings must not leave opaque wedges.
 for z in (-3,3):
  points=[(-3,height,z),(3,height,z),(0,peak,z)]
  if z<0:points.reverse()
  roof.triangle(*points,'plaster');roof.triangle(*reversed(points),'plaster')
 for sign in (-1,1):
  points=[(0,peak,-3.25),(0,peak,3.25),(sign*3.25,height,3.25),(sign*3.25,height,-3.25)]
  if sign<0:points.reverse()
  roof.quad(*points,'roofdark');roof.quad(*reversed(points),'roofdark')
  for row in range(5):
   t0=row/5;t1=(row+1)/5-.007
   for column in range(8):
    z0=-3.25+column*6.5/8;z1=z0+6.5/8-.018
    a=(sign*3.25*t0,peak-(peak-height)*t0+.018,z0)
    b=(a[0],a[1],z1);c=(sign*3.25*t1,peak-(peak-height)*t1+.018,z1);d=(c[0],c[1],z0)
    points=[a,b,c,d]
    if sign<0:points.reverse()
    roof.quad(*points,'rooflight' if (row+column)%5==0 else 'roof')
 roof.beam((0,peak+.03,-3.3),(0,peak+.03,3.3),.09,'roofdark',6)
 if identifier==301:inn_roof_details(roof,height,building)
 elif identifier==302:
  roof=art.Mesh();cottage_roof(roof,height)
 elif identifier==303:
  roof=art.Mesh();workshop_roof(roof,height)
  # Keep every existing wall vertex and doorway; only the surface changes.
  structure.parts.setdefault('stonedark',[]).extend(structure.parts.pop('plaster'))
  for mesh in local_sides.values():
   mesh.parts.setdefault('stonedark',[]).extend(mesh.parts.pop('plaster',[]))
 if split:structure.shell=False
 if 310<=identifier<=316 and building.get('enterable'):furnish_countryside_room(structure)
 facing=building.get('facing','north')
 def rotate(p):return rotate_for_door(p,facing)
 structure.transform_positions(rotate);roof.transform_positions(rotate)
 normals={'West':(-1,0,0),'East':(1,0,0),'North':(0,0,-1),'South':(0,0,1)}
 for side,mesh in local_sides.items():
  mesh.transform_positions(rotate)
  normal=rotate(normals[side]);world_side=next(name for name,value in normals.items() if value==normal)
  cutaways[world_side]=mesh
 cx=(building['minX']+building['maxX'])/2;cz=(building['minZ']+building['maxZ'])/2
 for record in FURNITURE:
  number,house,name,x0,x1,z0,z1=record
  if house!=identifier or number in (7005,7010,7011):continue # Runtime station prefabs.
  x=(x0+x1)/2-cx;z=(z0+z1)/2-cz;w=x1-x0;d=z1-z0
  if number in (7001,7008,7013):
   structure.box((x,.72,z),(w,.08,d),'woodlight')
   for dx in (-w/2+.07,w/2-.07):
    for dz in (-d/2+.07,d/2-.07):structure.box((x+dx,.34,z+dz),(.09,.68,.09),'wood')
  elif number in (7002,7003,7009):
   structure.box((x,.43,z),(w,.08,d),'woodlight')
   for dx in (-w/2+.05,w/2-.05):
    for dz in (-d/2+.05,d/2-.05):structure.box((x+dx,.20,z+dz),(.07,.40,.07),'wood')
   if number!=7009:structure.box((x,.73,z+d/2-.045),(w-.04,.60,.07),'wood')
  elif number==7006:
   structure.box((x,.24,z),(w-.08,.40,d-.12),'wood');structure.box((x,.49,z),(w-.07,.16,d-.08),'cream')
   structure.box((x,.59,z+.30),(w-.06,.06,d-.65),'blue')
   structure.box((x,.61,z-.71),(w-.20,.16,.40),'cream')
   for zz in (-d/2+.04,d/2-.04):structure.box((x,.45,z+zz),(w,.8,.08),'wood')
  elif number==7007:
   structure.box((x,.89,z),(w,1.78,d),'wood')
   for dx in (-w/4,w/4):structure.box((x+dx,.90,z-d/2-.012),(w/2-.025,1.56,.035),'woodlight')
  elif number==7004:
   structure.box((x,.16,z),(w,.32,d),'stonedark')
   for dz in (-d/2+.10,d/2-.10):structure.box((x,.71,z+dz),(w,.78,.2),'stone')
   structure.box((x,1.18,z),(w+.04,.16,d+.04),'stone')
   structure.box((x+.12,.40,z),(.10,.14,d-.50),'ember')
  elif number==7012:
   for dx in (-w/2+.07,w/2-.07):structure.box((x+dx,.85,z),(.10,1.7,d),'wood')
   for y in (.35,.90,1.45):structure.box((x,y,z),(w,.09,d),'woodlight')
 return structure,roof

def exterior(building,plain_roof,cutaways):
 """The drawn roof and wall dressing; `pick_shells` measures both for clicks."""
 identifier=building['id'];facing=building.get('facing','north')
 yaw={'north':0,'east':90,'south':180,'west':270}[facing]
 height={301:2.55,302:2.45,303:2.60}.get(identifier,building.get('wallHeight',2.5))
 stack={301:(-2.3,1.5),303:(2.1,-2.0)}.get(identifier,(1.6,-1.7))
 roof=gothic.rotated(art.Mesh,gothic.house_roof(art.Mesh,identifier,height,stack),yaw)
 sides=gothic.house_walls(art.Mesh,identifier,height);trims=[]
 if cutaways:
  # The forge hides whole walls towards the camera, so each wall owns its dressing.
  world_sides=('South','East','North','West');turn=yaw//90
  for index,side in enumerate(world_sides):trims.append((f'Cutaway_{world_sides[(index+turn)%4]}Trim',gothic.rotated(art.Mesh,sides[side],yaw)))
 else:
  trim=art.Mesh()
  for mesh in sides.values():gothic.merge(trim,mesh,yaw)
  trims.append(('StructureTrim',trim))
 return roof,trims


def generate(assets,world):
 original=art.ASSETS
 try:
  art.ASSETS=Path(assets);folder=art.ASSETS/'prefabs';folder.mkdir(parents=True,exist_ok=True)
  for building in world['buildings']:
   identifier=building['id'];cutaways={};structure,roof=meshes(building,cutaways=cutaways)
   roof,trims=exterior(building,roof,cutaways)
   text="[scene]\nversion = 16\nkind = '3d'\nfeatures = ['meshes_3d','lighting_3d']\n[[entities]]\nname = 'House_"+str(identifier)+"'\nposition = [0,0,0]\n"
   for prefix,mesh in (('Structure',structure),('Roof',roof),*((f'Cutaway_{side}',cutaways[side]) for side in ('West','East','North','South') if side in cutaways),*trims):
    model=f'WillowmereHouse{identifier}{prefix}';colors=mesh.save(model)
    entities=art.mesh_entities(model,colors,0)
    # Native meshes draw implicitly without this component, but the gameplay SDK
    # cannot toggle their visibility. Roof hiding needs an explicit renderer.
    entities=entities.replace('parent = 0\n','parent = 0\nmesh_renderer = true\n')
    entities=entities.replace("name = '"+model+' ',"name = '"+prefix.removesuffix('Trim')+'_')
    if 'ember' in colors:
     # Only the lantern/hearth material emits; ordinary surfaces stay readable.
     target="name = '"+prefix+"_ember'"
     chunks=entities.split('[[entities]]')
     entities='[[entities]]'.join(chunk+'emissive = [1.4,0.48,0.08]\n' if target in chunk else chunk for chunk in chunks)
    text+=entities
   (folder/f'WillowmereHouse{identifier}.prefab.toml').write_text(text,encoding='utf-8')
 finally:art.ASSETS=original
