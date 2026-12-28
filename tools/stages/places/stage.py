"""Fits the six places' stage files to the rebuilt sets (gameplay untouched): python stage.py <StreamingAssets/data/stages> [place ...]

Builder coordinates (x, y away, z up; hundreds) become the game's (x, z, y) * 100."""
import json
import os
import sys

GAMEPLAY = ('solids', 'platforms', 'blast', 'camera', 'spawns', 'respawn')

at = lambda x, y, z: [round(x * 100, 1), round(z * 100, 1), round(y * 100, 1)]


def look(key, ki, pitch, yaw, fill, fi, amb, rim, fog, near, far, amount, glow, bloom=.5, shadow='#0b1840', grade=None, height=.4, glow_amt=.08, sh=.82, set_=.88):
    g = {'contrast': 1.06, 'saturation': 1.05, 'warmth': 0.0, 'vignette': 0.13, 'shadows': shadow, 'highlights': '#fff2e2', 'tone': 0.07,
         'lift': [0.0, 0.002, 0.008], 'gamma': [1.0, 1.0, 1.0], 'gain': [1.0, 1.0, 1.0]}
    g.update(grade or {})
    return {'key': {'color': key, 'intensity': ki, 'pitch': pitch, 'yaw': yaw}, 'fill': {'color': fill, 'intensity': fi, 'dir': [-0.7, 0.2, -0.6]},
            'ambient': dict(zip(('sky', 'equator', 'ground'), amb)), 'rim': {'color': rim, 'amount': 1.0, 'side': -0.6},
            'shadows': {'strength': sh, 'color': shadow, 'tint': 0.5, 'contact': 0.75, 'contactSize': 1.05}, 'set': {'shade': set_, 'gloss': 0.2},
            'fog': {'color': fog, 'near': near, 'far': far, 'amount': amount, 'heightTop': -150.0, 'heightBottom': -330.0, 'heightAmount': height,
                    'glow': glow, 'glowY': 60.0, 'glowWidth': 190, 'glowAmount': glow_amt},
            'bloom': {'threshold': 0.86, 'knee': 0.12, 'intensity': bloom, 'tint': '#ffffff'}, 'grade': g}


PLACES = {
    'canopy': dict(
        name='Canopy Outpost', text='A research camp high in the jungle: tree houses, rope bridges and a waterfall, with the whole crew out on the decks to watch.',
        tint=[0.8, 0.8, 0.86], floorTint=[0.66, 0.74, 0.90], mist='#6f9c86', haze=[420, 1700, .16], sway={'amp': 5, 'y': [-210, 140], 'grass': 2}, gusts=.6,
        petals={'rate': 2.2, 'color': '#8fc85a', 'from': [-420, 420, 150, 330, 60, 420]}, birds={'z': 1300, 'y': [150, 330], 'every': [8, 18]},
        scroll=[{'prefix': 'falls', 'uv': [0, .42]}], movers=[{'node': 'Dish', 'pivot': at(6.15, 8.6, 0), 'swing': [0, 34, 0], 'period': 16}],
        lights=[{'prefix': 'glow_leafy', 'mode': 'pulse', 'dim': .55, 'speed': 1.4}],
        look=look('#fff0d4', 1.04, 50, -24, '#8fd0ff', .20, ('#7f9f9a', '#5f7566', '#3a4030'), '#d8ff9a', '#a8cdb4', 480, 1500, .42, '#fff0b0', .36, '#10302c', {'saturation': .94})),
    'nightshift': dict(
        name='Neon Nightshift', text='A rooftop at midnight, neon on every wall: neighbours on their balconies, on the tanks, on the fire escapes, and the last train going by.',
        tint=[0.92, 0.92, 0.92], mist='#2a1650', haze=[420, 1700, .14], sway={'amp': 2, 'y': [-150, 200], 'grass': 1}, gusts=.4,
        petals={'rain': True, 'rate': 34, 'color': '#a8b8ff', 'from': [-420, 420, 330, 420, -40, 420]},
        movers=[{'node': 'Train', 'pivot': [0, 0, 0], 'travel': [3200, 0, 0], 'travelPeriod': 17}],
        lights=[{'prefix': 'glow_violet', 'mode': 'flicker', 'dim': .25, 'every': [5, 12]}, {'prefix': 'glow_red', 'mode': 'pulse', 'dim': .25, 'speed': 2.2}],
        look=look('#ffc6ea', .92, 50, -22, '#4cc8ff', .34, ('#5a4c92', '#46386e', '#2a2040'), '#58e8ff', '#5a2c80', 440, 1500, .42, '#ff5aa8', .62, '#140c40',
                  {'saturation': 1.06}, .45, .10)),
    'redrock': dict(
        name='Redrock Overdrive', text='Race day over the red canyons: people on the ledges, on their trucks, along the pit wall, and the buggies tearing past below.',
        tint=[0.8, 0.79, 0.83], mist='#c8764e', haze=[420, 1800, .14], sway={'amp': 3, 'y': [-225, 40], 'grass': 2}, gusts=.7,
        petals={'rate': 1.6, 'color': '#e8b478', 'from': [-460, 460, 60, 260, 40, 420]}, birds={'z': 1300, 'y': [190, 340], 'every': [12, 24]},
        movers=[{'node': f'Buggy{i}', 'pivot': [0, 0, 0], 'travel': [2600, 0, 0], 'travelPeriod': 7.5 + .35 * i, 'phase': .06 * i} for i in range(3)]
        + [{'node': 'WindPump', 'pivot': at(2.95, 8.36, 1.109), 'spin': [0, 0, 64]}, {'node': 'Balloon', 'pivot': [0, 0, 0], 'bob': [10, 9, 0], 'period': 13}],
        lights=[{'prefix': 'glow_red', 'mode': 'toggle', 'dim': .2, 'on': [1.2, 2.4], 'off': [.6, 1.4]}],
        look=look('#ffdcae', 1.10, 46, -26, '#ff9ea0', .18, ('#94787c', '#7a5a52', '#52362e'), '#ffc070', '#e2a07c', 520, 1700, .36, '#ffe0a0', .38, '#3a1a34', None, .35)),
    'moonreed': dict(
        name='Moonreed Sanctuary', text='Festival night at the marsh shrine: lantern boats among the reeds, families on the steps and the shore, a full moon over it all.',
        tint=[0.76, 0.78, 0.82], mist='#6e94a0', haze=[420, 1700, .18], sway={'amp': 5, 'y': [-215, 130], 'grass': 2}, gusts=.5,
        petals={'rise': True, 'rate': 5, 'color': '#d8ff8a', 'from': [-420, 420, -200, 40, 60, 460]},
        shooting={'z': 1900, 'every': [8, 18]}, movers=[],
        lights=[{'prefix': 'glow_fly', 'mode': 'pulse', 'dim': .2, 'speed': 1.6}, {'prefix': 'glow_rose', 'mode': 'pulse', 'dim': .75, 'speed': 2.0}],
        look=look('#ffeac0', .98, 50, 24, '#7ab8ff', .30, ('#5e7c98', '#48606e', '#2c3a40'), '#bfe4ff', '#7fa6b2', 440, 1500, .42, '#ffd890', .56, '#0c2440', None, .5)),
    'aurora': dict(
        name='Aurora Reactor', text='Open day at the power station on the ice: warm benches cut in the glacier, hot cocoa, and the core burning green under the northern lights.',
        tint=[0.74, 0.77, 0.82], mist='#4c86ac', haze=[420, 1700, .16], sway={'amp': 1.6, 'y': [-150, 420], 'grass': 1}, gusts=.6,
        petals={'rate': 16, 'color': '#f2f8ff', 'from': [-440, 440, 150, 340, -60, 440]}, shooting={'z': 1900, 'every': [9, 20]},
        scroll=[{'prefix': 'glow_stream', 'uv': [0, .35]}],
        movers=[{'node': 'Ring0', 'pivot': at(5.35, 8.3, 2.05), 'spin': [0, 26, 0]}, {'node': 'Ring1', 'pivot': at(5.35, 8.3, 2.55), 'spin': [0, -38, 0]}],
        lights=[{'prefix': 'glow_heat', 'mode': 'pulse', 'dim': .72, 'speed': 2.6}, {'prefix': 'glow_core', 'mode': 'pulse', 'dim': .70, 'speed': 1.7}],
        look=look('#ffe6d2', .96, 50, -22, '#5affd0', .22, ('#6a90ba', '#54749a', '#3a5070'), '#7affd8', '#5c8cb4', 460, 1550, .38, '#6affd0', .55, '#0c2050', None, .35)),
    'tidebreak': dict(
        name='Tidebreak Harbor', text='The fleet is in ahead of the storm: people on the quay steps, the boats, the market balconies, and the crane still landing the catch.',
        tint=[0.88, 0.88, 0.9], floorTint=[0.68, 0.76, 0.92], mist='#4c7480', haze=[420, 1800, .14], sway={'amp': 3, 'y': [-210, 100], 'grass': 2}, gusts=.9,
        petals={'rain': True, 'rate': 42, 'color': '#d4e4ec', 'from': [-440, 440, 330, 430, -40, 440]}, birds={'z': 1200, 'y': [130, 300], 'every': [7, 15]},
        scroll=[{'prefix': 'water', 'uv': [.006, .010]}],
        movers=[{'node': 'Crane', 'pivot': at(2.75, 7.9, .45), 'swing': [0, 15, 0], 'period': 15}]
        + [{'node': f'Buoy{i}', 'pivot': at(x, y, -2.10), 'bob': [0, 5, 0], 'swing': [4, 0, 7], 'period': 3.4 + .5 * i, 'phase': .3 * i} for i, (x, y) in enumerate(((-1.9, 3.6), (2.6, 3.2), (.4, 5.2)))],
        lights=[{'prefix': 'glow_beam', 'mode': 'pulse', 'dim': .15, 'speed': 1.5}, {'prefix': 'glow_red', 'mode': 'pulse', 'dim': .2, 'speed': 2.6}, {'prefix': 'glow_green', 'mode': 'pulse', 'dim': .2, 'speed': 2.3}],
        look=look('#ffdcae', 1.06, 46, 26, '#7fb8e0', .26, ('#74889a', '#5c6a70', '#3c4448'), '#ffd08a', '#7c98a0', 460, 1600, .36, '#ffc070', .46, '#10283c', None, .4, .12)),
}
ORDER = ['id', 'name', 'description', 'thumb', *GAMEPLAY, 'theme', 'scenery', 'look']

if __name__ == '__main__':
    for p in sys.argv[2:] or PLACES:
        f = os.path.join(sys.argv[1], p + '.json')
        d = json.load(open(f, encoding='utf8'))
        keep = json.dumps({k: d.get(k) for k in GAMEPLAY})
        c = PLACES[p]
        d['name'], d['description'] = c['name'], c['text']
        s = {'_about': f'Built in code (tools/stages/places/{p}.py): sculpted and painted like the arena, the deck and platforms at the gameplay sizes, a themed crowd sitting all round '
             f'(backdrops/crowd/{p}-a..c.png, crowd.py).',
             'model': p, 'ownPlatforms': True, 'far': 3000, 'toon': 0, 'shade': .8, 'materialDetail': 1.0, 'compressTextures': True, 'mist': c['mist'], 'mistY': [-255.0, -475.0], 'haze': c['haze'],
             'sky': {'file': p + '_backdrop', 'cover': True, 'z': 2500}, 'crowd': {'sheet': p + '-{0}.png', 'spec': 'seated.json'},
             'receiveShadows': ['MainDeck', 'Platform'], 'castShadows': ['Platform', 'MainDeck'], 'glassAlpha': .4}
        s.update({k: c[k] for k in ('tint', 'floorTint', 'sway', 'gusts', 'petals', 'birds', 'shooting', 'scroll', 'movers', 'lights') if c.get(k)})
        if d.get('scenery', {}).get('oneSided'):                             # (Editor/OneSided.cs: run it again after a rebuild)
            s['oneSided'] = d['scenery']['oneSided']
        d['scenery'], d['look'] = s, c['look']
        d.pop('grade', None)
        d = {k: d[k] for k in [*[k for k in ORDER if k in d], *[k for k in d if k not in ORDER]]}
        assert keep == json.dumps({k: d.get(k) for k in GAMEPLAY}), p
        json.dump(d, open(f, 'w', encoding='utf8', newline='\n'), indent=2, ensure_ascii=False)
        print(p, 'fitted; gameplay unchanged')
