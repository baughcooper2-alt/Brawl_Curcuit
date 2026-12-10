# Writes a fighter's moves into the game data, from its animation spec and the report animate.py wrote:
#   python apply.py <spec.py> <report.json> <character.json> <models.json>
# Each move in the spec's MOVES with "data" becomes characters/<id>.json "moves".<move> (every hitbox placed on its hit point
# from the report, unless the box gives "x" / "y"; a move may have no boxes: a throw, a pummel, a shot), and models.json "rigs".<rig>."moves".<move> = [clip, impact], the clip's
# fraction at the first active frame (the game time-warps the clip so that fraction lands on that frame).
# A spec move with "state" (idle, walk, run...) is mapped to those state keys in rigs.<rig>.states instead; a walk / run's
# "cadence" (loops a second at full speed) becomes the profile's stride for it. Moves the spec does not name are left alone.
import sys, json, importlib.util

spec_path, report_path, char_path, models_path = sys.argv[1:5]
# "--allow <clip>,<clip>": clips that fail the deformation check and go in anyway (a known, accepted fault)
ALLOW = set(sys.argv[sys.argv.index("--allow") + 1].split(",")) if "--allow" in sys.argv else set()
s = importlib.util.spec_from_file_location("spec", spec_path)
spec = importlib.util.module_from_spec(s)
import os
sys.path.insert(0, os.path.dirname(os.path.abspath(spec_path)))  # (specs share loco.py)
s.loader.exec_module(spec)
full_report = json.load(open(report_path))
report = full_report["moves"]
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
    if not rep["ok"] and mv["clip"] not in ALLOW:
        sys.exit("%s did not pass the deformation check: fix it before applying" % mv["clip"])
    for key in mv.get("state", []):  # a state clip (idle, walk, ...); a walk / run's stride from its cadence at full speed
        rig["states"][key] = mv["clip"]
        if "travel" in mv and key in SPEED:  # the ground a loop covers, in body heights: the feet keep to the floor
            profile.setdefault("strides", {})[key] = round(mv["travel"] * full_report["units_per_m"] / char["height"], 3)
        elif "cadence" in mv and key in SPEED:
            per_sec = char[SPEED[key]] * 60 / char["height"]  # body heights a second
            profile.setdefault("strides", {})[key] = round(per_sec / mv["cadence"], 3)
    d = mv.get("data")
    if not d: continue
    hits = rep["hits"]
    boxes = []
    for i, b in enumerate(d.get("boxes", [])):
        h = hits[b["hit"]]
        box = dict(DEFAULTS, id=i, x=h["x"], y=h["y"])
        box.update({k: v for k, v in b.items() if k != "hit"})
        boxes.append(dict({k: box[k] for k in ORDER}, **{k: v for k, v in box.items() if k not in ORDER}))  # (and any extra: "trip")
    move = {"kind": d["kind"], "anim": mv["move"]}
    move.update({k: v for k, v in d.items() if k not in ("kind", "boxes")})
    if boxes or "boxes" in d: move["hitboxes"] = boxes
    char["moves"][mv["move"]] = move
    # the clip's strike frame, as the game works it out (FighterView.Timeline): the first hitbox or shot, a throw's release
    # less 3, a pummel's blow, else 30% in; the spec's "impact" (the move's "animAt") overrides it
    starts = [b["start"] for b in boxes] + [e["f"] for e in d.get("events", []) if e.get("t") in ("proj", "aim")]
    if "throw" in d: starts = [d["throw"]["frame"] - 3]
    if "pummel" in d: starts = [d["pummel"]["frame"]]
    first = d.get("animAt", mv.get("impact", min(starts) if starts else int(d["total"] * 0.3)))
    rig["moves"][mv["move"]] = [mv["clip"], round(first / (mv["frames"] - 1), 3)]

# moves that are another move's copy (the spec's ALIASES: DudDud's pivot grab is his standing grab), its clip and all
for alias, src in getattr(spec, "ALIASES", {}).items():
    char["moves"][alias] = json.loads(json.dumps(char["moves"][src]))
    rig["moves"][alias] = list(rig["moves"][src])

# shots and thrown things the moves fire (the spec's PROJECTILES), each with its hitbox filled out like a move's
for pid, pj in getattr(spec, "PROJECTILES", {}).items():
    pj = dict(pj)
    pj["hitbox"] = {k: dict(DEFAULTS, id=0, start=0, end=0, x=0, y=0, **pj["hitbox"])[k] for k in ORDER}
    char.setdefault("projectiles", {})[pid] = pj

# top-level character fields the spec sets (its CHAR: Darwin's "gearMoves", his Gravity Slam's own throws)
for k, v in getattr(spec, "CHAR", {}).items():
    char[k] = v

char["description"] = char["description"].replace(" Moves: to be built in the Move Lab.", "")
for path, data in ((char_path, char), (models_path, models)):
    with open(path, "w", encoding="utf-8", newline="\n") as f:
        f.write(json.dumps(data, indent=2, ensure_ascii=False) + "\n")
print("applied %d moves and %d state clips to %s" % (sum(1 for m in spec.MOVES if m.get("data")),
                                                    sum(1 for m in spec.MOVES if m.get("state")), char["id"]))
