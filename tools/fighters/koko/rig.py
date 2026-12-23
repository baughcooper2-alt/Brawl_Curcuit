import numpy as np

from anatomy import *
from forms import by_bone
from sdf import cone

L = lambda n: J[n + '.l']
SHAPES = {'hips': (A(0, 0.01, 0.335), A(0, 0.0, 0.375), 0.085), 'spine': (A(0, 0.0, 0.43), A(0, 0.0, 0.48), 0.085), 'chest': (A(0, 0.005, 0.54), A(0, 0.01, 0.585), 0.085),
          'neck': (A(0, 0.0, 0.635), A(0, -0.01, 0.67), 0.06), 'head': (A(0, -0.02, 0.80), A(0, 0.0, 0.95), 0.12)}
for i in range(11):
    SHAPES['tail.%02d' % (i + 1)] = (TAIL[i], TAIL[i + 1], 0.036)
for s, m in (('.l', A(1, 1, 1)), ('.r', MIRROR)):
    for n, b, r in (('upperarm', 'lowerarm', 0.045), ('lowerarm', 'hand', 0.042), ('upperleg', 'lowerleg', 0.062), ('lowerleg', 'foot', 0.050)):
        SHAPES[n + s] = (L(n) * m, L(b) * m, r)
    SHAPES['upperarm' + s] = ((L('upperarm') + A(0.02, 0, -0.012)) * m, L('lowerarm') * m, 0.045)
    SHAPES['hand' + s] = ((L('hand') + A(0.018, -0.01, -0.024)) * m, (L('hand') + A(0.052, -0.035, -0.066)) * m, 0.040)
    SHAPES['foot' + s] = (A(0.155, 0.05, 0.035) * m, A(0.185, -0.12, 0.030) * m, 0.055)
    S = s.upper()
    for f, r in (('Index', 0.023), ('Middle', 0.024), ('Outer', 0.022), ('Thumb', 0.023)):
        a, b = J[f + 'Curl.L'], J[f + 'Tip.L']
        SHAPES[f + 'Curl' + S] = (a * m, b * m, r)
        SHAPES[f + 'Tip' + S] = (b * m, (b + REST[f + 'Tip.L'][:3, 1] * 0.045) * m, r)
BODY = ['hips', 'spine', 'chest', 'neck'] + [n + s for n in ('upperarm', 'lowerarm', 'upperleg', 'lowerleg') for s in ('.l', '.r')]


def weights(p, names, soft=0.013):
    seat = lambda n, p: 0.6 * np.maximum(0, p[:, 2] - 0.33) if n[:8] == 'upperleg' else 0.0
    return by_bone(p, NAMES, SHAPES, names, soft, seat)


def only(p, name):
    w = np.zeros((len(p), len(NAMES)))
    w[:, NAMES.index(name)] = 1
    return w


def body(p):
    """Trunk and limbs; the tail past its root by its own joints."""
    t = [n for n in SHAPES if n.startswith('tail')]
    w = weights(p, BODY)
    q = np.asarray(p, np.float32)
    k = (q[:, 1] > 0.100) & (np.min([cone(a, b, 0.045, 0.045)(q) for a, b in zip(TAIL, TAIL[1:])], 0) < 0.012)
    if k.any():
        far = np.clip((np.asarray(p)[k, 1] - 0.10) / 0.04, 0, 1)[:, None]
        w[k] = w[k] * (1 - far) + weights(np.asarray(p)[k], t, 0.018) * far
    return w


def hand(p, s):
    S = s.upper()
    return weights(p, ['lowerarm' + s, 'hand' + s] + [f + k + S for f in ('Index', 'Middle', 'Outer', 'Thumb') for k in ('Curl', 'Tip')], 0.008)
