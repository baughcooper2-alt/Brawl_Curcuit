"""Master Kroakus's joints in the bind pose (metres, z up, facing -y, his left +x) and his bone list, shared by the sculpt, the
rig and the animation. Measured off handoff/kroakus/reference-sheet.png; he stands 1.0 m to the top of his head.

Loose cloth and chain are bones named cloth_<strip>.00, .01 ... (root to tip): the game moves any such chain by itself."""
import os
import sys

import numpy as np

sys.path.append(os.path.join(os.path.dirname(os.path.abspath(__file__)), '../kit'))     # (the tools every fighter shares)
NAME = 'Kroakus'
A = lambda *v: np.array(v, dtype=float)
unit = lambda v: np.asarray(v, float) / np.linalg.norm(v)
MIRROR = A(-1, 1, 1)
SIDES = ((1, A(1, 1, 1)), (-1, MIRROR))

ARM = unit(A(0.660, 0.0, -0.752))
PALM = A(ARM[2], 0.0, -ARM[0])           # the way the left palm faces: in to the body
FWD = A(0, -1, 0)
SHOULDER = A(0.122, 0.010, 0.700)
ELBOW = SHOULDER + ARM * 0.150 + A(0, 0.006, 0)
WRIST = ELBOW + ARM * 0.132 + A(0, -0.010, 0)
HIP, KNEE, ANKLE = A(0.080, 0.004, 0.430), A(0.140, -0.012, 0.240), A(0.186, 0.010, 0.072)
BALL, TOE = A(0.202, -0.062, 0.026), A(0.212, -0.130, 0.022)

# finger: how far forward of the hand's middle its knuckle sits, how far out from the wrist, its radius, its length
FINGERS = {'index': (0.027, 0.050, 0.0128, 0.098), 'middle': (0.0, 0.056, 0.0132, 0.106), 'ring': (-0.027, 0.050, 0.0128, 0.094)}


def finger(name):
    """Left hand: knuckle, middle joint, tip."""
    f, out, r, ln = FINGERS[name]
    k = WRIST + ARM * out + FWD * f
    d1 = unit(ARM * 0.97 + PALM * 0.10 + FWD * (f * 13))
    d2 = unit(ARM * 0.95 + PALM * 0.34 + FWD * (f * 9))
    m = k + d1 * ln * 0.50
    return k, m, m + d2 * ln * 0.50


THUMB = (WRIST + ARM * 0.020 + FWD * 0.022 + PALM * 0.006, WRIST + ARM * 0.044 + FWD * 0.060 + PALM * 0.020, WRIST + ARM * 0.080 + FWD * 0.082 + PALM * 0.034)
TOES = [(A(0.176, -0.046, 0.026), A(0.150, -0.122, 0.022)), (A(0.200, -0.056, 0.027), A(0.212, -0.146, 0.022)), (A(0.222, -0.040, 0.026), A(0.276, -0.106, 0.022))]

EYE, EYE_R = A(0.0600, -0.0980, 0.8840), 0.0335
CRESCENT = A(0, 0.152, 0.690)            # the middle of the ring on his back
KNOT = A(0.112, 0.080, 0.940)            # the headband's knot
SASH = A(0, -0.138, 0.528)               # the belt's knot
BAND_A = [KNOT, A(0.150, 0.118, 0.972), A(0.203, 0.150, 1.020), A(0.268, 0.176, 1.036), A(0.340, 0.196, 1.002)]
BAND_B = [KNOT + A(0, 0, -0.006), A(0.168, 0.118, 0.916), A(0.236, 0.150, 0.938), A(0.308, 0.178, 0.926), A(0.384, 0.200, 0.852)]
STRIPS = {'band_a': ('head', BAND_A), 'band_b': ('head', BAND_B)}
for _s, _x in (('l', 1), ('r', -1)):
    STRIPS['sash_' + _s] = ('hips', [SASH + A(0.006 * _x, -0.006, -0.012), SASH + A(0.026 * _x, -0.018, -0.062), SASH + A(0.036 * _x, -0.023, -0.112), SASH + A(0.043 * _x, -0.024, -0.160)])
# the tunic's skirt: six chains round the hips (angle from the front, towards his left)
SKIRT = {'front_l': 24, 'side_l': 72, 'back_l': 140, 'back_r': 220, 'side_r': 288, 'front_r': 336}
BELT_Z = 0.520


def hem(deg):
    """The skirt's lower edge: a point in front, high at the hips, a round tail behind."""
    a = np.abs((np.asarray(deg, float) + 180) % 360 - 180)
    return np.interp(a, [0, 14, 34, 56, 78, 100, 135, 180], [0.292, 0.318, 0.366, 0.408, 0.414, 0.392, 0.352, 0.338])


def skirt_at(deg, t):
    """A place on the skirt: angle, and t from the belt (0) to the hem (1)."""
    deg, t = np.asarray(deg, float), np.asarray(t, float)
    a = np.radians(deg)
    z = BELT_Z + (hem(deg) - BELT_Z) * t
    d = np.clip((BELT_Z - z) / 0.20, 0, 1.2)
    rx, ry = 0.131 + 0.074 * d ** 0.8, 0.102 + 0.056 * d ** 0.8
    f = 1 + 0.030 * d * np.sin(a * 11 + 0.8 * np.sin(a * 3)) + 0.012 * d * np.sin(a * 23 + 1)
    return np.stack([np.sin(a) * rx * f, -np.cos(a) * ry * f, z], -1)


for _n, _d in SKIRT.items():
    STRIPS['skirt_' + _n] = ('hips', [skirt_at(_d, t) for t in (0.04, 0.52, 1.0)])
CHAIN = [A(0.166, 0.070, 0.500), A(0.176, 0.076, 0.450), A(0.180, 0.080, 0.400), A(0.182, 0.083, 0.350)]
STRIPS['chain'] = ('hips', CHAIN)


def bones():
    """[(name, parent, head, tail)] with parents first."""
    b = [
        ('root', None, A(0, 0, 0), A(0, 0, 0.1)),
        ('hips', 'root', A(0, 0.004, 0.460), A(0, 0.004, 0.520)),
        ('spine', 'hips', A(0, 0.004, 0.520), A(0, 0.006, 0.605)),
        ('chest', 'spine', A(0, 0.006, 0.605), A(0, 0.010, 0.740)),
        ('neck', 'chest', A(0, 0.010, 0.740), A(0, 0.004, 0.800)),
        ('head', 'neck', A(0, 0.004, 0.800), A(0, 0.004, 0.980)),
        ('crescent', 'chest', CRESCENT, CRESCENT + A(0, 0, 0.1)),
        ('kunai', 'hips', A(0.166, 0.040, 0.530), A(0.180, 0.044, 0.400)),
    ]
    for s, m in (('.l', A(1, 1, 1)), ('.r', MIRROR)):
        P = lambda n, par, h, t: b.append((n + s, par if par in ('hips', 'chest', 'head') else par + s, h * m, t * m))
        P('shoulder', 'chest', A(0.040, 0.010, 0.712), SHOULDER)
        P('upperarm', 'shoulder', SHOULDER, ELBOW)
        P('lowerarm', 'upperarm', ELBOW, WRIST)
        P('hand', 'lowerarm', WRIST, WRIST + ARM * 0.055)
        P('handslot', 'hand', WRIST + ARM * 0.055 + PALM * 0.026, WRIST + ARM * 0.055 + PALM * 0.026 + FWD * 0.05)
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
        P('sheath', 'hips', A(0.108, -0.128, 0.512), A(0.175, -0.112, 0.360))
        P('knife', 'sheath', A(0.108, -0.128, 0.512), A(0.175, -0.112, 0.360))
    for n, (par, pts) in STRIPS.items():
        for i in range(len(pts)):                      # (the last one marks the tip)
            t = pts[i + 1] if i + 1 < len(pts) else pts[i] + (pts[i] - pts[i - 1]) * 0.4
            b.append((f'cloth_{n}.{i:02d}', f'cloth_{n}.{i - 1:02d}' if i else par, A(*pts[i]), A(*t)))
    return b
