"""Fits the arena's stage file to the rebuilt set (gameplay untouched): python stage.py <arena_v2.json>"""
import json
import math
import sys

f = sys.argv[1]
d = json.load(open(f, encoding='utf8'))
keep = json.dumps({k: d[k] for k in ('solids', 'platforms', 'blast', 'camera', 'spawns', 'respawn')})
d['name'] = 'Brawl Circuit Arena'
d['description'] = 'The league floor at dusk: the stage held high over the ring, a full bowl of fans all round, the big screen over it all.'
s = d['scenery']
s['_about'] = ('Built in code (tools/stages/arena): sculpted, painted armour in the fighters\' own style. The deck and platforms at the gameplay sizes, the field at y -125, '
               'a bowl of stands 510-900 back with a fan in every seat (backdrops/crowd/fans-a..d.png, fans.py), the big screen under the roof\'s arch, two gates.')
s['haze'] = [420, 1700, .16]
s['sky'] = {'file': 'arena_v2_sky', 'cover': True, 'z': 2500}
s['scroll'] = [{'prefix': 'glow_ribbon', 'uv': [.012, 0]}]
at = lambda r, a, y: [round(r * math.sin(math.radians(a)), 1), y, round(r * math.cos(math.radians(a)), 1)]
A = (-62, -25, 25, 62)
s['actors'] = [dict(o, at=at(716, a, 318), scale=30, yaw=180 + a) for o, a in zip(s['actors'], A)]
top = {0: -25, 1: 25, 2: -62, 3: 62}
for i, a in top.items():
    s['spots'][i]['from'] = at(712, a, 326)
for i in (0, 1):                                          # (they cross the deck: brighter than this bleaches it)
    s['spots'][i].update(intensity=.5, beam=.3)
s['receiveShadows'] = ['MainDeck', 'Platform', 'Field', 'Legs']
s['castShadows'] = ['Platform', 'MainDeck']
L = d['look']
L['_about'] = 'An arena at dusk: a warm key from the front floodlights, a cool violet-blue fill, the bowl falling back into haze so the fighters stand out, bloom on the lamps only.'
L['key'].update(color='#ffeeda', intensity=1.02)
L['fill'].update(color='#6f8cff', intensity=.20)
L.pop('clouds', None)                                    # (indoors: no cloud shadows on the deck)
L['ambient'] = {'sky': '#5c6690', 'equator': '#40425f', 'ground': '#2a2432'}
L['fog'].update(color='#2a2c5c', near=330, far=1300, amount=.36, glow='#ffb070', glowY=60.0, glowWidth=170, glowAmount=.05)
assert keep == json.dumps({k: d[k] for k in ('solids', 'platforms', 'blast', 'camera', 'spawns', 'respawn')})
json.dump(d, open(f, 'w', encoding='utf8', newline='\n'), indent=2, ensure_ascii=False)
