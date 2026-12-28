"""Grudge's skin weights: each vertex follows the nearest bones, blended over a set distance, with the limbs, fingers and clothes
each kept to the bones that may move them."""
import numpy as np

import sculpt
from anatomy import *
from sdf import cone, norm, smooth
from skel import armature, bind  # noqa: F401

BONES = bones()
NAMES = [b[0] for b in BONES]
SEG = {n: (h, t) for n, _, h, t in BONES}
IX = {n: i for i, n in enumerate(NAMES)}


def _shapes():
    s = {'hips': (A(0, 0.004, 0.375), A(0, 0.004, 0.420), 0.105), 'spine': (A(0, 0.004, 0.470), A(0, 0.006, 0.505), 0.100),
         'chest': (A(0, 0.008, 0.560), A(0, 0.012, 0.620), 0.112), 'neck': (A(0, 0.016, 0.668), A(0, 0.006, 0.705), 0.072),
         'head': (A(0, 0.000, 0.780), A(0, 0.002, 0.880), 0.110)}
    for sd, m in (('.l', A(1, 1, 1)), ('.r', MIRROR)):
        for n, r in (('shoulder', 0.044), ('upperarm', 0.062), ('lowerarm', 0.060), ('upperleg', 0.078), ('lowerleg', 0.058), ('foot', 0.052), ('toes', 0.052)):
            a, b = SEG[n + sd]
            s[n + sd] = (a, b, r)
        s['hand' + sd] = ((WRIST + ARM * 0.012) * m, (WRIST + ARM * 0.060) * m, 0.052)
        for f, r in [(f, v[2]) for f, v in FINGERS.items()] + [('thumb', 0.024)]:
            for k in '12':
                a, b = off_hand(SEG[f + k + sd])
                s[f + k + sd] = (a, b, r)
    return s


SHAPES = _shapes()
TORSO = ['hips', 'spine', 'chest', 'neck']
LIMB = ['shoulder', 'upperarm', 'lowerarm', 'hand', 'upperleg', 'lowerleg', 'foot', 'toes']
DIGITS = list(FINGERS) + ['thumb']
SOFT = {'spine': 0.020, 'hips': 0.020, 'chest': 0.020}
both = lambda *n: [k + s for k in n for s in ('.l', '.r')]


def weights(p, rule):
    """(N, bones) for one part's vertices."""
    p = np.asarray(p, float)
    W = np.zeros((len(p), len(NAMES)))
    if rule in IX:
        W[:, IX[rule]] = 1
        return W
    if rule in sculpt.OWNERS:                               # claws: each with its own finger
        a = 0
        for n, b in sculpt.OWNERS[rule]:
            W[a:b, IX[n]] = 1
            a = b
        return W
    if rule == 'head_skin':
        p = off_head(p)
        # her jaw: under the line of the lips, from the hinge forward (the lower lip of the snarl goes with it)
        L, R = np.array(sculpt.MOUTH_L), np.concatenate([sculpt.MOUTH_R[:3], sculpt.lips()[1]])
        gl, gr = (np.interp(-p[:, 1], -q[::-1][:, 1], q[::-1][:, 2]) for q in (L, R))
        mid = np.where(p[:, 0] < 0, gr + 0.0035, gl)
        j = smooth(-0.0035, 0.0035, mid - p[:, 2]) * smooth(0.060, 0.110, -p[:, 1])
        nk = smooth(0.725, 0.690, p[:, 2]) * (1 - j)
        W[:, IX['jaw']], W[:, IX['neck']] = j, nk
        W[:, IX['head']] = 1 - j - nk
        for s, sg in (('.l', 1), ('.r', -1)):
            m = A(sg, 1, 1)
            e = sculpt.ear_shape(m, 1.12)(p)
            k = smooth(0.006, -0.004, e) * smooth(0.866, 0.892, p[:, 2]) * (p[:, 0] * sg > 0.085)
            t = smooth(0.885, 0.915, p[:, 2])
            for q in ('head', 'jaw', 'neck'):
                W[:, IX[q]] *= 1 - k
            W[:, IX['ear1' + s]] += k * (1 - t)
            W[:, IX['ear2' + s]] += k * t
        return W
    if rule == 'body':
        p = off_hand(p)
    names = {'body': TORSO + ['head'] + both(*LIMB), 'near': ['spine', 'chest', 'neck'] + both('shoulder'), 'shorts': ['hips'] + both('upperleg'), 'wraps': both('lowerarm')}[rule]
    d = np.full(W.shape, 9.0)
    for n in names:
        a, b, r = SHAPES[n]
        d[:, IX[n]] = cone(a, b, r, r)(p.astype(np.float32))
        if n[-2:] in ('.l', '.r'):
            d[:, IX[n]] += 4 * np.maximum(0, (-p[:, 0] if n.endswith('.l') else p[:, 0]) - 0.004)
    if rule == 'body':                                      # each finger bends by its own joints only
        for s in ('.l', '.r'):
            hi = IX['hand' + s]
            near = np.nonzero(d[:, hi] < 0.09)[0]
            q = p[near].astype(np.float32)
            dd = np.stack([[cone(*[SHAPES[f + k + s][i] for i in (0, 1)], SHAPES[f + k + s][2], SHAPES[f + k + s][2])(q) for k in '12'] for f in DIGITS])
            best = dd.min(1).argmin(0)
            for fi, f in enumerate(DIGITS):
                sel = best == fi
                for ki, k in enumerate('12'):
                    d[near[sel], IX[f + k + s]] = dd[fi, ki][sel]
    soft = np.array([0.0070 if n[:-3] in DIGITS else SOFT.get(n, 0.0135) for n in NAMES])
    m = d.min(1, keepdims=True)
    W = np.exp(-np.minimum(60, (d - m) / soft))
    if rule == 'shorts':                                    # down from the waist they are the thighs'; between them, both's
        leg = smooth(0.398, 0.318, p[:, 2]) * (0.55 + 0.45 * smooth(0.0, 0.05, np.abs(p[:, 0])))
        left = smooth(-0.030, 0.030, p[:, 0])
        W[:] = 0
        W[:, IX['hips']], W[:, IX['upperleg.l']], W[:, IX['upperleg.r']] = 1 - leg, leg * left, leg * (1 - left)
    if rule == 'near':                                      # the jacket's open fronts swing by themselves
        W /= W.sum(1, keepdims=True)
        for s, sg in (('.l', 1), ('.r', -1)):
            k = smooth(0.575, 0.470, p[:, 2]) * smooth(0.02, -0.07, p[:, 1]) * (p[:, 0] * sg > 0) * 0.92
            W *= (1 - k)[:, None]
            W[:, IX['flap' + s]] = k
    if rule == 'wraps':                                     # the last turn leans with the hand, so a wrist bent back doesn't open it
        for s, sg in (('.l', 1), ('.r', -1)):
            k = 0.42 * smooth(0.092, 0.152, (p * A(sg, 1, 1) - ELBOW) @ norm(WRIST - ELBOW)) * (p[:, 0] * sg > 0)
            W *= (1 - k)[:, None]
            W[:, IX['hand' + s]] += k
    W[W < 0.02 * W.max(1, keepdims=True)] = 0
    cut = np.sort(W, 1)[:, -4][:, None]
    W[W < cut] = 0
    return W / W.sum(1, keepdims=True)


def hidden(name, p):
    """Skin nobody sees: gone, so it can't poke through."""
    if name == 'head':
        return p[:, 2] < 0.655
    if name != 'body':
        return None
    q = p.astype(np.float32)
    ax = np.abs(p[:, 0])
    leather = (sculpt.jacket_fn(q) < -0.004) & (p[:, 2] > 0.455) & (p[:, 2] < 0.665) & ~((p[:, 1] < 0) & (ax < sculpt.front_edge(p[:, 2]) + 0.030)) & (ax < 0.135)
    ok = np.minimum(np.linalg.norm(p - sculpt.RIP, axis=1), np.linalg.norm(p - sculpt.RIP2, axis=1)) > 0.062
    cloth = (sculpt.shorts_fn(q) < -0.004) & (p[:, 2] > 0.268) & (p[:, 2] < 0.405) & ok
    a = p * np.where(p[:, :1] < 0, A(-1, 1, 1), 1.0) - ELBOW
    t = a @ norm(WRIST - ELBOW)
    # (under the wraps; not near the wrist, where a hand bent back shows the skin inside)
    bound = (t > 0.018) & (t < 0.070) & (np.linalg.norm(a - t[:, None] * norm(WRIST - ELBOW), axis=1) < 0.09)
    return leather | cloth | bound | (p[:, 2] > 0.745)
