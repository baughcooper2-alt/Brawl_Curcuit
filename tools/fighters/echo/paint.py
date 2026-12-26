"""Echo's painted surface (see darwin/paint.py): colour, height, roughness, metal."""
import numpy as np

import sculpt
from anatomy import *
from pelage import painted
from sdf import cone, fbm, noise, smooth
from surface import K, _brush, _lock, gear, mix

FUR, FUR_HI, FUR_LO = K(68, 56, 84), K(112, 92, 128), K(42, 34, 54)
HAIR, HAIR_HI, HAIR_LO = K(172, 150, 184), K(216, 196, 222), K(116, 94, 130)
TAN, TAN_HI, TAN_LO, LINE = K(206, 156, 110), K(230, 186, 142), K(160, 108, 76), K(58, 30, 38)
CORAL, CORAL_HI, CORAL_LO = K(172, 92, 114), K(202, 124, 142), K(118, 56, 82)
BLACK, PURPLE, PLUM = K(54, 48, 60), K(76, 57, 84), K(122, 60, 80)
LEATHER, SCARF, WING = K(80, 60, 60), K(116, 42, 57), K(116, 62, 84)
CLAW, CLAW_HI, CLAW_LO = K(212, 176, 146), K(240, 212, 184), K(150, 112, 92)
CLEAN = ('eyes',)
SIZE = 2048
MIR = lambda p: p * np.where(p[:, :1] < 0, A(-1, 1, 1), 1.0)


def streak(across, along, seed, f=460, g=18):
    st = fbm(np.stack([across * f, along * g, np.full(len(across), seed * 3.7)], 1), seed, 2)
    cl = fbm(np.stack([across * f * .28, along * g * .6, np.full(len(across), seed * 1.3)], 1), seed + 30, 2)
    return np.clip((st - .5) * 1.7 + .5, 0, 1), np.clip((cl - .5) * 1.8 + .5, 0, 1)


def _fur(st, cl, n, lo, md, hi):
    tone = .55 * st + .45 * cl
    c = mix(lo, md, smooth(.15, .60, tone))
    c = mix(c, hi, .62 * smooth(.55, .95, tone) + .24 * smooth(.1, .9, n[:, 2]))
    return mix(c, lo, .35 * smooth(0, -.9, n[:, 2])), (st - .5) * .0011 + (cl - .5) * .0024, np.full(len(st), .80)


FLOW = [(A(0, -.42, 1.24), A(0, -.30, 1.42), .10), (A(0, -.32, 1.42), A(0, -.10, 1.60), .12), (A(0, -.12, 1.58), A(0, .10, 1.40), .14), (A(0, .08, 1.40), A(0, .02, 1.10), .14)] + [s for m in (1, -1) for s in (
    (A(.06 * m, -.36, 1.27), A(.20 * m, -.26, 1.42), .07), (A(.14 * m, -.28, 1.42), A(.24 * m, -.08, 1.50), .09), (A(.12 * m, -.34, 1.22), A(.30 * m, -.12, 1.14), .08), (A(.22 * m, -.12, 1.42), A(.24 * m, .02, 1.16), .09))]


def head(p, n, a):
    p = sculpt.un(p)
    q = MIR(p)
    st = noise(p * 90, 5)
    c, h, r, _ = painted(p, n, FLOW, FUR_LO, FUR, mix(FUR, FUR_HI, .6), .020, .110, .52)
    h = h * .8
    mz = sculpt.muzzle(p.astype(np.float32))
    front = p[:, 1] < -.12
    e = np.linalg.norm((q - sculpt.EYE) / (sculpt.EYE_R + .006), axis=1)
    c = mix(c, K(26, 12, 26), .97 * smooth(1.10, 1.03, e))
    lash = np.minimum(cone(A(.217, -.300, 1.330), A(.274, -.225, 1.385), .013, .002)(q), np.min([cone(x, y, .007, .007)(q) for x, y in ((A(.030, -.354, 1.258), A(.066, -.374, 1.284)), (A(.066, -.374, 1.284), A(.128, -.368, 1.324)), (A(.128, -.368, 1.324), A(.192, -.328, 1.364)), (A(.192, -.328, 1.364), A(.232, -.280, 1.376)))], 0))
    c = mix(c, K(26, 12, 26), .8 * smooth(.001, -.003, lash) * (q[:, 0] < .198))
    # muzzle
    b = _brush(p, A(1, 0, .2), 4, 300)
    t = mix(TAN, TAN_HI, .25 * smooth(.5, .95, b) + .45 * smooth(.1, 1, n[:, 2] * .6 - n[:, 1] * .4))
    t = mix(t, TAN_LO, .18 * smooth(.4, .05, b) + .42 * smooth(0, -.9, n[:, 2]))
    ph = np.arctan2(p[:, 2] - 1.19, q[:, 0])                                       # its edge breaks into points that run outward
    rag = .022 * (noise(np.stack([ph * 5, 0 * ph, np.sign(p[:, 0])], 1) + 3, 8) - .5) + .014 * (noise(np.stack([ph * 17, 0 * ph, np.sign(p[:, 0])], 1) + 9, 9) - .5)
    top = np.interp(q[:, 0], (0, .03, .10, .18, .24, .30), (1.240, 1.220, 1.206, 1.216, 1.232, 1.226))
    k = smooth(-.0025, .0025, np.minimum(top - p[:, 2] + .35 * rag, .264 - q[:, 0] - 1.1 * np.maximum(0, 1.17 - p[:, 2]) + 1.6 * rag)) * front * smooth(-.105, -.115, p[:, 1])
    c = mix(c, t, k)
    s = sculpt.smile(p) + 1.2 * np.maximum(0, np.abs(p[:, 0] + .003) - .134)
    c = mix(c, LINE, .92 * smooth(.0052, .0018, s) * k)
    c = mix(c, TAN_LO, .40 * smooth(.016, .003, s) * k * (p[:, 2] < np.interp(p[:, 0], *sculpt.SMILE.T)))
    return c, np.where(k > .5, (b - .5) * .0003, h), np.where(k > .5, .58, r), 0.0


def ear(p, n, a):
    p = sculpt.un(p)
    d = sculpt.cup(p.astype(np.float32))
    u, x, _ = sculpt.ear_at(p)
    fl = [(sculpt.EAR * m, (sculpt.EAR + sculpt.EAR_R[:, 1] * sculpt.EAR_L) * m, .10) for m in (A(1, 1, 1), A(-1, 1, 1))]
    c, h, r, _ = painted(p, n, fl, FUR_LO, FUR, FUR_HI, .020, .13, .42)
    inn = smooth(.0050, .0005, d)
    s2, _ = streak(np.arctan2(x, u + .25) * .30, u * .5, 12, 330, 9)
    k = mix(CORAL, CORAL_HI, .60 * smooth(.45, .95, s2) + .25 * smooth(.2, .7, u))
    k = mix(k, CORAL_LO, .40 * smooth(.40, .05, s2) + .45 * smooth(.35, -.05, u))
    k = mix(k, CORAL_LO, .60 * smooth(-.040, -.002, d))
    k = mix(k, CORAL_LO, .50 * np.exp(-((x + .045 - .05 * u) / .012) ** 2) * smooth(.75, .45, u))                 # a soft fold up it
    return mix(c, k, inn), np.where(inn > .5, (s2 - .5) * .0007, h * .8), np.where(inn > .5, .64, r), 0.0


def _tuft_flow(ts, k):
    from forms import curve
    s = []
    for q, w in ts:
        c, r = curve(np.array(q), k + 1), curve(w, k + 1)
        s += [(c[j], c[j + 1], max(.004, r[j])) for j in range(k)]
    return s


HAIRS, CHEEKS = _tuft_flow(sculpt.HAIR, 4), _tuft_flow(sculpt.CHEEK, 2)


def hair(p, n, a):
    q = sculpt.un(p)
    c, h, r, m = painted(q, n, HAIRS, HAIR_LO, HAIR, HAIR_HI, .020, .22, .62)
    return mix(c, HAIR_LO, .35 * smooth(1.60, 1.50, q[:, 2])), h, r, m


def cheek(p, n, a):
    c, h, r, m = painted(MIR(sculpt.un(p)), n, CHEEKS, FUR_LO, FUR, mix(FUR, FUR_HI, .6), .016, .09, .5)
    return c, h * .8, r, m


def pelt(p, n, a):
    q = MIR(p)
    st, cl = streak(a[:, 1] * .035, a[:, 0], 14, 420, 14)
    c, h, r = _fur(st, cl, n, FUR_LO, FUR, FUR_HI)
    return c, h, r, 0.0


def bone(p, n, a):
    st, cl = streak(a[:, 1] * .035, a[:, 0], 14, 420, 14)
    c, h, r = _fur(st, cl, n, FUR_LO * .85, FUR * .85, FUR_HI * .8)
    return c, h, r, 0.0


def wing(p, n, a):
    t, u, back = a[:, 0], a[:, 1], a[:, 2]
    st, cl = streak(t * .12 + a[:, 3], u * .6, 17, 260, 5)
    k = .5 + .7 * (.5 * st + .5 * cl - .5)
    c = mix(WING * .70, WING, smooth(.15, .6, k))
    c = mix(c, K(156, 90, 108), .55 * smooth(.52, .95, k))
    c = mix(c, FUR_LO, .55 * smooth(.35, .0, u))
    c = mix(c, WING * .55, .55 * smooth(.10, .0, np.minimum(t, 1 - t)))
    vein = np.abs(np.sin(t * np.pi * 3 + 2.2 * fbm(np.stack([t * 3 + a[:, 3] * 9, u * 5, back], 1), 5, 2)))
    c = mix(c, WING * .60, .30 * smooth(.12, .02, vein) * smooth(.15, .4, u))
    c = mix(c, WING * .60, .40 * smooth(.955, .99, u))
    c = mix(c, c * .72, back)
    return c, (st - .5) * .0010 - .0006 * smooth(.14, .02, vein), np.full(len(p), .70), 0.0


def cloth(col, seed=3, run=(0, 0, 1)):
    """Painted canvas: a soft weave, brushed light on what faces up, worn pale in patches."""
    def fn(p, n, a):
        w1 = _brush(p, A(*run), seed, 520, 40)
        w2 = _brush(p, np.cross(A(*run), A(.3, 1, .2)), seed + 1, 520, 40)
        w = .5 * w1 + .5 * w2
        big = fbm(p * 22, seed + 2, 2)
        c = col * (.82 + .24 * w + .22 * (big - .5))[:, None]
        c = mix(c, np.clip(col * 1.25 + .05, 0, 1), .45 * smooth(.2, 1, n[:, 2]) + .20 * smooth(.62, .9, w))
        c = mix(c, col * .60, .45 * smooth(0, -.9, n[:, 2]))
        return np.clip(c, 0, 1), (w - .5) * .0008, np.full(len(p), .82), 0.0
    return fn


suit = cloth(BLACK, 3)
tunic0 = cloth(PURPLE, 13)
strap0, scarf0, wrap0, plum0, leather0 = cloth(LEATHER, 9), cloth(SCARF, 21), cloth(K(78, 60, 76), 33), cloth(PLUM, 41), cloth(K(74, 62, 70), 45)


def tunic(p, n, a):
    c, h, r, m = tunic0(p, n, None)
    sg = np.where(p[:, 0] < 0, A(-1, 1, 1)[None].T, 1).T if False else None
    q = MIR(p)
    d = (q - SH) @ ((EL - SH) / np.linalg.norm(EL - SH))
    c = mix(c, PLUM * .8, .85 * smooth(.056, .059, d) * smooth(.076, .072, d) * (q[:, 0] > .20))                 # the sleeve's hem
    seam = np.abs(p[:, 0] - .5 * (p[:, 2] - .80)) if False else np.abs(p[:, 0])
    c = mix(c, PURPLE * .55, .5 * smooth(.0045, .0012, seam) * (p[:, 1] > -.12))
    fold = np.sin(p[:, 2] * 95 + 5 * p[:, 0] + 3 * np.sin(p[:, 0] * 18)) * smooth(.47, .39, p[:, 2])
    return mix(c, PURPLE * .62, .30 * smooth(.3, .95, fold)), h + .0012 * fold, r, m


def skirt(p, n, a):
    c, h, r, m = tunic0(p, n, None)
    lift = (1 - a[:, 1]) * np.abs(a[:, 3])                                           # metres up from the hem
    t = plum0(p, n, None)[0]
    c = mix(c, t, smooth(.0320, .0300, lift))
    c = mix(c, PLUM * .5, .6 * smooth(.0035, .0008, np.abs(lift - .031)) + .5 * smooth(.0022, .0006, np.abs(lift - .025)) * (np.sin(a[:, 0] * 90) > -.2))
    fold = np.sin(a[:, 0] * 9 + 1) * a[:, 1]
    c = mix(c, c * .60, .45 * smooth(.2, .95, fold) + .75 * (a[:, 2] > .5))
    return c, h + .0012 * fold, r, m


def wrap(p, n, a):
    c, h, r, m = wrap0(p, n, None)
    w = np.sin(a[:, 0] / a[:, 0].max() * np.pi * 2 * 3.5 + .5 * np.sin(a[:, 1]))
    return mix(c, K(44, 34, 46), .65 * smooth(-.2, -.9, w)), h + .0010 * w, r, m


def leather(p, n, a):
    c, h, r, m = leather0(p, n, None)
    q = MIR(p) - KNEE - A(.012, 0, .004)
    d = np.hypot(q[:, 0] / .056, q[:, 2] / .058)
    return mix(mix(c, K(38, 30, 38), .7 * np.exp(-((d - .74) / .05) ** 2)), K(120, 100, 104), .4 * np.exp(-((d - .66) / .05) ** 2)), h, .7 * np.ones(len(p)), m


def strap(p, n, a):
    c, h, r, m = strap0(p, n, a)
    x = np.abs(a[:, 0])
    c = mix(c, LEATHER * .5, .6 * smooth(.10, .02, np.abs(x - .80)))
    c = mix(c, K(150, 116, 104), .50 * smooth(.09, .02, np.abs(x - .66)) * (np.sin(a[:, 1] * 420) > -.2))
    return c, h, r, m


def scarf(p, n, a):
    c, h, r, m = scarf0(p, n, a)
    if a is not None and a.shape[1] > 1 and np.ptp(a[:, 0]) > .5:
        s, _ = streak(a[:, 0] * .08, a[:, 1] * .5, 23, 420, 10)
        c = mix(c, SCARF * .62, .35 * smooth(.45, .1, s))
        c = mix(c, K(148, 66, 78), .45 * smooth(.93, .985, np.abs(a[:, 0])) + .25 * smooth(.6, .95, s))
    return c, h, r, m


def shoe(p, n, a):
    q = MIR(p)
    o = q - sculpt.FO
    u, w = o @ sculpt.D_FOOT, o @ sculpt.S_FOOT
    c, h, r, m = wrap0(p, n, None)
    st, cl = streak(w, u, 14, 420, 14)
    f, fh, fr = _fur(st, cl, n, FUR_LO, FUR, FUR_HI)
    c = mix(c, f, smooth(.094, .100, u + .010 * np.sin(w * 60)))                                              # his toes show
    for k, sl in ((.030, .35), (.078, .15)):                                                                 # two straps over the instep
        d = np.abs(u - k - sl * (q[:, 2] - .07)) - .014
        c = mix(c, K(40, 30, 40), .7 * smooth(.008, .001, d))
        c = mix(c, strap0(p, n, None)[0], smooth(.0015, -.0015, d))
        h = h + .0014 * smooth(.002, -.002, d)
    return mix(c, K(44, 34, 46), smooth(.014, .008, q[:, 2])), h, r, m


def claw(p, n, a):
    st, _ = streak(a[:, 1] * .04, a[:, 0], 44, 420, 10)
    c = mix(CLAW, CLAW_HI, .45 * smooth(.5, .95, st) + .35 * smooth(.2, 1, n[:, 2]))
    return mix(c, CLAW_LO, .35 * smooth(.35, .05, st) + .35 * smooth(0, -.8, n[:, 2])), (st - .5) * .0004, np.full(len(p), .45), 0.0


def fist(p, n, a):
    q = MIR(p) - HA
    d, k = q @ sculpt.HD, q @ sculpt.HF
    st, cl = streak(k, d, 50, 460, 16)
    c, h, r = _fur(st, cl, n, FUR_LO, FUR, FUR_HI)
    nail = np.min([np.linalg.norm(MIR(p) - P[0], axis=1) for P in sculpt.CLAW_AT], 0)
    return mix(c, FUR_LO, .7 * smooth(.024, .012, nail)), h, r, 0.0


def nose(p, n, a):
    p = sculpt.un(p)
    q = MIR(p)
    d = np.min([cone(A(.0140, -.451, 1.232), A(.0165, -.452, 1.214), .0060, .0066)(q)], 0)
    c = mix(np.broadcast_to(K(196, 92, 104), p.shape), K(232, 144, 146), smooth(.1, .95, n[:, 2]))
    c = mix(c, K(140, 52, 66), .5 * smooth(0, -.9, n[:, 2]))
    return mix(c, K(82, 18, 30), smooth(.0025, -.001, d)), np.zeros(len(p)), np.full(len(p), .38), 0.0


def eyes(p, n, a):
    p = sculpt.un(p)
    q = MIR(p)
    s = np.where(p[:, 0] < 0, -1, 1)
    x, z = q[:, 0] - .0960, q[:, 2] - 1.2700
    f = p[:, 1] < -.24
    d = np.hypot(x / .0460, z / .0540)
    c = np.broadcast_to(K(250, 246, 242), p.shape)
    c = mix(c, K(182, 160, 178), .60 * smooth(.005, .060, z - .55 * (q[:, 0] - .09)))
    ir = mix(K(84, 26, 32), K(168, 76, 66), smooth(.25, -.8, z / .040))
    ir = mix(ir, K(36, 8, 22), smooth(.82, .96, d))
    c = np.where(((d < 1) & f)[:, None], ir, c)
    c = mix(c, K(12, 4, 10), smooth(.66, .58, np.hypot(x / .0400, z / .0520)) * f)
    for gx, gz, r, k in ((-.010, .0135, .0085, 1), (.010, -.017, .0035, .6)):
        c = mix(c, K(255, 255, 255), k * smooth(r, r - .0014, np.hypot(x * s - gx, z - gz)) * f)
    return c, np.zeros(len(p)), np.full(len(p), .15), 0.0


def metal(p, n, a):
    """Worn metal, but light stays clean light."""
    c, h, r, m = gear(p, n, a)
    col = a[:, :3]
    lit = (col[:, 2] > .55) & (col[:, 2] > col[:, 1] * 1.35)
    return np.where(lit[:, None], col, c), np.where(lit, 0, h), np.where(lit, 0, r), np.where(lit, 1, m)          # full metal with no roughness: the game's mark for a lamp, which gives its own light (Toon.shader)


PAINT = {k: globals()[k] for k in ('head', 'ear', 'hair', 'cheek', 'pelt', 'bone', 'wing', 'suit', 'tunic', 'skirt', 'wrap', 'leather', 'strap', 'scarf', 'shoe', 'claw', 'fist', 'nose', 'eyes')}
PAINT['gear'] = metal
