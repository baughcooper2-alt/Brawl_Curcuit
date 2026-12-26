import numpy as np

from anatomy import *
from forms import by_bone

SHAPES = {'hips': (A(0, -.13, .30), A(0, -.13, .35), .14), 'spine': (A(0, -.13, .39), A(0, -.13, .42), .14), 'chest': (A(0, -.13, .465), A(0, -.13, .53), .14),
          'head': (A(0, -.13, .64), A(0, -.13, .70), .14)}
for s, m in (('.l', A(1, 1, 1)), ('.r', MIRROR)):
    SHAPES['upperarm' + s] = ((SH + A(.02, 0, -.014)) * m, EL * m, .054)
    SHAPES['lowerarm' + s] = (EL * m, WR * m, .064)
    SHAPES['upperleg' + s] = ((HIP + A(.01, 0, -.02)) * m, KNEE * m, .095)
    SHAPES['lowerleg' + s] = (KNEE * m, ANK * m, .072)
    SHAPES['foot' + s] = (A(.176, -.08, .05) * m, A(.210, -.195, .04) * m, .080)
    SHAPES['toes' + s] = (A(.235, -.275, .035) * m, A(.265, -.38, .035) * m, .075)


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
    up = np.clip((p[:, 2] - .30) / .07, 0, 1)[:, None]                          # the waistband stays on his hips
    return w * (1 - up) + only(p, 'hips') * up


def skirt(p):
    """It hangs from his hips and is pushed by his thighs."""
    p = np.asarray(p, float)
    k = np.clip((.345 - p[:, 2]) / .16, 0, 1) * .75
    side = np.clip(p[:, 0] / .16 * .5 + .5, 0, 1)
    side = side * side * (3 - 2 * side)
    return only(p, 'hips') * (1 - k)[:, None] + only(p, 'upperleg.l') * (k * side)[:, None] + only(p, 'upperleg.r') * (k * (1 - side))[:, None]


def wing(p, s):
    p = np.asarray(p, float) * (A(1, 1, 1) if s == '.l' else MIRROR)
    w = blend(p, 'wing' + s, 'wingtip' + s, (p[:, 0] - .390) / .14)
    r = np.clip(1 - np.linalg.norm(p - J['wing.l'], axis=1) / .12, 0, 1)[:, None] * .6
    return w * (1 - r) + only(p, 'chest') * r
