"""Kurenai's skeleton and skin weights: each vertex follows the nearest bones of the few its part may use; hard things ride one bone."""
import numpy as np

import sculpt
from anatomy import *
from sdf import cone, smooth
from skel import armature, bind  # noqa: F401

BONES = bones()
NAMES = [b[0] for b in BONES]
SEG = {n: (h, t) for n, _, h, t in BONES}
SHARP = {'gold': 38, 'leather': 42, 'steel': 20, 'dark': 40, 'sheath': 50}      # painters whose parts keep hard edges (degrees)
DIGITS = list(FINGERS) + ['thumb']


def _shapes():
    s = {'hips': (A(-0.02, 0.004, 0.510), A(0.02, 0.004, 0.550), 0.080), 'spine': (A(0, 0.004, 0.585), A(0, 0.004, 0.626), 0.080), 'chest': (A(0, 0.008, 0.660), A(0, 0.010, 0.720), 0.090)}
    for sd, m in (('.l', A(1, 1, 1)), ('.r', MIRROR)):
        for n, r in (('shoulder', 0.048), ('upperarm', 0.046), ('lowerarm', 0.040), ('upperleg', 0.066), ('lowerleg', 0.056)):
            s[n + sd] = (*SEG[n + sd], r)
        s['hand' + sd] = ((WRIST + ARM * 0.006) * m, (WRIST + ARM * 0.044) * m, 0.030)
        for f in DIGITS:
            for k in '12':
                s[f + k + sd] = (*SEG[f + k + sd], 0.0145)
    return s


SHAPES = _shapes()
both = lambda *n: [x + s for x in n for s in ('.l', '.r')]
RULES = {'hands': both('lowerarm', 'hand') + [f + k + s for f in DIGITS for k in '12' for s in ('.l', '.r')], 'torso': ['hips', 'spine', 'chest'],
         'under': ['hips', 'spine', 'chest'] + both('shoulder', 'upperarm', 'lowerarm'), 'pants': ['hips'] + both('upperleg', 'lowerleg')}
SOFT = {'hips': 0.022, 'spine': 0.022, 'chest': 0.022, 'upperleg': 0.020, 'lowerleg': 0.020}


def along(p, pts):
    """How far along a line of points each p is (in points)."""
    P = np.asarray(pts, float)
    best, at = np.full(len(p), 9.0), np.zeros(len(p))
    for i in range(len(P) - 1):
        ab = P[i + 1] - P[i]
        t = np.clip((p - P[i]) @ ab / (ab @ ab), 0, 1)
        d = np.linalg.norm(p - P[i] - t[:, None] * ab, axis=1)
        at = np.where(d < best, i + t, at)
        best = np.minimum(d, best)
    return at


def down(p, name, pts, root=None):
    """Weights down a chain: each stretch shared by its own joint and the next."""
    W = np.zeros((len(p), len(NAMES)))
    last = len(pts) - 2                                      # (the last joint only marks the tip)
    at = along(p, pts)
    u = np.clip(at - 0.5, 0, last)
    i = np.minimum(u.astype(int), last - 1)
    k = smooth(0, 1, u - i)
    ids = np.array([NAMES.index(f'{name}.{j:02d}') for j in range(last + 1)])
    r = np.arange(len(p))
    W[r, ids[i]] = 1 - k
    W[r, ids[i + 1]] += k
    if root:
        f = smooth(0.16, 0.0, at)
        W *= (1 - f)[:, None]
        W[:, NAMES.index(root)] += f
    return W


def skirt(p):
    deg = np.degrees(np.arctan2(p[:, 0] / 0.20, -(p[:, 1] - 0.006) / 0.18)) % 360
    t = np.clip((WAIST - p[:, 2]) / (WAIST - hem(deg)), 0, 1)
    W = np.zeros((len(p), len(NAMES)))
    d = np.where(deg < 180, deg, 360 - deg)                    # (each side has its own chains: the split behind and the open front part them)
    a, b, c = SKIRT['front_l'], SKIRT['side_l'], SKIRT['back_l']
    f, k = smooth(a + 6, b - 6, d), smooth(b + 6, c - 6, d)
    u = np.clip(t * 3 - 0.45, 0, 2)
    for s, half in (('l', deg < 180), ('r', deg >= 180)):
        for n, w in (('front', 1 - f), ('side', f * (1 - k)), ('back', k)):
            for j in range(3):
                W[:, NAMES.index(f'cloth_skirt_{n}_{s}.{j:02d}')] += half * w * np.clip(1 - np.abs(u - j), 0, 1)
    root = smooth(0.16, 0.02, t)
    W *= (1 - root)[:, None]
    W[:, NAMES.index('hips')] += root
    return W


def weights(p, rule):
    p = np.asarray(p, float)
    W = np.zeros((len(p), len(NAMES)))
    ix = NAMES.index
    if rule in NAMES and rule != 'neck':
        W[:, ix(rule)] = 1
        return W
    if rule == 'neck':                                       # the head: the ears bend by their own bones
        k = smooth(0.795, 0.745, p[:, 2]) * (np.hypot(p[:, 0], p[:, 1] - 0.006) < 0.075)
        W[:, ix('neck')], W[:, ix('head')] = k, 1 - k
        for s, m in (('.l', A(1, 1, 1)), ('.r', MIRROR)):
            up = unit(EAR[2] - EAR[0]) * m
            h = (p - EAR[0] * m) @ up
            side = (p - EAR[0] * m - np.outer(h, up)) * m
            near = (np.linalg.norm(side, axis=1) < 0.085) & (p[:, 0] * m[0] > 0.034 + 0.10 * np.maximum(0, h)) & (p[:, 1] < 0.095)
            a = smooth(0.012, 0.045, h) * near
            b = smooth(0.070, 0.125, h)
            W *= (1 - a)[:, None]
            W[:, ix('ear1' + s)] += a * (1 - b)
            W[:, ix('ear2' + s)] += a * b
        return W
    if rule.startswith('tail:'):
        return down(p, rule[5:], TAILS[rule[5:]])
    if rule.startswith('strip:'):
        return down(p, 'cloth_' + rule[6:], STRIPS[rule[6:]][1], STRIPS[rule[6:]][0])
    if rule == 'scarf':                                      # both its ends
        l = (p[:, 0] > 0)[:, None]
        return np.where(l, down(p, 'cloth_scarf_l', SCARF['scarf_l'], 'chest'), down(p, 'cloth_scarf_r', SCARF['scarf_r'], 'chest'))
    if rule == 'skirt':
        return skirt(p)
    if rule.startswith('guard'):                              # between the shoulder and the arm, so it lifts with a raised arm but not all the way
        s = rule[-2:]
        m = A(1, 1, 1) if s == '.l' else MIRROR
        k = 0.45 + 0.35 * smooth(-0.03, 0.05, (p * m - SHOULDER) @ ARM)
        W[:, ix('upperarm' + s)], W[:, ix('shoulder' + s)] = k, 1 - k
        return W
    if rule.startswith('paw'):                                # it gives across the ball, and at its top
        s = rule[-2:]
        t = smooth(-0.062, -0.112, p[:, 1])
        c = smooth(0.095, 0.150, p[:, 2])
        W[:, ix('toes' + s)], W[:, ix('lowerleg' + s)], W[:, ix('foot' + s)] = t * (1 - c), c, (1 - t) * (1 - c)
        return W
    names = list(RULES[rule])
    d = np.full((len(p), len(NAMES)), 9.0)
    for n in names:
        a, b, r = SHAPES[n]
        d[:, ix(n)] = cone(a, b, r, r)(p.astype(np.float32))
        if n[-2:] in ('.l', '.r'):
            d[:, ix(n)] += 4 * np.maximum(0, (-1 if n[-1] == 'l' else 1) * p[:, 0] - 0.004)
    if rule == 'hands':
        for s in ('.l', '.r'):                               # each finger bends by its own joints only
            near = np.nonzero(np.sign(p[:, 0]) == (1 if s == '.l' else -1))[0]
            q = p[near].astype(np.float32)
            dd = np.stack([[cone(SHAPES[f + k + s][0], SHAPES[f + k + s][1], 0.0145, 0.0145)(q) for k in '12'] for f in DIGITS])
            best = dd.min(1).argmin(0)
            for fi, f in enumerate(DIGITS):
                sel = best != fi
                for k in '12':
                    d[near[sel], ix(f + k + s)] = 9.0
    soft = np.array([0.0050 if n[:-3] in DIGITS else SOFT.get(n.split('.')[0], 0.014) for n in NAMES])
    W = np.exp(-np.minimum(60, (d - d.min(1, keepdims=True)) / soft))
    W[W < 0.02 * W.max(1, keepdims=True)] = 0
    W[W < np.sort(W, 1)[:, -4][:, None]] = 0
    return W / W.sum(1, keepdims=True)


def hidden(name, p):
    """What nobody sees: gone, so it can't poke through."""
    q = p.astype(np.float32)
    if name == 'body':
        return p[:, 2] < 0.735
    if name == 'under':
        x = np.abs(p[:, 0])
        return (x < 0.10) & ((x > 0.062) | (p[:, 1] > 0)) & (p[:, 2] < 0.74) & (sculpt.coat_fn(q) < -0.004)
    if name == 'pants':
        return p[:, 2] > 0.568
    if name == 'hands':
        a = p * np.where(p[:, :1] < 0, MIRROR, A(1, 1, 1))
        return (a - WRIST) @ ARM < -0.036
    if name.startswith('paw'):
        return p[:, 2] > 0.172
    return None
