"""What only Kaiser has: his tail, pouches, baton and goggles, and the shape of his boots (used by kit/poser.py and kit/motion.py)."""
import numpy as np

from anatomy import *

SCALED = ('baton', 'goggles', 'goggle_beam', 'pouch_1', 'pouch_2', 'pouch_3')      # bones whose clips keep size and place too
BOOT = [A(x, y, -0.070) for x in (-0.045, 0.045) for y in (0.082, 0.0, -0.085)]
CAP = [A(x, y, z) for x, y, z in ((-0.050, -0.070, -0.030), (0.050, -0.070, -0.030), (0, -0.098, -0.028), (0, -0.092, 0.024), (-0.05, -0.05, 0.02), (0.05, -0.05, 0.02))]
FOOT, PAW = (-0.078, 0.087, 0.070), (-0.012, 0.086, 0.048)                          # heel, ball, height of the joint


def pose():
    return {'tail': np.zeros((4, 2)), 'pouch': np.zeros(4), 'baton': 0.0, 'press': 0.0, 'recon': 0.0, 'beam': A(1, 1, 1), 'beam_r': A(0, 0, 0)}


def key():
    return {'tail': A(8, 0), 'wag': 0.0, 'baton': 1.0}


def place(k, p):
    p['baton_on'] = k['baton']


def solve(p, child):
    from poser import eul, rx
    r = p['recon']
    child('goggles', rx(5 * r), A(0, 0.018, -0.070) * r + A(0, -0.020, 0) * np.sin(np.pi * np.clip(r, 0, 1)))
    child('goggle_beam', eul(p['beam_r']))
    for i in (1, 2, 3):
        child(f'pouch_{i}', rx(p['pouch'][i - 1]), A(0, p['press'], 0))
    for i in range(4):
        child(f'tail{i + 1}', eul((p['tail'][i][0], p['tail'][i][1], 0)))


def leg(p, child, s, v):
    """What hangs at his hips swings out of a raised thigh's way (v: the thigh's direction, as a left leg's)."""
    from poser import rx, ry
    flex, abd = np.degrees(np.arctan2(-v[1], -v[2])), np.degrees(np.arcsin(np.clip(v[0], -1, 1)))
    out = min(48, 0.42 * max(0, flex - 40) + 0.75 * max(0, abd - 14))
    if s == '.l':
        child('baton', ry(-out) @ rx(p['baton']))
    else:
        child('pouch_hip', ry(p['pouch'][3] + out))


def scale(p):
    big = 1 + 0.22 * p['recon']                         # (worn, the goggles are a little bigger, to cover his eyes from the side too)
    return {'baton': A(1, 1, 1) * max(0.01, p.get('baton_on', 1.0)), 'goggles': A(big, big, big), 'goggle_beam': np.maximum(0.01, p['beam'] * p['recon'] * 100) / big}


def swing(trail, ks, pit, yaw, up, cp, air):
    tp = trail(pit, 4, -0.55, 45) + trail(up, 3, 5.0, 40)
    ty = trail(yaw, 4, 0.55, 40)
    pp = trail(cp, 3, -0.9, 26) + trail(up, 3, 4.0, 24)

    def own(f, k, p):
        w = k['wag'] * np.sin(2 * np.pi * f / 9.0)
        p['tail'] = np.array([[k['tail'][0] * (0.55 if i == 0 else 0.25) + tp[f] * (0.25 + 0.1 * i), k['tail'][1] * 0.3 + (ty[f] + w) * (0.35 + 0.1 * i)] for i in range(4)])
        p['pouch'] = np.minimum(4, A(pp[f], pp[f] * 0.8, pp[f] * 1.1, pp[f] * 0.6)) if not air else A(pp[f], pp[f] * .8, pp[f], pp[f] * .5)
    return own
