# Darwin's animations, every one keyed from the owner's description of it (docs/darwin-koko-moveset-2026-12-22.md), from a blank model:
#   (how to bake and install them: README.md, "A whole new set of clips at once")
#
# He is 0.95 tall with his brain (0.79 to the top of the collar): shoulders at f -0.04, u 0.58, l +-0.185, arms 0.38 to the wrist and
# hands 0.17 more; hips at u 0.275, legs 0.26, ankles at u 0.043, l +-0.114. The brain is a ball 0.13 across the middle standing on
# the collar (u 0.76): anything raised past it goes by at l 0.22 or wider. Only "brain_dome" ever changes size.
import math
from loco import gait, TAU
from posekit import *

HEIGHT, DESIGN_HEIGHT = 26.4, 24
MODEL_H = 0.953
RIGID_BELOW = 0
BODY_FRAME = ("head", "chest", "spine")
BAD_EDGES = 3600   # (his fur's fine triangles: the pictures are the judge)
FLOOR_FIT = True
FLOOR_SKIP = ("thumb", "index", "middle", "ring", "pinky")
SMOOTH = {"freq": 0.75, "damp": 0.75, "lead": 2}
SCALE_BONES = ("brain_dome",)
FOLD_MAX = {"arm": 143, "leg": 145}
_C = {k + str(j + 1): d[j] for k, d in dict(index=(28, 34), middle=(28, 34), ring=(28, 34), pinky=(28, 34), thumb=(19, 31)).items() for j in (0, 1)}     # (CURL in fighters/darwin/sculpt.py: his fist as it was sculpted)
FINGERS = {s: {"palm": (0.1, 0, -1 if s == "l" else 1), "curl": {k + "." + s: v for k, v in _C.items()}, "index": ("index1." + s, "index2." + s), "sculpted": True} for s in "lr"}
FIST_REST = 0.15
P = "plant"
FEET = {"leg.l": P, "leg.r": P}
R, FR = limb("r", (-0.5, -0.5, -1), (1, 0, -0.35))
L, FL = limb("l", (-0.5, -0.5, 1), (1, 0, 0.35))
BACK_R, BACK_L = (-1, 0.1, -0.7), (-1, 0.1, 0.7)
CHAR = character("darwin")
MOVES = []
mv, st = maker(CHAR, MOVES)
FIST = {"fist.r": 1.0, "fist.l": 1.0}
OPEN = {"fist.r": -0.12, "fist.l": -0.12}
LOOSE = {"fist.r": 0.8, "fist.l": 0.8}
POINT = {"fist.r": 0.95, "point.r": 1.0}
NOPOINT = {"point.r": 0.0}
def brain(k): return {"brain_dome": {"scale": k}}

# --- the stance: a heavy gorilla on two feet, fists low and ready ---------------------------------------------------------------
STAND = {"leg.l": FL(0.045, 0.043, 0.135), "leg.r": FR(-0.075, 0.043, -0.140)}
WIDE = {"leg.l": FL(0.03, 0.043, 0.185), "leg.r": FR(-0.05, 0.043, -0.185)}
STEP = {"leg.l": FL(0.12, 0.043, 0.135), "leg.r": FR(-0.13, 0.043, -0.150)}     # weight on the lead (left) foot
STEP_R = {"leg.l": FL(-0.12, 0.043, 0.145), "leg.r": FR(0.10, 0.043, -0.135)}
# (his key art: leaning in, the near fist hung low in front of his knee, the far one cocked before his belly; he rocks to and fro)
GR, GL = R(0.215, 0.235, -0.285, pole=(-0.7, 0.1, -1)), L(0.262, 0.300, 0.300, pole=(-0.2, -1, 0.8))   # (under his chin: it stood beside his face and hid it)
STANCE = J(body(-0.022, 13, -10, chest=(4, -4, 0), look=(4, 0)), STAND, LOOSE, brain(1.0), {"fist.r": 1.0, "fist.l": 1.0, "point.r": 0.0}, arm_r=GR, arm_l=GL)
BREATH = J(STANCE, body(-0.036, 16, -8, chest=(8, -4, 0), look=(4, 0)), arm_r=R(0.225, 0.205, -0.295, pole=(-0.7, 0.1, -1)), arm_l=L(0.252, 0.268, 0.312, pole=(-0.2, -1, 0.8)))
ROCK = J(STANCE, body(-0.012, 9, -12, chest=(2, -4, 0), look=(4, 0)), arm_r=R(0.200, 0.255, -0.290, pole=(-0.7, 0.1, -1)), arm_l=L(0.266, 0.326, 0.296, pole=(-0.2, -1, 0.8)))
AIR = J(body(0.0, 4, chest=(4, 0, 0), look=(4, 0)), LOOSE, brain(1.0), {"point.r": 0.0}, arm_r=R(0.10, 0.40, -0.40), arm_l=L(0.13, 0.42, 0.40), leg_r=FR(0.05, 0.095, -0.125, 18), leg_l=FL(-0.01, 0.080, 0.125, 24))
AIR2 = J(AIR, arm_r=R(0.095, 0.38, -0.41), arm_l=L(0.125, 0.40, 0.41), leg_r=FR(0.04, 0.085, -0.125, 22), leg_l=FL(0.0, 0.09, 0.125, 20))
FALL = J(AIR, body(0.0, 2, chest=(2, 0, 0), look=(10, 0)), arm_r=R(0.02, 0.60, -0.50, pole=(-0.6, -0.6, -0.4)), arm_l=L(0.03, 0.61, 0.50, pole=(-0.6, -0.6, 0.4)), leg_r=FR(0.06, 0.075, -0.14, 12), leg_l=FL(0.0, 0.065, 0.14, 16))
FALL2 = J(FALL, arm_r=R(0.02, 0.575, -0.51, pole=(-0.6, -0.6, -0.4)), arm_l=L(0.03, 0.585, 0.51, pole=(-0.6, -0.6, 0.4)), leg_r=FR(0.04, 0.07, -0.14, 16), leg_l=FL(0.02, 0.075, 0.14, 12))
TUCK = {"leg.r": FR(0.10, 0.17, -0.11, 14), "leg.l": FL(0.09, 0.16, 0.11, 14)}
KNEEL_BACK = {"leg.r": FR(-0.12, 0.12, -0.11, 50), "leg.l": FL(-0.09, 0.11, 0.11, 50)}

st("idle", "Darwin_Idle", 73, [(0, STANCE), (18, BREATH), (36, STANCE), (54, ROCK), (72, STANCE)], loop=True)
st("air", "Darwin_Air", 41, [(0, AIR), (20, AIR2), (40, AIR)], loop=True, air=True)
st("fall", "Darwin_Fall", 31, [(0, FALL), (15, FALL2), (30, FALL)], loop=True, air=True)

# --- walk, jog, the all-fours sprint, the crawl --------------------------------------------------------------------------------------
def _walk(p):   # rolling upright stride; elbows 15-20 degrees off his ribs, forearms well clear of his thighs; the brain level
    s, c = math.sin(TAU * p), math.cos(TAU * p)
    return J(LOOSE, chest={"rot": (4, -6 * c, 2.5 * s)}, head={"rot": (-7, 3 * c, -1.5 * s)},
             arm_r=R(0.05 - 0.13 * c, 0.262 + 0.012 * abs(c), -0.375, pole=(-0.8, 0, -0.9)), arm_l=L(0.05 + 0.13 * c, 0.262 + 0.012 * abs(c), 0.375, pole=(-0.8, 0, 0.9)))
def _jog(p):    # fists pumped slowly, one ahead of his waist and one behind
    c = math.cos(TAU * p)
    return J(FIST, chest={"rot": (5, -10 * c, 3 * math.sin(TAU * p))}, head={"rot": (-15, 6 * c, 0)},
             arm_r=R(0.10 - 0.17 * c, 0.33 + 0.05 * -c, -0.32, pole=(-1, -0.1, -0.7)), arm_l=L(0.10 + 0.17 * c, 0.33 + 0.05 * c, 0.32, pole=(-1, -0.1, 0.7)))
WALK = dict(stride=0.21, duty=0.62, lift=0.045, drop=0.018, bob=0.012, lean=4, yaw=6, arm_swing=0, toe=14, foot_len=0.14, heel_len=0.05)
JOG = dict(stride=0.24, duty=0.46, lift=0.075, drop=0.026, bob=0.018, lean=12, yaw=7, arm_swing=0, toe=18, foot_len=0.14, heel_len=0.05)
def cycle(states, clip, frames, g, extra):
    st(states, clip, frames + 1, gait(frames, extra=extra, **g), loop=True, travel=g["stride"] / g["duty"])
cycle(["walkSlow"], "Darwin_Walk", 40, WALK, _walk)
cycle(["walk"], "Darwin_Jog", 30, JOG, _jog)

FI = (0.15, -1, 0)      # a fist's knuckles into the floor
def four(up, pitch, fr, fl, lr, ll, look=4, chest=0):  # on all fours: hands (f, u), feet (f, u, toe)
    return J(body(up, pitch, chest=(chest, 0, 0), look=(look, 0)), FIST,
             arm_r=R(fr[0], fr[1], -0.27, fing=FI, palm=(-1, -0.15, 0), pole=(-0.7, 0.2, -1)), arm_l=L(fl[0], fl[1], 0.27, fing=FI, palm=(-1, -0.15, 0), pole=(-0.7, 0.2, 1)),
             leg_r=FR(lr[0], lr[1], -0.125, lr[2]), leg_l=FL(ll[0], ll[1], 0.125, ll[2]))
RUN = [(0, four(-0.045, 46, (0.42, 0.125), (0.40, 0.125), (-0.27, 0.12, 60), (-0.25, 0.10, 55))),
       (3, four(-0.055, 48, (0.31, 0.125), (0.29, 0.125), (-0.20, 0.16, 62), (-0.17, 0.15, 58))),
       (6, four(-0.050, 47, (0.18, 0.125), (0.16, 0.125), (-0.06, 0.15, 30), (-0.03, 0.14, 26), chest=4)),
       (9, four(-0.045, 44, (0.07, 0.14), (0.05, 0.145), (0.05, 0.075, 4), (0.08, 0.065, 2), chest=8)),
       (12, four(-0.050, 42, (0.10, 0.22), (0.08, 0.23), (0.00, 0.045, 0), (0.03, 0.045, 0), chest=6)),
       (15, four(-0.025, 41, (0.26, 0.27), (0.24, 0.28), (-0.11, 0.05, 12), (-0.08, 0.045, 6), chest=0)),
       (18, four(0.010, 42, (0.40, 0.21), (0.38, 0.22), (-0.23, 0.08, 45), (-0.21, 0.07, 38), chest=-4))]
RUN.append((21, RUN[0][1]))
st(["run", "dash"], "Darwin_Sprint", 22, [(f, k, "linear") for f, k in RUN], loop=True, travel=1.05)
RUNPOSE = RUN[0][1]

FLAT = (-0.12, -1, 0)
def _crawl(p):  # flat on his front: one forearm pulls while the other reaches, the opposite knee pushing a little
    def arm(q):
        if q < 0.6: return 0.47 - 0.26 * (q / 0.6), 0.045
        u = (q - 0.6) / 0.4; return 0.21 + 0.26 * (u * u * (3 - 2 * u)), 0.045 + 0.05 * math.sin(math.pi * u)
    def leg(q): return -0.36 + 0.07 * (0.5 - 0.5 * math.cos(TAU * q))
    (ar, hr), (al, hl) = arm(p), arm((p + 0.5) % 1)
    w = math.sin(TAU * p)
    return J(body(-0.150, 84, 0, 0, chest=(-10, 2 * w, 0), head=(-52, 0, 0)), OPEN,
             arm_r=R(ar, hr, -0.30, palm=(0, -1, 0), fing=(1, -0.1, 0.1), pole=(-0.3, 0.25, -1)), arm_l=L(al, hl, 0.30, palm=(0, -1, 0), fing=(1, -0.1, -0.1), pole=(-0.3, 0.25, 1)),
             leg_r=FR(leg(p + 0.5), 0.10, -0.15, 78, pole=(0.3, -0.3, -1)), leg_l=FL(leg(p), 0.10, 0.15, 78, pole=(0.3, -0.3, 1)))
st("crawl", "Darwin_Crawl", 41, [(f, _crawl(f / 40), "linear") for f in range(0, 40, 2)] + [(40, _crawl(0), "linear")], loop=True, contact=True, travel=0.26 / 0.6)

# --- jumps and landings ------------------------------------------------------------------------------------------------------------------
LOW = J(body(-0.085, 26, chest=(8, 0, 0), look=(2, 0)), STAND, FIST, arm_r=R(-0.06, 0.27, -0.38, pole=BACK_R), arm_l=L(-0.04, 0.28, 0.38, pole=BACK_L))
st("jumpSquat", "Darwin_JumpSquat", 12, [(0, STANCE), (4, LOW, "out"), (5, {}), (8, J(body(0.01, -2, look=(-6, 0)), arm_r=R(0.18, 0.66, -0.36), arm_l=L(0.20, 0.68, 0.36), leg_r=FR(-0.02, 0.06, -0.12, 30), leg_l=FL(0.02, 0.06, 0.12, 30)), "in"), (11, AIR, "out")], air=True)
st("djump", "Darwin_DoubleJump", 25, [(0, AIR), (4, J(body(0, 22, chest=(12, 0, 0), look=(10, 0)), TUCK, FIST, arm_r=R(0.16, 0.30, -0.26), arm_l=L(0.18, 0.31, 0.26)), "out"),
     (10, J(body(0, -6, chest=(-6, 0, 0), look=(-10, 0)), arm_r=R(0.10, 0.88, -0.34, pole=(-0.3, -0.5, -1)), arm_l=L(0.12, 0.89, 0.34, pole=(-0.3, -0.5, 1)), leg_r=FR(-0.03, 0.06, -0.12, 34), leg_l=FL(-0.01, 0.06, 0.12, 34)), "in"), (24, AIR, "inout")], air=True)
SQUASH = J(body(-0.095, 26, chest=(10, 0, 0), look=(4, 0)), WIDE, FIST, arm_r=R(0.14, 0.17, -0.34, pole=(-0.6, 0.2, -1)), arm_l=L(0.17, 0.18, 0.34, pole=(-0.6, 0.2, 1)))
st("land", "Darwin_Land", 17, [(0, J(FALL, STAND, body(-0.01, 6, look=(6, 0)))), (3, SQUASH, "out")], stance_end=True)

# --- jabs: two open-hand slaps and the clap ----------------------------------------------------------------------------------------------------
mv("jab1", "Darwin_Jab_1", [
    (3, J(body(-0.03, 4, 24, chest=(0, 20, 0), look=(2, 0)), STAND, {"fist.l": -0.12, "fist.r": 0.6}, arm_l=L(-0.02, 0.50, 0.50, palm=(1, 0, -0.3), fing=(-0.2, 0.1, 1), pole=(-1, -0.4, 0.2)), arm_r=R(0.16, 0.36, -0.27)), "out"),
    (5, J(body(-0.04, 10, -14, chest=(4, -14, 0), look=(2, 0)), STEP, arm_l=L(0.34, 0.50, 0.12, palm=(0.1, 0, -1), fing=(1, 0.1, 0), pole=(-0.3, -0.5, 1)), arm_r=R(-0.02, 0.32, -0.34, pole=BACK_R)), "in"),
    (8, J(body(-0.04, 11, -26, chest=(4, -24, 0), look=(2, 0)), arm_l=L(0.24, 0.47, -0.10, palm=(-0.6, 0, -1), fing=(0.9, 0, -0.6), pole=(0.3, -0.5, 1))), "out"),
    (12, {})], at=[(5, "handslot.l"), (5, "hand.l", 0)])
mv("jab2", "Darwin_Jab_2", [
    (0, J(body(-0.035, 10, -18, chest=(4, -14, 0), look=(2, 0)), STAND, OPEN)),
    (3, J(body(-0.03, 5, -28, chest=(0, -24, 0), look=(2, 0)), {"fist.r": -0.12}, arm_r=R(-0.02, 0.50, -0.50, palm=(1, 0, 0.3), fing=(-0.2, 0.1, -1), pole=(-1, -0.4, -0.2)), arm_l=L(0.18, 0.37, 0.27)), "out"),
    (6, J(body(-0.045, 13, 16, chest=(5, 16, 0), look=(2, 0)), STEP, arm_r=R(0.35, 0.49, -0.12, palm=(0.1, 0, 1), fing=(1, 0.05, 0), pole=(-0.3, -0.5, -1)), arm_l=L(-0.02, 0.33, 0.35, pole=BACK_L)), "in"),
    (9, J(body(-0.045, 14, 28, chest=(5, 26, 0), look=(2, 0)), arm_r=R(0.25, 0.46, 0.10, palm=(-0.6, 0, 1), fing=(0.9, 0, 0.6), pole=(0.3, -0.5, -1))), "out"),
    (13, {})], at=[(6, "handslot.r"), (6, "hand.r", 0)])
CLAP = J(body(-0.05, 15, 0, chest=(8, 0, 0), look=(2, 0)), STEP, arm_r=R(0.34, 0.48, -0.075, palm=(0, 0, 1), fing=(1, 0.12, 0.05), pole=(-0.2, -0.5, -1)), arm_l=L(0.34, 0.48, 0.075, palm=(0, 0, -1), fing=(1, 0.12, -0.05), pole=(-0.2, -0.5, 1)))
mv("jab3", "Darwin_Jab_3", [
    (6, J(body(-0.02, -8, 0, chest=(-14, 0, 0), look=(0, 0)), WIDE, OPEN, arm_r=R(-0.08, 0.60, -0.55, palm=(1, 0, 0), fing=(-0.1, 0.1, -1), pole=(-1, -0.4, -0.1)), arm_l=L(-0.08, 0.60, 0.55, palm=(1, 0, 0), fing=(-0.1, 0.1, 1), pole=(-1, -0.4, 0.1))), "out"),
    (9, CLAP, "in"), (15, J(CLAP, body(-0.055, 17, chest=(9, 0, 0), look=(2, 0)))),
    (22, J(body(-0.03, 8, chest=(2, 0, 0), look=(2, 0)), arm_r=R(0.24, 0.42, -0.24), arm_l=L(0.25, 0.43, 0.24)), "inout")],
   at=[(9, "handslot.r"), (9, "hand.r", 0)])

# --- dash attack: the chest slam ----------------------------------------------------------------------------------------------------------------------
CHEST = J(body(0.10, -10, chest=(-20, 0, 0), look=(-2, 0)), FIST, arm_r=R(-0.26, 0.42, -0.40, pole=(-0.6, 0.4, -1)), arm_l=L(-0.26, 0.42, 0.40, pole=(-0.6, 0.4, 1)), leg_r=FR(-0.17, 0.13, -0.13, 46), leg_l=FL(-0.12, 0.12, 0.13, 40))
BRACE = J(body(-0.105, 40, chest=(12, 0, 0), look=(8, 0)), WIDE, FIST, arm_r=R(0.26, 0.125, -0.27, fing=FI, palm=(-1, 0, 0), pole=(-0.6, 0.3, -1)), arm_l=L(0.28, 0.125, 0.27, fing=FI, palm=(-1, 0, 0), pole=(-0.6, 0.3, 1)))
mv("dashAttack", "Darwin_Dash_Attack", [
    (0, J(RUNPOSE)), (4, J(BRACE, body(-0.09, 40, chest=(6, 0, 0), look=(4, 0)), STEP), "out"), (8, CHEST, "in"),
    (15, J(CHEST, body(0.075, -4, chest=(-20, 0, 0), look=(0, 0)))), (19, J(body(0.03, 14, chest=(-8, 0, 0), look=(4, 0)), arm_r=R(0.12, 0.44, -0.40), arm_l=L(0.14, 0.45, 0.40), leg_r=FR(0.0, 0.10, -0.15, 10), leg_l=FL(0.06, 0.10, 0.15, 6)), "in"),
    (23, BRACE, "in"), (28, {})], at=[(8, "chest", 0.3), (8, "spine", 0.3), (14, "chest", 0.3), (14, "spine", 0.3)], smooth=False)

# --- tilts ---------------------------------------------------------------------------------------------------------------------------------------------
mv("ftilt", "Darwin_Tilt_F", [
    (5, J(body(-0.02, -6, 10, chest=(-10, 6, 0), look=(4, 0)), WIDE, {"fist.l": -0.12, "fist.r": 0.7}, arm_l=L(0.03, 0.90, 0.31, palm=(1, 0, 0), fing=(-0.1, 1, 0.15), pole=(-0.4, -0.4, 1)), arm_r=R(0.10, 0.34, -0.32)), "out"),
    (8, J(body(-0.10, 38, -12, chest=(16, -8, 0), look=(14, 0)), STEP, arm_l=L(0.37, 0.085, 0.13, palm=(0, -1, 0), fing=(1, -0.05, 0), pole=(-0.3, 0.3, 1)), arm_r=R(-0.14, 0.40, -0.36, pole=(-0.8, 0.4, -1))), "in"),
    (14, {}), (22, J(body(-0.04, 16, -4, chest=(6, 0, 0), look=(4, 0)), arm_r=GR, arm_l=L(0.25, 0.30, 0.27)), "inout")], at=[(8, "handslot.l"), (8, "lowerarm.l", 0.5)], smooth=False)
STAR = {"arm.r": R(-0.02, 0.80, -0.44, palm=(1, 0, 0), fing=(0, 0.6, -0.8), pole=(-1, 0, 0), rel=1), "arm.l": L(-0.02, 0.80, 0.44, palm=(1, 0, 0), fing=(0, 0.6, 0.8), pole=(-1, 0, 0), rel=1),
        "leg.r": FR(-0.02, 0.065, -0.21, 10, rel=1), "leg.l": FL(-0.02, 0.065, 0.21, 10, rel=1)}
def _wheel(up, roll, yaw=-88): return {"hips": {"at": (0, up, 0), "rot": (0, yaw, roll)}}
mv("utilt", "Darwin_Tilt_U", [
    (0, J(carried(STANCE))), (4, J(carried(dict(STAND)), body(-0.10, 34, -40, 0, chest=(14, 0, 0), head=(-10, 0, 0)), OPEN, arm_r=R(0.24, 0.16, -0.26, rel=1), arm_l=L(0.26, 0.16, 0.26, rel=1)), "out"),
    (7, J(STAR, body(0.02, 0, -88, 60, head=(6, 0, 0))), "in"), (9, _wheel(0.22, 115), "linear"), (12, _wheel(0.38, 200), "linear"), (15, _wheel(0.26, 285), "linear"),
    (19, J(_wheel(0.0, 352), {"leg.r": FR(-0.02, 0.06, -0.17, 0, rel=1), "leg.l": FL(-0.02, 0.06, 0.17, 0, rel=1)}), "linear"),
    (23, J(SQUASH, body(-0.085, 22, -50, 360, chest=(8, 0, 0), head=(-14, 20, 0))), "out"), (32, J(STANCE, hips={"at": (0, -0.022, 0), "rot": (9, -6, 360)}), "inout")],
   at=[("xy", 7.5, 12.0), ("xy", 0.0, 27.0), ("xy", -7.0, 15.0)], smooth=False, recover=False, air=True)
TAP = {"arm.r": R(0.235, 0.62, -0.10, fing=(-0.45, 0.88, 0.1), palm=(-0.88, -0.45, 0), pole=(0.1, -0.7, -1))}
mv("dtilt", "Darwin_Tilt_D", [
    (4, J(body(-0.055, 16, -4, chest=(8, 0, 0), head=(6, 0, 0)), STAND, POINT, TAP, arm_l=L(0.16, 0.26, 0.32)), "out"),
    (6, J(body(-0.075, 24, -4, chest=(14, 0, 0), head=(12, 0, 0)), brain(1.62), arm_r=R(0.27, 0.54, -0.12, fing=(-0.4, 0.9, 0.1), palm=(-0.9, -0.4, 0), pole=(0.1, -0.7, -1))), "in"),
    (9, brain(1.55)), (15, J(brain(1.0), body(-0.05, 14, -4, chest=(6, 0, 0), head=(-10, 0, 0)), {"point.r": 0.3}, arm_r=R(0.20, 0.42, -0.25)), "inout")],
   at=[("xy", 9.0, 7.0), ("xy", 5.5, 12.5)])

# --- smashes ----------------------------------------------------------------------------------------------------------------------------------------------
mv("fsmash", "Darwin_Smash_F", [
    (7, J(body(-0.10, 34, -22, chest=(10, -20, 0), look=(2, 0)), WIDE, FIST, arm_r=R(-0.20, 0.27, -0.30, pole=(-1, 0.4, -0.5)), arm_l=L(0.24, 0.20, 0.24, fing=(0.3, -1, 0), palm=(-1, -0.3, 0))), "out"),
    (10, {}), (12, J(body(0.09, 8, -10, chest=(-6, -10, 0), look=(8, 0)), arm_r=R(-0.02, 0.86, -0.30, pole=(-0.8, -0.2, -1)), arm_l=L(0.20, 0.44, 0.30), leg_r=FR(-0.10, 0.12, -0.13, 40), leg_l=FL(0.06, 0.14, 0.13, 20)), "inout"),
    (14, J(body(-0.115, 44, 14, chest=(18, 14, 0), look=(16, 0)), STEP, arm_r=R(0.38, 0.115, -0.10, fing=(0.15, -1, 0), palm=(-1, -0.15, 0), pole=(-0.4, 0.3, -1)), arm_l=L(-0.14, 0.34, 0.38, pole=(-0.8, 0.4, 1))), "in"),
    (30, {}), (46, J(body(-0.05, 18, 0, chest=(6, 0, 0), look=(4, 0)), STAND, arm_r=R(0.22, 0.24, -0.28), arm_l=GL), "inout")],
   at=[("xy", 13.5, 5.5), (14, "handslot.r")], patch={"+events": [{"f": 11, "t": "vel", "x": 2.0}, {"f": 14, "t": "velMul", "x": 0.25}]}, smooth=False)
TEMPLES = {"arm.r": R(0.055, 0.665, -0.265, fing=(-0.1, 0.75, 0.6), palm=(0.1, -0.5, 0.8), pole=(-0.2, -0.6, -1)), "arm.l": L(0.055, 0.665, 0.265, fing=(-0.1, 0.75, -0.6), palm=(0.1, -0.5, -0.8), pole=(-0.2, -0.6, 1))}
mv("usmash", "Darwin_Smash_U", [
    (6, J(body(-0.06, 12, chest=(6, 0, 0), look=(2, 0)), WIDE, {"fist.r": 0.05, "fist.l": 0.05}, TEMPLES, brain(1.15)), "out"),
    (9, brain(1.22)), (13, J(body(-0.09, 18, chest=(8, 0, 0), look=(8, 0)), brain(1.1)), "inout"),
    (16, J(body(0.0, -4, chest=(-6, 0, 0), look=(-6, 0)), brain(1.95), arm_r=R(0.02, 0.62, -0.48, palm=(0, 0.4, -1), fing=(0, 1, -0.3), pole=(-0.6, -0.8, -0.4)), arm_l=L(0.02, 0.62, 0.48, palm=(0, 0.4, 1), fing=(0, 1, 0.3), pole=(-0.6, -0.8, 0.4))), "in"),
    (22, brain(1.85)), (38, J(brain(1.0), body(-0.035, 10, chest=(4, 0, 0), look=(2, 0)), arm_r=R(0.10, 0.38, -0.38), arm_l=L(0.12, 0.39, 0.38)), "inout")],
   at=[("xy", 0.0, 22.5), ("xy", 0.0, 28.0), ("xy", 3.5, 18.0)])
mv("dsmash", "Darwin_Smash_D", [
    (7, J(body(0.0, -6, -62, chest=(-10, 0, 0), head=(-4, 44, 0)), carried(WIDE), FIST, arm_r=R(-0.02, 0.91, -0.29, pole=(-0.4, -0.3, -1), rel=1), arm_l=L(-0.02, 0.91, 0.29, pole=(-0.4, -0.3, 1), rel=1)), "out"),
    (10, {}), (15, J(body(-0.135, 26, -78, chest=(10, 0, 0), head=(-20, 40, 0)), {"leg.r": FR(0.02, 0.043, -0.17, rel=0, yaw=-60), "leg.l": FL(0.10, 0.043, -0.02, rel=0, yaw=-60)}), "in"),
    (15, J(arm_r=R(-0.34, 0.115, -0.13, fing=(-0.1, -1, 0), palm=(0, 0, 1), pole=(-0.8, 0.5, -0.3)), arm_l=L(0.36, 0.115, -0.13, fing=(0.1, -1, 0), palm=(0, 0, 1), pole=(0.8, 0.5, -0.3))), "in"),
    (28, {}), (42, J(body(-0.05, 14, -20, chest=(4, 0, 0), look=(4, 0)), STAND, arm_r=GR, arm_l=GL), "inout")],
   at=[(15, "handslot.l"), (15, "handslot.r"), ("xy", 12.5, 3.0), ("xy", -12.0, 3.0)], smooth=False)

# --- aerials ------------------------------------------------------------------------------------------------------------------------------------------------
SIDE_TAP = {"arm.r": R(0.06, 0.62, -0.30, fing=(-0.05, 0.72, 0.68), palm=(0.1, -0.68, 0.72), pole=(-0.2, -0.7, -1))}
NAIR = [(4, J(body(0, 8, chest=(6, 0, 0), look=(4, 0)), TUCK, POINT, SIDE_TAP, brain(1.12), arm_l=L(0.14, 0.40, 0.34)), "out"),
        (6, brain(1.3), "in"), (19, brain(1.2)), (26, J(AIR, brain(1.0), {"point.r": 0.4}), "inout")]
mv("nair", "Darwin_Air_N", NAIR, air=True)
mv("fair", "Darwin_Air_F", [
    (8, J(body(0, -12, chest=(-10, 0, 0), look=(4, 0)), KNEEL_BACK, {"fist.r": -0.05, "fist.l": -0.05}, arm_r=R(-0.03, 0.91, -0.27, palm=(1, 0, 0.2), fing=(-0.1, 1, 0), pole=(-0.3, -0.4, -1)), arm_l=L(-0.03, 0.91, 0.27, palm=(1, 0, -0.2), fing=(-0.1, 1, 0), pole=(-0.3, -0.4, 1))), "out"),
    (11, J(body(0, 6, chest=(4, 0, 0), look=(8, 0)), arm_r=R(0.24, 0.80, -0.24, palm=(0.6, -0.8, 0), fing=(0.8, 0.6, 0), pole=(-0.2, -0.3, -1)), arm_l=L(0.24, 0.80, 0.24, palm=(0.6, -0.8, 0), fing=(0.8, 0.6, 0), pole=(-0.2, -0.3, 1))), "in"),
    (14, J(body(0, 34, chest=(16, 0, 0), look=(20, 0)), arm_r=R(0.36, 0.26, -0.12, palm=(-0.3, -1, 0), fing=(0.9, -0.5, 0), pole=(0, 0.3, -1)), arm_l=L(0.36, 0.26, 0.12, palm=(-0.3, -1, 0), fing=(0.9, -0.5, 0), pole=(0, 0.3, 1))), "linear"),
    (20, J(arm_r=R(0.24, 0.17, -0.15, palm=(-0.8, -0.5, 0), fing=(0.5, -1, 0), pole=(0, 0.3, -1)), arm_l=L(0.24, 0.17, 0.15, palm=(-0.8, -0.5, 0), fing=(0.5, -1, 0), pole=(0, 0.3, 1)))), (32, AIR, "inout")],
   at=[(11, "handslot.r"), (14, "handslot.r"), (14, "hand.r", 0)], air=True, smooth=False)
mv("bair", "Darwin_Air_B", [
    (5, J(body(0, 10, 28, chest=(4, 26, 0), look=(0, 6)), TUCK, FIST, arm_r=R(0.22, 0.44, 0.02, pole=(0.4, -0.5, -1)), arm_l=L(0.16, 0.45, 0.16, pole=(-0.4, -0.6, 1))), "out"),
    (9, J(body(0, 8, -30, chest=(2, -30, 0), look=(4, -30)), {"leg.r": FR(-0.04, 0.10, -0.12, 26), "leg.l": FL(0.06, 0.12, 0.12, 16)}, arm_r=R(-0.36, 0.42, -0.22, pole=(-0.2, -0.3, -1), hand=(0, 0, 0)), arm_l=L(0.13, 0.46, 0.10, pole=(-0.2, -0.6, 1))), "in"),
    (15, J(body(0, 8, -36, chest=(2, -34, 0), look=(4, -30)))), (26, AIR, "inout")], at=[(9, "hand.r", 1.0), (9, "lowerarm.r", 0.4)], air=True, smooth=False)
mv("uair", "Darwin_Air_U", [
    (4, J(body(0, 10, -14, chest=(6, -12, 0), look=(-8, 0)), TUCK, FIST, arm_r=R(0.10, 0.30, -0.30, pole=(-1, -0.2, -0.5)), arm_l=L(0.17, 0.44, 0.24)), "out"),
    (7, J(body(0, 2, 0, chest=(-2, 0, 0), look=(-16, 0)), arm_r=R(0.18, 0.76, -0.26, fing=(0.1, 1, 0), palm=(-1, 0.1, 0), pole=(0.2, -0.6, -1))), "in"),
    (9, J(body(0.01, -4, 8, chest=(-6, 8, 0), look=(-24, 0)), {"leg.r": FR(-0.04, 0.07, -0.12, 34), "leg.l": FL(0.0, 0.07, 0.12, 34)}, arm_r=R(0.035, 0.945, -0.235, fing=(0, 1, 0), palm=(-1, 0, 0.2), pole=(0.3, -0.4, -1)), arm_l=L(0.02, 0.30, 0.34)), "linear"),
    (16, {}), (26, AIR, "inout")], at=[(7, "handslot.r"), (9, "handslot.r")], air=True, smooth=False)
DOWNFISTS = {"arm.r": R(0.15, 0.145, -0.085, fing=(0, -1, 0.05), palm=(0, 0.05, 1), pole=(0.2, 0.2, -1)), "arm.l": L(0.15, 0.145, 0.085, fing=(0, -1, -0.05), palm=(0, 0.05, -1), pole=(0.2, 0.2, 1))}
mv("dair", "Darwin_Air_D", [
    (9, J(body(0, -4, chest=(-6, 0, 0), look=(10, 0)), TUCK, FIST, arm_r=R(0.02, 0.88, -0.30, pole=(-0.3, -0.4, -1)), arm_l=L(0.02, 0.88, 0.30, pole=(-0.3, -0.4, 1))), "out"),
    (15, J(body(0, 22, chest=(16, 0, 0), look=(30, 0)), DOWNFISTS, leg_r=FR(-0.20, 0.17, -0.11, 60), leg_l=FL(-0.17, 0.16, 0.11, 60)), "in"), (30, {}), (42, AIR, "inout")],
   at=[(15, "handslot.r"), (15, "hand.r", 0)], air=True, smooth=False)

# --- specials -------------------------------------------------------------------------------------------------------------------------------------------------
GUN = {"arm.r": R(0.215, 0.44, -0.13, fing=(0.35, -1, 0.05), palm=(0, 0.05, 1), pole=(-0.6, 0.1, -1)), "arm.l": L(0.27, 0.43, 0.03, fing=(0.4, -0.35, -1), palm=(-0.5, 0.8, -0.4), pole=(0, -0.5, 1)), "fist.r": 0.62, "fist.l": 0.35}
KICK = J(GUN, arm_r=R(0.15, 0.475, -0.14, fing=(0.35, -1, 0.05), palm=(0, 0.05, 1), pole=(-0.6, 0.1, -1)), arm_l=L(0.21, 0.465, 0.03, fing=(0.4, -0.35, -1), palm=(-0.5, 0.8, -0.4), pole=(0, -0.5, 1)))
mv("nspecial", "Darwin_Banana_Laser", [
    (6, J(body(-0.03, 6, -14, chest=(2, -14, 0), look=(2, 0)), STAND, {"fist.r": 0.62}, arm_r=R(-0.08, 0.27, -0.30, pole=(-1, 0.2, -0.6)), arm_l=L(0.18, 0.38, 0.24)), "out"),
    (14, J(body(-0.045, 10, 6, chest=(4, 6, 0), look=(4, 0)), WIDE, GUN), "inout"), (24, J(body(-0.055, 12, 6, chest=(6, 6, 0), look=(4, 0)))),
    (31, {}), (34, J(body(-0.045, 0, 6, chest=(-6, 6, 0), look=(2, 0)), KICK), "in"), (41, J(body(-0.045, 9, 6, chest=(4, 6, 0), look=(4, 0)), GUN), "inout")], smooth=False)
mv("sspecial", "Darwin_Banana_Toss", [
    (11, J(body(-0.035, -4, -34, chest=(-4, -26, 0), look=(0, 0)), STEP, {"fist.r": 0.6}, arm_r=R(-0.17, 0.70, -0.44, pole=(-0.8, -0.8, -0.4)), arm_l=L(0.32, 0.46, 0.16)), "out"),
    (17, J(body(-0.05, 18, 22, chest=(8, 22, 0), look=(4, 0)), {"fist.r": -0.1}, arm_r=R(0.36, 0.52, -0.08, fing=(1, -0.1, 0.1), palm=(0, -1, 0.3), pole=(-0.1, -0.4, -1)), arm_l=L(-0.06, 0.34, 0.36, pole=BACK_L)), "in"),
    (22, J(body(-0.055, 22, 30, chest=(10, 26, 0), look=(4, 0)), arm_r=R(0.26, 0.32, 0.10, pole=(0, -0.2, -1))), "out")])
PUNCHDOWN = J(body(-0.13, 42, 10, chest=(20, 10, 0), look=(20, 0)), WIDE, FIST, arm_r=R(0.27, 0.115, -0.12, fing=(0.1, -1, 0), palm=(-1, 0, 0), pole=(-0.5, 0.4, -1)), arm_l=L(0.05, 0.30, 0.38, pole=BACK_L))
SPIKE = J(body(0.02, -12, chest=(-14, 0, 0), look=(-26, 0)), {"fist.r": 0.0, "fist.l": 0.0}, arm_r=R(0.13, 0.93, -0.24, fing=(-0.4, 1, 0), palm=(0.3, 1, 0), pole=(0.3, -0.4, -1)), arm_l=L(0.13, 0.93, 0.24, fing=(-0.4, 1, 0), palm=(0.3, 1, 0), pole=(0.3, -0.4, 1)),
          leg_r=FR(-0.06, 0.07, -0.12, 38), leg_l=FL(-0.02, 0.065, 0.12, 36))
ROCK = [(6, J(body(-0.02, 0, -16, chest=(-6, -14, 0), look=(10, 0)), FIST, arm_r=R(-0.06, 0.84, -0.34, pole=(-0.8, -0.3, -1)), arm_l=L(0.20, 0.42, 0.26)), "out"),
        (13, PUNCHDOWN, "in"), (15, {}), (17, J(body(-0.10, 26, chest=(10, 0, 0), look=(0, 0)), {"fist.r": 0.1, "fist.l": 0.1}, arm_r=R(0.26, 0.30, -0.20, fing=(1, 0.4, 0), palm=(0, 1, 0)), arm_l=L(0.26, 0.30, 0.20, fing=(1, 0.4, 0), palm=(0, 1, 0))), "out"), (20, SPIKE, "in"), (30, {})]
ROCK_EV = [{"f": 1, "t": "vel", "x": 0.0}, {"f": 14, "t": "proj", "id": "rock", "x": 9.0, "y": 4.0}, {"f": 19, "t": "vel", "y": 3.25}]
mv("uspecial", "Darwin_Rock_Vault", ROCK + [(47, FALL, "inout")], at=[(13, "handslot.r")], patch={"helpless": True, "ledgeGrabFrom": 20, "airDrift": 0.6, "events": ROCK_EV}, smooth=False, recover=False, air=True)
mv("uspecialAir", "Darwin_Rock_Vault_Air", [(0, AIR)] + [(f, J(k, {"leg.r": FR(0.03, 0.12, -0.14, 20), "leg.l": FL(0.06, 0.13, 0.14, 16)}) if f == 13 else k, *e) for f, k, *e in ROCK] + [(43, FALL, "inout")], at=[("xy", 6.0, 3.0)],
   patch={"airDrift": 0.6, "ledgeGrabFrom": 20, "punch": True, "hitboxes": [dict(CHAR["moves"]["uspecial"]["hitboxes"][0])],
          "events": [{"f": 1, "t": "vel", "x": 0.0, "y": 0.0}, {"f": 1, "t": "gravity", "v": 0.15}] + ROCK_EV[1:] + [{"f": 19, "t": "gravity", "v": 1}]}, smooth=False, recover=False, air=True)
# the forge: down on one knee, the other fist hammering the gauntlet shut round the hand held out in front of him
def flip(k):  # the pose in a mirror
    out = {}
    def m(v): return (v[0], v[1], -v[2])
    for n, v in k.items():
        o = n[:-1] + {"l": "r", "r": "l"}[n[-1]] if n.endswith((".l", ".r")) else n
        if isinstance(v, dict):
            v = dict(v)
            for q in ("to", "pole", "palm", "fing", "aim", "aup"):
                if q in v: v[q] = m(v[q])
            if "rot" in v: v["rot"] = (v["rot"][0], -v["rot"][1], -v["rot"][2])
            if "foot" in v: v["foot"] = (v["foot"][0], -v["foot"][1], -v["foot"][2])
        out[o] = v
    return out
KNEE = {"leg.r": FR(-0.17, 0.085, -0.12, 55, pole=(1, -0.6, -0.2)), "leg.l": FL(0.15, 0.043, 0.15)}
FORGE = J(body(-0.120, 20, 6, chest=(12, 4, 0), look=(26, 0)), KNEE, FIST, arm_r=R(0.23, 0.235, -0.13, fing=(1, 0.0, 0.25), palm=(-0.2, 0, 1), pole=(-0.6, -0.2, -1)))
HI = J(FORGE, body(-0.115, 14, 12, chest=(6, 10, 0), look=(24, 0)), arm_l=L(0.20, 0.58, 0.22, pole=(-0.5, -0.3, 1)))
HIT = J(FORGE, body(-0.125, 24, 0, chest=(16, 0, 0), look=(30, 0)), arm_l=L(0.27, 0.355, -0.02, fing=(0.5, -1, -0.2), palm=(-1, -0.4, 0), pole=(-0.1, 0.1, 1)))
_BEATS = [14, 27, 40]                                                                      # (a second in all, the third blow sets it)
_FORGE = [(0, STANCE), (7, HI, "out")] + [k for b in _BEATS for k in ((b - 5, HI, "out"), (b, HIT, "in"), (b + 3, {}))] + [(48, HIT)]
FORGE_PATCH = {"total": 60, "animAt": 48, "propFrom": 6, "propUntil": 47, "events": [{"f": 1, "t": "vel", "x": 0.0}, {"f": 48, "t": "gauntlet"}] + [{"f": b, "t": "fx", "id": "darwinForge", "x": 6.4, "y": 7.0, "v": 3} for b in _BEATS]}
SHOW = [(0, HIT), (4, J(body(-0.02, -6, 10, chest=(-8, 8, 0), look=(-4, -8)), STAND, FIST, arm_r=R(0.16, 0.74, -0.34, pole=(-0.3, -1, -0.8)), arm_l=L(0.12, 0.32, 0.32)), "out"), (7, J(arm_r=R(0.18, 0.77, -0.33, pole=(-0.3, -1, -0.8)))), (12, STANCE, "inout")]
def _then(p, a): return dict(p, animThen={"anim": a, "from": 48})
mv("dspecial", "Darwin_Forge_R", _FORGE, frames=49, patch=_then(FORGE_PATCH, "dspecialEquip"), recover=False)
mv("dspecialLeft", "Darwin_Forge_L", [(f, flip(k), *e) for f, k, *e in _FORGE], frames=49, patch=_then(FORGE_PATCH, "dspecialLeftEquip"), recover=False)
mv("dspecialEquip", "Darwin_Forge_R_On", SHOW, frames=13, kind="special", from_stance=False, recover=False, viewOnly=True)
mv("dspecialLeftEquip", "Darwin_Forge_L_On", [(f, flip(k) if f < 12 else k, *e) for f, k, *e in SHOW], frames=13, kind="special", from_stance=False, recover=False, viewOnly=True)
PICK = J(body(-0.125, 44, 8, chest=(18, 8, 0), look=(26, 0)), WIDE, {"fist.r": 0.2}, arm_r=R(0.29, 0.13, -0.10, fing=(0.4, -1, 0.1), palm=(-0.3, 0, 1), pole=(-0.5, 0.3, -1)), arm_l=L(0.08, 0.22, 0.32))
mv("hatPickup", "Darwin_Gun_Pickup", [(9, PICK, "inout"), (13, J({"fist.r": 0.62})), (22, J(body(-0.03, 6, 0, chest=(2, 0, 0), look=(2, 0)), STAND, arm_r=R(0.20, 0.44, -0.24, pole=(-0.5, -0.5, -1)), arm_l=GL), "inout")])

# --- grabs and throws ----------------------------------------------------------------------------------------------------------------------------------------------
HUG = {"arm.r": R(0.33, 0.44, -0.15, fing=(0.9, 0, 0.5), palm=(-0.5, 0, 1), pole=(-0.2, -0.4, -1)), "arm.l": L(0.33, 0.44, 0.15, fing=(0.9, 0, -0.5), palm=(-0.5, 0, -1), pole=(-0.2, -0.4, 1))}
REACH = {"arm.r": R(0.37, 0.47, -0.20, fing=(1, 0, 0.1), palm=(0, 0, 1), pole=(-0.2, -0.4, -1)), "arm.l": L(0.37, 0.47, 0.20, fing=(1, 0, -0.1), palm=(0, 0, -1), pole=(-0.2, -0.4, 1))}
SPREAD = {"arm.r": R(0.06, 0.46, -0.46, fing=(0.6, 0, -0.8), palm=(0.8, 0, 0.6), pole=(-1, -0.4, -0.2)), "arm.l": L(0.06, 0.46, 0.46, fing=(0.6, 0, 0.8), palm=(0.8, 0, -0.6), pole=(-1, -0.4, 0.2))}
HOLDL = L(0.32, 0.46, 0.08, fing=(1, 0.1, -0.3), palm=(-0.3, 0, -1), pole=(-0.2, -0.5, 1))
HOLD = J(body(-0.035, 6, -4, chest=(0, -2, 0), look=(2, 0)), WIDE, {"fist.l": 0.45, "fist.r": 0.2}, arm_l=HOLDL, arm_r=R(0.20, 0.38, -0.28))
def grab(name, clip, pre, f, lean, legs, x, y, first=None, w=None):
    keys = [] if first is None else [(0, first)]
    keys += [(pre, J(body(-0.04 if first is None else -0.09, 6 if first is None else 26, 0, chest=(0, 0, 0), look=(2, 0)), WIDE if first is None else STEP, OPEN, SPREAD), "out"),
             (f, J(body(-0.06 if first is None else -0.10, lean, 0, chest=(6, 0, 0), look=(2, 0)), legs, REACH), "in"), (f + 3, J(HUG, {"fist.r": 0.35, "fist.l": 0.35}), "out"),
             (f + 11, J(body(-0.06, lean - 8, 0, chest=(6, 0, 0), look=(2, 0)))), (f + 19, J(body(-0.03, 10, -6, chest=(4, 0, 0), look=(2, 0)), STAND, LOOSE, arm_r=GR, arm_l=GL), "inout")]
    mv(name, clip, keys, at=[("xy", x - 2.5, y), ("xy", x + 1.5, y)])
grab("grab", "Darwin_Grab", 4, 7, 20, WIDE, 11.0, 12.0)
grab("dashGrab", "Darwin_Grab_Dash", 5, 9, 30, STEP, 13.0, 11.0, RUNPOSE)
grab("pivotGrab", "Darwin_Grab_Pivot", 4, 7, 26, WIDE, 11.5, 10.5, J(RUNPOSE, FEET))
st("grabHold", "Darwin_Grab_Hold", 41, [(0, HOLD), (20, J(HOLD, body(-0.045, 8, -4, chest=(2, -2, 0), look=(3, 0)))), (40, HOLD)], loop=True)
mv("pummel", "Darwin_Pummel", [(0, HOLD), (2, J(body(-0.035, 2, -20, chest=(-2, -14, 0), look=(2, 0)), {"fist.r": -0.12}, arm_r=R(0.04, 0.42, -0.42, palm=(1, 0, 0.3), fing=(0.1, 0, -1), pole=(-1, -0.3, -0.2))), "out"),
    (4, J(body(-0.045, 11, 10, chest=(4, 10, 0), look=(4, 0)), arm_r=R(0.33, 0.37, -0.07, palm=(0.1, 0, 1), fing=(1, 0, 0.1), pole=(-0.2, -0.4, -1))), "in"), (7, J(arm_r=R(0.27, 0.36, 0.05, palm=(-0.4, 0, 1), fing=(1, 0, 0.5), pole=(0, -0.4, -1)))), (16, HOLD, "inout")], from_stance=False, recover=False)
PH = {"f": 1, "x": 10.8, "y": 11.0, "vh": -0.5}
def hold(*p): return [PH] + [{"f": f, "x": x, "y": y, "vh": -0.5} for f, x, y in p]
FT = [(0, HOLD), (6, J(body(-0.05, 0, -30, chest=(-4, -24, 0), look=(2, 0)), STEP, {"fist.r": 1.0}, arm_r=R(-0.20, 0.38, -0.34, pole=(-1, 0.1, -0.5)), arm_l=L(0.32, 0.47, 0.12, fing=(1, 0.1, -0.3), palm=(-0.3, 0, -1))), "out"),
      (10, J(body(-0.06, 18, 24, chest=(8, 24, 0), look=(2, 0)), arm_r=R(0.38, 0.48, -0.06, fing=(1, 0, 0), palm=(0, -1, 0), pole=(-0.2, -0.3, -1)), arm_l=L(0.02, 0.38, 0.38, pole=BACK_L), **{}), "in"), (18, {})]
mv("fthrow", "Darwin_Throw_F", FT, from_stance=False, patch={"hold": hold((6, 11.0, 11.5), (10, 13.0, 11.8))})
OVER = {"arm.r": R(-0.02, 0.93, -0.235, rel=1, pole=(0.2, -0.3, -1)), "arm.l": L(-0.02, 0.93, 0.235, rel=1, pole=(0.2, -0.3, 1))}
SUPLEX = [(0, HOLD), (5, J(body(-0.11, 30, chest=(8, 0, 0), look=(6, 0)), WIDE, {"fist.r": 0.45, "fist.l": 0.45}, HUG), "out"),
          (9, J(body(0.03, -28, chest=(-10, 0, 0), head=(-10, 0, 0)), OVER), "in"), (12, J(body(-0.06, -92, chest=(-14, 0, 0), head=(-14, 0, 0)), leg_r=FR(0.0, 0.05, -0.13, 30, rel=1), leg_l=FL(0.02, 0.05, 0.13, 30, rel=1)), "linear"),
          (14, J(body(0.05, -128, chest=(6, 0, 0), head=(26, 0, 0)), leg_r=FR(0.08, 0.14, -0.12, 10, rel=1), leg_l=FL(0.09, 0.14, 0.12, 10, rel=1)), "linear"),
          (20, J(body(0.13, -196, chest=(24, 0, 0), head=(30, 0, 0)), carried(TUCK), arm_r=R(0.20, 0.40, -0.26, rel=1), arm_l=L(0.20, 0.40, 0.26, rel=1)), "inout"),
          (25, J(body(-0.10, -290, chest=(20, 0, 0), head=(14, 0, 0))), "linear"), (30, J(SQUASH, body(-0.10, -334, chest=(10, 0, 0), head=(-18, 0, 0))), "out"),
          (40, J(STANCE, hips={"at": (0, -0.022, 0), "rot": (-351, -6, 0)}), "inout")]
mv("bthrow", "Darwin_Throw_B", SUPLEX, from_stance=False, recover=False, smooth=False, contact=False, patch={"hold": hold((5, 10.0, 10.0), (9, 1.5, 25.0), (12, -9.5, 13.0), (14, -11.0, 3.0))})
mv("uthrow", "Darwin_Throw_U", [(0, HOLD), (8, J(body(-0.13, 26, chest=(8, 0, 0), look=(0, 0)), WIDE, HUG, {"fist.r": 0.3, "fist.l": 0.3}), "out"),
    (13, J(body(0.0, -6, chest=(-6, 0, 0), look=(-22, 0)), OPEN, arm_r=R(0.06, 0.93, -0.25, fing=(-0.5, 0.8, 0.3), palm=(0.2, 1, 0), pole=(0.2, -0.4, -1)), arm_l=L(0.06, 0.93, 0.25, fing=(-0.5, 0.8, -0.3), palm=(0.2, 1, 0), pole=(0.2, -0.4, 1))), "in"), (22, {}),
    (31, J(body(-0.03, 8, chest=(4, 0, 0), look=(0, 0)), arm_r=R(0.10, 0.45, -0.40), arm_l=L(0.12, 0.46, 0.40)), "inout")], from_stance=False, patch={"hold": hold((8, 9.0, 8.5), (13, 3.0, 27.0), (16, 2.5, 30.0))})
SLAM = J(body(-0.13, 42, chest=(18, 0, 0), look=(20, 0)), WIDE, arm_r=R(0.33, 0.16, -0.14, fing=(0.6, -1, 0.2), palm=(-0.4, -0.4, 1), pole=(-0.3, 0.3, -1)), arm_l=L(0.33, 0.16, 0.14, fing=(0.6, -1, -0.2), palm=(-0.4, -0.4, -1), pole=(-0.3, 0.3, 1)))
mv("dthrow", "Darwin_Throw_D", [(0, HOLD), (4, J(body(-0.02, 0, -14, chest=(-4, -10, 0), look=(6, 0)), {"fist.r": 1.0}, arm_r=R(-0.02, 0.78, -0.36, pole=(-0.8, -0.3, -1))), "out"), (8, J(PUNCHDOWN, arm_l=L(0.33, 0.46, 0.16, fing=(1, 0.1, -0.3), palm=(-0.3, 0, -1))), "in"),
    (14, J(body(0.17, 2, chest=(-4, 0, 0), look=(10, 0)), {"fist.r": 0.4, "fist.l": 0.4}, arm_r=R(0.24, 0.84, -0.22, pole=(0, -0.4, -1)), arm_l=L(0.24, 0.84, 0.22, pole=(0, -0.4, 1)), leg_r=FR(0.04, 0.22, -0.12, 24), leg_l=FL(0.02, 0.21, 0.12, 24)), "inout"),
    (19, SLAM, "in"), (25, {}), (32, J(body(0.03, 4, chest=(0, 0, 0), look=(6, 0)), arm_r=R(0.12, 0.44, -0.40), arm_l=L(0.14, 0.45, 0.40), leg_r=FR(-0.03, 0.09, -0.13, 14), leg_l=FL(0.03, 0.09, 0.13, 14)), "out"), (39, SQUASH, "in")],
   from_stance=False, smooth=False, patch={"total": 48, "hold": hold((8, 11.0, 12.0), (14, 8.5, 22.0), (19, 9.5, 0.6)), "throw": dict(CHAR["moves"]["dthrow"]["throw"], frame=19, releaseX=9.5, bury={"frames": 34, "perPercent": 0.15})})

# --- down and back up ------------------------------------------------------------------------------------------------------------------------------------------------
BACK = J(body(-0.17, -86, chest=(4, 0, 0), head=(20, 0, 0)), LOOSE, arm_r=R(0.02, 0.40, -0.46, pole=(-0.8, 0, -0.8), rel=1), arm_l=L(0.02, 0.40, 0.46, pole=(-0.8, 0, 0.8), rel=1),
         leg_r=FR(0.05, 0.075, -0.15, 0, rel=1), leg_l=FL(0.03, 0.065, 0.15, 0, rel=1))
FRONT = J(body(-0.15, 84, chest=(-6, 0, 0), head=(-44, 0, 0)), LOOSE, arm_r=R(0.33, 0.05, -0.34, palm=(0, -1, 0), fing=(1, 0, 0.4), pole=(-0.2, 0.2, -1)), arm_l=L(0.33, 0.05, 0.34, palm=(0, -1, 0), fing=(1, 0, -0.4), pole=(-0.2, 0.2, 1)),
          leg_r=FR(-0.29, 0.10, -0.14, 78, pole=(0.3, -0.4, -1)), leg_l=FL(-0.28, 0.10, 0.14, 78, pole=(0.3, -0.4, 1)))
SEATED = J(body(-0.185, -16, chest=(14, 0, 0), look=(4, 0)), LOOSE, arm_r=R(-0.15, 0.10, -0.30, palm=(0, -1, 0), fing=(-0.4, 0, -1), pole=(-1, 0.3, -0.4)), arm_l=L(-0.15, 0.10, 0.30, palm=(0, -1, 0), fing=(-0.4, 0, 1), pole=(-1, 0.3, 0.4)), leg_r=FR(0.20, 0.05, -0.15, -6), leg_l=FL(0.18, 0.05, 0.15, -6))
PUSHUP = J(body(-0.05, 58, chest=(-4, 0, 0), look=(8, 0)), FIST, arm_r=R(0.33, 0.115, -0.24, fing=FI, palm=(-1, 0, 0), pole=(-0.8, 0.2, -1)), arm_l=L(0.33, 0.115, 0.24, fing=FI, palm=(-1, 0, 0), pole=(-0.8, 0.2, 1)), leg_r=FR(-0.20, 0.09, -0.14, 45), leg_l=FL(-0.18, 0.09, 0.14, 45))
RISE = J(SQUASH, STAND)
FLIPUP = [(0, BACK), (6, J(BACK, body(-0.10, -122, chest=(22, 0, 0), head=(34, 0, 0)), leg_r=FR(0.13, 0.18, -0.12, 0, rel=1), leg_l=FL(0.12, 0.18, 0.12, 0, rel=1), arm_r=R(0.14, 0.40, -0.30, rel=1), arm_l=L(0.14, 0.40, 0.30, rel=1)), "inout"),
          (11, J(body(0.10, -190, chest=(30, 0, 0), head=(34, 0, 0))), "linear"), (15, J(carried(TUCK), body(0.10, -280, chest=(20, 0, 0), head=(10, 0, 0))), "linear")]
def swipe(f0, f1):  # knuckles swept low across in front of him, out of a crouch he lands the roll in
    return [(f0 - 2, J(carried(SQUASH), body(-0.105, -334, -26, chest=(10, -26, 0), head=(-16, 24, 0)), FIST, arm_r=R(0.02, 0.16, -0.44, pole=(-0.8, 0.2, -0.8), rel=0), arm_l=L(0.16, 0.18, 0.30, rel=0), leg_r=FR(-0.05, 0.043, -0.185), leg_l=FL(0.05, 0.043, 0.185)), "out"),
            (f0, J(body(-0.115, -328, 14, chest=(16, 14, 0), head=(-16, -14, 0)), arm_r=R(0.36, 0.125, -0.10, pole=(0, 0.2, -1), rel=0)), "in"), (f1 + 3, J(body(-0.11, -330, 34, chest=(14, 30, 0), head=(-14, -34, 0)), arm_r=R(0.22, 0.14, 0.16, pole=(0.3, 0.2, -1), rel=0)), "out")]
END = J(STANCE, hips={"at": (0, -0.022, 0), "rot": (-351, -6, 0)})
mv("getupAttack", "Darwin_Getup_Attack", FLIPUP + swipe(18, 20) + [(50, END, "inout")], at=[(18, "handslot.r"), ("xy", -6.0, 5.0)], from_stance=False, recover=False, smooth=False)
mv("getupAttackTrip", "Darwin_Getup_Trip", [(0, SEATED), (3, J(BACK, body(-0.13, -80, chest=(20, 0, 0), head=(34, 0, 0)), leg_r=FR(0.13, 0.18, -0.12, 0, rel=1), leg_l=FL(0.12, 0.18, 0.12, 0, rel=1)), "inout"),
    (7, J(body(0.09, -186, chest=(30, 0, 0), head=(34, 0, 0)), arm_r=R(0.14, 0.40, -0.30, rel=1), arm_l=L(0.14, 0.40, 0.30, rel=1)), "linear"), (10, J(carried(TUCK), body(0.08, -286, chest=(20, 0, 0), head=(10, 0, 0))), "linear")] + swipe(13, 15) + [(46, END, "inout")],
   at=[(13, "handslot.r"), ("xy", -8.0, 4.8)], from_stance=False, recover=False, smooth=False)
mv("getupAttackDown", "Darwin_Getup_Pushup", [(0, FRONT), (8, J(FRONT, body(-0.15, 80, chest=(-2, 0, 0), head=(-46, 0, 0)), OPEN, arm_r=R(0.27, 0.06, -0.26, palm=(0, -1, 0), fing=(1, -0.1, 0.1), pole=(-0.6, 0.5, -1)), arm_l=L(0.27, 0.06, 0.26, palm=(0, -1, 0), fing=(1, -0.1, -0.1), pole=(-0.6, 0.5, 1))), "out"),
    (14, J(PUSHUP, body(0.06, 54, chest=(-10, 0, 0), look=(4, 0)), arm_r=R(0.30, 0.22, -0.25), arm_l=L(0.30, 0.22, 0.25)), "inout"), (18, PUSHUP, "in"), (24, {}), (32, RISE, "inout"), (50, STANCE, "inout")],
   at=[("xy", 3.0, 6.0)], from_stance=False, smooth=False)
st("lie", "Darwin_Lie", 61, [(0, BACK), (30, J(BACK, chest={"rot": (8, 0, 0)})), (60, BACK)], loop=True, contact=True)
st("lieFaceDown", "Darwin_Lie_Front", 61, [(0, FRONT), (30, J(FRONT, chest={"rot": (-2, 0, 0)})), (60, FRONT)], loop=True, contact=True)
st("lieDown", "Darwin_Lie_Fall", 27, [(0, J(BACK, body(-0.03, -34, chest=(4, 0, 0), head=(16, 0, 0)))), (8, J(BACK, body(-0.18, -74, chest=(10, 0, 0), head=(28, 0, 0))), "in"), (13, J(BACK, body(-0.13, -84, chest=(4, 0, 0), head=(22, 0, 0))), "out"), (18, BACK, "in"), (26, BACK)], from_stance=False, recover=False, smooth=False)
st("getUp", "Darwin_Get_Up", 27, [(0, BACK), (9, SEATED, "inout"), (17, RISE, "inout"), (26, STANCE, "out")], from_stance=False)
st("getUpDown", "Darwin_Get_Up_Front", 27, [(0, FRONT), (8, PUSHUP, "inout"), (16, RISE, "inout"), (26, STANCE, "out")], from_stance=False)
st("getUpTrip", "Darwin_Get_Up_Trip", 23, [(0, SEATED), (12, RISE, "inout"), (22, STANCE, "out")], from_stance=False)

# --- the ledge --------------------------------------------------------------------------------------------------------------------------------------------------------
HANG = J(body(0, -2, chest=(-4, 0, 0), look=(-14, 0)), {"fist.r": 0.55, "fist.l": 0.55}, brain(1.0), arm_r=R(0.17, 0.83, -0.20, fing=(1, 0.2, 0), palm=(0, -1, 0), pole=(-0.2, -0.6, -1)), arm_l=L(0.17, 0.83, 0.20, fing=(1, 0.2, 0), palm=(0, -1, 0), pole=(-0.2, -0.6, 1)), leg_r=FR(0.04, 0.09, -0.11, 24), leg_l=FL(-0.02, 0.065, 0.11, 34))
HANG2 = J(HANG, body(-0.008, 0, chest=(-3, 0, 0), look=(-15, 0)), leg_r=FR(0.0, 0.07, -0.11, 32), leg_l=FL(0.02, 0.085, 0.11, 26))
st(["hang", "ledgeWait"], "Darwin_Hang", 41, [(0, HANG), (20, HANG2), (40, HANG)], loop=True, air=True)
mv("ledgeAttack", "Darwin_Ledge_Attack", [(0, J(body(-0.06, 54, chest=(8, 0, 0), look=(-6, 0)), FIST, arm_r=R(0.40, 0.18, -0.22), arm_l=L(0.40, 0.18, 0.22), leg_r=FR(0.0, 0.12, -0.13, 20), leg_l=FL(0.02, 0.12, 0.13, 20))),
    (10, J(body(0.10, 30, chest=(8, 0, 0), look=(4, 0)), TUCK, arm_r=R(0.24, 0.22, -0.26), arm_l=L(0.26, 0.22, 0.26)), "inout"), (16, J(body(0.12, -4, -12, chest=(-8, -14, 0), look=(10, 0)), arm_r=R(-0.06, 0.88, -0.32, pole=(-0.8, -0.3, -1)), arm_l=L(0.20, 0.44, 0.28), leg_r=FR(0.0, 0.15, -0.13, 20), leg_l=FL(0.06, 0.16, 0.13, 14)), "out"),
    (21, PUNCHDOWN, "in"), (32, {})], at=[(21, "handslot.r"), (21, "lowerarm.r", 0.3)], from_stance=False, smooth=False)

# --- the supers and the portal ------------------------------------------------------------------------------------------------------------------------------------------
# --- the supers, done with his head: the brain swells and the hands only point ---------------------------------------------------------------------
_think = lambda k, up=0.0, p=0: J(body(-0.075 + up, 20 + p, chest=(12, 0, 0), look=(14, 0)), WIDE, {"fist.r": 0.05, "fist.l": 0.05, "point.r": 0.0}, TEMPLES, brain(k))
mv("super1", "Darwin_Super_Brainstorm", [(7, _think(1.12), "out"), (10, _think(1.45, 0.006, -1), "in"), (13, _think(1.25)), (16, _think(1.65, 0.010, -2), "in"), (19, _think(1.40)), (22, _think(1.55, -0.02, 6), "inout"),
    (26, J(body(0.035, -16, chest=(-14, 0, 0), look=(-24, 0)), WIDE, OPEN, brain(2.15), arm_r=R(0.02, 0.70, -0.52, palm=(0.3, 0.6, -0.6), fing=(0.1, 0.9, -0.5), pole=(-0.6, -0.8, -0.4)), arm_l=L(0.02, 0.70, 0.52, palm=(0.3, 0.6, 0.6), fing=(0.1, 0.9, 0.5), pole=(-0.6, -0.8, 0.4))), "in"),
    (30, J(body(0.020, -19, chest=(-16, 0, 0), look=(-28, 0)), brain(1.75))), (38, J(body(-0.015, -2, -10, chest=(-4, -8, 0), look=(-10, 0)), STAND, brain(1.15), {"fist.r": 0.95, "point.r": 1.0}, arm_r=R(0.20, 0.80, -0.27, fing=(0.35, 1, 0), palm=(-1, 0.3, 0), pole=(-0.3, -0.8, -1)), arm_l=L(0.02, 0.33, 0.34, pole=BACK_L)), "inout"),
    (45, J(brain(1.0), arm_r=R(0.215, 0.83, -0.27, fing=(0.35, 1, 0), palm=(-1, 0.3, 0), pole=(-0.3, -0.8, -1)))), (54, J(STANCE), "inout")], smooth=False)
_AT = L(0.055, 0.665, 0.265, fing=(-0.1, 0.75, -0.6), palm=(0.1, -0.5, -0.8), pole=(-0.2, -0.6, 1))
_grip = lambda f, u, k, p, y=8: J(body(-0.045, p, y, chest=(p * 0.5, y, 0), look=(-u * 22 + 8, 0)), STEP, {"fist.r": 0.25, "fist.l": 0.05, "point.r": 0.0}, brain(k), arm_r=R(f, u, -0.20, fing=(0.9, 0.5, 0.1), palm=(0.4, -0.9, 0), pole=(-0.3, -0.6, -1)), arm_l=_AT)
mv("super2", "Darwin_Super_Mind_Slam", [(8, J(body(-0.02, 0, -16, chest=(-4, -12, 0), look=(2, 0)), STAND, POINT, brain(1.2), TAP), "out"), (12, brain(1.45), "in"), (20, J(body(-0.06, -2, -26, chest=(-6, -20, 0), look=(2, 0)), {"point.r": 0.0, "fist.r": -0.12}, brain(1.3), arm_r=R(0.02, 0.50, -0.42, palm=(1, 0, 0), fing=(0, 1, 0), pole=(-1, -0.4, -0.3)), arm_l=_AT), "out"),
    (26, _grip(0.40, 0.56, 1.7, 14, 18), "in"), (32, _grip(0.34, 0.66, 1.55, 4, 10), "inout"), (40, _grip(0.27, 0.80, 1.7, -4), "inout"), (46, _grip(0.255, 0.815, 1.5, -6)), (52, _grip(0.265, 0.80, 1.7, -4)), (58, _grip(0.250, 0.82, 1.5, -7)), (64, _grip(0.265, 0.80, 1.7, -4)), (69, _grip(0.255, 0.815, 1.6, -6)),
    (74, J(body(0.03, -18, -16, chest=(-14, -14, 0), look=(-12, 0)), {"fist.r": 1.0}, brain(1.9), arm_r=R(-0.02, 0.92, -0.32, pole=(-0.8, -0.3, -1)), arm_l=L(0.24, 0.52, 0.22)), "out"),
    (78, J(PUNCHDOWN, brain(1.3)), "in"), (84, J(PUNCHDOWN, body(-0.135, 45, 14, chest=(22, 14, 0), look=(20, 0)), brain(1.0))), (94, J(body(-0.05, 18, 0, chest=(6, 0, 0), look=(4, 0)), STAND, arm_r=R(0.22, 0.24, -0.28), arm_l=GL), "inout")], smooth=False)
PORTAL = [(10, J(body(-0.02, 2, chest=(0, 0, 0), look=(2, 0)), STAND, POINT, TAP), "inout"), (14, J(brain(1.12), arm_r=R(0.24, 0.625, -0.10, fing=(-0.45, 0.88, 0.1), palm=(-0.88, -0.45, 0), pole=(0.1, -0.7, -1))), "in"),
          (18, J(brain(1.0), body(-0.03, 0, -14, chest=(-4, -12, 0), look=(2, 0)), {"point.r": 0.0, "fist.r": -0.12}, arm_r=R(0.02, 0.56, -0.42)), "out"),
          (22, J(body(-0.05, 14, 14, chest=(6, 14, 0), look=(2, 0)), STEP, arm_r=R(0.37, 0.56, -0.12, fing=(0.5, 1, 0), palm=(1, -0.4, 0), pole=(-0.2, -0.5, -1)), arm_l=L(-0.02, 0.34, 0.36, pole=BACK_L)), "in"), (44, {})]
mv("breaker", "Darwin_Portal_Cast", PORTAL)
mv("breakerThrow", "Darwin_Portal_Hold", [(0, J(PORTAL[-2][1]))], frames=45, from_stance=False)
def _laugh(f0, f1, base, n, amp=0.012):
    out, k = [], 0
    for f in range(f0, f1, n):
        out.append((f, J(base, body(base["hips"]["at"][1] + (amp if k % 2 else -amp), base["hips"]["rot"][0] + (-5 if k % 2 else 3), base["hips"]["rot"][1], chest=(-10 if k % 2 else -2, 0, 0), head=(-12 if k % 2 else -4, 0, 0))))); k += 1
    return out
EVIL = J(body(-0.02, -4, chest=(-6, 0, 0), head=(-8, 0, 0)), STAND, LOOSE, brain(1.0), arm_r=R(0.13, 0.45, -0.30), arm_l=L(0.24, 0.44, 0.17))
LEVER = R(0.33, 0.555, -0.29, fing=(1, 0.2, 0), palm=(0, -1, 0.2), pole=(-0.3, -0.5, -1))
MOVES.append({"move": "lair", "clip": "Darwin_Lair", "frames": 176, "from_stance": False, "recover": False, "viewOnly": True, "keys": [(0, EVIL)] + _laugh(6, 56, EVIL, 5) + [(68, J(body(-0.02, 6, 6, chest=(2, 6, 0), look=(4, -10)), {"fist.r": 0.1}, arm_r=LEVER), "inout"), (78, {"fist.r": 0.7}),
    (92, J(body(-0.06, 20, 10, chest=(10, 8, 0), look=(10, -4)), arm_r=R(0.31, 0.37, -0.29, fing=(1, -0.2, 0), palm=(0, -1, 0.2), pole=(-0.3, 0, -1))), "in"), (108, {}), (118, J(EVIL, body(-0.01, -8, chest=(-10, 0, 0), head=(-12, 0, 0)), arm_r=R(0.08, 0.40, -0.40), arm_l=L(0.10, 0.41, 0.40)), "inout")] + _laugh(124, 172, J(EVIL, arm_r=R(0.08, 0.40, -0.40), arm_l=L(0.10, 0.41, 0.40)), 5) + [(175, {})]})

# --- emotes ---------------------------------------------------------------------------------------------------------------------------------------------------------------
CHIN = J(body(-0.01, 2, 8, chest=(0, 6, 0), look=(2, -14)), STAND, {"fist.l": 0.4, "fist.r": 0.45}, arm_l=L(0.19, 0.40, -0.10, fing=(0.2, 0.1, -1), palm=(-1, 0, 0), pole=(-0.2, -0.6, 1)), arm_r=R(0.255, 0.475, -0.02, fing=(-0.35, 0.8, 0.25), palm=(-0.9, -0.3, 0), pole=(0.1, -1, -0.5)))
STROKE = J(CHIN, body(-0.01, 2, 8, chest=(0, 6, 0), look=(4, -14)), arm_r=R(0.27, 0.435, -0.02, fing=(-0.35, 0.8, 0.25), palm=(-0.9, -0.3, 0), pole=(0.1, -1, -0.5)))
def tilt(p, r): return J(p, head={"rot": (p["head"]["rot"][0], p["head"]["rot"][1], r)})
mv("tauntUp", "Darwin_Emote_Ponder", [(12, CHIN, "inout"), (19, STROKE, "inout"), (26, tilt(CHIN, 9), "inout"), (33, tilt(STROKE, 9), "inout"), (40, tilt(CHIN, 9), "inout"), (47, tilt(STROKE, 4), "inout")])
mv("tauntDown", "Darwin_Emote_Eureka", [(8, J(body(-0.05, 14, chest=(8, 0, 0), look=(12, 0)), STAND, FIST), "inout"), (15, J(body(0.01, -6, chest=(-8, 0, 0), look=(-8, 0)), POINT, arm_r=R(0.10, 0.92, -0.25, fing=(0.05, 1, 0), palm=(-0.6, 0, 0.8), pole=(0.2, -0.6, -1)), arm_l=L(0.02, 0.30, 0.34)), "in"),
    (24, J(arm_r=R(0.10, 0.90, -0.25, fing=(0.05, 1, 0), palm=(-0.6, 0, 0.8), pole=(0.2, -0.6, -1)))), (32, J(arm_r=R(0.10, 0.925, -0.25, fing=(0.05, 1, 0), palm=(-0.6, 0, 0.8), pole=(0.2, -0.6, -1)))), (42, {})], patch={"prop": "darwin_bulb", "propBone": "brain_dome", "propFrom": 14, "propUntil": 46})
PNT = J(body(-0.01, -10, 6, chest=(-6, 6, 0), look=(-4, 0)), STAND, POINT, {"fist.l": 0.3}, arm_r=R(0.33, 0.56, -0.16, fing=(1, 0, 0), palm=(0, -1, 0.3), pole=(-0.2, -0.6, -1)), arm_l=L(0.17, 0.34, 0.14, fing=(0.2, 0, -1), palm=(-1, 0, 0), pole=(-0.4, -0.3, 1)))
mv("tauntSide", "Darwin_Emote_Laugh", [(10, PNT, "inout")] + _laugh(14, 47, PNT, 4, 0.010))
BOOK = J(body(-0.02, 6, chest=(4, 0, 0), look=(26, 0)), STAND, {"fist.l": 0.35, "fist.r": 0.1}, arm_l=L(0.24, 0.42, 0.10, fing=(0.6, 0.5, -0.5), palm=(-0.6, 0.8, 0), pole=(-0.2, -0.8, 1)), arm_r=R(0.24, 0.45, -0.13, fing=(0.6, 0.4, 0.7), palm=(0, -0.8, 0.6), pole=(-0.2, -0.6, -1)))
mv("tauntLeft", "Darwin_Emote_Book", [(9, J(body(-0.01, 4, 14, chest=(0, 12, 0), look=(4, 0)), STAND, {"fist.l": 0.4}, arm_l=L(-0.18, 0.30, 0.24, pole=(-0.8, 0.2, 1)), arm_r=GR), "inout"), (20, BOOK, "inout"), (34, J(arm_r=R(0.26, 0.47, -0.02, fing=(0.5, 0.3, 0.9), palm=(0, -0.9, 0.4), pole=(-0.2, -0.6, -1)))),
    (40, J(BOOK, body(-0.02, 8, chest=(6, 0, 0), look=(32, 0))), "inout"), (58, {}), (69, J(body(-0.01, 4, 14, chest=(0, 12, 0), look=(2, 0)), arm_l=L(-0.18, 0.30, 0.24, pole=(-0.8, 0.2, 1)), arm_r=GR), "inout")], patch={"prop": "darwin_book", "propBone": "hand.l", "propFrom": 9, "propUntil": 68})

# --- dodges -----------------------------------------------------------------------------------------------------------------------------------------------------------------
BALL = J(FIST, brain(1.0), arm_r=R(0.17, 0.33, -0.23, pole=(-0.3, 0, -1), rel=1), arm_l=L(0.18, 0.34, 0.23, pole=(-0.3, 0, 1), rel=1), leg_r=FR(0.13, 0.19, -0.13, 16, rel=1), leg_l=FL(0.12, 0.18, 0.13, 16, rel=1))
PATH = {45: -0.06, 90: 0.14, 135: 0.27, 180: 0.24, 225: 0.06, 270: -0.06}
TU = (-0.10, 30, dict(chest=(24, 0, 0), spine=(14, 0, 0), head=(16, 0, 0)))
for nm, cl, n, s in (("roll", "Darwin_Tuck_Roll", 31, 1), ("rollBack", "Darwin_Tuck_Roll_Back", 31, -1), ("techRoll", "Darwin_Tech_Roll", 31, 1), ("techRollBack", "Darwin_Tech_Roll_Back", 31, -1), ("ledgeRoll", "Darwin_Ledge_Roll", 33, 1)):
    MOVES.append(somersault(nm, [nm], cl, n, s, STANCE, BALL, J(SQUASH, STAND), PATH, TU))
PHASE = J(body(0, 10, chest=(8, 0, 0), look=(6, 0)), FIST, arm_r=R(0.06, 0.30, -0.30, pole=(-1, 0, -0.7)), arm_l=L(0.08, 0.31, 0.30, pole=(-1, 0, 0.7)), leg_r=FR(0.11, 0.19, -0.11, 16), leg_l=FL(0.10, 0.18, 0.11, 16))
st("airDodge", "Darwin_Phase_Shift", 31, [(0, AIR), (4, PHASE, "out"), (20, J(PHASE, body(0, 7, chest=(6, 0, 0), look=(6, 0)))), (30, FALL, "inout")], air=True)

# --- the moves no input reaches any more, and the ones that share a clip ------------------------------------------------------------------------------------------------
SAME = {"nairPlain": "nair", "gsFThrow": "fthrow", "gsBThrow": "bthrow", "gsUThrow": "uthrow", "gsDThrow": "dthrow", "counterHit": "jab2", "breakerPalm": "jab2", "breakerKick": "jab1", "breakerChop": "ftilt",
        "breakerFinish": "jab3", "breakerMate": "breaker", "nspecialAmp": "jab3", "sspecialAmp": "breaker", "uspecialAmp": "usmash", "dspecialAmp": "nair", "burst": "usmash"}

# --- everything else he does ----------------------------------------------------------------------------------------------------------------------------------------------
from states_more import more_states
ARMS = {"CROSS_R": R(0.22, 0.50, 0.05, pole=(0, -0.7, -1)), "CROSS_L": L(0.27, 0.52, -0.05, pole=(0, -0.7, 1)), "UP_R": R(0.02, 0.90, -0.29, pole=(-0.3, -0.4, -1)), "UP_L": L(0.02, 0.90, 0.29, pole=(-0.3, -0.4, 1)),
        "OUT_R": R(-0.05, 0.56, -0.52, pole=(-1, -0.5, -0.3)), "OUT_L": L(-0.05, 0.56, 0.52, pole=(-1, -0.5, 0.3)), "DOWN_R": R(0.08, 0.25, -0.35), "DOWN_L": L(0.10, 0.26, 0.35), "TUCK_R": R(0.17, 0.32, -0.25), "TUCK_L": L(0.19, 0.33, 0.25),
        "PUSH_R": R(0.33, 0.52, -0.17, fing=(0.4, 1, 0), palm=(1, -0.3, 0)), "PUSH_L": L(0.33, 0.52, 0.17, fing=(0.4, 1, 0), palm=(1, -0.3, 0)), "FLOOR_R": R(0.28, 0.115, -0.26, pole=(-0.7, 0.3, -1)), "FLOOR_L": L(0.28, 0.115, 0.26, pole=(-0.7, 0.3, 1))}
FIDGET = (71, [(14, J(body(-0.02, 4, chest=(-2, 0, 0), look=(2, 0)), FIST, arm_r=R(0.20, 0.44, -0.07, fing=(0.2, 0, 1), palm=(-1, 0, 0.2)), arm_l=L(0.17, 0.44, 0.24)), "inout"), (20, J(arm_r=R(0.24, 0.46, -0.13, fing=(0.2, 0, 1), palm=(-1, 0, 0.2)), arm_l=L(0.20, 0.45, 0.07, fing=(0.2, 0, -1), palm=(-1, 0, -0.2)))),
    (26, J(arm_r=R(0.20, 0.44, -0.07, fing=(0.2, 0, 1), palm=(-1, 0, 0.2)), arm_l=L(0.24, 0.46, 0.13, fing=(0.2, 0, -1), palm=(-1, 0, -0.2)))), (32, J(arm_r=R(0.24, 0.46, -0.13, fing=(0.2, 0, 1), palm=(-1, 0, 0.2)), arm_l=L(0.20, 0.45, 0.07, fing=(0.2, 0, -1), palm=(-1, 0, -0.2)))), (46, J(body(-0.02, 2, chest=(-4, 0, 0), look=(-4, 0)), GR and {}, arm_r=GR, arm_l=GL), "inout"), (70, STANCE, "inout")])
_mine = {s for m in MOVES for s in m.get("state", [])}
for m in more_states("Darwin", ARMS, 1.25, base=J(LOOSE, brain(1.0), head={"rot": (-4, 0, 0)}), hang=HANG, fidget=FIDGET):
    if not set(m["state"]) & _mine: MOVES.append(m)
st("fallSpecial", "Darwin_Fall_Helpless", 31, [(0, FALL), (15, J(FALL2, body(0, 6, chest=(8, 0, 0), look=(18, 0)))), (30, FALL)], loop=True, air=True)
MOVES[:] = [m for i, m in enumerate(MOVES) if not ("state" in m and any(set(m["state"]) & set(n.get("state", [])) for n in MOVES[i + 1:]))]
st("thrownUp", "Darwin_Thrown_Up", 25, [(0, J(body(0, -30, chest=(-12, 0, 0), head=(16, 0, 0)), LOOSE, arm_r=R(0.10, 0.30, -0.42, rel=1), arm_l=L(0.10, 0.30, 0.42, rel=1), leg_r=FR(0.08, 0.08, -0.13, 20, rel=1), leg_l=FL(0.04, 0.07, 0.13, 20, rel=1))), (12, body(0, -36, chest=(-14, 0, 0), head=(20, 0, 0))), (24, body(0, -30, chest=(-12, 0, 0), head=(16, 0, 0)))], loop=True, air=True)
st("initialDash", "Darwin_Dash_Start", 13, [(0, STANCE), (4, J(BRACE, STAND, body(-0.07, 32, chest=(8, 0, 0), look=(4, 0))), "inout"), (8, RUN[5][1], "inout"), (12, RUN[0][1], "in")], from_stance=False)
st("runStart", "Darwin_Run_Start", 15, [(0, STANCE), (5, J(BRACE, STAND, body(-0.07, 32, chest=(8, 0, 0), look=(4, 0))), "inout"), (10, RUN[5][1], "inout"), (14, RUN[0][1], "in")], from_stance=False)
st("dashTurn", "Darwin_Dash_Turn", 13, [(0, RUN[2][1]), (3, J(BRACE, body(-0.09, 30, -20, chest=(8, 0, 0), look=(4, 10))), "out"), (8, RUN[5][1], "inout"), (12, RUN[0][1], "in")], from_stance=False)
MOVES[:] = [m for i, m in enumerate(MOVES) if not ("state" in m and any(set(m["state"]) & set(n.get("state", [])) for n in MOVES[i + 1:]))]
# --- in his gauntlets (docs/darwin-koko-moveset-2026-12-27.md). One on: the right hand is a hammer that drags the rest of him after it. ---------------------
FWDP, UPP, DOWNP = dict(fing=(1, 0, 0), palm=(0, -1, 0)), dict(fing=(0.1, 1, 0), palm=(-1, 0.1, 0)), dict(fing=(0.1, -1, 0), palm=(-1, 0, 0))
def far(p): return dict(p, **{"arm.l": L(0.23, 0.45, 0.20)})                                         # his bare left hand kept up as a guard
ONE = J(STANCE, body(-0.040, 18, 16, chest=(7, 12, -3), look=(2, 0)), STEP_R, arm_r=R(0.235, 0.165, -0.265, pole=(-0.7, 0.1, -1)), arm_l=L(0.235, 0.440, 0.205, pole=(-0.3, -1, 0.8)))
st("g1:idle", "Darwin_G1_Idle", 73, [(0, ONE), (18, J(ONE, body(-0.056, 22, 18, chest=(11, 13, -4), look=(2, 0)), arm_r=R(0.250, 0.140, -0.270, pole=(-0.7, 0.1, -1)), arm_l=L(0.225, 0.410, 0.215, pole=(-0.3, -1, 0.8)))), (36, ONE), (54, J(ONE, body(-0.030, 13, 13, chest=(4, 10, -2), look=(2, 0)), arm_r=R(0.205, 0.190, -0.272, pole=(-0.7, 0.1, -1)), arm_l=L(0.240, 0.465, 0.200, pole=(-0.3, -1, 0.8)))), (72, ONE)], loop=True)
mv("jab1G1", "Darwin_G1_Jab_1", [(3, J(body(-0.035, 4, -26, chest=(0, -22, 0), look=(2, 0)), STAND, FIST, arm_r=R(-0.08, 0.46, -0.38, pole=(-1, -0.1, -0.5)), arm_l=L(0.25, 0.47, 0.16)), "out"), (6, J(body(-0.050, 14, 22, chest=(5, 22, 0), look=(2, 0), fwd=0.03), STEP_R, arm_r=R(0.43, 0.515, -0.055, pole=(-0.3, -0.5, -1), **FWDP), arm_l=L(-0.02, 0.40, 0.33, pole=BACK_L)), "in"),
    (9, J(body(-0.050, 15, 27, chest=(6, 27, 0), look=(2, 0), fwd=0.035), arm_r=R(0.40, 0.49, -0.01, pole=(-0.3, -0.5, -1), **FWDP)), "out"), (15, J(body(-0.035, 12, 6, chest=(5, 4, 0), look=(4, 0)), arm_r=R(0.25, 0.36, -0.24)), "inout")], at=[(6, "handslot.r")], smooth=False)
mv("jab2G1", "Darwin_G1_Jab_2", [(0, J(body(-0.050, 14, 20, chest=(6, 20, 0), look=(2, 0)), STEP_R, FIST, arm_r=R(0.33, 0.42, -0.06))), (5, J(body(-0.125, 28, -26, chest=(12, -20, 0), look=(-4, 0)), WIDE, arm_r=R(0.00, 0.17, -0.34, pole=(-1, 0.3, -0.4)), arm_l=L(0.24, 0.44, 0.18)), "out"),
    (8, J(body(0.005, -4, 24, chest=(-6, 22, 0), look=(-12, 0)), STEP_R, arm_r=R(0.31, 0.78, -0.10, pole=(0.5, -0.8, -0.8), **UPP), arm_l=L(-0.04, 0.36, 0.34, pole=BACK_L)), "in"), (12, J(body(0.015, -12, 34, chest=(-12, 30, 0), look=(-18, 0)), arm_r=R(0.16, 0.93, -0.235, pole=(0.4, -0.6, -1), **UPP)), "out"), (18, J(arm_r=R(0.12, 0.90, -0.26, pole=(0.2, -0.6, -1)))), (28, J(body(-0.045, 14, 4, chest=(6, 2, 0), look=(4, 0)), STAND, arm_r=R(0.22, 0.28, -0.28)), "inout")], at=[(8, "handslot.r")], smooth=False)
mv("ftiltG1", "Darwin_G1_Tilt_F", [(6, J(body(-0.050, -4, -50, chest=(-6, -36, 0), look=(2, 0)), WIDE, FIST, arm_r=R(-0.28, 0.54, -0.36, pole=(-0.6, -0.4, -1)), arm_l=L(0.30, 0.50, 0.12)), "out"), (8, {}), (10, J(body(-0.070, 18, 30, chest=(8, 28, 0), look=(2, 0), fwd=0.07), STEP_R, arm_r=R(0.47, 0.475, 0.00, pole=(-0.2, -0.2, -1), **FWDP), arm_l=L(-0.10, 0.40, 0.36, pole=BACK_L)), "in"),
    (14, J(body(-0.080, 22, 50, chest=(10, 42, 0), look=(4, 0), fwd=0.06), arm_r=R(0.30, 0.40, 0.24, pole=(0.3, -0.2, -1))), "out"), (19, J(body(-0.080, 23, 54, chest=(10, 45, 0), look=(4, 0), fwd=0.05), arm_r=R(0.25, 0.37, 0.27, pole=(0.3, -0.2, -1)))), (28, J(body(-0.045, 14, 10, chest=(6, 6, 0), look=(4, 0)), STAND, arm_r=R(0.24, 0.27, -0.24), arm_l=GL), "inout")], at=[(10, "handslot.r"), (10, "lowerarm.r", 0.3)], smooth=False)
mv("utiltG1", "Darwin_G1_Tilt_U", [(5, J(body(-0.130, 30, -24, chest=(14, -18, 0), look=(-6, 0)), WIDE, FIST, arm_r=R(0.10, 0.13, -0.33, pole=(-1, 0.3, -0.6)), arm_l=L(0.22, 0.42, 0.20)), "out"), (8, J(body(-0.020, 2, 14, chest=(-4, 14, 0), look=(-12, 0)), STEP_R, arm_r=R(0.36, 0.70, -0.14, pole=(0.5, -0.8, -0.8), **UPP), arm_l=L(-0.02, 0.36, 0.34, pole=BACK_L)), "in"),
    (10, J(body(0.020, -12, 20, chest=(-14, 18, 0), look=(-24, 0)), arm_r=R(0.06, 0.945, -0.235, pole=(0.3, -0.4, -1), **UPP)), "linear"), (13, J(body(0.010, -20, 24, chest=(-20, 22, 0), look=(-26, 0)), arm_r=R(-0.16, 0.86, -0.32, pole=(0, -0.3, -1))), "out"), (18, {}), (26, J(body(-0.035, 10, 0, chest=(4, 0, 0), look=(2, 0)), STAND, arm_r=R(0.16, 0.34, -0.32)), "inout")], at=[(8, "handslot.r"), (10, "handslot.r")], smooth=False)
mv("dtiltG1", "Darwin_G1_Tilt_D", [(4, J(body(-0.120, 30, 34, chest=(14, 30, 0), look=(12, 0)), WIDE, FIST, arm_r=R(0.24, 0.16, 0.14, pole=(0.6, 0.2, -1)), arm_l=L(0.02, 0.32, 0.38, pole=BACK_L)), "out"), (7, J(body(-0.135, 38, 0, chest=(16, -2, 0), look=(14, 0)), arm_r=R(0.40, 0.125, -0.14, fing=(0.9, -0.3, -0.4), palm=(0.4, 0, 1), pole=(0.2, 0.4, -1))), "in"),
    (10, J(body(-0.130, 32, -34, chest=(12, -28, 0), look=(12, 0)), arm_r=R(0.10, 0.14, -0.50, fing=(0.2, -0.4, -1), pole=(-0.4, 0.4, -1)), arm_l=L(0.26, 0.30, 0.22)), "linear"), (14, J(body(-0.125, 30, -40, chest=(12, -34, 0), look=(12, 0)), arm_r=R(0.02, 0.17, -0.51, pole=(-0.5, 0.4, -1)))), (22, J(body(-0.055, 16, -8, chest=(6, -4, 0), look=(4, 0)), STAND, arm_r=GR, arm_l=GL), "inout")], at=[(7, "handslot.r"), (10, "handslot.r")], smooth=False)
mv("dashAttackG1", "Darwin_G1_Dash_Attack", [(0, J(RUNPOSE)), (6, J(body(-0.090, 26, -34, chest=(6, -28, 0), look=(4, 0)), STEP, FIST, arm_r=R(-0.22, 0.44, -0.36, pole=(-1, 0, -0.5)), arm_l=L(0.32, 0.44, 0.14)), "out"), (10, J(body(0.070, 38, 22, chest=(8, 22, 0), look=(8, 0)), arm_r=R(0.47, 0.50, -0.04, pole=(-0.2, -0.3, -1), **FWDP), arm_l=L(-0.20, 0.42, 0.34, pole=BACK_L), leg_r=FR(-0.28, 0.20, -0.12, 60), leg_l=FL(-0.20, 0.14, 0.12, 50)), "in"),
    (16, J(body(0.060, 42, 26, chest=(10, 26, 0), look=(8, 0)), arm_r=R(0.45, 0.44, 0.00, pole=(-0.2, -0.3, -1), **FWDP))), (21, J(BRACE, STEP_R, body(-0.105, 38, 14, chest=(12, 10, 0), look=(8, 0))), "in"), (28, J(BRACE, STEP_R, body(-0.112, 41, 10, chest=(13, 8, 0), look=(8, 0)))), (36, J(body(-0.050, 18, 0, chest=(6, 0, 0), look=(4, 0)), STAND, arm_r=GR, arm_l=GL), "inout")], at=[(10, "handslot.r")], smooth=False)
mv("fsmashG1", "Darwin_G1_Smash_F", [(8, J(body(-0.085, 0, -58, chest=(-6, -34, 0), look=(2, 0)), {"leg.l": FL(0.14, 0.043, 0.13), "leg.r": FR(-0.16, 0.043, -0.16)}, FIST, arm_r=R(-0.31, 0.48, -0.32, pole=(-0.5, -0.2, -1)), arm_l=L(0.34, 0.50, 0.10, fing=(1, 0.1, 0), palm=(0, -1, 0))), "out"), (12, J(body(-0.095, -2, -63, chest=(-8, -38, 0), look=(2, 0)), arm_r=R(-0.34, 0.47, -0.30, pole=(-0.5, -0.2, -1)))), (15, J(body(-0.060, 6, -40, chest=(0, -30, 0), look=(2, 0), fwd=0.03))),
    (18, J(body(-0.085, 26, 34, chest=(10, 34, 0), look=(4, 0), fwd=0.11), STEP_R, arm_r=R(0.53, 0.49, 0.02, pole=(-0.2, -0.2, -1), **FWDP), arm_l=L(-0.12, 0.42, 0.36, pole=BACK_L)), "in"), (22, J(body(-0.100, 32, 46, chest=(13, 42, 0), look=(6, 0), fwd=0.12), arm_r=R(0.49, 0.43, 0.10, pole=(0, -0.2, -1), **FWDP)), "out"), (34, J(body(-0.104, 34, 50, chest=(14, 45, 0), look=(6, 0), fwd=0.11), arm_r=R(0.44, 0.38, 0.14, pole=(0, -0.2, -1)))), (52, J(body(-0.050, 18, 4, chest=(6, 2, 0), look=(4, 0)), STAND, arm_r=R(0.23, 0.22, -0.27), arm_l=GL), "inout")],
   at=[(18, "handslot.r"), (18, "lowerarm.r", 0.2)], smooth=False)
mv("usmashG1", "Darwin_G1_Smash_U", [(7, J(body(-0.150, 34, -34, chest=(16, -28, 0), look=(-6, 0)), WIDE, FIST, arm_r=R(0.06, 0.12, -0.30, pole=(-1, 0.3, -0.6), **DOWNP), arm_l=L(0.24, 0.46, 0.20)), "out"), (11, J(body(-0.158, 36, -38, chest=(17, -32, 0), look=(-6, 0)))), (15, J(body(0.060, 0, 18, chest=(-4, 18, 0), look=(-16, 0)), arm_r=R(0.32, 0.80, -0.12, pole=(0.5, -0.8, -0.8), **UPP), arm_l=L(-0.06, 0.34, 0.34, pole=BACK_L), leg_r=FR(0.02, 0.10, -0.13, 30), leg_l=FL(-0.06, 0.09, 0.13, 38)), "in"),
    (17, J(body(0.120, -14, 40, chest=(-14, 30, 0), look=(-26, 0)), arm_r=R(0.05, 1.03, -0.235, pole=(0.3, -0.4, -1), **UPP), leg_r=FR(-0.02, 0.17, -0.12, 40), leg_l=FL(-0.08, 0.15, 0.13, 46)), "linear"), (24, J(body(0.115, -18, 56, chest=(-16, 38, 0), look=(-26, 0)), arm_r=R(0.00, 1.02, -0.24, pole=(0.3, -0.4, -1), **UPP))), (31, J(SQUASH, body(-0.090, 22, 24, chest=(8, 16, 0), look=(4, 0))), "in"), (44, J(body(-0.045, 14, 0, chest=(5, 0, 0), look=(4, 0)), STAND, arm_r=GR, arm_l=GL), "inout")],
   at=[(15, "handslot.r"), (17, "handslot.r")], smooth=False)
_ROUND = {"arm.r": R(0.44, 0.34, -0.12, rel=1, fing=(1, 0, 0), palm=(0, 0, 1), pole=(-0.2, -0.2, -1)), "arm.l": L(-0.18, 0.42, 0.34, rel=1, pole=(-1, 0, 0.6)), "leg.r": FR(-0.06, 0.055, -0.17, 0, rel=1), "leg.l": FL(0.05, 0.055, 0.17, 0, rel=1)}
def _round(y, up=-0.075, p=8): return {"hips": {"at": (0, up, 0), "rot": (p, y, 0)}}
mv("dsmashG1", "Darwin_G1_Smash_D", [(0, J(carried(ONE))), (6, J(_ROUND, _round(74, -0.09, 12), FIST, {"chest": {"rot": (6, 20, 0)}, "head": {"rot": (-8, -54, 0)}}, arm_r=R(0.10, 0.34, 0.12, rel=1, pole=(0.4, -0.2, -1))), "out"), (9, _round(80, -0.095, 12)), (13, J(_ROUND, _round(4), {"chest": {"rot": (4, -4, 0)}, "head": {"rot": (-6, 0, 0)}}), "in"), (15, _round(-90), "linear"), (17, _round(-176), "linear"), (20, _round(-268), "linear"), (24, _round(-338, -0.085, 12), "out"), (34, _round(-346, -0.085, 13)), (55, J(carried(ONE), hips={"at": (0, -0.040, 0), "rot": (18, -344, 0)}), "inout")],
   at=[(13, "handslot.r"), (17, "handslot.r")], smooth=False, recover=False)
mv("nairG1", "Darwin_G1_Air_N", [(3, J(body(0, 2, -34, chest=(0, -26, 0), look=(4, 0)), TUCK, FIST, arm_r=R(-0.14, 0.38, -0.38, pole=(-1, 0, -0.5)), arm_l=L(0.24, 0.44, 0.18)), "out"), (6, J(body(0, 12, 24, chest=(6, 24, 0), look=(4, 0)), arm_r=R(0.44, 0.40, -0.06, pole=(-0.2, -0.3, -1), **FWDP), arm_l=L(-0.08, 0.38, 0.34, pole=BACK_L), leg_r=FR(-0.10, 0.13, -0.12, 40), leg_l=FL(0.06, 0.20, 0.12, 14)), "in"), (12, J(body(0, 15, 32, chest=(8, 32, 0), look=(4, 0)), arm_r=R(0.40, 0.35, 0.02, pole=(-0.1, -0.3, -1), **FWDP))), (18, J(arm_r=R(0.34, 0.31, 0.06, pole=(0, -0.3, -1)))), (28, AIR, "inout")], at=[(6, "handslot.r"), (12, "handslot.r")], air=True, smooth=False)
mv("fairG1", "Darwin_G1_Air_F", [(9, J(body(0, -16, -24, chest=(-14, -20, 0), look=(6, 0)), KNEEL_BACK, FIST, arm_r=R(-0.14, 0.88, -0.34, pole=(-0.6, -0.3, -1)), arm_l=L(0.24, 0.52, 0.20)), "out"), (12, J(body(0, 8, 4, chest=(4, 4, 0), look=(10, 0)), arm_r=R(0.24, 0.82, -0.22, pole=(0, -0.3, -1))), "in"), (13, J(body(0, 26, 18, chest=(14, 16, 0), look=(16, 0)), arm_r=R(0.41, 0.44, -0.10, fing=(0.8, -0.6, 0), palm=(-0.5, -0.8, 0), pole=(-0.1, 0.1, -1)), arm_l=L(-0.10, 0.42, 0.34, pole=BACK_L)), "linear"),
    (17, J(body(0, 42, 28, chest=(20, 24, 0), look=(20, 0)), arm_r=R(0.24, 0.14, -0.06, pole=(0, 0.3, -1), **DOWNP)), "out"), (23, J(body(0, 44, 30, chest=(20, 25, 0), look=(20, 0)), arm_r=R(0.18, 0.13, -0.05, pole=(0, 0.3, -1)))), (36, AIR, "inout")], at=[(13, "handslot.r"), (12, "handslot.r")], air=True, smooth=False)
mv("bairG1", "Darwin_G1_Air_B", [(6, J(body(0, 12, 36, chest=(6, 32, 0), look=(0, 6)), TUCK, FIST, arm_r=R(0.24, 0.44, 0.08, pole=(0.5, -0.5, -1)), arm_l=L(0.14, 0.45, 0.20, pole=(-0.4, -0.6, 1))), "out"), (10, J(body(0, 4, -46, chest=(0, -42, 0), look=(4, -40)), {"leg.r": FR(-0.06, 0.10, -0.12, 26), "leg.l": FL(0.08, 0.14, 0.12, 14)}, arm_r=R(-0.47, 0.46, -0.13, pole=(-0.2, -0.3, -1)), arm_l=L(0.16, 0.46, 0.12, pole=(-0.2, -0.6, 1))), "in"),
    (15, J(body(0, 2, -58, chest=(-2, -50, 0), look=(4, -40)), arm_r=R(-0.42, 0.42, 0.02, pole=(-0.2, -0.3, -1))), "out"), (20, J(arm_r=R(-0.38, 0.39, 0.05, pole=(-0.2, -0.3, -1)))), (31, AIR, "inout")], at=[(10, "handslot.r")], air=True, smooth=False)
mv("uairG1", "Darwin_G1_Air_U", [(5, J(body(0, 22, -26, chest=(12, -22, 0), look=(-8, 0)), TUCK, FIST, arm_r=R(0.08, 0.20, -0.32, pole=(-1, 0.2, -0.6)), arm_l=L(0.20, 0.46, 0.22)), "out"), (8, J(body(0.03, -8, 14, chest=(-10, 14, 0), look=(-24, 0)), {"leg.r": FR(-0.08, 0.09, -0.12, 40), "leg.l": FL(0.02, 0.10, 0.12, 30)}, arm_r=R(0.08, 0.955, -0.225, pole=(0.3, -0.4, -1), **UPP), arm_l=L(-0.02, 0.32, 0.34)), "in"),
    (13, J(body(0.03, -20, 24, chest=(-18, 22, 0), look=(-26, 0)), arm_r=R(-0.10, 0.92, -0.28, pole=(0.1, -0.4, -1)))), (18, J(arm_r=R(-0.15, 0.87, -0.32, pole=(0, -0.4, -1)))), (29, AIR, "inout")], at=[(8, "handslot.r")], air=True, smooth=False)
mv("dairG1", "Darwin_G1_Air_D", [(10, J(body(0.02, -10, -24, chest=(-10, -20, 0), look=(14, 0)), TUCK, FIST, arm_r=R(-0.06, 0.92, -0.32, pole=(-0.5, -0.3, -1)), arm_l=L(0.22, 0.40, 0.24)), "out"), (12, {}), (15, J(body(-0.02, 34, 20, chest=(20, 18, 0), look=(30, 0)), arm_r=R(0.16, 0.06, -0.08, pole=(0.1, 0.3, -1), **DOWNP), arm_l=L(-0.10, 0.62, 0.40, pole=(-0.8, 0.2, 1)), leg_r=FR(-0.24, 0.24, -0.12, 64), leg_l=FL(-0.18, 0.22, 0.12, 60)), "in"),
    (20, J(body(-0.03, 40, 26, chest=(22, 22, 0), look=(30, 0)), arm_r=R(0.12, 0.05, -0.05, pole=(0.1, 0.3, -1), **DOWNP))), (28, J(arm_r=R(0.10, 0.08, -0.06, pole=(0.1, 0.3, -1)))), (40, AIR, "inout")], at=[(15, "handslot.r")], air=True, smooth=False)

# Both on: square to them, both fists up, always one coming back while the other goes out.
TWO = J(STANCE, body(-0.040, 11, 0, chest=(5, 0, 0), look=(2, 0)), {"leg.l": FL(0.07, 0.043, 0.165), "leg.r": FR(-0.07, 0.043, -0.165)}, arm_r=R(0.245, 0.440, -0.195, pole=(-0.2, -1, -0.8)), arm_l=L(0.290, 0.475, 0.165, pole=(-0.2, -1, 0.8)))
def _sway(y, u, k): return J(TWO, body(-0.040 + u, 11 + 60 * -u, y, chest=(5, y * 0.8, y * 0.2), look=(2, 0)), arm_r=R(0.245 + 0.030 * k, 0.440 + u + 0.018 * k, -0.195, pole=(-0.2, -1, -0.8)), arm_l=L(0.290 - 0.030 * k, 0.475 + u - 0.018 * k, 0.165, pole=(-0.2, -1, 0.8)))
st("g2:idle", "Darwin_G2_Idle", 49, [(0, TWO), (6, _sway(5, -0.022, 0.5)), (12, _sway(8, 0.004, 1)), (18, _sway(5, -0.018, 0.5)), (24, _sway(0, 0.0, 0)), (30, _sway(-5, -0.022, -0.5)), (36, _sway(-8, 0.004, -1)), (42, _sway(-5, -0.018, -0.5)), (48, TWO)], loop=True)
def straight(s, k=0.0, u=0.51):                                                                  # one fist out, the other cocked by his ribs
    y = -22 - 6 * k if s == "l" else 22 + 6 * k
    p = J(body(-0.050, 13 + 2 * k, y, chest=(5, y, 0), look=(2, 0), fwd=0.02), STEP if s == "l" else STEP_R, FIST)
    out, back = (0.43 - 0.03 * k, u - 0.02 * k, 0.05 - 0.04 * k), (0.02, 0.44, 0.33)
    return J(p, arm_l=L(*out, pole=(-0.3, -0.5, 1), **FWDP), arm_r=R(back[0], back[1], -back[2], pole=BACK_R)) if s == "l" else J(p, arm_r=R(out[0], out[1], -out[2], pole=(-0.3, -0.5, -1), **FWDP), arm_l=L(*back, pole=BACK_L))
mv("jab1G2", "Darwin_G2_Jab_1", [(2, J(TWO, body(-0.035, 6, 20, chest=(0, 16, 0), look=(2, 0)), arm_l=L(0.02, 0.46, 0.34, pole=BACK_L)), "out"), (4, straight("l"), "in"), (7, straight("l", 1.0), "out"), (12, J(TWO, body(-0.040, 11, -8, chest=(5, -6, 0), look=(2, 0))), "inout")], at=[(4, "handslot.l")], smooth=False)
mv("jab2G2", "Darwin_G2_Jab_2", [(0, straight("l", 1.0)), (4, straight("r"), "in"), (7, straight("r", 1.0), "out"), (13, J(TWO, body(-0.040, 11, 8, chest=(5, 6, 0), look=(2, 0))), "inout")], at=[(4, "handslot.r")], smooth=False)
_low2 = lambda u=-0.145: J(body(u, 36, chest=(16, 0, 0), look=(-6, 0)), WIDE, FIST, arm_r=R(0.12, 0.13, -0.26, pole=(-1, 0.3, -0.6), **DOWNP), arm_l=L(0.12, 0.13, 0.26, pole=(-1, 0.3, 0.6), **DOWNP))
_rise2 = lambda f, u, l, p, up=0.0: J(body(up, p, chest=(p, 0, 0), look=(-14, 0)), WIDE, arm_r=R(f, u, -l, pole=(0.5, -0.8, -0.8), **UPP), arm_l=L(f, u, l, pole=(0.5, -0.8, 0.8), **UPP))
mv("jab3G2", "Darwin_G2_Jab_3", [(0, straight("r", 1.0)), (5, _low2(-0.120), "out"), (8, _rise2(0.33, 0.72, 0.11, -4), "in"), (12, _rise2(0.18, 0.92, 0.225, -14, 0.02), "out"), (17, _rise2(0.13, 0.90, 0.25, -16, 0.015)), (27, J(TWO, body(-0.045, 13, chest=(6, 0, 0), look=(2, 0))), "inout")], at=[(8, "handslot.r"), (8, "lowerarm.r", 0.5)], smooth=False)
mv("ftiltG2", "Darwin_G2_Tilt_F", [(4, J(TWO, body(-0.045, 4, 32, chest=(0, 26, 0), look=(2, 0)), arm_l=L(-0.08, 0.48, 0.42, pole=(-1, -0.2, 0.4))), "out"), (7, J(straight("l", 0.6, 0.50), arm_l=L(0.38, 0.48, -0.06, fing=(0.6, 0, -0.8), palm=(0, -1, 0), pole=(0, -0.2, 1))), "in"), (10, J(body(-0.060, 8, -40, chest=(2, -32, 0), look=(2, 0)), arm_r=R(-0.12, 0.47, -0.40, pole=(-1, -0.1, -0.5)), arm_l=L(0.20, 0.44, 0.02, pole=(0.2, -0.6, 1))), "inout"),
    (13, J(straight("r", 0.0, 0.50), body(-0.075, 20, 30, chest=(9, 28, 0), look=(2, 0), fwd=0.08), arm_r=R(0.49, 0.48, -0.02, pole=(-0.2, -0.3, -1), **FWDP)), "in"), (17, J(body(-0.082, 24, 42, chest=(11, 38, 0), look=(2, 0), fwd=0.08), arm_r=R(0.44, 0.43, 0.08, pole=(-0.1, -0.3, -1), **FWDP)), "out"), (21, J(arm_r=R(0.40, 0.40, 0.10, pole=(-0.1, -0.3, -1)))), (29, J(TWO, body(-0.045, 13, 6, chest=(6, 4, 0), look=(2, 0))), "inout")], at=[(7, "handslot.l"), (13, "handslot.r")], smooth=False)
mv("utiltG2", "Darwin_G2_Tilt_U", [(4, _low2(-0.110), "out"), (7, _rise2(0.22, 0.90, 0.10, -10, 0.01), "in"), (10, _rise2(0.14, 0.95, 0.225, -16, 0.02), "out"), (14, _rise2(0.08, 0.92, 0.27, -18, 0.015)), (23, J(TWO, body(-0.045, 13, chest=(6, 0, 0), look=(2, 0))), "inout")], at=[(7, "handslot.r"), (7, "lowerarm.r", 0.3)], smooth=False)
def drum(s, k=0.0):                                                                              # one fist into the floor, the other already up
    m = 1 if s == "l" else -1
    dn, hi = (0.36, 0.115, 0.09), (0.14, 0.56, 0.32)
    p = J(body(-0.130 - 0.006 * k, 38 + 3 * k, -12 * m, chest=(16, -10 * m, 0), look=(14, 0)), WIDE, FIST)
    a, b = (dn, hi) if s == "l" else (hi, dn)
    return J(p, arm_l=L(*a, pole=(-0.4, 0.3, 1), **(DOWNP if s == "l" else {})), arm_r=R(b[0], b[1], -b[2], pole=(-0.4, 0.3, -1), **(DOWNP if s == "r" else {})))
mv("dtiltG2", "Darwin_G2_Tilt_D", [(3, J(drum("l"), body(-0.090, 24, 12, chest=(8, 10, 0), look=(12, 0)), arm_r=R(0.14, 0.58, -0.32), arm_l=L(0.24, 0.32, 0.22)), "out"), (6, drum("r"), "in"), (8, drum("r", 1)), (12, J(drum("l"), body(-0.145, 44, -14, chest=(18, -12, 0), look=(16, 0))), "in"), (16, J(drum("l", 1), body(-0.150, 46, -16, chest=(19, -13, 0), look=(16, 0)))), (27, J(TWO, body(-0.055, 16, chest=(7, 0, 0), look=(4, 0))), "inout")], at=[(6, "handslot.r"), (12, "handslot.l")], smooth=False)
RAM = J(body(-0.060, 44, chest=(12, 0, 0), look=(10, 0)), FIST, arm_r=R(0.46, 0.42, -0.095, pole=(-0.3, -0.4, -1), **FWDP), arm_l=L(0.46, 0.42, 0.095, pole=(-0.3, -0.4, 1), **FWDP), leg_r=FR(-0.26, 0.10, -0.14, 52), leg_l=FL(0.05, 0.05, 0.14, 6))
mv("dashAttackG2", "Darwin_G2_Dash_Attack", [(0, J(RUNPOSE)), (5, J(body(-0.080, 24, chest=(4, 0, 0), look=(4, 0)), STEP, FIST, arm_r=R(-0.14, 0.42, -0.36, pole=BACK_R), arm_l=L(-0.14, 0.42, 0.36, pole=BACK_L)), "out"), (9, RAM, "in"), (17, J(RAM, body(-0.068, 48, chest=(13, 0, 0), look=(10, 0)), leg_r=FR(-0.24, 0.09, -0.14, 48))), (24, J(BRACE, body(-0.100, 36, chest=(11, 0, 0), look=(8, 0))), "inout"), (34, J(TWO, body(-0.055, 17, chest=(7, 0, 0), look=(4, 0))), "inout")], at=[(9, "handslot.r")], smooth=False)
mv("fsmashG2", "Darwin_G2_Smash_F", [(8, J(body(-0.085, -14, chest=(-12, 0, 0), look=(4, 0)), WIDE, FIST, arm_r=R(-0.20, 0.46, -0.34, pole=(-1, -0.1, -0.5)), arm_l=L(-0.20, 0.46, 0.34, pole=(-1, -0.1, 0.5))), "out"), (13, J(body(-0.098, -17, chest=(-14, 0, 0), look=(4, 0)), arm_r=R(-0.23, 0.47, -0.33, pole=(-1, -0.1, -0.5)), arm_l=L(-0.23, 0.47, 0.33, pole=(-1, -0.1, 0.5)))),
    (17, J(body(-0.085, 28, chest=(12, 0, 0), look=(4, 0), fwd=0.10), STEP, arm_r=R(0.49, 0.485, -0.075, pole=(-0.3, -0.5, -1), **FWDP), arm_l=L(0.49, 0.485, 0.075, pole=(-0.3, -0.5, 1), **FWDP)), "in"), (21, J(body(-0.100, 35, chest=(15, 0, 0), look=(6, 0), fwd=0.11), arm_r=R(0.46, 0.43, -0.085, pole=(-0.3, -0.5, -1), **FWDP), arm_l=L(0.46, 0.43, 0.085, pole=(-0.3, -0.5, 1), **FWDP)), "out"), (33, J(body(-0.104, 37, chest=(16, 0, 0), look=(6, 0), fwd=0.10), arm_r=R(0.41, 0.37, -0.11, pole=(-0.3, -0.5, -1)), arm_l=L(0.41, 0.37, 0.11, pole=(-0.3, -0.5, 1)))), (51, J(TWO, body(-0.055, 17, chest=(7, 0, 0), look=(4, 0))), "inout")],
   at=[(17, "handslot.r"), (17, "lowerarm.r", 0.2)], smooth=False)
def upper(s, up, k=0.0):
    m = 1 if s == "l" else -1
    hi, lo = dict(pole=(0.4, -0.6, m), **UPP), dict(pole=(-1, 0, 0.6 * m))
    p = J(body(up, -6 - 6 * k, -22 * m, chest=(-6 - 4 * k, -20 * m, 0), look=(-18, 0)), FIST)
    top, low = (0.14 - 0.08 * k, 0.94 + up * 0.7, 0.225), (0.06, 0.32, 0.34)
    return J(p, arm_l=L(*top, **hi), arm_r=R(low[0], low[1], -low[2], pole=(-1, 0, -0.6))) if s == "l" else J(p, arm_r=R(top[0], top[1], -top[2], **hi), arm_l=L(*low, pole=(-1, 0, 0.6)))
mv("usmashG2", "Darwin_G2_Smash_U", [(7, _low2(-0.150), "out"), (9, _low2(-0.156)), (12, J(upper("r", 0.01), STEP_R), "in"), (14, J(upper("r", 0.02, 0.6), STEP_R), "out"), (18, J(upper("l", 0.095), leg_r=FR(-0.02, 0.14, -0.13, 40), leg_l=FL(0.02, 0.15, 0.13, 32)), "in"), (24, J(upper("l", 0.090, 1.0))), (30, J(SQUASH, body(-0.090, 24, chest=(8, 0, 0), look=(4, 0))), "in"), (43, J(TWO, body(-0.050, 15, chest=(6, 0, 0), look=(4, 0))), "inout")], at=[(12, "handslot.r"), (18, "handslot.l")], smooth=False)
_QUAKE = J(body(-0.155, 46, chest=(20, 0, 0), look=(18, 0)), WIDE, FIST, arm_r=R(0.27, 0.115, -0.24, pole=(-0.5, 0.4, -1), **DOWNP), arm_l=L(0.27, 0.115, 0.24, pole=(-0.5, 0.4, 1), **DOWNP))
mv("dsmashG2", "Darwin_G2_Smash_D", [(7, J(body(0.010, -14, chest=(-14, 0, 0), look=(-6, 0)), WIDE, FIST, arm_r=R(-0.06, 0.92, -0.32, pole=(-0.6, -0.3, -1)), arm_l=L(-0.06, 0.92, 0.32, pole=(-0.6, -0.3, 1))), "out"), (11, J(body(0.075, -16, chest=(-16, 0, 0), look=(-2, 0)), leg_r=FR(0.02, 0.15, -0.17, 24), leg_l=FL(0.06, 0.16, 0.17, 20)), "inout"), (14, _QUAKE, "in"), (19, J(_QUAKE, body(-0.140, 42, chest=(18, 0, 0), look=(18, 0)))), (30, J(_QUAKE, body(-0.160, 47, chest=(20, 0, 0), look=(18, 0)))), (45, J(TWO, body(-0.055, 17, chest=(7, 0, 0), look=(4, 0))), "inout")], at=[("xy", 10.0, 3.0), ("xy", -10.0, 3.0)], smooth=False)
_WHIRL = {"arm.r": R(0.08, 0.47, -0.53, rel=1, fing=(0, 0, -1), palm=(0, -1, 0), pole=(-1, 0, 0)), "arm.l": L(0.08, 0.47, 0.53, rel=1, fing=(0, 0, 1), palm=(0, -1, 0), pole=(-1, 0, 0)), "leg.r": FR(0.06, 0.15, -0.11, 14, rel=1), "leg.l": FL(0.04, 0.14, 0.11, 18, rel=1)}
def _whirl(y): return {"hips": {"at": (0, 0.02, 0), "rot": (6, y, 0)}}
mv("nairG2", "Darwin_G2_Air_N", [(0, J(carried(AIR))), (4, J(_WHIRL, _whirl(-36), FIST, {"chest": {"rot": (6, -24, 0)}, "head": {"rot": (0, 20, 0)}}, arm_r=R(0.20, 0.44, -0.24, rel=1), arm_l=L(0.20, 0.44, 0.24, rel=1)), "out"), (7, J(_WHIRL, _whirl(60), {"chest": {"rot": (4, 0, 0)}, "head": {"rot": (0, 0, 0)}}), "in")] + [(f, _whirl(60 + (f - 7) * 37.5), "linear") for f in (10, 13, 16, 19, 22)] + [(26, _whirl(706), "out"), (37, J(carried(AIR), hips={"at": (0, 0, 0), "rot": (4, 720, 0)}), "inout")], at=[("xy", 0, 13.5), ("xy", 0, 13.5), ("xy", 0, 13.5)], air=True, smooth=False, recover=False)
_both = lambda f, u, l, p, **kw: J(body(0, p, chest=(p * 0.5, 0, 0), look=(12, 0)), arm_r=R(f, u, -l, pole=kw.get("pr", (0, 0.2, -1)), **kw.get("h", {})), arm_l=L(f, u, l, pole=(kw.get("pr", (0, 0.2, -1))[0], kw.get("pr", (0, 0.2, -1))[1], 1), **kw.get("h", {})))
mv("fairG2", "Darwin_G2_Air_F", [(9, J(_both(-0.12, 0.92, 0.26, -22, pr=(-0.5, -0.3, -1)), KNEEL_BACK, FIST), "out"), (12, _both(0.24, 0.82, 0.20, 6, pr=(0, -0.3, -1)), "in"), (13, _both(0.41, 0.46, 0.09, 28, h=dict(fing=(0.8, -0.6, 0), palm=(-0.5, -0.8, 0))), "linear"), (17, _both(0.22, 0.13, 0.12, 46, h=DOWNP), "out"), (23, _both(0.16, 0.12, 0.13, 48, h=DOWNP)), (35, AIR, "inout")], at=[(13, "handslot.r"), (12, "handslot.r")], air=True, smooth=False)
mv("bairG2", "Darwin_G2_Air_B", [(5, J(_both(0.30, 0.46, 0.14, 24, pr=(-0.2, -0.8, -1)), TUCK, FIST), "out"), (9, J(body(0, -4, chest=(10, 0, 0), look=(4, 0)), {"leg.r": FR(0.08, 0.16, -0.12, 10), "leg.l": FL(0.10, 0.17, 0.12, 8)}, arm_r=R(-0.42, 0.42, -0.20, pole=(0, 0.5, -1)), arm_l=L(-0.42, 0.42, 0.20, pole=(0, 0.5, 1))), "in"), (14, J(body(0, -10, chest=(8, 0, 0), look=(4, 0)), arm_r=R(-0.38, 0.36, -0.27, pole=(0, 0.5, -1)), arm_l=L(-0.38, 0.36, 0.27, pole=(0, 0.5, 1)))), (19, J(arm_r=R(-0.33, 0.33, -0.30, pole=(0, 0.5, -1)), arm_l=L(-0.33, 0.33, 0.30, pole=(0, 0.5, 1)))), (30, AIR, "inout")], at=[(9, "handslot.r")], air=True, smooth=False)
mv("uairG2", "Darwin_G2_Air_U", [(3, J(body(0, 20, chest=(12, 0, 0), look=(-8, 0)), TUCK, FIST, arm_r=R(0.10, 0.24, -0.30), arm_l=L(0.12, 0.26, 0.30)), "out"), (6, J(upper("r", 0.0), leg_r=FR(0.0, 0.10, -0.12, 30), leg_l=FL(0.06, 0.16, 0.12, 16)), "in"), (8, J(upper("r", 0.0, 0.4))), (11, J(upper("l", 0.02), leg_r=FR(0.06, 0.16, -0.12, 16), leg_l=FL(-0.04, 0.09, 0.12, 36)), "in"), (16, upper("l", 0.02, 1.0)), (19, upper("l", 0.02, 1.2)), (29, AIR, "inout")], at=[(6, "handslot.r"), (11, "handslot.l")], air=True, smooth=False)
mv("dairG2", "Darwin_G2_Air_D", [(10, J(_both(-0.02, 0.93, 0.26, -14, pr=(-0.4, -0.3, -1)), TUCK, FIST), "out"), (13, J(_both(-0.05, 0.94, 0.26, -18, pr=(-0.4, -0.3, -1)))), (16, J(body(-0.02, 40, chest=(22, 0, 0), look=(30, 0)), arm_r=R(0.17, 0.05, -0.10, pole=(0.2, 0.3, -1), **DOWNP), arm_l=L(0.17, 0.05, 0.10, pole=(0.2, 0.3, 1), **DOWNP), leg_r=FR(-0.26, 0.30, -0.12, 66), leg_l=FL(-0.22, 0.28, 0.12, 62)), "in"),
    (24, J(body(-0.03, 46, chest=(24, 0, 0), look=(30, 0)), arm_r=R(0.13, 0.04, -0.10, pole=(0.2, 0.3, -1), **DOWNP), arm_l=L(0.13, 0.04, 0.10, pole=(0.2, 0.3, 1), **DOWNP))), (31, {}), (42, AIR, "inout")], at=[(16, "handslot.r")], air=True, smooth=False)
for m in MOVES:                                                                                      # on the ground these start and end in the stance he has with them on
    if m["move"].endswith(("G1", "G2")) and not m.get("air"): m["base"] = "g" + m["move"][-1] + ":idle"
finish(MOVES, STANCE, AIR, keep=("breakerThrow",))
