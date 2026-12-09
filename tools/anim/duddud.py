# DudDud's attacks for animate.py: poses in metres, his own frame (f forward, u up, l toward his left; his right is -l).
# Bind pose: shoulders at u 0.46 (l +0.18 / -0.105), arm reach about 0.23; hips at u 0.23, legs about 0.23; backpack arm
# roots at u 0.65 (l +0.375) / 0.71 (l -0.055), reach 0.56, claw tips at rest (0.23, 0.65, 0.415) / (0.04, 0.76, -0.33).
# The pistols are in his hands; "gun.r": "claw" hands one to the backpack arm on that side (1 = in the claw).
# Each move's "data" is its game data (apply.py writes it into characters/duddud.json): every box's "hit" is the index of
# the hit point it sits on (its place comes from the animation; "x" / "y" in a box override it), the rest is its numbers.
HEIGHT = 15.5

P = "plant"
FEET = {"leg.l": P, "leg.r": P}
ELBOW_R = (0, -1, -0.6)
ELBOW_L = (0, -1, 0.6)
MECH_L = (-0.6, 1, 0.4)   # backpack elbows up and back
MECH_R = (-0.6, 1, -0.4)
REST_TIP_L = (0.23, 0.65, 0.415)
REST_TIP_R = (0.04, 0.76, -0.33)
CLAWS = {"gun.l": "claw", "gun.r": "claw"}
HANDS = {"gun.l": "hand", "gun.r": "hand"}


def box(hit, start, end, r, dmg, angle, bkb, kbg, **kw):
    b = {"hit": hit, "start": start, "end": end, "r": r, "dmg": dmg, "angle": angle, "bkb": bkb, "kbg": kbg}
    b.update(kw)
    return b


GRAB_L = {"grab": 1, "pole": MECH_L}  # the claw's tip on the pistol's grip in his hand
GRAB_R = {"grab": 1, "pole": MECH_R}


def handover(f0, f1, keep=None):
    """Keys for the backpack arms reaching down onto the pistols' grips by f0, taking them, and lifting them away by f1."""
    k1 = dict(CLAWS, **{"mech.l": {"to": REST_TIP_L, "pole": MECH_L}, "mech.r": {"to": REST_TIP_R, "pole": MECH_R}})
    if keep: k1.update(keep)
    return ((f0, dict(HANDS, **{"mech.l": GRAB_L, "mech.r": GRAB_R}), "out"),
            (f0 + 1, dict(CLAWS, **{"mech.l": GRAB_L, "mech.r": GRAB_R})),
            (f1, k1))


def giveback(f):
    """The claws bring the pistols back onto his grips by f - 2 and let go at f (then the auto end key lifts them)."""
    return (f - 2, dict(CLAWS, **{"mech.l": GRAB_L, "mech.r": GRAB_R}))


MOVES = [
    # --- jab: right pistol-whip, left pistol-whip, the backpack takes the guns and he punches -----------------------------
    {"move": "jab1", "clip": "DudDud_Jab1", "frames": 18,
     "keys": [
         (2, dict(FEET, **{"arm.r": {"to": (0.06, 0.60, -0.16), "pole": (-0.3, -0.5, -1), "hand": (-30, 0, 0)}}), "out"),
         (4, {"chest": {"rot": (6, 14, 0)}, "arm.r": {"to": (0.22, 0.42, -0.08), "pole": ELBOW_R, "hand": (45, 0, 0)}}, "in"),
         (9, {"arm.r": {"to": (0.20, 0.42, -0.09), "pole": ELBOW_R, "hand": (35, 0, 0)}}),
     ],
     "hits": [{"frame": 4, "bone": "gun.r", "t": 0.0}, {"frame": 4, "bone": "hand.r", "t": 0.5}],
     "data": {"kind": "ground", "total": 18, "next": "jab2", "window": [5, 20],
              "boxes": [box(0, 4, 5, 3.4, 2.5, 361, 18, 25), box(1, 4, 5, 2.8, 2.5, 361, 18, 25)]}},

    {"move": "jab2", "clip": "DudDud_Jab2", "frames": 18,
     "keys": [
         (2, dict(FEET, **{"arm.l": {"to": (0.10, 0.60, 0.22), "pole": (-0.3, -0.5, 1), "hand": (-30, 0, 0)}}), "out"),
         (4, {"chest": {"rot": (6, -14, 0)}, "arm.l": {"to": (0.24, 0.42, 0.10), "pole": ELBOW_L, "hand": (45, 0, 0)}}, "in"),
         (9, {"arm.l": {"to": (0.22, 0.42, 0.11), "pole": ELBOW_L, "hand": (35, 0, 0)}}),
     ],
     "hits": [{"frame": 4, "bone": "gun.l", "t": 0.0}, {"frame": 4, "bone": "hand.l", "t": 0.5}],
     "data": {"kind": "ground", "total": 18, "next": "jab3", "window": [5, 20],
              "boxes": [box(0, 4, 5, 3.4, 2.5, 361, 18, 25), box(1, 4, 5, 2.8, 2.5, 361, 18, 25)]}},

    {"move": "jab3", "clip": "DudDud_Jab3", "frames": 34,
     "keys": [
         (0, dict(FEET, **HANDS)),
         *handover(3, 6),
         (6, {"arm.r": {"to": (0.02, 0.44, -0.16), "pole": (-0.3, -1, -0.6)}}, "out"),
         (9, {"chest": {"rot": (6, 18, 0)}, "spine": {"rot": (4, 0, 0)}, "hips": {"at": (0, -0.01, 0)},
              "arm.r": {"to": (0.27, 0.45, -0.05), "pole": ELBOW_R}}, "in"),
         (16, {"arm.r": {"to": (0.24, 0.45, -0.06), "pole": ELBOW_R}}),
         giveback(24),
         (24, dict(HANDS, **{"mech.l": GRAB_L, "mech.r": GRAB_R,
                             "arm.r": {"to": (0.06, 0.48, -0.20), "pole": ELBOW_R}, "chest": {"rot": (0, 0, 0)}, "spine": {"rot": (0, 0, 0)}})),
     ],
     "hits": [{"frame": 9, "bone": "hand.r"}, {"frame": 9, "bone": "lowerarm.r", "t": 0.4}],
     "data": {"kind": "ground", "total": 34,
              "boxes": [box(0, 9, 11, 3.8, 5, 40, 50, 90), box(1, 9, 11, 3.2, 4, 40, 50, 90)]}},

    # --- dash attack: sliding feet-first kick --------------------------------------------------------------------------------
    {"move": "dashAttack", "clip": "DudDud_DashAttack", "frames": 38,
     "keys": [
         (4, dict(FEET, hips={"at": (0, -0.04, 0), "rot": (-15, 0, 0)}), "out"),
         (8, {"hips": {"at": (0, -0.045, 0), "rot": (-28, 0, 0)}, "spine": {"rot": (14, 0, 0)}, "tail": {"rot": (28, 0, 0)},
              "leg.r": {"to": (0.30, 0.07, -0.08), "pole": (0.3, 1, -0.2), "foot": (-50, 0, 0)},
              "leg.l": {"to": (0.04, 0.065, 0.16), "pole": (1, 0.3, 0.3)},
              "arm.r": {"to": (-0.10, 0.30, -0.18), "pole": (1, 0, -0.5)}, "arm.l": {"to": (-0.08, 0.30, 0.26), "pole": (1, 0, 0.5)}}, "in"),
         (22, {"hips": {"at": (0, -0.042, 0), "rot": (-26, 0, 0)}}),
     ],
     "hits": [{"frame": 8, "bone": "foot.r", "t": 1.0}, {"frame": 8, "bone": "lowerleg.r", "t": 0.5}],
     "data": {"kind": "ground", "total": 38, "slide": True, "traction": 0.4,
              "boxes": [box(0, 8, 12, 3.8, 9, 70, 55, 65), box(1, 8, 12, 3.4, 9, 70, 55, 65),
                        box(0, 13, 22, 3.4, 6, 75, 45, 55), box(1, 13, 22, 3.0, 6, 75, 45, 55)]}},

    # --- forward tilt: quick straight kick, the backpack holding the guns ------------------------------------------------------
    {"move": "ftilt", "clip": "DudDud_FTilt", "frames": 28,
     "keys": [
         (0, dict(FEET, **HANDS)),
         *handover(2, 5),
         (5, {"hips": {"rot": (-8, 0, 0)}, "leg.r": {"to": (0.10, 0.16, -0.08), "pole": (1, 0.3, -0.2)}}, "out"),
         (8, {"hips": {"rot": (-18, 0, 0)}, "spine": {"rot": (6, 0, 0)},
              "leg.r": {"to": (0.30, 0.22, -0.07), "pole": (0, 1, -0.2), "foot": (-60, 0, 0)},
              "arm.r": {"to": (-0.04, 0.42, -0.18), "pole": ELBOW_R}, "arm.l": {"to": (0.06, 0.40, 0.30), "pole": ELBOW_L}}, "in"),
         (13, {"leg.r": {"to": (0.28, 0.21, -0.07), "pole": (0, 1, -0.2), "foot": (-55, 0, 0)}}),
         giveback(19),
         (19, dict(HANDS, **{"mech.l": GRAB_L, "mech.r": GRAB_R,
                             "hips": {"rot": (0, 0, 0)}, "spine": {"rot": (0, 0, 0)}, "leg.r": P})),
     ],
     "hits": [{"frame": 8, "bone": "foot.r", "t": 0.8}, {"frame": 8, "bone": "lowerleg.r", "t": 0.4}],
     "data": {"kind": "ground", "total": 28,
              "boxes": [box(0, 8, 10, 3.6, 8, 38, 35, 95), box(1, 8, 10, 3.0, 7, 38, 35, 95)]}},

    # --- up tilt: fast overhead tail flick (he bows so the tail whips up behind the backpack, not through it) -----------
    {"move": "utilt", "clip": "DudDud_UTilt", "frames": 28,
     "keys": [
         (3, dict(FEET, hips={"rot": (-6, 0, 0)}, tail={"rot": (10, 0, 0)}), "out"),
         (6, {"hips": {"at": (0, -0.02, 0), "rot": (45, 0, 0)}, "spine": {"rot": (-16, 0, 0)}, "tail": {"rot": (-35, 0, 0)}}, "in"),
         (8, {"hips": {"at": (0, -0.02, 0), "rot": (66, 0, 0)}, "spine": {"rot": (-28, 0, 0)}, "tail": {"rot": (-28, 0, 0)}}, "linear"),
         (13, {"hips": {"at": (0, -0.02, 0), "rot": (60, 0, 0)}, "spine": {"rot": (-26, 0, 0)}, "tail": {"rot": (-24, 0, 0)}}),
     ],
     "hits": [{"frame": 6, "bone": "tail.05", "t": 1.0}, {"frame": 8, "bone": "tail.05", "t": 1.0}, {"frame": 8, "bone": "tail.03"}],
     "data": {"kind": "ground", "total": 28,
              "boxes": [box(0, 6, 7, 3.8, 7, 110, 40, 105), box(1, 8, 10, 4.4, 8, 95, 40, 110), box(2, 8, 10, 3.4, 6, 95, 40, 105)]}},

    # --- down tilt: crouching leg sweep -----------------------------------------------------------------------------------------
    {"move": "dtilt", "clip": "DudDud_DTilt", "frames": 24,
     "keys": [
         (3, dict(FEET, hips={"at": (0, -0.04, 0), "rot": (12, 0, 0)},
                  **{"arm.r": {"to": (0.14, 0.34, -0.20), "pole": ELBOW_R}, "arm.l": {"to": (0.14, 0.34, 0.26), "pole": ELBOW_L}}), "out"),
         (6, {"hips": {"at": (0, -0.045, 0), "rot": (10, 12, 0)},
              "leg.r": {"to": (0.30, 0.06, -0.12), "pole": (0.6, 1, -0.4), "foot": (-30, 0, 0)}}, "in"),
         (10, {"leg.r": {"to": (0.26, 0.06, -0.04), "pole": (0.6, 1, -0.4), "foot": (-30, 0, 0)}}),
     ],
     "hits": [{"frame": 6, "bone": "foot.r", "t": 0.8}, {"frame": 6, "bone": "lowerleg.r", "t": 0.4}],
     "data": {"kind": "ground", "total": 24,
              "boxes": [box(0, 6, 8, 3.4, 7, 75, 45, 50), box(1, 6, 8, 3.0, 6, 75, 45, 50)]}},

    # --- forward smash: both backpack arms swing the pistols forward as clubs -----------------------------------------------------
    {"move": "fsmash", "clip": "DudDud_FSmash", "frames": 54,
     "keys": [
         (0, dict(FEET, **HANDS)),
         *handover(3, 7),
         (12, {"hips": {"rot": (-10, 0, 0)}, "mech.l": {"to": (-0.18, 0.98, 0.32), "pole": MECH_L},
               "mech.r": {"to": (-0.26, 1.00, -0.16), "pole": MECH_R},
               "arm.r": {"to": (0.12, 0.42, -0.18), "pole": ELBOW_R}, "arm.l": {"to": (0.12, 0.42, 0.28), "pole": ELBOW_L}}, "out"),
         (16, {"hips": {"rot": (-12, 0, 0)}}),
         (20, {"hips": {"at": (0, -0.02, 0), "rot": (20, 0, 0)}, "spine": {"rot": (8, 0, 0)},
               "mech.l": {"to": (0.50, 0.46, 0.20), "pole": (0, 1, 0.4)}, "mech.r": {"to": (0.50, 0.50, -0.12), "pole": (0, 1, -0.4)}}, "in"),
         (30, {"hips": {"at": (0, -0.018, 0), "rot": (16, 0, 0)}}),
         giveback(42),
         (42, dict(HANDS, **{"mech.l": GRAB_L, "mech.r": GRAB_R,
                             "hips": {"at": (0, 0, 0), "rot": (0, 0, 0)}, "spine": {"rot": (0, 0, 0)}})),
     ],
     "hits": [{"frame": 20, "bone": "gun.l", "t": 0.0}, {"frame": 20, "bone": "gun.r", "t": 0.0}, {"frame": 18, "bone": "gun.l", "t": 0.0}],
     "data": {"kind": "ground", "total": 54, "charge": {"frame": 14, "max": 60},
              "boxes": [box(2, 18, 19, 4.4, 14, 60, 30, 90), box(0, 20, 22, 4.8, 17, 40, 32, 96), box(1, 20, 22, 4.8, 17, 40, 32, 96)]}},

    # --- up smash: the backpack arms snap upward in a double pistol-whip --------------------------------------------------------
    {"move": "usmash", "clip": "DudDud_USmash", "frames": 46,
     "keys": [
         (0, dict(FEET, **HANDS)),
         *handover(3, 6),
         (9, {"hips": {"at": (0, -0.03, 0), "rot": (10, 0, 0)}, "mech.l": {"to": (0.34, 0.42, 0.26), "pole": (-0.3, 1, 0.5)},
              "mech.r": {"to": (0.34, 0.46, -0.20), "pole": (-0.3, 1, -0.5)}}, "out"),
         (12, {"hips": {"at": (0, -0.035, 0), "rot": (12, 0, 0)}}),
         (15, {"hips": {"at": (0, 0.0, 0), "rot": (-6, 0, 0)}, "mech.l": {"to": (0.10, 1.18, 0.20), "pole": (-1, 0.2, 0.4)},
               "mech.r": {"to": (0.10, 1.20, -0.14), "pole": (-1, 0.2, -0.4)}}, "in"),
         (24, {"hips": {"rot": (-4, 0, 0)}}),
         giveback(34),
         (34, dict(HANDS, **{"mech.l": GRAB_L, "mech.r": GRAB_R,
                             "hips": {"at": (0, 0, 0), "rot": (0, 0, 0)}})),
     ],
     "hits": [{"frame": 15, "bone": "gun.l", "t": 0.0}, {"frame": 15, "bone": "gun.r", "t": 0.0}, {"frame": 13, "bone": "gun.l", "t": 0.0}],
     "data": {"kind": "ground", "total": 46, "charge": {"frame": 11, "max": 60},
              "boxes": [box(2, 13, 14, 4.2, 12, 85, 30, 95), box(0, 15, 18, 4.8, 15, 88, 32, 98), box(1, 15, 18, 4.8, 15, 88, 32, 98)]}},

    # --- down smash: low spinning kick that hits both sides ---------------------------------------------------------------------
    {"move": "dsmash", "clip": "DudDud_DSmash", "frames": 48,
     "keys": [
         (5, {"hips": {"at": (0, -0.045, 0), "rot": (6, 0, 0)}, "leg.l": {"to": (0.02, 0.115, 0.20), "pole": (1, 0.3, 0.3), "rel": 1},
              "leg.r": {"to": (0.12, 0.08, -0.30), "pole": (0.3, 1, -0.4), "rel": 1},
              "arm.r": {"to": (0.12, 0.34, -0.22), "pole": ELBOW_R, "rel": 1}, "arm.l": {"to": (0.12, 0.34, 0.28), "pole": ELBOW_L, "rel": 1}}, "out"),
         (8, {"hips": {"at": (0, -0.045, 0), "rot": (6, 60, 0)}, "leg.r": {"to": (0.0, 0.08, -0.36), "pole": (0.3, 1, -0.4), "rel": 1}}, "in"),
         (12, {"hips": {"at": (0, -0.045, 0), "rot": (6, 160, 0)}}, "linear"),
         (16, {"hips": {"at": (0, -0.045, 0), "rot": (6, 250, 0)}}, "linear"),
         (20, {"hips": {"at": (0, -0.045, 0), "rot": (6, 340, 0)}}, "out"),
         (24, {"hips": {"at": (0, -0.045, 0), "rot": (6, 360, 0)}, "leg.r": {"to": (0.10, 0.08, -0.26), "pole": (0.3, 1, -0.4), "rel": 1}}),
         (47, {"hips": {"at": (0, 0, 0), "rot": (0, 360, 0)}, "leg.r": None, "leg.l": None, "arm.r": None, "arm.l": None}),
     ],
     "hits": [{"frame": 10, "bone": "foot.r", "t": 0.8}, {"frame": 17, "bone": "foot.r", "t": 0.8}],
     "data": {"kind": "ground", "total": 48, "charge": {"frame": 5, "max": 60},
              "boxes": [box(0, 9, 11, 4.4, 12, 30, 30, 88, x=8.0, y=1.4), box(1, 16, 18, 4.4, 13, 150, 30, 90, x=-8.0, y=1.4)]}},

    # --- neutral air: a quick wheel of punches and kicks ------------------------------------------------------------------------
    {"move": "nair", "clip": "DudDud_NAir", "frames": 36, "air": True,
     "keys": [
         (3, {"hips": {"rot": (0, 0, 0)},
              "arm.r": {"to": (0.22, 0.52, -0.16), "pole": ELBOW_R, "rel": 1}, "arm.l": {"to": (-0.04, 0.32, 0.30), "pole": ELBOW_L, "rel": 1},
              "leg.r": {"to": (0.20, 0.10, -0.12), "pole": (1, 0.3, 0), "rel": 1}, "leg.l": {"to": (-0.16, 0.12, 0.18), "pole": (1, 0, 0.2), "rel": 1}}, "out"),
         (16, {"hips": {"rot": (360, 0, 0)}}, "linear"),
         (20, {"hips": {"rot": (370, 0, 0)}}, "out"),
         (35, {"hips": {"rot": (360, 0, 0)}, "arm.r": None, "arm.l": None, "leg.r": None, "leg.l": None}),
     ],
     "hits": [{"frame": 6, "bone": "hand.r"}, {"frame": 10, "bone": "foot.r"}, {"frame": 9, "bone": "spine"}],
     "data": {"kind": "air", "total": 36, "landingLag": 8, "autoCancel": [2, 28],
              "boxes": [box(2, 4, 8, 7.0, 8, 361, 25, 90), box(2, 9, 16, 6.4, 6, 361, 20, 85)]}},

    # --- forward air: two quick pistol-whips in front -------------------------------------------------------------------------
    {"move": "fair", "clip": "DudDud_FAir", "frames": 36, "air": True,
     "keys": [
         (3, {"arm.r": {"to": (0.06, 0.62, -0.16), "pole": (-0.3, -0.5, -1), "hand": (-30, 0, 0)}}, "out"),
         (5, {"chest": {"rot": (8, 12, 0)}, "arm.r": {"to": (0.24, 0.40, -0.08), "pole": ELBOW_R, "hand": (45, 0, 0)}}, "in"),
         (8, {"chest": {"rot": (4, 0, 0)}, "arm.l": {"to": (0.10, 0.62, 0.22), "pole": (-0.3, -0.5, 1), "hand": (-30, 0, 0)}}, "out"),
         (11, {"chest": {"rot": (8, -12, 0)}, "arm.l": {"to": (0.25, 0.40, 0.10), "pole": ELBOW_L, "hand": (45, 0, 0)},
               "arm.r": {"to": (0.12, 0.44, -0.18), "pole": ELBOW_R}}, "in"),
         (17, {}),
     ],
     "hits": [{"frame": 5, "bone": "gun.r", "t": 0.0}, {"frame": 11, "bone": "gun.l", "t": 0.0}],
     "data": {"kind": "air", "total": 36, "landingLag": 9, "autoCancel": [2, 26],
              "boxes": [box(0, 5, 6, 3.8, 5, 70, 30, 40), box(1, 11, 13, 4.0, 7, 45, 35, 95)]}},

    # --- back air: sharp backward donkey kick ----------------------------------------------------------------------------------
    {"move": "bair", "clip": "DudDud_BAir", "frames": 34, "air": True,
     "keys": [
         (3, {"hips": {"rot": (14, 0, 0)}, "leg.r": {"to": (0.06, 0.16, -0.08), "pole": (1, 0, -0.2)},
              "leg.l": {"to": (0.06, 0.16, 0.14), "pole": (1, 0, 0.2)}}, "out"),
         (7, {"hips": {"rot": (34, 0, 0)}, "spine": {"rot": (8, 0, 0)},
              "leg.r": {"to": (-0.24, 0.20, -0.07), "pole": (0, -1, -0.2), "foot": (60, 0, 0)},
              "leg.l": {"to": (-0.24, 0.20, 0.13), "pole": (0, -1, 0.2), "foot": (60, 0, 0)}}, "in"),
         (12, {}),
     ],
     "hits": [{"frame": 7, "bone": "foot.r", "t": 0.3}, {"frame": 7, "bone": "lowerleg.r", "t": 0.5}],
     "data": {"kind": "air", "total": 34, "landingLag": 10, "autoCancel": [2, 24],
              "boxes": [box(0, 7, 10, 4.0, 12, 361, 30, 98), box(1, 7, 10, 3.4, 9, 361, 30, 92)]}},

    # --- up air: fast overhead scissor kick ------------------------------------------------------------------------------------
    {"move": "uair", "clip": "DudDud_UAir", "frames": 32, "air": True,
     "keys": [
         (3, {"hips": {"rot": (-40, 0, 0)}, "leg.r": {"to": (0.20, 0.16, -0.08), "pole": (1, 0.3, -0.2), "rel": 1},
              "leg.l": {"to": (0.00, 0.14, 0.14), "pole": (1, 0, 0.2), "rel": 1}}, "out"),
         (6, {"hips": {"rot": (-75, 0, 0)}, "leg.r": {"to": (0.24, 0.28, -0.07), "pole": (0, 1, -0.2), "rel": 1}}, "in"),
         (9, {"hips": {"rot": (-80, 0, 0)}, "leg.r": {"to": (0.06, 0.12, -0.08), "pole": (1, 0.3, -0.2), "rel": 1},
              "leg.l": {"to": (0.24, 0.28, 0.13), "pole": (0, 1, 0.2), "rel": 1}}, "in"),
         (14, {"hips": {"rot": (-55, 0, 0)}}),
     ],
     "hits": [{"frame": 6, "bone": "foot.r"}, {"frame": 9, "bone": "foot.l"}],
     "data": {"kind": "air", "total": 32, "landingLag": 6, "autoCancel": [2, 20],
              "boxes": [box(0, 6, 7, 3.8, 5, 80, 30, 50), box(1, 9, 11, 4.6, 7, 85, 35, 100)]}},

    # --- down air: the backpack arms hammer both pistols downward (the tips spike) ----------------------------------------------
    {"move": "dair", "clip": "DudDud_DAir", "frames": 46, "air": True,
     "keys": [
         (0, HANDS),
         *handover(3, 6),
         (11, {"mech.l": {"to": (0.10, 1.12, 0.26), "pole": (-1, 0.3, 0.4)}, "mech.r": {"to": (0.10, 1.14, -0.18), "pole": (-1, 0.3, -0.4)},
               "hips": {"rot": (-6, 0, 0)}}, "out"),
         (16, {"mech.l": {"to": (0.10, 0.10, 0.18), "pole": (1, 0.5, 0.6)}, "mech.r": {"to": (0.10, 0.12, -0.12), "pole": (1, 0.5, -0.6)},
               "hips": {"rot": (10, 0, 0)}}, "in"),
         (24, {}),
         giveback(34),
         (34, dict(HANDS, **{"mech.l": GRAB_L, "mech.r": GRAB_R,
                             "hips": {"rot": (0, 0, 0)}})),
     ],
     "hits": [{"frame": 16, "bone": "gun.l", "t": 0.0}, {"frame": 16, "bone": "gun.r", "t": 0.0}, {"frame": 16, "bone": "mech_forearm.l", "t": 0.4}],
     "data": {"kind": "air", "total": 46, "landingLag": 18, "autoCancel": [2, 38],
              "boxes": [box(0, 16, 18, 4.2, 13, 270, 25, 80, hitlag=1.3), box(1, 16, 18, 4.2, 13, 270, 25, 80, hitlag=1.3),
                        box(2, 16, 19, 4.0, 9, 361, 30, 80)]}},
]

# --- states: idle, walk, run (and dash), jump squat, air, fall, landing ----------------------------------------------------
# "cadence" is loops a second at full walk / run speed: apply.py turns it into the clip's stride from DudDud's speeds.
import math
from loco import gait, idle, TAU


def sway(amount):
    """The tail and the backpack arms drifting along with a cycle."""
    return lambda p: {"tail": {"rot": (0, amount * math.sin(TAU * p), 0)},
                      "mech.l": {"off": (0, 0.012 * math.sin(TAU * p), 0)},
                      "mech.r": {"off": (0, 0.012 * math.sin(TAU * p + 1.5), 0)}}


STATES = [
    {"move": "idle", "state": ["idle"], "clip": "DudDud_Idle", "frames": 73, "loop": True,
     "keys": idle(72, breathe=0.005, sway=2, arm=0.01, extra=sway(4))},
    {"move": "walk", "state": ["walk"], "clip": "DudDud_Walk", "frames": 33, "loop": True, "cadence": 2.2,
     "keys": gait(32, stride=0.13, duty=0.6, lift=0.04, drop=0.012, bob=0.008, lean=4, yaw=7, arm_swing=0.025, extra=sway(6), foot_len=0.13)},
    {"move": "run", "state": ["run", "dash"], "clip": "DudDud_Run", "frames": 21, "loop": True, "cadence": 3.0,
     "keys": gait(20, stride=0.2, duty=0.38, lift=0.07, drop=0.035, bob=0.016, lean=14, yaw=9, arm_swing=0.04,
                  arm_lift=0.02, low_at="stance", extra=sway(10), foot_len=0.13)},
    {"move": "jumpSquat", "state": ["jumpSquat"], "clip": "DudDud_JumpSquat", "frames": 10,
     "keys": [(4, dict(FEET, hips={"at": (0, -0.05, 0), "rot": (12, 0, 0)}, chest={"rot": (4, 0, 0)}, tail={"rot": (-6, 0, 0)},
                       **{"arm.r": {"off": (0.01, -0.02, 0)}, "arm.l": {"off": (0.01, -0.02, 0)}}), "out"),
              (5, {}),
              (9, {"hips": {"at": (0, 0.012, 0), "rot": (-4, 0, 0)}, "chest": {"rot": (-3, 0, 0)}, "tail": {"rot": (8, 0, 0)},
                   "leg.r": {"off": (0, 0.04, 0), "foot": (16, 0, 0)}, "leg.l": {"off": (0, 0.04, 0), "foot": (16, 0, 0)},
                   "arm.r": {"off": (0.02, 0.05, 0)}, "arm.l": {"off": (0.02, 0.05, 0)}}, "in")]},
    {"move": "air", "state": ["air"], "clip": "DudDud_Air", "frames": 49, "loop": True, "air": True,
     "keys": [(0, {"hips": {"rot": (-4, 0, 0)}, "leg.r": {"off": (0.06, 0.10, 0)}, "leg.l": {"off": (-0.03, 0.05, 0)},
                   "arm.r": {"off": (0.02, 0.03, 0)}, "arm.l": {"off": (0.02, 0.035, 0)}, "tail": {"rot": (6, 0, 0)}}),
              (24, {"hips": {"rot": (-2, 0, 0)}, "leg.r": {"off": (0.065, 0.11, 0)}, "leg.l": {"off": (-0.025, 0.06, 0)},
                    "arm.r": {"off": (0.02, 0.04, 0)}, "arm.l": {"off": (0.02, 0.045, 0)}, "tail": {"rot": (9, 0, 0)}})]},
    {"move": "fall", "state": ["fall"], "clip": "DudDud_Fall", "frames": 37, "loop": True, "air": True,
     "keys": [(0, {"hips": {"rot": (5, 0, 0)}, "leg.r": {"off": (0.02, 0.03, 0), "foot": (15, 0, 0)},
                   "leg.l": {"off": (-0.03, 0.04, 0), "foot": (10, 0, 0)}, "tail": {"rot": (-8, 0, 0)},
                   "arm.r": {"off": (0, 0.06, -0.02)}, "arm.l": {"off": (0, 0.06, 0.02)}}),
              (18, {"hips": {"rot": (6, 0, 0)}, "tail": {"rot": (-10, 4, 0)},
                    "arm.r": {"off": (0, 0.07, -0.03)}, "arm.l": {"off": (0, 0.07, 0.03)}})]},
    {"move": "land", "state": ["land"], "clip": "DudDud_Land", "frames": 16,
     "keys": [(0, dict(FEET, hips={"at": (0, -0.03, 0), "rot": (6, 0, 0)})),
              (3, {"hips": {"at": (0, -0.06, 0), "rot": (14, 0, 0)}, "chest": {"rot": (4, 0, 0)}, "tail": {"rot": (-6, 0, 0)},
                   "arm.r": {"off": (0.02, -0.03, 0)}, "arm.l": {"off": (0.02, -0.03, 0)}}, "out")]},
]
MOVES = MOVES + STATES
