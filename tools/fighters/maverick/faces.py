"""What his face does, clip by clip (data; the previews wear it, and the game's own table for him is to be filled in from it).
His sculpted face, determined and half smiling, is his calm face (the owner: "used exactly as displayed"), so CALM is nothing at all and everything here comes back to it.
Lids and looks are degrees (lidu / lidd: upper, lower; look: + to his left; lookup: + up), the rest are the shapes of kit/face.py, 0..1."""
import numpy as np

CALM = {}
SET = dict(browDown=.45, lidu=8, cheek=.15)                                            # eyes on it
STRAIN = dict(browDown=.8, lidu=16, lidd=6, cheek=.45)
SHUT = dict(lidu=72, lidd=17, cheek=.45)
BLINK = dict(lidu=74, lidd=17)
SMIRK = dict(smile=.9, browCock=.55, lidu=12, cheek=.35)
ASIDE = dict(look=-30, lookup=4, lidu=14, browDown=.2)                                 # out of the corner of his eye, his head still

# clip: [(frame, face)]: eased from each to the next
WHEN = {
    'Idle': [(0, CALM), (52, CALM), (55, BLINK), (59, CALM), (73, CALM), (77, dict(look=-20)), (86, dict(look=-2)), (143, CALM), (147, dict(look=18)), (151, dict(BLINK, look=12)), (156, CALM),
             (208, CALM), (220, STRAIN), (236, STRAIN), (243, SHUT), (252, SET), (264, CALM), (300, CALM)],
    'IdleFidget': [(0, CALM), (11, CALM), (15, dict(lidu=-9, browUp=.35)), (24, dict(lidu=-6, browUp=.25)), (29, ASIDE), (40, ASIDE), (47, dict(ASIDE, browCock=.9)), (84, dict(ASIDE, browCock=.6)),
                   (91, dict(ASIDE, lidu=34, lidd=10, cheek=.6)), (102, dict(ASIDE, lidu=30, lidd=8, cheek=.5)), (112, SMIRK), (128, dict(lidu=16, look=-12, lookup=-8)), (146, dict(lidu=36, lidd=6, cheek=.8, look=-12, lookup=-8)),
                   (157, dict(lidu=30, cheek=.2, look=-12, lookup=-8, jaw=7)), (168, dict(lidu=30, look=-12, lookup=-8, jaw=5)), (178, BLINK), (186, SMIRK), (228, SMIRK), (250, CALM)],
    'Walk': [(0, CALM)], 'Run': [(0, SET)],
    'JumpSquat': [(0, SET), (5, STRAIN), (12, SET), (20, dict(browDown=.25))], 'Air': [(0, dict(browDown=.25))], 'DoubleJump': [(0, SET), (6, STRAIN), (14, SET), (30, dict(browDown=.25))],
    'Fall': [(0, dict(browDown=.3, lidu=6))], 'Land': [(0, SET), (4, SET), (8, SHUT), (13, SHUT), (20, SET), (36, CALM)],
}

# --- the moves. He goes in with his eyes on it, sets his face for the blow, and is himself again ---------------------------------------------------------------------------
GRIT = dict(browDown=1.0, lidu=10, lidd=4, cheek=.5)                                    # the blow itself
WINCE = dict(browDown=.9, lidu=40, lidd=12, cheek=.6)
OUCH = dict(SHUT, browDown=.8, frown=.4)
ALERT = dict(lidu=-9, browUp=.45)
PLEASED = dict(smile=1.0, browCock=.7, lidu=16, cheek=.45)
UPWARD = dict(lookup=16, browDown=.4)
WOOZY = dict(lidu=34, lidd=4, browUp=.3, browCock=.4)


def blow(n, hit, back=None, wind=SET, face=GRIT, end=CALM):
    """wind-up, the blow (at once), a few frames of it, and back."""
    back = back or min(n - 1, hit + 8)
    return [(0, wind), (max(.5, hit - 1.5), wind), (hit, face), (max(hit + 1, back - 4), face), (n, end)]


FLYING = dict(browDown=.25)
WHEN.update({
    'Jab1': blow(18, 4), 'Jab2': blow(20, 4), 'RapidJab': [(0, GRIT)], 'PropWash': blow(33, 9, 18), 'Runway': blow(40, 8, 22, end=FLYING), 'BillSwing': blow(30, 8, 16), 'WebbedSlap': blow(26, 7),
    'Snap': [(0, SET), (4, dict(ALERT, lookup=10)), (8, dict(ALERT, lookup=10)), (9, dict(SHUT, browDown=1)), (13, dict(SHUT, browDown=1)), (18, PLEASED), (24, PLEASED), (34, CALM)],
    'ShortFuse': [(0, SET), (4, SET), (9, ASIDE), (15, dict(ASIDE, lidu=24)), (18.5, dict(SHUT, browUp=.3)), (30, SHUT), (36, dict(BLINK)), (39, ALERT), (46, SET), (56, CALM)],
    'Flak': [(0, SET), (6, SHUT), (33, SHUT), (40, BLINK), (43, dict(lidu=30, browCock=.6, lookup=8)), (48, ALERT), (60, CALM)],
    'ClearTheDeck': blow(52, 11, 26),
    'BarrelRoll': blow(42, 6, 22, end=FLYING), 'Strafe': blow(42, 10, 20, end=FLYING), 'AirBrake': blow(48, 11, 22, end=FLYING), 'Backstroke': [(0, SET), (7, UPWARD), (11, dict(GRIT, lookup=14)), (20, dict(GRIT, lookup=14)), (44, FLYING)],
    'HeelDrop': [(0, dict(lookup=-14, lidu=10)), (12, dict(lookup=-14, lidu=16, browDown=.5)), (15, dict(GRIT, lookup=-10)), (44, dict(GRIT, lookup=-10)), (58, FLYING)], 'HeelDropLand': [(0, GRIT), (5, SHUT), (11, SHUT), (26, CALM)],
    'Grab': blow(34, 8, 16), 'DashGrab': blow(42, 10, 20), 'PivotGrab': blow(40, 10, 20), 'GrabHold': [(0, dict(SET, lookup=-12))], 'Pummel': blow(18, 6, 11, wind=dict(SET, lookup=-10), end=dict(SET, lookup=-12)),
    'ForwardThrow': blow(40, 14, 24, wind=dict(SET, lookup=-10)), 'BackThrow': [(0, SET), (28, GRIT), (36, PLEASED), (50, PLEASED), (56, SET), (68, CALM)],
    'UpThrow': [(0, SET), (10, dict(ASIDE, look=0, browCock=.6)), (24, SMIRK), (35, SMIRK), (41, SHUT), (54, SHUT), (58, BLINK), (62, dict(PLEASED, lookup=14)), (70, dict(PLEASED, lookup=14)), (74, CALM)],
    'DownThrow': [(0, SET), (20, SET), (26, dict(lookup=-16, lidu=12, smile=.6)), (44, dict(PLEASED, lookup=-14)), (58, FLYING), (61, SHUT), (72, CALM)],
    'GetUpAttack': [(0, OUCH), (6, SET), (15, GRIT), (25, GRIT), (46, CALM)], 'GetUpAttackDown': [(0, OUCH), (4, SET), (14, GRIT), (21, GRIT), (46, CALM)], 'GetUpAttackTrip': [(0, SET), (9, WOOZY), (13, WOOZY), (15, SHUT), (26, SHUT), (32, SET), (44, CALM)],
    'LedgeAttack': [(0, STRAIN), (12, SET), (25, GRIT), (33, GRIT), (37, SHUT), (43, SET), (56, CALM)],
    'BombToss': [(0, SET), (5, ASIDE), (10, SET), (18, GRIT), (23, GRIT), (28, dict(lidu=14, lookup=8, smile=.4)), (44, CALM)], 'BombDrop': [(0, FLYING), (6, dict(cheek=.5, lookup=-10)), (10, dict(lookup=-16, lidu=8, browDown=.4)), (26, FLYING)],
    'NoBombs': [(0, SET), (6, ASIDE), (12, dict(ASIDE, lidu=0, browCock=.9)), (18, SHUT), (26, SHUT), (31, dict(ALERT, look=14)), (38, dict(browCock=1, lidu=12)), (46, CALM)],
    'NoBombsAir': [(0, FLYING), (9, dict(lookup=-16, lidu=8)), (19, dict(ALERT, lookup=-16)), (30, FLYING)],
    'BankingRun': [(0, SET), (8, GRIT), (24, GRIT), (34, FLYING)],
    'Backblast': [(0, SET), (4, dict(lookup=-16, lidu=14)), (8, dict(ASIDE, look=0, lidu=26)), (12, dict(SHUT, browUp=.4)), (14, dict(lidu=-14, browUp=1)), (30, dict(lidu=-10, browUp=.8)), (38, OUCH), (60, OUCH), (66, WOOZY), (78, WOOZY), (80, BLINK), (83, SET), (96, CALM)],
    'Downdraft': [(0, SET), (5, STRAIN), (9, dict(GRIT, lookup=14)), (30, dict(SET, lookup=16)), (52, dict(browDown=.3, lidu=6))],
    'PelicanDive': [(0, SET), (14, SET), (18, GRIT), (90, GRIT)], 'PelicanDiveAir': [(0, SET), (13, SET), (18, GRIT), (90, GRIT)], 'DiveBounce': [(0, SHUT), (4, GRIT), (14, PLEASED), (34, dict(browDown=.3, lidu=6))],
    'DiveLand': [(0, SHUT), (8, SHUT), (12, dict(lidu=-10, browUp=.6)), (16, dict(ALERT, look=22)), (21, dict(ALERT, look=-22)), (27, STRAIN), (34, STRAIN), (38, dict(lidu=-12, browUp=.9)), (43, OUCH), (47, WOOZY), (52, BLINK), (55, SET), (60, CALM)],
    'CarpetRollout': [(0, SET), (6, STRAIN), (14, dict(GRIT, lookup=14)), (40, SET), (56, dict(lookup=-14, browDown=.6, smile=.4)), (130, dict(lookup=-14, browDown=.6, smile=.4)), (150, SHUT), (156, SHUT), (161, PLEASED), (166, PLEASED), (172, CALM)],
    'Warhead': blow(62, 12, 30), 'WarheadLaunch': [(0, GRIT), (9, STRAIN), (12, dict(GRIT, lookup=16)), (70, dict(GRIT, lookup=16))], 'WarheadSoar': [(0, STRAIN), (214, STRAIN), (224, GRIT), (240, GRIT), (254, PLEASED), (300, PLEASED)],
    'TestTheWind': [(0, CALM), (16, dict(lidu=20, lookup=-10)), (24, dict(lidu=30, cheek=.4, lookup=-8)), (38, dict(lidu=40, cheek=.6, lookup=-4)), (46, BLINK), (52, SET), (68, dict(lookup=14, lidu=18)), (84, dict(lookup=6, look=-16, lidu=26, browCock=.7)), (106, dict(lookup=6, look=-16, lidu=30, browCock=.8)), (113, SMIRK), (133, SMIRK), (150, CALM)],
    'Cockpit': [(0, CALM), (18, SHUT), (26, SET), (44, SET), (56, dict(SET, browDown=.8)), (74, dict(SET, browDown=.8, look=12)), (100, dict(SET, browDown=.8, look=-12)), (134, dict(GRIT, lookup=14)), (150, dict(GRIT, lookup=14)), (166, PLEASED), (184, PLEASED), (210, CALM)],
    'Salute': [(0, CALM), (16, dict(SET, browDown=.7)), (42, dict(SET, browDown=.7)), (56, BLINK), (70, CALM), (86, SMIRK), (112, SMIRK), (128, BLINK), (140, CALM)],
    'Map': [(0, CALM), (18, dict(lookup=-14, lidu=12)), (34, dict(lookup=-14, look=14, lidu=12)), (50, dict(lookup=-14, look=-14, lidu=16)), (58, dict(browCock=1, lookup=-12)), (76, dict(browCock=1, lookup=-14, look=10, lidu=20)), (92, dict(browUp=.5, lookup=-12)), (110, dict(browCock=1, lookup=-14, look=-10, lidu=24)), (116, dict(look=26, lidu=6)), (121, dict(look=-26, lidu=6)), (127, SHUT), (140, dict(lidu=26, cheek=.7)), (156, dict(lidu=30, cheek=.6)), (162, SHUT), (168, SHUT), (174, PLEASED), (184, PLEASED), (190, CALM)],
    # getting about
    'Jog': [(0, dict(browDown=.2))], 'InitialDash': [(0, SET), (8, STRAIN), (13, SET)], 'Skid': [(0, STRAIN), (15, STRAIN), (17, SHUT), (22, SHUT), (30, CALM)], 'Turn': [(0, SET), (11, CALM)], 'DashTurn': [(0, SET)], 'RunTurn': [(0, STRAIN), (14, SET)],
    'CrouchDown': [(0, SET), (5, dict(SET, lidu=22))], 'Crouch': [(0, dict(SET, lidu=22)), (64, dict(SET, lidu=22)), (71, dict(ALERT, lookup=12)), (95, dict(ALERT, lookup=12)), (101, dict(SET, lidu=22)), (120, dict(SET, lidu=22))], 'CrouchUp': [(0, SET), (13, CALM)],
    'FastFall': [(0, dict(GRIT, lookup=-14))], 'Glide': [(0, FLYING)], 'FallSpecial': [(0, WOOZY)], 'LandHard': [(0, OUCH), (10, OUCH), (17, SET), (24, CALM)],
    'ShieldOn': [(0, SET), (4, STRAIN)], 'Shield': [(0, STRAIN)], 'ShieldOff': [(0, SET), (11, CALM)], 'ShieldHit': [(0, WINCE), (6, WINCE), (14, STRAIN)], 'ShieldBreak': [(0, dict(lidu=-14, browUp=1)), (12, dict(lidu=-14, browUp=1)), (26, WOOZY)],
    'Dizzy': [(0, dict(WOOZY, look=16)), (28, dict(WOOZY, lookup=10)), (56, dict(WOOZY, look=-16)), (84, dict(WOOZY, lookup=-10)), (112, dict(WOOZY, look=16))], 'Parry': [(0, SET), (3, GRIT), (10, GRIT), (20, CALM)],
    'SpotDodge': [(0, SHUT), (15, SHUT), (19, dict(lidu=20, lookup=8)), (26, CALM)], 'Roll': [(0, SET), (5, SHUT), (21, SHUT), (30, CALM)], 'RollBack': [(0, ALERT), (6, SHUT), (25, SHUT), (35, CALM)], 'TechRoll': [(0, SHUT), (28, SHUT), (40, CALM)], 'TechRollBack': [(0, SHUT), (28, SHUT), (40, CALM)],
    'Tech': [(0, SHUT), (10, STRAIN), (26, CALM)], 'AirDodge': [(0, SET), (24, SET), (33, dict(SMIRK)), (49, FLYING)],
    'LedgeCatch': [(0, dict(lidu=-12, browUp=.8)), (6, STRAIN), (12, STRAIN)], 'LedgeHang': [(0, SET), (50, SET), (54, dict(SET, lookup=-14)), (72, dict(SET, lookup=-14)), (76, BLINK), (80, SET), (112, SET)], 'LedgeGetup': [(0, STRAIN), (17, SET), (20, SHUT), (25, SHUT), (33, CALM)], 'LedgeRoll': [(0, STRAIN), (12, SHUT), (36, SHUT), (49, CALM)],
    'LedgeJump': [(0, STRAIN)], 'LedgeTrumped': [(0, dict(lidu=-14, browUp=1)), (12, dict(lidu=-14, browUp=1)), (30, SET)],
    'Hit': [(0, OUCH), (9, WINCE), (14, SET), (22, CALM)], 'HitFront': [(0, OUCH), (9, WINCE), (15, SET), (23, CALM)], 'HitBack': [(0, dict(lidu=-12, browUp=.7)), (8, WINCE), (15, SET), (23, CALM)], 'HitAbove': [(0, OUCH), (13, OUCH), (23, CALM)], 'HitBelow': [(0, OUCH), (10, WINCE), (23, CALM)],
    'HitAir': [(0, OUCH), (12, WINCE), (24, FLYING)], 'HitHeavy': [(0, OUCH), (16, OUCH), (22, WOOZY), (30, CALM)], 'HitStagger': [(0, OUCH), (12, OUCH), (15, WOOZY), (26, WOOZY), (36, CALM)],
    'Launch': [(0, OUCH), (14, OUCH), (20, WINCE), (40, WINCE)], 'Tumble': [(0, OUCH)], 'Thrown': [(0, OUCH), (30, WINCE)], 'Captured': [(0, dict(GRIT, browDown=1))], 'CapturedHit': [(0, OUCH), (10, GRIT)], 'Stuck': [(0, STRAIN)],
    'LieDown': [(0, OUCH), (16, OUCH), (26, dict(lidu=30, lidd=6))], 'Lie': [(0, dict(lidu=30, lidd=6)), (58, dict(lidu=30, lidd=6)), (62, BLINK), (66, dict(lidu=30, lidd=6)), (110, dict(lidu=30, lidd=6))], 'LieFaceDown': [(0, dict(lidu=34, lidd=8))],
    'GetUp': [(0, STRAIN), (20, SET), (30, CALM)], 'GetUpDown': [(0, STRAIN), (20, SET), (30, CALM)], 'GetUpTrip': [(0, WINCE), (12, STRAIN), (30, CALM)],
    'Respawn': [(0, dict(SET, lidu=22)), (24, dict(SET, lidu=22)), (29, dict(ALERT, look=16)), (46, dict(ALERT, look=16)), (52, dict(ALERT, look=-16)), (66, dict(ALERT, look=-16)), (76, SHUT), (102, SHUT), (112, SMIRK), (130, SMIRK), (150, CALM)],
})
# (the moves made both ways round: his looks aside go the other way in the one for facing left)
WHEN.update({n + 'Left': [(f, dict(k, look=-k['look']) if 'look' in k else k) for f, k in w] for n, w in WHEN.items() if not n.endswith('Left')})


def face(clip, f):
    """The parts of his face at frame f of a clip."""
    w = WHEN.get(clip, [(0, CALM)])
    if f <= w[0][0] or len(w) == 1:
        return dict(w[0][1])
    for (a, p), (b, q) in zip(w, w[1:]):
        if f <= b:
            k = (f - a) / (b - a)
            k = k * k * (3 - 2 * k)
            return {n: p.get(n, 0) + (q.get(n, 0) - p.get(n, 0)) * k for n in {*p, *q}}
    return dict(w[-1][1])


assert all(np.diff([a for a, _ in w]).min(initial=1) > 0 for w in WHEN.values())
