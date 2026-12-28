"""Jackpot's movelist: writes data/characters/jackpot.json, and gives the clips (acts.py) the frames they must land on.
Distances are in game units (he's 20 to the top of his hat), times in frames at 60 a second.
What each move is: docs/jackpot-moveset.md. The rules of his own (dice, deck, slot machine, what it pays, the float): Engine/Jackpot.cs.
Attacks with the umbrella end in J1, with the bin lid J2, with the rubbish bag J3.  python3 moves.py"""
import json
import os

ROOT = os.path.join(os.path.dirname(os.path.abspath(__file__)), '../../..')
OUT = os.path.join(ROOT, 'BrawlCircuit/Assets/StreamingAssets/data/characters/jackpot.json')
H = 20.0


def hb(i, start, end, x, y, r, dmg=0, angle=0, bkb=0, kbg=0, fkb=0, hitlag=1.0, type='slash', group=0, **kw):
    return dict(id=i, start=start, end=end, x=x, y=y, r=r, dmg=dmg, angle=angle, bkb=bkb, kbg=kbg, fkb=fkb, hitlag=hitlag, sdi=1, shieldDmg=0, group=group, rehit=0, type=type, **kw)


def pb(r, **kw):
    return hb(0, 0, 0, 0, 0, r, **kw)


def ev(f, t, **kw):
    return dict(f=f, t=t, **kw)


def fx(f, id, x=0.0, y=0.4, v=1.0):
    return ev(f, 'fx', id=id, x=x, y=y, v=v)


def sfx(f, id):
    return ev(f, 'sfx', id='jackpot/' + id)


def proj(f, id, x, y, **kw):
    return ev(f, 'proj', id=id, x=x, y=y, **kw)


def mv(kind, total, hits=(), events=(), **kw):
    m = dict(kind=kind, total=total, **kw)
    if events:
        m['events'] = list(events)
    m['hitboxes'] = list(hits)
    return m


def loops(ids, starts, n, spots, r, dmg, fkb=10, angle=80, hold=2, **kw):
    """The same light blow over and over: at each of `starts`, at every spot (x, y)."""
    return [hb(ids + k * len(spots) + j, s, s + hold, x, y, r, dmg, angle, 0, 0, fkb=fkb, hitlag=0.35, group=n + k, **kw) for k, s in enumerate(starts) for j, (x, y) in enumerate(spots)]


HIT, BOOM = dict(type='hit'), dict(type='explosion')
STILL = [ev(1, 'vel', x=0, y=0), ev(1, 'gravity', v=0)]
M = {}

# --- jabs: a card across, another back, then three out of the air at once -------------------------------------------------------------
M['jab1'] = mv('ground', 18, [hb(0, 4, 5, 11.0, 11.2, 3.8, 2.2, 361, 14, 16), hb(1, 4, 5, 5.8, 11.0, 3.6, 2.2, 361, 14, 16)], next='jab2', window=[6, 17])
M['jab2'] = mv('ground', 19, [hb(0, 4, 5, 11.0, 10.8, 3.8, 2.2, 361, 14, 16), hb(1, 4, 5, 5.8, 10.8, 3.6, 2.2, 361, 14, 16)], next='jab3', nextHold='jab3', window=[7, 18])
M['jab3'] = mv('ground', 36, [hb(0, 8, 10, 12.6, 10.0, 5.4, 5.6, 44, 56, 72, hitlag=1.2), hb(1, 8, 10, 6.0, 10.0, 4.4, 5.6, 44, 56, 72, hitlag=1.2)], [fx(3, 'jackCards', 5, 11), fx(8, 'jackBurst', 13, 10, 0.8)])

# --- dash attack and tilts ------------------------------------------------------------------------------------------------------------
M['dashAttack'] = mv('ground', 40, [hb(0, 7, 11, 8.6, 3.0, 4.6, 8.5, 78, 66, 48, **HIT), hb(1, 7, 11, 2.6, 3.0, 4.2, 8.5, 78, 66, 48, **HIT), hb(2, 12, 20, 9.4, 3.0, 4.0, 5.5, 76, 56, 38, **HIT)], slide=True, traction=0.30)
M['ftilt'] = mv('ground', 27, [hb(0, 7, 9, 12.2, 10.6, 4.4, 6.5, 66, 46, 30, **HIT), hb(1, 7, 9, 6.6, 10.6, 4.2, 6.5, 66, 46, 30, **HIT)], [sfx(2, 'chips')])
M['utilt'] = mv('ground', 29, [hb(0, 6, 7, 9.0, 9.6, 4.4, 6.5, 86, 46, 62), hb(1, 7, 10, 5.6, 20.0, 5.0, 7.5, 89, 46, 66)])
M['dtilt'] = mv('ground', 23, [hb(0, 5, 7, 11.4, 2.4, 3.9, 5, 76, 42, 26), hb(1, 5, 7, 6.0, 2.6, 3.8, 5, 76, 42, 26)], crouch=True)

# --- smashes: the fist is only as good as the time he's had to build it ------------------------------------------------------------------
M['fsmash'] = mv('ground', 52, [hb(0, 17, 20, 19.0, 10.4, 6.6, 14.5, 361, 33, 98, hitlag=1.5, **HIT), hb(1, 17, 20, 10.6, 10.4, 5.8, 13.5, 361, 33, 95, hitlag=1.4, **HIT)], [sfx(3, 'gather')], charge={'frame': 9, 'max': 60, 'dmg': 0.5})
M['usmash'] = mv('ground', 50, [hb(0, 11, 13, 1.0, 17.0, 6.0, 2, 90, 0, 0, fkb=34, hitlag=0.5), *loops(1, (15, 18, 21), 1, [(-4.6, 26.0), (4.6, 26.0)], 5.6, 1.6, fkb=14, angle=90), hb(9, 25, 28, 0, 28.0, 8.6, 9.5, 89, 40, 104, hitlag=1.4, group=8, **BOOM)],
                 [sfx(4, 'coins'), fx(11, 'jackCoinsUp', 1, 20), fx(25, 'jackFirework', 0, 28, 1.2)], charge={'frame': 7, 'max': 60})
M['dsmash'] = mv('ground', 54, [*loops(0, (9, 13, 17, 21), 0, [(-9.6, 3.4), (9.6, 3.4)], 6.0, 1.8, fkb=9, angle=100), hb(8, 26, 29, 12.2, 4.6, 6.8, 9, 34, 44, 92, hitlag=1.3, group=8, **HIT), hb(9, 26, 29, -12.2, 4.6, 6.8, 9, 146, 44, 92, hitlag=1.3, group=8, **HIT)],
                 [sfx(4, 'wheel'), fx(26, 'jackRingOut', 0, 1, 1.0)], charge={'frame': 6, 'max': 60})

# --- aerials ---------------------------------------------------------------------------------------------------------------------------
M['nair'] = mv('air', 42, [*loops(0, (6, 11, 16, 21), 0, [(-6.8, 9.6), (6.8, 9.6)], 5.4, 1.5, fkb=15, angle=75), hb(8, 26, 28, 0, 9.6, 10.0, 4.5, 361, 44, 84, group=8)], [ev(5, 'gravity', v=0.6), ev(29, 'gravity', v=1), sfx(5, 'riffle')], landingLag=9, autoCancel=[1, 34])
M['fair'] = mv('air', 40, [hb(0, 10, 11, 11.0, 18.0, 4.6, 9.5, 361, 32, 90), hb(1, 11, 13, 16.4, 11.6, 4.8, 11, 361, 34, 92, hitlag=1.2), hb(2, 11, 13, 9.4, 11.0, 4.6, 9.5, 361, 32, 88), hb(3, 14, 15, 14.0, 4.0, 4.4, 8.5, 361, 28, 82)], [sfx(8, 'whip')], landingLag=12, autoCancel=[1, 32])
M['bair'] = mv('air', 36, [hb(0, 8, 10, -11.6, 9.6, 5.0, 11.5, 142, 34, 96, hitlag=1.2, **HIT), hb(1, 8, 10, -5.6, 9.4, 4.4, 10.5, 142, 32, 92, **HIT), hb(2, 11, 15, -13.6, 9.6, 4.8, 6, 142, 28, 62, **BOOM)], [fx(8, 'jackChipBurst', -11, 9.6, 0.9)], landingLag=10, autoCancel=[1, 30])
M['uair'] = mv('air', 34, [hb(0, 7, 9, 3.6, 21.6, 5.6, 9.5, 86, 36, 86, **HIT), hb(1, 9, 14, 0.0, 28.0, 4.6, 7, 90, 34, 76, **HIT)], [sfx(6, 'chips'), fx(8, 'jackChipUp', 0, 24)], landingLag=9, autoCancel=[1, 28])
M['dair'] = mv('air', 46, [hb(0, 14, 16, 0, -1.0, 6.8, 13, 270, 28, 84, hitlag=1.5, **HIT), hb(1, 17, 28, 0, -1.4, 5.8, 9, 285, 26, 68, **HIT)], [ev(2, 'velMul', x=0.6, y=0.3), ev(2, 'gravity', v=0.35), ev(13, 'gravity', v=1), ev(13, 'vel', y=-2.9), sfx(5, 'grow')],
               landMove='dairLand', landingLag=18, airDrift=0.7)
M['dairLand'] = mv('special', 24, [hb(0, 1, 3, 8.0, 2.4, 5.0, 5, 60, 52, 44, **HIT), hb(1, 1, 3, -8.0, 2.4, 5.0, 5, 120, 52, 44, **HIT)], [fx(1, 'jackChipSlam', 0, 0.4)], animAt=1, landKeep=True)

# --- grabs: he never touches them; the cards do ----------------------------------------------------------------------------------------
G = dict(type='grab')
M['grab'] = mv('grab', 34, [hb(0, 7, 9, 11.0, 10.4, 4.4, **G), hb(1, 7, 9, 5.6, 10.0, 4.0, **G)], [fx(5, 'jackSnare', 10, 10)])
M['dashGrab'] = mv('grab', 42, [hb(0, 10, 13, 13.0, 10.0, 4.6, **G), hb(1, 10, 13, 6.6, 10.0, 4.2, **G)], [fx(8, 'jackSnare', 12, 10)], slide=True)
M['pivotGrab'] = mv('grab', 38, [hb(0, 9, 11, 13.0, 10.2, 4.8, **G), hb(1, 9, 11, 6.6, 10.0, 4.4, **G)], [fx(7, 'jackSnare', 12, 10)])
M['pummel'] = mv('pummel', 14, pummel={'frame': 5, 'dmg': 1.2})


def throw(total, frame, dmg, angle, bkb, kbg, hold, events=(), extra=None, **kw):
    x, y = hold[-1][1:3]
    return mv('throw', total, [], events, hold=[dict(f=h[0], x=h[1], y=h[2], vh=h[3] if len(h) > 3 else -0.5) for h in hold],
              throw=dict(frame=frame, dmg=dmg, angle=angle, bkb=bkb, kbg=kbg, releaseX=x, releaseY=y, **(extra or {})), **kw)


# a chip under them, his foot into it, and it goes off as it goes
M['fthrow'] = throw(46, 22, 9, 40, 62, 66, [(1, 11.0, 10.0), (8, 11.0, 11.5), (13, 10.4, 11.5), (17, 11.0, 11.5), (22, 26.0, 11.5)], [fx(6, 'jackChipUnder', 11, 1.4), sfx(16, 'kick'), fx(22, 'jackChipBoom', 26, 4, 1.2)], animAt=16)
M['bthrow'] = throw(50, 28, 10, 136, 62, 72, [(1, 11.0, 10.0), (6, 12.0, 11), (11, 4.0, 15), (16, -12.0, 12), (21, 3.0, 9), (25, 10.0, 12), (28, -13.0, 12)], [sfx(4, 'riffle'), fx(28, 'jackBurst', -13, 12, 1.0)], animAt=28)
M['uthrow'] = throw(50, 28, 8, 90, 70, 64, [(1, 11.0, 10.0), (8, 9.0, 13), (14, 9.0, 21), (24, 9.0, 18.5), (28, 9.0, 24)], [fx(8, 'jackSlotUnder', 9, 0.4), sfx(14, 'lever'), fx(28, 'jackCoinsBoom', 9, 18, 1.2), sfx(28, 'win')], animAt=27)
M['dthrow'] = throw(46, 24, 7, 76, 58, 34, [(1, 11.0, 10.0), (8, 10.0, 20), (14, 10.4, 24), (19, 11.0, 10, 0), (22, 11.0, 2.0, 0), (24, 11.0, 4.0, 0)], [fx(6, 'jackTable', 11, 0.4), sfx(19, 'table'), fx(19, 'jackTableBreak', 11, 6, 1.0)], victimPose='lieFaceDown', animAt=19)

# --- get-ups and the ledge -------------------------------------------------------------------------------------------------------------
M['getupAttack'] = mv('ground', 42, [hb(0, 13, 18, 9.4, 4.0, 5.2, 6.5, 361, 52, 46), hb(1, 13, 18, -9.4, 4.0, 5.2, 6.5, 361, 52, 46)], [fx(13, 'jackScatter', 0, 3)], intangible=[1, 20])
M['getupAttackDown'] = mv('ground', 42, [hb(0, 14, 16, 10.0, 3.6, 4.8, 6.5, 361, 52, 46, **HIT), hb(1, 17, 20, -10.0, 3.6, 4.8, 6.5, 361, 52, 46, **HIT)], intangible=[1, 21])
M['getupAttackTrip'] = mv('ground', 38, [hb(0, 13, 16, 9.8, 3.6, 5.4, 5.5, 361, 50, 42, **BOOM), hb(1, 13, 16, -9.8, 3.6, 5.4, 5.5, 361, 50, 42, **BOOM)], [fx(13, 'jackDicePops', 0, 2)], intangible=[1, 18])
M['ledgeAttack'] = mv('ground', 50, [hb(0, 20, 24, 13.4, 4.4, 5.0, 8.5, 45, 88, 22), hb(1, 20, 24, 7.0, 4.4, 4.8, 8.5, 45, 88, 22)], [fx(20, 'jackCards', 8, 4)], intangible=[1, 23])

# --- neutral special: the dice (Engine/Jackpot.cs says what they do once they've stopped) ------------------------------------------------
M['nspecial'] = mv('special', 44, [], [sfx(3, 'shake'), ev(1, 'fallCap', v=0.6), ev(20, 'dice', x=8.0, y=11.0), sfx(20, 'throw')], airDrift=0.6, landingLag=6, landKeep=True, animAt=20, oneOut='die', maxOut=1)
# --- side special: the next card off the deck ------------------------------------------------------------------------------------------
M['sspecial'] = mv('special', 40, [], [sfx(3, 'riffle'), ev(1, 'fallCap', v=0.6), ev(15, 'deal', x=9.0, y=11.5), sfx(15, 'flick')], airDrift=0.6, landingLag=6, landKeep=True, animAt=15)
# --- up special: the little slot machine pays out under him -----------------------------------------------------------------------------
M['uspecial'] = mv('special', 52, [hb(0, 9, 11, 0, 3.0, 7.6, 6, 88, 74, 40, hitlag=1.0, **BOOM), *loops(1, (13, 17, 21), 1, [(0, 9.0)], 7.0, 1.4, fkb=30, angle=90), hb(6, 25, 27, 0, 12.0, 7.6, 4, 80, 52, 78, group=6)],
                   [ev(1, 'velMul', x=0.3, y=0), ev(1, 'gravity', v=0.05), fx(2, 'jackMiniSlot', 0, 0), sfx(3, 'lever'), ev(9, 'vel', x=0.55, y=3.95), ev(9, 'gravity', v=1), fx(9, 'jackCoinsBoom', 0, 1, 1.0), sfx(9, 'win')], airDrift=0.8, helpless=True, landingLag=20, animAt=9, ledgeGrabFrom=14)
# --- down special: a chair, a lever, and whatever comes up -------------------------------------------------------------------------------
M['dspecial'] = mv('special', 84, [], [fx(5, 'jackSeat', 0, 0), sfx(16, 'lever')], groundOnly=True, animAt=17)
M['slotWin'] = mv('special', 34, [], [sfx(1, 'win'), ev(12, 'junk')], intangible=[1, 16], animAt=12)
M['slotLose'] = mv('special', 30, [], [sfx(1, 'lose')], animAt=10)

# --- Powers and the ultimate -----------------------------------------------------------------------------------------------------------
M['super1'] = mv('special', 112, [], [*STILL, sfx(6, 'riffle'), fx(12, 'jackDeckUp', 0, 12), sfx(28, 'barrage'), ev(88, 'gravity', v=1)], airDrift=0, landingLag=14, intangible=[1, 28], landKeep=True, animAt=30)
M['super2'] = mv('special', 116, [*loops(0, range(20, 74, 6), 0, [(-11.0, 7.0), (0, 9.0), (11.0, 7.0)], 9.0, 1.7, fkb=8, angle=95), hb(40, 84, 88, 0, 9.0, 17.0, 13, 52, 66, 94, hitlag=1.9, group=30, **BOOM), hb(41, 84, 88, 17.0, 8.0, 11.0, 13, 48, 66, 94, hitlag=1.9, group=30, **BOOM), hb(42, 84, 88, -17.0, 8.0, 11.0, 13, 132, 66, 94, hitlag=1.9, group=30, **BOOM)],
                 [*STILL, sfx(8, 'wheelBig'), fx(12, 'jackWheel', 0, 0.4, 1.0), sfx(84, 'boom'), fx(84, 'jackWheelBoom', 0, 6, 1.6), ev(92, 'gravity', v=1)], airDrift=0, landKeep=True, landingLag=14, intangible=[1, 20], animAt=84)
# the golden card: whoever it reaches is dealt into the back room (data/breakers.json: jackpot_casino)
M['breaker'] = mv('special', 66, [hb(i, 15 + 2 * i, 17 + 2 * i, 12.0 + 7.5 * i, 11.0, 7.0, hitlag=1, **G) for i in range(6)], [*STILL, sfx(3, 'riffle'), fx(15, 'jackGold', 10, 11.5), sfx(15, 'goldCard'), ev(34, 'gravity', v=1)],
                  airDrift=0.2, intangible=[1, 15], commandGrab=dict(scare='breakerThrow', pct=0, air=True), landKeep=True, animAt=15)
M['breakerThrow'] = throw(96, 31, 16, 44, 86, 92, [(1, 14.0, 10.0), (28, 14.0, 12.0), (31, 14.0, 13.0)], [ev(3, 'slowmo'), ev(26, 'cutscene'), fx(31, 'jackCoinsBoom', 14, 10, 2.2), sfx(31, 'boom'), fx(36, 'jackShower', 0, 40, 1.0)], extra=dict(killAt=60), animAt=31)

# =====================================================================================================================
# What the machine pays. J1: a broken umbrella, long and pointed, and it blows them away when it opens
# =====================================================================================================================
gust = lambda f, id, x, y: proj(f, id, x, y)
M['jab1J1'] = mv('ground', 19, [hb(0, 5, 6, 15.6, 11.0, 3.4, 3, 361, 14, 16), hb(1, 5, 6, 8.6, 11.0, 3.4, 3, 361, 14, 16)], next='jab2J1', window=[7, 18])
M['jab2J1'] = mv('ground', 20, [hb(0, 5, 6, 15.0, 14.0, 3.6, 3, 361, 14, 16), hb(1, 5, 6, 8.6, 12.4, 3.4, 3, 361, 14, 16)], next='jab3J1', nextHold='jab3J1', window=[8, 19])
M['jab3J1'] = mv('ground', 36, [hb(0, 9, 12, 12.6, 10.6, 6.8, 7, 361, 62, 76, hitlag=1.2, **HIT)], [sfx(9, 'open'), fx(9, 'jackGust', 13, 10.6, 0.7)])
M['dashAttackJ1'] = mv('ground', 42, [hb(0, 8, 18, 16.6, 10.0, 3.8, 10, 42, 58, 68, hitlag=1.2), hb(1, 8, 18, 9.0, 10.0, 4.0, 8.5, 48, 54, 60)], slide=True, traction=0.24)
M['ftiltJ1'] = mv('ground', 30, [hb(0, 9, 11, 19.4, 10.6, 3.6, 9.5, 361, 34, 86, hitlag=1.2), hb(1, 9, 11, 11.4, 10.6, 3.6, 8, 361, 32, 80)])
M['utiltJ1'] = mv('ground', 31, [hb(0, 7, 8, 13.0, 15.0, 4.4, 8, 84, 44, 70), hb(1, 8, 10, 3.0, 25.6, 5.0, 9, 90, 46, 72), hb(2, 10, 11, -10.6, 18.0, 4.2, 8, 98, 44, 70)])
M['dtiltJ1'] = mv('ground', 26, [hb(0, 7, 9, 15.0, 2.0, 3.8, 6, 100, 48, 24), hb(1, 7, 9, 8.4, 2.2, 3.8, 6, 96, 48, 24)], crouch=True)
M['fsmashJ1'] = mv('ground', 52, [hb(0, 16, 19, 15.0, 10.6, 7.4, 15.5, 361, 36, 96, hitlag=1.5, **HIT)], [sfx(16, 'open'), fx(16, 'jackGust', 16, 10.6, 1.2), gust(17, 'gust', 20, 10.6)], charge={'frame': 9, 'max': 60})
M['usmashJ1'] = mv('ground', 48, [hb(0, 13, 17, 0, 24.0, 8.2, 14.5, 90, 38, 100, hitlag=1.5, **HIT)], [sfx(13, 'open'), fx(13, 'jackGustUp', 0, 24, 1.1), gust(14, 'gustUp', 0, 28)], charge={'frame': 8, 'max': 60})
M['dsmashJ1'] = mv('ground', 50, [*loops(0, (9, 13, 17), 0, [(-9.4, 4.0), (9.4, 4.0)], 5.6, 2, fkb=9, angle=100), hb(8, 22, 24, 11.6, 4.6, 6.2, 9.5, 36, 42, 90, hitlag=1.3, group=8), hb(9, 22, 24, -11.6, 4.6, 6.2, 9.5, 144, 42, 90, hitlag=1.3, group=8)], [sfx(8, 'open')], charge={'frame': 6, 'max': 60})
M['nairJ1'] = mv('air', 42, [*loops(0, (6, 11, 16), 0, [(-7.4, 10.0), (7.4, 10.0)], 5.8, 2, fkb=15, angle=75), hb(8, 21, 23, 0, 10.0, 11.0, 6, 361, 44, 86, group=8)], [sfx(5, 'open'), ev(5, 'gravity', v=0.55), ev(25, 'gravity', v=1)], landingLag=9, autoCancel=[1, 34])
M['fairJ1'] = mv('air', 38, [hb(0, 9, 13, 17.4, 9.6, 3.8, 11, 361, 34, 92, hitlag=1.3), hb(1, 9, 13, 9.6, 9.8, 3.8, 9, 361, 32, 86)], [ev(8, 'vel', x=1.35)], landingLag=11, autoCancel=[1, 31])
M['bairJ1'] = mv('air', 40, [hb(0, 10, 13, -13.0, 10.0, 7.0, 12, 144, 38, 94, hitlag=1.3, **HIT)], [sfx(10, 'open'), fx(10, 'jackGust', -14, 10, 1.0), proj(11, 'gust', 18, 10, flip=True)], landingLag=12, autoCancel=[1, 33])
M['uairJ1'] = mv('air', 32, [hb(0, 7, 10, 1.6, 28.4, 4.2, 10.5, 88, 36, 88, hitlag=1.2), hb(1, 7, 10, 1.2, 21.4, 4.0, 8.5, 88, 34, 82)], landingLag=9, autoCancel=[1, 26])
M['dairJ1'] = mv('air', 60, [hb(0, 13, 40, 0, -6.0, 4.0, 12.5, 272, 30, 82, hitlag=1.4), hb(1, 13, 40, 0, 0.6, 3.8, 9, 285, 26, 70)], [ev(1, 'velMul', x=0.4, y=0.2), ev(1, 'gravity', v=0.2), ev(12, 'gravity', v=0), ev(12, 'vel', x=0.5, y=-4.0), ev(12, 'fallCap', v=3)], landMove='spearLand', landingLag=22, airDrift=0.3)
M['spearLand'] = mv('special', 28, [], [fx(1, 'jackDust', 0, 0.4), sfx(1, 'stick')], animAt=1, landKeep=True)

# --- J2: a bin lid. It guards him, or it goes out and comes back ---------------------------------------------------------------------------
M['jab1J2'] = mv('ground', 18, [hb(0, 4, 6, 10.4, 11.0, 4.8, 3, 361, 16, 16, **HIT)], next='jab2J2', window=[7, 17])
M['jab2J2'] = mv('ground', 19, [hb(0, 5, 6, 10.4, 11.0, 4.8, 3, 361, 16, 16, **HIT)], next='jab3J2', nextHold='jab3J2', window=[8, 18])
M['jab3J2'] = mv('ground', 38, [hb(0, 11, 14, 12.0, 10.6, 6.0, 7.5, 361, 62, 78, hitlag=1.3, **HIT)], [sfx(11, 'clang')])
M['dashAttackJ2'] = mv('ground', 44, [hb(0, 7, 13, 9.6, 10.0, 5.6, 11, 46, 60, 72, hitlag=1.3, **HIT), hb(1, 14, 24, 9.0, 9.8, 5.0, 7, 54, 52, 60, **HIT)], slide=True, traction=0.18, armorFrom=5, armorTo=24, armorMax=14)
lid = lambda f, id, x, y: proj(f, id, x, y)
M['ftiltJ2'] = mv('ground', 32, [], [lid(9, 'lidFly', 9, 10.6), sfx(9, 'lidThrow')], animAt=9)
M['utiltJ2'] = mv('ground', 30, [hb(0, 7, 8, 10.0, 12.0, 5.0, 8, 86, 46, 70, **HIT), hb(1, 8, 11, 5.0, 23.0, 5.6, 9, 90, 46, 72, hitlag=1.2, **HIT)], [sfx(8, 'clang')])
M['dtiltJ2'] = mv('ground', 28, [], [lid(8, 'lidRoll', 8, 4.0), sfx(8, 'lidThrow')], crouch=True, animAt=8)
M['fsmashJ2'] = mv('ground', 52, [], [lid(17, 'lidBig', 10, 10.6), sfx(17, 'lidThrow'), fx(17, 'jackBurst', 10, 10.6, 0.7)], charge={'frame': 9, 'max': 60}, animAt=17)
M['usmashJ2'] = mv('ground', 48, [hb(0, 12, 14, 2.0, 18.0, 6.0, 13, 88, 38, 98, hitlag=1.4, **HIT)], [lid(14, 'lidUp', 1, 24), sfx(12, 'lidThrow')], charge={'frame': 7, 'max': 60})
M['dsmashJ2'] = mv('ground', 48, [hb(0, 10, 13, 12.0, 3.6, 5.8, 13, 32, 38, 92, hitlag=1.3, **HIT), hb(1, 13, 17, -12.0, 3.6, 5.8, 13, 148, 38, 92, hitlag=1.3, **HIT)], [sfx(10, 'lidSpin')], charge={'frame': 6, 'max': 60})
M['nairJ2'] = mv('air', 40, [hb(0, 6, 10, 7.6, 9.6, 6.2, 9, 361, 38, 84, **HIT), hb(1, 6, 10, -7.6, 9.6, 6.2, 9, 361, 38, 84, **HIT), hb(2, 11, 22, 7.4, 9.6, 5.4, 6, 361, 32, 70, **HIT), hb(3, 11, 22, -7.4, 9.6, 5.4, 6, 361, 32, 70, **HIT)], [sfx(5, 'lidSpin')], landingLag=9, autoCancel=[1, 32])
M['fairJ2'] = mv('air', 36, [], [lid(9, 'lidDown', 8, 10), sfx(9, 'lidThrow')], landingLag=10, animAt=9, autoCancel=[1, 30])
M['bairJ2'] = mv('air', 38, [], [proj(10, 'lidFly', 8, 10, flip=True), sfx(10, 'lidThrow')], landingLag=10, animAt=10, autoCancel=[1, 32])
M['uairJ2'] = mv('air', 34, [], [lid(8, 'lidUp', 1, 22), sfx(8, 'lidThrow')], landingLag=9, animAt=8, autoCancel=[1, 28])
M['dairJ2'] = mv('air', 60, [hb(0, 12, 40, 0, -0.6, 7.0, 12.5, 272, 28, 82, hitlag=1.4, **HIT)], [ev(1, 'velMul', x=0.5, y=0.3), ev(1, 'gravity', v=0.3), ev(11, 'gravity', v=0), ev(11, 'vel', y=-3.4), ev(11, 'fallCap', v=3)], landMove='lidLand', landingLag=20, airDrift=0.5)
M['lidLand'] = mv('special', 26, [hb(0, 1, 3, 8.4, 2.4, 5.2, 5.5, 60, 54, 44, **HIT), hb(1, 1, 3, -8.4, 2.4, 5.2, 5.5, 120, 54, 44, **HIT)], [fx(1, 'jackChipSlam', 0, 0.4), sfx(1, 'clang')], animAt=1, landKeep=True)

# --- J3: a full rubbish bag. Slow round, and nobody stays standing ----------------------------------------------------------------------------
M['jab1J3'] = mv('ground', 24, [hb(0, 7, 9, 12.4, 9.8, 5.6, 4.4, 361, 18, 18, **HIT), hb(1, 7, 9, 6.0, 10.0, 4.4, 4.4, 361, 18, 18, **HIT)], next='jab2J3', window=[10, 23])
M['jab2J3'] = mv('ground', 26, [hb(0, 7, 9, 12.4, 10.2, 5.6, 4.4, 361, 18, 18, **HIT), hb(1, 7, 9, 6.0, 10.2, 4.4, 4.4, 361, 18, 18, **HIT)], next='jab3J3', nextHold='jab3J3', window=[10, 25])
M['jab3J3'] = mv('ground', 46, [hb(0, 14, 16, 12.6, 5.6, 6.6, 9.5, 66, 62, 74, hitlag=1.5, **HIT)], [sfx(14, 'bagSlam'), fx(14, 'jackLitter', 13, 2, 0.8)])
M['dashAttackJ3'] = mv('ground', 48, [hb(0, 11, 15, 12.4, 8.0, 6.6, 13, 50, 62, 76, hitlag=1.4, **HIT), hb(1, 16, 20, 6.0, 15.0, 5.6, 9, 70, 54, 62, **HIT)], [sfx(10, 'bagSwing')], slide=True, traction=0.24)
M['ftiltJ3'] = mv('ground', 40, [hb(0, 12, 14, 14.6, 9.6, 6.2, 13, 361, 36, 90, hitlag=1.4, **HIT), hb(1, 12, 14, 7.0, 10.0, 5.0, 11.5, 361, 34, 86, **HIT)], [sfx(11, 'bagSwing')])
M['utiltJ3'] = mv('ground', 38, [hb(0, 10, 11, 12.0, 10.0, 5.8, 11, 84, 48, 74, hitlag=1.3, **HIT), hb(1, 11, 14, 3.0, 24.0, 6.4, 12, 90, 50, 76, hitlag=1.3, **HIT)], [sfx(9, 'bagSwing')])
M['dtiltJ3'] = mv('ground', 34, [hb(0, 9, 12, 13.2, 3.4, 5.4, 9, 74, 56, 42, **HIT), hb(1, 9, 12, 6.4, 3.2, 4.6, 9, 74, 56, 42, **HIT)], [sfx(8, 'bagSwing')], crouch=True)
M['fsmashJ3'] = mv('ground', 66, [hb(0, 24, 27, 15.6, 9.4, 7.6, 21, 361, 36, 100, hitlag=1.8, **HIT), hb(1, 24, 27, 7.0, 10.0, 5.6, 18, 361, 34, 96, hitlag=1.6, **HIT)], [sfx(22, 'bagSwing'), fx(24, 'jackLitter', 16, 8, 1.2)], charge={'frame': 12, 'max': 60})
M['usmashJ3'] = mv('ground', 58, [hb(0, 14, 16, 10.0, 9.0, 6.4, 4, 100, 0, 0, fkb=40, hitlag=0.7, **HIT), hb(1, 20, 24, 0.0, 26.0, 8.0, 15, 90, 40, 100, hitlag=1.6, group=1, **HIT)], [sfx(13, 'bagSwing'), fx(20, 'jackLitter', 0, 26, 1.0)], charge={'frame': 9, 'max': 60})
M['dsmashJ3'] = mv('ground', 56, [hb(0, 13, 16, 13.6, 4.0, 6.4, 15.5, 34, 40, 92, hitlag=1.5, **HIT), hb(1, 17, 20, -13.6, 4.0, 6.4, 15.5, 146, 40, 92, hitlag=1.5, **HIT)], [sfx(12, 'bagSwing')], charge={'frame': 7, 'max': 60})
M['nairJ3'] = mv('air', 48, [hb(0, 9, 13, 9.6, 9.6, 6.8, 11.5, 361, 38, 86, hitlag=1.2, **HIT), hb(1, 13, 18, -9.6, 9.6, 6.8, 11.5, 361, 38, 86, hitlag=1.2, **HIT), hb(2, 19, 24, 9.0, 9.6, 6.0, 8, 361, 32, 74, **HIT)], [sfx(8, 'bagSwing')], landingLag=13, autoCancel=[1, 38])
M['fairJ3'] = mv('air', 50, [hb(0, 15, 16, 10.0, 19.0, 6.2, 13, 361, 34, 92, hitlag=1.4, **HIT), hb(1, 16, 18, 14.0, 9.0, 6.8, 15, 330, 32, 90, hitlag=1.6, **HIT)], [sfx(14, 'bagSwing')], landingLag=17, autoCancel=[1, 41])
M['bairJ3'] = mv('air', 46, [hb(0, 13, 16, -13.0, 10.0, 6.8, 15, 142, 36, 96, hitlag=1.5, **HIT), hb(1, 13, 16, -6.0, 10.0, 5.0, 13, 142, 34, 92, **HIT)], [sfx(12, 'bagSwing')], landingLag=14, autoCancel=[1, 38])
M['uairJ3'] = mv('air', 42, [hb(0, 10, 11, 9.4, 16.0, 6.0, 11.5, 80, 36, 88, hitlag=1.3, **HIT), hb(1, 11, 14, 0.0, 25.4, 6.8, 13, 90, 38, 90, hitlag=1.4, **HIT)], [sfx(9, 'bagSwing')], landingLag=12, autoCancel=[1, 34])
M['dairJ3'] = mv('air', 54, [hb(0, 17, 20, 3.0, -2.0, 7.4, 16, 270, 30, 86, hitlag=1.8, **HIT)], [ev(2, 'velMul', x=0.6, y=0.3), ev(2, 'gravity', v=0.4), ev(17, 'gravity', v=1), ev(17, 'vel', y=-2.2), sfx(16, 'bagSwing')], landingLag=20, autoCancel=[1, 46], airDrift=0.7)

# --- emotes -----------------------------------------------------------------------------------------------------------------------------
M['tauntUp'] = mv('ground', 128, [], [sfx(20, 'riffle')])
M['tauntDown'] = mv('ground', 118, [], [sfx(30, 'chips')])
M['tauntSide'] = mv('ground', 124, [], [sfx(26, 'flick')])
M['tauntLeft'] = mv('ground', 124, [], [sfx(24, 'coins')])

for name, m in M.items():
    m['anim'] = name

GOLD = 0xFFD34A
shot = lambda **k: dict(dict(life=60, gravity=0, color=GOLD), **k)
blast = lambda r, **k: shot(speed=0, life=5, r=r, visual='none', pierce=True, reflect=False, hitbox=pb(r, **{**dict(type='explosion'), **k}))
LID = dict(visual='jackpot_lid', color=0xC9CED6, pierce=True, reflect=False)
P = {
    'die': shot(speed=1.55, vy=1.15, gravity=0.13, r=2.2, life=150, visual='jackpot_die', sits=True, rolls=True, friction=0.045, pierce=True, hitFrames=46, reflect=False, hitbox=pb(3.4, dmg=2.5, angle=70, fkb=22, hitlag=0.4, type='hit')),
    'diceBoom': blast(12.5, dmg=9.5, angle=62, bkb=56, kbg=66, hitlag=1.2) | dict(explode=12.5, spawnY=3),
    'looseCard': shot(speed=1.25, vy=0.25, r=2.4, life=100, visual='jackpot_card', homing=2.6, burst='cardPop', fuse=True, hitbox=pb(3.0, dmg=1, angle=70, fkb=8, hitlag=0.3)),
    'cardPop': blast(8.5, dmg=7, angle=64, bkb=48, kbg=62, hitlag=1.0) | dict(explode=8.5),
    'bigDie': dict(blast(17.0, dmg=17, angle=58, bkb=62, kbg=84, hitlag=1.8), visual='jackpot_bigdie', life=34, hitFrames=8, spawnY=8, explode=17.0),
    'dealtCard': shot(speed=4.1, r=2.2, life=34, visual='jackpot_card', burst='cardBlast', hitbox=pb(3.0, dmg=2, angle=361, fkb=6, hitlag=0.4)),
    'cardBlast': blast(8.0, dmg=8, angle=48, bkb=44, kbg=70, hitlag=1.1) | dict(explode=8.0),
    'joker': shot(speed=4.1, r=2.4, life=34, visual='jackpot_joker', hitbox=pb(3.4, dmg=11, angle=48, bkb=60, kbg=76, hitlag=1.0, hold=52, type='grab') | dict(type='hit')),
    'deckCard': shot(speed=3.7, r=1.8, life=46, visual='jackpot_deckcard', homing=1.6, hitbox=pb(2.8, dmg=0.7, angle=70, fkb=6, hitlag=0.2)),
    'deckLast': shot(speed=3.7, r=2.2, life=46, visual='jackpot_deckcard', homing=4.0, burst='cardBang', hitbox=pb(3.0, dmg=1, angle=60, fkb=6, hitlag=0.3)),
    'cardBang': blast(9.0, dmg=5.5, angle=46, bkb=58, kbg=88, hitlag=1.5) | dict(explode=9.0),
    'gust': shot(speed=3.0, r=5.0, life=12, visual='jackpot_gust', pierce=True, reflect=False, hitbox=pb(6.0, dmg=5, angle=361, bkb=46, kbg=60, hitlag=0.7, type='hit')),
    'gustUp': shot(speed=0.001, vy=2.6, r=5.0, life=10, visual='jackpot_gust', pierce=True, reflect=False, hitbox=pb(6.4, dmg=5, angle=90, bkb=46, kbg=60, hitlag=0.7, type='hit')),
    'lidFly': dict(shot(speed=3.5, r=3.4, life=90, returnAt=13, returnSpeed=3.8, hitbox=pb(4.0, dmg=6.5, angle=50, bkb=42, kbg=54, hitlag=0.8, type='hit')), **LID),
    'lidBig': dict(shot(speed=4.6, r=4.0, life=110, returnAt=19, returnSpeed=4.6, returnAfterHit=3, hitbox=pb(4.8, dmg=14, angle=40, bkb=38, kbg=92, hitlag=1.4, type='hit')), **LID),
    'lidUp': dict(shot(speed=0.001, vy=3.4, r=3.4, life=90, returnAt=10, returnSpeed=3.8, hitbox=pb(4.4, dmg=8, angle=88, bkb=42, kbg=74, hitlag=0.9, type='hit')), **LID),
    'lidDown': dict(shot(speed=2.9, vy=-1.7, r=3.4, life=90, returnAt=11, returnSpeed=3.8, hitbox=pb(4.2, dmg=8, angle=361, bkb=38, kbg=74, hitlag=0.9, type='hit')), **LID),
    'lidRoll': dict(shot(speed=2.5, r=3.6, life=90, returnAt=18, returnSpeed=3.4, hitbox=pb(4.0, dmg=6, angle=80, bkb=52, kbg=28, hitlag=0.8, type='hit')), **LID),
}
JUNKED = ('jab1', 'dashAttack', 'ftilt', 'utilt', 'dtilt', 'fsmash', 'usmash', 'dsmash', 'nair', 'fair', 'bair', 'uair', 'dair')
GEAR = {m: [[f'junk:{n}', f'{m}J{n}'] for n in (1, 2, 3)] for m in JUNKED}
GEAR.update({f'jab{i}J{n}': [['junk:0', f'jab{i}']] for i in (2, 3) for n in (1, 2, 3)})          # (worn out half way through a string)

jackpot = dict(
    id='jackpot', name='Jackpot', description='A raccoon in a stolen top hat. Fights with cards, dice and whatever the slot machine pays.',
    weight=87, walkSpeed=0.74, walkAccel=0.10, initialDash=2.02, dashFrames=11, runSpeed=1.88, runAccel=0.11, traction=0.105, ground=dict(brake=2.0, dashRise=2, runTurn=6),
    airSpeed=1.16, airAccelBase=0.013, airAccelAdd=0.058, airFriction=0.012, gravity=0.093, maxFall=1.60, fastFall=2.58, fullHop=2.40, shortHop=1.50, doubleJump=2.30, doubleJumps=1,
    jumpHSpeed=0.96, jumpMomentum=0.78, height=H, ecb=dict(w=7.0, h=15.0),
    hurtboxes=[dict(x1=0, y1=3.4, x2=0, y2=9.6, r=3.5), dict(x1=0.4, y1=11.0, x2=0.8, y2=15.4, r=4.2)],
    ledgeHang=dict(x=5.2, y=17.6), shieldY=9.4, shieldR=12.4, crawlSpeed=0.40, crawlLow=0.62,
    model=dict(profile='jackpot', color=0x1F7A46, accent=GOLD, scale=1),
    jackpot=dict(
        dice=dict(shot='die', boom='diceBoom', card='looseCard', big='bigDie', roll=48, fizz=16, pop=10, fuse=22, apart=0.62),
        deck=dict(card='dealtCard', joker='joker', low=0.8, high=1.35),
        slot=dict(move='dspecial', win='slotWin', lose='slotLose', pull=18, stop=62, hits=5),
        umbrella=dict(frames=120, fall=0.26, drift=1.0),
        barrage=dict(move='super1', shot='deckCard', end='deckLast', **{'from': 30}, count=52, last=4, ring=15.0, spread=16),
        wheel=dict(move='super2', **{'from': 16}, to=84, reach=48, high=30, pull=0.85),
        junkShots=['gust', 'gustUp', 'lidFly', 'lidBig', 'lidUp', 'lidDown', 'lidRoll']),
    gearMoves=GEAR,
    breaker=dict(name='JACKPOT', pose={'move': 'tauntLeft', 'from': 56, 'to': 84}, move='breaker', reach=52, scene='jackpot_casino', sceneFrames=480, sceneHits=[dict(f=f, dmg=d) for f, d in ((84, 2), (176, 2), (300, 2), (372, 5), (384, 4), (398, 4))]),
    supers=dict(super1='super1', super2='super2', names=['52 PICKUP', 'HIGH ROLLER', 'JACKPOT']),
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


MOVES = M
if __name__ == '__main__':
    with open(OUT, 'w', encoding='utf-8', newline='\n') as f:
        json.dump(jackpot, f, indent=1)
    print('wrote', os.path.normpath(OUT), len(M), 'moves')
