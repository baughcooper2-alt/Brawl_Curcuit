"""Koko's joints for his blasters picture (handoff/koko-2026-12-23): short and wide, a head as wide as his shoulders. His trunk and legs
are as tall as they were and nearly twice as broad, his arms a sixth longer, and every bone of his body keeps its direction, so clips
keyed on the lean body carry over (animate.py's FITTED, tools/anim/koko_moveset.py).

The pack's arms hang from pivots high and wide behind his ears, and end in metal hands: "Claw" is the middle of a hand's grip, "JawIn"
its three fingers (one joint, and "JawInTip" past it), "JawOut" / "JawOutTip" its thumb. "ServoRod" and "ServoRod2" are the pistons that
slide out of the upper and lower links when an arm reaches further than it is long. A blaster ("gun") rests in each.

    python reskeleton.py <duddud.glb> <koko_rig.glb>"""
import os
import sys

import numpy as np

sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', 'kit'))
from graft import Glb  # noqa: E402
from rerig import rerig  # noqa: E402

A = lambda *a: np.array(a, float)
have = {n: A(m[0, 3], -m[2, 3], m[1, 3]) for n, m in Glb(sys.argv[1]).joints().items()}
SH, HIP = A(.200, .010, .585), A(.125, -.008, .345)
EL = SH + 1.30 * (have['lowerarm.l'] - have['upperarm.l'])
WR = EL + 1.05 * (have['hand.l'] - have['lowerarm.l'])
HAND = 1.25                                                                             # the hand against the lean body's
KNEE = HIP + (have['lowerleg.l'] - have['upperleg.l'])
BASE, BALL, GRIP = A(.275, .235, .790), A(.455, .250, .945), A(.400, .060, 1.165)
AIM = A(.27, -.96, .07) / np.linalg.norm((.27, -.96, .07))
TOP = A(0, 0, 1) - AIM * AIM[2]
TOP /= np.linalg.norm(TOP)
at = lambda u, y, o: GRIP + AIM * u + TOP * y + np.cross(TOP, AIM) * o                      # a blaster's own frame: ahead, up, outward
assert at(0, 0, 1)[0] > GRIP[0]
WRIST = at(-.080, -.062, .040)
move = {'upperarm.l': SH, 'shoulder.l': A(.080, .006, .600), 'lowerarm.l': EL, 'hand.l': WR, 'upperleg.l': HIP, 'lowerleg.l': KNEE, 'foot.l': KNEE + have['foot.l'] - have['lowerleg.l'],
        'neck': A(0, -.004, .625), 'head': A(0, -.010, .700), 'backpack': A(0, .230, .600), 'wrench': A(-.112, -.225, .425),
        'ServoUpper.L': BASE, 'ServoLower.L': BALL, 'ServoWrist.L': WRIST, 'Claw.L': GRIP, 'gun.l': GRIP, 'muzzle.l': at(.225, .092, 0),
        'JawIn.L': at(.012, 0, .050), 'JawOut.L': at(-.055, .030, .020)}
for n in ('handslot.l', 'IndexCurl.L', 'IndexTip.L', 'MiddleCurl.L', 'MiddleTip.L', 'OuterCurl.L', 'OuterTip.L', 'ThumbCurl.L', 'ThumbTip.L', 'Socket_ClipHand.L'):
    move[n] = WR + HAND * (have[n] - have['hand.l'])
for i in range(1, 12):
    move['tail.%02d' % i] = have['tail.%02d' % i] + A(0, .085, 0)
other = lambda n: n[:-2] + {'.l': '.r', '.L': '.R'}[n[-2:]]
for n in [n for n in move if n[-2:] in ('.l', '.L')]:
    move[other(n)] = move[n] * A(-1, 1, 1)
add = {}
for s, m in (('.L', 1), ('.R', -1)):
    g = lambda p: tuple(p * A(m, 1, 1))
    for n, p, q in (('ServoRod', 'ServoUpper', BALL), ('ServoRod2', 'ServoLower', WRIST), ('JawInTip', 'JawIn', at(.056, 0, .036)), ('JawOutTip', 'JawOut', at(-.058, .032, -.028))):
        add[n + s] = (p + s, g(q))
point = {}
for s in '.L', '.R':
    point.update({'ServoUpper' + s: move['ServoLower' + s], 'ServoLower' + s: move['ServoWrist' + s]})
rerig(sys.argv[1], sys.argv[2], move={k: tuple(v) for k, v in move.items()}, add=add, point={k: tuple(v) for k, v in point.items()}, parent={'JawIn.L': 'Claw.L', 'JawIn.R': 'Claw.R', 'JawOut.L': 'Claw.L', 'JawOut.R': 'Claw.R'})
