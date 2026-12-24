"""What only Kroakus has: his cloth, his weapons (worn, and drawn into his hands); and the shape of his feet (used by kit/poser.py
and kit/motion.py). The clips only move cloth out of his legs' way: its swing and flutter are the game's (FighterView.Cloth.cs)."""
import numpy as np

from anatomy import *

SCALED = ('crescent', 'kunai', 'knife.l', 'knife.r')          # (his weapons: clips carry them from where he wears them into his hands)
BOOT = [A(x, y, -0.072) for x in (-0.030, 0.030) for y in (0.040, 0.0, -0.060)]
CAP = [A(x, y, -0.026) for x, y in ((-0.052, -0.060), (0.010, -0.084), (0.074, -0.044), (0.0, 0.0))]
FOOT, PAW = (-0.040, 0.072, 0.072), (-0.012, 0.096, 0.050)                          # heel, ball, height of the joint
LOOSE = [b[0] for b in bones() if b[0].startswith('cloth_')]


# where each weapon is: 0 worn, 1 in the hand. kl, kr: the knives (rl, rr 1: held the other way up, blade out of the little finger's side);
# ku: the kunai in his right hand; cr: the crescent in his right hand, by the rim of its ring (cb 1: balanced on his fingertips instead);
# cs: degrees it's turned about its middle, wherever it is; kv, cv 0: not there (thrown: the game draws it).
KEYS = dict(kl=0.0, kr=0.0, rl=0.0, rr=0.0, ku=0.0, cr=0.0, cb=0.0, cs=0.0, kv=1.0, cv=1.0)


def pose():
    return dict(KEYS)


def key():
    return dict(KEYS)


def place(k, p):
    p.update({n: k[n] for n in KEYS})


def _frame(d, o):
    d = unit(d)
    o = unit(o - d * (o @ d))
    return np.stack([d, o, np.cross(d, o)], 1)


def _worn():
    """Each weapon as he wears it: (bone's place, its grip, which way it points, which way its flat looks)."""
    import sculpt
    out = {}
    for s, m in (('.l', A(1, 1, 1)), ('.r', MIRROR)):
        g, d, o = sculpt.knife_frame(m)
        out['knife' + s] = (A(0.108, -0.128, 0.512) * m, g - d * 0.046, d, o)
    g, d, o = sculpt.KUNAI
    out['kunai'] = (A(0.166, 0.040, 0.530), g - d * 0.026, d, o)
    n, u = sculpt.to_back(np.array([[0, 1.0, 0], [0, 0, 1.0]])) - CRESCENT
    out['crescent'] = (CRESCENT, CRESCENT, u, n)
    return out


WORN = None


def carry(p, D, H):
    """The weapons, once his hands are where they're going (kit/poser.py)."""
    from poser import about, toward
    global WORN
    WORN = WORN or _worn()
    for n, s, k in (('knife.l', '.l', p['kl']), ('knife.r', '.r', p['kr']), ('kunai', '.r', p['ku']), ('crescent', '.r', p['cr'])):
        bone, grip, d, o = WORN[n]
        m = A(1, 1, 1) if s == '.l' else MIRROR
        R = D[n]
        if n == 'crescent' and p['cs']:
            R = R @ about(o, p['cs'])
        if k > 0:
            hand, slot = D['hand' + s], H['handslot' + s]
            if n == 'crescent':
                spin = about(o, p['cs'])
                rim = hand @ _frame(ARM * m, PALM * m) @ _frame(d, o).T @ spin
                top = hand @ _frame(PALM * m, ARM * m) @ _frame(d, o).T @ spin
                want = toward(rim, top, p['cb'])
                at = slot + hand @ (ARM * m) * (0.079 + 0.021 * p['cb'])
            else:
                f = -1 if p.get('r' + s[1], 0) > 0.5 and n != 'kunai' else 1
                want = hand @ _frame(FWD * m * f, PALM * m) @ _frame(d, o).T
                at = slot
            R = toward(R, want, k)
            H[n] = (H[n] + D[n] @ (grip - bone)) * (1 - k) + at * k - R @ (grip - bone)
        D[n] = R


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
    child('sheath' + s, rx(-0.80 * up) @ ry(-0.35 * np.clip(out, 0, 40) * m))
    child('knife' + s, np.eye(3))
    turn = {'front': rx(-0.86 * up), 'side': rx(-0.45 * up + 0.35 * back) @ ry(-(0.55 * np.clip(out, 0, 50) + 0.10 * up) * m), 'back': rx(0.75 * back)}
    for n in LOOSE:
        a, i = n.split('.')
        if a.startswith('cloth_skirt') and a.endswith(s.replace('.', '_')):
            child(n, turn[a.split('_')[2]] if i == '00' else np.eye(3))
        elif s == '.r' and not a.startswith('cloth_skirt'):
            f = max(0.0, max(p['_thigh'].values()) - 20)
            child(n, rx(-0.55 * f) if i == '00' and 'sash' in a else np.eye(3))


def scale(p):
    return {n: (max(1e-3, p[v]),) * 3 for n, v in (('crescent', 'cv'), ('kunai', 'kv'))}


def swing(trail, ks, pit, yaw, up, cp, air):
    return lambda f, k, p: None


def on_floor(P):
    """What the floor holds up: him, not the crescent or anything loose."""
    return np.ones(len(P), bool)
