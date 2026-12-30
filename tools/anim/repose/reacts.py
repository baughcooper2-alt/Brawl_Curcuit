# Getting hit, for fighters who only had "hit" and "hitHeavy": from the front, behind, above, below, in the air, staggering, launched;
# a push-apart out of a grab; and falling on their face. FighterView plays each as soon as models.json names it (states hitFront ...).
# Every fighter has the same causes and their own way of taking them: `do` says how much each part gives, `extra(phase, k)` moves what only they have.
# A hit clip is read like this: 2-3 frames to the worst of it, a slow give until about a third, then the way back, a little past the stance.
def mul(d, k): return {p: v if v is None else tuple(x * k for x in v) for p, v in d.items()}


def reacts(name, H, idle, prone, do, extra=lambda phase, k: {}, want=()):
    u, T, A, L, D = H / 20., do.get('torso', 1), do.get('arms', 1), do.get('legs', 1), do.get('head', 1)
    def pose(phase, k=1, at=(0, 0, 0), hips=0, side=0, chest=0, twist=0, head=0, nod=0, r=(0, 0, 0), l=(0, 0, 0), fr=(0, 0, 0), fl=(0, 0, 0), **more):
        d = {'at': tuple(x * u * k for x in at), 'hips': (hips * T * k, twist * .4 * T * k, side * T * k), 'chest': (chest * T * k, twist * T * k, side * .6 * T * k), 'head': (head * D * k, nod * D * k, side * .5 * D * k),
             'hand.r+': tuple(x * u * A * k for x in r), 'hand.l+': tuple(x * u * A * k for x in l), 'foot.r+': tuple(x * u * L * k for x in fr), 'foot.l+': tuple(x * u * L * k for x in fl)}
        d.update({p: tuple(x * k for x in v) for p, v in more.items()}); d.update(extra(phase, k)); return d
    st = (idle, 0); P = {}
    def hit(clip, phase, n=27, **worst):
        P[f'{name}_{clip}'] = dict(base=st, frames=n, keys=[(0, pose(phase, .45, **worst)), (3, pose(phase, 1, **worst), 'out'), (9, pose(phase, .84, **worst)), (n - 8, pose(phase, .1, **worst)), (n - 4, pose(phase, -.05, **worst))])
    # knocked back over the heels: head first, arms left behind out in front, a foot thrown back to catch it
    hit('Hit_Front', 'front', at=(-1.6, -.5, 0), hips=-10, chest=-16, head=-24, twist=16, side=6, r=(3.2, 2.4, -1.2), l=(3.6, 1.2, 1.4), fr=(-2.2, .0, -.3))
    # struck between the shoulders: the chest goes on without the head, back bent like a bow, arms flung behind, a step to stay up
    hit('Hit_Back', 'back', at=(1.6, -.5, 0), hips=22, chest=-30, head=-38, twist=-10, r=(-3.6, 2.2, -1.8), l=(-3.2, 2.8, 1.8), fl=(2.4, 0, .3))
    # driven down: knees go, the head sinks between the shoulders, elbows out
    hit('Hit_Above', 'above', at=(0, -2.6, 0), hips=20, chest=22, head=26, side=5, r=(.6, 1.6, -2.6), l=(.6, 1.6, 2.6), fr=(-.8, 0, -.9), fl=(.8, 0, .9))
    # lifted off the heels: chin up, back stretched, arms hanging behind the rest of them
    hit('Hit_Below', 'below', at=(-.4, .5, 0), hips=-8, chest=-12, head=-30, r=(-1.6, -2.0, -1.4), l=(-1.2, -2.0, 1.4), **{'sole.r': (28, 0, 0), 'sole.l': (28, 0, 0)})
    # in the air: folded round the blow, arms and legs trailing it
    hit('Hit_Air', 'air', at=(0, 1.0, 0), hips=-24, chest=30, head=22, twist=14, side=-6, r=(3.8, 1.8, -1.0), l=(3.4, 2.8, 1.0), fr=(3.2, 2.6, -.4), fl=(2.2, 1.6, .5)); P[f'{name}_Hit_Air']['plant'] = False
    # a heavy one on the ground: bent back double, then two stumbling steps with the arms going round before the feet are under them again
    a = dict(at=(-2.0, -1.0, 0), hips=-13, chest=-15, head=-20, twist=24, side=10, r=(3.6, 4.0, -1.6), l=(4.2, 1.6, 1.8), fr=(-3.2, 0, -.5))
    b = dict(at=(-1.2, -1.8, 0), hips=16, chest=14, head=18, twist=-22, side=-12, r=(-2.4, 3.4, -3.0), l=(2.6, -.4, 2.4), fr=(-3.0, 0, -.6), fl=(-1.4, 1.4, .3))
    c = dict(at=(-.4, -1.0, 0), hips=-8, chest=-8, head=-10, twist=12, side=8, r=(1.8, 1.0, -2.0), l=(-1.8, 3.0, 2.6), fr=(-1.0, .8, -.4), fl=(-1.2, 0, .5))
    P[f'{name}_Hit_Stagger'] = dict(base=st, frames=41, keys=[(0, pose('front', .5, **a)), (3, pose('front', 1, **a), 'out'), (10, pose('front', .9, **a)), (18, pose('above', 1, **b)), (26, pose('front', .8, **c)), (35, pose('above', .15, **b))])
    # flying: laid out behind the hips, everything dragging; the game turns the whole body and flails the limbs on top
    a = dict(at=(0, 1.6, 0), hips=-52, chest=-14, head=-22, twist=8, r=(1.4, 5.2, -2.4), l=(2.4, 4.4, 2.6), fr=(2.6, 1.8, -.8), fl=(3.4, .8, .8)); b = dict(a, twist=-8, r=(2.4, 4.4, -2.6), l=(1.4, 5.2, 2.4), fr=(3.4, .8, -.8), fl=(2.6, 1.8, .8), head=-14)
    P[f'{name}_Launch'] = dict(base=st, frames=31, plant=False, loop=True, keys=[(0, pose('launch', 1, **a)), (15, pose('launch', .92, **b)), (30, pose('launch', 1, **a))])
    release(P, name, st, pose)
    face_fall(P, name, H, prone)
    return {k: v for k, v in P.items() if not want or k[len(name) + 1:] in want}


def release(P, name, st, pose):
    # breaking free: both arms burst up through the hold, and a hop back out of it
    w = dict(at=(-.4, -1.2, 0), hips=16, chest=14, head=16, r=(.8, .8, 1.0), l=(.8, .8, -1.0)); o = dict(at=(-1.4, .1, 0), hips=-16, chest=-18, head=-12, r=(.6, 5.4, -3.6), l=(.6, 5.4, 3.6), fr=(-2.4, 0, -.4)); s = dict(at=(-1.0, -1.2, 0), hips=8, chest=6, head=-4, r=(1.6, .8, -1.2), l=(1.6, .8, 1.2), fr=(-2.0, 0, -.4))
    P[f'{name}_Capture_Cut'] = dict(base=st, frames=31, keys=[(0, pose('above', .7, **w)), (3, pose('above', 1, **w), 'out'), (7, pose('front', 1, **o), 'in'), (13, pose('front', .85, **o)), (20, pose('above', .8, **s)), (27, pose('above', .1, **s))])
    # the hold knocked open: hands thrown off up and apart, a step back over the rear foot
    o = dict(at=(-1.8, -.4, 0), hips=-18, chest=-14, head=-16, twist=-14, side=-5, r=(1.4, 5.0, -2.8), l=(2.2, 3.4, 2.8), fr=(-2.8, 0, -.5)); s = dict(at=(-1.2, -1.2, 0), hips=10, chest=8, head=2, twist=8, r=(-1.0, 1.4, -1.8), l=(1.6, .2, 1.4), fr=(-2.4, 0, -.5))
    P[f'{name}_Catch_Cut'] = dict(base=st, frames=31, keys=[(0, pose('front', .5, **o)), (4, pose('front', 1, **o), 'out'), (11, pose('front', .85, **o)), (19, pose('above', .8, **s)), (27, pose('above', .1, **s))])


def face_fall(P, name, H, prone):
    # flat on the front in one go: chest and chin land, the legs whip up behind and slap down after them
    u = H / 20.
    P[f'{name}_Lie_Fall_Front'] = dict(base=(prone, 0), frames=27, plant=False, keys=[
        (0, {'at': (0, 3.6 * u, 0), 'hips': (-30, 0, 0), 'chest': (-16, 0, 0), 'head': (-18, 0, 0), 'hand.r+': (1.6 * u, 1.6 * u, -.6 * u), 'hand.l+': (1.6 * u, 1.6 * u, .6 * u), 'foot.r+': (0, 0, 0), 'foot.l+': (0, 0, 0)}),
        (3, {'at': (0, .3 * u, 0), 'hips': (3, 0, 0), 'chest': (0, 0, 0), 'head': (8, 0, 0), 'hand.r+': (0, .1 * u, 0), 'hand.l+': (0, .1 * u, 0), 'foot.r+': (.8 * u, 2.6 * u, 0), 'foot.l+': (1.0 * u, 3.2 * u, 0)}, 'in'),
        (8, {'at': (0, 1.2 * u, 0), 'hips': (-5, 0, 0), 'chest': (-8, 0, 0), 'head': (-14, 0, 0), 'hand.r+': (.2 * u, .5 * u, -.2 * u), 'hand.l+': (.2 * u, .5 * u, .2 * u), 'foot.r+': (.2 * u, .8 * u, 0), 'foot.l+': (.3 * u, 1.2 * u, 0)}, 'out'),
        (12, {'at': (0, 0, 0), 'hips': (0, 0, 0), 'chest': (0, 0, 0), 'head': (4, 0, 0), 'hand.r+': (0, 0, 0), 'hand.l+': (0, 0, 0), 'foot.r+': (0, .3 * u, 0), 'foot.l+': (0, .4 * u, 0)}, 'in'),
        (16, {'head': (-3, 0, 0), 'at': (0, .25 * u, 0), 'foot.r+': (0, 0, 0), 'foot.l+': (0, 0, 0)}, 'out')])


def dizzy(P, clip, H, st, extra=lambda k: {}, much=1):
    # out on their feet. The game sways to and fro through the middle of the clip (a quarter to two thirds of it): back over one heel, down through a
    # slump with the arms hanging, over the other
    u = H / 20.
    def at(side, low, k=1):
        k *= much
        d = {'at': (-.6 * u * k, -(1.0 + 1.5 * low) * u, 1.0 * side * u * k), 'hips': ((-9 + 24 * low) * k, 14 * side * k, -13 * side * k), 'chest': ((-6 + 20 * low) * k, 8 * side * k, -10 * side * k), 'head': ((-16 + 44 * low) * k, -18 * side * k, -24 * side * k),
             'hand.r+': ((1.4 + low) * u, (-1.4 - .8 * low) * u, (.6 - .9 * side) * u), 'hand.l+': ((.4 + 1.6 * low) * u, (-1.4 - .8 * low) * u, (-.6 - .9 * side) * u), 'foot.r+': (-.5 * u, 0, -.9 * u), 'foot.l+': (.5 * u, 0, .9 * u)}
        d.update(extra(side)); return d
    P[clip] = dict(base=st, frames=61, hold=True, keys=[(0, at(.2, .8)), (15, at(1, .1)), (27, at(0, 1)), (39, at(-1, .1)), (60, at(-.2, .8))])


def slump(P, clip, H, st, extra=lambda k: {}):
    # the shield gone: thrown up off the feet, arms and legs flung wide, chest to the sky, then folding over on the way down
    u = H / 20.
    P[clip] = dict(base=st, frames=41, plant=False, hold=True, keys=[
        (0, dict({'at': (0, 0, 0), 'hips': (10, 0, 0), 'chest': (14, 0, 0), 'head': (18, 0, 0)}, **extra(0))),
        (5, dict({'at': (0, 1.6 * u, 0), 'hips': (-34, 0, 0), 'chest': (-26, 0, 0), 'head': (-34, 0, 0), 'hand.r+': (-1.4 * u, 5.4 * u, -3.4 * u), 'hand.l+': (-.6 * u, 5.8 * u, 3.4 * u), 'foot.r+': (2.6 * u, .8 * u, -1.6 * u), 'foot.l+': (1.4 * u, -.2 * u, 1.6 * u)}, **extra(1)), 'out'),
        (18, dict({'at': (0, 1.8 * u, 0), 'hips': (-26, 0, 8), 'chest': (-20, 0, 0), 'head': (-28, 0, 10), 'hand.r+': (-.4 * u, 4.4 * u, -3.0 * u), 'hand.l+': (.4 * u, 4.8 * u, 3.0 * u), 'foot.r+': (2.2 * u, .6 * u, -1.4 * u), 'foot.l+': (1.6 * u, .2 * u, 1.4 * u)}, **extra(.8))),
        (40, dict({'at': (0, .2 * u, 0), 'hips': (16, 0, -6), 'chest': (22, 0, 0), 'head': (34, 0, -10), 'hand.r+': (1.4 * u, -1.0 * u, -.4 * u), 'hand.l+': (1.6 * u, -1.2 * u, .4 * u), 'foot.r+': (-.4 * u, .4 * u, -.4 * u), 'foot.l+': (.4 * u, .6 * u, .4 * u)}, **extra(.1)))])
