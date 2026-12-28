"""Jackpot's face (../kit/face.py): a raccoon's short muzzle, parted along his smile, with small sharp teeth. Written at the size his
head was sculpted, then grown with it (anatomy.big)."""
import numpy as np

import sculpt
from anatomy import A, EYE, EYE_R as _R, HEAD_K as K, big, unit
from face import edge, norm, sack, smooth

NAME = 'Jackpot'
to = un = lambda p: np.asarray(p, float)
_M = sculpt.MOUTH + A(0, .0030, 0)
LINE = np.concatenate([_M[:0:-1] * A(-1, 1, 1), _M])
B_ = lambda *p: tuple(big(p))
SKIN = [B_(0, -.10, .772), B_(.030, -.150, .812)]
SOFT = [B_(.050, -.120, .897), B_(-.050, -.120, .897)]                      # brows
CUT = True
HINGE = B_(0, -.030, .806)
SLOPE, HANG, CHIN, FRONT = .55, .32, float(big((0, 0, .752))[2]), -.03
EYE_R = _R
OLD_LIDS = []
LIDS = dict(tilt=.44, start=33, low_start=50, low_tilt=.10)
GAZE, IRIS = tuple(EYE + _R * unit(A(-.02, -1, -.10))), .50
BROW, BROW_FALL, BROW_K = [B_(.014, -.121, .874), B_(.030, -.124, .884), B_(.050, -.120, .893), B_(.072, -.102, .899), B_(.090, -.076, .902)], .80, .62
CORNER, LIP, OPEN = .42, .115, .002
C = A(*big((0, -.050, .802)))


def inside(p, ln):
    u, z, off = ln.near(p)
    return (off < .015) & (u > .012) & (u < .988) & (np.abs(p[:, 2] - z) < .0034)


def pocket(B, q, skin, ln):
    pass


def shut(P, sd, zz, dz, u, front):
    return np.zeros((len(P), 3))


def mouth(I, ln, B, q):
    R, u = edge(B, q, ln)
    inn = norm((C - R) * A(1, 1, 0))
    sack(I, R, R, C, .030, .018, .0076, inn)
    f = lambda t: np.stack([np.interp(t, u, R[:, i]) for i in range(3)], -1)
    for sg in (1, -1):                                                      # +: upper row, on the skull; -: lower, on the jaw
        w = {'head': 1.0} if sg > 0 else {'jawfit': 1.0}
        t = np.linspace(.10, .90, 25)
        p = f(t)
        i2 = norm((C - p) * A(1, 1, 0))
        I.tube(p + i2 * (.0110 + .008 * np.abs(2 * t - 1) ** 3)[:, None] + A(0, 0, sg * .0076), .0044, w, 'gum', .15, 7)
        for m in (1, -1):
            row = [(.045, .0034, .0074), (.135, .0034, .0076), (.235, .0044, .0165), (.350, .0040, .0082), (.460, .0044, .0092), (.570, .0044, .0086), (.670, .0038, .0062)] if sg > 0 else \
                  [(.040, .0030, .0062), (.115, .0030, .0062), (.195, .0040, .0135), (.300, .0036, .0070), (.400, .0040, .0076), (.510, .0042, .0074), (.610, .0036, .0056)]
            for a, wd, h in row:
                p = f(.5 + m * a / 2)
                o = norm((p - C) * A(1, 1, 0))
                root = p - o * ((.0100 if sg > 0 else .0114) + .008 * a ** 3) + A(0, 0, sg * .0068)
                fang = h > .012
                I.peg(root, root - A(0, 0, sg * (h + .003)) + o * (.0018 if fang else 0), o, wd, wd * (1.0 if fang else .80), w, .10 if fang else .30)
    I.tongue(A(*big((0, -.050, .784))), A(*big((0, -.138, .7835))), .0250, .0080, {'jawfit': 1.0})


TEETH = []
NOSE = tuple(sculpt.NOSE), tuple(1.25 * np.array(sculpt.NOSE_R))


def colours(B, q, skin):
    return dict(flesh=((150, 44, 60), (34, 6, 16)), gum=((206, 98, 112), (120, 40, 56)), tongue=((232, 120, 138), (176, 62, 84)), tooth=((252, 247, 234), (218, 200, 164)),
                lid=((58, 46, 62), (30, 23, 34)), lash=((20, 14, 22), (12, 8, 14)), lip=((58, 34, 40), (96, 34, 44)), white=((252, 248, 246),) * 2)
