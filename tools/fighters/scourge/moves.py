"""Scourge's movelist: writes data/characters/scourge.json, and gives the clips (acts.py) the frames they must land on.
Distances are in game units (he's 20 to the top of his hat: 16.9 to the metre), times in frames at 60 a second.
Home: the anchor's in his hand. Away: it's out on its chain, flying, lodged or on its way back (Engine/Scourge.cs). A move whose name
ends in Away is what its Home one turns into while it is.      python3 moves.py"""
import json
import os
import sys

sys.path.append(os.path.join(os.path.dirname(os.path.abspath(__file__)), '../../anim'))
from scale_fighter import grow

ROOT = os.path.join(os.path.dirname(os.path.abspath(__file__)), '../../..')
OUT = os.path.join(ROOT, 'BrawlCircuit/Assets/StreamingAssets/data/characters/scourge.json')
H = 20.0
SIZE = 1.08  # how much bigger than that he stands in the game: every length below is grown by it as the file is written (tools/anim/scale_fighter.py)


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

# --- jabs: the back of his free tentacle, then the loaded sleeve. Away: free, other, one out of the cloak, then all six ----------
M['jab1'] = mv('ground', 22, [hb(0, 5, 7, 11.6, 12.0, 3.8, 3, 361, 18, 20), hb(1, 5, 7, 6.2, 12.0, 3.6, 3, 361, 18, 20)], next='jab2', window=[7, 21])
M['jab2'] = mv('ground', 32, [hb(0, 8, 10, 12.6, 10.6, 4.6, 6, 361, 48, 62), hb(1, 8, 10, 6.8, 10.8, 4.0, 5.5, 361, 46, 60)])
M['jab1Away'] = mv('ground', 20, [hb(0, 5, 7, 11.6, 12.0, 3.8, 2.5, 361, 16, 18), hb(1, 5, 7, 6.2, 12.0, 3.6, 2.5, 361, 16, 18)], next='jab2Away', window=[7, 19])
M['jab2Away'] = mv('ground', 20, [hb(0, 4, 6, 12.0, 11.4, 3.8, 2.5, 361, 16, 18), hb(1, 4, 6, 6.4, 11.4, 3.6, 2.5, 361, 16, 18)], next='jab3Away', window=[6, 19])
M['jab3Away'] = mv('ground', 24, [hb(0, 5, 7, 13.4, 9.0, 3.8, 3, 361, 18, 20), hb(1, 5, 7, 7.4, 8.6, 3.6, 3, 361, 18, 20)], next='jabRapidAway', nextHold='jabRapidAway', window=[7, 23])
_f = [hb(i, s, s + 1, x, y, r, 0.6, 361, 0, 0, fkb=9 if i % 2 else 7, hitlag=0.5, group=i // 2) for i, (s, x, y, r) in
      enumerate(((4, 12.6, 12.4, 4.6), (4, 6.4, 10.6, 4.6), (7, 12.8, 9.0, 4.6), (7, 6.4, 9.6, 4.6), (10, 12.6, 13.6, 4.6), (10, 6.4, 10.6, 4.6), (13, 12.8, 10.4, 4.6), (13, 6.4, 10.0, 4.6)))]
M['jabRapidAway'] = mv('ground', 50, [*_f, hb(8, 24, 27, 9.4, 15.0, 5.4, 4, 76, 74, 76, group=4), hb(9, 24, 27, 6.6, 21.0, 4.6, 4, 80, 74, 76, group=4)],
                       holdFrom=3, holdTo=14, holdMax=96)

# --- dash attack and tilts -------------------------------------------------------------------------------------------
# the shoulder with the anchor on it, then the anchor flung out after them: at a high percent the shoulder has already sent them past it
M['dashAttack'] = mv('ground', 52, [hb(0, 8, 13, 7.0, 10.6, 5.4, 5, 40, 34, 62), hb(1, 8, 13, 2.0, 9.4, 5.0, 5, 40, 34, 62),
                                    hb(2, 24, 27, 16.4, 9.4, 5.0, 8.5, 361, 46, 72, group=1), hb(3, 24, 27, 9.4, 10.2, 4.6, 7.5, 361, 44, 70, group=1)], slide=True, traction=0.5)
M['dashAttackAway'] = mv('ground', 38, [hb(0, 7, 12, 9.6, 2.8, 4.0, 7.5, 84, 70, 42), hb(1, 7, 12, 3.8, 3.2, 4.0, 7.5, 84, 70, 42), hb(2, 13, 20, 8.6, 2.8, 3.6, 5, 84, 58, 36)], slide=True, traction=0.45, crouch=True)
M['ftilt'] = mv('ground', 26, [hb(0, 7, 9, 16.0, 8.8, 3.6, 7.5, 361, 28, 78), hb(1, 7, 9, 9.8, 8.4, 3.6, 6.5, 361, 26, 74)])
M['utilt'] = mv('ground', 32, [hb(0, 6, 8, 8.4, 18.4, 4.6, 6, 84, 38, 70), hb(1, 9, 11, 0.5, 24.0, 5.2, 6.5, 90, 40, 72), hb(2, 12, 14, -8.0, 18.4, 4.6, 6, 98, 38, 70)])
M['dtilt'] = mv('ground', 25, [hb(0, 7, 9, 13.4, 2.0, 3.6, 6, 78, 44, 34), hb(1, 7, 9, 7.2, 2.2, 3.6, 6, 74, 44, 34)], [ev(7, 'fx', id='scourgeScuff', x=12, y=0.3, v=0.6)], crouch=True)

# --- smashes -----------------------------------------------------------------------------------------------------------
# round like a bat, all the way round with it, and as he comes back to the front he lets go: he's Away
M['fsmash'] = mv('ground', 74, [hb(0, 21, 23, 18.0, 10.0, 6.0, 20, 361, 34, 98, hitlag=1.4), hb(1, 21, 23, 9.8, 10.4, 5.4, 15, 361, 32, 92), hb(2, 24, 26, -15.6, 9.4, 5.6, 14, 140, 32, 90)],
                 [ev(31, 'proj', id='anchorFling', x=12, y=10)], charge={'frame': 13, 'max': 60})
M['fsmashAway'] = mv('ground', 50, [hb(0, 16, 18, 14.6, 6.0, 5.4, 15, 361, 32, 96), hb(1, 16, 18, 8.0, 10.6, 5.2, 13, 361, 30, 92)], [ev(17, 'fx', id='scourgeSlap', x=15, y=0.3, v=1.0)], charge={'frame': 9, 'max': 60})
M['usmash'] = mv('ground', 60, [hb(0, 17, 18, 15.4, 9.4, 5.6, 16, 80, 32, 92, hitlag=1.3), hb(1, 18, 20, 12.0, 21.4, 6.0, 18, 86, 34, 96, hitlag=1.3), hb(2, 20, 22, 0, 27.6, 6.2, 18, 90, 34, 96, hitlag=1.3),
                                hb(3, 22, 24, -12.4, 20.4, 5.8, 15, 98, 32, 90), hb(4, 24, 25, -15.0, 8.6, 5.2, 13, 130, 30, 84)], charge={'frame': 12, 'max': 60})
M['usmashAway'] = mv('ground', 46, [hb(0, 12, 15, 0, 22.0, 7.4, 14, 90, 32, 94), hb(1, 12, 15, 8.0, 15.0, 5.0, 12, 82, 30, 88), hb(2, 12, 15, -8.0, 15.0, 5.0, 12, 98, 30, 88)], charge={'frame': 7, 'max': 60})
M['dsmash'] = mv('ground', 62, [hb(0, 15, 18, 15.6, 3.6, 5.2, 16, 32, 32, 90, hitlag=1.3), hb(1, 15, 18, 8.4, 4.4, 4.8, 13, 32, 30, 86), hb(2, 23, 26, -15.6, 3.6, 5.2, 16, 148, 32, 90, hitlag=1.3), hb(3, 23, 26, -8.4, 4.4, 4.8, 13, 148, 30, 86)],
                 [ev(15, 'fx', id='anchorScrape', x=14, y=0.3, v=1.0), ev(23, 'fx', id='anchorScrape', x=-14, y=0.3, v=1.0)], charge={'frame': 10, 'max': 60})
M['dsmashAway'] = mv('ground', 46, [hb(0, 10, 13, 12.2, 2.8, 5.0, 12, 30, 30, 88), hb(1, 10, 13, -12.2, 2.8, 5.0, 12, 150, 30, 88), hb(2, 10, 13, 0, 4.4, 5.4, 10, 60, 30, 84)],
                     [ev(10, 'fx', id='scourgeSlap', x=11, y=0.3, v=0.8), ev(10, 'fx', id='scourgeSlap', x=-11, y=0.3, v=0.8)], charge={'frame': 6, 'max': 60})

# --- aerials ---------------------------------------------------------------------------------------------------------
M['nair'] = mv('air', 50, [hb(0, 9, 12, 12.6, 8.0, 5.4, 5, 361, 30, 40), hb(1, 13, 16, -12.6, 13.0, 5.4, 5, 361, 30, 40), hb(2, 19, 22, 12.6, 13.0, 5.6, 8, 361, 32, 84, group=1), hb(3, 23, 26, -12.6, 8.0, 5.6, 8, 361, 32, 84, group=1, dir='pos')],
              landingLag=15, autoCancel=[1, 40])
M['nairAway'] = mv('air', 38, [hb(0, 7, 10, 0, 9.6, 10.0, 8.5, 361, 30, 80, dir='pos'), hb(1, 11, 24, 0, 9.6, 9.0, 5.5, 361, 24, 64, dir='pos')], landingLag=8, autoCancel=[1, 32])
M['fair'] = mv('air', 54, [hb(0, 16, 17, 7.6, 24.0, 5.4, 13, 361, 34, 90), hb(1, 17, 19, 15.8, 16.4, 5.8, 15, 361, 36, 94, hitlag=1.4), hb(2, 19, 21, 15.4, 5.0, 5.4, 14, 290, 26, 78, hitlag=1.4)], landingLag=20, autoCancel=[1, 46])
M['fairAway'] = mv('air', 34, [hb(0, 8, 10, 13.4, 11.0, 4.6, 9, 361, 30, 84), hb(1, 8, 10, 7.4, 11.4, 4.2, 8, 361, 28, 80)], landingLag=10, autoCancel=[1, 28])
# a flintlock full of ink over his shoulder: next to no damage, a great shove, and it kicks him forwards
M['bair'] = mv('air', 44, [hb(0, 11, 12, -10.0, 11.4, 4.0, 5, 140, 74, 88, hitlag=1.4)], [ev(11, 'proj', id='inkShot', x=-13.0, y=11.4, flip=True), ev(11, 'vel', x=1.9, y=0.35), ev(11, 'fx', id='flintlock', x=-11.5, y=11.4)],
              landingLag=12, autoCancel=[1, 34], prop='scourge_flintlock', propBone='handslot.l', propFrom=3, propUntil=36)
M['uair'] = mv('air', 46, [], [ev(10, 'proj', id='anchorSling', x=1.0, y=20.0)], landingLag=16, autoCancel=[1, 38])
M['uairAway'] = mv('air', 30, [hb(0, 6, 8, 5.0, 20.0, 4.4, 6.5, 80, 34, 132), hb(1, 8, 10, -1.0, 23.4, 4.8, 7, 88, 36, 136)], landingLag=8, autoCancel=[1, 24])
# out of his sleeve it falls: onto the floor and there it lies, or the chain snaps tight and down he goes after it
M['dair'] = mv('air', 66, [], [ev(5, 'velMul', x=0.4, y=0.2), ev(5, 'fallCap', v=0.5), ev(14, 'proj', id='anchorDrop', x=2.0, y=2.0), ev(16, 'fallCap', v=1)], landingLag=26, airDrift=0.4)
_d = [hb(i, 10 + 4 * i, 11 + 4 * i, 1.6 if i % 2 else -1.6, -0.6, 5.0, 1.6, 270, 0, 0, fkb=14, hitlag=0.6, group=i) for i in range(5)]
M['dairAway'] = mv('air', 50, [*_d, hb(5, 31, 33, 0, -1.0, 5.6, 5, 285, 36, 82, group=5, hitlag=1.3)], [ev(8, 'velMul', x=0.8, y=0.2), ev(8, 'fallCap', v=0.6), ev(33, 'fallCap', v=1)], landingLag=16, autoCancel=[1, 6])

# --- grabs: by the collar, always with the free one -------------------------------------------------------------------------
G = dict(type='grab')
M['grab'] = mv('grab', 36, [hb(0, 8, 10, 12.4, 12.4, 4.0, **G), hb(1, 8, 10, 6.4, 12.0, 3.8, **G)])
M['dashGrab'] = mv('grab', 44, [hb(0, 11, 14, 13.4, 11.6, 4.2, **G), hb(1, 11, 14, 7.0, 11.4, 4.0, **G)], slide=True)
M['pivotGrab'] = mv('grab', 40, [hb(0, 10, 12, 15.0, 12.2, 4.4, **G), hb(1, 10, 12, 7.6, 12.0, 4.0, **G)])
M['pummel'] = mv('pummel', 28, pummel={'frame': 12, 'dmg': 2.6})
M['pummelAway'] = mv('pummel', 15, pummel={'frame': 5, 'dmg': 1.2})


def throw(total, frame, dmg, angle, bkb, kbg, hold, events=(), **kw):  # hold: (frame, x, y, share of their height, drawn in under him)
    x, y = hold[-1][1:3]
    return mv('throw', total, [], events, hold=[dict(f=h[0], x=h[1], y=h[2], vh=h[3] if len(h) > 3 else -0.5, **({'under': True} if len(h) > 4 else {})) for h in hold],
              throw=dict(frame=frame, dmg=dmg, angle=angle, bkb=bkb, kbg=kbg, releaseX=x, releaseY=y), **kw)


# (the forward throw is blank in his document: hung on the anchor and swung off it, from the Dead Weight draft)
M['fthrow'] = throw(46, 22, 9, 42, 62, 64, [(1, 10, 12), (9, 4.0, 11), (14, 2.0, 12), (22, 14, 12)])
M['fthrowAway'] = throw(40, 18, 7, 42, 66, 54, [(1, 10, 12), (8, 5.0, 12), (12, 4.0, 12.6), (18, 13, 12)])
M['bthrow'] = throw(52, 27, 10.5, 135, 60, 84, [(1, 10, 12), (9, 8.0, 10), (17, 3.0, 23), (22, -5, 24), (27, -12, 11)])
M['uthrow'] = throw(46, 21, 7, 90, 70, 60, [(1, 10, 12), (9, 8.0, 7), (14, 6.0, 9), (21, 4.0, 24)])
# pinned, then he's up over them on a jet of his own ink
M['dthrow'] = throw(72, 52, 3, 74, 58, 34, [(1, 10, 12), (8, 9.0, 12, -0.5, 1), (13, 7.6, 0.5, 0, 1), (52, 7.6, 0.5, 0, 1)], [ev(22, 'fx', id='inkJet', x=7.6, y=14, v=28), ev(52, 'ink', v=420)], victimPose='lie', animAt=22)
M['dthrow']['hits'] = [dict(f=f, dmg=0.8) for f in (24, 30, 36, 42, 48)]

# --- get-ups and the ledge ---------------------------------------------------------------------------------------------
M['getupAttack'] = mv('ground', 46, [hb(0, 15, 19, 10.4, 3.6, 5.0, 7, 361, 54, 46), hb(1, 15, 19, -10.4, 3.6, 5.0, 7, 361, 54, 46, dir='pos'), hb(2, 15, 19, 0, 6.0, 6.0, 7, 361, 54, 46, dir='pos')], intangible=[1, 22])
M['getupAttackDown'] = mv('ground', 48, [hb(0, 16, 18, 14.6, 3.0, 4.8, 7, 361, 54, 46), hb(1, 22, 24, -14.6, 3.0, 4.8, 7, 361, 54, 46)], [ev(16, 'fx', id='anchorScrape', x=13, y=0.3, v=0.7)], intangible=[1, 24])
M['getupAttackDownAway'] = mv('ground', 48, [hb(0, 16, 18, 11.6, 3.0, 4.8, 6.5, 361, 54, 46), hb(1, 22, 24, -11.6, 3.0, 4.8, 6.5, 361, 54, 46)], intangible=[1, 24])
M['getupAttackTrip'] = mv('ground', 38, [hb(0, 11, 13, 11.4, 2.2, 4.4, 5, 361, 50, 42), hb(1, 17, 19, -11.4, 2.2, 4.4, 5, 361, 50, 42)], intangible=[1, 19])
M['ledgeAttack'] = mv('ground', 56, [hb(0, 24, 27, 17.0, 5.0, 5.4, 9.5, 45, 86, 24), hb(1, 24, 27, 9.6, 6.4, 4.8, 9, 45, 86, 24)], intangible=[1, 26])
M['ledgeAttackAway'] = mv('ground', 54, [hb(0, 23, 26, 14.0, 5.0, 5.0, 8, 45, 84, 22), hb(1, 23, 26, 8.0, 6.0, 4.6, 8, 45, 84, 22)], intangible=[1, 25])

# --- specials, Home --------------------------------------------------------------------------------------------------
# the longer it's held the further the anchor carries; it knocks whoever it hits away and comes back, or drops and he's Away
M['nspecial'] = mv('special', 62, [], [ev(20, 'proj', id='anchorShot', x=13, y=12.2), ev(20, 'fx', id='anchorCannon', x=11, y=12.2, v=1.0), ev(20, 'velMul', x=0.3), ev(20, 'accel', x=-0.9, v=1.4)], charge={'frame': 14, 'max': 50}, airDrift=0.3, landingLag=12, landKeep=True)
M['sspecial'] = mv('special', 60, [], [ev(1, 'fallCap', v=0.7), ev(24, 'proj', id='anchorLob', x=8, y=18.8), ev(30, 'fallCap', v=1)], airDrift=0.6, landingLag=10, landKeep=True)
M['uspecial'] = mv('special', 64, [], [ev(1, 'velMul', x=0.4, y=0.1), ev(1, 'gravity', v=0.35), ev(12, 'proj', id='anchorUp', x=1.5, y=18.8, ifNoTether=True), ev(34, 'gravity', v=1)],
                   tether=dict(range=78, speed=4.4, fly=7.5, **{'from': 12}), helpless=True, landingLag=22, airDrift=0.3)
M['uspecialPull'] = mv('special', 40, [hb(0, 3, 40, 3.0, 12.0, 6.0, 4, 70, 60, 30)], pullSpeed=4.6, pullStop=11, landingLag=10, airDrift=0.2, turn=True)
M['dspecial'] = mv('special', 56, [hb(0, 18, 21, 8.0, 3.4, 5.6, 11, 58, 56, 66, hitlag=1.3), hb(1, 18, 21, -8.0, 3.4, 5.6, 11, 122, 56, 66, hitlag=1.3), hb(2, 18, 21, 5.0, 9.0, 5.0, 11, 70, 56, 66)],
                   [ev(1, 'fallCap', v=0.5), ev(18, 'proj', id='anchorPlant', x=6.0, y=4.0), ev(18, 'fx', id='anchorSlam', x=6.0, y=0.3, v=1.2)], armor={'from': 5, 'to': 24, 'max': 12}, airDrift=0.2, landingLag=14, landKeep=True)
# --- specials, Away --------------------------------------------------------------------------------------------------
# hand over hand: a press starts it home, holding it brings the other tentacle in and it comes quicker
M['nspecialAway'] = mv('special', 34, [], [ev(6, 'anchorReel')], holdFrom=8, holdTo=23, holdMax=150, airDrift=0.7, landingLag=6, landKeep=True, animAt=6)
M['sspecialAway'] = mv('special', 60, [hb(0, 10, 60, 5.0, 9.6, 5.6, 9, 40, 62, 56, **{'yield': True}), hb(1, 10, 60, 0, 9.0, 5.0, 9, 40, 62, 56, **{'yield': True})], [ev(1, 'velMul', x=0.3, y=0.2), ev(1, 'gravity', v=0.2)],
                       airDrift=0, landingLag=8, landKeep=True)
M['uspecialAway'] = mv('special', 46, [hb(i, 6 + 4 * i, 7 + 4 * i, 0, 0.4 + 1.0 * (i % 2), 6.6, 1.5, 80, 0, 0, fkb=24, hitlag=0.5, group=i) for i in range(4)] + [hb(4, 22, 24, 0, 1.0, 7.2, 4, 70, 54, 60, group=4)],
                       [ev(1, 'velMul', x=0.4, y=0), ev(5, 'vel', x=0.5, y=2.55), ev(5, 'gravity', v=0.80), ev(26, 'gravity', v=1)], helpless=True, landingLag=16, airDrift=0.8, turn=True)
M['dspecialAway'] = mv('special', 40, [], [ev(1, 'fallCap', v=0.7)], counter=dict(move='dspecialRiposte', mult=1.0, max=0, minDmg=0, **{'from': 4, 'to': 24}), airDrift=0.4, landingLag=8, landKeep=True, animAt=5)
M['dspecialRiposte'] = mv('special', 40, [], [ev(1, 'anchorYank'), ev(1, 'fallCap', v=0.3)], intangible=[1, 20], airDrift=0.1, landingLag=8, landKeep=True, animAt=6)

# --- supers (blank in his document: both from the Dead Weight draft) and the Final Smash ------------------------------------
M['super1'] = mv('special', 50, [hb(0, 14, 17, 14.0, 11.0, 6.4, 14, 361, 60, 80, hitlag=1.6), hb(1, 14, 17, 7.0, 11.0, 5.6, 14, 361, 60, 80, hitlag=1.6)], [ev(1, 'fallCap', v=0.4), ev(14, 'fx', id='anchorCannon', x=11, y=11, v=1.6)],
                 armor={'from': 1, 'to': 17}, airDrift=0.2, landingLag=8, landKeep=True)
M['super1Away'] = mv('special', 44, [], [ev(1, 'fallCap', v=0.4), ev(10, 'anchorHeave')], intangible=[1, 12], airDrift=0.2, landingLag=8, landKeep=True, animAt=10)
M['super2'] = mv('special', 58, [hb(0, 14, 18, 15.0, 10.0, 6.0, **G), hb(1, 14, 18, 7.0, 10.0, 6.0, **G)], [ev(1, 'fallCap', v=0.4)], commandGrab=dict(scare='keelhaul', air=True), intangible=[1, 16], airDrift=0.2, landingLag=12, landKeep=True)
M['keelhaul'] = throw(112, 92, 12, 48, 76, 70, [(1, 14, 10), (8, 13, 9, -0.5, 1), (14, 11, 0.4, 0, 1), (30, 26, 0.4, 0, 1), (44, 13, 6, 0, 1), (54, 2, 24, 0, 1), (64, -14, 4, 0, 1), (70, -16, 0.4, 0, 1), (84, 6, 0.4, 0, 1), (92, 15, 6, 0, 1)], [ev(1, 'anchorHeave')], intangible=[1, 96], animAt=14, victimPose='lieFaceDown')
M['keelhaul']['hits'] = [dict(f=f, dmg=1.5) for f in (16, 20, 24, 28, 68, 72, 76, 80)]
# Kraken (CharacterDef.kraken: Engine/Kraken.cs): off the side he goes, and what comes up out of the water has his face
M['breaker'] = mv('special', 70, [], [ev(1, 'vel', x=0, y=0), ev(1, 'gravity', v=0), ev(69, 'kraken')], intangible=[1, 70], animAt=24, airDrift=0, landKeep=True)
M['krakenOut'] = mv('special', 40, [], intangible=[1, 40], animAt=16, airDrift=0.3, landKeep=True)

# --- emotes ----------------------------------------------------------------------------------------------------------
M['tauntUp'] = mv('ground', 130)
M['tauntDown'] = mv('ground', 190, [], [ev(74, 'fx', id='bootWater', x=8, y=7, v=40), ev(104, 'fx', id='bootJunk', x=8, y=7)],
                    prop='scourge_boot', propBone='handslot.l', propFrom=57, propUntil=140)
M['tauntSide'] = mv('ground', 140, [], [ev(78, 'fx', id='anchorShine', x=7, y=9)])
M['tauntLeft'] = mv('ground', 150, [], [ev(26, 'fx', id='camouflage', x=0, y=0, v=96)])

for name, m in M.items():
    m.setdefault('anim', name)

# --- the anchor, each way it leaves him (ProjectileDef.anchor: Engine/Scourge.cs flies it) and the ink ------------------------------
# reach: how far it carries before it drops (reach2: fully charged); homeAt: turns for home by itself at that age; rebound: comes home off whoever it hits
A = dict(life=99999, visual='scourge_anchor', color=0xE9A40C, reflect=False, anchor=True)
P = {
    'anchorShot': dict(A, speed=4.6, gravity=0.16, r=4.4, reach=14, reach2=42, rebound=True, powerPerSec=0.86, speedPerSec=0.25, hitbox=pb(4.8, dmg=14, angle=361, bkb=44, kbg=82, hitlag=1.5)),
    'anchorLob': dict(A, speed=2.0, vy=1.5, gravity=0.13, r=4.2, reach=0, hitbox=pb(4.6, dmg=12, angle=60, bkb=52, kbg=64, hitlag=1.3)),
    'anchorUp': dict(A, speed=0, vy=5.6, gravity=0.10, r=4.0, homeAt=13, pullMove='uspecialPull', hitbox=pb(4.4, dmg=3, angle=90, fkb=6, hitlag=0.8)),
    'anchorSling': dict(A, speed=0, vy=3.0, gravity=0.30, r=4.2, homeAt=9, hitbox=pb(4.8, dmg=11, angle=88, bkb=36, kbg=104, hitlag=1.3)),
    'anchorFling': dict(A, speed=2.7, vy=0.55, gravity=0.17, r=4.2, reach=0, hitbox=pb(4.6, dmg=8, angle=45, bkb=52, kbg=58, hitlag=1.2)),
    'anchorDrop': dict(A, speed=0, vy=-1.2, gravity=0.22, r=4.2, taut=15, tautPull=3.7, hitbox=pb(4.6, dmg=14, angle=275, bkb=24, kbg=84, hitlag=1.5)),
    'anchorPlant': dict(A, speed=0, vy=-1.5, gravity=0.30, r=4.0, hitbox=pb(3.6, dmg=6, angle=280, bkb=20, kbg=50)),
    'krakenSlap': dict(speed=0, life=3, gravity=0, r=14, visual='none', color=0x2A2458, pierce=True, reflect=False, hitbox=pb(14, dmg=15, angle=68, bkb=52, kbg=80, hitlag=1.6)),
    'inkShot': dict(speed=5.2, life=10, gravity=0, r=2.6, visual='none', color=0x1B1430, hitbox=pb(2.8, dmg=4, angle=42, bkb=70, kbg=84, hitlag=1.2)),
}

SCOURGE = dict(
    id='scourge', name='Scourge', description='Octopus pirate with a ship\'s anchor up his sleeve. With it he hits hardest of anyone; throw it, and he is lighter, quicker and all tentacles until he hauls it back.',
    weight=118, walkSpeed=0.52, walkAccel=0.07, initialDash=1.5, dashFrames=13, runSpeed=1.25, runAccel=0.08, traction=0.072, ground=dict(brake=2.7, dashRise=3, runTurn=7), airSpeed=1.0, airAccelBase=0.01, airAccelAdd=0.036,
    airFriction=0.014, gravity=0.105, maxFall=1.85, fastFall=2.95, fullHop=2.22, shortHop=1.48, doubleJump=2.05, doubleJumps=1, jumpHSpeed=0.85, jumpMomentum=0.75, height=H,
    ecb=dict(w=5.6, h=18.0),
    hurtboxes=[dict(x1=0, y1=3.2, x2=0, y2=6.4, r=3.8), dict(x1=0, y1=8.4, x2=0.4, y2=12.0, r=4.8), dict(x1=1.4, y1=15.2, x2=1.6, y2=16.4, r=3.8)],
    ledgeHang=dict(x=4.6, y=23.4), shieldY=9.6, shieldR=11.6,
    model=dict(profile='scourge', color=0x2A2458, accent=0xF0B21E, scale=1),
    crawlSpeed=0.257, crawlLow=0.42, ropeBone='handslot.r',
    # chain: how far it lets the anchor or him go; home / haste: how fast it comes back, tapped and held; the rest is him without the weight of it
    anchor=dict(chain=92, reel=2.4, reelFast=4.6, yank=9.0, yankDmg=11, heave=8.0, heaveDmg=10, haul=5.4, haulFrom=10,
                # (coming home it's flying at him: whoever it catches goes his way)
                back=pb(5.0, dmg=6, angle=38, bkb=52, kbg=22, hitlag=1.1), riposte=pb(5.4, dmg=11, angle=42, bkb=58, kbg=74, hitlag=1.6),
                away=dict(weight=98, walk=1.30, dash=1.22, run=1.32, air=1.15, crawl=1)),
    regen=dict(after=600, perSecond=1),
    kraken=dict(frames=780, slap='krakenSlap', back='krakenOut', below=13, dps=7, escape=160, mash=5, mashPerPercent=0.12),
    breaker=dict(name='KRAKEN', pose=dict(move='tauntUp', to=72, **{'from': 44}), move='breaker', reach=400),
    supers=dict(super1='super1', super2='super2', names=['ALL HANDS HEAVE', 'KEELHAUL', 'KRAKEN']),
    gearMoves={k[:-4]: [['away', k]] for k in M if k.endswith('Away') and k[:-4] in M},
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
    json.dump(grow(SCOURGE, SIZE), open(OUT, 'w'), indent=2)
    print(len(M), 'moves,', len(P), 'projectiles ->', os.path.normpath(OUT))
