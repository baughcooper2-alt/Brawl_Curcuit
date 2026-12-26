"""Finn's face (../kit/face.py): a whale shark's enormous smile with two rows of small, sharp, cute teeth, a big pink tongue that can
hang out, and round eyes with lids that shut all the way."""
import numpy as np

import sculpt
from anatomy import A, EYE, EYE_R, TONGUE, unit
from face import edge, norm, sack, smooth
from paint import GAZE as _G

NAME = 'Finn'
to = un = lambda p: np.asarray(p, float)
_M = np.asarray(sculpt.MOUTH, float)
LINE = np.concatenate([_M[:0:-1] * A(-1, 1, 1), _M])
SKIN = [(0, -.566, .55)]
SOFT = []
CUT = True
HINGE = (0, -.235, .480)
SLOPE, HANG, CHIN, FRONT = .55, .46, .110, -.20
CHIN_SOFT, GIVES = .95, ('belly', 'neck', 'chest', 'cheek.l', 'cheek.r')
OLD_LIDS = []
LIDS = dict(tilt=-.10, start=104, low_start=74, low_tilt=.04, yaw=32, r=1.055)
GAZE, IRIS = tuple(EYE + EYE_R * unit(A(*_G))), .76
BROW, BROW_FALL, BROW_K = [tuple(EYE + EYE_R * 1.06 * unit(A(np.sin(np.radians(a)) + .18, -.62, np.cos(np.radians(a))))) for a in (-68, -36, -4, 30, 60)], .60, .55   # (over the eye, inner end first)
CORNER, LIP, OPEN = .30, .085, .006
CLING = True
C = A(0, -.250, .480)
TEETH = []
NOSE = (0, -.9, .60), (.02, .02, .02)                                    # (none)


def inside(p, ln):
    u, z, off = ln.near(p)
    return (off < .03) & (u > .006) & (u < .994) & (np.abs(p[:, 2] - z) < .008)


def more(Q, E, R):
    """Somebody in his mouth: everything below his eyes blown up like a balloon round them (stuffed), and where they kick (left, right, front)."""
    c = A(0, -.330, .400)
    d = (Q - c) / A(.330, .330, .270)
    near = np.min([np.linalg.norm((Q - E * A(m, 1, 1)) / R, axis=1) for m in (1, -1)], 0)
    w = smooth(1.55, .80, np.linalg.norm(d, axis=1)) * smooth(1.02, 1.75, near) * smooth(.66, .54, Q[:, 2])
    out = {'stuffed': (Q - c) * A(.86, .62, .50) * w[:, None] + A(0, -.035, -.010) * w[:, None]}
    for n, p in (('kickL', (.262, -.420, .380)), ('kickR', (-.262, -.420, .380)), ('kickF', (0, -.560, .400))):
        g = np.exp(-(np.linalg.norm(Q - A(*p), axis=1) / .115) ** 2) * smooth(1.02, 1.6, near)
        out[n] = unit(A(*p) - c + A(0, 0, .02)) * .125 * g[:, None]
    return out


def pocket(B, q, skin, ln):
    pass


def shut(P, sd, zz, dz, u, front):
    return np.zeros((len(P), 3))


def mouth(I, ln, B, q):
    R, u = edge(B, q, ln)
    inn = norm((C - R) * A(1, 1, 0))
    sack(I, R, R, C, .000, .085, .016, inn, face=.3)                        # (a flat roof: his eyes are so big that they sit right on it)
    f = lambda t: np.stack([np.interp(t, u, R[:, i]) for i in range(3)], -1)
    for sg in (1, -1):
        w = {'head': 1.0} if sg > 0 else {'jawfit': 1.0}
        t = np.linspace(.07, .93, 41)
        p = f(t)
        i2 = norm((C - p) * A(1, 1, 0))
        I.tube(p + i2 * (.0250 + .012 * np.abs(2 * t - 1) ** 3)[:, None] + A(0, 0, sg * .0150), .0115, w, 'gum', .15, 8)
        # a full row above and below, small and sharp, the longest a little out from the middle
        for a, k in ((.055, .84), (.165, .92), (.275, 1.0), (.385, .94), (.495, .86), (.600, .76), (.700, .64), (.790, .52)) if sg > 0 else ((.075, .56), (.220, .64), (.365, .74), (.505, .70), (.635, .58), (.750, .46)):
            for m in (1, -1):
                p = f(.5 + m * a / 2)
                o = norm((p - C) * A(1, 1, 0))
                root = p - o * (.0215 + .010 * a ** 3) + A(0, 0, sg * .0110)
                I.peg(root, root - A(0, 0, sg * .044 * k) + o * .002, o, .0180 * k, .0090 * k, w, .16)
    t = np.linspace(0, 1, 9)[:, None]
    k = smooth(.25, .70, t)
    I.tongue(TONGUE[0] + A(0, .02, -.020), TONGUE[2] + A(0, .010, .020), .195, .062, {'tongue.0': 1 - k, 'tongue.1': k})


def colours(B, q, skin):
    return dict(flesh=((150, 36, 62), (40, 6, 24)), gum=((232, 120, 140), (150, 52, 78)), tongue=((248, 122, 158), (206, 70, 112)), tooth=((255, 254, 248), (226, 224, 226)),
                lid=((16, 66, 200), (6, 34, 132)), lash=((4, 18, 70), (3, 10, 44)), lip=((214, 190, 194), (160, 60, 84)), white=((252, 251, 248),) * 2)
