"""Kroakus's things that leave his hands, as small GLBs in models/props:  python3 props.py  (kit/propkit.py; shapes from sculpt.py, so
what flies is what he wears). All about their middle; the crescent flat to the camera, the kunai's point along +X."""
import os
import sys

import numpy as np

sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), '../kit'))
import sculpt  # noqa: E402
from propkit import O, box, flat, tube, write  # noqa: E402

DARK, EDGE, GOLD, GOLD_LO, RING, CORD, IRON, STEEL = '17694a', 'd3ecdf', 'c07a38', '7d4520', '2c2c32', '6d3b24', '8e979e', '6b757d'
up = lambda v: np.stack([v[..., 0], v[..., 2], -v[..., 1]], -1)                       # the crescent's flat frame -> x, y on the screen


def tris(v, faces, turn=lambda T: T):
    return flat(turn(np.array([[up(v)[f[0]], up(v)[f[i]], up(v)[f[i + 1]]] for f in faces for i in range(1, len(f) - 1)], float)))



def out(T):
    """Each triangle turned to face away from the blade's middle plane (the sculpt's own faces go both ways round)."""
    n = np.cross(T[:, 1] - T[:, 0], T[:, 2] - T[:, 0])[:, 2]
    bad = n * T.mean(1)[:, 2] < 0
    T[bad] = T[bad][:, ::-1]
    return T


# --- the crescent -----------------------------------------------------------------------------------------------------------------
v, fc = sculpt.blade_mesh()
m = 8
edge = [f for f in fc if len(f) == 4 and min(f) % m in (0, 7) and {i % m for i in f} in ({0, 1}, {0, 7})]
body = [f for f in fc if f not in edge]
parts = []
for i in range(3):
    b = sculpt.turn3(v, i)
    parts += [(f'blade{i}', DARK, tris(b, body, out), O), (f'edge{i}', EDGE, tris(b, edge, out), O)]
th = np.linspace(0, 2 * np.pi, 97)[:-1]
r = np.linspace(0.080, 0.200, 241)
rim = []
for t in th:                                                                      # the frame's outline, as the sculpt has it
    d = sculpt.frame2d(np.stack([np.cos(t) * r, 0 * r, np.sin(t) * r], 1))[0]
    ok = (d < 0) | (r < 0.110)
    rim.append(r[ok].max())
rim = np.array(rim)
e = np.stack([np.cos(th), 0 * th, np.sin(th)], 1)


def band(ro, ri, h, c=0.0035):
    """A flat ring between two outlines, h thick either way, bevelled."""
    n = len(th)
    lay = [(ri, -h), (ro - c, -h), (ro, -h + c), (ro, h - c), (ro - c, h), (ri, h)]
    P = np.concatenate([e * np.broadcast_to(q, n)[:, None] + (0, y, 0) for q, y in lay])
    f = [[a * n + j, a * n + (j + 1) % n, b * n + (j + 1) % n, b * n + j] for a, b in zip(range(6), (1, 2, 3, 4, 5, 0)) for j in range(n)]
    return tris(P, [q[::-1] for q in f])


parts += [('frame', GOLD, band(rim, 0.079, 0.0165), O), ('groove', GOLD_LO, band(rim - 0.010, 0.082, 0.0185, 0.001), O), ('collar', GOLD, band(np.full(96, 0.110), 0.079, 0.024), O),
          ('ring', RING, band(np.full(96, 0.0835), 0.0715, 0.0215), O)]
write('kroakusCrescent', parts)

# --- the kunai, its ring and its grip, point first ----------------------------------------------------------
s = np.linspace(0, 1, 9)
w = 0.0265 * np.where(s < 0.26, 0.3 + 0.7 * np.sin(s / 0.26 * np.pi / 2), np.cos((s - 0.26) / 0.74 * np.pi / 2) ** 0.85) + 0.0005
t = 0.0095 * (0.45 + 0.55 * w / w.max())
K = np.array([[[0.150 * a, y * b, z * c] for y, z in ((1, 0), (0, 1), (-1, 0), (0, -1))] for a, b, c in zip(s, w, t)])
q = [[K[i, j], K[i + 1, j], K[i + 1, (j + 1) % 4]] for i in range(8) for j in range(4)] + [[K[i, j], K[i + 1, (j + 1) % 4], K[i, (j + 1) % 4]] for i in range(8) for j in range(4)]
loop = lambda c, R, r0, n=14, k=6, ax=(0, 1), sq=1.0: flat([[p[a % n, b % k], p[(a + 1) % n, b % k], p[(a + 1) % n, (b + 1) % k]] if h else [p[a % n, b % k], p[(a + 1) % n, (b + 1) % k], p[a % n, (b + 1) % k]]
                                                    for p in [_ring(c, R, r0, n, k, ax, sq)] for a in range(n) for b in range(k) for h in (0, 1)])


def _ring(c, R, r0, n, k, ax, sq):
    i, j = ax
    l = 3 - i - j
    P = np.zeros((n, k, 3))
    for a in range(n):
        A = 2 * np.pi * a / n
        for b in range(k):
            B = 2 * np.pi * b / k
            P[a, b, i] = np.cos(A) * (R + r0 * np.cos(B))
            P[a, b, j] = np.sin(A) * (R * sq + r0 * np.cos(B))
            P[a, b, l] = r0 * np.sin(B)
    return P + np.array(c, float)


write('kroakusKunai', [('steel', STEEL, flat(np.array(q)[:, ::-1]), O), ('guard', GOLD, tube([(-0.008, 0.008), (-0.004, 0.015), (0.004, 0.015), (0.008, 0.008)], 0, n=12), O),
                       ('grip', CORD, tube([(-0.052, 0.0095), (-0.030, 0.0110), (-0.006, 0.0095)], 0, n=10), O), ('ring', GOLD, loop((-0.070, 0, 0), 0.0175, 0.0048), O)])

# --- the fly he catches; the bomb he throws down ----------------------------------------------------------------------------------
write('kroakusFly', [('body', '23262b', tube([(-0.5, 0.05), (-0.25, 0.26), (0.10, 0.28), (0.36, 0.16), (0.45, 0.05)], 0, n=10), O), ('eyes', 'b0352a', tube([(0.30, 0.12), (0.42, 0.22), (0.52, 0.10)], 0, n=10), O),
                     ('wingL', 'dfe9ee', box((0, 0, 0), (0.42, 0.03, 0.62)), (-0.10, 0.24, 0.36)), ('wingR', 'dfe9ee', box((0, 0, 0), (0.42, 0.03, 0.62)), (-0.10, 0.24, -0.36))])

# --- the Jade Fall: the giant kunai his hand signs call down, a unit long, its point at the origin, its ring up +Y (the game sizes it) -------
JADE, JADE_HI, JADE_LO = '35c77a', '8df5b4', '137a4c'


def diamond(rows):
    """rows of (height, half width, half depth): a blade with a ridge down the middle of each face"""
    P = np.array([[[a, y, 0], [0, y, b], [-a, y, 0], [0, y, -b]] for y, a, b in rows], float)
    T = [t for i in range(len(rows) - 1) for j in range(4) for t in ([P[i, j], P[i + 1, (j + 1) % 4], P[i, (j + 1) % 4]], [P[i, j], P[i + 1, j], P[i + 1, (j + 1) % 4]])]
    T = np.array([t for t in T if np.linalg.norm(np.cross(t[1] - t[0], t[2] - t[0])) > 1e-9])
    n, m = np.cross(T[:, 1] - T[:, 0], T[:, 2] - T[:, 0]), T.mean(1)
    bad = n[:, 0] * m[:, 0] + n[:, 2] * m[:, 2] < 0
    T[bad] = T[bad][:, ::-1]
    return flat(T)


up_y = lambda pts, n: (lambda M: (M[0][:, [1, 0, 2]] * [1, 1, -1], M[1][:, [1, 0, 2]] * [1, 1, -1]))(tube(pts, 0, n=n))   # (a tube along x stood up)
BLADE = [(0, 0.001, 0.001), (0.16, 0.055, 0.022), (0.36, 0.105, 0.036), (0.50, 0.128, 0.042), (0.56, 0.095, 0.040), (0.62, 0.036, 0.034)]
vein = lambda x, y, a: box((0, 0, 0), (0.010, a, 0.008))
write('kroakusJadeKunai', [('blade', JADE, diamond(BLADE), O), ('edge', JADE_HI, diamond([(y - 0.004, a + 0.010, b * 0.35) for y, a, b in BLADE]), O),
                           ('collar', JADE_LO, up_y([(0.600, 0.030), (0.606, 0.056), (0.634, 0.056), (0.640, 0.030)], 12), O),
                           ('grip', JADE_LO, up_y([(0.63, 0.030), (0.72, 0.036), (0.86, 0.030)], 12), O)]
      + [('wrap%d' % i, JADE_HI, up_y([(y, 0.030), (y + 0.004, 0.042), (y + 0.018, 0.042), (y + 0.022, 0.030)], 12), O) for i, y in enumerate((0.66, 0.71, 0.76, 0.81))]
      + [('ring', JADE, loop((0, 0.93, 0), 0.058, 0.016, n=22, k=8), O)]
      + [('glow_v%d%s' % (i, 'fb'[z < 0]), 'c8ffdb', vein(0, y, a), (0, y, z * d)) for i, (y, a, d) in enumerate(((0.27, 0.10, 0.032), (0.40, 0.09, 0.041), (0.50, 0.04, 0.045))) for z in (1, -1)])
