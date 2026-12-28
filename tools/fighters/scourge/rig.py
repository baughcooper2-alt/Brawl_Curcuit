"""Scourge's skin weights. Clothes and tentacles are weighted by where they sit along their own chain of bones, not by distance, so
every fold, tendril and gold trim bends smoothly and trims stay glued to the cloth they edge."""
import numpy as np

import sculpt
from anatomy import *
from sdf import cone, ell, smooth
from skel import armature, bind  # noqa: F401

BONES = bones()
NAMES = [b[0] for b in BONES]
SEG = {n: (h, t) for n, _, h, t in BONES}
IX = {n: i for i, n in enumerate(NAMES)}
# a chain: its joints in the bind pose, its bones, and what it hangs from
CHAINS = {}


def _chain(name, pre, n, root, suf='', m=A(1, 1, 1)):
    b = [f'{pre}{i + 1}{suf}' for i in range(n)]
    CHAINS[name] = (np.array([SEG[x][0] for x in b] + [SEG[b[-1]][1]]), b, root)


for _n in TENDRILS:
    _chain(_n, _n + '_', T_BONES.get(_n, 6), 'head')
for _n in FEATHER:
    _chain(_n, _n, 4, 'hat')
for _n in SASH:
    _chain(_n, _n, 3, 'hips')
for _n in COAT:
    _chain(_n, _n + '_', 3, 'hips')
for _n in TENT:
    _chain(_n, _n + '_', TENT_N, None)
for _s, _m in SIDES:
    _chain('lobe' + _s, 'lobe', len(LOBE) - 2, 'hand' + _s, _s)
    _chain('thumb' + _s, 'thumb', len(THUMB) - 2, 'hand' + _s, _s)


def along(p, joints):
    """(how far along the joints each point is, 1 a bone; its distance from them)."""
    best, at = np.full(len(p), 9.0), np.zeros(len(p))
    n = len(joints) - 1
    for i, (a, b) in enumerate(zip(joints, joints[1:])):
        d = b - a
        t = (p - a) @ d / (d @ d)
        t = np.clip(t, -0.5 if i == 0 else 0, 1.0)
        r = np.linalg.norm(p - a - np.clip(t, 0, 1)[:, None] * d, axis=1)
        k = r < best
        best[k], at[k] = r[k], i + t[k]
    return np.clip(at, -0.5, n), best


def spread(W, s, bones_, root, share=1.0, start=0.45):
    """Weights at s along a chain: each point is shared by the two bones whose middles it lies between; the root end by its parent."""
    n = len(bones_)
    c = np.clip(s - 0.5, 0, n - 1)
    i = np.minimum(c.astype(int), max(0, n - 2))
    f = smooth(0, 1, c - i) if n > 1 else 0 * c
    k = smooth(-0.35, start, s) * share
    r = np.arange(len(s))
    b = np.array([IX[x] for x in bones_])
    W[r, b[i]] += k * (1 - f)
    if n > 1:
        W[r, b[np.minimum(i + 1, n - 1)]] += k * f
    if root is not None:
        W[r, IX[root]] += share - k


def torso(W, p, share=1.0):
    z = p[:, 2]
    a, b, c = smooth(0.548, 0.606, z), smooth(0.628, 0.705, z), smooth(0.820, 0.855, z)
    for n, w in (('hips', 1 - a), ('spine', a * (1 - b)), ('chest', b * (1 - c)), ('neck', c)):
        W[:, IX[n]] += w * share


def coat_weights(W, p):
    az = np.degrees(np.arctan2(p[:, 0], -(p[:, 1] - 0.004)))
    az = np.where(az > 13, az - 360, az)                     # 13 .. -347, the way the cloth runs from his right front edge
    order = sorted(COAT, key=lambda n: -(COAT[n] - 360 if COAT[n] > 13 else COAT[n]))
    at = np.array([-(COAT[n] - 360 if COAT[n] > 13 else COAT[n]) for n in order], float)
    c = np.interp(-az, at, np.arange(len(at)))
    i = np.minimum(c.astype(int), len(at) - 2)
    f = smooth(0, 1, c - i)
    s = np.interp(-p[:, 2], -np.array(COAT_Z), [0, 1, 2, 3])
    s = np.where(p[:, 2] > COAT_Z[0], -(p[:, 2] - COAT_Z[0]) / 0.05, s)
    for k in range(len(order)):
        w = np.where(i == k, 1 - f, 0) + np.where(i + 1 == k, f, 0)
        q = w > 0
        if q.any():
            X = np.zeros((q.sum(), W.shape[1]))
            spread(X, s[q], CHAINS[order[k]][1], CHAINS[order[k]][2], start=0.25)
            W[q] += X * w[q][:, None]


def weights(p, rule):
    """(N, bones) for one part's vertices."""
    p = np.asarray(p, float)
    W = np.zeros((len(p), len(NAMES)))
    side = rule[-2:] if rule[-2:] in ('.l', '.r') else ''
    base = rule[:-2] if side else rule
    m = MIRROR if side == '.r' else A(1, 1, 1)
    if rule in IX:
        W[:, IX[rule]] = 1
    elif base in sculpt.OWNERS:                              # pieces that each follow a bone or a chain; cups stay stiff
        a = 0
        for n, b in sculpt.OWNERS[base]:
            name = n + side
            if name in IX:
                W[a:b, IX[name]] = 1
            else:
                j, bs, root = CHAINS[name]
                q = p[a:b]
                s, _ = along(q.mean(0)[None] if base.endswith('cups') else q, j)
                X = np.zeros((b - a, W.shape[1]))
                spread(X, np.broadcast_to(s, (b - a,)), bs, root)
                W[a:b] = X
            a = b
    elif rule in TENT:
        spread(W, np.maximum(0, along(p, CHAINS[rule][0])[0]), CHAINS[rule][1], None)
    elif rule == 'face':                                     # (not 'head': a rule named like a bone follows that bone alone)
        names = list(TENDRILS)
        P, p = p, off_head(p)
        cs = {n: curve(np.array(TENDRILS[n][0]), 40) for n in names}
        d = np.empty((len(p), len(names)))
        for k, n in enumerate(names):
            r = np.interp(np.linspace(0, 1, 40), np.linspace(0, 1, len(TENDRILS[n][1])), TENDRILS[n][1])
            d[:, k] = (np.linalg.norm(p[:, None] - cs[n][None], axis=2) - r).min(1)
        near = d.min(1)
        own = np.exp(-np.minimum(50, (d - near[:, None]) / 0.0035))
        own /= own.sum(1, keepdims=True)
        bare = np.minimum(np.minimum(ell((0, 0.006, 0.915), (0.100, 0.104, 0.104))(p), cone((0, 0.012, 0.850), (0, 0.014, 0.780), 0.056, 0.052)(p)), ell((0, -0.072, 0.850), (0.088, 0.038, 0.0205))(p))
        free = smooth(0.010, 0.002, near) * smooth(-0.002, 0.008, bare - near)                # (a tendril's own skin, not the face it grows from)
        nk = smooth(0.838, 0.800, p[:, 2]) * (1 - free) * (p[:, 1] > -0.085)
        W[:, IX['neck']] = nk
        W[:, IX['head']] = (1 - nk) * (1 - free)
        for k, n in enumerate(names):
            j, bs, root = CHAINS[n]
            s, _ = along(P, j)
            X = np.zeros_like(W)
            spread(X, s, bs, root)
            W += X * (own[:, k] * free)[:, None]
    elif base == 'arm':
        q = p * m
        t = (q - ELBOW) @ ARM
        a = smooth(-0.030, 0.030, t)
        w = smooth(0.125, 0.170, t)
        sl, dl = along(q, CHAINS['lobe.l'][0])
        st, dt = along(q, CHAINS['thumb.l'][0])
        o = smooth(-0.012, 0.012, (dl - np.interp(np.clip(sl, 0, 5), np.arange(6), LOBE_R[1:])) - (dt - np.interp(np.clip(st, 0, 2), np.arange(3), THUMB_R[1:])))
        W[:, IX['upperarm' + side]] = 1 - a
        W[:, IX['lowerarm' + side]] = a * (1 - w)
        X = np.zeros_like(W)
        spread(X, sl, CHAINS['lobe' + side][1], 'hand' + side)
        Y = np.zeros_like(W)
        spread(Y, st, CHAINS['thumb' + side][1], 'hand' + side)
        W += (X * (1 - o)[:, None] + Y * o[:, None]) * (a * w)[:, None]
    elif base == 'sleeve':
        t = (p * m - SHOULDER) @ ARM
        k = smooth(-0.050, 0.035, t)
        W[:, IX['shoulder' + side]], W[:, IX['upperarm' + side]] = 1 - k, k
    elif rule in ('torso', 'jacket'):
        torso(W, p)
        if rule == 'jacket':
            for s, g in (('.l', 1), ('.r', -1)):
                k = 0.55 * smooth(0.090, 0.140, p[:, 0] * g) * smooth(0.710, 0.770, p[:, 2])
                W *= (1 - k)[:, None]
                W[:, IX['shoulder' + s]] += k
    elif rule == 'collar':
        W[:, IX['chest']] = 1
    elif rule == 'coat':
        coat_weights(W, p)
    elif rule == 'pants':
        z = p[:, 2]
        leg = smooth(0.560, 0.455, z) * (0.6 + 0.4 * smooth(0.0, 0.05, np.abs(p[:, 0])))
        left = smooth(-0.022, 0.022, p[:, 0])
        kn = smooth(0.295, 0.240, z)
        W[:, IX['hips']] = 1 - leg
        for s, k in (('.l', left), ('.r', 1 - left)):
            W[:, IX['upperleg' + s]] = leg * k * (1 - kn)
            W[:, IX['lowerleg' + s]] = leg * k * kn
    elif base == 'boot':
        z, y = p[:, 2], p[:, 1]
        if side == '.r':                                     # iron: the shin's bell and the hoof are stiff, each on its own bone
            ft = np.where(p[:, 2] < 0.1040, 1.0, 0.0) if len(p) > 200 else smooth(0.135, 0.075, z)
            tz = 0 * z
        else:
            ft = smooth(0.128, 0.082, z)
            tz = smooth(-0.066, -0.098, y) * ft
        W[:, IX['lowerleg' + side]], W[:, IX['foot' + side]], W[:, IX['toes' + side]] = 1 - ft, ft - tz, tz
    else:
        raise KeyError(rule)
    W[W < 0.02 * W.max(1, keepdims=True)] = 0
    cut = np.sort(W, 1)[:, -4][:, None]
    W[W < cut] = 0
    return W / W.sum(1, keepdims=True)


def hidden(name, p):
    """Skin nobody sees: gone, so it can't poke through his clothes."""
    if name == 'vest':
        return None
    if name == 'head':                                       # the skull under the hat
        return off_head(p)[:, 2] > 0.996
    if name == 'pants':
        return p[:, 2] > 0.572
    return None
