"""Jackpot's joints in the bind pose (metres, z up, facing -y, his left +x) and his bone list, shared by the sculpt, the rig and the
animation. Measured off handoff/jackpot/jackpot-hero.png; he stands 1.0 m to the top of his hat.

What he conjures (cards, dice, slot machine, umbrella ...) is part of his model: a hundredth of its size at rest, on a bone of its own that
a clip scales up (GADGETS; gadgets.py, gear.py). The coat tails are cloth_ bones: the game moves them by itself; so does it
his tail (tail.00 ..)."""
import os
import sys

import numpy as np

sys.path.append(os.path.join(os.path.dirname(os.path.abspath(__file__)), '../kit'))     # (the tools every fighter shares)
NAME = 'Jackpot'
A = lambda *v: np.array(v, dtype=float)
unit = lambda v: np.asarray(v, float) / np.linalg.norm(v)
MIRROR = A(-1, 1, 1)
SIDES = ((1, A(1, 1, 1)), (-1, MIRROR))

ARM = unit(A(0.660, 0.0, -0.752))
PALM = A(ARM[2], 0.0, -ARM[0])           # the way the left palm faces: in to the body
FWD = A(0, -1, 0)
SHOULDER = A(0.108, 0.012, 0.698)
ELBOW = SHOULDER + ARM * 0.138 + A(0, 0.006, 0)
WRIST = ELBOW + ARM * 0.128 + A(0, -0.010, 0)
HIP, KNEE, ANKLE = A(0.060, 0.006, 0.492), A(0.082, -0.012, 0.308), A(0.098, 0.018, 0.118)
BALL, TOE = A(0.110, -0.078, 0.040), A(0.116, -0.140, 0.038)

# finger: how far forward of the hand's middle its knuckle sits, how far out from the wrist, its radius, its length
FINGERS = {'index': (0.0300, 0.064, 0.0156, 0.098), 'middle': (0.0, 0.071, 0.0162, 0.103), 'ring': (-0.0295, 0.063, 0.0156, 0.089)}


def finger(name):
    """Left hand: knuckle, middle joint, tip."""
    f, out, r, ln = FINGERS[name]
    k = WRIST + ARM * out + FWD * f
    d1 = unit(ARM * 0.97 + PALM * 0.14 + FWD * (f * 7))
    d2 = unit(ARM * 0.93 + PALM * 0.38 + FWD * (f * 5))
    m = k + d1 * ln * 0.52
    return k, m, m + d2 * ln * 0.48


THUMB = (WRIST + ARM * 0.024 + FWD * 0.029 + PALM * 0.009, WRIST + ARM * 0.051 + FWD * 0.069 + PALM * 0.024, WRIST + ARM * 0.087 + FWD * 0.089 + PALM * 0.040)

HEAD_K, HEAD_C = 1.17, A(0, 0.006, 0.775)          # his head is sculpted at a natural size and made this much bigger, about its joint
big = lambda p: HEAD_C + (np.asarray(p, float) - HEAD_C) * HEAD_K
EYE0, EAR0 = A(0.0470, -0.0715, 0.8710), (A(0.082, 0.018, 0.914), A(0.110, 0.022, 0.960), A(0.134, 0.026, 1.006))
EYE, EYE_R = big(EYE0), 0.0370 * HEAD_K
EAR = tuple(big(p) for p in EAR0)
HAT = big(A(0.004, -0.008, 0.9460))      # the middle of the brim
HAT_TILT = (-5.0, 7.0)                   # back, and over to his left (degrees)
TAIL = [A(0, 0.070, 0.505), A(0, 0.150, 0.440), A(0, 0.245, 0.425), A(0, 0.338, 0.470), A(0, 0.400, 0.560), A(0, 0.405, 0.660)]
TAIL_R = [0.036, 0.078, 0.108, 0.112, 0.086, 0.030]
BUCKLE = A(0, -0.089, 0.553)
WAIST = 0.572                            # where the coat's skirt starts
# the coat's tails: four chains round the hips (angle from the front, towards his left)
SKIRT = {'side_l': 80, 'back_l': 150, 'back_r': 210, 'side_r': 280}


def hem(deg):
    """The tails' lower edge: open in front, a long point behind each leg, split at the back."""
    a = np.abs((np.asarray(deg, float) + 180) % 360 - 180)
    return np.interp(a, [44, 60, 80, 100, 125, 146, 164, 180], [0.500, 0.446, 0.436, 0.412, 0.356, 0.314, 0.336, 0.360])


def skirt_at(deg, t):
    """A place on the tails: angle, and t from the waist (0) to the hem (1)."""
    deg, t = np.asarray(deg, float), np.asarray(t, float)
    a = np.radians(deg)
    z = WAIST + (hem(deg) - WAIST) * t
    d = np.clip((WAIST - z) / 0.22, 0, 1.3)
    rx, ry = 0.106 + 0.076 * d ** 0.85, 0.086 + 0.074 * d ** 0.85
    f = 1 + 0.030 * d * np.sin(a * 7 + 0.6)
    return np.stack([np.sin(a) * rx * f, -np.cos(a) * ry * f + 0.006, z], -1)


STRIPS = {}
for _n, _d in SKIRT.items():
    STRIPS['skirt_' + _n] = ('hips', [skirt_at(_d, t) for t in (0.04, 0.52, 1.0)])

GADGETS = ('card_r', 'card_l', 'chip', 'dice', 'fan', 'deck', 'c1', 'c2', 'c3', 'c4', 'c5', 'c6', 'knuckles', 'fist', 'bigchip', 'wheel', 'slot', 'lever', 'stool', 'table',
           'brolly', 'canopy', 'lid', 'bag')
SMALL = 0.01                             # how big they are at rest


def den(name):
    """Where a gadget waits, tiny: in the open in front of him, so nothing shades it when it is painted."""
    i = GADGETS.index(name)
    return A(0.03 * (i % 5 - 2), -0.36, 0.20 + 0.03 * (i // 5))


def bones():
    """[(name, parent, head, tail)] with parents first."""
    b = [
        ('root', None, A(0, 0, 0), A(0, 0, 0.1)),
        ('hips', 'root', A(0, 0.004, 0.520), A(0, 0.004, 0.565)),
        ('spine', 'hips', A(0, 0.004, 0.565), A(0, 0.006, 0.630)),
        ('chest', 'spine', A(0, 0.006, 0.630), A(0, 0.010, 0.735)),
        ('neck', 'chest', A(0, 0.010, 0.735), A(0, 0.004, 0.785)),
        ('head', 'neck', A(0, 0.004, 0.785), A(0, 0.004, 0.960)),
        ('hat', 'head', HAT, HAT + A(0, 0, 0.08)),
    ]
    for i in range(6):
        t = TAIL[i + 1] if i < 5 else TAIL[5] + (TAIL[5] - TAIL[4]) * 0.4
        b.append((f'tail.{i:02d}', f'tail.{i - 1:02d}' if i else 'hips', TAIL[i], t))
    for g in GADGETS:
        b.append((g, 'root', den(g), den(g) + A(0, 0, 0.02)))
    for s, m in (('.l', A(1, 1, 1)), ('.r', MIRROR)):
        P = lambda n, par, h, t: b.append((n + s, par if par in ('hips', 'chest', 'head') else par + s, h * m, t * m))
        P('shoulder', 'chest', A(0.036, 0.012, 0.708), SHOULDER)
        P('upperarm', 'shoulder', SHOULDER, ELBOW)
        P('lowerarm', 'upperarm', ELBOW, WRIST)
        P('hand', 'lowerarm', WRIST, WRIST + ARM * 0.055)
        P('handslot', 'hand', WRIST + ARM * 0.062 + PALM * 0.030, WRIST + ARM * 0.062 + PALM * 0.030 + FWD * 0.05)
        for f in FINGERS:
            k, j, t = finger(f)
            P(f + '1', 'hand', k, j)
            P(f + '2', f + '1', j, t)
        P('thumb1', 'hand', THUMB[0], THUMB[1])
        P('thumb2', 'thumb1', THUMB[1], THUMB[2])
        P('upperleg', 'hips', HIP, KNEE)
        P('lowerleg', 'upperleg', KNEE, ANKLE)
        P('foot', 'lowerleg', ANKLE, BALL)
        P('toes', 'foot', BALL, TOE)
        P('ear1', 'head', EAR[0], EAR[1])
        P('ear2', 'ear1', EAR[1], EAR[2])
    for n, (par, pts) in STRIPS.items():
        for i in range(len(pts)):                      # (the last one marks the tip)
            t = pts[i + 1] if i + 1 < len(pts) else pts[i] + (pts[i] - pts[i - 1]) * 0.4
            b.append((f'cloth_{n}.{i:02d}', f'cloth_{n}.{i - 1:02d}' if i else par, A(*pts[i]), A(*t)))
    return b
