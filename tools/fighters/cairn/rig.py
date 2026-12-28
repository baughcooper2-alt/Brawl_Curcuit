"""Cairn's skeleton and skin weights: each vertex follows the nearest bones of the few its part may use; hard things ride one bone."""
import numpy as np

import sculpt
from anatomy import *
from sdf import cone, smooth
from skel import armature, bind  # noqa: F401

BONES = bones()
NAMES = [b[0] for b in BONES]
SEG = {n: (h, t) for n, _, h, t in BONES}
SHARP = {'crystal': 6, 'gem': 6, 'stud': 28}          # painters whose parts keep hard edges (degrees)


def _shapes():
    s = {'hips': (A(-.05, 0, .330), A(.05, 0, .380), .200), 'spine': (A(0, -.03, .450), A(0, -.03, .500), .230), 'chest': (A(-.06, -.08, .590), A(.06, -.08, .670), .200),
         'neck': (NECK_[0], NECK_[1], .118), 'neck2': (NECK_[1], NECK_[2], .112), 'head': (A(0, -.400, .760), A(0, -.400, .830), .115)}
    for i in range(3):
        s[f'tail{i + 1}'] = (TAIL[i], TAIL[i + 1], (.052, .040, .020)[i])
    for sd, m in (('.l', A(1, 1, 1)), ('.r', MIRROR)):
        for n, r in (('shoulder', .090), ('upperarm', .080), ('lowerarm', .082), ('upperleg', .108), ('lowerleg', .096), ('foot', .080), ('toes', .060)):
            s[n + sd] = (*SEG[n + sd], r)
        s['shoulder' + sd] = (A(.120, -.070, .690) * m, A(.215, -.090, .690) * m, .090)
        s['hand' + sd] = ((WRIST + ARM * .012) * m, (WRIST + ARM * .070) * m, .072)
        for f in FINGERS:
            for k in '12':
                s[f + k + sd] = (*SEG[f + k + sd], FINGERS[f][2] * 1.02)
        s['thumb1' + sd] = (*SEG['thumb1' + sd], .037)
        s['thumb2' + sd] = (*SEG['thumb2' + sd], .033)
    return s


NECK_ = (A(0, -.150, .728), A(0, -.240, .762), A(0, -.330, .786))
SHAPES = _shapes()
both = lambda *n: [x + s for x in n for s in ('.l', '.r')]
HANDS = [f + k for f in FINGERS for k in '12'] + ['thumb1', 'thumb2']
RULES = {'arms': ['chest', 'spine'] + both('shoulder', 'upperarm', 'lowerarm', 'hand', *HANDS), 'legs': ['hips'] + both('upperleg', 'lowerleg', 'foot', 'toes'),
         'shorts': ['hips'] + both('upperleg'), 'tail': ['tail1', 'tail2', 'tail3']}
SOFT = {'hips': .030, 'spine': .030, 'chest': .026, 'neck': .024, 'neck2': .024}
SOFT.update({n: .008 for n in both(*HANDS)})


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
    if rule in STRIPS:
        return strip(p, rule)
    if rule == 'head':                                       # the skull is stiff; the neck folds in behind it
        t = (p - NECK_[0]) @ unit(NECK_[2] - NECK_[0])
        h = smooth(.128, .185, t)
        n2 = smooth(.050, .125, t)
        c = smooth(.040, -.020, t)
        W[:, ix('head')], W[:, ix('neck2')], W[:, ix('neck')], W[:, ix('chest')] = h, (1 - h) * n2, (1 - h) * (1 - n2) * (1 - c), (1 - h) * (1 - n2) * c
        return W
    if rule in NAMES:
        W[:, ix(rule)] = 1
        return W
    if rule == 'nails':                                      # each nail whole on its own finger or toe
        for s, m in (('.l', A(1, 1, 1)), ('.r', MIRROR)):
            on = (p[:, 0] * m[0] > 0)
            hand = on & (p[:, 2] > .10)
            W[on & ~hand, ix('toes' + s)] = 1
            tips = [(f + '2', finger(f)[2]) for f in FINGERS] + [('thumb2', THUMB[2])]
            d = np.stack([np.linalg.norm(p - t * m, axis=1) for _, t in tips])
            for i, (n, _) in enumerate(tips):
                W[hand & (d.argmin(0) == i), ix(n + s)] = 1
        return W
    names = list(RULES[rule])
    d = np.full((len(p), len(NAMES)), 9.0)
    for n in names:
        a, b, r = SHAPES[n]
        i = ix(n)
        d[:, i] = cone(a, b, r, r)(p.astype(np.float32))
        if n[-2:] in ('.l', '.r'):
            d[:, i] += 4 * np.maximum(0, (-1 if n[-1] == 'l' else 1) * p[:, 0] - .004)
    soft = np.array([SOFT.get(n, .016) for n in NAMES])
    if rule == 'arms':                                       # his flanks stay with the trunk, however near the hanging arm is
        side = smooth(.020, .006, sculpt.form(p.astype(np.float32))) * smooth(.625, .565, p[:, 2])
        for n in names[2:]:
            d[:, ix(n)] += .5 * side
    W = np.exp(-np.minimum(60, (d - d.min(1, keepdims=True)) / soft))
    if rule == 'shorts':                                     # their legs hang on the thighs, the seat stays put
        W[:, ix('hips')] *= smooth(.225, .340, p[:, 2]) * .95 + .05
        k = .75 * smooth(.262, .186, p[:, 2])                # (the torn hems reach the knee: they go with the shin when it folds)
        for s in ('.l', '.r'):
            W[:, ix('lowerleg' + s)] += W[:, ix('upperleg' + s)] * k
            W[:, ix('upperleg' + s)] *= 1 - k
    if rule == 'legs':                                       # below the ankle folds it is all foot, heel too
        k = 1 - smooth(.072, .116, p[:, 2])
        for s in ('.l', '.r'):
            W[:, ix('foot' + s)] += W[:, ix('lowerleg' + s)] * k
            W[:, ix('lowerleg' + s)] *= 1 - k
    W[W < .02 * W.max(1, keepdims=True)] = 0
    W[W < np.sort(W, 1)[:, -4][:, None]] = 0
    return W / W.sum(1, keepdims=True)


def hidden(name, p):
    """Skin nobody sees: gone, so it can't poke through."""
    q = p.astype(np.float32)
    if name == 'arms':                                       # his trunk under the chest plate; the wrists inside the braces
        t, r, _ = sculpt.brace_at(p * np.where(p[:, :1] < 0, MIRROR, A(1, 1, 1)))
        in_brace = (np.abs(t) < .036) & (r < .100) & (np.abs(p[:, 0]) > .25)
        under = (sculpt.form(q) < .010) & (p[:, 1] < -.12) & (sculpt.plate(p)['rim'] > .022) & (np.abs(p[:, 0]) < .19) & (p[:, 2] < .645)
        round_ = np.arctan2(np.abs(p[:, 0]), -(p[:, 1] + .045))
        flank = (sculpt.form(q) < .003) & (round_ > 1.04) & (p[:, 2] < .528) & (p[:, 1] < .10)                  # (inside the plates down his sides)
        return in_brace | under | flank
    if name == 'legs':
        return (p[:, 2] > .285) & (sculpt.shorts_fn(q) < -.004)
    if name == 'plastron':
        return p[:, 2] < .312
    return None
