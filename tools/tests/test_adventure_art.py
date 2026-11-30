"""Reproducible original adventure art and exported glTF/prefab contracts."""
import math
from pathlib import Path
import struct
import sys
import tempfile
import tomllib
import unittest
import json
import zlib

sys.path.insert(0, str(Path(__file__).resolve().parents[1]))
import generate_adventure_art as art

NAMES = {'VillageFurnace', 'VillageAnvil', 'VillageBaker', 'ContractBoard', 'MireWarden', 'MeadowSlime'}


class AdventureArtTests(unittest.TestCase):
 def test_meshes_have_finite_unit_normals_uv_and_valid_triangles(self):
  meshes = art.models()
  self.assertEqual(set(meshes), NAMES)
  for name, mesh in meshes.items():
   self.assertGreaterEqual(len(mesh.parts), 4, name)
   for color, vertices in mesh.parts.items():
    self.assertIn(color, art.base.PALETTE)
    self.assertEqual(len(vertices) % 3, 0)
    for v in vertices:
     self.assertEqual(len(v), 8)
     self.assertTrue(all(math.isfinite(n) for n in v))
     self.assertAlmostEqual(sum(n*n for n in v[3:6]), 1, places=6)
    for i in range(0, len(vertices), 3):
     a,b,c = [v[:3] for v in vertices[i:i+3]]
     u=[b[j]-a[j] for j in range(3)]; v=[c[j]-a[j] for j in range(3)]
     self.assertGreater(sum(n*n for n in (u[1]*v[2]-u[2]*v[1],u[2]*v[0]-u[0]*v[2],u[0]*v[1]-u[1]*v[0])), 1e-16)

 def test_creatures_and_stations_have_distinct_silhouettes_and_scale(self):
  meshes=art.models()
  def bounds(name):
   vertices=[v for vs in meshes[name].parts.values() for v in vs]
   return tuple(round(max(v[i] for v in vertices)-min(v[i] for v in vertices),3) for i in range(3))
  self.assertEqual(len(set(bounds(name) for name in NAMES)), 6)
  self.assertTrue(.7 < bounds('MeadowSlime')[1] < .9)
  self.assertTrue(1.65 < bounds('MireWarden')[1] < 1.9)
  self.assertGreater(bounds('MireWarden')[1], bounds('MeadowSlime')[1]*2)
  self.assertIn('ore', meshes['VillageFurnace'].parts)
  self.assertIn('iron', meshes['VillageAnvil'].parts)
  self.assertIn('cream', meshes['ContractBoard'].parts)
  self.assertIn('gold', meshes['VillageBaker'].parts)

 def test_export_is_deterministic_and_prefabs_reference_valid_material_meshes(self):
  with tempfile.TemporaryDirectory() as tmp:
   folder=Path(tmp)
   art.generate(folder)
   first={p.relative_to(folder):p.read_bytes() for p in folder.rglob('*') if p.is_file()}
   self.assertEqual(len(first),22)
   self.assertIn(Path('models/MireWarden.contacts.json'),first)
   art.generate(folder)
   self.assertEqual(first,{p.relative_to(folder):p.read_bytes() for p in folder.rglob('*') if p.is_file()})
   for name in NAMES:
    doc=json.loads((folder/f'models/{name}.gltf').read_text())
    blob=(folder/f'models/{name}.bin').read_bytes()
    self.assertEqual(len(blob),doc['buffers'][0]['byteLength'])
    prefab=tomllib.loads((folder/f'prefabs/{name}.prefab.toml').read_text())
    self.assertEqual(len(prefab['entities']),len(doc['meshes'])+1)
    for entity in prefab['entities'][1:]:
     self.assertEqual(entity['parent'],0)
     self.assertEqual(entity['mesh']['path'],f'project://assets/models/{name}.gltf')
     i=entity['mesh']['index']; primitive=doc['meshes'][i]['primitives'][0]
     material=doc['materials'][primitive['material']]
     self.assertEqual(entity['material']['base_color'],material['pbrMetallicRoughness']['baseColorFactor'])
     self.assertTrue(material['name'].startswith(name+'_'))
     for attribute in primitive['attributes'].values():
      accessor=doc['accessors'][attribute]; view=doc['bufferViews'][accessor['bufferView']]
      self.assertLessEqual(view['byteOffset']+view['byteLength'],len(blob))
      self.assertEqual(accessor['count']%3,0)
   for name in ('copper_bar','copper_sword','bread'):
    data=(folder/f'ui/items/{name}.png').read_bytes()
    self.assertEqual(struct.unpack_from('>IIBB',data,16),(64,64,8,6))
    offset=8; compressed=b''
    while offset<len(data):
     size=struct.unpack_from('>I',data,offset)[0]; kind=data[offset+4:offset+8]
     payload=data[offset+8:offset+8+size]
     self.assertEqual(zlib.crc32(kind+payload)&0xffffffff,struct.unpack_from('>I',data,offset+8+size)[0])
     if kind==b'IDAT':compressed+=payload
     offset+=12+size
    pixels=zlib.decompress(compressed)
    alpha=[pixels[y*257+1+x*4+3] for y in range(64) for x in range(64)]
    self.assertIn(0,alpha); self.assertGreater(alpha.count(255),250)


if __name__=='__main__':unittest.main()
