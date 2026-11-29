"""Offline reproduction and source integrity of the shipped CC0 weathering set."""
import hashlib
from pathlib import Path
import tempfile
import unittest
from tools import import_world_textures as textures

ROOT=Path(__file__).resolve().parents[2]

class WorldTextureTests(unittest.TestCase):
 def test_offline_reproduction_matches_all_shipped_pngs_and_records_license(self):
  source=ROOT/'third_party/polyhaven/source'
  self.assertIn('CC0',(source.parent/'LICENSE.html').read_text(encoding='utf-8'))
  with tempfile.TemporaryDirectory() as directory:
   # Keep provenance writes inside the temporary fixture as well as image output.
   fixture=Path(directory)/'source';fixture.mkdir()
   for name in (*textures.SOURCES,*textures.ORIGINALS):
    path=source/f'{name}_diff_1k.jpg';(fixture/path.name).write_bytes(path.read_bytes())
   derived=fixture.parent/'derived';derived.mkdir()
   (derived/'grass_ground.png').write_bytes((source.parent/'derived/grass_ground.png').read_bytes())
   report=textures.generate(fixture,Path(directory)/'runtime')
   self.assertEqual(len(report['assets']),7)
   for asset in report['assets']:
    shipped=ROOT/'game/assets/vendor/polyhaven'/asset['runtime']
    self.assertEqual(hashlib.sha256(shipped.read_bytes()).hexdigest(),asset['runtimeSha256'])
    self.assertEqual(asset['license'],'CC0-1.0')
    if asset['asset']=='roof_09':
     self.assertEqual(asset['sourceSha256'],asset['runtimeSha256'])
    if asset['asset']=='grass_ground':
     self.assertEqual(asset['runtimeSha256'],textures.GRASS_DERIVATIVE_SHA256)

 def test_changed_derivative_is_rejected_before_copy(self):
  with tempfile.TemporaryDirectory() as directory:
   source=Path(directory)/'source';source.mkdir()
   for name in (*textures.SOURCES,*textures.ORIGINALS):
    path=ROOT/'third_party/polyhaven/source'/f'{name}_diff_1k.jpg'
    (source/path.name).write_bytes(path.read_bytes())
   derived=source.parent/'derived';derived.mkdir()
   (derived/'grass_ground.png').write_bytes(b'changed derivative')
   output=Path(directory)/'runtime'
   with self.assertRaisesRegex(ValueError,'Derived grass hash mismatch'):
    textures.generate(source,output)
   self.assertFalse((output/'grass_ground.png').exists())

 def test_changed_source_is_rejected_before_export(self):
  with tempfile.TemporaryDirectory() as directory:
   source=Path(directory)/'source';source.mkdir()
   (source/'dirt_diff_1k.jpg').write_bytes(b'changed source')
   with self.assertRaisesRegex(ValueError,'Source hash mismatch: dirt'):
    textures.generate(source,Path(directory)/'runtime')

if __name__=='__main__':unittest.main()
