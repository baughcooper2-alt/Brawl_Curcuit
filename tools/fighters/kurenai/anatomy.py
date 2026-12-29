"""Kurenai's joints in the bind pose (metres, z up, facing -y, her left +x) and his bone list, shared by the sculpt, the rig and the
animation. Measured off handoff/kurenai/kurenai-hero.webp; she stands 1.0 m to the crown, her ears reach 1.17.

What swings by itself in the game is on cloth_ bones: six of her seven tails, the scarf's ends, the coat's panels, the red sash, the tassel and the
sleeves' points. The middle tail is tail.00 .., as every fighter's is. The sword has a bone of its own and rests in its sheath."""
import os
import sys

import numpy as np

sys.path.append(os.path.join(os.path.dirname(os.path.abspath(__file__)), '../kit'))     # (the tools every fighter shares)
NAME = 'Kurenai'
A = lambda *v: np.array(v, dtype=float)
unit = lambda v: np.asarray(v, float) / np.linalg.norm(v)
MIRROR = A(-1, 1, 1)
SIDES = ((1, A(1, 1, 1)), (-1, MIRROR))

ARM = unit(A(0.660, 0.0, -0.752))
PALM = A(ARM[2], 0.0, -ARM[0])           # the way the left palm faces: in to the body
FWD = A(0, -1, 0)
SHOULDER = A(0.108, 0.012, 0.700)
ELBOW = SHOULDER + ARM * 0.140 + A(0, 0.006, 0)
WRIST = ELBOW + ARM * 0.128 + A(0, -0.010, 0)
HIP, KNEE, ANKLE = A(0.062, 0.006, 0.500), A(0.092, -0.014, 0.300), A(0.106, 0.020, 0.112)
BALL, TOE = A(0.118, -0.080, 0.044), A(0.124, -0.150, 0.040)

# finger: how far forward of the hand's middle its knuckle sits, how far out from the wrist, its radius, its length (without the claw)
FINGERS = {'index': (0.0345, 0.062, 0.0135, 0.074), 'middle': (0.0115, 0.069, 0.0140, 0.080), 'ring': (-0.0115, 0.067, 0.0138, 0.076), 'pinky': (-0.0340, 0.059, 0.0128, 0.064)}
CLAW = 0.034


def finger(n):
    """Knuckle, middle joint and tip of a left finger (nearly straight, as he's built)."""
    f, out, r, ln = FINGERS[n]
    k = WRIST + ARM * out + FWD * f
    d = unit(ARM + FWD * f * 2.2 + PALM * 0.05)
    j = k + d * ln * 0.50
    return k, j, j + unit(d + PALM * 0.16) * ln * 0.50


THUMB = (WRIST + ARM * 0.018 + FWD * 0.032 + PALM * 0.008, WRIST + ARM * 0.048 + FWD * 0.064 + PALM * 0.022, WRIST + ARM * 0.080 + FWD * 0.082 + PALM * 0.034)

HEAD_K, HEAD_C = 1.10, A(0, 0.006, 0.785)          # her head is sculpted at a natural size and made this much bigger, about its joint
big = lambda p: HEAD_C + (np.asarray(p, float) - HEAD_C) * HEAD_K
EYE0, EAR0 = A(0.0480, -0.0670, 0.8790), (A(0.066, 0.022, 0.940), A(0.094, 0.030, 1.035), A(0.112, 0.034, 1.132))
EYE, EYE_R = big(EYE0), 0.0370 * HEAD_K
EAR = tuple(big(p) for p in EAR0)

# --- her seven tails: a fan behind her, open both across and up and down so it reads from the side too -------------------------------
TAIL_ROOT = A(0, 0.082, 0.545)
# name: (across, back, up) it sets off in, the way its tip curls, length, thickest
_FAN = {'tail': ((0.0, 1.0, 0.60), (0.16, 0.30, 1.0), 0.80, 0.082),                              # (off to, curls to, length, thickest)
        'cloth_tail_up_l': ((0.52, 0.66, 0.92), (0.95, 0.40, 0.42), 0.78, 0.080), 'cloth_tail_mid_l': ((0.88, 0.74, 0.20), (0.50, 0.25, 1.0), 0.74, 0.076),
        'cloth_tail_low_l': ((0.66, 0.90, 0.02), (0.62, 0.40, -0.90), 0.66, 0.070)}
FAN = {}
for _n, _v in _FAN.items():
    FAN[_n] = _v
    if _n != 'tail':
        FAN[_n[:-1] + 'r'] = (tuple(A(*_v[0]) * MIRROR), tuple(A(*_v[1]) * MIRROR), _v[2], _v[3])
TAIL_N = 5                                                             # joints a tail
TAIL_W = np.array([0.24, 0.42, 0.88, 1.0, 0.70, 0.015])                   # its width along it, a share of the thickest


def tail_line(n):
    """A tail's joints, root to tip: straight back off her on a thin stem, so it floats clear of her, then its own way, its tip curling."""
    d, c, ln, _ = FAN[n]
    d, c = unit(d), unit(c)
    p = [TAIL_ROOT + A(d[0] * 0.030, 0, 0.030 * d[2])]
    for i in range(TAIL_N):
        t = i / (TAIL_N - 1)
        off = A(d[0] * 0.5, 1.0, -0.05) * (1.5 if i == 0 else 0.45 if i == 1 else 0)
        p.append(p[-1] + unit(off + d * (1 - t ** 2) + c * 1.5 * t ** 1.6) * ln / TAIL_N)
    return np.array(p)


TAILS = {n: tail_line(n) for n in FAN}
TAIL = list(TAILS['tail'])

# --- the coat's skirt: three chains a side, open in front, parted behind for the tails ------------------------------------------------
WAIST = 0.578
BELT_Z = 0.566
SKIRT = {'front_l': 38, 'side_l': 88, 'back_l': 138, 'back_r': 222, 'side_r': 272, 'front_r': 322}
OPEN = (24, 160)                          # where a side's panel starts and ends (degrees from the front)


def hem(deg):
    """The panels' lower edge: a long corner in front, up over the side, a point behind."""
    a = np.abs((np.asarray(deg, float) + 180) % 360 - 180)
    return np.interp(a, [24, 40, 62, 90, 115, 140, 160], [0.196, 0.226, 0.262, 0.282, 0.262, 0.216, 0.180])


def skirt_at(deg, t):
    """A place on the skirt: angle, and t from the waist (0) to the hem (1)."""
    deg, t = np.asarray(deg, float), np.asarray(t, float)
    a = np.radians(deg)
    z = WAIST + (hem(deg) - WAIST) * t
    d = np.clip((WAIST - z) / 0.32, 0, 1.3)
    rx, ry = 0.106 + 0.116 * d ** 0.80, 0.090 + 0.106 * d ** 0.80
    f = 1 + 0.030 * d * np.sin(a * 6 + 0.9)
    return np.stack([np.sin(a) * rx * f, -np.cos(a) * ry * f + 0.006, z], -1)


STRIPS = {}
for _n, _d in SKIRT.items():
    STRIPS['skirt_' + _n] = ('hips', [skirt_at(_d, t) for t in (0.04, 0.36, 0.68, 1.0)])
SASH = [A(0.004, -0.106, 0.548), A(0.006, -0.130, 0.460), A(0.010, -0.146, 0.370), A(0.014, -0.154, 0.262)]          # the red cloth hanging in front
STRIPS['sash'] = ('hips', SASH)
SCARF = {'scarf_l': [A(0.034, 0.090, 0.752), A(0.062, 0.140, 0.690), A(0.082, 0.170, 0.610), A(0.096, 0.182, 0.520)],
         'scarf_r': [A(-0.034, 0.090, 0.752), A(-0.066, 0.146, 0.680), A(-0.092, 0.176, 0.590), A(-0.110, 0.190, 0.480)]}
STRIPS.update({n: ('chest', p) for n, p in SCARF.items()})
TASSEL = [A(-0.082, -0.092, 0.530), A(-0.092, -0.112, 0.484), A(-0.100, -0.122, 0.436), A(-0.106, -0.126, 0.392)]
STRIPS['chain_tassel'] = ('hips', TASSEL)

# --- the sword at her left hip: the sheath runs down and back, the grip up and ahead ------------------------------------------------------
SWORD_DIR = unit(A(0.10, -0.80, 0.56))   # from the sheath's foot toward the end of the grip
MOUTH_AT = A(0.150, -0.080, 0.545)         # the sheath's mouth (the guard sits on it)
BLADE, GRIP = 0.420, 0.150
SWORD_SIDE = unit(np.cross(SWORD_DIR, A(1, 0, 0)))       # the way the cutting edge looks


def bones():
    """[(name, parent, head, tail)] with parents first."""
    b = [
        ('root', None, A(0, 0, 0), A(0, 0, 0.1)),
        ('hips', 'root', A(0, 0.004, 0.525), A(0, 0.004, 0.572)),
        ('spine', 'hips', A(0, 0.004, 0.572), A(0, 0.006, 0.634)),
        ('chest', 'spine', A(0, 0.006, 0.634), A(0, 0.010, 0.738)),
        ('neck', 'chest', A(0, 0.010, 0.738), A(0, 0.004, 0.790)),
        ('head', 'neck', A(0, 0.004, 0.790), A(0, 0.004, 0.965)),
        ('sheath', 'hips', MOUTH_AT, MOUTH_AT - SWORD_DIR * 0.12),
        ('sword', 'hips', MOUTH_AT + SWORD_DIR * GRIP * 0.45, MOUTH_AT + SWORD_DIR * (GRIP * 0.45 + 0.05)),
    ]
    for n, P in TAILS.items():
        for i in range(TAIL_N + 1):
            t = P[i + 1] if i < TAIL_N else P[-1] + (P[-1] - P[-2]) * 0.4
            b.append((f'{n}.{i:02d}', f'{n}.{i - 1:02d}' if i else 'hips', P[i], t))
    for s, m in (('.l', A(1, 1, 1)), ('.r', MIRROR)):
        P = lambda n, par, h, t: b.append((n + s, par if par in ('hips', 'chest', 'head') else par + s, h * m, t * m))
        P('shoulder', 'chest', A(0.036, 0.012, 0.710), SHOULDER)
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
