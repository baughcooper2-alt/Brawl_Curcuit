"""Koko's shapes, from his blasters picture (handoff/koko-2026-12-23/koko-blasters-reference.webp): a short, wide monkey, a big head
of swept hair, saucer ears and a crooked grin on a barrel of a body, thick arms, in an olive field vest and tool belt; a red pack
whose two jointed arms end in metal hands, a blaster pistol in each. His head, hands and feet are made at the size of an older model
of him and set on (hs, hd, ft)."""
import numpy as np

import rig
from anatomy import *
from forms import Hard, X, band, chain, curve, tube
from pelage import cuff, tufts
from sdf import *

REACH = 0.12
SIDES = ((X, '.l'), (MIRROR, '.r'))
HK, HO, HN0 = 1.04, A(0, -.005, .655), A(0, -.018, .690)
hs = lambda p: (np.asarray(p, float) - HO) * HK + HN0                               # head space to his own
un = lambda p: (np.asarray(p, float) - HN0) / HK + HO

# --- Head (in head space) ---------------------------------------------------------------------------------------------------
EYE, EYE_R = A(.0710, -.1540, .8340), A(.0500, .0680, .0420)
UP = np.array([(-.118, .7740), (-.104, .7540), (-.078, .7370), (-.040, .7240), (0, .7180), (.040, .7200), (.078, .7350), (.102, .7540), (.116, .7760)])
LOW = np.array([(-.118, .7700), (-.104, .7400), (-.078, .7180), (-.040, .7050), (0, .7010), (.040, .7080), (.078, .7300), (.102, .7520), (.116, .7750)])


def line(c, x):
    i = np.interp
    return (i(x - .007, *c.T) + i(x, *c.T) + i(x + .007, *c.T)) / 3


def mouth(p):
    x, z = p[:, 0], p[:, 2]
    return np.maximum(np.maximum((z - line(UP, x)) * .85, (line(LOW, x) - z) * .8), np.maximum(-.113 - x, x - .110))


_M = [ell((0, -.168, .746), (.142, .114, .080)), ell((0, -.205, .770), (.086, .080, .046)), ell((0, -.156, .706), (.098, .102, .054))]


def muzzle(p):
    return smin(smin(_M[0](p), _M[1](p), .03), _M[2](p), .03)


def lid(x, y, z):
    """Points laid out for an earlier, bigger eye, brought to this one."""
    return A((x - .085) * .90 + EYE[0], y - .004, (z - .863) * .80 + EYE[2])


def face():
    f = Field((-.26, -.33, .62), (.26, .06, 1.02), .0032)
    f.add(Shape(muzzle, A(-.16, -.31, .64), A(.16, 0, .85)))
    for m, _ in SIDES:
        f.add(ell(A(.084, -.098, .842) * m, (.090, .108, .090)), .018)
        f.add(ell(A(.120, -.150, .778) * m, (.036, .055, .032)), .02)                # cheeks the grin lifts
    f.add(ell((0, -.150, .828), (.040, .060, .050)), .02)
    for m, _ in SIDES:
        f.cut(ell(EYE * m, EYE_R + .0005), .004)
        f.add(chain([lid(*q) * m for q in ((.022, -.212, .858), (.036, -.224, .872), (.075, -.2235, .901), (.112, -.200, .920), (.139, -.165, .918))], (.011, .014, .016, .015, .010)), .010)
        f.add(chain([lid(*q) * m for q in ((.040, -.2150, .826), (.075, -.2130, .8075), (.110, -.197, .8110), (.134, -.170, .831))], (.005, .007, .007, .005)), .012)
    f.add(chain([(0, -.215, .828), (0, -.258, .790)], (.020, .026)), .02)
    cut = lambda p: np.where(p[:, 1] < -.06, np.maximum(mouth(p), -(muzzle(p) + .060)), .05)
    f.cut(Shape(cut, A(-.14, -.31, .66), A(.14, -.06, .82)), .005)
    for s, z in ((-1, .772), (1, .774)):                                             # the creases his grin makes
        f.add(chain([(s * .124, -.170, z - .012), (s * .128, -.166, z + .004), (s * .118, -.176, z + .016)], (.007, .010, .006)), .014)
    return f


def teeth():
    f = Field((-.13, -.32, .67), (.13, -.06, .80), .0020)
    g = lambda p: np.where(p[:, 1] < -.06, np.maximum(np.maximum(muzzle(p) + .007, -(muzzle(p) + .024)), mouth(p) - .006), .05)
    f.add(Shape(g, A(-.12, -.31, .68), A(.12, -.061, .79)))
    return f


EAR = A(.246, .012, .822)


def ear(m):
    c, R = EAR * m, frame(norm(A(.52 * m[0], -.85, .02)), (0, 0, 1))
    f = Field(c - .15, c + .15, .0030)
    f.add(ell(c, (.100, .102, .030), R))
    f.add(ell(c - R[:, 2] * .020, (.076, .076, .036), R), .02)
    f.cut(ell(c + R[:, 2] * .031 + A(.004 * m[0], 0, .002), (.079, .080, .034), R), .010)
    f.add(ell(c + R[:, 2] * -.004 + A(-.045 * m[0], -.004, -.020), (.035, .030, .018), R), .018)
    f.add(chain([c + R[:, 2] * .000 + R[:, 0] * -.030 + A(0, 0, .040), c + R[:, 2] * -.004 + R[:, 0] * .020 + A(0, 0, .030), c + R[:, 2] * -.002 + R[:, 0] * .034 + A(0, 0, -.018)], (.010, .011, .007)), .012)
    f.add(cone(c * A(.80, 1, 1), c * A(.55, 1, 1), .040, .050), .02)
    return f


TUFTS = [([(-.050, -.050, 1.000), (-.075, -.075, 1.055), (-.055, -.080, 1.105), (-.035, -.070, 1.145), (-.045, -.055, 1.200)], (.066, .062, .050, .032, .002)),
         ([(-.120, -.030, .985), (-.165, -.045, 1.030), (-.185, -.040, 1.070), (-.192, -.028, 1.115)], (.056, .046, .029, .002)),
         ([(-.010, -.070, 1.010), (.030, -.095, 1.070), (.075, -.100, 1.095), (.120, -.080, 1.110), (.150, -.060, 1.140)], (.062, .060, .046, .030, .002)),
         ([(-.040, -.090, 1.005), (.030, -.135, 1.040), (.100, -.150, 1.025), (.160, -.130, .985), (.212, -.105, .958)], (.060, .062, .054, .036, .002)),
         ([(-.050, -.110, .995), (.000, -.165, 1.010), (.030, -.195, .975), (.040, -.214, .930), (.040, -.226, .885)], (.050, .050, .042, .028, .002)),
         ([(.060, -.130, .985), (.105, -.165, .965), (.132, -.172, .930), (.142, -.165, .888)], (.046, .040, .028, .002)),
         ([(-.110, -.080, .975), (-.160, -.080, .985), (-.200, -.060, .975), (-.226, -.045, .990)], (.050, .038, .022, .002)),
         ([(-.140, .010, .965), (-.196, .010, 1.005), (-.236, .020, 1.040)], (.052, .034, .002)),
         ([(.100, .000, .980), (.165, .010, 1.020), (.205, .020, 1.060)], (.056, .036, .002)),
         ([(.040, .020, 1.000), (.070, .060, 1.065), (.070, .090, 1.120)], (.062, .046, .002)),
         ([(-.050, .040, 1.000), (-.070, .095, 1.050), (-.090, .140, 1.090)], (.066, .050, .002)),
         ([(.000, .090, .960), (.010, .160, .990), (.015, .215, 1.020)], (.074, .052, .002)),
         ([(.080, .080, .940), (.130, .130, .955), (.165, .175, .980)], (.066, .044, .002)),
         ([(-.080, .080, .940), (-.130, .130, .950), (-.165, .175, .960)], (.066, .044, .002))]
BURNS = [([(.150, -.075, .770), (.180, -.090, .772), (.204, -.088, .768), (.226, -.080, .758)], (.040, .034, .022, .002)),
         ([(.135, -.070, .735), (.166, -.085, .728), (.190, -.082, .718), (.206, -.074, .702)], (.042, .034, .022, .002)),
         ([(.110, -.050, .715), (.140, -.065, .698), (.160, -.062, .686), (.174, -.055, .668)], (.042, .033, .021, .002)),
         ([(.080, .010, .735), (.115, .020, .705), (.132, .022, .688), (.140, .025, .668)], (.045, .034, .022, .002)),
         ([(.060, .080, .780), (.080, .110, .735), (.085, .118, .708), (.087, .125, .680)], (.050, .036, .022, .002)),
         ([(.015, .100, .780), (.030, .130, .735), (.034, .135, .705), (.034, .140, .676)], (.050, .036, .022, .002))]


def tuft(t, m=X):
    n = 4 * len(t[0])
    return chain(curve(np.array(t[0]) * m, n), np.maximum(.001, curve(t[1], n)))


def head():
    f = Field((-.32, -.27, .60), (.32, .30, 1.26), .0040)
    f.add(ell((0, .004, .878), (.188, .176, .165)))
    f.add(ell((0, -.005, .780), (.160, .130, .100)), .05)
    for m, _ in SIDES:                                                               # the rim of fur round his face
        f.add(chain([A(0, -.186, .895) * m, A(.040, -.182, .925) * m, A(.100, -.160, .945) * m, A(.152, -.120, .920) * m, A(.172, -.080, .860) * m, A(.166, -.078, .790) * m],
                    (.018, .019, .021, .025, .026, .026)), .025)
        for b in BURNS:
            f.add(tuft(b, m), .010)
    skin = face().fn()                                                               # none of it under the face, where it would show through the skin
    f.cut(Shape(lambda p: np.where(p[:, 1] < -.02, skin(p) - .0035, .05), A(-.25, -.32, .63), A(.25, -.02, 1.01)), .002)
    return f


def hair():
    f = Field((-.32, -.29, .84), (.32, .30, 1.24), .0036)
    f.add(ell((0, .006, .915), (.168, .158, .110)))
    for t in TUFTS:
        f.add(tuft(t), .007)
    return f


# --- Body ---------------------------------------------------------------------------------------------------------------
SH, EL, WR = J['upperarm.l'], J['lowerarm.l'], J['hand.l']
HIP, KNEE, ANK = J['upperleg.l'], J['lowerleg.l'], J['foot.l']
WR0, HAND = A(.337, -.034, .383), 1.25
EL0 = WR0 - norm(WR - EL) * .174
hd = lambda p: WR + (np.asarray(p, float) - WR0) * HAND                                 # the older hand's space to his own (his left)
unhd = lambda p: WR0 + (np.asarray(p, float) - WR) / HAND
J0 = {n + k + '.L': unhd(J[n + k + '.L']) for n in ('Index', 'Middle', 'Outer', 'Thumb') for k in ('Curl', 'Tip')}
ANK0, FOOT = A(.156, .022, 0), A(1.30, 1.22, 1.12)
ft_ = lambda p: A(ANK[0], ANK[1], 0) + (np.asarray(p, float) - ANK0) * FOOT              # ...and the older foot's
unft = lambda p: ANK0 + (np.asarray(p, float) - A(ANK[0], ANK[1], 0)) / FOOT


def _torso(f):
    f.add(ell((0, .004, .560), (.205, .160, .118)))
    for m, _ in SIDES:
        f.add(ell(A(.085, -.085, .590) * m, (.090, .072, .055)), .03)                                      # chest
    f.add(ell((0, -.006, .440), (.196, .158, .120)), .05)
    f.add(ell((0, .004, .350), (.182, .148, .086)), .05)
    f.add(cone((0, .006, .62), (0, -.012, .74), .095, .095), .04)
    return f


def trunk(voxel=.0044, far=.07, tail=True, pad=0.0):
    f = Field((-.60 - pad, -.26 - pad, .03 - pad), (.60 + pad, .72, .80 + pad), voxel, far) if tail else Field((-.60, -.36, -.10), (.60, .36, .95), voxel, far)
    _torso(f)
    for m, s in SIDES:
        f.add(cone((SH + A(-.012, 0, -.010)) * m, EL * m, .074, .058), .04)
        f.add(ell((SH + (EL - SH) * .60 + A(.004, -.010, .004)) * m, (.064, .064, .090), frame(norm((EL - SH) * m))), .03)
        f.add(cone(EL * m, (WR + (EL - WR) * .10) * m, .058, .050), .02)
        f.add(ell((EL + (WR - EL) * .40) * m, (.064, .066, .092), frame(norm((WR - EL) * m))), .03)                                  # forearm
        f.add(cone((HIP + A(.012, 0, 0)) * m, KNEE * m, .102, .080), .04)
        f.add(cone(KNEE * m, (ANK + A(0, 0, .022)) * m, .076, .058), .03)
        f.add(ell((KNEE + (ANK - KNEE) * .30 + A(0, .014, 0)) * m, (.066, .070, .066)), .03)                                         # calf
        if tail:
            ax = norm(WR - EL)
            cuff(f, (WR - ax * .034) * m, frame(ax * m, (0, 1, 0)), ax * m, .043, .043, 9, .050, .018, out=.010)
            ax = norm(ANK - KNEE)
            cuff(f, (ANK + A(0, 0, .046)) * m, frame(ax * m, (0, 1, 0)), ax * m, .050, .050, 9, .046, .018, out=.011)
            tufts(f, (EL + A(.018, .044, .004)) * m, A(.25, .5, -.9) * m, A(0, .016, 0), .058, .022)                                     # elbow
    if tail:
        P = curve(TAIL, 60)
        f.add(chain(P, curve([.046, .042, .041, .042, .043, .045, .046, .046, .044, .041, .036, .028], 60)), .016)
    return f


def belly():
    f = Field((-.16, -.24, .20), (.16, .05, .47), .0034)
    f.add(ell((0, -.062, .375), (.112, .106, .074)))
    f.add(ell((0, -.058, .325), (.095, .108, .050)), .02)
    for x, z in ((-.050, .322), (0, .310), (.050, .322), (-.076, .350), (.076, .350)):
        tufts(f, A(x, -.140, z), A(x * 3, .10, -1), A(0, -.006, 0), .050, .021, .014)
    return f


def foot(m):
    a, d = ANK0, norm(A(0.17, -0.985, 0))
    f = Field(np.minimum(A(0.0, -0.30, -0.01) * m, A(0.38, 0.15, 0.17) * m), np.maximum(A(0.0, -0.30, -0.01) * m, A(0.38, 0.15, 0.17) * m), 0.0030)
    at = lambda u, w, z: (A(a[0], a[1], 0) + d * u + A(-d[1], d[0], 0) * w + A(0, 0, z)) * m
    f.add(ell(at(-0.035, 0, 0.040), (0.058, 0.066, 0.046)))
    f.add(ell(at(0.065, 0.006, 0.036), (0.078, 0.098, 0.042)), 0.03)
    f.add(cone(at(0.0, 0, 0.100), at(0.05, 0, 0.045), 0.044, 0.044), 0.03)
    for u, w, r in TOES:
        f.add(cone(at(u - 0.075, w * 0.75, 0.032), at(u, w, r * 0.92), r * 0.84, r), 0.007)
        f.add(ell(at(u + 0.006, w, r * 0.95), (r * 1.02, r * 1.12, r * 0.98)), 0.005)
    f.keep(lambda p: -p[:, 2], 0.010)
    return f


TOES = [(0.176, -0.068, 0.0420), (0.190, -0.004, 0.0385), (0.172, 0.055, 0.0350), (0.134, 0.102, 0.0310)]


def hand():
    f = Field(A(0.28, -0.24, 0.12), A(0.54, 0.09, 0.47), 0.0026)
    a, b = WR0, (J0['IndexCurl.L'] + J0['MiddleCurl.L'] + J0['OuterCurl.L']) / 3
    f.add(cone(a + (EL0 - WR0) * 0.18, a + (b - a) * 0.2, 0.040, 0.040))
    k = J0['OuterCurl.L'] - J0['IndexCurl.L']
    R = np.stack([norm(k), norm(b - a), np.cross(norm(k), norm(b - a))], 1)
    f.add(ell(a + (b - a) * 0.62, (0.058, 0.064, 0.036), R), 0.02)
    f.add(chain([a + (b - a) * 0.30 + A(-0.004, -0.028, 0), J0['ThumbCurl.L']], (0.034, 0.029)), 0.02)
    for n, r in (('Index', 0.0255), ('Middle', 0.0265), ('Outer', 0.0245), ('Thumb', 0.0260)):
        p, q = J0[n + 'Curl.L'], J0[n + 'Tip.L']
        e = q + REST[n + 'Tip.L'][:3, 1] * 0.036
        f.add(chain([p, q, e], (r * 0.96, r * 0.97, r * 1.04)), 0.0035)
    return f


# --- What he wears ------------------------------------------------------------------------------------------------------------
def vest():
    """An open-necked field vest, arms bare, stopping above the belt."""
    box = A(-.30, -.27, .42), A(.30, .25, .76)
    f = Field(*box, .0046)
    _torso(f)
    f.d -= np.float32(.0150)

    def shape(p):
        x, y, z = np.abs(p[:, 0]), p[:, 1], p[:, 2]
        hem = .462 - z
        neck = .078 - np.sqrt(p[:, 0] ** 2 + (np.maximum(0, .668 - z) * 1.05) ** 2)                          # a scoop at his throat
        neck = np.where(y < .03, neck, z - .665)
        arm = .088 - np.sqrt((p[:, 1] - .006) ** 2 + (z - .580) ** 2)
        arm = np.where(x > .140, arm, -.05)
        return np.maximum(np.maximum(hem, neck), np.maximum(arm, z - .672))
    f.keep(shape, .008)
    inner = Field(*box, .0046)
    _torso(inner)
    g = inner.fn()
    f.cut(Shape(lambda p: g(p) + .004, *box), .001)
    return f


def pads():
    """The rolled guards over his shoulders."""
    f = Field((.08, -.19, .43), (.36, .21, .76), .0042)
    ax = norm(A(.93, -.02, -.20))
    R = frame(ax, (0, 0, 1))
    for c, r, w in ((SH + A(-.004, .002, .000), .091, .0300), (SH + A(.034, .002, -.006), .084, .0260)):
        th = np.radians(np.linspace(-138, 138, 30))
        k = R[:, 1] if abs(R[2, 1]) > abs(R[2, 0]) else R[:, 0]
        k = k * np.sign(k[2])
        s = np.cross(ax, k)
        f.add(chain([c + k * np.cos(t) * r * 1.02 + s * np.sin(t) * r for t in th], (w,) * 30), .014)
    return f


def buckle(g, q, n, up, w, h, bone, t=None, **P):
    n = norm(n)
    up = norm(up - n * (up @ n))
    B = np.stack([np.cross(up, n), up, n], 1)
    t = w * .26 if t is None else t
    for x, y, a, b in ((-w + t / 2, 0, t / 2, h), (w - t / 2, 0, t / 2, h), (0, h - t / 2, w, t / 2), (0, -h + t / 2, w, t / 2)):
        g.box(q + B @ A(x, y, 0), (a, b, t * .55), t * .25, B, GOLD, bone, **P)


def on(fn, p):
    q, n = project(fn, np.asarray(p, float)[None], 0.0, 16)
    return q[0].astype(float), norm(n[0].astype(float))


K = lambda *c: tuple(np.array(c, float) / 255)
RED, DRED, YEL, GREY, DARK, STEEL, HOLE = K(150, 50, 48), K(108, 34, 36), K(196, 146, 44), K(84, 80, 86), K(56, 53, 60), K(136, 136, 146), K(26, 24, 30)
GOLD, OLIVE, DOLIVE, LEATHER, BLACK, LIT, LIT_HI, AMBER, CHROME = K(172, 120, 44), K(94, 84, 56), K(70, 62, 44), K(64, 56, 54), K(48, 46, 50), K(255, 142, 18), K(255, 190, 62), K(150, 62, 12), K(158, 160, 170)
I = np.eye(3)
BACK = np.stack([A(-1, 0, 0), A(0, 0, 1), A(0, 1, 0)], 1)                            # looking at his back: x to the right, y up, z toward the viewer
FRONT = np.stack([A(1, 0, 0), A(0, 0, 1), A(0, -1, 0)], 1)                            # and at his front


def light(g, o, R, w, h, bone, d=.004, **P):
    """One lit bar: a dark slot, a glowing tube in it."""
    g.box(o, (w + .0022, h + .0022, d * .6), .0008, R, AMBER, bone, **P)
    g.box(o + R[:, 2] * d * .5, (w, h, d), min(w * .6, .003), R, LIT, bone, **P)
    g.box(o + R[:, 2] * d * 1.45, (w * .42, h * .82, d * .2), .0004, R, LIT_HI, bone, **P)


def bolt(g, o, R, r, bone, **P):
    g.tube(o - R[:, 2] * .002, o + R[:, 2] * .003, r, r * .8, STEEL, bone, n=8, c=r * .25, x=R[:, 0], **P)


def tool():
    """The wrench, at its own joint: hanging, open jaw down, ring jaw up."""
    g = Hard(NAMES)
    o, k = J['wrench'], 1.18
    R = np.stack([A(1, 0, 0), A(0, 0, 1), A(0, -1, 0)], 1)
    B = 'wrench'
    s_ = lambda q: [(x * k, y * k) for x, y in q]
    g.slab(s_([(-.0085, -.088), (.0085, -.088), (.0100, -.006), (-.0100, -.006)]), .0060, .0026, o, R, CHROME, B)
    g.tube(o + A(0, 0, -.014), o + A(0, 0, .017), .0180, .0180, GOLD, B, n=12, c=.0035)
    for s, z, a0, r in ((1, .038, 90, .0235), (-1, -.108, -90, .0270)):                 # a jaw: a thick C, open away from the shaft
        th = np.radians(a0 + np.linspace(38, 322, 15))
        out = [(np.cos(t) * r, z + np.sin(t) * r) for t in th]
        inn = [(np.cos(t) * r * .46, z + np.sin(t) * r * .46 + s * .002) for t in th[::-1]]
        g.slab(s_(out + inn), .0076, .0021, o, R, CHROME, B)
    return g


def flat(n):
    """Across, up and out of a surface facing n."""
    U = norm(A(0, 0, 1) - n * n[2])
    return np.stack([np.cross(U, n), U, n], 1)


def kit(fv, ft):
    """What hangs on him in front: buckles, the power cell on his chest, belt things."""
    g = Hard(NAMES)
    for mi in (False, True):
        q, n = on(fv, (.142, -.32, .600))
        B = flat(n)
        g.box(q + n * .018, (.0300, .0400, .010), .004, B, DOLIVE, 'chest', mirror=mi)
        buckle(g, q + n * .0300, n, A(0, 0, 1), .0440, .0440, 'chest', t=.0115, mirror=mi)
        g.box(q + n * .030, (.0070, .0400, .006), .002, B, GOLD, 'chest', mirror=mi)
    q, n = on(fv, (0, -.32, .530))                                                    # the cell
    n = norm(A(0, n[1], n[2] * .5))
    B = flat(n)
    o = q + n * .016
    g.slab([(-.064, -.060), (.064, -.060), (.064, .062), (-.064, .062)], .026, .008, o, B, GREY, 'chest', cut=.009)
    g.slab([(-.049, -.045), (.049, -.045), (.049, .047), (-.049, .047)], .0040, .0018, o + n * .0270, B, DARK, 'chest', cut=.006)
    for x in (-.0280, 0, .0280):
        light(g, o + B @ A(x, .001, .0305), B, .0090, .0350, 'chest', .0050)
    for x in (-.054, .054):
        for y in (-.051, .053):
            bolt(g, o + B @ A(x, y, .026), B, .0050, 'chest')
        g.tube(o + B @ A(x * .5, .060, 0), o + B @ A(x * .5, .080, -.006), .0065, .006, DARK, 'chest', n=8, c=.0015)
    # belt
    q, n = on(ft, (.085, -.30, .440))
    buckle(g, q + n * .0230, n, A(0, 0, 1), .0390, .0330, 'hips', t=.0105)
    g.box(q + n * .0230, (.0060, .0300, .005), .002, flat(n), GOLD, 'hips')
    for x, y, w in ((-.195, -.20, .043), (.180, -.24, .036), (-.215, .02, .040), (.215, .02, .040)):              # pouches
        q, n = on(ft, (x, y, .432))
        n = norm(A(n[0], n[1], 0))
        B = flat(n)
        o = q + n * .030 + A(0, 0, -.016)
        g.slab([(-w, -.044), (w, -.044), (w + .003, .038), (-w - .003, .038)], .0260, .009, o, B, OLIVE, 'hips', cut=.007)
        g.slab([(-w - .005, .004), (0, -.012), (w + .005, .004), (w + .005, .044), (-w - .005, .044)], .0300, .007, o, B, DOLIVE, 'hips', cut=.004)
        g.box(o + B @ A(0, -.002, .0310), (.0075, .0070, .004), .0015, B, GOLD, 'hips')
    # the wrench's loop
    o = J['wrench']
    g.box(o + A(0, .018, .014), (.0225, .010, .024), .004, I, LEATHER, 'hips')
    return g


def straps(fv, ft, fl):
    out = []
    for m, s in SIDES:                                                                 # over his shoulders, down the front, round to the pack
        P = np.array([(.130, .180, .620), (.138, .130, .680), (.142, .040, .705), (.144, -.070, .690), (.144, -.155, .655), (.142, -.195, .600), (.150, -.190, .540), (.185, -.130, .500), (.215, -.020, .490), (.210, .090, .500)]) * m
        out.append(('strap' + s, band(fv, P, .0330, .0120, n=48), lambda p: rig.weights(p, ['spine', 'chest'], .03)))
    th = np.linspace(0, 2 * np.pi, 34)
    ring = lambda c, r: np.stack([c[0] + np.sin(th) * r, c[1] - np.cos(th) * r, np.full(34, c[2])], 1)
    out.append(('girth', band(fv, ring((0, 0, .490), .25), .0200, .0110, n=60), lambda p: rig.weights(p, ['spine', 'chest'], .03)))
    out.append(('belt', band(ft, ring((0, 0, .438), .25), .0260, .0170, n=60), lambda p: rig.weights(p, ['hips', 'spine'], .03)))
    c = HIP + (KNEE - HIP) * .46
    for s, m in (('.l', X), ('.r', MIRROR)):
        out.append(('garter' + s, band(fl, ring((c[0], c[1], c[2]), .13) * m, .0220, .0100, n=38), lambda p, s=s: rig.only(p, 'upperleg' + s)))
    return out


# --- Machines -----------------------------------------------------------------------------------------------------------
oct_ = lambda w, h, c: [(-w + c, -h), (w - c, -h), (w, -h + c), (w, h - c), (w - c, h), (-w + c, h), (-w, h - c), (-w, -h + c)]


def pack():
    """Made at the lean body's size; parts() stretches it over his back (PACK)."""
    g = Hard(NAMES)
    B = 'backpack'
    o = lambda x, y, z: A(-x, z, y)                                                    # BACK's (across, up, out)
    g.slab([(-.098, .392), (.098, .392), (.120, .420), (.120, .600), (.100, .660), (-.100, .660), (-.120, .600), (-.120, .420)], .050, .010, o(0, 0, .150), BACK, DARK, B)
    for z in (.410, .432, .454):                                                       # ribs under
        g.box(o(0, z, .200), (.060, .0065, .012), .003, BACK, BLACK, B)
    for s in (1, -1):
        g.box(o(s * .088, .430, .185), (.022, .034, .022), .006, BACK, BLACK, B)
    # the red shell: a cap with stepped shoulders
    g.slab([(-.094, .482), (.094, .482), (.112, .520), (.112, .610), (.094, .640), (.070, .646), (.062, .676), (-.062, .676), (-.070, .646), (-.094, .640), (-.112, .610), (-.112, .520)], .044, .009, o(0, 0, .182), BACK, RED, B, cut=.004)
    g.slab([(-.060, .655), (.060, .655), (.054, .690), (-.054, .690)], .034, .007, o(0, 0, .168), BACK, DRED, B, cut=.004)
    # the vent
    g.slab([(p[0], p[1] + .582) for p in oct_(.047, .058, .014)], .009, .004, o(0, 0, .230), BACK, GREY, B)
    g.slab([(p[0], p[1] + .582) for p in oct_(.036, .047, .009)], .003, .001, o(0, 0, .239), BACK, HOLE, B)
    for z in (.548, .565, .582, .599, .616):
        g.box(o(0, z, .2425), (.032, .0048, .0035), .0014, BACK, STEEL, B)
    # hazard panels
    for s in (1, -1):
        c = o(s * .098, .548, .222)
        g.slab(oct_(.027, .043, .009), .012, .004, c, BACK, DRED, B)
        for y in (-.026, 0, .026):
            q = [(-.021, y - .015), (.021, y + .007), (.021, y + .0175), (-.021, y - .0045)]
            q = [(x * s, max(-.036, min(.036, yy))) for x, yy in q]
            g.slab(q if s > 0 else q[::-1], .0016, .0006, c + A(0, .0128, 0), BACK, YEL, B)
        for y in (.505, .628):
            bolt(g, o(s * .076, y, .226), BACK, .0050, B)
    # the lower box and its warning
    g.slab([(p[0], p[1] + .474) for p in oct_(.050, .032, .008)], .020, .005, o(0, 0, .214), BACK, RED, B)
    for s in (1, -1):
        g.box(o(s * .062, .474, .208), (.013, .016, .012), .003, BACK, GREY, B)
    tri = [A(-.021, -.016), A(.021, -.016), A(0, .020)]
    for i in range(3):
        a, b = tri[i], tri[(i + 1) % 3]
        t = norm(b - a)
        k = A(-t[1], t[0]) * .0055
        g.slab([a, b, b + k - t * .008, a + k + t * .008], .0014, .0005, o(0, .474, .2355), BACK, YEL, B)
    g.slab([(-.0022, -.004), (.0022, -.004), (.0026, .008), (-.0026, .008)], .0014, .0005, o(0, .474, .2355), BACK, YEL, B)
    # the handle
    for s in (1, -1):
        g.box(o(s * .034, .700, .176), (.0065, .014, .009), .002, BACK, GREY, B)
    g.box(o(0, .714, .176), (.042, .0068, .0095), .003, BACK, DARK, B)
    return g


PACK = lambda v: np.stack([v[:, 0] * 2.10, .150 + (v[:, 1] - .100) * 1.45, .450 + (v[:, 2] - .392) * 1.24], 1)


def seats():
    """Where the arms leave the pack: a dark block out of each shoulder of it, under a red cowl."""
    g = Hard(NAMES)
    a, b = J['ServoUpper.L'], J['ServoLower.L']
    u = norm(b - a)
    for mi in (False, True):
        g.box(a - u * .052, (.060, .060, .046), .014, frame(u, (0, 1, 0)), DARK, 'backpack', mirror=mi)
        g.box(a + A(-.020, -.004, -.100), (.050, .078, .052), .012, I, RED, 'backpack', mirror=mi)
    return g


def gun_axes():
    F = norm(REST['muzzle.l'][:3, 1])
    U = norm(A(0, 0, 1) - F * F[2])
    return F, U, np.cross(U, F)                                                        # ahead, up, outward (his left arm's)


F_, U_, O_ = gun_axes()
O_ = O_ * np.sign(O_[0])
GRIP = J['Claw.L']
at = lambda u, y, o=0.0: GRIP + F_ * u + U_ * y + O_ * o
SEEN = np.stack([F_, U_, np.cross(F_, U_)], 1)                                          # an outline seen from the side
WORN = K(196, 138, 36)


def arms():
    """The pack's arms: jointed links with pistons in them, a yellow collar at each end."""
    g = Hard(NAMES)
    a, b, c = (J[n + '.L'] for n in ('ServoUpper', 'ServoLower', 'ServoWrist'))
    for mi, S in ((False, '.L'), (True, '.R')):
        P = dict(mirror=mi)
        n1, n2, n3, r1, r2 = ('ServoUpper' + S, 'ServoLower' + S, 'ServoWrist' + S, 'ServoRod' + S, 'ServoRod2' + S)
        u, L = norm(b - a), np.linalg.norm(b - a)
        H = frame(u, (0, 1, 0))
        g.tube(a - u * .010, a + u * .050, .056, .052, DARK, n1, n=22, c=.007, **P)
        g.ring(a + u * .062, H, .034, .0660, .0190, WORN, n1, n=30, c=.006, **P)
        for k in range(8):                                                              # studs round the collar
            t = 2 * np.pi * (k + .5) / 8
            r = H[:, 0] * np.cos(t) + H[:, 1] * np.sin(t)
            g.box(a + u * .062 + r * .0655, (.0040, .0040, .0055), .001, H, DARK, n1, **P)
        g.tube(a + u * .070, a + u * (L - .036), .0480, .0450, GREY, n1, n=18, c=.006, **P)
        g.tube(a + u * (L * .52), a + u * (L * .60), .0505, .0500, DARK, n1, n=18, c=.004, **P)
        g.tube(b - u * (L - .030), b - u * .010, .0300, .0300, STEEL, r1, n=16, c=.003, **P)     # the piston
        h, M = norm(c - b), np.linalg.norm(c - b)
        s = norm(np.cross(u, h))
        g.tube(b - s * .050, b + s * .050, .0470, .0470, DARK, n2, n=22, c=.007, **P)       # the elbow's pin
        for k in (1, -1):
            g.tube(b + s * k * .048, b + s * k * .057, .0250, .0220, WORN, n2, n=18, c=.003, **P)
        g.tube(b + h * .030, c - h * .038, .0420, .0400, GREY, n2, n=18, c=.006, **P)
        g.tube(b + h * M * .45, b + h * M * .55, .0445, .0440, DARK, n2, n=18, c=.004, **P)
        g.tube(c - h * (M - .030), c - h * .010, .0260, .0260, STEEL, r2, n=16, c=.003, **P)
        # the wrist: a dark ball, and the cuff that turns with the hand
        w = norm(at(-.030, -.010, .040) - c)
        g.tube(c - w * .026, c + w * .020, .0360, .0400, DARK, n3, n=18, c=.006, **P)
        g.ring(c + w * .012, frame(w, (0, 0, 1)), .024, .0560, .0170, WORN, n3, n=28, c=.005, **P)
        metal_hand(g, S, P)
        blaster(g, 'gun' + S.lower(), P)
    return g


def metal_hand(g, S, P):
    """A palm down the outside of the grip, a hazard plate on its back; three jointed fingers round the front, a thumb behind."""
    B, R = 'Claw' + S, np.stack([F_, U_, O_], 1)
    g.slab([(-.068, -.052), (-.020, -.060), (.014, -.052), (.022, .044), (-.010, .058), (-.058, .052), (-.074, .010)], .0170, .007, at(0, 0, .0440), SEEN, DARK, B, cut=.006, **P)
    g.slab([(-.062, -.044), (-.030, -.048), (-.030, .048), (-.056, .046), (-.070, .008)], .0260, .008, at(-.018, 0, .0220), SEEN, GREY, B, cut=.005, **P)
    g.slab([(-.060, -.044), (-.012, -.050), (.008, -.030), (.010, .030), (-.012, .048), (-.054, .042), (-.066, .004)], .0080, .004, at(0, 0, .0680), SEEN, RED, B, cut=.005, **P)
    for y in (-.022, .012):                                                              # its stripes
        g.slab([(-.056, y - .012), (.004, y + .010), (.004, y + .026), (-.056, y + .004)], .0014, .0005, at(0, 0, .0768), SEEN, WORN, B, **P)
    for u, y in ((-.050, .032), (-.050, -.034), (.000, .026), (.000, -.032)):
        g.tube(at(u, y, .074), at(u, y, .0785), .0040, .0034, STEEL, B, n=8, c=.001, **P)
    def link(p, q, r, bone, col=GREY):
        d = norm(np.asarray(q) - np.asarray(p))
        g.tube(p, q, r, r * .94, col, bone, n=12, c=r * .34, x=U_, **P)

    def pin(p, r, bone):
        g.tube(np.asarray(p) - U_ * r * .92, np.asarray(p) + U_ * r * .92, r * .98, r * .98, DARK, bone, n=14, c=r * .2, x=F_, **P)
    for y, r, out in ((.036, .0165, .004), (-.001, .0172, .002), (-.037, .0160, 0)):
        k, m, f, e = at(.012, y, .050), at(.056 + out, y, .036), at(.057 + out, y, -.018), at(.026 + out, y - .001, -.046)
        pin(k, r * 1.10, 'JawIn' + S)
        link(at(.022, y, .048), at(.048 + out, y, .040), r, 'JawIn' + S)
        pin(m, r * 1.04, 'JawInTip' + S)
        link(at(.058 + out, y, .026), at(.058 + out, y, -.010), r, 'JawInTip' + S)
        pin(f, r * .98, 'JawInTip' + S)
        link(at(.050 + out, y, -.024), e, r * .96, 'JawInTip' + S, DARK)
    r = .0180
    pin(at(-.055, .030, .020), r * 1.1, 'JawOut' + S)
    link(at(-.057, .031, .010), at(-.058, .032, -.020), r, 'JawOut' + S)
    pin(at(-.058, .032, -.028), r, 'JawOutTip' + S)
    link(at(-.050, .033, -.036), at(-.006, .037, -.046), r * .94, 'JawOutTip' + S, DARK)


def blaster(g, bone, P):
    """A pistol: a red slab-sided housing with three lit bars a side, a sight lamp on top, a yellow muzzle, trigger and heel."""
    q = at
    S_ = SEEN
    # the grip, raked back
    g.slab([(-.050, -.098), (.012, -.112), (.036, .046), (-.026, .052)], .0205, .008, GRIP, S_, DARK, bone, cut=.005, **P)
    for i in range(5):
        y = -.080 + i * .025
        c = (.006 + (y + .1) * .150) - .025
        g.slab([(c - .022, y - .0060), (c + .020, y - .0100), (c + .022, y + .0010), (c - .020, y + .0050)], .0235, .002, GRIP, S_, BLACK, bone, **P)
    g.slab([(-.058, -.116), (.014, -.132), (.018, -.108), (-.054, -.092)], .0250, .005, GRIP, S_, WORN, bone, cut=.003, **P)
    # trigger and guard
    g.slab([(.046, .000), (.056, -.004), (.066, .030), (.064, .050), (.046, .050)], .0080, .003, GRIP, S_, WORN, bone, **P)
    for p in ([(.036, .010), (.046, -.022), (.052, -.018), (.044, .014)], [(.046, -.022), (.092, -.022), (.092, -.014), (.050, -.014)], [(.092, -.022), (.108, .000), (.108, .050), (.099, .050), (.099, .004), (.088, -.014)]):
        g.slab(p, .0070, .0020, GRIP, S_, GREY, bone, **P)
    # housing
    g.slab([(-.074, .044), (.150, .044), (.150, .072), (-.080, .072)], .0310, .006, GRIP, S_, DARK, bone, cut=.004, **P)
    g.slab([(-.086, .062), (.020, .058), (.034, .050), (.128, .050), (.146, .066), (.146, .116), (.132, .132), (-.066, .132), (-.086, .108)], .0400, .009, GRIP, S_, RED, bone, cut=.005, **P)
    g.slab([(-.092, .074), (-.060, .074), (-.056, .118), (-.080, .118)], .0430, .005, GRIP, S_, DRED, bone, cut=.004, **P)
    g.slab([(-.054, .128), (.090, .128), (.080, .144), (-.040, .144)], .0230, .005, GRIP, S_, GREY, bone, cut=.003, **P)
    g.slab([(.142, .058), (.158, .064), (.158, .120), (.142, .126)], .0360, .005, GRIP, S_, GREY, bone, cut=.004, **P)
    for s in (1, -1):
        Q = S_ if s > 0 else np.stack([-S_[:, 0], S_[:, 1], -S_[:, 2]], 1)
        Q = Q if Q[:, 2] @ O_ * s > 0 else np.stack([-Q[:, 0], Q[:, 1], -Q[:, 2]], 1)
        g.box(q(.082, .090, s * .0400), (.0400, .0290, .0026), .001, Q, DRED, bone, **P)
        for u in (.058, .082, .106):
            light(g, q(u, .090, s * .0420), Q, .0068, .0220, bone, .0036, **P)
        for u, y in ((-.044, .118), (.026, .118), (-.044, .072), (.026, .070), (.134, .062)):
            g.tube(q(u, y, s * .0385), q(u, y, s * .0435), .0048, .0040, STEEL, bone, n=8, c=.001, **P)
        g.box(q(-.010, .096, s * .0405), (.0260, .0022, .0010), .0004, Q, HOLE, bone, **P)
    T = frame(F_, U_)
    g.tube(q(.154, .090), q(.186, .090), .0330, .0310, DARK, bone, n=22, c=.005, x=U_, **P)
    g.ring(q(.203, .090), T, .0240, .0420, .0210, WORN, bone, n=30, c=.006, inner=HOLE, **P)
    g.tube(q(.184, .090), q(.196, .090), .0245, .0225, HOLE, bone, n=22, c=.002, x=U_, **P)
    g.tube(q(.194, .090), q(.1985, .090), .0130, .0110, LIT, bone, n=18, c=.001, x=U_, **P)
    # the sight lamp
    g.slab([(.060, .138), (.118, .138), (.122, .146), (.120, .170), (.108, .178), (.076, .178), (.062, .164)], .0220, .006, GRIP, S_, RED, bone, cut=.004, **P)
    g.tube(q(.116, .160), q(.127, .160), .0150, .0130, LIT, bone, n=18, c=.003, x=U_, **P)
    for s in (1, -1):
        g.tube(q(.092, .160, s * .0205), q(.092, .160, s * .0255), .0110, .0095, LIT, bone, n=16, c=.002, **P)


def parts():
    out = []

    def put(name, painter, v, f, tris, **k):
        out.append(dict(name=name, painter=painter, v=np.asarray(v, float), f=[tuple(int(i) for i in q) for q in f], tris=tris, **k))

    def top(name, painter, field, tris, **k):
        v, f = field.mesh()
        put(name, painter, hs(v), f, tris, skin=lambda p: rig.only(p, 'head'), **k)
    top('head', 'pelt_head', head(), 6500, texels=1.25)
    top('hair', 'hair', hair(), 5200, texels=1.35)
    top('face', 'face', face(), 7000, texels=1.9)
    top('teeth', 'teeth', teeth(), 700, texels=1.7)
    g = Field((-.07, -.33, .73), (.07, -.20, .82), .0018)
    for m, _ in SIDES:
        g.add(ell(A(.0190, -.2800, .7720) * m, (.0215, .0165, .0165)), .012)
    g.add(ell((0, -.282, .778), (.024, .0175, .0150)), .010)
    for m, _ in SIDES:
        g.cut(ell(A(.0170, -.2960, .7680) * m, (.0085, .010, .0055), frame((0, -1, 0), A(1 * m[0], 0, .35))), .003)
    top('nose', 'nose', g, 700, texels=1.8)
    for m, s in SIDES:
        top('ear_' + s[1], 'ear', ear(m), 1900, texels=1.2)
        g = Field(EYE * m - .09, EYE * m + .09, .0034)
        g.add(ell(EYE * m, EYE_R))
        g.keep(lambda p: p[:, 2] - np.interp(np.abs(p[:, 0]), (.014, .027, .062, .095, .120), (.816, .828, .856, .880, .880)), .002)          # nothing of it above his lid
        top('eye_' + s[1], 'eyes', g, 700, texels=2.5)
        g = Field(A(.08, -.21, .87) * m - .12, A(.08, -.21, .87) * m + .12, .0022)
        g.add(chain([(lid(x, y, z) + A(0, -.006, .001)) * m for x, y, z in ((.024, -.2350, .8650), (.052, -.2400, .8900), (.090, -.2290, .9170), (.124, -.2020, .9360), (.152, -.1700, .9340))], (.0080, .0130, .0145, .0125, .0060)))
        top('brow_' + s[1], 'brows', g, 460, texels=1.4)
        v, f = foot(m).mesh()
        put('foot_' + s[1], 'foot', ft_(v * m) * m, f, 2200, skin=lambda p, s=s: rig.weights(p, ['foot' + s, 'lowerleg' + s], .014), texels=1.05)
    v, f = hand().mesh()
    v = hd(v)
    put('hand_l', 'hand', v, f, 3000, skin=lambda p: rig.hand(p, '.l'), texels=1.15, open=.62)
    put('hand_r', 'hand', v * MIRROR, [q[::-1] for q in f], 3000, skin=lambda p: rig.hand(p, '.r'), texels=1.15, open=.62)
    put('trunk', 'pelt', *trunk().mesh(), 14000, skin=rig.body, texels=1.0)
    trunk_w = lambda p: rig.weights(p, ['hips', 'spine', 'chest', 'neck'], .025)
    put('belly', 'belly', *belly().mesh(), 1500, skin=trunk_w, texels=1.0)
    put('vest', 'vest', *vest().mesh(), 4200, skin=lambda p: rig.weights(p, ['spine', 'chest'], .025), texels=1.0)
    v, f = pads().mesh()
    pw = lambda s: (lambda p: rig.only(p, 'chest') * .55 + rig.only(p, 'upperarm' + s) * .45)
    put('pad_l', 'olive', v, f, 1500, skin=pw('.l'), texels=1.0)
    put('pad_r', 'olive', v * MIRROR, [q[::-1] for q in f], 1500, skin=pw('.r'), texels=1.0)
    ft = trunk(.0080, .22, False).fn()
    big = Field((-.42, -.42, .20), (.42, .42, .95), .008, .22)
    _torso(big)
    big.d -= np.float32(.0150)
    fv = big.fn()
    for n, (v, f, a), w in straps(fv, ft, ft):
        put(n, 'belt' if n in ('belt', 'girth') else 'webbing', v, f, 0, w=w(v), attr=a, texels=1.0)
    for n, g in (('tool', tool()), ('kit', kit(fv, ft)), ('pack', pack()), ('seats', seats()), ('arms', arms())):
        v, f, a, w = g.done()
        put(n, 'gear', PACK(v) if n == 'pack' else v, f, 0, w=w, attr=a, texels={'tool': 1.1, 'kit': 1.1, 'pack': .85, 'seats': .8}.get(n, .95))
    return out
