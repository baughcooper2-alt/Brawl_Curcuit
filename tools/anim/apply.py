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

# The spec's own lengths (box radii, a box's own x / y, events', holds', reflectors' and throws' points, shots' sizes)
# were written for a fighter DESIGN_HEIGHT tall; the hit points come from the bake at HEIGHT. Grown or shrunk since
# (scale_fighter.py), they're scaled by HEIGHT / DESIGN_HEIGHT so they keep to the body.
K = spec.HEIGHT / getattr(spec, "DESIGN_HEIGHT", spec.HEIGHT)


def _sc(o, keys):
    if isinstance(o, dict):
        for k in keys:
            if isinstance(o.get(k), (int, float)) and not isinstance(o.get(k), bool): o[k] = round(o[k] * K, 3)


FIT_Y = getattr(spec, "FIT_Y", None)  # (a fighter whose build changed, not only his size: heights by where they are on him)


def fit_y(y):
    if y <= 0: return round(y * K, 3)
    for (a, b), (c, e) in zip(FIT_Y, FIT_Y[1:]):
        if y <= c: return round(b + (e - b) * (y - a) / (c - a), 3)
    return round(FIT_Y[-1][1] + (y - FIT_Y[-1][0]) * K, 3)


def fitted(d):
    """scaled, for a fighter with FIT_Y. The screen-wide boxes and effects of his supers keep their size; speeds are left alone."""
    def point(o, x="x", y="y"):
        if not isinstance(o, dict): return
        if isinstance(o.get(x), (int, float)): o[x] = round(o[x] * K, 3)
        if isinstance(o.get(y), (int, float)): o[y] = fit_y(o[y])
    for b in d.get("boxes", []):
        if b.get("r", 0) >= 12: continue
        point(b)
        _sc(b, ("r",))
    for e in d.get("events", []):
        if e.get("t") not in ("fx", "proj", "aim"): continue
        point(e)
        if e["t"] == "fx" and e.get("v", 0) < 20: _sc(e, ("v",))
    for h in (d["hold"] if isinstance(d.get("hold"), list) else [d.get("hold")]): point(h)
    point(d.get("reflect"))
    _sc(d.get("reflect"), ("r",))
    point(d.get("throw"), "releaseX", "releaseY")
    return d


def scaled(d):
    d = json.loads(json.dumps(d))
    if FIT_Y: return fitted(d)
    if K == 1: return d
    for b in d.get("boxes", []): _sc(b, ("r", "x", "y"))
    for e in d.get("events", []): _sc(e, ("x", "y"))
    for h in (d["hold"] if isinstance(d.get("hold"), list) else [d.get("hold")]): _sc(h, ("x", "y"))
    _sc(d.get("reflect"), ("x", "y", "r"))
    _sc(d.get("throw"), ("releaseX", "releaseY"))
    return d


DEFAULTS = {"fkb": 0, "hitlag": 1, "sdi": 1, "shieldDmg": 0, "group": 0, "rehit": 0, "type": "hit"}
ORDER = ("id", "start", "end", "x", "y", "r", "dmg", "angle", "bkb", "kbg", "fkb", "hitlag", "sdi", "shieldDmg", "group",
         "rehit", "type")

profile = models["profiles"][char["model"]["profile"]]
rig.setdefault("states", {})
SPEED = {"walk": "walkSpeed", "run": "runSpeed", "dash": "initialDash"}
# DATA_MOVES: moves with no clip of their own that play another move's ("like": the amplified specials, a break): their
# boxes sit on that move's hit points ("hit" indexes them) unless they give "x" / "y".
LIKE = {}
for mv in getattr(spec, "DATA_MOVES", []):
    LIKE[mv["move"]] = mv["like"]
for mv in spec.MOVES + getattr(spec, "DATA_MOVES", []):
    like = mv.get("like")
    rep = report[like or mv["move"]]
    if like: mv = dict(mv, clip=next(m["clip"] for m in spec.MOVES if m["move"] == like), frames=next(m["frames"] for m in spec.MOVES if m["move"] == like))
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
    d = scaled(d)
    hits = rep["hits"]
    boxes = []
    for i, b in enumerate(d.get("boxes", [])):
        h = hits[b["hit"]] if b.get("hit") is not None and b["hit"] < len(hits) else {"x": 0, "y": 0}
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
    if like and like in rig["moves"]:
        rig["moves"][mv["move"]] = list(rig["moves"][like])  # (the clip timed as the move it plays)
        continue
    rig["moves"][mv["move"]] = [mv["clip"], round(first / (mv["frames"] - 1), 3)]

# moves that are another move's copy (the spec's ALIASES: DudDud's pivot grab is his standing grab), its clip and all
for alias, src in getattr(spec, "ALIASES", {}).items():
    char["moves"][alias] = json.loads(json.dumps(char["moves"][src]))
    rig["moves"][alias] = list(rig["moves"][src])

# shots and thrown things the moves fire (the spec's PROJECTILES), each with its hitbox filled out like a move's
for pid, pj in getattr(spec, "PROJECTILES", {}).items():
    pj = json.loads(json.dumps(pj))
    _sc(pj, ("r",))
    _sc(pj["hitbox"], ("r", "x", "y"))
    full = dict(DEFAULTS, id=0, start=0, end=0, x=0, y=0, **pj["hitbox"])
    pj["hitbox"] = dict({k: full[k] for k in ORDER}, **{k: v for k, v in full.items() if k not in ORDER})  # (and any extra: "stun")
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
