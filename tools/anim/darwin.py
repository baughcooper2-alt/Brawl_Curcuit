# Darwin's attacks for animate.py: poses in metres, his own frame (f forward, u up, l toward his left; his right is -l).
# Bind pose: shoulders at u 0.55, l +-0.235; wrists hang at f 0.15; hips at u 0.19; arm reach about 0.45, legs 0.2.
# Each move's "data" is its game data (apply.py writes it into characters/darwin.json): every box's "hit" is the index of
# the hit point it sits on (its place comes from the animation), the rest is its own numbers.
HEIGHT = 24
DESIGN_HEIGHT = 20  # (the boxes below were sized when he was 20 tall: apply.py scales them to HEIGHT)
ISLAND_WEIGHTS = "bones"  # (animate.py: each fur clump follows one bone, shared only near a joint)
SHRUG = 0.3  # (animate.py: the collarbone takes part of every arm swing, so blended shoulder clumps fold less)
UNDERCOAT = {"faces": 3000, "inset": 0.008, "color": (0.34, 0.16, 0.08)}  # (animate.py: a solid skin under the fur clumps)

P = "plant"
FEET = {"leg.l": P, "leg.r": P}
ELBOW_R = (0, -1, -0.7)     # elbows down and out
ELBOW_L = (0, -1, 0.7)
GUARD_R = {"to": (0.16, 0.40, -0.22), "pole": ELBOW_R}
GUARD_L = {"to": (0.16, 0.44, 0.22), "pole": ELBOW_L}


def box(hit, start, end, r, dmg, angle, bkb, kbg, **kw):
    b = {"hit": hit, "start": start, "end": end, "r": r, "dmg": dmg, "angle": angle, "bkb": bkb, "kbg": kbg}
    b.update(kw)
    return b


def GUARDS():
    return {"arm.r": GUARD_R, "arm.l": GUARD_L}


# Psychic hits use the violet "magic" spark (data/hitfx.json, characters.darwin.moves). His legs are short (0.2 m, hips at
# 0.19): a foot can't go much past hip height, so his high kicks (up tilt, forward air) lean the body back to lift the foot
# and reach the rest with a bigger hitbox, not a longer leg.
PALM_R = (-70, 0, 0)   # the right hand turned palm forward
# Attacks pushed past their keyed poses so they read from the match camera (animate.py's exaggeration): bigger turns and
# wind-ups, a deeper crouch, longer reach (the hitboxes follow the new hit points).
EXAGGERATE = {"rot": 1.7, "at": 1.8, "reach": 1.3, "end": 1.3}
# Follow-through and settle on every non-looping clip (animate.py's smooth): a damped spring chasing the keyed poses,
# about 10 frames a swing, a small overshoot, chasing 2 frames ahead so the strikes stay on time.
SMOOTH = {"freq": 0.6, "damp": 0.6, "lead": 2}

MOVES = [
    # --- jab: open palm to the chest, backhand chop, two-finger thrust with a psychic pop -----------------------------------
    {"move": "jab1", "clip": "Darwin_Jab1", "frames": 20,
     "keys": [
         (2, dict(FEET, chest={"rot": (0, -8, 0)}, **{"arm.r": {"to": (0.10, 0.42, -0.24), "pole": ELBOW_R, "hand": PALM_R}, "arm.l": GUARD_L}), "out"),
         (5, {"chest": {"rot": (0, 18, 0)}, "spine": {"rot": (6, 0, 0)}, "arm.r": {"to": (0.50, 0.42, -0.10), "pole": ELBOW_R, "hand": PALM_R}}, "in"),
         (10, {"arm.r": {"to": (0.45, 0.42, -0.12), "pole": ELBOW_R, "hand": PALM_R}}),
     ],
     "hits": [{"frame": 5, "bone": "hand.r"}, {"frame": 5, "bone": "lowerarm.r", "t": 0.5}],
     "data": {"kind": "ground", "total": 20, "next": "jab2", "window": [6, 18],
              "boxes": [box(0, 5, 6, 4.4, 2.5, 361, 20, 25), box(1, 5, 6, 3.6, 2.5, 361, 20, 25)]}},
    {"move": "jab2", "clip": "Darwin_Jab2", "frames": 20,
     "keys": [
         (2, dict(FEET, chest={"rot": (0, 14, 0)}, spine={"rot": (4, 0, 0)},
                  **{"arm.r": GUARD_R, "arm.l": {"to": (0.22, 0.50, -0.06), "pole": (0, -0.6, 1), "hand": (0, 0, -30)}}), "out"),
         (5, {"chest": {"rot": (0, -20, 0)}, "arm.l": {"to": (0.44, 0.46, 0.22), "pole": ELBOW_L, "hand": (0, 0, 30)}, "arm.r": GUARD_R}, "in"),
         (10, {"arm.l": {"to": (0.40, 0.45, 0.26), "pole": ELBOW_L, "hand": (0, 0, 20)}}),
     ],
     "hits": [{"frame": 5, "bone": "hand.l"}, {"frame": 5, "bone": "lowerarm.l", "t": 0.5}],
     "data": {"kind": "ground", "total": 20, "next": "jab3", "window": [6, 18],
              "boxes": [box(0, 5, 6, 4.4, 2.5, 361, 20, 25), box(1, 5, 6, 3.6, 2.5, 361, 20, 25)]}},
    {"move": "jab3", "clip": "Darwin_Jab3", "frames": 36,
     "keys": [
         (4, {"leg.l": P, "leg.r": P, "chest": {"rot": (0, -28, 0)}, "hips": {"at": (0, -0.01, 0)}, "spine": {"rot": (4, 0, 0)},
              "arm.r": {"to": (0.04, 0.48, -0.28), "pole": (-0.5, -1, -0.6), "hand": (-40, 0, 0)}, "arm.l": GUARD_L}, "out"),
         (8, {"chest": {"rot": (0, 24, 0)}, "spine": {"rot": (12, 0, 0)}, "hips": {"at": (0, -0.025, 0), "rot": (5, 8, 0)},
              "arm.r": {"to": (0.55, 0.48, -0.06), "pole": ELBOW_R, "hand": (-10, 0, 0)}}, "in"),
         (16, {"arm.r": {"to": (0.51, 0.47, -0.07), "pole": ELBOW_R, "hand": (-10, 0, 0)}}),
     ],
     "hits": [{"frame": 8, "bone": "hand.r", "t": 0.9}, {"frame": 8, "bone": "lowerarm.r", "t": 0.5}],
     "data": {"kind": "ground", "total": 36, "events": [{"f": 8, "t": "fx", "id": "psyBurst", "x": 12.5, "y": 11.5, "v": 4}],
              "boxes": [box(0, 8, 10, 5.6, 5, 40, 60, 90), box(1, 8, 10, 4.2, 4, 40, 60, 90)]}},

    # --- dash attack: a low sliding sweep, one leg out, that pops them up -------------------------------------------------
    {"move": "dashAttack", "clip": "Darwin_DashAttack", "frames": 40,
     "keys": [
         (4, dict(FEET, hips={"at": (0, -0.03, 0), "rot": (12, 0, 0)}, **{"arm.r": {"to": (0.10, 0.36, -0.30), "pole": ELBOW_R},
                                                                        "arm.l": {"to": (0.14, 0.40, 0.28), "pole": ELBOW_L}}), "out"),
         (6, {"hips": {"at": (0, -0.012, 0), "rot": (8, 0, 0)}, "leg.r": {"to": (0.15, 0.14, -0.10), "pole": (0, 1, -0.3)}}),
         (8, {"hips": {"at": (0, -0.02, 0), "rot": (4, 0, 0)}, "spine": {"rot": (-6, 0, 0)},
              "leg.l": {"to": (-0.02, 0.08, 0.12), "pole": (1, 0.2, 0.3)}, "leg.r": {"to": (0.25, 0.08, -0.10), "pole": (0, 1, -0.3), "foot": (-30, 0, 0)},
              "arm.r": {"to": (0.08, 0.26, -0.30), "pole": ELBOW_R}, "arm.l": {"to": (0.10, 0.28, 0.30), "pole": ELBOW_L}}, "in"),
         (22, {"hips": {"at": (0, -0.018, 0), "rot": (4, 0, 0)}}),
         (27, {"hips": {"at": (0, -0.01, 0), "rot": (2, 0, 0)}, "leg.r": {"to": (0.16, 0.13, -0.10), "pole": (0, 1, -0.3), "foot": (0, 0, 0)}}),
         (32, {"hips": {"at": (0, 0, 0), "rot": (0, 0, 0)}, "spine": {"rot": (0, 0, 0)}, "leg.l": P, "leg.r": P, "arm.r": None, "arm.l": None}, "out"),
     ],
     "hits": [{"frame": 8, "bone": "foot.r", "t": 0.5}, {"frame": 8, "bone": "lowerleg.r", "t": 0.5}],
     "data": {"kind": "ground", "total": 40, "slide": True, "traction": 0.45,
              "boxes": [box(0, 8, 12, 5.0, 9, 80, 70, 45), box(1, 8, 12, 4.4, 9, 80, 70, 45),
                        box(0, 13, 20, 4.4, 6, 75, 60, 40), box(1, 13, 20, 4.0, 6, 75, 60, 40)]}},

    # --- forward tilt: a long side kick to the middle -------------------------------------------------------------------------
    {"move": "ftilt", "clip": "Darwin_FTilt", "frames": 32,
     "keys": [
         (5, dict(**GUARDS(), **{"leg.l": P, "hips": {"rot": (-4, -10, 0)}, "leg.r": {"to": (0.08, 0.16, -0.08), "pole": (1, 0.5, -0.3)}}), "out"),
         (9, {"hips": {"rot": (-12, -16, 0), "at": (0, 0.005, 0)}, "chest": {"rot": (0, 10, 0)},
              "leg.r": {"to": (0.25, 0.20, -0.08), "pole": (0, 1, -0.3), "foot": (-60, 0, 0)}}, "in"),
         (15, {"leg.r": {"to": (0.23, 0.19, -0.08), "pole": (0, 1, -0.3), "foot": (-55, 0, 0)}}),
         (24, {"hips": {"rot": (0, 0, 0), "at": (0, 0, 0)}, "chest": {"rot": (0, 0, 0)}, "leg.r": P}, "out"),
     ],
     "hits": [{"frame": 9, "bone": "foot.r", "t": 0.6}, {"frame": 9, "bone": "lowerleg.r", "t": 0.4}],
     "data": {"kind": "ground", "total": 32,
              "boxes": [box(0, 9, 11, 5.0, 9, 361, 35, 85), box(1, 9, 11, 4.2, 8, 361, 35, 85)]}},

    # --- up tilt: a crescent kick swept up over his head (the body leans back to lift the foot) -------------------------------
    {"move": "utilt", "clip": "Darwin_UTilt", "frames": 34,
     "keys": [
         (4, dict(**GUARDS(), **{"leg.l": P, "hips": {"rot": (-6, 0, 0)}, "leg.r": {"to": (0.20, 0.14, -0.14), "pole": (0, 1, -0.6)}}), "out"),
         (8, {"hips": {"rot": (-18, 0, 0), "at": (0, 0.0, 0)}, "spine": {"rot": (-6, 0, 0)},
              "leg.r": {"to": (0.24, 0.30, -0.12), "pole": (0, 1, -0.3), "foot": (-50, 0, 0)}}, "in"),
         (11, {"hips": {"rot": (-26, 0, 0), "at": (0, 0.0, 0)}, "spine": {"rot": (-12, 0, 0)},
               "leg.r": {"to": (0.17, 0.35, -0.08), "pole": (0, 1, -0.3), "foot": (-40, 0, 0)}}, "linear"),
         (14, {"hips": {"rot": (-22, 0, 0), "at": (0, 0.0, 0)}, "leg.r": {"to": (0.06, 0.33, 0.0), "pole": (0, 1, 0.3), "foot": (-30, 0, 0)}}, "out"),
         (24, {"hips": {"rot": (0, 0, 0), "at": (0, 0, 0)}, "spine": {"rot": (0, 0, 0)}, "leg.r": P}, "out"),
     ],
     "hits": [{"frame": 8, "bone": "foot.r"}, {"frame": 11, "bone": "foot.r"}, {"frame": 14, "bone": "foot.r"}],
     "data": {"kind": "ground", "total": 34,
              "boxes": [box(0, 8, 10, 5.0, 8, 100, 40, 105), box(1, 11, 13, 6.0, 9, 90, 40, 110), box(2, 14, 15, 5.6, 8, 80, 40, 100)]}},

    # --- down tilt: crouched palm tap to the shin: it trips them ---------------------------------------------------------------
    {"move": "dtilt", "clip": "Darwin_DTilt", "frames": 24,
     "keys": [
         (3, dict(FEET, hips={"at": (0, -0.03, 0), "rot": (16, -8, 0)}, spine={"rot": (12, 0, 0)},
                  **{"arm.r": {"to": (0.16, 0.20, -0.30), "pole": (0, -0.3, -1), "hand": PALM_R}, "arm.l": {"to": (0.20, 0.30, 0.24), "pole": ELBOW_L}}), "out"),
         (6, {"hips": {"at": (0, -0.035, 0), "rot": (20, 6, 0)}, "arm.r": {"to": (0.48, 0.15, -0.10), "pole": (0, 0.3, -1), "hand": PALM_R}}, "in"),
         (12, {"arm.r": {"to": (0.44, 0.16, -0.10), "pole": (0, 0.3, -1), "hand": PALM_R}}),
         (20, {"hips": {"at": (0, 0, 0), "rot": (0, 0, 0)}, "spine": {"rot": (0, 0, 0)}, "arm.r": None, "arm.l": None}, "out"),
     ],
     "hits": [{"frame": 6, "bone": "hand.r"}, {"frame": 6, "bone": "lowerarm.r", "t": 0.5}],
     "data": {"kind": "ground", "total": 24,
              "boxes": [box(0, 6, 8, 4.6, 5, 80, 40, 30, trip=True), box(1, 6, 8, 3.8, 4, 80, 40, 30, trip=True)]}},

    # --- forward smash: 1-Inch Psychic Knuckle (a short punch, a burst of force at the fist) ----------------------------------
    {"move": "fsmash", "clip": "Darwin_FSmash", "frames": 54,
     "keys": [
         (6, dict(FEET, hips={"at": (0, -0.02, 0), "rot": (6, -14, 0)}, chest={"rot": (0, -22, 0)},
                  **{"arm.r": {"to": (0.10, 0.42, -0.26), "pole": ELBOW_R}, "arm.l": {"to": (0.30, 0.46, 0.16), "pole": ELBOW_L, "hand": (0, 0, 40)}}), "out"),
         (14, {"hips": {"at": (0, -0.025, 0), "rot": (6, -16, 0)}, "chest": {"rot": (0, -24, 0)}}),
         (17, {"hips": {"at": (0, -0.03, 0), "rot": (10, 12, 0)}, "chest": {"rot": (0, 20, 0)}, "spine": {"rot": (8, 0, 0)},
               "arm.r": {"to": (0.44, 0.44, -0.08), "pole": ELBOW_R}, "arm.l": {"to": (0.10, 0.42, 0.26), "pole": ELBOW_L}}, "in"),
         (28, {"arm.r": {"to": (0.42, 0.44, -0.08), "pole": ELBOW_R}}),
         (44, {"hips": {"at": (0, 0, 0), "rot": (0, 0, 0)}, "chest": {"rot": (0, 0, 0)}, "spine": {"rot": (0, 0, 0)}, "arm.r": None, "arm.l": None}, "out"),
     ],
     "hits": [{"frame": 17, "bone": "hand.r", "t": 1.0}, {"frame": 17, "bone": "lowerarm.r", "t": 0.6}],
     "data": {"kind": "ground", "total": 54, "charge": {"frame": 12, "max": 60}, "events": [{"f": 17, "t": "fx", "id": "psyBurst", "x": 13, "y": 11, "v": 7}],
              "boxes": [box(0, 17, 19, 7.0, 19, 361, 40, 98), box(1, 17, 19, 5.0, 15, 361, 35, 92)]}},

    # --- up smash: Telekinetic Pillar (both palms thrust up; a column of force rips up in front of him) ------------------------
    {"move": "usmash", "clip": "Darwin_USmash", "frames": 52,
     "keys": [
         (5, dict(FEET, hips={"at": (0, -0.035, 0), "rot": (14, 0, 0)}, spine={"rot": (8, 0, 0)},
                  **{"arm.r": {"to": (0.26, 0.16, -0.12), "pole": ELBOW_R, "hand": (70, 0, 0)}, "arm.l": {"to": (0.26, 0.16, 0.12), "pole": ELBOW_L, "hand": (70, 0, 0)}}), "out"),
         (9, {"hips": {"at": (0, -0.04, 0), "rot": (16, 0, 0)}}),
         (13, {"hips": {"at": (0, 0.0, 0), "rot": (-6, 0, 0)}, "spine": {"rot": (-6, 0, 0)},
               "arm.r": {"to": (0.36, 0.66, -0.13), "pole": ELBOW_R, "hand": (80, 0, 0)}, "arm.l": {"to": (0.36, 0.66, 0.13), "pole": ELBOW_L, "hand": (80, 0, 0)}}, "in"),
         (24, {"hips": {"at": (0, 0.0, 0), "rot": (-5, 0, 0)}}),
         (40, {"hips": {"at": (0, 0, 0), "rot": (0, 0, 0)}, "spine": {"rot": (0, 0, 0)}, "arm.r": None, "arm.l": None}, "out"),
     ],
     "hits": [{"frame": 13, "bone": "hand.r"}],
     "data": {"kind": "ground", "total": 52, "charge": {"frame": 9, "max": 60}, "events": [{"f": 13, "t": "fx", "id": "psyPillar", "x": 9, "y": 0, "v": 26}],
              # the pillar: a column a body length in front of him, rising
              "boxes": [box(0, 13, 15, 5.5, 16, 88, 35, 96, x=9, y=4), box(0, 14, 17, 5.5, 16, 88, 35, 96, x=9, y=12),
                        box(0, 15, 19, 6.0, 14, 90, 35, 92, x=9, y=21), box(0, 13, 17, 5.0, 12, 90, 35, 90)]}},

    # --- down smash: Seismic Meditation Stomp (a wide horse stance, a stomp, a low shockwave out both sides) ------------------
    {"move": "dsmash", "clip": "Darwin_DSmash", "frames": 54,
     "keys": [
         (6, dict(GUARDS(), hips={"at": (0, -0.025, 0), "rot": (4, 0, 0)},
                  **{"leg.l": {"to": (0.0, 0.055, 0.18), "pole": (1, 0.3, 0.5)}, "leg.r": {"to": (0.0, 0.055, -0.16), "pole": (1, 0.3, -0.5)}}), "out"),
         (12, {"hips": {"at": (0, -0.01, 0), "rot": (0, 0, 0)}, "leg.l": {"to": (0.0, 0.05, 0.18), "pole": (1, 0.3, 0.5)}, "leg.r": {"to": (0.0, 0.10, -0.16), "pole": (1, 0.3, -0.5), "foot": (10, 0, 0)},
               "arm.r": {"to": (0.16, 0.56, -0.12), "pole": ELBOW_R, "hand": (0, 0, -70)}, "arm.l": {"to": (0.16, 0.56, 0.12), "pole": ELBOW_L, "hand": (0, 0, 70)}}),
         (15, {"hips": {"at": (0, -0.03, 0), "rot": (6, 0, 0)}, "leg.r": {"to": (0.0, 0.055, -0.16), "pole": (1, 0.3, -0.5), "foot": (0, 0, 0)}, "leg.l": {"to": (0.0, 0.05, 0.18), "pole": (1, 0.3, 0.5)},
               "arm.r": {"to": (0.22, 0.20, -0.26), "pole": (0, -0.4, -1), "hand": PALM_R}, "arm.l": {"to": (0.22, 0.20, 0.26), "pole": (0, -0.4, 1), "hand": PALM_R}}, "in"),
         (28, {"hips": {"at": (0, -0.028, 0)}}),
         (42, {"hips": {"at": (0, 0, 0), "rot": (0, 0, 0)}, "leg.l": P, "leg.r": P, "arm.r": None, "arm.l": None}, "out"),
     ],
     "hits": [{"frame": 15, "bone": "foot.r"}],
     "data": {"kind": "ground", "total": 54, "charge": {"frame": 8, "max": 60}, "events": [{"f": 15, "t": "fx", "id": "psyWave", "x": 0, "y": 0, "v": 12}],
              "boxes": [box(0, 15, 18, 5.5, 15, 30, 35, 92, x=10, y=2.5), box(0, 15, 18, 5.5, 15, 150, 35, 92, x=-10, y=2.5),
                        box(0, 15, 17, 5.0, 13, 80, 35, 85, x=0, y=3)]}},

    # --- neutral air: a psychic barrier flaring out all round him -----------------------------------------------------------
    {"move": "nair", "clip": "Darwin_NAir", "frames": 36, "air": True,
     "keys": [
         (2, {"hips": {"rot": (6, 0, 0)}, "arm.r": {"to": (0.20, 0.42, -0.10), "pole": ELBOW_R}, "arm.l": {"to": (0.20, 0.42, 0.10), "pole": ELBOW_L},
              "leg.r": {"off": (0.04, 0.06, 0)}, "leg.l": {"off": (0.04, 0.06, 0)}}, "out"),
         (5, {"hips": {"rot": (-4, 0, 0)}, "arm.r": {"to": (0.30, 0.46, -0.40), "pole": (0, -1, -0.3)}, "arm.l": {"to": (0.30, 0.46, 0.40), "pole": (0, -1, 0.3)},
              "leg.r": {"off": (0.03, 0.03, -0.04)}, "leg.l": {"off": (0.03, 0.03, 0.04)}}, "in"),
         (14, {}),
         (26, {"hips": {"rot": (0, 0, 0)}, "arm.r": None, "arm.l": None, "leg.r": None, "leg.l": None}, "out"),
     ],
     "hits": [{"frame": 5, "bone": "chest", "t": 0.3}],
     "data": {"kind": "air", "total": 36, "landingLag": 8, "autoCancel": [2, 26], "events": [{"f": 4, "t": "fx", "id": "psyRing", "x": 0, "y": 9, "v": 14}],
              "boxes": [box(0, 4, 7, 11.0, 10, 361, 35, 85), box(0, 8, 14, 9.0, 6, 361, 25, 80)]}},

    # --- forward air: an axe kick, heel coming down (the body leans back to lift the foot first) -------------------------------
    {"move": "fair", "clip": "Darwin_FAir", "frames": 46, "air": True,
     "keys": [
         (4, {"hips": {"rot": (-24, 0, 0)}, "spine": {"rot": (-8, 0, 0)}, "leg.r": {"to": (0.20, 0.32, -0.10), "pole": (0, 1, -0.3), "foot": (-40, 0, 0)},
              "leg.l": {"off": (-0.02, 0.06, 0)}, "arm.r": {"to": (0.08, 0.44, -0.30), "pole": ELBOW_R}, "arm.l": {"to": (0.10, 0.44, 0.30), "pole": ELBOW_L}}, "out"),
         (9, {"hips": {"rot": (-36, 0, 0)}, "spine": {"rot": (-10, 0, 0)}, "leg.r": {"to": (0.14, 0.38, -0.08), "pole": (0, 1, -0.3), "foot": (-30, 0, 0)}}),
         (13, {"hips": {"rot": (10, 0, 0)}, "spine": {"rot": (4, 0, 0)}, "leg.r": {"to": (0.20, 0.14, -0.08), "pole": (0, 1, -0.3), "foot": (20, 0, 0)}}, "in"),
         (22, {"hips": {"rot": (8, 0, 0)}}),
         (36, {"hips": {"rot": (0, 0, 0)}, "spine": {"rot": (0, 0, 0)}, "leg.r": None, "leg.l": None, "arm.r": None, "arm.l": None}, "out"),
     ],
     "hits": [{"frame": 13, "bone": "foot.r"}, {"frame": 13, "bone": "lowerleg.r", "t": 0.4}],
     "data": {"kind": "air", "total": 46, "landingLag": 15, "autoCancel": [3, 36],
              "boxes": [box(0, 13, 14, 5.4, 15, 280, 25, 80, hitlag=1.3), box(1, 13, 14, 4.6, 12, 361, 30, 85),
                        box(0, 15, 18, 4.8, 9, 361, 25, 75)]}},

    # --- back air: a turn in the air and a two-handed psychic elbow behind him ------------------------------------------------
    {"move": "bair", "clip": "Darwin_BAir", "frames": 40, "air": True,
     "keys": [
         (4, {"hips": {"rot": (0, 18, 0)}, "chest": {"rot": (0, 16, 0)}, "arm.r": {"to": (0.30, 0.50, -0.14), "pole": ELBOW_R},
              "arm.l": {"to": (0.30, 0.50, 0.14), "pole": ELBOW_L}}, "out"),
         (8, {"hips": {"rot": (-10, -10, 0)}, "chest": {"rot": (0, -28, 0)},
              "arm.r": {"to": (0.02, 0.50, -0.10), "pole": (-1, 0.1, -0.2)}, "arm.l": {"to": (0.14, 0.46, 0.24), "pole": (-1, -0.4, 0.6)}}, "in"),
         (16, {"hips": {"rot": (-8, -8, 0)}}),
         (30, {"hips": {"rot": (0, 0, 0)}, "chest": {"rot": (0, 0, 0)}, "arm.r": None, "arm.l": None}, "out"),
     ],
     "hits": [{"frame": 8, "bone": "lowerarm.r", "t": 0.0}, {"frame": 8, "bone": "lowerarm.l", "t": 0.0}],
     "data": {"kind": "air", "total": 40, "landingLag": 12, "autoCancel": [2, 30], "events": [{"f": 8, "t": "fx", "id": "psyBurst", "x": -8, "y": 11, "v": 5}],
              "boxes": [box(0, 8, 11, 6.0, 14, 361, 30, 100), box(1, 8, 11, 5.4, 13, 361, 30, 98)]}},

    # --- up air: leaning back, both palms thrust up, a cone of ripples above him -----------------------------------------------
    {"move": "uair", "clip": "Darwin_UAir", "frames": 38, "air": True,
     "keys": [
         (3, {"hips": {"rot": (-16, 0, 0)}, "arm.r": {"to": (0.18, 0.40, -0.14), "pole": ELBOW_R, "hand": (70, 0, 0)},
              "arm.l": {"to": (0.18, 0.40, 0.14), "pole": ELBOW_L, "hand": (70, 0, 0)}, "leg.r": {"off": (0.04, 0.07, 0)}, "leg.l": {"off": (0.02, 0.05, 0)}}, "out"),
         (7, {"hips": {"rot": (-30, 0, 0)}, "spine": {"rot": (-10, 0, 0)}, "arm.r": {"to": (0.34, 0.68, -0.12), "pole": ELBOW_R, "hand": (80, 0, 0)},
              "arm.l": {"to": (0.34, 0.68, 0.12), "pole": ELBOW_L, "hand": (80, 0, 0)}}, "in"),
         (14, {}),
         (28, {"hips": {"rot": (0, 0, 0)}, "spine": {"rot": (0, 0, 0)}, "arm.r": None, "arm.l": None, "leg.r": None, "leg.l": None}, "out"),
     ],
     "hits": [{"frame": 7, "bone": "hand.r"}],
     "data": {"kind": "air", "total": 38, "landingLag": 10, "autoCancel": [2, 28], "events": [{"f": 7, "t": "fx", "id": "psyRing", "x": 1, "y": 25, "v": 7}, {"f": 9, "t": "fx", "id": "psyRing", "x": 1, "y": 31, "v": 10}],
              "boxes": [box(0, 7, 10, 6.0, 11, 88, 35, 100), box(0, 8, 12, 7.0, 8, 90, 30, 95, x=1, y=30)]}},

    # --- down air: legs crossed, meditating; a stall in the air, then a drop with a shockwave under him -------------------------
    {"move": "dair", "clip": "Darwin_DAir", "frames": 50, "air": True,
     "keys": [
         (6, {"hips": {"rot": (-4, 0, 0)}, "leg.r": {"to": (0.12, 0.12, 0.04), "pole": (1, 0.6, -0.6), "foot": (0, 0, 30)},
              "leg.l": {"to": (0.12, 0.10, -0.02), "pole": (1, 0.6, 0.6), "foot": (0, 0, -30)},
              "arm.r": {"to": (0.14, 0.22, -0.16), "pole": ELBOW_R, "hand": (60, 0, 0)}, "arm.l": {"to": (0.14, 0.22, 0.16), "pole": ELBOW_L, "hand": (60, 0, 0)}}, "inout"),
         (38, {}),
         (48, {"hips": {"rot": (0, 0, 0)}, "leg.r": None, "leg.l": None, "arm.r": None, "arm.l": None}, "out"),
     ],
     "hits": [{"frame": 12, "bone": "hips"}],
     "data": {"kind": "air", "total": 50, "landingLag": 20, "autoCancel": [1, 1],
              "events": [{"f": 1, "t": "vel", "x": 0, "y": 0}, {"f": 1, "t": "gravity", "v": 0}, {"f": 10, "t": "vel", "y": -3.4},
                         {"f": 10, "t": "gravity", "v": 1.4}, {"f": 38, "t": "gravity", "v": 1},
                         {"f": 2, "t": "fx", "id": "psyRing", "x": 0, "y": 9, "v": 9}, {"f": 10, "t": "fx", "id": "psyRing", "x": 0, "y": -1, "v": 9}],
              "boxes": [box(0, 10, 36, 6.5, 11, 280, 30, 70, x=0, y=-1)]}},
]

# --- states: idle, walk, run (and dash), jump squat, air, fall, landing ----------------------------------------------------
# "travel" is the ground a walk / run loop covers (metres): apply.py makes it the clip's stride, so the feet keep to the floor.
import math
from loco import gait, idle, TAU

STATES = [
    {"move": "idle", "state": ["idle"], "clip": "Darwin_Idle", "frames": 91, "loop": True,
     "keys": idle(90, breathe=0.006, sway=1.5, arm=0.03, extra=lambda p: {
         # the raised fists never stop: they bob with his breath and roll forward and back out of step
         "arm.r": {"off": (0.02 * math.sin(TAU * p), 0.03 * (0.5 - 0.5 * math.cos(TAU * p)), 0)},
         "arm.l": {"off": (0.02 * math.sin(TAU * p + 2.2), 0.03 * (0.5 - 0.5 * math.cos(TAU * p + 2.2)), 0)}})},
    # (a light, springy walk and a low bounding run: "travel" is a loop's ground in metres, the game advancing the clip by
    # the distance he goes, so the feet keep to the floor)
    {"move": "walk", "state": ["walk"], "clip": "Darwin_Walk", "frames": 29, "loop": True, "travel": 0.14 / 0.26,
     "keys": gait(28, stride=0.14, duty=0.26, lift=0.045, drop=0.012, bob=0.012, lean=7, yaw=7, arm_swing=0.12,
                  low_at="stance")},
    {"move": "run", "state": ["run", "dash"], "clip": "Darwin_Run", "frames": 19, "loop": True, "travel": 0.16 / 0.14,
     "keys": gait(18, stride=0.16, duty=0.14, lift=0.06, drop=0.015, bob=0.025, lean=16, yaw=10, arm_swing=0.2,
                  arm_lift=-0.05, low_at="stance")},  # (the fists pump well forward and back, a little lower than his guard)
    {"move": "jumpSquat", "state": ["jumpSquat"], "clip": "Darwin_JumpSquat", "frames": 10,
     "keys": [(4, dict(FEET, hips={"at": (0, -0.045, 0), "rot": (12, 0, 0)}, chest={"rot": (4, 0, 0)},
                       **{"arm.r": {"off": (-0.08, -0.10, -0.02)}, "arm.l": {"off": (-0.08, -0.10, 0.02)}}), "out"),
              (5, {}),
              (9, {"hips": {"at": (0, 0.012, 0), "rot": (-4, 0, 0)}, "chest": {"rot": (-3, 0, 0)},
                   "leg.r": {"off": (0, 0.012, 0), "foot": (22, 0, 0)}, "leg.l": {"off": (0, 0.012, 0), "foot": (22, 0, 0)},
                   "arm.r": {"off": (0.06, 0.15, -0.03)}, "arm.l": {"off": (0.06, 0.15, 0.03)}}, "in")]},
    {"move": "air", "state": ["air"], "clip": "Darwin_Air", "frames": 49, "loop": True, "air": True,
     "keys": [(0, {"hips": {"rot": (-4, 0, 0)}, "leg.r": {"off": (0.05, 0.08, 0)}, "leg.l": {"off": (-0.03, 0.045, 0)},
                   "arm.r": {"off": (0.05, 0.13, -0.03)}, "arm.l": {"off": (0.02, 0.09, 0.05)}}, "inout"),
              (12, {"arm.r": {"off": (0.02, 0.09, -0.06)}, "arm.l": {"off": (0.05, 0.13, 0.02)}}, "inout"),
              (24, {"hips": {"rot": (-2, 0, 0)}, "leg.r": {"off": (0.055, 0.09, 0)}, "leg.l": {"off": (-0.025, 0.055, 0)},
                    "arm.r": {"off": (0.04, 0.12, -0.02)}, "arm.l": {"off": (0.01, 0.08, 0.06)}}, "inout"),
              (36, {"arm.r": {"off": (0.01, 0.08, -0.06)}, "arm.l": {"off": (0.04, 0.12, 0.03)}}, "inout")]},
    {"move": "fall", "state": ["fall"], "clip": "Darwin_Fall", "frames": 37, "loop": True, "air": True,
     "keys": [(0, {"hips": {"rot": (5, 0, 0)}, "leg.r": {"off": (0.02, 0.025, 0), "foot": (15, 0, 0)},
                   "leg.l": {"off": (-0.03, 0.035, 0), "foot": (10, 0, 0)},
                   "arm.r": {"off": (0.02, 0.15, -0.05)}, "arm.l": {"off": (-0.03, 0.10, 0.03)}}, "inout"),
              (9, {"arm.r": {"off": (-0.02, 0.11, -0.07)}, "arm.l": {"off": (0.02, 0.15, 0.05)}}, "inout"),
              (18, {"hips": {"rot": (6, 0, 0)}, "arm.r": {"off": (-0.03, 0.10, -0.03)}, "arm.l": {"off": (0.02, 0.15, 0.05)}}, "inout"),
              (27, {"arm.r": {"off": (0.02, 0.15, -0.05)}, "arm.l": {"off": (-0.02, 0.11, 0.07)}}, "inout")]},
    {"move": "land", "state": ["land"], "clip": "Darwin_Land", "frames": 16,
     "keys": [(0, dict(FEET, hips={"at": (0, -0.025, 0), "rot": (6, 0, 0)})),
              (3, {"hips": {"at": (0, -0.05, 0), "rot": (14, 0, 0)}, "chest": {"rot": (4, 0, 0)},
                   "arm.r": {"off": (0.05, -0.09, -0.02)}, "arm.l": {"off": (0.05, -0.09, 0.02)}}, "out")]},
]
# --- grabs, holds, throws, getting up, the ledge, specials (Phase B) --------------------------------------------------
# Darwin grabs with one hand and his mind: the open palm out, the other hand at his temple, the opponent pulled in
# ("reel") and held floating in front of him. Lying down he's on his front, hands in a push-up; any move out of it goes
# through the push-up key (hips about 50 degrees, hands under the shoulders) first.
PALM_L = (-70, 0, 0)
FOCUS_L = {"to": (0.20, 0.56, 0.16), "pole": ELBOW_L, "hand": (0, 0, 40)}   # the left hand up by his jaw, concentrating
LIE = {"hips": {"at": (0, -0.11, 0), "rot": (82, 0, 0)}, "spine": {"rot": (4, 0, 0)}, "chest": {"rot": (0, 0, 0)},
       "leg.r": {"to": (-0.18, 0.05, -0.09), "pole": (0, -1, 0), "foot": (75, 0, 0)},
       "leg.l": {"to": (-0.18, 0.05, 0.09), "pole": (0, -1, 0), "foot": (75, 0, 0)},
       "arm.r": {"to": (0.52, 0.04, -0.26), "pole": (-1, 1, -0.5)}, "arm.l": {"to": (0.52, 0.04, 0.26), "pole": (-1, 1, 0.5)}}
PUSHUP = {"hips": {"at": (0, -0.08, 0), "rot": (50, 0, 0)}, "spine": {"rot": (0, 0, 0)},
          "arm.r": {"to": (0.28, 0.08, -0.22), "pole": (-1, 0, -1)}, "arm.l": {"to": (0.28, 0.08, 0.22), "pole": (-1, 0, 1)},
          "leg.r": {"to": (-0.16, 0.05, -0.09), "pole": (0.3, -1, 0), "foot": (70, 0, 0)}, "leg.l": {"to": (-0.16, 0.05, 0.09), "pole": (0.3, -1, 0), "foot": (70, 0, 0)}}
STAND = {"hips": {"at": (0, 0, 0), "rot": (0, 0, 0)}, "spine": {"rot": (0, 0, 0)}, "chest": {"rot": (0, 0, 0)},
         "leg.r": P, "leg.l": P, "arm.r": None, "arm.l": None}
HOLD = dict(FEET, **{"arm.r": {"to": (0.42, 0.46, -0.12), "pole": ELBOW_R, "hand": PALM_R}, "arm.l": FOCUS_L,
                     "chest": {"rot": (0, 6, 0)}, "hips": {"rot": (0, 0, 0), "at": (0, 0, 0)}})
HANG = {"hips": {"at": (0, 0.0, 0), "rot": (-6, 0, 0)},
        "arm.r": {"to": (0.34, 0.68, -0.18), "pole": (0, -1, -1), "hand": (60, 0, 0)},
        "arm.l": {"to": (0.34, 0.68, 0.18), "pole": (0, -1, 1), "hand": (60, 0, 0)},
        "leg.r": {"off": (0.02, 0.03, 0), "foot": (25, 0, 0)}, "leg.l": {"off": (-0.02, 0.05, 0), "foot": (20, 0, 0)}}
MEDITATE = {"leg.r": {"to": (0.12, 0.12, 0.04), "pole": (1, 0.6, -0.6), "foot": (0, 0, 30)},
            "leg.l": {"to": (0.12, 0.10, -0.02), "pole": (1, 0.6, 0.6), "foot": (0, 0, -30)}}


def held(frames, pose):
    return [(0, pose), (frames - 1, pose)]


def fx(f, kind, x=0, y=0, v=0):
    return {"f": f, "t": "fx", "id": kind, "x": x, "y": y, "v": v}


def hold_path(*keys):
    return [{"f": f, "x": x, "y": y, "vh": -0.5} for f, x, y in keys]


EXTRA_STATES = [
    {"move": "lie", "state": ["lie"], "clip": "Darwin_Lie", "frames": 61, "loop": True, "air": True,
     "keys": [(0, LIE), (30, dict(LIE, hips={"at": (0, -0.105, 0), "rot": (82, 0, 0)}))]},
    {"move": "lieDown", "state": ["lieDown"], "clip": "Darwin_LieDown", "frames": 27, "air": True,
     "keys": [(0, {}), (8, {"hips": {"at": (0, -0.02, 0), "rot": (40, 0, 0)}, "arm.r": {"to": (0.32, 0.26, -0.22), "pole": (-1, 0, -0.5)},
                            "arm.l": {"to": (0.32, 0.26, 0.22), "pole": (-1, 0, 0.5)}}, "in"),
              (14, dict(LIE, hips={"at": (0, -0.10, 0), "rot": (84, 0, 0)}), "in"), (18, dict(LIE, hips={"at": (0, -0.095, 0), "rot": (80, 0, 0)})),
              (26, LIE)]},
    {"move": "getUp", "state": ["getUp"], "clip": "Darwin_GetUp", "frames": 27, "air": True,
     "keys": [(0, LIE), (8, PUSHUP),
              (16, {"hips": {"at": (0, -0.04, 0), "rot": (16, 0, 0)}, "leg.r": P, "leg.l": P, "arm.r": None, "arm.l": None}, "out"),
              (26, STAND)]},
    {"move": "grabHold", "state": ["grabHold"], "clip": "Darwin_GrabHold", "frames": 41, "loop": True,
     "keys": [(0, HOLD), (20, dict(HOLD, **{"arm.r": {"to": (0.41, 0.48, -0.12), "pole": ELBOW_R, "hand": PALM_R}}))]},
    {"move": "hang", "state": ["hang", "ledgeWait"], "clip": "Darwin_Hang", "frames": 41, "loop": True, "air": True,
     "keys": [(0, HANG), (20, dict(HANG, **{"leg.r": {"off": (0.03, 0.04, 0), "foot": (22, 0, 0)}, "leg.l": {"off": (-0.01, 0.06, 0), "foot": (24, 0, 0)}}))]},
]

MORE_MOVES = [
    # --- grabs ---------------------------------------------------------------------------------------------------------------
    # standing (and pivot): the palm thrust out, a telekinetic pull that reels them in from further off
    {"move": "grab", "clip": "Darwin_Grab", "frames": 36,
     "keys": [(0, FEET), (3, {"arm.r": {"to": (0.16, 0.44, -0.20), "pole": ELBOW_R, "hand": PALM_R}, "arm.l": FOCUS_L}, "out"),
              (7, {"chest": {"rot": (0, 10, 0)}, "hips": {"rot": (4, 0, 0)}, "arm.r": {"to": (0.46, 0.46, -0.12), "pole": ELBOW_R, "hand": PALM_R}}, "in"),
              (14, {"arm.r": {"to": (0.44, 0.46, -0.12), "pole": ELBOW_R, "hand": PALM_R}}),
              (28, {"chest": {"rot": (0, 0, 0)}, "hips": {"rot": (0, 0, 0)}, "arm.r": None, "arm.l": None})],
     "hits": [{"frame": 7, "bone": "hand.r"}],
     "data": {"kind": "grab", "total": 36, "reel": 8, "events": [fx(7, "psyRing", 14, 10, 5)],
              "boxes": [box(0, 7, 8, 4.4, 0, 0, 0, 0, type="grab"), box(0, 7, 8, 4.4, 0, 0, 0, 0, type="grab", x=15, y=10)]}},
    # dash: a low judo lunge, both hands at the shoulder
    {"move": "dashGrab", "clip": "Darwin_DashGrab", "frames": 42,
     "keys": [(0, FEET), (4, {"hips": {"at": (0, -0.02, 0), "rot": (10, 0, 0)}, "arm.r": {"to": (0.20, 0.40, -0.20), "pole": ELBOW_R},
                              "arm.l": {"to": (0.20, 0.42, 0.20), "pole": ELBOW_L}}, "out"),
              (9, {"hips": {"at": (0, -0.02, 0), "rot": (18, 0, 0)}, "spine": {"rot": (6, 0, 0)},
                   "leg.r": {"to": (0.12, 0.11, -0.09), "pole": (1, 0.5, -0.2)}, "leg.l": {"to": (-0.10, 0.08, 0.09), "pole": (1, 0.5, 0.2)},
                   "arm.r": {"to": (0.48, 0.42, -0.12), "pole": ELBOW_R}, "arm.l": {"to": (0.48, 0.46, 0.10), "pole": ELBOW_L}}, "in"),
              (16, {"arm.r": {"to": (0.46, 0.42, -0.12), "pole": ELBOW_R}, "arm.l": {"to": (0.46, 0.46, 0.10), "pole": ELBOW_L}}),
              (32, {"hips": {"at": (0, 0, 0), "rot": (0, 0, 0)}, "spine": {"rot": (0, 0, 0)}, "leg.r": P, "leg.l": P, "arm.r": None, "arm.l": None}, "out")],
     "hits": [{"frame": 9, "bone": "hand.r"}, {"frame": 9, "bone": "hand.l"}],
     "data": {"kind": "grab", "total": 42, "slide": True,
              "boxes": [box(0, 9, 10, 4.4, 0, 0, 0, 0, type="grab"), box(1, 9, 10, 4.0, 0, 0, 0, 0, type="grab")]}},
    # (the pivot grab: the standing grab, see ALIASES)

    # --- pummel: a psychic pulse into the forehead, from the held palm ----------------------------------------------------
    {"move": "pummel", "clip": "Darwin_Pummel", "frames": 16,
     "keys": [(0, HOLD), (2, {"arm.r": {"to": (0.36, 0.46, -0.12), "pole": ELBOW_R, "hand": PALM_R}}, "out"),
              (4, {"arm.r": {"to": (0.46, 0.48, -0.12), "pole": ELBOW_R, "hand": PALM_R}, "chest": {"rot": (4, 8, 0)}}, "in"),
              (15, HOLD)],
     "hits": [], "data": {"kind": "pummel", "total": 16, "pummel": {"frame": 4, "dmg": 1.6}, "events": [fx(4, "psyBurst", 9, 16, 3)]}},

    # --- throws (the opponent floats where his palm holds them) ------------------------------------------------------------
    # forward: one finger flicks them away
    {"move": "fthrow", "clip": "Darwin_FThrow", "frames": 34,
     "keys": [(0, HOLD), (6, {"arm.r": {"to": (0.30, 0.50, -0.14), "pole": ELBOW_R, "hand": (-30, 0, 0)}, "chest": {"rot": (0, -6, 0)}}, "out"),
              (10, {"arm.r": {"to": (0.47, 0.48, -0.12), "pole": ELBOW_R, "hand": (-80, 0, 0)}, "chest": {"rot": (0, 10, 0)}}, "in"),
              (24, {"chest": {"rot": (0, 0, 0)}, "arm.r": None, "arm.l": None})],
     "hits": [], "data": {"kind": "throw", "total": 34, "hold": hold_path((1, 9, 10), (6, 8, 10.5), (10, 10, 10)),
                          "events": [fx(10, "psyBurst", 11, 10, 6)],
                          "throw": {"frame": 10, "dmg": 8, "angle": 30, "bkb": 70, "kbg": 58, "releaseX": 11, "releaseY": 9}}},
    # back: an aikido turn, swinging them round behind him and off
    {"move": "bthrow", "clip": "Darwin_BThrow", "frames": 40,
     "keys": [(0, HOLD), (6, {"hips": {"rot": (0, 6, 0)}, "chest": {"rot": (0, 20, 0)}, "arm.r": {"to": (0.40, 0.40, -0.18), "pole": ELBOW_R, "hand": PALM_R},
                              "arm.l": {"to": (0.36, 0.42, 0.04), "pole": ELBOW_L}}, "out"),
              (14, {"hips": {"rot": (0, -12, 0)}, "chest": {"rot": (0, -24, 0)}, "arm.r": {"to": (0.10, 0.36, -0.36), "pole": (0, -1, -0.5), "hand": PALM_R},
                    "arm.l": {"to": (0.14, 0.38, 0.30), "pole": ELBOW_L}}, "in"),
              (22, {}), (32, {"hips": {"rot": (0, 0, 0)}, "chest": {"rot": (0, 0, 0)}, "arm.r": None, "arm.l": None})],
     "hits": [], "data": {"kind": "throw", "total": 40, "hold": hold_path((1, 9, 10), (6, 8, 13), (10, 2, 17), (14, -9, 10)),
                          "throw": {"frame": 14, "dmg": 10, "angle": 135, "bkb": 62, "kbg": 70, "releaseX": -10, "releaseY": 10}}},
    # up: lifted up off the floor by his mind, then a palm thrust sends them up
    {"move": "uthrow", "clip": "Darwin_UThrow", "frames": 40,
     "keys": [(0, HOLD), (8, {"hips": {"at": (0, -0.02, 0), "rot": (6, 0, 0)}, "arm.r": {"to": (0.36, 0.52, -0.14), "pole": ELBOW_R, "hand": (40, 0, 0)}}),
              (13, {"hips": {"at": (0, -0.035, 0), "rot": (10, 0, 0)}, "arm.r": {"to": (0.26, 0.30, -0.14), "pole": ELBOW_R, "hand": (70, 0, 0)}}, "out"),
              (16, {"hips": {"at": (0, 0.0, 0), "rot": (-4, 0, 0)}, "arm.r": {"to": (0.36, 0.66, -0.13), "pole": ELBOW_R, "hand": (80, 0, 0)}}, "in"),
              (30, {"hips": {"at": (0, 0, 0), "rot": (0, 0, 0)}, "arm.r": None, "arm.l": None, "chest": {"rot": (0, 0, 0)}})],
     "hits": [], "data": {"kind": "throw", "total": 40, "hold": hold_path((1, 9, 10), (8, 8.5, 15), (13, 8, 17), (16, 7, 22)),
                          "events": [fx(16, "psyBurst", 7, 18, 6)],
                          "throw": {"frame": 16, "dmg": 8, "angle": 88, "bkb": 68, "kbg": 58, "releaseX": 7, "releaseY": 20}}},
    # down: pinned to the floor under his palm, bouncing back up in reach
    {"move": "dthrow", "clip": "Darwin_DThrow", "frames": 40,
     "keys": [(0, HOLD), (6, {"arm.r": {"to": (0.40, 0.56, -0.14), "pole": ELBOW_R, "hand": (-60, 0, 0)}}, "out"),
              (12, {"hips": {"at": (0, -0.04, 0), "rot": (16, 0, 0)}, "spine": {"rot": (6, 0, 0)},
                    "arm.r": {"to": (0.40, 0.18, -0.14), "pole": (0, -0.3, -1), "hand": (-90, 0, 0)}}, "in"),
              (20, {}), (32, {"hips": {"at": (0, 0, 0), "rot": (0, 0, 0)}, "spine": {"rot": (0, 0, 0)}, "arm.r": None, "arm.l": None, "chest": {"rot": (0, 0, 0)}})],
     "hits": [], "data": {"kind": "throw", "total": 40,
                          "hold": [{"f": 1, "x": 9, "y": 10, "vh": -0.5}, {"f": 6, "x": 9, "y": 12, "vh": -0.5}, {"f": 12, "x": 9, "y": 0.5, "vh": 0}],
                          "events": [fx(12, "psyWave", 0, 0, 8)],
                          "throw": {"frame": 13, "dmg": 6, "angle": 80, "bkb": 55, "kbg": 34, "releaseX": 9, "releaseY": 1}}},

    # --- get-up attacks (all from lying on his front, through the push-up) ---------------------------------------------------
    # face up: he floats up upright and his legs sweep out in front and behind
    {"move": "getupAttack", "clip": "Darwin_GetupAttack", "frames": 50, "air": True,
     "keys": [(0, LIE), (8, PUSHUP),
              (14, {"hips": {"at": (0, 0.06, 0), "rot": (0, 0, 0)}, "spine": {"rot": (0, 0, 0)}, "arm.r": {"to": (0.20, 0.30, -0.30), "pole": ELBOW_R, "hand": (-80, 0, 0)},
                    "arm.l": {"to": (0.20, 0.30, 0.30), "pole": ELBOW_L, "hand": (-80, 0, 0)},
                    "leg.r": {"to": (0.04, 0.22, -0.09), "pole": (1, 0.3, 0)}, "leg.l": {"to": (0.02, 0.22, 0.09), "pole": (1, 0.3, 0)}}, "out"),
              (18, {"leg.r": {"to": (0.24, 0.18, -0.09), "pole": (0, 1, -0.2), "foot": (-50, 0, 0)}, "leg.l": {"to": (-0.18, 0.20, 0.09), "pole": (0, 1, 0.2), "foot": (40, 0, 0)}}, "in"),
              (24, {}), (32, {"hips": {"at": (0, -0.02, 0), "rot": (6, 0, 0)}, "leg.r": P, "leg.l": P}, "in"), (42, dict(STAND))],
     "hits": [{"frame": 18, "bone": "foot.r", "t": 0.8}, {"frame": 18, "bone": "foot.l", "t": 0.8}],
     "data": {"kind": "ground", "total": 50, "intangible": [1, 20],
              "boxes": [box(0, 18, 20, 4.8, 7, 361, 50, 50), box(1, 18, 20, 4.8, 7, 361, 50, 50)]}},
    # face down: up onto a knee and a pulse of force out all round him
    {"move": "getupAttackDown", "clip": "Darwin_GetupAttackDown", "frames": 50, "air": True,
     "keys": [(0, LIE), (8, PUSHUP),
              (14, {"hips": {"at": (0, -0.05, 0), "rot": (14, 0, 0)}, "spine": {"rot": (0, 0, 0)},
                    "leg.r": {"to": (0.10, 0.05, -0.09), "pole": (1, 0.6, 0)}, "leg.l": {"to": (-0.10, 0.05, 0.09), "pole": (1, 0.2, 0)},
                    "arm.r": {"to": (0.16, 0.36, -0.10), "pole": ELBOW_R, "hand": (0, 0, -60)}, "arm.l": {"to": (0.16, 0.36, 0.10), "pole": ELBOW_L, "hand": (0, 0, 60)}}, "out"),
              (18, {"hips": {"at": (0, -0.04, 0), "rot": (6, 0, 0)}, "arm.r": {"to": (0.30, 0.40, -0.40), "pole": (0, -1, -0.3), "hand": PALM_R},
                    "arm.l": {"to": (0.30, 0.40, 0.40), "pole": (0, -1, 0.3), "hand": PALM_R}}, "in"),
              (26, {}), (40, dict(STAND), "out")],
     "hits": [{"frame": 18, "bone": "chest", "t": 0.3}],
     "data": {"kind": "ground", "total": 50, "intangible": [1, 20], "events": [fx(18, "psyRing", 0, 7, 13)],
              "boxes": [box(0, 18, 21, 11.0, 7, 361, 50, 50)]}},
    # after a trip: a low crouch, palms struck out in front and behind
    {"move": "getupAttackTrip", "clip": "Darwin_GetupAttackTrip", "frames": 46, "air": True,
     "keys": [(0, LIE), (8, PUSHUP),
              (13, {"hips": {"at": (0, -0.06, 0), "rot": (20, 0, 0)}, "spine": {"rot": (4, 0, 0)},
                    "leg.r": {"to": (0.06, 0.05, -0.12), "pole": (1, 0.4, -0.3)}, "leg.l": {"to": (-0.06, 0.05, 0.12), "pole": (1, 0.4, 0.3)},
                    "arm.r": {"to": (0.46, 0.20, -0.16), "pole": (0, -0.3, -1), "hand": PALM_R}, "arm.l": {"to": (0.20, 0.30, 0.22), "pole": ELBOW_L}}, "in"),
              (17, {"hips": {"at": (0, -0.06, 0), "rot": (12, 0, 0)}, "chest": {"rot": (0, 20, 0)},
                    "arm.r": {"to": (0.20, 0.30, -0.22), "pole": ELBOW_R}, "arm.l": {"to": (0.10, 0.22, 0.34), "pole": (0, -1, 0.6), "hand": (0, 0, 60)}}, "in"),
              (26, {"hips": {"at": (0, -0.03, 0), "rot": (8, 0, 0)}, "leg.r": P, "leg.l": P, "arm.r": None, "arm.l": None, "spine": {"rot": (0, 0, 0)},
                    "chest": {"rot": (0, 0, 0)}}, "out"),
              (36, dict(STAND))],
     "hits": [{"frame": 13, "bone": "hand.r"}],
     "data": {"kind": "ground", "total": 46, "intangible": [1, 18],
              "events": [fx(13, "psyBurst", 10, 4, 4), fx(17, "psyBurst", -10, 4, 4)],
              "boxes": [box(0, 13, 14, 4.6, 5, 361, 40, 40), box(0, 17, 18, 4.6, 5, 361, 40, 40, x=-10, y=4)]}},

    # --- ledge attack: up over the ledge into a wide stance, a palm slapped down sends force along the floor -----------------
    {"move": "ledgeAttack", "clip": "Darwin_LedgeAttack", "frames": 55, "air": True,
     "keys": [(0, HANG), (10, {"hips": {"at": (0, -0.02, 0), "rot": (14, 0, 0)}, "arm.r": {"to": (0.30, 0.30, -0.22), "pole": ELBOW_R},
                               "arm.l": {"to": (0.30, 0.30, 0.22), "pole": ELBOW_L}, "leg.r": P, "leg.l": P}, "out"),
              (16, {"hips": {"at": (0, -0.025, 0), "rot": (6, 0, 0)}, "leg.l": {"to": (0.0, 0.05, 0.18), "pole": (1, 0.3, 0.5)},
                    "leg.r": {"to": (0.0, 0.05, -0.16), "pole": (1, 0.3, -0.5)},
                    "arm.r": {"to": (0.20, 0.52, -0.14), "pole": ELBOW_R, "hand": (-40, 0, 0)}, "arm.l": FOCUS_L}, "out"),
              (21, {"hips": {"at": (0, -0.02, 0), "rot": (14, 0, 0)}, "spine": {"rot": (8, 0, 0)},
                    "arm.r": {"to": (0.38, 0.18, -0.16), "pole": (0, -0.3, -1), "hand": (-90, 0, 0)}}, "in"),
              (30, {}), (44, dict(STAND), "out")],
     "hits": [{"frame": 21, "bone": "hand.r"}],
     "data": {"kind": "ground", "total": 55, "intangible": [1, 21], "events": [fx(21, "psyWave", 4, 0, 12)],
              "boxes": [box(0, 21, 24, 6.0, 9, 45, 90, 20, x=10, y=3), box(0, 21, 24, 5.0, 8, 45, 90, 20)]}},

    # --- specials ---------------------------------------------------------------------------------------------------------------
    # neutral: Telekinetic Gravity Slam. A psychic grip out in front catches whoever's there and holds them floating; the
    # stick then picks the slam (the "grip:nspecial" throws in CHAR's gearMoves: down slams them, up and the sides launch)
    {"move": "nspecial", "clip": "Darwin_NSpecial", "frames": 46, "air": True,
     "keys": [(0, {}), (5, {"chest": {"rot": (0, -8, 0)}, "arm.r": {"to": (0.20, 0.40, -0.22), "pole": ELBOW_R, "hand": PALM_R}, "arm.l": FOCUS_L}, "out"),
              (11, {"chest": {"rot": (0, 10, 0)}, "arm.r": {"to": (0.47, 0.48, -0.12), "pole": ELBOW_R, "hand": PALM_R}}, "in"),
              (22, {"arm.r": {"to": (0.46, 0.47, -0.12), "pole": ELBOW_R, "hand": PALM_R}}),
              (36, {"chest": {"rot": (0, 0, 0)}, "arm.r": None, "arm.l": None})],
     "hits": [{"frame": 11, "bone": "hand.r"}],
     "data": {"kind": "special", "total": 46, "airDrift": 0.4, "landingLag": 12, "commandGrab": {"air": True},
              "events": [{"f": 1, "t": "fallCap", "v": 0.4}, fx(11, "psyRing", 13, 10, 7), fx(14, "psyRing", 13, 10, 5)],
              "boxes": [box(0, 11, 16, 6.0, 0, 0, 0, 0, type="grab", x=13, y=10), box(0, 11, 16, 4.4, 0, 0, 0, 0, type="grab")]}},
    # the slams: forward and back fling them, up hurls them skyward, down slams them into the floor
    {"move": "gsFThrow", "clip": "Darwin_GSFThrow", "frames": 40,
     "keys": [(0, HOLD), (8, {"chest": {"rot": (0, -10, 0)}, "arm.r": {"to": (0.24, 0.48, -0.20), "pole": ELBOW_R, "hand": PALM_R}}, "out"),
              (12, {"chest": {"rot": (0, 14, 0)}, "hips": {"rot": (6, 0, 0)}, "arm.r": {"to": (0.48, 0.46, -0.10), "pole": ELBOW_R, "hand": PALM_R}}, "in"),
              (30, {"chest": {"rot": (0, 0, 0)}, "hips": {"rot": (0, 0, 0)}, "arm.r": None, "arm.l": None})],
     "hits": [], "data": {"kind": "throw", "total": 40, "hold": hold_path((1, 9, 10), (8, 6, 12), (12, 12, 11)),
                          "events": [fx(12, "psyBurst", 12, 11, 8)],
                          "throw": {"frame": 12, "dmg": 11, "angle": 38, "bkb": 60, "kbg": 82, "releaseX": 12, "releaseY": 10}}},
    {"move": "gsBThrow", "clip": "Darwin_GSBThrow", "frames": 42,
     "keys": [(0, HOLD), (8, {"hips": {"rot": (0, 6, 0)}, "chest": {"rot": (0, 20, 0)}, "arm.r": {"to": (0.40, 0.56, -0.16), "pole": ELBOW_R, "hand": (40, 0, 0)}}, "out"),
              (14, {"hips": {"rot": (0, -12, 0)}, "chest": {"rot": (0, -24, 0)}, "arm.r": {"to": (0.10, 0.40, -0.36), "pole": (0, -1, -0.5), "hand": PALM_R}}, "in"),
              (32, {"hips": {"rot": (0, 0, 0)}, "chest": {"rot": (0, 0, 0)}, "arm.r": None, "arm.l": None})],
     "hits": [], "data": {"kind": "throw", "total": 42, "hold": hold_path((1, 9, 10), (8, 6, 20), (14, -12, 12)),
                          "events": [fx(14, "psyBurst", -12, 12, 8)],
                          "throw": {"frame": 14, "dmg": 12, "angle": 140, "bkb": 58, "kbg": 84, "releaseX": -12, "releaseY": 11}}},
    {"move": "gsUThrow", "clip": "Darwin_GSUThrow", "frames": 42,
     "keys": [(0, HOLD), (8, {"hips": {"at": (0, -0.03, 0), "rot": (10, 0, 0)}, "arm.r": {"to": (0.28, 0.30, -0.14), "pole": ELBOW_R, "hand": (70, 0, 0)}}, "out"),
              (13, {"hips": {"at": (0, 0.0, 0), "rot": (-6, 0, 0)}, "arm.r": {"to": (0.36, 0.66, -0.13), "pole": ELBOW_R, "hand": (80, 0, 0)},
                    "arm.l": {"to": (0.36, 0.66, 0.13), "pole": ELBOW_L, "hand": (80, 0, 0)}}, "in"),
              (32, {"hips": {"at": (0, 0, 0), "rot": (0, 0, 0)}, "arm.r": None, "arm.l": None, "chest": {"rot": (0, 0, 0)}})],
     "hits": [], "data": {"kind": "throw", "total": 42, "hold": hold_path((1, 9, 10), (8, 9, 7), (13, 8, 24)),
                          "events": [fx(13, "psyPillar", 8, 0, 26)],
                          "throw": {"frame": 13, "dmg": 11, "angle": 90, "bkb": 62, "kbg": 80, "releaseX": 8, "releaseY": 24}}},
    {"move": "gsDThrow", "clip": "Darwin_GSDThrow", "frames": 44,
     "keys": [(0, HOLD), (8, {"arm.r": {"to": (0.36, 0.62, -0.14), "pole": ELBOW_R, "hand": (-50, 0, 0)}, "hips": {"rot": (-4, 0, 0)}}, "out"),
              (13, {"hips": {"at": (0, -0.04, 0), "rot": (18, 0, 0)}, "spine": {"rot": (8, 0, 0)},
                    "arm.r": {"to": (0.42, 0.16, -0.14), "pole": (0, -0.3, -1), "hand": (-90, 0, 0)}}, "in"),
              (22, {}), (34, {"hips": {"at": (0, 0, 0), "rot": (0, 0, 0)}, "spine": {"rot": (0, 0, 0)}, "arm.r": None, "arm.l": None, "chest": {"rot": (0, 0, 0)}})],
     "hits": [], "data": {"kind": "throw", "total": 44,
                          "hold": [{"f": 1, "x": 9, "y": 10, "vh": -0.5}, {"f": 8, "x": 9, "y": 20, "vh": -0.5}, {"f": 13, "x": 9, "y": 0.5, "vh": 0}],
                          "events": [fx(13, "psyWave", 9, 0, 12)],
                          "throw": {"frame": 14, "dmg": 10, "angle": 75, "bkb": 70, "kbg": 45, "releaseX": 9, "releaseY": 1}}},
    # side: Psychic Wave Pulse. Both palms pushed out send a slow ripple that shoves whoever it meets; the push itself
    # turns shots coming at him back the way they came
    {"move": "sspecial", "clip": "Darwin_SSpecial", "frames": 44, "air": True,
     "keys": [(0, {}), (6, {"chest": {"rot": (0, -10, 0)}, "hips": {"rot": (-4, 0, 0)}, "arm.r": {"to": (0.12, 0.42, -0.22), "pole": ELBOW_R, "hand": PALM_R},
                            "arm.l": {"to": (0.12, 0.44, 0.22), "pole": ELBOW_L, "hand": PALM_L}}, "out"),
              (11, {"chest": {"rot": (0, 0, 0)}, "hips": {"rot": (8, 0, 0)}, "arm.r": {"to": (0.47, 0.44, -0.12), "pole": ELBOW_R, "hand": PALM_R},
                    "arm.l": {"to": (0.47, 0.46, 0.12), "pole": ELBOW_L, "hand": PALM_L}}, "in"),
              (22, {}), (34, {"hips": {"rot": (0, 0, 0)}, "arm.r": None, "arm.l": None})],
     "hits": [], "data": {"kind": "special", "total": 44, "airDrift": 0.5, "landingLag": 10,
                          "reflect": {"from": 9, "to": 18, "x": 9, "y": 10, "r": 11},
                          "events": [{"f": 1, "t": "fallCap", "v": 0.5}, fx(11, "psyBurst", 10, 10, 5),
                                     {"f": 11, "t": "proj", "id": "psyWave", "x": 9, "y": 10}]}},
    # up: Mind-Over-Matter Levitation. Legs crossed, he shoots off along the stick for a moment, then drifts down
    {"move": "uspecial", "clip": "Darwin_USpecial", "frames": 44, "air": True,
     "keys": [(0, {}), (4, dict(MEDITATE, hips={"rot": (-4, 0, 0)}, **{"arm.r": {"to": (0.14, 0.22, -0.20), "pole": ELBOW_R, "hand": (60, 0, 0)},
                                                                   "arm.l": {"to": (0.14, 0.22, 0.20), "pole": ELBOW_L, "hand": (60, 0, 0)}}), "out"),
              (20, {}), (34, {"hips": {"rot": (0, 0, 0)}, "leg.r": None, "leg.l": None, "arm.r": None, "arm.l": None}, "out")],
     "hits": [{"frame": 6, "bone": "hips"}],
     "data": {"kind": "special", "total": 44, "helpless": True, "landingLag": 18, "airDrift": 0, "ledgeGrabFrom": 8,
              "events": [{"f": 1, "t": "vel", "x": 0, "y": 0}, {"f": 1, "t": "gravity", "v": 0}, fx(5, "psyRing", 0, 4, 10),
                         {"f": 5, "t": "stickVel", "v": 3.3}, {"f": 18, "t": "velMul", "x": 0.4, "y": 0.4},
                         {"f": 18, "t": "gravity", "v": 0.5}, {"f": 30, "t": "gravity", "v": 1}],
              "boxes": [box(0, 5, 10, 6.0, 5, 70, 40, 50)]}},
    # down: Neural Counter. Arms crossed, foreseeing the blow; struck then (frames 5-26), he steps through to behind them
    # and strikes a palm into their back that leaves them dazed
    {"move": "dspecial", "clip": "Darwin_DSpecial", "frames": 56, "air": True,
     "keys": [(0, {}), (5, {"hips": {"rot": (4, 0, 0)}, "arm.r": {"to": (0.22, 0.48, 0.08), "pole": (0, -1, -1), "hand": (0, 0, -30)},
                            "arm.l": {"to": (0.24, 0.46, -0.06), "pole": (0, -1, 1), "hand": (0, 0, 30)}}, "in"),
              (26, {"arm.r": {"to": (0.22, 0.49, 0.08), "pole": (0, -1, -1), "hand": (0, 0, -30)}}),
              (42, {"hips": {"rot": (0, 0, 0)}, "arm.r": None, "arm.l": None})],
     "hits": [],
     "data": {"kind": "special", "total": 56, "airDrift": 0.4, "animAt": 5,
              "events": [{"f": 1, "t": "vel", "y": 0}, {"f": 1, "t": "fallCap", "v": 0.5}, fx(5, "psyRing", 0, 11, 8)],
              "counter": {"from": 5, "to": 26, "move": "counterHit", "mult": 1.2, "min": 8, "meleeOnly": True}}},
    {"move": "counterHit", "clip": "Darwin_CounterHit", "frames": 36, "air": True,
     "keys": [(0, {"arm.r": {"to": (0.22, 0.48, 0.08), "pole": (0, -1, -1)}, "arm.l": {"to": (0.24, 0.46, -0.06), "pole": (0, -1, 1)}}),
              (3, {"hips": {"rot": (0, 0, 0)}, "chest": {"rot": (0, -16, 0)}, "arm.r": {"to": (0.10, 0.44, -0.24), "pole": ELBOW_R, "hand": PALM_R}, "arm.l": FOCUS_L}, "out"),
              (6, {"chest": {"rot": (0, 16, 0)}, "hips": {"rot": (8, 0, 0)}, "arm.r": {"to": (0.48, 0.44, -0.10), "pole": ELBOW_R, "hand": PALM_R}}, "in"),
              (14, {"arm.r": {"to": (0.46, 0.44, -0.10), "pole": ELBOW_R, "hand": PALM_R}}),
              (28, {"chest": {"rot": (0, 0, 0)}, "hips": {"rot": (0, 0, 0)}, "arm.r": None, "arm.l": None})],
     "hits": [{"frame": 6, "bone": "hand.r"}],
     "data": {"kind": "special", "total": 36, "useCounterDamage": True, "intangible": [1, 8], "airDrift": 0,
              "events": [{"f": 1, "t": "vel", "x": 0, "y": 0}, {"f": 1, "t": "gravity", "v": 0}, fx(1, "psyBurst", 0, 10, 6),
                         {"f": 2, "t": "stepBehind", "v": 6}, fx(2, "psyBurst", 0, 10, 6), fx(6, "psyBurst", 11, 10, 5),
                         {"f": 16, "t": "gravity", "v": 1}],
              "boxes": [box(0, 6, 8, 6.0, 8, 361, 30, 40, stun=40)]}},
]

# Psychic Wave Pulse's ripple: slow, wide, pushing more than hurting
PROJECTILES = {
    "psyWave": {"speed": 1.5, "life": 40, "gravity": 0, "r": 5, "visual": "smokering", "color": 0x9E6BFF,
                "hitbox": {"r": 5, "dmg": 6, "angle": 35, "bkb": 45, "kbg": 45, "hitlag": 0.8}},
}
# the Gravity Slam's throws take over from his own while the grip holds them (Sim: GearTag "grip:<move>")
CHAR = {"gearMoves": {"fthrow": [["grip:nspecial", "gsFThrow"]], "bthrow": [["grip:nspecial", "gsBThrow"]],
                      "uthrow": [["grip:nspecial", "gsUThrow"]], "dthrow": [["grip:nspecial", "gsDThrow"]]}}
ALIASES = {"pivotGrab": "grab"}
STATES = STATES + EXTRA_STATES
MOVES = MOVES + MORE_MOVES

# --- Circuit Breaker: Checkmate (Phase C) -------------------------------------------------------------------------------
# The cast: hands to his temples, then flung wide, the pulse that freezes every rival on the stage ("checkmate" event; Sim:
# Breaker.cs StartMate). The game then darts him to them for his strikes (breakerPalm, breakerKick, breakerChop, played in
# the air or on the ground wherever they stand) and brings him back for breakerFinish, whose shockwave ("mateLaunch")
# launches them all along their lines.
FOCUS_R = {"to": (0.20, 0.56, -0.16), "pole": ELBOW_R, "hand": (0, 0, -40)}
DART = [{"f": 1, "t": "vel", "x": 0, "y": 0}, {"f": 1, "t": "gravity", "v": 0}]
BREAKER_MOVES = [
    {"move": "breaker", "clip": "Darwin_Breaker", "frames": 64,
     "keys": [(0, FEET), (10, {"hips": {"at": (0, -0.02, 0), "rot": (8, 0, 0)}, "arm.r": FOCUS_R, "arm.l": FOCUS_L, "chest": {"rot": (6, 0, 0)}}, "out"),
              (18, {"hips": {"at": (0, -0.025, 0), "rot": (10, 0, 0)}, "chest": {"rot": (8, 0, 0)}}),
              (21, {"hips": {"at": (0, 0.0, 0), "rot": (-6, 0, 0)}, "chest": {"rot": (-4, 0, 0)},
                    "arm.r": {"to": (0.34, 0.46, -0.36), "pole": (0, -1, -0.3), "hand": PALM_R}, "arm.l": {"to": (0.34, 0.46, 0.36), "pole": (0, -1, 0.3), "hand": PALM_L}}, "in"),
              (40, {}), (60, {"hips": {"at": (0, 0, 0), "rot": (0, 0, 0)}, "chest": {"rot": (0, 0, 0)}, "arm.r": None, "arm.l": None})],
     "hits": [{"frame": 21, "bone": "chest", "t": 0.3}],
     "data": {"kind": "special", "total": 64, "airDrift": 0, "animAt": 21,
              "events": DART + [{"f": 21, "t": "checkmate"}, {"f": 62, "t": "gravity", "v": 1}]}},
    {"move": "breakerPalm", "clip": "Darwin_BreakerPalm", "frames": 18, "air": True,
     "keys": [(0, {"chest": {"rot": (0, -16, 0)}, "arm.r": {"to": (0.10, 0.44, -0.24), "pole": ELBOW_R, "hand": PALM_R}, "arm.l": FOCUS_L}),
              (3, {"chest": {"rot": (0, 16, 0)}, "hips": {"rot": (8, 0, 0)}, "arm.r": {"to": (0.48, 0.44, -0.10), "pole": ELBOW_R, "hand": PALM_R}}, "in"),
              (17, {"arm.r": {"to": (0.44, 0.44, -0.10), "pole": ELBOW_R, "hand": PALM_R}})],
     "hits": [{"frame": 3, "bone": "hand.r"}],
     "data": {"kind": "special", "total": 18, "airDrift": 0, "animAt": 3, "events": DART + [fx(3, "psyBurst", 9, 10, 4)]}},
    {"move": "breakerKick", "clip": "Darwin_BreakerKick", "frames": 18, "air": True,
     "keys": [(0, dict(GUARDS(), hips={"rot": (-6, -10, 0)}, **{"leg.r": {"to": (0.08, 0.16, -0.08), "pole": (1, 0.5, -0.3)}})),
              (3, {"hips": {"rot": (-12, -16, 0)}, "chest": {"rot": (0, 10, 0)}, "leg.r": {"to": (0.25, 0.20, -0.08), "pole": (0, 1, -0.3), "foot": (-60, 0, 0)}}, "in"),
              (17, {"leg.r": {"to": (0.23, 0.19, -0.08), "pole": (0, 1, -0.3), "foot": (-55, 0, 0)}})],
     "hits": [{"frame": 3, "bone": "foot.r"}],
     "data": {"kind": "special", "total": 18, "airDrift": 0, "animAt": 3, "events": DART + [fx(3, "psyBurst", 9, 7, 4)]}},
    {"move": "breakerChop", "clip": "Darwin_BreakerChop", "frames": 18, "air": True,
     "keys": [(0, {"chest": {"rot": (0, 14, 0)}, "arm.r": GUARD_R, "arm.l": {"to": (0.22, 0.50, -0.06), "pole": (0, -0.6, 1), "hand": (0, 0, -30)}}),
              (3, {"chest": {"rot": (0, -20, 0)}, "arm.l": {"to": (0.44, 0.46, 0.22), "pole": ELBOW_L, "hand": (0, 0, 30)}}, "in"),
              (17, {"arm.l": {"to": (0.40, 0.45, 0.26), "pole": ELBOW_L, "hand": (0, 0, 20)}})],
     "hits": [{"frame": 3, "bone": "hand.l"}],
     "data": {"kind": "special", "total": 18, "airDrift": 0, "animAt": 3, "events": DART + [fx(3, "psyBurst", 9, 11, 4)]}},
    {"move": "breakerFinish", "clip": "Darwin_BreakerFinish", "frames": 56,
     "keys": [(0, {"leg.r": P, "leg.l": P, "arm.r": {"to": (0.20, 0.44, -0.10), "pole": ELBOW_R, "hand": PALM_R}, "arm.l": {"to": (0.20, 0.44, 0.10), "pole": ELBOW_L, "hand": PALM_L}}),
              (10, {"hips": {"at": (0, -0.03, 0), "rot": (6, 0, 0)}, "chest": {"rot": (-4, 0, 0)},
                    "arm.r": {"to": (0.12, 0.42, -0.20), "pole": ELBOW_R, "hand": PALM_R}, "arm.l": {"to": (0.12, 0.42, 0.20), "pole": ELBOW_L, "hand": PALM_L}}, "out"),
              (14, {"hips": {"at": (0, -0.035, 0), "rot": (12, 0, 0)}, "chest": {"rot": (4, 0, 0)},
                    "arm.r": {"to": (0.47, 0.46, -0.13), "pole": ELBOW_R, "hand": PALM_R}, "arm.l": {"to": (0.47, 0.46, 0.13), "pole": ELBOW_L, "hand": PALM_L}}, "in"),
              (30, {}), (48, {"hips": {"at": (0, 0, 0), "rot": (0, 0, 0)}, "chest": {"rot": (0, 0, 0)}, "arm.r": None, "arm.l": None})],
     "hits": [{"frame": 14, "bone": "hand.r"}],
     "data": {"kind": "special", "total": 56, "airDrift": 0, "animAt": 14,
              "events": DART + [{"f": 14, "t": "mateLaunch"}, fx(14, "psyBurst", 11, 10, 10), fx(14, "psyWave", 0, 0, 30),
                                {"f": 30, "t": "gravity", "v": 1}]}},
]
CHAR["breaker"] = {"name": "CHECKMATE", "move": "breaker", "reach": 0,
                   "mate": {"strikes": ["breakerPalm", "breakerKick", "breakerChop"], "finish": "breakerFinish", "hits": 3, "every": 16,
                            "wait": 30, "gap": 9, "dmg": 4, "launchDmg": 14, "bkb": 60, "kbg": 85, "angle": 40, "killAt": 60,
                            "slowmo": 1.0}}
MOVES = MOVES + BREAKER_MOVES

MOVES = MOVES + STATES

# --- the rest of his states (states_more.py): shield, dodges, getting hit, tech, crouch, the ledge, a fidget ------------------
from states_more import more_states
ARMS = {"CROSS_R": {"to": (0.22, 0.42, -0.02), "pole": ELBOW_R}, "CROSS_L": {"to": (0.24, 0.48, 0.05), "pole": ELBOW_L},
        "UP_R": {"to": (0.04, 0.82, -0.28), "pole": (0, -1, -0.6)}, "UP_L": {"to": (0.04, 0.82, 0.28), "pole": (0, -1, 0.6)},
        "OUT_R": {"to": (-0.06, 0.56, -0.46), "pole": (0, -1, -0.4)}, "OUT_L": {"to": (-0.06, 0.56, 0.46), "pole": (0, -1, 0.4)},
        "DOWN_R": {"to": (0.10, 0.20, -0.26), "pole": ELBOW_R}, "DOWN_L": {"to": (0.10, 0.20, 0.26), "pole": ELBOW_L},
        "TUCK_R": {"to": (0.20, 0.36, -0.10), "pole": ELBOW_R}, "TUCK_L": {"to": (0.20, 0.38, 0.10), "pole": ELBOW_L},
        "PUSH_R": {"to": (0.46, 0.48, -0.12), "pole": ELBOW_R, "hand": PALM_R}, "PUSH_L": {"to": (0.46, 0.48, 0.12), "pole": ELBOW_L, "hand": PALM_L},
        "FLOOR_R": {"to": (0.32, 0.18, -0.22), "pole": (-1, 0, -1)}, "FLOOR_L": {"to": (0.32, 0.18, 0.22), "pole": (-1, 0, 1)}}
FIDGET = (91, [(20, {"arm.l": FOCUS_L, "chest": {"rot": (0, 12, 0)}}, "out"),
               (55, {"arm.l": FOCUS_L, "spine": {"rot": (-8, 0, 0)}, "chest": {"rot": (0, 8, 0)}}),
               (90, {"arm.l": None, "spine": {"rot": (0, 0, 0)}, "chest": {"rot": (0, 0, 0)}}, "inout")])
MOVES = MOVES + more_states("Darwin", ARMS, 1.0, hang=HANG, fidget=FIDGET)

# --- up taunt (and his victory pose on the results screen): fingers to his temples, the brain flares, a confident grin ------
MOVES = MOVES + [
    {"move": "tauntUp", "clip": "Darwin_TauntUp", "frames": 70, "impact": 18,
     "keys": [(0, dict(FEET)),
              (12, dict(FEET, hips={"at": (0, -0.02, 0), "rot": (-6, 0, 0)}, chest={"rot": (-8, 0, 0)},
                        **{"arm.r": FOCUS_R, "arm.l": FOCUS_L}), "out"),
              (40, {"hips": {"at": (0, -0.025, 0), "rot": (-10, 0, 0)}, "chest": {"rot": (-12, 0, 0)}}),
              (60, {"hips": {"at": (0, 0, 0), "rot": (0, 0, 0)}, "chest": {"rot": (0, 0, 0)}, "arm.r": None, "arm.l": None}, "inout")],
     "data": {"kind": "ground", "total": 70, "events": [fx(18, "psyRing", 0, 22, 8), fx(30, "psyRing", 0, 24, 10)], "boxes": []}},
]

# --- the Surge Meter (Sim/Engine/Meter.cs) -------------------------------------------------------------------------------
# Amplified specials (both bumpers early in a special, 1 bar) and his 2-bar break: no clips of their own, each plays the
# special it grows out of (apply.py's DATA_MOVES).
DATA_MOVES = [
    # Neural Lock & Launch: the grip becomes a psychic grid that holds them still where they are, mid-air too, for 1.5 s,
    # then flings them up and away
    {"move": "nspecialAmp", "like": "nspecial",
     "data": {"kind": "special", "total": 46, "airDrift": 0.4, "landingLag": 12,
              "events": [{"f": 1, "t": "fallCap", "v": 0.4}, fx(11, "psyRing", 13, 10, 10), fx(14, "psyRing", 13, 10, 13), fx(18, "psyBurst", 13, 10, 8)],
              "boxes": [box(0, 11, 16, 7.5, 9, 80, 70, 60, x=13, y=10, hold=90), box(0, 11, 16, 5.0, 9, 80, 70, 60, hold=90)]}},
    # Mind-Split Ricochet: three rings, high, middle and low, each bursting to pop whoever it meets up into the air
    {"move": "sspecialAmp", "like": "sspecial",
     "data": {"kind": "special", "total": 44, "airDrift": 0.5, "landingLag": 10,
              "reflect": {"from": 9, "to": 18, "x": 9, "y": 10, "r": 11},
              "events": [{"f": 1, "t": "fallCap", "v": 0.5}, fx(11, "psyBurst", 10, 10, 8),
                         {"f": 11, "t": "proj", "id": "psyRingHi", "x": 9, "y": 14}, {"f": 11, "t": "proj", "id": "psyRingMid", "x": 9, "y": 10},
                         {"f": 11, "t": "proj", "id": "psyRingLo", "x": 9, "y": 6}]}},
    # Astral Blink: gone in a flash along the stick, a shockwave where he reappears
    {"move": "uspecialAmp", "like": "uspecial",
     "data": {"kind": "special", "total": 44, "helpless": True, "landingLag": 18, "airDrift": 0, "ledgeGrabFrom": 8,
              "intangible": [4, 13], "hidden": [5, 12],
              "events": [{"f": 1, "t": "vel", "x": 0, "y": 0}, {"f": 1, "t": "gravity", "v": 0}, fx(4, "psyBurst", 0, 10, 9),
                         {"f": 5, "t": "stickVel", "v": 5.6}, {"f": 12, "t": "velMul", "x": 0.12, "y": 0.12}, fx(13, "psyRing", 0, 10, 13),
                         {"f": 20, "t": "gravity", "v": 0.5}, {"f": 30, "t": "gravity", "v": 1}],
              "boxes": [box(0, 13, 17, 10.0, 9, 70, 60, 70, x=0, y=10)]}},
    # Total Recall: a shockwave out of his whole body that throws everyone off him; it can go off while he's held (it
    # breaks the grab: Meter.cs)
    {"move": "dspecialAmp", "like": "dspecial",
     "data": {"kind": "special", "total": 40, "airDrift": 0.4, "breaksGrab": True, "intangible": [1, 12],
              "events": [{"f": 1, "t": "vel", "y": 0}, {"f": 1, "t": "fallCap", "v": 0.5}, fx(4, "psyBurst", 0, 11, 12), fx(6, "psyRing", 0, 11, 15)],
              "boxes": [box(0, 5, 10, 13.0, 10, 361, 75, 60, x=0, y=11)]}},
    # the break: a calm psychic dome. Whoever's close is held still in it a moment, then set down well away from him
    {"move": "burst", "like": "dspecial",
     "data": {"kind": "special", "total": 40, "intangible": [1, 30],
              "events": [{"f": 1, "t": "vel", "x": 0, "y": 0}, {"f": 1, "t": "gravity", "v": 0}, fx(2, "psyRing", 0, 11, 16),
                         fx(10, "psyRing", 0, 11, 20), fx(20, "psyRing", 0, 11, 18), {"f": 30, "t": "gravity", "v": 1}],
              "boxes": [box(0, 2, 8, 17.0, 1, 361, 75, 0, x=0, y=11, hold=45)]}},
]

PROJECTILES.update({
    # Mind-Split Ricochet's rings: high (rising), middle, low (dipping); each pops whoever it meets up and bursts
    "psyRingHi": {"speed": 1.9, "vy": 0.55, "life": 34, "gravity": 0, "r": 4, "visual": "smokering", "color": 0xB48CFF, "burst": "psyPop",
                  "hitbox": {"r": 4, "dmg": 5, "angle": 85, "bkb": 55, "kbg": 35, "hitlag": 0.8}},
    "psyRingMid": {"speed": 2.1, "life": 34, "gravity": 0, "r": 4, "visual": "smokering", "color": 0xB48CFF, "burst": "psyPop",
                   "hitbox": {"r": 4, "dmg": 5, "angle": 85, "bkb": 55, "kbg": 35, "hitlag": 0.8}},
    "psyRingLo": {"speed": 1.9, "vy": -0.45, "life": 34, "gravity": 0, "r": 4, "visual": "smokering", "color": 0xB48CFF, "burst": "psyPop",
                  "hitbox": {"r": 4, "dmg": 5, "angle": 85, "bkb": 55, "kbg": 35, "hitlag": 0.8}},
    "psyPop": {"speed": 0, "life": 6, "gravity": 0, "r": 6, "visual": "none", "explode": 6, "pierce": True, "reflect": False,
               "hitbox": {"r": 6, "dmg": 3, "angle": 85, "bkb": 45, "kbg": 30}},
})
