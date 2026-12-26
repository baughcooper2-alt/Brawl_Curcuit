"""Darwin's face (../kit/face.py): his grin is already open, so its back wall goes deeper, his teeth part, and the jaw drops."""
import numpy as np

import sculpt
from anatomy import A
from face import grin_teeth, norm, smooth

NAME = 'Darwin'
to = un = lambda p: np.asarray(p, float)
_x = np.linspace(-.0835, .0835, 25)
UP, LOW = (lambda x: sculpt.curve(sculpt.UP, x)), (lambda x: sculpt.curve(sculpt.LOW, x))


def skin_y(x, z, depth=0.0, f=None):
    """How far forward his muzzle's skin stands at (x, z), this deep under it."""
    f = f or sculpt.muzzle
    x, z = np.broadcast_arrays(np.asarray(x, float), np.asarray(z, float))
    lo, hi = np.full(x.shape, -.45), np.full(x.shape, -.02)
    for _ in range(26):
        m = (lo + hi) / 2
        out = f(np.stack([x, m, z], -1).reshape(-1, 3).astype(np.float32)).reshape(x.shape) + depth > 0
        lo, hi = np.where(out, m, lo), np.where(out, hi, m)
    return hi


_mid = .5 * (UP(_x) + LOW(_x))
LINE = np.stack([_x, skin_y(_x, _mid), _mid], 1)
SKIN = [(0, -.19, .60)]
SOFT = [(.057, -.162, .680), (-.057, -.162, .680), (.13, -.06, .60)]      # brows, the fur round his face
CUT = False
HINGE = (0, -.045, .598)
SLOPE, HANG, CHIN, FRONT = .50, .42, .470, .0
EYE, EYE_R = sculpt.EYE, sculpt.EYE_R
LIDS = dict(tilt=.30, start=44, low_start=50, low_tilt=.10)
GAZE, IRIS = (.0350, -.134, .6475), .47
BROW, BROW_FALL, BROW_K = [(.0115, -.169, .656), (.032, -.165, .666), (.057, -.150, .680), (.080, -.122, .6865), (.094, -.100, .680)], .75, .95
CORNER, LIP, OPEN = .36, .150, .012
POCKET, DEEP = -.0095, .045
TEETH = [(0, -.180, .575)]
NOSE = (0, -.176, .630), (.040, .034, .020)


def pocket(B, q, skin, ln):
    d = sculpt.muzzle(q.astype(np.float32))
    k = smooth(POCKET, POCKET - .006, d) * (sculpt.mouth(q) < .004) * (q[:, 1] < -.03) * skin
    x = k[:, None] * A(0, DEEP, 0) * (1 - .5 * np.abs(q[:, :1] / .084) ** 2)
    B.p = to(q + x)


def split(x):
    return .5 * (UP(x) + LOW(x)) - .0040


def mouth(I, ln, B, q):
    I.tongue(A(0, -.092, .558), A(0, -.158, .5635), .040, .0100, {'jawfit': 1.0})


def teeth(B, part, I, un, to):
    grin_teeth(B, part, I, un, to, split, un(B.p))


def shut(P, sd, zz, dz, u, front):
    return shut_grin(P, sd, UP, LOW, front, .030)


def shut_grin(P, sd, UP, LOW, front, fall):
    x = np.clip(P[:, 0], -.0835, .0835)
    a, b = UP(x), LOW(x)
    m = b + .45 * (a - b)
    up = np.where(sd > 0, (m + .0006 - a) * np.exp(-np.maximum(0, P[:, 2] - a) / fall), 0)
    lo = np.where(sd < 0, (m - .0006 - b) * np.exp(-np.maximum(0, b - P[:, 2]) / fall), 0)
    k = front * smooth(.098, .080, np.abs(P[:, 0]))
    return np.stack([0 * x, -.12 * np.abs(up + lo) * k, (up + lo) * k], 1)


def colours(B, q, skin):
    return dict(flesh=((140, 40, 46), (34, 6, 12)), gum=((206, 98, 104), (120, 40, 50)), tongue=((228, 112, 120), (168, 56, 70)), tooth=((250, 247, 238), (206, 190, 176)),
                lid=((196, 134, 88), (138, 84, 54)), lash=((44, 20, 18), (24, 12, 10)), lip=((52, 20, 20), (92, 32, 36)), white=((250, 247, 242),) * 2)
