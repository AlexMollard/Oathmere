"""Willowmere's visible architecture: crooked, dark and half-kept, over unchanged gameplay shapes.

Collision and saved positions still come from the plain meshes in `generate_art`,
`house_interiors`, `village_props` and `village_trees`; these replace only what is drawn.
Houses are clicked by these drawn shapes (`pick_shells`).
Vertices here are 12 floats (position, normal, UV, tint), so every surface keeps its own grain
direction and shade through any rotation.
"""
import math
import random

METRES = {'turf': 3.0, 'cobble': 4.0, 'mud': 4.0, 'masonry': 2.2, 'timber': 1.3, 'boards': 1.4, 'plaster': 2.6, 'rock': 2.6, 'bark': 1.1, 'mere': 5.0, 'iron': .9, 'hay': 1.1}

# surface, linear tint, and optional extra scene material lines.
MATERIALS = {
    'oak': ('timber', (.50, .42, .36)), 'planking': ('boards', (.62, .53, .46)), 'shake': ('timber', (.74, .74, .84)),
    'stonework': ('masonry', (.72, .70, .70)), 'limewash': ('plaster', (.74, .69, .60)), 'barkwood': ('bark', (.86, .80, .74)),
    'mossrock': ('rock', (.70, .72, .66)), 'bank': ('turf', (.80, .78, .66)), 'silt': ('mud', (.55, .50, .46)),
    'glowpane': ('pane', (.30, .22, .15)), 'deadpane': ('pane', (.10, .12, .15)),
    'leafgloom': ('leaves', (.80, .82, .72)), 'leafwillow': ('willow', (.66, .68, .58)), 'leaffir': ('willow', (.30, .38, .34)),
    'ivy': ('leaves', (.46, .52, .42)), 'sedge': ('reeds', (.62, .58, .48)),
    'blackiron': ('iron', (.34, .34, .38)), 'crow': (None, (.012, .012, .016)), 'tallow': (None, (.70, .60, .42)),
    'pelt': ('bark', (.46, .35, .28)), 'boarpelt': ('bark', (.60, .47, .43)), 'wightflesh': ('plaster', (.46, .53, .60)), 'gravesteel': ('plaster', (.38, .42, .50)), 'fungus': ('plaster', (.62, .54, .42)), 'houndpelt': ('bark', (.50, .50, .55)), 'deadflesh': ('plaster', (.44, .47, .40)), 'rawskin': ('plaster', (.42, .24, .20)),
    'rawhide': ('plaster', (.50, .33, .21)), 'burlap': ('reeds', (.30, .25, .19)), 'rust': ('rock', (.95, .42, .20)), 'bone': ('plaster', (1.0, .92, .76)),
    'fishskin': (None, (.30, .38, .38)), 'shimmer': (None, (.42, .52, .55)), 'beasteye': (None, (1.0, .62, .18)), 'gravelight': (None, (.55, .90, .85)),
    'flame': (None, (1.0, .55, .20)), 'straw': ('reeds', (.70, .56, .36)), 'awning': ('plaster', (.34, .11, .09)), 'sailcloth': ('plaster', (.52, .48, .40)),
}
CUTOUTS = {'leafgloom', 'leafwillow', 'leaffir', 'ivy', 'sedge'}
EMISSIVE = {'glowpane': ((5.5, 2.7, .95), 'pane'), 'flame': ((5.0, 1.7, .30), None), 'beasteye': ((2.4, .95, .15), None), 'gravelight': ((.9, 2.2, 1.9), None)}


def sub(a, b): return (a[0] - b[0], a[1] - b[1], a[2] - b[2])
def add(a, b, k=1.0): return (a[0] + b[0] * k, a[1] + b[1] * k, a[2] + b[2] * k)
def dot(a, b): return a[0] * b[0] + a[1] * b[1] + a[2] * b[2]
def cross(a, b): return (a[1] * b[2] - a[2] * b[1], a[2] * b[0] - a[0] * b[2], a[0] * b[1] - a[1] * b[0])


def unit(a):
    n = math.sqrt(dot(a, a)) or 1.0
    return (a[0] / n, a[1] / n, a[2] / n)


def metres(color):
    return METRES.get(MATERIALS[color][0], 1.0)


def face(m, color, points, outward, tint=1.0, uv=None, normals=None, along=None):
    """A convex polygon facing `outward`; `along` is the direction the texture's grain runs."""
    normal = cross(sub(points[1], points[0]), sub(points[2], points[0]))
    if dot(normal, normal) < 1e-14:
        normal = cross(sub(points[2], points[0]), sub(points[-1], points[0]))
        if dot(normal, normal) < 1e-14:
            return
    normal = unit(normal)
    if dot(normal, outward) < 0:
        points, normal = points[::-1], tuple(-v for v in normal)
        uv = uv[::-1] if uv else None
        normals = normals[::-1] if normals else None
    if uv is None:
        u = along or ((1, 0, 0) if abs(normal[0]) < .8 else (0, 0, 1))
        u = unit(sub(u, tuple(v * dot(u, normal) for v in normal)))
        v, k = cross(normal, u), metres(color)
        uv = [(dot(p, u) / k, -dot(p, v) / k) for p in points]
    shade = (tint,) * 3 if isinstance(tint, (int, float)) else tint
    out = m.parts.setdefault(color, [])
    for i in range(1, len(points) - 1):
        a, b, c = points[0], points[i], points[i + 1]
        area = cross(sub(b, a), sub(c, a))
        if dot(area, area) < 1e-13:
            continue
        for j in (0, i, i + 1):
            out.append((*points[j], *(normals[j] if normals else normal), *uv[j], *shade, 1.0))


FACES = ((0, 3, 2, 1), (4, 5, 6, 7), (0, 4, 7, 3), (1, 2, 6, 5), (3, 7, 6, 2), (0, 1, 5, 4))


def block(m, rng, center, size, color, tint=1.0, axes=((1, 0, 0), (0, 1, 0), (0, 0, 1)), wear=.012, skip=()):
    """A hand-cut block: corners wander a little and the grain follows its longest side."""
    corners = []
    for sx, sy, sz in ((-1, -1, -1), (1, -1, -1), (1, 1, -1), (-1, 1, -1), (-1, -1, 1), (1, -1, 1), (1, 1, 1), (-1, 1, 1)):
        p = center
        for axis, s, extent in zip(axes, (sx, sy, sz), size):
            p = add(p, axis, s * extent / 2 + (rng.random() - .5) * 2 * min(wear, extent * .2))
        corners.append(p)
    grain = axes[max(range(3), key=lambda i: size[i])]
    shift = (rng.random() * 5, rng.random() * 5)
    for index, corner in enumerate(FACES):
        if index in skip:
            continue
        points = [corners[i] for i in corner]
        middle = tuple(sum(p[i] for p in points) / 4 for i in range(3))
        before = len(m.parts.get(color, ()))
        out = sub(middle, center)
        normal = unit(cross(sub(points[1], points[0]), sub(points[2], points[0])))
        face(m, color, points, out, tint * (.92 + .16 * rng.random()) if isinstance(tint, (int, float)) else tint, along=grain if abs(dot(normal, grain)) < .8 else None)
        part = m.parts.get(color, [])
        for i in range(before, len(part)):
            v = part[i]
            part[i] = (*v[:6], v[6] + shift[0], v[7] + shift[1], *v[8:])


def beam(m, rng, a, b, width, depth, color='oak', tint=1.0, facing=(0, 0, 1)):
    axis = unit(sub(b, a))
    side = unit(cross(facing, axis)) if abs(dot(facing, axis)) < .95 else unit(cross((1, 0, 0), axis))
    front = cross(axis, side)
    length = math.sqrt(dot(sub(b, a), sub(b, a)))
    middle = tuple((a[i] + b[i]) / 2 for i in range(3))
    block(m, rng, middle, (length, width, depth), color, tint, (axis, side, front))


def tube(m, path, radii, color, sides=7, tint=1.0, twist=0.0):
    """A smooth-shaded limb; the texture's V runs along it."""
    rings, reach = [], 0.0
    axis = unit(sub(path[1], path[0]))
    u = unit(cross(axis, (0, 0, 1) if abs(axis[2]) < .9 else (1, 0, 0)))
    for i, (p, r) in enumerate(zip(path, radii)):
        ahead = unit(sub(path[min(i + 1, len(path) - 1)], path[max(i - 1, 0)]))
        u = unit(sub(u, tuple(v * dot(u, ahead) for v in ahead)))
        w = cross(ahead, u)
        if i:
            reach += math.sqrt(dot(sub(p, path[i - 1]), sub(p, path[i - 1])))
        ring = []
        for s in range(sides + 1):
            a = s * math.tau / sides + twist * reach
            lump = 1 + .13 * math.sin(a * 3 + reach * 2.1) + .07 * math.sin(a * 5 - reach * 3.7) if s < sides else 0
            if s == sides:
                lump = 1 + .13 * math.sin((a - math.tau) * 3 + reach * 2.1) + .07 * math.sin((a - math.tau) * 5 - reach * 3.7)
            n = tuple(u[k] * math.cos(a) + w[k] * math.sin(a) for k in range(3))
            ring.append((add(p, n, r * lump), n, (s / sides * max(1, round(math.tau * radii[0] / metres(color))), reach / metres(color))))
        rings.append(ring)
    for low, high in zip(rings, rings[1:]):
        for s in range(sides):
            quad = (low[s], low[s + 1], high[s + 1], high[s])
            out = tuple(sum(q[1][k] for q in quad) for k in range(3))
            face(m, color, [q[0] for q in quad], out, tint, [q[2] for q in quad], [q[1] for q in quad])


def card(m, center, right, up, color, tint, normal_from, both=True, crop=(0, 0, 1, 1)):
    """A leaf card shaded as part of a crown: its normals point away from `normal_from`."""
    points = [add(add(center, right, x), up, y) for x, y in ((-1, -1), (1, -1), (1, 1), (-1, 1))]
    uv = [(crop[0], crop[3]), (crop[2], crop[3]), (crop[2], crop[1]), (crop[0], crop[1])]
    normals = [unit(add(unit(sub(p, normal_from)), (0, .55, 0))) for p in points]
    plane = cross(right, up)
    for sign in ((1, -1) if both else (1,)):
        face(m, color, points, tuple(v * sign for v in plane), tint, uv, normals)


def turn(vertices, yaw, offset=(0, 0, 0), scale=(1, 1, 1)):
    """Rotate finished vertices about Y (degrees), then scale and move them."""
    c, s = math.cos(math.radians(yaw)), math.sin(math.radians(yaw))
    c, s = (round(c), round(s)) if yaw % 90 == 0 else (c, s)
    result = []
    for v in vertices:
        x, y, z = v[0] * scale[0], v[1] * scale[1], v[2] * scale[2]
        nx, ny, nz = unit((v[3] / scale[0], v[4] / scale[1], v[5] / scale[2]))
        result.append((x * c + z * s + offset[0], y + offset[1], -x * s + z * c + offset[2], nx * c + nz * s, ny, -nx * s + nz * c, *v[6:]))
    return result


def merge(target, source, yaw=0, offset=(0, 0, 0), scale=(1, 1, 1)):
    for color, vertices in source.parts.items():
        target.parts.setdefault(color, []).extend(turn(vertices, yaw, offset, scale))


# Roofs ---------------------------------------------------------------------------------------

def roof_height(t, eave, peak):
    """Steep near the ridge, kicked out at the eave."""
    return eave + (peak - eave) * (.80 * (1 - t) + .20 * (1 - t) ** 3)


def shakes(m, rng, half, depth, eave, peak, sag=.16, courses=13, lean=0.0):
    """Split-timber shingles, course by course, over a boarded underside."""
    def at(sign, t, z, lift=0.0):
        dip = sag * (1 - (2 * z / depth) ** 2) * (1 - t)
        return (sign * half * t + lean * (1 - t), roof_height(t, eave, peak) - dip + lift, z)
    for sign in (-1, 1):
        slope = unit((sign * (peak - eave), half, 0))
        bands = [i / 6 for i in range(7)]
        for a, b in zip(bands, bands[1:]):
            for z0, z1 in ((-depth / 2, 0), (0, depth / 2)):
                quad = [at(sign, a, z0), at(sign, a, z1), at(sign, b, z1), at(sign, b, z0)]
                face(m, 'shake', quad, slope, .45, along=(0, 0, 1))
                face(m, 'planking', [add(p, slope, -.07) for p in quad], tuple(-v for v in slope), .55, along=(0, 0, 1))
        for course in range(courses):
            z = -depth / 2 - rng.random() * .12
            top = course / courses
            tone = .82 + .3 * rng.random()
            while z < depth / 2 - .02:
                width = .20 + .20 * rng.random()
                z0, z1 = max(z, -depth / 2), min(z + width - .012, depth / 2)
                z += width
                if z1 - z0 < .05 or rng.random() < .012:
                    continue
                t0, t1 = max(0, top - .012), min(1.018, top + (1.28 + .22 * rng.random()) / courses)
                lift, slip = .045 + .035 * rng.random(), (rng.random() - .5) * .02
                quad = [at(sign, t0, z0, .015), at(sign, t0, z1, .015), at(sign, t1, z1 + slip, lift + .03), at(sign, t1, z0 + slip, lift + .03)]
                shade = tone * (.62 + .62 * rng.random())
                tint = (shade * .92, shade, shade * .86) if rng.random() < .16 else shade
                run = unit(sub(quad[3], quad[0]))
                face(m, 'shake', quad, slope, tint, along=run)
                under = [add(quad[3], slope, -.05), add(quad[2], slope, -.05)]
                face(m, 'shake', [quad[3], quad[2], under[1], under[0]], run, .34, along=(0, 0, 1))
        # Verge boards follow the curve at both ends and cross above the ridge like horns.
        for z in (-depth / 2 - .03, depth / 2 + .03):
            points = [at(sign, i / 5, z, -.03) for i in range(6)]
            horn = add(points[0], unit(sub(points[0], points[1])), .55)
            for a, b in zip([horn] + points, points):
                if a is not b:
                    beam(m, rng, a, b, .20, .075, 'oak', .72)
        beam(m, rng, at(sign, .985, -depth / 2, -.09), at(sign, .985, depth / 2, -.09), .13, .09, 'oak', .6)
    for a, b in ((-1, -.33), (-.33, .33), (.33, 1)):
        beam(m, rng, at(1, 0, a * depth / 2, .05), at(1, 0, b * depth / 2, .05), .17, .14, 'oak', .62, facing=(0, 1, 0))
    return at


def gable(m, rng, width, z, eave, peak, front, window=True):
    """Timbered gable wall under the roof's curve, closed on both faces."""
    out = (0, 0, 1 if front else -1)
    half = width / 2
    slope = [(-half, eave, z)] + [(-half + 2 * half * i / 10, max(eave, roof_height(abs(i / 5 - 1), eave, peak) - .20), z) for i in range(1, 10)] + [(half, eave, z)]
    # The roof sags, so its outline is not convex: build the wall from upright strips.
    for a, b in zip(slope, slope[1:]):
        strip = [(a[0], eave, z), (b[0], eave, z), b, a]
        face(m, 'limewash', strip, out, .9, along=(1, 0, 0))
        face(m, 'planking', [add(p, out, -.05) for p in strip], tuple(-v for v in out), .6, along=(0, 1, 0))
    d = z + out[2] * .06
    beam(m, rng, (-half - .02, eave + .05, d), (half + .02, eave + .05, d), .22, .18, tint=.9)
    beam(m, rng, (0, eave, d), (0, peak - .45, d), .17, .13)
    collar = eave + (peak - eave) * .52
    reach = half * .40
    beam(m, rng, (-reach, collar, d), (reach, collar, d), .15, .13)
    for s in (-1, 1):
        beam(m, rng, (s * half * .70, eave + .12, d), (s * half * .16, collar, d), .13, .11)
    if window:
        opening(m, rng, .52, eave + (peak - eave) * .26, .46, .62, z + out[2] * .02, out[2], lit=True)


# Walls ---------------------------------------------------------------------------------------

def opening(m, rng, x, y, w, h, z, sign=1, lit=True, boarded=False, shutter=0):
    """A small leaded window in a heavy frame, centred on (x, y) and facing +/-Z."""
    out = (0, 0, sign)
    quad = [(x - w / 2, y - h / 2, z + sign * .05), (x + w / 2, y - h / 2, z + sign * .05), (x + w / 2, y + h / 2, z + sign * .05), (x - w / 2, y + h / 2, z + sign * .05)]
    face(m, 'glowpane' if lit else 'deadpane', quad, out, 1.0, [(0, 1), (1, 1), (1, 0), (0, 0)])
    d = z + sign * .07
    for s in (-1, 1):
        block(m, rng, (x + s * (w / 2 + .05), y, d), (.12, h + .16, .13), 'oak', .85)
    block(m, rng, (x, y + h / 2 + .07, d), (w + .34, .15, .16), 'oak', .85)
    block(m, rng, (x, y - h / 2 - .06, d + sign * .05), (w + .40, .10, .26), 'oak', .8)
    block(m, rng, (x, y, d - sign * .01), (.045, h, .05), 'oak', .7)
    if boarded:
        for i in range(3):
            tilt = (rng.random() - .5) * .28
            yy = y + (i - 1) * h * .36
            beam(m, rng, (x - w * .72, yy - tilt * .4, d + sign * .09), (x + w * .72, yy + tilt * .4, d + sign * .09), .17, .035, 'planking', .8)
    if shutter:
        for s in (-1, 1):
            hang = .12 if s == shutter else 0
            axes = ((math.cos(hang), math.sin(hang), 0), (-math.sin(hang), math.cos(hang), 0), (0, 0, 1))
            block(m, rng, (x + s * (w * .5 + .11 + w * .27), y - abs(hang) * .5, d + sign * .02), (w * .52, h + .06, .05), 'planking', .74, axes)


def wall(m, rng, half, h, plane, skip=(), posts=(), windows=(), masonry=False, braces=True):
    """Dress one outside wall in its own frame: X along the wall, +Z outward at `plane`."""
    def clear(a, b, low):
        return not any(a < s1 and b > s0 and low < top for s0, s1, top in skip)
    x = -half - .06
    while x < half + .04:
        width = min(.34 + .40 * rng.random(), half + .08 - x)
        tall = .26 + .30 * rng.random()
        if width > .12 and clear(x, x + width, 0):
            block(m, rng, (x + width / 2, tall / 2 - .03, plane + .03), (width - .02, tall + .06, .20 + .08 * rng.random()), 'stonework', .72 + .3 * rng.random(), wear=.035)
        x += width
    if masonry:
        return [opening(m, rng, *w[:4], plane, 1, *w[4:]) for w in windows]
    d = plane + .035
    for y, thick in ((.64, .15), (h - .11, .20)):
        edges = sorted({-half, half, *[e for s0, s1, top in skip if top > y for e in (s0, s1)]})
        for a, b in zip(edges, edges[1:]):
            if b - a > .15 and clear(a + .02, b - .02, y):
                beam(m, rng, (a, y, d), (b, y, d), thick, .13)
    for x in (-half + .06, half - .06, *posts):
        if clear(x - .05, x + .05, 1):
            beam(m, rng, (x, .3, d), (x, h - .05, d), .19 if abs(x) > half - .1 else .14, .14)
    if braces:
        for s in (-1, 1):
            a, b = s * (half - .16), s * (half - .92)
            if clear(min(a, b), max(a, b), 1.2) and not any(abs(w[0] - (a + b) / 2) < w[2] / 2 + .45 for w in windows):
                beam(m, rng, (a, .72, d - .005), (b, h - .22, d - .005), .12, .11)
    for w in windows:
        opening(m, rng, *w[:4], plane, 1, *w[4:])


def charm(m, rng, x, y, z):
    """A twig ring with hanging straw and bone: the villagers' ward against the mere."""
    ring = [(x + .15 * math.cos(a), y + .15 * math.sin(a), z) for a in (i * math.tau / 9 for i in range(9))]
    for a, b in zip(ring, ring[1:] + ring[:1]):
        beam(m, rng, a, b, .028, .028, 'oak', .8)
    for a, b in ((0, 4), (3, 7), (6, 1)):
        beam(m, rng, ring[a], ring[b], .014, .014, 'oak', .9)
    for dx, drop in ((-.09, .24), (0, .34), (.09, .27)):
        beam(m, rng, (x + dx, y - .13, z), (x + dx, y - drop, z), .010, .010, 'blackiron')
        block(m, rng, (x + dx, y - drop - .05, z), (.028, .11, .024), 'tallow', .8)


def chimney(m, rng, x, z, base, top, size=.62, lean=.05):
    courses = max(4, round((top - base) / .24))
    for i in range(courses):
        y = base + (i + .5) * (top - base) / courses
        wide = size * (1.0 + .05 * rng.random() + (.10 if i == courses - 2 else 0))
        a = (rng.random() - .5) * .07
        axes = ((math.cos(a), 0, math.sin(a)), (0, 1, 0), (-math.sin(a), 0, math.cos(a)))
        block(m, rng, (x + lean * i / courses * 3, y, z), (wide, (top - base) / courses - .012, wide * 1.05), 'stonework', .62 + .25 * rng.random(), axes, .03)
    for s in (-1, 1):
        cx = x + lean * 3 + s * size * .22
        tube(m, [(cx, top - .02, z), (cx, top + .16, z), (cx, top + .34, z)], [.13, .10, .115], 'blackiron', 7)


def crow(m, x, y, z, yaw=0.0):
    c, s = math.cos(yaw), math.sin(yaw)
    p = lambda f, up: (x + f * c, y + up, z + f * s)
    tube(m, [p(-.30, .10), p(-.16, .13), p(0, .16), p(.11, .22), p(.17, .27), p(.21, .27), p(.31, .245)], [.015, .05, .078, .062, .052, .035, .004], 'crow', 6)
    for side in (-.03, .03):
        a = (x - side * s, y, z + side * c)
        tube(m, [a, add(a, (0, .11, 0))], [.007, .007], 'crow', 4)


def ivy(m, rng, x0, x1, height, z, count=16):
    """Creeper climbing a wall in the wall's own frame, thinning as it rises."""
    for _ in range(count):
        t = rng.random() ** 1.5
        x = x0 + (x1 - x0) * rng.random() * (1 - .4 * t)
        size, roll = .30 - .10 * t, rng.random() * math.tau
        right = (size * math.cos(roll), size * math.sin(roll), .05)
        up = (-size * math.sin(roll), size * math.cos(roll), .07)
        card(m, (x, .12 + t * height, z + .06 + .07 * rng.random()), right, up, 'ivy', .55 + .55 * rng.random(), (x, t * height - .2, z - .7), False)


# Whole buildings -----------------------------------------------------------------------------

SIDES = {'South': 0, 'East': 90, 'North': 180, 'West': 270}


def house_walls(Mesh, identifier, h):
    """Trim per local side; the door is on the local South (+Z) wall."""
    rng, forge = random.Random(identifier * 31), identifier == 303
    lit = lambda: rng.random() < .72
    walls = {name: Mesh() for name in SIDES}
    # The folded door leaf spans x .73..2.03 on the front, beside the open doorway.
    wall(walls['South'], rng, 3, h, 3.0, ((-.72, .72, 2.1), (.70, 2.08, 2.1)), (-.80,), ((-1.88, 1.50, .66, .74, True, False, 1),), forge)
    for s in (-1, 1):
        beam(walls['South'], rng, (s * .79, 0, 3.08), (s * .79, 2.16, 3.08), .15, .22, tint=.8)
    beam(walls['South'], rng, (-1.02, 2.18, 3.10), (1.02, 2.18, 3.10), .20, .26, tint=.8)
    charm(walls['South'], rng, 1.38, 1.62, 3.13)
    for name in ('East', 'West'):
        dead = rng.random() < .30
        wall(walls[name], rng, 3, h, 3.0, (), () if forge else (-1.05, 1.05), ((0, 1.48, 1.0, .84, not dead, dead, 0 if dead else rng.choice((0, -1, 1))),), forge)
    wall(walls['North'], rng, 3, h, 3.0, (), () if forge else (0,), ((-1.35, 1.45, .62, .70, lit()), (1.35, 1.45, .62, .70, False, True)), forge)
    creep = walls[rng.choice(('East', 'West', 'North'))]
    ivy(creep, rng, -2.9, -1.3, h + .3, 3.05, 22)
    ivy(walls['South'], rng, 2.2, 3.0, h, 3.05, 12)
    return {name: rotated(Mesh, mesh, SIDES[name]) for name, mesh in walls.items()}


def rotated(Mesh, mesh, yaw):
    result = Mesh()
    merge(result, mesh, yaw)
    return result


def house_roof(Mesh, identifier, h, chimney_at):
    rng, m = random.Random(identifier * 17 + 5), Mesh()
    peak = h + {301: 3.5, 302: 2.9, 303: 2.6}.get(identifier, 2.7 + .5 * rng.random())
    lean = (rng.random() - .5) * .34
    at = shakes(m, rng, 3.46, 6.86, h - .16, peak, .18, 13, lean)
    for z, front in ((-3.02, False), (3.02, True)):
        gable(m, rng, 6.0, z, h, peak - .05, front, front or identifier % 2 == 0)
    chimney(m, rng, *chimney_at, h - .1, peak + .55, .74 if identifier == 303 else .62, .02)
    # A sagging hood over the doorstep, on two crooked brackets.
    hood = Mesh()
    shakes(hood, rng, .98, 1.02, 2.40, 2.98, .03, 5)
    merge(m, hood, 0, (0, 0, 3.52))
    for s in (-1, 1):
        beam(m, rng, (s * .84, 1.92, 3.12), (s * .84, 2.40, 3.86), .09, .09, facing=(1, 0, 0))
    if identifier in (301, 302, 311, 314):
        dormer(m, rng, at, 1 if identifier != 302 else -1, h, peak)
    if identifier in (301, 303, 312):
        crow(m, *add(at(1, 0, -1.9), (0, .13, 0)), rng.random() * 6)
        crow(m, *add(at(1, 0, 2.3), (0, .13, 0)), rng.random() * 6)
    if identifier == 301:
        beam(m, rng, (-2.35, 2.42, 3.0), (-2.35, 2.42, 3.98), .10, .10, facing=(1, 0, 0))
        for z in (3.36, 3.84):
            beam(m, rng, (-2.35, 2.40, z), (-2.35, 2.16, z), .015, .015, 'blackiron')
        block(m, rng, (-2.35, 1.88, 3.60), (.07, .56, .74), 'planking', .8)
        for side in (-1, 1):
            tube(m, [(-2.35 + side * .05, 1.72, 3.60), (-2.35 + side * .06, 1.86, 3.60), (-2.35 + side * .05, 1.98, 3.60)], [.13, .16, .07], 'tallow', 8, .7)
    return m


def dormer(m, rng, at, sign, h, peak):
    """One lit attic window looking out of the roof slope."""
    x0, x1, half = 1.05, 2.42, .58
    base, eave = at(1, .70, 0)[1] - .12, at(1, .70, 0)[1] + .62
    top = eave + .78
    y_at = lambda x: at(1, x / 3.46, 0)[1]
    # The cheeks end where the eave line runs into the roof slope.
    meet = next(x for x in (x0 + (x1 - x0) * i / 40 for i in range(41)) if y_at(x) - .2 <= eave)
    part = type(m)()
    for z in (-half, half):
        out = (0, 0, 1 if z > 0 else -1)
        face(part, 'limewash', [(x1, base, z), (x1, eave, z), (meet, eave, z), (meet, y_at(meet) - .2, z)], out, .75)
        beam(part, rng, (x1, base, z), (x1, eave, z), .13, .13, facing=(1, 0, 0))
    face(part, 'limewash', [(x1, base, -half), (x1, base, half), (x1, eave, half), (x1, top - .1, 0), (x1, eave, -half)], (1, 0, 0), .8, along=(0, 0, 1))
    pane = type(m)()
    opening(pane, rng, 0, (base + eave) / 2 + .06, .56, .54, x1, 1, True)
    merge(part, pane, 90)
    roof = type(m)()
    shakes(roof, rng, half + .24, x1 - x0 + .62, eave - .08, top, .02, 6)
    merge(part, roof, 90, ((x0 + x1) / 2 + .06, 0, 0))
    merge(m, part, 0 if sign > 0 else 180, (0, 0, .35 * sign))


def cottage(m, w, d, h, seed, stone=False, storeys=1):
    """A free-standing dressing house on the footprint of the plain one."""
    rng, Mesh = random.Random(seed), type(m)
    # The ridge runs along X, as on the plain cottages, so the long side faces the lane.
    grey = 'stonework' if stone else 'limewash'
    jetty = .16 if storeys == 2 else 0
    block(m, rng, (0, h / 2, 0), (w, h, d), grey, .82, wear=0, skip=(4, 5))
    for yaw, half, plane, front in ((0, w / 2, d / 2, True), (180, w / 2, d / 2, False), (90, d / 2, w / 2, None), (270, d / 2, w / 2, None)):
        side = Mesh()
        if front:
            wall(side, rng, half, h, plane, ((-.62, .62, 2.05),), (-.70, .70), ((-w * .31, h * .58, .62, .70, True, False, 1), (w * .31, h * .58, .62, .70, rng.random() < .5, False, -1)), stone)
            block(side, rng, (0, 1.0, plane + .02), (1.08, 2.0, .08), 'planking', .62)
            for y in (.5, 1.5):
                block(side, rng, (-.08, y, plane + .07), (.86, .06, .02), 'blackiron')
            beam(side, rng, (-.86, 2.10, plane + .08), (.86, 2.10, plane + .08), .20, .22, tint=.8)
            charm(side, rng, 0, 1.55, plane + .10)
            block(side, rng, (0, .06, plane + .36), (1.30, .14, .60), 'stonework', .7, wear=.03)
            ivy(side, rng, half - 1.0, half, h, plane, 12)
        else:
            wall(side, rng, half, h, plane, (), (), ((0, h * .58, .62, .66, front is None and rng.random() < .55, front is False),), stone)
        merge(m, side, yaw)
    eave = h
    if storeys == 2:
        upper = h + 2.05
        block(m, rng, (0, h + 1.02, 0), (w + 2 * jetty, 2.06, d + 2 * jetty), 'limewash', .8, wear=0, skip=(4,))
        for yaw, half, plane in ((0, w / 2, d / 2), (180, w / 2, d / 2), (90, d / 2, w / 2), (270, d / 2, w / 2)):
            side, half, plane = Mesh(), half + jetty, plane + jetty
            for y in (.08, 1.95):
                beam(side, rng, (-half, y, plane + .035), (half, y, plane + .035), .20, .16)
            for x in (-half + .06, -half * .36, half * .36, half - .06):
                beam(side, rng, (x, .1, plane + .03), (x, 1.95, plane + .03), .15, .13)
            for s in (-1, 1):
                beam(side, rng, (s * (half - .14), .2, plane + .025), (s * half * .42, 1.85, plane + .025), .11, .10)
            if yaw in (0, 180):
                opening(side, rng, 0, 1.05, .66, .78, plane, 1, yaw == 0)
            merge(m, side, yaw, (0, h, 0))
        eave = upper
    span = d + 2 * jetty
    peak = eave + span * .60
    top = Mesh()
    shakes(top, rng, span / 2 + .34, w + 2 * jetty + .62, eave - .14, peak, .15, 11, (rng.random() - .5) * .2)
    for z, front in ((-(w / 2 + jetty) - .02, False), (w / 2 + jetty + .02, True)):
        gable(top, rng, span, z, eave, peak - .05, front, front)
    merge(m, top, 90)
    chimney(m, rng, w * .30, -d * .14, eave - .1, peak + .45, .58, .02)


# Street furniture ----------------------------------------------------------------------------

def stall(m, seed, cloth='awning'):
    rng = random.Random(seed)
    for i in range(5):
        block(m, rng, (0, .76, -.40 + i * .20), (2.06, .06, .19), 'planking', .8)
    for x in (-.88, .88):
        for z in (-.38, .38):
            beam(m, rng, (x, 0, z), (x, .74, z), .10, .10)
        beam(m, rng, (x, .22, -.38), (x, .22, .38), .07, .07, facing=(1, 0, 0))
    face(m, 'sailcloth', [(-1.0, .74, .47), (1.0, .74, .47), (1.0, .16, .50), (-1.0, .16, .50)], (0, 0, 1), .55)
    for x in (-1, 1):
        beam(m, rng, (x, 0, .45), (x, 2.36, .47), .09, .09)
        beam(m, rng, (x, 0, -.55), (x, 2.02, -.60), .09, .09)
    # Patched canvas sagging between the poles, with a torn hem.
    steps = 9
    def cloth_at(i, k):
        x = -1.12 + 2.24 * i / steps
        belly = .15 * math.sin(math.pi * i / steps) * math.sin(math.pi * k / 3)
        return (x, 2.40 - .36 * k / 3 - belly, .62 - 1.42 * k / 3)
    for i in range(steps):
        tone = cloth if i % 2 else 'sailcloth'
        shade = .8 + .3 * rng.random()
        for k in range(3):
            quad = [cloth_at(i, k), cloth_at(i + 1, k), cloth_at(i + 1, k + 1), cloth_at(i, k + 1)]
            face(m, tone, quad, (0, 1, 0), shade)
            face(m, tone, [add(p, (0, -.01, 0)) for p in quad], (0, -1, 0), shade * .55)
        for k, out in ((0, 1), (3, -1)):
            a, b = cloth_at(i, k), cloth_at(i + 1, k)
            tip = add(tuple((a[j] + b[j]) / 2 for j in range(3)), (0, -.20 - .10 * rng.random(), out * .03))
            for sign in (1, -1):
                face(m, tone, [a, b, tip], (0, 0, sign), shade * .8)
    goods = [('straw', .10), ('mossrock', .09), ('tallow', .075), ('awning', .09)]
    for i in range(3):
        x = -.66 + i * .66
        color, size = goods[(i + seed) % 4]
        for s in (-1, 1):
            block(m, rng, (x, .86, .02 + s * .22), (.50, .14, .03), 'planking', .6)
            block(m, rng, (x + s * .25, .86, .02), (.03, .14, .46), 'planking', .6)
        for _ in range(11):
            p = (x + (rng.random() - .5) * .38, .84 + rng.random() * .10, .02 + (rng.random() - .5) * .34)
            tube(m, [add(p, (0, -size * .7, 0)), p, add(p, (.01, size * .75, 0))], [size * .55, size, size * .25], color, 6, .6 + .5 * rng.random())
    lantern(m, rng, (.78, 1.86, .50), .8)


def lantern(m, rng, at, size=1.0):
    x, y, z = at
    s = size
    beam(m, rng, (x, y + .22 * s, z), (x, y + .40 * s, z), .014, .014, 'blackiron')
    for yy, wide in ((-.17, .24), (.15, .26), (.20, .15)):
        block(m, rng, (x, y + yy * s, z), (wide * s, .045 * s, wide * s), 'blackiron', wear=0)
    for dx in (-.09, .09):
        for dz in (-.09, .09):
            block(m, rng, (x + dx * s, y, z + dz * s), (.022 * s, .30 * s, .022 * s), 'blackiron', wear=0)
    block(m, rng, (x, y - .09 * s, z), (.06 * s, .12 * s, .06 * s), 'tallow', .9)
    tube(m, [(x, y - .04 * s, z), (x, y + .02 * s, z), (x, y + .11 * s, z)], [.012 * s, .036 * s, .002], 'flame', 6)


def lantern_post(m, seed):
    rng = random.Random(seed)
    tube(m, [(0, -.05, 0), (.02, .7, .01), (-.03, 1.5, .02), (.01, 2.25, 0), (.12, 2.55, 0), (.30, 2.60, 0), (.42, 2.50, 0)], [.085, .07, .062, .055, .045, .035, .022], 'barkwood', 7, .55)
    for i in range(7):
        a = i * math.tau / 7
        block(m, rng, (.17 * math.cos(a), .06, .17 * math.sin(a)), (.18, .16 + .06 * rng.random(), .15), 'stonework', .7, ((math.cos(a), 0, math.sin(a)), (0, 1, 0), (-math.sin(a), 0, math.cos(a))), .03)
    lantern(m, rng, (.42, 2.14, 0), 1.1)


def well(m, seed=9):
    """The old well: leaning posts, a mossed ring, and candles nobody admits to lighting."""
    rng = random.Random(seed)
    for row in range(4):
        n = 12
        for i in range(n):
            a = (i + row * .5) * math.tau / n
            radial, along = (math.cos(a), 0, math.sin(a)), (-math.sin(a), 0, math.cos(a))
            block(m, rng, (.80 * math.cos(a), .10 + row * .20, .80 * math.sin(a)), (.30 + .05 * rng.random(), .19, .40), 'mossrock' if rng.random() < .35 else 'stonework', .6 + .35 * rng.random(), (radial, (0, 1, 0), along), .028)
    for s in (-1, 1):
        tube(m, [(s * .98, 0, 0), (s * 1.02, .9, .03 * s), (s * .97, 1.6, 0), (s * .99, 2.06, -.02)], [.10, .085, .08, .075], 'barkwood', 7, .6)
        beam(m, rng, (s * .97, 1.52, 0), (s * .55, 2.00, 0), .08, .08)
    tube(m, [(-1.12, 1.50, 0), (0, 1.48, 0), (1.16, 1.50, 0)], [.065, .075, .065], 'barkwood', 8, .8)
    for i in range(7):
        a = i * .9
        tube(m, [(-.24 + i * .08, 1.50 + .085 * math.cos(t), .085 * math.sin(t)) for t in (j * math.tau / 7 for j in range(8))], [.018] * 8, 'tallow', 4, .5)
    beam(m, rng, (.02, .98, .07), (.02, 1.44, .07), .022, .022, 'tallow', .5)
    tube(m, [(.02, .70, .07), (.02, .84, .07), (.02, .98, .07)], [.12, .135, .145], 'planking', 9, .7)
    roof = type(m)()
    shakes(roof, rng, .92, 2.70, 1.93, 2.55, .07, 7, .05)
    merge(m, roof, 90)
    for a, height in ((.4, .11), (.75, .07), (1.1, .14), (3.6, .09), (3.95, .13), (5.2, .10)):
        p = (.82 * math.cos(a), .80, .82 * math.sin(a))
        tube(m, [p, add(p, (0, height, 0))], [.030, .026], 'tallow', 6)
        tube(m, [add(p, (0, height, 0)), add(p, (0, height + .03, 0)), add(p, (0, height + .085, 0))], [.006, .015, .001], 'flame', 5)


# Trees ---------------------------------------------------------------------------------------

def wander(rng, start, direction, length, steps, bend, lift=0.0):
    path, p, d = [start], start, unit(direction)
    for _ in range(steps):
        d = unit((d[0] + (rng.random() - .5) * bend, d[1] + (rng.random() - .5) * bend + lift, d[2] + (rng.random() - .5) * bend))
        p = add(p, d, length / steps)
        path.append(p)
    return path, d


def tree(m, seed, height, spread, trunk, leaves=1.0, lean=.12, limbs=6, clear=.36, size=.62, leaf='leafgloom', bark=.8):
    """A wind-bent, twisted tree: visible limbs with leaves only where the light still reaches."""
    rng = random.Random(seed)
    a = rng.random() * math.tau
    path, _ = wander(rng, (0, -.12, 0), (math.cos(a) * lean, 1, math.sin(a) * lean), height * .74, 8, .55, .16)
    n = len(path)
    tube(m, path, [trunk * (1.35 if i == 0 else 1.05 - .82 * i / (n - 1)) for i in range(n)], 'barkwood', 9, bark, .5)
    for i in range(6):
        t = i * math.tau / 6 + rng.random() * .5
        r = trunk * (2.3 + 1.1 * rng.random())
        tube(m, [(0, trunk * 1.7, 0), (math.cos(t) * trunk * .95, trunk * .72, math.sin(t) * trunk * .95), (math.cos(t) * r, -.07, math.sin(t) * r)], [trunk * .50, trunk * .42, trunk * .10], 'barkwood', 5, bark * .9)
    tips = [path[-1]]
    for i in range(limbs):
        k = clear + (1 - clear) * (i + .6 * rng.random()) / limbs
        index = min(n - 2, int(k * (n - 1)))
        t = i * 2.4 + rng.random() * .8 + a
        reach = spread * (1.08 - .42 * k) * (.75 + .4 * rng.random())
        limb, heading = wander(rng, path[index], (math.cos(t), .30 + .55 * k, math.sin(t)), reach * 1.15, 5, .80, .10)
        base = trunk * (.60 - .36 * k)
        tube(m, limb, [base * (1 - .82 * j / 5) for j in range(6)], 'barkwood', 6, bark)
        tips.append(limb[-1])
        for j in range(3):
            s = t + (rng.random() - .5) * 2.6
            twig, _ = wander(rng, limb[2 + j], (math.cos(s), .25 + .5 * rng.random(), math.sin(s)), reach * (.62 - .1 * j), 4, .95, .05)
            tube(m, twig, [base * .34 * (1 - .86 * q / 4) for q in range(5)], 'barkwood', 4, bark)
            tips += [twig[-1], twig[2]]
    heart = tuple(sum(p[i] for p in tips) / len(tips) for i in range(3))
    heart = (heart[0], heart[1] - .5, heart[2])
    for tip in tips:
        for _ in range(3):
            if rng.random() > leaves:
                continue
            p = add(tip, tuple((rng.random() - .5) * size * .9 for _ in range(3)))
            roll, tilt = rng.random() * math.tau, rng.random() * math.tau
            right = unit((math.cos(roll), (rng.random() - .5) * .5, math.sin(roll)))
            up = unit(cross(right, (math.cos(tilt) * .8, .55, math.sin(tilt) * .8)))
            extent = size * (.72 + .5 * rng.random())
            shade = .62 + .5 * rng.random() + .22 * (p[1] > heart[1] + .6)
            card(m, p, tuple(v * extent for v in right), tuple(v * extent for v in up), leaf, shade, heart)
    return m


def fir(m, seed, height, spread):
    rng = random.Random(seed)
    path = [(0, -.1, 0), (.03, height * .33, .02), (-.02, height * .66, .02), (.02, height, 0)]
    tube(m, path, [.21, .15, .09, .015], 'barkwood', 7, .6)
    y, tier = height * .15, 0
    while y < height * .95:
        k = (y / height - .15) / .8
        reach = spread * (1 - k) ** .85 + .16
        for i in range(max(4, round(8 - 3 * k))):
            if rng.random() < .10:
                continue
            a = i * math.tau / max(4, round(8 - 3 * k)) + tier * .7 + rng.random() * .4
            out = (math.cos(a), 0, math.sin(a))
            length = reach * (.8 + .35 * rng.random())
            hang = unit(add(out, (0, -.42 - .25 * rng.random(), 0)))
            side = (-out[2] * length * .36, 0, out[0] * length * .36)
            card(m, add((0, y, 0), hang, length * .52), side, tuple(-v * length * .5 for v in hang), 'leaffir', .6 + .5 * rng.random(), (0, y - .8, 0))
        y += height * (.062 - .018 * k)
        tier += 1


def willow_tree(m, seed=4, height=6.2, spread=2.3):
    """A split-crowned willow trailing grey-green curtains almost to the ground."""
    rng = random.Random(seed)
    trunk, _ = wander(rng, (0, -.12, 0), (.16, 1, -.06), height * .44, 6, .42, .12)
    tube(m, trunk, [.50, .37, .33, .31, .30, .27, .20], 'barkwood', 10, .75, .9)
    for i in range(7):
        t = i * math.tau / 7 + rng.random() * .4
        tube(m, [(0, .55, 0), (math.cos(t) * .34, .24, math.sin(t) * .34), (math.cos(t) * .88, -.08, math.sin(t) * .88)], [.22, .17, .04], 'barkwood', 5, .7)
    crown = trunk[-1]
    for i in range(9):
        t = i * math.tau / 9 + rng.random() * .35
        rise, reach = height * (.30 + .16 * rng.random()), spread * (.78 + .3 * rng.random())
        limb = [add(crown, (0, -.35 * (i % 3), 0))]
        for q in range(1, 7):
            f = q / 6
            limb.append((crown[0] + math.cos(t) * reach * f + (rng.random() - .5) * .16, crown[1] + rise * math.sin(f * math.pi * .72) - .12 * f, crown[2] + math.sin(t) * reach * f + (rng.random() - .5) * .16))
        tube(m, limb, [.17, .13, .10, .075, .05, .032, .014], 'barkwood', 6, .75)
        for q in range(2, 7):
            for _ in range(3 if q > 3 else 2):
                p = add(limb[q], ((rng.random() - .5) * .6, .08, (rng.random() - .5) * .6))
                drop = min(p[1] - .35, height * (.34 + .24 * rng.random()))
                a = t + math.pi / 2 + (rng.random() - .5) * 1.7
                wide = .46 + .22 * rng.random()
                sway = ((rng.random() - .5) * .16, 1, (rng.random() - .5) * .16)
                card(m, add(p, (0, -drop / 2, 0)), (math.cos(a) * wide, 0, math.sin(a) * wide), tuple(v * drop / 2 for v in sway), 'leafwillow', .58 + .52 * rng.random(), (crown[0], p[1] - drop * .8, crown[2]))


def reeds(m, seed, size=.62, count=5):
    """A loose clump of dry stems; the ground hides its feet."""
    rng = random.Random(seed)
    for _ in range(count):
        a, s = rng.random() * math.pi, size * (.75 + .5 * rng.random())
        x, z = (rng.random() - .5) * size * .8, (rng.random() - .5) * size * .8
        card(m, (x, s * .95, z), (math.cos(a) * s * .8, 0, math.sin(a) * s * .8), (0, s, 0), 'sedge', .6 + .5 * rng.random(), (x, -1.2, z))


TREES = {
    'oak': lambda m: tree(m, 11, 4.9, 1.9, .30),
    'oak_broad': lambda m: tree(m, 23, 4.2, 2.1, .33, .85, .10, 7, .30),
    'oak_tall': lambda m: tree(m, 38, 6.2, 1.7, .25, .8, .10, 7, .42),
    'oak_old': lambda m: tree(m, 47, 4.6, 2.2, .42, .16, .30, 7, .28),
    'birch': lambda m: tree(m, 52, 5.4, 1.1, .12, .7, .10, 7, .40, .44, bark=1.7),
    'ash': lambda m: tree(m, 61, 5.6, 1.5, .21, .55, .14, 7, .36),
    'fir': lambda m: fir(m, 73, 5.4, 1.75),
    'apple': lambda m: tree(m, 84, 2.9, 1.5, .20, .45, .24, 6, .30, .46),
}

PROPS = {
    'stall_blue': lambda m: stall(m, 1, 'sailcloth'), 'stall_ember': lambda m: stall(m, 2), 'stall_green': lambda m: stall(m, 3),
    'lantern': lambda m: lantern_post(m, 6),
    'cottage_plain': lambda m: cottage(m, 5.0, 4.0, 2.5, 21), 'cottage_timber': lambda m: cottage(m, 5.6, 4.4, 2.6, 22),
    'cottage_tall': lambda m: cottage(m, 5.2, 4.2, 2.6, 23, True, 2),
}


# The mere ------------------------------------------------------------------------------------

def shore(m, p, jetty=None):
    """Fill the pond's square rim with an uneven bank, so the water reads as a natural mere."""
    x0, x1, z0, z1 = (p[k] for k in ('minX', 'maxX', 'minZ', 'maxZ'))
    rng = random.Random(p['id'])
    cx, cz, hx, hz = (x0 + x1) / 2, (z0 + z1) / 2, (x1 - x0) / 2, (z1 - z0) / 2
    phase = [rng.random() * math.tau for _ in range(4)]
    # Walk the rectangle's outline so the outer edge meets the terrain exactly.
    outline = []
    for (ax, az), (bx, bz) in (((x0, z0), (x0, z1)), ((x0, z1), (x1, z1)), ((x1, z1), (x1, z0)), ((x1, z0), (x0, z0))):
        n = max(8, math.ceil(math.hypot(bx - ax, bz - az) / .5))
        outline += [(ax + (bx - ax) * i / n, az + (bz - az) * i / n) for i in range(n)]
    rings = []
    for x, z in outline:
        a = math.atan2((z - cz) / hz, (x - cx) / hx)
        wave = .085 * math.sin(a * 2 + phase[0]) + .055 * math.sin(a * 5 + phase[1]) + .030 * math.sin(a * 11 + phase[2]) + .014 * math.sin(a * 23 + phase[3])
        edge = .84 + wave
        if jetty and abs(x - jetty) < 2.2 and z > cz:
            edge = max(edge, .955 - .10 * max(0, abs(x - jetty) - 1.1))
        ex, ez = cx + math.cos(a) * hx * edge, cz + math.sin(a) * hz * edge
        # Never outside the authored water, never past its rim.
        ex, ez = max(x0 + .12, min(x1 - .12, ex)), max(z0 + .12, min(z1 - .12, ez))
        mix = lambda t, y: (x + (ex - x) * t, y, z + (ez - z) * t)
        rings.append((mix(0, 0), mix(.45, .035), mix(.86, .0), mix(1.0, -.055), mix(1.10, -.16)))
    for a, b in zip(rings, rings[1:] + rings[:1]):
        for k, (color, shade) in enumerate((('bank', .95), ('bank', .8), ('silt', .75), ('silt', .5))):
            face(m, color, [a[k], b[k], b[k + 1], a[k + 1]], (0, 1, 0), shade, along=(1, 0, 0))
    for i in range(0, len(rings), 2):
        edge = rings[i][3]
        if jetty and abs(edge[0] - jetty) < 1.3 and edge[2] > cz:
            continue
        roll = rng.random()
        if roll < .58:
            for _ in range(2):
                a, s = rng.random() * math.pi, .42 + .40 * rng.random()
                q = (edge[0] + (rng.random() - .5) * .6, 0, edge[2] + (rng.random() - .5) * .6)
                card(m, (q[0], s * .92 - .12, q[2]), (math.cos(a) * s * .8, 0, math.sin(a) * s * .8), (0, s, 0), 'sedge', .6 + .5 * rng.random(), (q[0], -1.2, q[2]))
        elif roll < .84:
            r = .14 + .26 * rng.random()
            tube(m, [(edge[0], -.14, edge[2]), (edge[0], r * .15, edge[2]), (edge[0] + .03, r * .62, edge[2]), (edge[0], r * .85, edge[2])], [r * 1.05, r * 1.15, r * .8, r * .1], 'mossrock', 7, .6 + .4 * rng.random())
