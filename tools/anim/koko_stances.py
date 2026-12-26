"""Koko's rules for his two stances (docs/koko-moveset-2026-12-23-stances.md): run once on characters/duddud.json, then bake and
apply_moveset.py (README). The moves named ...H are the Hand Stance's; "gearMoves" picks them while he holds his blasters.

    python koko_stances.py <characters/duddud.json> <out.json>"""
import copy
import json
import sys

raw = open(sys.argv[1], encoding='utf8', newline='').read()
d = json.loads(raw)
M, P = d['moves'], d['projectiles']
assert 'nspecialH' not in M, 'done already'
K = .89                                                                                 # his new size against the lean one's (game units a metre)
rd = lambda v: round(v, 2)
for m in M.values():
    for h in m.get('hitboxes', []):
        h['x'], h['y'], h['r'] = rd(h['x'] * K), rd(h['y'] * K), rd(h['r'] * (.93 if h['r'] < 8 else .9))
    for e in m.get('events', []):
        if e['t'] in ('proj', 'fx'): e['x'], e['y'] = rd(e['x'] * K), rd(e['y'] * K)
    for h in m.get('hold', []): h['x'], h['y'] = rd(h['x'] * K), rd(h['y'] * K)
    if 'throw' in m: m['throw']['releaseX'], m['throw']['releaseY'] = rd(m['throw']['releaseX'] * K), rd(m['throw']['releaseY'] * K)
d['description'] = 'Compact monkey gunslinger with two stances: heavy cannon fire from the arms on his pack, or both blasters in his own hands.'
d.update(weight=92, height=14.9, ecb={'w': 4.4, 'h': 13.4}, shieldY=6.9, shieldR=8.3, ledgeHang={'x': 4.9, 'y': 12.6})
d['hurtboxes'] = [{'x1': 0, 'y1': 2.0, 'x2': 0, 'y2': 4.4, 'r': 2.7}, {'x1': 0, 'y1': 5.4, 'x2': .2, 'y2': 6.4, 'r': 3.2}, {'x1': .2, 'y1': 9.6, 'x2': .2, 'y2': 10.8, 'r': 2.9}]
del d['overcharge']
d['recon'] = {'pose': 'hands', 'walk': 1.1, 'dash': 1.0, 'run': 1.04, 'crawl': 1.0}


def box(i, start, end, x, y, r, dmg, angle, bkb, kbg, **kw):
    return dict({'id': i, 'start': start, 'end': end, 'x': x, 'y': y, 'r': r, 'dmg': dmg, 'angle': angle, 'bkb': bkb, 'kbg': kbg, 'fkb': 0, 'hitlag': 1, 'sdi': 1, 'shieldDmg': 0, 'group': 0, 'rehit': 0, 'type': 'hit'}, **kw)


def shot(f, id, x, y, **kw): return dict({'f': f, 't': 'proj', 'id': id, 'x': x, 'y': y}, **kw)


def round_(speed, life, r, dmg, angle, bkb, kbg, color=16757290, vy=0, **kw):
    b = box(0, 0, 0, 0, 0, r, dmg, angle, bkb, kbg)
    b['hitlag'] = kw.pop('hitlag', .6)
    return dict({'speed': speed, 'vy': vy, 'life': life, 'gravity': 0, 'r': r, 'visual': 'beam', 'color': color, 'hitbox': b}, **kw)


P['heavyBolt'] = round_(2.7, 34, 2.5, 9, 40, 48, 72, 16750110, hitlag=1.1)
P['quickBolt'] = round_(3.6, 17, 1.2, 1.7, 361, 12, 16)
P['jabBolt'] = round_(3.6, 7, 1.7, 1.6, 361, 14, 8)
P['jabBoltEnd'] = round_(3.6, 7, 2.0, 2.6, 42, 45, 85, hitlag=.9)
for i, v in enumerate((.75, 0, -.55)): P['fanBolt%d' % i] = round_(3.5, 10, 1.5, 2.4, 361, 22, 30, vy=v)
P['flareL'], P['flareR'] = round_(-.35, 9, 1.8, 3.5, 92, 34, 55, vy=3.1), round_(.7, 9, 1.8, 3.5, 82, 34, 55, vy=3.1)
P['blazeBeam'] = round_(5.4, 9, 3.2, 17, 38, 42, 96, 16744210, hitlag=1.3, pierce=True)
for n, k in (('bolt', .88), ('boltUp', .88), ('boltUpL', .88), ('boltUpR', .88), ('twinBeam', .92), ('puff', .9), ('bulletDown', .9)):
    P[n]['r'] = P[n]['hitbox']['r'] = rd(P[n]['r'] * k)
P['twinBeam']['color'], P['puff']['color'] = 0xFFB020, 0xFFD23C

# --- Arm Stance: heavier and slower -----------------------------------------------------------------------------------------------
n = M['nspecial'] = {'kind': 'special', 'anim': 'nspecial', 'total': 46, 'airDrift': .5, 'landingLag': 8, 'animAt': 19,
                     'events': [{'f': 1, 't': 'fallCap', 'v': .5}, shot(19, 'heavyBolt', 6.6, 9.0)]}
M['jab3']['hitboxes'] = [box(0, 9, 10, 9.4, 8.6, 4.1, 5, 40, 45, 90), box(1, 9, 10, 5.8, 7.6, 3.3, 5, 40, 45, 90)]
M['fsmash']['events'][0].update(x=5.6, y=8.9)
M['fsmash']['hitboxes'][0].update(x=10.4, y=8.8)
for i, x in enumerate((4.6, -4.6)): M['usmash']['hitboxes'][i].update(x=x, y=15.6)
M['usmash']['hitboxes'][2].update(y=22.4)
M['sspecial']['hitboxes'][0].update(x=11.4, y=7.9)
M['sspecial']['hitboxes'][1].update(x=6.8, y=7.9)
M['utilt']['hitboxes'][1].update(y=14.4)
M['bair']['hitboxes'][0].update(x=-9.4, y=11.0)
M['dspecial'] = {'kind': 'special', 'anim': 'dspecial', 'total': 34, 'animAt': 17, 'airDrift': .5, 'landingLag': 6, 'events': [{'f': 1, 't': 'fallCap', 'v': .5}, {'f': 17, 't': 'recon'}], 'hitboxes': []}

# --- Hand Stance: quicker and lighter ---------------------------------------------------------------------------------------------
def like(name, **kw):
    m = copy.deepcopy(M[name])
    m['anim'] = name + 'H'
    m.update(kw)
    M[name + 'H'] = m
    return m


like('dspecial', total=32, animAt=15, events=[{'f': 1, 't': 'fallCap', 'v': .5}, {'f': 15, 't': 'recon'}])
M['nspecialH'] = {'kind': 'special', 'anim': 'nspecialH', 'total': 42, 'airDrift': .7, 'landingLag': 6, 'holdLoop': {'from': 8, 'to': 24, 'max': 240}, 'steer': {'from': 5, 'to': 26, 'speed': .55, 'accel': .12},
                  'events': [{'f': 1, 't': 'fallCap', 'v': .6}] + [shot(f, 'quickBolt', 6.2, 6.6 if i % 2 else 7.0) for i, f in enumerate((10, 14, 18, 22))]}
M['sspecialH'] = {'kind': 'special', 'anim': 'sspecialH', 'total': 42, 'airDrift': .4, 'landingLag': 12,
                  'events': [{'f': 1, 't': 'fallCap', 'v': .4}, {'f': 5, 't': 'vel', 'x': 2.3}, shot(10, 'fanBolt0', 5.6, 5.4), shot(13, 'fanBolt1', 5.6, 5.0), shot(16, 'fanBolt2', 5.6, 4.6), {'f': 22, 't': 'velMul', 'x': .35}],
                  'hitboxes': [box(0, 7, 16, 3.6, 2.6, 3.4, 5, 60, 45, 45), box(1, 7, 16, -6.4, 3.6, 3.6, 5, 145, 45, 45)]}
u = like('uspecial')
u['events'] = [{'f': 1, 't': 'vel', 'x': 0, 'y': 0}, {'f': 11, 't': 'vel', 'y': 3.35}, {'f': 11, 't': 'gravity', 'v': .4}, {'f': 26, 't': 'gravity', 'v': 1}] + [shot(f, 'bulletDown', 1.6 if i % 2 else -1.6, 1.4) for i, f in enumerate(range(11, 25, 2))]
u['steer'] = {'from': 11, 'to': 26, 'speed': 1.35}
M['jab1H'] = {'kind': 'ground', 'anim': 'jab1H', 'total': 15, 'next': 'jab2H', 'window': [6, 12], 'hitboxes': [box(0, 4, 5, 7.4, 6.2, 3.0, 2, 361, 16, 22), box(1, 4, 5, 4.6, 6.2, 2.6, 2, 361, 16, 22)]}
M['jab2H'] = {'kind': 'ground', 'anim': 'jab2H', 'total': 17, 'next': 'jab3H', 'window': [7, 13], 'hitboxes': [box(0, 5, 6, 7.8, 6.4, 3.0, 2, 361, 16, 22), box(1, 5, 6, 4.8, 6.4, 2.6, 2, 361, 16, 22)]}
M['jab3H'] = {'kind': 'ground', 'anim': 'jab3H', 'total': 30, 'animAt': 8, 'events': [{'f': 3, 't': 'vel', 'x': -.8}, shot(8, 'jabBolt', 5.4, 6.8), shot(11, 'jabBolt', 5.4, 6.4), shot(14, 'jabBoltEnd', 5.4, 6.6)], 'hitboxes': []}
m = like('dashAttack', total=32, events=[shot(12, 'jabBoltEnd', 6.4, 5.6)])
m['hitboxes'] = [box(0, 9, 12, 4.6, 5.8, 4.4, 9, 50, 55, 76), box(1, 9, 12, 1.0, 5.4, 3.6, 8, 50, 55, 76)]
M['ftiltH'] = {'kind': 'ground', 'anim': 'ftiltH', 'total': 25, 'hitboxes': [box(0, 7, 9, 8.2, 6.4, 3.6, 8, 36, 34, 84), box(1, 7, 9, 5.2, 6.4, 3.2, 7, 36, 34, 82)]}
M['utiltH'] = {'kind': 'ground', 'anim': 'utiltH', 'total': 27, 'events': [shot(6, 'flareL', 2.0, 12.4), shot(9, 'flareR', 2.0, 12.4)], 'hitboxes': [box(0, 6, 8, 1.8, 11.6, 3.6, 4, 88, 40, 60), box(1, 11, 13, 0, 15.6, 4.2, 4, 88, 45, 82, group=1)]}
m = like('fsmash', total=57, events=[shot(22, 'blazeBeam', 5.6, 6.6)])
m['hitboxes'] = [box(0, 22, 24, 10.2, 6.6, 4.3, 17, 38, 42, 96, hitlag=1.2)]
m = like('usmash')
for b, x in zip(m['hitboxes'], (3.8, -3.8, 0)): b['x'] = x
m['hitboxes'][0]['y'] = m['hitboxes'][1]['y'] = 14.4
m['hitboxes'][2]['y'] = 21.4
m = like('dsmash', total=48)
for b, x, a in zip(m['hitboxes'], (7.0, -7.0), (32, 148)): b.update(start=15, end=19, x=x, y=3.8, r=4.6, dmg=12, angle=a)
grab = lambda i, s, x, y, r: box(i, s, s + 2, x, y, r, 0, 0, 0, 0, type='grab')
like('grab', total=33, hitboxes=[grab(0, 11, 10.2, 6.6, 4.0), grab(1, 11, 6.0, 6.6, 3.6)])
like('dashGrab', total=37, hitboxes=[grab(0, 14, 10.4, 5.4, 4.2), grab(1, 14, 6.2, 5.4, 3.7)])
like('pivotGrab', total=33, hitboxes=[grab(0, 11, 10.2, 6.6, 4.1), grab(1, 11, 6.0, 6.6, 3.6)])['anim'] = 'grabH'
like('pummel')
for t in ('fthrow', 'bthrow', 'uthrow', 'dthrow'): like(t)
M['fthrowH']['events'] = [shot(23, 'quickBolt', 6.0, 7.0), shot(26, 'quickBolt', 6.0, 6.6)]
M['uthrowH']['events'] = [shot(33, 'boltUpL', 1.0, 12.6), shot(33, 'boltUpR', 1.0, 12.6)]
M['dthrowH']['events'] = [shot(23, 'burstDown', 5.4, 5.0)]
m = like('bair')
m['events'] = [shot(10, 'bolt', 6.0, 6.2, flip=True), shot(10, 'bolt', 6.0, 7.8, flip=True)]
m['hitboxes'] = [box(0, 10, 12, -7.0, 7.0, 4.4, 10, 150, 35, 88)]
like('uair')
like('dair')
like('super1')
for e in M['super1H']['events']:
    if e['t'] == 'proj': e['y'] = rd(e['y'] - 1.0)
like('tauntUp')
like('tauntSide')
like('tauntDown', total=114)
M['tauntSide']['events'] = []
d['gearMoves'] = {n[:-1]: [['recon', n]] for n in M if n.endswith('H') and n[:-1] in M and n not in ('jab2H', 'jab3H')}
t = json.dumps(d, indent=2, ensure_ascii=False) + ('\n' if raw.endswith('\n') else '')
open(sys.argv[2], 'w', encoding='utf8', newline='').write(t.replace('\n', '\r\n') if '\r\n' in raw else t)
print(sorted(d['gearMoves']))
