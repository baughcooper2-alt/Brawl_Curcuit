"""His other looks: the same model in another skin and other clothes, painted texel by texel by his own painters (paint.py) in other colours.
A colour table alone (../palettes) can't part his skin from his sash, or draw rings on him; it still recolours his pictures.

    blender -b --python surface_map.py -- <work>                 # once: what lies under each texel
    blender -b --python skins.py -- <work> [look ...]            # -> models/skins/scourge-<look>.jpg and scourge_extra-<look>.jpg

A look: {painter: (paint.py's colours to swap, what to do to the result)}. A painter left out keeps the installed model's own paint.
AURORA is painted in its purple; its blue and green are tables in ../palettes, and the game fades between the three.
"""
import os
import sys

import numpy as np

HERE = os.path.dirname(os.path.abspath(__file__))
os.chdir(HERE)
sys.path[:0] = [HERE, os.path.join(HERE, '../kit')]
import bpy  # noqa: E402
import paint  # noqa: E402
from paint import C, fbm, mix, smooth  # noqa: E402
from sdf import _hash  # noqa: E402

MODELS = os.path.join(HERE, '../../../BrawlCircuit/Assets/StreamingAssets/models')
SKIN, CLOTH = ('face', 'arm', 'tentacle'), ('jacket', 'hat')


def three(name, base, hi, lo):
    return {name: C(*base), name + '_HI': C(*hi), name + '_LO': C(*lo)}


def flesh(base, hi, lo, inner, inner_lo, mask, temple):
    """His skin, its paler inner strips, the mask round his eyes and the band at his temple."""
    return {**three('CRIMSON', base, hi, lo), 'PINK': C(*inner), 'PINK_LO': C(*inner_lo), 'CUP': np.clip(C(*inner) * 1.12, 0, 1),
            **three('MASK', mask, [v * 1.5 for v in mask], [v * .5 for v in mask]), 'TEMPLE': C(*temple), 'TEMPLE_LO': C(*temple) * .55, 'CREAM': C(*temple) * 1.05}


def cups(rim, inside, deep):
    return {'CUP': C(*rim), 'CUP_IN': C(*inside), 'CUP_LO': C(*deep)}


def tones(*stops):
    """Repaint by lightness alone: (lightness, colour) from dark to light."""
    x, c = [s[0] for s in stops], np.array([np.array(s[1]) / 255 for s in stops])

    def run(c0, p, n):
        l = c0 @ np.array([.299, .587, .114])
        return np.stack([np.interp(l, x, c[:, k]) for k in range(3)], 1)
    return run


SILVER = tones((0, (14, 14, 22)), (.30, (84, 88, 108)), (.60, (170, 178, 198)), (.85, (232, 238, 248)), (1, (255, 255, 255)))
BLACKENED = tones((0, (8, 7, 10)), (.25, (44, 40, 48)), (.6, (112, 106, 118)), (1, (220, 214, 226)))


def iris(*to):
    """The gold of his eye becomes this; the slit and the lids stay."""
    t = tones((0, [v * .3 for v in to]), (.45, [v * .75 for v in to]), (.80, to), (1, [255 - (255 - v) * .35 for v in to]))

    def run(c, p, n):
        warm = smooth(.30, .55, c[:, 0] - c[:, 2])
        return mix(c, t(c, p, n), warm)
    return run


def cells(p, size, seed):
    """The nearest of points scattered through space: how far it is, and a number (0..1) of its own."""
    q = p / size
    g0, best, own = np.floor(q), np.full(len(q), 9.), np.zeros(len(q))
    for i in np.ndindex(3, 3, 3):
        g = g0 + np.array(i) - 1
        c = g + np.stack([_hash(g, seed + 11 + k) for k in range(3)], 1) * .7 + .15
        d = np.linalg.norm(c - q, axis=1)
        new = d < best
        best[new], own[new] = d[new], _hash(g, seed + 15)[new]
    return best, own


def rings(size):
    """A blue-ringed octopus's warning: bright rings, dark round their edges, some of them broken."""
    def run(c, p, n):
        d, own = cells(p, size, 5)
        d = d + .05 * (fbm(p * 90, 7, 2) - .5)
        r = .22 + .14 * own
        c = mix(c, C(58, 30, 18), smooth(.20, .11, np.abs(d - r)) * .85)
        c = mix(c, C(18, 96, 255), smooth(.105, .060, np.abs(d - r)))
        return mix(c, C(120, 214, 255), smooth(.040, .010, np.abs(d - r + .015)))
    return run


def curtains(c, p, n):
    """The northern lights over his skin: tall slow folds of paler light, and a few stars."""
    q = p * np.array([1, 1, .28])
    f = fbm(q * 26 + 3 * fbm(p * 7, 31, 2)[:, None], 32, 3)
    c = mix(c, C(206, 158, 255), smooth(.50, .68, f) * .80)
    c = mix(c, C(48, 12, 118), smooth(.46, .30, f) * .75)
    d, own = cells(p, .022, 41)
    return mix(c, C(244, 236, 255), smooth(.17, .08, d) * (own > .72))


def night(c, p, n):
    """Stars in his cloth, a few of them bright."""
    d, own = cells(p, .030, 51)
    c = mix(c, C(214, 220, 234), smooth(.095, .045, d) * (own > .35) * .9)
    return mix(c, C(255, 255, 255), smooth(.19, .09, d) * (own > .84))


def one_dye(*to):
    """The warm scraps on his pale cuffs take the cuffs' own colour."""
    return lambda c, p, n: mix(c, C(*to) * (.55 + .5 * c.max(1))[:, None], smooth(.0, .10, c[:, 0] - c[:, 2]))


def emblem(col):
    """The badge on his hat (it is much the palest thing there)."""
    return lambda c, p, n: mix(c, C(*col) * (.78 + .30 * (c @ np.array([.299, .587, .114])))[:, None], smooth(.45, .60, c[:, 0]))


def lining(*to):
    """The coat's inside, by its red."""
    t = tones((0, (10, 9, 14)), (.12, [v * .30 for v in to]), (.34, to), (1, to))
    return lambda c, p, n: mix(c, t(c, p, n), smooth(.10, .22, c[:, 0] - c[:, 2]) * smooth(.62, .50, c[:, 1]))


def both(*fs):
    def run(c, p, n):
        for f in fs:
            c = f(c, p, n)
        return c
    return run


# (his coat in its own purple-black has no red in it: only the lining does)
def coat(base, hi, lo, pale, shade, inside, also=None):
    k = {**three('NAVY', base, hi, lo), 'CREAM': C(*pale), 'CREAM_LO': C(*pale) * .72, 'LILAC': C(*shade)}
    return k, inside, also


def dressed(coat_, cloth, sash, gem=None):
    """Coat, cuffs and collar of one cloth; jacket and hat of another."""
    k, inside, also = coat_
    cuffs = {**k, 'VIOLET': k['NAVY'] * 1.12, 'VIOLET_HI': np.clip(k['NAVY_HI'] * 1.10, 0, 1), 'VIOLET_LO': k['NAVY_LO'] * 1.2}
    return {'coat': (k, also, inside), 'cuff': (cuffs, also), 'navy': (k, also), 'jacket': (cloth, also), 'hat': (cloth, also), 'sash': (three('WINE', *sash), None)}


def look_albino():
    white = flesh((238, 220, 218), (255, 246, 244), (196, 142, 152), (246, 176, 180), (214, 128, 142), (142, 66, 90), (250, 226, 222))
    black = three('PLUM', (48, 38, 46), (88, 72, 84), (24, 18, 24))
    return {**{k: (white, None) for k in SKIN}, 'sucker': (cups((255, 206, 204), (232, 140, 152), (196, 100, 120)), None), 'eye': (white, iris(255, 62, 92)), 'lid': (white, None),
            **dressed(coat((134, 16, 40), (184, 38, 62), (74, 8, 26), (250, 240, 236), (222, 196, 206), lining(96, 92, 108)), black, ((60, 54, 66), (104, 96, 112), (28, 24, 32))),
            'gold': (None, SILVER), 'fringe': (None, SILVER), 'feather': (None, tones((0, (40, 4, 12)), (.45, (120, 12, 34)), (.75, (196, 30, 56)), (1, (246, 92, 108)))),
            'leather': (None, BLACKENED), 'boot': (None, BLACKENED), 'sole': (None, BLACKENED), 'steel': (None, SILVER), 'iron': (None, SILVER)}


def look_blue_ring():
    ochre = flesh((224, 160, 52), (250, 208, 104), (150, 88, 28), (250, 222, 158), (198, 140, 72), (22, 34, 84), (250, 214, 130))
    black = three('PLUM', (38, 34, 42), (72, 66, 78), (18, 16, 22))
    return {'face': (ochre, rings(.066)), 'arm': (ochre, rings(.066)), 'tentacle': (ochre, rings(.075)), 'sucker': (cups((255, 232, 176), (62, 132, 244), (20, 62, 170)), None),
            'eye': (ochre, iris(126, 226, 255)), 'lid': (ochre, None),
            **dressed(coat((36, 32, 40), (70, 64, 76), (16, 14, 20), (56, 150, 255), (24, 84, 226), lining(20, 78, 206)), black, ((22, 82, 208), (70, 150, 250), (10, 36, 112))),
            'cuff': ({'VIOLET': C(40, 36, 46), 'VIOLET_HI': C(76, 70, 84), 'VIOLET_LO': C(18, 16, 24), 'CREAM': C(56, 150, 255), 'LILAC': C(24, 84, 226)}, one_dye(56, 150, 255)),
            'hat': (black, emblem((96, 184, 255))), 'feather': (None, tones((0, (8, 20, 60)), (.45, (16, 66, 176)), (.75, (44, 134, 246)), (1, (170, 226, 255)))), 'gem': (None, tones((0, (6, 16, 60)), (.3, (20, 90, 230)), (1, (190, 236, 255))))}


def look_admiral():
    orange = flesh((214, 96, 34), (248, 152, 78), (132, 46, 24), (250, 194, 140), (196, 108, 66), (64, 30, 46), (250, 198, 150))
    navy = three('PLUM', (30, 46, 108), (62, 84, 158), (14, 22, 58))
    return {**{k: (orange, None) for k in SKIN}, 'sucker': (cups((255, 220, 180), (226, 142, 92), (170, 82, 52)), None), 'lid': (orange, None),
            **dressed(coat((226, 224, 226), (252, 250, 246), (166, 168, 190), (34, 58, 142), (22, 36, 100), lining(38, 66, 160)), navy, ((36, 66, 168), (84, 122, 216), (16, 28, 86))),
            'hat': (navy, emblem((255, 250, 240))), 'pants': (three('BLACK', (208, 204, 206), (240, 238, 236), (150, 150, 168)), None), 'vest': (three('BLACK', (30, 46, 108), (62, 84, 158), (14, 22, 58)), None),
            'cream': ({'CREAM': C(250, 246, 240), 'CREAM_LO': C(190, 190, 204)}, None), 'feather': (None, tones((0, (60, 60, 84)), (.5, (178, 180, 200)), (.8, (246, 246, 250)), (1, (255, 255, 255)))),
            'leather': (None, BLACKENED), 'boot': (None, BLACKENED), 'sole': (None, BLACKENED), 'gem': (None, tones((0, (6, 16, 60)), (.3, (30, 80, 200)), (1, (180, 214, 255))))}


def look_aurora():
    purple = flesh((116, 44, 214), (168, 98, 255), (62, 18, 134), (206, 168, 255), (140, 90, 220), (28, 26, 34), (200, 164, 250))
    ink = three('PLUM', (30, 30, 36), (58, 58, 68), (14, 14, 18))
    veil = tones((0, (20, 6, 50)), (.45, (92, 36, 176)), (.75, (158, 92, 250)), (1, (226, 200, 255)))
    return {**{k: (purple, curtains) for k in SKIN}, 'sucker': (cups((226, 204, 255), (160, 106, 244), (104, 52, 190)), None), 'eye': (purple, iris(236, 246, 255)), 'lid': (purple, None),
            **dressed(coat((26, 26, 32), (52, 52, 62), (12, 12, 16), (164, 100, 255), (112, 48, 214), lining(108, 44, 200), night), ink, ((104, 40, 196), (160, 96, 252), (50, 14, 110))),
            'cuff': ({**ink, 'VIOLET': C(28, 28, 34), 'VIOLET_HI': C(56, 56, 66), 'VIOLET_LO': C(14, 14, 18), 'CREAM': C(164, 100, 255), 'LILAC': C(112, 48, 214)}, both(one_dye(164, 100, 255), night)),
            'hat': (ink, both(emblem((178, 122, 255)), night)), 'gold': (None, SILVER), 'fringe': (None, SILVER), 'feather': (None, veil), 'gem': (None, tones((0, (30, 8, 80)), (.3, (130, 60, 240)), (1, (232, 212, 255)))),
            'cream': ({'CREAM': C(206, 208, 220), 'CREAM_LO': C(130, 132, 148)}, None), 'vest': (three('BLACK', (30, 30, 36), (56, 56, 66), (14, 14, 18)), None), 'pants': (three('BLACK', (30, 30, 36), (56, 56, 66), (14, 14, 18)), None),
            'leather': (None, BLACKENED), 'boot': (None, BLACKENED), 'sole': (None, BLACKENED), 'steel': (None, SILVER), 'iron': (None, SILVER), 'rope': (None, tones((0, (16, 16, 22)), (.4, (92, 94, 110)), (.8, (190, 194, 210)), (1, (236, 240, 250))))}


LOOKS = {'albino': look_albino, 'blue-ring': look_blue_ring, 'admiral': look_admiral, 'aurora': look_aurora}


def installed(name, size):
    """The texture in the game's own model, rows from the bottom up."""
    import json
    import struct
    b = open(os.path.join(MODELS, 'scourge.glb'), 'rb').read()
    n = struct.unpack('<I', b[12:16])[0]
    g = json.loads(b[20:20 + n])
    v = g['bufferViews'][next(i for i in g['images'] if i['name'] == name)['bufferView']]
    at = 28 + n + v.get('byteOffset', 0)
    f = os.path.join(bpy.app.tempdir, name + '.png')
    open(f, 'wb').write(b[at:at + v['byteLength']])
    im = bpy.data.images.load(f)
    a = np.empty(size * size * 4, np.float32)
    im.pixels.foreach_get(a)
    return a.reshape(size, size, 4)[..., :3]


def painted(m, look):
    size, val = int(m['size']), m['val'].astype(float)
    col = m['old'][m['py'], m['px']].astype(float)
    kinds = [str(k) for k in m['kinds']]
    for kind, (swap, *then) in look.items():
        if kind not in kinds:
            continue
        j = np.nonzero(m['tag'] == kinds.index(kind))[0]
        p, n = val[j, :3], val[j, 3:6]
        n = n / np.maximum(1e-9, np.linalg.norm(n, axis=1, keepdims=True))
        if swap is None:
            c = then[0](col[j], p, n)                                       # (over the installed paint, its shade already in it)
        else:
            was = {k: getattr(paint, k) for k in swap}
            inside = then[1](paint.PAINT[kind](p, n)[0], p, n) if len(then) > 1 and then[1] else None       # the lining, in its own colours before the cloth's change
            red = paint.PAINT[kind](p, n)[0] if inside is not None else None
            for k, v in swap.items():
                setattr(paint, k, np.asarray(v, float))
            c = paint.PAINT[kind](p, n, *((m['near'][j].astype(float),) if kind in paint.EDGED else ()))[0]
            for k, v in was.items():
                setattr(paint, k, v)
            if then and then[0]:
                c = then[0](c, p, n)
            if inside is not None:
                az = np.stack([p[:, 0], p[:, 1] - .004], 1)
                c = np.where((((n[:, :2] * az).sum(1)) < 0)[:, None], inside, c)
            a = val[j, 6]                                                   # the shade finish.py lays over it
            shade = .50 + .50 * smooth(.25, .95, a)
            shade = shade + (1 - shade) * paint.BRIGHT.get(kind, 0)
            c = c * np.stack([shade ** .88, shade, shade ** 1.02], 1) * (1 + .05 * n[:, 2:])
        col[j] = np.clip(c, 0, 1)
    img, mask = np.zeros((size, size, 3), np.float32), np.zeros((size, size), bool)
    img[m['py'], m['px']], mask[m['py'], m['px']] = col, True
    from finish import spread
    return spread(img, mask)


def main():
    work, *names = sys.argv[sys.argv.index('--') + 1:]
    os.makedirs(os.path.join(MODELS, 'skins'), exist_ok=True)
    for part in ('scourge', 'scourge_extra'):
        m = dict(np.load(os.path.join(work, part + '.npz')))
        size = int(m['size'])
        m['old'] = installed(part + '_basecolor', size)
        for name in names or LOOKS:
            a = painted(m, LOOKS[name]())
            im = bpy.data.images.new(name, size, size, alpha=False)
            im.pixels.foreach_set(np.concatenate([a, np.ones((size, size, 1))], 2).astype(np.float32).ravel())
            sc = bpy.context.scene.render.image_settings
            sc.file_format, sc.quality = 'JPEG', 94
            im.filepath_raw = os.path.join(MODELS, 'skins', f'{part}-{name}.jpg')
            im.file_format = 'JPEG'
            im.save(quality=94)
            print(part, name, os.path.getsize(im.filepath_raw) // 1024, 'KB', flush=True)


if __name__ == '__main__':
    main()
