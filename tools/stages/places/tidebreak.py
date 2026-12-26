"""Tidebreak Harbor: the fleet's in and there's a storm out at sea. People on the quay steps, along the boats' rails, on the
market's balconies and the breakwater; the lighthouse turning, the crane swinging its net."""
from kit import *  # noqa: F401,F403

WD, OLD, STONE_, SLATE = K(168, 122, 82), K(116, 96, 84), K(142, 142, 138), K(70, 88, 106)
CREAM, RED, TEAL, NAVY, YEL, ROPE, RUST = K(236, 226, 202), K(186, 62, 50), K(44, 122, 130), K(44, 66, 92), K(232, 172, 62), K(206, 174, 118), K(146, 78, 52)
WATER = -2.10


def materials(st, pic):
    M = {k: st.material('glow_' + k, c) for k, c in dict(lamp=(1.0, .78, .42), red=(1.0, .26, .18), green=(.36, 1.0, .56), beam=(1.0, .94, .74)).items()}
    M['signs'] = st.material('signs', maps=[pic('signs.jpg')])
    M['wire'] = st.material('wire', K(66, 58, 56))
    M['stone'] = tiled(st, 'stone', 'brick', STONE_ * .92, 2.4, 3)
    M['w_plank'], M['w_red'], M['w_teal'], M['w_cream'] = (tiled(st, n, 'plank', c, 1.2, i) for i, (n, c) in enumerate((('plank', OLD), ('redwall', RED * .9), ('tealwall', TEAL), ('creamwall', CREAM * .84))))
    M['win'] = panes(st, 'panes', (1.0, .76, .40), (.98, .86, .60), 5)
    for i, c in enumerate((RED, CREAM, TEAL, YEL)):
        M[f'flag{i}'] = st.material(f'flag{i}', c)
    M['foam'] = st.material('foam', K(214, 232, 232))
    M['grass'] = st.material('sway_grass', maps=[leaf_sheet('blade', [K(60, 84, 62), K(96, 118, 74), K(140, 150, 92), K(190, 184, 122)])], cut=True)

    def net(u, v):
        d = np.minimum(np.abs(np.mod((u + v) * 12, 1) - .5), np.abs(np.mod((u - v) * 12, 1) - .5))
        return K(176, 150, 106) * (.7 + .3 * (d < .1))[:, None]
    n = 128
    y, x = np.mgrid[:n, :n] / n
    d = np.minimum(np.abs(np.mod((x + y) * 6, 1) - .5), np.abs(np.mod((x - y) * 6, 1) - .5))
    import tempfile
    p = os.path.join(tempfile.gettempdir(), f'_net{os.getpid()}.png')
    png_save(np.concatenate([np.broadcast_to(K(186, 158, 110), (n, n, 3)), (d < .11)[..., None] * 1.0], 2).astype(np.float32), p)
    M['net'] = st.material('net', maps=[open(p, 'rb').read()], cut=True)
    os.remove(p)

    def w(u, v):
        def rep(fu, fv, s):
            a = [noise(np.stack([(u - i) * fu, (v - j) * fv, 0 * u + s], 1), 3) for i in (0, 1) for j in (0, 1)]
            return (a[0] * (1 - u) + a[2] * u) * (1 - v) + (a[1] * (1 - u) + a[3] * u) * v
        r = .5 * rep(7, 16, 1) + .3 * rep(16, 36, 2) + .2 * rep(38, 80, 3)
        c = mix(np.broadcast_to(K(20, 70, 86), (len(u), 3)), K(58, 128, 134), smooth(.38, .60, r))
        c = mix(c, K(150, 196, 190), smooth(.60, .67, r) * .7)
        return mix(c, K(236, 244, 238), smooth(.66, .71, r))
    M['water'] = st.material('water_sea', maps=[tile_picture(w, 1024, 1024)])
    return M


def anchor(q, s):
    p = q / s
    x, y = np.abs(p[:, 0]), p[:, 1]
    d = np.maximum(x - .10, np.abs(y - .05) - .78)
    d = np.minimum(d, np.abs(np.hypot(x, y - .90) - .16) - .065)
    d = np.minimum(d, np.maximum(np.abs(y - .52) - .075, x - .40))
    a = np.abs(np.hypot(x, y + .10) - .66) - .10
    d = np.minimum(d, np.maximum(a, y + .22))
    d = np.minimum(d, np.maximum.reduce([-(y + .46), (y + .02) * .8 + (x - .60) * .9 - .05, (y + .1) * .8 - (x - .60) * .9 - .12]) * .8)
    return d * s


def deck(st, M, cr, stage):
    F = Field((-.95, -.50, -2.85), (.95, .56, .05), .0072 if QUICK else .0054)
    F.add(prism(octagon(X0 - .012, YF + .012, YB - .012, .10), -.055, -.002, .005))
    o = octagon(X0 - .02, YF + .022, YB - .022, .10)
    for a, b in zip(o, o[1:] + o[:1]):                                      # heavy squared timbers round it
        F.add(beam_((*a, -.050), (*b, -.050), .026, .046), .004)
    n = 17
    ys = np.linspace(YF + .05, YB - .05, 9)
    for y in ys[1:-1]:
        F.cut(prism([(-.76, y - .0032), (.76, y - .0032), (.76, y + .0032), (-.76, y + .0032)], -.0125, .05, .002), .002)
    rng = np.random.default_rng(3)
    for i in range(8):
        for x in np.sort(rng.uniform(-.65, .65, 2)):
            F.cut(prism([(x - .003, ys[i]), (x + .003, ys[i]), (x + .003, ys[i + 1]), (x - .003, ys[i + 1])], -.0115, .05, .002), .002)
    for x in np.linspace(-.68, .68, 6):                                     # joists
        F.add(beam_((x, YF + .045, -.125), (x, YB - .045, -.125), .034, .034), .004)
    for y in (YF + .10, YB - .10):
        F.add(beam_((-.74, y, -.195), (.74, y, -.195), .040, .040), .004)
    P = [(m * x, y) for m in (-1, 1) for x in (.20, .60) for y in (YF + .10, YB - .10)]
    for i, (x, y) in enumerate(P):                                          # piles, leaning a little, thick with weed at the waterline
        l = .05 * np.sin(i * 2.3)
        F.add(rough(rod((x, y, -.20), (x * 1.06 + l, y, -2.85), .066, .078), .008, 9, i, 3), .008)
        F.add(rough(rod((x * 1.05 + l * .7, y, WATER - .06), (x * 1.05 + l * .7, y, WATER + .22), .092, .078), .022, 16, i + 20, 3), .02)
        for z in (-.36, -.42):
            F.add(ring_((x * 1.005, y, z), .070, .016), .004)
    for y in (YF + .10, YB - .10):                                          # braces
        for a, b in (((-.60, -.45), (-.20, -1.55)), ((-.20, -.45), (-.60, -1.55)), ((.60, -.45), (.20, -1.55)), ((.20, -.45), (.60, -1.55))):
            F.add(beam_((a[0], y - .05, a[1]), (b[0] * 1.03, y - .05, b[1]), .020, .036), .006)
    for x in (-.44, 0, .44):                                                # tyres hung over the front as fenders
        F.add(tyre((x, YF - .012, -.135), .062, .026), .003)
    for m in (-1, 1):                                                       # coils of rope at the corners, below the floor's edge
        for z in (-.028, -.052, -.076):
            F.add(ring_((m * (X0 - .055), YF + .058, z), .050, .013), .003)

    def col(p, nn):
        x, y, z = p.T
        ix = np.digitize(y, ys)
        v = np.array([0, .10, -.08, .06, -.10, .09, -.03, .05, -.07, .04])[ix % 10]
        g = fbm(np.stack([x * 4 + ix * 3.1, y * 60, z * 40], 1), 5, 3)
        c = K(172, 132, 96) * (1 + v)[:, None] * (.62 + .66 * g)[:, None]
        top = z > -.020
        r = np.hypot(x, y - .02)
        wear = smooth(.36, .50, .5 * fbm(p * 12, 8, 3) + .5 * g + .06)
        c = mix(c, NAVY * 1.1 * (.8 + .4 * g)[:, None], smooth(.262, .258, r) * top * wear)
        c = mix(c, CREAM, smooth(.012, .009, np.abs(r - .250)) * top * wear)
        c = mix(c, K(248, 226, 170), smooth(.002, -.002, anchor(np.stack([x, y - .005], 1), .185)) * top * wear)
        wetp = smooth(.56, .66, fbm(p * [2.6, 5, 1], 9, 3))                 # rain lying on the boards
        c = c * (1 - .28 * wetp * top)[:, None]
        rim = rim_d(p, m=.050) > 0
        rm = (z > -.10) & rim
        g2 = fbm(p * [6, 40, 40], 11, 3)
        c = mix(c, OLD * 1.15 * (.60 + .72 * g2)[:, None], rm * 1.0)
        st_ = np.mod((x + y) * 6, 1) < .5
        c = mix(c, np.where(st_[:, None], YEL, NAVY * .8), rm * (np.abs(x) > .60) * (z > -.10) * smooth(.42, .54, fbm(p * 14, 12, 3) + .06))
        lo = z < -.092
        g3 = fbm(p * [22, 22, 4], 13, 4)
        c = mix(c, OLD * (.52 + .70 * g3)[:, None], lo * 1.0)
        c = mix(c, K(66, 104, 72) * (.6 + .8 * fbm(p * 30, 14, 2))[:, None], smooth(WATER + .55, WATER + .20, z + .3 * (g3 - .5)) * lo)
        c = mix(c, K(206, 204, 186), (z < WATER + .26) * smooth(.60, .68, fbm(p * 46, 15, 2)))
        ty = np.min([np.maximum(np.abs(np.hypot(x - q, z + .135) - .062) - .034, np.abs(y - YF + .012) - .034) for q in (-.44, 0, .44)], 0) < 0
        c = mix(c, K(46, 46, 54) * (.8 + .4 * g)[:, None], ty * 1.0)
        rp = np.min([np.abs(np.hypot(x - m * (X0 - .055), y - YF - .058) - .050) for m in (-1, 1)], 0) < .018
        rp = (rp & (z < -.012) & (z > -.094)) | (((np.abs(z + .39) < .055)) & (np.min([np.hypot(x - a * 1.005, y - b) for a, b in P], 0) < .092) & (np.min([np.hypot(x - a * 1.005, y - b) for a, b in P], 0) > .069))
        return mix(c, ROPE * (.72 + .36 * np.sin((x + y + z * 2) * 380) * .5 + .18)[:, None], rp * 1.0)
    sculpt(st, 'deck', [('MainDeck', F, 60000, col, dict(e=.008, seed=2, grain=2.0, crease=.62, bump=.0012, wet=.60))], 4096, .017)
    for x in (-.70, -.22, .22, .70):
        bulbs(st, 'MainDeck', [M['lamp']], [(x, YF + .045, -.195)], .020)


def beam_(a, b, w, h):
    """A squared timber for sculpting."""
    a, b = A(*a), A(*b)
    z = norm(b - a)
    x = np.cross(A(0, 0, 1), z)
    x = norm(x) if np.linalg.norm(x) > 1e-3 else A(1, 0, 0)
    y, l, m = np.cross(z, x), np.linalg.norm(b - a) / 2, (a + b) / 2
    def fn(p):
        q = p - m
        d = np.stack([np.abs(q @ x) - w, np.abs(q @ y) - h, np.abs(q @ z) - l], 1) + .006
        return (np.linalg.norm(np.maximum(d, 0), axis=1) + np.minimum(d.max(1), 0) - .006).astype(np.float32)
    e = np.abs(x) * w + np.abs(y) * h + np.abs(z) * l
    return Shape(fn, m - e, m + e)


def ring_(c, r, t):
    c = A(*c)
    return Shape(lambda p: (np.hypot(np.hypot(p[:, 0] - c[0], p[:, 1] - c[1]) - r, p[:, 2] - c[2]) - t).astype(np.float32), c - [r + t, r + t, t], c + [r + t, r + t, t])


def tyre(c, r, t):
    c = A(*c)
    def fn(p):
        q = p - c
        a = np.arctan2(q[:, 2], q[:, 0])
        return (np.hypot(np.hypot(q[:, 0], q[:, 2]) - r, q[:, 1] * .85) - t + .0025 * (np.sin(a * 26) > .3) * (np.hypot(q[:, 0], q[:, 2]) > r)).astype(np.float32)
    return Shape(fn, c - [r + t, t * 1.3, r + t], c + [r + t, t * 1.3, r + t])


def platforms(st, M, cr, stage):
    w = .195
    F = Field((-w - .03, -.17, -.12), (w + .03, .19, .02), .0036 if QUICK else .0026)
    F.add(prism(octagon(w - .004, -.121, .141, .030), -.026, -.001, .003))
    o = octagon(w - .009, -.116, .136, .030)
    for a, b in zip(o, o[1:] + o[:1]):
        F.add(beam_((*a, -.0165), (*b, -.0165), .011, .0165), .002)
    ys = np.linspace(-.10, .12, 6)
    for y in ys[1:-1]:
        F.cut(prism([(-.2, y - .002), (.2, y - .002), (.2, y + .002), (-.2, y + .002)], -.0085, .03, .001), .001)
    for x in (-.12, .12):
        F.add(beam_((x, -.105, -.045), (x, .125, -.045), .015, .019), .002)
    F.add(beam_((-.17, .01, -.070), (.17, .01, -.070), .014, .014), .003)
    for x in (-.155, .155):
        for y in (-.085, .105):
            F.add(ring_((x, y, -.036), .022, .0085), .002)

    def col(p, n):
        x, y, z = p.T
        ix = np.digitize(y, ys)
        g = fbm(np.stack([x * 6 + ix * 3.1, y * 90, z * 60], 1), 5, 3)
        c = K(172, 132, 96) * (1 + np.array([0, .1, -.08, .07, -.06, .08, 0])[ix % 7])[:, None] * (.64 + .64 * g)[:, None]
        top = z > -.008
        wear = smooth(.36, .48, fbm(p * 26, 8, 3) + .1)
        c = mix(c, K(250, 236, 196), smooth(.001, -.001, anchor(np.stack([x, y - .005], 1), .078)) * top * wear)
        rim = poly2(octagon(w - .020, -.105, .125, .028))(p[:, :2]) > 0
        c = mix(c, OLD * 1.15 * (.62 + .7 * fbm(p * [10, 60, 60], 11, 3))[:, None], rim * 1.0)
        st_ = np.mod((x + y) * 11, 1) < .5
        c = mix(c, np.where(st_[:, None], YEL, NAVY * .8), rim * (np.abs(x) > .135) * smooth(.42, .54, fbm(p * 26, 12, 3) + .06))
        c = mix(c, OLD * (.60 + .6 * g)[:, None], (z < -.034) * 1.0)
        rp = np.min([np.abs(np.hypot(x - a, y - b) - .022) for a in (-.155, .155) for b in (-.085, .105)], 0) < .0105
        return mix(c, ROPE * (.80 + .2 * np.sin((x + y) * 700))[:, None], rp * (z < -.027))
    sculpt(st, 'platform', [('P', F, 11000, col, dict(e=.004, seed=5, grain=3, bump=.0009))], 2048, .008)
    bulbs(st, 'P', [M['lamp']], [(-.12, -.112, -.045), (.12, -.112, -.045)], .010)
    three(st, 'P', three_at(stage['platforms'], .195))


def frame_proto(st):
    k = Kit(9)
    for m in (-1, 1):
        k.box((m * .55, -.02, 0), (.055, .03, .54), CREAM, WOOD, 2, .010)
        k.box((m * .80, -.012, 0), (.17, .022, .50), TEAL, WOOD, 2, .010)    # shutters
        for q in range(5):
            k.box((m * .80, -.036, -.36 + q * .18), (.12, .008, .055), TEAL * 1.15, WOOD, 0, .004)
    k.box((0, -.025, .55), (.66, .045, .055), CREAM, WOOD, 0, .010)
    k.box((0, -.045, -.55), (.66, .075, .045), CREAM, WOOD, 0, .010)
    st.group('frame', [k.part('F', 2)], 512, voxel=.05)
    return lift(st, 'F')


def house(st, k, cr, M, fr, x, y, w, d, z0, z1, mat, rf, rng, balc=(), a=0.0, floors=2, top=True, bare=()):
    """A timber house: gable to the water, beams, windows, balconies with people."""
    c = A(x, y, 0)
    R = rotz(a)
    at = lambda p, q, z: c + R @ A(p, q, z)
    wall(st, 'Houses', mat, at(0, 0, (z0 + z1) / 2), (w, d, (z1 - z0) / 2), a, faces='flr')
    h = w * .95
    st.plain('Houses', mat, [at(-w, -d, z1), at(w, -d, z1), at(0, -d, z1 + h)], [(0, 1, 2)], [[(0, 0), (2 * w / 1.2, 0), (w / 1.2, h / 1.2)]])
    k.at(c, a)
    s, ang = np.hypot(w, h) + .16, np.arctan2(h, w)
    for m in (-1, 1):                                                       # the roof, in courses of slates
        for j in range(6):
            t = (j + .5) / 6
            px, pz = m * (w + .13) * t, z1 + h + .05 - (h + .12) * t
            Rr = np.array([[np.cos(ang), 0, m * np.sin(ang)], [0, 1, 0], [-m * np.sin(ang), 0, np.cos(ang)]])
            k.box((px, -.04, pz + .012 * (j % 2)), (s / 12 + .02, d + .16, .024), rf * (1 + .08 * ((j * 7) % 3 - 1)), STONE, 1, .008, R=Rr)
        k.beam((m * (w + .12), -d - .17, z1 - .07), (0, -d - .17, z1 + h + .06), .05, .11, CREAM, WOOD)
        k.box((m * w, -d, (z0 + z1) / 2), (.05, .05, (z1 - z0) / 2), CREAM * .9, WOOD, 2)
    k.box((0, -.04, z1 + h + .08), (.05, d + .20, .05), rf * .8, STONE, 1)
    fh = (z1 - z0) / floors
    for f in range(floors):
        z = z0 + fh * (f + .5) + .03
        k.box((0, -d - .01, z0 + fh * f), (w, .04, .05), CREAM * .9, WOOD, 0)
        n = max(2, int(w / .42))
        for i in range(0 if f in bare else n):
            p = -w + 2 * w * (i + .5) / n
            window(st, 'Windows', M['win'], at(p, -d - .012, z), a, .24, .40, int(rng.integers(12)) if rng.random() < .75 else 12 + int(rng.integers(4)), fr)
        if f in balc:
            b, zz = .50, z - .30
            k.planks(-w, w, -d - b, -d, zz, WD, w=.12, along='y')
            k.box((0, -d - b, zz - .05), (w, .03, .05), WD * .8, WOOD, 0)
            for p in np.linspace(-w + .06, w - .06, max(2, int(w / .5) + 1)):
                k.beam((p, -d, zz - .45), (p, -d - b * .85, zz - .06), .05, .05, WD * .8, WOOD)
            for p in np.linspace(-w, w, max(3, int(w / .16))):
                k.tube((p, -d - b, zz), (p, -d - b, zz + .27), .012, CREAM, WOOD, 5)
            k.box((0, -d - b, zz + .28), (w, .025, .018), CREAM, WOOD, 0)
            cr.row(at(-w + .04, -d - b, zz + .012), at(w - .04, -d - b, zz + .012), .165, full=.92)
            k.box((0, -d - .17, zz + .12), (w - .1, .075, .02), WD * 1.1, WOOD, 0)
            cr.row(at(-w + .1, -d - .23, zz + .14), at(w - .1, -d - .23, zz + .14), .17, full=.8)
    if top:
        window(st, 'Windows', M['win'], at(0, -d - .012, z1 + h * .30), a, .22, .30, int(rng.integers(12)), fr)
    k.at()


def quay(st, M, cr, stage):
    rng, k, fr = np.random.default_rng(3), Kit(3), frame_proto(st)
    # the old stone quay, left: broad steps down to the water
    wall(st, 'Quay', M['stone'], (-5.6, 8.4, (-.05 + WATER - .5) / 2), (3.5, 1.6, (-.05 - WATER + .5) / 2), faces='frt')
    for j in range(6):
        y0, z = 5.15 + j * .37, -1.62 + j * .27
        k.box((-5.45, y0 + .19, (z + WATER - .4) / 2), (3.05 - .06 * (j % 2), .20, (z - WATER + .4) / 2), STONE_ * (.98 + .05 * (j % 2)), STONE, 0, .025)
        for i in range(8):                                                  # joints and kerbs
            k.box((-8.1 + i * .76, y0 + .10, z - .030), (.365, .12, .045), STONE_ * 1.12, STONE, 0, .018, vary=.10)
        cr.row((-8.4, y0 - .02, z + .02), (-5.75, y0 - .02, z + .02), .162, full=.90)
        cr.row((-5.25, y0 - .02, z + .02), (-2.5, y0 - .02, z + .02), .162, full=.90)
        k.box((-5.5, y0 + .16, z + .05), (.17, .16, .05), STONE_ * .9, STONE, 0, .02)
    # houses on it
    house(st, k, cr, M, fr, -7.4, 8.9, 1.05, .9, -.05, 2.35, M['w_cream'], SLATE, rng, (0, 1))
    house(st, k, cr, M, fr, -5.05, 9.0, 1.0, .9, -.05, 1.75, M['w_red'], SLATE * .9, rng, (0, 1), top=False)
    house(st, k, cr, M, fr, -3.0, 9.3, .85, .9, -.05, 2.15, M['w_teal'], K(112, 70, 64), rng, (1,), bare=(0,))
    # the market, right: a boarded wharf, houses, stalls
    wall(st, 'Quay', M['stone'], (6.6, 9.2, (-.35 + WATER - .5) / 2), (3.7, 1.5, (-.35 - WATER + .5) / 2), faces='flt')
    house(st, k, cr, M, fr, 4.35, 9.35, .95, .9, -.35, 1.95, M['w_plank'], K(112, 70, 64), rng, (0, 1), top=False)
    house(st, k, cr, M, fr, 8.4, 9.3, 1.1, .9, -.35, 2.3, M['w_red'], SLATE, rng, (0, 1), top=False)
    k.at()
    for i, y0 in enumerate((6.55, 7.0, 7.45)):
        z = -1.05 + i * .24
        k.planks(3.1, 9.6, y0, y0 + .46, z, WD * .92, w=.13, along='y')
        k.box((6.35, y0 + .02, z - .10), (3.25, .03, .09), OLD, WOOD, 0)
        cr.row((3.2, y0 - .01, z + .01), (9.5, y0 - .01, z + .01), .164, full=.86)
    for x in np.linspace(3.2, 9.5, 8):
        k.tube((x, 6.62, WATER - .4), (x, 6.62, -1.0 + .32 * (int(x * 10) % 2)), .075, OLD, WOOD, 9)
    sign(st, k, M, 2, (6.35, 6.50, -1.28), 0, .85, OLD)
    sign(st, k, M, 5, (3.95, 6.50, -1.28), 0, .70, OLD)
    sign(st, k, M, 3, (-3.0, 8.28, .52), 0, .85, OLD)
    sign(st, k, M, 0, (-5.05, 8.0, 1.98), 0, 1.0, NAVY)
    sign(st, k, M, 1, (4.35, 8.35, 2.18), 0, 1.0, NAVY)
    sign(st, k, M, 6, (8.4, 8.3, 2.55), 0, .9, NAVY)
    st.group('quay', [k.part('Quay', 4)], 2048 if QUICK else 4096, voxel=.03)


def hull(k, o, a, L, W, H, col, trim, sheer=.30):
    """A boat's hull, its deck at height H amidships, bow to the right; lofted, planked."""
    k.at(o, a)
    n, m = 14, 6
    R, O, n0 = k.R, k.o, len(k.h.a)
    def P(i, j, s):
        t = i / n * 2 - 1
        q = j / m
        b = W * (1 - max(0, t) ** 2.4) * (1 - .25 * max(0, -t) ** 3)
        r = np.sin(np.pi / 2 * q) ** .7
        z = -.25 + (H + .25 + sheer * max(0, t) ** 2 + .10 * max(0, -t) ** 2) * q
        x = t * L + .22 * L * max(0, t) ** 3 * q
        return O + R @ A(x, s * b * (.35 + .65 * r), z)
    for s in (-1, 1):
        for i in range(n):
            for j in range(m):
                f = [P(i, j, s), P(i + 1, j, s), P(i + 1, j + 1, s), P(i, j + 1, s)]
                c = trim if j == m - 1 else (np.asarray(col) * (1 + .05 * (j % 2)) if j > 1 else RED * .8)
                k.h.face(f if s < 0 else f[::-1], c, 0, 'b')
        k.tag(n0, WOOD, 0)
        for i in range(n):
            k.beam(R.T @ (P(i, m, s) - O), R.T @ (P(i + 1, m, s) - O), .06, .05, CREAM, WOOD, vary=.02)
    n0 = len(k.h.a)
    k.h.face([P(0, j, -1) for j in range(m + 1)] + [P(0, j, 1) for j in range(m, -1, -1)], trim, 0, 'b')
    for i in range(n):
        d = A(0, 0, .12)
        k.h.face([P(i, m, -1) - d, P(i + 1, m, -1) - d, P(i + 1, m, 1) - d, P(i, m, 1) - d], WD, 0, 'b')
    k.tag(n0, WOOD, 0)
    return lambda t, s, up=0.0: P((t + 1) / 2 * n, m, s) + A(0, 0, up)


def boats(st, M, cr, stage):
    rng = np.random.default_rng(6)

    def trawler(i, o, a, col, L=1.55, W=.46, H=.62):
        k = Kit(20 + i)
        e = hull(k, o, a, L, W, H, col, NAVY if i % 2 else CREAM * .9)
        o_, R = A(*o), rotz(a)
        k.box((-.55 * L, 0, H + .27), (.42, .30, .34), CREAM, WOOD, 2, .03)   # the wheelhouse
        k.box((-.55 * L, 0, H + .64), (.50, .37, .03), col, WOOD, 0, .015)
        for x in (-.22, .0, .22):
            window(st, f'Boat{i}', M['win'], o_ + R @ A(-.55 * L + x, -.306, H + .38), a, .17, .20, int(rng.integers(12)))
        k.tube((-.05, 0, H - .1), (-.02, 0, H + 1.95), .040, WD, WOOD, 8, r2=.026)
        k.tube((-.03, 0, H + .55), (.75 * L, 0, H + 1.45), .026, WD, WOOD, 7)
        k.tube((-.55 * L - .2, .1, H + .6), (-.55 * L - .2, .1, H + .95), .06, RED, METAL, 10)
        k.box((.42 * L, 0, H + .04), (.24, .17, .10), WD * .8, WOOD, 0)
        k.box((.05, .1, H + .03), (.16, .14, .10), YEL, WOOD, 0)
        T = np.linspace(-.92, .82, 15)
        for t0, t1 in zip(T, T[1:]):                                        # everyone along the near rail, some behind, some on the roof
            cr.row(e(t0, -1, .03), e(t1, -1, .03), .165, full=.92)
        cr.row(o_ + R @ A(-.0 * L, .12, H + .12), o_ + R @ A(.70 * L, .12, H + .18), .175, full=.8)
        cr.row(o_ + R @ A(-.55 * L - .44, -.36, H + .675), o_ + R @ A(-.55 * L + .44, -.36, H + .675), .17, full=.95)
        for m in (.25, .6, -.1):
            q = e(m, -1, -.20) + R @ A(0, -.05, 0)
            k.at()
            k.ring(q, .045, .10, .06, K(46, 46, 54), METAL, 12, R=R @ np.array([[1, 0, 0], [0, 0, -1], [0, 1, 0.]]))
            k.at(o, a)
        top = o_ + R @ A(-.02, 0, H + 1.93)
        for t in (e(.97, 0, .1), e(-.97, 0, .1)):
            cord(st, f'Boat{i}', M['wire'], wire(top, t, .03, 8), .007)
        bunting(st, top, e(.97, 0, .15), M['wire'], [M[f'flag{j}'] for j in range(4)], .08, .16, .10, f'Boat{i}')
        bulbs(st, f'Boat{i}', [M['red'], M['lamp']], [top + A(0, 0, .04), o_ + R @ A(-.55 * L, -.36, H + .57)], .04)
        st.group(f'boat{i}', [k.part(f'Boat{i}', 5)], 1024, voxel=.025)
    trawler(0, (4.55, 5.35, WATER), .10, TEAL)
    trawler(1, (-1.0, 7.25, WATER), -.06, RED * .95, 1.35, .42, .56)
    trawler(2, (8.4, 5.2, WATER), -.12, YEL * .95, 1.4, .44, .58)
    for i, (x, y, a, c) in enumerate(((-3.6, 4.35, .15, CREAM), (2.35, 5.9, -.35, RED), (-7.4, 4.3, -.1, TEAL), (1.6, 4.3, .5, YEL))):      # rowing boats
        k = Kit(30 + i)
        hull(k, (x, y, WATER - .02), a, .55, .21, .20, c, CREAM * .9, .14)
        k.at((x, y, WATER - .02), a)
        for q in (-.2, .15):
            k.box((q, 0, .13), (.055, .19, .014), WD, WOOD, 1)
        k.tube((-.1, -.30, .22), (.35, .22, .20), .012, WD, WOOD, 5)
        st.group(f'row{i}', [k.part('Rowboats', 5)], 512, voxel=.02)
        R = rotz(a)
        if i != 3:
            cr.seat(A(x, y, WATER + .16) + R @ A(-.18, -.10, 0))
            cr.seat(A(x, y, WATER + .16) + R @ A(.14, -.10, 0))


def mole(st, M, cr, stage):
    """The breakwater across the harbour's mouth, the lighthouse on its rock, the crane, buoys and gear."""
    k = Kit(12)
    for j in range(4):
        y0, z = 10.0 + j * .42, -1.50 + j * .26
        k.box((.6, y0 + .22, (z + WATER - .4) / 2), (2.75, .22, (z - WATER + .4) / 2), STONE_ * .92, STONE, 0, .03)
        for i in range(7):
            k.box((-1.75 + i * .78, y0 + .10, z - .03), (.375, .13, .05), STONE_ * 1.05, STONE, 0, .02, vary=.10)
        cr.row((-2.1, y0 - .02, z + .025), (3.3, y0 - .02, z + .025), .166, full=.84)
    F = Field((-2.4, -1.7, -.6), (2.4, 1.7, 1.7), .050 if QUICK else .034, far=.15)
    F.add(rough(ell((0, .1, -.4), (2.1, 1.35, 1.55)), .20, 1.5, 4, 4, ridge=True))
    F.add(rough(ell((-1.2, -.5, -.4), (.9, .8, .8)), .14, 2.0, 5, 4, ridge=True), .1)
    F.keep(lambda p: (p[:, 2] - 1.12 + .06 * np.sin(p[:, 0] * 3)).astype(np.float32))
    F.keep(lambda p: (-.55 - p[:, 2]).astype(np.float32))
    def rc(p, n):
        c = K(104, 108, 112) * (.58 + .80 * fbm(p * [3, 3, 7], 7, 4))[:, None]
        c = mix(c, K(108, 130, 76) * (.6 + .7 * fbm(p * 9, 8, 3))[:, None], smooth(.62, .85, n[:, 2]) * smooth(.2, .6, p[:, 2]))
        return mix(c, c * .45, smooth(.15, -.1, p[:, 2]))
    sculpt(st, 'rock', [('LightRock', F, 14000, rc, dict(e=.04, seed=5, bump=.005))], 2048, .06)
    o = A(-1.55, 12.9, WATER + .35)
    b = lift(st, 'LightRock')
    stand(st, 'LightRock', b, o)
    stand(st, 'LightRock', b, (-9.2, 11.4, WATER + .1), 2.4, 1.25)
    z0, n = o[2] + 1.0, 18
    q = o + A(.1, 0, 0)
    for i in range(6):                                                      # the lighthouse, in red and white
        r0, r1 = .62 - .055 * i, .62 - .055 * (i + 1)
        z = z0 + i * .56
        k.slab([(q[0] + r0 * np.cos(t), q[1] + r0 * np.sin(t)) for t in np.arange(n) * 2 * np.pi / n], z, z + .56, CREAM if i % 2 else RED, STONE, .006, top=r1 / r0, vary=.01)
    zt = z0 + 3.36
    k.slab([(q[0] + .46 * np.cos(t), q[1] + .46 * np.sin(t)) for t in np.arange(n) * 2 * np.pi / n], zt, zt + .08, NAVY, METAL, .01)
    for t in np.arange(n) * 2 * np.pi / n:
        k.tube((q[0] + .43 * np.cos(t), q[1] + .43 * np.sin(t), zt + .08), (q[0] + .43 * np.cos(t), q[1] + .43 * np.sin(t), zt + .30), .012, CREAM, METAL, 5)
    k.ring(A(q[0], q[1], zt + .30), .42, .45, .02, CREAM, METAL, n)
    for t in np.arange(8) * np.pi / 4:
        k.tube((q[0] + .24 * np.cos(t), q[1] + .24 * np.sin(t), zt + .08), (q[0] + .24 * np.cos(t), q[1] + .24 * np.sin(t), zt + .62), .018, NAVY, METAL, 5)
    k.slab([(q[0] + .33 * np.cos(t), q[1] + .33 * np.sin(t)) for t in np.arange(n) * 2 * np.pi / n], zt + .62, zt + .95, RED, METAL, .01, top=.08)
    bulbs(st, 'LightHouse', [M['beam']], [(q[0], q[1], zt + .34)], .17, 1.3)
    for i, z in enumerate((.5, 1.6, 2.6)):
        card(st, 'LightHouse', M['lamp'], (q[0], q[1] - .60 + .10 * z, z0 + z), 0, .13, .22)
    # the crane on the right-hand quay: post and house stay, its arm swings (movers)
    c = A(2.75, 7.9, WATER)
    k.at(c)
    for x in (-.32, .32):
        for y in (-.32, .32):
            k.beam((x, y, -.4), (x * .55, y * .55, 2.45), .09, .09, SLATE, METAL)
        k.beam((x, -.32, .4), (-x * .8, -.27, 1.5), .05, .05, SLATE, METAL)
        k.beam((x * .8, -.27, 1.5), (-x * .6, -.2, 2.4), .05, .05, SLATE, METAL)
    k.box((0, 0, 2.48), (.30, .30, .05), SLATE, METAL, 0)
    k.at()
    # crates, barrels, pots
    rng = np.random.default_rng(8)
    for x, y, z in ((-2.35, 7.2, -.05), (-8.6, 7.3, -.05), (3.4, 8.05, -.35), (5.6, 8.1, -.35), (9.3, 8.0, -.35), (6.9, 8.0, -.35)):
        for i in range(4):
            s = rng.uniform(.12, .18)
            p = A(x + rng.uniform(-.3, .3), y + rng.uniform(-.1, .3), z + s + (.3 if i == 3 else 0))
            if rng.random() < .6:
                k.box(p, (s, s, s), [WD, YEL, TEAL][int(rng.integers(3))], WOOD, 0, .012)
                for m in (-.7, .7):
                    k.box(p + A(0, -s - .006, m * s), (s, .010, .03), WD * .8, WOOD, 0)
            else:
                k.tube(p - A(0, 0, s), p + A(0, 0, s * 1.1), s * .8, WD * .9, WOOD, 12)
                k.ring(p, s * .78, s * .84, .04, SLATE, METAL, 12)
    st.group('mole', [k.part('Mole', 4)], 2048 if QUICK else 4096, voxel=.03)
    J = Kit(14)
    j = c + A(0, 0, 2.55)
    J.at(j)
    J.box((0, .05, .20), (.26, .30, .20), YEL, METAL, 0, .03)
    card(st, 'Crane', M['win'][0], j + A(0, -.262, .22), 0, .34, .22, (0, .25), (.75, 1))
    t = A(-1.75, -.35, 1.25)
    for y in (-.10, .10):
        J.beam((-.1, y, .30), t + A(0, y * .5, 0), .05, .06, YEL, METAL)
    for i in range(1, 8):
        p = A(-.1, 0, .30) + (t - A(-.1, 0, .30)) * i / 8
        J.box(p, (.02, .10 - .006 * i, .02), YEL, METAL, 1)
    for y in (-.12, .12):
        J.beam((.05, y, .38), (.18, y * .8, 1.18), .045, .045, YEL, METAL)
    J.box((.18, 0, 1.17), (.03, .13, .03), YEL, METAL, 1)
    J.box((.42, .05, .22), (.18, .24, .16), SLATE, METAL, 0, .02)
    st.group('jib', [J.part('Crane', 5)], 512, voxel=.025)
    tip = j + t
    for y in (-.1, .1):
        cord(st, 'Crane', M['wire'], [j + A(.18, y, 1.16), j + (A(.18, y, 1.16) + t) / 2, tip], .010)
    cord(st, 'Crane', M['wire'], [j + A(.18, 0, 1.16), j + A(.34, .05, .75), j + A(.50, .10, .36)], .012)
    cord(st, 'Crane', M['wire'], [tip, tip - A(0, 0, .5), tip - A(0, 0, 1.0)], .010)
    ctr, V, U, Fc = tip - A(0, 0, 1.28), [], [], []                          # a net full of catch
    for a in range(7):
        for b in range(10):
            f, g = np.pi * a / 6, 2 * np.pi * b / 9
            r = .27 * np.sin(f) ** .8
            V.append(ctr + A(r * np.cos(g), r * np.sin(g), .30 * np.cos(f) * (1.0 if f < 1.57 else .8)))
            U.append((b / 3, a / 3))
    for a in range(6):
        for b in range(9):
            i = a * 10 + b
            Fc += [(i, i + 10, i + 11), (i, i + 11, i + 1)]
    st.add('Crane', M['net'], V, [norm(A(*v) - ctr) for v in V], U, Fc)
    N = Kit(15)
    for _ in range(16):
        d = rng.normal(size=3)
        p = ctr + norm(d) * .14 * rng.random() - A(0, 0, .05)
        N.box(p, (.11, .035, .045), [K(120, 160, 176), K(176, 190, 196), K(214, 130, 104)][int(rng.integers(3))], METAL, 0, .02, R=rotz(rng.uniform(0, 3)))
    st.group('catch', [N.part('Crane', 5)], 512, voxel=.02)
    print('crane turns about', j, flush=True)
    # lamp posts and strings of lights along both quays
    p = Kit(16)
    posts = [(-8.5, 5.1, -1.5, .25), (-5.5, 5.05, -1.6, .15), (-2.45, 5.15, -1.55, .2), (3.15, 6.5, -1.0, .35), (6.3, 6.5, -1.0, .35), (9.5, 6.5, -1.0, .4)]
    for x, y, z, t in posts:
        p.tube((x, y, z), (x, y, t), .032, NAVY, METAL, 8)
        p.box((x, y, t + .03), (.09, .09, .02), NAVY, METAL, 0)
        bulbs(st, 'Lamps', [M['lamp']], [(x, y, t - .06)], .065, 1.1)
    st.group('posts', [p.part('Mole', 6)], 512, voxel=.03)
    for a, b in ((0, 1), (1, 2), (3, 4), (4, 5)):
        festoon(st, A(*posts[a][:2], posts[a][3]), A(*posts[b][:2], posts[b][3]), M['wire'], [M['lamp']], .32, .21, .030)
    bunting(st, A(*posts[2][:2], posts[2][3]), A(*posts[3][:2], posts[3][3]), M['wire'], [M[f'flag{i}'] for i in range(4)], .42, .20, .14)
    for i, (x, y, col, m) in enumerate(((-1.9, 3.6, RED, 'red'), (2.6, 3.2, TEAL, 'green'), (.4, 5.2, YEL, 'lamp'))):   # buoys, bobbing (movers)
        B = Kit(40 + i)
        B.at((x, y, WATER))
        B.tube((0, 0, -.12), (0, 0, .12), .19, col, METAL, 14)
        B.tube((0, 0, .12), (0, 0, .52), .13, col, METAL, 10, r2=.045)
        B.tube((0, 0, .26), (0, 0, .34), .118, CREAM, METAL, 10, r2=.10)
        bulbs(st, f'Buoy{i}', [M[m]], [(x, y, WATER + .58)], .055, 1.1)
        st.group(f'buoy{i}', [B.part(f'Buoy{i}', 5)], 512, voxel=.02)


def sea(st, M, cr, stage):
    n = 34
    X, Y = np.linspace(-14, 14, n + 1), np.linspace(-6, 16, n + 1)
    a, b = np.meshgrid(X, Y)
    i = (np.arange(n)[:, None] * (n + 1) + np.arange(n)).ravel()
    st.add('Sea', M['water'], np.stack([a.ravel(), b.ravel(), 0 * a.ravel() + WATER], 1), np.tile((0, 0, 1), (a.size, 1)), np.stack([a.ravel() / 4.2, b.ravel() / 4.2], 1), np.concatenate([np.stack([i, i + 1, i + n + 2], 1), np.stack([i, i + n + 2, i + n + 1], 1)]))
    rng = np.random.default_rng(5)
    at = [(x + rng.uniform(-.1, .1), y + rng.uniform(-.06, .06), WATER) for x0, x1, y in ((-8.4, -2.4, 5.12), (3.1, 9.6, 6.58), (-2.1, 3.3, 9.96)) for x in np.arange(x0, x1, .17)]
    at += [(m * x * 1.06 + .12 * np.cos(t), y + .12 * np.sin(t), WATER) for m in (-1, 1) for x in (.20, .60) for y in (YF + .10, YB - .10) for t in np.arange(8) * np.pi / 4]
    puffs(st, 'Foam', M['foam'], at, .062, rng, .22)


PARTS = [deck, platforms, quay, boats, mole, sea]
