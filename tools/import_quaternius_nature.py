"""Import hash-curated CC0 tree LODs offline into stable gameplay tree bounds."""
import argparse
import copy
import hashlib
import io
import json
from pathlib import Path
import re
import struct

import numpy as np
from PIL import Image

if __package__:
 from .import_kaykit import Asset,Document,worlds
else:
 from import_kaykit import Asset,Document,worlds

# Bark never fills enough of the screen to show more, and a browser holds 256 MB of textures in all.
BARK_SIZE=1024
ROOT=Path(__file__).resolve().parents[1]
ROLES={'Bark_NormalTree':'Trunk','Leaves_Pine':'Canopy','Leaves_NormalTree':'Canopy','Bark_TwistedTree':'Trunk','Leaves_TwistedTree':'Canopy'}
KINDS={'POSITION':'VEC3','NORMAL':'VEC3','TANGENT':'VEC4','TEXCOORD_0':'VEC2','TEXCOORD_1':'VEC2','COLOR_0':None}


def digest(data):return hashlib.sha256(data).hexdigest()


def safe_path(root,relative):
 if not isinstance(relative,str) or not relative or any(c in relative for c in ('\\',':','%','?','#')) or Path(relative).is_absolute():raise ValueError('Unsafe curated source path')
 result=(root/relative).resolve()
 if not result.is_relative_to(root.resolve()):raise ValueError('Source path escapes curated root')
 return result


def shrink(data):
 with Image.open(io.BytesIO(data)) as image:
  if max(image.size)<=BARK_SIZE:return data
  size=[max(1,side*BARK_SIZE//max(image.size)) for side in image.size];out=io.BytesIO();image.resize(size,Image.Resampling.BOX).save(out,'PNG',optimize=True);return out.getvalue()


def bounds(points):return dict(min=np.min(points,axis=0).tolist(),max=np.max(points,axis=0).tolist())


def read_attribute(asset,index):
 # Asset.read protects the underlying allocation. Also enforce glTF's declared
 # view boundary so malformed offsets cannot borrow adjacent attribute bytes.
 accessor=asset.doc['accessors'][index];view=asset.doc['bufferViews'][accessor['bufferView']]
 width={'SCALAR':1,'VEC2':2,'VEC3':3,'VEC4':4}[accessor['type']]
 size={5121:1,5123:2,5125:4,5126:4}[accessor['componentType']];element=width*size
 count=accessor['count'];start=view.get('byteOffset',0);offset=accessor.get('byteOffset',0);stride=view.get('byteStride',element)
 limit=asset.doc['buffers'][view['buffer']]['byteLength']
 if count<=0 or start<0 or offset<0 or stride<element or view['byteLength']<0 or start+view['byteLength']>limit or limit>len(asset.buffers[view['buffer']]) or offset+(count-1)*stride+element>view['byteLength']:raise ValueError('Accessor exceeds declared tree buffer view')
 return asset.read(index)


def prepare(root,path,listed,target,runtime,textures,roles):
 raw=path.read_bytes();doc=json.loads(raw)
 if doc.get('asset',{}).get('version')!='2.0' or doc.get('skins') or doc.get('animations') or doc.get('extensionsRequired'):raise ValueError('Expected static core glTF 2.0 tree')
 for item in doc.get('buffers',[])+doc.get('images',[]):
  if 'uri' not in item:raise ValueError('Embedded dependencies are not supported')
  dependency=safe_path(root,(path.parent/item['uri']).relative_to(root).as_posix())
  if dependency not in listed:raise ValueError('Unlisted source dependency: '+str(item['uri']))
 asset=Asset.load(path)
 try:
  # Validate the active hierarchy before using the shared transform helper.
  active=set();visiting=set()
  def visit(index):
   if index in visiting or index in active:raise ValueError('Cyclic or multiply-parented source tree')
   visiting.add(index)
   node=doc['nodes'][index]
   for child in node.get('children',[]):visit(child)
   visiting.remove(index);active.add(index)
  for index in doc['scenes'][doc.get('scene',0)]['nodes']:visit(index)
  matrices,_=worlds(doc)
  owners=[index for index in active if 'mesh' in doc['nodes'][index]]
  if len(owners)!=1:raise ValueError('Expected one active tree mesh')
  owner=owners[0];matrix=np.array(matrices[owner],dtype=float).reshape((4,4),order='F')
  if not np.isfinite(matrix).all() or not np.array_equal(matrix[3],[0,0,0,1]) or np.linalg.det(matrix[:3,:3])<=0:raise ValueError('Expected positive affine source transform')
  parts={}
  for primitive in doc['meshes'][doc['nodes'][owner]['mesh']]['primitives']:
   material=doc['materials'][primitive['material']];role=roles.get(material.get('name'))
   if role is None or role in parts or primitive.get('mode',4)!=4 or 'indices' not in primitive:raise ValueError('Expected one indexed triangle primitive per semantic role')
   attributes=primitive['attributes']
   if not {'POSITION','NORMAL','TEXCOORD_0'}<=attributes.keys() or attributes.keys()-KINDS.keys():raise ValueError('Unexpected tree attributes')
   rows={key:read_attribute(asset,index)for key,index in attributes.items()};count=len(rows['POSITION'])
   for key,index in attributes.items():
    accessor=doc['accessors'][index];kind=KINDS[key]
    if (kind and accessor['type']!=kind) or (key=='COLOR_0' and accessor['type']not in ('VEC3','VEC4')) or len(rows[key])!=count or not np.isfinite(rows[key]).all():raise ValueError('Invalid tree vertex data')
    if key in ('POSITION','NORMAL','TANGENT') and accessor['componentType']!=5126:raise ValueError('Geometric tree attributes must be float32')
   accessor=doc['accessors'][primitive['indices']]
   if accessor['type']!='SCALAR' or accessor['componentType']not in (5121,5123,5125) or accessor.get('normalized'):raise ValueError('Invalid tree indices')
   indices=[int(row[0])for row in read_attribute(asset,primitive['indices'])]
   if not indices or len(indices)%3 or min(indices)<0 or max(indices)>=count:raise ValueError('Invalid tree triangle indices')
   points=np.array(rows['POSITION'])@matrix[:3,:3].T+matrix[:3,3]
   parts[role]=(primitive,material,rows,indices,points)
  if set(parts)!={'Trunk','Canopy'}:raise ValueError('Missing tree semantic role')
 except (KeyError,IndexError,TypeError,RecursionError,struct.error)as error:raise ValueError('Malformed tree source')from error
 source_points=np.concatenate([part[4][part[3]]for part in parts.values()]);source_bounds=bounds(source_points)
 lower=np.array(target['min'],dtype=float);upper=np.array(target['max'],dtype=float)
 source_min=np.array(source_bounds['min']);span=np.array(source_bounds['max'])-source_min
 if lower.shape!=(3,) or upper.shape!=(3,) or not np.isfinite([lower,upper]).all() or np.any(upper<=lower) or np.any(span<=0):raise ValueError('Degenerate or invalid metric bounds')
 scale=(upper-lower)/span;linear=np.diag(scale)@matrix[:3,:3];normal_matrix=np.linalg.inv(linear).T
 result=Document();result.doc['asset']['generator']='Oathmere offline Quaternius tree adapter'
 result.doc['materials']=[];result.doc['images']=copy.deepcopy(doc.get('images',[]));result.doc['textures']=copy.deepcopy(doc.get('textures',[]))
 if 'samplers'in doc:result.doc['samplers']=copy.deepcopy(doc['samplers'])
 for image in result.doc['images']:
  dependency=safe_path(root,(path.parent/image['uri']).relative_to(root).as_posix());image_bytes=dependency.read_bytes()
  if not image_bytes.startswith(b'\x89PNG\r\n\x1a\n'):raise ValueError('Expected original PNG tree textures')
  with Image.open(io.BytesIO(image_bytes))as source_image:
   if source_image.format!='PNG':raise ValueError('Invalid PNG tree texture')
   source_image.verify()
  name=dependency.stem+'-'+digest(image_bytes)[:16]+'.png';textures[name]=shrink(image_bytes) if dependency.stem.startswith('Bark') else image_bytes;image['uri']='../textures/'+name
 role_records=[];all_points=[]
 for role in ('Trunk','Canopy'):
  primitive,material,rows,indices,points=parts[role];export=copy.deepcopy(primitive);export['attributes']={};export['material']=len(result.doc['materials'])
  material=copy.deepcopy(material);material['name']=runtime+'_'+material['name']
  if role=='Canopy':material.setdefault('extras',{})['foliage']=True
  result.doc['materials'].append(material)
  for key,index in primitive['attributes'].items():
   values=rows[key];template=doc['accessors'][index]
   if key=='POSITION':values=(points-source_min)*scale+lower
   elif key in ('NORMAL','TANGENT'):
    values=np.array(values,dtype=float);xyz=values[:,:3]@(normal_matrix if key=='NORMAL' else linear).T
    lengths=np.linalg.norm(xyz,axis=1)
    if not np.isfinite(lengths).all() or np.any(lengths<1e-12):raise ValueError('Invalid transformed direction')
    xyz/=lengths[:,None];values=xyz if key=='NORMAL' else np.column_stack((xyz,values[:,3]))
   if not np.isfinite(values).all() or template['componentType']==5126 and np.any(np.abs(values)>np.finfo(np.float32).max):raise ValueError('Transformed attribute exceeds finite float32')
   if template['componentType']==5121:
    while len(result.binary)%4:result.binary.append(0)
    offset=len(result.binary)
    for row in values:result.binary.extend(bytes(row))
    view=len(result.doc['bufferViews']);result.doc['bufferViews'].append(dict(buffer=0,byteOffset=offset,byteLength=len(result.binary)-offset))
    result.doc['accessors'].append(dict(bufferView=view,componentType=5121,type=template['type'],count=len(values)));new_index=len(result.doc['accessors'])-1
   else:new_index=result.accessor(values,template['type'],template['componentType'],key=='POSITION')
   if template.get('normalized'):result.doc['accessors'][new_index]['normalized']=True
   export['attributes'][key]=new_index
  export['indices']=result.accessor([(i,)for i in indices],'SCALAR',doc['accessors'][primitive['indices']]['componentType'] if doc['accessors'][primitive['indices']]['componentType']!=5121 else 5123)
  result.doc['meshes'].append(dict(name=role,primitives=[export]));result.doc['nodes'].append(dict(name=role,mesh=len(result.doc['meshes'])-1))
  # Report float32 positions actually serialized, and only indexed geometry.
  positions=np.array((points-source_min)*scale+lower,dtype=np.float32)[indices];all_points.extend(positions.tolist())
  role_records.append(dict(role=role,mesh=len(role_records),triangles=len(indices)//3,vertices=len(points),**bounds(positions)))
 result.doc['scene']=0;result.doc['scenes']=[dict(nodes=[0,1])]
 result.doc['buffers']=[dict(uri=runtime+'.bin',byteLength=len(result.binary))]
 result.doc['extras']={'oathmereTreeParts':{'Trunk':0,'Canopy':1}}
 record=dict(model=runtime+'.gltf',source=path.relative_to(root).as_posix(),sourceSha256=digest(raw),sourceBounds=source_bounds,parts=role_records,**bounds(all_points))
 record['triangles']=sum(p['triangles']for p in role_records)
 return result,record


def run(staging,output,bounds_manifest=None):
 root=Path(staging).resolve();output=Path(output);manifest=json.loads((root/'source-manifest.json').read_text())
 if manifest.get('version')!=1 or not 1<=len(manifest.get('files',[]))<=128:raise ValueError('Invalid curated manifest')
 listed={}
 for entry in manifest['files']:
  path=safe_path(root,entry['path'])
  if path in listed or not re.fullmatch('[0-9a-f]{64}',entry['sha256']):raise ValueError('Duplicate or invalid source hash')
  if not path.is_file() or path.stat().st_size>64*1024*1024 or digest(path.read_bytes())!=entry['sha256']:raise ValueError('Curated source hash mismatch: '+entry['path'])
  listed[path]=entry['sha256']
 license_path=safe_path(root,manifest['license']['path']);license_bytes=license_path.read_bytes()
 if listed.get(license_path)!=manifest['license']['sha256'] or not(b'CC0'in license_bytes or b'Creative Commons Zero'in license_bytes):raise ValueError('Reviewed CC0 license mismatch')
 catalog={r['model']:r for r in json.loads(Path(bounds_manifest or ROOT/'game/assets/vendor/kaykit/import-manifest.json').read_text())['environmentBounds']}
 prepared=[];textures={};names=set()
 for family in manifest['families']:
  runtime=family['runtime']
  if not re.fullmatch('WoodlandTree[A-Z]',runtime) or runtime in names or len(family['levels'])!=3:raise ValueError('Invalid tree family')
  names.add(runtime)
  materials=family.get('materials')
  if materials is not None and (set(materials)!={'Trunk','Canopy'} or any(not isinstance(name,str) or not name for name in materials.values()) or len(set(materials.values()))!=2):raise ValueError('Invalid explicit tree material roles')
  roles={name:role for role,name in materials.items()}if materials is not None else ROLES
  for level,relative in enumerate(family['levels']):
   path=safe_path(root,relative)
   if path not in listed or path.suffix!='.gltf':raise ValueError('Unlisted tree source')
   try:target=catalog[family['boundsModel']]
   except KeyError as error:raise ValueError('Missing legacy tree bounds')from error
   prepared.append(prepare(root,path,listed,target,runtime+(''if level==0 else '_Lod'+str(level)),textures,roles))
 if not prepared:raise ValueError('No curated tree families')
 vendor=output/'assets/vendor/quaternius_nature';models=vendor/'models';models.mkdir(parents=True,exist_ok=True)
 for name,data in sorted(textures.items()):
  path=vendor/'textures'/name;path.parent.mkdir(exist_ok=True);path.write_bytes(data)
 records=[]
 for document,record in prepared:
  data=(json.dumps(document.doc,sort_keys=True,separators=(',',':'))+'\n').encode();binary=bytes(document.binary)
  (models/record['model']).write_bytes(data);(models/Path(record['model']).with_suffix('.bin')).write_bytes(binary)
  records.append(dict(**record,gltfSha256=digest(data),binarySha256=digest(binary)))
 (vendor/'License.txt').write_bytes(license_bytes)
 (vendor/'provenance.json').write_text(json.dumps(manifest,indent=2)+'\n',encoding='utf-8')
 report=dict(source=manifest['source'],license='CC0-1.0',sourceManifestSha256=digest((root/'source-manifest.json').read_bytes()),models=records,
  adapter='Bake active positive affine transforms; normalize each LOD to legacy metric bounds; inverse-transpose normals and forward tangents; preserve UVs/colors/indices, leaf PNG bytes and texture roles; bark halves to 1024.')
 (vendor/'import-manifest.json').write_text(json.dumps(report,indent=2)+'\n',encoding='utf-8')
 return report


if __name__=='__main__':
 parser=argparse.ArgumentParser(description=__doc__)
 parser.add_argument('--staging',type=Path,default=ROOT/'third_party/quaternius_nature')
 parser.add_argument('--output',type=Path,default=ROOT/'game')
 parser.add_argument('--bounds-manifest',type=Path)
 args=parser.parse_args();print(json.dumps(run(args.staging,args.output,args.bounds_manifest),indent=2))
