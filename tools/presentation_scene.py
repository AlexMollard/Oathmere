"""Compose restrained woodland dressing and a readable, cool village atmosphere."""
import json
import math
from pathlib import Path

def atmosphere():
 return dict(ambient=[.13,.16,.20],sun_direction=[-.60,.45,-.65],sun_color=[1.,.87,.70],sun_intensity=1.85,
             sky_horizon=[.31,.33,.36],sky_zenith=[.09,.15,.23],sky_void=[.10,.13,.11],
             fog_density=.0025,fog_height_falloff=.11,fog_sun_scatter=.45,fog_max_opacity=.55,
             cloud_coverage=.48,cloud_speed=.003,volumetric_fog=True,volumetric_intensity=.8,volumetric_anisotropy=.3)

def scene_preamble():
 a=atmosphere();lines=['[scene]',"version = 16","kind = '3d'","features = ['meshes_3d','lighting_3d']",'[environment]']
 for key in ('ambient','sun_direction','sun_color','sun_intensity','sky_horizon','sky_zenith','sky_void'):lines.append(key+' = '+json.dumps(a[key]))
 lines+=['','[[entities]]',"name = 'Oathmere Client'",'position = [0,0,0]','[[entities.scripts]]',"type = 'OathmereClient'",'',
         '[[entities]]',"name = 'Willowmere cold sky and warm hearths'",'[entities.sky]']
 for key,value in dict(horizon_color=a['sky_horizon'],zenith_color=a['sky_zenith'],ground_color=a['sky_void'],ambient_color=a['ambient'],physical_sky=False,turbidity=2.3,**{k:v for k,v in a.items() if k.startswith(('fog_','cloud_','volumetric_'))}).items():lines.append(key+' = '+json.dumps(value))
 return '\n'.join(lines)+'\n'

def placements(assets,world):
 if not (Path(assets)/'vendor/kaykit/import-manifest.json').is_file():return []
 if __package__:
  from .generate_art import landscape_height,triangulated_ground_height
 else:
  try:from generate_art import landscape_height,triangulated_ground_height
  except ModuleNotFoundError as error:
   if error.name!='generate_art':raise
   from tools.generate_art import landscape_height,triangulated_ground_height
 bounds={('kaykit',r['model']):r for r in json.loads((Path(assets)/'vendor/kaykit/import-manifest.json').read_text())['environmentBounds']}
 kenney_manifest=Path(assets)/'vendor/kenney_nature/import-manifest.json'
 if kenney_manifest.is_file():bounds.update({('kenney',r['model']):r for r in json.loads(kenney_manifest.read_text())['models']})
 result=[]
 def place(name,model,x,z,scale,yaw=0,plot=None,y=None,instanceKey=None,assetVendor='kaykit',tint=None):
  b=bounds[(assetVendor,model+'.gltf')];cx=(b['min'][0]+b['max'][0])/2;cz=(b['min'][2]+b['max'][2])/2;angle=math.radians(yaw);c,s=math.cos(angle),math.sin(angle)
  result.append(dict(name=name,model=model+'.gltf',position=[x-scale*(c*cx+s*cz),-b['min'][1]*scale if y is None else y,z-scale*(-s*cx+c*cz)],scale=scale,yaw=yaw,plot=plot,instanceKey=instanceKey,assetVendor=assetVendor,tint=tint))
 # Metric authored buildings and their canonical blocking props live in Village.
 # Background scenery never creates a new obstacle in the authoritative map.
 for water_index,water in enumerate(world['water']):
  suffix='' if water_index==0 else ' pond '+str(water['id'])
  for i,(u,v) in enumerate(((.2,.25),(.35,.2),(.7,.25),(.8,.55),(.65,.75),(.25,.72),(.45,.82))):
   place('KayKit water lily '+str(i)+suffix,'waterlily_A',water['minX']+u*(water['maxX']-water['minX']),water['minZ']+v*(water['maxZ']-water['minZ']),3.6,i*41,y=-.068)
  for i,(x,z) in enumerate(((water['minX']+.35,water['minZ']+1.4),(water['maxX']-.35,water['maxZ']-1.4),(water['minX']+4,water['maxZ']-.35))):
   place('KayKit bank plants '+str(i)+suffix,'waterplant_A',x,z,3.5,i*73,y=-.068)
 for prop in world.get('dressing',[])+world.get('densityFoliage',[])+world.get('compositionProps',[]):
  model=prop['model'];scale=prop['scale'];x,z=prop['x'],prop['z']
  vendor=prop.get('assetVendor','kaykit')
  place(prop['name']+' '+str(prop['id']),model,x,z,scale,prop['yaw'],instanceKey=prop['id'],assetVendor=vendor,tint=prop.get('tint'),y=triangulated_ground_height(x,z,world)-bounds[(vendor,model+'.gltf')]['min'][1]*scale-prop.get('sink',0))
 return result

def scene_additions(assets,world):
 assets=Path(assets);lines=[]
 if __package__:
  from .house_interiors import rotate_for_door
 else:
  from house_interiors import rotate_for_door
 doorway_lights=[]
 for building in world['buildings']:
  identifier=building['id'];position=[(building['minX']+building['maxX'])/2,building.get('baseHeight',0),(building['minZ']+building['maxZ'])/2]
  lines+=['','[[prefab_instances]]','name = '+json.dumps('House_'+str(identifier)),
          'prefab = '+json.dumps('WillowmereHouse'+str(identifier)),
          'position = '+json.dumps(position),'euler = [0,0,0]','scale = [1,1,1]']
  if 310<=identifier<=316 and building.get('enterable'):
   offset=rotate_for_door((-.95,1.85,3.21),building.get('facing','north'))
   doorway_lights.append((building['name']+' doorway',[a+b for a,b in zip(position,offset)],1.55,2.75))
 for resource in world['resources']:
  if resource.get('visual')=='village_oak':
   lines+=['','[[prefab_instances]]','name = '+json.dumps(resource['entityName']),'prefab = "VillageOak"',
    'position = '+json.dumps([resource['x'],0,resource['z']]),'euler = [0,0,0]','scale = '+json.dumps([resource['visualScale']]*3)]
 if __package__:from .geometry_lod import levels
 else:from geometry_lod import levels
 for p in placements(assets,world):
  kenney=p['assetVendor']=='kenney'
  relative=Path('vendor/kenney_nature/models' if kenney else 'vendor/kaykit/environment')/p['model'];g=json.loads((assets/relative).read_text());primitive=g['meshes'][0]['primitives'][0]
  material=g['materials'][primitive.get('material',0)];texture=material['pbrMetallicRoughness'].get('baseColorTexture');albedo=None
  if texture is not None:
   image=g['images'][g['textures'][texture['index']]['source']]['uri'];image_path=(assets/relative.parent/image).resolve()
   assert image_path.is_relative_to(assets.resolve()) and image_path.is_file()
   albedo='project://assets/'+image_path.relative_to(assets.resolve()).as_posix()
  foliage=kenney or any(word in p['model'] for word in ('tree','waterlily','waterplant'))
  tint=p['tint'] or ([.60,.72,.51,1] if foliage else [.76,.70,.61,1])
  if len(tint)==3:tint=[*tint,1]
  parts=g.get('extras',{}).get('oathmereTreeParts',{'Whole':0})
  if p['model'] in ('tree_single_A.gltf','tree_single_B.gltf') and parts!={'Trunk':0,'Canopy':1}:raise ValueError('Tree canopy import must precede scene generation')
  for suffix,model_path,minimum,maximum in levels(relative):
   for role,index in parts.items():
    name=(p['name'] if role=='Whole' else role+'_'+str(p['instanceKey']))+suffix
    part_tint=tint;part_albedo=albedo
    if role=='Canopy':
     palette=((.12,.17,.085,1),(.15,.20,.10,1),(.10,.15,.08,1),(.14,.18,.09,1))
     part_tint=palette[sum(map(ord,str(p['instanceKey'])))%len(palette)]
     part_albedo=None
    lines+=['','[[entities]]','name = '+json.dumps(name),'position = '+json.dumps(p['position']),'euler = '+json.dumps([0,p['yaw'],0]),'scale = '+json.dumps([p['scale']]*3),'mesh_renderer = true',
            '[entities.mesh]',"kind = 'model'",'path = '+json.dumps('project://assets/'+model_path.as_posix()),'index = '+str(index),'[entities.material]','base_color = '+json.dumps(part_tint)]
    if part_albedo is not None:lines.append('albedo = '+json.dumps(part_albedo))
    lines+=['roughness = '+str(.95 if kenney else .88),'metallic = 0','receive_shadows = true']
    if minimum or maximum:lines+=['[entities.lod_level]','min_distance = '+str(minimum),'max_distance = '+str(maximum)]
 village_lights=(('Inn doorway',[-8.80,1.85,-2.05],2.2,3),('Store doorway',[8.80,1.85,-3.95],2.2,3),('Cottage lantern',[.95,1.85,9.8],1.8,2.8),('Forge hearth',[13,.65,-4.0],.65,2.5),('Inn hearth',[-14.3,.7,-4.7],1.0,2.2))
 for name,position,intensity,radius in (*village_lights,*doorway_lights):
  lines+=['','[[entities]]','name = '+json.dumps('Warm '+name),'position = '+json.dumps(position),'[entities.point_light]','color = [1.0,0.55,0.23]','intensity = '+str(intensity),'radius = '+str(radius),'shadow = false']
 if __package__:from .ground_grass import scene_descriptor
 else:from ground_grass import scene_descriptor
 if __package__:from .world_landmarks import scene_additions as landmarks
 else:from world_landmarks import scene_additions as landmarks
 return '\n'.join(lines)+'\n'+scene_descriptor(world)+landmarks(world)
