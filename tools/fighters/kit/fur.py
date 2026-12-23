"""Fur as overlapping locks: leaf-shaped solids laid over a sculpted surface, each following its curve and lifting off at the tip."""
import numpy as np

from sdf import grad, norm, project


def lock(fn, at, flow, length, width, lift=0.012, sink=0.016, rows=7, across=4, thick=0.22, sway=0.0, tip=1.0):
    """One lock. at: where its root goes (put on the surface of fn); flow: the way it lies; lift: how far its tip stands off.
    sway: bows it sideways. Returns vertices, faces and (u along, v across -1..1, side 1 top 0 under) for the painter."""
    q, n = project(fn, np.asarray(at, float)[None], 0.0, 14)
    q, n = q[0].astype(float), n[0].astype(float)
    f = np.asarray(flow, float)
    f = norm(f - n * (f @ n))
    c, N, F = [], [], []
    step = length / (rows - 1)
    for i in range(rows):                                   # walk along the surface
        c.append(q.copy()); N.append(n.copy()); F.append(f.copy())
        s = np.cross(n, f)
        g = norm(f + s * sway * (i / (rows - 1) - 0.3))
        q = q + g * step
        q2, n2 = project(fn, q[None], 0.0, 8)
        if np.linalg.norm(q2[0] - q) < step * 0.9:          # (off an edge it carries straight on)
            q, n = q2[0].astype(float), norm(0.5 * n + 0.5 * n2[0])
        f = norm(g - n * (g @ n))
    c, N = np.array(c), np.array(N)
    for _ in range(2):                                      # an even bend, whatever it crosses
        c[1:-1] = 0.5 * c[1:-1] + 0.25 * (c[:-2] + c[2:])
        N[1:-1] = 0.5 * N[1:-1] + 0.25 * (N[:-2] + N[2:])
    N /= np.linalg.norm(N, axis=1, keepdims=True)
    F = np.gradient(c, axis=0)
    F /= np.maximum(1e-9, np.linalg.norm(F, axis=1, keepdims=True))
    v, a = [], []
    for i in range(rows):
        t = i / (rows - 1)
        s = (t - 0.42) / 0.58
        w = width * 0.5 * (0.26 + 0.74 * np.sin(t / 0.42 * np.pi / 2) if t < 0.42 else 1 - max(0, s) ** (1.0 + 0.35 * tip)) + 0.0004
        h = -sink * (1 - t) ** 3 + lift * t ** 1.7 + 0.004
        sd = norm(np.cross(N[i], F[i]))
        for side in (1, 0):
            for j in range(across + 1):
                x = 2 * j / across - 1
                hump = (1 - x * x) * thick * width * (0.35 + 0.65 * np.sin(np.pi * min(1, t + 0.2))) * (1 - t ** 4)
                v.append(c[i] + sd * (x * w) + N[i] * (h + (hump if side else -0.25 * hump)))
                a.append((t, x, side))
    k = across + 1
    fs = []
    for i in range(rows - 1):
        for side in (0, 1):
            o, p = (2 * i + (1 - side)) * k, (2 * i + 2 + (1 - side)) * k
            for j in range(across):
                q4 = (o + j, o + j + 1, p + j + 1, p + j)
                fs.append(q4[::-1] if side else q4)
    return np.array(v), fs, np.array(a)


class Coat:
    """A heap of locks as one part: each vertex keeps its place on its lock, its lock's number and where the lock is rooted."""

    def __init__(self, seed=1):
        self.v, self.f, self.a, self.root, self.n, self.k = [], [], [], [], 0, 0
        self.rng = np.random.default_rng(seed)

    def add(self, fn, at, flow, length, width, jit=0.12, **kw):
        r = self.rng
        length *= 1 + r.uniform(-jit, jit)
        width *= 1 + r.uniform(-jit, jit) * 0.7
        kw.setdefault('sway', r.uniform(-0.35, 0.35))
        v, f, a = lock(fn, at, flow, length, width, **kw)
        q = project(fn, np.asarray(at, float)[None])[0][0]
        self.f += [tuple(i + self.n for i in p) for p in f]
        self.n += len(v)
        self.v.append(v)
        self.a.append(np.concatenate([a, np.full((len(v), 1), float(self.k))], 1))
        self.root.append(np.repeat(q[None], len(v), 0))
        self.k += 1

    def mirror(self):
        """The other side too."""
        M = np.array([-1.0, 1, 1])
        m = self.n
        self.f += [tuple(i + m for i in p)[::-1] for p in self.f]
        self.v += [v * M for v in self.v]
        self.root += [v * M for v in self.root]
        self.a += [a + np.array([0, 0, 0, self.k]) for a in self.a]
        self.n, self.k = 2 * m, 2 * self.k
        return self

    def done(self):
        c = np.concatenate
        return c(self.v), self.f, c(self.a), c(self.root)
