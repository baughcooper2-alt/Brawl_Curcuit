"""What only Cairn has: a neck that goes in and out of his collar, a shell that is heavier than he is and lands on him a beat late, and a
tail; and the shape of his feet (used by kit/poser.py and kit/motion.py)."""
import os

import numpy as np

from anatomy import *

SCALED = ('neck', 'neck2', 'head', 'shell')                                         # bones whose clips keep place too: they slide
BOOT = [A(x, y, -0.080) for x, y in ((-0.050, 0.095), (0.075, 0.100), (-0.085, 0.030), (0.110, 0.030), (-0.050, -0.055), (0.090, -0.050))]
CAP = [A(x, y, -0.036) for x, y in ((-0.050, -0.055), (0.000, -0.088), (0.060, -0.074), (0.115, -0.010))]
FOOT, PAW = (-0.085, 0.058, 0.080), (-0.012, 0.110, 0.050)                          # heel, ball, height of the joint
STRAPS = [b[0] for b in bones() if b[0].startswith('cloth_')]
PREVIEW = bool(os.environ.get('PREVIEW'))                                           # (the strap ends swing: in the game they do that themselves)


def pose():
    return {'poke': 0.0, 'shell': A(0, 0, 0), 'shell_up': 0.0, 'tail': A(0, 0), 'strap': A(0, 0)}


def key():
    """poke: metres his head is out (+) or drawn into his collar (-); shell: turned on his back; shup: metres it is off his back; tail: up, left."""
    return {'poke': 0.0, 'shell': A(0, 0, 0), 'shup': 0.0, 'tail': A(0, 0)}


def place(k, p):
    p['poke'], p['shell'], p['shell_up'], p['tail'] = k['poke'], k['shell'].copy(), k['shup'], k['tail'].copy()


NECK = [unit(A(0, -0.240, 0.772) - A(0, -0.150, 0.735)), unit(A(0, -0.330, 0.788) - A(0, -0.240, 0.772))]


def neck(p, child):
    """Its turn and its slide are shared out over both joints and the head."""
    from poser import eul
    child('neck', eul(p['neck'] * 0.55), NECK[0] * p['poke'] * 0.40)
    child('neck2', eul(p['neck'] * 0.45), NECK[1] * p['poke'] * 0.60)


def solve(p, child):
    from poser import eul, rx, ry, rz
    child('shell', eul(p['shell']), A(0, 0.35, 0.94) * p['shell_up'])                # (off his back is up and behind)
    for n in NAMES_CRYSTAL:
        child(n, np.eye(3))
    for i, g in enumerate((0.5, 0.8, 1.1)):
        child(f'tail{i + 1}', rx(-p['tail'][0] * g) @ rz(p['tail'][1] * g))
    for n in STRAPS:
        child(n, rx(p['strap'][0]) @ ry(p['strap'][1]))


NAMES_CRYSTAL = [b[0] for b in bones() if b[0].startswith('crystal')]
TAIL_ENDS = [np.asarray(q, float) for q in TAIL[1:]]
TAIL_LOW = (0.034, 0.024, 0.008)                                                    # how thick it is below its middle at each of those


def turned(a, b, most=None):
    """The shortest turn that takes direction a to b, or no more than `most` radians of it."""
    side = np.cross(a, b)
    s, c = np.linalg.norm(side), a @ b
    if s < 1e-8:
        return np.eye(3)
    ang = np.arctan2(s, c) if most is None else min(most, np.arctan2(s, c))
    x, y, z = side / s
    K = np.array([[0, -z, y], [z, 0, -x], [-y, x, 0]])
    return np.eye(3) + np.sin(ang) * K + (1 - np.cos(ang)) * K @ K


def free(p, D, H):
    wrists(D, H)
    tail(D, H)


HANDS = {s: [b[0] for b in bones() if b[0].endswith(s) and b[0].startswith(('hand', 'thumb', 'index', 'middle', 'ring', 'pinky'))] for s in ('.l', '.r')}


def wrists(D, H):
    """The braces are rigid: a hand can't fold back over the end of one. Past 55 degrees it gives less and less, and stops at 75.
    (Not a hand he is leaning on: that one is where the floor has it.)"""
    for s, names in HANDS.items():
        w = H['hand' + s].copy()
        a = w - H['lowerarm' + s]
        a = a / np.linalg.norm(a)
        b = D['hand' + s] @ D['lowerarm' + s].T @ a
        bent = np.degrees(np.arccos(np.clip(a @ b, -1, 1)))
        up = np.clip((w[2] - 0.16) / 0.14, 0, 1)
        if bent <= 55 or up == 0:
            continue
        R = turned(b, a, np.radians(bent - 55 - 20 * (1 - np.exp(-(bent - 55) / 20))) * up)
        for n in names:
            D[n], H[n] = R @ D[n], w + R @ (H[n] - w)


def tail(D, H):
    """It lies on the floor, not through it: a joint that would end under it is laid along it, and the rest follow."""
    turn = np.eye(3)
    at = H['tail1']
    for i, low in enumerate(TAIL_LOW):
        n = f'tail{i + 1}'
        R, H[n] = turn @ D[n], at
        v = R @ (TAIL_ENDS[i] - np.asarray(TAIL[i], float))
        long, z = np.linalg.norm(v), max(v[2], low - at[2])
        if z > v[2] + 1e-6:
            z = min(z, 0.92 * long)
            flat = v[:2] / (np.linalg.norm(v[:2]) or 1.0) if np.linalg.norm(v[:2]) > 0.02 else (D['hips'] @ np.array([0.0, 1.0, 0.0]))[:2]
            w = np.append(flat / (np.linalg.norm(flat) or 1.0) * np.sqrt(long * long - z * z), z)
            bend = turned(v, w)
            R, turn, v = bend @ R, bend @ turn, w
        D[n], at = R, at + v


def leg(p, child, s, v):
    child('gems' + s, np.eye(3))


def scale(p):
    return {}


def spring(x, hz, damp, gain, cap):
    """What rides on x (one value a frame) loosely: how far it is from where x has it. It overshoots, once or twice, and comes to rest."""
    w, dt = 2 * np.pi * hz, 1 / 60
    y = np.zeros(len(x))
    v = 0.0
    for lap in range(3 if abs(x[0] - x[-1]) < 1e-6 else 1):                         # (a loop is let run until it meets itself)
        q = x[0] + (y[-1] if lap else 0.0)
        for i in range(len(x)):
            for _ in range(2):
                v += (w * w * (x[i] - q) - 2 * damp * w * v) * dt / 2
                q += v * dt / 2
            y[i] = q - x[i]
    return cap * np.tanh(gain * y / cap)


def swing(trail, ks, pit, yaw, up, cp, air):
    """The shell is late in everything: it stays where it was, then lands on him and rocks. The tail does the same, looser."""
    roll = np.array([k['lean'][2] + k['sp'][2] + k['ch'][2] + k['turn'][2] for k in ks])
    turn = np.array([k['lean'][1] + k['sp'][1] + k['ch'][1] + k['turn'][1] for k in ks])
    side = np.array([k['hip'][0] for k in ks]) * 100
    sz = spring(up, 3.4, 0.30, 0.0036, 0.028)
    sp, sy, sr = spring(cp, 3.0, 0.38, 0.30, 7), spring(turn, 2.6, 0.45, 0.30, 7), spring(roll + 0.6 * side, 2.6, 0.38, 0.40, 6)
    tp, ty = spring(up, 2.4, 0.25, 2.2, 26) + spring(pit, 2.4, 0.3, 0.4, 16), spring(turn + 2 * side, 2.2, 0.28, 0.9, 24)
    if PREVIEW:
        bp, bs = spring(up, 2.0, 0.22, 1.2, 16) + spring(pit, 2.0, 0.22, -0.5, 14), spring(side * 2 + turn * 0.4, 1.8, 0.20, 0.8, 14)

    def own(f, k, p):
        p['shell'] = p['shell'] + A(sp[f] - 60 * sz[f], sy[f], sr[f])
        p['shell_up'] = max(-0.006, p['shell_up'] + sz[f])
        p['tail'] = p['tail'] + A(tp[f], ty[f])
        if PREVIEW:
            p['strap'] = A(bp[f], bs[f])
    return own
