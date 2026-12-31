# Jackpot: what was added to and changed in the clips of tools/fighters/jackpot for "moves easier to see" (2026-12-30).
from reacts import reacts
HEIGHT = 20
STILL = ('Jackpot_Idle', 0)
PLAN = reacts('Jackpot', HEIGHT, 'Jackpot_Idle', 'Jackpot_LieFaceDown', dict(torso=1.05, arms=1.1, legs=1, head=.9), want=('Capture_Cut', 'Catch_Cut', 'Lie_Fall_Front'))

# back air: a mule kick straight back at the chest, where it hits, in place of up over his head
PLAN['Jackpot_BackAir_ChipKick'] = dict(plant=False, keys=[
    (5, {'hips': (-6, 0, 0), 'at': (.6, 0, 0)}), (8, {'at': (-1.6, .2, 0), 'hips': (20, 0, 0), 'chest': (10, 0, 0), 'head': (-12, 0, 0), 'foot.r': (-11, 9.8, -.6), 'foot.l+': (4.6, 1.6, 0), 'tail.00': (0, 0, 34)}, 'in'),
    (15, {'at': (-2, .2, 0), 'hips': (22, 0, 0), 'foot.r': (-11.2, 9.8, -.6), 'foot.l+': (4.6, 1.6, 0), 'tail.00': (0, 0, 38)}), (25, {'at': (0, 0, 0), 'hips': (0, 0, 0), 'chest': (0, 0, 0), 'head': (0, 0, 0), 'foot.r': None, 'foot.l+': (0, 0, 0), 'tail.00': (0, 0, 0)})])
# the lid and the bag go round at arm's length, out where they hit
PLAN['Jackpot_Lid_FloorSpin'] = dict(carry={'lid': 'hand.r'}, keys=[
    (8, {'hand.r': (-3, 3.2, -4.5), 'chest': (4, 0, 0)}), (10, {'hand.r': (7.2, 3.4, -1.6), 'at': (.8, -.4, 0)}, 'in'), (11, {'hand.r': (7.0, 3.4, 2.4)}, 'lin'), (12, {'hand.r': (.6, 3.4, 6.8), 'at': (0, -.6, 0)}, 'lin'),
    (13, {'hand.r': (-7.2, 3.4, 1.8), 'at': (-.8, -.4, 0)}, 'lin'), (16, {'hand.r': (-7.0, 3.4, -1.6)}, 'lin'), (19, {'hand.r': (-3, 3.2, -4.5), 'at': (0, 0, 0), 'chest': (0, 0, 0)}), (26, {'hand.r': None})])
PLAN['Jackpot_Bag_FullCircle'] = dict(carry={'bag': 'hand.r'}, keys=[
    (10, {'hand.r': (-1.5, 3.6, -6)}), (13, {'hand.r': (7.4, 4.8, -2.0), 'at': (.8, -.3, 0)}, 'in'), (15, {'hand.r': (6.6, 5, 3.6)}, 'lin'), (16, {'hand.r': (.6, 5, 7)}, 'lin'),
    (17, {'hand.r': (-6.8, 4.8, 3)}, 'lin'), (20, {'hand.r': (-6.8, 4.6, -2.4), 'at': (-.6, -.3, 0)}, 'lin'), (23, {'hand.r': (-1.5, 3.6, -6), 'at': (0, 0, 0)}), (31, {'hand.r': None})])
# the umbrella hook: lunged out along the floor
PLAN['Jackpot_Umbrella_AnkleHook'] = dict(carry={'brolly': 'hand.r'}, keys=[
    (4, {'at': (-1.2, 0, 0), 'chest': (-4, -10, 0)}), (7, {'at': (2.6, -.6, 0), 'hips': (6, 6, 0), 'chest': (14, 10, 0), 'head': (-14, -10, 0), 'hand.r+': (5.4, -.4, .4), 'grip.r': (0, 0, 0), 'foot.r+': (2.8, 0, 0)}, 'in'),
    (10, {'at': (2.6, -.6, 0), 'hips': (6, 6, 0), 'chest': (14, 10, 0), 'hand.r+': (5.4, -.4, .4), 'grip.r': (0, 0, 0), 'foot.r+': (2.8, 0, 0)}), (18, {'at': (0, 0, 0), 'hips': (0, 0, 0), 'chest': (0, 0, 0), 'head': (0, 0, 0), 'hand.r+': (0, 0, 0), 'grip.r': None, 'foot.r+': (0, 0, 0)})])
# up air: the chip goes straight up off the foot that kicks it (it used to go round with his flip)
PLAN['Jackpot_UpAir_RaiseTheStakes'] = dict(plant=False, keys=[(4, {'bigchip@': (1.6, 15.5, 0)}), (7, {'bigchip@': (2.2, 19.5, 0), 'foot.r+': (2.6, 2.4, 0), 'at': (0, .6, 0)}, 'in'), (9, {'bigchip@': (1.2, 25, 0), 'foot.r+': (4.4, 3.4, 0)}, 'lin'), (13, {'bigchip@': (.2, 29, 0), 'foot.r+': (0, 0, 0), 'at': (0, 0, 0)}, 'out'), (34, {'bigchip@': (0, 30, 0)})])
# tail circle: round in front first, then behind, and down at shin height where it hits
PLAN['Jackpot_GetUpAttack_TailCircle'] = dict(retime=[(0, 0), (9, 12), (12, 16.8), (14, 18.3), (16, 19.1), (18, 21.5), (20, 22.5), (25, 25), (42, 42)], keys=[
    (11, {'at': (0, -.6, 0), 'tail.00': (0, 0, -14)}), (14, {'tail.00': (24, 0, 0), 'tail.03': (14, 0, 0), 'at': (0, -1, 0)}), (16, {'tail.00': (18, 0, 16), 'tail.03': (8, 0, 8)}, 'lin'), (18, {'tail.00': (-4, 46, 24), 'tail.03': (0, 24, 10)}, 'lin'), (21, {'tail.00': (-4, 50, 22), 'tail.03': (0, 24, 10), 'at': (0, -.8, 0)}),
    (30, {'tail.00': (0, 0, 0), 'tail.03': (0, 0, 0), 'at': (0, 0, 0)})])

# launched and tumbling: his tail streams off past his legs, not round over his face
TAIL = {'tail.00': (-46, 0, 0), 'tail.02': (-26, 0, 0), 'tail.04': (-14, 0, 0)}
for c in ('Launch', 'Tumble', 'HitStagger', 'HitHeavy'): PLAN['Jackpot_' + c] = dict(plant=False, hold=True, keys=[(0, TAIL)]) if c in ('Launch', 'Tumble') else dict(calm=['hand.r', 'hand.l'], keys=[(0, {k: tuple(x * .6 for x in v) for k, v in TAIL.items()}), (14, {k: (0, 0, 0) for k in TAIL})])
for c in ('ShieldOff', 'GetUp', 'GetUpDown'): PLAN['Jackpot_' + c] = dict(calm=['hand.r', 'hand.l', 'upperarm.l', 'upperarm.r', 'lowerarm.l', 'lowerarm.r'] if c == 'ShieldOff' else ['hand.r', 'hand.l'])
from reacts import dizzy
dizzy(PLAN, 'Jackpot_Dizzy', HEIGHT, STILL, much=1.0)
# --- the tail out of the floor: lying, getting up and rolling ---------------------------------------------------------------------------
CLEAR = [(('tail',), [{'tail.00': a, 'tail.02': b, 'tail.04': c} for a, b, c in (((40, 0, 0), (20, 0, 0), (0, 0, 0)), ((-50, 0, 0), (-30, 0, 0), (0, 0, 0)), ((80, 0, 0), (40, 0, 0), (20, 0, 0)), ((-100, 0, 0), (-40, 0, 0), (-20, 0, 0)), ((0, 80, 0), (0, 40, 0), (0, 0, 0)), ((0, -80, 0), (0, -40, 0), (0, 0, 0)), ((40, 60, 0), (20, 40, 0), (0, 0, 0)), ((-40, 60, 0), (-20, 40, 0), (0, 0, 0)), ((0, 0, 50), (0, 0, 30), (0, 0, 20)), ((0, 0, -50), (0, 0, -30), (0, 0, -20)), ((150, 0, 0), (20, 0, 0), (0, 0, 0)))] + [{'tail.00': v, 'scale': {'tail.00': .45}} for v in ((0, 0, 0), (60, 0, 0), (-60, 0, 0), (130, 0, 0))],
          ['Jackpot_' + c for c in ('TechRollBack', 'Tech', 'LedgeRoll', 'TechRoll', 'RollBack', 'Roll', 'GetUpAttack_BackSpin', 'LieDown', 'Lie', 'GetUp', 'GetUpAttack_DiceThrow', 'GetUpTrip', 'DashAttack_TailSweep')])]

# arms that would cross to the other side in a single frame take three
for c in ['Jackpot_Capture_Cut']: PLAN[c].update(calm=['upperarm.r', 'lowerarm.r', 'hand.r', 'upperarm.l', 'lowerarm.l', 'hand.l'], passes=1)

# (lying and getting up hand over to each other: the tail comes through between the legs in all of them)
LYING = ['Jackpot_' + c for c in ('GetUpAttack_BackSpin', 'LieDown', 'Lie', 'GetUp', 'GetUpAttack_DiceThrow', 'GetUpTrip')]
CLEAR = [(p, w, [c for c in cs if c not in LYING]) for p, w, cs in CLEAR] + [(('tail',), [{'tail.00': (-110, 0, 0), 'tail.02': (-24, 0, 0), 'tail.04': (-10, 0, 0), 'scale': {'tail.00': .5}}], LYING)]
