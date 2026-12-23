"""Kaiser's joints in the bind pose (metres, z up, facing -y, his left +x) and his bone list, shared by the sculpt, the rig
and the animation. The names are the ones the game looks up (Editor/ModelCheck.cs), plus his ears, tail, fingers and gear."""
import os
import sys

import numpy as np

sys.path.append(os.path.join(os.path.dirname(os.path.abspath(__file__)), '../kit'))     # (the tools every fighter shares)
NAME = 'Kaiser'

A = lambda *v: np.array(v, dtype=float)

ARM = A(0.669, 0.0, -0.743)      # the bind pose's arm direction (left): 48 degrees below level
PALM = A(-0.743, 0.0, -0.669)    # the way the left palm faces: in to the body
FWD = A(0, -1, 0)

SHOULDER = A(0.158, 0.012, 0.655)
ELBOW = SHOULDER + ARM * 0.150 + A(0, 0.006, 0)
WRIST = ELBOW + ARM * 0.140 + A(0, -0.010, 0)
HIP, KNEE, ANKLE = A(0.076, 0.004, 0.385), A(0.088, -0.010, 0.222), A(0.092, 0.012, 0.070)
BALL, TOE = A(0.097, -0.075, 0.030), A(0.100, -0.135, 0.028)

# finger: how far forward of the hand's middle its knuckle sits, how far out from the wrist, its radius, its length
FINGERS = {'index': (0.044, 0.080, 0.0196, 0.074), 'middle': (0.015, 0.086, 0.0204, 0.078),
           'ring': (-0.015, 0.084, 0.0200, 0.074), 'pinky': (-0.043, 0.075, 0.0184, 0.063)}


def finger(name):
    """Left hand: knuckle, middle joint, tip."""
    f, out, r, ln = FINGERS[name]
    k = WRIST + ARM * out + FWD * f
    d1 = ARM * 0.97 + PALM * 0.24 + FWD * (f * 1.5)
    d2 = ARM * 0.88 + PALM * 0.47 + FWD * (f * 1.0)
    m = k + d1 / np.linalg.norm(d1) * ln * 0.52
    return k, m, m + d2 / np.linalg.norm(d2) * ln * 0.48


THUMB = (WRIST + ARM * 0.028 + FWD * 0.038 + PALM * 0.010,
         WRIST + ARM * 0.056 + FWD * 0.074 + PALM * 0.022,
         WRIST + ARM * 0.092 + FWD * 0.088 + PALM * 0.032)

EAR = (A(0.064, 0.022, 0.915), A(0.080, 0.024, 1.005), A(0.090, 0.020, 1.095))
TAIL = [A(0, 0.072, 0.405), A(0, 0.128, 0.365), A(0, 0.180, 0.300), A(0, 0.222, 0.226), A(0, 0.250, 0.140)]

EYE = A(0.041, -0.082, 0.822)            # left eye's middle
GOGGLE = A(0, -0.118, 0.905)             # the goggles' mount on the helmet's brow: the joint they swing on
LENS_UP = A(0, -0.166, 0.900)            # the middle tube's middle, stowed
MIRROR = A(-1, 1, 1)


def bones():
    """[(name, parent, head, tail)] with parents first."""
    b = [
        ('root', None, A(0, 0, 0), A(0, 0, 0.1)),
        ('hips', 'root', A(0, 0.006, 0.410), A(0, 0.004, 0.470)),
        ('spine', 'hips', A(0, 0.004, 0.470), A(0, 0.008, 0.560)),
        ('chest', 'spine', A(0, 0.008, 0.560), A(0, 0.014, 0.690)),
        ('neck', 'chest', A(0, 0.014, 0.690), A(0, 0.002, 0.755)),
        ('head', 'neck', A(0, 0.002, 0.755), A(0, 0.002, 0.950)),
        ('jaw', 'head', A(0, -0.040, 0.765), A(0, -0.150, 0.742)),
        ('goggles', 'head', GOGGLE, GOGGLE + A(0, -0.05, 0)),
        ('goggle_beam', 'goggles', LENS_UP + A(0, -0.022, 0), LENS_UP + A(0, -0.072, 0)),
        ('pouch_1', 'chest', A(0.068, -0.112, 0.572), A(0.068, -0.112, 0.500)),
        ('pouch_2', 'chest', A(0.0, -0.122, 0.572), A(0.0, -0.122, 0.500)),
        ('pouch_3', 'chest', A(-0.068, -0.112, 0.572), A(-0.068, -0.112, 0.500)),
        ('pouch_hip', 'hips', A(-0.122, -0.030, 0.432), A(-0.130, -0.032, 0.365)),
        ('baton', 'hips', A(0.125, 0.0, 0.420), A(0.150, 0.030, 0.500)),
    ]
    for i in range(4):
        b.append((f'tail{i + 1}', f'tail{i}' if i else 'hips', TAIL[i], TAIL[i + 1]))
    for s, m in (('.l', A(1, 1, 1)), ('.r', MIRROR)):
        P = lambda n, par, h, t: b.append((n + s, par if par in ('hips', 'chest', 'head') else par + s, h * m, t * m))
        P('shoulder', 'chest', A(0.045, 0.012, 0.672), SHOULDER)
        P('upperarm', 'shoulder', SHOULDER, ELBOW)
        P('lowerarm', 'upperarm', ELBOW, WRIST)
        P('hand', 'lowerarm', WRIST, WRIST + ARM * 0.07)
        P('handslot', 'hand', WRIST + ARM * 0.085 + PALM * 0.034, WRIST + ARM * 0.085 + PALM * 0.034 + FWD * 0.05)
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
    return b
