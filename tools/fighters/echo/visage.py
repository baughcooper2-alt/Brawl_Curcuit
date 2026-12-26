"""Echo's face (../kit/face.py): a wide bat's mouth parted along his smirk, small sharp teeth and two fangs (one always showing)."""
import numpy as np

import sculpt
from anatomy import A
from face import edge, norm, sack

NAME = 'Echo'
to, un = sculpt.hs, sculpt.un
_x = np.linspace(-.146, .146, 31)
_z = np.interp(_x, *sculpt.SMILE.T)


def skin_y(x, z):
    lo, hi = np.full(x.shape, -.60), np.full(x.shape, -.15)
    for _ in range(26):
        m = (lo + hi) / 2
        out = sculpt.muzzle(np.stack([x, m, z], -1).astype(np.float32)) > 0
        lo, hi = np.where(out, m, lo), np.where(out, hi, m)
    return hi


LINE = np.stack([_x, skin_y(_x, _z), _z], 1)
SKIN = [(0, -.36, 1.12)]
SOFT = [(0, -.45, 1.226), (.24, -.16, 1.18), (-.24, -.16, 1.18)]            # nose, the fur of his cheeks
CUT = True
HINGE = (0, -.170, 1.185)
SLOPE, HANG, CHIN, FRONT = .35, .75, 1.030, -.02
EYE, EYE_R = sculpt.EYE, sculpt.EYE_R
LIDS = dict(tilt=.36, start=40, low_start=48, low_tilt=.22)
GAZE, IRIS = (.0960, -.340, 1.270), .62
BROW, BROW_FALL, BROW_K = [(.024, -.354, 1.276), (.062, -.366, 1.306), (.124, -.358, 1.352), (.186, -.316, 1.392), (.244, -.240, 1.406)], .78, .95
CORNER, LIP, OPEN = .36, .130, .003
C = A(0, -.185, 1.165)
TEETH = []
NOSE = (0, -.420, 1.232), (.050, .060, .036)


def inside(p, ln):
    u, z, off = ln.near(p)
    return (off < .035) & (u > .012) & (u < .988) & (np.abs(p[:, 2] - z) < .006)


def pocket(B, q, skin, ln):
    pass


def shut(P, sd, zz, dz, u, front):
    return np.zeros((len(P), 3))


def mouth(I, ln, B, q):
    R, u = edge(B, q, ln)
    inn = norm((C - R) * A(1, 1, 0))
    sack(I, R, R, C, .042, .046, .016, inn)
    f = lambda t: np.stack([np.interp(t, u, R[:, i]) for i in range(3)], -1)
    for sg in (1, -1):
        w = {'head': 1.0} if sg > 0 else {'jawfit': 1.0}
        t = np.linspace(.12, .88, 25)
        p = f(t)
        i2 = norm((C - p) * A(1, 1, 0))
        I.tube(p + i2 * (.030 + .020 * np.abs(2 * t - 1) ** 3)[:, None] + A(0, 0, sg * .014), .0090, w, 'gum', .15, 7)
        for m in (1, -1):
            row = [(.05, .0068, .013), (.16, .0068, .013), (.27, .0070, .014), (.40, .0100, .036), (.52, .0070, .014), (.63, .0070, .013), (.74, .0065, .011)] if sg > 0 else \
                  [(.05, .0060, .011), (.15, .0060, .011), (.25, .0062, .012), (.335, .0084, .024), (.46, .0066, .012), (.57, .0066, .011), (.68, .0060, .010)]
            for a, wd, h in row:
                if sg > 0 and h > .03 and m < 0:                            # (that side has its own fang, outside)
                    continue
                p = f(.5 + m * a / 2)
                o = norm((p - C) * A(1, 1, 0))
                root = p - o * ((.0285 if sg > 0 else .0300) + .020 * a ** 3) + A(0, 0, sg * .013)
                I.peg(root, root - A(0, 0, sg * (h + .006)), o, wd, wd * .8, w, .10)
    I.tongue(A(0, -.235, 1.118), A(0, -.366, 1.124), .064, .015, {'jawfit': 1.0})


def colours(B, q, skin):
    return dict(flesh=((132, 38, 66), (36, 6, 22)), gum=((196, 88, 112), (110, 36, 58)), tongue=((226, 104, 136), (160, 50, 84)), tooth=((250, 244, 232), (216, 196, 170)),
                lid=((96, 74, 116), (58, 42, 76)), lash=((26, 12, 26), (16, 8, 16)), lip=((44, 20, 34), (92, 30, 50)), white=((250, 246, 242),) * 2)
