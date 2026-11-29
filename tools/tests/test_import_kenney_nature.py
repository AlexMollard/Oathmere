"""Offline integrity and representation parity for the reviewed Kenney understory."""
import copy
import json
from pathlib import Path
import shutil
import tempfile
import unittest
from tools import import_kenney_nature as nature
from tools.import_kaykit import Asset,worlds,point

ROOT=Path(__file__).resolve().parents[2]
STAGING=ROOT/'third_party/kenney_nature/source'

class KenneyNatureTests(unittest.TestCase):
 def test_original_geometry_attributes_transforms_and_license_survive_import(self):
  with tempfile.TemporaryDirectory() as temp:
   output=Path(temp);manifest=nature.run(STAGING,output);vendor=output/'assets/vendor/kenney_nature'
   self.assertEqual(manifest['archiveSha256'],nature.ARCHIVE_SHA256)
   self.assertEqual(manifest['license'],'CC0-1.0')
   self.assertEqual((vendor/'License.txt').read_bytes(),(STAGING/'License.txt').read_bytes())
   self.assertEqual(nature.digest((vendor/'License.txt').read_bytes()),nature.LICENSE_SHA256)
   self.assertEqual({r['model']:r['triangles']for r in manifest['models']},{'grass_leafs.gltf':36,'plant_bushSmall.gltf':16,'grass.gltf':132})
   names=[]
   for record in manifest['models']:
    source=Asset.load(STAGING/(Path(record['model']).stem+'.glb'));adapted=Asset.load(vendor/'models'/record['model'])
    source_transforms,_=worlds(source.doc);adapted_transforms,_=worlds(adapted.doc)
    self.assertEqual(source_transforms,adapted_transforms,'Active world-space transforms must remain exact')
    for index in source_transforms:self.assertEqual(source.doc['nodes'][index],adapted.doc['nodes'][index])
    self.assertEqual(source.doc['meshes'],adapted.doc['meshes'])
    self.assertEqual(source.doc.get('scenes'),adapted.doc.get('scenes'))
    self.assertEqual(source.doc.get('accessors'),adapted.doc.get('accessors'))
    for index in range(len(source.doc['accessors'])):self.assertEqual(source.read(index),adapted.read(index))
    for original,material in zip(source.doc['materials'],adapted.doc['materials']):
     original=copy.deepcopy(original);original['name']=material['name'];self.assertEqual(original,material)
     self.assertEqual(material.get('alphaMode','OPAQUE'),'OPAQUE');names.append(material['name'])
    self.assertFalse(adapted.doc.get('images'));self.assertFalse(adapted.doc.get('textures'))
    self.assertEqual(record['primitives'],1)
    transforms,_=worlds(source.doc);positions=[]
    for i,node in enumerate(source.doc['nodes']):
     if 'mesh'in node:
      for p in source.doc['meshes'][node['mesh']]['primitives']:positions.extend(point(transforms[i],v) for v in source.read(p['attributes']['POSITION']))
    self.assertEqual(record['min'],[min(p[i]for p in positions)for i in range(3)])
    self.assertEqual(record['max'],[max(p[i]for p in positions)for i in range(3)])
    self.assertEqual(record['gltfSha256'],nature.digest((vendor/'models'/record['model']).read_bytes()))
    self.assertEqual(record['binarySha256'],nature.digest((vendor/'models'/Path(record['model']).with_suffix('.bin')).read_bytes()))
   self.assertEqual(len(names),len(set(names)),'Baked material names must not collide across imported assets')
   self.assertFalse(list(output.rglob('*.glb')),'Source originals belong outside the runtime game package')

 def test_active_scene_roots_are_detached_from_unused_export_wrappers(self):
  with tempfile.TemporaryDirectory() as temp:
   output=Path(temp);manifest=nature.run(STAGING,output)
   for record in manifest['models']:
    source=Asset.load(STAGING/(Path(record['model']).stem+'.glb'))
    adapted=Asset.load(output/'assets/vendor/kenney_nature/models'/record['model'])
    roots={index for scene in source.doc['scenes']for index in scene.get('nodes',[])}
    source_children={child for node in source.doc['nodes']for child in node.get('children',[])}
    self.assertTrue(roots & source_children,'Fixture must retain the original malformed exporter topology')
    parents={}
    for index,node in enumerate(adapted.doc['nodes']):
     for child in node.get('children',[]):
      self.assertNotIn(child,parents,'A glTF node cannot have two parents');parents[child]=index
    for root in roots:self.assertNotIn(root,parents,'cgltf rejects scene roots that still have a parent')
    for original,node in zip(source.doc['nodes'],adapted.doc['nodes']):
     self.assertEqual({k:v for k,v in original.items()if k!='children'},{k:v for k,v in node.items()if k!='children'})
    original_transforms,_=worlds(source.doc);new_transforms,_=worlds(adapted.doc)
    self.assertEqual(original_transforms,new_transforms)

 def test_import_is_deterministic_without_downloads(self):
  with tempfile.TemporaryDirectory() as temp:
   outputs=[Path(temp)/'first',Path(temp)/'second']
   for output in outputs:nature.run(STAGING,output)
   def contents(root):return {str(p.relative_to(root)):p.read_bytes()for p in root.rglob('*')if p.is_file()}
   self.assertEqual(contents(outputs[0]),contents(outputs[1]))

 def test_changed_source_or_license_fails_before_output_mutation(self):
  for changed in ('grass.glb','License.txt'):
   with self.subTest(changed=changed),tempfile.TemporaryDirectory() as temp:
    source=Path(temp)/'source';shutil.copytree(STAGING,source)
    path=source/changed;path.write_bytes(path.read_bytes()+b'changed')
    output=Path(temp)/'game';output.mkdir();(output/'keep.txt').write_text('Keep existing assets')
    with self.assertRaises(ValueError):nature.run(source,output)
    self.assertEqual([p.name for p in output.iterdir()],['keep.txt'])

if __name__=='__main__':unittest.main()
