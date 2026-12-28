"""What only Grudge has: a mohawk that flops, a jacket that swings open, the honey jar on her belt, her wand; and the shape of her paws
(used by kit/poser.py and kit/motion.py)."""
import numpy as np

from anatomy import *

SCALED = ('jar', 'wand', 'drip')                                                    # bones whose clips keep size and place too
BOOT = [A(x, y, -0.062) for x in (-0.050, 0.055) for y in (0.070, 0.0, -0.070)]
CAP = [A(x, y, z) for x, y, z in ((-0.055, -0.055, -0.026), (0.065, -0.030, -0.026), (0.0, -0.075, -0.026), (-0.02, -0.125, -0.020), (0.03, -0.120, -0.020), (0.0, -0.07, 0.03))]
FOOT, PAW = (-0.068, 0.084, 0.064), (-0.012, 0.096, 0.050)                          # heel, ball, height of the joint


def pose():
    return {'hair': np.zeros((3, 2)), 'flap': np.zeros(2), 'jar': np.zeros(2), 'belt': 1.0, 'wand': 1.0, 'wand_turn': 0.0, 'drip': 1.0}


def key():
    """wand 0: it's in her hand, not the jar (the game draws that one); swirl: degrees it stirs; belt 0: so is the jar."""
    return {'hair': A(0, 0), 'open': 0.0, 'belt': 1.0, 'wand': 1.0, 'swirl': 0.0}


def place(k, p):
    p['belt'], p['wand'], p['wand_turn'] = k['belt'], k['wand'], k['swirl']


def solve(p, child):
    from poser import eul, rx, ry
    for i in range(3):
        child(f'hair{i + 1}', eul((p['hair'][i][0], 0, p['hair'][i][1])))
    child('jar', rx(p['jar'][0]) @ ry(p['jar'][1]))
    a = np.radians(p['wand_turn'])
    child('wand', rx(12 * np.sin(a)) @ ry(12 * np.cos(a)) if p['wand_turn'] else np.eye(3))
    child('drip', rx(-0.7 * p['jar'][0]) @ ry(-0.7 * p['jar'][1]))
    for s, m, i in (('.l', 1, 0), ('.r', -1, 1)):
        child('flap' + s, ry(-p['flap'][i] * m) @ rx(-0.35 * p['flap'][i]))


def leg(p, child, s, v):
    if s == '.l':                                       # the jar rides up off a raised thigh
        flex = np.degrees(np.arctan2(-v[1], -v[2]))
        p['jar_up'] = max(0, flex - 55)


def scale(p):
    return {'wand': A(1, 1, 1) * max(0.01, p['wand']), 'jar': A(1, 1, 1) * max(0.01, p['belt']), 'drip': A(1, 1, p['drip'])}


def swing(trail, ks, pit, yaw, up, cp, air):
    hd = np.array([k['hd'][0] + k['turn'][0] for k in ks])
    hy = np.array([k['hd'][2] + 0.6 * k['hd'][1] + k['turn'][1] for k in ks])
    h = trail(hd, 3, -1.1, 42) + trail(up, 3, 4.0, 26)
    hs = trail(hy, 3, 0.8, 30)
    fl = np.abs(trail(yaw, 3, 0.8, 34)) + trail(up, 4, 5.0, 34) + trail(cp, 3, 0.5, 20)
    jp, jy = trail(cp, 3, -0.7, 26) + trail(up, 3, 3.0, 20), trail(yaw, 3, 0.7, 26)

    def own(f, k, p):
        p['hair'] = np.array([[k['hair'][0] + h[f] * g, k['hair'][1] + hs[f] * g] for g in (0.75, 1.0, 1.15)])
        o = k['open'] + fl[f]
        p['flap'] = np.clip(A(o, o), -6, 46)
        p['jar'] = A(jp[f], jy[f])
    return own


def on_floor(P):
    """The points that keep her out of the floor: all of her but the claws of her hands (they dig in)."""
    u = (np.abs(P[:, :1]) * A(1, 0, 0) + P * A(0, 1, 1) - WRIST) @ ARM
    return ~((np.abs(P[:, 0]) > 0.33) & (u > 0.185 * HAND_K))
