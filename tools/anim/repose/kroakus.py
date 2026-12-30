# Kroakus: what was added to and changed in the clips of tools/fighters/kroakus for "moves easier to see" (2026-12-30).
from reacts import reacts
HEIGHT = 20
STILL = ('Kroakus_Idle', 0)
PLAN = reacts('Kroakus', HEIGHT, 'Kroakus_Idle', 'Kroakus_LieFaceDown', dict(torso=.8, arms=.9, legs=.7, head=.8), want=('Capture_Cut', 'Catch_Cut', 'Lie_Fall_Front'))

# up air: a flip kick seen from the side, the heel going over his head from front to back with the three hits (it used to turn his head to the picture)
def flip(p): return {'hips=': (p, 0, 0), 'spine=': (6, 0, 0), 'chest=': (10, 0, 0), 'head=': (14, 0, 0)}


PLAN['Kroakus_UpAir_SpinningHeel'] = dict(plant=False, keys=[
    (0, {k: None for k in flip(0)}), (3, dict(flip(24), **{'at': (0, -.4, 0), 'foot.r': None})), (6, dict(flip(-48), **{'at': (0, .4, 0), 'foot.r': (7.6, 14.2, -.6)}), 'in'), (7, dict(flip(-66), **{'foot.r': (5, 16.6, -.4)}), 'lin'), (9, dict(flip(-92), **{'at': (0, 1, 0), 'foot.r': (0, 17.6, 0)}), 'lin'),
    (11, dict(flip(-124), **{'foot.r': (-6.6, 14.8, 0)}), 'lin'), (13, dict(flip(-160), **{'at': (0, .6, 0), 'foot.r': None}), 'lin'), (22, dict(flip(-360), at=(0, 0, 0)), 'out'), (28, {k: None for k in flip(0)})])
# jab 3: the smoke bomb goes up behind his ear, then down hard at their feet, chest up so it can be seen
PLAN['Kroakus_Jab3_SmokeBomb'] = dict(keys=[(5, {'at': (-1.2, .2, 0), 'chest': (-12, -20, 0), 'head': (4, 18, 0), 'hand.r': (-3, 14.4, -5)}), (7, {'at': (-1, .4, 0), 'chest': (-14, -20, 0), 'head': (4, 18, 0), 'hand.r': (-1, 16.4, -4)}),
    (10, {'at': (1.6, .3, 0), 'hips': (-4, 0, 0), 'chest': (-10, 14, 0), 'head': (-4, -12, 0), 'hand.r': (9.4, 5.6, -1), 'foot.r+': (2, 0, 0)}, 'in'), (14, {'at': (1.4, -.2, 0), 'hips': (-4, 0, 0), 'chest': (-8, 14, 0), 'head': (-4, -12, 0), 'hand.r': (8.6, 4.6, -.6), 'foot.r+': (1.4, 0, 0)}), (24, {'at': (0, 0, 0), 'hips': (0, 0, 0), 'chest': (0, 0, 0), 'head': (0, 0, 0), 'hand.r': None, 'foot.r+': (0, 0, 0)})])

# arms that would cross to the other side in a single frame take three
for c in ['Kroakus_Jab3_SmokeBomb']: PLAN[c].update(calm=['upperarm.r', 'lowerarm.r', 'hand.r', 'upperarm.l', 'lowerarm.l', 'hand.l'], passes=1)
