"""Koko's joints for his 2026-12-23 picture: the pack's two arms on ball joints high and wide behind his ears, a blaster fixed to
the end of each (they were in his hands), and a wrench on his belt that comes off.

    python reskeleton.py <duddud.glb> <koko_rig.glb>"""
import os
import sys

import numpy as np

sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', 'kit'))
from rerig import rerig  # noqa: E402

BASE, BALL, WRIST, GUN = (.122, .172, .665), (.262, .172, 1.000), (.322, .000, .985), (.336, -.050, .972)
MUZZLE = tuple(g + .244 * f for g, f in zip(GUN, (.27, -.96, .07)))
move, point = {}, {}
# the tail: shorter, its joints closer together toward the tip, so that it can curl up in a spiral
OLD = np.array([(0, .071, .375), (-.002, .186, .347), (-.039, .320, .299), (-.081, .448, .276), (-.142, .570, .293), (-.212, .679, .350), (-.263, .757, .443), (-.287, .791, .556), (-.222, .753, .650), (-.194, .687, .662), (-.165, .636, .614), (-.150, .600, .575)])
LEN = np.array([.105, .100, .092, .084, .075, .068, .062, .056, .052, .048, .048])
_d = np.concatenate([[0], np.cumsum(np.linalg.norm(np.diff(OLD, axis=0), axis=1))])
_at = lambda s: np.array([np.interp(s, _d / _d[-1], OLD[:, i]) for i in range(3)])
_s, P = np.concatenate([[0], np.cumsum(LEN)]) / LEN.sum(), [OLD[0]]
for i, n in enumerate(LEN):
    u = _at(_s[i + 1]) - _at(_s[i])
    P.append(P[-1] + u / np.linalg.norm(u) * n)
for i in range(11):
    move['tail.%02d' % (i + 1)], point['tail.%02d' % (i + 1)] = tuple(P[i]), tuple(P[i + 1])
for m, s, S in ((1, '.l', '.L'), (-1, '.r', '.R')):
    f = lambda p: (p[0] * m, p[1], p[2])
    move.update({'ServoUpper' + S: f(BASE), 'ServoLower' + S: f(BALL), 'ServoWrist' + S: f(WRIST), 'Claw' + S: f(GUN), 'JawIn' + S: f(GUN), 'JawOut' + S: f(GUN),
                 'gun' + s: f(GUN), 'muzzle' + s: f(MUZZLE)})
    point.update({'ServoUpper' + S: f(BALL), 'ServoLower' + S: f(WRIST)})
rerig(sys.argv[1], sys.argv[2], move=move, point=point, parent={'gun.l': 'Claw.L', 'gun.r': 'Claw.R'}, add={'wrench': ('hips', (-.082, -.128, .400))})
