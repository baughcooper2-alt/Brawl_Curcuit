"""Moonreed Sanctuary: a lantern festival on a moonlit marsh. A stone moon for a deck; people on the shrine's steps, on the
jetties, in the lantern boats and under the willow."""
from kit import *  # noqa: F401,F403

STONE_, JADE, WDR, WD = K(134, 148, 152), K(74, 122, 108), K(168, 54, 48), K(112, 80, 66)
ROOF, GOLD, CREAM, EARTH = K(52, 76, 100), K(230, 186, 96), K(240, 226, 196), K(96, 92, 76)
WATER = -2.15


def materials(st, pic):
    M = {k: st.material('glow_' + k, c) for k, c in dict(lamp=(1.0, .74, .36), rose=(1.0, .46, .34), moon=(.78, .90, 1.0), fly=(.76, 1.0, .52)).items()}
    M['signs'] = st.material('signs', maps=[pic('signs.jpg')])
    M['wire'] = st.material('wire', K(58, 46, 50))
    T = [K(30, 66, 66), K(48, 94, 80), K(78, 126, 88), K(124, 162, 104), K(180, 200, 132)]
    M['blade'] = st.material('sway_blade', maps=[leaf_sheet('blade', T)], cut=True)
    M['long'] = st.material('sway_long', maps=[leaf_sheet('long', T)], cut=True)
    M['willow'] = st.material('sway_willow', maps=[leaf_sheet('frond', [c * [.60, .74, .62] for c in T])], cut=True)
    M['pine'] = st.material('sway_pine', maps=[leaf_sheet('needle', [K(24, 60, 66), K(34, 80, 76), K(56, 106, 88), K(96, 142, 108)])], cut=True)
    M['pad'] = st.material('lilypad', maps=[leaf_pad()], cut=True)
    M['cat'] = st.material('cattail', K(112, 70, 48))
    M['petal'] = st.material('petal', K(246, 190, 206))
    for i, c in enumerate((K(170, 48, 52), CREAM, GOLD)):
        M[f'cloth{i}'] = st.material(f'cloth{i}', c)
    M['paper'] = st.material('glow_paper', maps=[paper()])
    # still water with the moon's light on it
    def w(u, v):
        def rep(fu, fv, s):
            a = [noise(np.stack([(u - i) * fu, (v - j) * fv, 0 * u + s], 1), 3) for i in (0, 1) for j in (0, 1)]
            return (a[0] * (1 - u) + a[2] * u) * (1 - v) + (a[1] * (1 - u) + a[3] * u) * v
        r = .6 * rep(9, 30, 1) + .4 * rep(20, 64, 2)
        c = mix(np.broadcast_to(K(26, 66, 92), (len(u), 3)), K(58, 116, 138), smooth(.40, .60, r))
        return mix(c, K(176, 214, 220), smooth(.66, .72, r) * .8)
    M['water'] = st.material('water_marsh', maps=[tile_picture(w, 1024, 1024)])
    return M


def leaf_pad():
    import tempfile
    n = 256
    y, x = np.mgrid[:n, :n] / n * 2 - 1
    r, a = np.hypot(x, y), np.arctan2(y, x)
    al = (r < .94) & ~((np.abs(a) < .16) & (r > .06))
    v = np.abs(np.mod(a / (2 * np.pi) * 13, 1) - .5)
    c = K(70, 128, 92) * (.72 + .34 * r)[..., None]
    c = mix(c, K(136, 184, 124), smooth(.06, .02, v) * .6)
    c = mix(c, K(150, 196, 134), smooth(.84, .92, r) * .7)
    p = os.path.join(tempfile.gettempdir(), f'_pad{os.getpid()}.png')
    png_save(np.concatenate([c, al[..., None] * 1.0], 2).astype(np.float32), p)
    b = open(p, 'rb').read()
    os.remove(p)
    return b


def paper():
    """A lit paper lantern's skin: ribs, warmer low down, a mark."""
    n = 256
    y, x = np.mgrid[:n, :n] / n
    c = mix(np.broadcast_to(K(255, 214, 128), (n, n, 3)), K(246, 104, 52), smooth(.35, 1.0, np.abs(y - .55) * 1.8))
    c = c * (1 - .28 * smooth(.35, .48, np.abs(np.mod(y * 9, 1) - .5)))[..., None]
    for q in (.25, .75):
        d = np.maximum(np.hypot((x - q) * 1.4, y - .5) - .17, .135 - np.hypot((x - q - .045) * 1.4, y - .47))
        c = mix(c, np.broadcast_to(K(150, 34, 30), c.shape), smooth(.006, -.006, d) * .9)
    return jpeg(np.clip(c, 0, 1), 90)


def lantern(st, M, p, r=.10, node='Lanterns', k=None):
    """A paper lantern hung at p, fat in the middle."""
    n, prof = 12, [(-.95, .50), (-.62, .88), (-.05, 1.0), (.55, .90), (.95, .50)]
    V, N, U, F = [], [], [], []
    for j, (z, q) in enumerate(prof):
        for i in range(n + 1):
            a = 2 * np.pi * i / n
            V.append(A(*p) + A(np.sin(a) * q * r, -np.cos(a) * q * r, z * r * 1.05))
            N.append((np.sin(a), -np.cos(a), z * .5)); U.append((i / n, (z + 1) / 2))
    for j in range(len(prof) - 1):
        for i in range(n):
            a = j * (n + 1) + i
            F += [(a, a + 1, a + n + 2), (a, a + n + 2, a + n + 1)]
    st.add(node, M['paper'], V, N, U, F)
    for z in (-1, 1):
        t = [A(*p) + A(np.sin(a) * .50 * r, -np.cos(a) * .50 * r, z * r) for a in np.arange(8) * np.pi / 4]
        st.plain(node, M['wire'], t + [A(*p) + A(0, 0, z * r * 1.18)], [((i, (i + 1) % 8, 8) if z > 0 else ((i + 1) % 8, i, 8)) for i in range(8)])


def moon_line(q, s):
    p = q / s
    c = np.maximum(np.hypot(p[:, 0], p[:, 1]) - 1, .86 - np.hypot(p[:, 0] - .34, p[:, 1] - .10))
    d = c
    for x, h, t in ((.10, 1.05, .18), (.34, .86, -.06), (.55, .62, .22)):    # three reeds growing across it
        y = p[:, 1] + .92
        bend = x + t * (y / 1.4) ** 2
        w = .040 * np.clip(1.15 - y / (h * 1.75), 0, 1) + .008
        d = np.minimum(d, np.maximum(np.abs(p[:, 0] - bend) - w, np.maximum(-y, y - h * 1.7)))
        d = np.minimum(d, np.hypot((p[:, 0] - x - t * (h * 1.5 / 1.4) ** 2) * 2.4, (y - h * 1.5)) - .17)
    return d * s


def deck(st, M, cr, stage):
    F = Field((-.92, -.48, -2.75), (.92, .98, .03), .0070 if QUICK else .0052)
    F.add(prism(octagon(X0 - .002, YF + .002, YB - .002, .17), -.085, 0, .010))
    F.add(prism(octagon(.735, YF + .050, YB - .050, .15), -.135, -.075, .012), .006)
    F.add(prism(octagon(.690, YF + .085, YB - .085, .14), -.205, -.130, .012), .006)
    for r in (.262, .300):
        F.cut(Shape(lambda p, r=r: smax(np.abs(np.hypot(p[:, 0], p[:, 1] - .02) - r) - .0032, np.abs(p[:, 2]) - .007, .002).astype(np.float32), A(-.35, -.35, -.01), A(.35, .35, .01)), .002)
    F.cut(Shape(lambda p: smax(np.abs(rim_d(p, m=.060)) - .0035, np.abs(p[:, 2]) - .008, .002).astype(np.float32), A(-.9, -.5, -.01), A(.9, .5, .01)), .002)
    for i in range(12):                                                     # the joints between the flags, out from the moon
        a = i * np.pi / 6 + .26
        d = A(np.cos(a), np.sin(a))
        F.cut(prism([(d[0] * .30 - d[1] * .003, .02 + d[1] * .30 + d[0] * .003), (d[0] * .30 + d[1] * .003, .02 + d[1] * .30 - d[0] * .003), (d[0] * .9 + d[1] * .003, .02 + d[1] * .9 - d[0] * .003), (d[0] * .9 - d[1] * .003, .02 + d[1] * .9 + d[0] * .003)], -.007, .05, .002), .002)

    def key(p):                                                             # a wave carved along the edge
        u = np.where(np.abs(p[:, 1] - .02) > .30, p[:, 0], p[:, 1])
        t = np.mod(u / .13, 1) - .5
        z = p[:, 2] + .043
        w = np.abs(np.hypot(t * .13, z + .012) - .034) - .0055
        return np.maximum(w, np.maximum(-rim_d(p, m=.010), -z - .024)).astype(np.float32)
    F.cut(Shape(key, A(-.9, -.5, -.075), A(.9, .5, -.008)), .002)

    def rock(p):
        z = p[:, 2]
        w = .56 - .10 * smooth(-.25, -1.0, z) + .16 * smooth(-1.4, -2.6, z)
        r = np.hypot(p[:, 0] / 1.12, (p[:, 1] - .06 - .20 * smooth(-.4, -1.6, z)) * 1.55)
        n = fbm(p * [3.6, 3.6, 2.6], 7, 4) - .5
        c = .35 - np.abs(fbm(p * [3.0, 3.0, 1.2], 8, 2) - .5) * 3
        return np.maximum((r - w) * .75 + n * .17 + c * .06, z + .185).astype(np.float32)
    F.add(Shape(rock, A(-.9, -.47, -2.75), A(.9, .96, -.17)), .015)

    def col(p, n):
        x, y, z = p.T
        g, w = fbm(p * 60, 5, 2), fbm(p * 4, 6, 4)
        top = z > -.012
        r = np.hypot(x, y - .02)
        sec = np.floor((np.arctan2(y - .02, x) - .26) / (np.pi / 6))
        c = STONE_ * (.80 + .36 * (w - .5) + .24 * (g - .5) + .06 * np.sin(sec * 12.9) + .06)[:, None]
        c = mix(c, K(66, 92, 116) * (.85 + .3 * w)[:, None], smooth(.260, .256, r) * top)
        wear = smooth(.38, .50, fbm(p * 12, 8, 3) + .10)
        c = mix(c, GOLD * 1.02, smooth(.002, -.002, moon_line(np.stack([x + .03, y - .02], 1), .190)) * top * wear)
        c = mix(c, GOLD * .95, (r > .264) * (r < .298) * top * wear * (np.mod(np.arctan2(y - .02, x) * 20 / np.pi, 1) < .5) * .8)
        d = rim_d(p, m=.060)
        c = mix(c, K(166, 176, 174) * (.8 + .4 * w)[:, None], (d > 0) * (z > -.09) * 1.0)
        c = mix(c, K(82, 104, 116), smooth(.003, -.003, key(p)) * (z < -.01) * (z > -.08) * .8)
        c = mix(c, WDR * (.8 + .4 * w)[:, None], (z < -.078) * (z > -.138) * (rock(p) > .01))
        c = mix(c, K(150, 158, 156) * (.75 + .5 * w)[:, None], (z <= -.138) * (z > -.21) * (rock(p) > .01))
        rk = (rock(p) <= .010) & (z < -.15)
        c = mix(c, K(104, 118, 126) * (.60 + .75 * fbm(p * [5, 5, 9], 12, 4))[:, None], rk * 1.0)
        c = c * (1 - .45 * smooth(-1.7, -2.2, z))[:, None]
        ms = smooth(.49, .60, fbm(p * 4.2, 19, 4) + .20 * n[:, 2] - .20 * top - .03 - .35 * smooth(.40, .28, r) * top)
        return mix(c, K(96, 140, 88) * (.62 + .6 * fbm(p * 40, 20, 2))[:, None], ms * .9)
    sculpt(st, 'deck', [('MainDeck', F, 60000, col, dict(e=.009, seed=2, grain=1.8, crease=.6, bump=.0014))], 4096, .017)
    k = Kit(2)                                                              # small stone lamps under the rim, reeds at its foot
    for m in (-1, 1):
        for x in (.30, .60):
            lantern(st, M, (m * x, YF + .03, -.235), .036, 'MainDeck')
            cord(st, 'MainDeck', M['wire'], [A(m * x, YF + .03, -.13), A(m * x, YF + .03, -.17), A(m * x, YF + .03, -.20)], .004)
    rng = np.random.default_rng(4)
    at = np.array([(np.sin(a) * .80, .35 - np.cos(a) * .72, WATER - .02) for a in rng.uniform(-2.2, 2.2, 26)])
    tufts(st, 'Reeds', M['blade'], 5, at, rng, 10, .55, .055, .28)


def platforms(st, M, cr, stage):
    w = .185
    F = Field((-w - .03, -.16, -.11), (w + .03, .18, .02), .0034 if QUICK else .0024)
    F.add(prism(octagon(w, -.125, .145, .055), -.030, 0, .005))
    F.add(prism(octagon(w - .028, -.100, .120, .048), -.046, -.026, .004), .003)
    F.cut(Shape(lambda p: smax(np.abs(poly2(octagon(w - .024, -.101, .121, .044))(p[:, :2])) - .0022, np.abs(p[:, 2]) - .0045, .001).astype(np.float32), A(-.2, -.2, -.01), A(.2, .2, .01)), .001)
    F.add(ell((0, .01, -.050), (.085, .06, .030)), .008)

    def col(p, n):
        x, y, z = p.T
        g, wv = fbm(p * 90, 5, 2), fbm(p * 9, 6, 4)
        top = z > -.006
        c = STONE_ * (.80 + .4 * (wv - .5) + .24 * (g - .5) + .08)[:, None]
        r = np.hypot(x, y - .01)
        c = mix(c, K(66, 92, 116), smooth(.083, .081, r) * top)
        c = mix(c, GOLD, smooth(.001, -.001, moon_line(np.stack([x + .008, y - .01], 1), .060)) * top * smooth(.36, .48, fbm(p * 26, 8, 3) + .1))
        c = mix(c, WDR * (.8 + .4 * wv)[:, None], (z < -.030) * (z > -.047) * 1.0)
        ms = smooth(.50, .60, fbm(p * 11, 19, 3) + .1 * n[:, 2] - .16 * top)
        return mix(c, K(96, 140, 88) * (.62 + .6 * fbm(p * 60, 20, 2))[:, None], ms * .9)
    sculpt(st, 'platform', [('P', F, 10000, col, dict(e=.004, seed=5, grain=3, bump=.0009))], 2048, .008)
    for x in (-.13, .13):
        lantern(st, M, (x, -.05, -.082), .026, 'P')
    rng = np.random.default_rng(6)
    at = np.repeat(np.array([(-.12, -.11, -.03), (.02, -.115, -.03), (.14, -.10, -.03), (-.18, .02, -.03), (.18, .04, -.03)]), 5, 0)
    leaves(st, 'P', M['long'], at, rng.normal(size=(len(at), 3)) * [.5, .2, .1] + A(0, -.1, -1), np.tile(A(0, -1, .3), (len(at), 1)), .06, .018, rng.uniform(.2, 1, len(at)), 5, normal=np.tile(A(0, -.6, .8), (len(at), 1)))
    three(st, 'P', three_at(stage['platforms'], .185))


SROWS = [(6.9 + .40 * i, -1.62 + .26 * i) for i in range(7)]


def isle(x, y):
    """Islands round a lagoon: the shrine's hill behind, a willow bank left, a bamboo bank right."""
    q = np.stack([x, y, 0 * x], 1)
    n, f = fbm(q * .6, 4, 3) - .5, fbm(q * 2, 5, 3) - .5
    def bump(cx, cy, rx, ry, h, p=1.0):
        d = np.hypot((x - cx) / rx, (y - cy) / ry) + n * .5
        return h * smooth(1.15, .55, d) ** p
    base = WATER - .55
    h = np.maximum.reduce([bump(-.1, 10.4, 5.2, 3.5, 1.9), bump(-5.4, 7.1, 2.5, 2.1, 1.35), bump(5.6, 7.3, 2.6, 2.2, 1.45), bump(-8.8, 10.5, 3.2, 3, 2.6), bump(8.8, 10.8, 3.2, 3, 2.6)])
    h = base + h + .22 * f * smooth(.1, .8, h)
    return steps(x, y, h, SROWS, -13, 14, 9, .03, .06, back=2.2, slope=.0)


def shore(st, M, cr, stage):
    v = .062 if QUICK else .040
    F = land((-10.5, 4.6, -2.75), (10.5, 12.2, 1.1), v, isle, .07, 1.7, 3)

    def col(p, n):
        x, y, z = p.T
        a, r = np.degrees(np.arctan2(x, y)), np.hypot(x, y)
        w = fbm(p * 1.3, 6, 4)
        c = mix(K(104, 112, 116) * (.62 + .7 * fbm(p * [3, 3, 8], 7, 3))[:, None], EARTH, .5 * smooth(.42, .6, w))
        c = mix(c, K(78, 118, 82) * (.58 + .75 * fbm(p * 8, 8, 3))[:, None], smooth(.45, .85, n[:, 2] + .4 * (w - .5)))
        st_ = (a > -13.5) & (a < 14.5) & (r > 6.6) & (r < 11.6)
        sl = K(158, 164, 160) * (.70 + .5 * fbm(p * 5, 9, 4))[:, None]
        jt = np.minimum(np.mod(a / 3.4 + .5 * np.mod(np.floor((r - 6.84) / .40), 2), 1), 1 - np.mod(a / 3.4 + .5 * np.mod(np.floor((r - 6.84) / .40), 2), 1))
        sl = mix(sl, K(70, 82, 88), smooth(.035, .015, jt) * .9)
        c = mix(c, sl, st_ * smooth(.40, .50, fbm(p * 2.6, 11, 3) + .16))
        wet = smooth(WATER + .16, WATER + .02, z)
        return mix(c, c * .42 + K(8, 20, 26), wet)
    sculpt(st, 'shore', [('Shore', F, 85000, col, dict(e=.05, seed=3, crease=.6, bump=.005))], 4096, .10)
    for i, (r, z) in enumerate(SROWS):
        for a0, a1 in ((-12.4, -1.6), (2.2, 13.2)):                         # an aisle up the middle
            t = np.radians(np.linspace(a0, a1, 5))
            for p0, p1 in zip(t, t[1:]):
                cr.row(pol(r - .02, p0, z + .012), pol(r - .02, p1, z + .012), .160, full=.90)


def roof(k, o, a, hx, hy, z, h, col, ends=True):
    """A sweeping tiled roof: its eaves curling up at the corners."""
    k.at(o, a)
    n0 = len(k.h.a)
    f = lambda u, v: A(u * hx * (1 - .42 * (1 - v)), 0, 0)
    R, O = k.R, k.o
    m, q = 9, 5
    def P(side, i, j):                                                      # side 0 front, 1 right, 2 back, 3 left; i along, j up
        u, v = i / (m - 1) * 2 - 1, j / (q - 1)
        s = 1 - v * .92
        up = h * (v ** 1.45) + .26 * h * (np.abs(u) ** 3) * (1 - v) ** 2
        ridge = hx - hy if hx > hy else 0
        if side in (0, 2):
            x, y = u * (ridge + (hx - ridge) * s), -hy * s
            x, y = (x, y) if side == 0 else (-x, -y)
        else:
            x, y = ridge + (hx - ridge) * s, u * hy * s
            x, y = (x, y) if side == 1 else (-x, -y)
        return O + R @ A(x, y, z + up)
    for s in range(4):
        for i in range(m - 1):
            for j in range(q - 1):
                k.h.face([P(s, i, j), P(s, i + 1, j), P(s, i + 1, j + 1), P(s, i, j + 1)], np.asarray(col) * (1 + .07 * ((i + j) % 2)), 0, 'b')
        for i in range(m):                                                  # rolls of tile running down it
            pts = [P(s, i, j) + A(0, 0, .012) for j in range(q)]
            for a_, b_ in zip(pts, pts[1:]):
                k.h.tube(a_, b_, .020, .020, np.asarray(col) * 1.25, 'b', 5, .004)
        pts = [P(s, i, 0) - A(0, 0, .02) for i in range(m)]
        for a_, b_ in zip(pts, pts[1:]):
            k.h.tube(a_, b_, .028, .028, GOLD * .9, 'b', 6, .004)
    k.tag(n0, METAL, 0)
    rg = max(hx - hy, 0)
    k.box((0, 0, z + h * 1.02), (rg + .10, .05, .06), col * 1.15, STONE, 0, .02)
    for m_ in (-1, 1):
        k.tube((m_ * (rg + .10), 0, z + h), (m_ * (rg + .22), 0, z + h * 1.28), .035, GOLD, METAL, 6, r2=.012)
    k.at()


def shrine(st, M, cr, stage):
    k = Kit(3)
    z = SROWS[-1][1]
    o = A(.15, 10.75, z)
    k.at(o)
    k.box((0, 0, .06), (2.1, .95, .09), STONE_ * 1.05, STONE, 0, .02)
    k.planks(-2.0, 2.0, -.92, .5, .20, WD * 1.2, w=.12)
    for x in (-1.75, -1.05, -.38, .38, 1.05, 1.75):
        k.tube((x, -.70, .18), (x, -.70, 1.15), .055, WDR, WOOD, 10)
        k.tube((x, -.70, .16), (x, -.70, .24), .075, GOLD, METAL, 10)
    k.box((0, -.70, 1.12), (1.95, .05, .06), WDR, WOOD, 0)
    k.box((0, -.70, .98), (1.95, .03, .03), GOLD * .8, WOOD, 0)
    k.box((0, .15, .66), (1.75, .05, .48), WD * .8, WOOD, 2)
    for i in range(8):                                                      # paper doors, lit from inside
        x = -1.54 + i * .44
        if abs(x) < .3:
            continue
        card(st, 'Doors', M['lamp'], o + A(x, .092, .62), 0, .36, .72)
        for q in (-.09, .09):
            k.box((x + q, .085, .62), (.008, .012, .36), WD * .7, WOOD, 2)
        for q in (-.18, .0, .18):
            k.box((x, .085, .62 + q), (.18, .012, .008), WD * .7, WOOD, 0)
    k.at()
    roof(k, o, 0, 2.45, 1.35, 1.18, .72, ROOF)
    k.at(o)
    k.box((0, .1, 2.02), (1.15, .50, .30), WD, WOOD, 0)
    k.at()
    roof(k, o + A(0, .05, 0), 0, 1.65, .95, 2.28, .80, ROOF)
    cr.row(o + A(-1.95, -.93, .215), o + A(-.45, -.93, .215), .17, full=.9)
    cr.row(o + A(.45, -.93, .215), o + A(1.95, -.93, .215), .17, full=.9)
    sign(st, k, M, 0, o + A(0, -1.36, 1.46), 0, 1.0, WDR)
    for x in (-1.4, -.72, .72, 1.4):
        lantern(st, M, o + A(x, -.80, .84), .10)
    # the gate at the foot of the steps
    g = A(.05, 6.35, WATER)
    k.at(g)
    for x in (-.95, .95):
        k.tube((x, 0, -.5), (x * .95, 0, 1.75), .085, WDR, WOOD, 12, r2=.075)
        k.tube((x, 0, -.4), (x, 0, .18), .115, K(60, 64, 76), STONE, 12)
    k.box((0, 0, 1.40), (1.12, .055, .07), WDR, WOOD, 0)
    for i in range(9):
        x = -1.35 + i * .3375
        k.box((x, 0, 1.80 + .10 * abs(x / 1.35) ** 2.4), (.175, .10, .055), WDR * 1.06, WOOD, 0, vary=.01)
        k.box((x, 0, 1.88 + .11 * abs(x / 1.35) ** 2.4), (.180, .13, .035), ROOF * 1.1, WOOD, 0, vary=.01)
    k.box((0, 0, 1.60), (.10, .045, .14), GOLD, WOOD, 2)
    for i in range(12):                                                     # the twisted rope and its paper zigzags
        a, b = wire(A(-.86, -.10, 1.33), A(.86, -.10, 1.33), .10, 13)[i:i + 2]
        k.tube(a, b, .030, K(214, 190, 130), CLOTH, 7)
    for i in (2, 5, 8):
        p = g + wire(A(-.86, -.13, 1.33), A(.86, -.13, 1.33), .10, 13)[i + 1]
        for j in range(3):
            card(st, 'Paper', M['cloth1'], p + A(.03 * (-1) ** j, 0, -.06 - .07 * j), 0, .07, .075)
    k.at()
    # stone lamps up the aisle
    for r, z_, a in [(SROWS[i][0] + .1, SROWS[i][1], m) for i in (0, 3, 6) for m in (-.9, 1.5)]:
        k.at(pol(r, np.radians(a), z_))
        k.box((0, 0, .03), (.07, .07, .03), STONE_, STONE, 0)
        k.tube((0, 0, .05), (0, 0, .20), .030, STONE_, STONE, 8)
        k.box((0, 0, .22), (.06, .06, .02), STONE_, STONE, 0)
        k.slab([(-.085, -.085), (.085, -.085), (.085, .085), (-.085, .085)], .34, .42, STONE_, STONE, .01, top=.3)
        bulbs(st, 'StoneLamps', [M['lamp']], [pol(r, np.radians(a), z_ + .285)], .045, 1)
    k.at()
    st.group('shrine', [k.part('Shrine', 4)], 2048 if QUICK else 4096, voxel=.03)


def boat(k, cr, st, M, o, a, L=.95, folk=True, roofed=False):
    """A flat marsh boat, a lantern at its prow, people along its sides."""
    k.at(o, a)
    n = 8
    w = lambda t: .27 * (1 - np.abs(t) ** 3.2 * .75)
    e = lambda t: .10 + .16 * np.abs(t) ** 3
    T = np.linspace(-1, 1, n + 1)
    for t0, t1 in zip(T, T[1:]):
        for m in (-1, 1):
            k.beam((t0 * L, m * w(t0), e(t0)), (t1 * L, m * w(t1), e(t1)), .045, .15, WD * 1.05, WOOD, vary=.05)
            k.beam((t0 * L, m * w(t0) * 1.03, e(t0) + .085), (t1 * L, m * w(t1) * 1.03, e(t1) + .085), .07, .025, WDR, WOOD, vary=.03)
        k.box(((t0 + t1) / 2 * L, 0, .06 + .08 * abs((t0 + t1) / 2) ** 3), (L / n, w((t0 + t1) / 2), .02), WD, WOOD, 0)
    for t in (-1, 1):
        k.box((t * L, 0, .25), (.035, w(1) + .03, .10), WDR, WOOD, 1)
    R = rotz(a)
    k.tube((L * .96, 0, .28), (L * .96, 0, .92), .016, WD, WOOD, 6)
    k.tube((L * .96, 0, .90), (L * .80, 0, .93), .012, WD, WOOD, 6)
    lantern(st, M, A(*o) + R @ A(L * .80, 0, .77), .10)
    k.box((0, .02, .15), (L * .62, .10, .02), WD * 1.15, WOOD, 0)
    k.at()
    if folk:
        cr.row(A(*o) + R @ A(-L * .62, -.06, .175), A(*o) + R @ A(L * .62, -.06, .175), .165, full=.95)
        cr.row(A(*o) + R @ A(-L * .5, .16, .24), A(*o) + R @ A(L * .5, .16, .24), .175, full=.75)


def jetty(k, cr, x0, x1, y0, y1, z, back=True):
    """A boarded jetty on posts, people with their feet over its front edge."""
    k.at()
    k.planks(x0, x1, y0, y1, z, WD * 1.15, w=.12, along='y')
    for x in np.linspace(x0 + .08, x1 - .08, max(2, int((x1 - x0) / .8) + 1)):
        for y in (y0 + .08, y1 - .08):
            k.tube((x, y, WATER - .4), (x, y, z + (.10 if y > y0 + .2 else -.02)), .042, WD * .8, WOOD, 8)
    k.box(((x0 + x1) / 2, y0 + .06, z - .06), ((x1 - x0) / 2, .03, .035), WD * .85, WOOD, 0)
    cr.row((x0 + .05, y0 - .01, z + .008), (x1 - .05, y0 - .01, z + .008), .160, full=.92)
    if back:
        n = int((y1 - y0) / .42)
        for i in range(1, n):
            y = y0 + .10 + i * .40
            k.box(((x0 + x1) / 2, y + .06, z + .10 + .05 * i), ((x1 - x0) / 2 - .08, .065, .016), WD * 1.25, WOOD, 0)
            for x in (x0 + .16, (x0 + x1) / 2, x1 - .16):
                k.box((x, y + .06, z + .05 + .025 * i), (.025, .05, .05 + .025 * i), WD * .8, WOOD, 2)
            cr.row((x0 + .10, y, z + .118 + .05 * i), (x1 - .10, y, z + .118 + .05 * i), .160, full=.88)


def festival(st, M, cr, stage):
    k = Kit(5)
    rng = np.random.default_rng(5)
    g = lambda x, y: at_ground(isle, x, y)
    # jetties from both banks, stepping up behind
    jetty(k, cr, -5.7, -2.9, 4.75, 6.35, -1.55)
    jetty(k, cr, 3.0, 6.0, 4.85, 6.45, -1.50)
    jetty(k, cr, -8.6, -6.3, 5.3, 6.7, -1.30)
    jetty(k, cr, 6.6, 8.9, 5.5, 6.9, -1.25)
    # tea houses on the banks, their verandas full
    for ox, oy, a, s in ((-5.6, 7.9, -.42, 1), (5.75, 8.1, .42, 1)):
        z = max(g(ox, oy), -1.1) + .12
        o, R = A(ox, oy, z), rotz(a)
        k.at(o, a)
        k.box((0, -.05, .02), (1.40, .92, .06), WD, WOOD, 0)
        k.planks(-1.4, 1.4, -.97, .8, .10, WD * 1.2, w=.12)
        for x in (-1.25, -.45, .45, 1.25):
            k.tube((x, -.80, .1), (x, -.80, 1.05), .045, WDR, WOOD, 8)
            for y in (-.9, .6):
                k.tube((x, y, -.9), (x, y, .0), .05, WD * .8, WOOD, 7)
        k.box((0, .15, .58), (1.2, .04, .46), CREAM * .8, STONE, 0)
        for x in (-.85, -.28, .28, .85):
            card(st, 'Doors', M['lamp'], o + R @ A(x, .10, .56), a, .42, .66)
            for q in (-.07, .07):
                k.box((x + q, .098, .56), (.007, .012, .33), WD * .7, WOOD, 2)
            for q in (-.11, .11):
                k.box((x, .098, .56 + q), (.21, .012, .007), WD * .7, WOOD, 0)
        roof(k, o, a, 1.85, 1.25, 1.06, .78, K(88, 60, 70) if ox < 0 else ROOF)
        cr.row(o + R @ A(-1.35, -.98, .115), o + R @ A(1.35, -.98, .115), .165, full=.92)
        k.at(o, a)
        k.box((0, -.42, .19), (1.15, .07, .018), WD * 1.3, WOOD, 0)
        k.at()
        cr.row(o + R @ A(-1.1, -.48, .21), o + R @ A(1.1, -.48, .21), .165, full=.85)
        for x in (-.85, 0, .85):
            lantern(st, M, o + R @ A(x, -.98, .84), .085)
    sign(st, k, M, 3, (-4.3, 4.72, -1.86), 0, .66, WD)
    sign(st, k, M, 1, (4.5, 4.82, -1.82), 0, .70, WD)
    sign(st, k, M, 2, (-6.55, 6.95, .22), -.42, .52, WD)
    sign(st, k, M, 6, (6.75, 7.10, .24), .42, .52, WD)
    st.group('festival', [k.part('Festival', 4)], 2048 if QUICK else 4096, voxel=.03)
    # boats: drawn up on the lagoon, bobbing (movers)
    for i, (x, y, a) in enumerate(((-1.95, 4.85, .15), (2.0, 5.0, -.20), (-7.4, 4.3, .3), (7.3, 4.4, -.3))):
        b = Kit(20 + i)
        boat(b, cr, st, M, (x, y, WATER - .03), a)
        st.group(f'boat{i}', [b.part('Boats', 4)], 512, voxel=.02)
    # lanterns strung over the water, set afloat on it
    P = Kit(9)
    ends = [(-5.8, 4.8, -.30), (-2.85, 4.8, -.30), (2.95, 4.9, -.25), (6.05, 4.9, -.25), (-8.6, 5.35, -.1), (8.9, 5.55, -.05)]
    for x, y, z in ends:
        P.tube((x, y, WATER - .3), (x, y, z), .030, WDR, WOOD, 8)
        P.tube((x, y, z - .02), (x, y, z + .05), .042, GOLD, METAL, 8)
    st.group('posts', [P.part('Festival', 5)], 512, voxel=.03)
    for i, j, s in ((4, 0, .22), (0, 1, .24), (1, 2, .52), (2, 3, .24), (3, 5, .22)):
        a, b = A(*ends[i]), A(*ends[j])
        n = max(3, int(np.linalg.norm(b - a) / .52))
        W = wire(a, b, s, n * 3 + 1)
        cord(st, 'Lines', M['wire'], W, .008)
        for q in range(1, n * 3, 3):
            lantern(st, M, W[q] - A(0, 0, .105), .078)
    at = []
    while len(at) < 26:
        x, y = rng.uniform(-7.5, 7.5), rng.uniform(1.8, 6.2)
        if g(x, y) < WATER - .1 and abs(x) > .2 and not (4.6 < y and 2.7 < abs(x) < 9):
            at.append((x, y, WATER + .05))
    for x, y, z in at:
        lantern(st, M, (x, y, z), .055, 'Afloat')
        t = rng.uniform(0, 6)
        P_ = [A(x, y, WATER + .015)] + [A(x + .12 * np.sin(t + i * np.pi / 6) * (1 if i % 2 else .7), y + .12 * np.cos(t + i * np.pi / 6) * (1 if i % 2 else .7), WATER + .03) for i in range(12)]
        st.plain('Afloat', M['petal'], P_, [(0, 1 + (i + 1) % 12, 1 + i) for i in range(12)])


def green(st, M, cr, stage):
    rng = np.random.default_rng(12)
    g = lambda x, y: at_ground(isle, x, y)
    # the willow on the left bank: a leaning trunk, curtains of leaves
    F = Field((-1.9, -1.2, -.3), (1.9, 1.2, 3.6), .046 if QUICK else .030, far=.15)
    b = lambda s: rough(s, .05, 3.4, 5, 3)
    F.add(b(chain([(0, 0, -.3), (.10, 0, .8), (-.05, 0, 1.7), (.25, 0, 2.5)], [.42, .30, .27, .22])))
    B = [((.20, 0, 2.3), (1.0, -.3, 3.0)), ((-.05, 0, 1.8), (-1.0, -.35, 2.8)), ((.22, 0, 2.4), (.2, .5, 3.2)), ((0, 0, 1.6), (.8, -.6, 2.35))]
    for p, q in B:
        F.add(b(chain([p, (A(*p) + A(*q)) / 2 + A(0, 0, .14), q], [.17, .13, .07])), .08)
    for a in np.linspace(0, 6.28, 7)[:-1]:
        F.add(b(chain([(0, 0, .25), (.45 * np.sin(a), .45 * np.cos(a), .03), (.85 * np.sin(a), .85 * np.cos(a), -.2)], [.2, .13, .06])), .1)
    sculpt(st, 'willow', [('W', F, 12000, lambda p, n: mix(K(92, 84, 80) * (.52 + .85 * fbm(p * [9, 9, 1.8], 4, 4))[:, None], K(88, 126, 84) * (.6 + .7 * fbm(p * 14, 5, 3))[:, None], smooth(.5, .62, fbm(p * 2.2, 6, 3) + .15 * n[:, 2]) * .85), dict(e=.03, seed=3, bump=.005))], 1024, .05)
    base = lift(st, 'W')
    for x, y, s, fl in ((-3.75, 7.6, 1.15, False), (8.0, 8.9, 1.25, True), (-9.3, 7.7, 1.2, True)):
        z = g(x, y)
        stand(st, 'Willow', base, (x, y, z), 0, s, flip=fl)
        c = []
        for q in range(250):
            t = rng.uniform(0, 6.28)
            r = np.sqrt(rng.random()) * 1.45
            c.append((x + (r * np.cos(t) + (0 if fl else .1)) * s, y + r * np.sin(t) * .8 * s - .1, z + (3.25 - .38 * r ** 2 + rng.uniform(-.1, .15)) * s, r))
        for px, py, pz, r in c:
            l = rng.uniform(.8, 1.7) * (.6 + .4 * r) * s
            n = max(3, int(l / .20))
            P = np.stack([px + .05 * np.sin(np.arange(n) * .8 + px * 9), np.full(n, py), pz - np.arange(n) * l / n], 1)
            tone = np.clip(.25 + .28 * r + .28 * rng.random(n) + .15 * (np.arange(n) == 0), 0, .99)
            leaves(st, 'Willow', M['willow'], P, np.stack([rng.normal(size=n) * .30 + .10 * (px - x), np.zeros(n), -np.ones(n)], 1), np.tile(A(rng.normal() * .5, -1, .1), (n, 1)), (.30 * s) * rng.uniform(.8, 1.15, n), .075 * s, tone, 5, normal=np.tile(A((px - x) * .5, -.6, .6), (n, 1)), droop=.06)
    # bamboo, right
    k = Kit(8)
    for i in range(46):
        x, y = (rng.uniform(3.7, 5.0), rng.uniform(8.9, 10.0)) if i < 16 else (rng.uniform(6.9, 9.6), rng.uniform(9.4, 11.2)) if i < 32 else (rng.uniform(-8.2, -6.2), rng.uniform(9.2, 10.8))
        z, h, l = g(x, y), rng.uniform(2.6, 4.2), rng.uniform(-.35, .35)
        pts = [A(x + l * t ** 2, y, z + h * t) for t in np.linspace(0, 1, 7)]
        for a, b_ in zip(pts, pts[1:]):
            k.tube(a, b_ - (b_ - a) * .03, .038, K(112, 146, 92), WOOD, 6, bev=.006, vary=.14)
        for t in np.linspace(.42, 1, 6):
            p = A(x + l * t ** 2, y - .04, z + h * t)
            m = 7
            leaves(st, 'Bamboo', M['long'], np.tile(p, (m, 1)) + rng.normal(size=(m, 3)) * .10, rng.normal(size=(m, 3)) * [1, .3, .35] + A(0, -.1, -.35), np.tile(A(0, -1, .5), (m, 1)), .34, .075, rng.uniform(.2, .95, m), 5, normal=np.tile(A(0, -.5, .85), (m, 1)))
    st.group('bamboo', [k.part('BambooStems', 6)], 1024, voxel=.03)
    # pines behind the shrine
    for x, y, h in ((-3.3, 11.4, 3.6), (-4.6, 11.8, 4.4), (3.6, 11.5, 3.8), (4.8, 11.9, 4.6), (-2.4, 12.0, 3.0), (2.9, 12.0, 3.2)):
        z = g(x, y)
        for j, t in enumerate(np.linspace(.16, .97, 13)):
            r = 1.05 * (1 - t) + .10
            n = int(30 * (1 - t) + 10)
            a = rng.uniform(-1.9, 1.9, n)
            d = np.stack([np.sin(a), -np.cos(a), 0 * a], 1)
            leaves(st, 'Pines', M['pine'], np.tile(A(x, y, z + h * t), (n, 1)) + d * r * .25, d + A(0, 0, -.42), np.tile(A(0, -.6, 1), (n, 1)), r * rng.uniform(.75, 1.05, n), .34 * (1.1 - t * .6), np.clip(.25 + .5 * t + rng.normal(size=n) * .12 + .15 * d[:, 0], 0, .99), 4, normal=d + A(0, 0, .6), droop=.18)
    # reeds and bulrushes along every shore, lily pads on the water
    at, cat = [], []
    while len(at) < 330:
        x, y = rng.uniform(-9.8, 9.8), rng.uniform(3.6, 9.6)
        h = g(x, y)
        if WATER - .22 < h < WATER + .18 and not (abs(x) < 1.6 and y < 7.0):
            at.append((x, y, max(h, WATER - .05)))
    at = np.array(at)
    tufts(st, 'Reeds', M['blade'], 5, at, rng, 9, .62, .050, .30, (.05, .9))
    for x, y, z in at[::3]:
        h = rng.uniform(.45, .75)
        cord(st, 'Reeds', M['wire'], [A(x, y, z), A(x + .02, y, z + h * .5), A(x + .05, y, z + h)], .006)
        cord(st, 'Reeds', M['cat'], [A(x + .035, y, z + h * .78), A(x + .042, y, z + h * .86), A(x + .05, y, z + h * .95)], .022)
    land_ = np.array([(x, y, g(x, y)) for x, y in zip(rng.uniform(-9.6, 9.6, 700), rng.uniform(6, 12, 700))])
    a, r = np.degrees(np.arctan2(land_[:, 0], land_[:, 1])), np.hypot(land_[:, 0], land_[:, 1])
    land_ = land_[(land_[:, 2] > WATER + .2) & ~((a > -14.5) & (a < 15.5) & (r > 6.5))]
    tufts(st, 'Grass', M['blade'], 5, land_[:380], rng, 9, .24, .10, .8, (.05, .75))
    n = 0
    while n < 90:
        x, y = rng.uniform(-8, 8), rng.uniform(1.0, 6.8)
        if g(x, y) < WATER - .08:
            s = rng.uniform(.10, .24)
            t = rng.uniform(0, 6.28)
            e, f = A(np.cos(t), np.sin(t), 0) * s, A(-np.sin(t), np.cos(t), 0) * s
            c = A(x, y, WATER + .012 + .004 * rng.random())
            st.plain('Pads', M['pad'], [c - e - f, c + e - f, c + e + f, c - e + f], [(0, 1, 2, 3)], [[(0, 0), (1, 0), (1, 1), (0, 1)]])
            if rng.random() < .22:
                bulbs(st, 'Pads', [M['petal']], [c + A(0, 0, .045)], .05, .9)
            n += 1


def water(st, M, cr, stage):
    n = 24
    X, Y = np.linspace(-13, 13, n + 1), np.linspace(-5.5, 13, n + 1)
    a, b = np.meshgrid(X, Y)
    i = (np.arange(n)[:, None] * (n + 1) + np.arange(n)).ravel()
    st.add('Water', M['water'], np.stack([a.ravel(), b.ravel(), 0 * a.ravel() + WATER], 1), np.tile((0, 0, 1), (a.size, 1)), np.stack([a.ravel() / 3.2, b.ravel() / 3.2], 1), np.concatenate([np.stack([i, i + 1, i + n + 2], 1), np.stack([i, i + n + 2, i + n + 1], 1)]))


PARTS = [deck, platforms, shore, shrine, festival, green, water]
