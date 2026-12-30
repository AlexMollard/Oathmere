"""Click shapes for houses, taken from the geometry that is drawn.

Walls and roof become boxes on a 25 cm grid, so doorways stay open and gables, dormers and
chimneys stop the pointer. The client drops the roof boxes while a roof is hidden.
"""
import numpy as np

CELL = .25
SKIP = {'ivy', 'crow', 'flame'}


def cells(meshes, keep=lambda p: np.ones(len(p), bool)):
    """Every grid cell that a drawn surface passes through."""
    found = set()
    for mesh in meshes:
        for color, vertices in mesh.parts.items():
            if color in SKIP:
                continue
            for a, b, c in np.array([v[:3] for v in vertices], float).reshape(-1, 3, 3):
                n = int(max(np.linalg.norm(b - a), np.linalg.norm(c - a), np.linalg.norm(c - b)) / (CELL * .4)) + 2
                i, j = np.triu_indices(n)
                u, v = i / (n - 1), (n - 1 - j) / (n - 1)
                points = a + u[:, None] * (b - a) + v[:, None] * (c - a)
                points = points[keep(points)]
                found.update(map(tuple, np.unique(np.floor(points / CELL + 1e-6).astype(int), axis=0).tolist()))
    return found


def boxes(found):
    """Merge cells greedily along Y, then X, then Z. Six integers a box: low corner, high corner."""
    left, result = set(found), []
    for start in sorted(found):
        if start not in left:
            continue
        low, high = list(start), [v + 1 for v in start]
        for axis in (1, 0, 2):
            while True:
                spans = [range(low[k], high[k]) for k in range(3)]
                spans[axis] = (high[axis],)
                slab = {(x, y, z) for x in spans[0] for y in spans[1] for z in spans[2]}
                if not slab <= left:
                    break
                high[axis] += 1
        left -= {(x, y, z) for x in range(low[0], high[0]) for y in range(low[1], high[1]) for z in range(low[2], high[2])}
        result += low + high
    return result


def shell(walls, roof, half=3.0):
    """`walls` keeps only the outer shell: furniture has click shapes of its own."""
    outer = cells(walls, lambda p: (p[:, 1] > .1) & (np.maximum(abs(p[:, 0]), abs(p[:, 2])) > half - .35))
    return {'cell': CELL, 'walls': boxes(outer), 'roof': boxes(cells(roof) - outer)}
