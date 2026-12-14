# Smooth the bone weights where a fighter's mesh tears under its clips.
#
#     blender -b -P smooth_tears.py -- <in.glb> <weights.json> <rings> <iterations> [clip_prefix]     (LIMCM=4 for a 4 cm limit)
#     python write_weights.py <in.glb> <weights.json> <out.glb>
#
# Scans every integer frame of every clip (or those whose name starts with clip_prefix) for edges stretched past 2x and
# LIMCM cm (default 8, scaled by the standing height) longer, then smooths the weights of the vertices on those edges and
# <rings> rings around them (vertices on the same spot together, so texture seams stay shut; brain_dome vertices never),
# re-scans and prints which clips got worse. write_weights.py then writes the new top-4 weights into the GLB in place.
# Darwin v6 (December 2026): two passes of 3 rings / 20 iterations at LIMCM=4.
import bpy, sys, json
import numpy as np
argv = sys.argv[sys.argv.index("--") + 1:]
src, out, rings, iters = argv[0], argv[1], int(argv[2]), int(argv[3])
only = argv[4] if len(argv) > 4 else ""
RIGID = {"brain_dome"}
bpy.ops.wm.read_factory_settings(use_empty=True); bpy.ops.import_scene.gltf(filepath=src)
sc = bpy.context.scene
arm = next(o for o in sc.objects if o.type == 'ARMATURE')
body = max((o for o in sc.objects if o.type == 'MESH'), key=lambda o: len(o.data.vertices))
me = body.data; V = len(me.vertices)
E = np.zeros(len(me.edges) * 2, np.int32); me.edges.foreach_get('vertices', E); E = E.reshape(-1, 2)
R = np.zeros(V * 3, np.float32); me.vertices.foreach_get('co', R); R = R.reshape(-1, 3)
R = R.astype(np.float64)
r0 = np.linalg.norm(R[E[:, 0]] - R[E[:, 1]], axis=1); ok = r0 > 1e-6
LIMCM = float(__import__("os").environ.get("LIMCM", "8")); lim = LIMCM / 100 * body.dimensions.z / 0.955  # rest height: dimensions read before any pose
acts = [a for a in bpy.data.actions if a.name.startswith(only)]
arm.animation_data_create()

def scan(tag):
    per, badv = {}, set()
    for a in acts:
        arm.animation_data.action = a
        if getattr(a, "slots", None): arm.animation_data.action_slot = a.slots[0]
        f0, f1 = int(a.frame_range[0]), int(a.frame_range[1]); worst = 0; frames = 0
        for f in range(f0, f1 + 1):
            sc.frame_set(f); dg = bpy.context.evaluated_depsgraph_get(); m = body.evaluated_get(dg).to_mesh()
            C = np.zeros(V * 3, np.float32); m.vertices.foreach_get('co', C); C = C.reshape(-1, 3).astype(np.float64); body.evaluated_get(dg).to_mesh_clear()
            r1 = np.linalg.norm(C[E[:, 0]] - C[E[:, 1]], axis=1)
            bad = ok & (r1 > 2 * r0) & (r1 - r0 > lim)
            nb = int(bad.sum())
            if nb: badv.update(E[bad].ravel().tolist()); frames += 1; worst = max(worst, nb)
        if worst: per[a.name] = (frames, worst)
    print(tag, "clips with tears", len(per), json.dumps(per)); sys.stdout.flush()
    return per, badv

names = [g.name for g in body.vertex_groups]; G = len(names)
W = np.zeros((V, G))
for v in me.vertices:
    for g in v.groups: W[v.index, g.group] = g.weight
dom = W.argmax(1); rigid = np.isin(dom, [names.index(n) for n in RIGID if n in names])

before, badv = scan("BEFORE")
T = np.zeros(V, bool); T[list(badv)] = True
nbr = [[] for _ in range(V)]
for a, b in E: nbr[a].append(b); nbr[b].append(a)
for _ in range(rings):
    T2 = T.copy()
    for i in np.nonzero(T)[0]: T2[nbr[i]] = True
    T = T2
# vertices on the same spot (the two sides of a texture seam) are smoothed together, or the seam opens
key = np.round(R / 1e-5).astype(np.int64)
_, inv = np.unique(key, axis=0, return_inverse=True); inv = inv.ravel()
twins = {}
for i, k in enumerate(inv): twins.setdefault(int(k), []).append(i)
for i in np.nonzero(T)[0]: T[twins[int(inv[i])]] = True
T &= ~rigid
idx = np.nonzero(T)[0]; print("smoothing", len(idx), "vertices from", len(badv), "torn-edge vertices")
groups = {int(inv[i]) for i in idx}; groups = [twins[g] for g in groups if len(twins[g]) > 1]
W2 = W.copy()
for _ in range(iters):
    Wn = W2.copy()
    for i in idx:
        nb = [k for k in nbr[i] if not rigid[k]]
        if nb: Wn[i] = 0.5 * W2[i] + 0.5 * W2[nb].mean(0)
    for g in groups: Wn[g] = Wn[g].mean(0)
    W2 = Wn
for g in groups: W2[g] = W2[g].mean(0)
for i in idx:  # top 4, normalised
    w = W2[i]; keep = np.argsort(w)[-4:]; z = np.zeros(G); z[keep] = w[keep]; W2[i] = z / z.sum()
for i in idx:
    for gi in range(G):
        vg = body.vertex_groups[gi]
        if W2[i, gi] > 0: vg.add([int(i)], float(W2[i, gi]), 'REPLACE')
        elif W[i, gi] > 0: vg.remove([int(i)])
after, _ = scan("AFTER")
worse = {k: (before.get(k), v) for k, v in after.items() if k not in before or v[1] > before[k][1]}
print("WORSE", json.dumps(worse))
json.dump({"vertices": [int(i) for i in idx],
           "weights": [{names[g]: round(float(W2[i, g]), 6) for g in np.nonzero(W2[i])[0]} for i in idx],
           "before": before, "after": after}, open(out, "w"))
print("WROTE", out)
