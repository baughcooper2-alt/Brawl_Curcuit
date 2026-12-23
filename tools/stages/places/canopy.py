"""Canopy Outpost: a festival day in the treetops. Giant trees with platforms round them, log benches up the bank, a rope bridge,
waterfalls, the research dome; people sitting everywhere there's something to sit on."""
from kit import *  # noqa: F401,F403

BARK, PLANK, LOG, ROPE = K(112, 80, 58), K(168, 116, 68), K(134, 92, 58), K(196, 164, 108)
MOSS, ROCK, THATCH, TEAL = K(104, 148, 56), K(122, 118, 108), K(196, 156, 84), K(44, 104, 108)
GREENS = [K(26, 78, 48), K(40, 104, 50), K(64, 134, 54), K(100, 162, 58), K(152, 194, 76)]
FLOOR = -2.6


def materials(st, pic):
    M = {k: st.material('glow_' + k, c) for k, c in dict(lamp=(1.0, .80, .42), cyan=(.36, .96, .88), leafy=(.62, 1.0, .42), pane=(.44, .86, .84)).items()}
    M['signs'] = st.material('signs', maps=[pic('signs.jpg')])
    M['leaf'] = st.material('sway_leaf', maps=[leaf_sheet('broad', GREENS)], cut=True)
    M['frond'] = st.material('sway_frond', maps=[leaf_sheet('frond', [c * [1, 1.04, .9] for c in GREENS])], cut=True)
    M['long'] = st.material('sway_long', maps=[leaf_sheet('long', [c * [.92, 1, 1.05] for c in GREENS])], cut=True)
    M['wire'] = st.material('wire', K(92, 70, 48))
    for i, c in enumerate((K(226, 92, 58), K(246, 190, 70), K(72, 170, 160), K(240, 230, 206))):
        M[f'flag{i}'] = st.material(f'flag{i}', c)
    M['falls'] = st.material('falls', maps=[falling(K(112, 190, 206), K(244, 252, 252))])
    M['foam'] = st.material('foam', K(232, 246, 246))
    return M


def leaf_d(q, s, o=(0, 0)):
    """The outpost's sign: a leaf with its midrib."""
    p = (q - np.asarray(o, float)) / s
    p = np.stack([p[:, 0] * .8 + p[:, 1] * .6, -p[:, 0] * .6 + p[:, 1] * .8], 1)
    t = np.clip(p[:, 1] * .5 + .5, 0, 1)
    d = np.abs(p[:, 0]) - .56 * np.sin(np.pi * t ** .8) ** .8
    d = np.maximum(d, np.abs(p[:, 1]) - 1)
    vein = np.minimum(np.abs(p[:, 0]) - .035, np.maximum(np.abs(np.mod(p[:, 1] * 3 - np.abs(p[:, 0]) * 2.4, 1) - .5) - .09, np.abs(p[:, 0]) - .5 * np.sin(np.pi * t)) + .0)
    return np.maximum(d, -vein) * s


def deck(st, M, cr, stage):
    F = Field((-.92, -.48, -3.4), (.92, 1.02, .03), .0070 if QUICK else .0052)
    F.add(prism(octagon(.775, YF + .03, YB - .03, .14), -.075, -.004, .004))
    o = octagon(X0 - .034, YF + .034, YB - .034, .135)
    for a, b in zip(o, o[1:] + o[:1]):                                      # a rim of logs, lashed at the corners
        F.add(rod((*a, -.036), (*b, -.036), .037), .004)
    for a in o:
        F.add(rod((a[0], a[1], -.095), (a[0], a[1], -.012), .042, .042), .010)
    n = 11
    xs = np.linspace(-.765, .765, n + 1)
    for x in xs[1:-1]:                                                      # boards
        F.cut(prism([(x - .0032, -.4), (x + .0032, -.4), (x + .0032, .5), (x - .0032, .5)], -.0125, .05, .002), .002)
    for i in range(n):
        y = [-.12, .10, -.02, .20, -.20, .06][i % 6]
        F.cut(prism([(xs[i], y - .003), (xs[i + 1], y - .003), (xs[i + 1], y + .003), (xs[i], y + .003)], -.0115, .05, .002), .002)
    F.cut(Shape(lambda p: smax(np.abs(np.hypot(p[:, 0], p[:, 1] - .02) - .222) - .008, np.abs(p[:, 2]) - .012, .002).astype(np.float32), A(-.24, -.22, -.013), A(.24, .26, .013)), .002)
    for i, x in enumerate(np.linspace(-.66, .66, 8)):                       # beams across, underneath, their sawn ends showing
        F.add(rod((x, YF + .055, -.128), (x, YB - .055, -.128), .052), .004)
    for y in (YF + .13, YB - .13):
        F.add(rod((-.70, y, -.215), (.70, y, -.215), .050), .004)
    # the great trunk it's built on: rising from behind, spreading into boughs under the beams
    spine = [(.0, .62, -3.4), (.02, .60, -2.2), (-.02, .52, -1.2), (.0, .36, -.62), (.0, .10, -.30)]
    T = chain(spine, [.52, .36, .31, .30, .34])
    bark = lambda s, seed: rough(s, .020, 5.5, seed, 3, flat=lambda q: np.ones(len(q)))
    F.add(bark(T, 3), .05)
    for m, x, y, r in ((-1, .56, .04, .105), (1, .58, .04, .105), (-1, .34, .24, .085), (1, .32, .24, .085)):
        F.add(bark(chain([(m * .06, .46, -.95), (m * x * .55, .34, -.60), (m * x, y, -.235)], [.15, r * 1.15, r * .8]), 5), .06)
    for a in np.linspace(0, 2 * np.pi, 8)[:-1]:                             # roots
        F.add(bark(chain([(.0, .62, -2.7), (.42 * np.sin(a), .62 - .30 * np.cos(a), -3.1), (.80 * np.sin(a + .1), .62 - .38 * np.cos(a), -3.4)], [.30, .16, .09]), 7), .08)
    for x, r in ((-.36, .05), (.12, .042), (.44, .05)):                     # knots
        F.add(ell((x * .5, .36 - .24, -.70 - r), (r * 1.6, r, r * 1.4)), .04)

    def col(p, n):
        x, y, z = p.T
        ix = np.digitize(x, xs)
        var = np.array([.0, .10, -.08, .06, -.05, .09, -.10, .03, .07, -.06, .04, -.02, .05])[ix % 13]
        gr = fbm(np.stack([x * 60, y * 4 + ix * 3.1, z * 10], 1), 5, 3)
        c = PLANK * (1 + var)[:, None] * (.66 + .62 * gr)[:, None]
        r = np.hypot(x, y - .02)
        c = mix(c, K(70, 116, 72) * (.8 + .4 * gr)[:, None], smooth(.218, .212, r) * (z > -.02) * .92)
        c = mix(c, K(232, 196, 104), (np.abs(r - .222) < .010) * (z > -.02))
        c = mix(c, K(236, 212, 128), smooth(.0015, -.0015, leaf_d(np.stack([x, y - .02], 1), .150)) * (z > -.02))
        rim = (rim_d(p) > -.004) & (z > -.080)
        c = mix(c, LOG * 1.10 * (.74 + .5 * fbm(p * [9, 26, 40], 8, 3))[:, None], rim * 1.0)
        cor = np.min([np.hypot(x - a, y - b) for a, b in o], 0)
        c = mix(c, ROPE * (.80 + .28 * np.sin(z * 520 + x * 60))[:, None], (cor < .052) * (z > -.082))
        low = z < -.080
        g2 = fbm(p * [14, 30, 30], 12, 3)
        c = mix(c, LOG * (.60 + .60 * g2)[:, None], low * 1.0)
        end = low & (z > -.19) & (np.minimum(np.abs(y - YF - .003), np.abs(y - YB + .003)) < .012) & (np.abs(n[:, 1]) > .6)
        d = np.min([np.hypot(x - q, z + .128) for q in np.linspace(-.66, .66, 8)], 0)
        c = mix(c, K(214, 168, 106) * (.86 + .14 * np.sin(d * 420))[:, None], end * 1.0)
        tr = z < -.275
        bk = fbm(p * [26, 26, 3.4], 14, 4)
        c = mix(c, BARK * (.56 + .74 * bk)[:, None], tr * 1.0)
        ms = smooth(.50, .62, fbm(p * 4.5, 19, 3) + .16 * n[:, 2] - .10 * (z > -.02) - .05)
        c = mix(c, MOSS * (.70 + .5 * fbm(p * 40, 20, 2))[:, None], ms * np.where(z > -.02, rim * .9, .85))
        return c
    sculpt(st, 'deck', [('MainDeck', F, 60000, col, dict(e=.008, seed=2, grain=2.2, crease=.6, bump=.0012))], 4096, .016)
    rng = np.random.default_rng(4)
    # greenery under the rim, and vines let down from it
    at = [(x, y, -.085) for x in np.linspace(-.72, .72, 15) for y in (YF + .02,) if abs(x) > .16 and rng.random() < .75]
    at = np.array(at + [(m * .79, y, -.09) for m in (-1, 1) for y in np.linspace(-.15, .2, 5)])
    k = np.repeat(at, 5, 0)
    way = rng.normal(size=(len(k), 3)) * [.6, .25, .2] + A(0, -.25, -.75)
    leaves(st, 'MainDeck', M['leaf'], k, way, np.tile(A(0, -1, .5), (len(k), 1)), rng.uniform(.07, .12, len(k)), rng.uniform(.045, .07, len(k)), rng.uniform(.2, 1, len(k)), 5, normal=np.tile(A(0, -.6, .8), (len(k), 1)))
    for x, y, l in [(-.74, .22, .9), (-.60, .33, 1.3), (.70, .25, 1.1), (.52, .34, .7), (-.42, .33, .6), (.80, .1, .6), (-.80, .05, .75)]:
        P = np.stack([x + .02 * np.sin(np.linspace(0, 7, 12) + x * 9), np.full(12, y), -.10 - np.linspace(0, l, 12)], 1)
        cord(st, 'Vines', M['wire'], P, .006)
        q = np.repeat(P[1:], 3, 0)
        leaves(st, 'Vines', M['leaf'], q, rng.normal(size=(len(q), 3)) * [.8, .3, .2] + A(0, -.2, -.6), np.tile(A(0, -1, .4), (len(q), 1)), .075, .05, rng.uniform(.2, .95, len(q)), 5, normal=np.tile(A(0, -.6, .8), (len(q), 1)))
    for m in (-1, 1):                                                       # lamps hung from the beams
        for x in (.36, .66):
            bulbs(st, 'MainDeck', [M['lamp']], [(m * x, YF + .035, -.215)], .020)


def platforms(st, M, cr, stage):
    w = .186
    F = Field((-w - .06, -.18, -.16), (w + .06, .20, .02), .0036 if QUICK else .0026)
    o = octagon(w - .014, -.111, .131, .048)
    F.add(prism(octagon(w - .016, -.11, .13, .05), -.030, -.003, .003))
    for a, b in zip(o, o[1:] + o[:1]):
        F.add(rod((*a, -.0165), (*b, -.0165), .017), .003)
    for a in o:
        F.add(rod((a[0], a[1], -.034), (a[0], a[1], -.004), .0205, .0205), .004)
    xs = np.linspace(-w + .016, w - .016, 6)
    for x in xs[1:-1]:
        F.cut(prism([(x - .002, -.2), (x + .002, -.2), (x + .002, .2), (x - .002, .2)], -.0085, .03, .001), .001)
    for x in (-w * .55, w * .55):
        F.add(rod((x, -.112, -.045), (x, .132, -.045), .019), .003)
    F.add(rod((-w * .86, .01, -.058), (w * .86, .01, -.058), .020, .020), .004)

    def col(p, n):
        x, y, z = p.T
        ix = np.digitize(x, xs)
        g = fbm(np.stack([x * 70, y * 6 + ix * 3.1, z * 10], 1), 5, 3)
        c = PLANK * (1 + np.array([0, .10, -.08, .07, -.06, .08, 0])[ix % 7])[:, None] * (.68 + .60 * g)[:, None]
        c = mix(c, K(236, 212, 128), smooth(.001, -.001, leaf_d(np.stack([x, y - .01], 1), .058)) * (z > -.012))
        rim = poly2(o)(p[:, :2]) > -.017
        c = mix(c, LOG * 1.12 * (.74 + .5 * fbm(p * [14, 40, 60], 8, 3))[:, None], (rim | (z < -.028)) * 1.0)
        cor = np.min([np.hypot(x - a, y - b) for a, b in o], 0)
        c = mix(c, ROPE * (.80 + .28 * np.sin(z * 900 + x * 60))[:, None], (cor < .026) * 1.0)
        ms = smooth(.50, .62, fbm(p * 11, 19, 3) + .1 * n[:, 2] - .12 * (z > -.008))
        return mix(c, MOSS * (.7 + .5 * fbm(p * 60, 20, 2))[:, None], ms * .85 * (rim | (z < -.028)))
    sculpt(st, 'platform', [('P', F, 14000, col, dict(e=.005, seed=5, grain=3, bump=.0009))], 2048, .008)
    rng = np.random.default_rng(6)
    at = np.repeat(np.array([(x, -.125, -.03) for x in (-.15, -.10, .11, .155)] + [(m * w, y, -.03) for m in (-1, 1) for y in (-.03, .06)]), 4, 0)
    leaves(st, 'P', M['leaf'], at, rng.normal(size=(len(at), 3)) * [.7, .2, .2] + A(0, -.2, -.6), np.tile(A(0, -1, .5), (len(at), 1)), .050, .032, rng.uniform(.2, 1, len(at)), 5, normal=np.tile(A(0, -.6, .8), (len(at), 1)))
    three(st, 'P', three_at(stage['platforms'], .178))


def tree_field(r, h, seed, boughs, vox):
    """A giant of the forest: buttress roots, a twisting trunk, boughs. z 0 at the ground."""
    g = np.random.default_rng(seed)
    F = Field((-2.6, -2.0, -.05), (2.6, 2.0, h), vox, far=.16)
    pts = [A(.10 * np.sin(z * .9 + seed) * z * .35, .06 * np.cos(z * .8 + seed) * z * .3, z) for z in np.linspace(0, h * .96, 8)]
    rad = [r * (1.05 - .45 * i / 7) for i in range(8)]
    b = lambda s, k: rough(s, .055, 2.6, seed + k, 3)
    F.add(b(chain(pts, rad), 0))
    for a in np.linspace(0, 2 * np.pi, 9)[:-1] + g.uniform(0, 1):
        l = g.uniform(1.6, 2.4) * r
        d = A(np.sin(a), -np.cos(a), 0)
        F.add(b(chain([A(0, 0, 1.5 * r) + d * r * .6, d * l * .72 + A(0, 0, .45 * r), d * l * 1.15 + A(0, 0, -.02)], [r * .40, r * .30, r * .16]), 1), .20)
    for z, a, l, up in boughs:
        d = A(np.sin(a), -np.cos(a), 0)
        p = np.array([np.interp(z, [q[2] for q in pts], [q[i] for q in pts]) for i in range(3)])
        F.add(b(chain([p, p + d * l * .5 + A(0, 0, up * .35), p + d * l + A(0, 0, up)], [r * .46, r * .32, r * .18]), 2), .16)
    return F, pts


def bark_col(seed):
    def f(p, n):
        bk = fbm(p * [9, 9, 1.5], 14 + seed, 4)
        c = BARK * (.52 + .84 * bk)[:, None]
        c = mix(c, K(146, 112, 82), smooth(.60, .74, fbm(p * [16, 16, 2.4], 15 + seed, 3)) * .7)
        ms = smooth(.47, .60, fbm(p * 1.7, 19 + seed, 4) + .20 * n[:, 2] + .06 * smooth(1.6, 0, p[:, 2]) - .02)
        return mix(c, MOSS * (.62 + .62 * fbm(p * 18, 20 + seed, 3))[:, None], ms * .9)
    return f


def ring_deck(k, cr, M, st, o, r0, r1, z, a0, a1, seats=True, rail=True, roof=None, n=9, bench=True):
    """A boarded platform round a trunk at o, between angles a0..a1 (0: toward us), people along its edge."""
    k.at((o[0], o[1], 0))
    t = np.linspace(a0, a1, n + 1)
    p = lambda r, a, zz: A(r * np.sin(a), -r * np.cos(a), zz)
    for i in range(n):
        for j in range(4):
            a, b = t[i] + (t[i + 1] - t[i]) * (j + .06) / 4, t[i] + (t[i + 1] - t[i]) * (j + .94) / 4
            q = [p(r0, a, 0)[:2], p(r1 + k.rng.uniform(-.02, .03), a, 0)[:2], p(r1 + k.rng.uniform(-.02, .03), b, 0)[:2], p(r0, b, 0)[:2]]
            k.slab(q, z - .035, z + k.rng.uniform(-.006, 0), PLANK, WOOD, .006, ax=1, vary=.14)
        k.beam(p(r1 - .05, t[i], z - .07), p(r1 - .05, t[i + 1], z - .07), .06, .07, LOG)
        k.beam(p(r0 + .10, t[i], z - .07), p(r0 + .10, t[i + 1], z - .07), .05, .06, LOG)
    for a in t[::2]:
        k.beam(p(r1 - .08, a, z - .08), p(r0 * .55, a, z - .08 - (r1 - r0) * .95), .055, .065, LOG * .92, bev=.012)
    O = A(o[0], o[1], 0)
    if rail:
        k.rail([p(r1 - .30, a, z) for a in t], LOG * 1.1, .15, .011, .5) if False else None
    for a in t[1:-1:2] if seats else t:
        k.tube(p(r1 - .02, a, z), p(r1 - .02, a, z + .30), .014, LOG, WOOD, 6)
    if seats:
        for i in range(n):
            cr.row(O + p(r1, t[i], z + .005), O + p(r1, t[i + 1], z + .005), .155)
        if bench and r1 - r0 > .50:
            rb = r1 - .34
            for i in range(n):
                k.beam(p(rb + .02, t[i], z + .115), p(rb + .02, t[i + 1], z + .115), .085, .035, PLANK * 1.08)
                k.box(p(rb + .02, (t[i] + t[i + 1]) / 2, z + .05), (.03, .03, .05), LOG, WOOD, 2)
                cr.row(O + p(rb + .06, t[i], z + .14), O + p(rb + .06, t[i + 1], z + .14), .16, full=.85)


def thatch(k, o, r, z, h, a=0.0, n=10):
    """A thatched cone roof on posts, its straw in three skirts."""
    k.at((o[0], o[1], 0), a)
    for i, (s0, s1, z0, z1) in enumerate(((1.0, .60, 0, .42), (.70, .34, .34, .72), (.42, .05, .66, 1.05))):
        t = (np.arange(n) + .5 * (i % 2)) * 2 * np.pi / n
        P = [(r * s0 * np.cos(q), r * s0 * np.sin(q)) for q in t]
        k.slab(P, z + h * z0, z + h * z1, THATCH * (1 + .06 * i), WOOD, .02, top=s1 / s0, ax=2, vary=.02)


def hut(st, k, M, o, z, a, w=.42):
    """A little cabin with lit windows."""
    k.at((o[0], o[1], 0), a)
    for s in range(6):
        k.box((0, 0, z + .04 + s * .075), (w, w * .8, .036), PLANK * .86, WOOD, 0, .012, vary=.12)
    for x in (-1, 1):
        for y in (-1, 1):
            k.box((x * w, y * w * .8, z + .23), (.03, .03, .25), LOG, WOOD, 2)
    R = rotz(a)
    for x in (-.22, .0, .22):
        c = A(o[0], o[1], z + .27) + R @ A(x * w / .42, -w * .8 - .012, 0)
        card(st, 'Panes', M['lamp'], c, a, .13, .17)
        k.box((x * w / .42, -w * .8 - .010, z + .27), (.008, .012, .09), LOG, WOOD, 2)
        k.box((x * w / .42, -w * .8 - .010, z + .27), (.07, .012, .008), LOG, WOOD, 0)
    thatch(k, o, w * 1.75, z + .47, .75, a)


TREES = [(-3.75, 5.7, 0), (4.05, 6.3, 1), (-8.6, 7.6, 1), (9.0, 8.4, 0), (-1.75, 10.6, 1), (6.6, 11.2, 0)]


def trees(st, M, cr, stage):
    rng = np.random.default_rng(11)
    B = [(4.1, -1.9, 2.0, .9), (4.5, 1.5, 2.1, .8), (5.2, .3, 1.5, .8), (3.55, 2.2, 1.3, .5)], [(3.7, 1.8, 2.1, .7), (4.4, -1.4, 2.1, 1.0), (5.3, -.2, 1.5, .7), (4.9, 2.6, 1.6, .6)]
    base = []
    for i, r in enumerate((.60, .52)):
        F, pts = tree_field(r, 6.4, 3 + i * 6, B[i], .055 if QUICK else .036)
        sculpt(st, f'tree{i}', [('T', F, 26000, bark_col(i * 7), dict(e=.03, seed=i, crease=.7, bump=.006))], 2048, .06)
        base.append(lift(st, 'T'))
    for j, (x, y, i) in enumerate(TREES):
        s = 1.0 if j < 2 else 1.12
        stand(st, f'Tree{j}', base[i], (x, y, FLOOR), s=s, flip=j % 3 == 2)
        k = -1 if j % 3 == 2 else 1
        for z, a, l, up in B[i]:                                            # its crown: a cloud of leaves on every bough
            e = A(x + k * np.sin(a) * l * s, y - np.cos(a) * l * s, FLOOR + (z + up) * s)
            for q in range(5 if j < 2 else 3):
                c = e + rng.normal(size=3) * ([.62, .45, .30] if q else [.05, .05, .05]) + A(0, 0, .15)
                crown_of(st, f'Crown{j}', M['leaf'], 5, c, rng.uniform(.62, .95), rng, 120 if j < 2 else 80, .30 if j < 2 else .36, .62, shade=(0, 1) if j < 2 else (.0, .75))
        for q in range(4 if j < 2 else 3):                                  # and vines hanging out of it
            c = A(x + rng.choice([-1, 1]) * rng.uniform(.85, 1.9), y - rng.uniform(.6, 1.2), FLOOR + 4.7 * s)
            l = rng.uniform(.7, 1.9)
            P = np.stack([c[0] + .04 * np.sin(np.linspace(0, 6, 14) + q), np.full(14, c[1]), c[2] - np.linspace(0, l, 14)], 1)
            cord(st, 'Vines', M['wire'], P, .010)
            e = np.repeat(P[1:], 3, 0)
            leaves(st, 'Vines', M['leaf'], e, rng.normal(size=(len(e), 3)) * [.9, .3, .3] + A(0, -.2, -.5), np.tile(A(0, -1, .4), (len(e), 1)), .15, .10, rng.uniform(.15, .9, len(e)), 5, normal=np.tile(A(0, -.6, .8), (len(e), 1)))
    # the platforms round the two near ones
    k = Kit(2)
    L, R_ = TREES[0], TREES[1]
    ring_deck(k, cr, M, st, L, .52, 1.30, -.62, -1.35, 1.5)
    ring_deck(k, cr, M, st, L, .46, 1.12, .62, -1.1, 1.75)
    ring_deck(k, cr, M, st, R_, .48, 1.28, -.30, -1.55, 1.3)
    ring_deck(k, cr, M, st, R_, .42, 1.10, .92, -1.75, 1.0)
    hut(st, k, M, (L[0] - .72, L[1] + .10), .62, -.35, .34)
    hut(st, k, M, (R_[0] + .70, R_[1] + .12), .92, .35, .34)
    for j, z, a in ((2, .1, -.1), (3, .4, .1)):
        ring_deck(k, cr, M, st, TREES[j], .55, 1.45, z, -1.4, 1.4)
        ring_deck(k, cr, M, st, TREES[j], .50, 1.25, z + 1.25, -1.4, 1.4, bench=False)
    # a rope bridge between them, people sitting along it
    a, b = A(L[0] + 1.02, L[1] - .45, .62), A(R_[0] - 1.02, R_[1] - .30, .92)
    P = wire(a, b, .34, 48)
    k.at()
    d = norm((b - a) * [1, 1, 0])
    s = A(-d[1], d[0], 0)
    for i in range(47):
        m = (P[i] + P[i + 1]) / 2
        k.beam(m - s * .17, m + s * .17, .082, .024, PLANK, vary=.15)
    for m in (-1, 1):
        cord(st, 'Bridge', M['wire'], P + s * m * .16 - A(0, 0, .02), .011)
        if m > 0:
            cord(st, 'Bridge', M['wire'], P + s * .16 + A(0, 0, .22), .011)
            for i in range(0, 48, 3):
                cord(st, 'Bridge', M['wire'], [P[i] + s * .16, P[i] + s * .16 + A(0, 0, .11), P[i] + s * .16 + A(0, 0, .22)], .006)
    for i in range(3, 44, 1):
        if cr.rng.random() < .42:
            cr.seat((P[i] + P[i + 1]) / 2 - s * .17)
    # a ladder up each trunk, signs
    for o, z0, z1 in ((L, -.62, .62), (R_, -.30, .92)):
        k.at((o[0] + (.40 if o is L else -.40), o[1] - .72, 0))
        for m in (-1, 1):
            k.tube((m * .09, 0, z0), (m * .09, .12, z1 + .1), .016, LOG, WOOD, 6)
        for z in np.arange(z0 + .1, z1, .13):
            k.tube((-.10, .12 * (z - z0) / (z1 - z0), z), (.10, .12 * (z - z0) / (z1 - z0), z), .012, LOG * 1.1, WOOD, 6)
    sign(st, k, M, 0, (L[0] + .10, L[1] - 1.20, -.98), -.35, .95, LOG)
    sign(st, k, M, 1, (R_[0] - .05, R_[1] - 1.18, -.66), .35, .95, LOG)
    sign(st, k, M, 3, (L[0] + .2, L[1] - 1.02, .30), -.3, .62, LOG)
    sign(st, k, M, 7, (R_[0] - .15, R_[1] - 1.0, .60), .3, .62, LOG)
    st.group('treehouse', [k.part('Treehouses', 3)], 2048 if QUICK else 4096, voxel=.03)
    for a, b, s in (((L[0] + .9, L[1] - .8, 1.35), (R_[0] - .9, R_[1] - .8, 1.75), .55), ((L[0] - 1.0, L[1] - .7, .35), (TREES[2][0] + 1.2, TREES[2][1] - .9, 1.2), .4), ((R_[0] + 1.0, R_[1] - .7, .6), (TREES[3][0] - 1.2, TREES[3][1] - .9, 1.5), .4)):
        festoon(st, a, b, M['wire'], [M['lamp']], s, .20, .030)
    bunting(st, (L[0] + 1.1, L[1] - .9, -.05), (R_[0] - 1.1, R_[1] - .9, .25), M['wire'], [M[f'flag{i}'] for i in range(4)], .42, .20, .15)


ROWS = [(6.55 + .40 * i, -1.72 + .27 * i) for i in range(7)]


def hill(x, y):
    """The bank: natural ground, seven steps cut in it in the middle, the falls' gully at the right."""
    r, a = np.hypot(x, y), np.degrees(np.arctan2(x, y))
    q = np.stack([x, y, 0 * x], 1)
    nat = FLOOR + 1.05 * smooth(5.4, 7.4, r) + .42 * np.maximum(0, r - 7.2) + .9 * (fbm(q * .55, 4, 3) - .5) + .30 * (fbm(q * 2.0, 5, 3) - .5)
    nat = nat + 1.0 * smooth(8.6, 9.6, y) * smooth(2.0, 4.5, np.abs(x - 1.9) + 2.0)
    w = .10 * (fbm(q * 1.4, 9, 2) - .5) * 2
    st_ = np.full(len(x), ROWS[0][1] - .27)
    for rr, z in ROWS:
        st_ = np.where(r + w > rr - .10, z, st_)
    st_ = np.where(r > ROWS[-1][0] + .55, ROWS[-1][1] + .55 * (r - ROWS[-1][0] - .55), st_)
    k = smooth(-27, -23, a) * smooth(8.5, 6, a) * smooth(6.1, 6.4, r)
    h = nat * (1 - k) + st_ * k
    g = smooth(1.05, .55, np.abs(x - 2.05 - .12 * np.sin(y * 2)))            # the gully
    pool = np.where(y > 8.55, 1.10 + .06 * (y - 8.5), FLOOR - .15 + .0 * y)
    h = h * (1 - g) + pool * g
    return h


def bank(st, M, cr, stage):
    v = .062 if QUICK else .040
    F = land((-10.5, 4.6, -2.75), (10.5, 12.0, 3.0), v, hill, .10, 1.5, 3, ridge=True)

    def col(p, n):
        up = n[:, 2]
        w = fbm(p * 1.3, 6, 4)
        c = mix(ROCK * (.72 + .5 * fbm(p * [3, 3, 9], 7, 3))[:, None], K(120, 88, 60), .55 * smooth(.40, .62, w))
        g = MOSS * (.60 + .75 * fbm(p * 7, 8, 3))[:, None]
        c = mix(c, g, smooth(.35, .75, up + .5 * (w - .5)))
        path = smooth(.80, .95, up) * smooth(.52, .60, fbm(p * 1.9 + 3, 9, 3)) * (np.abs(np.degrees(np.arctan2(p[:, 0], p[:, 1])) + 9) < 17)
        c = mix(c, K(176, 138, 92) * (.7 + .5 * w)[:, None], path * .8)
        return c * (.72 + .28 * smooth(-2.6, -1.2, p[:, 2]))[:, None]
    sculpt(st, 'bank', [('Bank', F, 90000, col, dict(e=.05, seed=3, crease=.6, bump=.006))], 4096, .10)
    # log benches along the steps
    k = Kit(5)
    rng = np.random.default_rng(3)
    for i, (r, z) in enumerate(ROWS):
        for a0, a1 in ((-24.0, -13.6), (-12.2, -2.8), (-1.4, 5.4)):
            a0, a1 = np.radians([a0 + rng.uniform(-.6, .6), a1 + rng.uniform(-.6, .6)])
            n = 3
            t = np.linspace(a0, a1, n + 1)
            for q in range(n):
                p0, p1 = pol(r + .02, t[q], z + .05), pol(r + .02, t[q + 1], z + .05)
                k.tube(p0, p1, .068, LOG if (i + q) % 3 else BARK * 1.1, WOOD, 9, bev=.012, vary=.12)
                cr.row(pol(r - .025, t[q], z + .112), pol(r - .025, t[q + 1], z + .112), .158, full=.92)
    # rocks and ferns about, and the small people-sized things: baskets, a drinks stall
    k.at((-4.9, 5.0, 0), -.75)
    k.box((0, 0, -1.72), (.55, .22, .16), PLANK, WOOD, 0)
    for x in (-.5, .5):
        k.box((x, 0, -1.40), (.025, .025, .55), LOG, WOOD, 2)
    for i in range(6):
        k.box((-.5 + i * .2, 0, -.86), (.10, .36, .016), (K(226, 92, 58), K(240, 230, 206))[i % 2], CLOTH, 1, R=np.array([[1, 0, 0], [0, .96, .28], [0, -.28, .96]]), vary=0)
    sign(st, k, M, 2, (-4.78, 4.72, -1.72), -.75, .62, LOG)
    sign(st, k, M, 6, (1.02, 6.0, -1.55), .10, .55, LOG, posts=.55)
    st.group('benches', [k.part('Benches', 6)], 2048, voxel=.03)
    pts = []
    while len(pts) < 520:
        x, y = rng.uniform(-9.5, 9.5), rng.uniform(5.0, 11)
        a, r = np.degrees(np.arctan2(x, y)), np.hypot(x, y)
        if -26 < a < 7.5 and 6.3 < r < 9.3 or abs(x - 2.05) < .9:
            continue
        pts.append((x, y, float(hill(np.array([x]), np.array([y]))[0]) + .0))
    pts = np.array(pts)
    tufts(st, 'Ferns', M['frond'], 5, pts[:300], rng, 10, .36, .30, .95, (.0, .80))
    tufts(st, 'Ferns', M['long'], 5, pts[300:], rng, 9, .42, .34, .75, (.0, .75))
    e = np.array([(*pol(r + .22, np.radians(a), z + .0),) for r, z in ROWS for a in (-24.6, -12.9, -2.1, 6.2)])
    tufts(st, 'Ferns', M['frond'], 5, e, rng, 7, .22, .32, .9, (.3, 1))
    for x, y in ((-5.9, 6.6), (6.1, 7.2), (-2.6, 9.9), (4.2, 9.6), (-7.0, 9.6), (.6, 10.2), (8.0, 10.4), (3.5, 10.8), (-4.6, 10.6)):         # bushes
        z = float(hill(np.array([x]), np.array([y]))[0])
        for q in range(3):
            crown_of(st, 'Bushes', M['leaf'] if q else M['long'], 5, (x + rng.uniform(-.7, .7), y + rng.uniform(-.2, .3), z + rng.uniform(.1, .45)), rng.uniform(.45, .75), rng, 90, .32, .60, lo=-.1, shade=(0, .9))


def falls(st, M, cr, stage):
    pour(st, 'Falls', M['falls'], 1.45, 2.65, 8.42, 1.26, FLOOR, n=14, seed=1)
    pour(st, 'Falls', M['falls'], 1.75, 2.30, 8.20, .62, FLOOR, lip=.05, n=8, seed=3)
    rng = np.random.default_rng(2)
    puffs(st, 'Foam', M['foam'], [(2.05 + rng.uniform(-.95, .95), 8.12 + rng.uniform(-.25, .2), FLOOR + .05) for _ in range(34)], .15, rng, .7)
    k = Kit(8)                                                              # the research dome on its rock, over the falls' right side
    o = A(6.15, 8.6, 0)
    z0 = float(hill(np.array([o[0]]), np.array([o[1] - .6]))[0]) - .15
    F = Field((-1.7, -1.7, -1.2), (1.7, .9, 1.75), .034 if QUICK else .022, far=.09)
    F.add(disc((0, 0, -.45), 1.36, .70, .04))
    F.add(disc((0, 0, .27), 1.42, .06, .02))
    F.add(ell((0, 0, .28), (1.22, 1.22, 1.16)))
    F.keep(lambda p: (-1.18 - p[:, 2]).astype(np.float32))
    for a in np.radians([-72, -36, 0, 36, 72]):
        d = A(np.sin(a), -np.cos(a), 0)
        F.add(chain([d * 1.26 + A(0, 0, .28), d * 1.05 + A(0, 0, .95), d * .55 + A(0, 0, 1.36), A(0, 0, 1.47)], [.055, .05, .045, .06]), .01)
        F.add(rod(d * 1.38 + A(0, 0, -1.1), d * 1.38 + A(0, 0, .22), .075), .015)
    F.add(Shape(lambda p: (np.maximum(np.abs(np.hypot(np.hypot(p[:, 0], p[:, 1]) - 1.03, p[:, 2] - .92)) - .045, -1.0)).astype(np.float32), A(-1.1, -1.1, .85), A(1.1, 1.1, 1.0)), .01)
    F.add(disc((0, 0, 1.50), .30, .06, .015))
    F.cut(prism([(-.32, -1.4), (.32, -1.4), (.32, -.42), (.20, -.26), (-.20, -.26), (-.32, -.42)], -1.6, -1.22, .02, axes=(0, 2, 1)), .01)

    def col(p, n):
        r = np.linalg.norm(p - A(0, 0, .28), axis=1)
        c = np.broadcast_to(K(96, 124, 118), p.shape)
        a = np.degrees(np.arctan2(p[:, 0], -p[:, 1]))
        rib = np.abs(np.mod(a + 18, 36) - 18) * np.hypot(p[:, 0], p[:, 1]) < 3.4
        gl = (p[:, 2] > .34) & (p[:, 2] < 1.42) & ~rib & (np.abs(p[:, 2] - .92) > .055)
        c = mix(c, K(196, 148, 66), (rib | (np.abs(p[:, 2] - .27) < .07) | (np.abs(p[:, 2] - .92) < .055)) * (p[:, 2] > .15))
        c = mix(c, K(52, 122, 132) + K(60, 90, 80) * smooth(.3, 1.4, p[:, 2])[:, None] * .6, gl * 1.0)
        ms = smooth(.54, .64, fbm(p * 2.2, 5, 4) + .12 * n[:, 2] + .08 * (p[:, 2] < .2) - .08 * gl)
        return mix(c, MOSS * (.7 + .5 * fbm(p * 20, 6, 2))[:, None], ms * .85)
    sculpt(st, 'dome', [('Dome', F, 26000, col, dict(e=.02, seed=9, bump=.003))], 2048, .05)
    base = lift(st, 'Dome')
    stand(st, 'Dome', base, o + A(0, 0, z0 + .9), .62)
    k.at(o + A(0, 0, z0 + .9), .62)
    for i in range(3):                                                      # steps before its door, people on them
        k.box((0, -1.72 - .30 * i, -.46 - .22 * i), (1.15 + .20 * i, .17, .11), ROCK * 1.05, STONE, 0, .02)
        R = rotz(.62)
        cr.row(o + A(0, 0, z0 + .9) + R @ A(-1.1 - .2 * i, -1.88 - .30 * i, -.345 - .22 * i), o + A(0, 0, z0 + .9) + R @ A(1.1 + .2 * i, -1.88 - .30 * i, -.345 - .22 * i), .165, full=.85)
    a = rotz(.62)
    card(st, 'Panes', M['cyan'], o + A(0, 0, z0 + .9) + a @ A(0, -1.215, -.80), .62, .56, .62)
    sign(st, k, M, 4, o + A(0, 0, z0 + .9) + a @ A(0, -1.46, -.02), .62, .60, K(60, 92, 96), kind=METAL)
    # its dish, turning
    H_ = Kit(9)
    H_.at((0, 0, 0))
    H_.tube((0, 0, 0), (0, 0, .34), .05, K(196, 148, 66))
    n, n0 = 14, len(H_.h.a)
    d = norm(A(.25, -.8, .5))
    Rf = frame(d, (1, 0, 0))
    for i in range(3):
        r0, r1 = .10 + .17 * i, .10 + .17 * (i + 1)
        t = np.arange(n) * 2 * np.pi / n
        for q in range(n):
            w = [A(0, .06, .36) + Rf @ A(r * np.cos(s), r * np.sin(s), .55 * r * r) for r, s in ((r0, t[q]), (r1, t[q]), (r1, t[(q + 1) % n]), (r0, t[(q + 1) % n]))]
            H_.h.face(w, K(214, 208, 190) if (q + i) % 5 else K(180, 128, 72), 0, 'b')
    H_.tag(n0, METAL, 0)
    H_.tube(A(0, .06, .36), A(0, .06, .36) + d * .52, .014, K(120, 116, 108))
    st.group('dish', [k.part('DomeSteps', 4), H_.part('D', 4)], 1024, voxel=.03)
    stand(st, 'Dish', lift(st, 'D'), o + A(0, 0, z0 + 2.42))
    print('dish turns about', o, flush=True)


def ground(st, M, cr, stage):
    def river(x, y):
        """How far from the stream's middle: from the pool, past the stage's left, away."""
        c = np.interp(y, [-4, 0, 2.5, 5, 7, 8.4], [-3.2, -1.9, -.6, 1.2, 2.0, 2.05])
        return np.abs(x - c) - np.interp(y, [-4, 3, 6, 7.4, 8.4], [1.2, .8, .7, 1.15, 1.1])

    def paint(p):
        x, y = p.T
        q = np.stack([x, y, 0 * x], 1)
        w, f, g = fbm(q * .9, 3, 4), fbm(q * 5, 5, 3), fbm(q * 22, 6, 2)
        c = mix(K(62, 96, 44) * (.62 + .7 * f)[:, None], K(112, 84, 54) * (.6 + .7 * f)[:, None], smooth(.48, .62, w))
        c = mix(c, K(118, 158, 62), smooth(.60, .72, f) * .6)
        c = mix(c, K(196, 178, 96), smooth(.71, .76, g) * .5)               # fallen leaves, flecks of sun
        d = river(x, y) + .25 * (fbm(q * 2.4, 8, 3) - .5)
        c = mix(c, K(150, 136, 104) * (.6 + .7 * g)[:, None], smooth(.22, .06, d))
        wat = mix(np.broadcast_to(K(64, 150, 160), c.shape), K(24, 92, 116), smooth(.0, -.7, d))
        rp = fbm(np.stack([x * 6, y * 2.4, 0 * x], 1) + [0, 0, 3], 9, 3)
        wat = mix(wat, K(214, 242, 240), smooth(.60, .68, rp) * .55)
        wat = mix(wat, K(236, 250, 250), smooth(-.10, .0, d + .10 * (g - .5)) * .7)
        c = mix(c, wat, smooth(.02, -.02, d))
        sh = np.exp(-((x / 1.5) ** 2 + ((y - .4) / 1.2) ** 2))
        return c * (1 - .45 * sh)[:, None] * (.86 + .2 * smooth(-3, 6, y))[:, None], .02 * (f - .5) * (d > 0), np.where(d > 0, .9, .25)
    sheet(st, 'ground', 'Ground', paint, -11, 11, -4.5, 9.2, FLOOR, 4096, h=.62)
    rng = np.random.default_rng(9)
    pts = [(x, y, FLOOR) for x, y in zip(rng.uniform(-8, 8, 260), rng.uniform(1.2, 6.2, 260)) if river(np.array([x]), np.array([y]))[0] > .2 and not (abs(x) < 1.6 and y < 1.8)]
    tufts(st, 'Ferns', M['frond'], 5, pts, rng, 9, .36, .30, .95, (.0, .72))


PARTS = [deck, platforms, trees, bank, falls, ground]
