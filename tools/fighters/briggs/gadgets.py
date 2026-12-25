"""Everything Briggs pulls out, at its true size (metres), each round its own origin: {name: [(painter, Hard or (vertices, faces))]}.
Held things: x runs along the thing (past his first claw), y is up off his palm, z crosswise. The cart and the seat: his own axes, their
middle on the floor. props.py writes the ones that fly by themselves from the same shapes."""
import numpy as np

from solid import Hard, TAU

A = lambda *v: np.array(v, dtype=float)
unit = lambda v: np.asarray(v, float) / np.linalg.norm(v)


def planes(seed, n=22, squash=(1, 1, 1), rough=0.20):
    """A boulder as cuts: unit normals and how far out each sits (radius 1)."""
    r = np.random.default_rng(seed)
    k = np.arange(n) + 0.5
    ph, th = np.arccos(1 - 2 * k / n), np.pi * (1 + 5 ** 0.5) * k + r.uniform(0, 6)
    d = np.stack([np.cos(th) * np.sin(ph), np.sin(th) * np.sin(ph), np.cos(ph)], 1) + r.normal(0, 0.16, (n, 3))
    d /= np.linalg.norm(d, axis=1, keepdims=True)
    s = np.asarray(squash, float)
    off = 1 - r.uniform(0, rough, n)
    m = d / s
    ln = np.linalg.norm(m, axis=1)
    return m / ln[:, None], off / ln


def cut_solid(N, D, bevel=0.03, size=3.0):
    """The solid inside all the cuts N.x <= D, its edges knocked off."""
    import bmesh
    bm = bmesh.new()
    bmesh.ops.create_cube(bm, size=size)
    for n, d in zip(N, D):
        g = bm.verts[:] + bm.edges[:] + bm.faces[:]
        bmesh.ops.bisect_plane(bm, geom=g, plane_co=tuple(n * d), plane_no=tuple(n), clear_outer=True, dist=1e-5)
        e = [x for x in bm.edges if x.is_boundary]
        if e:
            bmesh.ops.contextual_create(bm, geom=e)
    bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=0.02)
    bmesh.ops.dissolve_degenerate(bm, edges=bm.edges, dist=1e-4)
    if bevel:
        bmesh.ops.bevel(bm, geom=bm.edges[:], offset=bevel, segments=1, profile=0.6, affect='EDGES', clamp_overlap=True)
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    bm.verts.index_update()
    v, f = np.array([x.co[:] for x in bm.verts]), [[x.index for x in q.verts] for q in bm.faces]
    bm.free()
    return v, f


def rock(h, seed, at, r, squash=(1, 1, 1), n=22, bevel=0.035, R=None):
    v, f = cut_solid(*planes(seed, n, squash), bevel)
    v = v * r
    h.put((v if R is None else v @ np.asarray(R).T) + np.asarray(at, float), f)


def rail(length=0.80):
    """Held at its origin; a bent piece of mining rail with a splintered tie still bolted on."""
    s, w = Hard(), Hard()
    n = 13
    x = np.linspace(-0.14, length - 0.14, n)
    y = 0.030 * np.clip((x - 0.42) / 0.24, 0, 1) ** 2 - 0.018 * np.clip((-x) / 0.14, 0, 1) ** 2
    P = np.stack([x, y, 0 * x], 1)
    prof = [(-0.034, -0.040), (0.034, -0.040), (0.034, -0.029), (0.009, -0.021), (0.009, 0.014), (0.021, 0.019), (0.021, 0.036), (0.012, 0.042), (-0.012, 0.042), (-0.021, 0.036), (-0.021, 0.019), (-0.009, 0.014), (-0.009, -0.021), (-0.034, -0.029)]
    m = len(prof)
    v = [p + A(0, b, a) for p in P for a, b in prof]
    f = [[i * m + j, i * m + (j + 1) % m, (i + 1) * m + (j + 1) % m, (i + 1) * m + j] for i in range(n - 1) for j in range(m)]
    s.put(v, f + [list(range(m))[::-1], [(n - 1) * m + j for j in range(m)]])
    w.bevel_box((0.47, -0.056, 0.0), (0.040, 0.017, 0.100), None, 0.004)
    for sx in (1, -1):
        s.tube([(0.014, -0.004), (0.014, 0.008), (0.008, 0.013), (0, 0.013)], (0.47, -0.036, 0.026 * sx), np.stack([A(1, 0, 0), A(0, 0, -1), A(0, 1, 0)], 1), 8)
    return [('steel', s), ('wood', w)]


def tnt(k=1.0):
    red, cap, rope, fuse, spark = (Hard() for _ in range(5))
    r, L = 0.030 * k, 0.088 * k
    for i in range(7):
        a = TAU * i / 6
        c = A(0, np.cos(a), np.sin(a)) * (2.02 * r) * (i > 0)
        R = np.stack([A(0, 1, 0), A(0, 0, 1), A(1, 0, 0)], 1)
        red.tube([(0, -L), (r * 0.86, -L), (r, -L + 0.1 * r), (r, L - 0.1 * r), (r * 0.86, L), (0, L)], c, R, 14)
        cap.tube([(r * 0.62, L), (r * 0.62, L + 0.14 * r), (0, L + 0.16 * r)], c, R, 10)
    for x in (-0.45 * L, 0.45 * L):
        a = np.arange(24) / 24 * TAU
        rr = r * (2.98 + 0.06 * np.cos(6 * a))
        rope.rope(np.stack([0 * a + x, np.cos(a) * rr, np.sin(a) * rr], 1), 0.0085 * k, 6, closed=True)
    t = np.linspace(0, 1, 9)
    q = np.stack([L + 0.075 * k * t, 0.022 * k * np.sin(t * 5), 0.030 * k * t ** 2], 1)
    fuse.rope(q, 0.0060 * k, 6)
    v, f = cut_solid(*planes(5, 14, (1, 1, 1), 0.45), 0)
    spark.put(v * 0.017 * k + q[-1], f)
    return [('dynamite', red), ('paper', cap), ('cord', rope), ('cord', fuse), ('spark', spark)]


def plunger():
    """The detonator: a box with a big red button on it, two wires running off."""
    w, b, r, c = Hard(), Hard(), Hard(), Hard()
    w.bevel_box((0, 0, 0), (0.085, 0.052, 0.068), None, 0.008)
    b.bevel_box((0, -0.036, 0), (0.090, 0.012, 0.073), None, 0.004)
    b.bevel_box((0, 0.036, 0), (0.090, 0.012, 0.073), None, 0.004)
    up = np.stack([A(1, 0, 0), A(0, 0, -1), A(0, 1, 0)], 1)
    b.tube([(0.050, 0.046), (0.050, 0.060), (0.044, 0.066), (0.036, 0.066)], (0, 0, 0), up, 20)
    r.tube([(0.037, 0.050), (0.037, 0.082), (0.030, 0.092), (0.016, 0.097), (0, 0.098)], (0, 0, 0), up, 20)
    t = np.linspace(0, 1, 12)
    for s in (1, -1):
        c.rope(np.stack([-0.085 - 0.10 * t, -0.01 - 0.09 * t ** 2, s * (0.025 + 0.03 * np.sin(t * 6))], 1), 0.0045, 5)
    return [('wood', w), ('brass', b), ('button', r), ('cord', c)]


def nugget():
    h = Hard()
    for i, (at, r) in enumerate((((0, 0, 0), 0.066), ((0.050, 0.014, 0.006), 0.042), ((-0.046, 0.020, 0.012), 0.038), ((0.012, 0.050, -0.012), 0.036), ((0.004, -0.030, 0.042), 0.034))):
        rock(h, 40 + i, at, r, (1.1, 1, 0.95), 16, 0.12)
    return [('gold_ore', h)]


def cut_gem(h, r, at=(0, 0, 0), R=None, tall=1.0, n=8):
    """A brilliant: flat table, crown, long pavilion; its point down -y."""
    a = TAU * np.arange(n) / n
    ring = lambda q, y, off=0.0: [A(np.cos(b + off) * q * r, y * r * tall, np.sin(b + off) * q * r) for b in a]
    v = np.array(ring(0.56, 0.42) + ring(1.0, 0.10, np.pi / n) + ring(1.0, 0.02, np.pi / n) + [A(0, -0.95 * r * tall, 0)])
    f = [list(range(n))]
    for i in range(n):
        j = (i + 1) % n
        f += [[i, n + i, j], [n + i, n + j, j], [n + i, 2 * n + i, 2 * n + j, n + j], [2 * n + i, 3 * n, 2 * n + j]]
    h.put((v if R is None else v @ np.asarray(R).T) + np.asarray(at, float), f)


def gem():
    h = Hard()
    cut_gem(h, 0.070)
    return [('gem_blue', h)]


HEAP = 0.36


def gems():
    """The heap out of his backpack (its middle on the floor)."""
    r = np.random.default_rng(12)
    hs = {k: Hard() for k in ('gem_blue', 'gem_red', 'gem_green', 'gold_ore')}
    kinds = list(hs)
    k = 0
    for ring, (rad, z, n) in enumerate(((0.30, 0.040, 13), (0.215, 0.075, 10), (0.13, 0.125, 7), (0.05, 0.175, 4), (0, 0.225, 1))):
        for i in range(n):
            a = TAU * (i + 0.37 * ring) / n + r.uniform(-0.1, 0.1)
            at = A(np.cos(a) * rad, np.sin(a) * rad, z + r.uniform(-0.012, 0.012))
            q = r.normal(size=(3, 3))
            R = np.linalg.qr(q)[0]
            R = R * np.sign(np.linalg.det(R))
            c = kinds[k % 4]
            k += 1
            if c == 'gold_ore':
                rock(hs[c], 60 + k, at, 0.052, (1, 1, 1), 14, 0.12)
            else:
                cut_gem(hs[c], r.uniform(0.050, 0.072), at, R, 0.9, 6)
    return [(k, h) for k, h in hs.items()]


def lunch():
    """A sandwich as big as his fist: bread, lettuce, cheese, tomato, a bite out of the corner is left to the imagination."""
    out = []
    tri = np.array([(-0.085, -0.066), (0.085, -0.066), (0.0, 0.082)])

    def slab(h, k, y0, y1, wave=0.0, m=9):
        pts = []
        for a, b in zip(tri, np.roll(tri, -1, 0)):
            for t in np.linspace(0, 1, m, endpoint=False):
                pts.append(a + (b - a) * t)
        p = np.array(pts)
        p = p * k * (1 - 0.10 * np.exp(-((np.linalg.norm(p, axis=1) - 0.105) / 0.02) ** 2))[:, None]
        n = len(p)
        w = wave * np.sin(np.arange(n) * 2.1)
        lay = [(p * 0.90, y0 + w), (p, y0 + 0.25 * (y1 - y0) + w), (p, y0 + 0.75 * (y1 - y0) + w), (p * 0.90, y1 + w)]
        v = np.concatenate([np.stack([q[:, 0], np.broadcast_to(y, n), q[:, 1]], 1) for q, y in lay])
        f = [[i * n + j, i * n + (j + 1) % n, (i + 1) * n + (j + 1) % n, (i + 1) * n + j] for i in range(3) for j in range(n)]
        h.put(v, f + [list(range(n))[::-1], [3 * n + j for j in range(n)]])
    for name, k, y0, y1, wv in (('bread', 1.0, -0.050, -0.018, 0), ('lettuce', 1.10, -0.019, -0.008, 0.004), ('cheese', 1.05, -0.008, 0.002, 0), ('tomato', 0.97, 0.002, 0.013, 0), ('lettuce', 1.09, 0.011, 0.020, 0.003), ('bread', 1.0, 0.018, 0.050, 0)):
        h = Hard()
        slab(h, k, y0, y1, wv)
        out.append((name, h))
    return out


def seat():
    h = Hard()
    rock(h, 77, (0, 0, 0.115), 0.185, (1.15, 1.0, 0.68), 20)
    return [('rock_plain', h)]


CART = dict(length=0.40, half=0.235, floor=0.135, rim=0.400)        # half length, half width, the tub's floor and rim off the ground


def cart(load=None, k=1.0):
    """A motorized mine cart, its nose to -y: a riveted tub on four spoked wheels, a motor and exhaust behind, a lamp in front."""
    iron, rust, dark, wheel, lamp = (Hard() for _ in range(5))
    L, W, z0, z1 = CART['length'], CART['half'], CART['floor'], CART['rim']
    t = 0.016
    # the tub: four slanted walls and a floor
    lo, hi = (W * 0.72, L * 0.80), (W, L)
    c = lambda q, z, s: [A(sx * q[0], sy * q[1], z) for sx, sy in ((-1, -1), (1, -1), (1, 1), (-1, 1))]
    a, b = c(lo, z0, 1), c(hi, z1, 1)
    ai, bi = c((lo[0] - t, lo[1] - t), z0 + t, 1), c((hi[0] - t, hi[1] - t), z1, 1)
    v = a + b + bi + ai
    f = [[3, 2, 1, 0]]
    for i in range(4):
        j = (i + 1) % 4
        f += [[i, j, 4 + j, 4 + i], [4 + i, 4 + j, 8 + j, 8 + i], [8 + i, 8 + j, 12 + j, 12 + i]]
    f += [[12, 13, 14, 15]]
    iron.put(np.array(v), f)
    for s in (1, -1):                                              # the rim, corner posts, bands
        rust.bevel_box((s * W, 0, z1), (0.022, L + 0.022, 0.020), None, 0.006)
        rust.bevel_box((0, s * L, z1), (W + 0.022, 0.022, 0.020), None, 0.006)
        for y in (-0.42 * L, 0.42 * L):
            p, q = A(s * lo[0], y * 0.9, z0), A(s * hi[0], y, z1)
            up = unit(q - p)
            R = np.stack([np.cross(A(0, 1, 0), up), A(0, 1, 0), up], 1)
            rust.bevel_box((p + q) / 2 + R[:, 0] * 0.006 * s, (0.010, 0.026, np.linalg.norm(q - p) / 2), R, 0.004)
            for h in (0.25, 0.75):
                iron.tube([(0.011, -0.002), (0.011, 0.007), (0.006, 0.012), (0, 0.012)], p + (q - p) * h + R[:, 0] * 0.017 * s, np.stack([A(0, 1, 0), np.cross(R[:, 0] * s, A(0, 1, 0)), R[:, 0] * s], 1), 8)
    dark.bevel_box((0, 0, z0 - 0.022), (W * 0.62, L * 0.86, 0.020), None, 0.006)
    for y in (-0.55 * L, 0.55 * L):                                # wheels
        dark.tube([(0.014, -W * 0.90), (0.014, W * 0.90)], (0, y, 0.085), np.stack([A(0, 1, 0), A(0, 0, 1), A(1, 0, 0)], 1), 8)
        for s in (1, -1):
            R = np.stack([A(0, 1, 0), A(0, 0, s), A(s, 0, 0)], 1)
            wheel.tube([(0, -0.012), (0.078, -0.012), (0.090, -0.008), (0.090, 0.004), (0.070, 0.008), (0.066, 0.004), (0.026, 0.006), (0.026, 0.020), (0.012, 0.026), (0, 0.026)], (s * W * 0.80, y, 0.090), R, 20)
    dark.bevel_box((0, L + 0.020, 0.215), (0.110, 0.088, 0.070), None, 0.010)       # the motor
    rust.bevel_box((0, L + 0.066, 0.292), (0.078, 0.034, 0.014), None, 0.005)
    for s in (1, -1):
        iron.rope(np.array([(s * 0.085, L + 0.080, 0.250), (s * 0.125, L + 0.090, 0.300), (s * 0.130, L + 0.092, 0.400), (s * 0.134, L + 0.112, 0.455)]), [0.018, 0.018, 0.019, 0.023], 10)
    rust.tube([(0.030, -0.090), (0.034, -0.020), (0.052, -0.012), (0.060, 0.016), (0.060, 0.030), (0.050, 0.034)], (0, -L - 0.020, 0.310), np.stack([A(1, 0, 0), A(0, 0, 1), A(0, -1, 0)], 1), 18)
    lamp.tube([(0.050, 0.024), (0.036, 0.034), (0, 0.040)], (0, -L - 0.020, 0.310), np.stack([A(1, 0, 0), A(0, 0, 1), A(0, -1, 0)], 1), 18)
    dark.bevel_box((0, -L * 0.86 - 0.012, 0.092), (W * 0.62, 0.030, 0.032), None, 0.008)   # the bumper
    return [('iron', iron), ('rust', rust), ('soot', dark), ('wheel', wheel), ('lamp', lamp)]


ALL = dict(rail=rail, tnt=tnt, plunger=plunger, nugget=nugget, gem=gem, gems=gems, lunch=lunch, seat=seat, cart=cart)
