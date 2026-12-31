"""Morana's painted surface: for points on a part, their colour (sRGB 0..1), height (metres), roughness and metal; a fifth value is light it gives off.

Colours are read off handoff/wasp/morana-turnaround.jpg, morana-face-no-mask.png and morana-gun.webp."""
import functools

import numpy as np

import barrel
import clothes
import gun
import mask as mask_
import sculpt
import skull
from skull import flat
from anatomy import *
from forms import curve
from organic import along, bump, outline
from sdf import fbm, frame, noise, smooth

C = lambda *c: np.array(c, float) / 255
mix = lambda a, b, t: a + (b - a) * np.clip(np.asarray(t, float), 0, 1)[:, None]
FLAT = dict(head=C(232, 184, 72), labrum=C(232, 184, 72), maw=C(40, 14, 18), eyes=C(250, 246, 240), lash=C(26, 18, 18), antenna=C(88, 76, 77), neck=C(44, 32, 30), ruff=C(214, 193, 156), suit=C(73, 112, 112), cuff=C(140, 158, 146),
            patch=C(111, 90, 74), root=C(70, 46, 34), belt=C(70, 58, 50), steel=C(120, 114, 112), button=C(80, 122, 122), pouch=C(74, 58, 48), chitin=C(222, 170, 70), joint=C(70, 58, 58), glove=C(66, 61, 57), claw=C(58, 50, 50),
            boot=C(56, 54, 52), iron=C(112, 102, 98), spar=C(84, 54, 40), mandible=C(86, 78, 76), wing=C(170, 180, 186), amber=C(176, 122, 58), venom=C(206, 196, 28), rivet=C(140, 134, 130), stave=C(150, 98, 44), brass=C(178, 138, 58),
            sting=C(110, 102, 102), stalk=C(70, 62, 60), dial=C(236, 230, 214), hose=C(96, 88, 86), mask=C(84, 72, 64), dark=C(26, 20, 18), strap=C(92, 70, 56), lens=C(90, 70, 50), green=C(110, 128, 112),
            gunsteel=C(96, 98, 98), rubber=C(52, 52, 52), gunbrass=C(170, 120, 60), gunhose=C(74, 68, 64), lamp=C(236, 224, 40))
LIGHTS = ('glow_none', (0, 0, 0), 0.0, 0.0), ('glow_none2', (0, 0, 0), 0.0, 0.0)          # (she has no beams: the kit asks for the two)
RICH = dict(suit=1.22, cuff=1.12, chitin=1.06, patch=1.15, belt=1.18, pouch=1.18, strap=1.18, mask=1.15, brass=1.18, stave=1.18, amber=1.18, venom=1.12, green=1.15)          # how much more colour than painted
SHARE = dict(head=1.75, labrum=1.7, maw=.3, eyes=2.8, lash=1.0, antenna=1.0, neck=.5, ruff=.95, suit=.92, cuff=.95, patch=2.0, root=.4, belt=1.2, steel=1.2, button=1.2, pouch=1.2, chitin=1.15, joint=.8, glove=1.0, claw=1.0, boot=.95,
             iron=1.1, spar=.7, mandible=1.7, wing=1.0, amber=.9, venom=1.1, rivet=.5, stave=.8, brass=1.0, sting=.9, stalk=.4, dial=2.4, hose=.7, mask=1.2, dark=.5, strap=.9, lens=1.0, green=1.1, gunsteel=.9, rubber=.8, gunbrass=.8,
             gunhose=.6, lamp=1.4)
EDGED = ('steel', 'iron', 'belt', 'pouch', 'strap', 'stave', 'brass', 'green', 'gunsteel')
SPLIT = dict(head=lambda c: ((c[:, 1] < -.008) & (c[:, 2] > .895)) * np.digitize(-outline(np.abs(c[:, 0]), c[:, 2], skull.SOCKET), [-.0012, .0036]))          # over a brow ridge, under it, and the lid: they fold over each other
PACK = 'CONVEX'
EDGE_STEP = .0005
ANGLE = 50
LIFTS_OFF = ('dark',)
F = lambda p, v: np.full(len(p), float(v))
left = lambda p: p * np.where(p[:, :1] < 0, MIRROR, 1.0)
line = lambda d, w: smooth(w, w * .35, np.abs(d))                       # a drawn line: 1 on it, 0 past w


def ramp(t, stops):
    """Colours from dark to light: a list of them, evenly spread."""
    s = np.array(stops, float)
    x = np.linspace(0, 1, len(s))
    return np.stack([np.interp(t, x, s[:, k]) for k in range(3)], 1) / 255


grain = lambda p, s=1.0, seed=3: fbm(p * 60 * s, seed, 3) - .5
blotch = lambda p, s, seed: smooth(.50, .72, fbm(p * s, seed, 3))

SUIT = (22, 40, 44), (40, 68, 71), (60, 97, 98), (78, 120, 119), (99, 143, 140), (126, 166, 160)
ROLL = (62, 74, 68), (92, 104, 95), (124, 138, 127), (150, 163, 150), (178, 190, 174)
GOLD = (92, 46, 12), (150, 87, 20), (197, 133, 30), (225, 166, 42), (240, 190, 60), (250, 216, 110)
FACE = (100, 48, 12), (158, 90, 20), (206, 141, 32), (230, 173, 44), (241, 195, 64), (250, 219, 114)
IRIS, PUPIL = skull.IRIS_R, skull.PUPIL_R
BLACK = (10, 8, 10), (25, 22, 23), (44, 39, 38), (66, 60, 57), (98, 91, 87)
CLAW = (12, 9, 12), (34, 27, 31), (58, 49, 50), (92, 83, 80), (150, 139, 132)
LEATHER = (26, 18, 15), (46, 35, 29), (68, 54, 45), (92, 75, 64), (126, 106, 91)
RUBBER = (18, 11, 7), (36, 26, 19), (56, 44, 35), (78, 64, 52), (112, 95, 76)
STEEL = (34, 28, 28), (66, 57, 55), (98, 88, 84), (142, 131, 125), (212, 203, 194)
FUR = (84, 60, 40), (134, 106, 74), (184, 156, 114), (216, 193, 150), (238, 222, 188)
BRASS = (40, 25, 11), (78, 53, 26), (120, 88, 46), (166, 131, 80), (226, 200, 142)


@functools.lru_cache(None)
def _fn(name):
    return sculpt.field(name).fn()


def form(name, p, n, a=.0040, b=.012):
    """How far into a crease a place lies (0..1, a fine look and a broad one), and how far out on a ridge."""
    fn = _fn(name)
    p, n = p.astype(np.float32), n.astype(np.float32)
    d0 = fn(p)
    crease = [np.clip(1 - (fn(p + n * e) - d0) / e, 0, 1) for e in (a, b)]
    ridge = [np.clip(1 + (fn(p - n * e) - d0) / e, 0, 1) for e in (a, b)]
    return crease[0], crease[1], ridge[0], ridge[1]


def scratches(p, s=1.0, seed=11, way=2):
    """Thin worn marks, 0..1."""
    k = np.ones(3) * 240 * s
    k[way] = 30 * s
    return smooth(.80, .90, noise(p * k, seed)) * smooth(.45, .65, noise(p * 26 * s, seed + 1))


# =====================================================================================================================
# Her head
# =====================================================================================================================
MARK = [(0, 303), (12, 297), (24.6, 290), (25, 304.2), (34.6, 295.5), (43.5, 289.6), (53, 286), (45, 280), (31, 274), (15, 269.5), (0, 267.5)]          # (half of it, off the front view: a pointed plate and a blade each side; its top is under the goggles there)
MARK = np.array([(h * PX, 1 - (v - CROWN) * PX) for h, v in MARK + [(-h, v) for h, v in MARK[-2:0:-1]]])
MARK_CUT = [(24.6, 290), (32, 281.5), (38, 274)]
NICKS = [((803, 257), (799, 259), (796, 262)), ((772, 292), (780, 289.5), (789, 288)), ((853, 370), (856.5, 372), (858, 371)), ((884, 389), (888, 387.5), (893, 386.5)), ((768, 285), (770, 279), (775, 274))]           # small old marks in her shell (side view)


def _off(x, z, L):
    """Metres from a line drawn on the front view."""
    return np.linalg.norm(along(np.stack([x, 0 * x, z], 1), np.stack([L[:, 0], 0 * L[:, 0], L[:, 1]], 1))[1], axis=1)


def _aside(y, z, L):
    return np.linalg.norm(along(np.stack([0 * y, y, z], 1), L)[1], axis=1)


def head(p, n):
    f, b, r, R = form('head', p, n)
    q = left(p)
    x, y, z = q.T
    on = smooth(-.006, -.028, y)                                                                   # (her face; not the ball behind it)
    t = .54 + .17 * n[:, 2] - .20 * b - .14 * f + .12 * R + .08 * grain(p, .5) - .20 * smooth(.852, .826, z) - .10 * smooth(.02, .085, y)
    t = t + .10 * bump(z - .972, .030) * smooth(.06, 0, x) + .06 * bump(z - .866, .016) * smooth(.045, .075, x) * on                     # light on her crown and cheeks
    c = ramp(t, FACE)
    k = noise(np.stack([p[:, 0] * 90, p[:, 1] * 90, z * 26], 1), 7)
    c = mix(c, C(214, 140, 34), .10 * smooth(.62, .85, k))                                        # brush marks
    # the plate over her mouth: lit down its middle, its edge drawn
    o = outline(p[:, 0], z, skull.NOSE)
    top = smooth(.844, .850, z)
    c = mix(c, C(253, 205, 84), .38 * smooth(0, -.012, o) * smooth(.028, .004, x) * on * smooth(.838, .862, z))
    c = mix(c, C(118, 62, 14), .55 * line(o, .0015) * on * (top + (1 - top) * .5) * (y < -.05))
    # her sockets: deep under the ridge and by her nose, warm out at the temple; then the lit lid between its fold and the lash
    s = outline(x, z, skull.SOCKET)
    fold = np.interp(x, skull.CREASE[:, 0], skull.CREASE[:, 1])
    over = z - fold
    d = sculpt.slit(p)
    eye = smooth(.000, -.016, y)                                                                   # (as `on`, but holding out to the corner of her eye)
    in_ = eye * smooth(.0004, -.0014, s)
    up = smooth(.868, .882, z)
    c = mix(c, C(134, 74, 20), .90 * in_ * up * (1 - .80 * smooth(.070, .086, x)) * (.25 + .75 * on))                 # brown all over, from the ridge down to the lash
    c = mix(c, C(78, 34, 10), .88 * on * smooth(.0012, -.0004, s) * smooth(-.0085, -.0006, s) * smooth(.900, .906, z) * (1 - .75 * smooth(.066, .082, x)))
    lid = in_ * smooth(.0010, -.0010, over) * smooth(0, .001, d) * smooth(-.012, -.004, z - EYE[2])
    mid = smooth(.027, .042, x) * smooth(.080, .062, x)
    c = mix(c, C(226, 162, 50), .88 * lid * mid * bump(d - .0056, .0056))                          # a dull gold sheen along the middle of the lid only
    c = mix(c, C(82, 38, 12), .60 * lid * smooth(-.0050, -.0006, over) + .55 * lid * smooth(.0034, .0008, d))
    c = mix(c, C(66, 26, 8), .85 * eye * line(_off(x, z, skull.CREASE), .0013) * (d > .001))
    c = mix(c, C(118, 60, 16), .60 * on * bump(x - .0225, .0065) * bump(z - .8860, .0190) * (d > 0))              # the shade between her eye and her nose
    below = eye * smooth(.003, -.007, z - EYE[2]) * (d > 0) * smooth(.0070, -.0010, s) * (1 - .55 * smooth(.070, .084, x))
    c = mix(c, C(98, 48, 14), .92 * below * smooth(.0105, .0016, d))                               # the bag: dark at the liner, gone a finger's breadth down
    c = mix(c, C(92, 44, 12), .28 * below * bump(d - .0070, .0026))                                # and the fold it ends in
    c = mix(c, C(28, 11, 8), on * line(d, .0021) * (d > -.004))
    c = mix(c, C(60, 28, 18), on * smooth(-.0004, -.0014, d))                                      # the lids' own thickness
    # the ridge over them: a sharp dark underside, lit along its top
    c = mix(c, C(253, 211, 98), .50 * on * bump(s - .0050, .0042) * smooth(.901, .908, z) * smooth(.090, .076, x))
    # round her pincers' roots, and under the lip
    h = outline(x, z, skull.ARCH)
    c = mix(c, C(34, 13, 8), .95 * on * smooth(.0010, .0001, h) * (y < -.030) * (z > .822))
    c = mix(c, C(48, 19, 8), .85 * on * smooth(.0021, .0006, h) * (y < -.045) * (z > .822))
    c = mix(c, C(130, 68, 16), .45 * on * smooth(.0060, .0015, h) * (y < -.045) * (z > .826))
    c = mix(c, C(54, 20, 8), .85 * smooth(-.45, -.75, n[:, 2]) * (x < .020) * (y < -.055) * (z < .835))
    # where the cheek plate ends
    c = mix(c, C(84, 36, 8), .88 * line(_aside(y, z, skull.SEAM), .0022) * (x > .030) * smooth(.9035, .899, z))
    c = mix(c, C(180, 100, 24), .35 * smooth(.0070, .0015, _aside(y, z, skull.SEAM)) * (x > .030) * smooth(.9035, .895, z))
    m = outline(p[:, 0], z, MARK)
    cut = _off(x, z, flat(MARK_CUT))                                                               # (the blades are pieces of their own)
    e = np.maximum(m, .0002 - cut)
    plate = ramp(.50 + .16 * n[:, 2] + .5 * (fbm(p * 60, 5, 3) - .5) + .22 * smooth(-.0016, -.0030, e) * smooth(-.0060, -.0034, e), ((36, 26, 27), (66, 55, 56), (98, 86, 86), (128, 115, 113), (160, 147, 142)))
    plate = mix(plate, C(46, 28, 25), .85 * smooth(-.0022, -.0010, e))
    c = mix(c, plate, smooth(.0006, -.0005, m) * on)                                               # the dark plates on her forehead
    c = mix(c, C(120, 62, 18), .60 * line(m - .0012, .0016) * on)
    c = mix(c, C(168, 98, 24), .40 * line(_off(x, z, flat([(20.5, 317), (17.6, 323), (18.4, 328), (21.5, 332)])), .0009) * on)            # a small crease by the end of each ridge
    for N in NICKS:
        e = np.array([(0, deep(u), up_(v)) for u, v in N])
        c = mix(c, C(150, 88, 24), .42 * smooth(.0008, .0002, _aside(y, z, e)) * (x > .02))
    s = np.linalg.norm(q - ANTENNA[0], axis=1)
    c = mix(c, C(74, 34, 12), .80 * smooth(.0125, .0085, s))
    c = mix(c, C(122, 62, 16), .50 * smooth(-.30, -.90, n[:, 2]) * smooth(.866, .846, z))
    c = mix(c, C(48, 22, 12), .85 * smooth(-.70, -.95, n[:, 2]) * smooth(.862, .852, z) * smooth(-.030, -.012, y))
    c = mix(c, C(110, 54, 14), .50 * smooth(.832, .818, z))                                       # shade under her jaw
    return c, -.0003 * f + .0007 * smooth(.0004, -.0006, m) * smooth(.0002, .0010, cut) * on, F(p, .50), F(p, 0)


def labrum(p, n):
    x, z = np.abs(p[:, 0]), p[:, 2]
    t = .54 + .16 * n[:, 2] - .24 * smooth(.012, .019, x) + .05 * grain(p, .5) - .28 * smooth(.8130, .8060, z) + .10 * bump(z - .8245, .005) * smooth(.014, .0, x)
    c = ramp(t, FACE)
    c = mix(c, C(60, 22, 8), .70 * smooth(.8302, .8322, z) + .45 * smooth(-.3, -.7, n[:, 2]))
    return c, F(p, 0), F(p, .45), F(p, 0)


def maw(p, n):
    return ramp(.3 + .2 * n[:, 2], ((18, 8, 10), (62, 20, 24))), F(p, 0), F(p, .6), F(p, 0)


def eyes(p, n):
    s = np.where(p[:, :1] < 0, -1.0, 1.0)
    one = np.concatenate([s, np.ones((len(p), 2))], 1)
    d = p - EYE * one
    d /= np.linalg.norm(d, axis=1, keepdims=True)
    g = sculpt.GAZE * one
    a = np.arccos(np.clip((d * g).sum(1), -1, 1)) * EYE_R                                         # metres from the middle of her iris
    rt = A(1, 0, 0) - g * g[:, :1]
    rt /= np.linalg.norm(rt, axis=1, keepdims=True)
    up = np.cross(rt, g)
    up *= np.sign(up[:, 2:])
    u, v = (d * rt).sum(1) * EYE_R, (d * up).sum(1) * EYE_R
    lid = sculpt.slit(p)
    zz = p[:, 2] - EYE[2]
    c = ramp(.90 - .55 * smooth(-.0085, -.0015, lid) * smooth(-.004, .004, zz) - .22 * smooth(-.0060, -.001, lid), ((128, 104, 100), (196, 178, 168), (234, 222, 212), (250, 244, 236)))
    th = np.arctan2(v, u)
    ir = ramp(np.clip(.46 - v / .034 + .24 * (noise(np.stack([th * 11, a * 300, 0 * a], 1), 5) - .5), 0, 1), ((46, 19, 8), (92, 45, 16), (142, 77, 28), (188, 116, 48)))
    ir = mix(ir, C(38, 15, 7), .85 * smooth(.0000, .0085, v))                                       # dark under her lid
    c = mix(c, C(32, 14, 9), smooth(IRIS + .0003, IRIS - .0004, a))
    c = mix(c, ir, smooth(IRIS - .0008, IRIS - .0016, a))
    c = mix(c, C(11, 7, 8), smooth(PUPIL + .0003, PUPIL - .0004, a))
    c = mix(c, C(255, 255, 255), smooth(1.15, .85, np.hypot((u + .0034 - .35 * (v - .0050)) / .0026, (v - .0050) / .0016)))
    c = mix(c, C(34, 20, 20), .55 * smooth(-.0050, -.0004, lid) * smooth(-.002, .006, zz))              # her lash's shadow on the ball
    c = mix(c, C(30, 14, 12), .85 * smooth(-.0012, .0002, lid))
    return c, F(p, 0), F(p, .16), F(p, 0)


def lash(p, n):
    return ramp(.35 + .3 * n[:, 2], ((8, 5, 6), (20, 12, 12), (36, 25, 24))), F(p, 0), F(p, .9), F(p, 0)


def antenna(p, n):
    P = curve(np.array(ANTENNA), 60)
    at = along(left(p), P)[0] / 59
    t = .45 + .24 * n[:, 2] + .25 * grain(p, 1.2) - .2 * n[:, 1]
    c = ramp(t, ((26, 20, 21), (52, 43, 45), (78, 67, 68), (108, 95, 95), (152, 138, 136)))
    c = mix(c, C(48, 24, 14), .5 * smooth(.02, .0, at))
    return c, .0004 * grain(p, 2), F(p, .5), F(p, 0)


def neck(p, n):
    f, b, _, _ = form('neck', p, n)
    return ramp(.42 + .18 * n[:, 2] - .4 * b - .3 * f + .2 * grain(p), ((8, 5, 6), (28, 21, 21), (48, 39, 38), (72, 62, 60))), -.0004 * f, F(p, .7), F(p, 0)


def ruff(p, n):
    f, b, r, R = form('ruff', p, n, .0040, .011)
    a = np.arctan2(p[:, 0], -p[:, 1]) * .1
    st = noise(np.stack([a * 520 + p[:, 2] * 60, p[:, 2] * 70, np.hypot(p[:, 0], p[:, 1]) * 90], 1), 5)
    st2 = noise(np.stack([a * 1100, p[:, 2] * 150, np.hypot(p[:, 0], p[:, 1]) * 200], 1), 9)
    t = .72 - .62 * b - .34 * f + .16 * R + .16 * n[:, 2] + .40 * (st - .5) + .42 * (st2 - .5)
    c = ramp(t, FUR)
    return c, .0009 * (st - .5) + .0008 * (st2 - .5), F(p, .9), F(p, 0)


# =====================================================================================================================
# What she wears
# =====================================================================================================================
def seams(p, n):
    """The overall's drawn lines (0..1), its stitching beside them, and where cloth is doubled (wears pale at its edge)."""
    x, y, z = p.T
    ax = np.abs(x)
    fr = (y < 0) & (z > .44)
    big = np.full(len(p), 9.0)
    dark, st = np.zeros(len(p)), np.zeros(len(p))

    def draw(d, on, w=.0021, sew=None, k=.9):
        nonlocal dark, st
        dark = np.maximum(dark, k * line(d, w) * on)
        if sew:
            s = np.abs(d - sew)
            st = np.maximum(st, smooth(.0011, .0005, s) * on)
    body = fr & (ax < .10)
    pk, fl, lp = (outline(ax, z, np.array(q)) for q in (clothes.POCKET, clothes.FLAP, clothes.LAPEL))
    ch = body & (z > .62)
    over = fl < 0
    draw(np.where(over, big, pk), ch, .0020, -.0030)
    draw(fl, ch, .0022, -.0032)
    draw(lp, ch & (z < .772) & ~((ax < .004) & (z > .70)), .0024, -.0036)
    draw(np.where((pk < -.003) & ~over, np.minimum(np.abs(ax - .0420), np.abs(ax - .0660)), big), ch, .0014, None, .55)
    pl = clothes.PLACKET(p)
    draw(np.where((z < .694) & (z > .568), x - (.0023 - .0092), big), fr, .0022, .0030)
    draw(np.where((z < .690) & (z > .568), x - (.0023 + .0092), big), fr, .0017, -.0030, .8)
    fly = (z < .545) & (z > .455)
    draw(np.where(fly, x - (.0023 - .0090), big), fr, .0020, .0030)
    draw(np.where(fly, x - (.0023 + .0088) + .010 * smooth(.470, .455, z), big), fr, .0015, -.0028, .7)
    draw(np.where((z > .497) & (z < .545), ax - (.0660 + .80 * (.545 - z) ** 1.0 * .75), big), fr & (ax < .1), .0019, .0030)             # hip pockets
    q = left(p)
    s = (q - SHOULDER + A(.014, 0, 0)) @ clothes.SEAM_N
    draw(s, (z > .682) & (ax > .080), .0022, .0032)                                              # where the sleeves are set in
    bk = (y > .03)
    draw(np.where(bk, x, big), (z > .56) & (z < .80), .0017, .0028, .65)                          # down her back
    draw(np.where(bk, z - (.7120 + .30 * ax ** 1.4), big), (ax < .100), .0016, .0028, .45)
    side = clothes.LEG(z)
    leg = (z < .475) & (z > .165)
    draw(np.where(q[:, 0] > side[0], q[:, 1] - side[1] - .004, big), leg, .0018, .0030, .75)       # down the outside of each leg
    draw(np.where(q[:, 0] < side[0], q[:, 1] - side[1] + .002, big), leg, .0018, None, .6)
    tr = (y < .02) & (z < .50) & (z > .25)
    # the cargo pockets, seen from their own side
    R = clothes.CARGO_R
    c = (q - clothes.CARGO_C) @ R
    ins = (np.abs(c[:, 0]) < .034) & (np.abs(c[:, 2]) < .052) & (c[:, 1] > -.006)
    out = np.maximum(np.abs(c[:, 0]) - .0262, np.abs(c[:, 2]) - .0408)
    face = c[:, 1] > .008
    draw(np.where(face, out, big), ins, .0022, -.0032)
    draw(np.where(face, c[:, 2] - .0168, big), ins, .0022, .0030)
    draw(np.where(face & (c[:, 2] < .015), np.abs(c[:, 0]) - .0090, big), ins, .0014, None, .5)
    draw(out - .0034, ins & ~face, .0026, None, .7)
    edge_ = smooth(.0055, .0015, np.abs(np.where(ins & face, out, np.where(ch, np.minimum(np.abs(pk), np.abs(fl)), 9))))
    flat = .30 + .70 * smooth(.15, .55, np.abs(n[:, 1]))                                          # (a pocket's sides are not all line)
    dark = np.where((ch & (np.minimum(np.abs(pk), np.abs(fl)) < .004)), dark * flat, dark)
    return dark, st, edge_, tr


# folds that are only painted: (points on her left, width, how strong)
CREASES = [([(.082, .616), (.068, .600), (.050, .592)], .004, .40), ([(.080, .590), (.064, .580), (.044, .577)], .004, .45), ([(.082, .640), (.074, .622), (.064, .614)], .0035, .30), ([(.095, .700), (.086, .672), (.083, .650)], .005, .4),
           ([(.012, .470), (.030, .488), (.052, .497), (.078, .500)], .005, .6), ([(.014, .458), (.036, .468), (.066, .472), (.092, .466)], .005, .6), ([(.024, .438), (.044, .440), (.070, .430)], .005, .45), ([(.030, .412), (.048, .398), (.062, .372)], .005, .45),
           ([(.056, .322), (.078, .330), (.108, .326), (.126, .334)], .005, .5), ([(.064, .284), (.082, .274), (.104, .272), (.130, .282)], .005, .6), ([(.068, .250), (.090, .240), (.116, .238), (.138, .250)], .005, .6),
           ([(.074, .214), (.096, .206), (.124, .208), (.144, .220)], .005, .65), ([(.076, .192), (.100, .184), (.130, .186), (.150, .194)], .005, .7)]


def suit(p, n):
    f, b, r, R = form('suit', p, n, .0040, .013)
    x, y, z = p.T
    ax = np.abs(x)
    broad = fbm(p * 16, 21, 3) - .5
    t = .60 + .15 * n[:, 2] - .16 * np.abs(n[:, 1]) * (n[:, 1] > 0) - .34 * b - .22 * f + .14 * R + .30 * broad + .07 * grain(p, 1.2)
    t = t - .10 * smooth(.20, .16, z) - .10 * smooth(.02, .06, y) * (z > .56) - .12 * smooth(.62, .555, z) * (z > .55) - .09 * smooth(.50, .54, z) * (z < .56)
    t = t - .16 * smooth(.055, .020, ax) * smooth(.47, .42, z) * (z < .47)                          # the inside of her thighs
    bk = np.where(y < .01, 1, .75)
    for P, w, s in CREASES:                                                                       # brushed folds: dark under, light over
        P = np.array(P, float)
        P = curve(np.concatenate([P[:, :1], 0 * P[:, :1], P[:, 1:]], 1), 14)
        at, o, d = along(np.stack([ax + .004 * np.sin(z * 70 + np.sign(x)), 0 * z, z], 1), P)
        fade = np.sin(np.pi * np.clip(at / 13, .02, .98)) ** .7
        t = t - s * fade * bk * (.34 * bump(o[:, 2] + .0010, w) - .22 * bump(o[:, 2] - w * 1.5, w))
    c = ramp(t, SUIT)
    grime = blotch(p, 24, 31)
    c = mix(c, C(46, 58, 54), .28 * grime * (.4 + .6 * smooth(.30, .17, z)))
    c = mix(c, C(136, 164, 154), .28 * scratches(p, .7) + .20 * smooth(.62, .80, fbm(p * 44, 17, 2)) * smooth(.2, .8, R))
    dark, st, e, _ = seams(p, n)
    c = mix(c, C(118, 160, 154), .32 * e)
    ln = np.sum(p * A(1, 1, 1) * 420, 1)
    c = mix(c, C(132, 170, 162), .38 * st * (np.sin(ln) > -.2))
    c = mix(c, C(14, 30, 35), .88 * dark)
    a, R0 = np.arctan2(ax, .008 - y), np.array(sculpt.RUFF)                                        # within the fur there is only the dark of her neck
    A0 = np.arctan2(R0[:, 0], .008 - R0[:, 1])
    in_ = smooth(.002, -.004, np.hypot(x, y - .008) - np.interp(a, A0, np.hypot(R0[:, 0], R0[:, 1] - .008))) * smooth(-.018, -.008, z - np.interp(a, A0, R0[:, 2]))
    c = mix(c, ramp(.36 + .18 * n[:, 2] - .3 * b, ((8, 5, 6), (28, 21, 21), (48, 39, 38), (72, 62, 60))), in_)
    return c, -.0009 * dark - .0003 * f + .0002 * grain(p, 3), F(p, .80), F(p, 0)


def cuff(p, n):
    q, m = left(p), n * np.where(p[:, :1] < 0, MIRROR, 1.0)
    f, b, r, R = form('cuff', q, m)
    R_ = frame(clothes.CUFF_A)
    o = (q - clothes.CUFF_C) @ R_
    h, a = o[:, 2], np.arctan2(o[:, 1], o[:, 0])
    t = .62 + .16 * n[:, 2] - .30 * b - .25 * f + .15 * R + .40 * (fbm(p * 30, 4, 3) - .5) + .10 * grain(p, 1.5)
    c = ramp(t, ROLL)
    c = mix(c, C(88, 74, 58), .40 * blotch(p, 30, 14))
    lip = h - (.0060 + .0035 * np.sin(a * 2 + .6))
    outer = np.hypot(o[:, 0], o[:, 1]) > .034
    c = mix(c, C(36, 48, 46), .75 * line(lip, .0022) * outer)
    c = mix(c, C(182, 196, 180), .35 * line(lip - .0034, .0016) * outer + .35 * line(np.abs(h) - .0150, .0014) * outer * (np.sin(a * 90) > 0))
    inside = smooth(.036, .031, np.hypot(o[:, 0], o[:, 1])) * smooth(-.006, .004, h)
    c = mix(c, C(28, 34, 34), .8 * inside)
    return c, -.0008 * line(lip, .002) + .0002 * grain(p, 3), F(p, .85), F(p, 0)


def patch(p, n):
    L = p[:, 0] > 0
    q = left(p) - clothes.PATCH_C
    U = unit(np.cross(A(0, 0, 1), clothes.PATCH_N))
    u, v = q @ U, q @ np.cross(clothes.PATCH_N, U)
    a = np.arctan2(v, u)
    e = np.where(L, clothes.PATCH_R * (1 + .035 * np.cos(8 * a)) - np.hypot(u, v), np.minimum(.0235 - np.abs(u), .0250 - np.abs(v)))
    w = fbm(p * 70, 8, 3)
    t = .60 + .55 * (w - .5) + .12 * n[:, 2] + .16 * smooth(.006, .018, e)
    c = ramp(t, ((46, 34, 27), (80, 63, 51), (112, 92, 76), (140, 120, 102), (170, 152, 132)))
    c = mix(c, C(58, 42, 33), .75 * smooth(.0046, .0036, e))                                      # its frayed border
    c = mix(c, C(26, 18, 15), .8 * line(e - .0046, .0011))
    along_ = np.where(L, a * clothes.PATCH_R, u + v)
    c = mix(c, C(176, 152, 122), .85 * smooth(.0010, .0005, np.abs(((along_ + .0032) % .0064) - .0032)) * (e > .0014) * (e < .0066))      # and the stitches over it
    return c, .0005 * w - .0006 * line(e - .0046, .0012), F(p, .75), F(p, 0)


def root(p, n):
    return ramp(.4 + .2 * n[:, 2] + .4 * grain(p), ((30, 18, 14), (66, 42, 31), (104, 70, 50), (150, 108, 76))), F(p, 0), F(p, .5), F(p, 0)


def leather(p, n, e, stops, k=1.0):
    w = fbm(p * 55, 6, 3)
    t = .44 + .16 * n[:, 2] + .55 * (w - .5) + .26 * smooth(.0030, .0004, e) * smooth(.40, .60, w) + .10 * smooth(.006, .001, e)
    c = ramp(t, stops)
    c = mix(c, C(16, 10, 9), .30 * line(e - .0042, .0012) * k)
    return mix(c, C(150, 126, 104), .22 * scratches(p, .8)), .0004 * (w - .5), F(p, .62), F(p, 0)


belt = lambda p, n, e: leather(p, n, e, LEATHER)
pouch = lambda p, n, e: leather(p, n, e, ((26, 17, 13), (50, 37, 29), (74, 58, 48), (100, 82, 69), (136, 115, 98)))
strap = lambda p, n, e: leather(p, n, e, ((34, 16, 8), (64, 42, 28), (94, 68, 50), (118, 91, 72), (150, 122, 98)))


def metal(p, n, e, stops, chips=1.0, m=.55, rough=.46):
    """Old metal: worn bright at its edges, darker in its hollows, scratched."""
    w, s = fbm(p * 46, 5, 3), scratches(p, .8)
    t = .42 + .17 * n[:, 2] + .60 * (w - .5) + .42 * chips * smooth(.0028, .0003, e) + .25 * s
    c = ramp(t, stops)
    c = mix(c, C(92, 54, 32), .28 * smooth(.56, .74, fbm(p * 30, 13, 3)))
    return c, .0003 * (w - .5) - .0003 * s, F(p, rough), F(p, m)


steel = lambda p, n, e: metal(p, n, e, STEEL)


def brass(p, n, e):
    c, h, r, m = metal(p, n, e, BRASS, .9, .5, .42)
    can = np.linalg.norm(p - mask_.CAN_C, axis=1) < .046                                          # the filter: blackened
    k = metal(p, n, e, ((20, 14, 9), (48, 37, 26), (82, 67, 50), (116, 97, 74), (176, 154, 122)), .9, .5, .46)[0]
    return np.where(can[:, None], k, c), h, r, m



def iron(p, n, e):
    c, h, r, m = metal(p, n, e, ((36, 28, 27), (68, 57, 54), (102, 91, 87), (142, 130, 124), (206, 196, 187)), 1.0, .5, .5)
    k = np.abs(noise(p * A(70, 70, 40), 23) - .5)                                                 # cracks
    on = np.linalg.norm(left(p) - (WRIST - FORE * .018), axis=1) < .058
    k = smooth(.018, .006, k) * smooth(.52, .62, noise(p * 40, 24)) * on
    return mix(c, C(24, 16, 15), .85 * k), h - .0008 * k, r, m


def button(p, n):
    q = np.minimum(np.linalg.norm(left(p) - clothes.front(clothes.body, .0545, .6900)[0] - A(0, -.0072, 0), axis=1), 9)
    return ramp(.62 + .3 * n[:, 2] - .3 * smooth(.0026, .0010, q), SUIT), F(p, 0), F(p, .5), F(p, 0)


def rivet(p, n):
    return ramp(.55 + .4 * n[:, 2] + .4 * grain(p), STEEL), F(p, 0), F(p, .42), F(p, .55)


def boot(p, n):
    q, m = left(p), n * np.where(p[:, :1] < 0, MIRROR, 1.0)
    f, b, r, R = form('boot', q, m, .0040, .013)
    z = q[:, 2]
    w = fbm(p * 26, 3, 3)
    t = .44 + .20 * n[:, 2] - .30 * b - .22 * f + .20 * R + .40 * (w - .5) + .10 * smooth(.3, .9, -n[:, 1])
    c = ramp(t, ((2, 2, 3), (4, 4, 5), (7, 7, 8), (14, 14, 16), (38, 38, 42)))
    across = np.cross(A(0, 0, 1), TOE_WAY)
    d = q - A(.1430, -.0110, 0)
    cap = d @ TOE_WAY - 5 * (d @ across) ** 2
    up = z > .021
    c = mix(c, C(10, 9, 11), .85 * line(cap, .0020) * up)
    # brushed shine, as on the sheet: a band over the toe, broken streaks down the shaft and on the instep
    dab = smooth(.38, .62, fbm(p * A(70, 70, 24), 7, 3))
    c = mix(c, C(92, 93, 100), .45 * bump(cap - .024, .013) * smooth(.25, .85, n[:, 2]) * (.55 + .45 * dab))
    c = mix(c, C(50, 50, 56), .38 * smooth(.70, .95, m @ unit(A(-.35, -1, .10))) * smooth(.085, .105, z) * smooth(.150, .138, z) * dab)
    c = mix(c, C(56, 56, 62), .34 * bump(cap + .014, .009) * smooth(.45, .85, n[:, 2]) * dab)
    c = mix(c, C(26, 26, 28), .45 * smooth(.1520, .1535, z))                                       # its rolled top
    c = mix(c, C(10, 9, 11), .8 * line(z - .1512, .0014) + .6 * line(q[:, 0] - .1130, .0012) * (q[:, 1] > .06) * (z > .03))
    c = mix(c, C(84, 84, 88), .22 * scratches(p, .7, 11, 0) * up)
    sole = smooth(.0212, .0196, z)
    c = mix(c, ramp(.40 + .5 * (w - .5) + .25 * R - .4 * f + .15 * n[:, 2], ((3, 3, 3), (7, 7, 7), (14, 13, 13), (32, 31, 30))), sole)
    c = mix(c, C(10, 8, 9), .85 * line(z - .0206, .0013))
    c = mix(c, C(70, 62, 52), .10 * blotch(p, 34, 40) * smooth(.050, .006, z))                       # dried mud
    return c, -.0004 * f + .0002 * (w - .5), F(p, .40), F(p, 0)


# =====================================================================================================================
# Her shell
# =====================================================================================================================
LIMBS = ('fore', 'upper', 'upper2', 'fore2', 'hand2')


def chitin(p, n):
    q, m = left(p), n * np.where(p[:, :1] < 0, MIRROR, 1.0)
    L = p[:, 0] > 0
    both = lambda k: ((L, 'fore_long'), (~L, 'fore')) if k == 'fore' else ((L | ~L, k),)               # her forearms differ
    d = np.empty((len(LIMBS), len(p)))
    for i, k in enumerate(LIMBS):
        for on, name in both(k):
            if on.any():
                d[i, on] = np.abs(_fn(name)(q[on].astype(np.float32)))
    best = np.where(d.min(0) < .0016, d.argmin(0), -1)
    f, b, r, R = (np.zeros(len(p)) for _ in range(4))
    for i, k in enumerate(LIMBS):
        for on, name in both(k):
            on = np.nonzero((best == i) & on)[0]
            if len(on):
                f[on], b[on], r[on], R[on] = form(name, q[on], m[on], .0035, .010)
    # streaks run along each limb
    big = np.linalg.norm(q - (ELBOW + WRIST) / 2, axis=1) < .13
    way = np.where(big[:, None], FORE, FORE2)
    s = (q * way).sum(1)
    side = q - s[:, None] * way
    st = noise(np.concatenate([side[:, :1] * 210, side[:, 1:2] * 210, s[:, None] * 22], 1), 6)
    t = .60 + .17 * n[:, 2] - .36 * b - .30 * f + .16 * R + .10 * r + .16 * (st - .5) + .20 * (fbm(p * 24, 2, 3) - .5) + .08 * smooth(.2, .9, -n[:, 1])
    c = ramp(t, GOLD)
    c = mix(c, C(104, 58, 22), .34 * smooth(.78, .92, st))
    c = mix(c, C(255, 232, 156), .14 * smooth(.20, .08, st) * smooth(0, .6, n[:, 2] - n[:, 1]))
    # rims go dark where a shell ends
    at = (q - ELBOW) @ FORE
    rim = np.zeros(len(p))
    for i, k in enumerate(LIMBS):
        if k in ('upper', 'upper2'):
            e = np.linalg.norm(q - (ELBOW if k == 'upper' else ELBOW2), axis=1) - (.0190 if k == 'upper' else .0150)
            rim = np.where(best == i, smooth(.0060, .0, e), rim)
    for k0, J in ((0, ELBOW), (3, ELBOW2)):
        rim = np.where(best == k0, smooth(.0050, .0005, np.linalg.norm(q - J, axis=1) - (.0205 if k0 == 0 else .0140)), rim)
    tips = np.where(best == 0, smooth(.012, -.020, at), 0)
    c = mix(c, C(92, 50, 22), .70 * rim)
    c = mix(c, C(126, 74, 30), .45 * tips)
    # finger joints, and the mask's tubes: darker at both flared ends
    k = np.zeros(len(p))
    lines = [finger(x) for x in FINGERS] + [THUMB] + list(CLAWS2.values()) + [THUMB2]
    hard = np.nonzero(best < 0)[0]
    if len(hard):
        u = [along(q[hard], np.array(P)) for P in lines]
        w = np.argmin([x[2] for x in u], 0)
        a = np.stack([x[0] for x in u])[w, np.arange(len(hard))]
        fr = np.abs(a - np.round(a))
        k[hard] = smooth(.13, .02, fr) * (np.stack([x[2] for x in u]).min(0) < .024)
        c[hard] = mix(c[hard], C(98, 54, 24), .62 * k[hard])
    return c, .0003 * (st - .5) - .0004 * rim, F(p, .36), F(p, 0)


def joint(p, n):
    q = left(p)
    w = fbm(p * 90, 3, 3)
    return ramp(.42 + .22 * n[:, 2] + .5 * (w - .5) + .14 * smooth(.2, 1, -n[:, 1]), ((24, 18, 19), (48, 39, 40), (72, 60, 60), (104, 90, 88), (146, 131, 126))), .0005 * (w - .5), F(p, .55), F(p, 0)


def glove(p, n):
    q, m = left(p), n * np.where(p[:, :1] < 0, MIRROR, 1.0)
    L = p[:, 0] > 0
    f, b, r, R = (np.zeros(len(p)) for _ in range(4))
    for on, k in ((L, 'glove_long'), (~L, 'glove')):
        if on.any():
            f[on], b[on], r[on], R[on] = form(k, q[on], m[on], .0035, .010)
    w = fbm(p * 42, 5, 3)
    t = .42 + .17 * n[:, 2] - .32 * b - .28 * f + .22 * R + .45 * (w - .5) + .10 * smooth(.2, .9, -n[:, 1])
    c = ramp(t, BLACK)
    c = mix(c, C(128, 118, 108), .30 * scratches(p, .9) + .20 * smooth(.6, .9, r) * smooth(.45, .6, w))
    ends = np.full(len(p), 9.0)
    for x in FINGERS:
        k = finger(x)
        d = unit(k[1] - k[0])
        ends = np.minimum(ends, np.where(np.linalg.norm(q - k[0], axis=1) < .028, np.abs((q - k[0]) @ d - .0060), 9))
    c = mix(c, C(16, 12, 12), .75 * line(ends - .0030, .0014))
    return c, .0004 * (w - .5) - .0004 * f, F(p, .60), F(p, 0)


def horn(stops):
    def fn(p, n):
        q = left(p)
        st = noise(p * A(150, 150, 60), 6)
        t = .36 + .28 * n[:, 2] + .24 * smooth(.2, .9, -n[:, 1]) + .30 * (st - .5) + .25 * grain(p)
        return ramp(t, stops), .0002 * (st - .5), F(p, .34), F(p, 0)
    return fn


claw = horn(CLAW)


RIDGE = np.array([at_px(r_, v, f_) for v, _, _, r_, _, f_ in FANG])


def mandible(p, n):
    """Her pincers: slate, a worn bright ridge down the front, the outer face darker, old scratches crossing at the bend."""
    q = left(p)
    m = n * np.where(p[:, :1] < 0, MIRROR, 1.0)
    z = q[:, 2]
    rx = np.interp(-z, -RIDGE[:, 2], RIDGE[:, 0])
    t = .50 + .16 * n[:, 2] + .10 * smooth(.2, .9, -n[:, 1]) - .24 * smooth(-.0005, .0020, q[:, 0] - rx) + .22 * (noise(p * A(150, 150, 60), 6) - .5)
    c = ramp(t, ((22, 17, 19), (48, 41, 43), (80, 71, 73), (110, 100, 102), (152, 142, 142)))
    front_ = smooth(.15, .45, -m[:, 1])
    c = mix(c, C(172, 164, 166), .62 * line(q[:, 0] - rx, .0013) * front_ * (.55 + .45 * smooth(.40, .60, noise(p * 120, 8))))
    c = mix(c, C(134, 130, 140), .35 * smooth(.55, .85, m[:, 0]) * smooth(.806, .816, z) * smooth(.838, .830, z))              # cool light down its outer edge
    x0, z0 = 42 * PX, 1 - (413 - CROWN) * PX
    for (ax, az), (bx, bz) in (((-.0030, .0034), (.0012, -.0040)), ((-.0040, -.0022), (.0036, .0020)), ((-.0052, .0008), (-.0036, .0052)), ((.0010, -.0012), (.0050, -.0062))):
        c = mix(c, C(186, 178, 178), .60 * line(_off(q[:, 0], z, np.array([(x0 + ax, z0 + az), (x0 + bx, z0 + bz)])), .0005) * front_)
    c = mix(c, C(18, 11, 12), .60 * smooth(.8400, .8450, z) + .30 * smooth(.797, .790, z))
    return c, .0002 * (noise(p * A(150, 150, 60), 6) - .5), F(p, .46), F(p, 0)


# =====================================================================================================================
# Wings, seen through
# =====================================================================================================================
# veins: (along 0..1, across: 1 the front edge, -1 the back one), and how thick (metres)
VEINS = [([(0, .1), (.15, .30), (.35, .42), (.55, .44), (.74, .40), (.93, .20)], .0016), ([(0, -.1), (.14, -.10), (.32, -.16), (.50, -.22), (.68, -.30), (.84, -.62)], .0015), ([(0, -.3), (.12, -.42), (.26, -.62), (.40, -.98)], .0013),
         ([(.32, -.16), (.40, -.52), (.55, -.98)], .0011), ([(.50, -.22), (.60, -.60), (.72, -.96)], .0011), ([(.35, .42), (.38, .12), (.32, -.16)], .0011), ([(.55, .44), (.57, .10), (.50, -.22)], .0011), ([(.74, .40), (.74, .05), (.68, -.30)], .0011),
         ([(.74, .05), (.86, -.05), (.97, -.12)], .0010), ([(.44, .95), (.46, .70), (.45, .43)], .0010), ([(.64, .94), (.67, .70), (.65, .42)], .0010), ([(.82, .92), (.84, .60), (.83, .32)], .0009), ([(.14, -.10), (.20, .12), (.22, .36)], .0010), ([(.26, -.62), (.33, -.45), (.40, -.52)], .0009)]


def _wing(p):
    """Along (0..1), across (-1..1), metres from the edge, metres from the nearest vein (less its own thickness)."""
    q = left(p)
    out = [np.zeros(len(p)) for _ in range(4)]
    up = np.linalg.norm(np.cross(q - WINGS['wing_up'][0], sculpt.wing_frame('wing_up')[0]), axis=1) < np.linalg.norm(np.cross(q - WINGS['wing_lo'][0], sculpt.wing_frame('wing_lo')[0]), axis=1)
    for n, on in (('wing_up', up), ('wing_lo', ~up)):
        if not on.any():
            continue
        s, w = sculpt.wing_at(q[on], n)
        L = sculpt.wing_frame(n)[3]
        a, b = sculpt.edge(sculpt.LEAD[n], s), sculpt.edge(sculpt.TRAIL[n], s)
        t = np.linspace(0, 1, 80)
        rim = np.concatenate([np.stack([t * L, 0 * t, sculpt.edge(sculpt.LEAD[n], t)], 1), np.stack([t[::-1] * L, 0 * t, sculpt.edge(sculpt.TRAIL[n], t[::-1])], 1)])
        Q = np.stack([s * L, 0 * s, w], 1)
        e = along(Q, rim)[2]
        v = np.full(on.sum(), 9.0)
        for P, r in VEINS:
            P = curve(np.array([(x, 0, y) for x, y in P], float), 14)
            u, l = sculpt.edge(sculpt.LEAD[n], P[:, 0]), sculpt.edge(sculpt.TRAIL[n], P[:, 0])
            W = np.where(P[:, 2] > 0, P[:, 2] * u, -P[:, 2] * l)
            v = np.minimum(v, along(Q, np.stack([P[:, 0] * L, 0 * u, W], 1))[2] - r * (.72 if n == 'wing_up' else .60))
        for o, x in zip(out, (s, np.where(w > 0, w / np.maximum(a, 1e-6), w / np.maximum(-b, 1e-6)), e, v)):
            o[on] = x
    return out


def wing(p, n):
    s, w, e, v = _wing(p)
    k = fbm(p * 34, 4, 3)
    c = ramp(.50 + .9 * (k - .5) + .20 * smooth(.3, 1, s), ((158, 158, 154), (188, 193, 192), (212, 220, 222), (234, 241, 246)))
    c = mix(c, C(150, 128, 104), .45 * smooth(.35, .0, s))
    c = mix(c, C(136, 118, 100), .45 * smooth(.0040, .0, v))
    c = mix(c, C(66, 44, 34), smooth(.0006, -.0004, v))
    c = mix(c, C(186, 214, 246), .95 * smooth(.0034, .0012, e) * smooth(.05, .2, s))
    glow = C(96, 128, 176)[None] * (.55 * smooth(.0046, .0008, e) * smooth(.05, .2, s))[:, None]
    return c, F(p, 0), F(p, .25), F(p, 0), glow


def wing_alpha(p):
    s, w, e, v = _wing(p)
    a = .66 + .12 * (fbm(p * 34, 4, 3) - .5) + .20 * smooth(.30, 0, s)
    a = a + (.94 - a) * np.maximum(smooth(.0008, -.0004, v), .75 * smooth(.0034, .0010, e))
    return a


def spar(p, n):
    return ramp(.44 + .3 * n[:, 2] + .5 * grain(p), ((34, 20, 14), (66, 42, 31), (100, 68, 50), (146, 106, 80))), F(p, 0), F(p, .45), F(p, 0)


# =====================================================================================================================
# The barrel
# =====================================================================================================================
def _tank(p):
    """How far along the barrel, round it (radians), off its axis."""
    q = (p - TANK0) @ barrel.R
    return q[:, 2], np.arctan2(q[:, 1], q[:, 0]), np.hypot(q[:, 0], q[:, 1])


def amber(p, n):
    s, a, _ = _tank(p)
    t = .50 + .22 * n[:, 2] + .34 * (fbm(p * 22, 9, 3) - .5) + .12 * grain(p, .8) + .12 * smooth(.2, .9, n[:, 1])
    c = ramp(t, ((36, 20, 8), (70, 44, 18), (108, 74, 32), (148, 106, 50), (212, 172, 100)))
    c = mix(c, C(236, 206, 146), .45 * bump(np.sin(a * 2 + 1.0) - 1, .10) * smooth(.45, .65, fbm(np.stack([np.cos(a), np.sin(a), s * 12], 1) * 3, 4, 2)))      # a long shine
    rib = np.abs(((a - .66) / (np.pi / 3)) % 1 - .5) * np.pi / 3 * barrel.rad(s)                  # a few seams
    c = mix(c, C(52, 30, 14), .5 * line(rib, .0014))
    ends = np.minimum(np.abs(s - .069), np.abs(s - .258))
    c = mix(c, C(40, 22, 10), .60 * smooth(.012, .0, ends))
    return c, -.0006 * line(rib, .0014) + .0002 * grain(p), F(p, .36), F(p, .25)


def venom(p, n):
    s, a, _ = _tank(p)
    z = p[:, 2]
    lv = z - barrel.LEVEL - .0012 * np.sin(p[:, 0] * 90)
    shine = smooth(.60, .78, noise(np.stack([np.cos(a) * 5, np.sin(a) * 5, s * 9], 1), 12))
    dry = ramp(.44 + .55 * (fbm(p * 26, 15, 3) - .5) + .18 * n[:, 2] + .30 * shine, ((44, 28, 10), (84, 58, 22), (128, 94, 38), (186, 148, 76), (246, 226, 168)))
    body = fbm(p * 20, 25, 3) - .5
    wet = ramp(.56 + .9 * body - .28 * smooth(.02, .16, -lv) + .22 * shine + .16 * smooth(.2, 1, n[:, 1]), ((82, 76, 8), (142, 134, 12), (198, 188, 22), (234, 224, 52), (252, 248, 140)))
    k = 95.0                                                                                        # bubbles
    g = p * k
    cell = np.floor(g)
    h = lambda i: np.modf(np.abs(np.sin(cell @ A(127.1, 311.7, 74.7) + i * 19.19)) * 43758.5)[0]
    o = np.linalg.norm(g - cell - np.stack([.3 + .4 * h(i) for i in range(3)], 1), axis=1)
    rr = .10 + .16 * h(5)
    bub = (h(7) > .72) * (lv < -.004)
    wet = mix(wet, C(255, 250, 178), .8 * bub * line(o - rr, .05))
    w = smooth(.0010, -.0010, lv)
    c = mix(dry, wet, w)
    c = mix(c, C(255, 251, 190), .9 * line(lv + .0012, .0018))
    c = mix(c, C(76, 68, 12), .6 * line(lv - .0030, .0022))
    e = np.min([np.abs(s - x) for x in barrel.BANDS], 0) - barrel.BAND_H
    c = mix(c, C(38, 32, 10), .55 * smooth(.0070, .0, e))
    lum = c * (w * (.62 + .5 * body) * smooth(-.002, .010, e))[:, None]
    return c, F(p, 0), F(p, .12), F(p, 0), lum


stave = lambda p, n, e: metal(p, n, e, ((54, 32, 12), (100, 64, 26), (146, 98, 44), (184, 134, 70), (226, 186, 116)), .8, .2, .45)


def sting(p, n):
    s = (p - TANK1) @ BARREL
    return ramp(.42 + .3 * n[:, 2] + .3 * smooth(.1, .9, n[:, 1]) + .4 * grain(p) + .15 * smooth(.02, .1, s), ((26, 22, 24), (56, 50, 51), (92, 85, 84), (138, 129, 125), (206, 198, 190))), F(p, 0), F(p, .30), F(p, .6)


def stalk(p, n):
    return ramp(.36 + .24 * n[:, 2] + .4 * grain(p), BLACK), F(p, 0), F(p, .6), F(p, 0)


def dial(p, n):
    q = (p - barrel.GAUGE_C) @ frame(barrel.GAUGE_N)
    r, a = np.hypot(q[:, 0], q[:, 1]), np.arctan2(q[:, 2] * 0 + (p[:, 2] - barrel.GAUGE_C[2]), -(p[:, 0]))       # seen from behind her, 0 to the right
    c = ramp(.62 + .7 * (fbm(p * 60, 4, 3) - .5) - .35 * smooth(.018, .026, r), ((112, 92, 66), (178, 160, 128), (224, 212, 184), (246, 240, 222)))
    deg = np.degrees(a)
    arc = (deg > -45) | (deg < -135)
    tick = np.abs(((deg + 7.5) % 15) - 7.5) * np.pi / 180 * r
    long = np.abs(((deg + 22.5) % 45) - 22.5) < 4
    ink = C(44, 30, 24)
    c = mix(c, ink, .85 * arc * smooth(.0008, .0003, tick) * (r > np.where(long, .0150, .0178)) * (r < .0205))
    c = mix(c, ink, .7 * line(r - .0212, .0008) * arc)
    c = mix(c, C(178, 44, 28), .85 * (deg > -45) * (deg < 15) * smooth(.0012, .0006, np.abs(r - .0128)))                    # the red end
    na = np.radians(28.0)                                                                             # its needle: nearly full
    x, y = -(p[:, 0]), p[:, 2] - barrel.GAUGE_C[2]
    u, v = x * np.cos(na) + y * np.sin(na), -x * np.sin(na) + y * np.cos(na)
    c = mix(c, C(150, 34, 22), smooth(.0004, -.0002, np.abs(v) - np.interp(u, [-.006, 0, .0180], [.0018, .0015, .0002])) * (u > -.006) * (u < .0180))
    c = mix(c, C(40, 26, 20), smooth(.0034, .0026, r))
    return c, F(p, 0), F(p, .25), F(p, 0)


def tube(stops):
    def fn(p, n):
        w = fbm(p * 60, 3, 3)
        return ramp(.42 + .26 * n[:, 2] + .5 * (w - .5) + .12 * smooth(.2, .9, np.abs(n[:, 1])), stops), F(p, 0), F(p, .55), F(p, 0)
    return fn


hose = tube(((22, 17, 17), (48, 40, 39), (78, 69, 66), (112, 101, 96), (158, 145, 137)))

# =====================================================================================================================
# The mask
# =====================================================================================================================


def mask(p, n):
    f, b, r, R = form('mask', p, n, .0035, .010)
    q = left(p)
    x, y, z = q.T
    w = fbm(p * 48, 5, 3)
    t = .47 + .16 * n[:, 2] - .34 * b - .28 * f + .20 * R + .14 * r + .50 * (w - .5) + .10 * smooth(.2, .9, -n[:, 1])
    c = ramp(t, RUBBER)
    c = mix(c, C(146, 126, 102), .32 * scratches(p, .8) + .20 * smooth(.55, .85, r) * smooth(.45, .62, w))
    c = mix(c, C(20, 11, 8), .80 * line(x, .0016) * (z > .880) * (y < -.03))
    d = np.linalg.norm(np.cross(q - mask_.LENS_C, mask_.LENS_N), axis=1)
    c = mix(c, C(20, 11, 8), .65 * smooth(.0460, .0375, d) * (y < -.04) * (z > .84))
    e = mask_.rear(z) - y
    c = mix(c, C(20, 11, 8), .7 * line(e - .0085, .0018))
    c = mix(c, C(128, 108, 88), .35 * line(e - .0030, .0026))
    rib = np.maximum(z - (.8700 - 1.92 * np.maximum(0, x - .004) ** 1.1), np.maximum(.8260 - z, x - .0300 - .20 * np.maximum(0, .87 - z)))
    c = mix(c, C(22, 12, 8), .60 * line(rib, .0018) * (y < -.05))
    c = mix(c, C(16, 9, 8), .85 * smooth(.0046, .0030, mask_.hole(p, 0)))                          # inside the holes for her pincers
    return c, -.0004 * f + .0004 * (w - .5), F(p, .58), F(p, 0)


def dark(p, n):
    return ramp(.3 + .3 * n[:, 2] + .3 * grain(p), ((8, 6, 6), (26, 20, 18), (50, 40, 35))), F(p, 0), F(p, .8), F(p, 0)


def _lens(p):
    q = (left(p) - mask_.LENS_C) @ frame(mask_.LENS_N)
    up = A(0, 0, 1) - mask_.LENS_N * mask_.LENS_N[2]
    side = np.cross(up, mask_.LENS_N)
    d = left(p) - mask_.LENS_C
    s = np.where(p[:, 0] < 0, -1, 1)
    return (d @ unit(side)) * s, d @ unit(up)                                                        # across (her left on both), up


def _shine(p):
    u, v = _lens(p)
    r = np.hypot(u, v)
    a = np.degrees(np.arctan2(v, -u))                                                                # 0 to her right (the sheet's left), 90 up
    crescent = smooth(.0025, .0008, np.abs(r - .0215)) * smooth(18, 34, a) * smooth(108, 88, a)
    small = smooth(.0016, .0006, np.abs(r - .0225)) * smooth(-70, -60, a) * smooth(-20, -32, a)
    return np.clip(.95 * crescent + .55 * small, 0, 1), r


def lens(p, n):
    k, r = _shine(p)
    c = ramp(.55 - .35 * smooth(.010, .028, r) + .5 * (fbm(p * 30, 5, 2) - .5), ((20, 12, 8), (46, 30, 19), (78, 54, 34), (112, 84, 56)))
    return mix(c, C(248, 240, 224), k), F(p, 0), F(p, .10), F(p, 0)


def lens_alpha(p):
    k, r = _shine(p)
    return np.clip(.68 + .20 * smooth(.012, .029, r) + .4 * k, 0, .95)


# =====================================================================================================================
# The gun
# =====================================================================================================================
def _gun(p, n):
    """In the picture: across, down, metres out to its left; and which way it faces there."""
    q, m = gun.to_gun(p), n @ GUN_R
    return q[:, 0] / GUN_S + 372, 250 - q[:, 2] / GUN_S, q[:, 1], m


PAINTED = (44, 48, 44), (76, 84, 77), (102, 116, 103), (124, 138, 124), (168, 180, 164)


def green(p, n, e):
    x, y, s, m = _gun(p, n)
    w, sc = fbm(p * 50, 5, 3), scratches(p, .8, 11, 0)
    c = ramp(.50 + .18 * m[:, 2] + .55 * (w - .5) + .10 * smooth(.006, .001, e), PAINTED)
    chips = smooth(.52, .60, .62 * fbm(p * 130, 8, 2) + .38 * w + .16 * smooth(.0030, .0002, e) - .03)
    c = mix(c, ramp(.55 + .6 * (w - .5) + .2 * m[:, 2], ((40, 38, 38), (86, 84, 82), (146, 143, 138), (196, 192, 184))), .85 * np.maximum(chips, .7 * sc))
    c = mix(c, C(30, 30, 28), .35 * blotch(p, 36, 9))
    # the sleeve's holes: three rows a side, staggered
    on = (x > 700) & (x < 1034) & (np.hypot((y - gun.AXIS_Y) * GUN_S, s) > .0190)
    a = np.arctan2(s, (gun.AXIS_Y - y) * GUN_S)                                                     # round the barrel from its top
    row = np.round(a / (np.pi / 4))
    da = (a - row * np.pi / 4) * 36 
    dx = (x - 720 - 20.5 * (row % 2) + 20.5) % 41 - 20.5
    h = np.hypot(dx, da) - 8.2
    c = mix(c, C(176, 184, 170), .55 * line(h - 1.8, 1.8) * on * (dx + da < 2))
    c = mix(c, C(14, 14, 15), smooth(.9, -.5, h) * on)
    # stencil on the receiver
    tx = on * 0 + ((np.abs(y - 192) < 5) & (x > 566) & (x < 612) & (np.abs(m[:, 1]) > .8) & ((x // 4) % 3 != 0))
    c = mix(c, C(206, 202, 178), .55 * tx * smooth(.42, .55, w))
    ring = on * 0 + (np.abs(np.abs(x - 580) - 31) < 1.2) * (y > 215) * (y < 335)                          # the drum's hoops
    c = mix(c, C(30, 34, 30), .7 * ring)
    return c, -.0006 * smooth(.9, -.5, h) * on - .0003 * chips, F(p, .55 - .12 * 0), .5 * chips


gunsteel = lambda p, n, e: metal(p, n, e, ((24, 24, 25), (50, 50, 51), (80, 81, 81), (122, 124, 121), (188, 190, 184)), 1.0, .6, .42)


def rubber(p, n):
    x, y, s, m = _gun(p, n)
    k = np.sin((x + y) * .55) * np.sin((x - y) * .55) * (x < 500)
    return ramp(.36 + .24 * m[:, 2] + .25 * grain(p) + .12 * k + .1 * np.abs(m[:, 1]), ((14, 14, 15), (36, 36, 37), (60, 60, 61), (96, 96, 95))), .0004 * k, F(p, .75), F(p, 0)


gunbrass = lambda p, n: (ramp(.46 + .3 * n[:, 2] + .6 * grain(p), BRASS), F(p, 0), F(p, .38), F(p, .6))
gunhose = tube(((20, 17, 16), (46, 40, 37), (74, 67, 62), (108, 100, 93), (150, 141, 132)))


def lamp(p, n):
    x, y, s, m = _gun(p, n)
    t = .62 + .8 * (fbm(p * 90, 5, 2) - .5) - .3 * smooth(4, 9, np.abs(x - 628)) - .5 * smooth(122, 112, y)
    c = ramp(t, ((104, 96, 10), (178, 168, 20), (232, 220, 42), (254, 250, 134)))
    return c, F(p, 0), F(p, .2), F(p, 0), c * .85


BRIGHT = dict(eyes=.45, venom=.6, dial=.3, wing=.8, lens=.8, lamp=1.0, ruff=.10, amber=.2, chitin=.12, head=.12)
SEE_THROUGH = dict(wing=wing_alpha, lens=lens_alpha)


def _rich(fn, k):
    """The same paint with more colour in it."""
    def go(*a):
        c, *rest = fn(*a)
        g = c.mean(1, keepdims=True)
        return (np.clip(g + (c - g) * k, 0, 1), *rest)
    return go


PAINT = {k: _rich(globals()[k], RICH[k]) if k in RICH else globals()[k] for k in FLAT}
