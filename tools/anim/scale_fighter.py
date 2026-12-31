# Make a fighter bigger or smaller: every length in its character data scaled by the same factor, so its hits still land
# where its model swings (the view fits the model to "height").
#
#   python -I scale_fighter.py <character.json> <new height>
#
# Only for a fighter whose file is edited by hand (Darwin). The ones written by tools/fighters/<name>/moves.py are drawn up at their
# first size and grown by its SIZE as the file is written (grow, below): change SIZE there, or the next run undoes it.
#
# Scaled: height, ecb, hurtboxes, ledgeHang, holdAt, shieldY / shieldR, every move's hitboxes (x, y, r), the places its events happen,
# its hold's x / y, a reflector's box, a command grab's, its own hurtboxes, a throw's release point, how close a pull stops, the
# projectiles' sizes and hitboxes, and where a kit's own shots leave the body (KIT). Not scaled: speeds (the vel, velMul, boost and
# accel events' x / y are speeds), jumps, gravity, damage, knockback, frames, how far a shot or a chain goes (the fighter moves through
# the world as before, only their body is bigger).
# Afterwards set the spec's HEIGHT (tools/anim/<fighter>.py) to match, so the next bake places hits the same way.
import json, re, sys

SPEEDS = {"vel", "velMul", "boost", "accel", "stickVel"}
KIT = [("morana", "fume", ("x", "y", "airX", "airY")), ("morana", "final", ("up", "least")), ("cairn", "turret", ("out", "up")),
       ("anchor", "back", ("r",)), ("anchor", "riposte", ("r",))]


def _scale(c, k):
    def sc(o, keys):
        for key in keys:
            if isinstance(o, dict) and isinstance(o.get(key), (int, float)) and not isinstance(o.get(key), bool):
                o[key] = round(o[key] * k, 3)

    def boxes(l):
        for hb in l or []:
            sc(hb, ("x1", "y1", "x2", "y2", "r"))

    sc(c, ("height", "shieldY", "shieldR"))
    sc(c["ecb"], ("w", "h"))
    boxes(c["hurtboxes"])
    sc(c["ledgeHang"], ("x", "y"))
    sc(c.get("holdAt"), ("x", "y"))
    sc(c.get("ward"), ("h",))
    sc(c.get("boots"), ("loop",))  # (how far one round of his walk goes)
    for part, sub, keys in KIT:
        sc((c.get(part) or {}).get(sub), keys)
    for m in c["moves"].values():
        for hb in m.get("hitboxes", []):
            sc(hb, ("x", "y", "r"))
        for e in m.get("events", []):
            if e["t"] not in SPEEDS:
                sc(e, ("x", "y"))
        hold = m.get("hold")
        for h in hold if isinstance(hold, list) else [hold]:
            sc(h, ("x", "y"))
        sc(m.get("reflect"), ("x", "y", "r"))
        sc((m.get("commandGrab") or {}).get("hit"), ("x", "y", "r"))
        boxes((m.get("hurt") or {}).get("boxes"))
        sc(m.get("throw"), ("releaseX", "releaseY"))
        sc(m.get("pull"), ("stop",))
        sc(m, ("pullStop",))
    for p in (c.get("projectiles") or {}).values():
        sc(p, ("r", "explode", "taut"))
        sc(p.get("hitbox"), ("x", "y", "r"))
    return c


def grow(c, k):
    """The character's data at k times its size."""
    return _scale(json.loads(json.dumps(c)), k)  # (a plain copy: a list two moves share is then two lists, each grown once)


def rewrite(text, k):
    """The same on a file's text, touching nothing but the numbers that change."""
    n = [0]

    def tag(base):
        def read(s):
            v = type("N", (base,), {})(s)
            v.at = n[0]
            n[0] += 1
            return v
        return read

    was = json.loads(text, parse_float=tag(float), parse_int=tag(int))
    now, new = grow(was, k), {}

    def compare(a, b):
        if isinstance(a, dict):
            for key in a:
                compare(a[key], b[key])
        elif isinstance(a, list):
            for x, y in zip(a, b):
                compare(x, y)
        elif hasattr(a, "at") and a != b:
            new[a.at] = b

    compare(was, now)
    i = [-1]

    def put(m):
        if m.group(0)[0] == '"':
            return m.group(0)
        i[0] += 1
        return repr(float(new[i[0]])) if i[0] in new else m.group(0)

    return re.sub(r'"(?:[^"\\]|\\.)*"|-?\d+(?:\.\d+)?(?:[eE][-+]?\d+)?', put, text)


if __name__ == "__main__":
    path, new_h = sys.argv[1], float(sys.argv[2])
    text = open(path, encoding="utf-8", newline="").read()
    k = new_h / json.loads(text)["height"]
    open(path, "w", encoding="utf-8", newline="").write(rewrite(text, k))
    print("scaled by", round(k, 4))
