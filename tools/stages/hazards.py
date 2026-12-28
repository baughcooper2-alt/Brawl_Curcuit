"""The stages' hazards as props (data/stages/*.json "hazard", drawn by Runtime/View/HazardsView.cs): one node each, its foot at the origin,
facing right, in the stages' own painted style.
    blender -b --python hazards.py -- <out.glb>        (Blender 5.2, about a minute; goes to StreamingAssets/models/stages/hazards.glb)"""
import os
import sys

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, os.path.join(HERE, 'places'))
import bpy  # noqa: E402

bpy.ops.wm.read_factory_settings(use_empty=True)
import kit  # noqa: E402
from kit import *  # noqa: E402,F403
import redrock  # noqa: E402

stagekit = __import__('stagekit')
U = 1 / stagekit.S
K, METAL, WOOD, CLOTH, STONE = kit.K, kit.METAL, kit.WOOD, kit.CLOTH, kit.STONE
NAVY, CREAM, GOLD, TEAL, RED, STEEL = K(66, 88, 158), K(236, 226, 204), K(240, 178, 52), K(48, 176, 188), K(214, 66, 50), K(120, 128, 146)
turn = lambda ax, a: {'x': np.array([[1, 0, 0], [0, np.cos(a), -np.sin(a)], [0, np.sin(a), np.cos(a)]]),
                      'y': np.array([[np.cos(a), 0, np.sin(a)], [0, 1, 0], [-np.sin(a), 0, np.cos(a)]]), 'z': rotz(a)}[ax]


def scaled(k, node, seed=0):
    """What was built in game units, as a part in the set's own."""
    p = k.part(node, seed)
    p['v'] = np.asarray(p['v']) * U
    f = p['paint']
    p['paint'] = lambda q, n, a: f(q / U * .035, n, a)      # (the painter's grain is made for the set's units)
    return p


def drone():
    """A camera drone: a round-shouldered body with a big lens in front, four caged rotors on arms, a tally light."""
    BRIGHT, LIGHT = K(255, 200, 70), K(255, 248, 230)
    k = Kit(3)
    side = turn('y', np.pi / 2)
    k.box((0, 0, 6.6), (5.0, 3.4, 2.3), BRIGHT, CLOTH, 0, 1.0)
    k.box((0, 0, 5.2), (5.1, 3.5, .55), NAVY, METAL, 0, .2)
    k.box((-.4, 0, 9.0), (3.4, 2.5, .7), LIGHT, CLOTH, 0, .5)
    k.box((-4.9, 0, 6.8), (.9, 2.4, 1.5), GOLD, CLOTH, 1, .3)
    k.ring((5.6, 0, 6.2), 1.5, 2.5, 1.6, STEEL, METAL, 24, side)
    k.tube((4.8, 0, 6.2), (6.2, 0, 6.2), 1.6, K(18, 24, 44), METAL, 20)
    k.tube((6.1, 0, 6.2), (6.5, 0, 6.2), .8, K(90, 200, 230), METAL, 14)
    k.tube((-1.2, 0, 9.6), (-1.2, 0, 11.6), .22, STEEL, METAL, 8)
    k.box((-1.2, 0, 12.0), (.9, .8, .65), RED, CLOTH, 0, .2)
    for x in (-5.6, 5.0):
        for y in (-6.6, 6.6):
            k.beam((np.sign(x) * 2.6, np.sign(y) * 2.0, 7.6), (x, y, 8.8), 1.1, .8, GOLD, CLOTH, .15)
            k.tube((x, y, 7.8), (x, y, 9.8), .75, STEEL, METAL, 12)
            k.ring((x, y, 9.6), 3.4, 4.1, 1.0, LIGHT, CLOTH, 28)
            for a in (.5, .5 + np.pi / 2):
                k.box((x, y, 9.9), (3.2, .34, .08), CREAM, CLOTH, 0, .04, R=rotz(a + x))
    for y in (-2.6, 2.6):
        k.tube((-3.2, y, 1.0), (3.2, y, 1.0), .35, STEEL, METAL, 8)
        for x in (-2.0, 2.0):
            k.tube((x, y * .7, 4.6), (x, y, 1.0), .28, STEEL, METAL, 8)
    return scaled(k, 'Drone', 1)


def crate():
    """A supply crate: planks in an iron-cornered frame, a rope sling, a stencilled gold plate."""
    k = Kit(5)
    w, wood, dark = 6.2, K(176, 118, 62), K(112, 72, 40)
    k.box((0, 0, 6.4), (w - .5, w - .5, 5.6), K(80, 52, 32), WOOD, 0)
    for s in (-1, 1):
        for i in range(5):
            z = 1.8 + i * 2.3
            k.box((0, s * (w - .3), z), (w - .8, .35, 1.02), wood, WOOD, 0, .12, vary=.16)
            k.box((s * (w - .3), 0, z), (.35, w - .8, 1.02), wood, WOOD, 1, .12, vary=.16)
            k.box((0, -w + 1.4 + (i * 2 * (w - 1.4) / 4), 12.2 if s > 0 else .6), (w - .4, 1.25, .35), wood, WOOD, 0, .12, vary=.16)
        k.beam((-w + 1, s * (w + .1), 1.6), (w - 1, s * (w + .1), 11.2), 1.3, .5, dark, WOOD, .1, up=(0, 1, 0))
        k.beam((s * (w + .1), -w + 1, 1.6), (s * (w + .1), w - 1, 11.2), 1.3, .5, dark, WOOD, .1, up=(1, 0, 0))
    for x in (-1, 1):
        for y in (-1, 1):
            k.box((x * (w - .4), y * (w - .4), 6.4), (.95, .95, 6.3), dark, WOOD, 2, .15)
            for z in (.9, 11.9):
                k.box((x * (w - .3), y * (w - .3), z), (1.35, 1.35, 1.0), STEEL, METAL, 2, .2)
    k.box((0, -w - .55, 6.6), (2.6, .2, 1.7), GOLD, METAL, 0, .1)
    k.box((0, -w - .75, 6.6), (.5, .1, 1.2), NAVY, METAL, 2, .05)
    k.box((0, -w - .75, 6.6), (1.6, .1, .4), NAVY, METAL, 0, .05)
    for a, b in (((-w, 0, 12.6), (0, 0, 20)), ((w, 0, 12.6), (0, 0, 20)), ((0, -w, 12.6), (0, 0, 20)), ((0, w, 12.6), (0, 0, 20))):
        k.tube(a, b, .28, K(210, 190, 140), CLOTH, 6)
    return scaled(k, 'Crate', 2)


def sign():
    """A neon sign come off its wall: an iron box with an arrow in glass tubes, its broken bracket still on it."""
    k = Kit(7)
    k.box((0, 0, 6.0), (9.0, 1.6, 5.2), K(38, 34, 60), METAL, 0, .4)
    k.box((0, -1.7, 6.0), (8.2, .2, 4.4), K(20, 18, 38), METAL, 0, .1)
    for z in (1.0, 11.0):
        k.box((0, 0, z), (9.3, 1.9, .45), STEEL, METAL, 0, .15)
    for x in (-9.0, 9.0):
        k.box((x, 0, 6.0), (.45, 1.9, 5.3), STEEL, METAL, 2, .15)
    for x, l in ((-5.5, 3.4), (4.8, 1.8)):
        k.tube((x, .4, 11.2), (x + .5, 1.6, 11.2 + l), .5, K(120, 74, 52), METAL, 8)
    k.box((-5.0, 1.6, 14.8), (1.7, .35, 1.2), K(120, 74, 52), METAL, 0, .1, R=turn('y', .3))
    return scaled(k, 'Sign', 3)


def sign_glass(st):
    """...its tubes, lit: a plain glowing material of their own."""
    h = Kit(8)
    pts = [(-6.5, 4.4), (.8, 4.4), (.8, 2.2), (6.6, 6.0), (.8, 9.8), (.8, 7.6), (-6.5, 7.6), (-6.5, 4.4)]
    for a, b in zip(pts, pts[1:]):
        h.tube((a[0], -2.4, a[1]), (b[0], -2.4, b[1]), .42, CREAM, METAL, 8)
    v, f, a, _ = h.h.done()
    st.plain('SignGlow', st.material('Glow_Sign', (1.0, .22, .62)), np.asarray(v) * U, f)


def rocket():
    """A festival rocket: a striped paper tube on a stick, a pointed cap, paper fins."""
    k = Kit(9)
    k.tube((0, 0, -9), (0, 0, 6), .35, K(170, 120, 70), WOOD, 6)
    for i, c in enumerate((RED, CREAM, RED, CREAM, RED)):
        k.tube((1.3, 0, 1 + i * 1.7), (1.3, 0, 2.75 + i * 1.7), 1.7, c, CLOTH, 16)
    k.tube((1.3, 0, 9.5), (1.3, 0, 13.4), 2.3, GOLD, CLOTH, 16, r2=.15)
    k.tube((1.3, 0, .4), (1.3, 0, 1.1), 1.2, K(60, 50, 60), METAL, 12)
    for a in range(3):
        d = A(np.cos(a * 2.1), np.sin(a * 2.1), 0)
        k.beam(A(1.3, 0, 1.2) + d * 1.6, A(1.3, 0, .2) + d * 3.4, 2.4, .2, GOLD, CLOTH, .05)
    return scaled(k, 'Rocket', 4)


def wave():
    """A storm wave curling to the right: a swept lip, streaks up its face, foam along the crest."""
    # its outline seen from the front, from the back foot over the crest to the lip and down the hollow face
    C = np.array([(-24, 0), (-18, 1.2), (-11, 4.2), (-4, 9.2), (2.5, 13.8), (8.5, 15.8), (13.6, 14.8), (16.6, 11.6), (16.9, 8.8), (15.2, 9.6), (12.6, 11.2),
                  (9.6, 10.2), (8.2, 6.8), (9.6, 3.2), (14, 1.0), (22, 0)], float)
    t = np.r_[0, np.cumsum(np.linalg.norm(np.diff(C, axis=0), axis=1))]
    s = np.linspace(0, t[-1], 90)
    from numpy import interp
    P = np.stack([interp(s, t, C[:, 0]), interp(s, t, C[:, 1])], 1)
    for _ in range(3):
        P[1:-1] = (P[:-2] + 2 * P[1:-1] + P[2:]) / 4
    n, m, L = len(P), 44, 21.0
    v = []
    for j in range(m):
        y = -L + 2 * L * j / (m - 1)
        k = 1 - .30 * abs(y / L) ** 3 + .06 * np.sin(y * .42) + .04 * np.sin(y * 1.1 + 1)
        lag = -2.2 * (y / L) ** 2 + 1.2 * np.sin(y * .33 + .8)
        for i in range(n):
            x, z = P[i]
            w = .35 * np.sin(y * .9 + i * .23) * min(1, z / 6)
            v.append((x + lag * (z / 16) + w, y, max(0, z * k + w * .5)))
    f = [(j * n + i, j * n + i + 1, (j + 1) * n + i + 1, (j + 1) * n + i) for j in range(m - 1) for i in range(n - 1)]
    f += [tuple(range(n - 1, -1, -1)), tuple((m - 1) * n + i for i in range(n))]

    def paint(q, nn, a):
        g = q / U
        x, y, z = g.T
        deep, mid, lite, foam = K(18, 70, 96), K(34, 138, 158), K(126, 214, 212), K(240, 250, 246)
        c = mix(np.broadcast_to(deep, g.shape), mid, smooth(1, 9, z))
        c = mix(c, lite, .8 * smooth(8, 15, z))
        st_ = fbm(np.stack([x * .10, y * .55, z * .10], 1), 5, 3)
        c = mix(c, lite, .55 * smooth(.54, .66, st_))
        fo = fbm(np.stack([x * .35, y * .35, z * .35], 1), 9, 4)
        c = mix(c, foam, smooth(.0, .22, fo - .62 + .040 * np.maximum(0, z - 5) * (x > 0)))
        c = mix(c, foam, .85 * smooth(1.6, .4, z) * smooth(.40, .58, fo))
        return np.clip(c, 0, 1), .004 * (st_ - .5), np.full(len(g), .35), 0.0
    return dict(node='Wave', v=np.asarray(v) * U, f=f, a=np.zeros((len(v), 4)), paint=paint, smooth=True)


def buggy(st):
    k = Kit(11)
    k.at((0, 0, .02), 0, np.eye(3) * .47)
    redrock.buggy(k, st, {}, 'Buggy', RED, 7)
    return k.part('Buggy', 5)


out = sys.argv[sys.argv.index('--') + 1]
st = kit.Set()
st.group('Hazards', [drone(), crate(), sign(), rocket(), wave(), buggy(st)], 2048, tint=None)
sign_glass(st)
st.write(out)
