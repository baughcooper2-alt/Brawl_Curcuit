"""Grudge's movelist: writes data/characters/grudge.json, and gives the clips (acts.py) the frames they must land on.
Distances are in game units (she's 22.3 to the tip of her mohawk: 20.1 to the metre), times in frames at 60 a second.
Her damage here is Scrappy's (0-49%): a little under everyone else's, so Riled is on a par and Unhinged is above it.      python3 moves.py"""
import json
import os

ROOT = os.path.join(os.path.dirname(os.path.abspath(__file__)), '../../..')
OUT = os.path.join(ROOT, 'BrawlCircuit/Assets/StreamingAssets/data/characters/grudge.json')
H = 22.3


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


M = {}

# --- jabs: left claw, right claw, and with the button still going the digging flurry and its uppercut ------------------------
M['jab1'] = mv('ground', 17, [hb(0, 3, 5, 10.4, 11.6, 4.2, 2, 361, 16, 18), hb(1, 3, 5, 5.4, 11.2, 3.8, 2, 361, 16, 18)], next='jab2', window=[5, 16])
M['jab2'] = mv('ground', 20, [hb(0, 4, 6, 10.8, 11.4, 4.2, 2, 361, 16, 18), hb(1, 4, 6, 5.6, 11.0, 3.8, 2, 361, 16, 18)], next='jabRapid', nextHold='jabRapid', window=[6, 19])
_f = [hb(i, s, s + 1, x, y, r, 0.7, 361, 0, 0, fkb=9 if i % 2 else 7, hitlag=0.5, group=i // 2) for i, (s, x, y, r) in
      enumerate(((4, 11.0, 10.8, 4.6), (4, 5.6, 10.6, 4.4), (8, 11.0, 10.2, 4.6), (8, 5.6, 10.2, 4.4), (12, 11.0, 10.8, 4.6), (12, 5.6, 10.6, 4.4)))]
M['jabRapid'] = mv('ground', 50, [*_f, hb(6, 21, 23, 9.2, 12.4, 5.2, 4, 72, 72, 78, group=3), hb(7, 24, 26, 7.4, 21.5, 4.8, 3.5, 78, 70, 74, group=3)], holdFrom=3, holdTo=14, holdMax=96, animThen={'anim': 'jabFinish', 'from': 15})

# --- dash attack and tilts -------------------------------------------------------------------------------------------
M['dashAttack'] = mv('ground', 40, [hb(0, 7, 11, 9.4, 7.4, 5.0, 8.5, 58, 74, 48), hb(1, 7, 11, 4.0, 6.8, 4.8, 8.5, 58, 74, 48),
                                    hb(2, 12, 20, 8.6, 6.2, 4.4, 5.5, 66, 60, 38), hb(3, 12, 20, 3.6, 5.8, 4.4, 5.5, 66, 60, 38)], slide=True, traction=0.40)
M['ftilt'] = mv('ground', 30, [hb(0, 8, 10, 14.2, 11.0, 4.0, 8.5, 361, 30, 82), hb(1, 8, 10, 8.4, 11.4, 4.0, 7.5, 361, 28, 78)])
M['utilt'] = mv('ground', 27, [hb(0, 5, 6, 8.6, 18.0, 4.4, 5.5, 92, 40, 66), hb(1, 5, 6, -7.6, 18.0, 4.2, 5.5, 88, 40, 66), hb(2, 7, 9, 1.5, 24.6, 5.4, 6.5, 90, 42, 68)])
M['dtilt'] = mv('ground', 21, [hb(0, 5, 7, 12.0, 2.8, 3.8, 5, 84, 40, 26), hb(1, 5, 7, 6.8, 3.0, 3.8, 5, 80, 40, 26)], [ev(5, 'fx', id='grudgeDirt', x=10, y=0.4, v=0.6)], crouch=True)

# --- smashes (past 150% she charges and swings through anything: CharacterDef.grudge.armorAt) ----------------------------
M['fsmash'] = mv('ground', 54, [hb(0, 18, 20, 13.4, 6.6, 5.8, 15.5, 361, 34, 97), hb(1, 18, 20, 7.6, 11.4, 5.4, 14, 361, 32, 93)], [ev(19, 'fx', id='grudgeDirt', x=13, y=0.4, v=1.1)],
                 charge={'frame': 9, 'max': 60})
M['usmash'] = mv('ground', 48, [hb(0, 13, 14, 11.4, 12.4, 5.2, 13, 88, 32, 92), hb(1, 14, 16, 8.4, 22.6, 5.6, 14, 88, 32, 94), hb(2, 16, 18, 0.0, 26.0, 5.8, 14, 90, 32, 94), hb(3, 18, 19, -8.6, 21.0, 5.2, 12, 94, 32, 90)],
                 charge={'frame': 7, 'max': 60})
M['dsmash'] = mv('ground', 48, [hb(0, 9, 11, 11.6, 4.2, 5.0, 12.5, 32, 32, 88), hb(1, 9, 11, -11.6, 4.2, 5.0, 12.5, 148, 32, 88), hb(2, 9, 11, 0, 5.4, 6.0, 11.5, 32, 32, 86),
                                hb(3, 16, 18, 11.6, 4.2, 5.0, 10, 34, 32, 84), hb(4, 16, 18, -11.6, 4.2, 5.0, 10, 146, 32, 84)], charge={'frame': 5, 'max': 60})

# --- aerials ---------------------------------------------------------------------------------------------------------
M['nair'] = mv('air', 38, [hb(0, 5, 8, 0, 9.4, 9.4, 8, 361, 30, 80), hb(1, 9, 24, 0, 9.4, 8.4, 5, 361, 24, 64)], landingLag=8, autoCancel=[1, 30])
M['fair'] = mv('air', 40, [hb(0, 10, 13, 11.4, 9.4, 5.2, 11, 361, 34, 88), hb(1, 10, 13, 6.6, 5.4, 4.8, 10, 361, 32, 84)], [ev(9, 'vel', x=1.15, y=-1.15)], landingLag=13, autoCancel=[1, 34])
M['bair'] = mv('air', 42, [hb(0, 11, 13, -12.4, 9.6, 5.0, 12.5, 142, 32, 98), hb(1, 13, 15, -9.6, 17.0, 5.0, 11.5, 128, 32, 92), hb(2, 11, 14, -6.0, 10.4, 4.6, 11, 142, 30, 90)], landingLag=13, autoCancel=[1, 36])
M['uair'] = mv('air', 30, [hb(0, 5, 6, 10.0, 18.0, 4.6, 6.5, 74, 36, 70), hb(1, 7, 8, 1.0, 25.6, 5.4, 7, 86, 36, 72), hb(2, 9, 10, -9.4, 18.4, 4.6, 6, 104, 36, 68)], landingLag=9, autoCancel=[1, 24])
M['dair'] = mv('air', 60, [hb(0, 15, 19, 1.5, -2.6, 4.0, 13, 270, 24, 86, group=0), hb(1, 15, 19, 1.5, 3.0, 5.4, 10, 52, 40, 74), hb(2, 20, 52, 1.5, -1.0, 4.8, 9, 58, 38, 72)],
               [ev(3, 'vel', x=0.3, y=0.7), ev(14, 'vel', x=0.25, y=-3.2)], landMove='dairDig', landingLag=30, airDrift=0.35)
# (landing it: her claws go in to the knuckle, and she has to tear them out)
M['dairDig'] = mv('ground', 36, [hb(0, 1, 3, 0, 2.2, 8.2, 5, 60, 48, 44)], [ev(1, 'fx', id='grudgeDirt', x=3, y=0.4, v=1.2), ev(24, 'fx', id='grudgeDirt', x=4, y=0.4, v=0.7)], animAt=1)

# --- grabs -----------------------------------------------------------------------------------------------------------
G = dict(type='grab')
M['grab'] = mv('grab', 33, [hb(0, 6, 8, 9.8, 11.6, 4.2, **G), hb(1, 6, 8, 5.2, 11.0, 3.8, **G)])
M['dashGrab'] = mv('grab', 40, [hb(0, 9, 12, 12.0, 11.0, 4.4, **G), hb(1, 9, 12, 6.8, 10.4, 4.2, **G)], slide=True)
M['pivotGrab'] = mv('grab', 36, [hb(0, 9, 11, 12.4, 11.6, 4.8, **G), hb(1, 9, 11, 6.4, 11.2, 4.2, **G)])
M['pummel'] = mv('pummel', 16, pummel={'frame': 6, 'dmg': 1.3})


def throw(total, frame, dmg, angle, bkb, kbg, hold, events=(), **kw):
    x, y = hold[-1][1:3]
    return mv('throw', total, [], events, hold=[dict(f=h[0], x=h[1], y=h[2], vh=h[3] if len(h) > 3 else -0.5) for h in hold],
              throw=dict(frame=frame, dmg=dmg, angle=angle, bkb=bkb, kbg=kbg, releaseX=x, releaseY=y), **kw)


M['fthrow'] = throw(40, 17, 7.5, 40, 64, 62, [(1, 9.0, 12), (8, 5.6, 12.6), (12, 5.2, 12.6), (17, 11.5, 12)])
M['bthrow'] = throw(60, 38, 10, 134, 58, 72, [(1, 9.0, 12), (10, 8.0, 11), (22, 4.0, 11), (27, 1.0, 16), (32, -3, 23), (38, -10.5, 11)])
M['uthrow'] = throw(50, 27, 7.5, 90, 70, 62, [(1, 9.0, 12), (7, 6, 10.5), (15, 1, 30), (21, 1, 32), (27, 1, 23.5)])
M['dthrow'] = throw(58, 42, 3, 78, 62, 30, [(1, 9.0, 12), (6, 9.0, 14), (12, 8.4, 0.5, 0), (42, 8.4, 0.5, 0)], victimPose='lieFaceDown', animAt=22)
M['dthrow']['hits'] = [dict(f=f, dmg=1.4) for f in (22, 30, 38)]     # (the three stomps)

# --- get-ups and the ledge ---------------------------------------------------------------------------------------------
M['getupAttack'] = mv('ground', 44, [hb(0, 13, 17, 9.8, 5.4, 5.0, 6.5, 361, 52, 46), hb(1, 13, 17, -9.8, 5.4, 5.0, 6.5, 361, 52, 46), hb(2, 18, 22, 9.6, 5.4, 4.8, 6.5, 361, 52, 46), hb(3, 18, 22, -9.6, 5.4, 4.8, 6.5, 361, 52, 46)],
                      intangible=[1, 22])
M['getupAttackDown'] = mv('ground', 44, [hb(0, 14, 16, 11.0, 4.2, 5.0, 6.5, 361, 52, 46), hb(1, 20, 22, -11.0, 4.2, 5.0, 6.5, 361, 52, 46)], intangible=[1, 22])
M['getupAttackTrip'] = mv('ground', 36, [hb(0, 10, 12, 10.6, 3.2, 4.6, 5, 361, 50, 42), hb(1, 17, 19, -10.4, 3.2, 4.6, 5, 361, 50, 42)], [ev(10, 'fx', id='grudgeDirt', x=9, y=0.4, v=0.7)], intangible=[1, 19])
M['ledgeAttack'] = mv('ground', 52, [hb(0, 22, 25, 13.4, 6.6, 5.2, 8.5, 45, 88, 22), hb(1, 22, 25, 7.4, 6.8, 4.8, 8.5, 45, 88, 22)], intangible=[1, 24])

# --- specials --------------------------------------------------------------------------------------------------------
# Honey: 1-9 her hand goes to the jar; 10-29 the wand goes round in it as long as the special's held (the jar fills back up); 30 out it
# comes; 44 the lick (CharacterDef.honey: Engine/Grudge.cs runs it).
WAND = dict(prop='grudge_wand', propBone='handslot.r')
M['nspecial'] = mv('special', 64, [], [ev(1, 'fallCap', v=0.6), ev(30, 'fx', id='honeyOut', x=6, y=15), ev(44, 'honey')], airDrift=0.6, landingLag=8, animAt=44, propFrom=30, propUntil=58, **WAND)
M['nspecialDry'] = mv('special', 34, [], [ev(1, 'fallCap', v=0.7)], airDrift=0.7, landingLag=6, animAt=14, propFrom=0, propUntil=28, prop='grudge_wand_dry', propBone='handslot.r')
# both claws down from over her head: whoever is right there drops to their knees with her claws' current in them; nobody, and the claws go
# into the ground and throw her forward
M['sspecial'] = mv('special', 66, [hb(0, 24, 26, 9.6, 9.6, 5.2, 7, 45, 50, 50, type='electric', stun=112, kneel=True, hitlag=1.6), hb(1, 24, 26, 5.4, 14.6, 4.8, 7, 45, 50, 50, type='electric', stun=112, kneel=True, hitlag=1.6)],
                   [ev(1, 'velMul', x=0.4, y=0.5), ev(1, 'gravity', v=0.35), ev(1, 'fallCap', v=0.5), ev(28, 'gravity', v=1), ev(28, 'fallCap', v=1)], airDrift=0.3, landingLag=20, oncePerAir=True, landKeep=True)
M['sspecialRun'] = mv('special', 56, [hb(0, 7, 22, 7.4, 7.6, 5.4, 13, 42, 58, 78, hitlag=1.3), hb(1, 7, 22, 2.6, 7.6, 5.4, 13, 42, 58, 78, hitlag=1.3), hb(2, 23, 30, 6.4, 7.2, 4.8, 9, 45, 50, 70)],
                      [ev(1, 'fx', id='grudgeDirt', x=11, y=0.4, v=1.2), ev(1, 'gravity', v=0.2), ev(1, 'vel', x=0, y=0), ev(6, 'fx', id='grudgeLaunch', x=2, y=5), ev(6, 'vel', x=3.7), ev(23, 'gravity', v=1), ev(30, 'velMul', x=0.5)],
                      airDrift=0.1, landingLag=16, slide=True, traction=0.12, landKeep=True)
M['uspecial'] = mv('special', 50, [hb(0, 9, 12, 5.0, 14.0, 6.4, 6, 80, 62, 34), hb(1, 9, 12, 1.0, 7.4, 5.6, 6, 80, 62, 34), hb(2, 13, 28, 0, 11.4, 8.2, 4, 74, 48, 40)],
                   [ev(1, 'velMul', x=0.2, y=0), ev(1, 'gravity', v=0.12), ev(9, 'vel', x=0.95, y=3.9), ev(9, 'gravity', v=0.86), ev(34, 'gravity', v=1)],
                   steerFrom=9, steerTo=34, steerBase=0.62, steerSpeed=1.35, steerAccel=0.30, helpless=True, landingLag=20, turn=True, airDrift=0.4, ledgeGrabFrom=16)
# Claw Climb: what the up special turns into against a wall or a ceiling (CharacterDef.climb). The frame she's on follows how far she's walked.
M['clawWall'] = mv('special', 40, [], airDrift=0, landingLag=6)
M['clawRoof'] = mv('special', 40, [], airDrift=0, landingLag=6)
M['dspecial'] = mv('special', 26, [], [ev(1, 'fallCap', v=0.6), ev(6, 'shrug')], armor={'from': 3, 'to': 6}, animAt=6, airDrift=0.6, landingLag=8)
M['shrugTired'] = mv('special', 8, [], animAt=3, airDrift=0.6, landingLag=4)

# --- supers and the Final Smash ----------------------------------------------------------------------------------------
M['super1'] = mv('special', 52, [], [ev(1, 'fallCap', v=0.4), ev(24, 'attitude', v=480)], airDrift=0.3, landingLag=8, animAt=24, intangible=[1, 24])
M['super2'] = mv('special', 60, [hb(0, 26, 28, 8.4, 6.0, 7.0, 6, 55, 50, 50)], [ev(1, 'fallCap', v=0.4), ev(26, 'fx', id='hiveSmash', x=9, y=5), ev(26, 'proj', id='beeSwarm', x=9, y=9)], airDrift=0.3, landingLag=8,
                 prop='grudge_hive', propBone='handslot.r', propFrom=3, propUntil=25, intangible=[1, 26])
# Dash Barrage (CharacterDef.barrage: Engine/Grudge.cs): the roar, up to the perch, the bar, the lunge, the landing
M['breaker'] = mv('special', 34, [], [ev(1, 'vel', x=0, y=0), ev(1, 'gravity', v=0), ev(12, 'fx', id='barrageRoar', x=2, y=16)], intangible=[1, 34], animAt=14, airDrift=0, landKeep=True)
M['barrageLeap'] = mv('special', 26, [], intangible=[1, 26], airDrift=0, landKeep=True, animAt=3)
M['barrageAim'] = mv('special', 60, [], intangible=[1, 60], airDrift=0, landKeep=True, animAt=30)
M['barrageDash'] = mv('special', 24, [hb(0, 1, 24, 6.0, 9.0, 8.4, 24, 361, 62, 92, hitlag=1.6), hb(1, 1, 24, -3.0, 9.0, 8.4, 24, 361, 62, 92, hitlag=1.6)], intangible=[1, 24], airDrift=0, landKeep=True, animAt=3)
M['barrageDig'] = mv('special', 26, [hb(0, 1, 3, 0, 4.0, 11.0, 12, 60, 60, 70)], [ev(1, 'fx', id='grudgeDirt', x=3, y=0.4, v=1.8)], intangible=[1, 26], airDrift=0, landKeep=True, animAt=1)

# --- emotes ----------------------------------------------------------------------------------------------------------
M['tauntUp'] = mv('ground', 112)
M['tauntDown'] = mv('ground', 160, [], prop='grudge_jar', propBone='handslot.l', propFrom=16, propUntil=140)
M['tauntSide'] = mv('ground', 104, [], [ev(50, 'fx', id='stingerFlick', x=9, y=16)], prop='grudge_stinger', propBone='handslot.r', propFrom=20, propUntil=50)
M['tauntLeft'] = mv('ground', 112)

for name, m in M.items():
    m['anim'] = name

P = {
    'beeSwarm': dict(speed=1.35, life=400, gravity=0, r=6.0, visual='none', color=0xFFB52E, homing=24, pierce=True, rehitEvery=36, reflect=False,
                     hitbox=pb(6.0, dmg=1.4, angle=80, fkb=15, hitlag=0.4)),
}

GRUDGE = dict(
    id='grudge', name='Grudge', description='Badger berserker whose damage is her power meter: the more she takes, the harder her claws hit. Scrappy, Riled, Unhinged.',
    # quick on the ground and a little light; short legs, strong arms
    weight=97, walkSpeed=0.68, walkAccel=0.10, initialDash=2.0, dashFrames=11, runSpeed=1.72, runAccel=0.12, traction=0.115, airSpeed=1.10, airAccelBase=0.01, airAccelAdd=0.046,
    airFriction=0.013, gravity=0.096, maxFall=1.68, fastFall=2.69, fullHop=2.12, shortHop=1.42, doubleJump=2.04, doubleJumps=1, jumpHSpeed=0.96, jumpMomentum=0.75, height=H,
    ecb=dict(w=5.4, h=18.5),
    hurtboxes=[dict(x1=0, y1=3.4, x2=0, y2=6.6, r=4.2), dict(x1=0.4, y1=8.2, x2=1.2, y2=11.4, r=5.2), dict(x1=2.2, y1=14.4, x2=2.8, y2=15.4, r=4.6)],
    ledgeHang=dict(x=4.6, y=18.0), shieldY=10, shieldR=11.8,
    model=dict(profile='grudge', color=0x3A2A38, accent=0xFF4FA0, scale=1),
    crawlSpeed=0.36, crawlLow=0.50, ropeBone='handslot.r',
    grudge=dict(at=[50, 100], dmg=[1, 1.15, 1.30], armorAt=150),
    honey=dict(max=100, cost=34, heal=5, regen=0.045, swirl=0.45, swirlFrom=10, swirlTo=29, dry='nspecialDry', slow=360, reach=60),
    shrug=dict(frames=300, take=0.5, tired='shrugTired'),
    climb=dict(frames=150, speed=0.85, wall='clawWall', roof='clawRoof', jumpX=1.5, jumpY=2.1, loop=16),
    lunge=dict(move='sspecial', at=28, into='sspecialRun', stop=30),
    barrage=dict(shots=2, up=78, side=0.62, arc=[30, 230], turn=3.6, length=150, speed=11, aim=300, leap='barrageLeap', hold='barrageAim', dash='barrageDash', dig='barrageDig'),
    breaker=dict(name='DASH BARRAGE', move='breaker', reach=400),
    supers=dict(super1='super1', super2='super2', names=['BAD ATTITUDE', 'BEE SWARM', 'DASH BARRAGE']),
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


if __name__ == '__main__':
    json.dump(GRUDGE, open(OUT, 'w'), indent=2)
    print(len(M), 'moves,', len(P), 'projectiles ->', os.path.normpath(OUT))
