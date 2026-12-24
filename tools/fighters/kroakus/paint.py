"""Kroakus's painted surface: for points on a part, their colour (sRGB 0..1), height (metres), roughness and metal."""
import numpy as np

from anatomy import *
from sdf import cone, fbm, noise, smooth
import sculpt

C = lambda *c: np.array(c, float) / 255
mix = lambda a, b, t: a + (b - a) * np.clip(np.asarray(t, float), 0, 1)[:, None]
FLAT = dict(body=C(176, 200, 34), band=C(200, 74, 26), scarf=C(200, 74, 26), tunic=C(22, 92, 58), pants=C(56, 54, 56), wraps=C(238, 212, 176), sash=C(50, 48, 52), skirt=C(24, 100, 62),
            eyes=C(250, 248, 240), plate=C(226, 172, 104), leather=C(58, 84, 58), gold=C(190, 126, 62), sheath=C(44, 78, 52), grip=C(206, 84, 30), kunai=C(150, 160, 160), chain=C(140, 140, 140),
            blade=C(20, 96, 58), frame=C(190, 126, 62), ring=C(44, 44, 50))
LIGHTS = ('glow_none', (0, 0, 0), 0.0, 0.0), ('glow_none2', (0, 0, 0), 0.0, 0.0)          # (he carries no lamps)
left = lambda p: p * np.where(p[:, :1] < 0, A(-1, 1, 1), 1.0)
Z = lambda p: np.zeros(len(p))
F = lambda p, v: np.full(len(p), float(v))

LIME, SUN, MOSS, LEAF = C(172, 201, 30), C(214, 226, 66), C(112, 146, 14), C(142, 176, 20)
BELLY, BELLY_LO, BELLY_HI = C(246, 188, 86), C(222, 140, 54), C(255, 216, 128)


def body(p, n):
    q = left(p)
    g = fbm(p * 16, 3, 3)
    fine = fbm(p * 90, 7, 2)
    c = mix(LEAF, LIME, smooth(0.30, 0.62, g))
    c = mix(c, SUN, 0.75 * smooth(0.0, 0.95, n[:, 2]) + 0.15 * (fine - 0.5))
    c = mix(c, MOSS, 0.65 * smooth(-0.15, -0.9, n[:, 2]))
    head = p[:, 2] > 0.76
    spots = smooth(0.66, 0.72, noise(p * 46 + 3, 19)) * smooth(0.0, 0.10, p[:, 1] + 0.06)            # darker moles, off his face
    c = mix(c, MOSS, 0.45 * spots)
    # the face: sunny round the eyes and nose, a yellow chin under the mouth's line
    fr = smooth(0.02, -0.06, p[:, 1])
    line = np.interp(q[:, 0], sculpt.MOUTH_X, sculpt.MOUTH_Z)
    c = mix(c, C(226, 228, 60), head * fr * 0.60 * np.exp(-((p[:, 2] - 0.862) / 0.026) ** 2) * smooth(0.13, 0.05, q[:, 0]))
    lip = head * fr * smooth(0.013, 0.004, p[:, 2] - line) * smooth(0.126, 0.110, q[:, 0])
    chin = head * smooth(0.05, -0.03, p[:, 1] + 0.3 * np.maximum(0, q[:, 0] - 0.11)) * smooth(0.0015, -0.0015, p[:, 2] - line)
    b = mix(BELLY_LO, BELLY, smooth(0.775, 0.812, p[:, 2] + 0.01 * (g - 0.5)))
    b = mix(b, BELLY_HI, 0.55 * smooth(0.0, 0.8, n[:, 2]) + 0.25 * smooth(0.55, 0.8, g))
    c = mix(c, b, np.maximum(0.55 * lip, chin))
    d = np.full(len(p), 9.0)
    for a, e in zip(sculpt.MOUTH, sculpt.MOUTH[1:]):
        d = np.minimum(d, cone(a, e, 0, 0)(q.astype(np.float32)))
    c = mix(c, C(96, 52, 20), head * smooth(0.0068, 0.0040, d) * 0.92)
    e = np.linalg.norm((q - EYE) / A(0.046, 0.06, 0.034), axis=1)
    c = mix(c, C(104, 128, 14), head * smooth(1.10, 0.80, e) * 0.75)                                    # the eye's own shadow
    nos = np.linalg.norm((q - A(0.0180, sculpt.face_y(0.018, 0.861), 0.8620)) / A(0.0062, 0.012, 0.0050), axis=1)
    c = mix(c, C(84, 88, 12), head * smooth(1.15, 0.7, nos))
    # webs and soles
    foot = (p[:, 2] < 0.075) & (q[:, 0] > 0.1)
    k = np.full(len(p), 9.0)
    for a, t in TOES:
        k = np.minimum(k, cone(a, t, 0.0160, 0.0180)(q.astype(np.float32)))
    web = foot * smooth(0.0035, 0.0075, np.minimum(k, np.min([np.linalg.norm(q - t, axis=1) for _, t in TOES], 0) - 0.030)) * smooth(-0.045, -0.062, p[:, 1])
    c = mix(c, C(246, 176, 60), web * 0.9)
    u = (q - WRIST) @ ARM
    palm = smooth(0.35, 0.8, n @ PALM * 0 + (n * np.where(p[:, :1] < 0, A(-1, 1, 1), 1.0)) @ PALM) * (q[:, 0] > 0.27) * (u > 0.0) * (p[:, 2] < 0.52)
    c = mix(c, C(232, 210, 84), palm * 0.55)
    pad = np.min([np.linalg.norm(q - finger(f)[2], axis=1) for f in FINGERS] + [np.linalg.norm(q - THUMB[2], axis=1)] + [np.linalg.norm(q - t, axis=1) for _, t in TOES], 0)
    c = mix(c, SUN, 0.55 * smooth(0.032, 0.016, pad))
    bump = 0.0004 * smooth(0.60, 0.75, noise(p * 150, 23)) * (1 - chin) + 0.0008 * (g - 0.5)
    return c, bump, 0.46 + 0.10 * (fine - 0.5), Z(p)


def eyes(p, n):
    s = np.where(p[:, 0] < 0, -1.0, 1.0)
    d = left(p) - EYE
    d /= np.linalg.norm(d, axis=1, keepdims=True)
    gz = unit(A(0.02, -1, -0.10))
    a = np.degrees(np.arccos(np.clip(d @ gz, -1, 1)))
    c = mix(np.tile(C(252, 248, 238), (len(p), 1)), C(214, 206, 180), smooth(36, 64, a))
    an = np.arctan2(d[:, 2], d[:, 0])
    ir = mix(C(196, 104, 32), C(122, 56, 18), smooth(17, 29, a + 1.6 * np.sin(an * 19)))
    ir = mix(ir, C(232, 150, 60), 0.8 * smooth(0.0, -0.35, d[:, 2] + 0.1) * smooth(24, 17, a))
    ir = mix(ir, C(70, 32, 14), smooth(0.02, 0.30, d[:, 2]) * 0.55)
    c = mix(c, ir, smooth(31.5, 30.0, a))
    c = mix(c, C(48, 22, 12), smooth(27.6, 29.4, a) * smooth(32.2, 30.8, a))
    c = mix(c, C(14, 9, 8), smooth(15.4, 14.0, a))
    for x, z, r in ((-0.20, 0.16, 6.2), (0.17, -0.22, 2.8)):
        g = unit(A(x, -1, z))
        w = np.degrees(np.arccos(np.clip((d * np.stack([g[0] * s, F(p, g[1]), F(p, g[2])], 1)).sum(1) / np.linalg.norm(g), -1, 1)))
        c = mix(c, C(255, 255, 255), smooth(r, r - 1.4, w))
    return c, Z(p), F(p, 0.12), Z(p)


def cloth(lo, md, hi, weave=1500, spot=18, rough=0.92, amp=0.00016):
    def fn(p, n):
        g = fbm(p * spot, 31, 3)
        th = 0.5 + 0.25 * np.sin((p[:, 0] + 0.7 * p[:, 1]) * weave) + 0.25 * np.sin((p[:, 2] + 0.3 * p[:, 1]) * weave)
        c = mix(lo, md, smooth(0.24, 0.56, g + 0.10 * (th - 0.5)))
        c = mix(c, hi, 0.55 * smooth(0.55, 0.85, g) + 0.35 * smooth(0.1, 0.95, n[:, 2]))
        return c, th * amp + g * 0.0012, F(p, rough), Z(p)
    return fn


band = cloth(C(168, 58, 12), C(214, 88, 24), C(242, 130, 54))
scarf = cloth(C(160, 54, 12), C(208, 82, 22), C(238, 122, 50))
green = cloth(C(10, 66, 42), C(18, 92, 58), C(36, 124, 80))
black = cloth(C(34, 32, 36), C(54, 51, 55), C(86, 82, 86))
TRIM = C(44, 136, 88)


def edged(c, h, d, w, dark=C(6, 44, 28)):
    """A sewn trim along an edge: lighter cloth, w wide, its seam and stitches."""
    k = smooth(w, w - 0.0012, d)
    c = mix(c, TRIM * (0.92 + 0.16 * 0.5), 0.80 * k)
    s = np.exp(-((d - w) / 0.0011) ** 2)
    return mix(c, dark, 0.80 * s), h + 0.0009 * k - 0.0010 * s


def tunic(p, n):
    c, h, r, m = green(p, n)
    o, u = sculpt.lapel(p)
    fr = (p[:, 1] < -0.02) & (np.abs(p[:, 0]) < 0.12)
    c2, h2 = edged(c, h, np.where(o > -0.0005, o, 9), 0.0125)
    c = np.where(fr[:, None], c2, c)
    h = np.where(fr, h2, h)
    c = mix(c, C(6, 44, 28), fr * np.exp(-(o / 0.0014) ** 2) * 0.9)
    inside = fr & (o < -0.001) & (u < 0.0)                                         # what shows in the V: an undershirt
    c = mix(c, C(12, 58, 40), inside * 0.8)
    c = mix(c, C(6, 44, 28), fr * (o < -0.002) * np.exp(-(u / 0.0014) ** 2) * 0.8)
    back = (p[:, 1] > 0.05) * np.exp(-(p[:, 0] / 0.0013) ** 2)                      # the back seam
    c = mix(c, C(6, 44, 28), 0.7 * back)
    return c, h - 0.0008 * back, r, m


def skirt(p, n):
    c, h, r, m = green(p, n)
    deg = np.degrees(np.arctan2(p[:, 0] / 0.17, -p[:, 1] / 0.13)) % 360
    k = 0.72 + 0.28 * ((np.abs((deg + 180) % 360 - 180) > 60) | (np.abs((deg + 180) % 360 - 180) < 3))
    c, h = edged(c, h, (p[:, 2] - hem(deg)) * k, 0.0125)
    a = (deg + 180) % 360 - 180
    seam = np.exp(-(np.where(np.abs(a) < 40, a - 0.2, 9) / 0.55) ** 2) + np.exp(-((deg - 180) / 0.55) ** 2)
    c = mix(c, C(6, 44, 28), 0.75 * seam)
    inner = (n[:, 0] * p[:, 0] + n[:, 1] * p[:, 1]) < 0                              # its lining is darker
    return mix(c, C(8, 48, 32), 0.6 * inner), h - 0.0008 * seam, r, m


def wraps(p, n):
    q = left(p)
    t = sculpt.wrap_turn(q) % 1
    g = fbm(p * 30, 41, 3)
    c = mix(C(206, 170, 128), C(240, 214, 176), smooth(0.25, 0.6, g))
    c = mix(c, C(255, 238, 210), 0.6 * smooth(0.55, 0.12, t) * smooth(0.02, 0.10, t))
    seam = np.exp(-(np.minimum(t, 1 - t) / 0.055) ** 2)
    c = mix(c, C(136, 98, 66), 0.75 * seam)
    th = np.sin(p[:, 2] * 2400) * 0.5 + 0.5
    return c, 0.00014 * th + 0.0008 * g - 0.0012 * seam, F(p, 0.94), Z(p)


def leather(p, n):
    g = fbm(p * 34, 61, 3)
    c = mix(C(36, 56, 40), C(58, 86, 60), smooth(0.25, 0.62, g))
    c = mix(c, C(92, 120, 84), 0.45 * smooth(0.62, 0.86, fbm(p * 95, 63, 2)) + 0.20 * smooth(0.3, 0.9, n[:, 2]))
    return c, 0.0012 * (g - 0.5) + 0.0005 * fbm(p * 260, 65, 1), 0.58 + 0.16 * (g - 0.5), Z(p)


def metal(lo, md, hi, rough=0.36, met=0.35, sc=60):
    def fn(p, n):
        g = fbm(p * sc, 71, 3)
        c = mix(lo, md, smooth(0.25, 0.60, g))
        c = mix(c, hi, 0.50 * smooth(0.0, 0.95, n[:, 2]) + 0.35 * smooth(0.58, 0.85, g))
        nick = smooth(0.70, 0.75, noise(p * np.array([210, 210, 330]), 73))
        return mix(c, lo * 0.7, 0.35 * nick), 0.0006 * (g - 0.5) - 0.0004 * nick, rough + 0.2 * (g - 0.5), F(p, met)
    return fn


gold = metal(C(162, 98, 44), C(204, 138, 70), C(248, 198, 124), sc=30)
steel = metal(C(84, 92, 96), C(150, 160, 162), C(226, 234, 232), 0.30, 0.45)


def grip(p, n):
    c, h, r, m = cloth(C(166, 50, 14), C(212, 82, 28), C(240, 124, 56), spot=60)(p, n)
    x = np.sin(p[:, 2] * 620 + p[:, 0] * 420) * np.sin(p[:, 2] * 620 - p[:, 0] * 420)
    return mix(c, C(96, 28, 10), 0.6 * smooth(0.25, 0.7, x)), h - 0.0006 * smooth(0.2, 0.7, x), r, m


def near(q, L):
    """Distance to a line of points, and how far along it (in points)."""
    i = np.concatenate([np.linalg.norm(c[:, None] - L[None], axis=2).argmin(1) for c in np.array_split(q, max(1, len(q) // 20000))])
    best, at = np.full(len(q), 9.0), np.zeros(len(q))
    for k in (np.maximum(i - 1, 0), np.minimum(i, len(L) - 2)):
        a, e = L[k], L[k + 1] - L[k]
        t = np.clip(((q - a) * e).sum(1) / np.maximum(1e-12, (e * e).sum(1)), 0, 1)
        d = np.linalg.norm(q - a - t[:, None] * e, axis=1)
        s = d < best
        best[s], at[s] = d[s], (k + t)[s]
    return best, at


def blade(p, n):
    q = sculpt.flat_frame(p)
    a = np.degrees(np.arctan2(q[:, 2], q[:, 0]))
    k = np.floor(((a - 35) % 360) / 120)                                       # (each blade's from 35 to 155 degrees)
    th = np.radians(-120 * k)
    q = np.stack([q[:, 0] * np.cos(th) - q[:, 2] * np.sin(th), q[:, 1], q[:, 0] * np.sin(th) + q[:, 2] * np.cos(th)], 1)
    O, I = OUTLINE
    dO, j = near(q[:, [0, 2]], O)
    dI, _ = near(q[:, [0, 2]], I)
    f = dO / np.maximum(1e-6, dO + dI)
    along = j / len(O)
    st = fbm(np.stack([q[:, 0] * 14, q[:, 2] * 14, k * 7], 1), 81, 2)
    gl = fbm(p * 14, 83, 3)
    c = mix(C(6, 56, 34), C(18, 104, 62), smooth(0.25, 0.70, gl))
    c = mix(c, C(48, 146, 92), 0.55 * smooth(0.55, 0.58, f) + 0.25 * smooth(0.55, 0.95, st))           # past the ridge: the lit face
    fac = np.floor(along * 5 + 0.9 * f)                                                                # flat cuts across the blade
    c = c * (0.90 + 0.20 * ((fac % 2) == 0))[:, None]
    c = mix(c, C(120, 206, 156), 0.55 * np.exp(-((f - 0.56) / 0.012) ** 2))
    w = 0.026 * np.interp(along, [0, 0.25, 0.8, 1], [0.7, 1, 0.9, 0.5])
    ed = smooth(w, w - 0.0025, dO)
    s = mix(C(150, 186, 160), C(228, 242, 226), smooth(0.2, 0.9, st * 0.4 + 0.6 * (1 - dO / 0.03)))
    c = mix(c, s, ed)
    c = mix(c, C(196, 232, 204), 0.7 * np.exp(-((dO - w) / 0.0013) ** 2))
    c = mix(c, C(150, 214, 172), 0.55 * smooth(0.0035, 0.0010, dI))
    return c, 0.0002 * (st - 0.5), 0.30 + 0.12 * (gl - 0.5), F(p, 0.25)


_o, _i = np.linspace(0, 1, len(sculpt.OUT)), np.linspace(0, 1, 160)
OUTLINE = [np.stack([np.interp(_i, _o, P[:, 0]), np.interp(_i, _o, P[:, 1])], 1) * sculpt.PX for P in (sculpt.OUT, sculpt.INN)]


def frame_(p, n):
    c, h, r, m = gold(p, n)
    q = sculpt.flat_frame(p)
    d, rr = sculpt.frame2d(q)
    an = np.arctan2(q[:, 2], q[:, 0])
    pts = smooth(0.108, 0.114, rr) * smooth(-0.009, -0.013, d)
    a3 = (an - np.pi / 2 + np.pi / 3) % (2 * np.pi / 3) - np.pi / 3
    ln = pts * np.maximum(np.exp(-((d + 0.0165) / 0.0011) ** 2), np.exp(-((np.abs(a3) - 0.055) * rr / 0.0012) ** 2) * smooth(0.112, 0.118, rr))   # engraved lines in the points
    c = mix(c, C(118, 66, 28), 0.55 * pts)
    c = mix(c, C(226, 164, 90), 0.75 * ln)
    ticks = smooth(0.70, 0.95, np.cos(an * 36)) * smooth(0.0880, 0.0900, rr) * smooth(0.0990, 0.0970, rr)
    c = mix(c, C(104, 56, 24), 0.55 * ticks)
    return c, h + 0.0014 * ln - 0.0008 * ticks, r, m


def plate(p, n):
    c, h, r, m = metal(C(176, 118, 60), C(228, 178, 112), C(252, 216, 158), 0.42, 0.2, 40)(p, n)
    e = np.maximum(np.abs(p[:, 0]) - 0.0315, np.abs(p[:, 2] - 0.950) - 0.0150)
    return mix(c, C(150, 92, 44), 0.7 * np.exp(-(e / 0.0010) ** 2)), h - 0.0007 * np.exp(-(e / 0.0012) ** 2), r, m


PAINT = {'body': body, 'eyes': eyes, 'band': band, 'scarf': scarf, 'tunic': tunic, 'skirt': skirt, 'pants': black, 'sash': black, 'wraps': wraps, 'leather': leather, 'sheath': leather,
         'gold': gold, 'grip': grip, 'kunai': steel, 'chain': metal(C(66, 70, 76), C(120, 126, 132), C(200, 206, 210), 0.34, 0.45), 'blade': blade, 'frame': frame_, 'plate': plate,
         'ring': metal(C(24, 24, 28), C(46, 46, 52), C(88, 90, 98), 0.45, 0.3)}
