"""Maverick's movelist: the frames his clips (acts.py) must land on, and the game's numbers for him.
Distances are in game units (he's 20 to the tip of his crest: 20 to the metre), times in frames at 60 a second. What each move is, in the owner's words:
docs/maverick-moveset.md. `python3 moves.py` writes characters/maverick.json and prints the table. The rules of his own (the rack, altitude, the glide, the gust,
Carpet Rollout) are Sim/Engine/Maverick.cs."""
import json
from pathlib import Path

OUT = Path(__file__).resolve().parents[3] / 'BrawlCircuit/Assets/StreamingAssets/data/characters/maverick.json'
H, UNIT = 20.0, 20.0
RACK = dict(bombs=4, reload=45, shot='bomb', move='nspecialAir')                                                         # one every 0.75 s, standing on solid ground
ALT = dict(per=4.0, most=8)                                                             # ▲: +1% for every `per` units he has dropped, `most` at the most


def hb(i, start, end, x, y, r, dmg=0, angle=0, bkb=0, kbg=0, fkb=0, hitlag=1.0, type='hit', group=0, **kw):
    return dict(id=i, start=start, end=end, x=x, y=y, r=r, dmg=dmg, angle=angle, bkb=bkb, kbg=kbg, fkb=fkb, hitlag=hitlag, sdi=1, shieldDmg=0, group=group, rehit=0, type=type, **kw)


def ev(f, t, **kw):
    return dict(f=f, t=t, **kw)


def sfx(f, id):
    return ev(f, 'sfx', id='maverick/' + id)


def bomb(f, id=None, x=0.0, y=0.0, always=False, instead=None):
    """One out of the rack. always: he has one for this whatever the rack says. instead: what's seen when there's none."""
    return ev(f, 'bomb', x=x, y=y, v=int(always), **({'id': id} if id else {}), **({'to': instead} if instead else {}))


def fx(f, id, x=0.0, y=0.4, v=1.0):
    return ev(f, 'fx', id=id, x=x, y=y, v=v)


def pb(r, **kw):
    return hb(0, 0, 0, 0, 0, r, **kw)


def mv(kind, total, hits=(), events=(), **kw):
    m = dict(kind=kind, total=total, **kw)
    if events:
        m['events'] = list(events)
    m['hitboxes'] = list(hits)
    return m


def throw(total, frame, dmg, angle, bkb, kbg, hold, events=(), **kw):
    """hold: (frame, ahead, up): where he has them by their middle; with a 0 after it, where their feet are."""
    x, y, vh = (*hold[-1][1:], -0.5)[:3]
    return mv('throw', total, [], events, hold=[dict(f=h[0], x=h[1], y=h[2], vh=h[3] if len(h) > 3 else -0.5) for h in hold],
              throw=dict(frame=frame, dmg=dmg, angle=angle, bkb=bkb, kbg=kbg, releaseX=x, releaseY=y, releaseVh=vh), **kw)


STILL = [ev(1, 'vel', x=0, y=0), ev(1, 'gravity', v=0)]
FIRE, GRAB = {}, dict(type='grab')                                                  # (FIRE: which blows are explosions; how that looks is hitfx.json's)
M = {}

# --- jab: peck, peck, and as many more as you like; then one flap to clear the runway --------------------------------------------------------
M['jab1'] = mv('ground', 18, [hb(0, 4, 5, 12.6, 13.0, 3.6, 2, 361, 12, 14, hitlag=.8), hb(1, 4, 5, 7.0, 13.4, 3.8, 2, 361, 12, 14, hitlag=.8)], [sfx(2, 'peck')], next='jab2', window=[6, 17])
M['jab2'] = mv('ground', 20, [hb(0, 4, 5, 12.8, 11.0, 3.6, 2, 361, 12, 14, hitlag=.8), hb(1, 4, 5, 7.0, 12.4, 3.8, 2, 361, 12, 14, hitlag=.8)], [sfx(2, 'peck')], next='rapidJab', nextHold='rapidJab', window=[6, 19])
_f = [hb(j, 3 + 3 * i, 4 + 3 * i, 12.8 if j % 2 == 0 else 7.0, (12.6, 10.8, 13.4, 11.6)[i], 4.2, .6, 361, 6, 8, hitlag=.35, group=i) for i in range(4) for j in (2 * i, 2 * i + 1)]
M['rapidJab'] = mv('ground', 46, [*_f, hb(8, 22, 24, 12.0, 10.0, 6.0, 4, 42, 78, 60, hitlag=1.2, group=4), hb(9, 22, 24, 5.0, 10.0, 6.0, 4, 42, 78, 60, hitlag=1.2, group=4)],
                   [*(sfx(2 + 3 * i, 'peck') for i in range(4)), sfx(19, 'flap')], holdLoop={'from': 1, 'to': 12, 'max': 90}, animThen={'anim': 'rapidJabFinisher', 'from': 13})

# --- dash attack and tilts ----------------------------------------------------------------------------------------------------------------------
M['dashAttack'] = mv('ground', 40, [hb(0, 8, 12, 12.0, 6.0, 4.8, 8, 58, 58, 70, hitlag=1.2), hb(1, 8, 12, 3.0, 5.6, 5.6, 8, 58, 58, 70, hitlag=1.2), hb(2, 13, 20, 9.0, 8.0, 5.4, 5, 70, 52, 50)],
                     [sfx(4, 'flap'), ev(7, 'vel', x=2.2), sfx(8, 'skim'), ev(17, 'vel', x=1.7, y=1.55), sfx(17, 'flap')], slide=True, traction=.04, jumpFrom=22)
M['ftilt'] = mv('ground', 30, [hb(0, 8, 10, 13.6, 12.0, 4.4, 7, 361, 32, 84, hitlag=1.2), hb(1, 8, 10, 7.4, 12.6, 4.4, 6, 361, 30, 80)], [sfx(6, 'swing')])
M['utilt'] = mv('ground', 34, [hb(0, 9, 11, 1.6, 24.0, 5.0, 8, 88, 40, 86, hitlag=1.3), hb(1, 9, 11, 1.2, 17.0, 4.6, 7, 88, 40, 82)], [sfx(3, 'gape'), sfx(9, 'clack')])
M['dtilt'] = mv('ground', 26, [hb(0, 7, 9, 10.0, 2.6, 4.2, 5, 82, 46, 38), hb(1, 7, 9, 5.0, 2.8, 4.0, 5, 82, 46, 38)], [sfx(7, 'slap')], crouch=True)

# --- smashes ---------------------------------------------------------------------------------------------------------------------------------------
M['fsmash'] = mv('ground', 56, [hb(0, 19, 21, 13.6, 10.0, 7.4, 16, 361, 38, 96, hitlag=1.6, **FIRE)], [sfx(3, 'fuse'), fx(19, 'mavBlast', 13.6, 10.0, 1.2), sfx(19, 'boom'), ev(19, 'vel', x=-2.1)],
                 charge={'frame': 12, 'max': 60, 'dmg': .375}, slide=True, traction=.09)
M['usmash'] = mv('ground', 60, [*(hb(i, 16 + 4 * i, 17 + 4 * i, -2.0, 19.0 + 2.6 * i, 4.6 + .9 * i, 3, 90, 0, 0, fkb=30, hitlag=.5, group=i, **FIRE) for i in range(3)), hb(3, 29, 31, -2.0, 27.0, 8.6, 7, 90, 46, 108, hitlag=1.5, group=3, **FIRE)],
                 [sfx(4, 'fuse'), *(q for i in range(3) for q in (fx(16 + 4 * i, 'mavFlak', -2.0, 19.0 + 2.6 * i, .5 + .1 * i), sfx(16 + 4 * i, 'flak'))), fx(29, 'mavFlak', -2.0, 27.0, 1.1), sfx(29, 'boom')], charge={'frame': 9, 'max': 60})
M['dsmash'] = mv('ground', 52, [hb(0, 11, 13, 12.6, 3.6, 5.8, 11, 35, 46, 88, hitlag=1.4), hb(1, 11, 13, -12.6, 3.6, 5.8, 11, 145, 46, 88, hitlag=1.4), hb(2, 11, 13, 0, 4.4, 6.4, 11, 45, 46, 88, hitlag=1.4)],
                 [sfx(8, 'flap'), fx(11, 'mavGust', 12, .4, 1.0), fx(11, 'mavGust', -12, .4, 1.0), sfx(11, 'slam')], charge={'frame': 6, 'max': 60})

# --- in the air ------------------------------------------------------------------------------------------------------------------------------------
M['nair'] = mv('air', 42, [hb(0, 6, 9, 0, 10.0, 9.8, 8, 361, 34, 80), hb(1, 10, 22, 0, 10.0, 9.0, 5, 361, 26, 60)], [sfx(4, 'spin')], landingLag=9, autoCancel=[1, 30])
M['fair'] = mv('air', 42, [hb(0, 10, 13, 13.0, 9.6, 4.8, 10, 361, 32, 90, hitlag=1.2), hb(1, 10, 13, 6.6, 10.0, 4.8, 9, 361, 30, 86)], [sfx(8, 'swing')], landingLag=12, autoCancel=[1, 34])
M['bair'] = mv('air', 48, [hb(0, 11, 13, -10.4, 11.0, 5.4, 13, 140, 34, 98, hitlag=1.5), hb(1, 11, 13, -4.6, 11.0, 5.0, 12, 140, 32, 94, hitlag=1.4)], [sfx(8, 'flap'), sfx(11, 'clap')], landingLag=14, autoCancel=[1, 36])
M['uair'] = mv('air', 44, [hb(0, 11, 13, 3.0, 20.0, 5.6, 9, 86, 38, 88, hitlag=1.3), hb(1, 11, 13, -3.4, 20.0, 5.6, 9, 94, 38, 88, hitlag=1.3)], [sfx(8, 'flap'), sfx(11, 'clap')], landingLag=13, autoCancel=[1, 36])
M['dair'] = mv('air', 58, [hb(0, 15, 24, 0, .4, 6.0, 10, 275, 24, 86, hitlag=1.4, alt=1.0)], [ev(1, 'velMul', x=.6, y=.2), ev(1, 'gravity', v=.35), ev(13, 'gravity', v=1), ev(13, 'vel', x=0, y=-3.0), sfx(13, 'dive')],
               landMove='dairLand', landingLag=22, airDrift=.5)
M['dairLand'] = mv('special', 26, [hb(0, 1, 2, 0, 2.6, 8.4, 4, 80, 48, 36)], [fx(1, 'mavDust', 0, .4, 1.0), sfx(1, 'slap')], animAt=1, landKeep=True)

# --- grabs: with his feet, as a hawk does ---------------------------------------------------------------------------------------------------------
M['grab'] = mv('grab', 34, [hb(0, 8, 10, 9.4, 8.6, 4.4, **GRAB), hb(1, 8, 10, 4.6, 8.6, 4.0, **GRAB)], [sfx(5, 'flap')])
M['dashGrab'] = mv('grab', 42, [hb(0, 10, 13, 10.8, 7.6, 4.6, **GRAB), hb(1, 10, 13, 5.4, 7.6, 4.2, **GRAB)], [sfx(5, 'flap')], slide=True)
M['pivotGrab'] = mv('grab', 40, [hb(0, 10, 12, 11.0, 8.6, 4.8, **GRAB), hb(1, 10, 12, 5.4, 8.6, 4.2, **GRAB)], [sfx(5, 'flap')])
HOLD = (1, 8.6, 9.0)
M['pummel'] = mv('pummel', 18, pummel={'frame': 6, 'dmg': 1.2}, events=[sfx(6, 'peck')])
M['fthrow'] = throw(40, 14, 8, 40, 66, 70, [HOLD, (9, 6.4, 9.4), (14, 12.6, 9.6)], [sfx(12, 'kick')])
M['bthrow'] = throw(68, 32, 10, 138, 64, 78, [HOLD, (10, 8.0, 12.0), (18, 9.6, 27.0), (25, 3.0, 40.0), (32, -8.4, 41.0)], [sfx(8, 'flap'), sfx(20, 'flap'), sfx(32, 'kick')])
M['uthrow'] = throw(74, 48, 9, 90, 70, 70, [HOLD, (10, 9.2, 0, 0), (48, 9.2, 0, 0)], [bomb(14, always=True), sfx(26, 'fuse'), fx(48, 'mavBlast', 9.2, 2.0, 1.1), sfx(48, 'boom')], animAt=48)
M['dthrow'] = throw(72, 38, 6, 78, 98, 44, [HOLD, (8, 5.0, 14.0), (18, 1.0, 26.0), (24, 1.0, 24.0), (31, 1.0, 13.0), (38, 1.0, 0, 0)], [sfx(8, 'flap'), bomb(20, always=True), sfx(24, 'whistle'), fx(31, 'mavBlast', 1.0, 15.0, 1.0), sfx(31, 'boom'), sfx(38, 'slam')], animAt=22)
M['dthrow']['hits'] = [dict(f=31, dmg=4)]

# --- get-ups and the ledge ------------------------------------------------------------------------------------------------------------------------
M['getupAttack'] = mv('ground', 46, [hb(0, 15, 17, 9.8, 4.4, 5.2, 6, 361, 54, 46), hb(1, 21, 23, -9.8, 4.4, 5.2, 6, 361, 54, 46)], [sfx(14, 'kick'), sfx(20, 'kick')], intangible=[1, 23])
M['getupAttackDown'] = mv('ground', 46, [hb(0, 14, 17, 10.4, 3.4, 5.4, 6, 361, 54, 46), hb(1, 14, 17, -10.4, 3.4, 5.4, 6, 361, 54, 46)], [sfx(7, 'slap'), sfx(14, 'slam'), fx(14, 'mavGust', 10, .4, .7), fx(14, 'mavGust', -10, .4, .7)], intangible=[1, 20])
M['getupAttackTrip'] = mv('ground', 44, [hb(0, 15, 18, 9.6, 4.0, 6.0, 5, 361, 50, 42), hb(1, 15, 18, 2.4, 3.6, 5.6, 5, 361, 50, 42)], [sfx(15, 'slam')], intangible=[1, 18])
M['ledgeAttack'] = mv('ground', 56, [hb(0, 25, 28, 13.0, 7.0, 5.2, 8, 45, 86, 24), hb(1, 25, 28, 6.4, 7.4, 5.0, 8, 45, 86, 24)], [sfx(6, 'flap'), sfx(16, 'flap'), sfx(24, 'kick')], intangible=[1, 28])

# --- neutral special: Bomb Toss ---------------------------------------------------------------------------------------------------------------------
M['nspecial'] = mv('special', 44, [], [sfx(6, 'fuse'), bomb(18, 'bombLob', 9, 17), sfx(18, 'swing')], landKeep=True)
M['nspecialAir'] = mv('special', 26, [], [sfx(8, 'click'), bomb(10, 'bomb', 4.4, 8.5)], holdLoop={'from': 2, 'to': 10, 'max': 60}, airDrift=1.0, landingLag=8)
M['bombDry'] = mv('special', 46, [], [sfx(8, 'rattle'), sfx(16, 'rattle'), fx(24, 'mavFeather', -3, 14, 1.0)], animAt=24, landKeep=True)
M['bombDryAir'] = mv('special', 30, [], [sfx(6, 'rattle'), fx(12, 'mavFeather', -3, 8, 1.0)], animAt=12, airDrift=1.0, landingLag=8)

# --- side special: in the air Banking Run, on the ground Backblast -------------------------------------------------------------------------------------
_u = [ev(1, 'vel', x=.6, y=.5), ev(1, 'gravity', v=0), ev(5, 'vel', x=2.5, y=-1.9), ev(10, 'vel', x=3.3, y=-1.2), ev(14, 'vel', x=3.5, y=.1), ev(18, 'vel', x=3.0, y=1.4), ev(22, 'vel', x=2.2, y=1.9), ev(26, 'gravity', v=1), ev(26, 'velMul', x=.6, y=.6)]
M['sspecialAir'] = mv('special', 34, [hb(0, 8, 14, 6.6, 7.6, 6.4, 10, 48, 48, 78, hitlag=1.2), hb(1, 15, 22, 6.0, 9.4, 5.8, 8, 70, 48, 66)], [*_u, sfx(4, 'swoop')], airDrift=.2, landingLag=12, oncePerAir=True, landKeep=True)
M['sspecial'] = mv('special', 96, [hb(0, 14, 16, 5.0, 9.0, 8.4, 18, 361, 48, 84, hitlag=1.7, **FIRE), hb(1, 15, 34, -4.0, 9.4, 6.4, 18, 361, 48, 84, hitlag=1.7)],
                   [sfx(3, 'fuse'), fx(14, 'mavBlast', 5.0, 9.4, 1.3), sfx(14, 'boom'), ev(14, 'selfDmg', v=5), ev(14, 'vel', x=-2.3, y=1.13), sfx(38, 'slam'), ev(39, 'velMul', x=.4)], faceAway=True, slide=True, traction=.10, landKeep=True)

# --- up special: Downdraft --------------------------------------------------------------------------------------------------------------------------------
M['uspecial'] = mv('special', 52, [hb(0, 9, 12, 0, -1.0, 7.6, 5, 280, 40, 50, hitlag=.9)], [ev(1, 'velMul', x=.4, y=.1), ev(1, 'gravity', v=.2), ev(9, 'vel', y=3.75), ev(9, 'gravity', v=1), sfx(5, 'gather'), sfx(9, 'bigflap'), fx(9, 'mavDowndraft', 0, -2, 1.0)],
                   gust=dict(w=16, h=44, push=2.1, **{'from': 9, 'to': 17}), airDrift=.9, helpless=True, landingLag=16, ledgeGrabFrom=14)

# --- down special: Pelican Dive ----------------------------------------------------------------------------------------------------------------------------
_d = [ev(18, 'vel', x=1.5, y=-3.9), ev(18, 'gravity', v=0), sfx(18, 'dive')]
M['dspecial'] = mv('special', 90, [hb(0, 18, 90, 4.0, 1.6, 5.6, 11, 60, 44, 82, hitlag=1.5, alt=1.0)], [ev(1, 'vel', x=0, y=0), ev(5, 'vel', x=.4, y=2.0), sfx(5, 'flap'), *_d], landMove='diveLand', onHit='diveHit', airDrift=.35)
M['dspecialAir'] = mv('special', 90, [hb(0, 18, 90, 4.0, 1.6, 5.6, 11, 60, 44, 82, hitlag=1.5, alt=1.0)], [ev(1, 'velMul', x=.5, y=.2), ev(1, 'gravity', v=.3), ev(6, 'vel', x=.3, y=1.0), *_d], landMove='diveLand', onHit='diveHit', airDrift=.35)
M['diveHit'] = mv('special', 34, [], [ev(1, 'vel', x=-.6, y=1.9), ev(1, 'gravity', v=1), sfx(1, 'flap')], animAt=6, landKeep=True)                 # off whoever he hit, back into the air
M['diveLand'] = mv('special', 60, [], [ev(1, 'vel', x=0), bomb(1, 'diveBurst', 5.0, 2.0, instead='mavDust'), sfx(2, 'stuck'), sfx(34, 'pop')], animAt=1, landKeep=True)     # stuck till 34, then up

# --- the meter: nothing for one bar, Carpet Rollout for two, Warhead for three ----------------------------------------------------------------------------------
C = dict(move='super2', count=8, every=8, pair=3, up=14, drop=62, to=130, down=140, landed=170, rise=6.4, high=.74, **{'from': 50})     # (its frames: Maverick.cs, CarpetRun)
M['super2'] = mv('special', 176, [], [*STILL, sfx(6, 'gather'), sfx(14, 'bigflap'), *(ev(C['drop'] + C['every'] * 2 * (i // 2) + C['pair'] * (i % 2), 'proj', id='carpetBomb', x=0, y=0) for i in range(C['count'])), sfx(52, 'flyby'), sfx(170, 'flap')],
                 intangible=[1, 150], animAt=14, airDrift=0, landKeep=True)
M['breaker'] = mv('special', 62, [hb(0, 12, 20, 10.6, 5.0, 7.0, hitlag=1, **GRAB), hb(1, 12, 20, -10.6, 5.0, 7.0, hitlag=1, **GRAB), hb(2, 12, 20, 0, 4.0, 7.4, hitlag=1, **GRAB), hb(3, 12, 24, 0, -9.0, 9.0, hitlag=1, air=True, **GRAB)],
                  [ev(1, 'vel', x=0, y=0), ev(1, 'gravity', v=.2), sfx(3, 'gather'), sfx(12, 'bigflap'), fx(12, 'mavDowndraft', 0, -2, 1.4), ev(24, 'gravity', v=1)], intangible=[1, 14], commandGrab=dict(scare='breakerThrow', pct=0, air=True, leave=True), landKeep=True)
# whoever it is stays where they were caught (stay); he goes. The scene, then the bomb
# (34 in one blow launches far harder than the others' 14 to 16 after a beating, so its launch is lower: a fresh opponent lives, one over killAt never does)
M['breakerThrow'] = throw(76, 46, 34, 80, 80, 52, [(1, 8.0, 3.0, 0)], [*STILL, ev(3, 'slowmo'), sfx(12, 'bigflap'), fx(12, 'mavDowndraft', 0, -2, 1.4), ev(12, 'vel', y=6.5), ev(30, 'cutscene'), ev(45, 'nuke', id='warheadBurst'),
                          sfx(46, 'nuke'), ev(46, 'vel', y=0), ev(46, 'gravity', v=1)], animAt=12)
M['breakerThrow']['hold'][0]['stay'] = True
M['breakerThrow']['throw'].update(releaseStay=True, killAt=60)

# --- emotes ----------------------------------------------------------------------------------------------------------------------------------------------------
M['tauntUp'] = mv('ground', 150, [], [sfx(30, 'lick'), sfx(66, 'wind')], animAt=66)
M['tauntDown'] = mv('ground', 210, [], [sfx(26, 'seat'), sfx(44, 'engine')], animAt=30)
M['tauntSide'] = mv('ground', 140, [], [sfx(18, 'salute'), sfx(62, 'goggles'), sfx(88, 'thumb')], animAt=18)
M['tauntLeft'] = mv('ground', 190, [], [sfx(16, 'paper'), sfx(58, 'paper'), sfx(92, 'paper'), sfx(128, 'gulp')], animAt=20)

for _n, _m in M.items():
    _m['anim'] = _n

# they fall, and go off on the first thing they touch: somebody, a floor, a platform, a wall. drift: let go of, one keeps this much of the speed he had
_falls = dict(sits=True, landBurst=True, round=True, detonates=True, r=2.4, visual='maverick_bomb', color=0xE0342E)
_blast = dict(speed=0, gravity=0, visual='none', color=0xFFB020, pierce=True, reflect=False)
P = {
    'bomb': dict(speed=0, vy=-1.2, life=240, gravity=.13, burst='bombBurst', drift=1.0, hitbox=pb(3.0, dmg=7, angle=66, bkb=46, kbg=56), **_falls),
    'bombLob': dict(speed=.95, vy=1.0, life=240, gravity=.12, burst='bombBurst', hitbox=pb(3.0, dmg=9, angle=58, bkb=50, kbg=60), **_falls),
    'bombBurst': dict(life=5, r=7.0, explode=7.0, hitbox=pb(7.0, dmg=7, angle=70, bkb=46, kbg=56, hitlag=1.1), **_blast),
    'diveBurst': dict(life=4, r=8.0, explode=8.0, hitbox=pb(8.0, dmg=6, angle=70, bkb=56, kbg=60, hitlag=1.3), **_blast),
    'carpetBomb': dict(speed=0, vy=-3.4, life=240, gravity=.10, burst='carpetBurst', reflect=False, hitbox=pb(2.6, dmg=11.5, angle=74, bkb=54, kbg=62), **{**_falls, 'r': 3.0, 'detonates': False}),
    # (narrow, so that a body fits between two of them: "the gaps between the rings are safe")
    'carpetBurst': dict(life=5, r=4.0, explode=8.0, hitbox=pb(4.0, dmg=11.5, angle=74, bkb=54, kbg=62, hitlag=1.3), **_blast),
    'warheadBurst': dict(life=6, r=40.0, explode=30.0, hitbox=pb(40.0, dmg=24, angle=70, bkb=70, kbg=86, hitlag=1.6), **_blast),
}

MAVERICK = dict(
    id='maverick', name='Maverick', description='A pelican with a crate of bombs, a very good opinion of himself and nowhere to put either. Stays above you until he runs out of things to drop.',
    # light and slow on his feet; the air is his
    weight=90, walkSpeed=.62, walkAccel=.08, initialDash=1.62, dashFrames=12, runSpeed=1.42, runAccel=.09, traction=.100, airSpeed=1.22, airAccelBase=.012, airAccelAdd=.062,
    airFriction=.010, gravity=.092, maxFall=1.50, fastFall=2.45, fullHop=2.24, shortHop=1.42, doubleJump=2.14, doubleJumps=2, jumpHSpeed=.90, jumpMomentum=.80, height=H,
    ecb=dict(w=6.6, h=17.0),
    hurtboxes=[dict(x1=0, y1=3.0, x2=0, y2=4.0, r=3.2), dict(x1=-.6, y1=8.6, x2=.2, y2=10.4, r=4.6), dict(x1=1.2, y1=15.4, x2=2.2, y2=15.8, r=3.4)],
    ledgeHang=dict(x=6.6, y=17.6), shieldY=9.6, shieldR=12.0, crawlSpeed=0,
    model=dict(profile='maverick', color=0x7A4A2C, accent=0xFFA21A, scale=1), ground=dict(brake=2.2, dashRise=2, runTurn=6),
    maverick=dict(rack=RACK, alt=ALT, glide=dict(frames=90, fall=.32), swoop=dict(move='sspecialAir', x=3.0, y=5.0, **{'from': 8, 'to': 26}), carpet=C),
    # (in the air, or with nothing left in the rack, the special is another move)
    gearMoves=dict(nspecial=[['dry+air', 'bombDryAir'], ['dry', 'bombDry'], ['air', 'nspecialAir']], sspecial=[['air', 'sspecialAir']], dspecial=[['air', 'dspecialAir']]),
    breaker=dict(name='WARHEAD', move='breaker', reach=44, scene='maverick_warhead', sceneFrames=1000, pose={'move': 'tauntSide', 'from': 84, 'to': 112}),
    supers=dict(super2='super2', names=['', 'CARPET ROLLOUT', 'WARHEAD']),
    projectiles=P, moves=M)


def impact(m):
    """The frame a move's clip must land on, as the game works it out (FighterView.Timeline)."""
    s = min([h['start'] for h in m['hitboxes']], default=None)
    if 'throw' in m:
        s = m['throw']['frame'] - 3
    if 'pummel' in m:
        s = m['pummel']['frame']
    for e in m.get('events', ()):
        if e['t'] in ('proj', 'aim', 'bomb'):
            s = min(s, e['f']) if s is not None else e['f']
    if 'animAt' in m:
        s = m['animAt']
    return int(m['total'] * .3) if s is None else s


if __name__ == '__main__':
    OUT.write_text(json.dumps(MAVERICK, indent=2) + '\n')
    for n, m in M.items():
        d = m.get('throw', {}).get('dmg') or m.get('pummel', {}).get('dmg') or max([h['dmg'] for h in m['hitboxes']], default=0)
        print(f"{n:16s} {m['total']:4d} frames  lands on {impact(m):3d}  {d or '':>4}")
    print(len(M), 'moves,', len(P), 'projectiles ->', OUT.name)
