"""Which joints move what: each point follows the nearest bones' shapes, blended over a set distance."""
import numpy as np

from anatomy import *
from sdf import cone

L = lambda n: J[n + '.l']
HAND = L('hand') + (REST['hand.l'][:3, 1]) * 0.09
SHAPES = {'hips': (A(0, 0.03, 0.262), A(0, 0.02, 0.31), 0.10), 'spine': (A(0, 0.01, 0.375), A(0, 0.01, 0.42), 0.105), 'chest': (A(0, 0.02, 0.50), A(0, 0.03, 0.56), 0.15),
          'head': (A(0, -0.03, 0.62), A(0, -0.005, 0.72), 0.115)}
for s, m in (('.l', A(1, 1, 1)), ('.r', MIRROR)):
    SHAPES['upperarm' + s] = ((L('upperarm') + A(0.03, 0, -0.01)) * m, L('lowerarm') * m, 0.085)
    SHAPES['lowerarm' + s] = ((L('lowerarm') + A(0.008, 0, -0.03)) * m, L('hand') * m, 0.10)
    SHAPES['hand' + s] = ((L('hand') + REST['hand.l'][:3, 1] * 0.05) * m, HAND * m, 0.07)
    SHAPES['upperleg' + s] = (L('upperleg') * m, L('lowerleg') * m, 0.062)
    SHAPES['lowerleg' + s] = (L('lowerleg') * m, L('foot') * m, 0.052)
    SHAPES['foot' + s] = (A(0.115, 0.05, 0.03) * m, A(0.13, -0.15, 0.03) * m, 0.05)


def weights(p, names, soft=0.014):
    p = np.asarray(p, float)
    d = np.full((len(p), len(NAMES)), 9.0)
    for n in names:
        a, b, r = SHAPES[n]
        k = NAMES.index(n)
        d[:, k] = cone(a, b, r, r)(p.astype(np.float32))
        if n[-2:] in ('.l', '.r'):
            d[:, k] += 4 * np.maximum(0, (-1 if n.endswith('.l') else 1) * p[:, 0])
        if n[:8] == 'upperleg':                      # the seat stays with the hips
            d[:, k] += 0.6 * np.maximum(0, p[:, 2] - 0.25)
    w = np.exp(-np.minimum(60, (d - d.min(1, keepdims=True)) / soft))
    return w / w.sum(1, keepdims=True)


def only(p, name):
    w = np.zeros((len(p), len(NAMES)))
    w[:, NAMES.index(name)] = 1
    return w


SIDES = ('.l', '.r')
BODY = ['hips', 'spine', 'chest'] + [n + s for n in ('upperarm', 'lowerarm', 'upperleg', 'lowerleg') for s in SIDES]
