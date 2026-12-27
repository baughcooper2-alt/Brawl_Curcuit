# Darwin with nothing on his hands: the gadget moves (docs/darwin-moveset-plan-2026-12-27.md; the motion brief: docs/darwin-motion.md).
# Poses as in darwin_moveset.py, whose stance and helpers they use. The gadgets themselves, and their own clips in the same frames,
# are made by tools/fighters/darwin/gadgets.py. The clips are new ones ("Darwin_Gad_..."): his old ones still serve other moves.
import darwin_moveset as _d
from darwin_moveset import *
MOVES = _d.MOVES
MOVES.clear()
SAME = {"nairPlain": "nair"}
# where things hit is set by hand in characters/darwin.json: the gadget reaches further than any bone


def _w(v): return (v[2], v[1], v[0])
def _n(v): k = math.sqrt(sum(c * c for c in v)); return tuple(c / k for c in v)
def _x(a, b): return (a[1] * b[2] - a[2] * b[1], a[2] * b[0] - a[0] * b[2], a[0] * b[1] - a[1] * b[0])
def tool(t, f, side="r"):
    """A fist round a shaft that points along t, its knuckles (a hammer's face) toward f."""
    a, b = _n(_w(t)), _w(f)
    k = sum(p * q for p, q in zip(a, b)); b = _n(tuple(q - k * p for p, q in zip(a, b)))
    z = _x(a, b) if side == "r" else _x(b, a)
    return dict(fing=_w(b), palm=_w(z))


UPP = dict(fing=(0.1, 1, 0), palm=(-1, 0.1, 0))
FW = dict(fing=(1, 0, 0), palm=(0, -1, 0))
EARS = {"arm.r": R(0.03, 0.60, -0.29, fing=(0.05, 0.8, 0.6), palm=(0.1, -0.4, 0.9), pole=(-0.1, -0.8, -1)), "arm.l": L(0.03, 0.60, 0.29, fing=(0.05, 0.8, -0.6), palm=(0.1, -0.4, -0.9), pole=(-0.1, -0.8, 1))}

# --- jab: a straight left, a straight right, then the brain does the work ------------------------------------------------------------------------
mv("jab1", "Darwin_Gad_Jab_1", [
    (2, J(body(-0.03, 5, 24, chest=(0, 20, 0), look=(2, 0)), STAND, FIST, arm_l=L(-0.04, 0.45, 0.36, pole=(-1, -0.2, 0.6)), arm_r=R(0.20, 0.42, -0.24)), "out"),
    (5, J(body(-0.05, 14, -24, chest=(6, -22, 0), look=(2, 0), fwd=0.03), STEP, arm_l=L(0.43, 0.505, 0.05, pole=(-0.3, -0.5, 1), **FW), arm_r=R(0.02, 0.38, -0.33, pole=BACK_R)), "in"),
    (8, J(body(-0.05, 16, -29, chest=(7, -26, 0), look=(2, 0), fwd=0.035), arm_l=L(0.41, 0.48, 0.02, pole=(-0.3, -0.5, 1), **FW)), "out"),
    (13, J(body(-0.035, 12, -10, chest=(4, -8, 0), look=(3, 0)), arm_l=L(0.25, 0.40, 0.22), arm_r=R(0.10, 0.36, -0.30)), "inout")])
mv("jab2", "Darwin_Gad_Jab_2", [
    (0, J(body(-0.045, 13, -22, chest=(5, -18, 0), look=(2, 0)), STEP, FIST, arm_l=L(0.32, 0.45, 0.10), arm_r=R(-0.02, 0.40, -0.36, pole=BACK_R))),
    (3, J(body(-0.03, 6, -34, chest=(-2, -28, 0), look=(2, 0)), arm_r=R(-0.14, 0.47, -0.36, pole=(-1, -0.2, -0.5)), arm_l=L(0.22, 0.44, 0.20)), "out"),
    (6, J(body(-0.06, 18, 24, chest=(8, 24, 0), look=(2, 0), fwd=0.05), STEP_R, arm_r=R(0.46, 0.51, -0.04, pole=(-0.3, -0.5, -1), **FW), arm_l=L(-0.06, 0.38, 0.33, pole=BACK_L)), "in"),
    (9, J(body(-0.06, 20, 30, chest=(9, 28, 0), look=(2, 0), fwd=0.055), arm_r=R(0.43, 0.47, 0.0, pole=(-0.3, -0.5, -1), **FW)), "out"),
    (15, J(body(-0.04, 13, 8, chest=(5, 6, 0), look=(3, 0)), arm_r=R(0.24, 0.36, -0.22), arm_l=L(0.14, 0.38, 0.30)), "inout")])
BUTT = J(carried(TEMPLES), {"fist.r": 0.05, "fist.l": 0.05})
mv("jab3", "Darwin_Gad_Jab_3", [
    (6, J(body(-0.02, -14, 0, chest=(-12, 0, 0), look=(-12, 0)), WIDE, BUTT, brain(0.86)), "out"),
    (9, J(body(-0.07, 24, 0, chest=(12, 0, 0), look=(26, 0), fwd=0.05), STEP, brain(1.62)), "in"),
    (12, J(body(-0.075, 26, 0, chest=(13, 0, 0), look=(28, 0), fwd=0.05), brain(1.30))),
    (15, brain(1.44)), (18, brain(1.18)),
    (26, J(body(-0.03, 6, 0, chest=(2, 0, 0), look=(-2, 0)), STAND, brain(1.0), {"fist.r": 0.5, "fist.l": 0.5}, arm_r=R(0.16, 0.44, -0.34), arm_l=L(0.17, 0.45, 0.34)), "inout")])

# --- dash attack: the rocket on his back goes off, and he goes with it --------------------------------------------------------------------------------
FLY = J(body(0.06, 82, 0, 0, chest=(4, 0, 0), look=(38, 0)), OPEN, arm_r=R(-0.20, 0.50, -0.40, fing=(-1, 0.2, -0.4), palm=(0, -1, 0), pole=(-0.2, 1, -0.6)), arm_l=L(-0.20, 0.50, 0.40, fing=(-1, 0.2, 0.4), palm=(0, -1, 0), pole=(-0.2, 1, 0.6)),
        leg_r=FR(-0.27, 0.36, -0.13, 82), leg_l=FL(-0.25, 0.41, 0.13, 82))
mv("dashAttack", "Darwin_Gad_Dash_Attack", [
    (0, J(RUNPOSE)), (4, J(body(-0.08, 16, chest=(-10, 0, 0), look=(-6, 0)), STEP, OPEN, arm_r=R(0.14, 0.52, -0.44, pole=(-0.6, -0.6, -1)), arm_l=L(0.15, 0.53, 0.44, pole=(-0.6, -0.6, 1))), "out"),
    (8, FLY, "in"), (12, J(FLY, body(0.09, 78, 6, 16, chest=(0, 0, 0), look=(34, 0)), leg_r=FR(-0.24, 0.46, -0.13, 82), leg_l=FL(-0.27, 0.35, 0.13, 82))),
    (17, J(FLY, body(0.05, 85, -6, -16, chest=(6, 0, 0), look=(40, 0)), leg_r=FR(-0.27, 0.33, -0.13, 82), leg_l=FL(-0.24, 0.45, 0.13, 82))),
    (22, J(FLY, body(0.06, 80, 0, 6, chest=(2, 0, 0), look=(34, 0)))),
    (27, J(FRONT, body(-0.13, 88, chest=(-4, 0, 0), head=(-30, 0, 0)), OPEN), "in"), (31, J(FRONT, body(-0.10, 78, chest=(-10, 0, 0), head=(-44, 0, 0)))), (35, FRONT, "in"),
    (41, J(SQUASH, body(-0.10, 34, chest=(10, 0, 0), look=(8, 0))), "inout")], smooth=False)

# --- tilts ---------------------------------------------------------------------------------------------------------------------------------------------
mv("ftilt", "Darwin_Gad_Tilt_F", [
    (4, J(body(-0.02, -8, -26, chest=(-10, -26, 0), look=(4, 0)), WIDE, {"fist.r": 1.0, "fist.l": 0.4}, arm_r=R(-0.17, 0.70, -0.36, pole=(-0.8, -0.4, -1), **tool((-0.8, 0.5, -0.1), (0.5, 0.8, 0))), arm_l=L(0.30, 0.46, 0.18)), "out"),
    (6, J(body(-0.01, 4, -8, chest=(-2, -10, 0), look=(6, 0)), arm_r=R(0.06, 0.88, -0.28, pole=(-0.5, -0.4, -1), **tool((-0.1, 1, 0), (1, 0.1, 0)))), "in"),
    (9, J(body(-0.09, 32, 24, chest=(14, 22, 0), look=(12, 0), fwd=0.04), STEP_R, arm_r=R(0.30, 0.47, -0.10, pole=(-0.4, 0.1, -1), **tool((1, 0.05, 0), (0.05, -1, 0))), arm_l=L(-0.10, 0.40, 0.36, pole=BACK_L)), "linear"),
    (12, J(body(-0.10, 38, 34, chest=(16, 30, 0), look=(14, 0), fwd=0.05), arm_r=R(0.24, 0.31, 0.02, pole=(-0.3, 0.3, -1), **tool((0.8, -0.45, 0.35), (-0.4, -0.9, 0.1)))), "out"),
    (18, {}), (27, J(body(-0.04, 16, 0, chest=(6, 0, 0), look=(4, 0)), STAND, arm_r=R(0.22, 0.26, -0.24, **tool((0.9, 0.3, 0), (0.3, -0.9, 0))), arm_l=GL), "inout")], smooth=False)
OUTR = R(0.24, 0.50, -0.36, pole=(-0.6, -0.5, -1), rel=1, **tool((0.8, 0.02, -0.6), (0.6, 0, 0.8)))
def _spin(yaw, up=-0.06, pitch=10, fwd=0.02): return {"hips": {"at": (fwd, up, 0), "rot": (pitch, yaw, 0)}}
PIV = {"leg.r": FR(-0.10, 0.045, -0.17, 0, rel=1), "leg.l": FL(0.06, 0.045, 0.17, 0, rel=1)}
mv("ftilt2", "Darwin_Gad_Tilt_F2", [
    (0, J(carried(STANCE), PIV, body(-0.07, 14, 24, chest=(6, 10, 0), head=(0, -20, 0)), {"fist.r": 1.0}, arm_r=R(0.22, 0.36, -0.22, rel=1, **tool((0.9, -0.2, -0.3), (0.2, -0.2, 1))), arm_l=L(0.10, 0.44, 0.32, rel=1))),
    (4, J(body(-0.09, 12, -66, chest=(4, -26, 0), head=(0, 60, 0)), arm_r=OUTR, arm_l=L(0.22, 0.46, 0.22, rel=1)), "out"),
    (6, J(_spin(-14), chest={"rot": (6, 4, 0)}, head={"rot": (0, 6, 0)}), "in"), (8, J(_spin(38), chest={"rot": (8, 18, 0)}, head={"rot": (0, -30, 0)}, arm_l=L(-0.20, 0.52, 0.42, rel=1)), "linear"),
    (11, _spin(118), "linear"), (15, J(_spin(210), chest={"rot": (6, 8, 0)}, head={"rot": (0, 0, 0)}), "linear"), (20, J(_spin(296), arm_r=R(0.22, 0.34, -0.30, rel=1, **tool((0.8, -0.3, -0.5), (0.5, 0, 0.8)))), "linear"),
    (26, J(_spin(344, -0.08, 20), chest={"rot": (8, 0, 0)}, head={"rot": (-10, 10, 0)}), "out"), (37, J(carried(STANCE), PIV, hips={"at": (0, -0.022, 0), "rot": (13, 350, 0)}), "inout")], smooth=False, recover=False)
def zap(k, roll): return J(body(-0.03 + 0.012 * k, -2, 0, roll, chest=(-4, 0, 0), head=(4, 0, -roll)), arm_r=R(0.02, 0.44 + 0.02 * k, -0.50, fing=(0.2, -0.5, -1), palm=(1, 0, 0), pole=(-1, 0, -0.4)), arm_l=L(0.02, 0.44 - 0.02 * k, 0.50, fing=(0.2, -0.5, 1), palm=(1, 0, 0), pole=(-1, 0, 0.4)))
mv("utilt", "Darwin_Gad_Tilt_U", [
    (4, J(body(-0.11, 22, chest=(12, 0, 0), look=(14, 0)), WIDE, {"fist.r": 0.05, "fist.l": 0.05}, EARS, brain(0.90)), "inout"),
    (8, J(zap(0, 0), OPEN, brain(1.08)), "in"), (10, zap(1, 4), "linear"), (12, zap(-1, -4), "linear"), (14, zap(1, 4), "linear"), (16, zap(-1, -4), "linear"), (18, zap(0, 0), "linear"),
    (20, J(body(0.02, -8, chest=(-8, 0, 0), look=(-6, 0)), brain(1.22), arm_r=R(0.0, 0.74, -0.46, palm=(0.2, 0.6, -0.7), fing=(0, 0.7, -0.7), pole=(-0.6, -0.8, -0.4)), arm_l=L(0.0, 0.74, 0.46, palm=(0.2, 0.6, 0.7), fing=(0, 0.7, 0.7), pole=(-0.6, -0.8, 0.4))), "in"),
    (24, {}), (29, J(body(-0.04, 12, chest=(5, 0, 0), look=(4, 0)), STAND, brain(1.0), arm_r=R(0.12, 0.40, -0.36), arm_l=L(0.14, 0.41, 0.36)), "inout")], smooth=False)
mv("dtilt", "Darwin_Gad_Tilt_D", [
    (4, J(body(-0.10, 26, -34, chest=(10, -26, 0), look=(14, 0)), STEP, {"fist.r": 0.5}, arm_r=R(-0.20, 0.20, -0.36, pole=(-1, 0.3, -0.5)), arm_l=L(0.28, 0.26, 0.22)), "out"),
    (7, J(body(-0.145, 48, 18, chest=(16, 20, 0), look=(16, 0), fwd=0.03), {"fist.r": -0.1}, arm_r=R(0.42, 0.115, -0.08, fing=(1, -0.12, 0.1), palm=(0.1, -1, 0), pole=(-0.4, 0.4, -1)), arm_l=L(-0.08, 0.26, 0.38, pole=BACK_L)), "in"),
    (10, J(body(-0.15, 50, 26, chest=(16, 26, 0), look=(8, 0), fwd=0.035), arm_r=R(0.40, 0.13, 0.03, fing=(1, 0.2, 0.4), palm=(0, -0.7, 0.7), pole=(-0.4, 0.4, -1))), "out"), (16, J(look := body(-0.12, 40, 14, chest=(10, 14, 0), look=(-6, 0)))),
    (22, J(body(-0.05, 16, 0, chest=(6, 0, 0), look=(2, 0)), STAND, {"fist.r": 0.8}, arm_r=R(0.22, 0.26, -0.27), arm_l=GL), "inout")], smooth=False)

# --- smashes -------------------------------------------------------------------------------------------------------------------------------------------
def both(rp, lp, t, f, pr=(-0.5, -0.3, -1), pl=(-0.3, -0.5, 1)): return {"arm.r": R(*rp, pole=pr, **tool(t, f)), "arm.l": L(*lp, pole=pl, **tool(t, f, "l"))}
mv("fsmash", "Darwin_Gad_Smash_F", [
    (7, J(body(-0.09, -6, -34, chest=(-8, -30, 0), look=(4, 0)), WIDE, FIST, both((-0.13, 0.56, -0.33), (0.06, 0.55, -0.08), (-0.85, 0.40, -0.15), (0.4, 0.85, 0))), "out"),
    (10, J(body(-0.105, -9, -38, chest=(-10, -32, 0), look=(4, 0)))), (13, J(body(0.05, 0, -12, chest=(-8, -14, 0), look=(8, 0)), both((0.02, 0.84, -0.24), (0.08, 0.74, 0.02), (-0.35, 0.95, 0), (0.95, 0.35, 0)), leg_r=FR(-0.08, 0.09, -0.15, 34), leg_l=FL(0.08, 0.10, 0.15, 10)), "in"),
    (15, J(body(0.02, 18, 6, chest=(6, 4, 0), look=(12, 0)), both((0.24, 0.72, -0.18), (0.16, 0.62, 0.04), (0.65, 0.75, 0), (0.75, -0.65, 0))), "linear"),
    (17, J(body(-0.12, 44, 18, chest=(18, 16, 0), look=(18, 0), fwd=0.03), STEP, both((0.33, 0.315, -0.10), (0.20, 0.29, 0.05), (1, 0.02, 0), (0.02, -1, 0), (-0.3, 0.4, -1), (-0.2, 0.3, 1))), "linear"),
    (19, J(body(-0.10, 40, 18, chest=(16, 16, 0), look=(14, 0), fwd=0.03), both((0.33, 0.36, -0.10), (0.20, 0.32, 0.05), (1, 0.10, 0), (0.1, -1, 0), (-0.3, 0.4, -1), (-0.2, 0.3, 1))), "out"),
    (22, J(body(-0.125, 45, 18, chest=(18, 16, 0), look=(18, 0), fwd=0.03), both((0.33, 0.315, -0.10), (0.20, 0.29, 0.05), (1, 0.02, 0), (0.02, -1, 0), (-0.3, 0.4, -1), (-0.2, 0.3, 1))), "in"),
    (36, {}), (50, J(body(-0.05, 18, 0, chest=(6, 0, 0), look=(4, 0)), STAND, both((0.22, 0.30, -0.22), (0.16, 0.30, 0.10), (0.8, 0.55, 0), (0.55, -0.8, 0))), "inout")], smooth=False)
WIDEUP = {"arm.r": R(-0.04, 0.60, -0.50, palm=(0.2, 0.3, -1), fing=(-0.2, 0.8, -0.6), pole=(-0.7, -0.8, -0.3)), "arm.l": L(-0.04, 0.60, 0.50, palm=(0.2, 0.3, 1), fing=(-0.2, 0.8, 0.6), pole=(-0.7, -0.8, 0.3))}
def geyser(up, roll, k): return J(body(up, -5, 0, roll, chest=(-8, 0, 0), look=(-4, 0)), brain(k))
mv("usmash", "Darwin_Gad_Smash_U", [
    (6, J(body(-0.10, 20, chest=(10, 0, 0), look=(12, 0)), WIDE, {"fist.r": 0.05, "fist.l": 0.05}, EARS, brain(0.92)), "inout"),
    (9, brain(0.88)), (13, J(body(-0.13, 26, chest=(12, 0, 0), look=(14, 0)), brain(0.80)), "inout"),
    (16, J(geyser(0.0, 0, 1.55), OPEN, WIDEUP), "in"), (18, geyser(-0.02, 3, 1.40), "linear"), (20, geyser(0.0, -3, 1.52), "linear"), (22, geyser(-0.02, 3, 1.38), "linear"), (24, geyser(-0.01, -2, 1.46), "linear"), (28, geyser(-0.03, 0, 1.25)),
    (36, J(body(-0.06, 14, 0, 10, chest=(6, 0, 0), look=(12, 8)), LOOSE, brain(0.94), arm_r=R(0.10, 0.30, -0.36), arm_l=L(0.12, 0.31, 0.36)), "inout"), (44, J(body(-0.05, 12, 0, -8, chest=(5, 0, 0), look=(8, -8)), brain(1.0)), "inout")], smooth=False)
POUND = J(body(-0.15, 50, chest=(20, 0, 0), look=(22, 0)), WIDE, FIST, arm_r=R(0.24, 0.105, -0.10, fing=(0.1, -1, 0.1), palm=(-1, 0, 0.1), pole=(-0.3, 0.4, -1)), arm_l=L(0.24, 0.105, 0.10, fing=(0.1, -1, -0.1), palm=(-1, 0, -0.1), pole=(-0.3, 0.4, 1)))
mv("dsmash", "Darwin_Gad_Smash_D", [
    (7, J(body(0.0, -10, chest=(-12, 0, 0), look=(-6, 0)), WIDE, FIST, arm_r=R(-0.02, 0.93, -0.25, pole=(-0.4, -0.3, -1)), arm_l=L(-0.02, 0.93, 0.25, pole=(-0.4, -0.3, 1))), "out"), (10, body(0.01, -12, chest=(-14, 0, 0), look=(-8, 0))),
    (12, J(body(0.09, -8, chest=(-10, 0, 0), look=(0, 0)), leg_r=FR(-0.04, 0.14, -0.15, 30), leg_l=FL(0.02, 0.14, 0.15, 24)), "out"), (15, POUND, "in"), (17, body(-0.13, 46, chest=(18, 0, 0), look=(18, 0)), "linear"), (20, POUND, "in"),
    (30, J(POUND, body(-0.14, 46, chest=(18, 0, 0), look=(4, 24)))), (36, J(POUND, body(-0.14, 46, chest=(18, 0, 0), look=(4, -24)))), (47, J(body(-0.05, 14, chest=(6, 0, 0), look=(4, 0)), STAND, arm_r=GR, arm_l=GL), "inout")], smooth=False)

# --- aerials -----------------------------------------------------------------------------------------------------------------------------------------------
HUGR = {"arm.r": R(0.20, 0.50, 0.04, fing=(0.2, 0.7, 0.7), palm=(-1, 0, 0.2), pole=(0.2, -0.6, -1)), "arm.l": L(0.24, 0.44, -0.02, fing=(0.2, 0.7, -0.7), palm=(-1, 0, -0.2), pole=(0.2, -0.6, 1))}
mv("nair", "Darwin_Gad_Air_N", [
    (5, J(body(0.03, 16, chest=(14, 0, 0), look=(8, 0)), TUCK, FIST, HUGR, brain(1.22)), "out"), (9, brain(1.08)), (14, J(body(0.03, 20, chest=(16, 0, 0), look=(10, 0)), brain(1.16))), (20, J(body(0.02, 26, chest=(20, 0, 0), look=(14, 0)), brain(0.90)), "inout"),
    (23, J(body(0.02, -14, chest=(-16, 0, 0), look=(-12, 0)), OPEN, brain(1.50), arm_r=R(-0.06, 0.74, -0.46, palm=(1, 0, 0), fing=(0, 0.7, -0.7), pole=(-1, -0.4, 0)), arm_l=L(-0.06, 0.74, 0.46, palm=(1, 0, 0), fing=(0, 0.7, 0.7), pole=(-1, -0.4, 0)), leg_r=FR(-0.06, 0.06, -0.23, 20), leg_l=FL(-0.02, 0.06, 0.23, 14)), "linear"),
    (27, brain(1.2)), (35, J(AIR, brain(1.0)), "inout")], air=True, smooth=False)
def carry(f, u, l, fi, p): return {"arm.r": R(f, u, -l, palm=(0.1, 0.25, 1), fing=fi, pole=(-0.2, p, -1)), "arm.l": L(f, u, l, palm=(0.1, 0.25, -1), fing=fi, pole=(-0.2, p, 1))}
mv("fair", "Darwin_Gad_Air_F", [
    (4, J(body(0, 8, chest=(4, 0, 0), look=(-6, 0)), TUCK, OPEN, carry(0.06, 0.72, 0.34, (0, 1, 0), -0.4)), "linear"),
    (8, J(body(0, -20, chest=(-16, 0, 0), look=(-4, 0)), KNEEL_BACK, carry(-0.10, 0.92, 0.27, (0.1, 1, 0), -0.3)), "out"), (9, {}),
    (11, J(body(0, -2, chest=(-4, 0, 0), look=(8, 0)), carry(0.13, 0.94, 0.26, (0.5, 0.8, 0), -0.3)), "in"),
    (14, J(body(0, 40, chest=(20, 0, 0), look=(24, 0)), carry(0.36, 0.45, 0.25, (1, -0.3, 0), 0.2), leg_r=FR(-0.22, 0.26, -0.12, 60), leg_l=FL(-0.18, 0.24, 0.12, 56)), "linear"),
    (16, J(body(0, 52, chest=(24, 0, 0), look=(30, 0)), carry(0.30, 0.20, 0.23, (0.6, -0.9, 0), 0.4)), "linear"), (21, J(body(0, 48, chest=(24, 0, 0), look=(26, 0)), carry(0.16, 0.14, 0.26, (0.2, -1, 0), 0.4)), "out"), (34, AIR, "inout")], air=True, smooth=False)
KICKB = J(body(0.02, 50, 12, chest=(6, 0, 0), look=(8, -10), fwd=-0.05), FIST, leg_r=FR(-0.40, 0.40, -0.09, 98), leg_l=FL(0.10, 0.22, 0.12, 20), arm_r=R(0.26, 0.42, -0.24), arm_l=L(0.36, 0.40, 0.16, **FW))
mv("bair", "Darwin_Gad_Air_B", [
    (5, J(body(0.0, 18, 14, chest=(10, 6, 0), look=(4, -20)), FIST, leg_r=FR(0.13, 0.27, -0.10, 30), leg_l=FL(0.02, 0.10, 0.12, 14), arm_r=R(0.02, 0.34, -0.34, pole=BACK_R), arm_l=L(0.10, 0.36, 0.33)), "out"),
    (9, KICKB, "in"), (12, J(KICKB, body(0.02, 56, 14, chest=(8, 0, 0), look=(10, -10), fwd=-0.03))), (17, J(KICKB, body(0.02, 50, 10, chest=(6, 0, 0), look=(8, -8), fwd=0.0), leg_r=FR(-0.34, 0.36, -0.09, 90)), "out"), (28, AIR, "inout")], air=True, smooth=False)
def hover(roll, sw): return J(body(0.0, 0, roll * 1.5, roll, chest=(0, 0, 0), head=(0, 0, -roll)), arm_r=R(0.10 + sw * 0.03, 0.46, -0.42, pole=(-0.6, -0.6, -1)), arm_l=L(0.10 - sw * 0.03, 0.46, 0.42, pole=(-0.6, -0.6, 1)), leg_r=FR(sw * 0.09, 0.05, -0.12, 20), leg_l=FL(-sw * 0.09, 0.05, 0.12, 20))
mv("uair", "Darwin_Gad_Air_U", [
    (4, J(body(-0.02, 14, chest=(8, 0, 0), look=(6, 0)), TUCK, OPEN, EARS), "linear"), (7, hover(0, 1), "in"), (11, hover(9, -1), "linear"), (15, hover(-9, 1), "linear"), (19, hover(9, -1), "linear"), (22, hover(-4, 0.4), "linear"),
    (24, J(body(0.03, -4, chest=(-6, 0, 0), look=(0, 0)), FIST, arm_r=R(-0.02, 0.30, -0.44, pole=(-1, 0.2, -0.4)), arm_l=L(-0.02, 0.30, 0.44, pole=(-1, 0.2, 0.4)), leg_r=FR(-0.03, 0.02, -0.11, 40), leg_l=FL(0.0, 0.02, 0.11, 40)), "in"), (28, {}), (37, AIR, "inout")], air=True, smooth=False)
def ride(up, pitch, lk, roll=0): return J(body(up, pitch, 0, roll, chest=(8, 0, 0), look=(lk, 0), fwd=-0.07), FIST, arm_r=R(0.10, 0.50, -0.09, fing=(0.6, -1, 0.1), palm=(-0.6, -0.4, 0.6), pole=(-0.3, 0, -1)), arm_l=L(0.10, 0.50, 0.09, fing=(0.6, -1, -0.1), palm=(-0.6, -0.4, -0.6), pole=(-0.3, 0, 1)), leg_r=FR(0.13, 0.315, -0.20, 0, pole=(0.7, 0.4, -0.9)), leg_l=FL(0.13, 0.315, 0.20, 0, pole=(0.7, 0.4, 0.9)))
mv("dair", "Darwin_Gad_Air_D", [
    (5, J(body(0.10, -6, chest=(-6, 0, 0), look=(24, 0)), OPEN, arm_r=R(0.04, 0.80, -0.36), arm_l=L(0.04, 0.80, 0.36), leg_r=FR(0.13, 0.33, -0.18, 10), leg_l=FL(0.13, 0.33, 0.18, 10)), "out"), (10, ride(0.17, 10, 16), "inout"),
    (14, ride(0.115, 34, 34), "in"), (20, ride(0.125, 30, 30, 4)), (28, ride(0.12, 32, 32, -4)), (36, ride(0.125, 30, 30, 4)), (46, ride(0.12, 26, 24)), (59, ride(0.13, 16, 10), "inout")], air=True, smooth=False)
mv("weightLand", "Darwin_Gad_Weight_Land", [
    (0, ride(0.085, 40, 30)), (2, ride(0.06, 44, 30), "out"), (6, ride(0.15, 14, 4), "out"), (10, ride(0.12, 24, 8), "in"), (14, ride(0.125, 20, 2)),
    (19, J(body(0.17, 6, chest=(-4, 0, 0), look=(6, 0)), arm_r=R(0.02, 0.62, -0.44, pole=(-0.6, -0.6, -0.4)), arm_l=L(0.03, 0.63, 0.44, pole=(-0.6, -0.6, 0.4)), leg_r=FR(0.06, 0.26, -0.15, 16), leg_l=FL(0.05, 0.26, 0.15, 16)), "out"), (24, SQUASH, "in")], from_stance=False, smooth=False)

# --- grabs: the hand that does it is made of thought --------------------------------------------------------------------------------------------------------
TEMPLE_L = {"arm.l": L(0.055, 0.665, 0.265, fing=(-0.1, 0.75, -0.6), palm=(0.1, -0.5, -0.8), pole=(-0.2, -0.6, 1))}
def psy(name, clip, pre, f, lean, legs, first=None):
    keys = [] if first is None else [(0, first)]
    keys += [(pre, J(body(-0.05, 2 if first is None else 20, -20, chest=(-2, -20, 0), look=(4, 0)), WIDE if first is None else STEP, {"fist.r": 0.3, "fist.l": 0.0}, TEMPLE_L, brain(0.92), arm_r=R(-0.02, 0.46, -0.36, pole=(-1, -0.3, -0.5))), "out"),
             (f, J(body(-0.07, lean, 16, chest=(6, 18, 0), look=(4, 0), fwd=0.03), legs, {"fist.r": -0.12}, brain(1.34), arm_r=R(0.42, 0.53, -0.08, fing=(0.35, 1, 0), palm=(1, -0.35, 0), pole=(-0.3, -0.6, -1))), "in"),
             (f + 2, J({"fist.r": 0.55}, brain(1.22))), (f + 8, J(body(-0.06, lean - 10, -8, chest=(2, -8, 0), look=(4, 0)), {"fist.r": 0.95}, brain(1.10), arm_r=R(0.22, 0.45, -0.22, fing=(0.8, 0.6, 0), palm=(0.2, 0, 1), pole=(-0.5, -0.5, -1))), "inout"),
             (f + 18, J(body(-0.03, 10, -6, chest=(4, 0, 0), look=(3, 0)), STAND, LOOSE, brain(1.0), arm_r=GR, arm_l=GL), "inout")]
    mv(name, clip, keys)
psy("grab", "Darwin_Gad_Grab", 4, 8, 18, STEP)
psy("dashGrab", "Darwin_Gad_Grab_Dash", 5, 10, 28, STEP, RUNPOSE)
psy("pivotGrab", "Darwin_Gad_Grab_Pivot", 4, 8, 22, WIDE, J(RUNPOSE, FEET))

# --- throws ----------------------------------------------------------------------------------------------------------------------------------------------------
UPTOSS = {"arm.r": R(0.20, 0.86, -0.22, fing=(0.3, 1, 0), palm=(0.3, 1, 0), pole=(0, -0.4, -1)), "arm.l": L(0.20, 0.86, 0.22, fing=(0.3, 1, 0), palm=(0.3, 1, 0), pole=(0, -0.4, 1))}
CRINGE = J(body(-0.12, 12, -34, 0, chest=(10, -10, 0), look=(14, -50)), WIDE, {"fist.r": 0.05, "fist.l": 0.05}, EARS)
mv("fthrow", "Darwin_Gad_Throw_F", [
    (0, HOLD), (5, J(body(-0.11, 24, chest=(8, 0, 0), look=(4, 0)), WIDE, HUG, {"fist.r": 0.4, "fist.l": 0.4}), "out"), (9, J(body(0.02, -8, chest=(-8, 0, 0), look=(-20, 0)), OPEN, UPTOSS), "in"),
    (14, J(body(-0.03, 6, -6, chest=(2, 0, 0), look=(0, 0)), POINT, arm_r=R(0.30, 0.52, -0.22, **FW), arm_l=L(0.10, 0.36, 0.34)), "inout"), (18, {}), (23, J(CRINGE, NOPOINT), "out"), (32, J(CRINGE, body(-0.14, 16, -38, 0, chest=(12, -10, 0), look=(18, -56)))),
    (34, J(CRINGE, body(-0.05, -8, -30, 0, chest=(-8, -8, 0), look=(-4, -30))), "in"), (39, J(CRINGE, body(-0.09, 8, -24, chest=(4, -8, 0), look=(2, -20))), "out"),
    (46, J(body(-0.02, 2, 6, chest=(-4, 6, 0), look=(-8, 0)), FIST, arm_r=R(0.16, 0.74, -0.26, pole=(0.2, -0.6, -1), **UPP), arm_l=L(0.08, 0.36, 0.34)), "in"), (50, {})], from_stance=False, smooth=False)
mv("bthrow", "Darwin_Gad_Throw_B", [
    (0, HOLD), (6, J(body(-0.03, 4, -10, chest=(-2, -8, 0), look=(6, 0)), {"fist.r": 0.4}, arm_r=R(0.12, 0.62, -0.34, fing=(0.2, 1, 0.1), palm=(0.6, 0, 0.8), pole=(-0.4, -0.7, -1))), "out"),
    (9, J({"fist.r": 0.9}, arm_r=R(0.16, 0.60, -0.32, fing=(0.3, 1, 0.1), palm=(0.6, 0, 0.8), pole=(-0.4, -0.7, -1))), "in"), (12, J({"fist.l": -0.12}, arm_l=L(0.30, 0.54, 0.16, palm=(1, 0, 0), fing=(0, 1, 0.3), pole=(-0.2, -0.5, 1))), "in"),
    (18, J(body(-0.06, 22, 4, chest=(8, 0, 0), look=(34, 0)), OPEN, arm_r=R(0.22, 0.62, -0.26, palm=(1, 0, 0), fing=(0, 1, -0.3), pole=(-0.4, -0.6, -1)))), (21, J(arm_r=R(0.22, 0.62, -0.30, palm=(1, 0, 0), fing=(0, 1, -0.7), pole=(-0.4, -0.6, -1)))),
    (27, J(body(-0.03, 0, -30, chest=(-4, -34, 0), look=(-6, -72)), WIDE, {"fist.r": 0.95, "fist.l": 0.8}, arm_r=R(-0.26, 0.58, -0.36, fing=(-1, 0.4, -0.2), palm=(0, 1, 0.2), pole=(-0.2, -1, -0.6)), arm_l=L(0.14, 0.36, 0.30)), "inout"),
    (30, J(body(-0.02, -6, -34, chest=(-8, -36, 0), look=(-10, -76)), arm_r=R(-0.32, 0.62, -0.32, fing=(-1, 0.4, -0.2), palm=(0, 1, 0.2), pole=(-0.2, -1, -0.6))), "in"), (39, {})], from_stance=False, smooth=False)
PRESS = {"arm.r": R(0.34, 0.50, -0.15, palm=(1, 0, 0), fing=(0, 1, 0), pole=(-0.2, -0.5, -1)), "arm.l": L(0.34, 0.50, 0.15, palm=(1, 0, 0), fing=(0, 1, 0), pole=(-0.2, -0.5, 1))}
VISOR = J(body(-0.03, -10, chest=(-10, 0, 0), look=(-34, 0)), {"fist.r": 0.0, "fist.l": 0.8}, arm_r=R(0.17, 0.71, -0.24, fing=(-0.1, 0.3, 1), palm=(0.1, -1, 0.2), pole=(0.1, -0.7, -1)), arm_l=L(0.02, 0.32, 0.36, pole=(-0.6, 0, 1)))
mv("uthrow", "Darwin_Gad_Throw_U", [
    (0, HOLD), (5, J(body(-0.03, -4, chest=(-6, 0, 0), look=(0, 0)), HUG, {"fist.r": 0.4, "fist.l": 0.4}), "out"), (10, J(body(-0.07, 24, chest=(8, 0, 0), look=(4, 0)), STEP, OPEN, PRESS), "in"),
    (14, J(PRESS, body(-0.04, 12, chest=(2, 0, 0), look=(2, 0)))), (16, J(PRESS, body(-0.07, 24, chest=(8, 0, 0), look=(4, 0))), "in"), (22, J(body(-0.13, 22, -24, chest=(12, -10, 0), look=(12, 10)), WIDE, EARS, {"fist.r": 0.05, "fist.l": 0.05}), "out"), (27, body(-0.15, 26, -26, chest=(14, -10, 0), look=(14, 10))),
    (34, J(VISOR, STAND), "inout"), (42, J(VISOR, body(-0.02, -13, chest=(-12, 0, 0), look=(-42, 0)))), (44, body(-0.05, -8, chest=(-8, 0, 0), look=(-36, 0)), "in"),
    (50, J(body(0.0, -4, chest=(-6, 0, 0), look=(-16, 0)), FIST, arm_r=R(0.10, 0.90, -0.28, pole=(0, -0.5, -1), **UPP), arm_l=L(0.10, 0.90, 0.28, pole=(0, -0.5, 1), **UPP)), "in")], from_stance=False, smooth=False)
def cackle(k): return J(body(-0.03 + 0.018 * k, -6 - 4 * k, 0, chest=(-6 - 4 * k, 0, 0), look=(-10 - 6 * k, 0)), arm_l=L(0.20, 0.40 + 0.03 * k, 0.16, fing=(0.4, 0.2, -1), palm=(-1, 0, 0), pole=(-0.2, -0.6, 1)))
mv("dthrow", "Darwin_Gad_Throw_D", [
    (0, HOLD), (5, J(body(0.0, -2, chest=(-4, 0, 0), look=(4, 0)), HUG, {"fist.r": 0.4, "fist.l": 0.4}, arm_r=R(0.30, 0.68, -0.18), arm_l=L(0.30, 0.68, 0.18)), "out"), (9, J(body(-0.10, 32, chest=(12, 0, 0), look=(10, 0)), STEP, OPEN, arm_r=R(0.36, 0.42, -0.18, **FW), arm_l=L(0.36, 0.42, 0.18, **FW)), "in"),
    (14, J(body(-0.03, 8, -12, chest=(0, -8, 0), look=(2, 0)), STAND, {"fist.r": 1.0, "fist.l": 0.5}, arm_r=R(0.27, 0.56, -0.28, fing=(1, -0.2, 0), palm=(0, 0, 1), pole=(-0.4, -0.5, -1)), arm_l=L(0.16, 0.40, 0.30)), "inout"),
    (17, J(body(-0.08, 26, -4, chest=(10, 0, 0), look=(8, 0)), arm_r=R(0.13, 0.36, -0.29, fing=(1, -0.3, 0), palm=(0, 0, 1), pole=(-0.8, 0, -1))), "in"), (20, cackle(1), "out"), (23, cackle(-1), "linear"), (26, cackle(1), "linear"), (29, cackle(-1), "linear"), (32, cackle(1), "linear"),
    (36, J(body(-0.02, -8, chest=(-8, 0, 0), look=(-20, 0)), OPEN, arm_r=R(0.18, 0.78, -0.32, palm=(0.3, 1, 0), fing=(0.6, 0.8, 0), pole=(0, -0.5, -1)), arm_l=L(0.18, 0.78, 0.32, palm=(0.3, 1, 0), fing=(0.6, 0.8, 0), pole=(0, -0.5, 1))), "in"), (39, {})], from_stance=False, smooth=False)
finish(MOVES, STANCE, AIR)
