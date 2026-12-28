"""Taunts, and waiting on his platform. All of them to the camera, none of them for its benefit."""
from basics import *
from breaker import CAM
from grabs import SQUAT
from ways import SAT

C0 = -58
FACED = S(turn=(0, C0, 0), hip=(0, 0, -0.016), hd=(8, C0, 0), poke=0.0, **SQUAT)
# --- up: cracks one fist, then the other, then his neck --------------------------------------------------------------------------------------------------------------------
FIST_IN = lambda side, press: aim(key(FACED, hip=(0.010 * side, 0, -0.030 - 0.012 * press), lean=(6 + 3 * press, 0, 3 * side), ch=(4 + 4 * press, 6 * side, 3 * side), hd=(16, C0 + 6 * side, 5 * side), poke=-0.030 - 0.03 * press, shup=0.010 * press),
    **{'L' if side > 0 else 'R': ((-0.42, -0.92, -0.52 - 0.06 * press), 0.300 - 0.02 * press, 'across', dict(f=(-0.95, -0.25, 0.05), p=(-0.1, 0.4, -0.9), e=(0.9, 0, -0.2), c=1.0)),
       'R' if side > 0 else 'L': ((-0.62, -0.92, -0.46 - 0.04 * press), 0.315 - 0.02 * press, 'across', dict(f=(-0.62, -0.55, 0.55), p=(-0.75, 0.10, -0.60), e=(0.9, 0, -0.2), c=0.45))})
NECK = lambda s: key(FACED, hd=(10, C0 + 4 * s, 26 * s), nk=(0, 0, 6 * s), lean=(3, 0, -4 * s), poke=0.030, L=arm('fist_', at(0.020, -0.020, 0.0)), R=arm('fist_', at(0.020, -0.010, 0.0)))
mvs('tauntUp', 'TauntKnuckles', [(0, start(FIST_IN(1, 0), .5)), (18, FIST_IN(1, 0)), (34, key(FIST_IN(1, 0), poke=-0.045)), (40, FIST_IN(1, 1), 'in'), (47, FIST_IN(1, .7), 'out'), (62, FIST_IN(-1, 0)), (70, FIST_IN(-1, 0)), (75, FIST_IN(-1, 1), 'in'), (82, FIST_IN(-1, .7), 'out'), (94, NECK(1)), (98, key(NECK(1), hd=(12, C0 + 4, 31)), 'in'), (107, NECK(-.8)), (118, FACED), (128, G)], left=True, live=both(strain(34, 47, .002), strain(70, 82, .002)))
# --- down: sits, folds his arms, looks at you ------------------------------------------------------------------------------------------------------------------------------------
SEAT = aim(key(SAT, turn=(0, C0, 0), hip=(0, 0.060, -0.216), lean=(-6, 0, 0), sp=(8, 0, 0), ch=(8, 0, 0), hd=(10, C0, 0), poke=-0.020), L=((-0.45, -0.92, -0.56), 0.320, 'across', dict(f=(-0.95, 0.10, 0.15), p=(0.1, 0.9, -0.3), c=0.5)), R=((-0.50, -0.95, -0.44), 0.335, 'across', dict(f=(-0.95, 0.10, 0.15), p=(0.1, 0.9, -0.3), c=0.5)))


def glare(f, k):
    if 44 <= f <= 158:
        q = min(1, (f - 44) / 10, (158 - f) / 10)
        b = breath((f - 44) / 57)
        k['ch'] = k['ch'] + A(-2.2 * q * b, 0, 0)
        k['shup'] += 0.004 * q * breath((f - 44) / 57 - 0.1)
        tap = max(0.0, sin(TAU * (f - 44) / 14.25)) * (1 if 84 < f < 142 else 0)            # (one foot has had enough of waiting)
        k['rf'] = k['rf'] + A(-13 * q * tap, 0, 0)


mvs('tauntDown', 'TauntSit', [(0, start(key(SEAT, lean=(10, 0, 0)), .35)), (14, S(turn=(0, C0 * .8, 0), hip=(0, 0.050, -0.110), lean=(22, 0, 0), sp=(8, 0, 0), ch=(4, 0, 0), hd=(14, C0 * .8, 0), poke=-0.030, L=arm('limp', at(0.040, -0.120, 0.060)), R=arm('limp', at(0.040, -0.100, 0.060)), **SQUAT)), (28, key(SEAT, L=arm('flop', (0.480, -0.200, 0.560)), R=arm('flop', (0.480, -0.180, 0.540)), poke=-0.070, shup=-0.008), 'in'), (33, key(SEAT, poke=-0.060, sp=(12, 0, 0)), 'out'), (44, SEAT),
    (72, key(SEAT, hd=(12, C0 - 5, 0), poke=0.030)), (108, key(SEAT, hd=(14, C0 + 4, 5), poke=0.044)), (120, key(SEAT, hd=(6, C0, 0), poke=0.030, shup=0.010)), (126, key(SEAT, hd=(16, C0, 0), poke=0.010, shup=-0.004), 'in'), (152, SEAT), (168, S(turn=(0, C0 * .6, 0), hip=(0, 0.020, -0.120), lean=(26, 0, 0), sp=(8, 0, 0), ch=(6, 0, 0), hd=(12, C0 * .5, 0), poke=-0.060, L=arm('fist_', at(0.030, -0.100, 0.020)), R=arm('fist_', at(0.030, -0.080, 0.010)), **SQUAT)), (190, key(G, poke=0.010))], left=True, live=both(glare, quake(29, 40, .006)))
# --- side: picks a piece off his own brace, looks at it, and gets rid of it ---------------------------------------------------------------------------------------------------------------------
PICK = aim(key(FACED, lean=(8, 0, 3), ch=(5, 6, 3), hd=(24, C0 + 12, 4), poke=0.010), L=((-0.10, -0.95, -0.66), 0.300, 'across', dict(f=(-0.8, -0.5, 0.2), c=0.9)), R=((-0.95, -0.80, -0.46), 0.350, 'across', dict(f=(-0.9, -0.3, -0.1), p=(0.1, 0.3, -0.95), c=0.7)))
SEE = aim(key(FACED, lean=(2, 0, -3), ch=(0, -6, -2), hd=(12, C0 - 14, -8), poke=0.036), R=((0.10, -0.90, 0.42), 0.260, 'curl_', dict(f=(-0.1, -0.35, 0.95), p=(-0.75, 0.6, 0.1), c=0.72)))
WINDF = aim(key(SEE, lean=(0, -6, -4), ch=(-2, -12, -4), hd=(10, C0 - 10, -6), poke=0.010), R=((0.22, -0.72, 0.52), 0.250, 'curl_', dict(f=(0.0, 0.1, 1.0), p=(-0.75, 0.6, 0.1), c=0.95)))
FLICK = aim(key(SEE, lean=(5, 10, 2), ch=(3, 14, 3), hd=(8, C0 + 10, 2), poke=0.020), R=((0.55, -0.90, 0.24), 0.385, 'reach', dict(f=(0.45, -0.9, 0.1), p=(-0.3, -0.1, -0.95), c=0.05)))
mvs('tauntSide', 'TauntFlick', [(0, start(PICK, .5)), (16, PICK), (24, key(PICK, poke=-0.010)), (28, key(PICK, Rat=PICK['Rat'] + A(0.050, 0.010, 0.050)), 'in'), (42, SEE), (60, key(SEE, hd=(16, C0 - 16, -12), Rf=SEE['Rf'] + A(0.3, 0, 0))), (67, WINDF), (74, FLICK, 'in'), (80, key(FLICK, lean=(6, 12, 3)), 'out'), (98, key(FACED, hd=(12, C0 + 14, 0), L=arm('across', (0.140, -0.380, 0.560)), R=arm('across', (0.150, -0.400, 0.600)))), (106, key(FACED, hd=(12, C0 + 14, 0), L=arm('across', (0.120, -0.400, 0.600)), R=arm('across', (0.170, -0.360, 0.540)))), (114, key(FACED, hd=(12, C0 + 8, 0), L=arm('across', (0.140, -0.380, 0.550)), R=arm('across', (0.150, -0.390, 0.600)))), (130, key(FACED, turn=(0, C0 * .5, 0), hd=(8, C0 * .5, 0))), (150, G)], left=True)
# --- back on his platform: works his neck in and out, settles the lid ------------------------------------------------------------------------------------------------------------------------------------
add('Respawn', 150, [(0, key(G, poke=-0.090, hd=(12, 0, 0), hip=(0, 0, -0.040))), (24, key(G, poke=-0.070, hd=(12, 0, 0), hip=(0, 0, -0.044))), (44, key(G, poke=0.060, hd=(2, 0, 10), nk=(-4, 0, 0))), (62, key(G, poke=0.056, hd=(2, 0, -12), nk=(-4, 0, 0))), (76, key(G, poke=0.010, shup=0.026, ch=(-6, 0, 0), L=arm('fist_', at(0.040, 0.0, 0.030)), R=arm('fist_', at(0.040, 0.010, 0.030)))), (82, key(G, poke=-0.030, shup=-0.008, hip=(0, 0, -0.050), hd=(14, 0, 0)), 'in'), (100, G), (130, key(G, poke=-0.050, hd=(9, 0, 0)))], loop=True)
