# Writes a fighter's moves into the game data, from its animation spec and the report animate.py wrote:
#   python apply.py <spec.py> <report.json> <character.json> <models.json>
# Each move in the spec's MOVES with "data" becomes characters/<id>.json "moves".<move> (every hitbox placed on its hit point
# from the report, unless the box gives "x" / "y"), and models.json "rigs".<rig>."moves".<move> = [clip, impact], the clip's
# fraction at the first active frame (the game time-warps the clip so that fraction lands on that frame).
# A spec move with "state" (idle, walk, run...) is mapped to those state keys in rigs.<rig>.states instead; a walk / run's
# "cadence" (loops a second at full speed) becomes the profile's stride for it. Moves the spec does not name are left alone.
import sys, json, importlib.util

spec_path, report_path, char_path, models_path = sys.argv[1:5]
s = importlib.util.spec_from_file_location("spec", spec_path)
spec = importlib.util.module_from_spec(s)
import os
sys.path.insert(0, os.path.dirname(os.path.abspath(spec_path)))  # (specs share loco.py)
s.loader.exec_module(spec)
report = json.load(open(report_path))["moves"]
char = json.load(open(char_path, encoding="utf-8"))
models = json.load(open(models_path, encoding="utf-8"))
rig = models["rigs"][models["profiles"][char["model"]["profile"]]["rig"]]
rig.setdefault("moves", {})

DEFAULTS = {"fkb": 0, "hitlag": 1, "sdi": 1, "shieldDmg": 0, "group": 0, "rehit": 0, "type": "hit"}
ORDER = ("id", "start", "end", "x", "y", "r", "dmg", "angle", "bkb", "kbg", "fkb", "hitlag", "sdi", "shieldDmg", "group",
         "rehit", "type")

profile = models["profiles"][char["model"]["profile"]]
rig.setdefault("states", {})
SPEED = {"walk": "walkSpeed", "run": "runSpeed", "dash": "initialDash"}
for mv in spec.MOVES:
    rep = report[mv["move"]]
    if not rep["ok"]:
        sys.exit("%s did not pass the deformation check: fix it before applying" % mv["clip"])
    for key in mv.get("state", []):  # a state clip (idle, walk, ...); a walk / run's stride from its cadence at full speed
        rig["states"][key] = mv["clip"]
        if "cadence" in mv and key in SPEED:
            per_sec = char[SPEED[key]] * 60 / char["height"]  # body heights a second
            profile.setdefault("strides", {})[key] = round(per_sec / mv["cadence"], 3)
    d = mv.get("data")
    if not d: continue
    hits = rep["hits"]
    boxes = []
    for i, b in enumerate(d["boxes"]):
        h = hits[b["hit"]]
        box = dict(DEFAULTS, id=i, x=h["x"], y=h["y"])
        box.update({k: v for k, v in b.items() if k != "hit"})
        boxes.append({k: box[k] for k in ORDER})
    move = {"kind": d["kind"], "anim": mv["move"]}
    move.update({k: v for k, v in d.items() if k not in ("kind", "boxes")})
    move["hitboxes"] = boxes
    char["moves"][mv["move"]] = move
    first = min(b["start"] for b in boxes)
    rig["moves"][mv["move"]] = [mv["clip"], round(first / (mv["frames"] - 1), 3)]

char["description"] = char["description"].replace(" Moves: to be built in the Move Lab.", "")
for path, data in ((char_path, char), (models_path, models)):
    with open(path, "w", encoding="utf-8", newline="\n") as f:
        f.write(json.dumps(data, indent=2, ensure_ascii=False) + "\n")
print("applied %d moves and %d state clips to %s" % (sum(1 for m in spec.MOVES if m.get("data")),
                                                    sum(1 for m in spec.MOVES if m.get("state")), char["id"]))
