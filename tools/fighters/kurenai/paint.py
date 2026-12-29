"""Kurenai's painted surface: for points on a part, their colour (sRGB 0..1), height (metres), roughness and metal."""
import numpy as np

import sculpt
from anatomy import *
from forms import curve
from pelage import painted
from sdf import cone, fbm, frame, noise, smooth

C = lambda *c: np.array(c, float) / 255
mix = lambda a, b, t: a + (b - a) * np.clip(np.asarray(t, float), 0, 1)[:, None]
LIGHTS = ('glow_none', (0, 0, 0), 0.0, 0.0), ('glow_none2', (0, 0, 0), 0.0, 0.0)          # (he carries no lamps)
SHARE = {'eyes': 2.2, 'gold': 0.75, 'leather': 0.8, 'skirt': 1.05, 'claw': 0.8, 'steel': 0.6, 'pants': 0.7, 'wrap': 0.8, 'cord': 0.6, 'under': 0.75, 'paw': 0.8, 'grip': 1.2, **{'tail:' + n: 0.70 for n in TAILS}}
left = lambda p: p * np.where(p[:, :1] < 0, A(-1, 1, 1), 1.0)
Z = lambda p: np.zeros(len(p))
F = lambda p, v: np.full(len(p), float(v))
line = lambda d, w: np.exp(-(d / w) ** 2)
shrink = lambda p: (p - HEAD_C) / HEAD_K + HEAD_C                       # to the size his head was sculpted at
RED, RED_D, RED_L = C(208, 18, 30), C(150, 8, 26), C(244, 62, 58)

# --- fur ----------------------------------------------------------------------------------------------------------
SNOW = C(218, 203, 213), C(242, 233, 235), C(255, 252, 250)
SOOT = C(34, 28, 40), C(58, 50, 64), C(98, 86, 108)
_HEAD = [((0, -0.12, 0.92), (0, 0.10, 0.99), 0.09), ((0.03, -0.17, 0.83), (0.10, 0.02, 0.85), 0.03), ((-0.03, -0.17, 0.83), (-0.10, 0.02, 0.85), 0.03), ((0.05, -0.02, 0.86), (0.25, 0.07, 0.88), 0.04), ((-0.05, -0.02, 0.86), (-0.25, 0.07, 0.88), 0.04),
         ((0.04, -0.04, 0.82), (0.17, 0.05, 0.76), 0.03), ((-0.04, -0.04, 0.82), (-0.17, 0.05, 0.76), 0.03), ((0.072, 0.02, 0.95), (0.124, 0.03, 1.18), 0.03), ((-0.072, 0.02, 0.95), (-0.124, 0.03, 1.18), 0.03)]


def inside(P, q):
    """Which of the places q lie in the outline P."""
    P, r = np.asarray(P, float), np.zeros(len(q), bool)
    for (x0, y0), (x1, y1) in zip(P, np.roll(P, -1, 0)):
        c = (y0 > q[:, 1]) != (y1 > q[:, 1])
        r ^= c & (q[:, 0] < (x1 - x0) * (q[:, 1] - y0) / (y1 - y0 + 1e-12) + x0)
    return r


def brush(q, pts, w, n=26, soft=0.0011):
    """A brush stroke through pts (2D), w its half width along it: how much of it lies on each place q."""
    P, R = curve(np.asarray(pts, float), n), np.maximum(0, curve(np.asarray(w, float), n))
    best = np.full(len(q), 9.0)
    for a, b, ra, rb in zip(P, P[1:], R, R[1:]):
        ab = b - a
        t = np.clip((q - a) @ ab / (ab @ ab + 1e-12), 0, 1)
        best = np.minimum(best, np.linalg.norm(q - a - t[:, None] * ab, axis=1) - (ra + (rb - ra) * t))
    return smooth(soft, -soft, best)


def fur(p, n, flow, tones, **k):
    c, h, r, m = painted(p, n, flow, *tones, **{**dict(wide=0.012, long=0.055, patch=0.62), **k})
    return c, 0.5 * h, r, m


def head(p, n):
    c, h, r, _ = fur(p, n, _HEAD, SNOW)
    q = left(shrink(p))
    x, y, z = q.T
    nq = n * np.where(p[:, :1] < 0, A(-1, 1, 1), 1.0)
    base, L, R = sculpt.ear_frame(A(1, 1, 1))
    e = (q - base) @ R
    eh = e[:, 2] / L
    ear = smooth(0.10, 0.13, eh - 0.05 * np.abs((e[:, 0] * 75) % 2 - 1)) * (np.abs(e[:, 0]) < 0.075) * (np.abs(e[:, 1]) < 0.045) * (y < 0.09) * (x > 0.034)
    fr = smooth(0.02, -0.02, y) * (1 - ear)
    az = np.arctan2(x, -(y - 0.01))                                          # round his head: 0 ahead, 1.57 at the side
    f2, s2 = np.stack([x, z], 1), np.stack([az * 0.095, z], 1)                    # drawn flat on his brow; wrapped round his cheek
    red = brush(f2, [(0.024, 0.898), (0.029, 0.918), (0.043, 0.940), (0.055, 0.958), (0.058, 0.978)], [0.0010, 0.0068, 0.0088, 0.0066, 0.0002])         # over each eye, up his brow
    red = np.maximum(red, brush(np.stack([p[:, 0], z], 1), [(0, 0.880), (0, 0.905), (0, 0.935), (0, 0.965), (0, 0.985)], [0.0004, 0.0036, 0.0066, 0.0070, 0.0002]))       # down the middle
    red = np.maximum(red, brush(f2, [(0.012, 0.8465), (0.020, 0.8560), (0.030, 0.8640)], [0.0002, 0.0026, 0.0020]) * (y < -0.07))      # from the eye's inner corner down to his nose
    cheek = brush(s2, [(0.066, 0.858), (0.084, 0.857), (0.104, 0.866), (0.126, 0.884)], [0.0006, 0.0066, 0.0074, 0.0004])                   # from under the eye out over his cheek, forked
    cheek = np.maximum(cheek, brush(s2, [(0.092, 0.860), (0.104, 0.876), (0.110, 0.892)], [0.0060, 0.0052, 0.0003]))
    red = np.maximum(red * smooth(0.02, -0.02, y - 0.02), cheek * smooth(0.07, 0.05, y)) * (1 - ear)
    tone = fbm(p * 60, 3, 2)
    c = mix(c, mix(np.tile(RED, (len(p), 1)), RED_L, smooth(0.5, 0.8, tone) * 0.6 + 0.3 * smooth(0.3, 0.9, n[:, 2])), red)
    ink = brush(f2, [(0.0060, 0.890), (0.0110, 0.906), (0.0190, 0.924)], [0.0003, 0.0030, 0.0003]) * (y < -0.04)                                  # two dark ticks beside it
    # ears: soot, rust at the foot; ember inside
    out = mix(np.tile(C(190, 92, 70), (len(p), 1)) * (0.85 + 0.3 * tone)[:, None], fur(p, n, _HEAD, SOOT, seed=3)[0], smooth(0.20, 0.42, eh + 0.10 * (tone - 0.5)))
    c = mix(c, out, ear)
    cup = ear * (sculpt.ear_shape(A(1, 1, 1), 0.86, 0.0135)(q.astype(np.float32)) < 0.002) * (nq @ R[:, 1] > 0.05)
    inn = mix(np.tile(C(150, 24, 18), (len(p), 1)), C(232, 74, 40), smooth(0.08, 0.7, eh + 0.3 * (tone - 0.5)))
    c = mix(c, inn, cup)
    tuft = np.zeros(len(p))
    for u, h0, ln, rr in ((-0.030, 0.012, 0.060, 0.012), (-0.022, 0.030, 0.058, 0.010), (-0.030, 0.050, 0.046, 0.008), (0.020, 0.004, 0.044, 0.012)):
        a = A(u, 0.004, h0)
        tuft = np.maximum(tuft, smooth(0.0062, 0.0040, _tip(e, a, a + A(0.016 * (1 if u < 0 else -1), 0.010, ln), rr)))
    c = mix(c, SNOW[1] + 0.03, tuft * ear)
    # black round the eyes, drawn out to a wing
    d = q - EYE0
    ca, sa = np.cos(0.36), np.sin(0.36)
    u, v = d[:, 0] * ca + d[:, 2] * sa, -d[:, 0] * sa + d[:, 2] * ca
    k = np.hypot(u / 0.0350, (v + 0.003) / 0.0205)
    lid = np.where(v > -0.003, 1.32, 1.12) - 0.10 * smooth(0.0, -0.030, u)
    ink = np.maximum(ink, smooth(lid + 0.05, lid - 0.05, k) * (y < -0.02) * smooth(0.0205, 0.0250, x + 0.25 * (z - 0.879)))
    wing = brush(s2, [(0.074, 0.893), (0.090, 0.902), (0.104, 0.918), (0.108, 0.934)], [0.0070, 0.0082, 0.0050, 0.0002])
    ink = np.maximum(ink, wing) * (1 - ear)
    c = mix(c, C(26, 20, 28), 0.96 * ink)
    # the smile's line
    dm = F(p, 9.0)
    for s, t in zip(sculpt.MOUTH0, sculpt.MOUTH0[1:]):
        dm = np.minimum(dm, cone(s, t, 0, 0)(q.astype(np.float32)))
    c = mix(c, C(60, 26, 34), fr * smooth(0.0048, 0.0026, dm) * 0.95)
    phil = fr * smooth(0.0024, 0.0010, x) * (z < 0.832) * (z > 0.8125) * (y < -0.15)
    c = mix(c, C(90, 56, 62), 0.8 * phil)
    # nose
    v = (q - sculpt.NOSE0) / A(*sculpt.NOSE0_R)
    nk = smooth(1.28, 1.12, np.linalg.norm(v, axis=1))
    w = mix(np.tile(C(20, 16, 24), (len(p), 1)), C(84, 74, 96), 0.7 * smooth(0.0, 0.9, v[:, 2]))
    w = mix(w, C(230, 222, 240), 0.85 * smooth(0.50, 0.25, np.linalg.norm(v - A(0.22, -0.55, 0.76), axis=1)))
    flat = np.maximum(np.maximum(nk, 0.6 * red), ink)
    return mix(c, w, nk), h * (1 - flat), r * (1 - nk) + 0.28 * nk, Z(p)


def _tip(e, a, b, r):
    ab = b - a
    t = np.clip((e - a) @ ab / (ab @ ab), 0, 1)
    return np.linalg.norm(e - a - t[:, None] * ab, axis=1) - r * (1 - t) ** 0.8


def tail(name):
    P, _ = sculpt.tail_at(name, np.linspace(0, TAIL_N, 101))
    flow = [(tuple(a), tuple(b), 0.02) for a, b in zip(TAILS[name], TAILS[name][1:])]
    k = list(TAILS).index(name)

    def fn(p, n):
        i = np.concatenate([np.linalg.norm(q[:, None] - P[None], axis=2).argmin(1) for q in np.array_split(p, max(1, len(p) // 20000))])
        s = i / 100.0
        t = P[np.minimum(100, i + 1)] - P[np.maximum(0, i - 1)]
        t /= np.linalg.norm(t, axis=1, keepdims=True)
        up = A(0, 0.2, 1.0)
        u = up - t * (t @ up)[:, None]
        u /= np.linalg.norm(u, axis=1, keepdims=True)
        w = np.cross(t, u)
        o = p - P[i]
        a = np.arctan2((o * w).sum(1), (o * u).sum(1)) / (2 * np.pi) + 0.5                       # round it: a half is on top
        c, h, r, _ = fur(p, n, flow, SNOW, wide=0.015, long=0.080, patch=0.66)
        tri = lambda v: np.abs((v % 1) * 2 - 1)
        wob = 0.035 * (noise(np.stack([np.cos(a * 6.283) * 5, np.sin(a * 6.283) * 5, s * 6], 1), 5 + k) - 0.5)
        lo = 0.46 + 0.20 * tri(a * 5 + 0.2 * k) + wob                                             # a ring of red flame: ragged both ways, thin on the under side
        hi = 0.80 + 0.11 * tri(a * 4 + 0.35 + 0.3 * k) - 0.10 * np.cos(a * 6.283) * -1 * -1 + wob
        thin = 0.13 * smooth(0.24, 0.42, np.abs(a - 0.5))
        m = smooth(-0.004, 0.004, s - lo - thin) * smooth(0.004, -0.004, s - hi + thin)
        g = fbm(p * np.array([30, 30, 30]), 3, 2)
        red = mix(np.tile(0.55 * RED + 0.45 * RED_D, (len(p), 1)), RED, smooth(0.25, 0.55, g))
        red = mix(red, RED_L, 0.3 * smooth(0.55, 0.8, g) + 0.2 * smooth(0.2, 0.9, n[:, 2]))
        return mix(c, red, m), 1.2 * h, r, Z(p)
    return fn


def paw(p, n):
    q = left(p)
    flow = [((0.104, 0.03, 0.17), (0.106, 0.03, 0.06), 0.04), ((0.108, 0.02, 0.08), (0.118, -0.15, 0.04), 0.04)]
    c, h, r, _ = fur(p, n, flow, SNOW, wide=0.010, long=0.036)
    z = q[:, 2] + 0.35 * (q[:, 1] + 0.01)
    jag = 0.022 * (noise(np.stack([q[:, 0] * 90, q[:, 1] * 90, z * 14], 1), 5) - 0.5)
    c = mix(c, fur(p, n, flow, SOOT, wide=0.010, long=0.036, seed=3)[0], smooth(-0.003, 0.003, z - 0.082 - jag))      # soot above the foot
    for a, b in ((0.0945, 0), (0.1395, 0)):                                       # between the toes
        c = mix(c, C(120, 92, 112), 0.75 * line(q[:, 0] - a - 0.10 * (a - 0.117) * (q[:, 1] + 0.1), 0.0022) * (q[:, 1] < -0.095) * (n[:, 2] > -0.3))
    c = mix(c, C(96, 76, 90), smooth(-0.55, -0.85, n[:, 2]))
    return c, h, r, Z(p)


def hand(p, n):
    g, f = fbm(p * 26, 97, 3), fbm(p * 110, 5, 2)
    c = mix(C(44, 36, 48), C(70, 60, 74), smooth(0.25, 0.6, g))
    c = mix(c, C(126, 112, 134), 0.40 * smooth(0.1, 0.95, n[:, 2]) + 0.18 * smooth(0.6, 0.85, f))
    q = left(p)
    for f_ in FINGERS:                                                              # creases at the joints
        k, j, t = finger(f_)
        d = unit(j - k)
        for at in (0.0, 0.55):
            u = (q - (k + (j - k) * at)) @ d
            c = mix(c, C(28, 22, 32), 0.55 * line(u, 0.0014) * (np.linalg.norm(q - (k + (j - k) * at), axis=1) < 0.018))
    return c, 0.0009 * (g - 0.5) + 0.0004 * (f - 0.5), F(p, 0.55), Z(p)


def claw(p, n):
    q = left(p)
    tips = [(t - unit(t - j) * 0.004, unit(t - j), CLAW) for _, j, t in [finger(f) for f in FINGERS] + [THUMB]] + [(A(x, y - r * 0.92, 0.039), A(0, -1, -0.1), 0.062) for x, y, r in sculpt.TOES]
    d = np.stack([np.linalg.norm(q - (a + b * l * 0.4), axis=1) for a, b, l in tips])
    i = d.argmin(0)
    a, b, l = np.array([t[0] for t in tips])[i], np.array([t[1] for t in tips])[i], np.array([t[2] for t in tips])[i]
    u = ((q - a) * b).sum(1) / l
    c = mix(np.tile(C(96, 6, 18), (len(p), 1)), C(204, 14, 30), smooth(0.0, 0.45, u))
    c = mix(c, C(255, 120, 104), 0.65 * smooth(0.55, 0.98, n[:, 2]))
    return c, Z(p), F(p, 0.22), Z(p)


def eyes(p, n):
    s = np.where(p[:, 0] < 0, -1.0, 1.0)
    d = left(p) - EYE
    d /= np.linalg.norm(d, axis=1, keepdims=True)
    gz = unit(A(-0.04, -1, -0.06))
    rx = unit(np.cross(A(0, 0, 1), gz))
    ry = np.cross(gz, rx)
    a = np.degrees(np.arccos(np.clip(d @ gz, -1, 1)))
    u, v = d @ rx, d @ ry
    c = mix(np.tile(C(255, 240, 190), (len(p), 1)), C(236, 196, 120), smooth(40, 66, a))
    an = np.arctan2(v, u)
    ir = mix(C(255, 186, 30), C(226, 92, 10), smooth(14, 31, a + 1.8 * np.sin(an * 21)))
    ir = mix(ir, C(255, 226, 96), 0.80 * smooth(0.0, -0.32, v) * smooth(30, 18, a))
    ir = mix(ir, C(130, 34, 6), smooth(0.04, 0.32, v) * 0.70)
    c = mix(c, ir, smooth(34.0, 32.5, a))
    c = mix(c, C(74, 18, 8), smooth(30.0, 31.8, a) * smooth(34.8, 33.4, a))
    c = mix(c, C(14, 6, 8), smooth(1.08, 0.92, np.hypot(u / 0.110, v / 0.410)))                    # a slit pupil
    c = mix(c, C(26, 20, 28), smooth(0.77, 0.80, d[:, 0]))                                               # the outer corner, dark like the skin round it
    for x, z, r in ((-0.22, 0.13, 5.0), (0.13, -0.22, 2.4)):
        g = unit(A(x, -1, z))
        w = np.degrees(np.arccos(np.clip((d * np.stack([g[0] * s, F(p, g[1]), F(p, g[2])], 1)).sum(1), -1, 1)))
        c = mix(c, C(255, 255, 250), smooth(r, r - 1.4, w))
    return c, Z(p), F(p, 0.12), Z(p)


# --- cloth ----------------------------------------------------------------------------------------------------------
def cloth(lo, md, hi, weave=1500, spot=18, rough=0.92, amp=0.00016, top=0.35):
    def fn(p, n):
        g = fbm(p * spot, 31, 3)
        th = 0.5 + 0.25 * np.sin((p[:, 0] + 0.7 * p[:, 1]) * weave) + 0.25 * np.sin((p[:, 2] + 0.3 * p[:, 1]) * weave)
        c = mix(lo, md, smooth(0.24, 0.56, g + 0.10 * (th - 0.5)))
        c = mix(c, hi, 0.40 * smooth(0.55, 0.85, g) + top * smooth(0.1, 0.95, n[:, 2]))
        return c, th * amp * 0.25 + g * 0.0010, F(p, rough), Z(p)
    return fn


white = cloth(C(198, 180, 182), C(230, 218, 212), C(252, 246, 238), spot=11, rough=0.85)
black = cloth(C(24, 20, 30), C(40, 35, 48), C(80, 72, 94), spot=12, rough=0.86)
crimson = cloth(C(132, 6, 24), C(190, 16, 36), C(236, 62, 66), spot=14, rough=0.80)
wine = cloth(C(92, 6, 26), C(140, 14, 40), C(188, 44, 66), spot=14, rough=0.62)
linen = cloth(C(176, 152, 148), C(218, 200, 190), C(248, 238, 226), weave=1100, spot=26, rough=0.95, amp=0.0003)
INK = C(44, 38, 50)


def swirls(x, y, one=0.118):
    """The hem's clouds: x along it, y up from it (metres). A dark drift with curls rising out of it."""
    u = x % one - one / 2
    q = np.stack([u, y], 1)
    k = np.zeros(len(x))
    low = 0.0075 + 0.0050 * np.sin(x * 2 * np.pi / one + 2.2)
    k = np.maximum(k, smooth(0.0007, -0.0007, y - low))

    def curl(cx, cy, r, a0, turn, w):
        t = np.linspace(0, 1, 22)
        a, rr = a0 + turn * t, r * (1 - 0.80 * t)
        return np.stack([cx + rr * np.cos(a), cy + rr * np.sin(a)], 1), w * (1 - 0.35 * t) * smooth(0, 0.05, t + 0.03)
    for d in (-one, 0, one):                                             # (a curl reaching past its tile's end shows in the next)
        for cx, cy, r, a0, turn, w in ((-0.020, 0.0300, 0.0250, -2.2, -6.6, 0.0058), (0.0330, 0.0230, 0.0175, -1.0, 6.2, 0.0046), (-0.0480, 0.0165, 0.0110, -0.8, 5.6, 0.0036)):
            P, W = curl(cx + d, cy, r, a0, turn, w)
            k = np.maximum(k, brush(q, P[::2], W[::2], 24, 0.0007))
        k = np.maximum(k, smooth(0.0007, -0.0007, np.hypot(u - d - 0.0080, y - 0.0560) - 0.0070))          # a loose drop over them
    return k


def skirt(p, n):
    deg = np.degrees(np.arctan2(p[:, 0] / 0.222, -(p[:, 1] - 0.006) / 0.196)) % 360
    a = np.minimum(deg, 360 - deg)
    inner = (n[:, 0] * p[:, 0] + n[:, 1] * (p[:, 1] - 0.006)) < 0
    c, h, r, m = white(p, n)
    x, y = np.radians(a) * 0.205, p[:, 2] - hem(deg)
    slope = (hem(deg + 1) - hem(deg - 1)) / (2 * np.radians(1) * 0.205)
    y = y / np.sqrt(1 + slope ** 2)
    f, b = np.radians(a - OPEN[0]) * 0.205, np.radians(OPEN[1] - a) * 0.205                                     # in from its front edge, its back edge
    e = np.minimum(np.minimum(y - 0.004, f), b)
    k = swirls((x + 0.030) * 0.74, (y - 0.040) * 0.74) * (y > 0.036) * (f > 0.026) * (b > 0.020)
    c = mix(c, INK, 0.94 * k)
    st = np.maximum(line(e - 0.0270, 0.0011), 0.6 * line(e - 0.0060, 0.0009))
    c = mix(c, C(140, 116, 122), 0.75 * st)
    dash = 0.5 * line(e - 0.0235, 0.0010) * (np.sin((x + y) * 900) > 0)
    c = mix(c, C(150, 126, 130), dash)
    l, hl, rl, _ = crimson(p, n)
    l = l * 0.86
    return np.where(inner[:, None], l, c), np.where(inner, hl, h - 0.0010 * st), np.where(inner, rl, r), m


def coat(p, n):
    c, h, r, m = white(p, n)
    el, er = sculpt.edge_x(p[:, 2])
    e = np.where(p[:, 0] > 0, p[:, 0] - el, -p[:, 0] - er)
    k = line(e - 0.0170, 0.0011) * (p[:, 1] < 0)
    k = np.maximum(k, 0.7 * line(np.abs(p[:, 0]) - 0.092, 0.0012) * (p[:, 1] < 0.0) * (p[:, 2] < 0.70))
    k = np.maximum(k, 0.7 * line(p[:, 0], 0.0013) * (p[:, 1] > 0))
    c = mix(c, C(136, 112, 118), 0.75 * k)
    g = np.exp(-((p[:, 2] - 0.575) / 0.02) ** 2)
    return mix(c, C(170, 146, 156), 0.35 * g), h - 0.0010 * k, r, m


def under(p, n):
    """Wine red brocade in the opening; black sleeves."""
    q = left(p)
    c, h, r, m = wine(p, n)
    lat = np.minimum(np.abs(np.sin((p[:, 0] + p[:, 2]) * 118)), np.abs(np.sin((p[:, 0] - p[:, 2]) * 118)))
    c = mix(c, C(78, 6, 24), 0.75 * smooth(0.16, 0.08, lat))
    c = mix(c, C(206, 128, 46), 0.75 * smooth(0.965, 0.985, np.abs(np.cos((p[:, 0] + p[:, 2]) * 118)) * np.abs(np.cos((p[:, 0] - p[:, 2]) * 118))))
    c = mix(c, C(210, 142, 50), smooth(0.0028, 0.0016, np.abs(p[:, 0] - 0.004)) * (p[:, 1] < 0))
    s, hs, rs, _ = black(p, n)
    k = smooth(0.090, 0.098, q[:, 0])
    return mix(c, s, k), h * (1 - k) + hs * k, r + (rs - r) * k, m


def scarf(p, n):
    c, h, r, m = crimson(p, n)
    an = np.arctan2(p[:, 0], -p[:, 1])
    k = np.sin(p[:, 2] * 330 + 2.4 * np.sin(an * 2 + 0.7) + 1.6 * an)
    k = np.where(p[:, 1] > 0.105, np.sin(p[:, 0] * 190 + p[:, 2] * 26), k)
    c = mix(c, C(112, 4, 24), 0.55 * smooth(-0.35, -0.95, k))
    return mix(c, C(250, 84, 80), 0.28 * smooth(0.4, 0.98, k)), h, r, m


def armband(p, n):
    c, h, r, m = crimson(p, n)
    q = left(p)
    ax = unit(WRIST - ELBOW)
    u = (q - ELBOW) @ ax
    o = unit(-PALM + ax * (PALM @ ax))
    d = q - ELBOW - np.outer(u, ax)
    a = np.arctan2(d @ np.cross(ax, o), d @ o)
    v = (u - sculpt.BRACER[0] + 0.020) / 0.014
    k = np.abs(v) - 0.62 * np.abs(np.sin(a * 6)) ** 0.7
    c = mix(c, C(96, 6, 22), 0.9 * smooth(0.10, -0.10, np.abs(k) - 0.16))
    return mix(c, C(222, 150, 56), smooth(0.80, 0.90, np.abs(v)) * smooth(1.15, 1.05, np.abs(v))), h, r, m


GOLD = C(168, 88, 26), C(230, 156, 54), C(255, 224, 148)


def gilt(p, n):
    g, f = fbm(p * 24, 71, 3), fbm(p * 90, 5, 2)
    c = mix(GOLD[0], GOLD[1], smooth(0.22, 0.55, g))
    c = mix(c, GOLD[2], 0.60 * smooth(0.0, 0.95, n[:, 2]) + 0.22 * smooth(0.58, 0.85, g))
    c = mix(c, GOLD[0] * 0.75, 0.50 * smooth(-0.2, -0.9, n[:, 2]) + 0.35 * smooth(0.34, 0.22, f))
    return c, 0.0005 * (g - 0.5) + 0.0003 * (f - 0.5), 0.34 + 0.16 * (g - 0.5), F(p, 0.25)


def leather(p, n):
    g, f = fbm(p * 34, 61, 3), fbm(p * 130, 7, 2)
    c = mix(C(48, 32, 38), C(86, 60, 62), smooth(0.25, 0.62, g))
    c = mix(c, C(142, 108, 104), 0.40 * smooth(0.3, 0.95, n[:, 2]) + 0.25 * smooth(0.62, 0.80, f))
    c = mix(c, C(30, 20, 26), 0.6 * smooth(0.36, 0.26, f))
    return c, 0.0008 * (g - 0.5) + 0.0006 * (f - 0.5), F(p, 0.52), Z(p)


def bead(p, n):
    g = fbm(p * 40, 11, 2)
    c = mix(C(34, 26, 38), C(60, 48, 62), smooth(0.3, 0.7, g))
    c = mix(c, C(134, 112, 140), 0.65 * smooth(0.15, 0.95, n @ unit(A(-0.3, -0.4, 0.85))))
    return mix(c, C(250, 238, 250), 0.80 * smooth(0.955, 0.985, n @ unit(A(-0.35, -0.60, 0.72)))), Z(p), F(p, 0.28), Z(p)


def redbead(p, n):
    return mix(np.tile(C(120, 20, 16), (len(p), 1)), C(232, 96, 60), smooth(0.0, 1, n[:, 2])), Z(p), F(p, 0.35), Z(p)


def cord(p, n):
    g = fbm(p * 60, 11, 2)
    c = mix(C(128, 8, 26), C(192, 22, 42), smooth(0.25, 0.6, g))
    return mix(c, C(240, 84, 84), 0.45 * smooth(0.1, 0.95, n[:, 2] * 0.6 - n[:, 1] * 0.5)), 0.0006 * (g - 0.5), F(p, 0.8), Z(p)


def sash(p, n):
    c, h, r, m = wine(p, n)
    c = mix(c, RED, F(p, 0.35))
    P = curve(np.array(SASH), 80)
    top, bot = P[0, 2], P[-1, 2] - 0.044
    t = (top - p[:, 2]) / (top - bot)
    cx = np.interp(-p[:, 2], -P[:, 2], P[:, 0])
    w = 0.027 + 0.019 * np.clip(t, 0, 1)
    u = (p[:, 0] - cx) / w
    k = np.sin(u * 7 + 0.8)
    c = mix(c, C(88, 4, 26), 0.50 * smooth(-0.3, -0.95, k))
    # gold flame rising from its foot
    x, y = p[:, 0] - cx, p[:, 2] - bot
    g, _, rg, _ = gilt(p, n)
    top_ = 0.050 + 0.030 * np.abs(np.sin(u * 4.2 + 0.7)) + 0.018 * np.sin(u * 9)
    nz = fbm(np.stack([x * 60 + 3 * np.sin(y * 70), y * 46, 0 * x], 1), 23, 2)
    fl = smooth(0.012, -0.004, y - top_ * 1.35) * smooth(0.012, 0.028, np.abs(nz - 0.50)) * 0
    curls = np.zeros(len(p))
    q = np.stack([x, y], 1)
    for cx_, cy_, r_, a0, tn, wd in ((-0.012, 0.060, 0.0165, -1.6, 5.4, 0.0040), (0.017, 0.082, 0.0140, -1.4, -5.4, 0.0036), (-0.016, 0.104, 0.0100, -1.2, 4.8, 0.0028), (0.010, 0.120, 0.0080, -1.6, -4.6, 0.0022)):
        s = np.linspace(0, 1, 12)
        a = a0 + tn * s
        rr = r_ * (1 - 0.75 * s)
        curls = np.maximum(curls, brush(q, np.stack([cx_ + rr * np.cos(a), cy_ + rr * np.sin(a)], 1), wd * (1 - 0.5 * s), 22, 0.0007))
    foot = y - 0.044 * np.abs(u)                                             # up from its pointed edge
    edge = np.maximum(smooth(0.0175, 0.0160, foot), smooth(0.86, 0.90, np.abs(u)) * (y < 0.120) * smooth(0.120, 0.095, y))
    k = np.maximum(np.maximum(curls, edge), fl)
    st = line(np.abs(u) - 0.84, 0.03) * (y > 0.11)
    c = mix(c, C(90, 6, 26), 0.6 * st)
    return mix(c, g, k), h + 0.0004 * k, r + (0.40 - r) * k, 0.15 * k


def sheath(p, n):
    q = (p - MOUTH_AT) @ sculpt.sword_frame()
    z = -q[:, 2]
    g = fbm(p * 30, 11, 2)
    c = mix(C(26, 22, 32), C(44, 38, 52), smooth(0.3, 0.7, g))
    c = mix(c, C(112, 100, 130), 0.45 * smooth(0.5, 1.0, n[:, 2]))
    y = q[:, 1] - sculpt.bow(-z)
    k = np.zeros(len(p))
    for a, b in ((0.150, 0.060), (0.235, 0.060), (0.320, 0.030)):                          # gold vines
        s = np.linspace(0, 1, 9)
        k = np.maximum(k, brush(np.stack([z, y], 1), np.stack([a + (s - 0.5) * b, 0.0085 * np.sin(s * 9.5 + a * 20)], 1), 0.0024 * np.sin(np.pi * s) + 0.0004, 20, 0.0006))
        k = np.maximum(k, brush(np.stack([z, y], 1), np.stack([a + (s - 0.3) * b * 0.6, 0.0110 * np.cos(s * 7 + a * 12)], 1), 0.0018 * np.sin(np.pi * s) + 0.0003, 20, 0.0006))
    G, _, rg, _ = gilt(p, n)
    return mix(c, G, k), Z(p), F(p, 0.30), 0.2 * k


def grip(p, n):
    """Black silk crossed over red: a row of diamonds down each side."""
    q = (p - MOUTH_AT) @ sculpt.sword_frame()
    a = np.arctan2(q[:, 1] / 0.0165, q[:, 0] / 0.0125)
    u, v = a / np.pi * 2, q[:, 2] / 0.0215
    d = np.abs(((u + 1) % 2) - 1) * 0.5 + np.abs((v % 1) - 0.5)                                 # diamonds on the flats and the edges
    d2 = np.abs((u % 2) - 1) * 0.5 + np.abs(((v + 0.5) % 1) - 0.5)
    d = np.minimum(d, d2)
    c = mix(np.tile(C(186, 24, 40), (len(p), 1)), C(250, 196, 150), smooth(0.16, 0.08, d))
    s, h, r, m = black(p, n)
    k = smooth(0.29, 0.33, d)
    return mix(c, s, k), 0.0012 * k, r, Z(p)


def steel(p, n):
    q = (p - MOUTH_AT) @ sculpt.sword_frame()
    y = q[:, 1] - sculpt.bow(q[:, 2])
    c = np.tile(C(214, 221, 236), (len(p), 1))
    wave = 0.0048 + 0.0014 * np.sin(q[:, 2] * 190) + 0.0008 * np.sin(q[:, 2] * 430)
    c = mix(c, C(244, 248, 255), smooth(wave - 0.0008, wave + 0.0008, y))
    c = mix(c, C(150, 157, 178), smooth(-0.008, -0.015, y) * 0.6)
    return c, Z(p), F(p, 0.24), F(p, 0.30)


def pants(p, n):
    c, h, r, m = black(p, n)
    q = left(p)
    k = line(p[:, 0], 0.0013) * (p[:, 2] > 0.42)
    a = np.arctan2(q[:, 0] - KNEE[0], -q[:, 1])
    f = np.sin(a * 8 + 1.2 * np.sin(p[:, 2] * 30)) * smooth(0.285, 0.215, p[:, 2])
    c = mix(c, C(14, 11, 18), 0.7 * k + 0.5 * smooth(0.1, -0.9, f) * smooth(0.285, 0.215, p[:, 2]))
    return mix(c, C(92, 84, 108), 0.25 * smooth(0.4, 1.0, f)), h, r, m


def wrap(p, n):
    c, h, r, m = linen(p, n)
    q = left(p)
    ax = unit(sculpt.SHIN[-1] - sculpt.SHIN[0])
    z = (q - sculpt.SHIN[0]) @ ax / (np.linalg.norm(sculpt.SHIN[-1] - sculpt.SHIN[0]) / 6)
    a = np.arctan2(q[:, 0] - 0.1, -q[:, 1])
    return mix(c, C(134, 108, 108), 0.8 * line((z - 0.05 * np.sin(a) + 0.5) % 1 - 0.5, 0.10)), h, r, m


PAINT = dict(head=head, paw=paw, hand=hand, claw=claw, eyes=eyes, under=under, coat=coat, skirt=skirt, pants=pants, scarf=scarf, wrap=wrap, leather=leather, gold=gilt, armband=armband, dark=black, bead=bead, redbead=redbead, cord=cord,
             sash=sash, sheath=sheath, steel=steel, grip=grip, **{'tail:' + n: tail(n) for n in TAILS})
FLAT = {k: C(200, 190, 190) for k in PAINT}
