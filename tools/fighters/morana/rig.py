"""Morana's skeleton and skin weights. Her shells are hard and ride one bone each, as an insect's do; only cloth, glove, boots, neck, stalk and wings bend.

What each group is for: docs/morana-motion.md."""
import numpy as np

import clothes
import sculpt
from anatomy import *
from organic import along
from sdf import cone, smooth
from skel import armature, bind  # noqa: F401

BONES = bones()
NAMES = [b[0] for b in BONES]
SEG = {n: (h, t) for n, _, h, t in BONES}
SHARP = {'steel': 32, 'iron': 34, 'green': 30, 'gunsteel': 32, 'rubber': 34, 'stave': 40, 'brass': 40, 'gunbrass': 40, 'dark': 30, 'stalk': 60}      # painters whose parts keep hard edges (degrees)
LEFT, RIGHT = A(1, 1, 1), MIRROR
SD = (('.l', LEFT), ('.r', RIGHT))
ix = NAMES.index


def blank(p):
    return np.zeros((len(p), len(NAMES)))


def only(p, bone):
    W = blank(p)
    W[:, ix(bone)] = 1
    return W


def ribbon(p, names, P, late=.5):
    """Along a line of bones, blended so it bends as one."""
    n = len(names)
    u = np.clip(along(p, np.array(P, float))[0] - late, 0, n - 1)
    i = np.minimum(u.astype(int), n - 1)
    k = smooth(0, 1, u - i)
    ids = np.array([ix(x) for x in names])
    W = blank(p)
    np.add.at(W, (np.arange(len(p)), ids[i]), 1 - k)
    np.add.at(W, (np.arange(len(p)), ids[np.minimum(i + 1, n - 1)]), k)
    return W


def digits(p, lines, shift=.05):
    """Hard joints: each point goes with the joint of the finger it is on. lines: [(bones, points)]."""
    got = [along(p, np.array(P)) for _, P in lines]
    k = np.argmin([g[2] for g in got], 0)
    W = blank(p)
    for i, (names, _) in enumerate(lines):
        on = np.nonzero(k == i)[0]
        j = np.clip((got[i][0][on] - shift).astype(int), 0, len(names) - 1)
        W[on, np.array([ix(n) for n in names])[j]] = 1
    return W


def suit(p):
    """Trunk, sleeves and trousers."""
    x, y, z = np.abs(p[:, 0]), p[:, 1], p[:, 2]
    q = p.astype(np.float32)
    B = blank(p)
    s, c = smooth(.545, .615, z), smooth(.610, .690, z)
    B[:, ix('hips')], B[:, ix('spine')], B[:, ix('chest')] = 1 - s, s * (1 - c), s * c
    # the sleeve: chest, then collarbone, then arm
    d = clothes.trunk(q) - clothes.sleeve(q)
    arm = smooth(-.030, .020, d) * smooth(.080, .125, x) * smooth(.640, .690, z)
    down = (np.stack([x, y, z], 1) - SHOULDER) @ unit(ELBOW - SHOULDER)
    arm = np.maximum(arm, smooth(-.006, .008, d) * smooth(.030, .058, down))                     # (all of it past the armpit, its underside too)
    cap = smooth(-.030, .030, down + .010)
    # the leg: from the hip joint down, softly; the knee
    leg = smooth(.505, .425, z - .22 * np.clip(x - .05, 0, .06) + .10 * np.clip(y, 0, .08))
    lr = smooth(-.018, .018, p[:, 0])
    kn = smooth(.325, .258, z + .25 * (y + .012))
    W = blank(p)
    for sd, m in SD:
        on = (p[:, 0] * m[0] > 0).astype(float)
        half = lr if m[0] > 0 else 1 - lr
        W[:, ix('shoulder' + sd)] = on * arm * (1 - cap)
        W[:, ix('upperarm' + sd)] = on * arm * cap
        W[:, ix('upperleg' + sd)] = leg * half * (1 - kn)
        W[:, ix('lowerleg' + sd)] = leg * half * kn
    return W + B * (1 - W.sum(1, keepdims=True))


def glove(p, s, m):
    q = p * m
    t, back = (q - WRIST) @ ARM, (q - WRIST) @ FORE
    W = only(p, 'hand' + s)
    th = smooth(.0225, .0160, cone(THUMB[0] + (THUMB[1] - THUMB[0]) * .35, THUMB[1] + (THUMB[2] - THUMB[1]) * .1, 0, 0)(q.astype(np.float32))) * smooth(.012, .026, (q - WRIST) @ PALM + (q - WRIST) @ FWD * .6)
    W *= (1 - th)[:, None]
    W[:, ix('thumb1' + s)] = th
    for n in FINGERS:
        k = finger(n)
        w = smooth(-.010, .008, (q - k[0]) @ unit(k[1] - k[0])) * smooth(.020, .014, along(q, np.array(k[:2]))[2]) * .7
        W *= (1 - w)[:, None]
        W[:, ix(f'{n}1' + s)] += w
    a = smooth(.012, -.014, np.minimum(t, back + .004))[:, None]
    return W * (1 - a) + only(p, 'lowerarm' + s) * a


def boot(p, s, m):
    q = p * m
    an = smooth(.072, .112, q[:, 2] + .15 * (q[:, 1] - .05))
    toe = smooth(-.012, .014, (q - BALL) @ TOE_WAY) * (1 - an)
    W = blank(p)
    W[:, ix('lowerleg' + s)], W[:, ix('toes' + s)], W[:, ix('foot' + s)] = an, toe, 1 - an - toe
    return W


def weights(p, rule):
    p = np.asarray(p, float)
    W = _weights(p, rule)
    W[W < .02 * W.max(1, keepdims=True)] = 0
    W[W < np.sort(W, 1)[:, -4][:, None]] = 0
    return W / W.sum(1, keepdims=True)


def _weights(p, rule):
    s = rule[-2:]
    m = dict(SD).get(s)
    if rule in ('hand.l', 'hand.r'):
        return glove(p, s, m)
    if rule == 'neck':
        z = p[:, 2]
        h, c = smooth(.795, .826, z), smooth(.785, .752, z)
        W = blank(p)
        W[:, ix('head')], W[:, ix('chest')], W[:, ix('neck')] = h, (1 - h) * c, (1 - h) * (1 - c)
        return W
    if rule == 'ruff':                                         # (it stands on the overall's neck, and only shivers by itself)
        return only(p, 'ruff') * .75 + only(p, 'chest') * .25
    if rule in NAMES:
        return only(p, rule)
    if rule == 'suit':
        return suit(p)
    if rule.startswith('cuff'):
        return only(p, 'upperarm' + s)
    if rule == 'stalk':
        return ribbon(p, ['hips', 'stalk1', 'stalk2', 'stalk3', 'tank'], [STALK[0] - A(0, .012, 0), *STALK, STALK[-1] + BARREL * .01], .5)
    if rule == 'line':
        return ribbon(p, [f'line.{i:02d}' for i in range(LINE_N)], gas_line())
    if rule == 'antennae':
        W = blank(p)
        for sd, mm in SD:
            on = np.nonzero(p[:, 0] * mm[0] > 0)[0]
            W[on] = digits(p[on] * mm, [([f'ear{i + 1}{sd}' for i in range(4)], [ANTENNA[0], *ANTENNA[2:]])], .02)
        return W
    if rule.startswith('joints'):
        far = np.linalg.norm(p * m - ELBOW2, axis=1) < .02
        W = only(p, 'lowerarm' + s)
        W[far] = only(p[far], 'lowerarm2' + s)
        return W
    if rule.startswith('fingers2'):
        return digits(p * m, [([f'{n}{i + 1}{s}' for i in range(3)], q) for n, q in CLAWS2.items()] + [([f'claw_t{i + 1}{s}' for i in range(2)], THUMB2)])
    if rule.startswith('fingers'):
        return digits(p * m, [([f'{n}{i + 1}{s}' for i in range(3)], finger(n)) for n in FINGERS] + [([f'thumb{i + 1}{s}' for i in range(3)], THUMB)])
    if rule.startswith('boot'):
        return boot(p, s, m)
    if rule.startswith('wing'):
        n = rule[:-2]
        r, t = WINGS[n]
        return ribbon(p * m, [f'{n}{i + 1}{s}' for i in range(3)], [r + (t - r) * i / 3 for i in range(4)])
    raise KeyError(rule)


def hidden(name, p):
    """What nobody sees: gone, so it can't poke through."""
    if name == 'suit':
        return p[:, 2] < .143
    if name.startswith('fore.'):                               # under the gauntlet, under the shackle
        return (WRIST - p * dict(SD)[name[-2:]]) @ FORE < (.050 if name[-1] == 'l' else .012)
    return None
