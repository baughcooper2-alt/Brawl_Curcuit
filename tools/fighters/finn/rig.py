"""Finn's skeleton and skin weights. One soft body: every place follows its slice of the back, and gives way to a leg, the tail, the fin,
the belly (it swells) or a cheek (it fills) where one of those is near."""
import numpy as np

import sculpt
from anatomy import *
from sdf import smooth
from skel import armature, bind  # noqa: F401

BONES = bones()
NAMES = [b[0] for b in BONES]
SHARP = {}
BACK = [('head', -0.300), ('neck', -0.215), ('chest', -0.115), ('spine', 0.045), ('hips', 0.195)]


def along(p, P):
    """How far along the path P each place is (0 .. its number of legs), and how far off it."""
    P = np.asarray(P, float)
    best, at = np.full(len(p), 9.0), np.zeros(len(p))
    for i in range(len(P) - 1):
        ab = P[i + 1] - P[i]
        t = np.clip((p - P[i]) @ ab / (ab @ ab), 0, 1)
        d = np.linalg.norm(p - P[i] - t[:, None] * ab, axis=1)
        at = np.where(d < best, i + t, at)
        best = np.minimum(d, best)
    return at, best


def chain(W, ids, u, w):
    """Shares w of each place along bones ids, u: 0 the first one's middle, 1 the second's..."""
    u = np.clip(u, 0, len(ids) - 1)
    i = np.minimum(u.astype(int), len(ids) - 1)
    k = smooth(0, 1, u - i)
    r = np.arange(len(u))
    np.add.at(W, (r, np.asarray(ids)[i]), w * (1 - k))
    np.add.at(W, (r, np.asarray(ids)[np.minimum(i + 1, len(ids) - 1)]), w * k)


def weights(p, rule):
    p = np.asarray(p, float)
    W = np.zeros((len(p), len(NAMES)))
    ix = NAMES.index
    if rule in NAMES:
        W[:, ix(rule)] = 1
        return W
    y, z = p[:, 1], p[:, 2]
    out = sculpt.trunk(p).astype(float)
    # the tail and its flukes
    tail = smooth(0.325, 0.440, y) * smooth(0.26, 0.34, z)
    q = p * np.where(p[:, :1] < 0, MIRROR, 1.0)
    fp, _ = sculpt.fluke_path()
    fl = smooth(0.735, 0.800, z + 0.35 * q[:, 0]) * (y > 0.40)
    ti = [ix(f'tail.{i:02d}') for i in range(5)]
    a, _ = along(p, TAIL + [TAIL[4] + A(0, 0.01, 0.1)])
    chain(W, ti, a - 0.35, tail * (1 - fl))
    for s, sg in (('.l', 1), ('.r', -1)):
        k = smooth(-0.012, 0.012, sg * p[:, 0])
        W[:, ix('fluke' + s)] += tail * fl * k
    rest = 1 - tail
    # the fin
    f = smooth(0.006, 0.060, out) * (np.abs(p[:, 0]) < 0.075) * smooth(0.60, 0.66, z) * (y < 0.30) * (y > -0.2) * (tail < 0.5)
    chain(W, [ix('fin.0'), ix('fin.1')], (z - 0.735) / 0.075, rest * f)
    rest = rest * (1 - f)
    # the legs
    for s, m in (('.l', A(1, 1, 1)), ('.r', MIRROR)):
        r = p * m
        for names, axis, sg in ((('upperarm', 'lowerarm', 'hand', 'fingers'), sculpt.FRONT_AXIS, -1), (('upperleg', 'lowerleg', 'foot', 'toes'), sculpt.HIND_AXIS, 1)):
            on = smooth(-0.012, 0.058, out) * (r[:, 0] > 0.02) * (np.sign(y - 0.0) == sg) * (z < 0.42) * (1 - tail)
            knee, ank = axis[1][2], axis[2][2]
            top = smooth(knee - 0.040, knee + 0.045, z)
            low = smooth(ank + 0.024, ank - 0.020, z)
            d = np.radians(SPLAY)
            toe = smooth(0.012, 0.050, (r - axis[3]) @ A(np.sin(d), -np.cos(d), 0)) * low
            for n, w in zip(names, (top, (1 - top) * (1 - low), low - toe, toe)):
                W[:, ix(n + s)] += rest * on * w
            rest = rest * (1 - on)
    # his belly swells, his cheeks fill
    e = np.linalg.norm((p - BELLY) / A(0.42, 0.44, 0.44), axis=1)
    k = 0.86 * smooth(1.10, 0.42, e)
    W[:, ix('belly')] += rest * k
    rest = rest * (1 - k)
    for s, m in (('.l', A(1, 1, 1)), ('.r', MIRROR)):
        e = np.linalg.norm((p * m - (CHEEK + A(0.05, 0, 0.01))) / A(0.150, 0.150, 0.125), axis=1)
        k = 0.62 * smooth(1.0, 0.25, e)
        W[:, ix('cheek' + s)] += rest * k
        rest = rest * (1 - k)
    # the back, slice by slice
    ys = np.array([b for _, b in BACK])
    u = np.interp(y, ys, np.arange(len(ys)))
    chain(W, [ix(n) for n, _ in BACK], u, rest)
    W[W < 0.02 * W.max(1, keepdims=True)] = 0
    W[W < np.sort(W, 1)[:, -4][:, None]] = 0
    return W / W.sum(1, keepdims=True)


def hidden(name, p):
    return None
