"""Finn's meshes: one skin from nose to flukes, and his eyes. Each part is (name, painter, vertices, faces, triangles to keep, weight rule)."""
import functools

import numpy as np

from anatomy import *
from sdf import *
from solid import Hard

# his body in slices from nose to tail: how far back, its top, its bottom, half its width
ROWS = np.array([
    (-0.566, 0.530, 0.478, 0.060), (-0.560, 0.558, 0.440, 0.112), (-0.545, 0.590, 0.392, 0.166), (-0.515, 0.628, 0.332, 0.226), (-0.470, 0.662, 0.272, 0.276), (-0.410, 0.692, 0.216, 0.316),
    (-0.330, 0.714, 0.176, 0.346), (-0.230, 0.724, 0.150, 0.360), (-0.120, 0.720, 0.136, 0.358), (-0.010, 0.704, 0.134, 0.344), (0.090, 0.676, 0.146, 0.316), (0.180, 0.632, 0.170, 0.274),
    (0.260, 0.584, 0.204, 0.222), (0.320, 0.545, 0.242, 0.166), (0.355, 0.500, 0.300, 0.100), (0.385, 0.455, 0.360, 0.045), (0.395, 0.425, 0.390, 0.018)])
_Y = np.linspace(ROWS[0, 0], ROWS[-1, 0], 1200)


def _smooth_rows():
    k = np.exp(-0.5 * (np.arange(-60, 61) / 16.0) ** 2)
    k /= k.sum()
    out = []
    for c in (1, 2, 3):
        v = np.interp(_Y, ROWS[:, 0], ROWS[:, c])
        s = np.convolve(np.pad(v, 60, 'edge'), k, 'valid')
        w = np.clip(np.minimum(_Y - _Y[0], _Y[-1] - _Y) / 0.05, 0, 1)              # (the very ends stay as given: they are round already)
        out.append(v + (s - v) * w)
    return out


TOP, BOT, WID = _smooth_rows()


def _ratio(p):
    y = np.clip(p[:, 1], _Y[0], _Y[-1])
    t, b, w = (np.interp(y, _Y, v) for v in (TOP, BOT, WID))
    zc, hz = (t + b) / 2, (t - b) / 2
    u, v = np.abs(p[:, 0]) / np.maximum(w, 1e-3), np.abs(p[:, 2] - zc) / np.maximum(hz, 1e-3)
    n = 2.15                                                                      # (a little squarer than an ellipse: chubby)
    r = (u ** n + v ** n + 1e-12) ** (1 / n)
    return r, np.minimum(w, hz)


def trunk(p):
    """How far outside his body a place is (near enough)."""
    p = np.asarray(p, np.float32).copy()
    over = np.maximum(0, np.maximum(p[:, 1] - _Y[-1], _Y[0] - p[:, 1]))
    p[:, 1] = np.clip(p[:, 1], _Y[0], _Y[-1])
    f, m = _ratio(p)
    e = 0.004
    g = []
    for i in range(3):
        q = p.copy()
        q[:, i] += e
        g.append(((_ratio(q)[0] - f) / e) ** 2)
    g = g[0] + g[2] + np.minimum(g[1], 1.6 * (g[0] + g[2]))                       # (his ends are blunt: along him it isn't as near as it looks)
    d = np.clip((f - 1) / np.maximum(np.sqrt(g), 1.2), -0.2, 0.2)
    return np.where(over > 0, np.hypot(over, np.maximum(d, 0)), d).astype(np.float32)


def face_y(x, z):
    """How far forward his face is at (x, z)."""
    x, z = np.broadcast_arrays(np.asarray(x, float), np.asarray(z, float))
    lo, hi = np.full(x.shape, -0.60), np.full(x.shape, -0.15)
    for _ in range(26):
        m = (lo + hi) / 2
        out = trunk(np.stack([x.ravel(), m.ravel(), z.ravel()], -1)).reshape(x.shape) > 0
        lo, hi = np.where(out, m, lo), np.where(out, hi, m)
    return hi


# his smile, middle to corner
MOUTH_X = np.array([0.0, 0.035, 0.075, 0.118, 0.160, 0.198, 0.232, 0.258, 0.276, 0.288])
MOUTH_Z = np.array([0.4800, 0.4800, 0.4803, 0.4810, 0.4822, 0.4840, 0.4868, 0.4915, 0.4980, 0.5060])
MOUTH = np.stack([MOUTH_X, face_y(MOUTH_X, MOUTH_Z), MOUTH_Z], 1)

# three crescents behind each cheek, top to bottom, in the side picture
GILLS = [[(626, 224), (640, 246), (639, 268), (622, 284), (590, 293)], [(654, 233), (668, 255), (666, 279), (646, 296), (607, 305)], [(681, 258), (688, 274), (684, 291), (665, 304), (631, 313)]]


def on_side(y, z):
    """The place on his left side at (y, z)."""
    lo, hi = np.zeros_like(y), np.full_like(y, 0.5)
    for _ in range(24):
        m = (lo + hi) / 2
        inn = trunk(np.stack([m, y, z], -1)) < 0
        lo, hi = np.where(inn, m, lo), np.where(inn, hi, m)
    return np.stack([lo, y, z], -1)


@functools.lru_cache(None)
def gills():
    """[(points, half widths)] along each crescent on his left."""
    from forms import curve
    out = []
    for g in GILLS:
        q = np.asarray(curve([tuple(side_px(*c)) for c in g], 15))
        w = 0.0175 * np.sin(np.pi * np.linspace(0.03, 0.97, len(q)) ** 0.88) ** 1.35 + 0.0012
        out.append((on_side(q[:, 1], q[:, 2]), w))
    return out


def leaf(P, R, n, flat):
    """A flat blade along points P with half widths R, `flat` as thick as it is wide across direction n."""
    P, n = np.asarray(P, np.float32), unit(n).astype(np.float32)

    def fn(p):
        q = p + ((1 / flat - 1) * ((p - P[0]) @ n))[:, None] * n
        Q = P + ((1 / flat - 1) * ((P - P[0]) @ n))[:, None] * n
        d = None
        for a, b, r, s in zip(Q, Q[1:], R, R[1:]):
            c = cone(a, b, r, s)(q)
            d = c if d is None else smin(d, c, 0.012)
        return d * 0.62
    r = max(R) + 0.01
    return Shape(fn, P.min(0) - r, P.max(0) + r)


def rope(P, R):
    """A tube along a smooth line through P, as thick as R says."""
    from forms import curve
    P, R = np.asarray(curve(P, 40), np.float32), np.asarray(curve(R, 40), np.float32)

    def fn(p):
        d = np.full(len(p), 9.0, np.float32)
        for a, b, r, s in zip(P, P[1:], R, R[1:]):
            ab = b - a
            t = np.clip((p - a) @ ab / (ab @ ab), 0, 1)
            d = np.minimum(d, np.linalg.norm(p - a - t[:, None] * ab, axis=1) - r - (s - r) * t)
        return d
    return Shape(fn, P.min(0) - R.max(), P.max(0) + R.max())


FLUKE_N = unit(A(0, -0.92, 0.38))


def fluke_path():
    t = np.linspace(0, 1, 9)
    a, b, c, d = TAIL[4] + A(0, 0, -0.045), A(0.060, 0.508, 0.800), A(0.150, 0.525, 0.890), FLUKE + A(-0.012, 0, -0.018)
    P = ((1 - t) ** 3)[:, None] * a + (3 * t * (1 - t) ** 2)[:, None] * b + (3 * t * t * (1 - t))[:, None] * c + (t ** 3)[:, None] * d
    return P, np.interp(t, [0, 0.2, 0.45, 0.75, 0.92, 1], [0.046, 0.064, 0.072, 0.058, 0.040, 0.026])


# the fin's outline (how far back, how high)
FIN_LINE = [(-0.150, 0.690), (-0.075, 0.742), (0.010, 0.806), (0.085, 0.846), (0.130, 0.856), (0.158, 0.846), (0.164, 0.815), (0.158, 0.770), (0.166, 0.705), (0.200, 0.640), (0.245, 0.585), (0.160, 0.560), (0.0, 0.600), (-0.120, 0.640)]


def fin(p):
    from forms import curve
    L = np.asarray(curve([(0, a, b) for a, b in FIN_LINE + FIN_LINE[:1]], 90), np.float32)[:, 1:]
    q = p[:, 1:]
    d, inn = np.full(len(p), 9.0, np.float32), np.zeros(len(p), bool)
    for a, b in zip(L, L[1:]):
        ab = b - a
        t = np.clip((q - a) @ ab / max(1e-12, ab @ ab), 0, 1)
        d = np.minimum(d, np.linalg.norm(q - a - t[:, None] * ab, axis=1))
        c = (a[1] > q[:, 1]) != (b[1] > q[:, 1])
        inn ^= c & (q[:, 0] < (b[0] - a[0]) * (q[:, 1] - a[1]) / np.where(abs(b[1] - a[1]) < 1e-9, 1e-9, b[1] - a[1]) + a[0])
    d = np.where(inn, -d, d)
    th = np.interp(p[:, 2], [0.60, 0.70, 0.80, 0.86], [0.094, 0.074, 0.048, 0.030]) * (0.42 + 0.58 * np.sqrt(np.clip(-d / 0.075, 0, 1)))
    r = 0.017
    a, b = d + r, np.abs(p[:, 0]) - th + r
    return np.hypot(np.maximum(a, 0), np.maximum(b, 0)) + np.minimum(np.maximum(a, b), 0) - r


def leg(top, mid, low, paw, rt, rm, rl):
    """One leg on his left: a sturdy post and a round paw with four toes."""
    d = np.radians(SPLAY)
    fwd, out = A(np.sin(d), -np.cos(d), 0), A(np.cos(d), np.sin(d), 0)
    s = [(cone(top, mid, rt, rm), 0.05), (cone(mid, low, rm, rl), 0.03), (ell(paw + A(0, 0, 0.012) - fwd * 0.006, (0.098, 0.088, 0.048), np.stack([out, fwd, A(0, 0, 1)], 1)), 0.035)]
    toes = []
    for a, r, reach in ((-1.02, 0.0335, 0.074), (-0.34, 0.0385, 0.088), (0.34, 0.0385, 0.088), (1.02, 0.0335, 0.074)):
        c = paw + (fwd * np.cos(a) + out * np.sin(a) * 1.05) * reach
        c[2] = r - 0.002
        toes.append((c, r))
        s.append((cone(paw + (c - paw) * 0.45, c, r * 0.96, r), 0.014))
    return s, toes


FRONT, FRONT_TOES = leg(SHOULDER + A(-0.02, 0.0, 0.01), ELBOW, WRIST, PAW, 0.112, 0.088, 0.070)
HIND, HIND_TOES = leg(HIP + A(-0.02, 0.0, 0.02), KNEE, ANKLE, HINDPAW, 0.126, 0.094, 0.071)
FRONT_AXIS, HIND_AXIS = (SHOULDER, ELBOW, WRIST, PAW), (HIP, KNEE, ANKLE, HINDPAW)


@functools.lru_cache(None)
def skin():
    f = Field((-0.47, -0.62, -0.02), (0.47, 0.68, 1.05), 0.0052)
    lo, hi = f.lo, f.lo + f.vox * (f.n - 1)
    f._op(Shape(trunk, (-0.40, -0.60, 0.10), (0.40, 0.54, 0.76)), lambda a, b: np.minimum(b, f.far), 0)
    tail = [(TAIL[0] + A(0, -0.05, -0.01), 0.128), (TAIL[1] + A(0, -0.02, 0.0), 0.096), (TAIL[1] + A(0, 0.045, 0.045), 0.078), (TAIL[2] + A(0, 0.004, 0), 0.062), (TAIL[3], 0.050), (TAIL[4], 0.046)]
    f.add(rope([a for a, _ in tail], [r for _, r in tail]), 0.050)
    P, R = fluke_path()
    for sx, m in SIDES:
        f.add(leaf(P * m, R, FLUKE_N, 0.46), 0.030)
    f.add(Shape(fin, (-0.10, -0.17, 0.55), (0.10, 0.26, 0.87)), 0.035)
    for sx, m in SIDES:
        a = lambda p: tuple(np.asarray(p) * m)
        for part in (FRONT, HIND):
            for s, k in part:
                f.add(Shape(lambda p, s=s, m=m: s(p * m.astype(np.float32)), *_flip(s, sx)), k)
        f.add(ell(a((0.226, -0.400, 0.455)), (0.075, 0.075, 0.046)), 0.045)                # the cheek under it
        x = unit(A(0.62, -1, 0.10))                                                        # the eye's socket: round, seen from in front and a little outside
        k = EYE_R / 0.078
        f.add(ell(a(EYE + A(0.002, 0.024, 0.016)), (EYE_R * 1.11,) * 3), 0.040)                 # the round brow over it
        f.cut(ell(a(EYE + x * 0.055 * k), (0.0715 * k, 0.110 * k, 0.0690 * k), frame(x * m)[:, [0, 2, 1]]), 0.010)
        for Q, w in gills():
            for p, q, r, s in zip(Q, Q[1:], w, w[1:]):
                f.add(cone(a(p), a(q), r * 0.95, s * 0.95), 0.006)
        for p, q in zip(MOUTH, MOUTH[1:]):
            f.cut(cone(a(p), a(q), 0.0052, 0.0052), 0.006)
    f.keep(lambda p: 0.0 - p[:, 2], 0.010)                                                  # soles flat on the floor
    return f


def _flip(s, sx):
    if sx > 0:
        return s.lo, s.hi
    return A(-s.hi[0], s.lo[1], s.lo[2]), A(-s.lo[0], s.hi[1], s.hi[2])


def parts():
    v, q = skin().mesh()
    out = [('skin', 'skin', v, q.tolist(), 23000, 'skin')]
    h = Hard()
    for sx, m in SIDES:
        a = np.linspace(0, np.pi * 0.66, 13)
        h.tube([(EYE_R * np.sin(t), EYE_R * np.cos(t)) for t in a], EYE * m, frame(unit(A(0.62 * sx, -1, 0.02))), 28)
    v, q = h.out()
    out.append(('eyes', 'eyes', v, q, None, 'head'))
    return out
