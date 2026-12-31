"""The gas mask: a piece of its own over her bare face, straps and all, so it can come off. Low in each cheek is a collared hole, and her own
pincers come out through them (they swing outward to do it: anatomy.jaw_out)."""

import numpy as np

import skull
from anatomy import *
from forms import curve
from organic import *
from sdf import *
from solid import Hard

UP = A(0, 0, 1)
LENS_C, LENS_N, LENS_R = A(.0530, -.0890, .8940), unit(A(.36, -.93, .02)), .0290
CAN_C, CAN_N = A(0, -.1300, .8030), unit(A(0, -.930, -.350))
EDGE = curve(np.array([(.980, -.130), (.965, -.0960), (.957, -.0780), (.942, -.0520), (.920, -.0270), (.896, -.0100), (.860, -.0090), (.835, -.0140), (.812, -.0260), (.788, -.0460), (.765, -.0720), (.740, -.10)]), 80)
rear = lambda z: np.interp(z, EDGE[::-1, 0], EDGE[::-1, 1])              # how far back it reaches at each height


TURN, MOVE = jaw_out()
COLLAR = up_(406)                                                         # how far down her pincer the collar round it reaches (on the pincer at rest)


def at_rest(p):
    """Places round her pincers as they sit while the mask is on -> the same places round them at rest (her left; both sides)."""
    q = np.stack([np.abs(p[:, 0]), p[:, 1], p[:, 2]], 1)
    return ((q - MAND[0] - MOVE) @ TURN + MAND[0]).astype(np.float32)


put_out = lambda q: (np.asarray(q, float) - MAND[0]) @ TURN.T + MAND[0] + MOVE                      # and back


def hole(p, room=.0024):
    q = at_rest(p)
    return smax(skull.fang_d(q) - room, q[:, 2] - .858, .002)


def _collar(p):
    q = at_rest(p)
    return smax(smax(skull.fang_d(q) - .0082, COLLAR - q[:, 2], .003), q[:, 2] - .856, .003)


def cast(p):
    """The head it was made over: a little fuller than hers, so nothing of her face comes through it."""
    return smin(skull.skull(p) - .0022, ell((0, -.0500, .8330), (.0480, .0430, .0270))(p), .020)


def _under(p):
    return smin(smin(cast(p), skull._ball(p) - .0070, .014), ell((0, -.0660, .8500), (.0330, .0350, .0300))(p), .012)


def form(p):
    """Its outside."""
    q = np.stack([np.abs(p[:, 0]), p[:, 1], p[:, 2]], 1)
    d = _under(p) - .0086
    d = smin(d, rod((0, -.0600, .8300), CAN_C - CAN_N * .0200, .0440, .0340)(p), .030)
    d = smin(d, ell((0, -.0720, .8080), (.0470, .0520, .0340))(p), .022)
    d = smin(d, _collar(p), .010)
    return smin(d, rod(LENS_C - LENS_N * .034, LENS_C - LENS_N * .0080, .0420, .0400)(q), .012)


def shell_():
    f = Field((-.108, -.160, .752), (.108, .002, .974), .0018, far=.02)
    whole(f, form)
    s = f.fn()
    x0 = lambda p: np.abs(p[:, 0])
    seam = lambda p: np.where(p[:, 2] > .8700, x0(p), 9)                                        # one down the forehead
    f.d = (f.d - (.0022 * bump(seam(_grid(f)), .0034) - .0012 * bump(seam(_grid(f)), .0010)).reshape(f.n)).astype(np.float32)

    def rib(p):                                                                                  # and a raised piece down the nose, its shoulders running to the lenses
        x, z = x0(p), p[:, 2]
        top = .8700 - 1.6 * np.maximum(0, x - .004) ** 1.1 * 1.2
        return smax(smax(s(p) - .0026, z - top, .001), np.maximum(.8260 - z, x - .0300 - .20 * np.maximum(0, .87 - z)), .001)
    f._op(S(rib, f), lambda a, b: smin(a, b, .0012), 0)
    f._op(S(lambda p: smax(np.abs(p[:, 1] - rear(p[:, 2]) + .0040) - .0030, np.abs(form(p)) - .0024, .001), f), lambda a, b: smin(a, b, .003), 0)      # its rolled edge
    f._op(S(lambda p: _under(p) - .0032, f), lambda a, b: smax(a, -b, .001), 0)                       # hollow
    f._op(S(lambda p: smax(cone((0, -.060, .838), (0, -.104, .808), .0340, .0280)(p), -p[:, 2] + .775, .003), f), lambda a, b: smax(a, -b, .001), 0)
    f._op(S(lambda p: p[:, 1] - rear(p[:, 2]), f), lambda a, b: smax(a, b, .0020), 0)
    f._op(S(hole, f), lambda a, b: smax(a, -b, .0012), 0)                                             # where her pincers come out
    for sx, m in SIDES:
        f.cut(cone((LENS_C - LENS_N * .06) * m, (LENS_C + LENS_N * .03) * m, .0290, .0290), .001)
    for sx, m in SIDES:                                                                        # creases in the rubber
        for pts, r, dp in (([(.078, -.060, .858), (.068, -.082, .846), (.052, -.100, .846)], .0045, .0016), ([(.030, -.090, .930), (.050, -.082, .940), (.070, -.060, .932)], .0050, .0014)):
            Q, n = project(form, curve(np.array(pts), 12) * m, 0, 10)
            w = np.sin(np.pi * np.linspace(.08, .92, 12))
            for i in range(11):
                f.cut(cone(Q[i] + n[i] * (r - dp), Q[i + 1] + n[i + 1] * (r - dp), r * w[i], r * w[i + 1]), .004)
    return f


def _grid(f):
    ax = [f.lo[i] + f.vox * np.arange(f.n[i], dtype=np.float32) for i in range(3)]
    return np.stack(np.meshgrid(*ax, indexing='ij'), -1).reshape(-1, 3)


def brass():
    """The rings of its lenses; the filter's drum, rim, hub and spokes."""
    h, dark = Hard(), Hard()
    for sx, m in SIDES:
        F = frame(LENS_N * m)
        h.tube([(.0285, -.0100), (.0372, -.0100), (.0380, -.0070), (.0380, -.0020), (.0368, .0006), (.0350, .0012), (.0344, .0030), (.0325, .0040), (.0303, .0034), (.0290, .0014), (.0285, -.0060)], LENS_C * m, F, 28)
    F = frame(CAN_N)
    h.tube([(.0290, -.0260), (.0318, -.0250), (.0318, -.0160), (.0292, -.0145), (.0292, -.0110), (.0326, -.0090), (.0330, -.0010), (.0312, .0020), (.0280, .0026), (.0252, .0010), (.0246, -.0040)], CAN_C, F, 26)
    h.tube([(0, .0022), (.0060, .0024), (.0088, .0012), (.0094, -.0010), (.0094, -.0050)], CAN_C, F, 14)
    for i in range(8):
        a = np.pi * (i + .5) / 4
        d = F @ A(np.cos(a), np.sin(a), 0)
        h.bevel_box(CAN_C + d * .0170 + CAN_N * -.0014, (.0085, .0022, .0020), np.stack([d, np.cross(CAN_N, d), CAN_N], 1), .0008)
    dark.tube([(0, -.0050), (.0246, -.0050), (.0250, -.0070)], CAN_C, F, 24)
    return h.out(), dark.out()


def ports():
    """A steel rim round each of those holes, to her pincer's own outline."""
    h = Hard()
    t = np.linspace(0, 2 * np.pi, 24, endpoint=False)
    o, i, r, f = (np.interp(405, FANG[:, 0], FANG[:, j]) for j in (1, 2, 4, 5))
    a, b = (o - i) / 2 * PX + .0056, (f - r) / 2 * PX + .0056
    Q = np.stack([wide((o + i) / 2) + a * np.cos(t), deep((r + f) / 2) + b * np.sin(t), 0 * t + COLLAR + .0006], 1)
    for sx, m in SIDES:
        h.rope(put_out(Q) * m, .0030, 7, closed=True)
    return h.out()


def lay(P, lift):
    q, n = project(skull.shells, np.array(P, float), lift, 14)
    return q, n


def straps():
    h, b, k = Hard(), Hard(), Hard()
    P, n = lay([(0, -.004 - .10 * np.cos(a), .896 + .11 * np.sin(a)) for a in np.linspace(.62, np.pi - .34, 20)], .0012)
    h.strap(P, n, .0150, .0036)
    a = np.linspace(.10, np.pi - .10, 27)                                                           # round the back, temple to temple
    P, n = lay([(.10 * np.cos(x), -.002 + .10 * np.sin(x), .9080 + .0190 * np.sin(x)) for x in a], .0012)
    h.strap(P, n, .0098, .0036)
    P, n = lay([(.10 * np.cos(x), -.002 + .10 * np.sin(x), .8470 + .0230 * np.sin(x)) for x in np.linspace(-.05, np.pi + .05, 27)], .0012)
    h.strap(P, n, .0088, .0036)
    P, n = lay([(0, .08, .930)], .0050)                                                              # the plate where they cross
    h.bevel_box(P[0], (.0170, .0026, .0125), np.stack([A(1, 0, 0), n[0], np.cross(A(1, 0, 0), n[0])], 1), .0020)
    def frame_(c, nr, up, w, t_, r):
        x = np.cross(up, nr)
        for (ax, az), (bx, bz) in zip([(-w, -t_), (w, -t_), (w, t_), (-w, t_)], [(w, -t_), (w, t_), (-w, t_), (-w, -t_)]):
            a_, b_ = c + x * ax + up * az, c + x * bx + up * bz
            d = unit(b_ - a_)
            b.bevel_box((a_ + b_) / 2, (np.linalg.norm(b_ - a_) / 2 + r, r * .8, r), np.stack([d, nr, np.cross(d, nr)], 1), r * .4)
    c = A(0, -.0855, .9540)
    q, n = project(form, c[None], .0040, 14)
    frame_(q[0], n[0], unit(UP - n[0] * n[0][2]), .0145, .0082, .0030)
    k.bevel_box(q[0] - n[0] * .0012, (.0100, .0016, .0050), np.stack([A(1, 0, 0), n[0], np.cross(A(1, 0, 0), n[0])], 1), .0010)
    for sx, m in SIDES:
        for c, w, t_ in ((A(.0900, -.0040, .9095), .0085, .0120), (A(.0860, -.0040, .8490), .0075, .0105)):
            q, n = project(skull.shells, c[None], .0072, 14)
            frame_(q[0] * m, n[0] * m, unit(UP - n[0] * n[0][2]) * A(m[0], 1, 1), w, t_, .0024)
    return h.out(), b.out(), k.out()


def lenses():
    h = Hard()
    for sx, m in SIDES:
        t = np.linspace(0, 1, 7)
        h.tube([(LENS_R * np.sin(x * np.pi / 2), -.0010 + .0095 * np.cos(x * np.pi / 2)) for x in t], LENS_C * m, frame(LENS_N * m), 28)
    return [('lenses', 'lens', *h.out(), None, 'mask')]


FIELDS = dict(mask=shell_)


def parts(soft):
    rings, dark = brass()
    s, b, k = straps()
    out = [soft('mask', 'mask', 1900, 'mask'), ('mask_brass', 'brass', *rings, None, 'mask'), ('mask_dark', 'dark', *dark, None, 'mask'), ('ports', 'iron', *ports(), None, 'mask'), ('straps', 'strap', *s, None, 'mask'),
           ('mask_buckles', 'steel', *b, None, 'mask'), ('mask_bar', 'brass', *k, None, 'mask')]
    return out
