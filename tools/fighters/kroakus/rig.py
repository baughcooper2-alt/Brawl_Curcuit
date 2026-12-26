"""Kroakus's skeleton and skin weights: each vertex follows the nearest bones of the few its part may use; cloth follows its strip."""
import numpy as np

import sculpt
from anatomy import *
from sdf import cone, smooth
from skel import armature, bind  # noqa: F401

BONES = bones()
NAMES = [b[0] for b in BONES]
SEG = {n: (h, t) for n, _, h, t in BONES}
SHARP = {'blade': 24, 'knife_gold': 40, 'kunai': 24}          # painters whose parts keep hard edges (degrees)


def _shapes():
    s = {'hips': (A(-0.02, 0, 0.440), A(0.02, 0, 0.500), 0.100), 'spine': (A(0, 0, 0.535), A(0, 0.002, 0.590), 0.105), 'chest': (A(0, 0.004, 0.630), A(0, 0.006, 0.715), 0.110),
         'neck': (A(0, 0.010, 0.750), A(0, 0.004, 0.785), 0.090), 'head': (A(0, -0.02, 0.850), A(0, 0, 0.930), 0.110)}
    for sd, m in (('.l', A(1, 1, 1)), ('.r', MIRROR)):
        for n, r in (('shoulder', 0.050), ('upperarm', 0.055), ('lowerarm', 0.036), ('upperleg', 0.085), ('lowerleg', 0.045), ('foot', 0.034), ('toes', 0.030)):
            s[n + sd] = (*SEG[n + sd], r)
        s['hand' + sd] = ((WRIST + ARM * 0.010) * m, (WRIST + ARM * 0.040) * m, 0.026)
        for f in DIGITS:
            for k in '12':
                s[f + k + sd] = (*SEG[f + k + sd], 0.014)
    return s


DIGITS = list(FINGERS) + ['thumb']
SHAPES = _shapes()
both = lambda *n: [x + s for x in n for s in ('.l', '.r')]
RULES = {'skin': ['neck', 'head'] + both('upperarm', 'lowerarm', 'hand', 'lowerleg', 'foot', 'toes'), 'tunic': ['hips', 'spine', 'chest'] + both('shoulder', 'upperarm'),
         'pants': ['hips'] + both('upperleg', 'lowerleg'), 'wraps': both('lowerleg', 'foot'), 'cuffs': both('upperarm', 'lowerarm'), 'bracers': both('lowerarm')}


def strip(p, name):
    """Along a strip's bones; blended so it bends as one ribbon."""
    par, pts = STRIPS[name]
    P = np.array(pts, float)
    W = np.zeros((len(p), len(NAMES)))
    n = len(P) - 1
    best, at = np.full(len(p), 9.0), np.zeros(len(p))
    for i in range(n):
        ab = P[i + 1] - P[i]
        t = np.clip((p - P[i]) @ ab / (ab @ ab), 0, 1)
        d = np.linalg.norm(p - P[i] - t[:, None] * ab, axis=1)
        at = np.where(d < best, i + t, at)
        best = np.minimum(d, best)
    u = np.clip(at - 0.5, 0, n - 1)
    i = np.minimum(u.astype(int), n - 1)
    k = smooth(0, 1, u - i)
    ids = np.array([NAMES.index(f'cloth_{name}.{j:02d}') for j in range(n)])
    np.add.at(W, (np.arange(len(p)), ids[i]), 1 - k)
    np.add.at(W, (np.arange(len(p)), ids[np.minimum(i + 1, n - 1)]), k)
    root = smooth(0.22, 0.0, at)
    W *= (1 - root)[:, None]
    W[:, NAMES.index(par)] += root
    return W


def skirt(p):
    deg = np.degrees(np.arctan2(p[:, 0] / 0.17, -p[:, 1] / 0.13)) % 360
    t = np.clip((BELT_Z - p[:, 2]) / (BELT_Z - hem(deg)), 0, 1)
    names = list(SKIRT)
    W = np.zeros((len(p), len(NAMES)))
    a = np.array([SKIRT[n] for n in names], float)
    for i, n in enumerate(names):
        j = (i + 1) % len(a)
        gap = (a[j] - a[i]) % 360
        u = ((deg - a[i]) % 360) / gap
        s = u < 1
        k = smooth(0.15, 0.85, u)
        if {n, names[j]} in ({'side_l', 'back_l'}, {'side_r', 'back_r'}):          # (the slits: the panels part here)
            k = np.where((deg < 88) | (deg > 272), 0.0 if n == 'side_l' else 1.0, k)
        for m, w in ((n, 1 - k), (names[j], k)):
            lo, hi = NAMES.index(f'cloth_skirt_{m}.00'), NAMES.index(f'cloth_skirt_{m}.01')
            q = smooth(0.30, 0.75, t)
            W[s, lo] += (w * (1 - q))[s]
            W[s, hi] += (w * q)[s]
    root = smooth(0.30, 0.02, t)
    W *= (1 - root)[:, None]
    W[:, NAMES.index('hips')] += root
    return W


def weights(p, rule):
    p = np.asarray(p, float)
    if rule in NAMES:
        W = np.zeros((len(p), len(NAMES)))
        W[:, NAMES.index(rule)] = 1
        return W
    if rule == 'skirt':
        W = skirt(p)
    elif rule.startswith('strip:'):
        W = strip(p, rule[6:])
    elif rule == 'scarf':
        W = np.zeros((len(p), len(NAMES)))
        k = smooth(0.725, 0.835, p[:, 2])
        W[:, NAMES.index('chest')] = 1 - k
        W[:, NAMES.index('neck')] = k
    else:
        names = list(RULES[rule])
        d = np.full((len(p), len(NAMES)), 9.0)
        for n in names:
            a, b, r = SHAPES[n]
            i = NAMES.index(n)
            d[:, i] = cone(a, b, r, r)(p.astype(np.float32))
            if n[-2:] in ('.l', '.r'):
                d[:, i] += 4 * np.maximum(0, (-1 if n[-1] == 'l' else 1) * p[:, 0] - 0.004)
        if rule == 'skin':
            d[p[:, 2] > 0.80, NAMES.index('head')] -= 0.05
            for s in ('.l', '.r'):                           # each finger bends by its own joints only
                near = np.nonzero(d[:, NAMES.index('hand' + s)] < 0.13)[0]
                q = p[near].astype(np.float32)
                dd = np.stack([[cone(*SHAPES[f + k + s], SHAPES[f + k + s][2])(q) for k in '12'] for f in DIGITS])
                best = dd.min(1).argmin(0)
                for fi, f in enumerate(DIGITS):
                    for ki, k in enumerate('12'):
                        sel = best == fi
                        d[near[sel], NAMES.index(f + k + s)] = dd[fi, ki][sel]
        soft = np.array([0.0055 if n[:-3] in DIGITS else 0.022 if n in ('hips', 'spine', 'chest') else 0.013 for n in NAMES])
        W = np.exp(-np.minimum(60, (d - d.min(1, keepdims=True)) / soft))
    W[W < 0.02 * W.max(1, keepdims=True)] = 0
    W[W < np.sort(W, 1)[:, -4][:, None]] = 0
    return W / W.sum(1, keepdims=True)


def hidden(name, p):
    if name != 'body':
        return None
    q = p.astype(np.float32)
    t = (np.abs(p) - SHOULDER * A(1, 0, 1)) @ ARM * (np.abs(p[:, 0]) > 0.1)
    band = (sculpt.skull(q) < 0.004) & (np.abs(p[:, 2] - sculpt.band_z(p)) < 0.018)
    return (p[:, 2] < 0.755) & (p[:, 0] ** 2 < 0.012) & (p[:, 2] > 0.6) | band
