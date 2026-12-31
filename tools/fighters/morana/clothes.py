"""What Morana wears: a mechanic's overall (one piece: trunk, rolled sleeves, trousers tucked into her boots) with its pockets, lapels and folds, the
rolled cuffs, belt and pouches, boots. Measured off the front, side and back views of handoff/wasp/morana-turnaround.jpg."""
import functools

import numpy as np

from anatomy import *
from forms import curve
from organic import *
from sdf import *
from solid import Hard, around

UP = A(0, 0, 1)
abs_x = lambda p: np.stack([np.abs(p[:, 0]), p[:, 1], p[:, 2]], 1)
at_z = lambda T: (lambda c: (lambda z: [np.interp(z, c[::-1, 0], c[::-1, k]) for k in range(1, c.shape[1])]))(curve(np.array(T, float), 90))

# her trunk, top to bottom: height, half width, front, back
TRUNK = at_z([(.818, .070, -.020, .062), (.798, .096, -.034, .076), (.775, .108, -.054, .089), (.750, .107, -.072, .095), (.720, .1035, -.085, .097), (.690, .0975, -.0905, .094), (.660, .0880, -.087, .088),
              (.635, .0805, -.079, .080), (.612, .0755, -.070, .071), (.592, .0755, -.0665, .067), (.574, .0780, -.0660, .068), (.558, .0755, -.0635, .069), (.545, .0830, -.0645, .075), (.520, .0985, -.0665, .082), (.490, .1070, -.0690, .084),
              (.455, .1050, -.0680, .078), (.425, .0950, -.0600, .062)])
# a leg (left), top to bottom: height, middle across, middle front to back, half width, half depth
LEG = at_z([(.500, .052, .006, .0550, .0730), (.451, .0640, -.004, .0540, .0670), (.410, .0745, -.011, .0490, .0600), (.369, .0845, -.016, .0440, .0530), (.329, .0910, -.0150, .0395, .0460), (.288, .0975, -.0110, .0360, .0425),
            (.247, .1040, .0080, .0372, .0430), (.206, .1080, .0320, .0395, .0440), (.178, .1120, .0430, .0420, .0445), (.160, .1115, .0480, .0405, .0415), (.140, .1105, .0490, .0330, .0340)])
CUFF_C, CUFF_A = A(.170, .0365, .668), unit(A(.56, .05, -.83))


def oval(u, v, w, h, n=2.0):
    u, v = np.abs(u) / w, np.abs(v) / h
    return ((u ** n + v ** n) ** (1 / n) - 1) * np.minimum(w, h)


def trunk(p):
    x, y, z = p.T
    w, a, b = TRUNK(z)
    d = oval(x, y - (a + b) / 2, w, (b - a) / 2, 2.35)
    return smax(d, np.maximum(z - .812, .428 - z), .02)


def leg(p):
    x, y, z = np.abs(p[:, 0]), p[:, 1], p[:, 2]
    cx, cy, rx, ry = LEG(z)
    return smax(oval(x - cx, y - cy, rx, ry, 2.15), np.maximum(z - .505, .138 - z), .01)


def sleeve(p):
    q = abs_x(p) * A(1, .90, 1)
    s = A(1, .90, 1)
    d = smin(ball(SHOULDER * s + A(-.004, 0, -.001), .0455)(q), cone(SHOULDER * s, CUFF_C * s, .0440, .0355)(q), .012)
    return smax(d, (abs_x(p) - CUFF_C) @ CUFF_A - .004, .002)


def body(p):
    """The overall without its folds and pockets."""
    d = smin(trunk(p), leg(p), .022)
    return smin(d, sleeve(p), .030)


def polyline(f, pts, r, deep, k, add=False, m=None):
    """A fold laid on the surface: a groove (or, add, a ridge) along points near it."""
    P = curve(np.array(pts, float), max(8, 4 * len(pts)))
    for sm in ((A(1, 1, 1), MIRROR) if m is None else (m,)):
        Q, n = project(body, P * sm, 0, 10)
        t = np.linspace(0, 1, len(Q))
        w = np.clip(np.sin(np.pi * np.clip(t * .94 + .03, 0, 1)), 0, 1) ** .6
        Q = Q + n * (r * w[:, None] - deep * w[:, None]) if not add else Q - n * (r - deep) * w[:, None]
        for i in range(len(Q) - 1):
            c = cone(Q[i], Q[i + 1], r * max(.15, w[i]), r * max(.15, w[i + 1]))
            f.add(c, k) if add else f.cut(c, k)


def slab(f, outline2d, lift, k=.0015, front=True, base=None):
    """A flat piece laid on the overall: where outline2d(p) is negative, it stands `lift` off the surface."""
    base = base or f.fn()

    def g(p):
        d = np.full(len(p), f.far, np.float32)
        b = base(p)
        i = np.nonzero((np.abs(b) < .02) & ((p[:, 1] < 0) if front else True))[0]
        d[i] = smax(b[i] - lift, outline2d(p[i]), k)
        return d
    return whole(f, g)


poly = lambda P: (lambda p: outline(np.abs(p[:, 0]), p[:, 2], np.array(P, float)))
POCKET = [(.0290, .7030), (.0800, .7040), (.0790, .6500), (.0750, .6440), (.0350, .6420), (.0300, .6470)]
FLAP = [(.0270, .7075), (.0815, .7085), (.0815, .6900), (.0545, .6795), (.0270, .6890)]
LAPEL = [(.0000, .6915), (.0520, .7340), (.0445, .7425), (.0620, .7560), (.0820, .7640), (.0450, .7830), (.0000, .7170)]
PLACKET = lambda p: np.maximum(np.abs(p[:, 0] - .0023) - .0092, np.maximum(p[:, 2] - .700, .560 - p[:, 2]))
CARGO_N = unit(A(.86, -.51, .02))
CARGO_C = A(.0745, -.0110, .4100) + CARGO_N * .0400
CARGO_R = np.stack([np.cross(UP, CARGO_N), CARGO_N, UP], 1)
NECK_V = lambda p: outline(np.abs(p[:, 0]), p[:, 2], np.array([(0, .7130), (.0400, .7700), (.0700, .8600), (0, .8600)]))
SEAM_N = unit(A(.99, .02, -.12))                                              # the plane her sleeve is sewn in at


def suit():
    f = Field((-.220, -.108, .134), (.220, .114, .822), .0024, far=.026)
    whole(f, body)
    f._op(S(lambda p: smax(NECK_V(p), p[:, 1] + .010, .004), f), lambda a, b: smax(a, -b, .004), 0)           # open at the neck
    # folds: soft broad ones first, then the creases drawn on the sheet
    P = polyline
    for pts, r, dp in ((((.088, .020, .598), (.070, .060, .612), (.030, .080, .604)), .010, .0018),
                       (((.092, -.040, .722), (.076, -.075, .706), (.070, -.090, .690)), .007, .0011), (((.100, -.040, .738), (.080, -.080, .728), (.062, -.088, .728)), .008, .0014),
                       (((.016, -.060, .452), (.050, -.075, .474), (.088, -.060, .492)), .010, .0016), (((.018, -.060, .440), (.050, -.075, .444), (.082, -.060, .452)), .010, .0013), (((.030, -.055, .420), (.056, -.072, .400), (.074, -.060, .372)), .009, .0014),
                       (((.020, .060, .450), (.056, .080, .462), (.095, .060, .480)), .010, .0022),
                       (((.062, -.050, .306), (.082, -.066, .322), (.112, -.050, .326)), .010, .0012), (((.060, -.045, .262), (.084, -.058, .252), (.110, -.040, .262)), .010, .0016), (((.076, -.030, .244), (.102, -.046, .228), (.132, -.018, .232)), .009, .0014),
                       (((.060, .020, .304), (.090, .036, .290), (.120, .020, .296)), .009, .0026), (((.066, .024, .276), (.092, .044, .272), (.122, .022, .284)), .008, .0020),
                       (((.072, .010, .200), (.092, -.014, .188), (.116, .000, .192)), .008, .0026), (((.090, .000, .178), (.120, .004, .184), (.146, .036, .198)), .007, .0026), (((.072, .050, .190), (.104, .080, .180), (.140, .052, .194)), .008, .0028)):
        P(f, pts, r, dp, .012)
    for m, pts, r, dp in ((SIDES[0][1], ((.086, -.040, .606), (.070, -.072, .594), (.046, -.090, .588)), .008, .0014), (SIDES[0][1], ((.086, -.030, .632), (.078, -.060, .620), (.064, -.082, .616)), .007, .0010),
                          (SIDES[1][1], ((.086, -.040, .588), (.068, -.074, .582), (.040, -.090, .586)), .008, .0014), (SIDES[1][1], ((.086, -.030, .616), (.074, -.066, .610), (.058, -.086, .618)), .008, .0012)):
        P(f, pts, r, dp, .012, m=m)                                                                                     # her waist, drawn in by the belt: not the same on both sides
    for pts, r, dp in ((((.074, -.030, .176), (.100, -.012, .176), (.128, .010, .170)), .008, .0030), (((.070, .046, .180), (.108, .085, .170), (.146, .050, .182)), .008, .0030)):
        P(f, pts, r, dp, .014, add=True)                                                                                # and what stands up between them
    q = CUFF_A
    for a0, s in ((-.055, 1.0), (-.036, -.8), (-.022, .7)):                                                   # the sleeve, bunched above its cuff
        t = np.linspace(-1.4, 2.2, 8)
        R = frame(CUFF_A)
        pts = [CUFF_C + q * (a0 + .010 * s * np.sin(b)) + R @ A(np.cos(b), np.sin(b), 0) * .042 for b in t]
        P(f, pts, .008, .0026, .008)
    f._op(S(lambda p: np.maximum(np.abs((abs_x(p) - SHOULDER + A(.014, 0, 0)) @ SEAM_N) - .0008, np.maximum(np.abs(body(p)) - .0020, .690 - p[:, 2])), f), lambda a, b: smax(a, -b, .0016), 0)       # the sleeve's seam
    base = f.fn()
    slab(f, PLACKET, .0030, base=base)
    slab(f, poly(POCKET), .0036, base=base)
    slab(f, poly(FLAP), .0072, base=base)
    slab(f, poly(LAPEL), .0066, base=base)
    slab(f, lambda p: np.maximum(np.abs(p[:, 0] - .0023) - .0090, np.maximum(p[:, 2] - .545, .453 - p[:, 2])), .0018, base=base)     # fly
    for sx, m in SIDES:
        C, R = CARGO_C * m, np.diag(m) @ CARGO_R
        f.add(box(C, (.0265, .0120, .0410), .0060, R), .0045)
        f.add(box(C + (UP * .0320 + CARGO_N * m * .0040), (.0290, .0125, .0145), .0045, R), .0010)
        f.cut(box(C + (UP * .0165 + CARGO_N * m * .0135), (.0300, .0030, .0012), .0006, R), .0014)
        for x in (.0420, .0660):                                                                               # the pocket's pleat
            f.cut(cone(*(front(f.fn(), x * m[0], z)[0] for z in (.6790, .6460)), .0010, .0010), .0012)
    return f


def cuff():
    """The rolled end of the left sleeve: a band turned up over itself."""
    f = Field((.105, -.030, .612), (.235, .105, .722), .0022, far=.022)
    R = frame(CUFF_A)

    def g(p):
        q = (p - CUFF_C) @ R
        h = q[:, 2]
        a = np.arctan2(q[:, 1], q[:, 0])
        r = np.hypot(q[:, 0], q[:, 1] / 1.10)
        r0 = .0350 + .0018 * np.sin(3 * a + 1) + .0010 * np.sin(7 * a)
        t = .0062 + .0014 * np.sin(2 * a + 2.0)
        u, v = np.abs(r - r0) - t * .5, np.abs(h - .0015 * np.sin(2 * a)) - (.0200 - .0045)
        d = np.hypot(np.maximum(u, 0), np.maximum(v, 0)) + np.minimum(np.maximum(u, v), 0) - .0045
        lip = h - (.0060 + .0035 * np.sin(a * 2 + .6))                                       # where the turn-up ends: a step
        d = d + .0016 * smooth(-.0008, .0008, lip)
        return d + .0016 * bump(np.sin(4 * a + h * 60) - .9, .5) * smooth(.02, .0, np.abs(h))
    whole(f, g)
    f.add(cone(CUFF_C - CUFF_A * .012, CUFF_C + CUFF_A * .006, .0330, .0330), .001)               # (closed, dark, round the arm)
    return f


# =====================================================================================================================
SHAFT = at_z([(.166, .1120, .0470, .0420, .0435), (.158, .1120, .0470, .0412, .0428), (.140, .1130, .0480, .0385, .0405), (.118, .1150, .0500, .0350, .0372), (.098, .1175, .0510, .0318, .0342), (.080, .1190, .0500, .0322, .0360),
              (.060, .1200, .0480, .0338, .0390), (.030, .1200, .0480, .0350, .0410)])
SOLE = [(A(.1200, .0560), .0315), (A(.1520, -.0160), .0335), (A(.1615, -.0400), .0325)]


def footprint(p):
    q = p[:, :2]
    d = None
    for (a, r0), (b, r1) in zip(SOLE, SOLE[1:]):
        ab = b - a
        t = np.clip((q - a) @ ab / (ab @ ab), 0, 1)
        e = np.linalg.norm(q - a - t[:, None] * ab, axis=1) - (r0 + (r1 - r0) * t)
        d = e if d is None else smin(d, e, .01)
    return d


def boot():
    f = Field((.070, -.095, -.004), (.215, .112, .172), .0020, far=.022)
    across = np.cross(UP, TOE_WAY)
    R = np.stack([across, TOE_WAY, UP], 1)

    def g(p):
        cx, cy, rx, ry = SHAFT(p[:, 2])
        d = smax(oval(p[:, 0] - cx, p[:, 1] - cy, rx, ry), np.maximum(p[:, 2] - .1600, .016 - p[:, 2]), .003)
        d = smin(d, cone((.1230, .0320, .0540), (.1480, -.0100, .0340), .0310, .0240)(p), .020)
        d = smin(d, ell((.1590, -.0350, .0300), (.0365, .0430, .0240), R)(p), .014)
        d = smin(d, ell((.1195, .0560, .0420), (.0325, .0355, .0330))(p), .012)
        return smax(d, .016 - p[:, 2], .002)
    whole(f, g)
    f.add(Shape(lambda p: np.hypot(oval(p[:, 0] - .112, p[:, 1] - .047, .0405, .0420), p[:, 2] - .1555) - .0034, (.06, 0, .145), (.16, .1, .165)), .0012)          # the rolled top
    s = f.fn()
    for pts, r, dp in (([(.088, .030, .092), (.112, .012, .088), (.148, .030, .094)], .0060, .0022), ([(.090, .028, .078), (.122, .004, .072), (.156, .030, .080)], .0065, .0026), ([(.088, .055, .104), (.116, .086, .098), (.148, .056, .106)], .0060, .0020),
                       ([(.082, .040, .118), (.108, .012, .112), (.138, .018, .120)], .0060, .0014)):
        Q, n = project(s, curve(np.array(pts), 14), 0, 10)
        w = np.sin(np.pi * np.linspace(.06, .94, 14)) ** .6
        for i in range(13):
            f.cut(cone(Q[i] + n[i] * (r - dp) * 1.0, Q[i + 1] + n[i + 1] * (r - dp), r * w[i], r * w[i + 1]), .006)
    cap = A(.1430, -.0110, 0)                                                                   # the toe cap's seam
    f._op(S(lambda p: np.maximum(np.abs((p - cap) @ TOE_WAY - 5 * ((p - cap) @ across) ** 2) - .0009, np.abs(s(p)) - .0016), f), lambda a, b: smax(a, -b, .0012), 0)
    # the sole: a welted slab, cut away under the arch, notched all round
    def sole(p):
        z = p[:, 2]
        along_ = (p - A(.1190, .0560, 0)) @ TOE_WAY
        d = footprint(p) - .0045
        n = np.minimum(np.abs((along_ + .022) % .0220 - .0110) - .0018, 9)
        ring = smax(-(d + .0055), np.maximum(n, z - .0085), .0008)                               # notches
        arch = np.maximum(np.maximum(z - .0070, .0290 - along_), along_ - .0420)
        d = smax(d, np.maximum(z - .0200, -z), .0022)
        d = smax(d, -ring, .0010)
        return smax(d, -arch, .0014)
    f._op(S(sole, f), lambda a, b: smin(a, b, .0010), 0)
    return f


# =====================================================================================================================
BELT_Z, BELT_H = .5540, .0150


def _ring(z, n=48, lift=.0):
    P, n_ = around(lambda p: smin(trunk(p), leg(p), .022), z, n, lift=lift)
    return P, n_


def belt():
    """The leather strap, its keeper and tongue."""
    h = Hard()
    P, n = _ring(BELT_Z, 56, .0040)
    h.strap(P, n, BELT_H, .0048, closed=True)
    # the free end, laid over it to her left of the buckle
    a = np.linspace(.10, .74, 9)
    Q, m = around(lambda p: smin(trunk(p), leg(p), .022), BELT_Z, 9, lift=.0084, arc=(a[0], a[-1]))
    h.strap(Q, m, BELT_H * .86, .0034)
    Q, m = around(lambda p: smin(trunk(p), leg(p), .022), BELT_Z, 5, lift=.0118, arc=(.50, .62))
    h.strap(Q, m, BELT_H * 1.14, .0030)
    return h.out()


def buckle():
    h = Hard()
    P, n = around(trunk, BELT_Z, 3, lift=.0135, arc=(-.02, .02))
    c = P[1] + A(0, -.0010, 0)
    w, t, r = .0215, .0180, .0033
    for a, b in (((-w, -t), (w, -t)), ((w, -t), (w, t)), ((w, t), (-w, t)), ((-w, t), (-w, -t))):
        a, b = A(a[0], 0, a[1]), A(b[0], 0, b[1])
        d = b - a
        L = np.linalg.norm(d) / 2 + r
        R = np.stack([d / np.linalg.norm(d), A(0, 1, 0), np.cross(d / np.linalg.norm(d), A(0, 1, 0))], 1)
        h.bevel_box(c + (a + b) / 2, (L, .0034, r), R, .0014)
    h.bevel_box(c + A(-.0040, -.0024, .0004), (.0170, .0022, .0020), None, .0010)                 # its prong
    return h.out()


def pouches():
    """Two leather pouches on her left hip, a small one behind on her right. (The vials of the sheet are left off: the owner.)"""
    h, s = Hard(), Hard()
    for a, w, t, hh, z in ((.86, .0200, .0125, .0270, .5480), (1.42, .0165, .0120, .0245, .5510), (-1.32, .0170, .0115, .0225, .5500)):
        P, n = around(lambda p: smin(trunk(p), leg(p), .022), BELT_Z, 3, lift=0, arc=(a - .01, a + .01))
        c, nr = P[1] + n[1] * (t + .0100), n[1]
        R = np.stack([np.cross(UP, nr), nr, UP], 1)
        q = lambda x, y, z_: A(0, 0, z - BELT_Z) + c + R @ A(x, y, z_)
        h.bevel_box(q(0, 0, 0), (w, t, hh), R, .0045)
        h.bevel_box(q(0, .0020, hh * .52), (w * 1.09, t * 1.06, hh * .50), R, .0040)                  # the flap
        h.bevel_box(q(0, t + .0022, hh * .05), (w * .34, .0022, hh * .26), R, .0016)                  # its tab
        s.tube([(0, .0030), (.0024, .0024), (.0030, .0008), (.0030, -.001)], q(0, t + .0042, -hh * .03), frame(nr), 8)
    return h.out(), s.out()


def buttons():
    """On the chest pockets' flaps and the cargo pockets'."""
    h = Hard()
    prof = [(0, .0020), (.0022, .0024), (.0040, .0016), (.0044, -.001)]
    for sx, m in SIDES:
        c = front(body, .0545 * sx, .6900)[0]
        h.tube(prof, c + A(0, -.0072, 0), frame(A(.12 * sx, -1, 0)), 10)
        h.tube(prof, (CARGO_C + UP * .0290 + CARGO_N * .0172) * m, frame(CARGO_N * m), 10)
    return h.out()


PATCH_N = unit(A(.93, -.20, .30))
PATCH_C = A(.1520, .0240, .7520)


PATCH_R = .0262


def patch():
    """A leather patch sewn to each shoulder: a round one on her left, a square one on her right."""
    h = Hard()
    U = unit(np.cross(UP, PATCH_N))
    V_ = np.cross(PATCH_N, U)
    n = 9
    for sx, m in SIDES:
        g = np.zeros((n, n, 3))
        for i, a in enumerate(np.linspace(-1, 1, n)):
            for j, b in enumerate(np.linspace(-1, 1, n)):
                if sx > 0:
                    r, t = max(abs(a), abs(b)), np.arctan2(b, a)
                    k = r / max(1e-6, np.hypot(a, b)) * PATCH_R * (1 + .035 * np.cos(8 * t) * r)
                    g[i, j] = PATCH_C + U * a * k + V_ * b * k
                else:
                    wob = 1 + .05 * np.sin(5 * a + 2 * b) * (abs(b) > .9) + .05 * np.sin(6 * b + a) * (abs(a) > .9)
                    g[i, j] = PATCH_C + U * a * .0235 * wob + V_ * b * .0250 * wob
        q, nr = project(body, g.reshape(-1, 3), .0026, 12)
        q = q.reshape(n, n, 3) * m
        h.sheet(q if sx > 0 else q[::-1], .0030, .6)
    return h.out()


FIELDS = dict(suit=suit, cuff=cuff, boot=boot)
