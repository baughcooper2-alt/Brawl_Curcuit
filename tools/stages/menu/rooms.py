"""The fighters' own rooms (CUSTOMIZE): one shell each, dressed for who lives there. Metres here, x right, y away from the camera, z up,
the fighter's podium at 0, 0. The camera stands 6 m in front of it, half a metre to the right, 1.2 m up; the list of fighters covers
the left edge of the picture and the skin card its right third, so what tells the story stands behind the podium and to its left."""
from arena import *  # noqa: F401,F403
from sdf import box, cone, ell, frame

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


# --- Shared by the three below ---------------------------------------------------------------------------------------------------------------------
def ball(st, node, mat, c, r, squash=1.0, rows=14, cols=22, a=0.0):
    """A smooth ball wearing a picture once round; the picture's middle faces the camera, turned by a."""
    t, f = np.meshgrid(np.linspace(0, 2 * np.pi, cols + 1), np.linspace(0, np.pi, rows + 1), indexing='ij')
    h = t - np.pi / 2 - np.pi + np.radians(a)
    D = np.stack([np.sin(f) * np.cos(h), np.sin(f) * np.sin(h), np.cos(f)], 2).reshape(-1, 3)
    F = [q for i in range(cols) for j in range(rows) for b in (i * (rows + 1) + j,) for q in ((b, b + 1, b + rows + 2), (b, b + rows + 2, b + rows + 1))]
    st.add(node, mat, (A(*c) + D * r * A(1, 1, squash)) * m, D, np.stack([t.ravel() / (2 * np.pi), 1 - f.ravel() / np.pi], 1), F)


def outward(V, N, F):
    """The faces, each wound to look the way its first corner's normal points."""
    return [(a, b, c) if np.cross(V[b] - V[a], V[c] - V[a]) @ N[a] >= 0 else (a, c, b) for a, b, c in F]


def skull(X, Y):
    """How much of a round, toothy skull covers a place (0..1); about 1 wide, its middle at 0, 0. Its eyes and nose are left open."""
    on = np.maximum(smooth(1.02, .98, np.hypot(X / .44, (Y - .10) / .38)), (np.abs(X) < .23) * smooth(-.47, -.44, Y) * (Y < .05))
    eyes = np.hypot((np.abs(X) - .17) / .115, (Y - .04) / .125) < 1
    nose = (np.abs(X) < .05 * (Y + .06 + .14) / .10) & (Y > -.20) & (Y < -.09)
    teeth = (Y < -.29) & (np.abs(np.mod(X / .115 + .5, 1) - .5) < .10)
    return on * ~(eyes | nose | teeth)


def gems(st, mat, o, way, n, size, rng, spread=.8, node='Crystals'):
    """A burst of cut crystals out of o, the tallest in the middle; each face takes its own strip of the picture, foot to tip."""
    way = norm(A(*way))
    for i in range(n):
        d = norm(way + rng.normal(size=3) * spread * (0 if i == 0 else .55))
        L = size * (1 if i == 0 else rng.uniform(.32, .72))
        r = L * rng.uniform(.13, .17)
        u = norm(np.cross(d, A(.3, .2, 1)))
        w = np.cross(u, d)
        o_ = A(*o) + (u * rng.normal() + w * rng.normal()) * size * (0 if i == 0 else .14)
        rim = lambda k, q: [o_ + d * L * k + (u * np.cos(t) + w * np.sin(t)) * r * q for t in np.arange(6) * np.pi / 3]
        V = [q * m for q in rim(-.12, .72) + rim(.70, 1.0) + [o_ + d * L]]
        s = [(rng.integers(8) + .5) / 8 for _ in range(12)]
        st.plain(node, mat, V, [(j, 6 + j, 6 + (j + 1) % 6, (j + 1) % 6) for j in range(6)] + [(6 + j, 12, 6 + (j + 1) % 6) for j in range(6)],
                 [[(s[j], .02), (s[j], .70), (s[j], .70), (s[j], .02)] for j in range(6)] + [[(s[6 + j], .70), (s[6 + j], .98), (s[6 + j], .70)] for j in range(6)])


def planking(P_, x, y, wide, long, col, seed):
    """Deck boards running away from us: colour and height."""
    r = np.floor(x / wide)
    e, g = .5 - np.abs(np.mod(x / wide, 1) - .5), fbm(np.stack([x * 30, y * 2.2, 0 * x], 1), seed, 3)
    end = np.abs(np.mod(y + 1.9 * np.sin(r * 5.3), long) - long / 2) * 1.0
    gap = np.maximum(smooth(.075, .03, e), smooth(long / 2 - .024, long / 2 - .010, end))
    peg = smooth(.034, .024, np.hypot((e - .22) * wide, end - long / 2 + .09))
    c = col * (.66 + .16 * np.sin(r * 12.9) + .44 * g + .22 * fbm(P_ * 1.5, seed + 1, 4))[:, None]
    return mix(mix(c, c * .34, gap), K(46, 34, 34), peg * .8), -.0026 * gap + .0010 * (g - .5)


# --- Scourge: the captain's cabin ------------------------------------------------------------------------------------------------------------------
def scourge(st, M, k):
    OAK, RED, GILT, IRON, ROPE = K(112, 66, 48), K(150, 34, 44), K(226, 164, 64), STEEL * .95, K(196, 158, 104)
    rng = np.random.default_rng(61)
    shell(st, tiled(st, 'wall', 'plank', K(98, 58, 50), .30, 3), None, tiled(st, 'roof', 'plank', K(66, 40, 40), .3, 7), OAK * .82, GILT * .8, k)

    # the deck, wet by the door; a worn round carpet with a compass on it
    def deck(p):
        x, y = p[:, 0] / m, p[:, 1] / m
        P_ = np.stack([x, y, 0 * x], 1)
        c, h = planking(P_, x, y, .30, 2.6, K(142, 92, 64), 3)
        r, a = np.hypot(x, y + .1), np.arctan2(y + .1, x)
        q = np.abs(np.mod(a / (np.pi / 4) + .5, 1) - .5)
        star = r < 1.62 * np.maximum(.30, np.where(np.floor(a / (np.pi / 4) + .5) % 2 == 0, 1, .74) * (1 - 2.5 * q))
        rug = mix(np.broadcast_to(K(122, 28, 42), P_.shape), K(34, 44, 84), ((r > 1.78) & (r < 2.02)).astype(float))
        rug = mix(rug, K(220, 166, 78), np.maximum(star, (np.abs(r - 1.78) < .03) | (np.abs(r - 2.02) < .03) | (r > 2.14)))
        rug = rug * (.70 + .50 * fbm(P_ * 30, 9, 3))[:, None]
        on = smooth(2.26, 2.23, r + .05 * (fbm(P_ * 6, 8, 3) - .5))
        wet = smooth(.50, .62, fbm(P_ * .8, 14, 3)) * (1 - on)
        return mix(c * (1 - .35 * wet)[:, None], rug, on), h * (1 - on) + .004 * on, .68 - .50 * wet + .24 * on
    sheet(st, 'cabindeck', 'Floor', deck, -(W2 + .3) * m, (W2 + .3) * m, -7.6 * m, 3.0 * m, 0, n=2048, h=1.0, gx=8, gy=8)

    # the stern windows: the moon, its road across the water, and what follows his ship
    CX, W_, Z0, Z1 = .15, 2.35, .98, 3.62
    top = lambda x: Z1 - .40 * ((x - CX) / W_) ** 2

    def night(u, v):
        X, Y = (u - .5) * 2 * W_, Z0 + v * (Z1 - Z0)
        P_ = np.stack([X, Y, 0 * X], 1)
        sea = 1.72
        c = mix(np.broadcast_to(K(84, 110, 190), (len(u), 3)), K(22, 26, 78), smooth(sea, 3.5, Y))
        s = np.random.default_rng(3).uniform(size=(70, 2)) * A(2 * W_, 1.7) + A(-W_, 1.95)
        c = c + (np.min(np.hypot(X[:, None] - s[:, 0], Y[:, None] - s[:, 1]), axis=1) < .011)[:, None] * .7
        mx, mz = -1.12, 2.78
        d = np.hypot(X - mx, Y - mz)
        c = c + (np.exp(-d * 1.7) * .62)[:, None] * A(.80, .90, 1)
        c = mix(c, K(255, 246, 214) * (.86 + .22 * fbm(P_ * 5, 5, 3))[:, None], smooth(.43, .41, d))
        cl = smooth(.52, .70, fbm(P_ * A(.9, 3.2, 1), 6, 4)) * smooth(1.75, 2.2, Y) * smooth(3.5, 2.7, Y)
        c = mix(c, K(150, 164, 224), cl * .55)
        w = fbm(np.stack([X * 2.2, (sea - Y + .08) ** .6 * 16, 0 * X], 1), 7, 3)
        water = mix(np.broadcast_to(K(24, 42, 104), (len(u), 3)), K(54, 92, 160), smooth(.45, .72, w))
        road = np.exp(-((X - mx) / (.16 + .55 * np.maximum(sea - Y, 0))) ** 2) * smooth(.47, .60, w)
        c = np.where((Y < sea)[:, None], mix(water, K(255, 240, 200), road * .95), c)
        ink = K(30, 14, 56)
        body = np.hypot((X - .98) / .74, (Y - 1.62) / .62) < 1                  # its head just out of the water
        c = mix(c, ink, body * (Y > sea - .06) * 1.0)
        for x0, h, r0, sw, ph in ((-.30, 1.02, .13, .30, .4), (.22, .66, .10, -.22, 1.6), (1.86, 1.30, .15, -.34, .2), (2.16, .72, .10, .20, 2.2), (-1.72, .54, .085, .20, 1.2)):
            t = np.clip((Y - sea + .05) / h, 0, 1)                             # arms, curling at the top, suckers down one side
            cx = x0 + sw * np.sin(t * 3.6 + ph) - sw * np.sin(ph)
            r = r0 * (1 - .74 * t)
            ex, ey = x0 + sw * np.sin(3.6 + ph) - sw * np.sin(ph) - np.sign(sw) * .13, sea - .05 + h
            curl = np.abs(np.hypot(X - ex, Y - ey) - .13) < r0 * .27
            arm = (np.abs(X - cx) < r) & (Y > sea - .05) & (Y < sea - .05 + h)
            c = mix(c, ink, (arm | (curl & (Y > ey - .02))) * 1.0)
            cup = (np.abs(X - cx + np.sign(sw) * r * .55) < r * .26) & (np.abs(np.mod((Y - sea) / .105, 1) - .5) < .30) & arm
            c = mix(c, K(120, 70, 150), cup * .9)
        for s_ in (-1, 1):                                                     # two eyes that catch the lamp
            ex, ey = X - .98 - s_ * .30, Y - 1.98
            c = mix(c, K(255, 196, 70), ((np.hypot(ex / .125, (ey + s_ * ex * .55) / .058) < 1) & (np.abs(ex) > .018)) * 1.0)
        foam = smooth(.034, .010, np.abs(Y - sea - .05 * (fbm(P_ * 6, 31, 3) - .5))) * smooth(.40, .55, fbm(P_ * A(5, 1, 1), 33, 3)) * smooth(1.35, 1.0, np.abs(X - .98) / .95)
        return mix(c, K(170, 206, 246), foam * .8)
    quad(st, 'Window', picture(st, 'glow_night', night, 1400, 800), (CX, 2.96, (Z0 + Z1) / 2), 2 * W_, Z1 - Z0)
    for a, b in zip(np.linspace(-W_, W_, 13), np.linspace(-W_, W_, 13)[1:]):    # the arched head, and the wall over it
        k.beam((CX + a, 2.80, top(CX + a) + .06), (CX + b, 2.80, top(CX + b) + .06), .34, .26, OAK, WOOD)
        k.beam((CX + a, 2.62, top(CX + a) - .04), (CX + b, 2.62, top(CX + b) - .04), .07, .09, GILT, METAL)
        k.box((CX + (a + b) / 2, 2.90, 3.85), (W_ / 12 + .01, .05, .40), OAK * .8, WOOD)
    for i in range(6):                                                         # posts between the lights, turned like a balustrade
        x = CX - W_ + i * W_ * 2 / 5
        big = i in (0, 5)
        k.box((x, 2.80, (Z0 + top(x)) / 2), (.15 if big else .075, .14, (top(x) - Z0) / 2), OAK * (1 if big else 1.12), WOOD, 2)
        for z, r in ((Z0 + .12, .13), (Z0 + .34, .10), (2.35, .11), (top(x) - .16, .12)):
            k.ring((x, 2.70, z), .02, r * (1.5 if big else 1), .06, GILT, METAL, 16)
    for z in (1.62, 2.28, 2.94):
        k.box((CX, 2.84, z), (W_, .035, .026), GILT * .75, METAL, 0, .004)
    for i in range(5):
        x = CX - W_ + (i + .5) * W_ * 2 / 5
        k.box((x, 2.84, (Z0 + 3.4) / 2), (.022, .03, (3.4 - Z0) / 2), GILT * .75, METAL, 2, .004)
    # the bench under them, red cushions along it
    k.box((CX, 2.52, .42), (W_ + .22, .40, .42), OAK * .9, WOOD, 0, .012)
    k.box((CX, 2.40, .88), (W_ + .30, .55, .055), OAK * 1.15, WOOD, 0, .01)
    for i in range(5):
        x = CX - W_ + (i + .5) * W_ * 2 / 5
        k.box((x, 2.10, .42), (.38, .03, .27), OAK * 1.12, WOOD, 0, .012)
        k.ring((x, 2.06, .42), .09, .13, .035, GILT, METAL, 20, UP)
        k.box((x, 2.40, .985), (W_ / 5 - .02, .47, .075), RED * rng.uniform(.88, 1.1), CLOTH, 0, .05)

    # curtains, tied back; his colours over the left-hand wall: a skull with arms for a beard
    def flag(u, v):
        X, Y = (u - .5) * 1.72, (v - .56) * 1.72
        P_ = np.stack([X, Y, 0 * X], 1)
        c = K(42, 34, 60) * (.68 + .34 * np.sin(u * 26 + v * 3) * .5 + .45 * fbm(P_ * 5, 3, 4))[:, None]
        bone = K(240, 226, 196)
        c = mix(c, bone, smooth(1.02, .97, np.hypot(X / .40, (Y - .14) / .36)))
        c = mix(c, K(42, 34, 60), (np.hypot((np.abs(X) - .16) / .105, (Y - .10 + .25 * np.abs(X)) / .10) < 1) * 1.0)
        for i in range(6):
            x0 = (i - 2.5) * .125
            t = np.clip((-.10 - Y) / (.62 - .07 * abs(i - 2.5)), 0, 1)
            cx = x0 * (1 + 1.1 * t) + .06 * np.sin(t * 7 + i * 1.7)
            c = mix(c, bone, ((np.abs(X - cx) < .062 * (1 - .75 * t)) & (Y < -.06) & (t < .985)) * 1.0)
        for s_ in (-1, 1):                                                     # two cutlasses behind it
            q = (X * s_ + Y * .86 + .02) / 1.32
            on = (np.abs(q + .10 * (X * s_ - Y) ** 2) < .035) & (np.abs(X * s_ - Y) < 1.0) & (np.hypot(X / .52, (Y - .02) / .60) > 1)
            c = mix(c, K(224, 164, 66), on * 1.0)
        return mix(c, K(150, 34, 44), ((np.abs(u - .5) > .468) | (np.abs(v - .5) > .468)) * 1.0)
    for s_ in (-1, 1):
        for i in range(7):
            x = CX + s_ * (W_ + .10 + i * .085)
            a, b, c = (x, 2.62 - .05 * (i % 2), 3.72), (CX + s_ * (W_ + .36 + i * .030), 2.60 - .05 * (i % 2), 1.72), (CX + s_ * (W_ + .20 + i * .070), 2.60 - .05 * (i % 2), .30)
            k.tube(a, b, .085, RED * (.80 + .16 * (i % 2)), CLOTH, 8, .055)
            k.tube(b, c, .055, RED * (.80 + .16 * (i % 2)), CLOTH, 8, .085)
        k.ring((CX + s_ * (W_ + .45), 2.60, 1.72), .10, .27, .09, GILT, CLOTH, 16)
    k.tube((-W2, 2.60, 3.78), (W2, 2.60, 3.78), .045, GILT, METAL, 12)
    quad(st, 'Flag', picture(st, 'flag', flag, 640, 640), (-3.98, 2.70, 2.50), 1.62, 1.62, 6)
    k.tube((-4.86, 2.64, 3.34), (-3.10, 2.66, 3.34), .035, OAK * 1.2, WOOD, 10)

    # the wheel off the last ship he sank
    c = A(-2.30, 1.86, 1.30)
    k.at(tuple(c), 14)
    for r0, r1, h, col in ((.66, .80, .11, OAK * 1.25), (.71, .75, .13, GILT), (.0, .19, .17, OAK * 1.1), (.0, .09, .22, GILT)):
        k.ring((0, 0, 0), max(r0, .004), r1, h, col, METAL if col is GILT else WOOD, 40, UP)
    for i in range(8):
        d = A(np.sin(i * np.pi / 4), 0, np.cos(i * np.pi / 4))
        k.tube(d * .16, d * .70, .032, OAK * 1.2, WOOD, 10, .040)
        k.tube(d * .78, d * .88, .024, OAK * 1.2, WOOD, 10)
        k.tube(d * .88, d * 1.06, .046, OAK * 1.35, WOOD, 10, .034)
    for s_ in (-1, 1):
        k.beam((s_ * .34, .26, -1.30), (0, .16, .02), .13, .10, OAK * .85, WOOD)
    k.tube((0, .24, 0), (0, .04, 0), .07, IRON, METAL, 14)
    k.at()

    # his chest, too full to shut
    k.at((1.42, 1.42, 0), 14)
    k.box((0, 0, .27), (.50, .32, .25), OAK * 1.1, WOOD, 0, .01)
    for x in (-.42, 0, .42):
        k.box((x, -.005, .27), (.045, .335, .265), GILT, METAL, 2, .005)
    k.box((0, 0, .50), (.52, .34, .035), GILT * .9, METAL, 0, .005)
    k.box((0, -.345, .43), (.085, .025, .10), IRON, METAL, 0, .008)
    lid = lambda a, r=.31: A(0, .30 + r * .92 * np.cos(a) - .02, .60 + r * np.sin(a) + .10)
    for a, b in zip(np.linspace(-.9, 1.9, 8), np.linspace(-.9, 1.9, 8)[1:]):   # the lid, thrown back
        p, q = lid(a), lid(b)
        k.beam(p, q, 1.02, .05, OAK * 1.05, WOOD, up=(0, np.cos((a + b) / 2), np.sin((a + b) / 2)))
        for x in (-.42, 0, .42):
            k.beam(p * 1.02 + A(x, 0, 0), q * 1.02 + A(x, 0, 0), .09, .075, GILT, METAL, up=(0, np.cos((a + b) / 2), np.sin((a + b) / 2)))
    k.at()
    gold = []
    for i in range(150):                                                       # coins: in it, over its edge, on the floor
        q = rng.normal(size=2) * A(.21, .13)
        z = .52 + max(.24 - 1.0 * abs(q[0]) * .55 - .8 * abs(q[1]), 0) * rng.uniform(.6, 1)
        if i > 108:
            q, z = A(rng.normal() * .55 + .05, -.52 - abs(rng.normal()) * .22), .015
        gold.append(A(1.42 + q[0], 1.42 + q[1], z))
        d = norm(A(rng.normal() * .35, rng.normal() * .35 - .25, 1)) if i <= 108 else A(0, 0, 1)
        k.tube(gold[-1], gold[-1] + d * .016, .047, K(255, 196, 74) * rng.uniform(.85, 1.1), METAL, 10)
    ruby = st.material('glow_ruby', (1.0, .16, .24))
    for (x, y, z), mat, r in (((1.32, 1.24, .74), ruby, .062), ((1.60, 1.22, .70), M['cyan'], .055), ((1.94, .78, .06), ruby, .05), ((1.10, .80, .06), M['cyan'], .055)):
        V = [A(x + r * np.cos(t), y + r * np.sin(t), z) * m for t in np.arange(6) * np.pi / 3] + [A(x, y, z + r * .9) * m, A(x, y, z - r) * m]
        st.plain('Jewels', mat, V, [(j, (j + 1) % 6, 6) for j in range(6)] + [((j + 1) % 6, j, 7) for j in range(6)])

    # the chart table: where he is going, a knife in it, candles down to their stubs
    def chart(u, v):
        P_ = np.stack([u * 4, v * 3, 0 * u], 1)
        c = K(234, 206, 152) * (.80 + .30 * fbm(P_ * 2, 3, 4))[:, None]
        land = fbm(P_ * .9, 17, 4)
        c = mix(c, K(178, 138, 88), smooth(.555, .57, land))
        c = mix(c, K(96, 62, 44), smooth(.012, .006, np.abs(land - .56)))
        c = mix(c, c * .82, (np.minimum(np.mod(u * 8, 1), np.mod(v * 6, 1)) < .03) * 1.0)
        way = np.abs(v - .30 - .30 * u - .10 * np.sin(u * 8)) < .010
        c = mix(c, K(188, 36, 40), (way & (np.mod(u * 14, 1) < .6) & (u > .12) & (u < .80)) * 1.0)
        X, Y = u - .82, v - .30 - .30 * .82 - .10 * np.sin(.82 * 8)
        c = mix(c, K(188, 36, 40), ((np.abs(np.abs(X) - np.abs(Y) * .75) < .012) & (np.abs(X) < .045)) * 1.0)
        return mix(c, c * .55, smooth(.44, .50, np.maximum(np.abs(u - .5), np.abs(v - .5))) * .8)
    k.at((3.05, 1.55, 0), -14)
    k.box((0, 0, .86), (.92, .52, .05), OAK * 1.2, WOOD, 0, .012)
    k.box((0, 0, .76), (.82, .43, .07), OAK * .95, WOOD, 0, .008)
    for x in (-.72, .72):
        for y in (-.34, .34):
            for z0, z1, r0, r1 in ((0, .10, .05, .08), (.10, .34, .085, .05), (.34, .52, .05, .09), (.52, .70, .09, .06)):
                k.tube((x, y, z0), (x, y, z1), r0, OAK * 1.1, WOOD, 12, r1)
    R = rotz(np.radians(-14))
    pt = lambda x, y, z: (A(3.05, 1.55, 0) + R @ A(x, y, z)) * m
    st.plain('Chart', picture(st, 'chart', chart, 768, 512), [pt(-.72, -.42, .915), pt(.62, -.42, .915), pt(.62, .40, .915), pt(-.72, .40, .915)], [(0, 1, 2, 3)], [[(0, 0), (1, 0), (1, 1), (0, 1)]])
    k.tube((-.74, -.42, .945), (-.74, .40, .945), .035, K(222, 190, 136), CLOTH, 10)
    k.tube((.22, .02, .915), (.29, .05, 1.10), .010, STEEL * 2.2, METAL, 8, .026)
    k.tube((.29, .05, 1.10), (.34, .07, 1.23), .026, RED, WOOD, 10)
    flames = []
    wax = picture(st, 'glow_wax', lambda u, v: mix(np.broadcast_to(K(176, 128, 96), (len(u), 3)), K(255, 226, 164), smooth(.1, 1, v)), 32, 64)
    for x, y, h in ((.74, .18, .20), (.80, -.10, .12), (.66, .34, .28)):
        k.tube((x, y, .91), (x, y, .93), .085, GILT, METAL, 14)
        q = A(3.05, 1.55, 0) + R @ A(x, y, .93)
        drum(st, 'Candles', wax, tuple(q), .038, h, 14)
        drum(st, 'Candles', wax, tuple(q + A(0, 0, h - .001)), .038, .001, 14, .001)
        flames.append(q + A(0, 0, h + .03))
    k.at()
    globe = picture(st, 'globe', lambda u, v: mix(np.broadcast_to(K(70, 120, 134), (len(u), 3)), K(214, 172, 104), smooth(.50, .53, fbm(np.stack([np.cos(u * 6.283) * 1.4, np.sin(u * 6.283) * 1.4, v * 2.6], 1), 5, 4)))
                    * (.80 + .3 * (np.abs(np.mod(u * 12, 1) - .5) < .47))[:, None], 512, 256)
    ball(st, 'Globe', globe, (4.35, 1.05, 1.02), .36, rows=16, cols=28)
    k.ring((4.35, 1.05, 1.02), .40, .46, .05, GILT, METAL, 36)
    for i in range(3):
        d = A(np.cos(i * 2.094 + .5), np.sin(i * 2.094 + .5), 0) * .40
        k.tube(A(4.35, 1.05, 0) + d * .75, A(4.35, 1.05, 1.0) + d, .040, OAK * 1.1, WOOD, 10)

    # a gun run out at the back, shot stacked by it; barrels and a net in the other corner
    k.at((4.25, 2.35, 0), 24)
    for y0, y1, r0, r1 in ((.42, .10, .20, .21), (.10, -.55, .185, .145), (-.55, -.66, .18, .18)):
        k.tube((0, y0, .62), (0, y1, .62), r0, IRON * .8, METAL, 20, r1)
    k.tube((0, -.655, .62), (0, -.665, .62), .10, DARK * .5, METAL, 16)
    k.box((0, .02, .36), (.24, .44, .13), OAK, WOOD, 1, .01)
    for x in (-.29, .29):
        for y in (-.26, .32):
            k.tube((x * .85, y, .17), (x * 1.15, y, .17), .17, OAK * .75, WOOD, 16)
    k.at()

    def barrel(x, y, r, h, z=0.0):
        for a, b, r0, r1 in ((0, .5, .84, 1), (.5, 1, 1, .84)):
            k.tube((x, y, z + h * a), (x, y, z + h * b), r * r0, OAK * 1.12, WOOD, 18, r * r1)
        for a, q in ((.10, .89), (.32, .975), (.68, .975), (.90, .89)):
            k.ring((x, y, z + h * a), r * .8, r * q + .02, .06, IRON, METAL, 22)
        k.tube((x, y, z + h), (x, y, z + h + .012), r * .78, OAK * .8, WOOD, 18)
    barrel(-4.42, 1.95, .42, 1.02); barrel(-3.62, 2.28, .36, .90); barrel(-4.10, 2.36, .34, .80, 1.02)
    for i in range(5):                                                         # a coil of rope on the near one
        k.ring((-3.62, 2.28, .94 + i * .055), .17, .27 - .004 * i, .055, ROPE * rng.uniform(.9, 1.1), CLOTH, 20)
    twine = st.material('twine', tuple(ROPE * .8))
    net = lambda u, v: A(-5.12 + .30 * np.sin(np.pi * v) + .10 * np.sin(u * 5), 2.35 - 3.0 * u, 3.55 - (1.15 + .55 * np.sin(np.pi * u)) * v) * m
    for i in range(12):
        cord(st, 'Net', twine, [net(min(max((i + j * .5) / 11, 0), 1), j / 8) for j in range(9)], .010 * m)
        cord(st, 'Net', twine, [net(min(max((i - j * .5) / 11, 0), 1), j / 8) for j in range(9)], .010 * m)

    # lamps swinging from the beams, not quite together
    hang = [A(-1.75, 1.15, 3.18), A(-3.55, 1.05, 3.12), A(1.95, 1.05, 3.22), A(3.75, 1.15, 3.12)]
    for i, q in enumerate(hang):
        t = A(q[0] - .10 * (-1) ** i, q[1], HT)
        k.tube(q + A(0, 0, .30), t, .016, IRON, METAL, 6)
        k.tube(q + A(0, 0, .17), q + A(0, 0, .30), .17, GILT, METAL, 6, .04)
        k.tube(q - A(0, 0, .21), q - A(0, 0, .16), .16, GILT, METAL, 6)
        for j in range(6):
            a = j * np.pi / 3
            k.tube(q + A(.145 * np.cos(a), .145 * np.sin(a), -.17), q + A(.145 * np.cos(a), .145 * np.sin(a), .18), .014, GILT, METAL, 5)
        drum(st, 'Lamps', M['bulb'], tuple(q - A(0, 0, .15)), .105, .31, 12)
    for q in flames:
        drum(st, 'Lamps', M['bulb'], tuple(q - A(0, 0, .03)), .012, .045, 8, .026)
        drum(st, 'Lamps', M['bulb'], tuple(q + A(0, 0, .015)), .026, .075, 8, .001)

    # the sea has had this ship before: arms of a dead thing round the posts, barnacles, starfish
    F = Field(A(-5.3, 1.5, -.05) * m, A(5.3, 2.75, 4.2) * m, .0090 if kit.QUICK else .0050, far=.02)
    warts = []
    for s_, hi, r0, ph in ((-1, 3.9, .15, .3), (1, 3.9, .15, 1.9)):
        P = [A(CX + s_ * (W_ - .02) + .30 * np.cos(t * 9.5 + ph), 2.52 + .20 * np.sin(t * 9.5 + ph), .02 + hi * t) for t in np.linspace(0, 1, 34)]
        for i, (a, b) in enumerate(zip(P, P[1:])):
            t = i / 33
            F.add(cone(a * m, b * m, r0 * (1 - .78 * t) * m, r0 * (1 - .78 * (t + .03)) * m), .008)
            if i % 2 == 0 and i < 28:
                n_ = norm(A(np.cos(t * 9.5 + ph) * .3, -1, 0))
                q = a + n_ * r0 * (1 - .78 * t) * .92
                F.add(ell(q * m, A(1, 1, 1) * r0 * .36 * (1 - .7 * t) * m), .004)
                warts.append(q)
    for x, y, z, n in ((-4.95, 2.55, .10, 14), (5.0, 2.55, .10, 14), (-2.55, 2.25, .05, 10), (2.8, 2.25, .05, 10)):
        for _ in range(n):
            q = A(x + rng.normal() * .20, y - rng.uniform(0, .12), z + abs(rng.normal()) * .38)
            r = rng.uniform(.035, .085)
            F.add(cone(q * m, (q + A(0, -r * .9, r * .3)) * m, r * m, r * .55 * m), .002)
            F.cut(ell((q + A(0, -r * 1.5, r * .5)) * m, A(1, 1, 1) * r * .42 * m), .002)
    W_a = np.array(warts)

    def skin(p, n):
        q = p / m
        c = mix(np.broadcast_to(K(116, 48, 108), p.shape), K(70, 28, 84), smooth(.40, .66, fbm(q * 3, 21, 4)))
        near = np.min(np.linalg.norm(q[:, None] - W_a[None], axis=2), axis=1)
        c = mix(c, K(236, 160, 172), smooth(.062, .040, near))
        far = np.minimum(np.abs(np.abs(q[:, 0] - CX) - W_), 9) > .55
        return np.where((far | ((q[:, 2] < .7) & (np.abs(np.abs(q[:, 0] - CX) - W_) > .36)))[:, None], K(206, 200, 178) * (.7 + .5 * fbm(q * 9, 8, 3))[:, None], c)
    finish(st, k, [sculpted('Growth', F, 9000, skin, e=.007, seed=8, grain=.8, crease=.6, wet=.35)])


# --- Tuga: Containment 09, after he had finished with it -------------------------------------------------------------------------------------------
def cairn(st, M, k):
    WALL, TILE, IRON, WARN, CREAM = K(84, 98, 122), K(120, 130, 146), STEEL * 1.15, K(244, 178, 46), K(226, 218, 196)
    rng = np.random.default_rng(9)
    shell(st, tiled(st, 'wall', 'panel', WALL, .30, 3), None, tiled(st, 'roof', 'panel', K(56, 64, 86), .3, 7), IRON, K(96, 78, 60), k)
    y, x = np.mgrid[:256, :256] / 256.
    f = np.floor(x * 8)                                                        # eight cut faces, deep blue at the root, green at the tip
    g = mix(mix(np.broadcast_to(K(22, 62, 178), (65536, 3)), K(30, 190, 226), smooth(.0, .55, 1 - y).ravel()), K(128, 255, 190), smooth(.45, 1.0, 1 - y).ravel())
    g = g * (.52 + .48 * np.abs(np.sin(f * 2.3 + .7)) + .22 * smooth(.10, .02, np.abs(np.mod(x * 8, 1) - .12))).ravel()[:, None]
    gem = st.material('glow_gem', maps=[jpeg(np.clip(g, 0, 1).reshape(256, 256, 3), 92)])

    # hard tiles, a painted keep-out ring he has walked through, cracks where the stuff came up
    def ground(p):
        x, y = p[:, 0] / m, p[:, 1] / m
        P_ = np.stack([x, y, 0 * x], 1)
        a, b, g = fbm(P_ * .8, 5, 4), fbm(P_ * 5, 6, 4), fbm(P_ * 24, 7, 3)
        ix, iy = np.floor(x / .62), np.floor(y / .62)
        e = np.minimum(.5 - np.abs(np.mod(x / .62, 1) - .5), .5 - np.abs(np.mod(y / .62, 1) - .5))
        c = TILE * (.62 + .10 * np.sin(ix * 12.9 + iy * 78.2) + .30 * b + .20 * g)[:, None]
        r, t = np.hypot(x, y + .05), np.arctan2(y + .05, x)
        ring = (np.abs(r - 1.98) < .17) & (g + .5 * b < .86)
        c = mix(c, np.where((np.mod(t * 7.0 + r * 3.2, 1) < .5)[:, None], WARN, K(44, 42, 52)) * (.72 + .4 * g)[:, None], ring * .92)
        gap = smooth(.034, .016, e)
        c = mix(c, c * .36, gap)
        cr = np.abs(fbm(P_ * .85 + .12 * b[:, None], 27, 4) - .5)
        near = smooth(1.5, .4, np.hypot((x + .0) / 1.9, (y - 2.2) / 1.3)) + smooth(1.2, .3, np.hypot(x + 3.7, y - .9)) + smooth(1.2, .3, np.hypot(x - 3.6, y + .2))
        vein = smooth(.016, .005, cr) * np.clip(near, 0, 1)
        c = mix(c, c * .40, smooth(.034, .012, cr) * np.clip(near, 0, 1))
        c = mix(c, K(70, 244, 236), vein)
        wet = smooth(.56, .64, a) * smooth(.4, -.6, y)
        return c * (1 - .28 * wet)[:, None], -.004 * gap - .008 * vein + .002 * b, .74 - .52 * wet
    sheet(st, 'labfloor', 'Floor', ground, -(W2 + .3) * m, (W2 + .3) * m, -7.6 * m, 3.0 * m, 0, n=2048, h=1.0, gx=8, gy=8)

    # his number on the wall, stencilled, and every day of it scratched up beside
    def stencil(X, Y, nine):
        """0 or 9, .62 wide and 1 high about the middle."""
        def pill(X, Y, h): return np.hypot(X / 1.0, np.maximum(np.abs(Y) - h, 0)) if h else np.hypot(X, Y)
        if not nine:
            d = pill(X, Y, .20)
            return (d < .30) & (d > .155) & (np.abs(X) > .035)
        d = np.hypot(X, Y - .20)
        tail = np.hypot(X, Y + .20)
        return (((d < .30) & (d > .150)) | ((X > .150) & (X < .30) & (Y < .20) & (Y > -.20)) | ((tail < .30) & (tail > .150) & (Y < -.20))) & (np.abs(X + .02) > .032)

    def sign(u, v):
        X, Y = (u - .5) * 2.4, (v - .5) * 1.8
        P_ = np.stack([X, Y, 0 * X], 1)
        n = fbm(P_ * 7, 4, 4)
        c = K(206, 200, 184) * (.62 + .42 * n)[:, None]
        num = stencil((X + .42) / 1.25, (Y - .12) / 1.25, False) | stencil((X - .42) / 1.25, (Y - .12) / 1.25, True)
        c = mix(c, K(58, 48, 50), num * (n > .34) * .95)
        bar = np.abs(Y + .76) < .10
        c = np.where(bar[:, None], np.where((np.mod((X + Y) * 4.2, 1) < .5)[:, None], WARN, K(44, 42, 52)) * (.7 + .4 * n)[:, None], c)
        for i in range(4):                                                     # four claws, straight through it
            q = X * .86 - Y * .55 - .22 + i * .15
            w = .030 * np.clip(1 - np.abs((Y + .02) / .82) ** 3, 0, 1) + .012 * (n - .5)
            c = mix(c, K(50, 52, 66), (np.abs(q) < w) * 1.0)
            c = mix(c, K(240, 236, 224), ((q > w) & (q < w + .012) & (w > .012)) * .7)
        return c
    quad(st, 'Sign', picture(st, 'sign09', sign, 960, 720), (2.72, 2.86, 2.62), 2.0, 1.5)
    k.box((2.72, 2.95, 2.62), (1.06, .05, .81), IRON * .8, METAL, 0, .01)

    # the watching window: nobody is behind it now but one, and he is hiding
    def office(u, v):
        X, Y = (u - .5) * 2.7, v * 1.45
        P_ = np.stack([X, Y, 0 * X], 1)
        c = mix(np.broadcast_to(K(40, 74, 92), (len(u), 3)), K(92, 150, 158), smooth(.2, 1.45, Y))
        c = c + (np.exp(-np.hypot((X + .1) / .9, (Y - 1.45) / .35) ** 2) * .6)[:, None] * A(1, .95, .80)
        for i, (x, w, z, h) in enumerate(((-1.0, .46, .52, .36), (-.42, .40, .52, .30), (.40, .40, .52, .44))):
            s = (np.abs(X - x) < w / 2) & (Y > z) & (Y < z + h)
            lines = np.mod((Y - z) * 22, 1) < .5
            c = mix(c, K(16, 30, 44), ((np.abs(X - x) < w / 2 + .03) & (Y > z - .03) & (Y < z + h + .03)) * 1.0)
            c = mix(c, np.where((lines & (np.mod(X * 9 + np.floor((Y - z) * 22) * 2.7, 1) < .7))[:, None], K(140, 255, 214), K(24, 96, 92)), s * 1.0)
        c = mix(c, K(20, 34, 48), (Y < .46) * 1.0)
        c = mix(c, K(52, 78, 92), (np.abs(Y - .46) < .022) * 1.0)
        d = X - .94                                                            # hair, spectacles, eight fingers
        c = mix(c, K(232, 186, 150), (np.hypot(d / .155, (Y - .50) / .20) < 1) * (Y > .46))
        c = mix(c, K(64, 44, 48), (np.hypot(d / .185, (Y - .62) / .115 + .5 * np.abs(np.sin(d * 34)) * .4) < 1) * (Y > .575))
        for s in (-1, 1):
            q = np.hypot(d - s * .068, Y - .535)
            c = mix(c, K(250, 252, 255), (q < .054) * 1.0)
            c = mix(c, K(24, 26, 34), ((np.abs(q - .056) < .011) | (np.hypot(d - s * .068 + .012, Y - .53) < .017)) * (Y > .46))
            for j in range(4):
                c = mix(c, K(232, 186, 150), (np.hypot((d - s * (.245 + j * .038)) / .017, (Y - .455) / .038) < 1) * 1.0)
        a, r = np.arctan2(Y - .98, X + .62), np.hypot(X + .62, Y - .98)         # where his fist met the glass
        spoke = np.abs(np.mod(a / 6.283 * 13 + .22 * np.sin(r * 9), 1) - .5) < .020 / np.maximum(r, .05)
        web = np.abs(np.mod(r * 4.6 + .35 * np.sin(a * 13), 1) - .5) < .035
        c = mix(c, K(222, 250, 255), ((spoke & (r < 1.25)) | (web & (r < .72) & (np.sin(a * 6.5 + np.floor(r * 4.6) * 2) > -.2))) * .85)
        c = mix(c, K(240, 255, 255), smooth(.13, .03, r) * .9)
        return c + (smooth(.05, .0, np.abs(np.mod(X * .6 - Y * .5, 1) - .3)) * .06)[:, None]
    WX, WZ = -2.62, 2.42
    quad(st, 'Window', picture(st, 'glow_office', office, 1100, 600), (WX, 2.90, WZ), 2.7, 1.45)
    for s in (-1, 1):
        k.box((WX, 2.86, WZ + s * .80), (1.52, .13, .09), IRON, METAL, 0, .01)
        k.box((WX + s * 1.43, 2.86, WZ), (.09, .13, .80), IRON, METAL, 2, .01)
        for x in np.linspace(-1.3, 1.3, 7):
            k.tube((WX + x, 2.74, WZ + s * .80), (WX + x, 2.71, WZ + s * .80), .030, IRON * 1.5, METAL, 8)

    # the tank they kept him in: its foot, its cap, and what is left of the glass between
    TX, TY, R0 = .15, 2.02, .98
    for z, h, r, col in ((0, .16, 1.22, IRON * .8), (.16, .20, 1.10, WALL * .9), (.36, .07, 1.16, IRON * 1.1)):
        k.tube((TX, TY, z), (TX, TY, z + h), r, col, METAL, 44)
    for i in range(22):
        a = np.pi + i * np.pi / 21
        k.box((TX + 1.105 * np.cos(a), TY + 1.105 * np.sin(a), .26), (.055, .012, .07), WARN if i % 2 else DARK, METAL, 0, .004, R=rotz(a + np.pi / 2))
    for z, h, r, col in ((3.36, .16, 1.16, IRON * 1.1), (3.52, .34, 1.08, WALL * .9), (3.86, .46, .84, IRON * .8)):
        k.tube((TX, TY, z), (TX, TY, z + h), r, col, METAL, 44)
    for x, y in ((-1.02, .62), (1.02, .62)):                                   # two posts still hold the cap up; one has buckled
        k.beam((TX + x, TY + y, .4), (TX + x * 1.10, TY + y, 1.9), .13, .13, IRON, METAL)
        k.beam((TX + x * 1.10, TY + y, 1.9), (TX + x, TY + y, 3.4), .13, .13, IRON, METAL)
    glass = st.material('glass_tank', (.62, .96, 1.0), alpha=.22)
    rim = st.material('glow_edge', (.70, 1.0, .98))
    t = np.linspace(0, 2 * np.pi, 65)
    low = .43 + np.where(np.sin(t) < .25, .30, 1.5) * (.55 + .75 * np.abs(np.sin(t * 5.5 + 1)) * (.4 + .6 * np.abs(np.sin(t * 13 + 2))))
    high = 3.36 - np.where(np.sin(t) < .25, .16, .65) * (.35 + .9 * np.abs(np.sin(t * 6.5)) * (.4 + .6 * np.abs(np.sin(t * 11))))
    C_ = lambda i, z: A(TX + R0 * np.cos(t[i]), TY + R0 * np.sin(t[i]), z) * m
    for za, zb in ((0 * t + .43, low), (high, 0 * t + 3.36)):
        V = [C_(i, z[i]) for z in (za, zb) for i in range(65)]
        st.plain('Glass', glass, V, [q for i in range(64) for q in ((i, i + 1, i + 66, i + 65), (i + 1, i, i + 65, i + 66))])
    for z in (low, high):                                                      # light along the break
        cord(st, 'Break', rim, [C_(i, z[i]) for i in range(65)], .008 * m)
    drum(st, 'Lamps', M['cyan'], (TX, TY, .43), .93, .035, 40)
    disk_ = [A(TX + .92 * np.cos(a), TY + .92 * np.sin(a), 3.355) * m for a in np.arange(32) * np.pi / 16]
    st.plain('Lamps', M['cyan'], disk_, [tuple(range(32))[::-1]])
    for i in range(3):                                                         # feeds, torn out and hanging
        a0 = A(TX - .55 + i * .5, TY - .3 - .1 * i, 3.40)
        q, w = a0, A(.10 * (-1) ** i, -.16, -1)
        for j in range(7):
            e = q + norm(w + A(.35 * np.sin(j * 1.2 + i * 2), .12 * np.cos(j * 1.7), 0)) * (.15 - .02 * i)
            k.tube(q, e, .040, K(48, 46, 60), CLOTH, 10)
            q = e
        k.tube(q, q + A(.02, -.02, -.10), .052, BRASS, METAL, 10)
    # it did not stop growing when he left
    for o, w, n, s in (((TX - .42, TY + .10, .42), (-.25, -.30, 1), 9, 1.55), ((TX + .52, TY + .16, .42), (.35, -.25, 1), 8, 1.20), ((TX + 1.22, TY - .25, .0), (.6, -.45, 1), 6, .62), ((TX - 1.38, TY - .32, .0), (-.5, -.55, 1), 6, .72),
                       ((-4.95, 1.55, .0), (.45, -.35, 1), 9, 1.70), ((5.02, .75, .0), (-.55, -.3, 1), 8, 1.35), ((-5.1, 2.3, 4.15), (.7, -.4, -1), 7, 1.0), ((1.85, 2.75, 4.2), (.2, -.6, -1), 7, .95), ((4.9, 2.6, 2.2), (-.8, -.5, .4), 6, .75)):
        gems(st, gem, o, w, n, s, rng)

    # the machine that did it, now switched off for good: a hopper of diamonds, an arm with needles, a gauge gone past red
    k.at((3.55, 1.72, 0), -16)
    k.box((0, .10, .55), (.72, .46, .55), WALL * 1.1, METAL, 0, .02)
    k.box((0, .10, 1.13), (.78, .52, .05), IRON, METAL, 0, .01)
    k.box((0, .10, .05), (.80, .54, .06), IRON * .8, METAL, 0, .01)
    for x in (-.46, .46):
        k.box((x, -.37, .32), (.17, .03, .17), IRON * .9, METAL, 0, .01)
        for z in (.24, .32, .40):
            k.box((x, -.41, z), (.13, .01, .014), DARK, METAL, 0)
    k.tube((.32, .12, 1.18), (.32, .12, 1.62), .13, IRON, METAL, 20, .34)
    k.ring((.32, .12, 1.63), .29, .37, .05, WARN, METAL, 28)
    for a, b, r in (((-.42, .10, 1.15), (-.42, .10, 1.86), .10), ((-.42, .10, 1.86), (-.86, -.16, 2.20), .080), ((-.86, -.16, 2.20), (-1.24, -.40, 1.80), .065)):
        k.tube(a, b, r, WARN * .95, METAL, 14)
        k.tube(A(*b) + A(0, .13, 0), A(*b) - A(0, .13, 0), r * 1.45, IRON, METAL, 16)
    k.tube((-1.24, -.40, 1.80), (-1.28, -.43, 1.64), .13, IRON, METAL, 16, .17)
    for i in range(5):
        d = A(np.cos(i * 1.257), np.sin(i * 1.257), 0) * (0 if i == 4 else .10)
        k.tube(A(-1.285, -.435, 1.64) + d, A(-1.30, -.445, 1.38) + d * 1.1, .016, STEEL * 2.2, METAL, 7, .004)
    k.tube((-.02, -.36, .82), (-.02, -.41, .82), .20, BRASS, METAL, 28)
    k.at()
    R = rotz(np.radians(-16))
    dial = picture(st, 'glow_dial', lambda u, v: (lambda r, a: mix(mix(np.broadcast_to(K(244, 236, 206), (len(u), 3)), np.where((a < .7)[:, None], K(232, 52, 44), K(92, 200, 150)), ((r > .66) & (r < .90) & (v > .34)) * 1.0), K(34, 30, 40),
                                                              ((np.abs((u - .5) * .42 - (v - .5) * -.90) < .022) & (r < .84) & (u > .46)) | (r < .10)))(2 * np.hypot(u - .5, v - .5), np.arctan2(v - .5, u - .5)), 192, 192)
    disk(st, 'Dial', dial, tuple(A(3.55, 1.72, 0) + R @ A(-.02, -.415, .82)), .165, 32, -16)
    for o, s in (((.24, .02, 1.60), .26), ((.42, .14, 1.62), .22), ((.30, .24, 1.62), .20)):
        gems(st, gem, tuple(A(3.55, 1.72, 0) + R @ A(*o)), (0, -.2, 1), 3, s, rng)

    # his corner: the one chair that takes his weight, a heat lamp he pulled down to it, and dinner
    k.at((-2.12, 1.30, 0), 20)
    FAB = K(150, 84, 62)
    k.box((0, .06, .24), (.66, .56, .16), FAB * .75, CLOTH, 0, .06)
    k.box((0, -.02, .43), (.50, .50, .11), FAB * 1.12, CLOTH, 0, .08)
    k.beam((0, .50, .30), (0, .72, 1.36), 1.16, .26, FAB, CLOTH, .07, up=(0, -1, .2))
    for s in (-1, 1):
        k.box((s * .62, .02, .46), (.15, .54, .30), FAB * .92, CLOTH, 1, .08)
        k.tube((s * .62, -.50, .74), (s * .62, .50, .76), .165, FAB * 1.02, CLOTH, 16)
        k.tube((s * .62, -.51, .74), (s * .62, -.525, .74), .10, FAB * .7, CLOTH, 14)
        k.tube((s * .52, -.42, .0), (s * .52, -.42, .10), .05, DARK, WOOD, 10)
    k.box((.22, -.53, .22), (.17, .015, .12), K(86, 122, 132), CLOTH, 0, .01)   # a patch, and stuffing coming out
    k.box((-.24, .52, .98), (.15, .13, .14), K(196, 158, 78), CLOTH, 0, .01, R=np.array([[1, 0, 0], [0, .98, -.20], [0, .20, .98]]))
    for q in ((.30, .545, 1.18), (.36, .54, 1.12), (.25, .55, 1.12)):
        k.tube(A(*q), A(*q) + A(.02, -.10, .02), .055, CREAM, CLOTH, 8, .03)
    k.at()
    pole = A(-3.32, 1.94, 0)
    k.tube(pole, pole + A(0, 0, .05), .26, IRON, METAL, 24)
    k.tube(pole, pole + A(0, 0, 2.16), .032, IRON * 1.2, METAL, 10)
    head = A(-2.64, 1.40, 2.12)
    k.tube(pole + A(0, 0, 2.16), head + A(-.04, .04, .24), .028, IRON * 1.2, METAL, 10)
    dn = norm(A(.35, -.05, -1))
    k.tube(head + dn * .10, head - dn * .22, .30, K(188, 60, 44), METAL, 24, .09)
    u_ = norm(np.cross(dn, A(0, 1, 0))); w_ = np.cross(dn, u_)
    heat = st.material('glow_heat', (1.0, .46, .16))
    st.plain('Lamps', heat, [(head + dn * .105 + (u_ * np.cos(a) + w_ * np.sin(a)) * .255) * m for a in np.arange(20) * np.pi / 10], [tuple(range(20))])
    st.plain('Lamps', heat, [(head + dn * .105 + (u_ * np.cos(a) + w_ * np.sin(a)) * .255) * m for a in np.arange(20) * np.pi / 10], [tuple(range(20))[::-1]])
    crate(k, (1.62, 1.12, 0), .50, K(168, 122, 80), -14)
    L = Field(A(.95, .3, -.02) * m, A(2.15, 1.55, .95) * m, .0060 if kit.QUICK else .0034, far=.02)
    for x, y, z, r in ((1.50, 1.08, .56, .17), (1.77, 1.14, .55, .16), (1.64, 1.26, .62, .15), (1.24, .62, .12, .14)):
        for i in range(16):                                                    # lettuces, leaf over leaf; one bitten and dropped
            a, l = i * 2.4, i / 15
            d = norm(A(np.cos(a) * (1.15 - .9 * l), np.sin(a) * (1.15 - .9 * l), .25 + .9 * l))
            n_ = frame(d)
            L.add(rough(ell((A(x, y, z) + d * r * .62) * m, A(r * .60, r * .58, r * .11) * m, n_), .0026, 20, i), .0015)
    green = lambda p, n: mix(mix(np.broadcast_to(K(96, 168, 66), p.shape), K(196, 226, 120), smooth(.40, .62, fbm(p * 26, 5, 3))), K(48, 110, 52), smooth(.30, -.35, n[:, 2]))
    lettuce = sculpted('Lettuce', L, 6000, green, e=.005, seed=5, grain=1.0, crease=.9, wet=.35)

    # rubble where he came out, a door he did not bother to open
    B = Field(A(-5.2, -1.4, -.05) * m, A(5.2, 2.9, .75) * m, .0080 if kit.QUICK else .0046, far=.02)
    for i in range(44):
        a = rng.uniform(np.pi, 2 * np.pi) if i < 26 else rng.uniform(0, 6.28)
        x, y = (TX + rng.uniform(1.15, 1.75) * np.cos(a), TY + rng.uniform(1.15, 1.7) * np.sin(a) * .7) if i < 26 else ((-1) ** i * rng.uniform(3.4, 4.9), rng.uniform(-.9, 2.6))
        r = rng.uniform(.05, .17)
        N_ = [norm(rng.normal(size=3)) for _ in range(9)]
        q = A(x, y, r * .45) * m
        B.add(Shape(lambda p, q=q, r=r * m, N_=N_: np.maximum(np.max([(p - q) @ n for n in N_], axis=0) - r * .72, np.linalg.norm(p - q, axis=1) - r * 1.15).astype(np.float32), q - r * 1.2 * m, q + r * 1.2 * m), .0015)
    rubble = sculpted('Rubble', B, 6000, lambda p, n: mix(np.broadcast_to(TILE * .92, p.shape), WALL * .8, smooth(.45, .6, fbm(p * 9, 5, 3))), e=.008, seed=7, grain=1.2)
    for s, a in ((-1, 9), (1, -13)):                                           # pipes along the ceiling, one spitting sparks
        k.tube((s * 1.4, 2.70, 3.98), (s * 5.2, 2.70, 3.98), .10, K(150, 84, 62), METAL, 14)
        k.tube((s * 1.4, 2.50, 3.72), (s * 5.2, 2.50, 3.72), .065, IRON, METAL, 12)
        for x in (2.0, 3.4, 4.8):
            k.ring((s * x, 2.70, 3.98), .04, .14, .07, IRON * 1.2, METAL, 18, np.array([[0, 0, 1], [0, 1, 0], [-1, 0, 0.]]))
    for x, y, z, a, on in ((-2.35, .75, 3.62, -7, True), (2.35, .75, 3.66, 13, True)):   # strip lights, hanging by what is left of them
        c, s = np.cos(np.radians(a)), np.sin(np.radians(a))
        for q in (-.62, .62):
            k.tube((x + q * c, y, z + q * s + .05), (x + q * .9, y, HT), .012, DARK, METAL, 5)
        k.box((x, y, z + .05), (.80, .13, .05), IRON, METAL, 0, .01, R=np.array([[c, 0, -s], [0, 1, 0], [s, 0, c]]))
        w = [A(x + q * c - e * s, y + v * .10, z + q * s + e * c) * m for e in (0, -.035) for q, v in ((-.74, -1), (.74, -1), (.74, 1), (-.74, 1))]
        st.plain('Lamps', M['warm'], w, [(3, 2, 1, 0)[::-1], (4, 7, 6, 5), (0, 1, 5, 4)[::-1], (0, 4, 5, 1)[::-1]])
    finish(st, k, [lettuce, rubble])


# --- Maverick: his hangar, doors open on the evening's runway ---------------------------------------------------------------------------------------
def maverick(st, M, k):
    TIN, RED, WARN, IRON, OLIVE, HIDE, CREAM = K(116, 104, 124), K(198, 38, 42), K(250, 178, 38), STEEL * 1.05, K(104, 112, 62), K(112, 62, 46), K(242, 230, 206)
    rng = np.random.default_rng(77)
    INKY = K(40, 34, 48)
    shell(st, tiled(st, 'wall', 'panel', TIN, .28, 3), None, tiled(st, 'roof', 'panel', K(74, 66, 88), .3, 7), K(120, 60, 52), K(70, 62, 84), k)

    # his floor: concrete, oil, a painted star worn by his feet, the yellow line that goes out of the doors
    def ground(p):
        x, y = p[:, 0] / m, p[:, 1] / m
        P_ = np.stack([x, y, 0 * x], 1)
        a, b, g = fbm(P_ * .8, 5, 4), fbm(P_ * 5, 6, 4), fbm(P_ * 24, 7, 3)
        c = K(150, 138, 146) * (.62 + .16 * a + .30 * b + .16 * g)[:, None]
        gap = smooth(.020, .008, np.minimum(np.abs(np.mod(x + 1.3, 2.6) - 1.3), np.abs(np.mod(y + 1.0, 2.6) - 1.3)))
        worn = g + .6 * b < .92
        r, t = np.hypot(x, y + .05), np.arctan2(x, y + .05)
        q = np.abs(np.mod(t / (2 * np.pi / 5) + .5, 1) - .5) * 2 * np.pi / 5
        star = r * np.cos(q) + r * np.sin(q) * 1.376 < 1.62 * .53 * 1.90
        c = mix(c, K(86, 48, 96) * (.8 + .4 * b)[:, None], ((r < 2.16) & worn) * .85)
        c = mix(c, WARN * (.72 + .4 * b)[:, None], (((np.abs(r - 2.10) < .075) | (star & (r < 1.95))) & worn) * .95)
        line = (np.abs(np.abs(x - .15) - .10) < .045) & (y > 2.2) & worn
        c = mix(c, WARN * .9, line * .9)
        ha = (np.abs(y - 2.62) < .16) & (np.abs(x - .15) < 2.6)
        c = mix(c, np.where((np.mod((x + y) * 2.4, 1) < .5)[:, None], WARN, INKY) * (.75 + .4 * g)[:, None], (ha & worn) * .95)
        oil = np.max([smooth(1.05, .8, np.hypot((x - u) / w, (y - v) / h) + (b - .5) * .7) for u, v, w, h in ((-2.9, -.6, .8, .5), (2.6, -.9, .9, .5), (-1.1, -2.6, .9, .4), (3.9, .9, .5, .4))], axis=0)
        c = mix(c, c * .42, np.maximum(gap * .8, oil * .85))
        return c, -.004 * gap + .0015 * b, .80 - .55 * oil
    sheet(st, 'hangarfloor', 'Floor', ground, -(W2 + .3) * m, (W2 + .3) * m, -7.6 * m, 3.0 * m, 0, n=2048, h=1.0, gx=8, gy=8)

    # through the doors: the sun going down at the end of his runway, smoke still up from the last run
    CX, W_, H_ = .15, 2.55, 3.45

    def evening(u, v):
        X, Y = (u - .5) * 2 * W_, v * H_
        P_ = np.stack([X, Y, 0 * X], 1)
        hz = 1.42
        c = mix(np.broadcast_to(K(255, 206, 110), (len(u), 3)), K(255, 128, 72), smooth(hz, 2.05, Y))
        c = mix(mix(c, K(204, 74, 118), smooth(1.95, 2.75, Y)), K(86, 48, 136), smooth(2.6, 3.5, Y))
        sx, sz = -.92, 1.78
        d = np.hypot(X - sx, Y - sz)
        c = c + (np.exp(-d * 1.8) * .40)[:, None] * A(1, .78, .36)
        c = mix(c, K(255, 250, 214), smooth(.40, .385, d))
        n = fbm(P_ * A(.8, 3.4, 1), 6, 4)
        cl = smooth(.50, .62, n) * smooth(1.6, 2.0, Y)
        c = mix(c, mix(np.broadcast_to(K(255, 186, 120), (len(u), 3)), K(156, 74, 150), smooth(2.0, 3.0, Y)), cl * .75)
        h1, h2 = hz + .10 + .34 * fbm(np.stack([X * .9, 0 * X, 0 * X], 1), 4, 4), hz + .02 + .20 * fbm(np.stack([X * 1.6, 0 * X + 4, 0 * X], 1), 8, 4)
        c = mix(c, K(178, 74, 112), smooth(h1 + .012, h1 - .012, Y))
        c = mix(c, K(106, 48, 96), smooth(h2 + .012, h2 - .012, Y))
        for bx, s in ((1.62, 1.0), (2.05, .7)):                                # smoke standing up over the hills
            for i in range(9):
                q = np.hypot(X - bx - .10 * np.sin(i * 1.9) * s - .02 * i, Y - 1.60 - i * .115 * s) / ((.10 + .024 * i) * s)
                c = mix(c, mix(np.broadcast_to(K(98, 54, 98), (len(u), 3)), K(255, 152, 86), smooth(.9, -.2, q) * smooth(3, 0, i)), smooth(1, .86, q) * .92)
        t = np.clip((hz - Y) / hz, 0, 1)                                       # grass, then the strip coming to us
        gr = mix(np.broadcast_to(K(150, 98, 72), (len(u), 3)), K(84, 74, 62), t) * (.78 + .44 * fbm(np.stack([X / (t + .06), 1 / (t + .06), 0 * X], 1), 3, 4))[:, None]
        half = .14 + 1.75 * t
        strip = mix(np.broadcast_to(K(150, 96, 108), (len(u), 3)), K(92, 82, 104), t)
        ground_ = np.where((np.abs(X) < half)[:, None], strip, gr)
        z = 1 / (t + .07)
        ground_ = mix(ground_, CREAM, ((np.abs(X) < .045 * half + .004) & (np.mod(z * 1.5, 1) < .55) & (t > .02)) * .95)
        ground_ = mix(ground_, CREAM, (np.abs(np.abs(X) - half * .93) < .018 * half + .002) * .8)
        glow = np.exp(-((X - sx * (1 - t)) / (.10 + .5 * t)) ** 2) * smooth(1, .1, t)
        ground_ = ground_ + (glow * .32)[:, None] * A(1, .72, .34)
        c = np.where((Y < hz)[:, None], ground_, c)
        for i in range(9):                                                     # lamps down both sides
            t_ = 1 / (1.5 + i * 1.15) ** 1.15
            for s in (-1, 1):
                q = np.hypot(X - s * (.14 + 1.75 * t_) * 1.06, Y - hz * (1 - t_) - .03 * t_)
                c = mix(c, K(255, 244, 190), smooth(.012 + .040 * t_, .004, q))
                c = c + (np.exp(-q / (.03 + .08 * t_)) * .5)[:, None] * A(1, .6, .2)
        ink = K(66, 32, 74)                                                    # the tower, a sock, two friends coming home
        tw = ((np.abs(X - 1.10) < .075) & (Y > hz) & (Y < 2.02)) | ((np.abs(X - 1.10) < .20 - .10 * np.abs(Y - 2.12)) & (Y > 2.00) & (Y < 2.24)) | ((np.abs(X - 1.10) < .012) & (Y < 2.46) & (Y > 2.2))
        c = mix(c, ink, tw * 1.0)
        c = mix(c, K(255, 226, 130), ((np.abs(X - 1.10) < .15) & (np.abs(Y - 2.13) < .045) & (np.mod(X * 14, 1) > .16)) * 1.0)
        c = mix(c, ink, ((np.abs(X + 1.92) < .013) & (Y > hz - .3) & (Y < 2.02)) * 1.0)
        l = (X + 1.92) / .50
        c = mix(c, np.where((np.mod(l * 5, 2) < 1)[:, None], RED, CREAM), ((l > 0) & (l < 1) & (np.abs(Y - 1.96 + .06 * l ** 2 * 2 + .02 * np.sin(l * 9)) < .075 * (1 - .5 * l))) * 1.0)
        for bx, by, s in ((-.10, 2.72, .26), (.42, 2.92, .18), (-1.65, 2.90, .15)):
            dx, dy = (X - bx) / s, (Y - by) / s
            wing = (np.abs(dy - .34 * np.sin(np.minimum(np.abs(dx), 1) * 3.0) + .08) < .10 * (1.05 - np.abs(dx))) & (np.abs(dx) < 1)
            c = mix(c, ink, (wing | (np.hypot(dx / .16, dy / .13) < 1) | (np.hypot((dx + .22) / .20, (dy - .02) / .05) < 1)) * 1.0)
        return c
    quad(st, 'Outside', picture(st, 'glow_evening', evening, 1500, 1000), (CX, 2.96, H_ / 2), 2 * W_, H_)
    # the doors themselves, run back on their rail
    door = tiled(st, 'door', 'plank', K(150, 66, 56), .22, 9)
    for s in (-1, 1):
        x = CX + s * (W_ + .62)
        for i in range(9):
            q = x - .68 + (i + .5) * 1.36 / 9
            k.box((q, 2.72 - .035 * (i % 2), H_ / 2), (1.36 / 18 + .004, .05, H_ / 2), K(156, 66, 54) * (1 - .12 * (i % 2)), METAL, 2, .006)
        for z in (.16, H_ - .16):
            k.box((x, 2.64, z), (.70, .05, .10), IRON, METAL, 0, .008)
        k.beam((x - s * .62, 2.63, .26), (x + s * .62, 2.63, H_ - .26), .14, .05, IRON, METAL, up=(0, 1, 0))
        for i in range(9):                                                     # the edge you must not walk into
            k.box((CX + s * (W_ - .04), 2.66, .20 + i * .385), (.075, .09, .1925), WARN if i % 2 else INKY, METAL, 2, .004)
        k.tube((x - .4, 2.60, H_ + .12), (x - .4, 2.72, H_ + .12), .10, IRON * 1.2, METAL, 16)
        k.tube((x + .4, 2.60, H_ + .12), (x + .4, 2.72, H_ + .12), .10, IRON * 1.2, METAL, 16)
    k.beam((CX, 2.10, -.03), (CX, 2.86, .27), 2 * W_, .05, K(150, 138, 146) * .8, METAL)       # a ramp up to the strip
    k.box((0, 2.72, H_ + .14), (W2, .10, .07), IRON, METAL, 0, .008)
    k.box((0, 2.84, H_ + .52), (W2, .10, .34), K(128, 58, 52), METAL, 0, .01)

    # over the doors, his badge: a gold star with wings, as on his jacket
    c0 = A(CX, 2.70, H_ + .46)
    for i in range(5):
        a0 = np.pi / 2 + i * 2 * np.pi / 5
        o, l, r = (c0 + A(q * np.cos(t), 0, q * np.sin(t)) for q, t in ((.33, a0), (.135, a0 + .628), (.135, a0 - .628)))
        up_ = c0 - A(0, .10, 0)
        st.plain('Badge', M['gold'], [q * m for q in (o, l, r, up_, c0 + A(0, .04, 0))], [(0, 1, 3), (0, 3, 2)])
    for s in (-1, 1):
        for i in range(5):
            z = .15 - i * .085
            k.beam(c0 + A(s * .26, -.01, z * .7), c0 + A(s * (1.30 - i * .17), -.02, z + .02), .075, .05, K(236, 176, 66) * (1 - .05 * i), METAL, up=(0, -1, 0))

    # bombs. Red, a skull, a fuse: he paints each one himself
    def face(u, v):
        X, Y = (u - .5) * 6.0, (v - .47) * 3.0
        c = K(206, 36, 40) * (.86 + .22 * fbm(np.stack([X, Y, 0 * X], 1) * 2, 3, 3) + .16 * smooth(.55, .95, v))[:, None]
        c = mix(c, K(118, 18, 30), (np.abs(v - .20) < .018) * .8)
        for x0 in (0, -2.9, 2.9):
            c = mix(c, CREAM, skull((X - x0) / 1.02, Y / 1.02))
        return c
    paint = picture(st, 'bombface', face, 1024, 512)
    spark = st.material('glow_spark', (1.0, .78, .30))

    def bomb(x, y, z, r, a=0.0, lit=False):
        ball(st, 'Bombs', paint, (x, y, z), r, a=a)
        k.tube((x, y, z + r * .90), (x, y, z + r * 1.20), r * .32, INKY, METAL, 16)
        k.ring((x, y, z + r * 1.02), r * .2, r * .37, r * .08, INKY * 1.5, METAL, 16)
        q = A(x, y, z + r * 1.18)
        for j in range(5):
            e = q + norm(A(.55 * j * .35, -.1, 1 - .32 * j)) * r * .20
            k.tube(q, e, r * .085, K(226, 150, 62) * (1 if j % 2 else .8), CLOTH, 8)
            q = e
        if lit:
            for j in range(7):
                d = norm(A(np.cos(j * .9), -.2, np.sin(j * .9))) * r * .34
                w = norm(np.cross(d, A(0, 1, 0))) * r * .05
                st.plain('Lamps', spark, [q * m, (q + d * .4 + w) * m, (q + d) * m, (q + d * .4 - w) * m], [(0, 1, 2, 3), (3, 2, 1, 0)])
    # the rack, three shelves of them; one gap where today's went
    k.at((-3.30, 2.02, 0), 14)
    R = rotz(np.radians(14))
    for x in (-.92, .92):
        for y in (-.24, .24):
            k.box((x, y, 1.18), (.045, .045, 1.18), IRON * 1.1, METAL, 2, .005)
        k.beam((x, -.24, .30), (x, .24, 1.0), .05, .03, IRON, METAL)
    for i, z in enumerate((.22, .98, 1.74)):
        k.box((0, 0, z), (.95, .30, .035), IRON, METAL, 0, .006)
        for j in range(10):
            k.box((-.855 + j * .19, -.31, z), (.095, .02, .06), WARN if j % 2 else INKY, METAL, 0, .003)
    k.at()
    for i, z in enumerate((.255, 1.015, 1.775)):
        for j in range(3):
            if (i, j) != (1, 2):
                q = A(-3.30, 2.02, 0) + R @ A(-.58 + j * .58, -.03, z + .26)
                bomb(*q, .26, a=14 + rng.uniform(-22, 22))
    bomb(-1.08, 1.75, .24, .24, a=-8)

    # the big one, on its trolley: he is saving it
    k.at((-2.28, .95, 0), 16)
    for y in (-.20, .20):
        k.box((0, y, .24), (.86, .05, .05), OLIVE, METAL, 0, .008)
    for x in (-.55, .60):
        k.box((x, 0, .30), (.07, .30, .06), OLIVE * .9, METAL, 1, .008)
        for y in (-.29, .29):
            k.tube((x, y - .035, .13), (x, y + .035, .13), .13, DARK, CLOTH, 18)
            k.tube((x, y - .04, .13), (x, y + .04, .13), .055, WARN, METAL, 12)
        k.box((x, -.24, .42), (.06, .05, .12), OLIVE, METAL, 2, .008)
    k.tube((-.86, 0, .26), (-1.28, 0, .60), .028, IRON * 1.2, METAL, 10)
    k.tube((-1.28, -.14, .60), (-1.28, .14, .60), .030, RED, METAL, 10)
    for i in range(4):
        d = A(0, np.cos(np.pi / 4 + i * np.pi / 2), np.sin(np.pi / 4 + i * np.pi / 2))
        k.beam(A(-.50, 0, .70) + d * .27, A(-.86, 0, .70) + d * .27, .24, .025, IRON * 1.1, METAL, up=np.cross(d, A(1, 0, 0)))
    k.ring((-.78, 0, .70), .355, .385, .20, RED, METAL, 32, np.array([[0, 0, 1], [0, 1, 0], [-1, 0, 0.]]))
    k.at()
    prof = np.array([(-.72, .16), (-.66, .175), (-.50, .235), (-.30, .30), (-.05, .345), (.30, .355), (.52, .345), (.68, .30), (.80, .22), (.875, .13), (.90, .02)])

    def shellpaint(u, v):                                                      # u once round it, the skull facing us; v tail to nose
        X = -.72 + 1.62 * v
        P_ = np.stack([np.cos(u * 6.283), np.sin(u * 6.283), X * 3], 1)
        c = RED * (.84 + .30 * fbm(P_ * 2, 3, 4))[:, None]
        c = mix(c, K(118, 18, 30), np.maximum(smooth(.012, .006, np.abs(X - .56)), smooth(.012, .006, np.abs(X + .40))))
        c = np.where((np.abs(X + .16) < .10)[:, None], np.where((np.mod(u * 12 + X * 3.2, 1) < .5)[:, None], WARN, INKY), c)
        c = np.where((X > .795)[:, None], BRASS * 1.3, c)
        return mix(c, CREAM, skull((X - .26) / .46, (u - .5) * 2.23 / .46))
    n, R = 40, rotz(np.radians(16))
    a = np.linspace(0, 2 * np.pi, n + 1)
    way = np.stack([0 * a, np.cos(a), -np.sin(a)], 1)
    sl = -np.gradient(prof[:, 1], prof[:, 0])
    V = np.array([A(-2.28, .95, .70) + R @ (A(x, 0, 0) + w * r) for x, r in prof for w in way]) * m
    N_ = np.array([R @ norm(w + A(q, 0, 0)) for q in np.clip(sl, -4, 4) for w in way])
    U = [(q / (2 * np.pi), (x + .72) / 1.62) for x, _ in prof for q in a]
    st.add('Warhead', picture(st, 'warhead', shellpaint, 1024, 512), V, N_, U, outward(V, N_, [q for i in range(len(prof) - 1) for j in range(n) for b in (i * (n + 1) + j,) for q in ((b, b + 1, b + n + 2), (b, b + n + 2, b + n + 1))]))

    # the board: the route in string, a cross where it ends
    def plan(u, v):
        X, Y = u * 1.9, v * 1.3
        P_ = np.stack([X, Y, 0 * X], 1)
        c = K(176, 126, 80) * (.72 + .45 * fbm(P_ * 14, 3, 3))[:, None]
        on = (np.abs(X - .92) < .78) & (np.abs(Y - .66) < .52)
        land = fbm(P_ * 1.9, 12, 4)
        mp = mix(np.broadcast_to(K(150, 190, 188), P_.shape), mix(np.broadcast_to(K(222, 206, 150), P_.shape), K(162, 172, 104), smooth(.54, .62, land)), smooth(.47, .48, land))
        mp = mix(mp, K(110, 90, 72), smooth(.008, .003, np.abs(np.mod(land * 9, 1) / 9 - .055)) * .5)
        mp = mix(mp, mp * .82, (np.minimum(np.mod(X * 5, 1), np.mod(Y * 5, 1)) < .035) * 1.0)
        c = mix(c, mp * (.86 + .2 * fbm(P_ * 5, 6, 3))[:, None], on * 1.0)
        tx, ty = 1.30, .84
        r = np.hypot(X - tx, Y - ty)
        c = mix(c, RED, (((np.abs(r - .15) < .015) | (np.abs(r - .07) < .013) | ((np.minimum(np.abs(X - tx), np.abs(Y - ty)) < .008) & (r < .22)))) * 1.0)
        for (ax, ay), (bx, by) in (((.28, .34), (.66, .52)), ((.66, .52), (.88, .98)), ((.88, .98), (1.30, .84))):
            l = np.hypot(bx - ax, by - ay)
            t = np.clip(((X - ax) * (bx - ax) + (Y - ay) * (by - ay)) / l ** 2, 0, 1)
            c = mix(c, K(212, 40, 44), (np.hypot(X - ax - t * (bx - ax), Y - ay - t * (by - ay)) < .009) * 1.0)
        for ax, ay in ((.28, .34), (.66, .52), (.88, .98)):
            c = mix(c, WARN, (np.hypot(X - ax, Y - ay) < .026) * 1.0)
        for x, y, w, h, a in ((1.68, 1.02, .13, .17, .1), (1.70, .52, .12, .15, -.12), (.20, 1.04, .11, .14, .08)):     # photographs of the target, before and after
            dx, dy = (X - x) + a * (Y - y), (Y - y) - a * (X - x)
            c = mix(c, CREAM, ((np.abs(dx) < w) & (np.abs(dy) < h)) * 1.0)
            c = mix(c, np.where((np.hypot(dx / .06, (dy + .02) / .05) < 1)[:, None], K(255, 170, 70), K(92, 84, 96)), ((np.abs(dx) < w - .02) & (np.abs(dy - .02) < h - .04)) * 1.0)
        return c
    k.at((3.05, 2.18, 0), -12)
    R = rotz(np.radians(-12))
    for x in (-.86, .86):
        k.beam((x, .22, 0), (x, .02, 2.50), .08, .06, HIDE * 1.2, WOOD)
    k.box((0, .05, 1.72), (1.04, .035, .74), HIDE * 1.35, WOOD, 0, .01)
    k.at()
    quad(st, 'Plan', picture(st, 'plan', plan, 1140, 780), tuple(A(3.05, 2.18, 0) + R @ A(0, -.01, 1.72)), 1.9, 1.3, -12)

    # his bench: goggles, a paint tin, a brush, a half-painted bomb
    k.at((3.72, 1.18, 0), -20)
    k.box((0, 0, .84), (.86, .40, .045), HIDE * 1.5, WOOD, 0, .01)
    for x in (-.74, .74):
        for y in (-.30, .30):
            k.box((x, y, .40), (.05, .05, .40), HIDE * 1.2, WOOD, 2, .006)
    k.box((0, .02, .26), (.76, .32, .03), HIDE * 1.2, WOOD, 0, .006)
    k.tube((.34, -.10, .885), (.34, -.10, 1.07), .095, CREAM * .9, METAL, 18)
    k.tube((.34, -.10, 1.06), (.34, -.10, 1.075), .085, RED, METAL, 18)
    k.tube((.52, -.22, .91), (.80, -.05, .91), .014, HIDE * 1.7, WOOD, 8)
    for s in (-1, 1):
        k.ring((-.62 + s * .10, -.22, .93), .055, .092, .06, HIDE * 1.1, CLOTH, 18, np.array([[1, 0, 0], [0, .5, .866], [0, -.866, .5]]))
        k.tube((.05 + s * .16, .10, .30), (.05 + s * .16, .10, .56), .075, RED * .95, CLOTH, 14)
        k.tube((.05 + s * .16, .10, .56), (.06 + s * .16, .09, .66), .012, CREAM, CLOTH, 6)
    k.at()
    R = rotz(np.radians(-20))
    for s in (-1, 1):
        lens = st.material('glow_lens', (1.0, .62, .16)) if s < 0 else lens
        q = A(3.72, 1.18, 0) + R @ A(-.62 + s * .10, -.245, .948)
        d = R @ A(0, -.866, .5)
        u_ = R @ A(1, 0, 0); w_ = np.cross(d, u_)
        st.plain('Lamps', lens, [(q + (u_ * np.cos(a) + w_ * np.sin(a)) * .062) * m for a in np.arange(14) * np.pi / 7], [tuple(range(14)), tuple(range(14))[::-1]])
    bomb(*(A(3.72, 1.18, 0) + R @ A(-.12, .06, 1.115)), .23, a=-26)

    # a propeller off something that did not make it, and his parachute hung up to dry
    k.at((-4.95, .55, 2.45), 90)
    for a in (28, 208):
        d = A(np.cos(np.radians(a)), 0, np.sin(np.radians(a)))
        for t0, t1, w in ((.08, .36, .16), (.36, .70, .22), (.70, .96, .19), (.96, 1.12, .12)):
            k.beam(d * t0, d * t1, w, .05, HIDE * 1.7 if t1 < 1.0 else WARN, WOOD, .02, up=(0, 1, .25))
    k.tube((0, .06, 0), (0, -.13, 0), .13, BRASS, METAL, 22, .07)
    k.at()
    gore = [picture(st, f'silk_{i}', lambda u, v, c=c: c * (.70 + .30 * np.sin(np.pi * u) + .22 * v)[:, None], 64, 128) for i, c in enumerate((CREAM, K(236, 116, 48)))]
    top, n = A(2.1, .15, 4.20), 12
    for i in range(n):
        ring = lambda j, a: top + A(1.72 * np.sin(j / 6 * 1.45) * np.cos(a), 1.35 * np.sin(j / 6 * 1.45) * np.sin(a), -.95 * (1 - np.cos(j / 6 * 1.45)) + .06 * (1 - np.cos(a * n)) * j / 6 * 0)
        a0, a1 = i * 2 * np.pi / n, (i + 1) * 2 * np.pi / n
        V = [ring(j, a) * m for j in range(7) for a in (a0, a1)]
        st.plain('Silk', gore[i % 2], V, [q for j in range(6) for q in ((2 * j, 2 * j + 1, 2 * j + 3, 2 * j + 2), (2 * j + 2, 2 * j + 3, 2 * j + 1, 2 * j))],
                 [q for j in range(6) for q in ([(0, 1 - j / 6), (1, 1 - j / 6), (1, 1 - (j + 1) / 6), (0, 1 - (j + 1) / 6)], [(0, 1 - (j + 1) / 6), (1, 1 - (j + 1) / 6), (1, 1 - j / 6), (0, 1 - j / 6)])])

    # sandbags by the door, a barrel of herring: he never flies hungry
    S = Field(A(1.45, -.5, -.02) * m, A(5.1, 2.8, 1.5) * m, .0068 if kit.QUICK else .0038, far=.02)
    for row, (n, z) in enumerate(((3, .12), (2, .33), (1, .54))):
        for i in range(n):
            q = A(1.78 + row * .20 + i * .42 + rng.uniform(-.03, .03), 2.36 + rng.uniform(-.04, .04), z)
            S.add(rough(box(q * m, A(.225, .16, .105) * m, .085 * m), .0022, 14, row * 5 + i), .0015)
    HX, HY = 4.62, .10
    fish = []
    for i in range(9):
        a = i * 2.4
        o = A(HX + .17 * np.cos(a) * (i > 0), HY + .17 * np.sin(a) * (i > 0), .72)
        d = norm(A(.42 * np.cos(a), .30 * np.sin(a) - .22, 1))
        L = rng.uniform(.38, .50)
        w = norm(np.cross(d, A(0, 1, 0)))
        N_ = np.stack([w, np.cross(d, w), d], 1)
        S.add(ell((o + d * L * .50) * m, A(.085, .050, L * .52) * m, N_), .002)
        for s in (-1, 1):                                                      # tail up
            S.add(cone((o + d * L * .98) * m, (o + d * (L + .15) + w * s * .10) * m, .016 * m, .026 * m), .006)
        fish.append((o, d, L))
    O_, D_, = np.array([q[0] for q in fish]), np.array([q[1] for q in fish])

    def dye(p, n):
        q = p / m
        side = np.min(np.abs(np.einsum('ijk,jk->ij', q[:, None] - O_[None], np.cross(D_, A(0, 1, 0)))), axis=1)
        silver = mix(np.broadcast_to(K(196, 214, 226), p.shape), K(70, 112, 150), smooth(.02, .07, side))
        return np.where((q[:, 0] > 3.9)[:, None], silver, K(196, 164, 112) * (.80 + .3 * fbm(p * 60, 4, 2))[:, None])
    soft = sculpted('Stores', S, 7000, dye, e=.006, seed=3, grain=.7, wet=.45)
    for a, b, r0, r1 in ((0, .5, .30, .36), (.5, 1, .36, .30)):
        k.tube((HX, HY, .80 * a), (HX, HY, .80 * b), r0, HIDE * 1.5, WOOD, 20, r1)
    for a, r in ((.10, .33), (.34, .365), (.66, .365), (.92, .33)):
        k.ring((HX, HY, .80 * a), .26, r + .012, .05, IRON, METAL, 24)
    crate(k, (-4.55, .95, 0), .62, OLIVE * 1.1, 12, IRON)
    crate(k, (2.15, 1.55, 0), .55, OLIVE * 1.15, -18, IRON)
    bomb(2.15, 1.55, .55 + .20, .20, a=10)

    # tin shades along the ridge
    for x, y in ((-1.95, .85), (-3.85, .55), (3.9, .85)):
        lampshade(st, k, M, x, y, 3.30, OLIVE * .95, .36)
    finish(st, k, [soft])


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


def cutout(st, name, fn, w=512, h=512):
    """A flat picture with holes: fn(x, y) -> colours, how much is there (0..1)."""
    import tempfile
    y, x = np.mgrid[:h, :w]
    c, a = fn(((x + .5) / w).ravel(), (1 - (y + .5) / h).ravel())
    p = os.path.join(tempfile.gettempdir(), f'_cut{os.getpid()}.png')
    png_save(np.concatenate([np.clip(c, 0, 1), np.clip(a, 0, 1)[:, None]], 1).reshape(h, w, 4).astype(np.float32), p)
    with open(p, 'rb') as f:
        b = f.read()
    os.remove(p)
    return st.material(name, maps=[b], cut=True)


def hexa(X, Y):
    """How far out a place is, in hexagons (1: the edge of one a unit from middle to corner, standing on a corner)."""
    X, Y = np.abs(X), np.abs(Y)
    return np.maximum(X / .866, X * .577 + Y)


def morana(st, M, k):
    """Her armoured carriage at night, on the way to the next hive. Deeper than the other rooms (its wall is 6 m behind her), so that everything
    in it stands in the gap between the list of fighters and the skin card: at that wall, x from -2.7 to 1.8."""
    YW, ZT = 6.0, 3.38                                                      # the long wall, and where the roof starts to curve
    GREEN, GUN, RUST, HIDE, TEAL, FUR = K(58, 104, 92), K(94, 100, 112), K(112, 66, 40), K(122, 62, 44), K(46, 132, 134), K(236, 218, 184)
    TANK, INKY, RED, PAPER, HAZ = K(176, 128, 58), K(30, 32, 40), K(176, 34, 40), K(222, 198, 150), K(245, 225, 26)
    WX, WZ, WW, WH = -.36, 2.33, 2.10, 1.46                                 # the window: middle, width, height
    SX, SY = 1.38, 5.18                                                     # the stove
    LX, LY, LZ = -1.92, 4.80, 3.22                                          # the lamp
    rng = np.random.default_rng(99)

    # painted steel: plates and their rivets, rust under the seams, the stove's and the lamp's light on it
    def steel(X, Z):
        P_ = np.stack([X, Z, 0 * X], 1)
        a, b, g = fbm(P_ * .9, 5, 4), fbm(P_ * 4, 6, 4), fbm(P_ * 26, 7, 3)
        c = GREEN * (.52 + .30 * a + .22 * b + .10 * g)[:, None]
        e = np.minimum(np.abs(np.mod(X + .35, 1.32) - .66), np.abs(Z - 1.34))
        run = fbm(np.stack([X * 9, Z * .8, 0 * X], 1), 11, 4)
        c = mix(c, RUST * .82 * (.6 + .6 * g)[:, None], smooth(.645, .78, .55 * b + .45 * run + .20 * smooth(.30, 0, e) + .14 * smooth(.7, 0, Z)) * .85)
        c = mix(c, c * .35, smooth(.016, .006, e))
        c = mix(c, c * 1.45, smooth(.030, .018, e) * smooth(.012, .020, e) * .6)
        riv = np.minimum(np.hypot(np.abs(np.abs(np.mod(X + .35, 1.32) - .66) - .055), np.mod(Z, .16) - .08), np.hypot(np.mod(X, .16) - .08, np.abs(np.abs(Z - 1.34) - .055)))
        c = mix(c, c * 1.7 + .02, smooth(.018, .010, riv) * .8)
        c = c * (.62 + .38 * smooth(0, .9, Z))[:, None]
        c = c + (np.exp(-np.hypot(X - SX, (Z - .55) * 1.1) * 2.3) * .30)[:, None] * A(1, .46, .14)
        c = c + (np.exp(-np.hypot(X - LX, Z - LZ + .35) * 1.7) * .24)[:, None] * A(1, .82, .44)
        return c
    L = 2 * W2
    quad(st, 'Shell', picture(st, 'carriage', lambda u, v: steel(u * L - W2, v * ZT), 2048, 768), (0, YW, ZT / 2), L, ZT)
    n = 10                                                                  # the roof comes over in a curve
    t = np.arange(n + 1) / n * np.pi / 2
    cy, cz = YW - 1.7 * (1 - np.cos(t)), ZT + 1.1 * np.sin(t)
    V = np.array([(x, y, z) for y, z in zip(cy, cz) for x in (-W2, W2)]) * m
    N_ = np.array([norm(A(0, -np.cos(q) / 1.7, -np.sin(q) / 1.1)) for q in t for _ in (0, 1)])
    F = np.array([f for i in range(n) for f in ((2 * i, 2 * i + 1, 2 * i + 3), (2 * i, 2 * i + 3, 2 * i + 2))])
    st.add('Shell', picture(st, 'carriageroof', lambda u, v: steel(u * L - W2, ZT + v * 1.6 * 0 + .9 + v) * (.80 - .30 * v)[:, None], 1024, 256), V, N_, [(u, i / n) for i in range(n + 1) for u in (0, 1)], F)
    side = tiled(st, 'side', 'panel', K(48, 84, 78), .28, 3)
    roof = tiled(st, 'roof', 'panel', K(40, 58, 62), .30, 7)
    mid, half = (YW - 3.0) / 2, (YW + 3.0) / 2
    for mat, c, h, f in ((side, (-W2 - .15, mid, HT / 2), (.15, half, HT / 2 + .1), 'r'), (side, (W2 + .15, mid, HT / 2), (.15, half, HT / 2 + .1), 'l'),
                         (roof, (0, .6, ZT + 1.1 + .15), (W2, 3.7, .15), 'u'), (side, (0, YF_ + .1, HT + .75), (W2 + .3, .12, .75), 'f')):
        wall(st, 'Shell', mat, A(*c) * m, tuple(A(*h) * m), faces=f)
    for x in (-W2 + .28 - .55, W2 - .28 + .55):
        wall(st, 'Shell', side, A(x, YF_ + .1, HT / 2) * m, tuple(A(.32, .32, HT / 2) * m), faces='flr')
    for x in (-W2 + .02, W2 - .02):
        k.box((x, YF_ - .02, HT / 2), (.16, .26, HT / 2), GUN * .8, METAL, 2, .006)
        k.box((x, YF_ - .04, .30), (.24, .34, .30), GUN * .6, METAL, 2, .008)
    k.box((0, YF_ - .02, HT + .02), (W2 + .2, .24, .17), GUN * .8, METAL, 0, .006)
    # its ribs, the beam they spring from, the skirting
    k.box((0, YW - .06, ZT), (W2, .07, .075), GUN * .75, METAL, 0, .006)
    k.box((0, YW - .05, .13), (W2, .06, .13), GUN * .6, METAL, 0, .006)
    for i in range(33):
        x = -W2 + .2 + i * .32
        k.tube((x, YW - .12, ZT), (x, YW - .155, ZT), .020, GUN, METAL, 6)
        k.tube((x, YW - .10, .17), (x, YW - .135, .17), .018, GUN * .9, METAL, 6)
    for x in (-4.95, -3.63, -2.31, -.99, .33, 1.65, 2.97, 4.29):
        for i in range(n):
            k.beam((x, cy[i] - .04, cz[i] - .02), (x, cy[i + 1] - .04, cz[i + 1] - .02), .10, .09, GUN * .78, METAL, up=(1, 0, 0))
    for x in (-4.95, -3.63, 2.97, 4.29):
        k.box((x, YW - .05, ZT / 2), (.065, .06, ZT / 2), GUN * .72, METAL, 2, .005)
    for s in (-1, 1):                                                       # a heavy door at each end
        k.box((s * (W2 - .05), 2.4, 1.25), (.06, .75, 1.25), GUN * .7, METAL, 2, .01)
        k.box((s * (W2 - .10), 2.4, 1.25), (.05, .60, 1.08), GREEN * .8, METAL, 2, .01)
        k.box((s * (W2 - .16), 1.95, 1.15), (.03, .04, .16), TANK, METAL, 2, .006)

    # riveted floor plates and the worn red runner along the wall
    def ground(p):
        x, y = p[:, 0] / m, p[:, 1] / m
        P_ = np.stack([x, y, 0 * x], 1)
        a, b, g = fbm(P_ * .9, 5, 4), fbm(P_ * 5, 6, 4), fbm(P_ * 24, 7, 3)
        c = K(74, 82, 92) * (.50 + .26 * a + .30 * b + .14 * g)[:, None]
        ex, ey = np.abs(np.mod(x + .75, 1.5) - .75), np.abs(np.mod(y + .2, 1.8) - .9)
        e = np.minimum(.75 - ex, .9 - ey)
        riv = np.minimum(np.hypot(.75 - ex - .09, np.mod(y, .225) - .1125), np.hypot(.9 - ey - .09, np.mod(x, .25) - .125))
        c = mix(c, c * .30, smooth(.022, .010, e))
        c = mix(c, c * 1.7, smooth(.026, .016, riv) * .8)
        c = c + (np.exp(-np.hypot(x - SX, y - SY + .5) * 1.5) * .34)[:, None] * A(1, .46, .14)
        nap = fbm(P_ * 40, 9, 3)
        q = np.abs(y - 3.75 - .05 * np.sin(x * 1.7) - .03 * np.sin(x * 4.1))
        rug = K(150, 36, 44) * (.60 + .50 * nap + .24 * b)[:, None]
        rug = mix(rug, K(204, 128, 66) * (.7 + .4 * nap)[:, None], smooth(.030, .020, np.abs(q - .56)))
        rug = mix(rug, rug * .55, smooth(.55, .70, b) * smooth(.5, 0, q) * .7)
        on = smooth(.68, .67, q) * ((x > -2.18) | ((x > -2.30) & (np.mod(y * 22, 1) > .35)))
        rug = mix(rug, K(204, 128, 66), smooth(-2.13, -2.18, x))
        c = mix(c, c * .45, smooth(.80, .66, q) * (1 - on) * (x > -2.3) * .8)
        return mix(c, rug, on), .004 * smooth(.024, .014, riv) * (1 - on) - .004 * smooth(.022, .010, e) * (1 - on) + .004 * on * nap, np.where(on > .5, .95, .38 + .3 * b)
    sheet(st, 'trainfloor', 'Floor', ground, -(W2 + .3) * m, (W2 + .3) * m, -7.6 * m, YW * m, 0, n=2048, h=1.0, gx=8, gy=8)

    # the window. Far off, the hive she is going to; the forest and the snow go by in front of it (menu_arena.json "scroll")
    HZ = .29

    def taiga(u, v):
        X, Y = (u - .5) * WW, v
        P_ = np.stack([X, Y, 0 * X], 1)
        f = fbm(P_ * A(1.6, 4.5, 1), 3, 5)
        c = mix(np.broadcast_to(K(112, 146, 190), (len(u), 3)), K(34, 54, 100), smooth(HZ, .95, Y))
        c = mix(c, c * .66, smooth(.48, .66, f) * .8)
        c = c + (np.exp(-np.hypot((X - .32) * 1.5, (Y - .50) * 1.3) * 4.0) * .26)[:, None] * A(.62, .78, 1)
        h = HZ + .035 + .055 * np.abs(np.mod(X * 21 + .6 * np.sin(X * 9), 1) - .5) * 2 + .05 * fbm(np.stack([X * 3, 0 * X, 0 * X], 1), 5, 3)
        # the hive: a leaning tower of swollen tiers, a crown of horns, a few lamps still lit
        z = np.clip((Y - HZ + .02) / .56, 0, 1)
        cx = .33 + .10 * z + .025 * np.sin(z * 5)
        wide = (.120 + .125 * np.sin(np.clip(z * 1.10 - .12, 0, 1) * np.pi) ** 1.2) * (1 + .11 * np.abs(np.sin(z * 25)))
        on = (np.abs(X - cx) < wide * smooth(1.0, .94, z)) & (Y > HZ - .02) & (z < .995)
        for d, tall, w in ((-.10, .11, .022), (-.02, .15, .026), (.07, .12, .022)):
            q = (Y - HZ - .49) / tall
            on |= (np.abs(X - .43 - d - .03 * q) < w * (1 - q)) & (q > -.4) & (q < 1)
        side_ = np.clip((X - cx) / np.maximum(wide, .01), -1, 1)
        hive = mix(np.broadcast_to(K(24, 30, 60), (len(u), 3)), K(70, 88, 132), smooth(-.15, -1, side_)) * (.72 + .36 * np.abs(np.sin(z * 25)))[:, None]
        c = mix(c, hive, on * 1.0)
        for x, y, r in ((.36, .47, .014), (.44, .52, .011), (.31, .58, .013), (.41, .64, .015), (.49, .60, .010), (.37, .73, .012), (.46, .72, .011), (.33, .36, .013), (.40, .40, .010)):
            q = np.hypot((X - x), (Y - y) * WH)
            c = c + (np.exp(-q / .022) * .55)[:, None] * A(1, .56, .10)
            c = mix(c, K(255, 206, 96), smooth(r, r * .6, q))
        c = mix(c, K(48, 68, 110), smooth(h + .006, h - .006, Y))
        snow = mix(np.broadcast_to(K(120, 150, 196), (len(u), 3)), K(186, 208, 234), smooth(HZ, 0, Y)) * (.84 + .24 * fbm(P_ * A(3, 12, 1), 8, 4))[:, None]
        return mix(c, snow, smooth(HZ + .012, HZ - .012, Y + .02 * np.sin(X * 5)))
    quad(st, 'Outside', picture(st, 'glow_taiga', taiga, 1200, 808), (WX, YW - .015, WZ), WW, WH)

    def pines(at, lo, hi, base, dark, light, seed):                         # at: where across a width, the picture's two ends meeting
        g_ = np.random.default_rng(seed)
        T = [(x, g_.uniform(lo, hi), g_.uniform(0, 9)) for x in at]

        def f(u, v):
            c, on = np.broadcast_to(dark, (len(u), 3)).copy(), np.zeros(len(u), bool)
            for x, tall, ph in T:
                dx = (np.mod(u - x + .5, 1) - .5) * WW / WH
                q = np.clip((v - base) / tall, 0, 1)
                tier = np.mod(q * 7 + .10 * np.sin(dx * 60 + ph), 1)
                w = tall * .235 * (1 - q) ** .85 * (1.18 - .55 * tier) + .012 * tall
                in_ = (np.abs(dx) < w) & (v > base - .02) & (v < base + tall)
                in_ |= (np.abs(dx) < .025 * tall) & (v > base - .08) & (v < base + .1)
                cap = smooth(.42, .06, tier) * (.55 + .45 * smooth(.2, -.6, dx / np.maximum(w, 1e-3)))
                c = np.where(in_[:, None], mix(np.broadcast_to(dark, c.shape), light, cap * (np.abs(dx) > .03 * tall)), c)
                on |= in_
            hump = base + .042 + .025 * np.sin(u * 2 * np.pi * 2 + seed) + .015 * np.sin(u * 2 * np.pi * 5)
            on_ = v < hump
            return np.where(on_[:, None], mix(np.broadcast_to(light, c.shape), light * .72, smooth(hump, 0, v)), c), (on | on_) * 1.0
        return f
    quad(st, 'Outside', cutout(st, 'glow_pinesfar', pines((.13, .29, .40, .52, .83, .97), .20, .32, .17, K(40, 58, 98), K(124, 152, 196), 4), 1024, 690), (WX, YW - .025, WZ), WW, WH)
    quad(st, 'Outside', cutout(st, 'glow_pinesnear', pines((.10, .91), .60, .74, .07, K(20, 32, 62), K(158, 184, 220), 12), 1024, 690), (WX, YW - .040, WZ), WW, WH)

    def flakes(u, v):
        g_, on = np.random.default_rng(5), np.zeros(len(u))
        for _ in range(46):
            x, y, l, r = g_.random(), g_.random(), g_.uniform(.012, .034), g_.uniform(.0042, .0085)
            dx, dy = (np.mod(u - x + .5, 1) - .5) * WW / WH, np.mod(v - y + .5, 1) - .5
            t_ = np.clip((dx * .94 + dy * .34) / l, -1, 1)
            on = np.maximum(on, smooth(r * 1.25, r * .75, np.hypot(dx - t_ * l * .94, dy - t_ * l * .34)))
        return np.broadcast_to(K(226, 238, 255), (len(u), 3)), on
    quad(st, 'Outside', cutout(st, 'glow_snowfall', flakes, 1024, 690), (WX, YW - .050, WZ), WW, WH)

    def frost(u, v):
        X, Y = np.abs(np.abs(u - .5) * WW), np.abs(v - .5) * WH
        ex = np.minimum(np.abs(X - WW * .30), WW / 2 - X)                     # (each pane freezes from its own edges)
        ey = WH / 2 - Y
        P_ = np.stack([u * WW, v * WH, 0 * u], 1)
        f = fbm(P_ * 9, 3, 5)
        d = np.minimum(ex, ey) - .10 * np.exp(-np.hypot(ex, ey) * 6) + .10 * (f - .5)
        c = mix(np.broadcast_to(K(96, 134, 184), (len(u), 3)), K(168, 196, 228), smooth(.10, .03, d)) * (.84 + .3 * fbm(P_ * 40, 5, 3))[:, None]
        return c, smooth(.060, .048, d)
    quad(st, 'Outside', cutout(st, 'glow_frost', frost, 1024, 690), (WX, YW - .060, WZ), WW, WH)
    r_, V = .26, []
    for out_, y in ((0, .02), (-.015, .13), (.015, .165), (.135, .165), (.165, .12), (.165, 0)):    # its frame: one bar, bent round
        a_, b_, q_ = WW / 2 - .03 + out_, WH / 2 - .03 + out_, r_ + out_
        V.append([(WX + sx * (a_ - q_) + q_ * np.cos(q), YW - y, WZ + sz * (b_ - q_) + q_ * np.sin(q))
                  for sx, sz, q0 in ((1, 1, 0), (-1, 1, 90), (-1, -1, 180), (1, -1, 270)) for q in np.radians(q0 + np.arange(9) * 11.25)])
    nq = len(V[0])

    def bare(p, n_, a):
        q = p / m
        f, g = fbm(q * 5, 4, 4), fbm(q * 38, 5, 3)
        c = GUN * 1.35 * (.66 + .40 * f + .26 * g)[:, None]
        c = mix(c, RUST * .8, smooth(.60, .72, f) * .5)
        return np.clip(c, 0, 1), .001 * g, .5 + .2 * g, .3
    bar = dict(node='Room', v=np.concatenate(V) * m, f=[(i * nq + j, (i + 1) * nq + j, (i + 1) * nq + (j + 1) % nq, i * nq + (j + 1) % nq) for i in range(5) for j in range(nq)], paint=bare, smooth=True)
    a_, b_ = WW / 2 + .045, WH / 2 + .045
    for x, z in [(WX + x, WZ + s * b_) for x in np.linspace(-.75, .75, 8) for s in (-1, 1)] + [(WX + s * a_, WZ + z) for z in np.linspace(-.44, .44, 5) for s in (-1, 1)] \
            + [(WX + sx * (a_ - .098), WZ + sz * (b_ - .098)) for sx in (-1, 1) for sz in (-1, 1)]:
        k.tube((x, YW - .16, z), (x, YW - .19, z), .020, GUN * 1.5, METAL, 8)
    for s in (-1, 1):
        k.beam((WX + s * WW * .30, YW - .10, WZ - WH / 2), (WX + s * WW * .30, YW - .10, WZ + WH / 2), .055, .07, GUN * 1.15, METAL, up=(0, 1, 0))
        for z in (WZ - WH / 2 + .02, WZ + WH / 2 - .02):
            k.box((WX + s * WW * .30, YW - .13, z), (.075, .06, .055), GUN * 1.3, METAL, 0, .008)

    # the rack over it: three tanks strapped down, and between them the crown she was never given
    RZ, x0, x1 = 3.32, WX - 1.10, WX + 1.10
    for y, z in ((5.44, RZ + .10), (5.44, RZ - .02), (5.92, RZ - .02)):
        k.tube((x0, y, z), (x1, y, z), .022, GUN * 1.4, METAL, 10)
    for x in np.linspace(x0, x1, 23):
        k.tube((x, 5.44, RZ - .02), (x, 5.92, RZ - .02), .008, GUN * 1.1, METAL, 5)
    for x in (x0, WX - .36, WX + .36, x1):
        k.beam((x, 5.42, RZ + .11), (x, 5.42, RZ - .05), .045, .045, GUN * 1.4, METAL)
        k.beam((x, 5.44, RZ - .04), (x, 5.92, RZ - .12), .04, .03, GUN * 1.2, METAL)
    prof = [(-.36, .03), (-.345, .068), (-.315, .098), (-.27, .117), (-.22, .122), (.22, .122), (.27, .117), (.315, .098), (.345, .068), (.36, .04)]
    for x, z, f in ((WX - .72, RZ + .12, 1), (WX - .66, RZ + .345, 1), (WX + .72, RZ + .12, -1)):
        o = A(x, 5.66, z)
        for (a0, r0), (a1, r1) in zip(prof, prof[1:]):
            k.tube(o + A(f * a0, 0, 0), o + A(f * a1, 0, 0), r0, TANK * 1.15, METAL, 28, r1, vary=0, bev=0)
        for q in (-.19, .17):
            k.tube(o + A(f * q - .034, 0, 0), o + A(f * q + .034, 0, 0), .134, HIDE * .75, CLOTH, 28, bev=0)
            k.box(o + A(f * q, -.136, .02), (.034, .010, .034), GUN * 1.7, METAL, 0, .004)
        k.tube(o + A(f * .36, 0, 0), o + A(f * .47, 0, 0), .030, GUN * 1.4, METAL, 10)
        k.tube(o + A(f * .44, 0, -.02), o + A(f * .44, 0, .08), .018, GUN * 1.4, METAL, 8)
        k.ring(o + A(f * .44, 0, .095), .018, .050, .018, RED, METAL, 14)
    # the crown: seven points of old wax, tipped back on its rim, split down the front
    nn, cr = 84, .205
    CO, CR = A(WX + .02, 5.60, RZ + .105), np.array([[np.cos(.24), 0, np.sin(.24)], [0, 1, 0], [-np.sin(.24), 0, np.cos(.24)]]) @ np.array([[1, 0, 0], [0, np.cos(.22), -np.sin(.22)], [0, np.sin(.22), np.cos(.22)]])
    gap = np.radians(4)
    th = -np.pi / 2 + .42 + gap + np.arange(nn + 1) / nn * (2 * np.pi - 2 * gap)
    pt = np.abs(np.mod(th * 7 / (2 * np.pi) + .15, 1) - .5) * 2
    top = .13 + .19 * pt ** 1.15
    jag = np.zeros(nn + 1); jag[0], jag[-1] = .05, -.03
    ringv = []
    for rr, zz in ((cr, 0 * top), (cr * 1.07, .045 + 0 * top), (cr * 1.01, .09 + 0 * top), (cr * 1.10, top), (cr * .98, top - .012), (cr * .84, .06 + 0 * top), (cr * .84, 0 * top)):
        ringv.append(np.stack([rr * np.cos(th + jag * zz / .1), rr * np.sin(th + jag * zz / .1), zz], 1))
    V = np.concatenate(ringv)
    R_ = len(ringv)
    F = [f for i in range(R_) for j in range(nn) for a0, b0 in ((i * (nn + 1) + j, ((i + 1) % R_) * (nn + 1) + j),) for f in ((a0, a0 + 1, b0 + 1), (a0, b0 + 1, b0))]
    F += [(e_, e_ + i * (nn + 1), e_ + (i + 1) * (nn + 1)) for e_ in (0, nn) for i in range(1, R_ - 1)]

    def wax(p, n_, a):
        q = (p / m - CO) @ CR
        ang, z = np.arctan2(q[:, 1], q[:, 0]) * cr / .046, q[:, 2] / .046   # cells pressed into it
        row = np.floor(z / 1.5)
        cell = hexa(np.mod(ang + .866 * np.mod(row, 2), 1.732) - .866, z - row * 1.5 - .75)
        g = fbm(p * 60, 4, 3)
        c = mix(np.broadcast_to(K(206, 128, 34), p.shape), K(255, 208, 84), smooth(.0, .26, q[:, 2])) * (.74 + .5 * g)[:, None]
        c = mix(c, K(92, 44, 14), smooth(.78, .60, cell) * .7 * (np.hypot(q[:, 0], q[:, 1]) > cr * .95))
        return np.clip(c, 0, 1), .001 * (g - .5), np.full(len(p), .35), 0.0
    crown = dict(node='Crown', v=(CO + V @ CR.T) * m, f=F, paint=wax, smooth=True, texels=2.6)

    # the lamp, hung clear of the rack
    k.tube((LX, LY, LZ + .30), (LX, LY, ZT + 1.1), .016, DARK, METAL, 6)
    k.tube((LX, LY, LZ), (LX, LY, LZ + .17), .27, GUN * .8, METAL, 24, .13)
    k.tube((LX, LY, LZ + .17), (LX, LY, LZ + .32), .085, GUN * .9, METAL, 16, .05)
    bulb = st.material('glow_lampglass', (1.0, .95, .74))
    ball(st, 'Lamps', bulb, (LX, LY, LZ - .05), .115, squash=1.15)
    for i in range(6):
        q = i * np.pi / 3
        arc = [A(LX + .15 * np.cos(w_) * np.cos(q), LY + .15 * np.cos(w_) * np.sin(q), LZ - .01 - .19 * np.sin(w_)) for w_ in np.linspace(0, np.pi / 2, 5)]
        for a, b in zip(arc, arc[1:]):
            k.tube(a, b, .010, INKY, METAL, 5)
    k.ring((LX, LY, LZ - .10), .125, .145, .016, INKY, METAL, 20)

    # her wardrobe, one door open
    BX, BY, BW, BD, BH = -1.88, 5.62, .37, .27, 2.02                        # its middle, half its width and depth, its height
    ZINC = K(132, 142, 152)
    for s in (-1, 1):
        k.box((BX + s * BW, BY, BH / 2 + .06), (.022, BD, BH / 2 - .06), ZINC, METAL, 2, .006)
        for y in (-1, 1):
            k.box((BX + s * (BW - .03), BY + y * (BD - .04), .05), (.035, .035, .05), ZINC * .7, METAL, 2, .004)
    k.box((BX, BY + BD, BH / 2 + .06), (BW, .012, BH / 2 - .06), ZINC * .85, METAL, 2)
    for z in (.12, 1.66, BH):
        k.box((BX, BY, z), (BW + (.03 if z == BH else 0), BD + (.02 if z == BH else 0), .022), ZINC * (1 if z == BH else .8), METAL, 0, .005)
    k.tube((BX - BW, BY - .05, 1.56), (BX + BW, BY - .05, 1.56), .014, GUN * 1.6, METAL, 8)
    k.box((BX - .15, BY - .08, 1.72), (.13, .13, .035), TEAL * .8, CLOTH, 0, .012)
    k.box((BX - .15, BY - .08, 1.785), (.12, .12, .030), TEAL, CLOTH, 0, .012)
    k.box((BX + .16, BY - .08, 1.72), (.12, .13, .035), RED * .8, CLOTH, 0, .012)
    k.box((BX + .16, BY - .08, 1.78), (.11, .12, .025), FUR * .8, CLOTH, 0, .012)
    k.at((BX - BW, BY - BD, 0), -62)                                       # the door, swung back to us
    k.box((-.33, 0, BH / 2 + .06), (.33, .018, BH / 2 - .07), ZINC, METAL, 2, .006)
    for y in (-.022, .022):
        k.box((-.33, y, BH / 2 + .06), (.27, .006, BH / 2 - .13), ZINC * .84, METAL, 2, .004)
        for z in (.36, .43, .50, 1.62, 1.69, 1.76):
            k.box((-.33, y * 1.4, z), (.15, .008, .016), ZINC * .45, METAL, 0, .003)
        k.box((-.59, y * 1.7, 1.05), (.028, .016, .10), GUN * .7, METAL, 2, .005)
    k.at()

    # in it: her other suit on its hanger, the mask, her boots
    HX_, HY_ = BX - .095, BY - .12
    o = lambda x, y, z: A(HX_ + x, HY_ + y, z) * m
    S = Field(A(HX_ - .27, HY_ - .17, .28) * m, A(HX_ + .27, HY_ + .17, 1.60) * m, .0030 if kit.QUICK else .0014, far=.02)
    S.add(rough(ell(o(0, 0, 1.22), A(.150, .085, .24) * m), .0012, 24, 3))
    S.add(ell(o(0, 0, .98), A(.120, .080, .14) * m), .006)
    for s in (-1, 1):
        S.add(cone(o(s * .10, 0, 1.36), o(s * .185, -.02, 1.14), .058 * m, .050 * m), .005)
        S.add(cone(o(s * .185, -.02, 1.14), o(s * .200, -.04, .90), .050 * m, .042 * m), .003)
        S.add(cone(o(s * .066, 0, .94), o(s * .072, -.01, .62), .068 * m, .058 * m), .005)
        S.add(cone(o(s * .072, -.01, .62), o(s * .074, 0, .42), .058 * m, .046 * m), .003)
        S.add(ell(o(s * .135, -.035, .70), A(.016, .040, .058) * m), .002)
    for i in range(15):
        q = i * 2 * np.pi / 15
        S.add(rough(ell(o(.112 * np.cos(q), -.020 + .078 * np.sin(q), 1.425 + .022 * np.sin(i * 2.4) - .02 * np.sin(q)), A(.046, .042, .050) * m), .0024, 60, i), .002)

    def cloth(p, n_):
        q = p / m - A(HX_, HY_, 0)
        f = fbm(p * 90, 3, 3)
        c = TEAL * 1.25 * (.88 + .3 * f)[:, None]
        c = mix(c, TEAL * .45, smooth(.008, .003, np.abs(q[:, 0])) * (n_[:, 1] < 0) * (q[:, 2] > .92))
        px, pz = np.abs(np.abs(q[:, 0]) - .075), np.abs(q[:, 2] - 1.225)      # its pockets, sewn on
        c = mix(c, TEAL * .5, (np.abs(np.maximum(px - .040, pz - .045)) < .005) * (n_[:, 1] < 0) * 1.0)
        c = mix(c, K(70, 46, 34), smooth(.030, .024, np.abs(q[:, 2] - .985)))
        c = mix(c, TANK * 1.3, smooth(.028, .022, np.maximum(np.abs(q[:, 2] - .985), np.abs(q[:, 0]))) * (n_[:, 1] < 0))
        c = mix(c, K(168, 70, 50), smooth(.034, .028, np.hypot(q[:, 0] + .185, q[:, 2] - 1.22)) * (n_[:, 1] < .3))
        return mix(c, K(255, 240, 210) * (.80 + .5 * f)[:, None], smooth(1.352, 1.372, q[:, 2] + .02 * (f - .5)))
    suit = sculpted('Suit', S, 7000, cloth, e=.006, seed=3, grain=1.6, wet=.9, crease=.22)
    k.tube(A(HX_, HY_, 1.45), A(HX_, HY_, 1.58), .008, GUN * 1.7, METAL, 6)
    GX, GY, GZ = BX + .235, BY - .13, 1.20
    o2 = lambda x, y, z: A(GX + x, GY + y, GZ + z) * m
    G = Field(A(GX - .16, GY - .20, GZ - .24) * m, A(GX + .16, GY + .13, GZ + .20) * m, .0026 if kit.QUICK else .0011, far=.02)
    G.add(ell(o2(0, 0, .02), A(.105, .080, .135) * m))
    G.add(ell(o2(0, -.045, -.075), A(.062, .060, .062) * m), .004)
    for s in (-1, 1):
        G.add(cone(o2(s * .046, -.055, .035), o2(s * .052, -.092, .035), .042 * m, .042 * m), .001)
    rubber = sculpted('Mask', G, 3000, lambda p, n_: K(128, 108, 92) * (.8 + .4 * fbm(p * 80, 3, 3))[:, None], e=.004, seed=5, grain=1.4, wet=.45)
    lens = st.material('lens', (.46, .66, .72))
    for s in (-1, 1):
        k.ring((GX + s * .053, GY - .128, GZ + .035), .034, .049, .022, TANK * 1.3, METAL, 20, UP)
        disk(st, 'Lamps', lens, (GX + s * .053, GY - .130, GZ + .035), .036, 18)
    k.tube((GX, GY - .10, GZ - .085), (GX, GY - .165, GZ - .095), .046, TANK, METAL, 18)
    k.ring((GX, GY - .168, GZ - .095), .012, .036, .010, INKY, METAL, 16, UP)
    k.tube((GX, GY + .02, GZ + .14), (GX, GY + .06, 1.56), .010, HIDE, CLOTH, 6)
    for a, b in (((.02, -.13, -.13), (.05, -.10, -.25)), ((.05, -.10, -.25), (.05, -.06, -.40)), ((.05, -.06, -.40), (.02, -.05, -.52))):
        k.tube(A(GX, GY, GZ) + A(*a), A(GX, GY, GZ) + A(*b), .022, HIDE * .7, CLOTH, 10)
    BO = Field(A(BX - .02, BY - .30, .10) * m, A(BX + .36, BY + .10, .56) * m, .0028 if kit.QUICK else .0013, far=.02)
    for x in (.10, .255):
        q = lambda a, b, z: A(BX + x + a, BY - .06 + b, z) * m
        BO.add(cone(q(0, 0, .22), q(0, .005, .48), .055 * m, .060 * m))
        BO.add(ell(q(0, -.07, .195), A(.054, .105, .046) * m), .006)
        BO.add(box(q(0, -.05, .155), A(.056, .115, .014) * m, .001), .001)
    boots = sculpted('Boots', BO, 2400, lambda p, n_: K(164, 116, 84) * (.8 + .4 * fbm(p * 70, 3, 3))[:, None], e=.005, seed=6, wet=.4, crease=.3)

    # the bench: her case, and at its end the order the hive signed for her
    X0, X1, BYF, BZ = -1.46, 1.02, 5.02, .54
    for i in range(3):
        w = (X1 - X0) / 3
        k.box((X0 + (i + .5) * w, 5.26, BZ - .045), (w / 2 - .006, .24, .050), HIDE, CLOTH, 0, .022)
    k.box(((X0 + X1) / 2, 5.26, BZ - .125), ((X1 - X0) / 2 + .02, .25, .032), GUN * 1.2, METAL, 0, .006)
    for x in (X0 + .08, X1 - .08):
        for y in (5.05, 5.47):
            k.box((x, y, .21), (.030, .030, .21), GUN, METAL, 2, .005)
        k.beam((x, 5.05, .08), (x, 5.47, .08), .03, .03, GUN * .9, METAL)
        k.beam((x, 5.05, .10), (x + (.26 if x < 0 else -.26), 5.05, BZ - .16), .03, .03, GUN * .9, METAL)
    k.at((-1.17, 5.24, BZ + .005), -7)
    k.box((0, 0, .120), (.265, .15, .115), ZINC * .78, METAL, 0, .007)
    k.box((0, 0, .135), (.270, .155, .006), INKY, METAL, 0, .002)
    for x in (-1, 1):
        for z in (.022, .222):
            k.box((x * .248, -.140, z), (.028, .022, .022), ZINC * 1.25, METAL, 0, .008)
        k.box((x * .15, -.156, .135), (.022, .010, .034), TANK * 1.2, METAL, 2, .004)
        k.beam((x * .07, -.158, .150), (x * .07, -.190, .150), .018, .018, INKY, METAL)
    k.beam((-.08, -.190, .150), (.08, -.190, .150), .026, .022, HIDE * .8, CLOTH)
    k.at()

    # the order: half unrolled over the edge, lines nobody can read, a six-sided seal snapped in two
    OX_, OW, n = .72, .40, 26
    path = [(5.30, BZ + .012), (5.16, BZ + .010), (5.045, BZ + .012), (5.008, BZ - .004), (4.992, BZ - .04), (4.985, BZ - .16), (4.975, BZ - .30), (4.955, BZ - .345), (4.965, BZ - .375), (4.99, BZ - .37)]
    d = np.concatenate([[0], np.cumsum([np.hypot(b[0] - a[0], b[1] - a[1]) for a, b in zip(path, path[1:])])])

    def order(u, v):                                                        # v: 1 on the bench, 0 at its foot
        X, Y = (u - .5) * OW, v * d[-1]
        P_ = np.stack([X, Y, 0 * X], 1)
        f, g = fbm(P_ * 16, 4, 4), fbm(P_ * 90, 5, 3)
        c = PAPER * (.76 + .30 * f + .18 * g)[:, None]
        c = mix(c, K(120, 78, 40), smooth(.028, .006, OW / 2 - np.abs(X) + .02 * (f - .5)) * .7)
        ln = np.mod(Y, .034)
        wide = .145 - .05 * np.abs(np.sin(np.floor(Y / .034) * 2.3))
        ink = (np.abs(ln - .017 - .005 * np.sin(X * 260 + np.floor(Y / .034) * 5) * np.sin(X * 71)) < .0042) & (np.abs(X) < wide) & (np.abs(np.sin(X * 47 + np.floor(Y / .034) * 3)) > .22)
        return mix(c, K(58, 34, 34), (ink & (Y > .165)) * .85)
    pm = picture(st, 'order', order, 384, 512)
    V = [A(OX_ + s * OW / 2 + .02 * (z < BZ - .1) * 0, y, z) * m for y, z in path for s in (-1, 1)]
    st.plain('Order', pm, V, [q for i in range(len(path) - 1) for q in ((2 * i + 2, 2 * i + 3, 2 * i + 1, 2 * i),)],
             [[(0, 1 - d[i + 1] / d[-1]), (1, 1 - d[i + 1] / d[-1]), (1, 1 - d[i] / d[-1]), (0, 1 - d[i] / d[-1])] for i in range(len(path) - 1)])
    k.tube((OX_ - OW / 2 - .012, 5.31, BZ + .052), (OX_ + OW / 2 + .012, 5.31, BZ + .052), .048, PAPER * .95, CLOTH, 18)
    k.tube((OX_ - OW / 2 - .02, 5.31, BZ + .052), (OX_ + OW / 2 + .02, 5.31, BZ + .052), .018, K(120, 78, 40), CLOTH, 10)
    k.tube((OX_ - OW / 2 - .010, 4.968, BZ - .362), (OX_ + OW / 2 + .010, 4.968, BZ - .362), .022, PAPER * .9, CLOTH, 12)
    SEAL = K(196, 40, 34)
    corner = [A(.098 * np.sin(i * np.pi / 3), .098 * np.cos(i * np.pi / 3)) for i in range(6)]
    split = [A(.020, .098 * .93), A(-.020, .038), A(.018, -.012), A(-.012, -.050), A(.010, -.098 * .95)]
    for s, P, tw, off in ((1, [corner[1], corner[2], split[4], split[3], split[2], split[1], split[0]], 7, (.013, .003)), (-1, [corner[4], corner[5], split[0], split[1], split[2], split[3], split[4]], -6, (-.012, -.005))):
        a = np.radians(tw)
        P = [A(q[0] * np.cos(a) - q[1] * np.sin(a) + off[0], q[0] * np.sin(a) + q[1] * np.cos(a) + off[1]) for q in P]
        c0, f_, b_y = A(OX_ + .02, 4.945, BZ - .225), .0, .035
        area = sum(p_[0] * q_[1] - q_[0] * p_[1] for p_, q_ in zip(P, P[1:] + P[:1]))
        P = P if area > 0 else [P[1], P[0], *P[:1:-1]]
        nq = len(P)
        V = [c0 + A(x, 0, z) for x, z in P] + [c0 + A(x * 1.06, b_y, z * 1.06) for x, z in P]
        sealm = st.material('seal', maps=[jpeg(np.clip(SEAL * (.8 + .4 * fbm(np.stack([*(q_.ravel() * 6. for q_ in np.mgrid[:64, :64] / 64.), np.zeros(4096)], 1), 3, 3))[:, None], 0, 1).reshape(64, 64, 3))]) if s > 0 else sealm
        st.plain('Order', sealm, [q * m for q in V], [tuple(range(nq)), *((i + nq, (i + 1) % nq + nq, (i + 1) % nq, i) for i in range(nq))], [[(.5 + x * 4, .5 + z * 4) for x, z in P]] + [[(0, 0), (1, 0), (1, .1), (0, .1)]] * nq)
        if s > 0:
            sealhi = st.material('sealmark', (.36, .035, .035))
        # the hive's mark on it: a smaller hexagon's edge, broken with it
        for i in ((0, 1, 2) if s > 0 else (3, 4, 5)):
            e0, e1 = (A(.058 * np.sin(j * np.pi / 3), .058 * np.cos(j * np.pi / 3)) for j in (i, i + 1))
            if i in (0, 3): e0 = e0 * .9 + A(s * .012, 0)
            q = [A(p_[0] * np.cos(a) - p_[1] * np.sin(a) + off[0], p_[0] * np.sin(a) + p_[1] * np.cos(a) + off[1]) for p_ in (e0, e1)]
            w = norm(A(q[1][1] - q[0][1], q[0][0] - q[1][0])) * .006
            st.plain('Order', sealhi, [(c0 + A(x, -.004, z)) * m for x, z in (q[0] - w, q[1] - w, q[1] + w, q[0] + w)], [(0, 1, 2, 3), (3, 2, 1, 0)])

    # the stove, its pipe bent round the map
    IRON = K(74, 66, 68)
    for q in (.7, 2.4, 3.9, 5.5):
        k.beam((SX + .16 * np.cos(q), SY + .16 * np.sin(q), .22), (SX + .24 * np.cos(q), SY + .24 * np.sin(q), 0), .045, .035, IRON, METAL)
    k.tube((SX, SY, .20), (SX, SY, .26), .20, IRON, METAL, 28, .245)
    k.tube((SX, SY, .26), (SX, SY, .84), .225, IRON * 1.1, METAL, 28, .215)
    k.tube((SX, SY, .84), (SX, SY, .90), .255, IRON * 1.25, METAL, 28, .235)
    k.tube((SX, SY, .90), (SX, SY, .95), .17, IRON, METAL, 24, .10)
    k.ring((SX, SY, .50), .20, .234, .022, IRON * 1.3, METAL, 28)
    k.box((SX, SY - .222, .665), (.135, .022, .125), IRON * 1.2, METAL, 0, .012)
    k.box((SX, SY - .220, .365), (.115, .020, .060), IRON * 1.2, METAL, 0, .010)
    k.tube((SX, SY - .24, .365), (SX, SY - .275, .365), .022, TANK, METAL, 12)
    quad(st, 'Lamps', M['fire'], (SX, SY - .2465, .665), .205, .185)
    for i in range(6):
        k.box((SX - .095 + i * .038, SY - .252, .665), (.0085, .008, .098), INKY, METAL, 2)
    k.tube((SX + .15, SY - .245, .665), (SX + .15, SY - .30, .665), .014, TANK, METAL, 8)
    pipe = [(SX, SY, .92), (SX, SY, 1.22), (SX + .05, SY + .08, 1.32), (1.745, 5.78, 1.46), (1.79, 5.84, 1.56), (1.79, 5.84, 4.2)]
    for a, b in zip(pipe, pipe[1:]):
        k.tube(a, b, .062, IRON * 1.2, METAL, 16, bev=0, vary=.02)
    for z in (1.60, 2.55, 3.10):
        k.tube((1.79, 5.84, z), (1.79, 5.84, z + .045), .075, IRON * 1.5, METAL, 16)

    # the map: five hives, four of them done
    PW, PH, PX, PZ = .74, .66, 1.265, 2.30
    PINS = [(.17, .79), (.82, .80), (.47, .54), (.17, .22), (.76, .25)]

    def chart(u, v):
        X, Y = u * PW, v * PH
        P_ = np.stack([X, Y, 0 * X], 1)
        g = fbm(P_ * 40, 3, 3)
        c = K(150, 108, 66) * (.76 + .4 * g)[:, None]
        r = fbm(P_ * 14, 9, 3)
        on = (np.minimum(np.minimum(u, 1 - u) * PW, np.minimum(v, 1 - v) * PH) + .03 * (r - .5) > .030)
        land_ = fbm(P_ * 5.5, 12, 4)
        pp = mix(np.broadcast_to(K(224, 200, 152), P_.shape), K(196, 168, 116), smooth(.46, .56, land_)) * (.86 + .24 * fbm(P_ * 9, 6, 3))[:, None]
        pp = mix(pp, K(126, 92, 60), smooth(.010, .003, np.abs(np.mod(land_ * 7, 1) / 7 - .07)) * .75)
        c = mix(c, pp, on * 1.0)
        pin = [A(a * PW, b * PH) for a, b in PINS]
        for i, (a, b) in enumerate(pin):
            h = hexa(X - a, Y - b) / .064
            c = mix(c, K(248, 240, 214), smooth(1.0, .94, h))
            c = mix(c, K(96, 66, 44), smooth(.10, .05, np.abs(h - 1)))
        for i, j in ((0, 2), (2, 4), (1, 2), (2, 3), (1, 4)):
            a, b = pin[i], pin[j]
            t_ = np.clip(((X - a[0]) * (b - a)[0] + (Y - a[1]) * (b - a)[1]) / ((b - a) @ (b - a)), 0, 1)
            c = mix(c, K(206, 34, 40), smooth(.0060, .0040, np.hypot(X - a[0] - t_ * (b - a)[0], Y - a[1] - t_ * (b - a)[1])))
        for i, (a, b) in enumerate(pin):
            dx, dy = X - a, Y - b
            c = mix(c, K(150, 16, 26), smooth(.0095, .0070, np.minimum(np.abs(dx - dy), np.abs(dx + dy)) * .707) * (np.maximum(np.abs(dx), np.abs(dy)) < .042))
            if i == 4:                                                      # the next one, ringed
                q = np.hypot(dx * .95, dy * 1.08) + .006 * np.sin(np.arctan2(dy, dx) * 2 + 1)
                c = mix(c, K(150, 90, 8), smooth(.017, .013, np.abs(q - .098)) * .7)
                c = mix(c, HAZ, smooth(.012, .009, np.abs(q - .098)))
        return c
    quad(st, 'Map', picture(st, 'chart', chart, 1024, 912), (PX, YW - .055, PZ), PW, PH)
    for s in (-1, 1):
        k.box((PX + s * (PW / 2 + .015), YW - .05, PZ), (.028, .035, PH / 2 + .04), HIDE * 1.25, WOOD, 2, .006)
        k.box((PX, YW - .05, PZ + s * (PH / 2 + .015)), (PW / 2 + .04, .035, .028), HIDE * 1.25, WOOD, 0, .006)
        k.tube((PX + s * .26, YW - .05, PZ + PH / 2 + .04), (PX, YW - .05, PZ + PH / 2 + .22), .007, HIDE, CLOTH, 5)
    k.tube((PX, YW, PZ + PH / 2 + .22), (PX, YW - .08, PZ + PH / 2 + .22), .020, GUN * 1.6, METAL, 10)
    for i, (a, b) in enumerate(PINS[:4]):
        q = A(PX + (a - .5) * PW, YW - .06, PZ + (b - .5) * PH + .055)
        k.tube(q, q - A(0, .035, 0), .024, K(238, 160, 40), METAL, 12)
    finish(st, k, [bar, crown, suit, rubber, boots])


ALL = dict(darwin=darwin, koko=koko, kaiser=kaiser, grudge=grudge, echo=echo, kroakus=kroakus, briggs=briggs, finn=finn, jackpot=jackpot,
           scourge=scourge, cairn=cairn, maverick=maverick, kurenai=kurenai, morana=morana)


def build(who, st, M, pic, quick):
    M['bulb'] = st.material('glow_bulb', (1.0, .80, .46))
    M['violet'] = st.material('glow_violet', (.66, .40, 1.0))
    y, x = np.mgrid[:64, :64] / 64.
    f = fbm(np.stack([x.ravel() * 5, y.ravel() * 5, 0 * x.ravel()], 1), 3, 4).reshape(64, 64)
    M['fire'] = st.material('glow_fire', maps=[jpeg(np.clip(mix(np.broadcast_to(K(255, 220, 130), (64, 64, 3)).reshape(-1, 3), K(226, 60, 30), smooth(.25, .75, f + .4 * (1 - y) - .2).ravel()), 0, 1).reshape(64, 64, 3))])
    ALL[who](st, M, Mk(5))
