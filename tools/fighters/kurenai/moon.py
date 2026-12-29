"""Kurenai's ultimate, "NINE CRIMSON MOONS": a courtyard under a red moon, 10.5 s (data/breakers.json "scenes", played by
Runtime/View/BreakerScene.cs), with its painted sky and spirits (backdrops/kurenai_*) and its furniture (models/props/kurenai_*):

    python moon.py            the scene and the furniture         python moon.py --paint      the pictures too

They land in the courtyard. A hand at the sword; she walks toward them, tails of red light rising behind her. The light goes; two eyes are left.
Nine of her cut them, faster and faster, a new shot every two cuts, then stillness. She comes down out of the moon with a fox the size of a
house at her back; the world goes flat red for the blow, and the ground splits. She turns away and puts the sword home, slowly, closer and
closer; it clicks, and the picture itself is cut in two (GameUI.Slice.cs) onto the match, where the nine cuts land (moves.py, breakerThrow).
Times in seconds, lengths in her heights: +x to the right (yaw 0 faces it, 90 the camera), the camera looks from -z."""
import json
import os
import sys
import uuid

import numpy as np

H = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, os.path.join(H, '../kit'))
import acts  # noqa: E402,F401
from propkit import O, box, flat, rot, tube, write  # noqa: E402
from states import C, CLIP_OF  # noqa: E402

A_ = os.path.join(H, '../../../BrawlCircuit/Assets/StreamingAssets')
DATA = os.path.join(A_, 'data/breakers.json')
K, V, N0 = 0, 1, 2                                                          # her, them, the first of the nine
HITS = [f / 60 for f in (232, 248, 263, 276, 288, 298, 306, 313, 326)]      # (moves.py, breaker.sceneHits)
SLAM, END = 440 / 60, 630 / 60
FALL, HAND, COME, DARK, OPEN, LIT = 0.62, 1.12, 1.80, 2.72, 3.05, HITS[0] - 0.22
UP, AWAY, HILT = 5.92, 8.25, 9.40                                           # (she leaps; she has turned away; close on her hands)
CLICK, LAST = END - 0.15, 9.85
VX = 2.6                                                                    # where they stand


# --- pictures ------------------------------------------------------------------------------------------------------------------------------
BG = '#1a0a15'


def png(name, im):
    p = os.path.join(A_, 'backdrops', name + '.png')
    im.save(p, optimize=True)
    if not os.path.exists(p + '.meta'):
        open(p + '.meta', 'w', newline='\n').write('fileFormatVersion: 2\nguid: %s\nDefaultImporter:\n  externalObjects: {}\n  userData: \n  assetBundleName: \n  assetBundleVariant: \n' % uuid.uuid4().hex)


def paint():
    from PIL import Image, ImageDraw, ImageFilter
    rng = np.random.default_rng(9)

    def cloud(w, h, sx, sy, o=5):
        out = np.zeros((h, w))
        for k in range(o):
            g = rng.random((max(2, int(sy * 2 ** k) + 1), max(2, int(sx * 2 ** k) + 1)))
            out += np.asarray(Image.fromarray((g * 255).astype(np.uint8)).resize((w, h), Image.BICUBIC), float) / 255 / 2 ** k
        return (out - out.min()) / np.ptp(out)

    W, HH = 2048, 1024
    y, x = np.mgrid[0:HH, 0:W].astype(float)
    v = y / HH
    mixc = lambda a, b, t: a + (np.asarray(b, float) - a) * np.clip(t, 0, 1)[..., None]
    c = mixc(np.zeros((HH, W, 3)) + (20, 8, 22), (112, 22, 38), v ** 1.4 * 1.25)
    mx, my, r = 1180, 400, 262
    d = np.hypot(x - mx, y - my)
    c = mixc(c, (205, 40, 48), np.exp(-np.clip(d - r, 0, None) / 150) * .75)
    st = rng.random((HH, W)) > .9993
    c = mixc(c, (255, 214, 206), st * (1 - v) * 1.0)
    band = cloud(W, HH, 3, 11)
    c = mixc(c, (150, 36, 50), np.clip((band - .55) * 3, 0, .6) * (v < .75))
    s = np.clip(r - d + .5, 0, 1)
    mare = cloud(W, HH, 9, 5)
    limb = np.clip(d / r, 0, 1)
    moon = mixc(np.zeros((HH, W, 3)) + (255, 96, 74), (186, 26, 38), np.clip((mare - .42) * 2.4, 0, 1))
    moon = mixc(moon, (255, 176, 140), np.clip(1 - np.hypot(x - mx + 90, y - my + 100) / 330, 0, 1) * .45)
    moon = mixc(moon, (140, 14, 30), limb ** 5 * .7)
    c = mixc(c, (0, 0, 0), 0 * s)
    c = c * (1 - s[..., None]) + moon * s[..., None]
    c = mixc(c, (74, 14, 30), np.clip((cloud(W, HH, 2.4, 16) - .58) * 5, 0, .85) * np.exp(-((y - 560) / 90) ** 2))
    im = Image.fromarray(np.clip(c, 0, 255).astype(np.uint8)).convert('RGB')
    big = im.resize((W * 2, HH * 2), Image.BICUBIC)
    dr = ImageDraw.Draw(big)
    for base, amp, col, sd in ((700, 90, (88, 18, 36), 1), (760, 70, (58, 12, 28), 5), (830, 40, (34, 8, 20), 8)):
        g = np.random.default_rng(sd)
        xs = np.linspace(0, W, 200)
        ys = base - amp * sum(np.sin(xs / W * f * 6.28 + p) / f ** .7 for f, p in zip((1.3, 2.7, 5.1, 9.7), g.uniform(0, 6, 4))) * .6
        if sd == 5:
            for px, py, k in ((520, 740, 1.0), (1660, 770, .8)):                    # pagodas against it
                w = 92 * k
                for i in range(5):
                    yy, ww = py - i * 46 * k, w * (1 - .13 * i)
                    dr.rectangle([(px - ww * .55) * 2, (yy - 34 * k) * 2, (px + ww * .55) * 2, yy * 2], fill=(24, 6, 16))
                    dr.polygon([((px + a * ww) * 2, (yy - b * k) * 2) for a, b in ((-1.15, 34), (-.95, 30), (0, 52), (.95, 30), (1.15, 34), (.8, 24), (-.8, 24))], fill=(24, 6, 16))
                dr.line([(px * 2, (py - 235 * k) * 2), (px * 2, (py - 310 * k) * 2)], fill=(24, 6, 16), width=int(7 * k))
        dr.polygon([(0, HH * 2)] + [(a * 2, b * 2) for a, b in zip(xs, ys)] + [(W * 2, HH * 2)], fill=col)
    dark = np.array([int(BG[i:i + 2], 16) for i in (1, 3, 5)], float)

    def fade(im, side=None):                                                        # into the dark round the scene at its top, and at its far side
        a = np.asarray(im).astype(float)
        v, u = np.mgrid[0:a.shape[0], 0:a.shape[1]] / np.array(a.shape[:2])[:, None, None]
        k = np.clip(1 - v / .16, 0, 1) ** 1.5
        if side:
            q = 1 - u if side == 'west' else u
            k = np.maximum(k, np.clip((q - .35) / .6, 0, 1))
        k = (k * k * (3 - 2 * k))[..., None]
        return Image.fromarray(np.clip(a * (1 - k) + dark * k, 0, 255).astype(np.uint8))
    im = big.resize((W, HH), Image.LANCZOS)
    png('kurenai_moon', fade(im))
    for side, a in (('west', 0), ('east', W - W // 4)):                             # the sky and hills going on to either side: its own quarter, turned over and back
        part = im.crop((a, 0, a + W // 4, HH))
        over = part.transpose(Image.FLIP_LEFT_RIGHT)
        wide = Image.new('RGB', (W // 4 * 3, HH))
        for i, q in enumerate((over, part, over)):
            wide.paste(q, (W // 4 * i, 0))
        png('kurenai_moon_' + side, fade(wide, side))

    # spirits: a shape of red light, whitest along its edge, thinner toward its middle; black where there's nothing (drawn as light)
    def light(draw, S=1024, inside=.34, edge=7, glow=26):
        m = Image.new('L', (S * 2, S * 2), 0)
        L = Image.new('L', (S * 2, S * 2), 0)                               # lines over it
        draw(ImageDraw.Draw(m), ImageDraw.Draw(L), lambda q: [(S * (1 + a), S * (1 - b)) for a, b in q])
        m, L = m.resize((S, S), Image.LANCZOS), L.resize((S, S), Image.LANCZOS)
        a = np.asarray(m, float) / 255
        blur = lambda im, r_: np.asarray(im.filter(ImageFilter.GaussianBlur(r_)), float) / 255
        rim = np.clip((a - blur(m, edge)) * 2.2, 0, 1)
        soft = blur(m, glow)
        ln = np.asarray(L, float) / 255
        fl = .62 + .55 * cloud(S, S, 5, 3)
        yy = np.mgrid[0:S, 0:S][0] / S
        fade = np.clip((1.0 - yy) / .22, 0, 1)                              # its foot goes to nothing
        body = (a * inside * fl + soft * .30) * fade
        hot = np.clip(rim * 1.0 + ln, 0, 1) * fade
        lg = np.asarray(L.filter(ImageFilter.GaussianBlur(10)), float) / 255 * fade
        rgb = body[..., None] * (255, 26, 44) + hot[..., None] * (255, 150, 140) + (lg * .8 + rim * .35 * fade)[..., None] * (255, 30, 46)
        return Image.fromarray(np.clip(rgb, 0, 255).astype(np.uint8))

    def tail(cx, cy, deg, ln, w, bend):
        """One tail: thin at its root, fat past the middle, a point at the end, bent sideways."""
        t = np.linspace(0, 1, 90)
        a = np.radians(deg) + bend * (1.5 * t ** 1.3 - 0.9 * t ** 4) + .16 * np.sin(6.28 * t)
        dx, dy = np.cumsum(np.cos(a)) * ln / 90, np.cumsum(np.sin(a)) * ln / 90
        ww = w * (.12 + 1.95 * t ** 1.1) * np.clip(1 - t, 0, 1) ** .62 * .92
        nx, ny = -np.sin(a), np.cos(a)
        return list(zip(cx + dx + nx * ww, cy + dy + ny * ww)) + list(zip(cx + dx - nx * ww, cy + dy - ny * ww))[::-1], list(zip(cx + dx, cy + dy))[10:74]

    nine = [(90 + s_ * q, .98 - .05 * i, s_ * b) for i, (q, b) in enumerate(((0, 0), (15, .25), (30, .42), (45, .55), (58, .66))) for s_ in ((1, -1) if q else (1,))]

    def tails(m, L, P):
        for deg, ln, b in nine[::-1]:
            p, mid = tail(0, -.62, deg, ln * 1.35, .125, b)
            m.polygon(P(p), fill=255)
            L.line(P(p + p[:1]), fill=120, width=7, joint='curve')
            L.line(P(mid), fill=46, width=5)
    png('kurenai_tails', light(tails))

    def fox(m, L, P):
        for deg, ln, b in nine[::-1]:
            p, _ = tail(0, -.78, deg, ln * 1.55, .13, b)
            m.polygon(P(p), fill=150)
            L.line(P(p + p[:1]), fill=70, width=6, joint='curve')
        half = [(0, .40), (.10, .44), (.17, .50), (.24, .80), (.34, .46), (.38, .24), (.50, .10), (.40, .06), (.46, -.08), (.34, -.08), (.38, -.24), (.24, -.20), (.13, -.34), (.06, -.46), (0, -.49)]
        chest = [(0, .1), (.34, 0), (.52, -.30), (.44, -.34), (.60, -.62), (.50, -.64), (.62, -1.0), (0, -1.0)]
        sym = lambda h: h + [(-a, b) for a, b in h[::-1]]
        m.polygon(P(sym(chest)), fill=200)
        L.line(P(sym(chest)), fill=90, width=7, joint='curve')
        m.polygon(P(sym(half)), fill=255)
        L.line(P(sym(half) + half[:1]), fill=190, width=10, joint='curve')
        for s_ in (1, -1):
            f = lambda q: [(s_ * a, b) for a, b in q]
            L.polygon(P(f([(.075, .055), (.15, .125), (.27, .175), (.235, .09), (.15, .045)])), fill=255)       # an eye
            L.line(P(f([(.205, .52), (.245, .70), (.30, .48)])), fill=120, width=7, joint='curve')
            L.line(P(f([(.05, .34), (.09, .24), (.075, .15)])), fill=150, width=12, joint='curve')            # the marks on her brow
            L.line(P(f([(.30, .02), (.20, -.05), (.17, -.13)])), fill=110, width=9, joint='curve')
            L.line(P(f([(.0, -.36), (.07, -.33), (.16, -.24)])), fill=150, width=7, joint='curve')            # her mouth
        L.polygon(P([(0, .27), (.03, .33), (0, .40), (-.03, .33)]), fill=230)
        L.polygon(P([(-.045, -.275), (.045, -.275), (0, -.335)]), fill=230)
    png('kurenai_fox', light(fox, inside=.40))

    def eyes(m, L, P):
        for s_ in (1, -1):
            q = [(s_ * a, b) for a, b in ((.16, -.10), (.30, .06), (.60, .20), (.50, .02), (.32, -.10))]
            m.polygon(P(q), fill=255)
            L.polygon(P([(a * .94 + s_ * .02, b * .86) for a, b in q]), fill=235)
    png('kurenai_eyes', light(eyes, S=512, inside=.8, glow=30))

    def cut(m, L, P):
        t = np.linspace(-1, 1, 60)
        up_, lo = .055 * (1 - t ** 2) ** 1.3, .055 * (1 - t ** 2) ** 1.3
        c_ = .16 * (1 - t ** 2) - .08
        e = list(zip(t * .97, c_ + up_)) + list(zip(t * .97, c_ - lo))[::-1]
        m.polygon(P(e), fill=255)
        L.polygon(P(list(zip(t * .95, c_ + up_ * .45)) + list(zip(t * .95, c_ - lo * .45))[::-1]), fill=255)
    im = light(cut, S=512, inside=.9, glow=12)
    png('kurenai_cut', im)


# --- the furniture (front toward -z) ---------------------------------------------------------------------------------------------------------
def join(m):
    return np.concatenate([a for a, _ in m]), np.concatenate([b for _, b in m])


def blob(at, r, seed):
    """A lumpy ball of blossom."""
    g = np.random.default_rng(seed)
    p = g.uniform(0, 6.28, 6)
    n, k = 12, 7
    q = lambda i, j: (lambda a, b: np.array(at) + np.array([np.cos(a) * np.sin(b), np.cos(b) * .72, np.sin(a) * np.sin(b)]) * r * (1 + .13 * np.sin(3 * a + p[0]) * np.sin(2 * b + p[1]) + .10 * np.sin(5 * a + p[2]) * np.sin(4 * b + p[3])))(2 * np.pi * (i % n) / n, np.pi * j / k)
    T = []
    for i in range(n):
        for j in range(k):
            a, b, c, d = q(i, j), q(i + 1, j), q(i + 1, j + 1), q(i, j + 1)
            T += [[a, b, c], [a, c, d]]
    T = np.array(T)
    P = T.reshape(-1, 3)
    nn = (P - np.array(at)) / r * (1, 1.6, 1)
    return P, nn / np.maximum(1e-9, np.linalg.norm(nn, axis=1))[:, None]


def limb(a, b, r0, r1):
    a, b = np.array(a, float), np.array(b, float)
    ln = np.linalg.norm(b - a)
    m = tube([(0, r0), (ln, r1)], 1, O, 9)
    d = (b - a) / ln
    u = np.cross(d, (0, 0, 1.0))
    u /= np.linalg.norm(u)
    M = np.stack([u, d, np.cross(u, d)], 1)
    return m[0] @ M.T + a, m[1] @ M.T


def models():
    bark = [limb((0, 0, 0), (.10, .7, .02), .17, .12), limb((.10, .7, .02), (-.10, 1.35, 0), .12, .09), limb((-.10, 1.35, 0), (-.75, 2.0, .1), .08, .04), limb((-.10, 1.35, 0), (.45, 2.1, -.05), .08, .04), limb((.05, .95, .02), (.80, 1.55, .05), .07, .035)]
    bl = [(-.85, 2.10, .1, .52), (-.30, 2.45, 0, .60), (.35, 2.35, -.05, .58), (.90, 1.80, .05, .46), (-1.25, 1.85, .15, .34), (.75, 2.15, .15, .40), (0, 2.05, -.2, .42)]
    write('kurenai_tree', [('bark', '2b1620', join(bark), O), ('bloom', 'f3a3b4', join([blob(b[:3], b[3], i) for i, b in enumerate(bl) if i % 2 == 0]), O), ('bloom2', 'd96f8a', join([blob((b[0], b[1] - .06, b[2]), b[3], i) for i, b in enumerate(bl) if i % 2]), O)])
    st = [box((0, .06, 0), (.46, .12, .46)), tube([(.12, .09), (.55, .075)], 1, O, 8), box((0, .60, 0), (.36, .08, .36)), box((0, .92, 0), (.30, .05, .30))]
    st += [box((sx * .12, .77, sz * .12), (.05, .26, .05)) for sx in (1, -1) for sz in (1, -1)]
    st += [tube([(.94, .36), (.99, .30), (1.12, .07), (1.20, .05), (1.24, 0.0)], 1, O, 6)]
    write('kurenai_lantern', [('stone', '6a5a66', join(st), O), ('glow_flame', 'ffb070', box((0, .77, 0), (.19, .24, .19)), O)])
    post = [tube([(0, .17), (.10, .17), (.12, .12), (2.9, .105)], 1, (s * 1.25, 0, 0), 14) for s in (1, -1)]
    beam = [box((0, 2.42, 0), (3.05, .17, .14)), box((0, 2.68, 0), (.16, .36, .12))]
    top = [box((x, 2.98 + .10 * (abs(x) / 1.8) ** 2.2, 0), (.37, .20, .26)) for x in np.linspace(-1.8, 1.8, 11)]
    cap = [box((x, 3.12 + .10 * (abs(x) / 1.9) ** 2.2, 0), (.39, .09, .34)) for x in np.linspace(-1.9, 1.9, 11)]
    write('kurenai_gate', [('red', 'b01a2c', join(post + beam + top), O), ('cap', '1d1420', join(cap + [tube([(0, .19), (.22, .185), (.24, .17)], 1, (s * 1.25, 0, 0), 14) for s in (1, -1)]), O)])
    wall = [box((0, .62, 0), (4.0, 1.24, .16))]
    wood = [box((x, .64, -.02), (.10, 1.30, .20)) for x in (-1.98, -.66, .66, 1.98)] + [box((0, .10, -.02), (4.0, .20, .22))]
    roof = [rot(box((0, 1.40, s * .15), (4.06, .05, .40)), 0, s * 26, (0, 1.40, s * .15)) for s in (1, -1)] + [tube([(-2.03, .055), (2.03, .055)], 0, (0, 1.50, 0), 8)]
    roof += [rot(tube([(-.20, .032), (.20, .032)], 2, (x, 1.425, s * .15), 6), 0, s * 26, (x, 1.40, s * .15)) for x in np.linspace(-1.9, 1.9, 14) for s in (1, -1)]
    write('kurenai_wall', [('plaster', 'cdb7b4', join(wall), O), ('wood', '2e1a22', join(wood), O), ('tile', '342a3c', join(roof), O)])
    # the split in the ground: a jagged strip of light with its lips lifted
    g = np.random.default_rng(4)
    xs = np.linspace(-1, 1, 25)
    z = np.r_[0, g.uniform(-.05, .05, 23), 0]
    w_ = .075 * (1 - xs ** 2) ** .6 * g.uniform(.6, 1.2, 25)
    T, B = [], []
    for i in range(24):
        a, b = (xs[i], .012, z[i] - w_[i]), (xs[i + 1], .012, z[i + 1] - w_[i + 1])
        c, d = (xs[i + 1], .012, z[i + 1] + w_[i + 1]), (xs[i], .012, z[i] + w_[i])
        T += [[a, c, b], [a, d, c]]
        for s in (1, -1):
            hh = .05 + .05 * g.random()
            B.append(rot(box(((xs[i] + xs[i + 1]) / 2, hh / 2, z[i] + s * (w_[i] + .035)), (.085, hh, .06)), 2, g.uniform(-22, 22), (xs[i], 0, z[i])))
    write('kurenai_split', [('glow_red', 'ff3040', flat(T), O), ('stone', '4a3c48', join(B), O)])


# --- the scene -------------------------------------------------------------------------------------------------------------------------------
clip = lambda t, a, c, **k: dict(t=round(t, 4), actor=a, clip='Kurenai_' + c, **k)
state = lambda t, a, s, **k: dict(t=round(t, 4), actor=a, state=s, **k)
at = lambda t, a, **k: dict(t=round(t, 4), actor=a, **{q: round(float(v), 3) if not isinstance(v, str) else v for q, v in k.items()})
sfx = lambda t, s, vol=0.9, **k: dict(t=round(t, 4), actor=K, sfx=s, vol=vol, **k)
fx = lambda t, a, kind, p, **k: dict(t=round(t, 4), actor=a, fx=kind, at=[round(float(q), 3) for q in p], **k)
shot = lambda t0, t1, a, b, ease='smooth': [dict(key(t, **dict(zip(('x', 'y', 'z', 'tx', 'ty', 'tz', 'fov', 'roll'), v))), ease=e) for t, v, e in ((t0, a, 'linear'), (t1 - 0.002, b, ease))]
key = lambda t, **k: dict(t=round(t, 4), **{q: round(float(v), 3) if not isinstance(v, str) else v for q, v in k.items()})
pieces = []


def put(model=None, on=None, size=(1, 1, 1), keys=(), **k):
    pieces.append({q: v for q, v in dict(model=model and 'kurenai_' + model, on=on and [round(o, 3) for o in on], size=[round(float(s), 3) for s in size], keys=list(keys), **k).items() if v is not None})


still = lambda **k: [key(0, **k)]


def strike(move, t, speed=1.0):
    """When to start a move's clip so its blow lands at t."""
    name, share = CLIP_OF[move]
    return t - share * C[name][0] / speed


def scene():
    clips = [clip(0, K, 'Idle', loop=True), state(0.75, K, 'walkSlow', fade=8, speed=0.8), clip(DARK - 0.1, K, 'Idle', loop=True, fade=10), clip(DARK + 0.45, K, 'FoxsPatience', fade=8, speed=0.25)]
    up, sheathe = UP, 0.85                                                   # (she's in the air from here; how fast the sword goes home)
    clips += [state(up, K, 'air', fade=0), clip(strike('fair', SLAM - 0.07, 0.45), K, 'ForwardAir', fade=5, speed=0.45), clip(SLAM + 0.10, K, 'LandHard', fade=3, speed=0.7), clip(CLICK - 109 / 60 / sheathe, K, 'VictorySheathe', fade=0, speed=sheathe)]
    clips += [state(0, V, 'tumble'), state(FALL, V, 'lieDown', once=True, fade=2), state(1.0, V, 'getUp', once=True, fade=4), state(1.6, V, 'idle', fade=6), state(DARK + 0.2, V, 'shield', fade=10)]
    for i, t in enumerate(HITS):
        clips.append(state(t, V, 'hit' if i % 2 else 'hitStagger', once=True, fade=0))
    clips += [state(HITS[-1] + 0.35, V, 'dizzy', fade=8, speed=1.2), state(SLAM, V, 'hitHeavy', once=True, fade=0), state(SLAM + 0.5, V, 'dizzy', fade=8, speed=0.5)]
    path = [at(0, K, x=-1.9, y=0, z=0, yaw=0), at(0.75, K, x=-1.9), at(DARK - 0.1, K, x=0.60, ease='linear'), at(LIT, K, x=0.60, y=0), at(LIT + 0.01, K, x=-30, ease='linear'), at(up - 0.01, K, x=-30, y=0, ease='linear'),
            at(up, K, x=VX - 1.9, y=2.2, z=0, yaw=0, ease='linear'), at(up + 0.70, K, x=VX - 1.40, y=3.05, ease='out'), at(up + 1.05, K, x=VX - 1.30, y=3.0), at(SLAM, K, x=VX - 0.62, y=0.35, ease='in'), at(SLAM + 0.07, K, x=VX - 0.55, y=0, ease='linear'),
            at(AWAY - 0.01, K, x=VX - 0.55, yaw=0, ease='linear'), at(AWAY, K, x=0.15, yaw=180, ease='linear')]
    path += [at(0, V, x=VX, y=4.2, z=0, yaw=180), at(FALL, V, x=VX, y=0, ease='in'), at(LIT, V, x=VX)]
    actors = [dict(char='victim')]
    # the nine: (from where round them, which cut, how high)
    how = [(200, 'ftilt', 0), (-20, 'fair', 0.25), (250, 'dashAttack', 0), (140, 'jab2', 0), (150, 'fair', 0.4), (-60, 'utilt', 0), (110, 'phantomCut', 0.05), (20, 'dashAttack', 0), (180, 'fsmash', 0)]
    look = [28, -35, 8, -70, 62, 80, -12, -50, 0]
    for i, (t, (deg, mv, y)) in enumerate(zip(HITS, how)):
        a, n = np.radians(deg), N0 + i
        dx, dz = np.cos(a), -np.sin(a) * 0.8
        yaw = np.degrees(np.arctan2(dz, -dx))                               # (facing them: yaw 0 is +x, 90 the camera, -z)
        yaw = np.degrees(np.arctan2(dz, -dx)) if abs(dz) > 1e-6 else (0 if dx < 0 else 180)
        actors.append(dict(char='kurenai', on=[round(t - 0.30, 3), round(t + 0.26, 3)]))
        clips.append(clip(max(0, strike(mv, t, 1.15)), n, CLIP_OF[mv][0][8:], fade=0, speed=1.15))
        path += [at(t - 0.31, n, x=VX + dx * 1.7, y=y * 1.6, z=dz * 1.7, yaw=yaw), at(t, n, x=VX + dx * 0.55, y=y, z=dz * 0.55, ease='in'), at(t + 0.26, n, x=VX - dx * 0.35, y=y * 0.6, z=-dz * 0.35 + 0.05, ease='out')]
        put(None, [t - 0.01, t + 0.42], (2.5, 2.5, 1), [key(t - 0.01, x=VX, y=0.62 + 0.10 * np.sin(i * 2.1), z=-0.45 - 0.01 * i, roll=look[i], sx=0.35, sy=1.0, a=1), key(t + 0.04, sx=1.1, ease='out'), key(t + 0.14, sy=0.8, a=0.9), key(t + 0.42, sx=1.25, sy=0.10, a=0.0, ease='in')], spirit='kurenai_cut')

    # the courtyard
    pieces.append(dict(image='kurenai_moon', size=[30, 15, 1], keys=[key(0, x=1.2, y=5.2, z=12)]))
    pieces.append(dict(image='kurenai_moon_west', size=[22.5, 15, 1], keys=[key(0, x=1.2 - 26.22, y=5.2, z=12)]))
    pieces.append(dict(image='kurenai_moon_east', size=[22.5, 15, 1], keys=[key(0, x=1.2 + 26.22, y=5.2, z=12)]))
    pieces.append(dict(box='#2b1622', size=[34, 0.1, 15], keys=[key(0, x=1, y=-0.05, z=3.5)]))
    for i in range(13):
        pieces.append(dict(box='#140a11', size=[0.035, 0.012, 15], keys=[key(0, x=-7 + 1.3 * i, y=0.003, z=3.5)]))
    for i in range(7):
        pieces.append(dict(box='#140a11', size=[34, 0.012, 0.035], keys=[key(0, x=1, y=0.003, z=-2.6 + 1.3 * i)]))
    for i in range(-2, 5):
        if i != 1:
            put('wall', keys=still(x=4 * i - 2.6, y=0, z=5.2))
    put('gate', keys=still(x=1.4, y=0, z=4.9), size=(1.15, 1.15, 1.15))
    for x, z, s, yw in ((-3.6, 2.9, 1.25, 20), (5.9, 2.6, 1.35, 200), (-6.6, 4.0, 1.4, 90), (9.2, 3.9, 1.5, 10), (4.0, 6.6, 1.3, 120), (-1.4, 6.8, 1.35, 300)):
        put('tree', keys=still(x=x, y=0, z=z, yaw=yw), size=(s, s, s))
    for x, z in ((-1.55, 1.9), (4.35, 1.9), (-0.35, 4.2), (3.15, 4.2)):
        put('lantern', keys=still(x=x, y=0, z=z), size=(0.85, 0.85, 0.85))
    # her tails, as big as they feel: behind her as she comes
    # (placed on the line from the camera through her, so they open from her back and not beside her)
    put(None, [COME, DARK + 0.3], (3.6, 3.6, 1), [key(COME, x=-1.62, y=1.10, z=0.7, sx=0.6, sy=0.35, a=0.1), key(COME + 0.4, x=-0.78, y=1.36, sx=0.95, sy=0.95, a=0.8, ease='out'), key(DARK - 0.1, x=0.12, y=1.42, sx=1.05, sy=1.05, a=0.95, ease='linear'), key(DARK + 0.3, a=0)], spirit='kurenai_tails')
    # the light goes; two eyes stay
    put(None, [DARK, HITS[0] + 0.12], (9, 6, 1), [key(DARK, x=0, y=0, z=1.0, a=0, ease='linear'), key(DARK + 0.32, a=1, ease='linear'), key(HITS[0] - 0.03, a=1, ease='linear'), key(HITS[0] + 0.12, a=0)], spirit='', color='#050003', cam=0)
    put(None, [OPEN, HITS[0] - 0.02], (0.62, 0.62, 1), [key(OPEN, x=0, y=0.02, z=0.95, sy=0.05, a=0), key(OPEN + 0.12, sy=1.0, a=1, ease='out'), key(OPEN + 0.42, sy=1.0, ease='linear'), key(OPEN + 0.47, sy=0.06, ease='linear'), key(OPEN + 0.53, sy=1.0), key(HITS[0] - 0.09, sx=1.15, sy=0.75, a=1), key(HITS[0] - 0.02, sx=1.6, sy=0.05, a=0.5)], spirit='kurenai_eyes', cam=0)
    # the fox at her back
    put(None, [UP - 0.02, SLAM + 0.55], (9.5, 9.5, 1), [key(UP - 0.02, x=VX - 0.9, y=2.2, z=3.4, sx=0.7, sy=0.45, a=0), key(UP + 0.30, a=0.0, sy=0.45), key(UP + 0.85, y=3.7, sx=1.0, sy=1.0, a=1.0, ease='out'), key(UP + 1.05, y=4.0, a=1.0), key(SLAM, x=VX - 0.2, y=2.7, z=1.4, sx=1.12, sy=1.0, a=1.0, ease='in'), key(SLAM + 0.55, y=2.2, sx=1.5, sy=1.25, a=0, ease='out')], spirit='kurenai_fox')
    put(None, [SLAM - 0.03, SLAM + 0.55], (6.4, 6.4, 1), [key(SLAM - 0.03, x=VX - 0.1, y=1.35, z=-0.7, roll=-68, sx=0.4, sy=1.6, a=1), key(SLAM + 0.05, sx=1.1, ease='out'), key(SLAM + 0.2, sy=1.2, a=1), key(SLAM + 0.55, sx=1.2, sy=0.1, a=0, ease='in')], spirit='kurenai_cut')
    put('split', [SLAM + 0.12, -1], (2.9, 1.5, 3.4), [key(SLAM + 0.12, x=VX + 0.9, y=0, z=-0.10, sx=0.15, sz=0.5), key(SLAM + 0.28, sx=1.0, sz=1.5, ease='out'), key(SLAM + 0.7, sz=1.0), key(END, sz=0.7)])
    # the blow: for a few frames there's only the two of them, on red
    put(None, [SLAM, SLAM + 0.12], (60, 30, 1), [key(SLAM, x=VX, y=2, z=0.9, a=1)], spirit='', color='#d80f28', flash=True)
    # the nine cuts again, hanging in the air where they were made, waiting for the click
    for i in range(9):
        put(None, [AWAY + 0.10 + 0.05 * i, -1], (1.9, 1.9, 1), [key(AWAY + 0.10 + 0.05 * i, x=VX - 0.50 - 0.01 * i, y=0.50 + 0.07 * np.sin(i * 2.1), z=-0.12, yaw=62, roll=look[i], sx=0.9, sy=0.25, a=0), key(HILT, a=0.6), key(CLICK, a=0.7, sy=0.25), key(END, a=1.0, sy=0.8)], spirit='kurenai_cut')

    # where it's seen from
    h = lambda i: HITS[i] - 0.05
    cam = shot(0, HAND, (1.5, 0.35, -4.4, 1.5, 1.95, 2.0, 56, -4), (1.2, 0.60, -4.2, 1.0, 1.35, 1.4, 52, 0))                                  # they land, small, under the moon
    cam += shot(HAND, COME, (-0.95, 0.46, 0.95, -1.40, 0.45, 0.10, 34, 5), (0.05, 0.50, 0.80, -0.48, 0.47, 0.10, 32, 3), 'linear')           # her hip, the sword, walking
    cam += shot(COME, DARK, (1.75, 0.32, -2.5, -0.35, 1.05, 0.2, 52, 3), (1.95, 0.42, -2.0, 0.50, 1.02, 0.2, 46, 2), 'linear')               # low, and she comes on
    cam += shot(DARK, h(0), (1.95, 0.42, -2.0, 0.50, 1.02, 0.2, 46, 2), (1.85, 0.55, -1.7, 0.55, 0.98, 0.1, 42, 0))
    cam += shot(h(0), h(2), (VX - 1.6, 0.95, -3.2, VX, 0.72, 0, 46, -6), (VX - 1.0, 0.85, -2.8, VX, 0.72, 0, 44, -3), 'linear')
    cam += shot(h(2), h(4), (VX + 1.1, 0.16, -2.2, VX, 0.88, 0, 52, 8), (VX + 0.6, 0.20, -2.1, VX, 0.85, 0, 50, 5), 'linear')                # from the ground
    cam += shot(h(4), h(6), (VX - 0.6, 3.0, -2.2, VX, 0.45, 0, 46, -9), (VX - 0.1, 2.8, -2.0, VX, 0.50, 0, 44, -4), 'linear')                # from the moon
    cam += shot(h(6), h(8), (VX + 0.9, 0.85, -1.9, VX, 0.72, 0, 42, 6), (VX + 0.6, 0.80, -1.6, VX, 0.72, 0, 38, 2), 'linear')                # close
    cam += shot(h(8), UP, (VX - 0.3, 0.60, -3.1, VX, 0.80, 0, 46, 0), (VX - 0.1, 0.55, -3.6, VX, 0.90, 0, 48, 0), 'out')                     # the ninth; nothing moves
    cam += shot(UP, UP + 0.58, (-0.40, 0.34, -7.2, 0.95, 3.1, 0, 26, 5), (-0.35, 0.34, -6.9, 1.15, 3.6, 0, 22, 2), 'linear')                   # her, on the moon
    cam += shot(UP + 0.58, UP + 1.05, (VX - 0.6, 0.30, -3.6, VX - 0.9, 2.75, 0.5, 60, -5), (VX - 0.4, 0.34, -4.1, VX - 0.8, 2.75, 0.5, 62, -2))   # the fox, and them under it
    cam += shot(UP + 1.05, SLAM, (VX - 0.4, 0.34, -4.1, VX - 0.8, 2.75, 0.5, 62, -2), (VX + 0.25, 0.50, -4.2, VX - 0.2, 1.05, 0.2, 54, 0), 'in')
    cam += shot(SLAM, SLAM + 0.12, (VX - 0.5, 0.40, -2.5, VX - 0.2, 0.66, 0, 48, -9), (VX - 0.5, 0.40, -2.4, VX - 0.2, 0.66, 0, 47, -9), 'linear')
    cam += shot(SLAM + 0.12, AWAY, (VX + 0.2, 0.55, -3.6, VX - 0.1, 0.85, 0.2, 52, -2), (VX + 0.1, 1.05, -5.0, VX - 0.2, 0.95, 0.2, 50, 0), 'out')
    cam += shot(AWAY, HILT, (-1.60, 0.70, -1.80, 0.60, 0.78, 0.1, 44, -2), (-1.25, 0.78, -1.60, 0.50, 0.80, 0.05, 39, -2))                    # her face; them behind her
    cam += shot(HILT, LAST, (-0.42, 0.62, -0.95, 0.10, 0.52, -0.05, 34, 4), (-0.38, 0.60, -0.88, 0.10, 0.52, -0.05, 32, 3), 'linear')    # her hands, the sword going home
    cam += shot(LAST, END + 0.1, (-1.10, 0.78, -1.05, 0.95, 0.84, 0.05, 40, -3), (-1.00, 0.78, -0.98, 0.95, 0.84, 0.05, 36, -3), 'linear')   # her eyes, them behind her, and the click

    ev = [sfx(0, 'kurenai/dissolve', 0.8), sfx(FALL, 'combat/land_thud_1', 1.0), dict(t=FALL, actor=V, shake=0.8, dur=0.2), fx(FALL, V, 'dust', (0, 0.05, 0), size=1.2)]
    ev += [sfx(1.0 + 0.62 * i, 'step/kurenai_%d' % (i % 3 + 1), 0.0) for i in range(0)]
    ev += [sfx(HAND, 'kurenai/cloth', 0.7), sfx(HAND + 0.25, 'kurenai/stance', 0.6, pitch=0.8), sfx(COME, 'kurenai/gather', 0.8), sfx(COME + 0.2, 'kurenai/hum', 0.55), sfx(OPEN, 'kurenai/stance', 1.0), sfx(HITS[0] - 0.12, 'kurenai/drawSlow', 0.9)]
    for i, t in enumerate(HITS):
        ev += [sfx(t - 0.05, ('kurenai/cut1', 'kurenai/cut2', 'kurenai/cutUp')[i % 3], 0.85, pitch=round(0.94 + 0.035 * i, 3)), sfx(t, 'combat/mat_blade_%d' % (i % 5 + 1), 0.8), dict(t=round(t, 4), actor=V, shake=0.7, dur=0.09), fx(t, V, 'streaks', (0, 0.62, -0.3), color='#ff3044', count=5, size=0.55),
               fx(t, V, 'flash', (0, 0.62, -0.4), color='#ff5060', size=0.9), dict(t=round(t, 4), actor=V, hit=round(0.30 - 0.03 * i, 2) if i < 8 else 0.7, dir=1 if i % 2 else -1)]
    ev += [sfx(UP, 'kurenai/rise', 0.9), sfx(UP + 0.1, 'kurenai/awaken', 0.8, pitch=0.8), sfx(SLAM - 0.10, 'kurenai/cutBig', 1.0), sfx(SLAM, 'kurenai/slam', 1.0), sfx(SLAM, 'combat/hit_boom_1', 0.9), dict(t=round(SLAM, 4), actor=V, shake=3.0, dur=0.6), dict(t=round(SLAM, 4), actor=V, hit=0.5, dir=1),
           fx(SLAM, V, 'streaks', (0, 0.4, -0.4), color='#ff2a40', count=14, size=1.6), fx(SLAM, V, 'flash', (0, 0.5, -0.4), color='#ff4050', size=3.2), fx(SLAM + 0.02, V, 'bricks', (-0.3, 0.1, 0), color='#5a4854', count=14, size=1.3), fx(SLAM + 0.02, V, 'dustCloud', (0, 0.1, 0), size=1.3),
           sfx(AWAY + 0.3, 'kurenai/cloth', 0.6), sfx(AWAY + 0.75, 'kurenai/drawSlow', 0.5, pitch=0.85), sfx(CLICK, 'kurenai/click', 1.0)]
    petals = [{'from': 0, 'to': END, 'fx': 'petals', 'actor': V, 'at': [q, -0.4, z], 'rate': rt, 'color': cc} for q, z, rt, cc in ((-2.2, 0.4, 7, '#ffb0be'), (0.4, 1.2, 7, '#ff8ea4'), (-1.0, -0.8, 3, '#ffd2d8'))]
    return dict(title='Nine Crimson Moons', end=END, bg=BG, cinema=True, light=dict(sun='#ffc9c4', power=0.62, pitch=38, yaw=28, sky='#54324a', mid='#40243a', ground='#2c1624', rim='#ff4a58', rimAmt=1.0), white=[[round(HITS[0] - 0.03, 4), 0.12]], silent=[0, END], actors=actors, status=dict(sounds='placeholder: made in sounds.py'), clips=sorted(clips, key=lambda c: c['t']),
                path=sorted(path, key=lambda c: c['t']), camera=cam, events=sorted(ev, key=lambda c: c['t']), emitters=petals, set=pieces)


if __name__ == '__main__':
    if '--paint' in sys.argv:
        paint()
    models()
    raw = open(DATA, encoding='utf8', newline='').read()
    d = json.loads(raw)
    d['scenes']['kurenai_moon'] = scene()
    nl = '\r\n' if '\r\n' in raw else '\n'
    out = json.dumps(d, indent=1 if '\n "' in raw else None, ensure_ascii=False)
    open(DATA, 'w', encoding='utf8', newline='').write(out.replace('\n', nl) + (nl if raw.endswith('\n') else ''))
    print(len(pieces), 'pieces')
