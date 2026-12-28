"""Maverick's meshes: each part is (name, painter, vertices, faces, triangles to keep, weight rule). His bird's body is here; what he wears and
carries is in outfit.py."""
import functools
import os

import numpy as np

import outfit
from anatomy import *
from forms import curve
from sdf import *
from shapes import *

EXTRA_TEXTURE = 1024
line = lambda pts, n=60: (lambda c: (c[:, 0], c[:, 1]))(curve(np.array(pts, float), n))

# =====================================================================================================================
# Beak, read off the side view: y (forward is -) against height, and the top view's half width
# =====================================================================================================================
_ml = line([(-.345, .712), (-.326, .723), (-.310, .7345), (-.275, .7430), (-.2366, .7500), (-.200, .7520), (-.160, .7530), (-.120, .7555), (-.083, .7625), (-.050, .7705), (-.0215, .7795), (.000, .7895), (.018, .8010), (.032, .8080)])
_wd = line([(-.334, -.012), (-.326, .014), (-.314, .032), (-.294, .050), (-.265, .063), (-.215, .075), (-.155, .086), (-.095, .099), (-.045, .114), (-.005, .1285), (.020, .1360), (.040, .1390)])
_tp = line([(-.338, .712), (-.335, .736), (-.326, .7600), (-.306, .7815), (-.275, .7910), (-.2366, .7930), (-.190, .7915), (-.150, .7985), (-.120, .8095), (-.095, .8175), (-.060, .8210), (.030, .8230)])
_lo = line([(-.305, .7300), (-.302, .7100), (-.295, .6850), (-.284, .6560), (-.265, .6260), (-.235, .6010), (-.190, .5850), (-.150, .5920), (-.115, .6160), (-.083, .6530), (-.045, .7060), (-.022, .7400), (-.004, .7620), (.012, .7760), (.026, .7850)])
ML = lambda y: np.interp(y, *_ml)              # how high his mouth's line is
WD = lambda y: np.interp(y, *_wd)              # how wide the beak is there (half)
TP = lambda y: np.interp(y, *_tp)              # the top of the beak
LO = lambda y: np.interp(y, *_lo)              # the bottom of the pouch
# where the beak ends on his face, seen from in front: across, up. A peak between the brows, down under each eye, up to the corner of the smile
_edge = line([(0, .8200), (.010, .8165), (.020, .8040), (.031, .7900), (.046, .7830), (.070, .7830), (.095, .7880), (.118, .7965), (.134, .8060), (.150, .8100)])
EDGE = lambda x: np.interp(x, *_edge)
CORNER = A(.1330, .0120, .7940)


def beak_top(p):
    x, y, z = np.abs(p[:, 0]), p[:, 1], p[:, 2]
    w, m = WD(y), ML(y)
    u = np.clip(x / np.maximum(w, .004), 0, 1)
    lip = .0175 - .0055 * smooth(-.20, -.31, y)
    t = m + lip + np.maximum(.002, TP(y) - m - lip) * np.cos(u * np.pi / 2) ** .92
    d = smax((z - t) * .80, (x - w) * .92, .014)
    return smax(d, (m - .0008 - z), .0060)


def brim(p):
    """His skull with the lids swelling over the eyes."""
    q = np.stack([np.abs(p[:, 0]), p[:, 1], p[:, 2]], 1) - EYE.astype(np.float32)
    return smin(skull(p), np.linalg.norm(q, axis=1) - EYE_R - .0055, .014)


def beak(p):
    """The upper beak with its hook, and the part of it that wraps his face to the corners of the smile."""
    ax = np.stack([np.abs(p[:, 0]), p[:, 1], p[:, 2]], 1)
    x, y, z = ax.T
    d = beak_top(p)
    d = smin(d, ell((0, -.308, .7530), (.0310, .0215, .0260))(p), .016)                               # the nail at its end
    d = smin(d, cone((0, -.3090, .7530), (0, -.3265, .7135), .0230, .0055)(p), .014)
    m = smax(brim(p) - .0085, z - EDGE(x) - .0025, .0060)                                             # the mask
    m = smax(m, ML(y) - .0010 - z, .0060)
    m = smax(m, y - .0220, .006)
    d = smin(d, m, .020)
    d = smin(d, ell(CORNER, (.0150, .0185, .0160))(ax), .009)                                            # the plump corner of his smile, all round the end of his mouth
    return d


def pouch_eq(p, grow=0.0):
    x, y, z = np.abs(p[:, 0]), p[:, 1], p[:, 2]
    L, b, w = ML(y), LO(y), WD(y) - .0055
    h = np.maximum(.004, L - b)
    w = w * np.sqrt(np.clip(1 - np.clip(1 - (y + .3060) / .0600, 0, 1) ** 2, .02, 1))
    s = (L - z) / h
    swell = 1 + (.36 * smooth(-.010, -.120, y) * smooth(-.312, -.250, y)) * np.sin(np.pi * np.clip(s * .92 + .04, 0, 1)) ** 1.0 * (1 - .25 * s)
    w = np.maximum(.004, w * swell)
    return np.maximum(((x / w) ** 2.35 + np.maximum(s, 0) ** 2.6 - 1) * np.minimum(w, .06) * .5, -.3066 - y)


NOSTRIL = A(.0170, -.1220, .8040)


def lips(y, x=None):
    """Points of the mouth's line, his left side, back to front."""
    return np.stack([WD(y), y, ML(y)], 1)


# =====================================================================================================================
# Head
# =====================================================================================================================
GAZE = unit(A(.03, -1, -.075))                                                                       # the way he looks
LOOK = unit(A(.44, -1, -.02))                                                                          # the way his left eye's opening faces
_ball = lambda p: np.minimum(np.linalg.norm(p - EYE, axis=1), np.linalg.norm(p - EYE * MIRROR, axis=1)) - EYE_R
_face = lambda p: np.minimum(skull(p), _ball(p))
# the brow: across, up, how thick, how far proud of the face; from its heavy inner end to the tail that hooks down
BROW = [(.0265, .8230, .0114, .0085), (.0410, .8300, .0118, .0105), (.0600, .8385, .0112, .0110), (.0800, .8495, .0105, .0105), (.0985, .8570, .0094, .0092), (.1120, .8565, .0080, .0068), (.1190, .8485, .0056, .0035)]
# the opening of his eye: how far round the ball from straight ahead (degrees), and up
SLIT = np.array([(-32, -.0060), (-12, .0010), (14, .0105), (36, .0190), (52, .0250), (64, .0225), (70, .0090), (64, -.0060), (50, -.0160), (30, -.0230), (8, -.0245), (-12, -.0205), (-26, -.0130)]) * [np.pi / 180 * EYE_R, 1]


def slit(p):
    """Metres from the edge of his eyes' openings, negative in them: round behind and below, cut off straight by the brow."""
    q = np.stack([np.abs(p[:, 0]), p[:, 1], p[:, 2]], 1) - EYE
    return outline(np.arctan2(q[:, 0], -q[:, 1]) * EYE_R, q[:, 2], SLIT)


@functools.lru_cache(None)
def brow_line():
    b = curve(np.array(BROW), 26)
    P = front(_face, b[:, 0], b[:, 1])
    P[:, 1] = np.convolve(np.pad(P[:, 1], 3, 'edge'), np.ones(7) / 7, 'valid')
    n = unit(A(.45, -1, .12))
    return P + n * b[:, 3:4], b[:, 2]


def head():
    f = Field((-.168, -.170, .560), (.168, .165, .945), .0021, far=.022)
    whole(f, neck_fn)
    f._op(S(brim, f), lambda a, b: smin(a, b, .030))
    for a, b, r0, r1 in (((-.004, .030, .890), (-.021, .052, .934), .046, .021), ((-.020, .050, .880), (-.068, .096, .918), .050, .024), ((-.030, .070, .845), (-.070, .098, .850), .050, .019)):
        f.add(cone(a, b, r0, r1), .030)                                                                  # the crown sweeps up into his crest
    P, R = brow_line()
    for sx, m in SIDES:
        a = lambda p: tuple(np.asarray(p) * m)
        f.cut(Shape(lambda p: slit(p).astype(np.float32), EYE * m - .060, EYE * m + .060), .0030)
        f.cut(Shape(lambda p, c=(EYE * m).astype(np.float32): np.linalg.norm(p - c, axis=1) - EYE_R - .0006, EYE * m - .05, EYE * m + .05), 0)
        for i in range(len(P) - 1):
            f.add(cone(a(P[i]), a(P[i + 1]), R[i], R[i + 1]), .0030)
    f.cut(Shape(lambda p: beak(p) + .0050, (-.16, -.34, .70), (.16, .03, .83)), .001)                      # (nothing of the head inside the beak, or the bag)
    f._op(S(lambda p: np.maximum(pouch_field().fn()(p) + .0050, p[:, 2] - ML(p[:, 1]) + .001), f), lambda a, b: smax(a, -b, .001), 0)
    return f


def top_beak():
    f = Field((-.158, -.345, .696), (.158, .034, .826), .0019)
    whole(f, beak)
    k = np.ones(9) / 9                                                                                  # one smooth sweep from the bill out to his cheeks
    d = f.d
    for i in (0, 1, 2) * 3:
        d = np.apply_along_axis(lambda v: np.convolve(np.pad(v, 4, 'edge'), k, 'valid'), i, d)
    X, Y = np.abs(f.lo[0] + f.vox * np.arange(f.n[0])), f.lo[1] + f.vox * np.arange(f.n[1])
    w = (smooth(.028, .048, X) * smooth(.125, .108, X))[:, None, None] * (smooth(-.190, -.150, Y) * smooth(-.010, -.030, Y))[None, :, None]
    f.d = (f.d * (1 - w) + (d - .0012) * w).astype(np.float32)
    L = curve(lips(np.linspace(.010, -.300, 24)), 50)
    for sx, m in SIDES:
        Q = L * m + A(-.0040 * sx, 0, .0072)
        r = np.interp(np.linspace(0, 1, 50), [0, .1, .6, 1], [.0072, .0074, .0072, .0040])
        for i in range(49):                                                                              # the rolled edge along his mouth
            f.add(cone(Q[i], Q[i + 1], r[i], r[i + 1]), .0080)
        c = NOSTRIL * m
        f.cut(cone(c, c + A(.0030 * sx, .0080, .0010), .0036, .0016), .0025)                              # nostrils
        ys = np.linspace(-.012, .0100, 8)
        G = np.stack([WD(ys) + .0085, ys, ML(ys) - .0006], 1) * m
        G = project(f.fn(), G, 0, 8)[0]
        for i in range(7):                                                                               # the line of his mouth runs on into the corner
            f.cut(cone(G[i], G[i + 1], .0034 - .0002 * i, .0032 - .0002 * i), .0030)
    # hollow underneath: the roof of his mouth
    def roof(p):
        x, y, z = np.abs(p[:, 0]), p[:, 1], p[:, 2]
        w = WD(y) - .013
        return np.maximum((z - ML(y) - .0125 * np.clip(1 - (x / np.maximum(w, .004)) ** 2, 0, 1)) * .8, np.maximum(x - w, np.maximum(y - .02, -.292 - y)))
    f._op(S(roof, f), lambda a, b: smax(a, -b, .004), 0)

    def sockets(p):                                                                                       # the roof bulges under his eyes, so they can't be seen from inside
        r = np.linalg.norm(np.stack([np.abs(p[:, 0]), p[:, 1], p[:, 2]], 1) - EYE, axis=1) - EYE_R
        return smax(np.abs(r - .0032) - .0018, p[:, 2] - ML(p[:, 1]) - .0150, .001)
    f._op(S(sockets, f), lambda a, b: smin(a, b, .002), 0)
    return f


POUCH_BOX = (-.158, -.330, .560), (.158, .040, .815)


@functools.lru_cache(None)
def pouch_field():
    f = Field(*POUCH_BOX, .0021)
    f.d = implicit(f, pouch_eq)
    return f


def lower_beak():
    """The bag: a thin skin round the pouch, its rim rolled where it meets the beak."""
    f = Field(*POUCH_BOX, .0021)
    d = pouch_field().d
    ax = [f.lo[i] + f.vox * np.arange(f.n[i], dtype=np.float32) for i in range(3)]
    g = np.stack(np.meshgrid(*ax, indexing='ij'), -1).reshape(-1, 3)
    top = (g[:, 2] - ML(g[:, 1]) - .0070).reshape(f.n)
    f.d = np.clip(smax(smax(d, -(d + .0070), .002), top, .0035), -f.far, f.far).astype(np.float32)
    ys = np.linspace(.016, -.3020, 46)
    tip = np.sqrt(np.clip(1 - np.clip(1 - (ys + .3060) / .0600, 0, 1) ** 2, .02, 1))
    for sx, m in SIDES:
        P = np.stack([np.maximum(0, (WD(ys) - .0100) * tip), ys, ML(ys) - .0074], 1) * m
        r = np.interp(np.linspace(0, 1, 46), [0, .12, .8, 1], [.0060, .0062, .0056, .0050])
        for i in range(45):
            f.add(cone(P[i], P[i + 1], r[i], r[i + 1]), .0060)
    def cheek(p):                                                                                        # behind, it wraps his jaw as far as the corners
        y, z = p[:, 1], p[:, 2]
        s = smin(brim(p), neck_fn(p), .030)
        d = smax(smax(smax(s - .0080 + .0040 * smooth(-.012, .008, y), -(s + .001), .001), LO(y) - z, .003), y - .0140, .004)
        return smax(d, z - np.minimum(ML(y), CORNER[2]) + .0012, .003)
    f._op(S(cheek, f), lambda a, b: smin(a, b, .008), 0)
    return f


def inner(p):
    """Inside the bag (negative)?"""
    return pouch_field().fn()(p) + .0040


def tongue_fn(p):
    x, y, z = np.abs(p[:, 0]), p[:, 1], p[:, 2]
    d = ell((0, -.118, .690), (.064, .125, .036), frame(A(0, -.06, 1)))(p)
    return d + .0065 * bump(p[:, 0], .0075) * smooth(-.240, -.17, y) - .003 * bump(x - .026, .016)


def tongue():
    f = Field((-.080, -.262, .630), (.080, .020, .750), .0026)
    return whole(f, lambda p: smax(tongue_fn(p), pouch_field().fn()(p) + .0090, .003))


def throat():
    """What shows behind the tongue when his beak is wide open: a dark hollow closing off the back of the pouch."""
    f = Field((-.128, -.075, .640), (.128, .050, .812), .0028)

    return whole(f, lambda p: smax(ell((0, -.014, .772), (.112, .034, .026))(p), np.minimum(skull(p), pouch_field().fn()(p)) + .0040, .004))


def eyes():
    from solid import Hard
    h = Hard()
    for sx, m in SIDES:
        t = np.linspace(0, np.pi * .72, 13)
        h.tube([(EYE_R * np.sin(b), EYE_R * np.cos(b)) for b in t], EYE * m, frame(LOOK * m), 28)
    return h


# =====================================================================================================================
# Trunk, legs and feet
# =====================================================================================================================
TUFTS = [((-.078, .480), (-.070, .3960), .034), ((-.050, .485), (-.036, .4080), .036), ((-.018, .500), (.0070, .4240), .036), ((.012, .520), (.0290, .4480), .032), ((.034, .540), (.0480, .4700), .030),
         ((.056, .560), (.0700, .4930), .030), ((.078, .580), (.0900, .5150), .028),
         ((-.030, .575), (-.034, .478), .030), ((.004, .580), (.0060, .4880), .030), ((.030, .600), (.0400, .5180), .028), ((-.060, .590), (-.068, .505), .032),
         ((-.012, .625), (-.0140, .5460), .030), ((.020, .640), (.0240, .5700), .028), ((.056, .620), (.0640, .5500), .030), ((-.045, .640), (-.0500, .5650), .030)]


def chest():
    f = Field((-.140, -.200, .385), (.140, .000, .680), .0023, far=.022)

    def fn(p):
        x, z = p[:, 0], p[:, 2]
        lo = np.interp(x, [-.12, -.03, .02, .07, .12], [.418, .432, .468, .520, .550])
        return smax(shell(smin(form(p) - .0045, neck_fn(p) - .003, .02) + .0120 * smooth(.615, .668, z), .010), lo - z, .004)
    thin(f, form, fn, .05)
    under = lambda p: smin(form(p), neck_fn(p), .02)
    for (ax, az), (bx, bz), w in TUFTS:                                                                # breast feathers, the lower ones first
        P = front(under, np.linspace(ax, bx, 6), np.linspace(az, bz, 6))
        n = A(ax * 2.5, -1, .10)
        P = P + unit(n) * np.linspace(.0010, .0052, 6)[:, None]
        f.add(leaf(P, w, .0048, .0060, n, ([0, .3, .55, .8, .93, 1], [.75, 1, .92, .55, .25, .05]), 14), .0012)
    f.keep(lambda p: p[:, 1] + .030, .003)
    f.keep(lambda p: np.abs(p[:, 0]) - np.interp(p[:, 2], [.40, .54, .60], [.080, .084, .140]), .003)       # (its edges lie under the jacket)
    return f


def shirt():
    f = Field((-.135, -.185, .320), (.135, -.020, .580), .0034)
    thin(f, form, lambda p: shell(form(p), .008))
    f.keep(lambda p: p[:, 1] + .045, .002)
    return f


def leg(f, m):
    a = lambda p: tuple(np.asarray(p) * m)
    up, an = A(.126, .010, .205), ANKLE
    f.add(cone(a(up), a(an + A(0, 0, .030)), .0450, .0400), 0)
    f.add(cone(a(an + A(0, 0, .030)), a(A(.139, .026, .052)), .0395, .0450), .010)
    f.add(ell(a((.1400, .024, .0900)), (.0440, .0460, .0110)), .0080)                                   # the fold where shin meets foot
    f.add(ell(a((.1460, -.010, .0400)), (.0620, .0800, .0460)), .030)
    f.add(ell(a((.134, .056, .040)), (.0560, .0560, .0460)), .030)                                      # the heel, one mass with the ankle
    for n, (p, q) in TOES.items():                                                                      # fat toes, flat underneath
        r0, r1 = .0430, .0245
        o = A(.146, -.004, .034)
        f.add(cone(a(o), a(p), .0430, r0), .024)
        f.add(squash(p * m, q * m, r0, r1, (A(0, 0, 1), .80)), .016)
        f.add(cone(a(A(.143, .012, .064)), a(p + (q - p) * .45 + A(0, 0, .001)), .0360, .0270), .022)
    for i, j in (('in', 'mid'), ('mid', 'out')):                                                        # the web between them
        (p0, p1), (q0, q1) = TOES[i], TOES[j]
        for t in (.12, .36, .60):
            u, v = p0 + (p1 - p0) * t, q0 + (q1 - q0) * t
            f.add(cone(a(u * A(1, 1, 0) + A(0, 0, .0170)), a(v * A(1, 1, 0) + A(0, 0, .0200)), .0195, .0195), .014)


def legs():
    f = Field((-.335, -.228, -.010), (.335, .130, .220), .0027, far=.022)
    for sx, m in SIDES:
        leg(f, m)
        for k, (a0, a1, z, r) in enumerate(((-2.7, -.3, .0770, .0024), (-2.4, -.6, .1040, .0016))):         # creases at the ankle
            t = np.linspace(a0, a1, 14)
            P = [A(.1395 + .053 * np.cos(b), .024 + .055 * np.sin(b), z - .004 * np.sin(b)) * m for b in t]
            P = project(f.fn(), np.array(P), 0, 8)[0]
            for u, v in zip(P, P[1:]):
                f.cut(cone(u, v, r, r), .004)
    f.keep(lambda p: -p[:, 2], .007)
    return f


# =====================================================================================================================
# Hands that are wings
# =====================================================================================================================
OUT = -PALM


def digit(f, m, pts, w, n, r=.80):
    """One of them: a pointed feather seen from outside, a round finger from the palm."""
    a = lambda P: [np.asarray(q) * m for q in P]
    f.add(leaf(a(pts), w, w * .46, w * .30, n * m, ([0, .12, .34, .55, .74, .88, .96, 1], [.70, .84, 1.0, .97, .78, .50, .26, .07]), 20), .0050)
    P = curve(np.array(pts), 16)
    N = -np.asarray(n)
    for i in range(12):                                                                                 # the finger's own flesh, on the inside
        q = [w * r * v for v in np.interp([i / 15, (i + 1) / 15], [0, .25, .5, .72, .80], [.66, .74, .70, .54, .40])]
        f.add(cone(P[i] * m + N * m * w * .12, P[i + 1] * m + N * m * w * .12, *q), .0060)


def hand():
    """The left one: one broad mass out of the cuff, that parts into feathers only halfway down."""
    f = Field((.280, -.140, .085), (.525, .185, .440), .0024, far=.030)
    m = A(1, 1, 1)
    R = np.stack([FWD, PALM, ARM], 1)
    for n in ('three', 'two', 'one'):
        pts, w = DIGITS[n]
        lift = {'one': .0050, 'two': .0, 'three': -.0030}[n]                                              # (each lies over the next, like roof tiles)
        digit(f, m, [q + OUT * lift for q in pts], w, OUT + FWD * .10)
    digit(f, m, THUMB[0], THUMB[1], unit(OUT * .75 + FWD * .60))
    g = Field(f.lo, f.lo + f.vox * (f.n - 1), f.vox, far=.030)
    g.add(squash(WRIST - CUFF * .020, WRIST + ARM * .050, .0600, .0760, (PALM, .60)), 0)
    g.add(ell(WRIST + ARM * .078 + FWD * -.002 + OUT * .004, (.0900, .0400, .0740), R), .026)               # the back of the hand and the palm
    g.add(ell(WRIST + ARM * .055 + FWD * .036 + PALM * .014, (.0300, .0280, .0440), R), .018)               # the ball of the thumb
    f._op(S(g.fn(), f), lambda a, b: smin(a, b, .022), 0)
    # one covert feather, lying close on the back of it (seen on the hero picture between the second and third)
    at = lambda s, t, h: WRIST + FWD * s + ARM * t + OUT * h
    f.add(leaf([at(-.004, .060, .034), at(-.022, .098, .036), at(-.040, .136, .0300)], .0300, .0060, .0100, OUT, count=14), .0040)
    return f


def fan(n):
    """One of the feathers that only come out to fly (left)."""
    r, t, w = FAN[n]
    d = t - r
    side = np.cross(OUTER, unit(d))                                                                   # towards the next feather in
    N = unit(OUTER - side * .30)                                                                        # laid like shingles, each over the next
    f = Field(np.minimum(r, t) - .07, np.maximum(r, t) + .07, .0028, far=.022)
    P = [r + d * s + (side * -.055 + OUTER * .035) * np.linalg.norm(d) * 4 * s * (1 - s) for s in (0, .33, .66, 1)]
    f.add(leaf(P, w, w * .24, w * .20, N, count=20, keel=.12), 0)
    c = [P[0] * (1 - s) + P[2] * s for s in (0, .30, .62)]                                            # a short round one over its root, both sides
    f.add(leaf(c, w * 1.02, w * .40, w * .34, N, ([0, .2, .6, .85, 1], [.7, .95, 1, .72, .12]), 12), .002)
    return f


def wrist_down():
    """The cap of down over the end of the sleeve, in the fleece cuff's place while the wing is open."""
    f = Field(WRIST - .115, WRIST + .115, .0030, far=.022)
    for i, (t, s, w) in enumerate(((-.012, -.6, .044), (-.004, 0, .050), (-.010, .6, .044), (-.030, 1.1, .036), (-.030, -1.1, .036))):
        o = WRIST - CUFF * .030 + OUT * .046 * np.cos(s) + FWD * .070 * np.sin(s)
        f.add(leaf([o, o + CUFF * .045 + OUT * .010, o + CUFF * .095 + OUT * -.010], w, .020, .016, OUT * np.cos(s) + FWD * np.sin(s), count=12), .010)
    f.add(ell(WRIST + CUFF * .004, (.066, .062, .044), np.stack([FWD, PALM, CUFF], 1)), .016)
    return f


# =====================================================================================================================
QUILL = ([0, .15, .40, .60, .80, .93, 1], [.62, .84, 1.0, .96, .62, .27, .05])
CREST_LOOK = {'crest_a': (.0320, A(.75, .66, -.2)), 'crest_b': (.0420, A(.50, -.10, .86)), 'crest_c': (.0320, A(-.50, .45, .74))}


def crest():
    f = Field((-.195, -.040, .795), (.045, .250, 1.012), .0024, far=.022)
    for n, pts in CREST.items():
        w, look = CREST_LOOK[n]
        f.add(leaf([pts[0] - (pts[1] - pts[0]) * .6] + pts, w, w * .60, w * .60, look, QUILL, 24, .03), .003)
    return f


def tail():
    f = Field((-.125, .070, .195), (.125, .225, .365), .0026, far=.022)
    for n, pts in TAIL.items():
        f.add(leaf(pts, .034 if n == 'tail_m' else .030, .010, .009, A(0, .8, .6), QUILL, 18, .1), .002)
    return f


FIELDS = dict(head=head, top_beak=top_beak, lower_beak=lower_beak, tongue=tongue, throat=throat, chest=chest, shirt=shirt, legs=legs, hand=hand, crest=crest, tail=tail, wrist_down=wrist_down,
              **{n: functools.partial(fan, n) for n in FAN}, **outfit.FIELDS)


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


def soft(name, painter, tris, w, src=None, m=None):
    v, q = field(src or name).mesh()
    q = q.tolist()
    return name, painter, v if m is None else v * m, q if m is None or m[0] > 0 else [x[::-1] for x in q], tris, w


def parts():
    out = [soft('head', 'head', 7000, 'head'), soft('top_beak', 'beak', 3400, 'stiff')]
    out.append(soft('pouch', 'pouch', 3200, 'pouch', 'lower_beak'))
    out += [soft('tongue', 'tongue', 500, 'tongue'), soft('throat', 'throat', 360, 'throat')]
    h = eyes().out()
    out.append(('eyes', 'eyes', *h, None, 'stiff'))
    out += [soft('crest', 'crest', 1200, 'crest'), soft('chest', 'chest', 2000, 'trunk'), soft('shirt', 'shirt', 240, 'trunk'), soft('legs', 'legs', 2900, 'legs')]
    for s, m in (('.l', None), ('.r', MIRROR)):
        out.append(soft('hand' + s, 'hand', 2700, 'hand', 'hand', m))
    return out + outfit.parts()


def extra():
    """The feathers that open for flight: a mesh and a texture of their own on the same bones (kit/build.py)."""
    out = [soft('tail', 'fan', 560, 'tail')]
    for s, m in (('.l', None), ('.r', MIRROR)):
        out += [soft(n + s, 'fan', 300, n + s, n, m) for n in FAN]
        out.append(soft('wrist_down' + s, 'fan', 480, 'wrist_down' + s, 'wrist_down', m))
    return out
