"""Jackpot's painted surface: for points on a part, their colour (sRGB 0..1), height (metres), roughness and metal."""
import numpy as np

import gadgets
import sculpt
from anatomy import *
from pelage import painted
from sdf import cone, fbm, noise, smooth

C = lambda *c: np.array(c, float) / 255
mix = lambda a, b, t: a + (b - a) * np.clip(np.asarray(t, float), 0, 1)[:, None]
FLAT = dict(head=C(150, 130, 135), tail=C(150, 130, 135), glove=C(48, 40, 50), vest=C(50, 42, 50), coat=C(14, 92, 54), pants=C(54, 46, 54), shoe=C(48, 40, 48), gold=C(240, 176, 50), leather=C(30, 26, 32), eyes=C(250, 248, 240),
            felt=C(14, 100, 58), band=C(28, 24, 30), lapel=C(244, 214, 164), shirt=C(40, 32, 42), tie=C(240, 176, 50), skirt=C(14, 92, 54))
LIGHTS = ('glow_none', (0, 0, 0), 0.0, 0.0), ('glow_none2', (0, 0, 0), 0.0, 0.0)          # (he carries no lamps)
SHARE = {'lapel': 1.7, 'eyes': 2.2, 'gold': 0.75, 'leather': 0.7, 'tail': 0.85}
left = lambda p: p * np.where(p[:, :1] < 0, A(-1, 1, 1), 1.0)
Z = lambda p: np.zeros(len(p))
F = lambda p, v: np.full(len(p), float(v))
line = lambda d, w: np.exp(-(d / w) ** 2)
shrink = lambda p: (p - HEAD_C) / HEAD_K + HEAD_C                       # to the size his head was sculpted at

# --- fur ----------------------------------------------------------------------------------------------------------
COAL = C(30, 24, 34), C(62, 52, 66), C(108, 92, 112)
PALE = C(206, 172, 152), C(240, 214, 190), C(255, 242, 222)
_HEAD = [((0, -0.10, 0.90), (0, 0.10, 0.86), 0.10), ((0.05, -0.09, 0.90), (0.13, 0.04, 0.90), 0.05), ((-0.05, -0.09, 0.90), (-0.13, 0.04, 0.90), 0.05), ((0.05, -0.08, 0.84), (0.18, 0.05, 0.83), 0.04), ((-0.05, -0.08, 0.84), (-0.18, 0.05, 0.83), 0.04),
         ((0.03, -0.10, 0.80), (0.12, 0.03, 0.75), 0.04), ((-0.03, -0.10, 0.80), (-0.12, 0.03, 0.75), 0.04), ((0, -0.17, 0.85), (0, -0.07, 0.92), 0.02), ((0.098, 0.02, 0.93), (0.140, 0.02, 1.06), 0.03), ((-0.098, 0.02, 0.93), (-0.140, 0.02, 1.06), 0.03)]


def inside(P, q):
    """Which of the places q lie in the outline P."""
    r = np.zeros(len(q), bool)
    for (x0, y0), (x1, y1) in zip(P, np.roll(P, -1, 0)):
        c = (y0 > q[:, 1]) != (y1 > q[:, 1])
        r ^= c & (q[:, 0] < (x1 - x0) * (q[:, 1] - y0) / (y1 - y0 + 1e-12) + x0)
    return r


def head(p, n):
    dk, hd, rd, _ = painted(p, n, _HEAD, *COAL, wide=0.011, long=0.052, patch=0.42)
    lt, hl, rl, _ = painted(p, n, _HEAD, *PALE, wide=0.012, long=0.052, patch=0.62, seed=3)
    q = left(shrink(p))
    x, y, z = q.T
    jag = 0.012 * (noise(np.stack([x * 60, y * 60, z * 230], 1), 5) - 0.5) + 0.010 * (noise(np.stack([x * 30, y * 30, z * 110], 1), 6) - 0.5)
    back = smooth(-0.075, 0.010, y)                                                        # 0 on his face, 1 along the side of his head
    j = jag * (0.35 + 0.9 * back)
    # below: the muzzle, the smile and the lower ruff
    top = np.interp(x, [0, 0.014, 0.026, 0.046, 0.072, 0.095, 0.13, 0.20], [0.826, 0.832, 0.842, 0.8405, 0.8400, 0.8400, 0.8360, 0.828]) + j
    low = smooth(0.0022, -0.0022, z - top)
    # above: a pale band over the brow, out past the temple
    a = np.interp(x, [0, 0.012, 0.030, 0.060, 0.085, 0.12, 0.20], [0.935, 0.922, 0.918, 0.9185, 0.905, 0.886, 0.872]) + j
    b = np.interp(x, [0, 0.012, 0.030, 0.060, 0.085, 0.12, 0.20], [0.930, 0.944, 0.944, 0.9360, 0.922, 0.906, 0.900]) + j
    band = smooth(-0.0022, 0.0022, z - a) * smooth(0.0022, -0.0022, z - b) * smooth(0.002, 0.010, x) * smooth(0.090, 0.055, y)
    streak = smooth(0.0016, 0.0006, np.abs(x - 0.024 - 0.25 * (z - 0.90))) * (z > 0.905) * (z < 0.955) * (y < -0.02)      # hairs of it up his forehead
    k = np.maximum(np.maximum(low, band), 0.9 * streak)
    ear = np.zeros(len(p))
    base, up = EAR0[0], unit(EAR0[2] - EAR0[0])
    h = (q - base) @ up
    ear = smooth(0.012, 0.026, h) * (np.linalg.norm(q - base - np.outer(h, up), axis=1) < 0.075)
    k = k * (1 - ear)
    c, hh, r = mix(dk, lt, k), hd + (hl - hd) * k, rd
    # ears: lilac outside and at the rim, wine inside
    want = A(0.34, -1, 0.02)
    fc = unit(want - up * (want @ up))
    nq = n * np.where(p[:, :1] < 0, A(-1, 1, 1), 1.0)
    cup = ear * smooth(0.10, 0.45, nq @ fc) * smooth(0.0005, 0.004, sculpt.ear_shape(A(1, 1, 1))(q.astype(np.float32)) * -1 + 0.0)
    g = fbm(p * 60, 3, 2)
    out = mix(np.tile(C(122, 104, 124), (len(p), 1)) * (0.75 + 0.5 * g)[:, None], C(196, 172, 184), 0.55 * smooth(0.55, 0.8, g))
    c = mix(c, out, 0.75 * ear)
    inn = mix(np.tile(C(58, 34, 48), (len(p), 1)), C(112, 70, 84), smooth(0.01, 0.10, h) * (0.4 + 0.8 * g))
    c = mix(c, inn, cup)
    # the mask: darkest round the eyes and under the brows
    e = np.linalg.norm((q - EYE0 - A(0.004, 0, 0.004)) / A(0.052, 0.09, 0.036), axis=1)
    fr = smooth(0.0, -0.04, y)
    c = mix(c, C(24, 18, 28), 0.85 * fr * smooth(1.2, 0.85, e) * (1 - low))
    brow = fr * smooth(0.016, 0.010, np.abs(z - np.interp(x, [0, 0.014, 0.05, 0.092], [0.871, 0.876, 0.894, 0.903]))) * smooth(0.108, 0.098, x)
    c = mix(c, C(20, 15, 23), 0.9 * brow)
    # the smile's line
    dm = F(p, 9.0)
    for s, t in zip(sculpt.MOUTH0, sculpt.MOUTH0[1:]):
        dm = np.minimum(dm, cone(s, t, 0, 0)(q.astype(np.float32)))
    c = mix(c, C(58, 30, 36), fr * smooth(0.0052, 0.0028, dm) * 0.95)
    phil = fr * smooth(0.0026, 0.0010, x) * (z < 0.828) * (z > 0.8005) * (y < -0.11)
    c = mix(c, C(96, 60, 62), 0.7 * phil)
    # nose
    v = (q - sculpt.NOSE0) / A(*sculpt.NOSE0_R)
    e = np.linalg.norm(v, axis=1)
    nk = smooth(1.26, 1.12, e)
    w = mix(np.tile(C(22, 17, 24), (len(p), 1)), C(84, 72, 92), 0.7 * smooth(0.0, 0.9, v[:, 2]))
    w = mix(w, C(226, 218, 236), 0.85 * smooth(0.50, 0.25, np.linalg.norm(v - A(0.22, -0.55, 0.76), axis=1)))
    c, hh, r = mix(c, w, nk), hh * (1 - nk), r * (1 - nk) + 0.28 * nk
    return c, hh, r, Z(p)


_TAIL = [(tuple(a), tuple(b), 0.02) for a, b in zip(TAIL, TAIL[1:])]


def tail(p, n):
    P, _ = sculpt.tail_at(np.linspace(0, 5, 101))
    s = np.concatenate([np.linalg.norm(q[:, None] - P[None], axis=2).argmin(1) for q in np.array_split(p, max(1, len(p) // 20000))]) / 20.0
    a = np.arctan2(p[:, 0], (p[:, 2] - 0.5))
    jag = 0.30 * (noise(np.stack([np.cos(a) * 9, np.sin(a) * 9, s * 1.2], 1), 5) - 0.5) + 0.26 * (noise(np.stack([np.cos(a) * 24, np.sin(a) * 24, s * 1.5], 1), 6) - 0.5)
    u = s + jag
    pale = np.zeros(len(p))
    for lo, hi in ((0.95, 1.75), (2.50, 3.25), (4.10, 9)):
        pale = np.maximum(pale, smooth(lo - 0.03, lo + 0.03, u) * smooth(hi + 0.03, hi - 0.03, u))
    dk, hd, r, _ = painted(p, n, _TAIL, *COAL, wide=0.015, long=0.075, patch=0.45)
    lt, hl, _, _ = painted(p, n, _TAIL, *PALE, wide=0.015, long=0.075, patch=0.60, seed=3)
    return mix(dk, lt, pale), 1.3 * (hd + (hl - hd) * pale), r, Z(p)


def eyes(p, n):
    s = np.where(p[:, 0] < 0, -1.0, 1.0)
    d = left(p) - EYE
    d /= np.linalg.norm(d, axis=1, keepdims=True)
    gz = unit(A(-0.02, -1, -0.10))
    a = np.degrees(np.arccos(np.clip(d @ gz, -1, 1)))
    c = mix(np.tile(C(252, 248, 246), (len(p), 1)), C(206, 192, 204), smooth(36, 64, a))
    an = np.arctan2(d[:, 2], d[:, 0])
    ir = mix(C(150, 86, 206), C(76, 30, 128), smooth(14, 25, a + 1.6 * np.sin(an * 19)))
    ir = mix(ir, C(206, 150, 248), 0.85 * smooth(0.0, -0.32, d[:, 2]) * smooth(24, 15, a))
    ir = mix(ir, C(38, 14, 70), smooth(0.02, 0.28, d[:, 2]) * 0.6)
    c = mix(c, ir, smooth(26.5, 25.0, a))
    c = mix(c, C(30, 12, 48), smooth(23.0, 24.6, a) * smooth(27.2, 25.8, a))
    c = mix(c, C(12, 6, 16), smooth(13.6, 12.4, a))
    for x, z, r in ((-0.24, 0.14, 5.4), (0.10, -0.22, 2.4)):
        g = unit(A(x, -1, z))
        w = np.degrees(np.arccos(np.clip((d * np.stack([g[0] * s, F(p, g[1]), F(p, g[2])], 1)).sum(1), -1, 1)))
        c = mix(c, C(255, 255, 255), smooth(r, r - 1.4, w))
    return c, Z(p), F(p, 0.12), Z(p)


# --- cloth ----------------------------------------------------------------------------------------------------------
def cloth(lo, md, hi, weave=1500, spot=18, rough=0.92, amp=0.00016, top=0.35):
    def fn(p, n):
        g = fbm(p * spot, 31, 3)
        th = 0.5 + 0.25 * np.sin((p[:, 0] + 0.7 * p[:, 1]) * weave) + 0.25 * np.sin((p[:, 2] + 0.3 * p[:, 1]) * weave)
        c = mix(lo, md, smooth(0.24, 0.56, g + 0.10 * (th - 0.5)))
        c = mix(c, hi, 0.40 * smooth(0.55, 0.85, g) + top * smooth(0.1, 0.95, n[:, 2]))
        return c, th * amp + g * 0.0010, F(p, rough), Z(p)
    return fn


_green = cloth(C(6, 60, 36), C(12, 84, 50), C(38, 130, 82), spot=10, rough=0.80)
black = cloth(C(30, 25, 31), C(48, 41, 49), C(86, 76, 86), spot=12, rough=0.86)
felt = cloth(C(8, 70, 40), C(16, 98, 58), C(48, 146, 94), weave=2600, spot=26, rough=0.95)
lining = cloth(C(70, 8, 30), C(108, 16, 46), C(150, 40, 72), spot=14, rough=0.55)
glove = cloth(C(28, 23, 30), C(48, 40, 50), C(92, 80, 94), spot=14, rough=0.62, amp=0)
band = cloth(C(18, 15, 20), C(34, 29, 36), C(70, 62, 74), rough=0.5)
_tie = cloth(C(196, 126, 22), C(240, 176, 48), C(255, 224, 124), spot=12, rough=0.42)


def coat(p, n):
    c, h, r, m = _green(p, n)
    q = left(p)
    seam = line(p[:, 0], 0.0014) * (p[:, 1] > 0.04) * (p[:, 2] < 0.745)
    t = (q - SHOULDER) @ ARM
    arm = q[:, 0] > 0.13
    seam = np.maximum(seam, line(t - 0.012 + 0.25 * np.abs(p[:, 1] - 0.012), 0.0013) * (q[:, 0] > 0.10) * ~(t > 0.05))
    seam = np.maximum(seam, line(q[:, 1] - 0.030, 0.0011) * arm * (n[:, 1] > 0))
    c = mix(c, C(4, 36, 22), 0.75 * seam)
    ax = unit(WRIST - ELBOW)
    u = (q - ELBOW) @ ax
    rad = np.linalg.norm(q - ELBOW - np.outer(u, ax), axis=1)
    nq = n * np.where(p[:, :1] < 0, A(-1, 1, 1), 1.0)
    inn = (u > sculpt.CUFF[0] + 0.020) & arm & (((nq * (q - ELBOW - np.outer(u, ax))).sum(1) < -0.2 * rad) | (nq @ ax > 0.8))
    d = lining(p, n)[0] * 0.55
    return np.where(inn[:, None], d, c), h - 0.0010 * seam, r, m


def skirt(p, n):
    c, h, r, m = _green(p, n)
    inner = (n[:, 0] * p[:, 0] + n[:, 1] * (p[:, 1] - 0.006)) < 0
    l, hl, rl, _ = lining(p, n)
    return np.where(inner[:, None], l, c), h, np.where(inner, rl, r), m


def vest(p, n):
    c, h, r, m = black(p, n)
    ax, z = np.abs(p[:, 0]), p[:, 2]
    fr = p[:, 1] < -0.02
    v = (ax - sculpt.neckline(z)) * 0.88
    shirt = ((v < 0.0008) & fr) | (z > 0.755)
    s, hs, rs, _ = cloth(C(36, 26, 40), C(58, 44, 62), C(98, 78, 102), rough=0.7)(p, n)
    k = 0.75 * line(p[:, 0] + 0.001, 0.0011) * (z < 0.664) * fr + 0.8 * line(v - 0.0225, 0.0012) * fr * (z > 0.655) + 0.7 * line(v, 0.0011) * fr
    k = np.maximum(k, 0.6 * line(ax - 0.048 - 0.10 * (z - 0.6), 0.0011) * fr * (z < 0.64))
    pk = line(z - 0.606 - 0.12 * (ax - 0.05), 0.0016) * (np.abs(ax - 0.058) < 0.017) * fr
    c = mix(c, C(14, 10, 15), np.maximum(k, 0.8 * pk))
    c = mix(c, C(104, 92, 104), 0.5 * line(z - 0.6035 - 0.12 * (ax - 0.05), 0.0012) * (np.abs(ax - 0.058) < 0.017) * fr)
    return np.where(shirt[:, None], s, c), np.where(shirt, hs, h - 0.0010 * k), np.where(shirt, rs, r), m


def tie(p, n):
    c, h, r, m = _tie(p, n)
    u = (p[:, 2] + 0.9 * p[:, 0]) / 0.016
    k = smooth(0.75, 0.9, np.sin(u * 2 * np.pi)) * (p[:, 2] < 0.734)
    return mix(mix(c, C(206, 132, 22), 0.55 * k), C(150, 86, 14), 0.6 * line(p[:, 2] - 0.7355, 0.0018)), h, r, F(p, 0.1)


GOLD = C(188, 110, 16), C(240, 170, 40), C(255, 228, 132)


def gilt(p, n):
    g = fbm(p * 24, 71, 3)
    c = mix(GOLD[0], GOLD[1], smooth(0.22, 0.55, g))
    c = mix(c, GOLD[2], 0.60 * smooth(0.0, 0.95, n[:, 2]) + 0.20 * smooth(0.58, 0.85, g))
    c = mix(c, GOLD[0] * 0.8, 0.45 * smooth(-0.2, -0.9, n[:, 2]))
    return c, 0.0004 * (g - 0.5), 0.30 + 0.14 * (g - 0.5), F(p, 0.25)


def pants(p, n):
    c, h, r, m = black(p, n)
    q = left(p)
    z = q[:, 2]
    P = np.array([HIP + A(0, 0, 0.06), HIP, KNEE, ANKLE, ANKLE - A(0, 0, 0.05)])[::-1]
    cx, cy = np.interp(z, P[:, 2], P[:, 0]), np.interp(z, P[:, 2], P[:, 1])
    rx, ry = q[:, 0] - cx, q[:, 1] - cy
    a, rad = np.arctan2(rx, -ry), np.hypot(rx, ry)
    off = 0.10 * smooth(0.315, 0.29, z) + 0.05 * np.sin(z * 26)                 # they kink at the knee
    d = np.minimum(np.abs(a - 0.80 - off), np.abs(a - 1.42 - off)) * rad
    k = smooth(0.0040, 0.0028, d) * (z < 0.535)
    pocket = line(z - 0.505 - 0.55 * (q[:, 0] - 0.09), 0.0030) * (q[:, 0] > 0.050) * (q[:, 1] < 0.0) * (z > 0.47)
    k = np.maximum(k, smooth(0.35, 0.6, pocket))
    g, _, rg, _ = gilt(p, n)
    seam = np.maximum(line(d - 0.0046, 0.0009) * (z < 0.535), line(p[:, 0], 0.0013) * (z > 0.45))
    c = mix(c, C(16, 12, 16), 0.7 * seam)
    return mix(c, g, k), h + 0.0006 * k, r + (0.42 - r) * k, 0.15 * k


def shoe(p, n):
    q = left(p)
    g = fbm(p * 24, 97, 3)
    c = mix(C(24, 19, 26), C(44, 36, 46), smooth(0.25, 0.6, g))
    c = mix(c, C(112, 98, 116), 0.55 * smooth(0.35, 0.98, n[:, 2]))
    y = q[:, 1] + 0.55 * (q[:, 0] - 0.111) ** 2 / 0.05
    cap = (y < -0.0975) & (q[:, 2] > 0.0225)
    z = q[:, 2]
    welt = smooth(0.0118, 0.0130, z) * smooth(0.0245, 0.0232, z)
    G, _, rg, _ = gilt(p, n)
    k = np.maximum(cap, welt)
    c = mix(c, C(12, 9, 13), 0.8 * line(y + 0.0965, 0.0020) * (z > 0.024) + 0.6 * line(y + 0.076, 0.0011) * (z > 0.024) + 0.6 * line(q[:, 1] - 0.012 - 0.3 * (z - 0.08), 0.0012) * (z > 0.024) * (np.abs(n[:, 0]) > 0.4))
    c = mix(c, G, k)
    c = mix(c, C(255, 246, 196), 0.55 * cap * smooth(0.75, 0.95, n @ unit(A(0.1, -0.35, 0.93))))
    return c, 0.0006 * (g - 0.5) * (1 - k), 0.34 - 0.04 * k, 0.25 * k


def leather(p, n):
    g = fbm(p * 34, 61, 3)
    c = mix(C(20, 16, 21), C(36, 30, 38), smooth(0.25, 0.62, g))
    return mix(c, C(80, 70, 84), 0.40 * smooth(0.3, 0.95, n[:, 2])), 0.0008 * (g - 0.5), F(p, 0.45), Z(p)


def lapel(p, n):
    """Parchment, as a playing card: a spade over a club."""
    q = left(p)
    g = fbm(p * 40, 63, 3)
    c = mix(C(226, 186, 130), C(248, 222, 174), smooth(0.2, 0.6, g))
    c = mix(c, C(255, 240, 208), 0.4 * smooth(0.0, 0.5, n[:, 2]))
    x = q[:, 0] - sculpt.edge_x(q[:, 2])
    for kind, z0, x0, s in (('spade', 0.7120, 0.0195, 0.0135), ('club', 0.6810, 0.0150, 0.0105)):
        on = inside(sculpt.pip(kind) * s, np.stack([x - x0, q[:, 2] - z0], 1))
        c = np.where(on[:, None], C(24, 18, 26), c)
    return c, Z(p), F(p, 0.6), Z(p)


PAINT = {'head': head, 'tail': tail, 'glove': glove, 'vest': vest, 'coat': coat, 'pants': pants, 'shoe': shoe, 'gold': gilt, 'leather': leather, 'eyes': eyes, 'felt': felt, 'band': band, 'lapel': lapel,
         'shirt': cloth(C(36, 26, 40), C(58, 44, 62), C(98, 78, 102), rough=0.7), 'tie': tie, 'skirt': skirt}


# --- what he conjures (gadgets.py): painted at true size ------------------------------------------------------------------
def solid(c, hi=None, rough=0.5, metal=0.0):
    hi = np.clip(c * 1.5 + 0.08, 0, 1) if hi is None else hi

    def fn(p, n):
        g = fbm(p * 30, 61, 3)
        k = mix(np.tile(c, (len(p), 1)) * (0.80 + 0.40 * g)[:, None], hi, 0.45 * smooth(0.2, 0.98, n[:, 1]) + 0.25 * smooth(0.55, 0.85, g))
        return np.clip(k, 0, 1), Z(p), F(p, rough), F(p, metal)
    return fn


def glowing(c):
    return lambda p, n: (np.tile(c, (len(p), 1)), Z(p), F(p, 0), F(p, 1))              # (full metal, no roughness: gives its own light)


def card(kind, red):
    """x up the card, y its face, z across: corner marks, a big suit; the back a gold lattice on black."""
    ink = C(196, 20, 44) if red else C(20, 16, 24)

    def fn(p, n):
        x, z = p[:, 0] - gadgets.CARD_AT, p[:, 2]
        H, W = gadgets.CARD
        c = np.tile(C(255, 248, 230), (len(p), 1))
        on = inside(sculpt.pip(kind) * W * 0.58, np.stack([z, x], 1))
        for s in (1, -1):
            on |= inside(sculpt.pip(kind) * W * 0.17, np.stack([z * s + W * 0.72, x * s - H * 0.58], 1))
            on |= (np.abs(np.abs(z * s + W * 0.72) - (0.80 * H - x * s) * 0.35 - 0.0002) < 0.0012) & (x * s > 0.72 * H) & (x * s < 0.88 * H)
        c = np.where(on[:, None], ink, c)
        b = n[:, 1] < -0.3
        lat = np.abs(np.sin((x + z) * 220)) * np.abs(np.sin((x - z) * 220))
        k = np.tile(C(26, 20, 30), (len(p), 1))
        k = np.where(((lat < 0.16) & (np.abs(x) < H * 0.80) & (np.abs(z) < W * 0.72))[:, None], C(236, 166, 40), k)
        c = np.where(b[:, None], k, c)
        e = np.maximum(np.abs(x) - H * 0.93, np.abs(z) - W * 0.90) > 0
        on = e | (np.abs(n[:, 1]) < 0.4)
        c = np.where(on[:, None], C(255, 200, 60), c)
        return c, Z(p), np.where(on, 0, 0.5), np.where(on, 1, 0)
    return fn


def die(p, n):
    """Two dice: pips by the face a place lies on."""
    q = p.copy()
    q[:, 0] -= np.where(q[:, 0] > 0, 1, -1) * gadgets.DIE_AT
    s = gadgets.DIE
    ax = np.abs(q).argmax(1)
    r = np.arange(len(q))
    sg = np.sign(q[r, ax])
    num = np.where(sg > 0, np.array([1, 2, 3])[ax], np.array([6, 5, 4])[ax])
    u, v = q[r, (ax + 1) % 3] / s, q[r, (ax + 2) % 3] / s
    dot = np.zeros(len(q), bool)
    at = {1: [(0, 0)], 2: [(-.5, -.5), (.5, .5)], 3: [(-.5, -.5), (0, 0), (.5, .5)], 4: [(-.5, -.5), (.5, .5), (-.5, .5), (.5, -.5)], 5: [(-.5, -.5), (.5, .5), (-.5, .5), (.5, -.5), (0, 0)],
          6: [(-.5, -.55), (.5, .55), (-.5, .55), (.5, -.55), (-.5, 0), (.5, 0)]}
    for k, L in at.items():
        for a, b in L:
            dot |= (num == k) & (np.hypot(u - a, v - b) < (0.30 if k == 1 else 0.19))
    c = mix(np.tile(C(250, 176, 34), (len(p), 1)), C(255, 226, 110), smooth(0.2, 1.0, n[:, 1]) + 0.4 * fbm(p * 60, 3, 2))
    return np.where(dot[:, None], C(34, 18, 20), c), Z(p), F(p, 0.28), Z(p)


def reels(p, n):
    """Nine windows: a bag, a lid and an umbrella, in turn."""
    y, z = p[:, 1] - gadgets.REEL_Y, p[:, 2]
    w, h = gadgets.REEL
    i, j = np.clip(np.floor((z + 1.5 * w) / w), 0, 2), np.clip(np.floor((y + 1.5 * h) / h), 0, 2)
    u, v = (z + 1.5 * w - (i + 0.5) * w) / w * 2, (y + 1.5 * h - (j + 0.5) * h) / h * 2
    c = mix(np.tile(C(255, 246, 220), (len(p), 1)), C(214, 176, 120), 0.7 * smooth(0.5, 1.0, np.abs(y) / (1.5 * h)))
    k = (i * 2 + j) % 3
    bag = (k == 0) & ((np.hypot(u, (v + 0.15) * 1.05) < 0.56) | ((np.abs(u) < 0.20) & (v > 0.3) & (v < 0.74)))
    lid = (k == 1) & (np.hypot(u, v * 1.5) < 0.64)
    can = (k == 2) & (np.hypot(u, v + 0.02) < 0.64) & (v > -0.02 + 0.10 * np.abs(np.sin(u * 7.4)))
    stick = (k == 2) & (((np.abs(u) < 0.05) & (v < 0.6) & (v > -0.6)) | ((np.abs(np.hypot(u - 0.14, v + 0.58) - 0.14) < 0.05) & (v < -0.55)))
    for on, col in ((bag, C(58, 53, 78)), (bag & (np.abs(v - 0.40) < 0.08), C(240, 172, 40)), (lid, C(140, 148, 158)), (lid & (np.hypot(u, v * 1.5) < 0.42), C(196, 204, 212)), (lid & (np.hypot(u, v * 1.5) < 0.14), C(90, 96, 106)), (can, C(150, 24, 58)), (stick, C(60, 40, 34))):
        c = np.where(on[:, None], col, c)
    ln = np.minimum(np.abs(np.abs(z) - w / 2), np.abs(np.abs(z) - 1.5 * w))
    c = np.where((ln < 0.0035)[:, None], C(120, 74, 14), c)
    return c, Z(p), F(p, 0.45), Z(p)


def wheel_top(p, n):
    a, r = np.arctan2(p[:, 1], p[:, 0]), np.hypot(p[:, 0], p[:, 1])
    k = np.floor((a + np.pi) / (2 * np.pi) * 24).astype(int) % 24
    c = np.where((k == 0)[:, None], C(20, 140, 70), np.where((k % 2 == 0)[:, None], C(196, 24, 44), C(28, 22, 30)))
    sp = np.abs(((a + np.pi) / (2 * np.pi) * 24) % 1 - 0.5) > 0.5 - 0.0032 / np.maximum(0.02, r) * 24 / 6.28
    ring = np.abs(r - 0.225) < 0.006
    c = np.where((sp | ring)[:, None], C(255, 206, 84), c)
    pale = (np.abs(r - 0.300) < 0.017) & (np.abs(((a + np.pi) / (2 * np.pi) * 24) % 1 - 0.5) < 0.18)
    c = np.where(pale[:, None], C(255, 240, 210), c)
    return c, Z(p), np.where(sp | ring, 0, 0.35), np.where(sp | ring, 1, 0)


wood = solid(C(96, 44, 22), C(178, 98, 52), 0.42)
steel = solid(C(128, 136, 148), C(214, 222, 232), 0.34, 0.3)
_THINGS = dict(gold=gilt, gild=glowing(C(255, 196, 52)), black=solid(C(34, 28, 38), C(92, 80, 98), 0.45), green=solid(C(14, 96, 56), C(52, 156, 98), 0.5), red=solid(C(150, 20, 46), C(222, 70, 88), 0.5),
               cream=solid(C(244, 220, 178), C(255, 246, 222), 0.5), wood=wood, steel=steel, spade=card('spade', False), heart=card('heart', True), diamond=card('diamond', True), club=card('club', False),
               die=die, reels=reels, wheeltop=wheel_top, bag=solid(C(44, 40, 62), C(140, 134, 172), 0.32), canopy=solid(C(122, 18, 48), C(186, 54, 84), 0.7), feltgreen=solid(C(16, 110, 62), C(40, 142, 86), 0.95),
               lamp=glowing(C(255, 236, 150)))


def _tiny(fn, name):
    at = den(name)

    def paint(p, n):
        c, h, r, m = fn((p - at) / SMALL, n)
        return c, h * SMALL, r, m
    return paint


for _n in GADGETS:
    for _p in gadgets.PAINTS[_n]:
        PAINT[f'g_{_n}:{_p}'] = _tiny(_THINGS[_p], _n)
        FLAT[f'g_{_n}:{_p}'] = C(200, 160, 60)
        SHARE[f'g_{_n}:{_p}'] = {'wheel': 0.55, 'slot': 0.60, 'table': 0.45, 'fist': 0.30, 'canopy': 0.45, 'bag': 0.5, 'stool': 0.4, 'knuckles': 0.45, 'bigchip': 0.55, 'lid': 0.6}.get(_n, 1.0) * (1.6 if _p in ('reels', 'spade', 'heart', 'die', 'diamond', 'club') else 1) / SMALL
