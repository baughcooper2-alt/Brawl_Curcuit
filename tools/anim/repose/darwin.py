# Darwin: getting hit, from every side, his way: a heavy body that gives late and low, long arms that swing on after it.
from reacts import reacts
HEIGHT = 24
PLAN = reacts('Darwin', HEIGHT, 'Darwin_Idle', 'Darwin_Lie_Front', dict(torso=.85, arms=.9, legs=.8, head=.8))
PLAN['Darwin_HitHeavy'] = PLAN['Darwin_Hit_Stagger']

OUT = {'at': (0, 0, 0), 'hips': (0, 0, 0), 'chest': (0, 0, 0), 'head': (0, 0, 0)}
# neutral air: thrown open from the first hit, arms and legs as wide as the area round him; pulled in only to burst again
OPEN = {'chest': (-6, -18, 0), 'head': (4, 16, 0), 'hand.l': (10.5, 17, 5), 'hand.r': (-9.5, 15, -8), 'foot.l': (6.4, 4.2, 3), 'foot.r': (-6, 4.6, -3.2)}
PLAN['Darwin_Gad_Air_N'] = dict(plant=False, keys=[(2, {k: None if '.' in k else (0, 0, 0) for k in OPEN}), (5, OPEN, 'in'), (15, dict(OPEN, **{'hand.l': (10.2, 15.6, 5.4), 'hand.r': (-9.2, 13.8, -8)})), (20, {k: None if '.' in k else (0, 0, 0) for k in OPEN}),
    (23, {'chest': (0, -14, 0), 'head': (0, 12, 0), 'hand.l': (8.6, 21, 8), 'hand.r': (-11.4, 20, -9), 'foot.l': (5.4, 2.6, 4.4), 'foot.r': (-6.4, 3, -4.4)}, 'in'), (29, {'chest': (0, -14, 0), 'head': (0, 12, 0), 'hand.l': (9, 19, 8), 'hand.r': (-11.4, 18, -9), 'foot.l': (5.4, 2.6, 4.4), 'foot.r': (-6.4, 3, -4.4)}), (40, {k: None if '.' in k else (0, 0, 0) for k in OPEN})])
# bare-hand jabs: from the shoulder, with his weight in them
PLAN['Darwin_Gad_Jab_1'] = dict(keys=[(2, {'at': (-1, -.2, 0), 'chest': (-3, 20, 0), 'head': (0, -18, 0), 'hand.l+': (-2, .4, .4)}), (5, {'at': (1.8, -.4, 0), 'hips': (5, -8, 0), 'chest': (4, -16, 0), 'head': (-6, 22, 0), 'hand.l+': (2.6, 3.2, 0), 'foot.l+': (1.6, 0, 0)}, 'in'), (8, {'at': (1.9, -.5, 0), 'hips': (5, -8, 0), 'chest': (5, -20, 0), 'head': (-6, 26, 0), 'hand.l+': (2.6, 2.6, 0), 'foot.l+': (1.6, 0, 0)}), (17, dict(OUT, **{'hand.l+': (0, 0, 0), 'foot.l+': (0, 0, 0)}))])
PLAN['Darwin_Gad_Jab_2'] = dict(keys=[(3, {'at': (-1, -.2, 0), 'chest': (-3, -20, 0), 'head': (0, 18, 0), 'hand.r+': (-2, .4, -.4)}), (6, {'at': (1.8, -.4, 0), 'hips': (5, 6, 0), 'chest': (0, 8, 0), 'head': (-6, -12, 0), 'hand.r+': (2.4, 2.6, -1), 'foot.r+': (1.6, 0, 0)}, 'in'), (9, {'at': (1.9, -.5, 0), 'hips': (5, 6, 0), 'chest': (0, 10, 0), 'head': (-6, -14, 0), 'hand.r+': (2.4, 2.2, -1), 'foot.r+': (1.6, 0, 0)}), (19, dict(OUT, **{'hand.r+': (0, 0, 0), 'foot.r+': (0, 0, 0)}))])
PLAN['Darwin_Gad_Jab_3'] = dict(keys=[(6, {'at': (0, 0, 0)}), (9, {'at': (1.4, 0, 0), 'chest': (-10, 0, 0), 'head': (-16, 0, 0), 'hand.r+': (4.4, 3.4, 1), 'hand.l+': (4.4, 3.4, -1)}, 'in'), (13, {'at': (1.6, 0, 0), 'chest': (-8, 0, 0), 'head': (-14, 0, 0), 'hand.r+': (4, 3, 1), 'hand.l+': (4, 3, -1)}), (26, dict(OUT, **{'hand.r+': (0, 0, 0), 'hand.l+': (0, 0, 0)}))])

# arms that would cross to the other side in a single frame take three
for c in ['Darwin_Gad_Air_N']: PLAN[c].update(calm=['upperarm.r', 'lowerarm.r', 'hand.r', 'upperarm.l', 'lowerarm.l', 'hand.l'], passes=2)
