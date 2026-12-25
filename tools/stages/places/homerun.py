"""Home-Run's field: a round launch pad at the end of a long floodlit pitch, stands full of fans all the way along it, a board every
50 m (a metre is 6 game units, counted from the pad's right glass), the exit gate at the far end."""
from kit import *  # noqa: F401,F403

M_, ZERO, GROUND = .06, .58, -.30                                           # a metre; where 0 m is; the grass
STEEL, DARK, GOLDC, SEATC = K(98, 100, 124), K(48, 48, 70), K(236, 170, 52), K(58, 52, 96)
BLOCK, BLOCKS = 6.0, range(-1, 8)                                           # a stretch of stand; the first one behind the pad
YB_, X_END = 3.3, 43.6


def materials(st, pic):
    M = {k: st.material('glow_' + k, c) for k, c in dict(violet=(.74, .40, 1.0), gold=(1.0, .74, .26), cyan=(.30, .90, 1.0), white=(1.0, .97, .92), gate=(.16, .72, 1.0)).items()}
    M['boards'] = st.material('glow_boards', maps=[pic('boards.jpg')])
    M['numbers'] = st.material('numbers', maps=[pic('numbers.png')], cut=True)
    M['banner'] = st.material('sway_banner', maps=[pic('banner.png')], cut=True)
    M['panel'] = tiled(st, 'panel', 'panel', DARK * 1.1, 1.6)
    M['step'] = tiled(st, 'step', 'plaster', SEATC, 1.4, 3)
    M['glass'] = st.material('glass', (.62, .86, 1.0), alpha=.22)
    return M


def grid_uv(i):
    return (i % 4 / 4, i % 4 / 4 + .25), (1 - i // 4 * .25 - .25, 1 - i // 4 * .25)


def pad(st, M, cr, stage):
    F = Field((-.76, -.74, -.34), (.76, .78, .03), .0075 if QUICK else .0050)
    F.add(disc((0, .02, -.055), .690, .055, .016), .01)
    F.add(disc((0, .02, -.20), .735, .115, .020, .705), .012)
    F.cut(Shape(lambda p: (np.maximum(np.abs(np.hypot(p[:, 0], p[:, 1] - .02) - .690) - .010, np.abs(p[:, 2] + .100) - .010)).astype(np.float32), A(-.76, -.74, -.12), A(.76, .78, -.08)), .004)
    for r in (.60, .36, .20):
        F.cut(Shape(lambda p, r=r: smax(np.abs(np.hypot(p[:, 0], p[:, 1] - .02) - r) - .0055, np.abs(p[:, 2]) - .010, .002).astype(np.float32), A(-r - .03, -r, -.02), A(r + .03, r + .05, .02)), .002)
    for i in range(12):                                                     # seams round its side
        a = (i + .5) * np.pi / 6
        c, e = A(np.sin(a), np.cos(a)) * .74 + [0, .02], A(np.cos(a), -np.sin(a)) * .008
        d = A(np.sin(a), np.cos(a)) * .035
        F.cut(prism([tuple(c - e - d), tuple(c + e - d), tuple(c + e + d), tuple(c - e + d)], -.33, -.09, .003), .003)

    def col(p, n):
        r, z = np.hypot(p[:, 0], p[:, 1] - .02), p[:, 2]
        g, w = fbm(p * 60, 5, 2), fbm(p * 4.0, 6, 4)
        c = STEEL * (.80 + .40 * (w - .5) + .2 * (g - .5))[:, None]
        top = (z > -.02) * 1.0
        c = mix(c, K(120, 120, 146) * (.86 + .3 * (w - .5))[:, None], top)
        c = mix(c, GOLDC * (.90 + .3 * (g - .5))[:, None], smooth(.602, .598, r) * smooth(.355, .361, r) * top * smooth(.36, .44, fbm(p * 12, 9, 3) + .27))
        c = mix(c, K(96, 88, 150) * (.9 + .3 * (w - .5))[:, None], smooth(.358, .354, r) * top)
        c = mix(c, K(84, 190, 214) * (.9 + .3 * (g - .5))[:, None], smooth(.201, .197, r) * top)
        return c
    sculpt(st, 'deck', [('MainDeck', F, 26000, col, dict(e=.008, seed=2, grain=2.0, crease=.55, bump=.0010, wet=.68))], 2048, .016)
    ring_ = lambda r, z: [A(r * np.cos(t), .02 + r * np.sin(t), z) for t in np.linspace(0, 2 * np.pi, 49)]
    cord(st, 'MainDeck', M['gold'], ring_(.694, -.100), .0085)
    cord(st, 'MainDeck', M['cyan'], ring_(.20, -.004), .0060)
    for i in range(12):
        a = i * np.pi / 6
        e = A(np.cos(a), -np.sin(a), 0)
        c = A(np.sin(a), np.cos(a), 0) * .7385 + A(0, .02, -.20)
        st.plain('MainDeck', M['violet'], [c - e * .10 - A(0, 0, .014), c + e * .10 - A(0, 0, .014), c + e * .10 + A(0, 0, .014), c - e * .10 + A(0, 0, .014)][::1], [(0, 1, 2, 3)])
    # the glass that keeps the bag in: a pane each end, its frame's foot let into the pad
    for s, node in ((-1, 'GlassLeft'), (1, 'GlassRight')):
        x = s * .628
        V = [A(x, -.22, 0), A(x, .26, 0), A(x, .26, 1.02), A(x, -.22, 1.02)]
        st.plain(node, M['glass'], V, [(0, 1, 2, 3)])
        for a, b in zip(V, V[1:] + V[:1]):
            cord(st, node, M['cyan'], [a, (a + b) / 2, b], .009)
        for y in (-.02, .06, .14):                                          # light bars across it
            pass


def grass(q):
    """The pitch over one 100 m stretch, x from where 0 m is."""
    x, y = q.T
    m = np.mod(x - ZERO, .6)
    k = np.mod(np.floor((x - ZERO) / .6), 2)
    p3 = np.stack([x, y, 0 * x], 1)
    b1, b2, f = fbm(p3 * 3, 3, 3), fbm(p3 * [22, 9, 1], 4, 3), fbm(p3 * [90, 30, 1], 5, 2)
    c = mix(np.broadcast_to(K(40, 112, 34), (len(x), 3)), np.broadcast_to(K(74, 156, 44), (len(x), 3)), k)
    c = c * (.72 + .30 * b1 + .34 * (b2 - .5) + .34 * (f - .5) + .12)[:, None]
    worn_ = .55 + .45 * smooth(.36, .5, b2 + .1)
    far = np.minimum(m, .6 - m)
    line = np.zeros(len(x))
    for yl in (.62, 1.70, 2.96):                                            # the long lines
        line = np.maximum(line, smooth(.018, .013, np.abs(y - yl)))
    five = np.mod(np.round((x - ZERO) / .6), 5) == 0
    line = np.maximum(line, smooth(.012, .008, far) * (y > .62) * (y < 1.70))
    line = np.maximum(line, smooth(.018, .013, far) * five * (y > -1.9) * (y < 2.96))
    c = mix(c, K(236, 244, 230) * (.86 + .3 * (f - .5))[:, None], line * worn_)
    out = smooth(3.02, 3.08, y)                                             # a strip of clay along the barrier
    c = mix(c, K(150, 92, 66) * (.8 + .5 * (b2 - .5) + .2 * f)[:, None], out)
    return np.clip(c, 0, 1), .004 * (f - .5) + .002 * (b2 - .5), np.full(len(x), .92)


def field(st, M, cr, stage):
    x0 = ZERO - 2 * BLOCK
    sheet(st, 'pitch', 'FieldTile', grass, x0, x0 + BLOCK, -2.2, 3.3, GROUND, 4096, h=.90, gx=2, gy=2)
    base = lift(st, 'FieldTile')
    for i in range(9):
        stand(st, f'Field{i:02d}', base, (i * BLOCK, 0, 0))
    for i in range(14):                                                     # the distance on the grass, and on a board behind
        x = ZERO + (i + 1) * 50 * M_
        (u0, u1), (v0, v1) = grid_uv(i)
        z = GROUND + .006
        st.plain(f'Field{min(8, int((x - x0) // BLOCK)):02d}', M['numbers'], [A(x - .46, 2.02, z), A(x + .46, 2.02, z), A(x + .46, 2.62, z), A(x - .46, 2.62, z)], [(0, 1, 2, 3)], [[(u0, v0), (u1, v0), (u1, v1), (u0, v1)]])


def block(st, M, cr, stage):
    """One stretch of barrier and stand, copied all the way along."""
    k = Kit(4)
    x0, x1 = 0.0, BLOCK
    n = 6
    for i in range(n):                                                      # the barrier: a heavy panel, its lamp
        a = x0 + (i + .5) * BLOCK / n
        k.box((a, YB_ + .09, GROUND + .21), (BLOCK / n / 2 - .012, .085, .21), STEEL, METAL, 0, .02)
        k.box((a, YB_ + .09, GROUND + .44), (BLOCK / n / 2 - .004, .11, .028), STEEL * 1.25, METAL, 0, .01)
        k.box((a, YB_ - .004, GROUND + .235), (.36, .018, .066), DARK, METAL, 0, .01)
        c, z = a, GROUND + .235
        st.plain('Block', M['violet'], [A(c - .32, YB_ - .025, z - .034), A(c + .32, YB_ - .025, z - .034), A(c + .32, YB_ - .025, z + .034), A(c - .32, YB_ - .025, z + .034)], [(0, 1, 2, 3)])
    for r in range(6):                                                      # the steps: they rise away from the pitch
        y, z = 3.95 + r * .50, .22 + r * .235
        wall(st, 'Block', M['step'], (BLOCK / 2, y + .25, z - .30), (BLOCK / 2, .25, .30), faces='ft')
        k.box((BLOCK / 2, y + .012, z - .012), (BLOCK / 2, .014, .016), K(120, 104, 170), METAL, 0, .005)
    for x in (.06, 3.0):                                                    # gangways between the seats
        k.box((x, 5.4, .80), (.07, 1.6, .02), STEEL, METAL, 1, .01, R=np.array([[1, 0, 0], [0, .905, -.425], [0, .425, .905]]))
    wall(st, 'Block', M['panel'], (BLOCK / 2, 7.25, 1.9), (BLOCK / 2, .25, 2.6), faces='f')
    for z in (1.86, 2.34):                                                  # strips of light on the back wall
        for a in (1.5, 4.5):
            st.plain('Block', M['violet'], [A(a - 1.1, 6.985, z - .022), A(a + 1.1, 6.985, z - .022), A(a + 1.1, 6.985, z + .022), A(a - 1.1, 6.985, z + .022)], [(0, 1, 2, 3)])
    for x in (1.5, 4.5):                                                    # ribs, holding up the roof's edge
        k.beam((x, 7.0, -.3), (x, 6.6, 3.0), .16, .20, STEEL * .9, METAL)
        k.beam((x, 6.6, 3.0), (x, 4.7, 3.55), .14, .18, STEEL * .9, METAL)
    k.box((BLOCK / 2, 4.75, 3.58), (BLOCK / 2, .16, .10), STEEL * .8, METAL, 0, .02)
    st.plain('Block', M['gold'], [A(.1, 4.585, 3.565), A(5.9, 4.585, 3.565), A(5.9, 4.585, 3.60), A(.1, 4.585, 3.60)], [(0, 1, 2, 3)])
    # floodlights in a frame of eight
    k.box((3.0, 4.62, 3.05), (.62, .05, .34), DARK, METAL, 0, .02)
    k.tube((3.0, 4.70, 3.5), (3.0, 4.68, 3.3), .035, STEEL, METAL)
    for i in range(4):
        for j in range(2):
            c = A(3.0 - .45 + i * .30, 4.560, 2.90 + j * .30)
            t = np.arange(10) * 2 * np.pi / 10
            st.plain('Block', M['white'], [c + A(.115 * np.cos(q), 0, .115 * np.sin(q)) for q in t], [tuple(range(10))])
    st.group('stand', [k.part('Block', 3)], 2048, voxel=.05)
    # a banner hung from the roof's edge
    for x in (.75, 5.25):
        card(st, 'Block', M['banner'], (x, 4.55, 2.85), 0, .62, 1.24)
    base = lift(st, 'Block')
    for i in BLOCKS:
        o = ZERO + i * BLOCK
        stand(st, f'Stand{i + 1:02d}', base, (o, 0, 0))
    for i in range(14):                                                     # the boards, on posts by the barrier
        x = ZERO + (i + 1) * 50 * M_
        j = int((x - ZERO) // BLOCK) + 1
        u, v = grid_uv(i)
        card(st, f'Stand{min(j, 8):02d}', M['boards'], (x, YB_ + .02, .52), 0, .92, .46, u, v)
    b = Kit(6)
    for i in range(14):
        x = ZERO + (i + 1) * 50 * M_
        b.box((x, YB_ + .06, .52), (.49, .03, .26), STEEL, METAL, 0, .015)
        for s in (-.36, .36):
            b.tube((x + s, YB_ + .09, .10), (x + s, YB_ + .09, .30), .025, STEEL, METAL)
    st.group('boards', [b.part('Boards', 5)], 1024, voxel=.05)


def crowd(st, M, cr, stage):
    """A card a fan, standing at every seat, as the arena's."""
    rng = np.random.default_rng(5)
    F = {c: st.material('CrowdRow_' + c, maps=[jpeg(np.full((8, 8, 3), .5))], cut=True) for c in 'abcd'}
    for i in BLOCKS:
        for r in range(6):
            y, z = 3.95 + r * .50, .22 + r * .235
            n = int(BLOCK / .175)
            for j in range(n):
                x = (j + .5) * BLOCK / n + rng.uniform(-.02, .02)
                if rng.random() < .06 or min(abs(x - .06), abs(x - 3.0)) < .12:
                    continue
                b, c, g = 'abcd'[rng.integers(4)], rng.integers(8), rng.uniform(1.04, 1.24)
                hw, up = .086 * g, .344 * g
                o = A(ZERO + i * BLOCK + x, y + .20, z + .004)
                u0, u1 = c / 8 + .002, (c + 1) / 8 - .002
                if rng.random() < .5:
                    u0, u1 = u1, u0
                st.plain(f'Crowd_{i + 1:02d}_{b}', F[b], [o - A(hw, 0, 0), o + A(hw, 0, 0), o + A(hw, 0, up), o + A(-hw, 0, up)], [(0, 1, 2, 3)], [[(u0, 0), (u1, 0), (u1, 1), (u0, 1)]])


def ends(st, M, cr, stage):
    """The far gate across the pitch, and the wall behind the pad."""
    k = Kit(9)
    x = X_END
    for y in (-2.0, 3.0):
        k.box((x, y, .55), (.30, .34, .90), STEEL, METAL, 2, .05)
        k.box((x - .02, y, 1.50), (.36, .40, .07), GOLDC, METAL, 1, .02)
    k.box((x, .5, 1.90), (.30, 2.86, .34), STEEL, METAL, 1, .06)
    for y in np.linspace(-1.9, 2.9, 7):
        c = A(x - .305, y, 1.90)
        st.plain('Gate', M['gold'], [c + A(0, .26, -.07), c + A(0, -.26, -.07), c + A(0, -.26, .07), c + A(0, .26, .07)], [(0, 1, 2, 3)])
    st.plain('Gate', M['gate'], [A(x + .1, 2.7, GROUND), A(x + .1, -1.7, GROUND), A(x + .1, -1.7, 1.6), A(x + .1, 2.7, 1.6)], [(0, 1, 2, 3)])
    wall(st, 'Gate', M['panel'], (x + .6, 1.0, 1.4), (.25, 6.4, 3.2), faces='lf')
    st.group('gate', [k.part('Gate', 8)], 1024, voxel=.05)
    wall(st, 'EndWall', M['panel'], (-5.75, 1.0, 1.4), (.25, 6.4, 3.2), faces='rf')


PARTS = [pad, field, block, crowd, ends]
