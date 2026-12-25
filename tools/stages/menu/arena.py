"""The arena behind the menus: the league's bowl of stands at a size to stand in, its court, the gates, the fighters' podium,
the passage out to their rooms. Hundreds of game units, x right, y away from the title camera, z up from the floor."""
import os
import sys

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path[:0] = [os.path.join(HERE, '../arena'), os.path.join(HERE, '../places')]
import bowl  # noqa: E402
import kit  # noqa: E402
from deck import BRASS, CYAN, DARK, GOLD, NAVY, OX, SLATE, STEEL, bolt_d  # noqa: E402,F401
from kit import *  # noqa: E402,F401,F403

SIZE = .35                       # the menu bowl against the stage's: its fans are fighter sized here
MET = .1371                      # a metre


def shrink(st, f=SIZE):
    """What the stage's own code built (floor at bowl.FLOOR) brought to the menu's size, its floor at 0."""
    for ps in st.meshes.values():
        ps[:] = [(m, (v + np.float32([0, 0, -bowl.FLOOR])) * np.float32(f), n, u, t) for m, v, n, u, t in ps]
    out = {}                                                                # four slices to a part: fewer parts to draw
    for k, ps in st.meshes.items():
        if k.startswith('Stand'):
            k = f'Stand{(int(k[5:]) + 6) // 4}'
        elif k.startswith('Crowd_'):
            _, i, c = k.split('_')
            k = f'Crowd_{(int(i) + 3) // 2}_{c}'
        out.setdefault(k, []).extend(ps)
    st.meshes = out


def court(p):
    """The floor, by place: colour, height, roughness. The stage's field at the menu's size, finer up close."""
    q2 = p / SIZE
    x, y = q2[:, 0], q2[:, 1]
    r, a = np.hypot(x, y), np.arctan2(x, y)
    q = np.stack([x, y, 0 * x], 1)
    w, f, g = fbm(q * 2.4, 3, 3), fbm(q * 13, 5, 3), fbm(q * 46, 6, 2)
    gr = fbm(np.stack([x * 52, y * 6, 0 * x], 1), 7, 3)
    bw = .125
    by = np.floor(x / bw)
    s = noise(np.stack([by * 7.3, 0 * x, 0 * x], 1), 2)
    end = np.abs(np.mod(y + s * 1.4, 1.4) - .7) > .6965
    ex = .5 - np.abs(np.mod(x / bw, 1) - .5)
    seam = (ex < .020) | end
    idb = noise(np.stack([by * 5.1, np.floor((y + s * 1.4) / 1.4) * 3.7, 0 * x], 1), 12)
    wood = K(118, 82, 62) * (.80 + .30 * idb + .34 * (gr - .5) + .10 * (g - .5))[:, None]
    wood = mix(wood, np.clip(wood * 1.35 + .04, 0, 1), smooth(.060, .026, ex) * smooth(.42, .62, f) * .5)
    wood = mix(wood, wood * .36, seam * .9)
    pl = .52
    gx, gy = np.mod(x / pl, 1), np.mod(y / pl, 1)
    pid = noise(np.stack([np.floor(x / pl) * 3.1, np.floor(y / pl) * 4.7, 0 * x], 1), 21)
    ps = (np.abs(gx - .5) > .489) | (np.abs(gy - .5) > .489)
    steel = K(60, 66, 100) * (.86 + .26 * pid + .14 * (f - .5) + .10 * (g - .5))[:, None]
    steel = mix(steel, K(20, 22, 40), ps * .85)
    bolt = np.hypot(np.minimum(gx, 1 - gx) - .06, np.minimum(gy, 1 - gy) - .06) < .016
    steel = mix(steel, K(120, 122, 140), bolt * .8)
    c = mix(wood, steel, smooth(2.348, 2.352, r))
    lane = (r > 3.70) & (r < 4.80)
    red = K(132, 52, 44) * (.84 + .30 * w + .16 * (f - .5))[:, None]
    c = np.where(lane[:, None], red, c)
    rub = smooth(.62, .44, .72 * fbm(q * 5.5, 31, 3) + .28 * gr)            # how much of the paint is still there
    ln = lambda d, t: smooth(t + .004, t - .004, np.abs(d))
    for R in (3.70, 4.066, 4.433, 4.80):
        c = mix(c, K(222, 214, 200), ln(r - R, .022) * (.45 + .5 * rub))
    pt = (.88 + .24 * w + .18 * (gr - .5))[:, None] * (1 - .55 * seam)[:, None]
    c = mix(c, K(58, 80, 146) * pt, smooth(1.33, 1.325, r) * (.66 + .30 * rub))
    c = mix(c, K(214, 162, 72) * pt, ln(r - 1.33, .040) * (.55 + .42 * rub))
    c = mix(c, K(214, 162, 72) * pt, ln(r - 1.20, .010) * (.45 + .42 * rub))
    c = mix(c, K(214, 162, 72) * pt, smooth(.005, -.005, bolt_d(q[:, :2], .86)) * (.62 + .36 * rub))
    ring = np.abs(r - 2.35) < .055
    c = np.where(ring[:, None], K(188, 136, 58) * (.85 + .3 * w)[:, None], c)
    tick = (np.abs(np.mod(a / np.radians(10) + .5, 1) - .5) < .035) & (r > 2.60) & (r < 3.42)
    c = mix(c, K(196, 146, 66), tick * (.35 + .5 * rub))
    c = c * (.82 + .32 * w)[:, None]
    c = mix(c, c * .6, .6 * smooth(.50, .30, fbm(q * 1.3 + 4, 41, 4)))
    for i in range(26):
        h = np.random.default_rng(i)
        cx, cy, R = h.uniform(-3, 3), h.uniform(-3, 3), h.uniform(.3, 1.8)
        t, a0 = np.arctan2(y - cy, x - cx), h.uniform(-3, 3)
        d = np.abs(np.hypot(x - cx, y - cy) - R)
        c = mix(c, c * .62, smooth(.022, .006, d) * (np.abs(np.mod(t - a0 + np.pi, 2 * np.pi) - np.pi) < h.uniform(.1, .45)) * (.3 + .6 * f))
    c = mix(c, c * .42, smooth(4.6, 5.12, r) * .8)
    for k in (-3, 3):                                                       # light out of the gates
        u, v = bowl.pol(4.75, k * bowl.W)
        c = c + (.32 * np.exp(-((x - u) ** 2 + (y - v) ** 2) / .20))[:, None] * A(1, .55, .22)
    hh = (-.004 * np.where(r < 2.35, seam, ps) + .003 * bolt * (r > 2.35) + .0012 * (gr - .5) * (r < 2.35)) * SIZE
    return np.clip(c, 0, 1), hh, np.clip(np.where(r < 2.35, .40, .55) + .25 * (w - .5) + .2 * (f - .5), .2, .95)


def floors(st, M, quick):
    kit.QUICK = quick
    R = 5.3 * SIZE
    a, b = .66, .74
    sheet(st, 'court', 'Field', court, -a, a, -b, a, 0, n=4096, h=1.0606, gx=4, gy=4)
    # the rest of it, a hole left where the court lies
    n = 1024 if quick else 2048
    m = floor_map(st, n, R)
    for k, (x0, x1, y0, y1) in enumerate(((-R, R, a, R), (-R, R, -R, -b), (-R, -a, -b, a), (a, R, -b, a))):
        V = [(x0, y0, 0), (x1, y0, 0), (x1, y1, 0), (x0, y1, 0)]
        st.add('FieldFar', m, V, [(0, 0, 1)] * 4, [((x + R) / (2 * R), (y + R) / (2 * R)) for x, y, _ in V], [(0, 1, 2), (0, 2, 3)])
    V, F, n = [], [], 96                                                    # a thin lit ring in the floor
    for i in range(n):
        a0, a1 = 2 * np.pi * i / n, 2 * np.pi * (i + .82) / n
        k = len(V)
        V += [(*(bowl.pol(r, t) * SIZE), .0015) for r, t in ((2.475, a0), (2.475, a1), (2.500, a1), (2.500, a0))]
        F.append((k, k + 3, k + 2, k + 1))
    st.plain('FieldRing', M['cyan'], V, F)


def floor_map(st, n, R):
    X = -R + (np.arange(n) + .5) / n * 2 * R
    C, Q = [], []
    for yy in np.array_split(-X, 16):
        gx, gy = np.meshgrid(X, yy)
        c, _, r = court(np.stack([gx.ravel(), gy.ravel()], 1).astype(float))
        C.append(c.reshape(len(yy), n, 3)); Q.append(r.reshape(len(yy), n))
    C, Q = np.concatenate(C), np.concatenate(Q)
    flat = np.broadcast_to(A(.5, .5, 1), (8, 8, 3))
    return st.material('floor_far', maps=[jpeg(C, 88), jpeg(flat), jpeg(np.stack([np.ones_like(Q), Q, np.full_like(Q, .1)], 2)[::4, ::4], 85)])


# --- the podium ----------------------------------------------------------------------------------------------------------------------------
POD, TOP = .200, .0337                                                      # its radius, its deck's height


def podium(st, M, quick, node='Podium'):
    """A round plinth of navy plate, brass caps round it, a lit ring, a boarded top with the league's bolt."""
    F = Field((-.235, -.235, -.004), (.235, .235, .05), .0024 if quick else .0013, far=.02)
    ngon = lambda r, n=48, o=0: [(r * np.cos(t + o), r * np.sin(t + o)) for t in np.arange(n) * 2 * np.pi / n]
    F.add(prism(ngon(.222), -.002, .0085, .0022))
    F.add(prism(ngon(.208), .004, .0215, .0030, scale=lambda z: 1 - .55 * np.clip(z - .008, 0, .02)), .002)
    F.add(prism(ngon(.196), .016, TOP - .0006, .0022), .0015)
    F.cut(Shape(lambda p: smax(np.abs(np.hypot(p[:, 0], p[:, 1]) - .1790) - .0052, np.abs(p[:, 2] - TOP) - .0045, .001).astype(np.float32), A(-.2, -.2, .02), A(.2, .2, .05)), .0010)
    F.cut(Shape(lambda p: smax(np.abs(np.hypot(p[:, 0], p[:, 1]) - .1660) - .0010, np.abs(p[:, 2] - TOP) - .0022, .0006).astype(np.float32), A(-.2, -.2, .02), A(.2, .2, .05)), .0006)
    for i in range(8):                                                      # caps over the rim, a bolt head in each
        t = (i + .5) * np.pi / 4
        R = rotz(t)
        P = prism([(-.026, -.228), (.026, -.228), (.021, -.187), (-.021, -.187)], .003, .0372, .0035)
        F.add(Shape(lambda p, R=R, P=P: P.fn(p @ R), A(-.235, -.235, 0), A(.235, .235, .045)), .0022)
        c = R @ A(0, -.2075, .0372)
        F.add(disc(c, .0070, .0022, .0009), .0006)
        for m in (-1, 1):                                                   # a slot either side of it, for the side lamps
            u = t + m * np.pi / 8
            c = rotz(u) @ A(0, -.2065, .0135)
            Rz = rotz(u)
            F.cut(Shape(lambda p, c=c, Rz=Rz: smax(np.abs((p - c) @ Rz[:, 0]) - .031, np.abs(p[:, 2] - c[2]) - .0033, .001, ).astype(np.float32) if False else np.maximum(smax(np.abs((p - c) @ Rz[:, 0]) - .031, np.abs(p[:, 2] - c[2]) - .0033, .001), np.abs((p - c) @ Rz[:, 1]) - .006).astype(np.float32),
                        c - .035, c + .035), .0008)
    fn = F.fn()

    def col(p, n):
        x, y, z = p.T
        r = np.hypot(x, y)
        g = fbm(p * A(230, 34, 1), 3, 3)
        bw = .0165
        e = .5 - np.abs(np.mod(x / bw, 1) - .5)
        idb = noise(np.stack([np.floor(x / bw) * 5.1, 0 * x, 0 * x], 1), 12)
        wood = K(128, 88, 64) * (.80 + .30 * idb + .5 * (g - .5))[:, None]
        wood = mix(wood, wood * .35, smooth(.075, .035, e))
        rub = smooth(.62, .42, fbm(p * 34, 9, 3))
        top = wood
        paint_ = (.9 + .3 * (g - .5))[:, None] * (1 - .5 * smooth(.075, .035, e))[:, None]
        top = mix(top, K(58, 82, 150) * paint_, smooth(.1375, .1365, r) * (.70 + .28 * rub))
        for q, t in ((.1375, .0042), (.1250, .0012)):
            top = mix(top, K(224, 170, 76) * paint_, smooth(t + .0006, t - .0006, np.abs(r - q)) * (.66 + .32 * rub))
        top = mix(top, K(224, 170, 76) * paint_, smooth(.0008, -.0008, bolt_d(p[:, :2], .092)) * (.70 + .28 * rub))
        c = np.broadcast_to(NAVY * 1.12, p.shape).copy()
        c = mix(c, STEEL, (z < .0088) * 1.0)
        a = np.mod(np.arctan2(x, -y) / (np.pi / 4), 1) - .5
        c = mix(c, OX, (np.abs(np.abs(a) - .5) > .36) * (z > .0088) * (z < .0215) * (r > .199) * 0.0)
        c = mix(c, BRASS, ((r > .1845) & (r < .1985) & (z > .024)) * 1.0)
        cap = np.abs(a) * (np.pi / 4) * .2075 < .0265
        c = mix(c, OX * 1.05, (cap & (r > .1862) & (z > .0032)) * 1.0)
        c = mix(c, BRASS, (cap & (z > .0365) & (np.abs(r - .2075) < .0085) & (np.abs(a) * .163 < .0082)) * 1.0)
        c = mix(c, DARK, (np.abs(r - .1790) < .0054) * (z > .020) * (z < TOP - .001) * 1.0)
        on = (r < .1735) & (z > TOP - .004)
        return np.where(on[:, None], top, c)
    v, f = F.mesh()
    st.group('podium', [dict(node=node, v=v, f=f, tris=5000 if quick else 13000, paint=cast(fn, col, .22, seed=21, e=.0022, dirt=.6))], 1024 if quick else 2048, voxel=.004)
    n, V, Q = 96, [], []
    for i in range(n):
        a0, a1 = 2 * np.pi * i / n, 2 * np.pi * (i + 1) / n
        k = len(V)
        V += [(r * np.sin(t), r * np.cos(t), TOP - .0014) for r, t in ((.1744, a0), (.1744, a1), (.1836, a1), (.1836, a0))]
        Q.append((k, k + 3, k + 2, k + 1))
    st.plain('Ring', M['ring'], V, Q)
    for i in range(16):
        u = i * np.pi / 8
        if i % 2:
            continue
        R = rotz(u)
        q = [R @ A(s * .029, -.2030, .0135 + h * .0026) for s, h in ((-1, -1), (1, -1), (1, 1), (-1, 1))]
        st.plain('PodiumLamps', M['cyan'], q, [(0, 1, 2, 3)])


# --- the passage --------------------------------------------------------------------------------------------------------------------------------
def hall(st, M, pic, y0, y1, w, h):
    """Out under the stands to the rooms, from y0 back to y1 (both behind the title camera): plaster walls, steel ribs, pipes, lamps in cages."""
    M['hw'] = tiled(st, 'hallwall', 'panel', NAVY * 1.25, .30, 3)
    M['hf'] = tiled(st, 'hallfloor', 'panel', K(92, 92, 118), .22, 5)
    M['hc'] = tiled(st, 'hallroof', 'plaster', K(58, 62, 92), .40, 7)
    L, mid = (y0 - y1) / 2, (y0 + y1) / 2
    t = .03
    wall(st, 'HallWalls', M['hw'], (-w / 2 - t, mid, h / 2), (t, L, h / 2), faces='rf')
    wall(st, 'HallWalls', M['hw'], (w / 2 + t, mid, h / 2), (t, L, h / 2), faces='lf')
    wall(st, 'HallWalls', M['hc'], (0, mid, h + t), (w / 2 + t, L, t), faces='u')
    wall(st, 'HallFloor', M['hf'], (0, mid, -t), (w / 2, L, t), faces='t', top=M['hf'])
    k = Kit(3)
    n = 7
    for i in range(n):
        y = y1 + .02 + (y0 - y1 - .04) * i / (n - 1)
        for m in (-1, 1):
            k.box((m * (w / 2 - .012), y, h / 2), (.014, .020, h / 2), STEEL * 1.1, METAL, 2, .004)
            k.box((m * (w / 2 - .016), y, .035), (.020, .026, .035), OX, METAL, 2, .005)
            k.beam((m * (w / 2 - .01), y, h - .10), (m * (w / 2 - .11), y, h - .008), .026, .026, STEEL * 1.1, METAL)
        k.box((0, y, h - .012), (w / 2, .020, .016), STEEL * 1.1, METAL, 0, .004)
        if i < n - 1:
            c = A(0, y + (y0 - y1 - .04) / (n - 1) / 2, h - .022)
            k.box(c, (.050, .016, .008), DARK * 1.4, METAL, 0, .003)
            bulb = [c + A(a * .044, b * .012, -.0085) for a, b in ((-1, -1), (-1, 1), (1, 1), (1, -1))]
            st.plain('HallLamps', M['warm'], bulb, [(0, 1, 2, 3)])
            for a in (-.022, 0, .022):
                k.tube(c + A(a, -.016, -.010), c + A(a, .016, -.010), .0016, BRASS, METAL, 5)
    for z, r, c in ((h - .050, .0085, BRASS * .9), (h - .074, .0055, OX), (h - .090, .0040, STEEL * 1.3)):
        k.tube((-w / 2 + .012, y0, z), (-w / 2 + .012, y1, z), r, c, METAL, 8)
    k.box((w / 2 - .003, mid, .105), (.006, L, .010), BRASS * .9, METAL, 1, .003)
    k.box((-w / 2 + .003, mid, .105), (.006, L, .010), BRASS * .9, METAL, 1, .003)
    st.group('hall', [k.part('HallFrame', 4)], 1024, voxel=.012)
    for m in (-1, 1):                                                       # the league's banners, and a lit line to follow
        for i in range(n - 1):
            y = y1 + .02 + (y0 - y1 - .04) * (i + .5) / (n - 1)
            c = (i * 2 + (m > 0)) % 5
            e = -m * .0045
            q = [(m * w / 2 + e, y + s * m * .034, .135 + u * .19) for s, u in ((1, 0), (-1, 0), (-1, 1), (1, 1))]
            st.plain('HallBanners', M['banner'], q, [(0, 1, 2, 3)], [[(c / 5, 0), ((c + 1) / 5, 0), ((c + 1) / 5, 1), (c / 5, 1)]])
        q = [(m * (w / 2 - .055) + s * .0022, y, .0012) for s, y in ((-1, y1), (1, y1), (1, y0), (-1, y0))]
        st.plain('HallLine', M['cyan'], q, [(0, 1, 2, 3)])
