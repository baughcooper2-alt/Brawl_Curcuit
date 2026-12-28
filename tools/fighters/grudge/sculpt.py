"""Grudge's meshes: each part is (name, painter, vertices, faces, target triangles or None, weight rule). Her face is lopsided on
purpose: the snarl and the plaster are on her right (-x), as in the key art."""
import functools

import numpy as np
from anatomy import *
from sdf import *
from solid import Hard, around

TAU = 2 * np.pi
SIDES = ((1, A(1, 1, 1)), (-1, MIRROR))
NOSE, NOSE_R = (0, -0.1990, 0.7810), (0.0245, 0.0170, 0.0145)
up3 = A(0, 0, 1)

# mouth, front to back. Her left: a shut line. Her right: a short shut line, then the snarl (SNARL, below)
MOUTH_L = [(0.0, -0.206, 0.744), (0.018, -0.200, 0.737), (0.040, -0.182, 0.732), (0.060, -0.160, 0.732), (0.076, -0.130, 0.742), (0.088, -0.108, 0.758)]
MOUTH_R = [(0.0, -0.206, 0.744), (-0.015, -0.202, 0.737), (-0.029, -0.196, 0.733), (-0.0415, -0.195, 0.7345)]

# the snarl's opening, on a plane standing against her right cheek: u runs back along the cheek, v up. A teardrop, tall at the back
SN_O, SN_T, SN_N = A(-0.073, -0.150, 0.752), A(-0.7071, 0.7071, 0), A(-0.7071, -0.7071, 0)
SN_UP = [(-0.060, -0.0175), (-0.042, -0.0060), (-0.026, 0.0110), (-0.010, 0.0285), (0.010, 0.0360), (0.030, 0.0290), (0.041, 0.0090)]
SN_LO = [(-0.060, -0.0175), (-0.040, -0.0220), (-0.016, -0.0235), (0.012, -0.0200), (0.032, -0.0100), (0.041, 0.0090)]


def path(pts, n):
    """A smooth run of n points through pts (Catmull-Rom)."""
    p = np.asarray(pts, float)
    q = np.concatenate([[2 * p[0] - p[1]], p, [2 * p[-1] - p[-2]]])
    t = np.linspace(0, len(p) - 1 - 1e-9, n)
    i = t.astype(int)
    u = (t - i)[:, None]
    a, b, c, d = q[i], q[i + 1], q[i + 2], q[i + 3]
    return 0.5 * (2 * b + (c - a) * u + (2 * a - 5 * b + 4 * c - d) * u ** 2 + (3 * b - a - 3 * c + d) * u ** 3)


def chain(f, pts, r, k=0.004, cut=False):
    r = np.broadcast_to(np.asarray(r, float), (len(pts),))
    for i in range(len(pts) - 1):
        (f.cut if cut else f.add)(cone(tuple(pts[i]), tuple(pts[i + 1]), r[i], r[i + 1]), k)


# =====================================================================================================================
# Head
# =====================================================================================================================
@functools.lru_cache(None)
def _brow():
    return lay(path(BROW, 14), 0.0070)[0]


def brow(m=A(1, 1, 1)):
    """The heavy brow ridge, from beside the nose's bridge up and out past the eye."""
    return _brow() * m


BROW = [(0.010, -0.146, 0.8060), (0.030, -0.1390, 0.8170), (0.052, -0.1285, 0.8350), (0.076, -0.1080, 0.8540), (0.100, -0.0770, 0.8720), (0.119, -0.0420, 0.8820)]
BROW_R = np.interp(np.linspace(0, 1, 14), [0, 0.2, 0.6, 1], [0.0085, 0.0165, 0.0180, 0.0100])


def ear_shape(m, grow=1.0, fwd=0.0):
    """A round, cupped ear, looking ahead and out."""
    c = (EAR[1] + (EAR[2] - EAR[1]) * 0.12) * m
    face = norm(A(0.42 * m[0], -1, 0.10))
    z = norm((EAR[2] - EAR[0]) * m - face * np.dot((EAR[2] - EAR[0]) * m, face))
    R = np.stack([np.cross(face, z), face, z], 1).astype(np.float32)
    o = (c + face * fwd).astype(np.float32)

    def fn(p):
        q = (p - o) @ R
        rr = np.sqrt((q[:, 0] / 0.0345) ** 2 + (q[:, 2] / 0.0390) ** 2) / grow
        y = q[:, 1] - 0.012 * np.clip(rr, 0, 1.4) ** 2 + 0.006
        return np.maximum((rr - 1) * 0.0345 * grow, np.abs(y) - 0.0095 * grow)
    return Shape(fn, c - 0.07, c + 0.07)


# the white mane over her forehead: long locks combed from the crown in to the frown, side by side along the brow, and one falling
# out over the brow's end; (points, radius), her left
LOBES = [([(0.108, -0.018, 0.898), (0.078, -0.092, 0.878), (0.034, -0.138, 0.8400)], 0.0125), ([(0.092, -0.010, 0.915), (0.062, -0.090, 0.892), (0.018, -0.146, 0.8350)], 0.0165),
         ([(0.070, -0.010, 0.930), (0.042, -0.086, 0.906), (0.0085, -0.144, 0.8380)], 0.0175), ([(0.044, -0.020, 0.936), (0.026, -0.080, 0.914), (0.0080, -0.126, 0.866)], 0.0165),
         ([(0.080, -0.016, 0.918), (0.098, -0.044, 0.900), (0.113, -0.066, 0.8840)], 0.0135)]
LOBE_R = np.array([0.55, 0.85, 1.0, 1.0, 0.95, 0.80, 0.52, 0.10])


@functools.lru_cache(None)
def lobes():
    """The locks laid on her forehead: [(points, normals, radii)], her left."""
    return [(*lay(path(q, 8), 0.0035), r * LOBE_R) for q, r in LOBES]


@functools.lru_cache(None)
def snarl_edge():
    up, lo = path([(u, v, 0) for u, v in SN_UP], 25)[:, :2], path([(u, v, 0) for u, v in SN_LO], 25)[:, :2]
    return np.concatenate([up, lo[::-1][1:-1]])


def snarl(p, sgn=True):
    """Distance from the snarl's edge as seen square on to the cheek (- inside), for places on her right."""
    p = np.asarray(p, np.float32)
    q = np.stack([(p - SN_O.astype(np.float32)) @ SN_T.astype(np.float32), p[:, 2] - np.float32(SN_O[2])], 1)
    E = snarl_edge().astype(np.float32)
    d, inside = np.full(len(q), 9.0, np.float32), np.zeros(len(q), bool)
    near = np.nonzero((np.abs(q[:, 0]) < 0.09) & (np.abs(q[:, 1]) < 0.07) & (p[:, 0] < 0.0))[0]
    q = q[near]
    dd, io = np.full(len(q), 9.0, np.float32), np.zeros(len(q), bool)
    for a, b in zip(E, np.roll(E, -1, 0)):
        ab, v = b - a, q - a
        t = np.clip(v @ ab / (ab @ ab), 0, 1)[:, None]
        dd = np.minimum(dd, np.linalg.norm(v - t * ab, axis=1))
        io ^= ((a[1] > q[:, 1]) != (b[1] > q[:, 1])) & (q[:, 0] < (b[0] - a[0]) * (q[:, 1] - a[1]) / (b[1] - a[1] + 1e-12) + a[0])
    d[near] = np.where(io, -dd, dd)
    return d


def cheek(u, v, depth=0.0):
    """The place on her right cheek at (u, v) of the snarl's plane, this deep under the skin: (points, normals)."""
    u, v = np.atleast_1d(u), np.atleast_1d(v)
    p = SN_O + SN_T * np.asarray(u, float)[:, None] + up3 * np.asarray(v, float)[:, None] + SN_N * 0.055
    f = skull().fn()
    for _ in range(40):
        p = p - SN_N * np.clip(f(p.astype(np.float32)) + depth, -0.02, 0.02)[:, None] * 0.8
    return p, grad(f, p)


@functools.lru_cache(None)
def lips():
    """Upper and lower lip of the snarl, front to back, on the skin."""
    return tuple(cheek(*path([(u, v, 0) for u, v in q], 24)[:, :2].T)[0] for q in (SN_UP, SN_LO))


@functools.lru_cache(None)
def skull():
    """Her head before the mane, eyes and mouth: what they are set on."""
    f = Field((-0.20, -0.27, 0.62), (0.20, 0.17, 1.05), 0.0030)
    f.add(ell((0, 0.004, 0.832), (0.130, 0.120, 0.104)), 0)
    f.add(cone((0, 0.020, 0.700), (0, 0.004, 0.790), 0.078, 0.086), 0.03)
    f.add(cone((0, -0.060, 0.776), (0, -0.162, 0.757), 0.078, 0.0370), 0.045)                 # muzzle
    f.add(cone((0, -0.085, 0.812), (0, -0.182, 0.779), 0.036, 0.0200), 0.030)                 # its bridge
    f.add(cone((0, -0.040, 0.738), (0, -0.152, 0.722), 0.066, 0.0350), 0.018)                 # lower jaw
    f.add(ell((0, -0.172, 0.718), (0.032, 0.024, 0.020)), 0.014)                             # chin
    for sx, m in SIDES:
        a = lambda p: tuple(np.asarray(p) * m)
        f.add(ell(a((0.084, -0.034, 0.780)), (0.068, 0.076, 0.060)), 0.040)                  # cheeks
        f.add(ell(a((0.023, -0.162, 0.754)), (0.030, 0.044, 0.021)), 0.016)                  # flews
    return f


def lay(pts, lift=0.0):
    """Rough points brought onto the head's skin: (points, normals)."""
    return project(skull().fn(), pts, lift, 16)


def head():
    f = Field((-0.235, -0.27, 0.62), (0.235, 0.20, 1.02), 0.0023)
    s = skull()
    f._op(Shape(s.fn(), f.lo, f.lo + f.vox * (f.n - 1)), lambda a, b: b, 0)
    sk = s.fn()
    for sx, m in SIDES:
        a = lambda p: tuple(np.asarray(p) * m)
        chain(f, brow(m), BROW_R, 0.020)
        f.cut(ell(a(EYE + A(0.002, -0.020, -0.002)), (0.0435, 0.030, 0.0365)), 0.010)        # eye sockets
        f.cut(ell(a(EYE), (EYE_R + 0.001,) * 3), 0.003)
        f.add(ear_shape(m), 0.010)
        f.cut(ear_shape(m, 0.70, 0.0105), 0.004)
        for x, z, dx, dz in ((0.100, 0.876, 0.018, 0.026), (0.108, 0.868, 0.022, 0.018), (0.114, 0.860, 0.022, 0.006)):                      # the tuft at the ear's root
            f.add(spike(a((x, 0.002, z)), a((x + dx, -0.016, z + dz)), 0.0095, (0, -0.004, 0), 0.7), 0.006)
    # mane: a cap standing a little proud of the fur, combed down in locks to the brows
    cap = Shape(lambda p: smax(sk(p) - 0.0085, -mane(p), 0.006), (-0.14, -0.16, 0.80), (0.14, 0.15, 0.97))
    f.add(cap, 0.002)
    for sx, m in SIDES:
        for c, n, rr in lobes():
            for j in range(len(c) - 1):
                sd = norm(np.cross(n[j], c[j + 1] - c[j]))
                R = np.stack([sd, n[j], np.cross(sd, n[j])], 1) * m[:, None]
                f.add(ell(tuple((c[j] + c[j + 1]) / 2 * m), (max(0.004, (rr[j] + rr[j + 1]) / 2), 0.0080, 0.0140), R), 0.0024)
    # mouth
    chain(f, lay(path(MOUTH_L, 18))[0], np.interp(np.arange(18), [0, 14, 17], [0.0050, 0.0046, 0.0020]), 0.004, True)
    chain(f, lay(path(MOUTH_R, 10))[0], 0.0046, 0.004, True)
    lo_, hi_ = A(-0.135, -0.235, 0.715), A(-0.015, -0.075, 0.800)
    f.cut(Shape(lambda p: np.maximum(snarl(p), -0.026 - sk(p)), lo_, hi_), 0.0015)                                        # the opening, hollowed for her teeth
    f.add(Shape(lambda p: np.sqrt((snarl(p) - 0.0025) ** 2 + (sk(p) - 0.0002) ** 2) - 0.0046, lo_, hi_), 0.0040)          # its lips
    # snarl creases beside the nose, up towards the eye
    for q in ([(-0.040, -0.186, 0.764), (-0.050, -0.164, 0.786), (-0.062, -0.140, 0.799)], [(-0.100, -0.108, 0.795), (-0.113, -0.090, 0.778), (-0.114, -0.088, 0.756)]):
        chain(f, lay(path(q, 7))[0], [0.0012, .0022, .0028, .003, .0028, .0022, 0.0012], 0.006, True)
    for x, dx in ((-0.010, -0.004), (0.010, 0.004)):                          # the frown between her brows
        chain(f, lay(path([(x, -0.150, 0.818), (x + dx, -0.142, 0.832)], 4), 0.004)[0], 0.0020, 0.004, True)
    # nose: broad and flat on top, narrowing to the lip, a comma of a nostril low on either side
    f.add(ell(NOSE, NOSE_R), 0.004)
    f.add(ell((0, -0.1975, 0.7705), (0.0150, 0.0155, 0.0150)), 0.008)
    for sx in (1, -1):
        f.add(ell((0.0165 * sx, -0.1955, 0.7755), (0.0125, 0.0155, 0.0120)), 0.008)
        f.cut(ell((0.0130 * sx, -0.2150, 0.7705), (0.0066, 0.0100, 0.0044), frame((0.7 * sx, 0, 1))), 0.003)
    return f


def mane(p):
    """How far inside the white cap a place is (metres, + inside): the crown between the ears, down to the brows, back to the nape."""
    ax = np.abs(p[:, 0])
    edge = np.interp(ax, [0, 0.012, 0.03, 0.052, 0.076, 0.100, 0.120], [0.826, 0.827, 0.843, 0.862, 0.878, 0.888, 0.905])
    back = smooth(-0.045, 0.060, p[:, 1])
    edge = edge * (1 - back) + (0.772 + 1.9 * np.maximum(0, ax - 0.040)) * back
    return np.minimum((p[:, 2] - edge) * 0.85, 0.108 - ax)


# =====================================================================================================================
# Body
# =====================================================================================================================
def torso_shapes():
    return [(ell((0, 0.004, 0.560), (0.128, 0.092, 0.098)), 0),
            (ell((0, -0.004, 0.465), (0.112, 0.086, 0.085)), 0.05),
            (ell((0, 0.004, 0.388), (0.122, 0.092, 0.060)), 0.05)]


def body():
    f = Field((-0.56, -0.27, -0.004), (0.56, 0.20, 0.78), 0.0040)
    for s, k in torso_shapes():
        f.add(s, k)
    f.add(cone((0, 0.018, 0.620), (0, 0.004, 0.740), 0.074, 0.074), 0.03)
    for sx, m in SIDES:
        a = lambda p: tuple(np.asarray(p) * m)
        f.add(cone(a((0.035, 0.020, 0.655)), a((0.150, 0.014, 0.632)), 0.044, 0.046), 0.03)
        f.add(ell(a((0.052, -0.068, 0.565)), (0.060, 0.034, 0.042)), 0.02)               # chest
        # legs: short and heavy
        f.add(cone(a(HIP), a(KNEE), 0.078, 0.070), 0.022)
        f.add(ell(a((0.106, -0.016, 0.295)), (0.074, 0.074, 0.080)), 0.03)
        f.add(ell(a((0.092, 0.036, 0.330)), (0.058, 0.052, 0.062)), 0.03)
        f.add(cone(a(KNEE), a(ANKLE + A(0, 0, 0.03)), 0.073, 0.068), 0.02)
        f.add(ell(a((0.111, 0.010, 0.170)), (0.081, 0.080, 0.068)), 0.02)
        # feet: broad paws, three clawed toes and a plain inner one
        f.add(ell(a((0.115, 0.004, 0.054)), (0.066, 0.076, 0.055)), 0.02)
        f.add(ell(a((0.120, -0.056, 0.045)), (0.078, 0.068, 0.045)), 0.02)
        for i, (x, y, z, r) in enumerate(TOES):
            f.add(cone(a((0.119 + (x - 0.119) * 0.75, -0.060, 0.036)), a((x, y, z)), r * 0.95, r), 0.006)
            f.add(ell(a((x, y + 0.002, z + 0.004)), (r * 1.10, r * 1.05, r * 1.02)), 0.003)
        # arms
        f.add(ell(a(SHOULDER + A(0.002, 0, 0.002)), (0.074, 0.072, 0.068)), 0.026)
        f.add(cone(a(SHOULDER), a(ELBOW), 0.062, 0.058), 0.02)
        f.add(ell(a((SHOULDER + ELBOW) / 2 + A(0.0, -0.014, 0.004)), (0.060, 0.058, 0.064)), 0.02)
        f.add(cone(a(ELBOW), a(ELBOW + ARM * 0.055), 0.058, 0.062), 0.02)
        f.add(cone(a(ELBOW + ARM * 0.055), a(WRIST), 0.060, 0.050), 0.02)
        # paws
        R = np.stack([FWD, PALM, ARM], 1) * m[:, None]
        f.add(box(a(WRIST + ARM * 0.034 + PALM * 0.002), (0.079, 0.042, 0.042), 0.036, R), 0.018)
        f.add(ell(a(WRIST + ARM * 0.034 - PALM * 0.014), (0.072, 0.031, 0.040), R), 0.012)
        for n, (_, _, r, _, _) in FINGERS.items():
            k, j, t = finger(n)
            f.add(ell(a(k - PALM * 0.008), (r * 1.10,) * 3), 0.005)
            f.add(cone(a(k), a(j), r * 1.00, r * 1.00), 0.0025)
            f.add(ell(a(j - PALM * 0.005), (r * 1.09,) * 3), 0.002)
            f.add(cone(a(j), a(t), r * 1.02, r * 1.00), 0.002)
            f.add(ell(a(t - (t - j) / np.linalg.norm(t - j) * r * 0.10), (r * 1.05,) * 3), 0.002)
        f.add(cone(a(THUMB[0]), a(THUMB[1]), 0.0320, 0.0280), 0.012)
        f.add(cone(a(THUMB[1]), a(THUMB[2]), 0.0275, 0.0230), 0.002)
        for q in (0.046,):                                                                          # palm pad
            f.add(ell(a(WRIST + ARM * q + PALM * 0.034), (0.046, 0.014, 0.034), R), 0.006)
    # fur in clumps: shoulders, elbows, the thighs out of the shorts, calves
    for sx, m in SIDES:
        for i, (p, d, r, ln) in enumerate(CLUMPS):
            f.add(spike(tuple(np.asarray(p) * m), tuple((np.asarray(p) + norm(d) * ln) * m), r, (0, 0, 0), 0.75, norm(np.cross(norm(d), (0.2, 0.3, 1)) * m)), 0.013)
    return f


TOES = [(0.063, -0.112, 0.034, 0.0275), (0.104, -0.142, 0.036, 0.0295), (0.150, -0.137, 0.036, 0.0295), (0.189, -0.104, 0.034, 0.0265)]
TOE_CLAW = [0, 0.116, 0.120, 0.106]


def _clumps():
    out, rg = [], np.random.default_rng(4)
    OUT, BK = -PALM, A(0, 1, 0)
    ring = lambda c, ax, u, v, r, ang: c + (u * np.cos(ang) + v * np.sin(ang)) * r
    for t, r, n, ln in ((0.05, 0.058, 6, 0.058), (0.45, 0.050, 7, 0.056), (0.80, 0.048, 7, 0.044)):          # arm: overlapping rows pointing down it
        c = SHOULDER + (ELBOW - SHOULDER) * t
        for j in range(n):
            a = TAU * (j + 0.5 * (n % 2) + rg.uniform(-.2, .2)) / n
            o = OUT * np.cos(a) + BK * np.sin(a)
            out.append((c + o * r, ARM * 0.86 + o * 0.52, 0.026, ln))
    for z, r, n, ln, cx, cy in ((0.262, 0.062, 9, 0.054, 0.104, -0.004), (0.205, 0.064, 9, 0.050, 0.107, -0.002), (0.150, 0.064, 9, 0.046, 0.111, 0.010), (0.100, 0.056, 8, 0.036, 0.113, 0.012)):
        for j in range(n):
            a = TAU * (j + rg.uniform(-.25, .25)) / n
            o = A(np.cos(a), np.sin(a), 0)
            out.append((A(cx, cy, z) + o * r, o * 0.42 - up3 * 0.90, 0.024, ln))
    return out


CLUMPS = _clumps()


# =====================================================================================================================
# Shorts: heavy olive cloth, a fly, creases from the crotch, a rolled ragged cuff, and the rip over her left thigh
# =====================================================================================================================
CROTCH = 0.300
CUFF_C, CUFF_AX = A(0.114, -0.010, 0.232), norm(A(0.17, -0.06, -1))        # left leg's hem: its middle and the way the leg runs
RIP = A(0.122, -0.096, 0.288)
RIP2 = A(0.128, -0.080, 0.336)


def leg_axis(p, m=A(1, 1, 1)):
    """(along the leg from the cuff, metres; the cuff's plane 0; + toward the foot)"""
    return (p * m - CUFF_C) @ CUFF_AX


def shorts_fn(p, grow=0.0):
    """Two legs of heavy cloth off one seat, parted below the crotch."""
    p = np.asarray(p, np.float32)
    d = ell((0, 0.002, 0.388), (0.136 + grow, 0.110 + grow, 0.066 + grow))(p)
    d = smin(d, ell((0, 0.000, 0.362), (0.136 + grow, 0.108 + grow, 0.064 + grow))(p), 0.03)
    for m in (A(1, 1, 1), MIRROR):
        top = tuple(A(0.076, 0.002, 0.368) * m)
        d = smin(d, cone(top, tuple((CUFF_C + CUFF_AX * 0.03) * m), 0.094 + grow, 0.095 + grow)(p), 0.010)
    return smax(d, (0.40 * (CROTCH - p[:, 2]) - np.abs(p[:, 0])) / 1.08 - grow, 0.012)


def shorts():
    f = Field((-0.25, -0.18, 0.18), (0.25, 0.16, 0.46), 0.0034)
    dom = (f.lo, f.lo + f.vox * (f.n - 1))
    f._op(Shape(shorts_fn, *dom), lambda a, b: b, 0)
    # creases
    for sx, m in SIDES:
        a = lambda p: np.asarray(p, float) * m
        for q, r in (([(0.020, -0.12, 0.318), (0.060, -0.13, 0.330), (0.110, -0.12, 0.352)], 0.0050), ([(0.018, -0.12, 0.306), (0.060, -0.13, 0.305), (0.120, -0.11, 0.315)], 0.0055),
                     ([(0.022, -0.12, 0.292), (0.060, -0.12, 0.276), (0.100, -0.12, 0.272)], 0.0045), ([(0.020, -0.12, 0.330), (0.045, -0.12, 0.356), (0.075, -0.12, 0.380)], 0.0040),
                     ([(0.03, 0.12, 0.300), (0.09, 0.12, 0.312), (0.14, 0.09, 0.330)], 0.0050), ([(0.17, -0.02, 0.290), (0.18, 0.03, 0.300), (0.15, 0.08, 0.300)], 0.0045)):
            pts, n = project(lambda p: shorts_fn(p), a(path(q, 8)))
            chain(f, pts + n * 0.0010, r * np.array([.3, .7, 1, 1, 1, .9, .6, .2]), 0.007)
            chain(f, pts + n * 0.0015 - up3 * 0.0105, r * 0.7 * np.array([.3, .7, 1, 1, 1, .9, .6, .2]), 0.006, True)
    # hollow, open at the waist and the legs
    f.cut(Shape(lambda p: shorts_fn(p, -0.0100), *dom), 0.002)
    f.cut(box((0, 0, 0.480), (0.2, 0.2, 0.052), 0.004), 0.002)
    for sx, m in SIDES:
        cuff = Shape(lambda p, m=m: np.maximum(np.abs(shorts_fn(p) - 0.0040) - 0.0072, np.maximum(-leg_axis(p, m.astype(np.float32)) - 0.020, leg_axis(p, m.astype(np.float32)) - 0.0105 - ragged(p))) + 9 * (p[:, 0] * m[0] < 0.0), *dom)
        for g in (0,):
            f.cut(Shape(lambda p, m=m: np.maximum(0.004 - leg_axis(p, m.astype(np.float32)), -p[:, 0] * m[0] - 0.02), *dom), 0.0)
        f.add(cuff, 0.0015)
        # the notch torn out of the cuff
        c = project(shorts_fn, [CUFF_C + A(0.050, -0.10, 0.006)])[0][0] * m
        f.cut(spike(tuple(c + CUFF_AX * m * 0.024), tuple(c - CUFF_AX * m * 0.016), 0.0100), 0.001)
    # her left thigh's rip, and the smaller one above it
    n = grad(shorts_fn, [RIP])[0]
    o, n = (x[0] for x in project(shorts_fn, [RIP]))
    u = norm(np.cross(n, up3) * -1)
    v = np.cross(n, u)
    R = np.stack([u, v, n], 1)
    f.cut(ell(tuple(o), (0.0410, 0.0205, 0.035), R @ turn_z(-12)), 0.001)
    f.cut(ell(tuple(o + u * 0.020 + v * 0.004), (0.0290, 0.0155, 0.035), R @ turn_z(12)), 0.001)
    o2, n2 = (x[0] for x in project(shorts_fn, [RIP2]))
    f.cut(ell(tuple(o2), (0.0240, 0.0062, 0.030), R @ turn_z(-10)), 0.001)
    # the fly
    f.add(Shape(lambda p: np.maximum(np.abs(shorts_fn(p) - 0.0005) - 0.0038, np.maximum(np.abs(p[:, 0] - 0.004) - 0.0150, np.maximum(p[:, 1] + 0.05, np.maximum(0.322 - p[:, 2], p[:, 2] - 0.425)))), *dom), 0.0015)
    return f


def turn_z(d):
    c, s = np.cos(np.radians(d)), np.sin(np.radians(d))
    return np.array([[c, -s, 0], [s, c, 0], [0, 0, 1]])


def ragged(p):
    return 0.010 * (noise(np.asarray(p, float) * 105, 8) - 0.55) + 0.006 * (noise(np.asarray(p, float) * 40, 12) - 0.5)


# =====================================================================================================================
# Jacket
# =====================================================================================================================
JZ = [0.425, 0.470, 0.540, 0.600, 0.640, 0.680]
JA = [0.156, 0.154, 0.158, 0.156, 0.140, 0.108]
JB = [0.128, 0.122, 0.116, 0.108, 0.096, 0.080]


def jacket_fn(p):
    """The leather's middle surface: an oval drum hung from her shoulders, swinging out at the hem."""
    p = np.asarray(p, np.float32)
    a, b = np.interp(p[:, 2], JZ, JA), np.interp(p[:, 2], JZ, JB)
    k = np.sqrt((p[:, 0] / a) ** 2 + ((p[:, 1] - 0.006) / b) ** 2)
    d = (k - 1) * np.minimum(a, b)
    sh = np.full(len(p), 9.0, np.float32)
    for sx in (1, -1):
        sh = np.minimum(sh, cone((0.050 * sx, 0.014, 0.648), (0.160 * sx, 0.012, 0.634), 0.064, 0.066)(p))        # over the shoulder tops
    return smin(d, sh, 0.03)


def front_edge(z):
    """Half the gap at the front, at height z."""
    return np.interp(z, [0.425, 0.480, 0.540, 0.590, 0.640, 0.700], [0.082, 0.066, 0.052, 0.047, 0.053, 0.066])


ARMHOLE = lambda m: (SHOULDER * m + A(0.030, 0, -0.022) * m, SHOULDER * m + A(0.16, 0, -0.13) * m)


def jacket():
    f = Field((-0.27, -0.17, 0.41), (0.27, 0.17, 0.74), 0.0034)
    dom = (f.lo, f.lo + f.vox * (f.n - 1))

    def shell(p):
        d = np.abs(jacket_fn(p)) - 0.0052
        d = smax(d, 0.4330 - p[:, 2] + 0.05 * (p[:, 1] + 0.12) * 0 - 0.0, 0.002)
        d = smax(d, p[:, 2] - 0.7000, 0.003)
        front = np.maximum(p[:, 1] + 0.0, np.abs(p[:, 0]) - front_edge(p[:, 2]))
        d = smax(d, -front, 0.003)
        neck = cone((0, -0.03, 0.80), (0, 0.004, 0.660), 0.098, 0.084)(p)
        return smax(d, -neck, 0.003)
    f._op(Shape(shell, *dom), lambda a, b: b, 0)
    for sx, m in SIDES:
        h, g = ARMHOLE(m)
        f.cut(cone(tuple(h), tuple(g), 0.0800, 0.115), 0.003)
        q, n = armhole_ring(m)
        chain(f, np.concatenate([q, q[:1]]), 0.0072, 0.003)                                                       # its rolled edge
        # folds hanging off the armhole
        for u, w in ((0.20, 0.0040), (0.32, 0.0045), (0.70, 0.004)):
            i = int(u * len(q))
            s0 = q[i]
            pts, nn = project(jacket_fn, [s0 + A(-0.012 * sx, 0, -0.01), s0 + A(-0.030 * sx, 0, -0.045), s0 + A(-0.036 * sx, 0, -0.085)])
            chain(f, pts + nn * 0.004, [w * 0.6, w, w * 0.3], 0.006)
    return f


def armhole_ring(m, n=26):
    """The armhole's edge on the leather, and the leather's normals there."""
    h, g = ARMHOLE(m)
    ax = norm(g - h)
    u = norm(np.cross(ax, (0, 1, 0)))
    v = np.cross(ax, u)
    out = []
    for t in np.linspace(0, TAU, n, endpoint=False):
        d = u * np.cos(t) + v * np.sin(t)
        lo, hi = -0.10, 0.14                                                       # slide along the hole's wall to where it leaves the leather
        s = np.linspace(lo, hi, 60)
        q = h + d * 0.0815 + ax * s[:, None] + d * (0.035 / 0.18) * np.maximum(0, s[:, None])
        k = jacket_fn(q)
        j = np.nonzero((k[:-1] < 0) & (k[1:] >= 0))[0]
        i = j[0] if len(j) else int(np.abs(k).argmin())
        out.append(q[i] + (q[min(i + 1, 59)] - q[i]) * (abs(k[i]) / max(1e-6, abs(k[i]) + abs(k[min(i + 1, 59)])) if len(j) else 0))
    out = np.array(out)
    return out, grad(jacket_fn, out)


# the popped collar, her left, front to back: the edge sewn to the neck and the edge round her face
COLLAR_LO = [(0.070, -0.144, 0.556), (0.130, -0.114, 0.594), (0.164, -0.064, 0.638), (0.156, 0.010, 0.672), (0.114, 0.070, 0.682), (0.060, 0.096, 0.685), (0.0, 0.104, 0.686)]
COLLAR_HI = [(0.052, -0.149, 0.606), (0.104, -0.118, 0.668), (0.143, -0.070, 0.722), (0.182, 0.006, 0.764), (0.166, 0.100, 0.798), (0.090, 0.156, 0.812), (0.0, 0.172, 0.815)]
LAPEL = [(0.054, -0.148, 0.590), (0.132, -0.124, 0.562), (0.108, -0.136, 0.522), (0.062, -0.146, 0.474)]           # inner top, the notch's point, its belly, the foot


def collar_grid(m, n=18, rows=5):
    lo, hi = path(COLLAR_LO, n), path(COLLAR_HI, n)
    t = np.linspace(0, 1, rows)[:, None, None]
    g = lo[None] * (1 - t) + hi[None] * t
    c = np.array([0, 0.0, 0.70])
    out = g - c
    out[..., 2] = 0
    out /= np.linalg.norm(out, axis=2, keepdims=True)
    g = g - out * 0.004 * np.sin(np.pi * t)                                        # bowed in at the waist, flaring at the rim
    return g * m


def lapel_grid(m, rows=7, cols=5):
    a, b, c, d = (np.array(q) for q in LAPEL)
    outer = path([b, c, d], rows)
    inner = path([a, (a + d) / 2 + A(-0.006, -0.004, 0), d + A(-0.004, 0, 0)], rows)
    t = np.linspace(0, 1, cols)[None, :, None]
    g = inner[:, None] * (1 - t) + outer[:, None] * t
    g = g + A(0, -0.006, 0) * np.sin(np.pi * t)
    return g * m


# =====================================================================================================================
# Claws (kept with their middle lines, so the painter knows a claw's root from its tip)
# =====================================================================================================================
def claw_lines():
    """[(bone, side sign, points along the middle, radius at the root, the way its back faces at each point)]"""
    out = []

    def add(bone, s, m, b, d0, c, ln, r, turn, start):
        d0, c = norm(d0), norm(np.asarray(c, float) - norm(d0) * np.dot(c, norm(d0)))
        n = 11
        p, pts, bk = np.array(b, float), [], []
        for i in range(n):
            th = np.radians(start + turn * i / (n - 1))
            d, o = d0 * np.cos(th) + c * np.sin(th), -c * np.cos(th) + d0 * np.sin(th)
            pts.append(p.copy())
            bk.append(o)
            p = p + d * ln / (n - 1)
        out.append((bone + s, m[0], np.array(pts) * m, r, np.array(bk) * m))
    for s, m in (('.l', A(1, 1, 1)), ('.r', MIRROR)):
        for f, (_, _, r, _, ln) in FINGERS.items():
            _, j, t = finger(f)
            d = norm(t - j)
            add(f + '2', s, m, t + d * r * 0.10 - PALM * r * 0.06, d, PALM, ln, r * 0.80, 66, -10)
        d = norm(THUMB[2] - THUMB[1])
        add('thumb2', s, m, THUMB[2] - d * 0.012, d, norm(ARM * 0.55 + PALM * 0.6 - FWD * 0.3), THUMB_CLAW, 0.0190, 58, -8)
        for (x, y, z, r), ln, n in zip(TOES, TOE_CLAW, range(4)):
            if ln:
                add('toes', s, m, A(x, y - r * 0.45, z + 0.007), A((x - 0.119) * 3.0, -1, 0.16), A(0, 0, -1), ln, r * 0.74, 44, 0)
    return out


CLAWS = claw_lines()


def claw(h, pts, r, back, grow=0.0, seg=8):
    n = len(pts)
    t = np.linspace(0, 1, n)
    rr = r * np.clip(1 - t ** 1.7, 0, 1) ** 0.82 * (0.92 + 0.22 * np.sin(np.pi * np.minimum(1, t * 1.6))) + grow * (1 - 0.6 * t)
    tan = np.gradient(pts, axis=0)
    tan /= np.linalg.norm(tan, axis=1, keepdims=True)
    side = np.cross(tan, back)
    side /= np.linalg.norm(side, axis=1, keepdims=True)
    v, f = [], []
    for i in range(n - 1):
        for k in range(seg):
            a = TAU * k / seg
            c, s = np.cos(a), np.sin(a)
            v.append(pts[i] + rr[i] * (0.84 * c * side[i] + (1.10 if s > 0.98 else 1.0) * s * back[i]))
    v.append(pts[-1])
    for i in range(n - 2):
        for k in range(seg):
            l = (k + 1) % seg
            f.append([i * seg + k, i * seg + l, (i + 1) * seg + l, (i + 1) * seg + k])
    e = (n - 2) * seg
    f += [[e + k, e + (k + 1) % seg, len(v) - 1] for k in range(seg)] + [[k for k in range(seg - 1, -1, -1)]]
    h.put(np.array(v), f)


# --- mohawk: (root, tip, bow, half its width front to back, half its thickness, sideways lean), front to back -----------------
SPIKES = [((0, -0.074, 0.884), (0.0034, -0.1866, 0.9747), (0.0, 0.0128, 0.0032), 0.0451, 0.021),
          ((0.002, -0.046, 0.906), (0.0054, -0.1552, 1.027), (0.0, 0.016, 0.0016), 0.0536, 0.0242),
          ((0, -0.002, 0.912), (0.0, -0.1078, 1.0632), (0.0, 0.0208, 0.0016), 0.0619, 0.0273),
          ((0.012, 0.032, 0.91), (0.0187, -0.047, 1.0377), (0.0, 0.0208, 0.0016), 0.0483, 0.0199),
          ((-0.012, 0.048, 0.908), (-0.0204, -0.0142, 1.0189), (0.0, 0.0208, 0.0016), 0.0451, 0.0199),
          ((0, 0.074, 0.894), (0.0, 0.0421, 0.9931), (0.0, 0.0272, 0.0048), 0.041, 0.021),
          ((0, 0.1, 0.864), (0.0, 0.1101, 0.9547), (0.0, 0.016, 0.0032), 0.0315, 0.0179)]


SPIKE_K = lambda t: np.interp(t, [0, 0.14, 0.30, 0.48, 0.66, 0.84, 1.0], [0.80, 0.95, 1.0, 0.86, 0.60, 0.29, 0.0])      # a fin: broad low down, drawn out to a point


def blade(h, a, b, bow, w, th, seg=10, n=13):
    a, b, bow = np.array(a), np.array(b), np.array(bow)
    t = np.linspace(0, 1, n)
    c = a + (b - a) * t[:, None] + bow * (4 * t * (1 - t))[:, None]
    tan = np.gradient(c, axis=0)
    tan /= np.linalg.norm(tan, axis=1, keepdims=True)
    fw = A(0, -1, 0) - tan * (tan @ A(0, -1, 0))[:, None]
    fw /= np.linalg.norm(fw, axis=1, keepdims=True)
    sd = np.cross(tan, fw)
    k = SPIKE_K(t)
    v, f = [], []
    for i in range(n - 1):
        for j in range(seg):
            q = TAU * j / seg
            cs, sn = np.cos(q), np.sin(q)
            v.append(c[i] + fw[i] * w * k[i] * cs + sd[i] * th * k[i] * sn * abs(sn) ** 0.35)
    v.append(c[-1])
    for i in range(n - 2):
        for j in range(seg):
            l = (j + 1) % seg
            f.append([i * seg + j, i * seg + l, (i + 1) * seg + l, (i + 1) * seg + j])
    e = (n - 2) * seg
    f += [[e + j, e + (j + 1) % seg, len(v) - 1] for j in range(seg)]
    h.put(np.array(v), f)


def plain(h, c, half, R):
    """A box with no bevel (a zip's tooth)."""
    v = np.array([(x, y, z) for x in (-1, 1) for y in (-1, 1) for z in (-1, 1)]) * half
    h.put(v @ np.asarray(R).T + c, [[0, 1, 3, 2], [4, 6, 7, 5], [0, 4, 5, 1], [2, 3, 7, 6], [0, 2, 6, 4], [1, 5, 7, 3]])


def stud(h, c, n, r, ht, kind='cone', spin=0.0):
    """A spike on leather: a collar at its foot, then a cone, a four-sided pyramid or a dome."""
    R = frame(n) @ turn_z(spin)
    if kind == 'pyramid':
        h.tube([(r * 1.22, -0.002), (r * 1.22, 0.0016), (r * 1.02, 0.0024), (r * 0.62, ht * 0.62), (0, ht)], c, R, 4)
    elif kind == 'star':
        h.tube([(r * 1.12, -0.002), (r * 1.12, 0.0024), (r * 0.98, ht * 0.26), (r * 0.52, ht * 0.70), (0, ht * 1.12)], c, R, 6)
    else:
        h.tube([(r * 1.16, -0.001), (r * 1.10, 0.0032), (r * 0.80, ht * 0.42), (r * 0.42, ht * 0.80), (0, ht)], c, R, 8)


def tooth(h, c, n, up, w, ht, d=0.007, taper=0.8, b=0.0032):
    """A blocky tooth: its middle, the way it faces, its up (the end it narrows to)."""
    z = norm(up - np.asarray(n) * np.dot(up, n))
    x = np.cross(n, z)
    import bmesh
    bm = bmesh.new()
    bmesh.ops.create_cube(bm, size=2)
    for v in bm.verts:
        k = taper if v.co[2] > 0 else 1
        v.co = (v.co[0] * w * k, v.co[1] * d, v.co[2] * ht)
    bmesh.ops.bevel(bm, geom=bm.edges[:], offset=b, segments=2, profile=0.6, affect='EDGES', clamp_overlap=True)
    h._bm(bm, c, np.stack([x, -np.asarray(n), z], 1) * A(1, 1, 1))


def tufts(bf, hf):
    """Blades of fur laid over the coat, for its ragged outline: (the body's, the head's)."""
    rg = np.random.default_rng(12)

    def lock(h, fn, p, d, ln, w, lift):
        q, n = (x[0] for x in project(fn, [p], -0.003, 8))
        d = norm(d - n * (d @ n) * 0.9)
        s = np.cross(d, n)
        c = [q, q + d * ln * 0.30 + n * (0.0022 + lift * 0.25), q + d * ln * 0.65 + n * (0.0026 + lift * 0.65), q + d * ln + n * (0.002 + lift)]
        h.rope(c, [w * 0.55, w, w * 0.60, 0.0001], 3, side=s, flat=0.34)
    b, h = Hard(), Hard()
    for sx, m in SIDES:
        def ring(c, ax, r, n, ln, w, lift, skip=None, jit=0.35):
            F = frame(ax, (0, 1, 0))
            ph = rg.uniform(0, TAU)
            for j in range(n):
                a = ph + TAU * (j + rg.uniform(-jit, jit)) / n
                o = F[:, 0] * np.cos(a) + F[:, 1] * np.sin(a)
                p = c + o * r
                if skip is not None and skip(p):
                    continue
                k = rg.uniform(0.75, 1.25)
                lock(b, bf, p * m, (np.asarray(ax) + o * 0.10 + np.cross(ax, o) * rg.uniform(-.25, .25)) * m, ln * k, w * rg.uniform(.8, 1.2), lift * rg.uniform(.6, 1.4))
        for t in (0.05, 0.36, 0.68):                                                      # upper arm
            ring(SHOULDER + (ELBOW - SHOULDER) * t, ARM, 0.066, 10, 0.050, 0.0070, 0.0065, lambda p: (p[0] < 0.185) & (t < 0.5))
        for z, r in ((0.232, 0.066), (0.200, 0.066), (0.168, 0.063), (0.136, 0.060), (0.104, 0.056)):   # out of the shorts, down the calf
            ring(A(0.108, 0.002, z), norm(A(0.02, 0, -1)), r, 10, 0.044, 0.0070, 0.0065)
        ring(A(0.115, 0.010, 0.078), norm(A(0, -0.35, -0.8)), 0.058, 10, 0.028, 0.0055, 0.004)
        ring(WRIST - ARM * 0.004, ARM, 0.054, 12, 0.024, 0.0050, 0.002)                          # over the paw, out from under the wrap
        for y, z, n0 in ((0.040, 0.806, 7), (0.022, 0.796, 8), (0.002, 0.786, 8), (-0.018, 0.776, 7)):                 # cheeks: three rows sweeping back and down
            for j in range(n0):
                z1 = z + 0.034 - 0.088 * j / (n0 - 1)
                p = A(0.150, y + 0.012 * np.sin(j * 2.1), z1)
                lock(h, hf, p * m, norm(A(0.55, 0.62, -0.30 - 0.11 * j)) * m, rg.uniform(0.034, 0.052), rg.uniform(.0060, .0085), rg.uniform(.006, .013))
        for p, d, ln in (((0.112, -0.060, 0.882), (0.55, 0.75, 0.35), 0.034), ((0.114, -0.052, 0.876), (0.75, 0.65, 0.10), 0.036), ((0.108, -0.066, 0.872), (0.7, 0.7, -0.1), 0.030),      # the brow's frayed end
                         ((0.108, 0.000, 0.880), (0.6, -0.5, 0.75), 0.026), ((0.116, 0.000, 0.872), (0.8, -0.4, 0.45), 0.026), ((0.100, 0.002, 0.888), (0.4, -0.4, 0.9), 0.024)):          # and the ear's root
            lock(h, hf, A(*p) * m, A(*d) * m, ln, 0.0068, 0.006)
    return b, h


def jacket_at(x, z, lift=0.005, back=False):
    """A place on the jacket's front (or back) at this x and height: (point, normal)."""
    q, n = project(jacket_fn, [(x, 0.13 if back else -0.135, z)], lift)
    return q[0], n[0]


def parts():
    out = []

    def field(name, painter, f, tris, w):
        v, q = f.mesh()
        out.append((name, painter, v, q.tolist(), tris, w))

    def hard(name, painter, h, w):
        v, q = h.out()
        out.append((name, painter, v, q, None, w))

    hd = head()
    bd = body()
    field('head', 'head', hd, 9900, 'head_skin')
    field('body', 'body', bd, 9200, 'body')
    field('shorts', 'shorts', shorts(), 4000, 'shorts')
    field('jacket', 'jacket', jacket(), 3300, 'near')
    t1, t2 = tufts(bd.fn(), hd.fn())
    hard('tufts', 'tuft', t1, 'body')
    hard('ruff', 'ruff', t2, 'head_skin')

    # eyes and lids ------------------------------------------------------------------------------------------------------
    h, lids = Hard(), Hard()
    for sx, m in SIDES:
        e = EYE * m
        R = frame(norm(A(0.22 * sx, -1, -0.02)))
        a = np.linspace(0, np.pi * 0.62, 10)
        h.tube([(EYE_R * np.sin(t), EYE_R * np.cos(t)) for t in a], e, R, 20)
        for top, tilt, el0, el1 in ((True, 0.60, 7, 86), (False, 0.12, 34, 80)):       # the brow cuts across her eye; a heavy rim under it
            c, s = np.cos(tilt), np.sin(tilt) * sx
            L = np.stack([A(c, 0, s), A(0, 1, 0), A(-s, 0, c)], 1)
            if not top:
                L = L @ np.diag([1.0, 1.0, -1.0])
            nu, nv, sh, fc = 13, 4, [], []
            for r in (EYE_R + 0.0042, EYE_R + 0.0002):
                for i in range(nv):
                    for j in range(nu):
                        az = np.radians(-100) + np.radians(200) * j / (nu - 1)
                        el = np.radians(el0 + (el1 - el0) * i / (nv - 1)) + (0 if top else 0.10 * np.cos(az))
                        sh.append((r * np.cos(el) * np.sin(az), -r * np.cos(el) * np.cos(az), r * np.sin(el)))
            N = nu * nv
            for i in range(nv - 1):
                for j in range(nu - 1):
                    p = i * nu + j
                    fc += [[p, p + 1, p + nu + 1, p + nu], [N + p + nu, N + p + nu + 1, N + p + 1, N + p]]
            fc += [[N + j, N + j + 1, j + 1, j] for j in range(nu - 1)]
            lids.put(np.array(sh) @ L.T + e, fc)
    hard('eyes', 'eyes', h, 'head')
    hard('lids', 'lids', lids, 'head')

    # teeth: uppers off the skull, lowers off the jaw -------------------------------------------------------------------------
    up, lo = Hard(), Hard()
    for h, sg, row in ((up, -1, ((0.0050, 0.0135, 0.0140, 0.0215), (-0.0190, 0.0040, 0.0100, 0.0130), (-0.0365, -0.0060, 0.0080, 0.0080), (0.0265, 0.0190, 0.0086, 0.0110))),
                       (lo, 1, ((0.0280, -0.0020, 0.0104, 0.0115), (0.0095, -0.0145, 0.0088, 0.0095), (-0.0090, -0.0165, 0.0092, 0.0085), (-0.0270, -0.0180, 0.0086, 0.0070), (-0.0430, -0.0185, 0.0074, 0.0055)))):
        for u, v, w, ht in row:                                                          # (where on the snarl's plane, half width, half height)
            q, n = cheek(u, v, 0.0080 if sg > 0 else 0.0085)
            tooth(h, q[0], norm(n[0] + SN_N), up3 * sg, w, ht, 0.0085, 0.76, 0.0064)
    q, n = lay([(0.024, -0.212, 0.7340)], 0.0000)                                       # the little one showing at the front
    tooth(up, q[0], n[0], -up3, 0.0036, 0.0055, 0.004, 0.5, 0.0015)
    hard('teeth', 'teeth', up, 'head')
    hard('teeth_low', 'teeth', lo, 'jaw')

    # the plaster on her cheek: a pad and two ends, creased apart ----------------------------------------------------------------
    h = Hard()
    o, n = (x[0] for x in lay([(-0.132, -0.086, 0.7960)]))
    u = norm(np.cross(up3, n))
    u = norm(u * 0.92 - np.cross(n, u) * 0.36)
    v = np.cross(n, u)
    for c, hx, hy, nx in ((-0.0188, 0.0086, 0.0148, 6), (0, 0.0098, 0.0154, 7), (0.0188, 0.0086, 0.0148, 6)):
        g = np.array([[o + u * (c + hx * i) + v * hy * j * (1 - 0.13 * (abs(i) > .9) * (abs(j) > .9) * (c != 0)) for i in np.linspace(-1, 1, nx)] for j in np.linspace(-1, 1, 7)])
        q, _ = lay(g.reshape(-1, 3), 0.0022 if c else 0.0032)
        h.sheet(q.reshape(g.shape), 0.0046, 0.5)
    hard('plaster', 'plaster', h, 'head')

    for i, sp in enumerate((SPIKES[:2], SPIKES[2:5], SPIKES[5:])):
        h = Hard()
        for a in sp:
            blade(h, *a)
        hard(f'hair{i + 1}', 'hair', h, f'hair{i + 1}')

    # collar, lapels and the leather's edges --------------------------------------------------------------------------------------
    leather, trim, metal, zips = Hard(), Hard(), Hard(), Hard()
    for sx, m in SIDES:
        g = collar_grid(m)
        leather.sheet(g if sx > 0 else g[:, ::-1], 0.0085)
        rim = np.concatenate([g[:, 0], g[-1, 1:]])
        trim.rope(rim, 0.0050, 5)
        trim.rope(g[0], 0.0048, 5)
        trim.rope(g[-1] * 0.90 + g[0] * 0.10 + A(0, 0, 0), 0.0022, 5) if False else None
        for t in (0.05, 0.17, 0.285, 0.40, 0.53, 0.68, 0.86):                             # the spikes round it
            j = t * (g.shape[1] - 1)
            i = int(j)
            a = g[2:4, i:i + 2].mean((0, 1))
            c1 = g[3, i + 1] - g[3, i]
            c2 = g[4, i] - g[2, i]
            nn = norm(np.cross(c1, c2))
            nn = nn if nn @ (a - A(0, 0, a[2])) > 0 else -nn
            stud(metal, a + nn * 0.0045, nn, 0.0150, 0.0200, 'star', 30 * t)
        l = lapel_grid(m)
        leather.sheet(l if sx > 0 else l[:, ::-1], 0.0080)
        edge = np.concatenate([l[0], l[1:, -1], l[-1, ::-1][1:], l[::-1, 0][1:]])
        trim.rope(edge, 0.0044, 5, True)
        for (r, c), kind, sz in (((1.1, 2.9), 'star', 0.0098), ((1.7, 1.2), 'star', 0.0104), ((3.6, 1.9), 'star', 0.0094)):
            i, j = int(r), int(c)
            a = l[i, j] * (1 - r % 1) + l[i + 1, j] * (r % 1)
            nn = norm(np.cross(l[i + 1, j] - l[i, j], l[i, j + 1] - l[i, j]))
            nn = nn if nn[1] < 0 else -nn
            stud(metal, a + nn * 0.004, nn, sz, 0.0130, kind, 20 * r)
        # shoulder spikes, behind the collar and out to the armhole
        q, n = armhole_ring(m)
        idx = np.argsort(-q[:, 2])[:7]
        idx = idx[np.argsort(q[idx, 1])]
        for i in idx[::1][:6]:
            a = q[i] + (A(0.075 * sx, 0.010, 0.665) - q[i]) * 0.24
            a, nn = (x[0] for x in project(jacket_fn, [a], 0.0045))
            stud(metal, a, nn, 0.0095, 0.0200)
        a, nn = jacket_at(0.128 * sx, 0.606, 0.0045)
        stud(metal, a, nn, 0.0078, 0.0105)
        # the front edge: piping, a zip's teeth, its stop at the hem
        z = np.linspace(0.4340, 0.584, 20)
        fe = np.array([jacket_at((front_edge(q_) + 0.0015) * sx, q_, 0.0)[0] for q_ in z])
        fn_ = np.array([jacket_at((front_edge(q_) + 0.0015) * sx, q_, 0.0)[1] for q_ in z])
        trim.rope(fe, 0.0058, 6)
        z2 = np.linspace(0.446, 0.520, 11)
        for i, q_ in enumerate(z2):
            a, nn = jacket_at((front_edge(q_) - 0.0045) * sx, q_, 0.001)
            plain(zips, a, (0.0040, 0.0032, 0.0017), np.eye(3))
        a, nn = jacket_at((front_edge(0.4400) + 0.004) * sx, 0.4395, 0.0085)
        zips.bevel_box(a, (0.0072, 0.0034, 0.0105), frame(norm(A(0.45 * sx, 0, 1)), (1, 0, 0)), 0.0022)
        # hem band and its loop
        ang = np.linspace(np.radians(41), np.radians(180), 24)
        hem = np.array([[JA[0] * 1.0 * np.sin(t) * sx, 0.006 - JB[0] * np.cos(t), 0.4490] for t in ang])
        hem, hn = project(jacket_fn, hem, 0.0045)
        leather.strap(hem[::sx], hn[::sx], 0.0140, 0.0038)
        for k in (4, 12):
            t_ = np.gradient(hem, axis=0)[k]
            leather.bevel_box(hem[k] + hn[k] * 0.005, (0.0052, 0.0030, 0.0165), np.stack([norm(t_), -hn[k], np.cross(norm(t_), -hn[k])], 1), 0.0014)
        # the slanting pocket zip, a pull at either end
        a0, a1 = A(0.108 * sx, 0, 0.532), A(0.136 * sx, 0, 0.470)
        line = np.array([jacket_at(*(a0 + (a1 - a0) * t)[[0, 2]], 0.0050)[0] for t in np.linspace(0, 1, 12)])
        ln = np.array([jacket_at(*(a0 + (a1 - a0) * t)[[0, 2]], 0.0050)[1] for t in np.linspace(0, 1, 12)])
        leather.strap(line, ln, 0.0062, 0.0020)
        d = norm(line[-1] - line[0])
        for i in range(1, 11):
            plain(zips, line[i] + ln[i] * 0.0020, (0.0028, 0.0016, 0.0017), np.stack([norm(np.cross(d, ln[i])), -ln[i], d], 1))
        for i, w in ((1, 0.012), (9, 0.011)):                                             # little hooked pulls
            c = line[i] + ln[i] * 0.0040
            o_ = norm(A(0.9 * sx, 0, 0.35))
            o_ = norm(o_ - ln[i] * (o_ @ ln[i]))
            hook = path([c, c + o_ * w * 0.7 + up3 * 0.003, c + o_ * w - up3 * 0.004, c + o_ * w * 0.7 - up3 * 0.010], 9)
            zips.rope(hook, 0.0017, 6)
        # seams across the panel and shoulder
        a = np.array([jacket_at(x * sx, 0.556 - 0.12 * (x - 0.12), 0.0048)[0] for x in np.linspace(0.124, 0.150, 5)])
        trim.rope(a, 0.0020, 5)
        # shards of torn leather and fur at the shoulder's edge
        for i in idx[-4:]:
            a = q[i]
            dr = norm(norm(a - SHOULDER * m) * 0.4 + A(0.85 * sx, 0.55, 0.05))
            leather.rope(path([a - dr * 0.006, a + dr * 0.018 + up3 * 0.001, a + dr * 0.038 - up3 * 0.007], 6), [0.010, 0.0105, 0.0085, 0.0060, 0.0032, 0.0003], 6, side=np.cross(dr, up3), flat=0.42)
    hard('leather', 'leather', leather, 'near')
    hard('trim', 'trim', trim, 'near')
    hard('studs', 'metal', metal, 'near')
    hard('zips', 'zip', zips, 'near')

    # belt ------------------------------------------------------------------------------------------------------------------------
    waist = lambda p: smin(shorts_fn(p), torso_shapes()[1][0](p), 0.01)
    h, st = Hard(), Hard()
    p, g = around(waist, 0.4180, 44, 0.0030, 0.0, 0.25)
    p[:, 2] += 0.005 * np.cos(np.linspace(0, TAU, 44, endpoint=False)) * -1
    h.strap(p, g, 0.0200, 0.0085, True)
    for deg in (-150, -110, -66, -30, 24, 66, 110, 150, 180):                               # joints between its plates
        i = int(round((deg % 360) / 360 * 44)) % 44
        h.bevel_box(p[i] + g[i] * 0.006, (0.0030, 0.0042, 0.0212), np.stack([np.cross(-g[i], up3), -g[i], up3], 1), 0.0014)
    for deg in (-132, -90, -49, 90, 131, 165, 203):
        i = (deg % 360) / 360 * 44
        a, b = int(i) % 44, (int(i) + 1) % 44
        c, n = p[a] * (1 - i % 1) + p[b] * (i % 1), norm(g[a] + g[b])
        stud(st, c + n * 0.0082, n, 0.0135, 0.0125, 'star', 0)
    hard('belt', 'belt', h, 'hips')
    c, n = p[0] + g[0] * 0.0125, norm(g[0])
    R = np.stack([np.cross(-n, up3), -n, up3], 1)
    b = Hard()
    W, H_ = 0.0345, 0.0270
    for dx, dz, hx, hz in ((0, H_, W + 0.004, 0.0040), (0, -H_, W + 0.004, 0.0040), (W, 0, 0.0040, H_ + 0.003), (-W, 0, 0.0040, H_ + 0.003)):
        b.bevel_box(c + R @ A(dx, 0, dz), (hx, 0.0048, hz), R, 0.0018)
    b.bevel_box(c + R @ A(-0.0215, -0.003, 0), (0.0105, 0.0034, 0.0032), R, 0.0014)
    b.bevel_box(c + R @ A(0.0235, -0.003, 0), (0.0085, 0.0034, 0.0032), R, 0.0014)
    stud(b, c + n * -0.002, n, 0.0088, 0.0125, 'star')
    hard('buckle', 'buckle', b, 'hips')
    hard('belt_studs', 'metal', st, 'hips')

    # the honey jar: fat ridged rolls, its wand standing in it, honey running down ----------------------------------------------------
    ax = norm(JAR_AXIS)
    R = frame(ax, (1, 0, 0))
    h = Hard()
    prof = [(0, -0.0330), (0.014, -0.0325), (0.0215, -0.0285), (0.0235, -0.0225)]
    for zc, r in ((-0.0130, 0.0325), (0.0025, 0.0350), (0.0175, 0.0320)):
        prof += [(r - 0.0060, zc - 0.0076), (r - 0.0014, zc - 0.0050), (r, zc), (r - 0.0014, zc + 0.0050), (r - 0.0062, zc + 0.0074)]
    prof += [(0.0200, 0.0262), (0.0238, 0.0275), (0.0252, 0.0308), (0.0230, 0.0345), (0.0170, 0.0355), (0.0125, 0.0330), (0.0115, 0.0270), (0, 0.0260)]
    h.tube(prof, JAR, R, 16)
    side = norm(np.cross(A(0, -1, 0), ax))
    for t0, pts, r in ((0, [(0.034, 0.012), (0.0385, 0.002), (0.037, -0.010), (0.031, -0.014)], 0.0062), (0, [(-0.024, 0.024), (-0.034, 0.012), (-0.035, 0.000)], 0.0050)):     # a run of honey down its side
        q = [JAR + side * a * 0.80 + A(0, -1, 0) * abs(a) * 0.62 + ax * b_ for a, b_ in pts]
        q = path(q, 8)
        h.rope(q, r * np.array([.5, .85, 1, 1, 1, 1, 1.15, .6]), 8)
    hard('jar', 'honey', h, 'jar')
    h = Hard()
    b0, n0 = p[4] + g[4] * 0.009, norm(g[4])                                                       # the gold clips that hold it to the belt
    for k, w in ((2.9, 0.0052), (3.7, 0.0044)):
        i = int(k)
        c0, n0 = p[i] * (1 - k % 1) + p[i + 1] * (k % 1) + g[i] * 0.009, norm(g[i])
        h.bevel_box(c0, (w, 0.0050, 0.0225 if k < 3 else 0.0150), np.stack([np.cross(-n0, up3), -n0, up3], 1), 0.0022)
    hard('jar_clip', 'honey', h, 'hips')
    h = Hard()
    s0 = JAR + ax * 0.020
    h.tube([(0, -0.052), (0.006, -0.052), (0.0125, -0.046), (0.0085, -0.041), (0.0145, -0.035), (0.0090, -0.029), (0.0145, -0.023), (0.0085, -0.017), (0.0115, -0.010), (0.0062, -0.004), (0.0062, 0.018)], s0 + ax * 0.006, R, 12)    # its ridged head, down in the honey
    h.tube([(0.0066, 0.0), (0.0070, 0.030), (0.0066, 0.066), (0.0074, 0.072), (0.0070, 0.077), (0, 0.0785)], s0, R, 10)
    hard('wand', 'wood', h, 'wand')
    h = Hard()
    b0 = JAR - ax * 0.0290 + A(0, -0.006, 0)
    dr = [b0 + A(-0.012, -0.004, 0.008), b0 + A(-0.004, -0.006, -0.004), b0 + A(0, -0.006, -0.022), b0 + A(0.001, -0.006, -0.040), b0 + A(0.001, -0.006, -0.054), b0 + A(0.001, -0.006, -0.0635)]
    h.rope(path(dr, 14), [0.0090, 0.0105, 0.0095, 0.0075, 0.0052, 0.0040, 0.0034, 0.0034, 0.0042, 0.0064, 0.0088, 0.0094, 0.0074, 0.0004], 10)
    hard('drip', 'honey', h, 'drip')

    # wraps: wide pink bandage, wound up each forearm, every turn lapping the last -----------------------------------------------------
    h = Hard()
    for sx, m in SIDES:
        ax_ = norm(WRIST - ELBOW) * m
        F = frame(ax_, (0, 1, 0))
        turns = [(0.136, 0.0610, 8), (0.108, 0.0690, -7), (0.079, 0.0755, 9), (0.050, 0.0770, -6), (0.022, 0.0765, 7)]
        for k, (along, r, tilt) in enumerate(turns):
            n = 20
            a = np.linspace(0, TAU, n, endpoint=False)
            d = np.cos(a)[:, None] * F[:, 0] + np.sin(a)[:, None] * F[:, 1]
            off = np.radians(tilt) * r * np.sin(a + k * 1.9) + 0.0030 * np.sin(3 * a + k)
            prof = [(-0.0185, -0.0060), (-0.0190, 0.0026), (-0.0165, 0.0042), (0.0, 0.0030), (0.0135, 0.0006), (0.0185, -0.0050)]      # (toward the elbow it stands proud of the turn above)
            v = np.concatenate([ELBOW * m + ax_ * (along + off + q)[:, None] + d * (r + e + 0.0010 * np.sin(5 * a + k * 2))[:, None] for q, e in prof])
            fc = [[i_ * n + j, i_ * n + (j + 1) % n, (i_ + 1) * n + (j + 1) % n, (i_ + 1) * n + j] for i_ in range(len(prof) - 1) for j in range(n)]
            h.put(v, fc if sx > 0 else [q[::-1] for q in fc])
        c = ELBOW * m + ax_ * 0.140 + A(0, -1, 0) * 0.046 - PALM * m * 0.031                           # its loose end
        h.sheet(np.array([[c + ax_ * a_ + norm(A(0, -0.55, 0) - PALM * m * 0.8) * (0.006 * np.sin(a_ * 60)) + norm(np.cross(ax_, A(0, -0.55, 0) - PALM * m * 0.8)) * b_ for b_ in np.linspace(-0.012, 0.012, 4)] for a_ in np.linspace(0, 0.034, 5)]), 0.003)
    hard('wraps', 'wrap', h, 'wraps')

    # claws, and the light that comes up in them with her temper (drawn by the game: glow_claw) ---------------------------------------
    h, gl = Hard(), Hard()
    own, gown = [], []
    for bone, s, pts, r, back in CLAWS:
        claw(h, pts, r, back)
        own.append((bone, h.n))
        if not bone.startswith('toes'):
            claw(gl, pts, r, back, 0.0032, 5)
            gown.append((bone, gl.n))
    global OWNERS
    OWNERS = {'claws': own, 'claw_glow': gown}
    hard('claws', 'claw', h, 'claws')
    hard('claw_glow', 'glow', gl, 'claw_glow')

    # frayed threads round the rips and cuffs -------------------------------------------------------------------------------------------
    h = Hard()
    rg = np.random.default_rng(9)
    o, n = (x[0] for x in project(shorts_fn, [RIP]))
    u = norm(np.cross(n, up3) * -1)
    v = np.cross(n, u)
    for i in range(26):
        a = TAU * i / 26 + rg.uniform(-.08, .08)
        q = o + u * (0.042 * np.cos(a) + 0.005) + v * 0.0212 * np.sin(a) * (1 if np.cos(a) < .3 else .8)
        q, nn = (x[0] for x in project(shorts_fn, [q], 0.0006))
        d = norm(-(u * np.cos(a) * 0.5 + v * np.sin(a)) + nn * rg.uniform(0.0, 0.5) + u * rg.uniform(-.5, .5))
        ln = rg.uniform(0.004, 0.009)
        h.rope([q - d * 0.004, q + d * ln * 0.5, q + d * ln], [0.0022, 0.0015, 0.0002], 3, flat=0.6)
    # the flap of cloth folded up over the rip
    fl = np.array([[o + u * x + v * (0.0220 + y) + n * (0.004 + 0.5 * y + 0.006 * (1 - (x / 0.036) ** 2)) for x in np.linspace(-0.034, 0.036, 9)] for y in (0, 0.004 + 0.0, 0.009)])
    fl[2] += (rg.uniform(-0.004, 0.005, (9, 1))) * v
    h.sheet(fl, 0.0032)
    for sx, m in SIDES:
        F = frame(CUFF_AX * m, (1, 0, 0))
        for i in range(24):
            a = TAU * i / 24 + rg.uniform(-.1, .1)
            q = (CUFF_C * m) + (F[:, 0] * np.cos(a) + F[:, 1] * np.sin(a)) * 0.10 + CUFF_AX * m * 0.010
            q, nn = (x[0] for x in project(shorts_fn, [q], 0.004))
            q = q + CUFF_AX * m * (0.0100 - leg_axis(q[None], m)[0])
            ln = rg.uniform(0.006, 0.020)
            d = norm(CUFF_AX * m + nn * rg.uniform(-.1, .5) + np.cross(CUFF_AX * m, nn) * rg.uniform(-.6, .6))
            h.rope([q - d * 0.008, q + d * ln * 0.45, q + d * ln], [0.0120 * rg.uniform(.7, 1.3), 0.0075, 0.0003], 3, side=np.cross(CUFF_AX * m, nn), flat=0.45)
    hard('fray', 'shorts', h, 'shorts')
    return [(a, b, on_head(v) if a in ON_HEAD else on_jar(v) if a in ON_JAR else on_hand(v) if a in ON_HAND else v, *rest) for a, b, v, *rest in out]


ON_HEAD = ('head', 'eyes', 'lids', 'teeth', 'teeth_low', 'plaster', 'ruff', 'hair1', 'hair2', 'hair3')
ON_JAR = ('jar', 'wand', 'drip')
ON_HAND = ('body', 'tufts', 'claws', 'claw_glow')
OWNERS = {}
