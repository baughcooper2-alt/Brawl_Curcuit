"""Shapes and helpers the rebodied fighters share: sausages through points, hard-edged machine parts, weights by nearest bone."""
import numpy as np

from sdf import Shape, cone, frame, norm

X, MIRROR = np.array([1.0, 1, 1]), np.array([-1.0, 1, 1])
A = lambda *a: np.array(a, float)


def chain(pts, r):
    pts = [np.asarray(p, float) for p in pts]
    s = [cone(a, b, x, y) for a, b, x, y in zip(pts, pts[1:], r, r[1:])]
    return Shape(lambda p: np.min([q(p) for q in s], 0), np.min([q.lo for q in s], 0), np.max([q.hi for q in s], 0))


def curve(pts, n):
    """n points along a smooth line through pts (Catmull-Rom); works for radii too."""
    P = np.asarray(pts, float)
    P = P[:, None] if P.ndim == 1 else P
    P = np.concatenate([2 * P[:1] - P[1:2], P, 2 * P[-1:] - P[-2:-1]])
    out = []
    for u in np.linspace(0, len(P) - 3 - 1e-6, n):
        i = int(u)
        t = u - i
        a, b, c, d = P[i:i + 4]
        out.append(0.5 * (2 * b + (c - a) * t + (2 * a - 5 * b + 4 * c - d) * t * t + (3 * b - a - 3 * c + d) * t ** 3))
    return np.squeeze(np.array(out))


def flip_names(names):
    sw = {'.l': '.r', '.r': '.l', '.L': '.R', '.R': '.L'}
    return [names.index(n[:-2] + sw[n[-2:]]) if n[-2:] in sw and n[:-2] + sw[n[-2:]] in names else i for i, n in enumerate(names)]


def nearest(v, w):
    """Weights for a thinned mesh, from the nearest points of the full one."""
    def fn(p):
        p = np.asarray(p, float)
        return np.concatenate([w[((q[:, None] - v[None]) ** 2).sum(2).argmin(1)] for q in np.array_split(p, max(1, len(p) // 100))])
    return fn


def by_bone(p, names, shapes, use, soft=0.014, extra=None):
    p = np.asarray(p, float)
    d = np.full((len(p), len(names)), 9.0)
    for n in use:
        a, b, r = shapes[n]
        k = names.index(n)
        d[:, k] = cone(a, b, r, r)(p.astype(np.float32))
        if n[-2:].lower() in ('.l', '.r'):
            d[:, k] += 4 * np.maximum(0, (-1 if n[-1].lower() == 'l' else 1) * p[:, 0])
        if extra:
            d[:, k] += extra(n, p)
    w = np.exp(-np.minimum(60, (d - d.min(1, keepdims=True)) / soft))
    return w / w.sum(1, keepdims=True)


class Hard:
    """Machine parts: flat faces with their own corners (so edges stay crisp), each corner carrying (r, g, b, edge): the bevels
    are marked 1, for the painter to wear them bright. Every piece rides one bone."""

    def __init__(self, names):
        self.v, self.f, self.a, self.w, self.names = [], [], [], [], names
        self.smooth = False

    def face(self, q, col, e, bone):
        n = len(self.v)
        self.v += [np.asarray(p, float) for p in q]
        self.f.append(tuple(range(n, n + len(q))))
        self.a += [(*col, e)] * len(q)
        self.w += [bone] * len(q)

    def slab(self, poly, h, c, o, R, col, bone, cut=0.0, top=None, mirror=False):
        """A 2D outline (counter-clockwise, in R's x-y) standing h either way along R's z, its rims bevelled by c and its corners
        by cut. top: scale of the +z end."""
        P = np.asarray(poly, float)
        tag = [0] * len(P)
        if cut:
            Q, tag = [], []
            for i in range(len(P)):
                a, b, d = P[i - 1], P[i], P[(i + 1) % len(P)]
                Q += [b + norm(a - b) * cut, b + norm(d - b) * cut]
                tag += [1, 0]                                           # (the side after a cut corner's first point is the bevel)
            P = np.array(Q)
        m = P.mean(0)
        n = len(P)
        nx = np.roll(P, -1, 0) - P
        nx = np.stack([nx[:, 1], -nx[:, 0]], 1) / np.maximum(1e-9, np.linalg.norm(nx, axis=1, keepdims=True))
        nv = nx + np.roll(nx, 1, 0)
        nv = nv / np.maximum(0.3, (nv * nx).sum(1, keepdims=True))      # mitred inwards
        inn = P - nv * c
        k = 1.0 if top is None else top
        lay = [(inn, -h), (P, -h + c), (m + (P - m) * k, h - c), (m + (inn - m) * k, h)]
        L = [[o + R @ A(x, y, z) for x, y in q] for q, z in lay]
        if mirror:
            L = [[p * MIRROR for p in q] for q in L]
        go = (lambda q, e: self.face(q[::-1], col, e, bone)) if mirror else (lambda q, e: self.face(q, col, e, bone))
        for i in range(n):
            j = (i + 1) % n
            go([L[0][i], L[0][j], L[1][j], L[1][i]], 1)
            go([L[1][i], L[1][j], L[2][j], L[2][i]], tag[i])
            go([L[2][i], L[2][j], L[3][j], L[3][i]], 1)
        go(L[3], 0)
        go(L[0][::-1], 0)

    def box(self, o, half, c, R, col, bone, cut=None, **k):
        x, y, z = half
        self.slab([(-x, -y), (x, -y), (x, y), (-x, y)], z, c, o, R, col, bone, cut=c if cut is None else cut, **k)

    def tube(self, a, b, ra, rb, col, bone, n=8, c=0.004, mirror=False, x=(1, 0, 0), turn=0.5):
        """A many-sided rod from a to b."""
        a, b = np.asarray(a, float), np.asarray(b, float)
        t = (np.arange(n) + turn) * 2 * np.pi / n
        self.slab(np.stack([np.cos(t), np.sin(t)], 1) * ra, np.linalg.norm(b - a) / 2, c, (a + b) / 2, frame(b - a, x), col, bone, top=rb / ra, mirror=mirror)

    def ring(self, o, R, r0, r1, h, col, bone, n=28, c=0.004, inner=None, mirror=False):
        """A round collar about R's z: r0 inside, r1 outside, smooth round, hollow."""
        inner = col if inner is None else inner
        prof = [(r0, -h), (r1 - c, -h), (r1, -h + c), (r1, h - c), (r1 - c, h), (r0 + c, h), (r0, h - c), (r0, -h)]
        tag = [0, 1, 0, 1, 0, 1, 2]
        t = np.arange(n) * 2 * np.pi / n
        for i in range(len(prof) - 1):
            (ra, za), (rb, zb) = prof[i], prof[i + 1]
            for j in range(n):
                u, w = t[j], t[(j + 1) % n]
                q = [o + R @ A(np.cos(s) * r, np.sin(s) * r, z) for r, z, s in ((ra, za, u), (ra, za, w), (rb, zb, w), (rb, zb, u))]
                q = [p * MIRROR for p in q][::-1] if mirror else q
                self.face(q, inner if tag[i] == 2 else col, tag[i] % 2, bone)

    def done(self):
        v = np.array(self.v)
        w = np.zeros((len(v), len(self.names)))
        w[np.arange(len(v)), [self.names.index(b) for b in self.w]] = 1
        return v, self.f, np.array(self.a, float), w


def tube(pts, r, n=20, flat=1.0, side=(0, 1, 0), cap=True):
    """A smooth skinned rod through pts with a radius each (flat squashes it along side). attr: metres along, angle, 0, 0."""
    P, r = np.asarray(pts, float), np.asarray(r, float)
    T = np.gradient(P, axis=0)
    T /= np.linalg.norm(T, axis=1, keepdims=True)
    s = np.asarray(side, float) - T * (T @ np.asarray(side, float))[:, None]
    s /= np.linalg.norm(s, axis=1, keepdims=True)
    b = np.cross(T, s)
    th = np.arange(n) * 2 * np.pi / n
    v = (P[:, None] + r[:, None, None] * (np.cos(th)[None, :, None] * b[:, None] + flat * np.sin(th)[None, :, None] * s[:, None])).reshape(-1, 3)
    along = np.concatenate([[0], np.cumsum(np.linalg.norm(np.diff(P, axis=0), axis=1))])
    a = np.stack([np.repeat(along, n), np.tile(th, len(P)), np.zeros(len(v)), np.zeros(len(v))], 1)
    f = [(i * n + j, i * n + (j + 1) % n, (i + 1) * n + (j + 1) % n, (i + 1) * n + j) for i in range(len(P) - 1) for j in range(n)]
    if cap:
        f += [tuple(range(n))[::-1], tuple(range((len(P) - 1) * n, len(P) * n))]
    i = f[0]
    if np.cross(v[i[1]] - v[i[0]], v[i[3]] - v[i[0]]) @ (v[i[0]] - P[0]) < 0:
        f = [q[::-1] for q in f]
    return v, f, a


def band(fn, pts, width, lift=0.010, sink=0.006, n=40, smoothing=4, cols=None):
    """A flat ribbon laid along pts on the surface fn. width: one, or several along it. attr: across -1..1, along 0..1, 0, 0."""
    from sdf import project
    c = curve(np.asarray(pts, float), n)
    w = curve(np.atleast_1d(np.asarray(width, float)), n) if np.size(width) > 1 else np.full(n, float(width))
    q, m = project(fn, c, 0.0, 16)
    q = np.where(np.linalg.norm(q - c, axis=1, keepdims=True) < 0.08, q, c).astype(float)
    for _ in range(smoothing):
        q[1:-1] = 0.5 * q[1:-1] + 0.25 * (q[:-2] + q[2:])
        m[1:-1] = 0.5 * m[1:-1] + 0.25 * (m[:-2] + m[2:])
    m = m / np.linalg.norm(m, axis=1, keepdims=True)
    t = np.gradient(q, axis=0)
    b = np.cross(t, m)
    b /= np.linalg.norm(b, axis=1, keepdims=True)
    prof = [(-1, -sink), (-1.03, lift * 0.55), (-0.88, lift), (-0.45, lift), (0, lift), (0.45, lift), (0.88, lift), (1.03, lift * 0.55), (1, -sink)]
    k = len(prof)
    v = []
    for x, z in prof:                                                   # each column hugs the body on its own
        p = q + b * (w * x)[:, None]
        s, _ = project(fn, p, 0.0, 10)
        s = np.where(np.linalg.norm(s - p, axis=1, keepdims=True) < 0.03, s, p)
        for _ in range(2):
            s[1:-1] = 0.5 * s[1:-1] + 0.25 * (s[:-2] + s[2:])
        v.append(s + m * z)
    v = np.stack(v, 1).reshape(-1, 3)
    a = np.array([(x, i / (n - 1), 0, 0) for i in range(n) for x, _ in prof])
    f = [(i * k + j, i * k + j + 1, (i + 1) * k + j + 1, (i + 1) * k + j) for i in range(n - 1) for j in range(k - 1)]
    i = f[(n // 2) * (k - 1) + 3]
    if np.cross(v[i[1]] - v[i[0]], v[i[3]] - v[i[0]]) @ m[n // 2] < 0:
        f = [g[::-1] for g in f]
    return v, f, a
