# new_clips.py <live.glb> <out.glb> <clips prefix> <baked parts...>: throws out every clip in the live model and puts in the baked ones
# (add_clips.py: matched by bone name), then drops the data nothing uses any more. Mesh, weights, colours stay byte for byte.
import json, os, struct, subprocess, sys, tempfile
def load(p):
    d = open(p, "rb").read(); n = struct.unpack("<I", d[12:16])[0]; return json.loads(d[20:20 + n]), d[28 + n:]
def save(p, j, b):
    js = json.dumps(j, separators=(",", ":")).encode(); js += b" " * (-len(js) % 4); b += b"\0" * (-len(b) % 4)
    open(p, "wb").write(struct.pack("<III", 0x46546C67, 2, 28 + len(js) + len(b)) + struct.pack("<II", len(js), 0x4E4F534A) + js + struct.pack("<II", len(b), 0x004E4942) + b)
def prune(j, b):
    used = set()
    for m in j["meshes"]:
        for p in m["primitives"]:
            used |= set(p["attributes"].values()) | ({p["indices"]} if "indices" in p else set())
            for t in p.get("targets", []): used |= set(t.values())
    used |= {s["inverseBindMatrices"] for s in j.get("skins", []) if "inverseBindMatrices" in s}
    for a in j.get("animations", []):
        for s in a["samplers"]: used |= {s["input"], s["output"]}
    am = {o: n for n, o in enumerate(sorted(used))}; accs = [j["accessors"][o] for o in sorted(used)]
    vu = {a["bufferView"] for a in accs if "bufferView" in a} | {i["bufferView"] for i in j.get("images", []) if "bufferView" in i}
    for a in accs:
        if "sparse" in a: vu |= {a["sparse"]["indices"]["bufferView"], a["sparse"]["values"]["bufferView"]}
    vm, views, blob = {}, [], bytearray()
    for o in sorted(vu):
        v = dict(j["bufferViews"][o]); s = v.get("byteOffset", 0); blob += b"\0" * (-len(blob) % 8); v["byteOffset"] = len(blob); blob += b[s:s + v["byteLength"]]; vm[o] = len(views); views.append(v)
    for a in accs:
        if "bufferView" in a: a["bufferView"] = vm[a["bufferView"]]
        if "sparse" in a:
            for k in ("indices", "values"): a["sparse"][k]["bufferView"] = vm[a["sparse"][k]["bufferView"]]
    for i in j.get("images", []):
        if "bufferView" in i: i["bufferView"] = vm[i["bufferView"]]
    for m in j["meshes"]:
        for p in m["primitives"]:
            p["attributes"] = {k: am[v] for k, v in p["attributes"].items()}
            if "indices" in p: p["indices"] = am[p["indices"]]
            if "targets" in p: p["targets"] = [{k: am[v] for k, v in t.items()} for t in p["targets"]]
    for s in j.get("skins", []):
        if "inverseBindMatrices" in s: s["inverseBindMatrices"] = am[s["inverseBindMatrices"]]
    for a in j.get("animations", []):
        for s in a["samplers"]: s["input"], s["output"] = am[s["input"]], am[s["output"]]
    j["accessors"], j["bufferViews"], j["buffers"] = accs, views, [{"byteLength": len(blob) + (-len(blob) % 4)}]
    return j, bytes(blob)
live, out, prefix, parts = sys.argv[1], sys.argv[2], sys.argv[3], sys.argv[4:]
tool = os.path.join(os.environ.get("RIGFIX", os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "rigfix")), "add_clips.py")
j, b = load(live); print("clips out:", len(j["animations"])); j["animations"] = []
tmp = tempfile.mkdtemp(); cur = tmp + "/0.glb"; j, b = prune(j, b); save(cur, j, b); have = set()
for i, p in enumerate(parts):
    names = [a["name"] for a in load(p)[0]["animations"] if a["name"].startswith(prefix) and a["name"] not in have]
    have |= set(names); nxt = "%s/%d.glb" % (tmp, i + 1)
    r = subprocess.run([sys.executable, tool, cur, p, nxt] + names, capture_output=True, text=True); print(r.stdout.strip().replace("\n", " | "), r.stderr[-400:]); r.check_returncode()
    os.remove(cur); cur = nxt
j, b = prune(*load(cur)); save(out, j, b); os.remove(cur); os.rmdir(tmp)
print("clips in:", len(j["animations"]), "size", os.path.getsize(out))
