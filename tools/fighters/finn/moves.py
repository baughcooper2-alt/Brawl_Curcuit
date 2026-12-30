"""Finn's movelist: writes data/characters/finn.json, and gives the clips (acts.py) the frames they must land on.
Distances are in game units (19 to the metre: his nose is 10.8 ahead of his middle, his back 13.5 up, the tips of his tail 19), times in
frames at 60 a second. What each move is, in the owner's words: docs/finn-moveset.md. The rules of his own (puddles, inhaling, the wave, the
whirlpool, people in his mouth): Engine/Finn.cs.  python moves.py"""
import json
import os

ROOT = os.path.join(os.path.dirname(os.path.abspath(__file__)), '../../..')
OUT = os.path.join(ROOT, 'BrawlCircuit/Assets/StreamingAssets/data/characters/finn.json')
H = 19.0


def hb(i, start, end, x, y, r, dmg=0, angle=0, bkb=0, kbg=0, fkb=0, hitlag=1.0, type='hit', group=0, **kw):
    return dict(id=i, start=start, end=end, x=x, y=y, r=r, dmg=dmg, angle=angle, bkb=bkb, kbg=kbg, fkb=fkb, hitlag=hitlag, sdi=1, shieldDmg=0, group=group, rehit=0, type=type, **kw)


def pb(r, **kw):
    return hb(0, 0, 0, 0, 0, r, **{'type': 'hit', **kw})


def ev(f, t, **kw):
    return dict(f=f, t=t, **kw)


def fx(f, id, x=0.0, y=0.4, v=1.0):
    return ev(f, 'fx', id=id, x=x, y=y, v=v)


def sfx(f, id):
    return ev(f, 'sfx', id='finn/' + id)


def wet(f, x=0.0, w=7.0, life=300):
    """A puddle of his on the floor under (x ahead), w to each side."""
    return ev(f, 'puddle', x=x, v=w, dur=life)


def mv(kind, total, hits=(), events=(), **kw):
    m = dict(kind=kind, total=total, **kw)
    if events:
        m['events'] = list(events)
    m['hitboxes'] = list(hits)
    return m


BITE = dict(type='slash')
STILL = [ev(1, 'vel', x=0, y=0), ev(1, 'gravity', v=0)]
M = {}

# --- on the ground: his forehead, his jaws, his tail and water, never a paw ------------------------------------------------------------
M['jab1'] = mv('ground', 22, [hb(0, 5, 6, 12.4, 8.6, 4.4, 3.2, 361, 16, 20), hb(1, 5, 6, 6.4, 8.6, 4.6, 3.2, 361, 16, 20)], [sfx(3, 'huff')], nextHold='rapidJab', next='rapidJab', window=[8, 21])
# quick pecks with his forehead for as long as it's held, then out he shoots and bites
M['rapidJab'] = mv('ground', 48, [hb(0, 3, 4, 12.4, 8.8, 4.8, 1.0, 361, 8, 10, hitlag=0.6), hb(1, 9, 10, 12.4, 8.0, 4.8, 1.0, 361, 8, 10, hitlag=0.6, group=1),
                                  hb(2, 24, 26, 14.4, 9.0, 5.8, 5.0, 42, 62, 96, hitlag=1.4, group=2, **BITE), hb(3, 24, 26, 7.0, 9.0, 5.0, 5.0, 42, 62, 96, hitlag=1.4, group=2, **BITE)],
                   [sfx(2, 'peck'), sfx(8, 'peck'), ev(22, 'vel', x=1.9), sfx(23, 'chomp')], holdLoop={'from': 1, 'to': 12, 'max': 90}, animThen={'anim': 'rapidJabFinisher', 'from': 13})
M['dashAttack'] = mv('ground', 54, [hb(0, 9, 15, 7.6, 5.0, 6.4, 12, 58, 62, 74, hitlag=1.2), hb(1, 9, 15, 0.0, 4.6, 5.6, 11, 58, 60, 72, hitlag=1.2), hb(2, 16, 32, 6.6, 4.6, 5.6, 7, 66, 50, 54)],
                     [ev(3, 'vel', x=2.3), sfx(4, 'huff'), fx(9, 'finSplash', 6, 0.4, 1.0), sfx(9, 'slide'), ev(10, 'vel', x=2.7), wet(16, -5, 7)], slide=True, traction=0.55)
M['ftilt'] = mv('ground', 36, [hb(0, 11, 13, 14.4, 6.4, 5.4, 11, 361, 34, 88, hitlag=1.2), hb(1, 11, 13, 7.6, 6.4, 5.0, 9.5, 361, 32, 82)], [sfx(9, 'tail')])
M['utilt'] = mv('ground', 34, [hb(0, 7, 8, 10.0, 11.0, 5.0, 8, 84, 46, 70), hb(1, 8, 11, 5.6, 19.6, 6.0, 9.5, 88, 48, 74, hitlag=1.1), hb(2, 10, 12, 0.0, 21.0, 5.0, 8, 94, 46, 70)], [sfx(6, 'huff')])
M['dtilt'] = mv('ground', 30, [hb(0, 8, 10, 13.0, 2.8, 3.8, 6.5, 76, 48, 40), hb(1, 9, 12, 19.0, 2.4, 3.6, 6.0, 72, 46, 40), hb(2, 10, 13, 24.6, 2.2, 3.4, 5.0, 66, 42, 38)],
                [fx(8, 'finSquirt', 12, 3.0, 1.0), sfx(8, 'squirt'), wet(12, 19, 6.5, 260)])

# --- smashes ---------------------------------------------------------------------------------------------------------------------------
M['fsmash'] = mv('ground', 62, [hb(0, 22, 25, 14.6, 9.2, 6.2, 17, 361, 34, 98, hitlag=1.5), hb(1, 23, 27, 23.6, 9.2, 6.2, 15, 361, 34, 94, hitlag=1.3), hb(2, 25, 29, 32.4, 8.6, 5.6, 12, 361, 32, 86), hb(3, 22, 25, 6.4, 8.6, 5.4, 16, 361, 34, 94)],
                 [sfx(2, 'fill'), fx(22, 'finBlast', 12, 9.2, 1.0), sfx(22, 'blast'), wet(28, 30, 8)], charge={'frame': 13, 'max': 60})
M['usmash'] = mv('ground', 60, [hb(0, 20, 22, 9.0, 13.6, 5.2, 5, 100, 0, 0, fkb=62, hitlag=0.6), hb(1, 20, 22, -9.0, 13.6, 5.2, 5, 80, 0, 0, fkb=62, hitlag=0.6),
                                hb(2, 24, 28, 0.0, 27.0, 7.8, 13, 90, 36, 98, hitlag=1.5, group=1), hb(3, 24, 27, 0.0, 17.0, 5.6, 11, 90, 36, 92, hitlag=1.3, group=1)],
                 [sfx(2, 'charge'), fx(20, 'finTwin', 0, 10, 1.0), sfx(20, 'blast')], charge={'frame': 11, 'max': 60}, animAt=20)
M['dsmash'] = mv('ground', 58, [hb(0, 14, 16, 12.6, 4.0, 5.8, 14, 32, 38, 90, hitlag=1.4), hb(1, 17, 19, -12.6, 4.0, 5.8, 14, 148, 38, 90, hitlag=1.4), hb(2, 20, 22, 12.6, 4.0, 5.4, 12, 32, 36, 86, hitlag=1.2),
                                hb(3, 23, 25, -12.6, 4.0, 5.4, 12, 148, 36, 86, hitlag=1.2), hb(4, 14, 25, 0, 4.6, 6.0, 11, 60, 36, 80)],
                 [sfx(3, 'flop'), sfx(12, 'spin'), fx(14, 'finRing', 0, 3, 1.0)], charge={'frame': 8, 'max': 60})

# --- in the air ------------------------------------------------------------------------------------------------------------------------
M['nair'] = mv('air', 46, [hb(0, 10, 13, 0, 8.0, 13.0, 11, 361, 38, 84, hitlag=1.2), hb(1, 14, 19, 0, 8.0, 14.6, 7, 361, 32, 66)], [sfx(3, 'fill'), fx(10, 'finBurst', 0, 8, 1.0), sfx(10, 'burst')], landingLag=10, autoCancel=[1, 36])
M['fair'] = mv('air', 42, [hb(0, 12, 14, 13.4, 9.2, 6.0, 13.5, 40, 34, 94, hitlag=1.4, **BITE), hb(1, 12, 14, 6.6, 9.0, 5.0, 12, 40, 32, 90, **BITE)], [ev(10, 'accel', x=0.55, v=1.7), sfx(11, 'chomp')], landingLag=12, autoCancel=[1, 33])
M['bair'] = mv('air', 44, [hb(0, 14, 17, -13.6, 9.6, 6.4, 15, 142, 36, 97, hitlag=1.5), hb(1, 14, 17, -7.0, 9.0, 5.0, 12, 142, 32, 90, hitlag=1.2)], [sfx(12, 'tail')], landingLag=14, autoCancel=[1, 36])
M['uair'] = mv('air', 44, [hb(0, 10, 13, 4.0, 19.0, 5.4, 11, 86, 38, 110, hitlag=1.2), hb(1, 11, 16, 4.0, 27.0, 5.2, 10, 88, 38, 105), hb(2, 13, 19, 4.0, 34.0, 4.6, 7, 90, 34, 95)],
               [fx(10, 'finJetUp', 4, 16, 1.0), sfx(10, 'squirt'), ev(10, 'velMul', y=0.6)], landingLag=12, autoCancel=[1, 36])
M['dair'] = mv('air', 52, [hb(0, 17, 19, 1.0, -4.6, 6.0, 14, 272, 28, 92, hitlag=1.6), hb(1, 17, 21, 0.0, 2.0, 6.0, 12, 60, 36, 84, hitlag=1.2)], [ev(3, 'fallCap', v=0.6), sfx(6, 'huff'), sfx(16, 'tail'), ev(22, 'fallCap', v=1)], landingLag=18, autoCancel=[1, 40])

# --- into his mouth ---------------------------------------------------------------------------------------------------------------------
G = dict(type='grab')
M['grab'] = mv('grab', 38, [hb(0, 8, 10, 12.4, 8.6, 5.0, **G), hb(1, 8, 10, 6.0, 8.6, 4.6, **G)], [sfx(8, 'chomp')])
M['dashGrab'] = mv('grab', 48, [hb(0, 11, 15, 12.8, 8.0, 5.6, **G), hb(1, 11, 15, 6.0, 8.0, 5.0, **G)], [ev(7, 'vel', x=2.3), sfx(11, 'chomp')], slide=True)
M['pivotGrab'] = mv('grab', 42, [hb(0, 10, 12, 14.0, 8.6, 5.2, **G), hb(1, 10, 12, 7.0, 8.6, 4.8, **G)], [sfx(10, 'chomp')])
M['pummel'] = mv('pummel', 21, events=[sfx(2, 'shake'), sfx(8, 'shake'), sfx(14, 'shake')], pummel={'frame': 4, 'dmg': 2.1})
MOUTH = (1, 9.0, 6.4, -0.5)


def throw(total, frame, dmg, angle, bkb, kbg, hold, events=(), extra=None, hide=None, **kw):
    x, y = hold[-1][1:3]
    if hide:
        kw['victimHide'] = [0, hide]
    return mv('throw', total, [], events, hold=[dict(f=h[0], x=h[1], y=h[2], vh=h[3] if len(h) > 3 else -0.5) for h in hold],
              throw=dict(frame=frame, dmg=dmg, angle=angle, bkb=bkb, kbg=kbg, releaseX=x, releaseY=y, **(extra or {})), **kw)


M['fthrow'] = throw(58, 38, 10, 38, 60, 70, [MOUTH, (22, 11.0, 7.4), (25, 16.0, 8.4), (31, 24.0, 9.4), (38, 29.0, 9.0)], [sfx(4, 'fill'), sfx(22, 'spit'), fx(38, 'finPop', 29, 11, 1.4), sfx(38, 'pop')], hide=21, animAt=22)
M['bthrow'] = throw(62, 36, 12, 140, 62, 76, [MOUTH, (13, 7.0, 13.0), (17, 2.0, 21.0), (24, -6.0, 24.0), (30, -11.0, 17.0), (36, -14.0, 7.0)], [sfx(13, 'spit'), sfx(34, 'tail')], hide=12, animAt=36)
M['uthrow'] = throw(60, 36, 11, 90, 62, 82, [MOUTH, (20, 6.0, 17.0), (27, 4.0, 25.0), (36, 3.0, 33.0)], [sfx(6, 'fill'), fx(20, 'finFountain', 5, 17, 1.0), sfx(20, 'geyser')], hide=19, animAt=20)
M['dthrow'] = throw(66, 37, 9, 80, 74, 44, [MOUTH, (10, 12.0, 4.0), (14, 8.0, 1.0, -1), (22, 3.0, 0.4, -1), (37, 2.0, 0.4, -1)], [sfx(10, 'spit'), sfx(18, 'huff'), fx(37, 'finSplash', 0, 0.4, 1.4), sfx(37, 'slam')], hide=9, animAt=37)

# --- getting up and the ledge -----------------------------------------------------------------------------------------------------------
M['getupAttack'] = mv('ground', 48, [hb(0, 15, 18, 11.6, 4.0, 5.6, 8, 361, 54, 48), hb(1, 19, 22, -11.6, 4.0, 5.6, 8, 361, 54, 48)], [sfx(12, 'spin')], intangible=[1, 22])
M['getupAttackDown'] = mv('ground', 46, [hb(0, 14, 18, 11.0, 4.4, 5.6, 8, 361, 54, 48), hb(1, 14, 18, -11.0, 4.4, 5.6, 8, 361, 54, 48)], [fx(14, 'finBurst', 0, 5, 0.7), sfx(14, 'burst')], intangible=[1, 20])
M['getupAttackTrip'] = mv('ground', 40, [hb(0, 14, 17, 12.4, 5.6, 5.6, 7, 361, 54, 46), hb(1, 15, 18, 19.0, 5.6, 5.0, 6, 361, 50, 44)], [sfx(4, 'sniff'), fx(14, 'finSneeze', 11, 7, 1.0), sfx(14, 'sneeze')], intangible=[1, 18])
M['ledgeAttack'] = mv('ground', 56, [hb(0, 25, 29, 14.0, 5.4, 5.6, 10, 45, 88, 24), hb(1, 25, 29, 7.0, 5.4, 5.2, 10, 45, 88, 24)], [sfx(24, 'slide')], intangible=[1, 28])

# --- neutral special: breathe a shot in, keep it, spit it back as water --------------------------------------------------------------------
M['nspecial'] = mv('special', 60, [], [ev(1, 'fallCap', v=0.6), sfx(4, 'inhale'), fx(6, 'finInhale', 12, 8, 1.0)], airDrift=0.4, landingLag=8, animAt=8, landKeep=True)
M['gulp'] = mv('special', 26, [], [ev(1, 'fallCap', v=0.7), sfx(1, 'gulp')], airDrift=0.5, landingLag=8, animAt=3, landKeep=True)
M['squirt'] = mv('special', 30, [], [ev(1, 'fallCap', v=0.7), ev(6, 'proj', id='drop', x=11, y=8.4), fx(6, 'finSpit', 11, 8.4, 0.6), sfx(6, 'squirt')], airDrift=0.5, landingLag=8, landKeep=True)
M['spit'] = mv('special', 42, [], [ev(1, 'fallCap', v=0.6), sfx(2, 'fill'), fx(13, 'finSpit', 12, 8.6, 1.4), sfx(13, 'blast'), ev(14, 'accel', x=-0.7, v=1.2)], airDrift=0.3, landingLag=12, animAt=13, landKeep=True)

# --- side special: a wave under his belly ---------------------------------------------------------------------------------------------------
M['sspecial'] = mv('special', 30, [], [ev(1, 'fallCap', v=0.6), sfx(3, 'huff'), fx(10, 'finSplash', 0, 0.4, 1.2), sfx(9, 'wave')], airDrift=0.2, landingLag=10, oncePerAir=True, animAt=12, landKeep=True)
M['waveRide'] = mv('special', 40, [hb(0, 1, 40, 7.6, 6.0, 6.8, 9, 58, 56, 60, hitlag=1.0), hb(1, 1, 40, -2.0, 4.4, 5.8, 7, 64, 50, 54)], airDrift=0, landingLag=0, landKeep=True, animAt=2)
M['waveOut'] = mv('special', 36, [], [ev(1, 'gravity', v=1), sfx(1, 'jump')], airDrift=0.95, landingLag=8, ledgeGrabFrom=6, animAt=4)

# --- up special: up on his own jet -----------------------------------------------------------------------------------------------------------
M['uspecial'] = mv('special', 64, [hb(i, 12 + 5 * i, 14 + 5 * i, 0, -2.0, 6.2, 1.6, 80, 0, 0, fkb=44, hitlag=0.4, group=i) for i in range(4)] + [hb(4, 13, 22, 1.0, 14.0, 6.6, 7, 80, 56, 70, group=9)],
                   [ev(1, 'velMul', x=0.3, y=0.1), ev(1, 'gravity', v=0.2), sfx(2, 'fill'), wet(12, 0, 8), fx(12, 'finSplash', 0, 0.4, 1.2), sfx(12, 'geyser'), ev(12, 'vel', y=3.05), ev(12, 'gravity', v=0.62), ev(40, 'gravity', v=1)],
                   airDrift=0.85, helpless=True, landingLag=18, ledgeGrabFrom=16, animAt=12)

# --- down special: belly first ---------------------------------------------------------------------------------------------------------------
M['dspecial'] = mv('special', 90, [hb(0, 17, 90, 0, 1.8, 7.6, 10, 280, 30, 76, hitlag=1.3)],
                   [ev(1, 'velMul', x=0.5, y=0.2), ev(4, 'vel', y=1.75), ev(4, 'gravity', v=0.9), sfx(4, 'huff'), ev(16, 'vel', x=0, y=-3.3), ev(16, 'gravity', v=0), ev(16, 'fallCap', v=1.9)], landMove='bellySlam', airDrift=0.45, animAt=16)
M['bellySlam'] = mv('special', 34, [hb(0, 1, 3, 0, 3.0, 10.0, 13, 80, 62, 72, hitlag=1.5), hb(1, 2, 6, 14.0, 4.4, 6.4, 7, 60, 52, 50), hb(2, 2, 6, -14.0, 4.4, 6.4, 7, 120, 52, 50)],
                    [ev(1, 'gravity', v=1), fx(1, 'finSlam', 0, 0.4, 1.3), sfx(1, 'slam'), wet(1, 0, 13, 420)], animAt=1, landKeep=True)

# --- Powers -----------------------------------------------------------------------------------------------------------------------------------
M['super1'] = mv('special', 84, [], [*STILL, sfx(3, 'inhale'), ev(28, 'proj', id='bubbleLow', x=13, y=6), fx(28, 'finSpit', 12, 6, 1.2), sfx(28, 'bubble'), ev(38, 'proj', id='bubbleHop', x=13, y=9), fx(38, 'finSpit', 12, 9, 1.2), sfx(38, 'bubble'),
                                     ev(48, 'proj', id='bubbleHigh', x=11, y=14), fx(48, 'finSpit', 10, 14, 1.2), sfx(48, 'bubble'), ev(56, 'gravity', v=1)], airDrift=0, landingLag=14, intangible=[1, 28], landKeep=True, animAt=28)
M['super2'] = mv('special', 150, [hb(i, 20 + 9 * i, 22 + 9 * i, 0, 7.0, 13.0 + 0.6 * i, 1.3, 90, 0, 0, fkb=20, hitlag=0.3, group=i) for i in range(9)],
                 [*STILL, sfx(4, 'giggle'), fx(14, 'finWhirl', 0, 0.4, 1.0), sfx(14, 'whirl'), ev(100, 'gravity', v=1), ev(100, 'vel', x=0, y=3.1), sfx(100, 'jump'), ev(116, 'proj', id='whirlBlast', x=0, y=0), sfx(116, 'erupt'), ev(116, 'velMul', y=0.4)],
                 airDrift=0.3, landingLag=14, intangible=[1, 118], landKeep=True, animAt=14)
# Deep Sea Rampage: a tidal wave takes them out to sea with him (the cutscene: data/breakers.json, finn_sea) and the geyser throws them back
M['breaker'] = mv('special', 70, [hb(0, 16, 26, 10.0, 10.0, 10.0, hitlag=1, **G), hb(1, 20, 32, 24.0, 12.0, 12.0, hitlag=1, **G), hb(2, 26, 38, 40.0, 12.0, 12.0, hitlag=1, **G), hb(3, 32, 44, 55.0, 11.0, 11.0, hitlag=1, **G)],
                  [ev(1, 'vel', x=0, y=0), ev(1, 'gravity', v=0.3), sfx(2, 'fill'), ev(14, 'vel', x=1.2), fx(15, 'finSurge', 8, 0.4, 1.0), sfx(15, 'tide'), ev(32, 'velMul', x=0.3), ev(32, 'gravity', v=1)],
                  airDrift=0.2, slide=True, traction=0.3, intangible=[1, 15], commandGrab=dict(scare='breakerThrow', pct=0, air=True), landKeep=True)
M['breakerThrow'] = throw(96, 32, 16, 80, 84, 90, [(1, 12.0, 8.0), (10, 8.0, 9.0), (20, 4.0, 6.0), (28, 0, 2.0), (32, 3.0, 18.0)], [ev(3, 'slowmo'), sfx(6, 'tide'), ev(26, 'cutscene'), fx(31, 'finGeyser', 0, 0.4, 3.0), sfx(32, 'geyser'), sfx(32, 'erupt'), fx(58, 'finSplash', 0, 0.4, 1.6), sfx(58, 'slam'), sfx(66, 'giggle')],
                          extra=dict(killAt=60), hidden=[20, 32], animAt=14)

# --- emotes ---------------------------------------------------------------------------------------------------------------------------------
M['tauntUp'] = mv('ground', 170, [], [sfx(14, 'blow'), fx(14, 'finTauntBubble', 8, 14, 1.0), sfx(52, 'jump'), sfx(84, 'jump'), sfx(116, 'jump'), sfx(126, 'pop'), sfx(134, 'giggle')])
M['tauntDown'] = mv('ground', 210, [], [sfx(20, 'yawn'), sfx(64, 'snore'), sfx(118, 'snore'), sfx(172, 'pop')])
M['tauntSide'] = mv('ground', 140, [], [sfx(16, 'huh'), fx(40, 'finRainbow', 0, 8, 1.0), sfx(42, 'twinkle'), sfx(92, 'giggle')])
M['tauntLeft'] = mv('ground', 130, [], [sfx(10, 'giggle'), sfx(28, 'scamper'), sfx(98, 'flop'), sfx(108, 'giggle')])

for name, m in M.items():
    m['anim'] = name

POOL = lambda w, life=360: dict(w=w, life=life, kind='finn')
SOFT = dict(mist=True)
WATER = 0x3CC4FF
P = {
    'drop': dict(speed=2.0, vy=0.35, life=24, gravity=0.06, r=2.0, visual='finn_drop', color=WATER, puddle=POOL(5, 240), hitbox=pb(2.4, dmg=4, angle=50, bkb=26, kbg=34, hitlag=0.7)),
    # what he breathed in, come back as water: as hard as the shot was (FinnSpec.inhale)
    'gulpShot': dict(speed=3.3, vy=0, life=70, gravity=0.0, r=4.2, visual='finn_gulp', color=WATER, burst='gulpSplash', hitbox=pb(4.6, dmg=10, angle=42, bkb=40, kbg=84, hitlag=1.4)),
    'gulpSplash': dict(speed=0, life=4, gravity=0, r=1, visual='none', color=WATER, pierce=True, inert=True, reflect=False, hitbox=pb(1, **SOFT)),
    # the wave after he's hopped off it
    'wave': dict(speed=2.3, vy=0, life=64, gravity=0.12, r=6.0, visual='finn_wave', color=WATER, sits=True, rolls=True, round=True, reflect=False, burst='waveBreak', fuse=True, pierce=True, hitbox=pb(6.6, dmg=8, angle=58, bkb=54, kbg=56, hitlag=1.0)),
    'waveBreak': dict(speed=0, life=4, gravity=0, r=1, visual='none', color=WATER, pierce=True, inert=True, reflect=False, hitbox=pb(1, **SOFT)),
    # Bubble Blitz: along the floor, hopping, and up at an angle
    'bubbleLow': dict(speed=1.9, vy=0, life=130, gravity=0.10, r=6.4, visual='finn_bubble', color=WATER, sits=True, rolls=True, round=True, reflect=False, burst='bubbleSplash', fuse=True, hitbox=pb(6.8, dmg=13, angle=66, bkb=62, kbg=62, hitlag=1.2)),
    'bubbleHop': dict(speed=2.2, vy=1.2, life=170, gravity=0.075, r=6.0, visual='finn_bubble', color=WATER, bounces=3, reflect=False, burst='bubbleSplash', fuse=True, hitbox=pb(6.4, dmg=13, angle=60, bkb=62, kbg=62, hitlag=1.2)),
    'bubbleHigh': dict(speed=1.7, vy=1.6, life=80, gravity=0.0, r=6.0, visual='finn_bubble', color=WATER, reflect=False, burst='bubbleSplash', fuse=True, hitbox=pb(6.4, dmg=13, angle=78, bkb=62, kbg=64, hitlag=1.2)),
    'bubbleSplash': dict(speed=0, life=5, gravity=0, r=11.0, visual='none', color=WATER, explode=11.0, pierce=True, reflect=False, hitbox=pb(11.0, dmg=7, angle=74, bkb=48, kbg=52, hitlag=0.9)),
    'whirlBlast': dict(speed=0, life=7, gravity=0, r=25.0, visual='none', color=WATER, explode=25.0, pierce=True, reflect=False, hitbox=pb(25.0, dmg=17, angle=84, bkb=66, kbg=88, hitlag=1.6)),
}

FINN = dict(
    id='finn', name='Finn', description='A whale shark on four legs who thinks it is all a game: water everywhere, puddles to race through, and a mouth big enough for you.',
    # heavy for his height, quick once he gallops (and quicker through his own puddles)
    weight=106, walkSpeed=0.66, walkAccel=0.09, initialDash=1.5, dashFrames=12, runSpeed=1.4, ground=dict(brake=2.0, dashRise=3, runTurn=7), runAccel=0.10, traction=0.110, airSpeed=1.06, airAccelBase=0.012, airAccelAdd=0.052,
    airFriction=0.012, gravity=0.096, maxFall=1.62, fastFall=2.60, fullHop=2.32, shortHop=1.50, doubleJump=2.26, doubleJumps=1, jumpHSpeed=0.92, jumpMomentum=0.75, height=H,
    ecb=dict(w=8.4, h=14.0),
    hurtboxes=[dict(x1=-4.4, y1=7.0, x2=5.6, y2=7.4, r=6.0), dict(x1=6.0, y1=8.8, x2=6.4, y2=9.0, r=4.6), dict(x1=-9.0, y1=8.6, x2=-10.4, y2=13.4, r=2.4)],
    ledgeHang=dict(x=7.2, y=15.2), shieldY=7.6, shieldR=12.6,
    model=dict(profile='finn', color=0x0A3FC0, accent=0x35D2FF, scale=1),
    crawlSpeed=0.32, crawlLow=0.72,
    finn=dict(
        # his water on the floor: up to `max` puddles; in one (and for `grace` frames after) he walks, runs and turns `speed` x as fast, getting there `accel` x as fast
        puddle=dict(max=5, speed=1.32, accel=1.9, grace=14),
        # neutral special: from..to, while it's held, an opponent's shot within r of (x, y) goes down; he keeps it till he spits it: `base` damage at least, `mult` x its own, `cap` at most
        inhale=dict(move='nspecial', to=46, min=16, x=14.0, y=8.0, r=10.5, gulp='gulp', squirt='squirt', spit='spit', at=13, shot='gulpShot', base=9, mult=1.4, cap=24, **{'from': 6}),
        # side special: on it at `ready`; it carries him for `frames`; off it he hops (jump) and it goes on by itself
        wave=dict(ready=14, move='waveRide', out='waveOut', shot='wave', frames=74, min=8, air=10, speed=2.35, accel=0.10, jump=2.30, puddle=9),
        # the whirlpool draws everyone near toward it
        whirl=dict(move='super2', to=112, reach=62, high=34, pull=0.92, lift=0.05, puddle=26, life=600, at=116, **{'from': 16})),
    breaker=dict(name='DEEP SEA RAMPAGE', pose={'move': 'tauntSide', 'from': 46, 'to': 74}, move='breaker', reach=70, scene='finn_sea', sceneFrames=564, sceneHits=[dict(f=f, dmg=d) for f, d in ((257, 2), (294, 1), (309, 1), (324, 2), (353, 3), (399, 3), (463, 5), (507, 3))]),
    supers=dict(super1='super1', super2='super2', names=['BUBBLE BLITZ', 'WHIRLPOOL', 'THE BIG DEEP']),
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
    json.dump(FINN, open(OUT, 'w'), indent=2)
    print(len(M), 'moves,', len(P), 'projectiles ->', os.path.normpath(OUT))
