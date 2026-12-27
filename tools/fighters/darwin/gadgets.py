"""Darwin's homemade gadgets: every prop his bare-hand moves pull out (docs/darwin-moveset-plan-2026-12-27.md).

    python tools/fighters/darwin/gadgets.py

Writes StreamingAssets/models/props/dar_*.glb. Needs only numpy. Metres in his own model's space: x toward his left, y up,
z forward. A prop held by a bone is built where that bone rests and carried into the bone's space by its top node.
Clips are keyed in the move's own frames, so a gadget keeps time with the pose (tools/anim/darwin_gadgets.py): "@60fps".
"""
import json, os, struct
import numpy as np
from gauntlets import Body, MODELS, rounded_box, turned, tube, stud, flat

MATS = {  # name: base colour, metal, rough, glow
    "steel": ((0.36, 0.43, 0.50), 0.6, 0.4, 0), "dark": ((0.055, 0.065, 0.08), 0.4, 0.5, 0), "iron": ((0.13, 0.145, 0.17), 0.6, 0.45, 0),
    "red": ((0.62, 0.055, 0.035), 0.1, 0.45, 0), "yellow": ((0.95, 0.60, 0.04), 0.1, 0.45, 0), "copper": ((0.72, 0.29, 0.10), 0.7, 0.35, 0),
    "cream": ((0.80, 0.74, 0.60), 0.0, 0.6, 0), "wood": ((0.30, 0.14, 0.055), 0.0, 0.7, 0), "leather": ((0.20, 0.075, 0.035), 0.0, 0.7, 0),
    "stone": ((0.30, 0.27, 0.27), 0.0, 0.9, 0), "stone2": ((0.20, 0.18, 0.19), 0.0, 0.9, 0), "peel": ((1.0, 0.74, 0.07), 0.0, 0.55, 0),
    "pith": ((0.95, 0.86, 0.55), 0.0, 0.7, 0), "cyan": ((0.05, 0.75, 1.0), 0, 0.3, 3.0), "violet": ((0.50, 0.12, 1.0), 0, 0.3, 2.6),
    "lilac": ((0.80, 0.55, 1.0), 0, 0.3, 2.0), "fire": ((1.0, 0.42, 0.05), 0, 0.3, 3.0), "void": ((0.02, 0.004, 0.05), 0, 0.9, 0),
}
X, Y, Z = np.eye(3)


def quat(axis, deg):
    a = np.radians(deg) / 2
    v = np.asarray(axis, float) / np.linalg.norm(axis) * np.sin(a)
    return np.array([*v, np.cos(a)])


def qmat(q):
    x, y, z, w = q
    return np.array([[1 - 2 * (y * y + z * z), 2 * (x * y - z * w), 2 * (x * z + y * w)], [2 * (x * y + z * w), 1 - 2 * (x * x + z * z), 2 * (y * z - x * w)], [2 * (x * z - y * w), 2 * (y * z + x * w), 1 - 2 * (x * x + y * y)]])


def mquat(m):
    w = np.sqrt(max(0, 1 + m[0, 0] + m[1, 1] + m[2, 2])) / 2
    if w > 1e-4:
        return np.array([(m[2, 1] - m[1, 2]) / (4 * w), (m[0, 2] - m[2, 0]) / (4 * w), (m[1, 0] - m[0, 1]) / (4 * w), w])
    k = int(np.argmax(np.diag(m)))
    v = m[:, k] + np.eye(3)[k]
    return np.array([*(v / np.linalg.norm(v)), 0])


# --- shapes: (points, normals, triangles) ---------------------------------------------------------------------------

def box(at, size, r=0.012, turn=None):
    at, h = np.asarray(at, float), np.asarray(size, float) / 2
    p, n, f = rounded_box(-h, h, r, 2)
    if turn is not None:
        m = qmat(quat(*turn))
        p, n = p @ m.T, n @ m.T
    return p + at, n, f


def spin(at, out, prof, seg=20):
    """A turned part along `out` from `at`: (radius, height) from the bottom up."""
    return turned(at, np.asarray(out, float) / np.linalg.norm(out), prof, seg)


def can(at, out, r, h, b=0.012, seg=20):
    return spin(at, out, [(0, 0), (r - b, 0), (r, b), (r, h - b), (r - b, h), (0, h)], seg)


def ball(at, r, seg=18, sq=(1, 1, 1)):
    a = np.linspace(-np.pi / 2, np.pi / 2, 11)
    p, n, f = spin((0, 0, 0), Y, [(max(1e-5, np.cos(x)) * r, np.sin(x) * r) for x in a], seg)
    return p * np.array(sq) + np.asarray(at), n, f


def ring(at, axis, R, r, seg=30, arc=(0, 360), sides=8):
    axis = np.asarray(axis, float)
    s = np.cross(axis, [0.31, 0.77, 0.55]); s /= np.linalg.norm(s)
    o = np.cross(axis, s)
    a = np.radians(np.linspace(arc[0], arc[1], seg))
    pts = np.asarray(at) + R * (np.cos(a)[:, None] * s + np.sin(a)[:, None] * o)
    if arc[1] - arc[0] >= 360: pts = np.concatenate([pts, pts[1:2]])
    return tube(pts, r, sides)


def rock(at, r, seed, sq=(1, 1, 1)):
    """A chipped lump: a ball pushed about and cut flat by a few planes."""
    g = np.random.default_rng(seed)
    p, _, f = spin((0, 0, 0), Y, [(max(1e-5, np.cos(x)), np.sin(x)) for x in np.linspace(-np.pi / 2, np.pi / 2, 9)], 12)
    for _ in range(16):
        d = g.normal(size=3); d /= np.linalg.norm(d)
        c = g.uniform(0.72, 0.92)
        over = np.maximum(0, p @ d - c)
        p = p - over[:, None] * d
    p, n, f = flat(p, f, 22)
    return p * r * np.array(sq) + np.asarray(at), n, f


def slab(poly, y0, y1):
    """A block with a flat outline (x, z), from y0 to y1."""
    poly = np.asarray(poly, float); k = len(poly)
    p = np.concatenate([np.c_[poly[:, 0], np.full(k, y), poly[:, 1]] for y in (y0, y1)])
    f = [(i, (i + 1) % k, k + (i + 1) % k) for i in range(k)] + [(i, k + (i + 1) % k, k + i) for i in range(k)]
    f += [(0, i + 1, i) for i in range(1, k - 1)] + [(k, k + i, k + i + 1) for i in range(1, k - 1)]
    p, f = p, np.array(f)
    if (np.cross(p[f[0, 1]] - p[f[0, 0]], p[f[0, 2]] - p[f[0, 0]]) @ (p[f[0]].mean(0) - p.mean(0))) < 0: f = f[:, ::-1]
    # (each side its own way out, whatever order the outline goes in)
    out = []
    for t in f:
        c = np.cross(p[t[1]] - p[t[0]], p[t[2]] - p[t[0]])
        out.append(t if c @ (p[t].mean(0) - p.mean(0)) > 0 else t[::-1])
    return flat(p, np.array(out), 20)


class Prop:
    def __init__(self, name):
        self.name, self.nodes, self.clips = name, [], {}
        self.node("base")

    def node(self, name, at=(0, 0, 0), q=(0, 0, 0, 1), parent=None):
        self.nodes.append({"name": name, "t": list(map(float, at)), "q": list(map(float, q)), "s": [1.0] * 3, "parts": [], "kids": []})
        if len(self.nodes) > 1:
            self.nodes[self.index(parent or "base")]["kids"].append(len(self.nodes) - 1)
        return name

    def index(self, name): return next(i for i, n in enumerate(self.nodes) if n["name"] == name)

    def add(self, mat, shape, node="base"):
        self.nodes[self.index(node)]["parts"].append((mat, *shape))

    def on(self, body, bone, base="base"):
        """Carried into this bone's own space."""
        m = body.ib[body.bone(bone)]
        n = self.nodes[self.index(base)]
        n["q"], n["t"] = mquat(m[:3, :3] / np.linalg.norm(m[:3, :3], axis=0)).tolist(), m[:3, 3].tolist()

    def clip(self, name, frames, **tracks):
        """node__t / __r / __s = [(frame, value)]: places, (axis, degrees) turns, sizes (a number or three)."""
        self.clips[name] = (frames, tracks)

    def write(self):
        out, views, accs = bytearray(), [], []

        def push(arr, kind, typ, target=None, box_=False):
            while len(out) % 4: out.append(0)
            v = {"buffer": 0, "byteOffset": len(out), "byteLength": arr.nbytes}
            if target: v["target"] = target
            views.append(v); out.extend(arr.tobytes())
            a = {"bufferView": len(views) - 1, "componentType": kind, "count": arr.size if typ == "SCALAR" else len(arr), "type": typ}
            if box_: a["min"], a["max"] = np.atleast_1d(arr.min(0)).tolist(), np.atleast_1d(arr.max(0)).tolist()
            accs.append(a)
            return len(accs) - 1
        used = sorted({p[0] for n in self.nodes for p in n["parts"]}, key=list(MATS).index)
        meshes, nodes, tris = [], [], 0
        for n in self.nodes:
            nd = {"name": n["name"], "translation": n["t"], "rotation": n["q"], "scale": n["s"]}
            if n["kids"]: nd["children"] = n["kids"]
            if n["parts"]:
                prims = []
                for mat in used:
                    ps = [q for q in n["parts"] if q[0] == mat]
                    if not ps: continue
                    p, q = np.concatenate([a[1] for a in ps]), np.concatenate([a[2] for a in ps])
                    o = np.cumsum([0] + [len(a[1]) for a in ps])
                    f = np.concatenate([a[3] + k for a, k in zip(ps, o)])
                    tris += len(f)
                    prims.append({"attributes": {"POSITION": push(p.astype("<f4"), 5126, "VEC3", 34962, True), "NORMAL": push(q.astype("<f4"), 5126, "VEC3", 34962)},
                                  "indices": push(f.astype("<u4").ravel(), 5125, "SCALAR", 34963), "material": used.index(mat)})
                nd["mesh"] = len(meshes)
                meshes.append({"name": n["name"], "primitives": prims})
            nodes.append(nd)
        mats = []
        for m in used:
            c, metal, rough, glow = MATS[m]
            d = {"name": "dar_" + m, "doubleSided": True, "pbrMetallicRoughness": {"baseColorFactor": [*c, 1], "metallicFactor": metal, "roughnessFactor": rough}}
            if glow: d.update(emissiveFactor=list(c), extensions={"KHR_materials_emissive_strength": {"emissiveStrength": glow}})
            mats.append(d)
        anims = []
        for name, (frames, tracks) in self.clips.items():
            sam, ch = [], []
            for key, ks in tracks.items():
                node, what = key.rsplit("__", 1)
                if ks[-1][0] < frames: ks = ks + [(frames, ks[-1][1])]
                if ks[0][0] > 0: ks = [(0, ks[0][1])] + ks
                val = [quat(*v) if what == "r" else np.broadcast_to(np.asarray(v, float), 3) for _, v in ks]
                val = np.array(val)
                if what == "r":
                    for i in range(1, len(val)):
                        if val[i] @ val[i - 1] < 0: val[i] *= -1
                sam.append({"input": push(np.array([k[0] / 60 for k in ks], "<f4"), 5126, "SCALAR", None, True), "output": push(val.astype("<f4"), 5126, "VEC4" if what == "r" else "VEC3"), "interpolation": "LINEAR"})
                ch.append({"sampler": len(sam) - 1, "target": {"node": self.index(node), "path": {"t": "translation", "r": "rotation", "s": "scale"}[what]}})
            anims.append({"name": name, "samplers": sam, "channels": ch})
        while len(out) % 4: out.append(0)
        g = {"asset": {"version": "2.0", "generator": "tools/fighters/darwin/gadgets.py"}, "extensionsUsed": ["KHR_materials_emissive_strength"], "scene": 0,
             "scenes": [{"nodes": [0]}], "nodes": nodes, "meshes": meshes, "materials": mats, "buffers": [{"byteLength": len(out)}], "bufferViews": views, "accessors": accs}
        if anims: g["animations"] = anims
        js = json.dumps(g, separators=(",", ":")).encode(); js += b" " * (-len(js) % 4)
        path = os.path.join(MODELS, "props", "dar_" + self.name + ".glb")
        with open(path, "wb") as fh:
            fh.write(struct.pack("<4sII", b"glTF", 2, 28 + len(js) + len(out)) + struct.pack("<I4s", len(js), b"JSON") + js + struct.pack("<I4s", len(out), b"BIN\0") + out)
        print("dar_%-10s %5d triangles %4d KB" % (self.name, tris, os.path.getsize(path) // 1024))


def pop(f0, f1, f2=None, f3=None, k=1.0):
    """Sizes: nothing, out past full, back; gone again between f2 and f3."""
    a = [(0, 0.001), (f0, 0.001), (f0 + (f1 - f0) * 0.6, 1.18 * k), (f1, k)]
    return a + ([(f2, k), (f2 + (f3 - f2) * 0.4, 1.1 * k), (f3, 0.001)] if f2 else [])


def rocket(p, node, at, r, h, fins=4, body="cream", nose="red"):
    at = np.asarray(at, float)
    p.add(body, spin(at, Y, [(0, 0), (r * 0.78, 0), (r, h * 0.12), (r * 1.04, h * 0.4), (r, h * 0.66)], 24), node)
    p.add(nose, spin(at + Y * h * 0.655, Y, [(r * 1.0, 0), (r * 0.98, h * 0.03), (r * 0.8, h * 0.16), (r * 0.45, h * 0.28), (r * 0.12, h * 0.34), (0, h * 0.345)], 24), node)
    p.add("steel", ring(at + Y * h * 0.64, Y, r * 1.02, r * 0.09), node)
    p.add("steel", ring(at + Y * h * 0.14, Y, r * 1.0, r * 0.09), node)
    p.add("dark", spin(at - Y * h * 0.10, Y, [(r * 0.78, 0), (r * 0.66, h * 0.05), (r * 0.42, h * 0.10), (0, h * 0.10)], 20), node)
    p.add("fire", can(at - Y * h * 0.075, Y, r * 0.6, h * 0.02, 0.004), node)
    for i in range(fins):
        q = quat(Y, 360 / fins * i + 45); m = qmat(q)
        a, n, f = slab([(r * 0.8, 0), (r * 2.15, -h * 0.13), (r * 2.15, h * 0.05), (r * 0.9, h * 0.32)], -r * 0.09, r * 0.09)
        turn = np.array([[1, 0, 0], [0, 0, 1], [0, 1, 0]], float)
        p.add("red", ((a @ turn.T) @ m.T + at, (n @ turn.T) @ m.T, f[:, ::-1]), node)
    return at


def main():
    b = Body()
    hand = {s: 1 if s == "r" else -1 for s in "rl"}

    # --- in his right hand: the shaft runs along the knuckles (x: past his thumb), the work faces the way the fist does (y)
    w = Prop("wrench"); g = np.array([0.006, 0.105, 0.052])
    w.add("steel", box(g + X * 0.16, (0.62, 0.052, 0.036), 0.014))
    w.add("red", box(g + X * 0.02, (0.24, 0.060, 0.046), 0.016))
    for k in range(5): w.add("dark", box(g + X * (-0.07 + 0.045 * k), (0.012, 0.066, 0.052), 0.004))
    c = g + X * 0.55
    p, n, f = tube([c + 0.088 * np.array([np.cos(a), np.sin(a), 0]) for a in np.radians(np.linspace(62, 332, 26))], 0.040, 10)
    p = p.copy(); p[:, 2] = c[2] + (p[:, 2] - c[2]) * 0.62
    w.add("steel", (p, n, f))
    for a in (62, 332):
        d = np.array([np.cos(np.radians(a)), np.sin(np.radians(a)), 0])
        w.add("steel", box(c + d * 0.088 + (0.024 if a == 62 else 0.03) * np.array([np.cos(np.radians(17)), np.sin(np.radians(17)), 0]), (0.085, 0.060, 0.050), 0.014, (Z, 17)))
    p, n, f = ring(g - X * 0.17, Z, 0.045, 0.021, 24); w.add("steel", (p, n, f))
    w.add("cyan", can(g + X * 0.40 + Z * 0.012, Z, 0.020, 0.014, 0.004)); w.add("cyan", can(g + X * 0.40 - Z * 0.026, Z, 0.020, 0.014, 0.004))
    w.write()

    h = Prop("hammer")
    h.add("wood", box(g + X * 0.13, (0.74, 0.046, 0.046), 0.020))
    for k in (-0.16, 0.02, 0.20): h.add("leather", box(g + X * k, (0.075, 0.056, 0.056), 0.02))
    h.add("steel", can(g - X * 0.27, X, 0.036, 0.04))
    c = g + X * 0.56
    h.add("iron", spin(c - Y * 0.10, Y, [(0, 0), (0.118, 0), (0.125, 0.02), (0.125, 0.22), (0.150, 0.24), (0.158, 0.26), (0.158, 0.315), (0.146, 0.33), (0, 0.33)], 26))
    h.add("yellow", spin(c - Y * 0.045, Y, [(0.1275, 0), (0.131, 0.004), (0.131, 0.046), (0.1275, 0.05)], 26))
    h.add("yellow", spin(c + Y * 0.06, Y, [(0.1275, 0), (0.131, 0.004), (0.131, 0.046), (0.1275, 0.05)], 26))
    h.add("dark", spin(c - Y * 0.21, Y, [(0.115, 0), (0.105, 0.03), (0.075, 0.08), (0.095, 0.11), (0, 0.11)], 24))
    h.add("fire", can(c - Y * 0.19, Y, 0.090, 0.02, 0.004))
    for k in range(3):
        m = qmat(quat(Y, 120 * k + 90)); a, n, f = box((0.150, -0.10, 0), (0.085, 0.16, 0.022), 0.008)
        h.add("red", (a @ m.T + c, n @ m.T, f))
    h.add("steel", box(c, (0.06, 0.075, 0.31), 0.02))
    h.write()

    # --- on his back, over his collar: a rocket on straps
    j = Prop("jetpack")
    back = b.p[(abs(b.p[:, 0]) < 0.12) & (b.p[:, 1] > 0.45) & (b.p[:, 1] < 0.6)][:, 2].min()
    rocket(j, "base", (0, 0.30, back - 0.085), 0.095, 0.62)
    for s in (-1, 1):
        rocket(j, "base", (s * 0.155, 0.36, back - 0.045), 0.050, 0.36, 2, "yellow", "red")
        j.add("leather", tube([(s * 0.13, 0.64, back - 0.02), (s * 0.15, 0.70, back + 0.10), (s * 0.15, 0.66, back + 0.24), (s * 0.15, 0.52, back + 0.30)], 0.020))
    j.add("steel", box((0, 0.50, back - 0.02), (0.36, 0.05, 0.05), 0.015)); j.add("steel", box((0, 0.40, back - 0.02), (0.30, 0.04, 0.05), 0.015))
    j.on(b, "chest"); j.write()

    # --- out of the top of his head
    top = b.p[:, 1].max(); mid = b.p[b.p[:, 1] > top - 0.05].mean(0); cz = mid[2]
    t = Prop("coil"); t.on(b, "head"); t.node("rise", (0, top - 0.03, cz))
    t.add("steel", spin((0, 0, 0), Y, [(0, -0.02), (0.075, -0.02), (0.085, 0), (0.070, 0.035), (0.045, 0.05), (0, 0.05)]), "rise")
    t.add("cream", can((0, 0.03, 0), Y, 0.034, 0.27), "rise")
    a = np.linspace(0, 2 * np.pi * 8, 130); r = 0.050 - 0.012 * a / a[-1]
    t.add("copper", tube(np.c_[np.cos(a) * r, 0.055 + 0.215 * a / a[-1], np.sin(a) * r], 0.0095, 6), "rise")
    t.add("steel", ring((0, 0.31, 0), Y, 0.095, 0.040, 32), "rise"); t.add("steel", can((0, 0.29, 0), Y, 0.09, 0.035), "rise")
    t.add("cyan", ball((0, 0.385, 0), 0.052), "rise"); t.add("copper", can((0, 0.32, 0), Y, 0.018, 0.04), "rise")
    t.clip("play", 34, rise__s=[(0, 0.001), (3, 0.001), (6, (1.2, 0.5, 1.2)), (8, (0.85, 1.25, 0.85)), (10, (1.06, 0.94, 1.06)), (12, 1.0), (24, 1.0), (27, (1.15, 0.8, 1.15)), (31, (0.7, 0.05, 0.7)), (32, 0.001)])
    t.write()

    q = Prop("propeller"); q.on(b, "head"); q.node("rise", (0, top - 0.012, cz)); q.node("rotor", (0, 0.115, 0), parent="rise")
    q.add("steel", can((0, -0.02, 0), Y, 0.055, 0.035), "rise"); q.add("red", can((0, 0, 0), Y, 0.020, 0.12), "rise")
    q.add("yellow", ball((0, 0.02, 0), 0.040, sq=(1, 0.8, 1)), "rotor")
    for k in range(3):
        m = qmat(quat(Y, 120 * k)); a, n, f = box((0.215, 0.012, 0), (0.37, 0.014, 0.088), 0.006, (X, 16))
        q.add("red", (a @ m.T, n @ m.T, f), "rotor")
        a, n, f = box((0.375, 0.012, 0), (0.05, 0.017, 0.092), 0.006, (X, 16)); q.add("cream", (a @ m.T, n @ m.T, f), "rotor")
    turn, k, ks = 0.0, 0, []
    for i in range(0, 43):
        ks.append((i, (Y, turn % 360))); turn += min(46, 6 + i * 6) if i < 28 else max(10, 46 - (i - 28) * 4)
    q.clip("play", 42, rise__s=pop(0, 5, 34, 40), rotor__r=ks); q.write()

    # --- a boot with a rocket in its sole
    k = Prop("boot"); fc = b.p[b.w[:, b.bone("foot.r")] > 0.6]; lo, hi = fc.min(0), fc.max(0); m0 = (lo + hi) / 2
    k.node("puff", m0)
    size = hi - lo
    k.add("red", box((0, 0.012, 0.004), (size[0] + 0.05, size[1] + 0.045, size[2] + 0.045), 0.045), "puff")
    k.add("red", box((0, size[1] * 0.5 + 0.045, -0.035), (size[0] + 0.035, 0.13, 0.15), 0.045), "puff")
    k.add("cream", box((0, size[1] * 0.5 + 0.115, -0.035), (size[0] + 0.060, 0.045, 0.175), 0.02), "puff")
    k.add("steel", box((0, -size[1] / 2 - 0.022, 0.004), (size[0] + 0.075, 0.045, size[2] + 0.075), 0.02), "puff")
    for z in (-0.055, 0.055):
        k.add("dark", spin((0, -size[1] / 2 - 0.095, z), Y, [(0.062, 0), (0.052, 0.03), (0.036, 0.055), (0, 0.055)]), "puff")
        k.add("fire", can((0, -size[1] / 2 - 0.082, z), Y, 0.047, 0.012, 0.003), "puff")
    k.on(b, "foot.r"); k.clip("play", 40, puff__s=pop(0, 5, 26, 32, 1.12)); k.write()

    # --- a thousand kilos of iron he rides down (his own height off the floor: he sits on it)
    w = Prop("weight"); w.node("drop")
    a, n, f = slab([(-0.215, -0.215), (0.215, -0.215), (0.215, 0.215), (-0.215, 0.215)], 0, 0.27)
    p = np.array(a); s = 1.16 - 0.34 * p[:, 1] / 0.27; p[:, 0] *= s; p[:, 2] *= s; p, n, f = flat(p, np.arange(len(p)).reshape(-1, 3), 20)
    w.add("iron", (p, n, f), "drop")
    w.add("dark", box((0, 0.018, 0), (0.53, 0.05, 0.53), 0.018), "drop"); w.add("steel", box((0, 0.272, 0), (0.37, 0.024, 0.37), 0.01), "drop")
    for s in (-1, 1):
        for ax in (0, 2):
            at = np.zeros(3); at[1], at[ax] = 0.145, s * 0.216
            sz = np.array([0.22, 0.085, 0.22]); sz[ax] = 0.012
            w.add("yellow", box(at, sz, 0.005, ((Z if ax == 0 else X), (18 if ax == 0 else -18) * s)), "drop")
            for i in (-1, 0, 1):
                c = at * 1.0; c[ax] += 0.006 * s; c[2 - ax] = i * 0.062
                w.add("dark", box(c, np.where(np.arange(3) == ax, 0.012, np.where(np.arange(3) == 1, 0.055, 0.03)), 0.004, ((Z if ax == 0 else X), (18 if ax == 0 else -18) * s)), "drop")
    w.add("steel", ring((0, 0.335, 0), X, 0.062, 0.020), "drop")
    w.clip("drop", 60, drop__s=pop(1, 8), drop__t=[(0, (0, 0.10, 0)), (8, (0, 0.06, 0)), (11, (0, 0, 0))])
    w.clip("land", 30, drop__s=[(0, (1.12, 0.8, 1.12)), (3, (0.96, 1.05, 0.96)), (6, 1.0), (18, 1.0), (21, 1.1), (26, 0.001)], drop__t=[(0, (0, -0.02, 0))])
    w.write()

    # --- the ground he hits, coming up either side
    d = Prop("slabs")
    for i, (z, s) in enumerate(((0.50, 1), (-0.50, -1))):
        d.node("s%d" % i, (0, -0.6, z)); g = np.random.default_rng(5 + i)
        for q, (dx, dz, tall, wide, lean) in enumerate(((0, 0, 0.66, 0.40, 14), (0.15, 0.14 * s, 0.48, 0.30, 28), (-0.16, 0.12 * s, 0.52, 0.31, 22), (0.05, -0.17 * s, 0.38, 0.26, -14), (-0.05, 0.28 * s, 0.32, 0.26, 38))):
            ang = np.sort(g.uniform(0, 2 * np.pi, 6) * 0.35 + np.arange(6) * np.pi / 3)
            a, n, f = slab(np.c_[np.cos(ang), np.sin(ang)] * wide / 2, 0, tall)
            p = a.copy(); p[:, :1] *= 1 - 0.55 * p[:, 1:2] / tall; p[:, 2:] *= 1 - 0.45 * p[:, 1:2] / tall; p[:, 1] += np.where(p[:, 1] > tall / 2, p[:, 2] * 0.5 * s, 0)
            m = qmat(quat(X, lean * s)); p, n, f = flat(p @ m.T, np.arange(len(p)).reshape(-1, 3), 20)
            d.add("stone" if q % 2 == 0 else "stone2", (p + (dx, 0, dz), n, f), "s%d" % i)
        d.add("violet", ball((0, 0.05, 0), 0.10, sq=(1.2, 0.5, 1.4)), "s%d" % i)
    up = lambda z: [(0, (0, -0.7, z)), (14, (0, -0.7, z)), (16, (0, 0.02, z)), (18, (0, -0.05, z)), (30, (0, -0.07, z)), (44, (0, -0.75, z))]
    d.clip("play", 56, s0__t=up(0.50), s1__t=up(-0.50)); d.write()

    # --- a boulder out of nowhere, over his head and down
    r = Prop("boulder"); r.node("rock"); r.add("stone", rock((0, 0, 0), 0.235, 3), "rock")
    for i, v in enumerate(((0.16, 0.10, 0.08), (-0.14, -0.08, 0.10), (0.02, 0.17, -0.12), (0.05, -0.14, -0.14))): r.add("stone2", rock(v, 0.11, 20 + i), "rock")
    r.clip("play", 44, rock__s=pop(1, 7), rock__t=[(0, (0, 1.08, -0.02)), (7, (0, 1.16, -0.05)), (9, (0, 1.17, -0.08)), (11, (0, 1.10, 0.18)), (13, (0, 0.78, 0.44)), (14, (0, 0.52, 0.47)), (16, (0, 0.20, 0.42))],
           rock__r=[(0, (X, -60)), (8, (X, -10)), (16, (X, 90))]); r.write()

    # --- what he throws people with
    c = Prop("cannon"); c.node("cart", (0, 0, 0.62)); c.node("barrel", (0, 0.24, 0), parent="cart")
    P = [(0, -0.31), (0.05, -0.30), (0.07, -0.26), (0.05, -0.23), (0.15, -0.22), (0.19, -0.14), (0.185, 0.10), (0.165, 0.30), (0.20, 0.33), (0.21, 0.38), (0.19, 0.41), (0.145, 0.41), (0.135, 0.10), (0, 0.10)]
    c.add("iron", spin((0, 0, 0), Z, P, 28), "barrel"); c.add("void", can((0, 0, 0.24), Z, 0.14, 0.01, 0.002), "barrel")
    for z in (-0.12, 0.08, 0.25): c.add("yellow", ring((0, 0, z), Z, 0.186 - max(0, z) * 0.07, 0.016), "barrel")
    c.add("copper", tube([(0, 0.13, -0.20), (0.0, 0.24, -0.23), (0.03, 0.29, -0.28), (0.01, 0.34, -0.27)], 0.010), "barrel"); c.node("spark", (0.01, 0.35, -0.27), parent="barrel"); c.add("fire", ball((0, 0, 0), 0.032), "spark")
    for s in (-1, 1):
        c.add("wood", ring((s * 0.23, 0.17, -0.02), X, 0.145, 0.026, 28), "cart"); c.add("steel", can((s * 0.215, 0.17, -0.02), X * s, 0.040, 0.05), "cart")
        for i in range(4): c.add("wood", box((s * 0.23, 0.17, -0.02), (0.022, 0.27, 0.030), 0.006, (X, 45 * i)), "cart")
        c.add("wood", box((s * 0.16, 0.20, -0.07), (0.05, 0.10, 0.42), 0.015, (X, 14)), "cart")
    q = (X, -32)
    c.clip("play", 60, cart__s=pop(2, 9, 50, 57), cart__t=[(0, (0, 0.5, 0.62)), (4, (0, 0.5, 0.62)), (8, (0, 0, 0.62)), (33, (0, 0, 0.62)), (36, (0, 0.03, 0.50)), (42, (0, 0, 0.53)), (48, (0, 0, 0.60))],
           barrel__r=[(0, (X, -70)), (16, (X, -70)), (22, q), (33, q), (35, (X, -44)), (39, (X, -28)), (43, q)],
           barrel__s=[(0, 1), (14, 1), (15.5, (1.16, 1.16, 0.88)), (18, 1), (30, 1), (33, (1.22, 1.22, 0.80)), (35, (0.88, 0.88, 1.25)), (38, (1.05, 1.05, 0.95)), (41, 1)],
           spark__s=[(0, 0.001), (16, 0.001), (18, 1.2), (20, 0.8), (22, 1.3), (24, 0.8), (26, 1.4), (28, 0.9), (30, 1.6), (32, 1.8), (33, 0.001)]); c.write()

    o = Prop("holes")
    for name, at, turn in (("a", (0, 0.015, 0.43), (X, 90)), ("b", (0, 0.60, -0.62), (Y, 0))):
        o.node(name, at, quat(*turn)); o.node(name + "s", parent=name)
        o.add("violet", ring((0, 0, 0), Z, 0.36, 0.030, 40), name); o.add("lilac", ring((0, 0, 0), Z, 0.325, 0.012, 40), name)
        o.add("void", can((0, 0, -0.012), Z, 0.34, 0.008, 0.002, 36), name)
        for i in range(3):
            a = np.linspace(0, 4.2, 22) + i * 2.094; r = np.linspace(0.31, 0.03, 22)
            o.add("violet" if i else "lilac", tube(np.c_[np.cos(a) * r, np.sin(a) * r, np.full(22, 0.004)], 0.012, 6), name + "s")
    turn = [(i, (Z, i * 24 % 360)) for i in range(0, 51)]
    o.clip("play", 50, a__s=pop(4, 11, 21, 27), b__s=pop(15, 22, 37, 44), as__r=turn, bs__r=turn); o.write()

    s = Prop("rocket"); s.node("fly", (0, 0.10, 0.50)); rocket(s, "fly", (0, 0, 0), 0.125, 1.08)
    s.add("yellow", ring((0, 0.40, 0), Y, 0.131, 0.018), "fly"); s.add("yellow", ring((0, 0.58, 0), Y, 0.131, 0.018), "fly")
    fl = [(0, (0, 0.10, 0.50)), (17, (0, 0.10, 0.50))] + [(i, ((0.012 if i % 2 else -0.012), 0.10 + 0.01 * (i % 3), 0.50 + (0.012 if i % 4 < 2 else -0.012))) for i in range(18, 27)]
    fl += [(i, (0, 0.10 + 1.25 * ((i - 26) / 17) ** 2, 0.50)) for i in range(27, 44)]
    s.clip("play", 60, fly__t=fl, fly__s=pop(2, 8)); s.write()

    e = Prop("chair"); e.node("sit", (0, 0, 0.47))
    e.add("wood", box((0, 0.22, 0), (0.36, 0.05, 0.34), 0.012), "sit"); e.add("wood", box((0, 0.56, 0.17), (0.36, 0.66, 0.045), 0.012), "sit")
    for x in (-0.15, 0.15):
        for z in (-0.13, 0.15): e.add("wood", box((x, 0.10, z), (0.045, 0.20, 0.045), 0.008), "sit")
        e.add("wood", box((x * 1.25, 0.37, 0), (0.045, 0.035, 0.32), 0.008), "sit"); e.add("wood", box((x * 1.25, 0.29, -0.13), (0.04, 0.16, 0.04), 0.008), "sit")
        e.add("leather", ring((x * 1.25, 0.385, -0.08), Z, 0.045, 0.014, 18), "sit")
        e.add("copper", ring((x, 0.90, 0.17), Y, 0.040, 0.014, 20), "sit"); e.add("steel", can((x, 0.86, 0.17), Y, 0.020, 0.13), "sit"); e.add("cyan", ball((x, 1.01, 0.17), 0.038), "sit")
        e.add("copper", tube([(x, 0.92, 0.18), (x * 1.5, 0.80, 0.22), (x * 1.4, 0.45, 0.24), (x, 0.24, 0.20)], 0.011), "sit")
    e.add("steel", spin((0, 0.80, 0.02), Y, [(0.125, 0), (0.130, 0.02), (0.115, 0.075), (0.07, 0.115), (0, 0.125)]), "sit"); e.add("steel", tube([(0, 0.92, 0.02), (0, 0.98, 0.09), (0, 0.90, 0.17)], 0.014), "sit")
    e.add("yellow", box((0, 0.10, -0.155), (0.30, 0.055, 0.02), 0.006), "sit")
    for i in (-1, 0, 1): e.add("dark", box((i * 0.09, 0.10, -0.167), (0.03, 0.055, 0.006), 0.002, (Z, 25)), "sit")
    e.node("lever", (-0.27, 0.32, -0.12), parent="sit"); e.add("steel", box((-0.27, 0.16, -0.12), (0.07, 0.32, 0.07), 0.012), "sit")
    e.add("dark", box((0, 0.10, 0), (0.024, 0.20, 0.024), 0.008), "lever"); e.add("red", ball((0, 0.22, 0), 0.040), "lever")
    jig = [(i, (0.014 if i % 2 else -0.014, 0, 0.47 + (0.014 if i % 4 < 2 else -0.014))) for i in range(19, 34)]
    e.clip("play", 50, sit__s=pop(2, 8, 40, 46), sit__t=[(0, (0, 0, 0.47)), (18, (0, 0, 0.47))] + jig + [(35, (0, 0, 0.47))], lever__r=[(0, (X, 25)), (14, (X, 25)), (17, (X, -70)), (34, (X, -70)), (38, (X, 25))]); e.write()

    # --- left on the floor
    y = Prop("peel"); y.add("pith", ball((0, 0.05, 0), 0.060, sq=(1, 0.9, 1)))
    for i in range(4):
        q = qmat(quat(Y, 90 * i + 30)); a = np.linspace(0, 1, 9)
        cen = np.c_[np.zeros(9), 0.115 * (1 - a) ** 0.7 * (1 + 0.6 * a) + 0.012 + 0.028 * a ** 4, 0.02 + 0.19 * a]; wid = 0.055 * np.sin(np.pi * (0.22 + 0.74 * a)) + 0.004
        for mat, off in (("peel", 0.006), ("pith", -0.003)):
            p = np.concatenate([np.stack([cen + X * wid[:, None] * s + Y * (off - 0.012 * abs(s) * (1 if mat == "peel" else 1)) for s in (-1, -0.5, 0, 0.5, 1)], 1).reshape(-1, 3)])
            f = np.array([t for u in range(8) for v in range(4) for t in ((u * 5 + v, u * 5 + v + 1, u * 5 + v + 6), (u * 5 + v, u * 5 + v + 6, u * 5 + v + 5))])
            p, n, f = flat(p, f if mat == "pith" else f[:, ::-1], 60); y.add(mat, (p @ q.T, n @ q.T, f))
    y.add("wood", can((0, 0.115, 0), Y, 0.015, 0.05, 0.004))
    y.write()


if __name__ == "__main__":
    main()
