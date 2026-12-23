"""Kaiser's skeleton and skin weights. Weights come from the bones' own shapes: each vertex follows the nearest bones,
blended over a set distance, with the limbs, fingers and clothes each kept to the bones that may move them."""
import numpy as np

import sculpt
from anatomy import *
from sdf import cone, smooth
from skel import armature, bind  # noqa: F401

BONES = bones()
NAMES = [b[0] for b in BONES]
SEG = {n: (h, t) for n, _, h, t in BONES}


def _shapes():
    s = {'hips': (A(0, 0.006, 0.385), A(0, 0.004, 0.440), 0.095), 'spine': (A(0, 0.004, 0.490), A(0, 0.006, 0.540), 0.095),
         'chest': (A(0, 0.008, 0.590), A(0, 0.012, 0.660), 0.105), 'neck': (A(0, 0.016, 0.700), A(0, 0.006, 0.740), 0.066),
         'head': (A(0, 0.000, 0.800), A(0, 0.002, 0.900), 0.095)}
    for i, r in enumerate((0.034, 0.047, 0.049, 0.030)):
        s[f'tail{i + 1}'] = (TAIL[i], TAIL[i + 1], r)
    for sd, m in (('.l', A(1, 1, 1)), ('.r', MIRROR)):
        for n, r in (('shoulder', 0.040), ('upperarm', 0.055), ('lowerarm', 0.050), ('upperleg', 0.070), ('lowerleg', 0.050), ('foot', 0.050),
                     ('toes', 0.050), ('ear1', 0.020), ('ear2', 0.014)):
            a, b = SEG[n + sd]
            s[n + sd] = (a, b, r)
        s['hand' + sd] = ((WRIST + ARM * 0.012) * m, (WRIST + ARM * 0.060) * m, 0.040)
        for f, (_, _, r, _) in list(FINGERS.items()) + [('thumb', (0, 0, 0.021, 0))]:
            for k in '12':
                a, b = SEG[f + k + sd]
                s[f + k + sd] = (a, b, r)
    return s


SHAPES = _shapes()
TORSO = ['hips', 'spine', 'chest', 'neck', 'head']
LIMB = ['shoulder', 'upperarm', 'lowerarm', 'hand', 'upperleg', 'lowerleg', 'foot', 'toes', 'ear1', 'ear2']
DIGITS = list(FINGERS) + ['thumb']
SOFT = {'spine': 0.020, 'hips': 0.020, 'chest': 0.020}


def weights(p, rule):
    """(N, bones) for one part's vertices."""
    p = np.asarray(p, float)
    W = np.zeros((len(p), len(NAMES)))
    if rule in NAMES:
        W[:, NAMES.index(rule)] = 1
        return W
    names = {'body': TORSO + [f'tail{i}' for i in (1, 2, 3, 4)] + [n + s for n in LIMB for s in ('.l', '.r')],
             'near': ['hips', 'spine', 'chest', 'neck', 'shoulder.l', 'shoulder.r'],
             'boots': [n + s for n in ('lowerleg', 'foot', 'toes') for s in ('.l', '.r')],
             'cuffs': ['lowerarm.l', 'lowerarm.r']}[rule]
    d = np.full(W.shape, 9.0)
    for n in names:
        a, b, r = SHAPES[n]
        d[:, NAMES.index(n)] = cone(a, b, r, r)(p.astype(np.float32))
        if n.endswith('.l'):
            d[:, NAMES.index(n)] += 4 * np.maximum(0, -p[:, 0] - 0.004)
        elif n.endswith('.r'):
            d[:, NAMES.index(n)] += 4 * np.maximum(0, p[:, 0] - 0.004)
        if n.startswith('ear'):
            d[:, NAMES.index(n)] += 2 * np.maximum(0, 0.925 - p[:, 2])
        if n == 'head':                                     # the muzzle, cheeks and jaw are all skull
            f = np.maximum(0, -0.02 - p[:, 1])
            d[:, NAMES.index(n)] -= smooth(0.690, 0.735, p[:, 2]) * (1.2 * f + 0.8 * np.clip(0.80 - p[:, 2], 0, 0.06) * smooth(0.0, 0.04, f))
    if rule == 'body':                                      # each finger bends by its own joints only
        for s in ('.l', '.r'):
            hi = NAMES.index('hand' + s)
            near = np.nonzero(d[:, hi] < 0.09)[0]
            q = p[near].astype(np.float32)
            dd = np.stack([[cone(*[SHAPES[f + k + s][i] for i in (0, 1)], SHAPES[f + k + s][2], SHAPES[f + k + s][2])(q) for k in '12'] for f in DIGITS])
            best = dd.min(1).argmin(0)
            for fi, f in enumerate(DIGITS):
                sel = best == fi
                for ki, k in enumerate('12'):
                    d[near[sel], NAMES.index(f + k + s)] = dd[fi, ki][sel]
    soft = np.array([0.0065 if n[:-3] in DIGITS or n.startswith('ear') else SOFT.get(n, 0.0125) for n in NAMES])
    m = d.min(1, keepdims=True)
    W = np.exp(-np.minimum(60, (d - m) / soft))
    if rule == 'body':                                      # his jaw: under the mouth's line, from the hinge forward
        my = np.array(sculpt.MOUTH)
        line = np.interp(-p[:, 1], -my[::-1][:, 1], my[::-1][:, 2])
        j = smooth(-0.004, 0.004, line - p[:, 2]) * smooth(0.075, 0.120, -p[:, 1]) * (p[:, 2] > 0.700)
        W /= W.sum(1, keepdims=True)
        W *= (1 - j)[:, None]
        W[:, NAMES.index('jaw')] = j
    W[W < 0.02 * W.max(1, keepdims=True)] = 0
    cut = np.sort(W, 1)[:, -4][:, None]
    W[W < cut] = 0
    return W / W.sum(1, keepdims=True)


def hidden(name, p):
    if name != 'body':
        return None
    q = p.astype(np.float32)
    under_vest = (sculpt.vest_fn(q) < -0.014) & (np.abs(p[:, 0]) < 0.115)
    ears = np.minimum(sculpt.ear_shape(A(1, 1, 1))(q), sculpt.ear_shape(MIRROR)(q)) < 0.006
    under_helmet = (sculpt.helmet_fn(q) < -0.008) & (p[:, 2] > 0.895) & ~ears
    return under_vest | under_helmet | ((p[:, 2] < 0.115) & (p[:, 1] < 0.10))
