"""Kroakus's moves: each is as long as the move is (moves.py), its blow on the first frame that hits. What the owner asked of each is in
docs/kroakus-moveset.md. His way of striking: a small early wind-up, one frame-long snap to a long straight line, a hold of a few frames
dead still, then the open hand comes up in front of him before the rest of him does. His weapons really leave their places: a hand goes to
the grip, the weapon comes with it (kl, kr: knives; ku: kunai; cr: crescent), and it's put back before he's done."""
from states import *  # noqa: F401,F403
from states import AIR, BALL_, BRAKE, COIL, C, CLIP_OF, DNB, FALL, FLK, G, GH, HG, K, LEAP, PERCH, PULL, PUSH, RUN0, S, SITUP, STAND, STATES, UPB, W, X, w
from motion import mix, place
from moves import M as MOVES, impact
from poser import M as SIDE, unit



HIPS, LEGS = ('hip', 'lean', 'turn'), ('la', 'lf', 'lk', 'lt', 'lw', 'ra', 'rf', 'rk', 'rt', 'rw')
BACK, HEAD = ('sp', 'ch'), ('nk', 'hd', 'headw')
hand = lambda h: tuple(h + q for q in ('at', 'f', 'p', 'e', 'c', 'w', 'ext'))
KICKS = {'dashAttack', 'bair', 'uair', 'chainKick', 'chainReel', 'bthrow', 'uthrow', 'getupAttack', 'getupAttackTrip', 'ledgeAttack', 'dairSlam'}
LEFTIES = {'jab2', 'pummel'}


def whip(move, keys, hit):
    """Puts a beat inside the blow: his hips are nearly there first, then his back, then whatever strikes; his other hand and his eyes
    get there just after. (An interpolated key pose moves the whole of him at once.)"""
    i = next((i for i in range(1, len(keys)) if abs(keys[i][0] - hit) < 1.01 and len(keys[i]) > 2 and keys[i][2] in ('in', 'lin', 'hit')), None)
    while i and i > 1 and keys[i][0] - keys[i - 1][0] < 2:
        i -= 1                                                        # (the release is a frame of its own)
    if not i or keys[i][0] - keys[i - 1][0] < 2:
        return keys
    (f0, a, *_), (f1, b, *_) = keys[i - 1], keys[i]
    kick, o = move in KICKS, 'R' if move in LEFTIES else 'L'
    early, mid, late, near = mix(a, b, 0.86), mix(a, b, 0.52), mix(a, b, 0.14), mix(a, b, 0.70)
    lead, land = dict(a), dict(b)
    for ks, q in ((HIPS, early), (BACK, early if kick else mid), (LEGS, late if kick else early), (HEAD, mid), (hand('L') + hand('R'), late)):
        lead.update({n: q[n] for n in ks})
    if kick:                                                          # (the foot he stands on goes with his hips)
        lead.update({n: early[n] for n in ('la', 'lf', 'lk', 'lt', 'lw')})
        lead.update({n: mid[n] for n in hand('L') + hand('R')})
    for ks in ((hand('L') + hand('R')) if kick else hand(o), HEAD):
        land.update({n: near[n] for n in ks})
    out = keys[:i] + [(f1 - min(1.5, 0.45 * (f1 - f0)), lead, 'io'), (f1, land, 'out')]
    rest = keys[i + 1:]
    return out + ([] if rest and rest[0][0] - f1 < 2.6 else [(f1 + 2, b, 'out')]) + rest


GLANCES = {'bair', 'wallCling', 'tauntUp', 'tauntDown', 'tauntSide', 'tauntLeft'}         # (moves he really looks away in)


def mvs(move, name, keys, total=None, at=None, **kw):
    """His eyes stay on whoever he's hitting, however far his body turns."""
    n = total or MOVES[move]['total']
    if move not in GLANCES:
        keys = [(q[0], key(q[1], hd=tuple(q[1]['hd'] * A(1, 0.15, 1))) if q[1]['headw'] == 1 else q[1], *q[2:]) for q in keys]
    hit = impact(MOVES[move]) if at is None else at
    if MOVES[move].get('hitboxes') or move in ('grab', 'pivotGrab', 'dashGrab', 'pummel', 'fthrow', 'bthrow', 'uthrow', 'chainThrow', 'sspecial', 'recall'):
        keys = whip(move, keys, hit)
    C['Kroakus_' + name] = clip(n, keys, **kw)
    CLIP_OF[move] = ('Kroakus_' + name, round(hit / n, 4))


def kn(at, stick, fingers, e=(0.8, 0.5, 0.0), w=0.0):
    """A hand holding a knife (or the kunai) that points along `stick`, its fingers pointing along `fingers` (left-hand numbers)."""
    return ('guard', at, dict(grip(stick, fingers), e=e, w=w))


def rim(at, out, flat, e=(0.8, 0.5, 0.0), c=0.9, w=0.0):
    """The crescent held by its ring: its middle lies `out` past the hand, its flat side faces `flat`."""
    return ('guard', at, dict(f=out, p=flat, e=e, c=c, w=w))


def aim(k, side, way, reach=0.283, **hand):
    """The key pose with an arm out along `way` (in the world, left-hand numbers), so a blow goes straight ahead however he's turned.
    stick= / fingers=: which way a held weapon points; f=, p=: which way the fingers point and the palm faces."""
    m = SIDE['.l' if side == 'L' else '.r']
    at = in_chest(place(k), A(0.122, 0.010, 0.700) * m) * m + unit(way) * reach                   # (from his shoulder)
    if 'stick' in hand:
        hand.update(grip(hand.pop('stick'), hand.pop('fingers')))
    return key(k, **{side: ('guard', at, dict(e=(0.8, 0.5, 0.0), w=1.0, **hand))})


FWD = (0.04, -1, 0.0)
GRL = ('draw', (0.120, -0.150, 0.550), dict(c=0.9))                      # a hand closed on the grip at his hip
GRB = ('back', (0.090, 0.060, 0.780), dict(f=(-0.5, 0.75, -0.3), p=(-0.5, 0.2, 0.8), e=(0.9, 0.2, 0.7), c=0.8))     # reaching over his shoulder for the crescent
HIPR = ('side', (0.150, 0.010, 0.520), dict(f=(-0.85, 0.2, -0.5), p=(0, 0.6, -0.6), c=0.7))                          # across to the kunai on his left hip
WARD = ('ward', (0.205, -0.262, 0.675))
FLING = ('fling', (0.320, 0.080, 0.690))
LUNGE = dict(la=(0.190, 0.190, 0.078), lf=(14, 34, 0), lt=-14, lk=(0.8, -1, 0), ra=(0.200, -0.190, 0.072), rf=(0, 8, 0), rk=(0.7, -1, 0))           # right foot well forward
LUNGEL = dict(ra=(0.190, 0.190, 0.078), rf=(14, 34, 0), rt=-14, rk=(0.8, -1, 0), la=(0.200, -0.190, 0.072), lf=(0, 8, 0), lk=(0.7, -1, 0), lt=0)    # left foot

# =====================================================================================================================
# Jabs: right arm, left arm, then the bomb he hops back out of
# =====================================================================================================================
J1a = S(hip=(0, 0.045, -0.108), lean=(10, -14, 0), sp=(2, -8, 0), ch=(0, -18, 0), hd=(4, 20, 0), kr=1, R=kn((0.020, -0.200, 0.690), (-0.75, 0.10, 0.60), (-0.55, -0.55, 0.6), e=(0.9, -0.3, 0.0)), L=('draw', (0.190, -0.120, 0.560)))
J1 = S(hip=(0, -0.030, -0.112), lean=(14, 26, 0), sp=(4, 8, 0), ch=(2, 20, 0), hd=(4, -26, 0), kr=1, R=kn((0.215, -0.262, 0.690), (0.15, -0.98, 0.05), (0.9, -0.1, 0.1)), L=('back', (0.230, 0.080, 0.560), dict(c=0.3)), **LUNGE)
J1 = aim(J1, 'R', (0.05, -1, 0.02), stick=(0.15, -0.98, 0.03), fingers=(0.9, 0.1, 0.1))
J1f = key(J1, lean=(14, 34, 0), ch=(2, 30, 0), hd=(4, -36, 0), R=kn((0.375, -0.060, 0.700), (0.95, -0.25, 0.15), (0.2, 0.9, 0.1)))
mvs('jab1', 'Jab1_RightSlash', [(0, key(J1a, hip=(0, 0.03, -0.100))), (2.4, J1a, 'out'), (4, J1, 'in'), (5.5, J1f, 'out'), (10, key(J1f, hip=(0, -0.024, -0.108))), (14, S(hip=(0, 0.01, -0.105), kr=1, R=('draw', (0.150, -0.150, 0.555), dict(c=0.8)))), (15, S(hip=(0, 0.014, -0.104), R=('draw', (0.150, -0.150, 0.555), dict(c=0.8)))), (18, G)])
J2a = S(hip=(0, 0.020, -0.114), lean=(12, 28, 0), sp=(2, 10, 0), ch=(0, 24, 0), hd=(4, -30, 0), kl=1, kr=1, L=kn((0.020, -0.205, 0.670), (-0.75, 0.10, 0.60), (-0.55, -0.55, 0.6), e=(0.9, -0.3, 0.0)), R=kn((0.360, 0.000, 0.640), (0.8, 0.3, 0.3), (0.2, 0.9, 0.1)), **LUNGE)
J2 = S(hip=(0, -0.045, -0.116), lean=(16, -24, 0), sp=(4, -10, 0), ch=(2, -22, 0), hd=(4, 30, 0), kl=1, kr=1, L=kn((0.215, -0.265, 0.665), (0.15, -0.98, 0.0), (0.9, -0.1, 0.1)), R=kn((0.250, 0.060, 0.540), (0.1, 0.9, -0.3), (0.1, 0.2, -0.9)), **LUNGEL)
J2 = aim(J2, 'L', (0.05, -1, 0.02), stick=(0.15, -0.98, 0.03), fingers=(0.9, 0.1, 0.1))
J2f = key(J2, lean=(16, -34, 0), ch=(2, -32, 0), hd=(4, 40, 0), L=kn((0.375, -0.050, 0.660), (0.95, -0.25, 0.10), (0.2, 0.9, 0.1)))
mvs('jab2', 'Jab2_LeftSlash', [(0, key(J2a, hip=(0, 0.0, -0.110))), (2.4, J2a, 'out'), (4, J2, 'in'), (5.5, J2f, 'out'), (11, key(J2f, hip=(0, -0.038, -0.110))), (15, S(kl=1, kr=1, L=GRL, R=GRL)), (16, S(L=GRL, R=GRL)), (19, G)])
J3a = S(hip=(0, 0.050, -0.130), lean=(14, -20, 0), ch=(4, -16, 0), hd=(6, 24, 0), R=('draw', (0.150, -0.060, 0.500), dict(c=0.85)), L=('ward', (0.190, -0.270, 0.660)))
J3b = S(hip=(0, 0.030, -0.120), lean=(4, -10, 0), ch=(-4, -10, 0), hd=(6, 14, 0), R=('head', (0.200, -0.100, 0.860), dict(c=0.85)), L=('ward', (0.190, -0.270, 0.640)))
J3 = S(hip=(0, -0.020, -0.140), lean=(30, 26, 0), sp=(6, 8, 0), ch=(6, 16, 0), nk=(-14, -10, 0), hd=(4, -22, 0), R=('down', (0.190, -0.300, 0.540), dict(f=(0, -0.75, -0.65), c=0.04)), L=FLING, **LUNGE)
HOP = S(hip=(0, 0.02, 0.0), lean=(18, 14, 0), sp=(8, 0, 0), ch=(4, 0, 0), nk=(-12, 0, 0), hd=(2, -8, 0), R=WARD, L=FLING, la=(0.190, 0.020, 0.250), lf=(30, 22, 0), lw=1, lk=(1, -0.9, 0.2), ra=(0.170, -0.140, 0.270), rf=(10, 14, 0), rw=1, rk=(0.9, -1, 0.3))
mvs('jab3', 'Jab3_SmokeBomb', [(0, key(J3a, hip=(0, 0.02, -0.118))), (3, J3a, 'out'), (7, J3b), (9.4, J3, 'in'), (12, key(J3, hip=(0, 0.02, -0.170), lean=(26, 20, 0))), (16, HOP, 'out'), (24, key(HOP, lean=(12, 14, 0))), (31, key(K, hip=(0, 0.110, -0.215), R=WARD, L=('floor', (0.120, -0.150, 0.060), W)), 'in'), (40, G)])

# =====================================================================================================================
# Dash attack and tilts
# =====================================================================================================================
SL = S(hip=(0, 0.080, -0.300), lean=(-34, 24, 6), sp=(10, 0, 0), ch=(8, 0, 0), nk=(10, -10, 0), hd=(10, -18, 0), L=('floor', (0.230, 0.230, 0.090), W), R=('fling', (0.310, -0.080, 0.820)),
       ra=(0.070, -0.300, 0.190), rf=(-34, 0, 0), rk=(0.3, -0.6, 1), la=(0.250, -0.040, 0.085), lf=(20, 60, 0), lk=(1, -0.5, 0.3), sit=0.6)
SL0 = key(SL, hip=(0, 0.060, -0.220), lean=(4, 20, 0), ra=(0.120, -0.220, 0.110), rf=(-10, 6, 0), L=('back', (0.260, 0.140, 0.480), dict(c=0.1)), sit=0)
mvs('dashAttack', 'DashAttack_SlideKick', [(0, key(RUN0, hip=(0, 0.02, -0.130))), (4, SL0, 'out'), (8, SL, 'in'), (11, key(SL, ra=(0.060, -0.310, 0.290), rf=(-46, 0, 0), lean=(-40, 24, 6)), 'out'), (20, key(SL, ra=(0.065, -0.300, 0.220), lean=(-36, 24, 6))), (27, key(K, hip=(0, 0.10, -0.240), lean=(30, 16, 0), R=WARD)), (33, S(hip=(0, 0.02, -0.076), lean=(8, 12, 0))), (38, G)])
FTa = S(hip=(0, 0.055, -0.118), lean=(10, -30, 0), sp=(2, -10, 0), ch=(0, -22, 0), hd=(4, 40, 0), cr=0.15, R=GRB, L=('ward', (0.180, -0.270, 0.660)))
FTb = S(hip=(0, 0.040, -0.126), lean=(12, -34, 0), sp=(2, -12, 0), ch=(0, -28, 0), hd=(4, 48, 0), cr=1, cs=-40, R=rim((0.360, 0.080, 0.700), (0.85, 0.50, 0.05), (0, 0, -1)), L=('ward', (0.180, -0.270, 0.650)))
FT = S(hip=(0, -0.055, -0.134), lean=(16, 22, 0), sp=(4, 8, 0), ch=(2, 20, 0), hd=(4, -28, 0), cr=1, cs=0, R=rim((0.170, -0.280, 0.690), (0.08, -1, 0.02), (0, 0, -1)), L=('back', (0.270, 0.130, 0.600), dict(c=0.1)), **LUNGE)
FT = aim(FT, 'R', (0.02, -1, -0.02), f=(0.02, -1, 0), p=(0, 0, -1), c=0.9)
FTf = key(FT, lean=(14, 40, 0), ch=(2, 36, 0), hd=(4, -50, 0), cs=55, R=rim((0.030, -0.260, 0.640), (-0.80, -0.60, 0.0), (0, 0.05, -1), e=(0.9, -0.2, 0.0)))
FTf = aim(FTf, 'R', (-0.62, -0.75, -0.10), 0.265, f=(-0.8, -0.6, 0), p=(0, 0.05, -1), c=0.9)
FTp = S(hip=(0, 0.010, -0.110), lean=(10, -10, 0), ch=(0, -14, 0), hd=(3, 14, 0), cr=1, cs=0, R=rim((0.140, 0.040, 0.800), (-0.2, 0.75, -0.3), (-0.9, 0, 0.2), e=(0.9, 0.2, 0.7)), L=WARD)
mvs('ftilt', 'ForwardTilt_CrescentSwing', [(0, key(FTa, hip=(0, 0.04, -0.108))), (3, FTa, 'out'), (5.6, FTb, 'out'), (7.6, key(FTb, hip=FT['hip'], lean=(16, -4, 0), sp=(4, 0, 0), la=FT['la'], ra=FT['ra']), 'in'), (9, FT, 'lin'), (11, FTf, 'out'), (18, key(FTf, hip=(0, -0.046, -0.128))), (25, FTp), (27.5, key(FTp, cr=0, R=GRB)), (33, G)])
# the chain itself is the game's (CharacterDef.kroakus.arcs); his arm leads it round
UTa = S(hip=(0, 0.010, -0.170), lean=(24, -16, 0), sp=(6, -4, 0), ch=(4, -10, 0), nk=(-14, 0, 0), hd=(0, 14, 0), ku=1, kv=0, R=kn((0.250, -0.050, 0.420), (0.2, -0.6, -0.8), (0, -0.8, 0.6)), L=('ward', (0.190, -0.250, 0.640)))
UT1 = S(hip=(0, -0.030, -0.080), lean=(8, 10, 0), ch=(-6, 8, 0), hd=(-16, -6, 0), ku=1, kv=0, R=kn((0.170, -0.290, 0.790), (0.1, -0.8, 0.6), (0, 0.6, 0.8)), L=('back', (0.250, 0.080, 0.520), dict(c=0.1)))
UT2 = S(hip=(0, 0.005, -0.030), lean=(-2, 20, 0), sp=(-4, 4, 0), ch=(-10, 10, 0), nk=(-8, 0, 0), hd=(-34, -8, 0), ku=1, kv=0, R=kn((0.120, -0.070, 0.965), (0, 0.1, 1), (-0.2, 1, 0)), L=('back', (0.260, 0.040, 0.500), dict(c=0.1)), lf=(20, 30, 0), lt=-20, rf=(20, 16, 0), rt=-20)
UT3 = key(UT2, hip=(0, 0.045, -0.090), lean=(-6, 34, 0), ch=(-6, 18, 0), hd=(-14, -30, 0), R=kn((0.220, 0.200, 0.830), (0.2, 0.9, 0.2), (0, 0.2, -1), e=(0.9, 0, 0.5)), lf=(0, 30, 0), lt=0, rf=(0, 16, 0), rt=0, L=('ward', (0.240, -0.230, 0.540)))
mvs('utilt', 'UpTilt_ChainArc', [(0, key(UTa, hip=(0, 0.02, -0.140))), (3, UTa, 'out'), (6, UT1, 'in'), (8, UT2, 'lin'), (10, UT3, 'out'), (17, key(UT3, hip=(0, 0.040, -0.096))), (23, S(R=HIPR, ku=1, kv=0, L=WARD, lean=(10, 0, 0))), (25, S(R=HIPR, L=WARD, lean=(10, 4, 0))), (30, G)])
LOW = dict(la=K['la'], lf=K['lf'], lk=K['lk'], ra=K['ra'], rf=K['rf'], rk=K['rk'])
DT0 = S(hip=(0, 0.060, -0.240), lean=(34, 0, 0), sp=(8, 0, 0), ch=(6, 0, 0), nk=(-18, 0, 0), hd=(4, 0, 0), kl=1, kr=1, L=kn((0.080, -0.180, 0.560), (-0.8, -0.3, -0.4), (-0.4, -0.6, 0.7), e=(0.9, -0.2, 0.3)), R=kn((0.080, -0.200, 0.530), (-0.8, -0.3, -0.4), (-0.4, -0.6, 0.7), e=(0.9, -0.2, 0.3)), **LOW)
DT1 = S(hip=(0, 0.035, -0.262), lean=(44, 24, 0), sp=(6, 10, 0), ch=(2, 24, 0), nk=(-20, -20, 0), hd=(2, -30, 0), kl=1, kr=1, R=kn((0.235, -0.330, 0.165), (0.15, -0.98, -0.12), (0.9, 0.1, 0.1), w=1), L=kn((0.300, 0.060, 0.300), (0.3, 0.9, -0.2), (0.9, 0, 0.1), w=1), **LOW)
DT2 = S(hip=(0, 0.050, -0.262), lean=(34, 58, 0), sp=(4, 14, 0), ch=(2, 30, 0), nk=(-16, -30, 0), hd=(4, -50, 0), kl=1, kr=1, R=kn((0.330, -0.180, 0.190), (0.9, -0.5, 0), (0.4, 0.9, 0.1), w=1), L=kn((0.120, 0.400, 0.170), (-0.15, 0.98, -0.1), (0.9, 0.1, 0.1), w=1), **LOW)
mvs('dtilt', 'DownTilt_BothSides', [(0, key(DT0, hip=(0, 0.05, -0.210))), (2.8, DT0, 'out'), (5, DT1, 'in'), (6.2, DT1), (8, DT2, 'in'), (14, key(DT2, hip=(0, 0.054, -0.256))), (19, key(K, kl=1, kr=1, L=GRL, R=GRL)), (20.5, key(K, L=GRL, R=GRL)), (25, K)])

# =====================================================================================================================
# Smashes (the frame they charge on is a held pose)
# =====================================================================================================================
FSa = S(hip=(0, 0.110, -0.160), lean=(16, -36, 0), sp=(6, -14, 0), ch=(4, -28, 0), nk=(0, 20, 0), hd=(4, 44, 0), kl=1, kr=1, L=kn((-0.010, -0.130, 0.700), (-0.4, 0.8, 0.45), (-0.8, 0.1, 0.4), e=(0.9, -0.6, 0.2)), R=kn((0.300, 0.190, 0.720), (0.2, 0.9, 0.45), (0.8, 0.1, 0.4)),
        la=(0.226, 0.020, 0.072), ra=(0.214, 0.150, 0.080), rf=(10, 40, 0), rt=-10)
FS = S(hip=(0, -0.110, -0.176), lean=(24, 34, 0), sp=(8, 14, 0), ch=(4, 30, 0), nk=(-10, -16, 0), hd=(4, -46, 0), kl=1, kr=1, R=kn((0.080, -0.310, 0.620), (-0.35, -0.93, -0.1), (-0.8, 0.3, 0.1), e=(0.9, 0.1, 0.1)), L=kn((0.260, -0.240, 0.680), (0.35, -0.93, 0.1), (0.8, 0.3, 0.1)), la=(0.200, 0.240, 0.092), lf=(24, 34, 0), lt=-24, ra=(0.200, -0.260, 0.072), rk=(0.6, -1, 0))
FS = aim(aim(FS, 'R', (-0.12, -1, -0.10), stick=(-0.45, -0.89, -0.05), fingers=(-0.8, 0.35, 0.1)), 'L', (0.02, -1, 0.10), stick=(0.45, -0.89, 0.05), fingers=(0.8, 0.35, 0.1))
FSf = key(FS, hip=(0, -0.120, -0.190), lean=(28, 50, 0), ch=(6, 42, 0), hd=(4, -66, 0), R=kn((-0.080, -0.240, 0.540), (-0.95, -0.1, -0.3), (-0.3, 0.8, 0.3), e=(0.9, -0.4, 0.1)), L=kn((0.350, 0.020, 0.600), (0.4, 0.8, -0.3), (0.5, 0.2, -0.8)))
mvs('fsmash', 'ForwardSmash_TwinKnives', [(0, S(hip=(0, 0.05, -0.120), lean=(12, -10, 0), kl=0, kr=0, L=GRL, R=GRL)), (1.5, S(hip=(0, 0.06, -0.125), lean=(12, -14, 0), kl=1, kr=1, L=GRL, R=GRL)), (6.5, FSa, 'out'), (9, key(FSa, hip=(0, 0.116, -0.168))), (12.5, key(FSa, hip=(0, -0.070, -0.170), lean=(22, -4, 0), sp=(8, 0, 0), la=FS['la'], lf=FS['lf'], lt=-24, ra=FS['ra'], rf=(0, 16, 0), rt=0), 'in'), (15, FS, 'lin'), (17.5, FSf, 'out'),
                                          (28, key(FSf, hip=(0, -0.112, -0.182))), (38, S(hip=(0, -0.02, -0.130), kl=1, kr=1, L=GRL, R=GRL, lean=(12, 24, 0))), (40, S(hip=(0, -0.01, -0.124), L=GRL, R=GRL)), (50, G)], live=shiver(6, 10, 0.9))
UP_ = dict(f=(0.0, 0.05, 1.0), p=(0, -1, 0.05), e=(0.9, 0.2, -0.3), c=0.05)
USa = S(hip=(0, 0.030, -0.200), lean=(20, -10, 0), sp=(6, 0, 0), ch=(4, -6, 0), nk=(-12, 0, 0), hd=(0, 8, 0), cr=1, cb=0.0, cs=-60, R=rim((0.260, 0.040, 0.720), (0.3, 0.75, 0.55), (-0.9, 0.2, -0.2)), L=('ward', (0.190, -0.260, 0.600)))
US1 = S(hip=(0, 0.010, -0.090), lean=(2, 10, 0), sp=(-3, 0, 0), ch=(-8, 4, 0), nk=(-8, 0, 0), hd=(-28, -4, 0), cr=1, cb=1, cs=0, R=('up', (0.080, -0.060, 0.960), UP_), L=('ward', (0.230, -0.240, 0.560)))
US2 = key(US1, hip=(0, 0.0, 0.010), lean=(-2, 14, 0), ch=(-14, 6, 0), hd=(-36, -4, 0), cs=1800, R=('up', (0.080, -0.050, 0.985), UP_), L=('back', (0.280, 0.080, 0.480), dict(c=0.1)), lf=(38, 26, 0), lt=-38, rf=(38, 14, 0), rt=-38, la=(0.200, 0.045, 0.118), ra=(0.200, -0.050, 0.118))
mvs('usmash', 'UpSmash_CrescentSpin', [(0, key(USa, cr=0, cs=0, R=GRB, hip=(0, 0.03, -0.140))), (2.5, key(USa, cr=1, cs=0, hip=(0, 0.03, -0.170)), 'out'), (6, USa, 'out'), (8, key(USa, hip=(0, 0.03, -0.208))), (10.5, US1, 'in'), (14, key(US1, cs=300, hip=(0, 0.010, -0.100)), 'lin'), (19, key(US1, cs=780, hip=(0, 0.01, -0.084)), 'lin'), (24, key(US1, cs=1260, hip=(0, 0.010, -0.150), lean=(6, 10, 0)), 'lin'), (28, US2, 'lin'), (32, key(US2, cs=2100), 'out'),
                                       (38, key(US1, cs=2160, hip=(0, 0.02, -0.100), hd=(-10, -4, 0))), (43, key(FTp, cs=2160)), (45, key(FTp, cr=0, cs=2160, R=GRB)), (50, key(G, cs=2160))], live=shiver(5, 8, 0.8))
DSa = S(hip=(0, 0.060, -0.236), lean=(28, -34, 0), sp=(6, -10, 0), ch=(4, -20, 0), nk=(-12, 14, 0), hd=(4, 30, 0), ku=1, kv=0, R=kn((0.330, 0.110, 0.560), (0.6, 0.75, 0.1), (0.5, -0.6, 0.5)), L=('ward', (0.180, -0.250, 0.600)), **LOW)
DSs = S(hip=(0, 0.030, -0.262), lean=(26, 0, 0), sp=(4, 4, 0), ch=(2, 10, 0), nk=(-12, 0, 0), hd=(6, 0, 0), headw=0, ku=1, kv=0, R=kn((0.250, -0.260, 0.560), (0.2, -0.98, 0), (0.9, 0.2, 0.1)), L=('fling', (0.330, 0.100, 0.560)), sit=0, **LOW)
mvs('dsmash', 'DownSmash_ChainSweep', [(0, key(DSa, hip=(0, 0.05, -0.180), kv=1, ku=0, R=HIPR)), (2, key(DSa, hip=(0, 0.055, -0.200), R=HIPR), 'lin'), (5, DSa, 'out'), (7, key(DSa, hip=(0, 0.062, -0.244), lean=(28, -40, 0))), (9, key(DSs, turn=(0, 20, 0)), 'in'), (13, key(DSs, turn=(0, 190, 0)), 'lin'), (17, key(DSs, turn=(0, 340, 0)), 'lin'),
                                       (20, key(DSs, turn=(0, 374, 0), hip=(0, 0.04, -0.270), L=('floor', (0.190, -0.120, 0.080), W)), 'out'), (31, key(DSs, turn=(0, 366, 0), hip=(0, 0.04, -0.262), L=('floor', (0.190, -0.120, 0.080), W))), (39, key(K, turn=(0, 360, 0), headw=0, hd=(-20, 0, 0), R=HIPR, L=WARD)), (46, key(G, turn=(0, 360, 0), headw=0, hd=(-1, 0, 0)))], live=shiver(4, 7, 0.8))

# =====================================================================================================================
# In the air
# =====================================================================================================================
POINT = dict(la=(0.110, 0.030, 0.085), lf=(66, 6, 0), lt=-12, lw=1, lk=(0.4, -1, 0), ra=(0.100, -0.010, 0.090), rf=(66, 6, 0), rt=-12, rw=1, rk=(0.4, -1, 0))
TUCKL = {n: AIR[n] for n in ('la', 'lf', 'lk', 'lw', 'lt', 'ra', 'rf', 'rk', 'rw', 'rt')}
NAa = S(hip=(0, 0, -0.01), lean=(14, -20, 0), sp=(10, -10, 0), ch=(8, -20, 0), hd=(8, 0, 0), headw=0, kl=1, kr=1, L=kn((0.040, -0.190, 0.640), (-0.7, 0.2, 0.6), (-0.5, -0.6, 0.5), e=(0.9, -0.4, 0)), R=kn((0.040, -0.215, 0.600), (-0.7, 0.2, 0.6), (-0.5, -0.6, 0.5), e=(0.9, -0.4, 0)), **TUCKL)
TOR = S(hip=(0, 0, 0.02), lean=(0, 0, 0), sp=(0, 0, 0), ch=(-4, 0, 0), nk=(0, 0, 0), hd=(4, 0, 0), headw=0, kl=1, kr=1, L=kn((0.385, -0.030, 0.720), (0.90, 0.30, 0.1), (0.3, -0.9, 0.0)), R=kn((0.385, -0.030, 0.660), (0.90, 0.30, 0.0), (0.3, -0.9, 0.0)), **POINT)
OPENK = key(TOR, lean=(8, 0, 0), L=kn((0.350, -0.020, 0.780), (0.8, 0.2, 0.5), (0.2, -0.9, 0.3)), R=kn((0.350, -0.080, 0.760), (0.8, 0.2, 0.5), (0.2, -0.9, 0.3)), **TUCKL)
mvs('nair', 'NeutralAir_Tornado', [(0, key(NAa, lean=(12, -6, 0))), (3, NAa, 'out'), (6, key(TOR, turn=(0, 100, 0)), 'in'), (27, key(TOR, turn=(0, 1100, 0)), 'lin'), (31, key(OPENK, turn=(0, 1180, 0)), 'out'), (37, key(AIR, turn=(0, 1080, 0), headw=0, kl=1, kr=1, L=GRL, R=GRL)), (38, key(AIR, turn=(0, 1080, 0), headw=0, L=GRL, R=GRL)), (42, key(AIR, turn=(0, 1080, 0), headw=0))], air=True)
FA0 = key(AIR, lean=(2, -24, 0), sp=(-4, -8, 0), ch=(-8, -20, 0), hd=(6, 36, 0), kl=1, kr=1, R=kn((0.240, 0.010, 0.930), (0.2, 0.7, 0.7), (0, -0.6, 0.8)), L=kn((0.120, -0.240, 0.640), (-0.7, -0.4, 0.5), (-0.4, -0.5, 0.7)))
FA1 = key(AIR, lean=(26, 22, 0), sp=(6, 8, 0), ch=(6, 18, 0), hd=(6, -26, 0), kl=1, kr=1, R=kn((0.150, -0.300, 0.720), (0, -0.98, -0.2), (0.1, -0.1, -1)), L=kn((0.260, 0.080, 0.800), (0.3, 0.7, 0.6), (0, -0.7, 0.7)))
FA1 = aim(FA1, 'R', FWD, stick=(0, -0.98, -0.2), fingers=(0.1, -0.1, -1))
FA1f = key(FA1, lean=(30, 30, 0), ch=(8, 26, 0), R=kn((0.040, -0.200, 0.470), (-0.5, -0.4, -0.75), (-0.3, 0.7, -0.6)), L=kn((0.240, 0.040, 0.930), (0.2, 0.6, 0.75), (0, -0.7, 0.7)))
FA2 = key(AIR, lean=(30, -24, 0), sp=(8, -10, 0), ch=(8, -22, 0), hd=(6, 34, 0), kl=1, kr=1, L=kn((0.150, -0.300, 0.690), (0, -0.98, -0.2), (0.1, -0.1, -1)), R=kn((0.140, -0.110, 0.470), (-0.3, 0.2, -0.9), (0, 0.9, -0.2)))
FA2 = aim(FA2, 'L', FWD, stick=(0, -0.98, -0.2), fingers=(0.1, -0.1, -1))
FA2f = key(FA2, lean=(34, -34, 0), ch=(10, -30, 0), L=kn((0.020, -0.215, 0.460), (-0.6, -0.3, -0.75), (-0.3, 0.7, -0.6)))
mvs('fair', 'ForwardAir_TwoSlashes', [(0, key(FA0, lean=(6, -12, 0), R=kn((0.250, -0.050, 0.820), (0.2, 0.5, 0.8), (0, -0.6, 0.8)))), (4, FA0, 'out'), (7, FA1, 'in'), (9.5, FA1f, 'out'), (12, key(FA1f, hip=(0, 0, 0.012))), (15, FA2, 'in'), (17.5, FA2f, 'out'), (25, FA2f), (32, key(AIR, kl=1, kr=1, L=GRL, R=GRL, lean=(18, 0, 0))), (33.5, key(AIR, L=GRL, R=GRL, lean=(18, 0, 0))), (38, AIR)], air=True)
BA0 = key(AIR, lean=(30, 40, 0), sp=(14, 10, 0), ch=(10, 14, 0), nk=(0, 20, 0), hd=(14, 60, 0), L=('bow', (0.060, -0.200, 0.600), dict(c=0.6)), R=('bow', (0.060, -0.215, 0.570), dict(c=0.6)), ra=(0.120, -0.150, 0.330), rf=(20, 0, 0), la=(0.160, -0.070, 0.260))
BA = key(AIR, lean=(76, 34, -6), sp=(-6, 6, 0), ch=(-10, 10, 0), nk=(-26, 24, 0), hd=(10, 96, 0), L=('reach', (0.210, -0.270, 0.560), dict(c=0.2)), R=('fling', (0.330, -0.100, 0.720)), rw=0, ra=(0.035, 0.385, 0.500), rf=(104, 10, 0), rt=0, rk=(0.6, -0.8, -0.3), la=(0.180, -0.080, 0.270))
mvs('bair', 'BackAir_StraightKick', [(0, key(BA0, lean=(22, 24, 0))), (5, BA0, 'out'), (7.4, key(BA, ra=(0.080, 0.080, 0.340), rf=(70, 10, 0), lean=(50, 38, -4)), 'in'), (9, BA, 'lin'), (15, key(BA, lean=(64, 34, -6))), (21, key(BA0, lean=(30, 24, 0), hd=(8, 10, 0), nk=(-6, 0, 0))), (29, key(AIR, lean=(8, 22, 0), hip=(0, 0, 0.012), L=('fling', (0.345, 0.03, 0.760)))), (38, AIR)], air=True)
UAk = S(hip=(0, 0, 0.0), lean=(-20, 0, 0), sp=(-8, 0, 0), ch=(-8, 0, 0), nk=(4, 0, 0), hd=(16, 0, 0), headw=0, L=('fling', (0.360, 0.040, 0.640)), R=('fling', (0.350, -0.020, 0.620)), ra=(0.080, -0.350, 0.500), rf=(-70, 0, 0), rw=1, rk=(0.5, -0.8, 0.5), la=(0.170, 0.000, 0.260), lf=(40, 20, 0), lw=1, lk=(1, -0.9, 0))
mvs('uair', 'UpAir_SpinningHeel', [(0, key(AIR, headw=0, lean=(24, -20, 0), sp=(14, 0, 0))), (3, key(BALL_, turn=(10, -50, 0)), 'out'), (6, key(UAk, turn=(-30, 60, 0)), 'in'), (8, key(UAk, turn=(-68, 170, 0)), 'lin'), (10.5, key(UAk, turn=(-62, 290, 0)), 'lin'), (13, key(UAk, turn=(-30, 380, 0), ra=(0.110, -0.260, 0.340)), 'out'), (20, key(AIR, turn=(0, 380, 0), headw=0)), (26, key(AIR, turn=(0, 354, 0), headw=0, lean=(22, 14, 0))), (32, key(AIR, turn=(0, 360, 0), headw=0))], air=True)
DA0 = key(AIR, lean=(-4, -10, 0), sp=(-4, 0, 0), ch=(-8, -10, 0), hd=(20, 6, 0), ku=1, R=kn((0.180, -0.060, 0.960), (0, 0.3, 0.9), (0, -0.9, 0.4)), L=('ward', (0.230, -0.230, 0.560)))
DA = key(AIR, hip=(0, 0.02, 0.03), lean=(38, 8, 0), sp=(12, 0, 0), ch=(12, 6, 0), nk=(-6, 0, 0), hd=(40, 0, 0), ku=1, kv=0, R=('down', (0.110, -0.260, 0.480), dict(f=(0, -0.35, -0.94), c=0.4, e=(0.9, 0.3, 0.5))), L=('fling', (0.300, 0.080, 0.850)), la=(0.200, 0.080, 0.230), lf=(56, 22, 0), ra=(0.190, 0.040, 0.250), rf=(56, 16, 0))
mvs('dair', 'DownAir_ChainThrow', [(0, key(AIR, R=HIPR, lean=(12, -4, 0))), (2, key(AIR, R=HIPR, ku=1, lean=(10, -8, 0))), (6.5, DA0, 'out'), (8.6, key(DA, kv=1), 'in'), (9, DA, 'lin'), (11, key(DA, lean=(42, 8, 0))), (22, DA), (29, key(FALL, lean=(14, 8, 0), kv=0)), (34, FALL)], air=True)
FLO = S(hip=(0, 0, 0.02), lean=(58, 0, 0), sp=(-6, 0, 0), ch=(-10, 0, 0), nk=(-24, 0, 0), hd=(16, 0, 0), jaw=5, L=('fling', (0.370, -0.060, 0.800), dict(f=(0.75, -0.2, 0.6))), R=('fling', (0.370, -0.060, 0.800), dict(f=(0.75, -0.2, 0.6))), la=(0.290, 0.060, 0.170), lf=(80, 40, 0), lw=1, lk=(1, -0.5, 0), ra=(0.290, 0.060, 0.170), rf=(80, 40, 0), rw=1, rk=(1, -0.5, 0))


def drift(f, k):
    """Spread out like a flying frog, rocking on the air."""
    q = min(1, f / 8)
    k['lean'] = k['lean'] + A(3 * q * sin(TAU * f / 28 + 1), 0, 7 * q * sin(TAU * f / 28))
    for h, o in (('L', 0), ('R', np.pi)):
        k[h + 'at'] = k[h + 'at'] + A(0, 0, 0.018 * q * sin(TAU * f / 28 + o))


mvs('dairFloat', 'DownAir_Float', [(0, key(DA, kv=1, ku=0, lean=(44, 0, 0))), (6, FLO, 'out'), (40, FLO)], at=8, air=True, live=drift)
STM = S(hip=(0, 0, 0.03), lean=(-6, 0, 0), sp=(4, 0, 0), ch=(4, 0, 0), nk=(4, 0, 0), hd=(26, 0, 0), jaw=8, ku=1, kv=0, R=('down', (0.120, -0.200, 0.440), dict(f=(0, -0.2, -0.98), c=0.8)), L=('up', (0.250, 0.030, 0.930), dict(c=0.05)), la=(0.130, -0.110, 0.100), lf=(-6, 8, 0), lw=1, lk=(0.6, -1, 0), ra=(0.120, -0.050, 0.085), rf=(-6, 6, 0), rw=1, rk=(0.6, -1, 0))
mvs('dairSlam', 'DownAir_Slam', [(0, key(BALL_, headw=1, hd=(30, 0, 0), kv=0)), (2, STM, 'in'), (40, STM)], air=True)
HARD_ = key(K, hip=(0, 0.110, -0.272), lean=(46, 14, 0), nk=(-12, 0, 0), hd=(12, -10, 0), kv=0, R=('floor', (0.180, -0.260, 0.065), W), L=('fling', (0.330, 0.130, 0.800)), jaw=6, la=(0.300, 0.060, 0.072), ra=(0.290, -0.050, 0.072))
mvs('dairCrash', 'DownAir_Crash', [(0, key(HARD_, hip=(0, 0.09, -0.230))), (1, HARD_, 'out'), (12, key(HARD_, hip=(0, 0.108, -0.260), jaw=0)), (18, key(K, R=HIPR, hip=(0, 0.09, -0.200), kv=1, L=WARD)), (24, S(hip=(0, 0.03, -0.074), lean=(6, 12, 0))), (30, G)])

# =====================================================================================================================
# Grabs and throws
# =====================================================================================================================
GRa = S(hip=(0, 0.055, -0.128), lean=(10, -22, 0), ch=(0, -18, 0), hd=(4, 28, 0), R=('reach', (0.220, 0.020, 0.640), dict(c=0.05)), L=('ward', (0.200, -0.250, 0.640)))
GR = S(hip=(0, -0.055, -0.128), lean=(18, 32, 0), sp=(4, 10, 0), ch=(2, 22, 0), nk=(-8, -16, 0), hd=(4, -36, 0), R=('reach', (0.110, -0.310, 0.690), dict(f=(0, -1, 0.05), p=(-0.9, -0.1, -0.35), c=0.02)), L=FLING, **LUNGE)
GR = aim(GR, 'R', (0.0, -1, 0.04), f=(0, -1, 0.05), p=(-0.9, -0.1, -0.35), c=0.02)
mvs('grab', 'Grab_RightHand', [(0, key(GRa, hip=(0, 0.035, -0.112))), (3.4, GRa, 'out'), (6, GR, 'in'), (8, key(GR, Rc=0.85), 'lin'), (15, key(GR, Rc=0.85, hip=(0, -0.045, -0.124))), (23, S(R=('ward', (0.190, -0.200, 0.640), dict(c=0.6)))), (32, G)])
mvs('pivotGrab', 'PivotGrab_SpinSnatch', [(0, key(GRa, turn=(0, -160, 0), piv=(0, 0, 0), headw=0)), (4.5, key(GRa, turn=(0, -90, 0), piv=(0, 0, 0), headw=0), 'lin'), (8, key(GR, turn=(0, 0, 0), piv=(0, 0, 0), headw=0.4), 'in'), (10, key(GR, piv=(0, 0, 0), Rc=0.85), 'lin'), (18, key(GR, piv=(0, 0, 0), Rc=0.85, hip=(0, -0.045, -0.124))), (26, S(hip=(0, 0.02, -0.110), R=('ward', (0.190, -0.190, 0.630), dict(c=0.6)))), (35, G)])
# head and all out ahead of him, mouth wide: the tongue is the game's (FighterView.Kroakus)
TNa = S(hip=(0, 0.050, -0.190), lean=(16, 0, 0), sp=(6, 0, 0), ch=(6, 0, 0), nk=(16, 0, 0), hd=(8, 0, 0), L=('back', (0.250, 0.120, 0.540), dict(c=0.1)), R=('back', (0.250, 0.120, 0.540), dict(c=0.1)), **LUNGE)
TN = S(hip=(0, -0.100, -0.170), lean=(58, 0, 0), sp=(4, 0, 0), ch=(-4, 0, 0), nk=(-30, 0, 0), hd=(-6, 0, 0), jaw=34, L=('back', (0.310, 0.170, 0.640), dict(c=0.02)), R=('back', (0.310, 0.170, 0.640), dict(c=0.02)), la=(0.190, 0.260, 0.110), lf=(34, 26, 0), lt=-34, lk=(0.8, -1, 0), ra=(0.200, -0.190, 0.072), rf=(0, 8, 0), rk=(0.7, -1, 0))
mvs('dashGrab', 'DashGrab_Tongue', [(0, key(TNa, hip=(0, 0.02, -0.150), lean=(30, 0, 0))), (5, TNa, 'out'), (8.6, key(TN, jaw=20), 'in'), (10, TN, 'lin'), (18, key(TN, hip=(0, -0.090, -0.166), jaw=32)), (23, S(hip=(0, 0.02, -0.120), lean=(18, 0, 0), jaw=0, hd=(8, 0, 0)), 'in'), (31, S(hip=(0, 0.036, -0.106), lean=(6, 12, 0), R=('ward', (0.180, -0.285, 0.720)))), (42, G)])
mvs('pummel', 'Pummel_WetSlap', [(0, key(GH, L=('fling', (0.330, 0.030, 0.800)))), (3.5, key(GH, ch=(0, -6, 0), lean=(8, 14, 0), L=('fling', (0.340, 0.090, 0.860))), 'out'), (6, key(GH, ch=(4, -14, 0), lean=(12, 8, 0), hd=(3, 6, 2), L=('reach', (0.030, -0.300, 0.800), dict(f=(-0.75, -0.55, 0.35), p=(-0.65, 0.70, -0.1), c=0.0))), 'in'), (8.5, key(GH, ch=(4, -20, 0), L=('bow', (-0.060, -0.250, 0.740), dict(c=0.05))), 'out'), (15, GH)])
LIFT = lambda z, y=-0.24: dict(L=('up', (0.115, y, z), dict(f=(0, -0.45, 0.9), p=(-0.5, -0.8, -0.3), c=0.35)), R=('up', (0.115, y, z), dict(f=(0, -0.45, 0.9), p=(-0.5, -0.8, -0.3), c=0.35)))
SLAM = S(hip=(0, -0.020, -0.215), lean=(56, 0, 0), sp=(12, 0, 0), ch=(10, 0, 0), nk=(-22, 0, 0), hd=(12, 0, 0), L=('web', (0.120, -0.340, 0.420)), R=('web', (0.120, -0.340, 0.420)), **LUNGE)
mvs('fthrow', 'ForwardThrow_Slam', [(0, GH), (5, S(hip=(0, 0.02, -0.170), lean=(18, 0, 0), **LIFT(0.560, -0.27)), 'out'), (12, S(hip=(0, 0.045, -0.040), lean=(-14, 0, 0), ch=(-12, 0, 0), hd=(-16, 0, 0), **LIFT(0.950, -0.04)), 'out'), (14.5, S(hip=(0, 0.05, -0.036), lean=(-18, 0, 0), ch=(-14, 0, 0), hd=(-18, 0, 0), **LIFT(0.945, 0.0))), (18, SLAM, 'in'), (24, key(SLAM, hip=(0, -0.02, -0.226)), 'out'), (29, key(SLAM, hip=(0, -0.01, -0.200))), (36, S(hip=(0, 0.02, -0.100), lean=(4, 10, 0), R=('ward', (0.190, -0.280, 0.710)))), (42, G)])
BM = lambda **k: S(hip=(0, 0.02, -0.110), lean=(8, 20, 0), ch=(0, 12, 0), hd=(4, -24, 0), **k)
KICK = key(AIR, hip=(0, 0, 0.06), lean=(-52, 30, -8), sp=(8, 0, 0), ch=(6, 0, 0), nk=(10, 0, 0), hd=(14, -20, 0), L=('fling', (0.340, 0.080, 0.780)), R=('fling', (0.340, -0.020, 0.700)), rw=0, ra=(0.040, -0.372, 0.560), rf=(-72, 0, 0), rk=(0.4, -0.6, 0.8), la=(0.170, -0.060, 0.330), lf=(20, 20, 0))
mvs('bthrow', 'BackThrow_SmokeKick', [(0, key(GH, L=('head', (0.180, -0.080, 0.880), dict(c=0.85)))), (3, key(GH, ch=(-6, -10, 0), L=('head', (0.190, -0.020, 0.900), dict(c=0.85)))), (6, BM(L=('reach', (0.170, -0.280, 0.860), dict(c=0.02)), R=('reach', (0.075, -0.300, 0.690), dict(c=0.75))), 'in'), (9, BM(L=('head', (0.180, -0.100, 0.860), dict(c=0.85)), R=('reach', (0.075, -0.300, 0.690), dict(c=0.75)))), (12, S(hip=(0, 0.04, -0.200), lean=(30, 0, 0), L=('down', (0.180, -0.200, 0.440), dict(c=0.02)), R=('reach', (0.120, -0.260, 0.640), dict(c=0.1))), 'in'),
                                      (28, key(KICK, ra=(0.110, -0.200, 0.380), lean=(-14, 24, 0))), (31, key(KICK, ra=(0.110, -0.200, 0.380), lean=(-14, 24, 0))), (33, KICK, 'in'), (39, key(KICK, lean=(-40, 30, -8))), (47, key(K, R=WARD, hip=(0, 0.10, -0.220))), (56, G)], air=True)
HAND = key(B, hip=(0, 0, 0.0), turn=(180, 0, 0), headw=0, sp=(-8, 0, 0), ch=(-6, 0, 0), nk=(38, 0, 0), hd=(34, 0, 0), sit=1, L=('up', (0.170, -0.020, 0.965), dict(f=(0.3, 0.7, 0.55), p=(0, 0.2, 1), c=0.02)), R=('up', (0.170, -0.020, 0.950), dict(f=(0.3, 0.7, 0.55), p=(0, 0.2, 1), c=0.02)),
           la=(0.130, -0.130, 0.300), lf=(0, 10, 0), lk=(0.9, -1, 0.3), ra=(0.130, -0.130, 0.300), rf=(0, 10, 0), rk=(0.9, -1, 0.3), lw=1, rw=1)
HKICK = key(HAND, sp=(0, 0, 0), ch=(0, 0, 0), la=(0.070, 0.015, 0.080), lf=(-4, 0, 0), ra=(0.070, 0.015, 0.080), rf=(-4, 0, 0), lk=(0.3, -1, 0), rk=(0.3, -1, 0))
mvs('uthrow', 'UpThrow_HandstandKick', [(0, GH), (5, S(hip=(0, 0.02, -0.180), lean=(14, 0, 0), **LIFT(0.560))), (10, S(hip=(0, 0.01, -0.010), lean=(-4, 0, 0), ch=(-8, 0, 0), hd=(-24, 0, 0), **LIFT(0.985, -0.06)), 'in'), (13, S(hip=(0, 0.01, -0.150), lean=(30, 0, 0), headw=0, **LIFT(0.90, -0.12))), (18, HAND, 'lin'), (20, key(HAND, off=(0, 0, 0.0), la=(0.140, -0.150, 0.330), ra=(0.140, -0.150, 0.330))), (22, HKICK, 'in'), (28, HKICK), (36, key(K, turn=(360, 0, 0), headw=0, hd=(-20, 0, 0)), 'io'), (46, key(G, turn=(360, 0, 0), headw=0, hd=(-1, 0, 0)))])
# onto the floor with them, up, and down flat on his back with the crescent going round under him
BACKF = key(B, turn=(-90, 0, 0), sit=0, headw=0, sp=(2, 0, 0), ch=(4, 0, 0), nk=(12, 0, 0), hd=(20, 0, 0), L=('fling', (0.360, -0.030, 0.760)), R=('back', (0.200, 0.020, 0.600), dict(c=0.4)), la=(0.200, -0.120, 0.250), lf=(10, 24, 0), lw=1, lk=(1, -0.9, 0.2), ra=(0.190, -0.080, 0.210), rf=(14, 20, 0), rw=1, rk=(1, -0.9, 0.2))
dz = lambda z, cs, **k: key(BACKF, off=(0, -0.20, z), cs=cs, **k)
mvs('dthrow', 'DownThrow_CrescentGrinder', [(0, GH), (5, S(hip=(0, 0.03, -0.090), lean=(0, 0, 0), **LIFT(0.80))), (10, SLAM, 'in'), (13, key(K, hip=(0, 0.09, -0.240))), (18, key(LEAP, off=(0, -0.10, 0.45), headw=0, R=GRB), 'out'), (21, dz(0.50, 200, turn=(-60, 0, 0)), 'lin'), (25, dz(-0.21, 520), 'in')] +
    [(25 + i * 3, dz(-0.21 + 0.030 * (i % 2), 520 + 330 * i, la=(0.200, -0.120 - 0.04 * (i % 2), 0.250 + 0.03 * (i % 2)), lean=(0, 0, 5 * (-1) ** i)), 'lin') for i in range(1, 8)] +
    [(50, dz(-0.10, 3240), 'in'), (56, key(K, turn=(-360, 0, 0), headw=0, hd=(-20, 0, 0), cs=3240, R=WARD), 'lin'), (66, key(G, turn=(-360, 0, 0), headw=0, hd=(-1, 0, 0), cs=3240))], at=25, air=True)

# =====================================================================================================================
# Up off the floor, over the ledge
# =====================================================================================================================
PL = dict(L=('up', (0.170, 0.050, 0.900), dict(f=(0.2, 0.8, 0.3), p=(0, 0.95, -0.2), c=0.02)), R=('up', (0.170, 0.050, 0.900), dict(f=(0.2, 0.8, 0.3), p=(0, 0.95, -0.2), c=0.02)))
KIP = key(B, turn=(-120, 0, 0), sit=1, headw=0, sp=(20, 0, 0), ch=(10, 0, 0), nk=(20, 0, 0), hd=(16, 0, 0), la=(0.140, -0.230, 0.420), lf=(10, 8, 0), lw=1, lk=(0.8, -1, 0.3), ra=(0.140, -0.230, 0.420), rf=(10, 8, 0), rw=1, rk=(0.8, -1, 0.3), **PL)
KIPK = key(KIP, turn=(-128, 0, 0), sp=(0, 0, 0), ch=(-4, 0, 0), la=(0.110, -0.080, 0.090), lf=(20, 6, 0), ra=(0.110, -0.040, 0.085), rf=(20, 6, 0))
mvs('getupAttack', 'GetupAttackFaceUp_KipUp', [(0, UPB), (7, KIP), (11, key(KIP, turn=(-132, 0, 0))), (14, KIPK, 'in'), (18, key(KIPK, turn=(-80, 0, 0), off=(0, 0, 0.16), sit=0), 'lin'), (23, key(LEAP, headw=0, turn=(-10, 0, 0), off=(0, 0, 0.15), sit=0, lean=(10, 0, 0)), 'lin'), (28, key(K, headw=0.5, sit=0)), (33, key(K, hip=(0, 0.10, -0.220), R=WARD)), (42, G)])
SWP = key(K, hip=(0, 0.060, -0.258), lean=(20, 0, 0), sp=(6, 0, 0), ch=(4, 0, 0), nk=(-6, 0, 0), hd=(6, 0, 0), headw=0, L=('floor', (0.240, -0.090, 0.075), W), R=('fling', (0.330, 0.020, 0.560)), ra=(0.060, -0.330, 0.080), rf=(6, 0, 0), rk=(0.5, -0.5, 1), la=(0.200, 0.040, 0.072))
mvs('getupAttackDown', 'GetupAttackFaceDown_PushAndCut', [(0, DNB), (8, key(PUSH, headw=0)), (11.5, key(DT0, headw=0.7)), (15, DT1, 'in'), (17, DT1), (20, DT2, 'in'), (26, DT2), (33, S(kl=1, kr=1, L=GRL, R=GRL, hip=(0, 0.03, -0.130))), (34.5, S(L=GRL, R=GRL, hip=(0, 0.03, -0.125))), (42, G)])
mvs('getupAttackTrip', 'GetupAttackTrip_RoundSweep', [(0, key(SITUP, headw=0)), (6, key(SWP, turn=(0, -70, 0), piv=(0, 0, 0), ra=(0.160, -0.150, 0.100)), 'out'), (11, key(SWP, turn=(0, 0, 0), piv=(0, 0, 0)), 'in'), (17, key(SWP, turn=(0, 180, 0), piv=(0, 0, 0)), 'lin'), (22, key(SWP, turn=(0, 340, 0), piv=(0, 0, 0), ra=(0.140, -0.200, 0.072)), 'out'), (28, key(K, turn=(0, 360, 0), piv=(0, 0, 0), headw=0, hd=(-26, 0, 0), R=WARD)), (36, key(G, turn=(0, 360, 0), piv=(0, 0, 0), headw=0, hd=(-1, 0, 0)))])
mvs('ledgeAttack', 'LedgeAttack_VaultSweep', [(0, HG), (7, PULL, 'out'), (13, key(LEAP, off=(0, 0, 0.16), headw=0, lean=(30, 0, 0)), 'out'), (18, key(SWP, turn=(0, -80, 0), piv=(0, 0, 0), ra=(0.160, -0.150, 0.100)), 'in'), (22, key(SWP, turn=(0, -4, 0), piv=(0, 0, 0)), 'in'), (25, key(SWP, turn=(0, 50, 0), piv=(0, 0, 0)), 'lin'), (33, key(SWP, turn=(0, 66, 0), piv=(0, 0, 0)), 'out'), (41, key(K, headw=0, hd=(-26, 0, 0), turn=(0, 0, 0), piv=(0, 0, 0), R=WARD)), (50, key(G, piv=(0, 0, 0), headw=0, hd=(-1, 0, 0)))], air=False)

# =====================================================================================================================
# Specials
# =====================================================================================================================
# knees bent, both knives low at his sides: wound up and quite still
NS = S(hip=(0, 0.070, -0.200), lean=(32, 10, 0), sp=(6, 0, 0), ch=(4, 0, 0), nk=(-22, -4, 0), hd=(2, -6, 0), kl=1, kr=1, L=kn((0.270, 0.110, 0.520), (0.15, 0.95, -0.15), (0, -0.2, -1), e=(0.9, 0.3, 0.5)), R=kn((0.270, 0.080, 0.520), (0.15, 0.95, -0.15), (0, -0.2, -1), e=(0.9, 0.3, 0.5)), la=(0.226, 0.110, 0.086), lf=(14, 26, 0), lt=-14, ra=(0.214, -0.090, 0.072))
mvs('nspecial', 'NeutralSpecial_DrawnStance', [(0, S(hip=(0, 0.04, -0.140), L=GRL, R=GRL)), (2, S(hip=(0, 0.045, -0.150), kl=1, kr=1, L=GRL, R=GRL)), (8, key(NS, hip=(0, 0.074, -0.214)), 'out'), (12, NS), (40, NS)], live=shiver(12, 40, 0.5))
DV = key(B, hip=(0, 0, 0.0), turn=(90, 0, 0), piv=(0, 0, 0.45), headw=0, sp=(-4, 0, 0), ch=(-6, 0, 0), nk=(-26, 0, 0), hd=(-34, 0, 0), kl=1, kr=1, L=kn((0.150, 0.010, 0.965), (0.05, 0.05, 1), (-0.9, 0.2, 0.0), e=(1, -0.2, 0)), R=kn((0.150, -0.030, 0.965), (0.05, 0.05, 1), (-0.9, 0.2, 0.0), e=(1, -0.2, 0)), **POINT)
mvs('bladeDash', 'NeutralSpecial_KnifeDive', [(0, key(DV, L=kn((0.260, -0.050, 0.700), (0.2, 0.1, 0.9), (-0.8, 0.4, 0)), R=kn((0.260, -0.050, 0.700), (0.2, 0.1, 0.9), (-0.8, 0.4, 0)), la=(0.170, -0.060, 0.230), ra=(0.170, -0.090, 0.240))), (2, DV, 'out'), (40, DV)], at=1, air=True)
FLR = lambda hi: dict(R=kn((0.170, -0.300, 0.780), (0.1, -0.95, 0.3), (0.9, 0, 0.2)), L=kn((0.250, 0.090, 0.600), (0.1, 0.8, 0.4), (0, -0.4, 0.9))) if hi else dict(L=kn((0.170, -0.300, 0.720), (0.1, -0.95, -0.1), (0.9, 0, 0.2)), R=kn((0.250, 0.090, 0.640), (0.1, 0.8, 0.4), (0, -0.4, 0.9)))
fl = lambda r, **k: key(flk(r), **k)
flk = lambda r: aim(key(AIR, lean=(24, 30 if r else -26, 0), sp=(4, 8 if r else -8, 0), ch=(2, 24 if r else -24, 0), hd=(6, -40 if r else 38, 0), kl=1, kr=1, **FLR(r)), 'R' if r else 'L', (0.02, -1, 0.15 if r else -0.05), stick=(0.1, -0.95, 0.2 if r else -0.1), fingers=(0.9, 0, 0.2))
FLX = key(AIR, hip=(0, 0.02, 0.0), lean=(8, 0, 0), ch=(-8, 0, 0), hd=(6, 0, 0), kl=1, kr=1, L=kn((0.060, -0.180, 0.800), (-0.7, 0.3, 0.6), (-0.5, -0.5, 0.7), e=(0.9, -0.4, 0)), R=kn((0.060, -0.200, 0.760), (-0.7, 0.3, 0.6), (-0.5, -0.5, 0.7), e=(0.9, -0.4, 0)))
FLE = key(AIR, hip=(0, -0.02, 0.0), lean=(30, 0, 0), sp=(6, 0, 0), ch=(4, 0, 0), nk=(-16, 0, 0), hd=(4, 0, 0), kl=1, kr=1, L=kn((0.350, -0.160, 0.620), (0.7, -0.6, -0.3), (0.6, 0.7, 0)), R=kn((0.350, -0.160, 0.620), (0.7, -0.6, -0.3), (0.6, 0.7, 0)), la=(0.180, 0.110, 0.200), lf=(60, 16, 0))
mvs('bladeFlurry', 'NeutralSpecial_SixCuts', [(0, fl(False, lean=(40, -10, 0)))] + [(3 + 4 * i, fl(i % 2 == 0), 'in') for i in range(5)] + [(22.5, FLX, 'out'), (25, FLE, 'in'), (33, key(FLE, lean=(26, 0, 0))), (39, key(AIR, kl=1, kr=1, L=GRL, R=GRL)), (40, key(AIR, L=GRL, R=GRL)), (46, AIR)], air=True)
mvs('bladeEnd', 'NeutralSpecial_DiveEnds', [(0, key(DV, turn=(70, 0, 0))), (6, key(BALL_, kl=1, kr=1, turn=(10, 0, 0), piv=(0, 0, 0.45)), 'out'), (12, key(AIR, kl=1, kr=1, L=GRL, R=GRL, piv=(0, 0, 0.45))), (13, key(AIR, L=GRL, R=GRL, piv=(0, 0, 0.45))), (18, key(FALL, piv=(0, 0, 0.45)))], air=True)
# the crescent in his back hand, low; then the whole of him unwinds after it
SSa = S(hip=(0, 0.090, -0.170), lean=(12, -44, 0), sp=(4, -14, 0), ch=(2, -32, 0), nk=(0, 20, 0), hd=(4, 58, 0), cr=1, cs=-30, R=rim((0.330, 0.150, 0.640), (0.55, 0.80, -0.1), (0, -0.05, -1)), L=('ward', (0.170, -0.280, 0.700)), la=(0.226, -0.030, 0.072), ra=(0.214, 0.150, 0.080), rf=(10, 40, 0), rt=-10)
SS = S(hip=(0, -0.080, -0.150), lean=(26, 34, 0), sp=(6, 12, 0), ch=(4, 28, 0), nk=(-12, -16, 0), hd=(4, -50, 0), cr=1, cs=40, cv=0, R=('reach', (0.120, -0.310, 0.710), dict(f=(0.2, -0.95, 0.1), p=(0, 0, -1), c=0.05)), L=('back', (0.290, 0.150, 0.620), dict(c=0.1)), la=(0.200, 0.230, 0.092), lf=(24, 34, 0), lt=-24, ra=(0.200, -0.220, 0.072), rk=(0.6, -1, 0))
SS = aim(SS, 'R', FWD, f=(0.05, -1, 0.05), p=(0, 0, -1), c=0.05)
WAIT = S(hip=(0, 0.01, -0.120), lean=(10, 24, 0), ch=(0, 14, 0), hd=(3, -24, 0), cv=0, cr=0, R=('reach', (0.150, -0.295, 0.740), dict(f=(-0.1, -0.7, 0.7), p=(-0.3, -0.7, -0.6), c=0.08)), L=('draw', (0.232, -0.135, 0.572)))
mvs('sspecial', 'SideSpecial_CrescentThrow', [(0, key(SSa, hip=(0, 0.05, -0.120), lean=(10, -20, 0), cr=0, cs=0, R=GRB)), (3, key(SSa, hip=(0, 0.06, -0.130), lean=(10, -28, 0), cr=1, cs=0, R=GRB), 'lin'), (8.5, SSa, 'out'), (11.5, key(SSa, hip=(0, -0.050, -0.156), lean=(22, -4, 0), sp=(6, 0, 0), la=SS['la'], lf=SS['lf'], lt=-24, ra=SS['ra'], rf=(0, 16, 0), rt=0), 'in'), (13.6, key(SS, cv=1, R=rim((0.120, -0.310, 0.710), (0.1, -1, 0), (0, 0, -1))), 'lin'), (14, SS, 'lin'), (17, key(SS, lean=(28, 44, 0), R=('reach', (0.000, -0.290, 0.640), dict(f=(-0.5, -0.85, 0), p=(0, 0, -1), c=0.05))), 'out'), (25, key(SS, lean=(27, 42, 0), hip=(0, -0.07, -0.146), R=('reach', (0.010, -0.290, 0.640), dict(f=(-0.5, -0.85, 0), p=(0, 0, -1), c=0.05)))), (34, WAIT), (42, WAIT)])
mvs('recall', 'SideSpecial_BladeRecall', [(0, key(WAIT, R=('reach', (0.140, -0.300, 0.760), dict(f=(-0.1, -0.8, 0.6), p=(-0.3, -0.6, -0.7), c=0.02)))), (4, key(WAIT, hip=(0, 0.0, -0.128), R=('reach', (0.130, -0.310, 0.770), dict(f=(-0.1, -0.8, 0.6), p=(-0.3, -0.6, -0.7), c=0.0)))), (7, key(WAIT, hip=(0, 0.035, -0.128), lean=(8, 4, 0), ch=(0, 0, 0), hd=(3, 0, 0), R=('ward', (0.190, -0.150, 0.750), dict(c=0.75))), 'in'), (13, key(WAIT, hip=(0, 0.03, -0.122), lean=(8, 4, 0), ch=(0, 0, 0), hd=(3, 0, 0), R=('ward', (0.190, -0.160, 0.740), dict(c=0.75)))), (22, WAIT)])
# the kunai in his back hand by his ear, the open hand sighting along the throw
USA = S(hip=(0, 0.075, -0.150), lean=(6, -34, 0), sp=(2, -10, 0), ch=(-4, -24, 0), nk=(0, 16, 0), hd=(-2, 44, 0), ku=1, R=kn((0.290, 0.150, 0.830), (0, -0.75, 0.6), (0.1, 0.6, 0.75)), L=('ward', (0.150, -0.290, 0.780), dict(f=(-0.2, -0.75, 0.6), p=(-0.3, -0.65, -0.7))), la=(0.226, -0.040, 0.072), ra=(0.214, 0.130, 0.076), rf=(6, 40, 0), rt=-6)
mvs('uspecial', 'UpSpecial_ChainReady', [(0, key(USA, ku=0, hip=(0, 0.05, -0.130), lean=(8, -8, 0), R=HIPR)), (1.5, key(USA, hip=(0, 0.05, -0.132), lean=(8, -12, 0), R=HIPR), 'lin'), (6, USA, 'out'), (40, USA)], live=shiver(8, 40, 0.4))
CT = S(hip=(0, -0.040, -0.090), lean=(10, 28, 0), sp=(-2, 10, 0), ch=(-10, 24, 0), nk=(-8, -14, 0), hd=(-16, -34, 0), ku=1, kv=0, R=('reach', (0.130, -0.250, 0.880), dict(f=(0, -0.75, 0.65), p=(-0.3, -0.5, -0.8), c=0.35)), L=('back', (0.270, 0.120, 0.560), dict(c=0.1)), **LUNGE)
CT = aim(CT, 'R', (0.0, -0.8, 0.6), f=(0, -0.75, 0.65), p=(-0.3, -0.5, -0.8), c=0.35)
mvs('chainThrow', 'UpSpecial_ChainThrow', [(0, key(USA, ku=1, lean=(8, -14, 0), ch=(-6, -10, 0))), (3, CT, 'in'), (6, key(CT, lean=(14, 36, 0), hd=(-14, -42, 0)), 'out'), (14, CT), (18, key(CT, lean=(4, 12, 0), R=('ward', (0.180, -0.170, 0.740), dict(c=0.9)), L=('reach', (0.120, -0.290, 0.790), dict(c=0.3)))), (22, key(CT, lean=(4, -8, 0), L=('ward', (0.180, -0.170, 0.700), dict(c=0.9)), R=('reach', (0.120, -0.290, 0.760), dict(c=0.3)))), (26, key(CT, lean=(4, 12, 0), R=('ward', (0.180, -0.170, 0.700), dict(c=0.9)), L=('reach', (0.120, -0.290, 0.720), dict(c=0.3)))), (32, key(CT, R=HIPR, lean=(8, 0, 0))), (33, key(CT, R=HIPR, lean=(8, 0, 0), kv=1, ku=0)), (40, FALL)], air=True)
CK0 = key(AIR, lean=(20, 20, 0), hd=(0, -16, 0), ku=1, kv=0, R=('reach', (0.130, -0.290, 0.760), dict(c=0.95)), L=('reach', (0.140, -0.260, 0.700), dict(c=0.95)), la=(0.170, -0.120, 0.320), ra=(0.150, -0.170, 0.330))
CK = key(KICK, ku=1, kv=0, R=('fling', (0.330, 0.000, 0.720), dict(c=0.9)), piv=(0, 0, 0.42))
mvs('chainKick', 'UpSpecial_ZipKick', [(0, key(CK0, lean=(8, 20, 0))), (5, key(CK0, lean=(34, 14, 0)), 'out'), (12, CK, 'in'), (30, CK), (33, key(CK, lean=(-44, 30, -8), kv=1, ku=0)), (39, key(BALL_, turn=(-120, 0, 0)), 'lin'), (46, key(AIR, turn=(-360, 0, 0), headw=0), 'lin')], air=True)
mvs('chainZip', 'UpSpecial_ToTheLedge', [(0, key(CK0, lean=(10, 14, 0))), (6, key(CK0, lean=(8, 0, 0), sp=(-4, 0, 0), ch=(-10, 0, 0), hd=(-26, 0, 0), R=('up', (0.120, -0.130, 0.960), dict(c=0.95)), L=('up', (0.120, -0.110, 0.900), dict(c=0.95)), la=(0.140, 0.120, 0.120), lf=(60, 12, 0), ra=(0.140, 0.080, 0.140), rf=(60, 12, 0)), 'out'), (60, key(CK0, lean=(12, 0, 0), sp=(-4, 0, 0), ch=(-10, 0, 0), hd=(-26, 0, 0), R=('up', (0.120, -0.130, 0.960), dict(c=0.95)), L=('up', (0.120, -0.110, 0.900), dict(c=0.95)), la=(0.140, 0.140, 0.120), lf=(60, 12, 0), ra=(0.140, 0.100, 0.140), rf=(60, 12, 0)))], air=True)
RL = lambda a: key(AIR, lean=(-4, 24 * a, 0), sp=(-4, 0, 0), ch=(-4, 14 * a, 0), hd=(4, -30 * a, 0), ku=1, kv=0, **({'R': ('reach', (0.120, -0.300, 0.720), dict(c=0.9)), 'L': ('back', (0.250, 0.080, 0.600), dict(c=0.9))} if a > 0 else {'L': ('reach', (0.120, -0.300, 0.700), dict(c=0.9)), 'R': ('back', (0.250, 0.080, 0.600), dict(c=0.9))}))
SPK0 = key(BALL_, headw=1, hd=(34, 0, 0), L=('up', (0.260, 0.030, 0.930), dict(c=0.05)), R=('up', (0.260, 0.030, 0.930), dict(c=0.05)), lean=(20, 0, 0), sp=(14, 0, 0), ch=(4, 0, 0))
SPK = key(STM, kv=1, ku=0, lean=(10, 14, 0), ra=(0.050, -0.090, 0.060), rf=(10, 0, 0), la=(0.170, -0.090, 0.330), lf=(10, 16, 0), lk=(1, -0.9, 0.3), hd=(36, -8, 0), L=('up', (0.280, 0.080, 0.900), dict(c=0.05)), R=('fling', (0.340, 0.060, 0.780)), jaw=10)
mvs('chainReel', 'UpSpecial_ReelAndSpike', [(0, RL(1)), (4, RL(-1), 'in'), (7.5, RL(1), 'in'), (11, RL(-1), 'in'), (15, SPK0, 'out'), (18, key(SPK0, hip=(0, 0, 0.02))), (20, SPK, 'in'), (25, key(SPK, ra=(0.050, -0.080, 0.050))), (32, AIR), (40, AIR)], air=True)
DN0 = S(hip=(0, 0.06, -0.210), lean=(34, 0, 0), sp=(8, 0, 0), ch=(6, 0, 0), nk=(-20, 0, 0), hd=(6, 0, 0), L=('down', (0.170, -0.220, 0.450), dict(c=0.05)), R=('down', (0.170, -0.220, 0.450), dict(c=0.05)))
ARCH = key(LEAP, headw=0, lean=(-10, 0, 0), sp=(-10, 0, 0), ch=(-12, 0, 0), nk=(-10, 0, 0), hd=(-20, 0, 0), L=('up', (0.180, 0.050, 0.930), dict(c=0.05)), R=('up', (0.180, 0.050, 0.930), dict(c=0.05)))
mvs('dspecial', 'DownSpecial_SmokeBackflip', [(0, S(hip=(0, 0.03, -0.130), L=('draw', (0.150, -0.080, 0.520), dict(c=0.8)), R=('draw', (0.150, -0.080, 0.520), dict(c=0.8)))), (3.4, DN0, 'in'), (6, key(ARCH, turn=(-20, 0, 0)), 'out'), (11, key(ARCH, turn=(-110, 0, 0)), 'lin'), (16, key(BALL_, turn=(-210, 0, 0)), 'lin'), (22, key(BALL_, turn=(-310, 0, 0)), 'lin'), (28, key(FALL, turn=(-360, 0, 0), headw=0), 'out'), (32, key(K, turn=(-360, 0, 0), headw=0, hd=(-20, 0, 0), hip=(0, 0.10, -0.225), R=WARD), 'in'), (40, key(G, turn=(-360, 0, 0), headw=0, hd=(-1, 0, 0)))], air=True)
SC0 = S(hip=(0, 0.045, -0.160), lean=(10, -30, 0), ch=(0, -26, 0), hd=(4, 44, 0), kr=1, rr=1, R=kn((0.260, 0.110, 0.800), (0, 0.6, -0.8), (0.1, -0.5, 0.8)), L=('ward', (0.180, -0.260, 0.660)))
SC = S(hip=(0, -0.070, -0.150), lean=(26, 34, 0), sp=(6, 12, 0), ch=(4, 28, 0), nk=(-12, -14, 0), hd=(4, -46, 0), kr=1, rr=1, R=kn((0.120, -0.310, 0.690), (0.2, 0.3, 0.9), (-0.3, -0.95, 0.1)), L=FLING, **LUNGE)
SC = aim(SC, 'R', FWD, stick=(0.2, 0.3, 0.9), fingers=(-0.3, -0.95, 0.1))
mvs('smokeCounter', 'DownSpecial_DaggerFromBehind', [(0, key(SC0, hip=(0, 0.03, -0.180))), (6, SC0), (9, SC, 'in'), (11, key(SC, lean=(28, 48, 0), ch=(6, 40, 0), hd=(4, -64, 0), R=kn((-0.030, -0.270, 0.620), (0.2, 0.3, 0.9), (-0.9, -0.45, 0.1))), 'out'), (21, key(SC, lean=(27, 46, 0), ch=(6, 38, 0), hd=(4, -62, 0), hip=(0, -0.060, -0.146), R=kn((-0.030, -0.270, 0.620), (0.2, 0.3, 0.9), (-0.9, -0.45, 0.1)))), (30, S(kr=1, rr=1, R=GRL)), (31.5, S(rr=1, R=GRL)), (40, key(G, rr=1))])
WC = key(B, hip=(0, 0.02, 0.02), lean=(6, 0, 0), sp=(-4, 0, 0), ch=(-8, 0, 0), nk=(-10, 0, 0), hd=(-10, 40, 0), L=('up', (0.210, -0.200, 0.830), dict(f=(0.25, -0.15, 0.95), p=(0, -1, -0.1), e=(1, 0.5, -0.4), c=0.02)), R=('up', (0.200, -0.210, 0.700), dict(f=(0.45, -0.15, 0.85), p=(0, -1, -0.1), e=(1, 0.5, -0.6), c=0.02)),
         la=(0.235, -0.150, 0.260), lf=(-70, 30, 0), lk=(1, -0.3, 0.5), ra=(0.225, -0.150, 0.180), rf=(-70, 30, 0), rk=(1, -0.3, 0.3))
mvs('wallCling', 'WallCling', [(0, key(WC, hip=(0, -0.04, 0.0), lean=(12, 0, 0), hd=(-10, 0, 0))), (5, key(WC, hip=(0, 0.045, -0.02)), 'out'), (12, WC), (40, WC)], air=True, live=lambda f, k: k.update(hd=k['hd'] + A(0, 0, 5 * sin(TAU * f / 14) if f > 18 else 0), hip=k['hip'] + A(0, 0, 0.006 * sin(TAU * f / 14) if f > 18 else 0)))

# =====================================================================================================================
# Powers
# =====================================================================================================================
S1a = S(hip=(0, 0.100, -0.200), lean=(10, -48, 0), sp=(4, -16, 0), ch=(0, -34, 0), nk=(0, 20, 0), hd=(4, 66, 0), ku=1, R=kn((0.330, 0.170, 0.740), (0.2, 0.9, 0.3), (0.3, -0.2, 0.9)), L=('ward', (0.160, -0.290, 0.730)), la=(0.226, -0.050, 0.072), ra=(0.214, 0.170, 0.084), rf=(14, 40, 0), rt=-14)
S1 = key(SS, cr=0, cs=0, cv=1, ku=1, kv=0, hip=(0, -0.105, -0.180), R=('reach', (0.110, -0.315, 0.700), dict(f=(0, -1, 0.05), p=(-0.2, 0, -1), c=0.4)))
S1 = aim(S1, 'R', FWD, f=(0, -1, 0.05), p=(-0.2, 0, -1), c=0.4)
mvs('super1', 'Super1_SerpentChain', [(0, key(S1a, ku=0, hip=(0, 0.06, -0.150), lean=(10, -10, 0), R=HIPR)), (3, key(S1a, hip=(0, 0.07, -0.160), lean=(10, -16, 0), R=HIPR)), (10, S1a, 'out'), (13, key(S1a, hip=(0, -0.07, -0.180), lean=(24, -8, 0), sp=(6, 0, 0), la=S1['la'], ra=S1['ra'], rf=(0, 16, 0), rt=0), 'in'), (16, S1, 'lin'), (30, key(S1, lean=(28, 38, 0))), (38, key(S1, lean=(10, -10, 0), hip=(0, 0.02, -0.140), hd=(4, 6, 0), R=('ward', (0.200, -0.120, 0.660), dict(c=0.9)))), (45, S(R=HIPR, lean=(10, 0, 0))), (54, G)])
SPIN = lambda y, **k: key(TOR, turn=(0, y, 0), lean=(14, 0, 0), **k)
mvs('serpentCombo', 'Super1_SpinningKnives', [(0, key(S1, la=AIR['la'], ra=AIR['ra'], lw=1, rw=1)), (4, key(RL(-1), lean=(-6, -20, 0)), 'out'), (8, RL(1), 'in'), (13, key(NAa, L=GRL, R=GRL, kl=1, kr=1), 'in'), (16, SPIN(100), 'in'), (53, SPIN(1900), 'lin'), (57, key(FLX, turn=(0, 1800, 0), headw=0, hip=(0, 0.05, 0)), 'out'), (60, key(FLE, turn=(0, 1800, 0)), 'in'), (70, key(FLE, turn=(0, 1800, 0), lean=(26, 0, 0))), (76, key(AIR, turn=(0, 1800, 0), kl=1, kr=1, L=GRL, R=GRL)), (77, key(AIR, turn=(0, 1800, 0), L=GRL, R=GRL)), (82, key(AIR, turn=(0, 1800, 0)))], air=True)
# the crescent on the end of the chain (drawn by the game); he turns with it, leaning out against the pull
JE = lambda y, lo=0.0: S(hip=(0, 0.060, -0.130 - lo), lean=(-14, 0, 0), sp=(2, 0, 0), ch=(4, 0, 0), nk=(4, 0, 0), hd=(10, 0, 0), headw=0, cv=0, ku=1, kv=0, turn=(0, y, 0), piv=(0, 0, 0), R=('reach', (0.100, -0.310, 0.700), dict(c=1)), L=('reach', (0.090, -0.285, 0.655), dict(c=1)), la=(0.240, 0.000, 0.072), ra=(0.240, -0.050, 0.072))
JF0 = S(hip=(0, 0.080, -0.150), lean=(-10, -30, 0), ch=(-10, -20, 0), hd=(0, 40, 0), headw=0, cv=0, ku=1, kv=0, turn=(0, 2160, 0), piv=(0, 0, 0), R=('over', (0.180, 0.080, 0.950), dict(c=1)), L=('over', (0.080, 0.040, 0.950), dict(c=1)))
JF = S(hip=(0, -0.090, -0.230), lean=(46, 10, 0), sp=(12, 0, 0), ch=(8, 0, 0), nk=(-34, 0, 0), hd=(-14, -6, 0), headw=0, cv=0, ku=1, kv=0, turn=(0, 2160, 0), piv=(0, 0, 0), R=('reach', (0.090, -0.330, 0.500), dict(c=1)), L=('reach', (0.090, -0.310, 0.460), dict(c=1)), **LUNGE)
mvs('super2', 'Super2_JadeExecution', [(0, S(hip=(0, 0.03, -0.120), R=GRB, L=HIPR)), (3, S(hip=(0, 0.03, -0.130), cr=1, R=rim((0.200, -0.180, 0.700), (-0.5, -0.5, 0.7), (-0.3, -0.8, -0.4)), L=('ward', (0.100, -0.250, 0.660), dict(c=0.8)))), (9, key(JE(-40), cv=1, cr=1, hd=(4, 30, 0)), 'out'), (12, JE(0), 'in'), (72, JE(2100, 0.03), 'lin'), (75, JF0, 'out'), (78, JF, 'in'), (90, key(JF, hip=(0, -0.085, -0.222))), (96, S(turn=(0, 2160, 0), piv=(0, 0, 0), headw=0, cv=1, kv=1, R=GRB, L=WARD)), (104, key(G, turn=(0, 2160, 0), piv=(0, 0, 0), headw=0, hd=(-1, 0, 0)))], at=78)
BR = key(SS, cr=0, cs=0)
mvs('breaker', 'FinalSmash_CrescentAndChain', [(0, key(SSa, hip=(0, 0.05, -0.120), lean=(10, -20, 0), cr=0, cs=0, R=GRB)), (2, key(SSa, hip=(0, 0.06, -0.130), lean=(10, -28, 0), cr=1, cs=0, R=GRB), 'lin'), (8, SSa, 'out'), (11.6, key(SS, cv=1), 'in'), (12, SS, 'lin'), (15, key(BR, lean=(28, 44, 0))), (18, key(S1a, cv=0, ku=1, R=HIPR, lean=(10, -20, 0))), (21, key(S1a, cv=0), 'out'), (24, key(S1, cv=0), 'in'), (44, key(S1, cv=0, lean=(28, 38, 0))), (56, key(WAIT, kv=1)), (70, WAIT)])
TCr = S(hip=(0, 0.0, -0.050), lean=(-4, 0, 0), ch=(-10, 0, 0), hd=(-24, 0, 0), cv=0, R=('up', (0.110, -0.100, 0.985), dict(c=0.05)), L=('ward', (0.220, -0.240, 0.600)))
TCw = S(hip=(0, 0.110, -0.200), lean=(8, -50, 0), sp=(2, -16, 0), ch=(0, -34, 0), nk=(0, 20, 0), hd=(4, 70, 0), cr=1, cs=0, R=rim((0.350, 0.130, 0.720), (0.55, 0.80, 0.2), (0, 0.1, -1)), L=('ward', (0.170, -0.280, 0.700)), la=(0.226, -0.030, 0.072), ra=(0.214, 0.170, 0.084), rf=(14, 40, 0), rt=-14)
TCh = key(FT, hip=(0, -0.120, -0.190), lean=(22, 28, 0), ch=(4, 26, 0), hd=(4, -36, 0), cs=0, la=(0.200, 0.250, 0.096), lf=(28, 34, 0), lt=-28, ra=(0.200, -0.260, 0.072))
mvs('thousandCuts', 'FinalSmash_ThousandCuts', [(0, key(S1, cv=0)), (6, S(cv=0, hip=(0, 0.05, -0.200), **X())), (88, S(cv=0, hip=(0, 0.05, -0.230), lean=(24, 0, 0), kl=1, kr=1, L=GRL, R=GRL)), (90, key(TCr, hip=(0, 0.03, -0.180), R=('ward', (0.180, -0.200, 0.760)))), (96, TCr, 'out'), (99.6, TCr), (100, key(TCr, cv=1, cr=1, cs=0, hip=(0, 0.02, -0.110), R=rim((0.120, -0.090, 0.960), (0, 0.1, 1), (-1, 0.1, 0))), 'lin'), (110, TCw, 'out'), (115, key(TCw, hip=(0, 0.116, -0.210))), (118, TCh, 'in'), (121, key(FTf, hip=(0, -0.120, -0.200), lean=(20, 50, 0), la=TCh['la'], ra=TCh['ra'], lf=TCh['lf'], lt=-28), 'out'),
                                                (136, key(FTf, hip=(0, -0.112, -0.194), lean=(20, 48, 0), la=TCh['la'], ra=TCh['ra'], lf=TCh['lf'], lt=-28)), (143, FTp), (145, key(FTp, cr=0, R=GRB)), (150, G)])

# =====================================================================================================================
# Emotes
# =====================================================================================================================
CRANE = S(hip=(-0.120, 0.0, -0.030), lean=(0, 0, 3), sp=(0, 0, 0), ch=(-3, 0, 0), nk=(0, 0, 0), hd=(-10, 0, -4), R=('up', (0.140, -0.110, 0.965), dict(f=(0, 0, 1), p=(-0.4, -0.9, 0), c=0.55)), L=('side', (0.190, -0.080, 0.520), dict(f=(-0.6, 0, -0.8), c=0.4)),
          ra=(0.110, 0.0, 0.072), rf=(0, 10, 0), rk=(0.2, -1, 0), la=(-0.020, -0.075, 0.250), lf=(30, -60, 0), lk=(1, -0.4, 0.1), cr=1, cb=1)
mvs('tauntUp', 'EmoteUp_FingerSpin', [(0, S(R=GRB)), (8, S(R=GRB, cr=0.0, hip=(0, 0.02, -0.08))), (16, S(hip=(-0.04, 0.01, -0.110), cr=1, R=rim((0.200, -0.180, 0.720), (-0.3, -0.5, 0.8), (-0.5, -0.8, -0.2)))), (30, key(CRANE, cs=200), 'out'), (100, key(CRANE, cs=2700), 'lin'), (110, S(hip=(-0.04, 0.02, -0.090), cr=1, cs=2880, R=rim((0.140, 0.040, 0.800), (-0.2, 0.75, -0.3), (-0.9, 0, 0.2)))), (114, S(cr=0, cs=2880, R=GRB)), (128, key(G, cs=2880))],
    at=30, settle_feet=False, live=lambda f, k: k.update(hip=k['hip'] + A(0.006 * sin(TAU * f / 40), 0, 0), lean=k['lean'] + A(0, 0, 2 * sin(TAU * f / 40 - 0.5))) if 28 < f < 102 else None)
CR = S(hip=(0, 0.01, -0.020), lean=(0, 4, 0), sp=(0, 0, 0), ch=(-3, 0, 0), nk=(0, 0, 0), hd=(0, -4, 0), la=(0.160, 0.02, 0.072), lf=(0, 16, 0), ra=(0.160, -0.01, 0.072), rf=(0, 14, 0), lk=(0.4, -1, 0), rk=(0.4, -1, 0), L=('bow', (0.000, -0.190, 0.600), dict(f=(-0.95, -0.1, 0.2), p=(0, 0.9, -0.3), c=0.3)), R=('bow', (0.010, -0.215, 0.565), dict(f=(-0.95, -0.1, 0.25), p=(0, 0.9, -0.3), c=0.3)))
BOW = key(CR, hip=(0, 0.060, -0.035), lean=(30, 4, 0), sp=(10, 0, 0), ch=(6, 0, 0), nk=(8, 0, 0), hd=(50, 0, 0))
mvs('tauntDown', 'EmoteDown_Bow', [(0, S(hip=(0, 0.03, -0.080))), (16, CR), (30, key(CR, hd=(4, 0, 0))), (48, BOW), (76, key(BOW, hip=(0, 0.060, -0.040))), (94, CR), (110, G)], at=48)
RUBP = S(hip=(0, 0.02, -0.070), lean=(8, 6, 0), ch=(4, 0, 0), hd=(16, -4, 6), kl=1, kr=1)
rub = lambda q: key(RUBP, L=kn((0.090, -0.215, 0.680 - 0.012 * q), (-0.75, -0.45, 0.45), (-0.5, -0.1, -0.85), e=(1, 0.2, 0)), R=kn((0.110, -0.235 + 0.050 * q, 0.660 + 0.050 * q), (-0.75, -0.30, 0.60), (-0.5, -0.4, -0.75), e=(1, 0.2, 0)))
LOOKE = key(RUBP, hip=(0.01, 0.03, -0.060), lean=(4, 10, 0), ch=(-4, 6, 0), hd=(-2, -26, -8), R=kn((0.180, -0.225, 0.830), (0.0, -0.10, 0.98), (-0.5, -0.8, 0)), L=kn((0.260, -0.060, 0.520), (0.1, -0.8, -0.4), (0, -0.4, -0.9)))
mvs('tauntSide', 'EmoteRight_KnifeRub', [(0, S(L=GRL, R=GRL)), (6, S(kl=1, kr=1, L=GRL, R=GRL)), (18, rub(1), 'out'), (25, rub(-1), 'in'), (32, rub(1)), (39, rub(-1), 'in'), (46, rub(1)), (53, rub(-1), 'in'), (66, LOOKE, 'out'), (82, key(LOOKE, hd=(-4, -28, -12))), (98, key(LOOKE, hd=(2, 24, 6), L=kn((0.180, -0.225, 0.820), (0.0, -0.10, 0.98), (-0.5, -0.8, 0)), R=kn((0.260, -0.060, 0.520), (0.1, -0.8, -0.4), (0, -0.4, -0.9)))), (112, S(kl=1, kr=1, L=GRL, R=GRL)), (114, S(L=GRL, R=GRL)), (124, G)], at=36)
# the fly and the tongue are the game's (FighterView.Kroakus): it's caught on frame 60
NOSE = S(hip=(0, 0.02, -0.080), hd=(-8, -30, 6))
WHO = S(hip=(0, 0.03, -0.060), lean=(0, 0, 0), sp=(0, 0, 0), ch=(-4, 0, 0), hd=(-8, 30, -6), L=('back', (0.130, 0.110, 0.520), dict(f=(-0.8, 0.2, -0.5), p=(0, 0.9, 0), c=0.4)), R=('back', (0.130, 0.120, 0.500), dict(f=(-0.8, 0.2, -0.5), p=(0, 0.9, 0), c=0.4)), la=(0.160, 0.02, 0.072), ra=(0.160, -0.01, 0.072))
mvs('tauntLeft', 'EmoteLeft_Fly', [(0, S(hd=(-4, -20, 4))), (14, NOSE), (26, key(NOSE, hd=(-20, 6, -4))), (38, key(NOSE, hd=(-6, 26, 4))), (50, S(hip=(0, 0.05, -0.100), hd=(-8, 0, 0), lean=(4, 6, 0))), (57, S(hip=(0, 0.065, -0.120), hd=(2, 0, 0), nk=(6, 0, 0), lean=(4, 4, 0), jaw=4)), (60, S(hip=(0, -0.045, -0.110), lean=(26, 0, 0), nk=(-16, 0, 0), hd=(-14, 0, 0), jaw=32), 'in'), (65, S(hip=(0, -0.040, -0.110), lean=(24, 0, 0), nk=(-16, 0, 0), hd=(-12, 0, 0), jaw=30)), (69, S(hip=(0, 0.02, -0.080), hd=(6, 0, 0), jaw=0), 'in'), (75, S(hip=(0, 0.02, -0.080), hd=(12, 0, 0), jaw=0)),
                                   (84, WHO), (94, key(WHO, hd=(-8, -34, 6))), (102, key(WHO, hd=(-8, -34, 6))), (111, key(WHO, hd=(-10, 6, 0), hip=(0, 0.03, -0.050))), (126, G)], at=60)
