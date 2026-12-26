"""Koko's painted surface (see darwin/paint.py): colour, height, roughness, metal."""
import numpy as np

import sculpt
from anatomy import *
from forms import curve
from pelage import painted
from surface import K, _brush, gear, mix
from sdf import cone, fbm, frame, noise, smooth

SKIN, SKIN_HI, SKIN_LO, LINE = K(216, 156, 116), K(238, 188, 150), K(172, 106, 78), K(74, 34, 28)
FUR, FUR_HI, FUR_LO = K(172, 83, 38), K(208, 118, 62), K(124, 57, 30)
CREAM, CREAM_HI, CREAM_LO = K(214, 170, 130), K(236, 204, 168), K(160, 110, 78)
OLIVE, DOLIVE, LEATHER = K(98, 87, 56), K(76, 67, 46), K(62, 55, 54)
CLEAN = 'eyes', 'teeth'
SIZE = 2048
MIR = lambda p: p * np.where(p[:, :1] < 0, A(-1, 1, 1), 1.0)


def _tuft_flow(ts, ms, k=4):
    s = []
    for t in ts:
        for m in ms:
            P, r = curve(np.array(t[0]) * A(m, 1, 1), k + 1), curve(t[1], k + 1)
            s += [(P[i], P[i + 1], max(.004, r[i])) for i in range(k)]
    return s


def _skull():
    s, c = [], A(0, .004, .878)
    for th in np.arange(0, 2 * np.pi, np.pi / 6):                                      # running back and down from the brow
        for a, b in ((.35, 1.2), (1.2, 2.2)):
            f = lambda k: c + A(np.sin(k) * np.cos(th), np.sin(k) * np.sin(th), np.cos(k)) * A(.188, .176, .165) * .94
            s.append((f(a), f(b), .012))
    return s


HAIR_FLOW = _tuft_flow(sculpt.TUFTS, (1,)) + [(A(0, 0, .98), A(.12 * np.cos(t), .12 * np.sin(t), .90), .03) for t in np.arange(0, 6.2, 1.05)]
HEAD_FLOW = _tuft_flow(sculpt.BURNS, (1, -1), 2) + _skull()


def _body():
    s = []
    for g in (1, -1):
        m = A(g, 1, 1)
        s += [(sculpt.SH * m, sculpt.EL * m, .066), (sculpt.EL * m, sculpt.WR * m, .060), (sculpt.HIP * m, sculpt.KNEE * m, .092), (sculpt.KNEE * m, sculpt.ANK * m, .066)]
    s += [(A(0, .01, .64), A(0, 0, .32), .170)]
    P = curve(TAIL, 9)
    return s + [(P[i], P[i + 1], .045) for i in range(8)]


BODY_FLOW = _body()


def hair(p, n, a):
    q = sculpt.un(p)
    c, h, r, m = painted(q, n, HAIR_FLOW, FUR_LO, FUR, FUR_HI, .015, .16, .60)
    d = np.min([cone(np.array(t[0][0]), np.array(t[0][1]), t[1][0] * .7, t[1][1] * .7)(q) for t in sculpt.TUFTS], 0)
    return mix(c, FUR_LO, .30 * smooth(.012, -.004, d) * (q[:, 2] < 1.02)), h, r, m


def pelt_head(p, n, a):
    c, h, r, m = painted(sculpt.un(p), n, HEAD_FLOW, FUR_LO, FUR, FUR_HI, .014, .080, .50)
    return c, h * .8, r, m


def pelt(p, n, a):
    c, h, r, m = painted(p, n, BODY_FLOW, FUR_LO, FUR, FUR_HI, .0095, .060, .52, 5)
    # bare skin at his throat
    rag = .016 * (noise(np.stack([p[:, 0] * 120, p[:, 1] * 40, p[:, 2] * 45], 1), 8) - .5)
    k = smooth(.0015, -.0015, np.hypot(p[:, 0] / 1.0, (p[:, 2] - .660) * .95) - .080 + rag) * (p[:, 1] < -.05)
    sc, sh, sr, _ = skin(p, n, _brush(p, A(0, 0, 1), 4, 300))
    return mix(c, sc, k), np.where(k > .5, sh, h), np.where(k > .5, sr, r), m


def skin(p, n, st):
    c = mix(SKIN, SKIN_HI, 0.22 * smooth(0.5, 0.95, st) + 0.42 * smooth(0.2, 1.0, n[:, 2] * 0.5 - n[:, 1] * 0.45))
    c = mix(c, SKIN_LO, 0.16 * smooth(0.40, 0.05, st) + 0.40 * smooth(0.0, -0.9, n[:, 2]))
    return c, (st - 0.5) * 0.0003, np.full(len(p), 0.58), 0.0


def face(p, n, a):
    n0, p0 = n, p
    p = sculpt.un(p)
    q = MIR(p)
    c, h, r, m = skin(p, n, _brush(p, A(1, 0, 0.2), 4, 300))
    mo = sculpt.mouth(p)
    front = p[:, 1] < -0.05
    d = sculpt.muzzle(p.astype(np.float32))
    inside = front & (d < -0.0065) & (mo < 0.006)
    c = mix(c, LINE, np.where(front & (d < 0.02) & (np.abs(p[:, 0]) < .119), 0.85 * smooth(0.0050, 0.0004, mo), 0))
    c = np.where(inside[:, None], mix(K(96, 22, 26), K(48, 10, 16), smooth(-0.012, -0.05, d)), c)
    e = np.linalg.norm((q - sculpt.EYE) / (sculpt.EYE_R + 0.005), axis=1)
    o = (q - sculpt.EYE) / np.linalg.norm(q - sculpt.EYE, axis=1, keepdims=True)
    rim = smooth(.60, .15, np.einsum('ij,ij->i', n * np.where(p[:, :1] < 0, A(-1, 1, 1), 1.0), o))             # the socket's own edge, not the lid's outside
    c = mix(c, K(58, 26, 22), 0.96 * smooth(1.065, 0.985, e) * rim)
    c = mix(c, SKIN_LO, 0.30 * smooth(1.35, 1.05, e))
    c = mix(c, K(232, 124, 100), 0.35 * np.exp(-(np.linalg.norm((q - A(0.120, -0.175, 0.782)) / A(0.036, 0.06, 0.028), axis=1)) ** 2))       # flushed cheeks
    c = mix(c, SKIN_LO, 0.55 * smooth(0.0022, 0.0004, np.abs(p[:, 0])) * front * (p[:, 2] < 0.752) * (p[:, 2] > 0.724))
    # fur comes down between his brows and frames the pale mask
    fc, fh, fr, _ = painted(p, n, HEAD_FLOW, FUR_LO, FUR, FUR_HI, .014, .080, .52)
    rag = .016 * (noise(np.stack([p[:, 0] * 95, 0 * p[:, 0], p[:, 2] * 30], 1), 8) - .5)
    edge = np.maximum(np.interp(q[:, 2], (.835, .862, .905, .94), (-.004, .012, .030, .046)) - q[:, 0], np.maximum(np.hypot((q[:, 0] - .068) / 1.05, (q[:, 2] - .842)) - .082, -.05) * (q[:, 2] > .842) + (-.05) * (q[:, 2] <= .842))
    k = smooth(-.0015, .0015, edge + rag) * (p[:, 1] < -.04) * smooth(.832, .850, q[:, 2] + rag)
    c = mix(c, fc, k)
    crease = np.abs(np.hypot(q[:, 0] - .062, q[:, 2] - .738) - .044)
    c = mix(c, SKIN_LO, .45 * smooth(.0045, .0010, crease) * (q[:, 2] > .752) * (q[:, 0] > .045) * front)
    return c, np.where(k > .5, fh * .7, h), np.where(inside, 0.4, r), m


def ear(p, n, a):
    p = sculpt.un(p)
    c, h, r, m = skin(p, n, _brush(p, A(0, 0, 1), 6, 300))
    q = MIR(p)
    R = frame(np.array([.52, -.85, .02]) / np.linalg.norm([.52, -.85, .02]), (0, 0, 1))
    o = (q - sculpt.EAR - A(.004, 0, .002)) @ R
    d = np.hypot(o[:, 0] / .076, o[:, 1] / .078)
    front = n * np.where(p[:, :1] < 0, A(-1, 1, 1), 1.0) @ R[:, 2] > -.1
    c = mix(c, mix(K(206, 122, 100), K(160, 78, 66), smooth(.75, .15, d)), smooth(1.02, .84, d) * front)
    c = mix(c, K(150, 80, 62), .45 * front * np.exp(-((d - .95) / .05) ** 2))
    fc, fh, _, _ = painted(p, n, HEAD_FLOW, FUR_LO, FUR, FUR_HI, .014, .08, .5)                             # fur creeps on at the back of its root
    k = smooth(.006, -.006, q[:, 0] - .186 + .02 * (noise(p * 60, 3) - .5))
    return mix(c, fc, k), h, r, m


def _nails(p, n, c, at, r):
    for o, ax, up in at:
        d = p - o
        u = np.cross(ax, up)
        e = np.hypot(d @ ax / (r * .62), d @ u / (r * .56))
        k = smooth(1.08, .98, e) * (n @ up > .25) * (np.abs(d @ up) < r * 1.2)
        c = mix(c, K(238, 196, 164), .60 * k)
        c = mix(c, SKIN_LO, .75 * np.exp(-((e - 1.04) / .08) ** 2) * (n @ up > .2) * (np.abs(d @ up) < r * 1.2))
    return c


def foot(p, n, a):
    m0 = np.where(p[:, :1] < 0, A(-1, 1, 1), 1.0)
    p = sculpt.unft(p * m0) * m0
    c, h, r, m = skin(p, n, _brush(p, A(.15, 1, 0), 7, 300))
    d = A(.17, -.985, 0)
    w = A(-d[1], d[0], 0)
    at = [(A(sculpt.ANK0[0], sculpt.ANK0[1], 0) + d * (u + rr * .55) + w * x + A(0, 0, rr * 1.75), d, A(0, 0, 1)) for u, x, rr in sculpt.TOES]
    return _nails(MIR(p), n * np.where(p[:, :1] < 0, A(-1, 1, 1), 1.0), c, at, .030), h, r, m


def hand(p, n, a):
    c, h, r, m = skin(p, n, _brush(p, A(.5, -.2, -.8), 8, 300))
    q, qn = sculpt.unhd(MIR(p)), n * np.where(p[:, :1] < 0, A(-1, 1, 1), 1.0)
    at = []
    for f in ('Index', 'Middle', 'Outer', 'Thumb'):
        t = REST[f + 'Tip.L'][:3, 1]
        t = t / np.linalg.norm(t)
        up = np.array([1.0, 0, .1]) if f != 'Thumb' else np.array([.25, -1, 0])
        up = up - t * (up @ t)
        up /= np.linalg.norm(up)
        at.append((sculpt.J0[f + 'Tip.L'] + t * .040 + up * .022, t, up))
    c = _nails(q, qn, c, at, .0215)
    fc, fh, _, _ = painted(p, n, BODY_FLOW, FUR_LO, FUR, FUR_HI, .0095, .060, .52, 5)
    ax = (sculpt.WR - sculpt.EL) / np.linalg.norm(sculpt.WR - sculpt.EL)
    u = (q - sculpt.WR0) @ ax + .022 * (noise(np.stack([np.arctan2(q[:, 1] - sculpt.WR0[1], q[:, 0] - sculpt.WR0[0]) * 5, 0 * u0(q), 0 * u0(q)], 1), 4) - .5)
    return mix(c, fc, smooth(.012, .006, u)), h, r, m


u0 = lambda q: q[:, 0]


def nose(p, n, a):
    q = MIR(sculpt.un(p))
    d = np.linalg.norm((q - A(.0170, -.2960, .7680)) / A(.0092, .012, .0062), axis=1)
    c = mix(np.broadcast_to(K(196, 112, 92), p.shape), K(228, 152, 128), smooth(.2, .95, n[:, 2]))
    return mix(c, K(78, 30, 28), smooth(1.15, .85, d)), np.zeros(len(p)), np.full(len(p), .42), 0.0


def teeth(p, n, a):
    p = sculpt.un(p)
    u = p[:, 0] / .0230
    ln = np.abs(u - np.round(u)) * .0230
    c = np.broadcast_to(K(244, 238, 226), p.shape)
    c = mix(c, K(170, 150, 142), .60 * smooth(-.002, .008, p[:, 2] - sculpt.line(sculpt.UP, p[:, 0]) + .006))
    return mix(c, K(150, 128, 122), .65 * smooth(.0014, .0004, ln)), -.0006 * smooth(.0022, 0, ln), np.full(len(p), .25), 0.0


def eyes(p, n, a):
    p = sculpt.un(p)
    q = MIR(p)
    s = np.where(p[:, 0] < 0, -1, 1)
    x, z = q[:, 0] - 0.0560, q[:, 2] - 0.8280
    f = p[:, 1] < -0.13
    d = np.hypot(x / 0.0235, z / 0.0265)
    c = np.broadcast_to(K(252, 250, 247), p.shape)
    c = mix(c, K(190, 170, 172), 0.65 * smooth(0.012, 0.046, z + 0.35 * (q[:, 0] - 0.085)))                                          # the brow's shadow
    ir = mix(K(96, 50, 14), K(204, 130, 40), smooth(0.35, -0.75, z / 0.029))
    ir = mix(ir, K(44, 16, 8), smooth(0.84, 0.97, d))
    c = np.where(((d < 1) & f)[:, None], ir, c)
    c = mix(c, K(18, 8, 8), smooth(0.64, 0.57, np.hypot(x / 0.0235, z / 0.0265)) * f)
    for gx, gz, r, k in ((-0.0095, 0.0125, 0.0072, 1), (0.0100, -0.0120, 0.0030, 0.7)):
        g = np.hypot(x * s - gx, z - gz)
        c = mix(c, K(255, 255, 255), k * smooth(r, r - 0.0012, g) * f)
    return c, np.zeros(len(p)), np.full(len(p), 0.15), 0.0


def brows(p, n, a):
    st = _brush(p, A(1, 0, 0.4), 12, 500, 50)
    return mix(K(44, 27, 25), K(78, 50, 42), 0.7 * st + 0.3 * smooth(0, 1, n[:, 2])), (st - 0.5) * 0.0006, np.full(len(p), 0.75), 0.0


def belly(p, n, a):
    c, h, r, m = painted(p, n, [(A(x, -.12, .45), A(x * 1.5, -.12, .27), .06) for x in (-.05, .05)], CREAM_LO, CREAM, CREAM_HI, .008, .050, .55, 9)
    return c, h, r, m


def cloth(base, seed):
    def f(p, n, a):
        w = fbm(p * 38, seed, 3)
        t = noise(p * 420, seed + 1)
        b = _brush(p, A(.3, .1, 1), seed + 2, 260, 20)
        c = base * (.86 + .26 * w + .10 * (t - .5) + .12 * (b - .5))[:, None]
        c = mix(c, base * .60, .5 * smooth(.44, .26, w))
        c = mix(c, base * 1.30 + .02, .35 * smooth(.60, .78, w) * smooth(.4, .7, b))
        return c, (t - .5) * .0004 + (w - .5) * .0012, np.full(len(p), .86), 0.0
    return f


olive, dark, leather0 = cloth(OLIVE, 5), cloth(DOLIVE, 15), cloth(LEATHER, 25)


def vest(p, n, a):
    c, h, r, m = dark(p, n, a)
    s = np.minimum(np.abs(p[:, 0]) + 9 * (p[:, 1] > 0), np.abs(p[:, 2] - .474))
    c = mix(c, DOLIVE * .5, .6 * smooth(.0030, .0008, s))
    return mix(c, OLIVE * 1.25, .35 * smooth(.0012, .0004, np.abs(s - .006)) * (np.sin((p[:, 0] + p[:, 2]) * 700) > -.2)), h, r, m


def _webbing(base):
    def f(p, n, a):
        c, h, r, m = base(p, n, a)
        x = np.abs(a[:, 0])
        c = mix(c, c * .55, .7 * smooth(.10, .02, np.abs(x - .92)))
        c = mix(c, K(150, 138, 104), .50 * smooth(.09, .02, np.abs(x - .74)) * (np.sin(a[:, 1] * 460) > -.2))
        return c, h, r, m
    return f


webbing, belt = _webbing(olive), _webbing(leather0)


def metal(p, n, a):
    """Worn paint; the lit parts stay clean."""
    c, h, r, m = gear(p, n, a)
    col = a[:, :3]
    lit = (col[:, 0] > .98)
    return np.where(lit[:, None], col, c), np.where(lit, 0, h), np.where(lit, 0, r), np.where(lit, 1, m)          # full metal with no roughness: the game's mark for a lamp, which gives its own light (Toon.shader)


PAINT = {k: globals()[k] for k in ('hair', 'pelt_head', 'pelt', 'face', 'ear', 'foot', 'hand', 'nose', 'teeth', 'eyes', 'brows', 'belly', 'olive', 'vest', 'webbing', 'belt')}
PAINT['gear'] = metal
