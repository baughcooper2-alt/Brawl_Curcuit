"""Shapes his costume is made of: faceted plates, cloth sheets, gold edgings, twisted rope, suckers. Each returns (vertices, faces)."""
import numpy as np

from anatomy import A, TAU, curve
from solid import Hard

unit = lambda v: np.asarray(v, float) / np.maximum(1e-12, np.linalg.norm(v, axis=-1, keepdims=True))


def join(*parts):
    v, f, n = [], [], 0
    for a, b in parts:
        v.append(np.asarray(a, float))
        f += [[i + n for i in q] for q in b]
        n += len(a)
    return np.concatenate(v), f


def mirror(part):
    v, f = part
    return np.asarray(v) * A(-1, 1, 1), [q[::-1] for q in f]


def turned(part, R=None, at=(0, 0, 0), k=1.0):
    v, f = part
    return np.asarray(v) * k @ (np.eye(3) if R is None else np.asarray(R)).T + np.asarray(at, float), f


def bevel(part, w=0.003, seg=2, angle=25):
    """Rounds every edge sharper than `angle` degrees off by w (two steps: a bright chipped edge for the paint)."""
    import bmesh
    bm = bmesh.new()
    vs = [bm.verts.new(p) for p in part[0]]
    for q in part[1]:
        if len(set(q)) > 2:
            try:
                bm.faces.new([vs[i] for i in dict.fromkeys(q)])
            except ValueError:
                pass
    bmesh.ops.remove_doubles(bm, verts=bm.verts[:], dist=1e-5)
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    e = [x for x in bm.edges if len(x.link_faces) == 2 and x.calc_face_angle(0) > np.radians(angle)]
    bmesh.ops.bevel(bm, geom=e, offset=w, segments=seg, profile=0.6, affect='EDGES', clamp_overlap=True)
    bmesh.ops.triangulate(bm, faces=[q for q in bm.faces if len(q.verts) > 4])
    bm.verts.index_update()
    out = np.array([v.co[:] for v in bm.verts]), [[v.index for v in q.verts] for q in bm.faces]
    bm.free()
    return out


def loft(rings, caps=(True, True), closed=False):
    """Skins equal-sized closed rings of points."""
    r = np.asarray(rings, float)
    n, m, _ = r.shape
    f = [[i * m + j, i * m + (j + 1) % m, ((i + 1) % n) * m + (j + 1) % m, ((i + 1) % n) * m + j] for i in range(n if closed else n - 1) for j in range(m)]
    if not closed:
        if caps[0]:
            f.append(list(range(m - 1, -1, -1)))
        if caps[1]:
            f.append([(n - 1) * m + j for j in range(m)])
    return r.reshape(-1, 3), f


def gon(c, rx, ry, n, m=None, sharp=1.0, rot=0.0, x=(1, 0, 0), y=(0, 1, 0), lift=None):
    """A ring of m points round c: an n-gon (sharp 1) melting into an ellipse (sharp 0). rot in degrees; lift(angle) along x cross y."""
    m = m or n
    a = TAU * np.arange(m) / m + np.radians(rot)
    b = np.mod(a - np.radians(rot), TAU / n) - np.pi / n
    k = (1 - sharp) + sharp * np.cos(np.pi / n) / np.cos(b)
    x, y = A(*x), A(*y)
    p = A(*c) + (k * np.cos(a))[:, None] * rx * x + (k * np.sin(a))[:, None] * ry * y
    return p if lift is None else p + np.array([lift(t) for t in a])[:, None] * np.cross(x, y)


def frames(p, side):
    """Along a path: tangent, across (nearest to side), and out."""
    t = unit(np.gradient(p, axis=0))
    s = np.broadcast_to(np.asarray(side, float), p.shape)
    s = unit(s - t * (s * t).sum(1, keepdims=True))
    return t, s, np.cross(t, s)


def edging(pts, out, inn, w, t=0.0035, lap=0.003, closed=False, back=1.0):
    """A gold band folded over a cloth's edge: pts the edge, out the cloth's outward normal, inn the way into the cloth."""
    p, o, i = np.asarray(pts, float), unit(np.asarray(out, float)), unit(np.asarray(inn, float))
    w = np.broadcast_to(np.asarray(w, float), (len(p),))[:, None]
    ring = [p - i * lap + o * t * 0.35, p + i * 0.0025 + o * t, p + i * (w - 0.0025) + o * t, p + i * w + o * t * 0.2,
            p + i * w * back - o * t * 0.2, p + i * (w * back - 0.002) - o * t, p + i * 0.0025 - o * t, p - i * lap - o * t * 0.35]
    v, f = loft(np.stack(ring, 1), closed=closed)
    return v, f


LAID = []                             # every rope as built (its line, the frame and turn its strands have there, its radius): for the paint


def rope(pts, r, step=0.0075, turn=0.050, closed=False, seg=9, taper=False):
    """A three-strand rope along pts: `turn` metres a twist."""
    p = np.asarray(pts, float)
    if closed:
        p = np.concatenate([p, p[:1]])
    ln = np.linalg.norm(np.diff(p, axis=0), axis=1).sum()
    n = max(4, int(ln / step))
    if closed:
        turn = ln / max(1, round(ln / turn / (1 / 3))) * 3        # (its strands meet again)
        q = np.concatenate([p[-4:-1], p, p[1:4]])
        c = curve(q, n * 4)
        k0, k1 = (np.linalg.norm(c - p[0], axis=1)[:n * 2].argmin(), n * 2 + np.linalg.norm(c - p[0], axis=1)[n * 2:].argmin())
        c = curve(c[k0:k1 + 1], n + 1)[:-1]
    else:
        c = curve(p, n)
    m = len(c)
    t = unit((np.roll(c, -1, 0) - np.roll(c, 1, 0)) if closed else np.gradient(c, axis=0))
    x = np.empty_like(c)
    a = np.cross(t[0], [0.31, 0.17, 0.93])
    x[0] = a / np.linalg.norm(a)
    for i in range(1, m):
        q = x[i - 1] - t[i] * (x[i - 1] @ t[i])
        x[i] = q / np.linalg.norm(q)
    if closed:                                                      # (and its frame comes round to itself)
        e = x[-1] - t[0] * (x[-1] @ t[0])
        off = np.arctan2(np.cross(x[0], e) @ t[0], x[0] @ e)
    else:
        off = 0
    y = np.cross(t, x)
    LAID.append((c, x, y, TAU * np.arange(m) / m * ln / turn - off * np.arange(m) / m, r))
    rings = []
    for i in range(m):
        s = i / m * ln
        a = TAU * np.arange(seg) / seg + TAU * s / turn / 1.0
        g = r * (0.70 + 0.36 * np.abs(np.cos(1.5 * (a - TAU * s / turn))))
        if taper:
            g = g * min(1, 0.55 + 6 * min(i, m - 1 - i) / m)
        a = a - off * i / m
        rings.append(c[i] + (g * np.cos(a))[:, None] * x[i] + (g * np.sin(a))[:, None] * y[i])
    if closed:                                                      # (join the ends with the least twist)
        d = [np.linalg.norm(np.roll(rings[0], -k, 0) - rings[-1], axis=1).sum() for k in range(seg)]
        k = int(np.argmin(d))
        v, f = loft(rings, caps=(False, False))
        f += [[(m - 1) * seg + j, (m - 1) * seg + (j + 1) % seg, (j + 1 + k) % seg, (j + k) % seg] for j in range(seg)]
        return v, f
    return loft(rings)


def sucker(c, n, r, seg=10, squash=None):
    """A cup: a fat rim round a dished middle, standing on a surface at c, facing n."""
    from sdf import frame
    h = Hard()
    R = frame(n, squash if squash is not None else (0.3, 0.2, 0.9))
    h.tube([(r * 0.88, -0.25 * r), (r, 0.10 * r), (r * 0.90, 0.36 * r), (r * 0.60, 0.40 * r), (r * 0.48, 0.24 * r), (0, 0.22 * r)], c, R @ np.diag([1.0, 0.92, 1.0]), seg)
    return h.out()


def sheet(grid, t=0.004, both=0.5):
    h = Hard()
    h.sheet(grid, t, both)
    return h.out()


def blade(spine, width, side, thick=0.004, teeth=0, bite=0.3, bow=0.15, slant=0.0):
    """A feather or a torn strip: a flat, pointed sheet along a spine. width(u, s) its half-width on side s (-1, 1)."""
    p = np.asarray(spine, float)
    n = len(p)
    t, s, o = frames(p, side)
    rows = []
    for i in range(n):
        u = i / (n - 1)
        row = []
        for q in (-1.0, -0.5, 0.0, 0.5, 1.0):
            w = width(u, np.sign(q)) * abs(q)
            row.append(p[i] + s[i] * w * np.sign(q) - t[i] * slant * w * abs(q) + o[i] * bow * w * abs(q))
        rows.append(row)
    return sheet(np.array(rows), thick)
