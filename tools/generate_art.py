"""Original Oathmere / Willowmere flat-shaded art. Python standard library only.

Geometry is grouped by material. Terrain uses standard glTF RGBA COLOR_0 with
opaque grass and feathered earth/stone overlays in native Vulkan and WebGPU.
The canonical world defines every building, water boundary and interactive tree.
"""
import argparse
import bisect
import hashlib
import json
import math
import random
import struct
from pathlib import Path
if __package__:from . import world_biomes
else:
 try:import world_biomes
 except ModuleNotFoundError as error:
  if error.name!='world_biomes':raise
  from tools import world_biomes
if __package__:from . import village_relief
else:
 try:import village_relief
 except ModuleNotFoundError as error:
  if error.name!='village_relief':raise
  from tools import village_relief
if __package__:from . import gothic_village
else:
 try:import gothic_village
 except ModuleNotFoundError as error:
  if error.name!='gothic_village':raise
  from tools import gothic_village

ROOT = Path(__file__).resolve().parents[1]
ASSETS = ROOT / 'game/assets'
SCENES = ROOT / 'game/scenes'
PALETTE = {
 'terrain_earth':(.35,.275,.18),'terrain_path':(.46,.395,.285),'terrain_rock':(.39,.40,.32),'landscape':(.24,.36,.17),
 'ridge':(.30,.33,.27),'ridgelight':(.37,.39,.32),
 'grass':(.24,.36,.17),'grasslight':(.31,.42,.21),'grassdark':(.19,.29,.14),
 'grassdry':(.33,.35,.19),'soil':(.27,.205,.14),'earth':(.34,.265,.18),
 'path':(.46,.385,.26),'pathlight':(.55,.47,.34),'stone':(.43,.45,.40),
 'stonelight':(.48,.49,.43),'stonedark':(.24,.26,.23),'plaster':(.57,.54,.45),
 'cream':(.90,.84,.67),'wood':(.30,.20,.12),'woodlight':(.53,.35,.19),
 'roof':(.26,.28,.27),'rooflight':(.34,.35,.31),'roofdark':(.18,.20,.19),
 'leaf':(.055,.075,.035),'leaflight':(.085,.100,.045),'leafdark':(.035,.050,.028),
 'reed':(.35,.40,.21),'water':(.12,.255,.27),'waterlight':(.25,.39,.39),
 'blue':(.24,.35,.44),'skin':(.67,.47,.31),'slime':(.37,.53,.23),
 'eye':(.09,.11,.10),'gold':(.73,.54,.24),'ore':(.78,.44,.22),
 'flower':(.49,.35,.35),'iron':(.22,.24,.23),'steel':(.40,.42,.43),'moss':(.23,.28,.16),'ember':(.72,.32,.08),
}
# Worn, wet village surfaces with their own relief (tools/village_surfaces.py).
USE_TEXTURES = True
TEXTURES = {
 'grass':'turf','landscape':'turf',**{name:'timber' for name in ('roof','rooflight','roofdark')},
 'terrain_earth':'mud','terrain_path':'cobble','soil':'mud','earth':'mud',
 **{name:'masonry' for name in ('stone','stonelight','stonedark')},
 'wood':'timber','woodlight':'boards','plaster':'plaster','moss':'rock','terrain_rock':'rock',
 'ridge':'rock','ridgelight':'rock','water':'mere',
 'iron':'iron','steel':'iron','ore':'rock','gold':'rock','grassdry':'hay','slime':'mud',
 **{name:'turf' for name in ('leaf','leaflight','leafdark')},**{name:'plaster' for name in ('cream','blue','flower')},
 **{color:texture for color,(texture,_) in gothic_village.MATERIALS.items() if texture},
}
TEXTURE_TINTS = {name:(1,1,1) for name in TEXTURES}
TEXTURE_TINTS.update(soil=(.62,.58,.52),moss=(.60,.68,.48),grass=(.92,.92,.80),landscape=(.62,.66,.58),
                    terrain_earth=(.78,.74,.68),terrain_path=(.80,.80,.82),terrain_rock=(.78,.78,.74),
                    stone=(.70,.70,.70),stonelight=(.84,.83,.80),stonedark=(.46,.46,.48),
                    plaster=(.78,.73,.64),wood=(.58,.50,.43),woodlight=(.74,.64,.54),
                    roof=(.42,.42,.47),rooflight=(.50,.50,.54),roofdark=(.30,.30,.34),water=(1,1,1),
                    iron=(.80,.82,.88),steel=(1.9,1.95,2.05),ore=(1,.47,.24),gold=(1,.66,.30),grassdry=(.86,.80,.62),slime=(.62,1,.42),
                    leaf=(.62,.78,.40),leaflight=(.85,1,.52),leafdark=(.42,.56,.32),cream=(1,.95,.80),blue=(.30,.42,.56),flower=(.60,.36,.36),
                    **{color:tint for color,(texture,tint) in gothic_village.MATERIALS.items() if texture})
PALETTE.update({color:tint for color,(texture,tint) in gothic_village.MATERIALS.items() if not texture})
TEXTURE_METRES=dict(gothic_village.METRES)


def texture_uri(color):
 return f'village/{TEXTURES[color]}.png'


def material_color(color):
 return TEXTURE_TINTS[color] if USE_TEXTURES and color in TEXTURE_TINTS else PALETTE[color]


class Mesh:
 def __init__(self,scenery_only=False):
  self.scenery_only=scenery_only
  self.parts = {}
  self.scenery = []

 def transform_positions(self,transform):
  """Rebuild face normals/UVs after a metric deformation, including tilted faces."""
  original=self.parts; self.parts={}
  for color,vertices in original.items():
   for index in range(0,len(vertices),3):
    face=vertices[index:index+3]
    self.triangle(*(transform(v[:3]) for v in face),color,
                  vertex_colors=[v[8:12] for v in face] if len(face[0])==12 else None)

 def label(self,name,examine,x,z,radius=.6,kind='prop',**extra):
  if kind=='prop' and name in ('Oak tree','Village well','Market stall','Barrel','Crate','Boundary wall','Quarry boulder','Trail sign'):
   extra.setdefault('blocksMovement',True)
  self.scenery.append({'id':5000+len(self.scenery),'kind':kind,'name':name,
                       'examine':examine,'x':x,'z':z,'radius':radius,**extra})

 def triangle(self,a,b,c,color,vertex_colors=None):
  if self.scenery_only:return
  u=[b[i]-a[i] for i in range(3)]; v=[c[i]-a[i] for i in range(3)]
  n=[u[1]*v[2]-u[2]*v[1],u[2]*v[0]-u[0]*v[2],u[0]*v[1]-u[1]*v[0]]
  length=math.sqrt(sum(x*x for x in n))
  if length<1e-8:return
  normal=tuple(x/length for x in n)
  # World-scale planar UVs keep a consistent texel size across material batches.
  dominant=max(range(3),key=lambda i:abs(normal[i]))
  scale=TEXTURE_METRES.get(TEXTURES.get(color),2)
  def uv(p):
   return ((p[2],-p[1]) if dominant==0 else (p[0],p[2]) if dominant==1 else (p[0],-p[1]))
  for i,p in enumerate((a,b,c)):
   vertex=(*p,*normal,*(v/scale for v in uv(p)))
   if vertex_colors is not None:vertex+=tuple(vertex_colors[i])
   self.parts.setdefault(color,[]).append(vertex)

 def quad(self,a,b,c,d,color,vertex_colors=None):
  self.triangle(a,b,c,color,vertex_colors=None if vertex_colors is None else vertex_colors[:3])
  self.triangle(a,c,d,color,vertex_colors=None if vertex_colors is None else [vertex_colors[i] for i in (0,2,3)])

 def ground(self,x0,z0,x1,z1,y,color):
  self.quad((x0,y,z0),(x0,y,z1),(x1,y,z1),(x1,y,z0),color)

 def box(self,c,s,color,open_y=False,bottom=True):
  p=[tuple(c[j]+s[j]*v[j]/2 for j in range(3)) for v in [(-1,-1,-1),(1,-1,-1),(1,1,-1),(-1,1,-1),(-1,-1,1),(1,-1,1),(1,1,1),(-1,1,1)]]
  faces=[(0,3,2,1),(4,5,6,7),(0,4,7,3),(1,2,6,5)]
  if not open_y:
   faces.append((3,7,6,2))
   if bottom:faces.append((0,1,5,4))
  for face in faces:
   self.quad(*(p[i] for i in face),color)

 def beam(self,a,b,radius,color,sides=6,end_radius=None):
  axis=[b[i]-a[i] for i in range(3)]; length=math.sqrt(sum(x*x for x in axis)); axis=[x/length for x in axis]
  ref=(0,0,1) if abs(axis[2])<.9 else (1,0,0)
  u=[axis[1]*ref[2]-axis[2]*ref[1],axis[2]*ref[0]-axis[0]*ref[2],axis[0]*ref[1]-axis[1]*ref[0]]
  ul=math.sqrt(sum(x*x for x in u)); u=[x/ul for x in u]
  v=[axis[1]*u[2]-axis[2]*u[1],axis[2]*u[0]-axis[0]*u[2],axis[0]*u[1]-axis[1]*u[0]]
  def point(p,r,i):
   t=i*math.tau/sides
   return tuple(p[j]+r*(u[j]*math.cos(t)+v[j]*math.sin(t)) for j in range(3))
  for i in range(sides):
   aa,ab=point(a,radius,i),point(a,radius,i+1)
   ba,bb=point(b,radius if end_radius is None else end_radius,i),point(b,radius if end_radius is None else end_radius,i+1)
   self.quad(aa,ab,bb,ba,color); self.triangle(a,ab,aa,color); self.triangle(b,ba,bb,color)

 def rock(self,c,s,color,sides=7,phase=0):
  """Irregular angular ring silhouette; also used for faceted leaf clusters."""
  points=[]
  for j,(y,r) in enumerate([(-.75,.50),(-.3,1),(.4,.86),(.87,.42)]):
   ring=[]
   for i in range(sides):
    t=math.tau*i/sides+phase+(j%2)*.17; variation=1+.09*math.sin(i*5+j*3+phase)
    ring.append((c[0]+s[0]*r*math.cos(t)*variation,c[1]+s[1]*y,c[2]+s[2]*r*math.sin(t)*variation))
   points.append(ring)
  for j in range(3):
   for i in range(sides):
    self.quad(points[j][i],points[j+1][i],points[j+1][(i+1)%sides],points[j][(i+1)%sides],color)
  for i in range(sides):
   self.triangle((c[0],c[1]-s[1]*.9,c[2]),points[0][i],points[0][(i+1)%sides],color)
   self.triangle((c[0],c[1]+s[1],c[2]),points[-1][(i+1)%sides],points[-1][i],color)

 def save(self,name):
  data=bytearray(); views=[]; accessors=[]; meshes=[]; mats=[]; images=[]; textures=[]
  for color,vertices in self.parts.items():
   colored=len(vertices[0])==12; stride=48 if colored else 32
   start=len(data)
   for vertex in vertices:data.extend(struct.pack('<12f' if colored else '<8f',*vertex))
   view=len(views); views.append({'buffer':0,'byteOffset':start,'byteLength':len(data)-start,'byteStride':stride,'target':34962})
   pos=len(accessors)
   accessors.extend([{'bufferView':view,'byteOffset':0,'componentType':5126,'count':len(vertices),'type':'VEC3','min':[min(v[i] for v in vertices) for i in range(3)],'max':[max(v[i] for v in vertices) for i in range(3)]},{'bufferView':view,'byteOffset':12,'componentType':5126,'count':len(vertices),'type':'VEC3'},{'bufferView':view,'byteOffset':24,'componentType':5126,'count':len(vertices),'type':'VEC2'}])
   attributes={'POSITION':pos,'NORMAL':pos+1,'TEXCOORD_0':pos+2}
   if colored:
    attributes['COLOR_0']=len(accessors)
    accessors.append({'bufferView':view,'byteOffset':32,'componentType':5126,'count':len(vertices),'type':'VEC4'})
   pbr={'baseColorFactor':[*material_color(color),1],'roughnessFactor':.93,'metallicFactor':0}
   if USE_TEXTURES and color in TEXTURES:
    uri='../'+texture_uri(color)
    if {'uri':uri} not in images:images.append({'uri':uri}); textures.append({'source':len(images)-1,'sampler':0})
    pbr['baseColorTexture']={'index':images.index({'uri':uri}),'texCoord':0}
   # The baker writes sibling .material assets by name. Namespace them so each
   # model has exclusive ownership even when the palette colors are shared.
   mats.append({'name':f'{name}_{color}','pbrMetallicRoughness':pbr,'doubleSided':False})
   if color.startswith('terrain_'):mats[-1]['alphaMode']='BLEND'
   meshes.append({'name':color,'primitives':[{'attributes':attributes,'material':len(mats)-1}]})
  folder=ASSETS/'models'; folder.mkdir(parents=True,exist_ok=True)
  (folder/f'{name}.bin').write_bytes(data)
  doc={'asset':{'version':'2.0','generator':'Oathmere original procedural art'},'buffers':[{'uri':f'{name}.bin','byteLength':len(data)}],'bufferViews':views,'accessors':accessors,'materials':mats,'meshes':meshes,'nodes':[{'mesh':i} for i in range(len(meshes))],'scenes':[{'nodes':list(range(len(meshes)))}],'scene':0}
  if images:doc.update({'images':images,'textures':textures,'samplers':[{'magFilter':9729,'minFilter':9987,'wrapS':10497,'wrapT':10497}]})
  (folder/f'{name}.gltf').write_text(json.dumps(doc,separators=(',',':'))+'\n',encoding='utf-8')
  return list(self.parts)


def mesh_entities(name,colors,parent=None):
 result=''
 for i,color in enumerate(colors):
  result+=f"\n[[entities]]\nname = '{name} {color}'\nposition = [0,0,0]\nscale = [1,1,1]\n"
  if color.startswith('terrain_'):result+='mesh_renderer = true\nmesh_renderer_cast_shadows = false\n'
  elif name=='WillowTree' and color.startswith('leaf'):result+='mesh_renderer = true\n'
  if parent is not None:result+=f'parent = {parent}\n'
  relief=USE_TEXTURES and TEXTURES.get(color) in TEXTURE_METRES
  roughness=1 if relief else .93
  result+=f"[entities.mesh]\nkind = 'model'\npath = 'project://assets/models/{name}.gltf'\nindex = {i}\n[entities.material]\nbase_color = [{','.join(str(v) for v in material_color(color))},1]\nroughness = {roughness}\nmetallic = 0\n"
  if name=='VillageFurnace' and color=='gold':result+='emissive = [2.2,0.65,0.14]\n'
  if name in ('Village','VillageDressing') and color=='ember':result+='emissive = [1.4,0.48,0.08]\n'
  if USE_TEXTURES and color in TEXTURES:result+=f"albedo = 'project://assets/{texture_uri(color)}'\n"
  if relief:
   base=f'project://assets/village/{TEXTURES[color]}'
   result+=f"normal = '{base}_normal.png'\nmetallic_roughness = '{base}_orm.png'\n"
  if color in gothic_village.MATERIALS:result+='vertex_color = true\n'
  if color in gothic_village.CUTOUTS:result+='alpha_mask = true\nalpha_cutoff = 0.4\nfoliage = true\n'
  if color in gothic_village.EMISSIVE:
   glow,image=gothic_village.EMISSIVE[color];result+=f'emissive = {json.dumps(glow)}\n'
   if image:result+=f"emissive_tex = 'project://assets/village/{image}.png'\n"
  if name=='Village' and (color.startswith('terrain_') or color in ('grass','landscape','water')):result+='vertex_color = true\n'
  if color.startswith('terrain_'):result+='alpha_blend = true\nreceive_shadows = true\n'
 return result


def prefab(name,mesh):
 colors=mesh.save(name); folder=ASSETS/'prefabs'; folder.mkdir(parents=True,exist_ok=True)
 (folder/f'{name}.prefab.toml').write_text("[scene]\nversion = 16\nkind = '3d'\nfeatures = ['meshes_3d','lighting_3d']\n[[entities]]\nname = '"+name+"'\nposition = [0,0,0]\n"+mesh_entities(name,colors,0),encoding='utf-8')


def barrel(m,x,z,y=0):
 m.label('Barrel','A weathered oak barrel, tightly bound with iron hoops.',x,z,.4)
 m.beam((x,y+.08,z),(x,y+.78,z),.34,'woodlight',10)
 for h in (.18,.65):m.beam((x,y+h-.045,z),(x,y+h+.045,z),.355,'iron',10)
 m.beam((x-.20,y+.79,z),(x+.20,y+.79,z),.025,'wood',4)


def crate(m,x,z,size=.72):
 m.label('Crate','A stout wooden shipping crate. It is firmly closed.',x,z,size*.75)
 m.box((x,size/2,z),(size,size,size),'woodlight',bottom=False)
 # Inset trim endpoints into the crate rather than sharing its outer cap planes.
 for dx in (-size*.43,size*.43):m.box((x+dx,size/2,z+size*.51),(.07,size-.04,.06),'wood')
 for y in (.07,size-.07):m.box((x,y,z+size*.51),(size-.04,.09,.06),'wood')
 m.beam((x-size*.4,.1,z+size*.56),(x+size*.4,size-.1,z+size*.56),.045,'wood',4)


def window(m,x,y,z,side=False):
 def box(a,b,c,w,h,d,color):
  m.box((x+c,y+b,z+a) if side else (x+a,y+b,z+c),(d,h,w) if side else (w,h,d),color)
 box(0,0,.045,1.03,1.12,.10,'wood'); box(0,0,.11,.80,.88,.06,'eye')
 box(0,0,.15,.69,.76,.03,'gold'); box(0,0,.18,.075,.92,.05,'wood')
 box(0,0,.18,.85,.07,.05,'wood'); box(0,-.57,.20,1.20,.13,.29,'stonelight')
 for dx in (-.65,.65):
  box(dx,0,.11,.24,1.01,.10,'woodlight')
  for yy in (-.28,.28):box(dx,yy,.18,.25,.06,.04,'wood')


def building(m,b,geometry=True):
 """Author one joined building locally, then rotate its doorway toward its lane."""
 local=Mesh(); local.scenery=list(m.scenery)
 n=len(local.scenery); source={**b,'minX':-3,'maxX':3,'minZ':-3,'maxZ':3}
 _building(local,source)
 turn={'north':0,'east':1,'south':2,'west':3}[b.get('facing','north')]
 cx=(b['minX']+b['maxX'])/2; cz=(b['minZ']+b['maxZ'])/2
 def rotate(x,z):return ((x,z),(z,-x),(-x,-z),(-z,x))[turn]
 for color,vertices in (local.parts.items() if geometry else ()):
  for v in vertices:
   x,z=rotate(v[0],v[2]); nx,nz=rotate(v[3],v[5])
   m.parts.setdefault(color,[]).append((x+cx,v[1],z+cz,nx,v[4],nz,*v[6:]))
 for record in local.scenery[n:]:
  x,z=rotate(record['x'],record['z']); record.update(x=x+cx,z=z+cz)
  if 'minX' in record:
   corners=[rotate(x,z) for x in (record['minX'],record['maxX']) for z in (record['minZ'],record['maxZ'])]
   record.update(minX=min(p[0] for p in corners)+cx,maxX=max(p[0] for p in corners)+cx,
                 minZ=min(p[1] for p in corners)+cz,maxZ=max(p[1] for p in corners)+cz)
  m.scenery.append(record)


def _building(m,b):
 x=(b['minX']+b['maxX'])/2; z=(b['minZ']+b['maxZ'])/2
 w=b['maxX']-b['minX']; d=b['maxZ']-b['minZ']
 m.label(b['name'],{301:"A weathered timber inn. The open doorway leads to tables, a hearth and Mara's bakery counter.",302:'A small lived-in cottage. Its open doorway leads to a bed, cupboard and writing table.',303:'A stone-and-timber village forge. The open doorway leads to the furnace, anvil and tool benches.'}[b['id']],x,z,id=b['id'],kind='building',minX=b['minX'],maxX=b['maxX'],minZ=b['minZ'],maxZ=b['maxZ'])
 h={301:3.6,302:2.85,303:3.15}[b['id']]; peak=h+1.65
 # Stack wall skins instead of drawing plaster behind a coplanar foundation.
 # Ground and pitched roof close the shell; no overlapping hidden floor/ceiling.
 m.box((x,(h+.46)/2,z),(w,h-.46,d),'plaster',open_y=True)
 m.box((x,.23,z),(w,.46,d),'stonedark',open_y=True)
 for xx in range(int(w)):
  for yy in range(2):m.box((b['minX']+xx+.5,.16+yy*.25,b['maxZ']+.025),(.94,.22,.13),'stone' if (xx+yy)%2 else 'stonelight')
 for dx in (-w/2+.12,0,w/2-.12):
  for zz in (-d/2-.02,d/2+.02):m.box((x+dx,h/2,z+zz),(.20,h,.15),'wood',bottom=False)
 for dy in (.60,h-.12):
  # Beam ends join inside corner posts, not in the perpendicular wall plane.
  m.box((x,dy,z+d/2+.06),(w-.24,.19,.17),'wood')
  # Side posts are centred 2 cm outside each wall; reach their centres so the
  # rail joins their volume while its end caps stay off the wall planes.
  m.box((x+w/2+.04,dy,z),(.15,.19,d+.04),'wood')
 for dz in (-1.25,1.25):m.box((x+w/2+.05,h/2,z+dz),(.15,h,.16),'wood',bottom=False)
 for dx in (-1.65,1.65):window(m,x+dx,1.75,z+d/2)
 for dz in (-1.7,1.7):window(m,x+w/2,1.7,z+dz,True)
 m.box((x,1.05,z+d/2+.09),(1.12,2.10,.16),'wood',bottom=False)
 for i in range(5):m.box((x-.42+i*.21,1.04,z+d/2+.19),(.185,1.93,.06),'woodlight')
 for yy in (.45,1.55):m.box((x-.23,yy,z+d/2+.24),(.54,.07,.05),'iron')
 m.rock((x+.32,1.05,z+d/2+.25),(.06,.07,.04),'gold',6)
 m.box((x,.10,z+d/2+.28),(1.45,.20,.55),'stonelight',bottom=False)
 # Small iron lantern, rather than a warm light with no physical source.
 lx=x+.85; lz=z+d/2+.22
 m.box((lx,1.85,lz),(.18,.25,.12),'ember')
 for yy in (1.67,2.03):m.box((lx,yy,lz),(.25,.08,.21),'iron')
 for xx in (-.105,.105):m.box((lx+xx,1.85,lz+.085),(.035,.32,.035),'iron')
 m.beam((lx,2.06,lz),(lx,2.18,z+d/2),.025,'iron',4)
 # A dark underlay closes the roof; individual tiles leave narrow mortar seams.
 half=w/2+.32; depth=d+.64; rows=4; columns=6
 for sign in (-1,1):
  underlay=[(x,peak,z-depth/2),(x,peak,z+depth/2),(x+sign*half,h,z+depth/2),(x+sign*half,h,z-depth/2)]
  if sign<0:underlay.reverse()
  m.quad(*underlay,'roofdark')
  for row in range(rows):
   t0=row/rows; t1=(row+1)/rows-.008
   for col in range(columns):
    z0=z-depth/2+col*depth/columns; z1=z-depth/2+(col+1)*depth/columns-.022
    x0=x+sign*half*t0; x1=x+sign*half*t1
    y0=peak-(peak-h)*t0+.025; y1=peak-(peak-h)*t1+.025
    p=[(x0,y0,z0),(x0,y0,z1),(x1,y1,z1),(x1,y1,z0)]
    if sign<0:p.reverse()
    m.quad(*p,('roof','roof','rooflight')[(col//3+row//2+b['id'])%3])
  for zz in (-depth/2,depth/2):m.beam((x+sign*half,h,z+zz),(x,peak,z+zz),.10,'wood',4)
 m.beam((x,peak+.03,z-depth/2-.04),(x,peak+.03,z+depth/2+.04),.13,'roofdark',6)
 for zz,front in ((z-d/2,False),(z+d/2,True)):
  p=[(x-w/2,h,zz),(x+w/2,h,zz),(x,peak-.05,zz)]
  if not front:p.reverse()
  m.triangle(*p,'cream'); m.box((x,(h+peak)/2,zz),(.15,peak-h,.17),'wood')
  m.box((x,h+.05,zz),(w-.24,.16,.18),'wood')
  for dx in (-1.5,1.5):m.beam((x+dx,h+.15,zz+.04),(x,peak-.15,zz+.04),.055,'wood',4)
 cx=x+1.65; cz=z-1.45
 m.box((cx,h+.65,cz),(.62,2.3,.67),'stone')
 for i in range(7):m.box((cx,h-.25+i*.32,cz),(.66,.045,.71),'stonedark')
 m.box((cx,h+1.84,cz),(.82,.18,.85),'stonelight'); m.box((cx,h+1.94,cz),(.48,.025,.50),'eye')
 if b['id']==301:
  m.beam((x+2.1,2.9,z+d/2),(x+2.1,2.9,z+d/2+.90),.075,'wood',4)
  m.box((x+2.1,2.40,z+d/2+.82),(.88,.75,.13),'wood')
  m.rock((x+2.1,2.40,z+d/2+.92),(.23,.22,.045),'ore',7)
  m.beam((x+2.10,2.60,z+d/2+.92),(x+2.10,2.72,z+d/2+.92),.11,'iron',6)
  barrel(m,x-2.15,z+d/2+.58)
 elif b['id']==303:
  crate(m,x+2.15,z+d/2+.58); barrel(m,x+2.20,z-2.7)
  m.quad((x-1.05,2.75,z+d/2),(x+1.05,2.75,z+d/2),(x+1.05,2.40,z+d/2+.95),(x-1.05,2.40,z+d/2+.95),'blue')
 else:
  m.box((x+1.8,.23,z+d/2+.45),(1.25,.38,.5),'woodlight')
  for dx in (-.4,0,.4):
   m.rock((x+1.8+dx,.55,z+d/2+.45),(.18,.26,.18),'leaf',5)
   m.rock((x+1.8+dx,.78,z+d/2+.45),(.13,.11,.13),'flower',5)


def willow():
 m=Mesh(); m.beam((0,0,0),(.12,2.10,.02),.25,'wood',7,end_radius=.18)
 m.beam((.12,2.1,.02),(-.10,3.50,.04),.18,'woodlight',6,end_radius=.08)
 for i in range(7):
  t=i*math.tau/7+.2; dx=math.cos(t); dz=math.sin(t)
  a=(.08,1.80+(i%3)*.25,.02); b=(dx*.9,3.20+(i%2)*.25,dz*.9); c=(dx*1.65,2.95+(i%3)*.16,dz*1.65)
  m.beam(a,b,.11,'woodlight',5,end_radius=.07); m.beam(b,c,.07,'wood',5,end_radius=.027)
  m.rock((dx*.85,3.30,dz*.85),(.92,.53,.85),'leaflight' if i%3==0 else 'leaf',6,phase=t)
  for j in range(3):
   ang=t+(j-1)*.25; xx=math.cos(ang)*(1.48+j*.12); zz=math.sin(ang)*(1.48+j*.12)
   top=3.15+(i%3)*.13; bottom=.90+(i*3+j)%5*.18
   m.beam((xx*.94,top,zz*.94),(xx,top-.65,zz),.23,'leaflight' if j==1 else 'leaf',5,end_radius=.27)
   m.beam((xx,top-.65,zz),(xx*.95,bottom,zz*.95),.27,'leaf' if j==1 else 'leafdark',5,end_radius=.035)
 for i in range(5):
  t=i*math.tau/5; m.beam((0,.18,0),(.48*math.cos(t),.03,.48*math.sin(t)),.10,'wood',5,end_radius=.035)
 m.transform_positions(lambda p:(p[0],p[1]*(5.5/3.83),p[2]))
 return m


def oak(m,x,z,scale=1,geometry=True):
 m.label('Oak tree','A broad-crowned oak. Chop it for logs; rested roots will grow again.',x,z,1.3*scale)
 if not geometry:return
 m.beam((x,0,z),(x,2.7*scale,z),.24*scale,'wood',6,end_radius=.16*scale)
 for i in range(4):
  t=i*math.tau/4+.4; dx=math.cos(t)*.9*scale; dz=math.sin(t)*.9*scale
  m.beam((x,1.6*scale,z),(x+dx,3*scale,z+dz),.12*scale,'wood',5,end_radius=.04*scale)
  m.rock((x+dx,3.1*scale,z+dz),(1.1*scale,1.05*scale,1.1*scale),'leaf' if i%2 else 'leaflight',7,phase=t)
 m.rock((x,4*scale,z),(1.3*scale,.95*scale,1.25*scale),'leaf',7)
 # The canonical obstacle reserves a root bed, not just the thin trunk.
 for i in range(7):
  t=i*math.tau/7+.3; radius=(.45 if i%2 else .55)*scale
  m.beam((x,.4*scale,z),(x+radius*math.cos(t),-.04,z+radius*math.sin(t)),.17*scale,'wood',5,end_radius=.05*scale)


def dressed(m,build,position,yaw=0):
 """Draw a detailed visual whose gameplay shape stays with the plain mesh."""
 if m.scenery_only:return
 visual=Mesh();build(visual);gothic_village.merge(m,visual,yaw,position)


def pond(m,p):
 x0,x1,z0,z1=(p[k] for k in ('minX','maxX','minZ','maxZ'))
 m.label(p['name'],'Still blue-green water, edged with reeds and drooping willows. Too deep to walk through.',(x0+x1)/2,(z0+z1)/2,id=p['id'],kind='water',minX=x0,maxX=x1,minZ=z0,maxZ=z1)
 # Broad cool reflections vary across the same two triangles; no extra surface,
 # geometry or collision changes are needed to give the mere some depth.
 points=((x0,-.075,z0),(x0,-.075,z1),(x1,-.075,z1),(x1,-.075,z0))
 m.quad(*points,'water',vertex_colors=[(.72,.84,.88,1),(.84,.94,1,1),(.96,1,.96,1),(.80,.90,.90,1)])
 if not m.scenery_only:gothic_village.shore(m,p,(x0+x1)/2)
 for x,z in [(x0+.25,z0+1),(x0+.25,z0+4),(x0+.7,z1-.3),(x0+4,z1-.3),
             (x1-2,z1-.3),(x1-.25,z1-2),(x1-.25,z0+2),(x0+4,z0+.25),(x1-2,z0+.25)]:
  m.label('Reeds','Brown seed heads sway above the damp bank.',x,z,.4)
  dressed(m,lambda visual:gothic_village.reeds(visual,round(x*10)),(x,-.05,z))
 for x,z in [(x0-.25,z0+3),(x0+.3,z1+.25),(x1-.2,z1+.2),(x1+.25,z1-2),(x0+3,z0-.2)]:
  m.rock((x,.17,z),(.45,.27,.36),'stone',6,phase=x); m.label('Bank stone','A smooth gray stone at the water edge.',x,z,.5)
 # Decorative ruined jetty. It provides no walkable bridge or fishing action.
 jetty=(x0+x1)/2
 m.label('Old jetty','A few weathered planks over deep water. It is unsafe to walk on; there is no fishing spot here.',jetty,z1-.3,kind='prop',minX=jetty-.75,maxX=jetty+.75,minZ=z1-1,maxZ=z1+.45)
 for j in range(6):m.box((jetty,.13,z1-.85+j*.24),(1.45,.12,.21),'woodlight' if j%2 else 'wood')
 for xx in (jetty-.65,jetty+.65):
  for zz in (z1-.9,z1+.3):m.beam((xx,-.2,zz),(xx,.55,zz),.075,'wood',6)


def well(m,x,z,geometry=True):
 m.label('Village well','A stone well with a timber roof and a hanging rope. Cool water glints far below.',x,z,1.2)
 if not geometry:
  dressed(m,gothic_village.well,(x,0,z));return
 for row in range(3):
  for i in range(10):
   t=(i+row*.5)*math.tau/10
   m.rock((x+.69*math.cos(t),.15+row*.22,z+.69*math.sin(t)),(.27,.17,.27),'stone' if (i+row)%3 else 'stonelight',5,phase=t)
 well_water=Mesh(); well_water.beam((x,.09,z),(x,.13,z),.56,'water',12)
 m.parts.setdefault('water',[]).extend(v+(.88,.95,.96,1) for v in well_water.parts['water'])
 for dx in (-.95,.95):m.beam((x+dx,0,z),(x+dx,2.5,z),.09,'wood',6)
 m.beam((x-.99,1.9,z),(x+.99,1.9,z),.085,'woodlight',8); m.beam((x,1.4,z),(x,1.9,z),.022,'cream',5)
 for sign in (-1,1):
  p=[(x,2.8,z-.65),(x,2.8,z+.65),(x+sign*1.2,2.35,z+.65),(x+sign*1.2,2.35,z-.65)]
  if sign<0:p.reverse()
  m.quad(*p,'roof')


def rectangle_distance(x,z,rect):
 x0,z0,x1,z1=(rect[k] for k in ('minX','minZ','maxX','maxZ'))
 dx=max(x0-x,0,x-x1); dz=max(z0-z,0,z-z1)
 return math.hypot(dx,dz) if dx or dz else -min(x-x0,x1-x,z-z0,z1-z)


def path_distance(x,z,path):
 if 'points' not in path:return rectangle_distance(x,z,path)
 distance=math.inf
 for (ax,az),(bx,bz) in zip(path['points'],path['points'][1:]):
  dx,dz=bx-ax,bz-az;length2=dx*dx+dz*dz
  t=max(0,min(1,((x-ax)*dx+(z-az)*dz)/length2)) if length2 else 0
  distance=min(distance,math.hypot(x-ax-t*dx,z-az-t*dz))
 return distance-path['width']/2


def ground_cover(x,z,world):
 margin=max(abs(x)-40,abs(z)-40,0)
 historic=smoothstep(margin/8)*max((p['strength']*(1-smoothstep(math.hypot(x-p['x'],z-p['z'])/p['radius'])) for p in world.get('groundCover',[])),default=0)
 _,wear,rock=surface_composition(x,z,world)
 # The built-in grass surface reads this same field, so worn approaches do not
 # grow full-density blades through the newly exposed earth and quarry stone.
 return max(historic,wear,rock*.8)


def grass_tint(x,z):
 lush=.5+.30*math.sin(x*.10+z*.067)+.20*math.sin(x*.22-z*.14)
 dry=.5+.5*math.sin(x*.06-z*.08+.8)
 # Low-frequency warm/damp patches read from the orbit camera without a noisy
 # checkerboard. Identical analytic samples keep every duplicate edge seamless.
 return (.76+.20*lush+.08*dry,.82+.18*lush,.73+.15*lush+.10*dry,1)


def surface_composition(x,z,world):
 """Broad authored wear fields; no geometry, collision or terrain-height change."""
 def patch(cx,cz,rx,rz):return 1-smoothstep(math.hypot((x-cx)/rx,(z-cz)/rz))
 quarry=max(patch(80,-78,29,27),patch(88,8,24,20))
 watch=patch(-9,-85,15,16)
 arena=patch(29,-29,9,9)
 work=max(patch(8.5,10.5,4,3),patch(12,-9,4,4),patch(-23,44,4,4),patch(-78,23,4,4))
 return max(quarry,watch*.55),max(arena*.82,work*.65,watch*.38),quarry*.78


def smoothstep(value):
 t=max(0,min(1,value)); return t*t*(3-2*t)


def terrain_height(x,z,world):
 """Analytic terrain samples. Gameplay samples the triangles between these."""
 terrain=world.get('terrain',{}); flat=terrain.get('flatBounds',dict(minX=-40,maxX=40,minZ=-40,maxZ=40))
 margin=max(flat['minX']-x,x-flat['maxX'],flat['minZ']-z,z-flat['maxZ'],0)
 height=0
 for hill in terrain.get('hills',[]):
  r2=((x-hill['x'])**2+(z-hill['z'])**2)/hill['radius']**2
  if r2<1:height+=hill['height']*(1-r2)**3
 height*=smoothstep(margin/16)
 for water in world.get('water',[]):height*=smoothstep(rectangle_distance(x,z,water)/24)
 if not terrain.get('pads'):return height+village_relief.height(x,z,world)
 shore=max(0,min((rectangle_distance(x,z,water) for water in world.get('water',[])),default=math.inf))
 # Normalize overlapping aprons so another home cannot repaint a flat core.
 # Bound shore height by distance; a short multiplicative fade creates cliffs.
 total=1;weighted=height;flat_mask=smoothstep(margin/8)
 for pad in terrain.get('pads',[]):
  rect=dict(minX=pad['x']-pad['width']/2,maxX=pad['x']+pad['width']/2,minZ=pad['z']-pad['depth']/2,maxZ=pad['z']+pad['depth']/2)
  blend=1-smoothstep(max(0,rectangle_distance(x,z,rect))/pad['feather'])
  if blend==1:return min(pad['height']*flat_mask,shore*.45)
  weight=blend/(1-blend)
  total+=weight;weighted+=weight*pad['height']*flat_mask
 height=min(weighted/total,shore*.45)
 return height+village_relief.height(x,z,world)


def terrain_axes(world):
 """One global nonuniform grid prevents T-junctions at detail transitions."""
 bounds=world['bounds'];flat=world.get('terrain',{}).get('flatBounds',dict(minX=-40,maxX=40,minZ=-40,maxZ=40))
 def axis(name):
  low,high=bounds['min'+name],bounds['max'+name]
  detail_low,detail_high=max(low,flat['min'+name]),min(high,flat['max'+name])
  values={low,high}
  values.update(i*2 for i in range(math.ceil(low/2),math.floor(high/2)+1))
  if detail_low<=detail_high:values.update(i/2 for i in range(math.ceil(detail_low*2),math.floor(detail_high*2)+1))
  for value in (flat['min'+name],flat['max'+name]):
   if low<=value<=high:values.add(value)
  for water in world.get('water',[]):
   for value in (water['min'+name],water['max'+name]):
    if low<=value<=high:values.add(value)
  for pad in world.get('terrain',{}).get('pads',[]):
   half=pad['width' if name=='X' else 'depth']/2
   for distance in (3,half,half+pad['feather']):
    for value in (pad['x' if name=='X' else 'z']-distance,pad['x' if name=='X' else 'z']+distance):
     if low<=value<=high:values.add(value)
  return sorted(values)
 return axis('X'),axis('Z')


def prepare_terrain(world):
 """Refresh exact vertex samples; runtime and exported mesh share this payload."""
 xs,zs=terrain_axes(world);terrain=world.setdefault('terrain',{})
 terrain.update(xs=xs,zs=zs,heights=[round(terrain_height(x,z,world),6) for z in zs for x in xs])


def triangulated_ground_height(x,z,world,axes=None):
 """Height on the actual (0,1,2)/(0,2,3) grass triangles, not bilinear."""
 terrain=world.get('terrain',{});stored=all(key in terrain for key in ('xs','zs','heights'))
 xs,zs=(terrain['xs'],terrain['zs']) if axes is None and stored else terrain_axes(world) if axes is None else axes
 x=max(xs[0],min(xs[-1],x));z=max(zs[0],min(zs[-1],z))
 ix=max(0,min(len(xs)-2,bisect.bisect_right(xs,x)-1));iz=max(0,min(len(zs)-2,bisect.bisect_right(zs,z)-1))
 x0,x1=xs[ix:ix+2];z0,z1=zs[iz:iz+2];u=(x-x0)/(x1-x0);v=(z-z0)/(z1-z0)
 if stored and terrain['xs']==xs and terrain['zs']==zs:
  grid=terrain['heights'];nx=len(xs);h0,h1,h2,h3=(grid[j*nx+i] for i,j in ((ix,iz),(ix,iz+1),(ix+1,iz+1),(ix+1,iz)))
 else:h0,h1,h2,h3=(round(terrain_height(a,b,world),6) for a,b in ((x0,z0),(x0,z1),(x1,z1),(x1,z0)))
 return h0+(h2-h1)*u+(h1-h0)*v if v>=u else h0+(h3-h0)*u+(h2-h3)*v


def terrain(m,world):
 """Shared world-space fields: smooth RGB, paving/rock -> earth -> opaque grass.

 Alpha interpolates over a half-metre lattice; all duplicates use identical field
 samples. Separate 12/24/36 mm elevations prevent z-fighting without moving gameplay.
 Every overlay has opaque land below it and never casts an alpha-shaped shadow.
 """
 b=world['bounds']; waters=world.get('water',[]);xs,zs=terrain_axes(world)
 data=world.get('terrain',{});stored=data.get('xs')==xs and data.get('zs')==zs and len(data.get('heights',[]))==len(xs)*len(zs)
 heights={(x,z):data['heights'][iz*len(xs)+ix] if stored else round(terrain_height(x,z,world),6) for ix,x in enumerate(xs) for iz,z in enumerate(zs)}
 def fade(low,high,value):
  t=max(0,min(1,(value-low)/(high-low)))
  return 1-t*t*(3-2*t)
 def sample(x,z):
  # Analytic fields, rather than per-cell RNG, agree on every shared border.
  grass=grass_tint(x,z)
  biome=world_biomes.sample(world,x,z,heights[(x,z)]);tint=biome['terrainTint']
  dry,work,exposed=surface_composition(x,z,world)
  grass=tuple(grass[i]*(1+dry*(.14,-.04,-.14)[i])*tint[i] for i in range(3))+(1,)
  edge=.10*math.sin(x*.51+z*.37)+.06*math.sin(z*.7-x*.23)
  distance=min((path_distance(x,z,rect) for rect in world['paths']),default=math.inf)+edge
  stone_distance=min((path_distance(x,z,rect) for rect in world['paths'] if rect['surface']=='stone'),default=math.inf)+edge
  shore=min((rectangle_distance(x,z,water) for water in waters),default=math.inf)
  earth=max(fade(.05,.60,distance),fade(.05,.60,shore),ground_cover(x,z,world),work,exposed*.8)
  stone=fade(-.4,.65,stone_distance)
  damp=fade(.15,3.3,shore)
  mottling=.5+.30*math.sin(x*.19+z*.11)+.20*math.sin(z*.24-x*.13)
  soil=.85+.15*mottling
  paving=.88+.12*mottling
  earth_rgb=[soil*(1-factor*damp)*(.75+.25*tint[i]) for i,factor in enumerate((.28,.25,.20))]
  rock_rgb=[value*(.8+.2*tint[i]) for i,value in enumerate((.91,.94,.87))]
  return grass,(*earth_rgb,earth),(paving,paving*.98,paving*.94,stone),(*rock_rgb,exposed)
 samples={(x,z):sample(x,z) for x in xs for z in zs}
 for x,x1 in zip(xs,xs[1:]):
  for z,z1 in zip(zs,zs[1:]):
   # Pond boundaries are grid axes, so no land triangle can straddle water.
   if any(w['minX']<=(x+x1)/2<w['maxX'] and w['minZ']<=(z+z1)/2<w['maxZ'] for w in waters):continue
   corners=((x,z),(x,z1),(x1,z1),(x1,z))
   for layer,(color,y) in enumerate((('grass',0),('terrain_earth',.012),('terrain_path',.024),('terrain_rock',.036))):
    for indices in ((0,1,2),(0,2,3)):
     keys=[corners[i] for i in indices]; rgba=[samples[key][layer] for key in keys]
     if max(v[3] for v in rgba)==0:continue
     m.triangle(*[(a,heights[(a,c)]+y,c) for a,c in keys],color,vertex_colors=rgba)


def landscape_height(x,z,world=None):
 b=(world or {}).get('bounds',dict(minX=-40,maxX=40,minZ=-40,maxZ=40));cx=(b['minX']+b['maxX'])/2;cz=(b['minZ']+b['maxZ'])/2
 margin=max(b['minX']-x,x-b['maxX'],b['minZ']-z,z-b['maxZ'],0)
 edge_height=triangulated_ground_height(max(b['minX'],min(b['maxX'],x)),max(b['minZ'],min(b['maxZ'],z)),world) if world else 0
 if margin==0:return triangulated_ground_height(x,z,world) if world else 0
 hills=((b['minX']-60,cz,24,38),(b['minX']-45,b['minZ']-50,28,45),(cx-10,b['minZ']-90,32,48),
        (b['maxX']+50,b['minZ']-50,25,43),(b['maxX']+85,cz+15,34,44),(b['maxX']+40,b['maxZ']+75,29,45),(cx-45,b['maxZ']+80,24,42))
 fade=smoothstep(margin/24)
 return edge_height*(1-fade)+.32*fade*sum(h*math.exp(-((x-hx)**2+(z-hz)**2)/(2*r*r)) for hx,hz,h,r in hills)


def landscape(m,world):
 """A continuous far field surrounds the walkable map, never a floating slab."""
 b=world['bounds']; edge=world['landscapeBounds']
 detail_xs,detail_zs=terrain_axes(world)
 def axis(name,detail):
  low,high=edge['min'+name],edge['max'+name]
  return sorted({low,high,*detail,*(i*8 for i in range(math.ceil(low/8),math.floor(high/8)+1))})
 xs,zs=axis('X',detail_xs),axis('Z',detail_zs)
 for x,x1 in zip(xs,xs[1:]):
  for z,z1 in zip(zs,zs[1:]):
   if b['minX']<=x<b['maxX'] and b['minZ']<=z<b['maxZ']:continue
   corners=((x,z),(x,z1),(x1,z1),(x1,z))
   for indices in ((0,1,2),(0,2,3)):
    points=[corners[i] for i in indices]
    m.triangle(*[(a,landscape_height(a,c,world),c) for a,c in points],'landscape',
               vertex_colors=[grass_tint(a,c) for a,c in points])


def boundary_wall(m,x0,z0,x1,z1,name='Boundary wall'):
 length=math.hypot(x1-x0,z1-z0); count=max(1,round(length/2))
 dx=(x1-x0)/count; dz=(z1-z0)/count
 m.label(name,'Low dry-stone walls frame the old lanes and the fields beyond.',(x0+x1)/2,(z0+z1)/2,
         kind='prop',minX=min(x0,x1)-.5,maxX=max(x0,x1)+.5,minZ=min(z0,z1)-.5,maxZ=max(z0,z1)+.5,blocksMovement=True)
 # A recessed core is visible only through narrow joints. Staggered broad blocks
 # and subdued capstones break up the former long, bright slab without rubble.
 m.box(((x0+x1)/2,.38,(z0+z1)/2),(length if dx else .43,.76,length if dz else .43),'stonedark')
 # Broad, low rubble footings explain the existing one-metre obstacle width.
 for i in range(count*2):
  t=(i+.5)/(count*2); x=x0+(x1-x0)*t; z=z0+(z1-z0)*t
  m.rock((x,.09,z),(.30 if dx else .45,.13,.30 if dz else .45),'stonedark',6,phase=i*.7)
 blocks=max(1,math.ceil(length/1.05)); pitch=length/blocks
 for course in range(2):
  cuts=sorted({0,length,*[min(length,max(0,(i+.5*course)*pitch)) for i in range(blocks+1)]})
  for i,(start,end) in enumerate(zip(cuts,cuts[1:])):
   span=end-start-.035
   if span<=0:continue
   t=(start+end)/(2*length);x=x0+(x1-x0)*t;z=z0+(z1-z0)*t
   m.box((x,.185+course*.375,z),(span if dx else .55,.35,span if dz else .55),'stone')
 for i in range(blocks):
  t=(i+.5)/blocks;x=x0+(x1-x0)*t;z=z0+(z1-z0)*t
  m.box((x,.80,z),(pitch-.025 if dx else .65,.10,pitch-.025 if dz else .65),'stonelight' if i%4==1 else 'stone')


def trail_sign(m,x,z,text):
 m.label('Trail sign',text,x,z,.3)
 m.box((x,.70,z),(.10,1.4,.10),'wood')
 m.box((x,1.25,z),(.85,.32,.12),'woodlight')


def village(world,scenery_only=False):
 m=Mesh(scenery_only); rng=random.Random(73019); water=world['water'][0]; b=world['bounds']
 flat=world.get('terrain',{}).get('flatBounds',dict(minX=-40,maxX=40,minZ=-40,maxZ=40))
 m.label('Willowmere meadow','A market green, old lanes and quiet willow banks beneath an open summer sky.',0,0,kind='ground',**flat)
 if not scenery_only:terrain(m,world); landscape(m,world)
 for house in world['buildings']:
  if house['id']<310:building(m,house,geometry=False)
 # Historical prop records retain IDs and positions when shells become prefabs.
 for name,x,z in (('Barrel',-8.42,-.85),('Crate',8.42,-.85),('Barrel',14.7,-.8)):
  prop=Mesh(scenery_only)
  if name=='Barrel':barrel(prop,x,z)
  else:crate(prop,x,z)
  for color,vertices in prop.parts.items():m.parts.setdefault(color,[]).extend(vertices)
 pond(m,water); well(m,-2.5,.5,geometry=False)
 # Low moss lives on the damp inner lip; no new collision/interaction records.
 for i in range(12):
  x=water['minX']+.7+i*.88; z=water['maxZ']-.20-.08*math.sin(i*1.7)
  m.rock((x,.025,z),(.31,.055,.16),'moss',6,phase=i*.7)
 # An open-sided market stall leaves the centre and each doorway readable.
 m.label('Market stall','Vegetables and sacks wait beneath a canvas shade. Trading is not open yet.',4,.5,1.35,
         minX=3,maxX=5,minZ=0,maxZ=1)
 dressed(m,lambda visual:gothic_village.stall(visual,4),(4,0,.5))
 barrel(m,5.8,1.2); crate(m,5.8,2.2,.65)
 # Short walls frame an arrival gate and the cottages without sealing the lanes.
 for line in village_relief.BOUNDARY_WALLS:boundary_wall(m,*line)
 for x,z,text in village_relief.TRAIL_SIGNS:trail_sign(m,x,z,text)
 # Deliberate groves and quarry rocks separate uses; none stand across a road.
 for x,z,s in [(-7,-18,1),(-12,-23,1.25),(10,-23,1.1),(-22,-10,1.15),(-27,-3,1),
               (-32,7,1.15),(-31,25,1.2),(-20,29,1.05),(-9,29,1.15),(10,24,1.1),
               (11,31,1.3),(32,27,1.1),(34,3,1.15),(31,-9,1),(32,-23,1.2),
               (18,-26,1.1),(-34,-28,1.3),(35,35,1.2),(-35,35,1.2),(-35,-35,1.1)]:oak(m,x,z,s,geometry=False)
 for x,z,s in village_relief.QUARRY_BOULDERS:
  m.rock((x,.5*s,z),(s,.85*s,.85*s),'stonedark',6,phase=x)
  m.label('Quarry boulder','Pale weathered stone surrounds the exposed copper veins.',x,z,s*.95)
 # Quiet meadow clusters avoid dense, repeating grass-blade noise.
 for i in range(35):
  x=rng.uniform(-36,36); z=rng.uniform(-34,34)
  if min(path_distance(x,z,p) for p in world['paths'])<2:continue
  if rectangle_distance(x,z,water)<2 or any(rectangle_distance(x,z,h)<2 for h in world['buildings']):continue
  dressed(m,lambda visual:gothic_village.reeds(visual,i,.34,3),(x,triangulated_ground_height(x,z,world)-.05,z))
 if __package__:
  from .house_interiors import furniture_records
 else:
  try:
   from house_interiors import furniture_records
  except ModuleNotFoundError as error:
   if error.name!='house_interiors':raise
   from tools.house_interiors import furniture_records
 m.scenery.extend(furniture_records())
 # Append new records only after the entire historical scenery/furniture list.
 # Never renumber saved IDs by inserting an extra pond before the old village.
 if any(b[key]!=flat[key] for key in flat):
  m.label('Outer countryside','Rolling paths connect Willowmere to the surrounding countryside.',0,0,kind='ground',**{key:b[key] for key in flat})
 for water in world['water'][1:]:
  extra=Mesh(scenery_only);pond(extra,water)
  for color,vertices in extra.parts.items():m.parts.setdefault(color,[]).extend(vertices)
  for record in extra.scenery:
   record=dict(record)
   if record['kind']!='water':record['id']=5000+len(m.scenery)
   m.scenery.append(record)
 if __package__:from .tree_interactions import picking
 else:
  try:from tree_interactions import picking
  except ModuleNotFoundError as error:
   if error.name!='tree_interactions':raise
   from tools.tree_interactions import picking
 for prop in world.get('dressing',[]):
  m.label(prop['name'],prop.get('description','A mature woodland tree. Chop it for logs.' if prop['kind']=='tree' else 'Weather and lichen have softened this ancient stone.'),prop['x'],prop['z'],prop['radius'],id=prop['id'],blocksMovement=True,**picking(prop))
 # New room labels and furniture are appended after every historical scenery
 # record; inserting them above would renumber old automatic 5000-series IDs.
 for house in world['buildings']:
  if house['id']>=310:
   cx=(house['minX']+house['maxX'])/2;cz=(house['minZ']+house['maxZ'])/2
   m.label(house['name'],house.get('description','A lived-in home on the same open map.'),cx,cz,kind='building',id=house['id'],
           minX=house['minX'],maxX=house['maxX'],minZ=house['minZ'],maxZ=house['maxZ'],livedWorld=True)
 m.scenery.extend(record for record in furniture_records(world) if record['id']>=7400)
 for clue in world.get('storyClues',[]):
  extra=Mesh(scenery_only);trail_sign(extra,0,0,clue['text']);x=clue['x'];z=clue['z'];y=triangulated_ground_height(x,z,world)
  extra.transform_positions(lambda p:(p[0]+x,p[1]+y,p[2]+z))
  for color,vertices in extra.parts.items():m.parts.setdefault(color,[]).extend(vertices)
  m.label(clue['name'],clue['text'],x,z,clue.get('radius',.3),id=clue['id'],blocksMovement=clue.get('blocksMovement',False),livedWorld=True)
 for garden in world.get('gardens',[]):
  x0,x1,z0,z1=(garden[k] for k in ('minX','maxX','minZ','maxZ'))
  nx=max(1,math.ceil((x1-x0)/.4));nz=max(1,math.ceil((z1-z0)/.4))
  for ix in range(nx):
   for iz in range(nz):
    corners=[(x0+(ix+dx)*(x1-x0)/nx,z0+(iz+dz)*(z1-z0)/nz) for dx,dz in ((0,0),(0,1),(1,1),(1,0))]
    m.quad(*[(x,triangulated_ground_height(x,z,world)+.065,z) for x,z in corners],'soil')
  corners=[(x0,z0),(x1,z0),(x1,z1),(x0,z1)]
  for a,b in zip(corners,corners[1:]+corners[:1]):m.beam((a[0],triangulated_ground_height(*a,world)+.12,a[1]),(b[0],triangulated_ground_height(*b,world)+.12,b[1]),.045,'wood',6)
  for ix in range(6):
   for iz in range(3):
    x=x0+.35+ix*(x1-x0-.7)/5;z=z0+.35+iz*(z1-z0-.7)/2;y=triangulated_ground_height(x,z,world)
    m.rock((x,y+.18,z),(.13,.16,.13),'leaf' if ix%2 else 'leaflight',5)
  m.label(garden['name'],garden['description'],garden['x'],garden['z'],math.hypot(x1-x0,z1-z0)/2,id=garden['id'],minX=x0,maxX=x1,minZ=z0,maxZ=z1,blocksMovement=garden.get('blocksMovement',True),livedWorld=True)
 for area in world.get('densityAreas',[]):
  m.label(area['name'],area['description'],area['x'],area['z'],area['radius'],id=area['id'],kind='ground',blocksMovement=False)
 for prop in world.get('compositionProps',[]):
  m.label(prop['name'],prop['description'],prop['x'],prop['z'],prop['radius'],id=prop['id'],
          blocksMovement=prop['blocksMovement'],composition=True,**picking(prop))
 for plant in world.get('densityFoliage',[]):
  dry=plant.get('assetVendor')=='kenney'
  m.label(plant['name'],'Low leaves and brush shelter the woodland floor.' if dry else 'Reeds and low leaves grow on the wet bank.',plant['x'],plant['z'],max(.25,min(.7,plant['scale']*.2)),id=plant['id'],blocksMovement=False,**picking(plant))
 if __package__:from .tree_interactions import shore_records
 else:
  try:from tree_interactions import shore_records
  except ModuleNotFoundError as error:
   if error.name!='tree_interactions':raise
   from tools.tree_interactions import shore_records
 for plant in shore_records(world):
  m.label(plant['name'],plant['examine'],plant['x'],plant['z'],plant['radius'],id=plant['id'],blocksMovement=False,
          **{key:value for key,value in plant.items() if key.startswith('pick')})
 # Legacy meadow leaves/flowers are composite clumps, each with its own stable
 # examine identity, appended here so historical automatic IDs never move.
 meadow_rng=random.Random(73019)
 for i in range(35):
  x=meadow_rng.uniform(-36,36);z=meadow_rng.uniform(-34,34)
  if min(path_distance(x,z,p) for p in world['paths'])<2:continue
  if rectangle_distance(x,z,water)<2 or any(rectangle_distance(x,z,b)<2 for b in world['buildings']):continue
  m.label('Meadow flowers' if i%3==0 else 'Meadow plants','Low leaves and small wildflowers grow between the village lanes.',x,z,.4,id=90000+i,blocksMovement=False,pickHeight=.3)
 m.scenery.extend(dict(p) for p in world.get('worldLandmarks',[]))
 if any(s['id']==605 for s in world.get('stations',[])):
  if __package__:from .progression import station_records
  else:
   try:from progression import station_records
   except ModuleNotFoundError as error:
    if error.name!='progression':raise
    from tools.progression import station_records
  m.scenery.extend(station_records())
 m.scenery.extend(dict(p) for p in world.get('villageProps',[]))
 m.scenery.extend(dict(p) for p in world.get('villageTrees',[]))
 if __package__:from .interaction_bounds import apply as apply_pick_bounds
 else:
  try:from interaction_bounds import apply as apply_pick_bounds
  except ModuleNotFoundError as error:
   if error.name!='interaction_bounds':raise
   from tools.interaction_bounds import apply as apply_pick_bounds
 apply_pick_bounds(world,m.scenery)
 return m


def person(guide=False):
 m=Mesh(); cloth='gold' if guide else 'blue'
 for sign in (-1,1):
  x=sign*.12; m.beam((x,.12,0),(x,.82,0),.105,'stonedark',5,end_radius=.11)
  m.box((x,.105,.055),(.22,.21,.36),'wood')
 m.beam((0,.79,0),(0,1.32,0),.245,cloth,6,end_radius=.27)
 m.beam((0,.81,0),(0,.88,0),.252,'wood',6); m.box((0,.85,.239),(.11,.10,.04),'gold')
 m.beam((0,1.30,0),(0,1.41,0),.075,'skin',6)
 m.rock((0,1.60,0),(.19,.235,.18),'skin',7); m.rock((0,1.75,-.035),(.194,.14,.17),'wood',7)
 for sign in (-1,1):
  m.beam((sign*.24,1.28,0),(sign*.34,.99,.015),.09,cloth,5,end_radius=.075)
  m.beam((sign*.34,.99,.015),(sign*.35,.78,.04),.069,'skin',5,end_radius=.055)
  m.rock((sign*.35,.75,.04),(.065,.08,.065),'skin',5)
  m.box((sign*.072,1.65,.166),(.038,.036,.025),'eye')
 m.beam((-.20,1.33,.15),(.20,.86,.21),.030,'woodlight',4)
 m.box((.27,.85,-.01),(.18,.28,.23),'woodlight')
 if guide:
  m.beam((-.47,0,.03),(-.47,1.64,.03),.030,'woodlight',6)
  m.rock((-.47,1.69,.03),(.09,.10,.09),'gold',6); m.box((0,1.22,-.19),(.39,.52,.12),'cream')
 else:m.box((0,1.13,-.24),(.36,.43,.18),'woodlight')
 return m


def validate_accessor(doc,blob,index):
 """Check authored dense layouts using cgltf component widths and element sizes."""
 accessor=doc['accessors'][index];view=doc['bufferViews'][accessor['bufferView']]
 component=accessor['componentType'];shape=accessor['type']
 # Match the shipped static geometry, float animation/inverse binds and ushort
 # JOINTS read by MeshProcessor through cgltf_accessor_read_float/read_uint.
 assert (component==5126 and shape in ('SCALAR','VEC2','VEC3','VEC4','MAT4')) or (component==5125 and shape=='SCALAR') or (component==5123 and shape in ('SCALAR','VEC4'))
 components={'SCALAR':1,'VEC2':2,'VEC3':3,'VEC4':4,'MAT4':16}[shape]
 code,size={5126:('f',4),5125:('I',4),5123:('H',2)}[component]
 element=components*size;stride=view.get('byteStride',element);offset=accessor.get('byteOffset',0);start=view.get('byteOffset',0);count=accessor['count']
 assert view['buffer']==0 and start>=0 and view['byteLength']>=0 and start+view['byteLength']<=len(blob)
 assert count>0 and offset>=0 and stride>=element and stride%size==0 and offset%size==0
 assert offset+(count-1)*stride+element<=view['byteLength']
 values=[struct.unpack_from('<'+str(components)+code,blob,start+offset+i*stride) for i in range(count)]
 assert all(math.isfinite(v) for row in values for v in row)
 for bound,reduce in (('min',min),('max',max)):
  if bound in accessor:
   assert len(accessor[bound])==components and all(math.isfinite(v) for v in accessor[bound])
   assert all(abs(reduce(row[axis] for row in values)-accessor[bound][axis])<1e-4 for axis in range(components))
 for mesh in doc['meshes']:
  for primitive in mesh['primitives']:
   if primitive.get('indices')==index:
    assert shape=='SCALAR' and component in (5123,5125)
    limit=doc['accessors'][primitive['attributes']['POSITION']]['count']
    assert all(row[0]<limit for row in values)
 return values


def validate_primitive_uv(doc,primitive):
 material=doc['materials'][primitive['material']];pbr=material.get('pbrMetallicRoughness',{})
 textured=any(key in owner for owner,keys in ((pbr,('baseColorTexture','metallicRoughnessTexture')),(material,('normalTexture','occlusionTexture','emissiveTexture'))) for key in keys)
 uv=primitive['attributes'].get('TEXCOORD_0')
 assert uv is not None or not textured,'Textured primitive requires UV coordinates'
 if uv is not None:
  accessor=doc['accessors'][uv]
  assert accessor['type']=='VEC2' and accessor['count']==doc['accessors'][primitive['attributes']['POSITION']]['count']


def validate_material_name(model,doc,material,seen):
 name=material.get('name');assert isinstance(name,str) and name.strip(),'Material requires a meaningful name'
 if doc.get('asset',{}).get('generator','').startswith('Oathmere original'):
  assert name.startswith(model+'_'),'Original material name must be model-scoped'
 assert name not in seen,'Material names must be globally unique'
 seen.add(name)


def validate_repeat_sampler(sampler):
 # cgltf initializes omitted wrapS/wrapT to REPEAT before parsing authored fields.
 assert sampler.get('wrapS',10497)==10497 and sampler.get('wrapT',10497)==10497


def validate():
 """Content and serialization invariants, independent of geometry construction."""
 import tomllib
 world=json.loads((ASSETS/'world/world.json').read_text(encoding='utf-8'))
 assert world['water'][0]=={'id':401,'name':'Willow Mere','minX':-25,'maxX':-13,'minZ':10,'maxZ':22}
 assert len({water['id'] for water in world['water']})==len(world['water'])
 p=world['water'][0]; expected={1:(-23.5,9.5),2:(-18.5,9.5),3:(-12.5,17.5),4:(23.5,14.5),5:(27.5,18.5)}
 for resource in world['resources']:
  if resource['id'] in expected:assert (resource['x'],resource['z'])==expected[resource['id']]
  if resource['kind']=='tree' and resource['id'] in expected:
   x,z=resource['x'],resource['z']; assert not(p['minX']<=x<p['maxX'] and p['minZ']<=z<p['maxZ'])
   dx=max(p['minX']-x,0,x-p['maxX']); dz=max(p['minZ']-z,0,z-p['maxZ']); assert math.hypot(dx,dz)<=1
 assert [(b['id'],b['minX'],b['maxX'],b['minZ'],b['maxZ']) for b in world['buildings'] if b['id'] in (301,302,303)]==[(301,-15,-9,-6,0),(302,-3,3,10,16),(303,9,15,-6,0)]
 assert world['bounds']=={'minX':-120,'maxX':120,'minZ':-120,'maxZ':120,'cellSize':1}
 assert world['spawn']=={'x':.5,'z':-9.5}
 assert world['guide']=={'id':101,'name':'Guide Elowen','x':2.5,'z':1.5}
 assert world['slime'].items()>={'id':201,'name':'Mire slime','x':24.5,'z':-16.5,'hp':30,'respawnSeconds':15}.items()
 for resource in world['resources']:
  if resource.get('harvestTree'):
   assert resource['kind']=='tree' and resource['capacity']==3 and resource['respawnSeconds']==45
   assert resource['visual'] in ('woodland','village_oak') and resource['introducedResourceRevision']==3
   assert all(resource[key]>0 for key in ('pickHalfX','pickHalfZ','pickHeight','pickTrunkHeight','pickTrunkHalfX','pickTrunkHalfZ'))
  else:
   assert (resource['kind'],resource['capacity'],resource['respawnSeconds']) in {('tree',5,12),('ore',4,15),('ore',4,25),('ore',4,30),('fish',6,20),('fish',5,30),('fish',4,35)}
 triangles=0; primitives=0; assets=[]; material_names=set()
 files=sorted((ASSETS/'models').glob('*.gltf'))
 required={'Village','Traveller','Guide','WillowTree','CopperRock','MeadowSlime','ClickMarker'}
 assert required<={file.stem for file in files},'Missing core village model'
 for file in files:
  doc=json.loads(file.read_text()); blob=(file.parent/doc['buffers'][0]['uri']).read_bytes()
  assert len(blob)==doc['buffers'][0]['byteLength']
  for view in doc['bufferViews']:assert view.get('byteOffset',0)+view['byteLength']<=len(blob)
  normal_accessors={primitive['attributes'].get('NORMAL') for mesh in doc['meshes'] for primitive in mesh['primitives']}
  for index,accessor in enumerate(doc['accessors']):
   vertices=validate_accessor(doc,blob,index)
   if index in normal_accessors:
    assert accessor['type']=='VEC3' and accessor['componentType']==5126
    assert all(abs(sum(n*n for n in normal)-1)<1e-5 for normal in vertices)
  model_triangles=0
  for mesh in doc['meshes']:
   for primitive in mesh['primitives']:
    count=doc['accessors'][primitive.get('indices',primitive['attributes']['POSITION'])]['count'];assert count%3==0
    primitives+=1;triangles+=count//3;model_triangles+=count//3
    if 'indices' in primitive:
     accessor=doc['accessors'][primitive['indices']];view=doc['bufferViews'][accessor['bufferView']]
     assert accessor['type']=='SCALAR' and accessor['componentType'] in (5123,5125)
    if 'COLOR_0' in primitive['attributes']:
     colors=doc['accessors'][primitive['attributes']['COLOR_0']]
     assert colors['type']=='VEC4' and colors['count']==doc['accessors'][primitive['attributes']['POSITION']]['count']
    assert 0<=primitive['material']<len(doc['materials'])
    validate_primitive_uv(doc,primitive)
  for image in doc.get('images',[]):
   assert (file.parent/image['uri']).is_file(),image['uri']
  for texture in doc.get('textures',[]):
   assert texture['source']<len(doc['images'])
   sampler=doc['samplers'][texture['sampler']]
   validate_repeat_sampler(sampler)
  for material in doc['materials']:
   validate_material_name(file.stem,doc,material,material_names)
   texture=material['pbrMetallicRoughness'].get('baseColorTexture')
   if texture:assert texture['index']<len(doc['textures'])
  assets.append({'model':file.name,'triangles':model_triangles,'materialPrimitives':len(doc['meshes']),'bufferBytes':len(blob)})
 for file in [SCENES/'Willowmere.scene.toml',*sorted((ASSETS/'prefabs').glob('*.prefab.toml'))]:
  for entity in tomllib.loads(file.read_text(encoding='utf-8'))['entities']:
   mesh=entity.get('mesh',{})
   if mesh.get('kind')=='model':
    path=ROOT/'game'/mesh['path'].removeprefix('project://'); assert path.is_file(),path
    # Engine model indices flatten glTF primitives, including multi-part rigs.
    model=json.loads(path.read_text())
    assert 0<=mesh['index']<sum(len(part['primitives']) for part in model['meshes'])
   material=entity.get('material',{})
   if 'albedo' in material:assert (ROOT/'game'/material['albedo'].removeprefix('project://')).is_file()
   for field in ('surface_mesh','exclusion_mesh'):
    uri=entity.get('grass',{}).get(field)
    if uri:assert (ROOT/'game'/uri.removeprefix('project://')).is_file(),uri
 scene=tomllib.loads((SCENES/'Willowmere.scene.toml').read_text())
 assert scene['entities'][0]['scripts'][0]['type']=='OathmereClient'
 item_icons=[]
 for item in world['items']:
  path=ROOT/'game'/item['icon'].removeprefix('project://'); data=path.read_bytes()
  assert data[:8]==b'\x89PNG\r\n\x1a\n'
  width,height,depth,color_type=struct.unpack_from('>IIBB',data,16)
  assert width>0 and height>0 and depth==8 and color_type==6,'Item icon must preserve RGBA alpha'
  item_icons.append({'id':item['id'],'path':str(path.relative_to(ROOT)),'width':width,'height':height,'rgba':True})
 assert {icon['id'] for icon in item_icons}=={item['id'] for item in world['items']},'Every catalog item needs an RGBA icon'
 ids=[record['id'] for record in world['scenery']]; assert len(ids)==len(set(ids))
 for record in world['scenery']:
  assert record['name'] and record['examine'] and record['kind'] in ('ground','building','water','prop')
  assert all(math.isfinite(record[key]) for key in ('x','z','radius'))
  if 'minX' in record:assert record['minX']<record['maxX'] and record['minZ']<record['maxZ']
 print(f'Validated {len(files)} models, {len(list((ASSETS/"prefabs").glob("*.prefab.toml")))} prefabs, {primitives} material primitives, {triangles:,} triangles; water/bank/IDs and references pass.')
 return {'status':'passed','models':assets,'triangles':triangles,'materialPrimitives':primitives,'itemIcons':item_icons,'sceneryRecords':len(ids),
         'checks':['exact water obstacle bounds','bank willows outside water within 1 metre',
                   'canonical village bounds spawn facing buildings actors resources; preserved IDs capacities respawn',
                   'glTF buffer views accessor lengths finite positions unit normals bounds',
                   'explicit material indices and matching RGBA COLOR_0 counts','scene/prefab asset paths and mesh indices',
                   'OathmereClient scene script','glTF UV counts and finite coordinates','glTF repeat sampler and image texture references',
                   'TOML material albedo references','globally unique model-scoped glTF material names',
                   'RGBA PNG icon for every catalog item','unique scenery IDs and examination metadata'],'outputSha256':digest(),
         'runtimeQualification':'Not performed by art worker; root verifies native Vulkan and hardware WebGPU.'}


def generate_terrain():
 """Regenerate only the owned Village source assets and scene, preserving world bytes."""
 world_path=ASSETS/'world/world.json'; world=json.loads(world_path.read_text(encoding='utf-8'))
 art=village(world)
 assert art.scenery==world['scenery'],'Terrain regeneration must preserve scenery positions and IDs'
 # Keep each cooked mesh below the browser asset limit; the horizon is a
 # separate static asset, with identical shared-edge vertices.
 horizon=Mesh();horizon.parts['landscape']=art.parts.pop('landscape')
 colors=art.save('Village');horizon_colors=horizon.save('CountrysideHorizon')
 if __package__:
  from .presentation_scene import scene_preamble,scene_additions
  from .house_interiors import generate as generate_houses
 else:
  try:
   from presentation_scene import scene_preamble,scene_additions
   from house_interiors import generate as generate_houses
  except ModuleNotFoundError as error:
   if error.name!='presentation_scene':raise
   from tools.presentation_scene import scene_preamble,scene_additions
   from tools.house_interiors import generate as generate_houses
 generate_houses(ASSETS,world)
 if __package__:from .tree_interactions import generate_village_oak
 else:
  try:from tree_interactions import generate_village_oak
  except ModuleNotFoundError as error:
   if error.name!='tree_interactions':raise
   from tools.tree_interactions import generate_village_oak
 generate_village_oak(ASSETS,world)
 if __package__:from .world_landmarks import generate as generate_landmarks
 else:
  try:from world_landmarks import generate as generate_landmarks
  except ModuleNotFoundError as error:
   if error.name!='world_landmarks':raise
   from tools.world_landmarks import generate as generate_landmarks
 generate_landmarks(ASSETS,world)
 if __package__:from .village_props import generate as generate_village_props
 else:
  try:from village_props import generate as generate_village_props
  except ModuleNotFoundError as error:
   if error.name!='village_props':raise
   from tools.village_props import generate as generate_village_props
 generate_village_props(ASSETS,world)
 if __package__:from .village_trees import generate as generate_village_trees
 else:
  try:from village_trees import generate as generate_village_trees
  except ModuleNotFoundError as error:
   if error.name!='village_trees':raise
   from tools.village_trees import generate as generate_village_trees
 generate_village_trees(ASSETS,world)
 if __package__:from .geometry_lod import generate as generate_lod
 else:
  try:from geometry_lod import generate as generate_lod
  except ModuleNotFoundError as error:
   if error.name!='geometry_lod':raise
   from tools.geometry_lod import generate as generate_lod
 generate_lod(ASSETS)
 static_world_prefabs()
 if __package__:from .ground_grass import generate as generate_grass
 else:
  try:from ground_grass import generate as generate_grass
  except ModuleNotFoundError as error:
   if error.name!='ground_grass':raise
   from tools.ground_grass import generate as generate_grass
 generate_grass(ASSETS,world)
 scene=scene_preamble()+mesh_entities('Village',colors)+mesh_entities('CountrysideHorizon',horizon_colors)
 scene+=scene_additions(ASSETS,world)
 SCENES.mkdir(parents=True,exist_ok=True); (SCENES/'Willowmere.scene.toml').write_text(scene,encoding='utf-8')
 return {'status':'generated','triangles':sum(len(part)//3 for part in art.parts.values()),
         'materialPrimitives':len(colors),'terrainMaterials':['grass','terrain_earth','terrain_path','terrain_rock']}


def willow_prefab():
 visual=Mesh();gothic_village.willow_tree(visual);prefab('WillowTree',visual)


def static_world_prefabs():
 willow_prefab(); rock=Mesh()
 rock.rock((0,.48,0),(.88,.60,.72),'stonedark',7,phase=.4); rock.rock((-.30,.66,.23),(.44,.44,.35),'stone',6)
 for x,y,z in [(.25,.91,.23),(-.29,.86,.44),(.48,.52,.48)]:rock.rock((x,y,z),(.19,.14,.15),'ore',5,phase=x)
 # Ore interaction reserves a .5m radius. Match that footprint, keep a waist-low
 # working surface, and ground the former below-zero base without moving the ID.
 rock.transform_positions(lambda p:(p[0]*.53,(p[1]+.06)*(.85/1.16),p[2]*.53))
 prefab('CopperRock',rock)


def generate_world():
 """Reconcile owned canonical scenery and static resources, leaving actors alone."""
 path=ASSETS/'world/world.json'; world=json.loads(path.read_text(encoding='utf-8'))
 if __package__:from . import progression
 else:
  try:import progression
  except ModuleNotFoundError as error:
   if error.name!='progression':raise
   from tools import progression
 progression.compose(world)
 world_biomes.compose(world)
 if __package__:from .lived_world import compose
 else:
  try:from lived_world import compose
  except ModuleNotFoundError as error:
   if error.name!='lived_world':raise
   from tools.lived_world import compose
 world=progression.grade(compose(world))
 prepare_terrain(world)
 world['scenery']=village(world).scenery
 if __package__:from .countryside import atlas_paths
 else:
  try:from countryside import atlas_paths
  except ModuleNotFoundError as error:
   if error.name!='countryside':raise
   from tools.countryside import atlas_paths
 atlas_paths(world,ASSETS/'textures/world-paths.png')
 path.write_text(json.dumps(world,indent=2)+'\n',encoding='utf-8')
 result=generate_terrain(); static_world_prefabs()
 return result


def generate():
 generate_terrain(); static_world_prefabs()
 # Retain legacy unskinned reference avatars. Playable characters are owned by
 # generate_characters.py; village regeneration must not restyle reference assets.
 # Inventory icons are owned by item_icons.py.
 if __package__:
  from .generate_adventure_art import generate as adventure_art
 else:
  from generate_adventure_art import generate as adventure_art
 adventure_art(ASSETS)
 if __package__:from .progression_art import generate as progression_art
 else:from progression_art import generate as progression_art
 progression_art(ASSETS)
 marker=Mesh()
 for i in range(32):
  a=i*math.tau/32; b=(i+1)*math.tau/32
  marker.quad((.48*math.cos(a),.035,.48*math.sin(a)),(.48*math.cos(b),.035,.48*math.sin(b)),(.59*math.cos(b),.035,.59*math.sin(b)),(.59*math.cos(a),.035,.59*math.sin(a)),'gold')
 prefab('ClickMarker',marker); return validate()


def digest(world_only=False):
 if world_only:
  files=[ASSETS/'models'/f'{name}.{extension}' for name in ('Village','CountrysideHorizon','WillowTree','CopperRock','VillageOak','GrassGrowth','GrassExclusions') for extension in ('gltf','bin')]
  files.extend(sorted((ASSETS/'models').glob('WillowmereHouse*.*')))
  files.extend(sorted((ASSETS/'models').glob('WoodlandTreeB_Lod1.*')))
  files.extend(ASSETS/'models'/f'{name}.{extension}' for name in ('GreywatchBeacon','WardenWestWard','WardenEastWard') for extension in ('gltf','bin'))
  files.extend(sorted((ASSETS/'prefabs').glob('WillowmereHouse*.prefab.toml')))
  files.extend(ASSETS/'prefabs'/f'{name}.prefab.toml' for name in ('WillowTree','CopperRock'))
 else:
  files=sorted((ASSETS/'models').glob('*.gltf'))+sorted((ASSETS/'models').glob('*.bin'))+sorted((ASSETS/'prefabs').glob('*.prefab.toml'))
 files+=sorted((ASSETS/'textures').glob('*.png'))+sorted((ASSETS/'ui/items').glob('*.png'))+[SCENES/'Willowmere.scene.toml',ASSETS/'world/world.json']
 files+=sorted((ASSETS/'vendor/kenney_castle').glob('*'))
 return {str(p.relative_to(ROOT)):hashlib.sha256(p.read_bytes()).hexdigest() for p in files if p.is_file()}


if __name__=='__main__':
 parser=argparse.ArgumentParser(description=__doc__)
 parser.add_argument('--validate',action='store_true',help='Validate existing generated assets without writing.')
 parser.add_argument('--terrain-only',action='store_true',help='Regenerate only Village.gltf/.bin and Willowmere scene, preserving actors and world.')
 parser.add_argument('--world-only',action='store_true',help='Regenerate canonical scenery, Village/scene and static WillowTree/CopperRock sources; preserve actors.')
 parser.add_argument('--check-deterministic',action='store_true',help='Generate twice and compare every output byte.')
 parser.add_argument('--report',type=Path,help='Write a structured validation report to this path.')
 args=parser.parse_args()
 if args.validate:result=validate()
 else:
  generate_selected=generate_world if args.world_only else generate_terrain if args.terrain_only else generate
  result=generate_selected()
  if args.check_deterministic:
   scoped=args.world_only or args.terrain_only
   first=digest(scoped); result=generate_selected(); assert first==digest(scoped),'Generation is not deterministic'
   result['deterministic']=True
   print('Deterministic: all generated bytes match across two runs.')
 if args.report:
  args.report.parent.mkdir(parents=True,exist_ok=True)
  args.report.write_text(json.dumps(result,indent=2)+'\n',encoding='utf-8')
