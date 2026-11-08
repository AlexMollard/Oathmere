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
   for name in textures.SOURCES:
    path=source/f'{name}_diff_1k.jpg';(fixture/path.name).write_bytes(path.read_bytes())
   report=textures.generate(fixture,Path(directory)/'runtime')
   self.assertEqual(len(report['assets']),5)
   for asset in report['assets']:
    shipped=ROOT/'game/assets/vendor/polyhaven'/asset['runtime']
    self.assertEqual(hashlib.sha256(shipped.read_bytes()).hexdigest(),asset['runtimeSha256'])
    self.assertEqual(asset['license'],'CC0-1.0')

 def test_changed_source_is_rejected_before_export(self):
  with tempfile.TemporaryDirectory() as directory:
   source=Path(directory)/'source';source.mkdir()
   (source/'dirt_diff_1k.jpg').write_bytes(b'changed source')
   with self.assertRaisesRegex(ValueError,'Source hash mismatch: dirt'):
    textures.generate(source,Path(directory)/'runtime')

if __name__=='__main__':unittest.main()
