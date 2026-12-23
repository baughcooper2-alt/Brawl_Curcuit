"""Kaiser's movelist: writes data/characters/kaiser.json, and gives the clips (acts.py) the frames they must land on.
Distances are in game units (he's 22 tall: 20.1 to the metre), times in frames at 60 a second.      python3 moves.py"""
import json
import os

ROOT = os.path.join(os.path.dirname(os.path.abspath(__file__)), '../../..')
OUT = os.path.join(ROOT, 'BrawlCircuit/Assets/StreamingAssets/data/characters/kaiser.json')
H = 22.0


def hb(i, start, end, x, y, r, dmg=0, angle=0, bkb=0, kbg=0, fkb=0, hitlag=1, type='hit', group=0, **kw):
    return dict(id=i, start=start, end=end, x=x, y=y, r=r, dmg=dmg, angle=angle, bkb=bkb, kbg=kbg, fkb=fkb, hitlag=hitlag, sdi=1, shieldDmg=0, group=group, rehit=0, type=type, **kw)


def pb(r, **kw):
    return hb(0, 0, 0, 0, 0, r, **kw)


def ev(f, t, **kw):
    return dict(f=f, t=t, **kw)


def mv(kind, total, hits=(), events=(), **kw):
    m = dict(kind=kind, total=total, **kw)
    if events:
        m['events'] = list(events)
    m['hitboxes'] = list(hits)
    return m


BATON = dict(prop='kaiser_baton', propBone='handslot.r', propUnfoldLong=True)
M = {}

# --- jabs: left, right cross, bite. No rapid jab: a clean three-hit string --------------------------------------------
M['jab1'] = mv('ground', 18, [hb(0, 4, 5, 9.2, 13.2, 3.9, 2.5, 361, 18, 22), hb(1, 4, 5, 5.0, 12.8, 3.6, 2.5, 361, 18, 22)], next='jab2', window=[6, 17], punch=True)
M['jab2'] = mv('ground', 21, [hb(0, 5, 6, 10.2, 13.0, 4.1, 3, 361, 20, 25), hb(1, 5, 6, 5.6, 12.6, 3.8, 3, 361, 20, 25)], next='jab3', window=[7, 20], punch=True)
M['jab3'] = mv('ground', 32, [hb(0, 7, 9, 11.0, 14.6, 4.6, 5, 38, 66, 82), hb(1, 7, 9, 6.0, 13.6, 4.2, 5, 38, 66, 82)])

# --- dash attack and tilts -------------------------------------------------------------------------------------------
M['dashAttack'] = mv('ground', 38, [hb(0, 8, 12, 7.6, 9.6, 5.4, 9, 76, 74, 42), hb(1, 8, 12, 3.4, 8.6, 5.0, 9, 76, 74, 42),
                                    hb(2, 13, 19, 7.2, 8.4, 4.6, 6, 72, 62, 38), hb(3, 13, 19, 3.2, 7.6, 4.4, 6, 72, 62, 38)], slide=True, traction=0.42)
M['ftilt'] = mv('ground', 32, [hb(0, 9, 11, 17.5, 12.4, 3.0, 10, 361, 34, 86), hb(1, 9, 11, 12.6, 12.4, 3.0, 8.5, 361, 32, 80), hb(2, 9, 11, 7.0, 12.4, 3.4, 8, 361, 30, 76)],
                propFrom=3, propUnfold=6, propUntil=27, **BATON)
M['utilt'] = mv('ground', 30, [hb(0, 6, 7, 11.5, 17.5, 4.6, 7, 100, 38, 72), hb(1, 8, 9, 6.0, 25.5, 5.0, 7, 95, 38, 72), hb(2, 10, 11, -5.0, 25.5, 5.0, 7, 88, 38, 72),
                               hb(3, 12, 13, -11.0, 17.0, 4.6, 6, 100, 36, 68)], propFrom=2, propUnfold=4, propUntil=25, **BATON)
M['dtilt'] = mv('ground', 25, [hb(0, 6, 8, 11.6, 3.4, 3.8, 6, 82, 48, 30, trip=True), hb(1, 6, 8, 6.8, 4.0, 3.8, 6, 82, 48, 30, trip=True)])

# --- smashes ---------------------------------------------------------------------------------------------------------
# full charge: the same slam with the current on: the shock holds them a beat (hitlag) before they fly
M['fsmash'] = mv('ground', 56, [hb(0, 17, 19, 14.6, 9.0, 5.4, 17, 361, 36, 97, notFull=True), hb(1, 17, 19, 8.6, 12.4, 5.2, 15, 361, 34, 93, notFull=True),
                                hb(2, 17, 19, 14.6, 9.0, 5.8, 17, 361, 36, 97, hitlag=2.4, type='electric', full=True),
                                hb(3, 17, 19, 8.6, 12.4, 5.6, 15, 361, 34, 93, hitlag=2.4, type='electric', full=True)],
                 charge={'frame': 11, 'max': 60}, propFrom=1, propUnfold=6, propUntil=48, **BATON)
M['usmash'] = mv('ground', 50, [], [ev(13, 'proj', id='k9Flashbang', x=1.5, y=23.5)], charge={'frame': 9, 'max': 60}, prop='kaiser_flashbang', propBone='handslot.r', propUntil=12)
M['dsmash'] = mv('ground', 50, [hb(0, 10, 12, 11.5, 3.4, 5.0, 14, 32, 34, 88), hb(1, 10, 12, 6.0, 4.0, 4.4, 13, 32, 34, 88),
                                hb(2, 14, 16, -11.5, 3.4, 5.0, 14, 148, 34, 88), hb(3, 14, 16, -6.0, 4.0, 4.4, 13, 148, 34, 88),
                                hb(4, 19, 21, 11.0, 3.4, 4.6, 10, 32, 34, 84)], charge={'frame': 6, 'max': 60}, propFrom=1, propUnfold=5, propUntil=42, **BATON)

# --- aerials ---------------------------------------------------------------------------------------------------------
M['nair'] = mv('air', 40, [hb(0, 6, 9, 0, 10.5, 10.4, 9, 361, 34, 82), hb(1, 10, 21, 0, 10.5, 8.8, 6, 361, 26, 68)], landingLag=9, autoCancel=[1, 32])
M['fair'] = mv('air', 42, [hb(0, 11, 13, 12.4, 11.6, 5.0, 13, 30, 40, 91), hb(1, 11, 13, 7.0, 11.4, 4.6, 11, 32, 38, 86)], landingLag=14, autoCancel=[1, 36])
M['bair'] = mv('air', 39, [hb(0, 10, 12, -13.0, 11.8, 5.2, 14, 150, 32, 101), hb(1, 10, 12, -7.4, 11.6, 4.8, 12, 150, 30, 95)], landingLag=14, autoCancel=[1, 33])
M['uair'] = mv('air', 30, [hb(0, 6, 8, 5.0, 23.8, 5.2, 7.5, 82, 38, 72), hb(1, 6, 8, -1.0, 25.4, 4.8, 7.5, 88, 38, 72)], landingLag=9, autoCancel=[1, 24])
M['dair'] = mv('air', 48, [hb(0, 15, 17, 0, -2.0, 4.6, 14, 270, 26, 82), hb(1, 18, 25, 0, 0.5, 4.8, 9, 55, 36, 74)], landingLag=18, autoCancel=[1, 42])

# --- grabs -----------------------------------------------------------------------------------------------------------
G = dict(type='grab')
M['grab'] = mv('grab', 34, [hb(0, 7, 9, 9.6, 13.2, 4.2, **G), hb(1, 7, 9, 5.0, 12.6, 3.8, **G)])
M['dashGrab'] = mv('grab', 41, [hb(0, 10, 12, 12.4, 12.6, 4.4, **G), hb(1, 10, 12, 7.4, 12.2, 4.2, **G)], slide=True)
M['pivotGrab'] = mv('grab', 37, [hb(0, 10, 12, 11.6, 13.2, 4.8, **G), hb(1, 10, 12, 6.0, 12.8, 4.2, **G)])
M['pummel'] = mv('pummel', 16, pummel={'frame': 6, 'dmg': 1.4})


def throw(total, frame, dmg, angle, bkb, kbg, hold, events=(), **kw):
    x, y = hold[-1][1:3]
    return mv('throw', total, [], events, hold=[dict(f=h[0], x=h[1], y=h[2], vh=h[3] if len(h) > 3 else -0.5) for h in hold],
              throw=dict(dict(frame=frame, dmg=dmg, angle=angle, bkb=bkb, kbg=kbg, releaseX=x, releaseY=y), **{k: kw.pop(k) for k in ('killAt',) if k in kw}), **kw)


M['fthrow'] = throw(42, 18, 8, 40, 66, 62, [(1, 9.5, 12), (8, 4.0, 14.5), (13, 1.0, 21), (18, 11, 10)])
M['bthrow'] = throw(56, 36, 10, 135, 60, 72, [(1, 9.5, 12), (6, 11, 13), (11, 9.5, 9.5), (16, 11.5, 14), (21, 9.5, 9.5), (26, 11.5, 14.5), (31, 3, 20), (36, -11, 13)])
M['uthrow'] = throw(50, 25, 7, 90, 72, 56, [(1, 9.5, 12), (8, 5, 12), (14, 2, 25), (19, 1.5, 32), (25, 1.5, 34)], [ev(25, 'fx', id='kaiserBarkUp', x=1.5, y=22)])
M['dthrow'] = throw(50, 36, 5, 80, 60, 32, [(1, 9.5, 12), (6, 10, 14), (12, 10.5, 0.5, 0), (36, 10.5, 0.5, 0)], victimPose='lieFaceDown')

# --- get-ups and the ledge ---------------------------------------------------------------------------------------------
M['getupAttack'] = mv('ground', 46, [hb(0, 15, 18, 11.0, 3.6, 5.0, 7, 361, 52, 48), hb(1, 21, 24, -11.0, 3.6, 5.0, 7, 361, 52, 48)], intangible=[1, 24], propFrom=8, propUnfold=5, propUntil=40, **BATON)
M['getupAttackDown'] = mv('ground', 44, [hb(0, 14, 16, 10.6, 3.6, 5.0, 7, 361, 52, 48), hb(1, 17, 20, -10.6, 3.6, 5.0, 7, 361, 52, 48)], intangible=[1, 20])
M['getupAttackTrip'] = mv('ground', 38, [hb(0, 11, 13, 10.4, 4.0, 4.6, 5, 361, 50, 44), hb(1, 19, 21, -10.4, 4.0, 4.6, 5, 361, 50, 44)], intangible=[1, 21])
M['ledgeAttack'] = mv('ground', 52, [hb(0, 22, 25, 13.6, 7.4, 5.2, 9, 45, 88, 22), hb(1, 22, 25, 7.6, 7.6, 4.8, 9, 45, 88, 22)], intangible=[1, 24], propFrom=12, propUnfold=5, propUntil=44, **BATON)

# --- specials --------------------------------------------------------------------------------------------------------
M['nspecial'] = mv('special', 40, [hb(0, 12, 15, 9.5, 13.5, 6.8, 4, 45, 0, 0, fkb=52), hb(1, 13, 16, 16.0, 13.5, 6.4, 3, 45, 0, 0, fkb=44)],
                   [ev(1, 'fallCap', v=0.6), ev(12, 'fx', id='kaiserBark', x=9.5, y=16)], airDrift=0.6, landingLag=8)
M['nspecialRecon'] = mv('special', 40, [], [ev(1, 'fallCap', v=0.5), ev(16, 'aimProj', id='laserMark', x=6, y=18.4)], airDrift=0.5, landingLag=8, aim=[1, 15], animAt=16)
M['sspecial'] = mv('special', 48, [hb(0, 12, 20, 9.0, 11.0, 5.0, **G), hb(1, 12, 20, 4.5, 10.0, 4.4, **G)],
                   [ev(1, 'velMul', x=0.3, y=0.5), ev(1, 'gravity', v=0.4), ev(11, 'vel', x=2.9, y=0.5), ev(20, 'gravity', v=1), ev(21, 'velMul', x=0.45)],
                   airDrift=0, landingLag=14, oncePerAir=True, slide=True, traction=0.3, commandGrab={'scare': 'k9Drag', 'pct': 0, 'air': True})
M['k9Drag'] = throw(52, 36, 11, 62, 56, 56, [(1, 9.5, 11), (6, 11.5, 6), (10, 12, 0.5, 0), (36, 12.5, 0.5, 0)], [ev(10, 'vel', x=1.5), ev(20, 'vel', x=1.0), ev(30, 'vel', x=0.4)], victimPose='lie')
M['sspecialRecon'] = mv('special', 36, [], [ev(1, 'fallCap', v=0.6), ev(12, 'proj', id='breachCharge', x=7, y=14)], airDrift=0.6, landingLag=8,
                        detonate={'proj': 'breachCharge', 'proj2': 'breachStuck', 'move': 'breachDetonate'}, prop='kaiser_charge', propBone='handslot.r', propUntil=11)
M['breachDetonate'] = mv('special', 22, [], [ev(1, 'fallCap', v=0.7)], airDrift=0.7, landingLag=6, prop='kaiser_detonator', propBone='handslot.r')
M['uspecial'] = mv('special', 52, [], [ev(1, 'vel', x=0, y=0), ev(1, 'gravity', v=0.25), ev(12, 'proj', id='rappelHook', x=5, y=19, ifNoTether=True),
                                       ev(20, 'vel', x=1.75, y=3.75, ifNoTether=True), ev(20, 'gravity', v=0.8, ifNoTether=True), ev(34, 'gravity', v=1, ifNoTether=True)],
                   tether={'from': 12, 'range': 74, 'speed': 3.8, 'fly': 7, 'air': True}, helpless=True, landingLag=18, turn=True, airDrift=0.5, ledgeGrabFrom=18,
                   prop='kaiser_launcher', propBone='handslot.r', propUntil=44)
M['dspecial'] = mv('special', 32, [], [ev(1, 'fallCap', v=0.6), ev(10, 'recon')], armor={'from': 3, 'to': 12}, animAt=10, airDrift=0.6, landingLag=8)

# --- supers and the Final Smash ----------------------------------------------------------------------------------------
M['super1'] = mv('special', 46, [], [ev(1, 'fallCap', v=0.4), ev(22, 'drone', v=1, x=3, y=27)], airDrift=0.3, landingLag=8, animAt=22)
M['super2'] = mv('special', 54, [], [ev(1, 'fallCap', v=0.4), ev(28, 'drone', v=2, x=8, y=24)], airDrift=0.3, landingLag=8, animAt=28)
M['breaker'] = mv('special', 62, [hb(0, 14, 24, 12.0, 12.0, 8.0, **G), hb(1, 14, 24, 4.0, 11.0, 6.0, **G)],
                  [ev(1, 'vel', x=0, y=0), ev(1, 'gravity', v=0.3), ev(12, 'vel', x=3.4), ev(24, 'velMul', x=0.3), ev(24, 'gravity', v=1)], airDrift=0.2, slide=True, traction=0.3,
                  intangible=[1, 13], commandGrab={'scare': 'breakerThrow', 'pct': 0, 'air': True})
M['breakerThrow'] = throw(46, 21, 14, 45, 90, 90, [(1, 10, 12), (20, 10.5, 12)], [ev(3, 'slowmo'), ev(20, 'cutscene')], killAt=60)

# --- emotes ----------------------------------------------------------------------------------------------------------
M['tauntUp'] = mv('ground', 96)
M['tauntDown'] = mv('ground', 168)
M['tauntSide'] = mv('ground', 78)
M['tauntLeft'] = mv('ground', 84)

for name, m in M.items():
    m['anim'] = name

SHOT = dict(gravity=0)
P = {
    'k9Flashbang': dict(speed=0, vy=2.5, life=15, gravity=0.09, r=1.8, visual='kaiser_flashbang', color=0xBFC7CE, fuse=True, burst='flashBurst', powerPerSec=0.4, pierce=True,
                      hitbox=pb(0, mist=True)),
    'flashBurst': dict(speed=0, life=5, gravity=0, r=10.5, visual='none', explode=10.5, pierce=True, reflect=False, hitbox=pb(10.5, dmg=15, angle=88, bkb=38, kbg=92, hitlag=1.2)),
    'laserMark': dict(speed=9, life=11, gravity=0, r=1.3, visual='beam', color=0x36FF5A, hitbox=pb(1.3, mark=360)),
    'breachCharge': dict(speed=1.9, vy=1.1, life=900, gravity=0.085, r=2.2, visual='kaiser_charge', color=0x3A4048, sticks=True, burst='breachBlast', stickBurst='breachStuck', hitbox=pb(2.2, mist=True)),
    'breachStuck': dict(speed=0, life=900, gravity=0, r=2.2, visual='kaiser_charge', color=0x3A4048, latch='body', burst='breachBlast', pierce=True, reflect=False, hitbox=pb(0, mist=True)),
    'breachBlast': dict(speed=0, life=5, gravity=0, r=10.0, visual='none', explode=10, pierce=True, reflect=False, hitbox=pb(10.0, dmg=12, angle=62, bkb=48, kbg=80, type='explosion')),
    'rappelHook': dict(speed=3.4, vy=3.5, life=12, gravity=0, r=2.2, visual='kaiser_hook', color=0x6A7078, rope=True, reflect=False, hitbox=pb(2.2, dmg=6, angle=72, bkb=46, kbg=48)),
    'droneShot': dict(speed=6, life=40, gravity=0, r=1.8, visual='beam', color=0x7CFF8C, homing=14, reflect=False, hitbox=pb(1.8, dmg=5, angle=45, bkb=0, kbg=0, stun=26, exact=True)),
}

KAISER = dict(
    id='kaiser', name='Kaiser', description='K9 soldier with two modes: a rushdown brawler with bite in Assault, and a slower hunter in Recon who Marks his prey for harder hits.',
    # one of the fastest dashes there is; middling weight
    weight=102, walkSpeed=0.66, walkAccel=0.10, initialDash=2.05, dashFrames=11, runSpeed=1.78, runAccel=0.12, traction=0.11, airSpeed=1.08, airAccelBase=0.01, airAccelAdd=0.042,
    airFriction=0.013, gravity=0.095, maxFall=1.7, fastFall=2.72, fullHop=2.17, shortHop=1.44, doubleJump=2.05, doubleJumps=1, jumpHSpeed=0.95, jumpMomentum=0.75, height=H,
    ecb=dict(w=5.4, h=20.0),
    hurtboxes=[dict(x1=0, y1=3.4, x2=0, y2=8.0, r=3.9), dict(x1=0, y1=9.6, x2=0.6, y2=14.0, r=5.0), dict(x1=0.9, y1=17.4, x2=1.6, y2=18.0, r=4.2)],
    ledgeHang=dict(x=4.6, y=20.0), shieldY=11, shieldR=12.0,
    model=dict(profile='kaiser', color=0x3C5A3A, accent=0x5BE06A, scale=1),
    crawlSpeed=0.34, crawlLow=0.42, ropeBone='handslot.r',
    recon=dict(walk=0.72, dash=0.85, run=0.85, crawl=0.8, markDmg=1.15, markKb=1.12),
    drone=dict(frames1=480, frames2=720, every=240, up=62, shot='droneShot'),
    gearMoves=dict(nspecial=[['recon', 'nspecialRecon']], sspecial=[['recon', 'sspecialRecon']]),
    breaker=dict(name='BREACH AND CLEAR', move='breaker', scene='kaiser_breach', sceneFrames=510, reach=34, sceneHits=[dict(f=f, dmg=3) for f in (330, 352, 374, 396, 418, 436)]),
    supers=dict(super1='super1', super2='super2', names=['RECON DRONE', 'ARMED DRONE', 'BREACH AND CLEAR']),
    projectiles=P, moves=M)


def impact(m):
    """The frame a move's clip must land on, as the game works it out (FighterView.Timeline)."""
    s = min([h['start'] for h in m['hitboxes']], default=None)
    if 'throw' in m:
        s = m['throw']['frame'] - 3
    if 'pummel' in m:
        s = m['pummel']['frame']
    for e in m.get('events', ()):
        if e['t'] in ('proj', 'aim'):
            s = min(s, e['f']) if s is not None else e['f']
    if 'animAt' in m:
        s = m['animAt']
    return int(m['total'] * 0.3) if s is None else s


for _m in M.values():                # the baton's snap as it opens
    if _m.get('propUnfold') and _m.get('prop') == 'kaiser_baton':
        _m.setdefault('events', []).append(ev(_m['propFrom'] + 1, 'fx', id='batonOut', x=8, y=12))

if __name__ == '__main__':
    json.dump(KAISER, open(OUT, 'w'), indent=2)
    print(len(M), 'moves,', len(P), 'projectiles ->', os.path.normpath(OUT))
