"""The crowds of the six places: the arena's fans, sitting down (legs over the edge) and dressed for where they live.
blender -b --python crowd.py -- <backdrops/crowd folder> <place,place|all> [sheets]     writes <place>-a..c.png (4 x 4 frames, 8 people a frame)"""
import os
import sys

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, os.path.join(HERE, '../arena'))
import fans  # noqa: E402
from fans import FRAMES, ball, bpy, limb, place, solid  # noqa: E402
from mathutils import Euler, Vector  # noqa: E402
from stagekit import A, Field, K, Shape, fbm, np, norm, prism, rod, smooth, disc  # noqa: E402

SEAT = .46                                                                  # how far up the picture (in its own units) the seat is
TALL = 2.15                                                                 # the picture's height: 160 pixels
W, H = 64, 160


def brim(r, z, t=.014, droop=0.0, ry=None):
    """A hat's round brim, its edge hanging down by droop."""
    ry = r if ry is None else ry

    def fn(p):
        q = np.hypot(p[:, 0] / r, (p[:, 1] - .02) / ry)
        d = np.maximum((q - 1) * min(r, ry), np.abs(p[:, 2] - z + droop * q ** 2) - t)
        return d.astype(np.float32)
    return Shape(fn, A(-r, .02 - ry, z - droop - .03), A(r, .02 + ry, z + .03))


def cone_hat(r, z0, z1):
    def fn(p):
        q = np.hypot(p[:, 0], p[:, 1] - .02)
        t = np.clip((p[:, 2] - z0) / (z1 - z0), 0, 1)
        return (np.maximum(q - r * (1 - t) - .008, np.maximum(z0 - p[:, 2], p[:, 2] - z1 - .01)) * .7).astype(np.float32)
    return Shape(fn, A(-r, .02 - r, z0), A(r, .02 + r, z1 + .02))


def crown(G, k=.01):
    """A hat's body: the skull, a little bigger, from the brow up."""
    G.add(ball((0, .02, .085), (.180, .190, .165)), .01)
    G.keep(lambda p: (.075 - p[:, 2]).astype(np.float32), k)


def hat(kind, i, c1, c2, hair):
    """The thing on somebody's head: (field, colour)."""
    G = Field((-.46, -.46, -.34), (.46, .46, .56), .0165)
    x = lambda p: p[:, 0]
    col = lambda p, n: np.broadcast_to(c1, p.shape)
    if kind == 'straw':                                                     # wide straw hat, a band round it
        crown(G)
        G.add(brim(.33, .085, .016, .05), .01)
        col = lambda p, n: np.where(((np.hypot(p[:, 0], p[:, 1]) < .215) & (p[:, 2] < .135) & (p[:, 2] > .09))[:, None], c2, K(224, 186, 112) * (.86 + .16 * np.sin(np.hypot(p[:, 0], p[:, 1]) * 190))[:, None])
    elif kind == 'safari':
        crown(G)
        G.add(brim(.27, .08, .016, .06, .30), .01)
        col = lambda p, n: np.where((np.abs(p[:, 2] - .115) < .024)[:, None] & (np.hypot(p[:, 0], p[:, 1]) < .22)[:, None], K(96, 66, 44), K(206, 190, 150))
    elif kind == 'leaf':                                                    # a ring of big leaves
        G.add(ball((0, .025, .070), (.168, .180, .172)))
        G.keep(lambda p: (.05 - p[:, 2] + .4 * np.maximum(0, -p[:, 1] - .06)).astype(np.float32), .012)
        for a in np.linspace(0, 2 * np.pi, 10)[:-1]:
            d = A(np.sin(a), -np.cos(a), 0)
            G.add(rod(d * .165 + A(0, .02, .10), d * .235 + A(0, .02, .27 + .03 * np.sin(5 * a)), .040, .010), .006)
        col = lambda p, n: np.where((np.hypot(p[:, 0], p[:, 1] - .02) + .25 * np.maximum(0, .2 - p[:, 2]) > .185)[:, None] | (p[:, 2] > .235)[:, None], c1, hair)
    elif kind == 'band':                                                    # a headband with a feather
        G.add(ball((0, .025, .070), (.172, .184, .176)))
        G.keep(lambda p: (.03 - p[:, 2] + .5 * np.maximum(0, -p[:, 1] - .02)).astype(np.float32), .012)
        G.add(rod((.12, .10, .14), (.19, .13, .42), .036, .008), .004)
        col = lambda p, n: np.where((np.abs(p[:, 2] - .115) < .028)[:, None], c2, np.where((p[:, 2] > .255)[:, None] | (p[:, 0] > .165)[:, None], c1, hair))
    elif kind == 'hood':                                                    # a hood up, open at the face; fur or trim round it
        G.add(ball((0, .035, .035), (.215, .200, .235)))
        G.cut(ball((0, -.17, .005), (.150, .135, .165)), .012)
        for a in np.linspace(0, 2 * np.pi, 19)[:-1]:
            G.add(ball((.158 * np.sin(a), -.085, .01 + .178 * np.cos(a)), .036), .02)
        col = lambda p, n: np.where((p[:, 1] < -.052)[:, None], c2, c1)
    elif kind == 'phones':                                                  # headphones over spiky hair
        G.add(ball((0, .025, .070), (.168, .180, .172)))
        G.keep(lambda p: (.085 - p[:, 2] - .42 * np.maximum(0, p[:, 1] + .06)).astype(np.float32), .012)
        for a in np.linspace(-.9, .9, 5):
            G.add(rod(A(np.sin(a) * .1, .0, .19), A(np.sin(a) * .24, -.03, .20 + .17 * np.cos(a)), .05, .008), .02)
        for m in (-1, 1):
            G.add(ball((m * .185, .02, .0), (.040, .062, .072)), .004)
        G.add(Shape(lambda p: (np.maximum(np.abs(np.hypot(p[:, 0], p[:, 2] - .02) - .205) - .016, np.abs(p[:, 1] - .02) - .022)).astype(np.float32), A(-.23, -.01, 0), A(.23, .05, .25)))
        G.keep(lambda p: (-.09 - p[:, 2]).astype(np.float32))
        col = lambda p, n: np.where(((np.abs(p[:, 0]) > .163) & (p[:, 2] < .08) | (np.abs(np.hypot(p[:, 0], p[:, 2] - .02) - .205) < .021) & (np.abs(p[:, 1] - .02) < .026))[:, None], c2, c1)
    elif kind == 'visor':                                                   # short hair and a light-up visor
        G.add(ball((0, .025, .070), (.170, .182, .172)))
        G.keep(lambda p: (.085 - p[:, 2] - .42 * np.maximum(0, p[:, 1] + .06)).astype(np.float32), .012)
        G.add(Shape(lambda p: (np.maximum(np.abs(np.hypot(p[:, 0], p[:, 1] - .01) - .178) - .014, np.maximum(np.abs(p[:, 2] - .03) - .040, p[:, 1] + .02))).astype(np.float32), A(-.2, -.2, -.03), A(.2, 0, .08)))
        col = lambda p, n: np.where(((p[:, 1] < -.015) & (p[:, 2] < .072))[:, None], c2 * 1.25, hair)
    elif kind == 'cowboy':
        crown(G)
        G.add(rod((-.055, .02, .24), (.055, .02, .24), .11, .11), .04)
        G.cut(rod((0, -.18, .375), (0, .22, .375), .055), .03)
        G.add(Shape(lambda p: (np.maximum((np.hypot(p[:, 0] / .36, (p[:, 1] - .01) / .27) - 1) * .27, np.abs(p[:, 2] - .085 - .9 * p[:, 0] ** 2) - .015)).astype(np.float32), A(-.36, -.27, .06), A(.36, .29, .23)), .008)
        col = lambda p, n: np.where(((p[:, 2] > .105) & (p[:, 2] < .145) & (np.hypot(p[:, 0], p[:, 1]) < .215))[:, None], c2 * .8, c1)
    elif kind in ('goggles', 'cap'):                                        # a cap; goggles pushed up on it
        crown(G)
        G.add(prism([(-.11, -.33), (.11, -.33), (.13, -.13), (-.13, -.13)], .080, .100, .012), .02)
        if kind == 'goggles':
            for m in (-1, 1):
                G.add(ball((m * .068, -.150, .165), (.062, .045, .050)), .006)
        col = lambda p, n: np.where(((p[:, 1] < -.135) & (p[:, 2] > .115))[:, None] & (kind == 'goggles'), K(120, 200, 216), np.where((np.abs(p[:, 0]) < .05)[:, None], c2, c1))
    elif kind == 'reed':                                                    # a pointed reed hat
        G.add(cone_hat(.34, .07, .33))
        col = lambda p, n: K(214, 178, 108) * (.80 + .20 * np.sin(np.arctan2(p[:, 0], p[:, 1] - .02) * 26) * .5 + .14 * np.sin(p[:, 2] * 90))[:, None]
    elif kind in ('bun', 'buns'):
        G.add(ball((0, .025, .070), (.172, .184, .176)))
        G.keep(lambda p: (.085 - p[:, 2] - .42 * np.maximum(0, p[:, 1] + .06)).astype(np.float32), .012)
        for m in ((0,) if kind == 'bun' else (-1, 1)):
            G.add(ball((m * .13, .06, .275 if m == 0 else .24), .080), .015)
            G.add(rod((m * .13 - .13, .05, .30 if m == 0 else .26), (m * .13 + .13, .05, .33 if m == 0 else .28), .011), 0)
        col = lambda p, n: np.where(((p[:, 2] > .22) & (np.hypot(np.minimum(np.abs(p[:, 0] - .13), np.minimum(np.abs(p[:, 0] + .13), np.abs(p[:, 0]))), 0 * p[:, 0]) > .078))[:, None], c2, hair)
    elif kind == 'pom':                                                     # a knitted hat with ear flaps and a bobble
        crown(G)
        for m in (-1, 1):
            G.add(ball((m * .165, .02, .0), (.034, .080, .095)), .02)
        G.add(ball((0, .02, .290), .066), .006)
        col = lambda p, n: np.where((p[:, 2] > .235)[:, None], K(238, 236, 228), np.where((np.abs(np.mod(p[:, 2] / .075 + .18 * np.abs(np.mod(np.arctan2(p[:, 0], p[:, 1]) * 5, 2) - 1), 1) - .5) < .22)[:, None], c2, c1))
    elif kind == 'souwester':                                               # a yellow rain hat, long at the back
        crown(G)
        G.add(brim(.25, .085, .017, .08, .31), .01)
        col = lambda p, n: K(240, 188, 48) * (.90 + .12 * n[:, 2:3])
    elif kind == 'sailor':
        crown(G)
        G.keep(lambda p: (p[:, 2] - .19).astype(np.float32), .02)
        G.add(Shape(lambda p: (np.maximum(np.abs(np.hypot(p[:, 0], p[:, 1] - .02) - .19) - .020, np.abs(p[:, 2] - .125) - .055)).astype(np.float32), A(-.22, -.2, .06), A(.22, .24, .19)), .01)
        col = lambda p, n: np.where((np.abs(p[:, 2] - .10) < .014)[:, None], K(42, 66, 120), K(240, 238, 232))
    else:                                                                   # 'beanie'
        crown(G)
        col = lambda p, n: np.where((p[:, 2] < .125)[:, None], c1 * .75, c1 * (.92 + .10 * np.sin(np.arctan2(p[:, 0], p[:, 1]) * 30))[:, None])
    return G, col


def thing(kind, c1, c2):
    """What somebody holds up in the right hand: (field, colour)."""
    P = Field((-.30, -.14, -.22), (.30, .14, .62), .016)
    col = lambda p, n: np.broadcast_to(c1, p.shape)
    if kind == 'leaf':                                                      # a big leaf, waved
        P.add(rod((0, 0, -.12), (0, 0, .16), .014))
        P.add(ball((0, 0, .34), (.150, .022, .225)), .01)
        P.cut(rod((0, -.03, .10), (0, -.03, .56), .012), .006)
        col = lambda p, n: np.where((p[:, 2] > .1)[:, None], K(88, 160, 58) * (1 + .18 * np.sin(p[:, 2] * 60 + np.abs(p[:, 0]) * 40))[:, None], K(120, 100, 52))
    elif kind == 'stick':                                                   # a glow stick
        P.add(rod((0, 0, -.06), (0, 0, .36), .030))
        col = lambda p, n: np.where((p[:, 2] > .03)[:, None], c1 * 1.5 + .25, K(40, 40, 52))
    elif kind == 'lantern':                                                 # a paper lantern on a stick
        P.add(rod((0, 0, -.10), (0, 0, .24), .013))
        P.add(ball((0, 0, .38), (.128, .100, .140)))
        for z in (.25, .51):
            P.add(disc((0, 0, z), .055, .018, .005))
        col = lambda p, n: np.where((np.abs(p[:, 2] - .38) < .118)[:, None] & (p[:, 2] > .2)[:, None], c1 * (1.35 + .15 * np.cos(p[:, 2] * 120))[:, None] + .12, K(70, 40, 34))
    elif kind == 'fan':                                                     # a folding fan
        P.add(Shape(lambda p: (np.maximum(np.maximum(np.hypot(p[:, 0], p[:, 2]) - .30, .06 - np.hypot(p[:, 0], p[:, 2])), np.maximum(np.abs(p[:, 1]) - .014, np.abs(np.arctan2(p[:, 0], p[:, 2])) * .2 - .19))).astype(np.float32), A(-.3, -.02, 0), A(.3, .02, .3)))
        col = lambda p, n: np.where((np.hypot(p[:, 0], p[:, 2]) > .23)[:, None], c2, c1 * (.85 + .2 * np.sin(np.arctan2(p[:, 0], p[:, 2]) * 34))[:, None])
    elif kind == 'mug':                                                     # a hot drink
        P.add(disc((0, 0, .10), .082, .092, .012))
        P.cut(disc((0, 0, .19), .062, .05, .008), .004)
        P.add(rod((.08, 0, .15), (.14, 0, .11), .018), .01)
        P.add(rod((.14, 0, .11), (.08, 0, .05), .018), .01)
        col = lambda p, n: np.where((np.abs(p[:, 2] - .10) < .03)[:, None], c2, c1)
    elif kind == 'fish':                                                    # the catch of the day
        P.add(ball((0, 0, .22), (.085, .050, .215)))
        P.add(prism([(-.12, .42), (.12, .42), (.03, .52), (-.03, .52)][::-1], -.016, .016, .008, axes=(0, 2, 1)), .03) if False else P.add(rod((0, 0, .40), (-.10, 0, .54), .034, .020), .02)
        P.add(rod((0, 0, .40), (.10, 0, .54), .034, .020), .02)
        P.add(rod((.05, 0, .24), (.13, 0, .30), .024, .008), .02)
        col = lambda p, n: np.where((p[:, 0] > .0)[:, None], K(96, 140, 172), K(210, 220, 222)) * (.92 + .1 * np.sin(p[:, 2] * 90))[:, None] * np.where(np.hypot(p[:, 0], p[:, 2] - .07) < .018, .2, 1)[:, None]
    elif kind == 'check':                                                   # a small chequered board
        P.add(rod((0, 0, -.12), (0, 0, .50), .013))
        P.add(prism([(0, .24), (.27, .24), (.27, .50), (0, .50)], -.012, .012, .006, axes=(0, 2, 1)))
        col = lambda p, n: np.where((p[:, 0] < .014)[:, None], K(150, 110, 70), np.where(((np.floor(p[:, 0] / .068) + np.floor(p[:, 2] / .066)) % 2 == 0)[:, None], K(236, 232, 224), K(34, 32, 38)))
    else:                                                                   # a foam hand
        P.add(ball((0, 0, .08), (.135, .06, .15)))
        P.add(rod((-.035, 0, .12), (-.035, 0, .40), .052, .046), .02)
        P.add(rod((.08, 0, .08), (.135, 0, .16), .040), .02)
    return P, col


# hats, clothes, trousers, what they do, what they hold
PEOPLE = {
    'canopy': dict(hats=['straw', 'safari', 'leaf', 'band', 'straw', 'bun', 'leaf', 'safari'], things=['leaf', 'leaf', 'hand'],
                   cloth=[K(214, 92, 48), K(238, 178, 58), K(52, 138, 120), K(198, 62, 74), K(232, 222, 196), K(70, 118, 178), K(150, 182, 74), K(206, 124, 168)],
                   legs=[K(142, 118, 80), K(96, 104, 66), K(110, 78, 58), K(74, 84, 98)], light='sun'),
    'nightshift': dict(hats=['phones', 'visor', 'hood', 'beanie', 'phones', 'cap', 'visor', 'hood'], things=['stick', 'stick', 'stick', 'hand'],
                       cloth=[K(236, 62, 148), K(48, 206, 222), K(120, 74, 214), K(248, 196, 66), K(58, 62, 96), K(226, 228, 240), K(86, 226, 150), K(238, 104, 72)],
                       legs=[K(44, 46, 74), K(66, 52, 98), K(38, 58, 86), K(92, 92, 118)], light='neon'),
    'redrock': dict(hats=['cowboy', 'goggles', 'cap', 'cowboy', 'band', 'goggles', 'cowboy', 'cap'], things=['check', 'check', 'hand'],
                    cloth=[K(202, 74, 44), K(240, 230, 208), K(62, 116, 150), K(232, 164, 60), K(122, 52, 46), K(84, 98, 108), K(222, 120, 60), K(66, 138, 128)],
                    legs=[K(66, 86, 124), K(118, 86, 60), K(82, 74, 72), K(150, 126, 90)], light='sunset'),
    'moonreed': dict(hats=['reed', 'bun', 'buns', 'reed', 'bun', 'reed', 'band', 'buns'], things=['lantern', 'fan', 'lantern'],
                     cloth=[K(176, 52, 62), K(58, 98, 148), K(230, 216, 190), K(104, 146, 116), K(214, 142, 62), K(128, 84, 150), K(222, 130, 150), K(48, 74, 104)],
                     legs=[K(72, 66, 88), K(104, 82, 66), K(56, 76, 92), K(140, 122, 104)], light='moon'),
    'aurora': dict(hats=['hood', 'pom', 'hood', 'pom', 'beanie', 'hood', 'pom', 'hood'], things=['mug', 'hand', 'mug'],
                   cloth=[K(226, 84, 52), K(48, 122, 192), K(244, 184, 60), K(62, 160, 160), K(188, 62, 98), K(232, 236, 240), K(110, 88, 180), K(84, 152, 88)],
                   legs=[K(58, 66, 96), K(84, 80, 98), K(48, 82, 108), K(96, 70, 74)], light='ice'),
    'tidebreak': dict(hats=['souwester', 'sailor', 'beanie', 'souwester', 'cap', 'beanie', 'sailor', 'souwester'], things=['fish', 'hand', 'fish'],
                      cloth=[K(240, 186, 50), K(46, 78, 132), K(214, 70, 56), K(236, 232, 220), K(58, 142, 146), K(240, 186, 50), K(108, 118, 130), K(224, 124, 60)],
                      legs=[K(52, 64, 92), K(92, 82, 74), K(232, 182, 56), K(62, 90, 100)], light='dusk'),
}
LIGHTS = {                                                                  # key, back light, side light; sky
    'sun': ((((-.5, -.7, 1.2), 2.9, (1, .95, .80)), ((.7, .55, .9), 1.7, (.75, 1, .70)), ((-.9, .6, .5), 1.2, (1, .86, .50))), (.52, .62, .52, 1), .85),
    'neon': ((((-.5, -.8, 1.0), 1.7, (.80, .80, 1)), ((.8, .35, .6), 3.0, (1, .30, .72)), ((-.9, .35, .5), 2.8, (.25, .85, 1))), (.32, .30, .62, 1), .95),
    'sunset': ((((-.6, -.7, .8), 2.8, (1, .82, .62)), ((.8, .5, .6), 2.6, (1, .52, .34)), ((-.9, .6, .5), 1.4, (.85, .55, .85))), (.58, .44, .52, 1), .85),
    'moon': ((((-.5, -.8, 1.1), 1.8, (.80, .88, 1)), ((.7, .45, .8), 2.0, (.50, .70, 1)), ((-.2, -.9, -.3), 1.5, (1, .62, .28))), (.34, .42, .60, 1), .95),
    'ice': ((((-.5, -.8, 1.1), 2.2, (.92, .96, 1)), ((.7, .5, .9), 2.4, (.36, 1, .82)), ((-.9, .5, .5), 1.8, (.66, .50, 1))), (.42, .54, .74, 1), .95),
    'dusk': ((((-.5, -.8, 1.0), 2.3, (1, .86, .70)), ((.8, .5, .6), 2.4, (1, .58, .36)), ((-.9, .5, .6), 1.6, (.40, .78, .92))), (.46, .52, .60, 1), .85),
}


def cast_of(name):
    P = PEOPLE[name]
    fans.CLOTH[:] = P['cloth'] + [P['cloth'][0] * .8]
    acts = ['cheer', 'finger', 'clap', 'wave', 'finger', 'fist', 'scarf', 'bounce', 'finger', 'cheer', 'clap', 'finger', 'wave', 'flag', 'cheer', 'clap', 'finger', 'fist', 'cheer', 'wave', 'finger', 'scarf', 'bounce', 'clap']

    class Person(fans.Fan):
        count = 0

        def __init__(self, i, x, rng):
            k = Person.count
            Person.count += 1
            fans.ACT[:] = [acts[k % len(acts)]] * 8
            super().__init__(i, x, rng)
            hair = fans.HAIR[rng.integers(len(fans.HAIR))]
            c1, c2 = P['cloth'][(k * 3 + 1) % 8], P['cloth'][(k * 5 + 4) % 8]
            if name == 'nightshift':
                hair = [K(236, 70, 160), K(60, 200, 230), K(40, 34, 48), K(240, 236, 250), K(130, 90, 230)][k % 5]
            kind = P['hats'][(k + k // 8) % len(P['hats'])]
            if kind == 'phones':
                c1 = hair
            if kind == 'hood':
                c1, c2 = self.cl, K(236, 226, 208) if name == 'aurora' else self.cl2
            if kind == 'cowboy':
                c1 = [K(188, 142, 92), K(92, 62, 48), K(226, 206, 170), K(150, 74, 48)][k % 4]
            if kind == 'leaf':
                c1 = K(96, 162, 62)
            g, col = hat(kind, i, c1, c2, hair)
            bpy.data.objects.remove(self.hair)
            self.hair = solid('hair', g, col, 2600)
            leg = P['legs'][k % 4]
            self.legs = [(limb('th', .098, .084, leg), limb('sh', .080, .066, leg if name not in ('canopy',) or k % 2 else self.skin_), solid('shoe', Field((-.12, -.22, -.1), (.12, .12, .12), .014).add(ball((0, -.05, -.01), (.070, .115, .058))).add(ball((0, .0, .03), .066), .03), K(74, 50, 42) if k % 3 else K(226, 222, 212), 500)) for _ in (0, 1)]
            self.kick = rng.uniform(0, 6.28)
            if self.act == 'finger':
                g, col = thing(P['things'][k % len(P['things'])], c1 if kind != 'leaf' else P['cloth'][1], c2)
                bpy.data.objects.remove(self.prop)
                self.prop = solid('prop', g, col, 1100)

        def pose(self, fr):
            super().pose(fr)
            t = 2 * np.pi * fr / FRAMES + self.kick
            z = self.body.location.z
            for m, (th, sh, shoe) in ((-1, self.legs[0]), (1, self.legs[1])):
                hip = A(self.x + m * .105 * self.w, -.02, .055 + z * .5)
                knee = A(self.x + m * .150 * self.w, -.36, .050)
                sw = .10 * np.sin(t + (np.pi if m > 0 else 0))
                foot = knee + A(m * .010, -.02 + sw, -.335 + .03 * np.abs(sw) * 4)
                place(th, hip, knee)
                place(sh, knee, foot)
                shoe.location = Vector(foot + A(m * .01, -.03, -.05))
                shoe.rotation_euler = Euler((sw * 1.2, 0, m * .12))
    return Person


if __name__ == '__main__':
    out, names, *rest = sys.argv[sys.argv.index('--') + 1:]
    for n in PEOPLE if names == 'all' else names.split(','):
        for o in list(bpy.data.objects):
            bpy.data.objects.remove(o)
        suns, sky, amb = LIGHTS[PEOPLE[n]['light']]
        fans.render(out, n, rest[0] if rest else 'abc', cast_of(n), 200, W, H, TALL / 2 - SEAT, np.radians(9), .92, sky, amb, suns)
