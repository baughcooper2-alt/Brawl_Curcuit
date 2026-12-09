# Darwin's attacks for animate.py: poses in metres, his own frame (f forward, u up, l toward his left; his right is -l).
# Bind pose: shoulders at u 0.55, l +-0.235; wrists hang at f 0.15; hips at u 0.19; arm reach about 0.45, legs 0.2.
# Each move's "data" is its game data (apply.py writes it into characters/darwin.json): every box's "hit" is the index of
# the hit point it sits on (its place comes from the animation), the rest is its own numbers.
HEIGHT = 20
ISLAND_WEIGHTS = "bones"  # (animate.py: each fur clump follows one bone, shared only near a joint)
SHRUG = 0.3  # (animate.py: the collarbone takes part of every arm swing, so blended shoulder clumps fold less)
UNDERCOAT = {"faces": 3000, "inset": 0.008, "color": (0.16, 0.075, 0.038)}  # (animate.py: a solid skin under the fur clumps)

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


MOVES = [
    # --- jab: right knuckle, left knuckle, right palm ---------------------------------------------------------------------
    {"move": "jab1", "clip": "Darwin_Jab1", "frames": 20,
     "keys": [
         (2, dict(FEET, chest={"rot": (0, -8, 0)}, **{"arm.r": {"to": (0.10, 0.42, -0.24), "pole": ELBOW_R}, "arm.l": GUARD_L}), "out"),
         (5, {"chest": {"rot": (0, 20, 0)}, "spine": {"rot": (6, 0, 0)}, "arm.r": {"to": (0.50, 0.44, -0.10), "pole": ELBOW_R}}, "in"),
         (10, {"arm.r": {"to": (0.44, 0.43, -0.12), "pole": ELBOW_R}}),
     ],
     "hits": [{"frame": 5, "bone": "hand.r"}, {"frame": 5, "bone": "lowerarm.r", "t": 0.5}],
     "data": {"kind": "ground", "total": 20, "next": "jab2", "window": [6, 22],
              "boxes": [box(0, 5, 6, 4.4, 3, 361, 20, 25), box(1, 5, 6, 3.6, 3, 361, 20, 25)]}},

    {"move": "jab2", "clip": "Darwin_Jab2", "frames": 20,
     "keys": [
         (2, dict(FEET, chest={"rot": (0, 8, 0)}, spine={"rot": (4, 0, 0)}, **{"arm.r": GUARD_R, "arm.l": {"to": (0.10, 0.46, 0.24), "pole": ELBOW_L}}), "out"),
         (5, {"chest": {"rot": (0, -22, 0)}, "arm.l": {"to": (0.48, 0.46, 0.10), "pole": ELBOW_L}, "arm.r": GUARD_R}, "in"),
         (10, {"arm.l": {"to": (0.42, 0.45, 0.12), "pole": ELBOW_L}}),
     ],
     "hits": [{"frame": 5, "bone": "hand.l"}, {"frame": 5, "bone": "lowerarm.l", "t": 0.5}],
     "data": {"kind": "ground", "total": 20, "next": "jab3", "window": [6, 22],
              "boxes": [box(0, 5, 6, 4.4, 3, 361, 20, 25), box(1, 5, 6, 3.6, 3, 361, 20, 25)]}},

    {"move": "jab3", "clip": "Darwin_Jab3", "frames": 36,
     "keys": [
         (4, {"leg.l": P, "leg.r": P, "chest": {"rot": (0, -30, 0)}, "hips": {"at": (0, -0.01, 0)}, "spine": {"rot": (4, 0, 0)},
              "arm.r": {"to": (0.02, 0.48, -0.28), "pole": (-0.5, -1, -0.6), "hand": (-40, 0, 0)}, "arm.l": GUARD_L}, "out"),
         (8, {"chest": {"rot": (0, 25, 0)}, "spine": {"rot": (12, 0, 0)}, "hips": {"at": (0, -0.025, 0), "rot": (5, 8, 0)},
              "arm.r": {"to": (0.54, 0.47, -0.06), "pole": ELBOW_R, "hand": (-70, 0, 0)}}, "in"),
         (16, {"arm.r": {"to": (0.50, 0.46, -0.07), "pole": ELBOW_R, "hand": (-60, 0, 0)}}),
     ],
     "hits": [{"frame": 8, "bone": "hand.r", "t": 0.6}, {"frame": 8, "bone": "lowerarm.r", "t": 0.5}],
     "data": {"kind": "ground", "total": 36,
              "boxes": [box(0, 8, 10, 5.2, 6, 40, 55, 95), box(1, 8, 10, 4.2, 5, 40, 55, 95)]}},

    # --- dash attack: shoulder-first charge -------------------------------------------------------------------------------
    {"move": "dashAttack", "clip": "Darwin_DashAttack", "frames": 44,
     "keys": [
         (4, dict(FEET, hips={"at": (0, -0.02, 0), "rot": (10, -6, 0)}, spine={"rot": (8, -6, 0)},
                  **{"arm.r": {"to": (0.12, 0.34, -0.26), "pole": (-0.3, -1, -0.5)}, "arm.l": {"to": (0.10, 0.40, 0.26), "pole": ELBOW_L}}), "out"),
         (8, {"hips": {"at": (0, -0.025, 0), "rot": (18, 4, 0)}, "spine": {"rot": (10, 4, 0)}, "chest": {"rot": (0, 6, 0)},
              "arm.r": {"to": (0.24, 0.30, -0.16), "pole": (0, -0.6, -1)}, "arm.l": {"to": (0.08, 0.38, 0.30), "pole": ELBOW_L}}, "in"),
         (22, {"hips": {"at": (0, -0.022, 0), "rot": (16, 4, 0)}}),
     ],
     "hits": [{"frame": 8, "bone": "upperarm.r", "t": 0.1}, {"frame": 8, "bone": "chest", "t": 0.6}],
     "data": {"kind": "ground", "total": 44, "slide": True, "traction": 0.45,
              "boxes": [box(0, 8, 12, 5.6, 12, 50, 60, 70), box(1, 8, 12, 5.0, 12, 50, 60, 70),
                        box(0, 13, 22, 5.0, 8, 60, 50, 60), box(1, 13, 22, 4.6, 8, 60, 50, 60)]}},

    # --- forward tilt: long heavy backhand --------------------------------------------------------------------------------
    {"move": "ftilt", "clip": "Darwin_FTilt", "frames": 34,
     "keys": [
         (6, dict(FEET, chest={"rot": (0, -20, 0)}, spine={"rot": (0, -8, 0)},
                  **{"arm.r": {"to": (0.24, 0.48, 0.00), "pole": (0, -0.4, -1)}, "arm.l": GUARD_L}), "out"),
         (10, {"chest": {"rot": (0, 18, 0)}, "spine": {"rot": (6, 8, 0)}, "hips": {"at": (0, -0.015, 0), "rot": (4, 4, 0)},
               "arm.r": {"to": (0.54, 0.46, -0.22), "pole": (0, -0.4, -1), "hand": (0, 0, -20)}}, "in"),
         (17, {"chest": {"rot": (0, 22, 0)}, "arm.r": {"to": (0.46, 0.44, -0.32), "pole": (0, -0.4, -1)}}),
     ],
     "hits": [{"frame": 10, "bone": "hand.r"}, {"frame": 10, "bone": "lowerarm.r", "t": 0.4}],
     "data": {"kind": "ground", "total": 34,
              "boxes": [box(0, 10, 12, 5.0, 11, 38, 40, 90), box(1, 10, 12, 4.4, 10, 38, 40, 90)]}},

    # --- up tilt: sweeping overhead arm swing (the body leans back so the arm can go over without the fur parting) --------
    {"move": "utilt", "clip": "Darwin_UTilt", "frames": 34,
     "keys": [
         (4, dict(FEET, spine={"rot": (8, 0, 0)}, **{"arm.r": {"to": (0.40, 0.24, -0.18), "pole": (0, -0.5, -1)}, "arm.l": GUARD_L}), "out"),
         (8, {"spine": {"rot": (-4, 0, 0)}, "hips": {"rot": (-4, 0, 0)}, "arm.r": {"to": (0.40, 0.66, -0.16), "pole": (0, -0.4, -1)}}, "in"),
         (11, {"spine": {"rot": (-12, 0, 0)}, "hips": {"rot": (-8, 0, 0)}, "arm.r": {"to": (0.24, 0.86, -0.15), "pole": (0, -0.2, -1)}}, "linear"),
         (14, {"spine": {"rot": (-16, 0, 0)}, "hips": {"rot": (-10, 0, 0)}, "arm.r": {"to": (0.10, 0.88, -0.15), "pole": (0, -0.1, -1)}}, "out"),
         (20, {"spine": {"rot": (-8, 0, 0)}, "hips": {"rot": (-4, 0, 0)}, "arm.r": {"to": (0.20, 0.62, -0.24), "pole": ELBOW_R}}),
     ],
     "hits": [{"frame": 8, "bone": "hand.r"}, {"frame": 11, "bone": "hand.r"}, {"frame": 14, "bone": "hand.r"}],
     "data": {"kind": "ground", "total": 34,
              "boxes": [box(0, 8, 10, 5.0, 9, 95, 40, 110), box(1, 11, 13, 5.4, 10, 90, 40, 110), box(2, 14, 15, 4.8, 8, 105, 40, 100)]}},

    # --- down tilt: low knuckle sweep that pops them up --------------------------------------------------------------------
    {"move": "dtilt", "clip": "Darwin_DTilt", "frames": 26,
     "keys": [
         (3, dict(FEET, hips={"at": (0, -0.03, 0), "rot": (18, -12, 0)}, spine={"rot": (14, 0, 0)},
                  **{"arm.r": {"to": (0.12, 0.18, -0.36), "pole": (0, -0.3, -1)}, "arm.l": {"to": (0.20, 0.30, 0.24), "pole": ELBOW_L}}), "out"),
         (6, {"hips": {"at": (0, -0.03, 0), "rot": (22, 10, 0)}, "arm.r": {"to": (0.50, 0.14, -0.08), "pole": (0, 0.3, -1)}}, "in"),
         (9, {"hips": {"at": (0, -0.03, 0), "rot": (20, 18, 0)}, "arm.r": {"to": (0.44, 0.16, 0.12), "pole": (0, 0.3, -1)}}),
     ],
     "hits": [{"frame": 6, "bone": "hand.r"}, {"frame": 6, "bone": "lowerarm.r", "t": 0.5}],
     "data": {"kind": "ground", "total": 26,
              "boxes": [box(0, 6, 8, 4.6, 8, 80, 50, 50), box(1, 6, 8, 4.0, 7, 80, 50, 50)]}},

    # --- forward smash: double-fist hammer punch ----------------------------------------------------------------------------
    {"move": "fsmash", "clip": "Darwin_FSmash", "frames": 60,
     "keys": [
         (8, dict(FEET, hips={"at": (0, 0.005, 0), "rot": (-10, 0, 0)}, spine={"rot": (-6, 0, 0)},
                  **{"arm.r": {"to": (0.30, 0.78, -0.08), "pole": (0, -0.2, -1)}, "arm.l": {"to": (0.30, 0.78, 0.08), "pole": (0, -0.2, 1)}}), "out"),
         (14, {"hips": {"at": (0, 0.01, 0), "rot": (-13, 0, 0)}, "spine": {"rot": (-8, 0, 0)},
               "arm.r": {"to": (0.27, 0.81, -0.08), "pole": (0, -0.2, -1)}, "arm.l": {"to": (0.27, 0.81, 0.08), "pole": (0, -0.2, 1)}}),
         (18, {"hips": {"at": (0, 0.01, 0), "rot": (-15, 0, 0)}}),
         (23, {"hips": {"at": (0, -0.03, 0), "rot": (24, 0, 0)}, "spine": {"rot": (12, 0, 0)},
               "arm.r": {"to": (0.52, 0.22, -0.07), "pole": ELBOW_R}, "arm.l": {"to": (0.52, 0.22, 0.07), "pole": ELBOW_L}}, "in"),
         (34, {"hips": {"at": (0, -0.028, 0), "rot": (22, 0, 0)}}),
     ],
     "hits": [{"frame": 23, "bone": "hand.r"}, {"frame": 23, "bone": "lowerarm.r", "t": 0.3}, {"frame": 21, "bone": "hand.r"}],
     "data": {"kind": "ground", "total": 60, "charge": {"frame": 14, "max": 60},
              "boxes": [box(2, 21, 22, 5.6, 17, 60, 35, 90), box(0, 23, 25, 6.4, 22, 40, 35, 96), box(1, 23, 25, 5.2, 18, 40, 35, 92)]}},

    # --- up smash: explosive two-handed uppercut ------------------------------------------------------------------------------
    {"move": "usmash", "clip": "Darwin_USmash", "frames": 50,
     "keys": [
         (5, dict(FEET, hips={"at": (0, -0.035, 0), "rot": (16, 0, 0)}, spine={"rot": (10, 0, 0)},
                  **{"arm.r": {"to": (0.26, 0.14, -0.10), "pole": ELBOW_R}, "arm.l": {"to": (0.26, 0.14, 0.10), "pole": ELBOW_L}}), "out"),
         (9, {"hips": {"at": (0, -0.04, 0), "rot": (18, 0, 0)}}),
         (13, {"hips": {"at": (0, 0.0, 0), "rot": (-8, 0, 0)}, "spine": {"rot": (-8, 0, 0)},
               "arm.r": {"to": (0.30, 0.80, -0.07), "pole": (0.3, -0.2, -1)}, "arm.l": {"to": (0.30, 0.80, 0.07), "pole": (0.3, -0.2, 1)}}, "in"),
         (22, {"hips": {"at": (0, 0.0, 0), "rot": (-6, 0, 0)}}),
     ],
     "hits": [{"frame": 13, "bone": "hand.r"}, {"frame": 13, "bone": "lowerarm.r", "t": 0.5}, {"frame": 11, "bone": "hand.r"}],
     "data": {"kind": "ground", "total": 50, "charge": {"frame": 9, "max": 60},
              "boxes": [box(2, 11, 12, 5.4, 14, 88, 30, 95), box(0, 13, 17, 6.2, 18, 88, 32, 98), box(1, 13, 17, 5.0, 15, 88, 30, 95)]}},

    # --- down smash: a fist onto each side of him (in front, then behind) -------------------------------------------------------
    {"move": "dsmash", "clip": "Darwin_DSmash", "frames": 54,
     "keys": [
         (6, dict(FEET, hips={"at": (0, 0.005, 0), "rot": (-4, 0, 0)}, chest={"rot": (0, 8, 0)},
                  **{"arm.r": {"to": (0.30, 0.66, -0.18), "pole": (0, -0.5, -1)}, "arm.l": {"to": (0.20, 0.66, 0.24), "pole": (0, -0.5, 1)}}), "out"),
         (12, {"hips": {"at": (0, -0.035, 0), "rot": (16, 0, 0)}, "chest": {"rot": (0, 14, 0)}, "spine": {"rot": (8, 0, 0)},
               "arm.r": {"to": (0.52, 0.12, -0.12), "pole": (0.3, 0.3, -1)}}, "in"),
         (15, {"hips": {"at": (0, -0.02, 0), "rot": (6, 0, 0)}, "chest": {"rot": (0, 10, 0)}, "spine": {"rot": (0, 0, 0)}}),
         (19, {"hips": {"at": (0, -0.035, 0), "rot": (-6, 0, 0)}, "chest": {"rot": (0, 16, 0)}, "spine": {"rot": (-4, 0, 0)},
               "arm.l": {"to": (-0.10, 0.18, 0.32), "pole": (0.2, -1, 0.7)}}, "in"),
         (30, {"hips": {"at": (0, -0.03, 0)}}),
         (40, {"hips": {"at": (0, -0.01, 0), "rot": (0, 0, 0)}, "chest": {"rot": (0, 4, 0)}, "spine": {"rot": (0, 0, 0)},
               "arm.r": GUARD_R, "arm.l": GUARD_L}),
     ],
     "hits": [{"frame": 12, "bone": "hand.r"}, {"frame": 19, "bone": "hand.l"}],
     "data": {"kind": "ground", "total": 54, "charge": {"frame": 6, "max": 60},
              "boxes": [box(0, 12, 14, 5.6, 16, 30, 35, 90), box(1, 19, 21, 5.6, 17, 150, 35, 92)]}},

    # --- neutral air: spinning arm sweep --------------------------------------------------------------------------------------
    {"move": "nair", "clip": "Darwin_NAir", "frames": 44, "air": True,
     "keys": [
         (5, {"hips": {"rot": (0, 0, 0)}, "arm.r": {"to": (0.32, 0.46, -0.42), "pole": (0, -1, -0.3), "rel": 1},
              "arm.l": {"to": (0.32, 0.46, 0.42), "pole": (0, -1, 0.3), "rel": 1}}, "out"),
         (20, {"hips": {"rot": (0, -360, 0)}}, "linear"),
         (26, {"hips": {"rot": (0, -390, 0)}}, "out"),
         (43, {"hips": {"rot": (0, -360, 0)}, "arm.r": None, "arm.l": None}),
     ],
     "hits": [{"frame": 8, "bone": "hand.r"}, {"frame": 14, "bone": "hand.r"}, {"frame": 11, "bone": "chest"}],
     "data": {"kind": "air", "total": 44, "landingLag": 12, "autoCancel": [3, 34],
              "boxes": [box(2, 6, 9, 11.0, 12, 361, 30, 92), box(2, 10, 20, 9.5, 8, 361, 25, 88)]}},

    # --- forward air: downward hammer fist (the fist spikes) -------------------------------------------------------------------
    {"move": "fair", "clip": "Darwin_FAir", "frames": 54, "air": True,
     "keys": [
         (9, {"hips": {"rot": (-28, 0, 0)}, "spine": {"rot": (-8, 0, 0)}, "chest": {"rot": (0, 10, 0)},
              "arm.r": {"to": (0.14, 0.86, -0.14), "pole": (0, -0.2, -1)}, "arm.l": {"to": (0.12, 0.40, 0.28), "pole": ELBOW_L}}, "out"),
         (16, {"hips": {"rot": (20, 0, 0)}, "spine": {"rot": (8, 0, 0)}, "chest": {"rot": (0, 8, 0)},
               "arm.r": {"to": (0.44, 0.10, -0.08), "pole": (0.3, 0.2, -1)}}, "in"),
         (26, {"hips": {"rot": (16, 0, 0)}}),
     ],
     "hits": [{"frame": 16, "bone": "hand.r"}, {"frame": 16, "bone": "lowerarm.r", "t": 0.2}],
     "data": {"kind": "air", "total": 54, "landingLag": 18, "autoCancel": [3, 42],
              "boxes": [box(0, 16, 18, 5.2, 16, 280, 25, 80, hitlag=1.3), box(1, 16, 19, 5.4, 12, 361, 30, 85)]}},

    # --- back air: backward elbow --------------------------------------------------------------------------------------------
    {"move": "bair", "clip": "Darwin_BAir", "frames": 40, "air": True,
     "keys": [
         (4, {"chest": {"rot": (0, 25, 0)}, "arm.r": {"to": (0.30, 0.50, -0.14), "pole": ELBOW_R},
              "arm.l": {"to": (0.12, 0.42, 0.28), "pole": ELBOW_L}}, "out"),
         (8, {"hips": {"rot": (-10, -10, 0)}, "chest": {"rot": (0, -30, 0)},
              "arm.r": {"to": (0.02, 0.50, -0.10), "pole": (-1, 0.1, -0.2)}}, "in"),
         (16, {"hips": {"rot": (-8, -8, 0)}}),
     ],
     "hits": [{"frame": 8, "bone": "lowerarm.r", "t": 0.0}, {"frame": 8, "bone": "upperarm.r", "t": 0.5}],
     "data": {"kind": "air", "total": 40, "landingLag": 12, "autoCancel": [2, 30],
              "boxes": [box(0, 8, 11, 5.4, 14, 361, 30, 98), box(1, 8, 11, 4.6, 11, 361, 30, 92)]}},

    # --- up air: claps above his head (leaning back in the air, so the hands meet overhead) ------------------------------------
    {"move": "uair", "clip": "Darwin_UAir", "frames": 38, "air": True,
     "keys": [
         (4, {"hips": {"rot": (-26, 0, 0)}, "spine": {"rot": (-10, 0, 0)}, "arm.r": {"to": (0.20, 0.86, -0.30), "pole": (0, -0.6, -1)},
              "arm.l": {"to": (0.20, 0.86, 0.30), "pole": (0, -0.6, 1)}}, "out"),
         (8, {"hips": {"rot": (-30, 0, 0)}, "spine": {"rot": (-12, 0, 0)}, "arm.r": {"to": (0.18, 0.96, -0.04), "pole": (0, -0.3, -1)},
              "arm.l": {"to": (0.18, 0.96, 0.04), "pole": (0, -0.3, 1)}}, "in"),
         (15, {}),
     ],
     "hits": [{"frame": 8, "bone": "hand.r"}, {"frame": 6, "bone": "hand.r"}],
     "data": {"kind": "air", "total": 38, "landingLag": 10, "autoCancel": [2, 26],
              "boxes": [box(1, 6, 7, 5.0, 8, 85, 30, 100), box(0, 8, 11, 6.2, 12, 85, 35, 102)]}},

    # --- down air: two-foot stomp (spikes) ---------------------------------------------------------------------------------------
    {"move": "dair", "clip": "Darwin_DAir", "frames": 50, "air": True,
     "keys": [
         (7, {"hips": {"at": (0, 0.03, 0), "rot": (-6, 0, 0)},
              "leg.r": {"to": (0.06, 0.20, -0.19), "pole": (1, 0, -0.3)}, "leg.l": {"to": (0.06, 0.20, 0.19), "pole": (1, 0, 0.3)},
              "arm.r": {"to": (0.04, 0.62, -0.42), "pole": ELBOW_R}, "arm.l": {"to": (0.04, 0.62, 0.42), "pole": ELBOW_L}}, "out"),
         (15, {"hips": {"at": (0, -0.03, 0), "rot": (0, 0, 0)},
               "leg.r": {"to": (0.0, -0.01, -0.18), "pole": (1, 0, -0.2)}, "leg.l": {"to": (0.0, -0.01, 0.18), "pole": (1, 0, 0.2)},
               "arm.r": {"to": (0.04, 0.70, -0.40), "pole": ELBOW_R}, "arm.l": {"to": (0.04, 0.70, 0.40), "pole": ELBOW_L}}, "in"),
         (24, {"hips": {"at": (0, -0.025, 0)}}),
     ],
     "hits": [{"frame": 15, "bone": "foot.r", "t": 0.5}, {"frame": 15, "bone": "lowerleg.r", "t": 0.3}],
     "data": {"kind": "air", "total": 50, "landingLag": 22, "autoCancel": [2, 40],
              "boxes": [box(0, 15, 18, 6.0, 15, 270, 30, 78, hitlag=1.3), box(1, 15, 18, 5.0, 11, 361, 30, 80)]}},
]

# --- states: idle, walk, run (and dash), jump squat, air, fall, landing ----------------------------------------------------
# "cadence" is loops a second at full walk / run speed: apply.py turns it into the clip's stride from Darwin's speeds.
from loco import gait, idle

STATES = [
    {"move": "idle", "state": ["idle"], "clip": "Darwin_Idle", "frames": 91, "loop": True,
     "keys": idle(90, breathe=0.006, sway=1.5, arm=0.012)},
    {"move": "walk", "state": ["walk"], "clip": "Darwin_Walk", "frames": 41, "loop": True, "cadence": 1.9,
     "keys": gait(40, stride=0.10, duty=0.6, lift=0.04, drop=0.012, bob=0.008, lean=5, yaw=6, arm_swing=0.05)},
    {"move": "run", "state": ["run", "dash"], "clip": "Darwin_Run", "frames": 25, "loop": True, "cadence": 2.6,
     "keys": gait(24, stride=0.15, duty=0.4, lift=0.06, drop=0.02, bob=0.014, lean=14, yaw=8, arm_swing=0.075,
                  arm_lift=0.03, low_at="stance")},
    {"move": "jumpSquat", "state": ["jumpSquat"], "clip": "Darwin_JumpSquat", "frames": 10,
     "keys": [(4, dict(FEET, hips={"at": (0, -0.045, 0), "rot": (12, 0, 0)}, chest={"rot": (4, 0, 0)},
                       **{"arm.r": {"off": (0.01, -0.02, 0)}, "arm.l": {"off": (0.01, -0.02, 0)}}), "out"),
              (5, {}),
              (9, {"hips": {"at": (0, 0.012, 0), "rot": (-4, 0, 0)}, "chest": {"rot": (-3, 0, 0)},
                   "leg.r": {"off": (0, 0.012, 0), "foot": (22, 0, 0)}, "leg.l": {"off": (0, 0.012, 0), "foot": (22, 0, 0)},
                   "arm.r": {"off": (0.03, 0.07, 0)}, "arm.l": {"off": (0.03, 0.07, 0)}}, "in")]},
    {"move": "air", "state": ["air"], "clip": "Darwin_Air", "frames": 49, "loop": True, "air": True,
     "keys": [(0, {"hips": {"rot": (-4, 0, 0)}, "leg.r": {"off": (0.05, 0.08, 0)}, "leg.l": {"off": (-0.03, 0.045, 0)},
                   "arm.r": {"off": (0.03, 0.05, 0)}, "arm.l": {"off": (0.02, 0.06, 0)}}),
              (24, {"hips": {"rot": (-2, 0, 0)}, "leg.r": {"off": (0.055, 0.09, 0)}, "leg.l": {"off": (-0.025, 0.055, 0)},
                    "arm.r": {"off": (0.03, 0.065, 0)}, "arm.l": {"off": (0.02, 0.07, 0)}})]},
    {"move": "fall", "state": ["fall"], "clip": "Darwin_Fall", "frames": 37, "loop": True, "air": True,
     "keys": [(0, {"hips": {"rot": (5, 0, 0)}, "leg.r": {"off": (0.02, 0.025, 0), "foot": (15, 0, 0)},
                   "leg.l": {"off": (-0.03, 0.035, 0), "foot": (10, 0, 0)},
                   "arm.r": {"off": (0, 0.09, -0.02)}, "arm.l": {"off": (0, 0.09, 0.02)}}),
              (18, {"hips": {"rot": (6, 0, 0)}, "arm.r": {"off": (0, 0.10, -0.03)}, "arm.l": {"off": (0, 0.10, 0.03)}})]},
    {"move": "land", "state": ["land"], "clip": "Darwin_Land", "frames": 16,
     "keys": [(0, dict(FEET, hips={"at": (0, -0.025, 0), "rot": (6, 0, 0)})),
              (3, {"hips": {"at": (0, -0.05, 0), "rot": (14, 0, 0)}, "chest": {"rot": (4, 0, 0)},
                   "arm.r": {"off": (0.02, -0.03, 0)}, "arm.l": {"off": (0.02, -0.03, 0)}}, "out")]},
]
MOVES = MOVES + STATES
