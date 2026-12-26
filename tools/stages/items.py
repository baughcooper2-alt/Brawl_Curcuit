"""The things that drop in to pick up (Sim/Engine/StageItems.cs, drawn by Runtime/View/EffectsView.Items.cs): one node each, its foot at
the origin, its face to the front (-y), in game units and the stages' own painted style.
    blender -b --python items.py -- <out.glb>        (Blender 5.2, under a minute; goes to StreamingAssets/models/stages/items.glb)"""
import os
import sys

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, os.path.join(HERE, 'places'))
import bpy  # noqa: E402

bpy.ops.wm.read_factory_settings(use_empty=True)
import kit  # noqa: E402
from kit import *  # noqa: E402,F403

U = 1 / __import__('stagekit').S
K, METAL, WOOD, CLOTH, STONE = kit.K, kit.METAL, kit.WOOD, kit.CLOTH, kit.STONE
NAVY, CREAM, GOLD, TEAL, RED, STEEL, INK = K(46, 74, 160), K(244, 234, 212), K(255, 184, 44), K(40, 186, 204), K(226, 58, 48), K(140, 150, 170), K(24, 28, 52)
turn = lambda ax, a: {'x': np.array([[1, 0, 0], [0, np.cos(a), -np.sin(a)], [0, np.sin(a), np.cos(a)]]),
                      'y': np.array([[np.cos(a), 0, np.sin(a)], [0, 1, 0], [-np.sin(a), 0, np.cos(a)]]), 'z': rotz(a)}[ax]
FRONT = turn('x', np.pi / 2)                                                # an outline drawn in x, z: stood up facing the front
BOLT = [(.12, 1.0), (-.62, -.12), (-.10, -.12), (-.30, -1.0), (.62, .22), (.08, .22), (.46, 1.0)]


def scaled(k, node, seed=0):
    p = k.part(node, seed)
    p['v'] = np.asarray(p['v']) * U
    f = p['paint']
    p['paint'] = lambda q, n, a: f(q / U * .035, n, a)
    return p


def bolt(k, x, z, y, s, col, deep=.5, kind=METAL):
    """A lightning bolt standing on a face that looks to the front."""
    P = [(x + a * s, z + b * s) for a, b in BOLT]
    k.at((0, y, 0), 0, FRONT)
    k.slab(P, -deep / 2, deep / 2, col, kind, .12)
    k.at()


def snack():
    k = Kit(3)
    bun, dark = K(226, 150, 66), K(120, 62, 34)
    k.tube((0, 0, 0), (0, 0, 2.0), 4.6, bun, CLOTH, 28, r2=5.2, bev=.5)
    for i in range(9):                                                      # lettuce, its edge up and down
        a = i * 2 * np.pi / 9
        k.box((np.cos(a) * 4.1, np.sin(a) * 4.1, 2.5 + .25 * (i % 2)), (1.7, 1.9, .32), K(112, 190, 62), CLOTH, 0, .2, R=rotz(a) @ turn('y', .22 * (-1) ** i), vary=.18)
    k.tube((0, 0, 2.6), (0, 0, 4.4), 5.0, dark, STONE, 28, bev=.6)
    k.box((0, 0, 4.6), (4.5, 4.5, .28), K(255, 196, 48), CLOTH, 0, .15, R=rotz(.78))
    k.tube((0, 0, 4.8), (0, 0, 5.5), 4.7, K(220, 62, 44), CLOTH, 24, bev=.3)
    for z0, z1, r0, r1 in ((5.5, 6.6, 5.2, 5.1), (6.6, 7.9, 5.1, 4.3), (7.9, 8.9, 4.3, 2.8), (8.9, 9.4, 2.8, .8)):
        k.tube((0, 0, z0), (0, 0, z1), r0, bun, CLOTH, 28, r2=r1, bev=.02, vary=0)
    for i in range(22):                                                     # sesame
        a, u = i * 2.4, .25 + .6 * ((i * .618) % 1)
        r = 5.0 * np.sin(u * 1.45)
        z = 6.0 + 3.35 * np.cos(u * 1.45) ** .9
        k.box((np.cos(a) * r, np.sin(a) * r, z), (.42, .24, .16), CREAM, CLOTH, 0, .1, R=rotz(a + 1))
    return scaled(k, 'Snack', 1)


def cell():
    k = Kit(5)
    for z in (0, 9.4):
        k.tube((0, 0, z), (0, 0, z + 2.0), 4.0, NAVY, METAL, 24, bev=.4)
        k.tube((0, 0, z + .7), (0, 0, z + 1.3), 4.25, GOLD, METAL, 24, bev=.1)
    k.tube((0, 0, 11.4), (0, 0, 12.5), 1.7, STEEL, METAL, 18, bev=.2)
    for i in range(4):
        a = np.pi / 4 + i * np.pi / 2
        k.box((np.cos(a) * 3.5, np.sin(a) * 3.5, 5.7), (.5, .5, 3.9), NAVY, METAL, 2, .15, R=rotz(a))
    bolt(k, 0, 5.7, -3.5, 3.0, GOLD, .8)
    return scaled(k, 'Cell', 2)


def boots():
    k = Kit(7)
    for i, (x, y) in enumerate(((-1.6, 2.1), (1.4, -2.1))):
        k.box((x + .6, y, .7), (4.7, 1.9, .7), CREAM, CLOTH, 0, .3)
        k.box((x + 2.9, y, 2.3), (2.5, 1.75, 1.35), RED, CLOTH, 0, .9)
        k.box((x - 1.7, y, 4.6), (2.1, 1.7, 3.6), RED, CLOTH, 2, .7)
        k.box((x - 1.7, y, 8.2), (2.4, 2.0, .7), GOLD, CLOTH, 0, .4)
        for j in range(3):
            k.box((x + .55 + .25 * (2 - j), y, 3.6 + j * 1.3), (.25, 1.3, .28), CREAM, CLOTH, 1, .1)
        k.tube((x - 3.6, y, 2.6), (x - 5.4, y, 2.2), 1.1, STEEL, METAL, 14, r2=1.5, bev=.15)
        side = -1 if i else 1
        for j in range(3):                                                  # a wing on the outside
            k.box((x - 2.6 - j * .75, y + side * 1.95, 4.0 + j * 1.35), (1.9 - j * .25, .22, .52), GOLD, CLOTH, 0, .15, R=turn('y', .42))
    return scaled(k, 'Boots', 3)


def chair():
    k = Kit(9)
    for y in (-3.0, 3.0):
        k.tube((3.6, y, 0), (-3.4, y, 13.2), .55, STEEL, METAL, 10)
        k.tube((-3.4, y, 0), (2.6, y, 6.6), .55, STEEL, METAL, 10)
        k.tube((3.6, y, 0), (3.75, y, -.0 + .7), .75, INK, METAL, 10)
        k.tube((-3.4, y, 0), (-3.5, y, .7), .75, INK, METAL, 10)
    for a, b in (((2.4, -3, 2.3), (2.4, 3, 2.3)), ((-2.0, -3, 1.6), (-2.0, 3, 1.6)), ((-3.4, -3, 13.2), (-3.4, 3, 13.2))):
        k.tube(a, b, .5, STEEL, METAL, 10)
    k.box((.6, 0, 6.8), (3.7, 2.9, .45), RED, CLOTH, 0, .25)
    R = turn('y', -.49)
    k.box((-2.35, 0, 11.0), (.42, 2.9, 2.1), RED, CLOTH, 1, .25, R=R)
    return scaled(k, 'Chair', 4)


def boom():
    k = Kit(11)
    k.box((0, 0, 4.4), (7.6, 2.4, 4.4), NAVY, METAL, 0, .8)
    k.box((0, -2.35, 4.4), (7.0, .2, 3.9), INK, METAL, 0, .1)
    for x in (-4.4, 4.4):
        k.ring((x, -2.6, 4.0), 2.1, 2.9, .9, GOLD, METAL, 28, FRONT)
        k.tube((x, -2.3, 4.0), (x, -2.65, 4.0), 2.1, K(52, 58, 92), CLOTH, 24, bev=.05)
        k.tube((x, -2.6, 4.0), (x, -3.1, 4.0), .9, RED, METAL, 18, bev=.2)
    k.box((0, -2.6, 3.0), (1.35, .25, 1.0), CREAM, METAL, 0, .1)
    for x in (-.55, .55):
        k.tube((x, -2.8, 3.0), (x, -2.95, 3.0), .33, INK, METAL, 10)
    for i in range(4):
        k.box((-1.05 + i * .7, -2.6, 5.4), (.25, .3, .35), (RED, TEAL, GOLD, CREAM)[i], METAL, 2, .08)
    k.box((0, -2.6, 7.2), (6.2, .2, .55), TEAL, METAL, 0, .1)
    for x in (-6.0, 6.0):
        k.box((x, 0, 9.4), (.5, .6, 1.1), STEEL, METAL, 2, .15)
    k.box((0, 0, 10.6), (6.5, .75, .55), STEEL, METAL, 0, .25)
    k.tube((6.6, 1.4, 8.6), (8.6, 1.4, 14.2), .2, STEEL, METAL, 8)
    k.box((8.65, 1.4, 14.4), (.45, .45, .45), RED, METAL, 0, .2)
    return scaled(k, 'Boom', 5)


def gold():
    k = Kit(13)
    bolt(k, 0, 6.8, 0, 6.8, K(255, 206, 70), 2.4, CLOTH)
    return scaled(k, 'Gold', 6)


def chute():
    """A striped canopy and its cords: their knot at the origin."""
    n, m, R, H = 40, 9, 9.5, 6.5
    v, f, stripe = [], [], []
    for side, off in ((0, 0), (1, -.35)):
        for j in range(m + 1):
            t = j / m * np.pi / 2 * .97
            for i in range(n):
                a = i * 2 * np.pi / n
                puff = 1 + .05 * abs(np.sin(a * 4)) * np.sin(t)
                v.append((np.cos(a) * R * np.sin(t) * puff, np.sin(a) * R * .8 * np.sin(t) * puff, 13 + H * np.cos(t) * puff + off))
    q = n * (m + 1)
    for s in (0, 1):
        for j in range(m):
            for i in range(n):
                a, b, c, d = s * q + j * n + i, s * q + j * n + (i + 1) % n, s * q + (j + 1) * n + (i + 1) % n, s * q + (j + 1) * n + i
                f.append((a, d, c, b) if s == 0 else (a, b, c, d))
    for i in range(n):
        a, b = m * n + i, m * n + (i + 1) % n
        f.append((a, a + q, b + q, b))

    def paint(p, nn, a):
        g = p / U
        w = np.mod(np.floor((np.arctan2(g[:, 1] / .8, g[:, 0]) + np.pi) / (np.pi / 4)), 2)
        c = mix(np.broadcast_to(RED, g.shape), CREAM, w)
        t = fbm(g * .5, 3, 3)
        return np.clip(c * (.86 + .3 * t)[:, None], 0, 1), .003 * (t - .5), np.full(len(g), .8), 0.0
    return dict(node='Chute', v=np.asarray(v) * U, f=f, a=np.zeros((len(v), 4)), paint=paint, smooth=True)


def cords():
    k = Kit(15)
    for i in range(8):
        a = i * np.pi / 4 + .2
        k.tube((0, 0, 0), (np.cos(a) * 9.3, np.sin(a) * 7.4, 13.0), .13, CREAM, CLOTH, 5)
    return scaled(k, 'ChuteCords', 7)


out = sys.argv[sys.argv.index('--') + 1]
st = kit.Set()
st.group('Items', [snack(), cell(), boots(), chair(), boom(), gold(), chute(), cords()], 2048, tint=None)
h = Kit(8)                                                                  # the cell's core, lit
h.tube((0, 0, 2.0), (0, 0, 9.4), 2.9, CREAM, METAL, 20)
v, f, a, _ = h.h.done()
st.plain('CellGlow', st.material('Glow_Cell', (.12, .86, 1.0)), np.asarray(v) * U, f)
for y in (-1.35, 1.35):                                                     # ...and the bolt's two faces
    h = Kit(9)
    bolt(h, .1, 6.9, y, 5.0, CREAM, .5)
    v, f, a, _ = h.h.done()
    st.plain('GoldGlow', st.material('Glow_Gold', (1.0, .90, .42)), np.asarray(v) * U, f)
st.write(out)
