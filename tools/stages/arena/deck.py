"""The stage itself: the main deck and the three floating platforms. Sculpted armour with a brass rim, engines underneath."""
from stagekit import *  # noqa: F401,F403

NAVY, STEEL, BRASS, SLATE, OX = K(50, 68, 118), K(66, 70, 86), K(190, 122, 42), K(82, 90, 118), K(142, 54, 42)
DARK = K(30, 32, 44)
CYAN, GOLD = (.30, .92, 1.0), (1.0, .74, .26)


def bolt2(s=1.0, o=(0, 0)):
    """The league's lightning bolt, as two convex halves."""
    a = np.array([(.10, 1.0), (-.52, -.10), (.06, -.10)]) * s + o
    b = np.array([(-.10, -1.0), (.52, .10), (-.06, .10)]) * s + o
    return [a, b]


def bolt_d(q, s, o=(0, 0)):
    o = np.asarray(o, float)
    p = (q - o)
    p = np.stack([p[:, 0] + p[:, 1] * .22, p[:, 1]], 1)
    A1 = poly2(np.array([(.34, 1.0), (-.50, -.16), (.16, -.16)]) * s)
    B1 = poly2(np.array([(-.34, -1.0), (.50, .16), (-.16, .16)]) * s)
    return np.minimum(A1(p), B1(p))


def groove(field, shape, k=.002):
    field.cut(shape, k)


# --- the main deck ----------------------------------------------------------------------------------------------------------------
X0, YF, YB = .80, -.34, .38
TOP = octagon(X0, YF, YB, .15)


def deck_field(vox=.0042):
    F = Field((-.90, -.46, -.46), (.90, .50, .03), vox)
    # armour under the top: narrows as it goes down
    F.add(prism(octagon(.765, YF + .035, YB - .035, .14), -.150, -.030, .008))
    taper = lambda z: .60 + .40 * smooth(-.36, -.13, z)
    F.add(prism(octagon(.72, YF + .05, YB - .05, .14), -.335, -.12, .012, scale=taper, mid=(0, .02)), .008)
    F.add(prism(octagon(.36, YF + .10, YB - .10, .10), -.385, -.30, .010, scale=lambda z: .72 + .28 * smooth(-.40, -.30, z), mid=(0, .02)), .010)
    # the brass rim and the floor plate inside it
    F.add(prism(TOP, -.052, -.002, .012))
    F.cut(prism(octagon(X0 - .036, YF + .036, YB - .036, .135), -.006, .05, .003), .002)
    # floor plates: grooves between, and a ring and bolt inlaid in the middle
    for x in (-.52, -.26, .26, .52):
        F.cut(prism([(x - .0035, -.5), (x + .0035, -.5), (x + .0035, .6), (x - .0035, .6)], -.0125, .05, .002), .002)
    for y in (-.13, .17):
        F.cut(prism([(-.9, y - .0032), (.9, y - .0032), (.9, y + .0032), (-.9, y + .0032)], -.0115, .05, .002), .002)
    ring = Shape(lambda p: smax(np.abs(np.hypot(p[:, 0], (p[:, 1] - .02) * 1.0) - .205) - .010, np.abs(p[:, 2]) - .0125, .002).astype(np.float32), A(-.23, -.21, -.013), A(.23, .25, .013))
    F.cut(ring, .002)
    # chunky front plates (and the same behind): the middle shield, two shoulder blocks, vents between
    for s in (-1, 1):
        yf = YF + .03 if s < 0 else YB - .03
        side = lambda y0, d: (min(y0, y0 + s * d), max(y0, y0 + s * d))
        y0, y1 = side(yf - s * .06, .085)
        F.add(prism([(-.17, -.235), (-.10, -.292), (.10, -.292), (.17, -.235), (.205, -.078), (.165, -.052), (-.165, -.052), (-.205, -.078)], y0, y1, .010, axes=(0, 2, 1)), .004)
        y0, y1 = side(yf - s * .004, .06)
        F.cut(prism([(-.125, -.205), (-.085, -.245), (.085, -.245), (.125, -.205), (.145, -.110), (.115, -.088), (-.115, -.088), (-.145, -.110)], y0 if s > 0 else y0, y1, .006, axes=(0, 2, 1)), .003)
        for m in (-1, 1):
            y0, y1 = side(yf - s * .05, .066)
            P = [(.565, -.205), (.640, -.205), (.725, -.085), (.700, -.052), (.545, -.052), (.520, -.085)]
            P = P if m > 0 else [(-x, z) for x, z in P[::-1]]
            F.add(prism(P, y0, y1, .010, axes=(0, 2, 1)), .004)
            # louvres
            y0, y1 = side(yf - s * .048, .10)
            F.cut(prism([(m * .37 - .115, -.150), (m * .37 + .115, -.150), (m * .37 + .115, -.070), (m * .37 - .115, -.070)], y0, y1, .004, axes=(0, 2, 1)), .003)
            for i in range(6):
                x = m * .37 - .094 + i * .0376
                F.add(rod((x - .010, yf - s * .022, -.146), (x + .010, yf - s * .010, -.074), .0085), .003)
            # a strut down to the engines
            F.add(rod((m * .50, yf - s * .020, -.165), (m * .31, yf - s * .115, -.335), .026, .020), .006)
            for t in (.18, .82):
                c = A(m * (.50 - .19 * t), yf - s * (.020 + .095 * t), -.165 - .17 * t)
                F.add(Shape(lambda p, c=c: (np.linalg.norm(p - c, axis=1) - .034).astype(np.float32), c - .034, c + .034), .004)
    # end caps: bumpers on the ledges
    for m in (-1, 1):
        F.add(prism([(m * .775 - .03, YF + .15), (m * .775 + .03, YF + .15), (m * .775 + .03, YB - .15), (m * .775 - .03, YB - .15)], -.118, -.058, .012), .006)
        F.add(rod((m * .74, YF + .19, -.150), (m * .74, YB - .19, -.150), .020), .006)
    # engines
    for x, r in ((-.42, .092), (0, .125), (.42, .092)):
        z = -.375 if x == 0 else -.310
        F.add(disc((x, .02, z), r, .055, .010, r * .90), .006)
        F.add(disc((x, .02, z - .040), r * 1.10, .012, .006), .003)
        F.cut(disc((x, .02, z - .060), r * .80, .050, .006, r * .60), .004)
    # bolts on the rim
    for x in np.linspace(-.60, .60, 7):
        for y in (YF + .001, YB - .001):
            F.add(Shape(lambda p, c=A(x, y, -.027): (np.linalg.norm(p - c, axis=1) - .0105).astype(np.float32), A(x - .011, y - .011, -.038), A(x + .011, y + .011, -.016)), .002)
    return F


def deck_colour(p, n):
    x, y, z = p.T
    c = np.broadcast_to(NAVY, p.shape).copy()
    c = mix(c, NAVY * .72, smooth(-.24, -.34, z))
    rim = (z > -.055) & (poly2(octagon(X0 - .034, YF + .034, YB - .034, .135))(p[:, :2]) > -.001)
    top = (z > -.02) & ~rim
    # floor: slate plates, each a little its own shade, a darker middle ring, brass inlay and bolt
    ix = np.digitize(x, [-.52, -.26, .26, .52])
    iy = np.digitize(y, [-.13, .17])
    var = np.array([.0, .06, -.05, .04, -.02, .05, -.04, .02, -.03, .03, .0, -.05, .05, .02, -.02])[(ix * 3 + iy) % 15]
    f = SLATE * (1 + var)[:, None]
    r = np.hypot(x, y - .02)
    f = mix(f, K(54, 66, 108), smooth(.206, .200, r) * .85)
    f = mix(f, BRASS * 1.02, (np.abs(r - .205) < .0115) * 1.0)
    f = mix(f, BRASS * 1.05, smooth(.0015, -.0015, bolt_d(np.stack([x, y - .02], 1), .150)))
    st = np.abs(np.abs(x) - .655)                                                                     # hazard marks before the ledges
    haz = (st < .022) & (np.mod((y * 1.0 + x * 1.0) / .06, 1) < .5)
    f = mix(f, K(182, 134, 58), (st < .022) * .80)
    f = mix(f, K(44, 46, 58), haz * .85)
    c[top] = f[top]
    c[rim] = BRASS
    # the shield and the shoulder plates: brass borders; ox-red bumpers; steel engines and struts
    front = np.abs(n[:, 1]) > .5
    sh = poly2([(-.17, -.235), (-.10, -.292), (.10, -.292), (.17, -.235), (.205, -.078), (.165, -.052), (-.165, -.052), (-.205, -.078)])(p[:, [0, 2]])
    yy = np.maximum(YF + .012 - y, y - (YB - .012))
    c = mix(c, BRASS, (sh < .006) * (yy > -.045) * (z < -.055))
    c = mix(c, DARK * 1.2, (np.abs(x) < .15) * (yy < .004) * (yy > -.075) * (sh < -.03) * (z < -.055) * front)
    ax = np.abs(x)
    s2 = poly2([(.565, -.205), (.640, -.205), (.725, -.085), (.700, -.052), (.545, -.052), (.520, -.085)])(np.stack([ax, z], 1))
    c = mix(c, OX, (s2 < .005) * (yy > -.042) * (z < -.055))
    v = (np.abs(ax - .37) < .117) * (np.abs(z + .110) < .042) * (yy < -.022) * (yy > -.09)
    c = mix(c, STEEL * .72, v)
    c = mix(c, STEEL, ((ax > .765) & (z < -.055)) * 1.0)
    c = mix(c, STEEL * .9, (z < -.30) * 1.0)
    for ex, r0 in ((-.42, .092), (0, .125), (.42, .092)):
        z0 = -.375 if ex == 0 else -.310
        d = np.hypot(x - ex, y - .02)
        c = mix(c, BRASS * .9, (np.abs(z - z0 + .040) < .015) * (np.abs(d - r0 * 1.08) < .02))
    return c


def lights(st, node, glow, F):
    """The lamps set into the deck: (material name, faces)."""
    for mat, quads in glow.items():
        for q in quads:
            st.plain(node, F[mat], q, [tuple(range(len(q)))])


def bar(x0, x1, y, z0, z1, skew=0.0):
    s = 1 if y < 0 else -1
    q = [(x0, y, z0), (x1, y, z0), (x1 + skew, y, z1), (x0 + skew, y, z1)]
    return q if s > 0 else q[::-1]


def round_(c, r, n=24, down=True):
    t = np.arange(n) * 2 * np.pi / n
    q = [(c[0] + r * np.cos(a), c[1] + r * np.sin(a), c[2]) for a in t]
    return q[::-1] if down else q


def main_deck(st, M, quick=False):
    F = deck_field(.0065 if quick else .0042)
    v, f = F.mesh()
    fn = F.fn()

    def tint(p, n, c):                                                            # light spilling off the lamps
        g = np.zeros(len(p))
        for x, r in ((-.42, .092), (0, .125), (.42, .092)):
            g += np.exp(-((np.hypot(p[:, 0] - x, p[:, 1] - .02) - r * .6) / .05) ** 2) * smooth(-.27, -.40, p[:, 2]) * .5
        return c + g[:, None] * A(.12, .50, .60) * .8
    st.group('deck', [dict(node='MainDeck', v=v, f=f, tris=15000 if quick else 52000, paint=cast(fn, deck_colour, .3, e=.008))], 2048 if quick else 4096, voxel=.014, tint=tint)
    q = {'cyan': [], 'gold': []}
    for y in (YF + .030, YB - .030):
        for z in (-.128, -.166, -.204):
            w = .098 if z > -.15 else .088 if z > -.18 else .066
            q['cyan'].append(bar(-w, w, y, z - .009, z + .009))
    for y in (-.3278, .3678):
        for m in (-1, 1):
            q['gold'].append(bar(m * .632 - .050, m * .632 + .050, y, -.110, -.092))
    for x, r in ((-.42, .092), (0, .125), (.42, .092)):
        q['cyan'].append(round_((x, .02, (-.375 if x == 0 else -.310) - .030), r * .66))
    lights(st, 'MainDeck', q, M)


# --- the platforms ------------------------------------------------------------------------------------------------------------------
def platform_field(w, vox=.0026):
    F = Field((-w - .06, -.18, -.20), (w + .06, .20, .02), vox)
    o = octagon(w, -.125, .145, .055)
    F.add(prism(o, -.030, -.001, .007))
    F.cut(prism(octagon(w - .020, -.105, .125, .048), -.0045, .03, .002), .0015)
    F.add(prism(octagon(w - .02, -.108, .128, .05), -.056, -.02, .006, scale=lambda z: .80 + .20 * smooth(-.058, -.026, z), mid=(0, .01)), .004)
    for x in ((-w * .36, w * .36) if w > .172 else (0,)):
        F.cut(prism([(x - .0022, -.2), (x + .0022, -.2), (x + .0022, .2), (x - .0022, .2)], -.008, .03, .001), .001)
    for s in (-1, 1):
        y = -.112 if s < 0 else .132
        a, b = sorted((y - s * .030, y + s * .012))
        F.add(prism([(-.050, -.060), (.050, -.060), (.066, -.034), (-.066, -.034)], a, b, .005, axes=(0, 2, 1)), .003)
        for m in (-1, 1):
            F.add(prism([(m * (w - .055) - .028, -.053), (m * (w - .055) + .028, -.053), (m * (w - .055) + .028, -.032), (m * (w - .055) - .028, -.032)], a, b - .004, .005, axes=(0, 2, 1)), .003)
    for m in (-1, 1):
        x = m * w * .56
        F.add(disc((x, .01, -.062), .050, .015, .005, .045), .004)
        F.add(disc((x, .01, -.073), .056, .005, .003), .002)
        F.cut(disc((x, .01, -.080), .038, .018, .004, .028), .002)
    F.add(rod((-w * .5, .01, -.055), (w * .5, .01, -.055), .014), .006)
    return F


def platform_colour(w):
    def f(p, n):
        x, y, z = p.T
        c = np.broadcast_to(NAVY, p.shape).copy()
        rim = (z > -.033) & (poly2(octagon(w - .019, -.106, .126, .048))(p[:, :2]) > -.0008)
        top = (z > -.012) & ~rim
        t = SLATE * (1 + .05 * np.sign(np.sin(x / w * 5)))[:, None]
        t = mix(t, BRASS, smooth(.001, -.001, bolt_d(np.stack([x, y - .01], 1), .055)))
        e = np.abs(np.abs(x) - (w - .050)) < .011
        t = mix(t, K(182, 134, 58), e * .8)
        c[top], c[rim] = t[top], BRASS
        yy = np.maximum(-.112 - y, y - .132)
        c = mix(c, BRASS, (np.abs(x) < .070) * (yy > -.006) * (z < -.034))
        c = mix(c, OX, (np.abs(np.abs(x) - w + .055) < .030) * (yy > -.006) * (z < -.034))
        c = mix(c, STEEL, (z < -.056) * (np.abs(yy) > .02))
        return c
    return f


def platforms(st, M, quick=False):
    """Two sizes: the side ones (35.5 wide) and the middle one (35.6): one shape, stood in three places."""
    w = .186
    F = platform_field(w, .004 if quick else .0026)
    v, f = F.mesh()
    fn, col = F.fn(), platform_colour(w)

    def tint(p, n, c):
        g = sum(np.exp(-((np.hypot(p[:, 0] - m * w * .56, p[:, 1] - .01) - .03) / .022) ** 2) for m in (-1, 1)) * smooth(-.055, -.078, p[:, 2]) * .5
        return c + g[:, None] * A(.12, .50, .60) * .8
    n0 = len(st.meshes)
    st.group('platform', [dict(node='PlatformLeft', v=v, f=f, tris=6000 if quick else 16000, paint=cast(fn, col, .3, seed=5, e=.005))], 1024 if quick else 2048, voxel=.007, tint=tint)
    q = {'cyan': [bar(-.034, .034, y, -.050, -.041) for y in (-.1255, .1455)] + [round_((m * w * .56, .01, -.0705), .031) for m in (-1, 1)],
         'gold': [bar(m * (w - .055) - .016, m * (w - .055) + .016, y, -.046, -.040) for m in (-1, 1) for y in (-.1215, .1415)]}
    lights(st, 'PlatformLeft', q, M)
    base = st.meshes.pop('PlatformLeft')
    for name, at in (('PlatformLeft', (-.4225, 0, .27)), ('PlatformRight', (.4225, 0, .27)), ('PlatformCenter', (0, 0, .54))):
        st.meshes[name] = [(m, v + np.float32(at), n, u, f) for m, v, n, u, f in base]
    assert len(st.meshes) >= n0
