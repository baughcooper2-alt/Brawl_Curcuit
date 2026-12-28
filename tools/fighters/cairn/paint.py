"""Cairn's painted surface: for points on a part, their colour (sRGB 0..1), height (metres), roughness and metal.

Colours are read off handoff/cairn/cairn-turnaround.jpg. A surface painted full metal with no roughness gives its own light in the game
(Toon.shader): the crystals, the gems and the fissures."""
import functools

import numpy as np

import crystals
import sculpt
import shell as dome
from anatomy import *
from sdf import fbm, noise, project, smooth

C = lambda *c: np.array(c, float) / 255
mix = lambda a, b, t: a + (b - a) * np.clip(np.asarray(t, float), 0, 1)[:, None]
FLAT = dict(head=C(125, 134, 146), arms=C(125, 134, 146), legs=C(110, 118, 130), tail=C(115, 122, 134), shell=C(200, 180, 148), plastron=C(205, 185, 152), bridge=C(180, 158, 124), shorts=C(58, 58, 62), nails=C(172, 156, 132),
            brace=C(104, 96, 94), stud=C(130, 122, 118), gem=C(70, 190, 200), strap=C(88, 74, 62), stitch=C(70, 58, 50), eyes=C(235, 235, 230), crystal=C(60, 190, 190))
LIGHTS = ('glow_none', (0, 0, 0), 0.0, 0.0), ('glow_beam', (0.4, 0.9, 0.95), 0.5, 1.0)          # (he has no beams: the kit asks for the two)
SHARE = dict(head=1.55, arms=1.10, shell=1.0, plastron=1.15, crystal=0.9, gem=1.3, stud=1.0, eyes=1.6, legs=0.85, shorts=0.8, bridge=0.7, tail=0.7, strap=1.5, stitch=1.5)
BRIGHT = dict(crystal=0.85, gem=0.8, eyes=0.3, plastron=0.45, shell=0.30, strap=0.35, stitch=0.6)
EDGED = ('stud', 'gem', 'strap', 'stitch')
PACK = 'AABB'
ANGLE = 50
F = lambda p, v: np.full(len(p), float(v))
bump = lambda d, w: np.exp(-(d / w) ** 2)
lamp = lambda c: np.clip((c - .055) / 1.47, 0, 1)          # (the game shows a surface that lights itself at about 1.5 times its colour)
left = lambda p: p * np.where(p[:, :1] < 0, A(-1, 1, 1), 1.0)


def ramp(t, *stops):
    """Colours along a line: stops are (place, r, g, b)."""
    s = np.array(stops, float)
    return np.stack([np.interp(t, s[:, 0], s[:, k]) for k in (1, 2, 3)], 1) / 255


SKIN = (0, 36, 38, 46), (.22, 65, 71, 80), (.45, 103, 112, 119), (.65, 137, 147, 153), (.85, 171, 179, 184), (1, 198, 204, 206)
HORN = (0, 42, 31, 26), (.2, 84, 66, 50), (.4, 131, 108, 82), (.6, 172, 149, 118), (.8, 206, 187, 156), (1, 235, 224, 201)
NAIL = (0, 52, 42, 36), (.3, 116, 99, 80), (.6, 168, 152, 128), (.85, 204, 190, 165), (1, 228, 217, 196)
CLOTH = (0, 18, 18, 22), (.4, 45, 45, 50), (.7, 72, 71, 75), (1, 116, 111, 108)
HIDE = (0, 28, 23, 21), (.35, 68, 58, 50), (.65, 108, 95, 83), (1, 164, 147, 128)
STEEL = (0, 28, 24, 25), (.3, 66, 60, 59), (.55, 106, 98, 95), (.8, 150, 141, 137), (1, 206, 198, 192)
TEAL = (0, 12, 62, 80), (.3, 26, 128, 148), (.6, 66, 202, 212), (1, 150, 246, 240)


def near(p, P):
    """Metres from a line through space, and the share along it."""
    P = np.asarray(P, float)
    best, at = np.full(len(p), 9.0), np.zeros(len(p))
    for i, (a, b) in enumerate(zip(P, P[1:])):
        ab = b - a
        t = np.clip((p - a) @ ab / max(1e-12, ab @ ab), 0, 1)
        d = np.linalg.norm(p - a - t[:, None] * ab, axis=1)
        at = np.where(d < best, (i + t) / (len(P) - 1), at)
        best = np.minimum(best, d)
    return best, at


def form(name, p, n):
    """How the sculpt lies at a place: how far into a crease (0..1, a fine and a broad look), how far out on a ridge, and the height the
    lighter mesh has lost there."""
    fn = sculpt.field(name).fn()
    p = p.astype(np.float32)
    n = n.astype(np.float32)
    d0 = fn(p)
    crease = [np.clip(1 - (fn(p + n * e) - d0) / e, 0, 1) for e in (.0055, .015)]
    ridge = [np.clip(1 + (fn(p - n * e) - d0) / e, 0, 1) for e in (.0055, .013)]
    return crease[0], crease[1], ridge[0], ridge[1], np.clip(-d0, -.003, .003)


# =====================================================================================================================
# Skin
# =====================================================================================================================
def scaly(name, p, n):
    """Where the skin is in scales (0..1), and how big they are there."""
    q = left(p)
    if name == 'arms':
        nq = n * np.where(p[:, :1] < 0, A(-1, 1, 1), 1.0)
        d = np.linalg.norm(q - sculpt.DELT, axis=1)
        a = smooth(.128, .092, d) * smooth(.205, .235, q[:, 0])
        t = (q - ELBOW) @ BARREL
        b = .80 * smooth(-.030, .010, t) * smooth(.175, .150, t) * smooth(.330, .372, q[:, 0])
        u = (q - WRIST) @ ARM
        c = .36 * smooth(.0, .3, -(nq @ PALM)) * smooth(-.004, .010, u) * smooth(.112, .088, u)
        return np.max([.80 * a, b * (1 - .75 * smooth(-.075, -.010, q[:, 1])), c], 0), np.where(u > -.01, .0190, .0290)
    if name == 'head':
        back = smooth(-.425, -.392, q[:, 1]) * smooth(-.262, -.285, q[:, 1])
        return np.maximum(.95 * back * smooth(.715, .750, q[:, 2]), .22 * smooth(.86, .885, q[:, 2]) * smooth(-.255, -.28, q[:, 1])), F(p, .0265)
    if name == 'legs':
        return .42 * smooth(.12, .19, q[:, 0]) * smooth(.285, .25, q[:, 2]) * smooth(.050, .070, q[:, 2]), F(p, .0225)
    return F(p, 0), F(p, .02)


@functools.lru_cache(None)
def sites(name):
    """The middles of a part's scales, big and small together, spread over its skin; and each one's half width."""
    from mathutils import kdtree
    f = sculpt.field(name)
    v = f.mesh()[0]
    rng = np.random.default_rng(7)
    v = v[rng.permutation(len(v))[:26000]]
    _, n = project(f.fn(), v, 0, 1)
    amt, r = scaly(name, v, n)
    v, r = v[amt > .02], r[amt > .02] * .5
    r = r * rng.choice([.62, .85, 1.05, 1.32], len(r), p=[.30, .27, .25, .18])
    o = np.argsort(-r + .0035 * rng.random(len(r)))                                         # (big ones first, small ones fill in)
    got, rad = np.empty((0, 3)), np.empty(0)
    for x, w in zip(v[o], r[o]):
        if not len(got) or np.min(np.linalg.norm(got - x, axis=1) - (rad + w) * 1.0) > 0:
            got, rad = np.vstack([got, x]), np.append(rad, w)
    k = kdtree.KDTree(len(got))
    for i, x in enumerate(got):
        k.insert(x, i)
    k.balance()
    return k, got, rad


def scales(name, p):
    """Metres to the edge of the scale a place is on, that scale's number, and whether the place is on its top side (1) or under it (-1)."""
    k, c, rad = sites(name)
    e, who, up = np.full(len(p), .02), np.zeros(len(p), int), np.zeros(len(p))
    R = .0080
    for i, x in enumerate(p.tolist()):
        f = k.find_n(x, 5)
        if len(f) < 3 or f[0][2] > .05:
            continue
        f = sorted((d * d - rad[j] ** 2, j) for _, j, d in f)
        (a, ia) = f[0]
        w = sorted((b - a) / (2 * np.linalg.norm(c[j] - c[ia])) for b, j in f[1:])[:2]
        u, v = max(0.0, R - w[0]), max(0.0, R - w[1])
        e[i] = max(0.0, max(R, w[0]) - (u * u + v * v) ** .5)                              # (their corners rounded)
        who[i] = ia
        up[i] = max(-1.0, min(1.0, ((x[2] - c[ia][2]) - .35 * (x[0] - c[ia][0])) / rad[ia]))
    return e, who, up


@functools.lru_cache(None)
def _folds(name):
    fn = sculpt.field(name).fn()
    return [(project(fn, sculpt.curve(np.array(P, float), 17).astype(np.float32), 0, 10)[0], k) for P, k in sculpt.folds(name)]


def shadow(p):
    """The dark under his shell: 1 right against it, gone a hand's breadth away."""
    return smooth(.085, .004, np.maximum(0, dome.fn(p)))


def skin(name, p, n, light=0.0):
    c1, c2, r1, r2, h = form(name, p, n)
    t = .47 + light + .24 * n[:, 2] + .30 * (fbm(p * 13, 3, 3) - .5) + .20 * (fbm(p * 46, 5, 3) - .5)
    # brushed light and fine wrinkles
    w = np.abs(noise(p * 58 + 1.5 * (fbm(p * 20, 6, 2)[:, None] - .5), 8) - .5)
    wr = (1 - smooth(.0, .055, w)) * smooth(.42, .62, fbm(p * 11, 12, 2))
    t = t - .10 * wr
    h = h - .0005 * wr + .0007 * (fbm(p * 150, 4, 2) - .5)
    amt, _ = scaly(name, p, n)
    on = np.nonzero(amt > .02)[0]
    if len(on):
        e, who, up = scales(name, p[on] + .0042 * (np.stack([noise(p[on] * 95, 15 + j) for j in range(3)], 1) - .5))
        thin = noise(p[on] * 60, 19)
        tone = ((who * .61803) % 1 - .5)
        a = amt[on] * smooth(0, .25, amt[on] - .80 * ((who * .4142) % 1))                   # (where they thin out, some are missing)
        t[on] += a * (.13 * tone - (.10 + .13 * thin) * (1.1 - .5 * up) * (1 - smooth(.0003, .0021 + .0010 * thin, e)) + .17 * up * bump(e - .0036, .0022) + .05 * up * smooth(.0, .006, e) + .05 * smooth(.003, .008, e))
        h[on] += a * .0015 * smooth(.0004, .0050, e)
    if name in ('arms', 'legs'):
        q = left(p)
        for P, k in _folds(name):
            j = np.nonzero(np.linalg.norm(q - P.mean(0), axis=1) < .085)[0]
            if not len(j):
                continue
            d, s = near(q[j], P)
            k = k * (1 if np.linalg.norm(P[0] - P[-1]) < 1e-3 else np.sin(np.pi * np.clip(s, .03, .97)) ** .5)
            t[j] += k * (.17 * bump(d - .0046, .0022) - .30 * bump(d, .0017))
            h[j] -= k * .0016 * bump(d, .0020)
    t = t - .50 * c1 - .36 * c2 + .34 * r1 + .20 * r2
    return t, h


def veins(p, lines, w):
    """The glowing cracks near a place: how deep in one (0..1), and its light on the skin round it."""
    g, halo = np.zeros(len(p)), np.zeros(len(p))
    for P in lines:
        d, s = near(p, P)
        d = d + .0011 * (fbm(p * 150, 23, 2) - .5)
        wide = w * np.interp(s, [0, .25, .55, .8, 1], [.50, .85, 1.0, .72, .26])
        g = np.maximum(g, np.clip(1 - d / wide, 0, 1) if np.ndim(wide) else 0)
        halo = np.maximum(halo, bump(d, .012) * np.interp(s, [0, .2, .8, 1], [.4, 1, 1, .3]))
    return g, halo


def lit(c, h, r, m, g, halo):
    """Lay a glowing crack over a surface."""
    edge = smooth(0, .22, g)
    c = mix(c, C(70, 150, 160), .12 * halo * (1 - edge))
    c = mix(c, C(18, 44, 54), .92 * smooth(0, .10, g) * (1 - smooth(.22, .40, g)))          # a dark edge, then teal, then the pale middle
    core = smooth(.24, .40, g)
    c = mix(c, lamp(ramp(smooth(.24, .85, g), (0, 36, 142, 160), (.35, 80, 204, 212), (1, 140, 238, 234))), core)
    return c, h - .0010 * edge, np.where(core > .5, 0.0, r), np.where(core > .5, 1.0, m)


@functools.lru_cache(None)
def laid(name):
    fn = sculpt.field(name).fn()
    return sculpt.head_cracks(fn) if name == 'head' else [project(fn, np.array(x, np.float32), 0, 14)[0] for x in sculpt.SKIN_CRACK]


def arms(p, n):
    q = left(p)
    nq = n * np.where(p[:, :1] < 0, A(-1, 1, 1), 1.0)
    d = np.linalg.norm(q - sculpt.DELT, axis=1)
    lift = .02 * smooth(.13, .07, d) + .05 * smooth(.12, .16, d) + .05 * smooth(-.02, .03, (q - WRIST) @ ARM) - .10 * smooth(.23, .14, q[:, 0]) - .10 * smooth(.3, .9, nq @ PALM) * (q[:, 0] > .3)
    a, r, _ = sculpt.brace_at(q)
    lift = lift - .30 * smooth(.080, .058, np.abs(a)) * (r < .13) * (q[:, 0] > .28) - .30 * shadow(p)                    # (dark against the brace and the shell)
    t, h = skin('arms', p, n, lift)
    for f in FINGERS:                                                                       # knuckles, paler
        k, j, _ = finger(f)
        for c, w in ((k, .020), (j, .013)):
            t = t + .13 * bump(np.linalg.norm(q - c + PALM * FINGERS[f][2], axis=1), w)
    g, halo = veins(p, laid('arms'), .0068)
    return lit(ramp(t, *SKIN), h, F(p, .72), F(p, 0), g, halo)


def legs(p, n):
    t, h = skin('legs', p, n, -.09 - .12 * smooth(.12, .05, p[:, 2]) - .08 * smooth(-.02, .06, p[:, 1]))
    return ramp(t, *SKIN), h, F(p, .76), F(p, 0)


def tail(p, n):
    t, h = skin('tail', p, n, -.22)
    return ramp(t, *SKIN), h, F(p, .74), F(p, 0)


NOSTRIL = A(.0195, 0, .7965)
NOSTRIL[1] = sculpt.face_y(NOSTRIL[0], NOSTRIL[2])


def head(p, n):
    q = left(p)
    x, z = q[:, 0], q[:, 2]
    front = smooth(-.36, -.40, p[:, 1])
    t, h = skin('head', p, n, .06 * smooth(.82, .88, z) - .05 * smooth(-.30, -.24, p[:, 1]) - .05 * smooth(.735, .69, z) - .34 * shadow(p) * smooth(-.30, -.22, p[:, 1]) - .16 * smooth(.700, .665, z)
                - .14 * bump(np.hypot((x - .070) / .052, (z - .806) / .044), .85) * front)
    for (a, ra), (b, rb) in zip(sculpt.BROWS, sculpt.BROWS[1:]):                              # his brows catch the light
        t = t + .035 * smooth(.024, .012, near(q, [a, b])[0]) * smooth(.1, .7, n[:, 2])
    c = ramp(t, *SKIN)
    # the beak: grey between the eyes, horn towards its hook; and the lower jaw, fading out to grey at its sides
    s = -sculpt._outline(p[:, 0], p[:, 2], sculpt.BEAK)
    under = np.interp(x, sculpt.MOUTH_X, sculpt.MOUTH_Z) - z
    grain = .16 * (fbm(p * np.array([95, 95, 24]), 31, 3) - .5) + .12 * (fbm(p * 30, 33, 2) - .5)
    c1, c2, r1, r2, _ = form('head', p, n)
    b = .66 + .10 * n[:, 2] + grain - .60 * c1 - .25 * c2 + .22 * r1 + .20 * bump(x, .0065) * smooth(.80, .765, z) - .16 * smooth(.045, .095, x) - .10 * smooth(.735, .722, z)
    horn = ramp(b, (0, 48, 40, 38), (.25, 98, 88, 76), (.5, 146, 135, 114), (.72, 185, 174, 148), (1, 226, 218, 196))
    slate = ramp(b, (0, 48, 46, 52), (.25, 96, 97, 100), (.5, 140, 143, 145), (.72, 178, 179, 175), (1, 216, 216, 208))
    horn = mix(slate, horn, smooth(.822, .772, z) * (1 - .35 * smooth(.055, .10, x)))
    beak = smooth(-.0006, .0024, s) * front
    c = mix(c, horn, beak)
    jaw = smooth(.002, .008, under) * smooth(.066, .030, x + .55 * np.maximum(0, .715 - z)) * smooth(.664, .685, z) * smooth(-.415, -.455, p[:, 1]) * (1 - beak)
    c = mix(c, ramp(b - .10, (0, 48, 40, 38), (.25, 92, 82, 72), (.5, 139, 128, 109), (.72, 172, 160, 137), (1, 214, 204, 182)), .92 * jaw)
    c = mix(c, C(36, 32, 40), .72 * bump(s + .0016, .0017) * front * smooth(.834, .815, z) * (under < .004))          # the line round the beak
    d, _ = near(q, sculpt.LIPS)
    c = mix(c, C(24, 18, 22), .95 * smooth(.0062, .0036, d))
    c = mix(c, C(222, 210, 184), .38 * bump(d - .0092, .0018) * (under < 0) * front)                                    # and the light along its edge
    for P in (((.031, .868), (.0232, .861), (.0172, .851), (.0148, .840), (.0168, .829)),):                             # the frown's folds, curling round the brows' inner ends
        k = sculpt.seg2(x, z, np.array(P))
        c = mix(c, C(52, 54, 66), .42 * bump(k, .0017) * front)
        c = mix(c, C(190, 197, 202), .28 * bump(k - .0036, .0016) * front)
    for rx, rz in ((.0425, .0318), (.0530, .0424), (.0625, .0520)):                                                     # and between the bags under his eyes
        k = np.abs(np.hypot((x - .070) / rx, (z - .810) / rz) - 1) * rz
        c = mix(c, C(48, 48, 60), .50 * bump(k, .0017) * smooth(.812, .800, z) * front * (1 - beak))
    o = (q - NOSTRIL) / A(.0062, .014, .0090)
    c = mix(c, C(20, 16, 20), .96 * smooth(1.15, .80, np.linalg.norm(o, axis=1)))
    d = np.linalg.norm(q - EYE, axis=1) - EYE_R
    c = mix(c, C(30, 25, 32), .92 * smooth(.0062, .0022, d))                                                             # the dark the eyes sit in
    g, halo = veins(p, laid('head'), .0052)
    r = .70 - .16 * np.maximum(beak, jaw)
    return lit(c, h * (1 - .4 * beak), r, F(p, 0), g, halo * .8)


LOOK_AT = unit(A(.31, -1, -.075))


def eyes(p, n):
    q = left(p)
    d = (q - EYE) / np.linalg.norm(q - EYE, axis=1)[:, None]
    a = np.arccos(np.clip(d @ LOOK_AT, -1, 1))
    up = d[:, 2]
    c = ramp(.95 - .60 * smooth(.55, 1.25, a) - .42 * smooth(.10, .55, up) + .06 * (fbm(p * 90, 2, 2) - .5), (0, 84, 78, 78), (.4, 150, 143, 137), (.7, 204, 199, 189), (1, 236, 232, 223))
    ang = np.arctan2(d @ unit(A(1, 0, 0)), up)
    iris = ramp(.35 + .55 * smooth(.10, .34, a) * smooth(.15, -.25, up) + .20 * (noise(np.stack([ang * 9, a * 12, 0 * a], 1), 3) - .5), (0, 14, 10, 10), (.5, 30, 20, 18), (1, 68, 45, 35))
    c = mix(c, C(22, 14, 15), smooth(.455, .425, a))
    c = mix(c, iris, smooth(.405, .375, a))
    c = mix(c, C(9, 6, 8), smooth(.225, .195, a))
    w = p - EYE * np.where(p[:, :1] < 0, A(-1, 1, 1), 1.0)
    spot = np.arccos(np.clip(w / np.linalg.norm(w, axis=1)[:, None] @ unit(A(-.17, -1, .055)), -1, 1))
    c = mix(c, C(246, 250, 250), smooth(.075, .050, spot))
    return c, F(p, 0), F(p, .18), F(p, 0)


def nails(p, n):
    c1, c2, r1, r2, h = form('nails', p, n)
    hide = np.minimum(sculpt.field('arms').fn()(p.astype(np.float32)), sculpt.field('legs').fn()(p.astype(np.float32)))          # (how far out of the skin)
    t = .52 + .20 * n[:, 2] + .30 * (fbm(p * np.array([70, 70, 70]), 6, 3) - .5) + .10 * np.sin(p[:, 0] * 620 + 4 * fbm(p * 40, 3, 2)) * .6 + .16 * smooth(.004, .020, hide)
    t = t - .62 * smooth(.0040, .0004, hide) - .3 * c1 + .2 * r1
    return ramp(t, *NAIL), h * .5, F(p, .46), F(p, 0)


# =====================================================================================================================
# Shell and chest
# =====================================================================================================================
def unit_(v):
    return v / np.maximum(1e-9, np.linalg.norm(v, axis=1))[:, None]


def _oct(x, y, x0, x1, y0, y1, c):
    a, b, w, v = np.abs(x - (x0 + x1) / 2), np.abs(y - (y0 + y1) / 2), (x1 - x0) / 2, (y1 - y0) / 2
    return np.max([a - w, b - v, (a + b - (w + v - c)) * .7071], 0)


def nine(p):
    """The stencilled 09: 1 where there is paint. Measured in the reference's own pixels, three to one."""
    x = (538 - p[:, 0] / .001058 - 400) * 3 - 190                                           # (from behind, his left is on the left)
    y = (1055 - p[:, 2] / .001058 - 580) * 3 - 160
    j = 4 * (fbm(p * 200, 71, 2) - .5) + 6 * (fbm(p * 80, 72, 2) - .5)
    x, y = x + j, y + j * .7
    o = np.max([_oct(x, y, 0, 200, 0, 307, 30), -_oct(x, y, 64, 138, 55, 252, 14), 7 - np.abs(x - 102)], 0)
    x = x - 235
    hook = np.maximum(_oct(x, y, -60, 136, 194, 226, 0), -999)
    i = np.max([_oct(x, y, 0, 200, 0, 307, 30), -_oct(x, y, 62, 136, 52, 138, 12), -hook, -_oct(x, y, 62, 136, 194, 254, 10), 7 - np.abs(x - 98)], 0)
    d = np.minimum(o, i)
    worn = smooth(.74, .82, fbm(p * 120, 74, 3)) * .7
    return smooth(2.5, -2.5, d) * (1 - worn) * (p[:, 1] > .15)


def shell(p, n):
    u, v, h0 = dome.chart(p)
    m = dome.relief(u, v)
    d = h0 - m['H']
    out = smooth(-.020, -.012, d)
    e, er, band, dh = m['e'], m['er'], m['band'], m['hole']
    blot = .24 * (fbm(p * 11, 81, 3) - .5) + .18 * (fbm(p * 34, 82, 3) - .5)
    # a plate: growth ring on growth ring, each with a dark foot and a lit lip, to a pale worn middle
    ring = np.zeros(len(p))
    for a in dome.RINGS:
        ring = ring + m['worn'] * (.12 * bump(m['ee'] - a - .0036, .0020) - .15 * bump(m['ee'] - a + .0002, .0017))
    brush = .05 * (noise(np.stack([m['ee'] * 190, u * 5, v * 5 + m['cell'] * 3.1], 1), 83) - .5)
    plate = .53 + .22 * smooth(.010, .070, e) + ring + brush - .48 * (1 - smooth(.0004, .0054, e)) - .16 * (1 - smooth(.004, .022, e)) + .18 * bump(e - .0092, .0022)
    side_ = .05 * (noise(np.stack([m['s'] * 26, m['r'] * 200, 0 * u], 1), 84) - .5)
    edge = .60 + side_ - .50 * (1 - smooth(.0004, .0056, er)) + .20 * bump(er - .0108, .0026) - .11 * bump(er - .0195, .0014) + .06 * smooth(.02, .03, er)
    x, rear = np.abs(p[:, 0]), smooth(.05, .15, p[:, 1])
    t = np.where(band > 0, plate, edge) + blot - .02 + .12 * n[:, 2]
    t = t + .11 * smooth(.23, .08, x) * rear * smooth(.86, .70, p[:, 2]) - .12 * smooth(.19, .30, x) * smooth(.66, .50, p[:, 2]) - .09 * smooth(-.08, -.16, p[:, 1])
    c = ramp(t, *HORN)
    c = mix(c, C(66, 52, 40), .16 * smooth(.52, .72, fbm(p * 19, 85, 3)))                                     # grime
    c = mix(c, C(62, 45, 35), .85 * smooth(.25, .70, m['thin']))                                               # the dry cracks
    paint = nine(p)
    c = mix(c, C(56, 46, 40) * (1 + .35 * (fbm(p * 60, 73, 2)[:, None] - .5)), .93 * paint)
    c = mix(c, C(240, 228, 204), .55 * bump(dh - .0035, .0028) * (band > -.01))                                # the pale lip of the break
    # under the shell, and the thickness of it where it is broken
    c = mix(ramp(.20 + .5 * blot + .10 * (noise(p * np.array([20, 20, 240]), 87) - .5), *HORN), c, out)
    inside = smooth(.0015, -.0015, dh)
    wall = smooth(.0025, -.0025, dh) * smooth(-.004, -.010, d) * (d > -.105)
    c = mix(c, mix(ramp(.36 + .30 * (noise(np.stack([d * 520, u * 9, v * 9], 1), 88) - .5), *HORN), C(40, 150, 172), .75 * smooth(-.012, -.038, d)), wall)
    up = (np.einsum('ij,ij->i', n, unit_(p - dome.C0)) > .25) & (d > -.080)
    floor = inside * smooth(-.022, -.034, d) * up
    f = fbm(p * 46, 89, 3)
    c = mix(c, lamp(ramp(.30 + .92 * f, (0, 12, 50, 84), (.4, 24, 108, 156), (.7, 56, 186, 214), (1, 150, 240, 244))), floor)
    r, mt = .74 - .10 * smooth(.6, .9, t), np.zeros(len(p))
    r, mt = np.where(floor > .6, 0.0, r), np.where(floor > .6, 1.0, mt)
    # the split's own cracks: light deep down, the walls dark
    g = m['glow'] * (1 - inside) * out
    c = mix(c, C(28, 56, 66), .90 * smooth(.02, .22, g) * (1 - smooth(.30, .48, g)))
    core = smooth(.34, .52, g)
    c = mix(c, lamp(np.minimum(1, ramp(.34 + .56 * smooth(.35, .95, g), *TEAL) * 1.12)), core)
    r, mt = np.where(core > .5, 0.0, r), np.where(core > .5, 1.0, mt)
    h = np.clip(-d, -.003, .003) * out * (np.abs(d) < .008) + .0006 * (fbm(p * 130, 86, 3) - .5) - .0012 * smooth(.1, .6, m['thin']) - .0002 * paint
    return c, h, r, mt


def plastron(p, n):
    m = sculpt.plate(p)
    c1, c2, r1, r2, h = form('plastron', p, n)
    seam, rim, x = m['seam'], m['rim'], np.abs(p[:, 0])
    t = .76 + .12 * n[:, 2] + .22 * (fbm(p * 12, 91, 3) - .5) + .18 * (fbm(p * 38, 92, 3) - .5) + .08 * smooth(.01, .05, np.minimum(seam, rim))
    t = t - .62 * (1 - smooth(.0003, .0026, seam)) - .20 * (1 - smooth(.002, .030, seam)) + .26 * bump(seam - .0056, .0018) - .40 * (1 - smooth(.0, .005, rim)) + .24 * bump(rim - .0085, .0022)
    t = t - .44 * (1 - smooth(.0003, .0015, m['hair'])) + .16 * bump(m['hair'] - .0026, .0011) - .13 * smooth(.12, .23, x) - .10 * smooth(.44, .34, p[:, 2]) - .12 * smooth(.64, .69, p[:, 2]) * smooth(.10, .04, x)
    t = t - .20 * c2 + .10 * r1
    c = ramp(t, *HORN)
    c = mix(c, C(74, 58, 44), .14 * smooth(.52, .72, fbm(p * 21, 93, 3)))
    g = np.clip(m['glow'] * 1.7, 0, 1)
    around = np.min([sculpt.seg2(p[:, 0], p[:, 2], P) for P, _ in sculpt.FISSURE], 0)
    return lit(c, h * .8 - .0011 * (1 - smooth(.0004, .0022, m['hair'])) + .0005 * (fbm(p * 130, 94, 3) - .5), F(p, .72), F(p, 0), g, .4 * bump(around, .013) * (p[:, 1] < -.1))


def bridge(p, n):
    c1, c2, r1, r2, h = form('bridge', p, n)
    t = .42 + .10 * n[:, 2] - .18 * shadow(p) + .26 * (fbm(p * 13, 95, 3) - .5) + .16 * (fbm(p * 40, 96, 3) - .5) - .55 * c1 - .30 * c2 + .25 * r1
    return ramp(t, *HORN), h, F(p, .76), F(p, 0)


# =====================================================================================================================
# Cloth and metal
# =====================================================================================================================
def shorts(p, n):
    c1, c2, r1, r2, h = form('shorts', p, n)
    inner = smooth(-.0030, -.0050, sculpt.shorts_fn(p))
    he = p[:, 2] - sculpt.hem(p)
    weave = np.sin(p[:, 2] * 2100) * np.sin((p[:, 0] + p[:, 1]) * 2100)
    t = .17 + .20 * n[:, 2] - .10 * smooth(.20, .27, np.abs(p[:, 0])) - .10 * shadow(p) + .22 * (fbm(p * 14, 101, 3) - .5) + .16 * (fbm(p * 50, 102, 3) - .5) + .02 * weave - .5 * c1 - .3 * c2 + .42 * r1 + .28 * r2
    thread = noise(np.stack([np.arctan2(p[:, 1], np.abs(p[:, 0]) - .196) * 70, he * 60, 0 * he], 1), 103)
    trim = smooth(.0048, .0030, he)
    t = t + smooth(.014, .003, he) * (.04 + .24 * (thread - .4)) - .20 * bump(he - .0085, .0030)
    f = p[:, 1] < -.05
    x, z = p[:, 0], p[:, 2]
    dash = (np.sin(z * 900) > -.2)
    t = t - .30 * bump(x - .004, .0016) * f * (z > .16) * (z < .305) + .16 * bump(np.abs(x - .014) - .0, .0012) * f * dash * (z > .2) * (z < .30)
    flap = np.maximum(np.abs(x - .022) - .017, np.abs(z - .272) - .026)
    t = t - .30 * bump(flap, .0014) * f + .15 * bump(flap + .0042, .0010) * f * (np.sin((x + z) * 900) > -.2)
    c = ramp(t, *CLOTH)
    c = mix(c, C(88, 82, 68), .34 * smooth(.50, .72, fbm(p * 16, 104, 3)) * smooth(.30, .18, z))                # dust, low down
    c = mix(c, C(92, 86, 74) * (.86 + .4 * (thread[:, None] - .5)), .62 * trim * smooth(.0008, .0020, he))      # the torn edge, paler, dark at the very rim
    return mix(c, C(17, 16, 20), .8 * inner), h * .6 + .00015 * weave, F(p, .92), F(p, 0)


def strap(p, n, rand):
    a = np.arctan2(p[:, 0], -(p[:, 1] + .03))
    w = (p[:, 2] - sculpt.belt_z(a)) / (.0245 + .0080 * smooth(.7, 1.3, np.abs(a)))
    belt = (np.abs(w) < 1.15) & (np.linalg.norm(p - KNOT, axis=1) > .045)
    fib = noise(np.stack([a * 9, p[:, 2] * 620, 0 * a], 1), 111)
    fib2 = noise(np.stack([p[:, 0] * 420, p[:, 2] * 60, p[:, 1] * 60], 1), 112)
    t = .44 + .18 * n[:, 2] + .34 * (fbm(p * 22, 113, 3) - .5) + np.where(belt, .13 * (fib - .5), .13 * (fib2 - .5))
    lip = bump(rand - .0034, .0017) * (.55 + .8 * noise(p * 46, 118))                       # worn light along its edges, dark at the very rim and just inside
    t = t + .50 * lip - .22 * (1 - smooth(.0004, .0018, rand)) - .16 * bump(rand - .0078, .0024)
    k = noise(np.stack([a * 5, p[:, 2] * 150, 0 * a], 1), 119)                                # a few dry splits along it
    t = t - np.where(belt, .30 * smooth(.040, .012, np.abs(k - .5)) * smooth(.50, .64, fbm(np.stack([a * 6, 0 * a, 0 * a], 1), 120, 2)), 0)
    t = t + .10 * smooth(-.2, -.8, n[:, 1]) - .10 * smooth(.62, .75, fbm(p * 70, 114, 2))
    return ramp(t, *HIDE), .0007 * (np.where(belt, fib, fib2) - .5), F(p, .86), F(p, 0)


def stitch(p, n, rand):
    t = .44 + .30 * n[:, 2] + .3 * (noise(p * np.array([260, 260, 260]), 115) - .5) + .30 * bump(rand - .0014, .0009)
    return ramp(t, *HIDE), .0008 * (noise(p * 300, 116) - .5), F(p, .9), F(p, 0)


def _round(a, deg):
    return (a - np.radians(deg) + np.pi) % (2 * np.pi) - np.pi


def brace(p, n):
    q = left(p)
    nq = n * np.where(p[:, :1] < 0, A(-1, 1, 1), 1.0)
    c1, c2, r1, r2, h = form('brace', q, nq)
    t0, r0, a = sculpt.brace_at(q)
    dent = fbm(q * 34, 121, 3)
    t = .235 + .14 * n[:, 2] + .15 * bump(t0 + .008, .030) + .11 * smooth(.55, .98, nq @ unit(A(.25, -.92, .28))) + .22 * (dent - .5) + .16 * (fbm(q * 95, 122, 3) - .5) + .34 * r1 + .16 * r2 - .45 * c1 - .25 * c2
    t = t + .34 * smooth(.0525, .0545, np.abs(t0)) * (.45 + .9 * noise(np.stack([a * 7, t0 * 20, 0 * a], 1), 127)) - .07 * bump(np.abs(t0) - .0490, .0022)          # its worn edge
    cut = smooth(.80, .84, noise(np.stack([a * 5 + t0 * 30, t0 * 90 - a * 9, 0 * a], 1), 123))
    t = t - .04 * cut
    for deg, sg, w, hh in sculpt._nick:                                                     # a crack runs in from each chip
        s = sculpt.BR_H - t0 * sg
        x = _round(a, deg) * .108 + .0035 * np.sin(s * 420 + deg) + .25 * (s - hh) * np.sin(deg)
        on = smooth(hh * 3.6, hh * 2.0, s) * smooth(hh * .6, hh * .9, s)
        t = t - .55 * on * bump(x, .0013) + .18 * on * bump(x - .0024, .0010)
    for deg, z in sculpt.GEMS:                                                              # soot round each setting, light on its lower lip
        dd = np.abs(_round(a, deg)) * .110 * 1.12 + np.abs(t0 - z) * .84
        t = t - .80 * bump(dd - .0262, .0034) * (r0 > .1) + .10 * bump(dd - .0316, .0016) * (r0 > .1)
    for deg, k in sculpt.STUDS:
        x = _round(a, deg) * .108
        dd = np.abs(x) * 1.14 + np.abs(t0) if k == 'square' else np.hypot(x, t0) * 1.35
        t = t - .60 * bump(dd - (.0242 if k == 'square' else .0230), .0032) * (r0 > .1)
    t = t - .30 * smooth(.095, .091, r0)
    c = ramp(t, *STEEL)
    c = mix(c, C(96, 74, 58), .20 * smooth(.56, .74, fbm(q * 24, 124, 3)))                 # rust, thin
    return c, h * .7 - .0004 * cut + .0008 * (dent - .5), np.clip(.52 - .2 * r1, .3, .6), F(p, .55)


def stud(p, n, edge):
    t = .50 + .26 * n[:, 2] - .10 * n[:, 1] + .26 * (fbm(p * 90, 125, 3) - .5) + .34 * bump(edge, .0013)
    return ramp(t, *STEEL), F(p, 0), F(p, .44), F(p, .55)


def gem(p, n, edge):
    q = left(p)
    t0, r0, a = sculpt.brace_at(q)
    ds = np.stack([np.abs(_round(a, deg)) + np.abs(t0 - z) * 4 for deg, z in sculpt.GEMS], 1)
    i = ds.argmin(1)
    g = np.array(sculpt.GEMS)[i]
    s = (a - np.radians(g[:, 0]) + np.pi) % (2 * np.pi) - np.pi
    low = t0 > g[:, 1]
    left_ = s * np.where(p[:, 0] < 0, -1, 1) < 0                                            # (the side the light is on, seen from the front)
    t = np.where(low, np.where(left_, .26, .04), np.where(left_, .74, .42))
    t = t + .16 * (fbm(p * 70, 126, 2) - .5) + .10 * smooth(0, .03, np.abs(s) * .11 + np.abs(t0 - g[:, 1]))
    c = ramp(t, (0, 20, 88, 106), (.3, 36, 128, 144), (.6, 74, 180, 188), (1, 140, 222, 220))
    c = mix(c, C(206, 248, 244), .75 * bump(edge, .0010) * smooth(.030, .024, np.abs(s) * .110 * 1.25 + np.abs(t0 - g[:, 1])))
    return lamp(c), F(p, 0), F(p, 0.0), F(p, 1.0)


LIGHT = unit(A(-.15, -.10, 1))
BIG = (0, 52, 66, 166), (.20, 46, 94, 184), (.42, 44, 136, 190), (.60, 48, 176, 178), (.78, 84, 212, 158), (1, 146, 242, 186)
SMALL = (0, 18, 100, 140), (.28, 36, 146, 178), (.55, 74, 196, 208), (1, 160, 242, 232)


def crystal(p, n):
    best, who = np.full(len(p), 9.0), np.zeros(len(p), int)
    ls = crystals.all_()
    for k, x in enumerate(ls):
        d = np.abs(np.max(x.local(p) @ x.N.T - x.D, 1)) * x.r
        who, best = np.where(d < best, k, who), np.minimum(best, d)
    c = np.zeros((len(p), 3))
    for k in np.unique(who):
        j = np.nonzero(who == k)[0]
        x, q = ls[k], p[j]
        i, _, e, s = x.face(q)
        s = np.clip((s - x.shown) / (1 - x.shown), 0, 1)
        nw = x.N[i] @ x.R.T
        big = x.r > .019 and x.group.startswith('crystal_') and x.group in crystals.GROWN
        tone = ((i * 7 + x.seed * 3) * .618) % 1 - .5
        cloud = fbm(q * (26 if big else 80), 131 + k, 3) - .5
        streak = noise(np.stack([(q @ x.z) * 24, (q @ x.R[:, 0]) * 150, (q @ x.R[:, 1]) * 150], 1), 133) - .5
        tip = i % 2 == 1                                                                    # (the six slanting faces of the point)
        t = (1.06 * s + .05 if big else s) + .22 * cloud + .10 * streak + (.10 * tip if big else .16 * tip + .10)
        a = ramp(t, *(BIG if big else SMALL))
        a = a * ((1.03 if big else 1.0) + .22 * (nw @ LIGHT) + (.36 if big else .24) * tone)[:, None]
        a = mix(a, C(176, 250, 214) if big else C(196, 250, 244), .26 * tip * smooth(-.2, .8, nw @ LIGHT) + .16 * smooth(.10, .32, cloud) + .16 * smooth(.24, .42, streak))
        a = mix(a, C(70, 212, 236), .45 * smooth(.16, .0, s) * (x.group != 'crystal_brow'))                    # lit from the root
        w = np.clip(x.r * .040, .0005, .0016)
        a = mix(a, C(214, 254, 238), .72 * bump(e, w))
        a = mix(a, C(20, 78, 128), .16 * bump(e - w * 3.2, w * 1.4))
        c[j] = a
    return lamp(c), F(p, 0), F(p, 0.0), F(p, 1.0)


PAINT = dict(head=head, arms=arms, legs=legs, tail=tail, shell=shell, plastron=plastron, bridge=bridge, shorts=shorts, nails=nails, brace=brace, stud=stud, gem=gem, strap=strap, stitch=stitch, eyes=eyes, crystal=crystal)
