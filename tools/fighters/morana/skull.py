"""Morana's bare head, built to the outlines of handoff/wasp/morana-head-views.webp: a round ball at the back; over its front a face plate with full
cheeks, whose lower edge is her jaw, running down and forward to her pincers; a domed plate from between her eyes to her mouth; sunk sockets under sharp
brow ridges. Numbers in lists are the picture's own pixels (anatomy.at_px): how far off the front view's middle, how far down, how far along the side view."""
import functools

import numpy as np

from anatomy import *
from forms import curve
from organic import *
from sdf import *
from solid import Hard

UP = A(0, 0, 1)
abs_x = lambda p: np.stack([np.abs(p[:, 0]), p[:, 1], p[:, 2]], 1)
flat = lambda L: np.array([(wide(h), up_(v)) for h, v in L])                                  # the front view's pixels as (x, z)
gauss = lambda s, n: (lambda x: x / x.sum())(np.exp(-.5 * (np.arange(-n, n + 1) / s) ** 2))


class Round:
    """A solid told by three outlines seen from one middle: its side (front view), its front and its back (side view), top to bottom, eased one into another as ellipses do."""

    def __init__(self, c, side, front, back, n=2.0, nb=2.0, ease=2.0):
        self.c, self.n, self.nb = np.asarray(c, np.float32), n, nb
        self.a = np.radians(np.linspace(-90, 90, 361))
        self.r = []
        for L in ([(wide(h), up_(v)) for h, v in side], [(self.c[1] - deep(u), up_(v)) for u, v in front], [(deep(u) - self.c[1], up_(v)) for u, v in back]):
            L = np.array(L) - (0, self.c[2])
            a, r = np.arctan2(L[:, 1], np.maximum(L[:, 0], 0)), np.hypot(*L.T)
            o = np.argsort(a)
            r = np.interp(self.a, a[o], r[o])
            k = int(ease * 6)
            self.r.append(np.convolve(np.pad(r, k, 'reflect'), gauss(ease * 2, k), 'valid'))

    def __call__(self, p):
        q = p - self.c
        h = np.hypot(q[:, 0], q[:, 1]) + 1e-9
        a = np.arctan2(q[:, 2], h)
        s, f, b = (np.interp(a, self.a, r) for r in self.r)
        fwd = q[:, 1] < 0
        n = np.where(fwd, self.n, self.nb)
        r = ((np.abs(q[:, 0]) / h / s) ** n + (np.abs(q[:, 1]) / h / np.where(fwd, f, b)) ** n) ** (-1 / n)
        return np.hypot(h, q[:, 2]) - r


BALL_ = Round((0, deep(842), up_(316)),
              [(0, 220), (15, 221), (26, 223), (39, 227), (52, 233), (64, 241), (74, 251), (82, 263), (88, 277), (91, 292), (91, 306), (89, 320), (87, 335), (86, 345), (85, 354), (82, 363), (76, 371), (66, 378.5), (53, 384), (36, 387.5), (0, 389)],
              [(842, 220), (855, 222.5), (870, 227), (883, 233), (896, 241), (908, 251), (917, 263), (923, 277), (926.5, 292), (929.5, 308), (931, 322), (930, 336), (926, 348), (916, 360), (899, 371), (878, 381), (860, 387), (842, 389)],
              [(842, 220), (828, 220.7), (812, 223), (801, 227), (790, 233), (779, 241), (770, 251), (762, 263), (756, 277), (752.5, 292), (750.6, 308), (751, 322), (753, 335), (757, 347), (763, 358), (772, 367), (784, 376), (797, 383), (812, 387), (828, 388.6), (842, 389)])
PLATE = Round((0, deep(868), up_(352)),
              [(0, 276), (40, 279), (64, 286), (79, 297), (86, 310), (89, 325), (89.6, 338), (90, 345), (91.5, 352), (92.6, 360), (93, 368), (89.5, 376), (82.5, 384), (75, 392), (64, 398.5), (54, 402.5), (40, 404.5), (20, 405), (0, 405)],
              [(868, 276), (895, 279), (915, 286), (927, 296), (932, 308), (934.5, 322), (934.5, 336), (932.5, 353), (927.6, 363), (918.8, 375.6), (912, 386), (907.8, 396.6), (902.5, 407), (897, 411.5), (890, 412.5), (880, 409.5), (868, 405)],
              [(868, 276), (850, 292), (840, 308), (832, 325), (828, 340), (827, 352), (827, 362), (827.5, 370), (830, 377), (836, 385), (842.6, 392.6), (854, 399.8), (868, 405)], nb=2.5, ease=1.2)
# the plate over her mouth: its edge, and down its middle how far forward it stands and how far it falls away to that edge
NOSE = flat([(0, 346.8), (8, 347.2), (14, 349), (19.5, 352.5), (24, 357.5), (28, 363.5), (33, 371), (38, 378.5), (41.5, 383.5), (42, 386), (38, 388.5), (32.5, 392.3), (26, 398), (20, 402.3), (14.5, 404.3), (8, 403), (0, 401.2)])
NOSE = np.concatenate([NOSE, NOSE[-2:0:-1] * (-1, 1)])
_nv = np.array([(343, 933.5, 2, 6), (347, 934.5, 3, 9), (352, 936, 6, 19), (360, 938.3, 11, 26), (368, 939.8, 17, 31.5), (376, 940.2, 24, 36.5), (384, 939.5, 30, 41.5), (392, 937, 27, 36), (398, 933.5, 19, 27), (402, 929.5, 11, 20), (406, 925, 8, 15)], float)
_ns = curve(_nv, 60)
# the hole in it each pincer comes out of
ARCH = flat([(32, 392.8), (36.5, 388.9), (40, 387.3), (43.4, 386.7), (46.6, 387.6), (49.7, 390.6), (52.4, 395), (54, 401), (54.6, 408), (54.6, 428), (18.8, 428), (18.8, 404), (20.3, 402.5), (25.5, 397.5)])
# her eye sockets: along under the brow ridge, down past the outer corner, round under the eye, up the side of her nose
BROW_EDGE = [(24.2, 322.5), (28, 325.8), (33, 324.6), (39.6, 319), (45, 313.6), (50, 308.4), (59.6, 301), (67, 297.8), (75, 297.5), (83, 301), (91, 307.5)]
SOCKET = flat(BROW_EDGE + [(96, 316), (96, 330), (93, 343), (84, 352), (74, 359.5), (62, 364), (48, 365.5), (36, 363), (28.5, 357), (25.2, 347), (23.6, 336), (23, 329)])
CREASE = flat([(29.2, 352), (30, 345), (31.4, 339), (34.4, 331), (39.4, 322), (45.4, 316), (52.4, 312.5), (60.4, 311.2), (67.4, 311.7), (73.4, 314), (78.4, 318), (80.8, 321)])            # the fold of her upper lid
SEAM = np.array([(0, deep(u), up_(v)) for u, v in [(797, 318), (802.3, 327.5), (812.6, 339.9), (825, 351.2), (826, 358), (825.5, 365.7), (824, 376), (819.9, 386.4)]])                       # where the cheek ends and the ball shows
# her eye's opening: metres round the ball, and up from its middle
_round = lambda x: np.arcsin(np.clip((x - EYE[0]) / (EYE_R + .0015), -1, 1)) * EYE_R
SLIT = np.array([(_round(x), z - EYE[2]) for x, z in flat([(31.4, 355), (34.4, 349.3), (37.6, 344.2), (41, 339.7), (45.5, 335), (50.5, 331.3), (55.5, 329.2), (60.5, 328.3), (65.5, 328), (70.5, 328.4), (75.5, 330), (79, 332.8), (80.7, 336), (80.2, 340), (78, 344), (74.4, 348), (69.4, 351.5),
                                                                                  (63.4, 354.3), (56.4, 356.3), (48.4, 356.8), (40.4, 356), (35, 355.4)])])
LOOK = unit(A(.669, -.743, 0))
GAZE = (lambda x, z: unit(A(x, -np.sqrt(EYE_R ** 2 - x * x - z * z), z)))(wide(52.4) - EYE[0], up_(340) - EYE[2])
IRIS_R, PUPIL_R = .0131, .0067
# her upper lash: above and below, from the inner corner to the tip of its flick
LASH = np.array([(29.0, 358.2, 29.8, 358.4), (31, 350.5, 33, 352.5), (34.2, 343, 36.5, 346), (38.6, 336.3, 40.5, 340.3), (43.6, 331.3, 45.5, 335), (49.2, 327.3, 50.5, 331.4), (55, 324.4, 55.5, 329.4), (61, 322.2, 60.8, 328.5), (67, 321, 66, 328.2), (72.4, 321, 71, 328.6),
                 (77.2, 321.4, 75.8, 330.2), (81.5, 321.6, 79.9, 333.4), (85.2, 321.4, 83.3, 335), (89, 320.6, 87.6, 331), (92.6, 319.3, 92, 325.5), (97, 317.5, 97, 317.9)])


def _blend(a, b, k):
    h = np.maximum(k - np.abs(a - b), 0) / k
    return np.minimum(a, b) - h * h * k * .25


def nose(p):
    x, y, z = np.abs(p[:, 0]), p[:, 1], p[:, 2]
    v = CROWN + (1 - z) / PX
    u, fall, w = (np.interp(v, _ns[:, 0], _ns[:, i]) for i in (1, 2, 3))
    y0 = deep(u) + fall * PX * np.minimum(x / (w * PX), 1.3) ** 1.9
    return smax(smax((y0 - y) * .86, outline(p[:, 0], z, NOSE), .0030), y + .030, .002)


def shells(p):
    """The ball and the face plate over it: a sharp step at her cheek, none on her temple."""
    return _blend(BALL_(p), PLATE(p), .0014 + .014 * smooth(.880, .908, p[:, 2]))


def skull(p):
    return smin(shells(p), nose(p), .0018)


def slit(p):
    """Metres from the edge of her eyes' openings, negative in them."""
    q = abs_x(p) - EYE
    return outline(np.arctan2(q[:, 0], -q[:, 1]) * EYE_R, q[:, 2], SLIT)


_ball = lambda p: np.linalg.norm(abs_x(p) - EYE, axis=1) - EYE_R
LID = .0038


def _sunk(p):
    """The face with its sockets pressed in, down to her eyeballs, and the ridges over them raised."""
    x, z = np.abs(p[:, 0]), p[:, 2]
    d, k = shells(p), outline(x, z, SOCKET)
    front_ = smooth(-.010, -.030, p[:, 1])
    side = smooth(.060, .082, x)
    soft = np.interp(z, [.880, .902], [.0125, .0030]) * (1 - side) + .0100 * side
    floor = np.maximum(d, np.minimum(_ball(p) - .0032, d + .0135))                                  # (never above the face, never deeper than the ball)
    d = d + (floor - d) * smooth(.0004, -1, k / soft) * front_
    d = d - .0026 * bump(k - .0050, .0062) * smooth(.898, .908, z) * smooth(.006, -.022, p[:, 1]) * smooth(.090, .074, x)
    return smin(d, nose(p), .0018)


def head():
    f = Field((-.100, -.106, .798), (.100, .094, 1.010), .0016, far=.020)
    whole(f, _sunk)
    f._op(S(lambda p: smax(_ball(p) - LID, p[:, 1] + .012, .004), f), lambda a, b: smin(a, b, .0034))                                # the lids over the ball
    f._op(S(lambda p: smax(outline(np.abs(p[:, 0]), p[:, 2], ARCH), p[:, 1] - deep(886), .003), f), lambda a, b: smax(a, -b, .0020), 0)           # her pincers' holes
    f._op(S(lambda p: smax(slit(p), p[:, 1] + .018, .001), f), lambda a, b: smax(a, -b, .0012), 0)
    f._op(S(lambda p: _ball(p) - .0005, f), lambda a, b: np.maximum(a, -b), 0)
    side = curve(SEAM, 26)
    for sx, m in SIDES:
        P = side.copy()
        P = shoot(shells, P, np.tile(A(1, 0, 0), (len(P), 1)), .12) * m
        r = .0026 * np.interp(np.linspace(0, 1, 26), [0, .25, 1], [.10, 1, 1]) * 1.25
        for i in range(25):
            f.cut(cone(P[i], P[i + 1], r[i], r[i + 1]), .0024)
        (c,), (d,) = project(shells, (ANTENNA[0] * m)[None], 0, 12)
        f.add(ell(c, (.0135, .0135, .0040), frame(d)), .006)                                         # where her antennae grow
    return f


def labrum():
    """The block under that plate, two lobes to its lower edge."""
    f = Field((-.027, -.098, .796), (.027, -.040, .850), .0011, far=.012)

    def g(p):
        x, y, z = np.abs(p[:, 0]), p[:, 1], p[:, 2]
        d = ((x / .0194) ** 2.9 + (np.abs(z - .8226) / .0196) ** 2.9) ** (1 / 2.9) - 1
        return smax(d * .0140, smax(-.0893 + .0060 * (x / .0188) ** 2.2 + .0030 * smooth(.816, .803, z) - y, y + .046, .002), .0055)
    whole(f, g)
    f.cut(cone((0, -.120, .8028), (0, -.040, .8028), .0060, .0060), .0022)
    return f


def maw():
    """Dark, behind it and round the roots of her pincers."""
    f = Field((-.058, -.086, .800), (.058, -.010, .852), .0018, far=.012)
    f.add(ell((0, -.0480, .8230), (.0490, .0300, .0150)), 0)
    return f


def eyes():
    h = Hard()
    for sx, m in SIDES:
        t = np.linspace(0, np.pi * .36, 11)
        h.tube([(EYE_R * np.sin(b), EYE_R * np.cos(b)) for b in t], EYE * m, frame(LOOK * m), 36)
    return h.out()


def lashes():
    """One bold shape along her upper lid, thickening to its flick past the corner."""
    L, t0 = curve(LASH, 34), np.linspace(0, 1, 34)

    def y(x, z, lift):
        r2 = (EYE_R + LID + lift) ** 2 - (x - EYE[0]) ** 2 - (z - EYE[2]) ** 2
        on = EYE[1] - np.sqrt(np.maximum(r2, 1e-6))
        w = smooth(.70, .84, t0)                                                     # past the ball, on back to where the side view has its tip
        return on * (1 - w) + (np.interp(t0, [.70, 1], [-.0470, -.0175]) - lift) * w
    P = []
    for a, lift in ((0, .0004), (.5, .0026), (1, .0006), (.5, -.0022)):
        x, z = wide(L[:, 0] * (1 - a) + L[:, 2] * a), up_(L[:, 1] * (1 - a) + L[:, 3] * a)
        P.append(np.stack([x, y(x, z, lift), z], 1))
    P, n = np.stack(P, 1), len(L)
    F = [[i * 4 + j, i * 4 + (j + 1) % 4, i * 4 + 4 + (j + 1) % 4, i * 4 + 4 + j] for i in range(n - 1) for j in range(4)] + [[3, 2, 1, 0], [n * 4 - 4 + j for j in range(4)]]
    h = Hard()
    for sx, m in SIDES:
        h.put(P.reshape(-1, 3) * m, F if sx > 0 else [q[::-1] for q in F])
    return h.out()


def fang_d(p):
    """Her left pincer as a solid, for what has to leave room for it."""
    v = np.clip(CROWN + (1 - p[:, 2]) / PX, 391, 441)
    o, i, r, f = (np.interp(v, FANG[:, 0], FANG[:, j]) for j in (1, 2, 4, 5))
    a, b = np.maximum((o - i) / 2 * PX, .003), np.maximum((f - r) / 2 * PX, .003)
    d = (np.hypot((p[:, 0] - wide((o + i) / 2)) / a, (p[:, 1] - deep((r + f) / 2)) / b) - 1) * np.minimum(a, b)
    return smax(d, .786 - p[:, 2], .002)


def fang(m):
    """A pincer: broad and deep at its root, a hard ridge down its front, curving in to a point."""
    L = curve(FANG, 22)
    L[-1] = FANG[-1]
    rows = []
    for v, o, i, r, bk, fr_ in L:
        y0 = (bk + fr_) / 2 - (fr_ - bk) * .10
        ring = []
        for (x0, u0), (x1, u1), e in (((o, y0), (r, fr_), 1.35), ((r, fr_), (i, y0), 1.20), ((i, y0), ((o + i) / 2, bk), 2.0), (((o + i) / 2, bk), (o, y0), 2.0)):
            for a in np.arange(4) / 4 * np.pi / 2:
                c, s = np.cos(a) ** (2 / e), np.sin(a) ** (2 / e)
                corner = (x0, u1) if (x1, u1) in ((r, fr_), ((o + i) / 2, bk)) else (x1, u0)
                other = (x0 + x1 - corner[0], u0 + u1 - corner[1])
                ring.append((other[0] + (x0 - other[0]) * c + (x1 - other[0]) * s, other[1] + (u0 - other[1]) * c + (u1 - other[1]) * s))
        rows.append([(wide(x), deep(u), up_(v)) for x, u in ring])
    P, n, k = np.array(rows), len(rows), 16
    F = [[a * k + j, a * k + (j + 1) % k, a * k + k + (j + 1) % k, a * k + k + j] for a in range(n - 1) for j in range(k)] + [list(range(k))[::-1], [(n - 1) * k + j for j in range(k)]]
    h = Hard()
    h.put(P.reshape(-1, 3) * m, F if m[0] < 0 else [q[::-1] for q in F])
    return h.out()


def antennae():
    """A collar, a long smooth first joint, four cups one in another, and a long pointed end."""
    h = Hard()
    P = np.array(ANTENNA)
    first = curve(P[:3], 12)
    rest = curve(P, 60)
    k = int(np.argmin(np.linalg.norm(rest - P[2], axis=1)))
    rest = rest[k:]
    ln = np.concatenate([[0], np.cumsum(np.linalg.norm(np.diff(rest, axis=0), axis=1))])
    ln /= ln[-1]
    at = lambda u: np.array([np.interp(u, ln, rest[:, i]) for i in range(3)])
    d = unit(P[1] - P[0])
    for sx, m in SIDES:
        h.rope(np.array([P[0] - d * .008, P[0] + d * .0075, P[0] + d * .0095, P[0] + d * .0095]) * m, [.0088, .0084, .0074, .0040], 12)
        h.rope(np.array([P[0] - d * .004, *first]) * m, np.interp(np.linspace(0, 1, 13), [0, .3, .55, .9, 1], [.0052, .0052, .0058, .0074, .0080]), 8)
        h.rope(np.array([at(0) - A(.002, -.001, 0), at(.012), at(.02)]) * m, [.0080, .0084, .0070], 8)              # the elbow
        cuts = [0, .270, .440, .600, .755, 1.0]
        for i, (a, b) in enumerate(zip(cuts, cuts[1:])):
            if i < 4:
                u = [a - .004, a + .010, a + (b - a) * .55, b - .012, b, b - .012]
                r = np.array([.0052, .0062, .0067, .0088, .0092, .0062]) * (1.0 - .03 * i)
            else:
                u, r = [a - .004, a + .02, a + .07, a + .13, a + .195, b], [.0054, .0070, .0080, .0076, .0050, .0004]
            h.rope(np.array([at(x) for x in u]) * m, r, 8)
    return h.out()


def neck():
    f = Field((-.066, -.070, .735), (.066, .080, .862), .0026)
    f.add(cone((0, .010, .846), (0, .006, .800), .0420, .0460), 0)
    f.add(cone((0, .006, .800), (0, .006, .748), .0460, .0550), .01)
    f.add(ell((0, -.0240, .8250), (.0440, .0330, .0200)), .012)                                  # up under her jaw
    for z, r in ((.808, .0030), (.792, .0036), (.776, .0036)):
        t = np.linspace(0, 2 * np.pi, 22)
        Q = project(f.fn(), np.stack([.05 * np.sin(t), .002 - .05 * np.cos(t), z + .005 * np.cos(t + z * 90)], 1), 0, 8)[0]
        for a, b in zip(Q, Q[1:]):
            f.cut(cone(a, b, r, r), .004)
    return f
