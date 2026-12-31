"""Morana's face (../kit/face.py). A wasp's: hard, no lips. Her mouth is the small plate under the clypeus, sculpted already and hung on the jaw, so
nothing is cut: the tool gives her lids, eyes that turn, and the shapes for her brows. The game's 'mouth' opens the plate; her mandibles are the rig's."""
import numpy as np

import sculpt
from anatomy import A, EYE, EYE_R, HINGE as H, unit

NAME = 'Morana'
to = un = lambda p: np.asarray(p, float)
_u = np.linspace(-1, 1, 41)
LINE = np.stack([_u * .030, -.094 + .030 * _u ** 2, .8370 - .003 * _u ** 2], 1)
HALF = .040
SKIN = [(0, -.080, .930)]                                # her head
SOFT = []                                                # (nothing of it bends: the plate is on the jaw by rig.py)
CUT = False
HINGE = tuple(H)
SLOPE, HANG, CHIN, CHIN_SOFT, FRONT = .55, .40, .820, .010, -.02
OLD_LIDS = []
LIDS = dict(tilt=-.24, start=26, low_start=24, low_tilt=-.04, yaw=42, r=1.018)
GAZE, IRIS = tuple(EYE + EYE_R * sculpt.GAZE), .25
BROW, BROW_FALL, BROW_K = [(.0234, -.0862, .9045), (.0340, -.0835, .9112), (.0448, -.0775, .9177), (.0580, -.0680, .9255), (.0679, -.0560, .9284), (.0770, -.0400, .9255), (.0825, -.0280, .9160)], .34, .22
CORNER, LIP, OPEN = .30, .010, .004
C = A(0, -.030, .800)
TEETH = []
NOSE = (0, -.080, .850), (.040, .050, .030)              # (the clypeus keeps its shape)


def inside(p, ln):
    return np.zeros(len(p), bool)


def pocket(B, q, skin, ln):
    pass


def shut(P, sd, zz, dz, u, front):
    return np.zeros((len(P), 3))


def mouth(I, ln, B, q):
    pass


def colours(B, q, skin):
    return dict(flesh=((92, 40, 40), (30, 10, 12)), gum=((150, 70, 60), (80, 30, 30)), tongue=((190, 90, 80), (120, 44, 46)), tooth=((240, 226, 196), (200, 176, 130)),
                lid=((158, 94, 28), (92, 44, 14)), lash=((32, 20, 18), (18, 10, 10)), lip=((150, 96, 40), (90, 50, 20)), white=((250, 246, 238),) * 2)
