"""The numbers of Koko's two movesets (docs/koko-moveset-plan-2026-12-27.md): frames, where each move hits, how hard.

    python koko_tricks_data.py <characters/duddud.json> <out.json>

Sets every changed move whole, so it can be run again after a change here. koko_tricks.py keys its clips on these frames."""
import json, sys
raw = open(sys.argv[1], encoding='utf8', newline='').read()
d = json.loads(raw); M = d['moves']


def H(*rows, type='hit'):       # start, end, x, y, r, damage, angle, base and growing knockback, anything else
    out = []
    for i, r in enumerate(rows):
        h = dict(id=i, start=r[0], end=r[1], x=r[2], y=r[3], r=r[4], dmg=r[5], angle=r[6], bkb=r[7], kbg=r[8], fkb=0, hitlag=1, sdi=1, shieldDmg=0, group=0, rehit=0, type=type)
        if len(r) > 9: h.update(r[9])
        out.append(h)
    return out
def ev(f, t, **k): return dict(f=f, t=t, **k)
def mv(name, total, hits=None, drop=(), **k):
    m = M.setdefault(name, {'kind': 'ground'}); m['anim'] = k.pop('anim', name); m['total'] = total
    for x in drop: m.pop(x, None)
    if hits is not None: m['hitboxes'] = hits
    if 'hits_' in k: m['hits'] = k.pop('hits_')
    m.pop('hitboxes', None) if m.get('kind') == 'throw' else None
    m.update(k)
def hold(*r): return [dict(f=1, x=6.4, y=7.2, vh=-0.5)] + [dict(f=f, x=x, y=y, vh=-0.5) for f, x, y in r]
def th(name, total, path, frame, dmg, angle, bkb, kbg, x, y, hurts=None, **k):      # hurts: damage on the way, while he has hold of them
    if hurts: k['hits_'] = hurts
    mv(name, total, hold=hold(*path), throw=dict(frame=frame, dmg=dmg, angle=angle, bkb=bkb, kbg=kbg, releaseX=x, releaseY=y), **k)


# --- Arm Stance: a climbing machine. Slow, long, and it finishes -----------------------------------------------------------------------
mv('jab3', 28, H((9, 10, 9.0, 7.2, 3.9, 6, 40, 50, 88), (9, 10, 5.2, 7.2, 3.4, 6, 40, 50, 88)))
mv('dashAttack', 36, H((12, 14, 8.6, 7.0, 4.5, 13, 42, 55, 82), (12, 14, 4.2, 7.6, 3.8, 10, 48, 50, 78), (15, 19, 8.8, 6.6, 3.8, 8, 55, 50, 55)), drop=('slide', 'traction'), slide=True, traction=0.03,
   events=[ev(6, 'velMul', x=0.75), ev(9, 'vel', x=1.75), ev(20, 'velMul', x=0.6), ev(26, 'velMul', x=0.3)])
mv('utilt', 31, H((7, 7, 7.4, 13.6, 3.8, 9, 95, 42, 84), (7, 7, -7.4, 13.6, 3.8, 9, 85, 42, 84), (8, 11, 0.6, 17.6, 5.2, 11, 88, 44, 88)))
mv('dtilt', 29, H((8, 10, 10.6, 1.9, 3.6, 7, 112, 44, 18), (8, 10, 5.8, 2.2, 3.4, 7, 104, 44, 18), (11, 14, 7.0, 2.4, 3.6, 7, 112, 40, 16)))
mv('usmash', 47, H((15, 16, 8.4, 13.4, 4.4, 14, 98, 34, 96), (15, 16, -8.4, 13.4, 4.4, 14, 82, 34, 96), (15, 16, 0, 11, 4.4, 14, 90, 34, 96), (17, 20, 0.5, 20.6, 5.4, 18, 89, 36, 101)))
mv('dsmash', 50, H((16, 18, 7.0, 3.6, 4.7, 15, 30, 34, 95), (19, 21, -7.0, 3.6, 4.7, 15, 150, 34, 95), (16, 21, 0, 4.0, 3.6, 12, 40, 32, 90)))
z = dict(fkb=16, hitlag=.6)
mv('nair', 38, H((8, 9, 0, 8, 8.8, 2, 75, 0, 0, dict(z, group=0)), (12, 13, 0, 8, 8.8, 2, 75, 0, 0, dict(z, group=1)), (16, 17, 0, 8, 8.8, 2, 75, 0, 0, dict(z, group=2)), (21, 23, 0, 8, 9.8, 7, 45, 45, 94, dict(group=3, dir='pos'))), landingLag=10, autoCancel=[2, 30])
mv('fair', 40, H((11, 11, 5.4, 15.4, 4.2, 12, 45, 35, 88), (12, 13, 9.6, 9.0, 4.8, 15, 38, 38, 96), (14, 15, 8.2, 3.4, 4.4, 15, 285, 24, 84), (12, 15, 3.4, 6.6, 3.4, 11, 40, 35, 88)), landingLag=17, autoCancel=[2, 34])
mv('bair', 36, H((12, 14, -10.0, 9.6, 5.0, 15, 150, 38, 103)), landingLag=15, autoCancel=[2, 30], events=[ev(13, 'vel', x=1.5)])
mv('uair', 34, H((8, 10, 1.2, 17.6, 4.2, 5, 88, 40, 30), (8, 10, 0.6, 12.6, 3.6, 5, 88, 40, 30), (14, 16, 1.2, 18.4, 4.9, 9, 86, 44, 102, dict(group=1)), (14, 16, 0.6, 13.0, 3.9, 9, 86, 44, 102, dict(group=1))), landingLag=9, autoCancel=[2, 26], events=[])
mv('dair', 40, H((12, 14, 0.4, 0.6, 4.6, 13, 275, 26, 80, dict(hitlag=1.2)), (15, 26, 0.4, 0.8, 3.9, 9, 70, 44, 52)), landingLag=17, autoCancel=[2, 33], events=[], onHit='pogoHop', onShield=True, landBounce=1.3)
M['dair'].pop('landingLag', None)
mv('pogoHop', 26, kind='special', airDrift=1, landingLag=6, events=[ev(1, 'vel', y=1.9)])
th('fthrow', 52, ((8, 6.4, 7.2), *[(8 + 2 * i, round(7.0 * c, 2), 7.4) for i, c in zip(range(1, 11), (.41, -.65, -.96, -.13, .84, .84, -.13, -.96, -.65, .41))], (30, 9.0, 8.4)), 30, 12, 38, 72, 72, 9.0, 8.4, events=[])
th('bthrow', 46, ((7, 5.8, 5.2), (13, 1.2, 17.6), (16, -5.6, 12.0), (19, -8.6, 3.4)), 19, 12, 128, 62, 74, -8.6, 3.4, events=[])
th('uthrow', 48, ((6, 5.8, 4.8), (13, 0.7, 21.0), (17, 0.7, 20.2), (20, 0.7, 21.4)), 20, 11, 89, 58, 66, 0.7, 21.4, events=[])
th('dthrow', 48, ((6, 5.4, 11.4), (9, 6.8, 3.0), (25, 6.8, 2.4)), 25, 3, 80, 60, 32, 6.8, 2.6, events=[], hurts=[dict(f=f, dmg=1.2) for f in (12, 15, 18, 21)])

# --- Hand Stance: a trick-shooting acrobat. Quick, close, and it strings together -----------------------------------------------------------
mv('ftiltH', 27, H((6, 7, 7.0, 6.2, 3.2, 5, 60, 34, 34), (8, 10, 9.5, 6.6, 3.2, 5, 60, 34, 34), (11, 13, 10.3, 7.4, 2.8, 5, 75, 34, 30), (14, 16, 8.0, 9.0, 3.1, 3, 118, 36, 16, dict(group=1))))
mv('utiltH', 24, H((5, 6, 5.6, 7.6, 3.8, 5, 84, 42, 44), (7, 8, 3.0, 12.4, 4.4, 5, 88, 42, 44), (9, 10, -1.6, 14.4, 4.2, 5, 92, 42, 44)), events=[ev(12, 'proj', id='flareR', x=2.0, y=13.4)])
mv('nairH', 28, H((5, 14, 0, 7.0, 7.2, 7, 361, 38, 48, dict(dir='pos'))), landingLag=6, autoCancel=[2, 20], events=[ev(8, 'proj', id='bolt', x=5.4, y=7.4), ev(8, 'proj', id='bolt', x=5.4, y=7.4, flip=True)])
mv('fairH', 26, H((6, 9, 8.8, 6.4, 3.6, 9, 42, 38, 64), (6, 9, 4.6, 6.2, 3.2, 5, 62, 34, 40)), landingLag=8, autoCancel=[2, 19])
mv('bairH', 25, H((7, 10, -6.8, 6.6, 4.0, 10, 150, 40, 70), (7, 10, -3.0, 6.4, 3.2, 7, 150, 36, 60)), landingLag=7, autoCancel=[2, 18], events=[])
s = dict(fkb=20, hitlag=.5)
mv('usmashH', 39, H(*[r for g, f in enumerate((11, 14, 17)) for r in ((f, f + 1, 0, 16.4, 5.6, 1.6, 90, 0, 0, dict(s, group=g)), (f, f + 1, 0, 9.4, 4.8, 1.6, 90, 0, 0, dict(s, group=g)))], (21, 23, 0, 18.4, 6.2, 7, 88, 38, 84, dict(group=3)), (21, 23, 0, 10.4, 4.8, 7, 88, 38, 84, dict(group=3))))
mv('dsmashH', 40, H((11, 13, 8.2, 3.4, 4.0, 10, 32, 34, 72), (11, 13, -8.2, 3.4, 4.0, 10, 148, 34, 72), (11, 13, 0, 3.0, 3.8, 8, 60, 32, 66)))
M['dtiltH']['hitboxes'][0]['trip'] = True     # the end of the tail takes their feet from under them; closer in it pops them up
th('fthrowH', 47, ((12, 3.6, 7.8), (19, 9.0, 8.2)), 19, 5, 42, 60, 48, 8.4, 8.2)
th('bthrowH', 42, ((5, 5.4, 5.4), (10, 4.0, 5.2), (15, 0.0, 4.4), (20, -4.6, 6.2), (24, -7.4, 6.8)), 24, 8, 142, 62, 56, -7.4, 6.8, events=[])
th('uthrowH', 50, ((7, 5.4, 5.0), (13, 1.6, 18.6), (18, 0.6, 19.4), (20, 0.6, 21.4), (23, 0.6, 20.4), (24, 0.6, 22.4), (27, 0.6, 21.4), (28, 0.6, 23.4), (31, 0.6, 22.2), (32, 0.6, 24.2), (35, 0.6, 23.0)), 36, 4, 88, 66, 40, 0.6, 23.4, events=[], hurts=[dict(f=f, dmg=1.0) for f in (20, 24, 28, 32)])
th('dthrowH', 48, ((10, 4.4, 15.0), (20, 6.8, 7.2 - 4.6)), 20, 3, 82, 58, 28, 5.34, 2.4)

t = json.dumps(d, indent=2, ensure_ascii=False) + ('\n' if raw.endswith('\n') else '')
open(sys.argv[2], 'w', encoding='utf8', newline='').write(t.replace('\n', '\r\n') if '\r\n' in raw else t)
