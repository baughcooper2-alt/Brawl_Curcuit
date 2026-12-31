# Darwin's new moveset for animate.py, on the Meshy model (docs/darwin-moveset.md): the moves that have no Meshy clip
# (his jab string, dash attack, tilts, down smash and aerials), his fight-stance idle and the air pose his aerials start
# from. The Meshy clips themselves (forward and up smash, the specials) come in through tools/rigfix/meshy_swap.py.
#
# Bake (from tools/anim; the input is the live darwin.glb, whose clips animate.py drops), then copy the clips in:
#   blender -b --python animate.py -- <darwin.glb> darwin_meshy_anim.glb darwin_meshy.py darwin_meshy_report.json [sheets]
#   python apply.py darwin_meshy.py darwin_meshy_report.json <characters/darwin.json> <models.json>
#   python ../rigfix/add_clips.py <darwin.glb> darwin_meshy_anim.glb <out.glb> <clips...>, then the fists (meshy_fists.py)
#
# Poses are in metres in his own frame (f forward, u up, l toward his left; his right is -l). The Meshy body is 1.9 tall
# (brain included): hips at u 0.733, shoulders (upper arm heads) at f -0.08, u 1.27, l +-0.305, arms 0.77 long, legs 0.63,
# ankles at u 0.13, l +-0.20. No neck to speak of: the shoulders are at his mouth, so a guard at chest height (u 0.9) reads
# as fists up and one any higher hides his face. A gorilla brawler: low, chest forward, heavy fists up in front. The hands
# bake open; tools/rigfix/meshy_fists.py closes them afterwards.
import math
from loco import gait, TAU

HEIGHT = 26.4
DESIGN_HEIGHT = 24        # (box radii below are game units at his size)
RIGID_BELOW = 0           # (the Meshy mesh is one smooth skin: no loose pieces to pin)
BONE_LENGTH_FROM_CHILD = True  # (the Meshy GLB keeps no bone tails)
FLOOR_SKIP = ("thumb", "index", "middle", "ring", "pinky")  # (the hands bake open; meshy_fists.py closes them after)
BAD_EDGES = 6000               # (the Meshy clips themselves tear over 5100 edges by animate.py's measure: fur strands)
SMOOTH = {"freq": 0.6, "damp": 0.6, "lead": 2}
EXAGGERATE = {"rot": 1.25, "at": 1.0, "reach": 1.0, "end": 1.0}

P = "plant"
FEET = {"leg.l": P, "leg.r": P}
EL_R, EL_L = (-0.3, -1, -0.6), (-0.3, -1, 0.6)        # elbows down, out and a little back
KNEE_R, KNEE_L = (1, -0.2, -0.3), (1, -0.2, 0.3)


def R(f, u, l, hand=(0, 0, 0), pole=EL_R, rel=0):
    return {"to": (f, u, l), "pole": pole, "hand": hand, "rel": rel}


def L(f, u, l, hand=(0, 0, 0), pole=EL_L, rel=0):
    return {"to": (f, u, l), "pole": pole, "hand": hand, "rel": rel}


# The collarbone takes this share of every arm swing (animate.py's shrug), so a raised or crossed arm is two smaller turns
# and the deltoid keeps its bulk instead of pinching thin.
SHRUG = 0.4
# the furthest his elbows and knees fold: thick arms and legs squash into themselves past this
FOLD_MAX = {"arm": 140, "leg": 150}


def box(hit, start, end, r, dmg, angle, bkb, kbg, **kw):
    b = {"hit": hit, "start": start, "end": end, "r": r, "dmg": dmg, "angle": angle, "bkb": bkb, "kbg": kbg}
    b.update(kw)
    return b


# --- the stance ------------------------------------------------------------------------------------------------------------
GUARD_R = R(0.42, 0.90, -0.22)
GUARD_L = L(0.48, 0.98, 0.20)
STANCE = dict(FEET, hips={"at": (0, -0.08, 0), "rot": (12, 6, 0)}, chest={"rot": (10, 0, 0)}, head={"rot": (-16, 0, 0)},
              **{"arm.r": GUARD_R, "arm.l": GUARD_L})
BREATH = dict(FEET, hips={"at": (0, -0.095, 0), "rot": (13, 6, 0)}, chest={"rot": (13, 0, 0)}, head={"rot": (-18, 0, 0)},
              **{"arm.r": R(0.41, 0.87, -0.23), "arm.l": L(0.47, 0.95, 0.21)})
# airborne: knees drawn up a little, fists up
AIRPOSE = {"hips": {"rot": (8, 0, 0)}, "chest": {"rot": (6, 0, 0)}, "head": {"rot": (-10, 0, 0)},
           "arm.r": R(0.38, 0.95, -0.24), "arm.l": L(0.44, 1.00, 0.22),
           "leg.r": {"to": (0.10, 0.36, -0.20), "pole": KNEE_R, "foot": (20, 0, 0)},
           "leg.l": {"to": (0.02, 0.42, 0.20), "pole": KNEE_L, "foot": (20, 0, 0)}}
AIRPOSE2 = dict(AIRPOSE, **{"leg.r": {"to": (0.06, 0.40, -0.20), "pole": KNEE_R, "foot": (20, 0, 0)},
                             "leg.l": {"to": (0.06, 0.38, 0.20), "pole": KNEE_L, "foot": (20, 0, 0)},
                             "arm.r": R(0.37, 0.92, -0.25), "arm.l": L(0.44, 0.97, 0.23)})
TUCK_LEGS = {"leg.r": {"to": (0.22, 0.62, -0.14), "pole": KNEE_R, "foot": (40, 0, 0)},
             "leg.l": {"to": (0.20, 0.64, 0.14), "pole": KNEE_L, "foot": (40, 0, 0)}}

MOVES = [
    {"move": "idle", "state": ["idle"], "clip": "Darwin_IdleFight", "frames": 91, "loop": True,
     "keys": [(0, STANCE), (45, BREATH), (90, STANCE)]},
    {"move": "air", "state": ["air"], "clip": "Darwin_AirFight", "frames": 49, "loop": True, "air": True,
     "keys": [(0, AIRPOSE), (24, AIRPOSE2), (48, AIRPOSE)]},

    # Every attack reads from across the stage: a big wind-up the opposite way, the strike at full reach with the whole
    # body twisted into it (and the lead foot stepped in on the punches), the strike pose held a few frames, then back.
    # --- Jab, Calculated Strikes: quick backhand, low gut punch, short uppercut ------------------------------------------
    {"move": "jab1", "clip": "Darwin_Jab1M", "frames": 20,
     "keys": [
         (2, {"hips": {"rot": (12, -10, 0)}, "chest": {"rot": (10, -30, 0)}, "head": {"rot": (-18, 10, 0)},
              "arm.l": L(0.30, 1.14, -0.24, (0, 0, 40), pole=(0, -1, 1))}, "out"),
         (5, {"hips": {"rot": (14, 16, 0)}, "chest": {"rot": (10, 26, 0)}, "head": {"rot": (-16, -8, 0)},
              "arm.l": L(0.90, 1.18, 0.34, (0, 0, -50))}, "in"),
         (11, {"arm.l": L(0.86, 1.17, 0.34, (0, 0, -50))}),
     ],
     "hits": [{"frame": 5, "bone": "hand.l"}, {"frame": 5, "bone": "lowerarm.l", "t": 0.5}],
     "data": {"kind": "ground", "total": 20, "next": "jab2", "window": [6, 18],
              "boxes": [box(0, 5, 6, 5.0, 2.5, 361, 20, 25), box(1, 5, 6, 4.2, 2.5, 361, 20, 25)]}},
    {"move": "jab2", "clip": "Darwin_Jab2M", "frames": 22, "smooth": False,
     "keys": [
         (2, {"hips": {"at": (0, -0.16, 0), "rot": (18, 26, 0)}, "chest": {"rot": (14, 28, 0)}, "head": {"rot": (-24, -10, 0)},
              "arm.r": R(0.10, 0.90, -0.34, pole=(-1, 0, -0.2)), "arm.l": L(0.48, 0.98, 0.24, pole=(0, -1, 0.4)), "leg.l": {"off": (0.07, 0.07, 0)}}, "inout"),
         (6, {"hips": {"at": (0, -0.24, 0), "rot": (26, -22, 0)}, "chest": {"rot": (28, -34, 0)}, "head": {"rot": (-34, 10, 0)},
              "arm.r": R(0.98, 0.78, -0.04, (-20, 0, 0), pole=(0, -1, -0.5)), "arm.l": L(0.46, 1.00, 0.30, pole=(0, -1, 0.4)), "leg.l": {"off": (0.16, 0.0, 0)}}, "linear"),
         (12, {"arm.r": R(0.94, 0.78, -0.05, (-20, 0, 0), pole=(0, -1, -0.5))}),
         (18, {"leg.l": P}),
     ],
     "hits": [{"frame": 6, "bone": "hand.r"}, {"frame": 6, "bone": "lowerarm.r", "t": 0.5}],
     "data": {"kind": "ground", "total": 22, "next": "jab3", "window": [7, 20],
              "boxes": [box(0, 6, 7, 5.0, 2.5, 361, 20, 25), box(1, 6, 7, 4.2, 2.5, 361, 20, 25)]}},
    {"move": "jab3", "clip": "Darwin_Jab3M", "frames": 36,
     "keys": [
         (4, {"hips": {"at": (0, -0.30, 0), "rot": (28, 26, 0)}, "chest": {"rot": (26, 28, 0)}, "head": {"rot": (-34, 0, 0)},
              "arm.l": L(0.20, 0.50, 0.24, (-40, 0, 0))}, "out"),
         (9, {"hips": {"at": (0, 0.03, 0), "rot": (-10, -18, 0)}, "chest": {"rot": (-18, -30, 0)}, "head": {"rot": (-40, 0, 0)},
              "arm.l": L(0.52, 1.90, 0.04, (-80, 0, 0), pole=(0, -1, 1)), "arm.r": R(0.20, 0.96, -0.40)}, "in"),
         (19, {"arm.l": L(0.46, 1.92, 0.04, (-80, 0, 0), pole=(0, -1, 1))}),
     ],
     "hits": [{"frame": 9, "bone": "hand.l"}, {"frame": 9, "bone": "lowerarm.l", "t": 0.5}],
     "data": {"kind": "ground", "total": 36,
              "boxes": [box(0, 9, 11, 5.6, 5, 45, 60, 90), box(1, 9, 11, 4.4, 4, 45, 60, 90)]}},

    # --- Dash attack, Knuckle-Slide: low, shoulder first, the head kept down ------------------------------------------------
    {"move": "dashAttack", "clip": "Darwin_DashAttackM", "frames": 40,
     "keys": [
         (4, {"hips": {"at": (0, -0.20, 0), "rot": (34, 44, 0)}, "chest": {"rot": (24, 30, 0)}, "head": {"rot": (-14, -20, 0)},
              "arm.l": L(0.40, 0.84, 0.30), "arm.r": R(-0.24, 0.84, -0.40)}, "out"),
         (8, {"hips": {"at": (0, -0.24, 0), "rot": (42, 56, 0)}, "chest": {"rot": (32, 34, 0)}, "head": {"rot": (-10, -30, 0)},
              "arm.l": L(0.46, 0.62, 0.40), "arm.r": R(-0.34, 0.80, -0.36),
              "leg.r": {"to": (-0.40, 0.30, -0.22), "pole": KNEE_R, "foot": (0, 0, 0)},
              "leg.l": {"to": (0.34, 0.13, 0.22), "pole": KNEE_L, "foot": (0, 0, 0)}}, "in"),
         (22, {"hips": {"at": (0, -0.23, 0), "rot": (41, 54, 0)}}),
         (30, {"hips": {"at": (0, -0.12, 0), "rot": (20, 15, 0)}, "chest": {"rot": (12, 0, 0)}, "head": {"rot": (-16, 0, 0)},
               "leg.r": P, "leg.l": P}, "out"),
     ],
     "hits": [{"frame": 8, "bone": "upperarm.l"}, {"frame": 8, "bone": "chest", "t": 0.6}],
     "data": {"kind": "ground", "total": 40, "slide": True, "traction": 0.45,
              "boxes": [box(0, 8, 12, 6.0, 9, 70, 70, 50), box(1, 8, 12, 5.4, 9, 70, 70, 50),
                        box(0, 13, 22, 5.0, 6, 65, 60, 45), box(1, 13, 22, 4.6, 6, 65, 60, 45)]}},

    # --- Tilts ---------------------------------------------------------------------------------------------------------------
    {"move": "ftilt", "clip": "Darwin_FTiltM", "frames": 30, "smooth": False,
     "keys": [
         (4, {"hips": {"rot": (14, 34, 0)}, "chest": {"rot": (10, 42, 0)}, "head": {"rot": (-18, -14, 0)},
              "arm.r": R(0.10, 1.14, -0.56, pole=(-1, 0.3, 0)), "arm.l": L(0.48, 0.98, 0.22, pole=(0, -1, 0.4)), "leg.l": {"off": (0.07, 0.07, 0)}}, "inout"),
         (8, {"hips": {"rot": (18, -24, 0)}, "chest": {"rot": (16, -44, 0)}, "head": {"rot": (-20, 14, 0)},
              "arm.r": R(0.86, 1.14, 0.12, (0, 0, -40), pole=(0, 0.5, -1)), "arm.l": L(0.42, 0.98, 0.30, pole=(0, -1, 0.4)),
              "leg.l": {"off": (0.16, 0.0, 0)}}, "linear"),
         (15, {"arm.r": R(0.82, 1.14, 0.10, (0, 0, -40), pole=(0, 0.5, -1))}),
         (24, {"hips": {"rot": (12, 6, 0)}, "chest": {"rot": (10, 0, 0)}, "head": {"rot": (-16, 0, 0)}, "arm.r": GUARD_R,
               "arm.l": GUARD_L, "leg.l": P}, "out"),
     ],
     "hits": [{"frame": 8, "bone": "hand.r"}, {"frame": 8, "bone": "lowerarm.r", "t": 0.5}],
     "data": {"kind": "ground", "total": 30,
              "boxes": [box(0, 8, 10, 5.6, 9, 361, 35, 85), box(1, 8, 10, 4.6, 8, 361, 35, 85)]}},
    {"move": "utilt", "clip": "Darwin_UTiltM", "frames": 32,
     "keys": [
         (4, {"hips": {"at": (0, -0.24, 0), "rot": (26, 10, 0)}, "chest": {"rot": (20, 14, 0)}, "head": {"rot": (-28, 0, 0)},
              "arm.r": R(0.36, 0.46, -0.24)}, "out"),
         (8, {"hips": {"at": (0, -0.04, 0), "rot": (4, -6, 0)}, "arm.r": R(0.50, 1.55, -0.16, (-60, 0, 0))}, "in"),
         (11, {"hips": {"at": (0, 0.02, 0), "rot": (-10, -8, 0)}, "chest": {"rot": (-16, -10, 0)}, "head": {"rot": (-44, 0, 0)},
               "arm.r": R(0.12, 2.00, -0.12, (-80, 0, 0))}, "linear"),
         (14, {"hips": {"rot": (-14, -8, 0)}, "arm.r": R(-0.30, 1.90, -0.12, (-80, 0, 0))}, "out"),
         (19, {"arm.r": R(-0.32, 1.86, -0.14, (-80, 0, 0))}),
         (26, {"hips": {"at": (0, -0.08, 0), "rot": (12, 6, 0)}, "chest": {"rot": (10, 0, 0)}, "head": {"rot": (-16, 0, 0)},
               "arm.r": GUARD_R}, "out"),
     ],
     "hits": [{"frame": 8, "bone": "hand.r"}, {"frame": 11, "bone": "hand.r"}, {"frame": 14, "bone": "hand.r"}],
     "data": {"kind": "ground", "total": 32,
              "boxes": [box(0, 8, 10, 5.4, 7, 100, 40, 105), box(1, 11, 13, 6.4, 8, 90, 40, 110), box(2, 14, 15, 5.8, 7, 80, 40, 100)]}},
    {"move": "dtilt", "clip": "Darwin_DTiltM", "frames": 26, "smooth": False,
     "keys": [
         (3, {"hips": {"at": (0, -0.28, 0), "rot": (32, 22, 0)}, "chest": {"rot": (18, 20, 0)}, "head": {"rot": (-30, 0, 0)},
              "arm.r": R(0.10, 0.46, -0.46, pole=(0, 0.3, -1)), "arm.l": L(0.46, 0.92, 0.24, pole=(0, -1, 0.4))}, "inout"),
         (6, {"hips": {"at": (0, -0.32, 0), "rot": (42, -12, 0)}, "chest": {"rot": (28, -20, 0)}, "head": {"rot": (-40, 0, 0)},
              "arm.r": R(1.00, 0.12, -0.06, (0, 0, -80), pole=(0, 0.3, -1)), "arm.l": L(0.54, 0.72, 0.32, pole=(0, -1, 0.4)), "leg.l": {"off": (0.12, 0.0, 0)}}, "linear"),
         (13, {"arm.r": R(0.94, 0.12, 0.04, (0, 0, -80), pole=(0, 0.3, -1))}),
         (20, {"hips": {"at": (0, -0.10, 0), "rot": (14, 6, 0)}, "chest": {"rot": (10, 0, 0)}, "head": {"rot": (-16, 0, 0)},
               "arm.r": GUARD_R, "arm.l": GUARD_L, "leg.l": P}, "out"),
     ],
     "hits": [{"frame": 6, "bone": "hand.r"}, {"frame": 6, "bone": "lowerarm.r", "t": 0.5}],
     "data": {"kind": "ground", "total": 26,
              "boxes": [box(0, 6, 8, 5.0, 7, 80, 50, 30, trip=True), box(1, 6, 8, 4.4, 6, 80, 50, 30, trip=True)]}},

    # --- Down smash, Tectonic Clap: both fists high in front of the brain, then into the floor, one each side -------------------------
    {"move": "dsmash", "clip": "Darwin_DSmashM", "frames": 56,
     "keys": [
         (6, {"hips": {"at": (0, 0.02, 0), "rot": (-4, 0, 0)}, "chest": {"rot": (-8, 0, 0)}, "head": {"rot": (-18, 0, 0)},
              "arm.r": R(0.32, 1.86, -0.26, (-50, 0, 0)), "arm.l": L(0.26, 1.88, 0.26, (-50, 0, 0))}, "out"),
         (10, {}),
         (15, {"hips": {"at": (0, -0.40, 0), "rot": (24, 0, 0)}, "chest": {"rot": (16, 0, 0)}, "head": {"rot": (-30, 0, 0)},
               "arm.r": R(0.66, 0.38, -0.22, (60, 0, 0), pole=(0, 0.2, -1)), "arm.l": L(-0.40, 0.36, 0.40, (60, 0, 0), pole=(0.3, 0.2, 1))}, "in"),
         (26, {"hips": {"at": (0, -0.38, 0), "rot": (22, 0, 0)}}),
         (42, {"hips": {"at": (0, -0.08, 0), "rot": (12, 6, 0)}, "chest": {"rot": (10, 0, 0)}, "head": {"rot": (-16, 0, 0)},
               "arm.r": GUARD_R, "arm.l": GUARD_L}, "out"),
     ],
     "hits": [{"frame": 15, "bone": "hand.r"}, {"frame": 15, "bone": "hand.l"}],
     "data": {"kind": "ground", "total": 56, "charge": {"frame": 10, "max": 60},
              "boxes": [box(0, 15, 17, 7.2, 15, 80, 40, 90), box(1, 15, 17, 7.2, 15, 80, 40, 90),
                        box(0, 18, 20, 9.0, 10, 85, 35, 80), box(1, 18, 20, 9.0, 10, 85, 35, 80)]}},

    # --- Aerials -----------------------------------------------------------------------------------------------------------
    # Gyro Guard: curled into a ball, forearms crossed in front of the face and brain, knees to the chest
    {"move": "nair", "clip": "Darwin_NAirM", "frames": 36, "air": True,
     "keys": [
         (5, dict(TUCK_LEGS, hips={"rot": (34, 0, 0)}, chest={"rot": (30, 0, 0)}, head={"rot": (20, 0, 0)},
                  **{"arm.r": R(0.40, 1.22, 0.06, (-30, 0, 0), pole=(0.3, -1, -0.4), rel=1), "arm.l": L(0.44, 1.28, -0.06, (-30, 0, 0), pole=(0.3, -1, 0.4), rel=1)}), "in"),
         (20, dict(TUCK_LEGS, hips={"rot": (36, 0, 0)})),
         (28, dict(AIRPOSE), "out"),
     ],
     "hits": [{"frame": 5, "bone": "chest", "t": 0.3}, {"frame": 5, "bone": "hips"}],
     "data": {"kind": "air", "total": 36, "landingLag": 8, "autoCancel": [1, 28],
              "boxes": [box(0, 5, 8, 11.0, 9, 361, 40, 85), box(0, 9, 20, 9.0, 6, 361, 30, 70)]}},
    # Double-Knuckle Drop: both fists swung up over the forehead, then down in front in one heavy arc
    {"move": "fair", "clip": "Darwin_FAirM", "frames": 44, "air": True,
     "keys": [
         (8, {"hips": {"rot": (-10, 0, 0)}, "chest": {"rot": (-12, 0, 0)}, "head": {"rot": (-20, 0, 0)},
              "arm.r": R(0.30, 1.72, -0.22, (-50, 0, 0)), "arm.l": L(0.26, 1.74, 0.22, (-50, 0, 0)),
              "leg.r": {"to": (-0.16, 0.36, -0.20), "pole": KNEE_R, "foot": (30, 0, 0)},
              "leg.l": {"to": (-0.12, 0.40, 0.20), "pole": KNEE_L, "foot": (30, 0, 0)}}, "out"),
         (14, {"hips": {"rot": (32, 0, 0)}, "chest": {"rot": (40, 0, 0)}, "head": {"rot": (-36, 0, 0)},
               "arm.r": R(0.86, 0.66, -0.14, (60, 0, 0)), "arm.l": L(0.86, 0.68, 0.14, (60, 0, 0)),
               "leg.r": {"to": (0.20, 0.40, -0.20), "pole": KNEE_R, "foot": (20, 0, 0)},
               "leg.l": {"to": (0.16, 0.44, 0.20), "pole": KNEE_L, "foot": (20, 0, 0)}}, "in"),
         (22, {"arm.r": R(0.76, 0.54, -0.14, (60, 0, 0)), "arm.l": L(0.76, 0.56, 0.14, (60, 0, 0))}),
         (34, dict(AIRPOSE), "out"),
     ],
     "hits": [{"frame": 11, "bone": "hand.r"}, {"frame": 14, "bone": "hand.r"}, {"frame": 14, "bone": "lowerarm.r", "t": 0.5}],
     "data": {"kind": "air", "total": 44, "landingLag": 14, "autoCancel": [1, 38],
              "boxes": [box(0, 11, 13, 6.0, 10, 361, 35, 90), box(1, 14, 16, 7.0, 14, 361, 35, 95), box(2, 14, 16, 5.6, 12, 361, 35, 90)]}},
    # Pivot Kick: knees in, then both feet driven straight back, the chest pitched down and the head looking back
    {"move": "bair", "clip": "Darwin_BAirM", "frames": 38, "air": True,
     "keys": [
         (5, {"hips": {"rot": (4, 0, 0)}, "chest": {"rot": (8, 0, 0)}, "head": {"rot": (-10, 30, 0)},
              "leg.r": {"to": (0.20, 0.56, -0.16), "pole": KNEE_R, "foot": (40, 0, 0)},
              "leg.l": {"to": (0.20, 0.58, 0.16), "pole": KNEE_L, "foot": (40, 0, 0)}}, "out"),
         (9, {"hips": {"rot": (44, 0, 0)}, "chest": {"rot": (32, 0, 0)}, "head": {"rot": (-40, 40, 0)},
              "arm.r": R(0.50, 1.00, -0.34), "arm.l": L(0.52, 1.04, 0.34),
              "leg.r": {"to": (-0.80, 0.58, -0.12), "pole": (0, -1, 0), "foot": (-40, 0, 0)},
              "leg.l": {"to": (-0.78, 0.64, 0.12), "pole": (0, -1, 0), "foot": (-40, 0, 0)}}, "in"),
         (17, {}),
         (28, dict(AIRPOSE), "out"),
     ],
     "hits": [{"frame": 9, "bone": "foot.r"}, {"frame": 9, "bone": "lowerleg.r", "t": 0.5}],
     "data": {"kind": "air", "total": 38, "landingLag": 12, "autoCancel": [1, 30],
              "boxes": [box(0, 9, 12, 6.0, 13, 361, 30, 100), box(1, 9, 12, 5.0, 11, 361, 30, 95)]}},
    # Skull Shield Swipe: arms flung wide, then the forearms clapped together over the brain
    {"move": "uair", "clip": "Darwin_UAirM", "frames": 36, "air": True,
     "keys": [
         (4, {"chest": {"rot": (10, 0, 0)}, "head": {"rot": (-20, 0, 0)},
              "arm.r": R(0.22, 1.24, -0.76), "arm.l": L(0.22, 1.24, 0.76)}, "out"),
         (9, {"chest": {"rot": (-16, 0, 0)}, "head": {"rot": (-34, 0, 0)},
              "arm.r": R(0.06, 1.90, -0.09, (-60, 0, 0), pole=(0, 0, -1)), "arm.l": L(0.06, 1.90, 0.09, (-60, 0, 0), pole=(0, 0, 1)),
              "leg.r": {"to": (0.04, 0.22, -0.22), "pole": KNEE_R, "foot": (10, 0, 0)},
              "leg.l": {"to": (0.00, 0.24, 0.22), "pole": KNEE_L, "foot": (10, 0, 0)}}, "in"),
         (16, {}),
         (27, dict(AIRPOSE), "out"),
     ],
     "hits": [{"frame": 7, "bone": "hand.r"}, {"frame": 9, "bone": "hand.r"}],
     "data": {"kind": "air", "total": 36, "landingLag": 9, "autoCancel": [1, 26],
              "boxes": [box(0, 7, 8, 6.0, 8, 80, 35, 95), box(1, 9, 11, 7.4, 10, 90, 35, 100)]}},
    # Meteor Slam: both fists raised high, the body arched back, then everything driven straight down below his feet
    {"move": "dair", "clip": "Darwin_DAirM", "frames": 48, "air": True,
     "keys": [
         (8, {"hips": {"rot": (-14, 0, 0)}, "chest": {"rot": (-22, 0, 0)}, "head": {"rot": (-26, 0, 0)},
              "arm.r": R(0.00, 2.00, -0.22, (-60, 0, 0)), "arm.l": L(-0.02, 2.00, 0.22, (-60, 0, 0)),
              "leg.r": {"to": (-0.20, 0.30, -0.22), "pole": KNEE_R, "foot": (40, 0, 0)},
              "leg.l": {"to": (-0.20, 0.32, 0.22), "pole": KNEE_L, "foot": (40, 0, 0)}}, "out"),
         (15, {"hips": {"rot": (22, 0, 0)}, "chest": {"rot": (30, 0, 0)}, "head": {"rot": (-6, 0, 0)},
               "arm.r": R(0.18, 0.04, -0.12, (60, 0, 0), pole=(0, 0, -1)), "arm.l": L(0.18, 0.04, 0.12, (60, 0, 0), pole=(0, 0, 1)),
               "leg.r": {"to": (-0.16, 0.34, -0.34), "pole": KNEE_R, "foot": (10, 0, 0)},
               "leg.l": {"to": (-0.16, 0.34, 0.34), "pole": KNEE_L, "foot": (10, 0, 0)}}, "in"),
         (24, {}),
         (38, dict(AIRPOSE), "out"),
     ],
     "hits": [{"frame": 15, "bone": "hand.r"}, {"frame": 15, "bone": "lowerarm.r", "t": 0.5}],
     "data": {"kind": "air", "total": 48, "landingLag": 20, "autoCancel": [1, 1],
              # (a stall, then the plunge: Meteor Slam drops him with the fists down)
              "events": [{"f": 1, "t": "vel", "x": 0.0, "y": 0.0}, {"f": 1, "t": "gravity", "v": 0}, {"f": 12, "t": "vel", "y": -4.08},
                         {"f": 12, "t": "gravity", "v": 1.4}, {"f": 38, "t": "gravity", "v": 1}],
              "boxes": [box(0, 15, 18, 7.0, 15, 270, 30, 80), box(1, 15, 18, 5.6, 12, 280, 30, 75)]}},
]

# --- the rest of his standing / air states, from the new stance ------------------------------------------------------------
MOVES += [
    # the jump: down into his legs, fists swung low, then up off the floor
    {"move": "jumpSquat", "state": ["jumpSquat"], "clip": "Darwin_JumpSquatM", "frames": 10,
     "keys": [(0, STANCE),
              (4, dict(FEET, hips={"at": (0, -0.22, 0), "rot": (22, 4, 0)}, chest={"rot": (18, 0, 0)}, head={"rot": (-24, 0, 0)},
                       **{"arm.r": R(0.20, 0.62, -0.42), "arm.l": L(0.24, 0.66, 0.42)}), "out"),
              (5, {}),
              (9, dict(FEET, hips={"at": (0, -0.04, 0), "rot": (6, 0, 0)}, chest={"rot": (4, 0, 0)}, head={"rot": (-10, 0, 0)},
                       **{"arm.r": R(0.30, 1.12, -0.30), "arm.l": L(0.34, 1.16, 0.30)}), "in")]},
    # falling: arms out for balance, legs reaching down for the floor
    {"move": "fall", "state": ["fall"], "clip": "Darwin_FallM", "frames": 37, "loop": True, "air": True,
     "keys": [(0, {"hips": {"rot": (4, 0, 0)}, "chest": {"rot": (-4, 0, 0)}, "head": {"rot": (-8, 0, 0)},
                   "arm.r": R(0.30, 1.08, -0.40), "arm.l": L(0.34, 1.12, 0.40),
                   "leg.r": {"to": (0.08, 0.30, -0.21), "pole": KNEE_R, "foot": (15, 0, 0)},
                   "leg.l": {"to": (0.02, 0.34, 0.21), "pole": KNEE_L, "foot": (10, 0, 0)}}),
              (18, {"arm.r": R(0.28, 1.14, -0.43), "arm.l": L(0.32, 1.17, 0.43),
                    "leg.r": {"to": (0.03, 0.33, -0.21), "pole": KNEE_R, "foot": (15, 0, 0)},
                    "leg.l": {"to": (0.07, 0.30, 0.21), "pole": KNEE_L, "foot": (10, 0, 0)}}),
              (36, {})]},
    # landing: the weight drops into his knees and knuckles, then he comes back up into the stance
    {"move": "land", "state": ["land"], "clip": "Darwin_LandM", "frames": 16, "stance_end": True,
     "keys": [(0, dict(FEET, hips={"at": (0, -0.06, 0), "rot": (10, 4, 0)}, **{"arm.r": R(0.34, 1.10, -0.36), "arm.l": L(0.38, 1.14, 0.36)})),
              (3, dict(FEET, hips={"at": (0, -0.24, 0), "rot": (26, 6, 0)}, chest={"rot": (18, 0, 0)}, head={"rot": (-28, 0, 0)},
                       **{"arm.r": R(0.44, 0.56, -0.32), "arm.l": L(0.48, 0.60, 0.32)}), "out")]},
]

# shield, dodges, getting hit, tech, crouch and the rest (states_more.py), fitted to his arms: k is his legs against the
# fighter those keys were written for (0.6 m of leg to 0.135)
from states_more import more_states
ARMS = {"CROSS_R": {"to": (0.42, 1.00, -0.08), "pole": EL_R}, "CROSS_L": {"to": (0.46, 1.10, 0.06), "pole": EL_L},
        "UP_R": {"to": (0.10, 1.78, -0.42), "pole": (0, -1, -0.6)}, "UP_L": {"to": (0.10, 1.78, 0.42), "pole": (0, -1, 0.6)},
        "OUT_R": {"to": (0.12, 1.16, -0.74), "pole": (0, -1, -0.4)}, "OUT_L": {"to": (0.12, 1.16, 0.74), "pole": (0, -1, 0.4)},
        "DOWN_R": {"to": (0.06, 0.62, -0.62), "pole": EL_R}, "DOWN_L": {"to": (0.06, 0.62, 0.62), "pole": EL_L},
        "TUCK_R": {"to": (0.36, 0.95, -0.16), "pole": EL_R}, "TUCK_L": {"to": (0.38, 0.98, 0.16), "pole": EL_L},
        "PUSH_R": {"to": (0.66, 1.05, -0.20), "pole": EL_R}, "PUSH_L": {"to": (0.66, 1.05, 0.20), "pole": EL_L},
        "FLOOR_R": {"to": (0.62, 0.36, -0.40), "pole": (-1, 0, -1)}, "FLOOR_L": {"to": (0.62, 0.36, 0.40), "pole": (-1, 0, 1)}}
HANG = {"hips": {"at": (0, 0.0, 0), "rot": (-6, 0, 0)},
        "arm.r": {"to": (0.50, 1.50, -0.30), "pole": (0, -1, -1)}, "arm.l": {"to": (0.50, 1.50, 0.30), "pole": (0, -1, 1)},
        "leg.r": {"off": (0.08, 0.12, 0), "foot": (25, 0, 0)}, "leg.l": {"off": (-0.08, 0.20, 0), "foot": (20, 0, 0)}}
# the fidget: a chest pound, fist after fist, then back into the guard
_POUND_R = R(0.20, 1.04, -0.06, pole=(0, -1, -1))
_POUND_L = L(0.22, 1.06, 0.06, pole=(0, -1, 1))
_BACK_R = R(0.40, 1.10, -0.40)
_BACK_L = L(0.42, 1.12, 0.40)
FIDGET = (91, [(12, {"chest": {"rot": (-6, 0, 0)}, "head": {"rot": (-28, 0, 0)}, "arm.r": _BACK_R, "arm.l": _BACK_L}, "out"),
               (18, {"arm.r": _POUND_R, "arm.l": _BACK_L}, "in"),
               (24, {"arm.r": _BACK_R, "arm.l": _POUND_L}, "in"),
               (30, {"arm.r": _POUND_R, "arm.l": _BACK_L}, "in"),
               (36, {"arm.r": _BACK_R, "arm.l": _POUND_L}, "in"),
               (42, {"arm.r": _POUND_R, "arm.l": _BACK_L}, "in"),
               (50, {"arm.r": _BACK_R, "arm.l": _BACK_L, "head": {"rot": (-34, 0, 0)}}, "out"),
               (90, {"__stance__": True}, "inout")])
MOVES += more_states("Darwin", ARMS, 4.4, hang=HANG, fidget=FIDGET)

# --- getting about: a heavy knuckle-up brawler's gait, the guard kept up (loco.gait) ------------------------------------------
# "travel" is a loop's ground in metres (stride / duty): the game advances the clip by the distance he goes, so his walk
# (2.6 m a second) and run (6.2) are a striding skip and a bounding charge, each foot down only a short while.
def _guard(lean, swing, low=0.0):
    def extra(p):
        a = math.cos(TAU * p) * swing  # the fists pump against the legs
        return {"chest": {"rot": (lean, -6 * math.cos(TAU * p), 0)}, "head": {"rot": (-lean - 10, 0, 0)},
                "arm.r": R(0.42 + a, 0.90 - low + abs(a) * 0.4, -0.26), "arm.l": L(0.46 - a, 0.96 - low + abs(a) * 0.4, 0.24)}
    return extra


# the run: a gorilla's knuckle gallop. The body pitched well forward, and the fists swing forward and come down on the
# knuckles in turn, each against the opposite foot (a trot), sliding back on the floor as the feet do
from loco import foot as _foot


def _gallop(p):
    k = {"chest": {"rot": (16, -6 * math.cos(TAU * p), 0)}, "head": {"rot": (-62, 0, 0)}}
    for side, q, sg in (("r", (p + 0.5) % 1, -1), ("l", p, 1)):
        off, _ = _foot(q, 0.56, 0.34, 0.20, 0)
        k["arm." + side] = {"to": (0.66 + off[0], 0.20 + off[1], 0.34 * sg), "pole": (-1, 0.3, 0.6 * sg), "hand": (0, 0, 0)}
    return k


MOVES += [
    {"move": "walk", "state": ["walk"], "clip": "Darwin_WalkM", "frames": 29, "loop": True, "travel": 0.45 / 0.35,
     "keys": gait(28, stride=0.45, duty=0.35, lift=0.12, drop=0.10, bob=0.05, lean=14, yaw=10, arm_swing=0.0,
                  low_at="stance", extra=_guard(8, 0.08), foot_len=0.30, heel_len=0.08)},
    {"move": "run", "state": ["run", "dash"], "clip": "Darwin_RunM", "frames": 21, "loop": True, "travel": 0.56 / 0.32,
     "keys": gait(20, stride=0.56, duty=0.32, lift=0.16, drop=0.20, bob=0.05, lean=40, yaw=6, arm_swing=0.0,
                  low_at="stance", extra=_gallop, foot_len=0.30, heel_len=0.08)},
    {"move": "walkSlow", "state": ["walkSlow"], "clip": "Darwin_WalkSlowM", "frames": 29, "loop": True, "travel": 0.20 / 0.6,
     "keys": gait(28, stride=0.20, duty=0.6, lift=0.06, drop=0.09, bob=0.02, lean=12, yaw=6, arm_swing=0.0,
                  low_at="contact", extra=_guard(8, 0.04), foot_len=0.30, heel_len=0.08)},
    {"move": "hang", "state": ["hang", "ledgeWait"], "clip": "Darwin_HangM", "frames": 41, "loop": True, "air": True,
     "keys": [(0, HANG), (20, dict(HANG, **{"leg.r": {"off": (0.12, 0.16, 0), "foot": (22, 0, 0)},
                                          "leg.l": {"off": (-0.04, 0.24, 0), "foot": (24, 0, 0)}})), (40, HANG)]},
]
# the dash out of a stand: down onto the back foot by frame 2, one long bound, landing in the run's first pose (the game
# starts the run loop on its frame 0 after a dash clip); the dash-dance turnaround twists the hips back before the bound
RUN0 = dict(next(m for m in MOVES if m["move"] == "run")["keys"][0][1])
DASH_K = dict(RUN0, hips={"at": (0, -0.22, 0), "rot": (32, 0, 0)}, chest={"rot": (16, 0, 0)},
              **{"leg.r": {"off": (0.30, 0.04, 0), "foot": (-10, 0, 0)}, "leg.l": {"off": (-0.30, 0.20, 0), "foot": (30, 0, 0)}})
LEAP = dict(RUN0, hips={"at": (0, -0.08, 0), "rot": (28, 0, 0)}, chest={"rot": (12, 0, 0)},
            **{"leg.r": {"off": (0.34, 0.24, 0), "foot": (-15, 0, 0)}, "leg.l": {"off": (-0.32, 0.32, 0), "foot": (40, 0, 0)}})
MOVES += [
    {"move": "initialDash", "state": ["initialDash"], "clip": "Darwin_InitialDashM", "frames": 13,
     "keys": [(0, {"__stance__": True}), (2, DASH_K, "out"), (7, LEAP, "inout"), (12, RUN0, "in")]},
    {"move": "dashTurn", "state": ["dashTurn"], "clip": "Darwin_DashTurnM", "frames": 13,
     "keys": [(0, RUN0), (2, dict(DASH_K, hips={"at": (0, -0.22, 0), "rot": (24, -30, 0)}, chest={"rot": (8, 26, 0)}), "out"),
              (7, LEAP, "inout"), (12, RUN0, "in")]},
]

# --- grabs, holds, throws, lying down and getting up, the ledge attack, the up special, the counter strike, the Circuit
# Breaker and the up taunt: the gorilla's own versions of the old psychic clips (2026-12-18). Their game data (frames,
# boxes, throws' hold paths, events) is darwin_meshy_data.py's, as darwin.json had it; only the bodies are new. He grabs
# with both hands, holds the opponent in front of his chest, and throws with his whole weight.
from darwin_meshy_data import DATA


def _data(move, hits=None):
    return {"move": move, "data": DATA[move]}


GRIP_R = R(0.62, 0.98, -0.18, pole=(0, -1, -0.8))
GRIP_L = L(0.64, 1.02, 0.18, pole=(0, -1, 0.8))
HOLD = dict(FEET, hips={"at": (0, -0.10, 0), "rot": (10, 0, 0)}, chest={"rot": (8, 0, 0)}, head={"rot": (-14, 0, 0)},
            **{"arm.r": GRIP_R, "arm.l": GRIP_L})
STAND_UP = {"__stance__": True}
# lying on his front: belly on the floor, legs out behind, forearms flat in front of his face; the push-up on the way up
LIE = {"hips": {"at": (0, -0.46, 0), "rot": (82, 0, 0)}, "chest": {"rot": (0, 0, 0)}, "head": {"rot": (-52, 0, 0)},
       "leg.r": {"to": (-0.62, 0.12, -0.18), "pole": (0, -1, 0), "foot": (70, 0, 0)},
       "leg.l": {"to": (-0.62, 0.12, 0.18), "pole": (0, -1, 0), "foot": (70, 0, 0)},
       "arm.r": R(0.86, 0.10, -0.24, pole=(-0.3, 1, -1)), "arm.l": L(0.86, 0.10, 0.24, pole=(-0.3, 1, 1))}
PUSHUP = {"hips": {"at": (0, -0.34, 0), "rot": (56, 0, 0)}, "chest": {"rot": (0, 0, 0)}, "head": {"rot": (-40, 0, 0)},
          "leg.r": {"to": (-0.50, 0.12, -0.18), "pole": (0.3, -1, 0), "foot": (60, 0, 0)},
          "leg.l": {"to": (-0.50, 0.12, 0.18), "pole": (0.3, -1, 0), "foot": (60, 0, 0)},
          "arm.r": R(0.58, 0.06, -0.36, pole=(-1, 0, -1)), "arm.l": L(0.58, 0.06, 0.36, pole=(-1, 0, 1))}
CROUCH_UP = dict(FEET, hips={"at": (0, -0.22, 0), "rot": (24, 0, 0)}, chest={"rot": (12, 0, 0)}, head={"rot": (-22, 0, 0)},
                 **{"arm.r": GUARD_R, "arm.l": GUARD_L})
LOW_GUARD_R, LOW_GUARD_L = R(0.44, 0.80, -0.24), L(0.48, 0.86, 0.22)

MOVES += [
    {"move": "lie", "state": ["lie"], "clip": "Darwin_LieM", "frames": 61, "loop": True, "air": True,
     "keys": [(0, LIE), (30, dict(LIE, hips={"at": (0, -0.452, 0), "rot": (81, 0, 0)}))]},
    {"move": "lieDown", "state": ["lieDown"], "clip": "Darwin_LieDownM", "frames": 27, "air": True,
     "keys": [(0, STAND_UP),
              (8, {"hips": {"at": (0, -0.26, 0), "rot": (40, 0, 0)}, "chest": {"rot": (10, 0, 0)}, "head": {"rot": (-30, 0, 0)},
                   "arm.r": R(0.66, 0.40, -0.30, pole=(-1, 0, -1)), "arm.l": L(0.66, 0.40, 0.30, pole=(-1, 0, 1))}, "in"),
              (14, dict(LIE, hips={"at": (0, -0.48, 0), "rot": (84, 0, 0)}), "in"),
              (18, dict(LIE, hips={"at": (0, -0.44, 0), "rot": (80, 0, 0)})), (26, LIE)]},
    {"move": "getUp", "state": ["getUp"], "clip": "Darwin_GetUpM", "frames": 27, "air": True,
     "keys": [(0, LIE), (8, PUSHUP), (16, CROUCH_UP, "out"), (26, STAND_UP)]},
    {"move": "grabHold", "state": ["grabHold"], "clip": "Darwin_GrabHoldM", "frames": 41, "loop": True,
     "keys": [(0, HOLD), (20, dict(HOLD, hips={"at": (0, -0.115, 0), "rot": (11, 0, 0)},
                                   **{"arm.r": R(0.61, 0.96, -0.18, pole=(0, -1, -0.8))}))]},

    # grab: both hands snatch forward from a low lunge
    {"move": "grab", "clip": "Darwin_GrabM", "frames": 36,
     "keys": [(0, STAND_UP),
              (3, {"hips": {"at": (0, -0.14, 0), "rot": (16, 0, 0)}, "chest": {"rot": (6, 0, 0)},
                   "arm.r": R(0.30, 1.00, -0.30), "arm.l": L(0.32, 1.04, 0.30)}, "out"),
              (7, {"hips": {"at": (0, -0.22, 0), "rot": (26, 0, 0)}, "chest": {"rot": (16, 0, 0)}, "head": {"rot": (-30, 0, 0)},
                   "arm.r": R(0.84, 0.96, -0.14, pole=(0, -1, -0.8)), "arm.l": L(0.86, 1.00, 0.14, pole=(0, -1, 0.8)),
                   "leg.l": {"off": (0.14, 0.0, 0)}}, "in"),
              (14, {"arm.r": R(0.80, 0.94, -0.15, pole=(0, -1, -0.8)), "arm.l": L(0.82, 0.98, 0.15, pole=(0, -1, 0.8))}),
              (28, dict(STAND_UP, **{"leg.l": P})), (35, STAND_UP)],
     "hits": [{"frame": 7, "bone": "hand.r"}], **_data("grab")},
    # dash grab: a diving two-handed tackle
    {"move": "dashGrab", "clip": "Darwin_DashGrabM", "frames": 42,
     "keys": [(0, STAND_UP),
              (4, {"hips": {"at": (0, -0.18, 0), "rot": (22, 0, 0)}, "chest": {"rot": (10, 0, 0)},
                   "arm.r": R(0.30, 0.90, -0.32), "arm.l": L(0.32, 0.94, 0.32)}, "out"),
              (9, {"hips": {"at": (0, -0.28, 0), "rot": (34, 0, 0)}, "chest": {"rot": (16, 0, 0)}, "head": {"rot": (-36, 0, 0)},
                   "arm.r": R(0.92, 0.80, -0.14, pole=(0, -1, -0.8)), "arm.l": L(0.94, 0.84, 0.14, pole=(0, -1, 0.8)),
                   "leg.l": {"off": (0.20, 0.0, 0)}, "leg.r": {"off": (-0.12, 0.14, 0), "foot": (10, 0, 0)}}, "in"),
              (16, {"arm.r": R(0.88, 0.80, -0.15, pole=(0, -1, -0.8)), "arm.l": L(0.90, 0.84, 0.15, pole=(0, -1, 0.8))}),
              (32, dict(STAND_UP, **{"leg.l": P, "leg.r": P}), "out"), (41, STAND_UP)],
     "hits": [{"frame": 9, "bone": "hand.r"}, {"frame": 9, "bone": "hand.l"}], **_data("dashGrab")},
    # pummel: a hammer fist down onto the one he holds
    {"move": "pummel", "clip": "Darwin_PummelM", "frames": 16,
     "keys": [(0, HOLD), (2, {"arm.r": R(0.40, 1.34, -0.22, (-40, 0, 0), pole=(0, -0.5, -1)), "chest": {"rot": (2, 10, 0)}}, "out"),
              (4, {"arm.r": R(0.66, 0.90, -0.14, (30, 0, 0), pole=(0, -1, -0.8)), "chest": {"rot": (14, -8, 0)}}, "in"),
              (15, HOLD)],
     "hits": [], **_data("pummel")},

    # forward throw: pulled in to the chest, then shoved off with both arms and a step
    {"move": "fthrow", "clip": "Darwin_FThrowM", "frames": 34,
     "keys": [(0, HOLD),
              (6, {"hips": {"at": (0, -0.12, 0), "rot": (8, 14, 0)}, "chest": {"rot": (2, 16, 0)},
                   "arm.r": R(0.40, 1.00, -0.22), "arm.l": L(0.42, 1.04, 0.20)}, "out"),
              (10, {"hips": {"at": (0, -0.20, 0), "rot": (24, -12, 0)}, "chest": {"rot": (16, -14, 0)}, "head": {"rot": (-28, 0, 0)},
                    "arm.r": R(0.90, 1.06, -0.18, pole=(0, -1, -0.8)), "arm.l": L(0.90, 1.10, 0.18, pole=(0, -1, 0.8)),
                    "leg.l": {"off": (0.16, 0.0, 0)}}, "in"),
              (16, {"arm.r": R(0.86, 1.04, -0.18, pole=(0, -1, -0.8)), "arm.l": L(0.86, 1.08, 0.18, pole=(0, -1, 0.8))}),
              (26, dict(STAND_UP, **{"leg.l": P})), (33, STAND_UP)],
     "hits": [], **_data("fthrow")},
    # back throw: lifted, the whole body wheels round, and they're hurled off behind him
    {"move": "bthrow", "clip": "Darwin_BThrowM", "frames": 40,
     "keys": [(0, HOLD),
              (6, {"hips": {"at": (0, -0.12, 0), "rot": (6, 20, 0)}, "chest": {"rot": (-4, 24, 0)},
                   "arm.r": R(0.56, 1.24, -0.20), "arm.l": L(0.58, 1.28, 0.20)}, "out"),
              (10, {"hips": {"at": (0, -0.16, 0), "rot": (10, -70, 0)}, "chest": {"rot": (4, -40, 0)}, "head": {"rot": (-20, -20, 0)},
                    "arm.r": R(0.66, 1.20, -0.18, rel=1), "arm.l": L(0.68, 1.24, 0.18, rel=1)}),
              (14, {"hips": {"at": (0, -0.22, 0), "rot": (20, -110, 0)}, "chest": {"rot": (14, -50, 0)}, "head": {"rot": (-26, -30, 0)},
                    "arm.r": R(0.86, 1.06, -0.18, pole=(0, -1, -0.8), rel=1), "arm.l": L(0.88, 1.10, 0.18, pole=(0, -1, 0.8), rel=1)}, "in"),
              (22, {}), (32, STAND_UP, "inout"), (39, STAND_UP)],
     "hits": [], **_data("bthrow")},
    # up throw: down into a squat with them, then heaved straight up overhead
    {"move": "uthrow", "clip": "Darwin_UThrowM", "frames": 40,
     "keys": [(0, HOLD),
              (8, {"hips": {"at": (0, -0.26, 0), "rot": (16, 0, 0)}, "chest": {"rot": (10, 0, 0)},
                   "arm.r": R(0.58, 0.80, -0.18, pole=(0, -1, -0.8)), "arm.l": L(0.60, 0.84, 0.18, pole=(0, -1, 0.8))}),
              (13, {"hips": {"at": (0, -0.32, 0), "rot": (20, 0, 0)}}, "out"),
              (16, {"hips": {"at": (0, 0.02, 0), "rot": (-4, 0, 0)}, "chest": {"rot": (-8, 0, 0)}, "head": {"rot": (-34, 0, 0)},
                    "arm.r": R(0.34, 1.92, -0.20, (-40, 0, 0), pole=(0, -0.4, -1)), "arm.l": L(0.36, 1.94, 0.20, (-40, 0, 0), pole=(0, -0.4, 1))}, "in"),
              (24, {}), (32, STAND_UP, "inout"), (39, STAND_UP)],
     "hits": [], **_data("uthrow")},
    # down throw: hoisted up, then slammed into the floor in front of him
    {"move": "dthrow", "clip": "Darwin_DThrowM", "frames": 40,
     "keys": [(0, HOLD),
              (6, {"hips": {"at": (0, -0.04, 0), "rot": (-2, 0, 0)}, "chest": {"rot": (-6, 0, 0)},
                   "arm.r": R(0.46, 1.56, -0.20, (-30, 0, 0), pole=(0, -0.5, -1)), "arm.l": L(0.48, 1.58, 0.20, (-30, 0, 0), pole=(0, -0.5, 1))}, "out"),
              (12, {"hips": {"at": (0, -0.32, 0), "rot": (34, 0, 0)}, "chest": {"rot": (24, 0, 0)}, "head": {"rot": (-36, 0, 0)},
                    "arm.r": R(0.72, 0.38, -0.16, (40, 0, 0), pole=(0, 0, -1)), "arm.l": L(0.74, 0.40, 0.16, (40, 0, 0), pole=(0, 0, 1))}, "in"),
              (20, {}), (32, STAND_UP, "inout"), (39, STAND_UP)],
     "hits": [], **_data("dthrow")},

    # get-up attack (face up): hands planted, a split kick out front and behind
    {"move": "getupAttack", "clip": "Darwin_GetupAttackM", "frames": 50, "air": True,
     "keys": [(0, LIE), (8, PUSHUP),
              (14, {"hips": {"at": (0, -0.36, 0), "rot": (16, 0, 0)}, "chest": {"rot": (10, 0, 0)}, "head": {"rot": (-24, 0, 0)},
                    "arm.r": R(0.30, 0.06, -0.38, pole=(-1, 0, -1)), "arm.l": L(0.30, 0.06, 0.38, pole=(-1, 0, 1)),
                    "leg.r": {"to": (0.10, 0.20, -0.18), "pole": (1, 0.3, 0)}, "leg.l": {"to": (0.04, 0.20, 0.18), "pole": (1, 0.3, 0)}}, "out"),
              (18, {"leg.r": {"to": (0.64, 0.30, -0.18), "pole": (0, 1, -0.2), "foot": (-50, 0, 0)},
                    "leg.l": {"to": (-0.58, 0.30, 0.18), "pole": (0, 1, 0.2), "foot": (50, 0, 0)}}, "in"),
              (24, {}), (32, dict(CROUCH_UP, **{"leg.r": P, "leg.l": P}), "in"), (42, STAND_UP)],
     "hits": [{"frame": 18, "bone": "foot.r", "t": 0.8}, {"frame": 18, "bone": "foot.l", "t": 0.8}], **_data("getupAttack")},
    # get-up attack (face down): up onto his knees, both fists high, then slammed into the floor
    {"move": "getupAttackDown", "clip": "Darwin_GetupAttackDownM", "frames": 50, "air": True,
     "keys": [(0, LIE), (8, PUSHUP),
              (14, {"hips": {"at": (0, -0.30, 0), "rot": (6, 0, 0)}, "chest": {"rot": (-6, 0, 0)}, "head": {"rot": (-24, 0, 0)},
                    "leg.r": {"to": (-0.40, 0.12, -0.20), "pole": (1, -0.3, 0), "foot": (60, 0, 0)},
                    "leg.l": {"to": (-0.40, 0.12, 0.20), "pole": (1, -0.3, 0), "foot": (60, 0, 0)},
                    "arm.r": R(0.30, 1.40, -0.24, (-40, 0, 0), pole=(0, -0.5, -1)), "arm.l": L(0.32, 1.42, 0.24, (-40, 0, 0), pole=(0, -0.5, 1))}, "out"),
              (18, {"hips": {"at": (0, -0.36, 0), "rot": (30, 0, 0)}, "chest": {"rot": (20, 0, 0)}, "head": {"rot": (-36, 0, 0)},
                    "arm.r": R(0.56, 0.08, -0.40, (40, 0, 0), pole=(-0.5, 0, -1)), "arm.l": L(0.58, 0.08, 0.40, (40, 0, 0), pole=(-0.5, 0, 1))}, "in"),
              (26, {}), (40, STAND_UP, "out")],
     "hits": [{"frame": 18, "bone": "chest", "t": 0.3}], **_data("getupAttackDown")},
    # get-up attack (after a trip): up into a crouch, a low punch in front, then a backhand swung round behind
    {"move": "getupAttackTrip", "clip": "Darwin_GetupAttackTripM", "frames": 46, "air": True,
     "keys": [(0, LIE), (8, PUSHUP),
              (13, {"hips": {"at": (0, -0.30, 0), "rot": (26, -16, 0)}, "chest": {"rot": (14, -20, 0)}, "head": {"rot": (-28, 0, 0)},
                    "leg.r": {"to": (0.14, 0.13, -0.22), "pole": (1, 0.4, -0.3)}, "leg.l": {"to": (-0.24, 0.13, 0.22), "pole": (1, 0.4, 0.3)},
                    "arm.r": R(0.86, 0.42, -0.16, pole=(0, -1, -0.6)), "arm.l": LOW_GUARD_L}, "in"),
              (17, {"hips": {"at": (0, -0.30, 0), "rot": (20, 60, 0)}, "chest": {"rot": (12, 40, 0)}, "head": {"rot": (-26, 30, 0)},
                    "arm.r": LOW_GUARD_R, "arm.l": L(0.20, 0.50, 0.80, pole=(0, -1, 0.3), rel=1)}, "in"),
              (26, dict(CROUCH_UP, **{"leg.r": P, "leg.l": P}), "out"), (36, STAND_UP)],
     "hits": [{"frame": 13, "bone": "hand.r"}], **_data("getupAttackTrip")},
    # ledge attack: hauled up over the edge on both fists, one fist raised and slammed into the floor
    {"move": "ledgeAttack", "clip": "Darwin_LedgeAttackM", "frames": 55, "air": True,
     "keys": [(0, HANG),
              (10, {"hips": {"at": (0, -0.24, 0), "rot": (28, 0, 0)}, "chest": {"rot": (10, 0, 0)}, "head": {"rot": (-30, 0, 0)},
                    "arm.r": R(0.40, 0.06, -0.36, pole=(-1, 0, -1)), "arm.l": L(0.40, 0.06, 0.36, pole=(-1, 0, 1)),
                    "leg.r": P, "leg.l": P}, "out"),
              (16, {"hips": {"at": (0, -0.16, 0), "rot": (10, 16, 0)}, "chest": {"rot": (-4, 18, 0)}, "head": {"rot": (-20, 0, 0)},
                    "arm.r": R(0.24, 1.56, -0.28, (-40, 0, 0), pole=(0, -0.5, -1)), "arm.l": GUARD_L,
                    "leg.l": {"off": (0.10, 0.0, 0.04)}}, "out"),
              (21, {"hips": {"at": (0, -0.30, 0), "rot": (34, -14, 0)}, "chest": {"rot": (24, -18, 0)}, "head": {"rot": (-36, 0, 0)},
                    "arm.r": R(0.82, 0.12, -0.16, (40, 0, 0), pole=(0, 0, -1))}, "in"),
              (30, {}), (44, STAND_UP, "out")],
     "hits": [{"frame": 21, "bone": "hand.r"}], **_data("ledgeAttack")},

    # up special, Momentum Swing: a crouch, then shot up with the right arm flung up along the tether, the left fist down
    {"move": "uspecial", "clip": "Darwin_USpecialM", "frames": 44, "air": True,
     "keys": [(0, {}),
              (3, {"hips": {"rot": (14, 0, 0)}, "chest": {"rot": (10, 0, 0)},
                   "arm.r": R(0.30, 0.60, -0.34), "arm.l": L(0.32, 0.62, 0.34),
                   "leg.r": {"to": (0.14, 0.40, -0.20), "pole": KNEE_R, "foot": (20, 0, 0)},
                   "leg.l": {"to": (0.10, 0.42, 0.20), "pole": KNEE_L, "foot": (20, 0, 0)}}, "out"),
              (6, {"hips": {"rot": (-8, 0, 0)}, "chest": {"rot": (-10, 0, 0)}, "head": {"rot": (-30, 0, 0)},
                   "arm.r": R(0.50, 1.96, -0.20, (-40, 0, 0), pole=(0, -0.4, -1)), "arm.l": L(0.20, 0.70, 0.40),
                   "leg.r": {"to": (-0.04, 0.04, -0.16), "pole": KNEE_R, "foot": (50, 0, 0)},
                   "leg.l": {"to": (-0.10, 0.10, 0.16), "pole": KNEE_L, "foot": (50, 0, 0)}}, "in"),
              (20, {}),
              (27, {"hips": {"rot": (10, 0, 0)}, "chest": {"rot": (0, 0, 0)},
                    "arm.r": R(0.34, 1.90, -0.12, (-40, 0, 0), pole=(0, -0.4, -1)), "arm.l": L(0.36, 1.88, 0.12, (-40, 0, 0), pole=(0, -0.4, 1)),
                    "leg.r": {"to": (0.16, 0.40, -0.18), "pole": KNEE_R, "foot": (20, 0, 0)},
                    "leg.l": {"to": (0.10, 0.44, 0.18), "pole": KNEE_L, "foot": (20, 0, 0)}}, "inout")],
     "hits": [{"frame": 6, "bone": "hips"}], **_data("uspecial")},
    # the counter strike (down special, struck in time): he steps round behind them and clubs an overhand fist down
    {"move": "counterHit", "clip": "Darwin_CounterHitM", "frames": 36, "air": True,
     "keys": [(0, dict(FEET)),
              (3, {"hips": {"at": (0, -0.08, 0), "rot": (4, 24, 0)}, "chest": {"rot": (-8, 28, 0)}, "head": {"rot": (-20, -10, 0)},
                   "arm.r": R(0.16, 1.62, -0.36, (-50, 0, 0), pole=(0, -0.3, -1)), "arm.l": GUARD_L}, "out"),
              (6, {"hips": {"at": (0, -0.20, 0), "rot": (24, -18, 0)}, "chest": {"rot": (24, -24, 0)}, "head": {"rot": (-34, 10, 0)},
                   "arm.r": R(0.88, 0.86, -0.12, (30, 0, 0), pole=(0, -1, -0.6)), "leg.l": {"off": (0.12, 0.0, 0)}}, "in"),
              (14, {"arm.r": R(0.84, 0.84, -0.13, (30, 0, 0), pole=(0, -1, -0.6))})],
     "hits": [{"frame": 6, "bone": "hand.r"}], **_data("counterHit")},

    # Circuit Breaker: Checkmate. A chest-beating roar, then both fists into the floor: the pulse that freezes every rival
    {"move": "breaker", "clip": "Darwin_BreakerM", "frames": 64,
     "keys": [(0, STAND_UP),
              (8, {"chest": {"rot": (-10, 0, 0)}, "head": {"rot": (-34, 0, 0)}, "arm.r": _BACK_R, "arm.l": _BACK_L}, "out"),
              (11, {"arm.r": _POUND_R, "arm.l": _BACK_L}, "in"), (14, {"arm.r": _BACK_R, "arm.l": _POUND_L}, "in"),
              (17, {"hips": {"at": (0, 0.0, 0), "rot": (-6, 0, 0)}, "chest": {"rot": (-12, 0, 0)},
                    "arm.r": R(0.30, 1.80, -0.30, (-50, 0, 0), pole=(0, -0.4, -1)), "arm.l": L(0.32, 1.82, 0.30, (-50, 0, 0), pole=(0, -0.4, 1))}, "out"),
              (21, {"hips": {"at": (0, -0.30, 0), "rot": (38, 0, 0)}, "chest": {"rot": (24, 0, 0)}, "head": {"rot": (-36, 0, 0)},
                    "arm.r": R(0.70, 0.38, -0.26, (40, 0, 0), pole=(-0.5, 0, -1)), "arm.l": L(0.72, 0.38, 0.26, (40, 0, 0), pole=(-0.5, 0, 1))}, "in"),
              (40, {}), (60, STAND_UP, "inout"), (63, STAND_UP)],
     "hits": [{"frame": 21, "bone": "chest", "t": 0.3}], **_data("breaker")},
    {"move": "breakerPalm", "clip": "Darwin_BreakerPalmM", "frames": 18, "air": True,
     "keys": [(0, dict(FEET, hips={"at": (0, -0.10, 0), "rot": (14, 24, 0)}, chest={"rot": (10, 26, 0)}, head={"rot": (-20, -10, 0)},
                       **{"arm.r": R(0.16, 0.94, -0.36, pole=(-1, 0, -0.2)), "arm.l": GUARD_L})),
              (3, {"hips": {"at": (0, -0.20, 0), "rot": (24, -20, 0)}, "chest": {"rot": (24, -30, 0)}, "head": {"rot": (-32, 10, 0)},
                   "arm.r": R(0.98, 0.92, -0.06, (-20, 0, 0), pole=(0, -1, -0.5))}, "in"),
              (17, {"arm.r": R(0.94, 0.90, -0.07, (-20, 0, 0), pole=(0, -1, -0.5))})],
     "hits": [{"frame": 3, "bone": "hand.r"}], **_data("breakerPalm")},
    {"move": "breakerKick", "clip": "Darwin_BreakerKickM", "frames": 18, "air": True,
     "keys": [(0, {"hips": {"rot": (-6, -10, 0)}, "arm.r": GUARD_R, "arm.l": GUARD_L,
                   "leg.r": {"to": (0.34, 0.56, -0.20), "pole": (1, 0.5, -0.3), "foot": (20, 0, 0)}, "leg.l": P}),
              (3, {"hips": {"rot": (-14, -16, 0)}, "chest": {"rot": (8, 10, 0)},
                   "leg.r": {"to": (0.84, 0.72, -0.16), "pole": (0, 1, -0.3), "foot": (-60, 0, 0)}}, "in"),
              (17, {"leg.r": {"to": (0.80, 0.70, -0.16), "pole": (0, 1, -0.3), "foot": (-55, 0, 0)}})],
     "hits": [{"frame": 3, "bone": "foot.r"}], **_data("breakerKick")},
    {"move": "breakerChop", "clip": "Darwin_BreakerChopM", "frames": 18, "air": True,
     "keys": [(0, dict(FEET, hips={"at": (0, -0.06, 0), "rot": (4, -16, 0)}, chest={"rot": (-8, -20, 0)}, head={"rot": (-20, 10, 0)},
                       **{"arm.r": GUARD_R, "arm.l": L(0.16, 1.66, 0.34, (-50, 0, 0), pole=(0, -0.3, 1))})),
              (3, {"hips": {"at": (0, -0.20, 0), "rot": (24, 18, 0)}, "chest": {"rot": (24, 24, 0)}, "head": {"rot": (-34, -10, 0)},
                   "arm.l": L(0.88, 0.90, 0.12, (30, 0, 0), pole=(0, -1, 0.6))}, "in"),
              (17, {"arm.l": L(0.84, 0.88, 0.13, (30, 0, 0), pole=(0, -1, 0.6))})],
     "hits": [{"frame": 3, "bone": "hand.l"}], **_data("breakerChop")},
    # the finish: down into a crouch, then both fists driven up in an uppercut that launches them all
    {"move": "breakerFinish", "clip": "Darwin_BreakerFinishM", "frames": 56,
     "keys": [(0, STAND_UP),
              (10, {"hips": {"at": (0, -0.30, 0), "rot": (24, 0, 0)}, "chest": {"rot": (14, 0, 0)}, "head": {"rot": (-30, 0, 0)},
                    "arm.r": R(0.40, 0.50, -0.26), "arm.l": L(0.42, 0.52, 0.26)}, "out"),
              (14, {"hips": {"at": (0, 0.04, 0), "rot": (-8, 0, 0)}, "chest": {"rot": (-12, 0, 0)}, "head": {"rot": (-34, 0, 0)},
                    "arm.r": R(0.52, 1.92, -0.20, (-40, 0, 0), pole=(0, -0.4, -1)), "arm.l": L(0.54, 1.94, 0.20, (-40, 0, 0), pole=(0, -0.4, 1))}, "in"),
              (30, {}), (48, STAND_UP, "inout"), (55, STAND_UP)],
     "hits": [{"frame": 14, "bone": "hand.r"}], **_data("breakerFinish")},

    # up taunt (and the results screen): arms up in a roar, then a drum roll on his chest
    {"move": "tauntUp", "clip": "Darwin_TauntUpM", "frames": 70, "impact": 18,
     "keys": [(12, {"hips": {"at": (0, -0.02, 0), "rot": (-4, 0, 0)}, "chest": {"rot": (-12, 0, 0)}, "head": {"rot": (-36, 0, 0)},
                    "arm.r": R(0.24, 1.66, -0.50, (-40, 0, 0), pole=(0, -0.6, -1)), "arm.l": L(0.26, 1.68, 0.50, (-40, 0, 0), pole=(0, -0.6, 1))}, "out"),
              (20, {"arm.r": _POUND_R, "arm.l": _BACK_L, "chest": {"rot": (-8, 0, 0)}}, "in"),
              (25, {"arm.r": _BACK_R, "arm.l": _POUND_L}, "in"), (30, {"arm.r": _POUND_R, "arm.l": _BACK_L}, "in"),
              (35, {"arm.r": _BACK_R, "arm.l": _POUND_L}, "in"), (40, {"arm.r": _POUND_R, "arm.l": _BACK_L}, "in"),
              (46, {"arm.r": _BACK_R, "arm.l": _BACK_L, "head": {"rot": (-40, 0, 0)}}, "out")],
     **_data("tauntUp")},
]
# no clips of their own: the Gravity Slam's throws (reached only from the old command grab) play the plain throws, the
# amplified up special plays the up special (apply.py's DATA_MOVES)
DATA_MOVES = [dict(_data(m), like=like) for m, like in (("gsFThrow", "fthrow"), ("gsBThrow", "bthrow"), ("gsUThrow", "uthrow"),
                                                        ("gsDThrow", "dthrow"), ("uspecialAmp", "uspecial"))]
