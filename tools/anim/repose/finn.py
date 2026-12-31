# Finn: what was added to and changed in the clips of tools/fighters/finn for "moves easier to see" (2026-12-30).
from reacts import reacts
HEIGHT = 19
STILL = ('Finn_Idle', 0)
PLAN = reacts('Finn', HEIGHT, 'Finn_Idle', 'Finn_LieFaceDown', dict(torso=.6, arms=.5, legs=.5, head=.7), want=('Lie_Fall_Front',))

# a big breath before every water move: belly and cheeks blown up, head back, then all of it out at once
PUFF = {'belly*': .42, 'cheek.l*': .7, 'cheek.r*': .7}; FLAT = {'belly*': -.06, 'cheek.l*': 0, 'cheek.r*': 0}; WAS = {'belly*': 0, 'cheek.l*': 0, 'cheek.r*': 0}
PLAN['Finn_ForwardSmash'] = dict(keys=[(10, dict(PUFF, **{'at': (-.8, .2, 0), 'hips': (-6, 0, 0), 'head': (-6, 0, 0)})), (20, dict({k: v * 1.2 for k, v in PUFF.items()}, **{'at': (-1.4, .3, 0), 'hips': (-9, 0, 0), 'head': (-8, 0, 0)})), (22, dict(FLAT, **{'at': (2, -.4, 0), 'hips': (4, 0, 0), 'head': (2, 0, 0)}), 'in'), (30, dict(FLAT, **{'at': (1.2, -.2, 0), 'hips': (3, 0, 0), 'head': (0, 0, 0)})), (44, dict(WAS, **{'at': (0, 0, 0), 'hips': (0, 0, 0)}))])
PLAN['Finn_WaterJet'] = dict(keys=[(7, dict(PUFF, at=(0, .4, 0))), (10, dict({k: v * 1.15 for k, v in PUFF.items()}, at=(0, -.4, 0))), (13, dict(FLAT, at=(0, 0, 0)), 'in'), (40, WAS)])
PLAN['Finn_WaveUp'] = dict(keys=[(4, PUFF), (8, dict(PUFF)), (13, FLAT, 'in'), (24, WAS)])
# headbutt and low bite: the whole pup goes with the head, a longer lunge, and the tail whips out straight behind it
PLAN['Finn_DownTilt'] = dict(keys=[(3, {'at': (-1.8, .2, 0), 'hips': (-6, 0, 0), 'neck': (-6, 0, 0), 'tail.00': (14, 0, 0)}), (8, {'at': (3, -.6, 0), 'hips': (9, 0, 0), 'neck': (6, 0, 0), 'head': (6, 0, 0), 'tail.00': (-26, 0, 0), 'tail.02': (-24, 0, 0), 'tail.04': (-10, 0, 0)}, 'in'), (13, {'at': (3.2, -.6, 0), 'hips': (9, 0, 0), 'neck': (6, 0, 0), 'head': (4, 0, 0), 'tail.00': (-30, 0, 0), 'tail.02': (-28, 0, 0), 'tail.04': (-14, 0, 0)}),
    (24, {'at': (0, 0, 0), 'hips': (0, 0, 0), 'neck': (0, 0, 0), 'head': (0, 0, 0), 'tail.00': (0, 0, 0), 'tail.02': (0, 0, 0), 'tail.04': (0, 0, 0)})])
# get-up attack: the tail goes round at the height it hits
PLAN['Finn_GetUpAttack'] = dict(keys=[(10, {'tail.00': (0, 0, 0), 'tail.02': (0, 0, 0)}), (15, {'tail.00': (30, 0, 6), 'tail.02': (26, 0, 6)}), (17, {'tail.00': (4, 0, 30), 'tail.02': (0, 0, 26)}, 'lin'), (20, {'tail.00': (-30, 0, 0), 'tail.02': (-26, 0, 0)}, 'lin'), (22, {'tail.00': (-12, 0, -26), 'tail.02': (-10, 0, -22)}, 'lin'), (30, {'tail.00': (0, 0, 0), 'tail.02': (0, 0, 0)})])
# tail whip: he steps into it, the tail keeps its own line through the hit area
PLAN['Finn_ForwardTilt'] = dict(keys=[(6, {'at': (-1.4, -.3, 0)}), (11, {'at': (1.6, 0, 0)}, 'in'), (16, {'at': (1.6, 0, 0)}), (28, {'at': (0, 0, 0)})])
# his ultimate's start: head back and a great yell up at the sky (the howl of his win, quicker)
PLAN['Finn_BigDeep'] = dict(base='Finn_Victory_Howl', frames=60, retime=[(0, 0), (5, 14), (9, 24), (13, 33), (60, 84)], keys=[(0, {}), (13, {'head': (-6, 0, 0)}), (60, {'head': (-6, 0, 0)})], hold=True)
# his ultimate's end: flat on his belly, laughing, the tail going from side to side
PLAN['Finn_BigDeepThrow'] = dict(keys=[(58, {'tail.00': (0, 0, 0), 'tail.02': (0, 0, 0)})] + [(62 + 5 * i, {'tail.00': (0, 34 * (-1) ** i, 0), 'tail.02': (0, 40 * (-1) ** i, 0)}) for i in range(6)] + [(95, {'tail.00': (0, 0, 0), 'tail.02': (0, 0, 0)})])
