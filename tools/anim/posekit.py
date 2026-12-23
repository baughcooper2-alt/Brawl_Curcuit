# Pose helpers shared by the moveset specs that animate.py bakes (darwin_moveset.py, koko_moveset.py). Metres in the fighter's
# own frame: f forward, u up, l toward his left. The game's rules for a move (kind, timing, damage) stay in characters/<id>.json;
# apply_moveset.py puts the new clips, hit places and rule changes in.
import json, math, os

HERE = os.path.dirname(os.path.abspath(__file__))


def character(id):
    root = os.environ.get("BRAWL_DATA") or os.path.join(HERE, "..", "..", "BrawlCircuit", "Assets", "StreamingAssets", "data")
    return json.load(open(os.path.join(root, "characters", id + ".json"), encoding="utf-8"))


def _m(r):
    p, y, o = (math.radians(v) for v in r)
    cp, sp, cy, sy, co, so = math.cos(p), math.sin(p), math.cos(y), math.sin(y), math.cos(o), math.sin(o)
    return _mul(_mul(((cy, -sy, 0), (sy, cy, 0), (0, 0, 1)), ((1, 0, 0), (0, cp, -sp), (0, sp, cp))), ((co, 0, so), (0, 1, 0), (-so, 0, co)))


def _mul(a, b): return tuple(tuple(sum(a[i][k] * b[k][j] for k in range(3)) for j in range(3)) for i in range(3))


def body(up=0.0, pitch=0, yaw=0, roll=0, chest=(0, 0, 0), head=(0, 0, 0), spine=(0, 0, 0), fwd=0.0, look=None):
    """look (pitch, yaw): the head faces that way in the world, however the body under it is twisted."""
    if look is not None:
        up_to = _mul(_mul(_m((pitch, yaw, roll)), _m(spine)), _m(chest))
        h = _mul(tuple(zip(*up_to)), _m((look[0], look[1], 0)))
        head = tuple(math.degrees(v) for v in (math.asin(max(-1, min(1, h[2][1]))), math.atan2(-h[0][1], h[1][1]), math.atan2(-h[2][0], h[2][2])))
    return {"hips": {"at": (fwd, up, 0), "rot": (pitch, yaw, roll)}, "chest": {"rot": chest}, "head": {"rot": head}, "spine": {"rot": spine}}


def J(*parts, **kw):
    d = {}
    for p in parts: d.update(p)
    d.update({k.replace("_", "."): v for k, v in kw.items()})
    return d


def carried(pose):  # the limbs turn with the body (a flip, a roll, lying down)
    return {n: (dict(v, rel=1) if n[:4] in ("arm.", "leg.") and isinstance(v, dict) else v) for n, v in pose.items()}


def limb(side, elbow, knee):
    """(arm, leg) makers for one side: arm(f, u, l, palm=, fing=, aim=, aup=, pole=, rel=), leg(f, u, l, foot=, pole=, rel=)."""
    def arm(f, u, l, palm=None, fing=None, aim=None, aup=None, pole=elbow, rel=0, hand=(0, 0, 0)):
        d = {"to": (f, u, l), "pole": pole, "hand": hand, "rel": rel}
        for k, v in (("palm", palm), ("fing", fing), ("aim", aim), ("aup", aup)):
            if v is not None: d[k] = v
        return d

    def leg(f, u, l, foot=0, pole=knee, rel=0, yaw=0): return {"to": (f, u, l), "pole": pole, "foot": (foot, yaw, 0), "rel": rel}
    return arm, leg


def maker(char, moves):
    """mv(name, clip, keys, at=, patch=, frames=, ...) adds a move's clip; st(states, clip, frames, keys, ...) a state's."""
    def mv(name, clip, keys, at=None, patch=None, frames=None, kind=None, **kw):
        old = char["moves"].get(name, {})
        patch = dict(patch or {})
        total = patch.get("total", old.get("total"))
        hits, places = [], []
        for a in at or []:
            if a[0] == "xy": places.append([a[1], a[2]])
            else: places.append(len(hits)); hits.append({"frame": a[0], "bone": a[1], "t": a[2] if len(a) > 2 else 1.0})
        m = dict({"move": name, "clip": clip, "frames": frames or total + 1, "keys": keys, "hits": hits, "places": places, "patch": patch,
                  "data": {"kind": kind or old.get("kind", "special"), "helpless": patch.get("helpless", old.get("helpless"))}}, **kw)
        moves.append(m)
        return m

    def st(states, clip, frames, keys, **kw):
        states = [states] if isinstance(states, str) else states
        moves.append(dict({"move": states[0], "state": states, "clip": clip, "frames": frames, "keys": keys}, **kw))
    return mv, st


def somersault(name, states, clip, frames, s, stance, ball, land, path, tuck, contact=True, trail=None):
    """A roll that is one: his whole body goes once round (s 1 forward, -1 back). path: {degrees: hips' lift}."""
    f = frames - 1
    if s < 0: path = {360 - d: h for d, h in path.items()}
    up = dict(sorted((d, h) for d, h in path.items() if 60 < d < 320))
    keys = [(0, stance), (max(3, int(f * 0.16)), dict(ball, **body(tuck[0], tuck[1] if s > 0 else -16, **tuck[2])), "out")]
    keys += [(int(f * (0.16 + 0.60 * (d - 30) / 340)), {"hips": {"at": (0, up[d], 0), "rot": (s * d, 0, 0)}}, "linear") for d in up]
    keys += [(int(f * 0.78), dict(land, hips={"at": land["hips"]["at"], "rot": (s * 360 + land["hips"]["rot"][0], land["hips"]["rot"][1], 0)}), "linear"),
             (f, dict(stance, hips={"at": stance["hips"]["at"], "rot": (s * 360 + stance["hips"]["rot"][0], stance["hips"]["rot"][1], 0)}), "out")]
    return {"move": name, "state": states, "clip": clip, "frames": frames, "from_stance": False, "recover": False, "smooth": False, "contact": contact, "keys": keys}


def finish(moves, stance, air, keep=()):
    """Every move starts and ends on one of his own poses, whatever its kind (a grab, a throw, a cutscene)."""
    for m in moves:
        if "state" in m or not m["keys"]: continue
        kind, last, home = m["data"]["kind"] if "data" in m else "", m["frames"] - 1, air if m.get("air") else stance
        auto = kind in ("ground", "air") or (kind == "special" and not m["move"].startswith("breaker"))
        if m["keys"][0][0] > 0 and (not auto or m.get("recover") is False): m["keys"].insert(0, (0, home))
        if m["keys"][-1][0] < last and m.get("recover") is False: m["keys"].append((last, {}))
        elif m["keys"][-1][0] < last and not auto: m["keys"].append((last, m["keys"][-1][1] if m["move"] in keep else home, "inout"))
