"""The arena's printed things: the light-up boards round the bowl, the cloth banners, the painted night sky. (plain Python + Pillow)
python art.py <work folder> <StreamingAssets>"""
import os
import sys

import numpy as np
from PIL import Image, ImageDraw, ImageFilter, ImageFont

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, os.path.join(HERE, '../../fighters/kit'))
from sdf import fbm, noise, smooth  # noqa: E402

out, sa = sys.argv[1:3]
FONTS = os.path.join(HERE, '../../../BrawlCircuit/Assets/BrawlCircuit/Resources/BrawlCircuit/Fonts/')
font = lambda n, s: ImageFont.truetype(FONTS + n, s)
BOLT = [(.42, 0), (.98, 0), (.62, .40), (1.0, .40), (.18, 1.0), (.40, .54), (.04, .54)]


def bolt(d, x, y, h, col):
    d.polygon([(x + a * h * .62, y + b * h) for a, b in BOLT], fill=col)


def board(name, w, h, words, back, cols):
    im = Image.new('RGB', (w, h), back)
    d = ImageDraw.Draw(im)
    f = font('BarlowCondensed-ExtraBoldItalic.ttf', int(h * .86))
    wide = [d.textlength(t, f) for t in words]
    gap = (w - sum(wide)) / len(words)
    x = gap / 2
    for i, (t, l) in enumerate(zip(words, wide)):
        d.text((x, h * .47), t, cols[i % len(cols)], f, anchor='lm')
        x += l
        bolt(d, x + gap / 2 - h * .2, h * .18, h * .64, cols[(i + 1) % len(cols)])
        x += gap
    a = np.asarray(im, float) / 255
    g = np.asarray(im.filter(ImageFilter.GaussianBlur(h * .10)), float) / 255
    a = np.clip(a * .92 + g * .45, 0, 1)
    yy, xx = np.mgrid[:h, :w]
    a *= (.80 + .20 * (np.sin(xx * np.pi / 2) ** 2 * np.sin(yy * np.pi / 2) ** 2))[..., None]              # the lamps' grid
    a *= (.94 + .10 * noise(np.stack([xx.ravel() / 90, yy.ravel() / 40, 0 * xx.ravel()], 1), 3).reshape(h, w))[..., None]
    Image.fromarray((np.clip(a, 0, 1) * 255).astype(np.uint8)).save(os.path.join(out, name), quality=92)


board('ribbon.jpg', 2048, 64, ['BRAWL CIRCUIT', 'ENTER THE RING', 'WHO WANTS IT MORE', 'TONIGHT LIVE'], (8, 18, 46), [(255, 190, 60), (110, 226, 255)])
board('ads.jpg', 2048, 128, ['BRAWL CIRCUIT', 'THE BIG BRAWL'], (18, 26, 62), [(255, 196, 74), (240, 244, 255), (110, 226, 255)])


# --- banners --------------------------------------------------------------------------------------------------------------------
W, H, SS = 256, 704, 3
CLOTH = [((40, 62, 124), (232, 178, 74)), ((138, 44, 40), (236, 208, 160)), ((70, 44, 112), (214, 160, 236)), ((176, 116, 34), (52, 34, 28)), ((30, 92, 104), (238, 214, 160))]


def emblem(d, k, c, s, col, back):
    x, y = c
    P = lambda *q: d.polygon([(x + a * s, y + b * s) for a, b in q], fill=col)
    if k == 0:
        bolt(d, x - s * .62, y - s, 2 * s, col)
    elif k == 1:                                                            # three claw cuts
        for o in (-.62, 0, .62):
            P((o + .30, -1), (o + .42, -.6), (o + .10, .35), (o - .34, 1), (o - .20, .2), (o + .06, -.5))
    elif k == 2:                                                            # a bat, wings up
        R = [(0, -.34), (.12, -.52), (.20, -.30), (.42, -.42), (1.05, -.62), (1.0, .05), (.86, .42), (.70, .16), (.50, .50), (.32, .22), (.14, .62), (0, .86)]
        P(*R, *[(-a, b) for a, b in R[::-1]])
    elif k == 3:                                                            # a gear and a wrench's jaw
        for i in range(8):
            a = i * np.pi / 4
            u, v = np.array([np.cos(a), np.sin(a)]), np.array([-np.sin(a), np.cos(a)])
            P(*[tuple(u * r + v * q) for r, q in ((.6, -.2), (1.0, -.14), (1.0, .14), (.6, .2))])
        d.ellipse([x - s * .74, y - s * .74, x + s * .74, y + s * .74], fill=col)
        d.ellipse([x - s * .34, y - s * .34, x + s * .34, y + s * .34], fill=back)
    else:                                                                   # a crown
        P((-.95, .62), (-1.0, -.45), (-.48, .02), (0, -.80), (.48, .02), (1.0, -.45), (.95, .62))
        d.rectangle([x - s * .95, y + s * .72, x + s * .95, y + s * .92], fill=col)


sheet = np.zeros((H, W * 5, 3))
for k, (cl, em) in enumerate(CLOTH):
    im = Image.new('RGB', (W * SS, H * SS), cl)
    d = ImageDraw.Draw(im)
    w, h = W * SS, H * SS
    for i, y in ((7, 20), (4, 34)):
        d.rectangle([y * SS, y * SS, w - y * SS, h - y * SS], outline=em, width=i * SS // 2)
    emblem(d, k, (w / 2, h * .36), w * .30, em, cl)
    f = font('PassionOne-Bold.ttf', 74 * SS)
    for i, t in enumerate(('BRAWL', 'CIRCUIT')):
        d.text((w / 2, h * (.665 + .105 * i)), t, em, font('PassionOne-Bold.ttf', (64 if i == 0 else 54) * SS), anchor='mm')
    a = np.asarray(im.resize((W, H), Image.LANCZOS), float) / 255
    yy, xx = np.mgrid[:H, :W]
    p = np.stack([xx.ravel(), yy.ravel(), np.full(xx.size, k * 50.)], 1)
    fold = np.sin(xx / W * 9.5 + .9 * np.sin(yy / 160 + k) + k) * (.35 + .65 * yy / H)
    t = fbm(p * [.012, .010, 1], k, 3).reshape(H, W)
    br = fbm(p * [.22, .018, 1], 9 + k, 2).reshape(H, W)
    fade = smooth(.60, .72, fbm(p * [.05, .05, 1], 5 + k, 3).reshape(H, W))
    a = a * (.80 + .20 * fold + .34 * (t - .5) + .22 * (br - .5))[..., None]
    a = a * (1 - .30 * fade[..., None]) + np.array([.5, .46, .42]) * .16 * fade[..., None]
    a *= (1 - .35 * smooth(.80, 1.0, yy / H))[..., None]
    sheet[:, k * W:(k + 1) * W] = a
Image.fromarray((np.clip(sheet, 0, 1) * 255).astype(np.uint8)).save(os.path.join(out, 'banners.jpg'), quality=92)


# --- the sky ----------------------------------------------------------------------------------------------------------------------
W, H = 2560, 1440
yy, xx = np.mgrid[:H, :W]
u, v = xx / H, yy / H                                                      # v: 0 top .. 1 bottom
K = lambda *c: np.array(c, float) / 255
stops = [(0, K(12, 16, 44)), (.28, K(24, 32, 82)), (.50, K(52, 54, 118)), (.66, K(98, 76, 132)), (.80, K(150, 96, 120)), (1, K(96, 64, 92))]
sky = np.zeros((H, W, 3))
for c in range(3):
    sky[..., c] = np.interp(v, [s[0] for s in stops], [s[1][c] for s in stops])
p = np.stack([u.ravel(), v.ravel(), 0 * u.ravel()], 1)
wx = fbm(p * 2.2, 71, 3).reshape(H, W) - .5
wy = fbm(p * 2.2 + 9, 72, 3).reshape(H, W) - .5
q = np.stack([(u + wx * .22).ravel() * 1.7, (v + wy * .10).ravel() * 5.2, 0 * u.ravel()], 1)
cl = fbm(q, 80, 5).reshape(H, W)
cl2 = fbm(q + [.035, .16, 0], 80, 5).reshape(H, W)                           # the same clouds a little higher: which side is lit
dens = smooth(.50, .66, cl + .10 * (v - .45))
lit = np.clip((cl - cl2) * 5 + .45, 0, 1)
stroke = fbm(np.stack([(u + wx * .3).ravel() * 9, (v + wy * .2).ravel() * 74, 0 * u.ravel()], 1), 90, 2).reshape(H, W)
low = smooth(.25, .85, v)[..., None]
shade_, light_ = K(30, 34, 80) * (1 - low) + K(92, 62, 108) * low, K(92, 104, 176) * (1 - low) + K(236, 158, 132) * low
cloud = shade_ + (light_ - shade_) * (np.clip(lit + .5 * (stroke - .5), 0, 1) ** 1.2)[..., None]
sky = sky * (1 + .10 * (stroke - .5))[..., None]
rng = np.random.default_rng(4)
star = np.zeros((H, W))
for x, y, m in zip(rng.integers(2, W - 2, 900), (rng.random(900) ** 1.5 * H * .62).astype(int), rng.random(900) ** 5):
    y = max(2, y)
    star[y, x] += .35 + .65 * m
    if m > .35:
        star[y - 1:y + 2, x] += .45 * m
        star[y, x - 1:x + 2] += .45 * m
sky += star[..., None] * np.array([.86, .92, 1.0]) * (1 - dens[..., None]) * (1 - smooth(.45, .65, v))[..., None]
mx, my, mr = 2.0 * .66, .17, .052                                             # the moon, a painted disc with its glow
r = np.hypot(u - mx, v - my)
sky += (np.exp(-(r / .20) ** 1.3) * .22)[..., None] * K(170, 190, 255)
disc = smooth(mr + .0015, mr - .0015, r)
mo = K(236, 232, 214) * (.80 + .30 * fbm(p * 26, 14, 3).reshape(H, W))[..., None]
sky = sky * (1 - disc[..., None]) + mo * disc[..., None]
sky = sky * (1 - .82 * dens[..., None]) + cloud * .82 * dens[..., None]
Image.fromarray((np.clip(sky, 0, 1) * 255 + .5).astype(np.uint8)).save(os.path.join(out, 'sky.png'))
