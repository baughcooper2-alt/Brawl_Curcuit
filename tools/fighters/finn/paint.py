"""Finn's painted surface: for points on a part, their colour (sRGB 0..1), height (metres), roughness and metal.
His spots and gills give their own light in the game (full metal with no roughness: Toon.shader)."""
import functools

import numpy as np

import sculpt
from anatomy import *
from sdf import cone, fbm, noise, smooth

C = lambda *c: np.array(c, float) / 255
mix = lambda a, b, t: a + (b - a) * np.clip(np.asarray(t, float), 0, 1)[:, None]
FLAT = dict(skin=C(20, 70, 200), eyes=C(250, 248, 240))
GAZE = 0.25, -1, 0.13
LIGHTS = ('glow_none', (0, 0, 0), 0.0, 0.0), ('glow_none2', (0, 0, 0), 0.0, 0.0)
left = lambda p: p * np.where(p[:, :1] < 0, A(-1, 1, 1), 1.0)
Z = lambda p: np.zeros(len(p))
F = lambda p, v: np.full(len(p), float(v))

BLUE_LO, BLUE, BLUE_HI = C(2, 28, 116), C(4, 60, 200), C(20, 112, 242)
CREAM_LO, CREAM, CREAM_HI = C(204, 190, 192), C(238, 228, 222), C(255, 250, 244)
CYAN_LO, CYAN, CYAN_HI = C(0, 128, 236), C(12, 200, 255), C(170, 250, 255)
TOE = C(168, 190, 238)

# his spots off the turnaround: (x, y, radius) in the side, top, back and front pictures
SIDE = [(759, 122, 8.0), (732, 142, 7.3), (765, 154, 7.2), (624, 158, 6.0), (657, 166, 6.4), (682, 164, 4.9), (713, 166, 5.0), (750, 180, 4.7), (729, 186, 7.6), (537, 188, 4.7), (690, 192, 8.4), (644, 199, 9.4), (782, 209, 8.6),
        (819, 208, 5.8), (734, 222, 9.7), (687, 231, 10.6), (871, 228, 6.2), (831, 235, 8.4), (781, 249, 10.4), (887, 253, 8.8), (731, 266, 9.0), (835, 270, 8.4), (921, 221, 8.6), (923, 190, 6.4), (927, 162, 7.3),
        (838, 327, 5.8), (817, 338, 8.2), (841, 361, 8.0), (848, 377, 3.6), (633, 340, 7.6), (618, 368, 8.2), (612, 186, 5.2)]
TOP = [(646, 647, 8.9), (700, 644, 5.9), (683, 674, 8.3), (727, 675, 7.7), (640, 688, 9.2), (597, 690, 8.8), (578, 727, 9.8), (627, 727, 8.2), (550, 699, 7.0), (534, 727, 6.4), (768, 682, 7.8), (809, 698, 7.4), (812, 726, 5.0),
       (845, 726, 7.6), (788, 662, 5.6), (596, 659, 5.7), (751, 651, 7.0)]
BACK = [(292, 582, 8.3), (313, 565, 7.5), (274, 616, 7.6), (253, 648, 8.0), (303, 551, 4.2)]
HEAD = [(287, 177, 7.4), (255, 188, 5.2), (257, 156, 7.0)]


@functools.lru_cache(None)
def spots():
    """[(place, radius)], both sides."""
    f = sculpt.skin().fn()

    def shoot(o, d):
        """The first skin met from places o going along d."""
        o = np.asarray(o, float).copy()
        t, ok = np.zeros(len(o)), np.zeros(len(o), bool)
        for _ in range(900):
            v = f(o + d * t[:, None])
            ok |= v <= 0.0006
            t = np.where(ok, t, t + 0.0016)
        q = o + d * t[:, None]
        e = 0.004
        g = np.stack([f(q + e * np.eye(3)[i]) - f(q - e * np.eye(3)[i]) for i in range(3)], 1)
        return q, g / np.maximum(1e-9, np.linalg.norm(g, axis=1, keepdims=True)), ok
    out = []

    def put(q, n, ok, d, rad, least):
        for a, b, o, r in zip(q, n, ok, rad):
            if o and -(b @ d) > least and all(np.linalg.norm(a - c) > (r + s) * 1.15 for c, s in out):
                out.append((a, r))
    s = np.array(SIDE, float)
    d = A(-1, 0, 0)
    put(*shoot(np.stack([F(s, 0.46), (s[:, 0] - 728) * PX, (425 - s[:, 1]) * PX], 1), d), d, s[:, 2] * PX, 0.55)
    s = np.array(TOP, float)
    d = A(0, 0, -1)
    put(*shoot(np.stack([np.abs(s[:, 1] - 728) * PX, (s[:, 0] - 728) * PX, F(s, 1.04)], 1), d), d, s[:, 2] * PX, 0.55)
    s = np.array(HEAD, float)
    d = A(0, 1, 0)
    put(*shoot(np.stack([np.abs(s[:, 0] - 257) * PX, F(s, -0.61), (425 - s[:, 1]) * PX], 1), d), d, s[:, 2] * PX, 0.4)
    s = np.array(BACK, float)
    for way in (-1, 1):
        d = A(0, way, 0)
        put(*shoot(np.stack([np.abs(s[:, 0] - 253) * PX, F(s, 0.67 if way < 0 else 0.42), (925 - s[:, 1]) * PX - 0.012], 1), d), d, s[:, 2] * PX, 0.2)
    return out + [(p * MIRROR, r) for p, r in out if p[0] > 0.012]


# where his blue ends on his side: (how far back, how high)
EDGE = np.array([(-0.60, 0.575), (-0.50, 0.560), (-0.44, 0.520), (-0.385, 0.490), (-0.352, 0.440), (-0.336, 0.370), (-0.300, 0.300), (-0.240, 0.258), (-0.110, 0.258), (-0.03, 0.300), (0.040, 0.334), (0.160, 0.345),
                 (0.290, 0.322), (0.390, 0.312), (0.460, 0.352), (0.520, 0.450), (0.60, 0.60)])


def blue(p, n):
    """1 where he is blue, 0 where he is cream."""
    q = left(p)
    nx = n[:, 0] * np.where(p[:, 0] < 0, -1, 1)
    y, z = q[:, 1], q[:, 2]
    e = np.interp(y, EDGE[:, 0], EDGE[:, 1])
    # in front, the white of his lip runs up between his eyes a little and under them
    front = smooth(-0.40, -0.47, y)
    e = e + front * (0.006 - 0.016 * smooth(0.05, 0.20, q[:, 0]))
    b = smooth(-0.013, 0.013, z - e)
    # his legs: blue outside, cream inside and at the paw
    t = sculpt.trunk(p)
    fore = y < 0.0
    on = smooth(0.004, 0.030, t) * (z < 0.36) * (y < 0.42)
    out = np.where(fore, nx * 0.90 - n[:, 1] * 0.42, nx * 0.90 + n[:, 1] * 0.42)
    lg = smooth(-0.12, 0.12, out + 0.10) * smooth(0.100, 0.138, z + 0.02 * out)
    b = b * (1 - on) + lg * on
    # the tail: cream behind and beneath, right up under the flukes
    tl = smooth(0.40, 0.47, y) * smooth(0.36, 0.44, z)
    edge = np.interp(z, [0.36, 0.46, 0.56, 0.66, 0.70], [0.34, 0.52, 0.76, 0.97, 1.30])     # (a wedge that comes to a point under the flukes)
    back = smooth(edge + 0.07, edge - 0.07, n[:, 1] * 0.96 - n[:, 2] * 0.28)
    b = b * (1 - tl) + back * tl
    return b


def grooves(p, b):
    """Soft folds round his throat and across his belly."""
    s = p[:, 1] + 0.55 * np.maximum(0, p[:, 2] - 0.16) * smooth(0.0, -0.25, p[:, 1]) + 0.10 * p[:, 0] ** 2
    k = (1 - b) * smooth(0.012, 0.002, sculpt.trunk(p)) * smooth(-0.50, -0.36, p[:, 1]) * smooth(0.44, 0.36, p[:, 1]) * smooth(0.475, 0.440, p[:, 2])
    w = (s / 0.062) % 1.0
    d = np.minimum(w, 1 - w) * 0.062
    return np.exp(-(d / 0.0052) ** 2) * k


def gill(p):
    """How far inside a crescent a place is, 0..1."""
    q = left(p).astype(np.float32)
    d = np.full(len(p), 9.0)
    for Q, w in sculpt.gills():
        for a, b, r, s in zip(Q, Q[1:], w, w[1:]):
            d = np.minimum(d, cone(a, b, r, s)(q) / max(r, s, 0.004))
    return d


def skin(p, n):
    b = blue(p, n)
    g = fbm(p * 22, 3, 3)
    sky = smooth(-0.2, 1.0, n[:, 2])
    c1 = mix(BLUE_LO * np.ones((len(p), 1)), BLUE, smooth(0.05, 0.75, 0.35 + 0.45 * sky + 0.5 * (g - 0.5)))
    c1 = mix(c1, BLUE_HI, 0.34 * smooth(0.35, 1.0, sky) + 0.25 * smooth(0.55, 0.85, g))
    c2 = mix(CREAM_LO * np.ones((len(p), 1)), CREAM, smooth(-0.9, 0.0, n[:, 2]))
    c2 = mix(c2, CREAM_HI, 0.75 * smooth(-0.1, 0.8, n[:, 2]))
    gr = grooves(p, b)
    c2 = mix(c2, C(196, 176, 184), 0.55 * gr)
    c = mix(c2, c1, b)
    h = -0.0024 * gr + 0.0006 * (g - 0.5)
    # toe tips, a pale sky blue
    q = left(p)
    for toes in (sculpt.FRONT_TOES, sculpt.HIND_TOES):
        paw = PAW if toes is sculpt.FRONT_TOES else HINDPAW
        for t, r in toes:
            u = unit((t - paw) * A(1, 1, 0))
            c = mix(c, TOE, 0.9 * smooth(0.010, 0.026, (q - t) @ u) * (np.linalg.norm(q - t, axis=1) < r * 1.35))
    # spots, each with a soft halo in the blue
    lit = np.zeros(len(p))
    for at, r in spots():
        d = np.linalg.norm(p - at, axis=1)
        near = d < r * 2.4
        if near.any():
            j = np.nonzero(near)[0]
            e = d[j] / r
            c[j] = mix(c[j], C(20, 120, 250), 0.55 * smooth(2.1, 1.0, e) * b[j])
            k = smooth(1.03, 0.90, e)
            col = mix(mix(np.tile(CYAN_LO, (len(j), 1)), CYAN, smooth(1.0, 0.72, e)), CYAN_HI, 0.8 * smooth(0.62, 0.10, e))
            c[j] = mix(c[j], col, k)
            lit[j] = np.maximum(lit[j], k)
    e = gill(p)
    c = mix(c, C(16, 130, 250), 0.6 * smooth(1.5, 0.2, e) * smooth(0.0, 0.3, b + 0.4))
    k = smooth(0.26, 0.08, e)
    c = mix(c, mix(np.tile(CYAN, (len(p), 1)), CYAN_HI, smooth(0.10, -0.75, e)), k)
    lit = np.maximum(lit, k)
    r = 0.50 + 0.12 * (1 - b) + 0.06 * (g - 0.5)
    on = lit > 0.5
    return c, np.where(on, 0, h), np.where(on, 0, r), np.where(on, 1.0, 0.0)


def eyes(p, n):
    s = np.where(p[:, 0] < 0, -1.0, 1.0)
    d = left(p) - EYE
    d /= np.linalg.norm(d, axis=1, keepdims=True)
    gz = unit(A(*GAZE))
    a = np.degrees(np.arccos(np.clip(d @ gz, -1, 1)))
    side = unit(np.cross(A(0, 0, 1), gz))
    u, v = d @ side, d[:, 2]
    c = mix(np.tile(C(252, 251, 248), (len(p), 1)), C(196, 206, 226), smooth(54, 84, a))
    an = np.arctan2(v, u)
    ir = mix(C(28, 104, 196), C(10, 44, 116), smooth(25, 41, a + 1.3 * np.sin(an * 23)))
    ir = mix(ir, C(70, 176, 248), 0.80 * smooth(0.0, -0.40, v) * smooth(36, 22, a))
    ir = mix(ir, C(6, 22, 66), smooth(0.05, 0.40, v) * 0.7)
    c = mix(c, ir, smooth(43.5, 42.0, a))
    c = mix(c, C(6, 16, 46), smooth(39.6, 41.4, a) * smooth(44.4, 43.0, a))
    c = mix(c, C(5, 7, 16), smooth(29.0, 27.7, a))
    for x, z, r in ((0.22, 0.28, 10.0), (-0.25, -0.24, 5.0)):
        g = unit(gz + side * x + A(0, 0, z))
        w = np.degrees(np.arccos(np.clip(d @ g, -1, 1)))
        c = mix(c, C(255, 255, 255), smooth(r, r - 1.5, w))
    return c, Z(p), F(p, 0.12), Z(p)


PAINT = dict(skin=skin, eyes=eyes)
SHARE = dict(eyes=1.7)
