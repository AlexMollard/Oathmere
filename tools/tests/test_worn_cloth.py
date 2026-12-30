"""Outfit wear: creases darken, cloth gains weave, and the same sheets always give the same picture."""
from pathlib import Path
import sys
import tempfile
import unittest

import numpy as np
from PIL import Image

sys.path.insert(0, str(Path(__file__).resolve().parents[1]))
import worn_cloth


class WornClothTests(unittest.TestCase):
    def test_flat_cloth_gains_weave_and_occluded_seams_darken(self):
        with tempfile.TemporaryDirectory() as folder:
            paths = [Path(folder) / f'{name}.png' for name in ('base', 'normal', 'orm')]
            occlusion = np.full((64, 64, 3), (255, 255, 0), 'uint8')
            occlusion[:, 28:36, 0] = 100
            for path, pixels in zip(paths, (np.full((64, 64, 3), 150, 'uint8'), np.full((64, 64, 3), (128, 128, 255), 'uint8'), occlusion)):
                Image.fromarray(pixels).save(path)
            sheet = np.asarray(worn_cloth.worn(*paths), float)
            self.assertEqual(sheet.shape, (worn_cloth.SIZE, worn_cloth.SIZE, 3))
            self.assertGreater(sheet[:, :300].std(), 4)
            self.assertLess(sheet[:, 480:544].mean(), sheet[:, :300].mean() * .5)
            np.testing.assert_array_equal(sheet, np.asarray(worn_cloth.worn(*paths), float))
            bare = np.asarray(worn_cloth.skin(paths[0], paths[1]), float)
            self.assertGreater(bare[:, :300].std(), 4)
            self.assertLess((bare == 255).mean(), .02)


if __name__ == '__main__':
    unittest.main()
