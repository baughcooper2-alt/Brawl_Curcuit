import numpy as np

from anatomy import *
from forms import by_bone
from sdf import cone

L = lambda n: J[n + '.l']
SHAPES = {'hips': (A(0, 0.0, 0.330), A(0, 0.0, 0.370), 0.160), 'spine': (A(0, 0.0, 0.430), A(0, 0.0, 0.475), 0.170), 'chest': (A(0, 0.005, 0.540), A(0, 0.005, 0.580), 0.170),
          'neck': (A(0, 0.0, 0.640), A(0, -0.01, 0.680), 0.10), 'head': (A(0, -0.02, 0.86), A(0, 0.0, 1.05), 0.20)}
for i in range(11):
    SHAPES['tail.%02d' % (i + 1)] = (TAIL[i], TAIL[i + 1], 0.046)
for s, m in (('.l', A(1, 1, 1)), ('.r', MIRROR)):
    for n, b, r in (('upperarm', 'lowerarm', 0.066), ('lowerarm', 'hand', 0.060), ('upperleg', 'lowerleg', 0.088), ('lowerleg', 'foot', 0.068)):
        SHAPES[n + s] = (L(n) * m, L(b) * m, r)
    SHAPES['upperarm' + s] = ((L('upperarm') + A(0.045, 0, -0.030)) * m, L('lowerarm') * m, 0.066)
    SHAPES['hand' + s] = ((L('hand') + A(0.022, -0.012, -0.030)) * m, (L('hand') + A(0.065, -0.044, -0.082)) * m, 0.050)
    SHAPES['foot' + s] = (A(0.208, 0.05, 0.040) * m, A(0.245, -0.15, 0.034) * m, 0.068)
    S = s.upper()
    for f, r in (('Index', 0.029), ('Middle', 0.030), ('Outer', 0.0275), ('Thumb', 0.029)):
        a, b = J[f + 'Curl.L'], J[f + 'Tip.L']
        SHAPES[f + 'Curl' + S] = (a * m, b * m, r)
        SHAPES[f + 'Tip' + S] = (b * m, (b + REST[f + 'Tip.L'][:3, 1] * 0.056) * m, r)
BODY = ['hips', 'spine', 'chest', 'neck'] + [n + s for n in ('upperarm', 'lowerarm', 'upperleg', 'lowerleg') for s in ('.l', '.r')]


def weights(p, names, soft=0.018):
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
    k = (q[:, 1] > 0.175) & (np.min([cone(a, b, 0.058, 0.058)(q) for a, b in zip(TAIL, TAIL[1:])], 0) < 0.012)
    if k.any():
        far = np.clip((np.asarray(p)[k, 1] - 0.175) / 0.05, 0, 1)[:, None]
        w[k] = w[k] * (1 - far) + weights(np.asarray(p)[k], t, 0.018) * far
    return w


def hand(p, s):
    S = s.upper()
    return weights(p, ['lowerarm' + s, 'hand' + s] + [f + k + S for f in ('Index', 'Middle', 'Outer', 'Thumb') for k in ('Curl', 'Tip')], 0.010)
