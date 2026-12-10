# Make a fighter bigger or smaller: every length in its character data scaled by the same factor, so its hits still land
# where its model swings (the view fits the model to "height").
#
#   python -I scale_fighter.py <character.json> <new height>
#
# Scaled: height, ecb, hurtboxes, ledgeHang, shieldY / shieldR, every move's hitboxes (x, y, r), its events' and hold's
# x / y, a reflector's box, a throw's release point, and the projectiles' sizes and hitboxes. Not scaled: speeds, jumps,
# gravity, damage, knockback, frames (the fighter moves through the world as before, only their body is bigger).
# Afterwards set the spec's HEIGHT (tools/anim/<fighter>.py) to match, so the next bake places hits the same way.
import json, sys

path, new_h = sys.argv[1], float(sys.argv[2])
c = json.load(open(path, encoding="utf-8"))
k = new_h / c["height"]


def sc(o, keys):
    for key in keys:
        if isinstance(o, dict) and isinstance(o.get(key), (int, float)) and not isinstance(o.get(key), bool):
            o[key] = round(o[key] * k, 3)


c["height"] = int(new_h) if new_h.is_integer() else new_h
sc(c["ecb"], ("w", "h"))
for hb in c["hurtboxes"]:
    sc(hb, ("x1", "y1", "x2", "y2", "r"))
sc(c["ledgeHang"], ("x", "y"))
sc(c, ("shieldY", "shieldR"))


def move(m):
    for hb in m.get("hitboxes", []):
        sc(hb, ("x", "y", "r"))
    for e in m.get("events", []):
        sc(e, ("x", "y"))
    if isinstance(m.get("hold"), dict):
        sc(m["hold"], ("x", "y"))
    elif isinstance(m.get("hold"), list):
        for h in m["hold"]:
            sc(h, ("x", "y"))
    sc(m.get("reflect"), ("x", "y", "r"))
    sc(m.get("throw"), ("releaseX", "releaseY"))


for m in c["moves"].values():
    move(m)
for p in (c.get("projectiles") or {}).values():
    sc(p, ("r",))
    sc(p.get("hitbox"), ("x", "y", "r"))
open(path, "w", encoding="utf-8").write(json.dumps(c, indent=2, ensure_ascii=False) + "\n")
print("scaled by", round(k, 4))
