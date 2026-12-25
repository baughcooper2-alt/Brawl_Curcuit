"""Briggs's joints in the bind pose (metres, z up, facing -y, his left +x) and his bone list, shared by the sculpt, the rig and the
animation. Measured off handoff/briggs/briggs-turnaround.webp; he stands 1.0 m to the top of his helmet and is 1.15 m across.

What he pulls out (a rail, TNT, a cart ...) is part of his model: a hundredth of its size at rest, on a bone of its own that a clip
scales up (GADGETS; gear.py)."""
import os
import sys

import numpy as np

sys.path.append(os.path.join(os.path.dirname(os.path.abspath(__file__)), '../kit'))     # (the tools every fighter shares)
NAME = 'Briggs'
A = lambda *v: np.array(v, dtype=float)
unit = lambda v: np.asarray(v, float) / np.linalg.norm(v)
MIRROR = A(-1, 1, 1)
SIDES = ((1, A(1, 1, 1)), (-1, MIRROR))

SHOULDER = A(0.240, 0.036, 0.660)
ELBOW = A(0.378, 0.058, 0.546)
WRIST = A(0.446, 0.036, 0.398)
ARM = unit(A(0.03, -0.26, -1.0))         # the way the left claws point
PALM = unit(A(-0.70, 0.71, 0.0) - ARM * (ARM @ A(-0.70, 0.71, 0.0)))     # and the palm faces: in and back, as a mole's
FWD = np.cross(PALM, ARM)                # towards the first claw: in front, on the inside
BARREL = unit(WRIST - ELBOW)             # along the forearm
HIP, KNEE, ANKLE = A(0.108, 0.012, 0.385), A(0.172, -0.018, 0.262), A(0.196, 0.040, 0.120)
BALL, TOE = A(0.198, -0.105, 0.055), A(0.198, -0.185, 0.050)

# claw: how far along the hand its knuckle sits, how far out from the wrist, its radius, its whole length, the claw's own length
FINGERS = {'index': (0.094, 0.028, 0.0400, 0.130, 0.205), 'middle': (0.002, 0.042, 0.0450, 0.130, 0.228), 'ring': (-0.088, 0.034, 0.0400, 0.130, 0.205)}


def finger(name):
    """Left hand: knuckle, the claw's root, a place half way down the claw (what the floor stops)."""
    f, out, r, ln, _ = FINGERS[name]
    k = WRIST + ARM * out + FWD * f - PALM * 0.028
    d = unit(ARM + FWD * f * 1.2)
    return k, k + d * 0.034, k + d * ln


THUMB = (WRIST + ARM * 0.02 + FWD * 0.05, WRIST + ARM * 0.05 + FWD * 0.06, WRIST + ARM * 0.08 + FWD * 0.06)      # (he has none: no bones)

EYE, EYE_R = A(0.0660, -0.1050, 0.8165), 0.0350
LAMP = A(0, -0.150, 0.934)               # the headlamp's middle
CRATE = A(0, 0.312, 0.580)               # the crate's middle
PACK = A(0, 0.165, 0.660)                # what it swings from
SCARF = [A(0, -0.196, 0.655), A(0, -0.206, 0.590), A(0, -0.200, 0.528)]
STRIPS = {'scarf': ('chest', SCARF)}
GADGETS = ('rail', 'tnt', 'plunger', 'nugget', 'gem', 'gems', 'lunch', 'seat', 'cart')
SMALL = 0.01                             # how big they are at rest


def den(name):
    """Where a gadget waits, tiny: in the open in front of him, so nothing shades it when it is painted."""
    i = GADGETS.index(name)
    return A(0.03 * (i % 3 - 1), -0.36, 0.20 + 0.03 * (i // 3))


def bones():
    """[(name, parent, head, tail)] with parents first."""
    b = [
        ('root', None, A(0, 0, 0), A(0, 0, 0.1)),
        ('hips', 'root', A(0, 0.010, 0.410), A(0, 0.010, 0.470)),
        ('spine', 'hips', A(0, 0.010, 0.470), A(0, 0.012, 0.550)),
        ('chest', 'spine', A(0, 0.012, 0.550), A(0, 0.018, 0.690)),
        ('neck', 'chest', A(0, 0.018, 0.690), A(0, 0.006, 0.745)),
        ('head', 'neck', A(0, 0.006, 0.745), A(0, 0.006, 0.930)),
        ('helmet', 'head', A(0, -0.006, 0.850), A(0, -0.006, 0.980)),
        ('lamp_beam', 'helmet', LAMP + A(0, -0.050, 0), LAMP + A(0, -0.100, 0)),
        ('pack', 'chest', PACK, PACK + A(0, 0.12, 0)),
        ('ore', 'pack', CRATE + A(0, 0, 0.10), CRATE + A(0, 0, 0.22)),
    ]
    for g in GADGETS:
        b.append((g, 'root', den(g), den(g) + A(0, 0, 0.02)))
    for s, m in (('.l', A(1, 1, 1)), ('.r', MIRROR)):
        P = lambda n, par, h, t: b.append((n + s, par if par in ('hips', 'chest', 'head') else par + s, h * m, t * m))
        P('shoulder', 'chest', A(0.075, 0.024, 0.672), SHOULDER)
        P('upperarm', 'shoulder', SHOULDER, ELBOW)
        P('lowerarm', 'upperarm', ELBOW, WRIST)
        P('hand', 'lowerarm', WRIST, WRIST + ARM * 0.055)
        P('handslot', 'hand', WRIST + ARM * 0.120 + PALM * 0.030, WRIST + ARM * 0.120 + PALM * 0.030 + FWD * 0.05)
        for f in FINGERS:
            k, j, t = finger(f)
            P(f + '1', 'hand', k, j)
            P(f + '2', f + '1', j, t)
        P('upperleg', 'hips', HIP, KNEE)
        P('lowerleg', 'upperleg', KNEE, ANKLE)
        P('foot', 'lowerleg', ANKLE, BALL)
        P('toes', 'foot', BALL, TOE)
        P('pouch', 'hips', A(0.150, -0.165, 0.470), A(0.150, -0.170, 0.390))
    for n, (par, pts) in STRIPS.items():
        for i in range(len(pts)):                      # (the last one marks the tip)
            t = pts[i + 1] if i + 1 < len(pts) else pts[i] + (pts[i] - pts[i - 1]) * 0.4
            b.append((f'cloth_{n}.{i:02d}', f'cloth_{n}.{i - 1:02d}' if i else par, A(*pts[i]), A(*t)))
    return b
