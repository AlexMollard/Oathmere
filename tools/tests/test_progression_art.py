"""Progression icons must ship as distinct, deterministic transparent tiles."""
import hashlib
from pathlib import Path
import tempfile
import unittest
from PIL import Image
from tools.generate_progression_art import generate

ROOT=Path(__file__).resolve().parents[2]


class ProgressionArtTests(unittest.TestCase):
 def test_generated_icons_match_shipped_assets_without_touching_other_files(self):
  with tempfile.TemporaryDirectory() as temporary:
   assets=Path(temporary)
   sentinel=assets/'keep.txt'; sentinel.write_text('existing art')
   generate(assets)
   hashes=[]
   for name in ('tempered_sword','warden_blade'):
    generated=assets/'ui/items'/f'{name}.png'
    self.assertEqual(generated.read_bytes(),(ROOT/'game/assets/ui/items'/f'{name}.png').read_bytes())
    hashes.append(hashlib.sha256(generated.read_bytes()).hexdigest())
    with Image.open(generated) as image:
     self.assertEqual((image.mode,image.size),('RGBA',(64,64)))
     self.assertEqual(image.getchannel('A').getextrema(),(0,255))
   self.assertNotEqual(*hashes)
   generate(assets)
   self.assertEqual(sentinel.read_text(),'existing art')
   self.assertEqual(hashes,[hashlib.sha256((assets/'ui/items'/f'{name}.png').read_bytes()).hexdigest() for name in ('tempered_sword','warden_blade')])
