"""What Maverick wears and carries: bomber jacket with shearling collar and cuffs, wing badges, cargo shorts, belt, chest harness with dynamite,
goggles, and the hazard crate with its two bombs. Measured off the front, side and back views."""
import functools

import numpy as np

from anatomy import *
from forms import curve
from sdf import *
from shapes import *
from solid import Hard, around

TAU = 2 * np.pi
UP = A(0, 0, 1)
abs_x = lambda p: np.stack([np.abs(p[:, 0]), p[:, 1], p[:, 2]], 1)

# =====================================================================================================================
# Jacket
# =====================================================================================================================
HEM, BAND = .318, .352                                        # its bottom edge, and the top of its waistband
SLEEVE = ([A(.140, .006, .578), A(.196, .006, .540), A(.250, .008, .486), A(.300, .006, .436), A(.322, .005, .417)], [.074, .0820, .0850, .0820, .0800])
OPEN_ = (np.array([.290, .420, .520, .580, .660]), np.array([.071, .068, .070, .080, .095]))          # how far apart its fronts hang


def trunk(p):
    """His trunk as the jacket sees it: it hangs straight from the ribs."""
    q = p.copy()
    q[:, 2] = np.maximum(p[:, 2], .425)
    k = 1 + .05 * smooth(.42, .31, p[:, 2])
    q[:, 0] /= k
    q[:, 1] = (q[:, 1] + .02) / k - .02
    return form(q)


def sleeve(p):
    """Both sleeves: puffed, gathered over the turned-up end."""
    q = abs_x(p)
    P, r = curve(np.array(SLEEVE[0]), 14), curve(np.array(SLEEVE[1]), 14)
    d = np.full(len(q), 9.0, np.float32)
    for i in range(13):
        d = np.minimum(d, cone(P[i], P[i + 1], r[i], r[i + 1])(q))
    t = (q - WRIST) @ CUFF.astype(np.float32)
    s = (q - A(.182, .006, .556)) @ FORE.astype(np.float32)
    d = d + .0042 * bump(t + .0720, .0050)                                                          # the seam of the turned-up end
    d = d - .0040 * smooth(-.0700, -.0610, t) * smooth(-.012, -.024, t)
    d = d - .0050 * bump(t + .0950, .0150)                                                          # cloth gathered above it
    d = d + .0030 * bump(s - .052 + .10 * (q[:, 1]), .0130) * smooth(.02, -.05, q[:, 1]) + .0026 * bump(s - .080 - .12 * q[:, 1], .0130) * smooth(-.03, .05, q[:, 1])
    return smax(d, t + .0180, .006)


def jacket_solid(p):
    ax = abs_x(p)
    d = trunk(p) - .0150
    d = smin(d, ell((.105, .010, .580), (.085, .085, .060))(ax), .040)
    a = sleeve(p)
    d = smin(d, a, .020)
    return d


def jacket():
    f = Field((-.390, -.225, .295), (.390, .195, .675), .0027, far=.022)
    whole(f, jacket_solid)

    def body(p):
        x, y, z = np.abs(p[:, 0]), p[:, 1], p[:, 2]
        side = smooth(.105, .135, x) + (y > -.02)
        o = -.0045 * smooth(BAND + .001, BAND - .006, z) * np.clip(side, 0, 1) + .0035 * bump(z - BAND, .0042) * np.clip(side, 0, 1)          # the knitted-in waistband
        return o
    f.d = (f.d + body(_grid(f)).reshape(f.n)).astype(np.float32)
    f.keep(lambda p: HEM + .016 * smooth(-.04, .09, p[:, 1]) - p[:, 2], .006)
    f._op(S(lambda p: trunk(p) - .0050, f), lambda a, b: smax(a, -b, .003), 0)                         # hollow
    f._op(S(lambda p: np.maximum(np.abs(p[:, 0]) - np.interp(p[:, 2], *OPEN_), p[:, 1] + .02), f), lambda a, b: smax(a, -b, .005), 0)     # open at the front
    f._op(S(lambda p: neck_fn(p) - .008, f), lambda a, b: smax(a, -b, .003), 0)
    for sx, m in SIDES:                                                                                # the thick edge of each front
        z = np.linspace(HEM + .008, .560, 20)
        x = np.interp(z, *OPEN_) + .0050
        P = front(jacket_solid, x * sx, z)
        for a, b in zip(P, P[1:]):
            f.add(cone(a + A(0, .0045, 0), b + A(0, .0045, 0), .0066, .0066), .005)
    return f


def _grid(f):
    ax = [f.lo[i] + f.vox * np.arange(f.n[i], dtype=np.float32) for i in range(3)]
    return np.stack(np.meshgrid(*ax, indexing='ij'), -1).reshape(-1, 3)


# --- shearling -------------------------------------------------------------------------------------------------------
LAPEL = np.array([(.0700, .5130), (.0725, .5600), (.0800, .6100), (.0900, .6500), (.1500, .6640), (.1850, .6460), (.1870, .6130), (.1650, .5790), (.1250, .5480), (.0930, .5230)])
ROLL = [A(.118, -.110, .620), A(.154, -.055, .634), A(.160, .010, .641), A(.128, .085, .645), A(.066, .122, .650), A(0, .130, .652)]


def collar():
    f = Field((-.225, -.225, .490), (.225, .190, .730), .0027, far=.022)

    def lapel(p):
        x, y, z = np.abs(p[:, 0]), p[:, 1], p[:, 2]
        o = outline(x, z, LAPEL)
        s = jacket_solid(p)
        return smax(smax(s - .0190, -(s + .004), .004), smax(o, y - .01, .004), .020)
    whole(f, lapel)
    rng = np.random.default_rng(4)
    for sx, m in SIDES:
        R = [.034, .039, .040, .038, .035, .034]
        fleece(f, [q * m for q in ROLL], R, seed=3, lump=.58, step=1.05, k=.012, crowd=5)
        edge = curve(np.array([(.0740, .5160), (.0980, .5270), (.1290, .5500), (.1650, .5790), (.1880, .6120), (.1860, .6440)]), 200)     # big soft tufts round its outer edge
        ln = np.concatenate([[0], np.cumsum(np.linalg.norm(np.diff(edge, axis=0), axis=1))])
        x = .010
        while x < ln[-1]:
            q = edge[np.searchsorted(ln, x)]
            r = .0130 + .0110 * smooth(0, .07, x)
            c = front(jacket_solid, q[0] * sx, q[1], 0)[0] + A(-.35 * r * sx, -.006, .3 * r)
            f.add(ell(c, (r * 1.15, r * .70, r * 1.08)), .009)
            x += r * 1.50
        for i in range(16):                                                                           # and quieter ones over its face
            a, b = rng.uniform(.09, .172), rng.uniform(.548, .652)
            if outline(np.array([a]), np.array([b]), LAPEL)[0] < -.012:
                c = front(jacket_solid, a * sx, b, 0)[0] + A(0, -.0085, 0)
                f.add(ell(c, (.029, .0125, .027)), .011)
    f._op(S(lambda p: neck_fn(p) - .001, f), lambda a, b: smax(a, -b, .004), 0)
    f._op(S(lambda p: trunk(p) - .004, f), lambda a, b: smax(a, -b, .003), 0)
    return f


def cuff_at(p):
    q = p - WRIST
    t = q @ CUFF
    r = q - t[:, None] * CUFF
    return t, np.linalg.norm(r / A(.98, 1.17, .98), axis=1), r                                            # (wider front to back)


def cuff():
    """The left one: a fat rolled band of fleece."""
    f = Field(WRIST - .115, WRIST + .115, .0024, far=.022)

    def fn(p):
        t, r, _ = cuff_at(p)
        u, v = np.abs(r - .0600) - .0130, np.abs(t) - .0140
        d = np.hypot(np.maximum(u, 0), np.maximum(v, 0)) + np.minimum(np.maximum(u, v), 0) - .0150
        return (d - .0050 * (fbm(p * 26, 5, 2) - .5)).astype(np.float32)
    return whole(f, fn)


# --- the wing badges -------------------------------------------------------------------------------------------------
BADGE = A(.262, -.008, .562)                                   # where one sits, on the left arm
_bn = unit(A(.76, -.12, .64))                                 # the way it faces
_bu = unit(np.cross(unit(A(FORE[0], 0, FORE[2])), _bn))        # along its wings; made to point forward
_bu = _bu if _bu[1] < 0 else -_bu
_bv = np.cross(_bu, _bn)
_bv = _bv if _bv[2] > 0 else -_bv


def star(u, v, R=.0315, r=.0140):
    a = np.pi / 2 + np.arange(10) * np.pi / 5
    return outline(u, v, np.stack([np.cos(a), np.sin(a)], 1) * np.where(np.arange(10) % 2, r, R)[:, None])


SHIELD = np.array([(-.0220, .0190), (-.0120, .0215), (0, .0270), (.0120, .0215), (.0220, .0190), (.0215, -.0040), (.0130, -.0190), (0, -.0270), (-.0130, -.0190), (-.0215, -.0040)]) * 1.38
WINGS = [np.array([(.0200, .0200 - i * .0125), (.0720 - i * .0120, .0225 - i * .0150), (.0610 - i * .0120, .0065 - i * .0135), (.0180, .0070 - i * .0120)]) for i in range(3)]


def badge_uv(p):
    q = p * np.where(p[:, :1] < 0, MIRROR, A(1, 1, 1)) - BADGE
    return q @ _bu, q @ _bv


def badge_parts(u, v):
    """Metres inside (negative) its star, shield and each wing feather."""
    w = [outline(np.abs(u), v, q) for q in WINGS]
    return star(u, v - .0005), outline(u, v, SHIELD), np.stack(w)


def badge():
    f = Field(BADGE - .085, BADGE + .085, .0017, far=.022)

    def fn(p):
        u, v = badge_uv(p)
        s, sh, w = badge_parts(u, v)
        b = sleeve_out(p)
        lift = .0042 + .0022 * smooth(.0012, -.0012, sh) + .0014 * smooth(.0012, -.0012, s)
        lift = lift - .0016 * bump(np.sort(np.abs(w), 0)[0], .0011) * (sh > .001)
        o = np.minimum(sh, w.min(0)) - .0008
        d = smax(smax(b - lift, -(b + .004), .001), o, .0022)
        return np.where((p - BADGE) @ _bn > -.045, d, .05).astype(np.float32)
    return whole(f, fn)


def sleeve_out(p):
    return jacket_solid(np.asarray(p, np.float32))


# =====================================================================================================================
# Cargo shorts
# =====================================================================================================================
def shorts_fn(p):
    ax = abs_x(p)
    d = ell((0, -.026, .338), (.158, .128, .100))(p)
    d = smin(d, cone((.104, -.024, .290), (.124, -.004, .218), .0820, .0720)(ax), .024)
    return smin(d, ell((.1270, .0040, .2060), (.0750, .0860, .0400))(ax), .016)                        # it balloons over the turn-up


HEM_C, HEM_R, POCKET = A(.1265, .0210, .1545), A(.0635, .0715), A(.1850, -.0160, .2470)
_px = unit(A(.96, -.28, .06))                                 # out of the pocket
_pz = unit(A(-.10, 0, 1) - _px * (_px @ A(-.10, 0, 1)))
PR = np.stack([np.cross(_px, _pz), _px, _pz], 1)               # its width, out, up


def shorts():
    f = Field((-.262, -.180, .125), (.262, .135, .385), .0025)
    whole(f, shorts_fn)
    hem = lambda p: smax((np.linalg.norm((abs_x(p)[:, :2] - HEM_C[:2]) / HEM_R, axis=1) - 1) * .066, np.abs(p[:, 2] - HEM_C[2]) - .0185, .012)
    f._op(S(hem, f), lambda a, b: smin(a, b, .0020), 0)                                                # the turn-up
    for sx, m in SIDES:
        R = PR * m[:, None]
        c = POCKET * m
        f.add(box(c, (.0430, .0170, .0440), .0100, R), .0040)                                            # the pocket, and the flap over it
        f.add(box(c + R @ A(0, .0060, .0370), (.0475, .0170, .0165), .0065, R @ frame(A(0, .10, 1))), .0012)
        f.cut(box(c + R @ A(0, .0185, -.012), (.0016, .0040, .030), .0010, R), .0020)                    # the pleat down it
        f.cut(cone(c + R @ A(-.045, .0205, .0190), c + R @ A(.045, .0205, .0190), .0022, .0022), .002)
    f.cut(Shape(lambda p: smax((np.linalg.norm((abs_x(p)[:, :2] - HEM_C[:2]) / HEM_R, axis=1) - .86) * .066, p[:, 2] - .162, .004), f.lo, f.lo + f.vox * f.n), .004)
    return f


FIELDS = dict(jacket=jacket, collar=collar, cuff=cuff, badge=badge, shorts=shorts)

# =====================================================================================================================
# Hard things
# =====================================================================================================================
BELT_Z = .3730


def _waist(p):
    q = p.copy()
    q[:, 2] = np.maximum(p[:, 2], .372)
    return form(q)


def belt():
    h = Hard()
    P, N = around(lambda p: _waist(p) - .0060, BELT_Z, 56, lift=0)
    h.strap(P, N, .0265, .0062, closed=True)
    return h


def ring_of(h, outer, inner, t, c, R, n=5, rad=.004):
    """A flat square ring with rounded corners (a buckle): half sizes (x, z), lying in R's x-z, thickness t along its y."""
    def rr(w, d, r):
        out = []
        for cx, cz, a0 in ((w - r, d - r, 0), (-w + r, d - r, np.pi / 2), (-w + r, -d + r, np.pi), (w - r, -d + r, 1.5 * np.pi)):
            out += [(cx + r * np.cos(a0 + np.pi / 2 * i / (n - 1)), cz + r * np.sin(a0 + np.pi / 2 * i / (n - 1))) for i in range(n)]
        return np.array(out)
    b = t * .45
    prof = [(outer, rad * 1.6, -t), (outer, rad * 1.6, t - b), ((outer[0] - b, outer[1] - b), rad * 1.3, t), ((inner[0] + b, inner[1] + b), rad, t), (inner, rad * .8, t - b), (inner, rad * .8, -t)]
    v = [np.stack([q[:, 0], np.full(len(q), -y), q[:, 1]], 1) for (w, d), r, y in prof for q in [rr(w, d, r)]]
    k = len(v[0])
    f = [[i * k + j, i * k + (j + 1) % k, (i + 1) * k + (j + 1) % k, (i + 1) * k + j] for i in range(5) for j in range(k)]
    f += [[5 * k + j, 5 * k + (j + 1) % k, (j + 1) % k, j] for j in range(k)]
    h.put(np.concatenate(v) @ np.asarray(R).T + np.asarray(c), f)


def face_on(fn, x, z):
    """A place on a surface seen from the front, and axes there: across, in, up."""
    P = front(fn, x, z)[0]
    n = grad(fn, P[None])[0]
    n = unit(n * A(1, 1, .3))
    r = unit(np.cross(n, UP)) * -1
    r = r if r[0] > 0 else -r
    return P, np.stack([r, -n, np.cross(r, -n)], 1)


BUCKLE = front(_waist, 0, BELT_Z)[0] + A(.0040, -.0165, 0)


def buckle():
    h = Hard()
    ring_of(h, (.0465, .0350), (.0315, .0215), .0062, BUCKLE, np.eye(3), rad=.0042)
    h.bevel_box(BUCKLE + A(-.0250, -.0010, 0), (.0110, .0042, .0050), b=.0020)                          # the prong, from his right
    return h


@functools.lru_cache(None)
def harness_line(top=.592, low=.452):
    """The strap's middle down the left front of the jacket."""
    z = np.linspace(top, low, 16)
    x = np.interp(z, [.452, .510, .592], [.1430, .1340, .1270])
    P = front(jacket_solid, x, z)
    n = grad(jacket_solid, P)
    return P, n


CLASP = .5160


def harness(m):
    """Strap, its keeper and the bands round the dynamite (dark leather)."""
    h = Hard()
    P, n = harness_line()
    h.strap(P * m, n * m, .0205, .0060)
    q, R = face_on(jacket_solid, .134, CLASP)
    h.bevel_box((q + A(0, -.0100, 0)) * m, (.0165, .0030, .0110), R * m[:, None] * m[None], b=.002)
    return h


def clasp(m):
    h = Hard()
    q, R = face_on(jacket_solid, .134, CLASP)
    ring_of(h, (.0275, .0215), (.0185, .0128), .0040, (q + R @ A(0, -.0105, 0)) * m, R * m[:, None] * m[None], rad=.0030)
    return h


def loops(m):
    """The dark band that holds each stick, and its tab up to the strap."""
    h = Hard()
    for k, c in STICKS.items():
        w = STICK_WAY[k]
        R = frame(w * m)
        r = STICK_R
        h.tube([(r - .001, -.0075), (r + .0034, -.0070), (r + .0040, 0), (r + .0034, .0070), (r - .001, .0075)], (c - w * .004) * m, R, 20)
    a, b = [(STICKS[k] - STICK_WAY[k] * .004) for k in 'ab']
    mid = (a + b) / 2
    x = unit(b - a)
    h.bevel_box((mid + A(0, .006, 0)) * m, (.0300, .0075, .0062), np.stack([x, unit(np.cross(UP, x)), UP], 1) * m[:, None] * m[None], b=.002)
    h.bevel_box((mid + A(.002, .0175, .036)) * m, (.0190, .0040, .0350), b=.003)
    return h


def stick(k, m):
    h = Hard()
    r, L = STICK_R, STICK_H
    R = frame(STICK_WAY[k] * m)
    h.tube([(0, -L), (r * .62, -L), (r * .66, -L + .0045), (r * .90, -L + .0050), (r, -L + .0100), (r, L - .0075), (r * .92, L - .0030), (r * .66, L), (r * .42, L - .0008), (r * .36, L + .0052), (0, L + .0058)], STICKS[k] * m, R, 16)
    c = STICKS[k] + STICK_WAY[k] * (L + .004)
    s = 1 if k == 'a' else -1
    h.rope(np.array([c, c + A(.0010 * s, -.0010, .0070), c + A(-.0030 * s, -.0020, .0120), c + A(-.0020 * s, -.0010, .0170)]) * m, [.0036, .0034, .0032, .0024], 6)
    return h


# --- goggles ---------------------------------------------------------------------------------------------------------
LENS = A(.0745, -.0870, .8930)                                 # the middle of the left lens
LENS_N = unit(A(.33, -.61, .72))                              # the way it faces
_lx = unit(np.cross(LENS_N, unit(A(.10, .30, 1))))
_lx = _lx if _lx[0] > 0 else -_lx
_ly = np.cross(LENS_N, _lx)
LENS_R = np.stack([_lx, _ly if _ly[2] > 0 else -_ly, LENS_N], 1)
OVAL = A(1.0, .74, 1)                                         # lenses are wider than tall


def cups():
    h = Hard()
    prof = [(.0470, -.0560), (.0510, -.0330), (.0522, -.0140), (.0538, -.0110), (.0545, -.0085), (.0562, -.0060), (.0572, 0), (.0565, .0065), (.0535, .0095), (.0490, .0092), (.0462, .0060), (.0450, -.0070)]
    for sx, m in SIDES:
        h.tube(prof, LENS * m, (LENS_R * OVAL) * m[:, None], 28)
    # the bridge between them: a leather tongue with a plate over it
    c = A(0, -.1080, .8850)
    h.bevel_box(c + A(0, .010, 0), (.0260, .0120, .0125), frame(A(0, .62, .78)), b=.004)
    h.bevel_box(c + A(0, -.0030, .0030), (.0125, .0075, .0155), frame(A(0, .62, .78)), b=.003)
    return h


def lenses():
    h = Hard()
    for sx, m in SIDES:
        h.tube([(.0456, -.0050), (.0380, -.0012), (.0250, .0014), (.0120, .0026), (0, .0030)], LENS * m, (LENS_R * OVAL) * m[:, None], 24)
    return h


@functools.lru_cache(None)
def gog_line():
    """The strap's middle round the left of his head, from the cup to the back."""
    pts = [A(.108, -.078, .878), A(.128, -.040, .864), A(.137, .000, .850), A(.128, .050, .826), A(.094, .094, .799), A(.045, .114, .784), A(0, .119, .779)]
    c = curve(np.array(pts), 30)
    P, n = project(skull, c, .0005, 14)
    return P, n


def gog_strap():
    h = Hard()
    P, n = gog_line()
    P2, n2 = P[::-1][1:] * MIRROR, n[::-1][1:] * MIRROR
    h.strap(np.concatenate([P, P2]), np.concatenate([n, n2]), .0235, .0065)
    k = P[-1] + A(0, .0050, -.002)                                                                     # the knot at the back
    h.tube([(0, -.0110), (.0100, -.0090), (.0140, 0), (.0100, .0090), (0, .0110)], k, frame(A(1, 0, 0)), 12)
    return h


def tag():
    """The yellow tab on each temple."""
    h = Hard()
    P, n = gog_line()
    for sx, m in SIDES:
        i = 7
        t = unit(P[i + 1] - P[i - 1])
        nn = unit(n[i] - t * (t @ n[i]))
        R = np.stack([t, -nn, np.cross(t, -nn)], 1)
        h.bevel_box((P[i] + nn * .0070) * m, (.0125, .0040, .0195), R * m[:, None] * m[None], b=.0022)
        h.bevel_box((P[i] + t * .0200 + nn * .0052) * m, (.0032, .0036, .0250), R * m[:, None] * m[None], b=.0020)
    return h


def ties():
    h = Hard()
    for n in ('tie_a', 'tie_b'):
        c = curve(np.array(CLOTH[n][1]), 14)
        w = np.interp(np.linspace(0, 1, 14), [0, .3, .8, 1], [.0060, .0078, .0088, .0050])
        T, N, B = frames(c, A(0, 1, .4))
        ring = [(-1, -.25), (-1, .25), (0, .42), (1, .25), (1, -.25), (0, -.42)]
        v = np.concatenate([[c[i] + B[i] * a * w[i] + N[i] * b * .010 for a, b in ring] for i in range(14)])
        f = [[i * 6 + j, i * 6 + (j + 1) % 6, i * 6 + 6 + (j + 1) % 6, i * 6 + 6 + j] for i in range(13) for j in range(6)] + [list(range(6)), list(range(83, 77, -1))]
        yield n, v, f


# --- crate and bombs -------------------------------------------------------------------------------------------------
RIM_Z, FLOOR = .5600, .4040


def crate():
    h = Hard()
    c = A(0, .2080, .4840)
    b = _tapered(A(.1830, .0790, .0800), .92, c, .010)
    h.put(*b)
    h.bevel_box(A(0, .2070, RIM_Z), (.2050, .0960, .0240), b=.0085)
    h.bevel_box(A(0, .2070, FLOOR + .0030), (.1740, .0790, .0100), b=.0050)                             # the strip round its foot
    for sx in (1, -1):
        for y in (.1330, .2830):
            h.bevel_box(A(.1690 * sx, y, FLOOR + .0110), (.0180, .0125, .0185), b=.0045)
            h.bevel_box(A(.1910 * sx, y - .001 + (.006 if y > .2 else -.006), RIM_Z), (.0190, .0140, .0275), b=.0050)
    h.bevel_box(A(0, .1120, .5000), (.1050, .0300, .0850), b=.0120)                                     # the pad against his back
    for sx in (1, -1):
        h.bevel_box(A(.0420 * sx, .1330, .6120), (.0170, .0130, .0420), frame(A(0, -.30, 1)), b=.0045)   # straps up to his shoulders
    h.bevel_box(A(0, .2000, .6050), (.0200, .0240, .0480), b=.0085)                                     # and the block that keeps the bombs apart
    return h


def _tapered(half, k, c, b):
    import bmesh
    bm = bmesh.new()
    bmesh.ops.create_cube(bm, size=2)
    for v in bm.verts:
        s = 1 if v.co[2] > 0 else k
        v.co = (v.co[0] * half[0] * s, v.co[1] * half[1] * s, v.co[2] * half[2])
    bmesh.ops.bevel(bm, geom=bm.edges[:], offset=b, segments=2, profile=.6, affect='EDGES', clamp_overlap=True)
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    bm.verts.index_update()
    out = np.array([v.co[:] for v in bm.verts]) + c, [[v.index for v in q.verts] for q in bm.faces]
    bm.free()
    return out


HOSE = [A(-.182, .240, .560), A(-.200, .244, .612), A(-.220, .242, .664), A(-.212, .236, .704), A(-.186, .228, .714), A(-.160, .218, .694)]


def hose():
    """The segmented handle that loops up beside his right-hand bomb."""
    h = Hard()
    c = curve(np.array(HOSE), 26)
    r = .0125 + .0014 * (np.arange(26) % 2)
    h.rope(c, r, 10)
    return h


def roll():
    """The bedroll slung under the crate."""
    h = Hard()
    L, r = .1500, .0400
    h.tube([(0, -L), (r * .55, -L), (r * .90, -L + .006), (r, -L + .016), (r, L - .016), (r * .90, L - .006), (r * .55, L), (0, L)], A(0, .2030, .3720), frame(A(1, 0, 0)) * A(1, 1, 1), 22)
    return h


def roll_straps():
    h = Hard()
    for x in (-.088, .088):
        h.tube([(.0390, -.0110), (.0436, -.0095), (.0442, 0), (.0436, .0095), (.0390, .0110)], A(x, .2030, .3720), frame(A(1, 0, 0)), 22)
        h.bevel_box(A(x, .2030, .4040), (.0110, .0440, .0060), b=.002)
    return h


def pouches():
    """A leather pouch on each hip, on the belt behind his hands."""
    h = Hard()
    for sx, m in SIDES:
        n = unit(A(.93, .36, 0))
        R = np.stack([np.cross(n, UP), n, UP], 1)
        c = A(.1660, .0420, .3560)
        R_ = R * m[:, None] * m[None]
        h.bevel_box(c * m, (.0360, .0290, .0400), R_, b=.0120)
        h.bevel_box((c + R @ A(0, .0060, .0240)) * m, (.0385, .0300, .0205), R_, b=.0080)
        h.bevel_box((c + R @ A(0, .0330, .0020)) * m, (.0085, .0060, .0150), R_, b=.0030)
    return h


def bomb(m):
    h = Hard()
    t = np.linspace(np.pi, .02, 19)
    h.tube([(BOMB_R * np.sin(a) if 0 < i < 18 else 0, BOMB_R * np.cos(a)) for i, a in enumerate(t)], BOMB * m, None, 28)
    return h


def neck_cap(m):
    h = Hard()
    h.tube([(.0400, .0660), (.0405, .0790), (.0370, .0815), (.0345, .0825), (.0350, .1010), (.0325, .1045), (.0200, .1050), (.0170, .1020), (0, .1020)], BOMB * m, None, 20)
    return h


def fuse(m):
    h = Hard()
    c = curve(np.array([BOMB * m + q for q in FUSE]), 25)
    r = .0142 + .0022 * np.abs(np.sin(np.linspace(0, np.pi * 6, 25))) ** .5
    r[-3:] = [.0158, .0146, .0115]
    h.rope(c, r, 9)
    return h


def parts():
    from sculpt import soft
    out = [soft('jacket', 'jacket', 4200, 'jacket'), soft('collar', 'fleece', 2700, 'collar'), soft('shorts', 'shorts', 2700, 'shorts')]
    one = lambda n, painter, h, w: out.append((n, painter, *h.out(), None, w))
    one('belt', 'belt', belt(), 'hips')
    one('buckle', 'steel', buckle(), 'hips')
    one('pouches', 'pack', pouches(), 'hips')
    for s, m in (('.l', A(1, 1, 1)), ('.r', MIRROR)):
        flip = None if s == '.l' else MIRROR
        out += [soft('cuff' + s, 'fleece', 800, 'cuff' + s, 'cuff', flip), soft('badge' + s, 'badge', 950, 'arm' + s, 'badge', flip)]
        one('harness' + s, 'strap', harness(m), 'jacket_front')
        one('clasp' + s, 'steel', clasp(m), 'jacket_front')
        one('loops' + s, 'strap', loops(m), 'jacket' + s)
        for k in STICKS:
            one(f'stick_{k}{s}', 'stick', stick(k, m), f'stick_{k}{s}')
        one('bomb' + s, 'bomb', bomb(m), 'bomb' + s)
        one('neck_cap' + s, 'iron', neck_cap(m), 'bomb' + s)
        one('fuse' + s, 'fuse', fuse(m), 'fusing' + s)
    one('cups', 'goggles', cups(), 'goggles')
    one('lenses', 'lens', lenses(), 'goggles')
    one('gog_strap', 'strap', gog_strap(), 'strap_front')
    one('tag', 'tag', tag(), 'head')
    for n, v, f in ties():
        out.append((n, 'strap', v, f, None, n))
    one('crate', 'crate', crate(), 'crate')
    one('hose', 'hose', hose(), 'crate')
    one('roll', 'roll', roll(), 'crate')
    one('roll_straps', 'strap', roll_straps(), 'crate')
    return out
