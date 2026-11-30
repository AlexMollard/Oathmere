"""Root AO survives semantic LOD collapse; source material/PNG roles stay intact."""
from pathlib import Path
from collections import Counter
import unittest

from tools.import_kaykit import Asset
from tools import derive_woodland_lods as lod

ROOT=Path(__file__).resolve().parents[2]/'third_party/quaternius_nature'


def primitive(asset,name):
 return next(p for mesh in asset.doc['meshes'] for p in mesh['primitives']if asset.doc['materials'][p['material']]['name']==name)


def colors(asset,part):
 accessor=asset.doc['accessors'][part['attributes']['COLOR_0']];rows=asset.read(part['attributes']['COLOR_0'])
 divisor={5121:255,5123:65535}.get(accessor['componentType'],1)if accessor.get('normalized')else 1
 return [tuple(c/divisor for c in row)for row in rows]


class WoodlandLodColorTests(unittest.TestCase):
 def test_twisted_tree_retains_nonwhite_authored_root_ao_at_every_level(self):
  source=Asset.load(ROOT/'source/glTF/TwistedTree_1.gltf');part=primitive(source,'Bark_TwistedTree')
  self.assertLess(min(min(c[:3])for c in colors(source,part)),.1)
  for level in (1,2):
   asset=Asset.load(ROOT/f'derived/TwistedTree_1_Lod{level}.gltf');part=primitive(asset,'Bark_TwistedTree')
   shaded=[p for p,c in zip(asset.read(part['attributes']['POSITION']),colors(asset,part))if min(c[:3])<.5]
   self.assertTrue(shaded,'simplified D bark must retain root shading instead of becoming entirely white')
   self.assertLess(min(p[1]for p in shaded),2.1,'the retained AO must belong to the original root region')

 def test_each_derivative_keeps_source_material_semantics_and_png_bytes(self):
  for name in lod.MODELS:
   source=Asset.load(ROOT/'source/glTF'/f'{name}.gltf')
   source_materials={m['name']:m for m in source.doc['materials']}
   for level in (1,2):
    asset=Asset.load(ROOT/'derived'/f'{name}_Lod{level}.gltf')
    self.assertEqual({m['name']for m in asset.doc['materials']},set(source_materials))
    self.assertEqual(asset.doc.get('samplers'),source.doc.get('samplers'))
    def texture_bytes(doc,material,key,base):
     item=material['pbrMetallicRoughness'].get(key)if key=='baseColorTexture'else material.get(key)
     if item is None:return None
     image=doc['images'][doc['textures'][item['index']]['source']]
     return (base/image['uri']).read_bytes()
    for material in asset.doc['materials']:
     before=source_materials[material['name']]
     for key in ('alphaMode','alphaCutoff','doubleSided'):self.assertEqual(material.get(key),before.get(key))
     for key in ('baseColorTexture','normalTexture'):
      self.assertEqual(texture_bytes(asset.doc,material,key,ROOT/'derived'),texture_bytes(source.doc,before,key,ROOT/'source/glTF'))

 def test_each_reduced_trunk_preserves_surface_continuity_and_complete_crown(self):
  def surface(asset,part):
   positions=asset.read(part['attributes']['POSITION']);indices=[i[0]for i in asset.read(part['indices'])];edges=Counter()
   for offset in range(0,len(indices),3):
    face=[tuple(round(v,6)for v in positions[i])for i in indices[offset:offset+3]]
    for i in range(3):edges[tuple(sorted((face[i],face[(i+1)%3])))]+=1
   return len(indices)//3,sum(count==1 for count in edges.values()),sum(count>2 for count in edges.values())
  for name in lod.MODELS:
   source=Asset.load(ROOT/'source/glTF'/f'{name}.gltf')
   bark=next(m['name']for m in source.doc['materials']if m['name'].startswith('Bark_'))
   leaves=next(m['name']for m in source.doc['materials']if m['name'].startswith('Leaves_'))
   before=surface(source,primitive(source,bark));crown=surface(source,primitive(source,leaves))[0]
   for level in (1,2):
    with self.subTest(model=name,level=level):
     asset=Asset.load(ROOT/'derived'/f'{name}_Lod{level}.gltf');after=surface(asset,primitive(asset,bark))
     self.assertLess(after[0],before[0],'real geometry reduction is still required')
     self.assertLessEqual(after[1],before[1],'unwelded collapse must not tear the solid trunk into open islands')
     self.assertEqual(after[2],0,'reduced bark must remain manifold away from authored open ends')
     self.assertEqual(surface(asset,primitive(asset,leaves))[0],crown,'retain full authored foliage cards for crown silhouette and opacity')


if __name__=='__main__':unittest.main()
