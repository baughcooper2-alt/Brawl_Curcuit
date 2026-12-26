"""Grudge's face (../kit/face.py): a badger's mouth parted from her shut left corner, round the front, into the snarl on her right."""
import numpy as np

import sculpt
from anatomy import A, EYE, off_head, on_head
from face import edge, norm, sack, smooth

NAME = 'Grudge'
to, un = on_head, off_head
_L = sculpt.lay(sculpt.path(sculpt.MOUTH_L, 18))[0]
_R = sculpt.lay(sculpt.path(sculpt.MOUTH_R, 10))[0]
_u = np.linspace(-.058, .038, 16)
_su, _sl = (sculpt.path([(a, b, 0) for a, b in q], 60) for q in (sculpt.SN_UP, sculpt.SN_LO))
_up, _lo = (lambda u: np.interp(u, _su[:, 0], _su[:, 1])), (lambda u: np.interp(u, _sl[:, 0], _sl[:, 1]))
_S = sculpt.cheek(_u, .42 * _up(_u) + .58 * _lo(_u))[0]                       # the middle of her snarl, front to back
LINE = np.concatenate([_S[::-1], _R[::-1][1:], _L[1:]])
SNARL = float(np.linalg.norm(np.diff(_S[:, :2], axis=0), axis=1).sum())
SKIN = [(0, -.185, .705)]
SOFT = []
CUT = True
STRINGS = True
HINGE = (0, -.050, .755)
SLOPE, HANG, CHIN, FRONT = .55, .36, .675, -.02
EYE_R = .0370
OLD_LIDS = [((EYE[0], EYE[1] - .028, EYE[2] + .028), 'lidu'), ((EYE[0], EYE[1] - .029, EYE[2] - .027), 'lidd')]
LIDS = dict(tilt=.60, start=24, low_start=46, low_tilt=.12)
GAZE, IRIS = (.0470, -.1290, .8100), .48
BROW, BROW_FALL, BROW_K = sculpt.BROW, .70, .80
CORNER, LIP, OPEN = .34, .120, .003
C = A(0, -.062, .750)
TEETH = []
RIDE = [tuple(sculpt.cheek(a, b, .0060)[0][0]) for a, b in ((.0280, -.0020), (.0095, -.0145), (-.0090, -.0165), (-.0270, -.0180), (-.0430, -.0185))]
NOSE = (0, -.199, .777), (.034, .024, .020)


def inside(p, ln):
    u, z, off = ln.near(p)
    f = SNARL / ln.len[-1]
    return (off < .012) & (u > f - .02) & (u < .988) & (np.abs(p[:, 2] - z) < .004)


def _hole(q):
    """In the snarl's hollow, and how deep under the skin."""
    return sculpt.snarl(q), sculpt.skull().fn()(np.asarray(q, np.float32))


def pocket(B, q, skin, ln):
    e, d = _hole(q)
    back = skin & (e < .004) & (d < -.0185) & (q[:, 0] < -.01)                  # the hollow's back wall: gone, so her mouth is one
    s = np.where(B.side != 0, B.side, np.sign(q[:, 2] - ln.near(q)[1]))
    web = skin & (d < -.0040) & (e < .012) & (q[:, 0] < -.015) & (ln.near(q)[0] > .03)      # and what would stretch between her lips behind them
    B.drop(back[B.F].all(1) | (web[B.F].all(1) & (np.ptp(s[B.F], axis=1) > 0)))


def shut(P, sd, zz, dz, u, front):
    return np.zeros((len(P), 3))                                               # (her snarl's teeth stand too proud to shut over)


def mouth(I, ln, B, q):
    n0 = B.first_cut
    R, u = edge(B, q, ln)
    f0 = SNARL / ln.len[-1]
    # behind the snarl the mouth opens from inside the hollow's own walls
    su = np.linspace(.040, -.050, 16)
    Up, Lo = (sculpt.cheek(su, g(su) + s, .0165)[0] for g, s in ((_up, .003), (_lo, -.003)))
    keep = u > f0 + .01
    RU, RL = np.concatenate([Up, R[keep]]), np.concatenate([Lo, R[keep]])
    ins = norm((C - .5 * (RU + RL)) * A(1, 1, 0))
    sack(I, RU, RL, C, .022, .018, .0060, ins)
    f = lambda t: ln.at(t)
    for sg in (1, -1):
        w = {'head': 1.0} if sg > 0 else {'jawfit': 1.0}
        t = np.linspace(f0 + .03, .90, 22)
        p = f(t)
        i2 = norm((C - p) * A(1, 1, 0))
        I.tube(p + i2 * (.0215 + .006 * smooth(.6, 1, t))[:, None] + A(0, 0, sg * .0070), .0042, w, 'gum', .15, 7)
        row = [(.00, .0030, .0070), (.075, .0030, .0070), (.17, .0046, .0170), (.29, .0040, .0080), (.42, .0044, .0085), (.55, .0044, .0080), (.68, .0040, .0066)] if sg > 0 else \
              [(.04, .0028, .0062), (.115, .0040, .0140), (.23, .0036, .0070), (.35, .0040, .0074), (.48, .0040, .0070), (.62, .0038, .0060)]
        mid = float(ln.near(A((0, -.2, .74))[0:1])[0][0])
        for a, wd, h in row:
            for m in (1, -1):
                t = mid + m * a * (1 - mid) + (0 if a else 0)
                if t < f0 + .02 or (a == 0 and m < 0):
                    continue
                p = f(t)
                o = norm((p - C) * A(1, 1, 0))
                root = p - o * ((.0205 if sg > 0 else .0215) + .006 * a ** 3) + A(0, 0, sg * .0062)
                I.peg(root, root - A(0, 0, sg * (h + .003)), o, wd, wd * .85, w, .10 if h > .012 else .32)
    I.tongue(A(0, -.078, .727), A(.004, -.180, .7265), .026, .0075, {'jawfit': 1.0})


def colours(B, q, skin):
    return dict(flesh=((148, 40, 62), (36, 6, 18)), gum=((200, 84, 104), (112, 34, 52)), tongue=((236, 96, 140), (170, 48, 86)), tooth=((236, 226, 212), (190, 172, 150)),
                lid=((74, 46, 58), (44, 26, 36)), lash=((22, 12, 17), (14, 8, 12)), lip=((40, 22, 30), (92, 30, 46)), white=((250, 246, 242),) * 2)
