"""Everything Jackpot conjures, at its true size (metres), each round its own origin: {name: [(painter, Hard or (vertices, faces))]}.
Held things: x runs along the thing (out past his fingers), y is the way its face looks, z across. The wheel, the big chip and the dice lie
round their own middles (the wheel and chips: z up). Machine, stool and table: x to his left, y up, z toward him; their middle on the floor.
props.py writes the ones that fly by themselves from the same shapes."""
import numpy as np

from solid import Hard, TAU

A = lambda *v: np.array(v, dtype=float)
unit = lambda v: np.asarray(v, float) / np.linalg.norm(v)
CARD = (0.0560, 0.0400)                                                    # half height, half width
CARD_AT = 0.036                                                            # his fingers hold it this far below its middle
DIE, DIE_AT = 0.026, 0.034                                                 # half a side; how far off the middle each lies
REEL, REEL_Y = (0.066, 0.056), 0.455                                       # a window's width and height; how high their middle is
Yup = np.stack([A(1, 0, 0), A(0, 0, -1), A(0, 1, 0)], 1)                   # a lathe standing along y
Xup = np.stack([A(0, 1, 0), A(0, 0, 1), A(1, 0, 0)], 1)                    # and along x


def outline(H, W, r, n=3):
    out = []
    for sx, sz, a0 in ((1, 1, 0), (-1, 1, 1), (-1, -1, 2), (1, -1, 3)):
        for a in np.linspace(a0, a0 + 1, n) * np.pi / 2:
            out.append((sx * (H - r) + r * np.cos(a), sz * (W - r) + r * np.sin(a)))
    return np.array(out)


def plate(h, P, t, at=(0, 0, 0), R=None):
    """A flat piece with the outline P (x, z), t thick along y."""
    n = len(P)
    v = np.array([(x, t / 2, z) for x, z in P] + [(x, -t / 2, z) for x, z in P])
    f = [list(range(n))[::-1], list(range(n, 2 * n))] + [[i, (i + 1) % n, n + (i + 1) % n, n + i] for i in range(n)]
    h.put((v if R is None else v @ np.asarray(R).T) + np.asarray(at, float), f)


def card(kind='spade'):
    h = Hard()
    plate(h, outline(*CARD, 0.009) + A(CARD_AT, 0), 0.0036)
    return [(kind, h)]


def fan():
    """Five in one hand; each a plate of its own turned about where he holds them."""
    out = []
    for i, k in enumerate(('spade', 'heart', 'club', 'diamond', 'spade')):
        a = np.radians(-36 + 18 * i)
        R = np.array([[np.cos(a), 0, np.sin(a)], [0, 1, 0], [-np.sin(a), 0, np.cos(a)]])
        h = Hard()
        plate(h, outline(*CARD, 0.009, 2) + A(CARD_AT + 0.02, 0), 0.0030, (0, 0.0042 * i, 0), R)
        out.append(('cream' if i < 4 else 'cream', h))
    b = Hard()                                                             # suits along their tops, raised
    from sculpt import pip
    for i, k in enumerate(('spade', 'heart', 'club', 'diamond', 'spade')):
        a = np.radians(-36 + 18 * i)
        R = np.array([[np.cos(a), 0, np.sin(a)], [0, 1, 0], [-np.sin(a), 0, np.cos(a)]])
        P = pip(k)[::1] * 0.013
        plate(b, np.stack([P[:, 1] + 0.080, P[:, 0]], 1)[::-1], 0.0012, A(0, 0.0042 * i + 0.0018, 0), R)
    return [('cream', _join([h for _, h in out])), ('black', b)]


def _join(hs):
    o = Hard()
    for h in hs:
        o.put(*h.out())
    return o


def deck():
    h, g = Hard(), Hard()
    h.bevel_box((CARD_AT, 0, 0), (CARD[0], 0.016, CARD[1]), None, 0.003)
    g.bevel_box((CARD_AT, 0, 0), (CARD[0] * 0.30, 0.0172, CARD[1] * 1.03), None, 0.002)
    return [('cream', h), ('gold', g)]


def chip_on(black, gold, c, R, r, t, seg=16, marks=6, ring=True):
    """A chip: axis along R's z."""
    black.tube([(0, -t), (r * 0.94, -t), (r, -t * 0.8), (r, t * 0.8), (r * 0.94, t), (0, t)], c, R, seg)
    R = np.asarray(R)
    for i in range(marks):
        a = TAU * i / marks
        x, y = R[:, 0] * np.cos(a) + R[:, 1] * np.sin(a), -R[:, 0] * np.sin(a) + R[:, 1] * np.cos(a)
        q = np.stack([x, y, R[:, 2]], 1)
        P = [(-0.17, 1.02), (0.17, 1.02), (0.13, 0.74), (-0.13, 0.74)]
        v = [np.asarray(c) + q @ A(b * r, s * r, z * t * 1.06) for z in (1, -1) for s, b in P]
        gold.put(v, [[0, 1, 2, 3], [7, 6, 5, 4], [0, 4, 5, 1], [1, 5, 6, 2], [2, 6, 7, 3], [3, 7, 4, 0]])
    if ring:
        for z in (1, -1):
            pr = [(r * 0.46, z * t * 1.0), (r * 0.46, z * t * 1.12), (r * 0.56, z * t * 1.12), (r * 0.56, z * t * 1.0)]
            gold.tube(pr if z < 0 else pr[::-1], c, R, seg)


def chip():
    b, g = Hard(), Hard()
    chip_on(b, g, A(0.03, 0, 0), Yup, 0.036, 0.0050)
    return [('black', b), ('gold', g)]


def bigchip():
    from sculpt import badge
    b, g = Hard(), Hard()
    chip_on(b, g, A(0, 0, 0), np.eye(3), 0.170, 0.020, 32, 8)
    badge(g, 'spade', A(0, 0, 0.0205), np.eye(3), 0.068, 0.008)
    return [('black', b), ('gild', g)]


def knuckles():
    """Six chips hovering round his fist: x out along the arm."""
    b, g = Hard(), Hard()
    for i in range(6):
        a = TAU * i / 6
        d = A(0, np.cos(a), np.sin(a))
        z = unit(A(0.75, 0, 0) + d * 0.65)
        x = unit(np.cross(A(0, 0.3, 1), z))
        chip_on(b, g, A(0.030, 0, 0) + d * 0.074, np.stack([x, np.cross(z, x), z], 1), 0.030, 0.0050, 12, 6, False)
    return [('black', b), ('gild', g)]


def fist():
    """A giant fist, knuckles to +x, made of stacks of chips: x out along the punch, y up, z across."""
    b, g = Hard(), Hard()

    def stack(p, q, r, n, seg=10):
        p, q = A(*p), A(*q)
        ax = unit(q - p)
        x = unit(np.cross(A(0.2, 0.4, 1), ax))
        R = np.stack([x, np.cross(ax, x), ax], 1)
        L = np.linalg.norm(q - p)
        for i in range(n):                                                                # one chip in black, its edge banded in gold
            rr, t, c = r * (1 + 0.04 * (i % 2)), L / n * 0.44, p + (q - p) * (i + 0.5) / n
            b.tube([(0, -t), (rr, -t), (rr, t), (0, t)], c, R, seg)
            for k in range(4):
                a = TAU * (k + 0.5 * (i % 2)) / 4
                u, v = R[:, 0] * np.cos(a) + R[:, 1] * np.sin(a), -R[:, 0] * np.sin(a) + R[:, 1] * np.cos(a)
                P = [(-0.30, 0.96), (0.30, 0.96), (0.20, 0.62), (-0.20, 0.62)]
                w = [c + u * (y * rr * 1.04) + v * (s * rr) + ax * (z * t * 1.08) for z in (1, -1) for s, y in P]
                g.put(w, [[0, 1, 2, 3], [7, 6, 5, 4], [0, 4, 5, 1]])
    for i, z in enumerate((-0.108, -0.037, 0.037, 0.108)):
        k = 0.040 if i in (1, 2) else 0.036
        y = 0.012 if i in (1, 2) else 0.0
        stack((0.0, 0.062 + y, z), (0.135, 0.070 + y, z), k, 3)                          # back of the finger
        stack((0.150, 0.062 + y, z), (0.158, -0.040, z), k, 3)                            # its front
        stack((0.130, -0.066, z), (0.030, -0.074, z), k * 0.94, 2)                         # tucked under
    stack((-0.130, 0.004, 0), (0.010, 0.0, 0), 0.118, 4, 16)                              # the palm
    stack((0.000, -0.070, -0.140), (0.105, -0.092, -0.060), 0.036, 3)                      # the thumb across
    stack((-0.265, 0, 0), (-0.140, 0, 0), 0.075, 3, 14)                                    # the wrist
    return [('black', b), ('gild', g)]


def dice():
    h = Hard()
    for s in (1, -1):
        h.bevel_box((DIE_AT * s, 0, 0), (DIE,) * 3, None, 0.0055)
    return [('die', h)]


def wheel():
    w, t, g = Hard(), Hard(), Hard()
    w.tube([(0.345, 0.004), (0.400, 0.000), (0.420, 0.018), (0.418, 0.044), (0.396, 0.060), (0.366, 0.056), (0.345, 0.036), (0.345, 0.004)], (0, 0, 0), None, 40)
    t.tube([(0.346, 0.038), (0.240, 0.030), (0.150, 0.036), (0.060, 0.060), (0, 0.064)], (0, 0, 0), None, 48)
    g.tube([(0.356, 0.056), (0.352, 0.064), (0.342, 0.060), (0.342, 0.036)], (0, 0, 0), None, 40)
    g.tube([(0.402, 0.057), (0.412, 0.062), (0.422, 0.050), (0.424, 0.038)][::-1], (0, 0, 0), None, 40)
    g.tube([(0.062, 0.056), (0.050, 0.070), (0.022, 0.078), (0.016, 0.110), (0.026, 0.124), (0.016, 0.140), (0, 0.144)], (0, 0, 0), None, 16)
    for i in range(4):
        a = TAU * i / 4
        d = A(np.cos(a), np.sin(a), 0)
        g.rope(np.array([A(0, 0, 0.100), d * 0.050 + A(0, 0, 0.104)]), 0.0065, 6)
        g.tube([(0.011 * np.sin(q), -0.011 * np.cos(q)) for q in np.linspace(0, np.pi, 5)], d * 0.056 + A(0, 0, 0.104), None, 8)
    return [('wood', w), ('wheeltop', t), ('gild', g)]


def slot():
    """A one-armed bandit: 0.36 wide, 0.74 high; its face looks along +z."""
    from sculpt import badge
    red, gold, black, reel, lamp = (Hard() for _ in range(5))
    W = 0.150
    out = [(-W, 0.05), (W, 0.05), (W, 0.56)] + [(W * np.cos(a), 0.56 + 0.120 * np.sin(a)) for a in np.linspace(0.12, np.pi - 0.12, 11)] + [(-W, 0.56)]
    n = len(out)
    v = [A(x, y, z) for z, k in ((0.105, 1.0), (-0.115, 1.0)) for x, y in out]
    red.put(v, [list(range(n)), list(range(n, 2 * n))[::-1]] + [[i, n + i, n + (i + 1) % n, (i + 1) % n] for i in range(n)])
    edge = np.array([A(x * 1.01, y, 0.106) for x, y in out])
    gold.rope(edge, 0.0100, 6, closed=True)
    black.bevel_box((0, 0.026, -0.005), (0.170, 0.026, 0.130), None, 0.010)
    gold.bevel_box((0, 0.056, -0.004), (0.163, 0.007, 0.122), None, 0.003)
    w, hh = REEL
    reel.bevel_box((0, REEL_Y, 0.112), (1.5 * w, 1.5 * hh, 0.006), None, 0.002)
    gold.rope(np.array([(x, REEL_Y + y, 0.121) for x, y in ((-0.106, -0.092), (0, -0.092), (0.106, -0.092), (0.106, 0), (0.106, 0.092), (0, 0.092), (-0.106, 0.092), (-0.106, 0))]), 0.0085, 6, closed=True)
    black.bevel_box((0, 0.285, 0.128), (0.118, 0.034, 0.030), None, 0.008)                 # buttons
    for i in range(4):
        lamp.tube([(0.018, 0.0), (0.016, 0.008), (0, 0.010)], (-0.078 + 0.052 * i, 0.319, 0.134), Yup, 10)
    black.bevel_box((0, 0.150, 0.110), (0.110, 0.046, 0.014), None, 0.006)                 # where the coins fall
    gold.bevel_box((0, 0.094, 0.140), (0.124, 0.012, 0.042), None, 0.005)
    gold.bevel_box((0, 0.110, 0.178), (0.124, 0.024, 0.007), None, 0.004)
    badge(gold, 'spade', A(0, 0.622, 0.106), np.eye(3), 0.034, 0.012)
    for a in np.linspace(0.35, np.pi - 0.35, 7):
        lamp.tube([(0.0125 * np.sin(q), -0.0125 * np.cos(q)) for q in np.linspace(0, np.pi, 5)], (np.cos(a) * 0.128, 0.565 + 0.098 * np.sin(a), 0.110), None, 8)
    gold.tube([(0.030, 0), (0.030, 0.014), (0.018, 0.022), (0, 0.022)], (-W, 0.42, 0.0), np.stack([A(0, 1, 0), A(0, 0, -1), A(-1, 0, 0)], 1), 14)
    return [('red', red), ('gold', gold), ('black', black), ('reels', reel), ('lamp', lamp)]


def lever():
    """Its arm, from the pivot up (y)."""
    g, r = Hard(), Hard()
    g.rope(np.array([(0, 0, 0), (-0.020, 0.030, 0), (-0.024, 0.200, 0)]), [0.012, 0.010, 0.0085], 8)
    r.tube([(0.027 * np.sin(q), -0.027 * np.cos(q)) for q in np.linspace(0, np.pi, 8)], (-0.024, 0.222, 0), Yup, 14)
    return [('gold', g), ('red', r)]


def stool():
    """A padded chair with a back (the back at -z of him, behind)."""
    r, g = Hard(), Hard()
    r.bevel_box((0, 0.262, 0), (0.105, 0.024, 0.095), None, 0.018)
    r.bevel_box((0, 0.440, 0.105), (0.095, 0.095, 0.018), None, 0.016)
    for x in (1, -1):
        g.rope(np.array([(x * 0.092, 0.0, -0.085), (x * 0.086, 0.238, -0.080)]), [0.009, 0.013], 6)
        g.rope(np.array([(x * 0.096, 0.0, 0.112), (x * 0.090, 0.240, 0.098), (x * 0.098, 0.380, 0.108), (x * 0.090, 0.545, 0.122)]), [0.009, 0.012, 0.010, 0.013], 6)
    g.rope(np.array([(-0.090, 0.540, 0.121), (0, 0.560, 0.123), (0.090, 0.540, 0.121)]), 0.012, 6)
    g.bevel_box((0, 0.236, 0), (0.108, 0.008, 0.098), None, 0.004)
    return [('red', r), ('gold', g)]


def table():
    f, w, g = Hard(), Hard(), Hard()
    a = np.linspace(0, TAU, 32, endpoint=False)
    ring = lambda kx, kz, y: [(np.cos(b) * kx, y, np.sin(b) * kz) for b in a]
    v = ring(0.330, 0.200, 0.262) + [(0, 0.262, 0)]
    f.put(v, [[(i + 1) % 32, i, 32] for i in range(32)])
    w.rope(np.array([(np.cos(b) * 0.350, 0.258, np.sin(b) * 0.220) for b in a]), 0.027, 7, closed=True)
    v = ring(0.335, 0.205, 0.238) + [(0, 0.238, 0)]
    w.put(v, [[i, (i + 1) % 32, 32] for i in range(32)])
    g.rope(np.array([(np.cos(b) * 0.300, 0.2645, np.sin(b) * 0.170) for b in a]), 0.0035, 4, closed=True)
    w.tube([(0.150, 0.0), (0.150, 0.016), (0.060, 0.040), (0.040, 0.130), (0.060, 0.200), (0.130, 0.238)], (0, 0, 0), Yup, 18)
    return [('feltgreen', f), ('wood', w), ('gold', g)]


SHAFT = 0.56


def _handle(w, s, top):
    """Shaft and hooked handle: held at the origin, the tip at x = SHAFT - 0.06."""
    s.rope(np.array([(0.05, 0, 0), (top, 0, 0)]), 0.0065, 7)
    a = np.linspace(0, np.pi * 1.15, 9)
    hook = [(0.060, 0, 0), (0.0, 0, 0), (-0.050, 0, 0)] + [(-0.050 - 0.032 * np.sin(b), 0, 0.032 - 0.032 * np.cos(b)) for b in a[1:]]
    w.rope(np.array(hook), 0.0135, 8)
    s.rope(np.array([(top, 0, 0), (top + 0.045, 0, 0)]), [0.0065, 0.0015], 6)


def brolly():
    """Shut: the cloth wound round it, one bent rib and a torn corner sticking out."""
    w, s, c = Hard(), Hard(), Hard()
    _handle(w, s, SHAFT - 0.06)
    n, m = 9, 16
    x = np.linspace(0.13, SHAFT - 0.075, n)
    r = np.interp(np.linspace(0, 1, n), [0, 0.12, 0.35, 0.8, 1], [0.040, 0.046, 0.037, 0.018, 0.007])
    v = [(x[i] + (0.016 * (j % 2) if i == 0 else 0), np.cos(TAU * j / m + 0.9 * i / n) * r[i] * (1.12 if j % 2 else 0.80), np.sin(TAU * j / m + 0.9 * i / n) * r[i] * (1.12 if j % 2 else 0.80)) for i in range(n) for j in range(m)]
    f = [[i * m + j, i * m + (j + 1) % m, (i + 1) * m + (j + 1) % m, (i + 1) * m + j] for i in range(n - 1) for j in range(m)]
    c.put(v, f + [list(range(m))[::-1], [(n - 1) * m + j for j in range(m)]])
    s.rope(np.array([(0.150, 0.030, 0.010), (0.110, 0.066, 0.022), (0.128, 0.098, 0.040)]), 0.0035, 5)
    c.put([(0.17, 0.034, 0.0), (0.12, 0.070, 0.02), (0.135, 0.096, 0.040), (0.20, 0.036, 0.022)], [[0, 1, 2, 3], [3, 2, 1, 0]])
    return [('wood', w), ('steel', s), ('canopy', c)]


def canopy():
    """Open: eight panels, one torn away at its edge, one rib bent back."""
    w, s, c = Hard(), Hard(), Hard()
    _handle(w, s, SHAFT - 0.06)
    top, R, n, m = SHAFT - 0.085, 0.300, 6, 33
    rows = []
    for i in range(n):
        u = i / (n - 1)
        row = []
        for j in range(m):
            a = TAU * j / (m - 1)
            rib = np.abs(((j / (m - 1) * 8) % 1) - 0.5) * 2                                # 1 on a rib, 0 between
            rr = R * u * (1 - 0.10 * (1 - rib) * u)
            k = j / (m - 1) * 8
            if 2.1 < k < 2.9:
                rr *= 1 - 0.36 * u ** 3
            drop = 0.150 * u ** 2.1 - 0.016 * (1 - rib) * u
            if abs(k - 5) < 0.6:
                drop -= 0.075 * u ** 3 * (1 - abs(k - 5) / 0.6)
            row.append((top - drop, np.cos(a) * rr, np.sin(a) * rr))
        rows.append(row)
    c.sheet(np.array(rows) + A(0, 0, 0) + np.array([[(0, 0.004 * np.cos(TAU * j / (m - 1)), 0.004 * np.sin(TAU * j / (m - 1))) for j in range(m)]]), 0.0045)
    for k in range(8):
        P = np.array([rows[i][k * 4] for i in range(n)]) - A(0.006, 0, 0)
        s.rope(P, 0.0034, 4)
        s.rope(np.array([(top - 0.16, 0, 0), P[3]]), 0.0026, 4)
    return [('wood', w), ('steel', s), ('canopy', c)]


def lid():
    """A dustbin lid: y the way its top looks."""
    s, k = Hard(), Hard()
    r = 0.175
    s.tube([(r * 0.95, -0.026), (r * 1.02, -0.024), (r * 1.03, -0.006), (r * 0.97, 0.002), (r * 0.90, 0.004), (r * 0.80, 0.016), (r * 0.74, 0.013), (r * 0.55, 0.027), (r * 0.48, 0.024), (r * 0.24, 0.034), (0, 0.035)], (0, 0, 0), Yup, 28)
    k.tube([(0, 0.020), (r * 0.75, 0.004), (r * 0.95, -0.022)], (0, 0, 0), Yup, 28)
    a = np.linspace(0, np.pi, 7)
    k.rope(np.array([(np.cos(b) * 0.048, 0.030 + 0.030 * np.sin(b), 0) for b in a]), 0.0085, 6)
    v, f = s.out()
    dent = np.exp(-((v[:, 0] - 0.10) ** 2 + (v[:, 2] - 0.06) ** 2) / 0.0014)
    v[:, 1] -= 0.014 * dent * (v[:, 1] > 0)
    return [('steel', (v, f)), ('black', k)]


def bag():
    """A full rubbish bag, held by its neck: it hangs away along x."""
    b, t = Hard(), Hard()
    n, m = 13, 20
    x = np.linspace(0.0, 0.345, n)
    r = np.interp(np.linspace(0, 1, n), [0, 0.10, 0.17, 0.30, 0.55, 0.80, 0.95, 1.0], [0.046, 0.017, 0.026, 0.092, 0.142, 0.134, 0.080, 0.012])
    v = []
    for i in range(n):
        for j in range(m):
            a = TAU * j / m
            lump = 1 + 0.10 * np.sin(a * 3 + i * 0.9) * (i > 3) + 0.07 * np.sin(a * 5 - i * 1.3) * (i > 3) + 0.22 * (j % 2 - 0.5) * (i < 4)
            v.append((x[i] + 0.010 * np.sin(a * 2 + i), np.cos(a) * r[i] * lump, np.sin(a) * r[i] * lump))
    f = [[i * m + j, i * m + (j + 1) % m, (i + 1) * m + (j + 1) % m, (i + 1) * m + j] for i in range(n - 1) for j in range(m)]
    b.put(v, f + [list(range(m))[::-1], [(n - 1) * m + j for j in range(m)]])
    a = np.linspace(0, TAU, 12, endpoint=False)
    t.rope(np.array([(0.040, np.cos(q) * 0.021, np.sin(q) * 0.021) for q in a]), 0.0085, 6, closed=True)
    for s in (1, -1):
        t.rope(np.array([(0.040, 0.022, 0), (0.030, 0.044, 0.026 * s), (0.052, 0.056, 0.048 * s)]), [0.007, 0.007, 0.004], 6)
    return [('bag', b), ('gold', t)]


ALL = dict(card_r=card, card_l=lambda: card('heart'), chip=chip, dice=dice, fan=fan, deck=deck, c1=card, c2=lambda: card('heart'), c3=lambda: card('club'), c4=lambda: card('diamond'), c5=card,
           c6=lambda: card('heart'), knuckles=knuckles, fist=fist, bigchip=bigchip, wheel=wheel, slot=slot, lever=lever, stool=stool, table=table, brolly=brolly, canopy=canopy, lid=lid, bag=bag)
PAINTS = dict(card_r=['spade'], card_l=['heart'], chip=['black', 'gold'], dice=['die'], fan=['cream', 'black'], deck=['cream', 'gold'], c1=['spade'], c2=['heart'], c3=['club'], c4=['diamond'], c5=['spade'],
              c6=['heart'], knuckles=['black', 'gild'], fist=['black', 'gild'], bigchip=['black', 'gild'], wheel=['wood', 'wheeltop', 'gild'], slot=['red', 'gold', 'black', 'reels', 'lamp'], lever=['gold', 'red'],
              stool=['red', 'gold'], table=['feltgreen', 'wood', 'gold'], brolly=['wood', 'steel', 'canopy'], canopy=['wood', 'steel', 'canopy'], lid=['steel', 'black'], bag=['bag', 'gold'])
