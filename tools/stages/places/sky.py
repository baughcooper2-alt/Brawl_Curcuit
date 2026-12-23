"""The painted distance behind each place, and its signs. (plain Python + Pillow)
python sky.py <work folder> [place,place]      writes <place>_sky.png, <place>_signs.jpg
The camera looks 7 degrees down, so the horizon sits about a third of the way down the picture (HZ)."""
import os
import sys

import numpy as np
from PIL import Image, ImageDraw, ImageFilter, ImageFont

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, os.path.join(HERE, '../../fighters/kit'))
from sdf import fbm, noise, smooth  # noqa: E402

out = sys.argv[1]
FONTS = os.path.join(HERE, '../../../BrawlCircuit/Assets/BrawlCircuit/Resources/BrawlCircuit/Fonts/')
W, H, HZ = 2560, 1440, .36
yy, xx = np.mgrid[:H, :W]
u, v = xx / H, yy / H                                                       # u: 0 .. 1.78
P = np.stack([u.ravel(), v.ravel(), 0 * u.ravel()], 1)
K = lambda *c: np.array(c, float) / 255
F = lambda sx, sy, seed, o=3, dx=0., dy=0.: fbm(P * [sx, sy, 1] + [dx, dy, 0], seed, o).reshape(H, W)
mix = lambda a, b, t: a + (b - a) * np.clip(t, 0, 1)[..., None]
STROKE = F(9, 70, 90, 2)                                                    # brush marks lying flat


def ramp(stops):
    s = np.zeros((H, W, 3))
    for c in range(3):
        s[..., c] = np.interp(v, [q[0] for q in stops], [q[1][c] for q in stops])
    return s * (1 + .08 * (STROKE - .5))[..., None]


def clouds(s, dark, light, seed, lo=.5, hi=.64, sx=1.7, sy=5.2, warp=.22, sun=(.03, .16), amount=.9, where=1.0, gain=5):
    """Painted clouds, each lit on the side toward sun. dark, light: colours (or pictures)."""
    wx, wy = F(2.2, 2.2, seed + 1) - .5, F(2.2, 2.2, seed + 2, 3, 9, 9) - .5
    q = np.stack([(u + wx * warp).ravel() * sx, (v + wy * warp * .5).ravel() * sy, 0 * u.ravel()], 1)
    a, b = fbm(q, seed, 5).reshape(H, W), fbm(q + [sun[0], sun[1], 0], seed, 5).reshape(H, W)
    d = smooth(lo, hi, a) * where
    lit = np.clip((a - b) * gain + .45 + .4 * (STROKE - .5), 0, 1) ** 1.2
    return mix(s, dark + (light - dark) * lit[..., None], d * amount), d


def stars(s, n, seed, below=.34, col=(.86, .92, 1), hide=0):
    g = np.random.default_rng(seed)
    t = np.zeros((H, W))
    for x, y, m in zip(g.integers(3, W - 3, n), (g.random(n) * H * below).astype(int) + 3, g.random(n) ** 4):
        t[y, x] += .4 + .6 * m
        if m > .3:
            t[y - 1:y + 2, x] += .5 * m
            t[y, x - 1:x + 2] += .5 * m
        if m > .75:
            t[y - 4:y + 5, x] += .3
            t[y, x - 4:x + 5] += .3
    return s + t[..., None] * np.array(col) * (1 - hide)[..., None] if np.ndim(hide) else s + t[..., None] * np.array(col)


def ridge(base, amp, freq, seed, sharp=0.0, oct=5):
    """The height (v) of a skyline at each column."""
    x = np.stack([np.arange(W) / H * freq, np.full(W, seed * 1.7), np.zeros(W)], 1)
    n = fbm(x, seed, oct)
    if sharp:
        r = 1 - np.abs(fbm(x * 1.1 + 5, seed + 3, oct) - .5) * 4
        n = n * (1 - sharp) + r * sharp
    return base - amp * (n - .35)


def hills(s, line, top, foot, deep=.10, tex=.25, seed=1, lit=None):
    """Everything under a skyline: its colour fading to foot (mist) as it goes down."""
    d = v - line[None]
    m = smooth(-.0012, .0012, d)
    c = top + (foot - top) * np.clip(d / deep, 0, 1)[..., None]
    t = F(16, 30, seed + 40, 4)
    c = c * (1 + tex * (t - .5) * np.clip(1 - d / deep, 0, 1))[..., None]
    if lit is not None:                                                     # the side the light catches
        g = np.gradient(line) * H
        side = np.clip(-g * 1.2 + .3 + 1.4 * (F(26, 34, seed + 50, 3) - .5), 0, 1)
        c = mix(c, np.broadcast_to(lit, c.shape), side * np.clip(1 - d / deep, 0, 1) * .75)
    return mix(s, c, m)


def glow(s, x, y, r, col, a=1.0, p=1.3):
    d = np.hypot(u - x, (v - y))
    return s + (np.exp(-(d / r) ** p) * a)[..., None] * np.asarray(col)


def canopy():
    s = ramp([(0, K(56, 142, 204)), (.18, K(112, 190, 220)), (HZ, K(214, 236, 214)), (.55, K(150, 204, 178)), (1, K(60, 122, 104))])
    s = glow(s, .42, .05, .34, K(255, 236, 170), .55)
    s, _ = clouds(s, K(150, 188, 214), K(255, 250, 232), 21, .50, .60, 1.5, 3.4, .30, where=smooth(.40, .28, v))
    for k, (b, a, f, c) in enumerate(((HZ - .05, .22, 1.7, K(168, 208, 214)), (HZ - .005, .20, 2.3, K(140, 192, 186)))):
        s = hills(s, ridge(b, a, f, 5 + k * 3), c, K(206, 232, 220), .12, .3, k, lit=np.clip(c * 1.12, 0, 1))
    g, tx = np.random.default_rng(3), F(60, 60, 33, 3)                        # the forest: crown over crown, back to front, out of the mist
    for q in range(1900):
        t = (q / 1900) ** .8
        r = .012 + .055 * t ** 1.4
        cx, cy = g.uniform(-.05, 1.83), HZ + .005 + .62 * t ** 1.3 + g.uniform(-.02, .02)
        cy -= .055 * (1 - .5 * t) * np.sin(cx * 4.1 + 1.0 + 2 * t) + .03 * (1 - t) * np.sin(cx * 9)
        i0, i1, j0, j1 = [int(max(0, z)) for z in ((cy - 1.3 * r) * H, (cy + 3.2 * r) * H, (cx - 1.4 * r) * H, (cx + 1.4 * r) * H)]
        if i1 <= i0 or j1 <= j0 or i0 >= H or j0 >= W:
            continue
        uu, vv, n = (u[i0:i1, j0:j1] - cx) / r, (v[i0:i1, j0:j1] - cy) / r, (tx[i0:i1, j0:j1] - .5) * (.45 + .3 * t)
        d = np.hypot(uu, np.where(vv < 0, vv * 1.25, vv * .32)) + n * .9
        m = smooth(1.0, .93, d)
        base = K(170, 206, 200) + (K(44, 112, 74) - K(170, 206, 200)) * min(1, t * 1.25) ** .7
        base = base * g.uniform(.90, 1.10) * [1, 1, g.uniform(.88, 1.06)]
        lit = np.clip(.55 - .55 * vv - .30 * uu + n * 2.6, 0, 1.25)
        c = base * (.66 + .56 * lit)[..., None]
        c = mix(c, np.broadcast_to(K(196, 226, 206), c.shape), np.clip(vv / 3.0, 0, 1) * (.75 - .35 * t))
        s[i0:i1, j0:j1] = mix(s[i0:i1, j0:j1], c, m)
    for x, top, h, w in ((1.32, HZ - .02, .10, .010), (1.345, HZ - .01, .09, .005), (.36, HZ + .03, .09, .008)):      # far waterfalls
        q = smooth(w, w * .5, np.abs(u - x + .003 * np.sin(v * 90))) * (v > top) * smooth(top + h, top + h * .5, v)
        s = mix(s, np.broadcast_to(K(238, 250, 250), s.shape), q * .9)
    a = np.arctan2(v - .02, u - .42)                                          # sunbeams
    ray = smooth(.35, .95, noise(np.stack([a.ravel() * 9, 0 * u.ravel(), 0 * u.ravel()], 1), 5).reshape(H, W)) * np.exp(-np.hypot(u - .42, v) / .5)
    return s + (.13 * ray)[..., None] * K(255, 240, 180)


def nightshift():
    s = ramp([(0, K(16, 14, 48)), (.20, K(44, 28, 98)), (HZ, K(128, 52, 138)), (.50, K(78, 40, 118)), (1, K(22, 18, 54))])
    s = stars(s, 700, 3, .26)
    s = glow(s, 1.36, .13, .20, K(255, 150, 210), .22)
    r = np.hypot(u - 1.36, v - .13)
    mo = K(250, 214, 210) * (.74 + .30 * F(24, 24, 14))[..., None]
    s = mix(s, mo, smooth(.062, .0605, r))
    s, _ = clouds(s, K(54, 34, 108), K(232, 96, 168), 33, .52, .62, 1.6, 6.5, .2, (.02, -.12), .8, where=smooth(.42, .30, v) * smooth(.02, .16, v))
    g = np.random.default_rng(5)
    for k, (b, hh, cw, c, ln) in enumerate(((HZ + .05, .17, .026, K(92, 52, 138), .55), (HZ + .10, .20, .036, K(60, 40, 112), .8), (HZ + .20, .26, .052, K(38, 28, 82), 1.0))):
        x = -.02
        img = Image.fromarray((np.clip(s, 0, 1) * 255).astype(np.uint8))
        d = ImageDraw.Draw(img)
        q = lambda c_: tuple(int(255 * min(1, max(0, z))) for z in c_)
        while x < 1.8:
            w, top = cw * g.uniform(.6, 1.7), b - hh * g.uniform(.2, 1) ** 1.4
            col = c * g.uniform(.86, 1.12)
            d.rectangle([x * H, top * H, (x + w) * H, H], fill=q(col))
            if g.random() < .4:
                d.rectangle([(x + w * .3) * H, (top - .014) * H, (x + w * .7) * H, top * H], fill=q(col))
            if g.random() < .3:
                d.line([((x + w / 2) * H, (top - .05) * H), ((x + w / 2) * H, top * H)], fill=q(col), width=3)
                d.ellipse([(x + w / 2) * H - 4, (top - .05) * H - 4, (x + w / 2) * H + 4, (top - .05) * H + 4], fill=(255, 90, 90))
            sz = .0042 + .0012 * k
            wc = [K(255, 206, 120), K(120, 226, 255), K(255, 130, 200), K(255, 236, 190)][g.integers(4)]
            for iy in range(int(.30 / (sz * 2.4))):
                for ix in range(int(w / (sz * 2.0)) - 1):
                    if g.random() < .36:
                        a, e = (x + sz * 1.2 + ix * sz * 2) * H, (top + sz * 2 + iy * sz * 2.4) * H
                        d.rectangle([a, e, a + sz * H, e + sz * 1.3 * H], fill=q(mix(col[None], wc, np.array([ln * g.uniform(.4, .95)]))[0]))
            if g.random() < .45:                                              # a strip of neon up the side
                nc = [K(255, 60, 170), K(60, 230, 255), K(255, 190, 70), K(150, 90, 255)][g.integers(4)]
                d.rectangle([(x + w * .88) * H, (top + .01) * H, (x + w * .88) * H + 3 + k, (top + .01 + g.uniform(.04, .16)) * H], fill=q(nc))
            x += w * g.uniform(.92, 1.25)
        a = np.asarray(img, float) / 255
        bl = np.asarray(img.filter(ImageFilter.GaussianBlur(10)), float) / 255
        s = np.clip(a + np.clip(bl - .40, 0, 1) * .25, 0, 1)
        s = mix(s, np.broadcast_to(K(168, 62, 160), s.shape), smooth(b - .06, b + .10, v) * (.34 - .08 * k))
    return s


def redrock():
    s = ramp([(0, K(72, 48, 122)), (.12, K(142, 70, 138)), (.24, K(232, 116, 98)), (HZ, K(255, 196, 108)), (.5, K(222, 122, 80)), (1, K(120, 58, 58))])
    s = glow(s, .60, HZ - .045, .26, K(255, 214, 130), .50)
    r = np.hypot(u - .60, v - HZ + .045)
    s = mix(s, np.broadcast_to(K(255, 244, 204), s.shape), smooth(.058, .056, r))
    s, _ = clouds(s, K(150, 70, 124), K(255, 176, 120), 44, .50, .60, 1.2, 11, .16, (0, -.18), .9, where=smooth(.36, .24, v))
    g = np.random.default_rng(8)
    for k, (b, c) in enumerate(((HZ + .015, K(206, 110, 104)), (HZ + .055, K(184, 78, 70)), (HZ + .11, K(150, 56, 50)))):
        x = np.arange(W) / H
        l = np.full(W, b) - .008 * (fbm(np.stack([x * 8, 0 * x, 0 * x], 1), k, 3) - .5)
        for i in range(9 - 2 * k):                                            # mesas and buttes
            c0, w, h = g.uniform(-.05, 1.85), g.uniform(.03, .16) * (1 + .5 * k), g.uniform(.05, .13) * (1 + .15 * k)
            if .42 < c0 < .80 and k < 2:
                continue
            e = np.clip((w - np.abs(x - c0)) / (.012 + .3 * w * (g.random() < .4)), 0, 1)
            e = np.floor(e * 3.2) / 3.2 * .7 + e * .3
            l = np.minimum(l, b - h * e - .006 * (fbm(np.stack([x * 40, 0 * x + i, 0 * x], 1), i, 2) - .5) * (e > .5))
        s = hills(s, l, c, mix(c[None, None], K(250, 170, 112), np.full((1, 1), .55))[0, 0], .13, .5, 60 + k, lit=np.clip(c * 1.3 + K(60, 30, 0), 0, 1))
        m = (v > l[None]) * smooth(.13, 0, v - l[None])
        s = mix(s, s * .80, m * smooth(.1, .5, np.sin(v * (420 - 60 * k) + 5 * F(6, 6, 9 + k))) * .8)      # the rock's bands
    return s


def moonreed():
    s = ramp([(0, K(18, 26, 70)), (.16, K(38, 62, 116)), (HZ, K(114, 156, 170)), (.5, K(66, 122, 138)), (1, K(20, 56, 78))])
    s = stars(s, 1000, 6, .30)
    mx, my = 1.18, .155
    s = glow(s, mx, my, .24, K(210, 226, 255), .42)
    d = np.minimum(smooth(.106, .104, np.hypot(u - mx, v - my)), smooth(.093, .095, np.hypot(u - mx + .042, v - my + .018)))
    s = mix(s, K(255, 244, 204) * (.86 + .22 * F(20, 20, 14))[..., None], d)
    s, _ = clouds(s, K(56, 74, 126), K(196, 188, 210), 55, .52, .62, 1.1, 9, .25, (-.03, .12), .75, where=smooth(.36, .26, v))
    for k, (b, a, f, c) in enumerate(((HZ - .01, .26, 1.5, K(92, 134, 160)), (HZ + .03, .22, 2.2, K(62, 104, 136)), (HZ + .09, .18, 3.0, K(38, 78, 106)))):
        l = ridge(b, a, f, 15 + k * 4, .45)
        s = hills(s, l, c, K(150, 186, 194) * (1 - .12 * k), .10, .5, 20 + k, lit=np.clip(c * 1.35 + .03, 0, 1))
    return s


def aurora():
    s = ramp([(0, K(8, 14, 44)), (.18, K(18, 38, 88)), (HZ, K(62, 120, 160)), (.5, K(52, 92, 142)), (1, K(26, 44, 92))])
    s = stars(s, 1300, 9, .34)
    lit = np.zeros((H, W, 3))
    for k, (c0, a, f, ca, cb, h) in enumerate(((.235, .060, 2.3, K(70, 255, 170), K(60, 120, 255), .19), (.17, .075, 1.7, K(60, 236, 226), K(170, 80, 255), .16), (.285, .04, 3.1, K(140, 255, 150), K(40, 190, 220), .13))):
        x = u + .10 * np.sin(u * 5 + k)
        l = c0 + a * np.sin(u * f * 2.1 + k * 2.2) + a * .6 * np.sin(u * f * 4.7 + k)
        t = (l - v) / h                                                       # 0 at the curtain's hem, up to 1
        ray = .45 + .8 * fbm(np.stack([(x * 34).ravel(), (v * 1.4).ravel(), np.full(u.size, k * 7.)], 1), 70 + k, 3).reshape(H, W) ** 1.6
        b = smooth(-.05, .04, t) * np.exp(-np.maximum(t, 0) * 2.6) * ray * (.45 + .75 * noise(np.stack([(u * 2.2).ravel(), np.full(u.size, k * 3.), 0 * u.ravel()], 1), 5 + k).reshape(H, W))
        lit += b[..., None] * (ca + (cb - ca) * np.clip(t * 1.5, 0, 1)[..., None]) * .95
    s = 1 - (1 - np.clip(s, 0, 1)) * (1 - np.clip(lit, 0, 1))
    for k, (b, a, f, c, li) in enumerate(((HZ + .0, .20, 2.4, K(74, 112, 168), K(176, 232, 236)), (HZ + .055, .20, 3.2, K(56, 86, 146), K(170, 214, 240)), (HZ + .12, .15, 4.2, K(44, 68, 126), K(140, 184, 226)))):
        l = ridge(b, a, f, 25 + k * 5, .7)
        s = hills(s, l, c, K(110, 160, 200) * (1 - .1 * k), .13, .5, 30 + k, lit=li)
    return s


def tidebreak():
    s = ramp([(0, K(34, 54, 86)), (.14, K(62, 100, 122)), (.26, K(196, 142, 110)), (HZ, K(255, 202, 122)), (HZ + .002, K(116, 142, 140)), (.5, K(44, 104, 116)), (1, K(16, 54, 74))])
    s = glow(s, 1.20, HZ - .03, .30, K(255, 190, 104), .50)
    r = np.hypot(u - 1.20, v - HZ + .028)
    s = mix(s, np.broadcast_to(K(255, 240, 196), s.shape), smooth(.040, .038, r) * (v < HZ))
    warm = np.exp(-np.hypot((u - 1.2) * .8, (v - HZ) * 1.8) / .34)[..., None]
    s, _ = clouds(s, K(40, 56, 84), K(120, 140, 156) + (K(255, 170, 104) - K(120, 140, 156)) * warm, 66, .43, .56, 1.3, 4.6, .32, (.03, -.17), .95, where=smooth(HZ - .02, HZ - .12, v), gain=6)
    s, _ = clouds(s, K(30, 42, 70), K(92, 112, 134) + (K(240, 140, 96) - K(92, 112, 134)) * warm, 77, .50, .60, 1.9, 7, .25, (.02, -.14), .85, where=smooth(HZ - .07, HZ - .20, v))
    sea = smooth(HZ - .0005, HZ + .0015, v)
    gl = smooth(.50, .72, F(26, 260, 12, 2)) * np.exp(-np.abs(u - 1.2) / (.05 + (v - HZ).clip(0) * 1.6))
    s = mix(s, s + gl[..., None] * K(255, 200, 130) * .8 - (.10 * F(12, 120, 13))[..., None], sea)
    l = np.minimum(ridge(HZ + .006, .05, 3, 41), np.where(np.abs(np.arange(W) / H - .30) < .28, ridge(HZ + .012, .12, 2.4, 45, .4), 1))     # headlands
    keep = (v < HZ + .008) & (np.abs(u - 1.2) > .16)
    return np.where(keep[..., None], hills(s, l, K(70, 86, 106), K(130, 126, 124), .06, .4, 50, lit=K(190, 140, 112)), s)


# --- signs: every place's boards, four across and four down ------------------------------------------------------------------------------
f = lambda n, s: ImageFont.truetype(FONTS + n, s)
BIG, FAT = 'PassionOne-Bold.ttf', 'BarlowCondensed-ExtraBoldItalic.ttf'
SIGNS = {                                                                   # words, back, ink, edge
    'canopy': [('CANOPY|OUTPOST', (96, 62, 38), (246, 224, 160), (60, 38, 26)), ('BRAWL|CIRCUIT', (46, 104, 78), (250, 214, 110), (24, 60, 46)), ('FRUIT|BAR', (190, 84, 44), (255, 236, 190), (110, 44, 26)), ('TREE TOP|SEATS', (70, 92, 52), (240, 232, 180), (40, 56, 32)),
               ('LAB 7', (44, 66, 84), (130, 240, 226), (24, 38, 50)), ('MIND THE|VINES', (214, 168, 58), (58, 40, 26), (120, 84, 30)), ('TO THE|FALLS', (96, 62, 38), (246, 224, 160), (60, 38, 26)), ('GO APE!', (150, 48, 44), (255, 226, 150), (84, 26, 28))],
    'nightshift': [('NOODLES', (34, 14, 44), (255, 84, 172), (255, 84, 172)), ('ARCADE', (12, 24, 54), (86, 236, 255), (86, 236, 255)), ('OPEN|LATE', (40, 20, 20), (255, 200, 80), (255, 120, 60)), ('BRAWL|CIRCUIT', (20, 14, 48), (255, 214, 90), (120, 96, 255)),
                   ('RADIO', (18, 34, 34), (110, 255, 176), (110, 255, 176)), ('HOTEL', (44, 12, 30), (255, 96, 120), (255, 96, 120)), ('NIGHT|SHIFT', (16, 12, 44), (90, 230, 255), (255, 80, 180)), ('24 HRS', (30, 26, 12), (255, 226, 110), (255, 226, 110))],
    'redrock': [('REDROCK|SPEEDWAY', (190, 62, 38), (255, 240, 210), (70, 28, 26)), ('BRAWL|CIRCUIT', (38, 40, 52), (255, 190, 66), (230, 110, 44)), ('FUEL', (226, 150, 44), (50, 32, 28), (90, 50, 26)), ('OVERDRIVE', (36, 74, 92), (255, 232, 190), (18, 40, 52)),
                ('HOT CHILI', (150, 40, 36), (255, 214, 96), (80, 20, 24)), ('PIT LANE', (236, 226, 204), (170, 52, 38), (170, 52, 38)), ('LAP 9', (28, 28, 36), (255, 150, 60), (90, 90, 100)), ('DUST|DEVILS', (92, 52, 40), (250, 220, 170), (52, 28, 24))],
    'moonreed': [('MOON|REED', (122, 34, 42), (250, 220, 150), (66, 18, 28)), ('BRAWL|CIRCUIT', (32, 52, 88), (246, 222, 160), (176, 132, 66)), ('TEA', (52, 84, 72), (244, 232, 196), (28, 48, 42)), ('LANTERN|NIGHT', (90, 40, 74), (255, 206, 120), (50, 22, 44)),
                 ('QUIET|PLEASE', (232, 220, 190), (104, 44, 44), (130, 92, 60)), ('BOATS', (58, 44, 40), (236, 214, 170), (34, 26, 26)), ('RICE|CAKES', (170, 92, 44), (255, 240, 208), (92, 46, 26)), ('SHRINE', (122, 34, 42), (250, 220, 150), (66, 18, 28))],
    'aurora': [('AURORA|REACTOR', (24, 50, 86), (150, 255, 224), (90, 200, 220)), ('BRAWL|CIRCUIT', (34, 34, 76), (255, 216, 110), (120, 220, 240)), ('HOT COCOA', (142, 58, 44), (255, 240, 220), (80, 30, 28)), ('WARM UP|HERE', (232, 140, 48), (44, 30, 40), (120, 66, 30)),
               ('CORE 3', (20, 34, 48), (120, 255, 190), (70, 120, 130)), ('THIN ICE', (236, 240, 246), (190, 52, 52), (190, 52, 52)), ('DECK C', (52, 72, 104), (232, 244, 255), (28, 40, 64)), ('STAY|FROSTY', (42, 110, 150), (240, 252, 255), (22, 60, 92))],
    'tidebreak': [('TIDEBREAK|HARBOR', (30, 72, 92), (250, 232, 190), (16, 40, 56)), ('BRAWL|CIRCUIT', (160, 52, 44), (255, 226, 150), (84, 26, 30)), ('FISH|MARKET', (226, 214, 184), (36, 78, 104), (36, 78, 104)), ('THE DRY|DOCK', (92, 58, 40), (250, 220, 160), (50, 30, 26)),
                  ('BAIT', (232, 170, 52), (54, 40, 40), (130, 86, 32)), ('PIER 9', (40, 52, 66), (240, 240, 230), (20, 28, 38)), ('HOT|CHOWDER', (190, 72, 44), (255, 240, 210), (100, 34, 28)), ('NO WAKE', (240, 238, 230), (190, 44, 44), (190, 44, 44))],
}


def signs(name):
    """4 x 2 boards of 512 x 256."""
    im = Image.new('RGB', (2048, 512))
    for i, (t, bk, ink, ed) in enumerate(SIGNS[name]):
        b = Image.new('RGB', (1024, 512), bk)
        d = ImageDraw.Draw(b)
        d.rectangle([14, 14, 1009, 497], outline=ed, width=22)
        L = t.split('|')
        fn = FAT if name in ('nightshift', 'aurora', 'redrock') else BIG
        s = 400 if len(L) == 1 else 232
        while max(d.textlength(q, f(fn, s)) for q in L) > 880:
            s -= 6
        for j, q in enumerate(L):
            d.text((512, 262 + (j - (len(L) - 1) / 2) * s * .92), q, ink, f(fn, s), anchor='mm')
        if name == 'nightshift':
            g = b.filter(ImageFilter.GaussianBlur(20))
            b = Image.fromarray(np.clip(np.asarray(b, float) + np.asarray(g, float) * .8, 0, 255).astype(np.uint8))
        im.paste(b.resize((512, 256), Image.LANCZOS), (i % 4 * 512, i // 4 * 256))
    a = np.asarray(im, float) / 255
    y, x = np.mgrid[:512, :2048]
    q = np.stack([x.ravel() / 90, y.ravel() / 90, 0 * x.ravel()], 1)
    if name not in ('nightshift',):
        w = fbm(q, 4, 4).reshape(512, 2048)
        g = fbm(q * [1.2, 22, 1], 6, 2).reshape(512, 2048)
        a = a * (.76 + .30 * w + .20 * (g - .5))[..., None]
        chip = smooth(.66, .72, fbm(q * 9, 9, 3).reshape(512, 2048))
        a = a * (1 - .35 * chip[..., None])
    Image.fromarray((np.clip(a, 0, 1) * 255).astype(np.uint8)).save(os.path.join(out, name + '_signs.jpg'), quality=92)


for n in (sys.argv[2].split(',') if len(sys.argv) > 2 else SIGNS):
    signs(n)
    Image.fromarray((np.clip(globals()[n](), 0, 1) * 255 + .5).astype(np.uint8)).save(os.path.join(out, n + '_sky.png'))
    print(n, flush=True)
