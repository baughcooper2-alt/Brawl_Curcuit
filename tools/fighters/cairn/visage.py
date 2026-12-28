"""Cairn's face (../kit/face.py): a tortoise's hooked beak, horn over horn, with no teeth: a dark throat, a hard ridge below and a thick
tongue. The beak itself is horn and hardly bends; his brows, lids and the corners of his mouth do the talking."""
import numpy as np

import sculpt
from anatomy import A, EYE, EYE_R, unit
from face import edge, norm, sack, smooth

NAME = 'Cairn'
to = un = lambda p: np.asarray(p, float)
_x, _z = sculpt.LIPS[:, 0], sculpt.LIPS[:, 2]
_y = np.where(_x < .056, np.interp(_x, [0, .012, .016, .020, .024, .030, .042, .050, .056], [-.5122, -.5135, -.5150, -.5168, -.5190, -.5215, -.5220, -.5165, -.5125]), sculpt.LIPS[:, 1] + .003)
_M = np.stack([_x, _y, _z], 1)                                             # (in the crease where jaw meets beak, behind the hook ...)
DUCK = 2.0                                                                 # (... and the cut drops in front of it, so the hook stays whole)
LINE = np.concatenate([_M[:0:-1] * A(-1, 1, 1), _M])
SKIN = [(0, -.30, .905)]
SOFT = []
CUT = True
HINGE = (0, -.325, .748)
SLOPE, HANG, CHIN, FRONT = .55, .34, .650, -.30
OLD_LIDS = []
LIDS = dict(tilt=-.30, start=50, low_start=32, low_tilt=.06, yaw=36)
GAZE, IRIS = tuple(EYE + EYE_R * unit(A(.31, -1, -.075))), .46
BROW, BROW_FALL, BROW_K = [(.040, -.508, .826), (.055, -.508, .831), (.072, -.500, .842), (.091, -.474, .853), (.110, -.440, .856)], .66, .50   # (inner end first)
CORNER, LIP, OPEN = .34, .095, .004
C = A(0, -.400, .728)
TEETH = []
STRINGS = True
NOSE = (0, -.500, .778), (.074, .080, .044)                                # the horn of the beak keeps its shape


def inside(p, ln):
    u, z, off = ln.near(p)
    return (off < .034) & (u > .006) & (u < .994)


def pocket(B, q, skin, ln):
    pass


def shut(P, sd, zz, dz, u, front):
    return np.zeros((len(P), 3))


def mouth(I, ln, B, q):
    R, u = edge(B, q, ln)
    inn = norm((C - R) * A(1, 1, 0))
    sack(I, R, R, C, .014, .034, .0100, inn)
    f = lambda t: np.stack([np.interp(t, u, R[:, i]) for i in range(3)], -1)
    t = np.linspace(.16, .84, 25)                                          # the ridge inside the lower beak
    p = f(t)
    i2 = norm((C - p) * A(1, 1, 0))
    I.tube(p + i2 * (.0260 + .012 * np.abs(2 * t - 1) ** 3)[:, None] + A(0, 0, -.0150), .0052, {'jawfit': 1.0}, 'gum', .35, 6)
    I.tongue(A(0, -.395, .706), A(0, -.492, .7105), .044, .0140, {'jawfit': 1.0})


def colours(B, q, skin):
    return dict(flesh=((120, 46, 58), (30, 8, 16)), gum=((112, 66, 66), (66, 34, 42)), tongue=((206, 112, 118), (138, 56, 72)), tooth=((226, 216, 190), (186, 170, 140)),
                lid=((112, 121, 129), (68, 75, 86)), lash=((40, 36, 46), (26, 22, 30)), lip=((128, 112, 96), (84, 60, 58)), white=((226, 220, 210),) * 2)
