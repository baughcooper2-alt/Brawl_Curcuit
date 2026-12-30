"""Kurenai's movelist: writes data/characters/kurenai.json, and gives the clips (acts.py) the frames they must land on.
Distances are in game units (she's 21 to the tips of her ears), times in frames at 60 a second. What each move is: docs/kurenai-moveset.md.
The rules of her own (Phantom Step's second press, the charged sword and its crescents, her ghost, the counter, the clones, the twelve seconds of spirit fire): Engine/Kurenai.cs.
A blade is two circles: the far one, near its tip, hits harder than the near one.  python moves.py"""
import json
import os

ROOT = os.path.join(os.path.dirname(os.path.abspath(__file__)), '../../..')
OUT = os.path.join(ROOT, 'BrawlCircuit/Assets/StreamingAssets/data/characters/kurenai.json')
H = 21.0


def hb(i, start, end, x, y, r, dmg=0, angle=0, bkb=0, kbg=0, fkb=0, hitlag=1.0, type='slash', group=0, **kw):
    return dict(id=i, start=start, end=end, x=x, y=y, r=r, dmg=dmg, angle=angle, bkb=bkb, kbg=kbg, fkb=fkb, hitlag=hitlag, sdi=1, shieldDmg=0, group=group, rehit=0, type=type, **kw)


def pb(r, **kw):
    return hb(0, 0, 0, 0, 0, r, **kw)


def ev(f, t, **kw):
    return dict(f=f, t=t, **kw)


def fx(f, id, x=0.0, y=0.4, v=1.0):
    return ev(f, 'fx', id=id, x=x, y=y, v=v)


def sfx(f, id):
    return ev(f, 'sfx', id='kurenai/' + id)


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


TAIL, FIRE = dict(type='hit'), dict(type='explosion')
STILL = [ev(1, 'vel', x=0, y=0), ev(1, 'gravity', v=0)]
M = {}

# --- jabs: out of the sheath and across; back up; round with the tails, and the cut that ends it ---------------------------------------
M['jab1'] = mv('ground', 20, [hb(0, 4, 5, 14.8, 11.4, 3.2, 2.6, 361, 14, 16), hb(1, 4, 5, 7.4, 11.4, 3.6, 2.2, 361, 14, 16)], [sfx(1, 'draw'), sfx(3, 'cut1')], next='jab2', window=[6, 19])
M['jab2'] = mv('ground', 22, [hb(0, 5, 6, 14.0, 12.6, 3.6, 2.6, 361, 14, 16), hb(1, 5, 6, 7.4, 11.0, 3.6, 2.2, 361, 14, 16)], [sfx(4, 'cut2')], next='jab3', nextHold='jab3', window=[8, 21])
M['jab3'] = mv('ground', 46, [hb(0, 7, 9, 9.4, 10.4, 5.2, 2.0, 361, 0, 0, fkb=16, hitlag=0.5, **TAIL), hb(1, 7, 9, 3.4, 10.0, 4.6, 2.0, 361, 0, 0, fkb=20, hitlag=0.5, **TAIL),
                              hb(2, 16, 18, 16.4, 10.4, 4.0, 6.2, 42, 56, 74, hitlag=1.3, group=1), hb(3, 16, 18, 8.6, 10.6, 4.4, 5.2, 42, 54, 72, hitlag=1.2, group=1)], [sfx(5, 'tails'), sfx(15, 'cut3'), sfx(38, 'click')])

# --- dash attack and tilts ------------------------------------------------------------------------------------------------------------
M['dashAttack'] = mv('ground', 44, [hb(0, 10, 13, 13.4, 7.6, 4.0, 10, 58, 62, 62, hitlag=1.3), hb(1, 10, 15, 5.4, 7.6, 4.8, 9, 62, 60, 60, hitlag=1.2), hb(2, 14, 16, -7.6, 7.8, 4.4, 7, 72, 52, 52)],
                     [ev(8, 'vel', x=3.3), sfx(6, 'draw'), sfx(9, 'dashCut'), fx(8, 'kurDash', -4, 1, 1.0), ev(17, 'velMul', x=0.45), sfx(37, 'click')], slide=True, traction=0.13)
M['ftilt'] = mv('ground', 34, [hb(0, 9, 11, 19.0, 10.4, 3.4, 11, 361, 34, 86, hitlag=1.3), hb(1, 9, 11, 10.8, 10.4, 3.6, 8.5, 361, 30, 80)], [sfx(3, 'draw'), sfx(8, 'cutLong')])
M['utilt'] = mv('ground', 32, [hb(0, 6, 7, 12.4, 4.6, 3.8, 6.5, 86, 46, 62), hb(1, 7, 8, 14.2, 13.0, 4.2, 7.5, 88, 46, 66), hb(2, 8, 11, 6.0, 24.6, 5.0, 8, 90, 46, 68)], [sfx(2, 'draw'), sfx(5, 'cutUp')])
# down and attack is her parry (Fox's Patience, by the specials); the low cut that used to be there is her ghost's
M['lowCut'] = mv('ground', 26, [hb(0, 7, 9, 16.4, 2.0, 3.2, 6.5, 78, 44, 32), hb(1, 7, 9, 8.6, 2.4, 3.4, 5.5, 82, 42, 28)], [sfx(5, 'cutLow')])

# --- smashes --------------------------------------------------------------------------------------------------------------------------
M['fsmash'] = mv('ground', 60, [hb(0, 21, 24, 21.0, 11.0, 6.6, 17, 361, 34, 97, hitlag=1.7), hb(1, 21, 24, 10.4, 10.8, 5.2, 14.5, 361, 32, 92, hitlag=1.4)],
                 [sfx(3, 'drawSlow'), sfx(20, 'cutBig'), fx(21, 'kurCrescent', 15, 11, 1.0), sfx(52, 'click')], charge={'frame': 10, 'max': 60, 'dmg': 0.4})
M['usmash'] = mv('ground', 54, [hb(0, 12, 14, 2.0, 15.0, 6.0, 3, 90, 0, 0, fkb=38, hitlag=0.6), hb(1, 12, 14, 1.0, 27.0, 4.8, 5, 90, 0, 0, fkb=30, hitlag=0.7), *loops(2, (17, 20, 23), 1, [(-8.0, 17.0), (8.0, 17.0), (0.0, 26.0)], 6.2, 1.4, fkb=13, angle=90, **FIRE),
                                hb(20, 27, 30, 0, 25.0, 11.0, 8.5, 90, 42, 102, hitlag=1.5, group=8, **FIRE)], [sfx(3, 'draw'), sfx(11, 'thrust'), fx(12, 'kurTailsUp', 0, 0.4, 1.0), sfx(14, 'erupt')], charge={'frame': 7, 'max': 60})
M['dsmash'] = mv('ground', 52, [hb(0, 10, 12, 15.6, 5.4, 5.2, 13.5, 32, 38, 90, hitlag=1.4), hb(1, 10, 12, 7.6, 5.6, 4.4, 12, 34, 36, 88, hitlag=1.3), hb(2, 18, 20, -15.6, 5.4, 5.2, 14.5, 148, 38, 92, hitlag=1.4, group=1), hb(3, 18, 20, -7.6, 5.6, 4.4, 13, 146, 36, 90, hitlag=1.3, group=1)],
                 [sfx(3, 'draw'), sfx(9, 'cut3'), fx(10, 'kurCrescentLow', 11, 5.4, 0.8), sfx(17, 'cut3'), fx(18, 'kurCrescentLow', -11, 5.4, 0.8), sfx(45, 'click')], charge={'frame': 6, 'max': 60})

# --- aerials ---------------------------------------------------------------------------------------------------------------------------
M['nair'] = mv('air', 44, [hb(0, 6, 9, 11.0, 9.8, 5.6, 8.5, 361, 36, 82), hb(1, 6, 9, -11.0, 9.8, 5.6, 8.5, 361, 36, 82), hb(2, 6, 9, 0, 9.6, 6.6, 8, 361, 34, 80), hb(3, 10, 24, 9.6, 9.8, 5.4, 5.5, 361, 30, 66), hb(4, 10, 24, -9.6, 9.8, 5.4, 5.5, 361, 30, 66)],
               [sfx(2, 'draw'), sfx(5, 'spin')], landingLag=9, autoCancel=[1, 36])
M['fair'] = mv('air', 41, [hb(0, 11, 12, 10.6, 20.0, 4.4, 10, 361, 34, 88, hitlag=1.2), hb(1, 12, 13, 17.4, 12.0, 4.0, 12, 361, 36, 92, hitlag=1.4), hb(2, 12, 13, 9.4, 12.0, 4.0, 10, 361, 32, 88, hitlag=1.2), hb(3, 14, 15, 12.6, 2.6, 4.2, 9.5, 330, 28, 80)],
               [sfx(4, 'draw'), sfx(10, 'cutDown')], landingLag=13, autoCancel=[1, 35])
M['bair'] = mv('air', 37, [hb(0, 9, 11, -14.0, 10.0, 5.4, 12.5, 142, 34, 96, hitlag=1.3, **TAIL), hb(1, 9, 11, -6.6, 9.8, 4.6, 11, 142, 32, 92, hitlag=1.2, **TAIL), hb(2, 12, 16, -14.6, 10.4, 4.8, 7, 142, 28, 64, **FIRE)], [sfx(6, 'tails'), fx(9, 'kurTailBurst', -14, 10, 0.9)], landingLag=11, autoCancel=[1, 30])
M['uair'] = mv('air', 35, [hb(0, 7, 8, 11.6, 17.0, 4.4, 9, 76, 34, 80), hb(1, 8, 10, 5.0, 26.6, 5.0, 10.5, 86, 36, 86, hitlag=1.2), hb(2, 10, 12, -8.6, 21.6, 4.6, 9, 96, 34, 80)], [sfx(2, 'draw'), sfx(6, 'cutUp'), fx(8, 'kurCrescentUp', 1, 23, 0.7)], landingLag=9, autoCancel=[1, 28])
M['dair'] = mv('air', 50, [hb(0, 14, 16, 0.6, -6.4, 4.2, 14, 270, 26, 86, hitlag=1.7), hb(1, 14, 16, 0.6, 1.6, 4.4, 12, 280, 26, 80, hitlag=1.4), hb(2, 17, 26, 0.6, -5.4, 4.0, 10, 290, 26, 74, hitlag=1.2)],
               [ev(2, 'velMul', x=0.7, y=0.4), ev(2, 'gravity', v=0.4), sfx(4, 'draw'), ev(13, 'gravity', v=1), ev(13, 'vel', y=-1.5), sfx(13, 'thrust')], landingLag=19, autoCancel=[1, 44])

# --- grabs ------------------------------------------------------------------------------------------------------------------------------
G = dict(type='grab')
M['grab'] = mv('grab', 35, [hb(0, 7, 9, 9.6, 10.8, 3.8, **G), hb(1, 7, 9, 4.6, 10.4, 3.8, **G)], [sfx(5, 'reach')])
M['dashGrab'] = mv('grab', 43, [hb(0, 10, 13, 11.4, 10.4, 4.0, **G), hb(1, 10, 13, 5.6, 10.2, 4.0, **G)], [sfx(8, 'reach')], slide=True)
M['pivotGrab'] = mv('grab', 38, [hb(0, 9, 11, 11.2, 10.6, 4.2, **G), hb(1, 9, 11, 5.4, 10.4, 4.0, **G)], [sfx(7, 'reach')])
M['pummel'] = mv('pummel', 15, pummel={'frame': 5, 'dmg': 1.3})


def throw(total, frame, dmg, angle, bkb, kbg, hold, events=(), extra=None, **kw):
    x, y = hold[-1][1:3]
    return mv('throw', total, [], events, hold=[dict(f=h[0], x=h[1], y=h[2], vh=h[3] if len(h) > 3 else -0.5) for h in hold],
              throw=dict(frame=frame, dmg=dmg, angle=angle, bkb=bkb, kbg=kbg, releaseX=x, releaseY=y, **(extra or {})), **kw)


M['fthrow'] = throw(46, 20, 9, 40, 62, 66, [(1, 8.6, 10.6), (6, 8.0, 10.6), (10, 13.0, 11.4), (20, 14.6, 11.0)], [sfx(6, 'shove'), sfx(12, 'draw'), sfx(18, 'cutLong'), sfx(40, 'click')], animAt=19)
M['bthrow'] = throw(48, 24, 10, 138, 62, 72, [(1, 8.6, 10.6), (8, 9.0, 12.0), (13, 7.0, 16.0), (18, 0.0, 22.0), (24, -13.0, 12.0)], [sfx(5, 'wrap'), sfx(17, 'tails'), fx(24, 'kurTailBurst', -13, 11, 0.8)], animAt=24)
M['uthrow'] = throw(50, 26, 8.5, 88, 70, 66, [(1, 8.6, 10.6), (7, 7.6, 9.0), (13, 5.6, 22.0), (20, 4.6, 27.0), (26, 5.0, 25.0)], [sfx(8, 'tails'), sfx(17, 'draw'), sfx(24, 'cutUp'), fx(26, 'kurCrescentUp', 3, 23, 0.7)], animAt=25)
M['dthrow'] = throw(46, 23, 7.5, 74, 58, 34, [(1, 8.6, 10.6), (7, 7.0, 13.0), (13, 6.0, 24.0), (18, 9.0, 18.0, 0), (21, 11.0, 2.0, 0), (23, 11.0, 3.0, 0)], [sfx(5, 'wrap'), sfx(18, 'tails'), sfx(21, 'slam'), fx(21, 'kurSlam', 11, 0.4, 1.0)], victimPose='lieFaceDown', animAt=21)

# --- get-ups and the ledge -------------------------------------------------------------------------------------------------------------
M['getupAttack'] = mv('ground', 42, [hb(0, 13, 18, 9.6, 4.4, 5.6, 6.5, 361, 52, 46, **TAIL), hb(1, 13, 18, -9.6, 4.4, 5.6, 6.5, 361, 52, 46, **TAIL)], [sfx(11, 'tails')], intangible=[1, 20])
M['getupAttackDown'] = mv('ground', 42, [hb(0, 14, 16, 12.4, 3.2, 4.8, 6.5, 361, 52, 46), hb(1, 18, 20, -12.4, 3.2, 4.8, 6.5, 361, 52, 46)], [sfx(8, 'draw'), sfx(13, 'cutLow'), sfx(17, 'cutLow')], intangible=[1, 21])
M['getupAttackTrip'] = mv('ground', 38, [hb(0, 13, 17, 11.0, 2.8, 4.8, 5.5, 361, 50, 42), hb(1, 13, 17, -11.0, 2.8, 4.8, 5.5, 361, 50, 42)], [sfx(12, 'spin')], intangible=[1, 18])
M['ledgeAttack'] = mv('ground', 50, [hb(0, 20, 23, 16.6, 4.4, 4.2, 9, 45, 88, 22), hb(1, 20, 23, 8.6, 4.4, 4.6, 8.5, 45, 88, 22)], [sfx(13, 'draw'), sfx(19, 'cutLow')], intangible=[1, 23])

# --- neutral special: held, spirit gathers in the blade and stays there; tapped, she swings it, and what's in it leaves as a crescent (Kurenai.cs) ---
M['nspecial'] = mv('special', 24, [], [ev(1, 'fallCap', v=0.7), sfx(2, 'draw'), sfx(5, 'gather')], airDrift=0.4, landingLag=6, landKeep=True, animAt=8)
M['moonCut'] = mv('special', 34, [], [ev(1, 'fallCap', v=0.6), sfx(5, 'cutLong'), ev(8, 'moon', x=12.0, y=11.0)], airDrift=0.3, landingLag=10, landKeep=True, animAt=8)
# --- side special, Phantom Step: gone, and a copy of her stands where she was; who she goes through is cut, and pressed again she comes back through them ---
M['sspecial'] = mv('special', 40, [hb(0, 6, 13, 8.6, 9.4, 4.8, 7, 74, 52, 26, hitlag=0.8), hb(1, 6, 13, 0.0, 9.4, 5.2, 7, 78, 52, 26, hitlag=0.8)],
                   [ev(1, 'vel', x=0, y=0), ev(1, 'gravity', v=0.1), sfx(2, 'phantom'), sfx(5, 'dashCut'), ev(6, 'phantom'), fx(6, 'kurStepCut', 0, 9.4), ev(6, 'vel', x=5.2, y=0), ev(6, 'gravity', v=0), ev(13, 'velMul', x=0.22), ev(15, 'gravity', v=0.7), ev(26, 'gravity', v=1)],
                   airDrift=0.2, landingLag=12, oncePerAir=True, landKeep=True, intangible=[5, 9], animAt=6)
M['phantomCut'] = mv('special', 40, [hb(0, 6, 12, 9.6, 9.4, 5.0, 9.5, 48, 48, 74, hitlag=1.3), hb(1, 6, 12, 2.0, 9.4, 5.0, 8.5, 52, 46, 72, hitlag=1.2)], [sfx(3, 'dashCut'), ev(4, 'phantom'), ev(5, 'phantomDash'), ev(13, 'velMul', x=0.25, y=0.25), ev(14, 'gravity', v=0.8), ev(22, 'gravity', v=1), sfx(34, 'click')],
                     airDrift=0.2, landingLag=16, helpless=True, landKeep=True, animAt=6)
# --- up special: a twist of crimson, up through it, and the blade at the top -----------------------------------------------------------------
M['uspecial'] = mv('special', 54, [hb(0, 8, 9, 3.0, 6.0, 7.0, 3, 88, 0, 0, fkb=62, hitlag=0.6, **FIRE), *loops(1, (12, 16, 20), 1, [(0, 9.0)], 7.4, 1.4, fkb=32, angle=90, **FIRE), hb(6, 25, 28, 6.0, 20.0, 6.4, 5.5, 78, 54, 84, hitlag=1.2, group=6), hb(7, 25, 28, 0, 10.0, 6.4, 5, 80, 52, 80, group=6)],
                   [ev(1, 'velMul', x=0.3, y=0), ev(1, 'gravity', v=0.05), sfx(2, 'gather'), fx(8, 'kurSpiral', 0, 0, 1.0), sfx(8, 'rise'), ev(8, 'vel', x=0.5, y=3.95), ev(8, 'gravity', v=1), sfx(24, 'cutUp')], airDrift=0.8, helpless=True, landingLag=20, ledgeGrabFrom=12, animAt=8)
# --- down and attack: waits. Struck, she comes apart into petals of fire and is behind them ------------------------------------------------------
M['dtilt'] = mv('special', 46, [], [sfx(2, 'stance'), fx(4, 'kurStance', 0, 9)], counter={'from': 4, 'to': 26, 'move': 'foxBehind', 'mult': 1.3, 'min': 10, 'protect': True}, airDrift=0.2, landingLag=12, landKeep=True, animAt=4)
# --- down special: her ghost, for as long as there's power in the sword --------------------------------------------------------------------------
M['dspecial'] = mv('special', 26, [], [ev(1, 'fallCap', v=0.6), sfx(3, 'purr'), ev(9, 'ghost')], airDrift=0.5, landingLag=8, landKeep=True, animAt=9)
M['foxBehind'] = mv('special', 44, [hb(0, 15, 18, 14.0, 11.0, 5.0, 10, 45, 58, 74, hitlag=1.7), hb(1, 15, 18, 5.6, 10.6, 5.4, 10, 45, 58, 74, hitlag=1.7)], [*STILL, ev(1, 'phantom', v=1), sfx(1, 'dissolve'), ev(9, 'foxStep', x=8), fx(9, 'kurGather', 0, 9), sfx(14, 'cutBig'), ev(20, 'gravity', v=1)],
                    useCounterDamage=True, intangible=[1, 19], hidden=[2, 9], airDrift=0.3, landingLag=12, landKeep=True, animAt=15)

# --- Powers and the ultimate -----------------------------------------------------------------------------------------------------------
M['super1'] = mv('special', 30, [], [*STILL, sfx(2, 'clones'), fx(8, 'kurSeal', 0, 0.4), ev(9, 'clones'), ev(18, 'gravity', v=1)], intangible=[1, 14], airDrift=0.4, landKeep=True, landingLag=8, animAt=9)
M['super2'] = mv('special', 58, [hb(0, 20, 23, 0, 6.0, 13.0, 4, 60, 70, 30, hitlag=0.8, **FIRE)], [*STILL, sfx(14, 'plant'), fx(20, 'kurPlant', 5, 0.4), sfx(34, 'awaken'), ev(38, 'spirit'), fx(38, 'kurAwaken', 0, 9, 1.2), ev(44, 'gravity', v=1)], intangible=[1, 24], armor={'from': 25, 'to': 44}, airDrift=0, landKeep=True, landingLag=10, animAt=20)
M['breaker'] = mv('special', 76, [hb(i, 27 + i, 34, 4.0 + 5.0 * i, 10.0, 6.4, hitlag=1, **G) for i in range(3)], [*STILL, sfx(3, 'stance'), fx(4, 'kurAim', 0, 9), sfx(25, 'dashCut'), ev(26, 'phantom'), ev(26, 'vel', x=9.0, y=0), ev(35, 'velMul', x=0.08), ev(46, 'gravity', v=1)],
                  airDrift=0, intangible=[1, 34], commandGrab=dict(scare='breakerThrow', pct=0, air=True), landKeep=True, landingLag=16, animAt=27)
M['breakerThrow'] = throw(96, 31, 17, 44, 88, 92, [(1, 14.0, 10.0), (28, 14.0, 11.0), (31, 14.0, 12.0)], [ev(3, 'slowmo'), ev(29, 'cutscene'), ev(31, 'slowmo', v=0.6), fx(31, 'kurNine', 14, 10, 2.0), sfx(31, 'nine'), sfx(31, 'erupt')], extra=dict(killAt=60), animAt=31)

# --- emotes -----------------------------------------------------------------------------------------------------------------------------
M['tauntUp'] = mv('ground', 118, [], [sfx(20, 'cloth')])
M['tauntDown'] = mv('ground', 140, [], [sfx(18, 'tails'), sfx(40, 'purr')])
M['tauntSide'] = mv('ground', 132, [], [sfx(8, 'draw'), sfx(40, 'wipe'), sfx(112, 'click')])
M['tauntLeft'] = mv('ground', 120, [], [sfx(30, 'tails'), sfx(64, 'hum')])

for name, m in M.items():
    m['anim'] = name

RED = 0xFF2A3C
shot = lambda **k: dict(dict(life=60, gravity=0, color=RED), **k)
clone = lambda dmg, angle, bkb, kbg, **k: dict(shot(speed=4.6, life=26, r=5.0, visual='kurenai_clone', pierce=True, reflect=False, hitbox=pb(6.0, dmg=dmg, angle=angle, bkb=bkb, kbg=kbg, hitlag=0.9)), **k)
P = {
    # as strong as what was in the sword (MoonSpec.least of it up); all of it goes the length of any stage, through everybody
    'spiritCrescent': shot(speed=5.0, life=26, r=5.6, grow=True, visual='kurenai_crescent', hitbox=pb(6.0, dmg=13, angle=361, bkb=40, kbg=74, hitlag=0.9)),
    'fullMoon': shot(speed=9.0, life=64, r=11.0, pierce=True, visual='kurenai_fullmoon', hitbox=pb(11.5, dmg=22, angle=40, bkb=46, kbg=84, hitlag=1.9)),
    'clone0': clone(6, 100, 0, 0, vy=-1.05) | dict(hitbox=pb(6.4, dmg=6, angle=80, fkb=22, hitlag=0.9)),
    'clone1': clone(6, 80, 0, 0) | dict(hitbox=pb(6.4, dmg=6, angle=75, fkb=26, hitlag=0.9)),
    'clone2': clone(9.5, 44, 58, 84) | dict(hitbox=pb(7.0, dmg=9.5, angle=44, bkb=58, kbg=84, hitlag=1.4)),
}

kurenai = dict(
    id='kurenai', name='Kurenai', description='A seven-tailed fox and a very quiet sword. Long reach, quick feet, and copies of herself where she used to be.',
    weight=84, walkSpeed=0.80, walkAccel=0.10, initialDash=2.04, dashFrames=11, runSpeed=1.94, runAccel=0.115, traction=0.105, ground=dict(brake=2.0, dashRise=2, runTurn=6),
    airSpeed=1.18, airAccelBase=0.013, airAccelAdd=0.060, airFriction=0.012, gravity=0.094, maxFall=1.6, fastFall=2.56, fullHop=2.42, shortHop=1.50, doubleJump=2.34, doubleJumps=1,
    jumpHSpeed=0.96, jumpMomentum=0.80, height=H, ecb=dict(w=7.0, h=15.0),
    hurtboxes=[dict(x1=0, y1=3.4, x2=0, y2=9.6, r=3.5), dict(x1=0.4, y1=11.0, x2=0.8, y2=15.4, r=4.2)],
    ledgeHang=dict(x=5.2, y=17.6), shieldY=9.4, shieldR=12.4, crawlSpeed=0.42, crawlLow=0.62,
    model=dict(profile='kurenai', color=0xC8202E, accent=0xFFC24A, scale=1),
    kurenai=dict(
        step=dict(first='sspecial', cut='phantomCut', **{'from': 11, 'to': 34}, again=14, uses=1, speed=5.4, copy=34),
        fox=dict(move='foxBehind', reach=70),
        clones=dict(shots=['clone0', 'clone1', 'clone2'], every=9, back=12, heights=[17.0, 9.0, 10.5]),
        spirit=dict(frames=720, haste=0.15, reach=1.2, echo=7, share=0.25),
        moon=dict(hold='nspecial', cut='moonCut', shot='spiritCrescent', whole='fullMoon', full=600, gain=7, **{'from': 4}, at=8, least=0.45, slow=0.7),
        ghost=dict(back=13, up=2.0, reach=9, share=0.6, rest=0.78, call='dspecial', tap=4, hold=14, after=17, stay=80, cost=60)),
    breaker=dict(name='NINE CRIMSON MOONS', pose={'move': 'dtilt', 'from': 6, 'to': 25}, move='breaker', reach=62, scene='kurenai_moon', sceneFrames=446, sceneHits=[dict(f=f, dmg=1) for f in (232, 248, 263, 276, 288, 298, 306, 313, 326)] + [dict(f=440, dmg=8)]),
    supers=dict(super1='super1', super2='super2', names=['THREE FOXES', 'SPIRIT FIRE', 'NINE CRIMSON MOONS']),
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
        json.dump(kurenai, f, indent=1)
    print('wrote', os.path.normpath(OUT), len(M), 'moves')
