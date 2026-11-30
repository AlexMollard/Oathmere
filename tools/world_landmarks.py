"""Authored CC0 masonry landmarks with shared visual, collision and examine bounds."""
import hashlib,json,math,shutil
from pathlib import Path
if __package__:
 from . import generate_art as art
 from .import_kaykit import Asset,worlds,point
else:
 import generate_art as art
 from import_kaykit import Asset,worlds,point

ROOT=Path(__file__).resolve().parents[1]
SOURCE=ROOT/'third_party/kenney_castle/source'
PAGE='https://kenney.nl/assets/castle-kit'
ARCHIVE_SHA='921f3f73927bb23106cae34bc21d5ab4b033a9fc120475e96f714a406e3169df'
PINS={
 'tower-square-base':'996887e98957eeea2ba7b5d14f0d17877c91e4e99e1c5b8ee57d87b7f7c9d5e8',
 'tower-square-mid-open-simple':'aa95f69fd90b20c299628830a9abd635a48f440f25dbbe131fe3fdd003742c20',
 'tower-square-top':'5e98cdf2bf4d885edc3fa514719f80d63872e11c54ee629c11859223dad8489c',
 'wall-pillar':'22d359abfaa3cf3dc5a2fece09a108024a07a4e263b21a4a0689da0e630699ed',
}

def digest(data):return hashlib.sha256(data).hexdigest()
def write_json(path,value):path.parent.mkdir(parents=True,exist_ok=True);path.write_text(json.dumps(value,indent=2)+'\n')

def triangles(name):
 path=SOURCE/(name+'.glb')
 if digest(path.read_bytes())!=PINS[name]:raise ValueError('Source hash mismatch: '+name)
 asset=Asset.load(path);transforms,_=worlds(asset.doc)
 for index,transform in transforms.items():
  node=asset.doc['nodes'][index]
  if 'mesh' not in node:continue
  for primitive in asset.doc['meshes'][node['mesh']]['primitives']:
   if primitive.get('mode',4)!=4:raise ValueError('Landmark must use triangle primitives')
   positions=[point(transform,p) for p in asset.read(primitive['attributes']['POSITION'])]
   indices=[i[0] for i in asset.read(primitive['indices'])]
   for i in range(0,len(indices),3):yield [positions[j] for j in indices[i:i+3]]

def meshes_for(name):return ('stonedark','stone','stonelight') if name=='GreywatchBeacon' else ('stone',) if name=='WardenWestWard' else ('stonedark',)

def build_mesh(name):
 mesh=art.Mesh()
 parts=(('tower-square-base',2.4,0,'stonedark'),('tower-square-mid-open-simple',2.4,1.0099999904632568*2.4,'stone'),
        ('tower-square-top',2.4,(1.0099999904632568+.8781535625457764)*2.4,'stonelight')) if name=='GreywatchBeacon' else (
        ('wall-pillar',(2.1 if name=='WardenWestWard' else 1.65)/1.309999942779541,0,meshes_for(name)[0]),)
 for source,scale,base,color in parts:
  for triangle in triangles(source):mesh.triangle(*[(p[0]*scale,p[1]*scale+base,p[2]*scale) for p in triangle],color)
 return mesh


SITES=(
 (99200,'Greywatch broken beacon','GreywatchBeacon',-8,-72,'The old watch-beacon has no roof or ground entrance left. Its solid stone plinth carries the open remains of the lookout; Greywatch still keeps the names below.'),
 (99201,'Western ward pillar','WardenWestWard',16,-30,'A weathered masonry ward marks the western approach. Its partner faces it across the Warden clearing; the open ground between them remains a fighting space.'),
 (99202,'Eastern broken ward','WardenEastWard',43,-29,'The shorter eastern ward has lost its upper courses. The old boundary is still readable even where the protection failed.'),
)


def specifications(world):
 records=[]
 for identifier,title,name,x,z,examine in SITES:
  mesh=build_mesh(name);points=[p[:3] for part in mesh.parts.values() for p in part]
  lo=[min(p[i] for p in points) for i in range(3)];hi=[max(p[i] for p in points) for i in range(3)]
  corners=[art.triangulated_ground_height(x+dx,z+dz,world) for dx,dz in ((lo[0],lo[2]),(lo[0],hi[2]),(hi[0],lo[2]),(hi[0],hi[2]))]
  base=min(corners);half_x=max(abs(lo[0]),abs(hi[0]));half_z=max(abs(lo[2]),abs(hi[2]))
  records.append(dict(id=identifier,kind='prop',name=title,examine=examine,x=x,z=z,radius=math.hypot(half_x,half_z),blocksMovement=True,
   pickHalfX=half_x,pickHalfZ=half_z,pickBaseY=base+lo[1],pickHeight=hi[1]-lo[1],model=name,worldLandmark=True,composition=True))
 return records


def compose(world):
 # These fixed identities survive every full world regeneration. The old stone
 # memorial, trees, roads, terrain samples and resident routines stay untouched.
 world['worldLandmarks']=specifications(world)
 world['landmarks']=[p for p in world.get('landmarks',[]) if not p.get('worldLandmark')]
 approaches={99200:(-8,-75.2),99201:(18,-30),99202:(40.5,-29)}
 for p in world['worldLandmarks']:
  x,z=approaches[p['id']]
  world['landmarks'].append(dict(name=p['name'],x=x,z=z,description=p['examine'],target=p['id'],worldLandmark=True))
 return world


def generate(assets,world):
 assets=Path(assets);old_assets=art.ASSETS;art.ASSETS=assets;models=[]
 try:
  for record in world.get('worldLandmarks',[]):
   name=record['model'];mesh=build_mesh(name);mesh.save(name)
   gltf=assets/'models'/f'{name}.gltf';doc=json.loads(gltf.read_text())
   doc['asset']['generator']='Oathmere derivative of Kenney Castle Kit 2.0 (CC0)'
   doc['extras']={'sourceArchiveSha256':ARCHIVE_SHA,'derivative':'Preserve nondegenerate source triangles and winding; omit exact zero-area source faces (two in the original crown and pillar); bake node transforms and metric scale; recalculate flat face normals; replace palette atlas UVs with dominant-face planar projection at 2m repeat using existing weathered Poly Haven stone.'}
   write_json(gltf,doc)
   for image in doc.get('images',[]):
    destination=(gltf.parent/image['uri']).resolve();source=ROOT/'game/assets/vendor/polyhaven'/Path(image['uri']).name
    if destination!=source.resolve():
     destination.parent.mkdir(parents=True,exist_ok=True);shutil.copyfile(source,destination)
   models.append(dict(model=name+'.gltf',sha256=digest(gltf.read_bytes()),binarySha256=digest(gltf.with_suffix('.bin').read_bytes()),triangles=sum(len(p)//3 for p in mesh.parts.values())))
 finally:art.ASSETS=old_assets
 vendor=assets/'vendor/kenney_castle';vendor.mkdir(parents=True,exist_ok=True)
 shutil.copyfile(SOURCE.parent/'License.txt',vendor/'License.txt')
 (vendor/'CREDITS.txt').write_text('Castle Kit 2.0 by Kenney (CC0)\n'+PAGE+'\nWeathered stone derivatives by Oathmere; source geometry retained, palette atlas replaced with existing CC0 Poly Haven medieval_blocks_03 at 2m repeat.\n')
 write_json(vendor/'import-manifest.json',{'source':PAGE,'author':'Kenney','license':'CC0-1.0','archiveSha256':ARCHIVE_SHA,'sourceModels':PINS,'models':models})
 return models


def scene_additions(world):
 lines=[]
 for record in world.get('worldLandmarks',[]):
  name=record['model']
  for index,color in enumerate(meshes_for(name)):
   lines+=['[[entities]]','name = '+json.dumps(record['name']+' / '+color),'position = '+json.dumps([record['x'],record['pickBaseY'],record['z']]),'mesh_renderer = true','[entities.mesh]',"kind = 'model'",'path = '+json.dumps('project://assets/models/'+name+'.gltf'),'index = '+str(index),'[entities.material]','base_color = '+json.dumps([*art.material_color(color),1]),'albedo = '+json.dumps('project://assets/'+art.texture_uri(color)),'roughness = 0.93','metallic = 0','receive_shadows = true','']
 return '\n'.join(lines).rstrip()+'\n' if lines else ''


