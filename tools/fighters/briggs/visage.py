"""Briggs's face (../kit/face.py): a mole's long muzzle, parted along his crooked smirk; two broad digger's teeth in front, small blunt
ones behind, and lids that sit heavy over small eyes."""
import numpy as np

import sculpt
from anatomy import A, EYE, EYE_R, unit
from face import edge, norm, sack, smooth

NAME = 'Briggs'
to = un = lambda p: np.asarray(p, float)
_M = np.asarray(sculpt.MOUTH, float)
LINE = np.concatenate([_M[:0:-1] * A(-1, 1, 1), _M])
SKIN = [(0, -.200, .722)]
SOFT = []
CUT = True
HINGE = (0, -.030, .758)
SLOPE, HANG, CHIN, FRONT = .55, .32, .700, -.03
OLD_LIDS = []
LIDS = dict(tilt=.34, start=30, low_start=54, low_tilt=.08)
GAZE, IRIS = tuple(EYE + EYE_R * unit(A(.10, -1, -.02))), .52
BROW, BROW_FALL, BROW_K = [tuple(p) for p, _ in sculpt.BROWS], .62, .8
CORNER, LIP, OPEN = .36, .100, .003
C = A(0, -.070, .742)
TEETH = []
NOSE = (0, -.236, .786), (.034, .034, .028)


def inside(p, ln):
    u, z, off = ln.near(p)
    return (off < .016) & (u > .012) & (u < .988) & (np.abs(p[:, 2] - z) < .004)


def pocket(B, q, skin, ln):
    pass


def shut(P, sd, zz, dz, u, front):
    return np.zeros((len(P), 3))


def mouth(I, ln, B, q):
    R, u = edge(B, q, ln)
    inn = norm((C - R) * A(1, 1, 0))
    sack(I, R, R, C, .026, .018, .0075, inn)
    f = lambda t: np.stack([np.interp(t, u, R[:, i]) for i in range(3)], -1)
    for sg in (1, -1):
        w = {'head': 1.0} if sg > 0 else {'jawfit': 1.0}
        t = np.linspace(.12, .88, 25)
        p = f(t)
        i2 = norm((C - p) * A(1, 1, 0))
        I.tube(p + i2 * (.0118 + .010 * np.abs(2 * t - 1) ** 3)[:, None] + A(0, 0, sg * .0070), .0048, w, 'gum', .15, 7)
        for m in (1, -1):
            # how far from the middle of his lip (0) to its corner (1), half width, height
            row = [(.070, .0098, .0142), (.205, .0056, .0095), (.315, .0054, .0092), (.425, .0052, .0088), (.53, .0050, .0082), (.63, .0044, .0070)] if sg > 0 else \
                  [(.165, .0056, .0078), (.275, .0054, .0082), (.385, .0052, .0078), (.49, .0048, .0072), (.59, .0044, .0064)]
            for a, wd, h in row:
                p = f(.5 + m * a / 2)
                o = norm((p - C) * A(1, 1, 0))
                root = p - o * ((.0104 + .0026 * (a < .1) if sg > 0 else .0142 + .0030 * (a < .1)) + .010 * a ** 3) + A(0, 0, sg * .0062)
                I.peg(root, root - A(0, 0, sg * (h + .003)), o, wd, wd * .62, w, .70)
    I.tongue(A(0, -.080, .724), A(0, -.178, .7300), .028, .0070, {'jawfit': 1.0})


def colours(B, q, skin):
    return dict(flesh=((150, 44, 50), (34, 7, 12)), gum=((204, 98, 100), (118, 40, 48)), tongue=((228, 112, 116), (172, 60, 70)), tooth=((250, 240, 210), (212, 188, 138)),
                lid=((74, 66, 74), (44, 39, 46)), lash=((24, 21, 25), (13, 11, 14)), lip=((92, 58, 52), (92, 32, 36)), white=((250, 246, 238),) * 2)
