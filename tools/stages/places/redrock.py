"""Redrock Overdrive: race day in the canyons. The deck's a mesa with a trackside rig bolted on; the crowd's on the rock ledges,
in the backs of trucks and on a shaded scaffold stand, the buggies going round below."""
from kit import *  # noqa: F401,F403

ROCK, SAND, STEEL, ORANGE = K(196, 92, 60), K(222, 152, 98), K(92, 92, 108), K(238, 122, 40)
WD, CANVAS, CREAM, TEAL, RUST = K(170, 116, 74), K(232, 206, 162), K(240, 226, 196), K(44, 128, 138), K(150, 70, 44)
FLOOR = -2.25


def materials(st, pic):
    M = {k: st.material('glow_' + k, c) for k, c in dict(lamp=(1.0, .80, .44), orange=(1.0, .52, .14), red=(1.0, .22, .14), white=(1.0, .95, .84)).items()}
    M['signs'] = st.material('signs', maps=[pic('signs.jpg')])
    M['wire'] = st.material('wire', K(70, 52, 50))
    for i, c in enumerate((K(226, 74, 48), K(248, 186, 66), K(44, 140, 150), K(246, 236, 212))):
        M[f'flag{i}'] = st.material(f'flag{i}', c)
    M['blade'] = st.material('sway_blade', maps=[leaf_sheet('blade', [K(104, 104, 58), K(150, 138, 68), K(190, 168, 84), K(222, 196, 110)])], cut=True)
    def chk(u, v):
        return np.where(((np.floor(u * 8) + np.floor(v * 8)) % 2 > 0)[:, None], K(246, 240, 226), K(34, 30, 38))
    M['check'] = st.material('check', maps=[tile_picture(chk, 128, 128)])
    return M


def strata(p, n, seed=0, base=ROCK):
    """Red rock in bands, sand lying on whatever is flat."""
    z = p[:, 2] + .16 * (fbm(p * [1.1, 1.1, .5], 31 + seed, 3) - .5)
    b = noise(np.stack([0 * z, 0 * z, z * 5.5], 1), 32)
    b2 = noise(np.stack([0 * z, 0 * z, z * 17], 1), 33)
    c = mix(np.broadcast_to(base * .74, p.shape), base * [1.18, 1.22, 1.20], smooth(.30, .70, b))
    c = mix(c, K(238, 176, 122), smooth(.62, .70, b2) * .55)
    c = mix(c, K(118, 48, 46), smooth(.36, .28, b2) * .55)
    c = c * (.80 + .42 * fbm(p * [6, 6, 11], 34, 3))[:, None]
    return mix(c, SAND * (.80 + .34 * fbm(p * 9, 35, 3))[:, None], smooth(.72, .93, n[:, 2]))


def flame(q, s):
    """The rig's painted mark: a racing wheel with three streaks of speed behind it."""
    p = q / s - [.45, 0]
    r, a = np.hypot(p[:, 0], p[:, 1]), np.arctan2(p[:, 1], p[:, 0])
    w = np.minimum(np.abs(r - .80) - .17, r - .20)
    sp = np.maximum(np.abs(np.mod(a / (2 * np.pi) * 5 + .5, 1) - .5) * 2 * np.pi / 5 * r - .075, r - .8)
    d = np.minimum(w, sp)
    for y, x0, x1 in ((.52, -2.0, -.92), (0, -2.5, -1.15), (-.52, -2.0, -.92)):
        d = np.minimum(d, np.maximum(np.abs(p[:, 1] - y) - .13 * np.clip((p[:, 0] - x0) / .7, 0, 1), np.maximum(x0 - p[:, 0], p[:, 0] - x1)))
    return d * s


def deck(st, M, cr, stage):
    F = Field((-.94, -.50, -3.1), (.94, .86, .03), .0072 if QUICK else .0054)
    F.add(prism(octagon(X0 - .001, YF + .001, YB - .001, .13), -.080, 0, .008))
    for a, b in zip(octagon(X0 - .02, YF + .02, YB - .02, .13), (lambda o: o[1:] + o[:1])(octagon(X0 - .02, YF + .02, YB - .02, .13))):
        F.add(rod((*a, -.045), (*b, -.045), .034), .003)                    # a fat steel tube round it
    for x in (-.40, 0, .40):
        F.cut(prism([(x - .0035, -.5), (x + .0035, -.5), (x + .0035, .5), (x - .0035, .5)], -.007, .05, .002), .002)
    F.cut(prism([(-.9, .018), (.9, .018), (.9, .025), (-.9, .025)], -.007, .05, .002), .002)
    F.cut(Shape(lambda p: smax(np.abs(rim_d(p, m=.060)) - .0035, np.abs(p[:, 2]) - .006, .002).astype(np.float32), A(-.9, -.5, -.01), A(.9, .5, .01)), .002)
    for x in np.linspace(-.70, .70, 15):                                    # bolts along the edges
        for y in (YF + .038, YB - .038):
            F.add(disc((x, y, .001), .0085, .003, .002), .001)
    for x in (-.66, -.33, .33, .66):                                        # the rig's girders and struts down into the rock
        F.add(bar_((x, YF + .06, -.115), (x, YB - .06, -.115), .024), .004)
        F.add(rod((x, YF + .07, -.13), (x * .72, -.04, -.52), .026), .010)
        F.add(rod((x, YB - .07, -.13), (x * .72, .24, -.52), .026), .010)
    F.add(bar_((-.72, YF + .075, -.120), (.72, YF + .075, -.120), .028), .004)
    F.add(bar_((-.72, YB - .075, -.120), (.72, YB - .075, -.120), .028), .004)

    def mesa(p):                                                            # the mesa: ledges stepping out as it goes down
        x, y, z = p[:, 0], p[:, 1] - .10 - .22 * smooth(-.3, -1.6, p[:, 2]), p[:, 2]
        q = np.floor((-z) * 3.6 + .5 * noise(p * [2.2, 2.2, .1], 4)) / 3.6
        w = .50 + .055 * np.sin(q * 9) + .10 * smooth(-1.5, -3.0, z) - .06 * smooth(-.35, -1.1, z) + .10 * (noise(np.stack([q * 5, 0 * q, 0 * q], 1), 6) - .5)
        r = np.hypot(x / 1.18, y * 1.5)
        n = fbm(p * [4.4, 4.4, 1.6], 7, 4) - .5
        cr_ = .35 - np.abs(fbm(p * [3.2, 3.2, .7], 8, 2) - .5) * 3
        return np.maximum((r - w) * .75 + n * .13 + cr_ * .045, z + .27).astype(np.float32)
    F.add(Shape(mesa, A(-.9, -.46, -3.1), A(.9, .84, -.24)), .012)

    def col(p, n):
        x, y, z = p.T
        g, w = fbm(p * 60, 5, 2), fbm(p * 4, 6, 4)
        top = z > -.012
        c = K(150, 148, 160) * (.78 + .36 * (w - .5) + .22 * (g - .5) + .10)[:, None]
        tr = np.abs(np.mod((x + y) * 34, 1) - .5) + np.abs(np.mod((x - y) * 34, 1) - .5)
        c = c * (1 + .12 * smooth(.32, .22, np.abs(tr - .5)) * top)[:, None]                      # tread plate
        dust = smooth(.46, .64, fbm(p * 3.4 + 5, 9, 4))
        wear = smooth(.40, .52, fbm(p * 12, 8, 3) + .10)
        c = mix(c, K(44, 44, 56), smooth(.254, .250, np.hypot(x, y - .02)) * top * .9)
        c = mix(c, ORANGE, smooth(.012, .009, np.abs(np.hypot(x, y - .02) - .256)) * top * wear)
        c = mix(c, K(250, 196, 80), smooth(.002, -.002, flame(np.stack([x + .02, y - .02], 1), .125)) * top * wear)
        d = rim_d(p, m=.060)
        ch = np.mod(np.floor(x / .045) + np.floor((y + .5) / .030), 2) > .5
        c = mix(c, np.where(ch[:, None], CREAM, K(40, 38, 48)), (d > .004) * top * (np.abs(x) < .62) * wear * .95)
        c = mix(c, ORANGE * (.85 + .3 * w)[:, None], (d > .004) * top * (np.abs(x) >= .62) * wear)
        c = mix(c, SAND, dust * top * .55)
        side = (z <= -.012) & (z > -.082)
        st_ = np.mod((x + y * .8) * 5.2, 1) < .5
        c = mix(c, np.where(st_[:, None], ORANGE, CREAM) * (.80 + .36 * w)[:, None], side * smooth(.36, .50, fbm(p * 13, 10, 3) + .12))
        rig = (z <= -.082) & (z > -.56) & (mesa(p) > .006)
        c = mix(c, STEEL * (.8 + .4 * w)[:, None], rig * 1.0)
        c = mix(c, RUST * (.8 + .4 * g)[:, None], (rig | side) * smooth(.60, .72, fbm(p * 9, 11, 3)) * .8)
        return mix(c, strata(p, n), (mesa(p) <= .006) * (z < -.2) * 1.0)
    sculpt(st, 'deck', [('MainDeck', F, 60000, col, dict(e=.009, seed=2, grain=1.8, crease=.62, bump=.0012, wet=.75))], 4096, .017)
    for m in (-1, 1):
        for x in (.30, .60):
            bulbs(st, 'MainDeck', [M['orange']], [(m * x, YF - .012, -.045)], .015, .8)
    rng = np.random.default_rng(4)
    at = np.array([(rng.uniform(-.55, .55), -.22 + .1 * rng.random(), z) for z in (-.90, -1.5, -2.1) for _ in range(4)])
    tufts(st, 'MainDeck', M['blade'], 4, at, rng, 9, .12, .10, .7)


def bar_(a, b, r):
    """A square girder."""
    a, b = A(*a), A(*b)
    z = norm(b - a)
    x = norm(np.cross(A(0, 0, 1), z))
    y, l, m = np.cross(z, x), np.linalg.norm(b - a) / 2, (a + b) / 2
    def fn(p):
        q = p - m
        u, v, w = np.abs(q @ x) - r, np.abs(q @ y) - r, np.abs(q @ z) - l
        web = np.minimum(np.maximum(np.abs(q @ x) - r * .28, v), np.maximum(u, np.abs(np.abs(q @ y) - r * .78) - r * .22))      # an I section
        return np.maximum(web, w).astype(np.float32)
    e = np.abs(x) * r + np.abs(y) * r + np.abs(z) * l
    return Shape(fn, m - e, m + e)


def platforms(st, M, cr, stage):
    w = .158
    F = Field((-w - .05, -.17, -.11), (w + .05, .19, .02), .0034 if QUICK else .0024)
    F.add(prism(octagon(w, -.125, .145, .045), -.026, 0, .003))
    o = octagon(w - .006, -.119, .139, .045)
    for a, b in zip(o, o[1:] + o[:1]):
        F.add(rod((*a, -.017), (*b, -.017), .0155), .002)
    F.cut(Shape(lambda p: smax(np.abs(poly2(octagon(w - .030, -.095, .115, .034))(p[:, :2])) - .002, np.abs(p[:, 2]) - .004, .001).astype(np.float32), A(-.2, -.2, -.01), A(.2, .2, .01)), .001)
    for x in (-.09, .09):
        F.add(bar_((x, -.11, -.044), (x, .13, -.044), .014), .002)
    F.add(bar_((-.14, .01, -.062), (.14, .01, -.062), .012), .002)

    def col(p, n):
        x, y, z = p.T
        g, wv = fbm(p * 90, 5, 2), fbm(p * 9, 6, 4)
        top = z > -.006
        c = K(150, 148, 160) * (.80 + .4 * (wv - .5) + .24 * (g - .5) + .06)[:, None]
        wear = smooth(.38, .5, fbm(p * 26, 8, 3) + .1)
        c = mix(c, K(250, 196, 80), smooth(.001, -.001, flame(np.stack([x + .012, y - .01], 1), .052)) * top * wear)
        rim = (poly2(octagon(w - .030, -.095, .115, .034))(p[:, :2]) > 0) & (z > -.035)
        st_ = np.mod((x + y * .8) * 9, 1) < .5
        c = mix(c, np.where(st_[:, None], ORANGE, CREAM) * (.80 + .36 * wv)[:, None], rim * smooth(.34, .46, fbm(p * 24, 10, 3) + .12))
        c = mix(c, STEEL * (.8 + .4 * wv)[:, None], (z < -.030) * ~rim)
        return mix(c, RUST, smooth(.64, .74, fbm(p * 20, 11, 3)) * .6)
    sculpt(st, 'platform', [('P', F, 11000, col, dict(e=.004, seed=5, grain=3, bump=.0008, wet=.7))], 2048, .008)
    bulbs(st, 'P', [M['orange']], [(x, -.134, -.017) for x in (-.09, 0, .09)], .008, .8)
    three(st, 'P', three_at(stage['platforms'], .158))


LROWS = [(5.75 + .46 * i, -1.60 + .34 * i) for i in range(7)]
CROWS = [(8.9 + .46 * i, -1.35 + .30 * i) for i in range(5)]


def hill(x, y):
    """The canyon: a floor for the track, ledged walls left and far right, a low shelf behind."""
    r, a = np.hypot(x, y), np.degrees(np.arctan2(x, y))
    q = np.stack([x, y, 0 * x], 1)
    n = fbm(q * .5, 4, 3) - .5
    nat = FLOOR + .10 * n + 1.0 * smooth(7.2, 8.0, y + .8 * n + .02 * x * x) + .9 * smooth(9.6, 10.3, y + n)
    far = np.abs(x) - .10 * y + 1.2 * n                                     # the side walls, ledge on ledge
    for d, h in ((6.0, 1.1), (6.7, .9), (7.5, 1.3), (8.4, 1.2)):
        nat = nat + h * smooth(d, d + .16, far) * smooth(4.4, 5.4, y)
    h = steps(x, y, nat, LROWS, -46, -19, 9, slope=.9)
    return steps(x, y, h, CROWS, -10, 11, 12, slope=.5)


def canyon(st, M, cr, stage):
    v = .064 if QUICK else .042
    F = land((-10.5, 4.0, -2.45), (10.5, 12.2, 3.2), v, hill, .085, 1.5, 3, ridge=True)
    sculpt(st, 'canyon', [('Canyon', F, 95000, lambda p, n: strata(p, n) * (.74 + .26 * smooth(-2.2, -1.0, p[:, 2]))[:, None], dict(e=.05, seed=3, crease=.6, bump=.006))], 4096, .10)
    for rows, a0, a1 in ((LROWS, -45.5, -19.5), (CROWS, -9.5, 10.5)):       # people straight on the ledges, some on planks
        for i, (r, z) in enumerate(rows):
            t = np.radians(np.linspace(a0, a1, 9))
            for p0, p1 in zip(t, t[1:]):
                cr.row(pol(r - .02, p0, z + .015), pol(r - .02, p1, z + .015), .165, full=.86)
    k = Kit(3)
    for i, (r, z) in enumerate(LROWS):                                      # blankets and planks laid along the ledges
        for a in np.arange(-44, -20, 3.4):
            if k.rng.random() < .6:
                k.at(pol(r + .10, np.radians(a), z + .012), np.radians(a))
                k.box((0, 0, 0), (.22, .11, .012), [K(214, 74, 52), TEAL, K(240, 178, 70), CREAM][int(k.rng.integers(4))], CLOTH, 0)
    k.at()
    # an arch of rock over the shelf behind, tall buttes either side
    G = Field((-3.6, -1.1, -.2), (3.6, 1.1, 4.3), .058 if QUICK else .038, far=.2)
    G.add(rough(chain([(-2.7, 0, -.4), (-2.55, 0, 1.3), (-1.9, .05, 2.55), (-.5, 0, 3.15), (.9, 0, 3.05), (2.1, 0, 2.2), (2.7, 0, .9), (2.9, 0, -.4)], [.80, .52, .46, .40, .38, .42, .55, .85]), .09, 1.6, 5, 3, ridge=True), .1)
    B = Field((-1.6, -1.4, -.2), (1.6, 1.4, 5.0), .055 if QUICK else .038, far=.2)

    def butte(p):
        z = p[:, 2]
        q = np.floor(z * 1.5 + .4 * noise(p * [1.2, 1.2, .1], 3)) / 1.5
        w = 1.02 - .16 * q + .12 * np.sin(q * 5) - .5 * smooth(4.3, 4.7, z)
        return ((np.hypot(p[:, 0], p[:, 1]) - w) * .8 + (fbm(p * [2.2, 2.2, .8], 5, 4) - .5) * .34).astype(np.float32)
    B.add(Shape(butte, A(-1.6, -1.4, -.2), A(1.6, 1.4, 4.7)))
    sculpt(st, 'rocks', [('Arch', G, 16000, lambda p, n: strata(p, n, 2), dict(e=.04, seed=5, bump=.005)), ('Butte', B, 14000, lambda p, n: strata(p, n, 4), dict(e=.04, seed=6, bump=.005))], 2048, .08)
    b = lift(st, 'Arch')
    stand(st, 'Arch', b, (.3, 12.4, -.6), .0, 1.15)
    b = lift(st, 'Butte')
    for x, y, z, a, s in ((-6.3, 12.6, .2, .4, 1.05), (6.6, 13.2, -.2, 2.0, 1.2), (-9.4, 11.4, 1.0, 3.0, 1.1), (9.8, 11.6, .6, 1.2, 1.15)):
        stand(st, 'Buttes', b, (x, y, z), a, s)
    st.group('blankets', [k.part('Blankets', 3)], 1024, voxel=.03)
    # cactus, scrub
    C = Field((-.42, -.2, -.05), (.42, .2, 1.05), .012 if QUICK else .008, far=.05)
    rib = lambda s: Shape(lambda p: (s.fn(p) + .012 * np.cos(np.arctan2(p[:, 1], p[:, 0] - np.where(np.abs(p[:, 0]) < .13, 0, np.sign(p[:, 0]) * .25)) * 9)).astype(np.float32), s.lo - .02, s.hi + .02)
    C.add(rib(chain([(0, 0, -.05), (0, 0, .5), (0, 0, .93)], [.095, .105, .085])))
    C.add(rib(chain([(0, 0, .36), (.24, 0, .38), (.27, 0, .50), (.27, 0, .74)], [.06, .062, .062, .055])), .02)
    C.add(rib(chain([(0, 0, .24), (-.22, 0, .26), (-.25, 0, .38), (-.25, 0, .58)], [.055, .058, .058, .05])), .02)
    sculpt(st, 'cactus', [('Cactus', C, 3200, lambda p, n: K(84, 134, 76) * (.7 + .6 * fbm(p * 14, 3, 3))[:, None], dict(e=.02, seed=7, crease=.8, bump=.002))], 1024, .03)
    b = lift(st, 'Cactus')
    rng = np.random.default_rng(6)
    for x, y, s in ((-2.7, 6.1, .95), (1.9, 7.0, .8), (-7.3, 6.2, 1.3), (7.6, 5.7, 1.2), (-1.6, 10.6, .9), (3.6, 10.2, 1.1), (-3.0, 9.8, 1.0), (6.5, 9.2, 1.1), (2.75, 5.95, .6)):
        stand(st, 'Cacti', b, (x, y, at_ground(hill, x, y) - .05), rng.uniform(-.5, .5), s, flip=rng.random() < .5)
    pts = np.array([(x, y, at_ground(hill, x, y)) for x, y in zip(rng.uniform(-9.5, 9.5, 170), rng.uniform(5.3, 11.5, 170))])
    tufts(st, 'Scrub', M['blade'], 4, pts, rng, 12, .26, .11, .8)


def truck(k, cr, st, M, o, a, col, folk=True):
    """A pickup, tail to the track, its bed full of people."""
    o = A(*o)
    k.at(o, a)
    for x in (-.30, .30):
        for y in (-.30, .52):
            k.ring((x, y, .13), .055, .135, .11, K(40, 38, 44), METAL, 14, R=np.array([[0, 0, 1], [0, 1, 0], [-1, 0, 0.]]))
            k.tube((x - .05, y, .13), (x + .05, y, .13), .06, CREAM, METAL, 8)
    k.box((0, .12, .22), (.32, .72, .06), STEEL, METAL, 1)
    k.box((0, -.22, .28), (.30, .38, .02), WD, WOOD, 1)
    for x in (-1, 1):
        k.box((x * .31, -.22, .37), (.022, .38, .09), col, METAL, 1, .012)
        k.box((x * .30, .50, .33), (.045, .30, .10), col, METAL, 1, .03)
    k.box((0, -.60, .20), (.31, .022, .07), col, METAL, 0, .012)              # tailgate let down
    k.box((0, .30, .42), (.29, .16, .17), col, METAL, 0, .04)
    k.box((0, .30, .56), (.25, .15, .13), col * 1.05, METAL, 0, .05)
    k.box((0, .138, .56), (.20, .012, .085), K(60, 84, 100), METAL, 0)
    k.box((0, .66, .35), (.29, .18, .09), col, METAL, 0, .04)
    R = rotz(a)
    bulbs(st, 'TruckLamps', [M['red']], [o + R @ A(m * .26, -.63, .22) for m in (-1, 1)], .022)
    k.at()
    if folk:
        cr.row(o + R @ A(-.30, -.62, .30), o + R @ A(.30, -.62, .30), .165, full=1)
        cr.row(o + R @ A(-.28, -.30, .40), o + R @ A(.28, -.30, .40), .165, full=.9)
        cr.row(o + R @ A(-.24, .16, .72), o + R @ A(.24, .16, .72), .17, full=.8)


def stand_(k, cr, st, M, o, a, w, rows, z0, cloth):
    """Scaffold seats with a canvas over them."""
    o = A(*o)
    R = rotz(a)
    k.at(o, a)
    for i in range(rows):
        y, z = i * .40, z0 + i * .24
        k.box((0, y + .10, z), (w, .10, .022), WD, WOOD, 0)
        k.box((0, y + .31, z - .12), (w, .10, .016), STEEL * 1.1, METAL, 0)
        cr.row(o + R @ A(-w + .05, y + .0, z + .025), o + R @ A(w - .05, y + .0, z + .025), .160, full=.92)
    n = max(3, int(w / .5))
    D = rows * .40
    for x in np.linspace(-w, w, n):
        k.tube((x, -.05, -.1), (x, -.05, z0), .020, STEEL, METAL, 6)
        k.tube((x, D, -.1), (x, D, z0 + rows * .24 + 1.0), .024, STEEL, METAL, 6)
        k.tube((x, -.05, z0 - .02), (x, D, z0 + rows * .24 - .02), .020, STEEL, METAL, 6)
        k.tube((x, -.05, .0), (x, D * .9, z0 + rows * .2), .014, STEEL, METAL, 6)
        k.tube((x, D, z0 + rows * .24 + .95), (x, D * .25, z0 + rows * .24 + .72), .018, STEEL, METAL, 6)
    for x0, x1 in zip(np.linspace(-w, w, n), np.linspace(-w, w, n)[1:]):
        k.tube((x0, D, 0), (x1, D, z0 + rows * .2), .014, STEEL, METAL, 6)
        k.tube((x0, -.05, z0 * .1), (x1, -.05, z0), .013, STEEL, METAL, 6)
    m = 2 * n                                                               # the canvas, in stripes, sagging a little
    for i in range(m):
        x = -w + (i + .5) * 2 * w / m
        for j in range(3):
            y0, y1 = D * (.20 + .28 * j), D * (.20 + .28 * (j + 1))
            zz = lambda y: z0 + rows * .24 + .72 + .23 * (y - D * .25) / (D * .75) - .05 * np.sin(np.pi * (y / D - .2) / .84)
            k.beam((x, y0, zz(y0)), (x, y1, zz(y1)), 2 * w / m, .012, cloth if i % 2 else CREAM, CLOTH, .003, vary=.02)
        k.box((x, D * .20 - .004, zz(D * .2) - .05), (w / m, .006, .05), cloth if i % 2 else CREAM, CLOTH, 2, vary=.02)
    k.at()


def ground(st, M, cr, stage):
    def track(x, y):
        """How far from the middle of the road."""
        a = np.hypot(np.maximum(np.abs(x) - 5.5, 0), y - 3.55 - .35 * np.sin(x * .55))
        return a

    def paint(p):
        x, y = p.T
        q = np.stack([x, y, 0 * x], 1)
        w, f, g = fbm(q * .8, 3, 4), fbm(q * 5, 5, 3), fbm(q * 24, 6, 2)
        c = SAND * [.94, .84, .80] * (.62 + .46 * w + .30 * (f - .5) + .2 * (g - .5))[:, None]
        rp = np.sin((y * 9 + 2.4 * np.sin(x * 1.3) + 5 * w)) * .5 + .5
        c = c * (.94 + .10 * rp)[:, None]
        c = mix(c, K(176, 84, 58) * (.7 + .6 * f)[:, None], smooth(.56, .70, w) * .7)
        d = track(x, y)
        road = smooth(.86, .82, d)
        rc = K(92, 82, 90) * (.74 + .42 * f + .3 * (g - .5))[:, None]
        for o in (-.42, -.16, .20, .46):                                    # tyre marks
            rc = mix(rc, K(46, 40, 48), smooth(.07, .02, np.abs(y - 3.55 - .35 * np.sin(x * .55) - o - .12 * np.sin(x * .9 + o * 9))) * .6)
        rc = mix(rc, SAND * .8, smooth(.54, .70, fbm(q * 2.2 + 4, 8, 3)) * .6)
        fin = np.abs(x + 1.9) < .20
        ch = np.mod(np.floor(x / .1) + np.floor(y / .1), 2) > .5
        rc = mix(rc, np.where(ch[:, None], K(240, 232, 214), K(40, 36, 42)), fin * .85)
        c = mix(c, rc, road)
        kb = (d > .82) & (d < .97)
        c = mix(c, np.where((np.mod(x / .5 + (y > 3.55) * .5, 1) < .5)[:, None], K(214, 60, 44), K(240, 230, 210)) * (.75 + .4 * f)[:, None], kb * 1.0)
        sh = np.exp(-((x / 1.3) ** 2 + ((y - .3) / 1.0) ** 2))
        return c * (1 - .4 * sh)[:, None], .02 * (f - .5) + .01 * rp * (d > 1), np.where(road > .5, .75, .95)
    sheet(st, 'ground', 'Ground', paint, -11.5, 11.5, -4.5, 9, FLOOR, 4096, h=.6)


def buggy(k, st, M, node, col, num):
    """A racing buggy about its own middle, nose to the right."""
    for x in (-.24, .26):
        for y in (-.20, .20):
            k.ring((x, y, .13), .05, .13 if x < 0 else .11, .10, K(42, 40, 46), METAL, 14, R=np.array([[1, 0, 0], [0, 0, -1], [0, 1, 0.]]))
            k.tube((x, y - .05, .13), (x, y + .05, .13), .055, K(230, 190, 90), METAL, 8)
    k.box((0, 0, .17), (.36, .12, .05), col, METAL, 0, .03)
    k.box((.27, 0, .22), (.16, .10, .035), col * 1.05, METAL, 0, .03)
    k.box((-.24, 0, .27), (.12, .09, .06), STEEL, METAL, 0, .02)
    k.box((-.38, 0, .43), (.055, .19, .012), col, METAL, 1)
    for y in (-.10, .10):
        k.tube((-.30, y, .22), (-.38, y, .43), .010, STEEL, METAL, 5)
        k.tube((.14, y, .20), (.00, y, .44), .013, K(60, 58, 66), METAL, 6)
        k.tube((.00, y, .44), (-.18, y, .43), .013, K(60, 58, 66), METAL, 6)
        k.tube((-.18, y, .43), (-.30, y, .22), .013, K(60, 58, 66), METAL, 6)
    k.tube((-.05, 0, .22), (-.05, 0, .33), .055, K(60, 66, 90), METAL, 8)
    k.tube((-.05, 0, .33), (-.04, 0, .42), .052, CREAM, METAL, 9, r2=.04)
    k.box((-.02, -.125, .17), (.09, .006, .038), CREAM, METAL, 0)


def paddock(st, M, cr, stage):
    k = Kit(7)
    g = lambda x, y: at_ground(hill, x, y)
    # the scaffold stand, right; trucks beside and behind it
    stand_(k, cr, st, M, (4.35, 5.65, FLOOR), .56, 1.55, 6, .62, K(214, 74, 52))
    stand_(k, cr, st, M, (7.6, 4.7, FLOOR), .95, 1.0, 5, .62, TEAL)
    for x, y, a, c in ((1.75, 5.75, .22, TEAL), (2.75, 5.6, .40, K(226, 168, 60)), (-1.25, 6.15, -.18, K(206, 66, 48)), (-.25, 6.35, -.04, CREAM)):
        truck(k, cr, st, M, (x, y, max(FLOOR, g(x, y))), a, c)
    # the gantry over the track, its boards
    for x in (-2.95, -.85):
        for y in (2.45, 4.75):
            k.tube((x, y, FLOOR), (x, y, FLOOR + 1.62), .035, STEEL, METAL, 8)
    k.at()
    # a board on the rock face, over the ledges; one over the stand
    sign(st, k, M, 0, (-5.55, 7.70, 1.65), -.62, 1.9, STEEL, posts=.75, kind=METAL)
    sign(st, k, M, 1, (4.95, 6.95, 1.62), .56, 1.7, STEEL, posts=1.0, kind=METAL)
    sign(st, k, M, 5, (-1.9, 2.42, FLOOR + 1.42), 0, .95, STEEL, kind=METAL)
    sign(st, k, M, 2, (6.35, 7.7, -.35), .7, .9, STEEL, posts=.9, kind=METAL)
    sign(st, k, M, 4, (-6.95, 4.75, -1.45), -.95, .85, STEEL, posts=.7, kind=METAL)
    sign(st, k, M, 3, (.45, 8.35, -1.62), .05, 1.1, STEEL, kind=METAL)
    for y in (2.45, 4.75):
        k.box((-1.9, y, FLOOR + 1.62), (1.12, .05, .05), STEEL, METAL, 0)
        for i in range(8):
            k.tube((-2.9 + i * .26, y, FLOOR + 1.62), (-2.77 + i * .26, y, FLOOR + 1.85), .012, STEEL, METAL, 5)
            k.tube((-2.77 + i * .26, y, FLOOR + 1.85), (-2.64 + i * .26, y, FLOOR + 1.62), .012, STEEL, METAL, 5)
        k.tube((-2.95, y, FLOOR + 1.85), (-.85, y, FLOOR + 1.85), .018, STEEL, METAL, 6)
    bulbs(st, 'Gantry', [M['red'], M['orange'], M['lamp']], [(-2.6 + i * .28, 2.40, FLOOR + 1.68) for i in range(6)], .04)
    # tyres, barrels, a fuel tank, a water tower and its wind pump
    rng = np.random.default_rng(8)
    for x0, y, n in ((.4, 4.95, 7), (3.0, 4.85, 6), (-5.9, 4.6, 5)):
        for i in range(n):
            for j in range(1 + int(rng.integers(3))):
                k.ring((x0 + i * .24, y + .03 * rng.normal(), FLOOR + .05 + j * .085), .05, .115, .08, [K(48, 44, 50), K(206, 66, 48), CREAM][(i + j) % 3 if rng.random() < .5 else 0], METAL, 12)
    for x, y in ((-3.9, 4.75), (-4.1, 4.85), (6.2, 4.6), (6.45, 4.7)):
        k.tube((x, y, FLOOR), (x, y, FLOOR + .30), .095, [RUST, TEAL, ORANGE][int(rng.integers(3))], METAL, 12)
    o = A(2.95, 8.7, g(2.95, 8.7) - .05)
    for m in ((-.3, -.3), (.3, -.3), (.3, .3), (-.3, .3)):
        k.tube(o + A(*m, 0), o + A(m[0] * .25, m[1] * .25, 2.3), .03, WD, WOOD, 6)
    for z in (.6, 1.2, 1.8):
        s = 1 - z / 2.3 * .75
        for a, b in (((-.3, -.3), (.3, -.3)), ((.3, -.3), (.3, .3)), ((-.3, .3), (-.3, -.3))):
            k.tube(o + A(a[0] * s, a[1] * s, z), o + A(b[0] * s, b[1] * s, z), .018, WD, WOOD, 5)
    st.group('paddock', [k.part('Paddock', 4)], 2048 if QUICK else 4096, voxel=.03)
    W = Kit(9)
    c = o + A(0, -.34, 2.42)
    print('wind pump turns about', c, flush=True)
    W.tube(c, c + A(0, .3, 0), .05, STEEL, METAL, 8)
    for i in range(12):
        a = i * np.pi / 6
        d, e = A(np.cos(a), 0, np.sin(a)), A(-np.sin(a), 0, np.cos(a))
        W.beam(c + d * .16, c + d * .72, .17, .012, CREAM if i % 3 else K(214, 74, 52), METAL, .003, up=norm(e + A(0, .5, 0)))
    st.group('pump', [W.part('WindPump', 4)], 512, voxel=.03)
    for i, col in enumerate((K(226, 66, 46), TEAL, K(246, 186, 60))):       # the buggies: off to the left, they drive across (movers)
        B = Kit(20 + i)
        B.at((-13, 3.25 + .32 * i, FLOOR + .01))
        buggy(B, st, M, '', col, i)
        st.group(f'buggy{i}', [B.part(f'Buggy{i}', 4)], 512, voxel=.02)
    # a balloon up in the evening air
    bal = Kit(31)
    c = A(6.2, 11.8, 3.0)
    bal.at(c)
    n, N0 = 16, len(bal.h.a)
    pr = [(.10, -.92), (.42, -.55), (.72, -.10), (.80, .30), (.66, .66), (.36, .90), (.02, 1.0)]
    for (r0, z0), (r1, z1) in zip(pr, pr[1:]):
        for i in range(n):
            t0, t1 = 2 * np.pi * i / n, 2 * np.pi * (i + 1) / n
            w = [c + A(r * np.cos(t), r * np.sin(t), z) for r, t, z in ((r0, t0, z0), (r0, t1, z0), (r1, t1, z1), (r1, t0, z1))]
            bal.h.face(w, [K(226, 74, 48), CREAM, K(246, 176, 60), CREAM][i % 4], 0, 'b')
    bal.tag(N0, CLOTH, 2)
    bal.box((0, 0, -1.34), (.12, .12, .09), WD, WOOD, 0)
    for x in (-.1, .1):
        for y in (-.1, .1):
            bal.tube((x, y, -1.26), (x * 1.2, y * 1.2, -.90), .006, STEEL, METAL, 4)
    st.group('balloon', [bal.part('Balloon', 4)], 1024, voxel=.03)
    p = Kit(12)
    for x, y, z in ((-7.3, 5.3, .9), (-2.6, 6.0, -.35), (2.35, 6.2, -.35), (3.05, 6.7, .55), (6.6, 5.2, .6)):
        p.tube((x, y, FLOOR), (x, y, z + .05), .028, WD, WOOD, 7)
    st.group('poles', [p.part('Paddock', 5)], 512, voxel=.03)
    F4 = [M[f'flag{i}'] for i in range(4)]
    bunting(st, (-7.3, 5.3, .9), (-2.6, 6.0, -.35), M['wire'], F4, .35, .20, .15)
    bunting(st, (-2.6, 6.0, -.35), (2.35, 6.2, -.35), M['wire'], F4, .30, .20, .13)
    festoon(st, (3.05, 6.7, .55), (6.6, 5.2, .6), M['wire'], [M['lamp']], .35, .20, .030)
    festoon(st, (-7.3, 5.3, .8), (-4.2, 8.6, 1.9), M['wire'], [M['lamp']], .5, .20, .030)
    for x, y, z in ((-2.95, 2.45, -.88), (-.85, 2.45, -.88), (2.35, 6.2, -.33), (3.05, 6.7, .58), (-2.6, 6.0, -.33)):     # chequered flags
        P = np.array([(x + .42 * u, y - .035 * np.sin(u * 6), z + .02 + .26 * v - .04 * u) for v in (0, 1) for u in np.linspace(0, 1, 6)])
        fa = [(i, i + 1, i + 7, i + 6) for i in range(5)]
        st.plain('Flags', M['check'], P, fa, [[(i / 5, 0), ((i + 1) / 5, 0), ((i + 1) / 5, .62), (i / 5, .62)] for i in range(5)])


PARTS = [deck, platforms, canyon, paddock, ground]
