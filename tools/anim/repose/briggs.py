# Briggs: what was added to and changed in the clips of tools/fighters/briggs for "moves easier to see" (2026-12-30).
from reacts import reacts
HEIGHT = 20
STILL = ('Briggs_Idle', 0)
PLAN = reacts('Briggs', HEIGHT, 'Briggs_Idle', 'Briggs_LieFaceDown', dict(torso=.8, arms=.8, legs=.7, head=.8), want=('Lie_Fall_Front',))

# down smash: he bursts out of the floor side-on, claws flung low to both sides, face in the picture (he used to turn his back on it, then flip round)
BURST = {'hips=': (-4, 14, 0), 'spine=': (0, 12, 0), 'chest=': (-4, 26, 0), 'head=': (0, -44, 0), 'at': (0, -2.4, 0), 'hand.r': (13.5, 6.2, -4.5), 'hand.l': (-13, 6.2, 5), 'foot.r': (5.2, 2.4, -4), 'foot.l': (-5, 2.4, 4), 'sole.r': (26, 0, 0), 'sole.l': (-30, 0, 0)}
PLAN['Briggs_DownSmash_Sinkhole'] = dict(plant=False, keys=[
    (22, {p: (0, 0, 0) if p in ('at', 'sole.r', 'sole.l') else None for p in BURST}), (25, {'hips=': (30, 0, 0), 'spine=': (10, 0, 0), 'chest=': (16, 0, 0), 'head=': (-20, 0, 0), 'at': (0, -.6, 0), 'hand.r': (4, 0, -5), 'hand.l': (1, 0, 5), 'foot.r': (3.4, -2.6, -4), 'foot.l': (-3.4, -2.6, 4)}),
    (28, BURST, 'in'), (33, dict(BURST, **{'hand.r': (13, 4.8, -5), 'hand.l': (-12.6, 4.8, 5.6), 'at': (0, -2.8, 0)})), (44, {p: (0, 0, 0) if p in ('at', 'sole.r', 'sole.l') else None for p in BURST})])
# dash attack: less of a turn, so the face and the shoulder lead and not the box on his back
PLAN['Briggs_DashAttack_Shoulder'] = dict(keys=[(7, {'hips': (4, -20, 0), 'chest': (0, -18, 0), 'head': (-4, 14, 0), 'hand.l+': (-2, -3, 0)}), (12, {'at': (.8, 0, 0), 'hips': (6, -24, 0), 'chest': (2, -24, 0), 'head': (-4, 16, 0), 'hand.l+': (-5, -7, 0)}), (24, {'hips': (6, -24, 0), 'chest': (2, -24, 0), 'head': (-4, 16, 0), 'hand.l+': (-5, -7, 0)}), (38, {'at': (0, 0, 0), 'hips': (0, 0, 0), 'chest': (0, 0, 0), 'head': (0, 0, 0), 'hand.l+': (0, 0, 0)})])
# up tilt: the scoop starts low in front, where the first hit is, and ends over the helmet, not across the eyes
PLAN['Briggs_UpTilt_Scoop'] = dict(keys=[(6, {'at': (-.6, -.6, 0), 'hand.r': None}), (9, {'at': (1.2, -.8, 0), 'hips': (8, 0, 0), 'chest': (6, 0, 0), 'hand.r': (9.8, 6.4, -1.6)}, 'in'), (10, {'at': (1, 0, 0), 'chest': (0, 0, 0), 'hand.r': (9.8, 12, -1.6)}, 'lin'), (12, {'at': (.4, .4, 0), 'hips': (-2, 0, 0), 'hand.r': (4, 21, -3.2)}, 'lin'),
    (17, {'hand.r': (1.6, 21, -4)}), (27, {'at': (0, 0, 0), 'hips': (0, 0, 0), 'hand.r': None})])
# jabs: the claws cross the chest, under the chin, not the face
for c, h, f in (('Briggs_Jab1_RightSwipe', 'hand.r+', 5), ('Briggs_Jab2_LeftSwipe', 'hand.l+', 6)):
    PLAN[c] = dict(keys=[(f - 3, {'chest': (-4, 0, 0), h: (-1, 1, 0)}), (f, {'at': (1.2, -.6, 0), 'chest': (6, 0, 0), h: (2.4, -4.2, 0)}, 'in'), (f + 4, {'at': (1.2, -.6, 0), 'chest': (6, 0, 0), h: (1, -4.4, 0)}), (f + 12, {'at': (0, 0, 0), 'chest': (0, 0, 0), h: (0, 0, 0)})])
PLAN['Briggs_Jab3_BothClaws'] = dict(keys=[(5, {'at': (-1, 0, 0), 'chest': (-8, 0, 0), 'hand.r+': (-1, 1.6, 0), 'hand.l+': (-1, 1.6, 0)}), (9, {'at': (1.4, -.6, 0), 'chest': (6, 0, 0), 'hand.r+': (3, -3.6, 0), 'hand.l+': (3, -3.6, 0)}, 'in'), (14, {'at': (1.4, -.6, 0), 'chest': (6, 0, 0), 'hand.r+': (2.4, -4, 0), 'hand.l+': (2.4, -4, 0)}), (26, {'at': (0, 0, 0), 'chest': (0, 0, 0), 'hand.r+': (0, 0, 0), 'hand.l+': (0, 0, 0)})])
# launched: his arms are thrown up past his belly, clear of his face
PLAN['Briggs_Launch'] = dict(plant=False, hold=True, keys=[(0, {'hand.r+': (5, 4, -2), 'hand.l+': (5, 4, 2), 'head': (14, 0, 0)})])
