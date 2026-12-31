# Darwin's banana shield, boots and downward punch (2026-12-30). New clips only, each made from a clip that stays as it is, so this one
# runs on the model in the game, again as often as you like:
#   python tools/anim/repose.py <darwin.glb> tools/anim/repose/darwin_kit.py <out.glb>
import math
HEIGHT = 24
PLAN = {}
STILL = ('Darwin_Idle', 0)

# --- the shield: heavy hands on a small thing. Turned over, prodded, a knob twisted, a shake; then a lazy underarm toss
R, L = (10.6, 10.4, -4.4), (10.8, 8.2, 1.2)
def two(f, r=(0, 0, 0), l=(0, 0, 0), head=(16, 0), **kw):
    return (f, dict({'at': (0, -.6, 0), 'chest': (10, 0, 0), 'hand.r': tuple(a + b for a, b in zip(R, r)), 'hand.l': tuple(a + b for a, b in zip(L, l)), 'face': head}, **kw))
PLAN['Darwin_Ward_Toss'] = dict(base=STILL, frames=64, keys=[
    two(7), two(12, (.2, 2.2, .4), (0, -.4, 0), (18, 6)), two(16, (.6, .2, .6), (0, -.4, 0), (22, 0)), two(20, (.2, 2.4, .2), (0, 0, 0), (18, -8)), two(24, (.6, .2, .8), (0, -.4, 0), (22, 0)),
    two(29, (0, .6, 1), (.4, 1.6, -.2), (14, 10), chest=(8, 8, 4)), two(34, (.4, -1, .2), (.2, 2.4, 0), (14, -10), chest=(8, -8, -4)), two(38, (.2, 1.4, .4), (0, 1.2, 0), (20, 0)),
    (45, {'at': (-1.2, -1.4, 0), 'chest': (4, 34, 0), 'hand.l': (-7.5, 8, 9), 'hand.r': (8, 10, -7), 'face': (4, 0)}, 'io'),
    (50, {'at': (2, -1.8, 0), 'chest': (16, -24, 0), 'hand.l': (15.5, 8, 4.5), 'hand.r': (-4, 9, -9), 'face': (8, 0)}, 'in'),
    (55, {'at': (1.6, -1.2, 0), 'chest': (8, -28, 0), 'hand.l': (13.5, 16, 3.5), 'hand.r': (-5, 9, -9), 'face': (2, 0)}, 'out')])

# --- none to throw: he pats for it, then up go both hands, to the camera (the game turns him round to face it)
UP = {'at': (0, .4, 0), 'chest': (-6, 0, 0), 'hand.r': (6, 13.4, -14), 'hand.l': (6, 13.4, 14), 'elbow.r': (-.4, -1, -.3), 'elbow.l': (-.4, -1, .3), 'fist.r': (-80, 0, 0), 'fist.l': (-80, 0, 0), 'head': (6, 0, 16)}
PLAN['Darwin_Ward_None'] = dict(base=STILL, frames=48, keys=[
    (5, {'chest': (12, 0, 0), 'hand.r': (6, 9, -3), 'hand.l': (6, 9, 3), 'head': (14, 0, 0)}), (9, {'chest': (12, 6, 0), 'hand.r': (3, 8, -7), 'hand.l': (3, 8, 7), 'head': (14, 10, 0)}),
    (16, UP, 'out'), (20, dict(UP, at=(0, 1, 0), **{'hand.r': (6, 15.2, -14.4), 'hand.l': (6, 15.2, 14.4), 'head': (4, 0, 18)})), (26, dict(UP, head=(4, 0, -12))), (32, dict(UP, at=(0, 1, 0), **{'head': (4, 0, -18), 'hand.r': (6, 15.2, -14.4), 'hand.l': (6, 15.2, 14.4)})), (36, UP)])

# --- up special in the air: straight down between his feet, square on to the camera
TUCK = {'foot.l': (2.5, 6.5, 7), 'foot.r': (-.5, 7.2, -7), 'knee.l': (1, 0, 1), 'knee.r': (1, 0, -1)}
PLAN['Darwin_Fist_Down'] = dict(base=('Darwin_Fall', 0), frames=45, plant=False, calm=['upperarm.r', 'lowerarm.r', 'hand.r', 'upperleg.l', 'lowerleg.l', 'upperleg.r', 'lowerleg.r'], passes=2, keys=[
    (7, dict(TUCK, chest=(-14, 0, 0), head=(16, 0, 0), **{'hand.r': (-1, 30, -4.5), 'hand.l': (6, 13, 9)}), 'out'), (10, dict(TUCK, chest=(-16, 0, 0), head=(18, 0, 0), **{'hand.r': (-2, 31, -4), 'hand.l': (6, 13, 9)})),
    (13, dict(TUCK, at=(0, -3.4, 0), chest=(20, 0, -16), head=(14, 0, 6), **{'hand.r': (1.4, -5, -1), 'hand.l': (-2, 21, 11)}), 'in'), (18, dict(TUCK, at=(0, -3.8, 0), chest=(22, 0, -16), head=(14, 0, 6), **{'hand.r': (1.4, -5.6, -1), 'hand.l': (-2, 22, 11)})),
    (26, {'foot.l': (1, .6, 3.4), 'foot.r': (-1, .4, -3.4), 'chest': (-4, 0, 0), 'head': (-10, 0, 0), 'hand.r': (3, 27, -6), 'hand.l': (3, 25, 8)}, 'out'), (34, {'chest': (-2, 0, 0), 'hand.r': (4, 20, -9), 'hand.l': (4, 20, 9)})])

# --- a boot: down on one knee over the foot, three heavy taps, then it goes on with a stamp
def boot(s):
    o, k = ('l', 1) if s == 'r' else ('r', -1)          # (the hand that hammers is the other side's)
    F = 6.4 if s == 'r' else 7.0
    low = {'at': (-1.2, -5.2, 0), 'hips': (10, 0, 0), 'chest': (24, 0, 0), 'foot.' + s: (F, 1.1, -3.4 * k), 'hand.' + s: (F - 1.2, 5.2, -7.0 * k), 'face': (34, 0)}
    up, hit = dict(low, **{'hand.' + o: (F + 1, 16.5, 4.2 * k), 'chest': (14, 10 * k, 0)}), dict(low, **{'hand.' + o: (F + 1.4, 5.4, -1.6 * k), 'chest': (28, -8 * k, 0)})
    keys = [(7, low)]
    for h in (14, 27, 40): keys += [(h - 5, up, 'out'), (h, hit, 'in'), (h + 2, hit)]
    keys += [(48, {'at': (-.6, .4, 0), 'chest': (-6, 0, 0), 'foot.' + s: (5, 6.5, -4 * k), 'hand.r': (3, 13, -11), 'hand.l': (3, 13, 11), 'face': (12, 0)}, 'out'),
             (52, {'at': (.8, -1.6, 0), 'chest': (12, 0, 0), 'foot.' + s: (4.5, 1.05, -4 * k), 'hand.r': (4, 8, -11), 'hand.l': (4, 8, 11), 'face': (4, 0)}, 'in')]
    return dict(base=STILL, frames=61, keys=keys)
PLAN['Darwin_Boot_R'], PLAN['Darwin_Boot_L'] = boot('r'), boot('l')

# --- boots on: the feet pull and the rest of him trails; then his own walk, on whatever holds him
FLY = {'at': (0, 0, 0), 'chest': (8, 0, 0), 'head': (-14, 0, 0), 'foot.l': (2.2, .2, 3.6), 'foot.r': (-1.4, .8, -3.4), 'hand.r': (2, 24, -11), 'hand.l': (3, 25, 11)}
PLAN['Darwin_Boots_Fly'] = dict(base=('Darwin_Fall', 0), frames=60, plant=False, hold=True, keys=[(5, {'chest': (30, 0, 0), 'hips': (16, 0, 0), 'foot.l': (4, 7, 4), 'foot.r': (3, 7.5, -4), 'hand.r': (7, 9, -5), 'hand.l': (7, 9, 5), 'head': (20, 0, 0)}, 'out'),
    (13, FLY), (28, dict(FLY, chest=(4, 6, 3), **{'hand.r': (1, 26, -12), 'hand.l': (4, 23, 12), 'foot.r': (-.4, .2, -3.4)})), (44, dict(FLY, chest=(10, -6, -3), **{'hand.r': (4, 23, -12), 'hand.l': (1, 26, 12), 'foot.l': (1.2, .8, 3.6)})), (59, FLY)])
PLAN['Darwin_Boots_Walk'] = dict(base='Darwin_Walk', frames=52, retime=[(0, 0), (8, 0), (51, 24)], keys=[(8, {'at': (0, 0, 0)}), (51, {'at': (0, 0, 0)})])
