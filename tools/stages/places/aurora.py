"""Aurora Reactor: an open day at the power station on the ice. Terraces cut in the glacier, warm observation decks with
heaters, snow-cats to sit on; the reactor's rings turning under the northern lights."""
from kit import *  # noqa: F401,F403

SNOW, ICE, DEEP = K(168, 190, 222), K(134, 196, 226), K(52, 108, 164)
STEEL, NAVY, ORANGE, WHITE, WD = K(116, 130, 156), K(54, 72, 108), K(240, 128, 44), K(222, 230, 240), K(156, 108, 76)
FLOOR = -2.15


def materials(st, pic):
    M = {k: st.material('glow_' + k, c) for k, c in dict(core=(.36, 1.0, .74), cyan=(.40, .92, 1.0), heat=(1.0, .50, .18), lamp=(1.0, .82, .52), red=(1.0, .24, .20), violet=(.62, .46, 1.0)).items()}
    M['signs'] = st.material('signs', maps=[pic('signs.jpg')])
    M['wire'] = st.material('wire', K(54, 60, 84))
    M['snow'] = st.material('snow', SNOW)
    M['pine'] = st.material('sway_pine', maps=[leaf_sheet('needle', [K(24, 62, 82), K(40, 92, 104), K(90, 146, 156), K(206, 228, 240)])], cut=True)
    for i, c in enumerate((ORANGE, K(70, 200, 206), WHITE, K(128, 104, 220))):
        M[f'flag{i}'] = st.material(f'flag{i}', c)
    M['panel'], M['deckp'] = tiled(st, 'panel', 'panel', STEEL * .9, 1.1, 3), tiled(st, 'navy', 'panel', NAVY, 1.1, 5)
    M['win'] = panes(st, 'panes', (1.0, .76, .42), (.46, .96, .92), 6)

    def e(u, v):                                                            # the light running up the core, repeating
        q = noise(np.stack([u * 14, v * 5, 0 * u], 1), 3) * (1 - v) + noise(np.stack([u * 14, (v - 1) * 5, 0 * u], 1), 3) * v
        return mix(np.broadcast_to(K(40, 190, 150), (len(u), 3)), K(220, 255, 236), smooth(.45, .75, q))
    M['stream'] = st.material('glow_stream', maps=[tile_picture(e, 256, 256)])
    return M


def ice(p, n, seed=0, snow=True, base=ICE):
    """Old ice: deep blue within, frosted edges, snow on what's flat."""
    w, f = fbm(p * 1.6, 6 + seed, 4), fbm(p * [7, 7, 3], 7 + seed, 3)
    c = mix(np.broadcast_to(base, p.shape), DEEP, smooth(.42, .66, w) * .75)
    c = mix(c, K(196, 236, 244), smooth(.58, .72, f) * .6)
    b = np.abs(np.mod(p[:, 2] * 2.6 + .9 * w, 1) - .5)
    c = mix(c, K(84, 150, 196), smooth(.10, .02, b) * .45)
    cr = np.abs(fbm(p * [2.4, 2.4, 1.4], 9 + seed, 3) - .5)
    c = mix(c, K(224, 246, 252), smooth(.012, .003, cr) * .7)
    if snow:
        c = mix(c, SNOW * (.86 + .22 * fbm(p * 7, 10, 3))[:, None], smooth(.45, .72, n[:, 2] + .3 * (f - .5)))
    return c


def atom(q, s):
    p = q / s
    d = np.hypot(p[:, 0], p[:, 1]) - .17
    for a in (0, np.pi / 3, -np.pi / 3):
        u, v = p[:, 0] * np.cos(a) + p[:, 1] * np.sin(a), -p[:, 0] * np.sin(a) + p[:, 1] * np.cos(a)
        d = np.minimum(d, np.abs(np.hypot(u, v / .40) - .92) * np.where(np.abs(u) > .6, .8, .42) - .050)
    return d * s


def hexes(q, s):
    """Distance to the nearest joint of a floor of hexagons s across, and which one it is."""
    u, v = q[:, 0] / s, q[:, 1] / (s * .8660254)
    best = None
    for o in (0, .5):
        cu, cv = np.round(u - o) + o, (np.round(v / 2 - o) + o) * 2
        du, dv = (u - cu) * s, (v - cv) * s * .8660254
        d = np.maximum(np.abs(du), np.abs(du) * .5 + np.abs(dv) * .8660254)
        id_ = cu * 7.3 + cv * 3.1
        if best is None:
            best = d, id_
        else:
            k = d < best[0]
            best = np.where(k, d, best[0]), np.where(k, id_, best[1])
    return s / 2 - best[0], best[1]


def deck(st, M, cr, stage):
    F = Field((-.93, -.49, -2.75), (.93, .90, .04), .0070 if QUICK else .0052)
    F.add(prism(octagon(X0 - .001, YF + .001, YB - .001, .16), -.090, 0, .010))
    F.cut(Shape(lambda p: np.maximum(hexes(p, .24)[0] - .0030, np.maximum(np.abs(p[:, 2]) - .007, rim_d(p, m=.056))).astype(np.float32), A(-.9, -.5, -.01), A(.9, .5, .01)), .002)
    F.cut(Shape(lambda p: smax(np.abs(rim_d(p, m=.052)) - .005, np.abs(p[:, 2]) - .010, .002).astype(np.float32), A(-.9, -.5, -.015), A(.9, .5, .015)), .002)
    F.cut(Shape(lambda p: smax(np.abs(rim_d(p, m=0)) - .012, np.abs(p[:, 2] + .050) - .013, .003).astype(np.float32), A(-.9, -.5, -.07), A(.9, .5, -.02)), .003)
    F.add(prism(octagon(.72, YF + .065, YB - .065, .15), -.170, -.080, .012), .006)
    for m in (-1, 1):                                                       # snow lying on the corners, just off the walking floor
        for y, r in ((YF + .02, .055), (YB - .03, .070)):
            F.add(rough(ell((m * (X0 - .085), y, -.030), (r * 1.15, r, .032)), .008, 9, 3), .012)
    rng = np.random.default_rng(3)
    for x in np.concatenate([np.linspace(-.70, .70, 25)]):                  # icicles along the front
        l = rng.uniform(.05, .17)
        F.add(cone_((x + rng.uniform(-.02, .02), YF + .055, -.085), l, .016 + .05 * l), .010)
    # the pylon: a steel column with collars, gripped by ice further down
    F.add(disc((0, .04, -.26), .40, .10, .02), .01)
    F.add(rod((0, .05, -.30), (0, .10, -2.75), .27), .01)
    for z in (-.62, -1.05, -1.48):
        F.add(disc((0, .07, z), .325, .055, .015), .006)
    for a in np.arange(6) * np.pi / 3 + .3:
        F.add(rod((.36 * np.sin(a), .05 - .36 * np.cos(a), -.30), (.36 * np.sin(a), .10 - .36 * np.cos(a), -2.7), .040), .006)
        F.add(rod((.36 * np.sin(a), .05 - .36 * np.cos(a), -.34), (.58 * np.sin(a) * 1.05, .03 - .33 * np.cos(a), -.15), .034), .01)

    def berg(p):
        z = p[:, 2]
        w = .20 + .52 * smooth(-1.3, -2.6, z)
        r = np.hypot(p[:, 0], (p[:, 1] - .12) * 1.2)
        f = np.abs(np.mod(np.arctan2(p[:, 1] - .12, p[:, 0]) / (2 * np.pi) * 9 + .7 * noise(p * [2, 2, .6], 5), 1) - .5)
        return ((r - w - .16 * f) * .7 + (fbm(p * [3, 3, 1.2], 8, 3) - .5) * .12).astype(np.float32)
    F.add(Shape(berg, A(-.9, -.46, -2.75), A(.9, .88, -1.15)), .03)

    def col(p, n):
        x, y, z = p.T
        g, w = fbm(p * 60, 5, 2), fbm(p * 4, 6, 4)
        top = z > -.013
        d, id_ = hexes(p, .24)
        v = np.sin(id_ * 12.9) * .5 + .5
        c = K(136, 152, 180) * (.76 + .16 * v + .34 * (w - .5) + .22 * (g - .5) + .06)[:, None]
        r = np.hypot(x, y - .02)
        wear = smooth(.38, .50, fbm(p * 12, 8, 3) + .10)
        c = mix(c, NAVY * .8, smooth(.262, .258, r) * top)
        c = mix(c, ORANGE, smooth(.012, .009, np.abs(r - .262)) * top * wear)
        c = mix(c, K(170, 255, 226), smooth(.002, -.002, atom(np.stack([x, y - .02], 1), .200)) * top * wear)
        dd = rim_d(p, m=.052)
        c = mix(c, WHITE * (.80 + .32 * w)[:, None], (dd > 0) * (z > -.092) * 1.0)
        hz = np.mod((x + y) * 8, 1) < .5
        c = mix(c, np.where(hz[:, None], ORANGE, NAVY * .8), (dd > .012) * (dd < .040) * top * (np.abs(x) > .52) * wear)
        c = mix(c, NAVY * (.9 + .4 * w)[:, None], (z < -.090) * 1.0)
        c = mix(c, STEEL * (.8 + .5 * w)[:, None], (z < -.30) * (berg(p) > .01))
        ring = np.min([np.abs(z - q) for q in (-.62, -1.05, -1.48)], 0) < .036
        c = mix(c, ORANGE * (.85 + .3 * w)[:, None], ring * (berg(p) > .01) * wear)
        ic = np.min([np.maximum(np.abs(y - YF - .055) - .03, 0)], 0) == 0
        icic = ic & (z < -.092) & (z > -.30) & (y < YF + .076) & (np.hypot(x, y - .04) > .43)
        c = mix(c, K(196, 234, 248), icic * .9)
        c = mix(c, ice(p, n), (berg(p) <= .012) * (z < -1.1) * 1.0)
        sn = smooth(.52, .64, fbm(p * 5.5, 19, 4) + .16 * n[:, 2] - .03 - .30 * smooth(.36, .28, r) * top) * np.where(top, smooth(-.16, .02, dd) * .9 + .10, .55 * (n[:, 2] > .2))
        cor = np.hypot(np.abs(x) - (X0 - .085), np.minimum(np.abs(y - YF - .02), np.abs(y - YB + .03))) < .095
        return mix(c, SNOW * (.86 + .22 * w)[:, None], np.clip(sn + cor * (n[:, 2] > .15) * (z > -.07), 0, 1))
    sculpt(st, 'deck', [('MainDeck', F, 60000, col, dict(e=.008, seed=2, grain=1.8, crease=.6, bump=.0012, wet=.62))], 4096, .017)
    for m, z, mat, r in ((.052, -.006, 'cyan', .0055), (0, -.050, 'core', .0115)):
        o = octagon(X0 - m, YF + m, YB - m, .16 - m * .45)
        for a, b in zip(o, o[1:] + o[:1]):
            cord(st, 'MainDeck', M[mat], [A(*a, z), (A(*a, z) + A(*b, z)) / 2, A(*b, z)], r)
    for z in (-.44, -.835, -1.265):                                         # the light inside the column showing between its collars
        band(st, 'MainDeck', M['stream'], (0, .068, z), .276, .16)


def cone_(p, l, r):
    p = A(*p)
    return chain([p + A(0, 0, .02), p - A(0, 0, l)], [r, .003])


def band(st, node, mat, c, r, h, n=28, tile=.5):
    """A strip round a drum."""
    c = A(*c)
    V, N, U, F = [], [], [], []
    for i in range(n + 1):
        a = 2 * np.pi * i / n
        d = A(np.sin(a), -np.cos(a), 0)
        V += [c + d * r - A(0, 0, h / 2), c + d * r + A(0, 0, h / 2)]
        N += [d, d]
        U += [(round(2 * np.pi * r / tile) * i / n, 0), (round(2 * np.pi * r / tile) * i / n, h / tile)]
    for i in range(n):
        a = i * 2
        F += [(a, a + 2, a + 3), (a, a + 3, a + 1)]
    st.add(node, mat, V, N, U, F)


def platforms(st, M, cr, stage):
    w = .165
    F = Field((-w - .03, -.16, -.11), (w + .03, .18, .02), .0034 if QUICK else .0024)
    F.add(prism(octagon(w, -.125, .145, .060), -.030, 0, .004))
    F.cut(Shape(lambda p: smax(np.abs(poly2(octagon(w - .024, -.101, .121, .050))(p[:, :2])) - .0022, np.abs(p[:, 2]) - .0045, .001).astype(np.float32), A(-.2, -.2, -.01), A(.2, .2, .01)), .001)
    F.cut(Shape(lambda p: smax(np.abs(poly2(octagon(w, -.125, .145, .060))(p[:, :2])) - .006, np.abs(p[:, 2] + .016) - .006, .002).astype(np.float32), A(-.2, -.2, -.03), A(.2, .2, 0)), .002)
    F.add(disc((0, .01, -.046), .070, .034, .008), .004)
    rng = np.random.default_rng(5)
    for x in np.linspace(-.12, .12, 7):
        F.add(cone_((x + rng.uniform(-.01, .01), -.110, -.026), rng.uniform(.018, .05), .0085), .004)

    def col(p, n):
        x, y, z = p.T
        g, wv = fbm(p * 90, 5, 2), fbm(p * 9, 6, 4)
        top = z > -.006
        c = K(136, 152, 180) * (.80 + .4 * (wv - .5) + .24 * (g - .5) + .06)[:, None]
        c = mix(c, K(170, 255, 226), smooth(.001, -.001, atom(np.stack([x, y - .01], 1), .072)) * top * smooth(.36, .48, fbm(p * 26, 8, 3) + .1))
        d = poly2(octagon(w - .024, -.101, .121, .050))(p[:, :2])
        c = mix(c, WHITE * (.8 + .32 * wv)[:, None], (d > 0) * (z > -.032) * 1.0)
        c = mix(c, NAVY, (z < -.031) * 1.0)
        c = mix(c, K(196, 234, 248), (z < -.032) * (y < -.09) * .9)
        sn = smooth(.50, .62, fbm(p * 13, 19, 4) + .12 * n[:, 2] - .02) * smooth(-.04, .01, d) * (n[:, 2] > .1)
        return mix(c, SNOW * (.88 + .2 * wv)[:, None], sn)
    sculpt(st, 'platform', [('P', F, 10000, col, dict(e=.004, seed=5, grain=3, bump=.0008, wet=.6))], 2048, .008)
    o = octagon(w - .001, -.124, .144, .060)
    for a, b in zip(o, o[1:] + o[:1]):
        cord(st, 'P', M['core'], [A(*a, -.016), A((a[0] + b[0]) / 2, (a[1] + b[1]) / 2, -.016), A(*b, -.016)], .0055)
    bulbs(st, 'P', [M['core']], [(0, .01, -.068)], .036, .5)
    three(st, 'P', three_at(stage['platforms'], .165))


LROWS = [(5.9 + .44 * i, -1.55 + .31 * i) for i in range(7)]
CROWS = [(8.1 + .44 * i, -1.60 + .27 * i) for i in range(6)]


def glacier(x, y):
    r, a = np.hypot(x, y), np.degrees(np.arctan2(x, y))
    q = np.stack([x, y, 0 * x], 1)
    n = fbm(q * .55, 4, 3) - .5
    e = y + .9 * n * 2 + .035 * x * x                                       # the ice front, further forward at the sides
    nat = FLOOR - .30 + .06 * n + 1.4 * smooth(7.0, 7.4, e) + 1.2 * smooth(8.6, 9.1, e + .5 * n) + .9 * smooth(10.4, 10.9, e) + .10 * np.maximum(0, e - 7)
    crack = np.abs(fbm(q * [1.1, 1.1, 1], 8, 2) - .5)
    nat = nat - .8 * smooth(.030, .006, crack) * smooth(7.4, 8.2, e)
    h = steps(x, y, nat, LROWS, -47, -20, 9, .05, slope=.8)
    return steps(x, y, h, CROWS, -11.5, 9.5, 12, .05, slope=.35)


def ice_field(st, M, cr, stage):
    v = .064 if QUICK else .042
    F = land((-10.5, 4.4, -2.75), (10.5, 12.2, 2.6), v, glacier, .075, 1.3, 3, ridge=True)

    def col(p, n):
        r, a = np.hypot(p[:, 0], p[:, 1]), np.degrees(np.arctan2(p[:, 0], p[:, 1]))
        c = ice(p, n)
        lamp = 0                                                            # warm light pooled along the terraces
        for rows, a0, a1 in ((LROWS, -46, -21), (CROWS, -10.5, 8.5)):
            for i in (0, 3, 6):
                if i < len(rows):
                    for t in (a0 + 5, (a0 + a1) / 2, a1 - 5):
                        c0 = pol(rows[i][0], np.radians(t), rows[i][1] + .2)
                        lamp = lamp + np.exp(-((p - c0) ** 2).sum(1) / .35)
        c = c * (1 + np.clip(lamp, 0, 1.2)[:, None] * np.array([.42, .12, -.16]))
        return c * (.80 + .20 * smooth(-2.1, -1.0, p[:, 2]))[:, None]
    sculpt(st, 'glacier', [('Glacier', F, 90000, col, dict(e=.05, seed=3, crease=.35, chip=.7, bump=.004, wet=.5))], 4096, .10)
    k = Kit(3)
    for rows, spans in ((LROWS, ((-46, -34.5), (-32.5, -21))), (CROWS, ((-10.8, -1.6), (.4, 8.8)))):
        for i, (r, z) in enumerate(rows):                                   # warm planks on the ice to sit on
            for a0, a1 in spans:
                t = np.radians(np.linspace(a0, a1, 4))
                for p0, p1 in zip(t, t[1:]):
                    a, b = pol(r + .06, p0, z + .045), pol(r + .06, p1, z + .045)
                    k.beam(a, b, .15, .030, WD, WOOD, vary=.12)
                    cr.row(pol(r - .02, p0, z + .062), pol(r - .02, p1, z + .062), .162, full=.90)
        for i in (0, 3, 6):                                                 # heaters standing among them
            if i >= len(rows):
                continue
            for t in (spans[0][1] + 1.0, spans[1][1] + 1.4, spans[0][0] - 1.2):
                p = pol(rows[i][0] + .06, np.radians(t), rows[i][1])
                k.tube(p, p + A(0, 0, .52), .022, STEEL, METAL, 7)
                k.slab([(p[0] + .11 * np.cos(q), p[1] + .11 * np.sin(q)) for q in np.arange(10) * np.pi / 5], p[2] + .53, p[2] + .60, STEEL, METAL, .008, top=.4)
                bulbs(st, 'Heaters', [M['heat']], [p + A(0, 0, .475)], .060, .8)
    st.group('planks', [k.part('Planks', 3)], 2048, voxel=.03)
    # great shards of ice, a frozen fall, snowy pines
    S_ = Field((-1.0, -.8, -.2), (1.0, .8, 3.0), .034 if QUICK else .022, far=.12)
    for (x, y, h, r, t, u) in ((0, 0, 2.8, .46, .12, .1), (.42, -.1, 1.7, .30, .34, -.1), (-.40, -.05, 1.9, .32, -.30, .05), (.15, -.35, 1.05, .22, .15, -.3)):
        w = norm(A(t, u, 1))
        fr = frame(w, (1, .3, 0))
        c = A(x, y, -.1)

        def shard(p, w=w, fr=fr, c=c, h=h, r=r):
            q = p - c
            z = q @ w
            a, b = q @ fr[:, 0], q @ fr[:, 1]
            hx = np.max([a * np.cos(i * np.pi / 3) + b * np.sin(i * np.pi / 3) for i in range(6)], 0)
            return np.maximum(hx - r * np.clip(1.05 - .35 * z / h, 0, 2), (z + hx * .9 - h) * .7).astype(np.float32)
        S_.add(Shape(shard, A(-1, -.8, -.2), A(1, .8, 3.0)))
    sculpt(st, 'shards', [('Shard', S_, 7000, lambda p, n: ice(p, n, 5, base=K(126, 206, 226)), dict(e=.02, seed=5, crease=.2, chip=1.0, bump=.002, wet=.35))], 1024, .05)
    b = lift(st, 'Shard')
    rng = np.random.default_rng(4)
    for x, y, s, a in ((-3.1, 7.6, .85, .2), (2.35, 7.7, .75, -.3), (-7.8, 6.2, .9, .6), (8.6, 7.2, 1.2, -.7), (-2.6, 11.2, 1.1, .5), (3.0, 11.3, 1.2, 2.2), (-6.2, 10.6, 1.3, 1.0), (6.7, 10.9, 1.5, -.2), (-1.4, 5.6, .32, .9), (1.6, 5.4, .30, -.8)):
        stand(st, 'Shards', b, (x, y, at_ground(glacier, x, y) - .1), a, s, flip=rng.random() < .5)
    for x, y, h in ((-4.9, 9.9, 2.2), (-5.7, 10.4, 2.8), (-3.5, 10.3, 2.4), (4.3, 9.9, 2.0), (-8.6, 9.0, 2.7), (-7.6, 9.6, 2.1), (8.0, 9.7, 2.6), (.4, 11.7, 2.3), (-.8, 11.9, 2.8), (1.5, 11.9, 2.5)):
        z = at_ground(glacier, x, y)
        for t in np.linspace(.10, .97, 12):
            r = .80 * (1 - t) + .08
            n = int(28 * (1 - t) + 9)
            a = rng.uniform(-1.9, 1.9, n)
            d = np.stack([np.sin(a), -np.cos(a), 0 * a], 1)
            leaves(st, 'Pines', M['pine'], np.tile(A(x, y, z + h * t), (n, 1)) + d * r * .2, d + A(0, 0, -.42), np.tile(A(0, -.6, 1), (n, 1)), r * rng.uniform(.75, 1.05, n), .30 * (1.1 - t * .6), np.clip(.45 + .30 * t + rng.normal(size=n) * .22, 0, .99), 4, normal=d + A(0, 0, .6), droop=.2)


def reactor(st, M, cr, stage):
    """The station on the right: a drum with galleries round it, the core's rings above."""
    o = A(5.35, 8.3, FLOOR)
    k = Kit(5)
    n = 20
    dr = lambda r: [(o[0] + r * np.cos(t), o[1] + r * np.sin(t)) for t in (np.arange(n) + .5) * 2 * np.pi / n]
    k.slab(dr(1.75), FLOOR - .1, -1.35, NAVY, METAL, .03)
    k.slab(dr(1.55), -1.40, .85, WHITE * .92, METAL, .02)
    for a in np.arange(n) * 2 * np.pi / n:
        d = A(np.cos(a), np.sin(a), 0)
        if d[1] < .35:
            k.beam(o + d * 1.58 + A(0, 0, .8), o + d * 1.58 + A(0, 0, 3.0), .07, .09, STEEL, METAL)
    for z in (-.30, .80):                                                   # galleries
        for i in range(n):
            t0, t1 = (i - .5) * 2 * np.pi / n, (i + .5) * 2 * np.pi / n
            if np.sin((t0 + t1) / 2) > .30:
                continue
            P = [(o[0] + r * np.cos(t), o[1] + r * np.sin(t)) for r, t in ((1.5, t0), (2.25, t0), (2.25, t1), (1.5, t1))]
            k.slab(P, z - .05, z, STEEL, METAL, .008)
            a, b = A(*P[1], z), A(*P[2], z)
            k.beam(a - A(0, 0, .05), b - A(0, 0, .05), .05, .11, ORANGE, METAL)
            k.beam(A(o[0] + 2.1 * np.cos(t0), o[1] + 2.1 * np.sin(t0), z - .05), A(o[0] + 1.58 * np.cos(t0), o[1] + 1.58 * np.sin(t0), z - .55), .05, .06, STEEL, METAL)
            k.tube(a, a + A(0, 0, .27), .011, STEEL, METAL, 5)
            k.tube(a + A(0, 0, .27), b + A(0, 0, .27), .013, WHITE, METAL, 6)
            cr.row(a + A(0, 0, .012), b + A(0, 0, .012), .165, full=.93)
            q0, q1 = [A(o[0] + 1.86 * np.cos(t), o[1] + 1.86 * np.sin(t), z + .13) for t in (t0, t1)]
            k.beam(q0, q1, .15, .03, WD, WOOD)
            cr.row(q0 + (a - q0) * .16 , q1 + (b - q1) * .16, .17, full=.8)
            m = (t0 + t1) / 2                                               # its windows
            c = A(o[0] + 1.565 * np.cos(m), o[1] + 1.565 * np.sin(m), z + .46)
            window(st, 'Panes', M['win'], c, -(m + np.pi / 2), .34, .40, int(k.rng.integers(12)))
    k.slab(dr(1.66), 1.55, 1.68, NAVY * 1.2, METAL, .02)
    k.slab(dr(1.66), 2.95, 3.12, NAVY * 1.2, METAL, .02)
    k.slab(dr(1.60), 3.12, 3.5, WHITE, METAL, .02, top=.55)
    k.tube(o + A(0, 0, 5.6), o + A(0, 0, 6.6), .05, STEEL, METAL, 8)
    # pipes away to the glacier, valves
    for y, z, r in ((7.2, -1.62, .12), (7.05, -1.90, .09)):
        k.tube((o[0] - 1.6, y, z), (2.2, y + .3, z), r, ORANGE if r > .1 else STEEL * 1.2, METAL, 12)
        for x in (3.5, 2.7):
            k.tube((x, y + .15, z), (x - .06, y + .16, z), r * 1.35, STEEL, METAL, 12)
            k.box((x, y + .15, (z + FLOOR) / 2), (.05, .06, (z - FLOOR) / 2), NAVY, METAL, 2)
    band(st, 'Core', M['stream'], (o[0], o[1], 2.30), .62, 1.5, 24, .8)
    band(st, 'Core', M['cyan'], (o[0], o[1], 1.62), .80, .06)
    band(st, 'Core', M['cyan'], (o[0], o[1], 2.98), .80, .06)
    sign(st, k, M, 0, (o[0] - .55, o[1] - 2.30, .34), -.10, 1.25, NAVY, kind=METAL)
    sign(st, k, M, 1, (o[0] - .75, o[1] - 2.32, -.82), -.12, 1.15, NAVY, kind=METAL)
    sign(st, k, M, 4, (o[0] + .85, o[1] - 2.15, -.78), .3, .7, NAVY, kind=METAL)
    k.at()
    st.group('reactor', [k.part('Reactor', 4)], 2048 if QUICK else 4096, voxel=.03)
    for i, (r, z, t) in enumerate(((1.02, 2.05, .16), (1.18, 2.55, -.12))):  # the rings, about their own middles (movers: spin)
        R = Kit(7 + i)
        c = A(o[0], o[1], z)
        T = np.array([[1, 0, 0], [0, np.cos(t), -np.sin(t)], [0, np.sin(t), np.cos(t)]])
        R.at(c, R=T)
        R.ring((0, 0, 0), r - .09, r + .02, .10, WHITE, METAL, 30)
        for a in np.arange(6) * np.pi / 3:
            R.box((np.cos(a) * r, np.sin(a) * r, 0), (.10, .10, .09), ORANGE if i else NAVY, METAL, 2, .02, R=np.array([[np.cos(a), -np.sin(a), 0], [np.sin(a), np.cos(a), 0], [0, 0, 1.]]))
            bulbs(st, f'Ring{i}', [M['core']], [c + T @ A(np.cos(a) * (r + .11), np.sin(a) * (r + .11), 0)], .05, 1)
        st.group(f'ring{i}', [R.part(f'Ring{i}', 4)], 512, voxel=.02)
        print(f'Ring{i} turns about', c, flush=True)


def cat(k, cr, st, M, o, a, col):
    """A snow-cat: tracks, a cab, people along its roof and its flat bed."""
    o, R = A(*o), rotz(a)
    k.at(o, a)
    for y in (-.36, .36):
        k.box((0, y, .16), (.70, .13, .13), K(40, 44, 58), METAL, 0, .06)
        for i in range(12):
            k.box((-.62 + i * .113, y, .30), (.035, .14, .014), STEEL * .8, METAL, 1, .004)
            k.box((-.62 + i * .113, y - .135, .16), (.035, .012, .12), STEEL * .8, METAL, 2, .004)
        for i in range(4):
            k.tube((-.48 + i * .32, y - .14, .15), (-.48 + i * .32, y - .10, .15), .085, col, METAL, 10)
    k.box((0, 0, .38), (.74, .40, .06), col, METAL, 0, .02)
    k.box((.36, 0, .66), (.30, .34, .23), col, METAL, 0, .05)
    k.box((.36, -.345, .72), (.21, .008, .11), K(80, 130, 150), METAL, 0)
    k.box((.36, 0, .905), (.33, .37, .025), WHITE, METAL, 0, .01)
    k.box((-.34, 0, .46), (.38, .36, .025), WD, WOOD, 0)
    k.at()
    cr.row(o + R @ A(-.70, -.37, .49), o + R @ A(.02, -.37, .49), .165, full=1)
    cr.row(o + R @ A(-.66, -.06, .57), o + R @ A(.0, -.06, .57), .17, full=.9)
    cr.row(o + R @ A(.08, -.36, .935), o + R @ A(.64, -.36, .935), .17, full=.95)
    bulbs(st, 'Lamps', [M['lamp']], [o + R @ A(.10, -.34, .97), o + R @ A(.62, -.34, .97)], .035)


def camp(st, M, cr, stage):
    k = Kit(9)
    cat(k, cr, st, M, (-1.35, 6.15, FLOOR), -.10, ORANGE)
    cat(k, cr, st, M, (2.55, 5.65, FLOOR), .20, K(64, 176, 186))
    # the warm deck on stilts, left front, and a cocoa stand
    x0, x1, y0, y1, z = -7.9, -5.6, 4.35, 5.5, -1.25
    for i in range(3):
        k.planks(x0, x1, y0 + i * .40, y0 + i * .40 + .40, z + i * .22, WD, w=.10)
        k.box(((x0 + x1) / 2, y0 + i * .40 + .02, z + i * .22 - .12), ((x1 - x0) / 2, .02, .10), ORANGE if i == 0 else NAVY, METAL, 0)
        cr.row((x0 + .05, y0 + i * .40 - .01, z + i * .22 + .01), (x1 - .05, y0 + i * .40 - .01, z + i * .22 + .01), .162, full=.92)
    for x in np.linspace(x0 + .1, x1 - .1, 4):
        k.beam((x, y0 + .12, FLOOR - .1), (x, y0 + .12, z), .08, .08, STEEL, METAL)
        k.beam((x, y1, FLOOR - .1), (x, y1, z + .4), .08, .08, STEEL, METAL)
    k.at((3.75, 5.05, FLOOR), .35)
    k.box((0, 0, .30), (.52, .22, .30), WD, WOOD, 0)
    k.box((0, -.03, .62), (.58, .28, .025), WD * 1.2, WOOD, 0)
    for x in (-.5, .5):
        k.box((x, -.1, .95), (.022, .022, .34), STEEL, METAL, 2)
        k.box((x, .2, .95), (.022, .022, .34), STEEL, METAL, 2)
    for i in range(7):
        k.box((-.54 + i * .18, 0, 1.30), (.09, .38, .016), ORANGE if i % 2 else WHITE, CLOTH, 1, R=np.array([[1, 0, 0], [0, .97, .24], [0, -.24, .97]]), vary=0)
    k.at()
    sign(st, k, M, 2, A(3.75, 5.05, FLOOR) + rotz(.35) @ A(0, -.25, .30), .35, .62, WD)
    sign(st, k, M, 5, (-.65, 5.35, FLOOR + .42), -.08, .55, STEEL, posts=.35, kind=METAL)
    sign(st, k, M, 3, (-4.35, 6.05, FLOOR + .62), -.55, .75, STEEL, posts=.5, kind=METAL)
    sign(st, k, M, 7, (-5.9, 8.7, at_ground(glacier, -5.9, 8.7) + .95), -.6, 1.5, NAVY, posts=.75, kind=METAL)
    for x, y, h in ((-4.3, 5.0, 1.75), (-7.95, 4.6, 2.3), (4.7, 5.0, 1.75), (7.9, 5.2, 2.2), (-3.0, 7.4, 1.8), (1.9, 7.4, 1.7)):          # lamp posts
        k.tube((x, y, FLOOR - .1), (x, y, FLOOR + h), .032, STEEL, METAL, 8)
        k.box((x, y, FLOOR + h + .03), (.10, .10, .025), NAVY, METAL, 0)
        bulbs(st, 'Lamps', [M['lamp']], [(x, y, FLOOR + h - .05)], .065, 1)
    st.group('camp', [k.part('Camp', 4)], 2048 if QUICK else 4096, voxel=.03)
    F4 = [M[f'flag{i}'] for i in range(4)]
    z = FLOOR
    bunting(st, (-7.95, 4.6, z + 2.2), (-4.3, 5.0, z + 1.65), M['wire'], F4, .25, .20, .14)
    bunting(st, (4.7, 5.0, z + 1.65), (7.9, 5.2, z + 2.1), M['wire'], F4, .25, .20, .14)
    festoon(st, (-3.0, 7.4, z + 1.75), (1.9, 7.4, z + 1.65), M['wire'], [M['lamp'], M['cyan']], .30, .22, .032)
    festoon(st, (-4.3, 5.0, z + 1.7), (-3.0, 7.4, z + 1.75), M['wire'], [M['lamp'], M['cyan']], .2, .22, .030)
    rng = np.random.default_rng(3)
    puffs(st, 'Drifts', M['snow'], [(rng.uniform(-9, 9), rng.uniform(5.2, 6.2), FLOOR - .05) for _ in range(34)], .24, rng, .42)


def lake(st, M, cr, stage):
    def paint(p):
        x, y = p.T
        q = np.stack([x, y, 0 * x], 1)
        w, f, g = fbm(q * .7, 3, 4), fbm(q * 4, 5, 3), fbm(q * 24, 6, 2)
        c = mix(np.broadcast_to(K(84, 160, 200), (len(p), 3)), K(28, 78, 134), smooth(.38, .64, w))
        for s, fr, wd in ((8, .8, .010), (9, 1.9, .007), (10, 4.2, .006)):
            cr_ = np.abs(fbm(q * fr + s, s, 2) - .5)
            c = mix(c, K(212, 242, 250), smooth(wd, wd * .25, cr_) * .8)
            c = mix(c, K(150, 206, 230), smooth(wd * 4, wd, cr_) * .25)
        c = c * (.88 + .24 * f)[:, None]
        d = np.hypot(x, y - .3)
        c = c + (np.exp(-(d / 1.5) ** 2) * .55)[:, None] * K(60, 220, 170)      # the core's light in the ice under the deck
        sn = smooth(.50, .66, fbm(q * [1.0, 2.2, 1], 12, 4) + .34 * smooth(4.4, 5.6, y + .8 * (w - .5)))
        c = mix(c, SNOW * (.84 + .26 * f)[:, None], sn)
        return c, .02 * (f - .5) * sn, .25 + .65 * sn
    sheet(st, 'lake', 'Lake', paint, -11.5, 11.5, -4.5, 9, FLOOR, 4096, h=.6)


PARTS = [deck, platforms, ice_field, reactor, camp, lake]
