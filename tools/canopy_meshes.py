"""Lossless semantic partition of the pinned KayKit tree palette triangles."""
import copy
import struct
from PIL import Image

def split_tree(asset,source):
 doc=copy.deepcopy(asset.doc)
 if len(doc['meshes'])!=1 or len(doc['meshes'][0]['primitives'])!=1 or len(doc['nodes'])!=1 or len(asset.buffers)!=1:
  raise ValueError('Unexpected reviewed tree layout')
 primitive=doc['meshes'][0]['primitives'][0]
 if primitive.get('mode',4)!=4:raise ValueError('Tree must contain triangles')
 material=doc['materials'][primitive.get('material',0)]
 texture=doc['textures'][material['pbrMetallicRoughness']['baseColorTexture']['index']]
 relative=doc['images'][texture['source']]['uri'];image_path=(source.parent/relative).resolve()
 if not image_path.is_relative_to(source.parent.resolve()):raise ValueError('Tree palette outside source root')
 with Image.open(image_path) as image:palette=image.convert('RGB')
 uvs=asset.read(primitive['attributes']['TEXCOORD_0'])
 def role(uv):
  x=max(0,min(palette.width-1,int(uv[0]*palette.width)))
  y=max(0,min(palette.height-1,int(uv[1]*palette.height)))
  r,g,b=palette.getpixel((x,y))
  if g>r*1.2 and g>b:return 'Canopy'
  if r>g*1.2 and r>b:return 'Trunk'
  raise ValueError('Unclassified reviewed tree palette colour '+repr((r,g,b)))
 original=[int(row[0]) for row in asset.read(primitive['indices'])]
 if len(original)%3:raise ValueError('Incomplete tree triangle')
 partitions={'Trunk':[],'Canopy':[]}
 for start in range(0,len(original),3):
  triangle=original[start:start+3]
  roles={role(uvs[index]) for index in triangle}
  if len(roles)!=1:raise ValueError('Tree triangle crosses semantic palette regions')
  partitions[roles.pop()].extend(triangle)
 if not all(partitions.values()):raise ValueError('Tree is missing trunk or canopy')
 binary=bytearray(asset.buffers[0]);meshes=[]
 for name,indices in partitions.items():
  while len(binary)%4:binary.append(0)
  offset=len(binary)
  for index in indices:binary.extend(struct.pack('<I',index))
  view=len(doc['bufferViews']);doc['bufferViews'].append(dict(buffer=0,byteOffset=offset,byteLength=len(indices)*4))
  accessor=len(doc['accessors']);doc['accessors'].append(dict(bufferView=view,componentType=5125,count=len(indices),type='SCALAR'))
  part=copy.deepcopy(primitive);part['indices']=accessor
  meshes.append(dict(name=name,primitives=[part]))
 node=doc['nodes'][0]
 doc['nodes']=[{**node,'mesh':0,'name':'Trunk'},{**node,'mesh':1,'name':'Canopy'}]
 doc['scenes'][doc.get('scene',0)]['nodes']=[0,1]
 doc['meshes']=meshes;doc['buffers'][0]['byteLength']=len(binary)
 doc.setdefault('extras',{})['oathmereTreeParts']={'Trunk':0,'Canopy':1}
 return doc,bytes(binary)
