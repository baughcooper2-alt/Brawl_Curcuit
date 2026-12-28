# Koko's two movesets apart (docs/koko-moveset-plan-2026-12-27.md; the motion brief: docs/koko-motion.md).
#   Arm Stance, clips "Koko_Rig_Arm_...": the backpack's arms are a climbing machine. They plant, vault, lift, whirl and drum.
#   Hand Stance, clips "Koko_Trick_...": a trick-shooting acrobat. Flips, cartwheels, his tail, a thrown blaster.
# Poses as in koko_moveset.py, whose stances and helpers they use. Where they hit is set by hand in characters/duddud.json
# (koko_tricks_data.py): the clips are keyed on that file's frames, so write the numbers first.
import math
import koko_moveset as _k
from koko_moveset import *
MOVES = _k.MOVES
MOVES.clear()
SAME = {}
_dart, _vee, _reach = _k._dart, _k._vee, _k._reach
DOWNG = dict(aim=(0, -1, 0), aup=(1, 0, 0))
LEGS = lambda f, u, l=0.10, foot=0, rel=0: {"leg.r": FR(f, u, -l, foot, rel=rel), "leg.l": FL(f + 0.02, u, l, foot, rel=rel)}


def amv(name, clip, keys, **kw):
    """A move of the Arm Stance's: from his stance (or the air) and back."""
    last = CHAR["moves"][name]["total"]
    home = AIR if CHAR["moves"][name].get("kind") == "air" or kw.get("air") else STANCE
    if keys[0][0] > 0: keys = [(0, home)] + keys
    if keys[-1][0] < last: keys = keys + [(last, home, "inout")]
    mv(name, "Koko_Rig_Arm_" + clip, keys, **dict(dict(from_stance=False, recover=False, smooth=False), **kw))
def tmv(name, clip, keys, **kw):
    n = len(MOVES); hmv(name, clip, keys, **kw); MOVES[n]["clip"] = "Koko_Trick_" + clip
def spun(p, turn): return {"at": p["hips"]["at"], "rot": tuple(a + b for a, b in zip(p["hips"]["rot"], turn))}
def home(p, turn=(0, 0, 0)):
    """Back on his stance after a whole turn: the same pose, the hips' angle carried on by it."""
    h = p["hips"]; return J(carried(p), hips={"at": h["at"], "rot": tuple(a + b for a, b in zip(h["rot"], turn))})


# === Arm Stance =================================================================================================================
# --- jab's end: both metal hands clap shut on them -----------------------------------------------------------------------------
amv("jab3", "Clap", [
    (5, J(body(-0.050, -8, 0, chest=(-12, 0, 0), look=(0, 0)), WIDE, FIST, on("l", 0.16, 1.34, 0.30, aim=(0.5, 1, 0), aup=(-1, 0.5, 0), rel=0, pole=(-0.6, 0, 1)), on("r", 0.24, 0.20, 0.34, aim=(1, -0.5, 0), rel=0, pole=(-0.8, 0.2, 1)), arm_r=RIB_R, arm_l=RIB_L), "out"),
    (9, J(body(-0.075, 20, 0, chest=(10, 0, 0), look=(0, 0), fwd=0.12), STEP, on("l", 0.60, 0.760, 0.110, aim=(1, -0.30, 0), rel=0, pole=(-0.1, 1.2, 0.8)), on("r", 0.60, 0.500, 0.110, aim=(1, 0.30, 0), rel=0, pole=(-0.1, -0.6, 1.2)), arms(-0.06, 0.42, 0.27, pole=BACK_L)), "in"),
    (11, J(body(-0.085, 24, 0, chest=(12, 0, 0), look=(0, 0), fwd=0.13), on("l", 0.61, 0.725, 0.110, aim=(1, -0.40, 0), rel=0, pole=(-0.1, 1.2, 0.8)), on("r", 0.61, 0.530, 0.110, aim=(1, 0.40, 0), rel=0, pole=(-0.1, -0.6, 1.2)))),
    (16, J(body(-0.060, 6, 0, chest=(0, 0, 0), look=(0, 0), fwd=0.05), on("l", 0.36, 1.02, 0.36, aim=(1, 0.5, 0), rel=0, pole=(-0.5, 0.7, 1)), on("r", 0.38, 0.48, 0.36, aim=(1, -0.3, 0), rel=0, pole=(-0.5, 0, 1))), "out")])

# --- dash attack: the arms plant ahead of him and he pole-vaults over them, feet first ------------------------------------------
def _pole(f, u=0.235, l=0.27, lean=0.0): return both(f, u, l, aim=(lean, -1, 0), aup=(1, lean, 0), rel=0, pole=(-0.6, 0.5, 1))
def _plant(f, u=0.235, l=0.30, lean=0.0): return pair(f, u, l, aim=(lean, -1, 0), aup=(1, lean, 0), rel=0, pole=(-0.5, 0.6, 1))
VAULT = J(body(0.31, -58, 0, chest=(14, 0, 0), look=(-6, 0), fwd=0.42), LEGS(0.72, 0.66, 0.085, -82), FIST, tail((-1, -0.3), (-1, -0.1), (-0.9, 0.3), (-0.6, 0.6), curl=0.4), arms(0.20, 0.52, 0.34, pole=(-1, -0.2, 0.6)))
amv("dashAttack", "Vault", [
    (0, J(RUNPOSE)),
    (5, J(body(-0.10, 36, 0, chest=(10, 0, 0), look=(4, 0), fwd=0.04), STEP, FIST, _plant(0.46, 0.235, 0.30, -0.25), arms(0.14, 0.40, 0.26)), "out"),
    (9, J(body(0.20, -14, 0, chest=(10, 0, 0), look=(0, 0), fwd=0.20), LEGS(0.36, 0.38, 0.10, -30), _plant(0.30, 0.235, 0.30, 0.0), arms(0.10, 0.62, 0.32, pole=(-0.8, -0.4, 0.8))), "in"),
    (12, J(VAULT, _plant(0.10, 0.240, 0.30, 0.25)), "in"),
    (17, J(VAULT, body(0.29, -64, 0, chest=(10, 0, 0), look=(-8, 0), fwd=0.46), LEGS(0.77, 0.62, 0.085, -82), _plant(-0.14, 0.260, 0.32, 0.45))),
    (22, J(body(0.12, -24, 0, chest=(8, 0, 0), look=(0, 0), fwd=0.26), LEGS(0.38, 0.22, 0.12, -20), both(-0.10, 0.80, 0.42, rel=0), arms(0.10, 0.60, 0.34)), "inout"),
    (27, J(SQUASH, body(-0.125, 28, chest=(10, 0, 0), look=(4, 0), fwd=0.08)), "in"), (29, {})])

# --- up tilt: the arms cross over his head like a pair of shears ---------------------------------------------------------------------
amv("utilt", "Shears", [
    (4, J(body(-0.100, 14, 0, chest=(6, 0, 0), look=(-8, 0)), WIDE, FIST, on("r", 0.46, 0.44, 0.34, aim=(1, -0.2, 0), rel=0, pole=(-0.1, 0, 1)), on("l", -0.58, 0.58, 0.34, aim=(-1, -0.2, 0), aup=UP, rel=0, pole=(-0.4, 0, 1)), arms(0.10, 0.36, 0.28)), "out"),
    (6, J(on("r", 0.52, 1.04, 0.32, aim=(0.7, 0.8, 0), aup=(-0.8, 0.7, 0), rel=0, pole=(-0.1, 0, 1)), on("l", -0.68, 1.12, 0.32, aim=(-0.7, 0.8, 0), aup=(0.8, 0.7, 0), rel=0, pole=(-0.4, 0, 1))), "linear"),
    (8, J(body(0.010, -6, 0, chest=(-10, 0, 0), look=(-24, 0)), STAND, on("r", 0.13, 1.42, 0.16, aim=(-0.30, 1, 0), aup=(-1, -0.3, 0), rel=0, pole=(-0.2, 0, 1)), on("l", -0.10, 1.42, 0.16, aim=(0.30, 1, 0), aup=(1, -0.3, 0), rel=0, pole=(-0.5, 0, 1)), arms(0.02, 0.40, 0.33)), "linear"),
    (10, J(on("r", -0.06, 1.42, 0.17, aim=(-0.65, 1, 0), aup=(-1, -0.65, 0), rel=0, pole=(-0.2, 0, 1)), on("l", 0.09, 1.42, 0.17, aim=(0.65, 1, 0), aup=(1, -0.65, 0), rel=0, pole=(-0.5, 0, 1))), "out"),
    (13, {}), (20, J(body(-0.030, 0, 0, chest=(-2, 0, 0), look=(-6, 0)), pair(0.0, 1.22, 0.40, aim=(0.3, 1, 0.1), aup=(-1, 0.3, 0), rel=0), LOOSE), "inout")])

# --- down tilt: one arm along the floor, hooks an ankle and drags it back to him -----------------------------------------------------------
amv("dtilt", "Ankle_Hook", [
    (4, J(LOWARM, body(-0.150, 30, 22, chest=(8, 14, 0), look=(2, 0)), on("r", 0.02, 0.17, 0.44, aim=(1, 0, 0.1), rel=0, pole=(-0.7, 0.8, 0.8))), "out"),
    (8, J(LOWARM, body(-0.170, 46, 14, chest=(12, 10, 0), look=(0, 0), fwd=0.08), on("l", -0.20, 0.74, 0.46, rel=0), on("r", 0.84, 0.115, 0.16, aim=(1, -0.03, -0.45), rel=0, pole=(-0.1, 1, 0.5)), arm_l=L(0.25, 0.10, 0.19, palm=DOWN, fing=(1, -0.1, 0.2), pole=(-0.4, 0.2, 1)), arm_r=R(-0.04, 0.36, -0.28, pole=BACK_R)), "in"),
    (10, on("r", 0.82, 0.110, 0.06, aim=(0.7, -0.03, -1), rel=0, pole=(-0.1, 1, 0.5)), "out"),
    (15, J(body(-0.140, 16, -16, chest=(-2, -14, 0), look=(2, 0), fwd=-0.06), on("r", 0.30, 0.18, 0.34, aim=(0.8, -0.05, -1), rel=0, pole=(-0.7, 1, 0.8))), "in"),
    (18, {}), (23, J(STANCE, body(-0.070, 10, -10, chest=(4, -4, 0), look=(0, 0))), "inout")])

# --- up smash: up on the arms as on stilts, and the blasters swing up from both sides and clash over him ------------------------------------
LOAD = J(body(-0.165, 26, 0, chest=(12, 0, 0), look=(-8, 0)), WIDE, FIST, _plant(-0.02, 0.240, 0.46), arms(0.10, 0.32, 0.27))
amv("usmash", "Stilts", [
    (6, J(LOAD, body(-0.130, 20, 0, chest=(8, 0, 0), look=(-6, 0))), "out"), (10, LOAD),
    (13, J(body(0.24, -2, 0, chest=(-4, 0, 0), look=(-14, 0)), LEGS(0.02, 0.28, 0.13, 30), _plant(-0.04, 0.245, 0.42), arms(0.06, 0.62, 0.34, pole=(-0.8, -0.4, 0.8))), "in"),
    (15, J(body(0.27, -6, 0, chest=(-8, 0, 0), look=(-22, 0)), LEGS(0.0, 0.26, 0.12, 40), on("r", 0.58, 1.18, 0.34, aim=(0.8, 0.7, 0), aup=(-0.7, 0.8, 0), rel=0, pole=(-0.1, 0, 1)), on("l", -0.76, 1.22, 0.34, aim=(-0.8, 0.7, 0), aup=(0.7, 0.8, 0), rel=0, pole=(-0.4, 0, 1)), arms(0.02, 0.70, 0.36, pole=(-0.6, -0.4, 0.8))), "linear"),
    (17, J(body(0.25, -8, 0, chest=(-10, 0, 0), look=(-28, 0)), on("r", 0.13, 1.70, 0.17, aim=(-0.30, 1, 0), aup=(-1, -0.3, 0), rel=0, pole=(-0.2, 0, 1)), on("l", -0.10, 1.70, 0.17, aim=(0.30, 1, 0), aup=(1, -0.3, 0), rel=0, pole=(-0.5, 0, 1))), "linear"),
    (20, J(body(0.19, -8, 0, chest=(-10, 0, 0), look=(-26, 0)), on("r", 0.03, 1.66, 0.17, aim=(-0.50, 1, 0), aup=(-1, -0.5, 0), rel=0, pole=(-0.2, 0, 1)), on("l", 0.0, 1.66, 0.17, aim=(0.50, 1, 0), aup=(1, -0.5, 0), rel=0, pole=(-0.5, 0, 1)))),
    (28, J(SQUASH, LOOSE, both(-0.02, 1.02, 0.37, aim=(0.5, 1, 0), aup=(-1, 0.5, 0))), "in"), (32, {}), (41, J(STANCE, body(-0.045, 8, -6, chest=(3, 0, 0), look=(0, 0))), "inout")])

# --- down smash: the claws grip the floor under him and he goes round on them, legs straight out ----------------------------------------------
FLARE = J(body(0.10, 80, 0, chest=(-4, 0, 0), head=(-52, 0, 0), fwd=-0.20), FIST, {"leg.r": FR(-0.03, -0.02, -0.13, 70, rel=1), "leg.l": FL(-0.01, -0.02, 0.13, 70, rel=1)}, arm_r=R(0.10, 0.50, -0.34, rel=1), arm_l=L(0.10, 0.50, 0.34, rel=1))
def _flare(y, up=0.10): return turned(J(FLARE, body(up, 80, 0, chest=(-4, 0, 0), head=(-52, 0, 0), fwd=-0.20), pair(0.06, 0.245, 0.24, aim=(0, -1, 0), aup=(1, 0, 0), rel=0, pole=(-0.3, 0.6, 1))), y)
amv("dsmash", "Flare", [
    (5, J(body(-0.150, 40, 0, chest=(10, 0, 0), look=(0, 0)), WIDE, FIST, _plant(0.16, 0.240, 0.30), arms(0.14, 0.34, 0.27)), "out"), (7, {}),
    (12, _flare(20), "in"), (15, _flare(110), "linear"), (17, _flare(185), "linear"), (20, _flare(360), "linear"), (24, _flare(560), "linear"), (28, _flare(690), "out"),
    (34, J(SQUASH, hips={"at": (0, -0.130, 0), "rot": (28, 718, 0)}, chest={"rot": (10, 0, 0)}, head={"rot": (-34, 0, 0)}), "inout"), (38, {}), (50, J(STANCE, hips={"at": STANCE["hips"]["at"], "rot": (7, 710, 0)}), "inout")])

# --- in the air: a windmill, a double hammer, the big kick of both barrels, one-two pistons, a pogo stick --------------------------------------------
def _mill(a, r=0.60):
    out = {}
    for s, d in (("r", 0), ("l", 180)):
        c, n = math.cos(math.radians(a + d)), math.sin(math.radians(a + d))
        out.update(on(s, r * c, 0.72 + r * n, 0.46, aim=(c, n, 0), aup=(-n, c, 0), rel=0, pole=(-0.2, 0.3, 1)))
    return out
MILL = J(body(0.02, 8, 0, chest=(8, 0, 0), look=(2, 0)), TUCK, FIST, tail((-1, 0.2), (-0.8, 0.8), (0, 1), (0.6, 0.6)), arms(0.16, 0.48, 0.24))
amv("nair", "Windmill", [(5, J(MILL, _mill(130, 0.50)), "out")] + [(7 + 2 * i, J(MILL, body(0.02, 8 + 6 * math.sin(i * 1.6), 0, chest=(8, 0, 0), look=(2, 0)), _mill(85 - 60 * i)), "linear") for i in range(9)]
    + [(26, _mill(85 - 60 * 9, 0.58), "out"), (30, J(AIR, both(-0.02, 0.90, 0.44)), "inout")])
amv("fair", "Hammer", [
    (6, J(body(0.03, -24, 0, chest=(-16, 0, 0), look=(2, 0)), TUCK, FIST, pair(-0.30, 1.26, 0.40, aim=(-0.7, 1, 0), aup=(-1, -0.7, 0), rel=0, pole=(-0.6, 0.2, 1)), arms(-0.02, 0.62, 0.34, pole=(-1, 0, 0.5))), "out"), (8, {}),
    (10, J(body(0.05, 4, 0, chest=(4, 0, 0), look=(6, 0)), pair(0.24, 1.42, 0.30, aim=(0.6, 1, 0), aup=(-1, 0.6, 0), rel=0, pole=(-0.5, 0.4, 1))), "in"),
    (12, J(body(0.0, 40, 0, chest=(18, 0, 0), look=(12, 0)), LEGS(-0.16, 0.24, 0.12, 50), pair(0.66, 0.88, 0.17, aim=(1, -0.25, -0.05), rel=0, pole=(-0.1, 1, 0.8)), arms(-0.02, 0.42, 0.26, pole=BACK_L)), "linear"),
    (14, J(body(-0.02, 52, 0, chest=(20, 0, 0), look=(16, 0)), pair(0.58, 0.40, 0.15, aim=(0.7, -1, -0.05), aup=(1, 0.7, 0), rel=0, pole=(0.1, 1, 0.8))), "linear"),
    (18, pair(0.36, 0.22, 0.17, aim=(0.2, -1, 0), aup=(1, 0.2, 0), rel=0, pole=(-0.1, 1, 0.8)), "out"), (24, {}), (33, AIR, "inout")])
amv("bair", "Kickback", [
    (6, J(body(0.0, -10, 0, chest=(-8, 0, 0), look=(0, 0)), TUCK, FIST, both(-0.06, 1.05, 0.36, aim=(-0.5, 1, 0), aup=(-1, -0.5, 0)), arms(0.18, 0.50, 0.20)), "out"),
    (10, J(body(0.0, 14, 0, chest=(6, 0, 0), look=(0, 0)), REAR)), (12, J(body(0.0, 18, 0, chest=(8, 0, 0), look=(0, 0)), pair(-0.50, 0.86, 0.34, aim=AFT, aup=UP, rel=0, pole=(0, 1, 0.8))), "in"),
    (15, J(body(0.04, 62, 0, chest=(-14, 0, 0), look=(4, 0), fwd=0.08), pair(-0.26, 0.98, 0.40, aim=(-1, 0.55, 0), aup=(0.55, 1, 0), rel=0, pole=(0.2, 1, 0.9)), LEGS(-0.30, 0.36, 0.11, 70), arms(0.42, 0.58, 0.24, pole=(-0.4, -0.7, 0.8)), tail((-1, 0.2), (-1, 0.1), (-1, 0.1), (-1, 0.3), curl=0.2)), "out"),
    (20, J(body(0.03, 56, 0, chest=(-10, 0, 0), look=(2, 0), fwd=0.05))), (30, AIR, "inout")])
def _piston(s, k):      # s: the arm that goes up; k 1 right out, 0 drawn back
    o = "l" if s == "r" else "r"; y = 16 if s == "r" else -16
    return J(body(0.03 * k, -8, y * k, chest=(-10, y * k, 0), look=(-30, 0)), on(s, 0.05, 1.00 + 0.52 * k, 0.32 - 0.16 * k, aim=(0.03, 1, 0), aup=(-1, 0.03, 0), rel=0, pole=(-0.4, 0, 1)), on(o, -0.10, 0.74, 0.46, aim=(0.1, 1, 0.1), aup=(-1, 0.1, 0), rel=0, pole=(-0.8, -0.2, 1)))
amv("uair", "One_Two", [
    (5, J(_piston("r", 0), body(0, 10, -18, chest=(8, -14, 0), look=(-20, 0)), TUCK, FIST, arms(0.12, 0.46, 0.27)), "out"), (8, J(_piston("r", 1), LEGS(0.0, 0.12, 0.12, 40)), "in"), (10, {}),
    (12, J(_piston("l", 0), body(0, 2, 0, chest=(0, 0, 0), look=(-24, 0))), "inout"), (14, _piston("l", 1.12), "in"), (17, {}), (26, J(AIR, both(-0.02, 1.04, 0.38)), "inout")])
POGO = J(body(0.17, 4, 0, chest=(6, 0, 0), look=(24, 0)), LEGS(0.10, 0.42, 0.13, 10), FIST, tail((-1, 0.4), (-0.8, 0.9), (-0.2, 1), (0.5, 0.7)), arms(0.14, 0.72, 0.28, pole=(-0.6, -0.5, 0.8)))
amv("dair", "Pogo", [
    (7, J(body(0.10, 10, 0, chest=(12, 0, 0), look=(20, 0)), TUCK, FIST, _plant(0.02, 0.52, 0.34), arms(0.18, 0.60, 0.26)), "out"), (9, {}),
    (12, J(POGO, _plant(0.03, 0.200, 0.20)), "in"), (15, _plant(0.03, 0.215, 0.20)), (24, J(POGO, _plant(0.03, 0.200, 0.20))), (33, AIR, "inout")])
amv("pogoHop", "Pogo_Hop", [
    (0, J(POGO, _plant(0.03, 0.200, 0.20))), (3, J(POGO, body(-0.06, 14, 0, chest=(14, 0, 0), look=(20, 0)), _plant(0.03, 0.215, 0.34), LEGS(0.12, 0.26, 0.15, 10)), "out"),
    (7, J(POGO, body(0.20, -6, 0, chest=(-8, 0, 0), look=(0, 0)), _plant(0.0, 0.200, 0.20, -0.1), LEGS(-0.02, 0.30, 0.10, 45)), "in"),
    (12, J(carried(CURLED), FOLDED, body(0.12, 110, chest=(18, 0, 0), head=(10, 0, 0))), "in"), (17, body(0.12, 235, chest=(18, 0, 0), head=(10, 0, 0)), "linear"), (22, J(carried(AIR), body(0, 354, chest=(4, 0, 0), head=(0, 0, 0))), "out"),
    (26, J(carried(AIR), hips={"at": (0, 0, 0), "rot": (366, 0, 0)}), "inout")], air=True)

# --- throws: round and round, over and down, up on the barrels, drummed flat ----------------------------------------------------------------------------
GRIPPED = J(CLUTCH, pair(0.46, 0.620, 0.190, aim=(1, 0, -0.35), rel=0, pole=(-0.2, 1, 0.9)), arms(0.10, 0.44, 0.27))
def _whirl(y): return turned(J(body(-0.095, -10, 0, chest=(-8, 0, 0), head=(8, 0, 0)), WIDE, GRIPPED, pair(0.50, 0.640, 0.180, aim=(1, 0, -0.30), rel=0, pole=(-0.2, 1, 0.9))), y)
amv("fthrow", "Whirl", [
    (0, HOLD), (5, J(HOLD, GRIPPED, body(-0.090, 10, -26, chest=(4, -14, 0), look=(0, 0))), "out"), (8, _whirl(0), "inout")] + [(8 + 2 * i, _whirl(65.5 * i), "linear") for i in range(1, 11)] + [
    (30, J(_whirl(720), hips={"at": (0.05, -0.085, 0), "rot": (18, 720, 0)}, chest={"rot": (10, 0, 0)}, head={"rot": (-26, 0, 0)}, **{k: v for k, v in pair(0.66, 0.720, 0.330, aim=(1, 0.3, 0.2), rel=0, pole=(-0.1, 1, 0.9)).items()}), "linear"),
    (34, {}), (40, J(STANCE, hips={"at": (0, -0.07, 0), "rot": (4, 716, 0)}), "inout"), (52, J(STANCE, hips={"at": STANCE["hips"]["at"], "rot": (7, 710, 0)}), "inout")])
amv("bthrow", "Suplex", [
    (0, HOLD), (7, J(body(-0.12, 20, 0, chest=(8, 0, 0), look=(0, 0)), WIDE, GRIPPED, pair(0.44, 0.44, 0.200, aim=(1, 0.1, -0.35), rel=0, pole=(-0.2, 1, 0.9)), _reach(0.40, 0.44, 0.13)), "out"),
    (13, J(body(0.02, -16, 0, chest=(-14, 0, 0), look=(-24, 0)), pair(0.14, 1.36, 0.200, aim=(0.1, 1, -0.2), aup=(-1, 0.1, 0), rel=0, pole=(-0.3, 0, 1)), arms(0.10, 0.90, 0.20, pole=(0.4, -0.3, 1))), "in"),
    (19, J(body(-0.07, -62, 0, chest=(-24, 0, 0), head=(-20, 0, 0), fwd=0.08), pair(-0.66, 0.30, 0.200, aim=(-1, -0.7, -0.2), aup=(-0.7, 1, 0), rel=0, pole=(0.2, 1, 1)), arms(-0.42, 0.26, 0.24, pole=(0.2, 0.6, 1)), {"leg.r": FR(0.18, 0.085, -0.17, 0), "leg.l": FL(0.20, 0.085, 0.17, 0)}, tail((0.5, 0.1, 0.9), (0.7, 0.05, 0.8), (1, 0.0, 0.2), (1, 0.4, 0), rel=0, curl=0.2)), "in"),
    (24, {}), (33, J(SQUASH), "inout"), (36, {})])
amv("uthrow", "Barrel_Lift", [
    (0, HOLD), (6, J(body(-0.14, 16, 0, chest=(8, 0, 0), look=(-4, 0)), WIDE, FIST, pair(0.44, 0.34, 0.220, aim=(0.5, 1, 0), aup=(-1, 0.5, 0), rel=0, pole=(-0.4, 0.2, 1)), arms(0.12, 0.36, 0.27)), "out"),
    (13, J(body(0.0, -6, 0, chest=(-8, 0, 0), look=(-30, 0)), STAND, pair(0.06, 1.42, 0.170, aim=(0, 1, -0.05), aup=(-1, 0, 0), rel=0, pole=(-0.4, 0, 1)), arms(0.02, 0.44, 0.34)), "in"), (17, J(body(-0.05, 0, 0, chest=(-4, 0, 0), look=(-28, 0)), pair(0.06, 1.34, 0.180, aim=(0, 1, -0.05), aup=(-1, 0, 0), rel=0, pole=(-0.4, 0, 1))), "inout"),
    (20, J(body(0.0, -6, 0, chest=(-8, 0, 0), look=(-30, 0)), pair(0.06, 1.44, 0.170, aim=(0, 1, -0.05), aup=(-1, 0, 0), rel=0, pole=(-0.4, 0, 1))), "in"), (22, J(body(-0.15, 12, 0, chest=(6, 0, 0), look=(-26, 0)), WIDE, pair(0.0, 1.04, 0.300, aim=(0, 1, 0.1), aup=(-1, 0, 0), rel=0, pole=(-0.6, -0.2, 1))), "out"),
    (28, {}), (38, J(STANCE, body(-0.055, 8, -8, chest=(3, -2, 0), look=(-4, 0))), "inout")])
def _drum(s):
    o = "l" if s == "r" else "r"; y = 10 if s == "r" else -10
    return J(body(-0.115, 26, y, chest=(10, y, 0), look=(20, 0)), on(s, 0.60, 0.27, 0.13, aim=(0.15, -1, 0), aup=(1, 0.15, 0), rel=0, pole=(-0.2, 1, 0.9)), on(o, 0.42, 1.02, 0.34, aim=(0.7, -0.7, 0), aup=(0.7, 0.7, 0), rel=0, pole=(-0.4, 0.8, 1)))
amv("dthrow", "Drum", [
    (0, HOLD), (6, J(body(-0.03, 0, 0, chest=(-4, 0, 0), look=(10, 0)), WIDE, GRIPPED, pair(0.44, 0.90, 0.200, aim=(1, 0.3, -0.35), rel=0, pole=(-0.2, 1, 0.9))), "out"), (9, J(body(-0.12, 30, 0, chest=(12, 0, 0), look=(20, 0)), FIST, pair(0.56, 0.26, 0.180, aim=(1, -0.6, -0.2), rel=0, pole=(-0.2, 1, 0.9)), arms(0.0, 0.38, 0.28)), "in"),
    (12, _drum("r"), "linear"), (15, _drum("l"), "linear"), (18, _drum("r"), "linear"), (21, _drum("l"), "linear"), (23, J(body(-0.02, 0, 0, chest=(-8, 0, 0), look=(14, 0)), pair(0.24, 1.22, 0.30, aim=(0.5, 0.6, 0), aup=(-0.6, 0.5, 0), rel=0, pole=(-0.5, 0.3, 1))), "out"),
    (25, J(body(-0.145, 36, 0, chest=(14, 0, 0), look=(20, 0)), pair(0.60, 0.27, 0.120, aim=(0.15, -1, 0), aup=(1, 0.15, 0), rel=0, pole=(-0.2, 1, 0.9))), "in"), (29, {}), (39, J(STANCE, body(-0.06, 10, -8, chest=(4, -3, 0), look=(2, 0))), "inout")])

# === Hand Stance =================================================================================================================================
FLY0 = {"gfly.r": 0.0, "gf.r": 0.30, "gu.r": 0.52, "gspin.r": 0.0}
def fly(f, u, spin): return {"gfly.r": 1.0, "gf.r": f, "gu.r": u, "gspin.r": spin}
OPENR = {"fist.r": 0.1}
# --- forward tilt: the right blaster goes out spinning, comes back past him, and his tail has it ------------------------------------------------------
CATCH = tail((-1, 0.5), (-0.6, 1), (-0.1, 1), (0.2, 1), curl=0.35)
tmv("ftiltH", "Gun_Toss", [
    (0, J(HSTANCE, FLY0)), (3, J(body(-0.055, 6, -26, chest=(2, -22, 0), look=(0, 0)), STAND, FLY0, gun("r", -0.08, 0.540, 0.360, aim=(0.4, 0.8, 0.4)), gun("l", 0.26, 0.460, 0.220)), "out"),
    (5, J(body(-0.080, 18, 22, chest=(6, 22, 0), look=(0, 0), fwd=0.12), STEP, gun("r", 0.440, 0.560, 0.080), {"gfly.r": 0.0, "gspin.r": -90.0}), "in"), (6, J(OPENR, fly(0.62, 0.56, -200)), "linear"),
    (9, fly(0.86, 0.60, -640), "linear"), (12, J(body(-0.070, 12, 8, chest=(4, 6, 0), look=(0, 0), fwd=0.06), fly(0.94, 0.68, -1080), gun("r", 0.24, 0.50, 0.24)), "out"), (15, J(CATCH, fly(0.66, 0.86, -1560)), "in"), (18, J(body(-0.055, 8, -6, chest=(2, -4, 0), look=(-6, 0)), fly(0.06, 1.32, -2000)), "linear"),
    (20, J(CATCH, fly(-0.40, 0.98, -2250)), "linear"), (22, fly(-0.40, 0.90, -2430), "out"), (25, J(HSTANCE, {"gfly.r": 0.6, "gf.r": -0.04, "gu.r": 1.10, "gspin.r": -2520.0, "fist.r": 0.8}), "inout"), (27, J(HSTANCE, {"gfly.r": 0.0, "gspin.r": -2520.0}), "in")])
# --- up tilt: a backflip off one foot, both heels up through them, a shot on the way over ---------------------------------------------------------------
HTUCK = J(guns(0.20, 0.40, 0.26, rel=1), claws(-0.20, 0.80, 0.44, point=(-0.8, 0.6, 0.4), face=FWD, k=0.5, rel=1), {"leg.r": FR(0.14, 0.26, -0.12, 10, rel=1), "leg.l": FL(0.13, 0.25, 0.12, 10, rel=1)})
def _heels(p, up, k=1.0): return J(HTUCK, body(up, p, chest=(6, 0, 0), head=(12, 0, 0)), {"leg.r": FR(0.10 * k, 0.055, -0.09, -20, rel=1), "leg.l": FL(0.02, 0.055, 0.09, -20, rel=1)}, guns(0.10, 0.50, 0.36, rel=1), tail((-1, -0.2), (-1, 0.3), (-0.5, 1), (0.4, 0.8)))
tmv("utiltH", "Flip_Kick", [
    (0, J(HSTANCE)), (3, J(HSTANCE, body(-0.13, 6, 0, chest=(8, 0, 0), look=(-8, 0)), guns(0.05, 0.36, 0.34, rel=1)), "out"), (5, _heels(-66, 0.20), "in"), (7, _heels(-120, 0.40), "linear"), (9, _heels(-178, 0.52), "linear"),
    (12, J(HTUCK, body(0.44, -250, chest=(14, 0, 0), head=(6, 0, 0)), gun("r", 0.16, 0.72, 0.30, aim=UP, aup=AFT, rel=0)), "linear"), (15, J(HTUCK, body(0.20, -315, chest=(10, 0, 0), head=(-6, 0, 0))), "linear"),
    (18, J(SQUASH, INHANDS, FREE2, HIPGUN, hips={"at": (0, -0.12, 0), "rot": (-336, -8, 0)}, head={"rot": (-24, 0, 0)}), "out"), (24, J(HSTANCE, hips=spun(HSTANCE, (-360, 0, 0))), "inout")])
# --- neutral air: a cartwheel, chest to the crowd, a shot each way --------------------------------------------------------------------------------------------
STAR = J({"leg.r": FR(0.0, 0.10, -0.26, 0, rel=1), "leg.l": FL(0.0, 0.10, 0.26, 0, rel=1)}, guns(0.04, 0.66, 0.50, aim=(0.05, 0.3, 1), aup=(0.2, 1, -0.3), rel=1, pole=(-0.3, -0.6, 1)), claws(-0.14, 1.05, 0.62, point=(0, 0.6, 1), face=FWD, k=1.0, rel=1), tail((-0.8, -0.4), (-0.5, -0.8), (0, -1), (0.4, -0.6), curl=0.3))
def _wheel(r, up=0.06): return J(STAR, body(up, 0, -78, r, chest=(0, 0, 0), head=(0, 26, 0)))
tmv("nairH", "Cartwheel", [(0, J(carried(HAIR))), (3, J(carried(HAIR), body(0.02, 4, -50, -22, chest=(4, -10, 0), head=(0, 20, 0))), "out"), (5, _wheel(35), "in"), (8, _wheel(118), "linear"), (11, _wheel(200), "linear"), (14, _wheel(280), "linear"), (18, _wheel(345, 0.02), "out"), (28, J(carried(HAIR), hips={"at": HAIR["hips"]["at"], "rot": (HAIR["hips"]["rot"][0], 0, 360)}), "inout")])
# --- forward air: he spins his back to them and the tail cracks like a whip --------------------------------------------------------------------------------------
LASH = tail((-1, 0.45), (-1, 0.30), (-1, 0.12), (-1, 0.05), curl=0.0)
def _lash(y, p=14, t=LASH): return J(carried(HAIR), body(0.02, p, y, chest=(8, 0, 0), head=(-10, 0, 0)), HTUCK, guns(0.18, 0.46, 0.24, rel=1), claws(-0.02, 1.02, 0.46, point=(0.4, 1, 0.3), face=FWD, k=0.4, rel=1), t)
tmv("fairH", "Tail_Whip", [(0, J(carried(HAIR))), (4, _lash(-50, 18, tail((-0.9, -0.5), (-0.5, -0.9), (0.4, -0.8), (0.8, 0.0), curl=0.7)), "out"), (6, _lash(90, 4), "in"), (7, _lash(140, -6), "linear"), (9, _lash(195, -10), "linear"), (11, _lash(235, -6), "out"),
    (18, _lash(335, 8, CURVE), "inout"), (26, home(HAIR, (0, 360, 0)), "inout")])
# --- back air: a mule's kick, both feet -----------------------------------------------------------------------------------------------------------------------------
tmv("bairH", "Mule_Kick", [(4, J(HAIR, body(0.02, 34, 0, chest=(20, 0, 0), look=(8, 0)), TUCK, guns(0.24, 0.42, 0.20)), "out"), (7, J(body(0.04, 74, 0, chest=(-10, 0, 0), look=(10, 0), fwd=-0.12), guns(0.26, 0.44, 0.24, aim=(1, -0.1, 0.1)), claws(-0.02, 0.98, 0.50, point=(0.6, 0.6, 0.6), face=FWD, k=0.9), LEGS(-0.60, 0.56, 0.075, 95), tail((-0.2, 1), (0.2, 1), (0.7, 0.8), (1, 0.2))), "in"),
    (10, J(body(0.03, 80, 0, chest=(-14, 0, 0), look=(10, 0), fwd=-0.14))), (15, J(HAIR, body(0.0, 28, 0, chest=(8, 0, 0), look=(4, 0)), TUCK), "inout")])
# --- up smash: up on his tail, round like a top, both blasters pouring straight up -----------------------------------------------------------------------------------------
PERCHT = tail((0.15, -1), (0.05, -1), (-0.4, -0.8), (-1, -0.15), curl=0.35, rel=0)
def _top(y, up=0.33): return turned(J(body(up, -4, 0, chest=(-6, 0, 0), head=(-14, 0, 0)), PERCHT, {"leg.r": FR(0.14, 0.46, -0.13, 10), "leg.l": FL(-0.06, 0.38, 0.12, 50)}, guns(0.08, 0.860, 0.26, aim=(0, 1, -0.05), aup=(-1, 0, 0), pole=(0.1, -1, 0.8)), claws(-0.12, 0.98, 0.70, point=(0, 0.2, 1), face=UP, k=1.0)), y)
tmv("usmashH", "Tail_Top", [(5, J(HLOW, guns(0.18, 0.38, 0.28, aim=(0.4, 1, 0.1), aup=(-1, 0.4, 0))), "out"), (8, {}), (11, _top(60, 0.24), "in"), (12, _top(100), "linear")] + [(12 + 3 * i, _top(100 + 135 * i), "linear") for i in range(1, 5)] + [
    (29, J(SQUASH, INHANDS, FREE2, HIPGUN, hips={"at": (0, -0.12, 0), "rot": (28, 716, 0)}, head={"rot": (-34, 0, 0)}), "inout"), (39, J(HSTANCE, hips=spun(HSTANCE, (0, 720, 0))), "inout")])
# --- down smash: he drops into the splits, a blaster out level each way --------------------------------------------------------------------------------------------------------
SPLIT = J(body(-0.235, 2, -10, chest=(0, -6, 0), look=(0, 0)), {"leg.l": FL(0.40, 0.055, 0.07, -38, pole=(0, 1, 0.3)), "leg.r": FR(-0.40, 0.050, -0.07, 150, pole=(0, 1, -0.3))}, gun("l", 0.36, 0.300, 0.12), gun("r", -0.33, 0.300, 0.20, aim=(-1, 0, 0), pole=(-0.2, 0.7, 1)), claws(-0.10, 0.86, 0.60, point=(0, 1, 0.8), face=FWD, k=1.0), tail((-1, 0.4), (-0.6, 1), (0.1, 1), (0.6, 0.5)))
tmv("dsmashH", "Splits", [(4, J(body(0.03, 0, 0, chest=(-4, 0, 0), look=(4, 0)), WIDE, guns(0.16, 0.66, 0.30, aim=(0.4, 1, 0.1), aup=(-1, 0.4, 0)), WINGS), "out"), (6, {}), (9, J(SPLIT, body(-0.16, 2, -10, chest=(0, -6, 0), look=(4, 0)), gun("l", 0.24, 0.42, 0.16), gun("r", -0.18, 0.42, 0.26, aim=(-1, 0.1, 0), pole=(-0.2, 0.7, 1))), "in"), (11, SPLIT, "in"),
    (13, J(SPLIT, gun("l", 0.29, 0.330, 0.14, aim=(1, 0.22, 0)), gun("r", -0.26, 0.330, 0.22, aim=(-1, 0.22, 0), pole=(-0.2, 0.7, 1))), "out"), (17, SPLIT), (23, {}), (32, J(HSTANCE, body(-0.10, 16, -8, chest=(5, -4, 0), look=(0, 0)), WIDE), "inout")])
# --- back throw: the claws pull them through under him while he goes over the top; then two in the back ---------------------------------------------------------------------------------
def _round(g):
    p = turned(J(HSTANCE, INHANDS, WIDE, body(-0.090, 12, 0, chest=(6, 0, 0), look=(0, 0), fwd=0.05), g), 172)
    return J(p, hips={"at": p["hips"]["at"], "rot": (p["hips"]["rot"][0] + 360, *p["hips"]["rot"][1:])})
tmv("bthrowH", "Leapfrog", [(0, J(HHOLD)), (5, J(HHOLD, body(-0.12, 18, 0, chest=(8, 0, 0), look=(4, 0)), guns(0.10, 0.36, 0.30)), "out"), (10, J(HTUCK, body(0.42, 60, chest=(16, 0, 0), head=(4, 0, 0)), _dart(0.36, 0.52, 0.22, 0.4)), "in"), (15, J(HTUCK, body(0.56, 180, chest=(18, 0, 0), head=(8, 0, 0)), claws(0.0, 0.62, 0.30, point=(0, -1, 0), face=FWD, k=0.4)), "linear"),
    (20, J(HTUCK, body(0.26, 300, chest=(12, 0, 0), head=(-8, 0, 0)), claws(-0.36, 0.66, 0.34, point=(-1, 0, 0), k=1.0)), "linear"), (24, _round(guns(0.38, 0.540, 0.200))), (27, _round(guns(0.28, 0.600, 0.240, aim=(1, 0.3, 0)))), (33, {}), (42, J(HSTANCE, hips={"at": HSTANCE["hips"]["at"], "rot": (373, -8, 0)}), "inout")])
# --- up throw: tossed up, and kept up there a shot at a time ---------------------------------------------------------------------------------------------------------------------------
def _jug(s, k): return J(body(-0.075 + 0.02 * k, -4 - 2 * k, 0, chest=(-8, 0, 0), look=(-34, 0)), gun("r", 0.14, 0.700 + (0.07 * k if s == "r" else 0) - 0.05, 0.31, aim=(0.05, 1, -0.10), aup=(-1, 0.05, 0), pole=(0.1, -1, 0.8)), gun("l", 0.14, 0.700 + (0.07 * k if s == "l" else 0) - 0.05, 0.31, aim=(0.05, 1, -0.10), aup=(-1, 0.05, 0), pole=(0.1, -1, 0.8)))
tmv("uthrowH", "Juggle", [(0, J(HHOLD)), (7, J(HHOLD, body(-0.12, 14, 0, chest=(6, 0, 0), look=(0, 0)), _dart(0.42, 0.42, 0.19, 0.35)), "out"), (13, J(body(0.0, -6, 0, chest=(-6, 0, 0), look=(-26, 0)), WIDE, claws(0.14, 1.44, 0.24, point=(0.1, 1, 0.2), face=(-1, 0.1, 0), k=1.0)), "in"), (18, J(_jug("r", 0), WINGS), "inout")]
    + [k for i, f in enumerate((20, 24, 28, 32)) for k in ((f, _jug("rl"[i % 2], 1), "in"), (f + 2, _jug("rl"[i % 2], 0), "out"))] + [(36, J(_jug("r", 1.4), _jug("l", 1.4)), "in"), (38, J(body(-0.10, 6, 0, chest=(2, 0, 0), look=(-28, 0))), "out"), (42, {})])
