"""Shapes only Maverick needs: feathers, fleece, surfaces said as an equation, and lines laid on a surface."""
import numpy as np

from anatomy import A, unit
from forms import curve
from sdf import Shape, cone, ell, smax, smin, smooth

TAU = 2 * np.pi
S = lambda fn, f: Shape(fn, f.lo, f.lo + f.vox * (f.n - 1))
BLADE = ([0, .12, .30, .50, .70, .86, .95, 1], [.66, .80, .97, 1.0, .84, .53, .27, .06])         # how a feather's width runs from root to tip


def whole(f, fn, join=np.minimum):
    f._op(S(fn, f), lambda a, b: join(a, np.minimum(b, f.far)), 0)
    return f


def thin(f, near, fn, reach=.045):
    """A shape that only lies close to another one's surface: worked out there and nowhere else."""
    def g(p):
        d = np.full(len(p), f.far, np.float32)
        i = np.nonzero(np.abs(near(p)) < reach)[0]
        d[i] = fn(p[i])
        return d
    return whole(f, g)


def implicit(f, fn):
    """Adds a surface said as fn(p) = 0 (negative inside), turned into metres by its own slope on the grid."""
    ax = [f.lo[i] + f.vox * np.arange(f.n[i], dtype=np.float32) for i in range(3)]
    g = np.stack(np.meshgrid(*ax, indexing='ij'), -1).reshape(-1, 3)
    v = fn(g).reshape(f.n)
    s = np.sqrt(sum(x * x for x in np.gradient(v, f.vox)))
    return np.clip(v / np.maximum(s, 1e-3), -f.far, f.far).astype(np.float32)


def along(p, P):
    """The nearest place on a line of points: its number (with fraction), and the offset from it."""
    p = np.asarray(p, float)
    best, at, off = np.full(len(p), 9.0), np.zeros(len(p)), np.zeros((len(p), 3))
    for i in range(len(P) - 1):
        ab = P[i + 1] - P[i]
        t = np.clip((p - P[i]) @ ab / max(1e-12, ab @ ab), 0, 1)
        q = p - P[i] - t[:, None] * ab
        d = np.linalg.norm(q, axis=1)
        s = d < best
        best[s], at[s], off[s] = d[s], i + t[s], q[s]
    return at, off, best


def frames(P, n):
    T = np.gradient(P, axis=0)
    T /= np.linalg.norm(T, axis=1, keepdims=True)
    N = np.asarray(n, float) - T * (T @ np.asarray(n, float))[:, None]
    N /= np.linalg.norm(N, axis=1, keepdims=True)
    return T, N, np.cross(T, N)


def leaf(pts, w, up, dn, n, prof=BLADE, count=22, keel=0.0):
    """A feather along pts: half width w, rounded `up` on the side n looks to and `dn` on the other. keel: a ridge down its middle."""
    P = curve(np.array(pts, float), count)
    T, N, B = frames(P, n)
    k = count - 1

    def fn(p):
        at, q, d = along(p, P)
        i = np.minimum(at.astype(int), k - 1)
        t = (at - i)[:, None]
        nn, bb, tt = (M[i] + (M[i + 1] - M[i]) * t for M in (N, B, T))
        a, b, c = (q * bb).sum(1), (q * nn).sum(1), (q * tt).sum(1)
        W = np.maximum(.0016, w * np.interp(at / k, *prof))
        h = np.where(b > 0, up, dn) * np.interp(at / k, [0, .1, .6, .9, 1], [.9, 1, 1, .62, .16])
        h = h * (1 + keel * np.exp(-(a / (.16 * W)) ** 2) * (b > 0))
        h = np.maximum(.0012, np.minimum(h, W * 1.1))
        k0 = np.sqrt((a / W) ** 2 + (b / h) ** 2)
        k1 = np.sqrt((a / W ** 2) ** 2 + (b / h ** 2) ** 2)
        e = np.where(k0 < 1e-5, -np.minimum(W, h), k0 * (k0 - 1) / np.maximum(k1, 1e-9))
        c = np.abs(c) * ((at < 1e-6) | (at > k - 1e-6))                                             # (past either end only)
        return np.where(c > 1e-6, np.sqrt(np.maximum(e, 0) ** 2 + c * c), e).astype(np.float32)
    m = max(w, up, dn) * 1.2
    return Shape(fn, P.min(0) - m, P.max(0) + m)


def fleece(f, path, r, seed=0, lump=.30, step=.60, k=.010, flat=None, crowd=6.2):
    """Shearling along a line: soft lumps crowded round it. r: its thickness at each point. flat: (direction, how much of its thickness that way)."""
    rng = np.random.default_rng(seed)
    n = 60
    P, R = curve(np.array(path, float), n), curve(np.array(r, float), n)
    T, N, B = frames(P, (0, 0, 1))
    if flat:
        d, s = unit(flat[0]), flat[1]
    ln = np.concatenate([[0], np.cumsum(np.linalg.norm(np.diff(P, axis=0), axis=1))])
    for i in range(n - 1):                                                                       # the roll itself
        f.add(squash(P[i], P[i + 1], R[i] * .96, R[i + 1] * .96, (d, s) if flat else None), .004)
    x = 0.0
    while x < ln[-1]:
        i = min(n - 1, int(np.searchsorted(ln, x)))
        q = R[i]
        m = max(4, int(round(crowd + rng.uniform(-1, 1))))
        a0 = rng.uniform(0, TAU)
        for j in range(m):
            a = a0 + TAU * j / m + rng.uniform(-.28, .28)
            o = (N[i] * np.cos(a) + B[i] * np.sin(a)) * q * (1.10 - lump) * rng.uniform(.92, 1.07) + T[i] * rng.uniform(-.25, .25) * q
            if flat:
                o = o - d * (o @ d) * (1 - s)
            c = P[i] + o
            s_ = q * lump * rng.uniform(.90, 1.15)
            f.add(ball(c, s_), k)
        x += q * step
    return f


def ball(c, r):
    c = np.asarray(c, np.float32)
    return Shape(lambda p: np.linalg.norm(p - c, axis=1) - r, c - r, c + r)


def squash(a, b, ra, rb, flat=None):
    """A capsule, flattened one way."""
    a, b = np.asarray(a, float), np.asarray(b, float)
    ab = b - a
    L2 = max(1e-12, ab @ ab)

    def fn(p):
        t = np.clip((p - a) @ ab / L2, 0, 1)
        q = p - a - t[:, None] * ab
        r = ra + (rb - ra) * t
        if flat:
            d, s = flat
            q = q + (1 / s - 1) * (q @ d)[:, None] * d
            return ((np.linalg.norm(q, axis=1) - r) * (s + (1 - s) * .4)).astype(np.float32)
        return (np.linalg.norm(q, axis=1) - r).astype(np.float32)
    m = max(ra, rb)
    return Shape(fn, np.minimum(a, b) - m, np.maximum(a, b) + m)


def outline(x, z, P):
    """Metres from a closed outline, negative inside."""
    d, ins = np.full(len(x), 9.0), np.zeros(len(x), bool)
    for (ax, ay), (bx, by) in zip(P, np.roll(P, -1, 0)):
        t = np.clip(((x - ax) * (bx - ax) + (z - ay) * (by - ay)) / max(1e-12, (bx - ax) ** 2 + (by - ay) ** 2), 0, 1)
        d = np.minimum(d, np.hypot(x - ax - t * (bx - ax), z - ay - t * (by - ay)))
        ins ^= ((ay > z) != (by > z)) & (x < (bx - ax) * (z - ay) / np.where(by == ay, 1e-12, by - ay) + ax)
    return np.where(ins, -d, d)


def shoot(fn, base, way, far=.40):
    """The last place along each ray that is still inside fn."""
    t = np.linspace(0, far, 160)
    d = np.stack([fn((base + way * x).astype(np.float32)) for x in t])
    k = np.array([np.nonzero(c < 0)[0].max() if (c < 0).any() else 0 for c in d.T])
    lo, hi = t[k], t[np.minimum(k + 1, 159)]
    for _ in range(18):
        m = (lo + hi) / 2
        ins = fn((base + way * m[:, None]).astype(np.float32)) < 0
        lo, hi = np.where(ins, m, lo), np.where(ins, hi, m)
    return base + way * lo[:, None]


def front(fn, x, z, y0=.02, far=.40):
    """The surface as seen from in front, at (x, z)."""
    x, z = np.broadcast_arrays(np.atleast_1d(np.asarray(x, float)), np.atleast_1d(np.asarray(z, float)))
    return shoot(fn, np.stack([x, 0 * x + y0, z], 1), np.tile(A(0, -1, 0), (len(x), 1)), far)


def shell(d, t, k=.002):
    return smax(d, -(d + t), k)


def bump(x, w):
    return np.exp(-(x / w) ** 2)


def folds(p, seed, scale=20.0):
    """Soft broad wrinkles, -1..1."""
    from sdf import fbm
    return (fbm(p * scale, seed, 2) - .5) * 2


# --- his broad masses, under everything else ---
def skull(p):
    ax = np.stack([np.abs(p[:, 0]), p[:, 1], p[:, 2]], 1)
    d = ell((0, -.006, .834), (.1350, .1120, .0980))(p)
    d = smin(d, ell((.062, .024, .788), (.0730, .0720, .0600))(ax), .040)                               # cheeks behind the smile
    return smin(d, ell((0, .034, .800), (.098, .082, .085))(p), .030)


def neck_fn(p):
    q = p / np.array([1.30, 1, 1], np.float32)
    d = cone((0, .038, .770), (0, .022, .640), .070, .076)(q)
    return smin(d, cone((0, .022, .640), (0, .000, .540), .076, .100)(q), .02)


def form(p):
    """His trunk under the jacket: a bird's deep chest."""
    d = ell((0, -.022, .505), (.158, .142, .125))(p)
    d = smin(d, ell((0, -.018, .405), (.152, .142, .110))(p), .05)
    return smin(d, ell((0, .004, .575), (.150, .105, .070))(p), .04)
