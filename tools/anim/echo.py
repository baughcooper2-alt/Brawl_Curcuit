# Echo's moveset for animate.py: every clip he has, keyed from the owner's move descriptions (docs/echo-moveset.md).
#
# Bake (from tools/anim), then put the clips on the clean model and write the game data:
#   blender -b --python animate.py -- <echo_rig.glb> echo_anim.glb echo.py echo_report.json [sheets]
#   python apply.py echo.py echo_report.json <characters/echo.json> <models.json>
#
# Poses are in metres in his own frame (f forward, u up, l toward his left; his right is -l). He is 2.0 tall with his ears,
# 1.7 to the top of his head: shoulders at f 0.12, u 0.965, l +-0.195, arms 0.43 to the wrist (gauntlet and fist 0.12 more);
# hips at f 0.12, u 0.55, l +-0.14, legs 0.44; ankles at f 0.075, u 0.12, l +-0.21; long toes, to f 0.40. His hands are
# sculpted as fists, so open-palm moves are shown with the gauntlets. Wings hang from the shoulder blades, behind everything:
# they are always swept back as they rise, so they pass behind his ears.
from loco import gait, TAU
import math

HEIGHT = 15
DESIGN_HEIGHT = 18
# He was made short and squat on 2026-12-23 (handoff/echo-2026-12-23): the poses below are still those of the tall body above, and
# animate.py carries each over to the short one (see FIT there). FIT_Y: a height on the tall body (game units) -> on the short one
# (his shoulders, the top of his head, his ear tips), for the hitboxes and effects given by hand (apply.py).
FITTED = {"joints": {"hips": (.12, .56, 0), "spine": (.13, .72, 0), "chest": (.13, .86, 0), "upperarm.l": (.12, .965, .195), "wrist.l": (.14, .665, .495),
                     "upperleg.l": (.12, .55, .14), "foot.l": (.075, .12, .21)},
          "arm": .80, "reach_low": .085, "leg": (.62, .53, 1.10), "body": .53, "head": ((.15, .88, 0), (.40, .36, .42))}
FIT_Y = ((0, 0), (8.7, 4.65), (15.3, 10.7), (18, 15))
RIGID_BELOW = 0
BONE_LENGTH_FROM_CHILD = True
BODY_FRAME = ("wing", "wingtip", "ear", "scarf", "head", "chest", "spine")
FLOOR_SKIP = ("wing", "wingtip", "ear", "scarf")
BAD_EDGES = 1800               # (of about 60,000: creases at the shoulders and hips of one smooth skin)
FLOOR_FIT = True
SMOOTH = {"freq": 0.75, "damp": 0.72, "lead": 2}

P = "plant"
FEET = {"leg.l": P, "leg.r": P}
EL_R, EL_L = (-0.7, -1, -0.6), (-0.7, -1, 0.6)
KN_R, KN_L = (1, 0, -0.25), (1, 0, 0.25)


def R(f, u, l, hand=(0, 0, 0), pole=EL_R, rel=0): return {"to": (f, u, l), "pole": pole, "hand": hand, "rel": rel}
def L(f, u, l, hand=(0, 0, 0), pole=EL_L, rel=0): return {"to": (f, u, l), "pole": pole, "hand": hand, "rel": rel}
def FR(f, u, l, foot=0, pole=KN_R, rel=0): return {"to": (f, u, l), "pole": pole, "foot": (foot, 0, 0), "rel": rel}
def FL(f, u, l, foot=0, pole=KN_L, rel=0): return {"to": (f, u, l), "pole": pole, "foot": (foot, 0, 0), "rel": rel}


def _m(r):  # (pitch, yaw, roll) as animate.py's Rot turns it
    p, y, o = (math.radians(v) for v in r)
    cp, sp, cy, sy, co, so = math.cos(p), math.sin(p), math.cos(y), math.sin(y), math.cos(o), math.sin(o)
    return _mul(_mul(((cy, -sy, 0), (sy, cy, 0), (0, 0, 1)), ((1, 0, 0), (0, cp, -sp), (0, sp, cp))), ((co, 0, so), (0, 1, 0), (-so, 0, co)))


def _mul(a, b): return tuple(tuple(sum(a[i][k] * b[k][j] for k in range(3)) for j in range(3)) for i in range(3))


def body(up=0.0, pitch=0, yaw=0, roll=0, chest=(0, 0, 0), head=(0, 0, 0), spine=None, fwd=0.0, look=None):
    """look (pitch, yaw): the head faces that way in the world, however the body under it is twisted (eyes on the target)."""
    if look is not None:
        up_to = _mul(_mul(_m((pitch, yaw, roll)), _m(spine or (0, 0, 0))), _m(chest))
        h = _mul(tuple(zip(*up_to)), _m((look[0], look[1], 0)))
        head = tuple(math.degrees(v) for v in (math.asin(max(-1, min(1, h[2][1]))), math.atan2(-h[0][1], h[1][1]), math.atan2(-h[2][0], h[2][2])))
    d = {"hips": {"at": (fwd, up, 0), "rot": (pitch, yaw, roll)}, "chest": {"rot": chest}, "head": {"rot": head}}
    if spine: d["spine"] = {"rot": spine}
    return d


def wings(lift, back=12, tip=0, r=None):
    """lift: 0 hangs folded, 60 level, 100 high behind the ears; back: swept behind him; tip: the outer half opened further."""
    a, b, c = r or (lift, back, tip)
    return {"wing.l": {"rot": (0, back, -lift)}, "wingtip.l": {"rot": (0, 0, -tip)},
            "wing.r": {"rot": (0, -b, a)}, "wingtip.r": {"rot": (0, 0, c)}}


def ears(pitch, out=0):  # pitch: + forward, - laid back
    return {"ear.l": {"rot": (pitch, 0, -out)}, "ear.r": {"rot": (pitch, 0, out)}}


def scarf(p): return {"scarf.l": {"rot": (p, 0, 0)}, "scarf.r": {"rot": (p * 0.8, 0, 0)}}


def J(*parts, **kw):
    d = {}
    for p in parts: d.update(p)
    d.update({k.replace("_", "."): v for k, v in kw.items()})
    return d


def box(hit, start, end, r, dmg, angle, bkb, kbg, **kw):
    b = {"hit": hit, "start": start, "end": end, "r": r, "dmg": dmg, "angle": angle, "bkb": bkb, "kbg": kbg}
    b.update(kw)
    return b


def fx(f, id, x=0.0, y=0.0, v=0.0): return {"f": f, "t": "fx", "id": id, "x": x, "y": y, "v": v}


# --- the stance ----------------------------------------------------------------------------------------------------------
# (his key art: planted wide, chest out, a gauntlet low on each side, the wings a cape behind them; he bobs forward and back)
GR, GL = R(0.19, 0.640, -0.425), L(0.27, 0.670, 0.400)
STAND = {"leg.l": FL(0.16, 0.12, 0.25), "leg.r": FR(-0.03, 0.12, -0.25)}
STANCE = J(body(-0.045, 3, -8, chest=(-2, -6, 0), head=(-1, 12, 0)), STAND, wings(10, 12, 4), ears(4), scarf(4), arm_r=GR, arm_l=GL)
BREATH = J(body(-0.070, 7, -8, chest=(2, -6, 0), head=(-8, 12, 0), fwd=0.022), STAND, wings(17, 14, 8), ears(9, 3), scarf(12),
           arm_r=R(0.225, 0.615, -0.420), arm_l=L(0.305, 0.645, 0.395))
ROCK = J(body(-0.062, -1, -8, chest=(-4, -6, 0), head=(4, 12, 0), fwd=-0.022), STAND, wings(6, 11, 1), ears(0, 2), scarf(0),
         arm_r=R(0.160, 0.625, -0.430), arm_l=L(0.240, 0.655, 0.405))
# airborne: knees a little up, gauntlets ready, wings half open behind him
AIR = J(body(0, 6, head=(-6, 0, 0)), wings(46, 24, 12), ears(6), scarf(10), arm_r=R(0.32, 0.80, -0.28), arm_l=L(0.36, 0.84, 0.27),
        leg_r=FR(0.16, 0.24, -0.19, 20), leg_l=FL(0.06, 0.20, 0.19, 25))
AIR2 = J(AIR, wings(36, 22, 6), scarf(16), arm_r=R(0.31, 0.78, -0.29), arm_l=L(0.35, 0.82, 0.28),
         leg_r=FR(0.13, 0.22, -0.19, 24), leg_l=FL(0.09, 0.23, 0.19, 20))
FALL = J(body(0, 3, head=(4, 0, 0)), wings(70, 26, 14), ears(10), scarf(24), arm_r=R(0.22, 0.84, -0.45), arm_l=L(0.24, 0.86, 0.45),
         leg_r=FR(0.15, 0.18, -0.20, 14), leg_l=FL(0.05, 0.16, 0.20, 18))
FALL2 = J(FALL, wings(60, 24, 20), scarf(30), arm_r=R(0.21, 0.80, -0.46), arm_l=L(0.23, 0.82, 0.46),
          leg_r=FR(0.12, 0.16, -0.20, 18), leg_l=FL(0.08, 0.18, 0.20, 14))
# out of flaps: wings low and loose at his sides, ears drooping back
TIRED = J(body(0, 9, head=(8, 0, 0)), wings(14, 8, -6), ears(-20, 12), scarf(24), arm_r=R(0.16, 0.66, -0.40), arm_l=L(0.18, 0.67, 0.40),
          leg_r=FR(0.12, 0.17, -0.19, 24), leg_l=FL(0.04, 0.15, 0.19, 28))
TIRED2 = J(TIRED, wings(20, 10, -2), scarf(30), arm_r=R(0.16, 0.69, -0.42), arm_l=L(0.18, 0.70, 0.42))
TUCK = {"leg.r": FR(0.30, 0.42, -0.15, 20), "leg.l": FL(0.28, 0.40, 0.15, 20)}
FOLDED = wings(-4, 18)

MOVES = [
    {"move": "idle", "state": ["idle"], "clip": "Echo_Stance", "frames": 73, "loop": True, "keys": [(0, STANCE), (18, BREATH), (36, STANCE), (54, ROCK), (72, STANCE)]},
    {"move": "air", "state": ["air"], "clip": "Echo_Air", "frames": 41, "loop": True, "air": True, "keys": [(0, AIR), (20, AIR2), (40, AIR)]},
    {"move": "fall", "state": ["fall"], "clip": "Echo_Fall", "frames": 31, "loop": True, "air": True, "keys": [(0, FALL), (15, FALL2), (30, FALL)]},
    {"move": "fallTired", "state": ["fallTired"], "clip": "Echo_Fall_Tired", "frames": 41, "loop": True, "air": True, "keys": [(0, TIRED), (20, TIRED2), (40, TIRED)]},
]


# --- walk, jog, sprint -----------------------------------------------------------------------------------------------------
def _walk(p):   # upright; arms hang 15 degrees clear of the ribs; ears bounce twice a stride; wings folded, swaying
    s, b = math.sin(TAU * p), math.cos(2 * TAU * p)
    return J(wings(2 + 3 * s, 12 + 2 * b, 0, (2 - 3 * s, 12 + 2 * b, 0)), ears(10 + 4 * b, 2), scarf(6 + 5 * b),
             head={"rot": (-2 + 1.5 * b, 0, 0)},
             arm_r=R(0.14 + 0.13 * math.cos(TAU * p) * -1, 0.575 + 0.012 * b, -0.40, pole=(-1, -0.3, -0.5)),
             arm_l=L(0.14 + 0.13 * math.cos(TAU * p), 0.575 + 0.012 * b, 0.40, pole=(-1, -0.3, 0.5)))


def _swept(lean, back, up, lift, sweep, ear, head):
    def f(p):   # arms swept behind him, elbows soft, wings streamlined, head level
        b, s = math.cos(2 * TAU * p), math.sin(TAU * p)
        return J(wings(lift + 3 * b, sweep, -4), ears(ear + 3 * b), scarf(26 + 8 * b), spine={"rot": (0, 0, 0)}, head={"rot": (head, 0, 0)},
                 arm_r=R(back + 0.02 * s, up + 0.015 * b, -0.37, pole=(0, 0.4, -1)), arm_l=L(back - 0.02 * s, up + 0.015 * b, 0.37, pole=(0, 0.4, 1)))
    return f


WALK = dict(stride=0.32, duty=0.58, lift=0.09, drop=0.03, bob=0.025, lean=2, yaw=7, arm_swing=0, toe=14, foot_len=0.42, heel_len=0.12)
JOG = dict(stride=0.46, duty=0.32, lift=0.17, drop=0.04, bob=0.06, lean=12, yaw=9, arm_swing=0, toe=22, foot_len=0.42, heel_len=0.12)
SPRINT = dict(stride=0.50, duty=0.22, lift=0.25, drop=0.05, bob=0.07, lean=24, yaw=10, arm_swing=0, toe=24, foot_len=0.42, heel_len=0.12)


def cycle(move, states, clip, frames, g, extra):
    return {"move": move, "state": states, "clip": clip, "frames": frames + 1, "loop": True, "travel": g["stride"] / g["duty"] * FITTED["leg"][0],
            "keys": gait(frames, extra=extra, **g)}


MOVES += [
    cycle("walkSlow", ["walkSlow"], "Echo_Walk", 32, WALK, _walk),
    cycle("walk", ["walk"], "Echo_Jog", 24, JOG, _swept(12, -0.13, 0.62, 4, 26, -10, -10)),
    cycle("run", ["run", "dash"], "Echo_Sprint", 18, SPRINT, _swept(24, -0.24, 0.80, 0, 34, -20, -21)),
]
RUNPOSE = J(body(-0.09, 24, chest=(0, 0, 0), head=(-21, 0, 0)), wings(0, 34, -4), ears(-20), scarf(28),
            arm_r=R(-0.24, 0.80, -0.37, pole=(0, 0.4, -1)), arm_l=L(-0.24, 0.80, 0.37, pole=(0, 0.4, 1)))

# --- jumps: five flaps (the first off the floor) --------------------------------------------------------------------------
WUP = wings(98, 40, 10)      # both wings high, behind his ears
WDOWN = wings(18, 14, -14)   # snapped down
MOVES += [
    {"move": "jumpSquat", "state": ["jumpSquat"], "clip": "Echo_JumpSquat", "frames": 12, "air": True,
     "keys": [(0, STANCE),
              (4, J(body(-0.15, 18, chest=(8, 0, 0), head=(-18, 0, 0)), STAND, WUP, ears(8), arm_r=R(0.10, 0.60, -0.38), arm_l=L(0.12, 0.62, 0.38)), "out"),
              (5, {}),
              (8, J(body(0.02, 2, head=(-8, 0, 0)), WDOWN, ears(4), scarf(-10), arm_r=R(0.28, 0.86, -0.30), arm_l=L(0.32, 0.90, 0.29),
                    leg_r=FR(0.08, 0.17, -0.20, 6), leg_l=FL(0.10, 0.17, 0.20, 6)), "in"),
              (11, J(AIR), "out")]},
    {"move": "djump", "state": ["djump"], "clip": "Echo_Flap", "frames": 23, "air": True,
     "keys": [(0, AIR),
              (4, J(body(0, 10, head=(-12, 0, 0)), TUCK, WUP, ears(12), scarf(-6), arm_r=R(0.30, 0.86, -0.32), arm_l=L(0.33, 0.88, 0.31)), "out"),
              (9, J(body(0, -2, head=(-8, 0, 0)), TUCK, WDOWN, ears(6), scarf(24), arm_r=R(0.24, 0.68, -0.38), arm_l=L(0.27, 0.70, 0.37)), "in"),
              (13, J(wings(16, 14, -16), leg_r=FR(0.24, 0.34, -0.17, 22), leg_l=FL(0.20, 0.32, 0.17, 24))),
              (22, AIR, "inout")]},
    # the last flap: slower, a heavier downward sweep, then the wings hang
    {"move": "djumpLast", "state": ["djumpLast"], "clip": "Echo_Flap_Last", "frames": 33, "air": True,
     "keys": [(0, AIR),
              (8, J(body(0, 14, head=(-14, 0, 0)), TUCK, wings(104, 44, 14), ears(2), scarf(-6), arm_r=R(0.32, 0.92, -0.30), arm_l=L(0.35, 0.94, 0.29)), "out"),
              (15, J(body(0, -6, head=(0, 0, 0)), TUCK, wings(6, 12, -20), ears(-8, 6), scarf(30), arm_r=R(0.18, 0.62, -0.40), arm_l=L(0.20, 0.64, 0.39)), "in"),
              (20, {}),
              (32, TIRED, "inout")]},
    {"move": "land", "state": ["land"], "clip": "Echo_Land_Soft", "frames": 17, "stance_end": True,
     "keys": [(0, J(FALL, body(-0.02, 6, head=(-4, 0, 0)), STAND)),
              (3, J(body(-0.17, 20, chest=(8, 0, 0), head=(-20, 0, 0)), wings(30, 24, 6), ears(14), scarf(-14), arm_r=R(0.26, 0.52, -0.38), arm_l=L(0.30, 0.54, 0.38)), "out")]},
]

# --- jabs ------------------------------------------------------------------------------------------------------------------
STEP_L = {"leg.l": FL(0.24, 0.12, 0.20), "leg.r": FR(-0.06, 0.12, -0.22)}
MOVES += [
    {"move": "jab1", "clip": "Echo_Jab_1", "frames": 19,
     "keys": [(2, J(body(-0.04, 3, 16, chest=(-3, 16, 0), look=(0, 0)), wings(6, 18), ears(2), arm_l=L(0.16, 0.86, 0.34, pole=(-1, -0.4, 0.4)), arm_r=R(0.34, 0.84, -0.18)), "out"),
              (4, J(body(-0.06, 9, -22, chest=(4, -26, 0), look=(2, 0)), STEP_L, wings(12, 26), ears(-6), scarf(16),
                    arm_l=L(0.62, 0.93, 0.06, pole=(0, -1, 0.7)), arm_r=R(0.02, 0.82, -0.26, pole=(-1, -0.2, -0.5))), "in"),
              (8, J(arm_l=L(0.60, 0.92, 0.07, pole=(0, -1, 0.7))))],
     "hits": [{"frame": 4, "bone": "hand.l"}, {"frame": 4, "bone": "lowerarm.l", "t": 0.4}],
     "data": {"kind": "ground", "total": 18, "next": "jab2", "window": [6, 16], "events": [fx(4, "echoSpark", 7.2, 8.3, 3)],
              "boxes": [box(0, 4, 5, 3.0, 2.5, 361, 18, 24), box(1, 4, 5, 2.7, 2.5, 361, 18, 24)]}},
    {"move": "jab2", "clip": "Echo_Jab_2", "frames": 21,
     "keys": [(2, J(body(-0.05, 7, -14, chest=(2, -14, 0), look=(2, 0)), STEP_L, arm_r=R(0.10, 0.86, -0.36, pole=(-1, -0.4, -0.4)), arm_l=L(0.36, 0.86, 0.20)), "out"),
              (5, J(body(-0.08, 12, 26, chest=(5, 28, 0), look=(2, -4)), wings(12, 26), ears(-6), scarf(18),
                    arm_r=R(0.64, 0.92, -0.04, pole=(0, -1, -0.7)), arm_l=L(0.00, 0.82, 0.27, pole=(-1, -0.2, 0.5))), "in"),
              (10, J(arm_r=R(0.62, 0.91, -0.05, pole=(0, -1, -0.7))))],
     "hits": [{"frame": 5, "bone": "hand.r"}, {"frame": 5, "bone": "lowerarm.r", "t": 0.4}],
     "data": {"kind": "ground", "total": 20, "next": "jab3", "window": [7, 18], "events": [fx(5, "echoArc", 6.4, 8.2, 5)],
              "boxes": [box(0, 5, 6, 3.1, 2.5, 361, 18, 24), box(1, 5, 6, 2.8, 2.5, 361, 18, 24)]}},
    # the wing gust: a spring crouch, a short hop with arms and wings thrown wide, one flap that blows them away
    {"move": "jab3", "clip": "Echo_Jab_3", "frames": 39, "air": True,
     "keys": [(4, J(body(-0.17, 18, chest=(8, 0, 0), head=(-20, 0, 0)), STAND, wings(20, 24), arm_r=R(0.20, 0.60, -0.32), arm_l=L(0.22, 0.62, 0.32)), "out"),
              (9, J(body(0.16, -8, chest=(-10, 0, 0), head=(4, 0, 0)), wings(92, 44, 16), ears(-10), scarf(-10), arm_r=R(0.00, 1.10, -0.56, pole=(-0.3, -1, -0.3)), arm_l=L(0.00, 1.10, 0.56, pole=(-0.3, -1, 0.3)),
                    leg_r=FR(0.10, 0.34, -0.18, 26), leg_l=FL(0.14, 0.38, 0.18, 26)), "out"),
              (13, J(body(0.17, 16, chest=(12, 0, 0), head=(-20, 0, 0)), wings(34, -2, -8), ears(-14), scarf(28), arm_r=R(0.50, 0.80, -0.20, pole=(0, -0.3, -1)), arm_l=L(0.50, 0.80, 0.20, pole=(0, -0.3, 1))), "in"),
              (18, J(body(0.12, 14, chest=(10, 0, 0), head=(-18, 0, 0)), wings(18, 6, -10), arm_r=R(0.40, 0.66, -0.26, pole=(0, -0.3, -1)), arm_l=L(0.40, 0.66, 0.26, pole=(0, -0.3, 1)))),
              (25, J(body(-0.10, 14, chest=(6, 0, 0), head=(-16, 0, 0)), STAND, wings(24, 18), arm_r=R(0.30, 0.70, -0.28), arm_l=L(0.34, 0.74, 0.27)), "in")],
     "hits": [],
     "data": {"kind": "ground", "total": 38, "events": [fx(13, "echoCone", 5.0, 8.5, 13)],
              "boxes": [box(None, 13, 16, 4.6, 5, 40, 62, 82, x=7.0, y=8.6), box(None, 13, 16, 5.0, 4, 40, 62, 78, x=12.5, y=8.8)]}},
]

# --- dash attack: a chest bump; missing, he drops onto his belly and slides -------------------------------------------------
BELLY = J(body(-0.31, 88, chest=(-10, 0, 0), head=(-52, 0, 0)), wings(16, 10), ears(-16), scarf(10),
          arm_r=R(0.06, 1.18, -0.42, pole=(-0.2, 0, -1), rel=1), arm_l=L(0.06, 1.18, 0.42, pole=(-0.2, 0, 1), rel=1),
          leg_r=FR(0.10, 0.12, -0.17, 60, rel=1), leg_l=FL(0.10, 0.12, 0.17, 60, rel=1))
PUSHUP = J(body(-0.22, 50, chest=(-6, 0, 0), head=(-36, 0, 0)), wings(14, 16), arm_r=R(0.46, 0.20, -0.28, pole=(-1, 0.4, -0.6)), arm_l=L(0.46, 0.20, 0.28, pole=(-1, 0.4, 0.6)),
           leg_r=FR(-0.10, 0.14, -0.20, 4), leg_l=FL(0.10, 0.13, 0.20, 0))
UNDER = J(PUSHUP, body(-0.20, 66, chest=(-8, 0, 0), head=(-46, 0, 0)), leg_r=FR(-0.34, 0.40, -0.18, 100), leg_l=FL(-0.26, 0.40, 0.18, 100))  # knees coming under him
BUMP = J(body(-0.03, -10, chest=(-20, 0, 0), head=(16, 0, 0)), wings(26, 44, 6), ears(-14), scarf(20),
         arm_r=R(-0.16, 0.66, -0.40, pole=(-1, 0, -0.6)), arm_l=L(-0.16, 0.66, 0.40, pole=(-1, 0, 0.6)),
         leg_r=FR(-0.20, 0.25, -0.20, 22), leg_l=FL(0.30, 0.12, 0.20))
MOVES += [
    {"move": "dashAttack", "clip": "Echo_Dash_Attack", "frames": 61, "smooth": False,
     "keys": [(0, J(RUNPOSE, leg_l=FL(0.20, 0.14, 0.20), leg_r=FR(-0.16, 0.27, -0.20, 24))),
              (3, J(body(-0.10, 26, chest=(12, 0, 0), head=(-24, 0, 0)), wings(4, 30)), "out"),
              (6, BUMP, "in"), (13, J(BUMP, body(-0.01, -8, chest=(-22, 0, 0), head=(14, 0, 0)))),
              (17, J(body(-0.02, 26, chest=(-14, 0, 0), head=(-16, 0, 0)), leg_r=FR(-0.20, 0.36, -0.18, 50), leg_l=FL(-0.12, 0.36, 0.18, 50), arm_r=R(0.42, 0.66, -0.34, pole=(-0.3, -0.6, -1)), arm_l=L(0.42, 0.66, 0.34, pole=(-0.3, -0.6, 1))), "inout"),
              (21, J(BELLY, body(-0.06, 66, chest=(-10, 0, 0), head=(-46, 0, 0))), "inout"),
              (25, BELLY, "inout"), (39, BELLY), (42, J(BELLY, body(-0.52, 62, chest=(-4, 0, 0), head=(-40, 0, 0)), arm_r=R(0.34, 0.34, -0.46, pole=(-0.6, 0.6, -1)), arm_l=L(0.34, 0.34, 0.46, pole=(-0.6, 0.6, 1))), "inout"), (46, UNDER, "inout"), (52, PUSHUP, "inout")],
     "hits": [{"frame": 6, "bone": "chest", "t": 0.5}],
     "data": {"kind": "ground", "total": 60, "slide": True, "traction": 0.05, "onHit": "dashBump", "events": [fx(6, "echoRing", 4.5, 8.0, 5), fx(25, "echoFloor", 0, 0.3, 6)],
              "boxes": [box(None, 6, 9, 4.6, 10, 48, 62, 76, x=4.2, y=7.8), box(None, 10, 14, 4.0, 7, 55, 55, 60, x=4.0, y=7.6)]}},
    # it connected: he stops upright and settles
    {"move": "dashBump", "clip": "Echo_Dash_Bump", "frames": 25, "from_stance": False,
     "keys": [(0, BUMP), (6, J(BUMP, body(0, -16, chest=(-22, 0, 0), head=(18, 0, 0)), STAND), "out"), (12, {})],
     "data": {"kind": "special", "total": 24, "traction": 0.3, "events": [fx(1, "echoRing", 4.5, 8.0, 8), {"f": 1, "t": "velMul", "x": 0.2}], "boxes": []}},
]

# --- tilts -------------------------------------------------------------------------------------------------------------------
TUCKARMS = {"arm.r": R(0.24, 0.80, -0.27, pole=(-1, -0.6, -0.5)), "arm.l": L(0.28, 0.82, 0.27, pole=(-1, -0.6, 0.5))}
MOVES += [
    {"move": "ftilt", "clip": "Echo_Tilt_F", "frames": 27, "smooth": False,
     "keys": [(4, J(body(-0.02, -4, 10, chest=(4, 0, 0), look=(0, 0)), TUCKARMS, FOLDED, leg_l=P, leg_r=FR(0.30, 0.44, -0.16, 20)), "out"),
              (7, J(body(-0.02, -24, 14, chest=(6, 0, 0), look=(-2, 0)), wings(0, 26), ears(-6), scarf(14), leg_r=FR(0.62, 0.62, -0.12, -70)), "in"),
              (12, J(leg_r=FR(0.61, 0.60, -0.12, -70))),
              (17, J(body(-0.03, -4, 4, head=(2, 0, 0)), leg_r=FR(0.30, 0.38, -0.17, 10)), "out")],
     "hits": [{"frame": 7, "bone": "foot.r"}, {"frame": 7, "bone": "lowerleg.r", "t": 0.3}],
     "data": {"kind": "ground", "total": 26, "events": [fx(7, "echoRing", 8.0, 6.2, 5)],
              "boxes": [box(0, 7, 9, 3.9, 8, 361, 38, 78), box(1, 7, 9, 3.0, 7, 361, 36, 76)]}},
    {"move": "utilt", "clip": "Echo_Tilt_U", "frames": 27,
     "keys": [(3, J(body(-0.13, 10, -16, chest=(6, -16, 0), look=(6, 0)), STAND, arm_r=R(0.22, 0.52, -0.32, pole=(-1, 0, -0.4)), arm_l=L(0.32, 0.78, 0.22)), "out"),
              (5, J(body(-0.04, 2, 6, chest=(0, 8, 0), look=(-6, 0)), arm_r=R(0.52, 0.92, -0.14, (-40, 0, 0), pole=(0.3, -1, -0.5))), "in"),
              (7, J(body(0.01, -4, 14, chest=(-6, 16, 0), look=(-20, 0)), wings(6, 20), ears(10), scarf(-14),
                    arm_r=R(0.36, 1.34, -0.15, (-40, 0, 0), pole=(0.6, -1, -0.5)), arm_l=L(0.08, 0.60, 0.34, pole=(-1, 0, 0.5))), "linear"),
              (14, J(arm_r=R(0.35, 1.33, -0.16, (-40, 0, 0), pole=(0.6, -1, -0.5)))),
              (20, J(arm_r=R(0.44, 0.94, -0.18, pole=(0.2, -1, -0.5))), "inout")],
     "hits": [{"frame": 5, "bone": "hand.r"}, {"frame": 7, "bone": "hand.r"}],
     "data": {"kind": "ground", "total": 26, "events": [fx(7, "echoFlash", 2.6, 12.6, 3), fx(7, "echoUp", 3.4, 13.5, 8)],
              "boxes": [box(0, 5, 6, 3.4, 6, 95, 42, 86), box(1, 7, 10, 3.6, 7, 90, 44, 92), box(None, 7, 10, 3.6, 6, 90, 42, 88, x=3.0, y=17.5)]}},
    # the right wing whipped low across the floor in front of him, his left hand down for balance
    {"move": "dtilt", "clip": "Echo_Tilt_D", "frames": 29,
     "keys": [(4, J(body(-0.21, 26, -34, chest=(12, -20, 0), look=(8, 0)), STAND, wings(6, 14, 0, (30, 40, 10)), arm_l=L(0.44, 0.24, 0.24, pole=(-0.6, 0.2, 1)), arm_r=R(0.14, 0.62, -0.34, pole=(-1, 0, -0.5))), "out"),
              (9, J(body(-0.21, 34, 52, chest=(14, 34, 0), look=(8, -6)), wings(4, 20, 0, (34, -46, 34)), ears(-8), scarf(20), arm_r=R(0.10, 0.60, -0.36, pole=(-1, 0, -0.5))), "inout"),
              (13, J(body(-0.21, 34, 70, chest=(14, 34, 0), look=(8, -4)))),
              (21, J(body(-0.10, 12, 4, chest=(5, 0, 0), head=(-12, 0, 0)), wings(4, 18), arm_r=GR, arm_l=GL), "inout")],
     "hits": [{"frame": 9, "bone": "wingtip.r"}, {"frame": 9, "bone": "wing.r"}],
     "data": {"kind": "ground", "total": 28, "crouch": True, "events": [fx(9, "echoArcLow", 7.0, 1.6, 8)],
              "boxes": [box(None, 9, 12, 3.4, 6, 78, 48, 34, x=9.0, y=2.4, trip=True), box(None, 9, 12, 3.2, 6, 80, 50, 34, x=4.6, y=2.6)]}},
]

# --- smashes ----------------------------------------------------------------------------------------------------------------
MOVES += [
    {"move": "fsmash", "clip": "Echo_Smash_F", "frames": 53,
     "keys": [(8, J(body(-0.06, -8, chest=(-16, 0, 0), head=(14, 0, 0)), wings(16, 26), ears(-8), scarf(-10), leg_l=FL(-0.06, 0.12, 0.20), leg_r=FR(0.04, 0.12, -0.22),
                    arm_r=R(0.02, 0.98, -0.60, pole=(-0.6, -0.6, -0.2)), arm_l=L(0.02, 0.98, 0.60, pole=(-0.6, -0.6, 0.2))), "out"),
              (12, {}),
              (18, J(body(-0.10, 18, chest=(12, 0, 0), head=(-24, 0, 0)), wings(24, 40), ears(-14), scarf(26), leg_l=FL(0.34, 0.12, 0.19), leg_r=FR(-0.10, 0.12, -0.22, 0),
                     arm_r=R(0.60, 0.88, -0.10, pole=(0, -0.2, -1)), arm_l=L(0.60, 0.88, 0.10, pole=(0, -0.2, 1))), "in"),
              (28, J(arm_r=R(0.58, 0.87, -0.11, pole=(0, -0.2, -1)), arm_l=L(0.58, 0.87, 0.11, pole=(0, -0.2, 1)))),
              (40, J(body(-0.05, 9, chest=(4, 0, 0), head=(-10, 0, 0)), STAND, FOLDED, arm_r=GR, arm_l=GL), "inout")],
     "hits": [{"frame": 18, "bone": "hand.r"}],
     "data": {"kind": "ground", "total": 52, "charge": {"frame": 12, "max": 60}, "events": [fx(2, "echoGather", 1.0, 8.5, 8), fx(18, "echoBlast", 7.0, 8.0, 13)],
              "boxes": [box(None, 18, 20, 4.4, 16, 361, 36, 98, x=7.4, y=8.0), box(None, 18, 21, 4.6, 14, 361, 36, 94, x=12.4, y=8.0)]}},
    {"move": "usmash", "clip": "Echo_Smash_U", "frames": 51,
     "keys": [(7, J(body(-0.195, 24, chest=(12, 0, 0), head=(-26, 0, 0)), STAND, wings(-10, 4, -10), ears(4), arm_r=R(0.26, 0.44, -0.30, (-70, 0, 0), pole=(-1, 0.2, -0.6)), arm_l=L(0.26, 0.44, 0.30, (-70, 0, 0), pole=(-1, 0.2, 0.6))), "out"),
              (10, {}),
              (15, J(body(0.03, -5, chest=(-6, 0, 0), head=(-12, 0, 0)), FEET, wings(0, 20), ears(-22), scarf(-16), arm_r=R(0.16, 1.30, -0.44, pole=(-0.2, -1, -1)), arm_l=L(0.16, 1.30, 0.44, pole=(-0.2, -1, 1))), "in"),
              (28, J(arm_r=R(0.16, 1.28, -0.45, pole=(-0.2, -1, -1)), arm_l=L(0.16, 1.28, 0.45, pole=(-0.2, -1, 1)))),
              (39, J(body(-0.05, 7, head=(-8, 0, 0)), STAND, ears(4), arm_r=GR, arm_l=GL), "inout")],
     "hits": [{"frame": 15, "bone": "hand.r"}],
     "data": {"kind": "ground", "total": 50, "charge": {"frame": 10, "max": 60}, "events": [fx(2, "echoGather", 0, 5, 7), fx(15, "echoFlash", 2.5, 12.6, 4), fx(15, "echoPillar", 0.6, 5, 24)],
              "boxes": [box(None, 15, 22, 5.0, 15, 90, 36, 96, x=0.5, y=20.0), box(None, 15, 22, 4.6, 14, 90, 36, 94, x=0.5, y=26.5), box(None, 15, 18, 5.2, 12, 88, 36, 90, x=1.5, y=11.0)]}},
    {"move": "dsmash", "clip": "Echo_Smash_D", "frames": 53,
     "keys": [(7, J(body(0.0, -2, chest=(2, 0, 0), head=(-2, 0, 0)), wings(10, 20), ears(2), leg_l=FL(0.10, 0.12, 0.10), leg_r=FR(0.36, 0.56, -0.13, 10),
                    arm_r=R(-0.06, 0.78, -0.30, pole=(-1, -0.2, -0.5)), arm_l=L(-0.06, 0.78, 0.30, pole=(-1, -0.2, 0.5))), "out"),
              (10, {}),
              (15, J(body(-0.20, 14, chest=(6, 0, 0), head=(-18, 0, 0)), wings(48, 28, 12), ears(12), scarf(-20), leg_l=FL(0.02, 0.12, 0.22), leg_r=FR(0.24, 0.12, -0.20),
                     arm_r=R(0.10, 0.52, -0.44), arm_l=L(0.10, 0.52, 0.44)), "in"),
              (28, {}), (40, J(body(-0.06, 7, head=(-8, 0, 0)), STAND, wings(6, 16), arm_r=GR, arm_l=GL), "inout")],
     "hits": [{"frame": 15, "bone": "foot.r"}],
     "data": {"kind": "ground", "total": 52, "charge": {"frame": 10, "max": 60}, "events": [fx(2, "echoGather", 3, 5, 6), fx(15, "echoFloor", 0, 0.3, 16), fx(19, "echoFloor", 0, 0.3, 11)],
              "boxes": [box(None, 15, 17, 4.6, 15, 32, 36, 92, x=6.5, y=2.2), box(None, 15, 17, 4.6, 15, 148, 36, 92, x=-6.5, y=2.2),
                        box(None, 18, 20, 3.8, 10, 40, 34, 82, x=12.0, y=2.0), box(None, 18, 20, 3.8, 10, 140, 34, 82, x=-12.0, y=2.0)]}},
]

# --- aerials ------------------------------------------------------------------------------------------------------------------
GUARDARMS = {"arm.r": R(0.44, 0.88, -0.20, (-60, 0, 0), pole=(0, -1, -0.8)), "arm.l": L(0.46, 0.90, 0.20, (-60, 0, 0), pole=(0, -1, 0.8))}
NAIR = {"clip": "Echo_Air_N", "frames": 41, "air": True,
        "keys": [(5, J(body(0, 8, chest=(4, 0, 0), head=(-8, 0, 0)), TUCK, GUARDARMS, wings(52, 28, 14), ears(12), scarf(10)), "out"),
                 (24, J(wings(58, 30, 16), scarf(18))), (33, AIR, "inout")], "hits": []}
MOVES += [
    dict(NAIR, move="nair", data={"kind": "air", "total": 40, "landingLag": 9, "autoCancel": [2, 32], "guard": [6, 22], "reflect": {"from": 6, "to": 22, "x": 0.0, "y": 7.5, "r": 11.0},
         "cooldown": {"frames": 90, "else": "nairPlain"}, "events": [fx(6, "echoDome", 0, 7.5, 9.5), fx(14, "echoDome", 0, 7.5, 9.5)],
         "boxes": [box(None, 6, 9, 9.0, 8, 361, 42, 72, x=0, y=7.5), box(None, 10, 21, 8.4, 5, 361, 34, 60, x=0, y=7.5)]}),
    {"move": "fair", "clip": "Echo_Air_F", "frames": 39, "air": True, "smooth": False,
     "keys": [(4, J(body(0, 6, -40, chest=(2, 0, 0), head=(6, 10, 0)), wings(20, 34), ears(-6),
                    arm_r=R(0.26, 0.78, -0.20, rel=1), arm_l=L(0.28, 0.80, 0.20, rel=1), leg_r=FR(0.22, 0.28, -0.12, 24, rel=1), leg_l=FL(0.18, 0.26, 0.12, 24, rel=1)), "out"),
              (8, J(body(0, 6, 40, chest=(2, 0, 0), head=(6, 0, 0)), wings(64, 8, 22), scarf(24)), "in"),
              (15, J(body(0, 6, 300, chest=(2, 0, 0), head=(6, 0, 0))), "linear"),
              (20, J(body(0, 6, 360, chest=(0, 0, 0), head=(-4, 0, 0)), wings(60, 20, 18)), "out"),
              (30, J(AIR, body(0, 6, 360, head=(-6, 0, 0)), arm_r=dict(AIR["arm.r"], rel=1), arm_l=dict(AIR["arm.l"], rel=1), leg_r=dict(AIR["leg.r"], rel=1), leg_l=dict(AIR["leg.l"], rel=1)), "inout"),
              (38, J(body(0, 6, 360, head=(-6, 0, 0))))],
     "hits": [],
     "data": {"kind": "air", "total": 38, "landingLag": 11, "autoCancel": [2, 30], "events": [fx(8, "echoCrescent", 0, 8.0, 9), fx(12, "echoCrescent", 0, 8.4, 10)],
              "boxes": [box(None, 8, 15, 3.8, 10, 361, 34, 88, x=8.2, y=8.4), box(None, 8, 15, 3.8, 9, 361, 34, 84, x=3.6, y=8.2), box(None, 10, 15, 3.4, 7, 145, 32, 74, x=-6.4, y=8.4)]}},
    {"move": "bair", "clip": "Echo_Air_B", "frames": 37, "air": True, "smooth": False,
     "keys": [(4, J(body(0, 24, chest=(8, 0, 0), head=(-20, 0, 0)), wings(28, 26), leg_r=FR(0.38, 0.40, -0.14, 30), leg_l=FL(0.37, 0.38, 0.14, 30), arm_r=R(0.34, 0.78, -0.20), arm_l=L(0.36, 0.80, 0.20)), "out"),
              (6, J(body(0.02, 42, chest=(2, 0, 0), head=(-32, 0, 0)), leg_r=FR(0.04, 0.36, -0.14, 40, pole=(0.3, -1, -0.1)), leg_l=FL(0.04, 0.37, 0.14, 40, pole=(0.3, -1, 0.1))), "in"),
              (9, J(body(0.04, 58, chest=(-4, 0, 0), head=(-44, 0, 0)), wings(66, 16, 16), ears(-10), scarf(24),
                    leg_r=FR(-0.32, 0.66, -0.12, -20, pole=(0, -1, -0.1)), leg_l=FL(-0.32, 0.68, 0.12, -20, pole=(0, -1, 0.1)), arm_r=R(0.52, 0.62, -0.22), arm_l=L(0.54, 0.64, 0.22)), "inout"),
              (15, {}), (22, J(body(0, 26, head=(-20, 0, 0)), leg_r=FR(0.20, 0.36, -0.16, 30), leg_l=FL(0.18, 0.34, 0.16, 30))), (30, AIR, "out")],
     "hits": [{"frame": 9, "bone": "foot.r"}],
     "data": {"kind": "air", "total": 36, "landingLag": 11, "autoCancel": [2, 28], "events": [fx(9, "echoRing", -6.6, 6.2, 7)],
              "boxes": [box(None, 9, 12, 4.4, 13, 145, 34, 96, x=-6.2, y=6.2), box(None, 9, 12, 3.4, 10, 145, 34, 90, x=-2.4, y=6.0)]}},
    # (the game turns the whole body over: the move's viewFlip; the leg kicks "down" from the hip as he hangs upside down)
    {"move": "uair", "clip": "Echo_Air_U", "frames": 35, "air": True, "smooth": False,
     "keys": [(4, J(body(0, 0, chest=(6, 0, 0), head=(-10, 0, 0)), TUCK, TUCKARMS, wings(-2, 20), ears(-6)), "out"),
              (10, J(leg_r=FR(0.13, 0.105, -0.13, 30)), "in"), (15, J(leg_r=FR(0.12, 0.105, -0.13, 30))),
              (21, J(leg_r=FR(0.28, 0.40, -0.15, 20)), "inout"), (28, AIR, "out")],
     "hits": [],
     "data": {"kind": "air", "total": 34, "landingLag": 9, "autoCancel": [2, 26], "viewFlip": {"from": 2, "to": 23, "turns": 1}, "events": [fx(10, "echoCrescentUp", 0, 14, 8)],
              "boxes": [box(None, 9, 14, 4.4, 10, 85, 38, 92, x=0.5, y=18.0), box(None, 9, 14, 4.0, 8, 85, 38, 88, x=0.8, y=13.0)]}},
    {"move": "dair", "clip": "Echo_Air_D", "frames": 47, "air": True,
     "keys": [(8, J(body(0, 8, chest=(2, 0, 0), head=(6, 0, 0)), TUCK, wings(88, 46, 6), ears(-6), arm_r=R(0.24, 0.94, -0.30, pole=(-0.2, -1, -0.5)), arm_l=L(0.26, 0.95, 0.30, pole=(-0.2, -1, 0.5))), "out"),
              (13, J(body(0, 2, chest=(0, 0, 0), head=(12, 0, 0)), wings(84, 58, -6), ears(-20), scarf(40), leg_r=FR(0.13, 0.115, -0.09, 6), leg_l=FL(0.13, 0.115, 0.09, 6)), "in"),
              (36, {}), (46, AIR, "inout")],
     "hits": [{"frame": 13, "bone": "foot.r"}],
     "data": {"kind": "air", "total": 46, "landingLag": 16, "autoCancel": [1, 1], "landMove": "dairLand",
              "events": [{"f": 1, "t": "vel", "x": 0.0, "y": 0.6}, {"f": 1, "t": "gravity", "v": 0.2}, {"f": 12, "t": "vel", "y": -3.6}, {"f": 12, "t": "gravity", "v": 1.2}, {"f": 38, "t": "gravity", "v": 1}, fx(13, "echoSlip", 0, 2, 7), fx(20, "echoSlip", 0, 2, 7), fx(27, "echoSlip", 0, 2, 7)],
              "boxes": [box(None, 13, 17, 4.0, 13, 270, 26, 78, x=0.6, y=0.6), box(None, 18, 36, 3.6, 10, 285, 28, 70, x=0.6, y=0.8)]}},
]
LANDED = J(body(-0.205, 18, chest=(8, 0, 0), head=(-20, 0, 0)), STAND, wings(66, 44, 4), ears(12), scarf(-18), arm_r=R(0.20, 0.58, -0.38), arm_l=L(0.22, 0.60, 0.38))
MOVES += [
    {"move": "dairLand", "clip": "Echo_Air_D_Land", "frames": 23, "from_stance": False, "keys": [(0, J(LANDED, body(-0.12, 10, head=(-8, 0, 0)))), (2, LANDED, "out"), (8, {})],
     "data": {"kind": "ground", "total": 22, "events": [fx(1, "echoFloor", 0, 0.3, 11)], "boxes": [box(None, 1, 3, 3.6, 5, 60, 50, 50, x=5.0, y=1.8), box(None, 1, 3, 3.6, 5, 120, 50, 50, x=-5.0, y=1.8)]}},
]

# --- specials -----------------------------------------------------------------------------------------------------------------
CROSSED = {"arm.r": R(0.42, 0.90, 0.08, (-40, 0, 0), pole=(-0.2, -1, -0.8)), "arm.l": L(0.48, 0.96, -0.08, (-40, 0, 0), pole=(-0.2, -1, 0.8))}
TPOSE = {"arm.r": R(0.13, 0.95, -0.66, pole=(-0.6, -0.8, -0.1)), "arm.l": L(0.13, 0.95, 0.66, pole=(-0.6, -0.8, 0.1))}
WIDE = {"leg.l": FL(0.08, 0.12, 0.30), "leg.r": FR(0.04, 0.12, -0.30)}
MOVES += [
    # held (up to 5 seconds at frame 10), then both arms snap out level: a beam each way
    {"move": "nspecial", "clip": "Echo_Resonance", "frames": 47,
     "keys": [(7, J(body(-0.08, 10, chest=(8, 0, 0), head=(-14, 0, 0)), WIDE, CROSSED, wings(4, 20), ears(-20), scarf(-4)), "out"),
              (10, {}),
              (15, J(body(-0.03, -4, chest=(-8, 0, 0), head=(8, 0, 0)), TPOSE, wings(28, 34, 6), ears(-12), scarf(26)), "in"),
              (28, J(arm_r=R(0.13, 0.93, -0.65, pole=(-0.6, -0.8, -0.1)), arm_l=L(0.13, 0.93, 0.65, pole=(-0.6, -0.8, 0.1)))),
              (38, J(body(-0.05, 5, head=(-5, 0, 0)), STAND, wings(6, 14), ears(4), arm_r=R(0.24, 0.62, -0.34), arm_l=L(0.28, 0.66, 0.34)), "inout")],
     "data": {"kind": "special", "total": 46, "landingLag": 10, "airDrift": 0.4, "charge": {"frame": 10, "max": 300}, "animAt": 15,
              "events": [{"f": 1, "t": "fallCap", "v": 0.35}, fx(2, "echoGather", 1.5, 8.5, 9), fx(15, "echoTwin", 0, 8.4, 9), {"f": 15, "t": "proj", "id": "sonicBeam", "x": 6.5, "y": 8.4}, {"f": 15, "t": "proj", "id": "sonicBeam", "x": 6.5, "y": 8.4, "flip": True}],
              "boxes": []}},
    # the sonar disc, flicked off the right gauntlet across his chest
    {"move": "sspecial", "clip": "Echo_Sonar_Disc", "frames": 39,
     "keys": [(8, J(body(-0.08, 6, -20, chest=(0, -22, 0), look=(2, 0)), STEP_L, wings(6, 18), ears(6), arm_r=R(0.00, 0.80, -0.50, pole=(-1, -0.3, -0.4)), arm_l=L(0.46, 0.84, 0.20)), "out"),
              (13, J(body(-0.09, 12, 18, chest=(4, 22, 0), look=(2, 0)), wings(12, 24), ears(-6), scarf(20), arm_r=R(0.56, 0.84, 0.02, pole=(0, -1, -0.8)), arm_l=L(0.10, 0.72, 0.36, pole=(-1, 0, 0.5))), "in"),
              (20, J(body(-0.09, 12, 28, chest=(4, 26, 0), look=(2, -2)), arm_r=R(0.42, 0.88, 0.22, pole=(0, -1, -0.8)))),
              (30, J(body(-0.05, 7, head=(-6, 0, 0)), STAND, wings(4), ears(4), arm_r=GR, arm_l=GL), "inout")],
     "data": {"kind": "special", "total": 38, "landingLag": 10, "airDrift": 0.6, "animAt": 13, "oneOut": "sonarDisc",
              "events": [{"f": 1, "t": "fallCap", "v": 0.7}, fx(13, "echoSpark", 7, 7.6, 3), {"f": 13, "t": "proj", "id": "sonarDisc", "x": 7, "y": 7.4}], "boxes": []}},
    # Up special: wings sweep down, legs straight, a sonic clap under his boots; at the top he hangs on fluttering wings
    {"move": "uspecial", "clip": "Echo_Sonic_Ascent", "frames": 41, "air": True,
     "keys": [(7, J(body(-0.10, 12, chest=(8, 0, 0), head=(-20, 0, 0)), TUCK, wings(100, 42, 12), ears(6), arm_r=R(0.30, 0.74, -0.18), arm_l=L(0.33, 0.77, 0.18)), "out"),
              (11, J(body(0.02, -4, chest=(-4, 0, 0), head=(-8, 0, 0)), wings(8, 14, -16), ears(-26), scarf(34), arm_r=R(0.16, 0.54, -0.36), arm_l=L(0.18, 0.55, 0.36), leg_r=FR(0.12, 0.105, -0.10, 40), leg_l=FL(0.12, 0.105, 0.10, 40)), "in"),
              (22, {}),
              (32, J(FALL, wings(62, 26, 12)), "inout"), (40, J(wings(74, 28, 16)))],
     "data": {"kind": "special", "total": 40, "helpless": True, "airDrift": 0.8, "ledgeGrabFrom": 16, "landingLag": 18, "animAt": 11,
              "events": [{"f": 1, "t": "vel", "x": 0, "y": 0}, {"f": 1, "t": "gravity", "v": 0.1}, {"f": 11, "t": "vel", "y": 3.15}, {"f": 11, "t": "gravity", "v": 1}, fx(11, "echoDown", 0, 0, 14), fx(16, "echoSlip", 0, 2, 7), fx(21, "echoSlip", 0, 2, 6)],
              "boxes": [box(None, 11, 13, 5.0, 7, 361, 62, 60, x=4.5, y=-1.0, dir="pos"), box(None, 11, 13, 5.0, 7, 361, 62, 60, x=-4.5, y=-1.0, dir="pos"), box(None, 14, 20, 3.8, 4, 80, 55, 40, x=0, y=8)]}},
    # Down special: a short hop, a hang at the top, then straight down heels first (the slam is dspecialLand)
    {"move": "dspecial", "clip": "Echo_Thunder_Drop", "frames": 61, "air": True,
     "keys": [(4, J(body(-0.18, 20, chest=(8, 0, 0), head=(-20, 0, 0)), STAND, wings(80, 40, 10), arm_r=R(0.24, 0.60, -0.32), arm_l=L(0.26, 0.62, 0.32)), "out"),
              (8, J(body(0, 0, head=(-6, 0, 0)), wings(14, 12, -16), ears(4), scarf(20), leg_r=FR(0.18, 0.22, -0.16, 24), leg_l=FL(0.14, 0.20, 0.16, 24)), "in"),
              (16, J(body(0, 24, chest=(8, 0, 0), head=(-12, 0, 0)), TUCK, wings(104, 44, 12), ears(-8), arm_r=R(0.34, 0.80, -0.14), arm_l=L(0.37, 0.84, 0.14)), "out"),
              (19, {}),
              (22, J(body(0, -2, chest=(0, 0, 0), head=(14, 0, 0)), wings(86, 60, -8), ears(-26), scarf(42), leg_r=FR(0.14, 0.11, -0.10, -14), leg_l=FL(0.14, 0.11, 0.10, -14), arm_r=R(0.28, 0.80, -0.16), arm_l=L(0.31, 0.83, 0.16)), "in"),
              (60, {})],
     "sheet": [4, 8, 16, 22, 60],
     "data": {"kind": "special", "total": 60, "landMove": "dspecialLand", "airDrift": 0.25, "animAt": 22,
              "events": [{"f": 5, "t": "vel", "x": 0, "y": 1.9}, {"f": 15, "t": "vel", "x": 0, "y": 0}, {"f": 15, "t": "gravity", "v": 0}, {"f": 21, "t": "vel", "x": 0, "y": -4.6}, {"f": 21, "t": "gravity", "v": 1}, fx(22, "echoSlip", 0, 2, 8), fx(27, "echoSlip", 0, 2, 8), fx(32, "echoSlip", 0, 2, 8)],
              "boxes": [box(None, 22, 58, 4.0, 12, 280, 34, 74, x=0.4, y=1.0)]}},
    {"move": "dspecialLand", "clip": "Echo_Thunder_Drop_Land", "frames": 33, "from_stance": False,
     "keys": [(0, J(LANDED, body(-0.12, 12, head=(-10, 0, 0)))), (3, J(LANDED, body(-0.215, 26, chest=(12, 0, 0), head=(-30, 0, 0)), WIDE, wings(58, 48, 0), ears(16), scarf(-24)), "out"), (14, {})],
     "data": {"kind": "special", "total": 32, "events": [fx(1, "echoFloor", 0, 0.3, 20), fx(6, "echoFloor", 0, 0.3, 14)],
              "boxes": [box(None, 1, 4, 4.6, 11, 60, 58, 68, x=6, y=2.0, dir="pos"), box(None, 1, 4, 4.6, 11, 60, 58, 68, x=-6, y=2.0, dir="pos"), box(None, 4, 7, 4.0, 8, 55, 52, 60, x=12.5, y=1.8, dir="pos"), box(None, 4, 7, 4.0, 8, 55, 52, 60, x=-12.5, y=1.8, dir="pos")]}},
]

# --- grabs and throws -----------------------------------------------------------------------------------------------------------
HOLD = J(body(-0.05, 7, 6, chest=(2, 6, 0), look=(2, 0)), STEP_L, wings(6, 16), ears(6), scarf(0),
         arm_r=R(0.50, 0.74, -0.10, pole=(-0.4, -1, -0.8)), arm_l=L(0.32, 0.88, 0.14))
HOLD2 = J(HOLD, body(-0.06, 8, 6, chest=(3, 6, 0), look=(4, 0)), wings(9, 17, 2), arm_r=R(0.49, 0.72, -0.10, pole=(-0.4, -1, -0.8)))


def gbox(s, e, x, y, r): return box(None, s, e, r, 0, 0, 0, 0, x=x, y=y, type="grab")


def throw(frame, dmg, angle, bkb, kbg, x, y): return {"frame": frame, "dmg": dmg, "angle": angle, "bkb": bkb, "kbg": kbg, "releaseX": x, "releaseY": y}


MOVES += [
    {"move": "grab", "clip": "Echo_Grab", "frames": 33,
     "keys": [(4, J(body(-0.08, 2, -14, chest=(-2, -12, 0), look=(2, 0)), WIDE, wings(8, 22), ears(10), arm_r=R(0.02, 0.70, -0.38, pole=(-1, 0, -0.4)), arm_l=L(0.06, 0.72, 0.38, pole=(-1, 0, 0.4))), "out"),
              (8, J(body(-0.10, 15, 20, chest=(4, 18, 0), look=(4, 0)), STEP_L, ears(4), scarf(18), arm_r=R(0.62, 0.88, -0.10, pole=(0, -1, -0.8)), arm_l=L(0.12, 0.74, 0.36, pole=(-1, 0, 0.5))), "in"),
              (15, J(arm_r=R(0.60, 0.86, -0.11, pole=(0, -1, -0.8)))),
              (24, J(body(-0.05, 7, head=(-6, 0, 0)), STAND, wings(4), arm_r=GR, arm_l=GL), "inout")],
     "data": {"kind": "grab", "total": 32, "events": [fx(8, "echoTether", 6, 8, 7)], "boxes": [gbox(8, 10, 8.5, 7.8, 4.4), gbox(8, 10, 4.6, 7.4, 3.8)]}},
    {"move": "dashGrab", "clip": "Echo_Grab_Dash", "frames": 41,
     "keys": [(0, J(RUNPOSE, FEET)),
              (5, J(body(-0.14, 24, -14, chest=(4, -12, 0), look=(4, 0)), ears(-20), wings(4, 30), leg_l=FL(0.32, 0.12, 0.19), leg_r=FR(-0.10, 0.12, -0.22), arm_r=R(0.06, 0.62, -0.38, pole=(-1, 0, -0.4)), arm_l=L(-0.10, 0.62, 0.40, pole=(-1, 0, 0.4))), "out"),
              (10, J(body(-0.16, 28, 20, chest=(6, 16, 0), look=(4, 0)), scarf(26), arm_r=R(0.68, 0.76, -0.10, pole=(0, -1, -0.8)), arm_l=L(-0.08, 0.66, 0.38, pole=(-1, 0, 0.4))), "in"),
              (18, J(arm_r=R(0.64, 0.72, -0.12, pole=(0, -1, -0.8)))),
              (28, J(body(-0.12, 22, 4, chest=(6, 0, 0), look=(8, 0)), arm_r=R(0.34, 0.52, -0.32), arm_l=L(0.20, 0.52, 0.36)), "out")],
     "data": {"kind": "grab", "total": 40, "slide": True, "events": [fx(10, "echoTether", 6, 7.2, 9)], "boxes": [gbox(10, 12, 10.5, 7.2, 4.6), gbox(10, 12, 6.0, 7.0, 3.9)]}},
    # (the game swings the whole body round as he turns: the clip plants, dips and reaches)
    {"move": "pivotGrab", "clip": "Echo_Grab_Pivot", "frames": 37, "smooth": False,
     "keys": [(0, J(RUNPOSE, FEET)),
              (3, J(body(-0.12, 14, -10, chest=(4, -6, 0), look=(4, 0)), FEET, arm_r=R(-0.02, 0.56, -0.44, pole=(-1, -0.1, -0.6)), arm_l=L(0.20, 0.62, 0.36, pole=(-0.6, -0.4, 1))), "inout"),
              (6, J(body(-0.14, 10, -24, chest=(0, -14, 0), look=(4, 0)), FEET, ears(0, 16), wings(22, 26), arm_r=R(0.04, 0.76, -0.50, pole=(-1, -0.3, -0.4)), arm_l=L(0.40, 0.80, 0.20)), "inout"),
              (10, J(body(-0.16, 20, 16, chest=(4, 18, 0), look=(4, 0)), ears(6), STEP_L, wings(12, 22), scarf(24), arm_r=R(0.64, 0.80, -0.08, pole=(0, -1, -0.8)), arm_l=L(0.28, 0.82, 0.20)), "in"),
              (17, J(arm_r=R(0.61, 0.78, -0.10, pole=(0, -1, -0.8)))),
              (27, J(body(-0.05, 7, head=(-6, 0, 0)), STAND, wings(4), arm_r=GR, arm_l=GL), "inout")],
     "data": {"kind": "grab", "total": 36, "events": [fx(10, "echoTether", 6, 7.6, 9)], "boxes": [gbox(10, 12, 10.0, 7.6, 4.8), gbox(10, 12, 5.4, 7.2, 3.9)]}},
    {"move": "grabHold", "state": ["grabHold"], "clip": "Echo_Grab_Hold", "frames": 41, "loop": True, "keys": [(0, HOLD), (20, HOLD2), (40, HOLD)]},
    {"move": "pummel", "clip": "Echo_Pummel", "frames": 20, "from_stance": False,
     "keys": [(0, HOLD), (4, J(body(-0.04, -2, 28, chest=(0, 20, 0), look=(2, 0)), arm_l=L(0.02, 0.72, 0.34, pole=(-1, -0.2, 0.4))), "out"),
              (7, J(body(-0.07, 13, -8, chest=(4, -10, 0), look=(4, 0)), scarf(12), arm_l=L(0.58, 0.68, 0.10, pole=(0, -1, 0.8))), "in"), (10, {}), (19, HOLD, "inout")],
     "stance_end": False, "recover": False,
     "data": {"kind": "pummel", "total": 19, "pummel": {"frame": 7, "dmg": 1.8}, "events": [fx(7, "echoSpark", 7, 6.6, 3)]}},
    {"move": "fthrow", "clip": "Echo_Throw_F", "frames": 41, "from_stance": False,
     "keys": [(0, HOLD), (9, J(body(-0.08, 4, -24, chest=(0, -20, 0), look=(4, 0)), WIDE, arm_r=R(0.10, 0.74, -0.38, pole=(-1, 0, -0.4)), arm_l=L(0.20, 0.80, 0.22)), "out"),
              (15, J(body(-0.10, 18, chest=(8, 0, 0), head=(-22, 0, 0)), wings(24, 40), ears(-12), scarf(26), leg_l=FL(0.34, 0.12, 0.19), leg_r=FR(-0.10, 0.12, -0.22), arm_r=R(0.64, 0.88, -0.13, (-60, 0, 0), pole=(0, -0.6, -1)), arm_l=L(0.64, 0.88, 0.13, (-60, 0, 0), pole=(0, -0.6, 1))), "in"),
              (24, {}), (33, J(body(-0.05, 8, head=(-6, 0, 0)), STAND, wings(6), arm_r=GR, arm_l=GL), "inout")],
     "data": {"kind": "throw", "total": 40, "hold": [{"f": 1, "x": 7, "y": 6.6, "vh": -0.5}, {"f": 9, "x": 5.0, "y": 7.0, "vh": -0.5}, {"f": 15, "x": 8.5, "y": 8.0, "vh": -0.5}], "throw": throw(15, 9, 38, 68, 64, 9.5, 8.0), "events": [fx(15, "echoCone", 5.5, 8.0, 13)]}},
    # the game turns the whole body round on frame 7 (the view swings him about over the next few frames), them still in his grip
    {"move": "bthrow", "clip": "Echo_Throw_B", "frames": 45, "from_stance": False, "smooth": False,
     "keys": [(0, HOLD), (7, J(body(-0.09, 6, 10, chest=(0, 8, 0), head=(-4, 0, 0)), STEP_L, arm_r=R(0.44, 0.76, -0.14), arm_l=L(0.32, 0.82, 0.18)), "out"),
              (15, J(body(-0.10, 14, 10, chest=(4, 14, 0), look=(4, 0)), wings(48, 22, 12), ears(8, 10), scarf(26), STEP_L, arm_r=R(0.62, 0.88, -0.08, pole=(0, -1, -0.8)), arm_l=L(0.24, 0.80, 0.24)), "in"),
              (25, J(wings(22, 22))), (35, J(body(-0.05, 7, head=(-6, 0, 0)), STAND, wings(6), ears(4), arm_r=GR, arm_l=GL), "inout")],
     "data": {"kind": "throw", "total": 44, "hold": [{"f": 1, "x": 7, "y": 6.6, "vh": -0.5}, {"f": 6, "x": 6.8, "y": 7.0, "vh": -0.5}, {"f": 7, "x": -5.0, "y": 7.6, "vh": -0.5}, {"f": 15, "x": 8.0, "y": 8.4, "vh": -0.5}], "throw": throw(15, 10, 42, 66, 72, 9.5, 8.6), "events": [{"f": 7, "t": "turnAround"}, fx(15, "echoCone", 5.5, 8.4, 11)]}},
    {"move": "uthrow", "clip": "Echo_Throw_U", "frames": 43, "from_stance": False,
     "keys": [(0, HOLD), (9, J(body(-0.20, 20, chest=(8, 0, 0), head=(-22, 0, 0)), STAND, wings(-4, 10), arm_r=R(0.36, 0.52, -0.20), arm_l=L(0.38, 0.54, 0.20)), "out"),
              (15, J(body(0.03, -5, chest=(-6, 0, 0), head=(-20, 0, 0)), FEET, wings(30, 22, 8), ears(8), scarf(-20), arm_r=R(0.20, 1.30, -0.42, pole=(-0.2, -1, -1)), arm_l=L(0.20, 1.30, 0.42, pole=(-0.2, -1, 1))), "in"),
              (25, {}), (35, J(body(-0.05, 7, head=(-6, 0, 0)), STAND, wings(6), arm_r=GR, arm_l=GL), "inout")],
     "data": {"kind": "throw", "total": 42, "hold": [{"f": 1, "x": 7, "y": 6.6, "vh": -0.5}, {"f": 9, "x": 5.0, "y": 5.5, "vh": -0.5}, {"f": 15, "x": 3.0, "y": 16.0, "vh": -0.4}], "throw": throw(15, 7, 88, 74, 58, 2.5, 17), "events": [fx(15, "echoPillar", 2, 8, 26)]}},
    {"move": "dthrow", "clip": "Echo_Throw_D", "frames": 43, "from_stance": False,
     "keys": [(0, HOLD), (9, J(body(0.0, -6, 8, chest=(-6, 8, 0), look=(-4, 0)), arm_r=R(0.38, 1.24, -0.18, pole=(0.3, -1, -0.8)), arm_l=L(0.28, 0.80, 0.22)), "out"),
              (16, J(body(-0.18, 32, 14, chest=(12, 12, 0), look=(16, 0)), STEP_L, wings(30, 34, 6), ears(-8), scarf(28), arm_r=R(0.56, 0.30, -0.12, pole=(-0.4, -0.2, -1)), arm_l=L(0.44, 0.62, 0.32)), "in"),
              (25, {}), (35, J(body(-0.06, 9, head=(-8, 0, 0)), STAND, wings(6), arm_r=GR, arm_l=GL), "inout")],
     "data": {"kind": "throw", "total": 42, "hold": [{"f": 1, "x": 7, "y": 6.6, "vh": -0.5}, {"f": 9, "x": 5.5, "y": 14, "vh": -0.5}, {"f": 16, "x": 8.0, "y": 1.0, "vh": 0}], "throw": throw(16, 6, 74, 62, 38, 8, 1.4), "events": [fx(16, "echoFloor", 8, 0.3, 9)]}},
]

# --- lying down, getting up ---------------------------------------------------------------------------------------------------------
BACK = J(body(-0.285, -86, chest=(8, 0, 0), head=(16, 0, 0)), wings(34, -6), ears(-20), scarf(0),
         arm_r=R(0.10, 0.72, -0.42, pole=(-0.6, 0, -1), rel=1), arm_l=L(0.10, 0.72, 0.42, pole=(-0.6, 0, 1), rel=1),
         leg_r=FR(0.20, 0.13, -0.19, 0, rel=1), leg_l=FL(0.16, 0.13, 0.19, 0, rel=1))
SEATED = J(body(-0.36, -24, chest=(16, 0, 0), head=(12, 0, 0)), wings(26, 20), ears(-14, 6), scarf(6),
           arm_r=R(-0.24, 0.24, -0.34, pole=(-1, 0.4, -0.4)), arm_l=L(-0.24, 0.24, 0.34, pole=(-1, 0.4, 0.4)),
           leg_r=FR(0.50, 0.12, -0.20, -6), leg_l=FL(0.44, 0.12, 0.20, -6))
RISE = J(body(-0.18, 24, chest=(10, 0, 0), head=(-24, 0, 0)), STAND, wings(14, 20), ears(0), arm_r=R(0.28, 0.54, -0.32), arm_l=L(0.32, 0.58, 0.32))
MOVES += [
    {"move": "lie", "state": ["lie"], "clip": "Echo_Lie", "frames": 61, "loop": True, "keys": [(0, BACK), (30, J(BACK, chest={"rot": (12, 0, 0)})), (60, BACK)]},
    {"move": "lieFaceDown", "state": ["lieFaceDown"], "clip": "Echo_Lie_Down", "frames": 61, "loop": True, "keys": [(0, BELLY), (30, J(BELLY, chest={"rot": (-6, 0, 0)})), (60, BELLY)]},
    {"move": "lieDown", "state": ["lieDown"], "clip": "Echo_Lie_Fall", "frames": 27, "from_stance": False, "recover": False, "smooth": False,
     "keys": [(0, J(body(-0.10, -30, chest=(6, 0, 0), head=(14, 0, 0)), WIDE, wings(50, 0), arm_r=R(0.20, 0.96, -0.52), arm_l=L(0.20, 0.96, 0.52))),
              (8, J(BACK, body(-0.33, -70, chest=(12, 0, 0), head=(24, 0, 0)), wings(60, -6)), "in"), (13, J(BACK, body(-0.27, -84, chest=(8, 0, 0), head=(18, 0, 0))), "out"), (18, BACK, "in"), (26, BACK)]},
    {"move": "getUp", "state": ["getUp"], "clip": "Echo_Get_Up", "frames": 27, "from_stance": False, "keys": [(0, BACK), (9, SEATED, "inout"), (17, RISE, "inout"), (26, STANCE, "out")]},
    {"move": "getUpDown", "state": ["getUpDown"], "clip": "Echo_Get_Up_Down", "frames": 27, "from_stance": False, "keys": [(0, BELLY), (5, UNDER, "inout"), (11, PUSHUP, "inout"), (17, RISE, "inout"), (26, STANCE, "out")]},
    {"move": "getUpTrip", "state": ["getUpTrip"], "clip": "Echo_Get_Up_Trip", "frames": 23, "from_stance": False, "keys": [(0, SEATED), (12, RISE, "inout"), (22, STANCE, "out")]},
    # Wing-Flare Kick: rocked onto his shoulders, both boots scissoring low, front and back
    {"move": "getupAttack", "clip": "Echo_Getup_Kick", "frames": 41, "from_stance": False, "smooth": False,
     "keys": [(0, BACK), (6, J(BACK, body(-0.27, -104, chest=(26, 0, 0), head=(30, 0, 0)), wings(60, -4, 10), leg_r=FR(0.36, 0.40, -0.14, 0, rel=1), leg_l=FL(0.34, 0.38, 0.14, 0, rel=1)), "out"),
              (13, J(body(-0.17, -118, chest=(34, 0, 0), head=(30, 0, 0)), wings(80, -4, 14), leg_r=FR(0.54, 0.40, -0.16, 0, rel=1), leg_l=FL(-0.22, 0.30, 0.18, 0, rel=1, pole=(0.4, -1, 0.2))), "in"),
              (18, J(leg_r=FR(-0.20, 0.30, -0.18, 0, rel=1, pole=(0.4, -1, -0.2)), leg_l=FL(0.54, 0.40, 0.16, 0, rel=1)), "inout"),
              (26, J(SEATED, body(-0.33, -14, chest=(24, 0, 0), head=(0, 0, 0))), "inout"), (33, RISE, "out"), (40, STANCE, "inout")],
     "data": {"kind": "ground", "total": 40, "intangible": [1, 18], "events": [fx(13, "echoRing", 6.5, 3, 5), fx(13, "echoRing", -6.5, 3, 5)], "boxes": [box(None, 13, 18, 4.8, 7, 361, 52, 50, x=6.5, y=3.4), box(None, 13, 18, 4.8, 7, 361, 52, 50, x=-6.5, y=3.4, dir="pos")]}},
    # Spin-Pulse Pushup: hips snapped up off a pushup, a pulse from the belt buckle all round
    {"move": "getupAttackDown", "clip": "Echo_Getup_Pulse", "frames": 39, "from_stance": False,
     "keys": [(0, BELLY), (5, UNDER, "out"),
              (12, J(body(-0.02, 74, chest=(6, 0, 0), head=(-50, 0, 0)), wings(66, 0, 14), ears(-8), scarf(16), arm_r=R(0.62, 0.18, -0.26, pole=(-1, 0.4, -0.6)), arm_l=L(0.62, 0.18, 0.26, pole=(-1, 0.4, 0.6)), leg_r=FR(-0.22, 0.16, -0.20, 4), leg_l=FL(-0.18, 0.16, 0.20, 4)), "in"),
              (17, {}), (24, J(body(0.12, 22, chest=(6, 0, 0), head=(-20, 0, 0)), wings(56, 24, 10), arm_r=R(0.30, 0.62, -0.32), arm_l=L(0.32, 0.64, 0.32), leg_r=FR(0.24, 0.44, -0.16, 10), leg_l=FL(0.22, 0.42, 0.16, 10)), "out"),
              (31, RISE, "in"), (38, STANCE, "out")],
     "data": {"kind": "ground", "total": 38, "intangible": [1, 16], "events": [fx(12, "echoFloor", 0, 3, 13)], "boxes": [box(None, 12, 16, 4.8, 7, 361, 52, 50, x=6.5, y=3.2), box(None, 12, 16, 4.8, 7, 361, 52, 50, x=-6.5, y=3.2, dir="pos")]}},
    # Scramble Swipe: off one hand from sitting, a right backhand across the front
    {"move": "getupAttackTrip", "clip": "Echo_Getup_Swipe", "frames": 35, "from_stance": False,
     "keys": [(0, SEATED), (6, J(SEATED, body(-0.34, -8, 26, chest=(10, 24, 0), look=(0, 0)), arm_r=R(0.34, 0.62, 0.14, pole=(0, -0.6, -1))), "out"),
              (11, J(body(-0.30, 6, -18, chest=(10, -20, 0), look=(2, 0)), wings(34, 14), scarf(16), arm_r=R(0.50, 0.60, -0.34, pole=(-0.2, -0.4, -1))), "in"),
              (15, J(body(-0.28, 8, -30, chest=(10, -26, 0), look=(2, 0)), arm_r=R(0.22, 0.60, -0.56, pole=(-0.6, -0.4, -1)))),
              (25, RISE, "inout"), (34, STANCE, "out")],
     "data": {"kind": "ground", "total": 34, "intangible": [1, 14], "events": [fx(11, "echoArcLow", 6.5, 4.4, 6)], "boxes": [box(None, 11, 14, 4.6, 6, 361, 52, 46, x=6.6, y=4.6), box(None, 11, 14, 3.8, 6, 361, 52, 46, x=2.0, y=4.6)]}},
]

# --- the ledge ------------------------------------------------------------------------------------------------------------------------
HANG = J(body(0, -4, chest=(-4, 0, 0), head=(-14, 0, 0)), wings(18, 14), ears(6), scarf(0),
         arm_r=R(0.38, 1.28, -0.24, pole=(-0.2, -1, -1)), arm_l=L(0.38, 1.28, 0.24, pole=(-0.2, -1, 1)), leg_r=FR(0.18, 0.18, -0.16, 22), leg_l=FL(0.08, 0.13, 0.16, 28))
HANG2 = J(HANG, body(-0.01, -2, chest=(-3, 0, 0), head=(-15, 0, 0)), wings(26, 16, 4), leg_r=FR(0.12, 0.14, -0.16, 28), leg_l=FL(0.14, 0.17, 0.16, 22))
MOVES += [
    {"move": "hang", "state": ["hang", "ledgeWait"], "clip": "Echo_Hang", "frames": 41, "loop": True, "air": True, "keys": [(0, HANG), (20, HANG2), (40, HANG)]},
    {"move": "ledgeAttack", "clip": "Echo_Ledge_Claw", "frames": 45, "from_stance": False, "smooth": False,
     "keys": [(0, J(body(-0.18, 60, chest=(12, 0, 0), head=(-20, 0, 0)), wings(-2, 20), ears(-16), arm_r=R(0.82, 0.24, -0.26), arm_l=L(0.82, 0.24, 0.26), leg_r=FR(0.10, 0.26, -0.18, 10), leg_l=FL(0.08, 0.26, 0.18, 10))),
              (11, J(body(-0.19, 26, 24, chest=(10, 20, 0), look=(4, 0)), STAND, arm_r=R(0.30, 1.16, 0.02, pole=(0.2, -0.6, -1)), arm_l=L(0.30, 0.60, 0.30)), "inout"),
              (17, J(body(-0.18, 34, -22, chest=(12, -24, 0), look=(6, 0)), STEP_L, scarf(24), arm_r=R(0.48, 0.44, -0.42, pole=(-0.2, -0.4, -1)), arm_l=L(0.26, 0.62, 0.34)), "inout"),
              (24, {}), (36, J(body(-0.05, 7, head=(-6, 0, 0)), STAND, wings(4), ears(4), arm_r=GR, arm_l=GL), "inout")],
     "hits": [{"frame": 17, "bone": "hand.r"}],
     "data": {"kind": "ground", "total": 44, "intangible": [1, 18], "animAt": 17, "events": [fx(17, "echoArc", 6.8, 6.0, 8)], "boxes": [box(None, 16, 19, 4.8, 9, 45, 80, 24, x=7.4, y=6.2), box(None, 16, 19, 4.0, 8, 45, 80, 24, x=4.0, y=7.0)]}},
]

# --- supers and the Final Smash ----------------------------------------------------------------------------------------------------------
def _snap(f, side):  # one gauntlet snapped straight out while the other loads
    y = 24 if side == "r" else -24
    out, back = (R(0.62, 0.92, -0.10, pole=(0, -1, -0.8)), L(0.10, 0.88, 0.32, pole=(-1, -0.3, 0.5))) if side == "r" else (R(0.10, 0.88, -0.32, pole=(-1, -0.3, -0.5)), L(0.62, 0.92, 0.10, pole=(0, -1, 0.8)))
    return (f, J(body(-0.09, 9, y, chest=(4, y * 0.8, 0), look=(2, 0)), WIDE, wings(14, 26), ears(-10), scarf(18), arm_r=out, arm_l=back), "in")


BEATS = (14, 20, 26, 32, 38, 44)
MOVES += [
    {"move": "super1", "clip": "Echo_Super_Barrage", "frames": 85, "smooth": False,
     "keys": [(8, J(body(-0.09, 4, chest=(-2, 0, 0), head=(-2, 0, 0)), WIDE, wings(10, 22), ears(6), arm_r=R(0.22, 0.98, -0.26, pole=(-0.6, -1, -0.5)), arm_l=L(0.24, 1.00, 0.26, pole=(-0.6, -1, 0.5))), "out")]
             + [_snap(f, "l" if i % 2 == 0 else "r") for i, f in enumerate(BEATS)]
             + [(54, J(body(-0.13, -6, chest=(-12, 0, 0), head=(12, 0, 0)), WIDE, wings(40, 40, 10), arm_r=R(0.06, 0.88, -0.40, pole=(-1, -0.3, -0.5)), arm_l=L(0.06, 0.88, 0.40, pole=(-1, -0.3, 0.5))), "out"),
                (60, J(body(-0.10, 18, chest=(10, 0, 0), head=(-24, 0, 0)), leg_l=FL(0.34, 0.12, 0.20), leg_r=FR(-0.10, 0.12, -0.24), arm_r=R(0.64, 0.90, -0.12, (-60, 0, 0), pole=(0, -0.6, -1)), arm_l=L(0.64, 0.90, 0.12, (-60, 0, 0), pole=(0, -0.6, 1))), "in"),
                (70, {})],
     "data": {"kind": "special", "total": 84, "landingLag": 10, "airDrift": 0.2, "animAt": 14,
              "events": [{"f": 1, "t": "fallCap", "v": 0.3}, fx(4, "echoGather", 2, 8.6, 8)] + [{"f": f, "t": "proj", "id": "barrageRing", "x": 7.5, "y": 8.4} for f in BEATS]
                        + [{"f": 60, "t": "proj", "id": "barrageWave", "x": 8, "y": 8.4}, fx(60, "echoBlast", 7, 8.4, 11)], "boxes": []}},
    {"move": "super2", "clip": "Echo_Super_Lockdown", "frames": 141, "air": True, "smooth": False,
     "keys": [(5, J(body(-0.18, 18, chest=(6, 0, 0), head=(-18, 0, 0)), STAND, wings(90, 40, 10)), "out"),
              (12, J(body(0, 2, chest=(-4, 0, 0), head=(-2, 0, 0)), TUCK, TPOSE, wings(60, 26, 14), ears(10), scarf(16)), "out")]
             + [k for f in (24, 44, 64) for k in ((f - 5, J(TUCK, CROSSED, body(0, 8, chest=(6, 0, 0), head=(-10, 0, 0)), wings(34, 26, 4)), "inout"), (f, J(TUCK, TPOSE, body(0, -4, chest=(-8, 0, 0), head=(6, 0, 0)), wings(66, 26, 16)), "in"), (f + 8, {}))]
             + [(80, J(body(0, 10, chest=(16, 0, 0), head=(10, 0, 0)), wings(0, 16), ears(-20), arm_r=R(0.40, 0.66, -0.16, rel=1), arm_l=L(0.42, 0.68, 0.16, rel=1), leg_r=FR(0.34, 0.42, -0.14, 20, rel=1), leg_l=FL(0.33, 0.40, 0.14, 20, rel=1)), "out"),
                (94, J(body(0, 380, chest=(12, 0, 0), head=(-10, 0, 0)), wings(70, 40, 6), arm_r=R(0.30, 1.24, -0.24, rel=1), arm_l=L(0.32, 1.26, 0.24, rel=1), leg_r=FR(0.20, 0.24, -0.18, 6, rel=1), leg_l=FL(0.18, 0.22, 0.18, 6, rel=1)), "linear"),
                (140, {})],
     "recover": False, "sheet": [5, 12, 19, 24, 44, 80, 84, 88, 94],
     "data": {"kind": "special", "total": 140, "airDrift": 0, "landMove": "super2Slam", "intangible": [1, 24], "animAt": 24,
              "events": [{"f": 1, "t": "vel", "x": 0, "y": 0}, {"f": 1, "t": "gravity", "v": 0}, {"f": 6, "t": "vel", "y": 1.5}, {"f": 14, "t": "vel", "x": 0, "y": 0}]
                        + [e for f in (24, 44, 64) for e in ({"f": f, "t": "proj", "id": "soundWall", "x": 7, "y": 4}, {"f": f, "t": "proj", "id": "soundWall", "x": 7, "y": 4, "flip": True}, fx(f, "echoTwin", 0, 8.4, 9))]
                        + [{"f": 82, "t": "vel", "y": 0.9}, {"f": 84, "t": "gravity", "v": 0.8}, {"f": 95, "t": "vel", "y": -4.2}, {"f": 95, "t": "gravity", "v": 1}], "boxes": []}},
    {"move": "super2Slam", "clip": "Echo_Super_Slam", "frames": 41, "from_stance": False,
     "keys": [(0, J(LANDED, body(-0.10, 16, head=(-10, 0, 0)), arm_r=R(0.44, 0.80, -0.16), arm_l=L(0.46, 0.82, 0.16))),
              (3, J(body(-0.20, 38, chest=(16, 0, 0), head=(-34, 0, 0)), WIDE, wings(70, 40, 6), ears(-12), scarf(-20), arm_r=R(0.50, 0.24, -0.12, pole=(-0.4, 0, -1)), arm_l=L(0.50, 0.24, 0.12, pole=(-0.4, 0, 1))), "in"), (16, {})],
     "data": {"kind": "special", "total": 40, "events": [fx(3, "echoFloor", 0, 0.3, 34), fx(6, "echoFloor", 0, 0.3, 24), fx(3, "echoPillar", 0, 2, 26)],
              "boxes": [box(None, 3, 8, 14.0, 16, 70, 70, 74, x=16, y=9, dir="pos"), box(None, 3, 8, 14.0, 16, 70, 70, 74, x=-16, y=9, dir="pos"), box(None, 3, 8, 14.0, 14, 74, 66, 70, x=40, y=9, dir="pos"), box(None, 3, 8, 14.0, 14, 74, 66, 70, x=-40, y=9, dir="pos")]}},
    # the Final Smash: curled up as every ring is drawn in, thrown wide open into the dome, the closing clap
    {"move": "breaker", "clip": "Echo_Final_Cataclysm", "frames": 151, "air": True, "smooth": False,
     "keys": [(5, J(body(-0.16, 16, chest=(6, 0, 0), head=(-18, 0, 0)), STAND, wings(80, 40, 10)), "out"),
              (16, J(body(0, 14, chest=(14, 0, 0), head=(2, 0, 0)), TUCK, wings(6, 16), ears(-16), scarf(-8), arm_r=R(0.40, 0.70, 0.08, pole=(-0.4, -1, -0.8)), arm_l=L(0.45, 0.76, -0.08, pole=(-0.4, -1, 0.8))), "inout"),
              (38, J(body(0, 20, chest=(18, 0, 0), head=(8, 0, 0)), wings(0, 14))),
              (41, J(body(0, 4, chest=(0, 0, 0), head=(-4, 0, 0)), wings(44, 13, 10), arm_r=R(0.34, 1.00, -0.40, pole=(-0.4, -1, -0.8)), arm_l=L(0.34, 1.00, 0.40, pole=(-0.4, -1, 0.8))), "inout"),
              (44, J(body(0, -12, chest=(-18, 0, 0), head=(-14, 0, 0)), wings(80, 12, 22), ears(12), scarf(30), arm_r=R(0.02, 1.26, -0.50, pole=(-0.4, -1, -0.8)), arm_l=L(0.02, 1.26, 0.50, pole=(-0.4, -1, 0.8)), leg_r=FR(0.08, 0.16, -0.22, 26), leg_l=FL(0.04, 0.15, 0.22, 26)), "inout")]
             + [(f, J(body(0, -12 + (3 if i % 2 else 0), chest=(-18 + (4 if i % 2 else 0), 0, 0), head=(-14, 0, 0)), wings(80 if i % 2 else 70, 12, 22))) for i, f in enumerate(range(54, 105, 10))]
             + [(112, J(body(0, -8, chest=(-20, 0, 0), head=(8, 0, 0)), wings(90, 24, 16), arm_r=R(-0.02, 1.06, -0.58, pole=(-0.6, -0.8, -0.2)), arm_l=L(-0.02, 1.06, 0.58, pole=(-0.6, -0.8, 0.2))), "out"),
                (118, J(body(0, 16, chest=(14, 0, 0), head=(-20, 0, 0)), wings(36, 40), ears(-16), scarf(34), arm_r=R(0.58, 0.84, -0.10, pole=(0, -0.2, -1)), arm_l=L(0.58, 0.84, 0.10, pole=(0, -0.2, 1))), "in"),
                (130, {}), (150, FALL, "inout")],
     "sheet": [5, 16, 38, 44, 74, 112, 118, 150],
     "data": {"kind": "special", "total": 150, "airDrift": 0, "intangible": [1, 150], "animAt": 44,
              "events": [{"f": 1, "t": "vel", "x": 0, "y": 0}, {"f": 1, "t": "gravity", "v": 0}, {"f": 6, "t": "vel", "y": 1.6}, {"f": 18, "t": "vel", "x": 0, "y": 0}, {"f": 132, "t": "gravity", "v": 0.35}]
                        + [fx(f, "echoGather", 0, 6.5, r) for f, r in ((14, 30), (22, 24), (30, 18))] + [fx(f, "echoDome", 0, 9, 46) for f in range(44, 113, 10)] + [fx(118, "echoBlast", 4, 8, 20), fx(118, "echoDome", 0, 9, 60)],
              "boxes": [box(None, 44, 110, 46.0, 2.5, 90, 4, 2, x=0, y=9, rehit=8, hold=9), box(None, 118, 122, 50.0, 18, 42, 78, 82, x=0, y=9, group=1, dir="pos")]}},
]

# --- emotes ------------------------------------------------------------------------------------------------------------------------------------
TAP = J(body(-0.03, 0, head=(-6, 0, 0)), STAND, wings(6), ears(12, 2), arm_r=R(0.36, 1.12, -0.24, pole=(0.2, -1, -0.9)), arm_l=L(0.36, 1.12, 0.24, pole=(0.2, -1, 0.9)))
OFF = J(TAP, arm_r=R(0.46, 1.06, -0.26, pole=(0.2, -1, -0.9)), arm_l=L(0.46, 1.06, 0.26, pole=(0.2, -1, 0.9)))
HIPS = J(body(-0.10, 14, chest=(8, 0, 0), head=(14, 0, 0)), WIDE, wings(6, 18), ears(2, 4), arm_r=R(0.16, 0.62, -0.38), arm_l=L(0.34, 0.64, 0.10, pole=(-0.6, -0.4, 1)))
BELT = J(HIPS, arm_l=L(0.33, 0.56, 0.02, pole=(-0.6, -0.4, 1)))
MOVES += [
    {"move": "tauntUp", "clip": "Echo_Emote_Goggles", "frames": 81,
     "keys": [(12, OFF, "inout"), (17, TAP, "in"), (22, OFF, "out"), (28, OFF), (33, TAP, "in"), (39, J(OFF, body(0.0, -8, chest=(-6, 0, 0), head=(-10, 0, 0)), ears(18, -2), wings(14, 18)), "out"), (60, {})],
     "data": {"kind": "ground", "total": 80, "events": [fx(17, "echoPing", 3.4, 12.6, 7), fx(33, "echoPing", 3.4, 12.6, 11)], "boxes": []}},
    {"move": "tauntDown", "clip": "Echo_Emote_Belt", "frames": 87,
     "keys": [(12, HIPS, "inout"), (18, BELT, "in"), (24, HIPS, "out"), (30, BELT, "in"), (36, HIPS, "out"), (42, BELT, "in"), (50, HIPS, "out"), (60, J(body(0.02, -6, chest=(-6, 0, 0), head=(-4, 0, 0)), WIDE, wings(34, 24, 8), ears(16), scarf(-10), arm_r=R(0.10, 0.66, -0.44), arm_l=L(0.12, 0.66, 0.44)), "in"), (70, {})],
     "data": {"kind": "ground", "total": 86, "events": [fx(f, "echoBars", 3.2, 5.6, 6) for f in (18, 30, 42)] + [fx(60, "echoRing", 1.0, 6.0, 9)], "boxes": []}},
    {"move": "tauntSide", "clip": "Echo_Emote_Flex", "frames": 87,
     "keys": [(14, J(body(-0.05, 6, -28, chest=(6, -6, 0), head=(6, 14, 0)), STAND, CROSSED, wings(-2, 16), ears(2)), "inout"),
              (26, J(wings(4, 18))), (33, J(body(0.0, -8, -28, chest=(-12, -6, 0), head=(-14, 14, 0)), wings(72, 10, 26), ears(16, -2), scarf(20)), "in"), (56, J(wings(66, 12, 24))), (68, J(body(-0.03, 4, -16, head=(-4, 10, 0)), wings(10, 16)), "inout")],
     "data": {"kind": "ground", "total": 86, "events": [fx(33, "echoShimmer", 0, 9, 12), fx(42, "echoShimmer", 0, 9, 13)], "boxes": []}},
    {"move": "tauntLeft", "clip": "Echo_Emote_Salute", "frames": 81,
     "keys": [(14, J(body(-0.03, 2, 10, chest=(0, 6, 0), look=(4, 0)), STAND, wings(6), ears(8), arm_l=L(0.18, 0.60, 0.33, pole=(-0.8, 0.2, 1)), arm_r=R(0.36, 1.13, -0.22, pole=(0.2, -1, -0.9))), "inout"),
              (24, {}), (30, J(body(-0.02, -2, 4, chest=(-4, 0, 0), look=(-8, 0)), arm_r=R(0.52, 1.24, -0.32, pole=(0.2, -1, -0.9))), "in"), (40, J(body(-0.02, 0, 4, look=(12, 0)))), (48, J(body(-0.02, 0, 4, look=(-4, 0)))), (60, {})],
     "data": {"kind": "ground", "total": 80, "events": [fx(30, "echoRadar", 0, 11, 16)], "boxes": []}},
]

# --- dodges: the Sonic Tuck Roll (a true somersault, the whole body turning) and the Phase-Shift Glide -----------------------------------------
BALL = {"arm.r": R(0.44, 0.60, -0.15, pole=(0, -0.4, -1), rel=1), "arm.l": L(0.46, 0.62, 0.15, pole=(0, -0.4, 1), rel=1),
        "leg.r": FR(0.42, 0.50, -0.13, 30, rel=1), "leg.l": FL(0.41, 0.48, 0.13, 30, rel=1)}


def tuck_roll(name, states, clip, frames, s, stance=True):
    f = frames - 1
    curl = dict(chest={"rot": (34, 0, 0)}, spine={"rot": (22, 0, 0)}, head={"rot": (26, 0, 0)})
    path = {45: -0.06, 90: 0.33, 135: 0.58, 180: 0.42, 225: 0.04, 270: -0.12}   # his hips over the floor as he goes over (head, then back)
    if s < 0: path = {360 - d: h for d, h in path.items()}
    up = dict(sorted((d, h) for d, h in path.items() if 60 < d < 320))
    keys = [(0, STANCE), (max(2, int(f * 0.14)), J(body(-0.20, 34 if s > 0 else -16), BALL, wings(-6, 14, -10), ears(-30), scarf(20), **curl), "out")]
    keys += [(int(f * (0.14 + 0.62 * (d - 30) / 340)), J(hips={"at": (0, up[d], 0), "rot": (s * d, 0, 0)}), "linear") for d in up]
    keys += [(int(f * 0.78), J(body(-0.20, s * 360 + 22, chest=(10, 0, 0), head=(-24, 0, 0), spine=(0, 0, 0)), arm_r=R(0.30, 0.60, -0.28, rel=1), arm_l=L(0.33, 0.62, 0.28, rel=1), leg_l=FL(0.15, 0.12, 0.21), leg_r=FR(0.00, 0.12, -0.21)), "linear"),
             (f, J(STANCE, body(-0.035, s * 360 + 6, -8, chest=(3, -6, 0), head=(-6, 12, 0), spine=(0, 0, 0))), "out")]
    return {"move": name, "state": states, "clip": clip, "frames": frames, "from_stance": False, "recover": False, "smooth": False, "contact": True, "keys": keys}


GLIDE = J(body(0, 26, chest=(4, 0, 0), head=(-22, 0, 0)), wings(62, 24, 18), ears(-12), scarf(26), arm_r=R(0.34, 0.80, -0.12), arm_l=L(0.37, 0.84, 0.12),
          leg_r=FR(0.28, 0.40, -0.14, 26), leg_l=FL(0.26, 0.38, 0.14, 26))
own = [
    tuck_roll("roll", ["roll"], "Echo_Tuck_Roll", 29, 1), tuck_roll("rollBack", ["rollBack"], "Echo_Tuck_Roll_Back", 29, -1),
    tuck_roll("techRoll", ["techRoll"], "Echo_Tech_Roll", 29, 1), tuck_roll("techRollBack", ["techRollBack"], "Echo_Tech_Roll_Back", 29, -1),
    tuck_roll("ledgeRoll", ["ledgeRoll"], "Echo_Ledge_Roll", 33, 1),
    {"move": "airDodge", "state": ["airDodge"], "clip": "Echo_Phase_Glide", "frames": 31, "air": True, "keys": [(0, AIR), (4, GLIDE, "out"), (20, J(GLIDE, wings(66, 26, 20))), (30, FALL, "inout")]},
    {"move": "fallSpecial", "state": ["fallSpecial"], "clip": "Echo_Fall_Helpless", "frames": 25, "loop": True, "air": True, "keys": [(0, FALL), (6, J(FALL, wings(74, 28, 16))), (12, J(FALL, wings(62, 26, 12))), (18, J(FALL, wings(74, 28, 16))), (24, FALL)]},
    {"move": "thrownUp", "state": ["thrownUp"], "clip": "Echo_Thrown_Up", "frames": 25, "loop": True, "air": True,
     "keys": [(0, J(body(0, -34, chest=(-14, 0, 0), head=(20, 0, 0)), wings(30, 10), ears(-18), arm_r=R(0.30, 0.62, -0.46, rel=1), arm_l=L(0.30, 0.62, 0.46, rel=1), leg_r=FR(0.30, 0.20, -0.20, 20, rel=1), leg_l=FL(0.22, 0.18, 0.20, 20, rel=1))),
              (12, J(body(0, -40, chest=(-16, 0, 0), head=(22, 0, 0)), wings(40, 12))), (24, J(body(0, -34, chest=(-14, 0, 0), head=(20, 0, 0)), wings(30, 10)))]},
    {"move": "crawl", "state": ["crawl"], "clip": "Echo_Creep", "frames": 33, "loop": True, "travel": 0.2 / 0.7 * FITTED["leg"][0],
     "keys": gait(32, stride=0.20, duty=0.70, lift=0.05, drop=0.18, bob=0.008, lean=24, yaw=4, arm_swing=0, toe=4, foot_len=0.35, heel_len=0.08,
                  extra=lambda p: J(wings(0, 22), ears(-4), scarf(4), chest={"rot": (12, 0, 0)}, head={"rot": (-30, 0, 0)}, arm_r=R(0.40, 0.44, -0.24), arm_l=L(0.44, 0.48, 0.24)))},
]
from states_more import more_states
ARMS = {"CROSS_R": CROSSED["arm.r"], "CROSS_L": CROSSED["arm.l"], "UP_R": R(0.16, 1.32, -0.36, pole=(-0.2, -1, -1)), "UP_L": L(0.16, 1.32, 0.36, pole=(-0.2, -1, 1)),
        "OUT_R": R(0.06, 1.02, -0.58, pole=(-0.2, -1, -0.4)), "OUT_L": L(0.06, 1.02, 0.58, pole=(-0.2, -1, 0.4)), "DOWN_R": R(0.16, 0.58, -0.36), "DOWN_L": L(0.18, 0.59, 0.36),
        "TUCK_R": R(0.48, 0.66, -0.20), "TUCK_L": L(0.51, 0.70, 0.20), "PUSH_R": R(0.60, 0.92, -0.16, pole=(0, -1, -0.8)), "PUSH_L": L(0.60, 0.92, 0.16, pole=(0, -1, 0.8)),
        "FLOOR_R": R(0.46, 0.22, -0.26, pole=(-1, 0.4, -0.6)), "FLOOR_L": L(0.46, 0.22, 0.26, pole=(-1, 0.4, 0.6))}
FIDGET = (67, [(16, OFF, "inout"), (26, TAP), (34, J(TAP, body(-0.03, 0, 0, head=(-4, 18, 0)))), (46, J(TAP, body(-0.03, 0, 0, head=(-4, -18, 0)))), (56, OFF), (66, STANCE, "inout")])
_LOOSE = dict(wings(10, 16), **ears(0), **scarf(0), head={"rot": (-4, 0, 0)})
_mine = {st for m in MOVES + own for st in m.get("state", [])}
_EARS = {"hit": -24, "hitHeavy": -30, "tumble": -22, "thrown": -22, "shield": -14, "shieldHit": -24, "dizzy": -26, "shieldBreak": -26, "captured": -22, "capturedHit": -28}
for m in more_states("Echo", ARMS, 2.6, base=_LOOSE, hang=HANG, fidget=FIDGET):
    if set(m["state"]) & _mine: continue
    n = m["state"][0]
    if n in _EARS: m["keys"][0] = (m["keys"][0][0], dict(m["keys"][0][1], **ears(_EARS[n], 6), **wings(22 if n != "tumble" else 40, 16)), *m["keys"][0][2:])
    own.append(m)
MOVES += own
RUN0 = dict(next(m for m in MOVES if m["move"] == "run")["keys"][0][1])
LEAP = J(RUN0, body(-0.02, 30, head=(-26, 0, 0)), leg_l=FL(0.34, 0.26, 0.20, -8), leg_r=FR(-0.22, 0.37, -0.20, 30))
SET = J(RUN0, body(-0.15, 30, head=(-24, 0, 0)), FEET)
MOVES += [
    {"move": "initialDash", "state": ["initialDash"], "clip": "Echo_Dash_Start", "frames": 13, "from_stance": False, "keys": [(0, STANCE), (3, SET, "inout"), (7, LEAP, "inout"), (12, RUN0, "in")]},
    {"move": "dashTurn", "state": ["dashTurn"], "clip": "Echo_Dash_Turn", "frames": 13, "from_stance": False, "keys": [(0, RUN0), (2, J(SET, body(-0.15, 20, -28, head=(-16, 20, 0))), "out"), (7, LEAP, "inout"), (12, RUN0, "in")]},
]
# while the field recharges: the same spread of his wings, only a light knock, nothing blocked
DATA_MOVES = [{"move": "nairPlain", "like": "nair", "data": {"kind": "air", "total": 40, "landingLag": 9, "autoCancel": [2, 32], "boxes": [
    {"x": 0, "y": 7.5, "start": 6, "end": 9, "r": 7.6, "dmg": 6, "angle": 361, "bkb": 30, "kbg": 62},
    {"x": 0, "y": 7.5, "start": 10, "end": 21, "r": 7.0, "dmg": 4, "angle": 361, "bkb": 24, "kbg": 52}]}}]

PURPLE = 0xA64DFF
PROJECTILES = {
    # the resonance beam, one each way: a held charge (up to 5 s) makes it up to three times as strong
    "sonicBeam": {"speed": 4.6, "life": 17, "gravity": 0, "r": 3.4, "visual": "echobeam", "color": PURPLE, "pierce": True, "reflect": False,
                  "hitbox": {"r": 3.4, "dmg": 7, "angle": 38, "bkb": 40, "kbg": 62, "hitlag": 1.1}},
    # the sonar disc: out, round and home to his gauntlet, from its full reach or soon after it finds someone. Struck both
    # ways, always toward where it's heading: a light knock out, a small pull in
    "sonarDisc": {"speed": 2.5, "life": 150, "gravity": 0, "r": 3.2, "visual": "echodisc", "color": PURPLE, "pierce": True, "reflect": False,
                  "returnAt": 26, "returnSpeed": 2.6, "returnAfterHit": 9,
                  "hitbox": {"r": 3.2, "dmg": 4, "angle": 55, "bkb": 26, "kbg": 14, "hitlag": 0.7}},
    # the barrage: six rings and the wave that sends them off
    "barrageRing": {"speed": 3.6, "life": 22, "gravity": 0, "r": 4.6, "visual": "echoring", "color": PURPLE, "pierce": True, "reflect": False,
                    "hitbox": {"r": 4.6, "dmg": 3, "angle": 25, "bkb": 16, "kbg": 6, "hitlag": 0.6, "sdi": 0.5}},
    "barrageWave": {"speed": 4.2, "life": 24, "gravity": 0, "r": 8, "visual": "echowall", "color": PURPLE, "pierce": True, "reflect": False,
                    "hitbox": {"r": 8, "dmg": 14, "angle": 40, "bkb": 62, "kbg": 84, "hitlag": 1.4}},
    # the lockdown's walls: whoever one passes is held where they are, for the slam
    "soundWall": {"speed": 2.6, "life": 28, "gravity": 0, "r": 9, "visual": "echowall", "color": PURPLE, "pierce": True, "reflect": False,
                  "hitbox": {"r": 9, "dmg": 4, "angle": 80, "bkb": 12, "kbg": 4, "hitlag": 0.5, "hold": 50}},
}

