"""Kroakus's face (../kit/face.py): a frog's mouth from cheek to cheek, parted along his smile; tiny teeth above, none below, and a
broad tongue."""
import numpy as np

import sculpt
from anatomy import A, EYE, EYE_R, unit
from face import edge, norm, sack, smooth

NAME = 'Kroakus'
to = un = lambda p: np.asarray(p, float)
_M = sculpt.MOUTH + A(0, .0036, 0)                                         # (the bottom of the sculpted crease)
LINE = np.concatenate([_M[:0:-1] * A(-1, 1, 1), _M])
SKIN = [(0, -.166, .855)]
SOFT = []
CUT = True
HINGE = (0, -.006, .858)
SLOPE, HANG, CHIN, FRONT = .55, .30, .778, .02
OLD_LIDS = []
LIDS = dict(tilt=.42, start=36, low_start=50, low_tilt=.10)
GAZE, IRIS = tuple(EYE + EYE_R * unit(A(.02, -1, -.10))), .55
BROW, BROW_FALL, BROW_K = [(.016, -.140, .898), (.038, -.142, .906), (.060, -.136, .913), (.084, -.122, .917), (.106, -.100, .919)], .62, .62
CORNER, LIP, OPEN = .30, .085, .004
C = A(0, -.040, .838)
TEETH = []
NOSE = (0, -.163, .862), (.036, .034, .015)


def inside(p, ln):
    u, z, off = ln.near(p)
    return (off < .016) & (u > .010) & (u < .990) & (np.abs(p[:, 2] - z) < .004)


def pocket(B, q, skin, ln):
    pass


def shut(P, sd, zz, dz, u, front):
    return np.zeros((len(P), 3))


def mouth(I, ln, B, q):
    R, u = edge(B, q, ln)
    inn = norm((C - R) * A(1, 1, 0))
    sack(I, R, R, C, .020, .022, .0075, inn)
    f = lambda t: np.stack([np.interp(t, u, R[:, i]) for i in range(3)], -1)
    for sg in (1, -1):                                                    # gums: a ridge above and below
        t = np.linspace(.10, .90, 25)
        p = f(t)
        i2 = norm((C - p) * A(1, 1, 0))
        I.tube(p + i2 * (.0125 + .010 * np.abs(2 * t - 1) ** 3)[:, None] + A(0, 0, sg * .0070), .0050, {'head': 1.0} if sg > 0 else {'jawfit': 1.0}, 'gum', .15, 6)
    for m in (1, -1):
        for a in np.arange(.062, .74, .125):                              # a frog's teeth: a small even row, upper jaw only
            p = f(.5 + m * a / 2)
            o = norm((p - C) * A(1, 1, 0))
            root = p - o * (.0118 + .010 * a ** 3) + A(0, 0, .0065)
            I.peg(root, root - A(0, 0, .0100), o, .0066, .0040, {'head': 1.0}, .42)
    I.tongue(A(0, -.055, .817), A(0, -.146, .8215), .046, .0095, {'jawfit': 1.0})


def colours(B, q, skin):
    return dict(flesh=((156, 46, 50), (40, 8, 14)), gum=((214, 112, 100), (126, 44, 48)), tongue=((240, 126, 122), (184, 64, 72)), tooth=((250, 244, 226), (214, 196, 156)),
                lid=((162, 190, 34), (110, 140, 18)), lash=((62, 72, 12), (36, 40, 8)), lip=((120, 66, 26), (120, 40, 34)), white=((252, 248, 238),) * 2)
