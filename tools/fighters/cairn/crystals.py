"""Cairn's crystals: each a solid cut by flat planes, so the sculpt can build it and the paint can tell which face a place is on and how
near its edge. Every cluster rides one bone (anatomy.py: GROWTHS), which grows and shrinks it about its root."""
import functools

import numpy as np

from anatomy import A, unit
from sdf import frame

# cluster, tip, where it comes out, how far it goes on inside, its half width (metres), seed
LIST = [
    ('crystal_main', (.236, .262, 1.090), (.150, .172, .860), 0.075, .0690, 1),
    ('crystal_back', (.197, .366, .884), (.126, .268, .765), 0.065, .0480, 2),
    ('crystal_back', (.050, .196, .960), (.080, .214, .845), 0.060, .0350, 3),
    ('crystal_side', (.297, .280, .922), (.205, .214, .805), 0.060, .0350, 4),
    ('crystal_side', (.236, .214, .940), (.190, .160, .840), 0.058, .0320, 5),
    ('crystal_top', (.090, .080, 1.046), (.085, .068, .915), 0.033, .0320, 6),
    ('crystal_top', (.206, .100, .962), (.176, .082, .870), 0.032, .0270, 7),
    ('crystal_top', (.152, .044, .996), (.136, .040, .915), 0.028, .0200, 8),
    ('crystal_low', (.252, .352, .742), (.166, .280, .700), 0.060, .0275, 9),
    ('crystal_low', (.236, .322, .806), (.180, .262, .760), 0.065, .0180, 10),
    ('crystal_low', (.208, .322, .672), (.176, .284, .664), 0.055, .0130, 11),
    ('crystal_side', (.300, .150, .872), (.262, .118, .828), 0.038, .0165, 12),
    ('crystal_side', (.276, .236, .776), (.240, .206, .768), 0.055, .0120, 13),
    # pale little ones down in the split
    ('crystal_back', (.128, .322, .742), (.120, .285, .725), 0.055, .0190, 14),
    ('crystal_back', (.080, .325, .775), (.080, .285, .755), 0.055, .0200, 15),
    ('crystal_back', (.050, .335, .722), (.052, .298, .715), 0.050, .0150, 16),
    ('crystal_top', (.262, .092, .876), (.236, .086, .848), 0.033, .0170, 17),
    # on his brow
    ('crystal_brow', (.0890, -.4110, .9300), (.0790, -.4140, .8860), .046, .0185, 21),
    ('crystal_brow', (.0480, -.4560, .9080), (.0505, -.4490, .8840), .036, .0115, 22),
    ('crystal_brow', (.1260, -.3640, .8960), (.1080, -.3800, .8790), .034, .0110, 23),
    # splinters in the front fissures (few and small)
    ('crystal_front_a', (0.0698, -0.3398, 0.5066), (.0600, -.3090, .4940), .020, 0.0090, 31),
    ('crystal_front_a', (0.0882, -0.3332, 0.5222), (.0770, -.3080, .5110), .020, 0.0065, 32),
    ('crystal_front_b', (-0.1062, -0.2918, 0.3840), (-.0985, -.2610, .3700), .020, 0.0082, 33),
    ('crystal_front_b', (-0.0794, -0.2860, 0.3764), (-.0850, -.2650, .3680), .020, 0.0056, 34),
    ('crystal_front_c', (-0.1534, -0.3210, 0.6080), (-.1450, -.2930, .5940), .020, 0.0077, 35),
    ('crystal_front_c', (-0.1352, -0.3240, 0.6176), (-.1310, -.3030, .6050), .020, 0.0052, 36),
]


FRONT = ('crystal_front_a', 'crystal_front_b', 'crystal_front_c')                       # one bone to each fissure
GROWN = ('crystal_main', 'crystal_back', 'crystal_side', 'crystal_top', 'crystal_low')


class Crystal:
    def __init__(self, group, tip, out, into, r, seed):
        self.group, self.r, self.seed = group, r, seed
        tip, out = A(*tip), A(*out)
        self.z = unit(tip - out)
        if group in GROWN:                                                              # rooted just under the floor of the break, whatever way it leans
            import shell
            t = np.linspace(.02, .16, 60)
            h = shell.chart(out - t[:, None] * self.z)[2]
            into = float(np.interp(.064, -h, t)) if h.min() < -.064 else .10
        self.base = out - self.z * into
        self.len = np.linalg.norm(tip - self.base)
        self.shown = into / self.len                                                    # (how much of it is inside, as a share)
        rng = np.random.default_rng(seed)
        R = frame(self.z, (np.cos(seed * 2.1), np.sin(seed * 2.1), 0.2))
        N, D = [], []
        a = np.arange(6) * np.pi / 3 + rng.uniform(-.16, .16, 6)
        w = rng.uniform(.80, 1.0, 6)
        top = self.len / r
        for i in range(6):
            s = A(np.cos(a[i]), np.sin(a[i]), 0)
            n = unit(s + A(0, 0, -.050))                                                 # (a little wider towards the tip)
            N.append(n)
            D.append(n @ A(0, 0, top * .80) + w[i] * .92)
            k = rng.uniform(.85, 1.65) * (1.5 if i % 2 else 1.0)                         # the tip: long faces and short ones
            n = unit(s * k + A(0, 0, .80))
            N.append(n)
            D.append(n @ A(0, 0, top) + (0 if i % 2 else rng.uniform(0, .10)))
        N.append(A(0, 0, -1)); D.append(0.0)
        self.R, self.N, self.D = R, np.array(N), np.array(D)

    def local(self, p):
        return (np.asarray(p, float) - self.base) @ self.R / self.r

    def face(self, p):
        """Which face, how far outside the solid (metres), how far from that face's nearest edge (metres), how far along (0 root, 1 tip)."""
        q = self.local(p)
        d = q @ self.N.T - self.D
        o = np.argsort(d, 1)
        k = np.arange(len(q))
        i, j = o[:, -1], o[:, -2]
        turn = np.sqrt(np.maximum(.02, 1 - (self.N[i] * self.N[j]).sum(1) ** 2))
        return i, d[k, i] * self.r, (d[k, i] - d[k, j]) / turn * self.r, q[:, 2] * self.r / self.len

    def mesh(self):
        v, f = solid(self.N, self.D)
        return v * self.r @ self.R.T + self.base, f


def solid(N, D, size=60.0):
    """The solid inside all the cuts N.x <= D."""
    import bmesh
    bm = bmesh.new()
    bmesh.ops.create_cube(bm, size=size)
    for n, d in zip(N, D):
        bmesh.ops.bisect_plane(bm, geom=bm.verts[:] + bm.edges[:] + bm.faces[:], plane_co=tuple(n * d), plane_no=tuple(n), clear_outer=True, dist=1e-5)
        e = [x for x in bm.edges if x.is_boundary]
        if e:
            bmesh.ops.contextual_create(bm, geom=e)
    bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=1e-3)
    bmesh.ops.dissolve_degenerate(bm, edges=bm.edges, dist=1e-4)
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    bm.verts.index_update()
    v, f = np.array([x.co[:] for x in bm.verts]), [[x.index for x in q.verts] for q in bm.faces]
    bm.free()
    return v, f


@functools.lru_cache(None)
def all_():
    return [Crystal(*c) for c in LIST]


def of(group):
    return [c for c in all_() if c.group == group]


def root(group):
    """What a cluster grows out from: where its biggest crystal starts, deep enough that growing pushes them all outwards."""
    c = max(of(group), key=lambda c: c.r)
    if group not in GROWN:
        return c.base
    return c.base + c.z * c.len * c.shown * 0.5


def way(group):
    return max(of(group), key=lambda c: c.r).z
