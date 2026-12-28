"""Scourge's painted surface: for points on a part, their colour (sRGB 0..1), height (metres), roughness and metal. Colours are sampled
off the owner's key art; his waves and skull are the art's own (decals/). Painted the way the art is: broad flat strokes, dark
creases, and a bright chipped line along every hard edge."""
import functools
import os

import numpy as np

import sculpt
from anatomy import *
from sdf import fbm, noise, smooth

C = lambda *c: np.array(c, float) / 255
HERE = os.path.dirname(os.path.abspath(__file__))
TIP_Z = -0.470                                      # (the anchor's point, below the hand: anchor.TIP)
LIGHTS = ('glow_ember', (1.0, 0.62, 0.12), 0.4, 1.2), ('glow_beam', (0.1, 0.06, 0.01), 0.05, 1.0)      # (the kit's glow parts: he has none)
EDGED = ('gold', 'fringe', 'leather', 'boot', 'steel', 'sole', 'iron', 'gem', 'cream', 'stud', 'ember')
SHARE = {'eye': 2.6, 'hat': 1.7, 'face': 1.5, 'sucker': 1.0, 'cuff': 1.15, 'coat': 1.45, 'dark': 0.45, 'ember': 1.0, 'vest': 0.75, 'lid': 0.7, 'gold': 1.15, 'cream': 1.4, 'pants': 0.8, 'feather': 1.1, 'gem': 1.2, 'iron': 1.15, 'sole': 0.7}

CRIMSON, CRIMSON_HI, CRIMSON_LO = C(196, 44, 66), C(232, 82, 98), C(130, 20, 46)
PINK, PINK_LO = C(230, 134, 118), C(180, 78, 82)
CUP, CUP_IN, CUP_LO = C(248, 190, 164), C(222, 134, 108), C(166, 74, 70)
MASK, MASK_LO, MASK_HI = C(70, 32, 58), C(36, 14, 30), C(108, 54, 92)
TEMPLE, TEMPLE_LO = C(240, 176, 152), C(124, 62, 64)
PLUM, PLUM_HI, PLUM_LO = C(62, 41, 59), C(98, 64, 90), C(34, 21, 32)
NAVY, NAVY_HI, NAVY_LO = C(46, 35, 72), C(74, 54, 106), C(25, 18, 41)
VIOLET, VIOLET_HI, VIOLET_LO = C(60, 43, 80), C(90, 65, 110), C(36, 25, 50)
GOLD, GOLD_HI, GOLD_LO, GOLD_EDGE = C(238, 148, 56), C(255, 184, 84), C(178, 90, 30), C(255, 216, 132)
CREAM, CREAM_LO, LILAC = C(244, 190, 164), C(198, 132, 122), C(192, 144, 180)
WINE, WINE_HI, WINE_LO = C(164, 36, 64), C(206, 66, 96), C(92, 16, 40)
ROPE, ROPE_HI, ROPE_LO = C(226, 142, 82), C(252, 190, 126), C(130, 62, 32)
BLACK, BLACK_HI, BLACK_LO = C(47, 29, 38), C(76, 48, 62), C(25, 15, 21)
HIDE, HIDE_HI, HIDE_LO = C(98, 62, 68), C(144, 96, 100), C(52, 30, 36)
BOOT, BOOT_HI, BOOT_LO = C(76, 47, 52), C(114, 74, 78), C(40, 24, 29)
STEEL, STEEL_HI, STEEL_LO = C(54, 47, 82), C(82, 72, 116), C(32, 27, 48)
IRON, IRON_HI, IRON_LO, IRON_EDGE = C(124, 94, 140), C(180, 142, 188), C(64, 44, 76), C(250, 216, 226)
FLAT = {k: tuple(v ** 2.2) for k, v in dict(face=CRIMSON, arm=CRIMSON, tentacle=CRIMSON, sucker=CUP, eye=C(252, 208, 70), lid=MASK, jacket=PLUM, gold=GOLD, navy=NAVY, fringe=GOLD, cuff=NAVY, vest=BLACK, cream=CREAM, coat=NAVY, sash=WINE,
        rope=ROPE, pants=BLACK, leather=HIDE, stud=HIDE_HI, boot=BOOT, steel=STEEL, sole=BOOT_LO, iron=IRON, ember=IRON, dark=BLACK_LO, hat=PLUM, feather=CREAM, gem=WINE).items()}


def mix(a, b, t):
    return a + (b - a) * np.clip(np.asarray(t, float), 0, 1)[:, None]


def planes(p, size, seed=0):
    """Flat patches of paint: each point takes the number (0..1) of its nearest daub; and how near it is to the next daub's edge."""
    q = np.asarray(p, float) / size
    c = np.floor(q)
    d1, d2, v = np.full(len(q), 9.0), np.full(len(q), 9.0), np.zeros(len(q))
    for i in np.ndindex(3, 3, 3):
        g = c + np.array(i) - 1
        h = [_cell(g, seed + k) for k in range(4)]
        d = np.linalg.norm(g + np.stack(h[:3], 1) - q, axis=1)
        new = d < d1
        d2 = np.where(new, d1, np.minimum(d2, d))
        v = np.where(new, h[3], v)
        d1 = np.where(new, d, d1)
    return v, d2 - d1


def _cell(g, seed):
    from sdf import _hash
    return _hash(g, seed + 11)


def strokes(p, size=0.030, seed=0, along=None, stretch=3.0):
    """Broad brushwork, -1..1: overlapping daubs, longer one way."""
    q = np.asarray(p, float)
    if along is not None:
        a = np.asarray(along, float)
        a = a / np.linalg.norm(a)
        q = q - (q @ a)[:, None] * a * (1 - 1 / stretch)
    w = q + 0.35 * size * np.stack([noise(q / size * 1.7 + k * 9.1, seed + k) for k in range(3)], 1)
    a, _ = planes(w, size, seed)
    b, _ = planes(w, size * 0.45, seed + 5)
    return (a - 0.5) * 1.3 + (b - 0.5) * 0.7


def lit(n, k=1.0):
    """The painted light: from above and in front, -1..1."""
    return np.clip((n @ np.array([-0.25, -0.50, 0.83])) * k, -1, 1)


def body(p, n, base, hi, lo, size=0.034, seed=0, amt=0.55, along=None, light=0.55, stretch=3.0):
    """Base colour worked up with strokes and painted light."""
    t = amt * strokes(p, size, seed, along, stretch) + light * lit(n) + 0.10 * (fbm(p * 60, seed, 2) - 0.5)
    c = mix(np.broadcast_to(base, p.shape), hi, smooth(0.10, 1.05, t))
    return mix(c, lo, smooth(0.02, -0.95, t))


def chips(p, e, w=0.0026, seed=0, gap=0.30):
    """A broken bright line along hard edges."""
    b = fbm(p * 130, seed, 2)
    return smooth(w * (0.45 + 1.25 * b), w * 0.25, e) * smooth(gap - 0.12, gap + 0.06, fbm(p * 38, seed + 3, 2))


def scratch(p, seed, along, thin=520, thresh=0.80):
    """Fine nicks lying along a direction."""
    a = np.asarray(along, float)
    a = a / np.linalg.norm(a)
    q = p - (p @ a)[:, None] * a * 0.90
    return smooth(thresh, thresh + 0.07, noise(q * thin, seed)) * smooth(0.42, 0.62, fbm(p * 45, seed + 1, 2))


def cracks(p, size, seed, w=0.035):
    _, d = planes(p, size, seed)
    return smooth(w, w * 0.3, d) * smooth(0.50, 0.66, fbm(p * 28, seed + 2, 2))


PACK, MARGIN = 'AABB', 0.0011
BRIGHT = {'face': 0.25, 'eye': 1.0, 'sucker': 0.8, 'cream': 0.45, 'fringe': 0.3, 'gold': 0.35}


RICH, DEEP = 1.22, 0.94                             # every colour's saturation and brightness, matched to the art's (measured part by part)


def out(c, h, r, m=0.0):
    n = len(c)
    grey = (c @ np.array([0.299, 0.587, 0.114]))[:, None]
    return np.clip((grey + (c - grey) * RICH) * DEEP, 0, 1), np.broadcast_to(h, (n,)) + 0.0, np.broadcast_to(r, (n,)) + 0.0, np.broadcast_to(m, (n,)) + 0.0


# --- Decals ----------------------------------------------------------------------------------------------------------------
DECAL = {'waves': 7, 'skull': 9}        # pixels of the picture to one of the texture


@functools.lru_cache(None)
def decal(name):
    import bpy
    im = bpy.data.images.load(os.path.join(HERE, 'decals', name + '.png'))
    im.colorspace_settings.name = 'Non-Color'
    a = np.array(im.pixels[:], np.float32).reshape(im.size[1], im.size[0], 4)[::-1, :, :2]
    bpy.data.images.remove(im)
    k = DECAL[name]                                          # (averaged down to the texture's own grain, or its edges come out in steps)
    h, w = a.shape[0] // k, a.shape[1] // k
    a = np.concatenate([a[..., :1], a[..., :1] * a[..., 1:]], 2)[:h * k, :w * k].reshape(h, k, w, k, 2).mean((1, 3))
    a[..., 1] /= np.maximum(1e-3, a[..., 0])
    return a


def stamp(name, x, y):
    """The decal (coverage, lightness) at x, y in 0..1 across and down it; nothing outside."""
    a = decal(name)
    h, w = a.shape[:2]
    X, Y = np.asarray(x) * w - 0.5, np.asarray(y) * h - 0.5
    ok = (X >= 0) & (X < w - 1) & (Y >= 0) & (Y < h - 1)
    i, j = np.clip(X.astype(int), 0, w - 2), np.clip(Y.astype(int), 0, h - 2)
    u, v = (X - i)[:, None], (Y - j)[:, None]
    o = a[j, i] * (1 - u) * (1 - v) + a[j, i + 1] * u * (1 - v) + a[j + 1, i] * (1 - u) * v + a[j + 1, i + 1] * u * v
    return np.where(ok, o[:, 0], 0), o[:, 1]


# --- Skin ------------------------------------------------------------------------------------------------------------------
def skin(p, n, seed=1, along=(0, 0, 1)):
    c = body(p, n, CRIMSON, CRIMSON_HI, CRIMSON_LO, 0.026, seed, 0.42, along, 0.62, 2.2)
    a = np.asarray(along, float)
    fine = scratch(p, seed + 20, a + A(0.5, 0.2, 0), 420, 0.80)                         # short pale flecks, as in the art
    c = mix(c, CRIMSON_HI * 1.02, fine * 0.55)
    return c, 0.0006 * fbm(p * 170, seed, 2) - 0.0004 * fine


@functools.lru_cache(None)
def _tracks():
    """Where the pink inner strips run: (curve, radii, the way the strip faces)."""
    return [(curve(np.array(TENDRILS[n][0]), 60), np.interp(np.linspace(0, 1, 60), np.linspace(0, 1, len(TENDRILS[n][1])), TENDRILS[n][1]), np.array(d)) for n, d in INNER.items()]


def strip(p, n, track, lo=0.74, hi=0.84, start=0.10):
    c, r, d = track
    i = np.empty(len(p), int)
    best = np.full(len(p), 9.0)
    for k in range(0, len(c)):
        q = np.linalg.norm(p - c[k], axis=1) - r[k]
        s = q < best
        best[s], i[s] = q[s], k
    t = np.gradient(c, axis=0)
    t /= np.linalg.norm(t, axis=1, keepdims=True)
    w = d - t * (t @ d)[:, None]
    w /= np.linalg.norm(w, axis=1, keepdims=True)
    o = p - c[i]
    o -= t[i] * (o * t[i]).sum(1, keepdims=True)
    o /= np.maximum(1e-9, np.linalg.norm(o, axis=1, keepdims=True))
    u = i / (len(c) - 1)
    return smooth(lo, hi, (o * w[i]).sum(1) + 0.05 * (noise(p * 160, 4) - 0.5)) * smooth(0.006, 0.001, best) * smooth(start, start + 0.12, u), u


def face(p, n):
    q = off_head(p)
    c, h = skin(q, n, 1)
    c = mix(c, CRIMSON_LO * 0.45, smooth(0.018, 0.030, q[:, 1]) * smooth(0.80, 0.83, q[:, 2]))              # (in the hat's shade behind)
    # his mask: the bare skull between brow and moustache, dark purple; pale banded skin at the temple behind it
    sk = np.linalg.norm((q - A(0, 0.006, 0.915)) / A(0.100, 0.104, 0.104), axis=1) - 1
    bare = smooth(0.085, 0.045, sk) * smooth(0.846, 0.856, q[:, 2]) * smooth(0.955, 0.945, q[:, 2])
    x = np.abs(q[:, 0])
    back = q[:, 1] + 0.10 * (q[:, 2] - 0.89) + 0.004 * np.sin(q[:, 2] * 160)
    mk = body(q, n, MASK, MASK_HI, MASK_LO, 0.030, 3, 0.5)
    c = mix(c, mk, bare * smooth(-0.025, -0.029, back))
    tm = body(q, n, TEMPLE, CREAM, TEMPLE_LO, 0.024, 4, 0.35)
    seg = np.abs(((q[:, 2] - 0.868 + 0.25 * (q[:, 1])) / 0.0235) % 1.0 - 0.5)
    ln = smooth(0.440, 0.480, seg)
    tm = mix(tm, TEMPLE_LO * 0.75, np.maximum(ln, smooth(0.0035, 0.0010, np.abs(back + 0.0270))) * 0.9)
    band = bare * smooth(-0.029, -0.025, back) * smooth(0.022, 0.017, back)
    c = mix(c, tm, band)
    h = h - 0.0010 * band * ln
    ed = np.linalg.norm((q - EYE * A(1, 1, 1) * np.where(q[:, :1] < 0, A(-1, 1, 1), 1.0) - A(0, -0.012, 0)) / A(0.0290, 0.0400, 0.0235), axis=1)
    c = mix(c, C(24, 10, 22), smooth(1.30, 1.10, ed) * smooth(0.940, 0.925, q[:, 2]) * (q[:, 1] < -0.05))
    # the brow: brighter along its top plane, dark in the frown lines
    br = smooth(0.03, 0.09, sk) * smooth(0.868, 0.880, q[:, 2]) * (q[:, 1] < 0.0)
    c = mix(c, CRIMSON_LO * 0.8, br * smooth(0.15, -0.55, n[:, 2]) * 0.75)
    for ln_ in ([(0.0215, 0.934), (0.0135, 0.914), (0.0165, 0.888)], [(0.0330, 0.912), (0.0275, 0.901), (0.0300, 0.888)]):      # (two frown lines a side, down into the nose)
        g = np.array(ln_)
        near = np.min([np.linalg.norm(np.stack([x, q[:, 2]], 1) - a - np.clip(((np.stack([x, q[:, 2]], 1) - a) @ (b - a)) / ((b - a) @ (b - a)), 0, 1)[:, None] * (b - a), axis=1) for a, b in zip(g, g[1:])], 0)
        f = smooth(0.0030, 0.0004, near) * (q[:, 1] < -0.10) * smooth(g[0][1] + 0.002, g[1][1], q[:, 2]) * smooth(g[-1][1] - 0.002, g[1][1], q[:, 2])
        c, h = mix(c, CRIMSON_LO * 0.62, f), h - 0.0012 * f
    for name, t in zip(INNER, _tracks()):                                                  # (the art's front tendrils are red right up to their cups)
        k, _ = strip(q, n, t, *((0.88, 0.95, 0.30) if name == 'long' else (0.80, 0.90, 0.20)))
        c = mix(c, body(q, n, mix(PINK[None], CRIMSON, [0.30])[0], PINK, PINK_LO, 0.018, 9, 0.4), k)
    c = mix(c, CRIMSON_LO * 0.72, smooth(0.790, 0.760, q[:, 2]) * (q[:, 1] > -0.05))        # the neck, in his collar's shade
    return out(c, h, 0.62)


def arm(p, n):
    q = p * np.where(p[:, :1] < 0, A(-1, 1, 1), 1.0)
    m = n * np.where(p[:, :1] < 0, A(-1, 1, 1), 1.0)
    c, h = skin(q, m, 6, ARM)
    r = np.interp(np.linspace(0, 1, 60), np.linspace(0, 1, len(LOBE_R)), LOBE_R)
    k, _ = strip(q, m, (curve(LOBE, 60), r, PALM + FWD * 0.35), 0.52, 0.64, 0.10)
    c = mix(c, body(q, m, PINK, CUP, PINK_LO, 0.022, 9, 0.4), k)
    t = (q - WRIST) @ ARM
    c = mix(c, CRIMSON_LO * 0.7, smooth(0.030, -0.040, t) * smooth(-0.20, -0.13, t) * 0.85)      # inside the cuff
    return out(c, h, 0.58)


def tentacle_(p, n):
    """The cloak tentacles: the same skin, its pink inner face down the front."""
    i = np.abs(p[:, :1] - A(*[q[0] for q in TENT.values()])).argmin(1)
    q = p - np.array(list(TENT.values()))[i] * A(1, 1, 0)
    c, h = skin(q + A(0, 0, 0) + i[:, None] * 1.7, n, 6)
    u = (p[:, 2] - 0.100) / TENT_L
    k = smooth(0.55, 0.68, -n[:, 1] + 0.05 * (noise(p * 160, 4) - 0.5)) * smooth(0.06, 0.16, u)
    c = mix(c, body(q + i[:, None] * 1.7, n, PINK, CUP, PINK_LO, 0.022, 9, 0.4), k)
    c = mix(c, CRIMSON_LO * 0.7, smooth(0.16, 0.0, u) * 0.85)                                 # (at its root, in the coat's shade)
    return out(c, h, 0.58)


@functools.lru_cache(None)
def _cups():
    ps = [q[0] for _, q in sculpt.tent_cups()] + [on_head(q[0]) for _, q in sculpt.face_suckers()] + [q[0] for _, q in sculpt.hand_suckers()] + [q[0] * MIRROR for _, q in sculpt.hand_suckers()]
    c = np.array([v.mean(0) for v in ps])
    n, r = [], []
    for v in ps:
        a = v[:10].mean(0)
        b = v[-1]
        n.append((b - a) / np.linalg.norm(b - a))
        r.append(np.linalg.norm(v[10:20] - v[10:20].mean(0), axis=1).max())
    return c, np.array(n), np.array(r)


def sucker_(p, n):
    c, ax, r = _cups()
    i = np.empty(len(p), int)
    for s in range(0, len(p), 60000):
        i[s:s + 60000] = np.linalg.norm(p[s:s + 60000, None] - c[None], axis=2).argmin(1)
    o = p - c[i]
    o = o - ax[i] * (o * ax[i]).sum(1, keepdims=True)
    d = np.linalg.norm(o, axis=1) / r[i]
    f = (n * ax[i]).sum(1)
    k = mix(np.broadcast_to(CUP, p.shape), CUP_IN, smooth(0.62, 0.48, d) * (f > 0.05))
    k = mix(k, CUP_LO, smooth(0.40, 0.12, d) * (f > 0.05) * 0.30)
    k = mix(k, CUP_IN, smooth(0.45, -0.25, f) * smooth(0.6, 0.9, d))
    k = mix(k, C(255, 226, 206), smooth(0.80, 0.98, f) * smooth(0.60, 0.72, d) * smooth(0.98, 0.86, d) * 0.7)
    k = k * (1 + 0.07 * strokes(p, 0.012, 7))[:, None]
    return out(k, 0.0, 0.42)


# the slit his eye shows through, seen from a little outside its front (toward the nose, up; the eyeball is 1 round): traced off the art
SLIT = [(-0.70, 0.70), (-0.40, 0.50), (-0.05, 0.22), (0.30, -0.12), (0.58, -0.44), (0.78, -0.72), (0.50, -0.74), (0.16, -0.68), (-0.24, -0.58), (-0.56, -0.32), (-0.74, 0.06), (-0.78, 0.42)]
SLIT_YAW = np.radians(26)


def eye_(p, n):
    s = np.where(p[:, :1] < 0, -1.0, 1.0)
    q = off_head(p) * np.concatenate([s, np.ones_like(s), np.ones_like(s)], 1) - EYE
    q = q / np.linalg.norm(q, axis=1, keepdims=True)
    u, w = -np.cos(SLIT_YAW) * q[:, 0] - np.sin(SLIT_YAW) * q[:, 1], q[:, 2]
    d = np.where(q[:, 1] < 0.2, outline(SLIT, u, w), 1.0)                                  # (below 0 inside the slit)
    c = mix(np.broadcast_to(C(255, 192, 46), p.shape), C(255, 232, 110), smooth(0.80, 0.15, np.hypot(u - 0.18, w + 0.46)))
    c = mix(c, C(232, 124, 30), smooth(-0.10, -0.01, d) * 0.7)
    k = np.hypot((u - 0.27) / 0.105, (w + 0.10) / 0.34)                                    # a slit pupil hanging off the upper lid: the glare
    c = mix(c, C(38, 14, 14), smooth(1.12, 0.92, k))
    lid = body(p, n, MASK, MASK_HI, MASK_LO, 0.02, 3, 0.4)
    c = mix(c, C(22, 9, 16), smooth(-0.015, 0.015, d))
    return out(mix(c, lid, smooth(0.13, 0.24, d)), -0.0008 * smooth(0.0, 0.1, d) * smooth(0.24, 0.13, d), 0.7)


def lid_(p, n):
    return out(body(p, n, MASK, MASK_HI, MASK_LO, 0.02, 3, 0.4), 0.0, 0.5)


# --- Cloth -------------------------------------------------------------------------------------------------------------------
def weave(p, seed):
    return 0.00025 * fbm(p * 420, seed, 2)


def seam(d, w=0.0022):
    return smooth(w, w * 0.30, np.abs(d))


def jacket_(p, n):
    c = body(p, n, PLUM * 0.94, PLUM_HI * 0.90, PLUM_LO, 0.055, 20, 0.62, (0.2, 0.1, 1), 0.60, 1.8)
    az = np.degrees(np.arctan2(p[:, 0], -(p[:, 1] - 0.008)))
    a = np.abs(az)
    tr = np.abs(p[:, 0]) < 0.155
    r = np.hypot(p[:, 0], p[:, 1] - 0.008)
    s = np.maximum.reduce([seam((a - 48 - 60 * (p[:, 2] - 0.70)) * r * np.pi / 180), seam((a - 128) * r * np.pi / 180), seam((a - 180) * r * np.pi / 180)]) * tr
    c = mix(c, PLUM_LO * 0.62, s * 0.95)
    c = mix(c, PLUM_HI * 1.15, cracks(p, 0.060, 21, 0.030) * 0.45)
    cc = p - A(0, 0.008, 0)
    inside = ((n * A(1, 1, 0) * cc).sum(1) < -0.02 * 0) & tr & (p[:, 2] < 0.70) & (r > 0.085) & ((n[:, :2] * cc[:, :2]).sum(1) < 0)
    c = np.where(inside[:, None], NAVY_LO * 0.9, c)
    return out(c, weave(p, 1) - 0.0011 * s, 0.80)


def navy(p, n):
    c = body(p, n, NAVY, NAVY_HI, NAVY_LO, 0.050, 24, 0.55, (0.3, 0, 1), 0.60, 2.0)
    return out(c, weave(p, 2), 0.80)


def vest_(p, n):
    c = body(p, n, BLACK, BLACK_HI, BLACK_LO, 0.045, 26, 0.5, (0, 0, 1), 0.50, 3.0)
    az = np.degrees(np.arctan2(p[:, 0], -(p[:, 1] - 0.008)))
    r = np.hypot(p[:, 0], p[:, 1] - 0.008)
    s = seam((((az + 180) / 15.0) % 1.0 - 0.5) * 15.0 * r * np.pi / 180, 0.0016)
    c = mix(c, BLACK_LO * 0.6, s)
    return out(c, weave(p, 3) - 0.0014 * s, 0.82)


def cream_(p, n, e):
    c = body(p, n, CREAM, C(255, 226, 208), CREAM_LO, 0.040, 28, 0.42, (0, 0, 1), 0.45, 3.0)
    s = seam(p[:, 2] - 0.700 + 0.02 * p[:, 0], 0.0013)
    c = mix(c, CREAM_LO * 0.62, s)
    c = mix(c, C(255, 240, 226), chips(p, e, 0.0022, 28) * 0.7)
    return out(c, weave(p, 4) - 0.0009 * s, 0.80)


def outline(poly, x, y):
    """Signed distance to a polygon's edge (inside: negative)."""
    q, P = np.stack([x, y], 1), np.array(poly, float)
    d, w = np.full(len(q), 9.0), np.zeros(len(q), bool)
    for a, b in zip(P, np.roll(P, -1, 0)):
        e = b - a
        t = np.clip((q - a) @ e / (e @ e), 0, 1)
        d = np.minimum(d, np.linalg.norm(q - a - t[:, None] * e, axis=1))
        up = (a[1] <= q[:, 1]) != (b[1] <= q[:, 1])
        with np.errstate(divide='ignore', invalid='ignore'):
            w ^= up & (q[:, 0] < a[0] + (q[:, 1] - a[1]) * e[0] / e[1])
    return np.where(w, -d, d)


# the cuff's pale flame, traced off the art: (turns from the lapped edge, how far down the cuff)
FLAME = [(-0.03, 1.30), (-0.03, 0.10), (0.030, 0.015), (0.087, 0.045), (0.140, 0.085), (0.175, 0.17), (0.205, 0.235), (0.232, 0.30), (0.247, 0.385), (0.262, 0.44), (0.243, 0.475), (0.258, 0.55), (0.266, 0.64), (0.262, 1.30)]
WINDOW = [(0.150, 1.30), (0.128, 0.88), (0.112, 0.66), (0.090, 0.45), (0.080, 0.22), (0.112, 0.245), (0.150, 0.335), (0.141, 0.375), (0.166, 0.40), (0.158, 0.445), (0.187, 0.475), (0.206, 0.565), (0.214, 0.69), (0.210, 1.30)]


def cuff_(p, n):
    f = np.where(p[:, :1] < 0, A(-1, 1, 1), 1.0)
    q, m = p * f, n * f
    ax = (WRIST - ELBOW) / np.linalg.norm(WRIST - ELBOW)
    d = q - ELBOW
    t = (d @ ax - sculpt.CUFF_0) / sculpt.CUFF_L
    o = d - (d @ ax)[:, None] * ax
    r = np.linalg.norm(o, axis=1)
    a = np.degrees(np.arctan2(o @ sculpt.E2, o @ sculpt.E1))
    v = ((sculpt.CUFF_A - a) / 360.0) % 1.0
    inside = (m * o).sum(1) < 0
    c = body(q, m, VIOLET, VIOLET_HI, VIOLET_LO, 0.050, 30, 0.6, ax, 0.55, 1.6)
    wob = 0.006 * (fbm(q * 70, 5, 2) - 0.5)
    k = np.zeros(len(p))
    for v0 in (0.0, 0.47):                                   # (the same again round the back)
        x = (v - v0 + 0.25) % 1.0 - 0.25 + wob
        k = np.maximum(k, smooth(0.0035, -0.0035, outline(FLAME, x, t)) * smooth(-0.0035, 0.0035, outline(WINDOW, x, t)))
    cr = body(q, m, CREAM, C(255, 220, 194), LILAC, 0.034, 31, 0.6, ax, 0.45, 2.0)
    cr = mix(cr, C(238, 160, 80), smooth(0.62, 0.74, fbm(q * 42, 33, 2)) * 0.30)
    c = mix(c, cr, k)
    c = np.where(inside[:, None], mix(np.broadcast_to(C(34, 22, 34), p.shape), C(18, 11, 18), smooth(1.0, 0.3, t)), c)
    return out(c, weave(p, 5) + 0.0003 * k, 0.78)


def _homography(src, dst):
    rows, rhs = [], []
    for (x, y), (u, v) in zip(src, dst):
        rows += [[x, y, 1, 0, 0, 0, -u * x, -u * y], [0, 0, 0, x, y, 1, -v * x, -v * y]]
        rhs += [u, v]
    return np.append(np.linalg.solve(np.array(rows, float), np.array(rhs, float)), 1).reshape(3, 3)


# where the art's own wave panel lies on the cloth: (azimuth, height) of the traced picture's corners
PANEL = _homography([(-72, 0.414), (-16, 0.417), (-31, 0.144), (-106, 0.252)], [(0, 0), (1, 0), (1, 1), (0, 1)])


def _waves(az, z, r):
    """His wave decals: the art's own panel on the right front, and the same sea on round the skirt, a pair of crests to a stretch."""
    h = np.stack([az, z, np.ones(len(az))], 1) @ PANEL.T
    with np.errstate(divide='ignore', invalid='ignore'):
        k, g = stamp('waves', h[:, 0] / h[:, 2], h[:, 1] / h[:, 2])
    on = (az > -104)
    k = np.where(on, k, 0)
    for a0, a1, z0, way in ((-122, -170, 0.165, -1), (-168, -216, 0.150, -1), (-218, -270, 0.135, 1), (-268, EDGE_L - 360 - 1, 0.150, 1)):
        u = (az - a0) / (a1 - a0)                            # 0..1 on round him
        u = 0.02 + 0.92 * (1 - u if way < 0 else u)
        v = 1 - (z - z0) / 0.272
        s, t = stamp('waves', u, v)
        s = s * smooth(-0.012, 0.012, u - 0.24 * np.clip((0.74 - v) / 0.38, 0, 1) ** 1.4 - 0.015)      # (each crest's back runs out to a point)
        new = (az <= a0) & (az >= a1)
        k, g = np.where(new, s, k), np.where(new, t, g)
    return k, g


def coat_(p, n):
    az = np.degrees(np.arctan2(p[:, 0], -(p[:, 1] - 0.004)))
    az = np.where(az > 13, az - 360, az)
    r = np.hypot(p[:, 0], p[:, 1] - 0.004)
    rad = np.stack([p[:, 0], p[:, 1] - 0.004, 0 * r], 1) / r[:, None]
    inside = (n * rad).sum(1) < 0
    c = body(p, n, NAVY, NAVY_HI, NAVY_LO, 0.060, 40, 0.55, (0, 0, 1), 0.45, 2.6)
    c = mix(c, NAVY_HI * 1.1, scratch(p, 41, (0.4, 0, 1), 330, 0.86) * 0.4)
    pale = mix(np.broadcast_to(CREAM_LO, p.shape), CREAM * 1.02, 0.6 + 0.5 * strokes(p, 0.030, 42, (0, 0, 1)))
    # the pale worn pleat down his right side, behind the front panel
    e = 0.9 * (fbm(p * 60, 47, 2) - 0.5)
    pl = smooth(-103.5, -105.0, az + 2 * e) * smooth(-119.5, -117.5, az + 3 * e) * smooth(0.545, 0.530, p[:, 2])
    wear = smooth(0.60, 0.70, noise(p * np.array([150, 150, 60]), 48)) * smooth(0.50, 0.62, fbm(p * 30, 49, 2))
    c = mix(c, mix(pale, PLUM, wear * 0.8), pl * 0.95)
    k, g = _waves(az, p[:, 2], r)
    w = mix(np.broadcast_to(LILAC, p.shape), CREAM * 1.03, smooth(0.25, 0.75, g))
    w = w * (1 + 0.07 * strokes(p, 0.030, 42, (1, 0, 0.4)))[:, None]
    c = mix(c, w, k)
    # the lining: near black at the waist, glowing wine red down in the folds
    u = np.clip((0.575 - p[:, 2]) / 0.42, 0, 1)
    fold = noise(np.stack([az * 0.16, u * 2.4, 0 * u], 1), 44)
    l = mix(np.broadcast_to(C(36, 20, 27), p.shape), C(176, 48, 50), smooth(0.20, 0.85, u) * smooth(0.30, 0.55, fold))
    l = mix(l, C(92, 28, 38), smooth(0.2, 0.7, u) * smooth(0.55, 0.35, fold) * 0.8)
    c = np.where(inside[:, None], l * (1 + 0.10 * strokes(p, 0.05, 45, (0, 0, 1)))[:, None], c)
    return out(c, weave(p, 6), 0.78)


def sash_(p, n):
    c = body(p, n, WINE, WINE_HI, WINE_LO, 0.032, 50, 0.55, (0.8, 0.3, 0.6), 0.75, 3.5)
    c = mix(c, WINE_HI * 1.12, scratch(p, 51, (0.2, 0.1, 1), 300, 0.84) * 0.4)
    return out(c, weave(p, 7), 0.80)


def pants_(p, n):
    c = body(p, n, BLACK, BLACK_HI, BLACK_LO, 0.055, 54, 0.62, (0.2, 0, 1), 0.55, 2.2)
    c = mix(c, BLACK_LO * 0.6, cracks(p, 0.070, 55, 0.022) * 0.5)
    return out(c, weave(p, 8), 0.84)


def hat_(p, n):
    q = HAT_O + (off_head(p) - A(0, 0.006, -0.022) - HAT_O) / HAT_K
    c = body(q, n, PLUM, PLUM_HI, PLUM_LO, 0.070, 60, 0.62, (1, 0, 0.5), 0.50, 2.0)
    c = mix(c, PLUM_LO * 0.6, cracks(q, 0.090, 61, 0.018) * 0.7)
    c = mix(c, PLUM_HI * 1.2, scratch(q, 62, (1, 0, 0.3), 300, 0.86) * 0.35)
    a = np.abs(np.degrees(np.arctan2(q[:, 0], -(q[:, 1] - HAT_O[1]))))
    r = np.hypot(q[:, 0], q[:, 1] - HAT_O[1])
    front = (n[:, 1] < 0.05) & (q[:, 1] < -0.10)
    w = 0.0900
    s, g = stamp('skull', (q[:, 0] + 0.016) / w + 0.5, (0.9950 + w * 0.50 * 630 / 655 - q[:, 2]) / (w * 630 / 655))
    em = s * front
    c = mix(c, mix(np.broadcast_to(C(230, 166, 154), p.shape), C(252, 204, 186), 0.5 + 0.5 * strokes(q, 0.02, 63)), em)
    rad = np.stack([q[:, 0], q[:, 1] - HAT_O[1], 0 * r], 1) / np.maximum(1e-6, r)[:, None]
    fold = np.interp(a, [t[0] for t in sculpt.H_K], [t[2] for t in sculpt.H_K])
    rk = np.interp(a, [t[0] for t in sculpt.H_K], [t[1] for t in sculpt.H_K])
    under = ((n * rad).sum(1) < 0.0) | ((r < rk - 0.004) & (q[:, 2] < fold + 0.004))
    c = np.where(under[:, None], c * 0.45, c)
    c = mix(c, PLUM_HI * 1.25, smooth(0.0050, 0.0010, np.hypot(r - rk, q[:, 2] - fold)) * 0.6)         # its fold catches the light
    return out(c, weave(p, 9), 0.78)


def dark(p, n):
    return out(body(p, n, BLACK_LO * 1.1, BLACK, BLACK_LO * 0.7, 0.04, 66, 0.4), 0.0, 0.85)


def feather_(p, n):
    q = HAT_O + (off_head(p) - A(0, 0.006, -0.022) - HAT_O) / HAT_K
    best, u, s = np.full(len(q), 9.0), np.zeros(len(q)), np.zeros(len(q))
    for name in FEATHER:
        c = curve(FEATHER[name], 120)
        t = np.gradient(c, axis=0)
        t /= np.linalg.norm(t, axis=1, keepdims=True)
        sd = np.cross(t, A(0, -1, 0))
        for k in range(120):
            d = np.linalg.norm(q - c[k], axis=1)
            z = d < best
            best[z], u[z] = d[z], k / 119
            s[z] = ((q[z] - c[k]) @ sd[k])
    c = mix(np.broadcast_to(C(238, 184, 168), q.shape), C(255, 222, 206), smooth(0.2, 0.9, 0.5 + 0.5 * strokes(q, 0.03, 70)))
    c = mix(c, C(206, 138, 154), smooth(0.5, 1.0, u) * 0.40 + smooth(0.020, 0.044, np.abs(s)) * 0.18)
    barb = np.abs((u * 19 + np.abs(s) * 62) % 1.0 - 0.5)
    ln = smooth(0.34, 0.48, barb) * smooth(0.003, 0.010, np.abs(s))
    c = mix(c, C(176, 122, 132), ln * 0.55)
    q_ = smooth(0.0030, 0.0014, np.abs(s))
    c = mix(c, C(132, 82, 96), q_ * smooth(1.0, 0.85, u))
    return out(c, -0.0004 * ln + 0.0010 * q_, 0.75)


# --- Metal, rope, leather --------------------------------------------------------------------------------------------------------
def gold(p, n, e):
    c = body(p, n, GOLD, GOLD_HI, GOLD_LO, 0.040, 80, 0.60, (0.6, 0.2, 0.7), 0.60, 2.0)
    s = scratch(p, 81, (0.7, 0.1, 0.6), 300, 0.84)
    c = mix(c, GOLD_LO, s * 0.40)
    k = cracks(p, 0.052, 82, 0.022)
    c = mix(c, GOLD_LO * 0.62, k * 0.75)
    c = mix(c, GOLD_EDGE, chips(p, e, 0.0030, 83, 0.24) * 0.9)
    return out(c, -0.0005 * k - 0.0002 * s, 0.46, 0.12)


def fringe(p, n, e):
    c = body(p, n, C(240, 152, 54), C(255, 196, 96), C(168, 84, 26), 0.016, 86, 0.75, (0, 0, 1), 0.60, 5.0)
    s = scratch(p, 87, (0.1, 0, 1), 420, 0.74)
    c = mix(c, GOLD_LO * 0.7, s * 0.65)
    c = mix(c, GOLD_EDGE, chips(p, e, 0.0024, 88, 0.26) * 0.85)
    return out(c, -0.0004 * s, 0.52, 0.08)


def twist(p):
    """Where each point of his ropes is across the strand it lies on: the same lay the rope was built with (forms.LAID)."""
    from forms import LAID
    k, best = np.ones(len(p)), np.full(len(p), 9.0)
    for c, x, y, ph, r in LAID:
        for s in range(0, len(p), 40000):
            q = p[s:s + 40000]
            d = np.linalg.norm(q[:, None] - c[None], axis=2)
            i = d.argmin(1)
            j = np.clip(i + np.where(d[np.arange(len(q)), np.clip(i + 1, 0, len(c) - 1)] < d[np.arange(len(q)), np.clip(i - 1, 0, len(c) - 1)], 0, -1), 0, len(c) - 2)
            e = c[j + 1] - c[j]
            t = np.clip(((q - c[j]) * e).sum(1) / (e * e).sum(1), 0, 1)
            o = q - c[j] - e * t[:, None]
            a = np.arctan2((o * y[j]).sum(1), (o * x[j]).sum(1))
            w = np.abs(np.cos(1.5 * (a - ph[j] - (ph[j + 1] - ph[j]) * t)))
            near = np.linalg.norm(o, axis=1)
            new = near < best[s:s + 40000]
            k[s:s + 40000][new] = w[new]
            best[s:s + 40000] = np.minimum(best[s:s + 40000], near)
    return k


def rope_(p, n):
    k = twist(p)                                            # (0 in the lay between strands, 1 along their backs)
    c = body(p, n, ROPE, ROPE_HI, ROPE_LO, 0.016, 90, 0.35, None, 0.55)
    c = mix(c, ROPE_LO * 0.62, smooth(0.42, 0.06, k))
    c = mix(c, ROPE_HI, smooth(0.72, 0.98, k) * 0.45)
    f = noise(p * 420, 91)
    c = mix(c, ROPE_LO, smooth(0.70, 0.88, f) * 0.30)
    return out(c, 0.0009 * k + 0.0002 * f, 0.82)


def leather(p, n, e, base=HIDE, hi=HIDE_HI, lo=HIDE_LO, seed=94):
    c = body(p, n, base, hi, lo, 0.032, seed, 0.65, (0.5, 0.2, 0.8), 0.60, 1.8)
    k = cracks(p, 0.036, seed + 1, 0.030)
    c = mix(c, lo * 0.7, k * 0.8)
    c = mix(c, hi * 1.28 + 0.04, chips(p, e, 0.0026, seed + 2, 0.28) * 0.85)
    return out(c, -0.0005 * k + 0.0003 * fbm(p * 220, seed, 2), 0.62)


def boot_(p, n, e):
    return leather(p, n, e, BOOT, BOOT_HI, BOOT_LO, 98)


def sole(p, n, e):
    return leather(p, n, e, C(58, 41, 48), C(86, 62, 68), C(34, 23, 29), 102)


def steel(p, n, e):
    c = body(p, n, STEEL, STEEL_HI, STEEL_LO, 0.028, 106, 0.7, (0.6, 0.2, 0.5), 0.65, 1.8)
    c = mix(c, C(186, 176, 220), chips(p, e, 0.0024, 107, 0.30) * 0.7)
    return out(c, 0.0, 0.66, 0.05)


def stud(p, n, e):
    c = body(p, n, C(150, 104, 104), C(206, 156, 146), C(84, 52, 56), 0.012, 110, 0.4)
    return out(mix(c, C(250, 222, 206), chips(p, e, 0.0016, 111, 0.1) * 0.7), 0.0, 0.40, 0.4)


def iron(p, n, e, seed=114):
    """Cold purple iron: each face its own tone, pitted and scraped, its edges worn bright."""
    c = body(p, n, C(94, 66, 102), C(160, 120, 164), C(50, 33, 57), 0.030, seed, 0.62, (0.4, 0.3, 0.8), 1.05, 1.7)
    pit = smooth(0.70, 0.80, fbm(p * 95, seed + 1, 2))
    c = mix(c, IRON_LO * 0.72, pit * 0.75)
    s = scratch(p, seed + 2, (0.5, 0.2, 0.8), 330, 0.80)
    c = mix(c, IRON_HI * 1.15, s * 0.5)
    c = mix(c, IRON_EDGE, chips(p, e, 0.0032, seed + 3, 0.24) * 0.95)
    return out(c, -0.0005 * pit - 0.0002 * s, 0.48, 0.25)


def ember(p, n, e):
    """The anchor: near-black purple iron with fire under it. Its edges burn pale gold, licks of ember run in off them, and hot cracks
    show in the dark faces."""
    up = smooth(-0.55, 0.75, n[:, 2] + 0.35 * np.abs(n[:, 0]))                      # (the faces that look up are the violet ones)
    c = mix(body(p, n, C(62, 40, 60), C(96, 64, 92), C(36, 22, 38), 0.030, 130, 0.60, (0.4, 0.3, 0.8), 0.5, 1.7), body(p, n, C(112, 84, 142), C(158, 122, 184), C(70, 50, 96), 0.030, 131, 0.60, (0.4, 0.3, 0.8), 0.6, 1.7), up)
    pit = smooth(0.66, 0.78, fbm(p * 85, 132, 2))
    c = mix(c, C(34, 20, 36), pit * 0.7)
    s = scratch(p, 133, (0.5, 0.2, 0.8), 330, 0.80)
    c = mix(c, C(196, 158, 204), s * 0.45)
    low = smooth(TIP_Z + 0.40, TIP_Z + 0.24, p[:, 2])                               # (the shank stays cold)
    lick = smooth(0.0030, 0.0, e - 0.0150 * smooth(0.50, 0.86, fbm(p * np.array([120, 120, 70]), 134, 3)) * low * smooth(0.016, 0.002, e))
    vein = cracks(p, 0.052, 135, 0.050) * smooth(0.050, 0.012, e) * low
    line = smooth(0.0030, 0.0012, e + 0.0012 * (fbm(p * 150, 136, 2) - 0.5))
    hot = np.maximum(np.maximum(lick * 0.75, vein * 0.8), line * (0.30 + 0.70 * low))
    c = mix(mix(c, C(214, 92, 30), smooth(0.05, 0.55, hot * low)), C(255, 206, 120), smooth(0.55, 0.95, hot * low))
    c = mix(c, IRON_EDGE, chips(p, e, 0.0026, 137, 0.24) * (1 - low) * 0.8)               # (cold edges are only worn bright)
    halo = smooth(0.0200, 0.0, e) * 0.16 * low
    glow = mix(np.zeros_like(p), C(255, 104, 18), smooth(0.05, 0.6, hot * low + halo)) + C(120, 110, 70) * smooth(0.6, 1.0, hot * low)[:, None]
    return (*out(c, -0.0005 * pit - 0.0002 * s, 0.46, 0.25), np.clip(glow, 0, 1))


def gem(p, n, e):
    c = body(p, n, C(164, 34, 66), C(222, 78, 104), C(92, 14, 42), 0.024, 120, 0.55, (0, 0, 1), 0.7)
    return out(mix(c, C(255, 170, 176), chips(p, e, 0.0024, 121, 0.2) * 0.8), 0.0, 0.40)


PAINT = {'face': face, 'arm': arm, 'tentacle': tentacle_, 'sucker': sucker_, 'eye': eye_, 'lid': lid_, 'jacket': jacket_, 'navy': navy, 'vest': vest_, 'cream': cream_, 'cuff': cuff_, 'coat': coat_, 'sash': sash_, 'pants': pants_, 'hat': hat_, 'dark': dark,
         'feather': feather_, 'gold': gold, 'fringe': fringe, 'rope': rope_, 'leather': leather, 'boot': boot_, 'sole': sole, 'steel': steel, 'stud': stud, 'iron': iron, 'gem': gem, 'ember': ember}
