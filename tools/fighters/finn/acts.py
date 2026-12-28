"""Finn's moves, emotes, entrance, wins and the swimming in his ultimate. Frames and reach come from moves.py. What each says: docs/finn-motion.md."""
import numpy as np

from anatomy import *
from motion import clip, key
from moves import M as MOVES
from moves import impact
from states import (AIR, BALL, BL, BOUNCE, B, C, CLIP_OF, COIL, FALL, FLAT, FULL, G, HG, LANDS, LEAP, LIMP, LOW, REACH, SEAT, SITS, SMILE, SPLAT, SPREAD, SQUAT, STAND, STATES, SWIM, TAU, TILT, TUCK, UP2, UPT, BACKD, FACED, S, both,
                    breathe, climb, cos, HITUP, kicky, legs, lifted, over, paws, shake, sin, swim, waddle, wag, wiggle)


def mvs(move, name, keys, total=None, at=None, **kw):
    n = total or MOVES[move]['total']
    hit = impact(MOVES[move]) if at is None else at
    C['Finn_' + name] = clip(n, keys, **kw)
    CLIP_OF[move] = ('Finn_' + name, round(hit / n, 4))


def giggle(a, b, amp=1.0, hz=6.5):
    """Laughing: his whole front jiggles and the belly with it."""
    def live(f, k):
        w = max(0.0, min(1, (f - a) / 5)) * max(0.0, min(1, (b - f) / 8))
        if w > 0:
            q = sin(TAU * hz * f / 60)
            k['lean'] = k['lean'] + A(2.4 * amp * w * q, 0, 0)
            k['hd'] = k['hd'] + A(-3.0 * amp * w * sin(TAU * hz * f / 60 - 0.8), 0, 3 * amp * w * sin(TAU * hz * f / 120))
            k['jaw'] = k['jaw'] + 7 * amp * w * (0.5 + 0.5 * q)
            k['bl'] = k['bl'] * A(1 + 0.05 * amp * w * q, 1, 1 - 0.05 * amp * w * q)
    return live


# =====================================================================================================================
# On the ground
# =====================================================================================================================
BACKW = S(hip=(0, 0.075, -0.045), lean=(-8, 0, 0), sp=(9, 0, 0), hd=(14, 0, 0), jaw=2, tg=0, ck=1.05, tl=(18, 0, 40), bl=(1.05, 0.94, 1.02))
BUTT = S(hip=(0, -0.135, -0.010), lean=(4, -9, 4), sp=(-8, 15, 0), hd=(12, -8, 8), jaw=0, tg=0, ck=1.14, tl=(-26, 0, 40), ts=0.55, bl=(0.95, 1.06, 0.97), L=(0.312, -0.330, 0.082), R=(0.312, -0.330, 0.082), la=((0.300, 0.246, 0.105), dict(f=(30, 0, 0), t=-20)),
         ra=((0.300, 0.246, 0.105), dict(f=(30, 0, 0), t=-20)))
mvs('jab1', 'Jab', [(0, BACKW), (2.2, key(BACKW, hip=(0, 0.085, -0.055))), (5, BUTT, 'hit'), (8, key(BUTT, hip=(0, -0.120, -0.018), hd=(4, 0, 0)), 'out'), (14, S(hip=(0, 0.015, -0.035), lean=(-5, 4, 0), jaw=18)), (22, G)])
PECK0, PECK1 = key(BUTT, hip=(0, -0.045, -0.024), lean=(-3, 0, 0), hd=(-8, 0, 0), jaw=6), key(BUTT, hip=(0, -0.140, -0.014), hd=(15, 0, 0))
mvs('rapidJab', 'RapidJab', [(0, PECK0), (3, PECK1, 'in'), (6, key(PECK0, hip=(0.012, -0.045, -0.034), hd=(-6, 0, 5))), (9, key(PECK1, hip=(0.006, -0.140, -0.034), hd=(17, 0, 0), lean=(7, 0, 0)), 'in'), (13, PECK0)], total=13, at=3)
WIDE = S(hip=(0, 0.055, -0.050), lean=(-12, 0, 0), sp=(9, 0, 0), hd=(-14, 0, 0), jaw=50, tg=0.2, ck=0.95, tl=(24, 0, 40), bl=(1.04, 0.95, 1.03))
CHOMP = S(hip=(0, -0.190, 0.022), lean=(3, 9, -5), sp=(-12, -15, 0), hd=(8, 8, -12), jaw=0, tg=0, ck=1.32, tl=(-30, 0, 40), ts=0.7, bl=(0.94, 1.08, 0.97), L=((0.300, -0.400, 0.170), dict(f=(-10, 0, 0))), R=((0.300, -0.400, 0.170), dict(f=(-10, 0, 0))),
          la=((0.300, 0.246, 0.115), dict(f=(42, 0, 0), t=-26)), ra=((0.300, 0.246, 0.115), dict(f=(42, 0, 0), t=-26)))
LUNGE = key(CHOMP, hip=(0, -0.120, 0.012), jaw=52, ck=0.95, hd=(-14, 0, 0))
CHEW = S(hip=(0, -0.030, -0.045), lean=(2, 0, 0), hd=(2, 0, 0), jaw=2, ck=1.25, tg=0)
C['Finn_JabFinish'] = clip(35, [(0, WIDE), (4, key(WIDE, hip=(0, 0.075, -0.065))), (8.6, LUNGE, 'in'), (11, CHOMP, 'in'), (15, key(CHOMP, hip=(0, -0.180, -0.020), **{n: G[n] for n in ('Rat', 'ra', 'Rf', 'rf', 'Rw')}), 'out'), (23, CHEW), (35, G)], live=shake(15, 24, 5, 9))
CLIP_OF['rapidJabFinisher'] = ('Finn_JabFinish', round(11 / 35, 4))
DIVEB = S(hip=(0, -0.060, 0.120), lean=(10, 0, 0), sp=(-12, 0, 0), hd=(-14, 0, 0), jaw=36, tl=(-20, 0, 40), ts=0.7, **REACH)
BSLIDE = S(hip=(0, 0, -0.165), sit=1, lean=(3, 0, 0), sp=(-10, 0, 0), hd=(-12, 0, 0), jaw=40, tg=0.7, bl=(1.16, 1.08, 0.78), tl=(6, 0, 40), ts=0.5, **legs((0.440, -0.440, 0.200), (0.420, 0.400, 0.160), (-20, 16, -20), (60, 16, 0)))


def paddles(f, k):
    if 9 < f < 34:
        u = TAU * f / 11
        for n, ph in (('Lat', 0), ('Rat', np.pi), ('la', np.pi / 2), ('ra', -np.pi / 2)):
            k[n] = k[n] + A(0, 0.030 * cos(u + ph), 0.024 * sin(u + ph))
        k['tl'] = k['tl'] + A(0, 24 * sin(u), 0)


mvs('dashAttack', 'DashAttack', [(0, COIL), (4.5, DIVEB, 'out'), (9, BSLIDE, 'in'), (12, key(BSLIDE, bl=(1.24, 1.08, 0.70))), (30, BSLIDE), (40, S(hip=(0, 0.03, -0.090), lean=(8, 0, 0), hd=(-6, 0, 0), jaw=16)), (47, S(hip=(0, -0.01, 0.012), lean=(-6, 0, 0))), (54, G)],
    live=both(paddles, shake(36, 48, 5, 9)))
BOW = S(hip=(0.02, 0.02, -0.050), lean=(2, -34, -6), sp=(0, -30, 0), hd=(6, -14, 0), jaw=6, tg=0, tl=(6, -44, 60), ts=0.5, bl=(1.04, 0.96, 1))
WHIP = S(hip=(0, 0.0, -0.045), turn=(0, 170, 0), sp=(0, 34, 0), hd=(4, 34, -8), jaw=30, tl=(6, -2, 90), ts=1.0, bl=(1.02, 1, 0.96), L=((0.360, -0.262, 0.150), dict(f=(25, 0, 0))), R=(0.345, -0.262, 0.082), la=(0.350, 0.240, 0.082), ra=(0.350, 0.240, 0.082))


def spring(f, k):
    """He hops round: all four paws leave the floor as he spins, the hind ones first and last, and are down for the hit and the hold."""
    for paws_, hops in ((('Lat', 'Rat'), ((4, 12, 0.060), (13, 20, 0.032), (20, 32, 0.070))), (('la', 'ra'), ((5, 11, 0.050), (13, 19, 0.028), (21, 33, 0.060)))):
        for i, n in enumerate(paws_):
            for a, b, h in hops:
                u = (f - a - i) / (b - a)
                if 0 < u < 1:
                    k[n] = k[n] + A(0, 0, h * sin(np.pi * u) ** 0.7)


mvs('ftilt', 'ForwardTilt', [(0, key(BOW, lean=(0, -18, -3))), (5, BOW, 'out'), (8.4, key(WHIP, turn=(0, 84, 0), tl=(-6, -42, 70), hip=(0, 0, 0.010)), 'in'), (11, WHIP, 'lin'), (15, key(WHIP, turn=(0, 196, 0), tl=(-2, 34, 90)), 'out'), (21, key(WHIP, turn=(0, 150, 0), hip=(0, 0, 0.045), tl=(8, 10, 60), ts=0.5)),
                             (28, S(turn=(0, 22, 0), hip=(0, 0, 0.012), tl=(8, -30, 40)), 'io'), (36, key(G, turn=(0, 0, 0)))], live=spring)
DIP = S(hip=(0, 0.035, -0.125), lean=(9, 0, 0), sp=(6, 0, 0), hd=(14, 0, 0), jaw=0, ck=1.1, tl=(10, 0, 40), bl=(1.10, 1, 0.9))
REAR = S(hip=(0, -0.010, 0.115), lean=(-66, 0, 0), sp=(-8, 0, 0), hd=(-14, 0, 0), jaw=4, tg=0, ck=1.12, tl=(-22, 0, 40), ts=0.55, bl=(0.95, 1.05, 1.04), **legs((0.350, -0.330, 0.170), None, (30, 0, 0), ft=20), la=((0.300, 0.250, 0.105), dict(f=(28, 0, 0), t=-26)),
         ra=((0.300, 0.250, 0.105), dict(f=(28, 0, 0), t=-26)))
mvs('utilt', 'UpTilt', [(0, DIP), (2.5, key(DIP, hip=(0, 0.045, -0.138))), (7, key(REAR, lean=(-46, 0, 0), hip=(0, -0.02, 0.06), hd=(-6, 0, 0)), 'in'), (9.5, REAR, 'lin'), (14, key(REAR, lean=(-72, 0, 0), jaw=20), 'out'), (22, key(LANDS, hip=(0, 0, -0.105)), 'in'), (28, S(hip=(0, 0, 0.012))), (34, G)], at=8)
CHINLOW = S(hip=(0, 0.030, -0.115), lean=(9, 0, 0), sp=(0, 0, 0), hd=(8, 0, 0), jaw=0, tg=0, ck=1.40, tl=(24, 0, 40), bl=(1.12, 1, 0.88), L=(0.380, -0.330, 0.082), R=(0.380, -0.330, 0.082), la=(0.360, 0.260, 0.082), ra=(0.360, 0.260, 0.082))
PSST = key(CHINLOW, hip=(0, -0.045, -0.125), lean=(12, 7, 0), hd=(4, -7, 9), jaw=17, ck=0.86, tl=(2, 0, 40), bl=(1.02, 1, 0.92))
mvs('dtilt', 'DownTilt', [(0, key(CHINLOW, ck=1.2)), (4.5, CHINLOW, 'out'), (8, PSST, 'in'), (13, key(PSST, hip=(0, -0.02, -0.12), jaw=12)), (22, S(hip=(0, 0.01, -0.06), lean=(0, 3, 0), jaw=4)), (30, G)], live=shake(13, 24, 7, 10))

# --- smashes ----------------------------------------------------------------------------------------------------------------------------
BLOAT = S(hip=(0, 0.075, 0.000), lean=(-22, 0, 0), sp=(-3, 0, 0), hd=(8, 0, 0), jaw=0, tg=0, ck=1.62, tl=(26, 0, 40), bl=(1.46, 1.18, 1.32), L=((0.330, -0.290, 0.120), dict(f=(20, 0, 0), t=-10)), R=((0.330, -0.290, 0.120), dict(f=(20, 0, 0), t=-10)), la=(0.345, 0.235, 0.082), ra=(0.345, 0.235, 0.082))
SPEW = S(hip=(0, -0.105, -0.030), lean=(9, 7, -4), sp=(-12, -12, 0), hd=(-14, 6, -6), jaw=44, tg=0, ck=0.80, tl=(-24, 0, 40), ts=0.6, bl=(0.86, 1.02, 0.84), L=(0.350, -0.370, 0.082), R=(0.350, -0.370, 0.082), la=((0.330, 0.246, 0.105), dict(f=(30, 0, 0), t=-22)),
         ra=((0.330, 0.246, 0.105), dict(f=(30, 0, 0), t=-22)))
mvs('fsmash', 'ForwardSmash', [(0, S(hip=(0, 0.02, -0.05), hd=(6, 0, 0), jaw=30)), (6, key(BLOAT, bl=(1.18, 1.05, 1.12), ck=1.2, lean=(-14, 0, 0)), 'out'), (13, BLOAT, 'io'), (18, key(BLOAT, lean=(-27, 0, 0), hip=(0, 0.100, -0.010), bl=(1.52, 1.18, 1.36))), (22, SPEW, 'hit'),
                               (28, key(SPEW, hip=(0, 0.015, -0.055), lean=(2, 0, 0), jaw=40), 'out'), (37, S(hip=(0, 0.080, -0.060), lean=(-12, 0, 0), hd=(10, 0, 0), jaw=0, ck=1.2, tl=(20, 0, 40))), (44, S(hip=(0, 0.045, -0.030), lean=(-10, 0, 0), hd=(-14, 0, 0), jaw=34)), (62, G)], live=shake(14, 21, 3, 14))
GLOWC = S(hip=(0, 0.010, -0.150), lean=(4, 0, 0), sp=(9, 0, 0), hd=(12, 0, 0), jaw=0, tg=0, ck=1.35, tl=(32, 0, 40), bl=(1.30, 1.04, 0.98), L=(0.350, -0.262, 0.082), R=(0.350, -0.262, 0.082), la=(0.350, 0.246, 0.082), ra=(0.350, 0.246, 0.082))
ERUPT = S(hip=(0, 0.0, 0.085), lean=(-13, 0, 0), sp=(-20, 0, 0), hd=(-26, 0, 0), jaw=38, tg=0, ck=0.9, tl=(-20, 0, 40), ts=0.4, bl=(0.88, 1, 0.92), L=((0.312, -0.275, 0.115), dict(f=(34, 0, 0), t=-26)), R=((0.312, -0.275, 0.115), dict(f=(34, 0, 0), t=-26)),
          la=((0.305, 0.250, 0.115), dict(f=(34, 0, 0), t=-26)), ra=((0.305, 0.250, 0.115), dict(f=(34, 0, 0), t=-26)))
mvs('usmash', 'UpSmash', [(0, S(hip=(0, 0, -0.07))), (7, GLOWC, 'out'), (16, key(GLOWC, hip=(0, 0.015, -0.158), bl=(1.38, 1.05, 1.0))), (20, ERUPT, 'hit'), (30, key(ERUPT, hip=(0, 0, 0.070))), (39, key(LANDS, hip=(0, 0, -0.095)), 'in'), (47, S(hip=(0, 0, 0.0), jaw=12)), (60, G)], live=both(shake(8, 19, 2.5, 14), shake(41, 54, 8, 9)))
SPINB = S(hip=(0, 0, -0.165), lean=(0, 0, 0), sp=(-6, 12, 0), hd=(4, 14, 0), jaw=34, tg=0.6, bl=(1.18, 1.05, 0.78), tl=(-14, 24, 90), ts=0.95, **legs((0.380, -0.300, 0.190), (0.370, 0.270, 0.180), (20, 10, -20), (30, 10, -20)))
sb = lambda y, **k: key(SPINB, turn=(0, y, 0), **k)
mvs('dsmash', 'DownSmash', [(0, S(hip=(0, 0, 0.02), lean=(-6, 0, 0))), (4, key(SPINB, turn=(0, -34, 0), bl=(1.25, 1.05, 0.72), tl=(-6, -30, 60)), 'in'), (8, sb(-48, tl=(-6, -36, 70))), (11.4, sb(50, tl=(-12, -30, 90)), 'in'), (15, sb(180), 'lin'), (18, sb(360), 'lin'), (21, sb(540), 'lin'), (24, sb(720), 'lin'), (32, sb(812), 'out'),
                            (40, S(turn=(0, 770, 0), hip=(0.01, 0, -0.050), lean=(3, 0, 7), hd=(10, 12, 14), jaw=20, tg=0.9)), (49, S(turn=(0, 712, 0), hip=(0, 0, -0.03), lean=(0, 0, -5), hd=(4, -6, -10), tg=0.7)), (58, key(G, turn=(0, 720, 0)))])

# =====================================================================================================================
# In the air
# =====================================================================================================================
PUFF = S(hip=(0, 0, 0.05), lean=(-6, 0, 0), sp=(4, 0, 0), hd=(6, 0, 0), jaw=0, tg=0, ck=1.70, bl=(1.62, 1.34, 1.52), tl=(30, 0, 40), **legs((0.430, -0.300, 0.250), (0.420, 0.280, 0.240), (0, 18, -34), (10, 18, -34)))
DEFL = S(hip=(0, 0, 0.03), lean=(-10, 0, 0), sp=(-20, 0, 0), hd=(-16, 0, 0), jaw=48, tg=0.6, ck=0.82, bl=(0.84, 1.0, 0.82), tl=(-14, 0, 40), ts=0.7, **SPREAD)
mvs('nair', 'NeutralAir', [(0, key(AIR, bl=(1.15, 1.05, 1.12), ck=1.2, jaw=4)), (6, PUFF, 'out'), (8.4, key(PUFF, bl=(1.68, 1.36, 1.58))), (10, DEFL, 'hit'), (17, key(DEFL, lean=(-6, 0, 0))), (30, key(FALL, tg=0.9, jaw=24, sp=(8, 0, 0), hd=(10, 0, 0))), (46, AIR)], air=True, live=wiggle)
GAPE = S(hip=(0, 0.07, 0.05), lean=(-26, 0, 0), sp=(10, 0, 0), hd=(-22, 0, 0), jaw=52, tg=0.3, tl=(26, 0, 40), **TUCK)
SNAP = S(hip=(0, -0.090, 0.040), lean=(6, -8, 8), sp=(-14, 12, 0), hd=(12, 0, 0), jaw=0, tg=0, ck=1.35, tl=(-26, 0, 40), ts=0.8, bl=(0.94, 1.08, 0.96), **legs((0.290, -0.400, 0.170), (0.240, 0.440, 0.240), (20, 0, 0), (80, 0, 0)))
mvs('fair', 'ForwardAir', [(0, key(GAPE, jaw=30)), (5.5, GAPE, 'out'), (9.8, key(SNAP, jaw=54, hd=(-16, 0, 0), hip=(0, -0.045, 0.050), ck=0.95), 'in'), (12, SNAP, 'in'), (17, key(SNAP, lean=(16, 0, 0), sp=(6, 10, 0), hd=(14, 0, 0), tl=(24, 14, 40)), 'out'), (28, key(AIR, lean=(2, 0, 0), jaw=12, ck=1.2)), (42, AIR)], air=True, live=shake(13, 21, 7, 11))
BEND = S(hip=(0, 0.02, 0.05), lean=(8, -40, -8), sp=(4, -40, 0), hd=(8, -18, 0), jaw=4, tg=0, tl=(16, -56, 70), ts=0.5, **TUCK)
TAILW = S(hip=(0, 0.05, 0.05), lean=(14, 14, 0), sp=(-12, 16, 0), hd=(-12, 40, 0), jaw=34, tl=(-8, 12, 90), ts=1.0, **legs((0.300, -0.330, 0.170), (0.300, 0.180, 0.160), (30, 0, 0), (30, 0, 0)))
mvs('bair', 'BackAir', [(0, key(BEND, lean=(4, -20, -4))), (8, BEND, 'out'), (11.8, key(TAILW, lean=(12, -10, 0), tl=(-4, -34, 90)), 'in'), (14, TAILW, 'lin'), (18.5, key(TAILW, lean=(10, 34, 6), sp=(-6, 34, 0), tl=(4, 40, 80)), 'out'), (31, key(AIR, lean=(-6, 12, 0), tl=(12, 10, 40))), (44, AIR)], air=True)
CURLU = S(hip=(0, 0.02, 0.03), lean=(16, 0, 0), sp=(20, 0, 0), hd=(20, 0, 0), jaw=0, tg=0, ck=1.5, bl=(1.25, 1, 1.2), tl=(28, 0, 40), **TUCK)
JETU = S(hip=(0, 0.02, 0.05), lean=(-54, -8, 6), sp=(-20, 14, 0), hd=(-24, 0, 0), jaw=40, tg=0, ck=0.86, bl=(0.88, 1.04, 0.90), tl=(-30, 0, 40), ts=0.8, **legs((0.360, -0.260, 0.180), (0.330, 0.360, 0.160), (40, 0, 0), (70, 0, 0)))
mvs('uair', 'UpAir', [(0, key(CURLU, bl=(1.1, 1, 1.08))), (6, CURLU, 'out'), (10, JETU, 'hit'), (16, key(JETU, lean=(-60, 0, 0), hip=(0, 0.02, 0.015))), (29, key(FALL, lean=(-16, 0, 0), jaw=14)), (44, AIR)], air=True)
SOM = key(BALL, hip=(0, 0, 0.04))
CRACK = S(hip=(0, 0, 0.04), turn=(272, 0, 0), sp=(-16, 0, 0), hd=(10, 0, 0), jaw=36, tl=(-14, 0, 10), ts=1.0, **legs((0.350, -0.300, 0.160), (0.340, 0.230, 0.150), (30, 0, 0), (30, 0, 0)))
mvs('dair', 'DownAir', [(0, key(AIR, turn=(-8, 0, 0), jaw=8)), (5, key(SOM, turn=(-14, 0, 0)), 'out'), (10, key(SOM, turn=(96, 0, 0)), 'in'), (14.5, key(SOM, turn=(214, 0, 0), tl=(40, 0, 20), jaw=16), 'lin'), (17, CRACK, 'lin'), (21, key(CRACK, turn=(296, 0, 0), tl=(-30, 0, 10)), 'out'), (31, key(FALL, turn=(352, 0, 0)), 'io'), (52, key(AIR, turn=(360, 0, 0)))], air=True)

# =====================================================================================================================
# Swallowing people
# =====================================================================================================================
GRABB = key(CHOMP, hip=(0, -0.130, -0.030), jaw=54, ck=0.95, hd=(-13, 0, 0), sp=(-8, 0, 0), L=(0.340, -0.360, 0.082), R=(0.340, -0.360, 0.082), Lw=0, Rw=0)
GOTC = key(GRABB, jaw=0, ck=1.45, hd=(10, 0, 0), hip=(0, -0.100, -0.045))
mvs('grab', 'Grab', [(0, key(WIDE, jaw=30)), (4, WIDE, 'out'), (8, GRABB, 'in'), (11, GOTC, 'in'), (18, key(GOTC, hip=(0, -0.04, -0.05), jaw=8, ck=1.15)), (38, G)])
LEAPG = S(hip=(0, -0.130, 0.110), lean=(-4, 0, 0), sp=(-12, 0, 0), hd=(-12, 0, 0), jaw=54, tg=0.2, tl=(-16, 0, 40), ts=0.7, **REACH)
mvs('dashGrab', 'DashGrab', [(0, COIL), (6, key(COIL, jaw=30, hip=(0, 0.095, -0.075)), 'out'), (11, LEAPG, 'in'), (16, key(LEAPG, jaw=0, ck=1.45, hd=(12, 0, 0), hip=(0, -0.110, 0.040)), 'in'), (22, key(BSLIDE, jaw=2, tg=0, ck=1.4, hip=(0, -0.03, -0.16)), 'in'), (34, S(hip=(0, 0.02, -0.05), jaw=6)), (48, G)])
mvs('pivotGrab', 'PivotGrab', [(0, S(turn=(0, 150, 0), hip=(0, 0, 0.02), sp=(0, 24, 0), hd=(0, 20, 0), jaw=20, tl=(4, 30, 40))), (5.5, key(WIDE, turn=(0, 60, 0), hip=(0, 0.02, 0.03)), 'lin'), (10, key(GRABB, turn=(0, 0, 0)), 'in'), (13, GOTC, 'in'), (21, key(GOTC, hip=(0, -0.04, -0.05), jaw=8, ck=1.15)), (42, G)])
mvs('pummel', 'Pummel', [(0, FULL), (4, key(FULL, hip=(0.02, -0.01, -0.02), lean=(-7, 30, 8), sp=(0, 16, 0), hd=(0, 28, 16), jaw=4), 'out'), (10, key(FULL, hip=(-0.02, -0.01, -0.02), lean=(-7, -26, -8), sp=(0, -16, 0), hd=(0, -28, -16), jaw=4)), (16, key(FULL, hip=(0.02, -0.01, -0.02), lean=(-7, 24, 6), sp=(0, 12, 0), hd=(0, 24, 12))), (21, FULL)])
CHEEKS = key(BLOAT, bl=(1.12, 1.05, 1.08), ck=1.45, lean=(-20, 0, 0))
PTOO = key(SPEW, hip=(0, -0.110, -0.015), lean=(2, 0, 0), hd=(-10, 6, 8), ck=0.85)
mvs('fthrow', 'ForwardThrow', [(0, FULL), (10, CHEEKS, 'out'), (18, key(CHEEKS, lean=(-27, 0, 0), hip=(0, 0.125, -0.01), ck=1.6)), (22, PTOO, 'hit'), (25, key(PTOO, hip=(0, -0.130, -0.030), lean=(8, 0, 0), jaw=56), 'out'), (32, key(PTOO, hip=(0, 0.045, -0.02), lean=(-12, 0, 0), hd=(-4, 0, 0), jaw=34)), (42, S(hip=(0, 0.02, -0.03), lean=(3, 0, 0), jaw=16, tg=0.8)), (58, G)], live=shake(11, 20, 3, 13))
UPB = key(REAR, lean=(-84, 0, 0), hip=(0, 0.06, 0.09), jaw=46, hd=(-30, 0, 0), sp=(-14, 0, 0), ck=0.9)
mvs('bthrow', 'BackThrow', [(0, FULL), (8, key(DIP, ck=1.5), 'out'), (13, UPB, 'hit'), (18, key(UPB, lean=(-76, 0, 0), hip=(0, 0.04, 0.06)), 'out'), (27, S(hip=(0.02, 0, -0.050), lean=(6, -40, -6), sp=(0, -34, 0), hd=(-14, -40, 0), jaw=10, tl=(6, -56, 80), ts=0.6)),
                            (33.4, S(hip=(0, 0.02, -0.01), lean=(6, -4, 0), sp=(-6, 0, 0), hd=(-4, 10, 0), jaw=30, tl=(-10, -34, 90), ts=0.95), 'in'), (36, S(hip=(0, 0.035, -0.02), lean=(8, 14, 0), sp=(-10, 16, 0), hd=(-8, 40, 0), jaw=36, tl=(-14, 14, 90), ts=1.0), 'lin'), (41, S(hip=(0, 0.02, -0.03), lean=(2, 30, 4), sp=(0, 26, 0), tl=(4, 44, 70), ts=0.6), 'out'), (62, G)])
mvs('uthrow', 'UpThrow', [(0, FULL), (12, key(CHEEKS, hip=(0, 0.05, -0.10), lean=(4, 0, 0), hd=(16, 0, 0), bl=(1.35, 1.05, 1.15)), 'out'), (17, key(CHEEKS, hip=(0, 0.06, -0.11), lean=(6, 0, 0), hd=(18, 0, 0), bl=(1.40, 1.05, 1.18))), (20, key(REAR, lean=(-74, 0, 0), jaw=48, ck=0.85, bl=(0.95, 1, 0.98)), 'hit'),
                          (38, key(REAR, lean=(-78, 0, 0), jaw=44, ck=0.85, bl=(0.88, 1, 0.9))), (47, key(LANDS, hip=(0, 0, -0.10)), 'in'), (60, G)], live=shake(20, 37, 3.5, 13))
UPJ = S(hip=(0, 0, 0.460), lean=(-6, 0, 0), sp=(-14, 0, 0), hd=(-10, 0, 0), jaw=44, tg=0.6, bl=(1.12, 1.0, 1.05), tl=(24, 0, 40), **SPREAD)
mvs('dthrow', 'DownThrow', [(0, FULL), (6, key(CHEEKS, lean=(-10, 0, 0)), 'out'), (10, key(PSST, jaw=40, hd=(16, 0, 0), lean=(16, 0, 0)), 'in'), (15, key(SQUAT, jaw=10), 'io'), (19, key(LEAP, hip=(0, 0, 0.10), jaw=36), 'in'), (28, UPJ, 'out'), (31, key(UPJ, hip=(0, 0, 0.44), lean=(6, 0, 0))), (37, key(SPLAT, hip=(0, 0, 0.02), bl=(1.30, 1.08, 0.66)), 'in'),
                            (44, key(BOUNCE, hip=(0, 0, 0.09)), 'out'), (51, key(LANDS, hip=(0, 0, -0.08)), 'in'), (66, G)])

# =====================================================================================================================
# Getting up fighting
# =====================================================================================================================
bk = lambda y, r=180, **k: key(BACKD, turn=(0, y, r), tl=(-10, 26, 90), ts=0.95, **k)
mvs('getupAttack', 'GetUpAttack', [(0, BACKD), (6, bk(-40), 'out'), (11, bk(70), 'in'), (15, bk(180), 'lin'), (20.5, bk(360), 'lin'), (25, bk(480), 'lin'), (31, key(BACKD, turn=(0, 620, 214)), 'out'), (37, key(BACKD, turn=(0, 716, 90), sp=(6, 0, 0)), 'lin'), (42, key(LANDS, turn=(0, 720, 0)), 'out'), (48, key(G, turn=(0, 720, 0)))], ground=True)
mvs('getupAttackDown', 'GetUpAttackDown', [(0, FACED), (8, key(SPINB, turn=(0, -30, 0), ck=1.4, jaw=0, tg=0, bl=(1.4, 1.1, 0.95)), 'out'), (14, sb(120, bl=(1.0, 1.05, 0.8)), 'in'), (20, sb(300), 'lin'), (26, sb(392), 'out'), (34, S(turn=(0, 356, 0), hip=(0, 0, 0.02), jaw=20)), (46, key(G, turn=(0, 360, 0)))])
AHH = key(SEAT, hip=(0, 0.095, -0.050), lean=(-40, 0, 0), hd=(-22, 0, 0), jaw=30, tg=0.2)
mvs('getupAttackTrip', 'GetUpAttackTrip', [(0, SEAT), (6, key(AHH, jaw=20), 'io'), (10.5, AHH), (14, key(SPEW, hip=(0, -0.09, -0.06), hd=(4, 0, 0), jaw=30), 'hit'), (19, key(SPEW, hip=(0, -0.05, -0.05), jaw=12, hd=(12, 0, 0))), (28, S(hip=(0, 0.02, -0.04), jaw=4)), (40, G)], live=shake(17, 30, 6, 10))
HEADS = key(BSLIDE, off=(0, -1.00, 0.80), hip=(0, 0, -0.165), jaw=0, tg=0, hd=(6, 0, 0), ck=1.15, sit=0)
mvs('ledgeAttack', 'LedgeAttack', climb(17) + [(17, key(UP2, jaw=4), 'in'), (20.5, key(UP2, hip=(0, 0.05, -0.15), jaw=2)), (25, HEADS, 'in'), (32, key(HEADS, off=(0, -1.08, 0.80), bl=(1.2, 1.06, 0.74)), 'out'), (42, over(HITUP, 42, hip=(0, 0.02, -0.07))), (56, over(HITUP, 56))], air=True, live=lambda f, k: k.update(tl=k['tl'] + A(0, 20 * sin(TAU * f / 12) * (22 < f < 40), 0)))
lifted('LedgeAttack', *HITUP, down=22)

# =====================================================================================================================
# Specials
# =====================================================================================================================
SUCK = S(hip=(0, -0.020, -0.080), lean=(-3, 0, 0), sp=(-10, 0, 0), hd=(-14, 0, 0), jaw=56, tg=0, ck=0.88, tl=(16, 0, 40), bl=(1.05, 1, 1.02), L=(0.385, -0.330, 0.082), R=(0.385, -0.330, 0.082), la=(0.370, 0.265, 0.082), ra=(0.370, 0.265, 0.082))
mvs('nspecial', 'Inhale', [(0, key(SUCK, jaw=16, hip=(0, 0.02, -0.05))), (5, key(SUCK, hip=(0, 0.045, -0.055), lean=(-10, 0, 0)), 'out'), (8, SUCK, 'in'), (46, key(SUCK, bl=(1.34, 1.08, 1.22), hip=(0, 0.01, -0.06), ck=1.0)), (60, key(SUCK, jaw=20, bl=(1.2, 1.03, 1.1)))], live=shake(8, 48, 2.2, 15))
mvs('gulp', 'Gulp', [(0, key(SUCK, jaw=50)), (3, key(CHEEKS, hip=(0, 0.03, -0.03)), 'in'), (8, S(hip=(0, 0.04, -0.03), lean=(-24, 0, 0), hd=(-18, 0, 0), jaw=0, ck=1.35, bl=(1.1, 1, 1.1)), 'out'), (13, S(hip=(0, 0.03, -0.06), lean=(-8, 0, 0), hd=(12, 0, 0), jaw=0, ck=1.1, bl=(1.40, 1.10, 1.22)), 'in'), (26, key(FULL, bl=(1.28, 1.06, 1.16), ck=1.15))])
mvs('squirt', 'Squirt', [(0, key(CHEEKS, ck=1.3)), (3, key(CHEEKS, ck=1.45, lean=(-12, 0, 0))), (6, key(PTOO, hip=(0, -0.05, -0.02), jaw=20), 'in'), (13, S(hip=(0, 0.01, -0.03), jaw=8, hd=(6, 6, 10))), (30, G)])
mvs('spit', 'Spit', [(0, key(FULL, bl=(1.28, 1.06, 1.16))), (8, key(BLOAT, ck=1.7), 'out'), (10.4, key(BLOAT, ck=1.7, lean=(-27, 0, 0), hip=(0, 0.1, 0))), (13, key(SPEW, jaw=48, hip=(0, -0.115, -0.020)), 'hit'), (18, key(SPEW, hip=(0, 0.03, -0.05), lean=(-3, 0, 0), jaw=40), 'out'), (28, S(hip=(0, 0.05, -0.05), lean=(-10, 0, 0), jaw=4, ck=1.15)), (42, G)])
SURF = S(hip=(0, 0, 0.055), lean=(-15, 0, 0), sp=(-4, 0, 0), hd=(6, 0, 0), jaw=42, tg=0.9, bl=(1.16, 1.05, 0.84), tl=(8, 0, 40), ts=0.35, **legs((0.450, -0.390, 0.290), (0.420, 0.360, 0.220), (-14, 14, -26), (40, 14, -20)))
mvs('sspecial', 'WaveUp', [(0, SQUAT), (5, key(SQUAT, hip=(0, 0.01, -0.13)), 'out'), (9, key(UPJ, hip=(0, 0, 0.16)), 'out'), (12, key(SURF, hip=(0, 0, 0.10), lean=(-4, 0, 0)), 'in'), (18, key(SURF, bl=(1.24, 1.06, 0.76), hip=(0, 0, 0.02)), 'in'), (30, SURF)], air=True)


def surfing(n):
    def live(f, k):
        u = TAU * f / n
        k['hip'] = k['hip'] + A(0, 0, 0.018 * sin(u))
        k['lean'] = k['lean'] + A(3 * sin(u + 0.8), 0, 5 * sin(u))
        k['tl'] = k['tl'] + A(6 * cos(2 * u), 20 * sin(2 * u), 0)
        k['tgy'] = 14 * sin(2 * u)
        k['hd'] = k['hd'] + A(-2 * sin(2 * u), 0, -4 * sin(u))
        for q, ph in (('Lat', 0), ('Rat', np.pi)):
            k[q] = k[q] + A(0, 0, 0.030 * sin(2 * u + ph))
    return live


C['Finn_WaveRide'] = clip(40, [(0, SURF)], loop=True, air=True, live=surfing(40))
CLIP_OF['waveRide'] = ('Finn_WaveRide', round(2 / 40, 4))
mvs('waveOut', 'WaveOut', [(0, key(SQUAT, hip=(0, 0, -0.02))), (4, key(LEAP, jaw=42), 'out'), (12, key(AIR, lean=(-6, 0, 0), jaw=34)), (22, key(FALL, jaw=30)), (36, FALL)], air=True)
ROCKET = S(hip=(0, 0.0, 0.230), lean=(76, 0, 0), sp=(-6, 0, 0), hd=(8, 0, 0), jaw=46, tg=0, ck=0.88, bl=(1.0, 1.05, 0.96), tl=(-6, 0, 60), ts=0.9, **SWIM)
mvs('uspecial', 'WaterJet', [(0, SQUAT), (6, key(CHEEKS, hip=(0, 0.02, -0.06), bl=(1.40, 1.08, 1.2), hd=(18, 0, 0), lean=(8, 0, 0)), 'out'), (9.4, key(CHEEKS, hip=(0, 0.02, -0.03), bl=(1.45, 1.08, 1.22), hd=(26, 0, 0), lean=(20, 0, 0))), (12, key(ROCKET, lean=(66, 0, 0), hip=(0, 0, 0.16)), 'hit'), (36, ROCKET),
                             (46, key(FALL, lean=(18, 0, 0), jaw=30, hip=(0, 0, 0.09)), 'io'), (64, key(FALL, tg=0.9))], air=True, live=both(shake(12, 36, 2.5, 14), lambda f, k: k.update(tl=k['tl'] + A(0, 26 * sin(TAU * f / 10) * (10 < f < 40), 0))))
PLANE = S(hip=(0, 0, 0.05), lean=(3, 0, 0), sp=(-14, 0, 0), hd=(-14, 0, 0), jaw=46, tg=1.0, ck=1.1, bl=(1.20, 1.03, 1.06), tl=(20, 0, 40), ts=0.2, **legs((0.480, -0.390, 0.330), (0.470, 0.360, 0.320), (-20, 22, -36), (10, 22, -36)))
mvs('dspecial', 'BellyDrop', [(0, SQUAT), (4, key(LEAP, jaw=30), 'out'), (12, key(PLANE, hip=(0, 0, 0.12), lean=(-6, 0, 0)), 'out'), (16, PLANE, 'in'), (90, key(PLANE, lean=(4, 0, 0)))], air=True, live=wiggle)
mvs('bellySlam', 'BellySlam', [(0, SPLAT), (1, key(SPLAT, bl=(1.34, 1.10, 0.62)), 'lin'), (4, key(SPLAT, bl=(1.38, 1.10, 0.58)), 'out'), (12, key(BOUNCE, hip=(0, 0, 0.085)), 'out'), (18, key(SPLAT, bl=(1.14, 1.04, 0.82), hip=(0, 0, 0)), 'in'), (25, S(hip=(0, 0, 0.010), lean=(-6, 0, 0))), (34, G)])

# --- Powers and the ultimate ----------------------------------------------------------------------------------------------------------------
PF = lambda lean, z, hd, jaw=44: key(SPEW, lean=(lean, 0, 0), hip=(0, -0.09, z), hd=(hd, 0, 0), jaw=jaw, ck=0.85, bl=(1.05, 1.02, 1.0))
FILLA = key(BLOAT, bl=(1.6, 1.24, 1.46), ck=1.75, lean=(-26, 0, 0))
mvs('super1', 'BubbleBlitz', [(0, key(SUCK, jaw=30)), (6, key(SUCK, lean=(-20, 0, 0), hip=(0, 0.06, -0.02), hd=(-20, 0, 0)), 'out'), (18, FILLA), (24.5, key(FILLA, lean=(-32, 0, 0), hip=(0, 0.10, 0.01))), (28, PF(12, -0.085, 2), 'hit'), (33.5, key(BLOAT, bl=(1.35, 1.1, 1.2), ck=1.5, lean=(-18, 0, 0))), (38, PF(-2, -0.02, -10), 'in'),
                              (43, key(BLOAT, bl=(1.2, 1.05, 1.1), ck=1.45, lean=(-14, 0, 0), hip=(0, 0.06, -0.06))), (48, key(REAR, lean=(-44, 0, 0), hip=(0, -0.03, 0.05), jaw=46, ck=0.85), 'in'), (56, key(REAR, lean=(-48, 0, 0), hip=(0, -0.02, 0.055), jaw=34, ck=0.9)), (66, key(LANDS, tg=0.6, jaw=20), 'in'), (84, G)], live=shake(10, 25, 3, 14))
CBEND = S(hip=(0, 0, -0.02), lean=(2, 0, 8), sp=(0, 44, 0), hd=(4, 34, 10), jaw=36, tg=0.9, tl=(-6, 40, 70), ts=0.55)


def chase(a, b, turns, power=1.5, off=0.0):
    """Round and round after his own tail between frames a and b: his feet run, he leans in."""
    def live(f, k):
        u = np.clip((f - a) / (b - a), 0, 1)
        y = 360 * turns * u ** power
        k['turn'] = k['turn'] + A(0, y, 0)
        if a < f < b:
            q = paws(key(B), [(y / 120 + p) % 1.0 for p in (0, 0.5, 0.5, 0.0)], 0.45, 0.16, 0.070)
            for n in ('Lat', 'Rat', 'la', 'ra', 'Lf', 'Rf', 'lf', 'rf', 'Lt', 'Rt', 'lt', 'rt'):
                k[n] = q[n]
            k['hip'] = k['hip'] + A(0, 0, 0.022 * abs(sin(np.pi * y / 60)) ** 1.2)
    return live


mvs('super2', 'Whirlpool', [(0, G), (8, S(hip=(0, 0.01, -0.02), sp=(0, 34, 0), hd=(0, 44, 12), jaw=20, tg=0.4, tl=(0, 30, 50))), (14, CBEND, 'in'), (90, key(CBEND, lean=(4, 0, 16), sp=(0, 52, 0), hd=(4, 40, 10), jaw=48)), (96, key(SQUAT, hip=(0, 0, -0.11), jaw=6), 'out'), (100, key(LEAP, hip=(0, 0, 0.08), jaw=46), 'in'), (109, key(BALL, hip=(0, 0, 0.1)), 'out'),
                            (116, key(PLANE, hip=(0, 0, 0.12), jaw=54, bl=(1.1, 1.05, 1.05)), 'hit'), (134, key(FALL, tg=0.9, jaw=36)), (150, AIR)], air=True, live=chase(12, 94, 8, 1.55))
mvs('breaker', 'BigDeep', [(0, key(SUCK, jaw=40)), (7, FILLA, 'out'), (12.5, key(FILLA, lean=(-34, 0, 0), hip=(0, 0.11, 0.0))), (16, key(SPEW, jaw=56, hip=(0, -0.13, -0.02), hd=(-16, 0, 0)), 'hit'), (34, key(SPEW, jaw=52, hip=(0, -0.09, -0.04), hd=(-14, 0, 0))), (46, S(hip=(0, 0.05, -0.05), jaw=20, tg=0.7)), (70, G)], live=shake(16, 34, 4, 14))
mvs('breakerThrow', 'BigDeepThrow', [(0, key(SPEW, jaw=52)), (8, key(SQUAT, jaw=30), 'out'), (14, key(DIVE_ := S(hip=(0, 0, 0.20), lean=(52, 0, 0), sp=(-10, 0, 0), hd=(-6, 0, 0), jaw=34, tl=(-4, 0, 60), ts=0.9, **SWIM), hip=(0, 0, 0.34)), 'out'), (20, key(DIVE_, hip=(0, -0.05, 0.05), lean=(74, 0, 0)), 'in'), (31, key(LEAP, hip=(0, 0, 0.55), lean=(-40, 0, 0), jaw=50, tg=0.8), 'io'),
                                     (44, key(PLANE, hip=(0, 0, 0.62), lean=(-6, 0, 0)), 'out'), (58, key(SPLAT, tg=1, jaw=30, bl=(1.34, 1.1, 0.64)), 'in'), (66, key(BOUNCE, hip=(0, 0, 0.06)), 'out'), (73, key(SPLAT, tg=0.9, jaw=34), 'in'), (88, key(LOW, jaw=36, tg=0.8)), (96, G)], live=giggle(60, 96, 1.2))

# =====================================================================================================================
# Emotes
# =====================================================================================================================
LOOKUP = S(hip=(0, 0.04, -0.03), lean=(-20, 0, 0), sp=(-6, 0, 0), hd=(-24, 0, 0), jaw=8, tg=0, ck=1.3)
HOPU = S(hip=(0, 0, 0.210), lean=(-34, 0, 0), sp=(-8, 0, 0), hd=(-18, 0, 0), jaw=46, tg=0.3, tl=(-18, 0, 40), ts=0.4, **legs((0.340, -0.330, 0.200), (0.300, 0.290, 0.090), (20, 0, 0), (55, 0, 0)))
HOPC = key(HOPU, jaw=0, ck=1.15, hip=(0, 0, 0.19))
CR = key(SQUAT, hd=(-16, 0, 0), jaw=16, lean=(-8, 0, 0))


def hop(f, turn=0):
    return [(f, CR, 'io'), (f + 9, HOPU, 'out'), (f + 12, HOPC, 'in'), (f + 20, key(LANDS, hd=(-14, 0, 0), jaw=12), 'in')]


mvs('tauntUp', 'PopBubble', [(0, G), (8, key(CHEEKS, hd=(4, 0, 0)), 'io'), (14, key(LOOKUP, ck=1.5)), (34, key(LOOKUP, ck=0.95, hd=(-28, 0, 0)))] + hop(44) + hop(76) + hop(108) + [(133, S(hip=(0, 0.05, -0.03), lean=(-12, 0, 0), hd=(14, 0, 0), jaw=2, ck=1.2), 'out3'), (142, S(hd=(2, 0, 10), jaw=30, tg=0.8)), (170, G)],
    at=14, live=both(wag(170, 9, 0.8, 4), giggle(138, 168, 1.2)))
SLEEP = key(LOW, hip=(0, 0, 0), lean=(4, 6, 0), sp=(0, 14, 0), hd=(14, 12, 10), jaw=3, ck=1.12, bl=(1.20, 1.04, 0.80), tl=(-20, 26, 40), ts=0.5, L=((0.330, -0.500, 0.082), dict(f=(0, 8, 0))), R=((0.330, -0.500, 0.082), dict(f=(0, 8, 0))))


def snooze(f, k):
    if 50 < f < 168:
        w = min(1, (f - 50) / 12, (168 - f) / 5)
        s = sin(TAU * (f - 64) / 54)
        k['bl'] = k['bl'] * A(1 + 0.07 * s * w, 1, 1 + 0.09 * s * w)
        k['hd'] = k['hd'] + A(-3 * s * w, 0, 0)
        k['lean'] = k['lean'] + A(-1.5 * s * w, 0, 0)


mvs('tauntDown', 'Nap', [(0, G), (12, key(LOW, jaw=4)), (24, key(LOW, jaw=54, hd=(-20, 0, 0), tg=0.5, lean=(-6, 0, 0))), (34, key(LOW, jaw=48, hd=(-22, 0, 6), tg=0.4, lean=(-6, 0, 0))), (48, SLEEP), (170, SLEEP), (175, S(hip=(0, 0.02, 0.03), lean=(-10, 0, 0), hd=(-14, 0, 0), jaw=22, tl=(20, 0, 40), L=((0.31, -0.28, 0.12), {}), R=((0.31, -0.28, 0.12), {})), 'out3'),
                         (186, S(hd=(-2, -16, -8), jaw=10)), (210, G)], at=24, live=both(snooze, shake(188, 202, 6, 9)))
CURI = S(hip=(0.012, 0.0, -0.01), lean=(-6, 4, 4), hd=(-6, 10, 30), jaw=6, tg=0)
mvs('tauntSide', 'Glow', [(0, G), (10, CURI, 'out'), (28, key(CURI, hd=(-6, 14, 32))), (36, key(CURI, hd=(-6, -12, -28), jaw=20, tg=1)), (88, key(CURI, hd=(-8, -16, -30), jaw=24, tg=1, tgy=10)), (96, S(hd=(-4, 0, 8), jaw=34, tg=0.8)), (124, S(hd=(-4, 0, -6), jaw=34, tg=0.6)), (140, G)], at=40, live=both(wag(140, 8, 0.9, 3), giggle(94, 130, 1.3)))
DAZED = S(sit=1, hip=(0, 0.01, 0), lean=(0, 0, 0), hd=(8, 16, 16), jaw=30, tg=1, bl=(1.24, 1.06, 0.72), tl=(-16, 0, 40), ts=0.4, **legs((0.470, -0.350, 0.082), (0.460, 0.320, 0.082), (0, 28, 0), (0, 24, 0), w=0))
mvs('tauntLeft', 'TailChase', [(0, G), (12, S(sp=(0, 34, 0), hd=(2, 46, 14), jaw=8, tg=0, tl=(-2, 26, 60), ts=0.3)), (20, key(CBEND, hip=(0, 0.02, -0.06))), (28, CBEND), (94, key(CBEND, lean=(2, 0, 12))), (100, key(DAZED, turn=(0, 0, 0), bl=(1.32, 1.08, 0.64)), 'in'), (118, key(DAZED, hd=(6, -10, -12))), (130, G)], at=28,
    live=both(chase(24, 97, 5, 1.0), giggle(106, 128, 1.1)))

# =====================================================================================================================
# In, clapping, winning, losing, the trophy
# =====================================================================================================================
C['Finn_Entrance'] = clip(120, [(0, key(LEAP, off=(0, 1.5, -0.60), lean=(-50, 0, 0), jaw=30)), (16, key(PLANE, off=(0, 0.80, 0.62), lean=(-8, 0, 0), jaw=40), 'out'), (32, key(PLANE, off=(0, 0.18, 0.05), lean=(16, 0, 0)), 'in'), (35, key(SPLAT, off=(0, 0.10, 0), hip=(0, 0, 0), bl=(1.36, 1.1, 0.6)), 'lin'), (44, key(BOUNCE, off=(0, 0.03, 0), hip=(0, 0, 0.10)), 'out'),
                                 (52, key(SPLAT, off=(0, 0, 0)), 'in'), (62, S(hip=(0, 0, 0.02), jaw=10)), (80, S(hip=(0, 0, -0.01), jaw=30, tg=0.8)), (120, G)], live=both(shake(60, 78, 9, 9), wag(120, 7, 0.6, 2)))
SLAP0 = key(SITS, lean=(-24, 0, 0), hip=(0, 0.06, -0.03), jaw=30, L=((0.300, -0.330, 0.230), dict(f=(-10, 0, 0))), R=((0.300, -0.330, 0.230), dict(f=(-10, 0, 0))))
SLAP1 = key(SITS, lean=(-8, 0, 0), hip=(0, 0.05, -0.065), jaw=36, bl=(1.06, 1, 0.96), L=(0.300, -0.330, 0.082), R=(0.300, -0.330, 0.082))
C['Finn_Clap'] = clip(160, [q for i in range(8) for q in ((20 * i, SLAP0, 'out'), (20 * i + 8, SLAP1, 'in'), (20 * i + 12, SLAP1))], loop=True, live=wag(160, 8, 0.7, 4))
HOWL = key(SEAT, hip=(0, 0.10, -0.065), lean=(-52, 0, 0), hd=(-30, 0, 0), jaw=46, tg=0, ck=0.95, bl=(1.05, 1, 1.05))
C['Finn_Victory_Howl'] = clip(110, [(0, G), (14, key(BLOAT, bl=(1.5, 1.2, 1.38), ck=1.7), 'io'), (24, key(BLOAT, lean=(-28, 0, 0), bl=(1.55, 1.2, 1.4), ck=1.7)), (32, HOWL, 'out'), (90, key(HOWL, lean=(-55, 0, 0), jaw=50)), (110, key(HOWL, jaw=40))], live=shake(32, 92, 2.5, 13))
C['Finn_Victory_HowlHold'] = clip(96, [(0, key(SEAT, hip=(0, 0.10, -0.065), lean=(-36, 0, 0), hd=(2, 0, 0), jaw=34, tg=0.9))], loop=True, live=wag(96, 6, 0.8, 2))
C['Finn_Victory_Chase'] = clip(120, [(0, S(sp=(0, 34, 0), hd=(2, 46, 14), jaw=20, tl=(-2, 26, 60), ts=0.3)), (10, CBEND), (92, key(CBEND, lean=(2, 0, 12))), (99, key(DAZED, bl=(1.34, 1.08, 0.62)), 'in'), (120, DAZED)], live=chase(4, 96, 6, 0.9))
C['Finn_Victory_ChaseHold'] = clip(120, [(0, DAZED)], loop=True, live=both(wag(120, 5, 0.5, 3), lambda f, k: k.update(tgy=12 * sin(TAU * f / 40), hd=k['hd'] + A(0, 14 * sin(TAU * f / 120), 12 * sin(TAU * f / 120 - 0.5)))))
C['Finn_Victory_Surf'] = clip(90, [(0, key(SURF, off=(0, 2.6, 0.16))), (44, key(SURF, off=(0, 0.20, 0.16)), 'out'), (52, key(UPJ, off=(0, 0.05, 0), hip=(0, 0, 0.42)), 'out'), (62, key(SPLAT, off=(0, 0, 0), hip=(0, 0, 0)), 'in'), (74, S(hip=(0, 0, 0.02))), (90, key(SITS, jaw=36, tg=0.8))], air=False, live=wag(90, 7, 0.6, 1))
C['Finn_Victory_SurfHold'] = clip(96, [(0, key(SITS, jaw=36, tg=0.8))], loop=True, live=wag(96, 6, 1.1, 2))
SADD = key(SLEEP, sp=(0, 4, 0), hd=(16, 4, 0), lean=(4, 4, 0), jaw=2, ck=0.98, tl=(-34, 6, 40), ts=0.8)
C['Finn_Defeat'] = clip(160, [(0, SADD), (46, key(SADD, hd=(12, -10, -6))), (74, key(SADD, hd=(16, -4, 2))), (118, key(SADD, hd=(12, -12, -8)))], loop=True, live=breathe(160, 1.6, 2))
CUPUP = key(SEAT, hd=(24, 0, 0), jaw=20, tg=0.7, ck=1.1)              # sitting up like a good boy, the cup on top of his head, grinning
C['Finn_Trophy'] = clip(60, [(0, key(CUPUP, lean=(-24, 0, 0), hip=(0, 0.07, -0.09), hd=(12, 0, 0), jaw=6, tg=0)), (20, key(CUPUP, lean=(-22, 0, 0), hip=(0, 0.07, -0.11), hd=(16, 0, 0), jaw=4, tg=0, bl=(1.2, 1.0, 1.16))), (38, key(CUPUP, lean=(-41, 0, 0), jaw=34), 'out'), (60, CUPUP)])
C['Finn_TrophyHold'] = clip(150, [(0, CUPUP)], loop=True, live=lambda f, k: k.update(lean=k['lean'] + A(1.5 * sin(TAU * f / 75), 4 * sin(TAU * f / 150), 4 * sin(TAU * f / 75 + 1)), jaw=k['jaw'] + 5 * sin(TAU * f / 75), hip=k['hip'] + A(0.02 * sin(TAU * f / 75 + 2), 0, 0), tl=k['tl'] + A(0, 24 * sin(TAU * f / 30), 0)))

# =====================================================================================================================
# Under the sea (the ultimate's cutscene)
# =====================================================================================================================
SEA = S(hip=(0, 0, 0.03), lean=(0, 0, 0), sp=(0, 0, 0), hd=(-6, 0, 0), jaw=34, tg=0.2, tl=(0, 0, 0), ts=0.95, bl=(0.97, 1.03, 0.97), **SWIM)
C['Finn_Swim'] = clip(40, [(0, SEA)], loop=True, air=True, live=swim(40, 1, 1.25))
C['Finn_SwimFast'] = clip(20, [(0, key(SEA, jaw=42, tg=0.8))], loop=True, air=True, live=swim(20, 1, 0.9))
C['Finn_SwimTwirl'] = clip(48, [(0, SEA), (48, key(SEA, turn=(0, 0, 360)), 'lin')], air=True, live=swim(48, 2, 0.8))
C['Finn_SwimLaugh'] = clip(60, [(0, key(FALL, lean=(-10, 0, 0), jaw=34, tg=0.4))], loop=True, air=True, live=both(lambda f, k: k.update(tl=k['tl'] + A(0, 22 * sin(TAU * f / 30), 0), hip=k['hip'] + A(0, 0, 0.02 * sin(TAU * f / 60))), lambda f, k: k.update(jaw=k['jaw'] + 6 * sin(TAU * f / 10), lean=k['lean'] + A(2.6 * sin(TAU * f / 10), 0, 5 * sin(TAU * f / 60)))))
