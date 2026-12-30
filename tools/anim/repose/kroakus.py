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

# --- the end of Thousand Cuts, the Jade Fall (2026-12-30): over their head, six hand signs, both arms up for the kunai, down with it, and one last sign
# to break it. The frames are the move's own (kroakus.json, "fall"). His hands are empty: the pose he waits in has the crescent out.
UP = {'foot.r': (-2.4, 3.4, -3.2), 'foot.l': (3.4, 5.0, 3.4), 'knee.r': (.9, -.2, -.5), 'knee.l': (.9, .3, .6), 'hips': (6, 0, 0)}
def sign(f, r, l, fr=(0, 0, 0), fl=(0, 0, 0), chest=(6, 0, 0), face=(12, 0), at=(0, 0, 0)):
    p = dict(UP, at=at, chest=chest, face=face, **{'hand.r': r, 'hand.l': l, 'fist.r': fr, 'fist.l': fl, 'elbow.r': (-.2, -.5, -1), 'elbow.l': (-.2, -.5, 1)})
    q = dict(p, **{'at': (at[0], at[1] - .5, at[2]), 'hand.r': (r[0] - .5, r[1] - .5, r[2]), 'hand.l': (l[0] - .5, l[1] - .5, l[2])})
    return [(f - 1, p, 'in'), (f + 2, q, 'out'), (f + 6, p)]      # (snaps in, gives a little, and stands: each one can be read)
SIGNS = [((6.0, 11.0, -.9), (6.0, 11.0, .9), (-40, 0, 0), (-40, 0, 0), (4, 0, 0)), ((5.4, 14.6, -1.6), (5.4, 8.6, 1.6), (-60, 0, 0), (40, 0, 0), (4, 0, -6)),
         ((5.4, 12.0, 3.0), (6.4, 12.0, -3.0), (-50, 0, 25), (-50, 0, -25), (8, 0, 0)), ((6.0, 9.0, -4.6), (6.0, 12.4, 4.6), (10, 30, 0), (10, -30, 0), (6, 0, 8)),
         ((3.4, 16.8, -3.6), (3.4, 16.8, 3.6), (-50, 0, -40), (-50, 0, 40), (-8, 0, 0)), ((5.8, 13.0, -.9), (5.8, 13.0, .9), (-70, 0, 0), (-70, 0, 0), (12, 0, 0))]
fall = [(90, dict(UP, at=(0, 1.5, 0), chest=(20, 0, 0), face=(20, 0), **{'hand.r': (4.6, 9.4, -5.4), 'hand.l': (4.6, 9.4, 5.4)}))]
for i, (r, l, fr, fl, ch) in enumerate(SIGNS): fall += sign(104 + 12 * i, r, l, fr, fl, ch, (14, 0), (0, .3 * (i % 2), 0))
OPEN = dict(UP, at=(-.6, 1.2, 0), chest=(-16, 0, 0), face=(-22, 0), **{'hand.r': (1.6, 17.6, -5.6), 'hand.l': (1.6, 17.6, 5.6), 'fist.r': (-30, 0, 0), 'fist.l': (-30, 0, 0), 'elbow.r': (-.4, -.4, -1), 'elbow.l': (-.4, -.4, 1), 'foot.r': (-3, 2.6, -3.4), 'foot.l': (1.6, 3.8, 3.6)})
DOWN = dict(UP, at=(1.4, -1.6, 0), chest=(34, 18, 0), face=(38, 0), **{'hand.r': (7.6, 5.4, -1.6), 'hand.l': (-3.4, 9.6, 5.8), 'fist.r': (50, 0, 0), 'fist.l': (0, 0, 0), 'elbow.r': (-.4, .2, -1), 'elbow.l': (-.6, .6, 1), 'foot.r': (-4.6, 4.4, -3.2), 'foot.l': (2.4, 5.6, 3.2)})
fall += [(176, dict(OPEN, at=(0, -1.0, 0), chest=(18, 0, 0), **{'hand.r': (4.4, 8.4, -2.6), 'hand.l': (4.4, 8.4, 2.6), 'face': (18, 0)})), (186, OPEN, 'out'), (200, dict(OPEN, at=(-.6, .6, 0))), (214, dict(OPEN, at=(-1.0, 1.8, 0), chest=(-22, -8, 0))),
         (220, dict(OPEN, at=(-1.2, 2.0, 0), chest=(-24, -12, 0))), (226, DOWN, 'in'), (230, dict(DOWN, at=(1.6, -2.2, 0), chest=(38, 20, 0)), 'out'), (246, DOWN)]
B6 = sign(262, *SIGNS[5][:4], (16, 0, 0), (24, 0), (0, .4, 0)); fall += [(254, dict(B6[0][1], **{'hand.r': (4.0, 12.4, -5.4), 'hand.l': (4.0, 12.4, 5.4)}))] + B6[:2] + [
         (276, dict(B6[0][1])), (292, dict(UP, at=(0, 0, 0), chest=(4, 0, 0), face=(6, 0), **{'hand.r': (3.4, 10.4, -5.6), 'hand.l': (3.4, 10.4, 5.6), 'foot.r': (-1.2, 1.8, -3.6), 'foot.l': (1.6, 2.6, 3.6)}))]
PLAN['Kroakus_FinalSmash_JadeFall'] = dict(base=('Kroakus_FinalSmash_ThousandCuts', 97), frames=321, plant=False, hold=True, keys=fall)
