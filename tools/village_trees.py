"""Procedural village trees: several species in the village's own palette.

The old village had one oak mesh repeated at different sizes. These variants share
its materials and part naming (`Trunk_*`, `Canopy_*`) so the client's canopy hiding,
felling and regrowth code treats them identically. Every tree is a real gathering
resource with picking bounds measured from its mesh.
"""
import json
import math
from functools import lru_cache
from pathlib import Path

if __package__:
 from . import generate_art as art,gothic_village
else:
 import generate_art as art,gothic_village

FIRST_ID=98800


def _roots(m,spread,count=6,stones=True):
 # Short buttress flares that sink into the ground; no stones, so the base reads as a trunk, not a starfish.
 r0=spread*.5
 for i in range(count):
  t=i*math.tau/count+.3;r=r0*(.8 if i%2 else 1.0)
  m.beam((0,.42,0),(r*math.cos(t),-.04,r*math.sin(t)),.17,'wood',5,end_radius=.05)


def _lobe(m,x,y,z,r,color,phase=0,flat=.9):
 m.rock((x,y,z),(r,r*flat,r),color,7,phase=phase)


def oak(m):
 art.oak(m,0,0)


def oak_broad(m):
 m.beam((0,0,0),(0,2.1,0),.32,'wood',7,end_radius=.2)
 for i in range(5):
  t=i*math.tau/5+.2;dx=math.cos(t)*1.05;dz=math.sin(t)*1.05
  m.beam((0,1.45,0),(dx,2.35,dz),.15,'wood',5,end_radius=.05)
  _lobe(m,dx,2.5,dz,.9,'leaf' if i%2 else 'leaflight',t,.8)
 _lobe(m,0,3.05,0,1.05,'leaf',.5,.75);_lobe(m,.3,2.8,-.2,.72,'leaflight',1.5)
 _roots(m,1.1,7)


def oak_tall(m):
 m.beam((0,0,0),(0,3.5,0),.2,'wood',6,end_radius=.12)
 for i in range(3):
  t=i*math.tau/3+.9;dx=math.cos(t)*.85;dz=math.sin(t)*.85
  m.beam((0,2.4,0),(dx,3.7,dz),.1,'wood',5,end_radius=.04)
  _lobe(m,dx,3.95,dz,1.0,'leafdark' if i==0 else 'leaf',t)
 _lobe(m,0,4.8,0,1.2,'leaflight',.4,1.05);_lobe(m,.2,5.6,.1,.65,'leaf',2.2,1.0)
 _roots(m,.95,6)


def oak_old(m):
 """A leaning, heavy-limbed veteran with a lopsided crown."""
 m.beam((0,0,0),(.55,2.3,.2),.3,'wood',7,end_radius=.2)
 for i,(dx,dz) in enumerate(((1.4,.4),(-.2,-1.1),(.9,-.9),(-.8,.9))):
  m.beam((.45,1.9,.15),(dx+.4,2.9,dz+.1),.14,'wood',5,end_radius=.05)
  _lobe(m,dx+.4,3.0,dz+.1,.82 if i else .98,('leaf','leafdark','leaflight','leaf')[i],i*1.7,.85)
 _lobe(m,.6,3.6,.2,.9,'leaflight',.9,.9)
 _roots(m,1.2,7)


def birch(m):
 m.beam((0,0,0),(.05,4.4,0),.11,'plaster',6,end_radius=.06)
 for y in (.6,1.3,2.0,2.8,3.5):m.box((.01,y,0),(.15,.05,.15),'eye')
 for i in range(4):
  t=i*math.tau/4+.5;m.beam((.04,2.6+i*.4,0),(math.cos(t)*.55,3.5+i*.35,math.sin(t)*.55),.04,'plaster',4,end_radius=.02)
 for i,(x,y,z,r,c) in enumerate(((0,4.5,0,.78,'leaflight'),(.5,3.9,.2,.6,'leaf'),(-.45,3.7,-.15,.62,'leaflight'),(.1,3.4,-.5,.5,'leaf'),(-.1,5.1,.1,.46,'leaflight'))):
  _lobe(m,x,y,z,r,c,i*1.3,1.0)
 m.rock((.12,.1,.1),(.18,.14,.16),'stonedark',5)


def ash(m):
 m.beam((0,0,0),(0,3.0,0),.18,'wood',6,end_radius=.12)
 for i,(y,r,c) in enumerate(((2.9,1.05,'leafdark'),(3.7,1.0,'leaf'),(4.5,.82,'leaflight'),(5.2,.55,'leaf'))):
  t=i*1.4;_lobe(m,math.cos(t)*.2,y,math.sin(t)*.2,r,c,t,1.1)
 _roots(m,.7,5,False)


def fir(m):
 m.beam((0,0,0),(0,1.0,0),.17,'wood',6)
 for i,(y,r,h) in enumerate(((.9,1.5,1.7),(1.9,1.2,1.6),(2.9,.92,1.5),(3.8,.6,1.3))):
  m.beam((0,y,0),(0,y+h,0),r,'leafdark' if i%2==0 else 'leaf',8,end_radius=.04)
 _roots(m,.6,5,False)


def apple(m):
 m.beam((0,0,0),(0,1.2,0),.19,'wood',6,end_radius=.15)
 for i in range(4):
  t=i*math.tau/4+.6;dx=math.cos(t)*.7;dz=math.sin(t)*.7
  m.beam((0,1.0,0),(dx,1.7,dz),.08,'wood',5,end_radius=.04)
  _lobe(m,dx,1.95,dz,.78,'leaf' if i%2 else 'leaflight',t,.8)
 _lobe(m,0,2.35,0,.88,'leaf',.3,.78)
 for i in range(7):
  t=i*2.3;m.rock((math.cos(t)*.95,1.7+.12*(i%3),math.sin(t)*.95),(.07,.07,.07),'ember',5,phase=i)
 _roots(m,.6,5,False)


VARIANTS={
 'oak':dict(build=oak,name='Oak tree',radius=1.3,examine='An old village oak. Chop it for logs; the roots rest before new growth returns.'),
 'oak_broad':dict(build=oak_broad,name='Broad oak',radius=1.2,examine='A wide-crowned oak that shades half a yard. Chop it for logs; new growth returns after a rest.'),
 'oak_tall':dict(build=oak_tall,name='Tall oak',radius=1.0,examine='A tall, straight-limbed oak, good for beams. Chop it for logs; new growth returns after a rest.'),
 'oak_old':dict(build=oak_old,name='Old oak',radius=1.25,examine='A veteran oak, bent by decades of wind off the mere. Chop it for logs; new growth returns after a rest.'),
 'birch':dict(build=birch,name='Silver birch',radius=.5,examine='A slender birch with pale, banded bark. Chop it for logs; new growth returns after a rest.'),
 'ash':dict(build=ash,name='Ash tree',radius=.65,examine='A tall ash in an open crown. Chop it for logs; new growth returns after a rest.'),
 'fir':dict(build=fir,name='Fir tree',radius=.8,examine='A dark fir, planted as a windbreak. Chop it for logs; new growth returns after a rest.'),
 'apple':dict(build=apple,name='Apple tree',radius=.75,examine='An old apple tree, its last fruit still hanging. Chop it for logs; new growth returns after a rest.'),
}
# Existing oaks take only oak shapes, so their saved names and examine text stay true.
OAK_SHAPES=('oak','oak_broad','oak_old','oak_tall','oak')


@lru_cache(maxsize=None)
def build_mesh(variant):
 mesh=art.Mesh();VARIANTS[variant]['build'](mesh);return mesh


def prefab_name(variant):
 return 'VillageOak' if variant=='oak' else 'VillageTree_'+''.join(p.capitalize() for p in variant.split('_'))


def oak_shape(identifier):
 return OAK_SHAPES[(identifier*7+3)%len(OAK_SHAPES)]


def yaw_for(identifier):
 return (identifier*137)%360


def picking(variant,scale):
 mesh=build_mesh(variant);vertices=[v for part in mesh.parts.values() for v in part]
 trunk=[v for color,part in mesh.parts.items() if not color.startswith('leaf') for v in part]
 hx=max(abs(v[0]) for v in vertices)*scale;hz=max(abs(v[2]) for v in vertices)*scale
 return dict(pickHalfX=round(hx,4),pickHalfZ=round(hz,4),pickRadius=round(math.hypot(hx,hz),4),pickHeight=round(max(v[1] for v in vertices)*scale,4),
  pickTrunkHalfX=round(max(abs(v[0]) for v in trunk)*scale,4),pickTrunkHalfZ=round(max(abs(v[2]) for v in trunk)*scale,4),pickTrunkHeight=round(max(v[1] for v in trunk)*scale,4))


def compose(world,fits,commit):
 """Place authored trees; `fits(x,z,radius)` and `commit(x,z,radius)` come from the prop composer."""
 if __package__:from . import village_layout
 else:import village_layout
 trees=[];resources=[]
 for index,(variant,x,z,scale) in enumerate(village_layout.TREES):
  spec=VARIANTS[variant]
  for dx,dz in ((0,0),*[(round(r*math.cos(i*math.tau/8),3),round(r*math.sin(i*math.tau/8),3)) for r in (.6,1.2,1.8) for i in range(8)]):
   px,pz=round(x+dx,3),round(z+dz,3);radius=round(spec['radius']*scale,4)
   if fits(px,pz,radius):break
  else:continue
  identifier=FIRST_ID+index;yaw=yaw_for(identifier)
  trees.append(dict(id=identifier,kind='prop',name=spec['name'],examine=spec['examine'],x=px,z=pz,radius=radius,blocksMovement=True,
   variant=variant,scale=scale,yaw=yaw,villageTree=True,composition=True,**picking(variant,scale)))
  commit(px,pz,radius)
  resources.append(dict(id=identifier,name=spec['name'],kind='tree',x=px,z=pz,capacity=3,respawnSeconds=45,collisionRadius=radius,
   introducedResourceRevision=3,harvestTree=True,villageTree=True,visual='village_oak',visualScale=scale,visualYaw=yaw,prefab=prefab_name(variant),
   entityName='VillageTree_'+str(identifier),examine=spec['examine'],**picking(variant,scale)))
 world['villageTrees']=trees
 world['resources']=[r for r in world['resources'] if not (FIRST_ID<=r['id']<FIRST_ID+1000)]+resources
 return world


def generate(assets,world):
 """Write one prefab per variant in use: the shared oak, then the new species."""
 assets=Path(assets);previous=art.ASSETS;art.ASSETS=assets
 try:
  used={'oak'}|{t['variant'] for t in world.get('villageTrees',[])}|{oak_shape(r['id']) for r in world['resources'] if r.get('harvestTree') and r.get('visual')=='village_oak' and r['id']<FIRST_ID}
  for variant in sorted(used):
   name=prefab_name(variant);mesh=art.Mesh();gothic_village.TREES[variant](mesh);colors=mesh.save(name)
   entities=art.mesh_entities(name,colors,0).replace('parent = 0\n','parent = 0\nmesh_renderer = true\n')
   for color in colors:entities=entities.replace("name = '"+name+" "+color+"'","name = '"+('Canopy_' if color.startswith('leaf') else 'Trunk_')+color+"'")
   folder=assets/'prefabs';folder.mkdir(parents=True,exist_ok=True)
   (folder/(name+'.prefab.toml')).write_text("[scene]\nversion = 16\nkind = '3d'\nfeatures = ['meshes_3d','lighting_3d']\n[[entities]]\nname = '"+name+"'\nposition = [0,0,0]\n"+entities,encoding='utf-8')
 finally:art.ASSETS=previous
