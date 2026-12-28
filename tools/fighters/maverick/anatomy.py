"""Maverick's joints in the bind pose (metres, z up, facing -y, his left +x) and his bone list, shared by the sculpt, the rig and the
animation. Measured off the turnaround in handoff/maverick/maverick-turnaround.webp; he stands 1.0 m to the tip of his crest.

His hands are his wings. Hanging, each is a thumb and three finger feathers. For flight the fan opens (FAN: five more feathers down the arm and
a cap of down over the wrist), folded away to nothing the rest of the time, and the fleece cuff is folded away instead."""
import os
import sys

import numpy as np

sys.path.append(os.path.join(os.path.dirname(os.path.abspath(__file__)), '../kit'))     # (the tools every fighter shares)
NAME = 'Maverick'
A = lambda *v: np.array(v, dtype=float)
unit = lambda v: np.asarray(v, float) / np.linalg.norm(v)
MIRROR = A(-1, 1, 1)
SIDES = ((1, A(1, 1, 1)), (-1, MIRROR))

SHOULDER, ELBOW, WRIST = A(.182, .000, .556), A(.262, .006, .480), A(.346, .002, .398)       # (WRIST: the middle of the cuff)
FORE = unit(WRIST - ELBOW)
CUFF = unit(A(.60, .02, -.80))           # the way the cuff faces
ARM = unit(A(.105, .050, -.292))         # the way the left hand hangs
PALM = unit(A(-.92, .36, 0) - ARM * (ARM @ A(-.92, .36, 0)))              # and its palm faces: in and a little back
FWD = np.cross(PALM, ARM)                # towards the thumb: in front

# the hand's feathers (left): the line each follows from its root in the palm to its tip, and its half width
DIGITS = {
    'one': ([A(.392, -.026, .336), A(.428, -.018, .262), A(.456, .012, .190), A(.474, .060, .118)], .0430),
    'two': ([A(.396, .022, .336), A(.424, .050, .275), A(.438, .088, .214), A(.448, .130, .162)], .0400),
    'three': ([A(.398, .054, .350), A(.432, .086, .322), A(.462, .122, .292), A(.486, .158, .260)], .0345),
}
THUMB = ([A(.358, -.050, .350), A(.360, -.072, .286), A(.362, -.060, .206)], .0350)

HIP, KNEE, ANKLE = A(.092, .000, .300), A(.122, -.012, .186), A(.136, .030, .080)
FOOT = A(.150, -.012, .034)
TOES = {'in': (A(.122, -.050, .031), A(.090, -.152, .021)), 'mid': (A(.158, -.058, .032), A(.187, -.172, .021)), 'out': (A(.192, -.030, .031), A(.280, -.100, .021))}
HEEL = A(.124, .074, .030)
BALL, FINGERS = FOOT, {}                 # (the kit's names: where his toes bend; his fingers are feathers, gear.py has them)

EYE, EYE_R = A(.0600, -.0590, .8110), .0480
HINGE = A(0, .012, .786)                 # what the lower beak swings about: a line through the corners of his mouth
POUCH = A(0, -.150, .690)                # the bag under it
GOGGLES = A(0, -.040, .885)
TONGUE = [A(0, -.030, .716), A(0, -.110, .694), A(0, -.190, .690)]

# the crest: three quills swept back and to his right, and a small one in front; root to tip
CREST = {
    'crest_a': [A(-.012, .010, .905), A(-.022, .040, .938), A(-.031, .074, .968), A(-.034, .102, 1.000)],
    'crest_b': [A(-.036, .034, .892), A(-.068, .094, .922), A(-.108, .148, .946), A(-.156, .198, .962)],
    'crest_c': [A(-.052, .066, .850), A(-.080, .100, .850), A(-.108, .132, .848), A(-.136, .164, .840)],
}
TAIL = {'tail_m': [A(0, .100, .335), A(0, .140, .300), A(0, .172, .262), A(0, .196, .220)],
        'tail_l': [A(.036, .092, .335), A(.052, .130, .302), A(.066, .158, .268), A(.078, .178, .232)],
        'tail_r': [A(-.036, .092, .335), A(-.052, .130, .302), A(-.066, .158, .268), A(-.078, .178, .232)]}

CRATE = A(0, .205, .480)
BOMB, BOMB_R = A(.1080, .201, .648), .0885
FUSE = [A(0, 0, .100), A(.002, 0, .124), A(-.006, 0, .149), A(-.030, .002, .163), A(-.057, .004, .156), A(-.072, .005, .134)]      # off the bomb's middle, both bent to his right
STICKS = {'a': A(.1200, -.178, .410), 'b': A(.1680, -.154, .415)}         # each stick of dynamite's middle, left side
STICK_WAY = {'a': unit(A(-.035, .055, 1)), 'b': unit(A(-.055, .075, 1))}
STICK_H, STICK_R = .058, .0232
STRAP_TOP = A(.133, -.150, .560)

# the open wing (left) is flat: OUTER looks out of its upper side, BACK runs from the arm to the trailing edge
OUTER = unit(np.cross(FORE, A(.10, .86, -.50)))
BACK = np.cross(OUTER, FORE)
swept = lambda deg: FORE * np.cos(np.radians(deg)) + BACK * np.sin(np.radians(deg))      # a way in the wing: 0 on along the arm, 90 straight back
# the fan: five feathers on the trailing edge of the arm, wrist to armpit: root, tip, half width
FAN = {f'fan{i + 1}': (r, r + swept(a) * ln, w) for i, (r, a, ln, w) in enumerate((
    (A(.352, .034, .376), 61, .350, .053), (A(.322, .040, .404), 74, .335, .052), (A(.288, .042, .440), 87, .300, .050),
    (A(.254, .042, .474), 99, .255, .046), (A(.220, .040, .506), 110, .205, .041)))}
# for flight the hand turns flat into the wing and its three feathers lead it: how far back each points, and how much it grows
OPEN_HAND = 10, 1.08
OPEN = {'one': (15, 1.08), 'two': (31, 1.34), 'three': (47, 1.62)}
CLOTH = {**{k: ('head', v) for k, v in CREST.items()},
         'tie_a': ('head', [A(-.014, .116, .776), A(-.022, .136, .756), A(-.026, .148, .730), A(-.028, .154, .702)]),
         'tie_b': ('head', [A(.014, .116, .774), A(.024, .132, .758), A(.032, .142, .738), A(.036, .148, .716)])}


def bones():
    """[(name, parent, head, tail)] with parents first."""
    b = [
        ('root', None, A(0, 0, 0), A(0, 0, .1)),
        ('hips', 'root', A(0, .005, .315), A(0, .000, .390)),
        ('spine', 'hips', A(0, .000, .390), A(0, .000, .475)),
        ('chest', 'spine', A(0, .000, .475), A(0, .015, .620)),
        ('neck', 'chest', A(0, .022, .620), A(0, .030, .690)),
        ('neck2', 'neck', A(0, .030, .690), A(0, .025, .760)),
        ('head', 'neck2', A(0, .025, .760), A(0, .025, .900)),
        ('jaw', 'head', HINGE, HINGE + A(0, -.160, -.020)),
        ('pouch', 'jaw', POUCH, POUCH + A(0, -.020, -.090)),
        ('pouch_tip', 'pouch', A(0, -.200, .630), A(0, -.210, .585)),
        ('tongue1', 'jaw', TONGUE[0], TONGUE[1]),
        ('tongue2', 'tongue1', TONGUE[1], TONGUE[2]),
        ('goggles', 'head', GOGGLES, GOGGLES + A(0, -.05, .03)),
        ('crate', 'chest', CRATE, CRATE + A(0, 0, .10)),
        ('jacket.l', 'chest', A(.105, -.150, .470), A(.112, -.168, .320)),          # the two front panels of the jacket, free to swing
        ('jacket.r', 'chest', A(-.105, -.150, .470), A(-.112, -.168, .320)),
    ]
    for n, pts in TAIL.items():
        b.append((n, 'hips', pts[0], pts[-1]))
    for s, m in (('.l', A(1, 1, 1)), ('.r', MIRROR)):
        P = lambda n, par, h, t: b.append((n + s, par if par in ('hips', 'chest', 'head', 'crate') else par + s, h * m, t * m))
        P('shoulder', 'chest', A(.070, .010, .585), SHOULDER)
        P('upperarm', 'shoulder', SHOULDER, ELBOW)
        P('lowerarm', 'upperarm', ELBOW, WRIST)
        P('cuff', 'lowerarm', WRIST, WRIST + CUFF * .04)
        P('hand', 'lowerarm', WRIST + ARM * .012, WRIST + ARM * .060)
        P('handslot', 'hand', WRIST + ARM * .085 + PALM * .034, WRIST + ARM * .085 + PALM * .034 + FWD * .05)
        P('wrist_down', 'lowerarm', WRIST, WRIST + CUFF * .03)
        for n, (pts, _) in DIGITS.items():
            for i in range(3):
                P(f'{n}{i + 1}', f'{n}{i}' if i else 'hand', pts[i], pts[i + 1])
        for i in range(2):
            P(f'thumb{i + 1}', f'thumb{i}' if i else 'hand', THUMB[0][i], THUMB[0][i + 1])
        for n, (r, t, _) in FAN.items():
            P(n, 'lowerarm' if n in ('fan1', 'fan2', 'fan3') else 'upperarm', r, t)
        P('bomb', 'crate', BOMB, BOMB + A(0, 0, .08))
        for k, c in STICKS.items():
            P('stick_' + k, 'jacket', c + STICK_WAY[k] * STICK_H, c - STICK_WAY[k] * STICK_H)
        P('upperleg', 'hips', HIP, KNEE)
        P('lowerleg', 'upperleg', KNEE, ANKLE)
        P('foot', 'lowerleg', ANKLE, FOOT)
        P('toes', 'foot', FOOT, A(.168, -.095, .026))
        for n, (r, t) in TOES.items():
            P('toe_' + n, 'toes', r, t)
    for n, (par, pts) in CLOTH.items():
        for i in range(len(pts)):                      # (the last one marks the tip)
            t = pts[i + 1] if i + 1 < len(pts) else pts[i] + (pts[i] - pts[i - 1]) * .4
            b.append((f'cloth_{n}.{i:02d}', f'cloth_{n}.{i - 1:02d}' if i else par, A(*pts[i]), A(*t)))
    fuse = lambda m: [BOMB * m + q for q in FUSE]
    for s, m in (('.l', A(1, 1, 1)), ('.r', MIRROR)):
        f = fuse(m)
        b.append(('fuse' + s, 'bomb' + s, f[1], f[3]))
    return b
