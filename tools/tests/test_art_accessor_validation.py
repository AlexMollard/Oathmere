"""Read the shipped Warden layouts using the art validator's checked path."""
import copy
import json
from pathlib import Path
import struct
import unittest

from tools import generate_art as art

ROOT=Path(__file__).resolve().parents[2]


class ArtAccessorValidationTests(unittest.TestCase):
 @classmethod
 def setUpClass(cls):
  path=ROOT/'game/assets/models/MireWarden.gltf'
  cls.doc=json.loads(path.read_text());cls.blob=(path.parent/cls.doc['buffers'][0]['uri']).read_bytes()

 def test_actual_inverse_binds_joint_indices_and_animation_times(self):
  for kind,component,format in (('MAT4',5126,'16f'),('VEC4',5123,'4H'),('SCALAR',5126,'f')):
   index=next(i for i,a in enumerate(self.doc['accessors']) if a['type']==kind and a['componentType']==component)
   accessor=self.doc['accessors'][index];view=self.doc['bufferViews'][accessor['bufferView']]
   values=art.validate_accessor(self.doc,self.blob,index)
   expected=struct.unpack_from('<'+format,self.blob,view.get('byteOffset',0)+accessor.get('byteOffset',0))
   self.assertEqual(values[0],expected)
   self.assertEqual(len(values),accessor['count'])

 def test_truncated_views_invalid_stride_and_offsets_are_rejected(self):
  for kind,component in (('MAT4',5126),('VEC4',5123),('SCALAR',5126)):
   index=next(i for i,a in enumerate(self.doc['accessors']) if a['type']==kind and a['componentType']==component)
   for mutation in ('truncated','negative','stride'):
    doc=copy.deepcopy(self.doc);accessor=doc['accessors'][index];view=doc['bufferViews'][accessor['bufferView']]
    if mutation=='truncated':view['byteLength']-=1
    elif mutation=='negative':accessor['byteOffset']=-4
    else:view['byteStride']=1
    with self.subTest(kind=kind,mutation=mutation),self.assertRaises(AssertionError):art.validate_accessor(doc,self.blob,index)

 def test_nonfinite_matrix_and_scalar_bound_shape_are_rejected(self):
  index=next(i for i,a in enumerate(self.doc['accessors']) if a['type']=='MAT4')
  accessor=self.doc['accessors'][index];view=self.doc['bufferViews'][accessor['bufferView']]
  blob=bytearray(self.blob);struct.pack_into('<f',blob,view.get('byteOffset',0),float('nan'))
  with self.assertRaises(AssertionError):art.validate_accessor(self.doc,blob,index)
  doc=copy.deepcopy(self.doc);index=next(i for i,a in enumerate(doc['accessors']) if a['type']=='SCALAR' and a['componentType']==5126)
  doc['accessors'][index]['min']=[0,0]
  with self.assertRaises(AssertionError):art.validate_accessor(doc,self.blob,index)

 def test_actual_sigil_ushort_triangle_indices_keep_position_bounds(self):
  path=ROOT/'game/assets/models/WardenSigil.gltf';doc=json.loads(path.read_text());blob=(path.parent/doc['buffers'][0]['uri']).read_bytes()
  primitive=doc['meshes'][0]['primitives'][0];index=primitive['indices'];accessor=doc['accessors'][index];view=doc['bufferViews'][accessor['bufferView']]
  self.assertEqual((accessor['componentType'],accessor['type']),(5123,'SCALAR'))
  values=art.validate_accessor(doc,blob,index)
  self.assertEqual(values[0],struct.unpack_from('<H',blob,view.get('byteOffset',0)))
  invalid=bytearray(blob);struct.pack_into('<H',invalid,view.get('byteOffset',0),65535)
  with self.assertRaises(AssertionError):art.validate_accessor(doc,invalid,index)

 def test_untextured_sigil_needs_no_uv_but_textured_village_does(self):
  sigil=json.loads((ROOT/'game/assets/models/WardenSigil.gltf').read_text());primitive=sigil['meshes'][0]['primitives'][0]
  self.assertNotIn('TEXCOORD_0',primitive['attributes'])
  art.validate_primitive_uv(sigil,primitive)
  village=json.loads((ROOT/'game/assets/models/Village.gltf').read_text());primitive=copy.deepcopy(village['meshes'][0]['primitives'][0])
  art.validate_primitive_uv(village,primitive)
  primitive['attributes'].pop('TEXCOORD_0')
  with self.assertRaises(AssertionError):art.validate_primitive_uv(village,primitive)
  village=json.loads((ROOT/'game/assets/models/Village.gltf').read_text());primitive=village['meshes'][0]['primitives'][0]
  village['accessors'][primitive['attributes']['TEXCOORD_0']]['count']+=1
  with self.assertRaises(AssertionError):art.validate_primitive_uv(village,primitive)

 def test_original_material_prefixes_and_all_material_collisions_stay_checked(self):
  seen=set()
  for name in ('Village','MireWarden','WardenSigil','WoodlandTreeB_Lod1'):
   doc=json.loads((ROOT/f'game/assets/models/{name}.gltf').read_text())
   for material in doc['materials']:art.validate_material_name(name,doc,material,seen)
  original=json.loads((ROOT/'game/assets/models/Village.gltf').read_text())
  with self.assertRaises(AssertionError):art.validate_material_name('Village',original,{'name':'shared'},set())
  with self.assertRaises(AssertionError):art.validate_material_name('Custom',{}, {'name':'   '},set())
  with self.assertRaises(AssertionError):art.validate_material_name('Custom',{}, {'name':'Warden amber omen'},seen)

 def test_actual_imported_sampler_uses_repeat_defaults_and_rejects_nonrepeat(self):
  doc=json.loads((ROOT/'game/assets/models/WoodlandTreeB_Lod1.gltf').read_text());sampler=doc['samplers'][0]
  self.assertNotIn('wrapS',sampler);self.assertNotIn('wrapT',sampler)
  art.validate_repeat_sampler(sampler)
  art.validate_repeat_sampler(dict(wrapS=10497,wrapT=10497))
  for axis in ('wrapS','wrapT'):
   for mode in (33071,33648):
    with self.subTest(axis=axis,mode=mode),self.assertRaises(AssertionError):art.validate_repeat_sampler({**sampler,axis:mode})


if __name__=='__main__':unittest.main()
