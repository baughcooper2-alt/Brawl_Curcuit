"""Briggs's skeleton and skin weights: each vertex follows the nearest bones of the few its part may use; hard things ride one bone."""
import numpy as np

import sculpt
from anatomy import *
from sdf import cone, smooth
from skel import armature, bind  # noqa: F401

BONES = bones()
NAMES = [b[0] for b in BONES]
SEG = {n: (h, t) for n, _, h, t in BONES}
SHARP = {'gold': 30, 'steel': 35, 'stone': 14, 'ore': 14, 'kneestone': 14, 'crate': 26, 'dark': 30}      # painters whose parts keep hard edges (degrees)
SHARP.update({'g_' + n: 22 for n in ('plunger:wood', 'plunger:brass', 'rail:steel', 'rail:wood', 'nugget:gold_ore', 'gem:gem_blue', 'gems:gem_blue', 'gems:gem_red', 'gems:gem_green', 'gems:gold_ore',
                                     'seat:rock_plain', 'cart:iron', 'cart:rust', 'cart:soot', 'cart:wheel', 'tnt:spark')})


def _shapes():
    s = {'hips': (A(-0.05, 0.006, 0.380), A(0.05, 0.006, 0.430), 0.130), 'spine': (A(0, 0.004, 0.490), A(0, 0.006, 0.530), 0.160), 'chest': (A(-0.05, 0.014, 0.610), A(0.05, 0.014, 0.680), 0.140),
         'neck': (A(0, 0.012, 0.690), A(0, 0.006, 0.720), 0.120), 'head': (A(0, -0.03, 0.790), A(0, 0, 0.860), 0.130)}
    for sd, m in (('.l', A(1, 1, 1)), ('.r', MIRROR)):
        for n, r in (('shoulder', 0.080), ('upperarm', 0.098), ('lowerarm', 0.092), ('upperleg', 0.105), ('lowerleg', 0.095), ('foot', 0.080), ('toes', 0.070)):
            s[n + sd] = (*SEG[n + sd], r)
        s['hand' + sd] = ((WRIST - ARM * 0.010) * m, (WRIST + ARM * 0.030) * m, 0.075)
        for f in FINGERS:
            for k in '12':
                s[f + k + sd] = (*SEG[f + k + sd], FINGERS[f][2] * 1.1)
    return s


SHAPES = _shapes()
both = lambda *n: [x + s for x in n for s in ('.l', '.r')]
RULES = {'arms': both('shoulder', 'upperarm', 'lowerarm', 'hand'), 'suit': ['hips', 'spine', 'chest'] + both('shoulder', 'upperleg', 'lowerleg'), 'torso': ['spine', 'chest'] + both('shoulder'),
         'legs': both('upperleg', 'lowerleg')}
SOFT = {'hips': 0.030, 'spine': 0.030, 'chest': 0.030}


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
    return W


def weights(p, rule):
    p = np.asarray(p, float)
    W = np.zeros((len(p), len(NAMES)))
    ix = NAMES.index
    if rule in NAMES and rule != 'neck':
        W[:, ix(rule)] = 1
        return W
    if rule == 'neck':                                       # the head: the neck takes what is tucked in the scarf
        k = smooth(0.745, 0.690, p[:, 2])
        W[:, ix('neck')], W[:, ix('head')] = k, 1 - k
        return W
    if rule == 'scarf':                                      # two rolls that go with his neck a little; the point swings
        k = 0.45 * smooth(0.715, 0.775, p[:, 2])
        W[:, ix('chest')], W[:, ix('neck')] = 1 - k, k
        t = smooth(0.690, 0.625, p[:, 2]) * smooth(-0.10, -0.15, p[:, 1])
        return W * (1 - t)[:, None] + strip(p, 'scarf') * t[:, None]
    if rule.startswith('shoulderpad'):
        s = rule[-2:]
        W[:, ix('shoulder' + s)], W[:, ix('upperarm' + s)] = 0.35, 0.65
        return W
    if rule == 'knees':
        for s, sg in (('.l', 1), ('.r', -1)):
            on = p[:, 0] * sg > 0
            W[on, ix('upperleg' + s)], W[on, ix('lowerleg' + s)] = 0.5, 0.5
        return W
    if rule.startswith('boot'):                              # a stiff boot: it gives only across the ball, and at its top
        s = rule[-2:]
        t = smooth(-0.075, -0.135, p[:, 1])
        c = 0.75 * smooth(0.120, 0.180, p[:, 2])
        W[:, ix('toes' + s)], W[:, ix('lowerleg' + s)], W[:, ix('foot' + s)] = t * (1 - c), c, (1 - t) * (1 - c)
        return W
    names = list(RULES[rule])
    d = np.full((len(p), len(NAMES)), 9.0)
    for n in names:
        a, b, r = SHAPES[n]
        i = ix(n)
        d[:, i] = cone(a, b, r, r)(p.astype(np.float32))
        if n[-2:] in ('.l', '.r'):
            d[:, i] += 4 * np.maximum(0, (-1 if n[-1] == 'l' else 1) * p[:, 0] - 0.004)
    soft = np.array([SOFT.get(n, 0.018) for n in NAMES])
    W = np.exp(-np.minimum(60, (d - d.min(1, keepdims=True)) / soft))
    if rule == 'arms':                                       # the claws' knuckles go half with their claws
        W /= W.sum(1, keepdims=True)
        for s, m in (('.l', A(1, 1, 1)), ('.r', MIRROR)):
            for f in FINGERS:
                k, j, t = (q * m for q in finger(f))
                g = 0.75 * smooth(0.030, 0.0, cone(k, j, FINGERS[f][2], FINGERS[f][2])(p.astype(np.float32))) * smooth(0.006, 0.030, (p - k) @ unit(j - k))
                W *= (1 - g)[:, None]
                W[:, ix(f + '1' + s)] += g
    W[W < 0.02 * W.max(1, keepdims=True)] = 0
    W[W < np.sort(W, 1)[:, -4][:, None]] = 0
    return W / W.sum(1, keepdims=True)


def hidden(name, p):
    """Skin nobody sees: gone, so it can't poke through."""
    q = p.astype(np.float32)
    if name == 'body':
        return ((sculpt.crown_fn(q) < -0.012) & (p[:, 2] > sculpt.brim_z(p) + 0.020)) | (p[:, 2] < 0.675)
    if name == 'arms':
        a = p * np.where(p[:, :1] < 0, MIRROR, A(1, 1, 1))
        return (sculpt.suit_fn(q) < -0.030) & (a[:, 0] < 0.225)
    return None
