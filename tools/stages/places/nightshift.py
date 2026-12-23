"""Neon Nightshift: a rooftop party high over the city at night. The neighbours' roofs, balconies and fire escapes are the seats;
neon signs, water towers, washing lines, a train going by on its viaduct."""
from kit import *  # noqa: F401,F403

BRICK, PLUM, TEALB = K(150, 74, 78), K(104, 74, 132), K(66, 98, 128)
IRON, CONC, WD, TAR = K(66, 66, 92), K(146, 136, 152), K(150, 96, 74), K(84, 78, 106)
STREET = -5.2


def materials(st, pic):
    M = {k: st.material('glow_' + k, c) for k, c in dict(pink=(1.0, .24, .64), cyan=(.20, .92, 1.0), amber=(1.0, .72, .28), violet=(.58, .36, 1.0), bulb=(1.0, .84, .52), red=(1.0, .22, .22)).items()}
    M['signs'] = st.material('glow_signs', maps=[pic('signs.jpg')])
    M['brick'], M['plum'], M['teal'] = tiled(st, 'brick', 'brick', BRICK, .8), tiled(st, 'plum', 'brick', PLUM, .8, 3), tiled(st, 'teal', 'panel', TEALB, 1.3, 5)
    M['roof'] = tiled(st, 'roof', 'plaster', TAR, 1.6, 7)
    M['win'] = panes(st, 'panes', (1.0, .78, .42), (.42, .86, 1.0), 4)
    M['wire'] = st.material('wire', K(44, 40, 62))
    for i, c in enumerate((K(236, 226, 236), K(232, 92, 140), K(84, 190, 214), K(246, 196, 92), K(130, 104, 210))):
        M[f'cloth{i}'] = st.material(f'cloth{i}', c)
    M['leaf'] = st.material('sway_leaf', maps=[leaf_sheet('broad', [K(24, 60, 62), K(34, 88, 72), K(58, 122, 80), K(104, 160, 92)])], cut=True)
    return M


def bolt(q, s):
    """The roof's painted mark: a crescent with a spark in it."""
    p = q / s
    c = np.maximum(np.hypot(p[:, 0], p[:, 1]) - 1, .80 - np.hypot(p[:, 0] - .40, p[:, 1] - .14))
    a = p - [.36, .10]
    st_ = np.abs(a[:, 0]) ** .55 + np.abs(a[:, 1]) ** .55 - .62
    return np.minimum(c, st_ * .5) * s


def deck(st, M, cr, stage):
    F = Field((-.90, -.46, -.52), (.90, .50, .03), .0066 if QUICK else .0046)
    F.add(prism(octagon(X0 - .002, YF + .002, YB - .002, .14), -.085, 0, .010))
    F.cut(Shape(lambda p: smax(np.abs(rim_d(p, m=.052)) - .0045, np.abs(p[:, 2]) - .010, .002).astype(np.float32), A(-.9, -.5, -.02), A(.9, .5, .02)), .002)
    F.cut(Shape(lambda p: smax(np.abs(rim_d(p, m=.0) + .0) - .012, np.abs(p[:, 2] + .045) - .013, .003).astype(np.float32), A(-.9, -.5, -.07), A(.9, .5, -.02)), .003)
    F.add(prism(octagon(.735, YF + .055, YB - .055, .13), -.150, -.080, .010), .004)          # the cornice, stepping in
    F.add(prism(octagon(.690, YF + .090, YB - .090, .12), -.230, -.145, .010), .004)
    for x in np.linspace(-.60, .60, 11):                                   # its brackets
        F.add(prism([(x - .022, YF + .062), (x + .022, YF + .062), (x + .022, YF + .14), (x - .022, YF + .14)], -.225, -.146, .006), .004)
    F.add(prism(octagon(.655, YF + .120, YB - .115, .11), -.52, -.225, .010), .004)
    for x in np.linspace(-.52, .52, 3)[[0, 2]]:
        F.cut(prism([(x - .005, -.5), (x + .005, -.5), (x + .005, .5), (x - .005, .5)], -.006, .05, .002), .002)
    F.cut(prism([(-.9, .015), (.9, .015), (.9, .025), (-.9, .025)], -.006, .05, .002), .002)
    for x, y, r in ((-.62, .24, .052), (.60, .25, .044)):                  # hatches let into the roof
        F.cut(Shape(lambda p, x=x, y=y, r=r: smax(np.abs(np.maximum(np.abs(p[:, 0] - x), np.abs(p[:, 1] - y)) - r) - .003, np.abs(p[:, 2]) - .006, .002).astype(np.float32), A(x - .07, y - .07, -.01), A(x + .07, y + .07, .01)), .002)

    def col(p, n):
        x, y, z = p.T
        g, w = fbm(p * 60, 5, 2), fbm(p * 4.0, 6, 4)
        c = K(108, 100, 140) * (.78 + .40 * (w - .5) + .26 * (g - .5) + .14)[:, None]
        cell = np.floor((x + .5) / .33) + 3 * (y > .02)
        c = c * (1 + .10 * np.sin(cell * 12.9))[:, None]
        top = z > -.012
        wear = smooth(.42, .56, fbm(p * 11, 8, 3) + .1)
        r = np.hypot(x, y - .02)
        c = mix(c, K(62, 48, 116), smooth(.262, .258, r) * top)
        c = mix(c, K(238, 84, 160), smooth(.012, .009, np.abs(r - .262)) * top * wear)
        c = mix(c, K(108, 220, 240), smooth(.006, .004, np.abs(r - .236)) * top * wear)
        c = mix(c, K(250, 214, 128), smooth(.002, -.002, bolt(np.stack([x, y - .02], 1), .168)) * top * wear)
        d = rim_d(p, m=.052)
        c = mix(c, K(178, 168, 196) * (.80 + .4 * w)[:, None], (d > 0) * (z > -.09) * 1.0)
        haz = np.mod((x + y) * 9, 1) < .5
        c = mix(c, K(246, 190, 74) * (.8 + .3 * g)[:, None], (d > .012) * (d < .036) * top * haz * (np.abs(x) > .56) * smooth(.4, .5, fbm(p * 14, 9, 3) + .08))
        groove = (np.abs(d) < .006) & top
        c = mix(c, K(70, 230, 246), groove * .0)
        c = mix(c, K(134, 106, 156) * (.78 + .44 * w)[:, None], (z < -.082) * 1.0)
        bz = np.mod(z / .036, 1)
        bx = np.mod((np.where(np.abs(n[:, 0]) > np.abs(n[:, 1]), y, x)) / .09 + .5 * np.mod(np.floor(z / .036), 2), 1)
        br = (np.minimum(bz, 1 - bz) * .036 < .0022) | (np.minimum(bx, 1 - bx) * .09 < .0022)
        id_ = np.sin(np.floor(z / .036) * 7.7 + np.floor(np.where(np.abs(n[:, 0]) > np.abs(n[:, 1]), y, x) / .09 + .5 * np.mod(np.floor(z / .036), 2)) * 3.3)
        bk = BRICK * (.80 + .16 * id_ + .4 * (g - .5))[:, None]
        c = mix(c, mix(bk, BRICK * .4, br * 1.0), (z < -.232) * 1.0)
        run = smooth(.55, .75, noise(np.stack([(x + y) * 26, y * 6, z * 2.0], 1), 23)) * (np.abs(n[:, 2]) < .5)
        return mix(c, c * .5, run * .5)
    sculpt(st, 'deck', [('MainDeck', F, 40000, col, dict(e=.007, seed=2, grain=2.0, crease=.6, bump=.0010, wet=.72))], 4096, .016)
    # neon let into the rim and round the edge
    for m, z, mat, r in ((.052, -.004, 'cyan', .0055), (.0, -.045, 'pink', .0115)):
        o = octagon(X0 - m, YF + m, YB - m, .15 - m * .45)
        o = o + o[:1]
        for a, b in zip(o, o[1:]):
            a, b = A(*a, z), A(*b, z)
            cord(st, 'MainDeck', M[mat], [a, (a + b) / 2, b], r)
    # the tower going down
    wall(st, 'Tower', M['brick'], (0, .02, -2.95), (.60, .215, 2.50), faces='flr')
    k = Kit(1)
    for z in np.arange(-.78, -5.0, -.62):
        k.box((0, .02, z - .30), (.625, .235, .020), CONC, STONE, 0)
        for x in (-.38, 0, .38):
            i = int(k.rng.integers(16))
            window(st, 'Tower', M['win'], (x, -.196, z), 0, .20, .32, i)
            k.box((x, -.205, z - .175), (.125, .030, .014), CONC * 1.1, STONE, 0)
            k.box((x, -.200, z + .175), (.115, .020, .016), CONC, STONE, 0)
            if k.rng.random() < .3:
                k.box((x + .02, -.245, z - .11), (.075, .055, .05), CONC * 1.1, METAL, 0)
    k.tube((-.60, -.21, -.30), (-.60, -.21, -5), .018, IRON, METAL, 8)
    st.group('tower', [k.part('Tower', 3)], 1024, voxel=.02)
    for m in (-1, 1):
        card(st, 'Signs', M['signs'], (m * .20, -.235, -.40), 0, .36, .18, *signs_uv(6 if m < 0 else 3))
    k = Kit(4)
    for m in (-1, 1):
        k.box((m * .20, -.215, -.40), (.20, .016, .105), IRON, METAL, 0)
    st.group('towersign', [k.part('Tower', 5)], 512, voxel=.02)


def platforms(st, M, cr, stage):
    w = .180
    F = Field((-w - .03, -.16, -.10), (w + .03, .18, .02), .0034 if QUICK else .0024)
    F.add(prism(octagon(w, -.125, .145, .040), -.030, 0, .004))
    F.cut(Shape(lambda p: smax(np.abs(poly2(octagon(w - .020, -.105, .125, .034))(p[:, :2])) - .0025, np.abs(p[:, 2]) - .005, .001).astype(np.float32), A(-.2, -.2, -.01), A(.2, .2, .01)), .001)
    F.cut(Shape(lambda p: smax(np.abs(poly2(octagon(w, -.125, .145, .040))(p[:, :2])) - .006, np.abs(p[:, 2] + .015) - .006, .002).astype(np.float32), A(-.2, -.2, -.03), A(.2, .2, 0)), .002)
    for x in (-.10, .10):
        F.add(rod((x, -.10, -.040), (x, .12, -.040), .013), .003)
    F.add(disc((0, .01, -.042), .058, .020, .006), .003)
    F.add(disc((0, .01, -.066), .036, .012, .005), .003)

    def col(p, n):
        x, y, z = p.T
        g, wv = fbm(p * 90, 5, 2), fbm(p * 9, 6, 4)
        c = K(112, 104, 146) * (.80 + .4 * (wv - .5) + .24 * (g - .5) + .1)[:, None]
        top = z > -.006
        c = mix(c, K(186, 174, 204) * (.8 + .4 * wv)[:, None], (poly2(octagon(w - .020, -.105, .125, .034))(p[:, :2]) > 0) * (z > -.031) * 1.0)
        c = mix(c, K(250, 214, 128), smooth(.001, -.001, bolt(np.stack([x, y - .01], 1), .062)) * top * smooth(.4, .5, fbm(p * 26, 8, 3) + .08))
        return mix(c, K(74, 70, 104) * (.8 + .4 * wv)[:, None], (z < -.031) * 1.0)
    sculpt(st, 'platform', [('P', F, 9000, col, dict(e=.004, seed=5, grain=3, bump=.0008, wet=.65))], 2048, .008)
    o = octagon(w - .001, -.124, .144, .040)
    for a, b in zip(o, o[1:] + o[:1]):
        cord(st, 'P', M['pink'], [A(*a, -.015), A((a[0] + b[0]) / 2, (a[1] + b[1]) / 2, -.015), A(*b, -.015)], .0055)
    bulbs(st, 'P', [M['cyan']], [(0, .01, -.082)], .017)
    three(st, 'P', three_at(stage['platforms'], .180))


def frame_proto(st):
    """A window's stone surround, one by one, its sill sticking out."""
    k = Kit(9)
    for m in (-1, 1):
        k.box((m * .56, -.02, 0), (.06, .035, .54), CONC * 1.05, STONE, 2, .012)
    k.box((0, -.025, .56), (.64, .045, .055), CONC * 1.1, STONE, 0, .012)
    k.box((0, -.045, -.56), (.68, .075, .05), CONC * 1.12, STONE, 0, .012)
    st.group('frame', [k.part('F', 2)], 512, voxel=.05)
    return lift(st, 'F')


def windows(st, M, frame, x0, x1, y, zs, n, w, h, rng, lit=.62, a=0.0, skip=()):
    for zi, z in enumerate(zs):
        for i in range(n):
            if (zi, i) in skip:
                continue
            x = x0 + (x1 - x0) * (i + .5) / n
            window(st, 'Windows', M['win'], (x, y - .012, z), a, w, h, int(rng.integers(12)) if rng.random() < lit else 12 + int(rng.integers(4)), frame)


def balcony(st, k, cr, M, x0, x1, y, z, d=.42, sit=True, glow=None):
    """A balcony on a wall at y: its floor, bars, people on the edge with their legs through, more behind."""
    k.at()
    k.box(((x0 + x1) / 2, y - d / 2, z - .03), ((x1 - x0) / 2, d / 2, .03), CONC, STONE, 0)
    for m in np.linspace(x0 + .1, x1 - .1, 3):
        k.beam((m, y, z - .26), (m, y - d * .8, z - .06), .03, .04, IRON, METAL)
    for x in np.linspace(x0, x1, max(2, int((x1 - x0) / .32)) + 1):
        k.tube((x, y - d, z), (x, y - d, z + .26), .010, IRON, METAL, 5)
    for m in (x0, x1):
        k.tube((m, y - d, z + .25), (m, y, z + .25), .011, IRON, METAL, 5)
    k.tube((x0, y - d, z + .26), (x1, y - d, z + .26), .014, IRON * 1.2, METAL, 6)
    if sit:
        cr.row((x0 + .05, y - d + .01, z + .01), (x1 - .05, y - d + .01, z + .01), .165)
        k.box(((x0 + x1) / 2, y - .13, z + .07), ((x1 - x0) / 2 - .1, .075, .07), WD, WOOD, 0)
        cr.row((x0 + .12, y - .20, z + .145), (x1 - .12, y - .20, z + .145), .17, full=.75)
    if glow:
        cord(st, 'Neon', M[glow], [A(x0, y - d - .024, z - .03), A((x0 + x1) / 2, y - d - .024, z - .03), A(x1, y - d - .024, z - .03)], .013)


def lounger(k, cr, p, a, col):
    """A canvas deckchair with somebody in it."""
    k.at(p, a)
    for m in (-1, 1):
        k.beam((m * .075, -.13, .0), (m * .075, .12, .24), .016, .016, WD, WOOD)
        k.beam((m * .075, .10, .0), (m * .075, -.10, .12), .016, .016, WD, WOOD)
    k.box((0, -.035, .100), (.070, .065, .007), col, CLOTH, 1)
    k.box((0, .075, .185), (.070, .007, .095), col, CLOTH, 2, R=np.array([[1, 0, 0], [0, .9, .43], [0, -.43, .9]]))
    k.at()
    cr.seat(A(*p) + rotz(a) @ A(0, -.10, .108))


def bench(k, cr, x0, x1, y, z, col=WD, full=.9):
    k.at()
    k.box(((x0 + x1) / 2, y, z + .12), ((x1 - x0) / 2, .07, .018), col, WOOD, 0)
    for x in np.linspace(x0 + .08, x1 - .08, max(2, int((x1 - x0) / .7) + 1)):
        k.box((x, y, z + .05), (.02, .055, .05), IRON, METAL, 2)
    cr.row((x0, y - .06, z + .14), (x1, y - .06, z + .14), .160, full=full)


def tank(k, p, r, h, leg):
    """A rooftop water tower."""
    k.at(p)
    n = 14
    for i in range(n):
        a0, a1 = 2 * np.pi * i / n, 2 * np.pi * (i + 1) / n
        P = [(r * np.cos(a0), r * np.sin(a0)), (r * np.cos(a1), r * np.sin(a1)), (r * .86 * np.cos(a1), r * .86 * np.sin(a1)), (r * .86 * np.cos(a0), r * .86 * np.sin(a0))]
        k.slab(P, leg, leg + h, WD * .85, WOOD, .008, ax=2, vary=.12)
    for z in (.12, .5, .88):
        k.ring((0, 0, leg + h * z), r * .99, r * 1.03, .035, IRON, METAL, n)
    k.slab([(r * 1.10 * np.cos(t), r * 1.10 * np.sin(t)) for t in np.arange(n) * 2 * np.pi / n], leg + h, leg + h + r * .8, IRON * 1.3, METAL, .01, top=.06)
    k.box((0, 0, leg - .03), (r * .95, r * .95, .035), IRON, METAL, 0)
    for x in (-1, 1):
        for y in (-1, 1):
            k.beam((x * r * .8, y * r * .8, 0), (x * r * .7, y * r * .7, leg), .06, .06, IRON, METAL)
        k.beam((x * r * .8, -r * .8, .05), (-x * r * .72, -r * .72, leg - .05), .03, .03, IRON, METAL)
    k.at()


def neon_sign(st, k, M, i, c, a, w, mat, blade=False):
    """A lit board in an iron box, a tube of neon round it."""
    h = w / 2
    k.at(c, a)
    k.box((0, .06, 0), (w / 2 + .06, .055, h / 2 + .06), IRON, METAL, 0, .015)
    card(st, 'Signs', M['signs'], A(*c) - rotz(a)[:, 1] * .003, a, w, h, *signs_uv(i))
    R = rotz(a)
    P = [A(*c) + R @ A(x * (w / 2 + .035), -.012, z * (h / 2 + .035)) for x, z in ((-1, -1), (1, -1), (1, 1), (-1, 1), (-1, -1))]
    for p, q in zip(P, P[1:]):
        cord(st, f'Neon{i % 3}', M[mat], [p, (p + q) / 2, q], .014)
    k.at()


def left(st, M, cr, stage):
    rng, k = np.random.default_rng(3), Kit(3)
    fr = frame_proto(st)
    M['frame'] = fr
    # the near roof: a terrace with boarded steps, deckchairs, plants
    z = -1.15
    wall(st, 'LeftHouse', M['brick'], (-4.75, 6.1, (z + STREET) / 2), (2.15, 1.35, (z - STREET) / 2), faces='frt', top=M['roof'])
    k.box((-4.75, 4.70, z + .05), (2.22, .09, .09), CONC, STONE, 0, .02)
    k.box((-4.75, 4.72, z - .14), (2.20, .07, .05), CONC * .9, STONE, 0, .02)
    k.box((-2.57, 6.1, z + .05), (.09, 1.42, .09), CONC, STONE, 1, .02)
    cr.row((-6.8, 4.62, z + .145), (-2.7, 4.62, z + .145), .165, full=.82)
    windows(st, M, fr, -6.8, -2.65, 4.75, (-1.85, -2.75, -3.65, -4.5), 7, .30, .46, rng)
    for i in range(9):
        lounger(k, cr, (-6.55 + i * .44, 5.18 + .05 * rng.normal(), z), rng.uniform(-.2, .3), [K(232, 92, 140), K(84, 190, 214), K(246, 196, 92)][i % 3])
    for j in range(4):                                                      # steps of boards
        y, zz = 5.80 + j * .34, z + .10 + j * .17
        k.box((-4.85, y + .17, (z + zz) / 2), (1.75, .16, (zz - z) / 2), WD * .62, WOOD, 0)
        k.planks(-6.62, -3.08, y, y + .34, zz + .02, WD, w=.11)
        cr.row((-6.55, y + .01, zz + .03), (-3.15, y + .01, zz + .03), .165, full=.88)
        cord(st, 'Neon', M['violet'], [A(-6.6, y - .020, zz - .02), A(-4.8, y - .020, zz - .02), A(-3.1, y - .020, zz - .02)], .009)
    for x, y in ((-2.85, 5.0), (-2.82, 6.0), (-6.8, 5.5)):
        k.box((x, y, z + .10), (.14, .14, .10), CONC, STONE, 0, .02)
        crown_of(st, 'Plants', M['leaf'], 4, (x, y, z + .40), .24, rng, 70, .17, .55)
    # the tall house behind it, its balconies
    wall(st, 'LeftHouse', M['plum'], (-5.35, 8.9, (3.3 + STREET) / 2), (2.05, 1.35, (3.3 - STREET) / 2), faces='frt', top=M['roof'])
    k.box((-5.35, 7.50, 3.32), (2.15, .10, .10), CONC, STONE, 0, .02)
    k.box((-5.35, 7.54, 3.12), (2.10, .06, .05), CONC * .9, STONE, 0, .02)
    zs = (2.45, 1.50, .55, -.40)
    windows(st, M, fr, -7.3, -3.4, 7.55, zs, 6, .34, .52, rng, .7)
    for i, zz in enumerate(zs[:3]):
        for x0, x1 in ((-7.2, -5.55), (-5.2, -3.5)):
            balcony(st, k, cr, M, x0, x1, 7.55, zz - .34, glow=('pink', 'cyan', 'amber')[i])
    cr.row((-7.3, 7.42, 3.44), (-3.4, 7.42, 3.44), .17, full=.7)
    neon_sign(st, k, M, 5, (-3.55, 6.9, 2.0), .5, 1.0, 'pink')
    neon_sign(st, k, M, 0, (-4.75, 4.58, -1.50), 0, 1.15, 'cyan')
    tank(k, (-6.2, 8.7, 3.4), .55, .85, .55)
    st.group('left', [k.part('LeftHouse', 3)], 2048 if QUICK else 4096, voxel=.03)


def right(st, M, cr, stage):
    rng, k, fr = np.random.default_rng(5), Kit(5), M['frame']
    z = -.70
    wall(st, 'RightHouse', M['teal'], (5.15, 6.3, (z + STREET) / 2), (2.20, 1.30, (z - STREET) / 2), faces='flt', top=M['roof'])
    k.box((5.15, 4.95, z + .05), (2.28, .09, .09), CONC, STONE, 0, .02)
    k.box((2.90, 6.3, z + .05), (.09, 1.38, .09), CONC, STONE, 1, .02)
    cr.row((3.0, 4.87, z + .145), (7.3, 4.87, z + .145), .165, full=.82)
    windows(st, M, fr, 3.0, 7.3, 5.0, (-1.45, -2.35, -3.25, -4.2), 6, .42, .48, rng)
    for i in range(4):                                                      # benches, then a lit bar
        bench(k, cr, 3.25, 5.05, 5.45 + i * .42, z)
        bench(k, cr, 5.35, 7.1, 5.45 + i * .42, z)
    k.at()
    # a fire escape down its front, people on every landing
    for i, zz in enumerate((-1.75, -2.65)):
        x0, x1 = 3.35, 4.85
        k.box(((x0 + x1) / 2, 4.76, zz), ((x1 - x0) / 2, .22, .018), IRON, METAL, 0)
        for x in np.linspace(x0, x1, 7):
            k.tube((x, 4.55, zz), (x, 4.55, zz + .24), .009, IRON, METAL, 5)
        k.tube((x0, 4.55, zz + .25), (x1, 4.55, zz + .25), .012, IRON * 1.2, METAL, 5)
        for m in (0, .16):
            k.beam((x1 - .1 - m, 4.70, zz), (x0 + .5 - m, 4.70, zz + (.90 if i else 1.05)), .02, .05, IRON, METAL)
        cr.row((x0 + .05, 4.54, zz + .02), (x1 - .05, 4.54, zz + .02), .17, full=.9)
    # the tall house behind
    wall(st, 'RightHouse', M['brick'], (5.75, 9.2, (4.2 + STREET) / 2), (2.05, 1.35, (4.2 - STREET) / 2), faces='flt', top=M['roof'])
    k.box((5.75, 7.80, 4.22), (2.15, .10, .10), CONC, STONE, 0, .02)
    zs = (3.35, 2.40, 1.45, .50)
    windows(st, M, fr, 3.8, 7.7, 7.85, zs, 6, .34, .52, rng, .7)
    for i, zz in enumerate(zs[1:]):
        for x0, x1 in ((3.85, 5.55), (5.95, 7.6)):
            balcony(st, k, cr, M, x0, x1, 7.85, zz - .34, glow=('amber', 'pink', 'cyan')[i])
    neon_sign(st, k, M, 1, (3.72, 7.2, 1.85), -.5, 1.05, 'amber')
    neon_sign(st, k, M, 7, (6.2, 4.83, -1.10), 0, .85, 'violet')
    tank(k, (6.6, 6.55, z), .42, .66, 1.05)


    st.group('right', [k.part('RightHouse', 4)], 2048 if QUICK else 4096, voxel=.03)


def middle(st, M, cr, stage):
    """The low roof straight behind: broad steps with cushions, kept dim so the fighters stand out."""
    rng, k, fr = np.random.default_rng(7), Kit(7), M['frame']
    z = -2.05
    wall(st, 'MiddleHouse', M['plum'], (.15, 8.6, (z + STREET) / 2), (2.05, 1.6, (z - STREET) / 2), faces='flrt', top=M['roof'])
    k.box((.15, 6.95, z + .05), (2.13, .09, .09), CONC * .9, STONE, 0, .02)
    cr.row((-1.85, 6.87, z + .145), (2.1, 6.87, z + .145), .165, full=.8)
    windows(st, M, fr, -1.85, 2.15, 7.0, (-2.75, -3.6, -4.5), 6, .32, .48, rng, .55)
    for j in range(6):
        y, zz = 7.40 + j * .36, z + .12 + j * .20
        k.box((.15, y + .18, (z + zz) / 2), (1.90, .175, (zz - z) / 2), CONC * .62, STONE, 0)
        for i in range(12):
            if rng.random() < .8:
                k.box((-1.62 + i * .32, y + .08, zz + .012), (.075, .07, .016), [K(170, 60, 116), K(58, 130, 160), K(176, 130, 66)][int(rng.integers(3))], CLOTH, 0)
        cr.row((-1.68, y + .02, zz + .03), (1.98, y + .02, zz + .03), .165, full=.86)
    for m in (-1.95, 2.25):
        for j in range(4):
            k.tube((m, 7.1 + j * .7, z), (m, 7.1 + j * .7, z + 1.75), .022, IRON, METAL, 6)
    st.group('middle', [k.part('MiddleHouse', 5)], 2048, voxel=.03)
    for j in range(3):
        festoon(st, (-1.95, 7.1 + j * .7, z + 1.75), (2.25, 7.1 + j * .7, z + 1.75), M['wire'], [M['bulb']], .22, .21, .026)


def more(st, M, cr, stage):
    """Houses further back, the viaduct and its train, washing, lamps, the street."""
    rng, k, fr = np.random.default_rng(9), Kit(11), M['frame']
    for x, y, w, d, top, mat in ((-9.0, 7.0, 1.7, 1.6, 1.6, 'teal'), (9.4, 7.6, 1.8, 1.6, 2.1, 'plum'), (-2.9, 12.6, 1.2, 1.2, 1.3, 'brick'), (3.2, 12.9, 1.0, 1.2, 1.9, 'teal'), (-9.2, 12.2, 2.0, 1.5, 4.8, 'brick'), (9.0, 12.6, 1.9, 1.4, 5.2, 'teal'), (-6.0, 13.0, 1.4, 1.2, 5.0, 'teal'), (6.0, 13.2, 1.2, 1.2, 5.6, 'plum')):
        wall(st, 'Far', M[mat], (x, y, (top + STREET) / 2), (w, d, (top - STREET) / 2), faces='flrt', top=M['roof'])
        k.box((x, y - d - .02, top + .03), (w + .08, .08, .09), CONC * .8, STONE, 0, .02)
        zs = np.arange(top - .75, max(-4.8, top - 6.6), -.95)
        windows(st, M, fr if y < 10 else None, x - w + .1, x + w - .1, y - d, zs, max(2, int(w * 2 / .62)), .34, .52, rng, .6)
        if y < 10:
            cr.row((x - w + .1, y - d - .06, top + .13), (x + w - .1, y - d - .06, top + .13), .17, full=.8)
            for q in range(3):
                bench(k, cr, x - w + .2, x + w - .3, y - d + .45 + q * .45, top + .05 + q * .10)
        elif rng.random() < .7:
            tank(k, (x + .3, y, top), .45, .7, .5)
    # the viaduct
    y, z = 11.0, -.75
    for x in np.arange(-10.5, 10.6, 1.75):
        k.box((x, y, (z - .3 + STREET) / 2), (.10, .28, (z - .3 - STREET) / 2), IRON * .8, METAL, 2, .02)
        k.beam((x, y - .1, z - 1.0), (x + .85, y - .1, z - .32), .06, .08, IRON * .8, METAL)
        k.beam((x, y - .1, z - 1.0), (x - .85, y - .1, z - .32), .06, .08, IRON * .8, METAL)
    k.box((0, y, z - .22), (11, .42, .12), IRON * .9, METAL, 0, .02)
    k.box((0, y - .42, z - .10), (11, .03, .10), IRON * 1.1, METAL, 0, .01)
    st.group('far', [k.part('Far', 6)], 2048, voxel=.05)
    T = Kit(13)
    o = A(-16, 11.0, -.66)                                                  # it starts off to the left (scenery movers: travel 3200)
    T.at(o)
    for c in range(4):                                                      # the train, about its own middle
        x = (c - 1.5) * 2.05
        T.box((x, 0, .34), (.97, .26, .27), K(206, 202, 226), METAL, 0, .05)
        T.box((x, -.262, .20), (.96, .008, .045), K(232, 70, 140), METAL, 0)
        T.box((x, 0, .63), (.86, .18, .04), IRON * 1.2, METAL, 0, .02)
        for q in (-.55, .55):
            T.box((x + q, 0, .05), (.20, .20, .06), IRON, METAL, 0)
        for q in range(5):
            window(st, 'Train', M['win'], o + A(x - .72 + q * .36, -.268, .42), 0, .27, .22, int(rng.integers(12)))
    st.group('train', [T.part('Train', 7)], 1024, voxel=.03)
    # washing between the houses, festoons over the gaps
    for a, b in (((-3.3, 7.3, .95), (-1.9, 7.3, -.35)), ((2.35, 7.3, -.35), (3.6, 7.6, 1.0)), ((-2.6, 5.6, -.55), (-1.9, 7.0, -.55))):
        P = wire(a, b, .14, 15)
        cord(st, 'Lines', M['wire'], P, .007)
        for i in range(1, 13, 2):
            c, w, h = (P[i] + P[i + 1]) / 2, .11, rng.uniform(.16, .26)
            card(st, 'Washing', M[f'cloth{rng.integers(5)}'], c - A(0, 0, h / 2), 0, w * 1.3, h)
    for a, b, s in (((-2.6, 4.75, .0), (3.0, 5.0, .25), .55), ((-6.8, 5.0, .15), (-2.6, 4.75, .0), .3), ((3.0, 5.0, .25), (7.3, 5.0, .45), .3), ((-3.3, 7.5, 2.9), (3.7, 7.8, 3.3), .8)):
        festoon(st, a, b, M['wire'], [M['pink'], M['cyan'], M['bulb']], s, .20, .030)
    p = Kit(15)
    for x, y, z0, z1 in ((-2.6, 4.75, -1.1, .02), (3.0, 5.0, -.65, .27), (-6.8, 5.0, -1.1, .17), (7.3, 5.0, -.65, .47)):
        p.tube((x, y, z0), (x, y, z1), .022, IRON, METAL, 7)
    st.group('poles', [p.part('Far', 7)], 512, voxel=.03)

    def paint(q):
        x, y = q.T
        P3 = np.stack([x, y, 0 * x], 1)
        w, g = fbm(P3 * 1.2, 3, 4), fbm(P3 * 20, 6, 2)
        c = K(44, 40, 70) * (.7 + .5 * w + .2 * (g - .5))[:, None]
        road = np.abs(y - 3.0) < 1.1
        c = mix(c, K(84, 76, 108) * (.8 + .4 * w)[:, None], ~road * 1.0)
        c = mix(c, K(230, 210, 160), road * (np.abs(y - 3.0) < .035) * (np.mod(x, .8) < .45) * .8)
        for lx, col in ((-5, K(255, 90, 170)), (-1.5, K(80, 220, 255)), (2.2, K(255, 190, 90)), (6, K(150, 100, 255))):       # light spilled on wet tar
            c = c + (np.exp(-(((x - lx) / 1.4) ** 2 + ((y - 3.4) / 1.6) ** 2)) * (.35 + .6 * w))[:, None] * col * .55
        return c, .01 * (g - .5), .35
    sheet(st, 'street', 'Street', paint, -11, 11, .3, 13, STREET, 2048, h=.5)
    c = Kit(17)
    for i in range(12):                                                     # cars
        x, y = -9.5 + i * 1.7 + rng.uniform(-.3, .3), 2.6 if i % 2 else 3.4
        col = [K(196, 60, 96), K(60, 130, 170), K(226, 180, 70), K(150, 150, 176)][i % 4]
        c.box((x, y, STREET + .13), (.36, .16, .07), col, METAL, 0, .04)
        c.box((x - .02, y, STREET + .24), (.20, .14, .06), K(40, 44, 70), METAL, 0, .04)
        m = 1 if i % 2 else -1
        bulbs(st, 'Cars', [M['bulb']], [(x + m * .37, y - .10, STREET + .13), (x + m * .37, y + .10, STREET + .13)], .03)
        bulbs(st, 'Cars', [M['red']], [(x - m * .37, y - .10, STREET + .13)], .025)
    st.group('cars', [c.part('Cars', 8)], 512, voxel=.03)


PARTS = [deck, platforms, left, right, middle, more]
