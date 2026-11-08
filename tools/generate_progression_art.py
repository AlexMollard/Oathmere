"""Generate two original faceted progression swords on transparent 64px tiles.

Pillow is used only for rasterization and coverage downsampling. This module owns
the two unlock icons; it does not regenerate the existing village assets.
"""
import argparse
from pathlib import Path

from PIL import Image, ImageDraw


ASSETS = Path(__file__).resolve().parents[1] / 'game' / 'assets'
SCALE = 3


def icon(name):
    """Match the copper sword's diagonal silhouette and flat polygon shading."""
    image = Image.new('RGBA', (64 * SCALE, 64 * SCALE))
    draw = ImageDraw.Draw(image)

    def polygon(points, color):
        draw.polygon([(x * SCALE, y * SCALE) for x, y in points], fill=color)

    if name == 'tempered_sword':
        # A forged steel blade, retaining the village smith's copper fittings.
        polygon([(44, 5), (57, 7), (55, 21), (31, 44), (35, 48),
                 (29, 54), (23, 49), (15, 58), (10, 61), (5, 55),
                 (8, 50), (16, 42), (11, 37), (16, 31), (22, 35)], '#392f2a')
        polygon([(45, 9), (53, 10), (51, 20), (28, 42), (23, 37)], '#8b9b9d')
        polygon([(45, 9), (53, 10), (26, 40), (23, 37)], '#e1e7dc')
        polygon([(53, 10), (51, 20), (28, 42), (26, 40)], '#657b81')
        polygon([(15, 37), (17, 34), (32, 48), (29, 51)], '#b96e3d')
        polygon([(15, 37), (17, 34), (32, 48), (30, 48)], '#e4ad68')
        polygon([(20, 44), (23, 47), (14, 56), (11, 53)], '#594c3b')
        for x, y in ((18, 47), (15, 50)):
            polygon([(x, y), (x+1, y-1), (x+4, y+2), (x+3, y+3)], '#9a8055')
        polygon([(9, 52), (14, 57), (11, 59), (7, 55)], '#b96e3d')
        polygon([(9, 52), (12, 55), (10, 57), (7, 55)], '#e4ad68')
    elif name == 'warden_blade':
        # A broad leaf-point blade and antler-like guard echo the Mire Warden's
        # stone scales, reed growth and amber eyes without emissive effects.
        polygon([(47, 4), (58, 6), (57, 18), (50, 25), (48, 25),
                 (31, 43), (38, 42), (37, 49), (31, 55), (24, 50),
                 (15, 59), (9, 62), (4, 56), (8, 50), (16, 42),
                 (10, 35), (17, 28), (22, 28), (22, 35), (41, 15)], '#283b32')
        polygon([(48, 8), (54, 9), (53, 17), (28, 43), (23, 38), (44, 16)], '#8faaa0')
        polygon([(48, 8), (54, 9), (26, 41), (23, 38), (44, 16)], '#d2dfc8')
        polygon([(54, 9), (53, 17), (28, 43), (26, 41)], '#587d70')
        # A restrained moss inlay follows the blade's central ridge.
        polygon([(45, 18), (46, 19), (29, 37), (28, 36)], '#67874d')
        polygon([(14, 35), (18, 31), (19, 37), (28, 45),
                 (35, 46), (34, 49), (30, 52), (23, 46)], '#648052')
        polygon([(14, 35), (18, 31), (17, 36), (29, 48),
                 (35, 46), (34, 49), (29, 50)], '#a5b37a')
        polygon([(24, 41), (28, 42), (30, 46), (26, 48), (23, 45)], '#354535')
        polygon([(26, 42), (28, 45), (26, 47), (24, 45)], '#d3ad50')
        polygon([(20, 45), (23, 48), (14, 57), (10, 53)], '#4c5640')
        for x, y in ((18, 48), (15, 51)):
            polygon([(x, y), (x+1, y-1), (x+4, y+2), (x+3, y+3)], '#92a16d')
        polygon([(9, 53), (14, 58), (10, 60), (6, 56)], '#6a825a')
        polygon([(9, 53), (12, 56), (10, 58), (7, 56)], '#c5b775')
    else:
        raise ValueError(f'Unknown progression icon: {name}')

    # Premultiplied box filtering preserves the existing crisp coverage edges
    # without dark fringes where the tile is transparent.
    return image.convert('RGBa').resize((64, 64), Image.Resampling.BOX).convert('RGBA')


def generate(assets=None):
    folder = (Path(assets) if assets is not None else ASSETS) / 'ui' / 'items'
    folder.mkdir(parents=True, exist_ok=True)
    for name in ('tempered_sword', 'warden_blade'):
        icon(name).save(folder / f'{name}.png', optimize=True)


if __name__ == '__main__':
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('--assets', type=Path, help='Alternate output assets directory')
    generate(parser.parse_args().assets)
    print('Generated two original RGBA progression sword icons.')
