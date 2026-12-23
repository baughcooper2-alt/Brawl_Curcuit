"""Darwin's painted surface: colour (sRGB 0..1), height (metres), roughness and metal for points on each kind of part."""
import numpy as np

import sculpt
from anatomy import *
from pelage import edges, painted
from sdf import cone, fbm, noise, smooth

K = lambda *c: np.array(c, float) / 255
mix = lambda a, b, t: a + (b - a) * np.clip(np.asarray(t, float), 0, 1)[..., None]
SKIN, SKIN_HI, SKIN_LO, LINE = K(208, 146, 98), K(230, 178, 130), K(166, 104, 70), K(74, 42, 34)
FUR, FUR_HI, FUR_DK = K(90, 48, 38), K(138, 70, 41), K(58, 31, 29)
STEEL, RUBBER, GLOW = K(104, 104, 110), K(60, 60, 67), K(226, 104, 250)
CLEAN = 'eyes', 'teeth', 'brain'
SIZE = 2048


def strokes(p, along, across=420, run=26, seed=1):
    """Fine brushwork lying along `along` (one direction for all, or one a point)."""
    d = np.broadcast_to(np.asarray(along, float), p.shape)
    d = d / np.maximum(1e-9, np.linalg.norm(d, axis=1, keepdims=True))
    t = (p * d).sum(1)[:, None] * d
    q = (p - t) * across + t * run
    return np.clip((fbm(q + 7, seed, 2) - 0.5) * 1.8 + 0.5, 0, 1)


def dabs(p, n, seed=1, size=0.011):
    """Short slanting dabs of the brush, a little darker or lighter than the skin."""
    ax = np.abs(n).argmax(1)
    u = np.where((ax == 0)[:, None], p[:, [1, 2]], np.where((ax == 1)[:, None], p[:, [0, 2]], p[:, [0, 1]]))
    a = 0.6
    q = np.stack([u[:, 0] * np.cos(a) + u[:, 1] * np.sin(a), -u[:, 0] * np.sin(a) + u[:, 1] * np.cos(a)], 1)
    return noise(np.stack([q[:, 0] / size, q[:, 1] / (size * 0.28), ax * 7.0], 1), seed), noise(np.stack([q[:, 0] / (size * 0.6), q[:, 1] / (size * 0.16), ax * 7.0 + 3], 1), seed + 1)


def skin(p, n, st, lines=0.0):
    a, b = dabs(p, n)
    c = mix(SKIN, SKIN_HI, 0.22 * smooth(0.58, 0.74, a) + 0.34 * smooth(0.2, 1.0, n[:, 2] * 0.5 - n[:, 1] * 0.45))
    c = mix(c, SKIN_LO, 0.13 * smooth(0.42, 0.28, a) + 0.12 * smooth(0.66, 0.78, b) + 0.42 * smooth(0.0, -0.9, n[:, 2]))
    return c, (a - 0.5) * 0.0005 + (st - 0.5) * 0.0003, np.full(len(p), 0.66), 0.0


def pelt(p, n, a):
    fc, fh, fr, fm = painted(p, n, FLOW, FUR_DK, FUR, FUR_HI, 0.0085, 0.070, 0.40)
    sc, sh, sr, sm = skin(p, n, strokes(p, A(1, 0, 0.12), 380, 24, 3))
    d = sculpt.bare(p)
    x, z = np.abs(p[:, 0]), p[:, 2]
    sc = mix(sc, SKIN_LO, 0.75 * smooth(0.0055, 0.0008, x) * smooth(0.25, 0.30, z))                          # down the middle
    for q in (0.346, 0.294):                                                                               # across his belly
        sc = mix(sc, SKIN_LO, 0.30 * smooth(0.006, 0.001, np.abs(z - q + 0.10 * x)) * smooth(0.070, 0.045, x))
    sc = mix(sc, SKIN_LO, 0.55 * smooth(0.010, 0.002, np.abs(z - 0.393 - 0.32 * np.maximum(0, x - 0.09))) * smooth(0.140, 0.10, x))
    nip = np.hypot((x - 0.107) / 0.0125, (z - 0.425) / 0.0100)
    sc = mix(sc, K(150, 88, 62), 0.75 * smooth(1.15, 0.85, nip))
    tooth = fbm(np.stack([p[:, 0] * 95, p[:, 1] * 40, z * 26], 1), 15, 2) - 0.5                              # his fur's ragged edge over it
    k = smooth(-0.0012, 0.0012, d + 0.024 * tooth + 0.004)
    under = smooth(-0.012, 0.0, d + 0.024 * tooth) * (1 - k)
    sc = mix(sc, SKIN_LO, 0.55 * under)
    return mix(sc, fc, k), sh * (1 - k) + (fh + 0.0016) * k, sr + (fr - sr) * k, 0.0


def ruff(p, n, a):
    c, h, r, m = painted(p, n, FLOW, FUR_DK, FUR, FUR_HI, 0.0100, 0.055, 0.45, 3)
    return c, h, r, m


def face(p, n, a):
    q = p * np.where(p[:, :1] < 0, A(-1, 1, 1), 1.0)
    st = strokes(p, A(0.6, 0, 0.35) * np.where(p[:, :1] < 0, A(-1, 1, 1), 1.0), 520, 34, 4)
    c, h, r, m = skin(p, n, st)
    mo = sculpt.mouth(p)
    front = p[:, 1] < -0.03
    inside = front & (sculpt.muzzle(p.astype(np.float32)) < -0.0045) & (mo < 0.004)
    c = mix(c, LINE, np.where(front, 0.80 * smooth(0.0042, 0.0004, mo), 0))
    c[inside] = K(58, 16, 16)
    e = np.linalg.norm((q - sculpt.EYE) / (sculpt.EYE_R + 0.0045), axis=1)
    c = mix(c, LINE, 0.95 * smooth(1.10, 0.96, e))                               # dark round the eyes
    c = mix(c, SKIN_LO, 0.45 * smooth(1.6, 1.1, e))
    nose = np.minimum(np.linalg.norm((q - A(0.017, -0.180, 0.6290)) / A(0.0235, 0.030, 0.0165), axis=1), np.linalg.norm((q - A(0.0, -0.182, 0.6370)) / A(0.021, 0.030, 0.0150), axis=1))
    c = mix(c, mix(K(92, 50, 42), K(140, 88, 74), smooth(0.2, 0.9, n[:, 2])), smooth(1.06, 0.94, nose))
    ns = np.linalg.norm((q - A(0.0190, -0.1885, 0.6235)) / A(0.0100, 0.0135, 0.0074), axis=1)
    c = mix(c, K(38, 18, 18), smooth(1.12, 0.85, ns))
    crease = np.abs(np.hypot(q[:, 0] - 0.060, q[:, 2] - 0.598) - 0.046)                                      # the fold from nose to grin
    c = mix(c, SKIN_LO, 0.55 * smooth(0.0045, 0.0010, crease) * (q[:, 2] > 0.605) * (q[:, 0] > 0.045) * front)
    c = mix(c, SKIN_LO, 0.7 * smooth(0.0035, 0.0008, np.abs(q[:, 0] - 0.0065 - 0.1 * (q[:, 2] - 0.66))) * smooth(0.012, 0.004, np.abs(q[:, 2] - 0.664)))   # the frown
    fc, fh, _, _ = painted(p, n, FLOW, FUR_DK, FUR, FUR_HI, 0.0100, 0.055, 0.45, 3)
    tooth = fbm(np.stack([p[:, 0] * 130, p[:, 1] * 60, p[:, 2] * 60], 1), 16, 2) - 0.5
    fur = smooth(-0.001, 0.001, np.maximum(q[:, 0] - 0.093 - 0.9 * np.maximum(0, 0.60 - q[:, 2]) * 0, q[:, 2] - 0.695 + 0.35 * np.maximum(0, 0.03 - q[:, 0])) + 0.020 * tooth) * ((q[:, 2] > 0.625) | (p[:, 1] > -0.045))
    c = mix(c, fc, fur)
    return c, h, np.where(inside, 0.5, r), m


def foot(p, n, a):
    st = strokes(p, A(0.15, 1, 0), 360, 24, 7)
    c, h, r, m = skin(p, n, st)
    q = p * np.where(p[:, :1] < 0, A(-1, 1, 1), 1.0)
    for x, y, rr in sculpt.TOES:                                                # nails: a rounded square, its rim drawn
        o = q - A(x + 0.118, y - rr * 0.62, 0)
        d = np.maximum(np.abs(o[:, 0]) / (rr * 0.56), np.abs(o[:, 1]) / (rr * 0.50))
        d = 0.5 * d + 0.5 * np.hypot(o[:, 0] / (rr * 0.62), o[:, 1] / (rr * 0.56))
        up = (n[:, 2] > 0.1) & (q[:, 2] > rr * 0.8)
        k = np.where(up, smooth(1.10, 1.0, d), 0)
        c = mix(c, K(226, 180, 128), 0.55 * k)
        c = mix(c, SKIN_LO, np.where(up, 0.75 * np.exp(-((d - 1.04) / 0.07) ** 2), 0))
        h = h - np.where(up, 0.0009 * np.exp(-((d - 1.04) / 0.08) ** 2), 0)
    return c, h, r, m


def hand(p, n, a):
    st = strokes(p, sculpt.HF[:, 1], 360, 24, 8)
    return skin(p, n, st)


def finger(p, n, a):
    st = strokes(p, sculpt.HF[:, 1] + A(0.0, 0.1, 0), 360, 22, 9)
    return skin(p, n, st)


def _flow():
    """The way his hair lies: down the back and flanks, out over the shoulders, down the arms and legs."""
    from sculpt import ANKLE, AX, E, FORE, HIP, KNEE, SHO
    s = [(A(0, -0.02, 0.76), A(0, 0.09, 0.56), 0.11), (A(0, 0.07, 0.58), A(0, 0.05, 0.27), 0.12), (A(0, -0.11, 0.545), A(0, -0.10, 0.43), 0.04)]
    for m in (A(1, 1, 1), MIRROR):
        s += [(A(0.07, 0.02, 0.66) * m, (SHO + A(0.05, 0, 0.03)) * m, 0.08), ((SHO + A(0.02, 0, 0.06)) * m, E * m, 0.095), ((E + A(0.01, 0, 0.0)) * m, (FORE + AX * 0.19) * m, 0.115),
              ((HIP + A(0, 0, 0.05)) * m, KNEE * m, 0.080), (KNEE * m, ANKLE * m, 0.060), (A(0.155, -0.05, 0.54) * m, A(0.105, -0.05, 0.31) * m, 0.05),
              (A(0.095, -0.05, 0.70) * m, A(0.105, -0.055, 0.52) * m, 0.045), (A(0.02, -0.10, 0.50) * m, A(0.19, -0.04, 0.52) * m, 0.05), (A(0.125, -0.02, 0.44) * m, A(0.10, -0.03, 0.25) * m, 0.04)]
    return s


FLOW = _flow()


def brows(p, n, a):
    st = strokes(p, A(1, 0, 0.5) * np.where(p[:, :1] < 0, A(-1, 1, 1), 1.0), 700, 60, 12)
    return mix(K(38, 20, 21), K(82, 44, 36), st), (st - 0.5) * 0.0008, np.full(len(p), 0.8), 0.0


def eyes(p, n, a):
    q = p * np.where(p[:, :1] < 0, A(-1, 1, 1), 1.0)
    o = q[:, [0, 2]] - np.array([0.0350, 0.6475])
    d = np.hypot(*o.T)
    f = p[:, 1] < sculpt.EYE[1]
    c = mix(np.broadcast_to(K(250, 247, 242), p.shape), K(196, 176, 170), 0.6 * smooth(0.012, 0.026, q[:, 2] - 0.6485) + 0.35 * smooth(0.018, 0.027, np.hypot(*(q[:, [0, 2]] - sculpt.EYE[[0, 2]]).T)))
    ir = mix(K(92, 36, 14), K(186, 88, 36), smooth(0.004, -0.010, o[:, 1]))
    ir = mix(ir, K(48, 16, 8), smooth(0.0105, 0.0125, d))
    c = np.where(((d < 0.0128) & f)[:, None], ir, c)
    c = mix(c, K(20, 8, 6), smooth(0.0068, 0.0060, d) * f)
    for x, z, r in ((-0.0042, 0.0045, 0.0029), (0.0040, -0.0040, 0.0014)):
        s = np.where(p[:, 0] < 0, -1, 1)                                        # (the glint on the same side of both)
        g = np.hypot(o[:, 0] * s - x, o[:, 1] - z)
        c = mix(c, K(255, 255, 255), smooth(r, r - 0.0007, g) * f)
    return c, np.zeros(len(p)), np.full(len(p), 0.18), 0.0


def teeth(p, n, a):
    x = p[:, 0]
    mid = 0.5 * (sculpt.curve(sculpt.UP, x) + sculpt.curve(sculpt.LOW, x)) + 0.001
    u = (x + 0.002 * np.sin(x * 90)) / 0.0205
    line = np.minimum(np.abs(u - np.round(u)) * 0.0205, 0.0006 + np.abs(p[:, 2] - mid + 0.006))
    c = mix(np.broadcast_to(K(250, 247, 238), p.shape), K(204, 192, 186), 0.5 * smooth(0.004, -0.003, -sculpt.mouth(p) - 0.0))
    c = mix(c, K(150, 128, 122), 0.75 * smooth(0.0012, 0.0004, line))
    return c, -0.0010 * smooth(0.0022, 0.0, line), np.full(len(p), 0.25), 0.0


def brain(p, n, a):
    r = 1.09 * np.linalg.norm((p - BRAIN) / (BRAIN_R + 0.018), axis=1)
    st = strokes(p, np.cross(n, A(0.3, 0.2, 1)), 330, 30, 14)
    c = mix(K(186, 52, 62), K(222, 88, 90), smooth(0.84, 0.965, r))
    c = mix(c, K(248, 128, 144), 0.75 * smooth(0.955, 1.02, r) * (0.6 + 0.4 * st))
    c = mix(c, K(206, 48, 80), 0.18 * smooth(0.4, 0.05, st) + 0.25 * smooth(0.80, 0.735, p[:, 2]))
    return c, (st - 0.5) * 0.0004, np.full(len(p), 0.42), 0.0


def _worn(p, n, fn, base, bright):
    out, inn = edges(fn, p)
    w = fbm(p * 45, 17, 3)
    sc = fbm(np.stack([(p[:, 0] + p[:, 2]) * 300, (p[:, 0] - p[:, 2] + p[:, 1]) * 26, p[:, 1] * 60], 1), 19, 2)
    c = base * (0.84 + 0.30 * w + 0.10 * (sc - 0.5))[:, None]
    c = mix(c, base * 0.52, 0.60 * smooth(0.46, 0.26, w) + 0.70 * inn)
    c = mix(c, bright, out * (0.45 + 0.5 * smooth(0.42, 0.60, sc)))
    c = mix(c, bright, 0.35 * smooth(0.66, 0.74, sc) * smooth(0.45, 0.6, w))
    return c, -0.0004 * out * smooth(0.5, 0.7, sc), 0.46 + 0.16 * (w - 0.5)


_FN = {}


def steel(p, n, a):
    fn = _FN.setdefault('helmet', None) or _FN.update(helmet=sculpt.helmet().fn()) or _FN['helmet']
    c, h, r = _worn(p, n, fn, STEEL, K(176, 178, 186))
    o = p - sculpt.LAMP
    scr = (np.abs(o[:, 0]) < 0.0275) & (np.abs(o[:, 2]) < 0.0200) & (o[:, 1] < -0.004) & (o[:, 1] > -0.0125)
    c = np.where(scr[:, None], K(44, 38, 58), c)
    g = np.min([np.hypot(o[:, 0] - x, np.maximum(0, np.abs(o[:, 2]) - 0.0100)) for x in sculpt.SLITS], 0)
    c = np.where(scr[:, None], mix(c, K(120, 50, 170), smooth(0.0085, 0.0040, g)), c)
    c = np.where(scr[:, None], mix(c, mix(GLOW, K(250, 190, 255), smooth(0.0030, 0.0008, g)), smooth(0.0046, 0.0036, g)), c)
    vent = (p[:, 1] > 0.128) & (np.abs(p[:, 2] - 0.714) < 0.0148) & (np.abs(np.abs(p[:, 0]) - np.where(np.abs(p[:, 0]) < 0.02, 0.010, 0.030)) < 0.0058)
    c = np.where((vent & (n[:, 1] < 0.9) | vent & (p[:, 1] < 0.139))[:, None], K(26, 26, 32), c)
    return c, h, np.where(scr, 0.3, r), np.where(scr, 0.0, 0.35)


def hose(p, n, a):
    fn = _FN.setdefault('hose', None) or _FN.update(hose=sculpt.hose().fn()) or _FN['hose']
    plate = p[:, 2] < 0.552 - 0.20 * (p[:, 1] + 0.05)
    c, h, r = _worn(p, n, fn, np.where(plate[:, None], K(86, 87, 94), RUBBER), np.where(plate[:, None], K(150, 152, 160), K(98, 98, 108)))
    return c, h, r + np.where(plate, 0, 0.14), np.where(plate, 0.3, 0.0)


PAINT = {k: v for k, v in globals().items() if k in ('ruff', 'face', 'foot', 'hand', 'finger', 'pelt', 'brows', 'eyes', 'teeth', 'brain', 'steel', 'hose')}
