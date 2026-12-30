"""Offline tree import preserves mesh semantics and real metric attributes."""
import copy
import hashlib
import io
import json
from pathlib import Path
import tempfile
import unittest

import numpy as np
from PIL import Image
from tools.import_kaykit import Asset,Document
from tools import import_quaternius_nature as importer


def digest(data):return hashlib.sha256(data).hexdigest()


class NatureImportTests(unittest.TestCase):
 def setUp(self):
  self.temporary=tempfile.TemporaryDirectory();self.addCleanup(self.temporary.cleanup)
  self.root=Path(self.temporary.name);self.source=self.root/'curated';self.source.mkdir();self.output=self.root/'game'
  document=Document();document.doc['materials']=[{'name':'Leaves_Pine','pbrMetallicRoughness':{'baseColorTexture':{'index':0},'metallicFactor':0},'alphaMode':'MASK','alphaCutoff':.2,'doubleSided':True},
   {'name':'Bark_NormalTree','pbrMetallicRoughness':{'baseColorTexture':{'index':1}},'normalTexture':{'index':2}}]
  document.doc['images']=[{'uri':name}for name in ('leaves.png','bark.png','bark_normal.png')];document.doc['textures']=[{'source':i}for i in range(3)]
  primitives=[]
  for material,points in ((0,[(-1,1,-1),(2,1,-1),(-1,4,-1),(-1,1,2)]),(1,[(0,0,0),(1,0,0),(0,2,0),(0,0,1)])):
   attrs={key:document.accessor(rows,kind)for key,rows,kind in (
    ('POSITION',points,'VEC3'),('NORMAL',[(1,1,1)]*4,'VEC3'),('TANGENT',[(1,-1,1,1)]*4,'VEC4'),
    ('TEXCOORD_0',[(.1,.2),(.3,.4),(.5,.6),(.7,.8)],'VEC2'),('COLOR_0',[(.8,.7,.6,1)]*4,'VEC4'))}
   primitives.append({'attributes':attrs,'indices':document.accessor([(i,)for i in (0,2,1,0,1,3,0,3,2,1,2,3)],'SCALAR',5123),'material':material})
  document.doc.update(meshes=[{'primitives':primitives}],nodes=[{'mesh':0,'scale':[2,1,3]}],scenes=[{'nodes':[0]}],scene=0,buffers=[{'uri':'tree.bin','byteLength':len(document.binary)}])
  (self.source/'tree.gltf').write_text(json.dumps(document.doc));(self.source/'tree.bin').write_bytes(document.binary)
  for index,name in enumerate(('leaves.png','bark.png','bark_normal.png')):Image.new('RGBA',(2,2),(index*80,100,150,255)).save(self.source/name)
  (self.source/'License.txt').write_text('Creative Commons Zero (CC0) - test fixture')
  self.manifest={'version':1,'source':'https://example.test/creator','license':{'path':'License.txt','sha256':digest((self.source/'License.txt').read_bytes())},
   'files':[{'path':p.name,'sha256':digest(p.read_bytes())}for p in sorted(self.source.iterdir())],
   'families':[{'runtime':'WoodlandTree'+family,'boundsModel':'tree_single_'+family+'.gltf','levels':['tree.gltf']*3}for family in ('A','B')]}
  self.catalog=self.root/'bounds.json';self.catalog.write_text(json.dumps({'environmentBounds':[dict(model='tree_single_'+family+'.gltf',min=[-2,0,-3],max=[4,8,9])for family in ('A','B')]}))
  self.save_manifest()

 def save_manifest(self):(self.source/'source-manifest.json').write_text(json.dumps(self.manifest))
 def run_import(self):return importer.run(self.source,self.output,self.catalog)

 def test_large_bark_shrinks_and_small_bark_keeps_its_bytes(self):
  from tools.import_quaternius_nature import shrink
  def png(size):
   out=io.BytesIO();Image.new('RGB',size,(90,70,50)).save(out,'PNG');return out.getvalue()
  self.assertEqual(Image.open(io.BytesIO(shrink(png((2048,1024))))).size,(1024,512));self.assertEqual(shrink(png((64,64))),png((64,64)))

 def test_semantics_metric_attributes_material_roles_and_exact_pngs(self):
  report=self.run_import();models=self.output/'assets/vendor/quaternius_nature/models'
  self.assertEqual(len(report['models']),6)
  original=Asset.load(self.source/'tree.gltf');source_primitives=original.doc['meshes'][0]['primitives']
  for record in report['models']:
   asset=Asset.load(models/record['model'])
   self.assertEqual(asset.doc['extras']['oathmereTreeParts'],{'Trunk':0,'Canopy':1})
   self.assertEqual((record['min'],record['max']),([-2,0,-3],[4,8,9]))
   for index,source_index in ((0,1),(1,0)):
    primitive=asset.doc['meshes'][index]['primitives'][0];before=source_primitives[source_index]
    self.assertEqual(asset.read(primitive['indices']),original.read(before['indices']))
    for attribute in ('TEXCOORD_0','COLOR_0'):self.assertEqual(asset.read(primitive['attributes'][attribute]),original.read(before['attributes'][attribute]))
    # Actual source world bounds are [-2,0,-3]..[4,4,6]. Combined axis scale is
    # [2,2,4], so the normal uses its inverse while a tangent uses it directly.
    normal=np.array([.5,.5,.25]);normal/=np.linalg.norm(normal)
    tangent=np.array([2.,-2.,4.]);tangent/=np.linalg.norm(tangent)
    np.testing.assert_allclose(asset.read(primitive['attributes']['NORMAL'])[0],normal,atol=1e-6)
    np.testing.assert_allclose(asset.read(primitive['attributes']['TANGENT'])[0],[*tangent,1],atol=1e-6)
    self.assertEqual(len(asset.doc['meshes'][index]['primitives']),1)
    self.assertEqual(asset.read(primitive['attributes']['POSITION'])[0],(-2,2,-3) if index==1 else (0,0,1))
   bark=asset.doc['materials'][0];self.assertIn('Bark_NormalTree',bark['name']);self.assertIn('normalTexture',bark)
   self.assertNotEqual(bark['normalTexture']['index'],bark['pbrMetallicRoughness']['baseColorTexture']['index'])
   for source_image,runtime_image in zip(original.doc['images'],asset.doc['images']):self.assertEqual((self.source/source_image['uri']).read_bytes(),(models/runtime_image['uri']).read_bytes())
  materials=[m['name']for p in models.glob('*.gltf')for m in json.loads(p.read_text())['materials']]
  self.assertEqual(len(materials),len(set(materials)))

 def test_deterministic_outputs_and_no_source_mutation(self):
  before={p.name:p.read_bytes()for p in self.source.iterdir()};self.run_import()
  snapshot={p.relative_to(self.output):p.read_bytes()for p in self.output.rglob('*')if p.is_file()}
  self.run_import();self.assertEqual(snapshot,{p.relative_to(self.output):p.read_bytes()for p in self.output.rglob('*')if p.is_file()})
  self.assertEqual(before,{p.name:p.read_bytes()for p in self.source.iterdir()})

 def test_only_canopy_materials_opt_into_lit_foliage_wind_at_every_level(self):
  document=json.loads((self.source/'tree.gltf').read_text())
  document['materials'][0]['extras']={'source_note':'crown','foliage':False}
  document['materials'][1]['extras']={'source_note':'bark','foliage':False,'unrelated':False}
  raw=json.dumps(document).encode();(self.source/'tree.gltf').write_bytes(raw)
  next(entry for entry in self.manifest['files']if entry['path']=='tree.gltf')['sha256']=digest(raw);self.save_manifest()
  report=self.run_import()
  for record in report['models']:
   asset=Asset.load(self.output/'assets/vendor/quaternius_nature/models'/record['model'])
   trunk,canopy=asset.doc['materials']
   self.assertEqual(trunk['extras'],document['materials'][1]['extras'],'bark and false unrelated source flags must be unchanged')
   self.assertEqual(canopy['extras'],{'source_note':'crown','foliage':True},'only canopy selects the existing lit-foliage bake path')
   self.assertNotIn('baked_lighting',trunk['extras']);self.assertNotIn('baked_lighting',canopy['extras'])

 def test_hash_license_and_escaping_paths_fail_before_output(self):
  variants=[]
  bad=copy.deepcopy(self.manifest);bad['files'][0]['sha256']='0'*64;variants.append(bad)
  bad=copy.deepcopy(self.manifest);bad['license']['sha256']='0'*64;variants.append(bad)
  bad=copy.deepcopy(self.manifest);bad['families'][0]['levels'][0]='../outside.gltf';variants.append(bad)
  bad=copy.deepcopy(self.manifest);bad['files'].append({'path':'C:/outside.bin','sha256':'0'*64});variants.append(bad)
  for bad in variants:
   with self.subTest(bad=bad):
    (self.source/'source-manifest.json').write_text(json.dumps(bad))
    with self.assertRaises(ValueError):self.run_import()
    self.assertFalse(self.output.exists())

 def test_bad_dependency_indices_and_material_semantics_are_rejected(self):
  original=json.loads((self.source/'tree.gltf').read_text())
  for change in ('escape','missing_role','indices','view','projective'):
   doc=copy.deepcopy(original)
   if change=='escape':doc['images'][0]['uri']='../leaves.png'
   elif change=='missing_role':doc['materials'][0]['name']='UnknownLeaves'
   elif change=='indices':doc['accessors'][doc['meshes'][0]['primitives'][0]['indices']]['count']=999
   elif change=='view':doc['bufferViews'][doc['accessors'][doc['meshes'][0]['primitives'][0]['attributes']['POSITION']]['bufferView']]['byteLength']=12
   else:doc['nodes'][0]={'mesh':0,'matrix':[1,0,0,.2,0,1,0,0,0,0,1,0,0,0,0,1]}
   raw=json.dumps(doc).encode();(self.source/'tree.gltf').write_bytes(raw)
   next(entry for entry in self.manifest['files']if entry['path']=='tree.gltf')['sha256']=digest(raw);self.save_manifest()
   with self.subTest(change=change):
    with self.assertRaises(ValueError):self.run_import()
    self.assertFalse(self.output.exists())

 def test_third_broadleaf_family_uses_explicit_semantic_materials(self):
  self.manifest['families'].append({'runtime':'WoodlandTreeC','boundsModel':'tree_single_A.gltf','levels':['tree.gltf']*3,
   'materials':{'Trunk':'Bark_NormalTree','Canopy':'Leaves_Pine'}});self.save_manifest()
  self.assertEqual(len(self.run_import()['models']),9)
  bad=copy.deepcopy(self.manifest);bad['families'][2]['materials']={'Trunk':'Leaves_Pine','Canopy':'Leaves_Pine'}
  (self.source/'source-manifest.json').write_text(json.dumps(bad))
  with self.assertRaises(ValueError):self.run_import()

 def test_rotated_nonuniform_source_uses_the_complete_affine_basis(self):
  doc=json.loads((self.source/'tree.gltf').read_text());doc['nodes'][0]['rotation']=[0,0,2**-.5,2**-.5]
  raw=json.dumps(doc).encode();(self.source/'tree.gltf').write_bytes(raw)
  next(f for f in self.manifest['files']if f['path']=='tree.gltf')['sha256']=digest(raw);self.save_manifest()
  self.run_import();asset=Asset.load(self.output/'assets/vendor/quaternius_nature/models/WoodlandTreeA.gltf')
  primitive=asset.doc['meshes'][0]['primitives'][0]
  expected=np.array([-2/3,3/8,1/4]);expected/=np.linalg.norm(expected)
  np.testing.assert_allclose(asset.read(primitive['attributes']['NORMAL'])[0],expected,atol=1e-6)
  expected=np.array([1.5,8/3,4]);expected/=np.linalg.norm(expected)
  np.testing.assert_allclose(asset.read(primitive['attributes']['TANGENT'])[0],[*expected,1],atol=1e-6)


if __name__=='__main__':unittest.main()
