# Kurenai: what was added to and changed in the clips of tools/fighters/kurenai for "moves easier to see" (2026-12-30).
from reacts import reacts
HEIGHT = 21
STILL = ('Kurenai_Idle', 0)
PLAN = reacts('Kurenai', HEIGHT, 'Kurenai_Idle', 'Kurenai_LieFaceDown', dict(torso=.9, arms=.9, legs=.9, head=.8), want=('Capture_Cut', 'Catch_Cut', 'Lie_Fall_Front'))

SWORD = {'sword': 'hand.r'}
Z = {'at': (0, 0, 0), 'hips': (0, 0, 0), 'chest': (0, 0, 0), 'head': (0, 0, 0)}
# the first cut stays out while it hits, with the shoulder and a step behind it; the second comes back level in place of straight up
PLAN['Kurenai_Jab1'] = dict(carry=SWORD, retime=[(0, 0), (1, .5), (3, 2.1), (4, 3), (6, 3.5), (9, 7), (20, 20)], keys=[
    (1, {'hips': (0, -8, 0), 'chest': (-3, -18, 0), 'head': (0, 20, 0), 'at': (-.6, 0, 0)}), (4, {'at': (1.8, -.7, 0), 'hips': (5, 12, 0), 'chest': (5, 22, 0), 'head': (-4, -26, 0), 'hand.r+': (2.4, 1.2, 0), 'grip.r': (-4, 0, 0), 'foot.r+': (2.6, 0, 0)}, 'in'),
    (6, {'at': (1.9, -.8, 0), 'chest': (6, 26, 0), 'head': (-4, -30, 0), 'hand.r+': (2.2, 1.2, 0), 'grip.r': (-4, 0, 0), 'foot.r+': (2.6, 0, 0)}), (14, dict(Z, **{'grip.r': None, 'hand.r+': (0, 0, 0), 'foot.r+': (0, 0, 0)}))])
PLAN['Kurenai_Jab2'] = dict(carry=SWORD, retime=[(0, 0), (4, 4), (5, 4.65), (7, 5.1), (10, 8), (22, 22)], keys=[
    (3, {'at': (-.4, -.6, 0), 'hips': (6, -10, 0), 'chest': (6, -24, 0), 'head': (-6, 28, 0), 'hand.r+': (0, 0, 0)}), (5, {'at': (1.9, -.5, 0), 'hips': (2, 12, 0), 'chest': (-2, 20, 0), 'head': (0, -26, 0), 'hand.r+': (2.4, -1.0, 0), 'grip.r': (0, 0, 0), 'foot.r+': (2.4, 0, 0)}, 'in'),
    (7, {'at': (2, -.4, 0), 'chest': (-5, 26, 0), 'head': (2, -30, 0), 'hand.r+': (2.2, -1, 0), 'grip.r': (0, 0, 0), 'foot.r+': (2.4, 0, 0)}), (15, dict(Z, **{'grip.r': None, 'hand.r+': (0, 0, 0), 'foot.r+': (0, 0, 0)}))])
# up tilt: scooped up from the shins, so the low hit has the blade in it
PLAN['Kurenai_UpTilt'] = dict(carry=SWORD, keys=[
    (2, {'at': (-.4, -.8, 0), 'chest': (8, 0, 0), 'hand.r+': (0, 0, 0)}), (6, {'at': (1.8, -1.8, 0), 'hips': (8, 0, 0), 'chest': (12, 0, 0), 'head': (-14, 0, 0), 'hand.r+': (3.2, -5.2, 0), 'grip.r': (38, 0, 0)}, 'in'),
    (7, {'at': (1.6, -1.0, 0), 'hips': (4, 0, 0), 'chest': (6, 0, 0), 'hand.r+': (3.6, -1.8, 0), 'grip.r': (14, 0, 0)}), (8, {'at': (1.2, 0, 0), 'hips': (0, 0, 0), 'chest': (-4, 0, 0), 'head': (-10, 0, 0), 'hand.r+': (3, 0, 0), 'grip.r': (16, 0, 0)}),
    (11, {'at': (.8, .6, 0), 'chest': (-8, 0, 0), 'hand.r+': (3.2, 1.4, 0), 'grip.r': (26, 0, 0)}), (20, dict(Z, **{'hand.r+': (0, 0, 0), 'grip.r': (0, 0, 0)}))])
# down air: the point goes in straight below her, with her legs folded out of its way
PLAN['Kurenai_DownAir'] = dict(carry=SWORD, plant=False, keys=[
    (10, {'at': (0, .6, 0), 'hips': (-6, 0, 0), 'hand.r+': (0, .6, 0), 'hand.l+': (0, .6, 0), 'grip.r': (0, 0, 0), 'grip.l': (0, 0, 0)}),
    (14, {'at': (0, .8, 0), 'hips': (6, 0, 0), 'chest': (10, 0, 0), 'head': (4, 0, 0), 'hand.r+': (-3.8, -2.6, 0), 'hand.l+': (-3.8, -2.6, 0), 'grip.r': (0, 0, 0), 'grip.l': (0, 0, 0), 'foot.r+': (-1.6, 3, -.8), 'foot.l+': (-1.0, 3.4, .8)}, 'in'),
    (28, {'at': (0, .8, 0), 'hips': (6, 0, 0), 'chest': (10, 0, 0), 'head': (4, 0, 0), 'hand.r+': (-3.6, -2.4, 0), 'hand.l+': (-3.6, -2.4, 0), 'grip.r': (0, 0, 0), 'grip.l': (0, 0, 0), 'foot.r+': (-1.6, 3, -.8), 'foot.l+': (-1.0, 3.4, .8)}),
    (38, dict(Z, **{'hand.r+': (0, 0, 0), 'hand.l+': (0, 0, 0), 'grip.r': None, 'grip.l': None, 'foot.r+': (0, 0, 0), 'foot.l+': (0, 0, 0)}))])
# launched and staggered: chin in, so her face looks out over her tails
for c, k in (('Launch', 1), ('HitStagger', .8), ('HitHeavy', .8)): PLAN['Kurenai_' + c] = dict(plant=c != 'Launch', hold=c == 'Launch', keys=[(0, {'chest': (12 * k, 0, 0), 'neck': (8 * k, 0, 0), 'head': (22 * k, 0, 0)})] + ([] if c == 'Launch' else [(14, {'chest': (0, 0, 0), 'neck': (0, 0, 0), 'head': (0, 0, 0)})]))
