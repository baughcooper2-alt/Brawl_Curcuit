"""Kurenai's meshes: each part is (name, painter, vertices, faces, triangles to keep, weight rule)."""
import numpy as np

from anatomy import *
from forms import curve
from sdf import *
from solid import Hard, around

TAU = 2 * np.pi
S = lambda fn, f: Shape(fn, f.lo, f.lo + f.vox * (f.n - 1))
MOUTH_X = np.array([0.0, 0.010, 0.022, 0.034, 0.046, 0.057, 0.066])
MOUTH_Z = np.array([0.8130, 0.8105, 0.8105, 0.8140, 0.8200, 0.8285, 0.8385])
NOSE0, NOSE0_R = A(0, -0.1900, 0.8400), (0.0190, 0.0165, 0.0135)


# =====================================================================================================================
# Head
# =====================================================================================================================
def _skull(p):
    d = ell((0, 0.012, 0.888), (0.104, 0.102, 0.082))(p)
    for sx in (1, -1):
        d = smin(d, ell((0.054 * sx, -0.022, 0.842), (0.056, 0.064, 0.046))(p), 0.035)          # cheeks
    d = smin(d, cone((0, -0.060, 0.828), (0, -0.152, 0.8230), 0.0500, 0.0265)(p), 0.034)           # a fox's long, narrow muzzle
    return smin(d, cone((0, -0.070, 0.866), (0, -0.176, 0.8400), 0.0270, 0.0150)(p), 0.022)       # its bridge


def lock(a, b, r, bend=(0, 0, 0), flat=0.6, side=(0, 1, 0), full=0.42):
    """A big painted-looking lock of fur: broad past its root, then a long clean point (full: where it's broadest)."""
    a, b, bend = V(*a), V(*b), V(*bend)
    ab = b - a
    L2 = float(ab @ ab)
    s = norm(np.asarray(side, float) - np.asarray(ab, float) * (np.asarray(side, float) @ ab) / L2).astype(np.float32)

    def fn(p):
        t = np.clip((p - a) @ ab / L2, 0, 1)
        q = p - a - t[:, None] * ab - (4 * t * (1 - t))[:, None] * bend
        q = q + ((1 / flat - 1) * (q @ s))[:, None] * s
        w = np.where(t < full, 0.80 + 0.20 * np.sin(np.pi / 2 * t / full), np.maximum(0, np.cos(np.pi / 2 * (np.maximum(t, full) - full) / (1 - full))) ** 0.85)
        return (np.linalg.norm(q, axis=1) - (r * w + 0.0014)) * flat
    m = r + np.linalg.norm(bend)
    return Shape(fn, np.minimum(a, b) - m, np.maximum(a, b) + m)


_small = lambda p: ((np.asarray(p, np.float32) - HEAD_C) / HEAD_K + HEAD_C).astype(np.float32)
skull = lambda p: _skull(_small(p)) * HEAD_K


def grown(s):
    return Shape(lambda p: s(_small(p)) * HEAD_K, big(s.lo), big(s.hi))


def front(fn, x, z, lo=-0.32, hi=0.0):
    """How far forward a shape is at (x, z)."""
    x, z = np.broadcast_arrays(np.asarray(x, float), np.asarray(z, float))
    sh = x.shape
    x, z = x.reshape(-1), z.reshape(-1)
    lo, hi = np.full(x.shape, float(lo)), np.full(x.shape, float(hi))
    for _ in range(24):
        m = (lo + hi) / 2
        out = fn(np.stack([x, m, z], -1).astype(np.float32)) > 0
        lo, hi = np.where(out, m, lo), np.where(out, hi, m)
    return hi.reshape(sh)


face_y = lambda x, z, fn=skull: front(fn, x, z)
MOUTH0 = np.stack([MOUTH_X, front(_skull, MOUTH_X, MOUTH_Z), MOUTH_Z], 1)
MOUTH = big(MOUTH0)
NOSE, NOSE_R = big(NOSE0), tuple(np.array(NOSE0_R) * HEAD_K)
EAR_W = 0.052


def ear_frame(m):
    base, tip = EAR0[0] * m, EAR0[2] * m
    z = unit(tip - base)
    want = A(0.42 * m[0], -1, 0.02)
    f = norm(want - z * (want @ z))                          # its cup looks ahead and a little out
    return base, np.linalg.norm(tip - base), np.stack([np.cross(f, z), f, z], 1)


def ear_shape(m, grow=1.0, fwd=0.0):
    base, L, R = ear_frame(m)
    b, R = (base + R[:, 1] * fwd).astype(np.float32), R.astype(np.float32)

    def fn(p):
        q = (p - b) @ R
        t = np.clip(q[:, 2] / L, -0.25, 1)
        w = EAR_W * grow * np.power(np.clip(1 - np.maximum(t, 0) ** 1.55, 0, 1), 0.95) + 0.0022
        th = 0.0165 * (1 - 0.55 * np.maximum(t, 0)) * grow
        y = q[:, 1] - 6.0 * q[:, 0] ** 2
        k = np.sqrt((q[:, 0] / w) ** 2 + (y / th) ** 2)
        return np.maximum((k - 1) * np.minimum(w, th), np.abs(q[:, 2] - L * 0.375) - L * 0.625)
    e = A(0.08, 0.05, 0.03)
    return Shape(fn, np.minimum(base, EAR0[2] * m) - e, np.maximum(base, EAR0[2] * m) + e)


# the cheeks' fur, sweeping out and back in long blades: from, the way it goes, how thick, how long
RUFF = [((0.066, 0.016, 0.906), (0.62, 0.58, 0.62), 0.030, 0.118), ((0.072, 0.004, 0.872), (0.90, 0.42, 0.16), 0.036, 0.168), ((0.066, -0.004, 0.842), (0.92, 0.36, -0.12), 0.034, 0.138),
        ((0.058, -0.008, 0.820), (0.82, 0.32, -0.46), 0.028, 0.092), ((0.052, 0.050, 0.880), (0.50, 0.84, 0.34), 0.042, 0.120), ((0.050, 0.050, 0.840), (0.50, 0.84, -0.12), 0.042, 0.114)]
# the crest: one tall lock swept up and back between his ears, smaller ones falling in behind it
CREST = [((-0.010, -0.050, 0.925), (0.034, 0.100, 1.085), 0.042, 0.022), ((-0.028, -0.026, 0.935), (-0.030, 0.118, 1.050), 0.036, 0.018), ((0.026, -0.022, 0.935), (0.052, 0.120, 1.020), 0.034, 0.014),
         ((0.0, 0.030, 0.935), (-0.004, 0.176, 0.998), 0.046, 0.014), ((0.0, 0.066, 0.890), (0.010, 0.186, 0.900), 0.048, 0.008), ((0.0, 0.066, 0.850), (0.0, 0.160, 0.820), 0.044, 0.004)]


def head():
    f = Field((-0.275, -0.250, 0.70), (0.275, 0.21, 1.190), 0.0034)
    f._op(S(skull, f), lambda a, b: b, 0)
    f.add(cone((0, 0.012, 0.735), (0, 0.004, 0.825), 0.050, 0.058), 0.02)
    f.add(grown(cone((0, -0.060, 0.800), (0, -0.140, 0.8010), 0.032, 0.0170)), 0.014)                        # lower jaw
    G = grown
    for sx, m in SIDES:
        a = lambda p: tuple(np.asarray(p) * m)
        f.add(G(cone(a((0.014, -0.1020, 0.8840)), a((0.050, -0.0960, 0.9080)), 0.0120, 0.0130)), 0.018)      # a sly brow, high at the outside
        f.add(G(cone(a((0.050, -0.0960, 0.9080)), a((0.090, -0.0560, 0.9280)), 0.0130, 0.0050)), 0.022)
        Q = frame((0, 0, 1)) @ np.array([[np.cos(0.36), 0, -np.sin(0.36) * m[0]], [0, 1, 0], [np.sin(0.36) * m[0], 0, np.cos(0.36)]])
        f.cut(G(ell(a(EYE0 + A(0.001, -0.026, -0.003)), (0.0350, 0.030, 0.0205), Q)), 0.006)                  # eye sockets, slanted
        for p0, d, r, ln in RUFF:
            f.add(G(lock(a(p0), a(A(*p0) + norm(d) * ln), r, bend=a((0.004, 0.004, -0.013)), flat=0.60, side=a((-0.35, 1, 0)))), 0.014)
        f.add(G(ear_shape(m)), 0.014)
        f.cut(G(ear_shape(m, 0.80, 0.0150)), 0.004)
        base, L, R = ear_frame(m)
        for u, h, ln, r in ((-0.030, 0.012, 0.060, 0.012), (-0.022, 0.030, 0.058, 0.010), (-0.030, 0.050, 0.046, 0.008), (0.020, 0.004, 0.044, 0.012)):      # white fur inside the inner edge
            s0 = base + R @ A(u * m[0], 0.004, h)
            f.add(G(spike(tuple(s0), tuple(s0 + R @ A(0.016 * m[0] * (1 if u < 0 else -1), 0.010, ln)), r)), 0.006)
        for p, q in zip(MOUTH0, MOUTH0[1:]):
            f.cut(G(cone(a(p), a(q), 0.0030, 0.0030)), 0.003)
        f.add(G(ell(a((0.0715, -0.052, 0.8440)), (0.0070, 0.012, 0.009))), 0.008)                             # the smile's dimple
    for p0, p1, r, up in CREST:
        f.add(G(lock(p0, p1, r, bend=(0, -0.012, up), flat=0.72, side=(1, 0, 0))), 0.014)
    f.add(G(ell(NOSE0, NOSE0_R)), 0.006)
    for sx in (1, -1):
        f.cut(G(ell((0.0105 * sx, NOSE0[1] - 0.0125, NOSE0[2] - 0.0035), (0.0042, 0.0070, 0.0034))), 0.002)
    return f


# =====================================================================================================================
# Tails
# =====================================================================================================================
def tail_at(n, s):
    """Middle and radius of tail n, s 0..TAIL_N."""
    k = np.linspace(0, TAIL_N, 101)
    P, R = curve(TAILS[n], 101), curve(TAIL_W, 101) * FAN[n][3]
    return np.stack([np.interp(s, k, P[:, j]) for j in range(3)], -1), np.interp(s, k, R)


def tail(n, seed):
    s = np.linspace(0, TAIL_N, 26)
    P, R = tail_at(n, s)
    lo, hi = (P - R[:, None]).min(0) - 0.055, (P + R[:, None]).max(0) + 0.055
    f = Field(lo, hi, 0.0046)
    for i in range(25):
        f.add(cone(P[i], P[i + 1], R[i], R[i + 1]), 0.012 if i else 0)
    rng = np.random.default_rng(seed)
    for ring, sv in enumerate((2.5, 3.4)):                          # a few long locks lying along it
        c, r = tail_at(n, sv)
        c2, _ = tail_at(n, min(TAIL_N, sv + 0.1))
        d = norm(c2 - c)
        u = norm(np.cross(d, [0.2, 0.3, 1.0]))
        v = np.cross(d, u)
        for j in range(3):
            a = TAU * (j + 0.5 * (ring % 2) + rng.uniform(-0.12, 0.12)) / 3
            o = u * np.cos(a) + v * np.sin(a)
            ln = (0.105 - 0.008 * ring) * rng.uniform(0.9, 1.15)
            e, r2 = tail_at(n, min(TAIL_N, sv + 0.75))
            f.add(lock(c + o * (r - 0.026), e + o * (r2 + 0.016) + d * 0.036, 0.030, bend=o * 0.004, flat=0.7, side=o), 0.024)
    return f


# =====================================================================================================================
# Hands and feet
# =====================================================================================================================
def hands():
    f = Field((-0.44, -0.13, 0.33), (0.44, 0.09, 0.62), 0.0029)
    for sx, m in SIDES:
        a = lambda p: tuple(np.asarray(p) * m)
        R = np.stack([FWD, PALM, ARM], 1) * m[:, None]
        f.add(cone(a(WRIST - ARM * 0.040), a(WRIST + ARM * 0.004), 0.0290, 0.0265), 0)
        f.add(box(a(WRIST + ARM * 0.036), (0.0470, 0.0215, 0.0390), 0.0205, R), 0.018)
        f.add(ell(a(WRIST + ARM * 0.026 + FWD * 0.022 + PALM * 0.012), (0.018, 0.017, 0.022)), 0.012)          # the thumb's pad
        for n, (_, _, r, _) in FINGERS.items():
            k, j, t = finger(n)
            f.add(cone(a(k - ARM * 0.014), a(j), r * 1.08, r * 0.98), 0.007)
            f.add(ell(a(k - PALM * 0.008), (r * 1.08,) * 3), 0.009)                                   # knuckles
            f.add(cone(a(j), a(t - (t - j) * 0.16), r * 1.0, r * 0.96), 0.004)
            f.add(ell(a(t - (t - j) * 0.20 + PALM * 0.004), (r * 1.02,) * 3), 0.006)                       # its pad
        f.add(cone(a(THUMB[0]), a(THUMB[1]), 0.0185, 0.0158), 0.012)
        f.add(cone(a(THUMB[1]), a(THUMB[2] - (THUMB[2] - THUMB[1]) * 0.14), 0.0152, 0.0142), 0.004)
    return f


def claw(h, at, d, bow, r, ln):
    """A curved claw from inside the flesh to its point."""
    t = np.linspace(0, 1, 8)
    P = at + np.outer(t, d) * ln + np.outer(np.sin(t * np.pi / 2) ** 2, bow) * ln * 0.34
    h.rope(P, r * (1 - t ** 1.7) + 0.0004, 8)


def finger_claws(m):
    out = []
    for n in list(FINGERS) + ['thumb']:
        if n == 'thumb':
            _, j, t = THUMB
            r = 0.0142
        else:
            _, j, t = finger(n)
            r = FINGERS[n][2]
        d = unit(t - j)
        h = Hard()
        claw(h, (t - d * r * 0.55 - PALM * r * 0.30) * m, d * m, PALM * m, r * 0.72, CLAW + r * 0.55)
        out.append((n, h))
    return out


TOES = ((0.072, -0.120, 0.0265), (0.117, -0.142, 0.0295), (0.161, -0.120, 0.0265))


def paw():
    """The left foot: a big soft white paw, three toes, a tuft at the heel."""
    f = Field((0.03, -0.215, -0.004), (0.21, 0.135, 0.190), 0.0031)
    f.add(cone((0.104, 0.022, 0.090), (0.101, 0.014, 0.178), 0.0370, 0.0365), 0)                        # ankle, going up under the wraps
    f.add(ell((0.107, 0.034, 0.050), (0.0410, 0.0460, 0.0480)), 0.026)
    f.add(cone((0.110, 0.000, 0.062), (0.117, -0.080, 0.046), 0.0440, 0.0440), 0.028)
    f.add(ell((0.117, -0.092, 0.040), (0.0600, 0.0500, 0.0410)), 0.018)
    for x, y, r in TOES:
        f.add(cone((x * 0.6 + 0.047, y + 0.050, 0.046), (x, y - 0.012, 0.0340), r * 1.10, r * 1.16), 0.007)
    for x, z, ln in ((0.107, 0.096, 0.042), (0.084, 0.082, 0.032), (0.130, 0.082, 0.034)):
        f.add(spike((x, 0.052, z), (x + (x - 0.107) * 0.6, 0.074 + ln * 0.55, z - ln * 0.60), 0.022), 0.016)
    f.keep(lambda p: -p[:, 2], 0.004)
    return f


def toe_claws(m):
    h = Hard()
    for x, y, r in TOES:
        d = unit(A((x - 0.117) * 1.4, -1, -0.10))
        claw(h, A(x, y - r * 0.92, 0.0390) * m, d * m, A(0, 0, -0.75), 0.0150, 0.062)
    return h


# =====================================================================================================================
# Clothes
# =====================================================================================================================
def torso_fn(p):
    p = np.asarray(p, np.float32)
    d = ell((0, 0.008, 0.686), (0.102, 0.078, 0.070))(p)
    d = smin(d, ell((0, 0.002, 0.596), (0.084, 0.072, 0.082))(p), 0.05)
    d = smin(d, cone((-0.034, 0.012, 0.716), (0.034, 0.012, 0.716), 0.046, 0.046)(p), 0.03)
    return smin(d, cone((0, 0.012, 0.700), (0, 0.010, 0.770), 0.054, 0.048)(p), 0.02)


def edge_x(z):
    """How far from his middle the coat's front edge runs, on his left (+x) and his right: it crosses to his left."""
    return np.interp(z, [0.560, 0.620, 0.700, 0.760], [0.044, 0.030, 0.034, 0.048]), np.interp(z, [0.560, 0.620, 0.700, 0.760], [0.030, 0.028, 0.040, 0.052])


def sleeve_fn(p):
    d = None
    for sx, m in SIDES:
        U = SHOULDER + (ELBOW - SHOULDER) * 0.5
        c = smin(cone(SHOULDER * m, U * m, 0.0480, 0.0455)(p), cone(U * m, ELBOW * m, 0.0455, 0.0420)(p), 0.02)
        c = smin(c, cone(ELBOW * m, (ELBOW + ARM * 0.075) * m, 0.0420, 0.0390)(p), 0.02)
        d = c if d is None else np.minimum(d, c)
    return d


def sleeve_folds(p):
    q = np.stack([np.abs(p[:, 0]), p[:, 1], p[:, 2]], 1)
    t = (q - SHOULDER) @ ARM
    at = np.exp(-((t - 0.140) / 0.036) ** 2) + 0.5 * np.exp(-((t - 0.07) / 0.03) ** 2)
    return 0.0034 * np.sin(t * 215 + 2.6 * np.sin(p[:, 1] * 46 + 1.0)) * at


def under():
    """The dark red shirt in the coat's opening, and the black sleeves."""
    f = Field((-0.29, -0.12, 0.50), (0.29, 0.13, 0.80), 0.0036)

    def fn(p):
        d = smax(torso_fn(p) - 0.002, 0.548 - p[:, 2], 0.003)
        return smin(d, sleeve_fn(p) - sleeve_folds(p), 0.014)
    f._op(S(fn, f), lambda a, b: b, 0)
    for sx, m in SIDES:
        f.cut(cone(tuple((ELBOW + ARM * 0.098) * m), tuple((ELBOW + ARM * 0.15) * m), 0.046, 0.046), 0.004)
    return f


def coat_fn(p):
    p = np.asarray(p, np.float32)
    d = torso_fn(p) - 0.0150
    for sx, m in SIDES:
        d = smin(d, cone(A(0.040, 0.012, 0.726) * m, (SHOULDER + A(-0.012, 0, 0.004)) * m, 0.043, 0.050)(p), 0.03)
    a = np.arctan2(p[:, 0], -p[:, 1])
    w = np.sin(p[:, 2] * 120 + 2.4 * np.sin(a * 2.3 + 0.6) + a)
    return d - 0.0022 * w * smooth(0.68, 0.60, p[:, 2])


def coat():
    """The white sleeveless coat, down to the belt."""
    f = Field((-0.18, -0.12, 0.54), (0.18, 0.13, 0.80), 0.0036)

    def fn(p):
        d = coat_fn(p)
        el, er = edge_x(p[:, 2])
        gap = np.maximum(np.where(p[:, 0] > 0, p[:, 0] - el, -p[:, 0] - er), p[:, 1])                 # the open front
        d = smax(d, -gap, 0.003)
        d = smax(d, np.abs(p[:, 0]) - 0.128, 0.004)
        return smax(d, 0.560 - p[:, 2], 0.004)
    f._op(S(fn, f), lambda a, b: b, 0)
    return f


def skirt():
    """The coat below the belt: a panel a side."""
    h = Hard()
    for a0, a1 in (OPEN, (360 - OPEN[1], 360 - OPEN[0])):
        deg, t = np.linspace(a0, a1, 33), np.linspace(0, 1, 15)
        g = skirt_at(deg[None, :], t[:, None])
        e = (deg - a0) if a0 < 90 else (a1 - deg)
        o = g * A(1, 1, 0)
        o = o / np.linalg.norm(o, axis=2, keepdims=True)
        b = (a1 - deg) if a0 < 90 else (deg - a0)
        g = g + o * ((0.014 * np.exp(-(e / 14) ** 2) + 0.040 * np.exp(-(b / 22) ** 2))[None] * t[:, None] ** 1.5)[..., None]      # the corners kick out
        h.sheet(g, 0.0066)
    return h


def pants_fn(p):
    p = np.asarray(p, np.float32)
    q = np.stack([np.abs(p[:, 0]), p[:, 1], p[:, 2]], 1)
    d = ell((0, 0.006, 0.530), (0.092, 0.078, 0.060))(p)
    leg = cone(HIP + A(0.004, 0.002, -0.01), HIP + (KNEE - HIP) * 0.55, 0.0620, 0.0720)(q)
    leg = smin(leg, ell(KNEE + A(0.004, 0.002, -0.022), (0.0800, 0.0800, 0.0800))(q), 0.05)                       # ballooning over the knee
    d = smin(d, leg, 0.014)
    a = np.arctan2(q[:, 0] - KNEE[0], -q[:, 1])
    z = p[:, 2]
    low, mid = smooth(0.285, 0.215, z), np.exp(-((z - 0.36) / 0.07) ** 2)
    pleat = 0.0050 * np.sin(a * 8 + 1.2 * np.sin(z * 30)) * low + 0.0034 * np.sin(a * 5 + z * 46) * mid                 # gathered at the bottom
    return d - pleat


def pants():
    f = Field((-0.20, -0.11, 0.16), (0.20, 0.11, 0.60), 0.0038)
    f._op(S(lambda p: smax(pants_fn(p), p[:, 2] - 0.572, 0.003), f), lambda a, b: b, 0)
    return f


SHIN = np.array([A(0.099, 0.004, 0.215), A(0.102, 0.012, 0.165), A(0.104, 0.018, 0.118)])


def wraps(m):
    """White bandage round the shin, each turn over the last."""
    h = Hard()
    P = curve(SHIN, 40)
    ax = unit(SHIN[-1] - SHIN[0])
    R = frame(ax)
    prof = []
    L = np.linalg.norm(SHIN[-1] - SHIN[0])
    for i in range(6):
        z = L * i / 6
        r = 0.0440 - 0.0022 * i + (0.0045 if i == 0 else 0)
        prof += [(r + 0.0022, z), (r + 0.0050, z + L / 6 * 0.55), (r + 0.0026, z + L / 6 * 0.96)]
    v, n, k = [], 26, len(prof)
    for r, z in prof:
        for j in range(n):
            a = TAU * j / n
            v.append(SHIN[0] + ax * (z + 0.0055 * np.sin(a + 0.6) + 0.003 * np.sin(2 * a)) + (R[:, 0] * np.cos(a) + R[:, 1] * np.sin(a)) * r)
    q = [[i * n + j, i * n + (j + 1) % n, (i + 1) * n + (j + 1) % n, (i + 1) * n + j] for i in range(k - 1) for j in range(n)]
    h.put(np.array(v) * m, q)
    return h


# --- scarf, beads -----------------------------------------------------------------------------------------------------------
def scarf():
    """Two fat turns round his neck, and a fold across the front."""
    f = Field((-0.13, -0.135, 0.68), (0.13, 0.13, 0.84), 0.0036)
    a = np.linspace(0, TAU, 33)
    for z0, tilt, rx, ry, r, w in ((0.7440, 0.020, 0.074, 0.070, 0.0280, 0.3), (0.7740, 0.013, 0.063, 0.060, 0.0250, 1.8)):
        c = np.stack([np.sin(a) * rx, -np.cos(a) * ry + 0.004, z0 - tilt * np.cos(a) + 0.006 * np.sin(a + w)], 1)
        for p, q in zip(c, c[1:]):
            f.add(cone(p, q, r, r), 0.004)
    f.add(cone((-0.060, -0.052, 0.752), (0.044, -0.076, 0.722), 0.0230, 0.0200), 0.010)
    f.add(cone((0.0, 0.078, 0.748), (0.0, 0.094, 0.756), 0.0300, 0.0260), 0.012)                             # the knot behind

    def crease(p):
        an = np.arctan2(p[:, 0], -p[:, 1])
        return 0.0034 * np.sin(p[:, 2] * 330 + 2.4 * np.sin(an * 2 + 0.7) + 1.6 * an) * (0.6 + 0.4 * np.sin(an * 3 + 1))
    f.d = np.clip(f.d - crease(np.stack(np.meshgrid(*[f.lo[i] + f.vox * np.arange(f.n[i]) for i in range(3)], indexing='ij'), -1).reshape(-1, 3)).reshape(f.d.shape), -f.far, f.far).astype(np.float32)
    return f


def ribbon(pts, w0, w1, n=16, m=6, tip=0.03, wave=0.006, side=None, notch=0.0):
    """A hanging strip of cloth: a grid down pts, w0 to w1 half wide, ending in a point (or a notch)."""
    P = curve(np.asarray(pts, float), n)
    T = np.gradient(P, axis=0)
    T /= np.linalg.norm(T, axis=1, keepdims=True)
    s = np.broadcast_to(A(1, 0, 0) if side is None else np.asarray(side, float), P.shape)
    s = s - T * (s * T).sum(1, keepdims=True)
    s /= np.linalg.norm(s, axis=1, keepdims=True)
    o = np.cross(T, s)
    u, t = np.linspace(-1, 1, m), np.linspace(0, 1, n)
    w = w0 + (w1 - w0) * t
    g = P[:, None] + s[:, None] * (w[:, None] * u[None])[..., None] + o[:, None] * (wave * np.sin(u[None] * 3.6 + 0.6) * (0.3 + 0.7 * t[:, None]))[..., None]
    return g + T[:, None] * ((tip * (1 - np.abs(u))[None] - notch * (1 - np.abs(u))[None]) * smooth(0.55, 1.0, t)[:, None])[..., None]


def scarf_ends():
    h = Hard()
    for n, P in SCARF.items():
        g = ribbon(P, 0.024, 0.044, 18, 7, 0.036, 0.009)
        h.sheet(g, 0.0060)
    return h


def bead_line():
    """Where the beads hang: over the scarf's foot, low on his chest."""
    a = np.linspace(0, TAU, 129)[:-1]
    c = np.cos(a)
    x, z = np.sin(a) * 0.105, 0.728 - 0.022 * (1 + c) + 0.018 * (1 - c) * 0.5
    y = -c * np.where(c > 0, 0.098, 0.084) + 0.008
    P = np.stack([x, y, z], 1)
    fn = lambda p: np.minimum(coat_fn(p), SCARF_FN(p))
    q, _ = project(fn, P, 0.0170, 10)
    q = np.where(np.linalg.norm(q - P, axis=1, keepdims=True) < 0.05, q, P)
    for _ in range(6):
        q = 0.5 * q + 0.25 * (np.roll(q, 1, 0) + np.roll(q, -1, 0))
    return q


SCARF_FN = None
BEADS = 15


def beads():
    global SCARF_FN
    SCARF_FN = scarf().fn()
    P = bead_line()
    P = np.concatenate([P, P[:1]])
    s = np.r_[0, np.cumsum(np.linalg.norm(np.diff(P, axis=0), axis=1))]
    at = lambda u: np.array([np.interp(u % s[-1], s, P[:, k]) for k in range(3)])
    big_, small = Hard(), Hard()
    step = s[-1] / BEADS
    R = step * 0.445
    ball = [(R * np.sin(t), -R * np.cos(t)) for t in np.linspace(0, np.pi, 11)]
    ball[0] = ball[-1] = None
    ball = [(0, -R)] + ball[1:-1] + [(0, R)]
    for i in range(BEADS):
        t = unit(at((i + 0.01) * step + 0.004) - at(i * step - 0.004 + s[-1]))
        big_.tube(ball, at(i * step), frame(t), 16)
        c = at((i + 0.5) * step)
        t = unit(at((i + 0.5) * step + 0.004) - at((i + 0.5) * step - 0.004))
        r = R * 0.34
        small.tube([(0, -r)] + [(r * 1.15 * np.sin(q), -r * np.cos(q)) for q in np.linspace(0.5, np.pi - 0.5, 5)] + [(0, r)], c, frame(t), 8)
    return big_, small


# --- armour ------------------------------------------------------------------------------------------------------------------
def shoulder_guard(m):
    """A leather cap over the shoulder, a broad gold rim at its foot."""
    lea, gold = Hard(), Hard()
    ax = unit(ELBOW - SHOULDER)
    o = unit(-PALM + ax * (PALM @ ax))
    s = np.cross(ax, o)
    th = np.linspace(-np.pi, np.pi, 29)
    rows = []
    for z, r in ((-0.044, 0.030), (-0.036, 0.0455), (-0.020, 0.0540), (0.004, 0.0580), (0.030, 0.0600), (0.052, 0.0615)):
        d = o[None] * np.cos(th)[:, None] + s[None] * np.sin(th)[:, None]
        up = 0.5 + 0.5 * np.cos(th)                                     # (short in the armpit)
        rows.append(SHOULDER + ax * (z * np.where(z > 0, 0.45 + 0.55 * up, 1) + 0.010 * (1 - up) * (z < 0))[:, None] + d * r)
    g = np.array(rows) * m
    lea.sheet(g if sum(m) < 3 else g[:, ::-1], 0.0060)
    rim = g[-1][:-1]
    gold.strap(np.array(rows[-1][:-1]) * m, np.array(d[:-1]) * m, 0.0125, 0.0070, closed=True)
    gold.rope(np.array(rows[-1][:-1] + ax * 0.0120 + d[:-1] * 0.004) * m, 0.0042, 6, closed=True)
    lea.strap(np.array(rows[2][:-1] + d[:-1] * 0.002) * m, np.array(d[:-1]) * m, 0.0060, 0.0040, closed=True)
    return lea, gold


BRACER = (0.074, 0.126)                    # along the forearm


def bracer(m):
    """Gold cuff over black leather, a red band above it, the sleeve's dark point hanging behind."""
    gold, lea, red, pt = Hard(), Hard(), Hard(), Hard()
    ax = unit(WRIST - ELBOW)
    o = unit(-PALM + ax * (PALM @ ax))
    F = np.stack([np.cross(o, ax), o, ax], 1) * m[:, None]
    a, b = BRACER
    c = ELBOW * m
    flip = m[0] < 0

    def lathe(h, prof, seg=30):
        k = Hard()
        k.tube(prof, c, F, seg)
        v, f = k.out()
        h.put(v, [q[::-1] for q in f] if flip else f)
    lathe(gold, [(0.0400, a), (0.0475, a), (0.0500, a + 0.003), (0.0500, a + 0.010), (0.0470, a + 0.013), (0.0462, a + 0.020)])
    lathe(lea, [(0.0462, a + 0.012), (0.0466, a + 0.040)])
    lathe(gold, [(0.0462, b - 0.020), (0.0480, b - 0.013), (0.0530, b - 0.009), (0.0540, b - 0.002), (0.0520, b + 0.002), (0.0400, b + 0.002)])
    lathe(lea, [(0.0400, b - 0.010), (0.0290, b - 0.004), (0.0265, b - 0.004)])
    for t in np.linspace(0, TAU, 5)[:-1] + 0.4:                              # scrollwork: four raised curls round it
        for k in (1, -1):
            u = np.linspace(0, 1, 12)
            r = 0.0088 * (1 - 0.62 * u)
            an = u * 5.0
            x, z = k * (0.0100 - r * np.cos(an) * 1.0), k * r * np.sin(an)
            q = np.stack([np.sin(t + x / 0.047) * 0.0474, np.cos(t + x / 0.047) * 0.0474, (a + b) / 2 - 0.0015 + z], 1)
            gold.rope(c + q @ F.T, 0.0023 * (1 - 0.4 * u), 5)
    lathe(red, [(0.0405, a - 0.034), (0.0432, a - 0.034), (0.0438, a - 0.020), (0.0432, a - 0.006), (0.0405, a - 0.006)])
    g = []
    for t in np.linspace(0, 1, 7):                                            # the point: hangs from the under side of the forearm
        w = 0.80 * (1 - t) ** 0.8 + 0.03
        z0, r = a - 0.040 + 0.020 * t, 0.0420 + 0.060 * t
        g.append([(np.sin(np.pi + w * u) * (0.042 + (r - 0.042) * 0.4), np.cos(np.pi + w * u) * r, z0 + 0.034 * (1 - t) * (0.5 + 0.5 * v)) for u, v in ((-1, 0), (-0.5, 0.3), (0, 0.5), (0.5, 0.3), (1, 0))])
    g = (c + np.array(g) @ F.T)
    pt.sheet(g, 0.0055)
    return gold, lea, red, pt


# --- belt and what hangs on it ---------------------------------------------------------------------------------------------------
def facing(out, up=(0, 0, 1)):
    out = unit(out)
    x = unit(np.cross(up, out))
    return np.stack([x, np.cross(out, x), out], 1)


def hull_fn(q):
    return np.minimum(np.minimum(coat_fn(q), pants_fn(q)), torso_fn(q) - 0.012)


def frame_buckle(h, c, R, w, z, r):
    h.rope(np.array([c + R @ A(x, y, 0) for x, y in ((-w, -z), (0, -z), (w, -z), (w, 0), (w, z), (0, z), (-w, z), (-w, 0))]), r, 4, closed=True)


def belt():
    lea, gold, dark = Hard(), Hard(), Hard()
    p, g = around(hull_fn, BELT_Z, 44, 0.0030)
    lea.strap(p, g, 0.0185, 0.0075, closed=True)
    y = p[np.abs(p[:, 0]).argmin() if p[0, 1] < 0 else 0, 1]
    y = p[:, 1].min()
    R = facing(A(0.03, -1, 0))
    c = A(0.006, y - 0.0085, BELT_Z)
    gold.bevel_box(c + A(0, 0, 0.0225), (0.0270, 0.0042, 0.0048), None, 0.0022)
    gold.bevel_box(c - A(0, 0, 0.0225), (0.0270, 0.0042, 0.0048), None, 0.0022)
    for s in (1, -1):
        gold.bevel_box(c + A(0.0235 * s, 0, 0), (0.0048, 0.0044, 0.0260), None, 0.0022)
    gold.bevel_box(c + A(-0.006, -0.003, 0), (0.0190, 0.0026, 0.0028), None, 0.0016)                    # its pin
    # the gold square his tassel hangs from
    i = np.linalg.norm(p - A(-0.082, -0.085, BELT_Z), axis=1).argmin()
    q, n = p[i] + g[i] * 0.0115, g[i]
    R = facing(n)
    lea.bevel_box(q - A(0, 0, -0.004), (0.0125, 0.0040, 0.0225), R[:, [0, 2, 1]], 0.002)
    gold.bevel_box(q + n * 0.003 - A(0, 0, 0.026), (0.0185, 0.0070, 0.0185), R[:, [0, 2, 1]], 0.0028)
    dark.bevel_box(q + n * 0.0085 - A(0, 0, 0.026), (0.0125, 0.0030, 0.0125), R[:, [0, 2, 1]], 0.0014)
    k = np.array([(0, 0.0075, 0), (0.0055, 0, 0), (0, -0.0075, 0), (-0.0055, 0, 0), (0, 0, 0.003)])
    gold.put((k + A(0, 0, 0.0114)) @ R.T + q - A(0, 0, 0.026), [[3, 2, 4], [2, 1, 4], [1, 0, 4], [0, 3, 4]])
    for a in (0.72, 0.95):                                                    # keepers on the strap
        j = np.abs(np.arctan2(p[:, 0], -p[:, 1]) - a * 0.8).argmin()
        lea.bevel_box(p[j] + g[j] * 0.0075, (0.0050, 0.0035, 0.0215), facing(g[j])[:, [0, 2, 1]], 0.0014)
    return lea, gold, dark


def pouch():
    """The leather bag on his right hip."""
    lea, brass = Hard(), Hard()
    n = unit(A(-1.0, -0.16, 0.03))
    R = facing(n)[:, [0, 2, 1]]                                                  # x along the hip, y out, z up
    c = A(-0.146, -0.008, 0.528)
    P = lambda x, y, z: c + R @ A(x, y, z)
    lea.bevel_box(P(0, 0, -0.004), (0.0430, 0.0225, 0.0370), R, 0.0085)
    w = np.linspace(-0.0465, 0.0465, 7)
    prof = [(-0.024, 0.030), (-0.010, 0.0385), (0.012, 0.0370), (0.0255, 0.0280), (0.0285, 0.0100), (0.0280, -0.0060)]     # the flap: over the top, down the front
    lea.sheet(np.array([[P(x, y, z - (0.004 * np.cos(x * 34) if k == 5 else 0)) for x in w] for k, (y, z) in enumerate(prof)]), 0.0060)
    q = np.array([P(0, y + 0.004, z + 0.002) for y, z in prof] + [P(0, 0.0290, -0.030)])
    m_ = np.array([R @ unit(A(0, y, z)) for y, z in ((-0.3, 1), (0, 1), (0.4, 1), (1, 0.6), (1, 0.1), (1, 0), (1, 0))])
    lea.strap(q, m_, 0.0085, 0.0032)
    frame_buckle(brass, P(0, 0.0355, -0.009), R[:, [0, 2, 1]], 0.0125, 0.0105, 0.0026)
    for x in (-0.034, 0.034):
        brass.tube([(0.0036, 0), (0.0030, 0.0022), (0, 0.0030)], P(x, 0.0310, -0.001), facing(R[:, 1]), 8)
    return lea, brass


def braid(h, P, r, turns=0.0125, strand=0.62):
    """A plait: three strands over each other along P."""
    s = np.r_[0, np.cumsum(np.linalg.norm(np.diff(P, axis=0), axis=1))]
    n = int(s[-1] / 0.0030)
    u = np.linspace(0, s[-1], n)
    Q = np.stack([np.interp(u, s, P[:, k]) for k in range(3)], 1)
    T = np.gradient(Q, axis=0)
    T /= np.linalg.norm(T, axis=1, keepdims=True)
    x = np.cross(T, A(0.2, 1.0, 0.1))
    x /= np.linalg.norm(x, axis=1, keepdims=True)
    y = np.cross(T, x)
    for k in range(3):
        a = TAU * (u / (turns * 3) + k / 3)
        h.rope(Q + x * (np.sin(a) * r)[:, None] + y * (np.sin(2 * a) * r * 0.45)[:, None], r * strand, 5)


def tassel():
    red, gold = Hard(), Hard()
    P = curve(np.array(TASSEL), 60)
    braid(red, P[:44], 0.0078)
    d = unit(P[46] - P[42])
    F = frame(d)
    gold.tube([(0.006, -0.004), (0.0125, -0.004), (0.0135, 0.0), (0.0135, 0.008), (0.0125, 0.012), (0.006, 0.012)], P[44], F, 14)
    for i in range(9):
        a = TAU * i / 9
        o = F[:, 0] * np.cos(a) + F[:, 1] * np.sin(a)
        r = 0.008 if i % 2 else 0.005
        t = np.linspace(0, 1, 6)
        red.rope(P[44] + d * 0.008 + np.outer(t, d) * 0.040 + np.outer(r + 0.006 * t, o), 0.0048 * (1 - 0.65 * t ** 2), 5)
    return red, gold


def chest_rope():
    """The plaited red cord from under the beads to the belt."""
    h = Hard()
    x = np.array([0.020, 0.034, 0.046, 0.052])
    z = np.array([0.690, 0.655, 0.615, 0.578])
    y = front(lambda q: np.minimum(coat_fn(q), torso_fn(q) - 0.002), x, z) - 0.0065
    braid(h, curve(np.stack([x, y, z], 1), 50), 0.0070)
    return h


def sash():
    """The long red cloth, its gold-edged foot, and the short strap over it with its gold end."""
    cl, strap, gold = Hard(), Hard(), Hard()
    g = ribbon(SASH, 0.027, 0.046, 22, 9, 0.048, 0.010)
    cl.sheet(g, 0.0060)
    top = curve(np.array(SASH), 40)
    g2 = ribbon(top[:20:3] + A(0.010, -0.0135, 0), 0.0150, 0.0175, 10, 5, 0.018, 0.001)
    strap.sheet(g2, 0.0050)
    e = np.concatenate([g2[-3:, 0], g2[-1][1:-1], g2[::-1][:3, -1]])
    gold.rope(e + A(0, -0.0015, 0), 0.0036, 6)
    return cl, strap, gold


# --- the sword -----------------------------------------------------------------------------------------------------------------
def sword_frame():
    return np.stack([np.cross(SWORD_SIDE, SWORD_DIR), SWORD_SIDE, SWORD_DIR], 1)          # x across the flat, y the edge, z to the pommel


def bow(z):
    """The blade's gentle curve: how far it leans to its back at z (0 at the guard, down to -BLADE)."""
    return -0.030 * (np.asarray(z, float) / BLADE) ** 2 * -1


def oval(h, rows, c, R, seg=16):
    """A tube with oval sections: rows of (half x, half y, z, y middle)."""
    v = []
    for a, b, z, y0 in rows:
        t = np.arange(seg) * TAU / seg
        v += list(np.stack([a * np.cos(t), b * np.sin(t) + y0, np.full(seg, z)], 1))
    n = len(rows)
    f = [[i * seg + j, i * seg + (j + 1) % seg, (i + 1) * seg + (j + 1) % seg, (i + 1) * seg + j] for i in range(n - 1) for j in range(seg)]
    f += [list(range(seg))[::-1], [(n - 1) * seg + j for j in range(seg)]]
    h.put(np.array(v) @ R.T + c, f)


def sheath():
    bl, gold = Hard(), Hard()
    R = sword_frame()
    z = -np.linspace(0.004, BLADE + 0.012, 18)
    oval(bl, [(0.0125, 0.0215 - 0.0020 * (-q / BLADE), q, bow(q)) for q in z], MOUTH_AT, R)
    foot = -np.linspace(BLADE - 0.062, BLADE + 0.022, 6)
    oval(gold, [(0.0148 if i < 5 else 0.0115, 0.0228 if i < 5 else 0.0175, q, bow(q)) for i, q in enumerate(foot)], MOUTH_AT, R)
    oval(gold, [(0.0152, 0.0240, q, 0) for q in (-0.002, -0.022)], MOUTH_AT, R)
    oval(gold, [(0.0146, 0.0232, q, bow(q)) for q in (-0.085, -0.094)], MOUTH_AT, R)
    return bl, gold


def sheath_cord():
    """Red cord tying the sheath to his belt."""
    h = Hard()
    R = sword_frame()
    for z in (-0.050, -0.058, -0.066):
        t = np.arange(14) * TAU / 14
        h.rope(MOUTH_AT + np.stack([0.0165 * np.cos(t), 0.0255 * np.sin(t) + bow(z), np.full(14, z)], 1) @ R.T, 0.0042, 5, closed=True)
    a = MOUTH_AT + R @ A(-0.014, 0, -0.058)
    h.rope(curve(np.array([a, a + A(-0.016, 0.0, 0.026), A(0.106, -0.030, BELT_Z)]), 8), 0.0050, 6)
    b = MOUTH_AT + R @ A(0.016, 0.012, -0.060)
    for k in range(4):
        t = np.linspace(0, 1, 6)
        h.rope(b + np.outer(t, A(0.004 * k - 0.006, 0.012 + 0.004 * k, -0.075)), 0.0046 * (1 - 0.6 * t ** 2), 5)
    return h


def sword():
    """Blade, guard, grip: in their place in the sheath."""
    steel, gold, wrap = Hard(), Hard(), Hard()
    R = sword_frame()
    n = 20
    z = -np.linspace(0, BLADE, n)
    v = []
    for i, q in enumerate(z):
        w = 0.0192 * (1 - 0.20 * i / n)
        y0 = bow(q)
        k = 1.0 if i < n - 2 else (0.72 if i == n - 2 else 0.02)
        v += [(0, y0 + w * (2 * k - 1), q), (0.0044 * k, y0 - w * 0.15, q), (0.0022 * k, y0 - w, q), (-0.0022 * k, y0 - w, q), (-0.0044 * k, y0 - w * 0.15, q)]
    f = [[i * 5 + j, i * 5 + (j + 1) % 5, (i + 1) * 5 + (j + 1) % 5, (i + 1) * 5 + j] for i in range(n - 1) for j in range(5)] + [[4, 3, 2, 1, 0], [(n - 1) * 5 + j for j in range(5)]]
    steel.put(np.array(v) @ R.T + MOUTH_AT, f)
    seg = 8                                                                  # an eight-sided guard, its rim raised
    t = (np.arange(seg) + 0.5) * TAU / seg
    c = lambda r, q: np.stack([r * 0.82 * np.cos(t), r * np.sin(t), np.full(seg, q)], 1)
    rows = np.concatenate([c(0.014, 0.0005), c(0.036, 0.0005), c(0.0400, 0.003), c(0.0400, 0.011), c(0.0370, 0.0135), c(0.0320, 0.0135), c(0.0310, 0.0110), c(0.014, 0.0110)])
    gold.put(rows @ R.T + MOUTH_AT, [[k * seg + i, k * seg + (i + 1) % seg, (k + 1) * seg + (i + 1) % seg, (k + 1) * seg + i] for k in range(7) for i in range(seg)])
    oval(gold, [(0.0140, 0.0185, q, 0) for q in (0.010, 0.027)], MOUTH_AT, R)
    oval(wrap, [(0.0118 + 0.0008 * np.cos(q * 40), 0.0158 + 0.0008 * np.cos(q * 40), q, 0) for q in np.linspace(0.020, GRIP - 0.004, 12)], MOUTH_AT, R)
    oval(gold, [(0.0142, 0.0185, GRIP - 0.022, 0), (0.0148, 0.0195, GRIP - 0.008, 0), (0.0140, 0.0185, GRIP + 0.004, 0), (0.0095, 0.0130, GRIP + 0.009, 0)], MOUTH_AT, R)
    return steel, gold, wrap


# =====================================================================================================================
def parts():
    out = []

    def field(name, painter, f, tris, w, m=None):
        v, q = f.mesh()
        q = q.tolist()
        out.append((name, painter, v if m is None else v * m, q if m is None or m[0] > 0 else [x[::-1] for x in q], tris, w))

    def hard(name, painter, h, w):
        v, q = h.out()
        out.append((name, painter, v, q, None, w))

    field('body', 'head', head(), 9000, 'neck')
    for i, n in enumerate(TAILS):
        field('T_' + n, 'tail:' + n, tail(n, 4 + i), 1700, 'tail:' + n)
    field('hands', 'hand', hands(), 5200, 'hands')
    field('under', 'under', under(), 3000, 'under')
    field('coat', 'coat', coat(), 2600, 'torso')
    field('pants', 'pants', pants(), 3600, 'pants')
    field('scarf', 'scarf', scarf(), 2400, 'chest')
    hard('skirt', 'skirt', skirt(), 'skirt')
    hard('scarf_ends', 'scarf', scarf_ends(), 'scarf')
    pw = paw()
    for s, m in (('.l', A(1, 1, 1)), ('.r', MIRROR)):
        field('paw' + s, 'paw', pw, 2100, 'paw' + s, m)
        hard('toeclaws' + s, 'claw', toe_claws(m), 'toes' + s)
        for n, h in finger_claws(m):
            hard('claw_' + n + s, 'claw', h, n + '2' + s)
        hard('wraps' + s, 'wrap', wraps(m), 'lowerleg' + s)
        a, b = shoulder_guard(m)
        hard('guard' + s, 'leather', a, 'guard' + s)
        hard('guard_gold' + s, 'gold', b, 'guard' + s)
        a, b, c, d = bracer(m)
        hard('bracer' + s, 'gold', a, 'lowerarm' + s)
        hard('bracer_in' + s, 'leather', b, 'lowerarm' + s)
        hard('armband' + s, 'armband', c, 'lowerarm' + s)
        hard('sleeve_point' + s, 'dark', d, 'lowerarm' + s)
    h = Hard()
    for sx, m in SIDES:
        a = np.linspace(0, np.pi * 0.62, 9)
        h.tube([(EYE_R * np.sin(t), EYE_R * np.cos(t)) for t in a], EYE * m, frame(unit(A(0.30 * sx, -1, 0.0))), 20)
    hard('eyes', 'eyes', h, 'head')
    a, b = beads()
    hard('beads', 'bead', a, 'chest')
    hard('bead_red', 'redbead', b, 'chest')
    a, b, c = belt()
    hard('belt', 'leather', a, 'hips')
    hard('buckle', 'gold', b, 'hips')
    hard('charm', 'dark', c, 'hips')
    a, b = pouch()
    hard('pouch', 'leather', a, 'hips')
    hard('pouch_brass', 'gold', b, 'hips')
    a, b = tassel()
    hard('tassel', 'cord', a, 'strip:chain_tassel')
    hard('tassel_gold', 'gold', b, 'strip:chain_tassel')
    hard('chest_rope', 'cord', chest_rope(), 'torso')
    a, b, c = sash()
    hard('sash', 'sash', a, 'strip:sash')
    hard('sash_strap', 'leather', b, 'strip:sash')
    hard('sash_gold', 'gold', c, 'strip:sash')
    a, b = sheath()
    hard('sheath', 'sheath', a, 'sheath')
    hard('sheath_gold', 'gold', b, 'sheath')
    hard('sheath_cord', 'cord', sheath_cord(), 'sheath')
    a, b, c = sword()
    hard('blade', 'steel', a, 'sword')
    hard('hilt', 'gold', b, 'sword')
    hard('grip', 'grip', c, 'sword')
    return out
