"""Generate the Ember forge hammered-iron grain tile (game/assets/ui/ember/hammered_iron.png).

Stdlib only and seeded, so every run writes identical bytes. The tile wraps on both axes:
large soft hammer dents plus fine grain, standing in for the mockup's feTurbulence overlay
(docs/ui/ember-forge/RsTheme.dc.html, [data-theme=ember] 170deg rule).
Usage: python tools/build_iron_texture.py [--check]
"""
import hashlib
import math
import struct
import sys
import zlib
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]
OUT = ROOT / "game/assets/ui/ember/hammered_iron.png"
SIZE, SEED = 256, 7


def lattice(x, y, period, octave):
    h = (x % period) * 374761393 + (y % period) * 668265263 + octave * 2147483647 + SEED * 1442695041
    h = (h ^ (h >> 13)) * 1274126177 & 0xFFFFFFFF
    return ((h ^ (h >> 16)) & 0xFFFF) / 65535.0


def value_noise(px, py, period, octave):
    cell = SIZE / period
    fx, fy = px / cell, py / cell
    x0, y0 = int(fx), int(fy)
    tx, ty = fx - x0, fy - y0
    sx, sy = tx * tx * (3 - 2 * tx), ty * ty * (3 - 2 * ty)
    a, b = lattice(x0, y0, period, octave), lattice(x0 + 1, y0, period, octave)
    c, d = lattice(x0, y0 + 1, period, octave), lattice(x0 + 1, y0 + 1, period, octave)
    return (a + (b - a) * sx) * (1 - sy) + (c + (d - c) * sx) * sy


def pixels():
    rows = []
    for y in range(SIZE):
        row = bytearray([0])  # PNG filter type None
        for x in range(SIZE):
            dents = value_noise(x, y, 8, 0) * .6 + value_noise(x, y, 16, 1) * .4
            grain = value_noise(x, y, 64, 2) * .5 + value_noise(x, y, 128, 3) * .5
            # Rounded dents read as hammered metal; fine grain keeps flat areas from banding
            v = .5 + (math.copysign(abs(dents - .5) ** .8, dents - .5) * .7 + (grain - .5) * .5)
            g = max(0, min(255, round(v * 255)))
            row += bytes((g, g, g, 255))
        rows.append(bytes(row))
    return b"".join(rows)


def png(raw):
    def chunk(kind, data):
        return struct.pack(">I", len(data)) + kind + data + struct.pack(">I", zlib.crc32(kind + data) & 0xFFFFFFFF)
    header = struct.pack(">IIBBBBB", SIZE, SIZE, 8, 6, 0, 0, 0)
    return b"\x89PNG\r\n\x1a\n" + chunk(b"IHDR", header) + chunk(b"IDAT", zlib.compress(raw, 9)) + chunk(b"IEND", b"")


def main():
    data = png(pixels())
    if "--check" in sys.argv:
        assert OUT.read_bytes() == data, "hammered_iron.png differs from its generator output"
    else:
        OUT.parent.mkdir(parents=True, exist_ok=True)
        OUT.write_bytes(data)
    print(OUT.relative_to(ROOT).as_posix(), hashlib.sha256(data).hexdigest())


if __name__ == "__main__":
    main()
