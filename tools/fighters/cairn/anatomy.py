"""Cairn's joints in the bind pose (metres, z up, facing -y, his left +x) and his bone list, shared by the sculpt, the rig and the
animation. Measured off handoff/cairn/cairn-turnaround.jpg; he stands 1.0 m to the top of his shell and is 1.06 m across.

The crystals ride bones of their own, so they can grow and shrink with the crystal bar (CRYSTALS, crystals.py), and the shell rides one
too, so he can pull himself into it."""
import os
import sys

import numpy as np

sys.path.append(os.path.join(os.path.dirname(os.path.abspath(__file__)), '../kit'))     # (the tools every fighter shares)
NAME = 'Cairn'
A = lambda *v: np.array(v, dtype=float)
unit = lambda v: np.asarray(v, float) / np.linalg.norm(v)
MIRROR = A(-1, 1, 1)
SIDES = ((1, A(1, 1, 1)), (-1, MIRROR))

SHOULDER = A(0.266, -0.100, 0.668)
ELBOW = A(0.392, -0.040, 0.552)
BRACE = A(0.417, -0.112, 0.394)          # the brace's middle, on his forearm
BARREL = unit(BRACE - ELBOW)             # along the forearm
WRIST = BRACE + BARREL * 0.046
ARM = unit(A(0.02, -0.14, -1.0))         # the way the left hand hangs
PALM = unit(A(-0.74, 0.67, 0.0) - ARM * (ARM @ A(-0.74, 0.67, 0.0)))     # and the palm faces: in and back
FWD = np.cross(PALM, ARM)                # towards the first finger: in front, on the inside
HIP, KNEE, ANKLE = A(0.150, 0.004, 0.330), A(0.186, -0.018, 0.196), A(0.196, 0.018, 0.080)
BALL, TOE = A(0.210, -0.040, 0.036), A(0.224, -0.100, 0.030)

# finger: how far forward of the hand's middle its knuckle sits, how far out from the wrist, its radius, its two lengths
FINGERS = {'index': (0.052, 0.104, 0.0345, 0.070, 0.056), 'middle': (-0.004, 0.112, 0.0350, 0.070, 0.058), 'ring': (-0.058, 0.102, 0.0325, 0.062, 0.052)}


def finger(name):
    """Left hand: knuckle, middle joint, tip; the fingers hang half curled."""
    f, out, r, a, b = FINGERS[name]
    k = WRIST + ARM * out + FWD * f - PALM * 0.016
    d1 = unit(ARM * 0.92 + PALM * 0.38 + FWD * f * 1.2)
    d2 = unit(ARM * 0.36 + PALM * 0.93 - FWD * f * 1.0)
    m = k + d1 * a
    return k, m, m + d2 * b


THUMB = (WRIST + ARM * 0.030 + FWD * 0.058 + PALM * 0.012, WRIST + ARM * 0.076 + FWD * 0.108 + PALM * 0.030, WRIST + ARM * 0.132 + FWD * 0.116 + PALM * 0.050)
# toes: where each starts and where its nail points
TOES = [(A(0.178, -0.054, 0.036), A(0.172, -0.110, 0.028)), (A(0.236, -0.036, 0.036), A(0.262, -0.082, 0.028)), (A(0.268, 0.004, 0.034), A(0.314, -0.012, 0.027))]

EYE, EYE_R = A(0.0690, -0.4420, 0.8130), 0.0320
TAIL = [A(0, 0.110, 0.255), A(0.001, 0.180, 0.204), A(0.009, 0.238, 0.158), A(0.032, 0.286, 0.132)]
KNOT = A(0.072, -0.262, 0.330)           # the strap's knot, off his middle
STRAP_A = [KNOT + A(0.006, -0.012, -0.012), KNOT + A(0.020, -0.012, -0.052), KNOT + A(0.032, -0.006, -0.092), KNOT + A(0.040, 0.002, -0.130)]
STRAP_B = [KNOT + A(-0.012, -0.012, 0.000), KNOT + A(-0.044, -0.020, -0.012), KNOT + A(-0.076, -0.022, -0.027), KNOT + A(-0.104, -0.018, -0.044)]
STRIPS = {'strap_a': ('hips', STRAP_A), 'strap_b': ('hips', STRAP_B)}
SHELL = A(0, -0.010, 0.640)              # what the shell turns about
GROWTHS = ('crystal_main', 'crystal_back', 'crystal_side', 'crystal_top', 'crystal_low')          # the shell's clusters (crystals.py says which crystal is whose)


def bones():
    """[(name, parent, head, tail)] with parents first."""
    import crystals
    b = [
        ('root', None, A(0, 0, 0), A(0, 0, 0.1)),
        ('hips', 'root', A(0, 0.004, 0.350), A(0, 0.000, 0.420)),
        ('spine', 'hips', A(0, 0.000, 0.420), A(0, -0.020, 0.520)),
        ('chest', 'spine', A(0, -0.020, 0.520), A(0, -0.090, 0.680)),
        ('shell', 'chest', SHELL, SHELL + A(0, 0.10, 0.08)),
        ('neck', 'chest', A(0, -0.150, 0.735), A(0, -0.240, 0.772)),
        ('neck2', 'neck', A(0, -0.240, 0.772), A(0, -0.330, 0.788)),
        ('head', 'neck2', A(0, -0.330, 0.788), A(0, -0.330, 0.930)),
        ('crystal_brow', 'head', crystals.root('crystal_brow'), crystals.root('crystal_brow') + A(0, 0, 0.05)),
    ]
    for g in crystals.FRONT:
        b.append((g, 'chest', crystals.root(g), crystals.root(g) + A(0, -0.05, 0)))
    for g in GROWTHS:
        r = crystals.root(g)
        b.append((g, 'shell', r, r + crystals.way(g) * 0.10))
    for i in range(3):
        b.append((f'tail{i + 1}', f'tail{i}' if i else 'hips', TAIL[i], TAIL[i + 1]))
    for s, m in (('.l', A(1, 1, 1)), ('.r', MIRROR)):
        P = lambda n, par, h, t: b.append((n + s, par if par in ('hips', 'chest', 'head') else par + s, h * m, t * m))
        P('shoulder', 'chest', A(0.110, -0.070, 0.700), SHOULDER)
        P('upperarm', 'shoulder', SHOULDER, ELBOW)
        P('lowerarm', 'upperarm', ELBOW, WRIST)
        P('gems', 'lowerarm', BRACE, BRACE + BARREL * 0.05)
        P('hand', 'lowerarm', WRIST, WRIST + ARM * 0.060)
        P('handslot', 'hand', WRIST + ARM * 0.100 + PALM * 0.030, WRIST + ARM * 0.100 + PALM * 0.030 + FWD * 0.05)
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
    for n, (par, pts) in STRIPS.items():
        for i in range(len(pts)):                      # (the last one marks the tip)
            t = pts[i + 1] if i + 1 < len(pts) else pts[i] + (pts[i] - pts[i - 1]) * 0.4
            b.append((f'cloth_{n}.{i:02d}', f'cloth_{n}.{i - 1:02d}' if i else par, A(*pts[i]), A(*t)))
    return b
