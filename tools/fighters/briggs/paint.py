"""Briggs's painted surface: for points on a part, their colour (sRGB 0..1), height (metres), roughness and metal."""
import numpy as np

import gadgets
import sculpt
from anatomy import *
from pelage import strands
from sdf import cone, fbm, noise, smooth

C = lambda *c: np.array(c, float) / 255
mix = lambda a, b, t: a + (b - a) * np.clip(np.asarray(t, float), 0, 1)[:, None]
FLAT = dict(head=C(52, 44, 56), fur=C(52, 44, 58), suit=C(44, 38, 52), scarf=C(176, 28, 50), helmet=C(140, 52, 58), leather=C(124, 72, 52), boot=C(92, 80, 84), glass=C(255, 190, 40), claw=C(236, 206, 166),
            stone=C(82, 72, 80), gold=C(220, 160, 50), steel=C(170, 150, 150), eyes=C(250, 248, 240), lampglass=C(255, 200, 60), dark=C(80, 66, 74), beam=C(120, 90, 30), crate=C(84, 70, 76), ore=C(100, 82, 76), kneestone=C(90, 80, 86))
LIGHTS = ('glow_none', (0, 0, 0), 0.0, 0.0), ('glow_beam', (1.0, 0.80, 0.42), 0.5, 1.0)          # (his headlamp's beam)
left = lambda p: p * np.where(p[:, :1] < 0, A(-1, 1, 1), 1.0)
Z = lambda p: np.zeros(len(p))
F = lambda p, v: np.full(len(p), float(v))
line = lambda d, w: np.exp(-(d / w) ** 2)

def chips(p, sc, seed):
    """A few short scratches, 0..1."""
    return smooth(0.80, 0.84, noise(p * np.array([sc, sc, sc * 0.35]) + 1.7 * p[:, [2, 0, 1]] * sc * 0.3, seed)) * smooth(0.50, 0.62, noise(p * 14, seed + 1))


# --- fur ----------------------------------------------------------------------------------------------------------
_HEAD = [((0, -0.06, 0.88), (0, 0.10, 0.80), 0.13), ((0.10, -0.08, 0.80), (0.15, 0.06, 0.70), 0.05), ((-0.10, -0.08, 0.80), (-0.15, 0.06, 0.70), 0.05)]
_ARM = [seg for m in (A(1, 1, 1), MIRROR) for seg in ((tuple(SHOULDER * m), tuple(ELBOW * m), 0.10), (tuple(ELBOW * m), tuple(WRIST * m), 0.09), (tuple(WRIST * m), tuple((WRIST + ARM * 0.08) * m), 0.07))]
DEEP, FUR, SHEEN = C(26, 21, 31), C(52, 43, 57), C(98, 82, 104)


def furry(p, n, flow, scale=0.8):
    st, cl, wd = strands(p.astype(np.float32), flow, scale)
    tone = 0.45 * st + 0.45 * cl + 0.34 * (wd - 0.4)
    c = mix(DEEP, FUR, smooth(0.10, 0.52, tone))
    c = mix(c, SHEEN, 0.55 * smooth(0.55, 0.95, tone) + 0.42 * smooth(0.25, 1.0, n[:, 2]) * smooth(0.3, 0.7, tone))
    return c, (st - 0.5) * 0.0008 + (cl - 0.5) * 0.0024, F(p, 0.84), Z(p)


def fur(p, n):
    c, h, r, m = furry(p, n, _ARM)
    q = left(p)
    u = (q - WRIST) @ ARM
    nq = n * np.where(p[:, :1] < 0, A(-1, 1, 1), 1.0)
    face = nq @ PALM
    # bare skin from the knuckles on and all over the palm, as a mole's: the hand stands out from the arm
    rag = 0.050 * (noise(np.stack([(q - WRIST) @ FWD * 120, (q - WRIST) @ PALM * 120, u * 16], 1), 7) - 0.5)          # (hair by hair)
    pad = smooth(0.016, 0.034, u + 0.050 * smooth(0.1, 0.6, face) + rag) * (q[:, 0] > 0.3) * (q[:, 2] < 0.46)
    g = fbm(p * 45, 9, 3)
    skin = mix(C(128, 76, 80), C(170, 108, 102), smooth(0.25, 0.70, g))
    skin = mix(skin, C(214, 154, 138), 0.40 * smooth(0.1, 0.95, n[:, 2]) + 0.20 * smooth(0.55, 0.85, g))
    skin = mix(skin, C(112, 56, 68), 0.45 * smooth(0.2, 0.9, face) * smooth(0.45, 0.70, fbm(p * 28, 11, 2)))
    c = mix(c, C(24, 18, 28), 0.45 * smooth(-0.020, -0.002, u) * (q[:, 0] > 0.3) * (q[:, 2] < 0.46))
    c = mix(c, skin, pad)
    k = np.min([np.abs((q - finger(f)[1]) @ unit(finger(f)[1] - finger(f)[0]) - 0.040) + 9 * (np.linalg.norm(q - finger(f)[1], axis=1) > 0.09) for f in FINGERS], 0)
    c = mix(c, C(74, 32, 42), 0.6 * smooth(0.014, 0.0, k))                                       # the dark where a claw leaves its skin
    return c, h * (1 - 0.8 * pad), np.where(pad > 0.5, 0.6, r), m


CREAM, CREAM_LO, CREAM_HI = C(233, 186, 145), C(190, 128, 98), C(252, 220, 184)


def muzzle(q):
    """How far outside the cream of his muzzle a point is (metres, roughly): up beside the nose, out to the smirk's ends, down the chin."""
    x, z = q[:, 0], q[:, 2]
    top = np.interp(x, [0.0, 0.020, 0.045, 0.080, 0.110, 0.124, 0.136], [0.812, 0.812, 0.801, 0.797, 0.800, 0.790, 0.762])
    side = np.interp(z, [0.690, 0.715, 0.745, 0.780, 0.800], [0.086, 0.112, 0.130, 0.134, 0.126])
    return np.maximum(z - top, (x - side) * 0.9)


def head(p, n):
    c, h, r, m = furry(p, n, _HEAD, 0.9)
    q = left(p)
    g = fbm(p * 26, 3, 3)
    fr = smooth(0.0, -0.035, p[:, 1])
    d = muzzle(q) + 0.006 * (fbm(p * np.array([170, 170, 60]), 5, 2) - 0.5)
    k = fr * smooth(0.0020, -0.0025, d)
    b = mix(CREAM_LO, CREAM, smooth(0.700, 0.742, q[:, 2] + 0.012 * (g - 0.5)))
    b = mix(b, CREAM_HI, 0.55 * smooth(0.05, 0.85, n[:, 2]) + 0.25 * line(q[:, 2] - 0.722, 0.012) * smooth(0.06, 0.0, q[:, 0]))
    b = mix(b, CREAM_LO, 0.5 * smooth(-0.010, 0.0, d))
    c, h = mix(c, b, k), h * (1 - 0.85 * k) + 0.0008 * (g - 0.5) * k
    r = r * (1 - k) + 0.62 * k
    # round the eyes: a dark mask, darkest under the brow
    e = np.linalg.norm((q - EYE - A(0, 0, 0.004)) / A(0.056, 0.08, 0.034), axis=1)
    c = mix(c, C(24, 18, 27), 0.85 * fr * smooth(1.25, 0.85, e) * (1 - k))
    # the smirk's line
    dm = np.full(len(p), 9.0)
    for a, e2 in zip(sculpt.MOUTH, sculpt.MOUTH[1:]):
        dm = np.minimum(dm, cone(a, e2, 0, 0)(q.astype(np.float32)))
    c = mix(c, C(72, 34, 34), fr * smooth(0.0062, 0.0034, dm) * 0.95)
    # his nose
    v = (q - sculpt.NOSE) / A(*sculpt.NOSE_R)
    e = np.linalg.norm(v, axis=1)
    e = np.minimum(e, np.linalg.norm((q - sculpt.NOSE - A(0, 0.004, -0.014)) / A(0.018, 0.022, 0.016), axis=1))
    nk = smooth(1.22, 1.10, e)
    w = mix(C(166, 52, 72), C(206, 84, 100), smooth(-0.6, 0.5, v[:, 2]))
    w = mix(w, C(244, 156, 160), 0.8 * smooth(0.62, 0.2, np.linalg.norm(v - A(0.20, -0.45, 0.80), axis=1)))
    o = np.linalg.norm((q - sculpt.NOSE - A(0.0145, -0.0245, -0.0040)) / A(0.0062, 0.012, 0.0050), axis=1)
    w = mix(w, C(64, 18, 30), smooth(1.15, 0.75, o))
    c, h, r = mix(c, w, nk), h * (1 - nk), r * (1 - nk) + 0.34 * nk
    phil = fr * smooth(0.0030, 0.0010, q[:, 0]) * (q[:, 2] < 0.779) * (q[:, 2] > 0.744) * (p[:, 1] < -0.17)
    return mix(c, C(96, 50, 48), 0.7 * phil), h, r, m


def eyes(p, n):
    s = np.where(p[:, 0] < 0, -1.0, 1.0)
    d = left(p) - EYE
    d /= np.linalg.norm(d, axis=1, keepdims=True)
    gz = unit(A(-0.10, -1, -0.02))
    a = np.degrees(np.arccos(np.clip(d @ gz, -1, 1)))
    c = mix(np.tile(C(250, 243, 236), (len(p), 1)), C(206, 188, 184), smooth(34, 62, a))
    an = np.arctan2(d[:, 2], d[:, 0])
    ir = mix(C(172, 92, 34), C(92, 42, 20), smooth(14, 25, a + 1.6 * np.sin(an * 19)))
    ir = mix(ir, C(232, 150, 62), 0.85 * smooth(0.0, -0.32, d[:, 2]) * smooth(24, 16, a))
    ir = mix(ir, C(52, 22, 12), smooth(0.02, 0.28, d[:, 2]) * 0.6)
    c = mix(c, ir, smooth(26.5, 25.0, a))
    c = mix(c, C(34, 16, 12), smooth(23.0, 24.6, a) * smooth(27.2, 25.8, a))
    c = mix(c, C(12, 8, 8), smooth(13.4, 12.2, a))
    for x, z, r in ((-0.26, 0.15, 5.0), (0.05, -0.20, 2.4)):
        g = unit(A(x, -1, z))
        w = np.degrees(np.arccos(np.clip((d * np.stack([g[0] * s, F(p, g[1]), F(p, g[2])], 1)).sum(1), -1, 1)))
        c = mix(c, C(255, 255, 255), smooth(r, r - 1.4, w))
    return c, Z(p), F(p, 0.12), Z(p)


# --- cloth ----------------------------------------------------------------------------------------------------------
def cloth(lo, md, hi, weave=1500, spot=18, rough=0.92, amp=0.00016, top=0.35):
    def fn(p, n):
        g = fbm(p * spot, 31, 3)
        th = 0.5 + 0.25 * np.sin((p[:, 0] + 0.7 * p[:, 1]) * weave) + 0.25 * np.sin((p[:, 2] + 0.3 * p[:, 1]) * weave)
        c = mix(lo, md, smooth(0.24, 0.56, g + 0.10 * (th - 0.5)))
        c = mix(c, hi, 0.50 * smooth(0.55, 0.85, g) + top * smooth(0.1, 0.95, n[:, 2]))
        return c, th * amp + g * 0.0012, F(p, rough), Z(p)
    return fn


denim = cloth(C(26, 22, 34), C(45, 39, 54), C(84, 74, 94))
_scarf = cloth(C(156, 24, 46), C(176, 30, 52), C(222, 66, 78), spot=12, top=0.45)


def scarf(p, n):
    c, h, r, m = _scarf(p, n)
    v = p[:, 2] - 0.62 * np.abs(p[:, 0])
    fr = smooth(-0.08, -0.13, p[:, 1]) * smooth(0.735, 0.715, p[:, 2])
    for z in (0.664, 0.614):
        c = mix(c, C(104, 12, 34), 0.75 * fr * np.where(v < z, line(v - z, 0.0100), line(v - z, 0.0025)))
        c = mix(c, C(230, 80, 88), 0.55 * fr * line(v - z - 0.0085, 0.0045))
    return mix(c, C(96, 10, 32), 0.55 * smooth(-0.1, -0.7, n[:, 2])), h, r, m


def suit(p, n):
    c, h, r, m = denim(p, n)
    ax, z = np.abs(p[:, 0]), p[:, 2]
    fr = p[:, 1] < -0.02
    s = np.zeros(len(p))
    for d, on in ((ax, fr & (z < 0.45)), (ax - 0.020, fr & (z < 0.41) & (z > 0.33)), (np.abs(p[:, 1] - 0.012), (ax > 0.17) & (z < 0.42) & (z > 0.17)), (ax, (p[:, 1] > 0.05) & (z < 0.45)),
                  (np.abs(ax - 0.098 - 0.25 * (z - 0.5)), fr & (z > 0.45)), (np.abs(z - 0.578 - 0.10 * ax), fr & (ax < 0.09))):
        s = np.maximum(s, line(d, 0.0016) * on)
    c = mix(c, C(14, 11, 18), 0.75 * s)
    q = left(p)
    st = line(np.abs(ax - 0.026), 0.0010) * fr * (z < 0.41) * (z > 0.33) * (np.sin(z * 900) > 0)
    c = mix(c, C(120, 104, 122), 0.6 * st)
    worn = smooth(0.62, 0.80, fbm(p * 30, 33, 3)) * smooth(0.36, 0.30, z) * smooth(0.0, -0.08, p[:, 1])      # rock dust at the knees
    return mix(c, C(112, 98, 104), 0.30 * worn), h - 0.0012 * s, r, m


# --- leather, metal, stone -------------------------------------------------------------------------------------------
def leather(p, n):
    g = fbm(p * 30, 61, 3)
    c = mix(C(92, 48, 34), C(128, 72, 48), smooth(0.20, 0.60, g))
    c = mix(c, C(170, 104, 68), 0.20 * smooth(0.60, 0.90, fbm(p * 50, 63, 2)) + 0.42 * smooth(0.1, 0.95, n[:, 2]))
    nick = chips(p, 95, 67)
    c = mix(c, C(190, 126, 86), 0.40 * nick)
    return c, 0.0014 * (g - 0.5) + 0.0005 * fbm(p * 240, 65, 1), 0.60 + 0.16 * (g - 0.5), Z(p)


def metal(lo, md, hi, rough=0.36, met=0.35, sc=60, scar=0.35):
    def fn(p, n):
        g = fbm(p * sc, 71, 3)
        c = mix(lo, md, smooth(0.25, 0.60, g))
        c = mix(c, hi, 0.52 * smooth(0.0, 0.95, n[:, 2]) + 0.15 * smooth(0.58, 0.85, g))
        nick = chips(p, 120, 73)
        return mix(c, lo * 0.7, scar * nick), 0.0006 * (g - 0.5) - 0.0005 * nick, rough + 0.2 * (g - 0.5), F(p, met)
    return fn


gold = metal(C(186, 120, 34), C(218, 154, 50), C(255, 216, 116), 0.34, 0.25, 22)
steel = metal(C(110, 94, 98), C(170, 150, 150), C(232, 214, 208), 0.34, 0.35)
dark = metal(C(48, 38, 46), C(78, 64, 74), C(128, 108, 118), 0.50, 0.20)
iron = metal(C(56, 48, 56), C(92, 80, 88), C(156, 140, 146), 0.48, 0.25, 12)
rust = metal(C(96, 44, 30), C(150, 76, 48), C(206, 126, 82), 0.62, 0.10, 14)


def helmet(p, n):
    g = fbm(p * 20, 81, 3)
    c = mix(C(118, 42, 50), C(147, 55, 60), smooth(0.20, 0.60, g))
    c = mix(c, C(198, 98, 92), 0.45 * smooth(0.25, 1.0, n[:, 2]) + 0.10 * smooth(0.62, 0.90, fbm(p * 40, 83, 2)))
    z = sculpt.brim_z(p)
    up = p[:, 2] > z + 0.004
    band = up * (np.abs(p[:, 2] - z - 0.031) < 0.0195) * (sculpt.crown_fn(p) > 0.004)
    lea, hl, rl, _ = leather(p, n)
    c = mix(c, mix(lea, C(128, 52, 46), F(p, 0.35)), band * 0.9)
    ax = np.abs(p[:, 0])
    ridge = up * (1 - band) * (ax < 0.0285) * (sculpt.crown_fn(p) > 0.005)
    c = mix(c, C(112, 38, 46), 0.35 * ridge)
    c = mix(c, C(66, 18, 28), 0.7 * line(ax - 0.0305, 0.0022) * up * (1 - band) + 0.6 * line(np.abs(p[:, 2] - z - 0.031) - 0.0205, 0.0020) * up)
    a = np.arctan2(p[:, 0], -(p[:, 1] - sculpt.HC[1]))
    pan = np.abs((a + np.pi / 6) % (np.pi / 3) - np.pi / 6) * np.hypot(p[:, 0], p[:, 1])
    c = mix(c, C(62, 16, 26), 0.75 * line(pan, 0.0024) * (p[:, 2] > z + 0.055) * (1 - ridge))
    r = np.hypot(p[:, 0] / 0.196, (p[:, 1] - sculpt.HC[1]) / 0.190)
    c = mix(c, C(214, 122, 108), 0.55 * smooth(0.965, 0.995, r))                                                   # the brim's worn edge
    c = mix(c, C(44, 14, 22), 0.55 * smooth(-0.25, -0.8, n[:, 2]) * (1 - up))                                        # its shaded underside
    nick = chips(p, 60, 85)
    c = mix(c, C(208, 128, 116), 0.45 * nick)
    return c, 0.0010 * (g - 0.5) - 0.0007 * nick, 0.50 + 0.2 * (g - 0.5), F(p, 0.05)


def boot(p, n):
    q = left(p) - A(0.196, 0, 0)
    g = fbm(p * 24, 97, 3)
    lea = mix(C(44, 32, 38), C(72, 54, 60), smooth(0.25, 0.6, g))
    lea = mix(lea, C(112, 90, 96), 0.40 * smooth(0.2, 0.95, n[:, 2]))
    y = q[:, 1] + 0.42 * np.abs(q[:, 0])
    cap = (y < -0.063) & (q[:, 2] > sculpt.SOLE - 0.002)
    st = metal(C(70, 60, 68), C(104, 92, 100), C(176, 160, 164), 0.38, 0.25, 18)(p, n)
    c = np.where(cap[:, None], st[0], lea)
    band = smooth(-0.063, -0.060, y) * smooth(-0.031, -0.034, y) * (q[:, 2] > sculpt.SOLE - 0.002)
    c = mix(c, mix(C(206, 104, 18), C(246, 160, 50), smooth(0.3, 0.7, g)), band)
    c = mix(c, C(26, 16, 20), 0.8 * np.maximum(line(y + 0.062, 0.0022), line(y + 0.0325, 0.0018)) * (q[:, 2] > sculpt.SOLE))
    c = mix(c, C(26, 16, 20), 0.6 * line(np.abs(q[:, 0]), 0.0018) * (q[:, 1] > 0.06) * (q[:, 2] > sculpt.SOLE))
    sole = q[:, 2] < sculpt.SOLE + 0.0005
    s = mix(C(78, 64, 66), C(112, 96, 98), smooth(0.25, 0.65, g))
    s = mix(s, C(158, 140, 138), 0.55 * smooth(0.048, 0.060, q[:, 2]))
    s = mix(s, C(48, 38, 42), 0.6 * smooth(0.012, 0.002, q[:, 2]))
    c = np.where(sole[:, None], s, c)
    return c, 0.0012 * (g - 0.5), np.where(cap, st[2], 0.72), np.where(cap, 0.25, 0.0)


def rocky(lo, md, hi, sc=16):
    def fn(p, n):
        """Flat painted facets: each face its own tone, light along the top, chips and grain."""
        g = fbm(p * sc, 101, 3)
        k = np.round(n * 2.2)
        tone = 0.5 + 0.5 * np.sin(k @ A(12.9, 78.2, 37.7))
        c = mix(lo, md, smooth(0.15, 0.70, 0.55 * tone + 0.45 * g))
        c = mix(c, hi, 0.55 * smooth(0.25, 0.95, n[:, 2]) + 0.25 * smooth(0.62, 0.86, fbm(p * sc * 4, 103, 2)))
        nick = chips(p, sc * 4, 105)
        return mix(c, lo * 0.75, 0.4 * nick), 0.0016 * (g - 0.5) - 0.0006 * nick, 0.86 + 0.1 * (g - 0.5), Z(p)
    return fn


stone = rocky(C(54, 46, 56), C(84, 73, 82), C(136, 122, 128))
_ore = rocky(C(66, 52, 52), C(104, 86, 82), C(166, 144, 132))
rock_plain = rocky(C(66, 52, 52), C(104, 86, 82), C(166, 144, 132), 10)


def lamp(c, h, r, m, on):
    """Full metal with no roughness: the game's mark for something that gives its own light (Toon.shader)."""
    return c, np.where(on, 0, h), np.where(on, 0, r), np.where(on, 1, m)


FIRE = lambda k: mix(mix(C(226, 92, 10), C(255, 172, 28), smooth(0.0, 0.55, k)), C(255, 240, 150), smooth(0.55, 1.0, k))


def cracks(q, n, d, u, r, seed):
    """0 outside, up to 1 along the middle of a rock's glowing crack: a jagged line through the face that looks along d."""
    d, u = unit(d), unit(u)
    u = unit(u - d * (d @ u))
    w = np.cross(d, u)
    s, t = q @ u / r, q @ w / r
    zig = 0.17 * (2 * np.abs((s * 1.45 + 0.13 * seed) % 1 - 0.5) - 0.5) * 2 + 0.05 * np.sin(s * 13 + seed)
    wd = 0.200 * np.clip(1 - (np.abs(s) / 0.80) ** 2.5, 0, 1) * (0.75 + 0.45 * np.sin(s * 9 + seed * 2) ** 2)
    k = np.clip(1 - np.abs(t - zig) / np.maximum(1e-4, wd), 0, 1) * (wd > 0.012)
    s2 = (s - 0.12) + (t - 0.1) * 0.35                                                               # one branch off it
    wb = 0.105 * np.clip(1 - np.abs(t - 0.24) / 0.26, 0, 1)
    k = np.maximum(k, np.clip(1 - np.abs(s2) / np.maximum(1e-4, wb), 0, 1) * (wb > 0.010) * 0.8)
    return k * (q @ d > 0.10 * r)


def ore(p, n):
    c, h, r, m = _ore(p, n)
    q = (p - CRATE) @ sculpt.CR
    D = np.stack([np.linalg.norm((q - A(*o[1])) / A(*o[3]), axis=1) / o[2] for o in sculpt.ORES])
    who = D.argmin(0)
    k = np.zeros(len(p))
    for i, (seed, at, rr, sq, d, u) in enumerate(sculpt.ORES):
        s = who == i
        k[s] = cracks((q - A(*at))[s], n[s], A(*d), A(*u), rr, seed)
    on = k > 0.04
    c = mix(c, C(60, 30, 20), 0.0 * k)
    return lamp(np.where(on[:, None], FIRE(k), c), h, r, m, on)


def crate(p, n):
    g = fbm(p * 13, 111, 3)
    q = (p - CRATE) @ sculpt.CR
    gr = fbm(q * np.array([60, 60, 9]), 113, 3)
    c = mix(C(74, 61, 68), C(102, 86, 92), smooth(0.20, 0.65, 0.5 * g + 0.5 * gr))
    c = mix(c, C(150, 131, 134), 0.45 * smooth(0.1, 0.95, n[:, 2]) + 0.16 * smooth(0.62, 0.90, gr))
    pl = np.minimum(np.abs((q[:, 0] + 0.055) % 0.110 - 0.055), np.abs((q[:, 1] + 0.044) % 0.088 - 0.044))
    wall = (np.abs(n @ sculpt.CR[:, 2]) < 0.5) & (q[:, 2] < 0.115)
    c = mix(c, C(34, 26, 34), 0.65 * line(pl, 0.0022) * wall)
    nq = n @ sculpt.CR
    ins = (np.abs(q[:, 0]) < 0.19) & (np.abs(q[:, 1]) < 0.118) & (q[:, 2] > -0.13) & ((nq[:, 0] * q[:, 0] + nq[:, 1] * q[:, 1] < -0.02) | ((nq[:, 2] > 0.7) & (q[:, 2] < -0.05)))
    c = mix(c, C(28, 20, 26), 0.6 * ins)
    nick = chips(p, 60, 115)
    return mix(c, C(164, 146, 146), 0.45 * nick), 0.0016 * (gr - 0.5) - 0.0008 * nick, 0.78 + 0.1 * (g - 0.5), Z(p)


def claw(p, n):
    q = left(p)
    best, at = F(p, 9.0), Z(p)
    for f in FINGERS:
        P, R = sculpt.claw_path(f, 24)
        d = np.stack([np.linalg.norm(q - x, axis=1) for x in P[::1]])
        i = d.argmin(0)
        m = d.min(0)
        s = m < best
        best[s], at[s] = m[s], (i / 23)[s]
    g = fbm(q * np.array([60, 60, 14]), 121, 3)
    c = mix(C(176, 122, 88), C(232, 194, 152), smooth(0.02, 0.26, at + 0.10 * (g - 0.5)))
    c = mix(c, C(255, 236, 208), smooth(0.30, 0.80, at) * 0.85)
    c = mix(c, C(206, 158, 118), 0.55 * smooth(0.58, 0.80, fbm(q * np.array([150, 150, 16]), 123, 2)))
    c = mix(c, C(255, 250, 236), 0.35 * smooth(0.0, 0.9, n[:, 2] * 0.6 - n[:, 1] * 0.6))
    c = mix(c, C(108, 66, 52), 0.7 * smooth(0.075, 0.02, at))
    return c, 0.0006 * (g - 0.5), 0.36 + 0.2 * (g - 0.5), Z(p)


def glass(p, n):
    """The shoulder windows: cells of amber between dark bars."""
    t, a = sculpt.pad_at(left(p))
    u = ((a + 0.97) / 1.94 * 4) % 1
    e = np.minimum(np.minimum(u, 1 - u) * 0.050, 0.0300 - np.abs(t + 0.010))
    k = 0.30 + 0.70 * smooth(0.0, 0.020, e) - 0.25 * smooth(0.6, 0.2, u)
    on = e > 0.0024
    return lamp(np.where(on[:, None], FIRE(k), C(62, 32, 22)), Z(p), F(p, 0.6), Z(p), on)


def lampglass(p, n):
    r = np.hypot(p[:, 0] - LAMP[0], p[:, 2] - LAMP[2]) / 0.054
    k = 1.0 - 0.62 * smooth(0.25, 1.0, r)
    return lamp(FIRE(k), Z(p), F(p, 0.1), Z(p), r < 0.985)


# --- what he pulls out (at a hundredth of its size: gadgets.py) ------------------------------------------------------------------
plain = lambda lo, md, hi, rough=0.7, sc=12: metal(lo, md, hi, rough, 0.0, sc, 0.2)
_wood = plain(C(84, 52, 34), C(132, 88, 56), C(186, 134, 92), 0.8, 20)


def wood(p, n):
    c, h, r, m = _wood(p, n)
    g = fbm(p * np.array([9, 70, 70]), 131, 3)
    return mix(c, C(66, 38, 26), 0.6 * smooth(0.58, 0.72, g)), h, r, m


def dynamite(p, n):
    c, h, r, m = plain(C(140, 18, 24), C(204, 38, 36), C(252, 104, 82), 0.55)(p, n)
    return mix(c, C(244, 214, 168), 0.9 * (np.abs(np.abs(p[:, 0]) - 0.066) < 0.007)), h, r, m


def bread(p, n):
    c, h, r, m = plain(C(214, 160, 96), C(242, 206, 148), C(255, 234, 190), 0.9, 40)(p, n)
    return mix(c, C(158, 92, 44), 0.9 * smooth(0.55, 0.25, np.abs(n[:, 1]))), h, r, m


def facet(lo, md, hi):
    def fn(p, n):
        k = np.round(n * 3.1)
        t = 0.5 + 0.5 * np.sin(k @ A(12.9, 78.2, 37.7))
        c = mix(mix(lo, md, smooth(0.1, 0.6, t)), hi, 0.85 * smooth(0.62, 0.98, t) + 0.3 * smooth(0.2, 0.9, n[:, 2]))
        return c, Z(p), F(p, 0.10), Z(p)
    return fn


def cartlamp(p, n):
    r = np.hypot(p[:, 0], p[:, 2] - 0.310) / 0.050
    return lamp(FIRE(1 - 0.6 * smooth(0.3, 1.0, r)), Z(p), F(p, 0.1), Z(p), r < 0.98)


flatlamp = lambda col: lambda p, n: lamp(np.tile(col, (len(p), 1)), Z(p), F(p, 0.1), Z(p), np.ones(len(p), bool))
STUFF = dict(steel=metal(C(84, 74, 80), C(142, 128, 132), C(220, 204, 202), 0.36, 0.35, 14), wood=wood, dynamite=dynamite, paper=plain(C(190, 150, 104), C(232, 200, 150), C(255, 236, 200)), cord=plain(C(96, 72, 48), C(158, 124, 84), C(214, 180, 134), 0.9),
             spark=flatlamp(C(255, 226, 110)), brass=gold, button=plain(C(150, 14, 20), C(226, 36, 34), C(255, 134, 112), 0.3), gold_ore=lambda p, n: (facet(C(196, 122, 18), C(246, 182, 40), C(255, 238, 138))(p, n)[0], Z(p), F(p, 0.24), F(p, 0.3)),
             gem_blue=facet(C(14, 78, 168), C(40, 152, 232), C(176, 238, 255)), gem_red=facet(C(140, 10, 48), C(226, 38, 84), C(255, 170, 178)), gem_green=facet(C(8, 104, 72), C(30, 186, 116), C(180, 255, 206)), bread=bread,
             lettuce=plain(C(70, 140, 40), C(118, 190, 62), C(178, 232, 110), 0.7, 40), cheese=plain(C(226, 150, 24), C(252, 190, 52), C(255, 222, 110), 0.6), tomato=plain(C(168, 28, 24), C(220, 56, 42), C(250, 120, 90), 0.4), rock_plain=rock_plain,
             iron=iron, rust=rust, soot=metal(C(36, 30, 36), C(62, 54, 60), C(110, 98, 104), 0.6, 0.15, 12), wheel=metal(C(46, 38, 44), C(78, 68, 74), C(160, 146, 148), 0.42, 0.35, 14), lamp=cartlamp)


def tiny(name, fn):
    at = den(name)

    def g(p, n):
        c, h, r, m = fn((p - at) / SMALL, n)
        return c, h * SMALL, r, m
    return g


PAINT = dict(head=head, fur=fur, eyes=eyes, suit=suit, scarf=scarf, helmet=helmet, leather=leather, boot=boot, glass=glass, claw=claw, stone=stone, kneestone=stone, gold=gold, steel=steel, dark=dark, lampglass=lampglass, crate=crate, ore=ore)
SHARE = dict(fur=1.05, eyes=2.6, lampglass=1.2, glass=1.3, claw=1.1, crate=0.85, ore=0.95, boot=0.9)      # how much of the picture each gets for its size
for _n, _f in gadgets.ALL.items():
    for _p, _ in _f():
        FLAT[f'g_{_n}:{_p}'] = C(128, 128, 128)
        PAINT[f'g_{_n}:{_p}'] = tiny(_n, STUFF[_p])
        SHARE[f'g_{_n}:{_p}'] = {'cart': 0.34, 'rail': 0.55, 'seat': 0.5, 'gems': 0.45}.get(_n, 0.8) / SMALL
