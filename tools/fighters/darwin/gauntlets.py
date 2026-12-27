"""Darwin's gauntlets, built around his own hand.

Every block of his hand (palm, thumb, each finger) gets a dark rubber skin pushed out from the hand's own surface,
and a steel shell over it on the same bone; a steel cuff goes round the forearm. They bend with the hand, so no bare
skin shows in any pose. Run again after changing his model or his rig:

    python tools/fighters/darwin/gauntlets.py

Writes, in StreamingAssets/models/props:
    gauntlet_worn_r|l.glb    worn: skinned to his bones (FighterView.AddWorn puts them on his skeleton)
    gauntlet_r|l_build.glb   the workpiece he holds while he builds it: the same thing, still, in the hand's own space
Needs only numpy.
"""
import json, os, struct
import numpy as np

HERE = os.path.dirname(os.path.abspath(__file__))
MODELS = os.path.normpath(os.path.join(HERE, "../../../BrawlCircuit/Assets/StreamingAssets/models"))
KIND = {5126: "<f4", 5123: "<u2", 5125: "<u4", 5121: "u1"}
WIDTH = {"SCALAR": 1, "VEC2": 2, "VEC3": 3, "VEC4": 4, "MAT4": 16}

GLOW, BRONZE, RUBBER, SILVER, STEEL, IRON = range(6)
MATERIALS = [
    ("VFX ion cyan", (0.04, 0.72, 1.0), 0.15, 0.23), ("Costume bronze hardware", (0.47, 0.277, 0.093), 0.63, 0.40),
    ("Lair charcoal gasket", (0.027, 0.045, 0.059), 0.28, 0.55), ("Lair brushed silver", (0.34, 0.43, 0.49), 0.62, 0.40),
    ("Lair slate-blue steel", (0.150, 0.245, 0.325), 0.64, 0.40), ("Costume aged iron", (0.20, 0.245, 0.28), 0.73, 0.40),
]


def load(path):
    b = open(path, "rb").read()
    n = struct.unpack("<I", b[12:16])[0]
    return json.loads(b[20:20 + n]), b[28 + n:]


def accessor(g, blob, i):
    a = g["accessors"][i]
    v = g["bufferViews"][a["bufferView"]]
    d, c = np.dtype(KIND[a["componentType"]]), WIDTH[a["type"]]
    o, s = v.get("byteOffset", 0) + a.get("byteOffset", 0), v.get("byteStride", d.itemsize * c)
    assert s == d.itemsize * c
    return np.frombuffer(blob, d, a["count"] * c, o).reshape(-1, c)


class Body:
    def __init__(self):
        self.g, self.blob = g, blob = load(os.path.join(MODELS, "darwin.glb"))
        self.skin = g["skins"][0]
        self.names = [g["nodes"][j]["name"] for j in self.skin["joints"]]
        self.ibm = accessor(g, blob, self.skin["inverseBindMatrices"])
        self.ib = self.ibm.reshape(-1, 4, 4).transpose(0, 2, 1).astype(float)
        p = g["meshes"][0]["primitives"][0]
        a = p["attributes"]
        pos = accessor(g, blob, a["POSITION"]).astype(float)
        j, w = accessor(g, blob, a["JOINTS_0"]).astype(int), accessor(g, blob, a["WEIGHTS_0"]).astype(float)
        weights = np.zeros((len(pos), len(self.names)))
        for k in range(4):
            np.add.at(weights, (np.arange(len(pos)), j[:, k]), w[:, k])
        # one vertex for each place (the texture's seams split them)
        _, first, inv = np.unique(np.round(pos, 5), axis=0, return_index=True, return_inverse=True)
        inv = inv.ravel()
        f = inv[accessor(g, blob, p["indices"]).reshape(-1, 3).astype(int)]
        self.f = f[(f[:, 0] != f[:, 1]) & (f[:, 1] != f[:, 2]) & (f[:, 0] != f[:, 2])]
        self.p, self.w = pos[first], weights[first] / weights[first].sum(1, keepdims=True)
        n = np.zeros_like(self.p)
        c = np.cross(self.p[self.f[:, 1]] - self.p[self.f[:, 0]], self.p[self.f[:, 2]] - self.p[self.f[:, 0]])
        for k in range(3):
            np.add.at(n, self.f[:, k], c)
        self.n = n / np.maximum(np.linalg.norm(n, axis=1, keepdims=True), 1e-12)
        # the loose pieces the body is made of
        up = list(range(len(self.p)))

        def root(x):
            while up[x] != x:
                up[x] = up[up[x]]
                x = up[x]
            return x
        for t in self.f.tolist():
            r = root(t[0])
            up[root(t[1])] = r
            up[root(t[2])] = r
        self.piece = np.array([root(x) for x in range(len(self.p))])

    def bone(self, name):
        return self.names.index(name)

    def to(self, bone, p):
        m = self.ib[self.bone(bone)]
        return p @ m[:3, :3].T + m[:3, 3]

    def out(self, bone, p, n):
        m = np.linalg.inv(self.ib[self.bone(bone)])
        r = m[:3, :3] / np.linalg.norm(m[:3, :3], axis=0)
        return p @ m[:3, :3].T + m[:3, 3], n @ r.T

    def piece_of(self, bones):
        """The loose piece moved most by these bones."""
        share = self.w[:, [self.bone(b) for b in bones]].sum(1)
        ids, best = np.unique(self.piece[share > 0.9]), None
        for i in ids:
            m = self.piece == i
            score = share[m].mean() * m.sum() ** 0.5
            if share[m].mean() > 0.9 and (best is None or score > best[0]):
                best = (score, m)
        return best[1]


# --- shapes, all in some bone's own space: points, outward normals, triangles ----------------------------------------

def rounded_box(lo, hi, r, n=4):
    lo, hi = np.asarray(lo, float), np.asarray(hi, float)
    mid, half = (lo + hi) / 2, (hi - lo) / 2
    r = min(r, half.min() * 0.98)
    # a grid on each face: flat in the middle, all its rounding in the outer rows
    ang = np.linspace(-np.pi / 4, 0, n + 1)
    p, q, f = [], [], []
    for ax in range(3):
        for s in (-1, 1):
            u, v = (ax + 1) % 3, (ax + 2) % 3
            line = [(-1, a) for a in ang] + [(1, -a) for a in ang[::-1]]
            base = sum(len(x) for x in p)
            k = len(line)
            pts, nor = np.zeros((k * k, 3)), np.zeros((k * k, 3))
            for i, (su, au) in enumerate(line):
                for j, (sv, av) in enumerate(line):
                    d = np.zeros(3)
                    d[ax], d[u], d[v] = s, np.tan(au), np.tan(av)
                    d /= np.linalg.norm(d)
                    core = np.zeros(3)
                    core[ax], core[u], core[v] = s * (half[ax] - r), su * (half[u] - r), sv * (half[v] - r)
                    pts[i * k + j], nor[i * k + j] = mid + core + d * r, d
            p.append(pts)
            q.append(nor)
            for i in range(k - 1):
                for j in range(k - 1):
                    a, b, c, e = base + i * k + j, base + (i + 1) * k + j, base + (i + 1) * k + j + 1, base + i * k + j + 1
                    f += [(a, b, c), (a, c, e)] if s > 0 else [(a, c, b), (a, e, c)]
    return np.concatenate(p), np.concatenate(q), np.array(f)


def lathe(rings, seg=36, axis=1):
    """rings: (y, cx, cz, rx, rz). Round it, squarer than an ellipse (as a machined sleeve is)."""
    a = np.linspace(0, 2 * np.pi, seg, endpoint=False)
    e = 2 / 2.6
    cx, cz = np.sign(np.cos(a)) * np.abs(np.cos(a)) ** e, np.sign(np.sin(a)) * np.abs(np.sin(a)) ** e
    p = np.concatenate([np.c_[r[1] + r[3] * cx, np.full(seg, r[0]), r[2] + r[4] * cz] for r in rings])
    f = []
    for i in range(len(rings) - 1):
        for k in range(seg):
            m = (k + 1) % seg
            A, B, C, D = i * seg + k, (i + 1) * seg + k, (i + 1) * seg + m, i * seg + m
            f += [(A, B, C), (A, C, D)]
    return flat(p, np.array(f), 40)


def tube(path, r, seg=10):
    path = np.asarray(path, float)
    t = np.gradient(path, axis=0)
    t /= np.linalg.norm(t, axis=1, keepdims=True)
    side = np.cross(t[0], [0.3, 0.9, 0.2])
    p, n, f = [], [], []
    for i in range(len(path)):
        side = side - t[i] * (side @ t[i])
        side /= np.linalg.norm(side)
        o = np.cross(t[i], side)
        for k in range(seg):
            a = 2 * np.pi * k / seg
            d = side * np.cos(a) + o * np.sin(a)
            p.append(path[i] + d * r)
            n.append(d)
    for i in range(len(path) - 1):
        for k in range(seg):
            m = (k + 1) % seg
            f += [(i * seg + k, (i + 1) * seg + k, (i + 1) * seg + m), (i * seg + k, (i + 1) * seg + m, i * seg + m)]
    return np.array(p), np.array(n), np.array(f)


def stud(at, out, r, h, sides=6):
    """A bolt head: a prism with a domed top, standing on `at`."""
    out = np.asarray(out, float) / np.linalg.norm(out)
    s = np.cross(out, [0.31, 0.77, 0.55])
    s /= np.linalg.norm(s)
    o = np.cross(out, s)
    a = np.linspace(0, 2 * np.pi, sides, endpoint=False)
    p = [np.asarray(at) + (s * np.cos(x) + o * np.sin(x)) * r * k + out * h * z for z, k in ((-0.6, 1.08), (0.65, 1.0), (1, 0.72)) for x in a]
    p.append(np.asarray(at) + out * h)
    f = []
    for i in range(2):
        for k in range(sides):
            m = (k + 1) % sides
            f += [(i * sides + k, i * sides + m, (i + 1) * sides + m), (i * sides + k, (i + 1) * sides + m, (i + 1) * sides + k)]
    f += [(2 * sides + k, 2 * sides + (k + 1) % sides, 3 * sides) for k in range(sides)]
    return flat(np.array(p), np.array(f), 20)


def flat(p, f, angle):
    """Hard edges where two faces meet more sharply than `angle` degrees."""
    c = np.cross(p[f[:, 1]] - p[f[:, 0]], p[f[:, 2]] - p[f[:, 0]])
    u = c / np.maximum(np.linalg.norm(c, axis=1, keepdims=True), 1e-15)
    at = [[] for _ in p]
    for i, t in enumerate(f):
        for v in t:
            at[v].append(i)
    q, n = p[f].reshape(-1, 3), np.zeros((len(f) * 3, 3))
    lim = np.cos(np.radians(angle))
    for i, t in enumerate(f):
        for k, v in enumerate(t):
            js = [j for j in at[v] if u[j] @ u[i] > lim]
            s = c[js].sum(0)
            n[i * 3 + k] = s / max(np.linalg.norm(s), 1e-15)
    return q, n, np.arange(len(q)).reshape(-1, 3)


class Glove:
    def __init__(self, body, side):
        self.b, self.s, self.parts = body, side, [[] for _ in MATERIALS]

    def put(self, mat, bone, shape, soft=None):
        """A shape from a bone's space onto that bone; soft: it bends with this piece of the hand instead."""
        p, n, f = shape
        p, n = self.b.out(bone, p, n)
        w = np.zeros((len(p), len(self.b.names)))
        if soft is None:
            w[:, self.b.bone(bone)] = 1
        else:
            src = np.flatnonzero(soft)
            for i in range(0, len(p), 512):
                d = ((p[i:i + 512, None] - self.b.p[src][None]) ** 2).sum(2)
                k = np.argsort(d, 1)[:, :6]
                g = 1 / (np.take_along_axis(d, k, 1) + 1e-6)
                w[i:i + 512] = (self.b.w[src][k] * (g / g.sum(1, keepdims=True))[..., None]).sum(1)
        self.add(mat, p, n, f, w)

    def add(self, mat, p, n, f, w):
        c = np.cross(p[f[:, 1]] - p[f[:, 0]], p[f[:, 2]] - p[f[:, 0]])
        wrong = (c * n[f].sum(1)).sum(1) < 0
        f = f.copy()
        f[wrong] = f[wrong][:, [0, 2, 1]]
        self.parts[mat].append((p, n, f, w))

    def skin(self, piece, off):
        """The rubber: this piece of the hand itself, pushed out."""
        k = np.flatnonzero(piece)
        at = np.full(len(self.b.p), -1)
        at[k] = np.arange(len(k))
        f = at[self.b.f]
        f = f[(f >= 0).all(1)]
        self.add(RUBBER, self.b.p[k] + self.b.n[k] * off, self.b.n[k], f, self.b.w[k])

    def build(self):
        b, s = self.b, "." + self.s
        flip = 1 if self.s == "r" else -1  # (his left hand is his right one's mirror along x)
        hand, fore = "hand" + s, "lowerarm" + s
        index_side = 1 * flip
        # fingers: the rubber, then a steel shell on each half, a bronze knuckle between them, a lit slot down the back
        for name in ("index", "middle", "ring", "pinky"):
            one, two = name + "1" + s, name + "2" + s
            m = b.piece_of([one, two])
            self.skin(m, 0.002)
            p1, p2 = b.to(one, b.p[m & (b.w[:, b.bone(one)] >= 0.5)]), b.to(two, b.p[m & (b.w[:, b.bone(two)] >= 0.5)])
            lo, hi = p1.min(0), p1.max(0)
            side, thick = 0.0035, 0.017
            self.put(STEEL, one, rounded_box(lo - [side, 0.012, thick], hi + [side, 0.004, 0.011], 0.017))
            mid = (lo + hi) / 2
            self.put(IRON, one, rounded_box([lo[0] + 0.010, mid[1] - 0.026, lo[2] - thick - 0.007], [hi[0] - 0.010, mid[1] + 0.024, lo[2] + 0.004], 0.006))
            self.put(GLOW, one, rounded_box([mid[0] - 0.006, mid[1] - 0.016, lo[2] - thick - 0.011], [mid[0] + 0.006, mid[1] + 0.014, lo[2] - 0.004], 0.003, 2))
            lo, hi = p2.min(0), p2.max(0)
            self.put(STEEL, two, rounded_box(lo - [side, 0.002, thick], hi + [side, 0.017, 0.012], 0.019))
            mid = (lo + hi) / 2
            self.put(BRONZE, two, stud([mid[0], hi[1] + 0.016, mid[2]], [0, 1, 0], 0.019, 0.014))
        # the thumb
        one, two = "thumb1" + s, "thumb2" + s
        m = b.piece_of([one, two])
        self.skin(m, 0.008)
        for bone, extra in ((one, (0.012, 0.004)), (two, (0.002, 0.015))):
            q = b.to(bone, b.p[m & (b.w[:, b.bone(bone)] >= 0.5)])
            lo, hi = q.min(0), q.max(0)
            self.put(STEEL if bone == two else IRON, bone, rounded_box(lo - [0.012, extra[0], 0.012], hi + [0.012, extra[1], 0.012], 0.018))
        # the palm: a steel block round all of it, bending at the wrist as the palm does, a plate and a power cell on its back
        m = b.piece_of([fore, hand])
        self.skin(m, 0.008)
        q = b.to(hand, b.p[m])
        lo, hi = q.min(0), q.max(0)
        self.put(STEEL, hand, rounded_box(lo - [0.012, 0.004, 0.015], hi + [0.012, 0.006, 0.011], 0.032, 5), soft=m)
        cx, back = 0.0, lo[2] - 0.015
        self.put(IRON, hand, rounded_box([cx - 0.092, -0.056, back - 0.016], [cx + 0.092, 0.094, back + 0.03], 0.014), soft=m)
        self.put(BRONZE, hand, turned([cx, 0.018, back - 0.014], [0, 0, -1], [(0.052, 0), (0.052, 0.012), (0.044, 0.017), (0.036, 0.017), (0.036, 0.006)]), soft=m)
        self.put(GLOW, hand, turned([cx, 0.018, back - 0.014], [0, 0, -1], [(0.037, 0.004), (0.034, 0.015), (0.022, 0.022), (0.0, 0.025)]), soft=m)
        for x in (-0.074, 0.074):
            for y in (-0.038, 0.076):
                self.put(BRONZE, hand, stud([cx + x, y, back - 0.015], [0, 0, -1], 0.0105, 0.009), soft=m)
        # the cuff: a flared steel sleeve round the forearm's fur, rings, bolts, and two lit coils over its back
        arm = b.w[:, b.bone(fore)] > 0.5
        a = b.to(fore, b.p[arm & ~m])
        a = a[(np.abs(a[:, 0] - 0.018 * flip) < 0.128) & (np.abs(a[:, 2]) < 0.15)]

        def around(y, pad):
            k = a[np.abs(a[:, 1] - y) < 0.022]
            l, h = k.min(0), k.max(0)
            return (y, (l[0] + h[0]) / 2, (l[2] + h[2]) / 2, (h[0] - l[0]) / 2 * 1.06 + pad, (h[2] - l[2]) / 2 * 1.06 + pad)
        ys = [0.032, 0.060, 0.095, 0.130, 0.165, 0.200]
        rings = [around(y, p) for y, p in zip(ys, (0.034, 0.024, 0.018, 0.016, 0.014, 0.010))]
        wide = lambda r, k: (r[0], r[1], r[2], r[3] + k, r[4] + k)
        inner = [wide(r, -0.012) for r in rings]
        self.put(STEEL, fore, lathe([inner[0]] + rings + [inner[-1]]))

        def band(r, half, k, mat):
            y = r[0]
            c = lambda dy, dk: (y + dy, r[1], r[2], r[3] + dk, r[4] + dk)
            self.put(mat, fore, lathe([c(-half, -0.006), c(-half, k * 0.7), c(-half * 0.6, k), c(half * 0.6, k), c(half, k * 0.7), c(half, -0.006)]))
        band(rings[0], 0.013, 0.012, SILVER)
        band(rings[2], 0.008, 0.007, RUBBER)
        band(rings[4], 0.012, 0.010, IRON)
        r = rings[1]
        for k in range(8):
            t = 2 * np.pi * (k + 0.5) / 8
            d = np.array([np.sign(np.cos(t)) * abs(np.cos(t)) ** (2 / 2.6), 0, np.sign(np.sin(t)) * abs(np.sin(t)) ** (2 / 2.6)])
            self.put(BRONZE, fore, stud([r[1] + d[0] * r[3], r[0] + 0.012, r[2] + d[2] * r[4]], [d[0], 0, d[2]], 0.011, 0.012))
        for x in (-0.052, 0.052):
            top, low = rings[1], rings[4]
            z0, z1 = top[2] - top[4], low[2] - low[4]
            path = []
            for u in np.linspace(0, 1, 15):
                y = top[0] + (low[0] - top[0]) * u
                path.append([top[1] + x, y, z0 + (z1 - z0) * u + 0.010 - 0.052 * np.sin(np.pi * u) ** 0.7])
            self.put(GLOW, fore, tube(path, 0.0095))
            for e, k in ((path[0], 1), (path[-1], -1)):
                self.put(BRONZE, fore, stud([e[0], e[1] + 0.004 * k, e[2] - 0.004], [0, 0, -1], 0.018, 0.014, 8))
        # the forearm's own fur by the wrist, under rubber: seen when the hand bends right back
        fur = arm & ~m & (b.to(fore, b.p)[:, 1] > 0.11)
        fur &= np.abs(b.to(fore, b.p)[:, 0] - 0.018 * flip) < 0.128
        self.skin(fur, 0.008)
        # a dark sleeve in the wrist, so nothing opens between the cuff and the palm when the hand turns
        k = b.to(fore, b.p[m])
        l, h = k.min(0), k.max(0)
        self.put(RUBBER, fore, lathe([rings[4], (0.215, (l[0] + h[0]) / 2, 0.0, 0.118, 0.098), (0.25, (l[0] + h[0]) / 2, 0.0, 0.10, 0.08)]), soft=m)
        return self

    def merged(self):
        for i, parts in enumerate(self.parts):
            if not parts:
                continue
            at, f = 0, []
            for p in parts:
                f.append(p[2] + at)
                at += len(p[0])
            yield i, np.concatenate([p[0] for p in parts]), np.concatenate([p[1] for p in parts]), np.concatenate(f), np.concatenate([p[3] for p in parts])


def turned(at, out, prof, seg=20):
    """A disc turned on a lathe, standing on `at`: prof is (radius, height)."""
    out = np.asarray(out, float)
    s = np.cross(out, [0.31, 0.77, 0.55])
    s /= np.linalg.norm(s)
    o = np.cross(out, s)
    p, f = [], []
    for r, h in prof:
        for k in range(seg):
            a = 2 * np.pi * k / seg
            p.append(np.asarray(at) + (s * np.cos(a) + o * np.sin(a)) * r + out * h)
    for i in range(len(prof) - 1):
        for k in range(seg):
            m = (k + 1) % seg
            f += [(i * seg + k, i * seg + m, (i + 1) * seg + m), (i * seg + k, (i + 1) * seg + m, (i + 1) * seg + k)]
    p, f = np.array(p), np.array(f)
    c = np.linalg.norm(np.cross(p[f[:, 1]] - p[f[:, 0]], p[f[:, 2]] - p[f[:, 0]]), axis=1)
    return flat(p, f[c > 1e-12], 35)


# --- writing ----------------------------------------------------------------------------------------------------------

def write(path, body, glove, worn):
    out, views, accs = bytearray(), [], []

    def push(arr, kind, typ, target=None, box=False):
        while len(out) % 4:
            out.append(0)
        v = {"buffer": 0, "byteOffset": len(out), "byteLength": arr.nbytes}
        if target:
            v["target"] = target
        views.append(v)
        out.extend(arr.tobytes())
        a = {"bufferView": len(views) - 1, "componentType": kind, "count": len(arr) if typ != "SCALAR" else arr.size, "type": typ}
        if box:
            a["min"], a["max"] = arr.min(0).tolist(), arr.max(0).tolist()
        accs.append(a)
        return len(accs) - 1
    prims, tris = [], 0
    for mat, p, n, f, w in glove.merged():
        if not worn:  # (in the hand's own space)
            m = body.ib[body.bone("hand." + glove.s)]
            r = m[:3, :3] / np.linalg.norm(m[:3, :3], axis=0)
            p, n = p @ m[:3, :3].T + m[:3, 3], n @ r.T
        at = {"POSITION": push(p.astype("<f4"), 5126, "VEC3", 34962, True), "NORMAL": push(n.astype("<f4"), 5126, "VEC3", 34962)}
        if worn:
            k = np.argsort(-w, 1)[:, :4]
            v = np.take_along_axis(w, k, 1)
            k = np.where(v > 0, k, 0)
            at["JOINTS_0"] = push(k.astype("<u2"), 5123, "VEC4", 34962)
            at["WEIGHTS_0"] = push((v / v.sum(1, keepdims=True)).astype("<f4"), 5126, "VEC4", 34962)
        prims.append({"attributes": at, "indices": push(f.astype("<u4").ravel(), 5125, "SCALAR", 34963), "material": mat})
        tris += len(f)
    mats = []
    for i, (name, c, metal, rough) in enumerate(MATERIALS):
        m = {"name": name, "doubleSided": True, "pbrMetallicRoughness": {"baseColorFactor": [*c, 1], "metallicFactor": metal, "roughnessFactor": rough}}
        if i == GLOW:
            m["emissiveFactor"] = list(c)
            m["extensions"] = {"KHR_materials_emissive_strength": {"emissiveStrength": 3.5}}
        mats.append(m)
    g = {"asset": {"version": "2.0", "generator": "tools/fighters/darwin/gauntlets.py"}, "extensionsUsed": ["KHR_materials_emissive_strength"],
         "scene": 0, "meshes": [{"name": "Gauntlet", "primitives": prims}], "materials": mats}
    if worn:
        src = body.g["nodes"]
        order = body.skin["joints"]
        at = {j: i for i, j in enumerate(order)}
        nodes = []
        for j in order:
            nd = {k: v for k, v in src[j].items() if k in ("name", "translation", "rotation", "scale", "matrix")}
            kids = [at[c] for c in src[j].get("children", []) if c in at]
            if kids:
                nd["children"] = kids
            nodes.append(nd)
        kids = {c for nd in nodes for c in nd.get("children", [])}
        roots = [i for i in range(len(nodes)) if i not in kids]
        g["skins"] = [{"joints": list(range(len(order))), "inverseBindMatrices": push(body.ibm.astype("<f4"), 5126, "MAT4")}]
        nodes.append({"name": "Gauntlet", "mesh": 0, "skin": 0})
        g["nodes"], g["scenes"] = nodes, [{"nodes": roots + [len(nodes) - 1]}]
    else:
        g["nodes"], g["scenes"] = [{"name": "Gauntlet", "mesh": 0}], [{"nodes": [0]}]
    while len(out) % 4:
        out.append(0)
    g["buffers"], g["bufferViews"], g["accessors"] = [{"byteLength": len(out)}], views, accs
    js = json.dumps(g, separators=(",", ":")).encode()
    js += b" " * (-len(js) % 4)
    with open(path, "wb") as fh:
        fh.write(struct.pack("<4sII", b"glTF", 2, 28 + len(js) + len(out)) + struct.pack("<I4s", len(js), b"JSON") + js + struct.pack("<I4s", len(out), b"BIN\0") + out)
    print(os.path.basename(path), tris, "triangles", os.path.getsize(path) // 1024, "KB")


if __name__ == "__main__":
    body = Body()
    for side in "rl":
        glove = Glove(body, side).build()
        write(os.path.join(MODELS, "props", f"gauntlet_worn_{side}.glb"), body, glove, True)
        write(os.path.join(MODELS, "props", f"gauntlet_{side}_build.glb"), body, glove, False)
