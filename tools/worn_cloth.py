"""Give the outfits the wear the world around them has: creases, weave, leather grain and grime."""
import numpy as np
from PIL import Image

SIZE = 1024
GRIME = np.array([.30, .23, .17])


def _blur(a, radius):
    # Pillow only blurs 8-bit images. Wrapping at the sheet's border is harmless here.
    y, x = np.fft.fftfreq(a.shape[0])[:, None], np.fft.rfftfreq(a.shape[1])
    return np.fft.irfft2(np.fft.rfft2(a) * np.exp(-2 * (np.pi * radius) ** 2 * (x * x + y * y)), a.shape)


def _noise(rng, cells):
    tile = Image.fromarray(rng.random((cells, cells)).astype('float32'), 'F')
    return np.asarray(tile.resize((SIZE, SIZE), Image.Resampling.BICUBIC), float)


def _load(path):
    return np.asarray(Image.open(path).convert('RGB').resize((SIZE, SIZE), Image.Resampling.LANCZOS), float) / 255


def worn(base, normal, orm, seed=7):
    """Paths of one outfit's colour, normal and occlusion/roughness/metal sheets -> an RGB image."""
    rng = np.random.default_rng(seed)
    colour, bump, surface = _load(base), _load(normal) * 2 - 1, _load(orm)
    cloth = np.clip((surface[..., 1] - .88) / .08, 0, 1)
    metal = np.clip(surface[..., 2] * 2, 0, 1)
    # Ridges of the normal map catch wear, creases and seams hold dirt.
    ridge = np.gradient(bump[..., 0], axis=1) - np.gradient(bump[..., 1], axis=0)
    ridge = np.clip(_blur(ridge, .8) * 3 + _blur(ridge, 5) * 9, -.55, .28)
    y, x = np.mgrid[0:SIZE, 0:SIZE]
    slub = _blur(rng.random((SIZE, SIZE)), .7) - .5
    over = np.where((x // 3 + y // 3) % 2, np.sin(x * np.pi / 3), np.sin(y * np.pi / 3))
    weave = .055 * np.abs(over) - .03 + slub * .55
    pores = _blur(rng.random((SIZE, SIZE)), 1.6) - .5
    grain = np.clip(pores * 2.2, -.16, .10) + (_noise(rng, 90) - .5) * .16
    tone = 1 + (cloth * weave + (1 - cloth) * grain) * (1 - metal) + ridge * (1 - .5 * metal)
    tone *= np.clip(surface[..., 0], 0, 1) ** 1.5
    patches = .55 * _noise(rng, 7) + .30 * _noise(rng, 19) + .15 * _noise(rng, 60)
    grime = np.clip((patches - .50) * 2.6, 0, .55) + np.clip(-ridge, 0, .3) * .6
    grey = colour @ [.2126, .7152, .0722]
    colour = grey[..., None] + (colour - grey[..., None]) * .82
    colour = colour * (1 - grime[..., None]) + colour * GRIME * 1.6 * grime[..., None]
    colour *= 1 - .14 * cloth[..., None]
    return Image.fromarray((np.clip(colour * np.clip(tone, .15, 1.6)[..., None], 0, 1) * 255).astype('uint8'))


def skin(base, normal, seed=11):
    """A light sheet that the client multiplies by the chosen skin tone, keeping the painted form."""
    rng = np.random.default_rng(seed)
    grey, bump = _load(base) @ [.2126, .7152, .0722], _load(normal) * 2 - 1
    form = np.clip(grey / np.median(grey[grey > .3]), .2, 1.08) ** 1.5
    ridge = np.gradient(bump[..., 0], axis=1) - np.gradient(bump[..., 1], axis=0)
    ridge = np.clip(_blur(ridge, 1.2) * 1.2 + _blur(ridge, 6) * 2.6, -.16, .06)
    pores = np.clip((_blur(rng.random((SIZE, SIZE)), 1.1) - .5) * .7, -.07, .04)
    mottle = (.6 * _noise(rng, 11) + .4 * _noise(rng, 34) - .5) * .22
    dirt = np.clip((.6 * _noise(rng, 6) + .4 * _noise(rng, 45) - .56) * 1.6, 0, .28)
    tone = np.clip(form * (1 + ridge + pores + mottle), .12, 1.12)
    # Hollows and grime go warm and brown rather than grey.
    sheet = tone[..., None] ** np.array([.88, 1.06, 1.14]) * .90
    return Image.fromarray((np.clip(sheet * (1 - dirt[..., None] * [.45, .62, .75]), 0, 1) * 255).astype('uint8'))
