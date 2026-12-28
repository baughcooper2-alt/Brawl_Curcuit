"""Maverick's skeleton and skin weights: each vertex follows the nearest bones of the few its part may use; hard things ride one bone.

What each group is for (docs/maverick-moveset.md): the jaw and pouch open and swell; every wing feather bends in three; the fan feathers grow from
nothing for flight while the fleece cuff shrinks away; toes grip; dynamite, bombs and goggles come away on bones of their own."""
import numpy as np

import outfit
import sculpt
from anatomy import *
from sdf import cone, smooth
from skel import armature, bind  # noqa: F401

BONES = bones()
NAMES = [b[0] for b in BONES]
SEG = {n: (h, t) for n, _, h, t in BONES}
SHARP = {'steel': 30, 'crate': 40, 'tag': 30}                  # painters whose parts keep hard edges (degrees)
LEFT, RIGHT = A(1, 1, 1), MIRROR
SD = (('.l', LEFT), ('.r', RIGHT))
ix = NAMES.index


def nearest(p, shapes, soft):
    """Shares by how near each bone's own flesh is. shapes: {bone: (a, b, radius)}."""
    n = list(shapes)
    d = np.stack([cone(a, b, r, r)(p.astype(np.float32)) for a, b, r in shapes.values()], 1)
    w = np.exp(-np.minimum(60, (d - d.min(1, keepdims=True)) / soft))
    W = np.zeros((len(p), len(NAMES)))
    for i, k in enumerate(n):
        W[:, ix(k)] = w[:, i]
    return W / W.sum(1, keepdims=True)


def ribbon(p, names, P):
    """Along a line of bones, blended so it bends as one."""
    n = len(names)
    at = sculpt.along(p, np.array(P, float))[0]
    u = np.clip(at - .5, 0, n - 1)
    i = np.minimum(u.astype(int), n - 1)
    k = smooth(0, 1, u - i)
    ids = np.array([ix(x) for x in names])
    W = np.zeros((len(p), len(NAMES)))
    np.add.at(W, (np.arange(len(p)), ids[i]), 1 - k)
    np.add.at(W, (np.arange(len(p)), ids[np.minimum(i + 1, n - 1)]), k)
    return W


CORNER_AT = .0060, sculpt.lips(np.array([.0060]))[0, 2]            # the end of his mouth: how far back, how high
strip = lambda p, n: ribbon(p, [f'cloth_{n}.{j:02d}' for j in range(len(CLOTH[n][1]) - 1)], CLOTH[n][1])


def jaw_share(p):
    """How far a place under his mouth's line goes with the jaw: all of it from a little in front of the corners."""
    y, z = CORNER_AT
    return smooth(0, .060, (y - p[:, 1]) + .55 * np.maximum(0, z - p[:, 2]))


def trunk(p):
    z = p[:, 2]
    W = np.zeros((len(p), len(NAMES)))
    s, c, n = smooth(.355, .425, z), smooth(.440, .510, z), smooth(.590, .665, z)
    W[:, ix('hips')], W[:, ix('spine')], W[:, ix('chest')], W[:, ix('neck')] = 1 - s, s * (1 - c), c * (1 - n), n
    return W


def jacket(p):
    x, y, z = np.abs(p[:, 0]), p[:, 1], p[:, 2]
    q = p.astype(np.float32)
    B = np.zeros((len(p), len(NAMES)))
    s, c = smooth(.300, .400, z), smooth(.420, .500, z)
    B[:, ix('hips')], B[:, ix('spine')], B[:, ix('chest')] = .55 * (1 - s), 1 - .55 * (1 - s) - c, c
    d = np.abs(outfit.trunk(q) - .0150) - np.abs(outfit.sleeve(q))
    arm = smooth(-.020, .024, d) * smooth(.095, .170, x)
    cap = smooth(.110, .185, x + .35 * np.maximum(0, .60 - z))                                   # chest, then shoulder, then arm
    t = (np.stack([x, y, z], 1) - ELBOW) @ unit(FORE + unit(ELBOW - SHOULDER))
    low = smooth(-.034, .034, t)
    flap = smooth(.460, .350, z) * smooth(.165, .115, x) * smooth(-.070, -.120, y) * (1 - arm)    # the fronts swing by themselves
    W = np.zeros_like(B)
    for sd, m in SD:
        on = (p[:, 0] * m[0] > 0).astype(float)
        W[:, ix('jacket' + sd)] = on * flap
        W[:, ix('shoulder' + sd)] = on * arm * (1 - cap)
        W[:, ix('upperarm' + sd)] = on * arm * cap * (1 - low)
        W[:, ix('lowerarm' + sd)] = on * arm * cap * low
    return W + B * (1 - W.sum(1, keepdims=True))


def hand(p, s, m):
    sh = {'hand' + s: ((WRIST + ARM * .010) * m, (WRIST + ARM * .066) * m, .052)}
    for n, (pts, w) in DIGITS.items():
        for i in range(3):
            sh[f'{n}{i + 1}{s}'] = (pts[i] * m, pts[i + 1] * m, w * (.98, .92, .62)[i])
    for i in range(2):
        sh[f'thumb{i + 1}{s}'] = (THUMB[0][i] * m, THUMB[0][i + 1] * m, THUMB[1] * (.95, .70)[i])
    W = nearest(p, sh, .0065)
    t = (p * m - WRIST) @ ARM
    k = smooth(.080, .125, t)[:, None]                                                          # the palm moves whole
    H = np.zeros_like(W)
    H[:, ix('hand' + s)] = 1
    W = W * k + H * (1 - k)
    a = smooth(.010, -.030, t)[:, None]
    F = np.zeros_like(W)
    F[:, ix('lowerarm' + s)] = 1
    return W * (1 - a) + F * a


def legs(p):
    W = np.zeros((len(p), len(NAMES)))
    z = p[:, 2]
    up, an = smooth(.165, .205, z), smooth(.068, .108, z)
    for s, m in SD:
        on = p[:, 0] * m[0] > 0
        T = nearest(p[on], {'foot' + s: (A(.142, .030, .034) * m, A(.150, -.030, .030) * m, .044), **{f'toe_{n}{s}': (a * m, b * m, .027) for n, (a, b) in TOES.items()}}, .010)
        W[on] = T * (1 - an[on])[:, None]
        W[on, ix('lowerleg' + s)] += an[on] * (1 - up[on])
        W[on, ix('upperleg' + s)] += an[on] * up[on]
    return W


def weights(p, rule):
    p = np.asarray(p, float)
    W = _weights(p, rule)
    W[W < .02 * W.max(1, keepdims=True)] = 0
    W[W < np.sort(W, 1)[:, -4][:, None]] = 0
    return W / W.sum(1, keepdims=True)


def _weights(p, rule):
    W = np.zeros((len(p), len(NAMES)))
    x, y, z = p.T
    if rule in CLOTH:
        return strip(p, rule)
    if rule == 'head':                                       # the skull is stiff; the neck folds under it
        t = z + .20 * (y - .03)
        h, n2, c = smooth(.700, .762, t), smooth(.645, .705, t), smooth(.655, .595, t)
        W[:, ix('head')], W[:, ix('neck2')], W[:, ix('neck')], W[:, ix('chest')] = h, (1 - h) * n2, (1 - h) * (1 - n2) * (1 - c), (1 - h) * (1 - n2) * c
        bag = sculpt.pouch_field().fn()(p.astype(np.float32))                                      # the skin against the back of the bag goes with it, or it would come through as his beak opens
        k = smooth(.034, .014, bag) * smooth(-.012, -.028, y) * smooth(.104, .084, np.abs(x)) * smooth(-.030, -.058, z - sculpt.ML(y))
        W *= (1 - k)[:, None]
        W[:, ix('pouch')] = k
        return W
    if rule == 'stiff':                                      # beak and eyes: bone hard
        W[:, ix('head')] = 1
        return W
    if rule == 'strap_front':
        g = smooth(-.030, -.075, y)
        W[:, ix('head')], W[:, ix('goggles')] = 1 - g, g
        return W
    if rule == 'pouch':
        j = jaw_share(p)
        dp = sculpt.ML(y) - z                                # how far under the rim
        s = smooth(.022, .075, dp) * smooth(.985, 1.0, j)
        tip = s * smooth(.660, .610, z) * .55
        W[:, ix('head')], W[:, ix('jaw')], W[:, ix('pouch')], W[:, ix('pouch_tip')] = 1 - j, j * (1 - s), j * (s - tip), j * tip
        return W
    if rule == 'throat':
        j = smooth(.785, .745, z)
        W[:, ix('jaw')], W[:, ix('head')] = j, 1 - j
        return W
    if rule == 'tongue':
        k = smooth(-.085, -.145, y)
        W[:, ix('tongue1')], W[:, ix('tongue2')] = 1 - k, k
        return W
    if rule == 'crest':
        names = list(CREST)
        d = np.stack([sculpt.along(p, np.array(CREST[n]))[2] for n in names])
        for i, n in enumerate(names):
            on = d.argmin(0) == i
            W[on] = strip(p[on], n)
        small = sculpt.skull(p.astype(np.float32)) < .012
        W[small] = 0
        W[small, ix('head')] = 1
        return W
    if rule == 'tail':
        names = list(TAIL)
        W[np.arange(len(p)), [ix(names[i]) for i in np.stack([sculpt.along(p, np.array(TAIL[n]))[2] for n in names]).argmin(0)]] = 1
        return W
    if rule == 'chest':                                      # the down right under the bag gives way when it swings back
        k = .85 * smooth(.036, .014, sculpt.pouch_field().fn()(p.astype(np.float32))) * smooth(.545, .575, z)
        W = trunk(p) * (1 - k)[:, None]
        W[:, ix('pouch')] = k
        return W
    if rule in ('trunk', 'legs'):
        return globals()[rule](p)
    if rule in ('jacket', 'jacket_front', 'arm.l', 'arm.r'):
        return jacket(p)
    if rule == 'collar':
        T = trunk(p)
        T[:, ix('chest')] += T[:, ix('neck')] * .8
        T[:, ix('neck')] *= .2
        k = .40 * smooth(.120, .200, np.abs(x))
        for s, m in SD:
            T[:, ix('shoulder' + s)] = k * (x * m[0] > 0)
        T[:, ix('chest')] = np.maximum(0, T[:, ix('chest')] - k)
        return T
    if rule in ('hand.l', 'hand.r', 'hand'):
        W = hand(p, '.l', LEFT) if x.mean() > 0 else hand(p, '.r', RIGHT)
        return W
    if rule == 'shorts':
        k = smooth(.318, .215, z)
        lr = smooth(-.022, .022, x)
        W[:, ix('hips')], W[:, ix('upperleg.l')], W[:, ix('upperleg.r')] = 1 - .97 * k, .97 * k * lr, .97 * k * (1 - lr)
        shin = smooth(.185, .135, z) * .55                                                        # (the turn-ups hang round the knee)
        for s in ('.l', '.r'):
            W[:, ix('lowerleg' + s)] = W[:, ix('upperleg' + s)] * shin
            W[:, ix('upperleg' + s)] *= 1 - shin
        return W
    if rule.startswith('fusing'):
        s = rule[-2:]
        m = LEFT if s == '.l' else RIGHT
        k = smooth(.112, .150, z - BOMB[2])
        W[:, ix('fuse' + s)], W[:, ix('bomb' + s)] = k, 1 - k
        return W
    W[:, ix(rule)] = 1
    return W


def hidden(name, p):
    """Skin nobody sees: gone, so it can't poke through."""
    if name == 'legs':
        return p[:, 2] > .200
    if name.startswith('hand'):
        t = (p * (LEFT if p[:, 0].mean() > 0 else RIGHT) - WRIST) @ CUFF
        return t < -.030
    if name == 'head':
        return p[:, 2] < .585
    return None
