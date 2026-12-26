# props.py <darwin.glb> <out dir>: Darwin's two emote props, darwin_bulb.glb (on brain_dome) and darwin_book.glb (on hand.l).
# Built from plain boxes and lathes, set in the bone's own space so the game can hang them on the bone as they are.
import sys, json, struct, math, os
import numpy as np
from samp import G  # (samp.py: a bone's place in a clip)
def lathe(prof, n=20):   # [(radius, height)...] round the upright
    v, t = [], []
    for r, h in prof:
        for i in range(n): a = 2 * math.pi * i / n; v.append((r * math.cos(a), h, r * math.sin(a)))
    for k in range(len(prof) - 1):
        for i in range(n): a, b = k * n + i, k * n + (i + 1) % n; t += [(a, a + n, b), (b, a + n, b + n)]
    return np.array(v, float), np.array(t)
def box(c, s):
    v = np.array([(x, y, z) for x in (-.5, .5) for y in (-.5, .5) for z in (-.5, .5)]) * s + c
    return v, np.array([(0, 1, 3), (0, 3, 2), (4, 6, 7), (4, 7, 5), (0, 4, 5), (0, 5, 1), (2, 3, 7), (2, 7, 6), (0, 2, 6), (0, 6, 4), (1, 5, 7), (1, 7, 3)])
def write(path, parts, inv):   # parts: (name, verts, tris, colour, emissive)
    blob, views, accs, prims, mats = b"", [], [], [], []
    def add(a, typ, comp, target):
        nonlocal blob
        blob += b"\0" * (-len(blob) % 4); views.append({"buffer": 0, "byteOffset": len(blob), "byteLength": a.nbytes, "target": target}); blob += a.tobytes()
        d = {"bufferView": len(views) - 1, "componentType": comp, "count": len(a) if typ != "SCALAR" else a.size, "type": typ}
        if typ == "VEC3": d.update(min=a.min(0).tolist(), max=a.max(0).tolist())
        accs.append(d); return len(accs) - 1
    for name, v, t, col, em in parts:
        p = (np.c_[v, np.ones(len(v))] @ inv.T)[:, :3]
        q = p[t.reshape(-1)]; n = np.cross(q[1::3] - q[0::3], q[2::3] - q[0::3]); n /= np.maximum(np.linalg.norm(n, axis=1, keepdims=True), 1e-9)
        if name == "glass":
            c = v.mean(0); w = v[t.reshape(-1)] - c; w /= np.linalg.norm(w, axis=1, keepdims=True); N = w @ inv[:3, :3].T; N /= np.linalg.norm(N, axis=1, keepdims=True)
        else: N = np.repeat(n, 3, 0)
        mats.append({"name": name, "pbrMetallicRoughness": {"baseColorFactor": [*col, 1], "metallicFactor": 0, "roughnessFactor": .6}, "emissiveFactor": em, "doubleSided": True})
        prims.append({"attributes": {"POSITION": add(q.astype("<f4"), "VEC3", 5126, 34962), "NORMAL": add(N.astype("<f4"), "VEC3", 5126, 34962)}, "indices": add(np.arange(len(q), dtype="<u4"), "SCALAR", 5125, 34963), "material": len(mats) - 1})
    blob += b"\0" * (-len(blob) % 4); nm = os.path.basename(path)[:-4]
    j = json.dumps({"asset": {"version": "2.0", "generator": "tools/props/darwin_emote_props.py"}, "scene": 0, "scenes": [{"nodes": [0]}], "nodes": [{"name": nm, "mesh": 0}], "meshes": [{"name": nm, "primitives": prims}], "materials": mats, "accessors": accs, "bufferViews": views, "buffers": [{"byteLength": len(blob)}]}).encode()
    j += b" " * (-len(j) % 4)
    open(path, "wb").write(struct.pack("<III", 0x46546C67, 2, 28 + len(j) + len(blob)) + struct.pack("<II", len(j), 0x4E4F534A) + j + struct.pack("<II", len(blob), 0x004E4942) + blob)
g, out = G(sys.argv[1]), sys.argv[2]
def bone(clip, t, n): return g.pose(clip, t)(g.name[n])
# the bulb: right above the brain as he points up (world: x his left, y up, z forward)
W = bone("Darwin_Emote_Eureka", 30 / 60, "brain_dome"); top = W[:3, 3]; print("brain at", top)
o = np.array([top[0], top[1] + .23, top[2]])
gl, gt = lathe([(.001, .155), (.03, .15), (.055, .125), (.064, .095), (.055, .062), (.034, .03), (.028, .012)]); cp, ct = lathe([(.029, .014), (.031, .004), (.027, -.004), (.031, -.012), (.027, -.02), (.029, -.028), (.012, -.038), (.001, -.04)])
rays = [box((0, 0, 0), (.012, .045, .012)) for _ in range(7)]; parts = [("glass", gl + o, gt, (1, .86, .25), [1, .75, .15]), ("cap", cp + o, ct, (.45, .45, .5), [0, 0, 0])]
for i, (v, t) in enumerate(rays):
    a = math.radians(-110 + 220 * i / 6 ); r = .115; c, s = math.cos(a), math.sin(a); v = v + (0, r, 0); parts.append(("ray", np.c_[v[:, 0] * c + v[:, 1] * s, -v[:, 0] * s + v[:, 1] * c, v[:, 2]] + o + (0, .09, 0), t, (1, .8, .2), [1, .7, .1]))
write(out + "/darwin_bulb.glb", parts, np.linalg.inv(W))
# the book: held open in front of his chest, its covers to the front, tipped back so he can read it
W = bone("Darwin_Emote_Book", 45 / 60, "hand.l"); R = bone("Darwin_Emote_Book", 45 / 60, "hand.r"); mid = (W[:3, 3] + R[:3, 3]) / 2; print("hands", W[:3, 3], R[:3, 3], "head", bone("Darwin_Emote_Book", 45 / 60, "head")[:3, 3])
parts = []
def turn(v, yaw, tip):
    c, s = math.cos(yaw), math.sin(yaw); v = np.c_[v[:, 0] * c + v[:, 2] * s, v[:, 1], -v[:, 0] * s + v[:, 2] * c]
    c, s = math.cos(tip), math.sin(tip); return np.c_[v[:, 0], v[:, 1] * c - v[:, 2] * s, v[:, 1] * s + v[:, 2] * c]
for sd in (-1, 1):
    for nm, c, s, col in (("cover", (sd * .062, 0, .012), (.124, .175, .010), (.36, .16, .62)), ("pages", (sd * .058, 0, -.002), (.112, .160, .018), (.96, .92, .80)), ("mark", (sd * .062, .02, .0185), (.05, .012, .003), (1, .82, .2)), ("mark2", (sd * .062, -.02, .0185), (.05, .012, .003), (1, .82, .2))):
        v, t = box(np.array(c), np.array(s)); parts.append((nm, turn(v, sd * .28, .45) + mid + (0, .05, .05), t, col, [0, 0, 0]))
write(out + "/darwin_book.glb", parts, np.linalg.inv(W)); print("ok")
