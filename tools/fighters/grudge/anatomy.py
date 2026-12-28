"""Grudge's joints in the bind pose (metres, z up, facing -y, her left +x) and her bone list, shared by the sculpt, the rig and
the animation. Proportions measured off the owner's key art: a big head low between broad shoulders, short thick legs, huge paws."""
import os
import sys

import numpy as np

sys.path.append(os.path.join(os.path.dirname(os.path.abspath(__file__)), '../kit'))     # (the tools every fighter shares)
NAME = 'Grudge'
A = lambda *v: np.array(v, dtype=float)

ARM = A(0.669, 0.0, -0.743)      # the bind pose's arm direction (left): 48 degrees below level
PALM = A(-0.743, 0.0, -0.669)    # the way the left palm faces: in to the body
FWD = A(0, -1, 0)

SHOULDER = A(0.160, 0.012, 0.618)
ELBOW = SHOULDER + ARM * 0.150 + A(0, 0.006, 0)
WRIST = ELBOW + ARM * 0.150 + A(0, -0.010, 0)
HIP, KNEE, ANKLE = A(0.084, 0.004, 0.372), A(0.106, -0.012, 0.215), A(0.114, 0.014, 0.064)
BALL, TOE = A(0.120, -0.070, 0.030), A(0.124, -0.128, 0.028)

# finger: how far forward of the hand's middle its knuckle sits, how far out from the wrist, its radius, its length, its claw's length
FINGERS = {'index': (0.074, 0.076, 0.0315, 0.098, 0.182), 'middle': (0.013, 0.088, 0.0340, 0.106, 0.200),
           'ring': (-0.046, 0.080, 0.0310, 0.096, 0.176), 'pinky': (-0.090, 0.066, 0.0225, 0.064, 0.092)}
THUMB_CLAW = 0.108


def finger(name):
    """Left hand: knuckle, middle joint, tip."""
    f, out, r, ln, _ = FINGERS[name]
    k = WRIST + ARM * out + FWD * f
    d1 = ARM * 0.97 + PALM * 0.24 + FWD * (f * 5.0)
    d2 = ARM * 0.88 + PALM * 0.47 + FWD * (f * 4.2)
    m = k + d1 / np.linalg.norm(d1) * ln * 0.52
    return k, m, m + d2 / np.linalg.norm(d2) * ln * 0.48


THUMB = (WRIST + ARM * 0.028 + FWD * 0.050 + PALM * 0.016,
         WRIST + ARM * 0.056 + FWD * 0.095 + PALM * 0.034,
         WRIST + ARM * 0.090 + FWD * 0.115 + PALM * 0.047)

EAR = (A(0.110, 0.022, 0.862), A(0.124, 0.022, 0.888), A(0.139, 0.022, 0.924))      # (the head's places are the sculpt's: see HEAD_K)

EYE = A(0.0560, -0.0940, 0.8120)         # left eye's middle
EYE_R = 0.0370
HEAD_K, HEAD_O = 1.13, A(0, 0.004, 0.712)       # the finished head is the sculpted one this much bigger, about here


def on_head(p):
    return HEAD_O + (np.asarray(p, float) - HEAD_O) * HEAD_K


def off_head(p):
    return HEAD_O + (np.asarray(p, float) - HEAD_O) / HEAD_K


JAR = A(0.076, -0.128, 0.392)            # the honey jar's middle, on her belt's left front
JAR_AXIS = A(-0.16, -0.10, 0.98)         # up through its mouth: the wand leans in to her middle
JAR_K = 1.32                             # (and how much bigger the finished one is than the sculpted)
MIRROR = A(-1, 1, 1)


HAND_K = 0.90                            # the finished hands are the sculpted ones this much bigger, about the wrist


def _hand(p):
    """(places in left-hand numbers, the way each side mirrors, how much of the hand's own size each takes: 0 up the arm, 1 past the wrist)"""
    p = np.asarray(p, float)
    side = np.where(p[..., :1] < 0, MIRROR, 1.0)
    d = p * side - WRIST
    t = np.clip((d @ ARM + 0.010) / 0.032, 0, 1)
    return d, side, (t * t * (3 - 2 * t) * (np.abs(p[..., 0]) > 0.27))[..., None]     # (her legs are past the wrist too, but nearer her middle)


def on_hand(p):
    d, side, k = _hand(p)
    return np.asarray(p, float) + (HAND_K - 1) * k * d * side


def off_hand(p):
    q = p = np.asarray(p, float)
    for _ in range(12):
        _, side, k = _hand(q)
        q = (WRIST + (p * side - WRIST) / (1 + (HAND_K - 1) * k)) * side
    return q


def on_jar(p):
    return JAR + (np.asarray(p, float) - JAR) * JAR_K


def off_jar(p):
    return JAR + (np.asarray(p, float) - JAR) / JAR_K


def bones():
    """[(name, parent, head, tail)] with parents first."""
    ax = JAR_AXIS / np.linalg.norm(JAR_AXIS)
    b = [
        ('root', None, A(0, 0, 0), A(0, 0, 0.1)),
        ('hips', 'root', A(0, 0.006, 0.392), A(0, 0.004, 0.446)),
        ('spine', 'hips', A(0, 0.004, 0.446), A(0, 0.008, 0.530)),
        ('chest', 'spine', A(0, 0.008, 0.530), A(0, 0.014, 0.655)),
        ('neck', 'chest', A(0, 0.014, 0.655), A(0, 0.002, 0.715)),
        ('head', 'neck', A(0, 0.002, 0.715), A(0, 0.002, 0.930)),
        ('jaw', 'head', on_head((0, -0.050, 0.755)), on_head((0, -0.170, 0.730))),
        ('hair1', 'head', on_head((0, -0.050, 0.915)), on_head((0, -0.120, 0.990))),        # the mohawk: front, middle, back
        ('hair2', 'head', on_head((0, 0.000, 0.930)), on_head((0, -0.050, 1.060))),
        ('hair3', 'head', on_head((0, 0.055, 0.920)), on_head((0, 0.070, 1.010))),
        ('jar', 'hips', on_jar(JAR + ax * 0.030), on_jar(JAR - ax * 0.030)),
        ('wand', 'jar', on_jar(JAR + ax * 0.034), on_jar(JAR + ax * 0.100)),
        ('drip', 'jar', on_jar(JAR - A(0, 0.004, 0.032)), on_jar(JAR - A(0, 0.004, 0.092))),
    ]
    for s, m in (('.l', A(1, 1, 1)), ('.r', MIRROR)):
        P = lambda n, par, h, t: b.append((n + s, par if par in ('hips', 'chest', 'head') else par + s, h * m, t * m))
        P('flap', 'chest', A(0.120, -0.100, 0.560), A(0.100, -0.125, 0.440))    # the jacket's open fronts
        P('shoulder', 'chest', A(0.045, 0.012, 0.632), SHOULDER)
        P('upperarm', 'shoulder', SHOULDER, ELBOW)
        P('lowerarm', 'upperarm', ELBOW, WRIST)
        P('hand', 'lowerarm', WRIST, WRIST + ARM * 0.07)
        slot = on_hand(WRIST + ARM * 0.085 + PALM * 0.044)
        P('handslot', 'hand', slot, slot + FWD * 0.05)
        for f in FINGERS:
            k, j, t = on_hand(finger(f))
            P(f + '1', 'hand', k, j)
            P(f + '2', f + '1', j, t)
        th = on_hand(THUMB)
        P('thumb1', 'hand', th[0], th[1])
        P('thumb2', 'thumb1', th[1], th[2])
        P('upperleg', 'hips', HIP, KNEE)
        P('lowerleg', 'upperleg', KNEE, ANKLE)
        P('foot', 'lowerleg', ANKLE, BALL)
        P('toes', 'foot', BALL, TOE)
        P('ear1', 'head', on_head(EAR[0]), on_head(EAR[1]))
        P('ear2', 'ear1', on_head(EAR[1]), on_head(EAR[2]))
    return b
