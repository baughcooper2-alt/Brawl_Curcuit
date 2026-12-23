"""What the six places share: painters for timber, stone, ice and earth, leaves, festoons, seats and the people on them.
Everything is in hundreds of game units: x right, y away from the camera, z up; the fighters' deck is at z 0."""
import os
import sys

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, os.path.join(HERE, '../arena'))
from stagekit import *  # noqa: E402,F401,F403
from stagekit import edges  # noqa: E402
from sdf import ell  # noqa: E402,F401
from forms import chain, curve  # noqa: E402,F401

WOOD, METAL, STONE, CLOTH = 0, 1, 2, 3
QUICK = False


def _bits(shape, p, n=3_000_000):
    """A shape's distances worked out a few million points at a time (a big one all at once needs more memory than there is)."""
    p = np.asarray(p, dtype=np.float32)
    return shape.fn(p) if len(p) <= n else np.concatenate([np.asarray(shape.fn(p[i:i + n]), np.float32) for i in range(0, len(p), n)])


Shape.__call__ = _bits


def rotz(a):
    """Turns things to face the stage from a heading a (from straight behind it, to the right)."""
    c, s = np.cos(a), np.sin(a)
    return np.array([[c, s, 0], [-s, c, 0], [0, 0, 1.]])


def pol(r, a, z=0.0):
    return A(r * np.sin(a), r * np.cos(a), z)


def seg(p, a, b):
    """Distance to the line a-b, and how far along it (0..1)."""
    a, b = np.asarray(a, float), np.asarray(b, float)
    t = np.clip((p - a) @ (b - a) / ((b - a) @ (b - a)), 0, 1)
    return np.linalg.norm(p - a - t[:, None] * (b - a), axis=1), t


def rough(s, amp, freq, seed=0, oct=3, ridge=False, flat=None):
    """A shape with its surface broken up. flat: a function giving how much, by place."""
    def fn(p):
        q = np.asarray(p, float)
        n = fbm(q * freq, seed, oct) - .5
        if ridge:
            n = .5 - np.abs(n) * 4
        k = amp if flat is None else amp * flat(q)
        return (s.fn(p) - n * 2 * k).astype(np.float32)
    return Shape(fn, s.lo - amp, s.hi + amp)


# --- machine-made parts --------------------------------------------------------------------------------------------------------------
class Kit:
    """Boxes, beams, tubes and planks, each knowing what it's made of and which way its grain runs."""

    def __init__(self, seed=0):
        self.h, self.rng = Hard(['b']), np.random.default_rng(seed)
        self.o, self.R = A(0, 0, 0), np.eye(3)

    def at(self, o=(0, 0, 0), a=0.0, R=None):
        """Everything after this is built here, turned by a."""
        self.o, self.R = A(*o), rotz(a) if R is None else np.asarray(R, float)
        return self

    def tag(self, n0, kind, ax):
        for i in range(n0, len(self.h.a)):
            r, g, b, e = self.h.a[i]
            self.h.a[i] = (r, g, b, e + 2 * ax + 6 * kind)

    def box(self, c, half, col, kind=WOOD, ax=None, bev=.008, R=None, vary=.08):
        n0 = len(self.h.a)
        half = A(*half)
        R = self.R if R is None else self.R @ R
        col = np.asarray(col) * (1 + self.rng.uniform(-vary, vary))
        self.h.box(self.o + self.R @ A(*c), half, min(bev, half.min() * .6), R, col, 'b')
        self.tag(n0, kind, int(np.argmax(half)) if ax is None else ax)
        return self

    def beam(self, a, b, w, h, col, kind=WOOD, bev=.006, up=(0, 0, 1), vary=.08):
        """A squared beam from a to b, w wide and h high."""
        a, b = self.o + self.R @ A(*a), self.o + self.R @ A(*b)
        n0 = len(self.h.a)
        z = norm(b - a)
        x = np.cross(self.R @ A(*up), z)
        x = norm(x) if np.linalg.norm(x) > 1e-3 else self.R[:, 0]
        R = np.stack([x, np.cross(z, x), z], 1)
        self.h.box((a + b) / 2, (w / 2, h / 2, np.linalg.norm(b - a) / 2), min(bev, w * .3, h * .3), R, np.asarray(col) * (1 + self.rng.uniform(-vary, vary)), 'b')
        self.tag(n0, kind, int(np.argmax(np.abs(z))))
        return self

    def tube(self, a, b, r, col, kind=METAL, n=8, r2=None, bev=.004, vary=.06):
        a, b = self.o + self.R @ A(*a), self.o + self.R @ A(*b)
        n0 = len(self.h.a)
        self.h.tube(a, b, r, r if r2 is None else r2, np.asarray(col) * (1 + self.rng.uniform(-vary, vary)), 'b', n, min(bev, r * .4))
        self.tag(n0, kind, int(np.argmax(np.abs(b - a))))
        return self

    def slab(self, P, z0, z1, col, kind=STONE, bev=.01, top=None, ax=0, vary=.05):
        """An outline (seen from above, counter-clockwise) from z0 to z1."""
        n0 = len(self.h.a)
        self.h.slab(P, (z1 - z0) / 2, min(bev, (z1 - z0) * .3), self.o + self.R @ A(0, 0, (z0 + z1) / 2), self.R, np.asarray(col) * (1 + self.rng.uniform(-vary, vary)), 'b', top=top)
        self.tag(n0, kind, ax)
        return self

    def ring(self, c, r0, r1, h, col, kind=METAL, n=24, R=None):
        n0 = len(self.h.a)
        self.h.ring(self.o + self.R @ A(*c), self.R if R is None else self.R @ R, r0, r1, h, np.asarray(col, float), 'b', n)
        self.tag(n0, kind, 0)
        return self

    def rail(self, pts, col, h=.16, r=.010, post=.30, kind=WOOD, lines=2):
        """Posts and rails along a line of points."""
        for a, b in zip(pts, pts[1:]):
            a, b = A(*a), A(*b)
            n = max(1, int(round(np.linalg.norm(b - a) / post)))
            for i in range(n + 1):
                p = a + (b - a) * i / n
                self.tube(p, p + A(0, 0, h + .02), r * 1.25, col, kind, 6)
            for k in range(lines):
                z = A(0, 0, h * (1 - k * .45))
                self.tube(a + z, b + z, r, col, kind, 6)
        return self

    def planks(self, x0, x1, y0, y1, z, col, t=.022, w=.085, along='x', gap=.004, wob=.006, kind=WOOD):
        """A boarded floor, its top about z."""
        s0, s1 = (y0, y1) if along == 'x' else (x0, x1)
        n = max(1, int(round((s1 - s0) / w)))
        w = (s1 - s0) / n
        for i in range(n):
            m = s0 + (i + .5) * w
            d0, d1 = self.rng.uniform(-wob, wob, 2) * 3
            dz = self.rng.uniform(-wob, 0)
            if along == 'x':
                self.box(((x0 + x1) / 2 + (d0 + d1) / 2, m, z - t / 2 + dz), ((x1 - x0) / 2 + (d1 - d0) / 2, w / 2 - gap, t / 2), col, kind, 0, .005, vary=.14)
            else:
                self.box((m, (y0 + y1) / 2 + (d0 + d1) / 2, z - t / 2 + dz), (w / 2 - gap, (y1 - y0) / 2 + (d1 - d0) / 2, t / 2), col, kind, 1, .005, vary=.14)
        return self

    def part(self, node, seed=0, **k):
        v, f, a, _ = self.h.done()
        return dict(node=node, v=v, f=f, a=a, paint=stuff(seed), **k)


def stuff(seed=0):
    """Painter for a Kit: timber with its grain, worn metal, plaster and stone, cloth."""
    def f(p, n, a):
        code = np.floor(a[:, 3] + .02 + .48 * 0)
        frac = a[:, 3] - code
        e = np.mod(code, 2) + frac * 0
        ax, kind = np.floor(np.mod(code, 6) / 2).astype(int), np.floor(code / 6).astype(int)
        base = a[:, :3]
        C, H_, R_ = worn(p, n, base, e * .9, np.zeros(len(p)), seed=seed, dirt=.7)
        M = np.where(kind == METAL, .30, 0.0)
        k = kind == WOOD
        if k.any():
            q, b, ee = p[k], base[k], e[k]
            s = np.full((len(q), 3), 34.0)
            s[np.arange(len(q)), ax[k]] = 2.6
            g = fbm(q * s, 3 + seed, 3)
            fine = fbm(q * s * [2.8, 2.8, 2.8], 9 + seed, 2)
            kn = fbm(q * (s * .22 + .8), 15 + seed, 2)
            c = b * (.60 + .62 * g + .26 * (fine - .5) + .22 * (kn - .5))[:, None]
            c = mix(c, b * .40, .75 * smooth(.36, .24, g))
            c = mix(c, np.clip(b * 1.35 + .05, 0, 1), .60 * ee * smooth(.30, .60, fine))
            C[k], H_[k], R_[k] = c, .0016 * (g - .5) - .0010 * smooth(.36, .24, g), .72 + .15 * (g - .5)
        k = kind == STONE
        if k.any():
            q, b, ee = p[k], base[k], e[k]
            w, g = fbm(q * 7, 5 + seed, 4), fbm(q * 38, 6 + seed, 2)
            c = b * (.70 + .46 * w + .16 * (g - .5))[:, None]
            cr = np.abs(fbm(q * 5 + 7, 8 + seed, 3) - .5)
            c = mix(c, b * .45, .55 * smooth(.010, .002, cr))
            run = smooth(.50, .75, noise(np.stack([(q[:, 0] + q[:, 1]) * 26, q[:, 1] * 6, q[:, 2] * 2.4], 1), 23 + seed)) * (np.abs(n[k, 2]) < .5)
            c = mix(c, b * .55, .45 * run)
            c = mix(c, np.clip(b * 1.28 + .05, 0, 1), .65 * ee * smooth(.3, .6, g))
            C[k], H_[k], R_[k] = c, .0010 * (g - .5) - .002 * smooth(.010, .002, cr), .85
        k = kind == CLOTH
        if k.any():
            q, b = p[k], base[k]
            fo = np.sin((q[:, 0] + .6 * q[:, 1]) * 26 + 3 * fbm(q * 3, 4, 2))
            t, w = fbm(q * 70, 7 + seed, 2), fbm(q * 5, 9 + seed, 3)
            C[k], H_[k], R_[k] = b * (.84 + .12 * fo + .12 * (t - .5) + .26 * (w - .5))[:, None], .0006 * (t - .5), .92
        return np.clip(C, 0, 1), H_, np.clip(R_, .2, .95), M
    return f


def earth(fn, col, seed=0, e=.02, crease=.65, chip=.55, grain=1.0, wet=.85, bump=.0022):
    """Painter for sculpted rock, bark, ice, moss: broad brush marks, dark creases, light worn edges. col(p, n) -> colour a point."""
    def f(p, n, a):
        out, inn = edges(fn, p, e)
        b = col(p, n) if callable(col) else np.broadcast_to(np.asarray(col, float), p.shape)
        w, g, s = fbm(p * 3.2, 11 + seed, 4), fbm(p * 21 * grain, 12 + seed, 3), fbm(p * np.array([44, 44, 15.]) * grain, 13 + seed, 2)
        c = b * (.70 + .36 * w + .26 * (g - .5) + .16 * (s - .5) + .06)[:, None]
        c = mix(c, b * .34 + K(16, 14, 26) * .5, crease * inn)
        c = mix(c, np.clip(b * 1.36 + .06, 0, 1), chip * out * smooth(.30, .62, .5 * g + .5 * s))
        return np.clip(c, 0, 1), bump * (g - .5) + bump * .5 * (s - .5), np.full(len(p), wet), 0.0
    return f


def sculpt(st, name, parts, size=2048, voxel=.03, tint=None, **k):
    """parts: (node, Field, triangles, colour function or painter, {settings for earth})."""
    out = []
    for node, F, tris, col, o in parts:
        v, f = F.mesh()
        o = dict(o)
        pt = o.pop('paint', None)
        out.append(dict(node=node, v=v, f=f, tris=int(tris * (.4 if QUICK else 1)), paint=pt or earth(F.fn(), col, **o)))
    return st.group(name, out, size // 2 if QUICK else size, voxel=voxel, tint=tint, **k)


# --- copies ------------------------------------------------------------------------------------------------------------------------------
def lift(st, node):
    return st.meshes.pop(node)


def stand(st, node, base, o=(0, 0, 0), a=0.0, s=1.0, R=None, flip=False):
    """A copy of something built once, stood somewhere else (its picture shared)."""
    R = (rotz(a) if R is None else np.asarray(R, float)).astype(np.float32)
    s = np.broadcast_to(np.asarray(s, np.float32), 3)
    m = np.float32([-1, 1, 1]) if flip else np.float32([1, 1, 1])
    for mt, v, n, u, f in base:
        n2 = n * m / s
        n2 = n2 / np.maximum(1e-6, np.linalg.norm(n2, axis=1, keepdims=True))
        st.meshes.setdefault(node, []).append((mt, (v * m * s) @ R.T + np.float32(o), n2 @ R.T, u, f[:, ::-1] if flip else f))


# --- leaves --------------------------------------------------------------------------------------------------------------------------------
def leaf_sheet(kind, tones, w=128, h=256):
    """Leaves side by side, one a tone (dark to light), cut out: PNG bytes. kind: broad, long, needle, frond, blade, star."""
    import tempfile
    y, x = np.mgrid[:h, :w]
    v, u = 1 - (y + .5) / h, (x + .5) / w * 2 - 1                           # v: 0 at the stalk .. 1 the tip
    out = []
    for i, c in enumerate(tones):
        c = np.asarray(c, float)
        if kind == 'broad':
            half = .92 * np.sin(np.pi * np.clip(v * .96 + .02, 0, 1) ** .72) ** .8
            vein = np.abs(np.mod(v * 7 - np.abs(u) * 1.6, 1) - .5)
        elif kind == 'long':
            half = .80 * np.sin(np.pi * np.clip(v * .97 + .015, 0, 1) ** .60) ** .9
            vein = np.abs(np.mod(v * 11 - np.abs(u) * 1.2, 1) - .5)
        elif kind == 'blade':
            half = .85 * (1 - v ** 1.8) * (.55 + .45 * np.clip(v * 5, 0, 1))
            vein = np.abs(np.mod(u * 2.4 + .5, 1) - .5) + .25
        elif kind == 'frond':                                               # a palm or fern frond
            t = np.mod(v * 15 + np.abs(u) * -5.0, 1)
            half = .98 * np.sin(np.pi * np.clip(v * .95 + .04, 0, 1) ** .7) ** .7 * np.where((np.abs(t - .5) < .36) | (np.abs(u) < .10), 1, .0)
            vein = np.abs(t - .5) * .8
        else:                                                               # a sprig of needles
            t = np.mod(v * 17 + np.abs(u) * -4.2, 1)
            half = .98 * (1 - v) ** .55 * np.clip(v * 7 + .3, 0, 1) * np.where((np.abs(t - .5) < .30) | (np.abs(u) < .09), 1, 0)
            vein = np.abs(t - .5) * .6
        al = np.abs(u) < half
        g = fbm(np.stack([u.ravel() * 5, v.ravel() * 9, np.full(u.size, i * 9.)], 1), 5, 3).reshape(h, w)
        sh = .74 + .30 * v + .14 * np.where(u < 0, -1, 1) * .8 + .34 * (g - .5)
        col = c * sh[..., None]
        col = mix(col, np.clip(c * 1.45 + .05, 0, 1), smooth(.10, .02, vein) * .55)
        col = mix(col, np.clip(c * 1.6 + .08, 0, 1), smooth(.075, .03, np.abs(u)) * .8 * (v < .95))
        edge = np.clip((np.abs(u) - half * .86) / .14, 0, 1) * al
        col = mix(col, np.clip(c * 1.3 + .03, 0, 1), edge * .5)
        out.append(np.concatenate([col, al[..., None]], 2))
    a = np.concatenate(out, 1).astype(np.float32)
    m = a[..., 3] > .5
    a[..., :3] = finish.spread(a[..., :3], m, 14)
    p = os.path.join(tempfile.gettempdir(), f'_leaf{os.getpid()}.png')
    png_save(a, p)
    with open(p, 'rb') as f:
        b = f.read()
    os.remove(p)
    return b


def leaves(st, node, mat, at, way, face, length, width, tone, tones, normal=None, droop=.25):
    """Many leaves at once: at (n, 3) the stalks, way where they point, face the side turned to us, tone 0..1 (dark .. light)."""
    at, way, face = (np.asarray(x, float) for x in (at, way, face))
    m = len(at)
    length, width = np.broadcast_to(length, m)[:, None], np.broadcast_to(width, m)[:, None]
    nz = lambda q: q / np.maximum(1e-9, np.linalg.norm(q, axis=1, keepdims=True))
    way = nz(way)
    side = nz(np.cross(way, face))
    up = np.cross(side, way)
    k = np.clip((np.asarray(tone) * tones).astype(int), 0, tones - 1)
    u0, u1 = (k / tones)[:, None], ((k + 1) / tones)[:, None]
    P, U = [], []
    for t in (0, .5, 1):
        c = at + way * length * t - up * length * droop * t * t
        P += [c - side * width / 2, c + side * width / 2]
        U += [np.concatenate([u0 + .004, 0 * u0 + t * .996 + .002], 1), np.concatenate([u1 - .004, 0 * u0 + t * .996 + .002], 1)]
    P, U = np.stack(P, 1), np.stack(U, 1)
    N = np.repeat((nz(np.asarray(normal, float)) if normal is not None else up)[:, None], 6, 1)
    b = np.arange(m)[:, None] * 6
    F = np.concatenate([b + q for q in (A(0, 1, 3), A(0, 3, 2), A(2, 3, 5), A(2, 5, 4))]).astype(np.uint32)
    st.add(node, mat, P.reshape(-1, 3), N.reshape(-1, 3), U.reshape(-1, 2), F)


def ball_dirs(n, rng, lo=-.35):
    """n directions spread over a ball, none lower than lo."""
    i = np.arange(n) + .5
    z = 1 - (1 - lo) * i / n
    t = i * 2.399963 + rng.uniform(0, 6)
    r = np.sqrt(np.maximum(0, 1 - z * z))
    d = np.stack([r * np.cos(t), r * np.sin(t), z], 1) + rng.normal(size=(n, 3)) * .10
    return d / np.linalg.norm(d, axis=1, keepdims=True)


def crown_of(st, node, mat, tones, c, r, rng, n=70, size=.34, width=.6, squash=.62, shade=(0, 1), lo=-.35, front=True):
    """A puff of foliage: leaves laid over a squashed ball like tiles, dark underneath, light on top."""
    d = ball_dirs(n, rng, lo)
    if front:                                                               # nothing on the far side: it's never seen
        d = d[d[:, 1] < .55]
    s = A(1, 1, squash)
    at = np.asarray(c, float) + d * s * r * rng.uniform(.80, 1.0, len(d))[:, None]
    down = A(0, 0, -1) - d * (d @ A(0, 0, -1))[:, None]
    way = d * .75 + down * .65 + rng.normal(size=d.shape) * .22
    tone = shade[0] + (shade[1] - shade[0]) * np.clip(.42 + .50 * d[:, 2] - .18 * d[:, 0] + rng.normal(size=len(d)) * .13, 0, .999)
    leaves(st, node, mat, at, way, d + A(0, -.3, .2), size * rng.uniform(.75, 1.2, len(d)), size * width * rng.uniform(.85, 1.15, len(d)), tone, tones, normal=d + A(0, 0, .25), droop=.22)


def tufts(st, node, mat, tones, at, rng, n=7, size=.2, width=.16, spread=.6, shade=(.2, .9)):
    """Clumps of grass or fern at the points given."""
    at = np.repeat(np.asarray(at, float), n, 0)
    m = len(at)
    t = rng.uniform(0, 2 * np.pi, m)
    way = np.stack([np.cos(t) * spread, np.sin(t) * spread, np.ones(m)], 1) + rng.normal(size=(m, 3)) * .15
    face = np.stack([-np.cos(t) * .3, np.full(m, -1.0), np.full(m, .6)], 1)
    leaves(st, node, mat, at + rng.normal(size=(m, 3)) * [.03, .03, 0], way, face, size * rng.uniform(.6, 1.2, m), size * width * rng.uniform(.8, 1.2, m), rng.uniform(*shade, m), tones, normal=way * .4 + A(0, -.4, .9), droop=.35)


# --- lights and flags -------------------------------------------------------------------------------------------------------------------------
def wire(a, b, sag, n):
    t = np.linspace(0, 1, n)[:, None]
    return np.asarray(a, float) + (np.asarray(b, float) - a) * t - A(0, 0, 1) * sag * 4 * t * (1 - t)


def bulbs(st, node, mats, pts, r=.022, long=1.25):
    """Little eight-sided lamps, the materials taken in turn."""
    D = A((1, 0, 0), (0, 1, 0), (-1, 0, 0), (0, -1, 0), (0, 0, long), (0, 0, -long)) * r
    F = [(0, 1, 4), (1, 2, 4), (2, 3, 4), (3, 0, 4), (1, 0, 5), (2, 1, 5), (3, 2, 5), (0, 3, 5)]
    for k, m in enumerate(mats):
        P = np.asarray(pts, float)[k::len(mats)]
        if len(P):
            V = (P[:, None] + D[None]).reshape(-1, 3)
            N = np.tile(D / r, (len(P), 1))
            st.add(node, m, V, N, np.zeros((len(V), 2)), (np.arange(len(P))[:, None, None] * 6 + np.array(F)[None]).reshape(-1, 3))


def cord(st, node, mat, pts, r=.006):
    """A thin line of three sides through the points."""
    P = np.asarray(pts, float)
    T = np.gradient(P, axis=0)
    T /= np.linalg.norm(T, axis=1, keepdims=True)
    s = np.cross(T, A(.05, .02, 1))
    s /= np.maximum(1e-6, np.linalg.norm(s, axis=1, keepdims=True))
    b = np.cross(T, s)
    V = np.stack([P + r * (np.cos(q) * s + np.sin(q) * b) for q in (0, 2.094, 4.189)], 1)
    N = np.stack([np.cos(q) * s + np.sin(q) * b for q in (0, 2.094, 4.189)], 1)
    f = []
    for i in range(len(P) - 1):
        for j in range(3):
            q = (i * 3 + j, i * 3 + (j + 1) % 3, i * 3 + 3 + (j + 1) % 3, i * 3 + 3 + j)
            f += [(q[0], q[1], q[2]), (q[0], q[2], q[3])]
    st.add(node, mat, V.reshape(-1, 3), N.reshape(-1, 3), np.zeros((len(P) * 3, 2)), f)


def festoon(st, a, b, wirem, lamps, sag=.25, gap=.17, r=.022, node='Festoon'):
    n = max(3, int(np.linalg.norm(np.asarray(b, float) - a) / gap))
    P = wire(a, b, sag, n + 1)
    cord(st, node, wirem, P)
    bulbs(st, node, lamps, P[1:-1] - A(0, 0, r * 1.4), r)


def bunting(st, a, b, wirem, mats, sag=.22, gap=.13, size=.10, node='Bunting'):
    """Little three-cornered flags on a line."""
    n = max(3, int(np.linalg.norm(np.asarray(b, float) - a) / gap))
    P = wire(a, b, sag, n + 1)
    cord(st, node, wirem, P, .005)
    for i in range(n):
        p, q = P[i] + (P[i + 1] - P[i]) * .10, P[i] + (P[i + 1] - P[i]) * .90
        m = (p + q) / 2 - A(0, .02 * (-1) ** i, size * 1.25)
        st.plain(node, mats[i % len(mats)], [p, m, q], [(0, 1, 2)])


def card(st, node, mat, c, a, w, h, u=(0, 1), v=(0, 1), tilt=0.0):
    """A flat picture w by h about c, facing the stage from heading a."""
    e, z = rotz(a)[:, 0], A(0, 0, 1) * np.cos(tilt) - rotz(a)[:, 1] * np.sin(tilt)
    c = np.asarray(c, float)
    V = [c - e * w / 2 - z * h / 2, c + e * w / 2 - z * h / 2, c + e * w / 2 + z * h / 2, c - e * w / 2 + z * h / 2]
    st.plain(node, mat, V, [(0, 1, 2, 3)], [[(u[0], v[0]), (u[1], v[0]), (u[1], v[1]), (u[0], v[1])]])


# --- seats, and who sits in them ---------------------------------------------------------------------------------------------------------------
class Crowd:
    """Collects the seats as a place is built; people() puts somebody in most of them."""

    def __init__(self, seed=7):
        self.at, self.rng = [], np.random.default_rng(seed)

    def seat(self, p, s=1.0):
        self.at.append((*p, s))

    def row(self, a, b, gap=.150, s=1.0, full=.93, wob=.10):
        """People along the front edge a-b of something to sit on."""
        a, b = np.asarray(a, float), np.asarray(b, float)
        n = int(np.linalg.norm(b - a) / (gap * s))
        for i in range(n):
            if self.rng.random() < full:
                self.seat(a + (b - a) * (i + .5 + self.rng.uniform(-wob, wob)) / n, s)

    def people(self, st, name, sheets='abc', groups=8):
        M = [st.material('CrowdRow_' + s, maps=[jpeg(np.full((8, 8, 3), .5))], cut=True) for s in sheets]
        P = sorted(self.at, key=lambda q: q[0])
        for i, (x, y, z, s) in enumerate(P):
            rng = self.rng
            g = .2 * s * rng.uniform(.95, 1.10)
            a = np.arctan2(x, y + 3.2)
            e = rotz(a)[:, 0]
            o = A(x, y, z) - rotz(a)[:, 1] * .035 - A(0, 0, .46 * g)
            hw, up = .43 * g, 2.15 * g
            c, k = rng.integers(8), rng.integers(len(sheets))
            u0, u1 = c / 8 + .002, (c + 1) / 8 - .002
            if rng.random() < .5:
                u0, u1 = u1, u0
            st.plain(f'Crowd_{i * groups // len(P):02d}_{sheets[k]}', M[k], [o - e * hw, o + e * hw, o + e * hw + A(0, 0, up), o - e * hw + A(0, 0, up)], [(0, 1, 2, 3)],
                     [[(u0, .003), (u1, .003), (u1, .997), (u0, .997)]])
        st.log(name, len(P), 'people')


# --- ground and water --------------------------------------------------------------------------------------------------------------------------
def sheet(st, name, node, paint, x0, x1, y0, y1, z, n=2048, normal=True, h=None, gx=16, gy=12, zf=None):
    """A painted floor. paint(p (n, 2)) -> colour, height, roughness. zf(x, y): how it rises."""
    n = n // 2 if QUICK else n
    h = int(n * (.75 if h is None else h))
    X = x0 + (np.arange(n) + .5) / n * (x1 - x0)
    C, Hh, R = [], [], []
    for yy in np.array_split(y1 - (np.arange(h) + .5) / h * (y1 - y0), 24):
        a, b = np.meshgrid(X, yy)
        c, hh, r = paint(np.stack([a.ravel(), b.ravel()], 1).astype(float))
        C.append(c.reshape(len(yy), n, 3)); Hh.append(np.broadcast_to(hh, a.size).reshape(len(yy), n)); R.append(np.broadcast_to(r, a.size).reshape(len(yy), n))
    C, Hh, R = map(np.concatenate, (C, Hh, R))
    maps = [jpeg(np.clip(C, 0, 1), 90)]
    if normal:
        dx, dy = (x1 - x0) / n, (y1 - y0) / h
        N = np.stack([-(np.roll(Hh, -1, 1) - np.roll(Hh, 1, 1)) / (2 * dx), (np.roll(Hh, -1, 0) - np.roll(Hh, 1, 0)) / (2 * dy), np.ones_like(Hh)], 2)
        N /= np.linalg.norm(N, axis=2, keepdims=True)
        maps += [jpeg(N * .5 + .5, 90), jpeg(np.stack([np.ones_like(R), R, np.full_like(R, .05)], 2), 88)]
    m = st.material(name, maps=maps)
    gxs, gys = np.linspace(x0, x1, gx + 1), np.linspace(y0, y1, gy + 1)
    a, b = np.meshgrid(gxs, gys)
    zz = np.full(a.shape, float(z)) if zf is None else z + zf(a.ravel(), b.ravel()).reshape(a.shape)
    V = np.stack([a.ravel(), b.ravel(), zz.ravel()], 1)
    dzx, dzy = np.gradient(zz, axis=1) / ((x1 - x0) / gx), np.gradient(zz, axis=0) / ((y1 - y0) / gy)
    N = np.stack([-dzx.ravel(), -dzy.ravel(), np.ones(a.size)], 1)
    N /= np.linalg.norm(N, axis=1, keepdims=True)
    U = np.stack([(a.ravel() - x0) / (x1 - x0), (b.ravel() - y0) / (y1 - y0)], 1)
    i = (np.arange(gy)[:, None] * (gx + 1) + np.arange(gx)).ravel()
    F = np.concatenate([np.stack([i, i + 1, i + gx + 2], 1), np.stack([i, i + gx + 2, i + gx + 1], 1)])
    st.add(node, m, V, N, U, F)
    return m


# --- the deck and the platforms -----------------------------------------------------------------------------------------------------------------
X0, YF, YB = .80, -.34, .38


def rim_d(q, c=.15, m=.034):
    """How far outside the deck's inner floor a point is."""
    return poly2(octagon(X0 - m, YF + m, YB - m, c - m * .45))(q[:, :2])


def three(st, node, spots):
    """The one platform built at the middle, stood in its three places: spots left, right, middle as (x, z, width scale)."""
    base = lift(st, node)
    for name, (x, z, s) in zip(('PlatformLeft', 'PlatformRight', 'PlatformCenter'), spots):
        stand(st, name, base, (x, 0, z), s=(s, 1, 1))


def three_at(plats, w):
    """The platforms' places out of the stage file: w is the built half width (its walkable part)."""
    P = sorted(plats, key=lambda p: (p['y'], p['x1']))
    return [((p['x1'] + p['x2']) / 200, p['y'] / 100, (p['x2'] - p['x1']) / 200 / w) for p in P]


# --- land in steps, boards, falling water -----------------------------------------------------------------------------------------------------------
def land(lo, hi, vox, height, amp=.05, freq=2.2, seed=0, far=.15, ridge=False, extra=None):
    """Ground sculpted from a height a place (height(x, y)), its faces broken up like rock."""
    F_ = Field(lo, hi, vox, far=far)
    ax = [F_.lo[i] + vox * np.arange(F_.n[i]) for i in range(3)]
    X, Y = np.meshgrid(ax[0], ax[1], indexing='ij')
    H_ = height(X.ravel(), Y.ravel()).reshape(X.shape)
    gx, gy = np.gradient(H_, vox)
    k = 1 / np.sqrt(1 + np.minimum(gx ** 2 + gy ** 2, 36))
    for j, z in enumerate(ax[2]):
        q = np.stack([X.ravel(), Y.ravel(), np.full(X.size, z)], 1)
        nn = fbm(q * [freq, freq, freq * 1.5], seed, 3).reshape(X.shape) - .5
        if ridge:
            nn = nn * .6 + .4 * (.35 - np.abs(fbm(q * [freq * .9, freq * .9, freq * .35], seed + 5, 2).reshape(X.shape) - .5) * 3)
        F_.d[:, :, j] = np.clip((z - H_) * k + nn * amp * 2 * (.25 + .75 * smooth(1, .5, k)), -far, far)
    return F_


def signs_uv(i):
    return (i % 4 / 4 + .002, i % 4 / 4 + .248), (1 - (i // 4 + 1) / 2 + .004, 1 - i // 4 / 2 - .004)


def sign(st, k, M, i, c, a, w, col, node='Signs', posts=0.0, frame_=.035, mat='signs', kind=WOOD):
    """A board from the place's sheet of signs, twice as wide as high; posts: how far down its legs go."""
    h = w / 2
    keep = k.o, k.R
    k.at(c, a)
    k.box((0, .03, 0), (w / 2 + frame_, .025, h / 2 + frame_), col, kind, 0)
    for z in (-1, 1):
        k.box((0, -.005, z * (h / 2 + frame_ * .4)), (w / 2 + frame_ * 1.3, .025, frame_ * .55), col * 1.1, kind, 0)
    for m in (-1, 1):
        k.box((m * (w / 2 + frame_ * .4), -.005, 0), (frame_ * .55, .025, h / 2 + frame_), col * 1.1, kind, 2)
        if posts:
            k.box((m * w * .36, .075, -posts / 2), (.03, .03, posts / 2 + h / 2), col * .9, kind, 2)
    u, v = signs_uv(i)
    card(st, node, M[mat], A(*c) - rotz(a)[:, 1] * .003, a, w, h, u, v)
    k.o, k.R = keep


def tile_picture(fn, n=512, m=512):
    """A picture that repeats: fn(p) on a doughnut, so its edges meet. fn gets (n*m, 3) points and u, v."""
    y, x = np.mgrid[:m, :n]
    u, v = (x + .5) / n, 1 - (y + .5) / m
    return jpeg(np.clip(fn(u.ravel(), v.ravel()).reshape(m, n, 3), 0, 1), 90)


def falling(base, light, seed=0):
    """Falling water, repeating up and down."""
    def f(u, v):
        def st_(fu, fv, s):
            a, b = noise(np.stack([u * fu, v * fv, 0 * u + s], 1), seed), noise(np.stack([u * fu, (v - 1) * fv, 0 * u + s], 1), seed)
            return a + (b - a) * v
        q = .5 * st_(34, 3, 1) + .3 * st_(80, 5, 2) + .2 * st_(12, 2, 3)
        c = mix(np.broadcast_to(np.asarray(base, float), (len(u), 3)), np.asarray(light, float), smooth(.38, .68, q))
        return c
    return tile_picture(f, 512, 512)


def pour(st, node, mat, x0, x1, y, ztop, zbot, lip=.18, tile=1.6, n=12, wob=.04, seed=0):
    """A sheet of falling water: over a lip, then straight down, its picture sliding (scenery scroll)."""
    P = [(y + lip * 1.6, ztop + .015), (y + lip * .6, ztop + .01), (y + lip * .15, ztop - .04), (y, ztop - .18)] + [(y - .02 * i, ztop - .18 + (zbot - ztop + .18) * i / 6) for i in range(1, 7)]
    L = np.concatenate([[0], np.cumsum([np.hypot(b[0] - a[0], b[1] - a[1]) for a, b in zip(P, P[1:])])]) / tile
    xs = np.linspace(x0, x1, n + 1)
    V, U = [], []
    for (yy, z), l in zip(P, L):
        for i, x in enumerate(xs):
            V.append((x + (x - (x0 + x1) / 2) * .10 * (ztop - z) / max(.1, ztop - zbot), yy - wob * np.sin(i * 1.7 + seed) - .10 * np.sin(np.pi * i / n) * 1, z))
            U.append(((x - x0) / tile, -l))
    F = []
    for j in range(len(P) - 1):
        for i in range(n):
            a = j * (n + 1) + i
            F += [(a, a + n + 1, a + n + 2), (a, a + n + 2, a + 1)]
    st.add(node, mat, V, [(0, -.9, .35)] * len(V), U, F)


def puffs(st, node, mat, pts, r, rng, squash=.6):
    """Soft round lumps: foam, snow, smoke."""
    n, k = 9, 6
    t, f_ = np.linspace(0, np.pi, k), np.arange(n) * 2 * np.pi / n
    D = np.array([(np.sin(a) * np.cos(b), np.sin(a) * np.sin(b), np.cos(a)) for a in t for b in f_])
    F = [q for i in range(k - 1) for j in range(n) for q in ((i * n + j, (i + 1) * n + j, (i + 1) * n + (j + 1) % n), (i * n + j, (i + 1) * n + (j + 1) % n, i * n + (j + 1) % n))]
    for p in np.asarray(pts, float):
        s = r * rng.uniform(.6, 1.3)
        st.add(node, mat, p + D * s * [1, 1, squash], D, np.zeros((len(D), 2)), F)




# --- walls and windows --------------------------------------------------------------------------------------------------------------------------------
def tiled(st, name, kind, col, tile=1.0, seed=0):
    """A wall picture that repeats, with its bumps: brick, plaster, panel, plank, roof."""
    N = 512 if QUICK else 1024
    y, x = np.mgrid[:N, :N]
    u, v = ((x + .5) / N).ravel(), (1 - (y + .5) / N).ravel()
    def rep(fu, fv, s, o=3):                                                # noise whose edges meet
        t = 0
        for i in range(o):
            a = [noise(np.stack([(u - du) * fu * 2 ** i, (v - dv) * fv * 2 ** i, 0 * u + s + 7 * i], 1), seed) for du in (0, 1) for dv in (0, 1)]
            t = t + ((a[0] * (1 - u) + a[2] * u) * (1 - v) + (a[1] * (1 - u) + a[3] * u) * v) * .5 ** i
        return t / (2 - .5 ** (o - 1))
    big, fine = rep(4, 4, 1, 4), rep(40, 40, 2, 3)
    big = np.clip((big - .5) * 1.6 + .5, 0, 1)
    c = np.broadcast_to(np.asarray(col, float), (len(u), 3))
    if kind == 'brick':
        ny, nx = 16, 6
        r = np.floor(v * ny)
        fx = u * nx + .5 * np.mod(r, 2)
        id_ = np.sin(np.mod(np.floor(fx), nx) * 12.9 + r * 78.2) * 43758.5
        id_ = id_ - np.floor(id_)
        ex, ey = np.minimum(np.mod(fx, 1), 1 - np.mod(fx, 1)) / nx, np.minimum(np.mod(v * ny, 1), 1 - np.mod(v * ny, 1)) / ny
        e = np.minimum(ex, ey) + .003 * (fine - .5)
        b = smooth(.0035, .0085, e)
        c = c * (.68 + .50 * id_ + .5 * (fine - .5))[:, None]
        c = mix(c, np.clip(np.asarray(col) * 1.6 + .06, 0, 1), smooth(.016, .009, e) * smooth(.5, .62, fine) * .6)
        c = mix(np.broadcast_to(np.asarray(col) * .34 + .03, c.shape), c, b)
        h, ro = b * .012 + .004 * (fine - .5), .85
    elif kind == 'panel':
        ny, nx = 2, 2
        e = np.minimum(np.minimum(np.mod(u * nx, 1), 1 - np.mod(u * nx, 1)) / nx, np.minimum(np.mod(v * ny, 1), 1 - np.mod(v * ny, 1)) / ny)
        b = smooth(.004, .010, e)
        riv = np.hypot(np.mod(u * 16, 1) - .5, (np.mod(v * ny, 1) / ny - .028) * 16)
        c = c * (.78 + .40 * (big - .5) + .30 * (fine - .5) + .10)[:, None]
        c = mix(c, np.clip(np.asarray(col) * 1.5 + .06, 0, 1), smooth(.020, .011, e) * smooth(.45, .6, fine) * .8)
        c = mix(np.broadcast_to(np.asarray(col) * .28, c.shape), c, b)
        c = mix(c, np.asarray(col) * 1.35, smooth(.26, .20, riv) * .7)
        h, ro = b * .012 + .006 * smooth(.3, .15, riv) + .002 * (fine - .5), .55
    elif kind == 'plank':
        n = 9
        e = np.minimum(np.mod(u * n, 1), 1 - np.mod(u * n, 1)) / n
        g = rep(60, 3, 5 + 0, 3)
        id_ = np.sin(np.floor(u * n) * 12.9) * 43758.5
        id_ = id_ - np.floor(id_)
        b = smooth(.002, .006, e)
        c = c * (.62 + .30 * id_ + .60 * (g - .5) + .22 * (big - .5) + .16)[:, None]
        c = mix(np.broadcast_to(np.asarray(col) * .26, c.shape), c, b)
        h, ro = b * .010 + .008 * (g - .5), .85
    else:
        c = c * (.80 + .42 * (big - .5) + .30 * (fine - .5) + .08)[:, None]
        cr = np.abs(rep(5, 5, 9, 3) - .5)
        c = mix(c, np.asarray(col) * .5, smooth(.010, .003, cr) * .5)
        h, ro = .006 * (fine - .5) - .006 * smooth(.010, .003, cr), .9
    run = rep(26, 2, 12, 2)
    c = mix(c, c * .55, smooth(.58, .75, run) * .55)
    C, H_ = np.clip(c, 0, 1).reshape(N, N, 3), h.reshape(N, N)
    d = 2 * tile / N
    nn = np.stack([-(np.roll(H_, -1, 1) - np.roll(H_, 1, 1)) / d, (np.roll(H_, -1, 0) - np.roll(H_, 1, 0)) / d, np.ones_like(H_)], 2)
    nn /= np.linalg.norm(nn, axis=2, keepdims=True)
    M = st.material(name, maps=[jpeg(C, 88), jpeg(nn * .5 + .5, 88), jpeg(np.stack([np.ones_like(H_), np.full_like(H_, ro), np.zeros_like(H_)], 2), 80)])
    TILE[M] = tile
    return M


TILE = {}


def wall(st, node, mat, c, half, a=0.0, top=None, faces='flrt', R=None):
    """A plain block covered in a repeating picture. faces: front, left, right, top, back, under. top: another material for the roof."""
    R = rotz(a) if R is None else np.asarray(R, float)
    c, (x, y, z) = np.asarray(c, float), half
    S_ = dict(f=((-x, -y, -z), (2 * x, 0, 0), (0, 0, 2 * z)), b=((x, y, -z), (-2 * x, 0, 0), (0, 0, 2 * z)), l=((-x, y, -z), (0, -2 * y, 0), (0, 0, 2 * z)),
              r=((x, -y, -z), (0, 2 * y, 0), (0, 0, 2 * z)), t=((-x, -y, z), (2 * x, 0, 0), (0, 2 * y, 0)), u=((-x, y, -z), (2 * x, 0, 0), (0, -2 * y, 0)))
    for k in faces:
        m = top if k == 't' and top is not None else mat
        o, e1, e2 = (A(*q) for q in S_[k])
        l1, l2, t = np.linalg.norm(e1), np.linalg.norm(e2), TILE.get(m, 1.0)
        g = (abs(c[0]) * 1.7 + (0 if k in 'fb' else .37)) % 1
        st.plain(node, m, [c + R @ q for q in (o, o + e1, o + e1 + e2, o + e2)], [(0, 1, 2, 3)], [[(g, 0), (g + l1 / t, 0), (g + l1 / t, l2 / t), (g, l2 / t)]])


def panes(st, name, warm, cool, seed=0, night=True):
    """Sixteen windows as seen from outside, 4 x 4: 0-11 lit, 12-15 dark. Returns (lit material, dark material)."""
    g = np.random.default_rng(seed)
    n = 128
    im = np.zeros((4 * n, 4 * n, 3))
    y, x = np.mgrid[:n, :n] / n
    for i in range(16):
        lit = i < 12
        b = np.asarray([warm, cool, warm, mix(np.asarray(warm), np.asarray(cool), np.array([.5]))[()]][i % 4], float).reshape(3) if lit else K(30, 38, 62)
        c = b * (.50 + .60 * np.exp(-((x - .5) ** 2 + (y - .15) ** 2) * 3))[..., None] if lit else b * (.7 + .6 * smooth(.05, -.05, np.abs(x + y - .9) - .18) + .25 * y)[..., None]
        if lit:
            c = c * (.93 + .14 * noise(np.stack([x.ravel() * 9, y.ravel() * 5, 0 * x.ravel() + i], 1), 3).reshape(n, n))[..., None]
            if i % 3 == 0:                                                  # curtains
                w = .16 + .08 * np.sin(y * 3)
                cu = (x < w) | (x > 1 - w)
                c = np.where(cu[..., None], c * (.52 + .16 * np.sin(x * 120))[..., None] * [1, .72, .74], c)
            if i % 3 == 1:                                                  # a blind half down
                c = np.where((y < .42)[..., None], c * (.62 + .18 * np.sin(y * 150))[..., None], c)
            if i in (2, 5, 7, 10):                                          # somebody looking out
                cx = g.uniform(.35, .65)
                m = (np.hypot(x - cx, y - .52) < .10) | ((np.abs(x - cx) < .19 - .12 * smooth(.75, .62, y)) & (y > .62))
                c = np.where(m[..., None], b * .13, c)
            if i in (4, 8, 11):                                             # a plant, a lamp
                m = (np.hypot((x - .25) * 1.2, y - .78) < .13 + .03 * np.sin(np.arctan2(y - .78, x - .25) * 7)) | ((np.abs(x - .25) < .07) & (y > .86))
                c = np.where(m[..., None], b * .2, c)
        e = (np.minimum(np.minimum(x, 1 - x), np.minimum(y, 1 - y)) < .045) | (np.abs(x - .5) < .022) | (np.abs(y - .46) < .02)
        c = np.where(e[..., None], c * .16, c)
        im[i // 4 * n:(i // 4 + 1) * n, i % 4 * n:(i % 4 + 1) * n] = c
    b = jpeg(np.clip(im, 0, 1), 90)
    return st.material('glow_' + name, maps=[b]), st.material(name + '_dark', maps=[b])


def window(st, node, M, c, a, w, h, i, frame=None):
    lit = i < 12
    card(st, node, M[0] if lit else M[1], c, a, w, h, (i % 4 / 4, (i % 4 + 1) / 4), (1 - (i // 4 + 1) / 4, 1 - i // 4 / 4))
    if frame is not None:
        stand(st, node, frame, c, a, s=(w, 1, h))


def steps(x, y, nat, rows, a0, a1, seed=9, wob=.10, lead=.10, front=.30, back=.55, slope=.55, soft=3.0):
    """Cuts seat steps in the ground: rows of (how far from the middle, height), between headings a0..a1 (degrees)."""
    r, a = np.hypot(x, y), np.degrees(np.arctan2(x, y))
    w = wob * (fbm(np.stack([x * 1.4, y * 1.4, 0 * x], 1), seed, 2) - .5) * 2
    s = np.full(len(x), rows[0][1] - (rows[1][1] - rows[0][1]))
    for rr, z in rows:
        s = np.where(r + w > rr - lead, z, s)
    e = rows[-1]
    s = np.where(r > e[0] + back, e[1] + slope * (r - e[0] - back), s)
    k = smooth(a0 - soft, a0, a) * smooth(a1 + soft, a1, a) * smooth(rows[0][0] - lead - front, rows[0][0] - lead, r)
    return nat * (1 - k) + s * k


def at_ground(fn, x, y):
    return float(fn(np.array([float(x)]), np.array([float(y)]))[0])
