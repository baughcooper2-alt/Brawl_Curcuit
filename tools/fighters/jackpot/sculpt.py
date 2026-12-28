"""Jackpot's meshes: each part is (name, painter, vertices, faces, triangles to keep, weight rule)."""
import functools

import numpy as np

import gadgets
from anatomy import *
from forms import curve
from sdf import *
from solid import Hard, around

TAU = 2 * np.pi
S = lambda fn, f: Shape(fn, f.lo, f.lo + f.vox * (f.n - 1))
MOUTH_X = np.array([0.0, 0.014, 0.030, 0.046, 0.060, 0.072, 0.080])
MOUTH_Z = np.array([0.8000, 0.7985, 0.7990, 0.8030, 0.8100, 0.8190, 0.8290])
NOSE0, NOSE0_R = A(0, -0.1620, 0.8400), (0.0225, 0.0170, 0.0150)


def spin(tilt):
    """A turn: back (about x), then over to the side (about y), degrees."""
    a, b = np.radians(tilt)
    X = np.array([[1, 0, 0], [0, np.cos(a), -np.sin(a)], [0, np.sin(a), np.cos(a)]])
    Y = np.array([[np.cos(b), 0, np.sin(b)], [0, 1, 0], [-np.sin(b), 0, np.cos(b)]])
    return Y @ X


HAT_R, HAT_K = spin(HAT_TILT), 1.24


# =====================================================================================================================
# Head and tail
# =====================================================================================================================
def _skull(p):
    d = ell((0, 0.010, 0.870), (0.114, 0.104, 0.084))(p)
    for sx in (1, -1):
        d = smin(d, ell((0.062 * sx, -0.026, 0.828), (0.062, 0.066, 0.050))(p), 0.035)         # wide cheeks
    d = smin(d, cone((0, -0.060, 0.812), (0, -0.124, 0.8120), 0.056, 0.0380)(p), 0.036)        # a short blunt muzzle
    return smin(d, cone((0, -0.080, 0.848), (0, -0.146, 0.8350), 0.0260, 0.0180)(p), 0.024)    # its bridge


_small = lambda p: ((np.asarray(p, np.float32) - HEAD_C) / HEAD_K + HEAD_C).astype(np.float32)
skull = lambda p: _skull(_small(p)) * HEAD_K


def grown(s):
    return Shape(lambda p: s(_small(p)) * HEAD_K, big(s.lo), big(s.hi))


def face_y(x, z, fn=skull):
    """How far forward his face is at (x, z)."""
    x, z = np.broadcast_arrays(np.asarray(x, float), np.asarray(z, float))
    if x.ndim != 1:
        y = face_y(x.reshape(-1), z.reshape(-1), fn).reshape(x.shape)
        return y if x.ndim else float(y)
    lo, hi = np.full(x.shape, -0.30), np.full(x.shape, 0.0)
    for _ in range(24):
        m = (lo + hi) / 2
        out = fn(np.stack([x, m, z], -1).astype(np.float32)) > 0
        lo, hi = np.where(out, m, lo), np.where(out, hi, m)
    return hi


MOUTH0 = np.stack([MOUTH_X, face_y(MOUTH_X, MOUTH_Z, _skull), MOUTH_Z], 1)
MOUTH = big(MOUTH0)
NOSE, NOSE_R = big(NOSE0), tuple(np.array(NOSE0_R) * HEAD_K)


def ear_shape(m, grow=1.0, fwd=0.0):
    base, tip = EAR0[0] * m, EAR0[2] * m
    d = tip - base
    L = np.linalg.norm(d)
    z = d / L
    want = A(0.34 * m[0], -1, 0.02)
    face = norm(want - z * (want @ z))                       # its cup looks ahead and a little out
    R = np.stack([np.cross(face, z), face, z], 1).astype(np.float32)
    b = (base + face * fwd).astype(np.float32)

    def fn(p):
        q = (p - b) @ R
        t = np.clip(q[:, 2] / L, -0.25, 1)
        w = 0.047 * grow * np.power(np.clip(1 - np.maximum(t, 0) ** 1.9, 0, 1), 0.85) + 0.0025
        th = 0.0165 * (1 - 0.55 * np.maximum(t, 0)) * grow
        y = q[:, 1] - 6.5 * q[:, 0] ** 2
        k = np.sqrt((q[:, 0] / w) ** 2 + (y / th) ** 2)
        return np.maximum((k - 1) * np.minimum(w, th), np.abs(q[:, 2] - L * 0.375) - L * 0.625)
    e = A(0.07, 0.05, 0.03)
    return Shape(fn, np.minimum(base, tip) - e, np.maximum(base, tip) + e)


# the cheeks' fur, sweeping out and back: from, the way it goes, how thick, how long
RUFF = [((0.078, 0.010, 0.874), (0.84, 0.50, 0.16), 0.030, 0.094), ((0.080, 0.000, 0.846), (0.92, 0.38, -0.02), 0.036, 0.118), ((0.076, -0.006, 0.818), (0.86, 0.32, -0.32), 0.036, 0.112),
        ((0.060, -0.010, 0.800), (0.62, 0.22, -0.72), 0.032, 0.070), ((0.066, 0.048, 0.842), (0.62, 0.78, -0.14), 0.038, 0.080), ((0.052, 0.052, 0.812), (0.44, 0.70, -0.56), 0.036, 0.070)]


def head():
    f = Field((-0.235, -0.215, 0.70), (0.235, 0.18, 1.075), 0.0033)
    f._op(S(skull, f), lambda a, b: b, 0)
    f.add(cone((0, 0.012, 0.735), (0, 0.004, 0.815), 0.050, 0.060), 0.02)
    f.add(grown(cone((0, -0.060, 0.786), (0, -0.108, 0.788), 0.036, 0.0260)), 0.016)                       # chin
    for sx, m in SIDES:
        a = lambda p: tuple(np.asarray(p) * m)
        G = lambda s: grown(s)
        f.add(G(cone(a((0.013, -0.1080, 0.8740)), a((0.050, -0.1040, 0.8930)), 0.0125, 0.0145)), 0.018)      # an angry brow
        f.add(G(cone(a((0.050, -0.1040, 0.8930)), a((0.090, -0.0640, 0.9020)), 0.0145, 0.0060)), 0.022)
        f.cut(G(ell(a(EYE0 + A(0.001, -0.024, -0.003)), (0.0335, 0.030, 0.0270))), 0.008)                     # eye sockets
        for p0, d, r, ln in RUFF:
            f.add(G(spike(a(p0), a(A(*p0) + norm(d) * ln), r, bend=a((0, 0.006, -0.008)), flat=0.72, side=a((0, 1, 0)))), 0.022)
        f.add(G(ear_shape(m)), 0.014)
        f.cut(G(ear_shape(m, 0.80, 0.0150)), 0.004)
        for p, q in zip(MOUTH0, MOUTH0[1:]):
            f.cut(G(cone(a(p), a(q), 0.0032, 0.0032)), 0.003)
        f.add(G(ell(a((0.0850, -0.054, 0.834)), (0.0080, 0.013, 0.010))), 0.008)                              # the smile's dimple
    f.add(grown(ell(NOSE0, NOSE0_R)), 0.006)
    for sx in (1, -1):
        f.cut(grown(ell((0.0125 * sx, NOSE0[1] - 0.0135, NOSE0[2] - 0.0040), (0.0050, 0.0075, 0.0038))), 0.002)
    for x, z in ((0, 0.80), (0.040, 0.806), (-0.040, 0.806)):
        f.add(grown(spike((x, 0.066, z + 0.04), (x * 1.3, 0.122, z - 0.010), 0.036)), 0.026)                   # nape
    return f


def tail_at(s):
    """Middle and radius of the tail, s 0..5."""
    i = np.minimum(np.asarray(s, float), 4.999).astype(int)
    k = np.linspace(0, 5, 101)
    P, R = curve(np.array(TAIL), 101), curve(np.array(TAIL_R), 101)
    return np.stack([np.interp(s, k, P[:, j]) for j in range(3)], -1), np.interp(s, k, R)


def tail():
    f = Field((-0.175, 0.03, 0.27), (0.175, 0.57, 0.80), 0.0040)
    s = np.linspace(0, 5, 26)
    P, R = tail_at(s)
    for i in range(25):
        f.add(cone(P[i], P[i + 1], R[i], R[i + 1]), 0.012 if i else 0)
    rng = np.random.default_rng(4)
    for ring, sv in enumerate((1.5, 2.2, 2.9, 3.6, 4.2)):                          # rows of tufts lying along it, longer toward the tip
        c, r = tail_at(sv)
        c2, _ = tail_at(min(5, sv + 0.1))
        d = norm(c2 - c)
        u, v = np.array([1.0, 0, 0]), np.cross(d, [1, 0, 0])
        for j in range(8):
            a = TAU * (j + 0.5 * (ring % 2) + rng.uniform(-0.12, 0.12)) / 8
            o = u * np.cos(a) + v * np.sin(a)
            ln = (0.048 + 0.004 * ring) * rng.uniform(0.9, 1.1)
            f.add(spike(c + o * (r - 0.026), c + o * (r + 0.004) + d * ln, 0.040, bend=o * 0.006), 0.034)
    for x, y, z in ((0.0, -0.010, 0.066), (0.024, 0.012, 0.030), (-0.024, 0.010, 0.034), (0.004, 0.026, 0.036)):
        f.add(spike(TAIL[5] + A(x, y, -0.03) * 0.5, TAIL[5] + A(x * 0.8, y, z), 0.044), 0.032)
    return f


# =====================================================================================================================
# Hands
# =====================================================================================================================
def gloves():
    f = Field((-0.46, -0.13, 0.31), (0.46, 0.09, 0.60), 0.0030)
    for sx, m in SIDES:
        a = lambda p: tuple(np.asarray(p) * m)
        R = np.stack([FWD, PALM, ARM], 1) * m[:, None]
        f.add(cone(a(WRIST - ARM * 0.050), a(WRIST + ARM * 0.004), 0.0330, 0.0285), 0)
        f.add(box(a(WRIST + ARM * 0.040), (0.0445, 0.0245, 0.0430), 0.0235, R), 0.018)
        for n, (_, _, r, _) in FINGERS.items():
            k, j, t = finger(n)
            f.add(cone(a(k - ARM * 0.014), a(j), r * 1.10, r * 1.00), 0.009)
            f.add(ell(a(k - PALM * 0.010), (r * 1.10,) * 3), 0.010)                        # knuckles
            f.add(cone(a(j), a(t - (t - j) * 0.16), r * 1.00, r * 0.94), 0.004)
        f.add(cone(a(THUMB[0]), a(THUMB[1]), 0.0210, 0.0175), 0.012)
        f.add(cone(a(THUMB[1]), a(THUMB[2] - (THUMB[2] - THUMB[1]) * 0.14), 0.0168, 0.0154), 0.004)
    return f


# =====================================================================================================================
# Clothes
# =====================================================================================================================
def torso_fn(p):
    p = np.asarray(p, np.float32)
    d = ell((0, 0.008, 0.682), (0.102, 0.078, 0.068))(p)
    d = smin(d, ell((0, 0.002, 0.592), (0.084, 0.071, 0.082))(p), 0.05)
    d = smin(d, cone((-0.034, 0.012, 0.714), (0.034, 0.012, 0.714), 0.046, 0.046)(p), 0.03)
    return smin(d, cone((0, 0.012, 0.700), (0, 0.010, 0.760), 0.054, 0.047)(p), 0.02)


def neckline(z):
    """Half the width of the vest's V at height z."""
    return np.interp(z, [0.664, 0.745, 0.80], [0.0, 0.044, 0.056])


def vest():
    f = Field((-0.13, -0.11, 0.53), (0.13, 0.12, 0.79), 0.0034)

    def fn(p):
        d = torso_fn(p)
        ax, z = np.abs(p[:, 0]), p[:, 2]
        fr = smooth(0.0, -0.03, p[:, 1])
        a = np.arctan2(p[:, 0], -p[:, 1])
        d = d - 0.0014 * np.sin(z * 190 + 2.4 * np.sin(a * 2 + 0.8)) * smooth(0.64, 0.58, z)
        v = (ax - neckline(z)) * 0.88
        d = d - 0.0060 * smooth(-0.001, 0.0025, v) * np.maximum(fr, z < 0.70)               # vest over shirt
        lap = np.exp(-((v - 0.013) / 0.010) ** 2) * fr * (z > 0.655)
        d = d - 0.0030 * lap                                                                 # its own rolled lapel
        return smax(smax(d, 0.545 - z, 0.003), z - 0.768, 0.004)
    f._op(S(fn, f), lambda a, b: b, 0)
    return f


def edge_x(z):
    """How far from his middle the coat's front edge runs."""
    return np.interp(z, [0.555, 0.590, 0.640, 0.700, 0.745, 0.80], [0.094, 0.082, 0.067, 0.057, 0.048, 0.044])


def coat_fn(p):
    p = np.asarray(p, np.float32)
    d = torso_fn(p) - 0.0165
    for sx, m in SIDES:
        d = smin(d, cone(A(0.040, 0.012, 0.722) * m, (SHOULDER + A(0.004, 0, 0.004)) * m, 0.043, 0.047)(p), 0.03)            # padded shoulders
        d = smin(d, cone(SHOULDER * m, (SHOULDER + ARM * 0.10) * m, 0.050, 0.0425)(p), 0.014)
        d = smin(d, cone((SHOULDER + ARM * 0.10) * m, ELBOW * m, 0.0425, 0.0400)(p), 0.02)
        d = smin(d, cone(ELBOW * m, (ELBOW + ARM * 0.085 - A(0, 0.006, 0)) * m, 0.0400, 0.0420)(p), 0.02)
    return d


def folds(p):
    ax = np.abs(p[:, 0])
    q = np.stack([ax, p[:, 1], p[:, 2]], 1)
    t = (q - SHOULDER) @ ARM
    arm = smooth(0.020, 0.060, t) * smooth(0.11, 0.15, ax)
    at = np.exp(-((t - 0.138) / 0.034) ** 2) + 0.5 * np.exp(-((t - 0.045) / 0.02) ** 2)       # bunched at the elbow and under the shoulder
    s = np.sin(t * 230 + 2.6 * np.sin(p[:, 1] * 46 + 1.0))
    a = np.arctan2(p[:, 0], -p[:, 1])
    w = np.sin(p[:, 2] * 130 + 2.4 * np.sin(a * 2.3 + 0.6) + a)
    return 0.0026 * s * arm * at + 0.0016 * w * smooth(0.66, 0.60, p[:, 2]) * (1 - arm)


def coat():
    f = Field((-0.30, -0.12, 0.50), (0.30, 0.13, 0.80), 0.0036)

    def fn(p):
        d = coat_fn(p) - folds(p)
        ax = np.abs(p[:, 0])
        gap = np.maximum(ax - edge_x(p[:, 2]), p[:, 1] - 0.0)                                   # the open front
        d = smax(d, -gap, 0.003)
        d = smax(d, -(cone((0, 0.004, 0.735), (0, -0.006, 0.86), 0.055, 0.076)(p)), 0.004)       # the neck
        body = np.maximum(ax - 0.125, -(1 - 0 * ax)) < 0
        return np.where(body, smax(d, 0.560 - p[:, 2], 0.004), d)
    f._op(S(fn, f), lambda a, b: b, 0)
    for sx, m in SIDES:
        f.cut(cone(tuple((ELBOW + ARM * 0.098) * m), tuple((ELBOW + ARM * 0.15) * m), 0.050, 0.050), 0.004)
    return f


CUFF = (0.052, 0.112)                    # along the forearm: where the turned-back cuff starts and ends


def cuffs():
    """The big turned-back cuffs, a notch on the outside, gold round the rim; two buttons each."""
    green, trim, btn = Hard(), Hard(), Hard()
    for sx, m in SIDES:
        ax = unit(WRIST - ELBOW)
        o = unit(-PALM + ax * (PALM @ ax))                       # the back of his arm
        s = np.cross(ax, o)
        th = np.linspace(-np.pi + 0.10, np.pi - 0.10, 33)         # (parted at the back of the arm: th 180 from o... the notch faces out behind)
        rows = []
        for u, r in ((0.0, 0.0455), (0.25, 0.0480), (0.6, 0.0535), (1.0, 0.0590)):
            z = CUFF[0] + (CUFF[1] - CUFF[0]) * u
            d = o[None] * np.cos(th)[:, None] + s[None] * np.sin(th)[:, None]
            rows.append(ELBOW + ax * (z + 0.010 * u * smooth(2.0, 3.0, np.abs(th)))[:, None] + d * r)
        g = np.array(rows) * m
        g = g if sx < 0 else g[:, ::-1]
        green.sheet(g, 0.0062)
        rim = np.concatenate([g[:, 0], g[-1][1:], g[::-1, -1][1:]])
        trim.rope(rim, 0.0042, 6)
        # inside of the cuff: dark, so nobody looks up his sleeve
        green.tube([(0.030, 0.0), (0.0545, 0.0)], (ELBOW + ax * (CUFF[0] + 0.030)) * m, frame(ax * m), 24)
        for k in (0.30, 0.68):
            c = ELBOW + ax * (CUFF[0] + (CUFF[1] - CUFF[0]) * k) + unit(o + s * 0.55) * (0.0480 + 0.0095 * k + 0.0035)
            btn.tube([(0.0098, -0.003), (0.0098, 0.002), (0.0080, 0.0045), (0.0050, 0.0040), (0, 0.0046)], c * m, frame(unit(o + s * 0.55) * m), 14)
    return green, trim, btn


def pants_fn(p):
    p = np.asarray(p, np.float32)
    q = np.stack([np.abs(p[:, 0]), p[:, 1], p[:, 2]], 1)
    d = ell((0, 0.006, 0.524), (0.090, 0.076, 0.060))(p)
    leg = cone(HIP + A(0.002, 0.002, 0), HIP + (KNEE - HIP) * 0.45, 0.0580, 0.0545)(q)
    leg = smin(leg, cone(HIP + (KNEE - HIP) * 0.45, KNEE, 0.0545, 0.0450)(q), 0.02)
    leg = smin(leg, cone(KNEE, KNEE + (ANKLE - KNEE) * 0.45, 0.0445, 0.0450)(q), 0.02)
    leg = smin(leg, cone(KNEE + (ANKLE - KNEE) * 0.45, ANKLE + A(0, -0.004, 0.018), 0.0450, 0.0520)(q), 0.02)
    d = smin(d, leg, 0.014)
    a = np.arctan2(q[:, 0] - 0.09, -q[:, 1])
    z = p[:, 2]
    knee, low = np.exp(-((z - 0.312) / 0.045) ** 2), smooth(0.235, 0.150, z)
    s = 0.0028 * np.sin(z * 150 + 2.4 * np.sin(a * 1.5 + 0.8) + a) * knee + 0.0040 * np.sin(z * 170 + 2.2 * np.sin(a * 1.4 + 2.0) + 1.5 * a) * low
    crease = 0.0030 * np.exp(-((np.abs(a) - 0.0) / 0.20) ** 2) * smooth(0.46, 0.40, z) * smooth(0.13, 0.18, z)
    return d - s - crease


def pants():
    f = Field((-0.18, -0.10, 0.09), (0.18, 0.10, 0.60), 0.0036)
    f._op(S(lambda p: smax(smax(pants_fn(p), 0.110 - p[:, 2], 0.003), p[:, 2] - 0.572, 0.003), f), lambda a, b: b, 0)
    return f


SOLE = 0.0210


def shoe():
    """The left one."""
    f = Field((0.03, -0.215, -0.004), (0.20, 0.10, 0.18), 0.0030)
    f.add(cone((0.098, 0.020, 0.080), (0.097, 0.018, 0.150), 0.0420, 0.0420), 0)
    f.add(ell((0.099, 0.030, 0.064), (0.0425, 0.0520, 0.0520)), 0.02)
    f.add(cone((0.102, -0.010, 0.074), (0.109, -0.090, 0.0480), 0.0440, 0.0400), 0.03)
    f.add(ell((0.112, -0.1180, 0.0400), (0.0515, 0.0640, 0.0380)), 0.012)
    f.keep(lambda p: SOLE - p[:, 2], 0.003)
    # its raised cap edge and the strap
    y = lambda p: p[:, 1] + 0.55 * (p[:, 0] - 0.111) ** 2 / 0.05
    f.add(S(lambda p: np.maximum(np.maximum(ell((0.112, -0.1180, 0.0400), (0.0540, 0.0665, 0.0405))(p), y(p) + 0.0980), SOLE - p[:, 2]), f), 0.002)

    def sole(p):
        t = np.clip((0.064 - p[:, 1]) / 0.205, 0, 1)
        c = np.stack([0.099 + 0.014 * t, 0.040 - 0.160 * t], 1)
        d = np.linalg.norm(p[:, :2] - c, axis=1) - (0.0480 + 0.0105 * t - 0.0075 * np.exp(-((t - 0.40) / 0.16) ** 2))
        return smax(d, np.abs(p[:, 2] - 0.0145) - 0.0090, 0.003)
    f.add(S(sole, f), 0)

    def heel(p):
        d = np.linalg.norm(p[:, :2] - A(0.099, 0.038), axis=1) - 0.0475
        return smax(smax(d, p[:, 1] * -1 - 0.004, 0.002), np.abs(p[:, 2] - 0.008) - 0.0080, 0.002)
    f.add(S(heel, f), 0)
    f.keep(lambda p: np.where((p[:, 1] < -0.006) & (p[:, 1] > -0.045), 0.0060 - p[:, 2], -p[:, 2]), 0)
    return f


# =====================================================================================================================
# Hard parts
# =====================================================================================================================
def pip(kind, n=9):
    """A card suit's outline, counter-clockwise, about 2 high and centred."""
    t = np.linspace(0, 1, n)
    if kind == 'diamond':
        return np.array([(0, 1), (-0.72, 0), (0, -1), (0.72, 0)], float)
    if kind == 'heart':
        a = np.linspace(0, TAU, 28, endpoint=False)
        return np.stack([16 * np.sin(-a) ** 3, 13 * np.cos(a) - 5 * np.cos(2 * a) - 2 * np.cos(3 * a) - np.cos(4 * a) + 2.5], 1) / 15.5
    stem = [(0.10, -0.42), (0.16, -0.70), (0.36, -1.0)]
    if kind == 'spade':
        a = np.linspace(0, TAU, 28, endpoint=False)
        h = np.stack([16 * np.sin(a) ** 3, -(13 * np.cos(a) - 5 * np.cos(2 * a) - 2 * np.cos(3 * a) - np.cos(4 * a))], 1) / 16
        h = h[np.argsort(np.arange(28))]
        top = np.array([(x * 1.02, y * 0.86 + 0.16) for x, y in h])                         # from the notch at the bottom, round by the point
        right = [(-x, y) for x, y in stem]
        return np.array([(0.36, -1.0), (0.16, -0.70), (0.10, -0.42)] + [tuple(q) for q in top[1:]] + [(-0.10, -0.42), (-0.16, -0.70), (-0.36, -1.0)])
    if kind == 'club':
        out = [(0.36, -1.0), (0.15, -0.70), (0.10, -0.32)]
        for c, a0, a1 in (((0.48, -0.10), -2.3, 1.75), ((0.0, 0.52), -0.75, np.pi + 0.75), ((-0.48, -0.10), np.pi - 1.75, np.pi + 2.3)):
            out += [(c[0] + 0.45 * np.cos(a), c[1] + 0.45 * np.sin(a)) for a in np.linspace(a0, a1, n)]
        return np.array(out + [(-0.10, -0.32), (-0.15, -0.70), (-0.36, -1.0)])


def badge(h, kind, c, R, size, t):
    """A suit cut out of plate: R's x to its right, y up, z out."""
    P = pip(kind) * size
    n = len(P)
    ctr = P.mean(0)
    v = [(x, y, 0) for x, y in P] + [(x, y, t * 0.7) for x, y in P] + [tuple(ctr + (q - ctr) * 0.86) + (t,) for q in P]
    f = [[k * n + i, k * n + (i + 1) % n, (k + 1) * n + (i + 1) % n, (k + 1) * n + i] for k in (0, 1) for i in range(n)]
    v.append((*ctr, t))
    f += [[2 * n + i, 2 * n + (i + 1) % n, 3 * n] for i in range(n)]
    h.put(np.array(v) @ np.asarray(R).T + np.asarray(c), f)


def facing(out, up=(0, 0, 1)):
    out = unit(out)
    x = unit(np.cross(up, out))
    return np.stack([x, np.cross(out, x), out], 1)


HB = 0.0085                              # the hat band's lower edge over the brim


def hat():
    """Felt, black band, gold (its tilt is in it)."""
    felt, band, gold = Hard(), Hard(), Hard()
    felt.tube([(0.0465, 0.0), (0.0480, 0.006), (0.0480, 0.030), (0.0500, 0.050), (0.0540, 0.0700), (0.0540, 0.0745), (0.0515, 0.0775), (0.0460, 0.0770), (0.0440, 0.0740), (0, 0.0735)], (0, 0, 0), None, 36)
    a = np.linspace(0, TAU, 41)[:-1]
    r = np.array([0.044, 0.056, 0.066, 0.0735, 0.0770])
    curl = lambda a: 0.0105 * np.abs(np.sin(a)) ** 1.6 - 0.0050 * np.abs(np.cos(a)) ** 2                 # up at the sides, dipping before and behind
    top = np.array([[(np.sin(b) * q, -np.cos(b) * q * 1.04, 0.0020 + curl(b) * ((q - 0.044) / 0.033) ** 1.5) for b in np.r_[a, 0]] for q in r])
    felt.sheet(top, 0.0060)
    gold.rope(np.array([(np.sin(b) * 0.0772, -np.cos(b) * 0.0772 * 1.04, 0.0022 + curl(b)) for b in a]), 0.0036, 6, closed=True)
    band.tube([(0.0470, HB), (0.0502, HB), (0.0502, HB + 0.0195), (0.0490, HB + 0.0195)], (0, 0, 0), None, 36)
    for z in (HB, HB + 0.0200):
        gold.rope(np.array([(np.sin(b) * 0.0506, -np.cos(b) * 0.0506, z) for b in a]), 0.0020, 5, closed=True)
    badge(gold, 'spade', A(0, -0.0498, HB + 0.0110), facing(A(0, -1, 0.05)), 0.0170, 0.0042)
    out = []
    for h in (felt, band, gold):
        v, f = h.out()
        out.append((v * HAT_K @ HAT_R.T + HAT, f))
    return out


def lapel_grid(lift=0.0):
    """The left one: rows from the collar down to its point, columns from the coat's edge out."""
    n, m = 15, 6
    t = np.linspace(0, 1, n)
    z = 0.752 - 0.114 * t
    w = np.interp(t, [0, 0.10, 0.22, 0.30, 0.55, 1.0], [0.020, 0.030, 0.043, 0.0425, 0.030, 0.0015])
    x0 = edge_x(z) - 0.0035
    X = x0[:, None] + w[:, None] * np.linspace(0, 1, m)
    Z_ = np.repeat(z[:, None], m, 1) + 0.010 * np.linspace(0, 1, m)[None] * np.exp(-((t[:, None] - 0.2) / 0.14) ** 2)       # the notch's point rises
    lo, hi = np.full(X.shape, -0.20), np.full(X.shape, 0.02)
    for _ in range(22):
        y = (lo + hi) / 2
        s = coat_fn(np.stack([X, y, Z_], -1).reshape(-1, 3)).reshape(X.shape) > 0
        lo, hi = np.where(s, y, lo), np.where(s, hi, y)
    return np.stack([X, hi - 0.0052 - lift, Z_], -1), t, w


def lapels():
    face, trim = Hard(), Hard()
    g, t, w = lapel_grid()
    for sx, m in SIDES:
        q = g * m
        face.sheet(q if sx < 0 else q[:, ::-1], 0.0050)
        e = np.concatenate([q[0, ::-1], q[1:, 0], q[::-1, -1][1:]])
        trim.rope(np.array(e) + A(0, -0.0012, 0), 0.0030, 5)
    return face, trim


def collar():
    """The coat's collar standing round the back of his neck, and the shirt's two points."""
    h, sh, trim = Hard(), Hard(), Hard()
    a = np.radians(np.linspace(52, 308, 31))
    rows = []
    for u in np.linspace(0, 1, 5):
        r = 0.0600 + 0.0100 * u + 0.004 * np.sin(np.pi * u)
        z = 0.736 + 0.040 * u - 0.010 * np.cos(a) * u
        rows.append(np.stack([np.sin(a) * r * 1.04, -np.cos(a) * r + 0.006, z], 1))
    h.sheet(np.array(rows), 0.0070)
    trim.rope(np.array(rows[-1]), 0.0034, 6)
    for sx, m in SIDES:
        g = np.array([[(0.004, -0.060, 0.768), (0.026, -0.054, 0.772), (0.050, -0.030, 0.776), (0.058, 0.000, 0.778)],
                      [(0.010, -0.066, 0.752), (0.030, -0.062, 0.755), (0.053, -0.036, 0.760), (0.062, 0.000, 0.762)],
                      [(0.020, -0.070, 0.730), (0.036, -0.0665, 0.7365), (0.055, -0.042, 0.744), (0.063, 0.000, 0.746)]]) * m
        sh.sheet(g if sx > 0 else g[:, ::-1], 0.0050)
    return h, sh, trim


def tie():
    h = Hard()
    z = np.array([0.760, 0.752, 0.742, 0.736, 0.7355, 0.720, 0.700, 0.680, 0.662, 0.650])
    w = np.array([0.0120, 0.0150, 0.0125, 0.0095, 0.0100, 0.0140, 0.0185, 0.0195, 0.0130, 0.0060])
    out = np.array([0.010, 0.0125, 0.0115, 0.0075, 0.0060, 0.0065, 0.0075, 0.0075, 0.0060, 0.0030])
    y = np.array([-0.050 if q > 0.775 else 0 for q in z], float)
    for i, q in enumerate(z):
        lo, hi = -0.2, 0.0
        for _ in range(22):
            k = (lo + hi) / 2
            lo, hi = (k, hi) if torso_fn(np.array([[0, k, q]]))[0] > 0 else (lo, k)
        y[i] = hi
    u = np.linspace(-1, 1, 7)
    g = np.stack([np.stack([w * x, y - out * (1 - 0.55 * x * x), z + 0.004 * np.abs(x)], 1) for x in u], 1)
    h.sheet(g[:, ::-1], 0.0050, 1.0)
    return h


def coat_tails():
    """The tails, their gold edge."""
    h, trim = Hard(), Hard()
    for a0, a1 in ((52, 178), (182, 308)):
        deg, t = np.linspace(a0, a1, 27), np.linspace(0, 1, 10)
        g = skirt_at(deg[None, :], t[:, None])
        e = (deg - a0) if a0 < 90 else (a1 - deg)
        o = g * A(1, 1, 0)
        o = o / np.linalg.norm(o, axis=2, keepdims=True)
        g = g + o * (0.016 * np.exp(-(e / 16) ** 2)[None] * t[:, None])[..., None]                 # the front corners kick out
        h.sheet(g, 0.0064)
        trim.rope(np.concatenate([g[:, 0], g[-1][1:], g[::-1, -1][1:]]), 0.0040, 6)
    return h, trim


def coat_trim():
    """Gold down the coat's front edges, and a pocket flap's edge."""
    h = Hard()
    z = np.linspace(0.640, 0.562, 12)
    for sx, m in SIDES:
        lo, hi = np.full(12, -0.2), np.full(12, 0.02)
        x = edge_x(z) + 0.001
        for _ in range(22):
            y = (lo + hi) / 2
            s = coat_fn(np.stack([x, y, z], -1)) > 0
            lo, hi = np.where(s, y, lo), np.where(s, hi, y)
        h.rope(np.stack([x, hi + 0.0012, z], 1) * m, 0.0040, 6)
    return h


def pockets():
    f, tr = Hard(), Hard()
    for sx, m in SIDES:
        g = np.array([[skirt_at(76 + 10 * a, 0.10 + 0.20 * b + 0.02 * a) * A(1.045, 1.045, 1) for a in np.linspace(-1.5, 1.5, 7)] for b in np.linspace(0, 1, 4)]) * m
        f.sheet(g if sx > 0 else g[:, ::-1], 0.0050)
        tr.rope(np.concatenate([g[:, 0], g[-1][1:], g[::-1, -1][1:]]), 0.0026, 5)
    return f, tr


def links(h, pts, r=0.0066, wire=0.0019, pitch=0.0092):
    """Chain links along a path, each a quarter turn from the last."""
    P = curve(np.asarray(pts, float), 200)
    s = np.r_[0, np.cumsum(np.linalg.norm(np.diff(P, axis=0), axis=1))]
    at = lambda u: np.array([np.interp(u, s, P[:, k]) for k in range(3)])
    for i in range(int(s[-1] / pitch)):
        u = (i + 0.5) * pitch
        t = unit(at(min(u + 0.003, s[-1])) - at(max(u - 0.003, 0)))
        x = unit(np.cross(t, A(0.1, 1, 0.1)))
        q = x if i % 2 else np.cross(t, x)
        a = np.arange(7) / 7 * TAU
        h.rope(at(u) + np.outer(np.cos(a), t) * r + np.outer(np.sin(a), q) * r * 0.62, wire, 4, closed=True)


def buckled():
    """Belt, its buckle and spade, vest buttons."""
    belt, gold, black = Hard(), Hard(), Hard()
    p, g = around(lambda q: np.minimum(torso_fn(q), pants_fn(q)), 0.5535, 40, 0.0040)
    belt.strap(p, g, 0.0150, 0.0060, closed=True)
    R = facing(A(0, -1, 0))
    y = p[:, 1].min() - 0.0065
    c = A(0, y, 0.5535)
    gold.bevel_box(c, (0.0265, 0.0230, 0.0050), R, 0.0045)
    gold.rope(np.array([c + R @ A(x, q, 0.0050) for x, q in ((-.0235, -.0200), (0, -.0205), (.0235, -.0200), (.0240, 0), (.0235, .0200), (0, .0205), (-.0235, .0200), (-.0240, 0))]), 0.0032, 6, closed=True)
    badge(black, 'spade', c + A(0, -0.0045, 0.0005), R, 0.0140, 0.0030)
    for z in (0.634, 0.602):
        lo, hi = -0.2, 0.0
        for _ in range(22):
            k = (lo + hi) / 2
            lo, hi = (k, hi) if torso_fn(np.array([[0.010, k, z]]))[0] - 0.006 > 0 else (lo, k)
        gold.tube([(0.0088, -0.002), (0.0088, 0.002), (0.0070, 0.0045), (0.0045, 0.0040), (0, 0.0046)], (0.010, hi, z), facing(A(0.08, -1, 0)), 14)
    return belt, gold, black


def shoe_buckle(m):
    gold, strap = Hard(), Hard()
    n = unit(A(0.06, -0.62, 1.0))
    c = A(0.1055, -0.0490, 0.1080)
    R = facing(n, (0, 0.8, 0.6))
    a = np.linspace(-1.35, 1.35, 13)
    q = np.array([A(0.1050, -0.030, 0.0630) + R[:, 0] * np.sin(b) * 0.0480 + n * np.cos(b) * 0.0500 for b in a])
    nr = np.array([R[:, 0] * np.sin(b) + n * np.cos(b) for b in a])
    strap.strap(q, nr, 0.0150, 0.0050)
    c = q[6] + n * 0.0065
    gold.rope(np.array([c + R @ A(x, y, -0.35 * abs(x) ** 1.2) for x, y in ((-.026, -.0215), (0, -.0220), (.026, -.0215), (.0265, 0), (.026, .0215), (0, .0220), (-.026, .0215), (-.0265, 0))]), 0.0052, 8, closed=True)
    for y in (-0.0065, 0.0065):
        gold.rope(np.array([c + R @ A(x, y, 0.002) for x in (-0.024, 0, 0.012)]), 0.0030, 6)
    gold.rope(np.array([c + R @ A(0.0, y, 0.001) for y in (-0.021, 0, 0.021)]), 0.0032, 6)
    return [(v * m, f) for v, f in (gold.out(), strap.out())]


RINGS = {'.l': ('index', 'middle'), '.r': ('ring',)}


def rings(s, m):
    out = []
    for n in RINGS[s]:
        h = Hard()
        k, j, _ = finger(n)
        r = FINGERS[n][2] * 1.06
        d = unit(j - k)
        h.tube([(r, -0.0062), (r + 0.0044, -0.0062), (r + 0.0054, 0), (r + 0.0044, 0.0062), (r, 0.0062)], (k + (j - k) * 0.52) * m, frame(d * m), 18)
        out.append((n, h))
    return out


def parts():
    out = []

    def field(name, painter, f, tris, w, m=None):
        v, q = f.mesh()
        q = q.tolist()
        out.append((name, painter, v if m is None else v * m, q if m is None or m[0] > 0 else [x[::-1] for x in q], tris, w))

    def hard(name, painter, h, w):
        v, q = h.out() if isinstance(h, Hard) else h
        out.append((name, painter, v, q, None, w))

    field('body', 'head', head(), 7800, 'neck')
    field('tail', 'tail', tail(), 3000, 'tail')
    field('gloves', 'glove', gloves(), 4600, 'hands')
    field('vest', 'vest', vest(), 2600, 'torso')
    field('coat', 'coat', coat(), 4200, 'coat')
    field('pants', 'pants', pants(), 3900, 'pants')
    sh = shoe()
    for s, m in (('.l', A(1, 1, 1)), ('.r', MIRROR)):
        field('shoe' + s, 'shoe', sh, 2100, 'shoe' + s, m)
        g, st = shoe_buckle(m)
        hard('shoe_gold' + s, 'gold', g if m[0] > 0 else (g[0], [x[::-1] for x in g[1]]), 'foot' + s)
        hard('shoe_strap' + s, 'leather', st if m[0] > 0 else (st[0], [x[::-1] for x in st[1]]), 'foot' + s)
        for n, h in rings(s, m):
            hard('ring_' + n + s, 'gold', h, n + '1' + s)
    h = Hard()
    for sx, m in SIDES:
        a = np.linspace(0, np.pi * 0.62, 9)
        h.tube([(EYE_R * np.sin(t), EYE_R * np.cos(t)) for t in a], EYE * m, frame(unit(A(0.30 * sx, -1, 0.0))), 20)
    hard('eyes', 'eyes', h, 'head')
    a, b, c = hat()
    hard('hat', 'felt', a, 'hat')
    hard('hat_band', 'band', b, 'hat')
    hard('hat_gold', 'gold', c, 'hat')
    a, b, c = cuffs()
    hard('cuffs', 'coat', a, 'cuffs')
    hard('cuff_trim', 'gold', b, 'cuffs')
    hard('cuff_buttons', 'gold', c, 'cuffs')
    a, b = lapels()
    hard('lapels', 'lapel', a, 'torso')
    hard('lapel_trim', 'gold', b, 'torso')
    a, b, c = collar()
    hard('collar', 'coat', a, 'chest')
    hard('shirt_collar', 'shirt', b, 'chest')
    hard('collar_trim', 'gold', c, 'chest')
    hard('tie', 'tie', tie(), 'torso')
    a, b = coat_tails()
    hard('tails', 'skirt', a, 'skirt')
    hard('tails_trim', 'gold', b, 'skirt')
    a, b = pockets()
    hard('pockets', 'coat', a, 'skirt')
    hard('pocket_trim', 'gold', b, 'skirt')
    hard('coat_trim', 'gold', coat_trim(), 'torso')
    a, b, c = buckled()
    hard('belt', 'leather', a, 'hips')
    hard('buckle', 'gold', b, 'torso')
    hard('buckle_spade', 'leather', c, 'torso')
    h = Hard()
    p = np.array([(0.004, -0.10, 0.6345), (-0.016, -0.10, 0.608), (-0.040, -0.10, 0.596), (-0.062, -0.08, 0.6125)])
    links(h, project(lambda q: torso_fn(q), curve(p, 12), 0.0110)[0])
    hard('watch_chain', 'gold', h, 'torso')
    return out


EXTRA_TEXTURE = 1024


def extra():
    """What he conjures (kit/build.py: a mesh and a texture of its own)."""
    for n in GADGETS:
        for i, (painter, h) in enumerate(gadgets.ALL[n]()):
            v, q = h.out() if isinstance(h, Hard) else h
            yield f'{n}_{i}', 'g_' + n + ':' + painter, np.asarray(v) * SMALL + den(n), q, None, n
