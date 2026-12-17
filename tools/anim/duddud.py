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


CLAWS_UP = dict(CLAWS, **{"mech.l": {"to": REST_TIP_L, "pole": MECH_L}, "mech.r": {"to": REST_TIP_R, "pole": MECH_R}})
AIM_L = {"to": (0.50, 0.60, 0.24), "pole": (-0.3, 1, 0.5)}   # the claws held out in front, pistols pointing forward
AIM_R = {"to": (0.50, 0.66, -0.10), "pole": (-0.3, 1, -0.5)}


def finish(f, *arms, **extra):
    """His arms (and anything in `extra`) back to standing by f - 5, the claws putting the pistols back in his hands by f."""
    rest = {a: None for a in arms}
    rest.update({k.replace("_", "."): v for k, v in extra.items()})
    return ((f - 5, rest), giveback(f), (f, dict(HANDS, **{"mech.l": GRAB_L, "mech.r": GRAB_R})))


def shots(frames, x=10, y=11, flip=False):
    return [dict({"f": f, "t": "proj", "id": "bullet", "x": x, "y": y}, **({"flip": True} if flip else {})) for f in frames]


# The pistols' rounds and the magazine the backpack throws (apply.py writes them into duddud.json "projectiles").
PROJECTILES = {
    "bullet": {"speed": 3.4, "life": 22, "gravity": 0, "r": 1.4, "visual": "beam", "color": 0xFFD84A,
               "hitbox": {"r": 1.4, "dmg": 1.5, "angle": 361, "bkb": 10, "kbg": 20, "hitlag": 0.6}},
    "bulletDown": {"speed": 0, "vy": -3.6, "life": 18, "gravity": 0, "r": 1.6, "visual": "beam", "color": 0xFFD84A,
                   "hitbox": {"r": 1.6, "dmg": 2, "angle": 270, "bkb": 20, "kbg": 30, "hitlag": 0.6}},
    "magazine": {"speed": 2.2, "vy": 1.3, "gravity": 0.06, "life": 60, "r": 2.0, "color": 0x3A3A44,
                 "hitbox": {"r": 2.0, "dmg": 7, "angle": 45, "bkb": 30, "kbg": 70}},
}

# Attacks pushed past their keyed poses so they read from the match camera (animate.py's exaggeration): bigger turns and
# wind-ups, a deeper crouch, longer reach (the hitboxes follow the new hit points).
EXAGGERATE = {"rot": 1.7, "at": 1.8, "reach": 1.3, "end": 1.3}

MOVES = [
    # --- jab: a pistol-whip, a backhand with the other pistol, then both pistols firing together and a dropkick --------------
    {"move": "jab1", "clip": "DudDud_Jab1", "frames": 22,
     "keys": [
         (0, dict(FEET, **HANDS)),
         # the leading pistol pulled in to the shoulder, its backpack arm folding back; then its side swung into them
         (3, {"arm.l": {"to": (0.06, 0.50, 0.12), "pole": (-0.3, -0.5, 1), "hand": (0, 0, 40)}, "chest": {"rot": (0, 8, 0)},
              "mech.l": {"to": (-0.10, 0.74, 0.36), "pole": MECH_L}, "tail": {"rot": (-4, 10, 0)}}, "out"),
         (6, {"chest": {"rot": (6, -16, 0)}, "arm.l": {"to": (0.26, 0.44, 0.06), "pole": ELBOW_L, "hand": (0, 0, -35)},
              "mech.l": {"to": (0.20, 0.68, 0.36), "pole": MECH_L}, "tail": {"rot": (-4, -12, 0)}}, "in"),
         (10, {"arm.l": {"to": (0.23, 0.44, 0.08), "pole": ELBOW_L, "hand": (0, 0, -25)}, "mech.l": {"to": REST_TIP_L, "pole": MECH_L}}),
     ],
     "hits": [{"frame": 6, "bone": "hand.l"}, {"frame": 6, "bone": "lowerarm.l", "t": 0.5}],
     "data": {"kind": "ground", "total": 22, "next": "jab2", "window": [7, 13],
              "boxes": [box(0, 6, 7, 2.8, 2.5, 361, 18, 25), box(1, 6, 7, 2.4, 2.5, 361, 18, 25)]}},

    # (the pistols stay in his hands through all three; jab3's shots go round while Attack is held, then the dropkick)
    {"move": "jab2", "clip": "DudDud_Jab2", "frames": 22,
     "keys": [
         (0, dict(FEET, **HANDS)),
         # carried on from the first: the other shoulder comes round and that pistol backhands across, the tail the other way
         (3, {"arm.r": {"to": (0.02, 0.48, -0.18), "pole": (-0.3, -0.5, -1), "hand": (0, 0, -40)}, "chest": {"rot": (0, -8, 0)},
              "mech.r": {"to": (-0.04, 0.80, -0.34), "pole": MECH_R}}, "out"),
         (6, {"chest": {"rot": (6, 16, 0)}, "arm.r": {"to": (0.24, 0.44, 0.04), "pole": ELBOW_R, "hand": (0, 0, 35)},
              "mech.r": {"to": (0.16, 0.76, -0.28), "pole": MECH_R}, "tail": {"rot": (-4, 14, 0)}}, "in"),
         (10, {"arm.r": {"to": (0.22, 0.44, 0.02), "pole": ELBOW_R, "hand": (0, 0, 25)}}),
         # both pistols drawn in to the chest, ready for the third
         (15, {"chest": {"rot": (2, 0, 0)}, "arm.r": {"to": (0.14, 0.44, -0.02), "pole": ELBOW_R}, "arm.l": {"to": (0.14, 0.44, 0.10), "pole": ELBOW_L},
               "mech.r": {"to": REST_TIP_R, "pole": MECH_R}, "tail": {"rot": (-4, 0, 0)}}, "inout"),
     ],
     "hits": [{"frame": 6, "bone": "hand.r"}, {"frame": 6, "bone": "lowerarm.r", "t": 0.5}],
     "data": {"kind": "ground", "total": 22, "next": "jab3", "window": [7, 13],
              "boxes": [box(0, 6, 7, 2.8, 2.5, 361, 18, 25), box(1, 6, 7, 2.4, 2.5, 361, 18, 25)]}},

    {"move": "jab3", "clip": "DudDud_Jab3", "frames": 48,
     "keys": [
         (0, dict(FEET, **HANDS, **{"arm.r": {"to": (0.14, 0.44, -0.02), "pole": ELBOW_R}, "arm.l": {"to": (0.14, 0.44, 0.10), "pole": ELBOW_L}})),
         (3, {"mech.l": AIM_L, "mech.r": AIM_R, "chest": {"rot": (4, 0, 0)},
              "arm.r": {"to": (0.26, 0.44, -0.04), "pole": ELBOW_R}, "arm.l": {"to": (0.26, 0.44, 0.12), "pole": ELBOW_L}}, "in"),
         (4, {"arm.r": {"to": (0.21, 0.45, -0.03), "pole": ELBOW_R, "hand": (-14, 0, 0)}, "arm.l": {"to": (0.21, 0.45, 0.11), "pole": ELBOW_L, "hand": (-14, 0, 0)},
               "chest": {"rot": (-3, 0, 0)}}, "out"),
         (5, {"arm.r": {"to": (0.26, 0.44, -0.04), "pole": ELBOW_R, "hand": (0, 0, 0)}, "arm.l": {"to": (0.26, 0.44, 0.12), "pole": ELBOW_L, "hand": (0, 0, 0)},
               "chest": {"rot": (3, 0, 0)}}, "in"),
         (6, {"arm.r": {"to": (0.21, 0.45, -0.03), "pole": ELBOW_R, "hand": (-14, 0, 0)}, "arm.l": {"to": (0.21, 0.45, 0.11), "pole": ELBOW_L, "hand": (-14, 0, 0)},
               "chest": {"rot": (-3, 0, 0)}}, "out"),
         (7, {"arm.r": {"to": (0.26, 0.44, -0.04), "pole": ELBOW_R, "hand": (0, 0, 0)}, "arm.l": {"to": (0.26, 0.44, 0.12), "pole": ELBOW_L, "hand": (0, 0, 0)},
               "chest": {"rot": (3, 0, 0)}}, "in"),
         (8, {"arm.r": {"to": (0.21, 0.45, -0.03), "pole": ELBOW_R, "hand": (-14, 0, 0)}, "arm.l": {"to": (0.21, 0.45, 0.11), "pole": ELBOW_L, "hand": (-14, 0, 0)},
               "chest": {"rot": (-3, 0, 0)}}, "out"),
         (9, {"arm.r": {"to": (0.26, 0.44, -0.04), "pole": ELBOW_R, "hand": (0, 0, 0)}, "arm.l": {"to": (0.26, 0.44, 0.12), "pole": ELBOW_L, "hand": (0, 0, 0)},
               "chest": {"rot": (3, 0, 0)}}, "in"),
         (10, {"arm.r": {"to": (0.21, 0.45, -0.03), "pole": ELBOW_R, "hand": (-14, 0, 0)}, "arm.l": {"to": (0.21, 0.45, 0.11), "pole": ELBOW_L, "hand": (-14, 0, 0)},
               "chest": {"rot": (-3, 0, 0)}}, "out"),
         (11, {"arm.r": {"to": (0.26, 0.44, -0.04), "pole": ELBOW_R, "hand": (0, 0, 0)}, "arm.l": {"to": (0.26, 0.44, 0.12), "pole": ELBOW_L, "hand": (0, 0, 0)},
               "chest": {"rot": (3, 0, 0)}}, "in"),
         (12, {"arm.r": {"to": (0.21, 0.45, -0.03), "pole": ELBOW_R, "hand": (-14, 0, 0)}, "arm.l": {"to": (0.21, 0.45, 0.11), "pole": ELBOW_L, "hand": (-14, 0, 0)},
               "chest": {"rot": (-3, 0, 0)}}, "out"),
         (13, {"arm.r": {"to": (0.26, 0.44, -0.04), "pole": ELBOW_R, "hand": (0, 0, 0)}, "arm.l": {"to": (0.26, 0.44, 0.12), "pole": ELBOW_L, "hand": (0, 0, 0)},
               "chest": {"rot": (3, 0, 0)}}, "in"),
         (14, {"arm.r": {"to": (0.21, 0.45, -0.03), "pole": ELBOW_R, "hand": (-14, 0, 0)}, "arm.l": {"to": (0.21, 0.45, 0.11), "pole": ELBOW_L, "hand": (-14, 0, 0)},
               "chest": {"rot": (-3, 0, 0)}}, "out"),
         (15, {"arm.r": {"to": (0.26, 0.44, -0.04), "pole": ELBOW_R, "hand": (0, 0, 0)}, "arm.l": {"to": (0.26, 0.44, 0.12), "pole": ELBOW_L, "hand": (0, 0, 0)},
               "chest": {"rot": (3, 0, 0)}}, "in"),
         (16, {"mech.l": AIM_L, "mech.r": AIM_R}),
         (18, {"hips": {"at": (0, -0.04, 0), "rot": (8, 0, 0)}, "chest": {"rot": (0, 0, 0)},
               "mech.l": {"to": REST_TIP_L, "pole": MECH_L}, "mech.r": {"to": REST_TIP_R, "pole": MECH_R}}, "out"),
         (22, {"hips": {"at": (0, 0.09, 0), "rot": (-40, 0, 0)}, "spine": {"rot": (10, 0, 0)},
               "leg.r": {"to": (0.22, 0.24, -0.07), "pole": (0.3, 1, -0.2), "foot": (-50, 0, 0)},
               "leg.l": {"to": (0.22, 0.22, 0.15), "pole": (0.3, 1, 0.2), "foot": (-50, 0, 0)},
               "arm.r": {"off": (-0.05, 0.06, -0.07), "pole": (0, -1, -0.4)}, "arm.l": {"off": (-0.05, 0.06, 0.07), "pole": (0, -1, 0.4)}}, "in"),
         (27, {"hips": {"at": (0, 0.08, 0), "rot": (-38, 0, 0)}}),
         (33, {"hips": {"at": (0, -0.02, 0), "rot": (6, 0, 0)}, "spine": {"rot": (0, 0, 0)}, "leg.r": P, "leg.l": P}, "in"),
         (42, {"hips": {"at": (0, 0, 0), "rot": (0, 0, 0)}, "arm.r": None, "arm.l": None}, "inout"),
     ],
     "hits": [{"frame": 22, "bone": "foot.r", "t": 0.9}, {"frame": 22, "bone": "foot.l", "t": 0.9}],
     "data": {"kind": "ground", "total": 48, "events": shots([4, 6, 8, 10, 12, 14]), "holdLoop": {"from": 4, "to": 16, "max": 60},
              "boxes": [box(0, 22, 25, 4.0, 6, 45, 50, 105), box(1, 22, 25, 3.8, 6, 45, 50, 105)]}},

    # --- dash attack: a knee slide, both pistols thrust out in front, each one kicking as it goes off ---------------------------
    {"move": "dashAttack", "clip": "DudDud_DashAttack", "frames": 40,
     "keys": [
         (0, dict(FEET, **HANDS)),
         # out of the run he drops into a knee slide, pistols thrust out in front, the backpack arms locked behind them
         (3, {"hips": {"at": (0, -0.05, 0), "rot": (12, 0, 0)}, "tail": {"rot": (10, 0, 0)},
              "arm.r": {"to": (0.14, 0.40, -0.04), "pole": ELBOW_R}, "arm.l": {"to": (0.14, 0.40, 0.12), "pole": ELBOW_L}}, "out"),
         (8, {"hips": {"at": (0, -0.045, 0), "rot": (-10, 0, 0)}, "chest": {"rot": (4, 0, 0)}, "tail": {"rot": (24, 0, 0)},
              "leg.r": {"to": (-0.14, 0.10, -0.08), "pole": (1, -0.6, -0.1), "foot": (-20, 0, 0)},
              "leg.l": {"to": (0.18, 0.10, 0.12), "pole": (0.5, 1, 0.2), "foot": (-10, 0, 0)},
              "arm.r": {"to": (0.28, 0.36, -0.04), "pole": ELBOW_R}, "arm.l": {"to": (0.28, 0.36, 0.12), "pole": ELBOW_L},
              "mech.l": {"to": (0.36, 0.48, 0.30), "pole": (-0.3, 1, 0.5)}, "mech.r": {"to": (0.36, 0.52, -0.16), "pole": (-0.3, 1, -0.5)}}, "in"),
         # (each pistol kicking as it goes off through the slide)
         (12, {"arm.r": {"to": (0.24, 0.37, -0.04), "pole": ELBOW_R, "hand": (-12, 0, 0)}}, "out"),
         (14, {"arm.r": {"to": (0.28, 0.36, -0.04), "pole": ELBOW_R, "hand": (0, 0, 0)}, "arm.l": {"to": (0.24, 0.37, 0.12), "pole": ELBOW_L, "hand": (-12, 0, 0)}}, "out"),
         (16, {"arm.l": {"to": (0.28, 0.36, 0.12), "pole": ELBOW_L, "hand": (0, 0, 0)}}, "out"),
         (20, {"hips": {"at": (0, -0.045, 0), "rot": (-8, 0, 0)}}),
         # (the back knee comes up off the floor before the foot plants again)
         (24, {"hips": {"at": (0, -0.05, 0), "rot": (0, 0, 0)}, "leg.r": {"to": (-0.03, 0.07, -0.08), "pole": (1, -0.3, -0.1), "foot": (-10, 0, 0)},
               "leg.l": {"to": (0.08, 0.08, 0.12), "pole": (0.5, 1, 0.2), "foot": (0, 0, 0)}}, "inout"),
         (28, {"hips": {"at": (0, -0.03, 0), "rot": (6, 0, 0)}, "chest": {"rot": (0, 0, 0)}, "tail": {"rot": (0, 0, 0)},
               "leg.r": P, "leg.l": P, "arm.r": None, "arm.l": None,
               "mech.l": {"to": REST_TIP_L, "pole": MECH_L}, "mech.r": {"to": REST_TIP_R, "pole": MECH_R}}, "in"),
     ],
     "hits": [{"frame": 8, "bone": "hand.r"}, {"frame": 8, "bone": "hand.l"}],
     "data": {"kind": "ground", "total": 40, "slide": True, "traction": 0.35,
              "boxes": [box(0, 8, 12, 4.0, 10, 45, 55, 70), box(1, 8, 12, 3.8, 10, 45, 55, 70),
                        box(0, 13, 20, 3.4, 6, 60, 45, 55)]}},

    # --- forward tilt: the right backpack arm winds back and throws a magazine ---------------------------------------------------
    {"move": "ftilt", "clip": "DudDud_FTilt", "frames": 32,
     "keys": [
         (0, dict(FEET, **HANDS)),
         (6, {"mech.r": {"to": (-0.30, 0.98, -0.20), "pole": (-0.2, 1, -0.6)}, "chest": {"rot": (0, 8, 0)}}, "out"),
         (11, {"mech.r": {"to": (0.48, 0.74, -0.14), "pole": (0, 1, -0.5)}, "chest": {"rot": (4, -6, 0)}}, "in"),
         (15, {"mech.r": {"to": (0.50, 0.62, -0.12), "pole": (0, 1, -0.5)}}),
         (26, {"mech.r": {"to": REST_TIP_R, "pole": MECH_R}, "chest": {"rot": (0, 0, 0)}}),
     ],
     "hits": [{"frame": 10, "bone": "mech_forearm.r", "t": 1.0}],
     "data": {"kind": "ground", "total": 32, "events": [{"f": 11, "t": "proj", "id": "magazine", "x": 8, "y": 13}],
              "boxes": [box(0, 10, 12, 3.2, 3, 50, 30, 40)]}},

    # --- up tilt: both backpack arms swing up and clank together overhead -------------------------------------------------------
    {"move": "utilt", "clip": "DudDud_UTilt", "frames": 30,
     "keys": [
         (0, dict(FEET, **HANDS)),
         (5, {"hips": {"at": (0, -0.02, 0)}, "mech.l": {"to": (0.02, 0.50, 0.62), "pole": (0, 1, 1)},
              "mech.r": {"to": (0.02, 0.56, -0.52), "pole": (0, 1, -1)}}, "out"),
         (10, {"hips": {"at": (0, 0.01, 0)}, "mech.l": {"to": (0.10, 1.12, 0.18), "pole": (-0.3, 0.2, 1)},
               "mech.r": {"to": (0.10, 1.12, 0.12), "pole": (-0.3, 0.2, -1)}}, "in"),
         (14, {"mech.l": {"to": (0.10, 1.10, 0.19), "pole": (-0.3, 0.2, 1)}, "mech.r": {"to": (0.10, 1.10, 0.11), "pole": (-0.3, 0.2, -1)}}),
         (24, {"hips": {"at": (0, 0, 0)}, "mech.l": {"to": REST_TIP_L, "pole": MECH_L}, "mech.r": {"to": REST_TIP_R, "pole": MECH_R}}),
     ],
     "hits": [{"frame": 10, "bone": "mech_forearm.l", "t": 1.0}, {"frame": 10, "bone": "mech_forearm.r", "t": 1.0},
              {"frame": 8, "bone": "mech_forearm.l", "t": 1.0}],
     "data": {"kind": "ground", "total": 30,
              "boxes": [box(2, 8, 9, 4.0, 6, 80, 40, 80), box(0, 10, 12, 4.6, 9, 90, 45, 95), box(1, 10, 12, 4.6, 9, 90, 45, 95)]}},

    # --- down tilt: crouched, the backpack arms out low like a top's blades, one quick spin hitting both sides ------------------
    {"move": "dtilt", "clip": "DudDud_DTilt", "frames": 28,
     "keys": [
         (0, dict(FEET, **HANDS)),
         (4, {"hips": {"at": (0, -0.04, 0), "rot": (10, 0, 0)},
              "leg.l": {"to": (0.02, 0.135, 0.20), "pole": (1, 0.3, 0.3), "rel": 1}, "leg.r": {"to": (0.0, 0.135, -0.12), "pole": (1, 0.3, -0.3), "rel": 1},
              "arm.r": {"to": (0.14, 0.34, -0.20), "pole": ELBOW_R, "rel": 1}, "arm.l": {"to": (0.14, 0.34, 0.26), "pole": ELBOW_L, "rel": 1},
              "mech.l": {"to": (0.05, 0.20, 0.55), "pole": (0, 1, 1), "rel": 1}, "mech.r": {"to": (0.05, 0.24, -0.38), "pole": (0, 1, -1), "rel": 1}}, "out"),
         (9, {"hips": {"at": (0, -0.04, 0), "rot": (10, 180, 0)}}, "linear"),
         (14, {"hips": {"at": (0, -0.04, 0), "rot": (10, 360, 0)}}, "linear"),
         (17, {"hips": {"at": (0, -0.04, 0), "rot": (10, 365, 0)}}, "out"),
         (27, {"hips": {"at": (0, 0, 0), "rot": (0, 360, 0)}, "leg.l": None, "leg.r": None, "arm.r": None, "arm.l": None,
               "mech.l": None, "mech.r": None}),
     ],
     "hits": [{"frame": 6, "bone": "mech_forearm.l", "t": 1.0}, {"frame": 11, "bone": "mech_forearm.l", "t": 1.0}],
     "data": {"kind": "ground", "total": 28,
              "boxes": [box(0, 6, 8, 4.4, 7, 150, 40, 70), box(1, 11, 13, 4.4, 7, 30, 40, 70)]}},  # (claw behind him on 6, in front on 11)

    # --- forward smash: both pistols drawn back by the shoulders, then slammed forward together, the recoil throwing him back -
    {"move": "fsmash", "clip": "DudDud_FSmash", "frames": 56,
     "keys": [
         (0, dict(FEET, **HANDS)),
         # pistols drawn back beside his shoulders, the backpack arms compressed like springs; held through the charge
         (6, {"hips": {"at": (0, -0.06, 0), "rot": (12, 0, 0)}, "chest": {"rot": (-6, 0, 0)}, "tail": {"rot": (-12, 6, 0)},
              "arm.r": {"to": (0.0, 0.52, -0.22), "pole": (0.3, -1, -1)}, "arm.l": {"to": (0.0, 0.52, 0.30), "pole": (0.3, -1, 1)},
              "mech.l": {"to": (0.0, 0.62, 0.40), "pole": MECH_L}, "mech.r": {"to": (-0.04, 0.68, -0.34), "pole": MECH_R}}, "out"),
         (10, {"hips": {"at": (0, -0.07, 0), "rot": (14, 0, 0)}, "tail": {"rot": (-12, -6, 0)}}),
         # released: both arms and both backpack arms slam forward together
         (17, {"hips": {"at": (0, -0.03, 0), "rot": (8, 0, 0)}, "chest": {"rot": (8, 0, 0)}, "tail": {"rot": (6, 0, 0)},
               "arm.r": {"to": (0.30, 0.46, -0.04), "pole": ELBOW_R}, "arm.l": {"to": (0.30, 0.46, 0.12), "pole": ELBOW_L},
               "mech.l": AIM_L, "mech.r": AIM_R}, "in"),
         # the blast's recoil throws him back: arms and backpack arms kicked up and in
         (23, {"hips": {"at": (0, -0.03, 0), "rot": (8, 0, 0)}, "mech.l": AIM_L, "mech.r": AIM_R,
               "arm.r": {"to": (0.30, 0.46, -0.04), "pole": ELBOW_R}, "arm.l": {"to": (0.30, 0.46, 0.12), "pole": ELBOW_L}}),
         (26, {"hips": {"at": (0, -0.02, 0), "rot": (-8, 0, 0)}, "chest": {"rot": (-8, 0, 0)}, "tail": {"rot": (18, 0, 0)},
               "arm.r": {"to": (0.22, 0.50, -0.04), "pole": ELBOW_R, "hand": (-28, 0, 0)}, "arm.l": {"to": (0.22, 0.50, 0.12), "pole": ELBOW_L, "hand": (-28, 0, 0)},
               "mech.l": {"to": (0.36, 0.66, 0.26), "pole": (-0.3, 1, 0.5)}, "mech.r": {"to": (0.36, 0.72, -0.12), "pole": (-0.3, 1, -0.5)}}, "out"),
         (32, {"hips": {"at": (0, -0.03, 0), "rot": (-4, 0, 0)}, "arm.r": {"to": (0.22, 0.48, -0.04), "pole": ELBOW_R, "hand": (0, 0, 0)},
               "arm.l": {"to": (0.22, 0.48, 0.12), "pole": ELBOW_L, "hand": (0, 0, 0)}}),
         (42, {"hips": {"at": (0, 0, 0), "rot": (0, 0, 0)}, "chest": {"rot": (0, 0, 0)}, "tail": {"rot": (0, 0, 0)},
               "arm.r": None, "arm.l": None,
               "mech.l": {"to": REST_TIP_L, "pole": MECH_L}, "mech.r": {"to": REST_TIP_R, "pole": MECH_R}}, "inout"),
     ],
     "hits": [{"frame": 20, "bone": "hand.r"}, {"frame": 20, "bone": "hand.l"}],
     "data": {"kind": "ground", "total": 56, "charge": {"frame": 10, "max": 60},
              "events": [{"f": 17, "t": "vel", "x": 2.4}, {"f": 30, "t": "velMul", "x": 0.3}],
              "boxes": [box(0, 20, 23, 4.6, 16, 40, 35, 98), box(1, 20, 23, 3.8, 14, 40, 35, 95)]}},

    # --- up smash: a monkey-fist uppercut (the claws take the pistols) -----------------------------------------------------------
    {"move": "usmash", "clip": "DudDud_USmash", "frames": 48,
     "keys": [
         (0, dict(FEET, **HANDS)),
         *handover(1, 3),
         (9, {"hips": {"at": (0, -0.05, 0), "rot": (12, 0, 0)}, "arm.r": {"to": (0.10, 0.30, -0.16), "pole": (-1, -0.3, -0.3)}}, "out"),
         (12, {"hips": {"at": (0, -0.01, 0), "rot": (2, 0, 0)}, "arm.r": {"to": (0.22, 0.46, -0.10), "pole": (0, -1, -1)}}, "in"),
         (14, {"hips": {"at": (0, 0.03, 0), "rot": (-8, 0, 0)}, "chest": {"rot": (-6, 10, 0)},
               "arm.r": {"to": (0.14, 0.62, -0.10), "pole": (0, -1, -1)}, "arm.l": {"to": (0.0, 0.40, 0.26), "pole": ELBOW_L}}, "linear"),
         (22, {"arm.r": {"to": (0.14, 0.62, -0.10), "pole": (0, -1, -1)}}),
         *finish(38, "arm.r", "arm.l", hips={"at": (0, 0, 0), "rot": (0, 0, 0)}, chest={"rot": (0, 0, 0)}),
     ],
     "hits": [{"frame": 14, "bone": "hand.r"}, {"frame": 14, "bone": "lowerarm.r", "t": 0.5}],
     "data": {"kind": "ground", "total": 48, "charge": {"frame": 10, "max": 60},
              "boxes": [box(0, 14, 17, 4.4, 16, 88, 32, 98), box(1, 14, 17, 3.6, 14, 88, 32, 95)]}},

    # --- down smash: the backpack arms rise (the charge), then slam the floor in front and behind --------------------------------
    {"move": "dsmash", "clip": "DudDud_DSmash", "frames": 50,
     "keys": [
         (0, dict(FEET, **HANDS)),
         (8, {"hips": {"at": (0, 0.01, 0)}, "mech.l": {"to": (0.0, 1.20, 0.30), "pole": (-1, 0.2, 0.4)},
              "mech.r": {"to": (-0.05, 1.24, -0.12), "pole": (-1, 0.2, -0.4)}}, "out"),
         (14, {"hips": {"at": (0, -0.05, 0), "rot": (14, 0, 0)}, "mech.l": {"to": (0.42, 0.20, 0.32), "pole": (0, 1, 0.5)},
               "mech.r": {"to": (-0.40, 0.24, -0.16), "pole": (0, 1, -0.5)}}, "in"),
         (22, {"hips": {"at": (0, -0.045, 0), "rot": (12, 0, 0)}}),
         (36, {"hips": {"at": (0, 0, 0), "rot": (0, 0, 0)}, "mech.l": {"to": REST_TIP_L, "pole": MECH_L},
               "mech.r": {"to": REST_TIP_R, "pole": MECH_R}}),
     ],
     "hits": [{"frame": 14, "bone": "mech_forearm.l", "t": 1.0}, {"frame": 14, "bone": "mech_forearm.r", "t": 1.0}],
     "data": {"kind": "ground", "total": 50, "charge": {"frame": 10, "max": 60},
              "boxes": [box(0, 14, 16, 5.0, 14, 35, 30, 95), box(1, 14, 16, 5.0, 14, 145, 30, 95)]}},

    # --- neutral air: a spin, shooting both ways -------------------------------------------------------------------------------
    {"move": "nair", "clip": "DudDud_NAir", "frames": 38, "air": True,
     "keys": [
         (0, HANDS),
         (4, {"hips": {"rot": (0, 0, 0)},
              "arm.r": {"to": (0.22, 0.44, -0.12), "pole": ELBOW_R, "rel": 1}, "arm.l": {"to": (-0.20, 0.44, 0.24), "pole": (-1, -1, 0.5), "rel": 1},
              "leg.r": {"to": (0.10, 0.12, -0.10), "pole": (1, 0.3, 0), "rel": 1}, "leg.l": {"to": (0.04, 0.14, 0.16), "pole": (1, 0.3, 0.2), "rel": 1}}, "out"),
         (22, {"hips": {"rot": (0, 360, 0)}}, "linear"),
         (25, {"hips": {"rot": (0, 365, 0)}}, "out"),
         (37, {"hips": {"rot": (0, 360, 0)}, "arm.r": None, "arm.l": None, "leg.r": None, "leg.l": None}),
     ],
     "hits": [{"frame": 8, "bone": "spine"}],
     "data": {"kind": "air", "total": 38, "landingLag": 8, "autoCancel": [2, 30],
              "events": shots([6, 14], x=6, y=7) + shots([10, 18], x=6, y=7, flip=True),
              "boxes": [box(0, 4, 22, 6.0, 2, 361, 10, 60, rehit=6)]}},

    # --- forward air: both backpack arms come over the top and spike in front -----------------------------------------------------
    {"move": "fair", "clip": "DudDud_FAir", "frames": 40, "air": True,
     "keys": [
         (0, HANDS),
         (8, {"hips": {"rot": (-8, 0, 0)}, "mech.l": {"to": (-0.20, 1.10, 0.30), "pole": (-1, 0.3, 0.4)},
              "mech.r": {"to": (-0.24, 1.12, -0.12), "pole": (-1, 0.3, -0.4)}}, "out"),
         (14, {"hips": {"rot": (14, 0, 0)}, "mech.l": {"to": (0.46, 0.10, 0.26), "pole": (0.2, 1, 0.5)},
               "mech.r": {"to": (0.46, 0.12, -0.10), "pole": (0.2, 1, -0.5)}}, "in"),
         (22, {"hips": {"rot": (12, 0, 0)}}),
         (32, {"hips": {"rot": (0, 0, 0)}, "mech.l": {"to": REST_TIP_L, "pole": MECH_L}, "mech.r": {"to": REST_TIP_R, "pole": MECH_R}}),
     ],
     "hits": [{"frame": 14, "bone": "mech_forearm.l", "t": 1.0}, {"frame": 14, "bone": "mech_forearm.r", "t": 1.0},
              {"frame": 12, "bone": "mech_forearm.l", "t": 1.0}],
     "data": {"kind": "air", "total": 40, "landingLag": 16, "autoCancel": [2, 32],
              "boxes": [box(2, 12, 13, 4.2, 9, 45, 30, 80), box(0, 14, 16, 4.6, 13, 280, 25, 85, hitlag=1.3),
                        box(1, 14, 16, 4.6, 13, 280, 25, 85, hitlag=1.3)]}},

    # --- back air: the claws take the pistols and fire behind him ----------------------------------------------------------------
    {"move": "bair", "clip": "DudDud_BAir", "frames": 40, "air": True,
     "keys": [
         (0, HANDS),
         *handover(1, 3),
         (6, {"mech.l": {"to": (-0.46, 0.62, 0.30), "pole": (0.3, 1, 0.4)}, "mech.r": {"to": (-0.46, 0.68, -0.12), "pole": (0.3, 1, -0.4)}}, "out"),
         (9, {"hips": {"rot": (-6, 0, 0)}}),
         (16, {"hips": {"rot": (0, 0, 0)}}),
         giveback(30),
         (30, dict(HANDS, **{"mech.l": GRAB_L, "mech.r": GRAB_R})),
     ],
     "hits": [{"frame": 8, "bone": "mech_forearm.l", "t": 1.0}],
     "data": {"kind": "air", "total": 40, "landingLag": 10, "autoCancel": [2, 30], "events": shots([8, 12], x=8, y=10, flip=True),
              "boxes": [box(0, 8, 10, 3.4, 4, 150, 30, 60)]}},

    # --- up air: a monkey-fist punch straight up ----------------------------------------------------------------------------------
    {"move": "uair", "clip": "DudDud_UAir", "frames": 34, "air": True,
     "keys": [
         (0, HANDS),
         *handover(1, 3),
         (5, {"arm.r": {"to": (0.08, 0.38, -0.14), "pole": (-1, -0.3, -0.3)}}, "out"),
         (7, {"hips": {"rot": (-6, 0, 0)}, "arm.r": {"to": (0.21, 0.48, -0.10), "pole": (0, -1, -1)}}, "in"),
         (8, {"hips": {"rot": (-10, 0, 0)}, "chest": {"rot": (-6, 8, 0)}, "arm.r": {"to": (0.13, 0.63, -0.10), "pole": (0, -1, -1)}}, "linear"),
         (14, {"arm.r": {"to": (0.12, 0.62, -0.10), "pole": (0, -1, -1)}}),
         *finish(26, "arm.r", chest={"rot": (0, 0, 0)}, hips={"rot": (0, 0, 0)}),
     ],
     "hits": [{"frame": 8, "bone": "hand.r"}, {"frame": 8, "bone": "lowerarm.r", "t": 0.5}],
     "data": {"kind": "air", "total": 34, "landingLag": 7, "autoCancel": [2, 24],
              "boxes": [box(0, 8, 11, 4.0, 8, 85, 35, 95), box(1, 8, 11, 3.4, 7, 85, 35, 95)]}},

    # --- down air: knees up, both pistols turned down under him and fired (it spikes) ------------------------------------------
    {"move": "dair", "clip": "DudDud_DAir", "frames": 40, "air": True,
     "keys": [
         (0, HANDS),
         # knees pulled up, pistols in to his chest, the backpack arms turning them down underneath him
         (6, {"hips": {"rot": (-6, 0, 0)}, "tail": {"rot": (-16, 0, 0)},
              "leg.r": {"off": (0.05, 0.13, 0)}, "leg.l": {"off": (0.05, 0.13, 0)},
              "arm.r": {"to": (0.12, 0.40, -0.06), "pole": ELBOW_R}, "arm.l": {"to": (0.12, 0.40, 0.14), "pole": ELBOW_L},
              "mech.l": {"to": (0.10, 0.44, 0.42), "pole": (0, 1, 1)}, "mech.r": {"to": (0.06, 0.50, -0.36), "pole": (0, 1, -1)}}, "out"),
         (11, {"hips": {"rot": (-8, 0, 0)}}),
         # thrust straight down and fired: the recoil jolts him up
         (13, {"hips": {"at": (0, 0.02, 0), "rot": (6, 0, 0)}, "tail": {"rot": (20, 0, 0)},
               "arm.r": {"to": (0.10, 0.28, -0.10), "pole": (-1, 0, -0.4), "hand": (50, 0, 0)},
               "arm.l": {"to": (0.10, 0.28, 0.18), "pole": (-1, 0, 0.4), "hand": (50, 0, 0)}}, "in"),
         (19, {"hips": {"at": (0, 0.015, 0), "rot": (4, 0, 0)}}),
         (32, {"hips": {"at": (0, 0, 0), "rot": (0, 0, 0)}, "tail": {"rot": (0, 0, 0)}, "leg.r": None, "leg.l": None,
               "arm.r": None, "arm.l": None, "mech.l": {"to": REST_TIP_L, "pole": MECH_L}, "mech.r": {"to": REST_TIP_R, "pole": MECH_R}}, "inout"),
     ],
     "hits": [{"frame": 13, "bone": "hand.r"}, {"frame": 13, "bone": "hand.l"}],
     "data": {"kind": "air", "total": 40, "landingLag": 14, "autoCancel": [2, 30],
              "boxes": [box(0, 13, 16, 4.0, 12, 270, 20, 80, hitlag=1.3), box(1, 13, 16, 3.4, 9, 361, 30, 80)]}},
]

# --- states: idle, walk, run (and dash), jump squat, air, fall, landing ----------------------------------------------------
# "travel" is the ground a walk / run loop covers (metres): apply.py makes it the clip's stride, so the feet keep to the floor.
import math
from loco import gait, idle, TAU


def sway(amount):
    """The tail and the backpack arms drifting along with a cycle."""
    return lambda p: {"tail": {"rot": (0, amount * math.sin(TAU * p), 0)},
                      "mech.l": {"off": (0, 0.012 * math.sin(TAU * p), 0)},
                      "mech.r": {"off": (0, 0.012 * math.sin(TAU * p + 1.5), 0)}}


def monkey_idle(frames, step=3):
    """A monkey's idle: hunched and springy, weight rocking from foot to foot, a little bounce on each, the arms hanging
    low and loose, the tail swishing."""
    keys = []
    for f in range(0, frames, step):
        p = f / frames
        rock = math.sin(TAU * p)               # side to side, once a loop
        bounce = 0.5 - 0.5 * math.cos(2 * TAU * p)  # down on each foot
        keys.append((f, {
            "hips": {"at": (0, -0.03 - 0.012 * bounce, 0), "rot": (10, 4 * rock, 3 * rock)},
            "chest": {"rot": (6 + 2 * bounce, -5 * rock, -2 * rock)},
            "leg.l": "plant", "leg.r": "plant",
            "arm.r": {"off": (0.02 + 0.01 * rock, -0.03 + 0.008 * bounce, 0)},
            "arm.l": {"off": (0.02 - 0.01 * rock, -0.03 + 0.008 * bounce, 0)},
            "tail": {"rot": (-6, 9 * math.sin(TAU * p + 1.2), 0)},
            "mech.l": {"off": (0, 0.015 * math.sin(TAU * p), 0)}, "mech.r": {"off": (0, 0.015 * math.sin(TAU * p + 1.5), 0)},
        }, "linear"))
    return keys


def monkey(tail_pitch, tail_swish):
    """The tail held up (a run) or loose, swishing with the cycle; the backpack arms bobbing along."""
    return lambda p: {"tail": {"rot": (tail_pitch, tail_swish * math.sin(TAU * p), 0)},
                      "mech.l": {"off": (0, 0.015 * math.sin(2 * TAU * p), 0)},
                      "mech.r": {"off": (0, 0.015 * math.sin(2 * TAU * p + 1.5), 0)}}


# His own lively little-monkey movement: hunched, bouncy, a low bounding run with the tail up, a deep spring into jumps.
STATES = [
    {"move": "idle", "state": ["idle"], "clip": "DudDud_Idle", "frames": 73, "loop": True, "keys": monkey_idle(72)},
    # (a scampering skip, then a bounding gallop: each foot down only a short while, so a loop covers the ground the game
    # moves him; "travel" is a loop's ground in metres, the game advancing the clip by the distance he goes: no skating)
    {"move": "walk", "state": ["walk"], "clip": "DudDud_Walk", "frames": 25, "loop": True, "travel": 0.24 / 0.22,
     "keys": gait(24, stride=0.24, duty=0.22, lift=0.07, drop=0.04, bob=0.03, lean=16, yaw=10, arm_swing=0.04,
                  arm_lift=-0.02, low_at="stance", extra=monkey(-6, 10), foot_len=0.13)},
    {"move": "run", "state": ["run", "dash"], "clip": "DudDud_Run", "frames": 17, "loop": True, "travel": 0.26 / 0.13,
     "keys": gait(16, stride=0.26, duty=0.13, lift=0.10, drop=0.06, bob=0.045, lean=28, yaw=8, arm_swing=0.055,
                  arm_lift=0.0, low_at="stance", extra=monkey(-22, 8), foot_len=0.13)},
    {"move": "jumpSquat", "state": ["jumpSquat"], "clip": "DudDud_JumpSquat", "frames": 10,
     "keys": [(4, dict(FEET, hips={"at": (0, -0.07, 0), "rot": (20, 0, 0)}, chest={"rot": (8, 0, 0)}, tail={"rot": (-14, 0, 0)},
                       **{"arm.r": {"off": (-0.05, -0.03, 0)}, "arm.l": {"off": (-0.05, -0.03, 0)}}), "out"),
              (5, {}),
              (9, {"hips": {"at": (0, 0.015, 0), "rot": (-6, 0, 0)}, "chest": {"rot": (-6, 0, 0)}, "tail": {"rot": (14, 0, 0)},
                   "leg.r": {"off": (0, 0.05, 0), "foot": (20, 0, 0)}, "leg.l": {"off": (0, 0.05, 0), "foot": (20, 0, 0)},
                   "arm.r": {"off": (0.04, 0.09, 0)}, "arm.l": {"off": (0.04, 0.09, 0)}}, "in")]},
    {"move": "air", "state": ["air"], "clip": "DudDud_Air", "frames": 49, "loop": True, "air": True,
     "keys": [(0, {"hips": {"rot": (-6, 0, 0)}, "leg.r": {"off": (0.07, 0.13, 0)}, "leg.l": {"off": (-0.02, 0.08, 0)},
                   "arm.r": {"off": (0.03, 0.06, -0.02)}, "arm.l": {"off": (0.03, 0.065, 0.02)}, "tail": {"rot": (12, 6, 0)}}),
              (24, {"hips": {"rot": (-3, 0, 0)}, "leg.r": {"off": (0.075, 0.14, 0)}, "leg.l": {"off": (-0.015, 0.09, 0)},
                    "arm.r": {"off": (0.03, 0.07, -0.02)}, "arm.l": {"off": (0.03, 0.075, 0.02)}, "tail": {"rot": (16, -6, 0)}})]},
    {"move": "fall", "state": ["fall"], "clip": "DudDud_Fall", "frames": 37, "loop": True, "air": True,
     "keys": [(0, {"hips": {"rot": (5, 0, 0)}, "leg.r": {"off": (0.02, 0.03, 0), "foot": (15, 0, 0)},
                   "leg.l": {"off": (-0.03, 0.04, 0), "foot": (10, 0, 0)}, "tail": {"rot": (-8, 0, 0)},
                   "arm.r": {"off": (0, 0.06, -0.02)}, "arm.l": {"off": (0, 0.06, 0.02)}}),
              (18, {"hips": {"rot": (6, 0, 0)}, "tail": {"rot": (-10, 4, 0)},
                    "arm.r": {"off": (0, 0.07, -0.03)}, "arm.l": {"off": (0, 0.07, 0.03)}})]},
    {"move": "land", "state": ["land"], "clip": "DudDud_Land", "frames": 16, "stance_end": True,
     "keys": [(0, dict(FEET, hips={"at": (0, -0.03, 0), "rot": (6, 0, 0)})),
              (3, {"hips": {"at": (0, -0.07, 0), "rot": (18, 0, 0)}, "chest": {"rot": (6, 0, 0)}, "tail": {"rot": (-12, 0, 0)},
                   "arm.r": {"off": (0.03, -0.04, 0)}, "arm.l": {"off": (0.03, -0.04, 0)}}, "out"),
              (9, {"hips": {"at": (0, -0.025, 0), "rot": (10, 0, 0)}, "tail": {"rot": (4, 0, 0)}})]},
]
# --- grabs, holds, throws, getting up, the ledge, specials (Phase B) --------------------------------------------------
# The grab family keeps the pistols in his hands all the way through (grab, hold, pummel, throws), so nothing jumps
# between hand and claw. Lying down he's on his front (the backpack up, out of the floor); on a ledge he hangs by the
# backpack claws.
MECH_REL = {"mech.l": {"to": REST_TIP_L, "pole": MECH_L, "rel": 1}, "mech.r": {"to": REST_TIP_R, "pole": MECH_R, "rel": 1}}
LIE = dict(HANDS, **MECH_REL, **{
    "hips": {"at": (0, -0.12, 0), "rot": (84, 0, 0)}, "spine": {"rot": (4, 0, 0)}, "tail": {"rot": (-10, 0, 0)},
    "leg.r": {"to": (-0.20, 0.05, -0.08), "pole": (0, -1, 0), "foot": (75, 0, 0)},
    "leg.l": {"to": (-0.20, 0.05, 0.14), "pole": (0, -1, 0), "foot": (75, 0, 0)},
    "arm.r": {"to": (0.16, 0.05, -0.20), "pole": (-1, 1, -0.5)}, "arm.l": {"to": (0.16, 0.05, 0.28), "pole": (-1, 1, 0.5)}})
STAND = {"hips": {"at": (0, 0, 0), "rot": (0, 0, 0)}, "spine": {"rot": (0, 0, 0)}, "tail": {"rot": (0, 0, 0)},
         "leg.r": P, "leg.l": P, "arm.r": None, "arm.l": None, "mech.l": None, "mech.r": None}
HOLD = dict(FEET, **HANDS, **{"arm.r": {"to": (0.20, 0.44, -0.04), "pole": ELBOW_R}, "arm.l": {"to": (0.20, 0.44, 0.14), "pole": ELBOW_L},
                              "chest": {"rot": (4, 0, 0)}})
HANG = dict(HANDS, **{"hips": {"at": (0, 0.02, 0), "rot": (-4, 0, 0)}, "tail": {"rot": (14, 0, 0)},
                      "mech.l": {"to": (0.30, 0.98, 0.30), "pole": (-1, 0.4, 0.5)}, "mech.r": {"to": (0.30, 0.98, -0.10), "pole": (-1, 0.4, -0.5)},
                      "leg.r": {"off": (0.02, 0.03, 0), "foot": (25, 0, 0)}, "leg.l": {"off": (-0.02, 0.05, 0), "foot": (20, 0, 0)},
                      "arm.r": {"off": (0.0, 0.03, 0)}, "arm.l": {"off": (0.0, 0.03, 0)}})


def held(frames, pose):
    return [(0, pose), (frames - 1, pose)]


EXTRA_STATES = [
    {"move": "lie", "state": ["lie"], "clip": "DudDud_Lie", "frames": 61, "loop": True, "air": True,
     "keys": [(0, LIE), (30, dict(LIE, hips={"at": (0, -0.115, 0), "rot": (84, 0, 0)}, tail={"rot": (-4, 8, 0)}))]},
    {"move": "lieDown", "state": ["lieDown"], "clip": "DudDud_LieDown", "frames": 27, "air": True,
     "keys": [(0, HANDS), (8, {"hips": {"at": (0, -0.02, 0), "rot": (40, 0, 0)}, "arm.r": {"to": (0.20, 0.28, -0.18), "pole": (-1, 0, -0.5)},
                               "arm.l": {"to": (0.20, 0.28, 0.26), "pole": (-1, 0, 0.5)}}, "in"),
              (14, dict(LIE, hips={"at": (0, -0.11, 0), "rot": (86, 0, 0)}), "in"), (18, dict(LIE, hips={"at": (0, -0.10, 0), "rot": (82, 0, 0)})),
              (26, LIE)]},
    {"move": "getUp", "state": ["getUp"], "clip": "DudDud_GetUp", "frames": 27, "air": True,
     "keys": [(0, LIE), (8, {"hips": {"at": (0, -0.08, 0), "rot": (50, 0, 0)}, "arm.r": {"to": (0.20, 0.10, -0.16), "pole": (-1, 0, -1)},
                             "arm.l": {"to": (0.20, 0.10, 0.24), "pole": (-1, 0, 1)}, "leg.r": {"to": (0.0, 0.10, -0.08), "pole": (1, 0.3, 0)},
                             "leg.l": {"to": (0.04, 0.10, 0.14), "pole": (1, 0.3, 0)}}),
              (16, {"hips": {"at": (0, -0.05, 0), "rot": (16, 0, 0)}, "leg.r": P, "leg.l": P, "arm.r": None, "arm.l": None, "spine": {"rot": (0, 0, 0)},
                    "tail": {"rot": (0, 0, 0)}, "mech.l": None, "mech.r": None}, "out"),
              (26, STAND)]},
    {"move": "grabHold", "state": ["grabHold"], "clip": "DudDud_GrabHold", "frames": 21, "keys": held(21, HOLD)},
    {"move": "hang", "state": ["hang", "ledgeWait"], "clip": "DudDud_Hang", "frames": 41, "loop": True, "air": True,
     "keys": [(0, HANG), (20, dict(HANG, **{"leg.r": {"off": (0.03, 0.04, 0), "foot": (22, 0, 0)}, "leg.l": {"off": (-0.01, 0.06, 0), "foot": (24, 0, 0)},
                                          "tail": {"rot": (10, 8, 0)}}))]},
]


def lift_claws(f, **pose):
    return (f, dict({"mech.l": {"to": REST_TIP_L, "pole": MECH_L}, "mech.r": {"to": REST_TIP_R, "pole": MECH_R}}, **pose))


MORE_MOVES = [
    # --- grabs: monkey hands (standing, pivot), the claws (dash), pistols kept in his hands -------------------------------
    {"move": "grab", "clip": "DudDud_Grab", "frames": 34,
     "keys": [(0, dict(FEET, **HANDS)),
              (3, {"chest": {"rot": (-2, 0, 0)}, "arm.r": {"to": (0.10, 0.44, -0.10), "pole": ELBOW_R}, "arm.l": {"to": (0.10, 0.44, 0.20), "pole": ELBOW_L}}, "out"),
              (6, {"chest": {"rot": (8, 0, 0)}, "hips": {"rot": (6, 0, 0)},
                   "arm.r": {"to": (0.27, 0.45, -0.04), "pole": ELBOW_R}, "arm.l": {"to": (0.27, 0.45, 0.14), "pole": ELBOW_L}}, "in"),
              (12, {"arm.r": {"to": (0.25, 0.45, -0.04), "pole": ELBOW_R}, "arm.l": {"to": (0.25, 0.45, 0.14), "pole": ELBOW_L}}),
              (26, {"chest": {"rot": (0, 0, 0)}, "hips": {"rot": (0, 0, 0)}, "arm.r": None, "arm.l": None})],
     "hits": [{"frame": 6, "bone": "hand.r"}, {"frame": 6, "bone": "spine"}],
     "data": {"kind": "grab", "total": 34,
              "boxes": [box(0, 6, 7, 4.2, 0, 0, 0, 0, type="grab"), box(1, 6, 7, 3.5, 0, 0, 0, 0, type="grab")]}},
    {"move": "dashGrab", "clip": "DudDud_DashGrab", "frames": 42,
     "keys": [(0, dict(FEET, **HANDS)),
              (5, {"hips": {"rot": (8, 0, 0)}, "mech.l": {"to": (0.10, 0.80, 0.40), "pole": (-1, 0.5, 0.4)}, "mech.r": {"to": (0.10, 0.84, -0.20), "pole": (-1, 0.5, -0.4)}}, "out"),
              (9, {"hips": {"rot": (14, 0, 0)}, "mech.l": {"to": (0.56, 0.46, 0.22), "pole": (-0.3, 1, 0.5)}, "mech.r": {"to": (0.56, 0.50, -0.06), "pole": (-0.3, 1, -0.5)}}, "in"),
              (14, {"mech.l": {"to": (0.54, 0.46, 0.22), "pole": (-0.3, 1, 0.5)}, "mech.r": {"to": (0.54, 0.50, -0.06), "pole": (-0.3, 1, -0.5)}}),
              lift_claws(30, hips={"rot": (0, 0, 0)})],
     "hits": [{"frame": 9, "bone": "mech_forearm.l", "t": 1.0}, {"frame": 9, "bone": "mech_forearm.r", "t": 0.6}],
     "data": {"kind": "grab", "total": 42, "slide": True,
              "boxes": [box(0, 9, 10, 4.2, 0, 0, 0, 0, type="grab"), box(1, 9, 10, 3.5, 0, 0, 0, 0, type="grab")]}},
    # (the pivot grab: the standing grab, see ALIASES)

    # --- pummel: held in his hands, the right claw punches them --------------------------------------------------------------
    {"move": "pummel", "clip": "DudDud_Pummel", "frames": 14,
     "keys": [(0, HOLD), (1, {"mech.r": {"to": (0.0, 0.80, -0.18), "pole": (-1, 0.5, -0.4)}}, "out"),
              (3, {"mech.r": {"to": (0.36, 0.52, -0.06), "pole": (-0.3, 1, -0.5)}}, "in"),
              (13, dict(HOLD, **{"mech.r": {"to": REST_TIP_R, "pole": MECH_R}}))],
     "hits": [], "data": {"kind": "pummel", "total": 14, "pummel": {"frame": 3, "dmg": 1.5}}},

    # --- throws ----------------------------------------------------------------------------------------------------------------
    # forward: the claws take them from his hands, lift them overhead and hurl them forward
    {"move": "fthrow", "clip": "DudDud_FThrow", "frames": 32,
     "keys": [(0, HOLD), (3, {"mech.l": {"to": (0.24, 0.52, 0.22), "pole": (-0.3, 1, 0.5)}, "mech.r": {"to": (0.24, 0.54, -0.04), "pole": (-0.3, 1, -0.5)},
                              "arm.r": None, "arm.l": None, "chest": {"rot": (0, 0, 0)}}),
              (10, {"hips": {"rot": (-10, 0, 0)}, "mech.l": {"to": (-0.06, 1.14, 0.24), "pole": (-1, 0.3, 0.4)}, "mech.r": {"to": (-0.06, 1.16, -0.04), "pole": (-1, 0.3, -0.4)}}, "out"),
              (14, {"hips": {"rot": (12, 0, 0)}, "mech.l": {"to": (0.46, 0.78, 0.24), "pole": (0, 1, 0.5)}, "mech.r": {"to": (0.46, 0.80, -0.04), "pole": (0, 1, -0.5)}}, "in"),
              lift_claws(26, hips={"rot": (0, 0, 0)})],
     "hits": [], "data": {"kind": "throw", "total": 32, "hold": [{"f": 1, "x": 3.2, "y": 7.0, "vh": -0.5}, {"f": 3, "x": 3.8, "y": 8.5, "vh": -0.5}, {"f": 10, "x": -0.9, "y": 18.0, "vh": -0.5}, {"f": 14, "x": 7.3, "y": 12.5, "vh": -0.5}], "throw": {"frame": 14, "dmg": 9, "angle": 40, "bkb": 65, "kbg": 60, "releaseX": 9, "releaseY": 14}}},
    # back: the claws swing them over and behind him
    {"move": "bthrow", "clip": "DudDud_BThrow", "frames": 38,
     "keys": [(0, HOLD), (3, {"mech.l": {"to": (0.24, 0.52, 0.22), "pole": (-0.3, 1, 0.5)}, "mech.r": {"to": (0.24, 0.54, -0.04), "pole": (-0.3, 1, -0.5)},
                              "arm.r": None, "arm.l": None, "chest": {"rot": (0, 0, 0)}}),
              (10, {"chest": {"rot": (0, 10, 0)}, "mech.l": {"to": (0.10, 1.12, 0.24), "pole": (-0.3, 1, 0.4)}, "mech.r": {"to": (0.10, 1.14, -0.04), "pole": (-0.3, 1, -0.4)}}, "out"),
              (16, {"chest": {"rot": (0, -10, 0)}, "hips": {"rot": (-10, 0, 0)}, "mech.l": {"to": (-0.46, 0.66, 0.26), "pole": (0.3, 1, 0.4)},
                    "mech.r": {"to": (-0.46, 0.70, -0.06), "pole": (0.3, 1, -0.4)}}, "in"),
              lift_claws(30, chest={"rot": (0, 0, 0)}, hips={"rot": (0, 0, 0)})],
     "hits": [], "data": {"kind": "throw", "total": 38, "hold": [{"f": 1, "x": 3.2, "y": 7.0, "vh": -0.5}, {"f": 3, "x": 3.8, "y": 8.5, "vh": -0.5}, {"f": 10, "x": 1.6, "y": 17.8, "vh": -0.5}, {"f": 16, "x": -7.3, "y": 10.8, "vh": -0.5}], "throw": {"frame": 16, "dmg": 11, "angle": 135, "bkb": 60, "kbg": 72, "releaseX": -9, "releaseY": 12}}},
    # up: a crouch, then his monkey arms heave them straight up
    {"move": "uthrow", "clip": "DudDud_UThrow", "frames": 38,
     "keys": [(0, HOLD), (8, {"hips": {"at": (0, -0.05, 0), "rot": (10, 0, 0)}, "arm.r": {"to": (0.16, 0.36, -0.06), "pole": (-1, -0.3, -0.3)},
                              "arm.l": {"to": (0.16, 0.36, 0.16), "pole": (-1, -0.3, 0.3)}}, "out"),
              (13, {"hips": {"at": (0, -0.01, 0), "rot": (2, 0, 0)}, "arm.r": {"to": (0.22, 0.48, -0.06), "pole": (0, -1, -1)},
                    "arm.l": {"to": (0.22, 0.48, 0.16), "pole": (0, -1, 1)}}, "in"),
              (16, {"hips": {"at": (0, 0.02, 0), "rot": (-6, 0, 0)}, "arm.r": {"to": (0.14, 0.62, -0.08), "pole": (0, -1, -1)},
                    "arm.l": {"to": (0.14, 0.62, 0.18), "pole": (0, -1, 1)}}, "linear"),
              (22, {}), (32, {"hips": {"at": (0, 0, 0), "rot": (0, 0, 0)}, "arm.r": None, "arm.l": None, "chest": {"rot": (0, 0, 0)}})],
     "hits": [], "data": {"kind": "throw", "total": 38, "hold": [{"f": 1, "x": 3.2, "y": 7.0, "vh": -0.5}, {"f": 8, "x": 2.5, "y": 5.7, "vh": -0.5}, {"f": 16, "x": 2.2, "y": 9.8, "vh": -0.5}], "throw": {"frame": 16, "dmg": 7, "angle": 90, "bkb": 70, "kbg": 55, "releaseX": 2, "releaseY": 12}}},
    # down: the claws lift them and slam them into the floor in front
    {"move": "dthrow", "clip": "DudDud_DThrow", "frames": 40,
     "keys": [(0, HOLD), (3, {"mech.l": {"to": (0.24, 0.52, 0.22), "pole": (-0.3, 1, 0.5)}, "mech.r": {"to": (0.24, 0.54, -0.04), "pole": (-0.3, 1, -0.5)},
                              "arm.r": None, "arm.l": None, "chest": {"rot": (0, 0, 0)}}),
              (12, {"hips": {"rot": (-6, 0, 0)}, "mech.l": {"to": (0.20, 1.10, 0.24), "pole": (-1, 0.3, 0.4)}, "mech.r": {"to": (0.20, 1.12, -0.04), "pole": (-1, 0.3, -0.4)}}, "out"),
              (20, {"hips": {"at": (0, -0.04, 0), "rot": (16, 0, 0)}, "mech.l": {"to": (0.40, 0.10, 0.24), "pole": (0, 1, 0.5)},
                    "mech.r": {"to": (0.40, 0.12, -0.04), "pole": (0, 1, -0.5)}}, "in"),
              (26, {}), lift_claws(34, hips={"at": (0, 0, 0), "rot": (0, 0, 0)})],
     "hits": [], "data": {"kind": "throw", "total": 40, "hold": [{"f": 1, "x": 3.2, "y": 7.0, "vh": -0.5}, {"f": 3, "x": 3.8, "y": 8.5, "vh": -0.5}, {"f": 12, "x": 3.2, "y": 17.6, "vh": -0.5}, {"f": 20, "x": 6.3, "y": 0.5, "vh": 0}], "throw": {"frame": 20, "dmg": 6, "angle": 72, "bkb": 60, "kbg": 42, "releaseX": 6, "releaseY": 1}}},

    # --- get-up attacks (all from lying on his front) --------------------------------------------------------------------------
    # face up: the claws plant beside him and lift him, then sweep in front and behind
    {"move": "getupAttack", "clip": "DudDud_GetupAttack", "frames": 50, "air": True,
     "keys": [(0, LIE), (7, {"mech.l": {"to": (0.10, 0.02, 0.48), "pole": (0, 1, 1)}, "mech.r": {"to": (0.10, 0.04, -0.36), "pole": (0, 1, -1)}}, "out"),
              (10, {"hips": {"at": (0, -0.08, 0), "rot": (50, 0, 0)}, "arm.r": {"to": (0.20, 0.10, -0.16), "pole": (-1, 0, -1)},
                     "arm.l": {"to": (0.20, 0.10, 0.24), "pole": (-1, 0, 1)}, "leg.r": {"to": (0.0, 0.10, -0.08), "pole": (1, 0.3, 0)},
                     "leg.l": {"to": (0.04, 0.10, 0.14), "pole": (1, 0.3, 0)}}),
              (14, {"hips": {"at": (0, -0.03, 0), "rot": (18, 0, 0)}, "spine": {"rot": (0, 0, 0)}, "tail": {"rot": (0, 0, 0)}, "leg.r": P, "leg.l": P,
                    "arm.r": None, "arm.l": None, "mech.l": {"to": (0.0, 0.10, 0.50), "pole": (0, 1, 1)}, "mech.r": {"to": (0.0, 0.12, -0.38), "pole": (0, 1, -1)}}),
              (19, {"hips": {"at": (0, -0.03, 0), "rot": (10, 0, 0)}, "mech.l": {"to": (0.48, 0.24, 0.30), "pole": (0, 1, 0.5)}, "mech.r": {"to": (-0.40, 0.26, -0.18), "pole": (0, 1, -0.5)}}, "in"),
              (26, {}), (40, dict(STAND))],
     "hits": [{"frame": 19, "bone": "mech_forearm.l", "t": 1.0}, {"frame": 19, "bone": "mech_forearm.r", "t": 1.0}],
     "data": {"kind": "ground", "total": 50, "intangible": [1, 21],
              "boxes": [box(0, 19, 21, 5.0, 7, 361, 50, 50), box(1, 19, 21, 5.0, 7, 361, 50, 50)]}},
    # face down: the claws hoist him up off the floor and he kicks out both ways
    {"move": "getupAttackDown", "clip": "DudDud_GetupAttackDown", "frames": 50, "air": True,
     "keys": [(0, LIE), (7, {"mech.l": {"to": (0.10, 0.02, 0.48), "pole": (0, 1, 1)}, "mech.r": {"to": (0.10, 0.04, -0.36), "pole": (0, 1, -1)}}, "out"),
              (10, {"hips": {"at": (0, -0.08, 0), "rot": (50, 0, 0)}, "arm.r": {"to": (0.20, 0.10, -0.16), "pole": (-1, 0, -1)},
                     "arm.l": {"to": (0.20, 0.10, 0.24), "pole": (-1, 0, 1)}, "leg.r": {"to": (0.0, 0.10, -0.08), "pole": (1, 0.3, 0)},
                     "leg.l": {"to": (0.04, 0.10, 0.14), "pole": (1, 0.3, 0)}}),
              (15, {"hips": {"at": (0, 0.05, 0), "rot": (0, 0, 0)}, "spine": {"rot": (0, 0, 0)}, "tail": {"rot": (10, 0, 0)},
                    "leg.r": {"to": (0.06, 0.16, -0.08), "pole": (1, 0.3, 0)}, "leg.l": {"to": (0.06, 0.16, 0.14), "pole": (1, 0.3, 0)},
                    "arm.r": None, "arm.l": None, "mech.l": {"to": (0.0, 0.02, 0.50), "pole": (0, 1, 1)}, "mech.r": {"to": (0.0, 0.04, -0.38), "pole": (0, 1, -1)}}, "in"),
              (19, {"leg.r": {"to": (0.30, 0.14, -0.08), "pole": (0, 1, -0.2), "foot": (-50, 0, 0)}, "leg.l": {"to": (-0.26, 0.16, 0.14), "pole": (0, -1, 0.2), "foot": (50, 0, 0)}}, "in"),
              (25, {}), (33, {"hips": {"at": (0, -0.03, 0), "rot": (6, 0, 0)}, "leg.r": P, "leg.l": P}, "in"), (42, dict(STAND))],
     "hits": [{"frame": 19, "bone": "foot.r", "t": 0.8}, {"frame": 19, "bone": "foot.l", "t": 0.8}],
     "data": {"kind": "ground", "total": 50, "intangible": [1, 21],
              "boxes": [box(0, 19, 21, 4.6, 7, 361, 50, 50), box(1, 19, 21, 4.6, 7, 361, 50, 50)]}},
    # after a trip: pushes up on his monkey hands and feet, kicks out in front, then behind
    {"move": "getupAttackTrip", "clip": "DudDud_GetupAttackTrip", "frames": 46, "air": True,
     "keys": [(0, LIE), (8, {"hips": {"at": (0, -0.08, 0), "rot": (50, 0, 0)}, "arm.r": {"to": (0.20, 0.10, -0.16), "pole": (-1, 0, -1)},
                             "arm.l": {"to": (0.20, 0.10, 0.24), "pole": (-1, 0, 1)}, "leg.r": {"to": (0.0, 0.10, -0.08), "pole": (1, 0.3, 0)},
                             "leg.l": {"to": (0.04, 0.10, 0.14), "pole": (1, 0.3, 0)}}, "out"),
              (12, {"hips": {"at": (0, -0.07, 0), "rot": (40, 0, 0)}, "leg.r": {"to": (0.24, 0.16, -0.08), "pole": (0, 1, 0), "foot": (-40, 0, 0)}}, "in"),
              (14, {"leg.r": {"to": (0.0, 0.10, -0.08), "pole": (1, 0.3, 0), "foot": (0, 0, 0)}}),
              (16, {"hips": {"at": (0, -0.07, 0), "rot": (44, 0, 0)}, "leg.l": {"to": (-0.24, 0.16, 0.14), "pole": (1, -0.2, 0), "foot": (40, 0, 0)}}, "in"),
              (19, {"leg.l": {"to": (0.04, 0.10, 0.14), "pole": (1, 0.3, 0), "foot": (0, 0, 0)}}),
              (26, {"hips": {"at": (0, -0.05, 0), "rot": (16, 0, 0)}, "leg.r": P, "leg.l": P, "arm.r": None, "arm.l": None,
                    "spine": {"rot": (0, 0, 0)}, "tail": {"rot": (0, 0, 0)}, "mech.l": None, "mech.r": None}, "out"),
              (36, dict(STAND))],
     "hits": [{"frame": 12, "bone": "foot.r", "t": 0.8}, {"frame": 16, "bone": "foot.l", "t": 0.8}],
     "data": {"kind": "ground", "total": 46, "intangible": [1, 18],
              "boxes": [box(0, 12, 13, 4.4, 5, 361, 40, 40), box(1, 16, 17, 4.4, 5, 361, 40, 40)]}},

    # --- ledge attack: hanging by the claws, they pull him up and the right claw swings round in front ------------------------
    {"move": "ledgeAttack", "clip": "DudDud_LedgeAttack", "frames": 55, "air": True,
     "keys": [(0, HANG), (10, {"hips": {"at": (0, 0.0, 0), "rot": (10, 0, 0)}, "mech.l": {"to": (0.26, 0.50, 0.30), "pole": (-1, 0.6, 0.5)},
                               "mech.r": {"to": (0.26, 0.50, -0.10), "pole": (-1, 0.6, -0.5)}, "leg.r": P, "leg.l": P, "arm.r": None, "arm.l": None,
                               "tail": {"rot": (0, 0, 0)}}, "out"),
              (16, {"hips": {"at": (0, -0.03, 0), "rot": (6, 0, 0)}, "mech.r": {"to": (-0.10, 1.00, -0.20), "pole": (-0.3, 1, -0.6)}}, "out"),
              (22, {"hips": {"at": (0, -0.03, 0), "rot": (12, 0, 0)}, "mech.r": {"to": (0.56, 0.40, -0.10), "pole": (0, 1, -0.5)}}, "in"),
              (28, {}), (42, dict(STAND))],
     "hits": [{"frame": 22, "bone": "mech_forearm.r", "t": 1.0}, {"frame": 22, "bone": "mech_forearm.r", "t": 0.5}],
     "data": {"kind": "ground", "total": 55, "intangible": [1, 22],
              "boxes": [box(0, 22, 24, 5.0, 9, 45, 90, 20), box(1, 22, 24, 4.0, 8, 45, 90, 20)]}},

    # --- specials ---------------------------------------------------------------------------------------------------------------
    # neutral: both pistols forward, a burst of three each
    {"move": "nspecial", "clip": "DudDud_NSpecial", "frames": 45, "air": True,
     "keys": [(0, HANDS), (6, {"arm.r": {"to": (0.25, 0.46, -0.08), "pole": ELBOW_R}, "arm.l": {"to": (0.25, 0.46, 0.16), "pole": ELBOW_L},
                               "chest": {"rot": (2, 0, 0)}}, "out"),
              (11, {"arm.r": {"to": (0.22, 0.48, -0.08), "pole": ELBOW_R}}), (13, {"arm.r": {"to": (0.25, 0.46, -0.08), "pole": ELBOW_R}, "arm.l": {"to": (0.22, 0.48, 0.16), "pole": ELBOW_L}}),
              (15, {"arm.l": {"to": (0.25, 0.46, 0.16), "pole": ELBOW_L}, "arm.r": {"to": (0.22, 0.48, -0.08), "pole": ELBOW_R}}),
              (17, {"arm.r": {"to": (0.25, 0.46, -0.08), "pole": ELBOW_R}}), (24, {}),
              (36, {"arm.r": None, "arm.l": None, "chest": {"rot": (0, 0, 0)}})],
     "hits": [], "data": {"kind": "special", "total": 45, "airDrift": 0.6,
                          "events": [{"f": 1, "t": "fallCap", "v": 0.6}] + shots([10, 12, 14, 16, 18, 20], x=7, y=7)}},
    # side: Ricochet Trick-Shot. Both pistols angled down at the floor ahead, one shot each: they bounce once off it and
    # come up into whoever's there
    {"move": "sspecial", "clip": "DudDud_SSpecial", "frames": 38, "air": True,
     "keys": [(0, HANDS), (5, {"hips": {"at": (0, -0.03, 0), "rot": (8, 0, 0)}, "chest": {"rot": (6, 0, 0)},
                               "arm.r": {"to": (0.26, 0.30, -0.08), "pole": ELBOW_R}, "arm.l": {"to": (0.24, 0.32, 0.16), "pole": ELBOW_L}}, "out"),
              (9, {"arm.r": {"to": (0.22, 0.35, -0.08), "pole": ELBOW_R}, "chest": {"rot": (2, 0, 0)}}),
              (11, {"arm.r": {"to": (0.26, 0.30, -0.08), "pole": ELBOW_R}, "arm.l": {"to": (0.20, 0.37, 0.16), "pole": ELBOW_L}}),
              (14, {"arm.l": {"to": (0.24, 0.32, 0.16), "pole": ELBOW_L}, "chest": {"rot": (4, 0, 0)}}),
              (28, {"hips": {"at": (0, 0, 0), "rot": (0, 0, 0)}, "chest": {"rot": (0, 0, 0)}, "arm.r": None, "arm.l": None})],
     "hits": [],
     "data": {"kind": "special", "total": 38, "airDrift": 0.5, "landingLag": 10,
              "events": [{"f": 1, "t": "fallCap", "v": 0.5}, {"f": 9, "t": "proj", "id": "trickShot", "x": 6, "y": 6},
                         {"f": 11, "t": "proj", "id": "trickShotLow", "x": 6, "y": 5}]}},
    # up: both pistols pointed straight down, firing, the recoil carrying him up
    {"move": "uspecial", "clip": "DudDud_USpecial", "frames": 40, "air": True,
     "keys": [(0, HANDS), (3, {"hips": {"rot": (-4, 0, 0)}, "arm.r": {"to": (0.14, 0.30, -0.14), "pole": (-1, -0.3, -0.3)},
                               "arm.l": {"to": (0.14, 0.30, 0.22), "pole": (-1, -0.3, 0.3)},
                               "leg.r": {"off": (0.04, 0.08, 0)}, "leg.l": {"off": (0.02, 0.06, 0)}, "tail": {"rot": (20, 0, 0)}}, "in"),
              (16, {}), (28, {"hips": {"rot": (0, 0, 0)}, "arm.r": None, "arm.l": None, "leg.r": None, "leg.l": None, "tail": {"rot": (0, 0, 0)}})],
     "hits": [],
     "data": {"kind": "special", "total": 40, "helpless": True, "landingLag": 22, "turn": True, "airDrift": 0, "ledgeGrabFrom": 18,
              "steer": {"from": 3, "to": 16, "speed": 0.9},
              "events": [{"f": 1, "t": "vel", "x": 0, "y": 0}, {"f": 3, "t": "vel", "y": 3.4}, {"f": 3, "t": "gravity", "v": 0.45},
                         {"f": 18, "t": "gravity", "v": 1}]
                        + [{"f": f, "t": "proj", "id": "bulletDown", "x": 3, "y": 3} for f in (3, 5, 7, 9, 11, 13, 15)]}},
    # down: Servo-Dash & Pistol Whip. The backpack's servos fire him forward low, and the right pistol cracks across
    # whoever's in front
    {"move": "dspecial", "clip": "DudDud_DSpecial", "frames": 40, "air": True,
     "keys": [(0, HANDS), (4, {"hips": {"at": (0, -0.03, 0), "rot": (10, 0, 0)}, "tail": {"rot": (20, 0, 0)},
                               "arm.r": {"to": (0.02, 0.50, -0.24), "pole": (0, -1, -0.6)}, "arm.l": {"to": (0.16, 0.38, 0.20), "pole": ELBOW_L},
                               "mech.l": {"to": (-0.26, 0.86, 0.30), "pole": (-1, 0.3, 0.4)}, "mech.r": {"to": (-0.26, 0.90, -0.12), "pole": (-1, 0.3, -0.4)}}, "out"),
              (9, {"hips": {"at": (0, -0.03, 0), "rot": (16, 0, 0)}, "tail": {"rot": (28, 0, 0)}}),
              (12, {"chest": {"rot": (0, 12, 0)}, "arm.r": {"to": (0.46, 0.50, -0.08), "pole": ELBOW_R}}, "in"),
              (18, {"chest": {"rot": (0, 10, 0)}, "arm.r": {"to": (0.44, 0.48, -0.08), "pole": ELBOW_R}}),
              (30, {"hips": {"at": (0, 0, 0), "rot": (0, 0, 0)}, "tail": {"rot": (0, 0, 0)}, "chest": {"rot": (0, 0, 0)}, "arm.r": None, "arm.l": None,
                    "mech.l": {"to": REST_TIP_L, "pole": MECH_L}, "mech.r": {"to": REST_TIP_R, "pole": MECH_R}})],
     "hits": [{"frame": 12, "bone": "hand.r"}, {"frame": 12, "bone": "lowerarm.r"}],
     "data": {"kind": "special", "total": 40, "oncePerAir": True, "airDrift": 0.2, "landingLag": 12,
              "events": [{"f": 1, "t": "vel", "x": 0, "y": 0}, {"f": 1, "t": "gravity", "v": 0}, {"f": 5, "t": "vel", "x": 2.8, "y": 0},
                         {"f": 16, "t": "velMul", "x": 0.3}, {"f": 16, "t": "gravity", "v": 0.6}, {"f": 26, "t": "gravity", "v": 1}],
              "boxes": [box(0, 11, 15, 4.6, 9, 45, 45, 75), box(1, 11, 15, 3.6, 8, 45, 45, 75)]}},
    {"move": "counterHit", "clip": "DudDud_CounterHit", "frames": 36, "air": True,
     "keys": [(0, {"hips": {"rot": (4, 0, 0)}, "chest": {"rot": (6, 0, 0)},
                   "mech.l": {"to": (0.30, 0.62, -0.02), "pole": (-1, 0.6, 0.6)}, "mech.r": {"to": (0.30, 0.66, 0.22), "pole": (-1, 0.6, -0.6)}}),
              (3, {"hips": {"rot": (-6, 0, 0)}, "chest": {"rot": (-4, 0, 0)},
                   "mech.l": {"to": (0.0, 0.84, 0.50), "pole": (-1, 0.5, 0.4)}, "mech.r": {"to": (0.0, 0.88, -0.30), "pole": (-1, 0.5, -0.4)}}, "out"),
              (5, {"hips": {"rot": (14, 0, 0)}, "chest": {"rot": (4, 0, 0)},
                   "mech.l": {"to": (0.58, 0.50, 0.22), "pole": (-0.3, 1, 0.5)}, "mech.r": {"to": (0.58, 0.54, -0.06), "pole": (-0.3, 1, -0.5)}}, "in"),
              (12, {"mech.l": {"to": (0.56, 0.50, 0.22), "pole": (-0.3, 1, 0.5)}, "mech.r": {"to": (0.56, 0.54, -0.06), "pole": (-0.3, 1, -0.5)}}),
              lift_claws(28, hips={"rot": (0, 0, 0)}, chest={"rot": (0, 0, 0)})],
     "hits": [{"frame": 5, "bone": "mech_forearm.l", "t": 1.0}, {"frame": 5, "bone": "mech_forearm.r", "t": 1.0}],
     "data": {"kind": "special", "total": 36, "useCounterDamage": True, "intangible": [1, 10], "airDrift": 0,
              "events": [{"f": 1, "t": "vel", "x": 0, "y": 0}, {"f": 1, "t": "gravity", "v": 0}, {"f": 16, "t": "gravity", "v": 1}],
              "boxes": [box(0, 5, 8, 6.0, 8, 361, 70, 70), box(1, 5, 8, 6.0, 8, 361, 70, 70)]}},
    # --- Circuit Breaker ---------------------------------------------------------------------------------------------------
    # the lunge: both claws shoot out and grab (a command grab, straight into breakerThrow)
    {"move": "breaker", "clip": "DudDud_Breaker", "frames": 50,
     "keys": [(0, dict(FEET, **HANDS)),
              (6, {"hips": {"at": (0, -0.03, 0), "rot": (6, 0, 0)}, "mech.l": {"to": (0.0, 0.86, 0.44), "pole": (-1, 0.5, 0.4)},
                   "mech.r": {"to": (0.0, 0.90, -0.24), "pole": (-1, 0.5, -0.4)}}, "out"),
              (10, {"hips": {"at": (0, 0, 0), "rot": (16, 0, 0)}, "mech.l": {"to": (0.58, 0.48, 0.22), "pole": (-0.3, 1, 0.5)},
                    "mech.r": {"to": (0.58, 0.52, -0.06), "pole": (-0.3, 1, -0.5)}}, "in"),
              (18, {"mech.l": {"to": (0.56, 0.48, 0.22), "pole": (-0.3, 1, 0.5)}, "mech.r": {"to": (0.56, 0.52, -0.06), "pole": (-0.3, 1, -0.5)}}),
              lift_claws(38, hips={"at": (0, 0, 0), "rot": (0, 0, 0)})],
     "hits": [{"frame": 10, "bone": "mech_forearm.l", "t": 1.0}, {"frame": 10, "bone": "mech_forearm.r", "t": 0.6}],
     "data": {"kind": "special", "total": 50, "airDrift": 0.3,
              "events": [{"f": 1, "t": "vel", "x": 0, "y": 0}, {"f": 8, "t": "vel", "x": 1.6}, {"f": 16, "t": "velMul", "x": 0.2}],
              "commandGrab": {"scare": "breakerThrow", "pct": 0, "air": True},
              "boxes": [box(0, 10, 16, 5.0, 0, 0, 0, 0, type="grab"), box(1, 10, 16, 4.4, 0, 0, 0, 0, type="grab")]}},
    # caught: the claws haul them overhead and fling them high (the cutscene plays as they go up; the launch the frame after)
    {"move": "breakerThrow", "clip": "DudDud_BreakerThrow", "frames": 44,
     "keys": [(0, dict(FEET, **HANDS, **{"hips": {"rot": (16, 0, 0)}, "mech.l": {"to": (0.56, 0.48, 0.22), "pole": (-0.3, 1, 0.5)},
                                        "mech.r": {"to": (0.56, 0.52, -0.06), "pole": (-0.3, 1, -0.5)}})),
              (8, {"hips": {"at": (0, -0.04, 0), "rot": (4, 0, 0)}, "mech.l": {"to": (0.34, 0.60, 0.24), "pole": (-1, 0.6, 0.4)},
                   "mech.r": {"to": (0.34, 0.62, -0.04), "pole": (-1, 0.6, -0.4)}}, "out"),
              (15, {"hips": {"at": (0, -0.06, 0), "rot": (-8, 0, 0)}, "mech.l": {"to": (0.06, 1.12, 0.24), "pole": (-1, 0.3, 0.4)},
                    "mech.r": {"to": (0.06, 1.14, -0.04), "pole": (-1, 0.3, -0.4)}}, "in"),
              (18, {"hips": {"at": (0, 0.01, 0), "rot": (-12, 0, 0)}, "mech.l": {"to": (0.16, 1.18, 0.24), "pole": (-1, 0.3, 0.4)},
                    "mech.r": {"to": (0.16, 1.20, -0.04), "pole": (-1, 0.3, -0.4)}}, "linear"),
              (24, {}), lift_claws(36, hips={"at": (0, 0, 0), "rot": (0, 0, 0)})],
     "hits": [],
     "data": {"kind": "throw", "total": 44,
              "events": [{"f": 3, "t": "slowmo"}, {"f": 18, "t": "cutscene"}],
              "hold": [{"f": 1, "x": 8.5, "y": 7.6, "vh": -0.5}, {"f": 8, "x": 5.4, "y": 9.5, "vh": -0.5},
                       {"f": 15, "x": 1.0, "y": 17.8, "vh": -0.5}, {"f": 18, "x": 2.5, "y": 19.0, "vh": -0.5}],
              "throw": {"frame": 19, "dmg": 12, "angle": 88, "bkb": 95, "kbg": 90, "releaseX": 2.5, "releaseY": 19, "killAt": 60}}},
    # the cutscene's own clips (no move of their own): both claws thrown up high, held (the call to the monkeys)
    {"move": "breakerCall", "clip": "DudDud_BreakerCall", "frames": 40,
     "keys": [(0, dict(FEET, **HANDS)), (6, {"hips": {"at": (0, -0.03, 0), "rot": (8, 0, 0)}, "mech.l": {"to": (0.10, 0.80, 0.42), "pole": (-1, 0.4, 0.4)},
                               "mech.r": {"to": (0.10, 0.84, -0.22), "pole": (-1, 0.4, -0.4)}}, "out"),
              (12, {"hips": {"at": (0, 0.01, 0), "rot": (-8, 0, 0)}, "chest": {"rot": (-6, 0, 0)}, "tail": {"rot": (16, 0, 0)},
                    "mech.l": {"to": (-0.02, 1.16, 0.34), "pole": (-1, 0.2, 0.5)}, "mech.r": {"to": (-0.02, 1.18, -0.14), "pole": (-1, 0.2, -0.5)}}, "in"),
              (39, {"mech.l": {"to": (-0.02, 1.14, 0.36), "pole": (-1, 0.2, 0.5)}, "mech.r": {"to": (-0.02, 1.16, -0.16), "pole": (-1, 0.2, -0.5)}})]},
    # ...and one pistol raised level at their face, a kick of recoil
    {"move": "breakerShot", "clip": "DudDud_BreakerShot", "frames": 40,
     "keys": [(0, dict(FEET, **HANDS)), (8, {"chest": {"rot": (0, 8, 0)}, "arm.r": {"to": (0.24, 0.60, -0.06), "pole": ELBOW_R}}, "out"),
              (20, {"arm.r": {"to": (0.25, 0.60, -0.06), "pole": ELBOW_R}}),
              (22, {"chest": {"rot": (-4, 8, 0)}, "arm.r": {"to": (0.18, 0.62, -0.08), "pole": ELBOW_R}}, "out"),
              (28, {"chest": {"rot": (0, 8, 0)}, "arm.r": {"to": (0.23, 0.60, -0.06), "pole": ELBOW_R}}),
              (39, {})]},
]

STATES = STATES + EXTRA_STATES
ALIASES = {"pivotGrab": "grab"}
MOVES = MOVES + MORE_MOVES

# --- locomotion detail (animation-feel plan, Phase 1.5) ------------------------------------------------------------------
# initialDash: his own dash out of a stand: a low crouched push off the back foot by frame 2, one long bound, landing in the
# run's first pose (the game starts the run loop on its frame 0 after a dash clip, so they meet). dashTurn: the dash-dance
# turnaround: the game swings the body round; the clip is the hips twisting back and the push off before the bound. Tail
# keyed as in the run, so it doesn't whip at the handoff. walkSlow: a light tilt's creep, feet down most of the time;
# the game blends it with the walk by speed.
def _state(name): return next(m for m in STATES if m["move"] == name)
RUN0 = dict(_state("run")["keys"][0][1])  # (the run loop's first pose)
DASH_K = dict(RUN0, hips={"at": (0, -0.08, 0), "rot": (32, 0, 0)}, chest={"rot": (10, 0, 0)}, tail={"rot": (-26, 0, 0)},
              **{"leg.r": {"off": (0.11, 0.03, 0), "foot": (-10, 0, 0)}, "leg.l": {"off": (-0.13, 0.03, 0), "foot": (40, 0, 0)},
                 "arm.r": {"off": (-0.06, 0.0, 0)}, "arm.l": {"off": (0.06, 0.03, 0)}})
LEAP = dict(RUN0, hips={"at": (0, -0.03, 0), "rot": (30, 0, 0)}, chest={"rot": (6, 0, 0)}, tail={"rot": (-24, 4, 0)},
            **{"leg.r": {"off": (0.13, 0.09, 0), "foot": (-15, 0, 0)}, "leg.l": {"off": (-0.12, 0.10, 0), "foot": (50, 0, 0)},
               "arm.r": {"off": (0.05, 0.02, 0)}, "arm.l": {"off": (-0.05, 0.03, 0)}})
STATES = STATES + [
    {"move": "initialDash", "state": ["initialDash"], "clip": "DudDud_InitialDash", "frames": 11,
     "keys": [(0, {"__stance__": True}), (2, DASH_K, "out"), (6, LEAP, "inout"), (10, RUN0, "in")]},
    {"move": "dashTurn", "state": ["dashTurn"], "clip": "DudDud_DashTurn", "frames": 11,
     "keys": [(0, RUN0), (2, dict(DASH_K, hips={"at": (0, -0.08, 0), "rot": (24, -30, 0)}, chest={"rot": (4, 26, 0)},
                                  tail={"rot": (-10, -30, 0)}), "out"),
              (6, LEAP, "inout"), (10, RUN0, "in")]},
    {"move": "walkSlow", "state": ["walkSlow"], "clip": "DudDud_WalkSlow", "frames": 25, "loop": True, "travel": 0.10 / 0.6,
     "keys": gait(24, stride=0.10, duty=0.6, lift=0.035, drop=0.02, bob=0.01, lean=8, yaw=5, arm_swing=0.02,
                  arm_lift=-0.02, low_at="contact", extra=monkey(-4, 6), foot_len=0.13)},
]

MOVES = MOVES + STATES

# --- the rest of his states (states_more.py): shield, dodges, getting hit, tech, crouch, the ledge, a fidget ------------------
from states_more import more_states
# (offsets from where his bind pose holds the pistols: placed anywhere else, his hands and guns pressed into his body)
ARMS = {"CROSS_R": {"off": (0.05, 0.02, 0.07), "pole": ELBOW_R}, "CROSS_L": {"off": (0.05, 0.03, -0.07), "pole": ELBOW_L},
        "UP_R": {"off": (0.0, 0.15, -0.02), "pole": (0, -1, -0.6)}, "UP_L": {"off": (0.0, 0.15, 0.02), "pole": (0, -1, 0.6)},
        "OUT_R": {"off": (-0.05, 0.06, -0.07), "pole": (0, -1, -0.4)}, "OUT_L": {"off": (-0.05, 0.06, 0.07), "pole": (0, -1, 0.4)},
        "DOWN_R": {"off": (0.0, -0.04, 0.0), "pole": ELBOW_R}, "DOWN_L": {"off": (0.0, -0.04, 0.0), "pole": ELBOW_L},
        "TUCK_R": {"off": (0.02, -0.01, 0.03), "pole": ELBOW_R}, "TUCK_L": {"off": (0.02, -0.01, -0.03), "pole": ELBOW_L},
        "PUSH_R": {"off": (0.09, 0.04, 0.0), "pole": ELBOW_R}, "PUSH_L": {"off": (0.09, 0.04, 0.0), "pole": ELBOW_L},
        "FLOOR_R": {"off": (0.07, -0.12, 0.0), "pole": (-1, 0, -1)}, "FLOOR_L": {"off": (0.07, -0.12, 0.0), "pole": (-1, 0, 1)}}
# the fidget: the right pistol lifted and flicked round on his finger (a quick twirl back and forth), then back in his grip
FIDGET = (91, [(14, {"chest": {"rot": (0, -10, 0)}, "arm.r": {"off": (0.0, 0.08, -0.02), "pole": ELBOW_R, "hand": (0, 0, 0)}, "tail": {"rot": (-6, 12, 0)}}, "out"),
               (19, {"arm.r": {"off": (0.0, 0.09, -0.02), "pole": ELBOW_R, "hand": (-55, 0, 0)}}, "inout"),
               (24, {"arm.r": {"off": (0.0, 0.08, -0.02), "pole": ELBOW_R, "hand": (40, 0, 0)}}, "inout"),
               (29, {"arm.r": {"off": (0.0, 0.09, -0.02), "pole": ELBOW_R, "hand": (-55, 0, 0)}}, "inout"),
               (34, {"arm.r": {"off": (0.0, 0.08, -0.02), "pole": ELBOW_R, "hand": (40, 0, 0)}}, "inout"),
               (42, {"chest": {"rot": (0, 6, 0)}, "arm.r": {"off": (0.0, 0.05, -0.02), "pole": ELBOW_R, "hand": (0, 0, 0)}, "tail": {"rot": (-6, -8, 0)}}, "inout"),
               (90, {"__stance__": True}, "inout")])
MOVES = MOVES + more_states("DudDud", ARMS, 0.8, base=dict(HANDS, **MECH_REL), hang=HANG, fidget=FIDGET)
# his own double jump (in place of the shared flip): knees tucked, both pistols turned down and fired, the recoil kicking him
# up, then the legs out and the pistols back up
MOVES = [m for m in MOVES if m["move"] != "djump"] + [
    {"move": "djump", "state": ["djump"], "clip": "DudDud_DJump", "frames": 25, "air": True,
     "keys": [(0, dict(HANDS)),
              (4, {"hips": {"rot": (-6, 0, 0)}, "tail": {"rot": (-20, 0, 0)},
                   "leg.r": {"off": (0.06, 0.12, 0)}, "leg.l": {"off": (0.06, 0.12, 0)},
                   "arm.r": {"off": (-0.02, -0.06, -0.03), "pole": ELBOW_R, "hand": (40, 0, 0)},
                   "arm.l": {"off": (-0.02, -0.06, 0.03), "pole": ELBOW_L, "hand": (40, 0, 0)},
                   "mech.l": {"to": (0.04, 0.50, 0.40), "pole": MECH_L}, "mech.r": {"to": (0.0, 0.56, -0.34), "pole": MECH_R}}, "out"),
              (6, {"hips": {"at": (0, 0.03, 0), "rot": (4, 0, 0)}, "tail": {"rot": (-30, 0, 0)},
                   "arm.r": {"off": (-0.03, -0.04, -0.03), "pole": ELBOW_R, "hand": (35, 0, 0)},
                   "arm.l": {"off": (-0.03, -0.04, 0.03), "pole": ELBOW_L, "hand": (35, 0, 0)}}, "in"),
              (14, {"hips": {"at": (0, 0.0, 0), "rot": (-4, 0, 0)}, "tail": {"rot": (10, 0, 0)},
                    "leg.r": {"off": (0.03, 0.05, 0)}, "leg.l": {"off": (-0.01, 0.04, 0)},
                    "mech.l": {"to": REST_TIP_L, "pole": MECH_L}, "mech.r": {"to": REST_TIP_R, "pole": MECH_R}}, "inout"),
              (24, {"arm.r": None, "arm.l": None, "tail": {"rot": (12, 6, 0)},
                    "leg.r": {"off": (0.07, 0.13, 0)}, "leg.l": {"off": (-0.02, 0.08, 0)}}, "out")]},
]

# --- up taunt (and his victory pose on the results screen): both pistols thrown up, a hop, the backpack arms flexing --------
MOVES = MOVES + [
    {"move": "tauntUp", "clip": "DudDud_TauntUp", "frames": 60, "impact": 14,
     "keys": [(0, dict(FEET, **HANDS, **MECH_REL)),
              (6, dict(FEET, hips={"at": (0, -0.04, 0), "rot": (10, 0, 0)}, **{"arm.r": ARMS["TUCK_R"], "arm.l": ARMS["TUCK_L"]}), "out"),
              (14, {"hips": {"at": (0, 0.0, 0), "rot": (-8, 0, 0)}, "chest": {"rot": (-6, 0, 0)}, "tail": {"rot": (20, 0, 0)},
                    "arm.r": ARMS["UP_R"], "arm.l": ARMS["UP_L"]}, "in"),
              (40, {"chest": {"rot": (-6, 12, 0)}}),
              (52, {"hips": {"at": (0, 0, 0), "rot": (0, 0, 0)}, "chest": {"rot": (0, 0, 0)}, "tail": {"rot": (0, 0, 0)},
                    "arm.r": None, "arm.l": None}, "inout")],
     "data": {"kind": "ground", "total": 60, "events": [{"f": 10, "t": "voice", "id": "duddud_taunt_1"}], "boxes": []}},
]


# --- the Surge Meter (Sim/Engine/Meter.cs) -------------------------------------------------------------------------------
# His break: a flashbang canister down at his feet that leaves whoever's close dazed, and a backflip away firing down.
MOVES = MOVES + [
    {"move": "burst", "clip": "DudDud_Burst", "frames": 40, "air": True,
     "keys": [(0, HANDS), (3, {"hips": {"at": (0, -0.04, 0), "rot": (10, 0, 0)}, "arm.l": {"to": (0.12, 0.16, 0.18), "pole": ELBOW_L},
                               "leg.r": {"off": (0.03, 0.06, 0)}, "leg.l": {"off": (0.02, 0.05, 0)}}, "out"),
              (7, {"hips": {"at": (0, 0.02, 0), "rot": (-14, 0, 0)}, "chest": {"rot": (-8, 0, 0)}, "tail": {"rot": (30, 0, 0)},
                   "arm.r": {"to": (0.14, 0.30, -0.14), "pole": (-1, -0.3, -0.3)}, "arm.l": {"to": (0.14, 0.30, 0.22), "pole": (-1, -0.3, 0.3)},
                   "leg.r": {"off": (0.05, 0.12, 0)}, "leg.l": {"off": (0.04, 0.11, 0)}}),
              (22, {"tail": {"rot": (10, 0, 0)}}, "in"),
              (32, {"hips": {"at": (0, 0, 0), "rot": (0, 0, 0)}, "chest": {"rot": (0, 0, 0)}, "tail": {"rot": (0, 0, 0)},
                    "arm.r": None, "arm.l": None, "leg.r": None, "leg.l": None})],
     "hits": [],
     "data": {"kind": "special", "total": 40, "intangible": [1, 18], "airDrift": 0.3, "viewFlip": {"from": 5, "to": 22, "turns": 1},
              "events": [{"f": 1, "t": "vel", "x": 0, "y": 0}, {"f": 1, "t": "gravity", "v": 0},
                         {"f": 2, "t": "proj", "id": "flashbang", "x": 1, "y": 1},
                         {"f": 5, "t": "vel", "x": -1.6, "y": 2.6}, {"f": 5, "t": "gravity", "v": 0.7},
                         {"f": 9, "t": "proj", "id": "bulletDown", "x": 0, "y": 6}, {"f": 12, "t": "proj", "id": "bulletDown", "x": 0, "y": 8},
                         {"f": 15, "t": "proj", "id": "bulletDown", "x": 0, "y": 6}, {"f": 24, "t": "gravity", "v": 1}]}},
]

# Amplified specials (both bumpers early in a special, 1 bar): no clips of their own, each plays the special it grows out
# of (apply.py's DATA_MOVES).
DATA_MOVES = [
    # Overclocked Mag-Dump: eight rounds as fast as the pistols cycle, then an explosive one
    {"move": "nspecialAmp", "like": "nspecial",
     "data": {"kind": "special", "total": 45, "airDrift": 0.6,
              "events": [{"f": 1, "t": "fallCap", "v": 0.6}] + shots([10, 11, 12, 13, 14, 15, 16, 17], x=7, y=7)
                        + [{"f": 21, "t": "proj", "id": "slug", "x": 7, "y": 7}]}},
    # Pinball Crossfire: four rounds off the floor, each bouncing up to three times and turning after whoever's nearest
    {"move": "sspecialAmp", "like": "sspecial",
     "data": {"kind": "special", "total": 38, "airDrift": 0.5, "landingLag": 10,
              "events": [{"f": 1, "t": "fallCap", "v": 0.5}, {"f": 9, "t": "proj", "id": "pinball", "x": 6, "y": 6},
                         {"f": 10, "t": "proj", "id": "pinballLow", "x": 6, "y": 5}, {"f": 11, "t": "proj", "id": "pinball", "x": 6, "y": 7},
                         {"f": 12, "t": "proj", "id": "pinballLow", "x": 6, "y": 6}]}},
    # Gun-Kata Spiral: a ring of rounds every way at once, and a higher climb
    {"move": "uspecialAmp", "like": "uspecial",
     "data": {"kind": "special", "total": 40, "helpless": True, "landingLag": 22, "turn": True, "airDrift": 0, "ledgeGrabFrom": 18,
              "steer": {"from": 3, "to": 16, "speed": 0.9},
              "events": [{"f": 1, "t": "vel", "x": 0, "y": 0}, {"f": 3, "t": "vel", "y": 4.3}, {"f": 3, "t": "gravity", "v": 0.4},
                         {"f": 18, "t": "gravity", "v": 1}]
                        + [{"f": 4, "t": "proj", "id": "ring%d" % k, "x": 0, "y": 7} for k in range(8)]
                        + [{"f": 10, "t": "proj", "id": "ring%d" % k, "x": 0, "y": 7} for k in range(8)]}},
    # Hydraulic Haymaker: armoured through the dash, then both barrels point-blank
    {"move": "dspecialAmp", "like": "dspecial",
     "data": {"kind": "special", "total": 40, "oncePerAir": True, "airDrift": 0.2, "landingLag": 12, "armor": {"from": 3, "to": 15},
              "events": [{"f": 1, "t": "vel", "x": 0, "y": 0}, {"f": 1, "t": "gravity", "v": 0}, {"f": 5, "t": "vel", "x": 3.2, "y": 0},
                         {"f": 11, "t": "fx", "id": "doubleBarrel", "x": 4, "y": 7, "v": 0},
                         {"f": 16, "t": "velMul", "x": 0.3}, {"f": 16, "t": "gravity", "v": 0.6}, {"f": 26, "t": "gravity", "v": 1}],
              "boxes": [box(0, 11, 15, 5.2, 15, 40, 60, 95), box(1, 11, 15, 4.2, 13, 40, 60, 95)]}},
]

PROJECTILES.update({
    # the trick shots: angled down at the floor, one bounce back up (the second one steeper)
    "trickShot": {"speed": 2.8, "vy": -1.5, "life": 40, "gravity": 0, "r": 1.6, "visual": "beam", "color": 0xFFD84A, "bounces": 1, "bounceK": 1.0,
                  "hitbox": {"r": 1.6, "dmg": 5, "angle": 70, "bkb": 35, "kbg": 45, "hitlag": 0.8}},
    "trickShotLow": {"speed": 2.4, "vy": -2.1, "life": 40, "gravity": 0, "r": 1.6, "visual": "beam", "color": 0xFFD84A, "bounces": 1, "bounceK": 1.0,
                     "hitbox": {"r": 1.6, "dmg": 5, "angle": 70, "bkb": 35, "kbg": 45, "hitlag": 0.8}},
    "pinball": {"speed": 2.8, "vy": -1.5, "life": 80, "gravity": 0, "r": 1.6, "visual": "beam", "color": 0xFF9A3A, "bounces": 3, "bounceK": 1.0,
                "homing": 2.5, "hitbox": {"r": 1.6, "dmg": 4, "angle": 70, "bkb": 30, "kbg": 40, "hitlag": 0.7}},
    "pinballLow": {"speed": 2.4, "vy": -2.2, "life": 80, "gravity": 0, "r": 1.6, "visual": "beam", "color": 0xFF9A3A, "bounces": 3, "bounceK": 1.0,
                   "homing": 2.5, "hitbox": {"r": 1.6, "dmg": 4, "angle": 70, "bkb": 30, "kbg": 40, "hitlag": 0.7}},
    # the Mag-Dump's last round: it bursts where it lands
    "slug": {"speed": 3.0, "life": 26, "gravity": 0, "r": 2.0, "visual": "explosive_slug", "color": 0xFF6A2A, "burst": "slugBlast",
             "hitbox": {"r": 2.0, "dmg": 4, "angle": 45, "bkb": 30, "kbg": 30, "hitlag": 0.8}},
    "slugBlast": {"speed": 0, "life": 6, "gravity": 0, "r": 6, "visual": "none", "explode": 6, "pierce": True, "reflect": False,
                  "hitbox": {"r": 6, "dmg": 8, "angle": 45, "bkb": 55, "kbg": 75}},
    # the flashbang: a blinding pop at his feet that leaves whoever's close dazed
    "flashbang": {"speed": 0, "life": 6, "gravity": 0, "r": 9, "visual": "none", "explode": 9, "pierce": True, "reflect": False,
                  "hitbox": {"r": 9, "dmg": 3, "angle": 90, "bkb": 0, "kbg": 0, "stun": 50}},
})
# the Gun-Kata ring: eight rounds, one every 45 degrees
for _k in range(8):
    _a = math.radians(_k * 45)
    PROJECTILES["ring%d" % _k] = {"speed": round(3.0 * math.cos(_a), 3), "vy": round(3.0 * math.sin(_a), 3), "life": 16, "gravity": 0, "r": 1.5,
                                  "visual": "beam", "color": 0xFFD84A,
                                  "hitbox": {"r": 1.5, "dmg": 2, "angle": 361, "bkb": 25, "kbg": 30, "hitlag": 0.6}}
