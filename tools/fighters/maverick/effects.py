"""What shows round Maverick's moves. The owner's rule: whatever swipes leaves white, and lands with white; whatever explodes looks like an explosion.
Data only: the previews draw it now, the game would read the same. Frames are the move's own; sides are those of the clip he plays facing right (the other clip has them the other way round)."""
WHITE, PALE = (1.0, 1.0, 1.0), (.80, .88, 1.0)                                          # a trail: white at the feather, paler as it goes
FIRE = dict(core=(1.0, .93, .55), hot=(1.0, .70, .10), edge=(1.0, .43, .05), smoke=(.57, .53, .60), dark=(.40, .37, .44))      # off the sheet: yellow, orange, and purple-grey after

# move: [(what draws it, first frame, last frame)]: 'bill' (the tip of his beak), 'wing' (feather ends), 'foot' (toes)
_both = lambda what, a, b: [(what + '.l', a, b), (what + '.r', a, b)]
TRAILS = {
    'jab1': [('bill', 2, 6)], 'jab2': [('bill', 2, 6)], 'rapidJab': [('bill', 0, 12)], 'rapidJabFinisher': _both('wing', 7, 14), 'dashAttack': [('bill', 6, 20), *_both('wing', 6, 24)],
    'ftilt': [('bill', 6, 13)], 'utilt': [('bill', 6, 12)], 'dtilt': [('foot.l', 4, 9)], 'dsmash': _both('wing', 8, 14),
    'nair': _both('wing', 3, 22), 'fair': [('wing.l', 7, 15)], 'bair': _both('wing', 8, 14), 'uair': _both('wing', 8, 14), 'dair': _both('foot', 12, 30),
    'grab': _both('foot', 5, 11), 'dashGrab': _both('foot', 6, 13), 'pivotGrab': _both('foot', 6, 13), 'pummel': [('bill', 4, 8)], 'fthrow': _both('foot', 11, 17), 'bthrow': _both('wing', 6, 34),
    'getupAttack': _both('foot', 11, 24), 'getupAttackDown': _both('wing', 11, 17), 'ledgeAttack': _both('foot', 22, 29),
    'nspecial': [('wing.r', 15, 21)], 'sspecialAir': _both('wing', 4, 26), 'uspecial': _both('wing', 7, 30), 'dspecial': [('bill', 16, 90), *_both('wing', 16, 90)], 'dspecialAir': [('bill', 16, 90), *_both('wing', 16, 90)],
    'super2': [*_both('wing', 12, 40), *_both('wing', 50, 130)], 'breaker': _both('wing', 9, 15), 'breakerThrow': _both('wing', 10, 40),
}
# move: [(frame, what, where, size)]: where is a place on him ('fist.l' the stick, 'chest', 'crate' and up from it) or (ahead, up) in the game's units
# blast: fire, then smoke. flak: a small one in the air. gust: white wind along the floor, both ways out. down: white wind straight down. dust, feather: what they say.
BURSTS = {
    'fsmash': [(19, 'blast', 'fist.l', 1.0)], 'usmash': [(16, 'flak', (-2.0, 19.0), .50), (20, 'flak', (-2.6, 21.6), .62), (24, 'flak', (-1.4, 24.2), .74), (29, 'blast', (-2.0, 27.0), 1.0)],
    'dsmash': [(11, 'gust', (0, .4), 1.0)], 'getupAttackDown': [(14, 'gust', (0, .4), .7)], 'breaker': [(12, 'gust', (0, .4), 1.3), (12, 'down', (0, -1), 1.3)], 'uspecial': [(9, 'down', (0, -1), 1.0)], 'super2': [(14, 'down', (0, -1), 1.2)], 'breakerThrow': [(12, 'down', (0, -1), 1.4)],
    'dairLand': [(1, 'dust', (0, .2), 1.2)], 'dashAttack': [(8, 'dust', (2, .2), .7)], 'uthrow': [(48, 'blast', (9.2, 2.0), 1.0)], 'dthrow': [(31, 'blast', (1.0, 15.0), .9), (38, 'dust', (1.0, .2), 1.4)],
    'sspecial': [(14, 'blast', 'chest', 1.15), (38, 'dust', (-1, .2), 1.3)], 'diveLand': [(1, 'blast', (5.0, 1.6), 1.0), (34, 'dust', (3.2, .2), .7)], 'bombDry': [(24, 'feather', (-3, 14), 1.0)], 'bombDryAir': [(12, 'feather', (3, 8), 1.0)],
    'bombBurst': [(0, 'blast', (0, 1.5), .85)], 'carpetBurst': [(0, 'blast', (0, 2.0), 1.25)],
}
BURNS = {'fsmash': (4, 19, 'l'), 'sspecial': (4, 14, 'r')}                                      # while the stick in his hand spits sparks
