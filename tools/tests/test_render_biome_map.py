import tempfile
import unittest
from pathlib import Path
from PIL import Image
from tools.render_biome_map import render
from tools.world_biomes import compose


class BiomeMapTests(unittest.TestCase):
 def test_map_renders_from_canonical_metadata_without_mutating_world(self):
  world=compose(dict(bounds=dict(minX=-2,maxX=2,minZ=-2,maxZ=2),
   terrain=dict(xs=[-2,2],zs=[-2,2],heights=[0,0,0,0]),
   regions=[],water=[],paths=[],buildings=[],dressing=[]))
  import copy
  original=copy.deepcopy(world)
  with tempfile.TemporaryDirectory() as folder:
   output=Path(folder)/'biome-map.png';render(world,output)
   with Image.open(output) as image:
    self.assertEqual(image.size,(720,920))
    self.assertNotEqual(image.getpixel((30,30)),image.getpixel((0,0)))
  self.assertEqual(world,original)

 def test_uncomposed_world_cannot_be_misrepresented_as_a_current_map(self):
  with self.assertRaisesRegex(ValueError,'canonical biome metadata'):render({},'unused.png')


if __name__=='__main__':unittest.main()
