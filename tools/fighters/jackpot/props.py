"""Jackpot's things that leave his hands, as small GLBs in models/props:  python3 props.py  (kit/propkit.py; the shapes are gadgets.py's).
Cards stand up, 1 tall, the same on both faces; a die is 1 across with 1..6 on it; lid, chip and coin are 1 across, flat (their axis up)."""
import os
import sys

import numpy as np

sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), '../kit'))
import gadgets  # noqa: E402
import sculpt  # noqa: E402
from propkit import O, flat, tube, write  # noqa: E402

CREAM, GOLD, BLACK, RED, PLUM, STEEL, DARK, IVORY = 'fff4d8', 'f0b434', '1d1722', 'd0203c', '5a2478', 'aeb6bf', '3a3f46', 'fffaf0'


def slab(P, t, z=0.0):
    """An outline (x, y), t thick either way about z, any shape the middle can see all of."""
    P = np.asarray(P, float)
    if np.sum(P[:, 0] * np.roll(P[:, 1], -1) - np.roll(P[:, 0], -1) * P[:, 1]) < 0:
        P = P[::-1]
    c, n, T = P.mean(0), len(P), []
    v = lambda p, h: (p[0], p[1], z + h)
    for i in range(n):
        a, b = P[i], P[(i + 1) % n]
        T += [[v(c, t), v(a, t), v(b, t)], [v(c, -t), v(b, -t), v(a, -t)], [v(a, -t), v(b, -t), v(b, t)], [v(a, -t), v(b, t), v(a, t)]]
    return flat(T)


def join(*m):
    return np.concatenate([a for a, _ in m]), np.concatenate([b for _, b in m])


def ears(P, t, z=0.0):
    """The same for an outline that bends in (a suit): cut into triangles by its ears."""
    P = [np.asarray(p, float) for p in P]
    area = sum(P[i][0] * P[(i + 1) % len(P)][1] - P[(i + 1) % len(P)][0] * P[i][1] for i in range(len(P)))
    P = P[::-1] if area < 0 else P
    x = lambda a, b, c: (b[0] - a[0]) * (c[1] - a[1]) - (b[1] - a[1]) * (c[0] - a[0])
    ix, tri = list(range(len(P))), []
    while len(ix) > 3:
        for k in range(len(ix)):
            a, b, c = P[ix[k - 1]], P[ix[k]], P[ix[(k + 1) % len(ix)]]
            if x(a, b, c) <= 1e-12:
                continue
            if any(x(a, b, P[j]) > 0 and x(b, c, P[j]) > 0 and x(c, a, P[j]) > 0 for j in ix if j not in (ix[k - 1], ix[k], ix[(k + 1) % len(ix)])):
                continue
            tri.append((ix[k - 1], ix[k], ix[(k + 1) % len(ix)]))
            ix.pop(k)
            break
        else:
            break
    tri.append(tuple(ix[:3]))
    T = [[(*P[a], z + t), (*P[b], z + t), (*P[c], z + t)] for a, b, c in tri] + [[(*P[c], z - t), (*P[b], z - t), (*P[a], z - t)] for a, b, c in tri]
    return flat(T)


def card(kind):
    base = gadgets.outline(0.5, 0.36, 0.08, 4)[:, ::-1]                          # (half height, half width) -> x, y
    parts = [('rim', GOLD, slab(base, 0.016), O), ('face', PLUM if kind == 'joker' else CREAM, slab(gadgets.outline(0.465, 0.325, 0.06, 4)[:, ::-1], 0.021), O)]
    if kind == 'joker':                                                           # a fool's cap: three horns and their bells
        cap = [(-0.16, -0.16), (0.16, -0.16), (0.17, -0.02), (0.27, 0.06), (0.20, 0.13), (0.10, 0.08), (0.05, 0.16), (0.0, 0.30), (-0.05, 0.16), (-0.10, 0.08), (-0.20, 0.13), (-0.27, 0.06), (-0.17, -0.02)]
        parts.append(('cap', GOLD, ears(cap, 0.026), O))
        ring = lambda x, y, r: [(x + r * np.cos(a), y + r * np.sin(a)) for a in np.linspace(0, 2 * np.pi, 11)[:-1]]
        parts.append(('bells', RED, join(*[slab(ring(x, y, 0.045), 0.030) for x, y in ((-0.27, 0.05), (0.27, 0.05), (0, 0.32))]), O))
        parts.append(('band', CREAM, slab([(-0.18, -0.24), (0.18, -0.24), (0.18, -0.16), (-0.18, -0.16)], 0.028), O))
        return parts
    ink = RED if kind in ('heart', 'diamond') else BLACK
    P = np.asarray(sculpt.pip(kind), float)[:, :2]
    P = P - (P.max(0) + P.min(0)) / 2
    P = P / np.ptp(P[:, 1])
    parts.append(('suit', ink, join(ears(P * 0.46, 0.026), *[ears(P * s * 0.13 + (-0.23 * s, 0.35 * s), 0.026) for s in (1, -1)]), O))
    return parts


for k in ('spade', 'heart', 'club', 'diamond', 'joker'):
    write('jackpot_' + k, card(k))

# --- a die: 1 on +x, 6 on -x, 2 on +y, 5 on -y, 3 on +z, 4 on -z -------------------------------------------------------------------------
G_, R_ = np.array([-0.5, -0.47, -0.40, 0.40, 0.47, 0.5]), 0.10                    # rounded: each point pushed out from a smaller cube


def round_(p):
    c = np.clip(p, -0.5 + R_, 0.5 - R_)
    d = p - c
    return c + d / max(1e-9, np.linalg.norm(d)) * R_


T = []
for ax in range(3):
    for sg in (1, -1):
        def at(a, b):
            q = np.zeros(3)
            q[ax], q[(ax + 1) % 3], q[(ax + 2) % 3] = 0.5 * sg, a, b
            return round_(q)
        for a0, a1 in zip(G_, G_[1:]):
            for b0, b1 in zip(G_, G_[1:]):
                q = [at(a0, b0), at(a1, b0), at(a1, b1), at(a0, b1)][::sg]
                T += [[q[0], q[1], q[2]], [q[0], q[2], q[3]]]
body = flat([t for t in T if np.linalg.norm(np.cross(np.subtract(t[1], t[0]), np.subtract(t[2], t[0]))) > 1e-9])
D = 0.26
SPOTS = {1: [(0, 0)], 2: [(-D, -D), (D, D)], 3: [(-D, -D), (0, 0), (D, D)], 4: [(a, b) for a in (-D, D) for b in (-D, D)], 5: [(a, b) for a in (-D, D) for b in (-D, D)] + [(0, 0)], 6: [(a, b) for a in (-D, D) for b in (-D, 0, D)]}
pips = {BLACK: [], RED: []}
for n, (ax, sg) in {1: (0, 1), 6: (0, -1), 2: (1, 1), 5: (1, -1), 3: (2, 1), 4: (2, -1)}.items():
    for a, b in SPOTS[n]:
        at = np.zeros(3)
        at[ax], at[(ax + 1) % 3], at[(ax + 2) % 3] = 0.0, a, b
        r = 0.15 if n == 1 else 0.092
        ends = [(0.40, r), (0.508, r)] if sg > 0 else [(-0.508, r), (-0.40, r)]
        pips[RED if n == 1 else BLACK].append(tube(ends, ax, at, 12))
write('jackpot_die', [('die', IVORY, body, O)] + [('pips' + c, c, join(*m), O) for c, m in pips.items()])

# --- the bin lid, as in his hand -------------------------------------------------------------------------------------------------------------
parts = []
for (paint, m), c in zip(gadgets.lid(), (STEEL, DARK)):
    v, f = m if isinstance(m, tuple) else m.out()
    parts.append((paint, c, flat([[v[q[0]], v[q[i]], v[q[i + 1]]] for q in f for i in range(1, len(q) - 1)]), O))
s = 1 / 0.36
write('jackpot_lid', [(n, c, (P * s, N), at) for n, c, (P, N), at in parts])

# --- a chip and a coin -----------------------------------------------------------------------------------------------------------------------
edge = []
for i in range(8):
    a = np.pi * (i + 0.25) / 4
    c, s = np.cos(a), np.sin(a)
    q = lambda r, w: np.array([c * r - s * w, 0, s * r + c * w])
    P4 = [q(0.36, -0.07), q(0.36, 0.07), q(0.505, 0.07), q(0.505, -0.07)]
    T = []
    for sg in (1, -1):
        y = np.array([0, 0.077 * sg, 0])
        T += [[P4[0] + y, P4[k] + y, P4[k + 1] + y][::sg] for k in (1, 2)]
    lo, hi = np.array([0, -0.077, 0]), np.array([0, 0.077, 0])
    T += [[P4[2] + lo, P4[3] + hi, P4[3] + lo][::-1], [P4[2] + lo, P4[2] + hi, P4[3] + hi][::-1]]
    edge.append(flat(T))
write('jackpot_chip', [('body', BLACK, tube([(-0.07, 0.47), (-0.055, 0.5), (0.055, 0.5), (0.07, 0.47)], 1, O, 24), O), ('marks', GOLD, join(*edge), O), ('mid', GOLD, tube([(-0.078, 0.22), (0.078, 0.22)], 1, O, 20), O)])
write('jackpot_coin', [('coin', 'ffc93c', tube([(-0.05, 0.46), (-0.03, 0.5), (0.03, 0.5), (0.05, 0.46)], 1, O, 18), O), ('mid', 'ffe48a', tube([(-0.062, 0.30), (0.062, 0.30)], 1, O, 14), O)])
