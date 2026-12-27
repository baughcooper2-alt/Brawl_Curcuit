"""Koko's stances split apart, his Swap Blast and his cannon's load (docs/darwin-koko-moveset-2026-12-27.md). Run once, after koko_stances.py:

    python koko_split.py <characters/duddud.json> <out.json>"""
import copy, json, sys
raw = open(sys.argv[1], encoding='utf8', newline='').read()
d = json.loads(raw)
M, P = d['moves'], d['projectiles']
assert 'swapBlast' not in M, 'done already'


def hit(m, *boxes, **every):
    """Each hitbox's changes in turn, then every one's."""
    for h, b in zip(M[m]['hitboxes'], boxes): h.update(b)
    for h in M[m]['hitboxes']: h.update(every)


def like(name, anim=None, **kw):
    M[name + 'H'] = m = copy.deepcopy(M[name]); m['anim'] = anim or name + 'H'; m.update(kw)
    d['gearMoves'][name] = [['recon', name + 'H']]


like('dtilt'); like('nair', 'nair'); like('fair', 'fair')       # (their clips are the arms' ones done with the blasters in hand: "hands:nair")

# --- Arm Stance: slow, long, and it finishes ------------------------------------------------------------------------------------------------
M['ftilt'].update(total=32); hit('ftilt', dict(x=10.6, y=6.6, r=4.3, dmg=11), dict(x=5.6, y=6.8, r=3.9, dmg=9), start=10, end=13, angle=38, bkb=38, kbg=92)
M['utilt'].update(total=32, events=[]); hit('utilt', dict(x=6.6, y=13.4, r=4.4, dmg=10), dict(x=0.6, y=17.2, r=5.2, dmg=10), start=8, end=11, bkb=42, kbg=86)
M['dtilt'].update(total=30); hit('dtilt', dict(x=10.4, y=2.2, r=4.0), dict(x=5.4, y=2.4, r=3.8), start=9, end=12, dmg=8)
M['nair']['hitboxes'][0].update(dmg=9, kbg=80)
M['fair'].update(total=38, landingLag=16, autoCancel=[2, 31]); hit('fair', dict(dmg=13, kbg=93), dict(dmg=11, kbg=90), start=12, end=15)
M['bair'].update(total=36, landingLag=15, autoCancel=[2, 30], events=[]); hit('bair', start=12, end=14, x=-10.0, r=5.0, dmg=15, bkb=38, kbg=103)
M['uair'].update(total=34); hit('uair', dmg=10, kbg=98)
M['usmash'].update(total=47); M['usmash']['charge']['frame'] = 10; hit('usmash', dict(dmg=16), dict(dmg=16), dict(dmg=17), start=15, end=23, kbg=101)

# --- Hand Stance: quick, close, and it strings together -----------------------------------------------------------------------------------------
M['ftiltH'].update(total=21); hit('ftiltH', dict(x=7.4, r=3.4, dmg=6), dict(dmg=5), start=6, end=8, bkb=32, kbg=58, angle=44)
M['utiltH'].update(total=23, events=[dict(e, f=e['f'] - 1) for e in M['utiltH']['events']]); hit('utiltH', dict(start=5, end=7), dict(start=10, end=12), kbg=52)
M['dtiltH'].update(total=20); hit('dtiltH', dict(x=6.8, r=4.2), {}, start=5, end=8, dmg=4, angle=82, bkb=46, kbg=26)
for h in M['dtiltH']['hitboxes']: h.pop('trip')
M['dashAttackH'].update(total=30); hit('dashAttackH', dict(dmg=8), dict(dmg=7), kbg=58)
M['nairH'].update(total=28, landingLag=6, autoCancel=[2, 20]); hit('nairH', start=5, end=14, dmg=6, bkb=36, kbg=44)
M['fairH'].update(total=26, landingLag=8, autoCancel=[2, 19]); hit('fairH', dict(dmg=7), dict(dmg=6), start=7, end=10, bkb=34, kbg=56)
M['bairH'].update(total=25, landingLag=7, autoCancel=[2, 18], events=[dict(e, f=7) for e in M['bairH']['events']]); hit('bairH', start=7, end=9, dmg=7, kbg=60)
M['uairH'].update(total=25, landingLag=6, autoCancel=[2, 18], events=[dict(e, f=e['f'] - 4) for e in M['uairH']['events']]); hit('uairH', start=6, end=9, dmg=5, bkb=36, kbg=50)
M['dairH'].update(total=33, landingLag=12, autoCancel=[2, 25], events=[dict(e, f=e['f'] - 3) for e in M['dairH']['events']]); hit('dairH', start=9, end=12, dmg=9, kbg=58)
M['fsmashH'].update(total=43, events=[dict(M['fsmashH']['events'][0], f=15)]); M['fsmashH']['charge']['frame'] = 10; hit('fsmashH', start=15, end=17, dmg=11, kbg=72)
P['blazeBeam']['hitbox'].update(dmg=9, kbg=70)
M['usmashH'].update(total=39); M['usmashH']['charge']['frame'] = 8; hit('usmashH', dict(dmg=10), dict(dmg=10), dict(dmg=11), start=12, end=19, kbg=74)
M['dsmashH'].update(total=40); M['dsmashH']['charge']['frame'] = 6; hit('dsmashH', start=11, end=15, dmg=10, kbg=72)

# --- the Swap Blast ----------------------------------------------------------------------------------------------------------------------------------
def blast(anim, **kw):
    b = {'id': 0, 'start': 5, 'end': 7, 'x': 0, 'y': 7.4, 'r': 12.0, 'dmg': 4, 'angle': 80, 'bkb': 50, 'kbg': 16, 'fkb': 0, 'hitlag': 1, 'sdi': 1, 'shieldDmg': 0, 'group': 0, 'rehit': 0, 'type': 'hit', 'dirPos': True}
    b.update(kw)
    return {'kind': 'special', 'anim': anim, 'total': 18, 'airDrift': .6, 'landingLag': 4, 'events': [{'f': 1, 't': 'fallCap', 'v': .3}, {'f': 2, 't': 'vel', 'x': 1.8}, {'f': 5, 't': 'recon'}, {'f': 5, 't': 'fx', 'id': 'swapBlast', 'x': 0, 'y': 7.4, 'v': 12}, {'f': 7, 't': 'velMul', 'x': .4}], 'hitboxes': [b]}
M['swapBlast'], M['swapBlastH'] = blast('swapBlast'), blast('swapBlastH', angle=52, bkb=62, kbg=18)
d['gearMoves']['swapBlast'] = [['recon', 'swapBlastH']]
d['recon'].update(swapMove='swapBlast', swapWindow=18, swapWait=90)

# --- his cannon's load -----------------------------------------------------------------------------------------------------------------------------------
d['overcharge'] = {'shots': 1, 'size': 1.7, 'load': 10, 'only': {'heavyBolt': 1.7, 'twinBeam': 1.3},
                   'loads': dict({s: 1 for s in ('quickBolt', 'jabBolt', 'jabBoltEnd', 'fanBolt0', 'fanBolt1', 'fanBolt2', 'flareL', 'flareR', 'bolt', 'boltUp', 'boltUpL', 'boltUpR')}, blazeBeam=3)}
d['description'] = "Compact monkey gunslinger with two stances: his pack's long metal arms hit slow and finish, his own hands hit fast and set it up."
t = json.dumps(d, indent=2, ensure_ascii=False) + ('\n' if raw.endswith('\n') else '')
open(sys.argv[2], 'w', encoding='utf8', newline='').write(t.replace('\n', '\r\n') if '\r\n' in raw else t)
