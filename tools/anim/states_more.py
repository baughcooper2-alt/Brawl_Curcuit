# The state clips both owner fighters share in shape (shield, dodges, getting hit, the ledge, crouch...), built from each
# fighter's own arm positions so one set of keys fits Darwin's long gorilla arms and Koko's short pistol-holding ones.
#   more_states(prefix, A, k=1.0, base=None, hang=None, fidget=None)
# prefix: the clip names' start ("Darwin" -> "Darwin_Shield"); k: the fighter's size against Darwin (hip shifts, tucked
# legs); base: keys every clip starts with (Koko: pistols in hand, backpack arms carried by the body); hang: the
# fighter's ledge-hang pose; fidget: the idle fidget's keys. A: arm targets, each {"to": ..., "pole": ...}:
#   CROSS_R / CROSS_L  forearms crossed in front of the chest (the shield)
#   UP_R / UP_L        arms up over the head
#   OUT_R / OUT_L      arms flung back and out (a hit)
#   DOWN_R / DOWN_L    arms hanging limp
#   TUCK_R / TUCK_L    hands tucked in at the chest (a roll)
#   PUSH_R / PUSH_L    palms thrust out in front (a parry)
#   FLOOR_R / FLOOR_L  hands down on the floor in front
# The game plays most of these over its own timing (FighterView: a clip's whole length spread over the state's frames),
# so their lengths only set how finely they are keyed.
P = "plant"
FEET = {"leg.l": P, "leg.r": P}


def more_states(prefix, A, k=1.0, base=None, hang=None, fidget=None):
    base = dict(base or {})
    REST = {"hips": {"at": (0, 0, 0), "rot": (0, 0, 0)}, "spine": {"rot": (0, 0, 0)}, "chest": {"rot": (0, 0, 0)},
            "arm.r": None, "arm.l": None}
    G = dict(FEET, **REST)
    S = {"__stance__": True}  # the fighter's own stance (the idle clip's first pose: animate.py), for clips that start or end standing

    def start(pose=None):
        return dict(base, **(pose if pose is not None else G))

    def arms(r, l, **kw):
        out = {"arm.r": dict(A[r + "_R"]), "arm.l": dict(A[l + "_L"])}
        for side, v in kw.items(): out["arm." + side[-1]] = v
        return out

    def carried(pose):  # hands and feet turning with the body (a spin or a flip: their targets would stay behind)
        return {n: (dict(v, rel=1) if n[:4] in ("arm.", "leg.") and isinstance(v, dict) else v) for n, v in pose.items()}

    def hips(up=0.0, pitch=0, yaw=0, roll=0):
        return {"hips": {"at": (0, up * k, 0), "rot": (pitch, yaw, roll)}}

    TUCK_LEGS = {"leg.r": {"off": (0.05 * k, 0.12 * k, 0)}, "leg.l": {"off": (0.04 * k, 0.10 * k, 0)}}
    SPREAD_LEGS = {"leg.r": {"off": (0.06 * k, 0.05 * k, -0.06 * k)}, "leg.l": {"off": (-0.05 * k, 0.04 * k, 0.06 * k)}}
    SHIELD = dict(FEET, **hips(-0.035, 10), chest={"rot": (6, 0, 0)}, spine={"rot": (4, 0, 0)}, **arms("CROSS", "CROSS"))
    DAZED_A = dict(FEET, **hips(-0.02, 8, 0, 10), chest={"rot": (12, 0, -8)}, spine={"rot": (6, 0, 0)}, **arms("DOWN", "DOWN"))
    DAZED_B = dict(FEET, **hips(-0.02, 8, 0, -10), chest={"rot": (12, 0, 8)}, spine={"rot": (6, 0, 0)}, **arms("DOWN", "DOWN"))
    CROUCH = dict(FEET, **hips(-0.06, 18), chest={"rot": (8, 0, 0)}, spine={"rot": (6, 0, 0)}, **arms("TUCK", "TUCK"))
    TUCKED = carried(dict(hips(0.0, 20), chest={"rot": (10, 0, 0)}, **TUCK_LEGS, **arms("TUCK", "TUCK")))
    STILL_FEET = {"leg.r": {"off": (0, 0.05 * k, 0), "rel": 1}, "leg.l": {"off": (0, 0.05 * k, 0), "rel": 1}}

    def spin(name, frames, yaw, lean, air=False):
        # a dodge roll: down into a tuck, a full turn about the body's own axis (reads as a roll from the side), back up
        f = frames - 1
        keys = [(0, start()),
                (int(f * 0.2), dict(STILL_FEET, **hips(-0.03, lean, 0, 0), chest={"rot": (10, 0, 0)}, **carried(arms("TUCK", "TUCK"))), "out"),
                (int(f * 0.75), dict(hips(-0.03, lean, yaw, 0)), "inout"),
                (f, dict(FEET, **hips(0, 0, yaw, 0), chest={"rot": (0, 0, 0)}, **arms("DOWN", "DOWN")), "out")]
        if air: keys = [(0, start(dict(REST))), (int(f * 0.2), dict(TUCKED, **hips(0, lean, 0, 0)), "out"),
                        (int(f * 0.75), dict(hips(0, lean, yaw, 0))), (f, dict(hips(0, 0, yaw, 0), **arms("DOWN", "DOWN"),
                                                                            **{"leg.r": None, "leg.l": None}), "out")]
        return {"move": name, "state": [name], "clip": "%s_%s" % (prefix, name[0].upper() + name[1:]), "frames": frames,
                "air": air, "keys": keys}

    def clip(name, frames, keys, loop=False, air=False, states=None):
        return {"move": name, "state": states or [name], "clip": "%s_%s" % (prefix, name[0].upper() + name[1:]),
                "frames": frames, "loop": loop, "air": air, "keys": keys}

    H = dict(hang or {})
    out = [
        # --- the shield: crouched behind crossed forearms; struck, it rocks back; dropped, it opens out -----------------
        clip("shield", 31, [(0, start(SHIELD)), (15, dict(hips(-0.04, 11), chest={"rot": (7, 0, 0)}))], loop=True),
        clip("shieldHit", 15, [(0, start(SHIELD)), (3, dict(hips(-0.025, -4), chest={"rot": (-10, 0, 0)}), "out"),
                               (14, dict(hips(-0.035, 10), chest={"rot": (6, 0, 0)}))]),
        clip("shieldOn", 9, [(0, start(S)), (3, dict(SHIELD, **hips(-0.045, 13), chest={"rot": (9, 0, 0)}), "out"),
                             (8, dict(SHIELD), "inout")]),
        clip("shieldOff", 9, [(0, start(SHIELD)), (8, dict(S), "out")]),
        clip("shieldBreak", 41, [(0, start(SHIELD)),
                                 (6, dict(hips(0.01, -4), chest={"rot": (-16, 0, 0)}, **arms("PUSH", "PUSH")), "out"),
                                 (22, DAZED_A, "inout"), (40, DAZED_B)]),
        # dizzy: the game sways back and forth through the middle of it
        clip("dizzy", 61, [(0, start(DAZED_A)), (30, DAZED_B), (60, DAZED_A)]),
        # --- dodges ------------------------------------------------------------------------------------------------------
        clip("spotDodge", 24, [(0, start(S)), (4, dict(hips(-0.02, 6, 20), chest={"rot": (6, 30, 0)}, **arms("TUCK", "TUCK")), "out"),
                               (16, dict(hips(-0.018, 6, 18))), (23, dict(S), "inout")]),
        spin("roll", 31, 360, 10),
        spin("rollBack", 31, -360, -6),
        spin("airDodge", 31, 360, 18, air=True),
        clip("parry", 21, [(0, start(S)), (3, dict(hips(-0.02, -10), chest={"rot": (-8, 0, 0)}, **arms("PUSH", "PUSH")), "in"),
                           (12, dict(hips(-0.02, -8))), (20, dict(S), "inout")]),
        # --- getting hit ----------------------------------------------------------------------------------------------------
        clip("hit", 21, [(0, start()), (3, dict(hips(-0.01, -16, 0, 6), chest={"rot": (-14, 0, -6)}, spine={"rot": (-6, 0, 0)},
                                                **arms("OUT", "OUT")), "out"), (20, dict(S), "inout")]),
        clip("hitHeavy", 31, [(0, start(dict(REST))), (6, dict(hips(0, -34, 0, 10), chest={"rot": (-16, 0, 0)}, spine={"rot": (-8, 0, 0)},
                                                              **SPREAD_LEGS, **arms("UP", "OUT")), "out"),
                              (30, dict(REST, **{"leg.r": None, "leg.l": None}), "inout")], air=True),
        clip("tumble", 41, [(0, start(dict(hips(0, -20, 0, 12), chest={"rot": (-10, 0, 0)}, **SPREAD_LEGS, **arms("UP", "OUT")))),
                            (20, dict(hips(0, -8, 0, -12), chest={"rot": (6, 0, 0)}, **TUCK_LEGS, **arms("OUT", "UP")))],
             loop=True, air=True),
        clip("thrown", 31, [(0, start(dict(REST))), (5, dict(TUCKED, **hips(0, -30, 0, 0)), "out"),
                            (30, dict(hips(0, -12, 0, 8), **SPREAD_LEGS, **arms("OUT", "UP")))], air=True),
        clip("ledgeTrumped", 21, [(0, start(dict(REST))), (5, dict(hips(0, -24, 0, 8), **SPREAD_LEGS, **arms("UP", "UP")), "out"),
                                  (20, dict(hips(0, -10, 0, 0)))], air=True),
        # --- back up off the floor ------------------------------------------------------------------------------------------
        clip("tech", 27, [(0, start(dict(FEET, **hips(-0.05, 24), chest={"rot": (10, 0, 0)}, **arms("FLOOR", "FLOOR")))),
                          (9, dict(hips(0.0, -4), chest={"rot": (-4, 0, 0)}, **arms("OUT", "OUT")), "out"), (26, dict(S), "inout")]),
        spin("techRoll", 31, 360, 6),
        spin("techRollBack", 31, -360, -6),
        # --- moving -------------------------------------------------------------------------------------------------------
        # (the game turns the body itself: these are the pivot's weight shift, not the turn)
        clip("turn", 13, [(0, start(S)), (5, dict(hips(-0.025, 6, 0, 0), chest={"rot": (0, -14, 0)}), "out"), (12, dict(S), "inout")]),
        clip("runTurn", 21, [(0, start(dict(FEET, **hips(-0.04, -16), chest={"rot": (-8, 0, 0)}, **arms("PUSH", "PUSH")))),
                             (12, dict(hips(-0.045, -18)), "out"), (20, dict(FEET, **hips(-0.02, 14), chest={"rot": (4, 0, 0)}, **arms("DOWN", "DOWN")), "in")]),
        clip("skid", 21, [(0, start(dict(FEET, **hips(-0.04, -18), chest={"rot": (-10, 0, 0)}, **arms("OUT", "OUT")))),
                          (20, dict(S), "inout")]),
        clip("runStart", 15, [(0, start(S)), (3, dict(hips(-0.03, 18), chest={"rot": (6, 0, 0)}, **arms("TUCK", "TUCK")), "out"),
                              (14, dict(hips(-0.01, 16), chest={"rot": (4, 0, 0)}, **arms("DOWN", "DOWN")))]),
        clip("crouchDown", 9, [(0, start(S)), (8, CROUCH, "out")]),
        # standing back up out of the crouch: a push up a little past the stance, settling into it
        clip("crouchUp", 11, [(0, start(CROUCH)), (5, dict(hips(0.006, -3), chest={"rot": (-3, 0, 0)}), "out"), (10, dict(S), "inout")]),
        clip("crouch", 41, [(0, start(CROUCH)), (20, dict(hips(-0.065, 19)))], loop=True),
        # --- in the air -------------------------------------------------------------------------------------------------------
        clip("djump", 25, [(0, start(dict(REST))), (4, dict(TUCKED, **hips(0, 0, 0, 0)), "out"),
                           (18, dict(hips(0, -360, 0, 0)), "inout"),
                           (24, dict(hips(0, -360, 0, 0), **{"leg.r": None, "leg.l": None}, **arms("DOWN", "DOWN")), "out")], air=True),
        clip("fallSpecial", 31, [(0, start(dict(hips(0, -14, 0, 8), chest={"rot": (-6, 0, 0)}, **SPREAD_LEGS, **arms("UP", "OUT")))),
                                 (15, dict(hips(0, -8, 0, -6), **arms("OUT", "UP")))], loop=True, air=True),
        clip("landFallSpecial", 21, [(0, start(dict(FEET, **hips(-0.04, 10)))), (4, dict(hips(-0.08, 26), chest={"rot": (12, 0, 0)}, **arms("DOWN", "DOWN")), "out"),
                                     (20, dict(S), "inout")]),
        clip("respawn", 61, [(0, start(dict(hips(0, 0, 0, 0), **{"leg.r": {"off": (0.01 * k, 0.03 * k, 0)}, "leg.l": {"off": (-0.01 * k, 0.03 * k, 0)}},
                                            **arms("DOWN", "DOWN")))),
                             (30, dict(hips(0.02, -4, 0, 0)))], loop=True, air=True),
        # --- caught, buried ---------------------------------------------------------------------------------------------------
        clip("captured", 41, [(0, start(dict(hips(0, -6, 0, 8), **SPREAD_LEGS, **arms("UP", "OUT")))),
                              (20, dict(hips(0, -6, 0, -8), **arms("OUT", "UP")))], loop=True, air=True),
        clip("capturedHit", 11, [(0, start(dict(hips(0, -6, 0, 0), **SPREAD_LEGS, **arms("UP", "OUT")))),
                                 (3, dict(hips(0, -20, 0, 0), chest={"rot": (-10, 0, 0)}), "out"), (10, dict(hips(0, -6, 0, 0)))], air=True),
        clip("stuck", 41, [(0, start(dict(FEET, **hips(-0.02, 4, 0, 8), **arms("UP", "UP")))), (20, dict(hips(-0.02, 4, 0, -8)))], loop=True),
    ]
    if H:
        out += [
            clip("ledgeCatch", 13, [(0, start(dict(H, **hips(-0.05, -10)))), (12, dict(H), "out")], air=True),
            clip("ledgeGetup", 31, [(0, start(dict(H))), (10, dict(hips(0.05, 30), **TUCK_LEGS, **arms("FLOOR", "FLOOR")), "out"),
                                    (20, dict(FEET, **hips(-0.04, 16), **arms("TUCK", "TUCK"))), (30, dict(S), "inout")], air=True),
            clip("ledgeRoll", 31, [(0, start(dict(H))), (8, dict(TUCKED, **hips(0.02, 24, 0, 0), **STILL_FEET), "out"),
                                   (24, dict(hips(-0.04, 24, 360, 0))), (30, dict(FEET, **hips(0, 0, 360, 0), **arms("DOWN", "DOWN")), "out")], air=True),
            clip("ledgeJump", 21, [(0, start(dict(H))), (6, dict(TUCK_LEGS, **hips(0.04, 10, 0, 0)), "out"),
                                   (20, dict(hips(0, -6, 0, 0), **{"leg.r": {"off": (0.03 * k, 0.05 * k, 0)}, "leg.l": {"off": (-0.02 * k, 0.03 * k, 0)}},
                                             **arms("UP", "OUT")), "out")], air=True),
        ]
    if fidget:
        out.append(clip("idleFidget", fidget[0], [(0, start(S))] + fidget[1]))
    return out
