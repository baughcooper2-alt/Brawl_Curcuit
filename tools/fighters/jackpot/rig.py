"""Jackpot's skeleton and skin weights: each vertex follows the nearest bones of the few its part may use; hard things ride one bone."""
import numpy as np

import sculpt
from anatomy import *
from sdf import cone, smooth
from skel import armature, bind  # noqa: F401

BONES = bones()
NAMES = [b[0] for b in BONES]
SEG = {n: (h, t) for n, _, h, t in BONES}
SHARP = {'gold': 38, 'felt': 40, 'band': 40}      # painters whose parts keep hard edges (degrees)
SHARP.update({f'g_{n}:{p}': 32 for n, ps in __import__('gadgets').PAINTS.items() for p in ps if p not in ('bag', 'canopy')})


def _shapes():
    s = {'hips': (A(-0.02, 0.004, 0.505), A(0.02, 0.004, 0.545), 0.080), 'spine': (A(0, 0.004, 0.580), A(0, 0.004, 0.622), 0.080), 'chest': (A(0, 0.008, 0.655), A(0, 0.010, 0.715), 0.090),
         'neck': (A(0, 0.010, 0.745), A(0, 0.004, 0.775), 0.056), 'head': (A(0, -0.03, 0.840), A(0, 0, 0.920), 0.130)}
    for sd, m in (('.l', A(1, 1, 1)), ('.r', MIRROR)):
        for n, r in (('shoulder', 0.048), ('upperarm', 0.046), ('lowerarm', 0.040), ('upperleg', 0.056), ('lowerleg', 0.046), ('foot', 0.044), ('toes', 0.040)):
            s[n + sd] = (*SEG[n + sd], r)
        s['hand' + sd] = ((WRIST + ARM * 0.006) * m, (WRIST + ARM * 0.046) * m, 0.030)
        for f in DIGITS:
            for k in '12':
                s[f + k + sd] = (*SEG[f + k + sd], 0.0160)
    return s


DIGITS = list(FINGERS) + ['thumb']
SHAPES = _shapes()
both = lambda *n: [x + s for x in n for s in ('.l', '.r')]
RULES = {'hands': both('lowerarm', 'hand') + [f + k + s for f in list(FINGERS) + ['thumb'] for k in '12' for s in ('.l', '.r')], 'torso': ['hips', 'spine', 'chest'],
         'coat': ['hips', 'spine', 'chest'] + both('shoulder', 'upperarm', 'lowerarm'), 'pants': ['hips'] + both('upperleg', 'lowerleg'), 'cuffs': both('lowerarm')}
SOFT = {'hips': 0.022, 'spine': 0.022, 'chest': 0.022}


def along(p, pts):
    """How far along a line of points each p is (in points), and how far off."""
    P = np.array(pts, float)
    best, at = np.full(len(p), 9.0), np.zeros(len(p))
    for i in range(len(P) - 1):
        ab = P[i + 1] - P[i]
        t = np.clip((p - P[i]) @ ab / (ab @ ab), 0, 1)
        d = np.linalg.norm(p - P[i] - t[:, None] * ab, axis=1)
        at = np.where(d < best, i + t, at)
        best = np.minimum(d, best)
    return at, best


def tail(p):
    W = np.zeros((len(p), len(NAMES)))
    at, _ = along(p, TAIL)
    u = np.clip(at - 0.5, 0, 4)
    i = np.minimum(u.astype(int), 3)
    k = smooth(0, 1, u - i)
    ids = np.array([NAMES.index(f'tail.{j:02d}') for j in range(5)])
    W[np.arange(len(p)), ids[i]] = 1 - k
    W[np.arange(len(p)), ids[i + 1]] += k
    return W


def skirt(p):
    deg = np.degrees(np.arctan2(p[:, 0] / 0.15, -(p[:, 1] - 0.006) / 0.13)) % 360
    t = np.clip((WAIST - p[:, 2]) / (WAIST - hem(deg)), 0, 1)
    names, a = list(SKIRT), np.array(list(SKIRT.values()), float)
    W = np.zeros((len(p), len(NAMES)))
    for i in range(4):
        d = deg if i < 2 else 360 - deg                        # (each half has two chains: the back split and the open front part them)
        half = deg < 180 if i < 2 else deg >= 180
        side = names[i].startswith('side')
        k = smooth(100, 134, d)
        w = half * ((1 - k) if side else k)
        q = smooth(0.30, 0.75, t)
        W[:, NAMES.index(f'cloth_skirt_{names[i]}.00')] += w * (1 - q)
        W[:, NAMES.index(f'cloth_skirt_{names[i]}.01')] += w * q
    root = smooth(0.24, 0.02, t)
    W *= (1 - root)[:, None]
    W[:, NAMES.index('hips')] += root
    return W


def weights(p, rule):
    p = np.asarray(p, float)
    W = np.zeros((len(p), len(NAMES)))
    ix = NAMES.index
    if rule in NAMES and rule not in ('neck',):
        W[:, ix(rule)] = 1
        return W
    if rule == 'neck':                                       # the head: the ears bend by their own bones
        k = smooth(0.785, 0.735, p[:, 2])
        W[:, ix('neck')], W[:, ix('head')] = k, 1 - k
        for s, m in (('.l', A(1, 1, 1)), ('.r', MIRROR)):
            up = unit(EAR[2] - EAR[0]) * m
            h = (p - EAR[0] * m) @ up
            near = np.linalg.norm(p - EAR[0] * m - np.outer(h, up), axis=1) < 0.085
            a = smooth(0.012, 0.034, h) * near * (np.sign(p[:, 0]) == np.sign(m[0]))
            b = smooth(0.040, 0.070, h)
            W *= (1 - a)[:, None]
            W[:, ix('ear1' + s)] += a * (1 - b)
            W[:, ix('ear2' + s)] += a * b
        return W
    if rule == 'tail':
        return tail(p)
    if rule == 'skirt':
        return skirt(p)
    if rule.startswith('shoe'):                              # it gives across the ball, and at its top
        s = rule[-2:]
        t = smooth(-0.060, -0.105, p[:, 1])
        c = 0.6 * smooth(0.110, 0.150, p[:, 2])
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
            dd = np.stack([[cone(SHAPES[f + k + s][0], SHAPES[f + k + s][1], 0.0160, 0.0160)(q) for k in '12'] for f in DIGITS])
            best = dd.min(1).argmin(0)
            for fi, f in enumerate(DIGITS):
                sel = best != fi
                for k in '12':
                    d[near[sel], ix(f + k + s)] = 9.0
    soft = np.array([0.0055 if n[:-3] in DIGITS else SOFT.get(n, 0.014) for n in NAMES])
    W = np.exp(-np.minimum(60, (d - d.min(1, keepdims=True)) / soft))
    W[W < 0.02 * W.max(1, keepdims=True)] = 0
    W[W < np.sort(W, 1)[:, -4][:, None]] = 0
    return W / W.sum(1, keepdims=True)


def hidden(name, p):
    """What nobody sees: gone, so it can't poke through."""
    q = p.astype(np.float32)
    if name == 'body':
        h = (p - HAT) @ sculpt.HAT_R
        return (p[:, 2] < 0.735) | ((np.hypot(h[:, 0], h[:, 1]) < 0.050) & (h[:, 2] > -0.002))
    if name == 'coat':
        return sculpt.torso_fn(q) < 0.002
    if name == 'vest':
        return (p[:, 1] > 0.02) & (np.abs(p[:, 2] - 0.64) < 0.06)
    if name == 'pants':
        return p[:, 2] > 0.566
    if name == 'gloves':
        a = p * np.where(p[:, :1] < 0, MIRROR, A(1, 1, 1))
        return (a - WRIST) @ ARM < -0.046
    return None
