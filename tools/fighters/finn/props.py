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


def jelly():
    r = np.random.default_rng(4)
    bell = [ball((0, 0.10, 0), A(0.44, 0.34, 0.44), 14, 20)]
    rim = [ball((0.42 * np.cos(a), 0.02, 0.42 * np.sin(a)), 0.05, 6, 8) for a in np.linspace(0, TAU, 14, endpoint=False)]
    arms = []
    for i in range(9):
        a, k = TAU * i / 9, 0.30 if i % 2 else 0.16
        q = [A(k * np.cos(a) + 0.07 * np.sin(j * 1.1 + i), -0.05 - 0.17 * j, k * np.sin(a) + 0.07 * np.cos(j * 0.9 + i)) for j in range(9 if i % 2 else 7)]
        arms.append(rope(q, np.linspace(0.028, 0.008, len(q)), 6))
    spots = [ball((0.43 * np.sin(t) * np.cos(a), 0.10 + 0.335 * np.cos(t), 0.43 * np.sin(t) * np.sin(a)), 0.035, 6, 7) for t, a in zip(r.uniform(0.3, 1.3, 16), r.uniform(0, TAU, 16))]
    return [('bell', '8a3cff', add(*bell), O), ('glow_rim', 'ff38d8', add(*rim, *spots), O), ('glow_arms', '9a28ff', add(*arms), O)]


def swordfish():
    x = np.linspace(-1.15, 0.85, 16)
    k = np.interp(x, [-1.15, -0.8, -0.1, 0.4, 0.85], [0.035, 0.09, 0.24, 0.22, 0.06])
    body = rope([A(q, 0.02 * np.cos(q * 2), 0) for q in x], k, 14)
    bill = rope([A(0.80, 0.02, 0), A(1.2, 0.035, 0), A(1.95, 0.05, 0)], [0.06, 0.035, 0.006], 8)
    fins = add(fin((0.35, 0.18, 0), (0.05, 0.72, 0), (-0.10, 0.52, 0), (-0.35, 0.17, 0)), fin((-1.10, 0, 0), (-1.50, 0.62, 0), (-1.28, 0, 0), (-1.50, -0.58, 0)),
               fin((0.30, -0.14, 0.10), (-0.12, -0.42, 0.42), (0.05, -0.16, 0.12)), fin((0.30, -0.14, -0.10), (-0.12, -0.42, -0.42), (0.05, -0.16, -0.12)))
    line = [rope([A(q, 0.03, s * (np.interp(q, x, k) + 0.004)) for q in np.linspace(-0.95, 0.6, 12)], [0.016] * 12, 6) for s in (1, -1)]
    eyes = [ball((0.62, 0.06, s * 0.135), 0.045, 7, 8) for s in (1, -1)]
    return [('body', '24509c', body, O), ('fins', '16326e', fins, O), ('glow_bill', '58a8e0', bill, O), ('glow_line', '0ce0a8', add(*line, *eyes), O)]


def octopus(shut=False):
    head = [ball((-0.75, 0.42, 0), A(0.72, 0.60, 0.58), 14, 18), ball((-0.18, 0.10, 0), A(0.40, 0.36, 0.42), 10, 14)]
    eyes, arms, cups = [], [], []
    for s in (1, -1):
        eyes.append(ball((0.02, 0.32, s * 0.30), 0.12, 8, 10))
    for i in range(8):
        a = TAU * (i + 0.5) / 8
        o = A(0, np.cos(a), np.sin(a))
        q = []
        for j in range(13):
            u = j / 12
            if shut:                                       # wrapped round what is in front of it
                q.append(A(0.05 + 1.0 * np.sin(u * 2.6), 0, 0) + o * (0.18 + 0.66 * np.sin(u * 2.9)) + A(0, np.cos(a + 1.57), np.sin(a + 1.57)) * 0.55 * u * u)
            else:                                          # thrown open, the ends curling
                q.append(A(0.05 + 1.35 * u - 0.55 * u ** 4, 0, 0) + o * (0.18 + 1.25 * u ** 1.3) + A(0, np.cos(a + 1.57), np.sin(a + 1.57)) * 0.30 * np.sin(u * 5))
        th = np.linspace(0.15, 0.028, 13)
        arms.append(rope(q, th, 9))
        for j in range(2, 12):
            cups.append(ball(q[j] - o * th[j] * 0.75 + A(th[j] * 0.35, 0, 0), th[j] * 0.45, 6, 7))
    return [('skin', 'b0265e', add(*head, *arms), O), ('glow_cups', 'ff8418', add(*cups), O), ('glow_eyes', 'ffc810', add(*eyes), O)]


def angler(jaw=False):
    """Its hinge is at the origin: the jaw is a model of its own, so that it can open."""
    teeth = []
    n = 13
    for i in range(n):
        a = -1.25 + 2.5 * i / (n - 1)
        b = A(1.02 * np.cos(a), 0, 0.80 * np.sin(a))
        h = (0.40 if i % 2 else 0.24) * (0.7 + 0.3 * np.cos(a))
        teeth.append(rope([b, b + A(0.02, h * 0.6, 0) * (1 if jaw else -1), b + A(-0.03, h, 0) * (1 if jaw else -1)], [0.055, 0.032, 0.004], 6))
    if jaw:
        return [('skin', '2a1f4e', ball((0.28, -0.20, 0), A(0.82, 0.24, 0.80), 10, 18, 0.05, 2), O), ('mouth', '7a1436', ball((0.30, -0.10, 0), A(0.74, 0.16, 0.70), 8, 14), O), ('glow_teeth', '5c9484', add(*teeth), O)]
    body = [ball((-0.45, 0.42, 0), A(1.10, 0.80, 0.82), 16, 22, 0.05, 1), ball((0.35, 0.30, 0), A(0.70, 0.36, 0.76), 10, 16, 0.05, 3)]
    fins = add(fin((-1.45, 0.45, 0), (-2.15, 1.05, 0), (-1.95, 0.42, 0), (-2.15, -0.25, 0)), fin((-0.4, 1.15, 0), (-1.0, 1.65, 0), (-1.2, 0.95, 0)), fin((-0.4, 0.25, 0.78), (-1.0, 0.0, 1.35), (-0.8, 0.45, 0.80)), fin((-0.4, 0.25, -0.78), (-1.0, 0.0, -1.35), (-0.8, 0.45, -0.80)))
    stalk = rope([A(0.15, 1.05, 0), A(0.45, 1.62, 0), A(1.05, 1.85, 0), A(1.55, 1.60, 0)], [0.05, 0.04, 0.03, 0.024], 7)
    eyes = [ball((0.42, 0.62, s * 0.58), 0.13, 8, 10) for s in (1, -1)]
    return [('skin', '2a1f4e', add(*body, stalk), O), ('fins', '45307a', fins, O), ('mouth', '7a1436', ball((0.30, 0.10, 0), A(0.70, 0.16, 0.66), 8, 14), O), ('glow_teeth', '5c9484', add(*teeth), O),
            ('glow_lamp', 'd08a14', ball((1.60, 1.52, 0), 0.20, 10, 12), O), ('glow_eyes', 'd01810', add(*eyes), O)]


def currents(seed=0, n=5):
    """Streaks of water going round (radius 1, height 0 to 1), bright at the front and thin behind."""
    r = np.random.default_rng(seed)
    a, b = [], []
    for i in range(n):
        s, h, l, k = r.uniform(0, TAU), (i + 0.5) / n + r.uniform(-0.06, 0.06), r.uniform(1.3, 2.6), r.uniform(0.92, 1.08)
        q = [A(k * np.cos(s + l * u), h + 0.10 * u, k * np.sin(s + l * u)) for u in np.linspace(0, 1, 22)]
        (a if i % 2 else b).append(rope(q, 0.016 * np.sin(np.linspace(0.05, 2.6, 22)) + 0.002, 6))
    return [('glow_a', '0a50ff', add(*a), O), ('glow_b', '22a4ff', add(*b), O)]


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


ALL = dict(jelly=jelly, swordfish=lambda: ahead(swordfish()), octopus=lambda: ahead(octopus()), octopus_shut=lambda: ahead(octopus(True)), angler=lambda: ahead(angler()), angler_jaw=lambda: ahead(angler(True)), currents=currents, currents2=lambda: currents(7, 7), dash=lambda: ahead(dash()), ruins=ruins,
           seabed=seabed, kelp=kelp, fan=fan, brain=brain, arch=arch, shoal=shoal, rays=rays,
           coral=lambda: (lambda b, t: [('coral', 'ff4f9a', b, O), ('glow_tips', 'ffd0f0', t, O)])(*branches(1, 1.15, 0.085)),
           coral2=lambda: (lambda b, t: [('coral', '12b6c8', b, O), ('glow_tips', 'b8ffff', t, O)])(*branches(5, 0.85, 0.070, 3, 1.0)))
if __name__ == '__main__':
    for k in sys.argv[1:] or ALL:
        write('finn_' + k, ALL[k]())
