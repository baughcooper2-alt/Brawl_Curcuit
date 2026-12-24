"""Koko's face (../kit/face.py): his crooked grin is already a deep mouth; his teeth part and the jaw drops."""
import numpy as np

import sculpt
from anatomy import A
from face import grin_teeth, smooth

NAME = 'Koko'
to, un = sculpt.hs, sculpt.un
UP, LOW = (lambda x: sculpt.line(sculpt.UP, x)), (lambda x: sculpt.line(sculpt.LOW, x))
_x = np.linspace(-.112, .109, 25)


def skin_y(x, z):
    lo, hi = np.full(x.shape, -.45), np.full(x.shape, -.05)
    for _ in range(26):
        m = (lo + hi) / 2
        out = sculpt.muzzle(np.stack([x, m, z], -1).astype(np.float32)) > 0
        lo, hi = np.where(out, m, lo), np.where(out, hi, m)
    return hi


_mid = .5 * (UP(_x) + LOW(_x))
LINE = np.stack([_x, skin_y(_x, _mid), _mid], 1)
SKIN = [(0, -.26, .67)]
_lid = lambda x, y, z: tuple(sculpt.lid(x, y, z) + A(0, -.006, .001))
SOFT = [_lid(.090, -.243, .917), tuple(np.array(_lid(.090, -.243, .917)) * A(-1, 1, 1)), (0, -.298, .774), (0, -.10, .64), (.20, -.02, .75)]     # brows, nose, the fur under his chin
CUT = False
HINGE = (0, -.085, .755)
SLOPE, HANG, CHIN, FRONT = .50, .42, .600, .0
EYE, EYE_R = sculpt.EYE, sculpt.EYE_R
LIDS = dict(tilt=.42, start=40, low_start=52, low_tilt=.12)
GAZE, IRIS = (.0560, -.2150, .8280), .52
BROW = [_lid(*p) for p in ((.024, -.235, .865), (.052, -.240, .890), (.090, -.229, .917), (.124, -.202, .936), (.152, -.170, .934))]
BROW_FALL, BROW_K = .75, .90
CORNER, LIP, OPEN = .36, .150, .010
TEETH = [(0, -.2704, .7224)]
NOSE = (0, -.282, .775), (.046, .040, .030)


def pocket(B, q, skin, ln):
    pass


def split(x):
    return .5 * (UP(x) + LOW(x)) + .0010


def mouth(I, ln, B, q):
    I.tongue(A(0, -.150, .700), A(0, -.236, .7010), .050, .0110, {'jawfit': 1.0})


def teeth(B, part, I, un, to):
    grin_teeth(B, part, I, un, to, split, un(B.p))


def shut(P, sd, zz, dz, u, front):
    x = np.clip(P[:, 0], -.112, .109)
    a, b = UP(x), LOW(x)
    m = b + .45 * (a - b)
    up = np.where(sd > 0, (m + .0006 - a) * np.exp(-np.maximum(0, P[:, 2] - a) / .036), 0)
    lo = np.where(sd < 0, (m - .0006 - b) * np.exp(-np.maximum(0, b - P[:, 2]) / .036), 0)
    k = front * smooth(.128, .106, np.abs(P[:, 0]))
    return np.stack([0 * x, -.12 * np.abs(up + lo) * k, (up + lo) * k], 1)


def colours(B, q, skin):
    return dict(flesh=((150, 44, 52), (40, 8, 14)), gum=((214, 104, 108), (120, 40, 50)), tongue=((236, 120, 126), (176, 62, 76)), tooth=((244, 238, 226), (200, 184, 170)),
                lid=((226, 152, 112), (168, 98, 72)), lash=((52, 24, 20), (26, 12, 10)), lip=((52, 20, 20), (92, 32, 36)), white=((252, 250, 247),) * 2)
