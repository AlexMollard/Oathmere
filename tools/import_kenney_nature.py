"""Import the reviewed, CC0 Kenney Nature Kit understory without changing geometry."""
import argparse
import copy
import hashlib
import json
from pathlib import Path

if __package__:
 from .import_kaykit import Asset,worlds,point
else:
 from import_kaykit import Asset,worlds,point

SOURCE_URL='https://kenney.nl/assets/nature-kit'
ARCHIVE_SHA256='fa7974a0d342bfe63c38664ba9f8ec1a4aab8ea25f099bdc56870e33588c4d9d'
ARCHIVE_BYTES=10537521
LICENSE_SHA256='cb96b75e3560ac78d7a53ce6f083f4cdb5c53faea6141b62d63458dcfe1e4b9d'
SOURCES={
 'grass_leafs':'8bc4c0b17c2e64c34e1acbf7c4a2fd8c04cfcd7155328e61767887b2ced112c7',
 'plant_bushSmall':'a9620a7d1fb165ae68d323676f80dbb2a9e3aafb21110d18d18d90b07026b91d',
 'grass':'260e41d3e5f2472492ed7b475c5b92a30b13ce2bad408535b5ff50574d4575e7'
}

def digest(data):return hashlib.sha256(data).hexdigest()

def detach_unused_parents(doc):
 # The original exporter lists the mesh as a scene root while an unused
 # wrapper also names it as a child. cgltf correctly rejects a parented root.
 # Detach only links from unreachable wrappers into the active scene graph.
 active=set()
 def visit(index):
  if index in active:return
  active.add(index)
  for child in doc['nodes'][index].get('children',[]):visit(child)
 for scene in doc['scenes']:
  for index in scene.get('nodes',[]):visit(index)
 for index,node in enumerate(doc['nodes']):
  if index not in active and any(child in active for child in node.get('children',[])):
   children=[child for child in node['children'] if child not in active]
   if children:node['children']=children
   else:node.pop('children')

def run(staging,output):
 staging=Path(staging);output=Path(output)
 license_bytes=(staging/'License.txt').read_bytes()
 if digest(license_bytes)!=LICENSE_SHA256 or b'License: (Creative Commons Zero, CC0)' not in license_bytes:
  raise ValueError('Reviewed Kenney CC0 license mismatch')
 # Verify every original before writing adapted assets.
 prepared=[]
 for name,expected in SOURCES.items():
  source=staging/(name+'.glb');raw=source.read_bytes()
  if digest(raw)!=expected:raise ValueError('Reviewed Kenney source SHA256 mismatch: '+name)
  asset=Asset.load(source);doc=copy.deepcopy(asset.doc)
  detach_unused_parents(doc)
  primitives=[p for mesh in doc['meshes'] for p in mesh['primitives']]
  if len(doc['buffers'])!=1 or doc.get('images') or doc.get('textures') or len(primitives)!=1:
   raise ValueError('Expected one texture-free primitive: '+name)
  if any(m.get('alphaMode','OPAQUE')!='OPAQUE' for m in doc.get('materials',[])):
   raise ValueError('Expected opaque Kenney understory')
  # Material names are global baked asset identities. Keep source factors and
  # all geometry, but give each selected model a distinct import namespace.
  for index,material in enumerate(doc.get('materials',[])):material['name']='KenneyNature_'+name+'_'+str(index)
  binary=asset.buffers[0][:doc['buffers'][0]['byteLength']]
  doc['buffers']=[dict(uri=name+'.bin',byteLength=len(binary))]
  transforms,_=worlds(doc);positions=[]
  for index,node in enumerate(doc['nodes']):
   if 'mesh' in node:
    for primitive in doc['meshes'][node['mesh']]['primitives']:
     positions.extend(point(transforms[index],p)for p in asset.read(primitive['attributes']['POSITION']))
  bounds=dict(min=[min(p[i]for p in positions)for i in range(3)],max=[max(p[i]for p in positions)for i in range(3)])
  primitive=primitives[0];count=doc['accessors'][primitive['indices']]['count'] if 'indices'in primitive else len(positions)
  record=dict(model=name+'.gltf',source='Models/GLTF format/'+name+'.glb',sourceSha256=expected,sourceBytes=len(raw),
   primitives=1,vertices=len(positions),triangles=count//3,**bounds)
  prepared.append((name,doc,binary,record))
 vendor=output/'assets/vendor/kenney_nature';models=vendor/'models';models.mkdir(parents=True,exist_ok=True)
 entries=[]
 for name,doc,binary,record in prepared:
  text=(json.dumps(doc,sort_keys=True,separators=(',',':'))+'\n').encode()
  (models/(name+'.gltf')).write_bytes(text);(models/(name+'.bin')).write_bytes(binary)
  record.update(gltfSha256=digest(text),binarySha256=digest(binary));entries.append(record)
 (vendor/'License.txt').write_bytes(license_bytes)
 manifest=dict(source=SOURCE_URL,archiveSha256=ARCHIVE_SHA256,archiveBytes=ARCHIVE_BYTES,license='CC0-1.0',licenseSha256=LICENSE_SHA256,
  adapter='Externalize binary buffer; namespace material names; detach unused export-wrapper links. Preserve active scene hierarchy, geometry, attributes, transforms and material factors.',models=entries)
 (vendor/'import-manifest.json').write_text(json.dumps(manifest,indent=2)+'\n',encoding='utf-8')
 return manifest

if __name__=='__main__':
 parser=argparse.ArgumentParser(description=__doc__)
 parser.add_argument('--staging',type=Path,default=Path('third_party/kenney_nature/source'))
 parser.add_argument('--output',type=Path,default=Path('game'))
 args=parser.parse_args();print(json.dumps(run(args.staging,args.output),indent=2))
