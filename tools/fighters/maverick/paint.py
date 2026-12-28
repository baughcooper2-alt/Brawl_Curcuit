"""Maverick's painted surface: for points on a part, their colour (sRGB 0..1), height (metres), roughness and metal.

Colours are read off handoff/maverick/maverick-turnaround.webp."""
import functools

import numpy as np

import outfit
import sculpt
from anatomy import *
from sdf import fbm, noise, smooth
from shapes import along, bump, outline

C = lambda *c: np.array(c, float) / 255
mix = lambda a, b, t: a + (b - a) * np.clip(np.asarray(t, float), 0, 1)[:, None]
FLAT = dict(head=C(238, 230, 232), beak=C(250, 168, 30), pouch=C(246, 146, 20), maw=C(140, 34, 40), tongue=C(236, 110, 100), throat=C(90, 20, 28), eyes=C(250, 246, 240), crest=C(244, 238, 242), chest=C(242, 230, 226),
            shirt=C(78, 48, 38), legs=C(246, 146, 20), hand=C(232, 222, 228), fan=C(232, 222, 228), jacket=C(112, 60, 36), fleece=C(240, 222, 210), badge=C(236, 170, 40), shorts=C(100, 98, 44), belt=C(116, 92, 34),
            steel=C(200, 192, 196), strap=C(58, 40, 36), stick=C(220, 66, 28), goggles=C(104, 60, 40), lens=C(250, 150, 30), tag=C(226, 160, 40), crate=C(70, 54, 50), hose=C(90, 62, 48), roll=C(88, 72, 78), bomb=C(176, 24, 34),
            iron=C(58, 52, 62), fuse=C(226, 150, 40), pack=C(130, 82, 40))
LIGHTS = ('glow_none', (0, 0, 0), 0.0, 0.0), ('glow_beam', (1.0, 0.8, 0.4), 0.5, 1.0)          # (he has no beams: the kit asks for the two)
SHARE = dict(head=1.55, eyes=2.6, beak=1.15, pouch=1.0, tongue=.7, throat=.3, crest=.9, chest=1.1, shirt=.7, legs=.80, hand=1.05, fan=1.0, jacket=1.05, fleece=.85, badge=1.9, shorts=.95, belt=1.2, steel=1.5, strap=.9, stick=1.2,
             goggles=1.15, lens=1.4, tag=1.8, crate=.85, hose=.8, roll=.6, bomb=1.45, iron=.9, fuse=1.1, pack=.8)
EDGED = ('steel', 'strap', 'crate', 'tag', 'iron', 'belt', 'pack', 'goggles', 'roll')
PACK = 'AABB'
ANGLE = 48
SPLIT = dict(hand=lambda c: quill(left(c), [*DIGITS.values(), THUMB])[0])      # each feather unwrapped by itself
LIFTS_OFF = ('goggles', 'lens', 'stick')                              # (goggles come down over his eyes, dynamite comes out of its bands)
F = lambda p, v: np.full(len(p), float(v))
left = lambda p: p * np.where(p[:, :1] < 0, MIRROR, 1.0)
line = lambda d, w: smooth(w, w * .35, np.abs(d))                       # a drawn line: 1 on it, 0 past w


def ramp(t, *stops):
    """Colours along a line: stops are (place, r, g, b)."""
    s = np.array(stops, float)
    return np.stack([np.interp(t, s[:, 0], s[:, k]) for k in (1, 2, 3)], 1) / 255


@functools.lru_cache(None)
def _fn(name):
    return sculpt.field(name).fn()


def form(name, p, n):
    """How far into a crease a place lies (0..1, a fine look and a broad one), and how far out on a ridge."""
    fn = _fn(name)
    p, n = p.astype(np.float32), n.astype(np.float32)
    d0 = fn(p)
    crease = [np.clip(1 - (fn(p + n * e) - d0) / e, 0, 1) for e in (.0045, .013)]
    ridge = [np.clip(1 + (fn(p - n * e) - d0) / e, 0, 1) for e in (.0045, .012)]
    return crease[0], crease[1], ridge[0], ridge[1]


def grain(p, s=1.0, seed=3):
    return fbm(p * 60 * s, seed, 3) - .5


PLUME = (0, 120, 98, 122), (.25, 170, 148, 168), (.5, 212, 194, 200), (.75, 240, 225, 219), (1, 253, 242, 233)
GOLD = (0, 172, 66, 8), (.25, 218, 102, 10), (.5, 246, 146, 14), (.75, 255, 176, 32), (1, 255, 208, 84)
HIDE = (0, 40, 20, 18), (.25, 74, 38, 27), (.5, 114, 62, 38), (.75, 146, 84, 52), (1, 190, 124, 82)
WOOL = (0, 150, 112, 106), (.3, 200, 166, 152), (.6, 236, 212, 196), (1, 252, 236, 221)
OLIVE = (0, 42, 36, 18), (.25, 74, 66, 27), (.5, 112, 101, 38), (.75, 146, 134, 56), (1, 184, 172, 88)
DARK = (0, 26, 16, 16), (.3, 52, 31, 27), (.6, 84, 52, 41), (.85, 120, 80, 60), (1, 156, 112, 84)

# =====================================================================================================================
# The bird
# =====================================================================================================================


def brow(p):
    """Metres off his brows (negative inside), and metres above their middle line."""
    P, R = sculpt.brow_line()
    q = left(p)
    at, o, d = along(q, P)
    return d - np.interp(at, np.arange(len(R)), R), q[:, 2] - np.interp(at, np.arange(len(P)), P[:, 2]), at / (len(P) - 1)


def head(p, n):
    f, b, r, R = form('head', p, n)
    q = left(p)
    x, y, z = q.T
    e = np.where((y < .03) & (z < .83), z - sculpt.EDGE(x), 1)                                   # just above the beak
    t = .72 + .16 * n[:, 2] - .12 * b - .08 * f + .08 * R + .05 * grain(p, .7) - .22 * smooth(.014, .002, np.abs(e))
    t = t + .10 * smooth(.76, .70, z)                                                              # his throat is pale
    c = ramp(t, *PLUME)
    d = sculpt.slit(p)
    o, up, along_ = brow(p)
    face = smooth(.030, -.010, y) * smooth(.895, .870, z)
    under = smooth(.002, -.006, up) * (o > -.002)                                             # beneath the brow
    c = mix(c, C(136, 114, 138), .72 * face * smooth(.036, .010, d) * smooth(.012, -.004, up) * smooth(-.004, .004, o))      # grey-mauve round the eye, out to the strap
    c = mix(c, C(66, 44, 60), .92 * face * smooth(.0175, .0045, d) * under * smooth(-.030, -.006, z - EYE[2] - .020))         # deep shade between brow and eye
    c = mix(c, C(48, 30, 38), face * smooth(.0044, .0014, d))                                 # the line round the eye
    w = smooth(.0062, .0030, o)
    bc = ramp(.80 + .20 * smooth(-.012, .008, up) + .05 * grain(p, .7), *PLUME)
    c = mix(c, bc, w)
    c = mix(c, C(92, 66, 80), smooth(.99, .86, along_) * (.75 * line(o - .0066, .0030) * smooth(.004, -.006, up) + .34 * line(o - .0058, .0024)))
    for s in (-1, 1):                                                                            # his frown
        c = mix(c, C(176, 150, 164), .55 * line(p[:, 0] - s * (.0052 + .10 * np.abs(z - .846)), .0026) * smooth(.866, .856, z) * smooth(.826, .834, z) * (y < -.05))
    k = noise(np.stack([p[:, 0] * 34, z * 13, y * 34], 1), 7)                                 # a few feather ends down his neck
    st = smooth(.80, .90, k) * smooth(.765, .740, z)
    c = mix(c, C(196, 178, 192), .35 * st)
    gullet = smooth(.0080, .0010, sculpt.pouch_field().fn()(p.astype(np.float32))) * smooth(.008, .002, z - sculpt.ML(y)) * smooth(.110, .098, x) * smooth(-.004, -.014, y)      # the front of his neck, inside the bag: seen only when his beak is open
    return mix(c, C(128, 26, 36), gullet), .0003 * st - .0003 * f, F(p, .72), F(p, 0)


def eyes(p, n):
    s = np.where(p[:, :1] < 0, -1.0, 1.0)
    e = EYE * np.concatenate([s, np.ones((len(p), 2))], 1)
    d = (p - e) / np.linalg.norm(p - e, axis=1, keepdims=True)
    g = sculpt.GAZE * np.concatenate([s, np.ones((len(p), 2))], 1)
    a = np.arccos(np.clip((d * g).sum(1), -1, 1))
    rt = A(1, 0, 0) - g * g[:, :1]
    rt /= np.linalg.norm(rt, axis=1, keepdims=True)
    u, v = (d * rt).sum(1), d[:, 2] - g[:, 2]
    c = ramp(.80 - 1.2 * smooth(.30, .85, v + .25 * np.abs(u)) + .1 * smooth(0, -.4, v), (0, 178, 156, 170), (.5, 232, 220, 222), (.8, 252, 248, 243), (1, 255, 252, 248))
    ir = ramp(np.clip(.5 - v / .52 + .10 * (noise(np.stack([np.arctan2(v, u) * 9, a * 6, 0 * a], 1), 5) - .5), 0, 1), (0, 76, 32, 12), (.45, 140, 68, 16), (.75, 204, 118, 30), (1, 244, 172, 62))
    ir = mix(ir, C(70, 30, 12), .75 * smooth(.02, .20, v))                                       # dark under his brow
    c = mix(c, C(44, 20, 14), smooth(.318, .296, a))
    c = mix(c, ir, smooth(.282, .262, a))
    c = mix(c, C(20, 10, 12), smooth(.172, .152, a))
    c = mix(c, C(255, 255, 255), smooth(.062, .048, np.hypot(u + .085, v - .110)) + .85 * smooth(.034, .022, np.hypot(u - .095, v + .095)))
    lid = sculpt.slit(p)
    c = mix(c, C(48, 28, 38), .92 * smooth(-.0085, -.0022, lid) * smooth(-.012, .010, d[:, 2] * EYE_R))                  # the brow's shadow on the ball
    return c, F(p, 0), F(p, .18), F(p, 0)


def beak(p, n):
    f, b, r, R = form('top_beak', p, n)
    q = left(p)
    x, y, z = q.T
    m = z - sculpt.ML(y)
    t = .58 + .13 * smooth(-.1, .9, n[:, 2]) + .12 * smooth(.050, .010, x) * smooth(-.16, -.26, y) - .10 * f - .08 * b + .03 * grain(p, .5)
    t = t + .14 * bump(y + .285, .030) * smooth(.045, .015, x) * smooth(.2, .7, n[:, 2] - .3 * n[:, 1])
    t = t - .18 * smooth(.0105, .0030, m)
    c = ramp(t, *GOLD)
    k = np.linalg.norm(q - sculpt.CORNER, axis=1)
    c = mix(c, C(232, 104, 26), .75 * smooth(.030, .012, k))                                  # his smile's plump corner
    c = mix(c, C(120, 42, 14), .95 * smooth(.0036, .0014, np.abs(m)) * smooth(.0125, .0095, y))      # the line of the mouth
    e = sculpt.EDGE(x) - z                                                                       # where feathers start
    c = mix(c, C(214, 122, 26), .55 * smooth(.0030, .0005, np.abs(e)) * (y > -.12))
    o = q - sculpt.NOSTRIL
    tri = outline(o[:, 1], o[:, 2], np.array([(-.0076, -.0032), (.0074, -.0018), (.0012, .0060)]))
    near = np.linalg.norm(o, axis=1) < .018
    c = mix(c, C(40, 14, 10), smooth(.0010, -.0006, np.where(near, tri, 1)))
    c = mix(c, C(196, 100, 20), .4 * line(np.where(near, tri, 1) - .0014, .0015))
    inside = smooth(.2, .6, -n[:, 2]) * smooth(.006, .012, np.where(x < sculpt.WD(y) - .010, m, -1)) * (y > -.30)
    socket = (np.abs(np.linalg.norm(q - EYE, axis=1) - EYE_R - .0040) < .0035) * (m < .013) * (x < sculpt.WD(y) - .012)
    inside = np.maximum(inside, socket)
    c = mix(c, C(206, 72, 56), inside)                                                           # the roof of his mouth
    return c, -.0004 * f, .47 + .15 * inside, F(p, 0)


def bag(p, n):
    """His pouch: skin outside, a wet red lining inside, one running into the other over the rim."""
    k = smooth(-.0012, -.0058, sculpt.pouch_field().fn()(p.astype(np.float32)))
    a, b = skin(p, n), lining(p, n)
    return tuple(mix(u, v, k) if u.ndim > 1 else u + (v - u) * k for u, v in zip(a, b))


def skin(p, n):
    f, b, r, R = form('lower_beak', p, n)
    q = left(p)
    x, y, z = q.T
    m = sculpt.ML(y) - z
    t = .56 - .12 * smooth(.016, .002, m) - .34 * smooth(.030, .165, m) + .10 * smooth(-.4, .6, n[:, 2]) - .20 * f + .10 * smooth(-.24, -.12, y) * smooth(.12, .02, m)
    t = t + .12 * bump(m - .0085, .0050) + .03 * grain(p, .5)
    c = ramp(t, *GOLD)
    c = mix(c, C(232, 104, 26), .75 * smooth(.030, .012, np.linalg.norm(q - sculpt.CORNER, axis=1)))
    c = mix(c, C(134, 50, 14), .90 * smooth(.0042, .0018, m) * smooth(-.0030, .0002, m) * (y < .014))      # the line of the mouth; the rim above it is hidden till he opens
    c = mix(c, C(206, 96, 16), .30 * bump(m - .020 + .012 * smooth(-.12, -.28, y), .0024) * smooth(-.05, -.12, y))        # a soft fold under the rim
    return c, -.0003 * f, F(p, .52), F(p, 0)


def lining(p, n):
    m = sculpt.ML(p[:, 1]) - p[:, 2]
    c = ramp(smooth(-.004, .10, m) + .10 * grain(p), (0, 244, 138, 40), (.10, 214, 78, 48), (.4, 166, 42, 46), (1, 112, 20, 32))
    return c, F(p, 0), F(p, .40), F(p, 0)


def tongue(p, n):
    g = bump(p[:, 0], .0055)
    c = ramp(.62 + .25 * n[:, 2] - .45 * g + .08 * grain(p, 2) - .3 * smooth(-.08, .0, p[:, 1]), (0, 150, 40, 44), (.4, 222, 84, 70), (.7, 246, 120, 92), (1, 255, 160, 126))
    return c, .0002 * grain(p, 4) - .0006 * g, F(p, .32), F(p, 0)


throat = lambda p, n: (np.tile(C(96, 16, 28), (len(p), 1)), F(p, 0), F(p, .6), F(p, 0))


def quill(p, lines, look=.0017):
    """Which feather a place is on, how far along (0..1), and its middle seam (1 on it)."""
    best, who, at = np.full(len(p), 9.0), np.zeros(len(p), int), np.zeros(len(p))
    for i, (P, w) in enumerate(lines):
        c = sculpt.curve(np.array(P, float), 24)
        a, _, d = along(p, c)
        s = d / w < best
        best[s], who[s], at[s] = (d / w)[s], i, a[s] / 23
    return who, at


def crest(p, n):
    f, b, r, R = form('crest', p, n)
    who, at = quill(p, [(CREST[k], sculpt.CREST_LOOK[k][0]) for k in CREST])
    t = .76 + .14 * n[:, 2] + .08 * r + .05 * grain(p, .7)
    c = ramp(t, *PLUME)
    return c, F(p, 0), F(p, .7), F(p, 0)


def plumes(name, p, n, lines, tips=.62):
    f, b, r, R = form(name, p, n)
    who, at = quill(p, lines)
    t = .70 + .14 * n[:, 2] - .10 * f - .30 * b + .14 * r - tips * .75 * smooth(.28, 1.0, at) + .05 * grain(p, .7)
    c = ramp(t, *PLUME)
    c = mix(c, C(150, 128, 156), .30 * smooth(.80, 1.0, at))
    return c, f, b, r, at


def hand(p, n):
    q, m = left(p), np.where(p[:, :1] < 0, MIRROR, 1.0)
    nq = n * m
    c, f, b, r, at = plumes('hand', q, nq, [*DIGITS.values(), THUMB])
    c = mix(c, C(150, 122, 142), .45 * smooth(.25, .75, b))                                     # the seams between feathers
    c = mix(c, C(250, 226, 220), .20 * smooth(.1, .7, nq @ PALM))                             # the palm: skin rather than feathers
    return c, F(p, 0), F(p, .7), F(p, 0)


def fan(p, n):
    """The feathers for flight, and his tail."""
    q, m = left(p), np.where(p[:, :1] < 0, MIRROR, 1.0)
    lines = [(np.array([r, t]), w) for r, t, w in FAN.values()] + [(v, .032) for v in TAIL.values()] + [([WRIST - CUFF * .04, WRIST + CUFF * .08], .06)]
    who, at = quill(q, lines)
    mid, under = np.zeros(len(p)), np.zeros(len(p))
    for i, (r, t, w) in enumerate(FAN.values()):
        on = who == i
        side = np.cross(OUTER, unit(t - r))
        s = (q[on] - r) @ side
        mid[on] = line(s, .0022) * smooth(.95, .8, at[on])
        under[on] = smooth(.25, 1, -s / w) * smooth(.15, .4, at[on])                                 # where the next one out lies over it
    c = ramp(.86 + .08 * n[:, 2] - .52 * smooth(.42, 1, at) - .16 * under + .05 * grain(p, .7), *PLUME)
    c = mix(c, C(150, 128, 156), .34 * smooth(.74, 1.0, at))
    return mix(c, C(186, 168, 186), .4 * mid), -.0004 * mid, F(p, .7), F(p, 0)


def chest(p, n):
    f, b, r, R = form('chest', p, n)
    t = .82 + .08 * n[:, 2] - .55 * f - .16 * b + .10 * r + .05 * grain(p, .7) - .06 * smooth(.60, .66, p[:, 2])
    c = ramp(t, *PLUME)
    c = mix(c, c * C(255, 246, 238) , F(p, .8))
    c = mix(c, C(150, 118, 126), .50 * smooth(.40, .85, f))
    return c, -.0005 * f, F(p, .72), F(p, 0)


def shirt(p, n):
    w = np.sin(p[:, 0] * 900) * np.sin(p[:, 2] * 900)
    c = ramp(.58 + .16 * n[:, 2] + .10 * grain(p) + .04 * w, (0, 40, 22, 20), (.5, 92, 56, 44), (1, 132, 88, 68))
    return c, .0002 * w, F(p, .85), F(p, 0)


def legs(p, n):
    f, b, r, R = form('legs', p, n)
    q = left(p)
    x, y, z = q.T
    t = .54 + .16 * n[:, 2] - .12 * f - .12 * b + .04 * R + .04 * grain(p, .6)
    for k, (a, e) in TOES.items():                                                              # light on the knuckles
        t = t + .16 * bump(np.linalg.norm(q - e - A(0, .008, .022), axis=1), .020)
    t = t - .22 * smooth(.012, .0, z) - .16 * smooth(.150, .185, z)
    c = ramp(t, *GOLD)
    c = mix(c, C(196, 88, 12), .50 * smooth(.35, .9, f))
    return c, -.0004 * f, F(p, .50), F(p, 0)


# =====================================================================================================================
# What he wears
# =====================================================================================================================


def jacket(p, n):
    f, b, r, R = form('jacket', p, n)
    q = left(p)
    nq = n * np.where(p[:, :1] < 0, MIRROR, 1.0)
    x, y, z = q.T
    g = q.astype(np.float32)
    tr, sl = outfit.trunk(g) - .0150, outfit.sleeve(g)
    arm = sl < tr
    worn = fbm(p * 26, 11, 3)
    pore = noise(p * 520, 4)
    t = .45 + .16 * n[:, 2] - .20 * f - .20 * b + .14 * r + .10 * R + .24 * (worn - .5) + .04 * (pore - .5)
    c = ramp(t, *HIDE)
    h = -.0005 * f + .00012 * (pore - .5)
    T = (q - WRIST) @ CUFF
    open_ = x - np.interp(z, *outfit.OPEN_)
    front_ = (y < -.03) & ~arm
    seams = [(tr - sl, .0034, (x > .10) & (z > .40), 0),                                       # round the armhole
             (T + .0705, .0026, arm & (x > .2), 1),                                             # over the turned-up end
             (z - outfit.BAND - .0035, .0024, ~arm & ((x > .125) | (y > -.02)), 0),              # above the waistband
             (np.where(front_, open_ - .0165, 1), .0022, front_ & (z < .53), 0)]                 # down each front
    for d, w, on, st in seams:
        l = line(d, w) * on
        c = mix(c, C(44, 22, 20), .72 * l)
        h = h - .0006 * l
        run = np.where(np.abs(d) < .012, (z * 1.0 + y * .9 + x * .4) * 150, 0)                    # and a row of stitches beside it
        s = line(d - w * 2.1, .0013) * on * (np.sin(run * 2 * np.pi) > -.25)
        c = mix(c, C(196, 132, 88), .55 * s)
        h = h + .0002 * s
    rib = ~arm & (z < outfit.BAND - .002) & ((x > .125) | (y > -.02))
    a = np.arctan2(p[:, 0], -(y + .02)) * 46
    k = np.sin(a * 2)
    c = mix(c, C(52, 27, 22), .26 * rib * smooth(.2, -.8, k))
    h = h + .0004 * rib * k
    c = mix(c, C(178, 112, 72), .35 * smooth(.0075, .002, np.abs(open_)) * front_ * (z < .55))
    in_ = (tr < -.0065) & (sl > .004)                                                      # its lining
    c = mix(c, C(60, 32, 27), .9 * in_)
    return c, h, .52 - .10 * r + .1 * in_, F(p, 0)


def wool(p, n, name):
    q, m = (left(p), np.where(p[:, :1] < 0, MIRROR, 1.0)) if name == 'cuff' else (p, 1.0)
    f, b, r, R = form(name, q, n * m)
    curl = fbm(p * 120, 6, 2) - .5
    t = .70 + .14 * n[:, 2] - .46 * f - .20 * b + .16 * r + .13 * curl
    c = ramp(t, *WOOL)
    c = mix(c, C(176, 138, 132), .45 * smooth(.45, .9, f))
    return c, .0005 * curl - .0005 * f, F(p, .92), F(p, 0)


def fleece(p, n):
    far = np.linalg.norm(left(p) - WRIST, axis=1) < .110
    out = [np.zeros((len(p), 3)), np.zeros(len(p)), np.zeros(len(p)), np.zeros(len(p))]
    for on, name in ((far, 'cuff'), (~far, 'collar')):
        if on.any():
            for o, v in zip(out, wool(p[on], n[on], name)):
                o[on] = v
    return tuple(out)


def badge(p, n):
    u, v = outfit.badge_uv(p)
    s, sh, w = outfit.badge_parts(u, v)
    near = np.minimum(sh, w.min(0))
    t = .62 + .16 * smooth(-.02, .02, v) + .06 * grain(p)
    c = ramp(t, *GOLD)                                                                          # wings
    sw = np.sort(np.abs(w), 0)[0]
    c = mix(c, C(128, 66, 18), .85 * line(sw, .0016) * (sh > .0004))
    c = mix(c, mix(np.tile(C(150, 88, 44), (len(p), 1)), C(196, 128, 62), smooth(-.03, .035, v + .3 * u)), smooth(.0006, -.0006, sh))
    c = mix(c, C(98, 50, 18), .85 * line(sh, .0018))
    fac = (np.floor((np.arctan2(v, u) - np.pi / 2) / (np.pi / 5)) % 2) > 0           # its star is cut like a jewel
    c = mix(c, mix(np.tile(C(255, 206, 74), (len(p), 1)), C(238, 158, 34), .8 * fac), smooth(.0005, -.0005, s))
    c = mix(c, C(112, 58, 18), .7 * line(s - .0006, .0012))
    c = mix(c, C(96, 50, 20), smooth(-.0004, .0012, near) + .9 * smooth(.5, .2, np.abs((n * np.where(p[:, :1] < 0, MIRROR, 1.0)) @ outfit._bn)))
    return c, .0008 * smooth(.0008, -.0008, s) - .0008 * line(sw, .0014) * (sh > 0), F(p, .50), F(p, .05)


def shorts(p, n):
    f, b, r, R = form('shorts', p, n)
    q = left(p)
    x, y, z = q.T
    weave = np.sin((p[:, 0] + p[:, 1]) * 1500) * np.sin((p[:, 2] - .3 * p[:, 0]) * 1500)
    wrk = fbm(np.stack([p[:, 0] * 14, p[:, 1] * 14, p[:, 2] * 34], 1), 8, 2)
    t = .47 + .18 * n[:, 2] - .40 * f - .16 * b + .20 * r + .08 * R + .24 * (wrk - .5) + .03 * weave
    c = ramp(t, *OLIVE)
    h = -.0004 * f + .0009 * (wrk - .5) + .00008 * weave
    U = (q - outfit.POCKET) @ outfit.PR
    pk = (np.abs(U[:, 0]) < .050) & (U[:, 1] > .002)
    hem = z - outfit.HEM_C[2]
    lines = [(np.where(y < -.06, x - .0215, 1), (z > .268) & (z < .345)), (np.where(y < -.06, p[:, 0], 1), z > .238), (np.where((x < .0215) & (y < -.06), z - .268, 1), z > 0),      # the fly
             (np.where(y > .05, p[:, 0], 1), z > .238), (np.where(~pk & (x > .10), y - .012, 1), (z > .175) & (z < .33)),                                                        # seat and side seams
             (hem - .0125, np.abs(hem) < .02), (hem + .0125, np.abs(hem) < .02),
             (np.where(pk & (U[:, 2] < .018), np.abs(U[:, 0]) - .0375, 1), pk), (np.where(pk, U[:, 2] + .0385, 1), pk), (np.where(pk, U[:, 2] - .0250, 1), pk & (U[:, 1] > .02))]                 # round the pocket and its flap
    for i, (d, on) in enumerate(lines):
        if i < 5:
            l = line(d, .0022) * on
            c = mix(c, C(46, 44, 24), .70 * l)
            h = h - .0006 * l
        run = (p[:, 0] * .8 + p[:, 1] + p[:, 2]) * 150
        s = line(d - (.0042 if i < 5 else 0), .0012) * on * (np.sin(run * 2 * np.pi) > -.25)
        c = mix(c, C(176, 168, 104), .50 * s)
    bt = np.linalg.norm(U - A(0, .0225, .0265), axis=1)
    c = mix(c, C(62, 56, 34), smooth(.0085, .0070, bt))
    c = mix(c, C(150, 138, 84), smooth(.0062, .0048, bt))
    h = h + .0010 * smooth(.0075, .0055, bt)
    return c, h, F(p, .86), F(p, 0)


def worn_leather(stops, base=.48, k=1.0):
    def fn(p, n, e):
        w = fbm(p * 34, 12, 3)
        t = base + .14 * n[:, 2] + .30 * smooth(.0036, .0006, e) * (.5 + w) + .24 * (w - .5) * k
        return ramp(t, *stops), .0002 * (noise(p * 500, 3) - .5), .55 - .12 * smooth(.003, .0006, e), F(p, 0)
    return fn


strap = worn_leather(DARK, .46)
goggles_ = worn_leather(HIDE, .46)
pack = worn_leather(((0, 66, 32, 12), (.3, 124, 68, 26), (.6, 178, 106, 42), (1, 226, 152, 72)), .52)
roll_ = worn_leather(((0, 58, 40, 42), (.4, 108, 80, 80), (.7, 150, 116, 112), (1, 188, 156, 148)), .48)
ends_ = worn_leather(((0, 70, 36, 22), (.4, 128, 72, 42), (.7, 176, 106, 62), (1, 214, 148, 98)), .52)


def roll(p, n, e):
    a, b = roll_(p, n, e), ends_(p, n, e)
    end = smooth(.140, .146, np.abs(p[:, 0]))
    r = np.hypot(p[:, 1] - .2030, p[:, 2] - .3720)
    k = end * .7 * np.maximum(line(r - .024, .0022), line(r - .012, .0022))                        # the turns of the blanket, at its ends
    return mix(mix(a[0], b[0], end), C(72, 40, 30), k), *a[1:]


iron = worn_leather(((0, 20, 15, 20), (.4, 40, 32, 38), (.7, 66, 54, 60), (1, 124, 108, 112)), .38)


def goggles(p, n, e):
    c, h, r, m = goggles_(p, n, e)
    q = left(p)
    u = (q - outfit.LENS) @ outfit.LENS_R / outfit.OVAL
    rr, t = np.hypot(u[:, 0], u[:, 1]), u[:, 2]
    cup = (q[:, 0] > .021)
    c = mix(c, C(40, 20, 18), .85 * cup * smooth(.0495, .0465, rr) * (t < .0085))              # down inside the rim
    c = mix(c, C(186, 112, 74), .55 * cup * bump(t - .0088, .0024) * (rr > .048))              # light along the rim
    c = mix(c, C(50, 26, 22), .75 * cup * line(t + .0118, .0022) * (rr > .050))                # the seam round the cup
    c = mix(c, C(52, 28, 24), .45 * cup * smooth(-.014, -.040, t))
    c = mix(c, C(44, 24, 20), .8 * ~cup * line(np.abs(p[:, 0]) - .0128, .0016))
    return c, h, r, m


def lens(p, n):
    q = left(p)
    u = (q - outfit.LENS) @ outfit.LENS_R
    s = np.where(p[:, 0] < 0, -1.0, 1.0)
    a, b = u[:, 0] * s / .045, u[:, 1] / (.045 * outfit.OVAL[1])                                 # across (his left +), up
    t = .50 - .34 * b - .10 * a
    c = ramp(t, (0, 206, 72, 22), (.3, 240, 116, 26), (.6, 255, 160, 34), (.85, 255, 206, 84), (1, 255, 232, 150))
    c = mix(c, C(255, 240, 176), .85 * np.exp(-(((a + .20) / .30) ** 2 + ((b + .22) / .22) ** 2)))
    c = mix(c, C(255, 226, 190), .55 * smooth(.10, .04, np.abs(b - .52 + .25 * a * a)) * smooth(.62, .40, np.abs(a - .1)))
    c = mix(c, C(150, 48, 18), .75 * smooth(.80, 1.0, np.hypot(a, b)))
    return c, F(p, 0), F(p, .12), F(p, 0)


def tag(p, n, e):
    w = fbm(p * 60, 5, 2)
    c = ramp(.62 + .2 * n[:, 2] + .3 * smooth(.0024, .0005, e) + .3 * (w - .5), *GOLD)
    P, N = outfit.gog_line()
    q = left(p)
    o = q - P[7]
    t = unit(P[8] - P[6])
    a, b = o @ t, o @ np.cross(t, -N[7])
    f = np.maximum(np.abs(a) / .0125, np.abs(b) / .0195)
    c = mix(c, C(150, 82, 20), .75 * line(f - .70, .10) * (f < 1))
    c = mix(c, C(150, 82, 20), .6 * line(np.abs(b) - .0035, .0011) * (f < .55))
    c = mix(c, strap(p, n, e)[0], a > .0142)                                                     # the band beside it is leather
    return c, -.0004 * line(f - .70, .10), F(p, .4), F(p, .12)


def belt(p, n, e):
    w = fbm(p * 30, 14, 3)
    c = ramp(.46 + .3 * smooth(.0030, .0006, e) + .3 * (w - .5), (0, 58, 42, 16), (.35, 98, 74, 28), (.65, 134, 104, 44), (1, 182, 148, 78))
    d = np.abs(np.abs(p[:, 2] - outfit.BELT_Z) - .0205)
    run = np.arctan2(p[:, 0], -p[:, 1]) * 30
    c = mix(c, C(190, 158, 92), .55 * line(d, .0012) * (np.sin(run * 2 * np.pi) > -.2))
    mid = (np.abs(p[:, 0] - outfit.BUCKLE[0]) < .034) & (p[:, 1] < 0)
    c = mix(c, C(142, 84, 40), .80 * mid)                                                       # the tongue of it, inside the buckle
    c = mix(c, C(50, 28, 14), mid * smooth(.0040, .0028, np.hypot(p[:, 0] - .012, p[:, 2] - outfit.BELT_Z)))
    return c, F(p, 0), F(p, .6), F(p, 0)


def steel(p, n, e):
    w = fbm(p * 70, 15, 3)
    t = .46 + .22 * n[:, 2] - .10 * n[:, 0] + .26 * smooth(.0024, .0005, e) + .34 * (w - .5)
    c = ramp(t, (0, 78, 70, 82), (.3, 142, 132, 140), (.6, 204, 196, 198), (1, 250, 246, 242))
    sc = smooth(.70, .76, fbm(p * np.array([160, 160, 420]), 9, 2))
    c = c * np.where(p[:, 2] > .45, .74, 1.0)[:, None]                                           # the harness is darker metal than the buckle
    return mix(c, C(120, 108, 116), .45 * sc), -.0002 * sc, F(p, .32), F(p, .25)


def tnt(p, n):
    """Dynamite: orange above, red below, dark caps, a pale fuse."""
    q = left(p)
    k = np.array(list(STICKS))
    d = np.stack([np.linalg.norm(np.cross(q - STICKS[s], STICK_WAY[s]), axis=1) for s in k])
    i = d.argmin(0)
    out, r = np.zeros(len(p)), d.min(0)
    for j, s in enumerate(k):
        out[i == j] = (q[i == j] - STICKS[s]) @ STICK_WAY[s]
    h = out / STICK_H
    side = n[:, 0] * .8 - n[:, 1] * .6
    c = ramp(smooth(-.65, .85, h + .10 * grain(p, .6)), (0, 208, 36, 22), (.35, 228, 54, 22), (.7, 242, 78, 16), (1, 248, 100, 14))
    c = mix(c, C(255, 158, 58), .38 * smooth(.62, .95, side) * (np.abs(h) < .86))
    c = mix(c, C(130, 14, 24), .45 * smooth(.2, -.7, side))
    c = mix(c, C(150, 26, 20), .55 * line(h + .015 - .62, .035) + .55 * line(h + .72, .035))
    c = mix(c, C(58, 38, 46), (h < -.90) * 1.0)
    c = mix(c, C(96, 52, 44), smooth(.945, .975, h) * (r < .021))
    c = mix(c, C(206, 178, 138), smooth(1.03, 1.06, h))
    c = mix(c, C(70, 48, 40), smooth(1.26, 1.32, h))
    return c, F(p, 0), F(p, .38), F(p, 0)


SKULLS = (unit(A(.84, -.46, .10)), unit(A(0, 1, .04)))


def skull_at(u, v):
    """White of the skull, and its holes, on a flat of metres (u across, v up)."""
    top = np.hypot(u / .0390, (v - .0080) / .0300) - 1
    jaw = np.maximum(np.abs(u) - .0205 - .10 * (v + .02), np.abs(v + .0215) - .0135) / .02
    cheek = np.hypot((np.abs(u) - .0255) / .0105, (v + .0085) / .0100) - 1
    w = np.minimum(np.minimum(top, jaw), cheek)
    teeth = np.maximum(np.minimum(np.abs(u) - .0016, np.abs(np.abs(u) - .0108) - .0016), v + .0245) / .0016
    eye = np.hypot((np.abs(u) - .0158) / .0108, (v - .0010) / .0100) - 1
    nose = outline(u, v, np.array([(-.0040, -.0150), (.0040, -.0150), (0, -.0075)])) / .004
    return smooth(.035, -.035, w), np.maximum(smooth(.06, -.06, np.minimum(eye, nose)), smooth(.4, -.4, teeth))


def bomb(p, n):
    s = np.where(p[:, 0] < 0, -1.0, 1.0)
    q = left(p) - BOMB
    d = q / np.linalg.norm(q, axis=1, keepdims=True)
    t = .52 + .30 * d[:, 2] + .06 * grain(p, .5)
    c = ramp(t, (0, 74, 8, 24), (.3, 126, 14, 30), (.55, 184, 26, 38), (.8, 218, 52, 54), (1, 242, 110, 100))
    for k in SKULLS:
        x = unit(np.cross(k, A(0, 0, 1))) * -1                                                    # to the right, seen from outside
        y = np.cross(k, -x) * -1
        y = y if y[2] > 0 else -y
        a = np.arccos(np.clip(d @ k, -1, 1))
        f = BOMB_R * a / np.maximum(1e-6, np.sin(a))
        w, h = skull_at((d @ x) * f, (d @ y) * f)
        on = a < 1.0
        c = mix(c, C(250, 236, 226), on * w * (1 - .07 * smooth(.55, .7, fbm(p * 60, 21, 3))))
        c = mix(c, C(196, 40, 44), on * w * h)
    return c, F(p, 0), F(p, .22), F(p, 0)


def hazard(u, z, period, phase, share):
    return smooth(.012, -.012, np.abs((((u - .84 * z + phase) / period) % 1) - .5) - share / 2)


def crate(p, n, e):
    x, y, z = p.T
    w = fbm(p * 28, 16, 3)
    fine = fbm(p * 120, 17, 2)
    t = .42 + .14 * n[:, 2] + .34 * smooth(.0040, .0006, e) * (.4 + w) + .30 * (w - .5)
    c = ramp(t, (0, 28, 20, 22), (.3, 56, 42, 41), (.6, 90, 70, 64), (1, 148, 120, 106))
    back, side = np.abs(n[:, 1]) > .6, np.abs(n[:, 0]) > .6
    rim = np.abs(z - outfit.RIM_Z) < .0245
    u = np.where(back, -x * np.sign(n[:, 1]), y * np.sign(n[:, 0]))                             # to the right, seen from outside
    body = (z < outfit.RIM_Z - .0245) & (z > outfit.FLOOR + .014) & (y > .115) & ~((z < outfit.FLOOR + .031) & (np.abs(x) > .149))
    corner = rim & (np.abs(np.abs(x) - .191) < .021) & (np.abs(np.abs(y - .207) - .080) < .018)
    st = hazard(u, z, .1420, .4610, .52) * body * (back | side)
    rs = np.max([smooth(.004, -.004, np.abs(u - (z - outfit.RIM_Z) - a) - .033) for a in (-.150, -.045, .135)], 0) * back + np.max([smooth(.004, -.004, np.abs(u - (z - outfit.RIM_Z) - a) - .030) for a in (.175, -.195)], 0) * side
    rs = rs * rim * ~corner
    chips = smooth(.675, .72, .55 * fine + .45 * w + .10 * smooth(.006, 0, e))
    yel = ramp(.52 + .3 * (w - .5) + .10 * smooth(.006, .001, e) + .12 * n[:, 2], (0, 160, 92, 8), (.4, 240, 158, 12), (.7, 255, 186, 22), (1, 255, 214, 84))
    c = mix(c, yel, np.maximum(st, rs) * (1 - .92 * chips))
    top = (n[:, 2] > .7) & (z > outfit.RIM_Z + .018) & (np.abs(x) < .188) & (np.abs(y - .207) < .078)
    c = mix(c, C(26, 19, 22), .92 * top)
    return c, -.0003 * chips * np.maximum(st, rs), F(p, .62), F(p, 0)


def segments(p, n, line_, count, stops, ends):
    c_ = sculpt.curve(np.array(line_, float), 40)
    at, _, d = along(p, c_)
    a = at / 39
    ring = np.abs((a * count) % 1 - .5) * 2
    c = ramp(.56 + .16 * n[:, 2] - .55 * smooth(.80, .98, ring) + .1 * grain(p) - .10 * smooth(.6, .9, ring), *stops)
    return mix(c, ends, smooth(1 - 1.0 / count, 1 - .75 / count, a)), -.0010 * smooth(.80, .98, ring), F(p, .5), F(p, 0)


def fuse(p, n):
    out = [np.zeros((len(p), 3)), np.zeros(len(p)), np.zeros(len(p)), np.zeros(len(p))]
    for m, on in ((A(1, 1, 1), p[:, 0] > 0), (MIRROR, p[:, 0] <= 0)):
        if on.any():
            for o, v in zip(out, segments(p[on], n[on], [BOMB * m + q for q in FUSE], 7, ((0, 112, 54, 14), (.35, 198, 120, 24), (.65, 244, 176, 48), (1, 255, 220, 116)), C(98, 54, 44))):
                o[on] = v
    return tuple(out)


hose = lambda p, n: segments(p, n, outfit.HOSE, 11, ((0, 40, 22, 18), (.4, 100, 56, 30), (.7, 160, 96, 44), (1, 206, 142, 74)), C(60, 40, 34))
# the inside of his mouth is lit as if open, and the line of the mouth stays clean
def in_bag(p):
    return sculpt.pouch_field().fn()(p.astype(np.float32))


bag_light = lambda p: np.maximum(.38 + .57 * smooth(.080, .036, sculpt.ML(p[:, 1]) - p[:, 2]), .90 * smooth(-.0012, -.0050, in_bag(p)))
roof_light = lambda p: .35 + .45 * smooth(-.0005, .0030, p[:, 2] - sculpt.ML(p[:, 1])) * smooth(.2, .0, in_bag(p) / .004) * smooth(.830, .800, p[:, 2])
neck_light = lambda p: .15 + .65 * smooth(.0060, .0010, in_bag(p)) * smooth(-.004, -.014, p[:, 1]) * smooth(.008, .002, p[:, 2] - sculpt.ML(p[:, 1]))
BRIGHT = dict(eyes=.45, beak=roof_light, pouch=bag_light, head=neck_light, badge=.4, steel=.3, lens=.6, stick=.45, bomb=.25, tag=.4, fuse=.3, crate=.70, legs=.25, hand=.15, tongue=.85, throat=.6, fan=.45)
PAINT = dict(head=head, beak=beak, pouch=bag, tongue=tongue, throat=throat, eyes=eyes, crest=crest, chest=chest, shirt=shirt, legs=legs, hand=hand, fan=fan, jacket=jacket, fleece=fleece, badge=badge, shorts=shorts, belt=belt,
             steel=steel, strap=strap, stick=tnt, goggles=goggles, lens=lens, tag=tag, crate=crate, hose=hose, roll=roll, bomb=bomb, iron=iron, fuse=fuse, pack=pack)
