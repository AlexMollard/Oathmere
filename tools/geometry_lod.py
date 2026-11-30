"""Build reviewed low-detail static geometry; keep collision and interaction assets intact."""
from __future__ import annotations
import collections
import copy
import hashlib
import json
import math
import os
from pathlib import Path
import struct

try:
 from .import_kaykit import Asset
except ImportError:
 from import_kaykit import Asset

TREE_DISTANCE=48.0
TREE_SOURCE=Path('vendor/kaykit/environment/tree_single_B.gltf')
TREE_TARGET=Path('models/WoodlandTreeB_Lod1.gltf')


def _bounds(points):
 return tuple(min(p[k] for p in points) for k in range(3)),tuple(max(p[k] for p in points) for k in range(3))


def _faces(indices,positions):
 result=[];seen=set()
 for start in range(0,len(indices),3):
  ids=indices[start:start+3];face=tuple(positions[i] for i in ids)
  if len(set(face))<3:continue
  a,b,c=face;u=[b[k]-a[k] for k in range(3)];v=[c[k]-a[k] for k in range(3)]
  cross=(u[1]*v[2]-u[2]*v[1],u[2]*v[0]-u[0]*v[2],u[0]*v[1]-u[1]*v[0])
  if sum(n*n for n in cross)<1e-14:continue
  key=min(face,face[1:]+face[:1],face[2:]+face[:2])
  if key in seen:continue
  seen.add(key);result.append(tuple(ids))
 return result


def _edges(faces,positions):
 return collections.Counter(tuple(sorted((positions[face[k]],positions[face[(k+1)%3]]))) for face in faces for k in range(3))


def _normal(face,positions):
 a,b,c=(positions[i] for i in face);u=[b[k]-a[k] for k in range(3)];v=[c[k]-a[k] for k in range(3)]
 return (u[1]*v[2]-u[2]*v[1],u[2]*v[0]-u[0]*v[2],u[0]*v[1]-u[1]*v[0])


def simplify_canopy(positions,indices):
 """Cluster this reviewed continuous canopy without adding holes or losing bounds.

 All original attribute seams remain distinct. Representatives are source points,
 biased toward extrema, and every connected surface is checked before acceptance.
 This is deliberately not applied to arbitrary model content or skinned geometry.
 """
 original=_faces(indices,positions);minimum,maximum=_bounds([positions[i] for i in indices]);cells=6
 groups=collections.defaultdict(list)
 for index in sorted(set(indices)):
  key=tuple(round((positions[index][k]-minimum[k])/max(1e-7,maximum[k]-minimum[k])*cells) for k in range(3))
  groups[key].append(index)
 mapped=list(positions)
 for group in groups.values():
  mean=tuple(sum(positions[i][k] for i in group)/len(group) for k in range(3))
  extreme=lambda i:sum(positions[i][k] in (minimum[k],maximum[k]) for k in range(3))
  representative=min(group,key=lambda i:(-extreme(i),sum((positions[i][k]-mean[k])**2 for k in range(3)),i))
  for index in group:mapped[index]=positions[representative]
 faces=_faces(indices,mapped);source_edges=_edges(original,positions);edges=_edges(faces,mapped)
 diagonal=math.dist(minimum,maximum)
 displacement=max(math.dist(positions[i],mapped[i]) for i in indices)
 if not faces or any(count>2 for count in edges.values()):raise ValueError('LOD would create non-manifold geometry')
 if sum(count==1 for count in edges.values())>sum(count==1 for count in source_edges.values()):raise ValueError('LOD would open a surface')
 point_map={positions[index]:mapped[index] for index in indices}
 boundary={tuple(sorted((point_map[a],point_map[b]))) for (a,b),count in source_edges.items() if count==1}
 if any(count==1 and edge not in boundary for edge,count in edges.items()):raise ValueError('LOD would add a new boundary')
 if any(sum(a*b for a,b in zip(_normal(face,positions),_normal(face,mapped)))<=0 for face in faces):raise ValueError('LOD would invert a face')
 if _bounds([mapped[i] for face in faces for i in face])!=(minimum,maximum):raise ValueError('LOD would lose silhouette extrema')
 if displacement>diagonal*.085:raise ValueError('LOD exceeds reviewed displacement bound')
 return mapped,[i for face in faces for i in face],dict(sourceTriangles=len(original),triangles=len(faces),maxDisplacement=displacement,diagonal=diagonal)


def build_tree_lod(source,destination):
 """Rebuild the one reviewed tree derivative; return metadata for source checks."""
 source=Path(source);destination=Path(destination);asset=Asset.load(source);doc=copy.deepcopy(asset.doc)
 if doc.get('extras',{}).get('oathmereTreeParts')!={'Trunk':0,'Canopy':1} or len(doc['meshes'])!=2:
  raise ValueError('Expected reviewed split Woodland Tree B')
 binary=bytearray();accessors=[];views=[];meshes=[];stats=[]
 def append(rows,template):
  while len(binary)%4:binary.append(0)
  offset=len(binary);fmt={5126:'f',5125:'I',5123:'H',5121:'B'}[template['componentType']]
  for row in rows:binary.extend(struct.pack('<'+fmt*len(row),*row))
  views.append(dict(buffer=0,byteOffset=offset,byteLength=len(binary)-offset))
  accessor={k:v for k,v in template.items() if k not in ('bufferView','byteOffset','min','max','count')}
  accessor.update(bufferView=len(views)-1,count=len(rows))
  if template['type']=='VEC3' and template['componentType']==5126:accessor.update(zip(('min','max'),_bounds(rows)))
  accessors.append(accessor);return len(accessors)-1
 for mesh_index,mesh in enumerate(doc['meshes']):
  if len(mesh['primitives'])!=1:raise ValueError('Unexpected reviewed tree primitive layout')
  original=mesh['primitives'][0];attributes={key:asset.read(value) for key,value in original['attributes'].items()}
  positions=attributes['POSITION'];indices=[int(row[0]) for row in asset.read(original['indices'])]
  if mesh_index==1:positions,indices,summary=simplify_canopy(positions,indices)
  else:summary=dict(sourceTriangles=len(indices)//3,triangles=len(indices)//3,maxDisplacement=0,diagonal=math.dist(*_bounds(positions)))
  stats.append(summary);used=sorted(set(indices));remap={old:new for new,old in enumerate(used)};primitive=copy.deepcopy(original);primitive['attributes']={}
  for key,old_accessor in original['attributes'].items():
   rows=positions if key=='POSITION' else attributes[key]
   primitive['attributes'][key]=append([rows[i] for i in used],asset.doc['accessors'][old_accessor])
  primitive['indices']=append([(remap[i],) for i in indices],dict(componentType=5125,type='SCALAR'))
  meshes.append({**mesh,'primitives':[primitive]})
 for image in doc.get('images',[]):
  image['uri']=Path(os.path.relpath((source.parent/image['uri']).resolve(),destination.parent.resolve())).as_posix()
 doc.update(meshes=meshes,accessors=accessors,bufferViews=views,buffers=[dict(uri=destination.with_suffix('.bin').name,byteLength=len(binary))])
 doc.setdefault('extras',{})['oathmereLod']=dict(source=TREE_SOURCE.as_posix(),sourceSha256=hashlib.sha256(source.read_bytes()).hexdigest(),sourceBufferSha256=hashlib.sha256(asset.buffers[0]).hexdigest(),distance=TREE_DISTANCE,parts=stats)
 destination.parent.mkdir(parents=True,exist_ok=True)
 destination.write_text(json.dumps(doc,separators=(',',':'))+'\n',encoding='utf-8');destination.with_suffix('.bin').write_bytes(binary)
 return doc['extras']['oathmereLod']


def generate(assets):
 assets=Path(assets)
 if not (assets/TREE_SOURCE).is_file():return None
 return build_tree_lod(assets/TREE_SOURCE,assets/TREE_TARGET)


def levels(relative):
 """Near/far bands share the exact source anchor, transforms and semantic owner."""
 relative=Path(relative)
 if relative.parent==Path('vendor/quaternius_nature/models') and relative.stem in ('WoodlandTreeA','WoodlandTreeB','WoodlandTreeC','WoodlandTreeD'):
  return (('',relative,0,32),('_LOD1',relative.with_stem(relative.stem+'_Lod1'),32,64),('_LOD2',relative.with_stem(relative.stem+'_Lod2'),64,0))
 relative=Path(relative)
 if relative.parent==Path('vendor/quaternius_nature/models') and relative.stem in ('WoodlandTreeA','WoodlandTreeB','WoodlandTreeC','WoodlandTreeD'):
  return (('',relative,0,32.0),('_LOD1',relative.with_stem(relative.stem+'_Lod1'),32.0,64.0),('_LOD2',relative.with_stem(relative.stem+'_Lod2'),64.0,0))
 if Path(relative)==TREE_SOURCE:return (('',Path(relative),0,TREE_DISTANCE),('_LOD1',TREE_TARGET,TREE_DISTANCE,0))
 return (('',Path(relative),0,0),)
