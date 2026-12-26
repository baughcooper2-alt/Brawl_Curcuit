"""Echo's shapes, from his short picture (handoff/echo-2026-12-23/echo-short-reference.webp): a squat little bat, two thirds of him
head and ears, in a purple tunic and wrapped leather, bronze goggles, small wings, round lamps on his gauntlets that throw sound, big
clawed hands and feet. His head is made at the size of an older model of him and set on at HK of it, wider than tall (hs)."""
import numpy as np

import rig
from anatomy import *
from forms import Hard, X, band, chain, curve, tube
from sdf import *

SIDES = ((X, '.l'), (MIRROR, '.r'))
CY = -.130                                                                         # the plane his spine stands in
HS = 1.063                                                                         # (goggles are round: they're made at this size, not the head's stretch)
HK, HO, HN0 = HS * A(1.13, 1.12, 1.0), A(0, -.130, 1.070), A(0, -.150, .588)
hs = lambda p: (np.asarray(p, float) - HO) * HK + HN0                               # head space to his own
un = lambda p: (np.asarray(p, float) - HN0) / HK + HO

# --- Head ---------------------------------------------------------------------------------------------------------------
EYE, EYE_R = A(.126, -.270, 1.284), A(.096, .080, .071)
SMILE = np.array([(-.150, 1.186), (-.134, 1.176), (-.112, 1.158), (-.080, 1.147), (-.035, 1.145), (0, 1.149), (.035, 1.146), (.080, 1.149), (.112, 1.161), (.134, 1.180), (.150, 1.190)])
_M = [ell((0, -.235, 1.166), (.252, .126, .078)), ell((0, -.322, 1.186), (.118, .092, .052)), ell((0, -.262, 1.128), (.142, .122, .056))]


def muzzle(p):
    return smin(smin(_M[0](p), _M[1](p), .03), _M[2](p), .04)


def smile(p):
    return np.abs(p[:, 2] - np.interp(p[:, 0], *SMILE.T))


def skull(voxel=.0050, far=.05, pad=0.0):
    f = Field((-.34 - pad, -.44 - pad, 1.00 - pad), (.34 + pad, .24 + pad, 1.68 + pad), voxel, far)
    f.add(ell((0, -.085, 1.395), (.290, .262, .222)))
    f.add(ell((0, -.120, 1.235), (.288, .222, .140)), .05)
    return f


def head():
    f = skull()
    for m, _ in SIDES:
        f.add(ell(A(.118, -.225, 1.300) * m, (.122, .108, .100)), .03)
    f.add(chain([(0, -.330, 1.300), (0, -.350, 1.245)], (.030, .034)), .03)
    f.add(Shape(muzzle, A(-.24, -.44, 1.05), A(.24, -.10, 1.28)), .010)
    for m, _ in SIDES:
        f.cut(ell(EYE * m, EYE_R + .001), .004)
        # brows: heavy, low at the nose, the upper lid under them
        f.add(chain([A(.024, -.354, 1.276) * m, A(.062, -.366, 1.306) * m, A(.124, -.358, 1.352) * m, A(.186, -.316, 1.392) * m, A(.244, -.240, 1.406) * m], (.014, .024, .029, .026, .012)), .012)
        f.add(chain([A(.044, -.340, 1.240) * m, A(.102, -.346, 1.226) * m, A(.164, -.322, 1.234) * m, A(.224, -.262, 1.272) * m], (.009, .012, .012, .008)), .014)
    g = lambda p: np.where(p[:, 1] < -.15, np.maximum(smile(p) - .0022, np.maximum(np.abs(p[:, 0] + .003) - .134, muzzle(p) - .02)), .05)
    f.cut(Shape(g, A(-.20, -.44, 1.13), A(.20, -.15, 1.22)), .008)
    for x, z in ((-.142, 1.186), (.140, 1.192)):                                     # dimples, the left one higher: a smirk
        f.add(chain([(x * 1.01, -.330, z - .010), (x * 1.05, -.322, z + .010)], (.007, .009)), .012)
    return f


def ear_at(p):
    """His left ear, in head space: how far up it (0..1), and across and through it in metres."""
    q = np.stack([np.abs(p[:, 0]), p[:, 1], p[:, 2]], 1) - EAR
    q = q @ EAR_R
    h = q[:, 1] / EAR_L
    return h, q[:, 0] - .040 * np.sin(np.pi * np.clip(h, 0, 1)), q[:, 2]


EAR, EAR_L = A(.268, -.020, 1.300), .775
_U = norm(A(.150, .02, .985))
_N = norm(A(.46, -1, .0) - _U * (A(.46, -1, .0) @ _U))
EAR_R = np.stack([np.cross(_U, _N), _U, _N], 1)                                    # x across (outward), y up it, z the way it faces
EAR_W = np.array([(-.12, .050), (0, .116), (.12, .164), (.28, .190), (.44, .186), (.62, .148), (.80, .086), (.92, .036), (.985, .010), (1.0, .003), (1.1, .001)])


def ear_shell(p, k=1.0, dz=0.0, up=0.0):
    h, x, z = ear_at(p)
    w = np.interp((h - up) / 1.0, *EAR_W.T) * k
    return (np.sqrt((x / np.maximum(w, .002)) ** 2 + ((z - dz) / np.maximum(w * .52, .004)) ** 2) - 1) * np.maximum(w, .002) * .55 + np.maximum(0, h - .985)


def cup(p):
    return np.maximum(ear_shell(p, .84, .046, .012), -.2)


def ear(m):
    lo, hi = A(.04, -.26, 1.18), A(.62, .22, 2.13)
    f = Field(np.minimum(lo * m, hi * m), np.maximum(lo * m, hi * m), .0050)
    f.add(Shape(ear_shell, np.minimum(lo * m, hi * m), np.maximum(lo * m, hi * m)))
    f.add(chain([A(.190, -.090, 1.400) * m, A(.270, -.040, 1.480) * m], (.105, .100)), .05)
    f.cut(Shape(cup, np.minimum(lo * m, hi * m), np.maximum(lo * m, hi * m)), .008)
    c = (EAR + EAR_R @ A(np.interp(.27, *EAR_W.T) + .040 * np.sin(np.pi * .27) + .006, .27 * EAR_L, 0)) * m               # an old scrap: a nick in its outer edge
    f.cut(cone(c + A(0, -.16, 0), c + A(0, .16, 0), .026, .026), .003)
    f.cut(cone(c - EAR_R[:, 0] * .034 * m + A(0, -.16, 0), c - EAR_R[:, 0] * .034 * m + A(0, .16, 0), .010, .010), .012)
    return f


HAIR = [([(.085, -.270, 1.540), (.070, -.290, 1.650), (-.010, -.235, 1.730), (-.090, -.215, 1.780), (-.120, -.205, 1.870)], (.050, .066, .056, .032, .002)),      # the crest
        ([(.040, -.300, 1.540), (.010, -.310, 1.640), (-.085, -.270, 1.690), (-.165, -.240, 1.705), (-.205, -.225, 1.775)], (.046, .058, .050, .030, .002)),
        ([(.010, -.310, 1.520), (-.040, -.325, 1.595), (-.130, -.290, 1.630), (-.215, -.255, 1.612), (-.275, -.235, 1.590)], (.042, .052, .046, .028, .002)),      # the front lock, down over the strap
        ([(.120, -.220, 1.540), (.130, -.210, 1.650), (.105, -.150, 1.730), (.085, -.120, 1.790)], (.046, .058, .038, .002)),
        ([(.060, -.180, 1.580), (.040, -.130, 1.700), (-.020, -.070, 1.760), (-.060, -.030, 1.830)], (.060, .066, .040, .002)),
        ([(-.030, -.200, 1.590), (-.080, -.140, 1.680), (-.150, -.080, 1.715), (-.205, -.040, 1.760)], (.056, .056, .034, .002)),
        ([(.080, -.090, 1.580), (.105, -.010, 1.665), (.120, .070, 1.690), (.140, .120, 1.740)], (.060, .058, .034, .002)),
        ([(.000, -.080, 1.590), (.000, .030, 1.660), (-.030, .110, 1.660), (-.075, .165, 1.690)], (.070, .062, .038, .002)),
        ([(.045, .020, 1.560), (.050, .125, 1.560), (.050, .170, 1.470), (.062, .176, 1.350)], (.058, .048, .034, .002)),                                       # down the back of his head
        ([(-.045, .020, 1.560), (-.050, .125, 1.560), (-.052, .170, 1.480), (-.070, .178, 1.385)], (.058, .048, .034, .002)),
        ([(.000, .040, 1.560), (.000, .140, 1.550), (.000, .185, 1.440), (-.006, .186, 1.300)], (.060, .048, .036, .002))]


def tuft(t, n=16):
    P = curve(np.array(t[0]), n)
    return chain(P, np.maximum(.002, curve(t[1], n)))


def hair():
    f = Field((-.34, -.40, 1.26), (.26, .25, 1.96), .0044)
    for t in HAIR:
        f.add(tuft(t, 22), .004)
    return f


CHEEK = [([(.200, -.200, 1.262), (.262, -.165, 1.250), (.318, -.125, 1.240), (.372, -.080, 1.232)], (.040, .042, .028, .002)),
         ([(.190, -.200, 1.222), (.250, -.165, 1.200), (.300, -.120, 1.182), (.344, -.075, 1.158)], (.040, .040, .028, .002)),
         ([(.165, -.195, 1.180), (.220, -.160, 1.152), (.262, -.115, 1.126), (.298, -.075, 1.096)], (.036, .038, .026, .002)),
         ([(.215, -.110, 1.262), (.280, -.070, 1.245), (.330, -.020, 1.230), (.372, .030, 1.215)], (.040, .040, .028, .002)),
         ([(.200, -.100, 1.195), (.262, -.060, 1.170), (.302, -.010, 1.146), (.334, .040, 1.115)], (.040, .038, .026, .002))]


CHEEK = [([(x if x < .20 else .20 + (x - .20) * .66, y, z if x < .20 else z + (1.262 - z) * .10) for x, y, z in q], r) for q, r in CHEEK]          # short: a ruff, not a mane


def cheek(m):
    f = Field(np.minimum(A(.08, -.27, 1.04) * m, A(.42, .10, 1.33) * m), np.maximum(A(.08, -.27, 1.04) * m, A(.42, .10, 1.33) * m), .0036)
    for q, r in CHEEK:
        f.add(tuft((np.array(q) * m, r)), .018)
    return f


# --- Body ---------------------------------------------------------------------------------------------------------------
def torso(voxel=.0045, far=.05, pad=0.0):
    """The tunic's top: a short barrel of a chest, short sleeves."""
    f = Field((-.36 - pad, -.38 - pad, .27 - pad), (.36 + pad, .12 + pad, .66 + pad), voxel, far)
    f.add(ell((0, CY - .006, .470), (.158, .128, .088)))
    for m, _ in SIDES:
        f.add(ell(A(.062, CY - .062, .478) * m, (.076, .060, .050)), .026)                                                      # chest
        f.add(cone(A(.05, CY + .008, .510) * m, (SH + A(-.012, 0, .004)) * m, .062, .060), .030)
        f.add(ell((SH + A(.014, 0, -.006)) * m, (.068, .068, .062), frame(norm((EL - SH) * m), (0, 1, 0))), .018)               # sleeve caps
        f.add(cone((SH + A(.010, 0, -.006)) * m, (SH + (EL - SH) * .42) * m, .062, .064), .010)
    f.add(cone((0, CY, .45), (0, CY, .36), .136, .140), .040)
    f.add(ell((0, CY, .325), (.158, .138, .056)), .030)
    f.add(cone((0, CY, .53), (0, CY - .004, .60), .088, .084), .03)
    return f


def legs(voxel=.0045, far=.05, pad=0.0):
    """Short baggy trousers to the shin."""
    f = Field((-.36 - pad, -.34 - pad, .07 - pad), (.36 + pad, .12 + pad, .40 + pad), voxel, far)
    f.add(ell((0, CY, .285), (.160, .134, .066)))
    for m, _ in SIDES:
        f.add(chain([(HIP + A(-.040, -.006, -.010)) * m, (HIP + A(.004, -.014, -.055)) * m, (KNEE + A(.002, -.014, .006)) * m], (.088, .090, .078)), .025)
        f.add(ell((KNEE + A(.004, -.012, -.004)) * m, (.080, .080, .056)), .020)
        f.add(cone((KNEE + A(.004, -.004, -.020)) * m, (KNEE + A(.007, .004, -.048)) * m, .072, .064), .012)
    return f


def folds(v):
    s = np.abs(v[:, 0])
    o = np.arctan2(v[:, 1] - CY, s - .16)
    k = smooth(.25, .20, v[:, 2]) * smooth(.12, .15, v[:, 2])
    d = np.stack([(s - .175) * np.sign(v[:, 0]), v[:, 1] - CY, 0 * s], 1)
    d /= np.maximum(1e-6, np.linalg.norm(d, axis=1, keepdims=True))
    return v + d * (k * (.0040 * np.sin(v[:, 2] * 150 + 2.0 * np.sin(o * 2)) + .0025 * np.sin(o * 7 + v[:, 2] * 40)))[:, None]


def skirt():
    """The tunic's tail: a flared ring, cut to a point in front and behind, open at the sides."""
    n, k = 72, 12
    th = np.arange(n) * 2 * np.pi / n
    u = np.linspace(0, 1, k)
    front = np.abs((th - .28 + np.pi) % (2 * np.pi) - np.pi)                               # 0 in front
    side = np.exp(-((front - np.pi / 2 - .12) / .16) ** 2)
    hem = np.where(front < np.pi / 2, .150 + .100 * np.minimum(1, front / .95), .170 + .080 * np.minimum(1, (np.pi - front) / .9)) + .030 * side
    V = []
    for i in range(n):
        z = .352 + (hem[i] - .352) * u
        out = .146 + .062 * u ** .8 + .006 * np.sin(5 * th[i] + 1) * u
        x, y = np.sin(th[i]) * out * 1.10, CY - np.cos(th[i]) * out * .98
        V.append(np.stack([np.full(k, x) if np.isscalar(x) else x, y, z], 1))
    P = np.array(V)
    c = A(0, CY, 0)
    o = P - c
    o[:, :, 2] = 0
    o /= np.linalg.norm(o, axis=2, keepdims=True)
    h = .0065
    v = np.concatenate([(P + o * h).reshape(-1, 3), (P - o * h).reshape(-1, 3)])
    N = n * k
    q = lambda i, j: (i % n) * k + j
    f = [(q(i, j), q(i, j + 1), q(i + 1, j + 1), q(i + 1, j)) for i in range(n) for j in range(k - 1)]
    f += [tuple(N + x for x in g[::-1]) for g in f]
    f += [(q(i, k - 1), N + q(i, k - 1), N + q(i + 1, k - 1), q(i + 1, k - 1)) for i in range(n)]
    g = f[0]
    if np.cross(v[g[1]] - v[g[0]], v[g[2]] - v[g[0]]) @ o[0, 0] < 0:
        f = [g[::-1] for g in f]
    a = np.array([(t, uu, sd, (hem[i] - .352)) for sd in (0, 1) for i, t in enumerate(front) for uu in u], float)
    return v, f, a


def arm():
    """Under the sleeve: his own furred arm, down into the gauntlet."""
    P = curve([SH + (EL - SH) * .15, SH + (EL - SH) * .55, EL, EL + (WR - EL) * .30], 26)
    return P, curve([.056, .060, .058, .058], 26)


def shin():
    a, b = KNEE + A(.007, .002, -.030), ANK + A(0, .004, -.012)
    t = np.linspace(0, 1, 40)
    r = np.interp(t, (0, .30, .62, .90, 1), (.062, .068, .066, .062, .062))
    r = r + .0035 * np.sin(t * np.pi * 2 * 3.5) * np.where(np.sin(t * np.pi * 2 * 3.5) > 0, 1, .3)       # the wraps
    return a + (b - a) * t[:, None], r


D_FOOT = norm(A(.28, -.96, 0))
S_FOOT = A(-D_FOOT[1], D_FOOT[0], 0)                                                # to his outside
FO = A(ANK[0], ANK[1] + .006, 0)


def at_foot(u, w, z, m=X):
    return (FO + D_FOOT * u + S_FOOT * w + A(0, 0, z)) * m


TOE = ((-.058, .138, .037), (.002, .158, .039), (.060, .136, .035))


def shoe(m):
    q = np.array([at_foot(u, w, z, m) for u in (-.12, .28) for w in (-.13, .13) for z in (-.01, .20)])
    f = Field(q.min(0) - .02, q.max(0) + .02, .0038)
    f.add(ell(at_foot(-.022, 0, .045, m), (.058, .064, .046)))
    f.add(ell(at_foot(.070, .002, .040, m), (.074, .088, .044)), .03)
    f.add(cone(at_foot(-.004, 0, .092, m), at_foot(.050, 0, .048, m), .058, .054), .03)
    for w, u, r in TOE:
        f.add(chain([at_foot(.090, w * .80, .040, m), at_foot(u - .015, w * 1.04, .040, m), at_foot(u + .020, w * 1.12, .030, m)], (r, r * .98, r * .80)), .008)
    f.keep(lambda p: -p[:, 2], .008)
    return f


def toe_claws(m):
    out = []
    for w, u, r in TOE:
        P = curve([at_foot(u - .002, w * 1.07, .040, m), at_foot(u + .034, w * 1.15, .042, m), at_foot(u + .064, w * 1.20, .028, m), at_foot(u + .084, w * 1.24, .005, m)], 12)
        out.append(tube(P, np.maximum(.002, curve([.027, .0300, .021, .003], 12)), 12, side=(0, 0, 1)))
    return out


# the hand, loosely clawed: built about the hand's own directions (d along the arm, n toward the palm, f forward)
HD = norm(A(.40, -.06, -.90))
HF = norm(A(0, -1, 0) - HD * (A(0, -1, 0) @ HD))
HN = np.cross(HD, HF)
HN = HN if HN[0] < 0 else -HN
BIG = 1.02
hp = lambda d, n, f: HA + (HD * d + HN * n + HF * f) * BIG
FING = ((.046, .0215, .010), (.004, .0225, .016), (-.037, .0205, .006))              # forward, how thick, how much longer
CLAW_AT = [[hp(.138 + l, .046, w * 1.16), hp(.160 + l, .060, w * 1.20), hp(.176 + l, .083, w * 1.22), hp(.180 + l, .108, w * 1.22)] for w, r, l in FING] + [[hp(.094, .068, .080), hp(.114, .082, .082), hp(.128, .100, .076), hp(.132, .120, .066)]]


def fist():
    c = hp(.08, .03, 0)
    f = Field(c - .17, c + .17, .0032)
    R = np.stack([HD, HN, HF], 1)
    f.add(ell(hp(.056, -.002, 0), A(.056, .036, .058), R))
    f.add(cone(hp(-.030, 0, 0), hp(.030, 0, 0), .043, .044), .02)
    for w, r, l in FING:
        f.add(chain([hp(.080, -.006, w), hp(.122 + l, .010, w * 1.10), hp(.150 + l, .052, w * 1.18)], (r, r * 1.02, r * .84)), .006)
    f.add(chain([hp(.022, .012, .040), hp(.062, .036, .070), hp(.106, .076, .082)], (.027, .0245, .0190)), .008)
    return f


def hand_claws():
    return [tube(curve(P, 11), np.maximum(.0016, curve(np.array([.0205, .0220, .0150, .0020]) * k, 11)), 10, side=HF) for P, k in zip(CLAW_AT, (1, 1.05, .95, .95))]


def collar():
    """The scarf: loose wraps of dark red cloth with a fold hanging on his chest."""
    f = Field((-.30, -.42, .42), (.30, .16, .70), .0044)
    th = np.linspace(0, 2 * np.pi, 41)
    for z, rx, ry, r, sag, tilt in ((.586, .114, .106, .026, .008, .006), (.556, .140, .128, .031, .016, -.008), (.532, .166, .146, .026, .026, .012)):
        P = np.stack([np.sin(th) * rx, CY - .006 - np.cos(th) * ry, z - sag * np.maximum(0, np.cos(th)) + tilt * np.sin(th)], 1)
        f.add(chain(P, r * (1 + .12 * np.sin(3 * th + z * 40))), .005)
    f.add(chain([(-.110, -.250, .528), (-.020, -.290, .492), (.066, -.282, .486), (.160, -.225, .514)], (.019, .024, .026, .017)), .012)
    f.add(ell((.008, .022, .568), (.050, .038, .040)), .012)                       # the knot at his nape
    return f


def tail_of_scarf(pts, w, twist):
    """One loose end: a wide ribbon with a swallow-cut hem, rolling as it goes."""
    n = 26
    P = curve(pts, n)
    W = curve(w, n)
    T = np.gradient(P, axis=0)
    T /= np.linalg.norm(T, axis=1, keepdims=True)
    k = 9
    top, a = [], []
    for i in range(n):
        s = i / (n - 1)
        b = np.cross(T[i], A(0, 0, 1))
        b = b / max(1e-6, np.linalg.norm(b))
        u = np.cross(b, T[i])
        g = twist * s
        b, u = b * np.cos(g) + u * np.sin(g), -b * np.sin(g) + u * np.cos(g)
        for j in range(k):
            x = j / (k - 1) * 2 - 1
            hem = .055 * s ** 6 * (1 - 1.9 * abs(x + .25)) if s > .5 else 0
            top.append((P[i] + b * W[i] * x + u * (.018 * np.sin(x * 2.6 + s * 5) * (.3 + s)) + T[i] * hem, u))
            a.append((x, s, 1, 0))
    p, u = np.array([t[0] for t in top]), np.array([t[1] for t in top])
    h = .0075
    v = np.concatenate([p + u * h, p - u * h])
    N = n * k
    q = lambda i, j: i * k + j
    f = [(q(i, j), q(i, j + 1), q(i + 1, j + 1), q(i + 1, j)) for i in range(n - 1) for j in range(k - 1)]
    f += [tuple(N + x for x in g[::-1]) for g in f]
    rim = [q(i, 0) for i in range(n)] + [q(n - 1, j) for j in range(1, k)] + [q(i, k - 1) for i in range(n - 2, -1, -1)] + [q(0, j) for j in range(k - 2, 0, -1)]
    f += [(rim[i], rim[(i + 1) % len(rim)], N + rim[(i + 1) % len(rim)], N + rim[i]) for i in range(len(rim))]
    i = f[0]
    if np.cross(v[i[1]] - v[i[0]], v[i[3]] - v[i[0]]) @ u[0] < 0:
        f = [g[::-1] for g in f]
    return v, f, np.array(a + a, float)


# --- Wings: up off his shoulders to a clawed wrist, long fingers down ---------------------------------------------------------------
W_ROOT, W_BEND, W_TOP = A(.060, .000, .490), A(.250, .060, .560), A(.470, .110, .690)
FINGERS = [np.array([W_TOP, (.690, .200, .620), (.830, .270, .450), (.890, .310, .215)]), np.array([W_TOP, (.560, .200, .560), (.605, .250, .390), (.600, .270, .215)]),
           np.array([W_TOP, (.440, .165, .560), (.425, .185, .430), (.400, .175, .300)]), np.array([W_TOP, W_BEND, (.080, .020, .440), (.085, .020, .350)])]


def wing(m):
    n, k = 26, 11
    u, t = np.linspace(0, 1, n), np.linspace(0, 1, k)
    C = [curve(F, n) for F in FINGERS]
    V, a, f = [], [], []
    for s, (P, Q) in enumerate(zip(C, C[1:])):
        dip = 1 - (.13, .16, .14)[s] * (4 * t * (1 - t)) ** .8                      # the hem's scallops
        G = np.zeros((n, k, 3))
        for j in range(k):
            w = u * dip[j]
            G[:, j] = np.stack([np.interp(w, u, P[:, c]) * (1 - t[j]) + np.interp(w, u, Q[:, c]) * t[j] for c in range(3)], 1)
        G[:, :, 1] += .030 * np.sin(np.pi * t)[None] * np.sin(np.pi * np.minimum(1, u * 1.05) * .85)[:, None]
        T1, T2 = np.gradient(G, axis=0), np.gradient(G, axis=1)
        N = np.cross(T1, T2)
        N /= np.maximum(1e-9, np.linalg.norm(N, axis=2, keepdims=True))
        N[np.abs(N).sum(2) < .5] = A(0, 1, 0)
        N *= np.where(N[:, :, 1:2] < 0, 1, -1)                                       # toward his front
        b = len(V)
        M = n * k
        V += list((G + N * .0045).reshape(-1, 3)) + list((G - N * .0045).reshape(-1, 3))
        a += [(tt, uu, side, s) for side in (0, 1) for uu in u for tt in t]
        q = lambda i, j: b + i * k + j
        g = [(q(i, j), q(i, j + 1), q(i + 1, j + 1), q(i + 1, j)) for i in range(n - 1) for j in range(k - 1)]
        i0 = g[len(g) // 2]
        if np.cross(V[i0[1]] - V[i0[0]], V[i0[3]] - V[i0[0]])[1] > 0:
            g = [x[::-1] for x in g]
        g += [tuple(M + x for x in y[::-1]) for y in g]
        g += [(q(n - 1, j), q(n - 1, j + 1), M + q(n - 1, j + 1), M + q(n - 1, j)) for j in range(k - 1)]
        f += g
    v = np.array(V) * m
    if m is not X:
        f = [x[::-1] for x in f]
    rods = [tube(curve([W_ROOT, W_BEND, W_TOP], 18) * m, curve([.036, .030, .025], 18), 12)]
    for F, r in zip(FINGERS[:3], ((.024, .019, .013, .003), (.017, .013, .009, .003), (.017, .013, .009, .003))):
        rods.append(tube(curve(F, 26) * m, np.maximum(.003, curve(r, 26)), 9))
    c = W_TOP + A(-.004, -.004, .012)
    claw = tube(curve([c, c + A(-.016, -.010, .024), c + A(-.012, -.034, .040), c + A(.010, -.058, .034)], 11) * m, np.maximum(.0018, curve([.024, .0225, .015, .0018], 11)), 10)
    return (v, f, np.array(a, float)), rods, claw


# --- Metal --------------------------------------------------------------------------------------------------------------
K = lambda *c: tuple(np.array(c, float) / 255)
GREY, DARK, STEEL, GOLD, DGOLD = K(74, 70, 75), K(50, 46, 52), K(100, 95, 99), K(150, 112, 56), K(112, 80, 40)
LEATHER = K(88, 58, 60)
GLOW, GLOW_HI, GLOW_LO, HOLE = K(150, 40, 232), K(222, 140, 250), K(98, 22, 168), K(40, 32, 42)


def lens(g, o, R, r, h, bone, P, rim=GREY, lip=STEEL):
    """A ring of worn metal round a lit disc: rings of light on violet."""
    g.ring(o, R, r * .72, r, h, rim, bone, n=32, c=r * .075, inner=HOLE, **P)
    g.ring(o + R[:, 2] * h * .72, R, r * .73, r * .86, h * .42, lip, bone, n=32, c=r * .03, inner=HOLE, **P)
    z = lambda k: o + R[:, 2] * (h * .30 + k * .0009)
    g.tube(z(-6), z(0), r * .74, r * .74, GLOW_LO, bone, n=28, c=.0002, x=R[:, 0], **P)
    g.tube(z(-5), z(1), r * .66, r * .66, GLOW, bone, n=28, c=.0002, x=R[:, 0], **P)
    g.ring(z(1.4), R, r * .40, r * .475, .0010, GLOW_HI, bone, n=28, c=.0003, **P)
    g.tube(z(0), z(2.4), r * .215, r * .215, GLOW_HI, bone, n=20, c=.0002, x=R[:, 0], **P)


def octagon(w, h, c):
    return [(-w + c, -h), (w - c, -h), (w, -h + c), (w, h - c), (w - c, h), (-w + c, h), (-w, h - c), (-w, -h + c)]


def can(g, c, out, bone, k=.80):
    U = A(0, 0, 1)
    z = lambda x: c + U * x * k
    g.tube(z(-.066), z(-.040), .036 * k, .038 * k, GOLD, bone, n=16, c=.004)
    g.tube(z(-.041), z(.034), .0320 * k, .0320 * k, GLOW, bone, n=16, c=.001)
    g.tube(z(-.012), z(.006), .0328 * k, .0328 * k, GLOW_HI, bone, n=16, c=.0008)
    g.tube(z(.033), z(.052), .0380 * k, .036 * k, GOLD, bone, n=16, c=.004)
    g.tube(z(.050), z(.070), .0220 * k, .0200 * k, DGOLD, bone, n=12, c=.003)
    for a in (1.2, -1.2, 2.6, -2.6, 0):
        S = frame(U, out)
        q = out * np.cos(a) + np.cross(U, out) * np.sin(a)
        g.box(c + q * .0335 * k, (.0035 * k, .0035 * k, .044 * k), .0008, S, GOLD, bone)


def goggles():
    g = Hard(NAMES)
    k = HS
    for mi, m in ((False, X), (True, MIRROR)):
        P = dict(mirror=mi)
        ax = norm(A(.30, -.92, .20))
        o = hs(A(.146, -.318, 1.532))
        R = frame(ax, (0, 0, 1))
        g.tube(o - ax * .060, o + ax * .006, .092, .106, DARK, 'head', n=32, c=.007, **P)
        lens(g, o + ax * .024, R, .114, .030, 'head', P, GOLD, DGOLD)
        n = norm(A(.93, -.30, .10))
        B = np.stack([norm(np.cross(A(0, 0, 1), n)), A(0, 0, 1), n], 1)
        B[:, 1] = np.cross(B[:, 2], B[:, 0])
        c = hs(A(.262, -.140, 1.464)) + n * .021
        g.slab(octagon(.040, .046, .009), .013, .005, c, B, GOLD, 'head', **P)
        g.tube(c + n * .010, c + n * .020, .012, .010, DGOLD, 'head', n=12, c=.002, **P)
    g.box(hs(A(0, -.376, 1.524)), (.062 * k, .024, .022), .006, np.eye(3), DARK, 'head')
    b = hs(A(0, .158, 1.420)) + A(0, .020, 0)
    for x, z, w, h in ((-.044, 0, .009, .046), (.044, 0, .009, .046), (0, .038, .052, .008), (0, -.038, .052, .008)):       # the buckle behind
        g.box(b + A(x, 0, z), (w, .008, h), .003, np.eye(3), GOLD, 'head')
    return g


def buckle(g, q, n, up, w, h, bone, **P):
    """A square bronze frame with its tongue."""
    n = norm(n)
    up = norm(up - n * (up @ n))
    B = np.stack([np.cross(up, n), up, n], 1)
    t = w * .20
    for x, y, a, b in ((-w + t / 2, 0, t / 2, h), (w - t / 2, 0, t / 2, h), (0, h - t / 2, w, t / 2), (0, -h + t / 2, w, t / 2)):
        g.box(q + B @ A(x, y, 0), (a, b, t * .8), t * .22, B, GOLD, bone, **P)
    g.box(q + B @ A(-w * .15, 0, .001), (w * .80, t * .35, t * .35), t * .12, B, DGOLD, bone, **P)


def on(fn, p):
    q, n = project(fn, np.asarray(p, float)[None], 0.0, 16)
    return q[0].astype(float), norm(n[0].astype(float))


def belt(fn):
    g = Hard(NAMES)
    BZ = .352
    q, n = on(fn, (-.020, -.330, BZ))
    buckle(g, q + n * .019, n, A(0, 0, 1), .036, .032, 'hips')
    for x, y in ((.050, -.320), (.108, -.290)):
        q, n = on(fn, (x, y, BZ))
        n = norm(A(n[0], n[1], 0))
        can(g, A(q[0], q[1], BZ - .012) + n * .046, n, 'hips', .92)
        g.box(A(q[0], q[1], BZ + .004) + n * .014, (.020, .010, .024), .004, frame(A(0, 0, 1), n) @ np.array([[1, 0, 0], [0, 0, 1], [0, 1, 0.0]]), LEATHER, 'hips')
    q, n = on(fn, (-.088, -.300, .458))                                             # on the chest strap
    buckle(g, q + n * .027, n, norm(A(.55, 0, -.80)), .034, .034, 'chest')
    return g


def gauntlets():
    """Iron sleeves on his forearms, a great lens on the outside of each, bronze clamps."""
    g = Hard(NAMES)
    ax = norm(WR - EL)
    ln = np.linalg.norm(WR - EL)
    out = norm(A(.80, -.18, .60) - ax * (A(.80, -.18, .60) @ ax))
    for mi, s in ((False, '.l'), (True, '.r')):
        P = dict(mirror=mi)
        L = 'lowerarm' + s
        at = lambda t: EL + ax * ln * t
        g.tube(at(.12), at(.84), .068, .072, DARK, L, n=36, c=.006, x=out, **P)
        g.tube(at(.06), at(.24), .074, .076, GREY, L, n=36, c=.006, x=out, **P)
        g.tube(at(.80), at(.95), .076, .071, GREY, L, n=36, c=.007, x=out, **P)
        g.tube(at(.95), at(1.06), .066, .059, DARK, L, n=36, c=.006, x=out, **P)
        B = np.stack([ax, np.cross(out, ax), out], 1)
        c = at(.44)
        Q = frame(out, ax)
        g.tube(c + out * .020, c + out * .078, .078, .088, DARK, L, n=40, c=.006, x=ax, **P)
        lens(g, c + out * .094, Q, .096, .025, L, P, GREY, STEEL)
        for a in (.0, 1.9, 3.3, 4.6):                                               # clamps round the lens
            r = ax * np.cos(a) + np.cross(out, ax) * np.sin(a)
            g.box(c + r * .094 + out * .086, (.013, .010, .022), .003, np.stack([np.cross(out, r), out, -r], 1) if np.linalg.det(np.stack([np.cross(out, r), out, -r], 1)) > 0 else np.stack([np.cross(r, out), out, -r], 1), GOLD, L, **P)
        for t, a in ((.87, .5), (.87, 2.3), (.87, -1.4)):
            r = out * np.cos(a) + np.cross(ax, out) * np.sin(a)
            g.box(at(t) + r * .075, (.020, .020, .009), .003, np.stack([ax, np.cross(r, ax), r], 1), GOLD, L, **P)
            g.tube(at(t) + r * .081, at(t) + r * .089, .0065, .005, DGOLD, L, n=10, c=.0012, **P)
        # strapped shins: a buckle outside the lower strap; the knee's plate
        k = A(ANK[0] + .008, ANK[1] - .064, .118)
        buckle(g, k + A(.010, -.018, 0), norm(A(.35, -.94, 0)), A(0, 0, 1), .027, .023, 'lowerleg' + s, **P)
    return g


def straps(ft, fl):
    out = []
    th = np.linspace(0, 2 * np.pi, 34)
    out.append(('belt', 'strap', band(ft, np.stack([np.sin(th) * .17, CY - np.cos(th) * .17, np.full(34, .352)], 1), .0270, .012, n=56), lambda p: rig.only(p, 'hips')))
    # over his right shoulder, across the chest, under the left arm and round
    P = [(-.120, -.100, .560), (-.132, -.200, .520), (-.095, -.285, .466), (-.010, -.300, .430), (.095, -.262, .398), (.160, -.130, .388), (.120, .000, .410), (.000, .030, .452), (-.095, .000, .510), (-.118, -.050, .552)]
    out.append(('sling', 'strap', band(ft, P, (.026, .032, .046, .056, .042, .026, .022, .022, .024, .024), .012, n=70), rig.trunk))
    for m, s in SIDES:
        for z, w in ((.118, .0170),):
            c = KNEE + (ANK - KNEE) * ((KNEE[2] - z) / (KNEE[2] - ANK[2])) + A(.004, .004, 0)
            r = .074
            R = np.stack([c * 1.0 + A(np.sin(t) * r, -np.cos(t) * r, 0) for t in th])
            f = cone(c + A(0, 0, .05), c - A(0, 0, .05), r - .002, r - .002)
            v, q, a = band(f, R, w, .008, n=30)
            v = v * m
            out.append(('gaiter%d%s' % (int(z * 1000), s), 'strap', (v, q if m is X else [x[::-1] for x in q], a), lambda p, s=s: rig.only(p, 'lowerleg' + s)))
    return out


def kneepad(m):
    c = KNEE + A(.012, -.090, .004)
    f = Field(c * m - .11, c * m + .11, .0032)
    f.add(ell(c * m, (.056, .022, .058)))
    f.add(ell((c + A(0, -.006, .006)) * m, (.040, .021, .042)), .004)
    return f


def parts():
    out = []

    def put(name, painter, v, f, tris, **k):
        out.append(dict(name=name, painter=painter, v=np.asarray(v, float), f=[tuple(int(i) for i in q) for q in f], tris=tris, **k))

    def raw(name, painter, mesh, w, **k):
        v, f, a = mesh
        put(name, painter, v, f, 0, w=w(v), attr=a, **k)

    def top(name, painter, field, tris, w, **k):                                     # head space
        v, f = field.mesh()
        put(name, painter, hs(v), f, tris, skin=w, **k)
    hd = lambda p: rig.only(p, 'head')
    top('head', 'head', head(), 7400, hd, texels=1.7)
    top('hair', 'hair', hair(), 3000, hd, texels=1.3)
    g = Field((-.07, -.50, 1.16), (.07, -.36, 1.30), .0024)
    g.add(ell((0, -.420, 1.226), (.044, .030, .027)))
    g.add(ell((0, -.402, 1.246), (.016, .026, .016)), .012)
    for m, _ in SIDES:
        g.cut(chain([A(.0190, -.449, 1.234) * m, A(.0230, -.446, 1.222) * m], (.0058, .0070)), .003)
    top('nose', 'nose', g, 700, hd, texels=1.8)
    for x in (-.062,):
        v, f, a = tube(curve([(x, -.372, 1.164), (x * 1.01, -.386, 1.146), (x, -.386, 1.127)], 8), np.array([.0105, .0105, .0096, .0084, .0068, .0050, .0030, .0008]), 10)
        raw('fang%d' % (x > 0), 'claw', (hs(v), f, a), hd, texels=.9)
    for m, s in SIDES:
        top('cheek_' + s[1], 'cheek', cheek(m), 1500, hd, texels=1.3)
        top('ear_' + s[1], 'ear', ear(m), 3000, lambda p, s=s: rig.blend(p, 'head', 'ear' + s, (np.asarray(p)[:, 2] - .980) / .17), texels=1.1)
        g = Field(EYE * m - .105, EYE * m + .105, .0045)
        top('eye_' + s[1], 'eyes', g.add(ell(EYE * m, EYE_R)), 700, hd, texels=2.4)
        P, r = arm()
        raw('arm_' + s[1], 'pelt', tube(P * m, r, 18), lambda p, s=s: rig.weights(p, ['upperarm' + s, 'lowerarm' + s], .016), texels=.9)
        P, r = shin()
        raw('shin_' + s[1], 'wrap', tube(P * m, r, 20), lambda p, s=s: rig.weights(p, ['lowerleg' + s, 'foot' + s], .010), texels=.9)
        put('shoe_' + s[1], 'shoe', *shoe(m).mesh(), 2000, skin=lambda p, s=s: rig.weights(p, ['foot' + s, 'toes' + s], .016))
        put('knee_' + s[1], 'leather', *kneepad(m).mesh(), 420, skin=lambda p, s=s: rig.only(p, 'lowerleg' + s) * .5 + rig.only(p, 'upperleg' + s) * .5)
        for i, c in enumerate(toe_claws(m)):
            raw('claw%d_%s' % (i, s[1]), 'claw', c, lambda p, s=s: rig.only(p, 'toes' + s), texels=.9)
        skin, rods, c = wing(m)
        raw('wing_' + s[1], 'wing', skin, lambda p, s=s: rig.wing(p, s), texels=.8)
        for i, r in enumerate(rods):
            raw('rib%d_%s' % (i, s[1]), 'bone', r, lambda p, s=s: rig.wing(p, s), texels=.8)
        raw('thumb_' + s[1], 'claw', c, lambda p, s=s: rig.wing(p, s), texels=.8)
    v, f = fist().mesh()
    put('fist_l', 'fist', v, f, 2500, skin=lambda p: rig.only(p, 'hand.l'), texels=1.05)
    put('fist_r', 'fist', v * MIRROR, [q[::-1] for q in f], 2500, skin=lambda p: rig.only(p, 'hand.r'), texels=1.05)
    for i, (v, f, a) in enumerate(hand_claws()):
        raw('nail%d_l' % i, 'claw', (v, f, a), lambda p: rig.only(p, 'hand.l'))
        raw('nail%d_r' % i, 'claw', (v * MIRROR, [q[::-1] for q in f], a), lambda p: rig.only(p, 'hand.r'))
    put('torso', 'tunic', *torso().mesh(), 4200, skin=lambda p: rig.weights(p, ['hips', 'spine', 'chest', 'upperarm.l', 'upperarm.r'], .018), texels=1.0)
    v, f = legs().mesh()
    put('legs', 'suit', folds(np.asarray(v, float)), f, 3800, skin=rig.legs, texels=.85)
    raw('skirt', 'skirt', skirt(), rig.skirt, texels=.95)
    neck = lambda p: rig.blend(p, 'chest', 'head', (np.asarray(p)[:, 2] - .560) / .07)
    put('collar', 'scarf', *collar().mesh(), 3200, skin=neck, texels=1.0)
    for s, pts, w, tw in (('.r', [(-.004, .035, .570), (-.030, .110, .545), (-.055, .160, .460), (-.072, .180, .350), (-.088, .170, .235)], (.028, .048, .058, .062, .054), .25),
                          ('.l', [(.014, .035, .562), (.034, .110, .525), (.040, .155, .440), (.052, .165, .350), (.060, .155, .270)], (.026, .040, .048, .050, .042), -.25)):
        raw('scarf' + s, 'scarf', tail_of_scarf(pts, w, tw), lambda p, s=s: rig.blend(p, 'chest', 'scarf' + s, (np.asarray(p)[:, 1] - .01) / .08), texels=.8)
    ft, fl = torso(.006, .12, .06).fn(), legs(.006, .12, .06).fn()
    for n, painter, mesh, w in straps(ft, fl):
        raw(n, painter, mesh, w, texels=.95)
    P = np.array([(np.sin(t) * .27, -.115 - np.cos(t) * .235, 1.505 - .085 * (.5 - .5 * np.cos(t))) for t in np.linspace(0, 2 * np.pi, 40)])
    v, f, a = band(skull(.007, .15, .06).fn(), P, .0300, .013, n=64)
    raw('goggle_strap', 'strap', (hs(v), f, a), hd)
    for n, g in (('goggles', goggles()), ('belt_metal', belt(ft)), ('gauntlets', gauntlets())):
        v, f, a, w = g.done()
        put(n, 'gear', v, f, 0, w=w, attr=a, texels=1.15 if n == 'goggles' else .95)
    return out
