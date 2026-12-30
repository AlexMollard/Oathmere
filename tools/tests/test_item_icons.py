"""Every inventory icon comes from the one icon sculptor and shares its frame."""
from pathlib import Path
import sys
import tempfile
import unittest
from unittest.mock import patch
import numpy as np
from PIL import Image
sys.path.insert(0,str(Path(__file__).resolve().parents[1]))
import item_icons as icons

class ItemIconTests(unittest.TestCase):
    def test_shipped_icons_are_centred_opaque_silhouettes_on_transparency(self):
        for name in [*icons.ITEMS,*icons.GEAR]:
            with self.subTest(icon=name),Image.open(icons.ROOT/'game/assets/ui/items'/(name+'.png')) as image:
                self.assertEqual((image.mode,image.size),('RGBA',(icons.SIZE,icons.SIZE)));alpha=image.getchannel('A')
                self.assertEqual(alpha.getextrema(),(0,255));x0,y0,x1,y1=alpha.getbbox()
                self.assertTrue(0<x0<x1<icons.SIZE and 0<y0<y1<icons.SIZE,'icon must not be cropped')
                self.assertGreater(max(x1-x0,y1-y0),icons.SIZE*.55,'icon must stay readable in a small slot')

    def test_every_world_item_has_exactly_one_icon(self):
        import json
        world=json.loads((icons.ROOT/'game/assets/world/world.json').read_text(encoding='utf-8'));wanted={Path(item['icon']).stem for item in world['items']}
        self.assertEqual(wanted,{*icons.ITEMS,*icons.GEAR});self.assertEqual(wanted,{p.stem for p in (icons.ROOT/'game/assets/ui/items').glob('*.png')})

    def test_rendering_is_deterministic_and_matches_the_shipped_file(self):
        with Image.open(icons.ROOT/'game/assets/ui/items/copper_bar.png') as image:shipped=np.asarray(image,int)
        with tempfile.TemporaryDirectory() as folder,patch.object(icons,'OUT',Path(folder)):
            icons.render('copper_bar')
            with Image.open(Path(folder)/'copper_bar.png') as image:actual=np.asarray(image,int)
        self.assertLessEqual(np.abs(actual-shipped).max(),2)

if __name__=='__main__':unittest.main()
