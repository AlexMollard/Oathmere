from collections import Counter
import copy
from pathlib import Path
import unittest
from unittest.mock import patch
from PIL import Image
from tools.import_kaykit import Asset
from tools.canopy_meshes import split_tree

ROOT=Path(__file__).resolve().parents[2]

class CanopyMeshTests(unittest.TestCase):
 def test_split_preserves_exact_triangle_union_vertices_normals_and_uvs(self):
  for model,counts in [('tree_single_A',(15,35)),('tree_single_B',(30,190))]:
   path=ROOT/'third_party/kaykit/source/environment'/(model+'.gltf')
   original=Asset.load(path);before=copy.deepcopy(original.doc)
   doc,binary=split_tree(original,path);derived=Asset(doc,[binary])
   self.assertEqual(original.doc,before)
   self.assertEqual(binary[:len(original.buffers[0])],original.buffers[0])
   self.assertEqual(doc['accessors'][:len(before['accessors'])],before['accessors'])
   triangles=[]
   for mesh,count in zip(doc['meshes'],counts):
    primitive=mesh['primitives'][0]
    self.assertEqual(primitive['attributes'],before['meshes'][0]['primitives'][0]['attributes'])
    indices=[row[0] for row in derived.read(primitive['indices'])]
    self.assertEqual(len(indices),count*3)
    triangles.extend(tuple(indices[i:i+3]) for i in range(0,len(indices),3))
   indices=[row[0] for row in original.read(before['meshes'][0]['primitives'][0]['indices'])]
   self.assertEqual(Counter(triangles),Counter(tuple(indices[i:i+3]) for i in range(0,len(indices),3)))
   self.assertEqual(doc['extras']['oathmereTreeParts'],{'Trunk':0,'Canopy':1})
   self.assertEqual(split_tree(original,path),(doc,binary))

 def test_unrecognised_palette_fails_instead_of_hiding_trunk(self):
  path=ROOT/'third_party/kaykit/source/environment/tree_single_A.gltf'
  with patch('tools.canopy_meshes.Image.open',return_value=Image.new('RGB',(8,8),'white')):
   with self.assertRaisesRegex(ValueError,'Unclassified'):split_tree(Asset.load(path),path)

if __name__=='__main__':unittest.main()
