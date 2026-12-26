"""Briggs's meshes: each part is (name, painter, vertices, faces, triangles to keep, weight rule)."""
import functools

import numpy as np

import gadgets
from anatomy import *
from forms import curve
from sdf import *
from solid import Hard, around

TAU = 2 * np.pi
S = lambda fn, f: Shape(fn, f.lo, f.lo + f.vox * (f.n - 1))
turn_x = lambda d: np.array([[1, 0, 0], [0, np.cos(np.radians(d)), -np.sin(np.radians(d))], [0, np.sin(np.radians(d)), np.cos(np.radians(d))]])

# his smirk, middle to corner: across and high (how far forward: the face's own)
MOUTH_X = np.array([0.0, 0.012, 0.030, 0.050, 0.070, 0.088, 0.101, 0.110])
MOUTH_Z = np.array([0.7455, 0.7440, 0.7410, 0.7410, 0.7450, 0.7540, 0.7665, 0.7820])
NOSE, NOSE_R = A(0, -0.240, 0.7930), (0.0335, 0.0290, 0.0240)


# =====================================================================================================================
# Head and fur
# =====================================================================================================================
def skull(p):
    d = ell((0, 0.004, 0.812), (0.150, 0.142, 0.118))(p)
    d = smin(d, ell((0, 0.004, 0.750), (0.146, 0.132, 0.080))(p), 0.04)                    # wide cheeks, no neck
    d = smin(d, ell((0, -0.082, 0.758), (0.112, 0.096, 0.058))(p), 0.030)                  # the long muzzle, tapering to his nose
    d = smin(d, cone((0, -0.120, 0.762), (0, -0.218, 0.778), 0.062, 0.030)(p), 0.040)
    d = smin(d, ell((0, -0.128, 0.735), (0.070, 0.074, 0.036))(p), 0.024)                  # chin
    return d


def face_y(x, z):
    """How far forward his face is at (x, z)."""
    x, z = np.broadcast_arrays(np.asarray(x, float), np.asarray(z, float))
    if x.ndim != 1:
        y = face_y(x.reshape(-1), z.reshape(-1)).reshape(x.shape)
        return y if x.ndim else float(y)
    lo, hi = np.full(x.shape, -0.32), np.full(x.shape, 0.0)
    for _ in range(24):
        m = (lo + hi) / 2
        out = skull(np.stack([x, m, z], -1).astype(np.float32)) > 0
        lo, hi = np.where(out, m, lo), np.where(out, hi, m)
    return hi


MOUTH = np.stack([MOUTH_X, face_y(MOUTH_X, MOUTH_Z), MOUTH_Z], 1)
BROWS = [(A(0.024, -0.134, 0.8290), 0.0115), (A(0.050, -0.136, 0.8430), 0.0140), (A(0.078, -0.126, 0.8570), 0.0140), (A(0.104, -0.104, 0.8640), 0.0100)]


def head():
    f = Field((-0.20, -0.29, 0.655), (0.20, 0.19, 0.955), 0.0030)
    f._op(S(skull, f), lambda a, b: b, 0)
    f.add(ell(NOSE, NOSE_R), 0.004)
    f.add(ell(NOSE + A(0, 0.004, -0.014), (0.018, 0.022, 0.016)), 0.010)
    for sx, m in SIDES:
        a = lambda p: tuple(np.asarray(p) * m)
        f.add(ell(a((0.098, -0.070, 0.768)), (0.036, 0.040, 0.030)), 0.022)                 # cheeks bunched by the smirk
        f.cut(ell(a(EYE + A(0.002, -0.020, -0.001)), (0.0400, 0.032, 0.0275)), 0.010)       # eye sockets
        for (p, r), (q, r2) in zip(BROWS, BROWS[1:]):                                       # a low, slanting brow
            f.add(cone(a(p), a(q), r, r2), 0.022)
        f.add(cone(a((0.040, -0.134, 0.7920)), a((0.092, -0.106, 0.7960)), 0.0075, 0.0080), 0.014)      # the lid under it
        f.cut(ell(a(NOSE + A(0.0145, -0.0235, -0.0040)), (0.0058, 0.0090, 0.0044)), 0.003)  # nostrils
        for p, q in zip(MOUTH, MOUTH[1:]):
            f.cut(cone(a(p), a(q), 0.0040, 0.0040), 0.004)
        f.add(ell(a((0.1155, -0.060, 0.790)), (0.010, 0.016, 0.012)), 0.010)                # the dimple at its end
        for i, (th, z, ln) in enumerate(((58, 0.762, 0.034), (74, 0.735, 0.038), (92, 0.765, 0.034), (112, 0.738, 0.036), (134, 0.765, 0.030), (156, 0.742, 0.030))):   # tufts at his jaw
            u = A(np.sin(np.radians(th)), -np.cos(np.radians(th)), 0)
            q = project(skull, [u * 0.14 + A(0, 0, z)])[0][0] * m
            f.add(spike(tuple(q - u * m * 0.006), tuple(q + u * m * 0.014 + A(0, 0, -ln)), 0.017), 0.012)
    return f


FORE = [(ELBOW + BARREL * 0.012, 0.0985), (ELBOW + BARREL * 0.062 + A(0.010, 0.006, 0.0), 0.1080), (ELBOW + BARREL * 0.116, 0.0890), (WRIST - BARREL * 0.004, 0.0740)]      # a digger's forearm: thick, then in at the wrist


def forearm(p):
    d = None
    for (a, r), (b, q) in zip(FORE, FORE[1:]):
        c = cone(a, b, r, q)(p)
        d = c if d is None else smin(d, c, 0.02)
    return d


def fur():
    """Arms and paws."""
    f = Field((-0.62, -0.17, 0.24), (0.62, 0.22, 0.76), 0.0038)
    Ha = np.stack([FWD, PALM, ARM], 1)
    for sx, m in SIDES:
        a = lambda p: tuple(np.asarray(p) * m)
        f.add(cone(a(SHOULDER + A(-0.05, 0, 0.0)), a(SHOULDER + A(0.05, 0.008, -0.030)), 0.098, 0.102), 0.0)
        f.add(cone(a(SHOULDER + A(0.05, 0.008, -0.030)), a(ELBOW + BARREL * 0.02), 0.100, 0.098), 0.02)
        for (p, q), (p2, q2) in zip(FORE, FORE[1:]):
            f.add(cone(a(p), a(p2), q, q2), 0.02)
        G = frame(BARREL, (0, 1, 0))
        for i in range(11):                                                                 # fur spilling over the cuff
            th = TAU * i / 11 + 0.1
            u = G[:, 0] * np.cos(th) + G[:, 1] * np.sin(th)
            q = ELBOW + BARREL * (0.066 + 0.010 * (i % 2)) + u * 0.096
            f.add(spike(a(q - BARREL * 0.022), a(q + BARREL * 0.036 + u * 0.014), 0.024), 0.016)
        for i, ln in enumerate((0.052, 0.060, 0.046)):                                      # and a rough elbow
            q = ELBOW + A(0.052 + 0.012 * i, 0.062 - 0.030 * i, -0.014 - 0.020 * i)
            f.add(spike(a(q - BARREL * 0.010), a(q + BARREL * ln * 0.5 + unit(A(0.8, 0.7 - 0.5 * i, 0.1)) * ln * 0.55), 0.024), 0.016)
        d = unit(ELBOW - SHOULDER)
        F = frame(d, (0, 1, 0))
        for i in range(9):                                                                  # tufts under the shoulder pad's edge
            th = TAU * i / 9 + 0.2
            u = F[:, 0] * np.cos(th) + F[:, 1] * np.sin(th)
            q = SHOULDER + d * 0.055 + u * 0.094
            f.add(spike(a(q - d * 0.02), a(q + d * 0.050 + u * 0.018), 0.022), 0.016)
        R = Ha * m[:, None]
        f.add(ell(a(WRIST + ARM * 0.004), (0.118, 0.070, 0.070), R), 0.016)                 # the paw: a broad shovel the claws grow from
        for n, (_, _, r, _, _) in FINGERS.items():
            k, j, t = finger(n)
            f.add(cone(a(k - ARM * 0.030), a(j - ARM * 0.004), r * 1.16, r * 1.20), 0.016)
        f.add(ell(a(WRIST + ARM * 0.050 + PALM * 0.040), (0.070, 0.026, 0.026), R), 0.020)  # the pad across the palm
    return f


def claw_path(name, n=11):
    """A claw's middle line and radius: a little thinner at its root, bowed toward the palm, to a point."""
    k, j, _ = finger(name)
    r, ln = FINGERS[name][2], FINGERS[name][4]
    d = unit(j - k)
    t = np.linspace(0, 1, n)
    P = j - d * 0.012 + d * (t * ln)[:, None] + PALM * (0.058 * t ** 1.9 - 0.012 * np.sin(np.pi * t))[:, None] - FWD * (np.sign(FINGERS[name][0]) * 0.016 * t ** 2 if abs(FINGERS[name][0]) > 0.02 else 0 * t)[:, None]
    R = r * np.interp(t, [0, 0.08, 0.22, 0.45, 0.7, 0.88, 1], [0.86, 0.98, 1.0, 0.84, 0.52, 0.24, 0.012])
    return P, R


# =====================================================================================================================
# Clothes
# =====================================================================================================================
def suit_fn(p):
    p = np.asarray(p, np.float32)
    ax = np.abs(p[:, 0])
    q = np.stack([ax, p[:, 1], p[:, 2]], 1)
    d = ell((0, 0.018, 0.620), (0.218, 0.158, 0.150))(p)
    d = smin(d, ell((0, 0.006, 0.490), (0.205, 0.170, 0.140))(p), 0.07)                     # belly
    d = smin(d, ell((0, 0.008, 0.398), (0.200, 0.158, 0.090))(p), 0.05)                     # seat
    d = smin(d, cone((0.05, 0.022, 0.690), SHOULDER + A(-0.02, 0, 0.005), 0.082, 0.098)(q), 0.05)
    leg = cone(HIP + A(0.024, 0, -0.020), KNEE + A(0.006, 0.004, 0.016), 0.112, 0.112)(q)
    leg = smin(leg, ell(KNEE + A(0.006, 0.012, -0.012), (0.116, 0.112, 0.060))(q), 0.03)
    leg = smin(leg, cone(KNEE + A(0.012, 0.020, -0.050), A(0.196, 0.034, 0.160), 0.104, 0.084)(q), 0.03)     # bloused over the boot
    return smin(d, leg, 0.028)


def creases(p):
    q = np.stack([np.abs(p[:, 0]), p[:, 1], p[:, 2]], 1)
    a = np.arctan2(q[:, 0] - 0.18, -q[:, 1])
    low = smooth(0.36, 0.28, p[:, 2])
    k = 0.0050 * np.sin(p[:, 2] * 92 + 2.0 * np.sin(a * 1.7 + 0.8) + 0.8 * a) * low * smooth(0.150, 0.185, p[:, 2])
    b = np.arctan2(p[:, 0], -p[:, 1])
    k = k + 0.0026 * np.sin(p[:, 2] * 70 + 2.4 * np.sin(b * 2.4 + 0.5)) * smooth(0.47, 0.40, p[:, 2]) * (1 - low)
    arm = smooth(0.15, 0.22, q[:, 0]) * smooth(0.56, 0.62, p[:, 2])
    k = k + 0.0030 * np.sin(q[:, 0] * 120 + 2 * np.sin(p[:, 1] * 30)) * arm
    return k + 0.0024 * (fbm(p * 20, 3, 2) - 0.5)


def suit():
    f = Field((-0.33, -0.19, 0.125), (0.33, 0.20, 0.79), 0.0042)

    def fn(p):
        d = suit_fn(p) - creases(p)
        ax = np.abs(p[:, 0])
        fly = np.exp(-(ax / 0.0032) ** 2) * smooth(0.0, -0.05, p[:, 1])                      # the seam down his front
        seam = np.exp(-((ax - 0.020) / 0.0030) ** 2) * smooth(0.0, -0.05, p[:, 1]) * (p[:, 2] < 0.41) * (p[:, 2] > 0.33)
        return smax(d + 0.0028 * np.maximum(fly * (p[:, 2] < 0.45), seam), 0.140 - p[:, 2], 0.004)
    f._op(S(fn, f), lambda a, b: b, 0)
    for sx, m in SIDES:
        f.cut(cone(tuple((SHOULDER + A(0.045, 0.006, -0.026)) * m), tuple((ELBOW + A(0.08, 0, -0.06)) * m), 0.084, 0.10), 0.004)   # the arm holes
    return f


def scarf():
    """A red neckerchief: two loose rolls round his neck and a folded point down his chest."""
    f = Field((-0.24, -0.25, 0.49), (0.24, 0.21, 0.82), 0.0040)
    a = np.linspace(0, TAU, 49)
    for z, rx, ry, r, dip, ph in ((0.756, 0.170, 0.152, 0.0225, 0.112, 0.3), (0.726, 0.186, 0.166, 0.0235, 0.110, 1.6)):
        fr = np.clip(np.cos(a), 0, 1) ** 1.4
        P = np.stack([np.sin(a) * rx, -np.cos(a) * ry - 0.004 - 0.016 * fr, z - dip * fr + 0.006 * np.sin(a * 3 + ph)], 1)
        for i in range(48):
            q = r * (1 + 0.10 * np.sin(a[i] * 5 + ph))
            f.add(cone(P[i], P[i + 1], q, q), 0.006)

    def flap(p):
        """The point: a kite hung from collar to breastbone, bellied out, with folds running to its tip."""
        t = np.clip((0.690 - p[:, 2]) / (0.690 - 0.514), -0.2, 1)
        w = 0.176 * np.clip(1 - t, 0, 1) ** 0.92 + 0.004
        ax = np.abs(p[:, 0])
        y = -0.170 - 0.046 * np.sin(np.clip(t, 0, 1) * np.pi * 0.78) + 1.10 * p[:, 0] ** 2 / 0.40
        v = p[:, 2] - 0.62 * ax
        fold = sum(0.0085 * np.exp(-np.maximum(v - z, 0) / 0.006 - np.maximum(z - v, 0) / 0.030) for z in (0.640, 0.594))     # two folds hung from his shoulders
        fold = -fold + 0.0030 * np.exp(-(ax / 0.010) ** 2) * smooth(0.45, 0.7, t)
        return np.maximum(np.maximum(np.abs(p[:, 1] - y + fold) - 0.0085, (ax - w) * 0.72), p[:, 2] - 0.694 - 0.034 * smooth(0.055, 0.125, ax)) - 0.003
    f._op(Shape(flap, (-0.20, -0.25, 0.500), (0.20, -0.02, 0.745)), lambda a_, b: smin(a_, np.minimum(b, f.far), 0.012))
    for sx, m in SIDES:                                                                     # its two rolled edges
        E = np.array([(0.172, -0.090, 0.716), (0.142, -0.150, 0.670), (0.100, -0.196, 0.618), (0.052, -0.212, 0.574), (0.004, -0.206, 0.524)]) * m
        for p, q in zip(E, E[1:]):
            f.add(cone(tuple(p), tuple(q), 0.0115, 0.0105), 0.010)
    return f


# =====================================================================================================================
# Helmet, cuffs, boots
# =====================================================================================================================
HC = A(0, -0.008, 0.842)                 # the crown's middle, at the brim


def brim_z(p):
    """The brim's own height: up over his eyes, down at the sides and lower behind."""
    a = np.arctan2(p[:, 0], -(p[:, 1] - HC[1]))
    return 0.8390 + 0.0230 * np.cos(a) + 0.0170 * np.cos(2 * a)


def crown_fn(p):
    return ell(HC, (0.153, 0.151, 0.146))(p)


def helmet():
    f = Field((-0.22, -0.24, 0.755), (0.22, 0.21, 1.015), 0.0034)

    def fn(p):
        r = np.hypot(p[:, 0] / 0.196, (p[:, 1] - HC[1]) / 0.190)
        z = brim_z(p)
        shell = smax(crown_fn(p), z - p[:, 2], 0.004)
        a = np.arctan2(p[:, 0], -(p[:, 1] - HC[1]))
        pan = np.minimum(np.abs((a + np.pi / 6) % (np.pi / 3) - np.pi / 6), 1) * 0.15          # seams between its plates
        shell = shell + 0.0032 * np.exp(-(pan / 0.0036) ** 2) * (p[:, 2] > z + 0.055)
        drop = (0.024 - 0.008 * np.cos(np.arctan2(p[:, 0], -(p[:, 1] - HC[1])))) * np.clip((r - 0.74) / 0.26, 0, 1.2) ** 1.3
        brim = smax((r - 1) * 0.19, np.abs(p[:, 2] - z + drop) - 0.0105, 0.008)
        ridge = smax(np.abs(p[:, 0]) - 0.0290, smax(crown_fn(p) - 0.0110, z - p[:, 2], 0.004), 0.006)       # the strap over the top
        band = smax(crown_fn(p) - 0.0095, np.abs(p[:, 2] - z - 0.0310) - 0.0190, 0.006)                      # and the band round it
        d = smin(smin(shell, brim, 0.012), smin(ridge, band, 0.003), 0.003)
        hollow = smax(ell(HC - A(0, 0, 0.004), (0.146, 0.144, 0.138))(p), -(z - 0.10 - p[:, 2]), 0.004)
        return smax(d, -hollow, 0.004)
    f._op(S(fn, f), lambda a, b: b, 0)
    return f


CUFF, CUFF_W = ELBOW + BARREL * 0.128, 0.0215      # the leather cuff's middle on his forearm, half its width
CUFFF = frame(BARREL, (0, 1, 0))


def cuff():
    """A slim leather band round the wrist, a rolled edge each side of it."""
    f = Field((0.27, -0.12, 0.33), (0.58, 0.22, 0.53), 0.0032)

    def fn(p):
        t, s_ = (p - CUFF) @ BARREL, forearm(p)
        d = smax(np.abs(s_ - 0.0085) - 0.0095, np.abs(t) - CUFF_W, 0.005)
        for e in (-1, 1):
            d = smin(d, np.hypot(np.maximum(np.abs(s_ - 0.0140) - 0.003, 0), t - e * (CUFF_W - 0.003)) - 0.0082, 0.004)
        return d
    f._op(S(fn, f), lambda a, b: b, 0)
    return f


SOLE = 0.062                             # the sole's height


def sole2(p):
    """Distance from the sole's outline, seen from above (left boot's own middle)."""
    d = ell((0, -0.072, 0), (0.137, 0.130, 9))(p * A(1, 1, 0))
    return smin(d, ell((0, 0.076, 0), (0.112, 0.110, 9))(p * A(1, 1, 0)), 0.05)


def boot():
    f = Field((0.03, -0.23, -0.004), (0.36, 0.22, 0.205), 0.0034)
    O = A(0.196, 0, 0)

    def fn(p):
        q = p - O
        w = sole2(q)
        sole = smax(w, np.abs(q[:, 2] - 0.0325) - 0.0295, 0.008)
        a = np.arctan2(q[:, 0], -q[:, 1])
        lug = np.abs((a * 0.17 / 0.056) % 1 - 0.5) * 0.056                                   # notches all round, and grooves under it
        notch = smax(lug - 0.0085, q[:, 2] - 0.029, 0.003)
        sole = smax(sole, -np.maximum(notch, -(w + 0.026)), 0.003)
        rib = np.abs((q[:, 1] + 0.012) % 0.062 - 0.031)
        sole = smax(sole, -np.maximum(np.maximum(rib - 0.0085, np.abs(q[:, 0]) - 0.070), q[:, 2] - 0.014), 0.003)
        up = ell((0, -0.088, 0.064), (0.122, 0.108, 0.088))(q)                               # the toe cap
        up = smin(up, ell((0, 0.055, 0.074), (0.096, 0.106, 0.080))(q), 0.03)
        up = smin(up, cone((0, 0.036, 0.10), (0, 0.036, 0.172), 0.092, 0.090)(q), 0.03)
        y = q[:, 1] + 0.42 * np.abs(q[:, 0])                                                # (the stripe behind the cap stands proud of it)
        up = smax(up - 0.0080 * smooth(-0.064, -0.061, y) * smooth(-0.029, -0.034, y), SOLE - 0.012 - q[:, 2], 0.004)
        up = smax(up, q[:, 2] - 0.186, 0.010)
        return smin(sole, up, 0.004)
    f._op(S(fn, f), lambda a, b: b, 0)
    return f


# =====================================================================================================================
# Leather and stone
# =====================================================================================================================
PADX = unit(ELBOW - SHOULDER + A(0.02, 0, -0.02))                       # down the arm
PADF = frame(PADX, (0, 1, 0))                                           # x: behind; y: up and out
if PADF[2, 1] < 0:
    PADF = PADF * A(-1, -1, 1)
PADO = SHOULDER + A(0.004, 0.004, 0.0)
PADT = 0.034                             # how far down the arm its middle is


def arm_top(p):
    return smin(cone(SHOULDER + A(-0.05, 0, 0.0), SHOULDER + A(0.05, 0.008, -0.030), 0.098, 0.102)(p), cone(SHOULDER + A(0.05, 0.008, -0.030), ELBOW, 0.100, 0.098)(p), 0.02)


def pad_at(p):
    """Along the arm from the pad's middle, and round it from the top (radians, behind +)."""
    q = (p - PADO) @ PADF
    return q[:, 2] - PADT, np.arctan2(q[:, 0], q[:, 1])


def pad():
    """The leather shoulder: an arch with a thick rolled rim and a window of light over the top."""
    f = Field((0.12, -0.17, 0.48), (0.43, 0.23, 0.82), 0.0036)

    def fn(p):
        s = arm_top(p)
        t, a = pad_at(p)
        ex = np.maximum(np.abs(t) - 0.056, (np.abs(a) - 1.75) * 0.11)
        d = smax(np.abs(s - 0.017) - 0.0100, ex, 0.006)
        rim = smax(np.abs(s - 0.022) - 0.0140, np.abs(ex + 0.011) - 0.0115, 0.005)
        rim = np.minimum(rim, smax(np.abs(s - 0.026) - 0.0160, np.abs(t - 0.045) - 0.0130 + 9 * (np.abs(a) > 1.75), 0.005))      # heavier at the arm's side
        win = np.maximum(np.abs(t + 0.010) - 0.0300, (np.abs(a) - 0.95) * 0.12)
        frm = smax(np.abs(s - 0.022) - 0.0110, np.abs(win) - 0.0065, 0.004)
        hole = np.maximum(win + 0.003, 0.016 - s)
        return smax(smin(smin(d, rim, 0.004), frm, 0.003), -hole, 0.003)
    f._op(S(fn, f), lambda a, b: b, 0)
    return f, arm_top


def window(arm):
    h = Hard()
    g = np.zeros((5, 25, 3))
    for i, t in enumerate(np.linspace(-0.043, 0.023, 5)):
        for j, a in enumerate(np.linspace(-0.97, 0.97, 25)):
            q = PADO + PADF @ A(np.sin(a) * 0.13, np.cos(a) * 0.13, PADT + t)
            g[i, j] = project(arm, [q], 0.0150 + 0.0040 * abs(np.sin((a + 0.97) / 1.94 * np.pi * 4)) ** 0.5)[0][0]
    if np.cross(g[1, 0] - g[0, 0], g[0, 1] - g[0, 0]) @ (g[0, 0] - PADO) < 0:
        g = g[::-1]
    h.sheet(g, 0.004, 0.5)
    return h


def slab_planes(hx, hz, d, cut=0.62, lip=0.55):
    """A faceted stone plate: x across, z up, y out (its back flat at y = 0)."""
    N = [(0, -1, 0), (0, 1, 0)]
    D = [0.004, d]
    for a in np.radians([0, 180]):
        N += [(np.cos(a), 0, 0), (np.cos(a), 0.75, 0)]
        D += [hx, (hx + 0.75 * d) * 0.90]
    for s in (1, -1):
        N += [(0, 0, s), (0, 0.8, s)]
        D += [hz, hz + 0.8 * d * 0.62]
        for c in (1, -1):
            N += [(c * hz, 0, s * hx), (c * hz, 0.55 * hx, s * hx)]
            D += [2 * hx * hz * 0.80, 2 * hx * hz * 0.80 + 0.55 * hx * d * 0.30]
    N = np.array(N, float)
    ln = np.linalg.norm(N, axis=1)
    return N / ln[:, None], np.array(D) / ln


KNEEPAD = A(0.196, -0.128, 0.268)
KNEER = np.stack([unit(A(0.98, -0.16, 0.10)), unit(A(-0.16, -0.95, 0.12)), A(0, 0, 1)], 1)
KNEER[:, 2] = np.cross(KNEER[:, 0], KNEER[:, 1])
KNEER[:, 0] = np.cross(KNEER[:, 1], KNEER[:, 2])
KNEEP = slab_planes(0.080, 0.064, 0.044)


def loop(fn, c, R, r, n=30):
    """Points round a shape in a tilted plane through c (R: its x, y in the plane), pushed onto its surface."""
    a = np.arange(n) / n * TAU
    d = np.cos(a)[:, None] * R[:, 0] + np.sin(a)[:, None] * R[:, 1]
    lo, hi = np.zeros(n), np.full(n, r)
    for _ in range(22):
        m = (lo + hi) / 2
        ins = fn((c + d * m[:, None]).astype(np.float32)) < 0
        lo, hi = np.where(ins, m, lo), np.where(ins, hi, m)
    return c + d * lo[:, None], d


def buckle(h, c, R, w, z, t, prong=True):
    """A square frame: R's x across, z up, y out."""
    for dx, dz, hx, hz in ((0, z, w + t, t), (0, -z, w + t, t), (w, 0, t, z), (-w, 0, t, z)):
        h.bevel_box(c + R @ A(dx, 0, dz), (hx, t * 0.95, hz), R, t * 0.45)
    if prong:
        for s in (1, -1):
            h.bevel_box(c + R @ A(s * w * 0.72, t * 0.2, 0), (w * 0.30, t * 0.45, t * 0.50), R, t * 0.2)


def rivet(h, c, n, r=0.0085):
    h.tube([(r, -0.004), (r, r * 0.35), (r * 0.62, r * 0.85), (0, r)], c, frame(n, (0.3, 0.2, 1)), 10)


def facing(n, up=(0, 0, 1)):
    """A frame whose y looks along n, z as near up as it can."""
    y = unit(n)
    x = unit(np.cross(y, up))
    return np.stack([x, y, np.cross(x, y)], 1)


CR = turn_x(7)                           # the crate leans back a little
CW, CD, CH = 0.212, 0.132, 0.185         # half its width, depth and height at the rim


def crate():
    wood, strap, gold = Hard(), Hard(), Hard()
    at = lambda *v: CRATE + CR @ A(*v)
    # an open tub, narrower at the bottom, its walls thick enough to sit in
    lo, hi, t = (0.80, 0.80), (0.93, 0.92), 0.020
    c = lambda k, z, s=0: [at(sx * (CW * k[0] - s), sy * (CD * k[1] - s), z) for sx, sy in ((-1, -1), (1, -1), (1, 1), (-1, 1))]
    v = c(lo, -CH) + c(hi, CH - 0.03) + c(hi, CH - 0.03, t) + c(lo, -CH + 0.06, t)
    f = [[3, 2, 1, 0], [12, 13, 14, 15]]
    for i in range(4):
        j = (i + 1) % 4
        f += [[i, j, 4 + j, 4 + i], [4 + i, 4 + j, 8 + j, 8 + i], [8 + i, 8 + j, 12 + j, 12 + i]]
    wood.put(np.array(v), f)
    for s in (1, -1):
        wood.bevel_box(at(s * (CW - 0.004), 0, CH - 0.030), (0.024, CD + 0.018, 0.034), CR, 0.010)          # the heavy rim
        wood.bevel_box(at(0, s * (CD - 0.004), CH - 0.030), (CW + 0.018, 0.024, 0.034), CR, 0.010)
        for q in (1, -1):                                                                      # corner posts
            p0, p1 = at(s * CW * 0.80, q * CD * 0.80, -CH), at(s * CW * 0.94, q * CD * 0.93, CH - 0.05)
            z = unit(p1 - p0)
            x = unit(CR[:, 0] - z * (CR[:, 0] @ z))
            wood.bevel_box((p0 + p1) / 2, (0.022, 0.022, np.linalg.norm(p1 - p0) / 2 + 0.004), np.stack([x, np.cross(z, x), z], 1), 0.008)
        wood.bevel_box(at(s * CW * 0.81, 0, -CH + 0.012), (0.016, CD * 0.78, 0.022), CR, 0.007)
    wood.bevel_box(at(0, CD * 0.82, -CH + 0.012), (CW * 0.80, 0.016, 0.022), CR, 0.007)
    # one strap down over the rim and under, one all round, a buckle where they cross; clips at the sides
    y = lambda z: CD * np.interp(z, [-CH, CH], [0.80, 0.93])
    path = [(0, CD - 0.034, CH - 0.012), (0, CD - 0.024, CH + 0.010), (0, CD + 0.012, CH + 0.010), (0, CD + 0.026, CH - 0.004), (0, CD + 0.026, CH - 0.060), (0, y(0.10) + 0.012, 0.100)] + [(0, y(z) + 0.005, z) for z in (0.05, -0.02, -0.09, -0.15)] + [(0, y(-CH) + 0.002, -CH - 0.004), (0, CD * 0.6, -CH - 0.008), (0, 0, -CH - 0.008)]
    P = curve(np.array(path, float), 34)
    T = np.gradient(P, axis=0)
    N = np.cross(T, A(1, 0, 0))
    N /= np.linalg.norm(N, axis=1, keepdims=True)
    N = N * np.sign(N[17, 1])
    strap.strap(np.array([at(*p) for p in P]), N @ CR.T, 0.0420, 0.0090)
    zb = -0.012
    kx, ky = np.interp(zb, [-CH, CH], [0.80, 0.93]) * CW + 0.006, y(zb) + 0.016
    e = 0.030
    ring = [(-kx, -ky), (kx, -ky), (kx, ky), (-kx, ky)]
    q, n = [], []
    for i in range(4):
        a, b = A(*ring[i]), A(*ring[(i + 1) % 4])
        d = unit(b - a)
        o = A(d[1], -d[0])
        for u in (e / np.linalg.norm(b - a), 0.5, 1 - e / np.linalg.norm(b - a)):
            s = a + (b - a) * u
            q.append(at(s[0], s[1], zb)); n.append(CR @ A(o[0], o[1], 0))
    strap.strap(np.array(q), np.array(n), 0.0330, 0.0090, True)
    B = np.stack([-CR[:, 0], CR[:, 1], CR[:, 2]], 1)
    buckle(gold, at(0, ky + 0.016, zb), B, 0.050, 0.046, 0.0115, False)
    for s in (1, -1):
        strap.bevel_box(at(s * (CW + 0.020), -0.010, CH - 0.038), (0.012, 0.036, 0.050), CR, 0.006)
        strap.bevel_box(at(s * (CW * 0.70), -CD - 0.004, CH - 0.022), (0.036, 0.034, 0.012), CR, 0.005)
        rivet(gold, at(s * (CW + 0.031), -0.010, CH - 0.060), CR @ A(s, 0, 0), 0.0100)
        for z in (CH - 0.030,):
            rivet(gold, at(s * CW * 0.66, CD + 0.020, z), CR @ A(0, 1, 0), 0.0100)
    return wood, strap, gold


# the rocks in it: seed, place on the crate's own axes, radius, squash, which way its crack faces and runs (None: no crack)
ORES = [(11, (0.128, -0.052, 0.226), 0.112, (0.86, 0.86, 1.18), (0.45, -0.72, 0.50), (0.62, 0.20, 0.62)),
        (23, (-0.128, -0.046, 0.218), 0.106, (0.90, 0.88, 1.15), (-0.45, -0.72, 0.50), (0.62, -0.10, -0.62)),
        (31, (-0.004, 0.046, 0.230), 0.112, (0.92, 0.88, 1.20), (0.05, 0.90, 0.40), (0.75, 0.10, -0.60)),
        (47, (0.126, 0.066, 0.186), 0.080, (1.1, 1, 0.9), (0.55, 0.80, 0.25), (-0.5, 0.2, 0.75)),
        (52, (-0.126, 0.062, 0.184), 0.084, (1.05, 1, 0.95), (-0.45, 0.85, 0.30), (0.75, 0.30, 0.40))]


def ores():
    h = Hard()
    for seed, at, r, sq, _, _ in ORES:
        gadgets.rock(h, seed, CRATE + CR @ A(*at), r, sq, 20, 0.045, CR)
    return h


KNOBS = [(SHOULDER + A(0.118, 0.030, -0.052), 0.050, 91), (SHOULDER + A(0.100, 0.092, -0.070), 0.040, 92)]


@functools.lru_cache(None)
def scarf_fn():
    return scarf().fn()


def straps():
    lea, gold = Hard(), Hard()
    base = lambda p: suit_fn(p)
    for sx, m in SIDES:
        path = np.array([(0.150, 0.150, 0.690), (0.158, 0.090, 0.752), (0.156, 0.020, 0.768), (0.152, -0.060, 0.742), (0.148, -0.120, 0.680), (0.140, -0.160, 0.610), (0.158, -0.158, 0.565), (0.196, -0.110, 0.530), (0.224, -0.030, 0.515), (0.222, 0.060, 0.520), (0.180, 0.140, 0.540)])
        p, g = project(base, curve(path, 46), 0.0060)
        for _ in range(3):
            p[1:-1] = 0.5 * p[1:-1] + 0.25 * (p[:-2] + p[2:])
            g[1:-1] = 0.5 * g[1:-1] + 0.25 * (g[:-2] + g[2:])
        g = g / np.linalg.norm(g, axis=1, keepdims=True)
        lea.strap((p * m)[::sx], (g * m)[::sx], 0.0265, 0.0080)
        i = int(np.argmin(np.linalg.norm(p - A(0.140, -0.160, 0.607), axis=1)))
        t = unit(p[i - 1] - p[i + 1]) * m
        n = g[i] * m
        R = np.stack([np.cross(n, t), n, t], 1)
        buckle(gold, p[i] * m + n * 0.013, R, 0.034, 0.032, 0.0080)
        # the armhole's leather edge
        c = SHOULDER + A(-0.052, 0.004, -0.006)
        ax = unit(A(0.92, 0.06, -0.20))
        q, d = loop(lambda x: smin(suit_fn(x), cone(SHOULDER + A(-0.05, 0, 0.0), SHOULDER + A(0.05, 0.008, -0.030), 0.099, 0.103)(x), 0.01), c, frame(ax, (0, 1, 0)), 0.24, 34)
        q = q + d * 0.004
        lea.strap((q * m)[::sx], (d * m)[::sx], 0.0170, 0.0110, True)
    return lea, gold


BELT_Z = 0.449


def belt():
    lea, gold = Hard(), Hard()
    p, g = around(suit_fn, BELT_Z, 44, 0.004, 0, 0.3)
    lea.strap(p, g, 0.0300, 0.0100, True)
    p, g = around(suit_fn, BELT_Z, 3, 0.022, 0, 0.3, (-0.02, 0.02))
    buckle(gold, p[1], facing(g[1]), 0.0440, 0.0350, 0.0095)
    return lea, gold


def pouch(m):
    lea, gold = Hard(), Hard()
    a = 0.86
    p, g = around(suit_fn, BELT_Z - 0.022, 3, 0.040, 0, 0.3, (a - 0.01, a + 0.01))
    R = facing(g[1] * A(0.8, 1, 0))
    c = p[1]
    if m[0] < 0:
        c, R = c * m, facing((g[1] * A(0.8, 1, 0)) * m)
    lea.bevel_box(c + R @ A(0, 0, -0.008), (0.0440, 0.0290, 0.0520), R, 0.010)
    lea.bevel_box(c + R @ A(0, 0.006, 0.030), (0.0485, 0.0310, 0.0230), R, 0.009)
    lea.bevel_box(c + R @ A(0, 0.034, 0.000), (0.0110, 0.0060, 0.0180), R, 0.004)
    rivet(gold, c + R @ A(0, 0.0365, 0.012), R[:, 1], 0.0095)
    return lea, gold


def leg_straps():
    lea, gold = Hard(), Hard()
    kn, st = Hard(), Hard()
    v, f = gadgets.cut_solid(*KNEEP, 0.006, 0.4)
    boot_fn = lambda p: ell(A(0.196, 0.036, 0.165), (0.100, 0.100, 0.05))(p)
    for sx, m in SIDES:
        # round the knee, holding the plate
        q, d = loop(suit_fn, KNEE + A(0.010, 0.012, -0.016), frame(A(0.05, 0.10, 1), (1, 0, 0)), 0.16, 30)
        lea.strap(((q + d * 0.006) * m)[::sx], (d * m)[::sx], 0.0290, 0.0090, True)
        # and the ankle, over the trouser leg's end
        a = np.arange(28) / 28 * TAU
        d = np.stack([np.cos(a), np.sin(a), 0 * a], 1)
        q = A(0.196, 0.034, 0.168) + d * A(0.100, 0.101, 1) + A(0, 0, 1) * (0.010 * d[:, 1])[:, None]
        lea.strap((q * m)[::sx], (d * m)[::sx], 0.0230, 0.0100, True)
        for th in (-0.9, 0.35):
            n = A(np.cos(th), np.sin(th), 0)
            rivet(gold, (A(0.196, 0.034, 0.168 + 0.010 * np.sin(th)) + n * 0.110) * m, n * m, 0.0095)
        kn.put((v @ KNEER.T + KNEEPAD) * m, f if sx > 0 else [q[::-1] for q in f])
        for x, z in ((0.056, 0.036), (-0.056, 0.036), (0.056, -0.036), (-0.056, -0.036)):
            rivet(gold, (KNEEPAD + KNEER @ A(x, 0.030, z)) * m, KNEER[:, 1] * m, 0.0085)
        for s in (1, -1):
            lea.bevel_box((KNEEPAD + KNEER @ A(s * 0.088, -0.008, -0.014)) * m, (0.014, 0.012, 0.030), KNEER * m[:, None] if sx > 0 else KNEER * m[:, None] * A(-1, 1, 1), 0.005)
    return lea, gold, kn


# =====================================================================================================================
def parts():
    out = []

    def field(name, painter, f, tris, w, m=None):
        v, q = f.mesh()
        q = q.tolist()
        out.append((name, painter, v if m is None else v * m, q if m is None or m[0] > 0 else [x[::-1] for x in q], tris, w))

    def hard(name, painter, h, w):
        v, q = h.out() if isinstance(h, Hard) else h
        out.append((name, painter, v, q, None, w))

    field('body', 'head', head(), 7600, 'neck')
    field('arms', 'fur', fur(), 8400, 'arms')
    field('suit', 'suit', suit(), 6400, 'suit')
    field('scarf', 'scarf', scarf(), 3400, 'scarf')
    field('helmet', 'helmet', helmet(), 4600, 'helmet')
    f, b = pad()
    g, bt = cuff(), boot()
    for s, m in (('.l', A(1, 1, 1)), ('.r', MIRROR)):
        field('pad' + s, 'leather', f, 1500, 'shoulderpad' + s, m)
        field('cuff' + s, 'leather', g, 1500, 'lowerarm' + s, m)
        field('boot' + s, 'boot', bt, 3000, 'boot' + s, m)
        w = window(b)
        v, q = w.out()
        hard('window' + s, 'glass', (v * m, q if m[0] > 0 else [x[::-1] for x in q]), 'shoulderpad' + s)
        for n in FINGERS:
            h = Hard()
            P, R = claw_path(n)
            h.rope(P * m, R, 10, side=FWD * m, flat=1.0)
            hard(n + s, 'claw', h, n + '2' + s)
        h = Hard()
        for c, r, seed in KNOBS[:1]:
            gadgets.rock(h, seed, c, r, (1.15, 1, 0.75), 14, 0.05)
        v, q = h.out()
        hard('knob' + s, 'stone', (v * m, q if m[0] > 0 else [x[::-1] for x in q]), 'upperarm' + s)
        h, k = pouch(m)
        hard('pouch' + s, 'leather', h, 'pouch' + s)
        hard('pouch_stud' + s, 'gold', k, 'pouch' + s)
        h = Hard()                                                                          # its buckle, on the back of his wrist, and two studs
        for th, big in ((0.0, 1), (0.95, 0), (-0.95, 0)):
            o = unit(-PALM + BARREL * (PALM @ BARREL))
            d = o * np.cos(th) + np.cross(BARREL, o) * np.sin(th)
            q = project(forearm, [CUFF + d * 0.10], 0.0180)[0][0]
            if big:
                z = -BARREL
                v = np.stack([np.cross(d, z), d, z], 1)
                b_ = Hard()
                buckle(b_, q + d * 0.003, v, 0.0250, 0.0215, 0.0058)
                b_, k_ = b_.out()
                h.put(b_ * m, k_ if m[0] > 0 else [x[::-1] for x in k_])
            else:
                rivet(h, (q + d * 0.001) * m, d * m, 0.0088)
        hard('cuff_gold' + s, 'gold', h, 'lowerarm' + s)

    h = Hard()
    for sx, m in SIDES:
        a = np.linspace(0, np.pi * 0.62, 9)
        h.tube([(EYE_R * np.sin(t), EYE_R * np.cos(t)) for t in a], EYE * m, frame(unit(A(0.26 * sx, -1, 0.0))), 18)
    hard('eyes', 'eyes', h, 'head')

    # the headlamp
    gold, glass, mount, stud = Hard(), Hard(), Hard(), Hard()
    F = frame(A(0, -1, 0.06), (1, 0, 0))
    r = 0.069
    gold.tube([(0.030, -0.022), (r * 0.86, -0.020), (r * 0.98, -0.012), (r, 0.0), (r, 0.036), (r * 1.06, 0.041), (r * 1.06, 0.054), (r * 0.98, 0.060), (r * 0.80, 0.060), (r * 0.76, 0.050)], LAMP, F, 32)
    glass.tube([(r * 0.79, 0.049), (r * 0.60, 0.0560), (r * 0.32, 0.0600), (0, 0.0615)], LAMP, F, 28)
    mount.bevel_box(LAMP + A(0, 0.030, -0.006), (0.066, 0.030, 0.040), None, 0.010)
    for sx in (1, -1):
        for a, w in ((0.62, 0.030), (0.98, 0.026)):
            z = 0.031 + brim_z(np.array([[np.sin(a), -np.cos(a), 0]]))[0]
            q = project(crown_fn, [HC + A(np.sin(a) * sx * 0.16, -np.cos(a) * 0.16, z - HC[2])], 0.0110)
            R = facing(q[1][0])
            (mount if a < 0.8 else stud).bevel_box(q[0][0], (w, 0.0055, 0.0225), R, 0.003)
            if a > 0.8:
                rivet(gold, q[0][0] + R[:, 1] * 0.005, R[:, 1], 0.0085)
    hard('lamp', 'gold', gold, 'helmet')
    hard('lamp_glass', 'lampglass', glass, 'helmet')
    hard('lamp_mount', 'dark', mount, 'helmet')
    hard('lamp_tabs', 'leather', stud, 'helmet')
    # the light it throws (up taunt): nested cones, a hundredth of their size at rest
    h = Hard()
    o = LAMP + A(0, -0.050, 0)
    for i in range(8):
        k = 1 - i / 8
        ln, r0, n = 0.12 + 0.62 * k, 0.036 + 0.026 * k, 18
        r1 = r0 + ln * (0.08 + 0.20 * k)
        v = [(rr * np.cos(TAU * j / n), -d, rr * np.sin(TAU * j / n)) for d, rr in ((0, r0), (ln, r1)) for j in range(n)]
        h.put(np.array(v) * SMALL + o, [[j, (j + 1) % n, n + (j + 1) % n, n + j] for j in range(n)])
    hard('beam', 'beam', h, 'lamp_beam')

    wood, strap, k = crate()
    hard('crate', 'crate', wood, 'pack')
    hard('crate_straps', 'leather', strap, 'pack')
    hard('crate_gold', 'gold', k, 'pack')
    hard('ores', 'ore', ores(), 'ore')
    lea, k = straps()
    hard('straps', 'leather', lea, 'torso')
    hard('strap_gold', 'gold', k, 'chest')
    lea, k = belt()
    hard('belt', 'leather', lea, 'hips')
    hard('belt_gold', 'gold', k, 'hips')
    lea, k, kn = leg_straps()
    hard('leg_straps', 'leather', lea, 'legs')
    hard('leg_gold', 'steel', k, 'legs')
    hard('knees', 'kneestone', kn, 'knees')

    for n, fn in gadgets.ALL.items():
        for i, (painter, h) in enumerate(fn()):
            v, q = h.out()
            hard(f'{n}_{i}', 'g_' + n + ':' + painter, (v * SMALL + den(n), q), n)
    return out
