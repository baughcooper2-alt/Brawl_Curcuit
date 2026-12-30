# Koko (his files are called duddud): getting hit, from every side, his way: light, so it takes all of him, and his tail whips the other way.
from reacts import reacts, dizzy
HEIGHT = 14.9
TAIL = ('tail.01', 'tail.02', 'tail.03', 'tail.04', 'tail.05', 'tail.06')
WHIP = {'front': 26, 'back': -30, 'above': 22, 'below': -24, 'air': 30, 'launch': 24}


def whip(phase, k): return {t: (WHIP[phase] * k * .5, 0, 0) for t in TAIL[1:4]}


PLAN = reacts('Koko', HEIGHT, 'Koko_Idle', 'Koko_Lie_Front', dict(torso=1.15, arms=1.15, legs=1.1, head=1.0), whip)
PLAN['Koko_HitHeavy'] = PLAN['Koko_Hit_Stagger']
dizzy(PLAN, 'Koko_Dizzy', HEIGHT, ('Koko_Idle', 0), much=1.05)

KEEP = {'at': (0, 0, 0), 'hips': (0, 0, 0), 'chest': (0, 0, 0), 'head': (0, 0, 0)}
FREE = {'hand.r': None, 'hand.l': None, 'foot.r+': (0, 0, 0), 'foot.l+': (0, 0, 0)}
# forward smash: braced low and wide behind the guns, then the shot throws him back onto his heels
BRACE = {'at': (.4, -.5, 0), 'hips': (14, 0, 0), 'chest': (-14, 0, 0), 'hand.l': (3.6, 4.2, 3.0), 'hand.r': (-2.0, 3.6, -3.8), 'foot.r+': (-2.2, 0, -.3), 'foot.l+': (1.7, 0, .3)}
KICK = {'at': (-2.0, .1, 0), 'hips': (-12, 0, 0), 'chest': (-14, 0, 0), 'head': (12, 0, 0), 'hand.l': (3.4, 7.6, 3.6), 'hand.r': (-2.6, 7.4, -4.4), 'foot.r+': (-2.6, 0, -.3), 'foot.l+': (1.3, .5, .3)}
PLAN['Koko_Smash_F'] = dict(keys=[(8, BRACE), (18, dict(BRACE, at=(.2, -.8, 0))), (22, dict(BRACE, at=(1.0, -.8, 0)), 'in'), (24, KICK, 'out'), (29, dict(KICK, at=(-2.2, -.3, 0), hips=(-6, 0, 0), chest=(-8, 0, 0))), (42, dict(KEEP, **FREE))])
# the servo punch: he throws himself behind it
PLAN['Koko_Servo_Slam'] = dict(keys=[(5, {'at': (-1.0, -.3, 0), 'hips': (-10, 0, 0), 'chest': (-12, 0, 0), 'head': (10, 0, 0), 'hand.r': (2.4, 5.4, -3.4), 'hand.l': (2.6, 5.6, 3.2)}), (11, {'at': (-1.4, -.5, 0), 'hips': (-12, 0, 0), 'chest': (-15, 0, 0), 'hand.r': (2.6, 5.8, -3.2), 'hand.l': (2.8, 6.0, 3.0), 'foot.r+': (-.8, 0, 0)}),
    (14, {'at': (1.8, -.3, 0), 'hips': (10, 0, 0), 'chest': (2, 0, 0), 'head': (-10, 0, 0), 'hand.r': (-2.6, 6.4, -4.6), 'hand.l': (-2.4, 6.6, 4.6), 'foot.r+': (-1.6, 0, 0), 'foot.l+': (2.2, 0, 0)}, 'in'), (22, {'at': (2.0, -.5, 0), 'hips': (12, 0, 0), 'chest': (4, 0, 0), 'hand.r': (-2.8, 5.8, -4.6), 'hand.l': (-2.6, 6.0, 4.6), 'foot.r+': (-1.6, 0, 0), 'foot.l+': (2.2, 0, 0)}), (36, dict(KEEP, **FREE))])
# the swap: he reaches up for the guns, takes them out of the air and drops into the stance they need
PLAN['Koko_Swap_To_Hands'] = dict(keys=[(4, {'at': (0, -.7, 0), 'chest': (10, 0, 0)}), (10, {'at': (0, .3, 0), 'hips': (-4, 0, 0), 'chest': (-12, 0, 0), 'head': (-8, 0, 0), 'hand.r': (2.8, 8.8, -2.8), 'hand.l': (2.8, 8.8, 2.8)}), (17, {'at': (.2, -.9, 0), 'hips': (8, 0, 0), 'chest': (2, 0, 0), 'head': (-6, 0, 0), 'hand.r': None, 'hand.l': None, 'foot.r+': (-1.2, 0, -.2), 'foot.l+': (1.2, 0, .2)}, 'in'), (21, {'at': (.1, -1.0, 0), 'hips': (6, 0, 0), 'foot.r+': (-1.2, 0, -.2), 'foot.l+': (1.2, 0, .2)}), (31, dict(KEEP, **{'foot.r+': (0, 0, 0), 'foot.l+': (0, 0, 0)}))])
# jabs: wound up from the shoulder first
PLAN['Koko_Jab_1'] = dict(keys=[(2, {'at': (-.7, -.2, 0), 'chest': (-4, 28, 0), 'head': (0, -26, 0), 'hand.l+': (-1.6, .6, .4)}), (5, {'at': (.8, -.2, 0), 'hips': (6, -8, 0), 'chest': (6, -14, 0), 'head': (-6, 20, 0), 'hand.l+': (1.2, 0, 0)}, 'in'), (8, {'at': (.8, -.2, 0), 'hips': (6, -8, 0), 'chest': (6, -16, 0), 'hand.l+': (1.0, 0, 0)}), (15, dict(KEEP, **{'hand.l+': (0, 0, 0)}))])
PLAN['Koko_Jab_2'] = dict(keys=[(3, {'at': (-.8, -.2, 0), 'chest': (-4, -26, 0), 'head': (0, 24, 0), 'hand.r+': (-1.8, .4, -.4)}), (6, {'at': (.8, -.2, 0), 'hips': (4, 8, 0), 'chest': (4, 12, 0), 'head': (-4, -18, 0), 'hand.r+': (1.2, 0, 0)}, 'in'), (9, {'at': (.8, -.2, 0), 'hips': (4, 8, 0), 'chest': (4, 14, 0), 'hand.r+': (1.0, 0, 0)}), (17, dict(KEEP, **{'hand.r+': (0, 0, 0)}))])

# --- the tail out of the floor: lying, getting up and rolling ---------------------------------------------------------------------------
CLEAR = [(('tail',), [{'tail.01': a, 'tail.04': b, 'tail.07': c} for a, b, c in (((40, 0, 0), (20, 0, 0), (0, 0, 0)), ((-50, 0, 0), (-30, 0, 0), (0, 0, 0)), ((80, 0, 0), (40, 0, 0), (20, 0, 0)), ((-100, 0, 0), (-40, 0, 0), (-20, 0, 0)), ((0, 80, 0), (0, 40, 0), (0, 0, 0)), ((0, -80, 0), (0, -40, 0), (0, 0, 0)), ((40, 60, 0), (20, 40, 0), (0, 0, 0)), ((-40, 60, 0), (-20, 40, 0), (0, 0, 0)), ((0, 0, 50), (0, 0, 30), (0, 0, 20)), ((0, 0, -50), (0, 0, -30), (0, 0, -20)), ((150, 0, 0), (20, 0, 0), (0, 0, 0)))] + [{'tail.01': v, 'scale': {'tail.01': .45}} for v in ((0, 0, 0), (60, 0, 0), (-60, 0, 0), (130, 0, 0))],
          [p + c for p in ('Koko_', 'Koko_H_') for c in ('Get_Up', 'Rig_Roll', 'Rig_Roll_Back', 'Tech_Roll', 'Tech_Roll_Back', 'Ledge_Roll', 'Lie', 'Lie_Fall', 'Getup_Attack', 'Getup_Trip', 'Throw_B', 'Servo_Pummel')] + ['Koko_Rig_Arm_Suplex'])]

# arms that would cross to the other side in a single frame take three
for c in ('Koko_Smash_F', 'Koko_Servo_Slam', 'Koko_Jab_1', 'Koko_Jab_2'): PLAN[c].update(calm=['upperarm.r', 'lowerarm.r', 'hand.r', 'upperarm.l', 'lowerarm.l', 'hand.l'], passes=1)

# (lying and getting up hand over to each other: the tail comes through between the legs in all of them)
LYING = [p + c for p in ('Koko_', 'Koko_H_') for c in ('Get_Up', 'Lie', 'Lie_Fall', 'Getup_Attack', 'Getup_Trip')]
CLEAR = [(p, w, [c for c in cs if c not in LYING]) for p, w, cs in CLEAR] + [(('tail',), [{'tail.01': (-110, 0, 0), 'tail.04': (-24, 0, 0), 'tail.07': (-10, 0, 0), 'scale': {'tail.01': .5}}], LYING)]
