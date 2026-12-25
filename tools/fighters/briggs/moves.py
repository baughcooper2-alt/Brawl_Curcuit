"""Briggs's movelist: writes data/characters/briggs.json, and gives the clips (acts.py) the frames they must land on.
Distances are in game units (he's 20 to the top of his helmet: 19.8 to the metre), times in frames at 60 a second.
What each move is: docs/briggs-moveset.md. The rules of his own (boulder, cart, burrow, crate, sinkhole): Engine/Briggs.cs.  python3 moves.py"""
import json
import os

ROOT = os.path.join(os.path.dirname(os.path.abspath(__file__)), '../../..')
OUT = os.path.join(ROOT, 'BrawlCircuit/Assets/StreamingAssets/data/characters/briggs.json')
H = 20.0


def hb(i, start, end, x, y, r, dmg=0, angle=0, bkb=0, kbg=0, fkb=0, hitlag=1.1, type='slash', group=0, **kw):
    return dict(id=i, start=start, end=end, x=x, y=y, r=r, dmg=dmg, angle=angle, bkb=bkb, kbg=kbg, fkb=fkb, hitlag=hitlag, sdi=1, shieldDmg=0, group=group, rehit=0, type=type, **kw)


def pb(r, **kw):
    return hb(0, 0, 0, 0, 0, r, **{'type': 'hit', **kw})


def ev(f, t, **kw):
    return dict(f=f, t=t, **kw)


def fx(f, id, x=0.0, y=0.4, v=1.0):
    return ev(f, 'fx', id=id, x=x, y=y, v=v)


def sfx(f, id):
    return ev(f, 'sfx', id='briggs/' + id)


def mv(kind, total, hits=(), events=(), **kw):
    m = dict(kind=kind, total=total, **kw)
    if events:
        m['events'] = list(events)
    m['hitboxes'] = list(hits)
    return m


HIT, BOOM = dict(type='hit'), dict(type='explosion')
STILL = [ev(1, 'vel', x=0, y=0), ev(1, 'gravity', v=0)]
M = {}

# --- jabs: one claw across, the other back, then both driven in together ---------------------------------------------------------------
M['jab1'] = mv('ground', 22, [hb(0, 6, 7, 11.6, 10.4, 4.2, 3.4, 361, 16, 18), hb(1, 6, 7, 5.6, 10.4, 4.0, 3.4, 361, 16, 18)], next='jab2', window=[8, 21])
M['jab2'] = mv('ground', 24, [hb(0, 6, 7, 11.6, 10.0, 4.3, 3.4, 361, 16, 18), hb(1, 6, 7, 5.6, 10.0, 4.0, 3.4, 361, 16, 18)], next='jab3', nextHold='jab3', window=[8, 23])
M['jab3'] = mv('ground', 40, [hb(0, 10, 12, 12.4, 9.6, 5.0, 7.5, 40, 52, 78, hitlag=1.3), hb(1, 10, 12, 6.0, 9.6, 4.6, 7.5, 40, 52, 78, hitlag=1.3)])

# --- dash attack and tilts ----------------------------------------------------------------------------------------------------------
M['dashAttack'] = mv('ground', 48, [hb(0, 10, 14, 7.0, 10.0, 6.0, 13, 48, 60, 76, hitlag=1.3, **HIT), hb(1, 15, 22, 5.6, 9.4, 5.2, 8, 60, 50, 58, **HIT)], [sfx(8, 'heave')], slide=True, traction=0.20, armorFrom=8, armorTo=14)
M['ftilt'] = mv('ground', 38, [hb(0, 11, 13, 14.2, 8.6, 5.0, 12, 361, 34, 90, hitlag=1.2), hb(1, 11, 13, 7.0, 8.8, 4.8, 10.5, 361, 32, 84, hitlag=1.2)])
M['utilt'] = mv('ground', 38, [hb(0, 9, 10, 11.2, 7.0, 5.0, 9, 86, 46, 70), hb(1, 10, 12, 8.6, 17.0, 5.4, 10.5, 88, 48, 74), hb(2, 12, 14, 0.0, 24.6, 5.2, 9, 94, 46, 70)])
M['dtilt'] = mv('ground', 34, [hb(0, 9, 11, 13.0, 2.6, 4.2, 8, 80, 54, 36), hb(1, 9, 11, 7.0, 2.6, 4.2, 8, 80, 54, 36), hb(2, 11, 15, 18.4, 4.0, 4.0, 4, 74, 46, 24, group=0, **HIT)], [fx(10, 'briScrape', 12, 0.4, 0.8)], crouch=True)

# --- smashes ------------------------------------------------------------------------------------------------------------------------
M['fsmash'] = mv('ground', 64, [hb(0, 22, 24, 18.4, 9.6, 5.4, 20, 361, 34, 100, hitlag=1.6, **HIT), hb(1, 22, 24, 10.4, 9.6, 5.2, 18.5, 361, 34, 98, hitlag=1.4, **HIT), hb(2, 22, 24, 4.6, 9.4, 4.4, 15, 361, 32, 90, **HIT)], [fx(4, 'briRip', 8, 0.4, 1.0), sfx(4, 'rail_out')], charge={'frame': 12, 'max': 60})
# the bundle leaves his claws at 17 and goes off over his head at 30 (projectile tntToss: its fuse)
M['usmash'] = mv('ground', 62, [], [sfx(3, 'fuse'), ev(17, 'proj', id='tntToss', x=0.6, y=21.5)], charge={'frame': 11, 'max': 60}, animAt=17)
# he digs a pit that drags everyone's feet in (Engine/Briggs.cs: sink), then comes up out of it with both claws out
M['dsmash'] = mv('ground', 62, [hb(0, 28, 31, 11.6, 5.0, 6.0, 16, 38, 38, 92, hitlag=1.4), hb(1, 28, 31, -11.6, 5.0, 6.0, 16, 142, 38, 92, hitlag=1.4), hb(2, 28, 31, 0, 11.0, 7.4, 15, 80, 38, 90, hitlag=1.3)], [fx(13, 'briPit', 0, 0.4, 1.0), sfx(13, 'dig'), fx(28, 'briErupt', 0, 0.4, 1.0)], charge={'frame': 10, 'max': 60})

# --- aerials ------------------------------------------------------------------------------------------------------------------------
M['nair'] = mv('air', 48, [hb(0, 8, 11, 9.6, 9.4, 6.0, 11, 361, 36, 84), hb(1, 8, 11, -9.6, 9.4, 6.0, 11, 361, 36, 84), hb(2, 12, 26, 9.0, 9.4, 5.0, 7, 361, 30, 66), hb(3, 12, 26, -9.0, 9.4, 5.0, 7, 361, 30, 66)], landingLag=13, autoCancel=[1, 36])
M['fair'] = mv('air', 50, [hb(0, 16, 18, 11.8, 12.6, 5.4, 15, 40, 32, 94, hitlag=1.4), hb(1, 16, 18, 6.0, 12.0, 5.0, 14, 40, 32, 90, hitlag=1.3), hb(2, 19, 20, 9.6, 3.4, 4.6, 13, 280, 24, 78, hitlag=1.4)], landingLag=18, autoCancel=[1, 41])
M['bair'] = mv('air', 46, [hb(0, 13, 16, -9.6, 10.6, 6.2, 15, 140, 36, 96, hitlag=1.4, **HIT), hb(1, 17, 21, -8.6, 10.0, 5.2, 9, 140, 28, 70, **HIT)], landingLag=15, autoCancel=[1, 37])
M['uair'] = mv('air', 42, [hb(0, 9, 12, 4.4, 21.6, 5.6, 12, 84, 36, 88, hitlag=1.2), hb(1, 9, 12, -4.4, 21.6, 5.6, 12, 96, 36, 88, hitlag=1.2)], landingLag=12, autoCancel=[1, 33])
M['dair'] = mv('air', 66, [hb(i, 15 + 5 * i, 16 + 5 * i, 0, 1.0, 5.8, 1.7, 270, 0, 0, fkb=26, hitlag=0.5, group=i) for i in range(5)] + [hb(5, 41, 44, 0, 0.0, 6.2, 7, 270, 26, 88, hitlag=1.5, group=5)],
               [ev(1, 'velMul', x=0.5, y=0.3), ev(1, 'gravity', v=0.4), ev(14, 'vel', x=0, y=-2.5), ev(14, 'gravity', v=0), ev(46, 'gravity', v=1), sfx(12, 'drill')], landMove='drillLand', landingLag=22, airDrift=0.6)
M['drillLand'] = mv('special', 30, [hb(0, 1, 3, 7.6, 2.4, 5.0, 5, 66, 54, 40, **HIT), hb(1, 1, 3, -7.6, 2.4, 5.0, 5, 114, 54, 40, **HIT)], [fx(1, 'briStomp', 0, 0.4, 1.0)], animAt=1, landKeep=True)

# --- grabs --------------------------------------------------------------------------------------------------------------------------
G = dict(type='grab')
M['grab'] = mv('grab', 38, [hb(0, 8, 10, 11.4, 10.0, 4.4, **G), hb(1, 8, 10, 5.6, 10.0, 4.2, **G)])
M['dashGrab'] = mv('grab', 46, [hb(0, 11, 14, 12.6, 10.0, 4.6, **G), hb(1, 11, 14, 6.0, 10.0, 4.4, **G)], slide=True)
M['pivotGrab'] = mv('grab', 42, [hb(0, 10, 12, 13.4, 10.0, 4.8, **G), hb(1, 10, 12, 6.6, 10.0, 4.6, **G)])
M['pummel'] = mv('pummel', 13, pummel={'frame': 5, 'dmg': 1.3})


def throw(total, frame, dmg, angle, bkb, kbg, hold, events=(), extra=None, **kw):
    x, y = hold[-1][1:3]
    return mv('throw', total, [], events, hold=[dict(f=h[0], x=h[1], y=h[2], vh=h[3] if len(h) > 3 else -0.5) for h in hold],
              throw=dict(frame=frame, dmg=dmg, angle=angle, bkb=bkb, kbg=kbg, releaseX=x, releaseY=y, **(extra or {})), **kw)


# rock packed round them (the view draws the ball: briBall), then bowled along the floor
M['fthrow'] = throw(60, 34, 10, 30, 62, 68, [(1, 9.2, 10.0), (8, 8.6, 10.5), (20, 8.6, 9.0), (28, 6.4, 8.4), (34, 13.0, 6.0)], [fx(8, 'briPack', 9, 8, 1.0), sfx(8, 'rocks'), fx(34, 'briScrape', 12, 0.4, 1.0)])
# into a cart that comes up behind him; the kick sends it off, and where it hits, out they fly
M['bthrow'] = throw(66, 46, 12, 138, 62, 74, [(1, 9.2, 10.0), (8, 7.0, 16.0), (16, -2.0, 24.0), (22, -16.2, 10.5), (33, -16.4, 10.5), (46, -32.5, 10.5)], [fx(12, 'briRip', -16, 0.4, 0.9), sfx(12, 'cart_out'), sfx(33, 'clang'), fx(46, 'briCrash', -33, 5, 1.0)], animAt=33)
# up: into the crate on his back, and off he walks with them (CharacterDef.briggs.cargo)
M['uthrow'] = mv('throw', 60, [], [sfx(12, 'heave')], hold=[dict(f=1, x=9.2, y=10.0, vh=-0.5), dict(f=8, x=6.0, y=18.0, vh=-0.5), dict(f=14, x=-1.0, y=27.0, vh=-0.5), dict(f=20, x=-5.8, y=14.4, vh=0)], carry=dict(**{'from': 22}, max=9999, speed=0.92, accel=0.09, jump=1.75, forward='cargoForward', back='cargoBack', up='cargoUp', down='cargoDown'), animAt=20)
PACKED = (1, -5.8, 14.4, 0)
M['cargoForward'] = throw(46, 15, 12, 38, 64, 70, [PACKED, (7, -7.0, 14.0, 0), (12, 2.0, 21.0, -0.3), (15, 11.5, 12.0)], [sfx(10, 'heave')])
M['cargoBack'] = throw(68, 28, 14, 132, 62, 76, [PACKED, (8, -5.4, 13.0, 0), (18, -7.0, 26.0, 0), (28, -9.0, 3.0)], [ev(10, 'vel', x=-0.4, y=2.1), ev(10, 'gravity', v=2.2), ev(29, 'gravity', v=1), fx(28, 'briStomp', -4, 0.4, 1.3), sfx(28, 'crash')], landKeep=True)
M['cargoDown'] = throw(100, 72, 7, 86, 72, 60, [PACKED, (12, -3.0, 14.0, 0), (20, 0, -4.0, -1), (66, 0, -4.0, -1), (72, 1.0, 15.0)], [fx(15, 'briDive', 5, 0.4, 1.0), sfx(15, 'dig'), fx(30, 'briRumble', 4), fx(42, 'briRumble', -4), fx(54, 'briRumble', 3), fx(68, 'briErupt', 0, 0.4, 1.1), sfx(68, 'erupt')], hidden=[20, 65], intangible=[17, 70], animAt=69)
M['cargoDown']['hits'] = [dict(f=f, dmg=2.5) for f in (28, 40, 52)]
M['cargoUp'] = throw(88, 48, 16, 90, 62, 84, [PACKED, (44, -5.8, 14.4, 0), (48, -4.0, 24.0)], [sfx(14, 'plunger_out'), sfx(46, 'click'), fx(48, 'briBoom', -5, 15, 1.1)], animAt=48)
M['dthrow'] = throw(50, 22, 8, 270, 0, 0, [(1, 9.2, 10.0), (8, 7.0, 19.0), (14, 5.0, 25.0), (20, 9.6, 6.0), (22, 9.6, 0.4, 0)], [fx(22, 'briStomp', 9.6, 0.4, 1.0), sfx(22, 'slam')], extra=dict(bury=dict(frames=70, perPercent=0.7)))

# --- get-ups and the ledge ----------------------------------------------------------------------------------------------------------
M['getupAttack'] = mv('ground', 46, [hb(0, 16, 19, 9.6, 4.0, 5.4, 8, 361, 54, 48), hb(1, 16, 19, -9.6, 4.0, 5.4, 8, 361, 54, 48)], intangible=[1, 21])
M['getupAttackDown'] = mv('ground', 46, [hb(0, 16, 18, 10.0, 4.0, 5.2, 8, 361, 54, 48), hb(1, 20, 22, -10.0, 4.0, 5.2, 8, 361, 54, 48)], intangible=[1, 22])
M['getupAttackTrip'] = mv('ground', 40, [hb(0, 13, 15, 9.8, 3.6, 5.0, 6, 361, 52, 44), hb(1, 17, 19, -9.8, 3.6, 5.0, 6, 361, 52, 44)], intangible=[1, 19])
M['ledgeAttack'] = mv('ground', 56, [hb(0, 25, 28, 13.4, 4.0, 5.2, 10, 45, 88, 24), hb(1, 25, 28, 6.8, 4.0, 5.0, 10, 45, 88, 24)], intangible=[1, 27])

# --- neutral special: the boulder. Torn out of the floor, pushed while it's held (it grows as it goes), let go it rolls on -----------------
M['nspecial'] = mv('special', 40, [], [ev(1, 'fallCap', v=0.9), fx(8, 'briRip', 8, 0.4, 1.2), sfx(8, 'rocks')], airDrift=0.2, landingLag=10, animAt=16, landKeep=True, oneOut='boulder', maxOut=1)
M['boulderPush'] = mv('special', 48, [], [ev(1, 'fallCap', v=1.2)], airDrift=0.2, landingLag=10, animAt=2, landKeep=True)
M['boulderOff'] = mv('special', 34, [], [ev(1, 'fallCap', v=1.2), sfx(3, 'heave')], airDrift=0.3, landingLag=10, animAt=5, landKeep=True)

# --- side special: the minecart ------------------------------------------------------------------------------------------------------------
M['sspecial'] = mv('special', 40, [], [ev(1, 'fallCap', v=0.9), fx(8, 'briRip', 4, 0.4, 1.2), sfx(8, 'cart_out')], airDrift=0.2, landingLag=10, oncePerAir=True, animAt=22, landKeep=True)
M['cartRide'] = mv('special', 40, [hb(0, 1, 40, 6.6, 5.4, 6.4, 11, 52, 58, 64, hitlag=1.2, **HIT), hb(1, 1, 40, -3.0, 5.0, 5.6, 8, 60, 50, 56, **HIT)], airDrift=0, landingLag=0, landKeep=True, animAt=2, ledgeGrabFrom=999)
M['cartOut'] = mv('special', 40, [], [ev(1, 'gravity', v=1), sfx(2, 'heave')], airDrift=0.9, landingLag=10, ledgeGrabFrom=8, animAt=4)
M['cartCrash'] = mv('special', 46, [], [ev(1, 'gravity', v=1), fx(1, 'briCrash', 8, 5, 1.2)], airDrift=0.3, landingLag=16, animAt=1, landKeep=True)

# --- up special: up like a drill -------------------------------------------------------------------------------------------------------------
M['uspecial'] = mv('special', 66, [hb(i, 11 + 5 * i, 13 + 5 * i, 0, 17.0, 6.6, 1.8, 90, 0, 0, fkb=50, hitlag=0.4, group=i) for i in range(6)] + [hb(6, 42, 45, 0, 20.0, 8.0, 6, 80, 50, 92, hitlag=1.4, group=6)],
                   [ev(1, 'velMul', x=0.3, y=0.1), ev(1, 'gravity', v=0.2), sfx(8, 'drill'), fx(11, 'briStomp', 0, 0.4, 0.8), ev(11, 'vel', x=0, y=2.75), ev(11, 'gravity', v=0.42), ev(44, 'gravity', v=1)], airDrift=0.75, helpless=True, landingLag=20, ledgeGrabFrom=14, oncePerAir=True)

# --- down special: under the floor, along it, and up under somebody ----------------------------------------------------------------------------
M['dspecial'] = mv('special', 40, [], [fx(9, 'briDive', 7, 0.4, 1.0), sfx(9, 'dig')], animAt=10, landKeep=True)
M['burrowRun'] = mv('special', 40, [], hidden=[1, 40], landKeep=True, animAt=2)
M['burrowOut'] = mv('special', 44, [hb(0, 3, 6, 2.0, 7.0, 7.6, 13, 84, 62, 72, hitlag=1.4), hb(1, 7, 12, 0, 14.0, 6.8, 9, 86, 50, 60)], [fx(1, 'briErupt', 0, 0.4, 1.2), sfx(1, 'erupt'), ev(2, 'vel', x=0, y=1.95)], airDrift=0.5, landingLag=14, animAt=3, landKeep=False)
M['burrowDive'] = mv('special', 60, [hb(0, 10, 40, 0, 1.6, 5.8, 11, 272, 30, 76, hitlag=1.4)], [ev(1, 'vel', x=0, y=0.7), ev(1, 'gravity', v=0.3), ev(10, 'gravity', v=0), ev(10, 'fallCap', v=4), ev(10, 'vel', x=0, y=-3.9), ev(44, 'gravity', v=1)], airDrift=0.25, landMove='burrowLand', landingLag=20, helpless=True, animAt=10)
M['burrowLand'] = mv('special', 14, [], [fx(1, 'briDive', 0, 0.4, 1.2), sfx(1, 'dig')], animAt=1, landKeep=True)

# --- Powers -------------------------------------------------------------------------------------------------------------------------------
_slide = [ev(f, 'proj', id=i, x=x, y=y) for f, i, x, y in ((22, 'slideRock', -4, 6), (27, 'slideRock2', 2, 14), (32, 'slideRock', -6, 18), (37, 'slideRock2', 3, 7), (42, 'slideRock', -2, 16), (48, 'slideBig', -4, 10))]
M['super1'] = mv('special', 78, [], [*STILL, fx(20, 'briStomp', 6, 0.4, 1.6), sfx(20, 'slam'), sfx(22, 'rockslide'), *_slide, ev(56, 'gravity', v=1)], airDrift=0, landingLag=14, intangible=[1, 20], landKeep=True, animAt=20)
M['super2'] = mv('special', 72, [], [*STILL, fx(10, 'briRip', 8, 0.4, 1.6), sfx(10, 'cart_out'), sfx(24, 'fuse'), ev(34, 'proj', id='runawayCart', x=9, y=0.5), sfx(34, 'clang'), ev(44, 'gravity', v=1)], airDrift=0, landingLag=14, intangible=[1, 34], landKeep=True, animAt=34)
# Mining Meltdown: caught, they go down the shaft with him (the cutscene: data/breakers.json, briggs_mine), and come back up on the blast
M['breaker'] = mv('special', 66, [hb(0, 14, 26, 11.0, 10.0, 8.4, hitlag=1, **G), hb(1, 14, 26, 4.0, 9.0, 6.4, hitlag=1, **G)], [ev(1, 'vel', x=0, y=0), ev(1, 'gravity', v=0.3), ev(12, 'vel', x=3.0), sfx(12, 'heave'), ev(26, 'velMul', x=0.3), ev(26, 'gravity', v=1)],
                  airDrift=0.2, slide=True, traction=0.3, intangible=[1, 13], commandGrab=dict(scare='breakerThrow', pct=0, air=True), landKeep=True)
M['breakerThrow'] = throw(84, 31, 16, 82, 84, 90, [(1, 9.2, 10.0), (10, 6.0, 12.0), (16, 4.0, -6.0, -1), (28, 0, -6.0, -1), (31, 3.0, 14.0)], [ev(3, 'slowmo'), fx(13, 'briDive', 4, 0.4, 1.4), sfx(13, 'dig'), ev(26, 'cutscene'), fx(30, 'briBoom', 0, 6, 2.0), fx(31, 'briShower', 0, 40, 1.0)], extra=dict(killAt=60), hidden=[18, 32], animAt=14)

# --- emotes -----------------------------------------------------------------------------------------------------------------------------
M['tauntLeft'] = mv('ground', 150, [], [sfx(12, 'dig'), sfx(30, 'dig'), sfx(48, 'dig'), fx(14, 'briScrape', 6, 0.4, 0.6), fx(32, 'briScrape', 6, 0.4, 0.6), fx(50, 'briScrape', 6, 0.4, 0.8), sfx(66, 'sparkle')])      # a nugget
M['tauntSide'] = mv('ground', 140, [], [sfx(22, 'sparkle'), sfx(112, 'pocket')])                                                                                       # a gem
M['tauntUp'] = mv('ground', 140, [], [sfx(16, 'clack'), sfx(24, 'click'), sfx(118, 'click')])                                                                          # his headlamp
M['tauntDown'] = mv('ground', 190, [], [fx(16, 'briRip', 0, 0.4, 0.8), sfx(62, 'munch'), sfx(98, 'munch'), sfx(134, 'munch')])                                       # lunch

for name, m in M.items():
    m['anim'] = name

SOFT = dict(mist=True)
P = {
    # it stands on the floor, rolls along it, and gets bigger and harder with every step (CharacterDef.briggs.boulder)
    'boulder': dict(speed=0.0, vy=0, life=230, gravity=0.11, r=3.6, visual='briggs_boulder', color=0x7A736B, sits=True, rolls=True, round=True, reflect=False, burst='boulderBits', hitbox=pb(3.6, dmg=8, angle=46, bkb=48, kbg=62, hitlag=1.2)),
    'boulderBits': dict(speed=0, life=4, gravity=0, r=1, visual='none', color=0x7A736B, pierce=True, inert=True, reflect=False, hitbox=pb(1, **SOFT)),
    'mineCart': dict(speed=2.7, vy=0, life=150, gravity=0.12, r=5.6, visual='briggs_cart', color=0x5A5560, sits=True, rolls=True, round=True, reflect=False, burst='cartBits', fuse=True, hitbox=pb(5.6, dmg=10, angle=48, bkb=56, kbg=66, hitlag=1.2)),
    'cartBits': dict(speed=0, life=4, gravity=0, r=1, visual='none', color=0x5A5560, pierce=True, inert=True, reflect=False, hitbox=pb(1, **SOFT)),
    'tntToss': dict(speed=0.0, vy=1.35, life=13, gravity=0.085, r=1.8, visual='briggs_tnt', color=0xC8402C, inert=True, fuse=True, burst='tntBlast', reflect=False, powerPerSec=0.4, hitbox=pb(1.8, **SOFT)),
    'tntBlast': dict(speed=0, life=5, gravity=0, r=11.0, visual='none', color=0xFFB050, explode=11.0, pierce=True, reflect=False, hitbox=pb(11.0, dmg=17, angle=88, bkb=38, kbg=94, hitlag=1.5, **BOOM)),
    'slideRock': dict(speed=3.0, vy=0.9, life=120, gravity=0.13, r=5.0, visual='briggs_boulder', color=0x7A736B, sits=True, rolls=True, round=True, reflect=False, burst='boulderBits', hitbox=pb(5.0, dmg=5, angle=68, bkb=0, kbg=0, fkb=46, hitlag=0.6)),
    'slideRock2': dict(speed=3.4, vy=1.4, life=120, gravity=0.13, r=4.2, visual='briggs_boulder', color=0x7A736B, sits=True, rolls=True, round=True, reflect=False, burst='boulderBits', hitbox=pb(4.2, dmg=5, angle=68, bkb=0, kbg=0, fkb=46, hitlag=0.6)),
    'slideBig': dict(speed=3.2, vy=0.6, life=130, gravity=0.13, r=8.6, visual='briggs_boulder', color=0x7A736B, sits=True, rolls=True, round=True, reflect=False, burst='boulderBits', hitbox=pb(8.6, dmg=12, angle=46, bkb=62, kbg=88, hitlag=1.6)),
    'runawayCart': dict(speed=3.3, vy=0, life=160, gravity=0.12, r=9.0, visual='briggs_bigcart', color=0x5A5560, sits=True, rolls=True, round=True, reflect=False, burst='cartBlast', fuse=True, hitbox=pb(9.0, dmg=24, angle=50, bkb=60, kbg=92, hitlag=2.0, **BOOM)),
    'cartBlast': dict(speed=0, life=6, gravity=0, r=19.0, visual='none', color=0xFFB050, explode=19.0, pierce=True, reflect=False, spawnY=7, hitbox=pb(19.0, dmg=20, angle=52, bkb=60, kbg=94, hitlag=2.0, **BOOM)),
}

BRIGGS = dict(
    id='briggs', name='Briggs', description='Mole miner and heavyweight grappler: claws like shovels, a crate on his back that people end up in, and the whole mine to throw at you.',
    # the heaviest here, slow to start and to stop
    weight=132, walkSpeed=0.52, walkAccel=0.07, initialDash=1.52, dashFrames=13, runSpeed=1.46, runAccel=0.08, traction=0.105, airSpeed=0.96, airAccelBase=0.010, airAccelAdd=0.042,
    airFriction=0.010, gravity=0.106, maxFall=1.82, fastFall=2.90, fullHop=2.32, shortHop=1.50, doubleJump=2.20, doubleJumps=1, jumpHSpeed=0.86, jumpMomentum=0.7, height=H,
    ecb=dict(w=6.4, h=18.4),
    hurtboxes=[dict(x1=-1.5, y1=3.4, x2=1.5, y2=6.4, r=4.6), dict(x1=-3.0, y1=10.4, x2=1.0, y2=12.0, r=6.6), dict(x1=0.6, y1=16.0, x2=1.0, y2=16.6, r=4.2)],
    ledgeHang=dict(x=6.4, y=17.6), shieldY=9.4, shieldR=12.0,
    model=dict(profile='briggs', color=0x8A2F33, accent=0xF2B02E, scale=1),
    crawlSpeed=0.58, crawlLow=0.55,
    briggs=dict(
        # neutral special: out of the floor at `ready`; pushed up to `hold` frames at `push`; its near side stays `gap` ahead of him; grows to `size` x after `grow` units; let go at from..to
        boulder=dict(ready=16, hold=80, shot='boulder', move='boulderPush', off='boulderOff', push=0.62, gap=6.2, size=2.4, power=2.0, grow=150, slow=1.45, fast=2.35),
        # side special: he's in it at `ready`; steers it for `frames`; out of it, it goes on by itself
        cart=dict(ready=24, move='cartRide', out='cartOut', crash='cartCrash', shot='mineCart', frames=150, air=14, speed=2.55, accel=0.075, jump=2.35),
        # down special: gone at `ready`; along the floor for up to `frames`
        burrow=dict(ready=16, land=8, move='burrowRun', out='burrowOut', dive='burrowDive', landMove='burrowLand', frames=100, min=12, speed=1.75),
        # up throw: in the crate for base + perPercent x their damage (at most `max` frames); a hit of `armor` or less doesn't make him drop them
        cargo=dict(move='uthrow', base=130, perPercent=1.5, max=330, armor=7),
        sink=dict(move='dsmash', to=27, reach=26, pull=0.62, **{'from': 13}),
        ball=dict(move='fthrow', **{'from': 8})),
    breaker=dict(name='MINING MELTDOWN', move='breaker', reach=44, scene='briggs_mine', sceneFrames=480, sceneHits=[dict(f=f, dmg=d) for f, d in ((96, 4), (196, 3), (236, 3), (276, 3), (408, 6))]),
    supers=dict(super1='super1', super2='super2', names=['ROCKSLIDE', 'RUNAWAY CART', 'MINING MELTDOWN']),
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
    json.dump(BRIGGS, open(OUT, 'w'), indent=2)
    print(len(M), 'moves,', len(P), 'projectiles ->', os.path.normpath(OUT))
