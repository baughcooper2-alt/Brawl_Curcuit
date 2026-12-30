"""The sea floor Finn's ultimate goes to, as GLBs in models/props:  python props.py  (kit/propkit.py)
Lengths in metres, y up. Everything that glows down there is a glow_ part: drawn as light."""
import os
import sys

import numpy as np

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path[:0] = [os.path.join(HERE, '../kit')]
from propkit import O, write  # noqa: E402

A = lambda *v: np.array(v, float)
TAU = 2 * np.pi


def grid(P, closed=False):
    """A sheet of points (rows, cols, 3) as triangles with smooth normals."""
    P = np.asarray(P, float)
    if closed:
        P = np.concatenate([P, P[:, :1]], 1)
    du, dv = np.gradient(P, axis=0), np.gradient(P, axis=1)
    if closed:                                             # (the seam: as if it went on)
        dv[:, 0] = dv[:, -1] = (P[:, 1] - P[:, -2]) / 2
    N = np.cross(du, dv)
    N /= np.maximum(1e-9, np.linalg.norm(N, axis=2, keepdims=True))
    a, b, c, d = (slice(None, -1), slice(None, -1)), (slice(1, None), slice(None, -1)), (slice(1, None), slice(1, None)), (slice(None, -1), slice(1, None))
    f = lambda M: np.stack([M[a], M[b], M[c], M[a], M[c], M[d]], 2).reshape(-1, 3)
    return f(P), f(N)


def rope(pts, rad, n=9):
    """A round branch along points, `rad` thick at each, its end rounded off."""
    p, r = np.asarray(pts, float), np.asarray(rad, float)
    t = np.gradient(p, axis=0)
    t /= np.linalg.norm(t, axis=1, keepdims=True)
    tip = p[-1] + t[-1] * r[-1] * 0.75
    p, r, t = np.vstack([p, p[-1] + t[-1] * r[-1] * 0.5, tip]), np.append(r, [r[-1] * 0.80, 0.001]), np.vstack([t, t[-1], t[-1]])
    u = np.cross(t, A(0.3, 0.1, 1))
    u /= np.linalg.norm(u, axis=1, keepdims=True)
    v = np.cross(t, u)
    a = np.linspace(0, TAU, n, endpoint=False)
    P = p[:, None] + (u[:, None] * np.cos(a)[None, :, None] + v[:, None] * np.sin(a)[None, :, None]) * r[:, None, None]
    P, N = grid(P, True)
    if (N[0] * (P[0] - p[0])).sum() < 0:                    # (facing out: inside out its outline would cover it)
        P, N = P.reshape(-1, 3, 3)[:, ::-1].reshape(-1, 3), -N.reshape(-1, 3, 3)[:, ::-1].reshape(-1, 3)
    return P, N


def ball(at, r, n=10, m=14, lump=0.0, seed=0):
    th, a = np.linspace(0, np.pi, n), np.linspace(0, TAU, m, endpoint=False)
    rr = 1 + lump * (np.sin(th[:, None] * 5 + seed) * np.sin(a[None] * 3 + seed * 2.1) + 0.6 * np.sin(th[:, None] * 9 + seed * 1.7) * np.cos(a[None] * 5 + seed))
    d = np.stack([np.sin(th)[:, None] * np.cos(a)[None], np.cos(th)[:, None] * np.ones(m)[None], np.sin(th)[:, None] * np.sin(a)[None]], 2)
    P, N = grid(A(*at) + d * rr[..., None] * np.broadcast_to(r, 3), True)
    return P[::1].reshape(-1, 3, 3)[:, ::-1].reshape(-1, 3), -N.reshape(-1, 3, 3)[:, ::-1].reshape(-1, 3)


def add(*ms):
    return np.concatenate([m[0] for m in ms]), np.concatenate([m[1] for m in ms])


def branches(seed, high, thick, forks=3, spread=0.75):
    """Branching coral: (its body, its glowing tips)."""
    r = np.random.default_rng(seed)
    body, tips = [], []

    def grow(p, d, l, k, left):
        q = [p]
        for i in range(4):
            d = d + r.normal(0, 0.13, 3) + A(0, 0.10, 0)
            d /= np.linalg.norm(d)
            q.append(q[-1] + d * l / 4)
        body.append(rope(q, np.linspace(k, k * 0.72, 5)))
        if left == 0:
            tips.append(ball(q[-1] + d * k * 0.3, k * 0.98, 7, 9))
            return
        a = r.uniform(0, TAU)
        for i in range(2 if left > 1 else 3):
            b = a + i * TAU / (2 if left > 1 else 3)
            e = d + A(np.cos(b), 0.12, np.sin(b)) * spread
            grow(q[-1], e / np.linalg.norm(e), l * r.uniform(0.62, 0.80), k * 0.72, left - 1)
    for i in range(3):
        a = TAU * i / 3 + r.uniform(0, 1)
        d = A(np.cos(a) * 0.45, 1, np.sin(a) * 0.45)
        grow(A(np.cos(a), -0.1, np.sin(a)) * thick * 0.8, d / np.linalg.norm(d), high * 0.42, thick, forks - 1)
    return add(*body), add(*tips)


def seabed(length=6.0, wide=7.0):
    """A stretch of rippled sand along x that fits onto itself end to end, a few rocks on it."""
    nx, nz = 48, 40
    x, z = np.linspace(0, length, nx + 1), np.linspace(-wide * 0.35, wide * 0.65, nz + 1)
    X, Z = np.meshgrid(x, z, indexing='ij')
    k = TAU / length
    Y = 0.10 * np.sin(k * X) * np.cos(Z * 0.9) + 0.05 * np.sin(2 * k * X + Z * 1.4) + 0.022 * np.sin(12 * k * X + 1.6 * np.sin(Z * 1.3)) + 0.30 * np.clip(Z - 1.4, 0, None) ** 1.3 - 0.06
    P, N = grid(np.stack([X, Y, Z], 2))
    P, N = P.reshape(-1, 3, 3)[:, ::-1].reshape(-1, 3), -N.reshape(-1, 3, 3)[:, ::-1].reshape(-1, 3)
    r = np.random.default_rng(4)
    rocks = add(*[ball((r.uniform(0.6, length - 0.6), 0.02, r.uniform(1.0, 3.6)), A(*r.uniform(0.16, 0.46, 3)) * (1, 0.8, 1), 9, 11, 0.10, i) for i in range(9)])
    shells = add(*[ball((r.uniform(0.4, length - 0.4), 0.05, r.uniform(-1.2, 1.2)), r.uniform(0.018, 0.034), 6, 7) for _ in range(16)])
    return [('sand', '2a5fae', (P, N), O), ('rock', '1c2f78', rocks, O), ('glow_dots', '58f2ff', shells, O)]


def kelp(seed=1):
    r = np.random.default_rng(seed)
    st, le, gl = [], [], []
    for i in range(4):
        x, z, h, ph = r.uniform(-0.3, 0.3), r.uniform(-0.25, 0.25), r.uniform(1.6, 2.7), r.uniform(0, 6)
        y = np.linspace(-0.1, h, 18)
        p = np.stack([x + 0.14 * np.sin(y * 2.4 + ph) * (y + 0.1) / h, y, z + 0.10 * np.cos(y * 1.9 + ph) * (y + 0.1) / h], 1)
        st.append(rope(p, np.linspace(0.026, 0.012, 18), 7))
        for j in range(2, 17):
            s, a = 1 if j % 2 else -1, ph + j * 0.5
            d = A(np.cos(a) * s, 0.55, np.sin(a) * s)
            u = np.linspace(0, 1, 7)
            mid = p[j] + d * u[:, None] * 0.34 - A(0, 0.20, 0) * u[:, None] ** 2
            w = 0.055 * np.sin(np.pi * u ** 0.7) + 0.002
            sd = np.cross(d, A(0, 1, 0))
            sd /= np.linalg.norm(sd)
            q = np.stack([mid - sd * w[:, None], mid + A(0, 0.012, 0), mid + sd * w[:, None]], 1)
            f, b = grid(q), grid(q[:, ::-1])
            le += [f, b]
            if j % 3 == 0:
                gl.append(ball(p[j] + d * 0.05, 0.030, 6, 8))
    return [('stem', '0f6e6a', add(*st), O), ('leaves', '1fae86', add(*le), O), ('glow_floats', 'a8ff9a', add(*gl), O)]


def fan(seed=2):
    """A sea fan: a flat lace of branches."""
    r = np.random.default_rng(seed)
    body, tip = [], []

    def grow(p, a, l, k, n):
        q = [p]
        for i in range(3):
            a += r.normal(0, 0.09)
            q.append(q[-1] + A(np.sin(a), np.cos(a), 0.10 * r.normal()) * l / 3)
        body.append(rope(q, np.linspace(k, k * 0.8, 4), 7))
        if n == 0:
            tip.append(ball(q[-1], k * 1.5, 6, 7))
            return
        for s in (-1, 1):
            grow(q[-1], a + s * r.uniform(0.26, 0.46), l * 0.82, k * 0.76, n - 1)
    grow(A(0, -0.1, 0), 0, 0.34, 0.040, 5)
    return [('fan', 'b23cff', add(*body), O), ('glow_fan', 'ff9cf2', add(*tip), O)]


def brain():
    """A big round coral, soft enough to bounce off, with tubes growing out of the ground round it."""
    r = np.random.default_rng(6)
    n, m = 34, 60
    th, a = np.linspace(0, np.pi * 0.62, n), np.linspace(0, TAU, m, endpoint=False)
    T, B = np.meshgrid(th, a, indexing='ij')
    w = np.sin(T * 17 + 2.2 * np.sin(B * 4 + T * 3) + 1.4 * np.sin(B * 7))
    R = 0.62 * (1 + 0.045 * np.tanh(w * 2.2))
    P = np.stack([np.sin(T) * np.cos(B) * R * 1.12, np.cos(T) * R + 0.16, np.sin(T) * np.sin(B) * R], 2)
    v, q = grid(P, True)
    body = v.reshape(-1, 3, 3)[:, ::-1].reshape(-1, 3), -q.reshape(-1, 3, 3)[:, ::-1].reshape(-1, 3)
    tubes, rims = [], []
    for i in range(9):
        b = TAU * i / 9 + r.uniform(-0.2, 0.2)
        c, h, k = A(np.cos(b) * 0.86, -0.05, np.sin(b) * 0.80), r.uniform(0.28, 0.62), r.uniform(0.055, 0.085)
        d = A(np.cos(b) * 0.25, 1, np.sin(b) * 0.25)
        tubes.append(rope([c, c + d * h * 0.5, c + d * h], [k * 0.8, k * 0.86, k], 11))
        rims.append(ball(c + d * (h + k * 0.35), A(k * 0.92, k * 0.55, k * 0.92), 7, 11))
    return [('brain', 'ff5f86', body, O), ('tubes', 'ff9c3a', add(*tubes), O), ('glow_rims', 'ffe27a', add(*rims), O)]


def arch():
    """A gate of rock grown over with coral, wide enough to swim through."""
    r = np.random.default_rng(9)
    n, m = 36, 16
    t, a = np.linspace(-0.12, np.pi + 0.12, n), np.linspace(0, TAU, m, endpoint=False)
    P = np.zeros((n, m, 3))
    for i, u in enumerate(t):
        c, o = A(0, np.sin(u) * 1.75, np.cos(u) * 1.55), A(0, np.sin(u), np.cos(u))
        k = 0.34 + 0.07 * np.sin(5 * u + 1) + 0.13 * abs(np.cos(u)) ** 3
        for j, b in enumerate(a):
            f = k * (1 + 0.15 * np.sin(3 * b + 4 * u) + 0.09 * np.sin(5 * b - 7 * u))
            P[i, j] = c + o * np.cos(b) * f + A(1, 0, 0) * np.sin(b) * f
    v, q = grid(P, True)
    out = np.mean(np.sum((v - np.stack([0 * v[:, 0], v[:, 1] * 0.86, v[:, 2] * 0.86], 1)) * q, 1))
    rock = (v, q) if out > 0 else (v.reshape(-1, 3, 3)[:, ::-1].reshape(-1, 3), -q.reshape(-1, 3, 3)[:, ::-1].reshape(-1, 3))
    buds, polyps = [], []
    for i in range(34):
        u, b = r.uniform(0.1, np.pi - 0.1), r.uniform(-2.0, 2.0)
        o = A(0, np.sin(u), np.cos(u))
        p = A(0, np.sin(u) * 1.75, np.cos(u) * 1.55) + (o * np.cos(b) + A(1, 0, 0) * np.sin(b)) * 0.38
        s = r.uniform(0.05, 0.12)
        (polyps if i % 3 == 0 else buds).append(ball(p, s * (0.6 if i % 3 == 0 else 1), 8, 10, 0.06, i))
    return [('rock', '233a92', rock, O), ('buds', 'ff6fb0', add(*buds), O), ('glow_polyps', '6cf6ff', add(*polyps), O)]


def shoal(seed=3, n=16):
    """Small fish all going along +x."""
    r = np.random.default_rng(seed)
    body, fin, eye = [], [], []
    for i in range(n):
        c, s = A(r.normal(0, 0.55), r.normal(0, 0.24), r.normal(0, 0.35)), r.uniform(0.75, 1.2)
        body.append(ball(c, A(0.085, 0.040, 0.020) * s, 8, 10))
        x = c + A(-0.075, 0, 0) * s
        q = np.array([[x, x + A(-0.055, 0.045, 0) * s, x + A(-0.035, 0, 0) * s], [x, x + A(-0.035, 0, 0) * s, x + A(-0.055, -0.045, 0) * s]])
        for t in q:
            for w in (t, t[::-1]):
                nn = np.cross(w[1] - w[0], w[2] - w[0])
                fin.append((w, np.repeat((nn / np.linalg.norm(nn))[None], 3, 0)))
        eye.append(ball(c + A(0.05, 0.010, 0) * s, A(0.012, 0.012, 0.024) * s, 6, 7))
    return [('fish', 'ffc23a', add(*body), O), ('fins', 'ff8a2a', add(*fin), O), ('eyes', '101a3a', add(*eye), O)]


def rays():
    """Shafts of daylight slanting down from the surface (their tops at y 0)."""
    r = np.random.default_rng(8)
    q = []
    for i in range(6):
        x, w, z = -2.6 + i * 1.05 + r.uniform(-0.2, 0.2), r.uniform(0.10, 0.34), r.uniform(-0.5, 0.8)
        L = r.uniform(4.0, 6.0)
        q.append(grid(np.array([[A(x + s * w * (1 + 1.3 * u) - 0.32 * L * u, -L * u, z) for s in (-1, 1)] for u in (0, 0.5, 1)])))
    return [('glow_rays', '0a2c4a', add(*q), O)]


def fin(*pts):
    """A flat fin through its corners, seen from both sides."""
    P = [A(*q) for q in pts]
    out = []
    for i in range(1, len(P) - 1):
        for w in ([P[0], P[i], P[i + 1]], [P[0], P[i + 1], P[i]]):
            n = np.cross(w[1] - w[0], w[2] - w[0])
            out.append((A(*w), np.repeat((n / max(1e-9, np.linalg.norm(n)))[None], 3, 0)))
    return add(*out)


# what lives down there, in his ultimate (deep.py). All face +x; each carries its own light
def ahead(parts):
    """Turned round: the game shows a model's +x to the left."""
    return [(n, c, (m[0] * A(-1, 1, -1), m[1] * A(-1, 1, -1)), o) for n, c, m, o in parts]


def sea(wide=44.0, n=66):
    """The top of the sea at night, seen from the air: low waves, its middle at the origin."""
    x = np.linspace(-wide / 2, wide / 2, n + 1)
    X, Z = np.meshgrid(x, x, indexing='ij')
    Y = 0.20 * np.sin(1.1 * X + 0.6 * np.sin(0.7 * Z)) + 0.14 * np.sin(1.7 * Z + 0.9 * np.sin(0.9 * X)) + 0.07 * np.sin(2.9 * X + 2.3 * Z)
    P, N = grid(np.stack([X, Y, Z], 2))
    P, N = P.reshape(-1, 3, 3)[:, ::-1].reshape(-1, 3), -N.reshape(-1, 3, 3)[:, ::-1].reshape(-1, 3)
    r = np.random.default_rng(3)
    foam = []
    for _ in range(260):                                                    # broken white along the tops
        x0, z0, l = r.uniform(-wide / 2, wide / 2), r.uniform(-wide / 2, wide / 2), r.uniform(0.25, 0.9)
        zz = np.linspace(z0, z0 + l, 7)
        xx = x0 + 0.10 * np.sin(zz * 5)
        yy = lambda X, Z: 0.03 + 0.20 * np.sin(1.1 * X + 0.6 * np.sin(0.7 * Z)) + 0.14 * np.sin(1.7 * Z + 0.9 * np.sin(0.9 * X)) + 0.07 * np.sin(2.9 * X + 2.3 * Z)
        if yy(xx, zz).mean() < 0.12: continue
        foam.append(rope(np.stack([xx, yy(xx, zz), zz], 1), 0.022 * np.sin(np.linspace(0.1, np.pi - 0.1, 7)), 4))
    return [('water', '3f86e8', (P, N), O), ('glow_foam', '2a5c80', add(*foam), O)]


def crown(n=17, seed=4):
    """Water thrown up all round by something coming out of it: 1 high, a jagged wall leaning out, its tips foam, drops off them; a jet in the middle."""
    r = np.random.default_rng(seed)
    m, k = n * 6, 12
    a = np.linspace(0, TAU, m + 1)
    tall = np.array([r.uniform(0.62, 1.0) for _ in range(n)])
    w = (a / TAU * n) % 1
    h = tall[(a / TAU * n).astype(int) % n] * (0.42 + 0.58 * np.sin(np.pi * w) ** 0.75)
    h[-1] = h[0]
    u = np.linspace(0, 1, k)
    def wall(u0, u1, off):
        U = u0 + (u1 - u0) * u[None, :]
        R = 0.50 + 0.10 * U + 0.42 * U ** 2.4 * h[:, None] + off
        return grid(np.stack([R * np.cos(a)[:, None], U * h[:, None], R * np.sin(a)[:, None]], 2))
    def both(q):
        P, N = q
        return add(q, (P.reshape(-1, 3, 3)[:, ::-1].reshape(-1, 3), -N.reshape(-1, 3, 3)[:, ::-1].reshape(-1, 3)))
    drops, jet = [], []
    for i in range(n * 3):
        b, R = r.uniform(0, TAU), r.uniform(0.75, 1.35)
        drops.append(ball((R * np.cos(b), r.uniform(0.55, 1.35), R * np.sin(b)), r.uniform(0.018, 0.055), 6, 8))
    for i in range(7):
        b, l = i * TAU / 7, r.uniform(0.7, 1.25)
        jet.append(rope([A(0.16 * np.cos(b) * (1 + q), l * q, 0.16 * np.sin(b) * (1 + q)) for q in np.linspace(0, 1, 7)], [0.17, 0.15, 0.13, 0.12, 0.11, 0.10, 0.04], 8))
    return [('glow_deep', '04205e', both(wall(0, 0.55, 0)), O), ('glow_mid', '0a3c8c', both(wall(0.50, 0.84, 0.004)), O), ('glow_foam', '6aa6c8', add(both(wall(0.80, 1.0, 0.008)), *drops), O), ('glow_jet', '14529c', add(*jet), O)]


def ripple(seed=2):
    """Foam rings running out over the sea, broken here and there: 1 across to the last."""
    r = np.random.default_rng(seed)
    out = []
    for R, w in ((0.62, 0.030), (1.0, 0.018)):
        for i in range(9):
            a0 = i * TAU / 9 + r.uniform(0, 0.2)
            a = np.linspace(a0, a0 + r.uniform(0.40, 0.66), 14)
            t = w * np.sin(np.linspace(0, np.pi, 14)) ** 0.6
            q = R + 0.018 * np.sin(a * 11)
            out.append(grid(np.stack([np.stack([(q + s * t) * np.cos(a), 0 * a, (q + s * t) * np.sin(a)], 1) for s in (1, -1)], 1)))
    P, N = add(*out)
    P = np.concatenate([P, P.reshape(-1, 3, 3)[:, ::-1].reshape(-1, 3)])
    return [('glow_foam', '3f78a4', (P, np.tile(A(0, 1, 0), (len(P), 1))), O)]


def spots(seed=8):
    """His spots alone, seen through the water: a scatter the shape of him, 1 long."""
    r = np.random.default_rng(seed)
    q = [ball((x, 0, z), r.uniform(0.016, 0.034), 6, 10) for x, z in ((r.uniform(-0.5, 0.5), r.uniform(-0.2, 0.2)) for _ in range(46)) if (x / 0.5) ** 2 + (z / 0.2) ** 2 < 1]
    return [('glow_spots', '3aa8ff', add(*q), O)]


def blast():
    """A ball of light and the ring running out from it."""
    a = np.linspace(0, TAU, 49)
    ring = rope([A(1.45 * np.cos(b), 0, 1.45 * np.sin(b)) for b in a], np.full(49, 0.05), 6)
    return [('glow_core', 'f4fcff', ball((0, 0, 0), 1.0, 18, 36), O), ('glow_ring', '9fdcff', ring, O)]


def unlit(parts):
    """With no light of its own: in the dark only what somebody carries by shows it."""
    return [(n.replace('glow_', 'own_'), c, m, o) for n, c, m, o in parts]


def dash():
    """Streaks along x, behind something going very fast."""
    r = np.random.default_rng(5)
    a, b = [], []
    for i in range(18):
        t, k, x, l = r.uniform(0, TAU), r.uniform(0.35, 1.0), r.uniform(-1.2, 0.4), r.uniform(1.4, 3.6)
        q = [A(x - l * u, k * np.cos(t), k * np.sin(t)) for u in np.linspace(0, 1, 6)]
        (a if i % 2 else b).append(rope(q, [0.012, 0.022, 0.018, 0.012, 0.007, 0.002], 5))
    return [('glow_a', '0a50ff', add(*a), O), ('glow_b', '48c0ff', add(*b), O)]


def ruins():
    """What is left of a hall nobody remembers: columns, some broken off, and a lintel between two."""
    r = np.random.default_rng(12)
    stone, weed = [], []
    def column(x, z, h, lean=0.0):
        q = [A(x + lean * u * h, h * u, z) for u in np.linspace(0, 1, 9)]
        stone.append(rope(q, [0.50, 0.36, 0.33, 0.33, 0.32, 0.32, 0.31, 0.32, 0.42], 10))
        for j in range(3):
            a, u = r.uniform(0, TAU), r.uniform(0.2, 0.9)
            c = A(x + lean * u * h + 0.34 * np.cos(a), h * u, z + 0.34 * np.sin(a))
            weed.append(rope([c + A(0.05 * np.sin(k), -0.2 * k, 0.05 * np.cos(k)) for k in range(5)], np.linspace(0.06, 0.01, 5), 6))
    for x, z, h, l in ((-6.5, 3.0, 5.2, 0.02), (-3.4, 3.4, 5.2, -0.01), (0.8, 5.0, 3.0, 0.10), (3.6, 3.6, 6.0, -0.05), (7.0, 4.4, 2.2, 0.16), (9.0, 2.6, 4.6, -0.12)):
        column(x, z, h, l)
    stone.append(rope([A(-7.2, 5.45, 3.0), A(-5.0, 5.5, 3.2), A(-2.6, 5.4, 3.4)], [0.38, 0.40, 0.38], 5))
    stone.append(rope([A(-0.8, 0.25, 1.6), A(2.0, 0.35, 2.2)], [0.36, 0.33], 10))
    return [('stone', '3a5a86', add(*stone), O), ('weed', '1f7a5a', add(*weed), O)]


ALL = dict(dash=lambda: ahead(dash()), ruins=ruins,
           sea=sea, crown=crown, ripple=ripple, spots=spots, blast=blast,
           seabed_dark=lambda: unlit(seabed()), kelp_dark=lambda: unlit(kelp()),
           seabed=seabed, kelp=kelp, fan=fan, brain=brain, arch=arch, shoal=shoal, rays=rays,
           coral=lambda: (lambda b, t: [('coral', 'ff4f9a', b, O), ('glow_tips', 'ffd0f0', t, O)])(*branches(1, 1.15, 0.085)),
           coral2=lambda: (lambda b, t: [('coral', '12b6c8', b, O), ('glow_tips', 'b8ffff', t, O)])(*branches(5, 0.85, 0.070, 3, 1.0)))
if __name__ == '__main__':
    for k in sys.argv[1:] or ALL:
        write('finn_' + k, ALL[k]())
