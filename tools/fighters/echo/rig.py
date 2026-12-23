import numpy as np

from anatomy import *
from forms import by_bone

SHAPES = {'hips': (A(0, -.13, .56), A(0, -.13, .66), .13), 'spine': (A(0, -.13, .74), A(0, -.13, .80), .13), 'chest': (A(0, -.13, .88), A(0, -.13, 1.0), .13),
          'head': (A(0, -.13, 1.18), A(0, -.13, 1.30), .13)}
for s, m in (('.l', A(1, 1, 1)), ('.r', MIRROR)):
    SHAPES['upperarm' + s] = ((SH + A(.02, 0, -.014)) * m, EL * m, .050)
    SHAPES['lowerarm' + s] = (EL * m, WR * m, .060)
    SHAPES['upperleg' + s] = ((HIP + A(.01, 0, -.04)) * m, KNEE * m, .11)
    SHAPES['lowerleg' + s] = (KNEE * m, ANK * m, .070)
    SHAPES['foot' + s] = (A(.215, -.05, .06) * m, A(.250, -.20, .05) * m, .075)
    SHAPES['toes' + s] = (A(.275, -.29, .04) * m, A(.31, -.40, .04) * m, .070)


def weights(p, names, soft=0.02):
    return by_bone(p, NAMES, SHAPES, names, soft)


def only(p, name):
    w = np.zeros((len(p), len(NAMES)))
    w[:, NAMES.index(name)] = 1
    return w


def blend(p, a, b, t):
    """Bone a to bone b as t goes 0..1."""
    t = np.clip(np.asarray(t, float), 0, 1)
    t = t * t * (3 - 2 * t)
    w = np.zeros((len(p), len(NAMES)))
    w[:, NAMES.index(a)] = 1 - t
    w[:, NAMES.index(b)] += t
    return w


def trunk(p):
    return weights(p, ['hips', 'spine', 'chest'], .03)


def legs(p):
    p = np.asarray(p, float)
    w = weights(p, ['hips'] + [n + s for n in ('upperleg', 'lowerleg') for s in ('.l', '.r')], .025)
    up = np.clip((p[:, 2] - .55) / .12, 0, 1)[:, None]                          # the waistband stays on his hips
    return w * (1 - up) + only(p, 'hips') * up


def skirt(p):
    """It hangs from his hips and is pushed by his thighs."""
    p = np.asarray(p, float)
    k = np.clip((.690 - p[:, 2]) / .20, 0, 1) * .75
    side = np.clip(p[:, 0] / .16 * .5 + .5, 0, 1)
    side = side * side * (3 - 2 * side)
    return only(p, 'hips') * (1 - k)[:, None] + only(p, 'upperleg.l') * (k * side)[:, None] + only(p, 'upperleg.r') * (k * (1 - side))[:, None]


def wing(p, s):
    p = np.asarray(p, float) * (A(1, 1, 1) if s == '.l' else MIRROR)
    w = blend(p, 'wing' + s, 'wingtip' + s, (p[:, 0] - .330) / .14)
    r = np.clip(1 - np.linalg.norm(p - J['wing.l'], axis=1) / .13, 0, 1)[:, None] * .6
    return w * (1 - r) + only(p, 'chest') * r
