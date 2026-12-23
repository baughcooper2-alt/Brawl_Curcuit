"""Darwin's shapes, from his key art (handoff/references-2026-12-23/darwin-final.png): a heavy-jawed gorilla of plain round muscle
under short painted fur, tan chest, fists and feet, and a steel helmet with a glass dome over his brain, its air hose round his neck."""
import os

import numpy as np

import rig
from anatomy import *
from pelage import cuff, tufts
from sdf import *

X = A(1, 1, 1)
both = lambda f: [f(m, s) for m, s in ((X, '.l'), (MIRROR, '.r'))]


def C(pts, r):
    """A bent sausage through the points, a radius each."""
    pts = [np.asarray(p, float) for p in pts]
    s = [cone(a, b, x, y) for a, b, x, y in zip(pts, pts[1:], r, r[1:])]
    return Shape(lambda p: np.min([q(p) for q in s], 0), np.min([q.lo for q in s], 0), np.max([q.hi for q in s], 0))


# --- Face ---------------------------------------------------------------------------------------------------------------
UP = np.array([(-0.0860, 0.6120), (-0.070, 0.5975), (-0.045, 0.5885), (-0.018, 0.5850), (0.018, 0.5850), (0.045, 0.5885), (0.070, 0.5975), (0.0860, 0.6120)])
LOW = np.array([(-0.0860, 0.6085), (-0.076, 0.5800), (-0.058, 0.5640), (-0.030, 0.5570), (0, 0.5555), (0.030, 0.5570), (0.058, 0.5640), (0.076, 0.5800), (0.0860, 0.6085)])
EYE, EYE_R = A(0.0385, -0.106, 0.6500), A(0.0300, 0.029, 0.0285)


def curve(c, x):
    from numpy import interp                                          # (rounded: the average of three samples)
    return (interp(x - 0.006, *c.T) + interp(x, *c.T) + interp(x + 0.006, *c.T)) / 3


def mouth(p):
    """In the front view: how far outside the open mouth's outline."""
    x, z = p[:, 0], p[:, 2]
    return np.maximum(np.maximum((z - curve(UP, x)) * 0.8, (curve(LOW, x) - z) * 0.8), np.abs(x) - 0.0840)


_M = [ell((0, -0.096, 0.583), (0.108, 0.094, 0.056)), ell((0, -0.086, 0.545), (0.094, 0.084, 0.050)), ell((0, -0.100, 0.600), (0.080, 0.076, 0.042))]


def muzzle(p):
    return smin(smin(_M[0](p), _M[1](p), 0.035), _M[2](p), 0.02)


def face():
    f = Field((-0.19, -0.23, 0.48), (0.19, 0.09, 0.75), 0.0021)
    f.add(Shape(muzzle, A(-0.115, -0.2, 0.49), A(0.115, 0.01, 0.65)))
    for m, _ in ((X, 0), (MIRROR, 0)):
        f.add(ell(A(0.043, -0.078, 0.651) * m, (0.044, 0.050, 0.043)), 0.010)                                                  # round the eyes
        f.cut(ell(EYE * m, EYE_R + 0.0004), 0.003)
        f.add(C([EYE * m + A(-0.024 * m[0], -0.013, -0.018), EYE * m + A(0, -0.0205, -0.0265), EYE * m + A(0.025 * m[0], -0.010, -0.016)], (0.004, 0.0055, 0.004)), 0.007)   # lower lid
        f.add(C([A(0.0085, -0.160, 0.657) * m, A(0.030, -0.155, 0.6745) * m, A(0.058, -0.136, 0.694) * m, A(0.083, -0.106, 0.696) * m], (0.0125, 0.0150, 0.0165, 0.0120)), 0.006)  # brow
        f.add(ell(A(0.021, -0.170, 0.6270) * m, (0.0205, 0.019, 0.0160)), 0.008)                                               # nostril wings
    f.add(ell((0, -0.172, 0.632), (0.026, 0.023, 0.0175)), 0.010)
    f.add(cone((0, -0.150, 0.622), (0, -0.136, 0.655), 0.017, 0.015), 0.016)
    for m in (X, MIRROR):
        f.cut(ell(A(0.0190, -0.1885, 0.6235) * m, (0.0095, 0.011, 0.0068), frame((0, 0, 1), norm(A(1, 0, 0.35 * m[0])))), 0.004)
    shell = lambda p: np.maximum(mouth(p), -(muzzle(p) + 0.017))
    f.cut(Shape(lambda p: np.where(p[:, 1] < -0.03, shell(p), 0.05), A(-0.11, -0.22, 0.54), A(0.11, -0.03, 0.64)), 0.0035)
    return f


def ear(m):
    c, R = A(0.147, -0.022, 0.668) * m, frame(norm(A(0.62 * m[0], -0.78, 0.05)), (0, 0, 1))         # its x is up, z the way it faces
    f = Field(c - 0.07, c + 0.07, 0.0019)
    f.add(ell(c, (0.049, 0.044, 0.0160), R))
    f.add(ell(c - R[:, 2] * 0.012, (0.034, 0.032, 0.018), R), 0.01)
    f.cut(ell(c + R[:, 2] * 0.0125, (0.0355, 0.0305, 0.0135), R), 0.006)
    f.add(ell(c + A(-0.018 * m[0], -0.002, -0.004), (0.017, 0.015, 0.012), R), 0.008)
    return f


def teeth():
    f = Field((-0.11, -0.21, 0.54), (0.10, -0.03, 0.64), 0.0017)
    f.add(Shape(lambda p: np.where(p[:, 1] < -0.03, np.maximum(np.maximum(muzzle(p) + 0.0065, -(muzzle(p) + 0.022)), mouth(p) - 0.006), 0.05), A(-0.1, -0.2, 0.545), A(0.09, -0.031, 0.635)))
    return f


# --- Body ---------------------------------------------------------------------------------------------------------------
E, W = J['lowerarm.l'], J['hand.l']
AX = norm(W - E)
FORE = (E + W) / 2 + A(0.006, 0, 0.012)
FR = frame(AX, (1, 0, 0))
HIP, KNEE, ANKLE = J['upperleg.l'], J['lowerleg.l'], J['foot.l']
SHO = A(0.212, 0.032, 0.578)


CHEST = [ell(A(0.074, -0.066, 0.456) * m, (0.084, 0.060, 0.062), frame((0, 0, 1), norm(A(1, 0.30 * m[0], 0)))) for m in (X, MIRROR)]
ABS = [ell(A(x * s, y, z), (rx, ry, rz)) for x, y, z, rx, ry, rz in ((0.036, -0.072, 0.372, 0.044, 0.034, 0.030), (0.034, -0.072, 0.318, 0.042, 0.032, 0.030), (0.028, -0.068, 0.268, 0.038, 0.030, 0.032)) for s in (1, -1)]


def bare(p):
    """How far outside the bare skin of his front."""
    p = np.asarray(p, np.float32)
    x, z = np.abs(p[:, 0]), p[:, 2]
    pec = np.sqrt(((x - 0.066) / 0.092) ** 2 + ((z - 0.449) / 0.074) ** 2) - 1
    mid = np.sqrt((x / 0.078) ** 2 + ((z - 0.330) / 0.118) ** 2) - 1
    d = np.minimum(pec * 0.070, mid * 0.078)
    return np.where(p[:, 1] < -0.012, d, 0.05)


def pelt(voxel=0.0032, far=0.05, head=True):
    """All of him that is one skin: torso, arms, legs, the back of his head."""
    f = Field((-0.56, -0.28, -0.06), (0.56, 0.36, 0.82), voxel, far)
    f.add(ell((0, 0.018, 0.500), (0.176, 0.112, 0.100)))                                             # ribs
    f.add(ell((0, 0.006, 0.372), (0.122, 0.092, 0.120)), 0.045)                                       # waist
    f.add(ell((0, 0.018, 0.262), (0.122, 0.094, 0.066)), 0.035)                                       # hips
    for m in (X, MIRROR):
        f.add(ell(A(0.090, 0.082, 0.535) * m, (0.098, 0.060, 0.090), frame((0, 0, 1), norm(A(1, -0.25 * m[0], 0)))), 0.030)     # shoulder blades
        f.add(ell(A(0.112, 0.052, 0.420) * m, (0.062, 0.064, 0.110)), 0.030)                         # lats
        f.add(cone(A(0.050, 0.040, 0.640) * m, A(0.175, 0.036, 0.612) * m, 0.058, 0.056), 0.035)      # up to the neck
        f.add(ell(A(0.052, 0.080, 0.262) * m, (0.066, 0.054, 0.058)), 0.018)                         # seat
    if head:
        f.add(ell((0, 0.004, 0.655), (0.121, 0.118, 0.082)), 0.03)                                   # the back of the head, up into the helmet
        f.add(ell((0, -0.030, 0.685), (0.116, 0.112, 0.050)), 0.02)
    for q in CHEST:
        f.add(q, 0.012)
    f.add(ell((0, -0.045, 0.325), (0.084, 0.046, 0.115)), 0.020)
    for q in ABS:
        f.add(q, 0.024)
    for m in (X, MIRROR):
        a = lambda p: np.asarray(p, float) * m
        R = FR * np.array([[m[0]], [1], [1]]) * np.array([m[0], 1, 1])
        mid = (SHO + E) / 2
        f.add(ell(a(SHO + A(0.016, -0.004, -0.004)), (0.106, 0.104, 0.098)), 0.020)                   # the cap of the shoulder
        f.add(cone(a(SHO), a(E), 0.078, 0.076), 0.015)
        f.add(ell(a(mid + A(0.006, -0.036, -0.012)), (0.072, 0.064, 0.080)), 0.014)                   # biceps
        f.add(ell(a(mid + A(0.026, 0.040, -0.010)), (0.070, 0.066, 0.090)), 0.014)                    # triceps
        f.add(cone(a(E), a(W), 0.086, 0.066), 0.012)
        f.add(ell(a(FORE - AX * 0.020 + FR[:, 0] * 0.018), (0.108, 0.106, 0.118), R), 0.022)          # forearm
        f.add(ell(a(FORE - AX * 0.004 - FR[:, 1] * 0.030), (0.088, 0.084, 0.112), R), 0.018)
        f.add(cone(a(HIP + A(0.006, 0, 0)), a(KNEE + A(0.004, 0, 0)), 0.088, 0.066), 0.020)
        f.add(ell(a((0.112, -0.030, 0.215)), (0.074, 0.066, 0.078)), 0.016)                          # thigh
        f.add(cone(a(KNEE), a(ANKLE + A(0, 0.004, 0.035)), 0.062, 0.060), 0.016)
        f.add(ell(a(KNEE + A(0.006, 0.026, -0.030)), (0.058, 0.056, 0.058)), 0.012)                   # calf
    return f


def foot(m):
    c = A(0.118, 0, 0)
    f = Field(A(0.0, -0.26, -0.01) if m is X else A(-0.26, -0.26, -0.01), A(0.26, 0.13, 0.12) if m is X else A(0.0, 0.13, 0.12), 0.0026)
    f.add(ell((c + A(0.000, 0.040, 0.030)) * m, (0.057, 0.058, 0.040)))
    f.add(ell((c + A(0.008, -0.045, 0.030)) * m, (0.080, 0.095, 0.037)), 0.03)
    f.add(cone((c + A(-0.003, 0.012, 0.066)) * m, (c + A(0.004, -0.04, 0.040)) * m, 0.040, 0.040), 0.03)
    for i, (x, y, r) in enumerate(TOES):
        a, b = A(x * 0.80 + 0.118, y + 0.062, 0.030), A(x + 0.118, y, r * 0.93)
        f.add(cone(a * m, b * m, r * 0.86, r), 0.006)
        f.add(ell((b + A(0, -0.004, 0)) * m, (r * 1.02, r * 1.15, r * 0.95)), 0.005)
    f.keep(lambda p: -p[:, 2], 0.010)
    return f


TOES = [(-0.057, -0.150, 0.0285), (-0.0085, -0.166, 0.0250), (0.0345, -0.156, 0.0230), (0.0710, -0.133, 0.0210), (0.0985, -0.102, 0.0185)]


# --- Fists: made closed, the way his clips hold them, then opened out to the rest pose -----------------------------------------
def rot_x(d):
    c, s = np.cos(np.radians(d)), np.sin(np.radians(d))
    return np.array([[1, 0, 0, 0], [0, c, -s, 0], [0, s, c, 0], [0, 0, 0, 1.0]])


HF = REST['hand.l'][:3, :3]                       # x across the knuckles, y down the hand, z ...
CURL = {f: (28, 34) for f in ('index', 'middle', 'ring', 'pinky')} | {'thumb': (19, 31)}


def closed(f):
    """The finger's two joints in the closed fist, and what brings each back to rest."""
    a, b = REST[f + '1.l'], REST[f + '2.l']
    a2 = a @ rot_x(CURL[f][0])
    b2 = a2 @ np.linalg.inv(a) @ b @ rot_x(CURL[f][1])
    return a2, b2, a @ np.linalg.inv(a2), b @ np.linalg.inv(b2)


ACROSS = norm(REST['middle1.l'][:3, 0])
SPREAD = {'index': 0.0505, 'middle': 0.0180, 'ring': -0.0165, 'pinky': -0.0495}
SIZE = {'index': (0.0330, 0.0325), 'middle': (0.0340, 0.0340), 'ring': (0.0330, 0.0325), 'pinky': (0.0285, 0.0290)}


def palm():
    c = W + HF[:, 1] * 0.058
    f = Field(c - 0.16, c + 0.16, 0.0028)
    k = norm(J['index1.l'] - J['pinky1.l'])
    k = norm(k - HF[:, 1] * (k @ HF[:, 1]))
    R = np.stack([k, HF[:, 1], np.cross(k, HF[:, 1])], 1)
    f.add(box(c + A(0.006, 0, 0), (0.112, 0.054, 0.046), 0.032, R))
    f.add(cone(W - HF[:, 1] * 0.03, W + HF[:, 1] * 0.03, 0.062, 0.060), 0.03)
    f.add(ell(J['thumb1.l'] + k * 0.020 - HF[:, 1] * 0.0, (0.036, 0.040, 0.034)), 0.02)
    return f, k


def finger(f, k):
    a, b, ia, ib = closed(f)
    if f == 'thumb':
        o = k * 0.040 + HF[:, 1] * 0.012
        p, q, d = a[:3, 3] + o, b[:3, 3] + o, b[:3, 1]
        g = Field(np.minimum(p, q) - 0.10, np.maximum(p, q) + 0.10, 0.0024)
        g.add(cone(p, q, 0.027, 0.026))
        g.add(box(q + d * 0.024, (0.0245, 0.036, 0.0240), 0.019, b[:3, :3]), 0.012)
    else:
        w, t = SIZE[f]
        side = norm(np.where(np.dot(a[:3, 0], k) > 0, 1, -1) * a[:3, 0])
        o = side * SPREAD[f]
        p, q = a[:3, 3] + o, b[:3, 3] + o
        d1, d2 = (norm(m[:3, :3] @ rot_x(x)[:3, 1][:3]) for m, x in ((a, 22), (b, 58)))
        q = p + d1 * (np.linalg.norm(q - p) + 0.012)
        g = Field(np.minimum(p, q) - 0.11, np.maximum(p, q) + 0.11, 0.0024)
        out = norm(-np.cross(np.cross(d1, d2), d1))                                              # the back of the finger
        F1 = np.stack([side, d1, np.cross(side, d1)], 1)
        F2 = np.stack([side, d2, np.cross(side, d2)], 1)
        g.add(box((p + q) / 2 - d1 * 0.004 + out * 0.000, (w, np.linalg.norm(q - p) / 2 + 0.027, t), 0.023, F1))
        g.add(box(q + d2 * 0.021, (w * 0.985, 0.041, t * 0.97), 0.024, F2), 0.006)
    v, fs = g.mesh()
    # which joint: past the fold's bisector it's the second's
    n = norm(norm(a[:3, 1]) + norm(b[:3, 1])) if f == 'thumb' else norm(d1 + d2)
    s = smooth(-0.012, 0.012, (v - (q if f != 'thumb' else q)) @ n)
    H = np.concatenate([v, np.ones((len(v), 1))], 1)
    M = (1 - s)[:, None, None] * ia + s[:, None, None] * ib
    r = np.einsum('nij,nj->ni', M, H)[:, :3]
    wt = np.zeros((len(v), len(NAMES)))
    wt[:, NAMES.index(f + '1.l')], wt[:, NAMES.index(f + '2.l')] = 1 - s, s
    return r, fs, wt


def flip(v, w=None):
    """His right side from his left."""
    if w is None:
        return v * MIRROR
    o = [NAMES.index(n[:-2] + {'.l': '.r', '.r': '.l'}[n[-2:]]) if n[-2:] in ('.l', '.r') else i for i, n in enumerate(NAMES)]
    return v * MIRROR, w[:, o]


# --- Brain: stripes that grow themselves into folds (Swift-Hohenberg) on an egg, each raised to a round tube ------------------------
def brain():
    """Round fat lobes packed side by side, a groove down the middle: each the ground nearest one short crooked fold."""
    v, f = ico(7)
    rng = np.random.default_rng(11)
    k = np.arange(42) + .5
    ph, th = np.arccos(1 - 2 * k / 42), np.pi * (1 + 5 ** .5) * k                                  # evenly over the ball
    c = np.stack([np.cos(th) * np.sin(ph), np.sin(th) * np.sin(ph), np.cos(ph)], 1)
    c[:, 0] = np.where(np.abs(c[:, 0]) < .17, np.where(c[:, 0] < 0, -.17, .17), c[:, 0])            # none across the middle
    c /= np.linalg.norm(c, axis=1, keepdims=True)
    d = rng.normal(size=c.shape)
    d -= (d * c).sum(1)[:, None] * c
    d *= (rng.uniform(.04, .24, len(c)) / np.linalg.norm(d, axis=1))[:, None]
    a, b = c - d, c + d
    w = v + .055 * (np.stack([fbm(v * 3.1 + 9 * s, 5 + s, 2) for s in range(3)], 1) - .5) * 2        # their edges wander
    near = np.full((2, len(v)), 9.0)
    for q, e in zip(a, b):
        s = np.clip((w - q) @ (e - q) / max(1e-9, (e - q) @ (e - q)), 0, 1)
        x = np.linalg.norm(w - q - s[:, None] * (e - q), axis=1)
        near = np.sort(np.concatenate([near, x[None]]), 0)[:2]
    g = np.minimum((near[1] - near[0]) / .34, np.abs(w[:, 0]) / .13)                               # 0 in a groove
    h = np.sqrt(np.maximum(0, 1 - (1 - np.clip(g, 0, 1)) ** 2.0))
    n = v / BRAIN_R
    n /= np.linalg.norm(n, axis=1, keepdims=True)
    P = v * BRAIN_R * .93 + n * (0.026 * h - 0.012)[:, None]
    P[:, 2] = np.maximum(P[:, 2], -0.098)
    return P + BRAIN, [tuple(t) for t in f.tolist()], h


def split(v, f, u):
    e = np.sort(np.concatenate([f[:, [0, 1]], f[:, [1, 2]], f[:, [2, 0]]]), 1)
    q, inv = np.unique(e, axis=0, return_inverse=True)
    m = inv.reshape(3, -1) + len(v)
    a, b, c = f.T
    return np.concatenate([v, v[q].mean(1)]), np.concatenate([np.stack(t, 1) for t in ((a, m[0], m[2]), (b, m[1], m[0]), (c, m[2], m[1]), (m[0], m[1], m[2]))]), np.concatenate([u, u[q].mean(1)])


def ico(n):
    g = (1 + 5 ** 0.5) / 2
    v = np.array([(-1, g, 0), (1, g, 0), (-1, -g, 0), (1, -g, 0), (0, -1, g), (0, 1, g), (0, -1, -g), (0, 1, -g), (g, 0, -1), (g, 0, 1), (-g, 0, -1), (-g, 0, 1)], float)
    f = np.array([(0, 11, 5), (0, 5, 1), (0, 1, 7), (0, 7, 10), (0, 10, 11), (1, 5, 9), (5, 11, 4), (11, 10, 2), (10, 7, 6), (7, 1, 8), (3, 9, 4), (3, 4, 2), (3, 2, 6), (3, 6, 8), (3, 8, 9),
                  (4, 9, 5), (2, 4, 11), (6, 2, 10), (8, 6, 7), (9, 8, 1)])
    v /= np.linalg.norm(v, axis=1, keepdims=True)
    for _ in range(n):
        v, f, _u = split(v, f, np.zeros(len(v)))
        v /= np.linalg.norm(v, axis=1, keepdims=True)
    return v, f


# --- Helmet: a steel band whose sides drop to the ear caps, a light box on the brow, an air hose down round the neck -------------------
CAP = A(0.134, 0.004, 0.672)
LAMP = A(0, -0.158, 0.734)
HOSE = [A(0.140, 0.040, 0.640), A(0.146, 0.044, 0.606), A(0.142, 0.012, 0.575), A(0.128, -0.050, 0.552), A(0.104, -0.104, 0.532), A(0.072, -0.137, 0.516), A(0.036, -0.152, 0.506)]
SLITS = (-0.0135, 0.0, 0.0135)


def band_z(th):
    """The band's middle and half height round his head (0 at the front)."""
    s = np.sin(th) ** 2
    front, back = np.maximum(0, np.cos(th)), np.maximum(0, -np.cos(th))
    return 0.716 + 0.014 * front ** 2 - 0.004 * back - 0.006 * s ** 4, 0.0215 + 0.016 * s ** 3 + 0.010 * back ** 2


def helmet():
    f = Field((-0.20, -0.21, 0.60), (0.20, 0.20, 0.80), 0.0020)
    r = A(0.136, 0.142)

    def ring(p, out=0.0, thick=0.0085, dz=0.0, k=1.0):
        q = p[:, :2] - COLLAR[:2]
        th = np.arctan2(q[:, 0], -q[:, 1])
        d = (np.sqrt(((q / (r + out)) ** 2).sum(1)) - 1) * r.min()
        c, h = band_z(th)
        a, b = np.abs(d) - thick + 0.004, np.abs(p[:, 2] - c - dz) - h * k + 0.004
        return np.hypot(np.maximum(a, 0), np.maximum(b, 0)) + np.minimum(np.maximum(a, b), 0) - 0.004
    lo, hi = A(-0.19, -0.19, 0.62), A(0.19, 0.19, 0.79)
    f.add(Shape(ring, lo, hi))
    f.add(Shape(lambda p: ring(p, 0.004, 0.0085, 0.0, 0.0) - 0.0, lo, hi), 0.004)                      # a raised line along the middle
    f.add(Shape(lambda p: np.maximum(np.sqrt(((p[:, :2] - COLLAR[:2]) ** 2 / r ** 2).sum(1)) * 0.136 - 0.136, np.abs(p[:, 2] - 0.716) - 0.006), lo, hi))   # its floor, under the brain
    for m in (X, MIRROR):
        x = A(m[0], 0, 0)
        c = CAP * m
        f.add(cone(c - x * 0.020, c - x * 0.004, 0.036, 0.040), 0.010)
        cyl = lambda c, r, h, k: Shape(lambda p: (lambda a, b: np.hypot(np.maximum(a, 0), np.maximum(b, 0)) + np.minimum(np.maximum(a, b), 0) - k)(np.linalg.norm((p - c)[:, 1:], axis=1) - r + k, np.abs(p[:, 0] - c[0]) - h + k), c - 0.06, c + 0.06)
        f.add(cyl(c + x * 0.004, 0.0400, 0.0145, 0.005), 0.003)
        f.cut(cyl(c + x * 0.0195, 0.0300, 0.0045, 0.0015), 0.001)
        f.add(cyl(c + x * 0.012, 0.0235, 0.0120, 0.005), 0.001)
        f.cut(cyl(c + x * 0.0245, 0.0140, 0.0030, 0.001), 0.001)
    f.add(box(LAMP + A(0, 0.012, 0), (0.0390, 0.0240, 0.0310), 0.006), 0.002)
    f.cut(box(LAMP + A(0, -0.0125, 0), (0.0280, 0.0032, 0.0205), 0.002), 0.001)
    for x in (-0.030, -0.010, 0.010, 0.030):                                                            # vents at the back
        f.cut(box((x, 0.140, 0.714), (0.0060, 0.020, 0.0150), 0.002), 0.001)
    return f


def hose():
    """Ribbed tube from behind each ear cap, forward over the collar bones to a plate on his chest."""
    f = Field((-0.21, -0.21, 0.46), (0.21, 0.20, 0.70), 0.0022)
    from forms import curve as line
    for m in (X, MIRROR):
        P = line([p * m for p in HOSE], 90)
        s = np.concatenate([[0], np.cumsum(np.linalg.norm(np.diff(P, axis=0), axis=1))])
        at = lambda u: np.array([np.interp(u, s, P[:, i]) for i in range(3)])
        L = s[-1]
        n = 6
        for i in range(n):                                                                              # the rubber part, ring by ring
            a, b = L * 0.60 * i / n, L * 0.60 * (i + 1) / n
            f.add(cone(at(a + 0.002), at(b - 0.002), 0.0185, 0.0205), 0.0012)
        for a, b in ((0.60, 0.79), (0.81, 1.0)):                                                         # two steel plates
            p, q = at(L * a), at(L * b)
            f.add(box((p + q) / 2, (0.0190, 0.0195, np.linalg.norm(q - p) / 2), 0.006, frame(q - p, A(0, -0.6, 1))), 0.001)
    t = np.linspace(-0.2, np.pi + 0.2, 26)                                                               # the collar at the back of his neck
    for dz in (0.0, 0.026):
        f.add(C([A(np.cos(a) * 0.138, 0.012 + np.sin(a) * 0.118, 0.622 + dz + 0.010 * np.sin(a)) for a in t], [0.0165] * len(t)), 0.0015)
    return f


# --- Fur ----------------------------------------------------------------------------------------------------------------
def furred():
    """His body with small tufts where its outline breaks: wrists, elbows, ankles, the ends of his shoulders."""
    f = pelt()
    dn = A(0, 0, -1)
    for m in (X, MIRROR):
        R = FR * np.array([[m[0]], [1], [1]]) * np.array([m[0], 1, 1])
        a = lambda p: np.asarray(p, float) * m
        ax = AX * m
        cuff(f, a(FORE + AX * 0.088), R, ax, 0.068, 0.070, 15, 0.050, 0.020, 0.010, 0.0, 0.010)
        cuff(f, a(FORE + AX * 0.060), R, ax, 0.080, 0.082, 13, 0.046, 0.020, 0.010, 0.5, 0.012)
        for al, bk, ot in ((0.00, 0.074, 0.030), (0.03, 0.078, 0.004), (0.045, 0.066, 0.046), (0.075, 0.068, 0.020)):
            o = E + AX * al + A(ot, bk - 0.012, 0)
            tufts(f, a(o), a(A(0.12, 0.40, -0.9)), a(A(0.004, 0.006, 0)), 0.044, 0.022, 0.012)
        for th in (-50, -15, 20, 55):
            c, s = np.cos(np.radians(th)), np.sin(np.radians(th))
            tufts(f, a(SHO + A(0.092 * c + 0.012, 0.084 * s, -0.050)), a(A(0.10 * c, 0.10 * s, -1)), a(A(0.010 * c, 0.010 * s, 0)), 0.040, 0.024, 0.012)
        cuff(f, a(ANKLE + A(0, 0.004, 0.058)), np.eye(3), dn, 0.050, 0.050, 13, 0.034, 0.016, 0.008, 0.2, 0.009)
        for z, th in ((0.150, 60), (0.145, 100), (0.150, 20)):
            c, s = np.cos(np.radians(th)), np.sin(np.radians(th))
            tufts(f, a(KNEE + A(0.052 * c, 0.050 * s, z - KNEE[2])), a(A(0.10 * c, 0.15 * s, -1)), a(A(0.006 * c, 0.006 * s, 0)), 0.036, 0.018, 0.010)
    return f


def ruff():
    """The fur that frames his face: down the cheeks and under the jaw."""
    f = Field((-0.19, -0.21, 0.44), (0.19, 0.09, 0.72), 0.0024)
    f.add(C([(-0.112, -0.040, 0.690), (-0.116, -0.040, 0.620), (-0.100, -0.056, 0.560), (-0.060, -0.080, 0.522), (0, -0.092, 0.510), (0.060, -0.080, 0.522), (0.100, -0.056, 0.560), (0.116, -0.040, 0.620), (0.112, -0.040, 0.690)],
            (0.020, 0.024, 0.030, 0.030, 0.030, 0.030, 0.030, 0.024, 0.020)))
    for m in (X, MIRROR):
        for (x, y, z), w, ln, r in (((0.124, -0.044, 0.628), (0.35, 0.25, -0.9), 0.040, 0.016), ((0.120, -0.052, 0.596), (0.35, 0.18, -0.9), 0.042, 0.018), ((0.108, -0.064, 0.566), (0.30, 0.05, -1), 0.042, 0.018)):
            tufts(f, A(x, y, z) * m, A(*w) * m, A(0, 0, 0), ln, r, 0.010)
    return f


def parts():
    out = []

    def put(name, painter, v, f, tris, **k):
        out.append(dict(name=name, painter=painter, v=np.asarray(v, float), f=[tuple(int(i) for i in q) for q in f], tris=tris, **k))
    head = lambda p: rig.only(p, 'head')
    body_w = lambda p: rig.weights(p, rig.BODY + ['head'])
    put('pelt', 'pelt', *furred().mesh(), 21000, skin=body_w, texels=1.0)
    put('ruff', 'ruff', *ruff().mesh(), 2200, skin=head, texels=1.2)
    put('face', 'face', *face().mesh(), 6500, skin=head, texels=1.9)
    put('teeth', 'teeth', *teeth().mesh(), 700, skin=head, texels=1.7)
    for s, m in (('l', X), ('r', MIRROR)):
        g = Field(EYE * m - 0.04, EYE * m + 0.04, 0.002)
        put('eye_' + s, 'eyes', *g.add(ell(EYE * m, EYE_R)).mesh(), 420, skin=head, texels=2.4)
        g = Field(A(0.045, -0.13, 0.67) * m - 0.075, A(0.045, -0.13, 0.67) * m + 0.075, 0.0019)
        g.add(C([A(0.0115, -0.1690, 0.6560) * m, A(0.032, -0.1650, 0.6660) * m, A(0.057, -0.1500, 0.6800) * m, A(0.080, -0.1220, 0.6865) * m, A(0.094, -0.1000, 0.6800) * m], (0.0065, 0.0105, 0.0120, 0.0105, 0.0045)))
        put('brow_' + s, 'brows', *g.mesh(), 420, skin=head, texels=1.6)
        put('foot_' + s, 'foot', *foot(m).mesh(), 1900, skin=lambda p, s=s: rig.weights(p, ['foot.' + s, 'lowerleg.' + s], 0.010))
    pm, k = palm()
    v, f = pm.mesh()
    put('palm_l', 'hand', v, f, 900, skin=lambda p: rig.weights(p, ['hand.l', 'lowerarm.l'], 0.010), open=0.65)
    put('palm_r', 'hand', flip(v), [q[::-1] for q in f], 900, skin=lambda p: rig.weights(p, ['hand.r', 'lowerarm.r'], 0.010), open=0.65)
    for n in CURL:
        v, f, w = finger(n, k)
        put(n + '_l', 'finger', v, f, 900, skin=near(v, w), texels=1.1, open=0.72)
        v, w = flip(v, w)
        put(n + '_r', 'finger', v, [q[::-1] for q in f], 900, skin=near(v, w), texels=1.1, open=0.72)
    v, f, h = brain()
    put('brain', 'brain', v, f, 9000, skin=lambda p: rig.only(p, 'brain_dome'), texels=1.1)
    put('helmet', 'steel', *helmet().mesh(), 7000, skin=head, texels=1.25)
    hw = lambda p: (lambda k: head(p) * k[:, None] + rig.only(p, 'chest') * (1 - k[:, None]))(smooth(0.520, 0.625, np.asarray(p)[:, 2]))
    put('hose', 'hose', *hose().mesh(), 4500, skin=hw, texels=0.9)
    return out


def near(v, w):
    """Weights for a thinned mesh, from the nearest points of the full one."""
    def fn(p):
        p = np.asarray(p, float)
        return np.concatenate([w[((q[:, None] - v[None]) ** 2).sum(2).argmin(1)] for q in np.array_split(p, max(1, len(p) // 100))])
    return fn
