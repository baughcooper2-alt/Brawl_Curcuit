"""The fighters' colours: each palette repaints parts of a fighter's own paint (fur, skin, cloth, metal...) and leaves its
eyes, teeth and glow alone. A part is found by its colour, so one small table per palette recolours the model in the game
(Toon.shader _Skin), the select screen's head and the big portraits alike.

    python tools/fighters/palettes/palettes.py [fighter ...]      writes everything (models.json "skins" too), or only theirs
    python tools/fighters/palettes/palettes.py --sheet out.jpg [fighter ...]    only a picture of every palette, to look at

A palette is {part: (hue, saturation x, brightness x)}; the hue None keeps the part's own; a fourth number is how much of the new hue
white gets, which has none of its own to turn (feathers). FIGHTERS holds each fighter's parts:
(hue, half width in degrees, least saturation, most saturation, least value, most value).
"""
import json, os, sys
import numpy as np
from PIL import Image

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), '..', '..', '..', 'BrawlCircuit', 'Assets', 'StreamingAssets'))
KIT = os.path.join(ROOT, 'ui', 'kit')
N = 32  # steps along each side of a table

DARK, ANY = 0.0, 1.0
FIGHTERS = {
    'darwin': dict(kit='darwin', parts=dict(
        fur=(6, 24, .30, 1, .03, .60), skin=(26, 14, .20, .72, .62, 1), brain=(350, 14, .40, 1, .58, 1)),
        palettes=[
            ('Silverback', '#aab4c4', dict(fur=(220, .22, 1.75), skin=(18, .62, .62), brain=(200, 1.0, 1.05))),
            ('Toxic',      '#8ed83a', dict(fur=(268, .85, .95), skin=(92, 1.05, .95), brain=(84, 1.15, 1.15))),
            ('Frostbite',  '#dcefff', dict(fur=(208, .28, 2.5), skin=(212, .85, .92), brain=(262, .9, 1.05))),
            ('Magma',      '#ff5a1e', dict(fur=(230, .25, .55), skin=(10, 1.35, .88), brain=(36, 1.4, 1.2))),
        ]),
    'duddud': dict(kit='koko', parts=dict(
        fur=(16, 16, .62, 1, .06, 1), skin=(17, 17, .14, .58, .50, 1), vest=(52, 24, .22, .75, .08, .50), cloth=(354, 9, .45, 1, .12, .70)),
        palettes=[
            ('Snow Monkey', '#f2ece2', dict(fur=(32, .12, 1.75), skin=(4, 1.15, .92), vest=(214, 1.3, 1.1), cloth=(214, 1, 1.1))),
            ('Night Ops',   '#4a5270', dict(fur=(228, .42, .62), skin=(20, .75, .62), vest=(350, 1.3, 1.0), cloth=(44, 1.1, 1.5))),
            ('Jungle',      '#e8b93a', dict(fur=(42, .95, 1.35), skin=(24, .9, .72), vest=(168, 1.4, 1.1), cloth=(168, 1, 1.0))),
            ('Bubblegum',   '#ff7fc0', dict(fur=(328, .72, 1.45), skin=(18, .7, 1.0), vest=(262, 1.1, 1.5), cloth=(190, 1, 1.3))),
        ]),
    'kaiser': dict(kit='kaiser', parts=dict(
        tan=(31, 13, .30, 1, .50, 1), dark=(4, 36, .10, .70, .03, .44), armour=(66, 28, .10, .66, .12, .80)),
        palettes=[
            ('Desert',   '#d8b878', dict(tan=(24, .75, .92), dark=(20, .9, 1.25), armour=(38, 1.25, 1.55))),
            ('Navy',     '#3a66b8', dict(tan=(30, .32, 1.05), dark=(220, .7, 1.0), armour=(218, 2.0, 1.15))),
            ('Wolf',     '#b8c0cc', dict(tan=(214, .14, .92), dark=(216, .6, 1.4), armour=(356, 1.9, .95))),
            ('Arctic',   '#eef4fa', dict(tan=(40, .22, 1.12), dark=(214, .35, 2.2), armour=(204, .55, 2.0))),
        ]),
    'grudge': dict(kit='grudge', parts=dict(
        fur=(332, 40, 0, .45, .03, .42), pink=(332, 14, .42, 1, .30, 1), leather=(24, 16, .28, .8, .05, .42)),
        palettes=[
            ("Acid",         '#7dea2a', dict(fur=(150, .7, 1.0), pink=(96, 1.05, .95), leather=(270, 1, 1.2))),
            ('Electric',  '#25d6ff', dict(fur=(226, 1.6, 1.15), pink=(190, 1.1, 1.05), leather=(226, .9, 1.1))),
            ('Hellcat',   '#ff3a22', dict(fur=(8, 1.5, 1.0), pink=(8, 1.2, 1.0), leather=(36, 1.0, 1.5))),
            ('Ghost',     '#e8e4f4', dict(fur=(262, .45, 3.0), pink=(276, .85, .95), leather=(262, .5, 1.3))),
        ]),
    'echo': dict(kit='echo', parts=dict(
        fur=(262, 38, 0, .55, .04, .56), hair=(282, 34, .05, .30, .60, .97), wing=(338, 20, .28, .85, .10, .62), belly=(28, 12, .28, .75, .45, .95), glow=(284, 26, .38, 1, .58, 1)),
        palettes=[
            ('Vampire',   '#e02846', dict(fur=(350, .75, .75), hair=(20, .3, 1.05), wing=(356, 1.45, 1.05), belly=(16, .55, 1.05), glow=(354, 1.1, 1.1))),
            ('Albino',    '#f4eef8', dict(fur=(268, .22, 2.4), hair=(330, .7, 1.05), wing=(338, .8, 1.7), belly=(14, .55, 1.1), glow=(340, .9, 1.1))),
            ('Fruit Bat', '#f0982c', dict(fur=(22, 1.8, 1.2), hair=(44, 2.2, 1.02), wing=(20, .9, .72), belly=(40, 1.1, 1.1), glow=(48, 1.0, 1.15))),
            ('Reef',      '#1fd0b4', dict(fur=(188, 1.5, 1.05), hair=(158, 1.5, 1.05), wing=(210, 1.3, 1.1), belly=(42, .8, 1.1), glow=(160, 1.0, 1.1))),
        ]),
    'kroakus': dict(kit='kroakus', parts=dict(
        skin=(68, 17, .45, 1, .25, 1), robe=(154, 24, .40, 1, .04, .75), sash=(17, 12, .60, 1, .28, 1)),
        palettes=[
            ('Poison Dart', '#2a7cff', dict(skin=(212, 1.0, 1.05), robe=(240, .5, .62), sash=(52, 1.0, 1.15))),
            ('Red Ninja',   '#e8322c', dict(skin=(38, 1.0, 1.05), robe=(356, 1.0, 1.15), sash=(230, .35, .42))),
            ('Royal',       '#8a4ae0', dict(skin=(150, .72, .92), robe=(268, .9, 1.15), sash=(46, 1.0, 1.1))),
            ('Tree Frog',   '#ff8f6a', dict(skin=(14, .85, 1.08), robe=(196, 1.0, 1.05), sash=(180, .9, 1.0))),
        ]),
    'briggs': dict(kit='briggs', parts=dict(
        fur=(292, 58, 0, .45, .03, .36), leather=(15, 13, .38, 1, .08, .62), cloth=(350, 9, .55, 1, .15, .85), brass=(38, 11, .45, 1, .45, 1)),
        palettes=[
            ('Coal Dust',  '#e8c040', dict(fur=(220, .35, .75), leather=(220, .28, .72), cloth=(46, 1.05, 1.35), brass=(210, .15, 1.0))),
            ('Gold Rush',  '#f0c25a', dict(fur=(32, 1.9, 1.6), leather=(152, .9, .85), cloth=(214, .95, 1.0), brass=(44, 1.0, 1.1))),
            ('Star-Nose',  '#ff7aa8', dict(fur=(264, 1.7, 1.35), leather=(200, .8, 1.0), cloth=(172, .9, 1.15), brass=(330, .7, 1.05))),
            ('Snowdrift',  '#e4ecf4', dict(fur=(212, .35, 3.0), leather=(212, .75, .95), cloth=(204, .8, 1.3), brass=(204, .3, 1.1))),
        ]),
    'kurenai': dict(kit='kurenai', parts=dict(
        fur=(20, 180, 0, .26, .40, 1), red=(355, 18, .38, 1, .12, 1), cloth=(250, 180, 0, .34, .02, .30), gold=(40, 15, .45, 1, .30, 1)),
        palettes=[
            ('Black Lotus', '#3a3550', dict(fur=(250, .9, .34, .10), red=(278, .75, 1.05), gold=(215, .30, 1.05))),
            ('Blue Moon',   '#3f8cff', dict(fur=(214, 1.0, .98, .05), red=(214, .95, 1.05), gold=(200, .35, 1.1))),
            ('Autumn Fox',  '#ff8a2a', dict(fur=(26, 1.0, .96, .52), red=(14, .55, .42), gold=(44, .9, 1.0))),
            ('Jade Shrine', '#2fbf7a', dict(fur=(60, .8, .99, .06), red=(154, .85, .80), gold=(46, 1.0, 1.0))),
        ]),
    'jackpot': dict(kit='jackpot', parts=dict(
        coat=(150, 26, .45, 1, .05, 1), gold=(42, 14, .50, 1, .25, 1), lining=(342, 24, .45, 1, .10, .80)),
        palettes=[
            ('High Roller', '#6a3cff', dict(coat=(262, .85, 1.05), gold=(46, .55, 1.1), lining=(190, .9, .9))),
            ('Red Table',   '#e02638', dict(coat=(354, 1.05, 1.25), lining=(150, .9, .75))),
            ('House Money', '#dfe6ef', dict(coat=(215, .14, 2.3), gold=(8, 1.0, .85), lining=(220, .7, .8))),
            ('Night Shift', '#2f3a55', dict(coat=(222, .55, .62), gold=(205, .35, 1.15), lining=(262, .8, .8))),
        ]),
    'finn': dict(kit='finn', parts=dict(
        skin=(226, 20, .45, 1, .10, 1), spots=(193, 13, .40, 1, .15, 1), belly=(25, 40, 0, .22, .55, 1)),
        palettes=[
            ('Sunset Reef', '#ff7a4a', dict(skin=(12, .85, 1.05), spots=(46, 1.0, 1.15), belly=(34, 1.6, 1.0))),
            ('Bubblegum',   '#ff8fd0', dict(skin=(322, .62, 1.15), spots=(188, .8, 1.15), belly=(330, .8, 1.0))),
            ('Kelp',        '#37c46e', dict(skin=(152, .9, .72), spots=(74, .9, 1.15), belly=(60, 1.4, .97))),
            ('Midnight',    '#7a5cff', dict(skin=(258, .8, .42), spots=(286, .75, 1.25), belly=(250, .7, .80))),
        ]),
    'cairn': dict(kit='cairn', parts=dict(
        skin=(222, 38, .04, .34, .12, .86), shell=(33, 16, .12, .42, .40, 1), cloth=(12, 24, .05, .28, .08, .36), crystal=(182, 40, .36, 1, .12, 1)),
        palettes=[
            ('Old Growth', '#7fc24a', dict(skin=(34, 1.5, .92), shell=(92, 1.5, .62), cloth=(26, 1.8, .8), crystal=(78, 1.0, 1.7))),
            ('Amethyst',   '#a86cff', dict(skin=(262, 1.7, .82), shell=(300, .55, .98), cloth=(250, 1.5, .8), crystal=(276, .85, 1.45))),
            ('Obsidian',   '#4be0ff', dict(skin=(230, 1.2, .46), shell=(222, .55, .42), cloth=(222, .6, .6), crystal=(188, .62, 2.2))),
            ('Citrine',    '#ffb52e', dict(skin=(24, 2.0, .74), shell=(44, .55, 1.10), cloth=(210, 1.4, .9), crystal=(40, 1.05, 1.9))),
        ]),
    'maverick': dict(kit='maverick', parts=dict(
        feather=(260, 180, 0, .15, .54, 1), bill=(36, 13, .55, 1, .55, 1), leather=(18, 18, .28, .92, .05, .60), cloth=(72, 26, .25, .90, .08, .52), bomb=(2, 14, .66, 1, .30, 1)),
        palettes=[
            ('Night Raid', '#5468d8', dict(feather=(232, .6, .40, .30), bill=(42, .72, .86), leather=(226, .60, .60), cloth=(230, .55, .62), bomb=(268, .85, 1.05))),
            ('Desert Ace', '#e0b060', dict(feather=(38, .5, .96, .17), bill=(17, 1.05, .94), leather=(34, .62, 1.7), cloth=(34, .70, 1.4), bomb=(186, .85, .90))),
            ('Flamingo',   '#ff7fb4', dict(feather=(340, .5, 1.0, .34), bill=(24, .35, .42), leather=(196, .85, 1.0), cloth=(262, .45, .80), bomb=(48, 1.0, 1.15))),
            ('Arctic',     '#8fd8f0', dict(feather=(200, .5, 1.0, .15), bill=(26, 1.0, 1.0), leather=(212, .40, 1.5), cloth=(204, .70, 1.15), bomb=(206, .95, 1.10))),
        ]),
    # (the yellow of her tank stays: it's what her gas looks like)
    'morana': dict(kit='morana', parts=dict(
        shell=(41, 9, .55, 1, .35, 1), suit=(176, 24, .20, 1, .08, .95), ruff=(38, 14, .08, .42, .55, 1), leather=(26, 14, .20, .55, .08, .55)),
        palettes=[
            ('Hornet',       '#ff6a1c', dict(shell=(16, 1.05, 1.0), suit=(228, .30, .42), ruff=(20, 1.3, .80), leather=(14, 1.1, .8))),
            ('Cuckoo Wasp',  '#22d0b8', dict(shell=(172, .95, .90), suit=(292, .80, .85), ruff=(300, .5, .95), leather=(262, .6, .9))),
            ('Winter Queen', '#cfe6f6', dict(shell=(206, .28, 1.35), suit=(220, 1.05, .90), ruff=(210, .25, 1.05), leather=(214, .55, .95))),
            ('Red Alert',    '#d8202c', dict(shell=(45, .95, 1.05), suit=(356, 1.25, .95), ruff=(30, .4, .62), leather=(220, .25, .55))),
        ]),
    # His looks are painted, not only recoloured (../scourge/skins.py): these tables are for his pictures and whatever wears no paint of its own.
    'scourge': dict(kit='scourge', parts=dict(
        skin=(352, 15, .46, 1, .08, 1), cloth=(284, 46, .04, .50, .03, .62), gold=(33, 14, .44, 1, .30, 1), pale=(12, 20, .08, .42, .62, 1), eye=(53, 8, .55, 1, .60, 1)),
        painted=True, palettes=[
            ('Albino',    '#f2dede', dict(skin=(352, .10, 2.6), cloth=(330, .55, .85), gold=(222, .16, 1.05), pale=(352, 2.0, .92), eye=(350, 1.0, 1.0))),
            ('Blue Ring', '#2a86ff', dict(skin=(38, .98, 1.25), cloth=(270, .35, .80), pale=(212, 2.2, 1.0), eye=(190, .6, 1.0))),
            ('Admiral',   '#ff8a3a', dict(skin=(22, 1.05, 1.15), cloth=(226, 2.2, 1.15), pale=(40, .15, 1.08))),
            ('Aurora',    '#9a5cff', dict(skin=(268, .92, 1.08), cloth=(250, .22, .72), gold=(225, .14, 1.05), pale=(268, 1.7, 1.0), eye=(210, .10, 1.0))),
        ]),
}
# A look that keeps changing: from its own colours to the first of these, on to the second, and back, for ever. Each is a table laid over
# the look's own colours. seconds: the whole way round.
FLOW = {('scourge', 'aurora'): dict(seconds=15, parts=dict(veil=(268, 30, .24, 1, .02, 1)), stops=[
    ('blue', dict(veil=(215, 1.06, 1.04))), ('green', dict(veil=(146, 1.02, .90)))])}
CHAMPION = ('Champion', '#ffc83a')  # the last look: a gold statue of the fighter, earned by mastery


def hsv(c):
    mx, mn = c.max(-1), c.min(-1); d = mx - mn
    r, g, b = c[..., 0], c[..., 1], c[..., 2]
    with np.errstate(divide='ignore', invalid='ignore'):
        h = np.where(mx == r, ((g - b) / d) % 6, np.where(mx == g, (b - r) / d + 2, (r - g) / d + 4)) * 60
        s = np.where(mx > 0, d / mx, 0)
    return np.where(d > 0, h, 0), s, mx


def rgb(h, s, v):
    h = (h % 360) / 60; i = np.floor(h).astype(int) % 6; f = h - np.floor(h)
    p, q, t = v * (1 - s), v * (1 - s * f), v * (1 - s * (1 - f))
    return np.stack([np.choose(i, [v, q, p, p, t, v]), np.choose(i, [t, v, v, q, p, p]), np.choose(i, [p, p, t, v, v, q])], -1)


def ramp(x, a, b, soft):  # 1 inside a..b, easing off outside over soft
    return np.clip(1 - np.maximum(np.maximum(a - x, x - b), 0) / soft, 0, 1)


def repaint(c, parts, pal):
    h, s, v = hsv(c)
    out, total = np.zeros_like(c), np.zeros(c.shape[:-1])
    for name, (ph, wide, s0, s1, v0, v1) in parts.items():
        if name not in pal: continue
        dh = (h - ph + 180) % 360 - 180
        near = ramp(np.abs(dh), 0, wide, 8)
        if s0 == 0: near = np.maximum(near, np.clip(1.4 - s / .10, 0, 1))  # (a part that runs to grey: grey has no hue to judge by)
        w = near * ramp(s, s0, s1, .10) * ramp(v, v0, v1, .10)
        to, ks, kv, *tint = pal[name]
        # brighter by a curve that keeps the paint's own light and shade, and never runs past white
        nv = 1 - (1 - v) ** kv if kv > 1 else v * kv
        ns = np.clip(s * ks + (tint[0] if tint else 0), 0, 1)
        new = rgb((to if to is not None else ph) + (0 if tint else dh * .5), ns, np.clip(nv, 0, 1))
        out += w[..., None] * new; total += w
    k = np.maximum(total, 1)[..., None]
    return out / k + c * np.clip(1 - total, 0, 1)[..., None]


def gold(c):
    l = (c * [.35, .5, .15]).sum(-1)
    x = np.clip(l * 1.02 + .03, 0, 1)
    stops = np.array([0, .18, .42, .70, 1.0])
    cols = np.array([[.16, .07, .02], [.48, .25, .05], [.86, .56, .12], [1.0, .82, .32], [1.0, .97, .80]])
    return np.stack([np.interp(x, stops, cols[:, k]) for k in range(3)], -1)


def table(fn):
    g = np.linspace(0, 1, N)
    b, gg, r = np.meshgrid(g, g, g, indexing='ij')
    return fn(np.stack([r, gg, b], -1))  # [blue][green][red]


def apply(t, img):
    a = np.asarray(img.convert('RGBA')).astype(np.float32) / 255
    c = a[..., :3] * (N - 1); i = np.minimum(np.floor(c).astype(int), N - 2); f = c - i
    out = 0
    for k in range(8):
        d = [(k >> j) & 1 for j in range(3)]
        w = np.prod([f[..., j] if d[j] else 1 - f[..., j] for j in range(3)], axis=0)
        out = out + w[..., None] * t[i[..., 2] + d[2], i[..., 1] + d[1], i[..., 0] + d[0]]
    return Image.fromarray((np.dstack([np.clip(out, 0, 1), a[..., 3]]) * 255 + .5).astype(np.uint8), 'RGBA')


def looks(who):
    f = FIGHTERS[who]
    for name, swatch, pal in f['palettes']: yield name, swatch, table(lambda c: repaint(c, f['parts'], pal))
    yield CHAMPION[0], CHAMPION[1], table(gold)


def slug(name): return name.lower().replace(' ', '-')


def sheet(path, whom):
    w = 330; S = Image.new('RGB', (6 * w, len(whom) * w), (74, 86, 108))
    for y, (who, f) in enumerate((w_, FIGHTERS[w_]) for w_ in whom):
        art = Image.open(os.path.join(KIT, 'characters', f['kit'] + '-full.png')).convert('RGBA')
        art = art.crop(art.getbbox()); art.thumbnail((w - 10, w - 10))
        for x, im in enumerate([art] + [apply(t, art) for _, _, t in looks(who)]):
            S.paste(im, (x * w + (w - im.width) // 2, (y + 1) * w - im.height), im)
    S.save(path, quality=90)


def save(t, path):
    strip = np.concatenate(list(t), axis=1)  # N squares side by side: blue along the strip, red across, green down
    Image.fromarray((np.clip(strip, 0, 1) * 255 + .5).astype(np.uint8), 'RGB').save(path)


def write(whom):
    mp = os.path.join(ROOT, 'data', 'models.json')
    raw = open(mp, encoding='utf-8-sig', newline='').read(); nl = '\r\n' if '\r\n' in raw else '\n'
    d = json.loads(raw)
    out = os.path.join(ROOT, 'models', 'palettes'); os.makedirs(out, exist_ok=True)
    for who in whom:
        f = FIGHTERS[who]
        head = Image.open(os.path.join(KIT, 'pick', 'hex-%s.png' % f['kit'])).convert('RGBA')
        full = Image.open(os.path.join(KIT, 'portraits', f['kit'] + '.png')).convert('RGBA').resize((160, 160), Image.LANCZOS)
        full.save(os.path.join(KIT, 'icons', 'stock-%s-original.png' % f['kit']))
        skins = []
        for name, sw, t in looks(who):
            save(t, os.path.join(out, '%s-%s.png' % (who, slug(name))))
            apply(t, full).save(os.path.join(KIT, 'icons', 'stock-%s-%s.png' % (f['kit'], slug(name))))
            c = [round(int(sw[i:i + 2], 16) / 255, 3) for i in (1, 3, 5)]
            skins.append(dict(name=name, swatch=c, table='models/palettes/%s-%s.png' % (who, slug(name))))
            if f.get('painted') and name != CHAMPION[0]:
                cap = who.capitalize()
                skins[-1]['paint'] = {cap + '_Body': 'models/skins/%s-%s.jpg' % (who, slug(name)), cap + '_Extra_Body': 'models/skins/%s_extra-%s.jpg' % (who, slug(name))}
            flow = FLOW.get((who, slug(name)))
            if flow:
                for stop, pal in flow['stops']: save(table(lambda c: repaint(c, flow['parts'], pal)), os.path.join(out, '%s-%s-%s.png' % (who, slug(name), stop)))
                skins[-1]['flow'] = dict(seconds=flow['seconds'], tables=['models/palettes/%s-%s-%s.png' % (who, slug(name), stop) for stop, _ in flow['stops']])
        skins[-1]['gold'] = True
        if who == 'grudge':
            for k in skins: k['colors'] = {'glow_claw': k['swatch']}  # (her claws' glow)
        d['profiles'][who]['skins'] = skins; d['profiles'][who]['skinDefault'] = 'Original'
    open(mp, 'w', encoding='utf-8', newline='').write((json.dumps(d, indent=2, ensure_ascii=False) + '\n').replace('\n', nl))


if __name__ == '__main__':
    who = sys.argv[1:]
    if '--sheet' in who: sheet(who[who.index('--sheet') + 1], who[who.index('--sheet') + 2:] or list(FIGHTERS))
    else: write(who or list(FIGHTERS))
