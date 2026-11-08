"""Original Oathmere / Willowmere flat-shaded art. Python standard library only.

Geometry is grouped by material. Terrain uses standard glTF RGBA COLOR_0 with
opaque grass and feathered earth/stone overlays in native Vulkan and WebGPU.
The canonical world defines every building, water boundary and interactive tree.
"""
import argparse
import hashlib
import json
import math
import random
import struct
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]
ASSETS = ROOT / 'game/assets'
SCENES = ROOT / 'game/scenes'
PALETTE = {
 'grass':(.30,.39,.17),'grasslight':(.35,.43,.20),'grassdark':(.26,.35,.15),
 'grassdry':(.39,.43,.22),'soil':(.34,.25,.15),'earth':(.45,.36,.23),
 'path':(.56,.49,.35),'pathlight':(.64,.57,.42),'stone':(.44,.45,.39),
 'stonelight':(.57,.57,.48),'stonedark':(.29,.32,.29),'plaster':(.73,.67,.49),
 'cream':(.85,.79,.58),'wood':(.28,.18,.10),'woodlight':(.47,.32,.17),
 'roof':(.43,.23,.14),'rooflight':(.54,.30,.17),'roofdark':(.34,.18,.12),
 'leaf':(.25,.37,.13),'leaflight':(.38,.47,.18),'leafdark':(.18,.29,.12),
 'reed':(.46,.47,.22),'water':(.16,.37,.37),'waterlight':(.30,.48,.44),
 'blue':(.24,.35,.44),'skin':(.67,.47,.31),'slime':(.37,.53,.23),
 'eye':(.09,.11,.10),'gold':(.73,.54,.24),'ore':(.62,.36,.20),
 'flower':(.63,.42,.43),'iron':(.26,.29,.27),
}
TEXTURES = {
 'terrain_earth':'earth','terrain_path':'stone',
 **{name:'grass' for name in ('grass','grasslight','grassdark','grassdry')},
 **{name:'earth' for name in ('soil','earth')},
 **{name:'stone' for name in ('stone','stonelight','stonedark','path','pathlight')},
 **{name:'timber' for name in ('wood','woodlight')},
 **{name:'roof' for name in ('roof','rooflight','roofdark')},
}
TEXTURE_TINTS = {
 'terrain_earth':(1,1,.95),'terrain_path':(.91,.87,.75),
 'grass':(.95,1,.88),'grasslight':(1,1,.94),'grassdark':(.86,.92,.83),'grassdry':(1,.96,.81),
 'soil':(.70,.65,.58),'earth':(1,1,.95),'path':(.91,.87,.75),'pathlight':(1,.97,.84),
 'stone':(.95,.97,.93),'stonelight':(1,1,.96),'stonedark':(.68,.74,.69),
 'wood':(.70,.64,.52),'woodlight':(1,.95,.83),'roof':(.8,.83,.86),'rooflight':(1,1,.95),'roofdark':(.60,.63,.65),
}


def material_color(color):
 return TEXTURE_TINTS[color] if color in TEXTURE_TINTS else PALETTE[color]


class Mesh:
 def __init__(self):
  self.parts = {}
  self.scenery = []

 def label(self,name,examine,x,z,radius=.6,kind='prop',**extra):
  self.scenery.append({'id':5000+len(self.scenery),'kind':kind,'name':name,
                       'examine':examine,'x':x,'z':z,'radius':radius,**extra})

 def triangle(self,a,b,c,color,vertex_colors=None):
  u=[b[i]-a[i] for i in range(3)]; v=[c[i]-a[i] for i in range(3)]
  n=[u[1]*v[2]-u[2]*v[1],u[2]*v[0]-u[0]*v[2],u[0]*v[1]-u[1]*v[0]]
  length=math.sqrt(sum(x*x for x in n))
  if length<1e-8:return
  normal=tuple(x/length for x in n)
  # World-scale planar UVs keep a consistent texel size across material batches.
  dominant=max(range(3),key=lambda i:abs(normal[i]))
  scale={'grass':4,'earth':3,'timber':2,'stone':2,'roof':3}.get(TEXTURES.get(color),2)
  def uv(p):
   return ((p[2],-p[1]) if dominant==0 else (p[0],p[2]) if dominant==1 else (p[0],-p[1]))
  for i,p in enumerate((a,b,c)):
   vertex=(*p,*normal,*(v/scale for v in uv(p)))
   if vertex_colors is not None:vertex+=tuple(vertex_colors[i])
   self.parts.setdefault(color,[]).append(vertex)

 def quad(self,a,b,c,d,color):
  self.triangle(a,b,c,color); self.triangle(a,c,d,color)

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
   if color in TEXTURES:
    uri=f'../textures/{TEXTURES[color]}.png'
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
  if parent is not None:result+=f'parent = {parent}\n'
  result+=f"[entities.mesh]\nkind = 'model'\npath = 'project://assets/models/{name}.gltf'\nindex = {i}\n[entities.material]\nbase_color = [{','.join(str(v) for v in material_color(color))},1]\nroughness = 0.93\nmetallic = 0\n"
  if color in TEXTURES:result+=f"albedo = 'project://assets/textures/{TEXTURES[color]}.png'\n"
  if name=='Village' and color in ('grass','terrain_earth','terrain_path'):result+='vertex_color = true\n'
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


def building(m,b):
 x=(b['minX']+b['maxX'])/2; z=(b['minZ']+b['maxZ'])/2
 w=b['maxX']-b['minX']; d=b['maxZ']-b['minZ']
 m.label(b['name'],{301:'A timber-framed village tavern with a copper kettle on its sign. The door is closed.',302:'A snug stone-and-timber cottage with flowers beneath the window. The door is closed.',303:'The village store, its awning sheltering a closed door. No shopkeeper is trading here yet.'}[b['id']],x,z,id=b['id'],kind='building',minX=b['minX'],maxX=b['maxX'],minZ=b['minZ'],maxZ=b['maxZ'])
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
 # A dark underlay closes the roof; individual tiles leave narrow mortar seams.
 half=w/2+.32; depth=d+.64; rows=6; columns=9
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
    m.quad(*p,('roof','rooflight','roofdark')[(col*7+row*2+b['id'])%3])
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
 return m


def oak(m,x,z,scale=1):
 m.label('Oak tree','A broad-crowned village oak. These old trees are scenery; the willows by the mere can be cut.',x,z,1.3*scale)
 m.beam((x,0,z),(x,2.7*scale,z),.24*scale,'wood',6,end_radius=.16*scale)
 for i in range(4):
  t=i*math.tau/4+.4; dx=math.cos(t)*.9*scale; dz=math.sin(t)*.9*scale
  m.beam((x,1.6*scale,z),(x+dx,3*scale,z+dz),.12*scale,'wood',5,end_radius=.04*scale)
  m.rock((x+dx,3.1*scale,z+dz),(1.1*scale,1.05*scale,1.1*scale),'leaf' if i%2 else 'leaflight',7,phase=t)
 m.rock((x,4*scale,z),(1.3*scale,.95*scale,1.25*scale),'leaf',7)


def pond(m,p):
 x0,x1,z0,z1=(p[k] for k in ('minX','maxX','minZ','maxZ'))
 m.label(p['name'],'Still blue-green water, edged with reeds and drooping willows. Too deep to walk through.',(x0+x1)/2,(z0+z1)/2,id=p['id'],kind='water',minX=x0,maxX=x1,minZ=z0,maxZ=z1)
 m.ground(x0,z0,x1,z1,-.075,'water')
 m.quad((x0,0,z0),(x0+.4,-.08,z0+.4),(x1-.40,-.08,z0+.4),(x1,0,z0),'earth')
 m.quad((x0,0,z1),(x0+.4,-.08,z1-.4),(x0+.4,-.08,z0+.4),(x0,0,z0),'earth')
 m.quad((x1,0,z0),(x1-.4,-.08,z0+.4),(x1-.4,-.08,z1-.4),(x1,0,z1),'earth')
 m.quad((x1,0,z1),(x1-.4,-.08,z1-.4),(x0+.4,-.08,z1-.4),(x0,0,z1),'earth')
 for i in range(28):
  x=x0+.7+(i*1.73%(x1-x0-1.4)); z=z0+.7+(i*1.37%(z1-z0-1.4))
  m.ground(x,z,x+.22+(i%3)*.13,z+.035,-.064,'waterlight')
 for x,z in [(-6.8,13.1),(-6.8,15.8),(-6.3,19.7),(-3.1,19.7),(1.1,19.7),(2.7,18.7),(2.7,13.2),(-3.2,12.2),(.6,12.2)]:
  m.label('Reeds','Brown seed heads sway above the damp bank.',x,z,.4)
  for j in range(5):
   dx=(j%3-.8)*.15; dz=(j//3-.4)*.18; h=.62+j*.09
   m.beam((x+dx,-.04,z+dz),(x+dx+.09,h,z+dz),.025,'reed',4,end_radius=.012)
   m.beam((x+dx+.09,h-.12,z+dz),(x+dx+.09,h+.08,z+dz),.045,'wood',5)
 for x,z in [(-7.25,14.4),(-6.7,20.25),(2.8,20.2),(3.25,18),(-4.4,11.8)]:
  m.rock((x,.17,z),(.45,.27,.36),'stone',6,phase=x); m.label('Bank stone','A smooth gray stone at the water edge.',x,z,.5)
 # Decorative ruined jetty. It provides no walkable bridge or fishing action.
 m.label('Old jetty','A few weathered planks over deep water. It is unsafe to walk on; there is no fishing spot here.',-.5,19.7,kind='prop',minX=-1.25,maxX=.25,minZ=19,maxZ=20.45)
 for j in range(6):m.box((-.5,.13,19.15+j*.24),(1.45,.12,.21),'woodlight' if j%2 else 'wood')
 for xx in (-1.15,.15):
  for zz in (19.1,20.3):m.beam((xx,-.2,zz),(xx,.55,zz),.075,'wood',6)


def well(m,x,z):
 m.label('Village well','A stone well with a timber roof and a hanging rope. Cool water glints far below.',x,z,1.2)
 for row in range(3):
  for i in range(10):
   t=(i+row*.5)*math.tau/10
   m.rock((x+.69*math.cos(t),.15+row*.22,z+.69*math.sin(t)),(.27,.17,.27),'stone' if (i+row)%3 else 'stonelight',5,phase=t)
 m.beam((x,.09,z),(x,.13,z),.56,'water',12)
 for dx in (-.95,.95):m.beam((x+dx,0,z),(x+dx,2.5,z),.09,'wood',6)
 m.beam((x-.99,1.9,z),(x+.99,1.9,z),.085,'woodlight',8); m.beam((x,1.4,z),(x,1.9,z),.022,'cream',5)
 for sign in (-1,1):
  p=[(x,2.8,z-.65),(x,2.8,z+.65),(x+sign*1.2,2.35,z+.65),(x+sign*1.2,2.35,z-.65)]
  if sign<0:p.reverse()
  m.quad(*p,'roof')


VILLAGE_PATHS = ((-3,-3,5,5),(-1.5,-17,1.5,11),(-15,-2,16,1),
                 (-10,-4,-8,0),(7,-4,9,0),(-10,0,-8,5),(1,7,13,9),(-5.8,9,1,10.8))


def terrain(m,world):
 """Shared world-space fields: smooth RGB, stone -> earth -> opaque grass.

 Alpha interpolates over a half-metre lattice; all duplicates use identical field
 samples. Separate 12/24 mm elevations prevent z-fighting without moving gameplay.
 Every overlay has opaque land below it and never casts an alpha-shaped shadow.
 """
 b=world['bounds']; water=world['water'][0]
 def rectangle_distance(x,z,rect):
  x0,z0,x1,z1=rect
  dx=max(x0-x,0,x-x1); dz=max(z0-z,0,z-z1)
  return math.hypot(dx,dz) if dx or dz else -min(x-x0,x1-x,z-z0,z1-z)
 def fade(low,high,value):
  t=max(0,min(1,(value-low)/(high-low)))
  return 1-t*t*(3-2*t)
 def sample(x,z):
  # Analytic fields, rather than per-cell RNG, agree on every shared border.
  lush=.5+.30*math.sin(x*.19+z*.13)+.20*math.sin(x*.43-z*.27)
  dry=.5+.5*math.sin(x*.11-z*.16+.8)
  grass=(.84+.15*lush,.90+.09*lush,.76+.13*lush+.08*dry,1)
  edge=.10*math.sin(x*1.13+z*.71)+.06*math.sin(z*1.7-x*.43)
  distance=min(rectangle_distance(x,z,rect) for rect in VILLAGE_PATHS)+edge
  shore=rectangle_distance(x,z,(water['minX'],water['minZ'],water['maxX'],water['maxZ']))
  earth=max(fade(.15,1.3,distance),fade(.05,1,shore))
  stone=fade(-.4,.65,distance)
  return grass,(1,1,1,earth),(1,1,1,stone)
 # Integer lattice coordinates avoid float accumulation at matching borders.
 samples={(ix,iz):sample(ix/2,iz/2)
          for ix in range(b['minX']*2,b['maxX']*2+1)
          for iz in range(b['minZ']*2,b['maxZ']*2+1)}
 for ix in range(b['minX']*2,b['maxX']*2):
  for iz in range(b['minZ']*2,b['maxZ']*2):
   x,z=ix/2,iz/2
   if water['minX']<=x<water['maxX'] and water['minZ']<=z<water['maxZ']:continue
   corners=((ix,iz),(ix,iz+1),(ix+1,iz+1),(ix+1,iz))
   for layer,(color,y) in enumerate((('grass',0),('terrain_earth',.012),('terrain_path',.024))):
    for indices in ((0,1,2),(0,2,3)):
     keys=[corners[i] for i in indices]; rgba=[samples[key][layer] for key in keys]
     if max(v[3] for v in rgba)==0:continue
     m.triangle(*[(a/2,y,c/2) for a,c in keys],color,vertex_colors=rgba)


def village(world):
 m=Mesh(); rng=random.Random(73019); water=world['water'][0]; b=world['bounds']
 m.label('Willowmere meadow','Short grass grows between the old village lanes. Willowmere is a quiet place to begin a journey.',0,0,kind='ground',minX=b['minX'],maxX=b['maxX'],minZ=b['minZ'],maxZ=b['maxZ'])
 m.box((0,-.75,0),(48,1,48),'soil')
 terrain(m,world)
 # Consume the legacy random stream so scenery positions and IDs stay fixed.
 for x in range(b['minX'],b['maxX']):
  for z in range(b['minZ'],b['maxZ']):
   if water['minX']<=x<water['maxX'] and water['minZ']<=z<water['maxZ']:continue
   shade=rng.choice(('grass','grass','grasslight','grassdark','grassdry'))
   rng.choice((shade,'grass'))
 def paving(x0,z0,x1,z1):
  for x in range(math.floor(x0),math.ceil(x1)):
   for z in range(math.floor(z0),math.ceil(z1)):
    a=max(x+.04,x0); b=min(x+.96,x1); c=max(z+.04,z0); d=min(z+.96,z1)
    if a<b and c<d:rng.choice(('path','path','pathlight','stone'))
 for rect in VILLAGE_PATHS:paving(*rect)
 for house in world['buildings']:building(m,house)
 pond(m,water); well(m,4.0,-1.3)
 m.box((-3.5,.68,-1),(1.6,.13,.65),'woodlight')
 m.label('Market table','A few vegetables left on a timber table. The stall is not trading.',-3.5,-1,.95)
 for dx in (-.65,.65):m.box((-3.5+dx,.33,-1),(.10,.66,.5),'wood')
 for i in range(4):m.rock((-4.05+i*.35,.85,-1),(.14,.15,.14),'gold' if i%2 else 'ore',5)
 barrel(m,-4.7,-1.8); crate(m,-4.2,-2.7,.6)
 for i in range(8):
  xx=5.4+i*.8; m.box((xx,.5,-12.0),(.12,1,.12),'woodlight')
  if i<7:
   for yy in (.32,.70):m.box((xx+.4,yy,-12),(.8,.09,.08),'wood')
 m.label('Garden fence','A low timber fence borders the cottage garden.',8.2,-12,kind='prop',minX=5.2,maxX=11.2,minZ=-12.2,maxZ=-11.8)
 for zz in (-13.0,-14.0):
  m.label('Vegetable bed','Orderly rows of leafy vegetables, tended by the cottage owner.',8.2,zz,kind='prop',minX=5.4,maxX=11,minZ=zz-.4,maxZ=zz+.4)
  m.box((8.2,.045,zz),(5.6,.09,.65),'earth')
  for j in range(12):m.rock((5.7+j*.45,.20,zz),(.18,.22,.22),'leafdark' if j%2 else 'leaflight',5)
 for xx,zz,s in [(-20,-11,1.2),(-20,1,.95),(-18,16,1.1),(-13,20,1),(8,21,1.1),(20,17,1.2),(21,4,1),(19,-15,1.15),(-18,-18,.9)]:oak(m,xx,zz,s)
 for i in range(55):
  xx=rng.uniform(-22,22); zz=rng.uniform(-22,22)
  if abs(xx)<5 or any(h['minX']-1<xx<h['maxX']+1 and h['minZ']-1<zz<h['maxZ']+1 for h in world['buildings']):continue
  if water['minX']-1<xx<water['maxX']+1 and water['minZ']-1<zz<water['maxZ']+1:continue
  for j in range(3):m.beam((xx+j*.11,0,zz),(xx+j*.13,.28+j*.07,zz+.04),.018,'reed',3,end_radius=.001)
  if i%5==0:m.rock((xx,.32,zz),(.11,.09,.11),'flower',5)
 for xx,zz in [(13.4,2.6),(14.1,4.6),(15.5,8.1)]:
  m.rock((xx,.24,zz),(.6,.38,.45),'stone',6,phase=xx); m.label('Stone','An ordinary piece of meadow stone. The copper-bearing rocks are darker.',xx,zz,.65)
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


def validate():
 """Content and serialization invariants, independent of geometry construction."""
 import tomllib
 world=json.loads((ASSETS/'world/world.json').read_text(encoding='utf-8'))
 assert world['water']==[{'id':401,'name':'Willow Mere','minX':-7,'maxX':3,'minZ':12,'maxZ':20}]
 p=world['water'][0]; expected={1:(-5.5,11.5),2:(-1.5,11.5),3:(3.5,15.5),4:(9.5,3.5),5:(11.5,6.5)}
 for resource in world['resources']:
  assert (resource['x'],resource['z'])==expected[resource['id']]
  if resource['kind']=='tree':
   x,z=resource['x'],resource['z']; assert not(p['minX']<=x<p['maxX'] and p['minZ']<=z<p['maxZ'])
   dx=max(p['minX']-x,0,x-p['maxX']); dz=max(p['minZ']-z,0,z-p['maxZ']); assert math.hypot(dx,dz)<=1
 assert [(b['id'],b['minX'],b['maxX'],b['minZ'],b['maxZ']) for b in world['buildings']]==[(301,-12,-6,-10,-4),(302,5,11,-10,-4),(303,-12,-6,5,11)]
 assert world['bounds']=={'minX':-24,'maxX':24,'minZ':-24,'maxZ':24,'cellSize':1}
 assert world['spawn']=={'x':.5,'z':.5}
 assert world['guide']=={'id':101,'name':'Guide Elowen','x':2.5,'z':2.5}
 assert world['slime']=={'id':201,'name':'Meadow Slime','x':14.5,'z':12.5,'hp':30,'respawnSeconds':15}
 for resource in world['resources']:
  assert resource['capacity']==(5 if resource['kind']=='tree' else 4)
  assert resource['respawnSeconds']==(12 if resource['kind']=='tree' else 15)
 triangles=0; primitives=0; assets=[]; material_names=set()
 files=sorted((ASSETS/'models').glob('*.gltf')); assert len(files)==7
 for file in files:
  doc=json.loads(file.read_text()); blob=(file.parent/doc['buffers'][0]['uri']).read_bytes()
  assert len(blob)==doc['buffers'][0]['byteLength']
  for view in doc['bufferViews']:assert view.get('byteOffset',0)+view['byteLength']<=len(blob)
  for accessor in doc['accessors']:
   view=doc['bufferViews'][accessor['bufferView']]; stride=view['byteStride']; offset=view['byteOffset']+accessor.get('byteOffset',0)
   assert accessor['componentType']==5126 and accessor['type'] in ('VEC2','VEC3','VEC4')
   components={'VEC2':2,'VEC3':3,'VEC4':4}[accessor['type']]
   assert accessor.get('byteOffset',0)+(accessor['count']-1)*stride+components*4<=view['byteLength']
   vertices=[struct.unpack_from('<'+str(components)+'f',blob,offset+i*stride) for i in range(accessor['count'])]
   assert all(math.isfinite(v) for p in vertices for v in p)
   if 'min' in accessor:
    for axis in range(3):
     assert abs(min(v[axis] for v in vertices)-accessor['min'][axis])<1e-4
     assert abs(max(v[axis] for v in vertices)-accessor['max'][axis])<1e-4
   elif accessor.get('byteOffset')==12:
    assert all(abs(sum(n*n for n in normal)-1)<1e-5 for normal in vertices)
  model_triangles=0
  for mesh in doc['meshes']:
   for primitive in mesh['primitives']:
    primitives+=1; triangles+=doc['accessors'][primitive['attributes']['POSITION']]['count']//3
    model_triangles+=doc['accessors'][primitive['attributes']['POSITION']]['count']//3
    if 'COLOR_0' in primitive['attributes']:
     colors=doc['accessors'][primitive['attributes']['COLOR_0']]
     assert colors['type']=='VEC4' and colors['count']==doc['accessors'][primitive['attributes']['POSITION']]['count']
    assert primitive['material']<len(doc['materials'])
    assert 'TEXCOORD_0' in primitive['attributes']
    assert doc['accessors'][primitive['attributes']['TEXCOORD_0']]['count']==doc['accessors'][primitive['attributes']['POSITION']]['count']
  for image in doc.get('images',[]):
   assert (file.parent/image['uri']).is_file(),image['uri']
  for texture in doc.get('textures',[]):
   assert texture['source']<len(doc['images'])
   sampler=doc['samplers'][texture['sampler']]
   assert sampler['wrapS']==10497 and sampler['wrapT']==10497
  for material in doc['materials']:
   assert material['name'].startswith(file.stem+'_'),'Material name must be model-scoped'
   assert material['name'] not in material_names,'Material names must be globally unique'
   material_names.add(material['name'])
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
 scene=tomllib.loads((SCENES/'Willowmere.scene.toml').read_text())
 assert scene['entities'][0]['scripts'][0]['type']=='OathmereClient'
 item_icons=[]
 for item in world['items']:
  path=ROOT/'game'/item['icon'].removeprefix('project://'); data=path.read_bytes()
  assert data[:8]==b'\x89PNG\r\n\x1a\n'
  width,height,depth,color_type=struct.unpack_from('>IIBB',data,16)
  assert width>0 and height>0 and depth==8 and color_type==6,'Item icon must preserve RGBA alpha'
  item_icons.append({'id':item['id'],'path':str(path.relative_to(ROOT)),'width':width,'height':height,'rgba':True})
 assert len(item_icons)==6
 ids=[record['id'] for record in world['scenery']]; assert len(ids)==len(set(ids))
 for record in world['scenery']:
  assert record['name'] and record['examine'] and record['kind'] in ('ground','building','water','prop')
  assert all(math.isfinite(record[key]) for key in ('x','z','radius'))
  if 'minX' in record:assert record['minX']<record['maxX'] and record['minZ']<record['maxZ']
 print(f'Validated 7 models, 6 prefabs, {primitives} material primitives, {triangles:,} triangles; water/bank/IDs and references pass.')
 return {'status':'passed','models':assets,'triangles':triangles,'materialPrimitives':primitives,'itemIcons':item_icons,'sceneryRecords':len(ids),
         'checks':['exact water obstacle bounds','bank willows outside water within 1 metre',
                   'preserved bounds spawn buildings actors resources capacities respawn',
                   'glTF buffer views accessor lengths finite positions unit normals bounds',
                   'explicit material indices and matching RGBA COLOR_0 counts','scene/prefab asset paths and mesh indices',
                   'OathmereClient scene script','glTF UV counts and finite coordinates','glTF repeat sampler and image texture references',
                   'TOML material albedo references','globally unique model-scoped glTF material names',
                   'six unchanged RGBA PNG item icons','unique scenery IDs and examination metadata'],'outputSha256':digest(),
         'runtimeQualification':'Not performed by art worker; root verifies native Vulkan and hardware WebGPU.'}


def generate_terrain():
 """Regenerate only the owned Village source assets and scene, preserving world bytes."""
 world_path=ASSETS/'world/world.json'; world=json.loads(world_path.read_text(encoding='utf-8'))
 art=village(world)
 assert art.scenery==world['scenery'],'Terrain regeneration must preserve scenery positions and IDs'
 colors=art.save('Village')
 scene="""[scene]
version = 16
kind = '3d'
features = ['meshes_3d','lighting_3d']
[environment]
ambient = [0.34,0.35,0.29]
sun_direction = [-0.4,0.8,0.3]
sun_color = [1.0,0.93,0.80]
sun_intensity = 1.8
sky_horizon = [0.64,0.70,0.65]
sky_zenith = [0.30,0.43,0.52]

[[entities]]
name = 'Oathmere Client'
position = [0,0,0]
[[entities.scripts]]
type = 'OathmereClient'
"""+mesh_entities('Village',colors)
 SCENES.mkdir(parents=True,exist_ok=True); (SCENES/'Willowmere.scene.toml').write_text(scene,encoding='utf-8')
 return {'status':'generated','triangles':sum(len(part)//3 for part in art.parts.values()),
         'materialPrimitives':len(colors),'terrainMaterials':['grass','terrain_earth','terrain_path']}


def generate():
 generate_terrain()
 prefab('WillowTree',willow()); rock=Mesh()
 rock.rock((0,.48,0),(.88,.60,.72),'stonedark',7,phase=.4); rock.rock((-.30,.66,.23),(.44,.44,.35),'stone',6)
 for x,y,z in [(.25,.91,.23),(-.29,.86,.44),(.48,.52,.48)]:rock.rock((x,y,z),(.19,.14,.15),'ore',5,phase=x)
 prefab('CopperRock',rock); prefab('Traveller',person()); prefab('Guide',person(True))
 slime=Mesh(); slime.rock((0,.40,0),(.70,.46,.65),'slime',9); slime.rock((-.17,.55,-.10),(.33,.20,.28),'leaflight',7)
 for x in (-.23,.23):slime.box((x,.57,.56),(.105,.11,.045),'eye')
 slime.box((0,.35,.615),(.20,.045,.025),'leafdark'); prefab('MeadowSlime',slime)
 marker=Mesh()
 for i in range(32):
  a=i*math.tau/32; b=(i+1)*math.tau/32
  marker.quad((.48*math.cos(a),.035,.48*math.sin(a)),(.48*math.cos(b),.035,.48*math.sin(b)),(.59*math.cos(b),.035,.59*math.sin(b)),(.59*math.cos(a),.035,.59*math.sin(a)),'gold')
 prefab('ClickMarker',marker); return validate()


def digest():
 files=sorted((ASSETS/'models').glob('*'))+sorted((ASSETS/'prefabs').glob('*'))+sorted((ASSETS/'textures').glob('*.png'))+sorted((ASSETS/'ui/items').glob('*.png'))+[SCENES/'Willowmere.scene.toml',ASSETS/'world/world.json']
 return {str(p.relative_to(ROOT)):hashlib.sha256(p.read_bytes()).hexdigest() for p in files if p.is_file()}


if __name__=='__main__':
 parser=argparse.ArgumentParser(description=__doc__)
 parser.add_argument('--validate',action='store_true',help='Validate existing generated assets without writing.')
 parser.add_argument('--terrain-only',action='store_true',help='Regenerate only Village.gltf/.bin and Willowmere scene, preserving actors and world.')
 parser.add_argument('--check-deterministic',action='store_true',help='Generate twice and compare every output byte.')
 parser.add_argument('--report',type=Path,help='Write a structured validation report to this path.')
 args=parser.parse_args()
 if args.validate:result=validate()
 else:
  generate_selected=generate_terrain if args.terrain_only else generate
  result=generate_selected()
  if args.check_deterministic:
   first=digest(); result=generate_selected(); assert first==digest(),'Generation is not deterministic'
   result['deterministic']=True
   print('Deterministic: all generated bytes match across two runs.')
 if args.report:
  args.report.parent.mkdir(parents=True,exist_ok=True)
  args.report.write_text(json.dumps(result,indent=2)+'\n',encoding='utf-8')
