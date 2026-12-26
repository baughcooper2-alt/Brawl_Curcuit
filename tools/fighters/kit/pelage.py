"""Fur the way Kaiser's is done: a smooth sculpted body whose strands are painted along the way the hair lies, in broken light
and dark, with small tufts sculpted only where the outline wants them (elbows, cuffs, cheeks)."""
import numpy as np

from sdf import cone, fbm, frame, noise, norm, smooth, spike

mix = lambda a, b, t: a + (b - a) * np.clip(np.asarray(t, float), 0, 1)[..., None]


def strands(p, flow, scale=1.0):
    """flow: (from, to, radius) segments, hair lying from the first point to the second. Returns strand, clump (0..1), wide (0..1)."""
    d = np.stack([cone(a, b, r, r)(p) for a, b, r in flow])
    o = np.argsort(d, 0)[:2]
    k = np.arange(len(p))
    d0, d1 = d[o[0], k], d[o[1], k]
    w1 = 0.5 * smooth(0.030, 0.0, d1 - d0)                               # (two flows run into each other, no seam between them)
    out = [np.zeros(len(p)) for _ in range(3)]
    for lay, wt in ((o[0], 1 - w1), (o[1], w1)):
        for i, (a, b, r) in enumerate(flow):
            s = (lay == i) & (wt > 0.001)
            if not s.any():
                continue
            q = (p[s] - np.asarray(a, float)) @ frame(np.asarray(b, float) - np.asarray(a, float))
            q = q + (fbm(q * 28 + 5, 11, 2)[:, None] - 0.5) * np.array([0.008, 0.008, 0.0])
            out[0][s] += wt[s] * fbm(q * np.array([520, 520, 40]) * scale, 3 + i, 2)
            out[1][s] += wt[s] * fbm(q * np.array([150, 150, 24]) * scale, 40 + i, 2)
            out[2][s] += wt[s] * noise(q * np.array([60, 60, 9]) * scale, 80 + i)
    c = 1 + 0.55 * w1 * 2                                                # (blending flattens the noise: put its contrast back)
    return np.clip((out[0] - 0.5) * 1.7 * c + 0.5, 0, 1), np.clip((out[1] - 0.5) * 1.8 * c + 0.5, 0, 1), out[2]


def coat(p, flow, deep, mid, light, scale=1.0, dark=None, part=0.55):
    """Colour, height, roughness, metal of the fur."""
    st, cl, wd = strands(p, flow, scale)
    tone = 0.58 * st + 0.42 * cl + 0.30 * (wd - 0.5)
    c = mix(deep, mid, smooth(0.10, 0.48, tone))
    c = mix(c, light, smooth(0.52, 0.94, tone) * 0.85)
    if dark is not None:
        c = mix(c, dark, part * smooth(0.36, 0.12, cl * 0.6 + wd * 0.4))   # the parting between clumps
    return c, (st - 0.5) * 0.0010 + (cl - 0.5) * 0.0026, np.full(len(p), 0.86), 0.0


def tufts(f, at, way, out, length, r, k=0.020):
    """A row of small points of fur: at (points on the body), way (the way each lies), out (how far each stands off)."""
    for a, w, o in zip(np.atleast_2d(at), np.atleast_2d(way), np.atleast_2d(out)):
        d = norm(np.asarray(w, float))
        a = np.asarray(a, float)
        f.add(spike(tuple(a), tuple(a + d * length + np.asarray(o, float)), r), k)


def cuff(f, c, R, axis, rx, ry, n, length, r, out=0.012, turn=0.0, k=0.018, keep=None):
    """Tufts all round a limb, hanging over the end of its fur. R: the limb's frame (x, y across)."""
    for j in range(n):
        th = 2 * np.pi * (j + turn) / n
        u = R[:, 0] * np.cos(th) + R[:, 1] * np.sin(th)
        a = np.asarray(c, float) + R[:, 0] * np.cos(th) * rx + R[:, 1] * np.sin(th) * ry
        if keep is None or keep(a, th):
            j2 = 1 + 0.22 * np.sin(j * 2.4 + turn * 9)
            tufts(f, a, axis, u * out, length * j2, r)


# --- Hair: thin feathered wisps laid over the body like shingles, shaded with the body under them -----------------------------------
TILES = 24
ROWS = ((0.0, 0.30), (0.28, 0.88), (0.62, 1.0))                              # (along, how wide)


def _tip_lengths(k):
    r = np.random.default_rng(900 + k)
    v = r.uniform(0.74, 0.94, 3)
    v[r.integers(3)] = 1.0
    return v


def _shape(k):
    """One wisp's points as (along, across): three rows of four, then three points."""
    p = [(t, x * w) for t, w in ROWS for x in (-1, -0.36, 0.36, 1)]
    for x, t in zip((-0.72, 0.02, 0.72), _tip_lengths(k)):
        p.append((t, x * 0.94))
    return np.array(p)


FACES = [(r * 4 + j, r * 4 + j + 1, r * 4 + j + 5, r * 4 + j + 4) for r in range(2) for j in range(3)] + [(8 + j, 9 + j, 12 + j) for j in range(3)]


def tiles(length=0.09, width=0.042, at=(5.0, 5.0, 0.0)):
    """The wisps' own pictures: each laid out flat, far off the body, to be painted once and used by all of its kind."""
    v, f, a = [], [], []
    for k in range(TILES):
        o = np.array(at, float) + ((k % 6) * 0.12, 0, (k // 6) * 0.16)
        s = [(0, -1), (0, 1), (1.02, 1), (1.02, -1)]
        f.append(tuple(range(len(v), len(v) + 4)))
        for t, x in s:
            v.append(o + np.array([x * width / 2, 0, -t * length]))
            a.append((t, x, k, 0))
    return np.array(v), f, np.array(a, float)


def paint_tile(a, lo, mid, hi, dark):
    """A wisp: fine hairs running in toward the points, dark at the root where the one above lies over it, light at the ends."""
    t, x, k = a[:, 0], a[:, 1], np.round(a[:, 2])
    bend = x + 0.10 * np.sin(k * 2.1 + t * 2.6)
    fan = bend * (1.0 + 0.22 * t)
    o = np.zeros(len(t))
    s1 = noise(np.stack([fan * 30 + k * 9.7, t * 2.4 + k, o], 1), 61)
    s2 = noise(np.stack([fan * 13 + k * 5.1, t * 1.6 + k, o], 1), 62)
    s3 = noise(np.stack([fan * 4.5 + k * 3.3, t * 1.0 + k, o], 1), 63)
    st = np.clip((0.45 * s1 + 0.35 * s2 + 0.20 * s3 - 0.5) * 2.3 + 0.5, 0, 1)
    var = 0.16 * (np.random.default_rng(5).random(TILES)[k.astype(int) % TILES] - 0.5)
    tone = np.clip(st + var, 0, 1)
    c = mix(lo, mid, smooth(0.08, 0.55, tone))
    c = mix(c, hi, smooth(0.50, 0.95, tone) * (0.25 + 0.75 * smooth(0.15, 0.85, t)))
    c = c * (1 - 0.24 * smooth(0.55, 0.0, t + 0.40 * (s2 - 0.5)))[:, None]
    c = mix(c, dark, 0.50 * smooth(0.30, 0.08, tone) * smooth(1.0, 0.5, t))
    return c, (st - 0.5) * 0.0022, np.full(len(t), 0.85), 0.0


def hair(fn, body, flow, seed, gap, length, width, lift, where=None, way=None, sink=0.006):
    """Wisps over a mesh. fn: the body's shape; body: (v, f) of it; gap: metres between roots; length, width, lift: numbers, or
    functions of the root points; where: which points grow any; way: extra direction (points, along) -> along.
    Returns vertices, faces, (along, across, tile), roots, normals."""
    from sdf import grad, project
    rng = np.random.default_rng(seed)
    v, f = np.asarray(body[0], float), np.array([q[:3] for q in body[1]] + [(q[0], q[2], q[3]) for q in body[1] if len(q) == 4])
    A3 = v[f]
    ar = np.linalg.norm(np.cross(A3[:, 1] - A3[:, 0], A3[:, 2] - A3[:, 0]), axis=1) / 2
    n = int(ar.sum() / gap ** 2 * 9)
    i = rng.choice(len(f), n, p=ar / ar.sum())
    r1, r2 = np.sqrt(rng.random(n)), rng.random(n)
    P = A3[i, 0] * (1 - r1)[:, None] + A3[i, 1] * (r1 * (1 - r2))[:, None] + A3[i, 2] * (r1 * r2)[:, None]
    if where is not None:
        P = P[where(P)]
    val = lambda z, q: np.asarray(z(q), float) if callable(z) else np.full(len(q), float(z))
    # evenly spread: keep a point if no kept one is nearer than its gap (by cells)
    g = gap * val(length, P) / np.max(val(length, P))
    g = np.maximum(g, gap * 0.45)
    cell, kept, grid = gap, [], {}
    for j, p in enumerate(P):
        c = tuple(np.floor(p / cell).astype(int))
        ok = True
        for dx in (-1, 0, 1):
            for dy in (-1, 0, 1):
                for dz in (-1, 0, 1):
                    for m in grid.get((c[0] + dx, c[1] + dy, c[2] + dz), ()):
                        if ((P[m] - p) ** 2).sum() < g[j] * g[j]:
                            ok = False
                            break
                    if not ok: break
                if not ok: break
            if not ok: break
        if ok:
            kept.append(j)
            grid.setdefault(c, []).append(j)
    P = P[kept]
    m = len(P)
    # the way each lies: the nearest flows' directions, off the surface's slope
    d = np.stack([cone(a, b, r, r)(P.astype(np.float32)) for a, b, r in flow])
    w = np.exp(-(d - d.min(0)) / 0.018)
    D = np.stack([norm(np.asarray(b, float) - np.asarray(a, float)) for a, b, _ in flow])
    F = (w[:, :, None] * D[:, None]).sum(0)
    if way is not None:
        F = way(P, F)
    F = F / np.maximum(1e-9, np.linalg.norm(F, axis=1, keepdims=True))
    N = grad(fn, P.astype(np.float32)).astype(float)
    N /= np.maximum(1e-9, np.linalg.norm(N, axis=1, keepdims=True))
    N0 = N.copy()
    F = F + rng.normal(0, 0.16, F.shape)
    tang = lambda F, N: (lambda q: q / np.maximum(1e-9, np.linalg.norm(q, axis=1, keepdims=True)))(F - N * (F * N).sum(1, keepdims=True))
    F = tang(F, N)
    L, W, H = val(length, P) * rng.uniform(0.82, 1.2, m), val(width, P) * rng.uniform(0.85, 1.18, m), val(lift, P) * rng.uniform(0.6, 1.5, m)
    k = rng.integers(TILES, size=m)
    S = np.stack([_shape(q) for q in range(TILES)])[k]                        # (m, 15, 2)
    # the middle line walks along the body; each point then sits its height off it
    ts = np.array([0, 0.15, 0.30, 0.46, 0.62, 0.8, 1.0])
    C, NN, FF = [P.copy()], [N.copy()], [F.copy()]
    q, nn, ff = P.copy(), N, F
    for a, b in zip(ts, ts[1:]):
        q = q + ff * (L * (b - a))[:, None]
        q2, n2 = project(fn, q.astype(np.float32), 0.0, 5)
        ok = (np.linalg.norm(q2 - q, axis=1) < L * 0.16)[:, None]              # (off an edge it carries straight on)
        q = np.where(ok, q2, q).astype(float)
        nn = np.where(ok, 0.4 * nn + 0.6 * n2, nn).astype(float)
        nn /= np.maximum(1e-9, np.linalg.norm(nn, axis=1, keepdims=True))
        ff = tang(ff, nn)
        C.append(q.copy()); NN.append(nn.copy()); FF.append(ff.copy())
    C, NN, FF = (np.stack(z, 1) for z in (C, NN, FF))
    t = S[:, :, 0]
    j = np.clip(np.searchsorted(ts, t, 'right') - 1, 0, len(ts) - 2)
    u = ((t - ts[j]) / (ts[j + 1] - ts[j]))[..., None]
    R = np.arange(m)[:, None]
    lerp = lambda Z: Z[R, j] * (1 - u) + Z[R, j + 1] * u
    c, n1, f1 = lerp(C), lerp(NN), lerp(FF)
    side = np.cross(n1, f1)
    side /= np.maximum(1e-9, np.linalg.norm(side, axis=2, keepdims=True))
    x = S[:, :, 1]
    up = -sink * (1 - t) ** 2 + 0.002 + H[:, None] * t ** 1.5 - 0.10 * W[:, None] * x * x * (1 - 0.6 * t)
    V = c + side * (x * W[:, None] / 2)[..., None] + n1 * up[..., None]
    nrm = n1 + 0.22 * side * x[..., None] + 0.18 * f1 * t[..., None]          # (lit as the body is, a little round of its own)
    nrm /= np.linalg.norm(nrm, axis=2, keepdims=True)
    fa = [tuple(15 * b + z for z in q) for b in range(m) for q in FACES]
    a4 = np.stack([t, x, np.repeat(k[:, None], 15, 1).astype(float), np.zeros_like(t)], 2)
    # wound to face out
    b0 = V[0]
    if np.cross(b0[1] - b0[0], b0[4] - b0[0]) @ nrm[0, 0] < 0:
        fa = [q[::-1] for q in fa]
    return V.reshape(-1, 3), fa, a4.reshape(-1, 4), np.repeat(P[:, None], 15, 1).reshape(-1, 3), nrm.reshape(-1, 3)


# --- Fur in short painted strokes: rows of small tapering clumps, each its own tone, the row above lying over the one below ----------
def painted(p, n, flow, dark, base, light, wide=0.013, long=0.050, patch=0.5, seed=0):
    """Colour, height, roughness, metal of short fur in long tapering brush strokes. light: the strokes that catch the light, in
    drifts over the tops of his muscles (patch: how much of him). wide, long: a stroke's size."""
    d = np.stack([cone(a, b, r, r)(p) for a, b, r in flow])
    o = np.argsort(d, 0)[:2]
    ix = np.arange(len(p))
    w1 = 0.5 * smooth(0.034, 0.0, d[o[1], ix] - d[o[0], ix])
    big, mid, fine = np.zeros(len(p)), np.zeros(len(p)), np.zeros(len(p))
    for lay, wt in ((o[0], 1 - w1), (o[1], w1)):
        for i in np.unique(lay):
            a, b, r = flow[i]
            s = (lay == i) & (wt > 0.001)
            if not s.any():
                continue
            q = (p[s] - np.asarray(a, float)) @ frame(np.asarray(b, float) - np.asarray(a, float))
            q = q + (np.stack([noise(q * 17 + 9 * j, 11 + j) for j in range(3)], 1) - 0.5) * np.array([0.022, 0.022, 0.0])
            big[s] += wt[s] * noise(q / np.array([wide, wide, long]), 40 + i + seed)
            mid[s] += wt[s] * noise(q / np.array([wide * 0.45, wide * 0.45, long * 0.7]), 60 + i + seed)
            fine[s] += wt[s] * noise(q / np.array([wide * 0.16, wide * 0.16, long * 0.5]), 80 + i + seed)
    k = 1 + 0.9 * w1                                                    # (blending flattens the noise: put its contrast back)
    big, mid, fine = (np.clip((x - 0.5) * k * g + 0.5, 0, 1) for x, g in ((big, 1.3), (mid, 1.35), (fine, 1.4)))
    drift = noise(p * 8 + seed, 31 + seed) * 0.72 + 0.28 * noise(p * 20, 37)
    lit = smooth(0.34, 0.72, drift + 0.16 * (n[:, 2] * 0.7 + np.abs(n[:, 0]) * 0.4 - 0.2) + (patch - 0.5) * 0.5)
    tone = 0.46 * big + 0.34 * mid + 0.20 * fine
    warm = lit * smooth(0.44, 0.70, tone)
    c = mix(dark, base, 0.30 + 0.70 * smooth(0.22, 0.50, tone))
    c = mix(c, light, 0.80 * warm)
    c = mix(c, np.clip(light * 1.22, 0, 1), 0.45 * lit * smooth(0.66, 0.84, tone))
    return c, (big - 0.5) * 0.0022 + (mid - 0.5) * 0.0016 + (fine - 0.5) * 0.0006, np.full(len(p), 0.86), 0.0


# --- Worn metal and leather on a sculpted piece ------------------------------------------------------------------------------------
def edges(fn, p, e=0.0045):
    """How sharply a sculpted shape turns outward here (0 flat, 1 an edge) and inward (0..1): where paint wears, where dirt sits."""
    p = p.astype(np.float32)
    s = sum(fn(p + np.float32(d) * e * np.float32(k)) for d in np.eye(3) for k in (1, -1)) / 6 - fn(p)
    s = s / e
    return smooth(0.10, 0.34, s), smooth(-0.06, -0.26, s)
