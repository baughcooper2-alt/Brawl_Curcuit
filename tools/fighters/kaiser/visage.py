"""Kaiser's face (../kit/face.py): a shepherd's long mouth, parted along his scowl, with a dog's teeth."""
import numpy as np

import sculpt
from anatomy import A, EYE
from face import edge, norm, sack, smooth

NAME = 'Kaiser'
to = un = lambda p: np.asarray(p, float)
_M = [np.array(p, float) for p in sculpt.MOUTH]
LINE = [p * A(-1, 1, 1) for p in _M[:0:-1]] + _M
SKIN = [(0, -.10, .70), (0.03, -.17, .73)]
SOFT = [(.044, -.125, .857), (-.044, -.125, .857)]                       # brows
CUT = True
HINGE = (0, -.040, .765)
SLOPE, HANG, CHIN, FRONT = .55, .34, .700, -.03
EYE_R = .0275
OLD_LIDS = [((EYE[0], EYE[1] - .022, EYE[2] + .021), 'lidu')]
LIDS = dict(tilt=.40, start=26, low_start=52, low_tilt=.10)
GAZE, IRIS = (.0366, -.109, .8215), .50
BROW, BROW_FALL, BROW_K = [(.012, -.124, .838), (.026, -.1235, .846), (.044, -.119, .857), (.062, -.106, .866), (.078, -.086, .868)], .62, 1.0
CORNER, LIP, OPEN = .42, .115, .002
C = A(0, -.052, .760)


def inside(p, ln):
    u, z, off = ln.near(p)
    return (off < .014) & (u > .012) & (u < .988) & (np.abs(p[:, 2] - z) < .003)


def pocket(B, q, skin, ln):
    pass


def shut(P, sd, zz, dz, u, front):
    return np.zeros((len(P), 3))


def mouth(I, ln, B, q):
    R, u = edge(B, q, ln)
    inn = norm((C - R) * A(1, 1, 0))
    sack(I, R, R, C, .026, .016, .0068, inn)
    f = lambda t: np.stack([np.interp(t, u, R[:, i]) for i in range(3)], -1)
    tuck = lambda p, a, sg: np.multiply.outer(np.sign(p[..., 0]) * -(.005 if sg > 0 else .013) * smooth(.30, .62, a), A(1, 0, 0))   # his jaw is slimmer toward its back
    for sg in (1, -1):                                                    # +: upper row, on the skull; -: lower, on the jaw
        w = {'head': 1.0} if sg > 0 else {'jawfit': 1.0}
        t = np.linspace(.12, .88, 25)
        p = f(t)
        i2 = norm((C - p) * A(1, 1, 0))
        I.tube(p + i2 * (.0098 + .010 * np.abs(2 * t - 1) ** 3)[:, None] + A(0, 0, sg * .0068) + tuck(p, np.abs(2 * t - 1), sg), .0040, w, 'gum', .15, 7)
        for m in (1, -1):
            # how far from the middle of his lip (0) to its corner (1), half width, height
            row = [(.035, .0024, .0066), (.105, .0024, .0066), (.175, .0025, .0072), (.265, .0040, .0170), (.40, .0036, .0075), (.50, .0042, .0085), (.61, .0044, .0084), (.71, .0038, .0060)] if sg > 0 else \
                  [(.030, .0021, .0056), (.090, .0021, .0056), (.205, .0036, .0145), (.335, .0032, .0066), (.44, .0038, .0072), (.55, .0042, .0070), (.65, .0036, .0054)]
            for a, wd, h in row:
                p = f(.5 + m * a / 2)
                o = norm((p - C) * A(1, 1, 0))
                root = p - o * ((.0088 if sg > 0 else .0100) + .010 * a ** 3) + A(0, 0, sg * .0060) + tuck(p, a, sg)
                big = h > .012
                I.peg(root, root - A(0, 0, sg * (h + .003)) + o * (.0018 if big else 0), o, wd, wd * (1.05 if big else .80), w, .10 if big else .28)
    I.tongue(A(0, -.066, .741), A(0, -.196, .7405), .0215, .0068, {'jawfit': 1.0})


TEETH = []
NOSE = sculpt.NOSE, tuple(1.25 * np.array(sculpt.NOSE_R))


def colours(B, q, skin):
    return dict(flesh=((150, 44, 52), (34, 6, 12)), gum=((206, 98, 104), (120, 40, 50)), tongue=((232, 120, 128), (176, 62, 76)), tooth=((250, 244, 228), (214, 192, 150)),
                lid=((158, 104, 62), (104, 64, 38)), lash=((34, 22, 18), (20, 12, 10)), lip=((44, 28, 26), (92, 32, 36)), white=((250, 247, 242),) * 2)
