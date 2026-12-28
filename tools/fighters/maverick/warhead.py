"""The warhead he drops in his Final Smash, as a mesh of plain parts: [(name, points, faces, colour)], nose down -z, about 1 long and .5 across.
His own bombs grown up: the same red and the same skull, with the hazard stripes of his crate round the shoulder and a ring of fins. No real weapon is copied."""
import math
import numpy as np

RED, DEEP, CREAM, BLACK, YELLOW, BRASS, STEEL = (.70, .035, .040), (.40, .018, .025), (.90, .86, .78), (.035, .032, .040), (.92, .56, .03), (.62, .36, .08), (.20, .20, .23)
N = 40
# (how far from the axis, height): nose at the bottom
BODY = [(.000, -.500), (.050, -.496), (.100, -.480), (.150, -.448), (.196, -.400), (.226, -.340), (.244, -.270), (.250, -.190), (.250, -.090), (.246, .010), (.232, .100), (.204, .190), (.166, .270), (.130, .330), (.112, .380)]


def ring(profile, a0=0., a1=2 * math.pi, n=N, out=0.):
    shut = a1 - a0 > 6.28
    A = np.linspace(a0, a1, n + 1)[:n + (0 if shut else 1)]
    P = [((r + out) * math.cos(a), (r + out) * math.sin(a), z) for r, z in profile for a in A]
    k = len(A)
    return np.array(P), [(i * k + j, i * k + (j + 1) % k, (i + 1) * k + (j + 1) % k, (i + 1) * k + j) for i in range(len(profile) - 1) for j in range(k if shut else k - 1)]


def width(z):
    return float(np.interp(z, [q[1] for q in BODY], [q[0] for q in BODY]))


def blob(at, size, n=14):
    """a flattened ball laid on the body, facing outward along x"""
    P, F = [], []
    for i in range(n + 1):
        for j in range(2 * n):
            t, a = math.pi * i / n, math.pi * j / n
            P.append((at[0] + size[0] * math.cos(t), at[1] + size[1] * math.sin(t) * math.cos(a), at[2] + size[2] * math.sin(t) * math.sin(a)))
    F = [(i * 2 * n + j, i * 2 * n + (j + 1) % (2 * n), (i + 1) * 2 * n + (j + 1) % (2 * n), (i + 1) * 2 * n + j) for i in range(n) for j in range(2 * n)]
    return np.array(P), F


def turned(P, a):
    c, s = math.cos(a), math.sin(a)
    return np.asarray(P) @ np.array([[c, s, 0], [-s, c, 0], [0, 0, 1]])


def parts():
    out = [('body', *ring(BODY), RED), ('nose', *ring([(0, -.530), (.045, -.526), (.080, -.508), (.100, -.482), (.104, -.470)]), BRASS), ('collar', *ring([(.110, .372), (.128, .376), (.128, .408), (.100, .420), (0, .424)]), STEEL)]
    for z in (.030, -.250):
        out.append((f'band{z}', *ring([(width(z + d) + .004, z + d) for d in (-.012, .012)]), DEEP))
    stripes = 14                                                                          # the crate's stripes, leaning, round the shoulder
    lo, hi = .050, .170
    out.append(('hazard', *ring([(width(z) + .006, z) for z in np.linspace(lo, hi, 5)]), YELLOW))
    for i in range(stripes):
        a = 2 * math.pi * i / stripes
        P, F = [], []
        for z in np.linspace(lo, hi, 5):
            for b in np.linspace(0, math.pi / stripes, 4):
                w, t = width(z) + .009, a + b + (z - lo) * 2.6
                P.append((w * math.cos(t), w * math.sin(t), z))
        out.append((f'stripe{i}', np.array(P), [(4 * j + k, 4 * j + k + 1, 4 * j + k + 5, 4 * j + k + 4) for j in range(4) for k in range(3)], BLACK))
    for i in range(4):                                                                    # fins, and the ring they carry
        a = math.pi / 4 + i * math.pi / 2
        pts = [(.090, .250), (.250, .330), (.250, .500), (.090, .440)]
        P = [(r, t, z) for t in (-.010, .010) for r, z in pts]
        out.append((f'fin{i}', turned(P, a), [(3, 2, 1, 0), (4, 5, 6, 7), (0, 1, 5, 4), (1, 2, 6, 5), (2, 3, 7, 6), (3, 0, 4, 7)], STEEL))
    out.append(('hoop', *ring([(.244, .330), (.258, .330), (.258, .500), (.244, .500), (.244, .330)]), RED))
    for s, a in enumerate((0, math.pi)):                                                  # his skull, on both sides
        for n, at, size, c in (('skull', (.236, 0, -.085), (.026, .092, .080), CREAM), ('jaw', (.236, 0, -.168), (.022, .050, .034), CREAM), ('eyeL', (.254, .036, -.090), (.014, .024, .027), BLACK), ('eyeR', (.254, -.036, -.090), (.014, .024, .027), BLACK), ('nose_', (.258, 0, -.132), (.008, .009, .014), BLACK), ('tooth1', (.254, .015, -.178), (.006, .003, .018), BLACK), ('tooth2', (.254, -.015, -.178), (.006, .003, .018), BLACK)):
            P, F = blob(at, size)
            out.append((n + str(s), turned(P, a), F, c))
    return out
