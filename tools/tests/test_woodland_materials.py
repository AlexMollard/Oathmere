import json
import hashlib
import math
from pathlib import Path
import tomllib
import unittest
from PIL import Image
from tools.import_kaykit import Asset
from tools.presentation_scene import scene_additions

ROOT=Path(__file__).resolve().parents[2]

class WoodlandMaterialChecks(unittest.TestCase):
 def test_canopy_material_is_muted_without_changing_trunk_assets(self):
  world=json.loads((ROOT/'game/assets/world/world.json').read_text())
  entities=tomllib.loads(scene_additions(ROOT/'game/assets',world))['entities']
  trunks={p['name'].removeprefix('Trunk_'):p for p in entities if p['name'].startswith('Trunk_')}
  canopies={p['name'].removeprefix('Canopy_'):p for p in entities if p['name'].startswith('Canopy_')}
  self.assertEqual(trunks.keys(),canopies.keys());self.assertGreater(len(canopies),600)
  source=json.loads((ROOT/'third_party/quaternius_nature/source-manifest.json').read_text())
  source_pngs={Path(p['path']).name:p['sha256'] for p in source['files'] if p['path'].startswith('derived/') and p['path'].endswith('.png')}
  assets={};textures=set();palettes={'Leaf_Pine_C.png':(51,88,0),'Leaves_NormalTree_C.png':(88,123,0),'Leaves_TwistedTree_C.png':(167,23,23)}
  for key,canopy in canopies.items():
   trunk=trunks[key]
   self.assertEqual(trunk['position'],canopy['position']);self.assertEqual(trunk['scale'],canopy['scale'])
   self.assertEqual(trunk['mesh']['path'],canopy['mesh']['path'])
   self.assertEqual((trunk['mesh']['index'],canopy['mesh']['index']),(0,1))
   self.assertIn('albedo',trunk['material']);self.assertIn('albedo',canopy['material'])
   path=ROOT/'game'/canopy['mesh']['path'].removeprefix('project://')
   if path not in assets:assets[path]=Asset.load(path)
   asset=assets[path]
   for entity,role in ((trunk,'Trunk'),(canopy,'Canopy')):
    primitive=asset.doc['meshes'][entity['mesh']['index']]['primitives'][0];material=asset.doc['materials'][primitive['material']];pbr=material['pbrMetallicRoughness'];actual=entity['material']
    self.assertEqual(actual['base_color'],[round(v*k,4) for v,k in zip(pbr.get('baseColorFactor',[1,1,1,1]),(.42,.34,.32,1))],'Dusk grade multiplies the imported tint evenly on trunks and canopies')
    self.assertTrue(actual['receive_shadows']);self.assertEqual(actual['roughness'],.95)
    self.assertEqual(actual.get('foliage',False),role=='Canopy')
    self.assertEqual(actual.get('alpha_mask',False),material.get('alphaMode')=='MASK')
    self.assertEqual(actual.get('double_sided',False),material.get('doubleSided',False))
    if material.get('alphaMode')=='MASK':self.assertAlmostEqual(actual['alpha_cutoff'],material.get('alphaCutoff',.5))
    for target,texture in (('albedo',pbr['baseColorTexture']),*([('normal',material['normalTexture'])] if 'normalTexture'in material else [])):
     image=asset.doc['images'][asset.doc['textures'][texture['index']]['source']]['uri']
     self.assertEqual((ROOT/'game'/actual[target].removeprefix('project://')).resolve(),(path.parent/image).resolve())
    self.assertEqual(actual.get('vertex_color',False),'COLOR_0'in primitive['attributes'])
   self.assertTrue(canopy['material']['alpha_mask']);self.assertTrue(canopy['material']['double_sided'])
   texture_path=ROOT/'game'/canopy['material']['albedo'].removeprefix('project://')
   if texture_path not in textures:
    textures.add(texture_path);name=texture_path.stem.rsplit('-',1)[0]+'.png'
    self.assertEqual(hashlib.sha256(texture_path.read_bytes()).hexdigest(),source_pngs[name],'Approved leaf texture bytes/palette remain source-bound')
    with Image.open(texture_path) as image:
     pixels=list(image.convert('RGBA').getdata());self.assertEqual(image.getchannel('A').getextrema(),(0,255))
     visible={p[:3] for p in pixels if p[3]>255*canopy['material']['alpha_cutoff']}
     self.assertEqual(visible,{palettes[name]},'Retain the approved pine/broadleaf green and twisted-tree warm palette')
  for asset in assets.values():
   for mesh in asset.doc['meshes']:
    index=mesh['primitives'][0]['attributes']['COLOR_0'];accessor=asset.doc['accessors'][index];colors=asset.read(index)
    if accessor['componentType']!=5126:
     self.assertTrue(accessor.get('normalized',False),'Integer vertex colors must retain normalized accessor semantics')
     scale={5121:255,5123:65535}[accessor['componentType']]
     colors=[tuple(c/scale for c in row) for row in colors]
    self.assertTrue(all(math.isfinite(c) and 0<=c<=1.001 for row in colors for c in row),'Retained imported vertex tint stays finite;0.001 covers creator float color roundoff')
  self.assertEqual(scene_additions(ROOT/'game/assets',world),scene_additions(ROOT/'game/assets',world))

if __name__=='__main__':unittest.main()
