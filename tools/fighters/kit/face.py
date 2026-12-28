"""Give a finished fighter a face that moves: a mouth with an inside (gums, teeth, tongue, throat), a jaw, eyelids, eyes that look
about, and shapes for brows, cheeks and lips. No Blender: it works on the GLB itself and leaves every clip as it is.

    cd tools/fighters/<fighter>; python ../kit/face.py <in.glb> <out.glb>        (<in.glb>: the fighter WITHOUT a face, from before)

Each fighter's own measures are in <fighter>/visage.py. What the game does with it: Runtime/View/FighterView.Face.cs.

New joints (children of the head, unless the fighter already had a jaw): jaw; for each side eye.* (as big as the eyeball, so what hangs
under it lives on a ball of size 1), ball.* the eyeball, lidu.* and lidd.* the lids. Turned about the model's sideways axis they
open the jaw and shut the eyes. The shapes (glTF morph targets, sparse) are in SHAPES below."""
import io
import json
import os
import struct
import sys

import numpy as np

sys.dont_write_bytecode = True
sys.path[:0] = [os.getcwd(), os.path.dirname(os.path.abspath(__file__))]
from graft import Glb, _pack, sweep  # noqa: E402

A = lambda *a: np.array(a, float)
SHAPES = ['browDown', 'browUp', 'browSad', 'smile', 'frown', 'lipUp', 'lipDown', 'shut', 'cheek', 'narrow', 'iris', 'browCock']
smooth = lambda a, b, x: (lambda t: t * t * (3 - 2 * t))(np.clip((np.asarray(x, float) - a) / (b - a), 0, 1))
norm = lambda v: v / np.maximum(1e-12, np.linalg.norm(v, axis=-1, keepdims=True))
# the mouth's own little picture: one colour a cell, 8 across, light (top) to dark (bottom) in each
CELLS = ['flesh', 'gum', 'tongue', 'tooth', 'lid', 'lash', 'lip', 'white']


def swatch(cols):
    """64 x 64: each cell runs from its colour (v 0) to its dark (v 1)."""
    im = np.zeros((64, 64, 3))
    t = np.linspace(0, 1, 64)[:, None]
    for i, k in enumerate(CELLS):
        a, b = (np.array(c, float) for c in cols[k])
        im[:, i * 8:i * 8 + 8] = (a + (b - a) * t)[:, None]
    from PIL import Image
    f = io.BytesIO()
    Image.fromarray(np.clip(im, 0, 255).astype('u1')).save(f, 'PNG')
    return f.getvalue()


def components(F, k):
    lab = np.arange(k)
    while True:
        m, o = lab[F].min(1), lab.copy()
        for j in range(3):
            np.minimum.at(lab, F[:, j], m)
        lab = lab[lab]
        if (lab == o).all():
            return lab


def weld(p):
    return np.unique(np.round(p * 2e4).astype(np.int64), axis=0, return_inverse=True)[1].reshape(-1)


def normals(p, F, ids):
    n = np.zeros((ids.max() + 1, 3))
    c = np.cross(p[F[:, 1]] - p[F[:, 0]], p[F[:, 2]] - p[F[:, 0]])
    for j in range(3):
        np.add.at(n, ids[F[:, j]], c)
    return norm(n)[ids]


class Line:
    """The mouth's line, corner to corner (his right to his left), as points; seen from above it gives the height."""

    def __init__(self, pts, duck=0.0):
        """duck: how steeply the cut drops in front of the line (metres per metre, 10 mm at most), to pass under a hooked beak."""
        self.p, self.duck = np.asarray(pts, float), duck
        self.len = np.concatenate([[0], np.cumsum(np.linalg.norm(np.diff(self.p[:, :2], axis=0), axis=1))])

    def near(self, q):
        """How far along (0..1), the line's height there, and how far off to the side, for places seen from above."""
        q = np.asarray(q, float)
        best, at, z, y = np.full(len(q), 9.0), np.zeros(len(q)), np.zeros(len(q)), np.zeros(len(q))
        for i in range(len(self.p) - 1):
            a, b = self.p[i], self.p[i + 1]
            ab = (b - a)[:2]
            t = np.clip((q[:, :2] - a[:2]) @ ab / max(1e-12, ab @ ab), 0, 1)
            d = np.linalg.norm(q[:, :2] - a[:2] - t[:, None] * ab, axis=1)
            s = d < best
            best[s], z[s], y[s] = d[s], (a[2] + t * (b[2] - a[2]))[s], (a[1] + t * (b[1] - a[1]))[s]
            at[s] = ((self.len[i] + t * (self.len[i + 1] - self.len[i])) / self.len[-1])[s]
        return at, z - np.clip(self.duck * (y - q[:, 1] - .0015), 0, .010), best

    def at(self, u):
        s = np.asarray(u, float) * self.len[-1]
        return np.stack([np.interp(s, self.len, self.p[:, k]) for k in range(3)], -1)


class Body:
    """The GLB's skinned body as arrays (kit axes: z up, facing -y), growing."""

    def __init__(self, path, name):
        self.G = Glb(path)
        g = self.g = self.G.g
        if any(n.get('name') == 'lidu.l' for n in g['nodes']):
            raise SystemExit('this one already has a face: start from the GLB before it')
        self.node = next(n for n in g['nodes'] if n.get('name') == name and 'mesh' in n)
        self.prim = g['meshes'][self.node['mesh']]['primitives'][0]
        a = self.prim['attributes']
        flip = lambda v: np.stack([v[:, 0], -v[:, 2], v[:, 1]], 1).astype(float)
        self.p, self.n = flip(self.G.acc(a['POSITION'])), flip(self.G.acc(a['NORMAL']))
        self.uv = self.G.acc(a['TEXCOORD_0']).astype(float)
        self.tan = self.G.acc(a['TANGENT']).astype(float) if 'TANGENT' in a else None
        self.names = list(self.G.joints(self.node['skin']))
        rows = np.arange(len(self.p))[:, None]
        self.w = np.zeros((len(self.p), len(self.names)), np.float32)
        np.add.at(self.w, (rows, self.G.acc(a['JOINTS_0']).astype(int)), self.G.acc(a['WEIGHTS_0']))
        self.F = self.G.acc(self.prim['indices']).reshape(-1, 3).astype(int)
        self.side = np.zeros(len(self.p))
        self.relabel()

    def relabel(self):
        ids = weld(self.p)
        self.lab = components(ids[self.F], ids.max() + 1)[ids]

    def part(self, near, most=None):
        """The piece whose skin passes nearest a place (most: only pieces of no more corners than this)."""
        d = np.linalg.norm(self.p - near, axis=1)
        if most:
            _, i, c = np.unique(self.lab, return_inverse=True, return_counts=True)
            d = np.where(c[i] <= most, d, 9)
        return self.lab == self.lab[d.argmin()]

    def texture(self):
        from PIL import Image
        g = self.g
        m = g['materials'][self.prim['material']]
        im = g['images'][g['textures'][m['pbrMetallicRoughness']['baseColorTexture']['index']]['source']]
        v = g['bufferViews'][im['bufferView']]
        return np.asarray(Image.open(io.BytesIO(self.G.b[v['byteOffset']:v['byteOffset'] + v['byteLength']])).convert('RGB'))

    def colour(self, sel):
        T = self.texture()
        s = T.shape[0]
        uv = self.uv[sel] % 1
        return np.median(T[np.minimum((uv[:, 1] * s).astype(int), s - 1), np.minimum((uv[:, 0] * s).astype(int), s - 1)], axis=0)

    def add(self, p, n, uv, w, side):
        k = len(self.p)
        self.p, self.n, self.uv = np.concatenate([self.p, p]), np.concatenate([self.n, n]), np.concatenate([self.uv, uv])
        self.w, self.side = np.concatenate([self.w, w.astype(np.float32)]), np.concatenate([self.side, side])
        return k

    def cut(self, sel, s, inside):
        """Part the skin along s = 0 where inside(places) says so. The two edges stay together until something moves one."""
        s = np.where(np.abs(s) < 1e-7, 1e-7, s)
        ids = weld(self.p)
        T = np.nonzero(sel[self.F[:, 0]] & (np.ptp(np.sign(s[self.F]), axis=1) > 0))[0]
        flag, tips, cross = {}, set(), {}
        where = lambda a, b: (a, b) if ids[a] < ids[b] else (b, a)
        def point(a, b):
            a, b = where(a, b)
            t = s[a] / (s[a] - s[b])
            return self.p[a] + t * (self.p[b] - self.p[a]), t
        for t in T:
            for a, b in ((0, 1), (1, 2), (2, 0)):
                a, b = self.F[t, a], self.F[t, b]
                k = (ids[where(a, b)[0]], ids[where(a, b)[1]])
                if s[a] * s[b] < 0 and k not in flag:
                    flag[k] = bool(inside(point(a, b)[0][None])[0])
        on = lambda a, b: flag.get((ids[where(a, b)[0]], ids[where(a, b)[1]]), False)
        for t in T:
            v = self.F[t]
            e = [(a, b) for a, b in ((v[0], v[1]), (v[1], v[2]), (v[2], v[0])) if on(a, b)]
            if len(e) == 1:
                a, b = where(*e[0])
                tips.add((ids[a], ids[b]))
        P, N, U, W, S, X = [], [], [], [], [], []
        base = len(self.p)
        def new(a, b, side):
            a, b = where(a, b)
            if (ids[a], ids[b]) in tips:
                side = 0
            if (a, b, side) not in cross:
                q, t = point(a, b)
                cross[a, b, side] = base + len(P)
                P.append(q); N.append(norm(self.n[a] + t * (self.n[b] - self.n[a]))); U.append(self.uv[a] + t * (self.uv[b] - self.uv[a]))
                W.append(self.w[a] + t * (self.w[b] - self.w[a])); S.append(side)
                if self.tan is not None:
                    X.append(np.append(norm(self.tan[a, :3] + t * (self.tan[b, :3] - self.tan[a, :3])), self.tan[a, 3]))
            return cross[a, b, side]
        out, dead = [], []
        for t in T:
            v = list(self.F[t])
            e = [i for i in range(3) if on(v[i], v[(i + 1) % 3])]
            if not e:
                continue
            dead.append(t)
            if len(e) == 1:
                a, b, c = (v[(e[0] + i) % 3] for i in range(3))
                m = new(a, b, 0)
                out += [(a, m, c), (m, b, c)]
            else:
                i = next(i for i in range(3) if s[v[i]] * s[v[(i + 1) % 3]] < 0 and s[v[i]] * s[v[(i + 2) % 3]] < 0)
                a, b, c = (v[(i + j) % 3] for j in range(3))
                h, l = np.sign(s[a]), np.sign(s[b])
                out += [(a, new(a, b, h), new(a, c, h)), (new(a, b, l), b, c), (new(a, b, l), c, new(a, c, l))]
        keep = np.ones(len(self.F), bool)
        keep[dead] = False
        self.F = np.concatenate([self.F[keep], np.array(out, int)])
        self.lab = np.concatenate([self.lab, np.full(len(P), self.lab[np.nonzero(sel)[0][0]])])
        if self.tan is not None:
            self.tan = np.concatenate([self.tan, X])
        self.add(np.array(P), np.array(N), np.array(U), np.array(W), np.array(S, float))
        return np.arange(base, len(self.p))

    def drop(self, tris):
        self.F = self.F[~tris]


class Inside:
    """What is made new, on its own material: strips and tubes, each corner with its colour, joints and lip."""

    def __init__(self):
        self.p, self.c, self.w, self.s, self.F, self.k = [], [], [], [], [], 0
        self.grin = []                                                                      # (runs of new corners that go with a grin's teeth)

    def put(self, p, F, cell, v, w, side=0.0, toward=None, away=None):
        """w: {joint: share}. toward: a place its faces should look to; away: one they should look away from."""
        p = np.asarray(p, float)
        F = np.array([t for q in F for t in ([q] if len(q) == 3 else [(q[0], q[1], q[2]), (q[0], q[2], q[3])])], int)
        n = np.cross(p[F[:, 1]] - p[F[:, 0]], p[F[:, 2]] - p[F[:, 0]])
        m = p[F].mean(1)
        if toward is not None or away is not None:
            d = (np.asarray(toward) - m) if toward is not None else (m - np.asarray(away))
            bad = (n * d).sum(1) < 0
            F[bad] = F[bad][:, ::-1]
        self.p.append(p)
        self.c.append(np.stack([np.full(len(p), (CELLS.index(cell) + 0.5) / 8), 0.02 + 0.96 * np.clip(np.broadcast_to(v, len(p)), 0, 1)], 1))
        self.w.append({k: np.broadcast_to(np.asarray(x, float), len(p)) for k, x in w.items()})
        self.s.append(np.broadcast_to(np.asarray(side, float), len(p)))
        self.F.append(F + self.k)
        self.k += len(p)

    def grid(self, P, cell, v, w, side=0.0, **k):
        """P: rows x columns x 3."""
        r, c = P.shape[:2]
        F = [(i * c + j, i * c + j + 1, (i + 1) * c + j + 1, (i + 1) * c + j) for i in range(r - 1) for j in range(c - 1)]
        f = lambda x: np.broadcast_to(x, (r, c)).reshape(-1)
        self.put(P.reshape(-1, 3), F, cell, f(v), {a: f(b) for a, b in w.items()}, f(side), **k)

    def peg(self, root, tip, out, wide, deep, w, blunt=0.35, cell='tooth'):
        """A tooth: a rounded peg, `out` the way its face looks."""
        z = norm(tip - root)
        x = norm(np.cross(out, z))
        y = np.cross(z, x)
        prof = [(0, .86), (.30, 1.0), (.62, .86 if blunt > .3 else .66), (.88, blunt + .22 if blunt > .3 else .30), (1.0, blunt * .55)]
        a = np.linspace(0, 2 * np.pi, 9)[:-1]
        P = [root + z * t * np.linalg.norm(tip - root) + x * np.cos(b) * wide * r + y * np.sin(b) * deep * r for t, r in prof for b in a] + [tip]
        F = [(i * 8 + j, i * 8 + (j + 1) % 8, i * 8 + 8 + (j + 1) % 8, i * 8 + 8 + j) for i in range(4) for j in range(8)] + [(32 + j, 32 + (j + 1) % 8, 40) for j in range(8)]
        P = np.array(P)
        self.put(P, F, cell, np.append(np.repeat([.75, .35, .1, 0, 0], 8), 0), w, away=(root + tip) / 2)

    def tube(self, pts, r, w, cell, v=0.2, n=8, flat=1.0, up=(0, 0, 1)):
        pts = np.asarray(pts, float)
        r = np.broadcast_to(np.asarray(r, float), (len(pts),))
        t = norm(np.gradient(pts, axis=0))
        s = norm(np.cross(t, np.asarray(up, float)))
        u = np.cross(s, t)
        a = np.linspace(0, 2 * np.pi, n + 1)[:-1]
        P = pts[:, None] + r[:, None, None] * (s[:, None] * np.cos(a)[None, :, None] + u[:, None] * np.sin(a)[None, :, None] * flat)
        F = [(i * n + j, i * n + (j + 1) % n, (i + 1) * n + (j + 1) % n, (i + 1) * n + j) for i in range(len(pts) - 1) for j in range(n)]
        F += [tuple(range(n)), tuple((len(pts) - 1) * n + j for j in range(n))]
        F = [q for f in F for q in ([f] if len(f) < 5 else [(f[0], f[i], f[i + 1]) for i in range(1, len(f) - 1)])]
        mid = np.repeat(pts, n, 0)
        # each face looks away from the tube's own middle
        PP = P.reshape(-1, 3)
        F = np.array([t for q in F for t in ([q] if len(q) == 3 else [(q[0], q[1], q[2]), (q[0], q[2], q[3])])], int)
        nn = np.cross(PP[F[:, 1]] - PP[F[:, 0]], PP[F[:, 2]] - PP[F[:, 0]])
        bad = (nn * (PP[F].mean(1) - mid[F].mean(1))).sum(1) < 0
        F[bad] = F[bad][:, ::-1]
        self.put(PP, F, cell, v, w)

    def tongue(self, back, tip, wide, high, w):
        """From the throat to its tip: `wide` half across, `high` thick, a groove down its middle."""
        rows, cols = 9, 11
        t, a = np.linspace(0, 1, rows), np.linspace(0, np.pi, cols)
        P = np.zeros((rows, cols, 3))
        for i, u in enumerate(t):
            c = back + (tip - back) * u + A(0, 0, 1) * high * .5 * np.sin(np.pi * u)
            k = np.sqrt(max(0.0, 1 - max(0.0, (u - .55) / .45) ** 2)) * (.80 + .20 * np.sin(np.pi * min(1, u * 1.2)))
            for j, b in enumerate(a):
                P[i, j] = c + A(-np.cos(b) * wide * k, 0, high * k * (np.sin(b) - .30 * np.exp(-((b - np.pi / 2) / .30) ** 2)))
        V = np.broadcast_to((.55 - .5 * t)[:, None], (rows, cols)) + .25 * np.exp(-((a - np.pi / 2) / .25) ** 2)[None]
        self.grid(P, 'tongue', V, w, away=(back + tip) / 2 - A(0, 0, high * 3))


def lids(I, E, R, side, tilt, start, reach=150, low=True, low_start=62, low_tilt=.12, r=1.030, yaw=0):
    """Two shells round the eyeball that turn about the line through its corners. `start`: degrees above straight ahead where the
    upper one's edge waits; it is shut a little under the middle. Returned: each lid's own axes (columns), in the ball's space."""
    out = {}
    sg = 1 if side == 'l' else -1
    for name, k, a0, ln, tl in [('lidu', 1, start, reach, tilt)] + ([('lidd', -1, low_start, 95, low_tilt)] if low else []):
        L = np.stack([norm(A(np.cos(tl), 0, np.sin(tl) * sg)), A(0, 1, 0), norm(A(-np.sin(tl) * sg, 0, np.cos(tl)))], 1)
        c, d = np.cos(np.radians(yaw)), np.sin(np.radians(yaw)) * sg                         # (yaw: eyes set on the sides of a head look outward)
        L = A(*[[c, -d, 0], [d, c, 0], [0, 0, 1]]).reshape(3, 3) @ L
        rr_ = r + (.018 if k > 0 else 0)                                                    # (the upper closes over the lower)
        th, ph = np.radians(np.linspace(-84, 84, 17)), np.radians(a0 + np.linspace(0, ln, 12))
        for q, cell, v in (((lambda f, rr: rr * np.stack([np.sin(th), -np.cos(th) * np.cos(f), k * np.cos(th) * np.sin(f)], 1)), 'lid', None),):
            P = np.stack([q(f, rr_) for f in ph])
            V = np.broadcast_to(np.linspace(.0, .55, 12)[:, None], P.shape[:2])
            wt = {name + '.' + side: 1.0}
            to = lambda P: (P @ L.T) * R + E
            I.grid(to(P), cell, V, wt, away=E)
            edge = np.stack([q(ph[0], rr_), q(ph[0] - .035, rr_ * 1.012), q(ph[0] - .075, rr_ * 1.004), q(ph[0] - .075, .985)])      # the lash line: a dark lip along its edge
            I.grid(to(edge), 'lash', 0.2, wt, away=E + A(0, 0, k) * R * .2)
        out[name] = L
    return out


def build(src, dst, V):
    B = Body(src, V.NAME)
    I = Inside()
    to, un = V.to, V.un
    k = (to(np.eye(3)) - to(np.zeros((3, 3)))).diagonal()                                    # face space's own stretch
    q = un(B.p)
    ln = Line(V.LINE, getattr(V, 'DUCK', 0.0))
    a = ln.len[-1] / 2 if not hasattr(V, 'HALF') else V.HALF
    skin = np.zeros(len(B.p), bool)
    for s in V.SKIN:
        skin |= B.part(to(A(*s)))
    jaw_new = 'jaw' not in B.names
    # --- the new joints -----------------------------------------------------------------------------------------------------
    joints = []                                                                             # name, parent, 3x3 axes (kit), place
    if jaw_new:
        joints.append(('jaw', 'head', np.eye(3), to(A(*V.HINGE))))
    EL = A(*V.EYE)
    ER = np.broadcast_to(np.asarray(V.EYE_R, float), 3)
    for s, m in (('l', A(1, 1, 1)), ('r', A(-1, 1, 1))):
        joints += [('eye.' + s, 'head', np.diag(ER * k), to(EL * m)), ('ball.' + s, 'eye.' + s, np.eye(3), None)]
    for s, m in (('l', A(1, 1, 1)), ('r', A(-1, 1, 1))):
        n0 = len(I.p)
        L = lids(I, EL * m, ER, s, **V.LIDS)
        for n, M in L.items():
            joints.append((n + '.' + s, 'eye.' + s, M, None))
    names = B.names + [j[0] for j in joints]
    ix = {n: i for i, n in enumerate(names)}
    B.w = np.concatenate([B.w, np.zeros((len(B.w), len(joints)), np.float32)], 1)
    B.names = names
    # --- the mouth ----------------------------------------------------------------------------------------------------------
    u, z, off = ln.near(q)
    if V.CUT:
        B.first_cut = len(B.p)
        rim = B.cut(skin, np.where(off < a, q[:, 2] - z, 9.0), lambda p: V.inside(un(p), ln))
        q = un(B.p)
        u, z, off = ln.near(q)
        skin = np.concatenate([skin, np.ones(len(rim), bool)])
    V.pocket(B, q, skin, ln)
    q = un(B.p)
    V.mouth(I, ln, B, q)
    for near in V.TEETH:                                                                    # teeth he had: parted between upper and lower
        V.teeth(B, B.part(to(A(*near)), 1200), I, un, to)
        q = un(B.p)
    u, z, off = ln.near(q)
    skin = np.concatenate([skin, np.zeros(len(q) - len(skin), bool)])
    # which lip: places right on the parted edge know from the cut
    side = np.where(B.side != 0, B.side, np.sign(q[:, 2] - z))
    side = np.where((B.side == 0) & (np.arange(len(q)) >= len(q) - 0), 0, side)
    soft = skin.copy()
    for s in V.SOFT:
        soft |= B.part(to(A(*s)))
    # --- weights: the jaw takes what is under the line, from the corners forward --------------------------------------------
    def jaw(p, sd, z, u):
        c = np.where(p[:, 0] > 0, ln.p[-1, 1], ln.p[0, 1])                                  # that side's corner: how far forward it is
        cz = np.where(p[:, 0] > 0, ln.p[-1, 2], ln.p[0, 2])
        t = (c - p[:, 1]) + V.SLOPE * np.maximum(0, cz - p[:, 2])
        j = smooth(0, V.HANG * a, t)
        low = np.where(sd < 0, 1.0, 0.0)
        return j * low * smooth(V.CHIN - .02 * a, V.CHIN + getattr(V, 'CHIN_SOFT', .10) * a, p[:, 2])
    B_j = jaw(q, side, z, u) * soft
    hd = B.w[:, ix['head']] + (0 if jaw_new else B.w[:, ix['jaw']])
    B.w[soft, ix['head']] = (hd * (1 - B_j))[soft]
    for n in getattr(V, 'GIVES', ()):                                                        # (what else the skin under his mouth hangs on)
        hd = hd + B.w[:, ix[n]]
        B.w[soft, ix[n]] *= (1 - B_j)[soft]
    B.w[soft, ix['jaw']] = (hd * B_j)[soft]
    # lower teeth he had go as the lip in front of them does, or they would come out through his cheeks
    ride = np.zeros(len(q), bool)
    for at in getattr(V, 'RIDE', ()):
        ride |= B.part(to(A(*at)), 300)
    if hasattr(B, 'grin'):
        ride[:len(B.grin)] |= B.grin & (B.w[:len(B.grin), ix['jaw']] > .5)
    j = jaw(q, np.full(len(q), -1.0), z, u)
    B.w[ride] = 0
    B.w[ride, ix['jaw']], B.w[ride, ix['head']] = j[ride], 1 - j[ride]
    if getattr(V, 'STRINGS', False):                                                        # what would still hang between his lips like a string
        web = skin[B.F].all(1) & (np.ptp(side[B.F], axis=1) > 0) & (np.ptp(B.w[:, ix['jaw']][B.F], axis=1) > .45)
        print('strings', web.sum())
        B.drop(web)
    # eyes and the lids he had
    for s, m in (('l', A(1, 1, 1)), ('r', A(-1, 1, 1))):
        e = B.part(to((EL + A(0, -ER[1], 0)) * m), 900)
        B.w[e] = 0
        B.w[e, ix['ball.' + s]] = 1
        for at, bone in getattr(V, 'OLD_LIDS', ()):
            e = B.part(to(A(*at) * m), 300)
            B.w[e] = 0
            B.w[e, ix[bone + '.' + s]] = 1
    # --- all in one list: his own body, then what is new --------------------------------------------------------------------
    nI = I.k
    Ip, Ic, Is = np.concatenate(I.p), np.concatenate(I.c), np.concatenate(I.s)
    Iw = np.zeros((nI, len(names)), np.float32)
    o = 0
    for p, w in zip(I.p, I.w):
        for n, x in w.items():
            if n == 'jawfit':                                                               # (as the skin beside it goes)
                pp = p
                j = jaw(pp, np.full(len(pp), -1.0), None, None) * x
                Iw[o:o + len(p), ix['jaw']] += j
                Iw[o:o + len(p), ix['head']] += x - j
            else:
                Iw[o:o + len(p), ix[n]] += x
        o += len(p)
    IF = np.concatenate(I.F)
    # --- shapes -------------------------------------------------------------------------------------------------------------
    Q = np.concatenate([q, Ip])
    S = np.concatenate([side, Is])
    ownI = np.concatenate([np.zeros(len(q), bool), np.ones(nI, bool)])
    softA = np.concatenate([soft, Is != 0])
    grin = np.zeros(len(Q), bool)                                                           # a grin's own teeth: they widen and narrow with it
    if hasattr(B, 'grin'):
        grin[:len(B.grin)] = B.grin
        for i, j in I.grin:
            grin[len(q) + i:len(q) + j] = True
    fade = np.concatenate([np.ones(len(q)), np.clip(np.abs(Is), 0, 1)])
    D = {}
    cling = ownI & bool(getattr(V, 'CLING', False))                                         # (see `inner`)
    act = np.nonzero((softA | grin | cling) & (Q[:, 1] < V.FRONT + .16 * cling))[0]
    P = Q[act]
    ax, sg = np.abs(P[:, 0]), np.where(P[:, 0] < 0, -1.0, 1.0)
    uu, zz, oo = ln.near(P)
    r = ER[2]
    br = np.asarray(V.BROW, float)
    bz, by = np.interp(ax, br[:, 0], br[:, 2]), np.interp(ax, br[:, 0], br[:, 1])
    t = np.clip((ax - br[0, 0]) / (br[-1, 0] - br[0, 0]), 0, 1)
    gb = np.exp(-(np.abs(P[:, 2] - bz) / (V.BROW_FALL * r)) ** 2.4) * smooth(br[-1, 0] + 1.1 * r, br[-1, 0] + .1 * r, ax) * smooth(by + 1.6 * r, by + .5 * r, P[:, 1])
    Z = np.zeros(len(P))
    v3 = lambda x, y, z: np.stack([x + Z, y + Z, z + Z], 1)
    brow = V.BROW_K * r
    nose = np.exp(-np.maximum(0, np.linalg.norm((P - A(*V.NOSE[0])) / A(*V.NOSE[1]), axis=1) - 1) ** 2 / .16) * np.sign(np.maximum(0, .02 + P[:, 2] - zz))   # his nose keeps its shape
    D['browDown'] = gb[:, None] * v3(-sg * .16 * brow * (1 - t), 0, -brow * (.62 * (1 - t) - .10 * t))
    D['browUp'] = gb[:, None] * v3(0, 0, brow * (.95 - .15 * t))
    D['browSad'] = gb[:, None] * v3(-sg * .10 * brow * (1 - t), 0, brow * (1.25 * (1 - t) ** 1.2 - .55 * t))
    D['browCock'] = gb[:, None] * v3(0, 0, np.where(sg > 0, 1.15 * brow * (.35 + .65 * t), -.25 * brow))
    sd = S[act]
    up, lo = np.maximum(0, np.sign(sd)), np.maximum(0, -np.sign(sd))
    dz = P[:, 2] - zz
    cor = np.where((sg > 0)[:, None], ln.p[-1], ln.p[0])
    # (V.CLING: the gums behind the lips go exactly as the lips in front of them do, or a wide mouth's show at its corners)
    inner = (act >= len(q)) & bool(getattr(V, 'CLING', False))
    Pf = np.where(inner[:, None], np.stack([P[:, 0], np.minimum(P[:, 1], cor[:, 1]), P[:, 2]], 1), P)
    gc = np.exp(-(((Pf - cor) / (V.CORNER * a)) ** 2).sum(1))
    front = smooth(ln.p[[0, -1], 1].max() + .35 * a, ln.p[[0, -1], 1].max() - .05 * a, Pf[:, 1])
    m = V.LIP * a
    D['smile'] = gc[:, None] * v3(sg * .30 * m, .20 * m, .85 * m)
    mid = np.sin(np.pi * np.clip(uu, 0, 1))                                                 # 1 in the middle of the mouth, 0 at its corners
    along = np.exp(-(np.abs(dz) / (.45 * a)) ** 2) * front
    D['frown'] = gc[:, None] * v3(sg * .05 * m, -.05 * m, -.95 * m) + (along * mid ** 2)[:, None] * v3(0, 0, .28 * m)
    uf, lf = (np.exp(-np.maximum(0, x) / (.30 * a)) * front * mid ** .6 for x in (dz - V.OPEN, -dz - V.OPEN))
    D['lipUp'] = (up * uf)[:, None] * v3(0, -.10 * m, .80 * m)
    D['lipDown'] = (lo * lf)[:, None] * v3(0, -.10 * m, -.80 * m)
    D['shut'] = V.shut(P, sd, zz, dz, uu, front)
    chk = A(.80 * abs(ln.p[-1, 0]) + .10 * EL[0], 0, .52 * ln.p[-1, 2] + .48 * (EL[2] - ER[2]))
    gk = np.exp(-((ax - chk[0]) / (.42 * a)) ** 2 - ((P[:, 2] - chk[2]) / (.30 * a)) ** 2) * front
    D['cheek'] = gk[:, None] * v3(sg * .22 * m, -.25 * m, .50 * m)
    gn = np.exp(-(np.abs(dz) / (.55 * a)) ** 2) * front
    D['narrow'] = gn[:, None] * v3(-P[:, 0] * .34, -.22 * m * mid, 0) + (gn * mid)[:, None] * v3(0, 0, .22 * m * np.sign(sd))
    e0 = np.minimum(1.045, _ball(P, EL, ER))
    full = {}
    for n, d in D.items():
        g = grin[act]
        if n in ('smile', 'frown', 'narrow'):
            d = np.where(g[:, None], d * A(1, 1, .8), d * np.where(inner, 1, fade[act])[:, None])
        else:
            d = np.where(g[:, None], 0, d * fade[act][:, None])
        d = d * (1 - nose[:, None]) + nose[:, None] * v3(0, 0, {'lipUp': .30, 'shut': -.10, 'browDown': -.10, 'browUp': .12, 'browSad': .10}.get(n, 0) * m)
        if n != 'narrow' and n not in ('smile', 'frown', 'lipUp', 'lipDown', 'shut'):        # skin that slides over an eye stays outside it
            for _ in range(2):
                pp = P + d
                e = _ball(pp, EL, ER)
                bad = e < e0
                c = EL * np.where((pp[:, 0] < 0)[:, None], A(-1, 1, 1), 1.0)
                d = np.where(bad[:, None], c + (pp - c) * (e0 / np.maximum(e, 1e-6))[:, None] - P, d)
        x = np.zeros_like(Q)
        x[act] = d
        full[n] = x
    # the iris drawn small (fright): its colours slid over the ball toward the middle of his gaze
    x = np.zeros_like(Q)
    for s, mm in (('l', A(1, 1, 1)), ('r', A(-1, 1, 1))):
        e = np.nonzero(np.concatenate([B.w[:, ix['ball.' + s]] > .5, np.zeros(nI, bool)]))[0]
        c = EL * mm
        b = (Q[e] - c) / ER
        rr = np.linalg.norm(b, axis=1, keepdims=True)
        b = b / rr
        g = norm((A(*V.GAZE) * mm - c) / ER)
        ang = np.arccos(np.clip(b @ g, -1, 1))
        lim = V.IRIS
        an = np.where(ang < lim, ang * .58, np.where(ang < 2.2 * lim, .58 * lim + (ang - lim) * (2.2 - .58) / 1.2, ang))
        tn = norm(b - (b @ g)[:, None] * g)
        x[e] = ((np.cos(an)[:, None] * g + np.sin(an)[:, None] * tn) * rr - b * rr) * ER
    full['iris'] = x
    # shapes only this fighter has (V.more: name -> how far every point goes), off his eyes and lids
    more = []
    if hasattr(V, 'more'):
        eye = np.concatenate([B.w, Iw])[:, [i for n, i in ix.items() if n.startswith(('ball.', 'lid'))]].sum(1) > .5
        for n, d in V.more(Q, EL, ER).items():
            full[n] = np.where(eye[:, None], 0, d)
            more.append(n)
    # --- normals, then out --------------------------------------------------------------------------------------------------
    PA = to(Q)
    FA = np.concatenate([B.F, IF + len(q)])
    ids = weld(PA + ownI[:, None] * 5)                                                      # (what is new isn't smoothed into the skin)
    lipside = np.concatenate([B.side, np.zeros(nI)])
    ids = np.unique(np.stack([ids, lipside.astype(int)], 1), axis=0, return_inverse=True)[1].reshape(-1)
    base = normals(PA, FA, ids)
    NA = np.concatenate([B.n, base[len(q):]])
    T = []
    for n in SHAPES + more:
        d = full[n] * k
        moved = np.linalg.norm(d, axis=1) > 2e-5
        near = np.zeros(ids.max() + 1, bool)
        tm = moved[FA].any(1)
        near[ids[FA[tm]]] = True
        use = near[ids]
        dn = normals(PA + d, FA, ids) - base
        T.append((n, np.nonzero(use)[0], d[use], dn[use]))
    write(B, dst, V, PA, NA, np.concatenate([B.uv, Ic]), np.concatenate([B.w, Iw]), B.F, IF + len(q), T, joints, swatch(V.colours(B, q, skin)))
    print(V.NAME, 'body', len(q), 'new', nI, 'tris', len(B.F), '+', len(IF), 'shapes', {n: len(i) for n, i, _, _ in T})


def _ball(p, E, R):
    c = E * np.where((p[:, 0] < 0)[:, None], A(-1, 1, 1), 1.0)
    return np.linalg.norm((p - c) / R, axis=1)


def write(B, dst, V, p, n, uv, w, F1, F2, shapes, joints, picture):
    g, G = B.g, B.G
    buf = bytearray(G.b)
    gl = lambda v: np.stack([v[:, 0], v[:, 2], -v[:, 1]], 1).astype('<f4')
    def acc(a, t, target=None):
        a = np.ascontiguousarray(a)
        ct = {'f': 5126, 'u': {4: 5125, 2: 5123, 1: 5121}.get(a.dtype.itemsize)}[a.dtype.kind]
        d = {'bufferView': _pack(buf, g, a.tobytes(), target), 'componentType': ct, 'count': len(a), 'type': t}
        if t == 'VEC3' and target:
            d['min'], d['max'] = a.min(0).tolist(), a.max(0).tolist()
        g['accessors'].append(d)
        return len(g['accessors']) - 1
    # joints: nodes under their parents, rest matrices after the skin's own
    sk = g['skins'][B.node['skin']]
    ni = {x.get('name'): i for i, x in enumerate(g['nodes'])}
    rest = {k: M for k, M in G.joints(B.node['skin']).items()}
    C = np.array([[1, 0, 0, 0], [0, 0, 1, 0], [0, -1, 0, 0], [0, 0, 0, 1.0]])                 # kit axes to glTF's
    old = G.acc(sk['inverseBindMatrices']).reshape(-1, 16)
    ibm = [old]
    for name, par, M, at in joints:
        L = np.eye(4)
        if at is not None:                                                                  # said in the model's space
            L[:3, :3], L[:3, 3] = M, at
            L = C @ L @ C.T
            loc = np.linalg.inv(rest[par]) @ L
        else:                                                                               # said in its parent's
            L[:3, :3] = M
            loc = C @ L @ C.T
        rest[name] = rest[par] @ loc
        s = np.linalg.norm(loc[:3, :3], axis=0)
        x = {'name': name, 'translation': loc[:3, 3].tolist(), 'rotation': _quat(loc[:3, :3] / s).tolist(), 'scale': s.tolist()}
        # (the eye's stretch runs along the model's own axes, so it is exact only while the head's rest is square to them)
        g['nodes'].append(x)
        ni[name] = len(g['nodes']) - 1
        g['nodes'][ni[par]].setdefault('children', []).append(ni[name])
        sk['joints'].append(ni[name])
        got = rest[par] @ _trs(x)
        rest[name] = got
        ibm.append(np.linalg.inv(got).T.reshape(1, 16))
    sk['inverseBindMatrices'] = acc(np.concatenate(ibm).astype('<f4'), 'MAT4')
    o = np.argsort(-w, 1)[:, :4]
    ww = np.take_along_axis(w, o, 1)
    ww = np.where(ww < .004, 0, ww)
    ww = (ww / ww.sum(1, keepdims=True)).astype('<f4')
    o = np.where(ww > 0, o, 0).astype('<u2')
    pic = _pack(buf, g, picture)
    g['images'].append({'bufferView': pic, 'mimeType': 'image/png', 'name': V.NAME.lower() + '_mouth'})
    g['textures'].append({'sampler': g['textures'][0].get('sampler', 0), 'source': len(g['images']) - 1})
    g['materials'].append({'name': V.NAME + '_Mouth', 'pbrMetallicRoughness': {'baseColorTexture': {'index': len(g['textures']) - 1}, 'metallicFactor': 0.0, 'roughnessFactor': 0.45}})
    k = len(B.p)
    prims = []
    for lo, hi, F, mat in ((0, k, F1, B.prim['material']), (k, len(p), F2 - k, len(g['materials']) - 1)):
        at = {'POSITION': acc(gl(p[lo:hi]), 'VEC3', 34962), 'NORMAL': acc(gl(norm(n[lo:hi])), 'VEC3', 34962), 'TEXCOORD_0': acc(uv[lo:hi].astype('<f4'), 'VEC2', 34962),
              'JOINTS_0': acc(o[lo:hi], 'VEC4', 34962), 'WEIGHTS_0': acc(ww[lo:hi], 'VEC4', 34962)}
        if B.tan is not None and lo == 0:
            at['TANGENT'] = acc(B.tan.astype('<f4'), 'VEC4', 34962)
        pr = {'attributes': at, 'indices': acc(F.reshape(-1).astype('<u4'), 'SCALAR', 34963), 'material': mat, 'targets': []}
        for name, i, d, dn in shapes:
            s = (i >= lo) & (i < hi)
            ii, dd, nn = i[s] - lo, gl(d[s]), gl(dn[s])
            if not len(ii):                                                                 # (a sparse list can't be empty)
                ii, dd, nn = np.array([0]), np.zeros((1, 3), '<f4'), np.zeros((1, 3), '<f4')
            iv = _pack(buf, g, ii.astype('<u4').tobytes())
            tg = {}
            for key, v in (('POSITION', dd), ('NORMAL', nn)):
                e = {'componentType': 5126, 'count': hi - lo, 'type': 'VEC3', 'sparse': {'count': len(ii), 'indices': {'bufferView': iv, 'componentType': 5125}, 'values': {'bufferView': _pack(buf, g, v.astype('<f4').tobytes())}}}
                if key == 'POSITION':
                    e['min'], e['max'] = np.minimum(0, v.min(0)).tolist(), np.maximum(0, v.max(0)).tolist()
                g['accessors'].append(e)
                tg[key] = len(g['accessors']) - 1
            pr['targets'].append(tg)
        prims.append(pr)
    m = g['meshes'][B.node['mesh']]
    m['primitives'] = prims
    m['weights'] = [0.0] * len(shapes)
    m['extras'] = {'targetNames': [s[0] for s in shapes]}
    sweep(g, buf, {x['mesh'] for x in g['nodes'] if 'mesh' in x}, dst)


def _quat(R):
    w = np.sqrt(max(0, 1 + R[0, 0] + R[1, 1] + R[2, 2])) / 2
    if w > 1e-4:
        q = A((R[2, 1] - R[1, 2]) / (4 * w), (R[0, 2] - R[2, 0]) / (4 * w), (R[1, 0] - R[0, 1]) / (4 * w), w)
    else:
        i = int(np.argmax(np.diag(R)))
        j, k = (i + 1) % 3, (i + 2) % 3
        s = 2 * np.sqrt(max(1e-12, 1 + R[i, i] - R[j, j] - R[k, k]))
        q = np.zeros(4)
        q[i], q[j], q[k], q[3] = s / 4, (R[j, i] + R[i, j]) / s, (R[k, i] + R[i, k]) / s, (R[k, j] - R[j, k]) / s
    return q / np.linalg.norm(q)


def _trs(x):
    a, b, c, d = x['rotation']
    M = np.eye(4)
    M[:3, :3] = np.array([[1 - 2 * (b * b + c * c), 2 * (a * b - c * d), 2 * (a * c + b * d)], [2 * (a * b + c * d), 1 - 2 * (a * a + c * c), 2 * (b * c - a * d)],
                          [2 * (a * c - b * d), 2 * (b * c + a * d), 1 - 2 * (a * a + b * b)]]) * np.array(x['scale'])
    M[:3, 3] = x['translation']
    return M


def sack(I, rimU, rimL, C, hu, hl, lip, inward, face=None):
    """The mouth's inside behind a parted line: the lips' own thickness, then palate and floor back to the throat C.
    face: how far down (up) the palate (floor) looks for which side of it shows; needed for a flat one."""
    n = len(rimU)
    for sgn, R, h in ((1, rimU, hu), (-1, rimL, hl)):
        e = np.sin(np.pi * np.linspace(0, 1, n))[:, None] ** .5                             # nothing at the corners
        up = A(0, 0, sgn)
        d = np.concatenate([[0], np.cumsum(np.linalg.norm(np.diff(R, axis=0), axis=1))])
        g = np.exp(-((d[:, None] - d[None]) / (.030 * d[-1])) ** 2) * np.gradient(d)[None]
        R0, R = R, (g @ R) / g.sum(1, keepdims=True) * e + R * (1 - e)                      # (behind the parted edge it runs smooth)
        rows = [R0, R + inward * lip * .35 + up * lip * .06 * e, R + inward * lip + up * lip * .35 * e]
        for t in np.linspace(.12, 1, 9):
            rows.append(rows[2] + (C - rows[2]) * t + up * h * e * np.sin(np.pi * min(1, t * .96 + .02)) ** .55)
        P = np.stack(rows)
        v = np.concatenate([[0, .1, .15], np.linspace(.2, 1, 9)])[:, None]
        fade = np.concatenate([[1, 1, .8], np.linspace(.6, .02, 9)])[:, None] * sgn
        deep = np.concatenate([[1, 1, 1], 1 - smooth(.35, 1, np.linspace(.12, 1, 9))])[:, None]
        w = {'head': 1.0} if sgn > 0 else {'jawfit': deep, 'head': 1 - deep}
        aim = (rimU.mean(0) + rimL.mean(0)) / 2 * .35 + C * .65
        I.grid(P[:3], 'lip', np.array([[0], [.35], [.9]]), {a: (b if np.isscalar(b) else b[:3]) for a, b in w.items()}, fade[:3], toward=aim - up * (face or h * 4))
        I.grid(P[2:], 'flesh', v[2:], {a: (b if np.isscalar(b) else b[2:]) for a, b in w.items()}, fade[2:], toward=aim - up * (face or 0))


def edge(B, q, ln):
    """The parted edge's places in order, corner to corner, and how far along each is."""
    p = np.unique(np.round(q[B.first_cut:], 6), axis=0)
    u = ln.near(p)[0]
    p, u = p[np.argsort(u)], np.sort(u)
    keep = np.append(True, np.diff(u) > 1e-5)
    return p[keep], u[keep]


def grin_teeth(B, part, I, un, to, split, q, deep=.013):
    """A block of teeth sculpted clenched: parted between upper and lower, the cut closed over, a gum behind each."""
    n0 = len(B.p)
    k0 = I.k
    s = q[:, 2] - split(q[:, 0])
    B.cut(part, s, lambda p: np.ones(len(p), bool))
    part = np.append(part, np.ones(len(B.p) - n0, bool))
    q = un(B.p)
    jx, hx = B.names.index('jaw'), B.names.index('head')
    low = part & (np.where(B.side != 0, B.side, np.sign(q[:, 2] - split(q[:, 0]))) < 0)
    B.w[part] = 0
    B.w[part & ~low, hx], B.w[low, jx] = 1, 1
    c = np.unique(np.round(q[n0:], 6), axis=0)                                             # the cut's outline: a front and a back
    xs = np.linspace(c[:, 0].min() + .002, c[:, 0].max() - .002, 40)
    fr, bk = np.zeros(40), np.zeros(40)
    for i, x in enumerate(xs):
        y = c[np.argsort(np.abs(c[:, 0] - x))[:8], 1]
        fr[i], bk[i] = y.min() + .0004, y.max() - .0004
    other = np.interp(-xs, xs, fr)                                                          # (a side whose front the cut missed takes the other's)
    fr = np.where(fr > other + .010, other, fr)
    fr = np.convolve(np.pad(fr, 2, 'edge'), [.1, .2, .4, .2, .1], 'valid')
    bk = np.minimum(bk, fr + deep)
    back = part & (q[:, 1] > np.interp(q[:, 0], xs, fr) + deep * 1.6)                       # only a row of teeth is kept: what filled his mouth behind them goes
    B.drop(back[B.F].any(1))
    z = split(xs)
    e = np.sin(np.pi * np.linspace(.03, .97, 40)) ** .5
    for sg, w in ((1, {'head': 1.0}), (-1, {'jawfit': 1.0})):
        P = np.stack([np.stack([xs, y, z + sg * .0002], 1) for y in (fr, .5 * (fr + bk), bk)])
        I.grid(P, 'tooth', np.array([[.05], [.2], [.4]]), w, toward=P.mean((0, 1)) - A(0, 0, sg))
        P = np.stack([np.stack([xs, bk + d, z + sg * h * e], 1) for d, h in ((0, .0002), (.001, deep * .9), (.003, deep * 1.8))])
        I.grid(P, 'tooth', np.array([[.4], [.6], [.9]]), w, toward=P.mean((0, 1)) + A(0, 1, 0))
    I.grin.append((k0, I.k))
    B.grin = part


if __name__ == '__main__':
    import visage
    build(sys.argv[1], sys.argv[2], visage)
