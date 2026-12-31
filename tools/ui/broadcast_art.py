"""Draws the match broadcast's art (ui/kit/broadcast/v5) after the owner's BCSN / CAGE / WAC boards of 2026-12-23, and the
home screen's tiles (ui/kit/home), the character select's hexagons (ui/kit/pick) and the VS screen's panel (ui/kit/vs).

    python -I tools/ui/broadcast_art.py [ui/kit folder to write into] [--only=match|home|pick|vs|flood]

Panels, icons and the fighters' slanted busts, at twice their size on the 1920 x 1080 canvas. Everything that changes in a
match (names, damage, stocks, gauges, Surge) is drawn live over them by GameUI.HubHud.cs (the tiles: GameUI.Home.cs, the hexagons: GameUI.PickLook.cs), whose measurements match these."""
import math, os, sys
import numpy as np
from PIL import Image, ImageDraw, ImageFilter, ImageChops

ROOT = os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
KIT = os.path.join(ROOT, 'BrawlCircuit/Assets/StreamingAssets/ui/kit')
ONLY = next((a[7:] for a in sys.argv[1:] if a.startswith('--only=')), '')   # match, home, pick, vs or flood (part of match); all of them without it
DEST = next((a for a in sys.argv[1:] if not a.startswith('--')), KIT)
OUT, HOME, PICK, VS = (os.path.join(DEST, d) for d in ('broadcast/v5', 'home', 'pick', 'vs'))
S, AA = 2, 2                        # pixels per canvas unit, and the extra size it's drawn at before shrinking
Q = S * AA
LEAN = 0.42                         # how far a panel's sides lean, per unit of height
# one on one, and three or four players; "open": with the Surge Meter switched off, so without its part
SIZE = {'wide': (912, 136), 'slim': (452, 130), 'wide-open': (672, 136), 'slim-open': (452, 100)}
BUST = {'wide': (172, 136), 'slim': (128, 128)}
os.makedirs(OUT, exist_ok=True)
os.makedirs(HOME, exist_ok=True)
os.makedirs(PICK, exist_ok=True)
os.makedirs(VS, exist_ok=True)
rng = np.random.default_rng(5)

NETS = {
    # fill top, fill bottom, line, line 2, text rule
    'bcsn': dict(top=(9, 28, 52), low=(4, 13, 28), line=(40, 224, 246), dim=(32, 104, 148)),
    'cage': dict(top=(20, 20, 23), low=(9, 9, 11), line=(150, 152, 158), dim=(92, 94, 100)),
    'wac': dict(top=(26, 24, 58), low=(12, 11, 32), line=(196, 188, 250), dim=(98, 92, 160)),
    'plain': dict(top=(16, 20, 28), low=(10, 13, 19), line=(120, 130, 146), dim=(70, 78, 92)),
}


def canvas(w, h, pad=0):
    return Image.new('RGBA', (int((w + 2 * pad) * Q), int((h + 2 * pad) * Q)), (0, 0, 0, 0))


def para(x, y, w, h, lean=LEAN):
    """A parallelogram inside x..x+w: its top is shifted right."""
    d = h * lean
    return [(x + d, y), (x + w, y), (x + w - d, y + h), (x, y + h)]


def up(pts, pad=0):
    return [((x + pad) * Q, (y + pad) * Q) for x, y in pts]


def rounded(pts, r):
    """The polygon's corners rounded by r (canvas units), as many short edges."""
    out, n = [], len(pts)
    for i, p in enumerate(pts):
        a, b = pts[i - 1], pts[(i + 1) % n]
        def to(q):
            l = math.dist(p, q); t = min(r, l / 2) / l
            return p[0] + (q[0] - p[0]) * t, p[1] + (q[1] - p[1]) * t
        s, e = to(a), to(b)
        for k in range(9):
            t = k / 8
            out.append(tuple((1 - t) ** 2 * s[j] + 2 * t * (1 - t) * p[j] + t * t * e[j] for j in (0, 1)))
    return out


def mask(size, pts, pad=0):
    m = Image.new('L', size, 0)
    ImageDraw.Draw(m).polygon(up(pts, pad), fill=255)
    return m


def gradient(size, top, low, a):
    w, h = size
    t = np.linspace(0, 1, h)[:, None, None]
    c = np.array(top)[None, None] * (1 - t) + np.array(low)[None, None] * t
    im = np.zeros((h, w, 4), np.uint8)
    im[..., :3] = np.broadcast_to(c, (h, w, 3)); im[..., 3] = int(a * 255)
    return Image.fromarray(im)


def metal(size, base=112, spread=26):
    """Worn, brushed steel: long streaks with scratches and dark blotches."""
    w, h = size
    s = rng.normal(0, 1, (max(2, h // 3), max(2, w // 260)))
    streak = np.asarray(Image.fromarray(s.astype('f')).resize((w, h), Image.BICUBIC))
    b = np.asarray(Image.fromarray(rng.normal(0, 1, (max(2, h // 60), max(2, w // 90))).astype('f')).resize((w, h), Image.BICUBIC))
    fine = np.asarray(Image.fromarray(rng.normal(0, 1, (h // 3, w // 3)).astype('f')).resize((w, h), Image.BILINEAR))
    v = np.clip(base + spread * (0.55 * streak + 0.5 * b + 0.5 * fine), 24, 214)
    im = np.dstack([v, v, np.clip(v + 4, 0, 255), np.full((h, w), 255)]).astype(np.uint8)
    return Image.fromarray(im)


def paste(dst, src, m):
    dst.alpha_composite(Image.composite(src, Image.new('RGBA', dst.size, (0, 0, 0, 0)), m))


def stroke(im, pts, color, width, closed=True, pad=0, glow=0):
    p = up(pts, pad)
    if closed: p = p + [p[0], p[1]]
    if glow:
        g = Image.new('RGBA', im.size, color[:3] + (0,))
        ImageDraw.Draw(g).line(p, fill=color[:3] + (150,), width=int(width * 2.4 * Q), joint='curve')
        im.alpha_composite(g.filter(ImageFilter.GaussianBlur(glow * Q)))
    ImageDraw.Draw(im).line(p, fill=color if len(color) == 4 else color + (255,), width=max(1, int(width * Q)), joint='curve')


def save(im, name, folder=None):
    im = im.resize((im.width // AA, im.height // AA), Image.LANCZOS)
    im.save(os.path.join(folder or OUT, name + '.png'), optimize=True)


PAD = 8                              # room round a panel for its glow


def panel(net, kind):
    n, (w, h) = NETS[net], SIZE[kind]
    openish, kind0 = kind.endswith('open'), kind
    kind = kind.split('-')[0]
    im = canvas(w, h, PAD)
    lean = LEAN if kind == 'wide' else 0.2
    shape = para(0, 0, w, h, lean)
    if net == 'wac': shape = rounded(shape, 14)
    if net == 'plain': shape = rounded(shape, 5)
    m = mask(im.size, shape, PAD)
    paste(im, gradient(im.size, n['top'], n['low'], 0.95), m)

    if net == 'bcsn':
        # a lighter slab along the top right, as if lit from there
        slab = [(w * .60, 3), (w - 14, 3), (w - 34, 30), (w * .575, 30)] if kind0 == 'wide' else [(w * .5, 3), (w - 8, 3), (w - 14, 24), (w * .47, 24)]
        l = Image.new('RGBA', im.size, (0, 0, 0, 0)); ImageDraw.Draw(l).polygon(up(slab, PAD), fill=(20, 84, 140, 105)); im.alpha_composite(l)
        stroke(im, shape, n['line'], 2.2, pad=PAD, glow=2.6)
    elif net == 'cage':
        # steel rails top and bottom, the corner torn back to red
        for y0, y1 in ((0, 8), (h - 9, h)):
            a = [(x, y) for x, y in ((w - y0 * lean - 0, y0), (w - y1 * lean, y1), ((h - y1) * lean, y1), ((h - y0) * lean, y0))]
            paste(im, metal(im.size), ImageChops.multiply(mask(im.size, a, PAD), m))
        k = 1 if kind == 'wide' else .62
        step = [(w * .66, 0), (w, 0), (w - 16 * lean, 16), (w * .66 + 12, 16)]
        paste(im, metal(im.size), ImageChops.multiply(mask(im.size, step, PAD), m))
        step = [(w * .63, h), (w * .645 + 6, h - 17), (w, h - 17), (w, h)]
        paste(im, metal(im.size, 96), ImageChops.multiply(mask(im.size, step, PAD), m))
        red = Image.new('RGBA', im.size, (226, 24, 36, 255))
        e = h * lean
        corner = [(w - e - 54 * k, h), (w - e - 40 * k, h - 17), (w - e + 3, h - 17), (w - e + 22, h - 44), (w - e + 40, h - 44), (w - e, h)]
        paste(im, red, ImageChops.multiply(mask(im.size, corner, PAD), m))
        for i in range(3):
            x = w - (62 - i * 15) * k - 6
            paste(im, red, ImageChops.multiply(mask(im.size, [(x + 6, 3), (x + 13 * k + 3, 3), (x + 7 * k, 14), (x, 14)], PAD), m))
        stroke(im, shape, (126, 128, 134), 1.6, pad=PAD)
    elif net == 'wac':
        sheen = Image.new('RGBA', im.size, (0, 0, 0, 0))
        ImageDraw.Draw(sheen).polygon(up([(w * .05, 0), (w, 0), (w, h * .22), (w * .05, h * .30)], PAD), fill=(150, 140, 255, 26))
        paste(im, sheen, m)
        stroke(im, shape, n['line'], 1.8, pad=PAD, glow=3.2)
    else:
        stroke(im, shape, n['line'], 1.4, pad=PAD)

    # the rules between the parts: under the name and damage, and before the Surge (the wide panel)
    d = ImageDraw.Draw(im)
    line = n['line'] if net != 'cage' else (178, 180, 186)
    def seg(x0, y0, x1, y1, wd, a=255):
        d.line(up([(x0, y0), (x1, y1)], PAD), fill=tuple(line) + (a,), width=int(wd * Q))
    if kind == 'wide':
        seg(200, 70, 602, 70, 1.6, 215)
        if net == 'bcsn':                      # the gauges' own thin tray
            stroke(im, [(198, 70), (602, 70), (578, 129), (173, 129)], n['dim'], 1.2, pad=PAD)
        if not openish: seg(630, 20, 588, 120, 2.6 if net == 'bcsn' else 1.6, 235)
    else:
        seg(h + 18, 36, w - 14, 36, 1.4, 190)
    save(im, f'{net}-{kind0}')


def flood(kind, round_):
    """An ultimate on its fighter's own panel (GameUI.Flood.cs), white, tinted live: the panel filled, the light in it and a
    streak of it, all upright (the game leans them, so the light's edge can cross them), and the line round it, leant here."""
    w, h = SIZE[kind]
    lean = LEAN if kind == 'wide' else 0.2
    e, end = h * lean, '-round' if round_ else ''
    shape = para(0, 0, w, h, lean)
    if round_: shape = rounded(shape, 14)
    upright = [(x - e / 2 - (h / 2 - y) * lean, y) for x, y in shape]
    im = canvas(w - e, h)
    m = mask(im.size, upright)
    paste(im, Image.new('RGBA', im.size, (255, 255, 255, 255)), m); save(im, f'flood-body-{kind}{end}')
    y, x = np.mgrid[0:im.height, 0:im.width].astype(float) / Q
    cx, r = (212, 270) if kind == 'wide' else (92, 165)      # behind the fighter leaning out
    a = .50 * np.clip(1 - x / (w * .62), 0, 1) + .62 * np.clip(1 - np.hypot(x - cx, (y - h * .55) * 1.3) / r, 0, 1) ** 1.4 + .10 * np.clip(1 - y / (h * .34), 0, 1)
    a = (np.clip(a, 0, 1) * 255).astype(np.uint8)
    im = Image.new('RGBA', im.size, (255, 255, 255, 0)); im.putalpha(ImageChops.multiply(Image.fromarray(a), m)); save(im, f'flood-light-{kind}{end}')
    im = canvas(w, h, FLOOD_PAD)
    stroke(im, shape, (255, 255, 255), 3.4, pad=FLOOD_PAD, glow=8); stroke(im, shape, (255, 255, 255), 3.4, pad=FLOOD_PAD, glow=3)
    save(im, f'flood-line-{kind}{end}')


FLOOD_PAD = 28


def floods():
    for kind in ('wide', 'slim'):
        for round_ in (False, True): flood(kind, round_)
    flood_streak()


def flood_streak():
    x = np.linspace(0, 1, 256)
    a = np.where(x < .2, x / .2, (1 - x) / .8) ** 1.3
    im = Image.new('RGBA', (256, 4), (255, 255, 255, 0)); im.putalpha(Image.fromarray(np.tile((a * 255).astype(np.uint8), (4, 1))))
    im.save(os.path.join(OUT, 'flood-streak.png'), optimize=True)


def header(net):
    """The clock's plate, top centre."""
    n, (w, h) = NETS[net], (260, 78)
    im = canvas(w, h, PAD)
    shape = [(0, 0), (w, 0), (w - 26, h), (26, h)]
    if net in ('wac', 'plain'): shape = rounded(shape, 12 if net == 'wac' else 5)
    m = mask(im.size, shape, PAD)
    paste(im, gradient(im.size, n['top'], n['low'], 0.95), m)
    if net == 'cage':
        paste(im, metal(im.size), ImageChops.multiply(mask(im.size, [(0, 0), (w, 0), (w, 7), (0, 7)], PAD), m))
        paste(im, Image.new('RGBA', im.size, (226, 24, 36, 255)), ImageChops.multiply(mask(im.size, [(0, h - 6), (w, h - 6), (w, h), (0, h)], PAD), m))
    stroke(im, shape, n['line'], 2, pad=PAD, glow=2.4 if net in ('bcsn', 'wac') else 0)
    save(im, f'{net}-clock')


def bug(net):
    """The network's own tag, top left: its three slashes and plate (its name is live type over it)."""
    n, (w, h) = NETS[net], (300, 66)
    im = canvas(w, h, PAD)
    if net == 'bcsn':
        shape = para(52, 4, 236, 56, .5)
        paste(im, gradient(im.size, n['top'], n['low'], 0.95), mask(im.size, shape, PAD)); stroke(im, shape, n['line'], 2.4, pad=PAD, glow=2.4)
        for i, c in enumerate(((46, 92, 122), (54, 150, 184), (44, 226, 248))):
            paste(im, Image.new('RGBA', im.size, c + (255,)), mask(im.size, para(4 + i * 18, 4, 40, 56, .5), PAD))
    elif net == 'cage':
        shape = [(0, 0), (w, 0), (w - 44, h - 12), (w - 58, h), (0, h)]
        m = mask(im.size, shape, PAD)
        paste(im, metal(im.size, 46, 14), m)
        paste(im, Image.new('RGBA', im.size, (226, 24, 36, 255)), ImageChops.multiply(mask(im.size, [(0, h - 6), (w - 62, h - 6), (w - 24, h - 40), (w - 14, h - 40), (w - 54, h), (0, h)], PAD), m))
        for i in range(3):
            paste(im, Image.new('RGBA', im.size, (232, 30, 42, 255)), mask(im.size, para(14 + i * 17, 11, 32, 40, .55), PAD))
    elif net == 'wac':
        shape = rounded(para(0, 0, w - 10, h - 4, .4), 12)
        paste(im, gradient(im.size, n['top'], n['low'], 0.94), mask(im.size, shape, PAD)); stroke(im, shape, n['line'], 1.6, pad=PAD, glow=3)
        for i, c in enumerate(((104, 82, 214), (132, 108, 238), (168, 146, 255))):
            paste(im, Image.new('RGBA', im.size, c + (255,)), mask(im.size, para(34 + i * 17, 14, 30, 36, .5), PAD))
        stroke(im, [(w - 52, h - 8), (w - 26, 6)], (255, 200, 92), 3, closed=False, pad=PAD)
    save(im, f'{net}-bug')


# ---------------------------------------------------------------- the fighters' busts, cut to the panel's slant

# where the face is on ui/kit/portraits/<id>.png (fractions): the centre it's framed on, and how much of it shows
FACE = {'darwin': (.50, .43, .74), 'koko': (.455, .51, .70), 'echo': (.56, .57, .88), 'kaiser': (.56, .47, .80), 'grudge': (.52, .47, .82), 'kroakus': (.50, .45, .84), 'briggs': (.50, .50, .88), 'finn': (.50, .50, .96), 'scourge': (.50, .50, .86), 'cairn': (.60, .56, .72), 'maverick': (.56, .46, .80), 'jackpot': (.50, .55, .84), 'kurenai': (.50, .50, .84), 'morana': (.54, .50, .60)}


def busts():
    for who, (cx, cy, span) in FACE.items():
        src = Image.open(os.path.join(KIT, 'portraits', who + '.png')).convert('RGBA')
        for kind, (w, h) in BUST.items():
            size = (w * Q, h * Q)
            k = span * src.width * (1.0 if kind == 'wide' else .92)
            box = (cx * src.width - k / 2, cy * src.height - k * h / w / 2, cx * src.width + k / 2, cy * src.height + k * h / w / 2)
            im = src.transform(size, Image.EXTENT, box, Image.BICUBIC)
            lean = LEAN if kind == 'wide' else .2
            m = Image.new('L', size, 0)
            ImageDraw.Draw(m).polygon([(x * Q, y * Q) for x, y in para(0, 0, w, h, lean)], fill=255)
            im.putalpha(ImageChops.multiply(im.getchannel('A'), m))
            save(im, f'bust-{who}-{kind}')


# ---------------------------------------------------------------- icons: white, tinted live, one construction (solid shapes, slanted cuts)

def icon(name, draw, w=64, h=64):
    im = Image.new('L', (w * 8, h * 8), 0)
    d = ImageDraw.Draw(im)
    def P(*pts, f=255): d.polygon([(x * 8, y * 8) for x, y in pts], fill=f)
    def O(cx, cy, r, f=255, ry=None): d.ellipse([(cx - r) * 8, (cy - (ry or r)) * 8, (cx + r) * 8, (cy + (ry or r)) * 8], fill=f)
    def L(pts, wd, f=255):
        d.line([(x * 8, y * 8) for x, y in pts], fill=f, width=int(wd * 8), joint='curve')
        for x, y in (pts[0], pts[-1]): O(x, y, wd / 2, f)
    def A(cx, cy, r, a0, a1, wd, f=255): d.arc([(cx - r) * 8, (cy - r) * 8, (cx + r) * 8, (cy + r) * 8], a0, a1, fill=f, width=int(wd * 8))
    draw(P, O, L, A)
    a = im.resize((w * 2, h * 2), Image.LANCZOS)
    out = Image.new('RGBA', a.size, (255, 255, 255, 0)); out.putalpha(a)
    out.save(os.path.join(OUT, 'icon-' + name + '.png'), optimize=True)


def claws(P, O, L, A):
    for i in range(4):
        x = 5 + i * 14; t = (6, 0, 3, 9)[i]
        P((x + 14, 6 + t), (x + 11, 30), (x + 1, 58 - t / 2), (x + 3, 32))


def foxfire(P, O, L, A):                                                  # a flame with a fox's face cut out of it
    P((32, 1), (40, 14), (47, 8), (50, 22), (58, 24), (57, 42), (48, 56), (32, 62), (16, 56), (7, 42), (6, 24), (13, 26), (16, 12), (24, 18))
    P((17, 26), (25, 33), (39, 33), (47, 26), (46, 42), (32, 56), (18, 42), f=0)
    P((21, 39), (29, 43), (28, 47), (23, 44))
    P((43, 39), (35, 43), (36, 47), (41, 44))


def banana(P, O, L, A):                                                   # a banana standing in front of a tall shield
    P((10, 3), (54, 3), (54, 61), (10, 61)); P((15, 8), (49, 8), (49, 56), (15, 56), f=0)
    P((38, 11), (43, 13), (43, 20), (45, 32), (40, 45), (29, 53), (20, 51), (20, 47), (28, 43), (34, 33), (35, 21))


def boot(P, O, L, A):                                                     # a heavy boot, and the lines under it that hold it up
    P((14, 3), (38, 3), (38, 24), (56, 30), (60, 38), (60, 44), (12, 44), (12, 26))
    P((12, 11), (40, 11), (40, 15), (12, 15), f=0)
    P((17, 49), (55, 49), (52, 53), (20, 53)); P((25, 57), (47, 57), (44, 61), (28, 61))


def moon(P, O, L, A):                                                     # a crescent, opening left, with a cut of light beside it
    O(33, 32, 29); O(21, 27, 25, 0)
    P((4, 40), (30, 26), (12, 46))


def tank(P, O, L, A):
    """Morana: the tank on her back: banded, the needle under it, its valve on top."""
    P((25, 2), (39, 2), (39, 8), (35, 8), (35, 13), (29, 13), (29, 8), (25, 8))
    O(32, 30, 19); P((15, 38), (49, 38), (40, 52), (24, 52)); P((27, 50), (37, 50), (32, 63))
    for y in (22, 32, 42): L([(8, y), (32, y + 3.5), (56, y)], 3.4, 0)


def resin(P, O, L, A):
    """Morana: a glob of it, one drop running down."""
    O(29, 26, 20); O(43, 34, 14); O(19, 38, 12); P((36, 40), (50, 40), (46, 56), (40, 56)); O(43, 55, 5.5); P((14, 40), (24, 40), (22, 52), (17, 52)); O(19.5, 52, 3.6)
    A(29, 26, 13, 185, 265, 4.5, 0)


def gasmask(P, O, L, A):
    """Morana: her gas mask, from in front."""
    P((14, 12), (22, 4), (42, 4), (50, 12), (55, 30), (48, 44), (40, 50), (24, 50), (16, 44), (9, 30))
    O(20.5, 25, 9.5, 0); O(43.5, 25, 9.5, 0); O(20.5, 25, 5); O(43.5, 25, 5)
    O(32, 48, 14, 0); O(32, 48, 11.5); L([(26, 44), (38, 44)], 2.4, 0); L([(25, 48.5), (39, 48.5)], 2.4, 0); L([(26, 53), (38, 53)], 2.4, 0)


def honey(P, O, L, A):
    P((14, 6), (50, 6), (53, 10), (53, 15), (50, 19), (14, 19), (11, 15), (11, 10))
    P((15, 22), (49, 22), (56, 32), (56, 50), (50, 59), (14, 59), (8, 50), (8, 32))
    P((14, 22), (50, 22), (51, 30), (46, 30), (45, 42), (40, 44), (37, 40), (36, 32), (29, 32), (28, 37), (23, 38), (21, 31), (13, 31), f=0)


def shield(P, O, L, A):
    P((32, 4), (56, 12), (55, 34), (47, 49), (32, 60), (17, 49), (9, 34), (8, 12))
    P((32, 12), (49, 18), (48, 33), (42, 44), (32, 52), f=0)


def waves(P, O, L, A):
    O(48, 32, 7)
    for r in (17, 28, 39): A(48, 32, r, -42, 42, 5); A(48, 32, r, 138, 222, 5)


def drop(P, O, L, A):
    """Finn: a drop of water (he is in a puddle, and quicker for it)."""
    a = [np.radians(t) for t in range(-28, 209, 12)]
    P((32, 3), *[(32 + 21 * np.cos(t), 40 + 21 * np.sin(t)) for t in a])
    A(32, 40, 12, 95, 170, 4.5, 0)


def crystal(P, O, L, A):
    """Cairn: a cluster of three, one tall."""
    P((32, 2), (43, 16), (40, 58), (24, 58), (21, 16))
    P((9, 24), (18, 30), (21, 58), (12, 58), (4, 36)); P((55, 18), (61, 31), (53, 58), (43, 58), (46, 28))
    L([(32, 4), (32, 57)], 2.6, 0); L([(22, 17), (32, 23), (42, 17)], 2.6, 0)


def bomb(P, O, L, A):
    """Maverick: one of his rack, with a skull on it and its fuse lit."""
    O(29, 38, 23)
    P((23, 9), (37, 9), (37, 20), (23, 20))
    L([(31, 9), (34, 4), (42, 4), (47, 9)], 4)
    for dx, dy in ((0, -7), (6, -3), (7, 4), (-1, 7)): L([(52 + dx * .45, 13 + dy * .45), (52 + dx, 13 + dy)], 3)
    O(29, 36, 11, 0); P((23, 42), (35, 42), (35, 51), (23, 51), f=0)
    O(24.6, 37, 3.4); O(33.4, 37, 3.4); L([(29, 45), (29, 51)], 2)


def bubble(P, O, L, A):
    """Finn: what he has swallowed, in a bubble."""
    O(32, 32, 28); O(32, 32, 21, 0)
    O(24, 23, 6); O(33, 17.5, 3)


def target(P, O, L, A):
    A(32, 32, 18, 0, 360, 4)
    O(32, 32, 4)
    for x, y in ((32, 5), (32, 59), (5, 32), (59, 32)): L([(x, y), (32 + (x - 32) * .45, 32 + (y - 32) * .45)], 3.6)
    for sx in (0, 1):
        for sy in (0, 1):
            x, y = 3 + sx * 58, 3 + sy * 58; k = 12
            L([(x + (k if not sx else -k), y), (x, y), (x, y + (k if not sy else -k))], 3.6)


def drone(P, O, L, A):
    for s in (-1, 1):
        c = 48
        L([(c, 25), (c + s * 30, 19)], 5); L([(c + s * 30, 20), (c + s * 30, 12)], 4)
        O(c + s * 30, 10, 17, ry=3)
        L([(c + s * 11, 36), (c + s * 17, 50)], 4)
    P((33, 18), (63, 18), (69, 28), (61, 40), (35, 40), (27, 28))
    O(48, 31, 7, 0); O(48, 31, 4)


def blasters(P, O, L, A):
    for s in (-1, 1):
        def X(*pts, f=255): P(*[(64 + s * x, y) for x, y in pts], f=f)
        X((12, 24), (16, 18), (50, 26), (56, 34), (54, 40), (12, 31))      # barrel and body
        X((40, 34), (54, 38), (54, 58), (44, 60), (38, 46))                # grip
        X((24, 34), (36, 37), (34, 46), (26, 43))                          # guard
        X((20, 23), (34, 26), (33, 29), (20, 26), f=0)
    P((64, 2), (69, 14), (80, 6), (74, 19), (64, 15), (54, 19), (48, 6), (59, 14))


def arms(P, O, L, A):
    """The blasters up on the backpack's arms."""
    P((50, 40), (78, 40), (82, 60), (46, 60))
    for s in (-1, 1):
        def X(*pts, f=255): P(*[(64 + s * x, y) for x, y in pts], f=f)
        L([(64 + s * 12, 46), (64 + s * 32, 38), (64 + s * 34, 20)], 6)
        X((26, 6), (58, 6), (62, 12), (58, 19), (26, 19))
        X((44, 9), (56, 9), (56, 12), (44, 12), f=0)


def fist(P, O, L, A):
    P((10, 24), (14, 12), (24, 9), (50, 10), (57, 17), (57, 38), (50, 48), (46, 58), (20, 58), (17, 48), (9, 40))
    for x in (24.5, 35.5, 46.5): L([(x, 9), (x, 27)], 2.6, 0)
    L([(14, 31), (38, 31), (42, 37), (34, 42), (20, 42)], 2.8, 0)


def brain(P, O, L, A):
    for x, y, r in ((22, 20, 13), (36, 16, 13), (48, 24, 12), (14, 32, 11), (26, 36, 14), (42, 38, 13), (52, 36, 9)): O(x, y, r)
    P((36, 44), (48, 44), (46, 58), (38, 58))
    L([(12, 27), (22, 24), (28, 30), (38, 22), (44, 28), (54, 25)], 3, 0)
    L([(16, 40), (26, 36), (34, 42), (46, 37)], 3, 0)


def crescent(P, O, L, A):
    """Kroakus's great shuriken: a bladed moon round its grip."""
    O(30, 34, 28); O(42, 22, 25, 0)
    P((2, 32), (10, 6), (17, 20)); P((32, 62), (58, 54), (44, 47))
    A(35, 29, 11, 0, 360, 5)


def kunai(P, O, L, A):
    """His kunai, point up to the right, on its chain."""
    P((61, 3), (52, 28), (39, 32), (32, 25), (36, 12))
    L([(35, 29), (24, 40)], 5.5)
    A(18, 46, 7.5, 0, 360, 4.5)
    L([(11, 52), (5, 59)], 4.5)


def crate(P, O, L, A):
    """Briggs's ore crate, open at the top, somebody's boots sticking out of it."""
    P((6, 26), (58, 26), (54, 61), (10, 61))
    for y in (37, 49): L([(8, y), (56, y)], 2.6, 0)
    L([(20, 27), (22, 60)], 2.6, 0); L([(44, 27), (42, 60)], 2.6, 0)
    L([(24, 25), (21, 10)], 6.5); L([(40, 25), (44, 13)], 6.5)
    P((12, 3), (25, 3), (25, 11), (12, 11)); P((40, 5), (54, 9), (52, 17), (39, 13))


def rock(P, O, L, A):
    """The boulder he rolls."""
    P((20, 4), (43, 3), (58, 17), (62, 38), (50, 57), (27, 62), (8, 52), (2, 30), (8, 13))
    L([(22, 14), (31, 25), (27, 36), (37, 45)], 3.4, 0); L([(31, 25), (45, 21)], 3, 0); L([(27, 36), (15, 41)], 3, 0)


def dot(P, O, L, A): O(32, 32, 29)


# ---------------------------------------------------------------- the home screen's tiles: a plate (idle, focused) and the fighters standing in it

TILES = {'play': (820, 318), 'half': (430, 252)}
TLEAN = .28


def tile(name):
    """What is inside a tile, square: the game leans it, cuts it and frames it (GameUI.Slab.cs)."""
    w, h = TILES[name]
    for state in ('idle', 'focus'):
        im = canvas(w, h)
        gold = name == 'play'
        top, low = ((255, 214, 74), (240, 150, 18)) if gold else ((24, 78, 150), (9, 34, 78)) if state == 'focus' else ((14, 42, 78), (5, 17, 37))
        im.alpha_composite(gradient(im.size, top, low, 1))
        # two broad slashes, the circuit's own mark, and the lighter slab the match bars carry
        sl = Image.new('RGBA', im.size, (0, 0, 0, 0)); d = ImageDraw.Draw(sl)
        c = (255, 240, 170, 105) if gold else (40, 130, 210, 62)
        for x0, wd in ((.50, .07), (.60, .16)):
            d.polygon(up([(w * x0 + 90, 0), (w * (x0 + wd) + 90, 0), (w * (x0 + wd) - 50, h), (w * x0 - 50, h)]), fill=c)
        im.alpha_composite(sl)
        if gold:                                          # printed dots fading off to the left, as on a fight poster
            dots = Image.new('RGBA', im.size, (0, 0, 0, 0)); d = ImageDraw.Draw(dots)
            for iy in range(0, 31):
                for ix in range(0, 38):
                    x, y = 14 + ix * 11 + (iy % 2) * 5.5, 8 + iy * 10; r = 3.6 * (1 - ix / 38) * (iy / 31)
                    if r > .5: d.ellipse([(x - r) * Q, (y - r) * Q, (x + r) * Q, (y + r) * Q], fill=(196, 96, 0, 120))
            im.alpha_composite(dots)
        save(im, f'tile-{name}-{state}', HOME)


def tile_art(name, size, cast, rise=34):
    """`cast`: (fighter, centre x, width, dy) in the tile's units, back to front; heads may rise above the plate."""
    w, h = size
    im = canvas(w, h + rise)
    for who, cx, wd, dy in cast:
        src = Image.open(os.path.join(KIT, 'portraits', who + '.png')).convert('RGBA')
        src = src.crop(src.getbbox())
        ht = wd * src.height / src.width
        src = src.resize((int(wd * Q), int(ht * Q)), Image.LANCZOS)
        # shoulders cut off by the picture's own edge fade out instead of ending in a straight line
        a = np.asarray(src.getchannel('A')).astype(float); sh, sw = a.shape
        side = np.clip(np.minimum(np.arange(sw), np.arange(sw)[::-1]) / (sw * .13), 0, 1)[None]
        low = np.clip((np.arange(sh) / sh - .5) / .12, 0, 1)[:, None]
        src.putalpha(Image.fromarray((a * (1 - low * (1 - side))).astype(np.uint8)))
        im.alpha_composite(src, (max(0, int((cx - wd / 2) * Q)), max(0, int((h + rise - ht + dy) * Q))))
    # kept inside the plate's sides and floor, open at the top
    d = h * TLEAN; top = d * (h + rise) / h
    m = Image.new('L', im.size, 0)
    ImageDraw.Draw(m).polygon([(x * Q, y * Q) for x, y in ((top + 4, 0), (w + top - d - 4, 0), (w - d - 5, h + rise - 5), (4, h + rise - 5))], fill=255)
    im.putalpha(ImageChops.multiply(im.getchannel('A'), m))
    save(im, 'art-' + name, HOME)


# ---------------------------------------------------------------- the character select's hexagons

HEX = (192, 166)                     # a regular hexagon: in the honeycomb every cell shares its whole edge with its neighbours
HPAD = 30                            # room round it for a ring's glow
FRAME = 9                            # how wide the steel frame is; the fighter stays inside it
# the face on ui/kit/portraits/<id>.png (fractions): its centre, and how much of the picture's width the hexagon shows
HEX_CAST = {'darwin': (.46, .47, .66), 'koko': (.50, .52, .64), 'kaiser': (.56, .47, .72), 'grudge': (.52, .47, .64), 'echo': (.58, .60, .78), 'kroakus': (.56, .35, .54),
            'briggs': (.57, .46, .60), 'finn': (.54, .43, .80), 'scourge': (.52, .47, .70), 'cairn': (.60, .60, .64), 'maverick': (.55, .58, .68), 'jackpot': (.62, .35, .72), 'kurenai': (.52, .47, .66), 'morana': (.54, .50, .50)}


def hexagon(inset=0):
    w, h = HEX
    k = inset * 1.12
    return [(w * .25 + k * .55, inset), (w * .75 - k * .55, inset), (w - k, h / 2), (w * .75 - k * .55, h - inset), (w * .25 + k * .55, h - inset), (k, h / 2)]


def hexagons():
    w, h = HEX
    blank = lambda: canvas(w, h, HPAD)
    def slashes(im, m, c):
        sl = blank(); d = ImageDraw.Draw(sl)
        for x0, wd in ((.52, .07), (.64, .18)):
            d.polygon(up([(w * x0 + 44, 0), (w * (x0 + wd) + 44, 0), (w * (x0 + wd) - 40, h), (w * x0 - 40, h)], HPAD), fill=c)
        paste(im, sl, m)
    im = blank(); m = mask(im.size, hexagon(), HPAD)
    paste(im, gradient(im.size, (34, 92, 158), (6, 22, 50), 1), m); slashes(im, m, (90, 190, 250, 66)); save(im, 'hex-plate', PICK)
    # lit: white, tinted live in the player's colour
    im = blank()
    paste(im, gradient(im.size, (255, 255, 255), (120, 120, 120), 1), m); slashes(im, m, (255, 255, 255, 120)); save(im, 'hex-lit', PICK)
    # the frame, over the fighter: a dark seam where two cells meet, bevelled steel, and a cyan line round the opening
    im = blank(); band = ImageChops.subtract(m, mask(im.size, hexagon(FRAME), HPAD))
    paste(im, gradient(im.size, (196, 214, 232), (74, 96, 124), 1), band)
    lit = blank(); d = ImageDraw.Draw(lit); o, n = up(hexagon(), HPAD), up(hexagon(FRAME), HPAD)
    for k, c in enumerate(((255, 255, 255, 90), (255, 255, 255, 20), (0, 8, 24, 90), (0, 8, 24, 120), (0, 8, 24, 60), (255, 255, 255, 60))):
        d.polygon([o[k], o[(k + 1) % 6], n[(k + 1) % 6], n[k]], fill=c)
    paste(im, lit, band)
    stroke(im, hexagon(.9), (5, 15, 34), 1.8, pad=HPAD); stroke(im, hexagon(FRAME), (5, 15, 34), 3.4, pad=HPAD); stroke(im, hexagon(FRAME - .4), (52, 206, 240), 1.3, pad=HPAD)
    save(im, 'hex-frame', PICK)
    im = blank(); stroke(im, hexagon(FRAME / 2), (255, 255, 255), FRAME, pad=HPAD, glow=5); save(im, 'hex-ring', PICK)
    im = blank(); paste(im, gradient(im.size, (12, 30, 56), (6, 17, 34), .8), m); save(im, 'hex-empty', PICK)
    # the one in use, on CUSTOMIZE: bevelled gold round the face and a gold foot for the words; and the two strokes standing off its right side
    im = blank(); gold = gradient(im.size, (255, 226, 122), (236, 158, 34), 1)
    paste(im, gold, ImageChops.subtract(m, mask(im.size, hexagon(12), HPAD)))
    foot = Image.new('L', im.size, 0); ImageDraw.Draw(foot).rectangle([0, (HPAD + h - 40) * Q, im.width, im.height], fill=255)
    paste(im, gradient(im.size, (255, 214, 84), (244, 176, 44), 1), ImageChops.multiply(m, foot))
    stroke(im, hexagon(1.2), (255, 243, 190), 2, pad=HPAD); stroke(im, hexagon(.2), (122, 74, 14), 1.4, pad=HPAD); stroke(im, hexagon(12), (122, 74, 14), 1.6, pad=HPAD)
    d = ImageDraw.Draw(im); d.rectangle([0, (HPAD + h - 40) * Q, im.width, im.height], fill=(0, 0, 0, 0)); paste(im, gradient(im.size, (255, 214, 84), (244, 176, 44), 1), ImageChops.multiply(m, foot))
    stroke(im, hexagon(1.2), (255, 243, 190), 2, pad=HPAD); save(im, 'hex-use', PICK)
    im = blank(); o = hexagon(-9)
    lerp = lambda a, b, t: (a[0] + (b[0] - a[0]) * t, a[1] + (b[1] - a[1]) * t)
    for a, b, t0, t1 in ((o[1], o[2], .16, 1), (o[2], o[3], 0, .84)):
        stroke(im, [lerp(a, b, t0), lerp(a, b, t1)], (255, 208, 74), 3.6, closed=False, pad=HPAD, glow=3)
    save(im, 'hex-mark', PICK)
    for who, (cx, cy, span) in HEX_CAST.items():
        src = Image.open(os.path.join(KIT, 'portraits', who + '.png')).convert('RGBA')
        k = span * src.width / w                           # the portrait's pixels to one of the hexagon's units
        x, y = cx * src.width - k * (w / 2 + HPAD), cy * src.height - k * (h / 2 + HPAD)
        size = blank().size
        im = src.transform(size, Image.EXTENT, (x, y, x + k * (w + 2 * HPAD), y + k * (h + 2 * HPAD)), Image.BICUBIC)
        im.putalpha(ImageChops.multiply(im.getchannel('A'), mask(size, hexagon(FRAME / 2), HPAD))); save(im, 'hex-' + who, PICK)


# ---------------------------------------------------------------- the VS screen: one player's panel, grey, tinted live in their colour and leant by the game

def versus():
    w, h = 960, 1080
    y, x = np.mgrid[0:h, 0:w].astype(float)
    u, v = x / w, y / h
    # lit from behind the fighter, falling away to the edges and to the names' end
    g = 74 + 128 * np.exp(-(((u - .5) / .52) ** 2 + ((v - .42) / .44) ** 2))
    for x0, wd, k in ((.10, .035, 20), (.17, .11, 26), (.72, .15, 24), (.90, .04, 18)): g += k * ((u > x0) & (u < x0 + wd))
    g *= 1 - .62 * np.clip((v - .62) / .38, 0, 1) ** 1.2
    # printed dots growing toward the foot, as on HOME's tile
    cell = 20
    row = np.floor(y / cell); cx = (x + (row % 2) * cell / 2) % cell - cell / 2; cy = y % cell - cell / 2
    r = cell * .46 * np.clip((v - .46) / .54, 0, 1)
    g *= 1 - .30 * np.clip(r - np.hypot(cx, cy) + .5, 0, 1)
    g = np.clip(g + rng.normal(0, 1.2, g.shape), 0, 255).astype(np.uint8)
    Image.fromarray(np.dstack([g, g, g])).save(os.path.join(VS, 'panel.png'), optimize=True)


if __name__ == '__main__':
    if ONLY in ('', 'match'):
        for net in NETS:
            for kind in SIZE: panel(net, kind)
            header(net)
            if net != 'plain': bug(net)
        floods()
        busts()
        for f, w in ((claws, 64), (honey, 64), (shield, 64), (waves, 96), (target, 64), (drone, 96), (blasters, 128), (arms, 128), (fist, 64), (brain, 64), (banana, 64), (boot, 64), (dot, 64), (crescent, 64), (kunai, 64), (crate, 64), (rock, 64), (drop, 64), (bubble, 64), (crystal, 64), (bomb, 64), (foxfire, 64), (moon, 64), (tank, 64), (resin, 64), (gasmask, 64)): icon(f.__name__, f, w)
    if ONLY == 'flood': floods()
    if ONLY in ('', 'home'):
        for t in TILES: tile(t)
        tile_art('play', TILES['play'], (('kaiser', 494, 306, 44), ('grudge', 652, 392, 38)), 54)
        tile_art('local', TILES['half'], (('koko', 300, 212, -46), ('darwin', 166, 224, -50)), 30)
        tile_art('online', TILES['half'], (('echo', 232, 228, -56),), 30)
    if ONLY in ('', 'pick'): hexagons()
    if ONLY in ('', 'vs'): versus()
    for o in (OUT, HOME, PICK, VS): print(o, len([f for f in os.listdir(o) if f.endswith('.png')]), 'pictures,', sum(os.path.getsize(os.path.join(o, f)) for f in os.listdir(o)) // 1024, 'KB')
