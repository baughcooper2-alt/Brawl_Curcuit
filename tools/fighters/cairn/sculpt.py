"""Cairn's meshes: each part is (name, painter, vertices, faces, triangles to keep, weight rule). The shell's own shapes are in shell.py,
the crystals' in crystals.py."""
import functools
import os

import numpy as np

import crystals
import shell
from anatomy import *
from forms import curve
from sdf import *
from solid import Hard

TAU = 2 * np.pi
S = lambda fn, f: Shape(fn, f.lo, f.lo + f.vox * (f.n - 1))
gauss = lambda x, w: np.exp(-(x / w) ** 2)
FX = lambda px: (px - 538) * 0.001058              # the front view's pixels (1084 x 1100) to metres
FZ = lambda py: (1062 - py) * 0.001058


def whole(f, fn):
    f._op(S(fn, f), lambda a, b: np.minimum(b, f.far), 0)
    return f


def thin(f, near, fn, reach=.045):
    """A shape that only lies close to another one's surface: worked out there and nowhere else."""
    def g(p):
        d = np.full(len(p), f.far, np.float32)
        i = np.nonzero(np.abs(near(p)) < reach)[0]
        d[i] = fn(p[i])
        return d
    return whole(f, g)


def path_dist(p, P):
    """Metres from a line through points, and how far along it (0..1)."""
    P = np.asarray(P, float)
    ln = np.concatenate([[0], np.cumsum(np.linalg.norm(np.diff(P, axis=0), axis=1))])
    best, at = np.full(len(p), 9.0), np.zeros(len(p))
    for i in range(len(P) - 1):
        ab = P[i + 1] - P[i]
        t = np.clip((p - P[i]) @ ab / max(1e-12, ab @ ab), 0, 1)
        d = np.linalg.norm(p - P[i] - t[:, None] * ab, axis=1)
        at = np.where(d < best, (ln[i] + t * (ln[i + 1] - ln[i])) / ln[-1], at)
        best = np.minimum(best, d)
    return best, at


def _outline(x, z, P):
    d, ins = np.full(len(x), 9.0), np.zeros(len(x), bool)
    for (ax, ay), (bx, by) in zip(P, np.roll(P, -1, 0)):
        t = np.clip(((x - ax) * (bx - ax) + (z - ay) * (by - ay)) / max(1e-12, (bx - ax) ** 2 + (by - ay) ** 2), 0, 1)
        d = np.minimum(d, np.hypot(x - ax - t * (bx - ax), z - ay - t * (by - ay)))
        ins ^= ((ay > z) != (by > z)) & (x < (bx - ax) * (z - ay) / np.where(by == ay, 1e-12, by - ay) + ax)
    return np.where(ins, -d, d)


# =====================================================================================================================
# Head and neck
# =====================================================================================================================
BEAK = np.array([(-.018, .8290), (.018, .8290), (.034, .8080), (.052, .7870), (.076, .7680), (.100, .7540), (.1065, .7440), (.1055, .7290), (.0990, .7300), (.0890, .7470), (.0760, .7520), (.0640, .7500), (.0560, .7440), (.0490, .7470), (.0400, .7480),
                 (.0240, .7370), (.0100, .7230), (0, .7170)])                                    # the beak from the front: across (his left), up
BEAK = np.concatenate([BEAK[1:], (BEAK[1:-1] * np.array([-1, 1]))[::-1]])
BEAK = np.concatenate([[((1 - t) ** 2 * (P0 + P1) / 2 + 2 * t * (1 - t) * P1 + t * t * (P1 + P2) / 2) for t in (0, .25, .5, .75)]
                       for P0, P1, P2 in zip(np.roll(BEAK, 1, 0), BEAK, np.roll(BEAK, -1, 0))])          # (its corners rounded)


# the mouth, middle to his left corner: a hook in the middle, a dip, and down at the end
MOUTH_X = np.array([0.0, .010, .024, .040, .049, .056, .064, .076, .088, .097, .102])
MOUTH_Z = np.array([.7190, .7245, .7390, .7500, .7490, .7455, .7520, .7535, .7490, .7395, .7290])


def bare(p):
    """His skull without the beak's own edge: a wedge, narrow in front."""
    ax = np.stack([np.abs(p[:, 0]), p[:, 1], p[:, 2]], 1)
    d = ell((0, -.366, .812), (.127, .120, .097))(p)
    d = smin(d, ell((0, -.356, .752), (.135, .108, .074))(p), .030)                        # wide jowls
    d = smin(d, ell((0, -.446, .776), (.082, .096, .056))(p), .030)                        # the muzzle
    d = smin(d, cone((0, -.440, .835), (0, -.500, .806), .046, .034)(p), .030)             # its bridge
    d = smin(d, ell((0, -.444, .718), (.082, .078, .040))(p), .022)                        # the lower jaw
    d = smin(d, cone((.036, -.496, .764), (.088, -.408, .746), .026, .021)(ax), .020)      # the beak's sides, back to the mouth's corners
    return smin(d, cone((0, -.524, .784), (0, -.5255, .7265), .0215, .0062)(p), .012)        # its hook


def skull(p):
    s = -_outline(p[:, 0], p[:, 2], BEAK)
    x = np.abs(p[:, 0])
    under = np.interp(x, MOUTH_X, MOUTH_Z) - p[:, 2]                                        # (how far below the mouth)
    front = smooth(-.34, -.40, p[:, 1])
    jaw = (.0030 + .0030 * smooth(.030, .0, x)) * smooth(-.0015, .0028, under) * smooth(.070, .004, under) * smooth(.112, .090, x)          # the lower jaw starts behind the beak's edge
    return bare(p) - .0075 * smooth(-.0020, .0040, s) * front + jaw * front


def face_y(x, z, fn=skull):
    """How far forward his face is at (x, z)."""
    x, z = np.broadcast_arrays(np.asarray(x, float), np.asarray(z, float))
    y = np.linspace(-.60, -.25, 240)
    out = np.empty(x.size)
    for i, (a, b) in enumerate(zip(x.ravel(), z.ravel())):
        d = fn(np.stack([np.full(240, a), y, np.full(240, b)], 1).astype(np.float32))
        k = int(np.argmax(d < 0)) if (d < 0).any() else 239
        out[i] = y[k] if k == 0 else y[k - 1] + (y[k] - y[k - 1]) * d[k - 1] / (d[k - 1] - d[k] + 1e-12)
    return out.reshape(x.shape)


MOUTH = np.stack([MOUTH_X, face_y(MOUTH_X, MOUTH_Z), MOUTH_Z], 1)
_x = np.concatenate([np.linspace(0, .092, 30), np.linspace(.0935, .1025, 6)])
_z = np.interp(_x, MOUTH_X, MOUTH_Z)
_z = np.convolve(np.pad(_z, 2, 'edge'), [.1, .2, .4, .2, .1], 'valid') - .0006 - .0050 * np.exp(-(_x / .012) ** 2)          # (under the hook's point, not through it)
LIPS = np.stack([_x, face_y(_x, _z) - .0008, _z], 1)                                       # the line his mouth is cut along
BROWS = [(A(.049, -.4960, .8245), .0182), (A(.070, -.4830, .8365), .0196), (A(.091, -.4580, .8480), .0186), (A(.108, -.4260, .8510), .0145), (A(.118, -.4000, .8440), .0085)]          # inner end to outer, radius
LOOK = unit(A(.42, -1, 0))                                                                  # the way his left eye's opening faces
# the glowing crack on his head: down over the brow to the eye, then from the eye to the corner of his mouth (his left)
HEAD_CRACK = [[(.0505, .8740), (.0540, .8635), (.0625, .8563), (.0690, .8455), (.0705, .8300)],                                                       # (across, up: found from the front)
              [(.088, -.440, .787), (.098, -.424, .777), (.103, -.412, .763), (.113, -.396, .752), (.118, -.386, .742), (.122, -.378, .732)]]


def head_cracks(fn):
    P = np.array(HEAD_CRACK[0])
    P = np.stack([np.interp(np.linspace(0, len(P) - 1, 25), np.arange(len(P)), P[:, i]) for i in (0, 1)], 1)          # (close together: it climbs over the brow)
    return [np.stack([P[:, 0], face_y(P[:, 0], P[:, 1], fn), P[:, 1]], 1), project(fn, np.array(HEAD_CRACK[1], np.float32), 0, 8)[0]]


NECK_A, NECK_B = A(0, -.150, .728), A(0, -.350, .786)
NECK = unit(NECK_B - NECK_A)
NECK_UP = np.cross(A(1, 0, 0), NECK)


def neck_fn(p):
    d = cone(NECK_A, NECK_B, .132, .106)(p)
    q = p - NECK_A
    t = q @ NECK
    a = np.arctan2(np.abs(p[:, 0]), q @ NECK_UP)                                            # (0 on top, pi under his throat)
    ln = .150 + .025 * np.cos(a)
    g = 0
    for i, at in enumerate((.026, .062, .097, .128)):                                       # the wrinkles round it, closer together on top
        w = at + .012 * np.cos(a) + .007 * np.sin(a * 2.3 + i * 1.9) + .004 * np.sin(p[:, 0] * 40 + i * 2)
        x = t - w
        g = g + (.0085 - .0010 * i) * (gauss(x, .0062) - .45 * gauss(x - .014, .009))
    return d + g - .003


def head():
    f = Field((-.17, -.565, .610), (.17, -.045, .925), .0023)
    whole(f, neck_fn)
    f._op(S(skull, f), lambda a, b: smin(a, b, .006))
    for sx, m in SIDES:
        a = lambda p: tuple(np.asarray(p) * m)
        for (p, r), (q, r2) in zip(BROWS, BROWS[1:]):                                       # a low heavy brow, thick as a finger
            f.add(cone(a(p), a(q), r, r2), .0055)
        R = np.stack([np.cross(LOOK, A(0, 0, -1)), LOOK, A(0, 0, 1)], 1) * m[:, None]
        f.cut(ell(a(EYE + LOOK * .026 + A(0, 0, -.003)), (.0350, .022, .0235), R), .005)    # the eyes sit deep under it
        for rx, rz, r in ((.0370, .0262, .0056), (.0478, .0372, .0060), (.0580, .0475, .0044)):          # its thick lower lid, and two bags under that
            t = np.radians(np.linspace(-168, -14, 19))
            P = np.array([EYE + LOOK * .030 + R[:, 0] * m * (rx * np.cos(b)) + A(0, 0, -.003 + rz * np.sin(b)) for b in t])
            P = project(skull, P.astype(np.float32), 0, 10)[0] + LOOK * .0004
            for i in range(18):
                w = np.sin((i + .5) / 18 * np.pi) ** .5
                f.add(cone(a(P[i]), a(P[i + 1]), r * w, r * w), .0022)
        n = A(.0195, 0, .7965)
        n[1] = face_y(n[0], n[2])
        f.cut(ell(a(n + A(0, -.002, 0)), (.0052, .011, .0078), frame(A(.25 * sx, 0, 1))), .003)          # nostrils
        for p, q in zip(LIPS, LIPS[1:]):
            f.cut(cone(a(p), a(q), .0046, .0046), .002)
    for P in head_cracks(f.fn()):
        for i, (p, q) in enumerate(zip(P, P[1:])):
            f.cut(cone(p, q, .0022, .0020), .002)
    return f


# =====================================================================================================================
# Body, arms, legs
# =====================================================================================================================
def form(p):
    """His trunk, under everything he wears on it."""
    d = ell((0, -.080, .600), (.238, .246, .160))(p)
    d = smin(d, ell((0, -.052, .455), (.262, .244, .165))(p), .06)
    return smin(d, ell((0, -.004, .345), (.246, .206, .110))(p), .05)


DELT, BICEP, FORE = SHOULDER + A(.004, -.004, .004), A(.318, -.094, .570), ELBOW + A(-.004, -.012, -.024)
# the glowing cracks on his skin, his left then his right (metres; put on the skin by the sculpt)
SKIN_CRACK = [
    [(.292, -.19, .746), (.298, -.19, .723), (.289, -.19, .707), (.279, -.19, .697), (.276, -.19, .687), (.264, -.19, .658), (.255, -.19, .636)],
    [(-.317, -.19, .732), (-.311, -.19, .716), (-.301, -.19, .706), (-.296, -.19, .696), (-.285, -.19, .680), (-.266, -.19, .654)],
    [(.452, -.045, .524), (.458, -.085, .508), (.462, -.115, .498), (.455, -.148, .486), (.443, -.170, .468)],
    [(-.446, -.100, .545), (-.450, -.120, .522), (-.446, -.140, .505), (-.452, -.150, .485), (-.452, -.165, .465)],
]


def arm(f, m):
    a = lambda p: tuple(np.asarray(p) * m)
    R = np.stack([FWD, PALM, ARM], 1) * m[:, None]
    F = frame(BARREL, (1, 0, 0)) * m[:, None]
    f.add(cone(a((.100, -.045, .640)), a(SHOULDER + A(-.03, .01, -.005)), .092, .080), 0)
    f.add(ell(a((.125, -.080, .738)), (.120, .098, .074)), .030)                            # the thick muscles from neck to shoulder, up under the shell's rim
    f.add(ell(a(DELT), (.088, .096, .088)), .008)                                           # shoulder, upper arm and forearm, each its own mass
    f.add(cone(a(SHOULDER + A(.02, 0, -.04)), a(ELBOW), .066, .072), .012)
    f.add(ell(a(BICEP), (.066, .058, .066)), .006)
    f.add(ell(a(FORE), (.080, .098, .092), F), .007)
    f.add(cone(a(ELBOW + BARREL * .05), a(BRACE), .086, .080), .020)
    f.add(cone(a(BRACE - BARREL * .02), a(WRIST + ARM * .02), .082, .084), .012)
    # the hand
    f.add(ell(a(WRIST + ARM * .052 - PALM * .004), (.094, .062, .078), R), .018)
    f.add(ell(a(WRIST + ARM * .070 + FWD * .044 + PALM * .034), (.036, .030, .050), R), .018)                     # the ball of the thumb
    for n, (_, _, r, _, _) in FINGERS.items():
        k, j, t = finger(n)
        f.add(cone(a(k - ARM * .034 + PALM * .006), a(k), r * .92, r), .012)
        f.add(ell(a(k - PALM * .006), (r * .98, r * .92, r * .80), R), .010)              # a knuckle
        f.add(cone(a(k), a(j), r * .97, r * .93), .005)
        f.add(cone(a(j), a(t), r * .95, r * .76), .006)
    for p, q, r, r2 in ((WRIST + ARM * .018 + FWD * .030, THUMB[0], .040, .037), (THUMB[0], THUMB[1], .037, .0325), (THUMB[1], THUMB[2], .0325, .0265)):
        f.add(cone(a(p), a(q), r, r2), .010)


def grooves(f, m, lines, k=.004):
    """Wrinkles: lines pressed into the skin, deepest in the middle."""
    fn = f.fn()
    for P, r in lines:
        P = project(fn, curve(np.array(P, float), 13) * m, 0, 8)[0]
        for i in range(12):
            w = r * np.sin((i + .5) / 12 * np.pi) ** .6
            f.cut(cone(P[i], P[i + 1], w, w), k)


def oval(c, n, rx, rz, turn=0.0, start=0, end=360, up=(0, 0, 1)):
    """A loop drawn on the plane that looks along n."""
    n = unit(n)
    x = unit(np.cross(up, n))
    y = np.cross(n, x)
    t = np.radians(np.linspace(start, end, 13))
    ct, st = np.cos(np.radians(turn)), np.sin(np.radians(turn))
    u, v = rx * np.cos(t), rz * np.sin(t)
    return [np.asarray(c, float) + x * (a * ct - b * st) + y * (a * st + b * ct) for a, b in zip(u, v)]


ELBOW_AT, ELBOW_N = ELBOW + A(.030, .072, -.030), A(.32, .92, -.05)
KNEE_AT, KNEE_N = A(.222, -.108, .168), A(.36, -.93, .06)


def folds(name):
    """The fine folds of his skin (left side): lines, how strong each is."""
    if name == 'legs':
        return [(oval(KNEE_AT, KNEE_N, rx, rz, -8, a, b), k) for rx, rz, a, b, k in ((.049, .033, 0, 360, .5), (.030, .0125, 8, 172, .9), (.030, .0125, 188, 352, .9), (.020, .0030, 5, 175, .7), (.061, .044, 205, 320, .5))]
    out = [(oval(ELBOW_AT, ELBOW_N, rx, rz, -20, a, b), k) for rx, rz, a, b, k in ((.046, .035, 0, 360, .4), (.030, .016, 8, 172, .9), (.030, .016, 188, 352, .8), (.018, .004, 10, 170, .7))]
    for n in FINGERS:                                                                       # across the backs of the fingers
        k, j, t = finger(n)
        r = FINGERS[n][2]
        w = unit(np.cross(j - k, -PALM))
        for c, dd in ((j, .005), (j, -.005), (k, .025)):
            o = c + unit(t - j if dd > 0 else j - k) * dd - PALM * r
            out.append(([o - w * r * .62 + PALM * r * .25, o + unit(k - j) * .002, o + w * r * .62 + PALM * r * .25], .8))
    o = THUMB[1] - PALM * .030 + FWD * .012
    for dd in (-.024, -.012, .002, .014):
        out.append(([o + ARM * dd - FWD * .020 + PALM * .006, o + ARM * dd, o + ARM * dd + FWD * .018 + PALM * .014], .7))
    return out


def arms():
    f = Field((-.545, -.305, .100), (.545, .110, .800), .0032)
    for sx, m in SIDES:
        arm(f, m)
    f._op(S(lambda p: np.maximum(form(p) + .004, np.maximum(.44 - p[:, 2], p[:, 2] - .765)), f), lambda a, b: smin(a, np.minimum(b, f.far), .010))                    # his chest, between them
    for sx, m in SIDES:
        ls = [([BICEP + A(-.050, -.060, .062), BICEP + A(.0, -.066, .064), BICEP + A(.060, -.050, .046)], .0040), ([BICEP + A(-.03, -.06, -.058), BICEP + A(.03, -.07, -.044), BICEP + A(.07, -.05, -.004)], .0046),
               ([DELT + A(-.080, -.040, -.040), DELT + A(-.086, -.050, .010), DELT + A(-.070, -.046, .050)], .0040), ([DELT + A(-.108, -.05, -.02), DELT + A(-.108, -.06, .03), DELT + A(-.090, -.05, .07)], .0034)]
        grooves(f, m, ls)
    fn = f.fn()
    for P in SKIN_CRACK:
        Q = project(fn, np.array(P), 0, 14)[0]
        for i, (p, q) in enumerate(zip(Q, Q[1:])):
            r = np.interp([i / (len(Q) - 1), (i + 1) / (len(Q) - 1)], [0, .25, .5, .75, 1], [.0026, .0040, .0050, .0034, .0012])
            f.cut(cone(p, q, *r), .002)
    return f


def leg(f, m):
    a = lambda p: tuple(np.asarray(p) * m)
    f.add(cone(a(HIP), a(KNEE), .114, .100), 0)
    f.add(cone(a(KNEE), a(A(.194, .010, .100)), .100, .094), .02)
    f.add(ell(a(KNEE_AT + A(-.009, .026, 0)), (.054, .038, .043)), .010)                    # kneecap
    f.add(cone(a((.190, .018, .165)), a((.198, .036, .095)), .096, .092), .02)               # a calf as thick as the knee
    f.add(ell(a((.204, .008, .052)), (.103, .104, .054)), .040)                             # foot
    for p, q in TOES:
        f.add(cone(a(p - (q - p) * .4 + A(0, 0, .004)), a(p + (q - p) * .42 + A(0, 0, .002)), .042, .038), .008)
    f.add(ell(a((.200, .068, .040)), (.076, .058, .044)), .02)                              # heel


def legs():
    f = Field((-.350, -.160, -.012), (.350, .160, .400), .0032)
    for sx, m in SIDES:
        leg(f, m)
    for sx, m in SIDES:
        ls = []
        for z, r, w in ((.088, .0026, .007), (.108, .0018, .006), (.240, .0024, .006)):       # the ankle's folds
            for t0, t1 in ((-150, -20), (-30, 95), (80, 200)):
                t = np.radians(np.linspace(t0, t1, 7))
                ls.append(([A(.196 + .11 * np.cos(b), .010 + .11 * np.sin(b), z + w * np.sin(b * 2.2 + z * 60)) for b in t], r))
        grooves(f, m, ls, .006)
    f.keep(lambda p: -p[:, 2], .006)
    return f


def tail():
    f = Field((-.075, .030, .085), (.075, .320, .330), .0030)
    P = curve(np.array([(0, .070, .285)] + [tuple(q) for q in TAIL]), 15)
    R = np.interp(np.linspace(0, 1, 15), [0, .35, .7, 1], [.062, .049, .029, .0075])
    for i in range(14):
        f.add(cone(P[i], P[i + 1], R[i], R[i + 1]), .004)
    T = np.gradient(P, axis=0)
    for i in range(3, 13, 2):                                                                # rings, as an old tortoise's
        c, n = P[i], unit(T[i])
        x = A(1, 0, 0)
        y = np.cross(n, x)
        t = np.linspace(0, TAU, 25)
        Q = [c + (x * np.cos(b) + y * np.sin(b)) * (R[i] + .0006) for b in t]
        for p, q in zip(Q, Q[1:]):
            f.cut(cone(p, q, .0013, .0013), .005)
    return f


# =====================================================================================================================
# The chest plate: drawn on its front view (x across, z up)
# =====================================================================================================================
CX = lambda c: c * .000521 - .2657                 # the chest close-up's pixels (1100 x 841) to metres
CZ = lambda c: .7188 - c * .000521
ch = lambda *P: np.array([(CX(x), CZ(y)) for x, y in P])
EDGE = ch((505, 190), (420, 160), (325, 118), (232, 70), (166, 104), (152, 188), (120, 236), (86, 312), (84, 366), (110, 392), (72, 420), (64, 540), (92, 650), (150, 760), (510, 790), (868, 760), (930, 650), (946, 540), (936, 440), (900, 400),
          (930, 352), (922, 300), (884, 224), (858, 190), (852, 114), (786, 70), (690, 118), (590, 160))
_seams = [ch((505, 180), (508, 390), (505, 790)), ch((84, 366), (140, 420), (215, 460), (350, 440), (484, 402), (508, 386)), ch((508, 386), (536, 402), (650, 440), (790, 462), (860, 420), (925, 352)),
          ch((215, 460), (188, 540), (232, 612), (300, 664), (340, 770)), ch((790, 462), (828, 568), (794, 622), (760, 680), (740, 770)), ch((66, 545), (188, 540)), ch((828, 568), (945, 560)),
          ch((150, 190), (205, 242), (262, 206), (312, 168), (324, 116)), ch((858, 192), (780, 258))]
FISSURE = [(ch((326, 116), (310, 170), (256, 214), (230, 243), (206, 236)), (.0042, .0048, .0058, .0086, .0030)), (ch((230, 243), (254, 274), (278, 304)), (.0060, .0034, .0008)),
           (ch((788, 252), (742, 324), (700, 346), (668, 366), (640, 442), (590, 470), (512, 546)), (.0024, .0060, .0056, .0076, .0126, .0062, .0010)),
           (ch((104, 546), (178, 542), (216, 602), (290, 652), (320, 682), (366, 656)), (.0016, .0052, .0056, .0054, .0110, .0014)), (ch((320, 682), (330, 730)), (.0090, .0020)),
           (ch((832, 570), (796, 622), (764, 672)), (.0030, .0040, .0014))]
HAIR = [ch((278, 304), (328, 332), (364, 392)), ch((680, 130), (692, 164), (690, 204)), ch((700, 196), (724, 232), (760, 232), (764, 256)), ch((384, 444), (430, 486), (502, 544)), ch((768, 570), (704, 580), (676, 604), (650, 652)), ch((862, 258), (830, 306), (788, 388)),
        ch((172, 320), (204, 334), (214, 358)), ch((226, 466), (250, 490), (276, 522)), ch((302, 544), (318, 566)), ch((140, 262), (168, 292), (186, 270)), ch((478, 268), (536, 272)), ch((626, 476), (634, 502)), ch((330, 672), (392, 636), (500, 572))]
STITCH = [ch((456, 604), (552, 552)), ch((458, 556), (516, 584)), ch((370, 610), (410, 662)), ch((776, 424), (768, 506))]        # dark stitches, end to end


def seg2(x, z, P, W=None):
    """Metres from a line on the front view (with W: how far inside its width, and that width)."""
    best, wide = np.full(len(x), 9.0 if W is None else -9.0), np.zeros(len(x))
    for i in range(len(P) - 1):
        ax, az = P[i]
        dx, dz = P[i + 1] - P[i]
        t = np.clip(((x - ax) * dx + (z - az) * dz) / max(1e-12, dx * dx + dz * dz), 0, 1)
        d = np.hypot(x - ax - t * dx, z - az - t * dz)
        if W is None:
            best = np.minimum(best, d)
        else:
            w = W[i] + (W[i + 1] - W[i]) * t
            wide = np.where(w - d > best, w, wide)
            best = np.maximum(best, w - d)
    return best if W is None else (best, wide)


def spread_x(p):
    """Across his front as if he were flat: x, a little more towards his sides (the front view foreshortens them)."""
    return p[:, 0]


def plate(p):
    """What the chest plate looks like at a place: metres in from its edge, from its nearest seam, glow and depth of its cracks."""
    x, z = spread_x(p), p[:, 2]
    j = (fbm(np.stack([x * 130, 0 * x, z * 130], 1), 41, 2) - .5) * 2
    rim = -_outline(x + .0012 * j, z + .0009 * j, EDGE)
    seam = np.min([seg2(x + .0012 * j, z + .0009 * j, s) for s in _seams], 0)
    x, z = x + .0028 * j, z + .0020 * j
    glow, deep = np.zeros(len(x)), np.zeros(len(x))
    for P, W in FISSURE:
        k, w = seg2(x, z, P, W)
        s = np.clip(k / np.maximum(1e-5, w), 0, 1)
        glow = np.maximum(glow, s)
        deep = np.maximum(deep, (.004 + 1.1 * w) * np.minimum(1, s * 2.2))
    hair = np.min([seg2(x, z, h) for h in HAIR], 0)
    return dict(rim=rim, seam=seam, glow=glow, deep=deep, hair=hair)


PLATE_UP = .017


def plastron():
    f = Field((-.262, -.392, .285), (.262, -.060, .700), .0028)

    def fn(p):
        m = plate(p)
        e = np.minimum(m['seam'], m['rim'])
        H = PLATE_UP - .0115 * (1 - smooth(0, .0085, m['seam'])) + .0040 * smooth(.012, .050, e) - m['deep'] + .003 * (fbm(p * 22, 43, 3) - .5)
        d = form(p)
        return smax(smax(d - H, -(d + .012), .003), -m['rim'] * .9 + .010 * smooth(-.012, -.026, d - H + .006), .010)
    thin(f, form, fn)
    f.keep(lambda p: p[:, 1] + .060, .004)
    return f


def bridge():
    """The plates that join chest and back, down each side under his arms."""
    f = Field((-.300, -.235, .330), (.300, .180, .560), .0036)

    def fn(p):
        a = np.arctan2(np.abs(p[:, 0]), -(p[:, 1] + .045))
        d, z = form(p), p[:, 2]
        seam = np.min([np.abs(z - .478 - .010 * np.sin(a * 5)), np.abs(z - .418 + .008 * np.sin(a * 4)), np.abs((a - 1.42) * .25)], 0)
        rim = np.minimum(np.minimum(z - .345, .548 - z), (a - .92) * .25)
        H = .010 - .010 * (1 - smooth(0, .010, seam)) + .003 * (fbm(p * 20, 47, 2) - .5)
        return smax(smax(d - H, -(d + .012), .003), -rim, .008)
    thin(f, form, fn)
    return f


# =====================================================================================================================
# Clothes
# =====================================================================================================================
def shorts_fn(p):
    q = np.stack([np.abs(p[:, 0]), p[:, 1], p[:, 2]], 1)
    d = ell((0, -.010, .335), (.262, .222, .112))(p)
    leg_ = cone(HIP + A(.018, -.004, .000), KNEE + A(.026, .002, -.080), .128, .123)(q)
    return smin(d, leg_, .030)


HEM = np.array([(.050, .205), (.0577, .196), (.0863, .143), (.0955, .176), (.1044, .184), (.1217, .163), (.1292, .204), (.1443, .170), (.1608, .214), (.1800, .197), (.1955, .186), (.2020, .240), (.2130, .219),
                (.2245, .238), (.2370, .217), (.2520, .240), (.2640, .213), (.2770, .235), (.2900, .210), (.3030, .236), (.3200, .214)])          # the torn edge in front, read off the picture: across, up


def hem(p):
    """How high the torn hem is, round each leg: lowest at the inside, in ragged points."""
    x, y = np.abs(p[:, 0]) - .196, p[:, 1]
    a = np.arctan2(y, x)                                                                      # 0 outside, -90 front, 180 inside
    base = .200 - .036 * smooth(.2, 1.0, -np.cos(a))
    side_ = np.where(p[:, 0] > 0, 0, .37)
    s = a * 10 / TAU + .30 * np.sin(a * 3 + side_ * 4) + side_
    k = np.floor(s)
    rnd = lambda q: noise(np.stack([k * 3.7 + q, np.where(p[:, 0] > 0, 0, 9.0), 0 * s], 1), 5)
    top = .30 + .40 * rnd(0)                                                                  # (where in each tear its highest place is)
    t = s - k
    t = np.where(t < top, t / top, (1 - t) / (1 - top))
    small = np.abs((s * 3.3 + rnd(3.1)) % 1 - .5) * 2                                          # (little tears in the big ones)
    back = base - .014 + .046 * t * (.50 + .85 * rnd(1.9)) + .010 * small * (.3 + rnd(5.3))
    j = .0014 * (noise(np.stack([p[:, 0] * 160, 0 * s, 0 * s], 1), 53) - .5) * 2
    front = np.interp(np.abs(p[:, 0]) + j, HEM[:, 0], HEM[:, 1])
    k = smooth(-.01, -.06, y)
    return back * (1 - k) + front * k


def shorts():
    f = Field((-.340, -.265, .120), (.340, .270, .440), .0029)

    def fn(p):
        q = np.stack([np.abs(p[:, 0]), p[:, 1], p[:, 2]], 1)
        d = shorts_fn(p)
        a = np.arctan2(q[:, 0] - .10, -(p[:, 1] + .02))
        r = np.hypot(q[:, 0] - .02, p[:, 2] - .215)
        d = d - .0042 * np.sin(np.arctan2(p[:, 2] - .215, q[:, 0] - .02) * 7 + r * 16) * smooth(.03, .08, r) * smooth(.24, .15, r)          # folds pulling out from the crotch
        d = d - .0030 * np.sin(p[:, 2] * 85 + 3 * np.sin(a * 2)) * smooth(.24, .19, p[:, 2]) - .003 * (fbm(p * 18, 51, 2) - .5)
        fly = gauss(p[:, 0] - .004, .0026) * (p[:, 1] < -.05) * (p[:, 2] < .30)
        flap = np.maximum(np.abs(p[:, 0] - .022) - .017, np.abs(p[:, 2] - .272) - .026)                                        # the pocket's flap in front
        d = d + .0026 * fly - .0024 * smooth(.001, -.001, flap) * (p[:, 1] < -.05) + .0020 * gauss(np.abs(p[:, 0] * 0 + p[:, 1] + .01) - .0, .0026) * (q[:, 0] > .2)
        d = smax(d, -(d + .0075), .002)                                                       # cloth: thin, and open below
        d = smax(d, (hem(p) - p[:, 2]) * .8, .0015)
        d = smax(d, p[:, 2] - .398, .003)
        return d
    whole(f, fn)
    return f


def belt_z(a):
    """The strap's middle, all round: dips under his belly (a: 0 in front, to his left +)."""
    return .3520 - .0230 * smooth(.95, .0, np.abs(a)) + .012 * smooth(1.2, 2.6, np.abs(a))


def body_at(a, z, lift, fn=None):
    """A place on the trunk (and what covers it) at an angle round it."""
    fn = fn or (lambda p: np.minimum(np.minimum(form(p) - np.where(p[:, 1] < -.08, PLATE_UP, .008), shorts_fn(p)), 9))
    d = np.stack([np.sin(a), -np.cos(a), 0 * a], 1)
    base = np.stack([0 * a, 0 * a - .03, z], 1)
    lo, hi = np.zeros(len(a)), np.full(len(a), .40)
    for _ in range(26):
        m = (lo + hi) / 2
        ins = fn((base + d * m[:, None]).astype(np.float32)) < 0
        lo, hi = np.where(ins, m, lo), np.where(ins, hi, m)
    return base + d * (lo + lift)[:, None], d


def ribbon(P, N, W, t=.0055, rag=0.0, seed=0, bow=0.15, torn=0.0):
    """A strip of worn cloth along P: half width W at each point, edges nicked, thick enough to see."""
    P, N, W = np.asarray(P, float), np.asarray(N, float), np.broadcast_to(np.asarray(W, float), (len(P),))
    T = np.gradient(P, axis=0)
    T /= np.linalg.norm(T, axis=1, keepdims=True)
    B = np.cross(T, N)
    B /= np.linalg.norm(B, axis=1, keepdims=True)
    n, c = len(P), np.linspace(-1, 1, 7)
    rng = np.random.default_rng(seed)
    up, dn = 1 + rag * rng.uniform(-1, .4, n), 1 + rag * rng.uniform(-1, .4, n)
    g = np.stack([P + B * (np.where(x > 0, up, dn) * W * x)[:, None] - N * (bow * W * x * x)[:, None] for x in c], 1)
    g[-1] += T[-1] * (torn * np.array([1.0, -.25, .55, -.8, .7, -.35, 1.1]))[:, None]              # (its end torn into points)
    h = Hard()
    h.sheet(g, t, .3)
    return h.out()


def strap():
    """The waist strap, all the way round."""
    a = np.linspace(-np.pi, np.pi, 96, endpoint=False)
    z = belt_z(a)
    rows = []
    rng = np.random.default_rng(4)
    nick = lambda: np.where(rng.uniform(size=96) < .16, rng.uniform(.10, .34, 96), rng.uniform(0, .07, 96))
    wide = .0245 + .0080 * smooth(.7, 1.3, np.abs(a))
    hu, hd = wide * (1 - nick()), wide * (1 - nick())
    for x, lift in ((-1, .0015), (-.82, .0070), (-.4, .0092), (0, .0098), (.4, .0092), (.82, .0070), (1, .0015)):
        rows.append(body_at(a, z + np.where(x > 0, hu, hd) * x, .0 + lift)[0])
    g = np.array(rows)                                                                       # 7 x 96
    inn = np.array([body_at(a, z + np.where(x > 0, hu, hd) * x, -.006)[0] for x in (-1, 1)])
    v = np.concatenate([g.reshape(-1, 3), inn.reshape(-1, 3)])
    f = []
    for i in range(6):
        for j in range(96):
            k = (j + 1) % 96
            f.append([i * 96 + j, i * 96 + k, (i + 1) * 96 + k, (i + 1) * 96 + j])
    for j in range(96):
        k = (j + 1) % 96
        f += [[7 * 96 + j, 7 * 96 + k, k, j], [6 * 96 + j, 6 * 96 + k, 8 * 96 + k, 8 * 96 + j]]
    return v, f


def knot():
    """The loop the strap is pulled through, and its two ends."""
    c = KNOT
    n = unit(A(.22, -1, .05))
    out = []
    t = np.linspace(-1, 1, 11)
    P = np.stack([c[0] + .004 * t, c[1] - .016 * np.cos(t * np.pi / 2) ** .7 + .016 * np.abs(t) ** 3, c[2] + .0345 * t], 1)
    out.append(ribbon(P, np.tile(n, (11, 1)), .0215 * (1 - .12 * np.abs(t) ** 2), .0085, .05, 11, .35))
    P = curve(np.array([c + A(.0, .004, .012)] + [tuple(q) for q in STRAP_A]), 15)
    out.append(ribbon(P, np.tile(unit(A(.12, -1, .12)), (15, 1)), np.interp(np.linspace(0, 1, 15), [0, .2, 1], [.013, .0175, .0215]), .0060, .10, 12, .22, .0105))
    P = curve(np.array([c + A(.012, .002, .010)] + [tuple(q) for q in STRAP_B]), 13)
    out.append(ribbon(P, np.tile(unit(A(-.02, -1, .18)), (13, 1)), np.interp(np.linspace(0, 1, 13), [0, .25, 1], [.011, .0185, .0215]), .0060, .10, 13, .22, .0105))
    return out


# =====================================================================================================================
# Braces
# =====================================================================================================================
BF = np.stack([unit(A(1, 0, 0) - BARREL * BARREL[0]), np.zeros(3), BARREL], 1)          # x: out from his body, y: behind, z: down the arm
BF[:, 1] = np.cross(BF[:, 2], BF[:, 0])
BR_R, BR_H = .1065, .0560                                                                # outside radius, half its height


def brace_at(p):
    """Height down the arm from the brace's middle, distance from its axis, angle round it (0 outside, + to the front)."""
    q = (np.asarray(p, float) - BRACE) @ BF
    return q[:, 2], np.hypot(q[:, 0], q[:, 1]), np.arctan2(-q[:, 1], q[:, 0])


# round the metal, a step of 45 degrees each: round, square, crystal, crystal, crystal, round, square, crystal; degrees from outside, + to the back
GEMS = [(-46, .001), (-2, -.001), (41, .001), (180, .0)]
STUDS = [(-90, 'square'), (-134, 'round'), (86, 'round'), (131, 'square')]
_nick = [(38, -1, 0.0060, 0.0099), (74, -1, 0.0044, 0.0074), (100, -1, 0.0055, 0.0062), (-24, -1, 0.0050, 0.0112), (60, 1, 0.0050, 0.0074), (106, 1, 0.0066, 0.0056), (10, 1, 0.0039, 0.0074), (-60, 1, 0.0055, 0.0087), (150, 1, 0.0050, 0.0074), (-120, -1, 0.0055, 0.0074), (172, -1, 0.0044, 0.0062)]


def brace():
    f = Field(BRACE - .150, BRACE + .150, .0028)

    def fn(p):
        t, r, a = brace_at(p)
        out = BR_R + .0030 * (t / BR_H) ** 2 + .0007 * smooth(.048, .051, np.abs(t))          # a plain band, hardly flared
        d = smax(smax(r - out, .0905 - r, .003), np.abs(t) - BR_H, .004)
        for deg, sg, w, h in _nick:                                                             # chips out of its edges
            da = (a - np.radians(deg) + np.pi) % TAU - np.pi
            d = smax(d, -((np.abs(da) * .108 + .9 * (BR_H - t * sg) * w / h) - w) * .7, .0015)
        for deg, h in GEMS:                                                                     # each diamond sits in a shallow bed
            da = ((a - np.radians(deg) + np.pi) % TAU - np.pi) * .110
            d = d + .0026 * smooth(.0265, .0235, np.abs(da) * 1.12 + np.abs(t - h) * .84)
        return d + .0012 * (fbm(p * 55, 61, 3) - .5)
    return whole(f, fn)


def on_brace(deg, h, lift=0.0):
    a = np.radians(deg)
    n = BF @ A(np.cos(a), -np.sin(a), 0)
    r = BR_R + .0030 * (h / BR_H) ** 2 + lift
    return BRACE + n * r + BARREL * h, np.stack([np.cross(BARREL, n), n, BARREL], 1)           # x: round, y: out, z: down the arm


def diamond(h, c, R, w, t, up, foot=.004, narrow=.96):
    """A four-sided point: w half across, t half along, up high."""
    a = [(w, 0), (0, t), (-w, 0), (0, -t)]
    v = [c + R @ A(x * narrow, -foot, z * narrow) for x, z in a] + [c + R @ A(x, .003, z) for x, z in a] + [c + R @ A(0, up, 0)]
    f = [[0, 1, 2, 3]] + [[i, (i + 1) % 4, 4 + (i + 1) % 4, 4 + i] for i in range(4)] + [[4 + i, 4 + (i + 1) % 4, 8] for i in range(4)]
    n = np.cross(v[5] - v[4], v[8] - v[4])
    f = f if n @ R[:, 1] > 0 else [q[::-1] for q in f]
    h.put(np.array(v), f)


# =====================================================================================================================
def nails():
    f = Field((-.545, -.305, -.012), (.545, .110, .340), .0026)
    for sx, m in SIDES:
        a = lambda p: tuple(np.asarray(p) * m)
        for n in FINGERS:
            k, j, t = finger(n)
            r, d = FINGERS[n][2], unit(t - j)
            o = unit(-PALM - d * (d @ -PALM))
            R = np.stack([np.cross(d, o), o, d], 1) * m[:, None]
            f.add(ell(a(t + d * r * .30 + o * r * .30), (r * .66, r * .52, r * .84), R), 0)
        d = unit(THUMB[2] - THUMB[1])
        o = unit(-PALM * .9 + FWD * .5)
        o = unit(o - d * (d @ o))
        R = np.stack([np.cross(d, o), o, d], 1) * m[:, None]
        f.add(ell(a(THUMB[2] + d * .012 + o * .0085), (.0210, .0165, .0260), R), 0)
        for p, q in TOES:                                                                       # thick blunt toenails
            d = unit((q - p) * A(1, 1, 0))
            R = np.stack([np.cross(d, A(0, 0, 1)), d, A(0, 0, 1)], 1) * m[:, None]
            big = 1.0 if p[0] < .25 else .92
            f.add(ell(a(p * A(1, 1, 0) + d * .034 + A(0, 0, .0120)), (.0290 * big, .0440, .0410 * big), R), 0)
    f.keep(lambda p: .0015 - p[:, 2], .004)
    return f


FIELDS = dict(head=head, arms=arms, legs=legs, tail=tail, plastron=plastron, bridge=bridge, shorts=shorts, nails=nails, brace=brace, shell=shell.field)


@functools.lru_cache(None)
def field(name):
    """A sculpted part's own shape, kept: the paint reads its creases from it. (SCULPT_CACHE: a folder of shapes already worked out, fields.py)"""
    at = os.path.join(os.environ.get('SCULPT_CACHE', ''), name + '.npz')
    if 'SCULPT_CACHE' in os.environ and os.path.exists(at):
        z = np.load(at)
        f = Field(z['lo'], z['lo'], float(z['vox']))
        f.d, f.n = z['d'], np.array(z['d'].shape)
        return f
    return FIELDS[name]()


# =====================================================================================================================
def parts():
    out = []

    def soft(name, painter, tris, w, src=None, m=None):
        v, q = field(src or name).mesh()
        q = q.tolist()
        out.append((name, painter, v if m is None else v * m, q if m is None or m[0] > 0 else [x[::-1] for x in q], tris, w))

    def hard(name, painter, h, w):
        v, q = h.out() if isinstance(h, Hard) else h
        out.append((name, painter, v, q, None, w))

    soft('head', 'head', 11500, 'head')
    soft('arms', 'arms', 12500, 'arms')
    soft('legs', 'legs', 5200, 'legs')
    soft('tail', 'tail', 900, 'tail')
    soft('shell', 'shell', 21000, 'shell')
    soft('plastron', 'plastron', 6200, 'chest')
    soft('bridge', 'bridge', 1500, 'chest')
    soft('shorts', 'shorts', 8200, 'shorts')
    soft('nails', 'nails', 3000, 'nails')
    for s, m in (('.l', A(1, 1, 1)), ('.r', MIRROR)):
        soft('brace' + s, 'brace', 3600, 'lowerarm' + s, 'brace', m)
        g, st = Hard(), Hard()
        for deg, h in GEMS:
            c, R = on_brace(deg, h, -.002)
            diamond(g, c, R, .0215, .0285, .0185, .046, .62)                       # (rooted deep in the arm, so growing pushes them out)
        for deg, k in STUDS:
            c, R = on_brace(deg, 0, -.001)
            if k == 'square':
                diamond(st, c, R, .0205, .0225, .0125)
            else:
                st.tube([(.0160, -.004), (.0155, .003), (.0105, .0090), (0, .0120)], c, np.stack([R[:, 2], R[:, 0], R[:, 1]], 1), 6)
        for n, h, w in (('gems', g, 'gems' + s), ('studs', st, 'lowerarm' + s)):
            v, q = h.out()
            hard(n + s, 'gem' if n == 'gems' else 'stud', (v * m, q if m[0] > 0 else [x[::-1] for x in q]), w)
    hard('strap', 'strap', strap(), 'hips')
    for (n, w), k in zip((('knot', 'hips'), ('strap_a', 'strap_a'), ('strap_b', 'strap_b')), knot()):
        hard(n, 'strap', k, w)
    h = Hard()                                                                                  # stitches: bars of dark cord over the seams
    for P in STITCH:
        a, b = P
        t = np.linspace(-.06, 1.06, 5)
        q = np.stack([a[0] + (b[0] - a[0]) * t, np.full(5, -.40), a[1] + (b[1] - a[1]) * t], 1)
        q[:, 1] = face_y(q[:, 0], q[:, 2], lambda p: form(p) - PLATE_UP - .002)
        nr = np.tile(unit(grad(lambda p: form(p), q[2:3])[0]), (5, 1))
        q = q + nr * np.array([-.006, .0030, .0036, .0030, -.006])[:, None]
        v, fc = ribbon(q, nr, .0058, .0068, .05, 3, .5)
        h.put(v, fc)
    hard('stitches', 'stitch', h, 'chest')
    h = Hard()
    for sx, m in SIDES:
        a = np.linspace(0, np.pi * .62, 9)
        h.tube([(EYE_R * np.sin(t), EYE_R * np.cos(t)) for t in a], EYE * m, frame(unit(A(.16 * sx, -1, 0))), 18)
    hard('eyes', 'eyes', h, 'head')
    for g in GROWTHS + ('crystal_brow',) + crystals.FRONT:
        h = Hard()
        for c in crystals.of(g):
            h.put(*c.mesh())
        hard(g, 'crystal', h, g)
    return out
