"""Hard parts for a sculpt: bevelled boxes, lathes, straps, and points round a shape."""
import numpy as np

from sdf import grad

TAU = 2 * np.pi


class Hard:
    """Collects simple meshes into one list."""

    def __init__(self):
        self.v, self.f, self.n = [], [], 0

    def put(self, v, f):
        self.v.append(np.asarray(v, float))
        self.f += [[i + self.n for i in q] for q in f]
        self.n += len(v)

    def bevel_box(self, c, h, R=None, b=0.004, taper=1.0):
        """A box with rounded-off edges (two steps); taper: its far (+y local) face's share of the near one."""
        import bmesh
        bm = bmesh.new()
        bmesh.ops.create_cube(bm, size=2)
        for v in bm.verts:
            v.co = [v.co[i] * h[i] for i in range(3)]
            if v.co[1] > 0:
                v.co[0] *= taper
                v.co[2] *= taper
        bmesh.ops.bevel(bm, geom=bm.edges[:], offset=min(b, min(h) * 0.9), segments=2, profile=0.6, affect='EDGES', clamp_overlap=True)
        self._bm(bm, c, R)

    def tube(self, prof, c, R=None, seg=16):
        """A lathe about local z: prof = [(radius, height)]; radius 0 closes it."""
        v, f, rings = [], [], []
        for r, z in prof:
            if r <= 1e-6:
                rings.append([len(v)])
                v.append((0, 0, z))
            else:
                rings.append(list(range(len(v), len(v) + seg)))
                v += [(r * np.cos(TAU * i / seg), r * np.sin(TAU * i / seg), z) for i in range(seg)]
        for a, b in zip(rings, rings[1:]):
            for i in range(seg):
                j = (i + 1) % seg
                if len(a) == 1:
                    f.append([a[0], b[j], b[i]])
                elif len(b) == 1:
                    f.append([a[i], a[j], b[0]])
                else:
                    f.append([a[i], a[j], b[j], b[i]])
        v = np.array(v)
        R = np.eye(3) if R is None else np.asarray(R)
        self.put(v @ R.T + np.asarray(c), [q[::-1] for q in f] if prof[0][1] > prof[-1][1] else f)

    def strap(self, pts, nrm, w, t=0.004, closed=False):
        """A band along pts (its middle line), nrm its outward normals, w half-width, t thickness."""
        pts, nrm = np.asarray(pts, float), np.asarray(nrm, float)
        n = len(pts)
        if closed:
            tan = np.roll(pts, -1, 0) - np.roll(pts, 1, 0)
        else:
            tan = np.gradient(pts, axis=0)
        tan /= np.linalg.norm(tan, axis=1, keepdims=True)
        side = np.cross(nrm, tan)
        side /= np.linalg.norm(side, axis=1, keepdims=True)
        ring = [(-1, -0.3), (-1, 0.55), (-0.80, 1), (0.80, 1), (1, 0.55), (1, -0.3)]
        v = np.concatenate([pts + side * (a * w) + nrm * (b * t) for a, b in ring]).reshape(6, n, 3)
        f = []
        for i in range(n if closed else n - 1):
            j = (i + 1) % n
            for k in range(6):
                l = (k + 1) % 6
                f.append([k * n + i, l * n + i, l * n + j, k * n + j])
        if not closed:
            f += [[k * n for k in range(5, -1, -1)], [k * n + n - 1 for k in range(6)]]
        self.put(v.reshape(-1, 3), f)

    def sheet(self, grid, t=0.004, both=0.5):
        """A curved panel: a (rows, columns, 3) grid given thickness t; `both`: the share of it on the back."""
        g = np.asarray(grid, float)
        n, m, _ = g.shape
        nr = np.cross(np.gradient(g, axis=0), np.gradient(g, axis=1))
        nr /= np.maximum(1e-9, np.linalg.norm(nr, axis=2, keepdims=True))
        v = np.concatenate([(g + nr * t * (1 - both)).reshape(-1, 3), (g - nr * t * both).reshape(-1, 3)])
        N, f = n * m, []
        for i in range(n - 1):
            for j in range(m - 1):
                p = i * m + j
                f += [[p, p + m, p + m + 1, p + 1], [N + p, N + p + 1, N + p + m + 1, N + p + m]]
        rim = [j for j in range(m)] + [i * m + m - 1 for i in range(1, n)] + [(n - 1) * m + j for j in range(m - 2, -1, -1)] + [i * m for i in range(n - 2, 0, -1)]
        f += [[a, b, N + b, N + a] for a, b in zip(rim, rim[1:] + rim[:1])]
        self.put(v, f)

    def rope(self, pts, r, seg=6, closed=False, side=None, flat=1.0):
        """A tube along pts; r one radius or one a point (0 at an end makes a tip); flat < 1 squashes it across `side`'s normal."""
        p = np.asarray(pts, float)
        n = len(p)
        r = np.broadcast_to(np.asarray(r, float), (n,))
        tan = np.roll(p, -1, 0) - np.roll(p, 1, 0) if closed else np.gradient(p, axis=0)
        tan /= np.maximum(1e-9, np.linalg.norm(tan, axis=1, keepdims=True))
        if side is None:
            a = np.cross(tan[0], [0.31, 0.17, 0.93])
            x = [a / np.linalg.norm(a)]
            for i in range(1, n):
                q = x[-1] - tan[i] * (x[-1] @ tan[i])
                x.append(q / np.linalg.norm(q))
            x = np.array(x)
        else:
            x = np.broadcast_to(np.asarray(side, float), (n, 3))
            x = x - tan * (x * tan).sum(1, keepdims=True)
            x = x / np.linalg.norm(x, axis=1, keepdims=True)
        y = np.cross(tan, x)
        v, f = [], []
        for i in range(n):
            for k in range(seg):
                a = TAU * k / seg
                v.append(p[i] + max(r[i], 1e-5) * (np.cos(a) * x[i] + flat * np.sin(a) * y[i]))
        for i in range(n if closed else n - 1):
            j = (i + 1) % n
            for k in range(seg):
                l = (k + 1) % seg
                f.append([i * seg + k, i * seg + l, j * seg + l, j * seg + k])
        if not closed:
            f += [[k for k in range(seg - 1, -1, -1)], [(n - 1) * seg + k for k in range(seg)]]
        self.put(np.array(v), f)

    def _bm(self, bm, c, R):
        import bmesh
        bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
        bm.verts.index_update()
        R = np.eye(3) if R is None else np.asarray(R)
        self.put(np.array([v.co[:] for v in bm.verts]) @ R.T + np.asarray(c), [[v.index for v in q.verts] for q in bm.faces])
        bm.free()

    def out(self):
        return np.concatenate(self.v), self.f


def around(fn, z, n=28, lift=0.001, tilt=0.0, r=0.2, arc=None):
    """Points round a shape at height z."""
    a = np.linspace(0, TAU, n, endpoint=False) if arc is None else np.linspace(*arc, n)
    d = np.stack([np.sin(a), -np.cos(a), 0 * a], 1)
    lo, hi = np.zeros(n), np.full(n, r)
    base = np.array([0, 0.004, z]) + np.stack([0 * a, 0 * a, tilt * d[:, 1]], 1)
    for _ in range(24):
        mid = (lo + hi) / 2
        ins = fn((base + d * mid[:, None]).astype(np.float32)) < 0
        lo, hi = np.where(ins, mid, lo), np.where(ins, hi, mid)
    p = base + d * lo[:, None]
    g = grad(fn, p)
    g[:, 2] = 0
    g /= np.linalg.norm(g, axis=1, keepdims=True)
    return p + g * lift, g
