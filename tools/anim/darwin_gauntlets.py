"""Darwin's one-second gauntlets, his moves with one on and with two on, and his two supers of the mind
(docs/darwin-koko-moveset-2026-12-27.md). Rules only; the clips are in darwin_moveset.py. Run once:

    python darwin_gauntlets.py <characters/darwin.json> <out.json>"""
import json, sys
raw = open(sys.argv[1], encoding='utf8', newline='').read()
d = json.loads(raw)
M, P = d['moves'], d['projectiles']
assert 'jab1G1' not in M, 'done already'


def box(i, start, end, x, y, r, dmg, angle, bkb, kbg, **kw):
    return dict({'id': i, 'start': start, 'end': end, 'x': x, 'y': y, 'r': r, 'dmg': dmg, 'angle': angle, 'bkb': bkb, 'kbg': kbg, 'fkb': 0, 'hitlag': 1, 'sdi': 1, 'shieldDmg': 0, 'group': 0, 'rehit': 0, 'type': 'hit'}, **kw)


def move(set_, base, total, *boxes, **kw):
    """`base` as he does it in that many gauntlets. What it doesn't say (landing lag, auto-cancel, slide) stays the bare-handed move's."""
    b = M[base]
    m = {k: v for k, v in b.items() if k in ('kind', 'landingLag', 'autoCancel', 'slide', 'traction', 'charge', 'airDrift')}
    if 'autoCancel' in m: m['autoCancel'] = [2, total - 8]
    m.update(anim=base + set_, total=total, punch=True, hitboxes=[box(i, *h[:-1], **h[-1]) if isinstance(h[-1], dict) else box(i, *h) for i, h in enumerate(boxes)])
    m.update(kw)
    M[base + set_] = m
    if base != 'jab2' and base != 'jab3': d.setdefault('gearMoves', {}).setdefault(base, []).append(['gauntlet:' + set_[1], base + set_])


# --- both on: quick, wide, two blows for one -------------------------------------------------------------------------------------------------------------
G = 'G2'
move(G, 'jab1', 17, (4, 5, 11, 13, 5.2, 2.5, 361, 16, 18), next='jab2G2', window=[5, 15])
move(G, 'jab2', 18, (4, 5, 11, 13, 5.2, 2.5, 361, 16, 18), next='jab3G2', window=[5, 16])
move(G, 'jab3', 35, (8, 10, 9, 17, 6.2, 5, 70, 48, 88), (8, 10, 6, 11, 5.0, 5, 70, 48, 88))
move(G, 'ftilt', 35, (7, 8, 11, 12, 5.6, 4, 361, 14, 12), (13, 15, 13, 12, 6.0, 7, 38, 38, 88, {'group': 1}), events=[{'f': 11, 't': 'vel', 'x': 0.9}])
move(G, 'utilt', 30, (7, 10, 6, 24, 6.4, 9, 86, 42, 82), (7, 8, 7, 14, 5.4, 8, 80, 42, 80))
move(G, 'dtilt', 33, (6, 7, 9, 3, 5.4, 3, 80, 14, 10), (12, 14, 11, 3, 6.6, 7, 72, 45, 66, {'group': 1}))
move(G, 'dashAttack', 42, (9, 17, 12, 11, 6.2, 9, 45, 60, 78))
move(G, 'fsmash', 66, (17, 19, 13, 12, 7.8, 17, 361, 38, 96), (17, 19, 8, 11, 6.4, 14, 361, 36, 92), charge={'frame': 10, 'max': 60}, events=[{'f': 18, 't': 'proj', 'id': 'gauntletWave', 'x': 15, 'y': 5}])
move(G, 'usmash', 56, (12, 14, 5, 23, 6.6, 5, 95, 30, 12), (18, 22, 3, 26, 7.6, 12, 88, 38, 95, {'group': 1}), charge={'frame': 8, 'max': 60})
move(G, 'dsmash', 58, (14, 16, 10, 3, 7.6, 14, 35, 36, 92), (14, 16, -10, 3, 7.6, 14, 145, 36, 92), charge={'frame': 8, 'max': 60})
move(G, 'nair', 38, (7, 10, 0, 13, 9.6, 3, 361, 14, 10, {'dirPos': True}), (13, 16, 0, 13, 9.6, 3, 361, 14, 10, {'group': 1, 'dirPos': True}), (20, 24, 0, 13, 10.4, 5, 45, 46, 86, {'group': 2, 'dirPos': True}))
move(G, 'fair', 44, (13, 15, 11, 8, 7.4, 13, 361, 38, 90), (12, 12, 9, 18, 6.0, 12, 361, 36, 88))
move(G, 'bair', 38, (9, 12, -11, 11, 6.8, 12, 145, 38, 92))
move(G, 'uair', 36, (6, 7, 4, 24, 6.0, 4, 90, 26, 14), (11, 14, 3, 25, 6.8, 8, 86, 38, 90, {'group': 1}))
move(G, 'dair', 50, (16, 24, 4, 1, 6.6, 13, 270, 24, 84, {'bury': 34}), events=[{'f': 5, 't': 'vel', 'y': 0.7}, {'f': 16, 't': 'vel', 'y': -2.7}])

# --- the right one on: one heavy hand, one blow at a time --------------------------------------------------------------------------------------------------
G = 'G1'
move(G, 'jab1', 23, (6, 7, 12, 13, 5.4, 3, 361, 18, 20), next='jab2G1', window=[7, 20])
move(G, 'jab2', 36, (8, 10, 9, 18, 6.2, 7, 78, 46, 84))
move(G, 'ftilt', 36, (10, 12, 14, 12, 6.4, 11, 40, 36, 90), (10, 12, 8, 13, 5.2, 9, 40, 36, 86))
move(G, 'utilt', 33, (8, 9, 9, 18, 6.0, 9, 80, 42, 84), (10, 12, 2, 25, 6.4, 9, 90, 42, 84))
move(G, 'dtilt', 28, (7, 9, 11, 3, 6.0, 7, 65, 40, 62), (10, 11, 4, 3, 5.4, 6, 90, 40, 60))
move(G, 'dashAttack', 44, (10, 15, 14, 14, 6.6, 11, 42, 58, 82), events=[{'f': 8, 't': 'vel', 'x': 2.5}])
move(G, 'fsmash', 68, (18, 20, 15, 12.5, 8.4, 18, 361, 40, 98), (18, 20, 8, 12, 6.4, 15, 361, 36, 92), charge={'frame': 12, 'max': 60}, events=[{'f': 15, 't': 'vel', 'x': 2.6}, {'f': 19, 't': 'velMul', 'x': 0.25}])
move(G, 'usmash', 58, (15, 17, 6, 20, 7.0, 16, 85, 38, 97), (17, 21, 2, 28, 7.2, 15, 88, 38, 95), charge={'frame': 9, 'max': 60})
move(G, 'dsmash', 56, (13, 15, 12, 7, 6.8, 14, 35, 34, 93), (17, 19, -12, 7, 6.8, 13, 145, 34, 93), charge={'frame': 7, 'max': 60})
move(G, 'nair', 36, (6, 9, 11, 10, 5.8, 8, 361, 38, 78), (10, 16, 9, 9, 5.0, 5, 361, 30, 62))
move(G, 'fair', 44, (13, 15, 11, 9, 7.2, 13, 45, 36, 90), (12, 12, 7, 20, 6.0, 12, 45, 36, 88))
move(G, 'bair', 38, (10, 12, -13, 12, 6.6, 13, 145, 38, 94))
move(G, 'uair', 36, (8, 12, 3, 25, 6.6, 10, 84, 38, 90))
move(G, 'dair', 48, (15, 18, 4, 1, 6.4, 13, 270, 22, 82))
P['gauntletWave'] = {'speed': 2.6, 'life': 15, 'gravity': 0, 'r': 5.0, 'visual': 'none', 'pierce': True, 'reflect': False, 'hitbox': box(0, 0, 0, 0, 0, 5.0, 6, 50, 44, 58)}

# --- a second's work each ---------------------------------------------------------------------------------------------------------------------------------------
for hand in ('dspecial', 'dspecialLeft'):
    M[hand].update(total=60, animAt=48, propFrom=6, propUntil=47, events=[{'f': 1, 't': 'vel', 'x': 0.0}, {'f': 48, 't': 'gauntlet'}] + [{'f': b, 't': 'fx', 'id': 'darwinForge', 'x': 6.4, 'y': 7.0, 'v': 3} for b in (14, 27, 40)])
    M[hand]['animThen']['from'] = 48
d['gauntlets'].update(mult=1.1, breakMult=1.35)

# --- BRAINSTORM, MIND SLAM ------------------------------------------------------------------------------------------------------------------------------------------
still = dict(speed=0, gravity=0, visual='none', reflect=False)
P['stormCloud'] = dict(still, life=46 + 34 * 2 + 16, r=5.0, visual='stormcloud', inert=True, hitbox=box(0, 0, 0, 0, 0, 5.0, 0, 0, 0, 0))
P['stormBolt'] = dict(still, vy=-13, life=4, r=5.2, pierce=True, hitbox=box(0, 0, 0, 0, 0, 5.2, 5, 88, 34, 14, hitlag=1.3))
P['stormBoltEnd'] = dict(still, vy=-13, life=4, r=6.8, pierce=True, hitbox=box(0, 0, 0, 0, 0, 6.8, 11, 78, 56, 92, hitlag=1.5))
P['mindMark'] = dict(still, life=14, r=7.5, inert=True, fuse=True, burst='mindGrip', hitbox=box(0, 0, 0, 0, 0, 7.5, 0, 0, 0, 0))
P['mindGrip'] = dict(still, life=3, r=7.5, explode=8, pierce=True, hitbox=box(0, 0, 0, 0, 0, 7.5, 4, 60, 40, 30, hold=64))
P['mindQuake'] = dict(still, life=5, r=14.0, explode=14, pierce=True, hitbox=box(0, 0, 0, 0, 0, 14.0, 17, 80, 60, 90, hitlag=1.4))
P['mindThud'] = dict(still, life=5, r=9.0, explode=9, pierce=True, hitbox=box(0, 0, 0, 0, 0, 9.0, 8, 75, 50, 60))
for p in ('discTrap', 'discShock', 'discTwinA', 'discTwinB', 'discLaser'): del P[p]
M['super1'] = {'kind': 'special', 'anim': 'super1', 'total': 54, 'animAt': 26, 'airDrift': 0.3, 'landingLag': 10, 'events': [{'f': 1, 't': 'fallCap', 'v': 0.3}, {'f': 26, 't': 'brainstorm', 'x': 0.5, 'y': 25.0}], 'hitboxes': []}
M['super2'] = {'kind': 'special', 'anim': 'super2', 'total': 104, 'animAt': 78, 'airDrift': 0.1, 'landingLag': 10, 'armor': None,
               'events': [{'f': 1, 't': 'vel', 'x': 0, 'y': 0}, {'f': 1, 't': 'fallCap', 'v': 0.12}, {'f': 12, 't': 'mindMark'}, {'f': 78, 't': 'mindSlam'}], 'hitboxes': []}
del M['super2']['armor']
d['supers']['names'] = ['BRAINSTORM', 'MIND SLAM', 'PORTAL']
t = json.dumps(d, indent=2, ensure_ascii=False) + ('\n' if raw.endswith('\n') else '')
open(sys.argv[2], 'w', encoding='utf8', newline='').write(t.replace('\n', '\r\n') if '\r\n' in raw else t)
