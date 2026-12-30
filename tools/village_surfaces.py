"""Willowmere's worn, damp surfaces, made from height so they carry real relief.

Each tiling surface writes colour, a normal map and a roughness map (G channel); wet hollows are
smooth enough to reflect. Cutouts bleed their colour under the transparent texels, so mip levels
never pull in a pale or dark fringe. Everything is seeded and rebuilds byte for byte.
"""
import math
from pathlib import Path

import numpy as np
from PIL import Image, ImageDraw, ImageFilter

FOLDER = 'village'


def rgb(value):
    return np.array([int(value[i:i + 2], 16) for i in (0, 2, 4)], float)


def mix(a, b, t):
    t = np.asarray(t)
    return a * (1 - t[..., None]) + b * t[..., None] if np.ndim(a) > t.ndim or np.shape(b) == (3,) else a * (1 - t) + b * t


def step(low, high, value):
    t = np.clip((value - low) / (high - low), 0, 1)
    return t * t * (3 - 2 * t)


def noise(rng, size, cells, stretch=1.0):
    """Periodic noise in 0..1. `stretch` > 1 draws it out along V."""
    fx, fy = np.meshgrid(np.fft.fftfreq(size) * size, np.fft.fftfreq(size) * size)
    spectrum = np.fft.fft2(rng.standard_normal((size, size)))
    field = np.fft.ifft2(spectrum * np.exp(-((np.hypot(fx, fy * stretch) / cells) ** 2))).real
    low, high = np.percentile(field, (1, 99))
    return np.clip((field - low) / (high - low), 0, 1)


def rough(rng, size, cells, octaves=4, stretch=1.0):
    total = sum(noise(rng, size, cells * 2 ** i, stretch) * .55 ** i for i in range(octaves))
    return total / sum(.55 ** i for i in range(octaves))


def cells(rng, size, count, stretch=1.0, relax=6, points=None):
    """Distance to the border between wrapped cells, and each texel's cell index."""
    points = rng.random((count, 2)) * size if points is None else points * size

    def nearest(stride):
        ys, xs = np.mgrid[0:size:stride, 0:size:stride].astype(float)
        best = np.full(xs.shape, 1e9)
        second = best.copy()
        owner = np.zeros(xs.shape, int)
        for i, (px, py) in enumerate(points):
            dx = (xs - px + size / 2) % size - size / 2
            dy = ((ys - py + size / 2) % size - size / 2) * stretch
            d = np.hypot(dx, dy)
            closer = d < best
            second = np.where(closer, best, np.minimum(second, d))
            owner[closer] = i
            best = np.where(closer, d, best)
        return best, second, owner, xs, ys

    for _ in range(relax):
        _, _, owner, xs, ys = nearest(8)
        for i in range(count):
            mask = owner == i
            if mask.any():
                dx = (xs[mask] - points[i, 0] + size / 2) % size - size / 2
                dy = (ys[mask] - points[i, 1] + size / 2) % size - size / 2
                points[i] = (points[i] + (dx.mean(), dy.mean())) % size
    best, second, owner, _, _ = nearest(1)
    return second - best, owner


def warp(rng, field, amount, scale):
    """Drag a field around by smooth noise, so borders wander instead of running straight."""
    n = field.shape[0]
    ys, xs = np.mgrid[0:n, 0:n]
    dx = ((rough(rng, n, scale, 4) - .5) * n * amount).astype(int)
    dy = ((rough(rng, n, scale, 4) - .5) * n * amount).astype(int)
    return lambda f: f[(ys + dy) % n, (xs + dx) % n]


def surface(colour, height, roughness, depth):
    """Crevices are darkened from the height itself, so the relief also reads in flat light."""
    size = height.shape[0]
    broad = np.fft.ifft2(np.fft.fft2(height) * np.exp(-((np.hypot(*np.meshgrid(np.fft.fftfreq(size) * size, np.fft.fftfreq(size) * size)) / 22) ** 2))).real
    cavity = np.clip(1 + (height - broad) * 1.5, .45, 1.18)
    dx = (np.roll(height, -1, 1) - np.roll(height, 1, 1)) * depth * size / 512
    dy = (np.roll(height, -1, 0) - np.roll(height, 1, 0)) * depth * size / 512
    normal = np.dstack([-dx, dy, np.ones_like(height)])
    normal /= np.linalg.norm(normal, axis=2, keepdims=True)
    orm = np.dstack([np.full_like(height, 255), np.clip(roughness, .04, 1) * 255, np.zeros_like(height)])
    return colour * cavity[..., None], normal * 127.5 + 127.5, orm


def puddles(rng, n, colour, height, roughness, level, amount):
    """Standing water fills the low ground: flat, dark and mirror-smooth."""
    depth = noise(rng, n, 3) * .7 + (1 - height) * .3
    wet = step(1 - amount - .10, 1 - amount + .10, depth)
    pool = step(1 - amount + .06, 1 - amount + .16, depth) * step(level + .12, level - .02, height)
    colour = mix(colour, colour * .52, wet)
    colour = mix(colour, rgb('14181a'), pool * .8)
    roughness = mix(roughness, roughness * .52, wet)
    return colour, mix(height, np.full_like(height, level), pool), mix(roughness, np.full_like(height, .05), pool)


def stonework(rng, n, count, stretch, gap, palette, joint, moss, points=None):
    edge, owner = cells(rng, n, count, stretch, 0 if points is not None else 6, points)
    bend = warp(rng, edge, .055, 12)
    edge, owner = bend(edge), bend(owner)
    lift = (.62 + .38 * rng.random(count))[owner]
    dome = step(0, gap, edge) * (.72 + .28 * step(gap * .5, gap * 5, edge)) * lift
    grit = rough(rng, n, 30, 4)
    height = np.clip(dome * .86 + (grit - .5) * .22, 0, 1)
    tones = np.array([palette[i] for i in rng.integers(len(palette), size=count)])[owner]
    tones = tones * (.8 + .4 * rng.random(count))[owner][..., None] * (.72 + .56 * grit)[..., None]
    colour = mix(joint * (.7 + .6 * noise(rng, n, 40))[..., None], tones, step(gap * .2, gap, edge))
    if moss:
        cover = step(1 - moss, 1.12 - moss * .6, rough(rng, n, 5, 4)) * (1 - .55 * step(.6, .95, height))
        colour = mix(colour, rgb('3f4a26') * (.6 + .8 * grit)[..., None], cover * .85)
    return colour, height, .78 + .2 * grit


def cobble(rng, n):
    c, h, r = stonework(rng, n, 130, 1.1, n / 60, [rgb(v) for v in ('6e6a66', '5c5a5a', '7b7268', '66615f', '544f50')], rgb('35291f'), .30)
    return surface(*puddles(rng, n, c, h, r - .14, .36, .40), 5.5)


def masonry(rng, n):
    # Rough courses: rubble laid by someone in a hurry, still roughly level.
    laid = np.array([((c + .5 * (r % 2) + (rng.random() - .5) * .5) / 6, (r + .5 + (rng.random() - .5) * .28) / 10) for r in range(10) for c in range(6)]) % 1
    c, h, r = stonework(rng, n, 60, 1.7, n / 80, [rgb(v) for v in ('76716b', '635f5e', '857b6f', '57565a')], rgb('3a342f'), .28, laid)
    return surface(c, h, r, 5.5)


def rock(rng, n):
    edge, owner = cells(rng, n, 12, .7)
    bend = warp(rng, edge, .16, 7)
    edge, owner = bend(edge), bend(owner)
    split = step(0, n / 40, edge)
    grit = rough(rng, n, 6, 6)
    height = np.clip(split * .55 + grit * .5 - .05, 0, 1)
    colour = mix(rgb('4a4848'), rgb('807a72'), grit) * (.75 + .4 * rng.random(12))[owner][..., None]
    colour = mix(colour, rgb('3e4826') * (.6 + .9 * grit)[..., None], step(.52, .85, rough(rng, n, 5, 4)) * .85)
    return surface(colour, height, .75 + .22 * grit, 6)


def plaster(rng, n):
    """Limewash gone grey: rain streaks, fine cracks, and patches fallen away to the lath."""
    ys, xs = np.mgrid[0:n, 0:n] / n
    grit = rough(rng, n, 26, 4)
    height = .74 + (grit - .5) * .16 + (noise(rng, n, 5) - .5) * .14
    colour = mix(rgb('9c917d'), rgb('c0b49b'), rough(rng, n, 4, 4))
    streak = rough(rng, n, 30, 3, 9)
    colour = mix(colour, rgb('4d463c'), .8 * step(.50, .80, streak) * step(.2, .65, noise(rng, n, 4)))
    edge, _ = cells(rng, n, 13)
    crack = step(n / 210, 0, warp(rng, edge, .12, 9)(edge)) * step(.42, .6, noise(rng, n, 4))
    height, colour = height - crack * .4, mix(colour, rgb('2e2924'), crack * .85)
    gone = step(.655, .672, rough(rng, n, 4, 5) * .86 + .14 * grit)
    slat = ys * 22 % 1
    lath = step(0, .16, slat) * step(1, .84, slat)
    height = mix(height, .12 + .26 * lath + .08 * grit, gone)
    colour = mix(colour, mix(rgb('1b1613'), rgb('5e4937'), lath * (.6 + .4 * grit)), gone)
    return surface(colour, np.clip(height, 0, 1), .86 + .12 * grit, 5)


def oak(rng, n, boards):
    """Grain runs along U; `boards` splits V into planks with open, dark joints."""
    ys, xs = np.mgrid[0:n, 0:n] / n
    row = (ys * max(boards, 1)).astype(int)
    drift = rng.random(max(boards, 1))[row]
    fibres = rough(rng, n, 5, 3, .05)
    figure = rough(rng, n, 3, 3, .16)
    checks = step(.74, .86, rough(rng, n, 4, 2, .06))
    height = np.clip(.62 + (fibres - .5) * .5 + (figure - .5) * .3 - checks * .5, 0, 1)
    colour = mix(rgb('3a2c22'), rgb('86705a'), np.clip(fibres * .55 + figure * .45, 0, 1)) * (.72 + .5 * drift)[..., None]
    colour = mix(colour, rgb('766f66'), .42 * step(.45, .8, noise(rng, n, 5)))
    colour = mix(colour, rgb('140f0c'), checks * .8)
    if boards:
        v = ys * boards % 1
        joint = np.maximum(step(.045, .01, v), step(.955, .99, v))
        height, colour = height * (1 - joint), mix(colour, rgb('0d0a08'), joint * .92)
    return surface(colour, height, .74 + .24 * fibres, 4.5)


def bark(rng, n):
    ridge = rough(rng, n, 20, 4, 5)
    height = step(.28, .72, ridge) * .75 + .25 * rough(rng, n, 40, 3, 2)
    colour = mix(rgb('17120f'), rgb('6d6054'), height)
    colour = mix(colour, rgb('4d5533'), .7 * step(.62, .9, rough(rng, n, 5, 4)))
    return surface(colour, height, .8 + .18 * ridge, 7)


def mud(rng, n):
    lumps = rough(rng, n, 7, 6)
    edge, owner = cells(rng, n, 420)
    pebble = step(n / 90, n / 50, edge) * (rng.random(420) > .90)[owner]
    height = np.clip(lumps * .62 + pebble * .3, 0, 1)
    colour = mix(rgb('2d221a'), rgb('6a5341'), lumps)
    colour = mix(colour, rgb('57504a') * (.7 + .5 * lumps)[..., None], pebble)
    return surface(*puddles(rng, n, colour, height, .9 - .1 * lumps, .30, .36), 5)


def turf(rng, n):
    blades = rough(rng, n, 70, 3)
    colour = mix(rgb('1b1f12'), rgb('4c5031'), np.clip(blades * .7 + noise(rng, n, 9) * .4, 0, 1))
    colour = mix(colour, rgb('665b3c'), .75 * step(.48, .86, rough(rng, n, 5, 4)))
    colour = mix(colour, rgb('2f251b'), .7 * step(.72, .92, rough(rng, n, 7, 4)))
    return surface(colour, blades, .88 + .1 * blades, 4)


def mere(rng, n):
    """Black, almost still water: only the ripples and the reflection show."""
    swell = rough(rng, n, 9, 3) * .75 + rough(rng, n, 34, 2) * .25
    _, normal, orm = surface(np.zeros((n, n, 3)), swell, np.full((n, n), .07), 1.1)
    return np.broadcast_to(rgb('1d2622'), (n, n, 3)), normal, orm


def bleed(colour, alpha):
    solid = alpha > 8
    filled = np.where(solid[..., None], colour, 0.0)
    known = solid.copy()
    source, weight = filled.copy(), solid.astype(float)
    for radius in (2, 6, 18, 48):
        blur = lambda f: np.asarray(Image.fromarray(np.clip(f, 0, 255).astype('uint8')).filter(ImageFilter.GaussianBlur(radius)), float)
        w = blur(weight * 255) / 255
        spread = np.dstack([blur(source[..., i]) for i in range(3)]) / np.maximum(w, 1e-3)[..., None]
        need = ~known & (w > .03)
        filled[need] = spread[need]
        known |= need
    filled[~known] = source.sum((0, 1)) / max(weight.sum(), 1)
    return np.clip(filled, 0, 255)


def leaf(draw, x, y, length, width, angle, colour):
    side = [(t * length, width * math.sin(math.pi * t ** .75) * .5) for t in np.linspace(0, 1, 8)]
    c, s = math.cos(angle), math.sin(angle)
    place = lambda u, v: (x + u * c - v * s, y + u * s + v * c)
    draw.polygon([place(u, v) for u, v in side], fill=tuple(int(v) for v in colour) + (255,))
    draw.polygon([place(u, -v) for u, v in side], fill=tuple(int(v * .80) for v in colour) + (255,))


def cutout(n, paint):
    image = Image.new('RGBA', (n * 2, n * 2), (0, 0, 0, 0))
    paint(ImageDraw.Draw(image), n * 2)
    data = np.asarray(image, float)
    data = np.dstack([bleed(data[..., :3], data[..., 3]), data[..., 3]])
    return np.asarray(Image.fromarray(data.astype('uint8')).resize((n, n), Image.LANCZOS), float)


def leaves(rng, n):
    """A ragged spray on bare twigs: dull greens, a few leaves already turned."""
    tones = [rgb(v) for v in ('2b3319', '39431f', '4a5427', '5b6130', '6d6a36')]

    def paint(draw, s):
        for ring in range(10):
            for _ in range(46 - ring * 3):
                a = rng.random() * math.tau
                d = s * (.40 - ring * .038) * (.35 + .72 * rng.random())
                x, y = s * .5 + math.cos(a) * d, s * .5 + math.sin(a) * d
                tone = tones[int(np.clip(ring * .3 - math.sin(a) * .9 + rng.random() * 2, 0, 4))]
                if rng.random() < .045:
                    tone = rgb(['7a4a24', '8a6a30', '5c2f22'][rng.integers(3)])
                size = s * (.062 + .035 * rng.random())
                leaf(draw, x, y, size, size * .5, a + (rng.random() - .5) * 2.2, tone * (.85 + .3 * rng.random()))
    return cutout(n, paint)


def willow(rng, n):
    tones = [rgb(v) for v in ('38402a', '4b5434', '5f663f', '74744a')]

    def paint(draw, s):
        for strand in range(11):
            x, phase, bottom, y = s * (.05 + strand * .09), rng.random() * 6, s * (.62 + .36 * rng.random()), 0.0
            sway = lambda at: x + math.sin(at / s * 5 + phase) * s * .02
            while y < bottom:
                draw.line([(sway(y), y), (sway(y + s * .025), y + s * .025)], fill=(66, 60, 42, 255), width=max(2, int(s * .004)))
                size = s * (.080 - .03 * y / bottom)
                for sign in (-1, 1):
                    if rng.random() < .84:
                        leaf(draw, sway(y), y, size, size * .2, math.pi / 2 + sign * (.35 + .4 * rng.random()), tones[rng.integers(4)] * (.85 + .3 * rng.random()))
                y += s * .021
    return cutout(n, paint)


def reeds(rng, n):
    tones = [rgb(v) for v in ('4d5230', '6b6a3e', '867a4c', '3c4428', '9a8a5c')]

    def paint(draw, s):
        for _ in range(58):
            leaf(draw, s * (.12 + .76 * rng.random()), s * .998, s * (.4 + .56 * rng.random()), s * .020, -math.pi / 2 + (rng.random() - .5) * .8, tones[rng.integers(5)])
        for _ in range(6):
            x, y = s * (.2 + .6 * rng.random()), s * (.04 + .2 * rng.random())
            draw.line([(x, y), (x, s)], fill=(110, 100, 66, 255), width=int(s * .006))
            draw.rounded_rectangle((x - s * .011, y, x + s * .011, y + s * .11), s * .011, fill=(62, 42, 30, 255))
    return cutout(n, paint)


def iron(rng, n):
    """Forged by hand: shallow hammer facets, black scale, and rust where it sat wet."""
    edge, _ = cells(rng, n, 130)
    facet = warp(rng, edge, .05, 12)(step(0, n / 11, edge)) * .45 + noise(rng, n, 9) * .55
    grit = rough(rng, n, 40, 3)
    pits = step(.70, .84, rough(rng, n, 26, 3))
    height = np.clip(facet * .55 + grit * .22 + .15 - pits * .3, 0, 1)
    colour = mix(rgb('2c2d30'), rgb('6f7276'), np.clip(facet * .5 + grit * .5, 0, 1))
    rust = step(.56, .86, rough(rng, n, 5, 5)) * .8
    colour = mix(colour, mix(rgb('3a2014'), rgb('7d4526'), grit), rust)
    return surface(colour, height, np.clip(.42 + .16 * grit + .40 * rust + .2 * pits, 0, 1), 3.5)


def hay(rng, n):
    """Pressed stalks, mostly lying along U, with dark gaps and a few going grey."""
    lying = rough(rng, n, 5, 3, .06)
    crossed = np.roll(rough(rng, n, 7, 3, .10), n // 3, 0)
    stalks = np.maximum(lying, crossed * step(.45, .7, noise(rng, n, 9)))
    height = step(.25, .85, stalks)
    colour = mix(rgb('33261a'), rgb('b8975c'), height)
    colour = mix(colour, rgb('6a5f4a') * (.5 + .5 * height)[..., None], .6 * step(.55, .85, rough(rng, n, 4, 4)))
    return surface(colour, height, .86 + .1 * height, 6)


def pane(rng, n):
    """Old leaded glass over candlelight: uneven, sooty at the edges, one or two dead quarrels."""
    ys, xs = np.mgrid[0:n, 0:n] / n
    u, v = (xs + ys) * 3.5, (xs - ys) * 3.5
    lead = np.minimum(np.minimum(u % 1, 1 - u % 1), np.minimum(v % 1, 1 - v % 1))
    quarrel = (u.astype(int) * 7 + np.floor(v).astype(int) * 13) % 31
    light = (.55 + .45 * rng.random(31))[quarrel] * np.where(quarrel == 5, .16, 1)
    glow = np.clip(1.15 - np.hypot(xs - .5, (ys - .58) * .9) * 1.25, .12, 1) * light * (.75 + .4 * rough(rng, n, 8, 3))
    colour = mix(rgb('4a1f0c'), rgb('ffc46a'), np.clip(glow, 0, 1))
    frame = step(.045, .03, np.minimum(np.minimum(xs, 1 - xs), np.minimum(ys, 1 - ys)))
    return mix(colour, rgb('0c0a09'), np.maximum(step(.075, .045, lead), frame))


TILING = {'cobble': (cobble, 1024), 'mud': (mud, 1024), 'turf': (turf, 1024), 'masonry': (masonry, 1024), 'rock': (rock, 512),
          'plaster': (plaster, 1024), 'boards': (lambda r, n: oak(r, n, 6), 512), 'timber': (lambda r, n: oak(r, n, 0), 512), 'bark': (bark, 512), 'mere': (mere, 512), 'iron': (iron, 512), 'hay': (hay, 512)}
SINGLE = {'leaves': (leaves, 512), 'willow': (willow, 512), 'reeds': (reeds, 512), 'pane': (pane, 256)}


def generate(folder):
    folder = Path(folder)
    folder.mkdir(parents=True, exist_ok=True)

    def save(data, name, half=False):
        image = Image.fromarray(np.clip(data, 0, 255).astype('uint8'))
        (image.reduce(2) if half else image).save(folder / (name + '.png'))
    for index, (name, (paint, size)) in enumerate(TILING.items()):
        for suffix, data in zip(('', '_normal', '_orm'), paint(np.random.default_rng(7300 + index), size)):
            # Browsers download these uncompressed; only stone needs its full relief.
            save(data, name + suffix, size == 1024 and (suffix == '_orm' or suffix == '_normal' and name not in ('masonry', 'cobble')))
    for index, (name, (paint, size)) in enumerate(SINGLE.items()):
        save(paint(np.random.default_rng(7400 + index), size), name)


if __name__ == '__main__':
    generate(Path(__file__).resolve().parents[1] / 'game/assets' / FOLDER)
