"""Built-in native/Web grass inputs: canonical ground and precise no-growth footprints."""
import json
import math
import struct
from pathlib import Path
if __package__:from . import world_biomes
else:
 try:import world_biomes
 except ModuleNotFoundError as error:
  if error.name!='world_biomes':raise
  from tools import world_biomes

def growth(x,z,world,elevation=None):
 if __package__:from .generate_art import ground_cover,triangulated_ground_height
 else:from generate_art import ground_cover,triangulated_ground_height
 worn=ground_cover(x,z,world)
 if elevation is None:elevation=triangulated_ground_height(x,z,world)
 biome=world_biomes.sample(world,x,z,elevation)
 density=biome['grassDensity']*(.85+.15*math.sin(x*.13+math.sin(z*.11)))*(1-worn*.90)
 # Lift mid densities toward a full sward; bare (0) and lush (1) ground keep their ends
 density=1-(1-max(0,min(1,density)))**2
 dryness=.04+worn*.08*(1-biome['wetlandWeight']*.8)+max(0,.78-biome['moisture'])*.35
 return (max(0,min(1,density)),.78+.12*math.sin(z*.09-x*.06),max(0,min(1,dryness)),1)

def surface(world):
 terrain=world['terrain'];xs,zs=terrain['xs'],terrain['zs'];nx=len(xs)
 vertices=[(x,terrain['heights'][j*nx+i],z) for j,z in enumerate(zs) for i,x in enumerate(xs)]
 colors=[growth(x,z,world,y) for x,y,z in vertices];indices=[]
 for j in range(len(zs)-1):
  for i in range(nx-1):
   a=j*nx+i;b=(j+1)*nx+i;c=b+1;d=a+1;indices.extend((a,b,c,a,c,d))
 return vertices,colors,indices

def exclusions(world):
 triangles=[]
 def rect(x0,x1,z0,z1):
  a=(x0,0,z0);b=(x0,0,z1);c=(x1,0,z1);d=(x1,0,z0);triangles.extend((a,b,c,a,c,d))
 def disk(x,z,r):
  for i in range(16):
   a=-2*math.pi*i/16;b=-2*math.pi*(i+1)/16
   triangles.extend(((x,0,z),(x+r*math.cos(a),0,z+r*math.sin(a)),(x+r*math.cos(b),0,z+r*math.sin(b))))
 def stroke(a,b,r):
  dx,dz=b[0]-a[0],b[1]-a[1];length=math.hypot(dx,dz)
  if length:
   px,pz=-dz/length*r,dx/length*r
   p=[(a[0]+px,0,a[1]+pz),(b[0]+px,0,b[1]+pz),(b[0]-px,0,b[1]-pz),(a[0]-px,0,a[1]-pz)]
   triangles.extend((p[0],p[1],p[2],p[0],p[2],p[3]))
  disk(*a,r);disk(*b,r)
 for path in world['paths']:
  if 'points' in path:
   for a,b in zip(path['points'],path['points'][1:]):stroke(a,b,path['width']/2+.30)
  else:rect(path['minX']-.30,path['maxX']+.30,path['minZ']-.30,path['maxZ']+.30)
 for box in world['water']+world['buildings']+[p for p in world['scenery'] if p.get('blocksMovement') and 'minX' in p]:
  rect(box['minX']-.30,box['maxX']+.30,box['minZ']-.30,box['maxZ']+.30)
 circles={p['id']:p for p in world['dressing']+world['resources']+[p for p in world['scenery'] if p.get('blocksMovement') and 'minX' not in p]}
 for p in circles.values():disk(p['x'],p['z'],p.get('collisionRadius',p.get('radius',.5))+.25)
 for p in world['stations']:disk(p['x'],p['z'],1.25)
 return triangles,[(0,1,0,1)]*len(triangles),list(range(len(triangles)))

def write_model(path,data):
 vertices,colors,indices=data;blob=bytearray()
 for p,color in zip(vertices,colors):blob.extend(struct.pack('<12f',*p,0,1,0,p[0]/4,p[2]/4,*color))
 vertex_bytes=len(blob)
 for index in indices:blob.extend(struct.pack('<I',index))
 accessors=[dict(bufferView=0,byteOffset=offset,componentType=5126,count=len(vertices),type=kind) for offset,kind in ((0,'VEC3'),(12,'VEC3'),(24,'VEC2'),(32,'VEC4'))]
 accessors[0].update(min=[min(p[i] for p in vertices) for i in range(3)],max=[max(p[i] for p in vertices) for i in range(3)])
 accessors.append(dict(bufferView=1,componentType=5125,count=len(indices),type='SCALAR'))
 doc=dict(asset=dict(version='2.0',generator='Oathmere built-in grass growth source'),buffers=[dict(uri=path.with_suffix('.bin').name,byteLength=len(blob))],
  bufferViews=[dict(buffer=0,byteOffset=0,byteLength=vertex_bytes,byteStride=48,target=34962),dict(buffer=0,byteOffset=vertex_bytes,byteLength=len(indices)*4,target=34963)],
  accessors=accessors,materials=[dict(name=path.stem+'_growth',pbrMetallicRoughness=dict(baseColorFactor=[1,1,1,1],roughnessFactor=1,metallicFactor=0))],
  meshes=[dict(primitives=[dict(attributes=dict(POSITION=0,NORMAL=1,TEXCOORD_0=2,COLOR_0=3),indices=4,material=0)])],nodes=[dict(mesh=0)],scenes=[dict(nodes=[0])],scene=0)
 path.parent.mkdir(parents=True,exist_ok=True);path.with_suffix('.bin').write_bytes(blob);path.write_text(json.dumps(doc,separators=(',',':'))+'\n',encoding='utf-8')

def generate(assets,world):
 write_model(Path(assets)/'models/GrassGrowth.gltf',surface(world))
 write_model(Path(assets)/'models/GrassExclusions.gltf',exclusions(world))

def scene_descriptor(world):
 # Engine camera rings: each ring halves density and doubles reach from lod_distances.x, the last ends at the draw
 # distance. The camera orbits ~13m behind the player, so the full-density ring must reach past the player
 b=world['bounds']
 return '\n[[entities]]\nname = "Living ground cover"\n[entities.grass]\nsurface_mesh = "project://assets/models/GrassGrowth.gltf"\nexclusion_mesh = "project://assets/models/GrassExclusions.gltf"\nregion_min = '+json.dumps([b['minX'],b['minZ']])+'\nregion_max = '+json.dumps([b['maxX'],b['maxZ']])+'''\nspacing = 0.1
height_range = [0.24,0.44]
blade_width = 0.065
far_width = 8.0
lod_distances = [20.0,26.0]
draw_distance = 160.0
wind_strength = 0.35
surface_mask = true
seed = 173
base_color = [0.035,0.045,0.026]
tip_color = [0.074,0.080,0.044]
'''
