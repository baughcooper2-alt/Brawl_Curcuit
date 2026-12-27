# Koko's animations in both his stances, keyed from the owner's description (docs/koko-moveset-2026-12-23-stances.md):
#   (how to bake and install them: README.md, "A whole new set of clips at once")
#
# Arm Stance: the two blasters in the backpack's metal hands, his own hands empty. Hand Stance (the clips named Koko_H_..., the states and
# moves "hands:..." and "...H"): both blasters in his own hands, the metal hands empty. Down special swaps them over.
#
# The older keys were written for a leaner body (FITTED: its joints) and are carried over to the compact one: his hands and feet by animate.py,
# the backpack's arms by one(). What touches this body (hands on the belt, the chest, a pistol's grip) is keyed on it as it is: own(), gun(), on().
# He is 1.20 to the hair: shoulders at u 0.585, l +-0.20, arms 0.39 to the wrist; ears out to l +-0.33 from u 0.76 to 1.0. The backpack's arms
# start at f -0.235, u 0.79, l +-0.275, reach 0.44, and 0.36 more with their pistons out (SERVO_SLIDE); a muzzle is 0.21 past its grip.
import math
from loco import gait, TAU
from posekit import *

HEIGHT = DESIGN_HEIGHT = 14.9
MODEL_H = 1.35
FITTED = {"joints": {"hips": (-.008, .349, 0), "spine": (-.007, .440, 0), "chest": (-.012, .546, 0), "upperarm.l": (-.010, .600, .111), "wrist.l": (.034, .383, .337), "upperleg.l": (.014, .343, .073), "foot.l": (-.022, .078, .156)},
          "arm": 1.17, "leg": (1.0, 1.0, 1.20), "body": 1.0, "head": ((.03, .90, 0), (.25, .26, .37))}
SERVO_SLIDE = 0.36
JAWS = {s: {"JawIn." + s.upper(): ("grip", 52 * m), "JawInTip." + s.upper(): ("grip", -46 * m), "JawOut." + s.upper(): ("grip", -48 * m), "JawOutTip." + s.upper(): ("grip", 30 * m)} for s, m in (("l", 1), ("r", -1))}
RIGID_BELOW = 0
BODY_FRAME = ("head", "chest", "spine")
BAD_EDGES = 3600
FLOOR_FIT = True
FLOOR_SKIP = ("IndexCurl", "IndexTip", "MiddleCurl", "MiddleTip", "OuterCurl", "OuterTip", "ThumbCurl", "ThumbTip", "tail")
SMOOTH = {"freq": 0.75, "damp": 0.75, "lead": 2}
FOLD_MAX = {"arm": 146, "leg": 148}
_C = {"IndexCurl": 88, "IndexTip": 112, "MiddleCurl": 88, "MiddleTip": 112, "OuterCurl": 90, "OuterTip": 112, "ThumbTip": 46}
FINGERS = {s: {"palm": (0, -0.3, -1 if s == "l" else 1), "curl": {k + "." + s.upper(): v for k, v in _C.items()}, "index": ("IndexCurl." + s.upper(), "IndexTip." + s.upper()), "across": {"ThumbCurl." + s.upper(): (-0.80, -0.35, -0.40 if s == "l" else 0.40)}} for s in "lr"}
FIST_REST = 0.22
SERVO = ("ServoUpper", "ServoLower", "ServoWrist", "Claw")
GUN_GRIP = {"l": ((0, 0.1386, 0), (0.2579, -0.1749, 0.7864, -0.5334)), "r": ((0, 0.1386, 0), (0.2579, -0.1749, -0.7864, 0.5334))}   # (how a fist holds a tool: aim ahead, aup past the thumb)
CLIPS = {"r": ("wrench", "hips", {"at": (0, 0.106, 0)}, ((0, 0, 0), (1, 0, 0, 0)))}
TOOL_BIG = 2.1
TAIL_CURL = (0, 0, 8, 22, 45, 72, 102, 132, 162, 192, 222)
TAIL_DIRS = ((-1, -0.25, 0), (-0.9, 0.5, 0), (-0.1, 1, 0), (0.9, 0.45, 0))
P = "plant"
FEET = {"leg.l": P, "leg.r": P}
R, FR = limb("r", (-0.6, -0.5, -1), (1, 0, -0.3))
L, FL = limb("l", (-0.6, -0.5, 1), (1, 0, 0.3))
BACK_R, BACK_L = (-1, 0, -0.6), (-1, 0, 0.6)
CHAR = character("duddud")
MOVES = []
_mv, st = maker(CHAR, MOVES)
def mv(name, clip, keys, at=None, **kw):
    """(a hit place given as numbers here is the old body's: the rules file has this one's, koko_stances.py)"""
    boxes = CHAR["moves"].get(name, {}).get("hitboxes", [])
    return _mv(name, clip, keys, at=[("xy", boxes[i]["x"], boxes[i]["y"]) if a[0] == "xy" and i < len(boxes) else a for i, a in enumerate(at or [])], **kw)
FIST = {"fist.r": 1.0, "fist.l": 1.0}
OPEN = {"fist.r": 0.05, "fist.l": 0.05}
LOOSE = {"fist.r": 0.30, "fist.l": 0.30}
ONBELT, INHAND = {"clip.r": 0.0}, {"clip.r": 1.0}
UP, DOWN, FWD, AFT = (0, 1, 0), (0, -1, 0), (1, 0, 0), (-1, 0, 0)
EVEN = {"cspin.r": 0.0, "toss.r": 0.0}


def on(s, f, u, l, aim=FWD, aup=UP, pole=(-0.6, 0.9, 0.35), rel=1):
    """One backpack arm: where its blaster's grip is and the way it points (l and the sideways parts: outward is +)."""
    m = 1 if s == "l" else -1
    return {"servo." + s: {"to": (f, u, l * m), "aim": (aim[0], aim[1], aim[2] * m), "aup": (aup[0], aup[1], aup[2] * m), "pole": (pole[0], pole[1], pole[2] * m), "rel": rel}}
def pair(f, u, l, **kw): return dict(on("l", f, u, l, **kw), **on("r", f, u, l, **kw))
def one(s, f, u, l, aim=FWD, aup=UP, pole=(-0.6, 0.9, 0.35), rel=1):
    """The same in the lean body's places: carried out and up past the bigger head and its ears."""
    f, u, l = f * 1.05, u * 1.02 if u < 0.7 else 0.714 + (u - 0.7) * 1.55, l * 1.25
    if -0.18 < f < 0.30 and 0.68 < u < 1.22: l = max(l, 0.42)
    return on(s, f, u, l, aim, aup, pole, rel)
def both(f, u, l, aim=FWD, aup=UP, pole=(-0.6, 0.9, 0.35), rel=1): return dict(one("l", f, u, l, aim, aup, pole, rel), **one("r", f, u, l, aim, aup, pole, rel))
def own(d, f, u, l): return dict(d, to=(f, u, l), raw=1)                                 # a hand's place on this very body
def tail(*dirs, rel=1, curl=0.75): return {"tail": {"curl": curl, "dirs": [tuple(d) if len(d) == 3 else (d[0], d[1], 0) for d in dirs], "rel": rel}}
def arms(f, u, w, **kw):
    """Both hands at once, mirrored: w outward; sideways parts of palm / fing / aim / aup / pole: outward is +."""
    flip = lambda v: (v[0], v[1], -v[2]) if isinstance(v, tuple) and len(v) == 3 else v
    return {"arm.l": L(f, u, w, **kw), "arm.r": R(f, u, -w, **{k: flip(v) for k, v in kw.items()})}
def turned(pose, yaw):
    """The pose with the whole of him turned about the upright through him: hips, hands, feet, backpack arms (+: toward his left)."""
    c, s = math.cos(math.radians(yaw)), math.sin(math.radians(yaw))
    def t(v): return (v[0] * c - v[2] * s, v[1], v[0] * s + v[2] * c)
    out = {}
    for n, v in pose.items():
        if isinstance(v, dict):
            v = dict(v)
            if n[:4] in ("arm.", "leg.") or n.startswith("servo."):
                if not v.get("rel"):
                    for q in ("to", "pole", "aim", "aup", "palm", "fing"):
                        if q in v: v[q] = t(v[q])
                    if "foot" in v: v["foot"] = (v["foot"][0], v["foot"][1] + yaw, v["foot"][2])
            elif n == "hips": v = dict(v, at=t(v["at"]), rot=(v["rot"][0], v["rot"][1] + yaw, v["rot"][2]))
        out[n] = v
    return out


OUTW = (-0.5, 0.5, 1)                                                                   # the ball swung out to the side, not up behind an ear
PERCH = pair(-0.020, 1.150, 0.415, aim=(1, 0.03, 0.14))                                  # high and wide behind his ears, as in the picture
PERCH2 = pair(-0.028, 1.175, 0.420, aim=(1, 0.07, 0.14))
READYGUNS = pair(0.05, 1.06, 0.425, aim=(1, -0.02, 0.05))                               # a little further forward: about to fire
OVERHEAD = both(-0.06, 1.05, 0.335, aim=(1, 0.10, 0.05))
FOLDED = both(-0.30, 0.80, 0.235, aim=(-0.25, 1, 0.12), aup=(-1, -0.25, 0), pole=(-0.8, 0.3, 0.8))     # folded flat against the pack
FINS = both(-0.46, 0.70, 0.25, aim=(-1, 0.02, 0.10), rel=0, pole=(-0.3, 1, 0.5))
FLANK = both(-0.24, 0.60, 0.46, aim=(-0.45, 0, 1), pole=(-0.8, 0.8, 0.5))
CURVE = tail((-1, -0.1), (-0.9, 0.5), (-0.2, 1), (0.7, 0.7))
SHOT = pair(0.36, 0.735, 0.40, rel=0, pole=(-0.3, 0.8, 1))                               # straight ahead past his ears, on the frame they fire
KICKED = pair(0.16, 0.84, 0.43, aim=(1, 0.24, 0), rel=0, pole=(-0.5, 0.9, 0.8))
SKY = dict(aim=UP, aup=AFT)

# --- the stance: the picture's. Knees bent, feet wide, long arms hanging out from his sides, hands open, the blasters up ----------
STAND = {"leg.l": FL(0.085, 0.078, 0.190), "leg.r": FR(-0.105, 0.078, -0.190)}
WIDE = {"leg.l": FL(0.045, 0.078, 0.215), "leg.r": FR(-0.075, 0.078, -0.215)}
STEP = {"leg.l": FL(0.15, 0.078, 0.140), "leg.r": FR(-0.15, 0.085, -0.150, 8)}
STEP_R = {"leg.l": FL(-0.14, 0.085, 0.145, 8), "leg.r": FR(0.14, 0.078, -0.140)}
HANG_R, HANG_L = dict(fing=(0.35, -1, -0.12), palm=(-0.45, -0.1, 0.9)), dict(fing=(0.35, -1, 0.12), palm=(-0.45, -0.1, -0.9))
GR, GL = R(0.085, 0.390, -0.315, pole=(-0.8, 0.1, -1), **HANG_R), L(0.150, 0.400, 0.300, pole=(-0.8, 0.1, 1), **HANG_L)
STANCE = J(body(-0.045, 7, -10, chest=(3, -4, 0), look=(0, 0)), STAND, PERCH, tail(*TAIL_DIRS), LOOSE, ONBELT, arm_r=GR, arm_l=GL)
AIR = J(body(0.0, 6, chest=(4, 0, 0), look=(0, 0)), PERCH, CURVE, LOOSE, ONBELT, arm_r=R(0.10, 0.50, -0.29), arm_l=L(0.13, 0.52, 0.29), leg_r=FR(0.08, 0.16, -0.14, 14), leg_l=FL(-0.03, 0.12, 0.14, 26))
AIR2 = J(AIR, PERCH2, arm_r=R(0.095, 0.485, -0.30), arm_l=L(0.125, 0.505, 0.30), leg_r=FR(0.065, 0.145, -0.14, 18), leg_l=FL(-0.02, 0.13, 0.14, 24))
FALL = J(AIR, body(0.0, 2, chest=(0, 0, 0), look=(6, 0)), both(-0.02, 1.02, 0.37), tail((-1, 0.3), (-0.7, 0.8), (-0.3, 1), (0.2, 1)), arm_r=R(0.03, 0.70, -0.38, pole=(-0.6, -0.6, -0.4)), arm_l=L(0.04, 0.71, 0.38, pole=(-0.6, -0.6, 0.4)), leg_r=FR(0.07, 0.11, -0.15, 10), leg_l=FL(-0.01, 0.10, 0.15, 14))
FALL2 = J(FALL, both(-0.02, 1.04, 0.36), arm_r=R(0.03, 0.675, -0.39, pole=(-0.6, -0.6, -0.4)), arm_l=L(0.04, 0.685, 0.39, pole=(-0.6, -0.6, 0.4)), leg_r=FR(0.05, 0.105, -0.15, 13), leg_l=FL(0.01, 0.11, 0.15, 11))
TUCK = {"leg.r": FR(0.13, 0.25, -0.12, 14), "leg.l": FL(0.12, 0.24, 0.12, 14)}


def _ready(drop, pitch, f, u, g, t, sway=0):      # rocking back and forth on his feet: the hands and the blasters come a little after him
    return J(STANCE, body(drop, pitch, -10, chest=(3, -4, sway), look=(0, 0), fwd=f), pair(-0.020 + g, 1.150 + u, 0.415, aim=(1, 0.03 + 1.2 * u, 0.14)),
             tail((-1, -0.25, 0.10 * t), (-0.9, 0.5, 0.16 * t), (-0.1, 1, 0.16 * t), (0.9, 0.45 + 0.2 * t, 0.10 * t)),
             arm_r=R(0.085 + 1.4 * f, 0.390 + 0.6 * u, -0.315, pole=(-0.8, 0.1, -1), **HANG_R), arm_l=L(0.150 + 1.4 * f, 0.400 + 0.6 * u, 0.300, pole=(-0.8, 0.1, 1), **HANG_L))
st("idle", "Koko_Idle", 73, [(0, STANCE), (18, _ready(-0.066, 10, 0.022, -0.012, 0.012, 1, 1.5)), (36, _ready(-0.045, 7, 0.0, 0.010, 0.0, 0)), (54, _ready(-0.062, 3, -0.024, -0.010, -0.014, -1, -1.5)), (72, STANCE)], loop=True)
st("air", "Koko_Air", 41, [(0, AIR), (20, AIR2), (40, AIR)], loop=True, air=True)
st("fall", "Koko_Fall", 31, [(0, FALL), (15, FALL2), (30, FALL)], loop=True, air=True)

# --- walk (a strut), jog (a trot), the low sprint, the crawl --------------------------------------------------------------------
def _walk(p):   # chest out, open hands swinging clear of the pouches and the wrench, the blasters bobbing after him
    s, c, b = math.sin(TAU * p), math.cos(TAU * p), math.cos(2 * TAU * p - 0.6)
    return J(LOOSE, ONBELT, both(0.03, 0.965 + 0.014 * b, 0.34, aim=(1, 0.03 + 0.03 * b, 0.12)), tail((-1, -0.1, 0.12 * s), (-0.9, 0.6, 0.2 * s), (-0.1, 1, 0.2 * s), (0.9, 0.4, 0.1 * s)), chest={"rot": (-7, -7 * c, 3 * s)}, head={"rot": (5, 3 * c, -2 * s)},
             arm_r=R(0.05 - 0.13 * c, 0.345 + 0.020 * abs(c), -0.280, pole=(-0.8, 0, -0.8), fing=(0.25 - 0.35 * c, -1, -0.1), palm=(-0.3, 0, 1)), arm_l=L(0.05 + 0.13 * c, 0.345 + 0.020 * abs(c), 0.280, pole=(-0.8, 0, 0.8), fing=(0.25 + 0.35 * c, -1, 0.1), palm=(-0.3, 0, -1)))
def _jog(p):    # elbows bent, empty hands swinging; tail up and out behind; blasters tipped forward, bobbing with the steps
    s, c, b = math.sin(TAU * p), math.cos(TAU * p), math.cos(2 * TAU * p - 0.7)
    return J({"fist.r": 0.5, "fist.l": 0.5}, ONBELT, both(0.06, 0.93 + 0.022 * b, 0.34, aim=(1, -0.12 + 0.05 * b, 0.05)), tail((-1, 0.25, 0.1 * s), (-0.9, 0.7, 0.15 * s), (-0.4, 1, 0.15 * s), (0.5, 0.9, 0.1 * s)), chest={"rot": (4, -11 * c, 3 * s)}, head={"rot": (-14, 6 * c, 0)},
             arm_r=R(0.10 - 0.18 * c, 0.44 - 0.05 * c, -0.235, pole=(-1, -0.1, -0.7)), arm_l=L(0.10 + 0.18 * c, 0.44 + 0.05 * c, 0.235, pole=(-1, -0.1, 0.7)))
WALK = dict(stride=0.27, duty=0.60, lift=0.055, drop=0.018, bob=0.018, lean=0, yaw=7, arm_swing=0, toe=16, foot_len=0.11, heel_len=0.05)
JOG = dict(stride=0.32, duty=0.42, lift=0.10, drop=0.030, bob=0.028, lean=17, yaw=8, arm_swing=0, toe=24, foot_len=0.11, heel_len=0.05)
def cycle(states, clip, frames, g, extra): st(states, clip, frames + 1, gait(frames, extra=extra, **g), loop=True, travel=g["stride"] / g["duty"])
cycle(["walkSlow"], "Koko_Walk", 32, WALK, _walk)
cycle(["walk"], "Koko_Jog", 22, JOG, _jog)
def _tap(q):    # open knuckles go down past his toes, touch the floor and push back
    if q < 0.45: u = q / 0.45; return 0.40 - 0.34 * u, 0.125 + 0.05 * u
    u = (q - 0.45) / 0.55; e = u * u * (3 - 2 * u); return 0.06 + 0.34 * e, 0.175 + 0.15 * math.sin(math.pi * u) - 0.05 * e
def _run(p):
    s, c = math.sin(TAU * p), math.cos(TAU * p)
    (fr, ur), (fl, ul) = _tap((p + 0.5) % 1), _tap(p)
    return J({"fist.r": 0.55, "fist.l": 0.55}, ONBELT, FINS, tail((-1, 0.6, 0.1 * s), (-1, 0.3, 0.2 * s), (-1, 0.1, 0.2 * s), (-1, 0.3, 0.1 * s), curl=0.35), chest={"rot": (12, -9 * c, 0)}, head={"rot": (-40, 5 * c, 0)},
             arm_r=R(fr, ur, -0.20, pole=(-1, 0.2, -0.6)), arm_l=L(fl, ul, 0.20, pole=(-1, 0.2, 0.6)))
RUN = dict(stride=0.36, duty=0.30, lift=0.13, drop=0.085, bob=0.030, lean=35, yaw=10, arm_swing=0, toe=40, foot_len=0.11, heel_len=0.05, low_at="stance")
_rk = gait(18, extra=_run, **RUN)
st(["run", "dash"], "Koko_Sprint", 19, _rk, loop=True, travel=1.9)
RUNPOSE = _rk[0][1]
def _crawl(p):  # on all fours, hips low, a hand and the opposite foot together; the blasters along the sides of his head
    def arm(q):
        if q < 0.6: return 0.42 - 0.16 * (q / 0.6), 0.055
        u = (q - 0.6) / 0.4; return 0.26 + 0.16 * u * u * (3 - 2 * u), 0.055 + 0.05 * math.sin(math.pi * u)
    def leg(q):
        if q < 0.6: return 0.02 - 0.16 * (q / 0.6), 0.085, 10 + 22 * q
        u = (q - 0.6) / 0.4; return -0.14 + 0.16 * u * u * (3 - 2 * u), 0.085 + 0.05 * math.sin(math.pi * u), 23 - 13 * u
    (ar, hr), (al, hl), w = arm(p), arm((p + 0.5) % 1), math.sin(TAU * p)
    lr, ll = leg((p + 0.5) % 1), leg(p)
    return J(body(-0.150, 62, 0, 2 * w, chest=(4, 3 * w, 0), look=(-2, 0)), OPEN, ONBELT, both(0.27, 0.62 + 0.008 * w, 0.300, rel=0, pole=(-1, 0.8, 0.6)), tail((-1, 0.9), (-1, 0.4), (-1, 0.1), (-0.8, 0.5)),
             arm_r=R(ar, hr, -0.20, palm=DOWN, fing=(1, -0.1, -0.1), pole=(-0.5, 0.2, -1)), arm_l=L(al, hl, 0.20, palm=DOWN, fing=(1, -0.1, 0.1), pole=(-0.5, 0.2, 1)),
             leg_r=FR(lr[0], lr[1], -0.19, lr[2], pole=(0.8, 0.3, -1)), leg_l=FL(ll[0], ll[1], 0.19, ll[2], pole=(0.8, 0.3, 1)))
st("crawl", "Koko_Crawl", 33, [(f, _crawl(f / 32), "linear") for f in range(0, 32, 2)] + [(32, _crawl(0), "linear")], loop=True, contact=True, travel=0.16 / 0.6)

# --- jumps and landings ----------------------------------------------------------------------------------------------------------
LOW = J(body(-0.110, 28, chest=(8, 0, 0), look=(0, 0)), STAND, LOOSE, both(-0.02, 0.88, 0.35), arm_r=R(-0.10, 0.36, -0.28, pole=BACK_R), arm_l=L(-0.08, 0.37, 0.28, pole=BACK_L))
RISE_AIR = J(body(0.02, -4, chest=(-4, 0, 0), look=(-8, 0)), both(0.0, 0.88, 0.36, aim=(1, -0.35, 0), aup=(0.35, 1, 0)), tail((-1, -0.7), (-0.8, -0.9), (-0.7, -0.6), (-1, 0)), arm_r=R(0.17, 0.76, -0.30), arm_l=L(0.18, 0.78, 0.30), leg_r=FR(-0.03, 0.09, -0.13, 34), leg_l=FL(0.02, 0.09, 0.13, 34))
st("jumpSquat", "Koko_JumpSquat", 12, [(0, STANCE), (4, LOW, "out"), (5, {}), (8, RISE_AIR, "in"), (11, AIR, "out")], air=True)
st("djump", "Koko_DoubleJump", 25, [(0, AIR), (4, J(body(0, 24, chest=(14, 0, 0), look=(8, 0)), TUCK, FIST, FOLDED, arm_r=R(0.20, 0.42, -0.18), arm_l=L(0.21, 0.43, 0.18)), "out"), (10, RISE_AIR, "in"), (24, AIR, "inout")], air=True)
SQUASH = J(body(-0.125, 28, chest=(10, 0, 0), look=(4, 0)), WIDE, LOOSE, ONBELT, both(0.0, 0.87, 0.36), tail(*TAIL_DIRS), arm_r=R(0.18, 0.28, -0.26), arm_l=L(0.20, 0.29, 0.26))
st("land", "Koko_Land", 17, [(0, J(FALL, STAND, body(-0.01, 6, look=(6, 0)))), (3, SQUASH, "out")], stance_end=True)

# --- jabs: left straight, right cross, the double shot over his shoulders; the flurry ------------------------------------------------
KNUCK = dict(fing=FWD, palm=DOWN)
RIB_R, RIB_L = R(0.05, 0.45, -0.21, pole=BACK_R), L(0.05, 0.45, 0.21, pole=BACK_L)
mv("jab1", "Koko_Jab_1", [
    (2, J(body(-0.035, 4, 16, chest=(0, 14, 0), look=(0, 0)), STAND, FIST, READYGUNS, arm_l=L(0.03, 0.52, 0.22, pole=BACK_L), arm_r=RIB_R), "out"),
    (5, J(body(-0.045, 9, -20, chest=(4, -20, 0), look=(0, 0), fwd=0.10), STEP, READYGUNS, arm_l=L(0.45, 0.615, 0.03, pole=(-0.3, -0.6, 1), **KNUCK), arm_r=RIB_R), "in"),
    (7, {}), (12, J(body(-0.035, 7, -8, chest=(3, -6, 0), look=(0, 0), fwd=0.03), LOOSE, PERCH, arm_l=L(0.24, 0.50, 0.14), arm_r=GR), "inout")], at=[(5, "handslot.l"), (5, "hand.l", 0)])
mv("jab2", "Koko_Jab_2", [
    (0, J(body(-0.040, 8, -14, chest=(4, -12, 0), look=(0, 0), fwd=0.03), STEP, FIST, READYGUNS, arm_l=L(0.30, 0.56, 0.08), arm_r=RIB_R)),
    (3, J(body(-0.045, 5, -26, chest=(0, -22, 0), look=(0, 0), fwd=0.06), arm_r=R(0.0, 0.52, -0.24, pole=BACK_R), arm_l=L(0.20, 0.50, 0.14)), "out"),
    (6, J(body(-0.055, 13, 24, chest=(6, 24, 0), look=(0, 0), fwd=0.16), STEP, arm_r=R(0.52, 0.60, 0.0, pole=(-0.3, -0.6, -1), **KNUCK), arm_l=L(0.02, 0.45, 0.22, pole=BACK_L)), "in"),
    (8, {}), (14, J(body(-0.035, 7, 4, chest=(3, 4, 0), look=(0, 0), fwd=0.05), LOOSE, arm_r=R(0.22, 0.49, -0.12), arm_l=GL), "inout")], at=[(6, "handslot.r"), (6, "hand.r", 0)])
mv("jab3", "Koko_Jab_3", [
    (5, J(body(-0.050, -2, 0, chest=(-6, 0, 0), look=(0, 0), fwd=0.0), WIDE, FIST, both(-0.10, 1.05, 0.34, aim=(1, 0.5, 0)), arm_r=RIB_R, arm_l=RIB_L), "out"),
    (9, J(body(-0.065, 14, 0, chest=(6, 0, 0), look=(0, 0), fwd=0.14), STEP, SHOT, arm_r=R(-0.02, 0.44, -0.22, pole=BACK_R), arm_l=L(-0.02, 0.44, 0.22, pole=BACK_L)), "in"),
    (12, J(body(-0.055, 2, 0, chest=(-4, 0, 0), look=(0, 0), fwd=0.10), KICKED), "out"), (15, J(body(-0.050, 6, 0, chest=(0, 0, 0), look=(0, 0), fwd=0.10), both(0.24, 0.83, 0.31, rel=0, pole=(-0.4, 0.9, 0.9)))),
    (23, J(body(-0.035, 6, -6, chest=(2, -2, 0), look=(0, 0), fwd=0.02), PERCH, LOOSE, arm_r=GR, arm_l=GL), "inout")], at=[("xy", 11.2, 9.0), ("xy", 6.5, 8.6)])
def _flurry(s, o):    # one punch of the flurry: s the fist that lands; the blasters overhead kick in time with it
    y = 18 if s == "r" else -18
    a = dict(arm_r=R(0.43, 0.60, -0.04, pole=(-0.3, -0.6, -1), **KNUCK), arm_l=L(0.08, 0.50, 0.21, pole=BACK_L)) if s == "r" else dict(arm_l=L(0.43, 0.60, 0.04, pole=(-0.3, -0.6, 1), **KNUCK), arm_r=R(0.08, 0.50, -0.21, pole=BACK_R))
    return J(body(-0.055, 15, y, chest=(6, y * 0.9, 0), look=(0, 0)), STEP, FIST, both(-0.02 - o, 1.04 + o, 0.33, aim=(1, 0.10 + 5 * o, 0)), **a)
mv("rapidJab", "Koko_Rapid_Jab", [(0, _flurry("r", 0.0)), (2, _flurry("l", 0.02), "in"), (5, _flurry("l", 0.0)), (8, _flurry("r", 0.02), "in"), (12, _flurry("r", 0.0))], frames=13, from_stance=False, recover=False, smooth=False,
   at=[(2, "handslot.l"), (8, "handslot.r"), ("xy", 9.5, 7.6), ("xy", 9.5, 7.6)])
AIMED = J(FIST, SHOT, arms(0.10, 0.47, 0.23, pole=(-1, 0, 0.6)))
RECOIL = J(FIST, KICKED, arms(0.13, 0.50, 0.25, pole=(-1, 0, 0.6)))
mv("rapidJabFinisher", "Koko_Rapid_Jab_Finish", [(0, _flurry("r", 0.0)), (5, J(body(-0.10, 22, 0, chest=(8, 0, 0), look=(0, 0)), WIDE, both(0.02, 0.88, 0.33), arms(0.08, 0.42, 0.26)), "out"),
    (10, J(body(0.09, -4, 0, chest=(-4, 0, 0), look=(0, 0)), OPEN, PERCH, arms(0.16, 0.56, 0.30), leg_r=FR(0.08, 0.20, -0.14, 6), leg_l=FL(0.12, 0.21, 0.14, 0)), "out"),
    (15, J(body(-0.02, 4, 0, chest=(0, 0, 0), look=(0, 0)), AIMED, both(0.24, 0.92, 0.32, rel=0), leg_r=FR(-0.06, 0.09, -0.18, 6), leg_l=FL(0.08, 0.085, 0.18))), (17, J(body(-0.075, 12, 0, chest=(4, 0, 0), look=(0, 0)), WIDE, AIMED), "in"),
    (20, J(body(-0.060, -8, 0, chest=(-10, 0, 0), look=(0, 0)), RECOIL), "out"), (27, J(body(-0.055, 4, 0, chest=(0, 0, 0), look=(0, 0)), AIMED)), (38, STANCE, "inout")], frames=39, kind="special", from_stance=False, recover=False, viewOnly=True, smooth=False)

# --- dash attack: the shoulder goes in, then the haymaker as he slides low on one foot ------------------------------------------------
SLIDE = {"leg.l": FL(0.27, 0.082, 0.11, -8), "leg.r": FR(-0.17, 0.13, -0.15, 48, pole=(1, -0.6, -0.3))}
mv("dashAttack", "Koko_Dash_Attack", [
    (0, J(RUNPOSE)), (5, J(body(-0.06, 30, -34, chest=(8, -26, 0), look=(2, 0)), SLIDE, FIST, FLANK, tail((-1, 0.5), (-1, 0.3), (-1, 0), (-1, 0.2), curl=0.3), arm_r=R(-0.22, 0.52, -0.33, pole=(-1, 0.3, -0.4)), arm_l=L(0.20, 0.46, 0.13)), "out"),
    (10, J(body(-0.13, 28, 30, chest=(8, 28, 0), look=(0, 0)), SLIDE, FLANK, arm_r=R(0.42, 0.52, 0.0, pole=(-0.2, -0.3, -1), **KNUCK), arm_l=L(-0.08, 0.38, 0.26, pole=BACK_L)), "in"),
    (17, J(body(-0.125, 26, 34, chest=(8, 30, 0), look=(0, 0)), arm_r=R(0.38, 0.48, 0.07, pole=(0, -0.3, -1), **KNUCK))), (24, J(body(-0.08, 18, 6, chest=(6, 6, 0), look=(0, 0)), STAND, PERCH, LOOSE, arm_r=R(0.22, 0.42, -0.12), arm_l=L(0.12, 0.42, 0.20)), "inout")],
   at=[(10, "handslot.r"), (10, "chest", 0.5)], smooth=False)

# --- tilts ---------------------------------------------------------------------------------------------------------------------------
TOBELT = own(R(0, 0, 0, fing=(0.35, -0.55, 0.75), palm=(-0.9, -0.1, 0.4), pole=(-0.5, 0.3, -1)), 0.180, 0.480, -0.200)     # his right hand at the wrench
WOUND = R(-0.13, 0.60, -0.36, aim=(0.3, 0.1, -1), aup=(-0.75, 0.6, -0.2), pole=(-1, -0.2, -0.5))
# (the Arm Stance's tilts are the metal arms', their pistons right out: a long way past his own fists)
ARMWIND = J(body(-0.060, -2, -30, chest=(-6, -24, 0), look=(0, 0)), WIDE, FIST, ONBELT, on("r", -0.34, 0.98, 0.40, aim=(1, 0.10, -0.10), rel=0), on("l", 0.20, 0.90, 0.42, rel=0), arm_r=R(-0.02, 0.44, -0.26, pole=BACK_R), arm_l=L(0.17, 0.42, 0.24))
ARMOUT = J(body(-0.095, 24, 24, chest=(10, 22, 0), look=(0, 0), fwd=0.14), STEP_R, on("r", 0.84, 0.600, 0.060, aim=(1, -0.03, 0.05), rel=0, pole=(-0.1, 1, 0.6)), on("l", -0.30, 0.86, 0.42, aim=(0.8, 0.5, 0.3), rel=0), arm_r=R(0.24, 0.46, -0.20), arm_l=L(-0.06, 0.42, 0.28, pole=BACK_L))
mv("ftilt", "Koko_Tilt_F", [(6, ARMWIND, "out"), (8, {}), (10, ARMOUT, "in"), (13, J(ARMOUT, body(-0.100, 27, 30, chest=(12, 26, 0), look=(0, 0), fwd=0.15), on("r", 0.80, 0.570, 0.000, aim=(1, -0.08, 0.10), rel=0, pole=(-0.1, 1, 0.6))), "out"), (18, {}),
    (26, J(STANCE, body(-0.050, 9, -4, chest=(4, -2, 0), look=(0, 0))), "inout")], at=[(10, "gun.r", 0.4), (10, "ServoLower.R", 0.4)], smooth=False)
mv("utilt", "Koko_Tilt_U", [
    (5, J(body(-0.125, 26, -18, chest=(12, -14, 0), look=(-6, 0)), WIDE, FIST, ONBELT, on("r", 0.46, 0.36, 0.34, aim=(1, -0.2, 0), rel=0, pole=(-0.2, 0.6, 1)), on("l", -0.16, 0.94, 0.42, rel=0), arm_r=R(0.16, 0.34, -0.24), arm_l=L(0.18, 0.40, 0.22)), "out"), (6, {}),
    (8, J(body(-0.030, -4, 8, chest=(-6, 10, 0), look=(-12, 0)), on("r", 0.34, 1.12, 0.28, aim=(0.7, 1, 0), aup=(-1, 0.7, 0), rel=0, pole=(-0.6, 0.4, 1)), arm_r=R(0.02, 0.44, -0.29, pole=BACK_R)), "in"),
    (10, J(body(0.0, -12, 14, chest=(-12, 14, 0), look=(-18, 0)), on("r", 0.00, 1.37, 0.24, aim=(-0.05, 1, 0), aup=(-1, 0, 0), rel=0, pole=(-0.8, 0.1, 1)), arm_l=L(0.10, 0.50, 0.29)), "linear"),
    (12, on("r", -0.36, 1.20, 0.32, aim=(-0.8, 0.8, 0), aup=(-0.8, -0.8, 0), rel=0, pole=(-0.3, -0.2, 1)), "linear"), (17, {}), (26, J(STANCE, body(-0.040, 4, -6, chest=(0, -2, 0), look=(0, 0))), "inout")],
   at=[(8, "gun.r", 0.5), (10, "gun.r", 0.5)], smooth=False)
SWEEP = J(body(-0.165, 40, 0, chest=(10, 0, 0), head=(-34, 0, 0)), {"leg.l": FL(0.06, 0.080, 0.19, 4, pole=(0.8, 0, 1)), "leg.r": FR(-0.08, 0.085, -0.19, 14, pole=(0.8, 0, -1))}, OPEN, ONBELT, both(0.0, 0.86, 0.34, rel=0), tail((-0.45, -0.89), (-0.72, -0.69), (-0.77, -0.64), (-0.82, -0.57), curl=0),
          arm_r=R(0.25, 0.10, -0.19, palm=DOWN, fing=(1, -0.1, -0.2), pole=(-0.4, 0.2, -1)), arm_l=L(0.16, 0.36, 0.28))
LOWARM = J(body(-0.150, 34, 26, chest=(10, 18, 0), look=(0, 0)), {"leg.l": FL(0.06, 0.080, 0.20, 4, pole=(0.8, 0, 1)), "leg.r": FR(-0.10, 0.085, -0.19, 14, pole=(0.8, 0, -1))}, OPEN, ONBELT, on("l", 0.10, 0.22, 0.72, aim=(0.4, 0, 1), rel=0, pole=(-0.6, 1, 0.4)), on("r", -0.18, 0.80, 0.42, rel=0),
           arm_r=R(0.25, 0.10, -0.19, palm=DOWN, fing=(1, -0.1, -0.2), pole=(-0.4, 0.2, -1)), arm_l=L(0.12, 0.34, 0.29))
mv("dtilt", "Koko_Tilt_D", [(6, LOWARM, "out"), (7, {}), (9, J(LOWARM, body(-0.165, 42, -14, chest=(12, -12, 0), look=(0, 0), fwd=0.08), on("l", 0.80, 0.150, 0.06, aim=(1, -0.04, -0.30), rel=0, pole=(-0.1, 1, 0.5))), "in"),
    (12, J(LOWARM, body(-0.160, 40, -34, chest=(10, -26, 0), look=(0, 0), fwd=0.06), on("l", 0.56, 0.150, -0.36, aim=(0.7, -0.02, -1), rel=0, pole=(-0.1, 1, 0.5))), "linear"), (16, {}), (24, J(STANCE, body(-0.065, 11, -8, chest=(4, -3, 0), look=(0, 0))), "inout")],
   at=[(9, "gun.l", 0.4), (9, "ServoLower.L", 0.5)], smooth=False)

# --- smashes ---------------------------------------------------------------------------------------------------------------------------
STRAPS = J({"fist.r": 0.75, "fist.l": 0.75}, {k: own(v, 0.225, 0.395, 0.185 if k[-1] == "l" else -0.185) for k, v in arms(0, 0, 0, fing=(-0.25, 0.85, -0.45), palm=(-0.95, -0.2, -0.2), pole=(-0.3, -0.5, 1)).items()})   # both hands on the harness
BRACED = J(body(-0.095, 6, 0, chest=(0, 0, 0), look=(0, 0)), WIDE, STRAPS, pair(0.20, 0.79, 0.420, rel=0, pole=(-0.4, 0.8, 1)))
mv("fsmash", "Koko_Smash_F", [
    (7, J(body(-0.070, 2, 0, chest=(-3, 0, 0), look=(0, 0)), WIDE, STRAPS, both(-0.06, 0.98, 0.34, aim=(1, 0.25, 0))), "out"),
    (14, BRACED, "inout"), (17, {}), (22, J(BRACED, body(-0.090, 4, 0, chest=(0, 0, 0), look=(0, 0), fwd=0.05), SHOT), "in"),
    (27, J(body(-0.085, -13, 0, chest=(-10, 0, 0), look=(0, 0), fwd=-0.02), both(0.13, 0.84, 0.32, aim=(1, 0.08, 0), rel=0, pole=(-0.4, 0.8, 1))), "out"),
    (36, J(body(-0.085, -9, 0, chest=(-8, 0, 0), look=(0, 0), fwd=-0.01))), (48, J(STANCE, body(-0.045, 6, -6, chest=(2, -2, 0), look=(0, 0))), "inout")], at=[("xy", 11.5, 9.0)], smooth=False)
CROUCHED = J(body(-0.155, 26, chest=(10, 0, 0), look=(-6, 0)), WIDE, FIST, ONBELT, arm_r=R(0.17, 0.32, -0.23), arm_l=L(0.19, 0.33, 0.23))
VEE = dict(aim=(0.05, 1, -0.30), aup=(-1, 0.05, 0))
mv("usmash", "Koko_Smash_U", [
    (7, J(CROUCHED, both(-0.16, 0.76, 0.36, aim=(0.2, 1, 0.1), aup=(-1, 0.2, 0), rel=0)), "out"), (15, J(CROUCHED, body(-0.165, 28, chest=(12, 0, 0), look=(-8, 0)), both(-0.10, 0.88, 0.37, rel=0, **VEE))), (17, {}),
    (20, J(CROUCHED, body(-0.115, 14, chest=(2, 0, 0), look=(-18, 0)), both(-0.10, 1.03, 0.36, rel=0, **VEE)), "in"), (22, J(body(-0.13, 16, chest=(4, 0, 0), look=(-18, 0)), both(-0.11, 0.95, 0.37, rel=0, **VEE)), "out"),
    (25, both(-0.10, 0.98, 0.365, rel=0, **VEE)), (29, both(-0.11, 0.96, 0.37, rel=0, **VEE)), (41, J(STANCE, body(-0.045, 8, -6, chest=(3, 0, 0), look=(0, 0))), "inout")],
   at=[("xy", 4.4, 15.5), ("xy", -4.4, 15.5), ("xy", 0.0, 23.5)], smooth=False)
PALMS = J(body(-0.170, 52, chest=(8, 0, 0), look=(-4, 0)), {"leg.l": FL(-0.02, 0.085, 0.20, 12, pole=(0.7, 0, 1)), "leg.r": FR(-0.02, 0.085, -0.20, 12, pole=(0.7, 0, -1))}, OPEN, ONBELT, tail((-1, 0.6), (-0.8, 1), (0, 1), (0.5, 0.6)),
          arm_r=R(0.27, 0.07, -0.15, palm=DOWN, fing=(1, -0.05, 0), pole=(-0.5, 0.2, -1)), arm_l=L(0.27, 0.07, 0.15, palm=DOWN, fing=(1, -0.05, 0), pole=(-0.5, 0.2, 1)))
LOWGUNS = both(0.02, 0.20, 0.44, aim=(0, 0, 1), aup=UP, rel=0, pole=(-0.5, 1, 0.3))
def _spin(y): return turned(J(PALMS, LOWGUNS, body(-0.170, 52, chest=(8, 0, 0), head=(-46, 0, 0))), y)
mv("dsmash", "Koko_Smash_D", [
    (5, J(_spin(0), both(-0.06, 0.55, 0.38, aim=(0.3, 0, 1), rel=0)), "out"), (7, {}), (10, _spin(-24), "out"), (13, _spin(40), "in"), (15, _spin(110), "linear"), (17, _spin(180), "linear"), (19, _spin(250), "linear"), (21, _spin(312), "linear"), (26, _spin(356), "out"),
    (31, {}), (42, J(STANCE, body(-0.06, 11, -6, chest=(4, 0, 0), look=(2, 0)), hips={"at": (0, -0.06, 0), "rot": (11, 354, 0)}, head={"rot": (-13, 6, 0)}), "inout"), (50, J(STANCE, hips={"at": (0, -0.045, 0), "rot": (7, 350, 0)}), "inout")],
   at=[("xy", 8.6, 2.8), ("xy", -8.6, 2.8)], recover=False, smooth=False, contact=True)

# --- aerials ---------------------------------------------------------------------------------------------------------------------------
RING = both(-0.10, 0.60, 0.54, aim=(0, 0, 1), aup=UP, pole=(-0.6, 1, 0))
CURLED = J(FIST, ONBELT, tail((-0.5, -0.9), (0.9, -0.5), (0.6, 0.8), (-0.5, 0.9), curl=0), arm_r=R(0.20, 0.38, -0.17, pole=(-0.3, 0, -1), rel=1), arm_l=L(0.21, 0.39, 0.17, pole=(-0.3, 0, 1), rel=1), leg_r=FR(0.17, 0.29, -0.13, 14, rel=1), leg_l=FL(0.16, 0.28, 0.13, 14, rel=1))
def _ball(d, up=0.05, sv=RING): return J(CURLED, sv, body(up, d, chest=(20, 0, 0), spine=(10, 0, 0), head=(10, 0, 0)))
mv("nair", "Koko_Air_N", [(5, _ball(30, 0.0, FOLDED), "out"), (11, _ball(120), "in"), (16, _ball(225), "linear"), (22, _ball(330), "linear"), (28, J(carried(AIR), PERCH, body(0, 366, chest=(6, 0, 0), head=(-4, 0, 0))), "out"), (36, J(carried(AIR), hips={"at": (0, 0, 0), "rot": (366, 0, 0)}))], air=True, smooth=False, recover=False,
   at=[("xy", 0, 7.0)])
JETS = both(-0.42, 0.80, 0.29, aim=(-1, 0.05, 0.1), rel=0, pole=(-0.3, 1, 0.6))
mv("fair", "Koko_Air_F", [(6, J(body(0, -4, -30, chest=(-6, -24, 0), look=(4, 0)), TUCK, FIST, both(-0.24, 0.88, 0.32, aim=(-0.8, -0.3, 0.2)), arm_r=R(-0.14, 0.62, -0.28, pole=(-1, 0.1, -0.5)), arm_l=L(0.22, 0.52, 0.12)), "out"),
    (10, J(body(0, 40, 22, chest=(10, 24, 0), look=(14, 0)), JETS, tail((-1, 0.7), (-1, 0.4), (-1, 0.2), (-1, 0.4), curl=0.3), arm_r=R(0.52, 0.42, -0.02, pole=(-0.1, -0.2, -1), fing=(1, -0.3, 0), palm=(-0.3, -1, 0)), arm_l=L(-0.04, 0.44, 0.24, pole=BACK_L), leg_r=FR(-0.26, 0.24, -0.12, 60), leg_l=FL(-0.20, 0.20, 0.12, 55)), "in"),
    (13, J(both(-0.33, 0.84, 0.30, aim=(-1, 0.15, 0.1), rel=0, pole=(-0.3, 1, 0.6)))), (17, JETS), (29, AIR, "inout")], at=[(10, "handslot.r"), (10, "chest", 0.6)], air=True, smooth=False)
REAR = both(-0.46, 0.88, 0.29, aim=AFT, aup=UP, rel=0, pole=(0, 1, 0.8))
mv("bair", "Koko_Air_B", [(5, J(body(0, 10, chest=(8, 0, 0), look=(0, 0)), TUCK, FIST, both(0.05, 1.05, 0.33, aim=(0.4, 1, 0), aup=(-1, 0.4, 0)), arm_r=R(0.22, 0.48, -0.14), arm_l=L(0.23, 0.49, 0.14)), "out"),
    (10, J(body(0, 22, chest=(6, 0, 0), look=(0, 0)), REAR, tail((-0.6, -1), (-0.2, -1), (0.2, -1), (0.5, -0.6)), arm_r=R(0.30, 0.46, -0.20), arm_l=L(0.31, 0.47, 0.20), leg_r=FR(0.06, 0.16, -0.14, 20), leg_l=FL(-0.02, 0.14, 0.14, 28)), "in"),
    (13, both(-0.32, 0.95, 0.31, aim=(-1, 0.3, 0), aup=(0.3, 1, 0), rel=0, pole=(0, 1, 0.8)), "out"), (17, REAR), (26, AIR, "inout")], at=[("xy", -9.0, 10.4)], air=True, smooth=False)
HEELS = {"leg.r": FR(0.02, 0.055, -0.09, -20, rel=1), "leg.l": FL(-0.02, 0.055, 0.09, -20, rel=1)}
def _upside(k, up=0.22, p=-150): return J(body(up, p, chest=(6, 0, 0), head=(16, 0, 0)), HEELS, FIST, both(0.16, 0.62 + k, 0.40, rel=0, pole=(0.4, -0.6, 1), **SKY), tail((-1, -0.3), (-1, 0.4), (-0.3, 1), (0.6, 0.6)), arm_r=R(0.05, 0.40, -0.28, rel=1), arm_l=L(0.06, 0.41, 0.28, rel=1))
mv("uair", "Koko_Air_U", [(0, J(carried(AIR))), (5, J(body(0.05, -56, chest=(16, 0, 0), head=(10, 0, 0)), CURLED, both(-0.10, 0.74, 0.40, rel=0, **SKY)), "out"), (10, _upside(0.08), "in"), (11, _upside(0.02)), (13, _upside(0.08)), (15, _upside(0.02)), (17, _upside(0.08)),
    (23, J(CURLED, FOLDED, body(0.08, -262, chest=(18, 0, 0), head=(10, 0, 0))), "inout"), (29, J(carried(AIR), body(0, -354, chest=(4, 0, 0), head=(-6, 0, 0))), "inout"), (32, J(carried(AIR), hips={"at": (0, 0, 0), "rot": (-354, 0, 0)}))],
   at=[("xy", 1.0, 16.0), ("xy", 1.0, 11.5)], air=True, smooth=False, recover=False)
def _down(u, l=0.285, k=0): return both(0.02, u, l, aim=(0.04 + k, -1, -0.10), aup=(1, 0, 0), rel=0, pole=(-0.8, 0.2, 1))         # beside his hips, straight down
mv("dair", "Koko_Air_D", [(7, J(body(0, 4, chest=(4, 0, 0), look=(14, 0)), FIST, TUCK, both(0.02, 0.86, 0.36, aim=(1, -0.5, 0)), arms(0.20, 0.56, 0.22)), "out"),
    (12, J(body(-0.02, 20, chest=(12, 0, 0), look=(34, 0)), _down(0.33), arms(0.12, 0.60, 0.32, pole=(-0.6, -0.4, 0.8)), leg_r=FR(0.10, 0.24, -0.13, 20), leg_l=FL(0.12, 0.25, 0.13, 16)), "in"),
    (15, J(body(0.07, 10, chest=(6, 0, 0), look=(30, 0)), _down(0.46, 0.30, 0.10)), "out"), (24, J(body(0.03, 14, chest=(8, 0, 0), look=(30, 0)), _down(0.38))), (34, AIR, "inout")], at=[("xy", 1.6, 0.5)], air=True, smooth=False)

# --- specials ----------------------------------------------------------------------------------------------------------------------------
def _march(p):  # the slow step under the volley: small enough to stand still in, long enough to walk with
    def leg(q):
        if q < 0.6: return 0.075 - 0.15 * (q / 0.6), 0.078
        u = (q - 0.6) / 0.4; return -0.075 + 0.15 * u * u * (3 - 2 * u), 0.078 + 0.035 * math.sin(math.pi * u)
    a, b = leg(p % 1), leg((p + 0.5) % 1)
    return {"leg.l": FL(a[0] + 0.02, a[1], 0.17), "leg.r": FR(b[0] - 0.02, b[1], -0.17)}
GUARD = J({"fist.r": 0.45, "fist.l": 0.45}, arms(0.20, 0.52, 0.165, pole=(-0.5, -0.8, 0.9), fing=(0.5, 0.85, -0.1), palm=(0.5, -0.4, -0.7)))   # light, empty hands up by his chest
def _fire(s, p, kick, base=GUARD):
    r, l = (kick if s == "r" else 0), (kick if s == "l" else 0)
    g = lambda q, k: on(q, 0.36 - 0.12 * k, 0.735 + 0.04 * k, 0.400, aim=(1, 0.18 * k, 0), rel=0, pole=(-0.3, 0.8, 1))
    return J(body(-0.065, 7 - 3 * kick, 0, chest=(3 - 3 * kick, 5 * (l - r), 0), look=(0, 0)), base, _march(p), g("r", r), g("l", l))
VOLLEY = [(22, _fire("r", 0, 0), "inout")] + [k for i, s in enumerate("rlrl") for k in ((24 + 4 * i, _fire(s, (2 + 4 * i) / 16, 0.0), "linear"), (25 + 4 * i, _fire(s, (3 + 4 * i) / 16, 1.0), "linear"), (27 + 4 * i, _fire(s, (5 + 4 * i) / 16, 0.15), "linear"))][:-1] + [(38, _fire("r", 1, 0), "linear")]
HIPS = {"arm.r": own(R(0, 0, 0, fing=(0.6, -0.5, 0.75), palm=(0.2, -0.4, 0.9), pole=(-0.6, 0.2, -1)), 0.050, 0.450, -0.275), "arm.l": own(L(0, 0, 0, fing=(0.6, -0.5, -0.75), palm=(0.2, -0.4, -0.9), pole=(-0.6, 0.2, 1)), 0.050, 0.450, 0.275)}
_LEAN = body(-0.075, -4, 0, chest=(-2, 0, 0), look=(0, 0))                              # feet wide, leaning back a little, his hands easy at his hips
mv("nspecial", "Koko_Heavy_Shot", [(7, J(body(-0.055, 3, 0, chest=(0, 0, 0), look=(0, 0)), WIDE, LOOSE, HIPS, pair(-0.10, 1.10, 0.44, aim=(1, 0.22, 0))), "out"), (14, J(_LEAN, pair(0.30, 0.76, 0.41, rel=0, pole=(-0.4, 0.8, 1))), "inout"), (17, {}),
    (19, J(body(-0.080, 1, 0, chest=(0, 0, 0), look=(0, 0), fwd=0.02), SHOT), "in"), (23, J(body(-0.085, -9, 0, chest=(-7, 0, 0), look=(0, 0), fwd=-0.03), pair(0.06, 0.86, 0.45, aim=(1, 0.20, 0), rel=0, pole=(-0.8, 0.7, 0.8))), "out"), (30, J(_LEAN, pair(0.14, 0.82, 0.43, aim=(1, 0.05, 0), rel=0, pole=(-0.7, 0.8, 0.9)))), (38, J(STANCE, body(-0.045, 5, -8, chest=(2, -3, 0), look=(0, 0))), "inout")], smooth=False)
mv("sspecial", "Koko_Servo_Slam", [
    (8, J(body(-0.070, -6, 0, chest=(-8, 0, 0), look=(0, 0)), WIDE, FIST, both(-0.20, 1.00, 0.33, aim=(0.8, 0.6, 0.1), aup=(-0.6, 0.8, 0)), arms(0.04, 0.42, 0.26)), "out"),
    (14, J(body(-0.095, 28, 0, chest=(10, 0, 0), look=(0, 0), fwd=0.10), STEP, pair(0.66, 0.600, 0.250, aim=(1, -0.04, -0.06), rel=0, pole=(-0.1, 1, 0.8)), arms(-0.06, 0.42, 0.27, pole=BACK_L)), "in"),
    (17, J(body(-0.100, 30, 0, chest=(12, 0, 0), look=(0, 0), fwd=0.11), pair(0.64, 0.565, 0.225, aim=(1, -0.10, -0.10), rel=0, pole=(-0.1, 1, 0.8))), "out"), (22, {}), (33, J(STANCE, body(-0.045, 6, -6, chest=(2, -2, 0), look=(0, 0))), "inout")],
   at=[(14, "gun.l", 0.6), (14, "ServoLower.L", 0.5)], smooth=False)
def _jet(k): return both(-0.02, 0.48 + k, 0.31, aim=(0.02, -1, 0.05), aup=(1, 0, 0), rel=0, pole=(-1, 0.3, 0.8))
THRUST = J(body(0.02, -4, chest=(-4, 0, 0), look=(-10, 0)), {"leg.r": FR(0.09, 0.21, -0.12, 26), "leg.l": FL(0.07, 0.19, 0.12, 30)}, FIST, _jet(0), tail((-0.8, -0.8), (-0.3, -1), (0, -1), (-0.3, -1)), arm_r=R(0.14, 0.50, -0.27, pole=(-1, 0, -0.6)), arm_l=L(0.15, 0.51, 0.27, pole=(-1, 0, 0.6)))
mv("uspecial", "Koko_Jet_Thruster", [(0, STANCE), (8, J(body(-0.11, 24, chest=(8, 0, 0), look=(-4, 0)), TUCK, {"leg.r": FR(0.04, 0.11, -0.15, 10), "leg.l": FL(0.07, 0.11, 0.15, 6)}, FIST, _jet(-0.08), arm_r=R(0.14, 0.36, -0.24), arm_l=L(0.15, 0.37, 0.24)), "out"), (11, THRUST, "in")]
   + [(f, J(THRUST, _jet(0.025 if i % 2 else 0.0), body(0.02, -4 - i % 2, chest=(-4, 0, 0), look=(-10, 0)))) for i, f in enumerate(range(14, 27, 3))] + [(38, FALL, "inout"), (48, FALL2)], at=[("xy", 0, -2.0)], air=True, smooth=False, recover=False)
CORE = own(L(0, 0, 0, fing=(-0.75, 0.55, -0.35), palm=(-0.6, -0.8, 0), pole=(0.1, -0.7, 1)), 0.325, 0.450, 0.060)                       # his left hand on the cell on his chest
CORE_UP = own(L(0, 0, 0, fing=(-0.55, 0.75, -0.35), palm=(-0.8, -0.6, 0), pole=(0.1, -0.7, 1)), 0.375, 0.470, 0.110)
RAP_UP = R(-0.02, 0.66, -0.38, aim=(-0.6, 0.2, 0.6), aup=(-0.3, 1, -0.3), pole=(-0.4, -0.6, -1))
RAP = own(R(0, 0, 0, aim=(-0.3, -0.3, 1), aup=(-0.75, 0.25, 0.65), pole=(-0.5, -0.4, -1)), -0.100, 0.530, -0.420)                        # the wrench on the side of the pack
mv("dspecialTap", "Koko_Core_Shock", [
    (3, J(body(-0.05, 12, chest=(10, 0, 0), look=(6, 0)), WIDE, FIST, both(0.04, 0.88, 0.33), arms(0.19, 0.47, 0.06, pole=(-0.2, -0.6, 1))), "out"),
    (6, J(body(-0.03, -9, chest=(-14, 0, 0), look=(-4, 0)), OPEN, both(-0.04, 0.96, 0.44, aim=(0.6, 0.1, 0.8)), arms(0.02, 0.52, 0.42, pole=(-0.8, -0.3, 0.4))), "in"), (10, {}), (18, J(STANCE, body(-0.04, 7, -8, chest=(3, -3, 0), look=(0, 0))), "inout")], smooth=False)

# --- grabs and throws: his own two hands, the blasters hovering just behind them --------------------------------------------------------
def _reach(f, u, w, **kw): return J(arms(f, u, w, **dict(dict(fing=(1, 0.05, -0.25), palm=(0, -0.1, -1), pole=(-0.3, -0.8, 0.8)), **kw)))
CLUTCH = {"fist.r": 0.62, "fist.l": 0.62}
OVERWATCH = both(0.14, 0.88, 0.33, aim=(1, -0.10, -0.12))
mv("grab", "Koko_Grab", [(4, J(body(-0.050, 0, chest=(-4, 0, 0), look=(0, 0)), WIDE, OPEN, both(-0.02, 0.98, 0.34), _reach(0.08, 0.50, 0.30, fing=(1, 0.3, 0.3))), "out"), (8, J(body(-0.070, 20, chest=(8, 0, 0), look=(0, 0), fwd=0.07), WIDE, OVERWATCH, _reach(0.50, 0.545, 0.165)), "in"), (11, J(CLUTCH, _reach(0.47, 0.545, 0.095)), "out"), (16, {}),
    (23, J(STANCE, body(-0.040, 6, -8, chest=(3, -3, 0), look=(0, 0))), "inout")], at=[("xy", 8.2, 7.4), ("xy", 4.8, 7.4)], smooth=False)
mv("dashGrab", "Koko_Grab_Dash", [(0, J(RUNPOSE)), (6, J(body(-0.11, 26, chest=(6, 0, 0), look=(0, 0)), SLIDE, OPEN, both(-0.12, 0.80, 0.36, rel=0), _reach(0.16, 0.42, 0.34, fing=(1, 0.2, 0.5))), "out"), (12, J(body(-0.150, 34, chest=(10, 0, 0), look=(-2, 0), fwd=0.05), SLIDE, both(0.12, 0.72, 0.34, rel=0), _reach(0.54, 0.42, 0.20)), "in"),
    (15, J(CLUTCH, _reach(0.51, 0.42, 0.10)), "out"), (21, {}), (29, J(STANCE, body(-0.050, 9, -8, chest=(3, -3, 0), look=(0, 0))), "inout")], at=[("xy", 9.0, 5.8), ("xy", 5.4, 5.8)], smooth=False)
PIV = J(body(-0.075, 14, 0, chest=(4, 0, 0), head=(-14, 0, 0)), {"leg.l": FL(0.0, 0.078, 0.10), "leg.r": FR(-0.06, 0.12, -0.20, 20)}, OPEN, both(0.02, 0.90, 0.35), arm_l=L(0.10, 0.44, 0.24, pole=BACK_L))
def _arc(y, f, l, **kw): return turned(J(PIV, arm_r=R(f, 0.52, -l, fing=(1, 0, 0.35), palm=(0.2, -0.1, 1), pole=(-0.4, -0.5, -1))), y)
mv("pivotGrab", "Koko_Grab_Pivot", [(0, turned(J(STANCE), -180)), (4, _arc(-150, 0.02, 0.40), "out"), (7, _arc(-75, 0.30, 0.34), "in"), (10, J(_arc(0, 0.47, 0.06), WIDE), "linear"), (13, J(_arc(14, 0.42, 0.02), WIDE, {"fist.r": 0.62, "fist.l": 0.4}, arm_l=L(0.36, 0.50, 0.12, fing=(1, 0, -0.3), palm=(0, 0, -1))), "out"), (18, {}), (26, J(STANCE), "inout")],
   at=[("xy", 8.0, 7.2), ("xy", 4.8, 7.2)], from_stance=False, smooth=False)
HOLD = J(body(-0.040, 4, 0, chest=(2, 0, 0), look=(0, 0)), WIDE, ONBELT, CLUTCH, OVERWATCH, _reach(0.40, 0.545, 0.095), tail(*TAIL_DIRS))
st("grabHold", "Koko_Grab_Hold", 41, [(0, HOLD), (20, J(HOLD, body(-0.050, 6, 0, chest=(3, 0, 0), look=(1, 0)), both(0.14, 0.895, 0.33, aim=(1, -0.08, -0.12)), _reach(0.405, 0.535, 0.095))), (40, HOLD)], loop=True)
def _poke(d=0): return J(HOLD, body(-0.050, 10, 22, chest=(4, 20, 0), look=(0, 0)), {"fist.r": 1.0}, arm_r=R(0.43 - d, 0.485, -0.02, pole=(-0.3, -0.5, -1), **KNUCK))
COCK = J(HOLD, body(-0.040, 1, -14, chest=(-2, -12, 0), look=(0, 0)), {"fist.r": 1.0}, arm_r=R(-0.06, 0.48, -0.27, pole=BACK_R))
mv("pummel", "Koko_Pummel", [(0, HOLD), (4, COCK, "out"), (7, _poke(), "in"), (9, {}), (12, J(HOLD, body(-0.045, 5, 2, chest=(0, 2, 0), look=(0, 0)), {"fist.r": 1.0}, arm_r=R(0.10, 0.47, -0.22, pole=BACK_R)), "out"), (18, HOLD, "inout"), (19, HOLD)], from_stance=False, recover=False, smooth=False)
HP = {"f": 1, "x": 6.4, "y": 7.2, "vh": -0.5}
def hold(*p): return [HP] + [{"f": f, "x": x, "y": y, "vh": v[0] if v else -0.5} for f, x, y, *v in p]
def thr(m, **kw): return dict(CHAR["moves"][m]["throw"], **kw)
mv("fthrow", "Koko_Throw_F", [(0, HOLD), (12, J(body(-0.075, -8, 0, chest=(-10, 0, 0), look=(0, 0)), WIDE, both(-0.04, 1.00, 0.34, aim=(1, 0.2, 0)), _reach(0.20, 0.52, 0.12)), "inout"),
    (19, J(body(-0.085, 26, 0, chest=(10, 0, 0), look=(0, 0), fwd=0.10), STEP, OPEN, both(0.10, 0.92, 0.33), _reach(0.53, 0.58, 0.13, fing=(0.35, 1, -0.05), palm=(1, -0.3, 0))), "in"),
    (23, J(body(-0.080, 18, 0, chest=(8, 0, 0), look=(0, 0), fwd=0.08), SHOT, LOOSE, arms(0.22, 0.44, 0.24)), "in"), (25, J(body(-0.060, 4, 0, chest=(-2, 0, 0), look=(0, 0), fwd=0.05), KICKED), "out"), (32, J(both(0.20, 0.86, 0.32, rel=0))), (43, STANCE, "inout")],
   from_stance=False, smooth=False, patch={"hold": hold((12, 3.8, 7.4), (19, 9.0, 8.0))})
mv("bthrow", "Koko_Throw_B", [(0, HOLD), (7, J(body(-0.11, 18, chest=(8, 0, 0), look=(0, 0)), _reach(0.42, 0.44, 0.11), both(-0.02, 0.92, 0.37)), "out"), (14, J(body(-0.02, -8, chest=(-10, 0, 0), look=(-14, 0)), both(-0.10, 0.74, 0.46, aim=(0.2, 0.3, 1)), arms(0.10, 0.93, 0.13, fing=(-0.2, 1, 0), palm=(0, 0, -1), pole=(0.5, -0.2, 1))), "in"),
    (20, J(body(-0.05, -26, chest=(-18, 0, 0), look=(-14, 0)), OPEN, both(-0.22, 0.72, 0.42, aim=(-0.8, 0, 0.5), rel=0), arms(-0.18, 0.92, 0.16, fing=(-1, 0.5, 0), palm=(0, 0, -1), pole=(0.2, 0.6, 1)), tail((-0.7, -1), (-0.4, -0.8), (0, -1), (0.4, -0.8))), "linear"),
    (25, J(body(-0.03, 24, chest=(8, 0, 0), look=(4, 0)), FIST, REAR, arms(0.20, 0.44, 0.24)), "in"), (28, J(body(-0.06, 28, chest=(8, 0, 0), look=(4, 0)), both(-0.32, 0.95, 0.31, aim=(-1, 0.3, 0), aup=(0.3, 1, 0), rel=0, pole=(0, 1, 0.8))), "out"), (40, STANCE, "inout")],
   from_stance=False, smooth=False, patch={"hold": hold((7, 6.0, 5.8), (14, 1.0, 16.5), (20, -7.0, 12.5))})
mv("uthrow", "Koko_Throw_U", [(0, HOLD), (8, J(body(-0.13, 16, chest=(8, 0, 0), look=(0, 0)), _reach(0.36, 0.40, 0.12), both(0.0, 0.90, 0.36)), "out"), (15, J(body(0.02, -6, chest=(-6, 0, 0), look=(-22, 0)), OPEN, both(-0.08, 0.80, 0.42, aim=(0.4, 0.6, 0.4)), arms(0.16, 0.95, 0.12, fing=(0.2, 1, 0), palm=(0, 0.3, -1), pole=(0.6, -0.4, 1))), "in"), (18, {}),
    (28, J(body(-0.09, 10, chest=(4, 0, 0), look=(-18, 0)), LOOSE, both(-0.10, 0.94, 0.36, **SKY), arms(0.14, 0.42, 0.27)), "inout"), (33, J(body(-0.02, -6, chest=(-6, 0, 0), look=(-24, 0)), FIST, both(-0.09, 1.14, 0.32, **SKY)), "in"),
    (36, J(body(-0.06, -2, chest=(-4, 0, 0), look=(-22, 0)), both(-0.10, 1.00, 0.34, **SKY)), "out"), (42, both(-0.09, 1.06, 0.33, **SKY)), (51, STANCE, "inout")], from_stance=False, smooth=False, patch={"hold": hold((8, 5.6, 5.0), (15, 2.2, 18.0), (16, 2.0, 19.0))})
mv("dthrow", "Koko_Throw_D", [(0, HOLD), (10, J(body(0.0, -8, chest=(-8, 0, 0), look=(0, 0)), both(-0.06, 0.82, 0.42), arms(0.26, 0.86, 0.12, fing=(0.6, 1, 0), palm=(0, 0, -1), pole=(0.4, -0.5, 1))), "inout"), (20, J(body(-0.15, 42, chest=(16, 0, 0), look=(22, 0)), WIDE, both(-0.02, 0.84, 0.36, rel=0), arms(0.44, 0.17, 0.12, fing=(0.6, -1, 0), palm=(0, 0, -1), pole=(-0.4, 0.4, 1))), "in"),
    (23, J(body(-0.10, 26, chest=(12, 0, 0), look=(24, 0)), OPEN, both(0.30, 0.62, 0.28, aim=(0.55, -1, -0.15), aup=(1, 0.55, 0), rel=0, pole=(-0.2, 1, 0.8)), arms(0.16, 0.40, 0.28)), "out"),
    (26, J(body(-0.08, 14, chest=(6, 0, 0), look=(20, 0)), both(0.22, 0.74, 0.31, aim=(0.75, -0.75, 0), aup=(0.75, 0.75, 0), rel=0, pole=(-0.4, 1, 0.8))), "out"), (33, {}), (44, STANCE, "inout")],
   from_stance=False, smooth=False, patch={"hold": hold((10, 4.4, 15.0), (20, 6.8, 0.5, 0))})

# --- down and back up ----------------------------------------------------------------------------------------------------------------------
FLOORGUNS = both(-0.16, 0.14, 0.46, aim=(1, 0, 0.3), rel=0, pole=(-0.3, 1, 0.5))
BACK = J(body(-0.15, -80, chest=(4, 0, 0), head=(18, 0, 0)), ONBELT, FLOORGUNS, tail((-0.2, -1), (0.2, -1), (0.5, -0.8), (0.6, -0.4)), {"fist.r": 0.4, "fist.l": 0.4}, arm_r=R(-0.02, 0.44, -0.33, pole=(-0.8, 0, -0.8), rel=1), arm_l=L(-0.02, 0.44, 0.33, pole=(-0.8, 0, 0.8), rel=1),
         leg_r=FR(0.08, 0.10, -0.15, 0, rel=1), leg_l=FL(0.05, 0.085, 0.15, 0, rel=1))
FRONT = J(body(-0.22, 82, chest=(-6, 0, 0), head=(-46, 0, 0)), ONBELT, both(0.10, 0.38, 0.40, rel=0, pole=(-0.6, 1, 0.3)), tail((-1, 0.9), (-1, 0.5), (-1, 0), (-1, 0.2)), OPEN, arm_r=R(0.38, 0.06, -0.26, palm=DOWN, fing=(1, 0, 0.3), pole=(-0.2, 0.2, -1)), arm_l=L(0.38, 0.06, 0.26, palm=DOWN, fing=(1, 0, -0.3), pole=(-0.2, 0.2, 1)),
          leg_r=FR(-0.29, 0.11, -0.15, 76, pole=(0.3, -0.4, -1)), leg_l=FL(-0.28, 0.11, 0.15, 76, pole=(0.3, -0.4, 1)))
SEATED = J(body(-0.235, -14, chest=(14, 0, 0), look=(2, 0)), ONBELT, both(-0.06, 0.70, 0.36, rel=0), tail((-1, -0.1), (-1, 0), (-0.8, 0.4), (-0.3, 1)), {"fist.r": 0.3, "fist.l": 0.3}, arm_r=R(-0.18, 0.10, -0.24, palm=DOWN, fing=(-0.4, 0, -1), pole=(-1, 0.3, -0.4)), arm_l=L(-0.18, 0.10, 0.24, palm=DOWN, fing=(-0.4, 0, 1), pole=(-1, 0.3, 0.4)), leg_r=FR(0.24, 0.085, -0.15, -6), leg_l=FL(0.22, 0.085, 0.15, -6))
PUSHUP = J(FRONT, body(-0.10, 62, chest=(-4, 0, 0), look=(2, 0)), arm_r=R(0.27, 0.06, -0.19, palm=DOWN, fing=(1, 0, 0.1), pole=(-0.8, 0.2, -1)), arm_l=L(0.27, 0.06, 0.19, palm=DOWN, fing=(1, 0, -0.1), pole=(-0.8, 0.2, 1)), leg_r=FR(-0.22, 0.12, -0.15, 45), leg_l=FL(-0.20, 0.12, 0.15, 45))
RISE = J(SQUASH, STAND)
def _whip(a, f, l): return both(f, 0.20, l, aim=(math.cos(math.radians(a)), 0, math.sin(math.radians(a))), rel=0, pole=(-0.6, 1, 0.4))
mv("getupAttack", "Koko_Getup_Attack", [(0, BACK), (4, J(BACK, body(-0.14, -98, chest=(16, 0, 0), head=(30, 0, 0)), leg_r=FR(0.16, 0.26, -0.13, 0, rel=1), leg_l=FL(0.15, 0.26, 0.13, 0, rel=1)), "out"),
    (9, J(body(0.06, -46, chest=(10, 0, 0), look=(0, 0)), FIST, _whip(30, 0.0, 0.40), tail((-0.8, -1), (-0.5, -1), (0, -1), (0.3, -0.8)), leg_r=FR(0.20, 0.16, -0.16, 0), leg_l=FL(0.22, 0.16, 0.16, 0), arm_r=R(0.14, 0.36, -0.28, rel=0), arm_l=L(0.14, 0.36, 0.28, rel=0)), "in"),
    (13, J(SQUASH, body(-0.150, 26, chest=(8, 0, 0), look=(0, 0)), FIST, _whip(20, 0.28, 0.33)), "in"), (15, _whip(90, 0.0, 0.46), "linear"), (17, _whip(150, -0.36, 0.38), "linear"), (22, {}), (31, J(STANCE, body(-0.05, 9, -8, chest=(4, -4, 0), look=(0, 0))), "inout")],
   at=[("xy", 7.6, 3.4), ("xy", -7.6, 3.4)], from_stance=False, smooth=False)
SIDEGUNS = both(0.04, 0.26, 0.46, aim=(0, -0.05, 1), rel=0, pole=(-0.5, 1, 0.3))
mv("getupAttackDown", "Koko_Getup_Pushup", [(0, FRONT), (6, J(PUSHUP, body(-0.17, 74, chest=(-4, 0, 0), look=(0, 0)), both(0.0, 0.46, 0.38, aim=(0.4, 0, 1), rel=0)), "out"),
    (11, J(PUSHUP, body(0.02, 70, chest=(-8, 0, 0), look=(-4, 0)), SIDEGUNS, leg_r=FR(-0.24, 0.32, -0.30, 70, pole=(0.4, -0.6, -1)), leg_l=FL(-0.24, 0.32, 0.30, 70, pole=(0.4, -0.6, 1))), "in"),
    (13, both(0.04, 0.31, 0.40, aim=(0, 0.1, 1), rel=0, pole=(-0.5, 1, 0.3)), "out"), (15, SIDEGUNS), (22, J(SQUASH), "inout"), (33, J(STANCE, body(-0.04, 8, -8, chest=(4, -4, 0), look=(0, 0))), "inout")], at=[("xy", 8.0, 3.2), ("xy", -8.0, 3.2)], from_stance=False, smooth=False)
mv("getupAttackTrip", "Koko_Getup_Trip", [(0, SEATED), (6, J(CURLED, INHAND, body(-0.17, 34, -30, chest=(18, -20, 0), look=(6, 0)), {"fist.r": 1.0, "fist.l": 0.4}, both(-0.02, 0.72, 0.36, rel=0), arm_r=R(-0.14, 0.36, -0.36, aim=(0.3, 0.1, -1), aup=(-0.8, 0.5, -0.2), pole=(-1, 0, -0.5)), arm_l=L(0.24, 0.16, 0.20), leg_r=FR(-0.02, 0.09, -0.16, 16, rel=0), leg_l=FL(0.07, 0.085, 0.16, 8, rel=0)), "inout"),
    (11, J(SQUASH, INHAND, body(-0.145, 30, 14, chest=(8, 14, 0), look=(0, 0), fwd=0.05), {"fist.r": 1.0}, arm_r=R(0.45, 0.36, -0.06, aim=(0.5, -0.05, 1), aup=(1, 0.05, -0.35), pole=(-0.2, -0.2, -1))), "in"), (14, J(body(-0.140, 28, 34, chest=(8, 30, 0), look=(0, 0), fwd=0.05), arm_r=R(0.30, 0.34, 0.18, aim=(-0.6, 0, 1), aup=(0.7, 0, 0.8), pole=(0, -0.3, -1)))),
    (22, J(body(-0.07, 14, -4, chest=(6, -2, 0), look=(6, 0)), STAND, arm_r=TOBELT, arm_l=GL), "inout"), (23, J(ONBELT, {"fist.r": 0.5})), (30, J(STANCE), "inout")], at=[("xy", 7.8, 5.0), ("xy", -4.0, 5.0)], from_stance=False, smooth=False)
st("lie", "Koko_Lie", 61, [(0, BACK), (30, J(BACK, chest={"rot": (8, 0, 0)})), (60, BACK)], loop=True, contact=True)
st("lieFaceDown", "Koko_Lie_Front", 61, [(0, FRONT), (30, J(FRONT, chest={"rot": (-2, 0, 0)})), (60, FRONT)], loop=True, contact=True)
st("lieDown", "Koko_Lie_Fall", 27, [(0, J(BACK, body(-0.03, -30, chest=(4, 0, 0), head=(16, 0, 0)))), (8, J(BACK, body(-0.16, -70, chest=(10, 0, 0), head=(26, 0, 0))), "in"), (13, J(BACK, body(-0.11, -78, chest=(4, 0, 0), head=(22, 0, 0))), "out"), (18, BACK, "in"), (26, BACK)], from_stance=False, recover=False, smooth=False)
st("getUp", "Koko_Get_Up", 27, [(0, BACK), (9, SEATED, "inout"), (17, RISE, "inout"), (26, STANCE, "out")], from_stance=False)
st("getUpDown", "Koko_Get_Up_Front", 27, [(0, FRONT), (8, PUSHUP, "inout"), (16, RISE, "inout"), (26, STANCE, "out")], from_stance=False)
st("getUpTrip", "Koko_Get_Up_Trip", 23, [(0, SEATED), (12, RISE, "inout"), (22, STANCE, "out")], from_stance=False)

# --- the ledge ------------------------------------------------------------------------------------------------------------------------------
HANG = J(body(0, -4, chest=(-4, 0, 0), look=(-10, 0)), {"fist.r": 0.6, "fist.l": 0.6}, ONBELT, both(-0.20, 0.90, 0.33, aim=(0.8, 0.5, 0.1), aup=(-0.5, 0.8, 0)), tail((-0.8, -0.9), (-0.6, -1), (-0.8, -0.4), (-0.6, 0.6)), arm_r=R(0.19, 0.83, -0.19, fing=(1, 0.2, 0), palm=DOWN, pole=(-0.2, -0.6, -1)), arm_l=L(0.19, 0.83, 0.19, fing=(1, 0.2, 0), palm=DOWN, pole=(-0.2, -0.6, 1)), leg_r=FR(0.05, 0.13, -0.12, 24), leg_l=FL(-0.02, 0.095, 0.12, 34))
HANG2 = J(HANG, body(-0.008, -2, chest=(-3, 0, 0), look=(-11, 0)), both(-0.20, 0.915, 0.335, aim=(0.8, 0.5, 0.1), aup=(-0.5, 0.8, 0)), tail((-0.8, -0.9), (-0.7, -0.9), (-0.9, -0.2), (-0.5, 0.8)), leg_r=FR(0.0, 0.10, -0.12, 32), leg_l=FL(0.03, 0.12, 0.12, 26))
st(["hang", "ledgeWait"], "Koko_Hang", 41, [(0, HANG), (20, HANG2), (40, HANG)], loop=True, air=True)
mv("ledgeAttack", "Koko_Ledge_Attack", [(0, J(body(-0.08, 52, chest=(8, 0, 0), look=(-6, 0)), ONBELT, FIST, both(-0.10, 0.82, 0.36, rel=0), tail((-0.8, -1), (-0.6, -1), (-0.8, -0.4), (-1, 0.4)), arm_r=R(0.42, 0.16, -0.19), arm_l=L(0.42, 0.16, 0.19), leg_r=FR(0.0, 0.15, -0.13, 20), leg_l=FL(0.02, 0.15, 0.13, 20))),
    (11, J(body(0.12, 26, chest=(8, 0, 0), look=(2, 0)), TUCK, both(-0.04, 1.0, 0.36), tail((-1, 0.8), (-0.6, 1), (0.2, 1), (0.6, 0.6)), arm_r=R(0.24, 0.40, -0.22), arm_l=L(0.24, 0.40, 0.22)), "inout"),
    (15, J(body(-0.05, 6, -26, chest=(2, -22, 0), look=(0, 0)), STAND, both(-0.02, 0.98, 0.34), CURVE, arm_r=R(-0.06, 0.50, -0.28, pole=BACK_R), arm_l=L(0.20, 0.48, 0.16)), "out"),
    (19, J(body(-0.075, 16, 22, chest=(6, 22, 0), look=(0, 0)), STEP, SHOT, arm_r=R(0.42, 0.55, -0.02, pole=(-0.3, -0.6, -1), **KNUCK), arm_l=L(0.02, 0.44, 0.23, pole=BACK_L)), "in"), (23, KICKED, "out"), (28, {}), (38, J(STANCE, body(-0.04, 8, -4, chest=(4, 0, 0), look=(0, 0))), "inout")],
   at=[(19, "handslot.r"), (19, "hand.r", 0)], from_stance=False, smooth=False)

# --- the supers and the final smash ----------------------------------------------------------------------------------------------------------
CROSSED = J({"fist.r": 0.6, "fist.l": 0.6}, arm_r=own(R(0, 0, 0, fing=(0.05, 0.25, 1), palm=(-1, 0, 0.1), pole=(-0.1, -0.5, -1)), 0.255, 0.530, -0.020), arm_l=own(L(0, 0, 0, fing=(0.05, 0.25, -1), palm=(-1, 0, -0.1), pole=(-0.1, -0.5, 1)), 0.300, 0.495, 0.020))
def _barrage(i):    # arms crossed over his harness while the blasters do the work
    k, s = (1.0 if i % 2 else 0.0), "r" if i % 4 < 2 else "l"
    return J(_fire(s, 0, k, CROSSED), WIDE, body(-0.100, 11 - 4 * k, 0, chest=(5 - 3 * k, 5 * (1 if s == "l" else -1) * k, 0), look=(0, 0)))
mv("super1", "Koko_Rapid_Barrage", [(10, J(body(-0.08, 0, 0, chest=(-4, 0, 0), look=(0, 0)), WIDE, CROSSED, both(-0.06, 1.02, 0.34, aim=(1, 0.3, 0))), "out"), (17, J(_barrage(0), both(0.12, 0.88, 0.32, rel=0)), "inout")]
   + [(20 + 2 * i, _barrage(i), "linear") for i in range(19)] + [(62, J(_barrage(0), body(-0.090, 2, 0, chest=(-2, 0, 0), look=(0, 0)))), (76, STANCE, "inout")], smooth=False)
mv("super2Lunge", "Koko_Servo_Pin", [(0, STANCE), (4, J(body(-0.10, 14, chest=(4, 0, 0), look=(0, 0)), STAND, FIST, both(-0.18, 0.96, 0.33, aim=(1, 0.4, 0), rel=0), arms(-0.02, 0.42, 0.26)), "out"), (12, J(body(-0.09, 34, chest=(8, 0, 0), look=(0, 0), fwd=0.06), STEP, both(0.50, 0.62, 0.24, aim=(1, -0.04, -0.08), rel=0, pole=(-0.1, 1, 0.8)), arms(-0.06, 0.42, 0.27, pole=BACK_L)), "in"), (15, both(0.48, 0.60, 0.20, aim=(1, -0.06, -0.18), rel=0, pole=(-0.1, 1, 0.8)), "out"), (20, {}), (31, STANCE, "inout")],
   frames=32, kind="special", from_stance=False, recover=False, smooth=False, viewOnly=True)
PINNED = J(HOLD, FIST, pair(0.42, 0.745, 0.340, aim=(1, -0.12, -0.25), rel=0, pole=(-0.2, 1, 0.9)))
def _hitp(s, up=0.0, f=0.43, u=0.55, tool=False):
    y = 24 if s == "r" else -24
    ar = dict(aim=(0.5, 0, 1), aup=(1, 0.3, -0.3)) if tool else KNUCK
    a = dict(arm_r=R(f, u, -0.03, pole=(-0.3, -0.5, -1), **ar), arm_l=L(0.02, 0.45, 0.23, pole=BACK_L)) if s == "r" else dict(arm_l=L(f, u, 0.03, pole=(-0.3, -0.5, 1), **KNUCK), arm_r=R(0.02, 0.45, -0.23, pole=BACK_R))
    return J(PINNED, body(-0.05 + up, 10, y, chest=(4, y, 0), look=(0, 0)), STEP if s == "r" else STEP_R, INHAND if tool else ONBELT, **a)
KICKF = J(PINNED, body(0.02, -20, 16, chest=(4, 0, 0), look=(0, 0)), arm_r=R(-0.04, 0.42, -0.30), arm_l=L(0.10, 0.50, 0.28), leg_r=FR(0.34, 0.42, -0.05, -60), leg_l=FL(-0.02, 0.10, 0.13, 10))
KICKUP = J(PINNED, body(0.10, -52, chest=(8, 0, 0), look=(-6, 0)), arm_r=R(-0.10, 0.42, -0.30), arm_l=L(-0.10, 0.42, 0.30), leg_r=FR(0.34, 0.56, -0.08, -70), leg_l=FL(0.32, 0.52, 0.08, -70))
_combo = [(0, HOLD)] + [(6 + 5 * i, _hitp("rl"[i % 2], 0.01 * (i % 3), u=0.55 + 0.05 * (i % 3 - 1)), "in") for i in range(7)] + [(40, J(_hitp("l"), body(-0.07, 6, -30, chest=(0, -20, 0), look=(0, 0))), "out"), (45, KICKF, "in"), (48, {}),
          (50, J(PINNED, INHAND, body(-0.05, 2, -34, chest=(-2, -26, 0), look=(0, 0)), STEP, arm_r=WOUND, arm_l=L(0.26, 0.50, 0.14)), "out"), (52, _hitp("r", tool=True), "in"), (55, J(_hitp("r", tool=True), arm_r=R(0.28, 0.66, 0.18, aim=(-0.6, 0, 1), aup=(0.5, 0.5, 0.8), pole=(0, -0.4, -1)))),
          (57, J(_hitp("r", 0.02, u=0.62, tool=True)), "in"), (62, J(PINNED, ONBELT, body(-0.12, 20, chest=(8, 0, 0), look=(0, 0)), WIDE, arms(0.10, 0.36, 0.26)), "out"), (67, KICKUP, "in"), (70, {})]
_shots = [(75, J(PINNED, ONBELT, AIMED, body(-0.06, 6, chest=(0, 0, 0), look=(0, 0)), WIDE), "inout"), (77, J(RECOIL), "out"), (80, dict(AIMED)), (82, J(RECOIL), "out"), (85, dict(AIMED)), (92, J(AIMED, body(-0.09, 14, chest=(4, 0, 0), look=(0, 0), fwd=0.05)), "in")]
_flip = [(96, J(CURLED, FOLDED, body(0.16, -70, chest=(12, 0, 0), head=(8, 0, 0)), arm_r=R(0.16, 0.42, -0.22, rel=1), arm_l=L(0.16, 0.42, 0.22, rel=1)), "out"), (101, J(body(0.28, -180, chest=(20, 0, 0), head=(10, 0, 0))), "linear"), (106, J(body(0.12, -290, chest=(14, 0, 0), head=(0, 0, 0))), "linear"),
         (110, J(SQUASH, body(-0.12, -334, chest=(8, 0, 0), head=(-20, 0, 0))), "out"), (118, J(STANCE, hips={"at": (0, -0.045, 0), "rot": (-353, -10, 0)}), "inout")]
mv("super2Combo", "Koko_Servo_Pummel", _combo + _shots + _flip, from_stance=False, recover=False, smooth=False, contact=False)
SPREADOUT = both(-0.02, 0.94, 0.50, aim=(1, 0, 0.05), rel=0, pole=(-0.5, 1, 0.4))
FLEX = J(body(0.0, -6, chest=(-10, 0, 0), look=(0, 0)), FIST, ONBELT, CURVE, arm_r=R(0.04, 0.42, -0.34, pole=(-0.8, 0, -0.8)), arm_l=L(0.05, 0.43, 0.34, pole=(-0.8, 0, 0.8)), leg_r=FR(0.0, 0.10, -0.19, 20), leg_l=FL(0.05, 0.11, 0.19, 14))
def _bar(i): s = 1 if i % 2 else -1; return J(FLEX, body(0.0, -2 + s, 0, chest=(-4, 3 * s, 0), look=(0, 0)), one("l", 0.06 + 0.05 * s, 0.88, 0.45, aim=(1, 0.05 - 0.05 * s, -0.12), rel=0, pole=(-0.5, 1, 0.6)), one("r", 0.06 - 0.05 * s, 0.88, 0.45, aim=(1, 0.05 + 0.05 * s, -0.12), rel=0, pole=(-0.5, 1, 0.6)))
MERGED = pair(0.44, 0.560, 0.200, aim=(1, 0, -0.02), rel=0, pole=(-0.2, 1, 1))
mv("breaker", "Koko_Full_Arsenal", [(0, STANCE), (4, LOW, "out"), (9, RISE_AIR, "in"), (18, J(CURLED, FOLDED, body(0.02, 16, chest=(16, 0, 0), head=(4, 0, 0)), arm_r=R(0.20, 0.42, -0.14), arm_l=L(0.20, 0.42, 0.14), leg_r=FR(0.13, 0.25, -0.13, 14), leg_l=FL(0.12, 0.24, 0.13, 14)), "inout"), (26, J(FLEX, SPREADOUT), "in"), (36, J(FLEX, both(-0.02, 0.955, 0.51, aim=(1, 0, 0.05), rel=0, pole=(-0.5, 1, 0.4))))]
   + [(42 + 2 * i, _bar(i), "linear") for i in range(28)] + [(108, J(FLEX, body(0.0, -8, chest=(-8, 0, 0), look=(0, 0)), both(-0.06, 0.92, 0.42, rel=0)), "inout"), (113, J(FLEX, body(0.0, 10, chest=(6, 0, 0), look=(0, 0)), MERGED, arms(-0.06, 0.42, 0.26, pole=BACK_L)), "in"),
     (118, {}), (121, J(body(0.0, -8, chest=(-8, 0, 0), look=(0, 0)), both(0.22, 0.70, 0.20, aim=(1, 0.04, -0.02), rel=0, pole=(-0.3, 1, 1))), "out"), (127, J(body(0.0, -5, chest=(-6, 0, 0), look=(0, 0)), both(0.25, 0.69, 0.20, aim=(1, 0.02, -0.02), rel=0, pole=(-0.3, 1, 1)))), (136, {}), (150, FALL, "inout")], air=True, from_stance=False, recover=False, smooth=False)

# --- emotes ---------------------------------------------------------------------------------------------------------------------------------------
PROUD = J(body(-0.015, -5, 0, chest=(-10, 0, 0), look=(-6, 0)), WIDE, {"fist.r": 0.7, "fist.l": 0.7}, HIPS, tail(*TAIL_DIRS), both(0.0, 1.00, 0.36, aim=FWD))
SALUTE = both(-0.02, 1.08, 0.33, aim=(0.35, 1, -0.05), aup=(-1, 0.35, 0))
mv("tauntUp", "Koko_Emote_Proud", [(14, PROUD, "inout"), (22, J(PROUD, both(0.02, 0.93, 0.37, aim=(1, -0.2, 0)))), (30, J(PROUD, body(-0.005, -8, 0, chest=(-12, 0, 0), look=(-8, 0)), SALUTE), "in"), (44, SALUTE), (52, J(PROUD, both(0.03, 0.95, 0.36, aim=(1, -0.1, 0))), "inout"), (58, J(PROUD, body(-0.005, -8, 0, chest=(-12, 0, 0), look=(-8, 0)), SALUTE), "in"), (74, SALUTE), (82, PROUD, "inout"), (96, STANCE, "inout")], recover=False)
UPRIGHT = dict(aim=(1, 0.15, 0.2), aup=(0, 1, -0.15), pole=(-0.5, -0.8, -0.6))
FLIPHAND = R(0.24, 0.52, -0.20, **UPRIGHT)
mv("tauntDown", "Koko_Emote_Wrench", [(0, J(STANCE, EVEN)), (12, J(body(-0.030, 6, -8, chest=(4, -8, 0), look=(16, -10)), STAND, {"fist.r": 0.4}, arm_r=TOBELT), "inout"), (16, {"fist.r": 0.8}), (18, INHAND), (30, J(body(-0.030, 4, 0, chest=(2, 0, 0), look=(4, 4)), {"fist.r": 0.9}, arm_r=FLIPHAND), "inout"),
    (35, J(body(-0.050, 6, 0, chest=(4, 0, 0), look=(4, 4)), arm_r=R(0.24, 0.45, -0.20, **UPRIGHT)), "out"), (38, J(body(-0.015, 0, 0, chest=(-2, 0, 0), look=(-10, 4)), {"fist.r": 0.05}, EVEN, arm_r=R(0.23, 0.60, -0.21, **UPRIGHT)), "in"),
    (49, J(body(-0.020, -4, 0, chest=(-4, 0, 0), look=(-26, 4)), {"toss.r": 0.46, "cspin.r": 540.0}, arm_r=R(0.24, 0.53, -0.20, **UPRIGHT)), "out"), (60, J(body(-0.030, 2, 0, chest=(0, 0, 0), look=(0, 4)), {"toss.r": 0.0, "cspin.r": 1080.0, "fist.r": 0.4}, arm_r=FLIPHAND), "in"),
    (63, J(body(-0.045, 4, 0, chest=(2, 0, 0), look=(4, 4)), {"fist.r": 1.0}, arm_r=R(0.24, 0.46, -0.20, **UPRIGHT)), "out"), (71, J(body(-0.035, -2, -16, chest=(-2, -14, 0), look=(4, -28)), arm_r=RAP_UP), "inout"), (75, J(body(-0.045, 2, -18, chest=(0, -16, 0), look=(8, -30)), arm_r=RAP), "in"), (78, J(arm_r=RAP_UP), "out"), (81, J(arm_r=RAP), "in"),
    (89, J(body(-0.030, 6, -8, chest=(4, -8, 0), look=(14, -8)), arm_r=TOBELT), "inout"), (91, dict(ONBELT)), (93, {"fist.r": 0.4}), (100, STANCE, "inout")], recover=False)
SPIN0 = {"gspin.r": 0.0, "gspin.l": 0.0}
_flair = J(body(-0.030, -4, 0, chest=(-6, 0, 0), look=(-6, 0)), WIDE, HIPS, LOOSE, pair(-0.04, 1.19, 0.45, aim=(1, 0.15, 0.1)))
mv("tauntSide", "Koko_Emote_Gunslinger", [(0, J(STANCE, SPIN0)), (12, J(_flair, SPIN0), "inout"), (16, J(_flair, body(-0.045, -1, 0, chest=(-4, 0, 0), look=(-6, 6)))), (34, J(_flair, body(-0.028, -5, 0, chest=(-7, 0, 0), look=(-10, -6)), pair(-0.03, 1.215, 0.46, aim=(1, 0.15, 0.1)))),
    (56, J(_flair, body(-0.040, -3, 0, chest=(-5, 0, 0), look=(-6, 4)), {"gspin.r": 1440.0, "gspin.l": 1440.0}), "inout"), (62, J(body(-0.060, 9, 0, chest=(4, 0, 0), look=(0, 0)), SHOT, HIPS), "in"), (78, {}), (91, J(STANCE, {"gspin.r": 1440.0, "gspin.l": 1440.0}), "inout")], recover=False)
PING = {"fist.l": 0.75, "point.l": 1.0, "fist.r": 0.7}
PINGED = both(0.03, 1.00, 0.36, aim=(1, 0.22, 0.10))
_tapup = J(body(-0.030, -2, 4, chest=(-4, 4, 0), look=(12, 2)), STAND, PING, PERCH, arm_l=CORE_UP, arm_r=HIPS["arm.r"])
_tapin = J(_tapup, body(-0.042, 2, 4, chest=(0, 4, 0), look=(14, 2)), arm_l=CORE)
mv("tauntLeft", "Koko_Emote_Ping", [(14, _tapup, "inout"), (20, _tapin, "in"), (23, {}), (28, _tapup, "out"), (34, _tapin, "in"), (37, J(_tapin, PINGED), "in"), (42, J(PROUD, {"point.l": 0.3}, body(-0.010, -6, 0, chest=(-10, 0, 0), look=(-6, 6)), PINGED, arm_r=HIPS["arm.r"], arm_l=L(0.20, 0.58, 0.29, fing=(0.3, 1, 0.2), palm=(0.4, 0, -1), pole=(-0.4, -0.8, 1)), head={"rot": (10, 0, 7)}), "out"), (56, {}), (70, J(PERCH)), (89, STANCE, "inout")], recover=False)

# --- dodges -------------------------------------------------------------------------------------------------------------------------------------------
BALL = J(CURLED, FOLDED)
PATH = {45: 0.09, 90: 0.13, 135: 0.21, 180: 0.22, 225: 0.16, 270: 0.08}
TU = (-0.12, 32, dict(chest=(24, 0, 0), spine=(14, 0, 0), head=(18, 0, 0)))
for nm, cl, n, s in (("roll", "Koko_Rig_Roll", 31, 1), ("rollBack", "Koko_Rig_Roll_Back", 31, -1), ("techRoll", "Koko_Tech_Roll", 31, 1), ("techRollBack", "Koko_Tech_Roll_Back", 31, -1), ("ledgeRoll", "Koko_Ledge_Roll", 33, 1)):
    MOVES.append(somersault(nm, [nm], cl, n, s, STANCE, BALL, J(SQUASH, STAND), PATH, TU))
GLIDE = J(body(0, 22, chest=(8, 0, 0), look=(4, 0)), LOOSE, ONBELT, both(-0.38, 0.82, 0.38, aim=(-0.8, 0.1, 0.5), pole=(-0.2, 1, 0.5)), tail((-1, 0.6), (-1, 0.5), (-0.9, 0.4), (-0.8, 0.6)), arm_r=R(0.06, 0.45, -0.21, pole=BACK_R), arm_l=L(0.07, 0.46, 0.21, pole=BACK_L), leg_r=FR(0.08, 0.23, -0.12, 24), leg_l=FL(0.05, 0.21, 0.12, 30))
st("airDodge", "Koko_Jet_Fin_Glide", 31, [(0, AIR), (4, GLIDE, "out"), (20, J(GLIDE, body(0, 18, chest=(6, 0, 0), look=(4, 0)), both(-0.38, 0.84, 0.39, aim=(-0.8, 0.1, 0.5), pole=(-0.2, 1, 0.5)))), (30, FALL, "inout")], air=True)

# --- moves that share a clip, and everything else he does --------------------------------------------------------------------------------------------
SAME = {"counterHit": "dashAttack", "nspecialAmp": "nspecial", "sspecialAmp": "sspecial", "uspecialAmp": "uspecial", "dspecialAmp": "dspecialTap", "burst": "dair"}
from states_more import more_states
ARMS = {"CROSS_R": own(R(0, 0, 0, pole=(0, -0.7, -1)), 0.28, 0.58, -0.02), "CROSS_L": own(L(0, 0, 0, pole=(0, -0.7, 1)), 0.32, 0.60, 0.02), "UP_R": R(0.08, 0.80, -0.30, pole=(-0.3, -0.4, -1)), "UP_L": L(0.08, 0.80, 0.30, pole=(-0.3, -0.4, 1)),
        "OUT_R": R(-0.06, 0.60, -0.40, pole=(-1, -0.5, -0.3)), "OUT_L": L(-0.06, 0.60, 0.40, pole=(-1, -0.5, 0.3)), "DOWN_R": R(0.05, 0.33, -0.25), "DOWN_L": L(0.07, 0.34, 0.25), "TUCK_R": R(0.18, 0.42, -0.17), "TUCK_L": L(0.20, 0.43, 0.17),
        "PUSH_R": R(0.32, 0.58, -0.14, fing=(0.4, 1, 0), palm=(1, -0.3, 0)), "PUSH_L": L(0.32, 0.58, 0.14, fing=(0.4, 1, 0), palm=(1, -0.3, 0)), "FLOOR_R": R(0.28, 0.13, -0.20, pole=(-0.7, 0.3, -1)), "FLOOR_L": L(0.28, 0.13, 0.20, pole=(-0.7, 0.3, 1))}
_look = J(body(-0.035, 0, 6, chest=(-4, 6, 0), look=(-8, 24)), one("l", 0.12, 0.93, 0.36, aim=(0.5, 0.2, -0.9)), arm_l=L(0.17, 0.50, 0.21), arm_r=R(0.06, 0.40, -0.26))        # one blaster turns round to look at him; he taps it away
FIDGET = (71, [(14, _look, "inout"), (28, J(_look, one("l", 0.12, 0.95, 0.35, aim=(0.4, 0.05, -0.9)))), (34, J(_look, {"fist.l": 0.1}, arm_l=L(0.17, 0.72, 0.30, fing=(0.2, 1, 0), palm=(0.2, 0, 1), pole=(-0.2, -0.8, 1))), "in"), (38, J(one("l", 0.04, 0.98, 0.42, aim=(0.9, 0.3, 0.5))), "out"), (50, J(body(-0.040, 4, -4, chest=(0, -2, 0), look=(0, 0)), PERCH, arm_l=GL, arm_r=GR), "inout"), (70, dict(STANCE), "inout")])
_mine = {s for m in MOVES for s in m.get("state", [])}
for m in more_states("Koko", ARMS, 1.3, base=J(ONBELT, PERCH, {"fist.r": 0.5, "fist.l": 0.5}, tail(*TAIL_DIRS)), hang=HANG, fidget=FIDGET):
    if not set(m["state"]) & _mine: MOVES.append(m)
st("fallSpecial", "Koko_Fall_Helpless", 31, [(0, FALL), (15, J(FALL2, body(0, 6, chest=(8, 0, 0), look=(16, 0)))), (30, FALL)], loop=True, air=True)
st("thrownUp", "Koko_Thrown_Up", 25, [(0, J(body(0, -30, chest=(-12, 0, 0), head=(16, 0, 0)), ONBELT, PERCH, arm_r=R(0.10, 0.42, -0.32, rel=1), arm_l=L(0.10, 0.42, 0.32, rel=1), leg_r=FR(0.10, 0.12, -0.14, 20, rel=1), leg_l=FL(0.05, 0.11, 0.14, 20, rel=1))), (12, body(0, -36, chest=(-14, 0, 0), head=(20, 0, 0))), (24, body(0, -30, chest=(-12, 0, 0), head=(16, 0, 0)))], loop=True, air=True)
DASHLOW = J(LOW, body(-0.085, 34, chest=(8, 0, 0), look=(2, 0)), STEP, FINS)
for nm, cl, n in (("initialDash", "Koko_Dash_Start", 13), ("runStart", "Koko_Run_Start", 15)): st(nm, cl, n, [(0, STANCE), (5, DASHLOW, "inout"), (n - 1, RUNPOSE, "inout")], from_stance=False)
st("dashTurn", "Koko_Dash_Turn", 13, [(0, RUNPOSE), (4, J(DASHLOW, body(-0.11, 26, -20, chest=(8, 0, 0), look=(4, 10))), "out"), (12, RUNPOSE, "inout")], from_stance=False)
MOVES[:] = [m for i, m in enumerate(MOVES) if not ("state" in m and any(set(m["state"]) & set(n.get("state", [])) for n in MOVES[i + 1:]))]
finish(MOVES, STANCE, AIR)


# === Hand Stance: both blasters in his own hands, the backpack's metal hands empty ===========================================================
def gun(s, f, u, w, aim=FWD, aup=UP, pole=(-0.6, -0.9, 0.7), rel=0):
    """A hand with its blaster: where the wrist is on this body, the way the blaster points."""
    m = 1 if s == "l" else -1
    d = {"arm." + s: {"to": (f, u, w * m), "aim": (aim[0], aim[1], aim[2] * m), "aup": (aup[0], aup[1], aup[2] * m), "pole": (pole[0], pole[1], pole[2] * m), "hand": (0, 0, 0), "rel": rel, "raw": 1}}
    return d
def guns(f, u, w, **kw): return dict(gun("l", f, u, w, **kw), **gun("r", f, u, w, **kw))
def jaw(k): return {"jaw.l": k, "jaw.r": k}
def claws(f, u, l, point=FWD, face=UP, k=1.0, pole=(-0.3, 1, 0.8), rel=0): return J(pair(f, u, l, aim=point, aup=face, pole=pole, rel=rel), jaw(k))   # the metal hands: the way their fingers point, the way the backs of them face
def grip(k): return {"servo." + s: {"to": (0.40, 0.55, 0.30 * m), "pole": (-0.2, 0.7, m), "rel": 0, "grab": k} for s, m in (("l", 1), ("r", -1))}      # the metal hands on the blasters in his own hands
INHANDS = J({"gun.l": 0.0, "gun.r": 0.0}, FIST, ONBELT)
FREE = claws(-0.13, 1.07, 0.48, point=(-0.15, 1, 0.45), face=FWD, k=0.7, pole=(-0.6, 0.6, 0.6), rel=1)
FREE2 = claws(-0.14, 1.09, 0.49, point=(-0.20, 1, 0.50), face=FWD, k=0.8, pole=(-0.6, 0.6, 0.6), rel=1)
BACKC = claws(-0.50, 0.70, 0.40, point=(-1, 0.1, 0.25), face=UP, k=0.6)
WINGS = claws(-0.16, 1.14, 0.62, point=(-0.1, 0.6, 1), face=FWD, k=1.0, pole=(-0.3, 1, 0.3), rel=1)
LEVEL = guns(0.285, 0.530, 0.165)                                                        # both straight ahead at chest height, elbows bent
HIPGUN = J(gun("r", 0.170, 0.415, 0.290, aim=(1, 0.02, -0.06)), gun("l", 0.235, 0.425, 0.270, aim=(1, 0.02, -0.06)))
HSTANCE = J(body(-0.055, 13, -8, chest=(5, -4, 0), look=(0, 0)), STAND, FREE, tail(*TAIL_DIRS), INHANDS, HIPGUN)
HAIR = J(AIR, INHANDS, FREE, guns(0.20, 0.47, 0.30, aim=(1, -0.10, 0.05)))


def handed(p):
    """An Arm Stance pose as it is with the blasters in his hands and the metal hands empty."""
    q = {n: v for n, v in p.items() if not n.startswith(("clip.", "toss.", "cspin.", "gspin.", "point."))}
    if any(n.startswith("fist.") for n in q): q.update(FIST)
    if q.get("servo.l") == PERCH["servo.l"]: q.update(FREE)
    v = q.get("servo.l")
    if v and v in (SHOT["servo.l"], KICKED["servo.l"], MERGED["servo.l"], _bar(0)["servo.l"], _bar(1)["servo.l"]):         # the metal arms' shots are his own hands' now
        k = 1.0 if v in (KICKED["servo.l"], _bar(1)["servo.l"]) else 0.0
        q.update(J(claws(-0.18, 1.02, 0.56, point=(-0.2, 1, 0.7), face=FWD, k=0.8, pole=(-0.5, 0.7, 0.5)), guns(0.305 - 0.06 * k, 0.530 + 0.03 * k, 0.110 if v == MERGED["servo.l"] else 0.160, aim=(1, 0.16 * k, 0))))
    for s in "lr":
        a = q.get("arm." + s)
        if isinstance(a, dict) and (a.get("palm") == DOWN or a["to"][1] < 0.2 and not a.get("raw")) and not a.get("rel"):      # a hand on the floor: the blaster flat along it, clear of it
            q["arm." + s] = dict({k: v for k, v in a.items() if k not in ("palm", "fing")}, to=(a["to"][0], a["to"][1] + 0.055, a["to"][2]), aim=(1, 0.10, 0), aup=UP)
        elif isinstance(a, dict) and "fing" in a: q["arm." + s] = {k: v for k, v in a.items() if k not in ("palm", "fing")}
    return q


ARMSET = list(MOVES)
_ARM = len(MOVES)
def hst(states, clip, frames, keys, **kw): st(["hands:" + s for s in states], "Koko_H_" + clip, frames, keys, base="hands:idle", **kw)
def hmv(name, clip, keys, at=None, **kw):
    """A move of the Hand Stance's own: from his stance and back into it."""
    last = CHAR["moves"][name]["total"] if "frames" not in kw else kw["frames"] - 1
    home = HAIR if CHAR["moves"][name].get("kind") == "air" else HSTANCE
    if keys[0][0] > 0: keys = [(0, home)] + keys
    if keys[-1][0] < last: keys = keys + [(last, home, "inout")]
    mv(name, "Koko_H_" + clip, keys, at=at, from_stance=False, recover=False, base="hands:idle", **dict(dict(smooth=False), **kw))


def _hready(drop, pitch, f, u, t, sway=0):
    return J(HSTANCE, body(drop, pitch, -8, chest=(5, -4, sway), look=(0, 0), fwd=f), claws(-0.13 + 0.5 * f, 1.07 + u, 0.48, point=(-0.15, 1, 0.45 + 0.08 * t), face=FWD, k=0.7 + 0.15 * t, pole=(-0.6, 0.6, 0.6), rel=1),
             tail((-1, -0.25, 0.10 * t), (-0.9, 0.5, 0.16 * t), (-0.1, 1, 0.16 * t), (0.9, 0.45 + 0.2 * t, 0.10 * t)), gun("r", 0.170 + 1.3 * f, 0.415 + 0.7 * u, 0.290, aim=(1, 0.02 + u, -0.06)), gun("l", 0.235 + 1.3 * f, 0.425 + 0.7 * u, 0.270, aim=(1, 0.02 + u, -0.06)))
hst(["idle"], "Idle", 61, [(0, HSTANCE), (15, _hready(-0.074, 16, 0.024, -0.012, 1, 1.5)), (30, _hready(-0.052, 13, 0.0, 0.012, 0)), (45, _hready(-0.072, 9, -0.020, -0.010, -1, -1.5)), (60, HSTANCE)], loop=True)
hst(["air"], "Air", 41, [(0, HAIR), (20, J(HAIR, FREE2, guns(0.195, 0.455, 0.31, aim=(1, -0.12, 0.05)))), (40, HAIR)], loop=True, air=True)
def _hwalk(p):      # both blasters level as he goes, his chest square to them
    s, c, b = math.sin(TAU * p), math.cos(TAU * p), math.cos(2 * TAU * p - 0.6)
    return J(INHANDS, claws(-0.13, 1.07 + 0.014 * b, 0.48, point=(-0.15, 1, 0.45 + 0.08 * s), face=FWD, k=0.7, pole=(-0.6, 0.6, 0.6), rel=1), tail((-1, -0.1, 0.12 * s), (-0.9, 0.6, 0.2 * s), (-0.1, 1, 0.2 * s), (0.9, 0.4, 0.1 * s)), chest={"rot": (3, -4 * c, 2 * s)}, head={"rot": (-6, 2 * c, -2 * s)},
             **{k.replace(".", "_"): v for k, v in J(gun("r", 0.200 - 0.030 * c, 0.440 + 0.012 * b, 0.270), gun("l", 0.200 + 0.030 * c, 0.440 + 0.012 * b, 0.270)).items()})
def _hjog(p):
    s, c, b = math.sin(TAU * p), math.cos(TAU * p), math.cos(2 * TAU * p - 0.7)
    return J(_jog(p), INHANDS, claws(-0.20, 1.02 + 0.022 * b, 0.50, point=(-0.5, 1, 0.45), face=FWD, k=0.7, pole=(-0.6, 0.6, 0.6), rel=1), gun("r", 0.225 - 0.05 * c, 0.470 + 0.018 * b, 0.250, aim=(1, 0.05 * b, 0)), gun("l", 0.225 + 0.05 * c, 0.470 + 0.018 * b, 0.250, aim=(1, 0.05 * b, 0)))
def _hrun(p):       # low, both blasters out ahead of him
    s, c = math.sin(TAU * p), math.cos(TAU * p)
    return J(_run(p), INHANDS, BACKC, chest={"rot": (12, -7 * c, 0)}, **{k.replace(".", "_"): v for k, v in J(gun("r", 0.395 - 0.05 * c, 0.335 + 0.015 * s, 0.215, aim=(1, 0.04, 0)), gun("l", 0.395 + 0.05 * c, 0.335 - 0.015 * s, 0.215, aim=(1, 0.04, 0))).items()})
def hcycle(states, clip, frames, g, extra, travel=None): hst(states, clip, frames + 1, gait(frames, extra=extra, **g), loop=True, travel=travel or g["stride"] / g["duty"])
hcycle(["walkSlow"], "Walk", 32, dict(WALK, lean=6, drop=0.030), _hwalk)
hcycle(["walk"], "Jog", 22, JOG, _hjog)
hcycle(["run", "dash"], "Sprint", 18, RUN, _hrun, 1.9)
HRUN = gait(18, extra=_hrun, **RUN)[0][1]
for nm, cl, n in (("initialDash", "Dash_Start", 13), ("runStart", "Run_Start", 15)): hst([nm], cl, n, [(0, HSTANCE), (5, J(DASHLOW, INHANDS, BACKC, guns(0.30, 0.40, 0.23)), "inout"), (n - 1, HRUN, "inout")], from_stance=False)
hst(["dashTurn"], "Dash_Turn", 13, [(0, HRUN), (4, J(DASHLOW, INHANDS, BACKC, body(-0.11, 26, -20, chest=(8, 0, 0), look=(4, 10)), guns(0.26, 0.38, 0.27)), "out"), (12, HRUN, "inout")], from_stance=False)

# --- the swap: a crouch, the metal hands bring the blasters down in front of him, his hands snap on, they let go; and back again ------------
_MEET = guns(0.300, 0.520, 0.190, aim=(1, 0.05, 0))
_OPENH = J(OPEN, guns(0.185, 0.480, 0.275, aim=(1, 0.35, 0)))                              # his own hands up either side, open, waiting for them
_DIP = body(-0.095, 8, 0, chest=(2, 0, 0), look=(8, 0))
mv("dspecial", "Koko_Swap_To_Hands", [(0, J(STANCE, jaw(0.0), {"gun.l": 1.0, "gun.r": 1.0})), (6, J(_DIP, WIDE, OPEN, guns(0.130, 0.440, 0.330, aim=(1, 0.5, 0)), pair(0.30, 0.86, 0.46, rel=0, pole=(-0.3, 0.8, 1))), "inout"),
    (12, J(_DIP, _OPENH, pair(0.500, 0.590, 0.260, rel=0, pole=(-0.1, 0.8, 1))), "inout"), (14, J(_DIP, _OPENH, pair(0.480, 0.560, 0.225, rel=0, pole=(-0.1, 0.8, 1)))), (17, J(_DIP, FIST, _MEET, grip(1.0)), "in"), (18, {"gun.l": 0.0, "gun.r": 0.0}), (19, {}),
    (22, J(body(-0.070, 2, 0, chest=(-2, 0, 0), look=(0, 0)), _MEET, claws(0.42, 0.72, 0.44, point=(1, -0.3, 0.5), face=UP, k=1.0)), "out"), (27, J(body(-0.060, 8, -4, chest=(2, -2, 0), look=(0, 0)), claws(0.00, 1.06, 0.52, point=(0.2, 1, 0.6), face=FWD, k=0.9, pole=(-0.5, 0.7, 0.8)))), (34, HSTANCE, "inout")], recover=False, from_stance=False, smooth=False)
_FLICK = guns(0.170, 0.700, 0.330, aim=(0.15, 1, 0.05), aup=(-1, 0.15, 0), pole=(0.1, -1, 0.7))
hmv("dspecialH", "Swap_To_Arms", [(0, J(HSTANCE)), (5, J(body(-0.085, 14, 0, chest=(5, 0, 0), look=(4, 0)), WIDE, guns(0.240, 0.420, 0.290, aim=(1, -0.3, 0)), claws(0.05, 1.10, 0.50, point=(0.5, 1, 0.3), face=FWD, k=1.0)), "out"), (10, J(body(-0.045, -2, 0, chest=(-4, 0, 0), look=(-4, 0)), _FLICK, claws(0.26, 0.98, 0.52, point=(-0.2, 0.2, -1), face=UP, k=1.0)), "in"),
    (15, J(_FLICK, grip(1.0), jaw(0.0)), "in"), (16, {"gun.l": 1.0, "gun.r": 1.0}), (17, {}), (20, J(OPEN, body(-0.050, -4, 0, chest=(-5, 0, 0), look=(-4, 0)), guns(0.150, 0.600, 0.360, aim=(0.6, 1, 0.3)), pair(0.10, 1.05, 0.44, aim=(0.5, 1, 0), aup=(-1, 0.5, 0))), "out"), (26, J(STANCE, body(-0.050, 5, -6, chest=(0, -2, 0), look=(0, 0)), pair(-0.03, 1.20, 0.42, aim=(1, 0.12, 0.10)))), (32, STANCE, "inout")])

# --- specials --------------------------------------------------------------------------------------------------------------------------------------
def _spray(s, p, k):
    r, l = (k if s == "r" else 0), (k if s == "l" else 0)
    g = lambda q, k: gun(q, 0.300 - 0.055 * k, 0.525 + 0.022 * k, 0.160, aim=(1, 0.16 * k, 0))
    return J(INHANDS, body(-0.060, 13 - 2 * k, 0, chest=(4, 4 * (l - r), 0), look=(0, 0)), _march(p), claws(-0.18, 1.00 + 0.012 * k, 0.56, point=(-0.2, 1, 0.7), face=FWD, k=0.8, pole=(-0.5, 0.7, 0.5)), g("r", r), g("l", l))
hmv("nspecialH", "Rapid_Volley", [(6, J(_spray("r", 0, 0), STAND), "out"), (8, _spray("r", 0, 0))] + [k for i, s in enumerate("rlrl") for k in ((10 + 4 * i, _spray(s, (2 + 4 * i) / 16, 0.0), "linear"), (11 + 4 * i, _spray(s, (3 + 4 * i) / 16, 1.0), "linear"), (13 + 4 * i, _spray(s, (5 + 4 * i) / 16, 0.15), "linear"))][:-1] + [(24, _spray("r", 1, 0), "linear"), (33, J(_spray("r", 1, 0), STAND, body(-0.050, 11, chest=(4, 0, 0), look=(0, 0))))])
HSLIDE = {"leg.l": FL(0.30, 0.082, 0.10, -14), "leg.r": FR(-0.10, 0.11, -0.16, 52, pole=(1, -0.5, -0.4))}
STABLE = claws(-0.52, 0.34, 0.42, point=(-1, -0.25, 0.3), face=UP, k=0.9, pole=(-0.6, 0.9, 0.6))
def _kata(k, y, a=0.0): return J(HSLIDE, INHANDS, body(-0.150, -14 - 2 * k, y, chest=(8, y * 0.6, 0), look=(0, 0)), STABLE, tail((-1, 0.8), (-0.9, 0.6), (-0.6, 0.8), (0.2, 1)), gun("r", 0.330 - 0.05 * k, 0.420 + 0.02 * k, 0.150 + a, aim=(1, 0.05 + 0.12 * k, 0.8 * a)), gun("l", 0.330 - 0.05 * k, 0.420 + 0.02 * k, 0.150 + a, aim=(1, 0.05 + 0.12 * k, 0.8 * a)))
hmv("sspecialH", "Slide_Kata", [(4, J(body(-0.090, 20, -14, chest=(6, -10, 0), look=(0, 0)), STEP, guns(0.12, 0.42, 0.33, aim=(1, 0.1, 0.4)), claws(-0.30, 0.80, 0.50, point=(-1, 0.4, 0.4), k=0.8)), "out"), (9, _kata(0, -8, 0.12), "in"), (10, _kata(0, -7, 0.11)), (11, _kata(1, -5, 0.10), "linear"), (13, _kata(0, 0, 0.05)), (14, _kata(1, 1, 0.04), "linear"), (16, _kata(0, 6, 0.0)), (17, _kata(1, 7, 0.0), "linear"), (20, _kata(0, 8, 0.0)), (26, _kata(0, 4, 0.0)),
    (34, J(body(-0.080, 16, -4, chest=(6, -2, 0), look=(0, 0)), WIDE, FREE, guns(0.24, 0.44, 0.24)), "inout")], at=[(9, "foot.l"), (9, "Claw.L")])
def _hjet(k, j=0.0): return guns(0.055, 0.345 + 0.030 * k, 0.330, aim=(0.05 + j, -1, 0.06), aup=(1, 0, 0), pole=(-1, 0.2, 0.8))
HTHRUST = J(THRUST, INHANDS, body(0.02, -2, chest=(-2, 0, 0), look=(-12, 0)), WINGS, _hjet(0))
hmv("uspecialH", "Recoil_Boost", [(8, J(body(-0.115, 22, chest=(8, 0, 0), look=(-4, 0)), LOW, INHANDS, claws(-0.20, 0.90, 0.46, point=(-0.4, 1, 0.3), face=FWD, k=0.3, rel=1), guns(0.13, 0.36, 0.33, aim=(0.3, -1, 0), aup=(1, 0.3, 0))), "out"), (11, HTHRUST, "in")] + [(f, J(HTHRUST, _hjet(1.0 if i % 2 else 0.0, 0.06 * (i % 2)), claws(-0.16, 1.14 + 0.02 * (i % 2), 0.62, point=(-0.1, 0.6 - 0.15 * (i % 2), 1), face=FWD, k=1.0, pole=(-0.3, 1, 0.3), rel=1))) for i, f in enumerate(range(12, 27, 1))]
    + [(38, J(FALL, INHANDS, FREE, guns(0.12, 0.60, 0.36, aim=(1, 0.1, 0.4))), "inout"), (48, {})], air=True)

# --- jabs, tilts, the dash attack: the blasters' butts and barrels, and quick shots point-blank ------------------------------------------------------
hmv("jab1H", "Jab_1", [(2, J(body(-0.050, 8, 20, chest=(2, 18, 0), look=(0, 0)), STEP, gun("l", 0.06, 0.560, 0.360, aim=(0.5, 0.1, 1)), gun("r", 0.14, 0.460, 0.270)), "out"), (4, J(body(-0.060, 14, -22, chest=(4, -22, 0), look=(0, 0), fwd=0.10), gun("l", 0.400, 0.590, 0.050, aim=(1, 0, -0.45), pole=(-0.2, -0.6, 1))), "in"), (5, {}), (6, gun("l", 0.330, 0.545, -0.030, aim=(0.7, 0, -1), pole=(-0.2, -0.6, 1)), "out"), (11, J(body(-0.055, 13, -8, chest=(4, -6, 0), look=(0, 0), fwd=0.04), gun("l", 0.250, 0.470, 0.180)), "inout")], at=[(4, "muzzle.l", 0), (4, "hand.l", 0)])
hmv("jab2H", "Jab_2", [(0, J(HSTANCE, STEP, body(-0.055, 13, -10, chest=(4, -8, 0), look=(0, 0), fwd=0.04))), (3, J(body(-0.055, 9, -24, chest=(2, -22, 0), look=(0, 0), fwd=0.06), gun("r", 0.05, 0.570, 0.370, aim=(0.5, 0.1, 1)), gun("l", 0.20, 0.460, 0.250)), "out"), (5, J(body(-0.065, 16, 24, chest=(5, 24, 0), look=(0, 0), fwd=0.15), gun("r", 0.440, 0.590, 0.040, aim=(1, 0, -0.45), pole=(-0.2, -0.6, 1))), "in"), (6, {}), (8, gun("r", 0.340, 0.550, -0.050, aim=(0.7, 0, -1), pole=(-0.2, -0.6, 1)), "out"), (13, J(body(-0.055, 13, 0, chest=(4, 0, 0), look=(0, 0), fwd=0.05), HIPGUN), "inout")], at=[(5, "muzzle.r", 0), (5, "hand.r", 0)])
def _burst(k): return J(INHANDS, body(-0.065, 12 - 5 * k, 0, chest=(3 - 3 * k, 0, 0), look=(0, 0), fwd=-0.02 * k), WIDE, claws(-0.20, 1.00, 0.55, point=(-0.3, 1, 0.6), face=FWD, k=0.8), guns(0.305 - 0.06 * k, 0.530 + 0.03 * k, 0.150, aim=(1, 0.17 * k, 0)))
hmv("jab3H", "Jab_3", [(4, J(body(0.045, 4, 0, chest=(0, 0, 0), look=(0, 0)), FREE2, guns(0.22, 0.52, 0.21, aim=(1, 0.2, 0)), leg_r=FR(0.02, 0.17, -0.16, 12), leg_l=FL(0.10, 0.18, 0.16, 4)), "out"), (7, _burst(0), "in"), (8, _burst(0)), (9, _burst(1), "linear"), (11, _burst(0), "linear"), (12, _burst(1), "linear"), (14, _burst(0), "linear"), (15, _burst(1.3), "linear"), (20, _burst(0.2))])
hmv("dashAttackH", "Dash_Tackle", [(0, J(HRUN)), (5, J(SLIDE, INHANDS, body(-0.075, 26, 24, chest=(6, 18, 0), look=(0, 0)), BACKC, gun("r", 0.16, 0.44, 0.24), gun("l", 0.10, 0.46, 0.27)), "out"), (9, J(body(-0.120, 34, -34, chest=(8, -28, 0), look=(0, 0), fwd=0.08), SLIDE, gun("r", 0.24, 0.40, 0.18), gun("l", 0.30, 0.40, 0.16, aim=(1, 0, 0))), "in"), (12, J(body(-0.125, 30, -10, chest=(8, -8, 0), look=(0, 0), fwd=0.08), gun("r", 0.445, 0.430, 0.110)), "in"), (14, gun("r", 0.385, 0.455, 0.120, aim=(1, 0.2, 0)), "out"), (19, {}), (25, J(body(-0.080, 18, -4, chest=(6, -2, 0), look=(0, 0)), STAND, FREE, HIPGUN), "inout")], at=[(9, "chest", 1.0), (9, "chest", 0.0)])
hmv("ftiltH", "Tilt_F", [(4, J(body(-0.060, 2, 0, chest=(-4, 0, 0), look=(0, 0)), STAND, guns(0.110, 0.490, 0.235)), "out"), (7, J(body(-0.085, 22, 0, chest=(8, 0, 0), look=(0, 0), fwd=0.14), STEP, FREE2, guns(0.480, 0.490, 0.085)), "in"), (9, {}), (12, J(body(-0.080, 18, 0, chest=(6, 0, 0), look=(0, 0), fwd=0.11), guns(0.430, 0.480, 0.110))), (18, J(body(-0.060, 13, -6, chest=(5, -3, 0), look=(0, 0), fwd=0.03), STAND, HIPGUN), "inout")], at=[(7, "muzzle.l", 0), (7, "hand.l", 0)])
def _flare(s, k): return gun(s, 0.150 - 0.02 * k, 0.760 - 0.05 * k, 0.370, aim=(0.12, 1, 0.02), aup=(-1, 0.12, 0), pole=(0.2, -1, 0.7))
def _clap(u, l, k): return claws(-0.08, u, l, point=(0.1, 1, -0.35), face=FWD, k=k, pole=(-0.5, 0.2, 1), rel=1)
hmv("utiltH", "Tilt_U", [(3, J(body(-0.105, 14, 0, chest=(6, 0, 0), look=(-6, 0)), WIDE, guns(0.22, 0.42, 0.27, aim=(1, 0.3, 0)), _clap(1.00, 0.52, 1.0)), "out"), (6, J(body(-0.010, -4, 0, chest=(-6, 0, 0), look=(-14, 0)), STAND, _flare("l", 0), _flare("r", 0.6), _clap(1.18, 0.46, 1.0)), "in"), (7, J(_flare("l", 1), _flare("r", 0.2)), "linear"), (9, J(_flare("l", 0.4), _flare("r", 0)), "linear"), (10, _flare("r", 1), "linear"), (11, J(_clap(1.32, 0.10, 0.2)), "in"), (13, _flare("r", 0.4)), (16, _clap(1.28, 0.16, 0.3), "out"), (21, J(body(-0.050, 8, -6, chest=(3, -2, 0), look=(0, 0)), FREE2, HIPGUN), "inout")])

# --- smashes ------------------------------------------------------------------------------------------------------------------------------------------------
def _brace(f): return J(pair(f, 0.560, 0.235, aim=(0.2, 1, 0.1), aup=(1, -0.25, -0.35), rel=0, pole=(-0.3, 1, 1)), jaw(0.55))              # the metal hands clamped round his forearms
hmv("fsmashH", "Smash_F", [(7, J(body(-0.080, 4, 0, chest=(0, 0, 0), look=(0, 0)), WIDE, guns(0.200, 0.470, 0.200, aim=(1, 0.05, 0)), claws(0.05, 0.90, 0.48, point=(1, 0.3, -0.2), k=1.0)), "out"), (14, J(body(-0.105, 12, 0, chest=(4, 0, 0), look=(0, 0)), WIDE, guns(0.250, 0.520, 0.130), _brace(0.205)), "inout"), (17, {}),
    (22, J(body(-0.110, 20, 0, chest=(7, 0, 0), look=(0, 0), fwd=0.07), guns(0.430, 0.520, 0.090), _brace(0.370)), "in"), (24, {}), (28, J(body(-0.085, -10, 0, chest=(-10, 0, 0), look=(0, 0), fwd=-0.02), guns(0.240, 0.620, 0.170, aim=(1, 0.38, 0)), J(pair(0.17, 0.66, 0.29, aim=(0.2, 1, 0.1), aup=(1, 0.1, -0.35), rel=0, pole=(-0.3, 1, 1)), jaw(0.55))), "out"), (37, J(body(-0.085, -5, 0, chest=(-7, 0, 0), look=(0, 0)), guns(0.240, 0.560, 0.180, aim=(1, 0.15, 0)))), (47, J(HSTANCE, body(-0.055, 9, -6, chest=(3, -2, 0), look=(0, 0)), FREE2), "inout")])
def _vee(f, u, w): return guns(f, u, w, aim=(0.05, 1, -0.26), aup=(-1, 0.05, 0), pole=(0.1, -1, 0.8))
HLOW = J(CROUCHED, INHANDS, claws(-0.36, 0.72, 0.42, point=(-1, 0.5, 0.4), k=0.8, pole=(-0.4, 1, 0.5)))
hmv("usmashH", "Smash_U", [(7, J(HLOW, guns(0.20, 0.36, 0.30, aim=(0.6, 1, 0.1), aup=(-1, 0.6, 0))), "out"), (15, J(HLOW, body(-0.165, 28, chest=(12, 0, 0), look=(-8, 0)), _vee(0.150, 0.530, 0.390))), (17, {}), (20, J(HLOW, body(-0.100, 8, chest=(-2, 0, 0), look=(-18, 0)), _vee(0.110, 0.780, 0.390), claws(-0.34, 0.60, 0.48, point=(-1, -0.2, 0.5), k=1.0)), "in"), (22, J(body(-0.120, 12, chest=(0, 0, 0), look=(-18, 0)), _vee(0.10, 0.720, 0.400)), "out"), (25, _vee(0.105, 0.745, 0.395)), (29, _vee(0.10, 0.725, 0.400)), (41, J(HSTANCE, body(-0.055, 10, -6, chest=(4, 0, 0), look=(0, 0))), "inout")])
ARMOUT = guns(0.10, 0.300, 0.440, aim=(0, 0.02, 1), aup=UP, pole=(-0.4, 0.8, 0.3))
def _hspin(y): return turned(J(PALMS, INHANDS, body(-0.165, 40, chest=(6, 0, 0), head=(-38, 0, 0)), ARMOUT, claws(-0.38, 0.62, 0.34, point=(-1, 0.6, 0.2), k=0.4)), y)
hmv("dsmashH", "Smash_D", [(5, J(_hspin(0), guns(0.18, 0.34, 0.25, aim=(1, 0, 0.3))), "out"), (7, {}), (10, _hspin(-24), "out"), (13, _hspin(40), "in"), (15, _hspin(110), "linear"), (17, _hspin(200), "linear"), (19, _hspin(290), "linear"), (24, _hspin(356), "out"), (30, {}), (40, J(HSTANCE, hips={"at": (0, -0.075, 0), "rot": (15, 352, 0)}), "inout"), (48, J(HSTANCE, hips={"at": (0, -0.055, 0), "rot": (13, 352, 0)}), "inout")], contact=True)

# --- grabs and throws: the metal hands dart out past his shoulders ---------------------------------------------------------------------------------------------
def _dart(f, u, l, k, tilt=0.0): return claws(f, u, l, point=(1, tilt, -0.12), face=(0, 1, 0.25), k=k, pole=(-0.1, 1, 0.9))
KEEP = J(gun("r", 0.120, 0.430, 0.290), gun("l", 0.150, 0.440, 0.280))
hmv("grabH", "Grab", [(5, J(body(-0.060, 0, chest=(-4, 0, 0), look=(0, 0)), WIDE, KEEP, _dart(-0.02, 0.86, 0.47, 1.0)), "out"), (11, J(body(-0.080, 20, chest=(8, 0, 0), look=(0, 0), fwd=0.07), _dart(0.740, 0.600, 0.280, 1.0)), "in"), (14, _dart(0.700, 0.600, 0.200, 0.35), "out"), (19, {}), (26, J(body(-0.060, 12, -6, chest=(4, -3, 0), look=(0, 0)), claws(0.05, 0.96, 0.50, point=(0.6, 1, 0.3), face=FWD, k=0.6)), "inout")], at=[(11, "Claw.L"), (11, "ServoWrist.L")])
hmv("dashGrabH", "Grab_Dash", [(0, J(HRUN)), (7, J(body(-0.10, 24, chest=(6, 0, 0), look=(0, 0)), SLIDE, INHANDS, KEEP, _dart(0.00, 0.72, 0.48, 1.0)), "out"), (14, J(body(-0.140, 32, chest=(10, 0, 0), look=(-2, 0), fwd=0.05), SLIDE, _dart(0.760, 0.480, 0.290, 1.0)), "in"), (17, _dart(0.720, 0.480, 0.200, 0.35), "out"), (23, {}), (31, J(HSTANCE, body(-0.060, 13, -8, chest=(4, -3, 0), look=(0, 0))), "inout")], at=[(14, "Claw.L"), (14, "ServoWrist.L")])
HHOLD = J(body(-0.050, 6, 0, chest=(2, 0, 0), look=(0, 0)), WIDE, INHANDS, KEEP, _dart(0.500, 0.620, 0.190, 0.35), tail(*TAIL_DIRS))
hst(["grabHold"], "Grab_Hold", 41, [(0, HHOLD), (20, J(HHOLD, body(-0.060, 8, 0, chest=(3, 0, 0), look=(1, 0)), _dart(0.505, 0.610, 0.190, 0.35))), (40, HHOLD)], loop=True)
hmv("pummelH", "Pummel", [(0, HHOLD), (4, J(HHOLD, body(-0.045, 2, -16, chest=(-2, -14, 0), look=(0, 0)), gun("r", 0.02, 0.500, 0.330, aim=(1, 0.7, 0))), "out"), (7, J(HHOLD, body(-0.060, 14, 22, chest=(4, 20, 0), look=(0, 0)), gun("r", 0.385, 0.490, 0.040, aim=(0.5, 1, 0), aup=(-1, 0.5, 0))), "in"), (9, {}), (13, J(HHOLD, gun("r", 0.18, 0.450, 0.240)), "out"), (18, HHOLD, "inout"), (19, HHOLD)])
hmv("fthrowH", "Throw_F", [(0, HHOLD), (12, J(body(-0.080, -8, 0, chest=(-8, 0, 0), look=(0, 0)), WIDE, _dart(0.260, 0.660, 0.250, 0.35), guns(0.10, 0.46, 0.27)), "inout"), (19, J(body(-0.085, 22, 0, chest=(8, 0, 0), look=(0, 0), fwd=0.08), STEP, _dart(0.780, 0.680, 0.270, 1.0, 0.2), LEVEL), "in"), (23, J(body(-0.080, 14, 0, chest=(4, 0, 0), look=(0, 0), fwd=0.06), guns(0.320, 0.530, 0.140), claws(0.30, 0.86, 0.50, point=(1, 0.6, 0.3), k=1.0)), "in"), (24, guns(0.250, 0.555, 0.150, aim=(1, 0.17, 0)), "linear"), (26, guns(0.320, 0.530, 0.140), "linear"), (27, guns(0.250, 0.555, 0.150, aim=(1, 0.17, 0)), "linear"), (33, J(FREE2, LEVEL)), (43, HSTANCE, "inout")])
hmv("bthrowH", "Throw_B", [(0, HHOLD), (7, J(body(-0.11, 18, chest=(8, 0, 0), look=(0, 0)), _dart(0.48, 0.50, 0.19, 0.35)), "out"), (14, J(body(-0.02, -8, chest=(-10, 0, 0), look=(-14, 0)), claws(0.06, 1.42, 0.20, point=(0.1, 1, -0.1), face=(-1, 0.1, 0), k=0.35)), "in"), (20, J(body(-0.05, -24, chest=(-14, 0, 0), look=(-10, 0)), claws(-0.66, 1.08, 0.24, point=(-1, 0.4, 0), face=(-0.4, -1, 0), k=1.0), tail((-0.7, -1), (-0.4, -0.8), (0, -1), (0.4, -0.8))), "linear"),
    (25, J(body(-0.03, 18, chest=(8, 0, 0), look=(4, 0)), claws(-0.40, 0.86, 0.46, point=(-1, 0.4, 0.5), k=0.9), guns(-0.12, 0.520, 0.440, aim=(-1, 0, 0.12), pole=(-0.2, 0.8, 1))), "in"), (28, J(body(-0.06, 22, chest=(8, 0, 0), look=(4, 0)), guns(-0.05, 0.560, 0.450, aim=(-1, 0.3, 0.12), pole=(-0.2, 0.8, 1))), "out"), (40, HSTANCE, "inout")])
hmv("uthrowH", "Throw_U", [(0, HHOLD), (8, J(body(-0.12, 14, chest=(6, 0, 0), look=(0, 0)), _dart(0.42, 0.46, 0.19, 0.35)), "out"), (15, J(body(0.0, -6, chest=(-6, 0, 0), look=(-22, 0)), claws(0.14, 1.46, 0.20, point=(0.1, 1, 0), face=(-1, 0.1, 0), k=1.0)), "in"), (18, {}), (28, J(body(-0.09, 8, chest=(4, 0, 0), look=(-18, 0)), WINGS, _vee(0.16, 0.560, 0.370)), "inout"), (33, J(body(-0.02, -6, chest=(-6, 0, 0), look=(-24, 0)), _vee(0.12, 0.790, 0.370)), "in"), (36, J(body(-0.06, -2, chest=(-4, 0, 0), look=(-22, 0)), _vee(0.11, 0.720, 0.390)), "out"), (42, {}), (51, HSTANCE, "inout")])
hmv("dthrowH", "Throw_D", [(0, HHOLD), (10, J(body(0.0, -8, chest=(-8, 0, 0), look=(0, 0)), claws(0.36, 1.20, 0.22, point=(0.7, 1, 0), face=(-1, 0.7, 0), k=0.35)), "inout"), (20, J(body(-0.13, 34, chest=(12, 0, 0), look=(22, 0)), WIDE, claws(0.600, 0.240, 0.200, point=(0.5, -1, 0), face=(1, 0.5, 0), k=0.35), guns(0.10, 0.42, 0.30)), "in"), (23, J(body(-0.10, 24, chest=(10, 0, 0), look=(24, 0)), claws(0.30, 0.80, 0.52, point=(1, 0.4, 0.4), k=1.0), guns(0.330, 0.440, 0.150, aim=(0.55, -1, 0), aup=(1, 0.55, 0))), "out"), (26, J(body(-0.08, 14, chest=(6, 0, 0), look=(20, 0)), guns(0.270, 0.500, 0.170, aim=(0.75, -0.75, 0), aup=(0.75, 0.75, 0))), "out"), (33, {}), (44, HSTANCE, "inout")])

hmv("dtiltH", "Tilt_D", [(f, handed(k), *e) for f, k, *e in [(2, turned(SWEEP, -20), "out"), (5, turned(SWEEP, 70), "in"), (7, turned(SWEEP, 150), "linear"), (10, turned(SWEEP, 235), "linear"), (13, turned(SWEEP, 335), "out")]] + [(20, J(HSTANCE, hips={"at": (0, -0.055, 0), "rot": (13, 352, 0)}), "inout")], contact=True)
# --- the Swap Blast: the blasters slapped across from one pair of hands to the other, and the burst it makes throws all four of them wide ------
mv("swapBlast", "Koko_Swap_Blast", [(0, J(STANCE, jaw(0.0), {"gun.l": 1.0, "gun.r": 1.0})), (3, J(body(-0.115, 22, 0, chest=(10, 0, 0), look=(4, 0)), WIDE, OPEN, _OPENH, pair(0.480, 0.560, 0.225, rel=0, pole=(-0.1, 0.8, 1))), "out"), (4, J(FIST, _MEET, grip(1.0)), "in"), (5, {"gun.l": 0.0, "gun.r": 0.0}, "in"),
    (7, J(body(-0.050, -10, 0, chest=(-14, 0, 0), look=(-4, 0)), WIDE, guns(0.130, 0.620, 0.430, aim=(0.6, 0.5, 0.8)), claws(-0.30, 1.10, 0.66, point=(-0.4, 0.5, 1), face=FWD, k=1.0, pole=(-0.3, 1, 0.3))), "out"), (10, {}), (18, HSTANCE, "inout")], recover=False, from_stance=False, smooth=False)
hmv("swapBlastH", "Swap_Blast", [(0, J(HSTANCE)), (3, J(body(-0.115, 22, 0, chest=(10, 0, 0), look=(4, 0)), WIDE, guns(0.300, 0.520, 0.190, aim=(1, 0.05, 0)), claws(0.36, 0.86, 0.42, point=(1, -0.6, -0.4), face=UP, k=1.0)), "out"), (4, J(_MEET, grip(1.0), jaw(0.0)), "in"), (5, {"gun.l": 1.0, "gun.r": 1.0}, "in"),
    (7, J(OPEN, body(-0.050, -10, 0, chest=(-14, 0, 0), look=(-4, 0)), arms(0.02, 0.56, 0.42, pole=(-0.8, -0.3, 0.4)), pair(0.10, 1.02, 0.62, aim=(0.7, 0.4, 0.7), rel=0)), "out"), (10, {}), (18, STANCE, "inout")])

# --- aerials whose shots leave his hands ----------------------------------------------------------------------------------------------------------------------------
_aft = lambda k: guns(-0.110 + 0.07 * k, 0.520 + 0.05 * k, 0.430, aim=(-1, 0.02 + 0.25 * k, 0.05), aup=UP, pole=(-0.1, 0.7, 1))
hmv("bairH", "Air_B", [(5, J(HAIR, body(0, 8, chest=(6, 0, 0), look=(0, 0)), TUCK, guns(0.22, 0.50, 0.24)), "out"), (10, J(body(0, 22, chest=(6, 0, 0), look=(0, 0)), _aft(0), claws(-0.62, 0.72, 0.40, point=(-1, -0.05, 0.2), k=1.0), tail((-0.6, -1), (-0.2, -1), (0.2, -1), (0.5, -0.6)), leg_r=FR(0.06, 0.16, -0.14, 20), leg_l=FL(-0.02, 0.14, 0.14, 28)), "in"), (13, J(_aft(1), claws(-0.52, 0.80, 0.44, point=(-1, 0.2, 0.2), k=0.6)), "out"), (17, _aft(0.3))])
def _up2(k): return J({n: v for n, v in handed(_upside(k)).items()}, claws(-0.30, 0.62, 0.46, point=(-0.6, 0.4, 0.8), k=0.9), guns(0.16, 0.34 + 0.6 * k, 0.34, aim=UP, aup=AFT, pole=(0.3, -1, 0.8)))
hmv("uairH", "Air_U", [(0, J(carried(HAIR))), (5, J(HAIR, body(0.05, -56, chest=(16, 0, 0), head=(10, 0, 0)), handed(CURLED), FREE), "out"), (10, _up2(0.08), "in"), (11, _up2(0.02)), (13, _up2(0.08)), (15, _up2(0.02)), (17, _up2(0.08)), (23, J(handed(CURLED), FREE, body(0.08, -262, chest=(18, 0, 0), head=(10, 0, 0))), "inout"), (29, J(carried(HAIR), body(0, -354, chest=(4, 0, 0), head=(-6, 0, 0))), "inout"), (32, J(carried(HAIR), hips={"at": (0, 0, 0), "rot": (-354, 0, 0)}))], air=True)
hmv("dairH", "Air_D", [(7, J(HAIR, body(0, 4, chest=(4, 0, 0), look=(14, 0)), TUCK, guns(0.22, 0.52, 0.27, aim=(1, -0.4, 0))), "out"), (12, J(body(-0.02, 16, chest=(8, 0, 0), look=(34, 0)), WINGS, guns(0.150, 0.250, 0.230, aim=(0.05, -1, -0.05), aup=(1, 0, 0), pole=(-1, 0.3, 0.8)), leg_r=FR(0.10, 0.24, -0.16, 20), leg_l=FL(0.12, 0.25, 0.16, 16)), "in"), (15, J(body(0.07, 8, chest=(4, 0, 0), look=(30, 0)), guns(0.150, 0.380, 0.260, aim=(0.12, -1, -0.05), aup=(1, 0, 0), pole=(-1, 0.3, 0.8))), "out"), (24, {})], air=True)

# --- the barrage and the emotes ----------------------------------------------------------------------------------------------------------------------------------------
hmv("super1H", "Rapid_Barrage", [(10, J(body(-0.08, 2, 0, chest=(-2, 0, 0), look=(0, 0)), WIDE, WINGS, guns(0.20, 0.50, 0.22, aim=(1, 0.3, 0))), "out"), (17, _burst(0), "inout")] + [(20 + 2 * i, J(_spray("r" if i % 4 < 2 else "l", 0, 1.0 if i % 2 else 0.0), WIDE, body(-0.095, 14 - 3 * (i % 2), 0, chest=(5, 0, 0), look=(0, 0))), "linear") for i in range(19)] + [(62, _burst(0)), (76, HSTANCE, "inout")])
_twirl = lambda u: guns(0.210, u, 0.260, aim=(1, 0.1, 0.1))
def _wave(l, u): return claws(0.02, 1.16 + u, 0.44, point=(0.25, 1, l), face=FWD, k=1.0, pole=(-0.5, 0.3, 1), rel=1)
HPROUD = J(body(-0.020, -5, 0, chest=(-9, 0, 0), look=(-6, 0)), WIDE)
hmv("tauntUpH", "Emote_Proud", [(0, J(HSTANCE, SPIN0)), (14, J(HPROUD, _twirl(0.50), FREE2), "inout"), (18, SPIN0), (30, J(HPROUD, body(-0.030, -8, 0, chest=(-12, 0, 0), look=(-8, 0)), _twirl(0.53), _wave(-0.3, 0.06)), "in"), (44, _wave(-0.3, 0.06)), (52, J(HPROUD, _twirl(0.50), _wave(0.4, 0.0)), "inout"), (58, J(HPROUD, body(-0.030, -8, 0, chest=(-12, 0, 0), look=(-8, 0)), _twirl(0.53), _wave(-0.3, 0.06)), "in"), (74, {"gspin.r": 2160.0, "gspin.l": 2160.0}), (82, J(HPROUD, HIPGUN, FREE2), "inout"), (96, J(HSTANCE, {"gspin.r": 2160.0, "gspin.l": 2160.0}), "inout")], smooth=True)
hmv("tauntSideH", "Emote_Gunslinger", [(0, J(HSTANCE, SPIN0)), (12, J(HPROUD, _twirl(0.50), SPIN0, FREE2), "inout"), (14, SPIN0), (34, J(HPROUD, body(-0.040, -7, 0, chest=(-10, 0, 0), look=(-10, -8)), guns(0.200, 0.600, 0.300, aim=(1, 0.2, 0.15)))), (56, J(HPROUD, _twirl(0.48), {"gspin.r": 1800.0, "gspin.l": 1800.0}), "inout"), (62, J(body(-0.070, 12, 0, chest=(5, 0, 0), look=(0, 0)), LEVEL), "in"), (78, {}), (91, J(HSTANCE, {"gspin.r": 1800.0, "gspin.l": 1800.0}), "inout")])
_give = J(gun("r", 0.200, 0.600, 0.300), {"servo.r": dict(grip(1.0)["servo.r"])}, {"jaw.r": 0.0})                 # the metal hand minds his right blaster while he has the wrench
_mind = J(on("r", -0.02, 1.15, 0.45), {"jaw.r": 0.0})
_arm = next(m for m in ARMSET if m["move"] == "tauntDown")["keys"]
_trick = [(f + 7, dict({n: v for n, v in k.items() if not n.startswith(("servo.", "arm.l", "leg.", "tail", "fist.l", "gun."))}, **(_mind if f == 12 else {})), *e) for f, k, *e in _arm if 12 <= f <= 93]
hmv("tauntDownH", "Emote_Wrench", [(0, J(HSTANCE, EVEN)), (8, J(HSTANCE, EVEN, _give), "inout"), (9, {"gun.r": 1.0}), (12, J({"fist.r": 0.2}, on("r", 0.12, 1.00, 0.46, rel=0)), "out")] + _trick + [(106, J(HSTANCE, {"gun.r": 1.0, "fist.r": 0.3}, _give), "inout"), (107, {"gun.r": 0.0, "fist.r": 1.0}), (114, HSTANCE, "inout")], smooth=True)

# --- everything else, as the Arm Stance has it but with the blasters in his hands ---------------------------------------------------------------------------------------
_done = {s for m in MOVES[_ARM:] for s in m.get("state", [])}
_own = {m["move"][:-1] for m in MOVES[_ARM:] if m["move"].endswith("H")} | {"dspecial"}
for m in ARMSET:
    states = ["hands:" + s for s in m.get("state", []) if "hands:" + s not in _done]
    if ("state" in m and not states) or ("state" not in m and m["move"] in _own): continue
    n = dict(m, move="hands:" + m["move"], clip="Koko_H_" + m["clip"][5:], base="hands:idle")
    if states: n["state"] = states
    n["keys"] = [(f, handed(k), *e) for f, k, *e in m["keys"]]
    n["keys"][0] = (n["keys"][0][0], dict(J(INHANDS, jaw(0.7)), **n["keys"][0][1]), *n["keys"][0][2:])
    if m.get("data", {}).get("kind") == "air" or (m.get("data", {}).get("helpless")): n["base"] = "hands:air"
    MOVES.append(n)
