# ease_snaps.py <in.glb> <out.glb> <rig> <data dir>: (poses on the frames that hit are kept exactly)
# spreads one-frame snaps in Darwin's and Koko's clips over a few frames. Every joint that turns more
# than FLIP degrees in one frame is turned over 3 frames each side instead (props that appear in the hand are left alone). The tail: eased as a whole, just
# enough that no joint of it whips round (first and last pose kept); LIMBS: these bones turned smoothly from the pose `w` frames before the snap to `w` after it.
import json, struct, sys, numpy as np
LIMBS = {}
PROPS = {"gun.l": "hand.l", "gun.r": "hand.r", "wrench": "hand.r"}  # things he holds: they ride another bone (the metal claw, his belt), so they are put back in the hand that has them after the easing
d = bytearray(open(sys.argv[1], "rb").read()); n = struct.unpack("<I", d[12:16])[0]; j = json.loads(d[20:20 + n]); base = 28 + n
RAW = bytes(d)
def acc(i, src=None):
    a = j["accessors"][i]; v = j["bufferViews"][a["bufferView"]]; k = {"SCALAR": 1, "VEC3": 3, "VEC4": 4}[a["type"]]
    return np.frombuffer(d if src is None else src, "<f4", a["count"] * k, base + v.get("byteOffset", 0) + a.get("byteOffset", 0)).reshape(-1, k)
def slerp(a, b, u):
    c = float(a @ b)
    if c < 0: b, c = -b, -c
    if c > .9995: q = a + (b - a) * u
    else: t = np.arccos(min(c, 1)); q = (np.sin((1 - u) * t) * a + np.sin(u * t) * b) / np.sin(t)
    return q / np.linalg.norm(q)
def mul(a, b):
    x, y, z, w = a; X, Y, Z, W = b
    return np.array([w * X + x * W + y * Z - z * Y, w * Y - x * Z + y * W + z * X, w * Z + x * Y - y * X + z * W, w * W - x * X - y * Y - z * Z])
def turn(q, v): return v + 2 * np.cross(q[:3], np.cross(q[:3], v) + q[3] * v)
def untwist(a):
    """The tail's bones point exactly where they did, but none rolls about its own length (the roll is what flips)."""
    tr = {j["nodes"][c["target"]["node"]].get("name", ""): (c["target"]["node"], a["samplers"][c["sampler"]]) for c in a["channels"] if c["target"]["path"] == "rotation"}
    names = sorted(n for n in tr if n.startswith("tail."))
    if len(names) < 3: return
    Q = [acc(tr[n][1]["output"]) for n in names]; rest = [np.array(j["nodes"][tr[n][0]].get("rotation", [0, 0, 0, 1]), float) for n in names]
    if len({len(q) for q in Q}) != 1: print("  tail keys differ", a["name"]); return
    Y = np.array([0, 1., 0])
    for f in range(len(Q[0])):
        old = new = np.array([0, 0, 0, 1.])
        for q, r in zip(Q, rest):
            old = mul(old, q[f].astype(float)); base = mul(new, r); u, v = turn(base, Y), turn(old, Y)
            s = np.append(np.cross(u, v), 1 + u @ v); s = s / np.linalg.norm(s) if np.linalg.norm(s) > 1e-6 else np.array([1., 0, 0, 0])
            w = mul(s, base); w /= np.linalg.norm(w); l = mul(new * [-1, -1, -1, 1], w)
            q[f] = l / np.linalg.norm(l); new = w
done = set()
rig = json.load(open(sys.argv[4] + "/models.json", encoding="utf8"))["rigs"][sys.argv[3]]["moves"]; mvs = json.load(open(sys.argv[4] + "/characters/%s.json" % sys.argv[3], encoding="utf8"))["moves"]
HITS = {}
for k, v in rig.items():
    if isinstance(v, list): HITS.setdefault(v[0], set()).update(h["start"] for h in mvs.get(k, {}).get("hitboxes") or [])
TAIL_HIT = ("Koko_Tilt_D",)  # (the tail is what hits: its whip is meant)
def step(q): return np.degrees(2 * np.arccos(np.clip(abs((q[1:] * q[:-1]).sum(1)), 0, 1)))
def qm(a, b):  # (batched mul)
    x, y, z, w = a.T; X, Y, Z, W = b.T
    return np.stack([w * X + x * W + y * Z - z * Y, w * Y - x * Z + y * W + z * X, w * Z + x * Y - y * X + z * W, w * W - x * X - y * Y - z * Z], 1)
def ease_tail(a):
    T = sorted((j["nodes"][c["target"]["node"]]["name"], c["sampler"]) for c in a["channels"] if c["target"]["path"] == "rotation" and j["nodes"][c["target"]["node"]].get("name", "").startswith("tail."))
    if not T or a["name"] in TAIL_HIT: return
    Q = [acc(a["samplers"][s]["output"]) for _, s in T]; n = len(Q[0])
    def worst(L):  # the most any tail bone turns in a frame, as seen from his hips
        m, r = 0, np.tile([0, 0, 0, 1.], (n, 1))
        for q in L: r = qm(r, q.astype(float)); m = max(m, step(r).max(initial=0))
        return m
    was = worst(Q)
    if was <= 90 or n < 6: return
    P = [q.astype(float).copy() for q in Q]
    for lim in (40, 30, 24, 18, 14, 11, 9, 7, 5):  # follow the keyed tail, but no joint faster than this (degrees a frame), from both ends
        R = []
        for p in P:
            def follow(p):
                o = p.copy()
                for i in range(1, n):
                    d = step(np.stack([o[i - 1], p[i]]))[0]; o[i] = slerp(o[i - 1], p[i], min(1, lim / max(d, 1e-6)))
                return o
            f, b = follow(p), follow(p[::-1])[::-1]; r = p.copy()
            for i in range(n):
                u = i / (n - 1); r[i] = slerp(f[i], b[i], u * u * (3 - 2 * u))
            R.append(r)
        if worst(R) <= 78: break
    for q, r in zip(Q, R): q[:] = r
    print("  %s tail: %.0f -> %.0f (%d a frame)" % (a["name"], was, worst(Q), lim)); done.add(("tail", a["name"]))
for a in j["animations"]: untwist(a); ease_tail(a)
for a in j["animations"]:
    limb = LIMBS.get(a["name"])
    if not limb: continue
    for ch in a["channels"]:
        nm = j["nodes"][ch["target"]["node"]].get("name", ""); s = a["samplers"][ch["sampler"]]
        if ch["target"]["path"] != "rotation" or s["output"] in done: continue
        t, q = acc(s["input"])[:, 0], acc(s["output"])
        if any(z in nm.lower() for z in ("servo", "gun", "claw", "jaw", "blaster", "muzzle", "curl", "tip")):
            f, w = limb; ia, ib = int(np.argmin(abs(t - (f - w) / 60))), int(np.argmin(abs(t - (f + 1 + w) / 60))); A, B = q[ia].astype(float), q[ib].astype(float)
            for i in range(ia + 1, ib):
                u = (t[i] - t[ia]) / (t[ib] - t[ia]); q[i] = slerp(A, B, u * u * (3 - 2 * u))
            done.add(s["output"])
FLIP, SKIP = 105, ("gun.", "wrench", "tail", "clip", "socket", "slot")
for a in j["animations"]:
    FLIP = 70 if a["name"] == "Darwin_Tilt_U" else 105
    for ch in a["channels"]:
        nm = j["nodes"][ch["target"]["node"]].get("name", ""); s = a["samplers"][ch["sampler"]]
        if ch["target"]["path"] != "rotation" or any(z in nm.lower() for z in SKIP): continue
        t, q = acc(s["input"])[:, 0], acc(s["output"])
        if len(q) < 4: continue
        for go in range(6):
            d1 = step(q); f = int(d1.argmax())
            if d1[f] <= FLIP: break
            w = 2 + go; ia, ib = max(0, f - w), min(len(q) - 1, f + 1 + w)
            for h in HITS.get(a["name"], ()):
                if ia < h <= f: ia = h
                elif f < h < ib: ib = h
            A, B = q[ia].astype(float), q[ib].astype(float)
            for i in range(ia + 1, ib):
                u = (t[i] - t[ia]) / (t[ib] - t[ia]); q[i] = slerp(A, B, u * u * (3 - 2 * u))
            print("  %s %s frame %d: %.0f -> %.0f" % (a["name"], nm, f, d1[f], step(q).max())); done.add(s["output"])
nodes = j["nodes"]; PARENT = {c: i for i, n_ in enumerate(nodes) for c in n_.get("children", [])}
def worlds(a, src, names, times):
    """Those bones' matrices in the clip, one a time, (and their parents'), read from `src`."""
    tr = {(c["target"]["node"], c["target"]["path"]): a["samplers"][c["sampler"]] for c in a["channels"]}; memo = {}
    def val(i, path, rest):
        s = tr.get((i, path))
        if s is None: return np.tile(np.array(nodes[i].get(path, rest), float), (len(times), 1))
        t, v = acc(s["input"], src)[:, 0], acc(s["output"], src).astype(float); k = np.clip(np.searchsorted(t, times - 1e-5), 0, len(t) - 1)
        return v[k]
    def world(i):
        if i in memo: return memo[i]
        x, y, z, w = val(i, "rotation", [0, 0, 0, 1]).T; m = np.zeros((len(times), 4, 4)); m[:, 3, 3] = 1; m[:, :3, 3] = val(i, "translation", [0, 0, 0])
        m[:, :3, :3] = np.stack([1 - 2 * (y * y + z * z), 2 * (x * y - z * w), 2 * (x * z + y * w), 2 * (x * y + z * w), 1 - 2 * (x * x + z * z), 2 * (y * z - x * w), 2 * (x * z - y * w), 2 * (y * z + x * w), 1 - 2 * (x * x + y * y)], 1).reshape(-1, 3, 3) * val(i, "scale", [1, 1, 1])[:, None, :]
        memo[i] = m if i not in PARENT else world(PARENT[i]) @ m
        return memo[i]
    return [world(i) for i in names]
def quat(m):
    m = m / np.linalg.norm(m, axis=0); q = np.array([m[2, 1] - m[1, 2], m[0, 2] - m[2, 0], m[1, 0] - m[0, 1], 1 + np.trace(m)])
    if q[3] < 1e-3:
        k = int(np.argmax(np.diag(m))); a_, b_ = (k + 1) % 3, (k + 2) % 3; q = np.zeros(4)
        q[k] = 1 + m[k, k] - m[a_, a_] - m[b_, b_]; q[a_] = m[a_, k] + m[k, a_]; q[b_] = m[b_, k] + m[k, b_]; q[3] = m[b_, a_] - m[a_, b_]
    return q / np.linalg.norm(q)
ID = {n_.get("name"): i for i, n_ in enumerate(nodes)}; held = 0
# each limb as it shows: easing its joints one by one can make the whole turn faster (one joint's flip undid the other's). Then it's put back as keyed.
def limb_of(nm):
    l = nm.lower(); side = next((s for s in (".l", ".r") if l.endswith(s) or s + "." in l), None)
    if not side or any(z in l for z in ("tail", "gun", "socket", "muzzle", "clip")): return None
    return (next((g for g, ks in (("servo", ("servo", "claw", "jaw", "tip", "curl")), ("leg", ("leg", "foot", "toe"))) if any(k in l for k in ks)), "arm"), side)
def fastest(m): m = m[:, :3, :3] / np.linalg.norm(m[:, :3, :3], axis=1, keepdims=True); return np.degrees(np.arccos(np.clip((np.einsum("nij,nij->n", m[1:], m[:-1]) - 1) / 2, -1, 1))).max(initial=0)
undone = 0
for a in j["animations"]:
    limbs = {}
    for c in a["channels"]:
        g = limb_of(nodes[c["target"]["node"]].get("name", "")) if c["target"]["path"] == "rotation" else None
        if g: limbs.setdefault(g, []).append((c["target"]["node"], a["samplers"][c["sampler"]]))
    for g, tr in limbs.items():
        if not any(s["output"] in done for _, s in tr): continue
        t = max((acc(s["input"])[:, 0] for _, s in tr), key=len); ids = [i for i, _ in tr]
        if max(map(fastest, worlds(a, d, ids, t))) <= max(map(fastest, worlds(a, RAW, ids, t))) + 1: continue
        for _, s in tr:
            if s["output"] in done: acc(s["output"])[:] = acc(s["output"], RAW)
        undone += 1; print("  %s %s%s: left as keyed" % (a["name"], *g))
print("limbs left as keyed:", undone)
for a in j["animations"]:
    ch = {(c["target"]["node"], c["target"]["path"]): a["samplers"][c["sampler"]] for c in a["channels"]}
    for prop, hand in PROPS.items():
        if prop not in ID: continue
        g, h = ID[prop], ID[hand]; sr, sp = ch.get((g, "rotation")), ch.get((g, "translation"))
        if sr is None or sp is None: continue
        t = acc(sr["input"])[:, 0]; q, p = acc(sr["output"]), acc(sp["output"])
        away = np.linalg.norm(p - np.array(nodes[g].get("translation", [0, 0, 0])), axis=1) > 1e-3 if len(p) == len(q) else np.zeros(0, bool)
        if len(p) != len(q): assert np.linalg.norm(p - p[0], axis=1).max() < 1e-4, (a["name"], prop, len(p), len(q)); continue
        if not away.any(): continue
        names = [g, h, PARENT[g]]; g0, h0, _ = worlds(a, RAW, names, t); _, h1, c1 = worlds(a, d, names, t)
        local = np.linalg.inv(c1) @ h1 @ np.linalg.inv(h0) @ g0
        for i in np.nonzero(away)[0]: q[i] = quat(local[i, :3, :3]); p[i] = local[i, :3, 3]
        for i in range(1, len(q)):
            if q[i] @ q[i - 1] < 0: q[i] = -q[i]
        held += 1
print("held things put back in his hands:", held)
open(sys.argv[2], "wb").write(d); print("eased", len(done), "tracks")
