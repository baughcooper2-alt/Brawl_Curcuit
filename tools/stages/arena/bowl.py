"""Everything round the deck: the bowl of stands (one 10-degree slice, stood all the way round), roof, big screen, gates, legs, floor."""
from deck import BRASS, CYAN, DARK, NAVY, OX, SLATE, STEEL, bar, bolt_d, round_  # noqa: F401
from stagekit import *  # noqa: F401,F403

CONC, SEAT, SEAT2, WOOD = K(104, 100, 118), K(78, 66, 128), K(140, 60, 52), K(120, 84, 58)
FLOOR = -1.25
W = np.radians(10)
SLICES = range(-10, 11)                                                     # +-105 degrees, 0 straight behind the stage
ROWS = [(5.34 + .24 * i, -.90 + .15 * i, .24) for i in range(7)] + [(7.06 + .22 * i, .50 + .19 * i, .22) for i in range(8)]
pol = lambda r, a: A(r * np.sin(a), r * np.cos(a))                          # a: from straight behind, to the right


def turn(a):
    c, s = np.cos(a), np.sin(a)
    return np.array([[c, s, 0], [-s, c, 0], [0, 0, 1.]])


def sector(H, r0, r1, a0, a1, z0, z1, col, c=.008, n=4):
    t = np.linspace(a1, a0, n + 1)
    P = [pol(r1, a) for a in t] + [pol(r0, a) for a in t[::-1]]             # counter-clockwise from above
    H.slab(P, (z1 - z0) / 2, min(c, (z1 - z0) * .3, (r1 - r0) * .3), A(0, 0, (z0 + z1) / 2), np.eye(3), col, 'b')


def box(H, r, a, z, half, col, c=.008, tilt=0.0, **k):
    """half: along the bowl, away, up. tilt: leans back."""
    R = turn(a)
    if tilt:
        ct, s = np.cos(tilt), np.sin(tilt)
        R = R @ np.array([[1, 0, 0], [0, ct, s], [0, -s, ct]])
    x, y = pol(r, a)
    H.box(A(x, y, z), half, c, R, col, 'b', **k)


def on_wall(st, node, mat, r, a0, a1, z0, z1, u0, u1, n=4, v=(0, 1), lean=0.0):
    """A strip on the bowl's inside, its picture running left to right."""
    t = np.linspace(a0, a1, n + 1)
    V, F, U = [], [], []
    for i in range(n):
        k = len(V)
        for a, z, rr in ((t[i], z0, r), (t[i + 1], z0, r), (t[i + 1], z1, r - lean), (t[i], z1, r - lean)):
            V.append((*pol(rr, a), z))
        F.append((k, k + 1, k + 2, k + 3))
        x0, x1 = (u0 + (u1 - u0) * (i + s) / n for s in (0, 1))
        U.append([(x0, v[0]), (x1, v[0]), (x1, v[1]), (x0, v[1])])
    st.plain(node, mat, V, F, U)


class Plain(Hard):
    """The same parts with no bevels, about a fifth of the triangles: for slices only ever seen in passing (FAR)."""

    def slab(self, poly, h, c, o, R, col, bone, cut=0.0, top=None, mirror=False):
        P = np.asarray(poly, float)
        k = 1.0 if top is None else top
        m, n = P.mean(0), len(P)
        L = [[o + R @ A(x, y, z) for x, y in q] for q, z in ((P, -h), (m + (P - m) * k, h))]
        for i in range(n):
            j = (i + 1) % n
            self.face([L[0][i], L[0][j], L[1][j], L[1][i]], col, 0, bone)
        self.face(L[1], col, 0, bone)
        self.face(L[0][::-1], col, 0, bone)


FAR = ()                                                                    # the slices built plain (the menus': behind the camera)


def slice_parts(kind=Hard):
    """One slice's machine parts: H the lower tier and wall, G the upper tier, back wall and roof."""
    H, G = kind(['b']), kind(['b'])
    h = W / 2
    # the wall round the field: kick plate, board frame, brass cap
    sector(H, 5.10, 5.26, -h, h, FLOOR, -.92, NAVY * .95, .010)
    sector(H, 5.06, 5.12, -h, h, FLOOR, FLOOR + .05, STEEL, .008)
    sector(H, 5.05, 5.30, -h, h, -.935, -.885, BRASS, .012)
    for a in (-h, h):
        if a < 0:
            box(H, 5.085, a, -1.07, (.035, .035, .16), STEEL, .008)
    aisle = .062                                                            # half the stairs' width
    for i, (r, z, d) in enumerate(ROWS):
        T = H if i < 7 else G
        s = aisle / r
        sector(T, r, r + d + .01, -h, h, z - .17, z, CONC, .008)
        for a0, a1 in ((-h, -s - .006), (s + .006, h)):
            col = SEAT if (i + (a0 > 0)) % 5 else SEAT2
            sector(T, r + .115, r + .150, a0 + .003, a1 - .003, z, z + .095, col, .008, 3)
            sector(T, r + .060, r + .120, a0 + .003, a1 - .003, z, z + .042, col * .8, .006, 3)
        rise = (ROWS[i + 1][1] - z) if i not in (6, 14) else .16
        for k in range(2):                                                  # the stairs: two steps a row
            sector(T, r + d * (.45 + .28 * k), r + d + .01, -s, s, z - .01, z + rise * (k + 1) / 3, CONC * 1.12, .005, 1)
        for m in (-1, 1):
            box(T, r + .03, m * (s + .004), z + .075, (.006, .006, .075), BRASS * .9, .002)
        if i in (0, 7):                                                     # a rail before each tier's first row
            for b in np.linspace(-h, h, 5)[:-1]:
                box(T, r + .012, b + h / 4, z + .055, (.006, .006, .055), STEEL, .002)
            sector(T, r + .000, r + .022, -h, h, z + .105, z + .125, BRASS, .005)
    # between the tiers: a deep band with a doorway onto the stairs, brackets, the light-up ribbon's frame
    H2 = G
    sector(H2, 7.02, 7.30, -h, -.030, .02, .34, NAVY, .012)
    sector(H2, 7.02, 7.30, .030, h, .02, .34, NAVY, .012)
    sector(H2, 6.98, 7.08, -h, h, .32, .52, STEEL * .9, .014)
    sector(H2, 6.96, 7.10, -h, h, .505, .535, BRASS, .008)
    sector(H2, 6.96, 7.10, -h, h, .305, .330, BRASS, .008)
    for m in (-1, 1):
        box(H2, 7.00, m * .036, .16, (.040, .035, .15), BRASS, .012)
        box(H2, 7.00, m * h * .62, .175, (.075, .040, .135), OX, .014)
        box(H2, 6.98, m * h * .62, .165, (.045, .032, .085), STEEL, .010)
    # behind the top row: wall, windowed boxes, posts, roof
    sector(H2, 8.84, 9.00, -h, h, 1.70, 2.62, NAVY * .85, .012)
    sector(H2, 8.76, 8.90, -h, h, 1.93, 1.99, BRASS * .9, .008)
    sector(H2, 8.70, 8.90, -h, h, 2.36, 2.44, STEEL, .010)
    for a in np.linspace(-h, h, 4)[1:-1]:
        box(H2, 8.82, a, 2.18, (.022, .030, .20), STEEL, .006)
    R = turn(-h)
    x, y = pol(8.74, -h)
    H2.slab([(-.085, -.10), (.085, -.10), (.085, .12), (-.085, .12)], .62, .016, A(x, y, 2.10), R, NAVY * 1.05, 'b', top=.78)       # post
    box(H2, 8.68, -h, 1.60, (.105, .13, .09), BRASS, .014)
    # roof: a rib at each post reaching in over the stands, panels between, a round truss at its edge
    for (r0, z0, w0), (r1, z1, w1) in (((8.95, 2.66, .085), (7.95, 2.92, .062)), ((7.95, 2.92, .062), (7.10, 3.02, .040))):
        a, b = A(*pol(r0, -h), z0), A(*pol(r1, -h), z1)
        m = (a + b) / 2
        R = frame(b - a, turn(-h)[:, 0])
        H2.slab([(-w0 * .7, -w0), (w0 * .7, -w0), (w0 * .7, w0), (-w0 * .7, w0)], np.linalg.norm(b - a) / 2 + .01, .010, m, R, STEEL * 1.05, 'b', top=w1 / w0)
    for r0, r1, z in ((8.42, 9.06, 2.80), (7.86, 8.44, 2.93), (7.26, 7.88, 3.03)):
        sector(H2, r0, r1, -h, h, z, z + .035, K(66, 66, 104) if r0 != 7.86 else K(84, 60, 92), .010)
    n = 4
    t = np.linspace(-h, h, n + 1)
    for r, z in ((7.10, 3.10), (7.30, 3.10), (7.18, 2.92)):
        for a0, a1 in zip(t, t[1:]):
            H2.tube(A(*pol(r, a0), z), A(*pol(r, a1), z), .020, .020, STEEL * 1.1, 'b', 6, .004)
    for a0, a1 in zip(t, t[1:]):
        am = (a0 + a1) / 2
        for r in (7.10, 7.30):
            H2.tube(A(*pol(r, a0), 3.10), A(*pol(7.18, am), 2.92), .010, .010, STEEL, 'b', 5, .002)
            H2.tube(A(*pol(7.18, am), 2.92), A(*pol(r, a1), 3.10), .010, .010, STEEL, 'b', 5, .002)
    # the floodlights: a tilted frame of four lamps
    box(H2, 7.02, 0, 2.86, (.27, .045, .095), DARK * 1.4, .014, tilt=.45)
    box(H2, 7.06, 0, 2.97, (.03, .03, .08), STEEL, .006)
    for m in (-1, 1):
        box(H2, 7.02, m * .040, 2.86, (.018, .060, .110), BRASS, .006, tilt=.45)
    return H, G


def slice_glow(st, node, M, k):
    h = W / 2
    s = k * .5
    on_wall(st, node, M['ads'], 5.096, -h + .008, h - .008, -1.185, -.955, s, s + .5)
    on_wall(st, node, M['ribbon'], 6.972, -h, h, .345, .490, s * .6, s * .6 + .3)
    on_wall(st, node, M['door'], 7.20, -.030, .030, .02, .33, 0, 1, 1)
    for i in range(3):
        a0, a1 = np.linspace(-h, h, 4)[i:i + 2]
        if (k * 3 + i * 5) % 7 not in (2, 5):
            on_wall(st, node, M['window'], 8.835, a0 + .006, a1 - .006, 2.00, 2.35, (k * 3 + i) % 4 / 4, (k * 3 + i) % 4 / 4 + .25, 1)
    ct, sn = np.cos(.45), np.sin(.45)
    for i in range(4):
        x = -.195 + i * .13
        q = []
        for a in np.arange(12) * np.pi / 6:
            u, w = .052 * np.cos(a), .060 * np.sin(a)
            q.append((x + u, 7.02 - .047 * ct + w * sn, 2.86 - .047 * -sn * -1 + w * ct))
        st.plain(node, M['warm'], q, [tuple(range(12))])
    for r, z, d in ROWS[::2]:                                               # little lamps up the stairs
        s = .062 / r
        for m in (-1, 1):
            on_wall(st, node, M['gold'], r + .022, m * (s + .004) - .0012, m * (s + .004) + .0012, z + .152, z + .164, 0, 1, 1)


def bowl(st, M, quick=False):
    parts = []
    for i, H in enumerate(slice_parts()):
        v, f, a, _ = H.done()
        parts.append(dict(node='S', v=v, f=f, a=a, paint=hard(.15, 3 + i), texels=1.0))
    if FAR:
        for i, H in enumerate(slice_parts(Plain)):
            v, f, a, _ = H.done()
            parts.append(dict(node='P', v=v, f=f, a=a, paint=hard(.15, 3 + i), texels=.35))
    copies = [(turn(s * W), (0, 0, 0)) for s in (-1, 1)]

    def tint(p, n, c):                                                      # warm light under the roof and out of the doorways
        g = smooth(8.0, 8.8, np.hypot(p[:, 0], p[:, 1])) * smooth(1.5, 2.2, p[:, 2]) * smooth(2.9, 2.5, p[:, 2]) * .10
        g = g + np.exp(-((p[:, 0] / .22) ** 2 + ((p[:, 1] - 7.0) / .3) ** 2 + ((p[:, 2] - .15) / .22) ** 2)) * .18
        r = np.hypot(p[:, 0], p[:, 1])
        far = smooth(5.2, 9.0, r)[:, None]                                  # softer and bluer the further back it is
        return (c + g[:, None] * A(1, .66, .30)) * (1 - .22 * far) + A(.10, .11, .22) * .22 * far
    st.group('stands', parts, 2048 if quick else 4096, copies=copies, voxel=.035, tint=tint)
    slice_glow(st, 'S', M, 0)
    base = st.meshes.pop('S')
    if FAR:
        slice_glow(st, 'P', M, 0)
        plain = st.meshes.pop('P')
    for k in SLICES:
        R = turn(k * W).astype(np.float32)
        out = []
        for m, v, n, u, f in plain if k in FAR else base:
            nm = st.mats[m]['name']
            du = {'glow_ads': k * .5, 'glow_ribbon': k * .3}.get(nm, 0)
            out.append((m, v @ R.T, n @ R.T, u + np.float32([du, 0]), f))
        st.meshes[f'Stand{k + 10:02d}'] = out
    # banners on the posts
    for j, k in enumerate(range(-9, 11)):
        a = (k - .5) * W
        c = j * 2 % 5
        n = 5
        V, F, U = [], [], []
        for i in range(n):
            q = len(V)
            for t, z in ((i / n, 0), ((i + 1) / n, 0), ((i + 1) / n, 1), (i / n, 1)):
                r = 8.55 - .030 * np.sin(t * 7 + z * 3 + j) * (1.1 - z) - .10 * z ** 2 * 0
                aa = a + (t - .5) * .36 / r
                V.append((*pol(r, aa), 1.80 + z * .98))
            F.append((q, q + 1, q + 2, q + 3))
            U.append([((c + i / n) / 5, 0), ((c + (i + 1) / n) / 5, 0), ((c + (i + 1) / n) / 5, 1), ((c + i / n) / 5, 1)])
        st.plain('Banners', M['banner'], V, F, U)


# --- the big screen ------------------------------------------------------------------------------------------------------------------
def screen_field(vox):
    F = Field((-2.75, 6.35, 1.9), (2.75, 7.25, 4.25), vox, far=.08)
    ax = (0, 2, 1)
    P = [(-2.02, 2.30), (2.02, 2.30), (2.30, 2.58), (2.30, 3.62), (2.02, 3.90), (-2.02, 3.90), (-2.30, 3.62), (-2.30, 2.58)]
    F.add(prism(P, 6.62, 7.05, .03, axes=ax))
    q = lambda s, P=P: [((x) * s[0], (z - 3.10) * s[1] + 3.10) for x, z in P]
    F.add(prism(q((1.03, 1.05)), 6.58, 6.76, .02, axes=ax), .01)
    F.cut(prism(q((.925, .82)), 6.3, 6.70, .012, axes=ax), .008)
    for m in (-1, 1):                                                       # clamps on the corners, speaker stacks at the sides
        for z in (2.42, 3.78):
            F.add(prism([(m * 2.05 - .24, z - .17), (m * 2.05 + .24, z - .17), (m * 2.05 + .24, z + .17), (m * 2.05 - .24, z + .17)], 6.50, 6.80, .03, axes=ax), .012)
        F.add(prism([(m * 2.50 - .17, 2.62), (m * 2.50 + .17, 2.62), (m * 2.50 + .17, 3.58), (m * 2.50 - .17, 3.58)], 6.56, 6.94, .03, axes=ax), .012)
        for z in (2.80, 3.10, 3.40):
            c = A(m * 2.50, 6.56, z)
            F.cut(Shape(lambda p, c=c: smax(np.hypot(p[:, 0] - c[0], p[:, 2] - c[2]) - .115, np.abs(p[:, 1] - c[1]) - .035, .01).astype(np.float32), c - .12, c + .12), .006)
            F.add(Shape(lambda p, c=c: (np.linalg.norm(p - c - A(0, .05, 0), axis=1) - .050).astype(np.float32), c - .1, c + .1), .004)
        for y in (6.70, 6.96):                                              # the arms it hangs from
            F.add(rod((m * 1.20, y, 3.88), (m * 1.42, y + .05, 4.20), .045), .02)
    F.add(prism([(-.62, 3.86), (.62, 3.86), (.44, 4.10), (-.44, 4.10)], 6.52, 6.90, .03, axes=ax), .015)        # crest
    F.add(prism([(-.80, 2.12), (.80, 2.12), (1.00, 2.36), (-1.00, 2.36)], 6.54, 6.90, .03, axes=ax), .015)       # chin
    F.cut(prism([(-.62, 2.18), (.62, 2.18), (.72, 2.28), (-.72, 2.28)], 6.4, 6.57, .006, axes=ax), .004)
    return F


def screen_colour(p, n):
    x, y, z = p.T
    c = np.broadcast_to(NAVY, p.shape).copy()
    e = np.maximum(np.maximum(np.abs(x) - 2.30 * 1.03, np.abs(z - 3.10) - .80 * 1.05), (np.abs(x) + np.abs(z - 3.10) - 2.02 - .80) * .72)
    c = mix(c, BRASS, (e > -.15) * (y < 6.66) * (np.abs(x) < 2.33) * 1.0)
    c = mix(c, OX, (np.abs(np.abs(x) - 2.05) < .255) * (np.abs(np.abs(z - 3.10) - .68) < .185) * (y < 6.60))
    c = mix(c, STEEL * .8, (np.abs(x) > 2.335) * 1.0)
    c = mix(c, DARK * 1.1, (np.abs(x) > 2.36) * (y > 6.565) * (y < 6.63) * (np.abs(n[:, 1]) > .3))
    c = mix(c, BRASS, (z > 3.93) * (z < 4.12) * (np.abs(x) < .66))
    c = mix(c, NAVY * 1.1, (z < 2.27) * 1.0)
    return c


def screen(st, M, quick=False):
    F = screen_field(.022 if quick else .014)
    v, f = F.mesh()
    H = Hard(['b'])
    # the arch it hangs from: a box truss across the bowl, standing on the roof's edge
    pts = [A(x, 7.02 - .10 * (1 - (x / 5.2) ** 2), 3.16 + .62 * (1 - (x / 5.2) ** 2) ** .8) for x in np.linspace(-5.0, 5.0, 23)]
    offs = [A(0, -.12, -.10), A(0, .12, -.10), A(0, 0, .13)]
    for o in offs:
        for a, b in zip(pts, pts[1:]):
            H.tube(a + o, b + o, .030, .030, STEEL * 1.15, 'b', 6, .006)
    for i, (a, b) in enumerate(zip(pts, pts[1:])):
        for o, q in ((offs[0], offs[2]), (offs[1], offs[2]), (offs[0], offs[1])):
            H.tube(a + (o if i % 2 else q), b + (q if i % 2 else o), .014, .014, STEEL, 'b', 5, .003)
    for m in (-1, 1):
        for x in (1.42,):
            H.tube((m * x * .86, 6.93, 3.20), (m * x * .86, 6.93, 3.74), .030, .030, BRASS, 'b', 8, .006)
    hv, hf, ha, _ = H.done()
    st.group('screen', [dict(node='Screen', v=v, f=f, tris=9000 if quick else 24000, paint=cast(F.fn(), screen_colour, .25, seed=8, e=.022, dirt=.55), texels=1.0),
                        dict(node='Truss', v=hv, f=hf, a=ha, paint=hard(.25, 9), texels=.5)], 2048, voxel=.05)
    x, z0, z1, y = 2.13, 2.445, 3.755, 6.695
    c = .23
    P = [(-x + c, z0), (x - c, z0), (x, z0 + c), (x, z1 - c), (x - c, z1), (-x + c, z1), (-x, z1 - c), (-x, z0 + c)]
    st.plain('Screen', M['display'], [(a, y, b) for a, b in P], [tuple(range(8))], [[((a + x) / (2 * x), (b - z0) / (z1 - z0)) for a, b in P]])
    st.plain('Screen', M['cyan'], [(-.60, 6.555, 2.20), (.60, 6.555, 2.20), (.68, 6.555, 2.265), (-.68, 6.555, 2.265)], [(0, 1, 2, 3)])
    for m in (-1, 1):
        for z in (2.42, 3.78):
            st.plain('Screen', M['gold'], [(m * 2.05 - .13, 6.495, z - .03), (m * 2.05 + .13, 6.495, z - .03), (m * 2.05 + .13, 6.495, z + .03), (m * 2.05 - .13, 6.495, z + .03)], [(0, 1, 2, 3)])
    bt = np.array([(.42, 0), (.98, 0), (.62, .40), (1.0, .40), (.18, 1.0), (.40, .54), (.04, .54)])
    q = [((a - .52) * .17, 6.512, 4.065 - b * .17) for a, b in bt]
    st.plain('Screen', M['cyan'], [q[i] for i in (0, 1, 2, 6)][::-1] + [q[i] for i in (3, 4, 5)][::-1], [(0, 1, 2, 3), (4, 5, 6)])
    k, y0, z0 = .86, 6.70, 2.12                                             # a little smaller and lower: the whole of it in view in a fight
    st.meshes['Screen'] = [(m, (v - np.float32([0, y0, z0])) * k + np.float32([0, y0, z0 - .46]), n, u, f) for m, v, n, u, f in st.meshes['Screen']]


# --- the fighters' gates, and the deck's legs -------------------------------------------------------------------------------------------
def gate_field(vox):
    F = Field((-.86, -.50, -1.27), (.86, .32, .02), vox, far=.06)
    ax = (0, 2, 1)
    out = [(-.66, -1.26), (.66, -1.26), (.66, -.46), (.40, -.20), (-.40, -.20), (-.66, -.46)]
    F.add(prism(out, -.20, .28, .025, axes=ax))
    F.add(prism([(-.74, -1.26), (-.44, -1.26), (-.44, -.50), (-.74, -.50)], -.32, .10, .025, axes=ax), .01)
    F.add(prism([(.44, -1.26), (.74, -1.26), (.74, -.50), (.44, -.50)], -.32, .10, .025, axes=ax), .01)
    F.add(prism([(-.80, -1.26), (-.40, -1.26), (-.40, -1.10), (-.80, -1.10)], -.38, .12, .02, axes=ax), .008)
    F.add(prism([(.40, -1.26), (.80, -1.26), (.80, -1.10), (.40, -1.10)], -.38, .12, .02, axes=ax), .008)
    F.add(prism([(-.46, -.44), (.46, -.44), (.34, -.12), (-.34, -.12)], -.36, .02, .022, axes=ax), .010)
    F.cut(prism([(-.42, -1.4), (.42, -1.4), (.42, -.62), (.28, -.46), (-.28, -.46), (-.42, -.62)], -.6, .24, .015, axes=ax), .008)
    for m in (-1, 1):                                                       # horns over the arch, and shoulder caps
        pts = [(m * .58, -.14, -.50), (m * .74, -.18, -.34), (m * .76, -.22, -.14), (m * .66, -.26, .0)]
        for (a, b), (r0, r1) in zip(zip(pts, pts[1:]), ((.105, .080), (.080, .050), (.050, .014))):
            F.add(rod(a, b, r0, r1), .012)
        for z in (-.92, -.72):
            F.add(rod((m * .46, -.325, z), (m * .72, -.325, z), .022), .006)
    return F


def gate_colour(p, n):
    x, y, z = p.T
    ax = np.abs(x)
    c = np.broadcast_to(NAVY, p.shape).copy()
    c = mix(c, OX, (ax > .43) * (y < -.02) * (z < -.50) * (z > -1.10))
    c = mix(c, STEEL, (z < -1.09) * (ax > .395) * 1.0)
    d = np.maximum(ax - .42, z + .46)
    c = mix(c, BRASS, (y < -.17) * (ax < .47) * (d < .055) * 1.0)
    c = mix(c, DARK * .8, (ax < .425) * (z < -.455) * (y > -.18) * 1.0)
    c = mix(c, BRASS, (y < -.30) * (z > -.45) * (ax < .47) * 1.0)
    horn = (ax > .50) & (z > -.50)
    c = mix(c, K(206, 184, 146) * (.70 + .5 * smooth(-.45, 0, z))[:, None], horn * 1.0)
    return c


def gates(st, M, quick=False):
    F = gate_field(.013 if quick else .0085)
    v, f = F.mesh()

    def tint(p, n, c):
        g = np.exp(-((p[:, 0] / .42) ** 2 + ((p[:, 2] + .95) / .45) ** 2)) * smooth(-.30, .2, p[:, 1]) * .55
        return c + g[:, None] * A(1, .56, .22)
    st.group('gate', [dict(node='G', v=v, f=f, tris=5000 if quick else 14000, paint=cast(F.fn(), gate_colour, .2, seed=11, e=.016, dirt=.55))], 1024 if quick else 2048, voxel=.03, tint=tint)
    st.plain('G', M['door'], [(-.42, .20, -1.25), (.42, .20, -1.25), (.42, .20, -.46), (-.42, .20, -.46)], [(0, 1, 2, 3)], [[(0, 0), (1, 0), (1, 1), (0, 1)]])
    bt = np.array([(.42, 0), (.98, 0), (.62, .40), (1.0, .40), (.18, 1.0), (.40, .54), (.04, .54)])
    q = [((a - .52) * .20, -.366, -.18 - b * .20) for a, b in bt]
    st.plain('G', M['cyan'], [q[i] for i in (0, 1, 2, 6)][::-1] + [q[i] for i in (3, 4, 5)][::-1], [(0, 1, 2, 3), (4, 5, 6)])
    base = st.meshes.pop('G')
    for name, k in (('GateLeft', -3), ('GateRight', 3)):
        R = turn(k * W).astype(np.float32)
        o = np.float32([*pol(4.80, k * W), 0])
        st.meshes[name] = [(m, v @ R.T + o, n @ R.T, u, f) for m, v, n, u, f in base]


def legs(st, M, quick=False):
    """Two hydraulic legs hold the deck up from behind (clear of where fighters fall)."""
    F = Field((.12, .22, -1.28), (.78, 1.02, -.02), .010 if quick else .0062, far=.05)
    F.add(prism([(.20, .52), (.70, .52), (.70, .94), (.20, .94)], -1.26, -1.17, .015), 0)
    F.add(prism([(.27, .59), (.63, .59), (.63, .87), (.27, .87)], -1.20, -1.02, .02, scale=lambda z: 1 - .35 * smooth(-1.18, -1.02, z), mid=(.45, .73)), .012)
    a, b = A(.45, .73, -1.06), A(.45, .40, -.16)
    F.add(rod(a, a + (b - a) * .60, .098, .088), .010)
    F.add(rod(a, b, .052), .006)
    for t in (.10, .34, .58):
        c = a + (b - a) * t
        d = norm(b - a)
        F.add(Shape(lambda p, c=c: smax(np.linalg.norm((p - c) - ((p - c) @ d)[:, None] * d, axis=1) - .118, np.abs((p - c) @ d) - .022, .008).astype(np.float32), c - .13, c + .13), .004)
    F.add(rod((.36, .38, -.13), (.54, .38, -.13), .078), .010)
    for m in (-1, 1):                                                       # thin rams either side
        F.add(rod((.45 + m * .13, .80, -1.10), (.45 + m * .11, .44, -.20), .024, .018), .004)
        for x, y in ((.25, .57), (.65, .57), (.25, .89), (.65, .89)):
            F.add(disc((x, y, -1.16), .024, .014, .004), .002)

    def col(p, n):
        c = np.broadcast_to(NAVY, p.shape).copy()
        d = norm(b - a)
        t = (p - a) @ d / np.linalg.norm(b - a)
        r = np.linalg.norm((p - a) - ((p - a) @ d)[:, None] * d, axis=1)
        c = mix(c, STEEL * 1.35, ((t > .61) & (r < .06)) * 1.0)
        c = mix(c, BRASS, (r > .098) * (r < .125) * (t > .05) * (t < .65))
        c = mix(c, STEEL, (r > .115) * 1.0)
        c = mix(c, OX * .95, (p[:, 2] < -1.0) * (p[:, 2] > -1.165))
        c = mix(c, STEEL * .85, (p[:, 2] < -1.165) * 1.0)
        return mix(c, BRASS * .9, (p[:, 2] > -.215) * (np.abs(p[:, 1] - .38) < .085))
    v, f = F.mesh()
    st.group('legs', [dict(node='L', v=v, f=f, tris=3500 if quick else 9000, paint=cast(F.fn(), col, .3, seed=13, e=.012))], 1024, voxel=.02)
    base = st.meshes.pop('L')
    st.meshes['Legs'] = [(m, v, n, u, f) for m, v, n, u, f in base] + [(m, v * np.float32([-1, 1, 1]), n * np.float32([-1, 1, 1]), u, f[:, ::-1]) for m, v, n, u, f in base]


# --- the floor ----------------------------------------------------------------------------------------------------------------------------
def floor_paint(p):
    """The field, by place (hundreds of units): colour, height, roughness."""
    x, y = p[:, 0], p[:, 1]
    r, a = np.hypot(x, y), np.arctan2(x, y)
    q = np.stack([x, y, 0 * x], 1)
    w = fbm(q * 2.4, 3, 3)
    f = fbm(q * 13, 5, 3)
    st = fbm(np.stack([x * 34, y * 5, 0 * x], 1), 7, 2)
    # sprung boards inside the ring, big steel plates outside it
    bw = .125
    by = np.floor(x / bw)
    s = noise(np.stack([by * 7.3, 0 * x, 0 * x], 1), 2)
    end = np.abs(np.mod(y + s * 1.4, 1.4) - .7) > .6955
    seam = (np.abs(np.mod(x / bw, 1) - .5) > .474) | end
    idb = noise(np.stack([by * 5.1, np.floor((y + s * 1.4) / 1.4) * 3.7, 0 * x], 1), 12)
    wood = K(104, 74, 58) * (.82 + .30 * idb + .24 * (st - .5))[:, None]
    wood = mix(wood, wood * .45, seam * .85)
    pl = .52
    gx, gy = np.mod(x / pl, 1), np.mod(y / pl, 1)
    pid = noise(np.stack([np.floor(x / pl) * 3.1, np.floor(y / pl) * 4.7, 0 * x], 1), 21)
    ps = (np.abs(gx - .5) > .489) | (np.abs(gy - .5) > .489)
    steel = K(60, 66, 100) * (.86 + .26 * pid + .14 * (f - .5))[:, None]
    steel = mix(steel, K(20, 22, 40), ps * .85)
    bolt = np.hypot(np.minimum(gx, 1 - gx) - .06, np.minimum(gy, 1 - gy) - .06) < .016
    steel = mix(steel, K(120, 122, 140), bolt * .8)
    c = mix(wood, steel, smooth(2.348, 2.352, r))
    # the running lane: ox red with worn white lines
    lane = (r > 3.70) & (r < 4.80)
    red = K(132, 52, 44) * (.84 + .30 * w + .16 * (f - .5))[:, None]
    c = np.where(lane[:, None], red, c)
    rub = smooth(.62, .46, fbm(q * 5.5, 31, 3))                             # how much of the paint is still there
    ln = lambda d, t: smooth(t + .004, t - .004, np.abs(d))
    for R in (3.70, 4.066, 4.433, 4.80):
        c = mix(c, K(222, 214, 200), ln(r - R, .022) * (.45 + .5 * rub))
    # brass ring round the boards, a navy court in the middle with the league's bolt
    c = mix(c, K(58, 76, 134) * (.85 + .3 * w)[:, None], smooth(1.33, 1.32, r) * (.62 + .30 * rub))
    c = mix(c, K(206, 156, 70), ln(r - 1.33, .040) * (.55 + .42 * rub))
    c = mix(c, K(206, 156, 70), smooth(.006, -.006, bolt_d(q[:, :2], 1.02)) * (.62 + .36 * rub))
    ring = np.abs(r - 2.35) < .055
    c = np.where(ring[:, None], K(188, 136, 58) * (.85 + .3 * w)[:, None], c)
    tick = (np.abs(np.mod(a / np.radians(10) + .5, 1) - .5) < .035) & (r > 2.60) & (r < 3.42)
    c = mix(c, K(196, 146, 66), tick * (.35 + .5 * rub))
    # wear: grime in broad patches, scuffs, tyre and drag marks
    c = c * (.80 + .36 * w)[:, None]
    c = mix(c, c * .55, .7 * smooth(.50, .30, fbm(q * 1.3 + 4, 41, 4)))
    for i in range(16):
        g = np.random.default_rng(i)
        cx, cy, R = g.uniform(-4, 4), g.uniform(-2, 4.5), g.uniform(.5, 2.4)
        t = np.arctan2(y - cy, x - cx)
        a0 = g.uniform(-3, 3)
        d = np.abs(np.hypot(x - cx, y - cy) - R)
        c = mix(c, c * .60, smooth(.028, .010, d) * (np.abs(np.mod(t - a0 + np.pi, 2 * np.pi) - np.pi) < g.uniform(.2, .6)) * (.3 + .6 * f))
    c = mix(c, c * .42, smooth(4.6, 5.12, r) * .8)                          # shade at the foot of the wall
    under = np.exp(-((x / 1.05) ** 2 + ((y - .05) / .62) ** 2) ** 1.4)      # and under the deck, with the engines' glow in it
    c = c * (1 - .50 * under)[:, None]
    g = sum(np.exp(-((x - ex) ** 2 + (y - .02) ** 2) / s) for ex, s in ((-.42, .05), (0, .09), (.42, .05)))
    c = c + (.22 * g)[:, None] * A(.20, .75, .95)
    for k in (-3, 3):
        gx, gy = pol(4.75, k * W)
        c = c + (.32 * np.exp(-((x - gx) ** 2 + (y - gy) ** 2) / .20))[:, None] * A(1, .55, .22)
    h = -.004 * np.where(r < 2.35, seam, ps) + .003 * bolt * (r > 2.35)
    return np.clip(c, 0, 1), h, np.clip(np.where(r < 2.35, .42, .55) + .25 * (w - .5) + .2 * (f - .5), .2, .95)


def floor(st, M, quick=False):
    for name, x0, x1, y0, y1, n in (('floor', -5.3, 5.3, -2.7, 5.3, 2048 if quick else 4096), ('floor_far', -18, 18, -9, 18, 512 if quick else 1024)):
        h = int(n * (.75 if name == 'floor' else .75))
        X = x0 + (np.arange(n) + .5) / n * (x1 - x0)
        C, Hh, R = [], [], []
        for yy in np.array_split(y1 - (np.arange(h) + .5) / h * (y1 - y0), 24):                        # top row: furthest
            gx, gy = np.meshgrid(X, yy)
            c, hh, r = floor_paint(np.stack([gx.ravel(), gy.ravel()], 1).astype(float))
            C.append(c.reshape(len(yy), n, 3)); Hh.append(hh.reshape(len(yy), n)); R.append(r.reshape(len(yy), n))
        C, Hh, R = map(np.concatenate, (C, Hh, R))
        dx, dy = (x1 - x0) / n, (y1 - y0) / h
        N = np.stack([-(np.roll(Hh, -1, 1) - np.roll(Hh, 1, 1)) / (2 * dx), (np.roll(Hh, -1, 0) - np.roll(Hh, 1, 0)) / (2 * dy), np.ones_like(Hh)], 2)
        N /= np.linalg.norm(N, axis=2, keepdims=True)
        maps = [jpeg(C, 90)] + ([jpeg(N * .5 + .5, 90), jpeg(np.stack([np.ones_like(R), R, np.full_like(R, .1)], 2), 88)] if name == 'floor' else [])
        m = st.material(name, maps=maps)
        z = FLOOR - (0 if name == 'floor' else .012)
        gx, gy = 12, 9
        V = [(x0 + (x1 - x0) * i / gx, y0 + (y1 - y0) * j / gy, z) for j in range(gy + 1) for i in range(gx + 1)]
        U = [(i / gx, j / gy) for j in range(gy + 1) for i in range(gx + 1)]
        f = []
        for j in range(gy):
            for i in range(gx):
                a = j * (gx + 1) + i
                f += [(a, a + 1, a + gx + 2), (a, a + gx + 2, a + gx + 1)]
        st.add('Field' if name == 'floor' else 'FieldFar', m, V, [(0, 0, 1)] * len(V), U, f)
    n = 72                                                                  # a thin lit ring in the floor
    V, F = [], []
    for i in range(n):
        a0, a1 = 2 * np.pi * i / n, 2 * np.pi * (i + .82) / n
        k = len(V)
        for r, a in ((3.50, a0), (3.50, a1), (3.53, a1), (3.53, a0)):
            V.append((*pol(r, a), FLOOR + .004))
        F.append((k + 3, k + 2, k + 1, k)) if False else F.append((k, k + 3, k + 2, k + 1))
    st.plain('FieldRing', M['cyan'], V, F)


# --- the crowd ------------------------------------------------------------------------------------------------------------------------------
def crowd(st, M, seed=7):
    """A card a fan in every seat: eight fans to a frame of each sheet; each card shows one, some of them mirrored."""
    rng = np.random.default_rng(seed)
    h = W / 2
    for k in SLICES:
        for i, (r, z, d) in enumerate(ROWS):
            s = .062 / r + .010
            rr = r + .135
            step = .136 / rr
            for a0, a1 in ((-h, -s), (s, h)):
                n = int((a1 - a0) / step)
                for j in range(n):
                    if rng.random() < .05:
                        continue
                    a = k * W + a0 + (j + .5) * (a1 - a0) / n + rng.uniform(-.1, .1) * step
                    b, c = 'abcd'[rng.integers(4)], rng.integers(8)
                    g = rng.uniform(.94, 1.10)
                    hw, up = .086 * g, .344 * g
                    e = A(np.cos(a), -np.sin(a), 0)
                    o = A(*pol(rr - .035, a), z + .022)
                    V = [o - e * hw, o + e * hw, o + e * hw + A(0, 0, up), o - e * hw + A(0, 0, up)]
                    u0, u1 = c / 8 + .002, (c + 1) / 8 - .002
                    if rng.random() < .5:
                        u0, u1 = u1, u0
                    # the loader's crowd code moves the frame; the card's own picture runs 0..1 over one frame
                    st.plain(f'Crowd_{(k + 10) // 2:02d}_{b}', M['crowd_' + b], V, [(0, 1, 2, 3)], [[(u0, 0), (u1, 0), (u1, 1), (u0, 1)]])
