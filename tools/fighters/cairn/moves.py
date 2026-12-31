"""Cairn's movelist: writes data/characters/cairn.json, and gives the clips (acts.py) the frames they must land on.
Distances are in game units (he's 22 to the tip of his tallest crystal: 20.2 to the metre), times in frames at 60 a second.
What each move is: docs/cairn-moveset.md. The rules of his own (the crystal bar, Geode, the shard, plating, the turret): Engine/Cairn.cs.
python3 moves.py writes the file and prints the table."""
import json
import os
import sys

sys.path.append(os.path.join(os.path.dirname(os.path.abspath(__file__)), '../../anim'))
from scale_fighter import grow

OUT = os.path.join(os.path.dirname(os.path.abspath(__file__)), '../../../BrawlCircuit/Assets/StreamingAssets/data/characters/cairn.json')
H, UNIT = 22.0, 20.2
SIZE = 1.2  # how much bigger than that he stands in the game: every length below is grown by it as the file is written (tools/anim/scale_fighter.py)
BAR = dict(full=100, start=50, perSecond=6, geode=3.0, pause=180, perDamage=1.0, least=4, most=20)          # the crystal bar (start: what a new stock has)


def hb(i, start, end, x, y, r, dmg=0, angle=0, bkb=0, kbg=0, fkb=0, hitlag=1.2, type='hit', group=0, **kw):
    return dict(id=i, start=start, end=end, x=x, y=y, r=r, dmg=dmg, angle=angle, bkb=bkb, kbg=kbg, fkb=fkb, hitlag=hitlag, sdi=1, shieldDmg=0, group=group, rehit=0, type=type, **kw)


def ev(f, t, **kw):
    return dict(f=f, t=t, **kw)


def sfx(f, id):
    return ev(f, 'sfx', id='cairn/' + id)


def pb(r, **kw):
    return hb(0, 0, 0, 0, 0, r, **kw)


def mv(kind, total, hits=(), events=(), **kw):
    """crystal=dict(cost, add): what it spends when it lands and the damage that adds; with a 'crystal' event it spends it then, hit or miss.
    A hitbox's crystal=share is only out if at least that share of the cost was there to spend."""
    m = dict(kind=kind, total=total, **kw)
    if events:
        m['events'] = list(events)
    m['hitboxes'] = list(hits)
    return m


def throw(total, frame, dmg, angle, bkb, kbg, hold, events=(), **kw):
    x, y = hold[-1][1:3]
    return mv('throw', total, [], events, hold=[dict(f=h[0], x=h[1], y=h[2], vh=h[3] if len(h) > 3 else -0.5) for h in hold],
              throw=dict(frame=frame, dmg=dmg, angle=angle, bkb=bkb, kbg=kbg, releaseX=x, releaseY=y), **kw)


STILL = [ev(1, 'vel', x=0, y=0), ev(1, 'gravity', v=0)]
M = {}

# --- jab: right hook, right brace back the other way, the same with the left, then the head ----------------------------------------------
M['jab1'] = mv('ground', 27, [hb(0, 7, 9, 12.6, 13.0, 4.4, 3, 361, 14, 16), hb(1, 7, 9, 6.0, 12.6, 4.2, 3, 361, 14, 16)], [sfx(4, 'swing')], next='jab2', window=[10, 26])
M['jab2'] = mv('ground', 28, [hb(0, 7, 9, 13.0, 13.4, 4.6, 3, 361, 14, 16), hb(1, 7, 9, 6.0, 13.0, 4.2, 3, 361, 14, 16)], [sfx(4, 'swing')], next='jab3', window=[10, 27])
M['jab3'] = mv('ground', 29, [hb(0, 8, 10, 13.0, 13.0, 4.4, 3, 361, 14, 16), hb(1, 8, 10, 6.0, 12.6, 4.2, 3, 361, 14, 16)], [sfx(5, 'swing')], next='jab4', window=[11, 28])
M['jab4'] = mv('ground', 30, [hb(0, 8, 10, 13.6, 13.4, 4.6, 3, 361, 14, 16), hb(1, 8, 10, 6.0, 13.0, 4.2, 3, 361, 14, 16)], [sfx(5, 'swing')], next='jab5', window=[11, 29])
M['jab5'] = mv('ground', 48, [hb(0, 12, 14, 14.0, 11.4, 5.0, 7, 42, 54, 82, hitlag=1.5), hb(1, 12, 14, 7.0, 11.4, 4.8, 7, 42, 54, 82, hitlag=1.5)], [sfx(8, 'grunt')], crystal=dict(cost=4, add=3))

# --- dash attack and tilts ------------------------------------------------------------------------------------------------------------------
M['dashAttack'] = mv('ground', 64, [hb(0, 14, 18, 7.6, 11.4, 7.6, 14, 46, 62, 78, hitlag=1.5), hb(1, 19, 26, 6.6, 9.0, 6.6, 9, 60, 52, 60)], [sfx(6, 'grunt'), sfx(13, 'shellBash'), sfx(30, 'roll'), sfx(54, 'step')], slide=True, traction=0.13)
M['ftilt'] = mv('ground', 46, [hb(0, 13, 15, 16.0, 12.0, 4.8, 13, 361, 36, 92, hitlag=1.4), hb(1, 13, 15, 8.0, 12.0, 4.6, 12, 361, 34, 88, hitlag=1.3)], [sfx(10, 'swing')])
M['utilt'] = mv('ground', 42, [hb(0, 11, 14, 5.4, 24.6, 5.2, 11, 88, 44, 84), hb(1, 11, 13, 5.4, 14.2, 5.0, 10, 88, 44, 80)], [sfx(8, 'swing')])
M['dtilt'] = mv('ground', 40, [hb(0, 11, 14, 14.4, 2.8, 4.6, 9, 78, 40, 34, trip=True), hb(1, 11, 14, 7.6, 2.8, 4.6, 9, 78, 40, 34, trip=True)], [sfx(8, 'sweep')], crouch=True)

# --- smashes --------------------------------------------------------------------------------------------------------------------------------
M['fsmash'] = mv('ground', 74, [hb(0, 26, 28, 18.6, 11.0, 5.8, 17, 361, 32, 100, hitlag=1.9), hb(1, 26, 28, 10.4, 11.0, 5.4, 16, 361, 32, 98, hitlag=1.7)], [sfx(3, 'pick'), sfx(22, 'heavy')], charge={'frame': 16, 'max': 60}, crystal=dict(cost=25, add=10, charge=True))
M['usmash'] = mv('ground', 68, [hb(0, 22, 25, 0.0, 26.4, 7.4, 18, 90, 34, 96, hitlag=1.7), hb(1, 22, 24, 0.0, 15.4, 6.8, 16, 90, 34, 90, hitlag=1.5)], [sfx(3, 'grunt'), sfx(19, 'heavy')], charge={'frame': 13, 'max': 60})
M['dsmash'] = mv('ground', 84, [hb(0, 30, 33, 0.0, 5.0, 11.0, 18, 52, 40, 94, hitlag=1.9), hb(1, 30, 33, 0.0, 5.0, 14.0, 18, 52, 40, 94, hitlag=1.9, crystal=0.5), hb(2, 30, 33, 0.0, 5.0, 17.0, 18, 52, 40, 94, hitlag=1.9, crystal=1.0)], [sfx(3, 'grunt'), ev(13, 'fx', id='crnDust', x=0, y=0.4, v=0.7), ev(30, 'crystal'), ev(30, 'fx', id='crnSlam', x=0, y=0.4, v=1.0), sfx(30, 'slam')], charge={'frame': 11, 'max': 60}, crystal=dict(cost=15, add=7))

# --- in the air -----------------------------------------------------------------------------------------------------------------------------
M['nair'] = mv('air', 54, [hb(0, 9, 14, 0.0, 10.0, 11.0, 11, 361, 38, 84), hb(1, 15, 30, 0.0, 10.0, 10.0, 7, 361, 32, 66)], [sfx(6, 'spin')], landingLag=15, autoCancel=[1, 42])
M['fair'] = mv('air', 58, [hb(0, 18, 21, 13.8, 13.0, 5.6, 15, 361, 34, 96, hitlag=1.5), hb(1, 18, 21, 7.0, 13.0, 5.2, 14, 361, 34, 92, hitlag=1.4)], [sfx(14, 'heavy')], landingLag=20, autoCancel=[1, 47], crystal=dict(cost=6, add=4))
M['bair'] = mv('air', 52, [hb(0, 14, 18, -8.6, 10.6, 7.4, 15, 140, 36, 96, hitlag=1.5), hb(1, 19, 25, -7.6, 10.0, 6.4, 9, 140, 30, 70)], [sfx(11, 'shellBash')], landingLag=17, autoCancel=[1, 42])
M['uair'] = mv('air', 48, [hb(0, 12, 15, 6.0, 24.0, 6.0, 12, 82, 36, 88, hitlag=1.3), hb(1, 12, 15, -6.0, 24.0, 6.0, 12, 98, 36, 88, hitlag=1.3)], [sfx(9, 'swing'), sfx(11, 'swing')], landingLag=15, autoCancel=[1, 38], crystal=dict(cost=6, add=4))
M['dair'] = mv('air', 72, [hb(0, 18, 21, 0.0, -1.0, 7.0, 16, 270, 24, 92, hitlag=1.7), hb(1, 22, 44, 0.0, 0.0, 6.0, 11, 290, 24, 74, hitlag=1.3)],
               [ev(1, 'velMul', x=0.5, y=0.2), ev(1, 'gravity', v=0.35), sfx(4, 'grunt'), ev(17, 'gravity', v=1), ev(17, 'vel', x=0, y=-3.3), sfx(17, 'heavy')], landMove='dairLand', landingLag=26, airDrift=0.4)
M['dairLand'] = mv('special', 34, [hb(0, 1, 3, 7.0, 2.6, 5.4, 5, 66, 50, 40), hb(1, 1, 3, -7.0, 2.6, 5.4, 5, 114, 50, 40)], [ev(1, 'fx', id='crnDust', x=0, y=0.4, v=1.2), sfx(1, 'stomp')], animAt=1, landKeep=True)

# --- grabs ----------------------------------------------------------------------------------------------------------------------------------
G_ = dict(type='grab')
M['grab'] = mv('grab', 44, [hb(0, 10, 12, 13.2, 11.0, 4.6, **G_), hb(1, 10, 12, 6.4, 11.0, 4.4, **G_)], [sfx(8, 'reach')])
M['dashGrab'] = mv('grab', 54, [hb(0, 13, 16, 14.4, 10.6, 4.8, **G_), hb(1, 13, 16, 7.0, 10.6, 4.6, **G_)], [sfx(11, 'reach')], slide=True)
M['pivotGrab'] = mv('grab', 48, [hb(0, 12, 14, 15.0, 10.6, 5.0, **G_), hb(1, 12, 14, 7.4, 10.6, 4.8, **G_)], [sfx(10, 'reach')])
KNEES = (12.4, 7.2)                                                                    # where he holds them (their middle): down on their knees in front of him
M['pummel'] = mv('pummel', 22, [], [sfx(6, 'swing')], pummel={'frame': 9, 'dmg': 2.2}, hold=[dict(f=1, x=KNEES[0], y=KNEES[1], vh=-0.5)])
# up off their knees by the scruff, and a fist under the chin
M['fthrow'] = throw(58, 24, 12, 46, 66, 72, [(1, *KNEES), (12, 11.6, 5.0), (18, 12.0, 8.0), (21, 13.0, 10.0), (24, 15.0, 17.0)], [sfx(5, 'grunt'), sfx(20, 'heavy')])
# overhead, and down onto the crystals on his back
M['bthrow'] = throw(74, 36, 14, 142, 64, 78, [(1, *KNEES), (10, 10.0, 9.0), (20, 3.0, 23.0), (26, 0.4, 25.0), (33, -7.0, 19.0), (36, -8.4, 18.0)], [sfx(6, 'grunt'), ev(35, 'fx', id='crnChips', x=-6, y=17, v=0.8), sfx(35, 'shellBash')])
M['uthrow'] = throw(60, 24, 10, 90, 72, 66, [(1, *KNEES), (13, 9.4, 6.4), (21, 7.0, 23.0), (24, 6.6, 27.0)], [sfx(6, 'grunt'), sfx(19, 'heavy')])
M['dthrow'] = throw(88, 46, 13, 72, 56, 62, [(1, *KNEES), (10, 8.6, 8.0), (20, 2.0, 21.0), (36, -5.0, 22.6), (43, 12.6, 6.0), (46, 13.0, 1.0)],
                    [sfx(9, 'grunt'), ev(11, 'vel', x=0.0, y=1.5), ev(11, 'gravity', v=0.72), sfx(38, 'heavy'), ev(46, 'fx', id='crnDust', x=13, y=0.4, v=1.2), ev(39, 'gravity', v=1), ev(39, 'vel', x=0.2, y=-3.0)], landKeep=True)

# --- off the floor and off the ledge --------------------------------------------------------------------------------------------------------
M['getupAttack'] = mv('ground', 50, [hb(0, 18, 21, 10.0, 4.4, 6.0, 8, 361, 54, 48), hb(1, 18, 21, -10.0, 4.4, 6.0, 8, 361, 54, 48)], [sfx(12, 'spin')], intangible=[1, 23])
M['getupAttackDown'] = mv('ground', 50, [hb(0, 17, 19, 10.6, 4.4, 5.8, 8, 361, 54, 48), hb(1, 22, 24, -10.6, 4.4, 5.8, 8, 361, 54, 48)], [sfx(12, 'spin')], intangible=[1, 24])
M['getupAttackTrip'] = mv('ground', 46, [hb(0, 15, 17, 10.6, 4.2, 5.6, 6, 361, 52, 44), hb(1, 15, 17, -9.6, 4.2, 5.6, 6, 361, 52, 44)], [sfx(10, 'spin')], intangible=[1, 20])
M['ledgeAttack'] = mv('ground', 60, [hb(0, 27, 30, 14.4, 5.0, 5.8, 10, 45, 88, 24), hb(1, 27, 30, 7.0, 5.0, 5.4, 10, 45, 88, 24)], [sfx(22, 'heavy')], intangible=[1, 29])

# --- neutral special, Geode: into his shell while it's held -------------------------------------------------------------------------------
M['nspecial'] = mv('special', 24, [], [ev(1, 'fallCap', v=1.2), sfx(8, 'shellIn')], airDrift=0.2, landingLag=10, animAt=14, landKeep=True)
M['geode'] = mv('special', 120, [], [ev(1, 'fallCap', v=1.2)], airDrift=0.2, landingLag=10, animAt=1, landKeep=True, armor={'from': 1, 'to': 120, 'max': 6},
               hurt={'from': 1, 'boxes': [dict(x1=0.0, y1=7.0, x2=1.2, y2=9.6, r=7.4)]})
M['geodeOut'] = mv('special', 22, [], [ev(8, 'fx', id='crnChips', x=-2, y=13, v=0.6), sfx(7, 'shellOut')], airDrift=0.3, landingLag=10, animAt=8, landKeep=True)

# --- side special, Shard Shot: rips it off his back; held, a bigger one comes away -------------------------------------------------------------
M['sspecial'] = mv('special', 56, [], [ev(1, 'fallCap', v=0.9), sfx(4, 'grunt'), ev(18, 'fx', id='crnChips', x=-3, y=16, v=0.7), sfx(18, 'snap'), sfx(22, 'heavy'), ev(24, 'crystal'), ev(24, 'proj', id='shard', x=11.0, y=15.0)], charge={'frame': 14, 'max': 40}, airDrift=0.2, landingLag=12, animAt=24, landKeep=True, 
                   crystal=dict(cost=8, most=33))

# --- up special, Booster: his back turned to the floor, and the crystals go off under him -----------------------------------------------------
M['uspecial'] = mv('special', 66, [hb(0, 16, 19, 0.0, 3.0, 8.0, 8, 78, 56, 60, hitlag=1.3), hb(1, 20, 36, 0.0, 12.0, 7.0, 5, 84, 48, 50)],
                   [ev(1, 'velMul', x=0.3, y=0.1), ev(1, 'gravity', v=0.15), sfx(3, 'grunt'), ev(16, 'crystal'), ev(16, 'boost', x=0.5, y=3.6), sfx(16, 'boost'), ev(16, 'gravity', v=0.75), ev(44, 'gravity', v=1)], airDrift=0.6, helpless=True, landingLag=22, animAt=16, crystal=dict(cost=30, least=0.45))

# --- down special, Bedrock Slam -----------------------------------------------------------------------------------------------------------------
# (one blow each: whoever the fists hit is in the ground, and the quake passes over them)
QUAKE = dict(angle=86, bkb=60, kbg=58, unblockable=True)
FISTS = dict(hitlag=2.0, unblockable=True, bury=80)
M['dspecial'] = mv('special', 72, [hb(0, 28, 30, 11.6, 3.0, 5.6, 18, 270, 0, 0, **FISTS), hb(1, 29, 33, 21.0, 2.0, 5.0, 12, **QUAKE), hb(2, 33, 37, 29.0, 2.0, 5.0, 12, crystal=0.5, **QUAKE), hb(3, 37, 41, 37.0, 2.0, 5.0, 12, crystal=1.0, **QUAKE)],
                   [sfx(4, 'grunt'), sfx(22, 'heavy'), ev(28, 'crystal'), ev(28, 'fx', id='crnQuake', x=16, y=0.4, v=1.0), sfx(28, 'slam')], airMove='dspecialAir', landKeep=True, animAt=28, crystal=dict(cost=15))
M['dspecialAir'] = mv('special', 60, [hb(0, 18, 50, 3.0, 1.0, 6.2, 18, 270, 24, 80, hitlag=1.9, unblockable=True)], [ev(1, 'velMul', x=0.4, y=0.1), ev(1, 'gravity', v=0.25), sfx(4, 'grunt'), ev(18, 'gravity', v=0), ev(18, 'fallCap', v=4), ev(18, 'vel', x=0, y=-3.8), sfx(17, 'heavy')],
                      landMove='dspecialLand', airDrift=0.2, animAt=18)
M['dspecialLand'] = mv('special', 44, [hb(0, 1, 3, 4.0, 3.0, 6.4, 18, 270, 0, 0, **FISTS), hb(1, 2, 6, 14.0, 2.0, 5.4, 12, **QUAKE), hb(2, 6, 10, 23.0, 2.0, 5.0, 12, crystal=0.5, **QUAKE)],
                       [ev(1, 'crystal'), ev(1, 'fx', id='crnQuake', x=11, y=0.4, v=0.8), sfx(1, 'slam')], animAt=1, landKeep=True, crystal=dict(cost=15))

# --- Powers -----------------------------------------------------------------------------------------------------------------------------------------
# Full Plating: two of the three bars (there is no one-bar move)
M['super2'] = mv('special', 74, [], [*STILL, sfx(4, 'grunt'), ev(30, 'plating'), sfx(30, 'plating'), ev(56, 'gravity', v=1)], airDrift=0, landingLag=14, intangible=[1, 30], landKeep=True, animAt=30)
# Circuit Breaker: roars; turns to the camera and drops to his knees; onto all fours, shell up; the crystals come; then he's a gun turret till he's spent
M['breaker'] = mv('special', 196, [], [*STILL, sfx(22, 'roar'), ev(90, 'fx', id='crnDust', x=0, y=0.4, v=1.0), sfx(90, 'stomp'), ev(113, 'fx', id='crnDust', x=0, y=0.4, v=1.2), sfx(113, 'stomp'), sfx(130, 'grow'), ev(130, 'fx', id='crnGrow', x=0, y=11, v=0.6), sfx(145, 'grow'), ev(145, 'fx', id='crnGrow', x=0, y=12, v=0.8), sfx(161, 'grow'), ev(161, 'fx', id='crnGrow', x=0, y=14, v=1.2)],
                  airDrift=0, intangible=[1, 196], landKeep=True, animAt=22)
M['breakerAim'] = mv('special', 60, [], animAt=30, landKeep=True, airDrift=0, armor={'from': 1, 'to': 60}, hurt={'from': 1, 'boxes': [dict(x1=-2.4, y1=6.4, x2=2.4, y2=6.8, r=6.8)]})      # (held at the aim: 0 his back to the left, 1 to the right)
M['breakerEnd'] = mv('special', 72, [], [sfx(5, 'shatter')], animAt=30, landKeep=True)

# --- taunts ---------------------------------------------------------------------------------------------------------------------------------------------
M['tauntUp'] = mv('ground', 128, [], [sfx(40, 'knuckles'), sfx(74, 'knuckles')], animAt=40)                                                     # cracks his knuckles
M['tauntDown'] = mv('ground', 190, [], [sfx(24, 'stomp'), sfx(70, 'grumble')], animAt=30)                                                   # sits down and glares
M['tauntSide'] = mv('ground', 150, [], [sfx(30, 'pick'), ev(74, 'fx', id='crnFlick', x=9, y=14, v=0.5), sfx(74, 'flick')], animAt=74)                                                   # flicks a shard away

for _n, _m in M.items():
    _m['anim'] = _n

P = {
    # Shard Shot, at its biggest (Engine/Cairn.cs cuts it to the crystal he paid): it bounces once at `chip` of its size and damage, unless it's smaller than chipLeast
    'shard': dict(speed=1.65, vy=0.50, life=150, gravity=0.110, r=5.6, speedPerSec=0, visual='cairn_shard', color=0x38E0D8, bounces=1, bounceK=0.78, chip=0.60, chipLeast=0.55, hitbox=pb(5.6, dmg=22, angle=44, bkb=44, kbg=74, hitlag=1.4)),
    # Circuit Breaker's
    'barrage': dict(speed=3.4, vy=0, life=70, gravity=0.0, r=4.6, visual='cairn_barrage', color=0x38E0D8, reflect=False, pierce=True, hitbox=pb(4.6, dmg=6, angle=58, bkb=40, kbg=80, hitlag=0.8)),
}

CAIRN = dict(
    id='cairn', name='Tuga', description='Specimen 09: a tortoise they tried to turn to diamond. It grows out of him, it hurts, and he is going to make that your problem.',
    # the slowest there is, on the ground and in the air
    weight=118, walkSpeed=0.44, walkAccel=0.06, initialDash=1.32, dashFrames=14, runSpeed=1.10, runAccel=0.07, traction=0.105, airSpeed=0.90, airAccelBase=0.010, airAccelAdd=0.040,
    airFriction=0.010, gravity=0.112, maxFall=1.92, fastFall=3.05, fullHop=2.33, shortHop=1.46, doubleJump=2.12, doubleJumps=1, jumpHSpeed=0.80, jumpMomentum=0.70, height=H,
    ecb=dict(w=7.2, h=19.0),
    hurtboxes=[dict(x1=-1.4, y1=3.6, x2=1.4, y2=5.0, r=4.4), dict(x1=-1.6, y1=11.6, x2=0.6, y2=12.6, r=6.8), dict(x1=7.2, y1=14.8, x2=8.0, y2=15.4, r=3.4)],
    ledgeHang=dict(x=7.3, y=19.0), shieldY=10.2, shieldR=13.4,
    model=dict(profile='cairn', color=0x7C8CA6, accent=0x38E0D8, scale=1),
    crawlSpeed=0.184, crawlLow=0.62,
    cairn=dict(
        bar=BAR,
        # into his shell on `ready`, and in it for as long as it's held
        geode={'in': 'nspecial', 'ready': 14, 'hold': 'geode', 'out': 'geodeOut'},
        # how big a piece of the shard `cost`..`most` of crystal is (1: all of it), and what it does
        shard=dict(least=0.35, weak=6),
        # Full Plating: for `frames`, a blow under `armor` as dealt doesn't move him, and nothing comes off him
        plating=dict(frames=360, armor=15),
        # Circuit Breaker: his back turns `turn` degrees a frame through `arc`; every `every` frames for `frames`, `count` crystals `spread` degrees apart, from `out` along it, `up` off the floor
        turret=dict(aim='breakerAim', end='breakerEnd', shot='barrage', frames=300, every=20, arc=180, turn=0.9, count=3, spread=9, out=11.0, up=8.0)),
    breaker=dict(name='CRITICAL MASS', pose={'move': 'tauntSide', 'from': 60, 'to': 84}, move='breaker', reach=400),
    supers=dict(super2='super2', names=['', 'FULL PLATING', 'CRITICAL MASS']),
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
    json.dump(grow(CAIRN, SIZE), open(OUT, 'w'), indent=2)
    for n, m in M.items():
        d = m.get('throw', {}).get('dmg') or m.get('pummel', {}).get('dmg') or max([h['dmg'] for h in m['hitboxes']], default=0)
        print(f"{n:16s} {m['total']:4d} frames  lands on {impact(m):3d}  {d or '':>4}  {m.get('crystal', '')}")
    print(len(M), 'moves,', len(P), 'projectiles ->', os.path.normpath(OUT))
