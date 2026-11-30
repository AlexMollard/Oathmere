"""Promote existing visible tree identities into the existing authoritative resource model."""
from pathlib import Path
import json
import math
from functools import lru_cache

@lru_cache(maxsize=8)
def _catalog(vendor,assets=None):
 root=(Path(assets) if assets else Path(__file__).resolve().parents[1]/'game/assets')/'vendor'
 path=root/({'kenney':'kenney_nature','woodland':'quaternius_nature'}.get(vendor,'kaykit'))/'import-manifest.json'
 doc=json.loads(path.read_text());return {p['model']:p for p in doc['environmentBounds' if vendor=='kaykit' else 'models']}

def woodland_visual(prop,world,assets=None):
 """Keep the authored tree envelope/identity; choose only its habitat artwork."""
 if prop['model'] not in ('tree_single_A','tree_single_B'):return dict(prop)
 if __package__:
  from .world_biomes import sample
  from .generate_art import triangulated_ground_height
 else:
  from world_biomes import sample
  from generate_art import triangulated_ground_height
 height=triangulated_ground_height(prop['x'],prop['z'],world)
 family=sample(world,prop['x'],prop['z'],height)['treeFamily']
 if family not in ('A','B','C','D'):raise ValueError('Authored woodland tree '+str(prop['id'])+' is in a treeless or unsupported biome; revise placement or climate')
 old=_catalog('kaykit',assets)[prop['model']+'.gltf'];model='WoodlandTree'+family
 new=_catalog('woodland',assets)[model+'.gltf']
 axis=[prop['scale']*(old['max'][i]-old['min'][i])/(new['max'][i]-new['min'][i]) for i in range(3)]
 return dict(prop,model=model,assetVendor='woodland',axisScale=axis,groundHeight=height)

def picking(prop):
 b=_catalog(prop.get('assetVendor','kaykit'))[prop['model']+'.gltf'];scale=prop.get('axisScale',[prop['scale']]*3);angle=math.radians(prop.get('yaw',0))
 x=(b['max'][0]-b['min'][0])*scale[0]/2;z=(b['max'][2]-b['min'][2])*scale[2]/2;c,s=abs(math.cos(angle)),abs(math.sin(angle))
 return dict(pickHalfX=c*x+s*z,pickHalfZ=s*x+c*z,pickRadius=math.hypot(x,z),pickHeight=(b['max'][1]-b['min'][1])*scale[1])

@lru_cache(maxsize=8)
def _trunk_points(model,vendor='kaykit'):
 if __package__:from .import_kaykit import Asset
 else:from import_kaykit import Asset
 path=Path(__file__).resolve().parents[1]/'game/assets/vendor'/('quaternius_nature/models' if vendor=='woodland' else 'kaykit/environment')/(model+'.gltf')
 asset=Asset.load(path);primitive=asset.doc['meshes'][0]['primitives'][0]
 if asset.doc.get('extras',{}).get('oathmereTreeParts',{}).get('Trunk')!=0:raise ValueError('Import split tree meshes before authoring harvest trees')
 points=asset.read(primitive['attributes']['POSITION']);indices=asset.read(primitive['indices'])
 return tuple(points[i[0]] for i in indices)

def trunk_picking(prop):
 vendor=prop.get('assetVendor','kaykit');b=_catalog(vendor)[prop['model']+'.gltf'];points=_trunk_points(prop['model'],vendor)
 cx=(b['min'][0]+b['max'][0])/2;cz=(b['min'][2]+b['max'][2])/2
 angle=math.radians(prop.get('yaw',0));c,s=math.cos(angle),math.sin(angle);scale=prop.get('axisScale',[prop['scale']]*3)
 return dict(pickTrunkHalfX=max(abs(c*(v[0]-cx)*scale[0]+s*(v[2]-cz)*scale[2]) for v in points),
  pickTrunkHalfZ=max(abs(-s*(v[0]-cx)*scale[0]+c*(v[2]-cz)*scale[2]) for v in points),
  pickTrunkHeight=(max(v[1] for v in points)-b['min'][1])*scale[1])

def promote(world,canonical_scenery):
 # The existing log item is shared by willow, oak and woodland gathering.
 def shared_log_text(value):
  if isinstance(value,dict):return {key:shared_log_text(part) for key,part in value.items()}
  if isinstance(value,list):return [shared_log_text(part) for part in value]
  if isinstance(value,str):return value.replace('willow logs','logs').replace('willow log','log').replace('Willow logs','Logs').replace('Willow log','Log')
  return value
 for key in ('items','stations','progression','localStories'):
  if key in world:world[key]=shared_log_text(world[key])
 for item in world.get('items',[]):
  if item['id']=='log':item.update(name='Logs',description='Freshly cut timber for fuel, repairs and village craftwork.')
 original=[r for r in world['resources'] if not r.get('harvestTree')]
 trees=[]
 for prop in world['dressing']:
  if prop['model'] not in ('tree_single_A','tree_single_B'):continue
  trees.append(dict(id=prop['id'],name='Woodland tree',kind='tree',x=prop['x'],z=prop['z'],capacity=3,respawnSeconds=45,
   collisionRadius=prop['radius'],introducedResourceRevision=3,harvestTree=True,visual='woodland'))
  visual=woodland_visual(prop,world)
  family=visual['model'].removeprefix('WoodlandTree')
  name='Pine tree' if family in ('A','B') else 'Mirebound tree' if family=='D' else 'Broadleaf tree'
  habitat=('Wind and thin soils favour this hardy pine.' if family in ('A','B') else 'The old mire wards have twisted its growth.' if family=='D' else 'Sheltered, moist ground supports this broad crown.')
  trees[-1].update(picking(visual),**trunk_picking(visual),name=name,examine=habitat+' Chop it for logs; new growth returns after a rest.')
 for prop in canonical_scenery:
  if prop['name']!='Oak tree':continue
  trees.append(dict(id=prop['id'],name='Oak tree',kind='tree',x=prop['x'],z=prop['z'],capacity=3,respawnSeconds=45,
   collisionRadius=prop['radius'],introducedResourceRevision=3,harvestTree=True,visual='village_oak',visualScale=prop['radius']/1.3,
   entityName='VillageOak_'+str(prop['id'])))
  scale=prop['radius']/1.3
  if __package__:from . import generate_art as art
  else:import generate_art as art
  mesh=art.Mesh();art.oak(mesh,0,0);vertices=[v for part in mesh.parts.values() for v in part]
  hx=max(abs(v[0]) for v in vertices)*scale;hz=max(abs(v[2]) for v in vertices)*scale
  trunk=[v for color,part in mesh.parts.items() if not color.startswith('leaf') for v in part]
  trees[-1].update(pickHalfX=hx,pickHalfZ=hz,pickRadius=math.hypot(hx,hz),pickHeight=max(v[1] for v in vertices)*scale,
   pickTrunkHalfX=max(abs(v[0]) for v in trunk)*scale,pickTrunkHalfZ=max(abs(v[2]) for v in trunk)*scale,
   pickTrunkHeight=max(v[1] for v in trunk)*scale,
   examine='An old village oak. Chop it for logs; the roots rest before new growth returns.')
 world['resources']=original+trees;world['resourceRevision']=max(3,world.get('resourceRevision',1))
 return world

def generate_village_oak(assets,world):
 if __package__:from . import generate_art as art
 else:import generate_art as art
 previous=art.ASSETS
 try:
  art.ASSETS=Path(assets);mesh=art.Mesh();art.oak(mesh,0,0)
  colors=mesh.save('VillageOak');entities=art.mesh_entities('VillageOak',colors,0)
  entities=entities.replace('parent = 0\n','parent = 0\nmesh_renderer = true\n')
  for color in colors:entities=entities.replace("name = 'VillageOak "+color+"'","name = '"+('Canopy_' if color.startswith('leaf') else 'Trunk_')+color+"'")
  folder=Path(assets)/'prefabs';folder.mkdir(parents=True,exist_ok=True)
  (folder/'VillageOak.prefab.toml').write_text("[scene]\nversion = 16\nkind = '3d'\nfeatures = ['meshes_3d','lighting_3d']\n[[entities]]\nname = 'VillageOak'\nposition = [0,0,0]\n"+entities,encoding='utf-8')
 finally:art.ASSETS=previous

def shore_records(world):
 records=[]
 for index,water in enumerate(world['water']):
  for i,(u,v) in enumerate(((.2,.25),(.35,.2),(.7,.25),(.8,.55),(.65,.75),(.25,.72),(.45,.82))):
   records.append(dict(id=95000+index*100+i,name='Water lilies',x=water['minX']+u*(water['maxX']-water['minX']),z=water['minZ']+v*(water['maxZ']-water['minZ']),radius=.35,
    examine='Lily pads float above deep water. These banks support the village wetlands.'))
   records[-1].update(picking(dict(model='waterlily_A',scale=3.6,yaw=i*41)),pickBaseY=-.068)
  for i,(x,z) in enumerate(((water['minX']+.35,water['minZ']+1.4),(water['maxX']-.35,water['maxZ']-1.4),(water['minX']+4,water['maxZ']-.35))):
   records.append(dict(id=95000+index*100+7+i,name='Bank plants',x=x,z=z,radius=.45,examine='Low wetland plants shelter the water edge. The old flood marks still rise above their leaves.'))
   records[-1].update(picking(dict(model='waterplant_A',scale=3.5,yaw=i*73)),pickBaseY=-.068+_catalog('kaykit')['waterplant_A.gltf']['min'][1]*3.5)
 return records
