"""Koko's shapes, from his key art (handoff/references-2026-12-23/koko-final.png): a lean, long-limbed monkey with swept hair,
saucer ears and a crooked grin, in an olive field vest and tool belt; a red pack whose two arms, on ball joints high behind his
ears, carry his blasters. His hands are empty. His head is made at the size of an older model of him and set on at HK of it (hs)."""
import numpy as np

import rig
from anatomy import *
from forms import Hard, X, band, chain, curve, tube
from pelage import cuff, tufts
from sdf import *

REACH = 0.10
SIDES = ((X, '.l'), (MIRROR, '.r'))
HK, HO, HN0 = .66, A(0, -.005, .655), A(0, -.022, .662)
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


def _torso(f):
    f.add(ell((0, .004, .548), (.108, .084, .100)))
    for m, _ in SIDES:
        f.add(ell(A(.046, -.046, .580) * m, (.052, .042, .040)), .018)                                     # chest
    f.add(ell((0, -.002, .425), (.090, .078, .110)), .04)
    f.add(ell((0, .004, .345), (.094, .082, .066)), .04)
    f.add(cone((0, .006, .60), (0, -.012, .70), .050, .052), .03)
    return f


def trunk(voxel=.0036, far=.05, tail=True, pad=0.0):
    f = Field((-.46 - pad, -.17 - pad, .03 - pad), (.46 + pad, .88, .72 + pad), voxel, far) if tail else Field((-.50, -.30, -.10), (.50, .30, .85), voxel, far)
    _torso(f)
    for m, s in SIDES:
        f.add(cone((SH + A(-.012, 0, -.006)) * m, EL * m, .046, .038), .03)
        f.add(ell((SH + (EL - SH) * .55 + A(.004, -.008, .004)) * m, (.040, .040, .062), frame(norm((EL - SH) * m))), .02)
        f.add(cone(EL * m, (WR + (EL - WR) * .10) * m, .039, .035), .015)
        f.add(ell((EL + (WR - EL) * .34) * m, (.043, .044, .070), frame(norm((WR - EL) * m))), .02)                                  # forearm
        f.add(cone((HIP + A(.008, 0, 0)) * m, KNEE * m, .070, .052), .03)
        f.add(cone(KNEE * m, (ANK + A(0, 0, .022)) * m, .050, .038), .02)
        f.add(ell((KNEE + (ANK - KNEE) * .30 + A(0, .012, 0)) * m, (.044, .048, .060)), .02)                                         # calf
        if tail:
            ax = norm(WR - EL)
            cuff(f, (WR - ax * .030) * m, frame(ax * m, (0, 1, 0)), ax * m, .030, .030, 7, .040, .013, out=.007)
            ax = norm(ANK - KNEE)
            cuff(f, (ANK + A(0, 0, .040)) * m, frame(ax * m, (0, 1, 0)), ax * m, .032, .032, 7, .038, .013, out=.008)
            tufts(f, (EL + A(.012, .030, .004)) * m, A(.25, .5, -.9) * m, A(0, .012, 0), .045, .016)                                     # elbow
    if tail:
        P = curve(TAIL, 60)
        f.add(chain(P, curve([.034, .031, .030, .031, .032, .034, .035, .036, .035, .033, .030, .024], 60)), .012)
    return f


def belly():
    f = Field((-.10, -.16, .24), (.10, .05, .47), .0028)
    f.add(ell((0, -.030, .385), (.066, .064, .072)))
    f.add(ell((0, -.026, .345), (.058, .066, .046)), .02)
    for x, z in ((-.030, .345), (0, .335), (.030, .345), (-.044, .372), (.044, .372)):
        tufts(f, A(x, -.074, z), A(x * 3, .10, -1), A(0, -.004, 0), .040, .016, .012)
    return f


def foot(m):
    a, d = ANK, norm(A(0.17, -0.985, 0))
    s = A(-d[1], d[0], 0) * -1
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
    a, b = J['hand.l'], (J['IndexCurl.L'] + J['MiddleCurl.L'] + J['OuterCurl.L']) / 3
    f.add(cone(a + (EL - WR) * 0.18, a + (b - a) * 0.2, 0.037, 0.038))
    k = J['OuterCurl.L'] - J['IndexCurl.L']
    R = np.stack([norm(k), norm(b - a), np.cross(norm(k), norm(b - a))], 1)
    f.add(ell(a + (b - a) * 0.62, (0.058, 0.064, 0.036), R), 0.02)
    f.add(chain([a + (b - a) * 0.30 + A(-0.004, -0.028, 0), J['ThumbCurl.L']], (0.034, 0.029)), 0.02)
    for n, r in (('Index', 0.0255), ('Middle', 0.0265), ('Outer', 0.0245), ('Thumb', 0.0260)):
        p, q = J[n + 'Curl.L'], J[n + 'Tip.L']
        e = q + REST[n + 'Tip.L'][:3, 1] * 0.036
        f.add(chain([p, q, e], (r * 0.96, r * 0.97, r * 1.04)), 0.0035)
    return f


# --- What he wears ------------------------------------------------------------------------------------------------------------
def vest():
    """An open-necked field vest, arms bare, stopping above the belt."""
    f = Field((-.17, -.16, .43), (.17, .15, .68), .0034)
    _torso(f)
    f.d -= np.float32(.0105)

    def shape(p):
        x, y, z = np.abs(p[:, 0]), p[:, 1], p[:, 2]
        hem = .470 - z
        neck = .050 - np.sqrt((p[:, 0] / 1.0) ** 2 + (np.maximum(0, .640 - z) * .80) ** 2 + (np.minimum(0, .02 - y) * 0) ** 2)    # a scoop at his throat
        neck = np.where(y < .02, neck, z - .632)
        arm = .056 - np.sqrt((p[:, 1] - .006) ** 2 + (z - .592) ** 2)
        arm = np.where(x > .075, arm, -.05)
        return np.maximum(np.maximum(hem, neck), np.maximum(arm, z - .640))
    f.keep(shape, .006)
    inner = Field((-.17, -.16, .43), (.17, .15, .68), .0034)
    _torso(inner)
    g = inner.fn()
    f.cut(Shape(lambda p: g(p) + .004, A(-.17, -.16, .43), A(.17, .15, .68)), .001)
    return f


def pads():
    """The rolled guards over his shoulders."""
    f = Field((.02, -.13, .48), (.24, .15, .73), .0032)
    ax = norm(A(.92, -.02, -.10))
    R = frame(ax, (0, 0, 1))
    for c, r, w in ((SH + A(-.006, .002, .004), .064, .0165), (SH + A(.020, .002, .000), .068, .0145)):
        th = np.radians(np.linspace(-128, 128, 26))
        k = R[:, 1] if abs(R[2, 1]) > abs(R[2, 0]) else R[:, 0]
        k = k * np.sign(k[2])
        s = np.cross(ax, k)
        f.add(chain([c + k * np.cos(t) * r * 1.02 + s * np.sin(t) * r for t in th], (w,) * 26), .010)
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
GOLD, OLIVE, DOLIVE, LEATHER, BLACK, LIT, LIT_HI, AMBER, CHROME = K(172, 120, 44), K(88, 82, 60), K(66, 62, 48), K(64, 56, 54), K(48, 46, 50), K(255, 176, 26), K(255, 226, 96), K(150, 70, 14), K(158, 160, 170)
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
    o = J['wrench']
    R = np.stack([A(1, 0, 0), A(0, 0, 1), A(0, -1, 0)], 1)
    B = 'wrench'
    g.slab([(-.0085, -.088), (.0085, -.088), (.0100, -.006), (-.0100, -.006)], .0050, .0024, o, R, CHROME, B)
    g.tube(o + A(0, 0, -.012), o + A(0, 0, .014), .0150, .0150, GOLD, B, n=12, c=.003)
    for s, z, a0, r in ((1, .038, 90, .0235), (-1, -.108, -90, .0270)):                 # a jaw: a thick C, open away from the shaft
        th = np.radians(a0 + np.linspace(38, 322, 15))
        out = [(np.cos(t) * r, z + np.sin(t) * r) for t in th]
        inn = [(np.cos(t) * r * .46, z + np.sin(t) * r * .46 + s * .002) for t in th[::-1]]
        g.slab(out + inn, .0064, .0018, o, R, CHROME, B)
    return g


def kit(fv, ft):
    """What hangs on him in front: buckles, the power cell on his chest, belt things."""
    g = Hard(NAMES)
    for mi, m in ((False, X), (True, MIRROR)):
        q, n = on(fv, (.076, -.20, .578))
        buckle(g, q + n * .0135, n, A(0, 0, 1), .0265, .0290, 'chest', mirror=mi)
        g.box(q + n * .010, (.0130, .0130, .006), .002, np.stack([np.cross(A(0, 0, 1), n) / np.linalg.norm(np.cross(A(0, 0, 1), n)), np.cross(n, np.cross(A(0, 0, 1), n) / np.linalg.norm(np.cross(A(0, 0, 1), n))), n], 1), OLIVE, 'chest', mirror=mi)
    q, n = on(fv, (0, -.20, .520))                                                    # the cell
    n = norm(A(0, n[1], n[2] * .5))
    U = norm(A(0, 0, 1) - n * n[2])
    B = np.stack([np.cross(U, n), U, n], 1)
    o = q + n * .012
    g.slab([(-.041, -.044), (.041, -.044), (.041, .046), (-.041, .046)], .018, .006, o, B, GREY, 'chest', cut=.006)
    g.slab([(-.031, -.032), (.031, -.032), (.031, .034), (-.031, .034)], .0030, .0014, o + n * .0190, B, DARK, 'chest', cut=.004)
    for x in (-.0180, 0, .0180):
        light(g, o + B @ A(x, .001, .0215), B, .0058, .0250, 'chest')
    for x in (-.035, .035):
        for y in (-.038, .040):
            bolt(g, o + B @ A(x, y, .018), B, .0036, 'chest')
        g.tube(o + B @ A(x * .5, .044, 0), o + B @ A(x * .5, .058, -.004), .0045, .004, DARK, 'chest', n=8, c=.001)
    # belt
    q, n = on(ft, (.030, -.20, .432))
    buckle(g, q + n * .0160, n, A(0, 0, 1), .0280, .0250, 'hips')
    q, n = on(ft, (-.118, -.10, .428))
    n = norm(A(n[0], n[1], 0))
    B = np.stack([np.cross(A(0, 0, 1), n), A(0, 0, 1), n], 1)
    o = q + n * .024 + A(0, 0, -.012)
    g.slab([(-.031, -.036), (.031, -.036), (.033, .032), (-.033, .032)], .0190, .006, o, B, OLIVE, 'hips', cut=.005)
    g.slab([(-.035, .000), (0, -.012), (.035, .000), (.035, .036), (-.035, .036)], .0225, .005, o, B, DOLIVE, 'hips', cut=.003)
    g.box(o + B @ A(0, -.004, .0235), (.0055, .0050, .003), .001, B, GOLD, 'hips')
    # shells on a bandolier down his left hip
    for i in range(4):
        q, n = on(ft, (.098 + .0065 * i, -.115 + .016 * i, .418 - .014 * i))
        n = norm(A(n[0], n[1], .0))
        D = norm(A(.15, .05, -1))
        o = q + n * .020
        g.tube(o - D * .024, o + D * .012, .0092, .0092, YEL, 'hips', n=10, c=.0016)
        g.tube(o + D * .010, o + D * .026, .0096, .0080, GREY, 'hips', n=10, c=.003)
        g.tube(o - D * .006, o + D * .001, .0108, .0108, LEATHER, 'hips', n=10, c=.0012)
    q, n = on(ft, (.120, -.030, .400))
    g.box(q + n * .016, (.012, .030, .020), .004, np.stack([n, np.cross(A(0, 0, 1), n) / np.linalg.norm(np.cross(A(0, 0, 1), n)), np.cross(n, np.cross(A(0, 0, 1), n) / np.linalg.norm(np.cross(A(0, 0, 1), n)))], 1), LEATHER, 'hips')
    # the wrench's loop
    o = J['wrench']
    g.box(o + A(0, .014, .012), (.0175, .006, .020), .003, I, LEATHER, 'hips')
    return g


def straps(fv, ft, fl):
    out = []
    for m, s in SIDES:                                                                 # over his shoulders, down the front, round to the pack
        P = np.array([(.074, .098, .600), (.078, .070, .645), (.080, .020, .664), (.080, -.036, .650), (.078, -.080, .615), (.076, -.100, .570), (.082, -.098, .525), (.104, -.066, .490), (.122, -.010, .480), (.120, .050, .490)]) * m
        out.append(('strap' + s, band(fv, P, .0185, .0085, n=44), lambda p: rig.weights(p, ['spine', 'chest'], .03)))
    th = np.linspace(0, 2 * np.pi, 34)
    ring = lambda c, r: np.stack([c[0] + np.sin(th) * r, c[1] - np.cos(th) * r, np.full(34, c[2])], 1)
    out.append(('girth', band(fv, ring((0, 0, .492), .13), .0120, .0080, n=56), lambda p: rig.weights(p, ['spine', 'chest'], .03)))
    out.append(('belt', band(ft, ring((0, 0, .432), .13), .0190, .0125, n=56), lambda p: rig.weights(p, ['hips', 'spine'], .03)))
    c = HIP + (KNEE - HIP) * .52
    for z, w in ((0, .0200),):
        out.append(('garter', band(fl, ring((c[0], c[1], c[2] + z), .075), w, .0090, n=34), lambda p: rig.only(p, 'upperleg.l')))
    return out


# --- Machines -----------------------------------------------------------------------------------------------------------
oct_ = lambda w, h, c: [(-w + c, -h), (w - c, -h), (w, -h + c), (w, h - c), (w - c, h), (-w + c, h), (-w, h - c), (-w, -h + c)]


def pack():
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
    # the arms' seats
    for mi in (False, True):
        a, b = J['ServoUpper.L'], J['ServoLower.L']
        u = norm(b - a)
        g.box(a - u * .040, (.036, .036, .030), .008, frame(u, (0, 1, 0)), DARK, B, mirror=mi)
        g.box(a + A(.012, -.004, -.055), (.028, .046, .034), .007, I, RED, B, mirror=mi)
    return g


def sphere(c, r, col, n=20):
    v, f = [], []
    k = n // 2
    for i in range(k + 1):
        for j in range(n):
            a, b = np.pi * i / k, 2 * np.pi * j / n
            v.append(np.asarray(c) + r * A(np.sin(a) * np.cos(b), np.sin(a) * np.sin(b), np.cos(a)))
    for i in range(k):
        for j in range(n):
            q = (i * n + j, (i + 1) * n + j, (i + 1) * n + (j + 1) % n, i * n + (j + 1) % n)
            f.append(q)
    return np.array(v), f, np.array([(*col, .0)] * len(v))


def arms():
    g = Hard(NAMES)
    P = {}
    a, b, c, d = (J[n + '.L'] for n in ('ServoUpper', 'ServoLower', 'ServoWrist', 'Claw'))
    for mi, S in ((False, '.L'), (True, '.R')):
        P = dict(mirror=mi)
        n1, n2, n3, n4 = ('ServoUpper' + S, 'ServoLower' + S, 'ServoWrist' + S, 'Claw' + S)
        u, L = norm(b - a), np.linalg.norm(b - a)
        F = frame(u, (0, 1, 0))
        g.tube(a - u * .012, a + u * .030, .036, .034, GREY, n1, n=20, c=.005, **P)
        g.ring(a + u * .040, F, .020, .0410, .0115, YEL, n1, n=24, c=.004, **P)
        sq = lambda t0, t1, w0, w1, col, cc=.005: g.slab([(-w0, -w0 * .82), (w0, -w0 * .82), (w0, w0 * .82), (-w0, w0 * .82)], L * (t1 - t0) / 2, cc, a + u * L * (t0 + t1) / 2, F, col, n1, cut=.006, top=w1 / w0, **P)
        sq(.12, .86, .0255, .0235, DARK)
        sq(.20, .40, .0290, .0285, GREY)
        sq(.62, .80, .0265, .0290, GREY)
        for s in (1, -1):
            g.box(a + u * L * .50 + F[:, 1] * s * .0205, (.0070, .0030, L * .085), .0012, F, BLACK, n1, **P)
        # past the ball: a thick bent link to the gun
        h, M = norm(c - b), np.linalg.norm(c - b)
        H = frame(h, (0, 0, 1))
        g.ring(b + h * .036, H, .020, .0520, .0130, YEL, n2, n=28, c=.005, **P)
        for k in range(8):                                                             # notches worn round the ring
            t = 2 * np.pi * (k + .5) / 8
            r = H[:, 0] * np.cos(t) + H[:, 1] * np.sin(t)
            g.box(b + h * .036 + r * .0518, (.0032, .0032, .0060), .0008, H, DARK, n2, **P)
        g.tube(b + h * .046, b + h * .078, .042, .032, DARK, n2, n=18, c=.005, **P)
        g.tube(b + h * .070, c - h * .006, .0245, .0245, GREY, n2, n=14, c=.004, **P)
        g.box(b + h * M * .66, (.0230, .0265, .024), .006, H, DARK, n2, **P)
        # the wrist: a knuckle over the gun's mount
        sx = norm(np.cross(h, A(0, 0, 1)))
        g.tube(c - sx * .027, c + sx * .027, .0285, .0285, GREY, n3, n=18, c=.004, **P)
        for s in (1, -1):
            g.tube(c + sx * s * .026, c + sx * s * .031, .015, .014, YEL, n3, n=16, c=.0015, **P)
        blaster(g, 'gun' + S.lower(), P)
    return g


def gun_axes():
    F = norm(REST['muzzle.l'][:3, 1])
    U = norm(A(0, 0, 1) - F * F[2])
    return F, U, np.cross(F, U)


BIG = 1.22                                                                             # the blasters, about the joint that carries them


def blaster(g, bone, P):
    """Boxy red housing over a dark underbody, a stubby barrel with a glowing bore, three lit bars a side, a sight lamp on top."""
    F, U, S = gun_axes()                                                               # S: to his right
    M = J['Claw.L'] + (J['muzzle.l'] - J['Claw.L']) / BIG
    side = np.stack([F, U, np.cross(F, U)], 1)                                         # an outline seen from his right
    R = np.stack([np.cross(U, F), U, F], 1)
    q = lambda u, y, x=0: M + F * u + U * y + side[:, 2] * x
    g.slab([(-.198, -.044), (-.066, -.044), (-.058, -.030), (-.058, .018), (-.198, .018), (-.210, .006), (-.210, -.032)], .0330, .007, M, side, DARK, bone, cut=.004, **P)
    g.slab([(-.182, -.022), (-.172, -.030), (-.088, -.030), (-.074, -.016), (-.074, .030), (-.086, .040), (-.170, .042), (-.182, .032)], .0430, .008, M, side, RED, bone, cut=.004, **P)
    g.slab([(-.166, .034), (-.090, .032), (-.096, .050), (-.156, .052)], .0260, .005, M, side, DRED, bone, cut=.003, **P)
    g.slab([(-.090, .028), (-.076, .024), (-.076, .044), (-.090, .046)], .0350, .004, M, side, GREY, bone, **P)
    g.slab([(-.176, -.058), (-.104, -.058), (-.092, -.040), (-.186, -.040)], .0220, .005, M, side, GREY, bone, cut=.003, **P)
    for s in (1, -1):
        Q = np.stack([side[:, 0], side[:, 1] * 1.0, side[:, 2] * 1.0], 1) if s > 0 else np.stack([-side[:, 0], side[:, 1], -side[:, 2]], 1)
        g.box(q(-.122, .006, s * .0430), (.0290, .0220, .0022), .001, Q, DRED, bone, **P)
        for u in (-.139, -.122, -.105):
            light(g, q(u, .006, s * .0445), Q, .0052, .0175, bone, .0032, **P)
        for u, y in ((-.172, .030), (-.172, -.018), (-.086, .024)):
            bolt(g, q(u, y, s * .0425), Q, .0038, bone, **P)
        for u in (-.202, -.192):
            for y in (-.022, -.010, .002):
                g.box(q(u, y, s * .0330), (.0026, .0030, .0012), .0004, Q, HOLE, bone, **P)
    T = frame(F, U)
    g.tube(q(-.080, -.004), q(-.036, -.004), .0375, .0350, GREY, bone, n=20, c=.005, x=U, **P)
    g.tube(q(-.040, -.004), q(-.018, -.004), .0290, .0290, DARK, bone, n=20, c=.003, x=U, **P)
    g.ring(q(-.011, -.004), T, .0225, .0330, .0125, K(118, 92, 72), bone, n=28, c=.0035, inner=HOLE, **P)
    g.tube(q(-.020, -.004), q(-.0065, -.004), .0230, .0205, LIT, bone, n=24, c=.004, x=U, **P)
    g.tube(q(-.0080, -.004), q(-.0050, -.004), .0120, .0100, LIT_HI, bone, n=18, c=.001, x=U, **P)
    # lamp
    g.slab([(-.150, .050), (-.106, .050), (-.102, .056), (-.102, .078), (-.110, .084), (-.142, .084), (-.150, .076)], .0170, .004, M, side, GREY, bone, cut=.003, **P)
    g.ring(q(-.100, .068), T, .0095, .0145, .0045, K(118, 92, 72), bone, n=18, c=.0015, **P)
    g.tube(q(-.106, .068), q(-.0985, .068), .0100, .0085, LIT, bone, n=16, c=.0015, x=U, **P)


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
        put('foot_' + s[1], 'foot', *foot(m).mesh(), 2200, skin=lambda p, s=s: rig.weights(p, ['foot' + s, 'lowerleg' + s], .010), texels=1.05)
    v, f = hand().mesh()
    put('hand_l', 'hand', v, f, 3000, skin=lambda p: rig.hand(p, '.l'), texels=1.15, open=.62)
    put('hand_r', 'hand', v * MIRROR, [q[::-1] for q in f], 3000, skin=lambda p: rig.hand(p, '.r'), texels=1.15, open=.62)
    put('trunk', 'pelt', *trunk().mesh(), 12000, skin=rig.body, texels=1.0)
    trunk_w = lambda p: rig.weights(p, ['hips', 'spine', 'chest', 'neck'], .025)
    put('belly', 'belly', *belly().mesh(), 1500, skin=trunk_w, texels=1.0)
    put('vest', 'vest', *vest().mesh(), 4200, skin=lambda p: rig.weights(p, ['spine', 'chest'], .025), texels=1.0)
    v, f = pads().mesh()
    pw = lambda s: (lambda p: rig.only(p, 'chest') * .55 + rig.only(p, 'upperarm' + s) * .45)
    put('pad_l', 'olive', v, f, 1500, skin=pw('.l'), texels=1.0)
    put('pad_r', 'olive', v * MIRROR, [q[::-1] for q in f], 1500, skin=pw('.r'), texels=1.0)
    ft = trunk(.0065, .17, False).fn()
    big = Field((-.30, -.30, .20), (.30, .30, .85), .006, .17)
    _torso(big)
    big.d -= np.float32(.0105)
    fv = big.fn()
    for n, (v, f, a), w in straps(fv, ft, ft):
        put(n, 'belt' if n in ('belt', 'girth') else 'webbing', v, f, 0, w=w(v), attr=a, texels=1.0)
    for n, g in (('tool', tool()), ('kit', kit(fv, ft)), ('pack', pack()), ('arms', arms())):
        v, f, a, w = g.done()
        if n == 'arms':
            for S, m in (('.L', X), ('.R', MIRROR)):
                for b, k in (('Claw', BIG), ('gun', BIG), ('ServoWrist', 1.15), ('ServoLower', 1.13)):
                    n1, at = (b + S.lower(), J['Claw.L'] * m) if b == 'gun' else (b + S, J[b + '.L'] * m)
                    i = w[:, NAMES.index(n1)] > .5
                    v[i] = at + (v[i] - at) * k
        put(n, 'gear', v, f, 0, w=w, attr=a, texels={'tool': 1.2, 'kit': 1.2}.get(n, .95))
    b = J['ServoLower.L']
    v, f, a = sphere(b, .0575, K(74, 72, 80), 26)
    put('ball_l', 'gear', v, f, 0, w=rig.only(v, 'ServoLower.L'), attr=a)
    put('ball_r', 'gear', v * MIRROR, [q[::-1] for q in f], 0, w=rig.only(v, 'ServoLower.R'), attr=a)
    return out
