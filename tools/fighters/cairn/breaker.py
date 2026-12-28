"""Tier 2, Circuit Breaker. He roars; turns to the camera and his knees go; down on all fours with the shell up; it grows; and from then on he is a gun
with a turtle under it. BreakerAim is not played: the game holds it at where his back points (0 across to his right, 0.5 up, 1 across to his left)."""
from basics import *
from ground import BALLED
from grabs import SQUAT

CAM = -65
IN_ = S(hip=(0, 0.070, -0.090), lean=(-2, 8, 0), sp=(-4, 0, 0), ch=(-10, 0, 0), nk=(12, 0, 0), hd=(10, 0, 0), poke=-0.070, L=arm('cocked', (0.460, 0.060, 0.540)), R=arm('cocked', (0.460, 0.080, 0.520)), **SQUAT)
ROAR = aim(S(hip=(0, -0.080, -0.060), lean=(16, -30, 0), sp=(2, 0, 0), ch=(-10, 0, 0), nk=(-14, 0, 0), hd=(-12, -14, 0), poke=0.078, shell=(-9, 0, 0), shup=0.026, la=(0.246, -0.090, 0.080), lf=(0, 12, 0), ra=(0.246, 0.060, 0.080), rf=(0, 18, 0), lk=(0.8, -1, 0), rk=(0.8, -1, 0)), L=((0.82, -0.10, 0.62), 0.375, 'raise', dict(f=(0.25, -0.35, 0.95), p=(-0.45, -0.85, 0.1), e=(0.7, 0.4, -0.8), c=0.35)), R=((0.82, -0.05, 0.58), 0.375, 'raise', dict(f=(0.25, -0.35, 0.95), p=(-0.45, -0.85, 0.1), e=(0.7, 0.4, -0.8), c=0.35)))
SPENT = S(turn=(0, CAM, 0), hip=(0.020, 0.010, -0.050), lean=(12, 0, 5), sp=(6, 0, 0), ch=(8, 0, 4), nk=(-2, 0, 0), hd=(20, CAM, 8), poke=-0.020, L=arm('limp', at(0.030, -0.060, 0.010)), R=arm('limp', at(0.030, -0.030, 0.010)), la=(0.226, -0.040, 0.080), ra=(0.226, 0.030, 0.080))
SHIN = dict(la=(0.226, 0.190, 0.074), lf=(62, 6, 0), lt=-50, ra=(0.226, 0.206, 0.074), rf=(62, 6, 0), rt=-50, lk=(0.30, -0.7, -1.0), rk=(0.30, -0.7, -1.0))
KNEEL = S(turn=(0, CAM, 0), sit=1, hip=(0, 0.030, -0.152), lean=(6, 0, 0), sp=(8, 0, 0), ch=(10, 0, 0), nk=(-4, 0, 0), hd=(24, CAM, 4), poke=-0.030, shup=-0.008, L=arm('limp', (0.390, -0.150, 0.215), w=1, f=(0.10, -0.60, -0.75)), R=arm('limp', (0.395, -0.135, 0.210), w=1, f=(0.10, -0.60, -0.75)), **SHIN)
ALL4 = S(turn=(0, CAM, 0), sit=1, hip=(0, 0.110, -0.140), lean=(58, 0, 0), sp=(8, 0, 0), ch=(2, 0, 0), nk=(-44, 0, 0), hd=(4, CAM, 0), poke=-0.030, L=arm('floor_', (0.330, -0.360, 0.104), w=1), R=arm('floor_', (0.340, -0.345, 0.104), w=1), **SHIN)
HEAVE = key(ALL4, hip=(0, 0.110, -0.158), poke=-0.110, hd=(18, CAM, 0), shell=(5, 0, 0), sp=(14, 0, 0))
GROWN = key(ALL4, hip=(0, 0.106, -0.120), poke=0.030, hd=(-6, CAM, 0), shell=(-5, 0, 0), shup=0.020, sp=(2, 0, 0))
BRACED = key(ALL4, hip=(0, 0.112, -0.146), poke=-0.060, hd=(10, CAM, 0))


def roar(f, k):
    if 21 <= f <= 58:
        q = min(1, (f - 21) / 3, (59 - f) / 10)
        k['hd'] = k['hd'] + A(2.2 * q * sin(TAU * 11 * f / 60), 5 * q * sin(TAU * 1.6 * f / 60), 1.6 * q * sin(TAU * 13 * f / 60))
        k['shup'] += 0.006 * q * (1 + sin(TAU * 11 * f / 60 + 1))
        k['hip'] = k['hip'] + A(0.002 * q * sin(TAU * 13 * f / 60), 0, 0.002 * q * sin(TAU * 11 * f / 60))


mvs('breaker', 'CircuitBreaker', [(0, start(IN_, .6)), (12, IN_), (16, key(IN_, hip=(0, 0.080, -0.104), poke=-0.090)), (22, ROAR, 'lin'), (26, key(ROAR, poke=0.092, ch=(-14, 0, 0)), 'out'), (52, key(ROAR, hip=(0, -0.070, -0.072), poke=0.070)),
    (64, key(SPENT, turn=(0, CAM * .55, 0), hd=(14, CAM * .8, 4))), (74, SPENT, 'io'), (82, key(SPENT, hip=(0.0, 0.020, -0.020), lean=(4, 0, -4), hd=(26, CAM, -4))), (90, key(KNEEL, hip=(0, 0.030, -0.160), poke=-0.060), 'in3'), (95, key(KNEEL, hd=(30, CAM, 4)), 'out'), (104, key(KNEEL, lean=(2, 0, -3), hd=(18, CAM, -5))),
    (113, key(ALL4, hip=(0, 0.110, -0.152), poke=-0.070), 'in'), (118, ALL4, 'out'), (128, HEAVE), (134, GROWN, 'in'), (142, HEAVE), (149, key(GROWN, shup=0.030, poke=0.050), 'in'), (158, HEAVE), (165, key(GROWN, shup=0.040, poke=0.060), 'in'), (180, key(BRACED, shell=(3, 0, 0))), (196, BRACED)], left=True, wind=16, lead=(0.6, 1.0, 1.4, 1.9), live=both(roar, strain(119, 172, .004), quake(90, 100, .006), quake(113, 122, .006)))


def aimed(u, kick=0.0):
    """His back pointed across the screen: u -1 to his right, 0 straight up, 1 to his left. He goes over on the edge of the shell, that arm folded under him."""
    q = abs(u)
    s = 1 if u > 0 else -1                                                              # (rolling to his left puts his back over to his left)
    up, dn = ('R', 'r'), ('L', 'l')
    k = key(BRACED, turn=(0, CAM, 62 * u), sp=(8 - 4 * q, 0, 12 * u), ch=(2, 0, 11 * u), hd=(10, CAM, 18 * u), hip=(0, 0.112, -0.146 + 0.010 * q), poke=-0.060 + 0.02 * kick, shell=(4 * kick, 0, 7 * u), shup=-0.012 * kick)
    lo = aim(key(k), **{'L' if u > 0 else 'R': ((-0.22, -1.0, 0.30), 0.385, 'floor_', dict(f=(-0.05, -0.98, 0.20), p=(0.75, -0.10, -0.65), e=(-0.2, 0.3, 0.9), c=0.2))}) if q > 0.02 else k
    m = key(k)
    for h, leg, side in (('L', 'l', 1), ('R', 'r', -1)):
        under = side == s
        if q > 0.02 and under:                                                         # the side he is on: folded in under him
            for n in ('at', 'f', 'p', 'e', 'c', 'w', 'ext', 'form'):
                m[h + n] = k[h + n] + (lo[h + n] - k[h + n]) * min(1, 1.4 * q)
            m[leg + 'a'] = k[leg + 'a'] + A(-0.080, -0.170, 0.150) * min(1, 1.8 * q)
        else:                                                                          # the other: hangs in front of him
            m[h + 'at'] = k[h + 'at'] + A(0.010, 0.020, 0.080) * q
            m[leg + 'a'] = k[leg + 'a'] + A(0.020, -0.060, 0.030) * q
    return m


AIMS = [(60 * i / 8, aimed(-1 + 2 * i / 8), 'lin') for i in range(9)]
C['Cairn_BreakerAim'] = clip(60, AIMS)
C['Cairn_BreakerAimLeft'] = clip(60, [(f, flip(aimed(-(-1 + 2 * f / 60))), e) for f, _, e in AIMS])            # (0 is still across the screen the same way)
CLIP_OF['breakerAim'], CLIP_OF['breakerAimLeft'] = ('Cairn_BreakerAim', 0.5), ('Cairn_BreakerAimLeft', 0.5)
# a shot going off: played over the aim
add('BreakerShot', 16, [(0, aimed(0)), (2.5, aimed(0, 1.0), 'out'), (9, aimed(0, -0.35)), (16, aimed(0))])
mvs('breakerEnd', 'BreakerEnd', [(0, BRACED), (6, key(BRACED, hip=(0, 0.110, -0.166), poke=0.010, hd=(34, CAM, 6), lean=(62, 0, 0))), (24, key(BRACED, hip=(0, 0.110, -0.162), poke=0.004, hd=(30, CAM, 9))), (36, key(KNEEL, lean=(26, 0, 0), hd=(16, CAM, 0), L=arm('floor_', (0.330, -0.330, 0.104), w=1), R=arm('floor_', (0.340, -0.310, 0.104), w=1))),
    (48, S(turn=(0, CAM * .7, 0), hip=(0, 0.020, -0.130), lean=(28, 0, 0), sp=(8, 0, 0), ch=(6, 0, 0), nk=(-8, 0, 0), hd=(14, CAM * .5, 0), poke=-0.050, L=arm('fist_', at(0.030, -0.110, 0.030)), R=arm('fist_', at(0.030, -0.080, 0.020)), **SQUAT), 'io'), (60, S(turn=(0, CAM * .15, 0), hip=(0, 0, -0.040), lean=(10, 0, 0), sp=(3, 0, 0), ch=(4, 0, 0), hd=(9, 0, 0), poke=-0.050)), (72, key(G, poke=0.012), 'out')], left=True, live=grumble(8, 26, 5, hz=3))
