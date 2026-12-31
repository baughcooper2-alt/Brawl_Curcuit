"""Morana's meshes: each part is (name, painter, vertices, faces, triangles to keep, weight rule). Her wasp's body is here: head, limbs, ruff, wings.
What she wears is in clothes.py, her barrel in barrel.py, the mask in mask.py, the gun in gun.py."""
import functools
import os

import numpy as np

import barrel
import clothes
import gun
import mask
import skull
from anatomy import *
from forms import curve
from organic import *
from sdf import *
from skull import GAZE, antennae, eyes, fang, head, labrum, lashes, maw, neck, slit  # noqa: F401
from solid import Hard

CRISP = True
UP = A(0, 0, 1)
abs_x = clothes.abs_x

# =====================================================================================================================
# The fur at her neck
# =====================================================================================================================
RUFF = [(.0040, -.0900, .7120), (.0285, -.0920, .7350), (.0580, -.0780, .7620), (.0810, -.0380, .7840), (.0890, .0160, .7980), (.0710, .0620, .8110), (.0320, .0820, .8150), (0, .0860, .8155)]
RUFF_R = [.0080, .0150, .0205, .0245, .0265, .0270, .0270, .0270]
LOCK = ([0, .20, .50, .72, .88, 1], [.75, 1.0, .96, .66, .30, .02])


def ruff():
    f = Field((-.140, -.134, .668), (.140, .138, .872), .0020, far=.020)
    P, R = curve(np.array(RUFF), 40), curve(np.array(RUFF_R), 40)
    T = np.gradient(P, axis=0)
    T /= np.linalg.norm(T, axis=1, keepdims=True)
    rng = np.random.default_rng(5)
    cz = A(0, .008, 0)
    for sx, m in SIDES:
        for i in range(39):
            f.add(squash(P[i] * m, P[i + 1] * m, R[i] * .92, R[i + 1] * .92), .004)
    # rows round the roll, underneath first: where each lock starts and leaves it (radians off level), how many, how wide, how long past it, how far its tip stands off
    rows = [(.10, -.95, 11, 1.25, .0330, .04), (.75, -.30, 12, 1.30, .0330, .12), (1.30, .45, 12, 1.25, .0270, .24), (.95, 1.55, 11, 1.10, .0170, .12)]
    for sx, m in SIDES:
        for row, (a0, a1, n, wide, past, off) in enumerate(rows):
            for j in range(n):
                u = np.clip((j + .5 * (row % 2) + rng.uniform(-.22, .22)) / (n - .5), 0, 1) * 39
                i = min(38, int(u))
                c = P[i] + (P[i + 1] - P[i]) * (u - i)
                r, t = R[i], T[i]
                o = (c - cz) * A(1, 1, 0)
                o = unit(o - t * (o @ t))
                w = np.cross(t, o)
                w = w if w[2] > 0 else -w
                e = a1 + rng.uniform(-.14, .14)
                on = lambda q, h: c + (o * np.cos(q) + w * np.sin(q)) * r * h
                run = (o * -np.sin(e) + w * np.cos(e)) * np.sign(a1 - a0)                                     # the way it is going when it leaves
                sway = t * rng.uniform(-.38, .38)
                k = (r / .027) ** .6
                q = on(e, 1.0)
                ln = past * k * rng.uniform(.75, 1.25) * np.interp(u, [0, 14, 39], [.60, .85, 1])                # (short in front, so her collar shows)
                mid = q + unit(run + sway + (o * np.cos(e) + w * np.sin(e)) * off) * ln * .55
                pts = [on(a0, .84), on((a0 + e) / 2, 1.0), q, mid, mid + unit(run - sway * .8 + (o * np.cos(e) + w * np.sin(e)) * (off + .30)) * ln * .45]                # (its tip curls back and stands off a little)
                f.add(leaf([x * m for x in pts], .0140 * wide * k * rng.uniform(.88, 1.10), .0034, .0060, (o * np.cos(e) + w * np.sin(e)) * m, LOCK, 10), .0007)
    f._op(S(lambda p: smin(skull.skull(p) + .0010, cone((0, .016, .82), (0, .010, .74), .036, .030)(p), .01), f), lambda a, b: smax(a, -b, .002), 0)
    return f


# =====================================================================================================================
# The big arms: hard yellow shells that ride one bone each, a dark ball between them
# =====================================================================================================================
def upper():
    """What shows of the left upper arm between the cuff and the elbow."""
    f = Field(np.minimum(clothes.CUFF_C, ELBOW) - .055, np.maximum(clothes.CUFF_C, ELBOW) + .050, .0017, far=.02)
    d = unit(ELBOW - clothes.CUFF_C)
    f.add(cone(clothes.CUFF_C - d * .012, ELBOW - d * .020, .0225, .0182), 0)
    f.add(squash(ELBOW - d * .017 + A(.004, .004, .004), ELBOW - d * .010 + A(.005, .005, .003), .0188, .0190), .008)
    f.cut(ball(ELBOW, .0172), .0016)
    f._op(S(lambda p: (p - ELBOW) @ d - .0010 + .0035 * np.sin(5 * np.arctan2((p - ELBOW) @ A(0, 1, 0), (p - ELBOW) @ np.cross(d, A(0, 1, 0)))), f), lambda a, b: smax(a, b, .0020), 0)
    return f


OUTW = unit(A(.80, .45, .20) - FORE * (FORE @ A(.80, .45, .20)))              # the forearm's outer edge, where its spikes are
FRONT_ = np.cross(FORE, OUTW) * -np.sign(np.cross(FORE, OUTW)[1])
# spikes: how far down the forearm they grow (metres off the elbow), how far round from the outer edge (radians, + to the front), their length, thickness, how far they lift
SPIKES = [(.046, .05, .0600, .0150, .75), (.086, -.12, .0510, .0120, 1.10), (.109, .10, .0390, .0092, 1.10), (.040, -.95, .064, .0165, .40), (.070, -.70, .040, .0105, .60), (.062, .85, .034, .0080, .42), (.088, .75, .028, .0070, .42)]
GLOVED = [(.036, .05, .0550, .0145, .75), (.055, -.10, .0420, .0098, 1.10), (.068, .08, .0370, .0086, 1.10), (.079, -.04, .0290, .0072, 1.15), (.040, -.95, .064, .0165, .40), (.070, -.70, .040, .0105, .60)]      # her left arm: one long one, then three small ones, all clear of the glove; its front is smooth


def fore(gloved=False):
    f = Field(ELBOW - A(.050, .062, .150), ELBOW + A(.098, .078, .058), .0016, far=.02)
    E, W = ELBOW, WRIST
    R = np.stack([OUTW, FRONT_, FORE], 1)
    at = lambda s, a, r: E + FORE * s + (OUTW * np.cos(a) + FRONT_ * np.sin(a)) * r
    f.add(squash(E + FORE * .038, W - FORE * .010, .0232, .0178, (FRONT_, .86)), 0)
    f.add(squash(at(.018, 0, .0075), at(.075, 0, .0040), .0192, .0195, (FRONT_, .76)), .010)                 # the outer plate, broad at the elbow
    f.add(leaf([at(.085, 2.9, .010), at(.045, 2.8, .0160), at(.016, 2.75, .0215)], .0180, .0085, .0070, -OUTW * .8 + FRONT_ * .5, ([0, .3, .6, .85, 1], [.55, .90, 1.0, .80, .35]), 12), .010)          # the inner one, flaring up past the ball
    f.add(leaf([at(.080, .15, .0145), at(.040, .10, .0200), at(.010, .05, .0232)], .0185, .0085, .0065, OUTW, ([0, .3, .6, .82, 1], [.60, .95, 1.0, .70, .20]), 12), .008)
    for s, a, L, r, lift in GLOVED if gloved else SPIKES:
        b, L, r = at(s, a, .0165), L * .90, r * .82
        o = OUTW * np.cos(a) + FRONT_ * np.sin(a)
        t = b + unit(-FORE + o * lift) * L
        f.add(spike(tuple(b + FORE * .010), tuple(t), r, tuple(o * L * .10), .62, tuple(np.cross(o, FORE))), .0045)
    f.cut(ball(E - A(0, 0, .001), .0205), .0034)
    f.cut(cone(E, E + unit(FRONT_ * .8 - OUTW * .9) * .05, .0140, .0190), .005)                              # open at the inside, where the arm folds
    f.cut(cone(E, E + unit(-FORE + -OUTW * .6) * .05, .0185, .0250), .004)
    f.add(cone(W - FORE * .030, W + FORE * .002, .0188, .0185), .006)
    for a in (-1.0, .4, 1.6, 2.7):                                                                       # long shallow flutes
        P = [at(s, a + .12 * np.sin(s * 40), .023) for s in (.045, .070, .095, .115)]
        Q, n = project(f.fn(), curve(np.array(P), 10), 0, 8)
        for i in range(9):
            f.cut(cone(Q[i] + n[i] * .0034, Q[i + 1] + n[i + 1] * .0034, .0043, .0043), .004)
    return f


def joints():
    """The dark balls at her elbows, big arms and small."""
    f = Field((.110, -.020, .570), (.222, .068, .662), .0016, far=.015)
    f.add(ball(ELBOW, .0162), 0)
    n = unit(A(.1, -1, .15))
    for k in range(6):                                                                                   # its puckers
        a = k * np.pi / 3 + .3
        x = unit(np.cross(n, UP))
        d = x * np.cos(a) + np.cross(n, x) * np.sin(a)
        c = [ELBOW + unit(n + d * s) * .0164 for s in (.10, .5, 1.1)]
        f.cut(cone(c[0], c[1], .0018, .0014), .003).cut(cone(c[1], c[2], .0014, .0007), .003)
    f.add(ball(ELBOW2, .0122), 0)
    return f


def _knuckles(f):
    for n, (_, _, r, _) in FINGERS.items():
        q = finger(n)
        f.add(cone(q[0] - unit(q[1] - q[0]) * .012, q[0] + unit(q[1] - q[0]) * .0060, r + .0042, r + .0024), .0060)
    f.add(cone(THUMB[0], THUMB[1] + unit(THUMB[2] - THUMB[1]) * .002, .0175, THUMB_R + .0030), .0080)


def glove(long=False):
    """A black fingerless glove (left-hand shape); her left one runs up the forearm in a wide cuff, her right one ends under the shackle."""
    f = Field((.190, -.088, .418), (.330, .066, .598), .0017, far=.02)
    R = np.stack([FWD, PALM, ARM], 1)
    f.add(squash(WRIST - FORE * .004, WRIST + ARM * .020, .0212, .0240, (PALM, .90)), 0)
    f.add(ell(WRIST + ARM * .046 + FWD * .001, (.0335, .0215, .0360), R), .012)
    f.add(ell(WRIST + ARM * .062 - PALM * .003, (.0330, .0190, .0210), R), .008)
    _knuckles(f)
    if long:
        t = unit(FORE)
        F_ = frame(t)

        LONG = [-.010, .006, .020, .040, .058]

        def g(p):
            q = (p - WRIST) @ F_
            a = np.arctan2(q[:, 1], q[:, 0])
            h = q[:, 2]
            r = np.interp(-h, LONG, [.0225, .0212, .0226, .0268, .0308]) + .0009 * np.sin(3 * a + h * 120)
            return smax((np.hypot(q[:, 0], q[:, 1]) - r) * .93, np.maximum(-h - .0560, h - .008), .003)
        whole(f, g, lambda a, b: smin(a, b, .008))
        th = np.linspace(0, 2 * np.pi, 25)
        for h, r, w in ((.0545, .0300, .0023), (.0465, .0283, .0008)):                                   # its rim, and a seam under it
            Q = [WRIST - t * h + F_ @ A(np.cos(b), np.sin(b), 0) * r for b in th]
            for a, b in zip(Q, Q[1:]):
                f.add(cone(a, b, w, w), .002)
        f._op(S(lambda p: smax(np.hypot(*((p - WRIST) @ F_).T[:2]) - np.interp(-(p - WRIST) @ t, LONG, [.0190, .0180, .0190, .0232, .0274]), .0380 + (p - WRIST) @ t, .002), f), lambda a, b: smax(a, -b, .0015), 0)          # hollow, for her arm
    s = f.fn()
    w = WRIST
    lines = [([w + ARM * .012 + FWD * .024 - PALM * .010, w + ARM * .014 - PALM * .026, w + ARM * .010 - FWD * .026], .0050, .0020), ([w + ARM * .002 + FWD * .024, w + ARM * .003 - PALM * .024, w - ARM * .003 - FWD * .024], .0050, .0018),
             ([w + ARM * .034 + FWD * .030 - PALM * .012, w + ARM * .052 + FWD * .016 - PALM * .020, w + ARM * .070 + FWD * .001 - PALM * .020], .0040, .0016),                                                # the seam round the thumb, and the dip between the knuckles
             ([w + ARM * .086 - PALM * .016, w + ARM * .070 - PALM * .022, w + ARM * .056 - PALM * .022], .0050, .0024)]
    for pts, r, dp in lines:
        Q, n = project(s, curve(np.array(pts), 12), 0, 10)
        v = np.sin(np.pi * np.linspace(.08, .92, 12)) ** .6
        for i in range(11):
            f.cut(cone(Q[i] + n[i] * (r - dp), Q[i + 1] + n[i + 1] * (r - dp), r * v[i], r * v[i + 1]), .004)
    return f


def _segment(h, a, b, r, seg=12):
    """One joint of a claw-finger: a shell pinched in its middle and flaring at both ends."""
    d = b - a
    L = np.linalg.norm(d)
    prof = [(0, -.0010), (r * .78, -.0006), (r * .98, L * .06), (r * .96, L * .16), (r * .82, L * .45), (r * .88, L * .72), (r * 1.10, L * .92), (r * 1.08, L * 1.0), (r * .70, L * 1.03), (0, L * 1.03)]
    h.tube(prof, a, frame(d, PALM), seg)


def _claw(h, a, b, back, r, seg=9):
    """A hooked claw from a to b, leaving along `back`."""
    L = np.linalg.norm(b - a)
    pts = curve(np.array([a - back * .003, a + back * L * .36, a + (b - a) * .72 + back * L * .10, b]), 9)
    h.rope(pts, r * np.array([.86, .98, .96, .88, .76, .60, .42, .22, .03]), seg)


def fingers():
    """The left hand's yellow finger joints, and its claws."""
    y, c = Hard(), Hard()
    for n, (_, _, r, _) in FINGERS.items():
        q = finger(n)
        _segment(y, q[0] + unit(q[1] - q[0]) * .002, q[1], r)
        _segment(y, q[1] + unit(q[2] - q[1]) * .001, q[2], r * .94)
        _claw(c, q[2], q[3], unit(q[2] - q[1]), r * .84)
    q = THUMB
    _segment(y, q[1] + unit(q[2] - q[1]) * .001, q[2], THUMB_R)
    _claw(c, q[2], q[3], unit(q[2] - q[1]), THUMB_R * .86)
    return y.out(), c.out()


# =====================================================================================================================
# The small arms
# =====================================================================================================================
def upper2():
    f = Field((.062, -.040, .576), (.170, .040, .700), .0014, far=.015)
    a, b = SHOULDER2, ELBOW2
    d = unit(b - a)
    f.add(ell(a + d * .006, (.0195, .0195, .0225), frame(d)), 0)
    f.add(cone(a + d * .012, a + (b - a) * .55, .0170, .0118), .010)
    f.add(cone(a + (b - a) * .55, b - d * .0145, .0118, .0158), .006)
    f.add(cone(b - d * .0150, b - d * .0120, .0172, .0172), .002)
    f.cut(ball(b, .0130), .0010)
    f._op(S(lambda p: (p - b) @ d + .0040, f), lambda x, y: smax(x, y, .0014), 0)
    return f


OUT2 = unit(A(.75, .62, .1) - FORE2 * (FORE2 @ A(.75, .62, .1)))


def fore2():
    f = Field((.105, -.062, .492), (.210, .052, .636), .0014, far=.015)
    a, b = ELBOW2, WRIST2
    d = FORE2
    fr = np.cross(d, OUT2)
    fr = fr if fr[1] < 0 else -fr
    f.add(cone(a + d * .016, a + (b - a) * .62, .0192, .0122), 0)
    f.add(cone(a + (b - a) * .62, b - d * .0040, .0122, .0150), .006)
    f.add(cone(b - d * .0060, b - d * .0030, .0162, .0162), .002)
    for s, ang, L, r, lift in ((.024, 0, .037, .0095, .80), (.047, .10, .030, .0078, .95), (.026, -.80, .028, .0080, .55)):
        o = OUT2 * np.cos(ang) + fr * np.sin(ang)
        q = a + d * s + o * .0130
        f.add(spike(tuple(q + d * .006), tuple(q + unit(-d + o * lift) * L), r, tuple(o * L * .10), .65, tuple(np.cross(o, d))), .0035)
    f.cut(ball(a, .0140), .0016)
    f.cut(cone(a, a + unit(-OUT2 + fr * .8) * .03, .0100, .0150), .004)
    f.cut(cone(a, a - d * .03 - OUT2 * .012, .0130, .0180), .003)
    return f


def hand2():
    f = Field((.130, -.066, .452), (.212, .010, .522), .0013, far=.012)
    R = np.stack([FWD2, PALM2, ARM2], 1)
    f.add(ball(WRIST2, .0105), 0)
    f.add(ell(WRIST2 + ARM2 * .021, (.0172, .0110, .0200), R), .006)
    f.add(ell(WRIST2 + ARM2 * .032, (.0170, .0095, .0090), R), .004)
    for q in CLAWS2.values():
        f.add(ball(q[0], .0084), .003)
    f.add(cone(THUMB2[0] - ARM2 * .004, THUMB2[0] + (THUMB2[1] - THUMB2[0]) * .4, .0092, .0076), .005)
    return f


def fingers2():
    y, c = Hard(), Hard()
    for q in CLAWS2.values():
        _segment(y, q[0] + unit(q[1] - q[0]) * .003, q[1], .0072, 10)
        _segment(y, q[1], q[2], .0068, 10)
        _claw(c, q[2], q[3], unit(q[2] - q[1]), .0056, 8)
    q = THUMB2
    _segment(y, q[0] + unit(q[1] - q[0]) * .003, q[1], .0068, 10)
    _claw(c, q[1], q[2], unit(q[1] - q[0]), .0054, 8)
    return y.out(), c.out()


# =====================================================================================================================
# The shackle on her right wrist, and what is left of its chain
# =====================================================================================================================
def shackle():
    h = Hard()
    c = (WRIST - FORE * .018) * MIRROR
    R = frame(FORE * MIRROR)
    ro, ri, t = .0365, .0238, .0180
    prof = [(ri, -t), (ro - .003, -t), (ro, -t + .003), (ro, t - .003), (ro - .003, t), (ri, t), (ri, -t)]
    h.tube(prof, c, R, 26)
    v, q = h.out()
    # chewed along its lower edge, dented
    r = (v - c) @ R
    a = np.arctan2(r[:, 1], r[:, 0])
    v = v - (R[:, 2] * (.0030 * np.maximum(0, np.sin(a * 5 + 1)) ** 6 * (np.abs(r[:, 2]) > t * .8) * np.sign(r[:, 2]))[:, None])
    k = Hard()
    k.put(v, q)
    side = unit((CHAIN[0] - c) - R[:, 2] * ((CHAIN[0] - c) @ R[:, 2]))
    for s in (-1, 1):                                                                                   # the plates its staple is welded to
        k.bevel_box(c + side * (ro + .0006) + R[:, 2] * s * .0085, (.0060, .0045, .0022), np.stack([np.cross(R[:, 2], side), R[:, 2], side], 1), .0012)
    s0 = c + side * ro
    st = [s0 + R[:, 2] * -.0085, s0 + side * .014 + R[:, 2] * -.0085, s0 + side * .021 + R[:, 2] * -.004, s0 + side * .021 + R[:, 2] * .004, s0 + side * .014 + R[:, 2] * .0085, s0 + R[:, 2] * .0085]
    k.rope(curve(np.array(st), 16), .0040, 7)
    return k.out()


def chain():
    """Its links, each on one joint of the chain; the last is broken open."""
    out = []
    n = len(CHAIN)
    for i in range(1, n):
        h = Hard()
        a, b = np.array(CHAIN[i - 1]), np.array(CHAIN[i])
        d = unit(b - a)
        L = np.linalg.norm(b - a) * .5 + .0062
        c = (a + b) / 2
        x = unit(np.cross(d, A(0, 1, 0))) if i % 2 == 0 else unit(np.cross(d, np.cross(d, A(0, 1, 0))))
        w = .0098
        t = np.linspace(0, 2 * np.pi, 20, endpoint=False)
        if i == n - 1:
            t = np.linspace(-1.15, 2 * np.pi - 2.05, 17)
        P = np.array([c + x * w * np.sign(np.cos(u)) * abs(np.cos(u)) ** .6 + d * L * np.sign(np.sin(u)) * abs(np.sin(u)) ** .75 * -1 for u in t])
        h.rope(P, .0036, 7, closed=i < n - 1)
        out.append(h.out())
    return out


# =====================================================================================================================
# Wings: a thin see-through sheet, and the thick brown vein along its front edge
# =====================================================================================================================
# their outline: along root to tip, metres in front of that line (up) and behind it
LEAD = {'wing_up': [(0, .0070), (.10, .0150), (.25, .0235), (.45, .0290), (.65, .0300), (.82, .0265), (.92, .0180), (.975, .0060), (1.0, -.0060)], 'wing_lo': [(0, .0050), (.12, .0115), (.30, .0170), (.55, .0190), (.78, .0150), (.92, .0080), (.98, .0010), (1.0, -.0060)]}
TRAIL = {'wing_up': [(0, -.0080), (.10, -.0150), (.25, -.0280), (.42, -.0450), (.58, -.0590), (.70, -.0655), (.82, -.0620), (.92, -.0440), (.975, -.0230), (1.0, -.0060)], 'wing_lo': [(0, -.0060), (.12, -.0140), (.30, -.0300), (.48, -.0440), (.62, -.0490), (.78, -.0420), (.92, -.0250), (.98, -.0130), (1.0, -.0060)]}


@functools.lru_cache(None)
def wing_frame(n):
    """Along the wing, up across it, out of its face (left)."""
    r, t = WINGS[n]
    d = unit(t - r)
    nr = unit(A(.62, -.78, 0) if n == 'wing_up' else A(.52, -.80, .20))
    nr = unit(nr - d * (nr @ d))
    u = np.cross(nr, d)
    return d, u if u[2] > 0 else -u, nr, float(np.linalg.norm(t - r))


def wing_place(n, s, w):
    r, _ = WINGS[n]
    d, u, nr, L = wing_frame(n)
    s, w = np.asarray(s, float)[..., None], np.asarray(w, float)[..., None]
    return r + d * s * L + u * w + nr * (.012 * np.sin(np.pi * s) - 1.6 * w * w * np.sign(w) * 0 - .9 * w * w)


def wing_at(p, n):
    """The other way: how far along (0..1), metres across, for places on a left wing."""
    d, u, nr, L = wing_frame(n)
    q = p - WINGS[n][0]
    return q @ d / L, q @ u


edge = lambda T, s: np.interp(s, *curve(np.array(T), 60).T)


def wing(n, m):
    h = Hard()
    N, M = 26, 9
    s = 1 - (1 - np.linspace(0, 1, N)) ** 1.25
    a, b = edge(LEAD[n], s), edge(TRAIL[n], s)
    k = np.linspace(0, 1, M)
    W = a[:, None] + (b - a)[:, None] * k[None]
    g = wing_place(n, np.repeat(s[:, None], M, 1), W)
    v = (g.reshape(-1, 3)) * m
    f = [[i * M + j, (i + 1) * M + j, (i + 1) * M + j + 1, i * M + j + 1] for i in range(N - 1) for j in range(M - 1)]
    return v, f


def spars():
    out = []
    for sx, m in SIDES:
        for n in WINGS:
            h = Hard()
            s = np.linspace(-.02, .86 if n == 'wing_up' else .72, 18)
            P = wing_place(n, s, edge(LEAD[n], s) - .0004)
            r = np.interp(np.linspace(0, 1, 18), [0, .25, .7, 1], [.0072, .0046, .0032, .0008]) * (1 if n == 'wing_up' else .85)
            h.rope(P * m, r, 7)
            s = np.linspace(-.02, .40, 9)                                                                      # a second one off the root
            P = wing_place(n, s, edge(LEAD[n], s) * (1 - 1.1 * s))
            h.rope(P * m, np.linspace(.0050, .0006, 9), 6)
            out.append((f'spar_{n}' + ('.l' if sx > 0 else '.r'), *h.out(), n + ('.l' if sx > 0 else '.r')))
    return out


def roots():
    """The muscle each wing grows out of, through the back of the overall."""
    f = Field((-.090, .060, .735), (.090, .118, .800), .0022, far=.015)
    for sx, m in SIDES:
        for n in WINGS:
            r, t = WINGS[n]
            d = unit(t - r)
            f.add(cone((r - d * .012) * m, (r + d * .010) * m, .0125 if n == 'wing_up' else .0105, .0070), .004)
    return f


# =====================================================================================================================
FIELDS = dict(head=head, labrum=labrum, maw=maw, neck=neck, ruff=ruff, upper=upper, fore=fore, fore_long=functools.partial(fore, True), joints=joints, glove=glove, glove_long=functools.partial(glove, True), upper2=upper2, fore2=fore2, hand2=hand2, roots=roots,
              **clothes.FIELDS, **barrel.FIELDS, **mask.FIELDS, **gun.FIELDS)


@functools.lru_cache(None)
def field(name):
    """A sculpted part's own shape, kept: the paint reads its creases from it. (SCULPT_CACHE: a folder of shapes already worked out, ../kit/fields.py)"""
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


def flip(vf, m):
    v, f = vf
    return (v, f) if m is None else (v * m, [q[::-1] for q in f])


def parts():
    out = [soft('head', 'head', 5400, 'head'), soft('labrum', 'labrum', 520, 'jaw'), soft('maw', 'maw', 120, 'head'), ('eyes', 'eyes', *eyes(), None, 'head'), ('lashes', 'lash', *lashes(), None, 'head'),
           ('antennae', 'antenna', *antennae(), None, 'antennae'), soft('neck', 'neck', 520, 'neck'), soft('ruff', 'ruff', 3500, 'ruff'),
           soft('suit', 'suit', 6600, 'suit'), soft('roots', 'root', 420, 'chest'), ('belt', 'belt', *clothes.belt(), None, 'hips'), ('buckle', 'steel', *clothes.buckle(), None, 'hips'), ('buttons', 'button', *clothes.buttons(), None, 'suit'),
           ('patches', 'patch', *clothes.patch(), None, 'suit')]
    (a, b) = clothes.pouches()
    out += [('pouches', 'pouch', *a, None, 'hips'), ('studs', 'steel', *b, None, 'hips')]
    y, c = fingers()
    y2, c2 = fingers2()
    for s, m in (('.l', None), ('.r', MIRROR)):
        out += [soft('cuff' + s, 'cuff', 540, 'cuff' + s, 'cuff', m), soft('upper' + s, 'chitin', 420, 'upperarm' + s, 'upper', m), soft('fore' + s, 'chitin', 1000, 'lowerarm' + s, 'fore_long' if m is None else 'fore', m), soft('joints' + s, 'joint', 440, 'joints' + s, 'joints', m),
                soft('glove' + s, 'glove', 1000, 'hand' + s, 'glove_long' if m is None else 'glove', m), ('fingers' + s, 'chitin', *flip(y, m), None, 'fingers' + s), ('claws' + s, 'claw', *flip(c, m), None, 'fingers' + s),
                soft('upper2' + s, 'chitin', 520, 'upperarm2' + s, 'upper2', m), soft('fore2' + s, 'chitin', 560, 'lowerarm2' + s, 'fore2', m), soft('hand2' + s, 'chitin', 440, 'hand2' + s, 'hand2', m),
                ('fingers2' + s, 'chitin', *flip(y2, m), None, 'fingers2' + s), ('claws2' + s, 'claw', *flip(c2, m), None, 'fingers2' + s), soft('boot' + s, 'boot', 1450, 'boot' + s, 'boot', m)]
    out += [('mandible' + s, 'mandible', *fang(m), None, 'mandible' + s) for s, m in (('.l', A(1, 1, 1)), ('.r', MIRROR))]
    out.append(('shackle', 'iron', *shackle(), None, 'lowerarm.r'))
    out += [(f'link{i}', 'iron', *vf, None, f'cloth_chain.{i:02d}') for i, vf in enumerate(chain())]
    out += [(n, 'spar', v, f, None, w) for n, v, f, w in spars()]
    return out + barrel.parts(soft)


def glass():
    """What is see-through: her wings, and the mask's lenses."""
    out = [(n + s, 'wing', *wing(n, m), None, n + s) for s, m in (('.l', A(1, 1, 1)), ('.r', MIRROR)) for n in WINGS]
    return out


# the meshes besides her body: what each is called after her name, its texture's size, its parts
LEAN = dict(eyes=1000, lashes=400, antennae=900, belt=560, buckle=360, patches=420, pouches=640, fingers=620, claws=290, fingers2=480, claws2=230, mandible=430, shackle=400, link0=140, link1=140, link2=140, link3=130,      # triangles kept of the hard parts
            spar_wing_up=190, spar_wing_lo=190, shells=760, tank_glass=800, bands=800, rivets=520, staves=560, collar=360, sting_ring=300, stalk=480, gauge=760, hoses=760, wing_up=300, wing_lo=300, mask_brass=1350, ports=400, straps=620, mask_buckles=860,
            lenses=320, gun_green=1300, gun_gunsteel=2800, gun_rubber=700, gun_gunbrass=200, gun_gunhose=640, gun_lamp=400, gas_line=460)
PIECES = (('Wings', 1024, glass), ('Mask', 1024, lambda: mask.parts(soft)), ('Lens', 256, mask.lenses), ('Gun', 1024, lambda: gun.parts(soft)))
