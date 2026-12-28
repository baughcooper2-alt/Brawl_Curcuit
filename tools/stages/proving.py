"""Proving Grounds: the Circuit's training hall, built in the stages' own painted style on the test stage's sizes.
    blender -b --python proving.py -- <out.glb>        (Blender 5.2, two or three minutes; goes to StreamingAssets/models/stages/proving_hall.glb)

Everything is written in game units: x along the stage, y away from the camera, z up. The deck is x -80..80 with its top at 0, the
platforms are at 27 and 54 (data/stages/proving.json "solids", "platforms"). There is no crowd: people train here, nobody watches, and
the stage stays the lightest one. What moves (the sandbags, the targets, the scanner) is a node of its own, named in the JSON's "movers"."""
import os
import sys

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, os.path.join(HERE, 'places'))
import bpy  # noqa: E402

bpy.ops.wm.read_factory_settings(use_empty=True)
import kit  # noqa: E402
from kit import *  # noqa: E402,F403

U = 1 / __import__('stagekit').S
K, METAL, CLOTH = kit.K, kit.METAL, kit.CLOTH
PANEL, PANEL2, NAVY, INK = K(112, 132, 184), K(98, 118, 172), K(52, 72, 132), K(26, 34, 64)
STEEL, GOLD, CREAM, RED = K(134, 146, 172), K(244, 184, 52), K(236, 228, 208), K(208, 66, 54)
WALL, WALL2 = K(70, 90, 146), K(58, 76, 128)
turn = lambda ax, a: {'x': np.array([[1, 0, 0], [0, np.cos(a), -np.sin(a)], [0, np.sin(a), np.cos(a)]]),
                      'y': np.array([[np.cos(a), 0, np.sin(a)], [0, 1, 0], [-np.sin(a), 0, np.cos(a)]]), 'z': rotz(a)}[ax]
FRONT = turn('x', np.pi / 2)
BOLT = [(.12, 1.0), (-.62, -.12), (-.10, -.12), (-.30, -1.0), (.62, .22), (.08, .22), (.46, 1.0)]


def scaled(k, node, seed=0, **kw):
    p = k.part(node, seed, **kw)
    p['v'] = np.asarray(p['v']) * U
    f = p['paint']
    p['paint'] = lambda q, n, a: f(q / U * .035, n, a)
    return p


st = kit.Set()
CYAN = st.material('glow_cyan', (.10, .82, 1.0))
AMBER = st.material('glow_amber', (1.0, .62, .14))
WARM = st.material('glow_window', (.96, .80, .52))
DIM = st.material('glow_guide', (.10, .42, .62))


def lamp(node, mat, c, half):
    """A lit block."""
    (x, y, z), (a, b, h) = c, half
    v = [((x + sx * a) * U, (y + sy * b) * U, (z + sz * h) * U) for sz in (-1, 1) for sy in (-1, 1) for sx in (-1, 1)]
    st.plain(node, mat, v, [(0, 1, 5, 4), (1, 3, 7, 5), (3, 2, 6, 7), (2, 0, 4, 6), (4, 5, 7, 6), (2, 3, 1, 0)])


def disc_light(node, mat, c, r0, r1, axis='z', n=28):
    """A lit ring (r0 0: a disc), facing down (z) or to the front (y)."""
    v, f = [], []
    for i in range(n):
        a = 2 * np.pi * i / n
        for r in (r0, r1):
            p = (r * np.cos(a), r * np.sin(a))
            v.append(tuple(U * np.array(c) + U * np.array((p[0], p[1], 0) if axis == 'z' else (p[0], 0, p[1]))))
    for i in range(n):
        j = (i + 1) % n
        q = (2 * i, 2 * i + 1, 2 * j + 1, 2 * j)
        f.append(q[::-1] if axis == 'z' else q)
    st.plain(node, mat, v, f)


# --- the deck: a slab of floor panels on a hull that hovers on three engines ------------------------------------------------------------------
def engine(k, node, x, y, z, r, h):
    k.tube((x, y, z), (x, y, z - h * .35), r * .8, STEEL, METAL, 24, bev=.5)
    k.tube((x, y, z - h * .35), (x, y, z - h), r * .85, NAVY, METAL, 24, r2=r, bev=.5)
    k.ring((x, y, z - h), r * .74, r * 1.08, h * .16, GOLD, METAL, 28)
    disc_light(node, CYAN, (x, y, z - h - .1), 0, r * .74)


def deck():
    k = Kit(3)
    for i in range(8):
        for j in range(2):
            x, y = -70 + 20 * i, -10.6 + 21.2 * j
            k.box((x, y, -.9), (9.75, 10.35, .9), PANEL if (i + j) % 2 else PANEL2, METAL, 0, .35, vary=.03)
            for sx in (-1, 1):
                for sy in (-1, 1):
                    k.tube((x + sx * 8.4, y + sy * 9.0, -.1), (x + sx * 8.4, y + sy * 9.0, .05), .42, STEEL, METAL, 8, bev=.05)
    k.box((0, 0, -4.4), (79.6, 21.6, 3.0), INK, METAL, 0, .4)
    k.ring((0, 0, -.02), 14.2, 16.0, .16, GOLD, METAL, 56)                    # the mark in the middle of the floor
    k.tube((0, 0, -.4), (0, 0, .03), 14.0, NAVY, METAL, 48, bev=.02, vary=0)
    k.at((0, 0, 0), 0)
    k.slab([(a * 11.5 + .5, b * 11.5) for a, b in BOLT], -.2, .1, GOLD, METAL, .03)
    k.at()
    for s in (-1, 1):                                                        # the ends: gold guards, where a ledge is
        k.box((s * 78.9, 0, -3.6), (1.4, 22.4, 3.5), GOLD, METAL, 1, .5)
        for y in (-20.8, 20.8):
            k.box((s * 76.2, y, -7.6), (4.2, 1.9, 7.4), GOLD, METAL, 2, .5)
            k.box((s * 76.2, y * 1.02, -9.0), (2.6, 1.9, 4.2), INK, METAL, 2, .3)
    for i in range(7):                                                       # the front: plates between ribs, the light in a channel over them
        x = -61.2 + 20.4 * i
        k.box((x, -20.6, -11.0), (9.4, 1.5, 3.6), NAVY, METAL, 0, .5)
        for q in range(3):
            k.box((x - 3.4 + 3.4 * q, -21.9, -11.0), (1.1, .3, 2.0), INK, METAL, 2, .15)
        k.box((x + 10.2, -20.4, -9.0), (.8, 1.9, 5.8), STEEL, METAL, 2, .2)
    k.box((0, 0, -10.8), (72, 19.4, 4.2), INK, METAL, 0, .5)
    k.box((0, -21.4, -2.4), (77.4, .8, .8), STEEL, METAL, 0, .2)
    k.box((0, -21.2, -6.9), (72, .9, .6), STEEL, METAL, 0, .2)
    for z0, z1, w0, w1, d in ((-15, -21, 66, 58, 17), (-21, -28, 52, 40, 14.5)):    # the hull, drawing in
        for s in (-1, 1):
            k.beam((s * w0 * .98, 0, z0), (s * w1, 0, z1), d * 1.7, 2.6, NAVY, METAL, .4, up=(0, 1, 0))
        k.box((0, 0, (z0 + z1) / 2), (w1, d, (z0 - z1) / 2), NAVY if z0 == -15 else INK, METAL, 0, .8)
    for x in (-44, -22, 22, 44):
        k.beam((x, -18, -15), (x * .8, -13.6, -29), 2.2, 2.2, STEEL, METAL, .3)
    engine(k, 'Deck_Light', 0, 0, -27, 13, 13)
    for s in (-1, 1):
        engine(k, 'Deck_Light', s * 38, 0, -26, 9, 9)
        k.tube((s * 8, -11, -24.5), (s * 34, -11, -24.5), 1.1, GOLD, METAL, 10, bev=.1)
    lamp('Deck_Light', CYAN, (0, -21.7, -4.7), (73.4, .5, .75))
    for x in range(-60, 61, 20):                                             # the marks people line up on: every 20
        if x:
            lamp('Deck_Light', DIM, (x, -.2, .02), (.16, 20, .04))
    return scaled(k, 'Deck_Main', 1)


def platform(node, x0, x1, z, seed):
    k = Kit(seed)
    c, w = (x0 + x1) / 2, (x1 - x0) / 2
    n = 3 if w > 17.75 else 3
    for i in range(n):
        for j in (-1, 1):
            k.box((x0 + (i + .5) * 2 * w / n, j * 6.6, z - .6), (w / n - .2, 6.4, .6), PANEL if (i + (j > 0)) % 2 else PANEL2, METAL, 0, .25, vary=.03)
    k.box((c, 0, z - 2.0), (w - .4, 12.8, 1.0), INK, METAL, 0, .3)
    k.box((c, -13.0, z - .7), (w - .3, .6, .6), STEEL, METAL, 0, .15)
    k.box((c, -12.9, z - 3.1), (w - 2.4, .8, .5), STEEL, METAL, 0, .15)
    for s in (-1, 1):
        k.box((c + s * (w - 1.0), 0, z - 1.7), (1.1, 13.7, 1.6), GOLD, METAL, 1, .35)
        x = c + s * w * .52
        k.box((x, 0, z - 3.7), (4.4, 8.6, 1.0), NAVY, METAL, 0, .4)
        k.tube((x, 0, z - 4.2), (x, 0, z - 7.2), 3.0, NAVY, METAL, 20, r2=3.8, bev=.3)
        k.ring((x, 0, z - 7.2), 2.7, 4.1, .8, GOLD, METAL, 22)
        disc_light(node + '_Light', CYAN, (x, 0, z - 7.3), 0, 2.7, n=18)
    lamp(node + '_Light', CYAN, (c, -13.3, z - 1.95), (w - 2.4, .4, .48))
    return scaled(k, node, seed)


# --- the hall ------------------------------------------------------------------------------------------------------------------------------------
FLOOR, BACK = -230, 620


def bags(k, node, x, y, top):
    """A heavy bag on its chain."""
    k.tube((x, y, top), (x, y, top - 34), .9, STEEL, METAL, 6, bev=.1)
    k.tube((x, y, top - 34), (x, y, top - 40), 5, STEEL, METAL, 16, r2=13, bev=.3)
    k.tube((x, y, top - 40), (x, y, top - 104), 13.5, RED, CLOTH, 20, bev=2.4)
    for z in (52, 76, 94):
        k.tube((x, y, top - z), (x, y, top - z - 4), 14.1, CREAM if z == 76 else INK, CLOTH, 20, bev=.4)
    return k


def target(k, x, y, z, r):
    """A target board on its arm: rings of paint, a gold rim."""
    k.at((x, y, z), 0, FRONT)
    k.tube((0, 0, -2), (0, 0, 2), r, INK, METAL, 36, bev=.6)
    for i, c in enumerate((CREAM, RED, CREAM, RED)):
        q = r * (.90 - .22 * i)
        k.tube((0, 0, 1.6 + .5 * i), (0, 0, 2.6 + .5 * i), q, c, CLOTH, 32, bev=.15, vary=0)
    k.ring((0, 0, 1.4), r * .93, r * 1.08, 4.4, GOLD, METAL, 36)
    k.at()
    k.tube((x, y + 4, z - r), (x, y + 4, z - r - 26), 3, STEEL, METAL, 10, bev=.2)
    return k


def tower(k, x, y, top):
    """A height gauge: a mast with a mark every 20, a longer one every 100."""
    k.box((x, y, (FLOOR + top) / 2), (11, 11, (top - FLOOR) / 2), NAVY, METAL, 2, 1.4)
    for s in (-1, 1):
        k.box((x + s * 11, y - 8, (FLOOR + top) / 2), (2.2, 5, (top - FLOOR) / 2), STEEL, METAL, 2, .6)
    k.box((x, y, top + 5), (16, 16, 5), GOLD, METAL, 0, 1.4)
    k.box((x, y, FLOOR + 12), (20, 20, 12), INK, METAL, 0, 2)
    for z in range(-220, int(top) - 6, 20):
        lamp('Hall_Light', DIM if z % 100 else CYAN, (x, y - 11.4, z), (7.6 if z % 100 == 0 else 4.2, .5, .9))


def dummy(k, x, y, face):
    """A training robot on a sprung post."""
    k.tube((x, y, FLOOR), (x, y, FLOOR + 8), 20, INK, METAL, 24, bev=1.2)
    k.tube((x, y, FLOOR + 8), (x, y, FLOOR + 62), 5, STEEL, METAL, 12, bev=.4)
    for i in range(6):
        k.ring((x, y, FLOOR + 14 + 7 * i), 5, 8, 2.4, GOLD, METAL, 16)
    k.box((x, y, FLOOR + 92), (19, 13, 27), CREAM, METAL, 2, 5)
    k.box((x, y - 13, FLOOR + 98), (11, 2.4, 11), NAVY, METAL, 2, 1)
    k.box((x + face * 2, y, FLOOR + 138), (13, 12, 12), CREAM, METAL, 0, 4)
    k.box((x + face * 2, y - 11.4, FLOOR + 139), (10, 1.6, 5), INK, METAL, 0, .8)
    lamp('Hall_Light', AMBER, (x + face * 2, y - 13.2, FLOOR + 139), (6.5, .3, 1.5))
    for s in (-1, 1):
        k.tube((x + s * 18, y, FLOOR + 110), (x + s * 40, y - 8, FLOOR + 100 + 14 * (s == face)), 5.5, STEEL, METAL, 12, bev=.5)
        k.box((x + s * 46, y - 10, FLOOR + 100 + 14 * (s == face)), (9, 9, 9), RED, CLOTH, 0, 4)


def gantry(k, y, z, half):
    """A lattice beam across the hall, lamps under it."""
    for dy in (-9, 9):
        for dz in (-9, 9):
            k.beam((-half, y + dy, z + dz), (half, y + dy, z + dz), 3.4, 3.4, STEEL, METAL, .4)
    n = 26
    for i in range(n):
        a, b = -half + 2 * half * i / n, -half + 2 * half * (i + 1) / n
        k.beam((a, y - 9, z - 9 if i % 2 else z + 9), (b, y - 9, z + 9 if i % 2 else z - 9), 2.2, 2.2, STEEL, METAL, .3)
        if i % 2 == 0:
            k.beam((a, y - 9, z - 9), (a, y + 9, z - 9), 2.0, 2.0, STEEL, METAL, .3)
    for x in (-360, -210, 210, 360):
        k.box((x, y - 4, z - 17), (22, 10, 7), INK, METAL, 0, 1.4)
        lamp('Hall_Light', WARM, (x, y - 4, z - 24.6), (18, 7, .7))


def props():
    out = []
    k = Kit(11)
    for x, y, top in ((-300, 372, 96), (300, 372, 96), (-520, 470, 150), (520, 470, 150)):
        tower(k, x, y, top)
    gantry(k, 330, 226, 640)
    dummy(k, -400, 330, 1)
    dummy(k, 400, 330, -1)
    out.append(scaled(k, 'Hall_Props', 4))
    for i, (x, z) in enumerate(((-148, 217), (148, 217), (-430, 217), (430, 217))):
        out.append(scaled(bags(Kit(20 + i), '', x, 330, z), f'Bag{i}', 5 + i))
    for i, (x, y, z, r) in enumerate(((-392, 480, 0, 38), (392, 480, 0, 38))):
        out.append(scaled(target(Kit(30 + i), x, y, z, r), f'Target{i}', 9 + i))
    return out


def wall():
    k = Kit(17)
    step = 75
    for i in range(-12, 12):                                                 # the back wall: big plates, one in a few set deeper or lighter
        for j in range(9):
            x, z = (i + .5) * step, FLOOR + (j + .5) * step
            if j in (4, 5) and abs(x) > 330 and abs(x) < 640:
                continue                                                     # (the windows)
            if x * x + (z - 82) ** 2 < 100 ** 2:
                continue
            h = (i * 7 + j * 13) % 5
            k.box((x, BACK + 6 + (3 if h == 0 else 0), z), (step / 2 - 1.6, 8, step / 2 - 1.6), WALL if h % 2 else WALL2, METAL, 0, 2.2, vary=.05)
            if h == 3:
                for q in range(4):
                    k.box((x, BACK - 3, z - 16 + 10 * q), (20, 2, 2.2), INK, METAL, 0, .5)
    k.box((0, BACK + 30, 110), (920, 12, 350), INK, METAL, 0, 1)
    for x in (-825, -675, -300, -150, 150, 300, 675, 825):                    # ribs up the wall
        k.box((x, BACK - 8, 110), (9, 12, 345), NAVY, METAL, 2, 2)
        k.box((x, BACK - 14, FLOOR + 30), (15, 14, 30), GOLD, METAL, 2, 2)
        lamp('Hall_Light', DIM, (x, BACK - 20.6, 110), (1.6, .5, 300))
    k.box((0, BACK - 10, FLOOR + 150), (900, 7, 5), STEEL, METAL, 0, 1)       # a rail of light along the hall
    lamp('Hall_Light', DIM, (0, BACK - 18, FLOOR + 150), (900, .6, 1.5))
    for s in (-1, 1):                                                        # the control rooms: lit glass, people at their desks
        x, z = s * 487, FLOOR + 5 * step
        k.box((x, BACK + 18, z), (152, 3, 74), INK, METAL, 0, 1)
        for dz in (-76, 76):
            k.box((x, BACK - 6, z + dz), (164, 16, 7), GOLD if dz < 0 else STEEL, METAL, 0, 1.6)
        for q in range(5):
            k.box((x - 154 + 77 * q, BACK - 4, z), (4.5, 12, 72), STEEL, METAL, 2, 1)
        lamp('Window_Light', WARM, (x, BACK + 12, z), (150, .6, 70))
        for q, (dx, hgt) in enumerate(((-112, 38), (-46, 46), (30, 40), (106, 44))):
            X = x + dx
            k.box((X, BACK + 6, z - 70 + hgt * .5), (13, 4, hgt * .5), INK, CLOTH, 2, 5)
            k.tube((X, BACK + 6, z - 70 + hgt), (X, BACK + 6, z - 58 + hgt), 9, INK, CLOTH, 14, bev=3)
            k.box((X + 24, BACK + 4, z - 52), (13, 3, 9), INK, METAL, 0, 1)
    return scaled(k, 'Hall_Wall', 12, texels=.55)


def floor():
    k = Kit(19)
    step = 110
    for i in range(-7, 7):
        for j in range(6):
            x, y = (i + .5) * step, -30 + (j + .5) * step
            k.box((x, y, FLOOR - 5), (step / 2 - 1.2, step / 2 - 1.2, 5), WALL2 if (i + j) % 2 else NAVY, METAL, 0, 1.6, vary=.05)
    for s in (-1, 1):
        lamp('Hall_Light', CYAN, (s * 110, 290, FLOOR + .6), (2, 310, .4))
        lamp('Hall_Light', DIM, (s * 330, 290, FLOOR + .6), (1.4, 310, .4))
    return scaled(k, 'Hall_Floor', 13, texels=.5)


def scanner():
    """The big ring on the wall behind it all: it turns; the bolt in it stands still."""
    k = Kit(23)
    o = (0, BACK - 12, 82)
    k.at(o, 0, FRONT)
    k.ring((0, 0, 0), 96, 112, 16, STEEL, METAL, 64)
    k.tube((0, 0, -14), (0, 0, -8), 97, INK, METAL, 56, bev=.6)
    k.slab([(a * 62, b * 62) for a, b in BOLT], -7, 3, GOLD, METAL, 1.6)
    k.at()
    ring = Kit(24)
    ring.at(o, 0, FRONT)
    ring.ring((0, 0, 7), 76, 84, 8, NAVY, METAL, 56)
    for i in range(12):
        a = i * np.pi / 6
        ring.box((np.cos(a) * 89, np.sin(a) * 89, 7), (5.5, 2.4, 3.2), GOLD if i % 3 == 0 else STEEL, METAL, 0, .6, R=rotz(a))
    disc_light('Hall_Light', CYAN, (0, BACK - 22, 82), 98, 102, 'y', 64)
    return [scaled(k, 'Scan_Base', 14), scaled(ring, 'Scan_Ring', 15)]


out = sys.argv[sys.argv.index('--') + 1]
st.group('deck', [deck(), platform('Plat_L', -60, -24.5, 27, 5), platform('Plat_R', 24.5, 60, 27, 6), platform('Plat_Top', -17.8, 17.8, 54, 7)], 2048, voxel=.02)
st.group('hall', props() + scanner(), 2048, voxel=.06)
st.group('wall', [wall(), floor()], 2048, voxel=.10)
st.write(out)
