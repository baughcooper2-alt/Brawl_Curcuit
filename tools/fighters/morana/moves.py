"""Morana's movelist: the frames her clips must land on (M, CHARGE), and the game's numbers for her (MOVES).
Distances are in game units (she's 23 to the crown: 23 to the metre), times in frames at 60 a second. What each move is, in the owner's words: docs/morana-moveset.md;
where each blow lands: docs/morana-motion.md. `python3 moves.py` writes characters/morana.json and prints the table. The rules of her own (gas, resin, exposure, the mask,
the pin, the needle, the Final Smash's cloud) are Sim/Engine/Morana.cs."""
import json
import sys
from pathlib import Path

sys.path.append(str(Path(__file__).resolve().parents[2] / 'anim'))
from scale_fighter import grow

OUT = Path(__file__).resolve().parents[3] / 'BrawlCircuit/Assets/StreamingAssets/data/characters/morana.json'
H, UNIT = 23.0, 23.0
SIZE = 1.2  # how much bigger than that she stands in the game: every length below is grown by it as the file is written (tools/anim/scale_fighter.py)
# move: (first hit, total)
M = {
    'jab1': (4, 16), 'jab2': (5, 18), 'jab3': (8, 30), 'dashAttack': (8, 38), 'ftilt': (9, 32), 'utilt': (7, 28), 'dtilt': (7, 26),
    'fsmash': (19, 52), 'usmash': (16, 48), 'dsmash': (12, 44),
    'nair': (7, 42), 'fair': (9, 34), 'bair': (10, 36), 'uair': (7, 44), 'dair': (15, 46),
    'nspecial': (14, 14), 'sspecial': (16, 44), 'pinClawR': (5, 14), 'pinClawL': (5, 14), 'pinNeedle': (9, 30), 'uspecial': (9, 26), 'dspecial': (18, 46),
    'grab': (8, 32), 'dashGrab': (11, 38), 'pivotGrab': (9, 36), 'pummel1': (4, 14), 'pummel2': (4, 14), 'pummel3': (4, 14),
    'fthrow': (26, 46), 'bthrow': (28, 52), 'uthrow': (28, 50), 'dthrow': (34, 68), 'super1': (12, 150),
    'getupAttack': (15, 46), 'getupAttackDown': (14, 46), 'getupAttackTrip': (12, 44), 'ledgeAttack': (22, 60),
    'tauntUp': (70, 150), 'tauntDown': (78, 170), 'tauntSide': (40, 130), 'tauntLeft': (64, 156),
}
CHARGE = {'fsmash': 12, 'usmash': 11, 'dsmash': 8}                                      # the frame a smash is held on while it charges

# --- her own rules ------------------------------------------------------------------------------------------------------------------------------------------
# (the owner: a set amount of gas and three globs a life, nothing refills them; the cloud hangs for 6 seconds; the mask goes above 110%)
GAS = dict(tank=480, life=360, r=6.5, every=6, push=.55, dps=3.75)                       # 8 seconds of spraying, a puff every `every` frames of it
FUME = dict(move='fume', end='fumeEnd', walk=.30, accel=.04, hop=1.5, fall=.45, x=14.0, y=2.4, airX=10.0, airY=-.5, least=10)
MASK = dict(at=110, share=1 / 3)                                                        # what she takes of her own gas without it
EXPOSE = dict(up=.5, down=1 / 6, mark=50, dmg=5, kb=1.25, choke=35, immune=300)         # a frame; at `mark` a move marked gas=True does dmg more and launches kb times as far
PIN = dict(move='pin', clawR='pinClawR', clawL='pinClawL', needle='pinNeedle', off='pinOff', frames=90, mash=3, drop=14)   # a second and a half of it, less for every press of theirs; let go `drop` under the floor
# (its radius, full: .2875 as wide as the stage's floor. The owner, 2026-12-30: "cut in half", from half as wide; the same day, seen: "increase by 15%", gas and glass (which flies as far again as half the cloud). Its poison and all her others: x2.5)
FINAL = {'move': 'breaker', 'from': 30, 'grown': 210, 'burst': 360, 'share': .2875, 'least': 8.0, 'dps': 8.75, 'up': 11.0, 'dmg': 20, 'angle': 50, 'bkb': 62, 'kbg': 84, 'shard': 'shard', 'shards': 16}


def hb(i, start, end, x, y, r, dmg=0, angle=0, bkb=0, kbg=0, fkb=0, hitlag=1.0, type='hit', group=0, **kw):
    return dict(id=i, start=start, end=end, x=x, y=y, r=r, dmg=dmg, angle=angle, bkb=bkb, kbg=kbg, fkb=fkb, hitlag=hitlag, sdi=1, shieldDmg=0, group=group, rehit=0, type=type, **kw)


def ev(f, t, **kw):
    return dict(f=f, t=t, **kw)


def sfx(f, id):
    return ev(f, 'sfx', id='morana/' + id)


def fx(f, id, x=0.0, y=0.4, v=1.0):
    return ev(f, 'fx', id=id, x=x, y=y, v=v)


def mv(kind, total, boxes=(), events=(), **kw):
    m = dict(kind=kind, total=total, **kw)
    if events:
        m['events'] = sorted(events, key=lambda e: e['f'])
    m['hitboxes'] = list(boxes)
    return m


def keys(hold):
    """(frame, ahead, up, how much of their own height is added to that): -.5 their middle is there, 0 their feet."""
    # (a dict at the end: the rest of what GameData.HoldKey takes)
    out = []
    for h in hold:
        more = h[-1] if isinstance(h[-1], dict) else {}
        h = h[:-1] if more else h
        out.append(dict(f=h[0], x=h[1], y=h[2], vh=h[3] if len(h) > 3 else -.5, **more))
    return out


def throw(total, frame, dmg, angle, bkb, kbg, hold, events=(), **kw):
    x, y, vh = (*(v for v in hold[-1][1:] if not isinstance(v, dict)), -.5)[:3]
    return mv('throw', total, [], events, hold=keys(hold), throw=dict(frame=frame, dmg=dmg, angle=angle, bkb=bkb, kbg=kbg, releaseX=x, releaseY=y, releaseVh=vh), **kw)


def _n(move):
    return M[move][1]


CUT, GRAB, CLOUD = dict(type='slash'), dict(type='grab'), dict(gas=True)               # claws and the needle cut; CLOUD: the moves the moveset marks with a cloud
STILL = [ev(1, 'vel', x=0, y=0), ev(1, 'gravity', v=0)]
MOVES = {}
m_ = MOVES

# --- jabs: left arms, right arms, both down -------------------------------------------------------------------------------------------------------------------
m_['jab1'] = mv('ground', _n('jab1'), [hb(0, 4, 5, 11.8, 13.2, 3.8, 2.2, 361, 12, 14, hitlag=.8, **CUT), hb(1, 4, 5, 6.4, 12.6, 3.8, 2.2, 361, 12, 14, hitlag=.8, **CUT)], [sfx(2, 'swipe')], next='jab2', window=[6, 15])
m_['jab2'] = mv('ground', _n('jab2'), [hb(0, 5, 6, 12.8, 13.1, 3.9, 2.5, 361, 12, 14, hitlag=.8, **CUT), hb(1, 5, 6, 6.8, 13.0, 3.9, 2.5, 361, 12, 14, hitlag=.8, **CUT)], [sfx(3, 'swipe2')], next='jab3', window=[8, 17])
m_['jab3'] = mv('ground', _n('jab3'), [hb(0, 8, 10, 12.4, 8.0, 5.0, 4.5, 40, 60, 62, hitlag=1.2, **CUT), hb(1, 8, 10, 6.0, 10.4, 4.8, 4.5, 40, 60, 62, hitlag=1.2, **CUT)], [sfx(5, 'swipeBig')])

# --- dash attack and tilts --------------------------------------------------------------------------------------------------------------------------------------
m_['dashAttack'] = mv('ground', _n('dashAttack'), [hb(0, 8, 11, 12.3, 7.6, 5.0, 9, 60, 58, 72, hitlag=1.3), hb(1, 8, 11, 4.0, 6.4, 5.0, 9, 60, 58, 72, hitlag=1.3), hb(2, 12, 19, 10.0, 6.8, 4.8, 6, 70, 50, 52)],
                      [sfx(3, 'buzz'), ev(5, 'vel', x=2.5), sfx(8, 'thud'), sfx(21, 'rake')], slide=True, traction=.055)
m_['ftilt'] = mv('ground', _n('ftilt'), [hb(0, 9, 11, 21.0, 14.0, 4.2, 8, 361, 34, 86, hitlag=1.3, **CLOUD), hb(1, 9, 11, 13.0, 13.4, 4.2, 8, 361, 34, 86, hitlag=1.3, **CLOUD), hb(2, 9, 11, 6.0, 13.0, 4.0, 7, 361, 32, 80, **CLOUD)], [sfx(2, 'draw'), sfx(7, 'pipe')])
m_['utilt'] = mv('ground', _n('utilt'), [hb(0, 7, 11, 2.0, 26.6, 5.8, 7, 88, 46, 82, hitlag=1.0), hb(1, 7, 11, 1.0, 17.4, 5.2, 7, 88, 46, 82, hitlag=1.0)], [sfx(3, 'slosh'), sfx(7, 'vent'), fx(7, 'morVent', 2.0, 23.0, 1.0)])
m_['dtilt'] = mv('ground', _n('dtilt'), [hb(0, 7, 9, 15.1, 2.2, 3.8, 5, 150, 0, 0, fkb=26, hitlag=.9), hb(1, 7, 9, 8.4, 2.6, 3.8, 5, 120, 0, 0, fkb=26, hitlag=.9)], [sfx(5, 'whip')], crouch=True)

# --- smashes ----------------------------------------------------------------------------------------------------------------------------------------------------
m_['fsmash'] = mv('ground', _n('fsmash'), [hb(0, 19, 21, 27.0, 12.5, 6.6, 16, 361, 36, 97, hitlag=1.6, **CLOUD), hb(1, 19, 21, 17.0, 12.2, 5.0, 16, 361, 36, 97, hitlag=1.6, **CLOUD)],
                  [sfx(3, 'draw'), sfx(19, 'blast'), fx(19, 'morBlast', 27.0, 12.5, 1.5), ev(20, 'vel', x=-.9)], charge={'frame': CHARGE['fsmash'], 'max': 60, 'dmg': .375}, slide=True, traction=.08)
m_['usmash'] = mv('ground', _n('usmash'), [hb(0, 16, 19, 3.1, 26.0, 6.6, 15, 90, 40, 98, hitlag=1.6), hb(1, 16, 19, 3.1, 36.0, 6.2, 15, 90, 40, 98, hitlag=1.6), hb(2, 16, 18, 4.0, 14.0, 5.0, 11, 85, 40, 88, hitlag=1.2)],
                  [sfx(3, 'draw'), sfx(9, 'thud'), sfx(16, 'blast'), fx(16, 'morFlume', 3.1, 21.0, 1.6)], charge={'frame': CHARGE['usmash'], 'max': 60})
m_['dsmash'] = mv('ground', _n('dsmash'), [hb(0, 12, 14, 14.2, 3.4, 5.4, 13, 32, 42, 88, hitlag=1.5), hb(1, 12, 14, -13.2, 3.4, 5.4, 13, 148, 42, 88, hitlag=1.5), hb(2, 12, 14, 0, 4.0, 6.0, 11, 45, 42, 80, hitlag=1.3)],
                  [sfx(3, 'claws'), sfx(10, 'swipeBig'), sfx(12, 'thud')], charge={'frame': CHARGE['dsmash'], 'max': 60})

# --- in the air ---------------------------------------------------------------------------------------------------------------------------------------------------
m_['nair'] = mv('air', _n('nair'), [hb(0, 7, 10, 0, 13.0, 11.6, 9, 361, 34, 84, hitlag=1.1, **CUT), hb(1, 11, 26, 0, 12.6, 10.6, 6, 361, 26, 62, **CUT)], [sfx(4, 'spin')], landingLag=10, autoCancel=[1, 32])
m_['fair'] = mv('air', _n('fair'), [hb(0, 9, 11, 11.6, 15.0, 4.8, 9, 361, 32, 88, hitlag=1.2, **CUT), hb(1, 9, 11, 5.6, 14.4, 4.6, 9, 361, 32, 84, hitlag=1.2, **CUT)], [sfx(7, 'swipeBig')], landingLag=11, autoCancel=[1, 28])
m_['bair'] = mv('air', _n('bair'), [hb(0, 10, 12, -12.6, 12.9, 4.8, 13, 142, 34, 98, hitlag=1.5, **CUT, **CLOUD), hb(1, 10, 12, -6.0, 12.6, 4.8, 12, 142, 32, 92, hitlag=1.3, **CUT, **CLOUD)], [sfx(5, 'slosh'), sfx(9, 'needle')], landingLag=13, autoCancel=[1, 30])
_u = [hb(i, f, f + 1, x, y, r, 1.2, 88, 0, 0, fkb=26, hitlag=.35, group=j, **CUT) for i, (j, f, (x, y, r)) in enumerate((j, f, b) for j, f in enumerate((7, 10, 13, 16, 19)) for b in ((1.7, 27.4, 5.4), (2.0, 20.6, 4.8)))]
m_['uair'] = mv('air', _n('uair'), [*_u, hb(10, 23, 25, .8, 28.6, 5.8, 3, 88, 48, 122, hitlag=1.3, group=5, **CUT), hb(11, 23, 25, 1.4, 21.4, 5.0, 3, 88, 48, 122, hitlag=1.3, group=5, **CUT)],
                [*(sfx(f - 1, 'swipe' if j % 2 else 'swipe2') for j, f in enumerate((7, 10, 13, 16, 19))), sfx(22, 'swipeBig')], landingLag=12, autoCancel=[1, 36])
m_['dair'] = mv('air', _n('dair'), [hb(0, 15, 17, -.4, .6, 4.8, 12, 272, 22, 88, hitlag=1.5, **CUT), hb(1, 18, 32, -.4, 1.0, 4.6, 8, 62, 34, 66, **CUT)],
                [ev(1, 'velMul', x=.7, y=.3), ev(1, 'gravity', v=.4), sfx(8, 'slosh'), ev(14, 'gravity', v=1), ev(14, 'vel', y=-2.2), sfx(14, 'needle')], landingLag=18, autoCancel=[1, 38])

# --- grabs, a different arm for every pummel, throws ----------------------------------------------------------------------------------------------------------------
m_['grab'] = mv('grab', _n('grab'), [hb(0, 8, 10, 12.0, 12.4, 4.4, **GRAB), hb(1, 8, 10, 6.4, 12.0, 4.0, **GRAB)], [sfx(5, 'reach')])
m_['dashGrab'] = mv('grab', _n('dashGrab'), [hb(0, 11, 13, 13.0, 11.0, 4.5, **GRAB), hb(1, 11, 13, 7.0, 11.0, 4.1, **GRAB)], [sfx(8, 'reach')], slide=True)
m_['pivotGrab'] = mv('grab', _n('pivotGrab'), [hb(0, 9, 11, 12.0, 14.0, 4.8, **GRAB), hb(1, 9, 11, 6.4, 13.0, 4.2, **GRAB)], [sfx(5, 'reach')])
for _i in (1, 2, 3):
    m_['pummel' if _i == 1 else f'pummel{_i}'] = mv('pummel', _n(f'pummel{_i}'), pummel={'frame': M[f'pummel{_i}'][0], 'dmg': .9}, events=[sfx(2, 'swipe' if _i % 2 else 'swipe2')])
HOLD = (1, 10.0, 0, 0)
m_['fthrow'] = throw(_n('fthrow'), 26, 8, 38, 64, 70, [HOLD, (16, 12.4, 11.6), (26, 14.0, 11.8)], [sfx(7, 'draw'), sfx(26, 'blast'), fx(26, 'morBlast', 16.0, 13.0, 1.4)])
# (round behind her by the throat, on their feet; then up, standing straight, with their chest at her boots)
_ROUND = [(7, 8.4, 13.4, 0, {}), (9, 1.0, 13.4, -10, dict(turned=True)), (12, -9.2, 13.4, 0, dict(turned=True)), (15, -9.6, 11.6, 0, dict(turned=True)), (21, -7.2, 15.9, 0, dict(turned=True, chest=True)), (28, -7.1, 16.9, 0, dict(turned=True, chest=True))]
m_['bthrow'] = throw(_n('bthrow'), 28, 10, 142, 66, 74, [HOLD, *((f, x, y, 0, dict(neck=True, z=z, **k)) for f, x, y, z, k in _ROUND)], [sfx(9, 'reach'), sfx(19, 'buzz'), sfx(28, 'thud')], victimPose='captured', victimChest=True)
m_['bthrow']['throw'] = dict({k: v for k, v in m_['bthrow']['throw'].items() if not k.startswith('release')}, releaseStay=True)
m_['uthrow'] = throw(_n('uthrow'), 28, 7, 89, 70, 66, [HOLD, (9, 9.0, 12.0), (15, 6.4, 23.0, -.75), (21, 8.9, 20.7, -.35), (28, 8.4, 20.0, -.35)], [sfx(7, 'draw'), sfx(28, 'blast'), fx(28, 'morFlume', 8.4, 20.0, 1.4)])
# (hauled down by the neck: their throat is in her claw all the way, wherever the clip has it, and the rest of them comes after it)
_NECK = [(8, 9.2, 20.4, 0, 0), (11, 8.8, 21.7, 0, 0), (25, 8.8, 21.9, 0, 0), (27, 9.1, 21.2, 6, 2), (29, 4.2, 17.9, 26, 9), (30, .3, 15.0, 38, 11), (31, -2.4, 11.7, 52, 11), (32, -5.1, 8.3, 67, 10), (33, -7.1, 5.2, 80, 8), (34, -8.5, 2.8, 90, 6), (37, -8.5, 2.8, 90, 6)]
m_['dthrow'] = throw(_n('dthrow'), 37, 7, 104, 74, 42, [HOLD, (4, 10.0, 0, 0), *((f, x, y, 0, dict(neck=True, tilt=t, z=z)) for f, x, y, t, z in _NECK)], [sfx(5, 'reach'), sfx(27, 'swipeBig'), sfx(34, 'slam')], victimPose='captured')
m_['dthrow']['throw'].update(releaseX=-5.4, releaseY=.4, releaseVh=0)                  # (where the middle of them lies)

# --- off the floor and off the ledge ----------------------------------------------------------------------------------------------------------------------------------
m_['getupAttack'] = mv('ground', _n('getupAttack'), [hb(0, 15, 17, 9.4, 7.0, 6.0, 7, 361, 54, 46, **CUT), hb(1, 21, 23, -9.4, 7.0, 6.0, 7, 361, 54, 46, **CUT)], [sfx(12, 'spin')], intangible=[1, 23])
m_['getupAttackDown'] = mv('ground', _n('getupAttackDown'), [hb(0, 14, 18, 11.0, 3.6, 6.0, 7, 361, 54, 46), hb(1, 14, 18, -11.0, 3.6, 6.0, 7, 361, 54, 46)], [sfx(14, 'vent'), fx(14, 'morLow', 8, 2.0, 1.0), fx(14, 'morLow', -8, 2.0, 1.0)], intangible=[1, 20])
m_['getupAttackTrip'] = mv('ground', _n('getupAttackTrip'), [hb(0, 12, 14, 18.0, 6.0, 5.0, 5, 361, 50, 42), hb(1, 12, 14, 9.0, 5.6, 5.0, 5, 361, 50, 42)], [sfx(4, 'draw'), sfx(10, 'pipe')], intangible=[1, 15])
m_['ledgeAttack'] = mv('ground', _n('ledgeAttack'), [hb(0, 22, 25, 13.0, 6.4, 6.4, 9, 45, 86, 26, hitlag=1.2), hb(1, 22, 25, 4.0, 6.4, 5.2, 9, 45, 86, 26, hitlag=1.2)], [sfx(9, 'draw'), sfx(22, 'blast'), fx(22, 'morBlast', 5.0, 8.4, 1.4)], intangible=[1, 30])

# --- neutral special: the fume (docs: hold it, creep about with it, hop with it) ----------------------------------------------------------------------------------------
m_['nspecial'] = mv('special', _n('nspecial'), [], [sfx(2, 'draw')], animAt=14, then='fume', landKeep=True, airDrift=.5)
m_['fume'] = mv('special', 600, [], [], animAt=1, landKeep=True, airDrift=.5)            # (for as long as it's held and there's gas: Morana.cs)
m_['fumeEnd'] = mv('special', 20, [], [], animAt=1, landKeep=True, airDrift=.5)
m_['fumeDry'] = mv('special', 54, [], [sfx(3, 'click'), sfx(10, 'click'), sfx(26, 'tap'), sfx(32, 'tap')], animAt=26, landKeep=True, airDrift=.5)

# --- side special: a leap, and they're on their back under her -------------------------------------------------------------------------------------------------------------
m_['sspecial'] = mv('special', _n('sspecial'), [hb(0, 16, 23, 11.0, 11.6, 5.4, **GRAB), hb(1, 16, 23, 5.0, 9.0, 5.4, **GRAB)],
                    [ev(1, 'velMul', x=.3, y=.2), ev(1, 'gravity', v=.4), sfx(4, 'coil'), ev(14, 'vel', x=3.1, y=.75), ev(14, 'gravity', v=.55), sfx(14, 'buzz'), ev(25, 'gravity', v=1), ev(25, 'velMul', x=.5)],
                    commandGrab=dict(scare='pin', pct=0, air=True), slide=True, traction=.08, airDrift=.2, landingLag=18, oncePerAir=True, landKeep=True)
_under = [dict(f=1, x=6.4, y=.2, vh=0, under=True)]
_pin = dict(hold=_under, victimPose='lie')
m_['pin'] = mv('throw', 30, then='pin', animAt=1, **_pin)
for _s in 'RL':
    m_['pinClaw' + _s] = mv('throw', _n('pinClawR'), [], [sfx(3, 'swipe' if _s == 'R' else 'swipe2')], hits=[dict(f=5, dmg=1.5)], then='pin', animAt=5, **_pin)
m_['pinNeedle'] = mv('throw', _n('pinNeedle'), [], [sfx(8, 'needle'), sfx(11, 'inject'), ev(9, 'poison', v=2.5, dur=300)], hits=[dict(f=9, dmg=2)], then='pinOff', animAt=9, **_pin)
m_['pinOff'] = throw(30, 4, 2, 58, 46, 30, [(1, 6.4, .2, 0)], [ev(5, 'vel', x=-1.3, y=1.3), sfx(4, 'buzz')], animAt=1, landKeep=True, victimPose='lie')
m_['pinOff']['hold'] = _under

# --- up special: up, then wherever she likes for a second; then nothing left until she lands ------------------------------------------------------------------------------------
m_['uspecial'] = mv('special', 88, [hb(0, 9, 13, 2.0, 18.0, 6.4, 6, 82, 60, 56), hb(1, 9, 13, 1.0, 9.0, 6.0, 6, 82, 60, 56)],
                    [ev(1, 'velMul', x=.3, y=0), ev(1, 'gravity', v=0), sfx(2, 'coil'), sfx(8, 'wings'), ev(9, 'vel', x=.3, y=2.7), sfx(22, 'fly'), ev(82, 'gravity', v=1)],
                    animAt=9, swim={'from': 21, 'to': 81, 'speed': 1.35, 'accel': .16, 'level': True}, airDrift=.4, helpless=True, landingLag=20, ledgeGrabFrom=14)

# --- down special: a glob of resin ----------------------------------------------------------------------------------------------------------------------------------------------
m_['dspecial'] = mv('special', _n('dspecial'), [], [sfx(6, 'slosh'), ev(18, 'resin', id='resin', x=9.5, y=8.5)], animAt=18, landKeep=True, airDrift=.6)

# --- the meter, in two halves: one is the needle, both are the Final Smash -------------------------------------------------------------------------------------------------------------
m_['super1'] = mv('special', 52, [hb(0, 12, 16, 13.0, 10.9, 5.2, **GRAB), hb(1, 12, 16, 6.0, 10.6, 5.0, **GRAB)], [sfx(3, 'slosh'), ev(10, 'vel', x=1.7), sfx(11, 'needle')],
                  commandGrab=dict(scare='super1Hold', pct=0, air=True), animAt=12, intangible=[1, 14], slide=True, traction=.12, airDrift=.3, landKeep=True)
m_['super1Hold'] = mv('throw', 138, [], [ev(1, 'gravity', v=.4), sfx(2, 'inject'), sfx(31, 'inject'), sfx(60, 'inject'), sfx(91, 'pull'),
                         ev(2, 'poison', v=3.75, dur=480), ev(91, 'sink', dur=47, v=60)], hits=[dict(f=2, dmg=8)], hold=[dict(f=1, x=11.0, y=0, vh=0, under=True)], victimPose='captured', animAt=1)   # (sink: to their knees over dur, then flat for v)
m_['breaker'] = mv('special', FINAL['burst'] + 54, [], [*STILL, sfx(4, 'coil'), ev(8, 'vel', x=0, y=.55), sfx(12, 'pressure'), ev(30, 'vel', x=0, y=0), ev(FINAL['burst'] + 24, 'gravity', v=1)],
                   animAt=30, intangible=[1, FINAL['burst'] + 20], airDrift=0, landKeep=True)

# --- emotes ---------------------------------------------------------------------------------------------------------------------------------------------------------------------------
m_['tauntUp'] = mv('ground', _n('tauntUp'), [], [sfx(30, 'beep'), sfx(70, 'beep')], animAt=70)
m_['tauntDown'] = mv('ground', _n('tauntDown'), [], [sfx(44, 'screw'), sfx(78, 'screw'), sfx(110, 'breath')], animAt=78)
m_['tauntSide'] = mv('ground', _n('tauntSide'), [], [sfx(26, 'scrape')], animAt=40)
m_['tauntLeft'] = mv('ground', _n('tauntLeft'), [], [sfx(20, 'draw'), sfx(64, 'vent'), fx(64, 'morPuff', -10, 15, 1.0)], animAt=64)

for _k, _m in MOVES.items():
    _m['anim'] = _k

_none = dict(id=0, start=0, end=0, x=0, y=0, dmg=0, angle=0, bkb=0, kbg=0, fkb=0, hitlag=1, sdi=1, shieldDmg=0, group=0, rehit=0, type='hit', mist=True)
P = {
    # it flies, sticks to the first thing or rival it meets, glows from 2 seconds and bursts at 3
    'resin': dict(speed=1.9, vy=1.0, life=180, gravity=.085, r=2.4, visual='morana_resin', color=0xFFCC14, sticks=True, fuse=True, burst='goo', stickBurst='resinOn', reflect=False, hitbox=dict(_none, r=2.4)),
    'resinOn': dict(speed=0, life=180, gravity=0, r=2.4, visual='morana_resin', color=0xFFCC14, latch='body', fuse=True, burst='goo', pierce=True, reflect=False, hitbox=dict(_none, r=0)),
    'goo': dict(speed=0, gravity=0, life=5, r=10.5, explode=10.5, visual='none', color=0xFFCC14, pierce=True, reflect=False, hitbox=hb(0, 0, 0, 0, 0, 10.5, 11, 74, 58, 64, hitlag=1.3, slow=120)),
    # her barrel's glass, out past the edge of the cloud: whoever the blast itself reached isn't hit by it again
    'shard': dict(speed=0, gravity=0, life=60, r=2.2, visual='morana_shard', color=0xF4E85A, pierce=True, reflect=False, hitbox=hb(0, 0, 0, 0, 0, 2.6, 6, 361, 44, 50, hitlag=.8)),
}

MORANA = dict(
    id='morana', name='Morana', description="A wasp in a hazmat suit, back to finish the hive that threw her out. Her gas and her resin have to last her the whole life, so she doesn't waste any.",
    weight=98, walkSpeed=.80, walkAccel=.09, initialDash=1.58, dashFrames=12, runSpeed=1.32, runAccel=.095, traction=.105, airSpeed=1.12, airAccelBase=.012, airAccelAdd=.058,
    airFriction=.011, gravity=.096, maxFall=1.56, fastFall=2.50, fullHop=2.42, shortHop=1.50, doubleJump=2.30, doubleJumps=1, jumpHSpeed=.92, jumpMomentum=.80, height=H,
    ecb=dict(w=7.0, h=19.0),
    holdAt=dict(x=11.0, y=0, vh=0),   # their throat in her claw (just clear of her, as the rest hold, is out of her reach)
    hurtboxes=[dict(x1=0, y1=3.2, x2=0, y2=8.0, r=3.4), dict(x1=.4, y1=10.4, x2=1.0, y2=14.6, r=4.3), dict(x1=1.8, y1=18.4, x2=2.0, y2=19.0, r=3.4)],
    ledgeHang=dict(x=6.9, y=21.85), shieldY=11.0, shieldR=13.6, crawlSpeed=.34, crawlLow=.6, hover=dict(frames=150, drift=.75),
    model=dict(profile='morana', color=0xE8C21A, accent=0x2A2622, scale=1), ground=dict(brake=2.1, dashRise=2, runTurn=6),
    morana=dict(gas=GAS, fume=FUME, resin=3, mask=MASK, expose=EXPOSE, pin=PIN, final=FINAL),
    gearMoves=dict(nspecial=[['empty', 'fumeDry']], pummel=[['arm:1', 'pummel2'], ['arm:2', 'pummel3']]),
    breaker=dict(name='OVERPRESSURE', move='breaker', reach=60, pose={'move': 'tauntSide', 'from': 50, 'to': 90}),
    supers=dict(super1='super1', bars=2, names=['LETHAL DOSE', '', 'OVERPRESSURE']),
    projectiles=P, moves=MOVES)


def impact(m):
    """The frame a move's clip must land on, as the game works it out (FighterView.Timeline)."""
    s = min([h['start'] for h in m['hitboxes']], default=None)
    if 'throw' in m:
        s = m['throw']['frame'] - 3
    if 'pummel' in m:
        s = m['pummel']['frame']
    for e in m.get('events', ()):
        if e['t'] in ('proj', 'aim', 'bomb', 'resin'):
            s = min(s, e['f']) if s is not None else e['f']
    if 'animAt' in m:
        s = m['animAt']
    return int(m['total'] * .3) if s is None else s


if __name__ == '__main__':
    OUT.write_text(json.dumps(grow(MORANA, SIZE), indent=2) + '\n')
    for n, m in MOVES.items():
        d = m.get('throw', {}).get('dmg') or m.get('pummel', {}).get('dmg') or sum(h['dmg'] for h in m.get('hits', ())) or max([h['dmg'] for h in m['hitboxes']], default=0)
        print(f"{n:16s} {m['total']:4d} frames  lands on {impact(m):3d}  {d or '':>4}")
    print(len(MOVES), 'moves,', len(P), 'projectiles ->', OUT.name)
