"""What shows round Cairn's moves: which brace leaves a trail and when, where crystal breaks off, and how big his crystals stand for how full the bar is.
Data only: the previews draw it now, the game would read the same. Frames are the move's own. Nothing here writes to the game."""
import numpy as np

BLUE, TEAL, GREEN = (0.03, 0.22, 1.0), (0.02, 0.72, 0.90), (0.20, 1.0, 0.55)               # a trail runs blue at the tail to green at the brace

# move: [(hand, first frame, last frame)]. Only what he swings with a brace, plus the fists that carry crystal
TRAILS = {
    'jab1': [('R', 4, 10)], 'jab2': [('R', 4, 10)], 'jab3': [('L', 5, 11)], 'jab4': [('L', 5, 11)], 'ftilt': [('L', 10, 16)], 'utilt': [('L', 8, 15)], 'dtilt': [('L', 8, 15), ('R', 8, 15)],
    'fsmash': [('L', 22, 30)], 'usmash': [('L', 19, 26), ('R', 19, 26)], 'fair': [('R', 14, 22)], 'uair': [('L', 9, 16), ('R', 9, 16)], 'nair': [('R', 6, 30)],
    'pummel': [('R', 6, 11)], 'fthrow': [('R', 16, 25)], 'uthrow': [('L', 17, 25), ('R', 17, 25)], 'dthrow': [('L', 39, 46)], 'sspecial': [('L', 20, 28)], 'dspecial': [('L', 22, 29), ('R', 22, 29)],
    'dspecialAir': [('L', 14, 24), ('R', 14, 24)], 'getupAttackDown': [('R', 13, 30), ('L', 13, 30)], 'ledgeAttack': [('L', 24, 28), ('R', 24, 28)],
}
# move: [(frame, where, how many pieces, how big, needs crystal)]: where is a bone, 'back' (the split in his shell), 'floor' or a place (forward, up) in metres
BURSTS = {
    'jab5': [(12, 'head', 7, .8, True)], 'fsmash': [(26, 'hand.l', 16, 1.3, True)], 'dsmash': [(30, 'floor', 34, 1.5, True)], 'fair': [(18, 'hand.r', 9, .9, True)], 'uair': [(12, 'hand.l', 6, .8, True), (12, 'hand.r', 6, .8, True)],
    'bthrow': [(35, 'back', 10, .8, False)], 'geodeOut': [(8, 'back', 8, .6, False)], 'sspecial': [(18, 'back', 9, .9, True)], 'uspecial': [(16, 'back', 26, 1.3, True)], 'dspecial': [(28, 'hand.l', 10, 1.0, True)],
    'dspecialLand': [(1, 'hand.l', 10, 1.0, True)], 'super2': [(30, 'chest', 22, 1.1, False)], 'breakerEnd': [(6, 'back', 24, 1.6, False)],
}
QUAKES = {'dspecial': (28, (0.80, 1.05, 1.30, 1.55, 1.80, 2.05)), 'dspecialLand': (1, (0.55, 0.80, 1.05)), 'dsmash': (30, (0.46, -0.46, 0.66, -0.66, 0.88, -0.88))}   # spikes out of the floor, metres ahead (-: behind); without crystal only the near half, and for the down smash none

# the thrown shard, in game units a frame: out, up, how fast it drops, how hard it bounces; its size runs from `least` with no charge to 1, and from
# `big` (16 of crystal) up it survives the first bounce at `keep` of its size and damage. Under that it shatters there.
SHARD = dict(out=1.65, up=0.50, drop=0.110, bounce=1.55, least=0.35, big=0.55, keep=0.60)

# when each cluster comes up as the bar fills (from, to), and how big it is at nothing
ORDER = {'crystal_main': (0.00, 0.85, .16), 'crystal_back': (0.10, 0.90, .10), 'crystal_side': (0.25, 1.00, .10), 'crystal_top': (0.35, 1.00, .10), 'crystal_low': (0.45, 1.00, .10), 'gems.l': (0.0, 0.7, .45), 'gems.r': (0.0, 0.7, .45),
         'crystal_front_a': (0.2, 0.8, .4), 'crystal_front_b': (0.3, 0.9, .4), 'crystal_front_c': (0.4, 1.0, .4), 'crystal_brow': (0.0, 0.6, .70)}
MASSIVE = {'crystal_main': 2.3, 'crystal_back': 2.4, 'crystal_side': 2.5, 'crystal_top': 2.6, 'crystal_low': 2.5}         # Circuit Breaker


def grow(bar, massive=0.0):
    """{bone: scale} for a bar from 0 to 1 (1: as he was modelled); massive 0..1 is Circuit Breaker's growth on top."""
    o = {}
    for b, (a, z, least) in ORDER.items():
        u = np.clip((bar - a) / (z - a), 0, 1)
        u = u * u * (3 - 2 * u)
        o[b] = (least + (1 - least) * u) * (1 + (MASSIVE.get(b, 1.0) - 1) * massive)
    return o
