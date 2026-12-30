"""Kroakus's movelist: writes data/characters/kroakus.json, and gives the clips (acts.py) the frames they must land on.
Distances are in game units (he's 20 to the top of his headband: 18 to the metre), times in frames at 60 a second.
What each move is: docs/kroakus-moveset.md. The rules of his own (aimed launch, chain, smoke, wall cling): Engine/Kroakus.cs.  python3 moves.py"""
import json
import os

ROOT = os.path.join(os.path.dirname(os.path.abspath(__file__)), '../../..')
OUT = os.path.join(ROOT, 'BrawlCircuit/Assets/StreamingAssets/data/characters/kroakus.json')
H = 20.0


def hb(i, start, end, x, y, r, dmg=0, angle=0, bkb=0, kbg=0, fkb=0, hitlag=1, type='slash', group=0, **kw):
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


def smoke(f, x=0.0, y=4.0, v=1.0):
    return ev(f, 'fx', id='kroSmoke', x=x, y=y, v=v)


HIT = dict(type='hit')
STILL = [ev(1, 'vel', x=0, y=0), ev(1, 'gravity', v=0)]
M = {}

# --- jabs: right arm, left arm, then the smoke bomb he hops out of ------------------------------------------------------------------
M['jab1'] = mv('ground', 18, [hb(0, 4, 5, 10.6, 11.2, 3.8, 2.2, 361, 14, 16), hb(1, 4, 5, 5.6, 11.0, 3.6, 2.2, 361, 14, 16)], next='jab2', window=[6, 17])
M['jab2'] = mv('ground', 19, [hb(0, 4, 5, 11.0, 10.4, 3.9, 2.2, 361, 14, 16), hb(1, 4, 5, 6.0, 10.4, 3.6, 2.2, 361, 14, 16)], next='jab3', nextHold='jab3', window=[7, 18])
M['jab3'] = mv('ground', 40, [hb(0, 10, 13, 8.6, 6.6, 7.4, 5, 38, 62, 62, hitlag=0.8, **HIT)], [smoke(10, 7.0, 3.5, 1.1), ev(12, 'vel', x=-1.5, y=1.05)], intangible=[10, 22])

# --- dash attack and tilts ----------------------------------------------------------------------------------------------------------
M['dashAttack'] = mv('ground', 38, [hb(0, 8, 12, 9.6, 3.8, 4.4, 8, 80, 70, 44, **HIT), hb(1, 8, 12, 4.0, 3.6, 4.2, 8, 80, 70, 44, **HIT), hb(2, 13, 20, 8.6, 3.4, 3.8, 5.5, 78, 58, 36, **HIT)], slide=True, traction=0.36)
M['ftilt'] = mv('ground', 33, [hb(0, 9, 11, 15.6, 10.4, 4.6, 9, 361, 32, 84), hb(1, 9, 11, 8.6, 10.6, 4.6, 7.5, 361, 30, 78)])
M['utilt'] = mv('ground', 30, [hb(0, 6, 7, 11.4, 16.0, 4.2, 6, 88, 42, 66), hb(1, 7, 9, 2.0, 25.6, 5.0, 7, 90, 44, 68), hb(2, 9, 10, -9.6, 18.6, 4.2, 6, 94, 42, 66)])
M['dtilt'] = mv('ground', 25, [hb(0, 5, 7, 10.8, 2.8, 3.9, 5.5, 82, 44, 28), hb(1, 5, 7, 5.4, 3.0, 3.8, 5.5, 82, 44, 28), hb(2, 8, 10, -10.8, 2.8, 3.9, 5.5, 98, 44, 28), hb(3, 8, 10, -5.4, 3.0, 3.8, 5.5, 98, 44, 28)], crouch=True)

# --- smashes ------------------------------------------------------------------------------------------------------------------------
M['fsmash'] = mv('ground', 50, [hb(0, 15, 17, 15.0, 9.6, 4.9, 15, 361, 34, 98), hb(1, 15, 17, 8.2, 10.0, 5.2, 13.5, 361, 32, 94)], charge={'frame': 8, 'max': 60})
_u = [hb(i, s, s + 2, x, 22.4, 5.4, 1.6, 90, 0, 0, fkb=12, hitlag=0.5, group=i // 2) for i, (s, x) in enumerate((s, x) for s in (11, 15, 19, 23) for x in (-4.6, 4.6))]
M['usmash'] = mv('ground', 50, [hb(9, 10, 12, 0, 13.0, 6.6, 1, 90, 0, 0, fkb=34, hitlag=0.4, group=5), *_u, hb(8, 28, 30, 0, 25.0, 7.6, 8.5, 88, 40, 108, group=4, hitlag=1.3)], charge={'frame': 7, 'max': 60})
M['dsmash'] = mv('ground', 46, [hb(0, 9, 11, 14.6, 4.0, 4.8, 12.5, 30, 34, 88), hb(1, 9, 11, 7.6, 4.0, 4.8, 11, 30, 32, 86), hb(2, 13, 15, -14.6, 4.0, 4.8, 12.5, 150, 34, 88), hb(3, 13, 15, -7.6, 4.0, 4.8, 11, 150, 32, 86)], charge={'frame': 6, 'max': 60})

# --- aerials ------------------------------------------------------------------------------------------------------------------------
_n = [hb(i, s, s + 2, x, 9.6, 5.6, 1.5, 75, 0, 0, fkb=16, hitlag=0.4, group=i // 2) for i, (s, x) in enumerate((s, x) for s in (6, 11, 16, 21) for x in (-6.4, 6.4))]
M['nair'] = mv('air', 42, [*_n, hb(8, 27, 29, 0, 9.6, 10.0, 4.5, 361, 44, 84, group=4)], [ev(5, 'gravity', v=0.55), ev(30, 'gravity', v=1)], landingLag=9, autoCancel=[1, 34], airDrift=1.9)
M['fair'] = mv('air', 38, [hb(0, 7, 9, 11.0, 10.8, 4.4, 4.5, 60, 0, 0, fkb=26, hitlag=0.7), hb(1, 7, 9, 5.6, 9.8, 4.0, 4.5, 60, 0, 0, fkb=26, hitlag=0.7), hb(2, 15, 17, 11.6, 9.4, 4.8, 7, 361, 34, 92, group=1), hb(3, 15, 17, 6.0, 9.0, 4.4, 7, 361, 34, 92, group=1)], landingLag=10, autoCancel=[1, 30])
M['bair'] = mv('air', 38, [hb(0, 9, 11, -12.8, 9.4, 4.6, 13, 144, 34, 98, **HIT), hb(1, 9, 11, -6.6, 9.4, 4.4, 12, 144, 32, 92, **HIT), hb(2, 12, 15, -10.6, 9.0, 3.8, 8, 144, 26, 70, **HIT)], landingLag=11, autoCancel=[1, 32])
M['uair'] = mv('air', 32, [hb(0, 6, 7, 8.6, 16.6, 4.4, 8, 72, 38, 78, **HIT), hb(1, 7, 10, 0.6, 23.6, 5.4, 9.5, 88, 38, 82, **HIT), hb(2, 11, 12, -8.6, 16.0, 4.2, 7, 108, 34, 72, **HIT)], landingLag=8, autoCancel=[1, 26])
# the kunai goes straight down (CharacterDef.kroakus.drop): it bites someone or something and he follows it, or nothing and he floats
M['dair'] = mv('air', 34, [], [ev(1, 'velMul', x=0.4, y=0.2), ev(1, 'gravity', v=0.12), ev(9, 'sfx', id='kroakus/chain_throw')], landingLag=12, airDrift=0.4, animAt=9)
M['dairFloat'] = mv('special', 40, [], [ev(1, 'gravity', v=0.45), ev(1, 'fallCap', v=0.42)], landingLag=18, airDrift=0.7, holdFrom=8, holdTo=36, holdMax=9999, ledgeGrabFrom=1)
M['dairSlam'] = mv('special', 40, [hb(0, 2, 40, 0, 1.0, 5.6, 9, 275, 26, 70, hitlag=1.2, **HIT)], [ev(1, 'gravity', v=0), ev(1, 'vel', x=0, y=-5.4), ev(1, 'fallCap', v=4)], airDrift=0, landMove='dairCrash', landingLag=24, animAt=2)
M['dairCrash'] = mv('special', 30, [hb(0, 1, 3, 9.6, 3.0, 6.2, 8, 62, 56, 58, hitlag=1.2, **HIT), hb(1, 1, 3, -9.6, 3.0, 6.2, 8, 118, 56, 58, hitlag=1.2, **HIT), hb(2, 4, 8, 18.0, 2.6, 4.6, 5.5, 66, 50, 46, **HIT), hb(3, 4, 8, -18.0, 2.6, 4.6, 5.5, 114, 50, 46, **HIT)],
                     [ev(1, 'fx', id='kroCrash', x=0, y=0.4, v=1.3)], animAt=1, landKeep=True)

# --- grabs --------------------------------------------------------------------------------------------------------------------------
G = dict(type='grab')
M['grab'] = mv('grab', 32, [hb(0, 6, 8, 9.6, 10.6, 4.0, **G), hb(1, 6, 8, 5.0, 10.2, 3.8, **G)])
M['dashGrab'] = mv('grab', 42, [hb(0, 10, 13, 17.0, 11.4, 3.8, **G), hb(1, 10, 13, 10.6, 11.4, 3.8, **G), hb(2, 10, 13, 5.0, 10.6, 3.8, **G)], [ev(8, 'sfx', id='kroakus/tongue')], slide=True, reel=9)
M['pivotGrab'] = mv('grab', 35, [hb(0, 8, 10, 12.0, 10.6, 4.4, **G), hb(1, 8, 10, 6.0, 10.2, 4.0, **G)])
M['pummel'] = mv('pummel', 15, pummel={'frame': 6, 'dmg': 1.2})


def throw(total, frame, dmg, angle, bkb, kbg, hold, events=(), **kw):
    x, y = hold[-1][1:3]
    return mv('throw', total, [], events, hold=[dict(f=h[0], x=h[1], y=h[2], vh=h[3] if len(h) > 3 else -0.5) for h in hold],
              throw=dict(frame=frame, dmg=dmg, angle=angle, bkb=bkb, kbg=kbg, releaseX=x, releaseY=y), **kw)


M['fthrow'] = throw(42, 19, 8, 42, 62, 62, [(1, 8.4, 10.5), (7, 5.6, 17), (13, 3.0, 23), (17, 10.0, 12), (19, 11.6, 3.5)], [ev(19, 'fx', id='kroDust', x=12, y=0.4, v=0.8)])
# the bomb at his own feet hides him; the one in front goes off higher up and he comes out of it feet first, behind them
M['bthrow'] = throw(56, 36, 10, 136, 60, 74, [(1, 8.4, 10.5), (36, 7.6, 10.5)], [smoke(12, 0, 3.5, 1.2), smoke(30, 14.0, 17.0, 1.0)], hidden=[14, 29], animAt=33)
M['uthrow'] = throw(46, 25, 8, 90, 68, 66, [(1, 8.4, 10.5), (6, 5, 14), (13, 2.0, 27), (19, 1.0, 27), (25, 0.6, 21)], animAt=22)
M['dthrow'] = throw(66, 50, 3, 74, 60, 32, [(1, 8.4, 10.5), (6, 8.8, 13), (11, 7.6, 1.0, 0), (50, 7.6, 1.0, 0)], victimPose='lieFaceDown', animAt=25)
M['dthrow']['hits'] = [dict(f=f, dmg=1.3) for f in (25, 31, 37, 43)]          # (the crescent going round under him)

# --- get-ups and the ledge ----------------------------------------------------------------------------------------------------------
M['getupAttack'] = mv('ground', 42, [hb(0, 14, 18, 8.8, 9.0, 5.4, 6.5, 361, 52, 46, **HIT), hb(1, 14, 18, -5.0, 9.0, 5.4, 6.5, 361, 52, 46, **HIT)], intangible=[1, 21])
M['getupAttackDown'] = mv('ground', 42, [hb(0, 15, 17, 9.8, 4.6, 4.8, 6.5, 361, 52, 46, **HIT), hb(1, 20, 22, -9.8, 4.6, 4.8, 6.5, 361, 52, 46, **HIT)], intangible=[1, 22])
M['getupAttackTrip'] = mv('ground', 36, [hb(0, 11, 13, 9.6, 3.6, 4.6, 5, 361, 50, 42, **HIT), hb(1, 16, 18, -9.6, 3.6, 4.6, 5, 361, 50, 42, **HIT)], intangible=[1, 18])
M['ledgeAttack'] = mv('ground', 50, [hb(0, 22, 25, 12.8, 4.0, 5.0, 8.5, 45, 88, 22, **HIT), hb(1, 22, 25, 6.8, 4.0, 4.8, 8.5, 45, 88, 22, **HIT)], intangible=[1, 24])

# --- neutral special: the aimed launch (CharacterDef.kroakus.blade) -------------------------------------------------------------------
M['nspecial'] = mv('special', 40, [], [*STILL, ev(1, 'sfx', id='kroakus/draw')], airDrift=0, landingLag=8, oncePerAir=True, animAt=12)
M['bladeDash'] = mv('special', 40, [hb(0, 1, 40, 6.4, 9.0, 5.8, 3, 361, 0, 0, fkb=8, hitlag=0.6), hb(1, 1, 40, 0.0, 9.0, 5.4, 3, 361, 0, 0, fkb=8, hitlag=0.6)], [ev(1, 'gravity', v=0), ev(1, 'fx', id='kroLaunch', x=0, y=8)], airDrift=0, onHit='bladeFlurry', landKeep=True, landingLag=14, animAt=3)
M['bladeFlurry'] = mv('special', 46, [hb(i, 3 + 4 * i, 4 + 4 * i, 8.0, 10.0, 8.6, 1.7, 361, 0, 0, fkb=4, hitlag=0.4, group=i) for i in range(5)] + [hb(5, 25, 27, 9.0, 10.0, 9.2, 6, 361, 48, 88, hitlag=1.3, group=5)],
                      [ev(1, 'gravity', v=0), ev(1, 'vel', x=0, y=0), ev(28, 'gravity', v=1)], airDrift=0, landKeep=True, landingLag=10, animAt=3)
M['bladeEnd'] = mv('special', 18, [], [ev(1, 'gravity', v=0.6), ev(1, 'velMul', x=0.3, y=0.2), ev(8, 'gravity', v=1)], airDrift=0.6, landingLag=10, landKeep=True, animAt=4)

# --- side special: the crescent out and back; again while it's out calls it home early (Blade Recall) ------------------------------------
M['sspecial'] = mv('special', 42, [], [ev(1, 'fallCap', v=0.7), ev(14, 'proj', id='crescent', x=9, y=10.5), ev(14, 'sfx', id='kroakus/crescent_throw')], airDrift=0.6, landingLag=8, hatThrow=True)
M['recall'] = mv('special', 22, [], [ev(1, 'fallCap', v=0.8)], airDrift=0.9, landingLag=5, animAt=6)

# --- up special: the aimed chain (CharacterDef.kroakus.chain) --------------------------------------------------------------------------
M['uspecial'] = mv('special', 40, [], [ev(1, 'velMul', x=0.4, y=0.1), ev(1, 'gravity', v=0.10), ev(1, 'fallCap', v=0.25), ev(1, 'sfx', id='kroakus/chain_ready')], airDrift=0.2, landingLag=12, animAt=8, oncePerAir=True)
M['chainThrow'] = mv('special', 40, [], [ev(1, 'gravity', v=0.2), ev(3, 'sfx', id='kroakus/chain_throw')], airDrift=0.2, landingLag=12, helpless=True, animAt=3)
M['chainKick'] = mv('special', 46, [hb(0, 2, 30, 6.4, 8.0, 5.6, 9, 42, 52, 76, hitlag=1.3, **HIT)], [ev(1, 'gravity', v=0)], airDrift=0, landKeep=True, landingLag=12, animAt=12, pull=dict(speed=4.6, stop=6))
M['chainZip'] = mv('special', 60, [], [ev(1, 'gravity', v=0)], airDrift=0, landingLag=10, animAt=6)
M['chainReel'] = mv('special', 40, [hb(0, 20, 22, 2.0, 1.0, 7.4, 9, 272, 30, 72, hitlag=1.4, **HIT)], [ev(1, 'gravity', v=0), ev(1, 'vel', x=0, y=0), ev(24, 'gravity', v=1), ev(23, 'vel', x=0, y=1.6)], airDrift=0.2, landKeep=True, landingLag=12, animAt=20)

# --- down special: smoke and a backflip; hit in it, he's gone, and the dagger comes from behind them ----------------------------------------
M['dspecial'] = mv('special', 40, [], [smoke(4, 0, 3.5, 0.9), ev(4, 'vel', x=-1.55, y=1.75)], counter={'from': 3, 'to': 22, 'move': 'smokeCounter', 'mult': 1.25, 'min': 9, 'protect': True}, airDrift=0.3, landingLag=8, oncePerAir=True, animAt=14)
M['smokeCounter'] = mv('special', 40, [hb(0, 9, 12, 7.0, 9.6, 8.6, 9, 48, 56, 70, hitlag=1.5)], [*STILL, smoke(1, 0, 8, 1.2), ev(6, 'stepBehind', x=8), smoke(7, 0, 8, 0.8), ev(18, 'gravity', v=1)], useCounterDamage=True, intangible=[1, 14], hidden=[1, 6], airDrift=0.3, landKeep=True, landingLag=8, animAt=9)
M['wallCling'] = mv('special', 40, [], landingLag=4, airDrift=0, ledgeGrabFrom=999, animAt=8)

# --- Powers -------------------------------------------------------------------------------------------------------------------------------
M['super1'] = mv('special', 54, [], [*STILL, ev(16, 'proj', id='serpent', x=8, y=10.5), ev(16, 'sfx', id='kroakus/chain_throw'), ev(34, 'gravity', v=1)], airDrift=0, landingLag=14, intangible=[1, 16], landKeep=True)
M['serpentCombo'] = mv('special', 82, [hb(i, 16 + 5 * i, 17 + 5 * i, 4.0, 10.0, 11.0, 2.2, 80, 0, 0, fkb=4, hitlag=0.3, group=i) for i in range(8)] + [hb(8, 60, 62, 8.0, 10.0, 11.0, 7, 48, 62, 92, hitlag=1.6, group=8)],
                       [*STILL, ev(64, 'gravity', v=1)], airDrift=0, intangible=[1, 62], landKeep=True, landingLag=12, animAt=60)
M['super2'] = mv('special', 104, [hb(2 * i + s, 18 + 9 * i, 21 + 9 * i, 15.0 * (1 - 2 * s), 10.0, 11.5, 2.6, 80, 0, 0, fkb=7, hitlag=0.4, group=i, pull=0) for i in range(6) for s in (0, 1)]
                 + [hb(12, 78, 81, 17.0, 9.0, 11.0, 14, 42, 60, 96, hitlag=1.8, group=6), hb(13, 78, 81, 6.0, 10.0, 9.0, 14, 42, 60, 96, hitlag=1.8, group=6)], [*STILL, ev(84, 'gravity', v=1)], airDrift=0, landKeep=True, landingLag=14, intangible=[1, 18], animAt=78)
for h in M['super2']['hitboxes']:
    h.pop('pull', None)
# Thousand Cuts: the crescent out, the chain after it; caught, he's gone in smoke and the cuts come from everywhere, then the crescent comes home
M['breaker'] = mv('special', 70, [], [*STILL, ev(12, 'proj', id='cutsCrescent', x=9, y=11), ev(12, 'sfx', id='kroakus/crescent_throw'), ev(24, 'proj', id='cutsChain', x=8, y=10.5), ev(24, 'sfx', id='kroakus/chain_throw'), ev(48, 'gravity', v=1)], airDrift=0, intangible=[1, 40], landKeep=True, landingLag=16, animAt=24)
M['thousandCuts'] = mv('special', 320, [], [*STILL, smoke(6, 0, 8, 1.4)], airDrift=0, intangible=[1, 300], hidden=[8, 90], landingLag=16, animAt=226, viewFace={'from': 92, 'to': 172})   # (its last blow is the shot jadeBurst)

# --- emotes -----------------------------------------------------------------------------------------------------------------------------
M['tauntUp'] = mv('ground', 128)
M['tauntDown'] = mv('ground', 110)
M['tauntSide'] = mv('ground', 124, [], [ev(n, 'sfx', id='kroakus/draw') for n in (18, 32, 46)])
M['tauntLeft'] = mv('ground', 126, [], [ev(56, 'sfx', id='kroakus/tongue'), ev(70, 'sfx', id='kroakus/gulp')])

for name, m in M.items():
    m['anim'] = name

P = {
    'crescent': dict(speed=3.3, life=400, gravity=0, r=5.2, visual='kroakusCrescent', color=0xD8E6EA, pierce=True, returnAt=27, returnSpeed=3.6, reflect=False, hitbox=pb(5.2, dmg=7, angle=48, bkb=40, kbg=52, hitlag=0.7)),
    'kunai': dict(speed=6.4, life=10, gravity=0, r=3.0, visual='none', color=0xC9D2D8, rope=True, pullMove='chainKick', reflect=False, hitbox=pb(3.0, dmg=4, angle=80, fkb=10, hitlag=0.8)),
    'kunaiDown': dict(speed=0.01, vy=-6.0, life=10, gravity=0, r=3.4, visual='none', color=0xC9D2D8, rope=True, pullMove='dairSlam', reflect=False, hitbox=pb(3.4, dmg=4, angle=90, fkb=4, hitlag=0.8)),
    'serpent': dict(speed=9.0, life=15, gravity=0, r=5.0, visual='none', color=0x7CF08A, rope=True, pullMove='serpentCombo', reflect=False, hitbox=pb(5.0, dmg=5, angle=80, fkb=8, hitlag=1.2)),
    'cutsCrescent': dict(speed=6.4, life=26, gravity=0, r=7.0, visual='kroakusCrescent', color=0xBFFFC8, pierce=True, reflect=False, hitbox=pb(7.0, dmg=4, angle=80, fkb=14, hitlag=0.6)),
    'jadeBurst': dict(speed=0, life=3, gravity=0, r=16.0, visual='none', color=0x7CF08A, pierce=True, reflect=False, hitbox=pb(16.0, dmg=18, angle=40, bkb=72, kbg=92, hitlag=2.2, type='explosion')),
    'cutsChain': dict(speed=10.0, life=16, gravity=0, r=7.0, visual='none', color=0x7CF08A, rope=True, pullMove='thousandCuts', reflect=False, hitbox=pb(7.0, dmg=4, angle=80, fkb=8, hitlag=1.4)),
}
arc = lambda a, b, d0, d1, r, plane='up', tip='kunai', grow=4: {'from': a, 'to': b, 'a0': d0, 'a1': d1, 'r': r, 'plane': plane, 'tip': tip, 'grow': grow}

KROAKUS = dict(
    id='kroakus', name='Master Kroakus', description='Frog ninja master: smoke, knives, a chained kunai that pulls him to the big ones and the small ones to him, and a crescent blade that always comes home.',
    # light and very quick off the mark; the best jumps and air movement here
    weight=86, walkSpeed=0.70, walkAccel=0.12, initialDash=2.02, dashFrames=9, runSpeed=1.86, runAccel=0.15, traction=0.125, airSpeed=1.26, airAccelBase=0.014, airAccelAdd=0.062,
    airFriction=0.012, gravity=0.092, maxFall=1.62, fastFall=2.60, fullHop=2.42, shortHop=1.52, doubleJump=2.34, doubleJumps=1, jumpHSpeed=1.06, jumpMomentum=0.8, height=H,
    ecb=dict(w=5.0, h=17.2),
    hurtboxes=[dict(x1=0, y1=3.0, x2=0, y2=6.0, r=3.8), dict(x1=0.2, y1=7.6, x2=0.4, y2=10.4, r=4.4), dict(x1=0.8, y1=14.0, x2=1.2, y2=15.0, r=4.2)],
    ledgeHang=dict(x=4.2, y=16.6), shieldY=9, shieldR=11.0,
    model=dict(profile='kroakus', color=0x4E8A3A, accent=0xE8B53A, scale=1),
    crawlSpeed=0.42, crawlLow=0.52, ropeBone='handslot.r', hatBone='crescent',
    kroakus=dict(
        # neutral special: stance from `ready`, held up to `hold`; reach from near to far; the flight's speed
        blade=dict(ready=10, tap=14, hold=300, near=34, far=118, speed=5.2, dash='bladeDash', end='bladeEnd', flurry='bladeFlurry', gap=9),
        # up special: aim up to `hold`; bigger: at least `size` of his height; ledge: how near a ledge the kunai has to pass
        chain=dict(ready=7, hold=90, throw='chainThrow', kick='chainKick', reel='chainReel', zip='chainZip', size=0.9, ledge=12, zipSpeed=4.6),
        drop=dict(at=9, proj='kunaiDown', float='dairFloat', slam='dairSlam'),
        smoke=dict(frames=60, speed=2.3, reach=72, out=16),
        wall=dict(move='wallCling', frames=75, slide=0.10, jumpX=1.75, jumpY=2.35),
        serpent='serpentCombo', cuts=dict(move='thousandCuts', first=14, last=88, every=6, dmg=1.4, fall=dict(above=90, signs=[104, 116, 128, 140, 152, 164], summon=176, drop=222, strike=230, burst=262, up=36, back=17, dmg=2.6, proj='jadeBurst')),
        recall='recall', crescentMoves=['ftilt', 'usmash', 'dthrow', 'super2', 'breaker'],
        arcs=dict(utilt=arc(4, 11, -40, 215, 12.5), dsmash=arc(7, 17, -70, 380, 15.5, 'flat'), super2=arc(10, 82, -60, 2250, 23, 'flat', 'crescent', 10))),
    breaker=dict(name='THOUSAND CUTS', move='breaker', reach=170),
    supers=dict(super1='super1', super2='super2', names=['SERPENT CHAIN', 'JADE EXECUTION', 'THOUSAND CUTS']),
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
    json.dump(KROAKUS, open(OUT, 'w'), indent=2)
    print(len(M), 'moves,', len(P), 'projectiles ->', os.path.normpath(OUT))
