# Echo: moves whose hit frame looked like the stance, made big. His arms and legs are short, so what is seen from far away is his
# whole body leaning, his wings and his ears: they carry every pose here.
HEIGHT = 15 * 0.8803      # (his profile's "fit", from echo_build.py: with the smaller ears the top of him is lower, and he is no bigger for it)


def wings(lift, back, tip=0, r=None):
    """where they are, not what is added. lift: 0 hangs folded, 60 level, 100 high; back: 85 straight behind him, -85 straight ahead
    (seen flat from the side: at 0 they are edge on and hardly show); r: the right one's own (lift, back, tip)"""
    a, b, c = r or (lift, back, tip)
    return {'wing.l=': (0, back, -lift), 'wing.r=': (0, -b, a), 'wingtip.l=': (0, 0, -tip), 'wingtip.r=': (0, 0, c)}


NOWINGS = {'wing.l=': None, 'wing.r=': None, 'wingtip.l=': None, 'wingtip.r=': None}


def ears(p, out=0): return {'ear.l': (p, 0, -out), 'ear.r': (p, 0, out)}


def J(*a, **k):
    d = {}
    for x in a: d.update(x)
    d.update({n.replace('_', '.'): v for n, v in k.items()}); return d


def feet(fl=(0, 0, 0), fr=(0, 0, 0)): return {'foot.l+': fl, 'foot.r+': fr}
def soles(p): return {'sole.l': (p, 0, 0), 'sole.r': (p, 0, 0)}


SPLIT = dict(lift=50, back=-88, tip=12, r=(26, 88, 12))     # a wing each way
PLAN = {
    # a straight punch he throws himself behind
    'Echo_Jab_1': dict(keys=[(2, J(wings(20, 40), ears(12), at=(-.8, -.15, 0), hips=(-12, 0, 0)), 'out'),
                             (4, J(wings(62, 118, 10, (62, 42, 10)), ears(-34), feet((1.0, 0, 0)), at=(1.4, -.3, 0), hips=(19, 0, 0), head=(-6, 0, 0)), 'in'),
                             (8, J(wings(54, 110, 6, (54, 36, 6)), ears(-24), feet((1.0, 0, 0)), at=(1.3, -.3, 0), hips=(17, 0, 0), head=(-6, 0, 0)))]),
    # the cross: wound back over his rear foot, then the right side of him, wing and all, comes round
    'Echo_Jab_2': dict(keys=[(2, J(wings(30, 60, 0, (50, 85, 10)), ears(16), at=(-1.2, -.4, 0), hips=(-16, -10, 0), chest=(0, -16, 0)), 'out'),
                             (5, J(wings(66, 14, 12, (50, -10, 14)), ears(-38), feet((1.2, 0, 0)), at=(1.7, -.5, 0), hips=(26, 12, 0), chest=(0, 8, 0)), 'in'),
                             (10, J(wings(58, 10, 8, (44, -6, 10)), ears(-28), feet((1.2, 0, 0)), at=(1.6, -.5, 0), hips=(23, 12, 0), chest=(0, 8, 0)))]),
    # a side kick: curled over the knee, then laid right back off it
    'Echo_Tilt_F': dict(keys=[(4, J(wings(30, 20), ears(-24), at=(-.5, -.4, 0), hips=(26, 0, 0)), 'out'),
                              (7, J(wings(72, 84, 16), ears(38), at=(1.2, .15, 0), hips=(-34, 0, 0), chest=(-6, 0, 0), foot_r=(6.6, 4.4, -.4), hand_r=(-1.8, 3.6, -2.2), hand_l=(-1.2, 5.4, 2.2)), 'in'),
                              (12, J(wings(64, 78, 10), ears(28), at=(1.2, .15, 0), hips=(-31, 0, 0), chest=(-6, 0, 0), foot_r=(6.5, 4.2, -.4), hand_r=(-1.7, 3.5, -2.2), hand_l=(-1.1, 5.3, 2.2))),
                              (17, J(at=(.4, -.2, 0), hips=(2, 0, 0), chest=(0, 0, 0), foot_r=None, hand_r=None, hand_l=None))]),
    # an uppercut out of a deep dip, wings thrown up behind the fist
    'Echo_Tilt_U': dict(keys=[(3, J(wings(24, 80), ears(-30, 10), at=(-.5, -.8, 0), hips=(32, 0, 0), chest=(8, 0, 0)), 'out'),
                              (5, J(wings(60, 85), ears(-40, 8), at=(.3, -.2, 0), hips=(4, 0, 0), chest=(0, 0, 0)), 'in'),
                              (7, J(wings(108, 58, 18), ears(10), at=(1.0, .35, 0), hips=(-6, 0, 0), chest=(-4, 0, 0), hand_r=(4.6, 8.8, -.6), head=(-8, 0, 0)), 'lin'),
                              (14, J(wings(98, 54, 12), ears(4), at=(.9, .3, 0), hips=(-5, 0, 0), chest=(-4, 0, 0), hand_r=(4.5, 8.6, -.6), head=(-6, 0, 0))),
                              (20, J(wings(40, 40), at=(.1, -.1, 0), hips=(2, 0, 0), chest=(0, 0, 0), hand_r=None))]),
    # low: nose to the floor behind the sweeping wing, the other one up as a balance
    'Echo_Tilt_D': dict(keys=[(4, J(ears(16), {'wing.l=': (0, 40, -40)}, at=(-.8, -.25, 0), hips=(-4, 0, 0)), 'out'), (9, J({'wing.l=': (0, 84, -88)}, ears(-34), at=(1.0, -.3, 0), hips=(20, 0, 0)), 'in'),
                              (13, J({'wing.l=': (0, 78, -78)}, ears(-26), at=(1.0, -.3, 0), hips=(18, 0, 0))), (21, J({'wing.l=': (0, 20, -20)}, ears(0), at=(.1, 0, 0), hips=(2, 0, 0)))]),
    # the clap: everything flung open behind him, then arms and wings slammed shut in front of a long lunge
    'Echo_Smash_F': dict(keys=[(8, J(wings(84, 82, 20), ears(28, 8), at=(-1.6, -.4, 0), hips=(-26, 0, 0)), 'out'),
                               (12, J(wings(90, 86, 24), ears(34, 10), at=(-1.8, -.45, 0), hips=(-30, 0, 0))),
                               (18, J(wings(38, -86, 16), ears(-48), feet((1.8, 0, 0)), at=(2.3, -.55, 0), hips=(26, 0, 0), hand_r=(7.6, 4.8, -.7), hand_l=(7.6, 4.8, .7)), 'in'),
                               (28, J(wings(34, -80, 10), ears(-36), feet((1.8, 0, 0)), at=(2.2, -.55, 0), hips=(23, 0, 0), hand_r=(7.4, 4.6, -.8), hand_l=(7.4, 4.6, .8))),
                               (40, J(wings(20, 10), ears(-6), feet(), at=(.4, -.1, 0), hips=(4, 0, 0), hand_r=None, hand_l=None))]),
    # coiled right down with the wings wrapped round him, then as tall as he goes
    'Echo_Smash_U': dict(keys=[(7, J(wings(12, -58), ears(-40, 14), at=(0, -.85, 0), hips=(20, 0, 0)), 'out'), (10, J(wings(12, -64), ears(-46, 16), at=(0, -.95, 0), hips=(24, 0, 0))),
                               (15, J(wings(116, 60, 20), ears(18), feet((0, .5, 0), (0, .5, 0)), soles(32), at=(.3, .55, 0), hips=(-10, 0, 0), hand_r=(2.4, 9.4, -2.6), hand_l=(2.4, 9.4, 2.6)), 'in'),
                               (24, J(wings(106, 56, 14), ears(12), feet((0, .45, 0), (0, .45, 0)), soles(28), at=(.3, .5, 0), hips=(-9, 0, 0), hand_r=(2.4, 9.2, -2.7), hand_l=(2.4, 9.2, 2.7))),
                               (36, J(wings(20, 14), ears(0), feet(), soles(0), at=(0, -.2, 0), hips=(4, 0, 0), hand_r=None, hand_l=None))]),
    # knee as high as it goes on a stretched body, then a stomp that flattens him, a wing thrown out each way over the two shockwaves
    'Echo_Smash_D': dict(keys=[(7, J(wings(96, 76, 14), ears(6), at=(-.5, .15, 0), hips=(-20, 0, 0), foot_r=(3.8, 4.6, -.9)), 'out'),
                               (10, J(wings(104, 78, 16), ears(10), at=(-.6, .18, 0), hips=(-24, 0, 0), foot_r=(3.9, 5.0, -.9))),
                               (15, J(wings(**SPLIT), ears(-30, 26), feet((-1.7, 0, .2)), at=(.5, -.85, 0), hips=(24, 0, 0), foot_r=(3.4, .66, -1.6)), 'in'),
                               (28, J(wings(42, -80, 8, (20, 80, 8)), ears(-22, 20), feet((-1.7, 0, .2)), at=(.5, -.8, 0), hips=(20, 0, 0), foot_r=(3.4, .66, -1.6))),
                               (40, J(wings(14, 10), ears(0), feet(), at=(.1, -.2, 0), hips=(4, 0, 0), foot_r=None))]),
    # opened wide for a moment, then shut tight in his own wings behind the bubble, and burst open again
    'Echo_Air_N': dict(plant=False, keys=[(3, J(wings(80, 70, 16), ears(-20), hips=(-18, 0, 0)), 'out'), (6, J(wings(20, -66, 10), ears(-52, 6), hips=(4, 0, 0), chest=(10, 0, 0), at=(0, .2, 0)), 'in'),
                                          (21, J(wings(26, -60, 8), ears(-46, 6), hips=(8, 0, 0), chest=(8, 0, 0), at=(0, .2, 0))),
                                          (26, J(wings(80, 60, 16), ears(16), hips=(-18, 0, 0), chest=(-10, 0, 0), at=(0, .2, 0)), 'out')]),
    # both heels straight down, wings and ears dragged straight up
    'Echo_Air_D': dict(plant=False, keys=[(6, J(wings(40, 60), ears(-14), feet((.6, 1.0, 0), (.6, 1.0, 0)), hips=(16, 0, 0), at=(0, .4, 0)), 'out'),
                                          (13, J(wings(118, 66, 16), ears(26, -4), soles(14), hips=(-14, 0, 0), at=(-.4, .5, 0), foot_l=(1.7, -.4, .55), foot_r=(1.7, -.4, -.55), hand_l=(.2, 7.8, 3.0), hand_r=(.2, 7.8, -3.0)), 'in'),
                                          (36, J(wings(110, 62, 12), ears(22, -4), soles(14), hips=(-12, 0, 0), at=(-.4, .5, 0), foot_l=(1.7, -.4, .55), foot_r=(1.7, -.4, -.55), hand_l=(.2, 7.6, 3.0), hand_r=(.2, 7.6, -3.0)))]),
    # curled over the charge, then thrown open: one arm and one wing each way, like the two waves
    'Echo_Resonance': dict(keys=[(8, J(wings(16, -60, 6), ears(-34, 6), at=(0, -.6, 0), hips=(20, 0, 0)), 'out'),
                                 (13, J(wings(16, -66, 6), ears(-40, 8), at=(0, -.7, 0), hips=(24, 0, 0))),
                                 (15, J(wings(62, -44, 14, (62, 44, 14)), ears(12, 16), feet((.9, 0, 0), (-.9, 0, 0)), at=(0, -.3, 0), hips=(-10, 0, 0), chest=(-10, -46, 0), hand_l=(5.6, 5.0, .6), hand_r=(-3.4, 5.0, -.6), face=(-8, 0)), 'in'),
                                 (27, J(wings(54, -40, 10, (54, 40, 10)), ears(8, 12), feet((.9, 0, 0), (-.9, 0, 0)), at=(0, -.3, 0), hips=(-8, 0, 0), chest=(-8, -42, 0), hand_l=(5.4, 4.8, .7), hand_r=(-3.2, 4.8, -.7), face=(-6, 0))),
                                 (38, J(wings(14, 12), ears(0), feet(), at=(0, -.1, 0), hips=(2, 0, 0), chest=(0, 0, 0), hand_l=None, hand_r=None, face=None))]),
    # a discus throw: wound back over the rear foot, let go off the front one
    'Echo_Sonar_Disc': dict(keys=[(8, J(wings(50, -40, 6, (60, 85, 10)), ears(24), at=(-1.4, -.4, 0), hips=(-18, -16, 0), chest=(0, -14, 0)), 'out'),
                                  (13, J(wings(66, 20, 14, (56, 0, 14)), ears(-42), feet((1.6, 0, 0)), at=(2.0, -.5, 0), hips=(28, 8, 0), hand_r=(7.0, 5.0, -.4)), 'in'),
                                  (22, J(wings(58, 16, 10, (48, 0, 10)), ears(-30), feet((1.6, 0, 0)), at=(1.9, -.5, 0), hips=(25, 8, 0), hand_r=(6.8, 4.8, -.4))),
                                  (31, J(wings(18, 14), ears(0), feet(), at=(.4, -.1, 0), hips=(4, 0, 0), chest=(0, 0, 0), hand_r=None))]),
    # the drop: the same two heels down as his down air, held longer
    'Echo_Thunder_Drop': dict(plant=False, keys=[(14, J(wings(30, 80), ears(-10), at=(0, .3, 0)), 'out'),
                                                  (22, J(wings(118, 66, 16), ears(28, -4), soles(14), hips=(-14, 0, 0), foot_l=(1.7, -.3, .55), foot_r=(1.7, -.3, -.55), hand_l=(.2, 7.8, 3.0), hand_r=(.2, 7.8, -3.0)), 'in'),
                                                  (58, J(wings(110, 62, 12), ears(24, -4), soles(14), hips=(-12, 0, 0), foot_l=(1.7, -.3, .55), foot_r=(1.7, -.3, -.55), hand_l=(.2, 7.6, 3.0), hand_r=(.2, 7.6, -3.0)))]),
    # both landings: flat down, a wing thrown out each way
    'Echo_Thunder_Drop_Land': dict(keys=[(1, J(wings(**SPLIT), ears(-34, 28), at=(0, -.5, 0), hips=(12, 0, 0)), 'lin'), (12, J(wings(42, -80, 8, (20, 80, 8)), ears(-24, 20), at=(0, -.45, 0), hips=(10, 0, 0))), (24, J(wings(14, 12), ears(0), at=(0, 0, 0), hips=(0, 0, 0)))]),
    'Echo_Air_D_Land': dict(keys=[(1, J(wings(**SPLIT), ears(-30, 24), at=(0, -.4, 0), hips=(10, 0, 0)), 'lin'), (8, J(wings(42, -80, 8, (20, 80, 8)), ears(-20, 16), at=(0, -.35, 0), hips=(8, 0, 0))), (16, J(wings(14, 12), ears(0), at=(0, 0, 0), hips=(0, 0, 0)))]),
}

# the wing gust: the wings themselves do the pushing
PLAN['Echo_Jab_3'] = dict(keys=[(9, J(wings(104, 74, 16), ears(24), chest=(-8, 0, 0)), 'out'), (13, J(wings(48, -80, 14), ears(-40), at=(0, 0, 0), hips=(8, 0, 0), chest=(4, 0, 0)), 'in'), (20, J(wings(30, -62, 8), ears(-26), hips=(6, 0, 0), chest=(2, 0, 0))), (29, J(wings(16, 12), ears(0), hips=(0, 0, 0), chest=(0, 0, 0)))])

# --- getting hit (reacts.py): his wings and ears are flung the way he isn't going -----------------------------------------------------
from reacts import reacts, dizzy, slump
FLUNG = {'front': ((78, -52), 34), 'back': ((96, 84), -40), 'above': ((104, 40), 26), 'below': ((8, 30), -30), 'air': ((66, -58), 30), 'launch': ((92, -40), 40)}


def flung(phase, k):
    (a, b), e = FLUNG[phase]; w = max(.0, k); return J(wings(10 + (a - 10) * w, 12 + (b - 12) * w, 14 * w), ears(e * k, 16 * w))


PLAN.update(reacts('Echo', HEIGHT, 'Echo_Stance', 'Echo_Lie_Down', dict(torso=1.1, arms=1.0, legs=.8, head=.75), flung))
STILL = ('Echo_Stance', 0)
dizzy(PLAN, 'Echo_Dizzy', HEIGHT, STILL, lambda k: J(wings(20 + 26 * k, 50, 0, (20 - 26 * k, 50, 0)), ears(-34, 22)), .9)
slump(PLAN, 'Echo_ShieldBreak', HEIGHT, STILL, lambda k: J(wings(20 + 80 * k, 70 - 100 * k, 16 * k), ears(-30 + 60 * k, 20)))
# held: off the ground by the scarf, kicking and beating his wings; hit there: folded round it; thrown: laid out
u = HEIGHT / 20
HELD = dict(at=(-.4, 1.0, 0), hips=(-14, 0, 0), chest=(-10, 0, 0), head=(-14, 0, 0))
PLAN['Echo_Captured'] = dict(base=STILL, frames=31, plant=False, loop=True, keys=[
    (0, J(wings(90, 60, 10), ears(-30, 14), feet((2.0, 1.4, 0), (.2, .4, 0)), {'hand.r+': (1.4, 2.6, .9), 'hand.l+': (1.2, 2.4, -.9)}, **HELD)),
    (8, J(wings(44, 74), ears(-20, 18), feet((.8, .6, 0), (1.4, 1.2, 0)), {'hand.r+': (1.6, 2.8, .7), 'hand.l+': (1.0, 2.2, -.7)}, **dict(HELD, hips=(-8, 0, 8)))),
    (15, J(wings(92, 60, 10), ears(-30, 14), feet((.2, .4, 0), (2.0, 1.4, 0)), {'hand.r+': (1.2, 2.4, .9), 'hand.l+': (1.4, 2.6, -.9)}, **HELD)),
    (23, J(wings(44, 74), ears(-20, 18), feet((1.4, 1.2, 0), (.8, .6, 0)), {'hand.r+': (1.0, 2.2, .7), 'hand.l+': (1.6, 2.8, -.7)}, **dict(HELD, hips=(-8, 0, -8)))),
    (30, J(wings(90, 60, 10), ears(-30, 14), feet((2.0, 1.4, 0), (.2, .4, 0)), {'hand.r+': (1.4, 2.6, .9), 'hand.l+': (1.2, 2.4, -.9)}, **HELD))])
PLAN['Echo_CapturedHit'] = dict(base=STILL, frames=17, plant=False, hold=True, keys=[
    (0, J(wings(70, -30), ears(30, 10), feet((2.4, 1.8, 0), (2.8, 2.0, 0)), {'hand.r+': (2.4, .4, .6), 'hand.l+': (2.4, .4, -.6)}, at=(-.8, 1.0, 0), hips=(-20, 0, 0), chest=(34, 0, 0), head=(24, 0, 0))),
    (5, J(wings(80, -50), ears(40, 14), feet((3.0, 2.2, 0), (3.4, 2.4, 0)), {'hand.r+': (3.0, .8, .6), 'hand.l+': (3.0, .8, -.6)}, at=(-1.2, 1.0, 0), hips=(-26, 0, 0), chest=(42, 0, 0), head=(30, 0, 0)), 'out'),
    (16, J(wings(90, 60, 10), ears(-30, 14), feet((2.0, 1.4, 0), (.2, .4, 0)), {'hand.r+': (1.4, 2.6, .9), 'hand.l+': (1.2, 2.4, -.9)}, **HELD))])
PLAN['Echo_Thrown'] = dict(PLAN['Echo_Launch'], loop=False, hold=True)
PLAN['Echo_HitHeavy'] = PLAN['Echo_Hit_Stagger']

# the bigger wings (echo_build.py) kept off the floor: raised, or folded round him, and where nothing else will do (tuck rolls) drawn in small
CLEAR = [(('wing',), [wings(70, 70), wings(100, 50), wings(20, -60), wings(110, 20)] + [dict(wings(l, b), scale={'wing.l': k, 'wing.r': k}) for k in (.6, .42) for l, b in ((90, 40), (20, -60))], None)]
AIR = ('Echo_Launch', 'Echo_Hit_Air', 'Echo_Captured', 'Echo_CapturedHit', 'Echo_ShieldBreak', 'Echo_Air', 'Echo_Fall', 'Echo_Fall_Tired', 'Echo_Flap', 'Echo_Flap_Last', 'Echo_Air_N', 'Echo_Air_F', 'Echo_Air_B', 'Echo_Air_U', 'Echo_Air_D', 'Echo_Sonic_Ascent', 'Echo_Phase_Glide', 'Echo_Fall_Helpless',
       'Echo_Tumble', 'Echo_Thrown', 'Echo_Thrown_Up', 'Echo_Super_Lockdown', 'Echo_Final_Cataclysm', 'Echo_Thunder_Drop', 'Echo_Hang', 'Echo_LedgeCatch', 'Echo_LedgeJump', 'Echo_LedgeTrumped', 'Echo_LedgeGetup', 'Echo_Ledge_Claw')
PLAN['Echo_Get_Up_Down'] = dict(calm=['hand.r', 'hand.l', 'upperarm.r', 'upperarm.l'])

# arms that would cross to the other side in a single frame take three
for c in ('Echo_Thunder_Drop', 'Echo_Tilt_F', 'Echo_Jab_2'): PLAN[c].update(calm=['upperarm.r', 'lowerarm.r', 'wrist.r', 'upperarm.l', 'lowerarm.l', 'wrist.l'], passes=1)
PLAN['Echo_Smash_D'].update(calm=['upperleg.r', 'lowerleg.r', 'foot.r'], passes=1)

W = ['wing.l', 'wing.r', 'wingtip.l', 'wingtip.r']
for c in ('Echo_Thunder_Drop_Land', 'Echo_Air_D_Land'): PLAN[c].update(calm=W, passes=3)
PLAN['Echo_Jab_2']['calm'] += ['wingtip.r', 'wingtip.l']; PLAN['Echo_Thunder_Drop'].update(passes=2)
