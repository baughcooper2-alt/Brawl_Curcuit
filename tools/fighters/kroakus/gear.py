"""What only Kroakus has: his cloth, his knives, the chained kunai and the crescent; and the shape of his feet (used by kit/poser.py
and kit/motion.py). The clips only move cloth out of his legs' way: its swing and flutter are the game's (FighterView.Cloth.cs)."""
import numpy as np

from anatomy import *

SCALED = ()
BOOT = [A(x, y, -0.072) for x in (-0.030, 0.030) for y in (0.040, 0.0, -0.060)]
CAP = [A(x, y, -0.026) for x, y in ((-0.052, -0.060), (0.010, -0.084), (0.074, -0.044), (0.0, 0.0))]
FOOT, PAW = (-0.040, 0.072, 0.072), (-0.012, 0.096, 0.050)                          # heel, ball, height of the joint
LOOSE = [b[0] for b in bones() if b[0].startswith('cloth_')]


def pose():
    return {}


def key():
    return {}


def place(k, p):
    pass


def solve(p, child):
    child('crescent', np.eye(3))
    child('kunai', np.eye(3))
    p['_thigh'] = {}


def leg(p, child, s, v):
    """Knives and skirt ride up off a raised thigh, and the tail of his tunic off one that goes back."""
    from poser import rx, ry
    m = 1 if s == '.l' else -1
    flex, out = np.degrees(np.arctan2(-v[1], -v[2])) - 5, np.degrees(np.arctan2(v[0], -v[2])) - 17
    p['_thigh'][s] = flex
    up, back = np.clip(flex - 8, 0, 95), np.clip(-flex - 4, 0, 70)
    child('knife' + s, rx(-0.80 * up) @ ry(-0.35 * np.clip(out, 0, 40) * m))
    turn = {'front': rx(-0.86 * up), 'side': rx(-0.45 * up + 0.35 * back) @ ry(-(0.55 * np.clip(out, 0, 50) + 0.10 * up) * m), 'back': rx(0.75 * back)}
    for n in LOOSE:
        a, i = n.split('.')
        if a.startswith('cloth_skirt') and a.endswith(s.replace('.', '_')):
            child(n, turn[a.split('_')[2]] if i == '00' else np.eye(3))
        elif s == '.r' and not a.startswith('cloth_skirt'):
            f = max(0.0, max(p['_thigh'].values()) - 20)
            child(n, rx(-0.55 * f) if i == '00' and 'sash' in a else np.eye(3))


def scale(p):
    return {}


def swing(trail, ks, pit, yaw, up, cp, air):
    return lambda f, k, p: None


def on_floor(P):
    return np.abs(P[:, 0]) > -1
