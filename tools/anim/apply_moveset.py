# apply_moveset.py <darwin|duddud> <spec.py> <reports glob> <data dir> <out dir>: a whole new set of clips into the game data.
# The spec's MOVES (each with a clip; "state" ones too) become models.json rigs.<rig> states / moves, every hitbox goes where the
# limb that hits really is on its frame ("at", measured by the bake), and a move's "patch" changes its rules ("+events": added).
# SAME: moves that share another's clip. Everything else in the two files is left as it is. Prints every hitbox it moves.
import glob, importlib.util, json, os, sys
who, spec_path, reports, data, out = sys.argv[1:6]
sys.path.insert(0, os.path.dirname(os.path.abspath(spec_path)))
s = importlib.util.spec_from_file_location("spec", spec_path); spec = importlib.util.module_from_spec(s); s.loader.exec_module(spec)
rep, units = {}, 0
for p in glob.glob(reports):
    j = json.load(open(p)); rep.update(j["moves"]); units = j["units_per_m"]
def load(p): t = open(p, encoding="utf8", newline="").read(); return json.loads(t), "\r\n" in t, t.endswith("\n")
def save(p, d, crlf, nl):
    t = json.dumps(d, indent=2, ensure_ascii=False) + ("\n" if nl else "")
    open(p, "w", encoding="utf8", newline="").write(t.replace("\n", "\r\n") if crlf else t)
cp, mp = data + "/characters/" + who + ".json", data + "/models.json"
char, *cf = load(cp); models, *mf = load(mp)
prof = models["profiles"][char["model"]["profile"]]; rig = models["rigs"][prof["rig"]]

def first(m, then=None):  # FighterView.Timeline / ThenSel
    if then is not None:
        st = [h["start"] for h in m["hitboxes"] if h["start"] >= then]
        return min(st) if st else then + (m["total"] - then) // 3
    if m.get("animAt", -1) >= 0: return m["animAt"]
    st = min([h["start"] for h in m.get("hitboxes", [])] or [9999])
    if m.get("throw"): st = m["throw"]["frame"] - 3
    if m.get("pummel"): st = m["pummel"]["frame"]
    st = min([st] + [e["f"] for e in m.get("events", []) if e["t"] in ("proj", "aim")] + ([m["counter"]["from"]] if m.get("counter") else []))
    return st if st < 9999 else int(m["total"] * 0.3)
bad = [m["clip"] for m in spec.MOVES if m["move"] in rep and not rep[m["move"]]["ok"]]
assert not bad, bad
clips = {}
for mv in spec.MOVES:
    r = rep.get(mv["move"])
    if r is None: print("not baked:", mv["move"]); continue
    for key in mv.get("state", []):
        rig["states"][key] = mv["clip"]
        if "travel" in mv and key.split(":")[-1] in ("walk", "walkSlow", "run", "dash"): prof["strides"][key] = round(mv["travel"] * units / char["height"], 3)
    if "state" in mv: continue
    clips[mv["move"]] = mv
    m = char["moves"].get(mv["move"])
    if m is None: continue
    patch = dict(mv.get("patch") or {}); more = patch.pop("+events", [])
    m.update(patch)
    if more: m["events"] = m.get("events", []) + [e for e in more if e not in m.get("events", [])]
    for box, at in zip(m.get("hitboxes", []), mv.get("places", [])):
        if box is None: continue
        x, y = at if isinstance(at, list) else (r["hits"][at]["x"], r["hits"][at]["y"])
        if who == "darwin" and mv["move"] == "dashAttack": x = box["x"]  # (his chest's front, not the bone inside it)
        print("%-15s box %d f%-3d (%5.1f,%5.1f) -> (%5.1f,%5.1f) r%.1f" % (mv["move"], box["id"], box["start"], box["x"], box["y"], x, y, box["r"]))
        box["x"], box["y"] = x, y
if who == "darwin":
    char["moves"]["pivotGrab"]["anim"] = "pivotGrab"
    char["cortex"].update(mult=1.3, stun=1); char["gauntlets"]["mult"] = 1.35
for key, mv in clips.items():
    name = key.split(":")[-1]  # ("hands:jab1": the same move done in another stance, FighterView.Recon.cs; its rules are the plain one's)
    owner = next((m for m in char["moves"].values() if (m.get("animThen") or {}).get("anim") == name), None)
    users = [(n, m) for n, m in char["moves"].items() if (m.get("anim") or n) == name]
    span = mv["frames"] - 1
    if owner: st = first(owner, owner["animThen"]["from"]) - owner["animThen"]["from"]; want = owner["total"] - owner["animThen"]["from"]
    elif users:
        m = next((m for n, m in users if n == name), users[0][1]); st = first(m); want = (m.get("animThen") or {}).get("from") or m["total"]
        
    else: st, want = -1, span
    if abs(want - span) > 1: print("  length", key, "clip", span, "move", want)
    if key == "lair": continue
    rig["moves"][key] = [mv["clip"], round(st / span, 4) if st >= 0 else 0.3]
for name, src in spec.SAME.items():
    if name in rig["moves"]:
        m = char["moves"].get(name); st = first(m) if m else None
        rig["moves"][name] = [clips[src]["clip"], rig["moves"][src][1]]
        for stance in {k.split(":")[0] for k in clips if ":" in k}:  # (in the other stance: that stance's clip of it, or the "...H" move he does there instead)
            other = next((k for k in (stance + ":" + src, src + "H") if k in clips), None)
            if other: rig["moves"][stance + ":" + name] = [clips[other]["clip"], rig["moves"][other][1]]
now = {m["clip"] for m in spec.MOVES}
print("still on an old clip:", {k: v for k, v in rig["states"].items() if v not in now}, {k: v for k, v in rig["moves"].items() if v[0] not in now})
os.makedirs(out + "/characters", exist_ok=True)
save(out + "/characters/" + who + ".json", char, *cf); save(out + "/models.json", models, *mf)
print("clips", len(now))
