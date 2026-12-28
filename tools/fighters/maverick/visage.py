"""Maverick's face (../kit/face.py). His beak, its lining, the tongue and the jaw are sculpted already, so nothing is cut: the tool gives him lids,
eyes that turn, and the shapes for brows and the corners of his smile."""
import numpy as np

import sculpt
from anatomy import A, EYE, EYE_R, HINGE as H, unit

NAME = 'Maverick'
to = un = lambda p: np.asarray(p, float)
_y = np.linspace(.0060, -.3050, 40)
_M = sculpt.lips(_y)
LINE = np.concatenate([_M * A(-1, 1, 1), _M[::-1]])
HALF = .150
SKIN = [(0, -.110, .860)]                                # his head; the beak only bends at the corners of the smile, the bag keeps the weights rig.py gave it
SOFT = [(0, -.200, .7915)]
CUT = False
HINGE = tuple(H)
SLOPE, HANG, CHIN, CHIN_SOFT, FRONT = .55, .40, .95, .05, .06
OLD_LIDS = []
LIDS = dict(tilt=-.34, start=46, low_start=40, low_tilt=-.08, yaw=20)
GAZE, IRIS = tuple(EYE + EYE_R * sculpt.GAZE), .30
BROW, BROW_FALL, BROW_K = [(.0265, -.116, .8215), (.0410, -.116, .8285), (.0600, -.108, .8370), (.0800, -.098, .8465), (.1120, -.072, .8520)], .62, .30
CORNER, LIP, OPEN = .22, .050, .004
C = A(0, -.040, .760)
TEETH = []
NOSE = (0, -.200, .780), (.115, .190, .100)              # (all of the beak but its corners; the game must not `narrow` him: pinch ~0)


def inside(p, ln):
    return np.zeros(len(p), bool)


def pocket(B, q, skin, ln):
    pass


def shut(P, sd, zz, dz, u, front):
    return np.zeros((len(P), 3))


def mouth(I, ln, B, q):
    pass


def colours(B, q, skin):
    return dict(flesh=((150, 40, 46), (46, 8, 16)), gum=((190, 84, 80), (110, 36, 42)), tongue=((232, 104, 96), (176, 56, 62)), tooth=((250, 244, 226), (214, 196, 156)),
                lid=((190, 166, 182), (138, 114, 136)), lash=((54, 40, 46), (34, 26, 32)), lip=((222, 116, 20), (150, 62, 20)), white=((252, 248, 240),) * 2)
