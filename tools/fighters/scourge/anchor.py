"""Scourge's anchor, its own model: a chiselled iron anchor bound with rope, with a collar and a wrapped grip at the top that his
tentacle closes round. z runs up the shank; 0 is where he holds it; the flukes spread along x. Measured off the owner's key art."""
import numpy as np

from anatomy import A, TAU, curve
from forms import bevel, gon, join, loft, rope, unit

NAME, TEXTURE = 'Scourge_Anchor', 1024
TIP = -0.470                       # the crown's point
COLLAR = -0.020
SHANK = 0.0370


class Head:
    """An anchor's head: its right half's outline up from the point (x, height over the point): the outer edge, the ridge, the inner edge,
    how far the ridge stands off (deep), the crown, the notch and hollow under a fluke, its barb, and where the shank stands on it."""

    def __init__(self, outer, ridge, inner, deep, crown, notch, bite, barb, top, foot, tip=0.0):
        self.__dict__.update(locals())


BIG = Head(outer=[(0.150, 0.122), (0.166, 0.174), (0.173, 0.235), (0.173, 0.290), (0.159, 0.338), (0.126, 0.380)],
           ridge=[(0.104, 0.214), (0.120, 0.236), (0.132, 0.266), (0.136, 0.300), (0.133, 0.338), (0.126, 0.380)],
           inner=[(0.045, 0.232), (0.071, 0.236), (0.093, 0.254), (0.105, 0.286), (0.109, 0.312), (0.112, 0.322)],
           deep=[0.036, 0.033, 0.029, 0.024, 0.017, 0.0], crown=(0.0, 0.128, 0.046), notch=(0.114, 0.154), bite=(0.137, 0.149), barb=(0.080, 0.328), top=(0, 0.262, SHANK), foot=(SHANK + 0.004, 0.246), tip=TIP)
CHARM = Head(outer=[(0.031, 0.012), (0.047, 0.022), (0.060, 0.037), (0.068, 0.055), (0.070, 0.072), (0.064, 0.092)],
             ridge=[(0.026, 0.029), (0.037, 0.036), (0.047, 0.047), (0.053, 0.060), (0.057, 0.074), (0.064, 0.092)],
             inner=[(0.016, 0.047), (0.027, 0.048), (0.035, 0.055), (0.040, 0.063), (0.043, 0.069), (0.045, 0.074)],
             deep=[0.0140, 0.0125, 0.0105, 0.0085, 0.0065, 0.0], crown=(0.0, 0.031, 0.017), notch=(0.013, 0.0070), bite=(0.022, 0.0095), barb=(0.030, 0.066), top=(0, 0.060, 0.0125), foot=(0.0135, 0.050))


def _half(s, T):
    v, ix = [], {}

    def at(x, h, y):
        k = (round(s * x, 5), round(y, 5), round(h, 5))
        if k not in ix:
            ix[k] = len(v)
            v.append((s * x, y, T.tip + h))
        return ix[k]
    f = []
    for d in (-1, 1):                                       # front, back
        P = lambda q, y=0.0: at(q[0], q[1], (q[2] if len(q) > 2 else y) * d)
        q = lambda *a: f.append(list(a) if (d * s) < 0 else list(a)[::-1])
        c, r = P(T.crown), [P(p, y) for p, y in zip(T.ridge, T.deep)]
        o, i = [P(p) for p in T.outer], [P(p) for p in T.inner]
        tip, no, bi, ba, top, sh = at(0, 0, 0), P(T.notch), P(T.bite), P(T.barb), P(T.top), P(T.foot)
        q(tip, no, c)
        q(c, no, r[0])
        q(no, bi, r[0])
        q(bi, o[0], r[0])
        for a in range(len(o) - 1):
            q(r[a], o[a], o[a + 1], r[a + 1]) if a < len(o) - 2 else q(r[a], o[a], o[a + 1])
        for a in range(len(i) - 1):
            q(r[a + 1], i[a + 1], i[a], r[a]) if a < len(i) - 2 else q(r[a], i[a + 1], i[a])
        q(o[-1], ba, r[-2])
        q(r[-2], ba, i[-1])
        q(c, r[0], i[0], sh, top)
    return np.array(v, float), f


def head(T, b, seg=2, sharp=12):
    return bevel(join(_half(1, T), _half(-1, T)), b, seg, sharp)


def iron():
    """The anchor's iron: crown, two hooked flukes, square shank, collar."""
    crown = head(BIG, 0.0028)
    z0 = TIP + 0.225
    dia = lambda z, w: np.array([(-w, 0, z), (0, -w, z), (w, 0, z), (0, w, z)])
    shank = bevel(loft([dia(z0, SHANK + 0.0035), dia(z0 + 0.10, SHANK), dia(COLLAR - 0.004, SHANK - 0.002)]), 0.0028, 2)
    ring = lambda z, r: gon((0, 0, z), r, r, 8, 8, 1, 0)
    collar = bevel(loft([ring(COLLAR - 0.024, 0.0500), ring(COLLAR - 0.021, 0.0560), ring(COLLAR + 0.002, 0.0575), ring(COLLAR + 0.006, 0.0480)]), 0.0026, 2)
    return join(crown, shank, collar)


def bindings():
    """Rope: two turns under the collar, one round the shank, and a long loop slung across the crown."""
    helix = lambda z0, z1, turns, r, a0, k=1.0: np.array([(r * np.cos(a), r * k * np.sin(a), z0 + (z1 - z0) * u) for u in np.linspace(0, 1, int(26 * turns)) for a in [a0 + TAU * turns * u]])
    top = helix(-0.054, -0.090, 1.9, 0.0420, 0.4)
    mid = np.array([(0.0425 * np.cos(a), 0.0425 * np.sin(a), -0.146 + 0.012 * np.cos(a + 0.5)) for a in np.linspace(0, TAU, 28, endpoint=False)])
    sling = [A(0.050, 0.010, TIP + 0.272), A(0.030, -0.036, TIP + 0.268), A(-0.010, -0.050, TIP + 0.246), A(-0.050, -0.050, TIP + 0.210), A(-0.080, -0.036, TIP + 0.165), A(-0.090, -0.008, TIP + 0.128),
             A(-0.082, 0.024, TIP + 0.148), A(-0.050, 0.048, TIP + 0.205), A(-0.010, 0.050, TIP + 0.250), A(0.032, 0.036, TIP + 0.276)]
    return join(rope(top, 0.0160, 0.0070, 0.078, taper=True), rope(mid, 0.0160, 0.0070, 0.078, closed=True), rope(np.array(sling), 0.0165, 0.0075, 0.080, closed=True))


def grip():
    """What his tentacle closes round: a handle of thick laid rope with an iron eye for the chain."""
    wood = rope([(0, 0, COLLAR + 0.002 + 0.066 * k) for k in np.linspace(0, 1, 6)], 0.0255, 0.0075, 0.110, seg=12)
    eye = [(0.0150 * np.cos(a), 0, 0.060 + 0.0150 * np.sin(a)) for a in np.linspace(0, TAU, 16, endpoint=False)]
    from solid import Hard
    h = Hard()
    h.rope(np.array(eye), 0.0050, 6, closed=True)
    return wood, h.out()


def parts():
    a, b = grip()
    return [(n, p, *m, 0, '') for n, p, m in (('iron', 'ember', iron()), ('bindings', 'rope', bindings()), ('grip', 'rope', a), ('chain_eye', 'ember', b))]
