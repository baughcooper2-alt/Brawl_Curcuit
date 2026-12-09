"""DudDud's Circuit Breaker, "Monkey Business": its cutscene (data/breakers.json, played by Runtime/View/BreakerScene.cs) and
the breaker entry on his character (data/characters/duddud.json).

In the match: his claws lunge and grab (move "breaker"), haul the one caught overhead and fling them up ("breakerThrow":
slow motion, then the cutscene, then the launch). The cutscene: they drop through the canopy into a jungle clearing, DudDud
lands in front of them and throws both claws up, monkeys pour out of the trees and pile on, then he walks through the crowd
and finishes it with one pistol shot: a cartoon flash and stars, and they're blown head over heels. No blood, no wound.

The monkeys are smaller copies of DudDud for now (there's no plain monkey model): swap the actors' "char" when there is one.
Times in seconds, lengths in DudDud's heights. Run: python duddud_breaker.py (from tools/anim).
"""
import json, math, os

ROOT = os.path.join(os.path.dirname(__file__), "..", "..", "BrawlCircuit", "Assets", "StreamingAssets", "data")
SCENE = "duddud_jungle"
END = 8.8
FPS = 60

DUD, VIC = 0, 1                    # actor 0: DudDud; 1: the one caught
MONKEYS = list(range(2, 8))        # six monkeys
MONKEY_SIZE = 0.62


def yaw_to(x, z, tx=0.0, tz=0.0):
    """The yaw that faces (tx, tz) from (x, z): 0 faces screen right (+x), 90 the camera (-z)."""
    return round(math.degrees(math.atan2(-(tz - z), tx - x)), 1)


path, clips, events, emitters, camera = [], [], [], [], []


def key(t, actor, **v):
    path.append(dict(t=t, actor=actor, **v))


def clip(t, actor, **v):
    clips.append(dict(t=t, actor=actor, **v))


def ev(t, actor, **v):
    events.append(dict(t=t, actor=actor, **v))


def shot(t, x, y, z, tx, ty, tz=0.0, fov=40, cut=False):
    """A camera key; cut: a hard cut (the shot before held until a hair before)."""
    if cut and camera:
        camera.append(dict(camera[-1], t=round(t - 0.01, 3)))
    camera.append(dict(t=t, x=x, y=y, z=z, tx=tx, ty=ty, tz=tz, fov=fov))


# --- the one caught: drops through the canopy, lands flat, takes the beating, gets up dizzy, gets shot ----------------
# (laid flat by tilting the whole body, whoever they are: not every fighter has lying clips. Facing DudDud (yaw 180),
# tilt -90 is flat on their back, head away from him, their middle about half a height past their feet: the pile's there)
key(0.0, VIC, x=0, y=7.5, z=0, yaw=180, tilt=-30)
key(1.05, VIC, tilt=-60)
key(1.2, VIC, x=0, y=0, tilt=-90, ease="in")
clip(0.0, VIC, state="fall")
ev(1.2, VIC, fx="dustCloud", size=1.6)
ev(1.2, VIC, fx="dust", size=1.4)
ev(1.2, VIC, shake=0.6, dur=0.3)
key(5.7, VIC, tilt=-90)
key(6.1, VIC, tilt=0, ease="out")
clip(6.1, VIC, state="idle", fade=4)
for i, t in enumerate([6.2, 6.45, 6.7, 6.95, 7.2]):     # wobbling on their feet
    key(t, VIC, bank=8 if i % 2 == 0 else -8)
key(7.3, VIC, bank=0)
emitters.append(dict(**{"from": 6.15, "to": 7.35}, fx="stars", actor=VIC, at=[0, 1.05, 0], rate=3, size=0.7))
# the shot: blown back head over heels, a bounce, flat out
SHOT_T = 7.37
key(SHOT_T, VIC, x=0, y=0, tilt=0)
key(SHOT_T + 0.35, VIC, x=1.6, y=1.0, tilt=-180, ease="out")
key(SHOT_T + 0.75, VIC, x=2.8, y=0, tilt=-270, ease="in")       # (flat on their face)
key(SHOT_T + 0.95, VIC, x=3.2, y=0.25, tilt=-245, ease="out")
key(SHOT_T + 1.15, VIC, x=3.4, y=0, tilt=-270, ease="in")
clip(SHOT_T, VIC, state="fall", fade=2)
ev(SHOT_T + 0.75, VIC, fx="dust", size=1.2)
ev(SHOT_T + 1.15, VIC, fx="dustCloud", size=1.0)

# --- DudDud: lands in front of them, claws up (the call), then walks through the crowd and shoots ----------------------
key(0.0, DUD, x=-2.4, y=4.5, z=0, yaw=0)
key(1.35, DUD, x=-2.4, y=4.5)
key(1.7, DUD, x=-2.4, y=0, ease="in")
clip(0.0, DUD, state="air")
clip(1.7, DUD, state="land", once=True, fade=2)
clip(1.95, DUD, state="idle")
clip(2.05, DUD, clip="DudDud_BreakerCall")
ev(1.7, DUD, fx="dust", size=1.2)
ev(2.25, DUD, fx="ring", at=[0, 1.2, 0], color="#ffd84a", size=2)
clip(3.4, DUD, state="idle", fade=10)
key(5.8, DUD, x=-2.4)
clip(5.8, DUD, state="walk")
key(6.95, DUD, x=-0.75, ease="linear")
clip(6.95, DUD, clip="DudDud_BreakerShot", fade=4)
ev(SHOT_T, DUD, fx="flash", bone="hand.r", at=[0.12, 0.02, 0], color="#fff4c0", size=1.4)
ev(SHOT_T, VIC, fx="burst", at=[0, 0.95, 0], color="#ffd84a", size=1.3)
ev(SHOT_T, VIC, fx="stars", at=[0, 0.95, 0], count=10)
ev(SHOT_T, DUD, shake=0.8, dur=0.35)
clip(8.0, DUD, state="idle", fade=12)
key(8.1, DUD, x=-0.75)
mainOff = [[0, 1.35]]

# --- the monkeys: out of the trees, a leap onto the pile, the beating, a ring round them, hopping as it lands ----------
starts = [(-4.6, 2.8, 2.6), (4.4, 3.2, 3.0), (5.2, 0, -0.6), (-5.0, 0, 0.8), (2.2, 3.6, 4.6), (-1.4, 3.0, 5.0)]
piles = [(0.05, 0.15, 0.35), (1.0, 0.1, 0.3), (1.05, 0, -0.35), (0.0, 0, -0.3), (0.6, 0.35, 0.45), (0.45, 0.3, -0.05)]
rings = [(-1.25, 0, 1.15), (1.4, 0, 1.0), (1.75, 0, -0.5), (-1.25, 0, -1.15), (0.4, 0, 1.75), (0.9, 0, -1.5)]
beat = ["DudDud_Jab1", "DudDud_Jab2", "DudDud_UTilt", "DudDud_Jab1", "DudDud_DAir", "DudDud_Jab2"]
for n, m in enumerate(MONKEYS):
    sx, sy, sz = starts[n]
    px, py, pz = piles[n]
    rx, ry, rz = rings[n]
    t0 = 2.55 + n * 0.08          # pouring out one after another
    land = t0 + 0.6
    key(0.0, m, x=sx, y=sy, z=sz, yaw=yaw_to(sx, sz), sx=MONKEY_SIZE, sy=MONKEY_SIZE)
    key(t0, m, x=sx, y=sy, z=sz)
    key(t0 + 0.3, m, x=(sx + px) / 2, y=max(sy, py) + 1.4, z=(sz + pz) / 2, ease="out")
    key(land, m, x=px, y=py, z=pz, yaw=yaw_to(px, pz), ease="in")
    clip(0.0, m, state="idle")
    clip(t0 - 0.12, m, state="jumpSquat", once=True, fade=2)
    clip(t0, m, state="air", fade=2)
    clip(land, m, clip=beat[n], loop=True, speed=1.5, fade=3)
    # bouncing on the pile as they pound away
    for k in range(5):
        tb = land + 0.25 + k * 0.42
        key(tb, m, y=py + 0.18)
        key(tb + 0.2, m, y=py, ease="in")
    # off the pile into a ring, leaving DudDud an aisle
    t1 = 5.55 + n * 0.04
    key(t1, m, x=px, y=py, z=pz)
    key(t1 + 0.18, m, x=(px + rx) / 2, y=0.7, z=(pz + rz) / 2, ease="out")
    key(t1 + 0.38, m, x=rx, y=0, z=rz, yaw=yaw_to(rx, rz), ease="in")
    clip(t1, m, state="air", fade=3)
    clip(t1 + 0.38, m, state="land", once=True, fade=2)
    clip(t1 + 0.6, m, state="idle")
    # the shot lands: hopping and cheering
    for k in range(3):
        tc = SHOT_T + 0.2 + n * 0.05 + k * 0.38
        key(tc, m, y=0)
        key(tc + 0.17, m, y=0.4, ease="out")
        key(tc + 0.34, m, y=0, ease="in")
ev(3.2, VIC, shake=0.5, dur=0.25)
emitters.append(dict(**{"from": 3.25, "to": 5.6}, fx="dustCloud", actor=VIC, at=[0.5, 0.3, 0], rate=3, size=1.1))
emitters.append(dict(**{"from": 3.25, "to": 5.6}, fx="stars", actor=VIC, at=[0.5, 0.6, 0], rate=4, size=0.9))
HITS = [3.4 + 0.32 * k for k in range(7)]
for t in HITS:
    ev(t, VIC, fx="spark", at=[0.5, 0.5, 0], color="#ffffff")

# --- camera --------------------------------------------------------------------------------------------------------------
shot(0.0, 0.6, 0.3, -3.6, 0, 4.2, fov=55)                      # looking up as they drop through the canopy
shot(1.15, 0.6, 0.5, -3.9, 0, 0.4, fov=50)
shot(1.3, 2.3, 1.4, -6.2, -1.0, 0.6, cut=True)                  # the clearing
shot(2.0, 1.9, 1.2, -5.4, -1.1, 0.6)
shot(2.05, -1.0, 0.3, -2.6, -2.4, 1.0, fov=42, cut=True)        # low on DudDud, claws up
shot(2.7, -1.1, 0.25, -2.4, -2.4, 1.05, fov=42)
shot(2.75, 0, 4.6, -7.2, 0, 0.2, fov=45, cut=True)              # high and wide: the monkeys pour out
shot(3.3, 0, 3.6, -6.2, 0, 0.2, fov=45)
shot(3.35, 3.1, 1.1, -3.6, 0.5, 0.3, cut=True)                    # circling the pile
shot(5.5, -1.5, 1.1, -3.9, 0.5, 0.3)
shot(5.55, -3.7, 1.3, -1.2, 0, 0.6, cut=True)                   # over his shoulder, walking in
shot(6.9, -2.3, 1.1, -1.0, 0, 0.7)
shot(6.95, -0.4, 0.75, -2.6, -0.35, 0.75, fov=38, cut=True)     # face to face
shot(SHOT_T, -0.4, 0.75, -2.4, -0.3, 0.75, fov=38)
shot(SHOT_T + 0.05, -0.2, 0.9, -3.6, 1.2, 0.6, fov=45, cut=True)  # following them back
shot(SHOT_T + 1.0, 0.6, 1.0, -4.3, 2.6, 0.3, fov=45)
shot(END, 0.6, 1.0, -4.4, 2.4, 0.3, fov=45)

# --- the jungle -----------------------------------------------------------------------------------------------------------
set_ = [{"box": "#3d6b2a", "size": [44, 0.2, 44], "keys": [{"t": 0, "y": -0.1}]},
        {"box": "#4a3a22", "size": [5, 0.06, 5], "keys": [{"t": 0, "y": 0.01}]}]  # the trampled clearing
trees = [(-6.5, 4.5), (-3.8, 7.0), (-0.5, 8.5), (3.0, 7.5), (6.2, 5.0), (8.0, 1.5), (-8.0, 1.0), (-5.5, -3.5),
         (6.0, -4.0), (1.0, 11.0), (-9.5, 6.5), (10.0, 7.5)]
for i, (x, z) in enumerate(trees):
    h = 6.5 + (i % 3) * 1.2
    set_.append({"cyl": "#5b3b1f", "size": [0.5, h, 0.5], "keys": [{"t": 0, "x": x, "y": h / 2, "z": z}]})
    green = ["#2f6b2a", "#255a22", "#3a7a30"][i % 3]
    set_.append({"sphere": green, "size": [3.4, 2.4, 3.4], "keys": [{"t": 0, "x": x, "y": h, "z": z}]})
    set_.append({"sphere": green, "size": [2.2, 1.6, 2.2], "keys": [{"t": 0, "x": x + 0.9, "y": h - 0.9, "z": z - 0.4}]})
    if i % 2 == 0:  # a vine
        set_.append({"cyl": "#4c7a2a", "size": [0.07, 3.2, 0.07], "keys": [{"t": 0, "x": x + 0.6, "y": h - 2.2, "z": z - 0.6}]})
bushes = [(-3.5, 2.0), (3.6, 2.4), (-2.5, 4.0), (4.6, 0.6), (-4.8, -1.2), (0.8, 4.2), (2.4, -3.0), (-1.8, -3.4)]
for i, (x, z) in enumerate(bushes):
    set_.append({"sphere": ["#3f8a34", "#357a2c"][i % 2], "size": [1.6, 1.0, 1.6], "keys": [{"t": 0, "x": x, "y": 0.3, "z": z}]})
# the canopy they fall through: leaves bursting as they come down
ev(0.35, VIC, fx="confetti", color="#3f8a34", at=[0, 0.5, 0], count=24)
emitters.append(dict(**{"from": 0, "to": END}, fx="dustDrift", actor=VIC, at=[0, 1.2, 0], rate=2))

scene = {"title": "Monkey Business", "end": END - 0.1, "bg": "#1b3324", "mainOff": mainOff,
         "actors": [{"char": "victim"}] + [{"char": "duddud", "on": [2.74, -1]} for _ in MONKEYS],
         "clips": clips, "path": path, "camera": camera, "events": events, "emitters": emitters, "set": set_,
         "status": {"monkeys": "substitute: small copies of DudDud until there's a monkey model"}}

bpath = os.path.join(ROOT, "breakers.json")
with open(bpath, encoding="utf-8") as f:
    breakers = json.load(f)
breakers["scenes"][SCENE] = scene
with open(bpath, "w", encoding="utf-8", newline="\n") as f:
    f.write(json.dumps(breakers, indent=1, ensure_ascii=False) + "\n")

frames = round(END * FPS)
cpath = os.path.join(ROOT, "characters", "duddud.json")
with open(cpath, encoding="utf-8") as f:
    char = json.load(f)
char["breaker"] = {"name": "MONKEY BUSINESS", "move": "breaker", "scene": SCENE, "sceneFrames": frames, "reach": 14,
                   "sceneHits": [{"f": round(t * FPS), "dmg": 2.5} for t in HITS] + [{"f": round(SHOT_T * FPS), "dmg": 10}]}
with open(cpath, "w", encoding="utf-8", newline="\n") as f:
    f.write(json.dumps(char, indent=2, ensure_ascii=False) + "\n")
print("wrote %s (%d frames, %d camera keys, %d set pieces) and duddud's breaker" % (SCENE, frames, len(camera), len(set_)))
