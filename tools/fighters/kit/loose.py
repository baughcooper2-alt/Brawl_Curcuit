"""Physics for what hangs off a fighter (tendrils, cloth, feathers): chains of bones swung by verlet integration, bent back toward
their own rest shape, kept to length and pushed out of the body. The game's version of the same maths is FighterView's springs."""
import numpy as np


class Chain:
    """joints: (n + 1, 3) in the bind pose; bones: their n names; root: what they hang from. stiff: how hard each joint pulls back to
    its rest bend a frame (0..1, root and tip); drag: speed lost a frame; weight: gravity's share; wind: the wind's share;
    fat: how far it keeps off the body; hits: names of the body shapes it can touch; links: a neighbour chain it is sewn to;
    sag: 0, it was sculpted hanging (only a tilt from there pulls on it) .. 1, all of its weight pulls; limit: how far (degrees) each joint may leave
    its rest bend; out: the side (bind pose) it always leaves a shape by, or None for the nearest: a coat's skirt never slips in between the legs.
    hz: makes it heavy flesh, not a rag (stiff and drag then do nothing): each joint wobbles about its rest bend so many times a second (root, tip),
    measured from the joint above it. damp: how soon that dies away (0 never, 1 with no wobble at all); throw: the share of its root's jolts that
    throws it (it rides along with the rest); late: how many seconds a jolt takes to run down it from root to tip; limit is then a bend it eases
    up to, never a stop. How many bones it has makes no difference to how far it swings.
    swim: it is alive: a wave of its own runs down it from the root, on top of all that. (reach: how far the tip goes; hz; waves: how many of them
    lie along it at once; plane: the way it sways, degrees about it; phase: where it starts, 0..1)."""

    def __init__(self, joints, bones, root, stiff=(0.10, 0.04), drag=0.06, weight=1.0, wind=0.0, fat=0.01, hits=(), links=(), sag=0.0, limit=None, out=(0, 0, 0), hz=None, damp=0.3, throw=0.0, late=0.0, swim=None):
        self.j, self.bones, self.root = np.asarray(joints, float), list(bones), root
        self.n = len(bones)
        self.stiff = np.linspace(*stiff, self.n)
        self.drag, self.weight, self.wind, self.fat, self.hits, self.links = drag, weight, wind, fat, tuple(hits), tuple(links)
        self.sag, self.limit, self.out = sag, limit, np.asarray(out, float)
        self.hz, self.damp, self.throw, self.late = None if hz is None else np.linspace(*hz, self.n), damp, throw, late
        self.len = np.linalg.norm(np.diff(self.j, axis=0), axis=1)
        self.swim = swim
        if swim:                                                 # which way each link sways: two directions square to it, carried along the curve without twisting
            d = np.diff(self.j, axis=0) / self.len[:, None]
            a = np.radians(swim[3])
            e = np.cross(d[0], [0, 1, 0]) * np.cos(a) + np.cross(d[0], np.cross(d[0], [0, 1, 0])) * np.sin(a)
            self.ways = []
            for i in range(self.n):
                e = e if i == 0 else turn(d[i - 1], d[i]) @ e
                e = e / np.linalg.norm(e)
                self.ways.append((d[i], e, np.cross(d[i], e)))

    def wave(self, t, whole=None):
        """Its own wave at t seconds: the way each link points (bind pose). Never sideways at the root, but soon after it: its thick end flexes too; the
        second, slower sway across it keeps it from tracing the same line twice. whole: a loop's length, which it must close on."""
        reach, hz, waves, _, phase = self.swim
        s = np.concatenate([[0], np.cumsum(self.len)]) / self.len.sum()
        side = []
        for f, w, r, p in ((hz, waves, reach, phase), (hz * 0.62, waves * 0.8, reach * 0.6, phase * 1.7 + 0.2)):
            if whole:
                n = max(1, round(f * whole))
                r, f = r * min(1, f * whole / n), n / whole      # (a loop too short for it: it does as much less as it must go faster)
            side.append(np.diff(r * s * (2 - s) * np.sin(2 * np.pi * (f * t - w * s + p))) / self.len)
        return [d + a * u + b * v for (d, u, v), a, b in zip(self.ways, *side)]


def turn(a, b):
    """The smallest turn that takes direction a to direction b."""
    a, b = a / max(1e-12, np.linalg.norm(a)), b / max(1e-12, np.linalg.norm(b))
    v, c = np.cross(a, b), a @ b
    if c < -0.9999:
        x = np.cross(a, [1, 0, 0] if abs(a[0]) < 0.9 else [0, 1, 0])
        x /= np.linalg.norm(x)
        return 2 * np.outer(x, x) - np.eye(3)
    K = np.array([[0, -v[2], v[1]], [v[2], 0, -v[0]], [-v[1], v[0], 0]])
    return np.eye(3) + K + K @ K / (1 + c)


def simulate(chains, frames, body, rest, loop=False, warm=40, wind=None, sub=3, gravity=9.8, scale=1.75, bend=None, floor=None):
    """frames: [(D, H)] every frame's bone turns and places (from poser.solve). body(D, H): {name: (a, b, ra, rb)} capsules in the way.
    rest: bind places of the bones. wind(f): m/s^2. bend(f): {chain: (a turn of its rest shape about its root, a further turn at every joint after)}: a coat flung out, its hem flicking up. scale: how many real metres one of his is (he hangs like a big man, not a doll).
    floor: how high the ground is, or None.
    Returns [{bone: turn from the bind pose, in the world}] a frame."""
    dt, N, names = 1 / 60 / sub, len(frames), list(chains)
    C = [chains[n] for n in names]
    row, m = {n: i for i, n in enumerate(names)}, max(c.n for c in C)
    pad = lambda f, k: np.array([[f(c, min(i, k(c) - 1)) for i in range(m)] for c in C], float)
    link, size = pad(lambda c, i: c.j[i + 1] - c.j[i], lambda c: c.n), pad(lambda c, i: c.len[i], lambda c: c.n)
    hold = 1 - (1 - pad(lambda c, i: c.stiff[i], lambda c: c.n)) ** (1 / sub)
    many = np.array([c.n for c in C])
    of = lambda a: np.array([getattr(c, a) for c in C], float)[:, None]
    slip, sag, blow, fat = (1 - of('drag')) ** (1 / sub), of('sag'), of('wind') / scale, of('fat')
    fall = np.array([0, 0, -gravity / scale]) * of('weight')
    most = np.radians([c.limit or 180 for c in C])
    start = np.array([c.j[0] - rest[c.root] for c in C])
    outer = np.array([c.out for c in C])
    flesh = np.array([c.hz is not None for c in C])
    rate = 2 * np.pi * pad(lambda c, i: 0 if c.hz is None else c.hz[i], lambda c: c.n)
    calm = np.exp(-2 * of('damp') * rate * dt)
    give = (5 / many)[:, None] ** 2
    long = np.linalg.norm(link, axis=2, keepdims=True)
    alive = [n for n, c in enumerate(C) if c.swim]
    off, speed = np.zeros((len(C), m, 3)), np.zeros((len(C), m, 3))             # flesh: how far each joint is off its rest bend, and how fast
    jolt = _jolts(C, frames, rest, m, loop)
    late = of('late') * pad(lambda c, i: c.len[:i + 1].sum() / c.len.sum(), lambda c: c.n) * 60
    rows = np.arange(len(C))[:, None], np.arange(m)[None]
    roots = sorted({c.root for c in C})
    root = np.array([roots.index(c.root) for c in C])
    sewn = np.array([(row[n], row[o], i + 1, share, np.linalg.norm(chains[o].j[i + 1] - c.j[i + 1])) for n, c in chains.items() for o, share in c.links for i in range(min(c.n, chains[o].n))]).reshape(-1, 5)
    sa, sb, si = sewn[:, :3].T.astype(int)
    run = ([0] * warm if not loop else list(range(N - 1)) * max(1, int(np.ceil(warm / max(1, N - 1))))) + list(range(N))
    keep, out, prev, x, v = len(run) - N, [], frames[run[0]], None, None
    spin = lambda M, q: np.einsum('nij,nj->ni', M, q)
    for step, f in enumerate(run):
        (D1, H1), (D0, H0) = frames[f], prev
        w = np.zeros(3) if wind is None else np.asarray(wind(f), float)
        caps = body(D1, H1)
        near = [np.array(z, float) for z in zip(*caps.values())]
        touch = np.array([[h in c.hits for h in caps] for c in C])
        bent = bend(f) if bend else {}
        lean = np.array([bent[n][0] if n in bent else np.eye(3) for n in names])
        curl = np.array([bent[n][1] if n in bent else np.eye(3) for n in names])
        for k in range(1, sub + 1):
            u = k / sub
            way = link.copy()
            for n in alive:
                q = np.array(C[n].wave((step - keep + u - 1) / 60, (N - 1) / 60 if loop else None))
                way[n, :C[n].n] = _unit(q) * long[n, :C[n].n]
            R = np.array([D1[r] if u == 1 else _mid(D0[r], D1[r], u) for r in roots])[root]
            base = np.array([H0[r] + (H1[r] - H0[r]) * u for r in roots])[root] + spin(R, start)
            P = R @ lean
            if x is None:
                x = np.concatenate([base[:, None], base[:, None] + np.cumsum(np.einsum('nij,nkj->nki', P, way), 1)], 1)
                v = np.zeros_like(x)
            at = step - keep + u - 1 - late                          # (what each joint feels now is what its root did a moment ago)
            quiet = (at < 0)[..., None] & (not loop)                 # (before a clip begins, nothing)
            at = at % (N - 1) if loop else np.clip(at, 0, N - 1)
            i0 = at.astype(int)
            felt = jolt[(i0, *rows)] + (jolt[(np.minimum(i0 + 1, N - 1), *rows)] - jolt[(i0, *rows)]) * (at - i0)[..., None]
            felt = np.where(quiet, 0, felt)
            old = x.copy()
            away = spin(R, outer)
            g = fall - (1 - sag) * spin(R, fall) + w * blow
            x = x + v * dt * slip[:, None] + (g * dt * dt)[:, None]
            x[:, 0] = base
            for i in range(m):
                if i:
                    P = P @ curl
                d0 = spin(P, way[:, i])
                q = x[:, i + 1] + (x[:, i] + d0 - x[:, i + 1]) * hold[:, i, None]
                to = x[:, i] + d0
                speed[:, i] = (speed[:, i] + ((g - felt[:, i]) * give - rate[:, i, None] ** 2 * off[:, i]) * dt) * calm[:, i, None]
                off[:, i] += speed[:, i] * dt
                far, room = np.linalg.norm(off[:, i], axis=1), size[:, i] * most
                q = np.where(flesh[:, None], to + off[:, i] * (np.tanh(far / room) * room / np.maximum(1e-9, far))[:, None], q)
                q = free = _reach(x[:, i], q, size[:, i])
                for part in (0.5, 1.0, 1.0):                         # (the middle of the link, then its end; twice, where two shapes meet)
                    q = q + _out(x[:, i] + (q - x[:, i]) * part, near, fat, touch, away) / part
                if floor is not None:
                    q[:, 2] = np.maximum(q[:, 2], floor + 0.006)
                a, b = _unit(d0), _unit(q - x[:, i])
                far = np.arccos(np.clip((a * b).sum(1), -1, 1)) > most
                side = _unit(b - a * (a * b).sum(1, keepdims=True))
                b = np.where(far[:, None], a * np.cos(most)[:, None] + side * np.sin(most)[:, None], b)
                x[:, i + 1] = x[:, i] + b * size[:, i, None]
                hit = x[:, i + 1] - free                             # (what it touches stops it: flesh does not bounce)
                off[:, i] += hit
                n = _unit(hit)
                speed[:, i] -= np.minimum(0, (speed[:, i] * n).sum(1, keepdims=True)) * n
                P = _turns(a, b) @ P
                if k == sub:
                    W = P @ _turns(_unit(link[:, i]), _unit(way[:, i]))
                    now = W if i == 0 else np.concatenate([now, W])
            v = (x - old) / dt
            if len(sewn):                                            # cloth: neighbours keep their distance
                d = x[sb, si] - x[sa, si]
                L = np.linalg.norm(d, axis=1)
                e = d * (np.maximum(0, L - sewn[:, 4] * 1.05) / np.maximum(1e-9, L) * 0.5 * sewn[:, 3])[:, None]
                np.add.at(x, (sa, si), e)
                np.add.at(x, (sb, si), -e)
        prev = (D1, H1)
        if step >= keep:
            out.append({b: now[i * len(C) + n] for n, c in enumerate(C) for i, b in enumerate(c.bones)})
    return out


def _jolts(C, frames, rest, m, loop):
    """How hard each joint would be shaken, a frame, if its chain were stiff: (frames, chains, joints, 3), units / s^2, its throw's share."""
    p = np.zeros((len(frames), len(C), m, 3))
    for n, c in enumerate(C):
        if c.hz is not None:
            j = c.j[1:] - rest[c.root]
            p[:, n, :c.n] = [H[c.root] + j @ D[c.root].T for D, H in frames]
    ends = lambda q: np.concatenate([q[-2:-1], q, q[1:2]] if loop else [q[:1], q, q[-1:]])
    a = np.diff(ends(p), 2, axis=0) * 3600
    a = (ends(a)[:-2] + 2 * a + ends(a)[2:]) / 4                     # (soft flesh takes a knock softly)
    return a * np.array([c.throw for c in C])[:, None, None]


_unit = lambda q: q / np.maximum(1e-9, np.linalg.norm(q, axis=-1, keepdims=True))
_reach = lambda a, b, size: a + _unit(b - a) * size[:, None]


def _turns(a, b):
    """The shortest turns taking unit vectors a to b."""
    c, w = (a * b).sum(1), np.cross(a, b)
    K = np.zeros((len(a), 3, 3))
    K[:, 0, 1], K[:, 0, 2], K[:, 1, 0], K[:, 1, 2], K[:, 2, 0], K[:, 2, 1] = -w[:, 2], w[:, 1], w[:, 2], -w[:, 0], -w[:, 1], w[:, 0]
    return np.eye(3) + K + K @ K / np.maximum(1e-6, 1 + c)[:, None, None]


def _out(q, shapes, fat, touch, away):
    """The way out of the capsule each q is deepest in (nothing if it is in none it can touch): the nearest, or on its `away` side."""
    a, b, ra, rb = shapes
    ab, qa = b - a, q[:, None] - a
    t = np.clip((qa * ab).sum(2) / np.maximum(1e-9, (ab * ab).sum(1)), 0, 1)
    o = qa - ab * t[..., None]
    L = np.sqrt((o * o).sum(2))
    r = ra + (rb - ra) * t + fat
    i, n = np.where(touch, r - L, 0).argmax(1), np.arange(len(q))
    o, r, hit = o[n, i], r[n, i], touch[n, i] & (r[n, i] > L[n, i])
    side = o - 2 * np.minimum(0, (o * away).sum(1, keepdims=True)) * away
    return np.where(hit[:, None], _unit(side) * r[:, None] - o, 0)


def _mid(a, b, u):
    r = b @ a.T
    ang = np.arccos(np.clip((np.trace(r) - 1) / 2, -1, 1))
    ax = np.array([r[2, 1] - r[1, 2], r[0, 2] - r[2, 0], r[1, 0] - r[0, 1]])
    n = np.linalg.norm(ax)
    if ang < 1e-4 or n < 1e-9:
        return b
    ax, t = ax / n, ang * u
    K = np.array([[0, -ax[2], ax[1]], [ax[2], 0, -ax[0]], [-ax[1], ax[0], 0]])
    return (np.eye(3) + np.sin(t) * K + (1 - np.cos(t)) * K @ K) @ a
