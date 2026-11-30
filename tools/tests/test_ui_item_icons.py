"""The reviewed UI art remains transparent, source-bound and reproducible offline."""
import hashlib
import json
from pathlib import Path
import tempfile
import unittest
from PIL import Image
from tools.ui_item_icons import CACHE,copy_reviewed_item_icon

ROOT=Path(__file__).resolve().parents[2]

class UiItemIconTests(unittest.TestCase):
 def test_four_reviewed_icons_are_small_transparent_real_geometry_derivatives(self):
  manifest=json.loads((CACHE/'provenance.json').read_text());expected={'ranger_hood','ranger_body','ranger_legs','ranger_boots'}
  self.assertEqual({e['name'] for e in manifest['outputs']},expected)
  self.assertEqual(len(manifest['preservedIcons']),11)
  for preserved in manifest['preservedIcons']:self.assertEqual(hashlib.sha256((ROOT/preserved['path']).read_bytes()).hexdigest(),preserved['sha256'])
  for source in manifest['sources']:
   self.assertEqual(hashlib.sha256((ROOT/source['path']).read_bytes()).hexdigest(),source['sha256'])
  for item in manifest['outputs']:
   with self.subTest(icon=item['name']):
    data=(CACHE/item['path']).read_bytes();self.assertEqual(hashlib.sha256(data).hexdigest(),item['sha256'])
    with Image.open(CACHE/item['path']) as image:
     self.assertEqual(image.size,(256,256));self.assertEqual(image.mode,'RGBA')
     alpha=image.getchannel('A');self.assertEqual(alpha.getextrema(),(0,255));bounds=alpha.getbbox();self.assertIsNotNone(bounds)
     self.assertTrue(0<bounds[0]<bounds[2]<256 and 0<bounds[1]<bounds[3]<256)
     self.assertGreater(sum(a>0 for a in alpha.getdata()),256*256*.08)
    with tempfile.TemporaryDirectory() as folder:
     destination=Path(folder)/item['path'];copy_reviewed_item_icon(item['name'],destination);self.assertEqual(destination.read_bytes(),data)
    self.assertEqual((ROOT/'game/assets/ui/items'/item['path']).read_bytes(),data)

 def test_changed_reviewed_source_is_rejected_before_writing(self):
  with tempfile.TemporaryDirectory() as folder:
   cache=Path(folder)/'cache';cache.mkdir();(cache/'icon.png').write_bytes(b'changed')
   (cache/'provenance.json').write_text(json.dumps({'outputs':[{'name':'icon','path':'icon.png','sha256':'0'*64}]}))
   destination=Path(folder)/'result.png'
   with self.assertRaisesRegex(ValueError,'hash mismatch'):copy_reviewed_item_icon('icon',destination,cache)
   self.assertFalse(destination.exists())

if __name__=='__main__':unittest.main()
