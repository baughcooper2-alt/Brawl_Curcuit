"""Small signed-distance modelling kit (numpy + the OpenVDB module that ships with Blender).

Shapes are functions p (N, 3) -> distance. A Field unions them on a grid, blending by `k` metres, and turns the zero
surface into a mesh. Units: metres, z up, the fighter faces -y, his left is +x."""
import numpy as np


def V(*a):
    return np.array(a, dtype=np.float32)


def norm(v):
    v = np.asarray(v, dtype=np.float64)
    return v / max(1e-12, np.linalg.norm(v))


def frame(z, x_hint=(1, 0, 0)):
    """Rotation whose columns are x, y, z axes, z along the given direction."""
    z = norm(z)
    x = np.asarray(x_hint, float) - z * np.dot(x_hint, z)
    if np.linalg.norm(x) < 1e-4:
        x = np.array([0, 1, 0.]) - z * z[1]
    x = norm(x)
    return np.stack([x, np.cross(z, x), z], 1)


class Shape:
    def __init__(self, fn, lo, hi):
        self.fn, self.lo, self.hi = fn, np.asarray(lo, float), np.asarray(hi, float)

    def __call__(self, p):
        return self.fn(np.asarray(p, dtype=np.float32))


def cone(a, b, ra, rb):
    """Capsule from a to b, radius ra to rb."""
    a, b = V(*a), V(*b)
    ab = b - a
    L2 = float(ab @ ab)

    def fn(p):
        t = np.clip((p - a) @ ab / L2, 0, 1)
        return np.linalg.norm(p - a - t[:, None] * ab, axis=1) - (ra + (rb - ra) * t)
    r = max(ra, rb)
    return Shape(fn, np.minimum(a, b) - r, np.maximum(a, b) + r)


def ell(c, r, R=None):
    """Ellipsoid, optionally turned by R (columns: its axes)."""
    c, r = V(*c), V(*r)
    M = np.eye(3, dtype=np.float32) if R is None else np.asarray(R, dtype=np.float32)

    def fn(p):
        q = (p - c) @ M
        k0 = np.linalg.norm(q / r, axis=1)
        k1 = np.linalg.norm(q / (r * r), axis=1)
        return np.where(k0 < 1e-5, -r.min(), k0 * (k0 - 1) / np.maximum(k1, 1e-9))
    e = np.abs(M) @ r
    return Shape(fn, c - e, c + e)


def box(c, h, rad=0.004, R=None):
    c, h = V(*c), V(*h)
    M = np.eye(3, dtype=np.float32) if R is None else np.asarray(R, dtype=np.float32)

    def fn(p):
        q = np.abs((p - c) @ M) - (h - rad)
        return np.linalg.norm(np.maximum(q, 0), axis=1) + np.minimum(q.max(1), 0) - rad
    e = np.abs(M) @ h
    return Shape(fn, c - e, c + e)


def spike(a, b, r, bend=(0, 0, 0), flat=1.0, side=(1, 0, 0)):
    """A fur tuft: a cone from a (radius r) to a point at b, bowed by `bend` and flattened across `side`."""
    a, b, bend = V(*a), V(*b), V(*bend)
    ab = b - a
    L2 = float(ab @ ab)
    s = norm(side).astype(np.float32)

    def fn(p):
        t = np.clip((p - a) @ ab / L2, 0, 1)
        q = p - a - t[:, None] * ab - (4 * t * (1 - t))[:, None] * bend
        if flat != 1.0:
            q = q + ((1 / flat - 1) * (q @ s))[:, None] * s
        return (np.linalg.norm(q, axis=1) - (r * (1 - t) ** 0.8 + 0.0012)) * min(1, flat)
    m = r + np.linalg.norm(bend)
    return Shape(fn, np.minimum(a, b) - m, np.maximum(a, b) + m)


def smin(a, b, k):
    if k <= 0:
        return np.minimum(a, b)
    h = np.maximum(k - np.abs(a - b), 0) / k
    return np.minimum(a, b) - h * h * k * 0.25


def smax(a, b, k):
    return -smin(-a, -b, k)


FAR = 0.05


class Field:
    def __init__(self, lo, hi, voxel, far=FAR):
        self.far = far                       # (how far off the surface it still knows its distance)
        self.lo = np.asarray(lo, float)
        self.vox = voxel
        self.n = np.ceil((np.asarray(hi, float) - self.lo) / voxel).astype(int) + 1
        self.d = np.full(self.n, far, dtype=np.float32)

    def _slab(self, s, pad):
        i0 = np.clip(np.floor((s.lo - pad - self.lo) / self.vox).astype(int), 0, self.n - 1)
        i1 = np.clip(np.ceil((s.hi + pad - self.lo) / self.vox).astype(int) + 1, 1, self.n)
        ax = [self.lo[i] + self.vox * np.arange(i0[i], i1[i], dtype=np.float32) for i in range(3)]
        g = np.stack(np.meshgrid(*ax, indexing='ij'), -1).reshape(-1, 3).astype(np.float32)
        return tuple(slice(a, b) for a, b in zip(i0, i1)), g

    def _op(self, s, f, pad=None):
        pad = self.far if pad is None else pad
        sl, g = self._slab(s, pad)
        cur = self.d[sl]
        self.d[sl] = np.clip(f(cur.ravel(), s(g)), -self.far, self.far).reshape(cur.shape)
        return self

    def add(self, s, k=0.0):
        return self._op(s, lambda a, b: smin(a, np.minimum(b, self.far), k))

    def cut(self, s, k=0.0):
        return self._op(s, lambda a, b: smax(a, -b, k))

    def keep(self, fn, k=0.0):
        """Intersect with fn(p) <= 0 over the whole grid."""
        whole = Shape(fn, self.lo, self.lo + self.vox * (self.n - 1))
        return self._op(whole, lambda a, b: smax(a, b, k), 0)

    def fn(self):
        """The field as a function of place (interpolated), for setting things on its surface."""
        d, lo, vox, top = self.d.copy(), self.lo, self.vox, self.n - 2

        def f(p):
            q = np.clip((np.asarray(p, float) - lo) / vox, 0, top + 0.999)
            i = np.minimum(q.astype(int), top)
            w = q - i
            out = 0
            for a in (0, 1):
                for b in (0, 1):
                    for c in (0, 1):
                        k = (w[:, 0] if a else 1 - w[:, 0]) * (w[:, 1] if b else 1 - w[:, 1]) * (w[:, 2] if c else 1 - w[:, 2])
                        out = out + k * d[i[:, 0] + a, i[:, 1] + b, i[:, 2] + c]
            return out
        return f

    def mesh(self):
        """Vertices and quads/triangles of the zero surface."""
        import openvdb
        d = self.d.copy()
        for ax in range(3):  # closed at the grid's edge
            sl = [slice(None)] * 3
            for e in (0, -1):
                sl[ax] = e
                d[tuple(sl)] = np.maximum(d[tuple(sl)], self.vox)
        g = openvdb.FloatGrid(self.far)
        g.copyFromArray(d, tolerance=0.0)
        pts, quads = g.convertToQuads(0.0)
        return pts.astype(np.float64) * self.vox + self.lo, quads[:, ::-1]


def grad(fn, p, e=1e-3):
    p = np.asarray(p, np.float32)
    g = np.stack([fn(p + V(*d)) - fn(p - V(*d)) for d in np.eye(3) * e], 1)
    return g / np.maximum(1e-9, np.linalg.norm(g, axis=1, keepdims=True))


def project(fn, p, lift=0.0, steps=12):
    """Points moved onto the shape's surface, `lift` off it. Returns (points, normals)."""
    p = np.asarray(p, np.float32).reshape(-1, 3)
    for _ in range(steps):
        p = p - (fn(p) - lift)[:, None] * grad(fn, p)
    return p, grad(fn, p)


# --- Noise -----------------------------------------------------------------------------------------------------------
def _hash(i, seed):
    i = i.astype(np.int64)
    n = (i[:, 0] * 374761393 + i[:, 1] * 668265263 + i[:, 2] * 2147483647 + seed * 974634777) & 0xFFFFFFFF
    n = ((n ^ (n >> 13)) * 1274126177) & 0xFFFFFFFF
    n = ((n ^ (n >> 16)) * 2246822519) & 0xFFFFFFFF
    return ((n ^ (n >> 15)) & 0xFFFFFF) / float(0xFFFFFF)


def noise(p, seed=0):
    """Value noise, 0..1, one cell a unit."""
    i = np.floor(p)
    f = p - i
    f = f * f * (3 - 2 * f)
    out = 0
    for dx in (0, 1):
        for dy in (0, 1):
            for dz in (0, 1):
                w = (f[:, 0] if dx else 1 - f[:, 0]) * (f[:, 1] if dy else 1 - f[:, 1]) * (f[:, 2] if dz else 1 - f[:, 2])
                out = out + w * _hash(i + np.array([dx, dy, dz]), seed)
    return out


def fbm(p, seed=0, oct=3):
    s, a, t = 0, 1.0, 0
    for o in range(oct):
        s = s + a * noise(p * 2 ** o, seed + o)
        t += a
        a *= 0.5
    return s / t


def smooth(a, b, x):
    t = np.clip((x - a) / (b - a), 0, 1)
    return t * t * (3 - 2 * t)
