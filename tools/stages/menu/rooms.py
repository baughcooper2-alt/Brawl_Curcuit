"""The fighters' own rooms (CUSTOMIZE): one shell each, dressed for who lives there. Metres here, x right, y away from the camera, z up,
the fighter's podium at 0, 0. The camera stands 6 m in front of it, half a metre to the right, 1.2 m up; the list of fighters covers
the left edge of the picture and the skin card its right third, so what tells the story stands behind the podium and to its left."""
from arena import *  # noqa: F401,F403
from sdf import cone, ell

m = MET
W2, YB_, YF_, HT = 5.3, 3.0, -3.3, 4.3                                      # half the width, back wall, front frame, height


class Mk(Kit):
    """A Kit measured in metres."""

    def box(self, c, half, col, *a, **k): return super().box(A(*c) * m, A(*half) * m, col, *a, **k)
    def beam(self, a, b, w, h, col, *r, **k): return super().beam(A(*a) * m, A(*b) * m, w * m, h * m, col, *r, **k)
    def tube(self, a, b, r, col, kind=METAL, n=10, r2=None, **k): return super().tube(A(*a) * m, A(*b) * m, r * m, col, kind, n, None if r2 is None else r2 * m, **k)
    def ring(self, c, r0, r1, h, col, *a, **k): return super().ring(A(*c) * m, r0 * m, r1 * m, h * m, col, *a, **k)
    def at(self, o=(0, 0, 0), a=0.0, R=None): return super().at(A(*o) * m, np.radians(a), R)


UP = np.array([[1, 0, 0], [0, 0, 1], [0, -1, 0.]])                          # turns a ring to face the camera


def quad(st, node, mat, c, w, h, a=0.0, u=(0, 1), v=(0, 1)):
    card(st, node, mat, A(*c) * m, np.radians(a), w * m, h * m, u, v)


def picture(st, name, fn, w=512, h=512):
    """A flat picture: fn(x 0..1, y 0..1 upward, both flat) -> colours."""
    y, x = np.mgrid[:h, :w]
    x, y = ((x + .5) / w).ravel(), (1 - (y + .5) / h).ravel()
    return st.material(name, maps=[jpeg(np.clip(fn(x, y), 0, 1).reshape(h, w, 3), 90)])


def disk(st, node, mat, c, r, n=40, a=0.0, uv=None):
    """A flat round facing the camera."""
    t = np.arange(n) * 2 * np.pi / n
    R = rotz(np.radians(a))
    V = [(A(*c) + R @ A(r * np.cos(q), 0, r * np.sin(q))) * m for q in t]
    st.plain(node, mat, V, [tuple(range(n))], [[(.5 + .5 * np.cos(q), .5 + .5 * np.sin(q)) for q in t]])


def drum(st, node, mat, c, r, h, n=28, r2=None, back=False):
    """A smooth upright cylinder with no ends (glass, light). back: only its far half, seen from inside."""
    t = np.arange(n + 1) * 2 * np.pi / n if not back else np.pi * (np.arange(n + 1) / n - .5) * 1.1
    r2 = r if r2 is None else r2
    V = np.array([(c[0] + q * np.sin(a), c[1] + q * np.cos(a), z) for z, q in ((c[2], r), (c[2] + h, r2)) for a in t]) * m
    N = np.tile(np.stack([np.sin(t), np.cos(t), 0 * t], 1), (2, 1)) * (-1 if back else 1)
    F = [q for i in range(n) for q in ((i, i + n + 2, i + 1), (i, i + n + 1, i + n + 2))]
    U = [(i / n, k) for k in (0, 1) for i in range(n + 1)]
    F = [(a, b, c_) if np.cross(V[b] - V[a], V[c_] - V[a]) @ N[a] > 0 else (a, c_, b) for a, b, c_ in F]
    st.add(node, mat, V, N, U, F)


def shell(st, wallm, floorm, roofm, post, foot, k, side=None):
    """Walls, floor, beams, and the frame you look in through; a strip of the passage's floor before it."""
    t = .15
    M_ = lambda c, h: (A(*c) * m, tuple(A(*h) * m))
    for mat, c, h, f in ((wallm, (0, YB_ + t, HT / 2), (W2, t, HT / 2), 'f'), (side or wallm, (-W2 - t, 0, HT / 2), (t, YB_, HT / 2), 'r'), (side or wallm, (W2 + t, 0, HT / 2), (t, YB_, HT / 2), 'l'),
                         (roofm, (0, 0, HT + t), (W2, YB_, t), 'u'), (side or wallm, (0, YF_ + .1, HT + .75), (W2 + .3, .12, .75), 'f')):
        c, h = M_(c, h)
        wall(st, 'Shell', mat, c, h, faces=f)
    for x in (-W2 + .28 - .55, W2 - .28 + .55):
        c, h = M_((x, YF_ + .1, HT / 2), (.32, .32, HT / 2))
        wall(st, 'Shell', side or wallm, c, h, faces='flr')
    if floorm is not None:
        c, h = M_((0, -2.3, -t), (W2 + .3, 5.3, t))
        wall(st, 'Floor', floorm, c, h, faces='t', top=floorm)
    for x in (-W2 + .02, W2 - .02):
        k.box((x, YF_ - .02, HT / 2), (.16, .26, HT / 2), post, METAL, 2, .006)
        k.box((x, YF_ - .04, .30), (.24, .34, .30), foot, METAL, 2, .008)
    k.box((0, YF_ - .02, HT + .02), (W2 + .2, .24, .17), post, METAL, 0, .006)
    for y in (-1.6, .7, 2.8):
        k.box((0, y, HT - .12), (W2, .13, .14), post, METAL, 0, .005)
    for x in (-W2 + .08, W2 - .08):
        k.box((x, YB_ - .1, HT / 2), (.13, .13, HT / 2), post, METAL, 2, .005)
    k.box((0, YB_ - .05, .14), (W2, .06, .14), foot, METAL, 0, .005)


def crate(k, c, s, col, a=0.0, band=None):
    k.at(c, a)
    k.box((0, 0, s * .5), (s * .5, s * .5, s * .48), col, WOOD, 0, .004)
    for x in (-1, 1):
        k.box((x * s * .46, -s * .47, s * .5), (s * .07, s * .06, s * .5), col * .78, WOOD, 2, .003)
    for z in (.07, .93):
        k.box((0, -s * .48, s * z), (s * .5, s * .06, s * .07), band if band is not None else col * .78, WOOD if band is None else METAL, 0, .003)
    k.at()


def lampshade(st, k, M, x, y, z, col, r=.34, warm='warm'):
    """A tin shade on a cord, its bulb showing."""
    k.tube((x, y, z + .30), (x, y, HT), .014, DARK, METAL, 6)
    k.tube((x, y, z), (x, y, z + .26), r, col, METAL, 20, .09)
    st_ = [(x + r * .55 * np.cos(t), y + r * .55 * np.sin(t), z + .015) for t in np.arange(16) * np.pi / 8]
    st.plain('Lamps', M[warm], [A(*p) * m for p in st_], [tuple(range(16))[::-1]])


def finish(st, k, extra=(), size=2048, tris=None):
    st.group('room', [k.part('Room', 7), *extra], size // 2 if kit.QUICK else size, voxel=.009)


def sculpted(node, F, tris, col, **o):
    v, f = F.mesh()
    return dict(node=node, v=v, f=f, tris=int(tris * (.5 if kit.QUICK else 1)), paint=earth(F.fn(), col, **o))


# --- Darwin: the laboratory ----------------------------------------------------------------------------------------------------------------------
def darwin(st, M, k):
    T = K(66, 104, 128)
    shell(st, tiled(st, 'wall', 'panel', T, .26, 3), tiled(st, 'floor', 'panel', K(104, 112, 134), .20, 5), tiled(st, 'roof', 'plaster', K(48, 58, 84), .4, 7), STEEL * 1.15, NAVY * 1.2, k)
    glass, goo = st.material('glass_tank', (.55, .95, 1), alpha=.20), st.material('glow_goo', (.10, .46, .50))
    # the brain in its tank
    x, y = -2.35, 1.55
    k.tube((x, y, 0), (x, y, .34), 1.02, NAVY * 1.2, METAL, 24, .94)
    k.tube((x, y, .34), (x, y, .50), .90, BRASS, METAL, 24)
    k.tube((x, y, 2.86), (x, y, 3.02), .90, BRASS, METAL, 24)
    k.tube((x, y, 3.02), (x, y, 3.34), .94, NAVY * 1.2, METAL, 24, .70)
    for a in np.arange(4) * 90 + 45:
        c = A(x + .86 * np.sin(np.radians(a)), y + .86 * np.cos(np.radians(a)), 0)
        k.tube(c + A(0, 0, .4), c + A(0, 0, 2.95), .045, BRASS, METAL, 8)
    for a, z in ((-28, 3.3), (0, 3.36), (28, 3.3)):
        c = A(x + .4 * np.sin(np.radians(a)), y, z)
        k.tube(c, c + A(0, 0, 1.1), .10, STEEL * 1.3 if a else OX, METAL, 10)
    drum(st, 'Goo', goo, (x, y, .50), .80, 2.36, back=True)
    drum(st, 'Glass', glass, (x, y, .50), .84, 2.36)
    bx = A(x, y - .30, 1.72) * m
    rng = np.random.default_rng(4)
    P = [bx + A(sx * .20 + dx, dy, dz) * m for sx in (-1, 1) for dx, dy, dz in [(0, 0, 0)] + [tuple(rng.uniform(-1, 1, 3) * [.10, .10, .14]) for _ in range(3)]]
    F = Field(bx - .56 * m, bx + .56 * m, .0030 if kit.QUICK else .0018, far=.02)
    F.add(Shape(lambda p: (np.min([np.sqrt((((p - c) / [1, 1.15, .86]) ** 2).sum(1)) for c in P], axis=0) - .36 * m
                           - .0062 * (1 - np.clip(np.abs(np.sin(fbm(p * 34, 3, 2) * 16)) * 2.2, 0, 1)) * -1 + .010 * np.exp(-((p[:, 0] - bx[0]) / .0035) ** 2)).astype(np.float32), bx - .55 * m, bx + .55 * m))
    F.add(rod(bx - A(0, -.05, .30) * m, bx - A(0, -.08, .80) * m, .085 * m, .05 * m), .01)
    brain = sculpted('Brain', F, 9000, K(236, 132, 140), e=.006, seed=3, grain=2.0, crease=.85, chip=.5, wet=.35)
    for i in range(20):                                                     # bubbles
        c = A(x + rng.uniform(-.6, .6), y - .62, rng.uniform(.65, 2.7))
        disk(st, 'Bubbles', M['cyan'], c, rng.uniform(.018, .05), 10)
    # the machine behind the podium: a coil between two rings, and its light
    c = (.15, 2.55, 1.75)
    k.ring(c, 1.30, 1.62, .20, NAVY * 1.25, METAL, 44, UP)
    k.ring((c[0], c[1] - .16, c[2]), 1.40, 1.52, .10, BRASS, METAL, 44, UP)
    for i in range(8):
        a = np.radians(i * 45 + 22.5)
        q = A(c[0] + 1.62 * np.cos(a), c[1] - .06, c[2] + 1.62 * np.sin(a))
        if q[2] > .2:
            k.box(q, (.20, .22, .13), OX, METAL, 0, .005, R=np.array([[np.cos(a), 0, -np.sin(a)], [0, 1, 0], [np.sin(a), 0, np.cos(a)]]) @ np.array([[0, 0, 1], [0, 1, 0], [-1, 0, 0.]]))

    def swirl(u, v):
        px, py = u * 2 - 1, v * 2 - 1
        r, a = np.hypot(px, py), np.arctan2(py, px)
        f = fbm(np.stack([np.cos(a + r * 5) * 2.4, np.sin(a + r * 5) * 2.4, r * 3], 1), 5, 4)
        b = np.clip(1.15 - r, 0, 1) ** 1.6 + 1.1 * smooth(.52, .66, f) * (1 - r * .5)
        return mix(np.broadcast_to(K(8, 34, 60), (len(u), 3)), K(80, 236, 232), np.clip(b, 0, 1) * .85) + (smooth(.75, 1.2, b) * .5)[:, None]
    disk(st, 'Portal', picture(st, 'glow_swirl', swirl), (c[0], c[1] - .02, c[2]), 1.31, 48)
    for a0 in range(0, 360, 60):                                            # lit tubes round it
        t = np.radians(np.linspace(a0 + 8, a0 + 52, 9))
        cord(st, 'PortalLamps', M['cyan'], [A(c[0] + 1.35 * np.cos(q), c[1] - .13, c[2] + 1.35 * np.sin(q)) * m for q in t], .035 * m)
    # desk of dials, jars, his bananas
    k.at((3.2, 1.7, 0), 24)
    k.box((0, 0, .45), (1.05, .42, .45), NAVY * 1.15, METAL, 0, .006)
    k.box((0, -.12, .98), (1.10, .40, .07), BRASS * .95, METAL, 0, .005)
    k.box((0, .22, 1.55), (1.0, .16, .52), STEEL * 1.25, METAL, 0, .006)
    k.at()
    R = rotz(np.radians(24))

    def screen(u, v):
        g = (np.mod(u * 14, 1) < .06) | (np.mod(v * 8, 1) < .08)
        w = smooth(.03, .012, np.abs(v - .5 - .30 * np.sin(u * 19) * np.exp(-((u - .5) * 3.2) ** 2)))
        c = np.broadcast_to(K(10, 44, 56), (len(u), 3))
        return mix(mix(c, K(24, 96, 104), g * .7), K(150, 255, 214), w)
    s = picture(st, 'glow_screen', screen, 512, 256)
    for dx in (-.46, .46):
        q = A(3.2, 1.7, 1.56) + R @ A(dx, .05, 0)
        quad(st, 'Screens', s, q, .80, .74, 24)
    for i in range(9):
        q = A(3.2, 1.7, 1.055) + R @ A(-.85 + i * .21, -.28, 0)
        k.tube(q, q + A(0, 0, .05), .045, (OX, BRASS, SLATE * 1.4)[i % 3], METAL, 8)
    for z in (2.35, 3.05):
        k.box((4.0, 2.82, z), (1.0, .16, .035), K(120, 82, 60), WOOD, 0)
        for i in range(5):
            q = A(3.25 + i * .37, 2.8, z + .035)
            hh = .30 + .08 * ((i * 7) % 3)
            drum(st, 'JarGoo', (M['gold'], goo, M['cyan'])[(i + int(z)) % 3] if i % 2 else goo, q, .10, hh * .7, 12)
            drum(st, 'Glass', glass, q, .125, hh, 12)
            k.tube(q + A(0, 0, hh), q + A(0, 0, hh + .05), .13, BRASS, METAL, 12)
    crate(k, (-.95 - 3.4, .2, 0), .75, K(150, 104, 66), 18)
    for i in range(7):                                                      # bananas out of the crate
        a = i * .9
        q = A(-4.35 + .20 * np.cos(a), .15 + .16 * np.sin(a), .74)
        e = q + A(.10 * np.cos(a), .10 * np.sin(a) - .05, .16)
        k.tube(q, e, .052, K(250, 206, 62), CLOTH, 7, .045)
        k.tube(e, e + A(-.03 * np.cos(a), 0, .13), .045, K(250, 206, 62), CLOTH, 7, .018)

    def chart(u, v):                                                        # his theory: ape, ape with a stick, Darwin
        c = K(226, 208, 168) * (.88 + .2 * fbm(np.stack([u * 9, v * 6, 0 * u], 1), 3, 3))[:, None]
        ink = np.zeros(len(u))
        for i, s_ in enumerate((.55, .75, 1.0)):
            X, Y = (u - (.18 + .30 * i)) * 2.2 / s_, (v - .22) * 1.25 / s_
            b = np.minimum.reduce([np.hypot(X, Y - .42) - .085 - .03 * (i == 2), np.hypot(X / 1.25, (Y - .24) / 1.1) - .115, np.maximum(np.abs(np.abs(X) - .06) - .035, np.abs(Y - .08) - .09), np.hypot((np.abs(X) - .16) / .7, (Y - .17) / 1.9) - .05])
            ink = np.maximum(ink, smooth(.006, -.004, b))
        ink = np.maximum(ink, smooth(.008, .003, np.abs(v - .14)) * (np.abs(u - .5) < .42))
        return mix(c, K(92, 54, 48), ink * .9)
    quad(st, 'Chart', picture(st, 'chart', chart, 768, 384), (-4.2, 2.94, 2.55), 1.7, .95)
    k.box((-4.2, 2.97, 2.55), (.92, .02, .54), K(110, 72, 52), WOOD, 0)
    for x in (-3.4, 1.9):
        lampshade(st, k, M, x, .9, 3.45, NAVY * 1.4)
    finish(st, k, [brain])


# --- Koko: the garage ----------------------------------------------------------------------------------------------------------------------------
def wrench(k, c, s, col, a):
    c = A(*c)
    d = A(np.sin(np.radians(a)), 0, np.cos(np.radians(a)))
    e = A(d[2], 0, -d[0])
    k.tube(c - d * s * .5, c + d * s * .5, s * .07, col, METAL, 6)
    for q in (-1, 1):
        k.tube(c + d * s * .5 + e * q * s * .09, c + d * s * .72 + e * q * s * .13, s * .065, col, METAL, 6)
    k.ring(c - d * s * .6, s * .07, s * .15, s * .08, col, METAL, 12, UP)


def cog(k, c, r, col, n=12, hub=None):
    k.ring(c, r * .62, r * .88, .16, col, METAL, 36, UP)
    k.ring((c[0], c[1] - .02, c[2]), r * .10, r * .26, .22, hub if hub is not None else col, METAL, 18, UP)
    for i in range(n):
        a = 2 * np.pi * i / n
        d = A(np.cos(a), 0, np.sin(a))
        q = A(*c) + d * r * .94
        k.beam(q - d * r * .08, q + d * r * .08, r * .22, .15, col, METAL, up=(0, 1, 0))
    for i in range(5):
        a = 2 * np.pi * i / 5 + .3
        d = A(np.cos(a), 0, np.sin(a))
        k.beam(A(*c) + d * r * .22, A(*c) + d * r * .66, r * .15, .10, col, METAL, up=(0, 1, 0))


def koko(st, M, k):
    shell(st, tiled(st, 'wall', 'brick', K(176, 98, 66), .30, 3), tiled(st, 'floor', 'plaster', K(126, 112, 108), .34, 5), tiled(st, 'roof', 'plank', K(108, 76, 62), .3, 7), K(96, 88, 92), OX, k)
    # the roller door behind him, half up, light under it
    for i in range(15):
        k.box((.15, 2.88, 1.25 + i * .165), (1.62, .05, .078), K(212, 146, 56) if i % 5 else K(150, 96, 44), METAL, 0, .005, vary=.05)
    for x in (-1.60, 1.90):
        k.box((x, 2.82, 1.95), (.13, .16, 1.95), STEEL * 1.3, METAL, 2)
    k.box((.15, 2.76, 3.82), (1.95, .26, .24), STEEL * 1.3, METAL, 0, .006)
    dusk = picture(st, 'glow_yard', lambda u, v: mix(np.broadcast_to(K(255, 186, 96), (len(u), 3)), K(206, 84, 62), smooth(.1, 1, v)) * (1 - .75 * ((np.abs(np.mod(u * 5, 1) - .5) < .16 + .1 * np.sin(np.floor(u * 5) * 9)) & (v < .35 + .25 * np.sin(np.floor(u * 5) * 5))))[:, None], 256, 128)
    quad(st, 'Yard', dusk, (.15, 2.90, .60), 3.3, 1.2)
    # cogs above, hung up like trophies
    cog(k, (.15, 2.62, 2.45), .86, BRASS, 14, OX)
    cog(k, (1.42, 2.66, 3.22), .46, STEEL * 1.7, 10, BRASS)
    cog(k, (-1.02, 2.66, 3.25), .40, OX * 1.1, 9, BRASS)
    # tool board
    k.box((-3.35, 2.90, 2.45), (1.45, .05, .85), K(74, 98, 108), WOOD, 0)
    for i, (s, a) in enumerate(((.62, 8), (.52, -6), (.44, 10), (.36, -12))):
        wrench(k, (-4.45 + i * .42, 2.80, 2.55), s, (STEEL * 2.0, BRASS, STEEL * 1.8, OX * 1.3)[i], a)
    for i in range(3):                                                      # hammers and screwdrivers
        x = -2.80 + i * .33
        k.tube((x, 2.80, 2.10), (x, 2.80, 2.62), .035, K(150, 96, 58), WOOD, 7)
        if i % 2:
            k.tube((x, 2.80, 2.62), (x, 2.80, 3.02), .02, STEEL * 2, METAL, 6)
        else:
            k.tube((x - .17, 2.80, 2.72), (x + .17, 2.80, 2.72), .075, STEEL * 1.8, METAL, 8)
    # bench with one of his blasters on it
    k.at((-3.1, 2.25, 0))
    k.box((0, 0, .92), (1.55, .42, .06), K(158, 104, 64), WOOD, 0)
    for x in (-1.4, 1.4):
        for y in (-.32, .32):
            k.box((x, y, .44), (.07, .07, .44), K(128, 84, 56), WOOD, 2)
    k.box((-.75, .02, .45), (.55, .36, .40), OX * 1.1, METAL, 0, .006)
    for z in (.22, .46, .70):
        k.box((-.75, -.36, z), (.50, .03, .105), OX * 1.25, METAL, 0, .004)
        k.tube((-.95, -.42, z), (-.55, -.42, z), .02, BRASS, METAL, 6)
    k.tube((.05, -.05, 1.20), (.85, -.05, 1.20), .17, K(212, 146, 56), METAL, 14)
    k.tube((.85, -.05, 1.20), (1.12, -.05, 1.20), .22, STEEL * 1.5, METAL, 14, .25)
    k.tube((-.10, -.05, 1.20), (.05, -.05, 1.20), .12, STEEL * 1.4, METAL, 12)
    k.box((.32, -.05, 1.02), (.06, .06, .14), K(96, 62, 46), WOOD, 2)
    k.tube((-1.2, 0, .98), (-1.2, 0, 1.22), .11, BRASS, METAL, 12)
    k.at()
    # a robot arm on a hoist, its claw open
    P = [A(-1.75, 1.35, HT - .2), A(-1.75, 1.35, 3.35), A(-2.25, 1.05, 2.70), A(-1.95, .80, 2.15)]
    k.box((-1.75, 1.35, HT - .18), (.55, .22, .10), STEEL * 1.3, METAL, 0)
    for a, b, r in zip(P, P[1:], (.045, .11, .095)):
        k.tube(a, b, r, BRASS if r > .05 else STEEL * 1.4, METAL, 10)
    for q in P[1:]:
        k.tube(q - A(0, .16, 0), q + A(0, .16, 0), .17, OX, METAL, 12)
    for a in (-1, 0, 1):
        q = P[3] + A(a * .16, -.02, -.24)
        k.tube(P[3], q, .05, STEEL * 1.7, METAL, 7)
        k.tube(q, q + A(-a * .06, 0, -.22), .045, STEEL * 1.7, METAL, 7, .012)
    # tyres, a chest on wheels, an oil drum, crates
    for i in range(3):
        k.ring((-4.35, .55 + .04 * i, .13 + i * .25), .22, .48, .23, K(52, 50, 62), CLOTH, 22)
    k.at((3.5, 1.5, 0), 20)
    k.box((0, 0, .75), (.62, .40, .60), OX * 1.2, METAL, 0, .008)
    for i in range(4):
        k.box((0, -.40, .32 + i * .28), (.56, .03, .115), OX * 1.4, METAL, 0, .004)
        k.tube((-.25, -.46, .32 + i * .28), (.25, -.46, .32 + i * .28), .022, BRASS, METAL, 6)
    for x in (-.5, .5):
        k.tube((x, -.3, .08), (x, -.2, .08), .09, DARK, METAL, 10)
    k.at()
    for x, y, c in ((2.45, 2.35, K(58, 116, 124)), (4.5, 2.2, K(212, 146, 56))):
        k.tube((x, y, 0), (x, y, 1.05), .36, c, METAL, 18)
        for z in (.05, .37, .69, 1.02):
            k.tube((x, y, z - .025), (x, y, z + .025), .385, c * .8, METAL, 18)
    crate(k, (4.3, .1, 0), .8, K(160, 110, 66), -14, OX)
    for a, b in (((-W2, 2.0, 3.9), (-.6, 1.1, 4.05)), ((-.6, 1.1, 4.05), (W2, 2.2, 3.85))):
        festoon(st, A(*a) * m, A(*b) * m, st.material('wire', K(40, 34, 40)), [M['bulb']], sag=.045, gap=.055, r=.0085)
    for x in (-3.3, 2.4):
        lampshade(st, k, M, x, .9, 3.40, OX * 1.2)
    finish(st, k)


# --- Kaiser: the bunker ----------------------------------------------------------------------------------------------------------------------------
def paw(X, Y):
    """A paw print about 1 across: under 0 inside."""
    d = np.hypot(X / 1.15, (Y + .13) / .92) - .24
    for x, y, r in ((-.33, .10, .105), (-.12, .32, .115), (.12, .32, .115), (.33, .10, .105)):
        d = np.minimum(d, np.hypot((X - x), (Y - y) / 1.25) - r)
    return d


def kaiser(st, M, k):
    OL, SAND = K(104, 116, 78), K(184, 160, 114)
    shell(st, tiled(st, 'wall', 'panel', K(142, 134, 92), .30, 3), tiled(st, 'floor', 'panel', K(112, 112, 98), .26, 5), tiled(st, 'roof', 'plaster', K(80, 80, 72), .4, 7), OL * .8, OX, k)
    # the blast door behind him
    c = (.15, 2.72, 1.80)
    k.ring(c, 1.50, 1.78, .30, STEEL * 1.4, METAL, 40, UP)
    k.tube((c[0], 2.90, c[2]), (c[0], 2.74, c[2]), 1.48, OL * 1.05, METAL, 40)
    k.ring((c[0], 2.70, c[2]), .92, 1.06, .10, OL * .75, METAL, 36, UP)
    k.ring((c[0], 2.60, c[2]), .40, .50, .09, OX * 1.2, METAL, 28, UP)
    k.tube((c[0], 2.74, c[2]), (c[0], 2.52, c[2]), .13, BRASS, METAL, 14)
    for i in range(4):
        a = np.radians(45 + i * 90)
        k.tube((c[0], 2.60, c[2]), (c[0] + .44 * np.cos(a), 2.60, c[2] + .44 * np.sin(a)), .04, OX * 1.2, METAL, 8)
    for i in range(12):
        a = np.radians(i * 30 + 15)
        q = A(c[0] + 1.64 * np.cos(a), 2.54, c[2] + 1.64 * np.sin(a))
        k.tube(q, q + A(0, -.07, 0), .07, BRASS, METAL, 8)
    haz = picture(st, 'hazard', lambda u, v: np.where((np.mod(u * 8 + v, 1) < .5)[:, None], K(236, 176, 54), K(38, 36, 40)) * (.75 + .4 * fbm(np.stack([u * 40, v * 6, 0 * u], 1), 3, 3))[:, None], 1024, 64)
    quad(st, 'Hazard', haz, (.15, 2.88, 3.86), 3.9, .22)
    # the map with its pins, the table under it
    def war(u, v):
        P_ = np.stack([u * 5.4, v * 3.2, 0 * u], 1)
        h = fbm(P_, 5, 5)
        c = np.where((h > .50)[:, None], K(196, 184, 128), K(108, 146, 150)) * (.86 + .3 * fbm(P_ * 6, 8, 3))[:, None]
        c = mix(c, K(96, 90, 62), smooth(.010, .004, np.abs(h - .50)))
        for q in (.55, .60, .65):
            c = mix(c, K(150, 132, 86), smooth(.004, .001, np.abs(h - q)) * .8)
        c = mix(c, K(70, 74, 62), ((np.mod(u * 10, 1) < .02) | (np.mod(v * 6, 1) < .03)) * .35)
        way = v - (.30 + .34 * u + .07 * np.sin(u * 11))
        c = mix(c, K(196, 48, 40), smooth(.013, .007, np.abs(way)) * (np.mod(u * 16, 1) < .62) * (np.abs(u - .5) < .34))
        for x, y in ((.16, .37), (.84, .56)):
            r = np.hypot((u - x) * 1.65, v - y)
            c = mix(c, K(196, 48, 40), smooth(.012, .006, np.abs(r - .055)))
        return c * (1 - .5 * smooth(.02, .0, np.minimum(np.minimum(u, 1 - u) * 1.65, np.minimum(v, 1 - v))))[:, None]
    quad(st, 'Map', picture(st, 'map', war, 1024, 620), (-3.35, 2.90, 2.45), 2.5, 1.52)
    k.box((-3.35, 2.95, 2.45), (1.33, .03, .84), K(112, 80, 56), WOOD, 0)
    rng = np.random.default_rng(2)
    for i in range(7):
        q = A(-3.35 + rng.uniform(-1.05, 1.05), 2.84, 2.45 + rng.uniform(-.55, .55))
        k.tube(q, q + A(0, -.05, 0), .035, (OX * 1.5, BRASS * 1.2)[i % 2], METAL, 8)
    k.at((-3.1, 2.0, 0), -6)
    k.box((0, 0, .84), (1.35, .50, .05), OL, METAL, 0)
    for s in (-1, 1):
        k.beam((s * 1.1, -.4, .02), (s * 1.1, .4, .80), .06, .06, STEEL * 1.3, METAL)
        k.beam((s * 1.1, .4, .02), (s * 1.1, -.4, .80), .06, .06, STEEL * 1.3, METAL)
    k.box((-.65, .10, 1.17), (.52, .26, .28), OL * .8, METAL, 0, .006)          # the radio
    for i in range(3):
        k.tube((-1.0 + i * .22, -.16, 1.28), (-1.0 + i * .22, -.22, 1.28), .06, BRASS, METAL, 10)
    k.tube((-1.05, .2, 1.4), (-1.25, .3, 2.7), .012, STEEL * 1.6, METAL, 5)
    k.tube((.35, -.1, .89), (.35, -.1, 1.07), .085, K(214, 206, 180), STONE, 12)
    k.box((.80, -.05, .91), (.30, .20, .02), K(222, 206, 160), CLOTH, 0, .002, R=rotz(.3))
    k.at()
    quad(st, 'Dial', M['gold'], (-3.55, 1.70, 1.13), .40, .16, -6)
    # sandbags and crates, his dish
    F = Field(A(-4.75, .35, 0) * m, A(-1.60, 1.65, 1.15) * m, .0045 if kit.QUICK else .0028, far=.02)
    for z in range(4):
        for i in range(5 - z):
            q = A(-4.35 + i * .48 + .22 * (z % 2), 1.0 + rng.uniform(-.05, .05), .14 + z * .235) * m
            a = rng.uniform(-.12, .12)
            Rz = rotz(a)
            F.add(Shape(lambda p, q=q, Rz=Rz: (((np.abs((p - q) @ Rz / (A(.27, .21, .135) * m)) ** 2.8).sum(1) ** (1 / 2.8) - 1) * .115 * m).astype(np.float32), q - .3 * m, q + .3 * m), .0014)
    bags = sculpted('Sandbags', F, 6000, SAND, e=.008, seed=5, grain=2.2, crease=.8, wet=.95)
    for q, s, a in (((3.3, 2.0, 0), .85, 8), ((4.3, 1.7, 0), .95, -12), ((3.75, 1.95, .86), .7, 20)):
        crate(k, q, s, OL * 1.05, a, STEEL * 1.4)
    k.tube((-1.72, 1.0, 0), (-1.72, 1.0, .14), .24, STEEL * 1.6, METAL, 18, .19)
    k.tube((-1.72, 1.0, .12), (-1.72, 1.0, .15), .17, K(150, 84, 56), STONE, 14)
    # the pack's flag, hung from the beam
    flag = picture(st, 'flag', lambda u, v: mix(mix(np.broadcast_to(K(122, 40, 40), (len(u), 3)) * (.82 + .3 * fbm(np.stack([u * 6, v * 5, 0 * u], 1), 3, 4))[:, None], K(224, 176, 84), np.maximum(smooth(.012, .004, paw((u - .5) * 1.9, (v - .54) * 2.6)), smooth(.02, .012, np.abs(np.minimum(np.minimum(u, 1 - u), np.minimum(v, 1 - v) * 1.4) - .07)))), K(80, 24, 30), .25 * (.5 + .5 * np.sin(u * 21))), 384, 512)
    for x in (2.95,):
        quad(st, 'Flag', flag, (x, 2.80, 2.70), 1.25, 1.75)
        k.tube((x - .75, 2.78, 3.60), (x + .75, 2.78, 3.60), .04, BRASS, METAL, 8)
    for x in (-3.3, .15, 3.4):
        lampshade(st, k, M, x, .7, 3.50, OL)
    for i in range(3):
        k.tube((-W2, 2.86, 3.62 + i * .13), (-1.9, 2.86, 3.62 + i * .13), .045, (OX, STEEL * 1.4, BRASS)[i], METAL, 8)
    finish(st, k, [bags])


# --- Grudge: behind the stage at a punk club ------------------------------------------------------------------------------------------------------------
def grudge(st, M, k):
    PK, INKK = K(240, 72, 140), K(46, 40, 58)
    shell(st, tiled(st, 'wall', 'brick', K(112, 72, 104), .30, 3), tiled(st, 'floor', 'plank', K(104, 78, 82), .30, 5), tiled(st, 'roof', 'plaster', K(56, 46, 70), .4, 7), K(74, 66, 92), K(150, 46, 88), k)
    # three claw marks sprayed across the bricks behind her, lit pink
    def claws(u, v):
        X, Y = (u - .5) * 3.4, (v - .5) * 3.0
        P_ = np.stack([X * 3, Y * 3, 0 * X], 1)
        n = fbm(P_ * 3, 4, 4)
        r = np.floor(Y * 6.4)
        bx, by = np.mod(X * 2.6 + .5 * np.mod(r, 2), 1), np.mod(Y * 6.4, 1)
        br = (np.minimum(bx, 1 - bx) / 2.6 < .012) | (np.minimum(by, 1 - by) / 6.4 < .012)
        c = K(112, 72, 104) * (.72 + .5 * n + .16 * np.sin(np.floor(X * 2.6 + .5 * np.mod(r, 2)) * 5 + r * 3))[:, None]
        q = np.hypot(X / 1.55, Y / 1.32) + .22 * (fbm(P_ * .9, 9, 4) - .5)
        c = mix(c, K(38, 26, 52), smooth(1.0, .84, q) * .92)
        for i, x0 in enumerate((-.62, .0, .62)):
            cx = x0 - .30 * Y + .16 * np.sin(Y * 1.6 + i)
            w = .16 * np.clip(1 - np.abs(Y / (1.12 - .12 * abs(i - 1))) ** 2.2, 0, 1) + .05 * (n - .5)
            d = np.abs(X - cx) - w
            c = mix(c, PK, smooth(.03, -.01, d) * (w > .03))
            c = mix(c, K(255, 196, 220), smooth(-.045, -.075, d) * .8)
            drip = (np.abs(X - cx - .05) < .018 + .01 * n) & (Y < -.75) & (Y > -1.25 - .2 * i % .3)
            c = mix(c, PK, drip * 1.0)
        return mix(c, c * .45, br * .8)
    quad(st, 'Claws', picture(st, 'claws', claws, 1024, 900), (.15, 2.985, 1.98), 3.5, 3.1)
    neon = [A(.15 - 1.9, 2.80, .5), A(.15 - 1.9, 2.80, 3.72), A(.15 + 1.9, 2.80, 3.72), A(.15 + 1.9, 2.80, .5)]
    for a, b in zip(neon, neon[1:]):
        cord(st, 'Neon', M['cyan'], [A(*a) * m, (A(*a) + b) * m / 2, A(*b) * m], .032 * m)
        k.beam(a + A(0, .08, 0), b + A(0, .08, 0), .15, .06, INKK, METAL)
    # amps stacked up
    cloth = picture(st, 'grille', lambda u, v: K(66, 60, 78) * (.55 + .5 * ((np.mod(u * 26, 1) < .55) & (np.mod(v * 26, 1) < .55)) + .3 * fbm(np.stack([u * 5, v * 5, 0 * u], 1), 3, 3))[:, None], 256, 256)

    def amp(c, w, h, a, col, cones):
        k.at(c, a)
        k.box((0, 0, h / 2), (w / 2, .34, h / 2), INKK * 1.25, CLOTH, 2, .008)
        k.box((0, -.33, h - .13), (w / 2 - .05, .035, .09), col, METAL, 0, .003)
        for i in range(5):
            k.tube((-w * .32 + i * w * .16, -.36, h - .13), (-w * .32 + i * w * .16, -.41, h - .13), .032, BRASS, METAL, 8)
        R = rotz(np.radians(a))
        quad(st, 'Grilles', cloth, A(*c) + R @ A(0, -.345, (h - .24) / 2 + .02), w - .12, h - .32, a)
        for x, z, r in cones:
            k.ring((x, -.36, z), r * .82, r, .05, STEEL * 1.4, METAL, 24, UP)
            k.tube((x, -.34, z), (x, -.40, z), r * .80, INKK * .9, CLOTH, 22, r * .25)
        for x in (-1, 1):
            for z in (.05, h - .05):
                k.box((x * (w / 2 - .04), -.32, z), (.055, .05, .055), BRASS, METAL, 0, .003)
        k.at()
    C4 = lambda r, z, d=.31: [(x, z + y, r) for x in (-d, d) for y in (-d, d)]
    amp((-2.75, 2.35, 0), 1.45, 1.55, -8, PK * .9, C4(.27, .66))
    amp((-2.70, 2.38, 1.55), 1.35, 1.25, -8, PK * .9, C4(.23, .50, .27))
    amp((-4.15, 2.15, 0), 1.25, 1.35, -20, BRASS, [(0, .58, .46)])
    amp((3.2, 2.35, 0), 1.45, 1.55, 10, PK * .9, C4(.27, .66))
    # the boiler, its fire showing
    x, y = 4.45, 1.2
    k.tube((x, y, .15), (x, y, 2.3), .62, K(140, 74, 60), METAL, 24)
    k.tube((x, y, 2.3), (x, y, 2.55), .62, K(140, 74, 60), METAL, 24, .28)
    for z in (.30, 1.2, 2.15):
        k.tube((x, y, z - .05), (x, y, z + .05), .66, BRASS, METAL, 24)
    k.tube((x, y, 2.5), (x, y, HT), .16, STEEL * 1.3, METAL, 12)
    quad(st, 'Fire', M['fire'], (x - .45, y - .46, .72), .46, .36, -45)
    # punching bag on a chain, taped up; its bench; a guitar on a stand
    k.tube((-1.72, 1.15, 3.05), (-1.72, 1.15, HT), .022, STEEL * 1.7, METAL, 6)
    k.tube((-1.72, 1.15, 1.72), (-1.72, 1.15, 2.95), .27, K(158, 50, 60), CLOTH, 18)
    k.tube((-1.72, 1.15, 2.95), (-1.72, 1.15, 3.07), .27, DARK, CLOTH, 18, .08)
    for z in (2.02, 2.30, 2.36):
        k.tube((-1.72, 1.15, z), (-1.72, 1.15, z + .10), .285, K(206, 200, 208), CLOTH, 18)
    g = A(-4.45, .75, 0)
    k.tube(g + A(0, 0, .05), g + A(.05, .2, .9), .03, STEEL * 1.6, METAL, 6)
    body = [(-.30, 0), (.0, .10), (.30, .0), (.24, .38), (.42, .86), (.10, .56), (-.10, .56), (-.42, .86), (-.24, .38)]
    k.at(g + A(0, -.05, .34), 24)
    k.slab([(a * m, b * m) for a, b in body], -.045 * m, .045 * m, PK, METAL, .004) if False else None
    for a, b in (((-.02, 0, .10), (-.34, 0, .62)), ((.02, 0, .10), (.34, 0, .62)), ((-.18, 0, .02), (.18, 0, .02))):
        k.beam(a, b, .24, .09, PK, METAL, up=(0, 1, 0))
    k.beam((0, -.05, .1), (0, -.05, 1.42), .075, .05, K(96, 62, 58), WOOD, up=(0, 1, 0))
    k.beam((0, -.05, 1.42), (.07, -.05, 1.68), .13, .05, INKK, WOOD, up=(0, 1, 0))
    k.at()
    # posters
    def bill(i):
        def f(u, v):
            base, ink = ((K(236, 196, 70), INKK), (K(230, 226, 220), K(200, 40, 90)), (K(70, 180, 190), INKK))[i]
            c = base * (.82 + .3 * fbm(np.stack([u * 8, v * 8, 0 * u + i], 1), 3, 4))[:, None]
            X, Y = (u - .5) * 2, (v - .58) * 2.8
            a = np.arctan2(Y, X)
            if i == 0:
                d = np.hypot(X, Y) - .42 - .22 * (np.abs(np.mod(a / (2 * np.pi) * 9, 1) - .5) * 2)
            elif i == 1:
                d = np.minimum(np.hypot(X, (Y - .1)) - .46, np.maximum(np.abs(X) - .26, np.abs(Y + .42) - .22))
                d = np.maximum(d, -(np.hypot(np.abs(X) - .19, Y - .05) - .13))
            else:
                d = np.abs(Y - .8 * X) - .2 + .18 * np.sin(X * 14)
            c = mix(c, ink, smooth(.02, -.01, d))
            for q in (.10, .17):
                c = mix(c, ink, (np.abs(v - q) < .022) & (np.abs(u - .5) < .38) & (np.mod(u * 13 + q * 40, 1) < .8))
            return mix(c, c * .5, smooth(.03, .0, np.minimum(np.minimum(u, 1 - u), np.minimum(v, 1 - v))) * .7)
        return f
    for i, (x, z, w) in enumerate(((-4.45, 3.05, .95), (2.62, 2.75, .9), (3.72, 2.95, 1.0))):
        quad(st, 'Bills', picture(st, f'bill{i}', bill(i), 256, 340), (x, 2.975, z), w, w * 1.32)
    for x in (-3.2, 3.3):
        lampshade(st, k, M, x, .8, 3.50, K(150, 46, 88), warm='fire')
    for a, b in (((-2.0, 1.9, .03), (-.9, .9, .03)), ((-.9, .9, .03), (.9, 1.6, .03)), ((.9, 1.6, .03), (2.6, 1.9, .03))):
        k.tube(a, b, .03, INKK, CLOTH, 6)
    finish(st, k)


# --- Echo: the belfry --------------------------------------------------------------------------------------------------------------------------------
def echo(st, M, k):
    V_ = K(104, 84, 140)
    shell(st, tiled(st, 'wall', 'plank', V_, .32, 3), tiled(st, 'floor', 'plank', K(120, 88, 92), .30, 5), tiled(st, 'roof', 'plank', K(70, 54, 86), .3, 7), K(96, 66, 82), K(74, 52, 76), k)
    # a great round window, the moon and the town below in it
    c = (.15, 2.80, 2.20)

    def night(u, v):
        X, Y = u * 2 - 1, v * 2 - 1
        t = np.clip((Y + 1) / 2, 0, 1)
        c = mix(np.broadcast_to(K(122, 78, 156), (len(u), 3)), K(26, 26, 78), smooth(.1, .95, t))
        w = fbm(np.stack([X * 2.0, Y * 7, 0 * X], 1), 5, 4)
        c = mix(c, K(190, 128, 186), smooth(.55, .75, w) * .5)
        s = noise(np.stack([X * 90, Y * 90, 0 * X], 1), 3)
        c = mix(c, K(240, 236, 255), smooth(.90, .96, s) * (Y > -.2))
        r = np.hypot(X - .30, Y - .34)
        c = c + (.42 * np.exp(-(r / .42) ** 2))[:, None] * K(210, 190, 255)
        c = mix(c, K(250, 240, 214) * (.86 + .22 * fbm(np.stack([X * 6, Y * 6, 0 * X], 1), 8, 3))[:, None], smooth(.345, .335, r))
        for i, (n, h, col) in enumerate(((7, -.42, K(62, 46, 108)), (10, -.62, K(34, 28, 72)))):
            f = np.floor(X * n + i * .4)
            top = h + .22 * np.sin(f * 12.9 + i) + .16 * np.clip(1 - np.abs(np.mod(X * n + i * .4, 1) - .5) * 2.6, 0, 1) * (np.mod(f, 2) == 0)
            c = np.where((Y < top)[:, None], col, c)
            lit = (np.mod(X * n * 3, 1) < .5) & (np.mod(Y * 13, 1) < .5) & (np.mod(np.sin(np.floor(X * n * 3) * 127.1 + np.floor(Y * 13) * 311.7) * 43758.5, 1) > .62) & (Y < top - .06)
            c = np.where(lit[:, None], K(255, 204, 116), c)
        return c
    disk(st, 'Moon', picture(st, 'glow_night', night, 1024, 1024), (c[0], c[1] + .10, c[2]), 1.56, 56)
    k.ring(c, 1.48, 1.74, .26, K(126, 86, 76), WOOD, 48, UP)
    k.ring((c[0], c[1] - .12, c[2]), 1.55, 1.63, .08, BRASS, METAL, 48, UP)
    for i in range(3):
        a = np.radians(i * 60 + 30)
        d = A(np.cos(a), 0, np.sin(a)) * 1.52
        k.beam(A(*c) - d, A(*c) + d, .055, .07, K(84, 58, 70), WOOD, up=(0, 1, 0))
    k.ring((c[0], c[1] - .01, c[2]), .52, .59, .08, K(84, 58, 70), WOOD, 30, UP)
    # speakers, big ones, as tall as the room
    def speaker(x, y, z, w, h, a, cones, col):
        k.at((x, y, z), a)
        k.box((0, 0, h / 2), (w / 2, .36, h / 2), col, WOOD, 2, .008)
        k.box((0, -.355, h / 2), (w / 2 - .07, .02, h / 2 - .07), DARK * 1.5, CLOTH, 2, .004)
        R = rotz(np.radians(a))
        for cx, cz, r in cones:
            k.ring((cx, -.39, cz), r * .84, r, .07, BRASS, METAL, 26, UP)
            k.tube((cx, -.37, cz), (cx, -.41, cz), r * .82, K(58, 50, 78), CLOTH, 24, r * .34)
            k.tube((cx, -.38, cz), (cx, -.45, cz), r * .28, K(176, 96, 210), METAL, 14, r * .14)
            t = np.linspace(0, 2 * np.pi, 25)
            cord(st, 'SpeakerRings', M['cyan'], [(A(x, y, z) + R @ A(cx + r * .74 * np.cos(q), -.425, cz + r * .74 * np.sin(q))) * m for q in t], .016 * m)
        k.at()
    speaker(-2.80, 2.20, 0, 1.45, 2.35, -10, [(0, .72, .56), (0, 1.66, .38)], K(110, 74, 120))
    speaker(-2.80, 2.20, 2.35, 1.10, 1.05, -10, [(0, .52, .36)], K(140, 92, 104))
    speaker(-4.30, 1.70, 0, 1.15, 1.55, -26, [(0, .75, .44)], K(84, 66, 118))
    speaker(3.10, 2.20, 0, 1.45, 2.35, 12, [(0, .72, .56), (0, 1.66, .38)], K(110, 74, 120))
    # the bell, his perch by it, a dish, a bench
    b = Field(A(-2.42, .30, 2.55) * m, A(-1.02, 1.70, 4.05) * m, .0042 if kit.QUICK else .0024, far=.02)
    bc = A(-1.72, 1.0, 0) * m
    prof = lambda z: np.interp(z / m, [2.70, 2.78, 2.95, 3.35, 3.62, 3.75], [.56, .53, .43, .335, .24, .05]) * m
    b.add(Shape(lambda p: np.maximum((np.hypot(p[:, 0] - bc[0], p[:, 1] - bc[1]) - prof(p[:, 2])) * .85, np.maximum(2.70 * m - p[:, 2], p[:, 2] - 3.74 * m)).astype(np.float32), A(-2.4, .32, 2.6) * m, A(-1.04, 1.68, 3.9) * m))
    b.cut(Shape(lambda p: np.maximum((np.hypot(p[:, 0] - bc[0], p[:, 1] - bc[1]) - prof(p[:, 2]) + .05 * m) * .85, p[:, 2] - 3.6 * m).astype(np.float32), A(-2.4, .32, 2.5) * m, A(-1.04, 1.68, 3.7) * m), .001)

    def bellc(p, n):
        z = p[:, 2] / m
        w = fbm(p * 24, 3, 4)
        c = mix(np.broadcast_to(K(196, 136, 58), p.shape), K(84, 142, 126), smooth(.50, .66, w) * .55)
        return mix(c, K(120, 76, 40), (np.abs(z - 2.98) < .025) | (np.abs(z - 3.50) < .02))
    bell = sculpted('Bell', b, 4500, bellc, e=.006, seed=6, grain=2, wet=.40)
    k.tube((-1.72, 1.0, 3.70), (-1.72, 1.0, HT), .05, K(84, 58, 70), WOOD, 8)
    k.tube((-1.72, 1.0, 2.62), (-1.72, 1.0, 2.80), .09, STEEL * 1.4, METAL, 10)
    k.tube((-4.9, .9, 3.05), (-3.35, .9, 3.05), .05, BRASS, METAL, 10)
    for x in (-4.8, -3.45):
        k.tube((x, .9, 3.05), (x, .9, HT), .03, STEEL * 1.5, METAL, 6)
    k.at((4.35, 1.2, 0), 30)
    k.box((0, 0, .86), (.80, .42, .05), K(140, 96, 84), WOOD, 0)
    for x in (-.7, .7):
        k.box((x, 0, .42), (.05, .36, .42), K(110, 74, 74), WOOD, 2)
    k.ring((-.1, 0, 1.0), .12, .30, .06, K(176, 96, 210), METAL, 20)
    k.ring((-.1, 0, 1.0), .28, .34, .04, BRASS, METAL, 20)
    k.box((.5, .05, 1.05), (.18, .16, .15), STEEL * 1.4, METAL, 0)
    k.at()
    k.tube((2.2, 1.5, 0), (2.2, 1.5, 1.1), .045, STEEL * 1.4, METAL, 8)
    for x in (-3.6, 2.4):
        lampshade(st, k, M, x, .7, 3.35, K(130, 78, 160))
    for a, b_ in (((-W2, 2.6, 3.95), (-1.5, 2.3, 4.05)), ((1.8, 2.3, 4.05), (W2, 2.6, 3.95))):
        festoon(st, A(*a) * m, A(*b_) * m, st.material('wire', K(40, 34, 52)), [M['violet'], M['bulb']], sag=.05, gap=.05, r=.0085)
    finish(st, k, [bell])


# --- Master Kroakus: the dojo by the pond --------------------------------------------------------------------------------------------------------------------
def kroakus(st, M, k):
    WD, RED, BAM = K(142, 92, 60), K(168, 58, 44), K(134, 168, 78)

    def shoji(u, v):
        gx, gy = np.mod(u * 4, 1), np.mod(v * 5, 1)
        bar = (np.minimum(gx, 1 - gx) < .055) | (np.minimum(gy, 1 - gy) < .05)
        f = fbm(np.stack([u * 14, v * 14, 0 * u], 1), 3, 4)
        c = mix(np.broadcast_to(K(255, 214, 142), (len(u), 3)), K(232, 150, 84), smooth(.7, .0, v)) * (.76 + .22 * f)[:, None]
        for i in range(7):                                                  # bamboo's shadow on the paper
            q = i * .17 + .06 * np.sin(i * 5)
            c = mix(c, c * .62, smooth(.014, .008, np.abs(u - q - .05 * v)) * .8)
            for j in range(4):
                X, Y = u - q - .05 - .02 * j, v - .35 - .16 * j - .05 * (i % 3)
                c = mix(c, c * .62, smooth(.05, .0, np.abs(Y + .6 * X * (-1) ** j) / np.clip(.03 - np.abs(X) * .3, .001, 1) * .03) * (np.abs(X) < .08) * .7)
        return mix(c, K(96, 58, 40), bar * 1.0)
    paper = picture(st, 'glow_shoji', shoji, 768, 768)
    planks_ = tiled(st, 'wall', 'plank', K(150, 104, 70), .30, 3)
    shell(st, planks_, None, tiled(st, 'roof', 'plank', K(96, 64, 50), .3, 7), WD * .8, RED, k)
    # boards to the pond's edge, water to the left
    def ground(p):
        x, y = p[:, 0] / m, p[:, 1] / m
        P_ = np.stack([x, y, 0 * x], 1)
        g, w = fbm(np.stack([x * 2.6, y * 34, 0 * x], 1), 3, 3), fbm(P_ * 1.7, 5, 4)
        r = np.floor(y / .26)
        e = .5 - np.abs(np.mod(y / .26, 1) - .5)
        en = np.abs(np.mod(x + 1.7 * np.sin(r * 5.3), 2.4) - 1.2) > 1.185
        wood = K(156, 106, 70) * (.70 + .22 * np.sin(r * 12.9) * .5 + .5 * g + .2 * w)[:, None]
        wood = mix(wood, wood * .32, np.maximum(smooth(.075, .03, e), en * .9))
        d = np.hypot((x + 3.55) / 1.9, (y - .75) / 2.05) - 1 + .10 * (fbm(P_ * 1.1, 9, 3) - .5)
        deep = mix(np.broadcast_to(K(66, 150, 138), P_.shape), K(22, 72, 92), smooth(-.02, -.55, d))
        rp = np.sin((np.hypot(x + 3.0, y - .4) * 11 + 3 * w))
        deep = mix(deep, K(176, 236, 214), smooth(.90, .99, rp) * smooth(0, -.2, d) * .55 * smooth(.45, .6, fbm(P_ * 2.4, 14, 3)))
        for i in range(9):                                                  # lily pads
            h = np.random.default_rng(i + 3)
            t, q = h.uniform(0, 6.28), h.uniform(.25, .80)
            cx, cy, R = -3.55 + 1.9 * q * np.cos(t), .75 + 2.05 * q * np.sin(t), h.uniform(.15, .30)
            rr, aa = np.hypot(x - cx, y - cy), np.arctan2(y - cy, x - cx)
            cut = np.abs(np.mod(aa - t + np.pi, 2 * np.pi) - np.pi) < .28
            on = smooth(R, R - .02, rr) * ~cut
            lc = mix(np.broadcast_to(K(92, 164, 82), P_.shape), K(52, 112, 66), np.abs(np.sin(aa * 6)) * .5 * (rr / R)[:, ]) * (.85 + .3 * g)[:, None]
            deep = mix(mix(deep, deep * .55, smooth(R + .06, R, np.hypot(x - cx - .03, y - cy + .04)) * ~cut * .8), lc, on)
        c = mix(wood, deep, smooth(.0, -.02, d))
        return c, np.where(d < 0, 0, -.0022 * smooth(.075, .03, e) + .0010 * (g - .5)), np.where(d < 0, .12, .62)
    X0_, X1_ = -(W2 + .3), W2 + .3
    sheet(st, 'dojofloor', 'Floor', ground, X0_ * m, X1_ * m, -7.6 * m, 3.0 * m, 0, n=2048, h=1.0, gx=8, gy=8)
    rng = np.random.default_rng(6)
    F = Field(A(-5.6, -1.7, -.1) * m, A(-1.3, 3.05, .75) * m, .0050 if kit.QUICK else .0032, far=.02)
    for i in range(26):                                                     # stones round it
        t = i / 26 * 2 * np.pi
        q = A(-3.55 + 1.95 * np.cos(t), .75 + 2.1 * np.sin(t), .05)
        if q[0] < -5.2 or q[1] > 2.75:
            continue
        s = A(rng.uniform(.20, .32), rng.uniform(.18, .28), rng.uniform(.12, .22)) * m
        F.add(rough(Shape(lambda p, q=q * m, s=s: ((np.linalg.norm((p - q) / s, axis=1) - 1) * s.min()).astype(np.float32), q * m - s * 1.2, q * m + s * 1.2), .0028, 26, i), .003)
    moss = lambda p, n: mix(K(136, 134, 128) * np.ones_like(p), K(96, 142, 70), smooth(.25, .75, n[:, 2] + .5 * (fbm(p * 22, 5, 3) - .5)))
    stones = sculpted('Stones', F, 9000, moss, e=.010, seed=4, grain=1.6)
    # the moon gate behind him, paper lit from outside, a gong hung in it
    c = (.15, 2.72, 1.95)
    k.ring(c, 1.62, 1.92, .30, RED, WOOD, 52, UP)
    k.ring((c[0], c[1] - .15, c[2]), 1.70, 1.80, .06, BRASS, METAL, 52, UP)
    disk(st, 'Paper', paper, (c[0], c[1] + .10, c[2]), 1.64, 56)
    k.beam((-1.05, 2.45, 3.20), (1.35, 2.45, 3.20), .14, .16, WD * .75, WOOD)
    g = (.15, 2.38, 2.18)
    k.tube((g[0], g[1] + .05, g[2]), (g[0], g[1] - .04, g[2]), .80, BRASS * 1.05, METAL, 40)
    k.ring((g[0], g[1] - .02, g[2]), .74, .84, .16, BRASS * .8, METAL, 40, UP)
    k.tube((g[0], g[1], g[2]), (g[0], g[1] - .10, g[2]), .24, BRASS * 1.2, METAL, 24, .16)
    for x in (-.5, .8):
        k.tube((x, 2.42, 3.15), (x, 2.42, 2.75), .022, RED, CLOTH, 6)
    # screens either side, posts between them
    for x, w in ((-2.95, 1.65), (-4.62, 1.35), (3.05, 1.65), (4.62, 1.35)):
        quad(st, 'Paper', paper, (x, 2.93, 1.75), w - .1, 2.9)
        for s in (-1, 1):
            k.box((x + s * (w / 2 - .03), 2.90, 1.75), (.06, .08, 1.55), WD * .7, WOOD, 2)
        for z in (.26, 3.24):
            k.box((x, 2.90, z), (w / 2, .08, .06), WD * .7, WOOD, 0)
    # bamboo at the water
    def cane(x, y, h, r, lean):
        n = int(h / .42)
        for i in range(n):
            a, b = A(x + lean * i * .42, y, i * .42), A(x + lean * (i + 1) * .42, y, (i + 1) * .42)
            k.tube(a, b, r, BAM, WOOD, 8, vary=.12)
            k.tube(b - A(0, 0, .02), b + A(0, 0, .02), r * 1.18, BAM * .75, WOOD, 8)
    tips = []
    for x, y, h, l in ((-2.05, 2.45, 4.2, .02), (-1.78, 2.10, 3.7, .05), (-4.75, 2.35, 4.2, .03), (-4.35, 2.55, 4.0, -.03), (-5.0, 1.7, 3.6, .05), (2.55, 2.35, 4.2, -.03), (4.85, 1.9, 4.0, -.04)):
        cane(x, y, h, .062, l)
        tips += [(x + l * z + rng.uniform(-.1, .1), y - .06, z) for z in np.arange(1.7, h, .30)]
    P, W, N_ = [], [], []
    for q in tips:
        for _ in range(5):
            P.append(A(*q) * m); W.append(norm(A(rng.uniform(-1, 1), rng.uniform(-.8, .1), rng.uniform(-.7, .25)))); N_.append(norm(A(rng.uniform(-.3, .3), -1, rng.uniform(.2, .8))))
    tones = [K(52, 96, 54), K(80, 138, 62), K(118, 172, 78), K(160, 200, 96)]
    lm = st.material('sway_leaf', maps=[leaf_sheet('broad', tones)], cut=True)
    n = len(P)
    leaves(st, 'Leaves', lm, np.array(P), np.array(W), np.array(N_), rng.uniform(.36, .62, n) * m, rng.uniform(.10, .15, n) * m, rng.random(n), 4)
    # paper lanterns; the rack with his crescent and two knives
    lan = picture(st, 'glow_lantern', lambda u, v: mix(np.broadcast_to(K(255, 196, 104), (len(u), 3)), K(226, 92, 54), smooth(.2, .5, np.abs(v - .5))) * (.80 + .2 * np.abs(np.sin(v * 25)))[:, None], 64, 128)
    for x, y, z, r in ((-2.95, 1.35, 3.05, .27), (-3.75, 1.75, 3.35, .20), (2.45, 1.45, 3.10, .27), (3.6, 1.7, 3.30, .22)):
        for i, (r0, r1) in enumerate(((.55, .95), (.95, .95), (.95, .55))):
            drum(st, 'Lanterns', lan, (x, y, z + (i - 1.5) * r * .72), r * r0, r * .72, 16, r * r1)
        for s in (-1, 1):
            k.tube((x, y, z + s * r * 1.08 - .025), (x, y, z + s * r * 1.08 + .025), r * .58, DARK * 1.5, WOOD, 14)
        k.tube((x, y, z + r * 1.1), (x, y, HT), .012, DARK, CLOTH, 5)
    k.at((3.45, 1.75, 0), 16)
    for x in (-.75, .75):
        k.box((x, 0, .85), (.06, .07, .85), RED, WOOD, 2)
        k.box((x, 0, .05), (.09, .32, .05), RED * .8, WOOD, 1)
    for z in (.55, 1.05, 1.52):
        k.box((0, 0, z), (.82, .05, .04), RED, WOOD, 0)
    k.tube((-.95, -.12, 1.12), (.95, -.12, 1.12), .032, WD * .8, WOOD, 8)
    for i in range(26):
        a0, a1 = np.radians(196 + i * 5.7 - 1.5), np.radians(203.2 + i * 5.7)
        w = .19 * np.sin(np.pi * (i + .5) / 26) + .02
        k.beam(A(.0 + .50 * np.cos(a0), -.13, 1.72 + .50 * np.sin(a0)), A(.0 + .50 * np.cos(a1), -.13, 1.72 + .50 * np.sin(a1)), w, .04, STEEL * 2.4, METAL, up=(0, 1, 0))
    k.tube((-.5, -.12, .62), (.5, -.12, .62), .03, K(60, 110, 90), WOOD, 8)
    k.at()
    finish(st, k, [stones])


# --- Briggs: his own corner of the mine ----------------------------------------------------------------------------------------------------
def briggs(st, M, k):
    TIM, ROCK, IRON, GOLD_ = K(136, 92, 60), K(112, 90, 92), STEEL * 1.25, K(242, 178, 62)
    rng = np.random.default_rng(11)
    dirt = tiled(st, 'wall', 'plaster', K(96, 76, 78), .34, 3)
    shell(st, dirt, None, tiled(st, 'roof', 'plaster', K(66, 52, 58), .4, 7), TIM * .8, IRON, k)

    # trodden earth, gravel and gold dust in it
    def ground(p):
        x, y = p[:, 0] / m, p[:, 1] / m
        P_ = np.stack([x, y, 0 * x], 1)
        a, b, g = fbm(P_ * .9, 5, 4), fbm(P_ * 5, 6, 4), fbm(P_ * 24, 7, 3)
        c = mix(np.broadcast_to(K(124, 92, 72), P_.shape), K(84, 62, 56), smooth(.35, .65, a)) * (.66 + .40 * b + .26 * g)[:, None]
        peb = smooth(.66, .74, g)
        c = mix(c, K(150, 130, 124), peb * .65)
        c = mix(c, K(250, 196, 84), smooth(.80, .86, fbm(P_ * 31, 15, 2)) * smooth(.50, .62, a) * .9)
        return c, .012 * (b - .5) + .006 * peb, .92 - .25 * peb
    sheet(st, 'minefloor', 'Floor', ground, -(W2 + .3) * m, (W2 + .3) * m, -7.6 * m, 3.0 * m, 0, n=2048, h=1.0, gx=8, gy=8)

    # the face he's working: hacked rock right across the back, the tunnel's mouth in it
    MX, MZ = .15, 1.30                                                      # the mouth's middle; how wide and high
    F = Field(A(-5.3, 1.95, -.08) * m, A(5.3, 3.25, 4.35) * m, .0100 if kit.QUICK else .0052, far=.03)
    lo, hi = A(-5.35, 2.60, -.2) * m, A(5.35, 3.4, 4.45) * m
    hole = lambda p: (np.maximum(np.abs(p[:, 0] / m - MX) - 1.28, p[:, 2] / m - 2.72) * m)          # (nothing but the tunnel here)
    slab = Shape(lambda p: np.maximum(2.66 * m - p[:, 1], -hole(p)).astype(np.float32), lo - A(0, .7 * m, 0), hi)
    F.add(slab, .006)
    for i in range(90):                                                     # shoulders of rock standing out of it
        x, z = rng.uniform(-5.0, 5.0), rng.uniform(.0, 4.2)
        if abs(x - MX) < 1.75 and z < 3.15:
            continue
        s = A(rng.uniform(.30, .72), rng.uniform(.16, .40), rng.uniform(.26, .66)) * m
        q = A(x, 2.72, z) * m
        N_ = [norm(rng.normal(size=3)) for _ in range(13)]                   # each a block with flat sides
        F.add(Shape(lambda p, q=q, s=s, N_=N_: ((np.max([(p - q) / s @ n for n in N_] + [np.linalg.norm((p - q) / s, axis=1) - .25], axis=0) - .80) * s.min()).astype(np.float32), q - s * 1.3, q + s * 1.3), .0015)

    def face(p, n):
        q = p / m
        c = mix(np.broadcast_to(ROCK, p.shape), K(82, 64, 74), smooth(.40, .66, fbm(q * .8, 21, 4)))
        c = mix(c, K(140, 112, 98), smooth(.55, .75, fbm(q * A(.5, .5, 3.2), 23, 3)) * .6)
        v = np.abs(fbm(q * A(.75, .75, 1.1), 27, 4) - .5)                    # a seam of gold running through
        return mix(c, GOLD_, smooth(.009, .003, v) * smooth(.46, .60, fbm(q * .7, 29, 3)))
    rock = sculpted('Face', F, 20000, face, e=.014, seed=6, grain=1.1, crease=.8)
    # inside the mouth: black, then a lantern a long way down
    deep = picture(st, 'glow_deep', lambda u, v: mix(np.broadcast_to(K(24, 14, 16), (len(u), 3)), K(255, 176, 84), np.exp(-(((u - .56) / .20) ** 2 + ((v - .42) / .24) ** 2)) * .85) * (.75 + .5 * fbm(np.stack([u * 5, v * 6, 0 * u], 1), 3, 3))[:, None], 256, 256)
    quad(st, 'Mouth', deep, (MX, 2.97, 1.34), 2.60, 2.80)
    for s in (-1, 1):                                                       # the next set of timbers, further in
        k.beam((MX + s * .98, 2.80, 0), (MX + s * .88, 2.80, 2.16), .17, .17, TIM * .55, WOOD)
    k.beam((MX - 1.12, 2.80, 2.24), (MX + 1.12, 2.80, 2.24), .19, .19, TIM * .6, WOOD)
    k.box((MX, 2.86, .10), (1.34, .10, .14), K(64, 46, 42), STONE, 0, .03)
    # its timbers
    for s in (-1, 1):
        k.beam((MX + s * 1.36, 2.32, 0), (MX + s * 1.18, 2.32, 2.62), .27, .27, TIM, WOOD)
        k.beam((MX + s * 1.22, 2.24, 1.95), (MX + s * .72, 2.24, 2.60), .15, .15, TIM * .85, WOOD)
        k.box((MX + s * 1.33, 2.31, .42), (.17, .16, .05), IRON, METAL, 0)
        k.box((MX + s * 1.20, 2.31, 2.25), (.17, .16, .05), IRON, METAL, 0)
    k.beam((MX - 1.72, 2.30, 2.78), (MX + 1.72, 2.30, 2.74), .30, .30, TIM * 1.05, WOOD)
    # the sign over it: a pick and a claw crossed on a plate
    k.box((MX, 2.10, 2.80), (.62, .045, .29), IRON * .9, METAL, 0, .006)
    k.box((MX, 2.06, 2.80), (.56, .03, .23), K(150, 46, 44), METAL, 0, .004)
    for s in (-1, 1):
        k.beam((MX - s * .34, 2.01, 2.64), (MX + s * .34, 2.01, 2.96), .055, .03, BRASS * 1.2, METAL, up=(0, 1, 0))
    k.beam((MX - .42, 2.00, 2.90), (MX - .20, 2.00, 3.02), .05, .03, BRASS * 1.3, METAL, up=(0, 1, 0))
    # track out of it, round to the left of the podium
    pts = [A(MX - .10, 2.5, .05), A(MX - .35, 1.95, .05), A(MX - 1.05, 1.45, .05), A(MX - 1.95, 1.18, .05), A(MX - 3.1, 1.02, .05), A(MX - 5.6, .90, .05)]
    P = np.array([(1 - t) ** 2 * a + 2 * t * (1 - t) * b + t * t * c for a, b, c in [((pts[i - 1] + pts[i]) / 2 if i > 1 else pts[0], pts[i], (pts[i] + pts[i + 1]) / 2 if i < len(pts) - 2 else pts[-1]) for i in range(1, len(pts) - 1)] for t in np.linspace(0, 1, 8)[:-1]] + [pts[-1]])
    D = np.gradient(P, axis=0); D /= np.linalg.norm(D, axis=1)[:, None]
    Nn = np.stack([-D[:, 1], D[:, 0], 0 * D[:, 0]], 1)
    for s in (-.30, .30):
        for a, b in zip(P + Nn * s, (P + Nn * s)[1:]):
            k.beam(a, b, .055, .07, IRON * 1.3, METAL)
    L_ = np.r_[0, np.cumsum(np.linalg.norm(np.diff(P, axis=0), axis=1))]
    for t in np.arange(.15, L_[-1], .34):
        i = min(int(np.searchsorted(L_, t)), len(P) - 1)
        k.beam(P[i] - Nn[i] * .50 - A(0, 0, .035), P[i] + Nn[i] * .50 - A(0, 0, .035), .15, .05, TIM * rng.uniform(.6, .85), WOOD)
    # his cart on it, heaped with gold
    k.at((-2.95, 1.05, .10), -4)
    for s in (-1, 1):
        k.beam((-.72, s * .40, .72), (.72, s * .40, .72), .07, .82, IRON * .75, METAL, up=(0, s * -.24, 1))
        k.box((0, s * .53, 1.10), (.84, .045, .05), K(150, 72, 46), METAL, 0)
        for x in (-.48, .48):
            k.tube((x, s * .34, .20), (x, s * .45, .20), .20, IRON * 1.1, METAL, 18)
            k.tube((x, s * .44, .20), (x, s * .49, .20), .07, BRASS, METAL, 10)
        for x in (-.5, 0, .5):
            k.beam((x, s * .375, .36), (x, s * .56, 1.08), .07, .03, K(150, 72, 46), METAL, up=(0, s, 0))
        k.beam((s * .70, -.40, .72), (s * .70, .40, .72), .07, .80, IRON * .7, METAL, up=(s * -.12, 0, 1))
        k.box((s * .80, 0, 1.10), (.05, .56, .05), K(150, 72, 46), METAL, 1)
    k.box((0, 0, .34), (.78, .36, .06), IRON * .6, METAL, 0)
    k.at()
    G = Field(A(-5.2, .1, 0) * m, A(4.9, 2.5, 1.75) * m, .0090 if kit.QUICK else .0046, far=.02)

    def nugget(x, y, z, r):
        q = A(x, y, z) * m
        N_ = [norm(rng.normal(size=3)) for _ in range(16)]
        G.add(Shape(lambda p, q=q, r=r * m, N_=N_: np.maximum(np.max([(p - q) @ n for n in N_], axis=0) - r * .80, np.linalg.norm(p - q, axis=1) - r * 1.12).astype(np.float32), q - r * 1.15 * m, q + r * 1.15 * m), .002)
    for x, y, z, r in ((-3.35, 1.05, 1.18, .30), (-2.85, .95, 1.24, .34), (-2.45, 1.15, 1.17, .27), (-3.0, 1.28, 1.40, .26), (-2.62, 1.30, 1.34, .22), (-3.55, 1.22, 1.14, .20),
                       (3.42, 1.70, 1.34, .42), (-4.35, 1.95, .16, .24), (-3.95, 2.1, .12, .17), (2.15, 2.0, .15, .20), (4.55, 1.05, .13, .19)):
        nugget(x, y, z, r)
    gold = sculpted('Gold', G, 6000, lambda p, n: mix(np.broadcast_to(GOLD_, p.shape), K(255, 226, 132), smooth(.2, .8, n[:, 2]) * .7), e=.009, seed=9, grain=1.4, crease=.7, wet=.30)
    # the biggest one he ever found, on its own crate; dynamite, tools
    crate(k, (3.45, 1.75, 0), .95, TIM, 9, IRON)
    crate(k, (4.55, 1.95, 0), .85, TIM * .9, -8, IRON)
    crate(k, (4.45, 2.0, .86), .62, TIM * 1.05, 14, IRON)

    def sticks(x, y, z, a=0.0):
        k.at((x, y, z), a)
        for i, (u, w) in enumerate(((-.13, 0), (0, 0), (.13, 0), (-.065, .115), (.065, .115), (0, .23))):
            k.tube((u, -.20, .07 + w), (u, .20, .07 + w), .064, K(196, 52, 44), CLOTH, 12)
            k.tube((u, -.205, .07 + w), (u, -.215, .07 + w), .045, K(226, 200, 160), CLOTH, 10)
        k.box((0, 0, .17), (.21, .045, .17), K(214, 186, 130), CLOTH, 0, .02)
        k.tube((0, -.2, .32), (.06, -.34, .46), .012, K(230, 214, 170), CLOTH, 5)
        k.at()
    sticks(4.42, 1.80, 1.50, 12); sticks(2.55, 1.35, 0, -20); sticks(3.02, 1.02, 0, 24)
    for x, a in ((-4.80, 6), (-4.45, -5)):                                  # picks leaning on the wall
        k.beam((x, 1.75, .04), (x + .10, 2.30, 1.55), .055, .055, TIM * 1.1, WOOD)
        k.beam((x - .34, 2.20, 1.40), (x + .10, 2.30, 1.58), .08, .06, IRON * 1.5, METAL, up=(0, 1, 0))
        k.beam((x + .10, 2.30, 1.58), (x + .54, 2.34, 1.42), .08, .06, IRON * 1.5, METAL, up=(0, 1, 0))
    # crystals growing out of the rock, taking his colour
    for x, z, n, a0 in ((-4.6, 2.9, 6, .1), (-2.35, 3.30, 5, -.2), (2.55, 3.05, 6, .2), (4.75, 3.15, 5, -.1)):
        for i in range(n):
            t = a0 + (i / (n - 1) - .5) * 2.2
            L = rng.uniform(.30, .62)
            d = norm(A(np.sin(t), -.75, np.cos(t) * .8))
            o = A(x, 2.55, z)
            r = L * .17
            u = norm(np.cross(d, A(0, 0, 1))); w = np.cross(u, d)
            R0 = [o + (u * np.cos(q) + w * np.sin(q)) * r for q in np.arange(6) * np.pi / 3]
            R1 = [q_ + d * L * .72 for q_ in R0]
            V = [q_ * m for q_ in R0 + R1 + [o + d * L]]
            st.plain('Crystals', M['cyan'], V, [(j, (j + 1) % 6, 6 + (j + 1) % 6, 6 + j) for j in range(6)] + [(6 + j, 6 + (j + 1) % 6, 12) for j in range(6)])
    # miners' lanterns along a cord
    hang = [A(-4.4, 1.3, 3.42), A(-2.0, 1.7, 3.30), A(1.95, 1.7, 3.30), A(4.1, 1.3, 3.42)]
    for q in hang:
        k.tube(q + A(0, 0, .30), (q[0], q[1], HT), .014, DARK, METAL, 6)
        k.tube(q + A(0, 0, .16), q + A(0, 0, .30), .17, IRON, METAL, 16, .05)
        k.tube(q - A(0, 0, .20), q - A(0, 0, .15), .15, IRON, METAL, 16)
        for i in range(4):
            t = np.pi / 4 + i * np.pi / 2
            k.tube(q + A(.14 * np.cos(t), .14 * np.sin(t), -.16), q + A(.14 * np.cos(t), .14 * np.sin(t), .17), .012, IRON, METAL, 5)
        drum(st, 'Lamps', M['bulb'], tuple(q - A(0, 0, .14)), .10, .30, 14)
    finish(st, k, [rock, gold])


# --- Finn: a sea cave with a window onto the deep -------------------------------------------------------------------------------------------
def finn(st, M, k):
    ROCK, SAND = K(78, 134, 164), K(226, 198, 150)
    PINK, ORANGE, YEL, WHITE = K(255, 112, 150), K(255, 142, 74), K(255, 206, 84), K(240, 246, 248)
    rng = np.random.default_rng(23)
    shell(st, tiled(st, 'wall', 'plaster', K(48, 88, 116), .34, 3), None, tiled(st, 'roof', 'plaster', K(34, 62, 90), .4, 7), K(78, 112, 134), K(60, 88, 112), k)
    pools = ((-2.35, .35, 1.15, .62), (2.05, .75, .95, .50), (-.2, -2.5, 1.5, .55), (3.9, -.6, .8, .5), (-4.4, -1.0, .9, .6))

    # rippled sand, puddles standing in it, shells
    def ground(p):
        x, y = p[:, 0] / m, p[:, 1] / m
        P_ = np.stack([x, y, 0 * x], 1)
        a, b, g = fbm(P_ * .8, 5, 4), fbm(P_ * 4, 6, 4), fbm(P_ * 26, 7, 3)
        rip = .5 + .5 * np.sin((y * 9 + np.sin(x * 1.3) * 1.1 + a * 7))
        wet = np.max([smooth(1.05, .86, np.hypot((x - u) / w, (y - v) / h) + (b - .5) * .5) for u, v, w, h in pools], axis=0)
        near = np.max([smooth(1.35, .95, np.hypot((x - u) / w, (y - v) / h) + (b - .5) * .5) for u, v, w, h in pools], axis=0)
        c = mix(np.broadcast_to(SAND, P_.shape), K(196, 160, 122), smooth(.35, .7, a)) * (.80 + .16 * rip + .16 * g)[:, None]
        c = mix(c, c * .66, near)
        c = mix(c, K(56, 176, 206), wet * .85)
        return c, (.010 * rip + .004 * g) * (1 - near) - .012 * wet, .90 - .55 * near - .25 * wet
    sheet(st, 'sand', 'Floor', ground, -(W2 + .3) * m, (W2 + .3) * m, -7.6 * m, 3.0 * m, 0, n=2048, h=1.0, gx=8, gy=8)

    # the back wall: sea-worn rock, a great round window in it like a whale shark's yawn
    CX, CZ, RX, RZ = .15, 1.82, 1.72, 1.42
    F = Field(A(-5.3, 1.95, -.08) * m, A(5.3, 3.25, 4.35) * m, .0100 if kit.QUICK else .0056, far=.03)
    lo, hi = A(-5.35, 2.60, -.2) * m, A(5.35, 3.4, 4.45) * m
    out = lambda p: (np.hypot((p[:, 0] / m - CX) / RX, (p[:, 2] / m - CZ) / RZ) - 1) * RZ * m
    F.add(Shape(lambda p: np.maximum(2.68 * m - p[:, 1], -out(p)).astype(np.float32), lo - A(0, .7 * m, 0), hi), .006)
    for i in range(70):                                                     # round boulders, the sea has been at them
        x, z = rng.uniform(-5.1, 5.1), rng.uniform(0, 4.2)
        s = A(rng.uniform(.34, .80), rng.uniform(.18, .42), rng.uniform(.28, .62))
        if np.hypot((x - CX) / (RX + s[0]), (z - CZ) / (RZ + s[2])) < 1.02:
            continue
        F.add(ell(A(x, 2.74, z) * m, s * m), .012)
    n = 26
    for i in range(n):                                                      # lips round the window
        t = i * 2 * np.pi / n
        F.add(ell(A(CX + (RX + .13) * np.cos(t), 2.52, CZ + (RZ + .13) * np.sin(t)) * m, A(.26, .22, .24) * m), .014)

    def face(p, nrm):
        q = p / m
        lip = smooth(.40, .10, np.abs(np.hypot((q[:, 0] - CX) / RX, (q[:, 2] - CZ) / RZ) - 1.10) * 1.6)
        c = mix(np.broadcast_to(ROCK, p.shape), K(48, 90, 128), smooth(.40, .66, fbm(q * .9, 21, 4)))
        c = mix(c, K(112, 158, 168), smooth(.55, .78, fbm(q * A(.6, .6, 3.0), 23, 3)) * .5)
        c = mix(c, K(70, 112, 214), lip * .8)
        cell = np.stack([q[:, 0] * 3.1 + .5 * np.floor(q[:, 2] * 3.1), q[:, 2] * 3.1], 1)       # glowing spots, like his own
        d = np.linalg.norm(cell - np.floor(cell) - .5, axis=1)
        keep = np.sin(np.floor(cell[:, 0]) * 12.9 + np.floor(cell[:, 1]) * 78.2) > -.1
        return mix(c, K(96, 240, 255), smooth(.20, .13, d) * keep * smooth(2.62, 2.55, q[:, 1]) * .9)
    rock = sculpted('Face', F, 20000, face, e=.014, seed=6, grain=.7, crease=.7, wet=.45)

    # the sea outside: light falling through it, a shoal, reefs going off into blue
    def sea(u, v):
        P_ = np.stack([u * 3, v * 3, 0 * u], 1)
        c = mix(np.broadcast_to(K(12, 70, 150), (len(u), 3)), K(120, 236, 255), smooth(.15, 1.0, v + .12 * (fbm(P_, 3, 3) - .5)))
        a = (u - .62) / np.maximum(1.25 - v, .05)
        rays = smooth(.52, .80, fbm(np.stack([a * 7, 0 * a, 0 * a], 1), 9, 3)) * smooth(.1, .9, v)
        c = c + rays[:, None] * A(.34, .40, .36)
        for i, (h, col) in enumerate(((.30, K(26, 112, 186)), (.20, K(16, 78, 148)), (.11, K(10, 48, 104)))):
            e = h * (.55 + .9 * fbm(np.stack([u * (4 + 2 * i), 0 * u + i, 0 * u], 1), 12 + i, 4))
            c = mix(c, col, smooth(e + .012, e - .012, v))
        g = np.random.default_rng(4)
        for i in range(26):                                                 # fish
            x, y, s = .30 + g.normal() * .13, .60 + g.normal() * .10, g.uniform(.010, .022)
            dx, dy = (u - x) / s, (v - y) / s * 1.15
            body = np.hypot(dx / 1.5, dy / .55) < 1
            tail = (dx < -1.2) & (dx > -2.2) & (np.abs(dy) < (-dx - 1.0) * .6)
            c = mix(c, K(20, 84, 160), (body | tail) * .85)
        return c
    quad(st, 'Window', picture(st, 'glow_sea', sea, 1024, 1024), (CX, 2.99, CZ), 2 * RX + .5, 2 * RZ + .5)
    # coral: branches in pink, orange and yellow
    C = Field(A(-5.2, -.2, -.05) * m, A(5.2, 2.6, 2.6) * m, .0095 if kit.QUICK else .0052, far=.02)
    tone = []

    def coral(x, y, h, col, seed, fat=1.0):
        g = np.random.default_rng(seed)

        def grow(o, d, L, r, left):
            e = o + d * L
            C.add(cone(o * m, e * m, r * m, r * .78 * m), .012)
            if not left:
                C.add(ell(e * m, A(1, 1, 1) * r * 1.02 * m), .008)
                return
            for s in (-1, 1):
                w = norm(d + A(s * g.uniform(.45, .80), g.uniform(-.45, .25), g.uniform(.05, .35)))
                grow(e, w, L * g.uniform(.70, .90), r * .80, left - 1)
        tone.append((x, y, h, col))
        grow(A(x, y, 0), norm(A(g.uniform(-.1, .1), 0, 1)), h * .30, (.012 + .055 * h) * fat, 4)
    coral(-3.55, 1.65, 1.75, PINK, 1); coral(-4.55, 1.30, 1.25, ORANGE, 2); coral(-2.45, 2.05, .95, YEL, 3); coral(3.05, 1.85, 1.35, ORANGE, 4); coral(4.35, 1.55, 1.75, PINK, 5); coral(2.30, 2.15, .75, K(178, 128, 255), 6)
    cent = np.array([(a, b) for a, b, _, _ in tone])

    def dye(p, nrm):
        i = np.argmin(((p[:, None, :2] / m - cent) ** 2 * (1, .3)).sum(2), axis=1)
        z = p[:, 2] / m / np.array([h for _, _, h, _ in tone])[i]
        return mix(np.array([c for _, _, _, c in tone])[i], WHITE, smooth(.75, 1.15, z) * .45)
    reef = sculpted('Coral', C, 13000, dye, e=.008, seed=9, grain=.8, crease=.5, wet=.30)

    # his toys: a beach ball, a rubber ring, and a clam with the pearl he guards; the window's small round teeth
    cols = [K(240, 74, 84), WHITE, K(255, 200, 66), WHITE, K(60, 150, 240), WHITE]
    c, r = A(-1.95, 1.35, .40), .40
    turn = np.array([[1, 0, 0], [0, .80, -.60], [0, .60, .80]])
    for j, col in enumerate(cols):
        D = np.array([turn @ A(np.sin(f) * np.cos(t), np.sin(f) * np.sin(t), np.cos(f)) for t in j * np.pi / 3 + np.linspace(0, np.pi / 3, 7) for f in np.linspace(0, np.pi, 19)])
        Fq = [t for a in range(6) for b in range(18) for i in (a * 19 + b,) for t in ((i, i + 1, i + 20), (i, i + 20, i + 19))]
        st.add('Ball', st.material(f'toy_{j}', tuple(col)), (c + D * r) * m, D, np.zeros((len(D), 2)), Fq)
    T = Field(A(-3.7, .3, -.05) * m, A(4.5, 2.75, 3.6) * m, .0095 if kit.QUICK else .0050, far=.02)
    tilt = np.array([[1, 0, 0], [0, .42, .91], [0, -.91, .42]])
    hub, big, thin = A(-2.95, .95, .50), .40, .135

    def tube_(p):
        q = (p / m - hub) @ tilt
        return ((np.hypot(np.hypot(q[:, 0], q[:, 1]) - big, q[:, 2]) - thin) * m).astype(np.float32)
    T.add(Shape(tube_, (hub - .56) * m, (hub + .56) * m), 0)
    for i in range(30):
        t = np.pi * (i % 15 + .5) / 15 * .84 + .08 * np.pi + (np.pi if i > 14 else 0)
        o, w = A(CX + (RX + .02) * np.cos(t), 2.44, CZ + (RZ + .02) * np.sin(t)), norm(A(-np.cos(t) * .55, -.10, -np.sin(t)))
        T.add(cone(o * m, (o + w * .26) * m, .112 * m, .044 * m), 0)
    for lift in (0, 1):                                                      # the clam's two halves
        a = np.radians(-62 if lift else 4)
        ax = np.array([[1, 0, 0], [0, np.cos(a), -np.sin(a)], [0, np.sin(a), np.cos(a)]])
        hinge = A(3.50, 1.40, .20)

        def half(p, ax=ax, up=lift):
            q = (p / m - hinge) @ ax                                         # its own axes: y back to the hinge, z out of the shell
            t = np.arctan2(q[:, 0], -q[:, 1])
            R_ = np.hypot(q[:, 0] / .62, (q[:, 1] + .40) / .46)
            dish = q[:, 2] * (-1 if up else 1) + .22 * (1 - np.clip(R_, 0, 1.3) ** 2) + .022 * np.cos(t * 16) * np.clip(R_, 0, 1)
            return (np.maximum(np.abs(dish) - .075, (R_ - 1) * .46) * .7 * m).astype(np.float32)
        T.add(Shape(half, (hinge - 1.0) * m, (hinge + 1.0) * m), .006)
    pearl = A(3.50, .98, .22)
    T.add(ell(pearl * m, A(.15, .15, .15) * m), 0)

    def paint(p, nrm):
        q = p / m
        w = (q - hub) @ tilt
        c = np.broadcast_to(WHITE, p.shape)
        c = mix(c, K(255, 88, 78), ((np.abs(q[:, 0] - hub[0]) < .7) & (np.floor(np.arctan2(w[:, 1], w[:, 0]) / (np.pi / 4)) % 2 == 0) & (q[:, 1] < 1.9)).astype(float))
        clam = (np.hypot(q[:, 0] - 3.5, q[:, 1] - 1.1) < 1.0) & (np.linalg.norm(q - pearl, axis=1) > .17)
        return mix(c, mix(np.broadcast_to(K(186, 140, 226), p.shape), K(255, 214, 230), smooth(-.2, .5, nrm[:, 2] * .5 - nrm[:, 1] * .6)), clam.astype(float))
    toys = sculpted('Toys', T, 11000, paint, e=.007, seed=13, grain=.25, crease=.5, wet=.55)
    # kelp up the corners, bubbles, jellyfish for lamps
    tones = [K(26, 92, 74), K(40, 128, 88), K(92, 168, 92), K(150, 196, 96)]
    lm = st.material('sway_leaf', maps=[leaf_sheet('broad', tones)], cut=True)
    P, W, N_ = [], [], []
    for x, y, h in ((-4.95, 2.0, 3.9), (-4.60, 2.25, 3.3), (-2.05, 2.35, 1.5), (4.95, 1.9, 3.9), (4.60, 2.3, 3.2), (2.65, 2.4, 1.6), (-3.9, 2.35, 2.5)):
        for z in np.arange(.05, h, .13):
            q = A(x + .13 * np.sin(z * 2.1 + x), y, z)
            for s in (-1, 1):
                P.append(q * m); W.append(norm(A(s * .55, -.25, .85))); N_.append(norm(A(rng.uniform(-.3, .3), -1, .25)))
    leaves(st, 'Kelp', lm, np.array(P), np.array(W), np.array(N_), rng.uniform(.40, .62, len(P)) * m, rng.uniform(.10, .15, len(P)) * m, rng.random(len(P)), 4)
    jelly = picture(st, 'glow_jelly', lambda u, v: mix(np.broadcast_to(K(120, 244, 255), (len(u), 3)), K(255, 150, 226), smooth(.45, 0, v)) * (.72 + .28 * np.abs(np.sin(u * 25)))[:, None], 128, 64)
    for x, y, z, r in ((-2.75, 1.35, 3.10, .30), (-3.85, 1.75, 3.45, .21), (2.35, 1.45, 3.15, .28), (3.55, 1.7, 3.40, .22), (-1.55, 2.0, 3.70, .15)):
        t = np.linspace(0, np.pi / 2, 6)
        for a, b in zip(t, t[1:]):
            drum(st, 'Lamps', jelly, (x, y, z + r * .8 * np.sin(a)), r * np.cos(a), r * .8 * (np.sin(b) - np.sin(a)), 20, r * max(np.cos(b), .02))
        for i in range(7):
            q = A(x + r * .7 * np.cos(i * .9), y + r * .7 * np.sin(i * .9), z)
            for j in range(4):
                e = q + A(.05 * np.sin(j * 1.7 + i), 0, -r * .42)
                k.tube(q, e, .016 - .003 * j, K(255, 176, 230), CLOTH, 5)
                q = e
    bub = st.material('glass_bubble', (.75, 1, 1), alpha=.28)
    for i in range(26):
        s = rng.choice((-1, 1))
        disk(st, 'Bubbles', bub, (s * rng.uniform(1.3, 4.6), rng.uniform(.6, 2.2), rng.uniform(.6, 3.8)), rng.uniform(.03, .085), 14)
    finish(st, k, [rock, reef, toys])



# --- Jackpot: the back room of his casino -----------------------------------------------------------------------------------------------------
def jackpot(st, M, k):
    WINE, GOLD_, RED, INK, FELT, CREAM = K(104, 26, 50), K(240, 178, 58), K(188, 30, 50), K(34, 26, 44), K(24, 104, 66), K(248, 236, 208)
    rng = np.random.default_rng(52)
    shell(st, tiled(st, 'wall', 'plaster', K(84, 26, 46), .34, 3), None, tiled(st, 'roof', 'plaster', K(48, 22, 40), .4, 7), GOLD_ * .82, INK, k)

    # a deep carpet: gold lozenges, a spade or a diamond in each
    def carpet(p):
        x, y = p[:, 0] / m, p[:, 1] / m
        P_ = np.stack([x, y, 0 * x], 1)
        u, v = (x + y) / 1.5, (x - y) / 1.5
        fu, fv = np.abs(u - np.floor(u) - .5), np.abs(v - np.floor(v) - .5)
        edge = np.minimum(.5 - fu, .5 - fv)
        cx, cy = ((u - np.floor(u) - .5) + (v - np.floor(v) - .5)) * .75, ((u - np.floor(u) - .5) - (v - np.floor(v) - .5)) * .75
        odd = (np.floor(u) + np.floor(v)) % 2 > .5
        dia = np.abs(cx) / .15 + np.abs(cy) / .22 - 1
        leaf = np.minimum(np.minimum(np.hypot(np.abs(cx) - .085, cy + .045) / .10, np.abs(cx) / np.maximum(.17 * (1 - (cy + .02) / .24), 1e-3) + (cy < -.04) * 9 + (cy > .22) * 9), np.abs(cx) / .035 + (np.abs(cy + .14) > .09) * 9) - 1
        c = mix(np.broadcast_to(K(98, 22, 46), P_.shape), K(66, 16, 40), smooth(.3, .7, fbm(P_ * .7, 4, 3)))
        c = mix(c, K(206, 146, 52), smooth(.030, .020, edge))
        c = mix(c, np.where(odd[:, None], K(214, 150, 54), K(28, 92, 62)), smooth(.06, -.02, np.where(odd, dia, leaf)))
        nap = fbm(P_ * 40, 9, 3)
        return c * (.80 + .36 * nap)[:, None], .003 * nap, np.full(len(p), .96)
    sheet(st, 'carpet', 'Floor', carpet, -(W2 + .3) * m, (W2 + .3) * m, -7.6 * m, 3.0 * m, 0, n=2048, h=1.0, gx=8, gy=8)

    # velvet right across the back, gathered up under a gold rail
    def velvet(u, v):
        f = np.sin(u * 2 * np.pi * 23 + .5 * np.sin(v * 5 + u * 31))
        return mix(np.broadcast_to(K(70, 12, 34), (len(u), 3)), K(188, 34, 62), smooth(-.9, 1, f)) * (.62 + .50 * v)[:, None]
    quad(st, 'Curtain', picture(st, 'curtain', velvet, 1024, 512), (0, 2.90, 2.10), 10.4, 4.1)
    k.box((0, 2.80, 3.78), (W2, .14, .10), GOLD_, METAL, 0, .01)
    for x in np.linspace(-4.8, 4.8, 13):                                    # swags
        for a, b in zip(np.linspace(-.40, .40, 9), np.linspace(-.40, .40, 9)[1:]):
            z = lambda q: 3.42 + 1.4 * q * q
            k.tube((x + a, 2.74, z(a)), (x + b, 2.74, z(b)), .055, GOLD_ * .92, CLOTH, 8)
        k.tube((x + .40, 2.74, 3.66), (x + .40, 2.74, 3.30), .075, GOLD_, CLOTH, 10, .035)

    # the wheel on the wall behind him
    WX, WZ, n = .10, 2.02, 26
    y0 = 2.62
    disc = lambda r0, r1, y, a0, a1, col, seg=3: [k.beam((WX + (r0 + r1) / 2 * np.cos(a), y, WZ + (r0 + r1) / 2 * np.sin(a)), (WX + (r0 + r1) / 2 * np.cos(b), y, WZ + (r0 + r1) / 2 * np.sin(b)), .10, r1 - r0, col, METAL, up=(np.cos((a + b) / 2), 0, np.sin((a + b) / 2)))
                                                   for a, b in zip(np.linspace(a0, a1, seg + 1), np.linspace(a0, a1, seg + 1)[1:])]
    k.tube((WX, y0 + .16, WZ), (WX, y0 + .02, WZ), 1.50, WINE * .9, WOOD, 56)
    for i in range(n):
        a = 2 * np.pi * i / n
        disc(1.02, 1.40, y0 - .02, a, a + 2 * np.pi / n, FELT if i == 0 else RED if i % 2 else INK, 2)
        k.beam((WX + 1.02 * np.cos(a), y0 - .08, WZ + 1.02 * np.sin(a)), (WX + 1.40 * np.cos(a), y0 - .08, WZ + 1.40 * np.sin(a)), .025, .05, GOLD_, METAL, up=(0, 1, 0))
    disc(1.40, 1.58, y0 - .05, 0, 2 * np.pi, GOLD_, 52)
    disc(.94, 1.03, y0 - .05, 0, 2 * np.pi, GOLD_, 40)
    for a in np.arange(8) * np.pi / 4 + .2:
        k.beam((WX + .2 * np.cos(a), y0 - .06, WZ + .2 * np.sin(a)), (WX + .96 * np.cos(a), y0 - .06, WZ + .96 * np.sin(a)), .06, .07, GOLD_ * 1.05, METAL, up=(0, 1, 0))
    k.tube((WX, y0, WZ), (WX, y0 - .26, WZ), .34, GOLD_, METAL, 24, .16)

    def bulb(x, y, z, r=.05):
        t = np.arange(8) * np.pi / 4
        V = [A(x + r * np.cos(q), y, z + r * np.sin(q)) * m for q in t] + [A(x + r * .6 * np.cos(q), y - r * .8, z + r * .6 * np.sin(q)) * m for q in t]
        st.plain('Bulbs', M['bulb'] if 'bulb' in M else M['warm'], V, [(j, (j + 1) % 8, 8 + (j + 1) % 8, 8 + j) for j in range(8)] + [tuple(range(8, 16))])
    for a in np.arange(26) * 2 * np.pi / 26:
        bulb(WX + 1.49 * np.cos(a), y0 - .11, WZ + 1.49 * np.sin(a))

    # his slot machines, three pictures to a row
    def reels(u, v):
        gx, gy = u * 3, v * 3
        i, j = np.minimum(gx.astype(int), 2), np.minimum(gy.astype(int), 2)
        x, y = gx - i - .5, gy - j - .5
        c = np.broadcast_to(CREAM, (len(u), 3)).copy()
        c *= (1 - .55 * smooth(.40, .50, np.maximum(np.abs(x), np.abs(y))))[:, None]
        kind = np.where(j == 1, 0, (i * 2 + j + 1) % 3)
        seven = ((np.abs(y - .22) < .07) & (np.abs(x) < .24)) | ((np.abs(x - .12 - (y - .1) * .55) < .085) & (y < .25) & (y > -.30))
        diam = np.abs(x) / .22 + np.abs(y) / .31 < 1
        coin = np.hypot(x, y) < .25
        for kk, shape, col in ((0, seven, RED), (1, diam, K(30, 128, 84)), (2, coin, GOLD_)):
            c[(kind == kk) & shape] = col
        return c

    def machine(x, y, a, s=1.0, body=RED):
        k.at((x, y, 0), -a)
        k.box((0, 0, .50 * s), (.56 * s, .42 * s, .50 * s), body * .8, METAL, 2, .006)
        k.box((0, .04 * s, 1.42 * s), (.52 * s, .36 * s, .44 * s), body, METAL, 2, .006)
        k.box((0, -.18 * s, .98 * s), (.60 * s, .34 * s, .05 * s), GOLD_, METAL, 0, .01)
        k.box((0, -.34 * s, 1.42 * s), (.47 * s, .03 * s, .39 * s), GOLD_, METAL, 0, .006)
        k.box((0, -.44 * s, .42 * s), (.34 * s, .06 * s, .09 * s), INK, METAL, 0, .01)
        k.tube((0, .38 * s, 1.86 * s), (0, -.32 * s, 1.86 * s), .52 * s, body, METAL, 36)
        k.tube((0, -.32 * s, 1.86 * s), (0, -.36 * s, 1.86 * s), .47 * s, GOLD_, METAL, 36)
        k.tube((0, -.36 * s, 2.03 * s), (0, -.38 * s, 2.03 * s), .25 * s, K(120, 20, 40), METAL, 36)
        k.beam((-.13 * s, -.40 * s, 2.15 * s), (.13 * s, -.40 * s, 2.15 * s), .03, .065 * s, GOLD_ * 1.1, METAL, up=(0, 0, 1))
        k.beam((.10 * s, -.40 * s, 2.13 * s), (-.05 * s, -.40 * s, 1.86 * s), .065 * s, .03, GOLD_ * 1.1, METAL, up=(0, 1, 0))
        k.tube((.56 * s, 0, 1.15 * s), (.70 * s, 0, 1.15 * s), .07 * s, GOLD_, METAL, 14)
        k.tube((.68 * s, 0, 1.15 * s), (.72 * s, -.05 * s, 1.78 * s), .028 * s, STEEL * 1.4, METAL, 8)
        k.ball((.72 * s, -.05 * s, 1.84 * s), .085 * s, RED, METAL) if hasattr(k, 'ball') else k.tube((.72 * s, -.05 * s, 1.77 * s), (.72 * s, -.05 * s, 1.92 * s), .085 * s, RED, METAL, 14, .05 * s)
        k.at()
        t = np.radians(a)
        c = lambda u, v, w: (x + u * np.cos(t) - v * np.sin(t), y + u * np.sin(t) + v * np.cos(t), w)
        quad(st, 'Reels', M['reels'], c(0, -.378 * s, 1.42 * s), .82 * s, .66 * s, -a)
        for q in np.linspace(-1, 1, 6):
            bulb(*c(q * .50 * s, -.36 * s, (1.86 + .50 * np.sqrt(max(0, 1 - q * q))) * s), .035 * s)
    M['reels'] = picture(st, 'glow_reels', reels, 512, 512)
    machine(-2.55, 1.75, 16, 1.18)
    machine(-3.95, 1.25, 28, 1.05, FELT)
    machine(3.35, 1.80, -16, 1.12, K(116, 52, 150))

    # stools before them
    for x, y in ((-2.25, .55), (-3.30, .15)):
        k.tube((x, y, 0), (x, y, .05), .24, GOLD_, METAL, 20)
        k.tube((x, y, .05), (x, y, .58), .045, STEEL * 1.4, METAL, 10)
        k.tube((x, y, .58), (x, y, .72), .27, RED, CLOTH, 22, .24)

    # chips in stacks, and coins come out all over the floor
    def chips(x, y, h, cols, r=.17):
        for i in range(h):
            dx, dy = rng.uniform(-.018, .018, 2)
            c, z = cols[i % len(cols)], i * .058
            k.tube((x + dx, y + dy, z), (x + dx, y + dy, z + .054), r, c, METAL, 22)
            for a in np.arange(6) * np.pi / 3 + rng.uniform(0, 1):
                k.box((x + dx + r * .93 * np.cos(a), y + dy + r * .93 * np.sin(a), z + .027), (.028, .028, .0275), CREAM, METAL, 2, 0)
    for x, y, h, c in ((-1.55, 1.55, 9, (INK, GOLD_)), (-1.18, 1.72, 6, (RED,)), (-1.30, 1.28, 4, (FELT,)), (1.75, 1.60, 11, (FELT, INK)), (2.12, 1.40, 7, (INK, GOLD_)), (1.82, 1.18, 4, (RED,)), (2.45, 1.75, 14, (GOLD_, INK)), (4.55, .9, 8, (RED,)), (4.2, .55, 5, (FELT,))):
        chips(x, y, h, c)
    for _ in range(80):
        x, y = rng.uniform(-3.6, 3.8), rng.uniform(-1.9, 1.5)
        if np.hypot(x, y) < 1.75:
            continue
        k.tube((x, y, .003), (x, y, .022), .062, GOLD_ * rng.uniform(.9, 1.1), METAL, 12)
    # two dice as big as footstools
    for x, y, s, a in ((2.95, .35, .30, 24), (3.75, .10, .24, -18)):
        k.at((x, y, 0), a)
        k.box((0, 0, s), (s, s, s), CREAM, METAL, 2, .012)
        for u, v in ((-.5, -.5), (.5, .5), (0, 0), (.5, -.5), (-.5, .5)):
            k.tube((u * s, -s * .985, s + v * s), (u * s, -s * 1.015, s + v * s), s * .15, INK, METAL, 14)
        for u, v in ((-.45, -.45), (.45, .45), (0, 0)):
            k.tube((u * s, v * s, s * 1.985), (u * s, v * s, s * 2.015), s * .15, RED, METAL, 14)
        k.at()
    for x, y in ((-1.9, .6), (2.0, .6)):
        lampshade(st, k, M, x, y, 3.30, FELT * .9, .36)
    finish(st, k)


def kurenai(st, M, k):
    """A dojo at night: black boards, a round window full of a red moon, a branch of blossom, swords on their rack."""
    WD, RED, INK, GOLD_, PAP = K(60, 38, 44), K(176, 30, 46), K(30, 24, 34), K(226, 176, 84), K(240, 214, 200)
    rng = np.random.default_rng(77)
    shell(st, tiled(st, 'wall', 'plank', K(66, 42, 50), .30, 3), None, tiled(st, 'roof', 'plank', K(44, 28, 36), .3, 7), WD, RED * .9, k)

    # dark polished boards with a red runner down the middle, gold at its edges
    def ground(p):
        x, y = p[:, 0] / m, p[:, 1] / m
        g, w = fbm(np.stack([x * 34, y * 2.6, 0 * x], 1), 3, 3), fbm(np.stack([x, y, 0 * x], 1) * 1.7, 5, 4)
        r = np.floor(x / .30)
        e = .5 - np.abs(np.mod(x / .30, 1) - .5)
        wood = K(86, 54, 56) * (.72 + .12 * np.sin(r * 12.9) + .45 * g + .2 * w)[:, None]
        wood = mix(wood, wood * .3, smooth(.07, .03, e))
        a = np.abs(x)
        nap = fbm(np.stack([x, y, 0 * x], 1) * 46, 9, 3)
        rug = K(150, 24, 42) * (.72 + .5 * nap)[:, None]
        rug = mix(rug, K(218, 164, 78) * (.8 + .3 * nap)[:, None], smooth(.02, .01, np.abs(a - 1.36)))
        # petals of a big flower woven round where she stands
        q, t = np.hypot(x, y + .15), np.arctan2(y + .15, x)
        pet = np.abs(q - .62 - .26 * np.abs(np.cos(2.5 * t))) < .022
        rug = mix(rug, K(218, 164, 78) * (.8 + .3 * nap)[:, None], pet * 1.0)
        on = smooth(1.50, 1.49, a)
        return mix(wood, rug, on), .004 * on * nap - .0022 * smooth(.07, .03, e) * (1 - on), np.where(on > .5, .95, .34)
    sheet(st, 'moonfloor', 'Floor', ground, -(W2 + .3) * m, (W2 + .3) * m, -7.6 * m, 3.0 * m, 0, n=2048, h=1.0, gx=8, gy=8)

    # the round window and the moon in it
    def night(u, v):
        X, Y = (u - .5) * 2, (v - .5) * 2
        f = fbm(np.stack([X * 2.2, Y * 7, 0 * X], 1), 3, 5)
        c = mix(np.broadcast_to(K(38, 12, 34), (len(u), 3)), K(150, 30, 48), smooth(.9, -.7, Y))
        d = np.hypot(X - .22, Y - .22)
        c = mix(c, K(226, 60, 60), np.exp(-np.clip(d - .52, 0, 9) * 5) * .8)
        mo = mix(np.broadcast_to(K(255, 138, 108), (len(u), 3)), K(232, 82, 72), smooth(.42, .68, fbm(np.stack([X * 3, Y * 3, 0 * X + 4], 1), 6, 4)))
        c = mix(c, mo, smooth(.52, .505, d))
        c = mix(c, K(96, 22, 42), smooth(.60, .74, f) * np.where(d < .52, .35, .8))
        for b, h, s in ((-.42, .13, 1.0), (-.60, .10, 2.3)):
            c = mix(c, K(70, 16, 34) if b > -.5 else K(40, 10, 26), smooth(.012, -.012, Y - b - h * np.sin(X * 3.1 * s + s) - .05 * np.sin(X * 9 * s)))
        return c
    c = (.15, 2.72, 2.00)
    k.ring(c, 1.66, 1.92, .30, INK, WOOD, 56, UP)
    k.ring((c[0], c[1] - .15, c[2]), 1.68, 1.76, .06, RED * 1.1, METAL, 56, UP)
    disk(st, 'Moon', picture(st, 'glow_redmoon', night, 1024, 1024), (c[0], c[1] + .10, c[2]), 1.68, 60)
    for dx in (-.62, .62):                                                  # its bars, thin
        h = np.sqrt(1.68 ** 2 - dx ** 2)
        k.beam((c[0] + dx, 2.66, c[2] - h), (c[0] + dx, 2.66, c[2] + h), .045, .05, INK, WOOD)
    h = np.sqrt(1.68 ** 2 - .75 ** 2)
    k.beam((c[0] - h, 2.66, c[2] - .75), (c[0] + h, 2.66, c[2] - .75), .045, .05, INK, WOOD)

    # paper screens either side
    def shoji(u, v):
        gx, gy = np.mod(u * 3, 1), np.mod(v * 5, 1)
        bar = (np.minimum(gx, 1 - gx) < .05) | (np.minimum(gy, 1 - gy) < .045)
        f = fbm(np.stack([u * 14, v * 14, 0 * u], 1), 3, 4)
        cc = mix(np.broadcast_to(K(236, 150, 132), (len(u), 3)), K(150, 58, 66), smooth(.75, .0, v)) * (.62 + .22 * f)[:, None]
        for i in range(5):                                                  # a branch's shadow on it
            q = .15 + .17 * i + .05 * np.sin(7 * v + i)
            cc = mix(cc, cc * .66, smooth(.05, .02, np.hypot((u - q) * 1.0, (v - .72 + .05 * i) * 1.8) / (1 + .3 * np.sin(5 * np.arctan2(v - .72 + .05 * i, u - q)))) * .8)
        return mix(cc, K(46, 28, 34), bar * 1.0)
    paper = picture(st, 'glow_shoji', shoji, 512, 768)
    for x, w in ((-2.95, 1.65), (-4.62, 1.35), (3.05, 1.65), (4.62, 1.35)):
        quad(st, 'Paper', paper, (x, 2.93, 1.75), w - .1, 2.9)
        for s in (-1, 1):
            k.box((x + s * (w / 2 - .03), 2.90, 1.75), (.06, .08, 1.55), WD * .8, WOOD, 2)
        for z in (.26, 3.24):
            k.box((x, 2.90, z), (w / 2, .08, .06), WD * .8, WOOD, 0)

    # a red gate standing just inside, over the runner
    for s in (-1, 1):
        k.tube((s * 2.35, 1.95, 0), (s * 2.25, 1.95, 3.30), .115, RED, WOOD, 16, .10)
        k.tube((s * 2.35, 1.95, 0), (s * 2.35, 1.95, .26), .15, INK, WOOD, 16)
    k.beam((-2.7, 1.95, 2.80), (2.7, 1.95, 2.80), .12, .16, RED, WOOD)
    k.beam((-2.95, 1.95, 3.32), (2.95, 1.95, 3.32), .20, .20, RED, WOOD)
    k.beam((-3.10, 1.95, 3.46), (3.10, 1.95, 3.46), .28, .09, INK, WOOD)
    k.beam((0, 1.95, 2.86), (0, 1.95, 3.26), .14, .10, RED * .9, WOOD)

    # the sword rack: three of them, one above another
    x, y = -3.35, 1.35
    k.box((x, y, .10), (.62, .20, .10), INK, WOOD, 0, .02)
    for s in (-1, 1):
        k.box((x + s * .46, y, .78), (.045, .07, .60), WD * 1.1, WOOD, 2)
        for z in (.62, .92, 1.22):
            k.box((x + s * .46, y - .11, z - .03), (.04, .07, .025), WD * 1.1, WOOD, 0)
    for z, cc in ((.62, INK), (.92, RED), (1.22, PAP)):
        for a, b in zip(np.linspace(-.80, .62, 9), np.linspace(-.80, .62, 9)[1:]):
            q = lambda u: z + .045 * (u / .8) ** 2
            k.tube((x + a, y - .14, q(a)), (x + b, y - .14, q(b)), .032, cc if b < .30 else INK * 1.2 if cc is not INK else RED, METAL, 8)
        k.tube((x + .27, y - .14, z + .01), (x + .30, y - .14, z + .01), .062, GOLD_, METAL, 14)

    # a branch of blossom in a tall black jar
    jx, jy = 3.35, 1.30
    k.tube((jx, jy, 0), (jx, jy, .55), .20, INK, METAL, 24, .30)
    k.tube((jx, jy, .55), (jx, jy, .82), .30, INK, METAL, 24, .13)
    k.tube((jx, jy, .82), (jx, jy, .90), .14, GOLD_, METAL, 24, .17)
    P, W, N_ = [], [], []

    def twig(a, d, ln, r, deep):
        b = A(*a) + norm(A(*d)) * ln
        k.tube(a, b, r, K(74, 46, 48), WOOD, 7, r * .6)
        for t in np.linspace(.25, 1, 4 if deep else 7):
            if deep < 2 and t > .3:
                for _ in range(1):
                    twig(A(*a) + (b - A(*a)) * t, A(*d) + rng.uniform(-.9, .9, 3) * (1, .5, .7) + (0, 0, .15), ln * rng.uniform(.38, .55), r * .5, deep + 1)
            if deep:
                for _ in range(4):
                    P.append((A(*a) + (b - A(*a)) * t + rng.normal(0, .045, 3)) * m)
                    W.append(norm(rng.normal(0, 1, 3) + (0, 0, .2)))
                    N_.append(norm(A(rng.uniform(-.6, .6), -1, rng.uniform(-.2, .8))))
    twig((jx, jy, .8), (-.25, 0, 1), 1.55, .042, 0)
    twig((jx, jy, .8), (.45, .1, 1), 1.15, .034, 0)
    lm = st.material('sway_leaf', maps=[leaf_sheet('broad', [K(255, 214, 220), K(248, 168, 184), K(232, 118, 142), K(255, 236, 236)])], cut=True)
    # and what has fallen from it
    for _ in range(90):
        q = A(rng.uniform(-4.2, 4.6), rng.uniform(-2.0, 1.9), .015)
        P.append(q * m); W.append(norm(A(rng.normal(), rng.normal(), 0))); N_.append(norm(A(rng.uniform(-.2, .2), rng.uniform(-.2, .2), 1)))
    n = len(P)
    leaves(st, 'Leaves', lm, np.array(P), np.array(W), np.array(N_), rng.uniform(.09, .15, n) * m, rng.uniform(.07, .11, n) * m, rng.random(n), 2)

    # paper lanterns on the floor and hung from the gate
    lan = picture(st, 'glow_lantern', lambda u, v: mix(np.broadcast_to(K(255, 178, 128), (len(u), 3)), K(206, 58, 54), smooth(.2, .5, np.abs(v - .5))) * (.80 + .2 * np.abs(np.sin(v * 25)))[:, None], 64, 128)
    for x, y, z, r, h in ((-1.55, 1.92, 2.28, .20, .46), (1.55, 1.92, 2.28, .20, .46), (-2.35, .95, .30, .19, .44), (2.45, .95, .30, .19, .44), (-4.45, .75, .34, .22, .50), (4.45, .85, .34, .22, .50)):
        drum(st, 'Lantern', lan, (x, y, z - h / 2), r, h, 20, r * .92)
        for s in (-1, 1):
            k.tube((x, y, z + s * h / 2), (x, y, z + s * (h / 2 + .045)), r * .80, INK, WOOD, 18)
        if z > 1:
            k.tube((x, y, z + h / 2), (x, y, 2.78), .010, INK, METAL, 5)
        else:
            k.tube((x, y, 0), (x, y, z - h / 2), r * .9, INK, WOOD, 18)
    finish(st, k)


ALL = dict(kurenai=kurenai, darwin=darwin, koko=koko, kaiser=kaiser, grudge=grudge, echo=echo, kroakus=kroakus, briggs=briggs, finn=finn, jackpot=jackpot)


def build(who, st, M, pic, quick):
    M['bulb'] = st.material('glow_bulb', (1.0, .80, .46))
    M['violet'] = st.material('glow_violet', (.66, .40, 1.0))
    y, x = np.mgrid[:64, :64] / 64.
    f = fbm(np.stack([x.ravel() * 5, y.ravel() * 5, 0 * x.ravel()], 1), 3, 4).reshape(64, 64)
    M['fire'] = st.material('glow_fire', maps=[jpeg(np.clip(mix(np.broadcast_to(K(255, 220, 130), (64, 64, 3)).reshape(-1, 3), K(226, 60, 30), smooth(.25, .75, f + .4 * (1 - y) - .2).ravel()), 0, 1).reshape(64, 64, 3))])
    ALL[who](st, M, Mk(5))
