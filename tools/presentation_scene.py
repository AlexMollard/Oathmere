"""Compose restrained woodland dressing and a readable, cool village atmosphere."""
import json
import math
from pathlib import Path

def atmosphere():
 # Last light under a bruised sky: a low ember sun, cold fill, mist lying on the ground.
 return dict(ambient=[.185,.200,.290],sun_direction=[-.62,.30,-.72],sun_color=[1.,.56,.34],sun_intensity=5.0,
             sky_horizon=[.40,.25,.25],sky_zenith=[.070,.082,.160],sky_void=[.05,.055,.07],
             fog_density=.020,fog_height_falloff=.55,fog_sun_scatter=.40,fog_max_opacity=.70,
             cloud_coverage=.40,cloud_speed=.004,volumetric_fog=True,volumetric_intensity=1.3,volumetric_anisotropy=.45)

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
 nature_manifest=Path(assets)/'vendor/quaternius_nature/import-manifest.json'
 if nature_manifest.is_file():bounds.update({('woodland',r['model']):r for r in json.loads(nature_manifest.read_text())['models']})
 result=[]
 def place(name,model,x,z,scale,yaw=0,plot=None,y=None,instanceKey=None,assetVendor='kaykit',tint=None,axisScale=None):
  b=bounds[(assetVendor,model+'.gltf')];cx=(b['min'][0]+b['max'][0])/2;cz=(b['min'][2]+b['max'][2])/2;angle=math.radians(yaw);c,s=math.cos(angle),math.sin(angle)
  sx,sy,sz=axisScale or [scale]*3
  result.append(dict(name=name,model=model+'.gltf',position=[x-(c*cx*sx+s*cz*sz),-b['min'][1]*sy if y is None else y,z-(-s*cx*sx+c*cz*sz)],scale=scale,axisScale=[sx,sy,sz],yaw=yaw,plot=plot,instanceKey=instanceKey,assetVendor=assetVendor,tint=tint))
 # Metric authored buildings and their canonical blocking props live in Village.
 # Background scenery never creates a new obstacle in the authoritative map.
 for water_index,water in enumerate(world['water']):
  suffix='' if water_index==0 else ' pond '+str(water['id'])
  for i,(u,v) in enumerate(((.2,.25),(.35,.2),(.7,.25),(.8,.55),(.65,.75),(.25,.72),(.45,.82))):
   place('KayKit water lily '+str(i)+suffix,'waterlily_A',water['minX']+u*(water['maxX']-water['minX']),water['minZ']+v*(water['maxZ']-water['minZ']),3.6,i*41,y=-.068)
  for i,(x,z) in enumerate(((water['minX']+.35,water['minZ']+1.4),(water['maxX']-.35,water['maxZ']-1.4),(water['minX']+4,water['maxZ']-.35))):
   place('KayKit bank plants '+str(i)+suffix,'waterplant_A',x,z,3.5,i*73,y=-.068)
 for prop in world.get('dressing',[])+world.get('densityFoliage',[])+world.get('compositionProps',[]):
  if prop['model'] in ('tree_single_A','tree_single_B'):
   if __package__:from .tree_interactions import woodland_visual
   else:from tree_interactions import woodland_visual
   prop=woodland_visual(prop,world,str(Path(assets).resolve()))
  model=prop['model'];scale=prop['scale'];x,z=prop['x'],prop['z']
  vendor=prop.get('assetVendor','kaykit')
  place(prop['name']+' '+str(prop['id']),model,x,z,scale,prop['yaw'],instanceKey=prop['id'],assetVendor=vendor,tint=prop.get('tint'),axisScale=prop.get('axisScale'),y=triangulated_ground_height(x,z,world)-bounds[(vendor,model+'.gltf')]['min'][1]*(prop.get('axisScale') or [scale]*3)[1]-prop.get('sink',0))
 return result

def _woodland_entities(assets,placement):
 """Use original per-part textures/alpha and identical anchored LOD transforms."""
 if __package__:
  from .geometry_lod import levels
  from .tree_interactions import _catalog
 else:
  from geometry_lod import levels
  from tree_interactions import _catalog
 relative=Path('vendor/quaternius_nature/models')/placement['model'];model=json.loads((assets/relative).read_text());lines=[]
 def entity(name,path,index,position,scale,material,document,visible=True,band=None):
  result=['','[[entities]]','name = '+json.dumps(name),'position = '+json.dumps(position),'euler = '+json.dumps([0,placement['yaw'],0]),'scale = '+json.dumps(scale),'mesh_renderer = true']
  if not visible:result+=['mesh_renderer_visible = false']
  result+=['[entities.mesh]',"kind = 'model'",'path = '+json.dumps('project://assets/'+path.as_posix()),'index = '+str(index),'[entities.material]']
  # The packs' summer greens are pulled down to the village's late, cold light.
  pbr=material.get('pbrMetallicRoughness',{});result+=['base_color = '+json.dumps([round(v*k,4) for v,k in zip(pbr.get('baseColorFactor',[1,1,1,1]),(.42,.34,.32,1))]),'roughness = 0.95','metallic = 0','receive_shadows = true']
  def texture(slot,value):
   image=document['images'][document['textures'][value['index']]['source']]['uri'];resolved=(assets/path.parent/image).resolve()
   if not resolved.is_relative_to(assets.resolve()) or not resolved.is_file():raise ValueError('Tree texture leaves the project or is missing')
   result.append(slot+' = '+json.dumps('project://assets/'+resolved.relative_to(assets.resolve()).as_posix()))
  if 'baseColorTexture' in pbr:texture('albedo',pbr['baseColorTexture'])
  if 'normalTexture' in material:texture('normal',material['normalTexture'])
  if 'COLOR_0' in document['meshes'][index]['primitives'][0]['attributes']:result+=['vertex_color = true']
  if material.get('alphaMode')=='MASK':result+=['alpha_mask = true','alpha_cutoff = '+str(material.get('alphaCutoff',.5))]
  if material.get('doubleSided'):result+=['double_sided = true']
  if band is not None:result+=['[entities.lod_level]','min_distance = '+str(band[0]),'max_distance = '+str(band[1])]
  return result
 for suffix,path,minimum,maximum in levels(relative):
  document=json.loads((assets/path).read_text())
  for role,index in document['extras']['oathmereTreeParts'].items():
   primitive=document['meshes'][index]['primitives'][0];material=document['materials'][primitive.get('material',0)]
   part=entity(role+'_'+str(placement['instanceKey'])+suffix,path,index,placement['position'],placement['axisScale'],material,document,band=(minimum,maximum))
   if role=='Canopy':part.insert(part.index('[entities.material]')+1,'foliage = true')
   lines+=part
 # A depleted resource uses one real cut trunk, independent of standing LOD.
 bounds=_catalog('woodland',str(assets.resolve()))[placement['model']];cut=Path('vendor/kaykit/environment/tree_single_A_cut.gltf');stump=_catalog('kaykit',str(assets.resolve()))[cut.name]
 sx,sy,sz=placement['axisScale'];px,py,pz=placement['position'];angle=math.radians(placement['yaw']);c,s=math.cos(angle),math.sin(angle)
 cx=(bounds['min'][0]+bounds['max'][0])/2;cz=(bounds['min'][2]+bounds['max'][2])/2;x=px+c*cx*sx+s*cz*sz;z=pz-s*cx*sx+c*cz*sz;ground=py+bounds['min'][1]*sy
 scale=.45/(stump['max'][1]-stump['min'][1]);cx=(stump['min'][0]+stump['max'][0])/2;cz=(stump['min'][2]+stump['max'][2])/2
 document=json.loads((assets/cut).read_text());material=document['materials'][document['meshes'][0]['primitives'][0].get('material',0)]
 lines+=entity('Stump_'+str(placement['instanceKey']),cut,0,[x-scale*(c*cx+s*cz),ground-stump['min'][1]*scale,z-scale*(-s*cx+c*cz)],[scale]*3,material,document,visible=False)
 return lines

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
   lines+=['','[[prefab_instances]]','name = '+json.dumps(resource['entityName']),'prefab = '+json.dumps(resource.get('prefab','VillageOak')),
    'position = '+json.dumps([resource['x'],resource.get('baseY',0),resource['z']]),'euler = '+json.dumps([0,resource.get('visualYaw',0),0]),'scale = '+json.dumps([resource['visualScale']]*3)]
 if __package__:from .geometry_lod import levels
 else:from geometry_lod import levels
 for p in placements(assets,world):
  if p['assetVendor']=='woodland':lines+=_woodland_entities(assets,p);continue
  kenney=p['assetVendor']=='kenney'
  relative=Path('vendor/kenney_nature/models' if kenney else 'vendor/kaykit/environment')/p['model'];g=json.loads((assets/relative).read_text());primitive=g['meshes'][0]['primitives'][0]
  material=g['materials'][primitive.get('material',0)];texture=material['pbrMetallicRoughness'].get('baseColorTexture');albedo=None
  if texture is not None:
   image=g['images'][g['textures'][texture['index']]['source']]['uri'];image_path=(assets/relative.parent/image).resolve()
   assert image_path.is_relative_to(assets.resolve()) and image_path.is_file()
   albedo='project://assets/'+image_path.relative_to(assets.resolve()).as_posix()
  foliage=kenney or any(word in p['model'] for word in ('tree','waterlily','waterplant'))
  tint=p['tint'] or ([.60,.72,.51,1] if foliage else [.76,.70,.61,1])
  tint=[round(v*.42,4) for v in tint[:3]]+[1]
  parts=g.get('extras',{}).get('oathmereTreeParts',{'Whole':0})
  if p['model'] in ('tree_single_A.gltf','tree_single_B.gltf') and parts!={'Trunk':0,'Canopy':1}:raise ValueError('Tree canopy import must precede scene generation')
  for suffix,model_path,minimum,maximum in levels(relative):
   for role,index in parts.items():
    name=(p['name'] if role=='Whole' else role+'_'+str(p['instanceKey']))+suffix
    part_tint=tint;part_albedo=albedo
    if role=='Canopy':
     palette=((.060,.072,.042,1),(.078,.086,.048,1),(.052,.066,.042,1),(.082,.080,.044,1))
     part_tint=palette[sum(map(ord,str(p['instanceKey'])))%len(palette)]
     part_albedo=None
    lines+=['','[[entities]]','name = '+json.dumps(name),'position = '+json.dumps(p['position']),'euler = '+json.dumps([0,p['yaw'],0]),'scale = '+json.dumps([p['scale']]*3),'mesh_renderer = true',
            '[entities.mesh]',"kind = 'model'",'path = '+json.dumps('project://assets/'+model_path.as_posix()),'index = '+str(index),'[entities.material]','base_color = '+json.dumps(part_tint)]
    if part_albedo is not None:lines.append('albedo = '+json.dumps(part_albedo))
    lines+=['roughness = '+str(.95 if kenney else .88),'metallic = 0','receive_shadows = true']
    if minimum or maximum:lines+=['[entities.lod_level]','min_distance = '+str(minimum),'max_distance = '+str(maximum)]
 village_lights=(('Inn doorway',[-8.80,1.85,-2.05],2.2,3),('Store doorway',[8.80,1.85,-3.95],2.2,3),('Cottage lantern',[.95,1.85,9.8],1.8,2.8),('Forge hearth',[13,.65,-4.0],.65,2.5),('Inn hearth',[-14.3,.7,-4.7],1.0,2.2))
 for name,position,intensity,radius in (*village_lights,*doorway_lights):
  lines+=['','[[entities]]','name = '+json.dumps('Warm '+name),'position = '+json.dumps(position),'[entities.point_light]','color = [1.0,0.55,0.23]','intensity = '+str(round(intensity*3,3)),'radius = '+str(round(radius*2,3)),'shadow = false']
 if __package__:from .ground_grass import scene_descriptor
 else:from ground_grass import scene_descriptor
 if __package__:from .world_landmarks import scene_additions as landmarks
 else:from world_landmarks import scene_additions as landmarks
 if __package__:from .village_props import scene_additions as village_props
 else:from village_props import scene_additions as village_props
 return '\n'.join(lines)+'\n'+scene_descriptor(world)+landmarks(world)+village_props(world)
