"""Jackpot's moves: each is as long as the move is (moves.py), its blow on the first frame that hits. What the owner asked of each is in
docs/jackpot-moveset.md, what each has to say in docs/jackpot-motion.md. His way of striking: a small early wind-up, the wrist last, and
then the palm turns up as if he were showing you the card. With something out of the slot machine in his hands he's another fighter:
the umbrella (J1) is fenced with, the lid (J2) is a shield he throws, the bag (J3) swings him as much as he swings it."""
from states import *  # noqa: F401,F403
from states import AIR, BALL_, BRAKE, BRIM, C, CLIP_OF, COIL, DNB, FALL, G, GH, HG, K, LEAP, LIMP, N, NAILS, PERCH, PULL, PUSH, RUN0, S, SHOW, SITUP, SQ, STAND, STATES, THRONE, TRIP, UPB, W, Z, breathe, shiver, w
from motion import mix, place
from moves import M as MOVES, impact
from poser import M as SIDE, unit

HIPS, LEGS = ('hip', 'lean', 'turn'), ('la', 'lf', 'lk', 'lt', 'lw', 'ra', 'rf', 'rk', 'rt', 'rw')
BACK, HEAD = ('sp', 'ch'), ('nk', 'hd', 'headw')
hand = lambda h: tuple(h + q for q in ('at', 'f', 'p', 'e', 'c', 'w', 'ext'))
KICKS = {'dashAttack', 'bair', 'uair', 'fthrow', 'getupAttackDown'}
LEFTIES = {'jab2', 'utilt', 'uthrow'}
BOTHS = {'jab3', 'dsmash', 'nair', 'dair', 'super1', 'super2', 'dthrow', 'bthrow', 'getupAttack', 'getupAttackTrip', 'nairJ1', 'dsmashJ1', 'usmashJ1', 'dairJ1', 'dairJ2', 'nairJ2', 'dspecial', 'slotWin', 'slotLose', 'uspecial', 'breakerThrow'}


def whip(move, keys, hit):
    """Puts a beat inside the blow: his hips are nearly there first, then his back, then whatever strikes; his other hand and his eyes
    get there just after. (An interpolated key pose moves the whole of him at once.)"""
    i = next((i for i in range(1, len(keys)) if abs(keys[i][0] - hit) < 1.01 and len(keys[i]) > 2 and keys[i][2] in ('in', 'lin', 'hit')), None)
    while i and i > 1 and keys[i][0] - keys[i - 1][0] < 2:
        i -= 1                                                        # (the release is a frame of its own)
    if not i or keys[i][0] - keys[i - 1][0] < 2 or move in BOTHS:
        return keys
    (f0, a, *_), (f1, b, *_) = keys[i - 1], keys[i]
    kick, o = move in KICKS, 'R' if move in LEFTIES else 'L'
    early, mid, late, near = mix(a, b, 0.86), mix(a, b, 0.52), mix(a, b, 0.14), mix(a, b, 0.70)
    lead, land = dict(a), dict(b)
    for ks, q in ((HIPS, early), (BACK, early if kick else mid), (LEGS, late if kick else early), (HEAD, mid), (hand('L') + hand('R'), late)):
        lead.update({n: q[n] for n in ks})
    if kick:
        lead.update({n: early[n] for n in ('la', 'lf', 'lk', 'lt', 'lw')})
        lead.update({n: mid[n] for n in hand('L') + hand('R')})
    for ks in ((hand('L') + hand('R')) if kick else hand(o), HEAD):
        land.update({n: near[n] for n in ks})
    out = keys[:i] + [(f1 - min(1.5, 0.45 * (f1 - f0)), lead, 'io'), (f1, land, 'out')]
    rest = keys[i + 1:]
    return out + ([] if rest and rest[0][0] - f1 < 2.6 else [(f1 + 2, b, 'out')]) + rest


GLANCES = {'bair', 'bairJ1', 'bairJ2', 'bairJ3', 'bthrow', 'dspecial', 'slotWin', 'slotLose', 'uthrow', 'nspecial'}      # (moves he really looks away in)


def quick(keys):
    """The input shows at once: by the second frame his back and the hand are most of the way into the wind-up, his legs only starting."""
    (f0, a, *_), (f1, b, *_) = keys[0], keys[1]
    if f1 - f0 < 3.5:
        return keys
    o = mix(a, b, 0.62)
    for ks, k in ((BACK + ('lean',), 0.82), (HEAD, 0.70), (hand('L') + hand('R'), 0.76), (LEGS, 0.45)):
        q = mix(a, b, k)
        o.update({n: q[n] for n in ks})
    return [keys[0], (f0 + 2, o, 'out'), (f1, b, 'out')] + keys[2:]


def settle(keys):
    """He comes back in two: his body a little past the stance, his hands still on their way; then the rest of him."""
    (f0, a, *_), (f1, b, *_) = keys[-2], keys[-1]
    if f1 - f0 < 9:
        return keys
    o = mix(a, b, 0.92)
    for ks, k in ((('hip', 'lean') + BACK, 1.14), (HEAD, 0.86), (hand('L'), 0.66), (hand('R'), 0.80), (LEGS, 1.0)):
        q = mix(a, b, k)
        o.update({n: q[n] for n in ks})
    o.update({n: mix(a, b, 1.0)[n] for n in ('Lhat', 'Rhat', 'turn')})
    return keys[:-1] + [(f0 + 0.56 * (f1 - f0), o, 'io'), (f1, b, 'io')]


def mvs(move, name, keys, total=None, at=None, **kw):
    """His eyes stay on whoever he's hitting, however far his body turns."""
    n = total or MOVES[move]['total']
    if move not in GLANCES and not move.startswith('taunt'):
        keys = [(q[0], key(q[1], hd=tuple(q[1]['hd'] * A(1, 0.2, 1))) if q[1]['headw'] == 1 else q[1], *q[2:]) for q in keys]
    hit = impact(MOVES[move]) if at is None else at
    keys = whip(move, keys, hit)
    if hit > 3:
        keys = quick(keys)
    if not move.startswith('dair') and move != 'dspecial':
        keys = settle(keys)
    C['Jackpot_' + name] = clip(n, keys, **kw)
    CLIP_OF[move] = ('Jackpot_' + name, round(hit / n, 4))


_b = {b[0]: b[2] for b in bones()}
SHO = A(*_b['upperarm.l'])
REACH = 0.97 * (np.linalg.norm(A(*_b['lowerarm.l']) - SHO) + np.linalg.norm(A(*_b['hand.l']) - A(*_b['lowerarm.l'])))


def aim(k, side, way, reach=REACH, **o):
    """The key pose with an arm out along `way` (in the world, left-hand numbers), so a blow goes straight ahead however he's turned.
    stick= / fingers=: which way a held thing points; f=, p=: which way the fingers point and the palm faces."""
    m = SIDE['.l' if side == 'L' else '.r']
    at = in_chest(place(k), SHO * m) * m + unit(way) * reach
    if 'stick' in o:
        o.update(grip(o.pop('stick'), o.pop('fingers')))
    return key(k, **{side: ('guard', at, dict(dict(e=(0.8, 0.5, 0.0), w=1.0), **o))})


def st(at, stick, fingers, e=(0.8, 0.5, 0.0), w=0.0):
    """A hand holding something that points along `stick`, its fingers pointing along `fingers` (left-hand numbers)."""
    return ('guard', at, dict(grip(stick, fingers), e=e, w=w))


ed = dict(f=(0, -1, 0.03), p=(-1, 0, 0), c=0.16)                      # a card held out edge on, thumb up
up_ = dict(f=(0, -1, 0.10), p=(-0.25, 0, 0.97), c=0.12)               # ...and shown
FF = (0.02, -1, 0.02)
LUNGE = dict(la=(0.115, 0.205, Z + 0.020), lf=(18, 34, 0), lt=-18, lk=(0.6, -1, 0), ra=(0.105, -0.215, Z), rf=(0, 6, 0), rk=(0.4, -1, 0))
LUNGEL = dict(ra=(0.115, 0.190, Z + 0.020), rf=(18, 34, 0), rt=-18, rk=(0.6, -1, 0), la=(0.105, -0.210, Z), lf=(0, 6, 0), lk=(0.4, -1, 0), lt=0)
HID = ('hide', (0.115, 0.140, 0.545))
OPEN = ('show', (0.330, 0.060, 0.660))
FL = lambda x, y, z=0.085: ('floor', (x, y, z), w(f=(0.05, -0.90, -0.42), p=(0, 0.42, -0.90), e=(0.9, 0.6, 0.3), ext=24))
CC = ('c1', 'c2', 'c3', 'c4', 'c5', 'c6')


def cards(size, spots, tr=None):
    """The floating cards at places in his own space: (x, y, z), each its own (pitch, yaw, roll)."""
    o = {}
    for i, p in enumerate(spots):
        o.update({f'c{i + 1}': size, f'c{i + 1}at': p, f'c{i + 1}tr': (tr[i] if tr else (0, 0, 0))})
    return o


# =====================================================================================================================
# Jabs: a card across, the other hand back across, and three out of the air
# =====================================================================================================================
J1a = S(hip=(0.015, 0.035, -0.055), lean=(4, -6, -3), ch=(2, -16, 0), hd=(5, 12, 4), R=('cross', (0.020, -0.190, 0.660), dict(c=0.2)))
J1 = S(hip=(0.010, -0.030, -0.065), lean=(9, 32, -2), sp=(4, 8, 0), ch=(3, 18, 0), L=HID, card_r=1.25, **LUNGE)
J1 = aim(J1, 'R', (0.05, -1, 0.04), **ed)
J1f = key(J1, lean=(8, 40, -2), ch=(3, 28, 0), R=('show', (0.330, -0.140, 0.690), dict(f=(0.75, -0.6, 0.1), p=(0.0, -0.1, 1))))
mvs('jab1', 'Jab1_CardSlash', [(0, key(J1a, hip=(0.02, 0.028, -0.048))), (2.4, J1a, 'out'), (4, J1, 'in'), (6, J1f, 'out'), (11, key(J1f, hip=(0.012, -0.018, -0.060))), (18, G)])
J2a = key(J1f, hip=(0.010, 0.005, -0.060), lean=(8, 44, -2), ch=(2, 26, 0), hd=(5, -30, 4), L=('cross', (0.030, -0.185, 0.640), dict(c=0.2)), card_l=0.6)
J2 = N(hip=(-0.010, -0.035, -0.068), lean=(10, -24, 3), sp=(4, -8, 0), ch=(3, -16, 0), hd=(5, 24, -4), card_l=1.25, card_r=0.8, R=('hang', (0.230, 0.060, 0.480), dict(c=0.3)), **LUNGEL)
J2 = aim(J2, 'L', (0.05, -1, 0.02), **ed)
J2f = key(J2, lean=(9, -36, 3), ch=(3, -28, 0), L=('show', (0.330, -0.130, 0.680), dict(f=(0.75, -0.6, 0.1), p=(0.0, -0.1, 1))))
mvs('jab2', 'Jab2_ReverseSlash', [(0, key(J2a, card_l=0.2)), (2.4, J2a, 'out'), (4, J2, 'in'), (6, J2f, 'out'), (11, key(J2f, hip=(-0.008, -0.022, -0.062))), (19, G)])
SP3 = [(0.10, -0.22, 0.88), (0.0, -0.24, 0.96), (-0.10, -0.22, 0.88)]
HT3 = [(0.08, -0.60, 0.50), (0.0, -0.66, 0.56), (-0.08, -0.60, 0.62)]
J3a = N(hip=(0.010, 0.050, -0.080), lean=(-2, -6, 0), ch=(-4, -10, 0), hd=(2, 6, 0), R=('up', (0.140, -0.130, 0.830), dict(c=0.1)), L=HID, **cards(1.0, SP3, [(0, 90, 0)] * 3))
J3 = N(hip=(0.006, -0.050, -0.085), lean=(14, 26, 0), sp=(5, 6, 0), ch=(4, 14, 0), L=OPEN, **LUNGE, **cards(1.5, HT3, [(-90, 90, 20), (-90, 90, 0), (-90, 90, -20)]))
J3 = aim(J3, 'R', (0.0, -1, 0.02), f=(0, -0.75, 0.66), p=(0, -0.75, -0.66), c=0.0)
J3f = key(J3, **cards(0, [(0.10, -0.80, 0.46), (0, -0.86, 0.56), (-0.1, -0.80, 0.66)]), R=('deal', (0.180, -0.280, 0.680)))
mvs('jab3', 'Jab3_ThreeCards', [(0, key(J3a, **cards(0.2, [(0.05, -0.2, 0.7)] * 3))), (4, J3a, 'out'), (6, key(J3a, hip=(0.01, 0.056, -0.086))), (8, J3, 'in'), (11, key(J3, hip=(0.006, -0.056, -0.090), **cards(1.0, [(0.09, -0.72, 0.47), (0, -0.78, 0.56), (-0.09, -0.72, 0.65)], [(-90, 90, 40), (-90, 90, 0), (-90, 90, -40)])), 'out'), (13, J3f, 'out'), (22, key(J3f, hip=(0.010, -0.03, -0.070))), (36, G)])

# =====================================================================================================================
# Dash attack and tilts
# =====================================================================================================================
SL = N(hip=(0, 0.060, -0.300), lean=(-26, 62, 14), sp=(6, 6, 0), ch=(4, 8, 0), nk=(4, -20, 0), hd=(8, -28, 0), headw=0.7, sit=0.5, L=FL(0.150, 0.250), R=BRIM[:1] + ((0.176, -0.085, 0.900),),
       la=(0.090, -0.240, Z + 0.015), lf=(-10, 20, 0), lk=(0.5, -0.6, 0.9), ra=(0.120, -0.060, Z + 0.010), rf=(0, 40, 0), rk=(0.8, -0.8, 0.5), tail=(-24, 120), tcurl=-20)
SL0 = key(SL, hip=(0, 0.040, -0.200), lean=(10, 10, 6), headw=1, sit=0, L=('hang', (0.240, 0.140, 0.420)), tail=(-10, -60), tcurl=10)
mvs('dashAttack', 'DashAttack_TailSweep', [(0, key(RUN0, hip=(0, 0.02, -0.110))), (3.6, SL0, 'out'), (7, SL, 'in'), (11, key(SL, tail=(-26, 165), lean=(-28, 80, 14)), 'out'), (21, key(SL, tail=(-22, 150), lean=(-24, 76, 12), hip=(0, 0.06, -0.290))), (30, key(K, L=BRIM)), (40, G)])
FTa = N(hip=(0.005, 0.070, -0.075), lean=(2, -26, -3), ch=(0, -24, 0), hd=(5, 30, 4), knuckles=0.8, R=('back', (0.200, 0.110, 0.640), dict(c=1.0, f=(0.1, -0.9, 0.2), p=(-0.95, -0.05, 0))), L=('loose', (0.170, -0.220, 0.640)))
FT = N(hip=(0.004, -0.060, -0.085), lean=(13, 36, -2), sp=(5, 8, 0), ch=(4, 20, 0), knuckles=1.25, L=('hide', (0.170, 0.150, 0.560)), **LUNGE)
FT = aim(FT, 'R', FF, f=(0, -1, 0), p=(-0.2, 0, -1), c=1.0)
mvs('ftilt', 'ForwardTilt_ChipKnuckles', [(0, key(FTa, hip=(0.01, 0.05, -0.060), knuckles=0.3)), (3.4, FTa, 'out'), (5, key(FTa, hip=(0.005, 0.074, -0.080), knuckles=1.05, knucklest=(120, 0, 0))), (7, key(FT, knucklest=(260, 0, 0)), 'in'), (10, key(FT, hip=(0.004, -0.066, -0.092), knucklest=(420, 0, 0), knuckles=1.4), 'out'), (16, key(FT, hip=(0.006, -0.045, -0.076), knuckles=0.5, knucklest=(560, 0, 0))), (19, key(FT, hip=(0.008, -0.02, -0.066), knuckles=0, knucklest=(620, 0, 0), R=('deal', (0.210, -0.240, 0.640)))), (27, G)])
UTa = N(hip=(0.02, 0.045, -0.165), lean=(24, 28, -4), sp=(8, 0, 0), ch=(6, 14, 0), nk=(-16, 0, 0), hd=(0, -20, 0), L=('paw', (0.180, 0.020, 0.420), dict(f=(0, -0.6, -0.8), p=(0, -0.8, 0.6))), R=('loose', (0.200, -0.180, 0.620)), tail=(-10, 0))
UT = N(hip=(-0.01, -0.030, 0.020), lean=(-6, -24, 4), sp=(-6, -6, 0), ch=(-10, -12, 0), nk=(-6, 0, 0), hd=(-24, 16, 0), L=('up', (0.080, -0.150, 0.975), dict(f=(0.0, -0.35, 0.93), p=(0, 0.93, 0.35), c=0.42)), R=('hide', (0.170, 0.120, 0.500)),
       la=(0.090, -0.080, Z + 0.035), lf=(34, 8, 0), lt=-30, ra=(0.110, 0.080, Z + 0.055), rf=(48, 14, 0), rt=-40, tail=(-30, 0), tcurl=0)
mvs('utilt', 'UpTilt_LuckyUppercut', [(0, key(UTa, hip=(0.02, 0.035, -0.120))), (3.4, UTa, 'out'), (6, key(UT, hip=(0, -0.04, -0.060), lean=(4, 6, 0), hd=(-8, 0, 0), L=('reach', (0.090, -0.300, 0.700), dict(f=(0, -0.7, 0.7), p=(0, 0.7, 0.7), c=0.42))), 'in'), (8, UT, 'out'), (13, key(UT, hip=(-0.01, -0.024, 0.010), L=('up', (0.100, -0.090, 0.985), dict(c=0.3)))), (20, S(card_r=0, hip=(0.01, 0.01, -0.070), L=('show', (0.260, -0.09, 0.700)))), (29, G)])
DTa = key(K, hip=(0.01, 0.120, -0.245), lean=(50, -16, 0), ch=(10, -20, 0), hd=(4, 24, 0), L=FL(0.140, -0.120), R=('cross', (0.040, -0.170, 0.420), dict(c=0.4)))
DT = key(K, hip=(0, 0.070, -0.262), lean=(64, 26, 0), sp=(12, 10, 0), ch=(4, 20, 0), nk=(-42, -10, 0), hd=(4, -30, 0), L=FL(0.150, 0.040), R=('paw', (0.130, -0.400, 0.105), w(f=(-0.1, -0.95, -0.30), p=(-0.8, 0.15, -0.55), e=(0.8, 0.5, 0.5))))
DTf = key(DT, lean=(60, 48, 0), ch=(4, 32, 0), hd=(4, -54, 0), R=('paw', (0.330, -0.250, 0.130), w(f=(0.8, -0.55, -0.25), p=(0.3, 0.6, -0.7), e=(0.8, 0.5, 0.5))))
mvs('dtilt', 'DownTilt_ClawSweep', [(0, key(DTa, hip=(0.01, 0.115, -0.240))), (2.8, DTa, 'out'), (5, DT, 'in'), (7, DTf, 'out'), (13, key(DTf, hip=(0, 0.082, -0.258))), (23, K)])

# =====================================================================================================================
# Smashes. The fist grows for as long as he holds it (the game sizes it: FighterView.Jackpot)
# =====================================================================================================================
FSa = N(hip=(0.004, 0.120, -0.110), lean=(-4, -40, -4), sp=(-2, -10, 0), ch=(-4, -30, 0), nk=(0, 14, 0), hd=(6, 50, 4), fist=0.55, fisto=(0.17, 0, 0), R=('back', (0.230, 0.170, 0.720), dict(c=1.0, f=(0.2, 0.55, 0.75), p=(-0.95, 0.1, 0.1))), L=('reach', (0.100, -0.260, 0.700), dict(c=0.05, f=(0, -0.7, 0.7))),
        la=(0.115, 0.170, Z), lf=(0, 44, 0), ra=(0.115, -0.120, Z), tail=(24, 20))
FS = N(hip=(0, -0.130, -0.130), lean=(24, 42, -2), sp=(8, 12, 0), ch=(6, 26, 0), nk=(-8, -14, 0), fist=1.0, fisto=(0.13, 0, 0), L=('hide', (0.190, 0.190, 0.600)), la=(0.115, 0.250, Z + 0.035), lf=(30, 36, 0), lt=-30, ra=(0.110, -0.290, Z), rf=(0, 4, 0), tail=(6, -10))
FS = aim(FS, 'R', (0.0, -1, 0.0), f=(0, -1, 0), p=(-0.1, 0, -1), c=1.0)
mvs('fsmash', 'ForwardSmash_AllIn', [(0, N(hip=(0.01, 0.05, -0.070), lean=(2, 6, 0), R=('deal', (0.200, -0.120, 0.600)), fist=0.05, fisto=(0.17, 0, 0))), (6, FSa, 'out'), (9, key(FSa, hip=(0.004, 0.126, -0.118))), (13.5, key(FSa, hip=(0.004, 0.140, -0.128), lean=(-7, -46, -4), fist=0.7)), (17, FS, 'in'), (21, key(FS, hip=(0, -0.146, -0.144), lean=(28, 48, -2), fist=1.12), 'out'), (30, key(FS, hip=(0, -0.136, -0.134), fist=0.95)), (36, key(FS, hip=(0, -0.100, -0.110), fist=0.0)), (41, N(hip=(0.006, -0.03, -0.080), lean=(8, 24, 0), R=('deal', (0.220, -0.230, 0.620)))), (52, G)], live=shiver(6, 10, 0.9))
USa = N(hip=(0.01, 0.050, -0.185), lean=(24, 6, 0), sp=(8, 0, 0), ch=(6, 0, 0), nk=(-14, 0, 0), hd=(-4, -4, 0), chip=0.8, R=('paw', (0.110, -0.180, 0.420), dict(f=(-0.3, -0.7, -0.4), p=(-0.2, -0.3, 0.9), c=0.7)), L=('paw', (0.110, -0.180, 0.420), dict(f=(-0.3, -0.7, -0.4), p=(-0.2, -0.3, 0.9), c=0.7)))
US = N(hip=(0, 0.0, 0.015), lean=(-6, 10, 0), sp=(-6, 0, 0), ch=(-12, 0, 0), nk=(-8, 0, 0), hd=(-34, -6, 0), R=('up', (0.110, -0.090, 0.985), dict(f=(0.1, -0.1, 1), p=(-0.1, -0.9, 0.2), c=0.02)), L=('up', (0.110, -0.090, 0.975), dict(f=(0.1, -0.1, 1), p=(-0.1, -0.9, 0.2), c=0.02)), la=(0.110, 0.06, Z + 0.035), lf=(36, 20, 0), lt=-34, ra=(0.110, -0.06, Z + 0.035), rf=(36, 8, 0), rt=-34, tail=(-30, 0))
USh = key(US, hip=(0, 0.02, -0.050), R=('up', (0.240, -0.170, 0.900), dict(f=(0.4, -0.5, 0.75), p=(-0.3, -0.75, -0.4), c=0.05)), L=('up', (0.240, -0.170, 0.890), dict(f=(0.4, -0.5, 0.75), p=(-0.3, -0.75, -0.4), c=0.05)), la=STAND['la'], lf=STAND['lf'], lt=0, ra=STAND['ra'], rf=STAND['rf'], rt=0)
mvs('usmash', 'UpSmash_CoinFireworks', [(0, key(USa, hip=(0.01, 0.04, -0.130), chip=0.2)), (5, USa, 'out'), (7, key(USa, hip=(0.01, 0.054, -0.195))), (11, US, 'in'), (15, USh, 'out'), (23, key(USh, hip=(0, 0.026, -0.064))), (25, key(USh, hip=(0, 0.03, -0.090), R=('show', (0.340, -0.06, 0.880)), L=('show', (0.340, -0.05, 0.880))), 'in'), (32, key(USh, hip=(0, 0.024, -0.080), hd=(-24, -4, 0), R=('show', (0.330, -0.06, 0.820)), L=('show', (0.330, -0.05, 0.820)))), (50, G)], live=shiver(5, 8, 0.8))
WHE = lambda a, s=1.0, **k: dict(wheel=s, wheelat=(0, 0.0, 0.012), wheeltr=(0, a, 0), **k)
DSa = N(hip=(0, 0.030, -0.150), lean=(18, 0, 0), sp=(8, 0, 0), ch=(4, 0, 0), nk=(-10, 0, 0), hd=(4, 0, 0), R=('cross', (0.060, -0.200, 0.560), dict(c=0.1)), L=('cross', (0.060, -0.190, 0.590), dict(c=0.1)), la=(0.110, 0.040, Z + 0.05), lf=(0, 20, 0), ra=(0.110, -0.040, Z + 0.05), rf=(0, 20, 0), **WHE(0, 0.85))
DSs = lambda a, **k: key(DSa, hip=(0, 0.02, -0.120), lean=(6, 10, 0), hd=(6, 0, 0), R=('show', (0.330, -0.04, 0.560), dict(p=(0, 0, -1))), L=('show', (0.330, 0.0, 0.560), dict(p=(0, 0, -1))), wheeltr=(0, a, 0), wheel=1.0, **k)
mvs('dsmash', 'DownSmash_RouletteWheel', [(0, key(DSa, wheel=0.1, hip=(0, 0.03, -0.090), la=STAND['la'], ra=STAND['ra'])), (4, DSa, 'out'), (6, key(DSa, hip=(0, 0.034, -0.162))), (9, DSs(160), 'in'), (22, DSs(1300), 'lin'), (26, key(DSs(1640), hip=(0, 0.03, -0.170), wheel=1.12, R=('show', (0.340, -0.04, 0.480), dict(p=(0, 0, -1))), L=('show', (0.340, 0.0, 0.480), dict(p=(0, 0, -1)))), 'in'), (34, key(DSs(1840), wheel=0.9, hip=(0, 0.026, -0.150)), 'out'), (41, key(DSs(1900), wheel=0.0, hip=(0, 0.02, -0.100), la=STAND['la'], ra=STAND['ra'], lf=STAND['lf'], rf=STAND['rf'])), (54, G)], live=shiver(5, 7, 0.7))

# =====================================================================================================================
# Aerials
# =====================================================================================================================
NAp = N(hip=(0, 0, 0.01), lean=(6, 0, 0), sp=(6, 0, 0), ch=(4, 0, 0), headw=0, hd=(6, 0, 0), R=('cross', (0.080, -0.190, 0.640)), L=('cross', (0.080, -0.180, 0.670)), la=(0.080, -0.060, 0.260), lf=(30, 8, 0), lw=1, lk=(0.4, -1, 0.3), ra=(0.080, 0.050, 0.170), rf=(56, 8, 0), rw=1, rk=(0.4, -1, 0), tail=(-10, 30))
NA = lambda t, r=1.15, rr=0.34, **k: key(NAp, turn=(0, t, 0), ring=r, rr=rr, rturn=2.2 * t, rz=0.12, rtilt=(8, 6), **k)
mvs('nair', 'NeutralAir_CardOrbit', [(0, key(AIR, ring=0.1, rr=0.12, rz=0.12)), (3.5, key(NAp, turn=(0, -24, 0), ring=0.7, rr=0.18, rturn=-30, rz=0.12), 'out'), (6, NA(40), 'in'), (22, NA(640), 'lin'), (26, NA(760, 1.35, 0.42, R=('show', (0.330, -0.08, 0.700)), L=('show', (0.330, 0.02, 0.700)), sp=(-4, 0, 0), ch=(-6, 0, 0)), 'in'), (31, NA(810, 0.7, 0.55, R=('show', (0.330, -0.08, 0.680)), L=('show', (0.330, 0.02, 0.680)))), (34, NA(822, 0, 0.6, R=('show', (0.310, -0.11, 0.660)), L=('show', (0.290, 0.06, 0.620)))), (42, key(AIR, turn=(0, 720 + 100 * 0, 0), headw=0, hd=(4, 0, 0)))], air=True)
# the chain of cards is six of them strung out from his hand
def chain(a0, a1, r=0.10, x=0.0, o=(0, -0.10, 0.70), size=1.0):
    """Six cards in a bent line from beside his shoulder: a0..a1 the angle (deg; 0 ahead, 90 up) from the first to the last."""
    at, tr = [], []
    p = A(*o)
    for i in range(6):
        a = np.radians(a0 + (a1 - a0) * i / 5)
        d = A(0, -np.cos(a), np.sin(a))
        p = p + d * r * (1.2 if i == 0 else 1)
        at.append((x, p[1], p[2])); tr.append((90 - np.degrees(a), 90, 0))
    return cards(size, at, tr)


FAa = N(hip=(0, 0.02, 0.0), lean=(-14, -20, 0), sp=(-6, -6, 0), ch=(-10, -16, 0), nk=(4, 0, 0), hd=(10, 24, 0), R=('over', (0.170, 0.100, 0.900), dict(c=0.5)), L=('reach', (0.110, -0.250, 0.680), dict(c=0.05)), la=(0.105, 0.090, 0.220), lf=(50, 12, 0), lw=1, ra=(0.105, 0.040, 0.160), rf=(50, 8, 0), rw=1, tail=(20, 0), **chain(140, 200, 0.075, -0.17, (0, 0.10, 0.95), 0.9))
FA1 = N(hip=(0, -0.01, 0.01), lean=(4, 10, 0), ch=(0, 6, 0), hd=(4, -8, 0), L=OPEN, la=(0.105, 0.080, 0.230), lf=(50, 12, 0), lw=1, ra=(0.105, -0.120, 0.250), rf=(16, 8, 0), rw=1, **chain(55, 90, 0.085, -0.10, (0, -0.28, 0.85), 1.0))
FA1 = aim(FA1, 'R', (0, -0.70, 0.72), c=0.6, f=(0, -0.7, 0.7), p=(-0.9, 0, 0.1))
FA = N(hip=(0, -0.03, 0.0), lean=(26, 30, 0), sp=(10, 6, 0), ch=(8, 12, 0), nk=(-14, 0, 0), L=('show', (0.330, 0.120, 0.720)), la=(0.105, 0.120, 0.260), lf=(64, 12, 0), lw=1, ra=(0.105, -0.140, 0.200), rf=(30, 8, 0), rw=1, tail=(30, 0), **chain(16, -14, 0.100, -0.05, (0, -0.34, 0.66), 1.25))
FA = aim(FA, 'R', (0, -1, -0.02), c=0.5, f=(0, -1, 0), p=(-0.7, 0, -0.7))
FAf = key(FA, lean=(34, 36, 0), **chain(-46, -78, 0.090, -0.03, (0, -0.32, 0.56), 1.1))
FAf = aim(FAf, 'R', (0, -0.72, -0.70), c=0.5, f=(0, -0.7, -0.7), p=(-0.7, 0.3, -0.6))
mvs('fair', 'ForwardAir_CardWhip', [(0, key(AIR, R=('over', (0.200, 0.0, 0.850), dict(c=0.4)), **cards(0.1, [(-0.17, 0.1, 0.9)] * 6))), (6, FAa, 'out'), (8, key(FAa, hip=(0, 0.024, -0.004))), (10, FA1, 'in'), (11.4, FA, 'lin'), (14, FAf, 'out'), (20, key(FAf, lean=(30, 34, 0), **chain(-60, -100, 0.07, -0.03, (0, -0.30, 0.50), 0.5))), (23, key(FAf, lean=(26, 30, 0), **chain(-60, -100, 0.07, -0.03, (0, -0.30, 0.50), 0.0))), (40, AIR)], air=True)
BAa = N(hip=(0, 0, 0.0), lean=(28, -30, 0), sp=(12, -6, 0), ch=(8, -14, 0), nk=(-10, -10, 0), hd=(0, -34, 0), L=BRIM, R=('cross', (0.060, -0.190, 0.560)), la=(0.080, -0.080, 0.260), lf=(30, 8, 0), lw=1, lk=(0.4, -1, 0.4), ra=(0.080, -0.120, 0.330), rf=(20, 8, 0), rw=1, rk=(0.4, -1, 0.5), tail=(-20, 0))
BA = N(hip=(0, -0.02, 0.04), lean=(56, -20, 0), sp=(-6, -6, 0), ch=(-14, -14, 0), nk=(-14, -20, 0), hd=(-6, -50, 0), L=BRIM, R=('show', (0.330, -0.120, 0.700)), ra=(0.070, 0.430, 0.560), rf=(86, 0, 0), rk=(0.4, -1, -0.3), rw=1, la=(0.090, -0.060, 0.240), lf=(40, 8, 0), lk=(0.4, -1, 0.4), lw=1, tail=(24, 40))
mvs('bair', 'BackAir_ChipKick', [(0, key(AIR, lean=(14, -10, 0))), (5, BAa, 'out'), (6, key(BAa, hip=(0, 0.004, 0))), (8, BA, 'in'), (11, key(BA, lean=(58, -22, 0), ra=(0.070, 0.440, 0.580)), 'out'), (18, key(BA, lean=(48, -14, 0), ra=(0.080, 0.360, 0.480), hd=(-6, -30, 0))), (36, AIR)], air=True)
FLIP = lambda t, **k: key(AIR, turn=(-t, 0, 0), headw=0, hd=(-10, 0, 0), sp=(-8, 0, 0), ch=(-8, 0, 0), L=('show', (0.320, 0.02, 0.720)), R=('show', (0.320, -0.02, 0.720)), tail=(30, 0), **k)
UAk = dict(ra=(0.060, -0.420, 0.560), rf=(-10, 0, 0), rk=(0.3, -0.6, 1), la=(0.090, 0.060, 0.200), lf=(50, 8, 0))
mvs('uair', 'UpAir_RaiseTheStakes', [(0, key(AIR, hip=(0, 0, -0.03), lean=(14, 0, 0), headw=0.5, bigchip=0.1, bigchipat=(0, -0.20, 0.60))), (4, FLIP(20, bigchip=0.45, bigchipat=(0, -0.30, 0.86), bigchiptr=(0, 60, 0), ra=(0.080, 0.120, 0.240), rf=(50, 6, 0)), 'out'), (7.4, FLIP(84, bigchip=0.55, bigchipat=(0, -0.10, 1.18), bigchiptr=(0, 200, 0), **UAk), 'in'), (10, FLIP(140, bigchip=0.5, bigchipat=(0, -0.02, 1.50), bigchiptr=(0, 420, 0), **UAk), 'lin'), (13, FLIP(200, bigchip=0.0, bigchipat=(0, 0.0, 1.70), bigchiptr=(0, 560, 0), ra=(0.080, -0.260, 0.420), rf=(10, 4, 0)), 'lin'), (20, FLIP(300, la=(0.100, -0.06, 0.28), ra=(0.100, -0.10, 0.30)), 'out'), (27, FLIP(360)), (34, key(AIR, turn=(-360, 0, 0), headw=0, hd=(4, 0, 0)))], air=True)
CHU = lambda s, z, t=0: dict(bigchip=s, bigchipat=(0, 0.0, z), bigchiptr=(0, t, 0))
DAa = N(hip=(0, 0.01, 0.06), lean=(8, 14, 0), sp=(10, 0, 0), ch=(8, 0, 0), nk=(6, 0, 0), hd=(26, -6, 0), L=('show', (0.330, 0.02, 0.800)), R=('show', (0.330, -0.06, 0.800)), la=(0.075, 0.020, 0.320), lf=(6, 10, 0), lw=1, lk=(0.6, -1, 0.4), ra=(0.075, -0.040, 0.320), rf=(6, 10, 0), rw=1, rk=(0.6, -1, 0.4), tail=(40, 0))
DA = key(DAa, hip=(0, 0.045, -0.055), lean=(24, 26, 0), sp=(8, 0, 0), ch=(4, 8, 0), nk=(0, 0, 0), hd=(26, -20, 0), hatup=0.045, L=('show', (0.300, 0.04, 0.930), dict(f=(0.5, 0, 0.85))), R=('show', (0.300, -0.02, 0.930), dict(f=(0.5, 0, 0.85))), la=(0.115, 0.075, 0.105), lf=(4, 34, 0), lk=(0.8, -1, 0.2), ra=(0.110, -0.095, 0.105), rf=(4, 12, 0), rk=(0.7, -1, 0.2), tail=(66, 0), tcurl=-10)
mvs('dair', 'DownAir_ChipStomp', [(0, key(AIR, hip=(0, 0, 0.01), **CHU(0.05, 0.16))), (5, key(DAa, **CHU(0.45, 0.22, 120)), 'out'), (11, key(DAa, hip=(0, 0.012, 0.070), **CHU(1.25, 0.20, 360))), (14, key(DA, **CHU(1.35, -0.005, 420)), 'in'), (28, key(DA, **CHU(1.35, -0.005, 640)), 'lin'), (33, key(DA, hip=(0, 0, 0.0), L=OPEN, R=SHOW, **CHU(0.0, -0.05, 720))), (46, FALL)], air=True)
mvs('dairLand', 'DownAir_Land', [(0, key(DA, **CHU(1.35, 0.0))), (1.6, key(SQ, hip=(0, 0.06, -0.120), la=(0.105, 0.05, Z + 0.035), ra=(0.105, -0.06, Z + 0.035), L=SHOW, R=SHOW, **CHU(1.35, 0.012, 40)), 'out'), (9, key(SQ, hip=(0, 0.055, -0.100), la=(0.105, 0.05, Z + 0.035), ra=(0.105, -0.06, Z + 0.035), L=BRIM, R=SHOW, **CHU(1.0, 0.012, 80))), (14, key(N(hip=(0.01, 0.03, -0.080), L=BRIM), **CHU(0, 0.0, 100))), (24, G)])

# =====================================================================================================================
# Grabs and throws: he never touches them
# =====================================================================================================================
SN0, SN1 = [(0.20, -0.32, 0.80), (-0.20, -0.32, 0.80), (0.22, -0.30, 0.34), (-0.22, -0.30, 0.34)], [(0.13, -0.54, 0.66), (-0.13, -0.56, 0.62), (0.12, -0.58, 0.40), (-0.12, -0.54, 0.38)]
STR = [(0, 60, 0), (0, -60, 0), (0, 120, 0), (0, -120, 0)]
GRa = N(hip=(0.02, 0.045, -0.065), lean=(0, 4, -4), ch=(0, -8, 0), hd=(5, 6, 6), R=('cross', (0.050, -0.190, 0.660), dict(c=0.35)), L=HID, **cards(0.5, [(0.05, -0.2, 0.68)] * 4, STR))
GR = N(hip=(0.012, -0.030, -0.070), lean=(10, 32, -3), sp=(4, 6, 0), ch=(2, 12, 0), L=HID, **LUNGE, **cards(1.25, SN1, STR))
GR = aim(GR, 'R', (0.0, -1, 0.05), f=(-0.1, -0.95, 0.3), p=(-0.2, 0.3, 0.93), c=0.2)
OOPS = N(hip=(0.02, 0.04, -0.040), lean=(-3, 14, 5), ch=(-3, 4, 0), hd=(2, 10, 14), L=('deal', (0.280, -0.140, 0.640)), R=('deal', (0.280, -0.150, 0.640)), **cards(0.0, [(0.3, -0.6, 0.2), (-0.3, -0.6, 0.2), (0.3, -0.5, 0.1), (-0.3, -0.5, 0.1)], STR))
mvs('grab', 'Grab_CardSnare', [(0, key(GRa, hip=(0.02, 0.035, -0.055), **cards(0.1, [(0.05, -0.2, 0.66)] * 4, STR))), (3.6, key(GRa, **cards(1.1, SN0, STR)), 'out'), (7, GR, 'in'), (10, key(GR, **cards(1.0, [(0.02, -0.56, 0.60), (-0.02, -0.56, 0.58), (0.02, -0.56, 0.44), (-0.02, -0.56, 0.42)], STR)), 'out'), (16, key(GR, hip=(0.014, -0.012, -0.062), **cards(0.8, [(0.28, -0.62, 0.42), (-0.28, -0.60, 0.40), (0.24, -0.50, 0.22), (-0.24, -0.50, 0.22)], STR))), (23, OOPS), (28, key(OOPS, hd=(2, 4, 14))), (34, G)])
DGa = N(hip=(0, 0.04, -0.110), lean=(26, 6, 0), ch=(4, -8, 0), nk=(-14, 0, 0), hd=(2, 4, 0), L=BRIM, R=('back', (0.230, 0.130, 0.560), dict(c=0.3)), **cards(0.7, [(0.24, -0.12, 0.60), (-0.24, -0.12, 0.60)], [(-90, 20, 0), (-90, -20, 0)]))
DG = key(GR, hip=(0, -0.040, -0.150), lean=(4, 30, 0), la=(0.110, 0.230, Z + 0.03), lf=(26, 30, 0), lt=-26, ra=(0.105, -0.260, Z), L=BRIM, **{**cards(1.4, [(0.14, -0.62, 0.52), (-0.14, -0.62, 0.52)], [(0, 90, 0), (0, -90, 0)]), 'c3': 0.0, 'c4': 0.0})
mvs('dashGrab', 'DashGrab_TwoCards', [(0, key(RUN0, hip=(0, 0.01, -0.10))), (5, DGa, 'out'), (10, DG, 'in'), (13, key(DG, **cards(1.2, [(0.05, -0.62, 0.52), (-0.05, -0.62, 0.52)], [(0, 90, 0), (0, -90, 0)])), 'out'), (20, key(DG, hip=(0, -0.02, -0.130), **cards(0.7, [(0.30, -0.66, 0.40), (-0.30, -0.66, 0.40)], [(0, 90, 40), (0, -90, 40)]))), (30, key(OOPS, hip=(0.02, 0.05, -0.060))), (42, G)])
mvs('pivotGrab', 'PivotGrab_CardRing', [(0, key(G, turn=(0, 160, 0), headw=0, card_r=0, hip=(0, 0.02, -0.050))), (4, key(GRa, turn=(0, 90, 0), headw=0, hd=(4, -30, 0), ring=0.6, rr=0.2, rz=0.15, **cards(0, [(0, 0, 0)] * 4)), 'out'), (9, key(GR, headw=0, hd=(4, -8, 0), **cards(1.25, SN1, STR)), 'in'), (12, key(GR, headw=0, hd=(4, -8, 0), **cards(1.0, [(0.02, -0.56, 0.60), (-0.02, -0.56, 0.58), (0.02, -0.56, 0.44), (-0.02, -0.56, 0.42)], STR)), 'out'), (24, key(OOPS, headw=0)), (38, key(G, headw=0, hd=(4, -10, 4)))])
PM = key(GH, hip=(0.018, -0.012, -0.058), lean=(8, 34, -4), chip=1.0, R=('flick', (0.060, -0.310, 0.720), dict(c=0.05)))
mvs('pummel', 'Pummel_ChipFlick', [(0, GH), (3, key(GH, hip=(0.022, 0.024, -0.050), chip=1, chipt=(0, 0, 90), R=('cross', (0.080, -0.180, 0.700), dict(c=0.75))), 'out'), (5, key(PM, chipt=(0, 0, 200), chipo=(0.10, 0, 0)), 'in'), (7, key(PM, chip=0, chipt=(0, 0, 500), chipo=(0.30, 0, 0)), 'out'), (14, GH)])
H4 = lambda x, y, z, s=1.25, r=0.13, a=0: cards(s, [(r * np.cos(np.radians(a + q)) + x, y + r * 0.6 * np.sin(np.radians(a + q)), z + dz) for q, dz in ((0, 0.10), (180, 0.08), (40, -0.12), (220, -0.14))], [(0, a + 60, 0), (0, a - 60, 0), (0, a + 120, 0), (0, a - 120, 0)])
GU = lambda d: d / 19.0                                              # (game units to metres of him)
BCH = lambda y, s=1.5, t=0, z=0.03: dict(bigchip=s, bigchipat=(0, -GU(y), z), bigchiptr=(0, t, 0))
FTw = N(hip=(0.01, 0.050, -0.090), lean=(-4, -10, 0), ch=(-2, -10, 0), hd=(8, 8, 0), L=OPEN, R=('down', (0.180, -0.250, 0.560), dict(c=0.05)))
KICK = N(hip=(0, -0.03, -0.030), lean=(-22, 24, 0), sp=(4, 0, 0), ch=(6, -10, 0), nk=(8, 0, 0), hd=(8, -14, 0), L=BRIM, R=('show', (0.320, 0.05, 0.700)), ra=(0.060, -0.470, 0.230), rf=(-6, 0, 0), rk=(0.3, -0.8, 0.8), rw=1, la=(0.080, 0.050, Z), lf=(0, 40, 0), tail=(30, 0))
mvs('fthrow', 'ForwardThrow_ChipSlide', [(0, key(GH, **BCH(11, 0.1))), (7, key(FTw, **BCH(11, 1.5, 60), **H4(0, -GU(11), 0.62, 1.0)), 'out'), (11.5, key(FTw, hip=(0.006, 0.060, -0.085), ra=(0.090, 0.140, Z + 0.08), rf=(40, 10, 0), rw=1, L=BRIM, **BCH(11, 1.5, 80), **H4(0, -GU(11), 0.62, 0.0))), (16, key(KICK, **BCH(10.6, 1.5, 100)), 'in'), (20, key(KICK, ra=(0.060, -0.460, 0.290), **BCH(21, 1.5, 300)), 'out'), (22, key(KICK, ra=(0.060, -0.450, 0.290), **BCH(26, 0, 340)), 'lin'), (28, key(KICK, ra=(0.080, -0.300, 0.180), hip=(0.004, -0.01, -0.040))), (46, G)])
ORB = lambda t, **k: key(N(hip=(0.01, 0.02, -0.060), lean=(4, 0, 0), headw=0, hd=(4, 0, 0), turn=(0, t, 0), L=('show', (0.300, 0.02, 0.640))), R=('flick', (0.060, -0.300, 0.720)), **k)
mvs('bthrow', 'BackThrow_CardSpin', [(0, GH), (6, ORB(-30, **H4(0, -0.58, 0.55)), 'out'), (11, ORB(40, **H4(0, -0.40, 0.72, a=90)), 'in'), (16, ORB(180, **H4(0, -0.60, 0.58, a=200)), 'lin'), (21, ORB(290, **H4(0, -0.40, 0.45, a=320)), 'lin'), (25, ORB(385, **H4(0, -0.55, 0.60, a=420)), 'lin'), (28, ORB(540, hip=(0, -0.03, -0.080), lean=(14, 0, 0), **H4(0, -0.66, 0.60, a=520)), 'in'), (33, ORB(556, lean=(12, 0, 0), hip=(0, -0.02, -0.080), **H4(0, -0.9, 0.7, 0.0, a=600)), 'out'), (50, key(G, turn=(0, 540, 0), headw=0, hd=(4, -10, 4)))], settle_feet=False)
SLT = lambda y=0.47, s=0.62, z=0.0, pull=0, tr=(0, 0, 0): dict(slot=s, slotat=(0, -y, z), slottr=tr, pull=pull)
mvs('uthrow', 'UpThrow_Payout', [(0, key(GH, **SLT(s=0.05, tr=(0, 180, 0)))), (8, key(GH, hip=(0.02, 0.03, -0.040), **SLT(tr=(0, 180, 0)), **H4(0, -0.47, 0.86)), 'out'), (13, key(GH, hip=(0.02, 0.0, -0.040), lean=(0, -10, 0), L=('reach', (0.070, -0.260, 0.780)), **SLT(tr=(0, 180, 0)), **H4(0, -0.47, 0.98, 0.0))), (18, key(GH, hip=(0.01, -0.02, -0.100), lean=(16, -20, 0), L=('reach', (0.070, -0.270, 0.560)), **SLT(tr=(0, 180, 0), pull=80), **H4(0, -0.47, 1.0, 0.0)), 'in'), (24, key(GH, hip=(0.02, 0.04, -0.080), lean=(-2, 0, 0), L=('head', (0.070, -0.130, 0.830)), R=('head', (0.080, -0.120, 0.840)), **SLT(s=0.72, tr=(3, 180, 0), pull=0), **H4(0, -0.47, 1, 0.0))), (27.4, N(hip=(0.01, 0.05, -0.030), lean=(-10, 6, 0), hd=(-22, -6, 0), L=('show', (0.330, 0.0, 0.860)), R=('show', (0.330, -0.05, 0.860)), **SLT(s=0.85, tr=(-6, 180, 0))), 'in'), (34, N(hip=(0.012, 0.045, -0.040), lean=(-8, 8, 0), hd=(-20, -6, 0), L=('show', (0.330, 0.0, 0.820)), R=('show', (0.330, -0.05, 0.820)), **SLT(s=0.0, tr=(0, 180, 0)))), (50, G)])
TBL = lambda s, tr=(0, 0, 0), z=0.0: dict(table=s, tableat=(0, -GU(11), z), tabletr=tr)
DUP = N(hip=(0, 0.02, 0.0), lean=(-8, 6, 0), sp=(-4, 0, 0), ch=(-8, 0, 0), hd=(-20, -4, 0), R=('up', (0.110, -0.080, 0.980), dict(c=0.05)), L=('up', (0.120, -0.070, 0.960), dict(c=0.05)))
DSL = N(hip=(0, -0.03, -0.170), lean=(40, 10, 0), sp=(10, 0, 0), ch=(8, 0, 0), nk=(-26, 0, 0), hd=(2, -4, 0), R=('down', (0.110, -0.310, 0.480), dict(c=0.05)), L=('down', (0.110, -0.300, 0.490), dict(c=0.05)), **LUNGE)
mvs('dthrow', 'DownThrow_PokerTable', [(0, key(GH, **TBL(0.05))), (8, key(DUP, **TBL(0.62), **H4(0, -GU(10), 1.05)), 'out'), (14, key(DUP, hip=(0, 0.026, 0.004), **TBL(0.62), **H4(0, -GU(10.4), 1.25))), (19, key(DSL, **TBL(0.62), **H4(0, -GU(11), 0.45)), 'in'), (21, key(DSL, hip=(0, -0.036, -0.190), **TBL(0.62, (0, 0, 24), -0.10), **H4(0, -GU(11), 0.2, 0.0)), 'out'), (25, key(DSL, hip=(0, -0.02, -0.170), **TBL(0.0, (0, 0, 40), -0.2), **H4(0, -GU(11), 0.2, 0.0))), (46, G)])

# =====================================================================================================================
# Get-ups and the ledge
# =====================================================================================================================
mvs('getupAttack', 'GetUpAttack_BackSpin', [(0, UPB), (6, key(UPB, turn=(-90, 0, 60), sp=(20, 0, 0), ch=(14, 0, 0), la=(0.10, -0.12, 0.30), ra=(0.10, -0.14, 0.32)), 'in'), (13, key(UPB, turn=(-90, 0, 240), sp=(16, 0, 0), la=(0.16, -0.08, 0.16), ra=(0.16, -0.10, 0.16), L=('wide', (0.34, -0.10, 0.70)), R=('wide', (0.34, -0.10, 0.70)), fan=1.2), 'lin'), (18, key(UPB, turn=(-90, 0, 360), sp=(20, 0, 0), la=(0.12, -0.12, 0.30), ra=(0.12, -0.14, 0.30)), 'lin'), (25, key(SITUP, turn=(0, 0, 360), headw=0, R=('floor', (0.22, 0.14, 0.09), W)), 'out'), (32, key(SQ, turn=(0, 0, 360), headw=0, hd=(-10, 0, 0))), (42, key(G, turn=(0, 0, 360), headw=0, hd=(-1, -8, 0)))], settle_feet=False)
TS = lambda y, **k: key(PUSH, turn=(0, y, 0), headw=0, lean=(66, 0, 0), hip=(0, 0.06, -0.220), la=(0.12, 0.10, Z + 0.02), lf=(30, 16, 0), lt=-30, ra=(0.12, 0.06, Z + 0.02), rf=(30, 16, 0), rt=-30, L=('floor', (0.16, -0.170, 0.09)), R=('floor', (0.16, -0.170, 0.09)), tail=(-30, -70), tcurl=-14, **k)
mvs('getupAttackDown', 'GetUpAttack_TailCircle', [(0, DNB), (7, key(PUSH, headw=0)), (11, TS(-20)), (14, TS(120), 'in'), (20, TS(330), 'lin'), (25, TS(372), 'out'), (31, key(K, turn=(0, 360, 0), headw=0)), (42, key(G, turn=(0, 360, 0), headw=0, hd=(-1, -8, 0)))])
mvs('getupAttackTrip', 'GetUpAttack_DiceThrow', [(0, UPB), (6, key(TRIP, headw=0, R=('cross', (0.08, -0.17, 0.62), dict(c=0.9)), dice=0.7)), (10, key(TRIP, headw=0, R=('cross', (0.02, -0.18, 0.60), dict(c=0.9)), L=('cross', (0.02, -0.18, 0.62), dict(c=0.9)), dice=0.9, sp=(26, 0, 0))), (13, key(TRIP, headw=0, sp=(4, 0, 0), ch=(-2, 0, 0), R=('show', (0.340, -0.06, 0.560), dict(p=(0, 0, -1))), L=('show', (0.340, 0.0, 0.560), dict(p=(0, 0, -1)))), 'in'), (20, key(TRIP, hip=(0, 0.06, -0.18), lean=(10, 0, 0), sit=0, headw=0.5)), (28, key(K, L=BRIM)), (38, G)])
LAC = dict(L=('up', (0.105, -0.150, 0.905), dict(w=1.0, f=(0, -0.80, 0.55), p=(0, -0.55, -0.80), c=0.3)))
mvs('ledgeAttack', 'LedgeAttack_CardsFirst', [(0, HG), (6, key(HG, **LAC, R=('back', (0.230, 0.100, 0.640), dict(c=0.3)), fan=0.8)), (12, key(PULL, R=('flick', (0.150, -0.280, 0.740)), fan=0), 'in'), (17, key(K, hip=(0, 0.05, -0.200), R=('cross', (0.030, -0.200, 0.480), dict(c=0.3)), card_r=1.2, L=BRIM), 'out'), (20, key(DT, card_r=1.4, hip=(0, 0.02, -0.230), L=BRIM), 'in'), (24, key(DTf, card_r=1.3, hip=(0, 0.02, -0.225), L=BRIM), 'out'), (34, key(K, L=BRIM)), (50, G)], air=True)

# =====================================================================================================================
# Specials
# =====================================================================================================================
EAR_ = N(hip=(0.030, 0.030, -0.050), lean=(-4, 10, -6), hd=(-4, 10, 14), dice=0.9, R=('head', (0.150, -0.110, 0.830), dict(f=(-0.2, -0.3, 0.92), p=(-0.9, 0.1, -0.2), c=0.85)), L=HID)
SHK = lambda q: key(EAR_, R=('head', (0.150 + 0.012 * q, -0.110, 0.830 + 0.014 * q), dict(f=(-0.2 + 0.12 * q, -0.3, 0.92), p=(-0.9, 0.1, -0.2), c=0.85)), dicet=(40 * q, 0, 50 * q))
NSt = N(hip=(0, -0.040, -0.110), lean=(24, 34, 0), sp=(8, 8, 0), ch=(6, 16, 0), nk=(-12, 0, 0), L=('hide', (0.170, 0.140, 0.580)), **LUNGE)
NSt = aim(NSt, 'R', (0.0, -0.94, -0.30), f=(0, -0.95, -0.2), p=(-0.2, 0.2, 0.95), c=0.05)
mvs('nspecial', 'NeutralSpecial_Dice', [(0, key(EAR_, hip=(0.026, 0.028, -0.045), dice=0.2, R=('deal', (0.190, -0.180, 0.640), dict(c=0.8)))), (4, SHK(1), 'out'), (6.5, SHK(-1), 'io'), (9, SHK(1), 'io'), (11.5, SHK(-1), 'io'), (13, SHK(0)), (16, key(EAR_, hip=(0.02, 0.070, -0.070), lean=(-8, -16, -4), ch=(-2, -16, 0), hd=(4, 26, 6), R=('back', (0.210, 0.130, 0.620), dict(c=0.8)))), (20, key(NSt, dice=0.4), 'in'), (22, key(NSt, dice=0, hip=(0, -0.05, -0.118)), 'out'), (31, key(NSt, hip=(0.004, -0.03, -0.096), R=('deal', (0.190, -0.290, 0.560)))), (44, G)])
FNS = N(hip=(0.02, 0.030, -0.050), lean=(0, 14, -5), hd=(8, -4, 8), fan=1.1, fanh=1, L=('up', (0.080, -0.220, 0.690), dict(f=(-0.05, -0.1, 1), p=(0.1, 0.95, 0.1), c=0.3)), R=('deal', (0.140, -0.120, 0.700), dict(c=0.3)))
SSt = N(hip=(0, -0.045, -0.085), lean=(14, 38, -2), sp=(6, 8, 0), ch=(4, 18, 0), fan=1.0, fanh=1, L=('up', (0.200, -0.020, 0.640), dict(f=(0.3, -0.1, 0.95), p=(0.1, 0.95, 0.1), c=0.3)), **LUNGE)
SSt = aim(SSt, 'R', (0.0, -1, 0.03), f=(-0.1, -0.98, 0.1), p=(-0.3, 0.1, 0.95), c=0.10)
mvs('sspecial', 'SideSpecial_DealtCard', [(0, key(FNS, fan=0.2)), (4, FNS, 'out'), (7, key(FNS, R=('cross', (0.030, -0.235, 0.760), dict(c=0.4)), card_r=0.6, hd=(12, 0, 8)), 'io'), (11.5, key(FNS, hip=(0.018, 0.060, -0.060), lean=(-4, -14, -5), ch=(0, -14, 0), R=('cross', (0.010, -0.150, 0.790), dict(c=0.4)), card_r=1.1)), (15, key(SSt, card_r=1.1), 'in'), (16, key(SSt, card_r=0), 'lin'), (24, key(SSt, hip=(0.004, -0.036, -0.078), R=('deal', (0.180, -0.290, 0.690)), fan=0.8)), (30, key(SSt, hip=(0.008, -0.01, -0.066), R=('deal', (0.200, -0.250, 0.650)), fan=0)), (40, G)])
MS = lambda z, s=0.55, p=0, **k: dict(slot=s, slotat=(0, -0.01, z), slottr=(0, 180, 0), pull=p, **k)
UPc = key(SQ, hip=(0, 0.02, -0.100), la=(0.085, 0.04, 0.44), ra=(0.085, -0.05, 0.44), lw=1, rw=1, L=BRIM, R=('down', (0.190, -0.080, 0.380), dict(c=0.7)))
UPg = N(hip=(0, 0, 0.04), lean=(-4, 10, 0), sp=(-6, 0, 0), ch=(-8, 0, 0), nk=(-6, 0, 0), hd=(-22, -4, 0), L=BRIM, R=('up', (0.110, -0.060, 0.990), dict(c=0.9)), la=(0.070, 0.050, 0.110), lf=(66, 6, 0), lw=1, ra=(0.080, -0.090, 0.200), rf=(50, 6, 0), rw=1, tail=(-50, 0), tcurl=-10)
UPs = lambda t: key(UPg, turn=(0, t, 0), headw=0, hd=(-16, 0, 0), R=('show', (0.330, -0.04, 0.820)))
mvs('uspecial', 'UpSpecial_Payout', [(0, key(AIR, hip=(0, 0, 0.02), **MS(-0.10, 0.1))), (3, key(UPc, **MS(0.0, 0.55, 0)), 'out'), (6, key(UPc, hip=(0, 0.02, -0.130), R=('down', (0.170, -0.090, 0.330), dict(c=0.7)), **MS(0.0, 0.55, 75))), (9, key(UPc, hip=(0, 0.01, -0.060), **MS(-0.06, 0.62, 60)), 'in'), (11, key(UPg, **MS(-0.60, 0.5)), 'out'), (13, key(UPg, slot=0, slotat=(0, -0.01, -0.9), slottr=(0, 180, 0))), (25, UPs(360), 'io'), (28, UPs(400), 'out'), (40, key(FALL, turn=(0, 360, 0), headw=0, hd=(12, -4, 0))), (52, key(FALL, turn=(0, 360, 0), headw=0, hd=(12, -4, 0)))], air=True)
# the machine stands where whoever he's facing would be; the chair's under him from the moment he sits down on nothing
SIT = dict(stool=1.0, stoolat=(0, 0.080, 0.0), slot=1.0, slotat=(0.0, -0.50, 0.0))
SITP = N(hip=(0, 0.070, -0.165), lean=(-4, 4, 0), sp=(4, 0, 0), ch=(4, 0, 0), nk=(-2, 0, 0), hd=(4, -2, 0), la=(0.110, -0.230, Z), lf=(0, 14, 0), lk=(0.4, -1, 0.5), ra=(0.100, -0.200, Z), rf=(0, 8, 0), rk=(0.3, -1, 0.5), L=('floor', (0.150, -0.060, 0.330), w(f=(-0.1, -0.9, -0.3), p=(0, 0.2, -1))), R=('reach', (0.160, -0.290, 0.640), dict(c=0.9, f=(0, -0.8, 0.55), p=(-0.3, -0.5, -0.8))), tail=(-30, 40), tcurl=20, **SIT)
LEV = key(SITP, hip=(0, 0.050, -0.165), lean=(16, 8, 0), pull=85, R=('reach', (0.170, -0.300, 0.440), dict(c=0.9, f=(0, -0.95, 0.1), p=(-0.3, -0.1, -0.95))))
HOPE = key(SITP, hip=(0, 0.040, -0.160), lean=(14, 0, 0), hd=(0, 0, 0), L=('coat', (0.090, -0.160, 0.560), dict(c=0.9)), R=('coat', (0.090, -0.170, 0.590), dict(c=0.9)))
mvs('dspecial', 'DownSpecial_SlotMachine', [(0, N(hip=(0.01, 0.03, -0.060), stool=0.1, stoolat=(0, 0.08, 0), slot=0.1, slotat=(0, -0.5, 0))), (5, key(SITP, hip=(0, 0.06, -0.080), L=('show', (0.300, 0.03, 0.560)), R=('show', (0.300, 0, 0.560)), stool=1.05, slot=1.05), 'out'), (9, SITP, 'in'), (13, key(SITP, hip=(0, 0.068, -0.160))), (17, LEV, 'in'), (22, key(LEV, hip=(0, 0.052, -0.162)), 'out'), (29, HOPE, 'io'), (40, key(HOPE, hip=(0, 0.036, -0.164), hd=(2, 6, 4))), (50, key(HOPE, hip=(0, 0.03, -0.160), hd=(2, -6, -4))), (62, key(HOPE, hip=(0, 0.022, -0.158), lean=(20, 0, 0))), (84, key(HOPE, hip=(0, 0.022, -0.158), lean=(20, 0, 0)))], live=shiver(44, 62, 0.8))
WHOOP = N(hip=(0, 0.02, 0.075), lean=(-6, 0, 0), sp=(-6, 0, 0), ch=(-10, 0, 0), nk=(-6, 0, 0), hd=(-18, 0, 0), R=('up', (0.150, -0.080, 0.985), dict(c=0.9)), L=('up', (0.200, -0.050, 0.960), dict(c=0.05)), la=(0.110, 0.08, 0.200), lf=(50, 12, 0), lw=1, lk=(0.6, -1, 0.2), ra=(0.110, -0.08, 0.260), rf=(30, 8, 0), rw=1, rk=(0.6, -1, 0.3), tail=(50, 0))
mvs('slotWin', 'DownSpecial_Jackpot', [(0, key(HOPE, hip=(0, 0.022, -0.158), lean=(20, 0, 0))), (3, key(SQ, L=('paw', (0.150, -0.10, 0.500)), R=('paw', (0.150, -0.10, 0.500)), stool=0.6, stoolat=(0, 0.12, 0), slot=1.05, slotat=(0, -0.5, 0)), 'out'), (9, key(WHOOP, stool=0, stoolat=(0, 0.2, 0), slot=1.0, slotat=(0, -0.5, 0)), 'out'), (13, key(WHOOP, hip=(0, 0.02, 0.080), slot=0.7, slotat=(0, -0.5, 0))), (17, key(WHOOP, hip=(0, 0.02, 0.050), slot=0.0, slotat=(0, -0.5, 0))), (22, key(SQ, hip=(0.01, 0.05, -0.120), R=('up', (0.170, -0.120, 0.900), dict(c=0.9)), L=OPEN), 'in'), (34, G)])
mvs('slotLose', 'DownSpecial_NoLuck', [(0, key(HOPE, hip=(0, 0.022, -0.158), lean=(20, 0, 0))), (5, key(SITP, lean=(-10, 0, 8), hd=(-6, 0, 14), L=('deal', (0.280, -0.120, 0.560)), R=('deal', (0.280, -0.130, 0.560))), 'out'), (13, key(SITP, lean=(-6, 0, 8), hd=(4, 0, 14), L=('deal', (0.270, -0.130, 0.540)), R=('deal', (0.270, -0.140, 0.540)), slot=0.9)), (19, N(hip=(0.01, 0.04, -0.100), lean=(10, 0, 0), stool=0, stoolat=(0, 0.1, 0), slot=0, slotat=(0, -0.5, 0), L=('hang', (0.21, -0.02, 0.44)), R=('hang', (0.21, -0.02, 0.44)))), (30, G)])

# =====================================================================================================================
# Powers and the ultimate
# =====================================================================================================================
CAST = N(hip=(0, 0.02, 0.015), lean=(-6, 0, 0), sp=(-4, 0, 0), ch=(-10, 0, 0), nk=(-4, 0, 0), hd=(-8, 0, 0), L=('show', (0.330, -0.05, 0.860), dict(f=(0.6, -0.2, 0.75), p=(0, -0.8, 0.5))), R=('show', (0.330, -0.05, 0.860), dict(f=(0.6, -0.2, 0.75), p=(0, -0.8, 0.5))), la=(0.090, 0.05, Z + 0.060), lf=(44, 12, 0), lw=1, ra=(0.090, -0.03, Z + 0.075), rf=(48, 8, 0), rw=1, tail=(30, 0))
RIN = lambda f, s=1.2, rr=0.5: dict(ring=s, rr=rr, rturn=9.0 * f, rz=0.18, rtilt=(10 * np.sin(f / 9), 10 * np.cos(f / 9)))
FIRE = N(hip=(0, -0.05, -0.02), lean=(16, 20, 0), sp=(4, 4, 0), ch=(4, 10, 0), nk=(-8, 0, 0), L=('show', (0.330, 0.08, 0.760)), la=(0.095, 0.16, Z + 0.08), lf=(56, 14, 0), lw=1, ra=(0.095, -0.16, Z + 0.09), rf=(20, 6, 0), rw=1, tail=(24, 0))
FIRE = aim(FIRE, 'R', (0.0, -1, 0.1), f=(-0.05, -0.8, 0.6), p=(0, -0.6, -0.8), c=0.02)
mvs('super1', 'Super1_FiftyTwo', [(0, N(hip=(0.02, 0.03, -0.060), deck=0.4, R=('deal', (0.180, -0.180, 0.640), dict(c=0.5)))), (6, N(hip=(0.01, 0.050, -0.150), lean=(20, 0, 0), deck=1.1, hd=(2, 0, 0), R=('deal', (0.120, -0.210, 0.480), dict(c=0.5))), 'out'), (12, key(CAST, deck=0.2, **RIN(0, 0.2, 0.1)), 'in'), (18, key(CAST, **RIN(6)), 'out'), (27, key(CAST, hip=(0, 0.045, 0.02), **RIN(15)), 'lin'), (30, key(FIRE, **RIN(18, 1.2, 0.55)), 'in'), (56, key(FIRE, hip=(0, -0.056, -0.012), **RIN(44, 1.1, 0.55)), 'lin'), (80, key(FIRE, hip=(0, -0.06, -0.02), **RIN(68, 0.9, 0.6)), 'lin'), (83, key(FIRE, hip=(0, -0.10, -0.03), lean=(24, 26, 0), **RIN(71, 0.0, 0.7)), 'in'), (92, key(FIRE, hip=(0, -0.05, -0.03))), (112, key(G, card_r=0.6))], settle_feet=False)
W2 = lambda a, s, **k: dict(wheel=s, wheelat=(0, 0.0, 0.006), wheeltr=(0, a, 0), **k)
CON = lambda q, a, **k: key(CAST, hip=(0, 0.01, 0.045 + 0.02 * q), L=('show', (0.330, -0.02 - 0.12 * q, 0.660 + 0.10 * q), dict(p=(0, -0.3, -0.9))), R=('show', (0.330, -0.02 + 0.12 * q, 0.660 - 0.10 * q), dict(p=(0, -0.3, -0.9))), hd=(2, 0, 6 * q), lean=(0, 14 * q, 0), **W2(a, 2.5), **k)
mvs('super2', 'Super2_HighRoller', [(0, N(hip=(0.01, 0.04, -0.110), lean=(16, 0, 0), R=('down', (0.150, -0.200, 0.360), dict(c=0.05)), L=('down', (0.150, -0.190, 0.360), dict(c=0.05)))), (8, N(hip=(0.01, 0.05, -0.170), lean=(28, 0, 0), nk=(-14, 0, 0), R=('down', (0.180, -0.240, 0.300), dict(c=0.05)), L=('down', (0.180, -0.230, 0.300), dict(c=0.05)), **W2(0, 0.4)), 'out'), (16, CON(0, 200), 'out'), *[(16 + 10 * i, CON((-1) ** i, 200 + 260 * i), 'io') for i in range(1, 7)], (80, key(CON(0, 1900), hip=(0, 0.02, 0.10), sp=(16, 0, 0), ch=(12, 0, 0), L=('cross', (0.060, -0.180, 0.680)), R=('cross', (0.060, -0.190, 0.650))), 'out'), (84, key(CON(0, 2000), wheel=2.9, hip=(0, 0, 0.09), sp=(-10, 0, 0), ch=(-16, 0, 0), hd=(-14, 0, 0), L=('show', (0.340, 0.02, 0.860)), R=('show', (0.340, 0.0, 0.860))), 'in'), (92, key(CON(0, 2120), wheel=2.2, hip=(0, 0, 0.07), L=('show', (0.340, 0.02, 0.820)), R=('show', (0.340, 0.0, 0.820)))), (98, key(CON(0, 2180), wheel=0.0, hip=(0, 0, 0.02), la=STAND['la'], ra=STAND['ra'])), (116, G)], settle_feet=False)
mvs('breaker', 'Ultimate_GoldenCard', [(0, key(EAR_, dice=0, card_r=0.5, R=('head', (0.120, -0.170, 0.780), dict(c=0.2)))), (5, key(EAR_, dice=0, card_r=1.5, card_rt=(0, 0, 0), hd=(2, 0, 10), R=('up', (0.080, -0.230, 0.840), dict(f=(-0.1, -0.1, 1), p=(0.1, 0.95, 0.1), c=0.2))), 'out'), (11, key(FNS, fan=0, hip=(0.014, 0.075, -0.075), lean=(-8, -24, -5), ch=(0, -20, 0), L=OPEN, R=('cross', (0.000, -0.130, 0.800), dict(c=0.3)), card_r=1.5)), (15, key(SSt, fan=0, hip=(0, -0.070, -0.110), lean=(20, 42, 0), card_r=1.5), 'in'), (16, key(SSt, fan=0, hip=(0, -0.076, -0.116), lean=(21, 43, 0), card_r=0), 'lin'), (30, key(SSt, fan=0, hip=(0, -0.066, -0.104), R=('deal', (0.170, -0.300, 0.720)))), (46, key(SSt, fan=0, hip=(0.004, -0.03, -0.080), R=('deal', (0.190, -0.260, 0.680)))), (66, G)])
BOWS = N(hip=(0.02, 0.04, -0.040), lean=(-8, 12, -5), ch=(-6, 0, 0), hd=(-12, -10, 8), hat=(0, 0, 0), L=('show', (0.330, -0.03, 0.900)), R=('show', (0.330, -0.06, 0.900)))
mvs('breakerThrow', 'Ultimate_TakeABow', [(0, key(SSt, fan=0, hip=(0, -0.06, -0.10))), (12, key(GH, **H4(0, -GU(14), 0.62))), (22, key(GH, hip=(0.02, 0.03, -0.040), hd=(4, -14, 10), R=('up', (0.110, -0.220, 0.840), dict(f=(-0.3, -0.2, 0.9), p=(-0.6, -0.4, 0.1), c=0.5)), **H4(0, -GU(14), 0.62))), (26, key(GH, hip=(0.02, 0.03, -0.045), R=('up', (0.110, -0.220, 0.830), dict(f=(-0.3, -0.5, 0.75), p=(-0.6, -0.4, -0.2), c=0.8)), **H4(0, -GU(14), 0.62)), 'in'), (31, key(BOWS, hip=(0.01, 0.06, -0.070)), 'in'), (44, BOWS, 'out'), (66, key(BOWS, hip=(0.024, 0.04, -0.044), hd=(-14, 2, 10))), (96, G)], at=31)

# =====================================================================================================================
# With the umbrella (J1): side on, the point always in front of him, his other hand behind his back
# =====================================================================================================================
UM = lambda **k: dict(brolly=1.0, **k)
OPN = lambda **k: dict(canopy=1.0, brolly=0.0, **k)
G1 = N(L=HID, R=st((0.215, -0.170, 0.500), (0.10, -0.40, -0.92), (-0.1, -0.9, 0.38)), **UM())                                      # leaning on it like a cane
EG = N(hip=(0.010, 0.040, -0.085), lean=(4, 34, -3), ch=(2, 14, 0), hd=(5, -20, 5), L=HID, R=st((0.190, -0.170, 0.640), (0, -1, 0.10), (0.3, 0.1, 0.95)), **UM())
FFW = dict(fingers=(0.25, 0.10, 0.95))


def thrust(way, stick, **k):
    q = N(**{**dict(hip=(0.004, -0.055, -0.095), lean=(12, 44, -2), sp=(5, 8, 0), ch=(4, 20, 0), L=('hide', (0.170, 0.150, 0.600)), **LUNGE), **UM(), **k})
    return aim(q, 'R', way, stick=stick, **FFW)


T1, T2 = thrust(FF, (0, -1, 0.02)), thrust((0, -0.93, 0.34), (0, -0.90, 0.42), hip=(0.004, -0.050, -0.075))
EGb = key(EG, hip=(0.010, 0.065, -0.080), lean=(0, 20, -3), R=st((0.210, 0.030, 0.640), (0, -1, 0.06), (0.3, 0.1, 0.95)))
mvs('jab1J1', 'Umbrella_Jab1', [(0, EG), (3, EGb, 'out'), (5, T1, 'in'), (7, key(T1, hip=(0.004, -0.062, -0.100)), 'out'), (11, key(T1, hip=(0.006, -0.030, -0.085), R=EG and st((0.200, -0.220, 0.640), (0, -1, 0.08), (0.3, 0.1, 0.95)))), (19, G1)])
mvs('jab2J1', 'Umbrella_Jab2', [(0, key(EG, hip=(0.006, -0.01, -0.080))), (3, key(EGb, R=st((0.210, 0.030, 0.570), (0, -0.92, 0.38), (0.3, 0.3, 0.9))), 'out'), (5, T2, 'in'), (7, key(T2, hip=(0.004, -0.058, -0.080)), 'out'), (12, key(EG, hip=(0.006, -0.02, -0.080))), (20, G1)])
OP = aim(N(hip=(0.004, -0.050, -0.095), lean=(12, 34, 0), sp=(4, 6, 0), ch=(4, 16, 0), L=('hide', (0.180, 0.150, 0.600)), **LUNGE, **OPN()), 'R', FF, stick=(0, -1, 0.02), **FFW)
OPC = lambda k: key(k, canopy=0.0, brolly=1.0)
mvs('jab3J1', 'Umbrella_Jab3Open', [(0, key(EG, hip=(0.006, -0.01, -0.080))), (5, key(EGb, hip=(0.010, 0.075, -0.095)), 'out'), (8, OPC(aim(OP, 'R', FF, 0.20, stick=(0, -1, 0.02), **FFW)), 'in'), (9, OP, 'out'), (13, key(OP, hip=(0.004, -0.060, -0.104), canopy=1.08), 'out'), (20, key(OP, hip=(0.006, -0.040, -0.090))), (22, OPC(key(OP, hip=(0.006, -0.036, -0.088)))), (36, G1)])
LAN = thrust(FF, (0, -1, 0.0), hip=(0, -0.07, -0.130), lean=(34, 30, 0), nk=(-16, 0, 0), la=(0.100, 0.260, Z + 0.09), lf=(56, 14, 0), lt=-30, lw=1, L=('hang', (0.250, 0.180, 0.540)))
mvs('dashAttackJ1', 'Umbrella_DashLance', [(0, key(RUN0, R=st((0.210, -0.02, 0.600), (0, -1, 0.05), (0.3, 0.1, 0.95)), **UM())), (5, key(LAN, hip=(0, 0.02, -0.120), R=st((0.200, -0.03, 0.600), (0, -1, 0.05), (0.3, 0.1, 0.95))), 'out'), (8, LAN, 'in'), (18, key(LAN, hip=(0, -0.076, -0.138), la=(0.105, 0.230, Z + 0.03), lw=0)), (27, key(BRAKE, L=BRIM, R=st((0.240, -0.180, 0.560), (0, -0.9, -0.3), (0.3, 0.1, 0.95)), **UM())), (42, G1)])
FJ = thrust(FF, (0, -1, 0.0), hip=(0, -0.105, -0.135), lean=(20, 48, 0), la=(0.115, 0.250, Z + 0.035), lf=(30, 36, 0), lt=-30, ra=(0.105, -0.270, Z))
mvs('ftiltJ1', 'Umbrella_LongPoke', [(0, EG), (5, key(EGb, hip=(0.006, 0.095, -0.100), lean=(-6, 10, -3)), 'out'), (6.4, key(EGb, hip=(0.006, 0.10, -0.106), lean=(-7, 8, -3))), (9, FJ, 'in'), (12, key(FJ, hip=(0, -0.114, -0.142)), 'out'), (19, key(FJ, hip=(0, -0.09, -0.125))), (30, G1)])
swg = lambda k, at, stick, fing=(0.6, -0.5, 0.6), **o: key(k, R=st(at, stick, fing), **o)
UJa = N(hip=(0.01, 0.04, -0.130), lean=(14, 30, 0), ch=(4, 14, 0), nk=(-8, 0, 0), hd=(-4, -14, 0), L=HID, R=st((0.250, -0.080, 0.460), (0.1, -0.7, -0.7), (0.3, -0.7, 0.7)), **UM())
UJ1 = N(hip=(0, -0.02, -0.050), lean=(2, 16, 0), ch=(-4, 6, 0), hd=(-14, -8, 0), L=HID, R=st((0.150, -0.270, 0.830), (0, -0.7, 0.7), (0.3, 0.7, 0.7)), **UM())
UJ2 = N(hip=(0, 0.0, 0.005), lean=(-6, 6, 0), sp=(-4, 0, 0), ch=(-10, 0, 0), hd=(-30, -4, 0), L=HID, R=st((0.120, -0.070, 0.980), (0, 0.1, 1), (0.2, 1, 0)), lf=(20, 38, 0), lt=-20, rf=(20, 10, 0), rt=-20, **UM())
UJ3 = key(UJ2, hip=(0, 0.03, -0.060), lean=(-8, 0, 0), hd=(-10, 0, 0), R=st((0.190, 0.140, 0.880), (0.1, 0.9, 0.35), (0.2, 0.3, -0.9)), lf=STAND['lf'], lt=0, rf=STAND['rf'], rt=0)
mvs('utiltJ1', 'Umbrella_OverheadSwing', [(0, key(UJa, hip=(0.01, 0.03, -0.100))), (4, UJa, 'out'), (7, UJ1, 'in'), (9, UJ2, 'lin'), (11, UJ3, 'out'), (18, key(UJ3, hip=(0, 0.026, -0.066))), (31, G1)])
KL = lambda **k: key(K, **{**dict(L=FL(0.140, -0.100)), **k})
# he turns it round and hooks them with the crook
mvs('dtiltJ1', 'Umbrella_AnkleHook', [(0, KL(R=st((0.230, -0.10, 0.300), (0.2, 0.9, 0.2), (0.4, 0.2, -0.9)), **UM())), (4.4, KL(hip=(0, 0.115, -0.258), lean=(52, 20, 0), R=st((0.180, -0.180, 0.200), (0.1, 0.9, 0.25), (0.6, 0, -0.8)), **UM()), 'out'), (7, KL(hip=(0, 0.06, -0.262), lean=(62, 34, 0), ch=(4, 20, 0), hd=(4, -36, 0), R=st((0.110, -0.420, 0.110), (0, 0.97, 0.22), (0.8, 0, -0.5), w=1), **UM()), 'in'), (11, KL(hip=(0, 0.12, -0.25), lean=(50, 10, 0), R=st((0.160, -0.210, 0.150), (0, 0.97, 0.22), (0.8, 0, -0.5), w=1), **UM()), 'out'), (17, KL(R=st((0.190, -0.170, 0.200), (0.1, 0.9, 0.3), (0.6, 0, -0.8)), **UM())), (26, KL(R=st((0.210, -0.170, 0.300), (0.1, -0.7, -0.6), (0.3, -0.7, 0.6)), **UM()))])
FJa = key(EGb, hip=(0.004, 0.120, -0.130), lean=(-6, -10, -3), ch=(0, -10, 0), hd=(6, 16, 4), la=(0.115, 0.170, Z), ra=(0.115, -0.120, Z), R=st((0.220, 0.120, 0.620), (0, -1, 0.10), (0.3, 0.1, 0.95)), L=('reach', (0.090, -0.250, 0.680)))
FJo = aim(N(hip=(0, -0.120, -0.135), lean=(22, 38, 0), sp=(8, 8, 0), ch=(6, 20, 0), L=('hide', (0.190, 0.190, 0.620)), la=FS['la'], lf=FS['lf'], lt=-30, ra=FS['ra'], rf=(0, 4, 0), **OPN()), 'R', FF, stick=(0, -1, 0.02), **FFW)
mvs('fsmashJ1', 'Umbrella_GustForward', [(0, EG), (6, FJa, 'out'), (9, key(FJa, hip=(0.004, 0.126, -0.138))), (12.5, key(FJa, hip=(0.004, 0.136, -0.146))), (15, OPC(aim(FJo, 'R', FF, 0.22, stick=(0, -1, 0.02), **FFW)), 'in'), (16, FJo, 'out'), (20, key(FJo, hip=(0, -0.105, -0.130), lean=(16, 34, 0), canopy=1.18), 'out'), (30, key(FJo, hip=(0, -0.100, -0.125))), (32, OPC(key(FJo, hip=(0, -0.09, -0.12)))), (52, G1)], live=shiver(6, 10, 0.8))
UOa = N(hip=(0.01, 0.045, -0.190), lean=(22, 6, 0), sp=(8, 0, 0), ch=(4, 0, 0), nk=(-14, 0, 0), hd=(-4, -4, 0), L=st((0.060, -0.190, 0.560), (0, -0.2, 1), (0.2, -0.9, -0.1)), R=st((0.080, -0.190, 0.500), (0, -0.2, 1), (0.2, -0.9, -0.1)), **UM())
UO = N(hip=(0, 0, 0.005), lean=(-4, 0, 0), sp=(-4, 0, 0), ch=(-10, 0, 0), nk=(-6, 0, 0), hd=(-28, -4, 0), L=OPEN, R=st((0.080, -0.070, 0.975), (0, 0, 1), (0.2, -1, 0)), la=(0.110, 0.05, Z + 0.03), lf=(34, 20, 0), lt=-30, ra=(0.110, -0.06, Z + 0.03), rf=(34, 8, 0), rt=-30, **OPN())
mvs('usmashJ1', 'Umbrella_GustUp', [(0, key(UOa, hip=(0.01, 0.04, -0.130))), (6, UOa, 'out'), (8, key(UOa, hip=(0.01, 0.048, -0.200))), (12, OPC(key(UO, hip=(0, 0, -0.02))), 'in'), (13, UO, 'out'), (18, key(UO, hip=(0, 0.02, -0.060), canopy=1.15, la=STAND['la'], lf=STAND['lf'], lt=0, ra=STAND['ra'], rf=STAND['rf'], rt=0), 'out'), (28, key(UO, hip=(0, 0.02, -0.070), la=STAND['la'], lf=STAND['lf'], lt=0, ra=STAND['ra'], rf=STAND['rf'], rt=0)), (30, OPC(key(UO, hip=(0, 0.02, -0.070), la=STAND['la'], lf=STAND['lf'], lt=0, ra=STAND['ra'], rf=STAND['rf'], rt=0))), (48, G1)], live=shiver(6, 9, 0.8))
DO = lambda t, **k: key(KL(hip=(0, 0.05, -0.235), lean=(24, 0, 0), sp=(8, 0, 0), nk=(-12, 0, 0), headw=0, hd=(-8, 0, 0), L=('cross', (0.080, -0.170, 0.560)), R=st((0.090, -0.240, 0.440), (0, -0.98, -0.2), (0.6, 0.1, 0.8)), **OPN()), turn=(0, t, 0), **k)
mvs('dsmashJ1', 'Umbrella_FloorSpin', [(0, KL(R=st((0.200, -0.17, 0.420), (0, -0.9, 0.2), (0.3, 0.1, 0.95)), **UM())), (5, OPC(DO(-40)), 'out'), (6, OPC(DO(-44))), (9, DO(30), 'in'), (22, DO(720, hip=(0, 0.03, -0.220)), 'lin'), (28, DO(800, canopy=1.1), 'out'), (34, OPC(DO(760))), (50, key(G1, turn=(0, 720, 0), headw=0, hd=(4, -10, 4)))], live=shiver(5, 7, 0.7))
NO = lambda t, **k: key(NAp, turn=(0, t, 0), L=('show', (0.290, 0.04, 0.640)), R=st((0.120, -0.280, 0.640), (0.2, -0.95, 0.15), (0.6, 0.2, 0.75)), **{**OPN(), **k})
mvs('nairJ1', 'Umbrella_AirSpin', [(0, key(AIR, R=st((0.250, -0.15, 0.620), (0, -0.9, 0.4), (0.3, 0.1, 0.95)), **UM())), (4.5, OPC(NO(-30)), 'out'), (6, NO(40), 'in'), (21, NO(720), 'lin'), (24, NO(800, canopy=1.15), 'out'), (30, OPC(NO(760))), (42, key(AIR, turn=(0, 720, 0), headw=0, hd=(4, -8, 0), R=st((0.250, -0.15, 0.620), (0, -0.9, 0.4), (0.3, 0.1, 0.95)), **UM()))], air=True)
AIRU = key(AIR, R=st((0.250, -0.15, 0.620), (0, -0.9, 0.4), (0.3, 0.1, 0.95)), **UM())
FAJ = thrust(FF, (0, -1, 0.0), hip=(0, -0.03, 0.02), lean=(44, 34, 0), nk=(-24, 0, 0), la=(0.095, 0.250, 0.300), lf=(74, 10, 0), lw=1, ra=(0.095, -0.080, 0.300), rf=(40, 6, 0), rw=1, lt=0, tail=(4, 0))
mvs('fairJ1', 'Umbrella_AirLunge', [(0, AIRU), (6, key(AIRU, hip=(0, 0.05, 0), lean=(-4, -4, 0), R=st((0.210, 0.090, 0.660), (0, -1, 0.06), (0.3, 0.1, 0.95)), L=('reach', (0.110, -0.240, 0.680))), 'out'), (9, FAJ, 'in'), (14, key(FAJ, lean=(48, 36, 0)), 'out'), (21, key(FAJ, lean=(36, 28, 0))), (38, AIRU)], air=True)
BAO = N(hip=(0, 0, 0.01), lean=(16, -42, 0), sp=(0, -12, 0), ch=(-4, -30, 0), nk=(0, 0, 0), hd=(0, -54, 0), L=('reach', (0.130, -0.230, 0.640)), la=(0.095, -0.05, 0.260), lf=(34, 8, 0), lw=1, ra=(0.095, 0.10, 0.200), rf=(56, 8, 0), rw=1, **OPN())
BAO = aim(BAO, 'R', (0.12, 1, 0.02), stick=(0.0, 1, 0.02), fingers=(0.25, -0.1, 0.95))
mvs('bairJ1', 'Umbrella_GustBack', [(0, AIRU), (7, key(AIRU, lean=(14, 28, 0), ch=(4, 18, 0), hd=(0, -20, 0), R=st((0.050, -0.190, 0.600), (0.3, 0.9, 0.1), (0.3, -0.1, 0.95))), 'out'), (9.2, OPC(aim(BAO, 'R', (0.12, 1, 0.02), 0.20, stick=(0, 1, 0.02), fingers=(0.25, -0.1, 0.95))), 'in'), (10, BAO, 'out'), (14, key(BAO, canopy=1.12), 'out'), (22, BAO), (24, OPC(BAO)), (40, AIRU)], air=True)
UAJ = key(UPg, R=st((0.090, -0.060, 0.985), (0, -0.04, 1), (0.2, -1, 0)), L=('hide', (0.170, 0.10, 0.520)), **UM())
mvs('uairJ1', 'Umbrella_AirThrustUp', [(0, AIRU), (4.4, key(AIRU, hip=(0, 0.01, -0.04), lean=(14, 0, 0), sp=(8, 0, 0), hd=(-8, 0, 0), R=st((0.160, -0.170, 0.560), (0, -0.15, 1), (0.2, -0.9, -0.1))), 'out'), (7, UAJ, 'in'), (11, key(UAJ, hip=(0, 0, 0.045)), 'out'), (18, key(UAJ, hip=(0, 0, 0.02), R=st((0.140, -0.120, 0.900), (0, -0.3, 0.95), (0.2, -0.9, -0.3)))), (32, AIRU)], air=True)
SPR = N(hip=(0, 0.0, 0.05), lean=(6, 0, 0), sp=(10, 0, 0), ch=(8, 0, 0), nk=(10, 0, 0), hd=(24, 0, 0), R=st((0.050, -0.110, 0.440), (0, -0.05, -1), (0.4, -0.9, 0)), L=st((0.050, -0.110, 0.510), (0, -0.05, -1), (0.4, -0.9, 0)), la=(0.085, 0.130, 0.330), lf=(66, 10, 0), lw=1, lk=(0.6, -1, 0.1), ra=(0.085, 0.100, 0.300), rf=(66, 10, 0), rw=1, rk=(0.6, -1, 0.1), tail=(70, 0), tcurl=-20, **UM())
mvs('dairJ1', 'Umbrella_SpearDive', [(0, AIRU), (6, key(AIRU, hip=(0, 0, 0.05), sp=(-4, 0, 0), hd=(14, 0, 0), R=st((0.080, -0.120, 0.900), (0, -0.2, -1), (0.4, -0.9, 0.2)), L=st((0.060, -0.120, 0.960), (0, -0.2, -1), (0.4, -0.9, 0.2))), 'out'), (10, key(AIRU, hip=(0, 0, 0.055), sp=(-6, 0, 0), hd=(16, 0, 0), R=st((0.080, -0.110, 0.910), (0, -0.2, -1), (0.4, -0.9, 0.2)), L=st((0.060, -0.110, 0.970), (0, -0.2, -1), (0.4, -0.9, 0.2)))), (13, SPR, 'in'), (60, key(SPR, hip=(0, 0, 0.046)))], air=True)
mvs('spearLand', 'Umbrella_SpearLand', [(0, SPR), (2, key(SQ, L=st((0.050, -0.200, 0.440), (0, -0.05, -1), (0.4, -0.9, 0)), R=st((0.050, -0.200, 0.370), (0, -0.05, -1), (0.4, -0.9, 0)), hip=(0, 0.06, -0.190), **UM()), 'out'), (10, key(SQ, hip=(0, 0.07, -0.180), lean=(20, 0, 0), L=st((0.050, -0.190, 0.460), (0, -0.05, -1), (0.4, -0.9, 0)), R=st((0.050, -0.190, 0.390), (0, -0.05, -1), (0.4, -0.9, 0)), **UM())), (15, key(SQ, hip=(0, 0.10, -0.150), lean=(6, 0, 0), L=st((0.050, -0.190, 0.590), (0, -0.05, -1), (0.4, -0.9, 0)), R=st((0.050, -0.190, 0.520), (0, -0.05, -1), (0.4, -0.9, 0)), **UM()), 'in'), (28, G1)])

# =====================================================================================================================
# With the bin lid (J2): behind it, or without it for as long as it takes to come back
# =====================================================================================================================
LD = lambda **k: dict(lid=1.0, **k)
lh = lambda at, face, f=(0, 0.2, 1), e=(0.9, 0.3, -0.3), w=0.0: ('guard', at, dict(f=f, p=tuple(-np.asarray(face, float)), e=e, c=0.9, w=w))      # its outside looks along `face`
G2 = N(L=('loose', (0.200, 0.040, 0.500)), R=lh((0.170, -0.200, 0.590), (0.35, -0.93, 0.0), f=(-0.2, -0.1, 0.97)), **LD())
B0 = N(hip=(0.010, 0.055, -0.085), lean=(6, 10, 0), ch=(4, -10, 0), hd=(5, 10, 4), L=OPEN, R=lh((0.120, -0.150, 0.650), (0.1, -1, 0)), **LD())


def bash(way, face, **k):
    q = N(**{**dict(hip=(0.004, -0.045, -0.090), lean=(12, 34, 0), sp=(5, 8, 0), ch=(4, 18, 0), L=('hide', (0.180, 0.150, 0.580)), **LUNGE), **LD(), **k})
    return aim(q, 'R', way, 0.9 * REACH, f=(0, 0.1, 1), p=tuple(-np.asarray(face, float)), c=0.9)


mvs('jab1J2', 'Lid_Jab1Bash', [(0, key(B0, hip=(0.01, 0.04, -0.075))), (2.4, B0, 'out'), (4, bash(FF, (0, -1, 0)), 'in'), (6.5, bash(FF, (0, -1, 0), hip=(0.004, -0.055, -0.096)), 'out'), (10, bash((0.2, -1, 0), (0.2, -1, 0), hip=(0.006, -0.03, -0.080))), (18, G2)])
mvs('jab2J2', 'Lid_Jab2Reverse', [(0, key(B0, hip=(0.006, -0.01, -0.080))), (3, key(B0, hip=(0.01, 0.03, -0.085), lean=(6, 44, 0), ch=(2, 24, 0), hd=(5, -30, 0), R=lh((0.330, -0.02, 0.660), (0.8, 0.3, 0), f=(0.3, -0.3, 0.9))), 'out'), (5, bash((-0.05, -1, 0.02), (-0.5, -0.86, 0), lean=(12, 4, 0), ch=(4, -4, 0)), 'in'), (7, bash((-0.35, -0.93, 0.02), (-0.8, -0.55, 0), lean=(12, -12, 0), ch=(4, -14, 0)), 'out'), (12, key(B0, hip=(0.006, -0.02, -0.080))), (19, G2)])
SPB = lambda t, q=1.0, **k: key(bash(FF, (0, -1, 0)), turn=(0, t, 0), headw=0, hd=(6, -10, 0), **k)
mvs('jab3J2', 'Lid_Jab3SpinBash', [(0, key(B0, hip=(0.006, -0.02, -0.080))), (4, key(B0, hip=(0.01, 0.04, -0.110), lean=(10, 40, 0), headw=0, turn=(0, 30, 0)), 'out'), (8, key(B0, hip=(0, 0.01, -0.100), headw=0, turn=(0, 220, 0)), 'in'), (11, key(bash(FF, (0, -1, 0), hip=(0.002, -0.080, -0.105), lean=(16, 34, 0)), turn=(0, 360, 0), headw=0, hd=(4, -30, 0)), 'lin'), (15, key(bash(FF, (0, -1, 0), hip=(0.002, -0.092, -0.112), lean=(18, 38, 0)), turn=(0, 360, 0), headw=0, hd=(4, -34, 0)), 'out'), (23, key(bash(FF, (0, -1, 0), hip=(0.004, -0.06, -0.095)), turn=(0, 360, 0), headw=0, hd=(4, -30, 0))), (38, key(G2, turn=(0, 360, 0), headw=0, hd=(6, -20, 6)))])
DBL = N(hip=(0, -0.05, -0.140), lean=(30, 20, 0), sp=(8, 0, 0), ch=(4, 0, 0), nk=(-20, 0, 0), hd=(6, -10, 0), L=('reach', (0.090, -0.190, 0.600), dict(c=0.5, p=(0, -1, 0), f=(0, 0, 1))), R=lh((0.080, -0.270, 0.590), (0, -1, 0)), la=(0.105, 0.230, Z + 0.09), lf=(56, 14, 0), lt=-26, lw=1, ra=(0.100, -0.170, Z), **LD(lido=(0, 0, 0)))
mvs('dashAttackJ2', 'Lid_DashCharge', [(0, key(RUN0, R=lh((0.200, -0.10, 0.600), (0.5, -0.8, 0)), **LD())), (4, key(DBL, hip=(0, 0.02, -0.130)), 'out'), (7, DBL, 'in'), (15, key(DBL, la=(0.105, -0.120, Z), lf=(0, 10, 0), lt=0, lw=0, ra=(0.100, 0.200, Z + 0.08), rf=(50, 10, 0), rw=1), 'io'), (24, key(DBL, hip=(0, -0.04, -0.130), la=(0.105, 0.18, Z + 0.03), lw=0, lf=(24, 16, 0)), 'io'), (31, key(BRAKE, L=BRIM, R=lh((0.200, -0.180, 0.600), (0.3, -0.9, 0)), **LD())), (44, G2)])
DISC0 = N(hip=(0.006, 0.075, -0.090), lean=(6, -30, 0), ch=(2, -30, 0), hd=(5, 44, 0), L=('reach', (0.110, -0.240, 0.680)), R=lh((0.010, -0.170, 0.640), (0, 0, 1), f=(-0.8, 0.4, 0), e=(0.9, -0.3, 0.2)), **LD())
DISC = N(hip=(0.002, -0.070, -0.095), lean=(14, 44, 0), sp=(5, 10, 0), ch=(4, 26, 0), L=('hide', (0.190, 0.170, 0.580)), **LUNGE)
DISC = aim(DISC, 'R', FF, f=(-0.2, -1, 0), p=(0, 0, -1), c=0.25)
CALL = N(hip=(0.012, 0.01, -0.060), lean=(4, 24, 0), hd=(5, -10, 6), L=HID, R=('reach', (0.130, -0.290, 0.680), dict(f=(0, -0.7, 0.7), p=(0, -0.75, -0.6), c=0.05)))
mvs('ftiltJ2', 'Lid_Frisbee', [(0, key(B0, hip=(0.01, 0.04, -0.075))), (6, DISC0, 'out'), (9, key(DISC, lid=0.9), 'in'), (10, key(DISC, lid=0), 'lin'), (14, key(DISC, hip=(0.002, -0.078, -0.100), lid=0, R=('show', (0.320, -0.170, 0.700)), lean=(14, 52, 0)), 'out'), (22, CALL), (32, key(G2, lid=0, R=('reach', (0.170, -0.230, 0.620), dict(f=(0, -0.7, 0.7), p=(0, -0.75, -0.6), c=0.2))))])
UL = N(hip=(0, 0, 0.0), lean=(-6, 14, 0), sp=(-4, 0, 0), ch=(-10, 0, 0), hd=(-28, -8, 0), L=HID, R=lh((0.100, -0.110, 0.960), (0, -0.25, 1), f=(0.2, -0.9, -0.2)), lf=(24, 38, 0), lt=-24, rf=(24, 10, 0), rt=-24, **LD())
mvs('utiltJ2', 'Lid_UpSwing', [(0, key(B0, hip=(0.01, 0.04, -0.100), lid=1)), (4, key(B0, hip=(0.01, 0.05, -0.160), lean=(22, 20, 0), hd=(-4, -10, 0), R=lh((0.210, -0.080, 0.410), (0, -0.7, 0.7), f=(0.2, -0.7, -0.7))), 'out'), (7, key(B0, hip=(0, -0.03, -0.070), lean=(6, 24, 0), hd=(-10, -10, 0), R=lh((0.110, -0.300, 0.720), (0, -0.8, 0.6), f=(0.2, -0.4, 0.8))), 'in'), (9, UL, 'out'), (14, key(UL, hip=(0, 0.01, -0.02))), (30, G2)])
mvs('dtiltJ2', 'Lid_FloorRoll', [(0, KL(R=lh((0.180, -0.16, 0.330), (0.9, 0, 0.2)), **LD())), (5, KL(hip=(0, 0.13, -0.250), lean=(46, -10, 0), ch=(6, -14, 0), hd=(4, 18, 0), R=lh((0.230, 0.080, 0.260), (1, 0, 0), f=(0, 0.3, -0.9)), **LD()), 'out'), (8, KL(hip=(0, 0.06, -0.262), lean=(62, 26, 0), ch=(4, 18, 0), hd=(4, -30, 0), R=('paw', (0.110, -0.400, 0.150), w(f=(0, -0.9, -0.3), p=(-0.9, 0, 0), c=0.2)), lid=0.9), 'in'), (9, KL(hip=(0, 0.06, -0.262), lean=(62, 26, 0), ch=(4, 18, 0), hd=(4, -30, 0), R=('paw', (0.110, -0.410, 0.150), w(f=(0, -0.95, -0.2), p=(-0.9, 0, 0), c=0.1)), lid=0), 'lin'), (17, KL(hip=(0, 0.08, -0.258), lean=(56, 20, 0), hd=(4, -24, 0), R=('paw', (0.160, -0.330, 0.200), dict(c=0.1)))), (28, KL(R=FL(0.105, -0.165)))])
FD0 = key(DISC0, hip=(0.004, 0.125, -0.125), lean=(4, -48, 0), ch=(0, -36, 0), hd=(5, 66, 0), R=lh((-0.040, -0.110, 0.660), (0, 0.1, 1), f=(-0.7, 0.7, 0), e=(0.9, -0.5, 0.3)), la=(0.115, 0.170, Z), ra=(0.115, -0.130, Z))
FD1 = aim(key(DISC, hip=(0, -0.130, -0.135), lean=(22, 50, 0), la=FS['la'], lf=FS['lf'], lt=-30, ra=FS['ra']), 'R', FF, f=(-0.2, -1, 0), p=(0, 0, -1), c=0.25)
mvs('fsmashJ2', 'Lid_Ricochet', [(0, key(B0, hip=(0.01, 0.05, -0.080))), (6, FD0, 'out'), (9, key(FD0, hip=(0.004, 0.130, -0.133))), (13.5, key(FD0, hip=(0.004, 0.142, -0.142), lean=(4, -56, 0))), (17, key(FD1, lid=0.9), 'in'), (18, key(FD1, lid=0), 'lin'), (23, key(FD1, hip=(0, -0.144, -0.146), lean=(24, 62, 0), lid=0, R=('show', (0.330, -0.120, 0.720))), 'out'), (32, key(FD1, hip=(0, -0.12, -0.13), R=('show', (0.330, -0.140, 0.700)))), (40, CALL), (52, key(CALL, hip=(0.02, 0.02, -0.050)))], live=shiver(6, 10, 0.9))
ULa = key(B0, hip=(0.01, 0.05, -0.190), lean=(24, 16, 0), sp=(8, 0, 0), nk=(-14, 0, 0), hd=(-6, -10, 0), R=lh((0.140, -0.170, 0.420), (0, -0.1, 1), f=(0.2, -0.95, 0)))
mvs('usmashJ2', 'Lid_Skyward', [(0, key(B0, hip=(0.01, 0.05, -0.130))), (5, ULa, 'out'), (7, key(ULa, hip=(0.01, 0.054, -0.200))), (12, key(UL, hip=(0, 0, 0.015)), 'in'), (14, key(UL, hip=(0, 0, 0.018), lid=0.9)), (15, key(UL, hip=(0, 0, 0.018), lid=0, R=('up', (0.100, -0.08, 0.985), dict(c=0.05)))), (24, key(UL, hip=(0, 0.02, -0.050), lid=0, R=('up', (0.160, -0.10, 0.950), dict(c=0.05)), lf=STAND['lf'], lt=0, rf=STAND['rf'], rt=0)), (48, key(CALL, R=('up', (0.170, -0.13, 0.900), dict(c=0.1))))], live=shiver(5, 8, 0.8))
DL = lambda t, **k: key(KL(hip=(0, 0.05, -0.235), lean=(30, 0, 0), nk=(-14, 0, 0), headw=0, hd=(-8, 0, 0), L=('cross', (0.090, -0.170, 0.520))), turn=(0, t, 0), R=lh((0.120, -0.310, 0.300), (0.1, -0.8, 0.5), f=(-0.6, -0.5, -0.4)), **LD(**k))
mvs('dsmashJ2', 'Lid_FloorSpin', [(0, KL(R=lh((0.180, -0.16, 0.400), (0.5, -0.8, 0)), **LD())), (4.5, DL(-70), 'out'), (6, DL(-76)), (10, DL(10), 'in'), (13, DL(180), 'lin'), (17, DL(330), 'lin'), (24, DL(392), 'out'), (34, DL(362)), (48, key(G2, turn=(0, 360, 0), headw=0, hd=(5, -10, 5)))], live=shiver(5, 7, 0.7))
AIRL = key(AIR, R=lh((0.210, -0.170, 0.640), (0.5, -0.85, 0)), **LD())
NL = lambda t, **k: key(NAp, turn=(0, t, 0), L=('show', (0.300, 0.05, 0.640)), R=lh((0.150, -0.300, 0.620), (0.1, -1, 0.1)), **LD(**k))
mvs('nairJ2', 'Lid_AirSpin', [(0, AIRL), (3.5, NL(-40), 'out'), (6, NL(20), 'in'), (22, NL(540), 'lin'), (29, NL(700), 'out'), (40, key(AIRL, turn=(0, 720, 0), headw=0, hd=(4, -8, 0)))], air=True)
AD = key(AIR, lean=(20, 40, 0), ch=(6, 24, 0), hd=(8, -30, 0), L=('show', (0.320, 0.10, 0.700)))
mvs('fairJ2', 'Lid_AirThrowDown', [(0, AIRL), (6, key(AIRL, lean=(-6, -24, 0), ch=(-6, -24, 0), hd=(14, 36, 0), R=lh((0.140, 0.080, 0.900), (0, 0.4, 0.9), f=(0, 0.6, 0.6), e=(0.9, 0.2, 0.6))), 'out'), (9, aim(key(AD, lid=0.9), 'R', (0, -0.86, -0.50), f=(0, -0.85, -0.5), p=(0, 0.4, -0.9), c=0.2), 'in'), (10, aim(key(AD, lid=0), 'R', (0, -0.86, -0.52), f=(0, -0.85, -0.5), p=(0, 0.4, -0.9), c=0.1), 'lin'), (18, key(AD, R=('down', (0.180, -0.260, 0.560)))), (36, key(AIR, R=CALL and ('reach', (0.190, -0.240, 0.660), dict(c=0.1))))], air=True)
mvs('bairJ2', 'Lid_AirThrowBack', [(0, AIRL), (6, key(AIRL, lean=(12, 34, 0), ch=(4, 22, 0), hd=(0, -20, 0), R=lh((0.000, -0.180, 0.640), (0, 0, 1), f=(-0.8, 0.4, 0), e=(0.9, -0.3, 0.2))), 'out'), (10, aim(key(AIR, lean=(8, -44, 0), sp=(0, -12, 0), ch=(-4, -30, 0), hd=(0, -54, 0), lid=0.9), 'R', (0.15, 1, 0.02), f=(0.2, 1, 0), p=(0, 0, -1), c=0.2), 'in'), (11, aim(key(AIR, lean=(8, -48, 0), sp=(0, -12, 0), ch=(-4, -30, 0), hd=(0, -54, 0), lid=0), 'R', (0.15, 1, 0.02), f=(0.2, 1, 0), p=(0, 0, -1), c=0.1), 'lin'), (19, key(AIR, lean=(8, -36, 0), hd=(0, -40, 0), R=('show', (0.330, 0.10, 0.690)))), (38, AIR)], air=True)
mvs('uairJ2', 'Lid_AirThrowUp', [(0, AIRL), (5, key(AIRL, hip=(0, 0.01, -0.03), lean=(16, 0, 0), sp=(8, 0, 0), hd=(-8, 0, 0), R=lh((0.140, -0.170, 0.460), (0, -0.1, 1), f=(0.2, -0.95, 0))), 'out'), (8, key(UPg, L=OPEN, R=lh((0.100, -0.08, 0.965), (0, -0.1, 1), f=(0.2, -0.95, 0)), lid=0.9), 'in'), (9, key(UPg, L=OPEN, R=('up', (0.100, -0.07, 0.985), dict(c=0.05)), lid=0), 'lin'), (18, key(UPg, L=OPEN, hip=(0, 0, 0.02), R=('up', (0.150, -0.10, 0.950), dict(c=0.05)))), (34, AIR)], air=True)
RD = N(hip=(0, 0.030, -0.085), lean=(14, 52, 0), sp=(6, 0, 0), ch=(2, -6, 0), nk=(-4, -10, 0), hd=(16, -34, 0), headw=0.9, L=('show', (0.330, 0.02, 0.860)), R=('show', (0.330, -0.02, 0.760)),
       la=(0.050, 0.120, 0.118), lf=(2, 40, 0), lk=(0.8, -1, 0.3), ra=(0.050, -0.110, 0.118), rf=(2, 40, 0), rk=(0.8, -1, 0.3), tail=(60, 0), hatup=0.03, lidw=1.0, lidat=(0, 0.0, 0.040), lid=1.15)
RDk = lambda **k: key(RD, **k)
mvs('dairJ2', 'Lid_RideDown', [(0, AIRL), (6, key(AIRL, hip=(0, 0.01, 0.05), lean=(20, 20, 0), hd=(20, 0, 0), la=(0.070, 0.09, 0.33), lf=(6, 30, 0), ra=(0.070, -0.10, 0.33), rf=(6, 30, 0), R=lh((0.120, -0.200, 0.400), (0, -0.2, 1), f=(0.1, -0.95, 0.1))), 'out'), (9, key(RD, hip=(0, 0.02, 0.05), la=(0.050, 0.100, 0.290), ra=(0.050, -0.100, 0.290), lidat=(0, 0, 0.21))), (12, RD, 'in'), (60, key(RD, hip=(0, 0.032, -0.078)))], air=True)
mvs('lidLand', 'Lid_RideLand', [(0, RD), (2, key(RD, hip=(0, 0.05, -0.190), lean=(26, 52, 0), la=(0.070, 0.13, Z + 0.032), ra=(0.070, -0.12, Z + 0.032), lidat=(0, 0, 0.004), hatup=0), 'out'), (10, key(RD, hip=(0, 0.05, -0.160), lean=(20, 50, 0), la=(0.070, 0.13, Z + 0.032), ra=(0.070, -0.12, Z + 0.032), lidat=(0, 0, 0.004), hatup=0)), (17, N(hip=(0.01, 0.03, -0.100), L=BRIM, R=lh((0.180, -0.170, 0.420), (0.3, -0.8, 0.3)), **LD())), (26, G2)])

# =====================================================================================================================
# With the rubbish bag (J3): it goes round first and drags him after it
# =====================================================================================================================
BG = lambda **k: dict(bag=1.0, **k)
BOTH = lambda at, stick, f=(0.3, -0.9, 0.2), w=0.0: dict(R=st(at, stick, f, w=w), L=st((-at[0] + 0.05, at[1] + 0.01, at[2] + 0.04), (-stick[0], stick[1], stick[2]), f, w=w))
G3 = N(hip=(0.030, 0.020, -0.050), lean=(6, 16, -7), ch=(6, 0, 4), hd=(4, -8, 10), L=HID, R=st((0.120, -0.110, 0.810), (0.2, 0.75, -0.62), (-0.3, 0.3, 0.9), e=(0.8, -0.6, -0.2)), **BG())         # over his shoulder
WD = lambda **k: N(**{**dict(hip=(0.006, 0.085, -0.115), lean=(4, -40, 0), sp=(0, -10, 0), ch=(0, -24, 0), nk=(0, 16, 0), hd=(5, 50, 0), L=('reach', (0.110, -0.240, 0.640)), R=st((0.300, 0.120, 0.560), (0.25, 0.95, -0.25), (0.5, -0.2, -0.85)), la=(0.115, 0.170, Z), ra=(0.115, -0.120, Z)), **BG(), **k})
WL = lambda **k: N(**{**dict(hip=(0, 0.075, -0.110), lean=(6, 46, 0), sp=(0, 10, 0), ch=(0, 28, 0), nk=(0, -16, 0), hd=(5, -56, 0), L=('hide', (0.170, 0.140, 0.560)), R=st((0.020, -0.210, 0.600), (-0.90, 0.10, -0.20), (-0.2, -0.5, 0.8), e=(0.9, -0.4, 0.2))), **BG(), **k})


def swing_(way, stick, **k):
    q = N(**{**dict(hip=(0, -0.070, -0.110), lean=(12, 10, 0), sp=(4, 4, 0), ch=(4, 6, 0), L=OPEN, **LUNGE), **BG(), **k})
    return aim(q, 'R', way, stick=stick, fingers=(0.5, 0.1, -0.85))


SW = swing_((0.02, -1, -0.05), (0.0, -1, -0.10))
SWl = swing_((-0.55, -0.80, -0.05), (-0.85, -0.45, -0.05), lean=(12, 44, 0), ch=(4, 24, 0), hip=(0, -0.05, -0.105))                # carried on round to his left
SWr = swing_((0.75, -0.65, -0.05), (0.90, -0.30, -0.05), lean=(12, -22, 0), ch=(4, -14, 0), hip=(0, -0.05, -0.105))
mvs('jab1J3', 'Bag_Jab1Swing', [(0, key(G3, hip=(0.02, 0.04, -0.070))), (4, WD(), 'out'), (7, SW, 'in'), (10, SWl, 'out'), (15, key(SWl, hip=(0, -0.03, -0.095))), (24, G3)])
mvs('jab2J3', 'Bag_Jab2Back', [(0, key(SWl, hip=(0, -0.02, -0.095))), (4, WL(), 'out'), (7, SW, 'in'), (10, SWr, 'out'), (16, key(SWr, hip=(0, -0.03, -0.095))), (26, G3)])
OV = N(hip=(0, 0.05, -0.030), lean=(-10, 0, 0), sp=(-8, 0, 0), ch=(-12, 0, 0), hd=(-6, 0, 0), **BOTH((0.060, 0.000, 0.960), (0, 0.85, 0.30), (0.3, 0.2, 0.9)), **BG())
SMb = N(hip=(0, -0.05, -0.190), lean=(44, 0, 0), sp=(12, 0, 0), ch=(8, 0, 0), nk=(-26, 0, 0), hd=(0, 0, 0), **BOTH((-0.040, -0.430, 0.330), (0, -0.92, -0.38), (0.3, -0.4, 0.8), w=1.0), **LUNGE, **BG())
mvs('jab3J3', 'Bag_Jab3Slam', [(0, key(SWr, hip=(0, -0.02, -0.095))), (8, OV, 'out'), (11, key(OV, hip=(0, 0.056, -0.034))), (14, SMb, 'in'), (17, key(SMb, hip=(0, -0.056, -0.205), bagt=(0, 0, 0)), 'out'), (27, key(SMb, hip=(0, -0.05, -0.185))), (46, G3)])
mvs('dashAttackJ3', 'Bag_DashSwing', [(0, key(RUN0, R=st((0.200, 0.10, 0.560), (0.3, 0.9, -0.3), (0.3, -0.2, -0.9)), **BG())), (6, WD(hip=(0, 0.02, -0.130), lean=(20, -36, 0), nk=(-10, 16, 0)), 'out'), (8, WD(hip=(0, 0.02, -0.135), lean=(20, -40, 0), nk=(-10, 16, 0))), (11, key(SW, hip=(0, -0.09, -0.130), lean=(24, 10, 0), nk=(-12, 0, 0)), 'in'), (16, swing_((-0.2, -0.60, 0.75), (-0.2, -0.45, 0.85), hip=(0, -0.05, -0.070), lean=(4, 28, 0)), 'out'), (24, key(SWl, hip=(0, 0.02, -0.110))), (48, G3)])
mvs('ftiltJ3', 'Bag_WideSwing', [(0, key(G3, hip=(0.02, 0.04, -0.070))), (6, WD(hip=(0.004, 0.105, -0.130)), 'out'), (9, WD(hip=(0.004, 0.112, -0.138), lean=(4, -48, 0))), (12, key(SW, hip=(0, -0.095, -0.130), lean=(16, 12, 0)), 'in'), (16, key(SWl, hip=(0, -0.09, -0.130)), 'out'), (24, key(SWl, hip=(0, -0.07, -0.115))), (40, G3)])
UB0 = WD(hip=(0.006, 0.05, -0.170), lean=(22, -24, 0), nk=(-12, 10, 0), hd=(0, 30, 0), R=st((0.260, 0.100, 0.440), (0.2, 0.80, -0.55), (0.3, -0.6, -0.7)))
UB1 = swing_((0.05, -0.90, -0.10), (0, -0.95, -0.10), hip=(0, -0.05, -0.080), lean=(6, 16, 0))
UB2 = swing_((0.0, -0.10, 1.0), (0, -0.10, 1.0), hip=(0, 0, -0.010), lean=(-8, 6, 0), ch=(-10, 0, 0), hd=(-26, 0, 0), la=STAND['la'], lf=(20, 38, 0), lt=-20, ra=STAND['ra'], rf=(20, 10, 0), rt=-20)
UB3 = swing_((0.1, 0.80, 0.60), (0.1, 0.95, 0.25), hip=(0, 0.05, -0.060), lean=(-14, 0, 0), ch=(-8, 0, 0), hd=(-6, 0, 0), la=STAND['la'], lf=STAND['lf'], lt=0, ra=STAND['ra'], rf=STAND['rf'])
mvs('utiltJ3', 'Bag_UpSwing', [(0, key(UB0, hip=(0.006, 0.04, -0.120))), (7, UB0, 'out'), (10, UB1, 'in'), (12, UB2, 'lin'), (15, UB3, 'out'), (22, key(UB3, hip=(0, 0.045, -0.066))), (38, G3)])
DB0 = KL(hip=(0, 0.11, -0.250), lean=(40, -30, 0), ch=(4, -22, 0), hd=(4, 40, 0), R=st((0.300, 0.110, 0.300), (0.3, 0.92, -0.05), (0.5, -0.2, -0.8)), **BG())
DB1 = KL(hip=(0, 0.06, -0.258), lean=(56, 12, 0), ch=(4, 8, 0), hd=(4, -10, 0), R=st((0.110, -0.360, 0.200), (0, -0.99, 0.0), (0.8, 0.1, -0.5), w=1), **BG())
DB2 = KL(hip=(0, 0.08, -0.254), lean=(50, 40, 0), ch=(4, 28, 0), hd=(4, -46, 0), L=('hide', (0.170, 0.140, 0.560)), R=st((-0.060, -0.340, 0.200), (-0.9, -0.4, 0), (0.4, -0.5, -0.7), w=1), **BG())
mvs('dtiltJ3', 'Bag_FloorSweep', [(0, key(DB0, hip=(0, 0.105, -0.245))), (6, DB0, 'out'), (9, DB1, 'in'), (12, DB2, 'out'), (20, key(DB2, hip=(0, 0.09, -0.25))), (34, KL(R=st((0.220, -0.08, 0.330), (0.3, 0.6, -0.6), (0.3, -0.7, -0.5)), **BG()))])
FBa = WD(hip=(0.004, 0.130, -0.150), lean=(0, -62, 0), ch=(-2, -34, 0), hd=(6, 84, 0), headw=0.9, R=st((0.290, 0.170, 0.640), (0.10, 0.97, 0.15), (0.4, -0.2, -0.9)), L=('cross', (0.040, -0.200, 0.640)))
FBt = lambda t, k, **o: key(k, turn=(0, t, 0), headw=0, **o)
mvs('fsmashJ3', 'Bag_FullTurn', [(0, key(G3, hip=(0.02, 0.05, -0.080), headw=0.5)), (8, FBa, 'out'), (12, key(FBa, hip=(0.004, 0.136, -0.160))), (17, key(FBa, hip=(0.004, 0.142, -0.166), lean=(0, -70, 0))), (24, FBt(0, key(SW, hip=(0, -0.140, -0.150), lean=(24, 8, 0), ch=(6, 0, 0), hd=(2, 0, 0), la=FS['la'], lf=FS['lf'], lt=-30, ra=FS['ra'], L=OPEN)), 'in'), (29, key(SWl, hip=(0, -0.130, -0.155), lean=(22, 58, 0), ch=(6, 32, 0), headw=0.5, hd=(4, -20, 0), la=FS['la'], lf=FS['lf'], lt=-30, ra=FS['ra']), 'out'), (42, key(SWl, hip=(0, -0.10, -0.140), lean=(24, 54, 0), headw=0.5, hd=(16, -20, 0))), (66, key(G3, headw=0, hd=(4, -14, 10)))], live=shiver(8, 13, 1.0))
USb = lambda t, k, **o: key(k, turn=(0, t, 0), headw=0, **o)
mvs('usmashJ3', 'Bag_SpinUp', [(0, key(G3, headw=0.5, hip=(0.02, 0.04, -0.100))), (6, key(WD(hip=(0.004, 0.06, -0.170), lean=(12, -40, 0)), headw=0.8), 'out'), (9, key(WD(hip=(0.004, 0.064, -0.180), lean=(12, -46, 0)), headw=0.8)), (14, USb(180, key(SW, hip=(0, 0, -0.120), hd=(0, 0, 0), la=STAND['la'], lf=(0, 38, 0), lt=0, ra=STAND['ra'])), 'in'), (17, USb(330, key(SW, hip=(0, 0, -0.110), hd=(-6, 0, 0), la=STAND['la'], lf=(0, 38, 0), lt=0, ra=STAND['ra'])), 'lin'), (20, USb(360, key(UB2, hip=(0, 0, 0.02))), 'lin'), (26, USb(360, key(UB2, hip=(0, 0.02, -0.040), bag=1.1)), 'out'), (34, USb(360, UB3)), (58, USb(360, G3))], live=shiver(6, 10, 0.9))
DB = lambda t, h=0.0: key(KL(hip=(0, 0.06, -0.230 + h), lean=(20, 0, 0), sp=(4, 0, 0), nk=(-10, 0, 0), headw=0, hd=(-4, 0, 0), L=OPEN, R=st((0.110, -0.360, 0.330), (0, -0.98, -0.16), (0.8, 0.1, -0.5)), **BG()), turn=(0, t, 0))
mvs('dsmashJ3', 'Bag_FullCircle', [(0, key(DB0, headw=0)), (5, DB(-80), 'out'), (7, DB(-90)), (13, DB(0), 'in'), (17, DB(180), 'lin'), (21, DB(330), 'lin'), (30, DB(396), 'out'), (40, DB(366)), (56, key(G3, turn=(0, 360, 0), headw=0, hd=(4, -14, 10)))], live=shiver(6, 9, 0.8))
AIRB = key(AIR, lean=(10, -8, 0), hd=(6, 8, 0), R=st((0.130, -0.110, 0.810), (0.3, 0.80, -0.50), (-0.3, 0.3, 0.9), e=(0.8, -0.6, -0.2)), **BG())
NB = lambda t: key(NAp, turn=(0, t, 0), L=OPEN, R=st((0.130, -0.300, 0.600), (0, -0.99, -0.05), (0.8, 0.1, -0.5)), **BG())
mvs('nairJ3', 'Bag_AirSpin', [(0, AIRB), (6, NB(-70), 'out'), (9, NB(-20), 'in'), (13, NB(90), 'lin'), (18, NB(250), 'lin'), (24, NB(400), 'lin'), (32, NB(460), 'out'), (48, key(AIRB, turn=(0, 360, 0), headw=0, hd=(4, -14, 0)))], air=True)
OVA = key(AIR, lean=(-14, 0, 0), sp=(-8, 0, 0), ch=(-10, 0, 0), hd=(8, 0, 0), **BOTH((0.060, 0.030, 0.950), (0, 0.9, 0.2), (0.3, 0.1, 0.9)), **BG())
FBd = key(AIR, lean=(38, 0, 0), sp=(12, 0, 0), ch=(8, 0, 0), nk=(-22, 0, 0), hd=(0, 0, 0), la=(0.100, 0.17, 0.28), lf=(66, 10, 0), ra=(0.100, 0.10, 0.24), rf=(60, 8, 0), **BOTH((-0.040, -0.450, 0.640), (0, -0.97, -0.22), (0.3, -0.3, 0.9), w=1.0), **BG())
mvs('fairJ3', 'Bag_AirSlam', [(0, AIRB), (9, OVA, 'out'), (12, key(OVA, hip=(0, 0.02, 0.0))), (15, key(FBd, lean=(8, 0, 0), sp=(2, 0, 0), ch=(0, 0, 0), nk=(-4, 0, 0), **BOTH((0.050, -0.220, 0.880), (0, -0.60, 0.8), (0.3, 0.5, 0.8))), 'in'), (17, FBd, 'lin'), (21, key(FBd, lean=(46, 0, 0), **BOTH((0.050, -0.240, 0.420), (0, -0.40, -0.9), (0.3, -0.9, 0.3))), 'out'), (30, key(FBd, lean=(38, 0, 0), **BOTH((0.050, -0.240, 0.440), (0, -0.40, -0.9), (0.3, -0.9, 0.3)))), (50, AIRB)], air=True)
BBb = aim(key(AIR, lean=(10, -44, 0), sp=(0, -12, 0), ch=(-4, -30, 0), hd=(0, -54, 0), L=('reach', (0.130, -0.230, 0.660)), **BG()), 'R', (0.15, 1, 0.02), stick=(0.0, 1, -0.05), fingers=(0.5, 0, -0.85))
mvs('bairJ3', 'Bag_AirBack', [(0, AIRB), (8, key(AIRB, lean=(10, 34, 0), ch=(2, 24, 0), hd=(2, -20, 0), R=st((0.000, -0.230, 0.600), (-0.4, -0.9, -0.1), (-0.4, 0, -0.9), e=(0.9, -0.3, 0.2))), 'out'), (10, key(AIRB, lean=(10, 38, 0), ch=(2, 26, 0), hd=(2, -20, 0), R=st((-0.010, -0.220, 0.600), (-0.5, -0.85, -0.1), (-0.4, 0, -0.9), e=(0.9, -0.3, 0.2)))), (13, BBb, 'in'), (17, key(BBb, lean=(10, -56, 0), hd=(0, -60, 0)), 'out'), (25, key(BBb, lean=(8, -44, 0))), (46, AIRB)], air=True)
mvs('uairJ3', 'Bag_AirOverhead', [(0, AIRB), (7, key(AIRB, hip=(0, 0.01, -0.02), lean=(20, -24, 0), hd=(-8, 10, 0), R=st((0.250, 0.110, 0.470), (0.2, 0.75, -0.6), (0.3, -0.6, -0.7))), 'out'), (10, aim(key(AIR, lean=(4, 16, 0), hd=(-14, 0, 0), **BG()), 'R', (0.05, -0.85, 0.50), stick=(0, -0.85, 0.5), fingers=(0.8, 0.1, -0.4)), 'in'), (12, aim(key(AIR, lean=(-8, 6, 0), sp=(-4, 0, 0), ch=(-8, 0, 0), hd=(-26, 0, 0), **BG()), 'R', (0, -0.05, 1), stick=(0, -0.05, 1), fingers=(0.8, 0.1, 0)), 'lin'), (15, aim(key(AIR, lean=(-14, 0, 0), sp=(-4, 0, 0), ch=(-8, 0, 0), hd=(-8, 0, 0), **BG()), 'R', (0.1, 0.8, 0.6), stick=(0.1, 0.9, 0.4), fingers=(0.8, 0, 0.3)), 'out'), (24, key(AIRB, lean=(0, 20, 0), R=st((0.250, 0.12, 0.700), (0.2, 0.95, -0.1), (0.5, 0.2, 0.8)))), (42, AIRB)], air=True)
DBd = key(AIR, hip=(0, 0, 0.03), lean=(30, 0, 0), sp=(16, 0, 0), ch=(10, 0, 0), nk=(0, 0, 0), hd=(18, 0, 0), la=(0.110, 0.14, 0.33), lf=(66, 12, 0), ra=(0.110, 0.10, 0.31), rf=(66, 12, 0), **BOTH((0.040, -0.150, 0.330), (0, -0.05, -1), (0.4, -0.9, 0)), **BG())
mvs('dairJ3', 'Bag_AirDrop', [(0, AIRB), (10, key(OVA, hip=(0, 0.01, 0.04)), 'out'), (13.5, key(OVA, hip=(0, 0.012, 0.05), lean=(-18, 0, 0))), (17, DBd, 'in'), (22, key(DBd, hip=(0, 0, 0.034), bag=1.06), 'out'), (32, DBd), (54, AIRB)], air=True)

# Standing about with each: a cane, a shield, a sack over his shoulder
for name, k in (('IdleUmbrella', G1), ('IdleLid', G2), ('IdleBag', G3)):
    C['Jackpot_' + name] = clip(132, [(0, k)], loop=True, live=breathe(132, 1.2))

# Under the open umbrella: he hangs off it like a gentleman on a tram, legs crossed, hat held on
FLO = N(hip=(0, 0.0, 0.0), lean=(-4, 16, 3), sp=(-2, 0, 0), ch=(-6, 0, 0), hd=(2, -8, 6), L=BRIM, R=st((0.090, -0.070, 0.975), (0.02, 0, 1), (0.2, -1, 0)), la=(0.020, -0.030, 0.150), lf=(34, 6, 0), lw=1, lk=(0.3, -1, 0), ra=(0.050, 0.030, 0.110), rf=(44, 10, 0), rw=1, tail=(30, 10), **OPN())
C['Jackpot_Umbrella_Float'] = clip(96, [(0, FLO)], loop=True, air=True, live=lambda f, k: k.update(hip=k['hip'] + A(0.016 * sin(TAU * f / 96), 0, 0.006 * sin(TAU * f / 48)), lean=k['lean'] + A(5 * sin(TAU * f / 96 - 0.6), 0, 6 * sin(TAU * f / 96)), tail=k['tail'] + A(6 * sin(TAU * f / 96 - 1.2), 10 * sin(TAU * f / 96 - 1.6))))

# =====================================================================================================================
# Emotes, clapping, winning and losing
# =====================================================================================================================
HATN = ('brim', (0.176, -0.085, 0.900))
BOWD = N(hip=(0.01, 0.080, -0.060), lean=(46, 6, 0), sp=(12, 0, 0), ch=(8, 0, 0), nk=(8, 0, 0), hd=(20, 0, 0), headw=0, L=HID, R=('coat', (0.020, -0.230, 0.560), dict(f=(-0.9, -0.2, -0.1), p=(-0.1, 0.9, 0.2), c=0.8)), hath=1, la=(0.110, 0.13, Z), ra=(0.100, -0.10, Z))
HR = ('brim', (0.176, -0.085, 0.900))
mvs('tauntUp', 'EmoteUp_HatBow', [(0, S(card_r=0)), (14, N(R=HR, hd=(6, -6, 6)), 'io'), (22, N(R=('brim', (0.180, -0.110, 0.940)), hath=0.3, hatup=0.04, hd=(2, -6, 6))), (34, N(hip=(0.02, 0.04, -0.030), R=('show', (0.320, -0.120, 0.760), dict(c=0.7)), hath=1, hd=(0, -10, 6)), 'out'), (54, BOWD, 'io'), (74, key(BOWD, hip=(0.01, 0.084, -0.066))), (94, N(R=('show', (0.300, -0.130, 0.800), dict(c=0.7)), hath=1, hd=(0, -8, 4))), (108, N(R=('brim', (0.180, -0.110, 0.940)), hath=0.3, hatup=0.04)), (114, N(R=HR)), (128, G)], at=60)
TOW = lambda n: cards(1.3, [(0.055, -0.44, 0.09), (-0.055, -0.44, 0.09), (0.0, -0.44, 0.165), (0.045, -0.44, 0.25), (-0.045, -0.44, 0.25), (0, -0.44, 0.33)], [(0, 90, 0), (0, 90, 0), (90, 0, 0), (0, 90, 0), (0, 90, 0), (90, 0, 0)]) | {f'c{i}': 0.0 for i in range(n + 1, 7)}
BLD = lambda n, z, q=0: key(K, L=('hide', (0.13, 0.13, 0.55)), R=('flick', (0.060 + 0.03 * q, -0.330, 0.160 + z), w(f=(-0.1, -0.8, -0.5), p=(-0.6, 0.3, -0.7))), hd=(8 - 40 * z, -6, 6), card_r=0.0, **TOW(n))
FALLN = cards(1.2, [(0.12, -0.50, 0.012), (-0.14, -0.40, 0.012), (0.02, -0.56, 0.014), (0.16, -0.36, 0.012), (-0.10, -0.54, 0.013), (0.0, -0.40, 0.016)], [(90, 20, 0), (90, -40, 0), (90, 80, 0), (90, 10, 0), (90, 120, 0), (90, -70, 0)])
mvs('tauntDown', 'EmoteDown_CardTower', [(0, S(card_r=0)), (14, BLD(0, 0.0)), (20, BLD(2, 0.0)), (30, BLD(3, 0.08, 1)), (42, BLD(5, 0.16)), (54, BLD(5, 0.30, 1)), (62, BLD(6, 0.26)), (72, key(BLD(6, 0.26), R=('show', (0.28, -0.20, 0.50)), hd=(4, -10, 10))), (80, key(BLD(6, 0.26), R=('show', (0.28, -0.20, 0.50)), hd=(6, 4, 4), **FALLN), 'in'), (92, key(K, L=OPEN, R=SHOW, hd=(14, 0, 14), **FALLN)), (104, N(L=('deal', (0.26, -0.14, 0.60)), R=('deal', (0.26, -0.15, 0.60)), hd=(4, 8, 12), **{**FALLN, **{c: 0.0 for c in CC}})), (118, G)], at=60)
CN = lambda r, o=0.0, c=0.3, z=0.0, **k: N(R=('deal', (0.180, -0.225, 0.620 + z), dict(c=c)), L=HID, **{'chip': 1.5, 'chipt': (0, 0, r), 'chipo': (0, o, 0), **k})
mvs('tauntSide', 'EmoteRight_CoinFlip', [(0, S(card_r=0)), (14, CN(0)), (24, CN(0, z=-0.04, c=0.4, hip=(0.024, 0.024, -0.060))), (27, CN(60, 0.04, 0.05, 0.05, chip=2.0), 'in'), (46, CN(1080, 0.40, 0.05, chip=2.7, hd=(-28, -8, 6)), 'out'), (64, CN(2160, 0.0, 0.3, chip=1.8, hd=(8, -6, 6)), 'in'), (67, CN(2160, 0.0, 0.95, -0.04), 'out'), (76, key(CN(2160, 0, 0.95), L=('floor', (0.02, -0.235, 0.680), dict(f=(-0.9, -0.2, 0), p=(0, 0, -1), c=0.1)))), (90, key(CN(2160, 0, 0.15, hd=(16, -4, 8)), L=('show', (0.220, -0.160, 0.700)))), (104, key(CN(2160, 0, 0.15, hd=(0, 4, 12), hip=(0.034, 0.024, -0.036)), L=HID)), (110, key(CN(2160, 0, 0.9), chip=0.4)), (124, G)], at=46)
SHU = lambda q, **k: N(deck=1.0, R=('deal', (0.120 + 0.05 * q, -0.215, 0.640 - 0.03 * q), dict(c=0.4)), L=('up', (0.080 + 0.07 * q, -0.215, 0.690 + 0.05 * q), dict(f=(-0.6, -0.7, -0.1), p=(-0.2, 0.2, -0.95), c=0.3)), hd=(8, -6, 6), **k)
ARC = cards(1.0, [(0.0, -0.30, 0.70), (0.07, -0.30, 0.80), (0.14, -0.29, 0.86), (0.21, -0.28, 0.86), (0.27, -0.27, 0.80), (0.31, -0.26, 0.71)], [(0, 0, 60 - 24 * i) for i in range(6)])
mvs('tauntLeft', 'EmoteLeft_Shuffle', [(0, S(card_r=0)), (12, SHU(0)), *[(18 + 6 * i, SHU(i % 2 * 1.0), 'io') for i in range(1, 5)], (52, SHU(0)), (64, N(L=('show', (0.330, -0.18, 0.720), dict(c=0.3)), R=('deal', (0.060, -0.240, 0.660), dict(c=0.3)), hd=(2, 10, 8), **ARC), 'out'), (80, N(L=('show', (0.330, -0.18, 0.730), dict(c=0.3)), R=('deal', (0.060, -0.240, 0.660), dict(c=0.3)), hd=(2, 14, 8), **ARC)), (90, SHU(0), 'in'), (100, SHU(0, )), (110, key(SHU(0), deck=0.2)), (124, G)], at=64)

CLAPP = N(hip=(0.030, 0.026, -0.036), lean=(-4, 12, -6), hd=(2, -10, 12))
CL = lambda q: key(CLAPP, L=('cross', (0.035 + 0.075 * q, -0.215, 0.650 + 0.01 * q), dict(f=(-0.3, -0.55, 0.75), p=(-0.95, 0.0, -0.2), c=0.1)), R=('cross', (0.030 + 0.075 * q, -0.220, 0.655 - 0.01 * q), dict(f=(-0.3, -0.75, 0.55), p=(-0.95, 0.0, -0.2), c=0.1)))
C['Jackpot_Clap'] = clip(52, [(0, CL(1)), (6, CL(0), 'in'), (9, CL(0.1)), (26, CL(1), 'out'), (32, CL(0), 'in'), (35, CL(0.1)), (52, CL(1), 'out')], loop=True)
ENT = N(hip=(0, 0.06, -0.040), lean=(0, -70, 0), headw=0, hd=(4, 0, 0), R=('coat', (0.06, -0.17, 0.62)), L=('coat', (0.06, -0.15, 0.66)), c1=7.4, c1at=(0.0, -0.22, 0.24), c1tr=(0, 0, 0))
C['Jackpot_Entrance'] = clip(110, [(0, ENT), (18, ENT), (34, key(ENT, lean=(0, -30, 0), hip=(0, 0.02, -0.040), headw=0.6, R=('flick', (0.180, -0.16, 0.66)), c1at=(0.12, -0.24, 0.24))), (42, N(hip=(0.01, -0.02, -0.050), lean=(6, 30, 0), R=('flick', (0.100, -0.290, 0.720)), c1=6.0, c1at=(0.1, -0.5, 0.5), c1tr=(-60, 40, 30)), 'in'), (52, N(hip=(0.02, 0.0, -0.040), R=SHOW, c1=0.0, c1at=(0.3, -1.6, 1.5), c1tr=(-400, 200, 60)), 'out'), (72, N(R=HR, hd=(6, -8, 8))), (84, N(R=HR, hd=(12, -8, 10), hat=(6, 0, 0))), (110, G)])
LS = dict(slot=1.05, slotat=(0.36, 0.02, 0.0), slottr=(0, 0, 0))
LEAN_ = N(hip=(0.090, 0.03, -0.030), lean=(-4, 4, -16), ch=(0, 0, 6), hd=(2, -4, 14), L=('floor', (0.360, 0.0, 0.790), w(f=(0.4, -0.8, 0), p=(0, 0, -1), c=0.1)), R=('deal', (0.230, -0.200, 0.640)), chip=0.9, la=(0.070, 0.06, Z), ra=(0.030, -0.06, Z), rf=(20, 0, 0), **LS)
C['Jackpot_VictoryPayout'] = clip(150, [(0, N(hip=(0, 0.03, -0.080), **{**LS, 'slot': 0.2})), (16, key(LEAN_, chip=0, hip=(0.05, 0.03, -0.10), L=('up', (0.300, -0.08, 0.900)))), (26, key(LEAN_, chip=0), 'in'), (34, key(LEAN_, hip=(0.094, 0.03, -0.038))), (60, key(LEAN_, chipt=(0, 0, 40))), (66, key(LEAN_, chipo=(0, 0.04, 0), chipt=(0, 0, 120), R=('deal', (0.230, -0.200, 0.680), dict(c=0.05))), 'in'), (84, key(LEAN_, chipo=(0, 0.30, 0), chipt=(0, 0, 900), hd=(-16, 6, 12)), 'out'), (102, key(LEAN_, chipt=(0, 0, 1800)), 'in'), (106, key(LEAN_, chipt=(0, 0, 1800), R=('deal', (0.230, -0.200, 0.600), dict(c=0.9))), 'out'), (150, key(LEAN_, chipt=(0, 0, 1800), R=('deal', (0.230, -0.200, 0.640), dict(c=0.6))))])
C['Jackpot_VictoryPayoutHold'] = clip(120, [(0, key(LEAN_, chipt=(0, 0, 1800), R=('deal', (0.230, -0.200, 0.640), dict(c=0.6))))], loop=True, live=breathe(120, 1.0))
FANV = N(hip=(0.03, 0.03, -0.036), hd=(2, -8, 10), fan=1.5, R=('up', (0.150, -0.210, 0.780), dict(f=(-0.1, -0.1, 1), p=(0.1, -0.95, 0.1), c=0.3)), L=HID)
C['Jackpot_VictoryFan'] = clip(150, [(0, N(hip=(0, 0.03, -0.07), deck=1)), (14, N(hip=(0.01, 0.04, -0.09), deck=1, R=('cross', (0.05, -0.20, 0.60), dict(c=0.4)))), (24, FANV, 'out'), (54, key(FANV, hd=(2, -14, 10))), (60, key(FANV, card_l=0.0, c1=1.2, c1at=(-0.16, -0.27, 0.74), c1tr=(0, 0, 0))), (96, key(FANV, hd=(26, 6, 6), c1=1.2, c1at=(-0.10, -0.30, 0.012), c1tr=(90, 50, 0)), 'in'), (110, key(FANV, hd=(24, 4, 8), c1=1.2, c1at=(-0.10, -0.30, 0.012), c1tr=(90, 50, 0))), (128, key(FANV, hd=(0, -8, 14), hip=(0.034, 0.03, -0.034), c1=1.2, c1at=(-0.10, -0.30, 0.012), c1tr=(90, 50, 0))), (150, key(FANV, hd=(2, -8, 12), c1=1.2, c1at=(-0.10, -0.30, 0.012), c1tr=(90, 50, 0)))])
C['Jackpot_VictoryFanHold'] = clip(120, [(0, key(FANV, hd=(2, -8, 12), c1=1.2, c1at=(-0.10, -0.30, 0.012), c1tr=(90, 50, 0)))], loop=True, live=breathe(120, 1.0))
PKT = N(hip=(0.01, 0.03, -0.050), lean=(6, 10, 0), hd=(14, -4, 10), L=('hang', (0.190, -0.05, 0.400), dict(c=0.7)), R=('hang', (0.190, -0.06, 0.400), dict(c=0.7)), tail=(-30, 0))
C['Jackpot_Defeat'] = clip(140, [(0, S(card_r=0)), (16, key(PKT, L=('hang', (0.150, -0.06, 0.450), dict(c=0.6)), R=('hang', (0.150, -0.07, 0.450), dict(c=0.6)))), (30, key(PKT, L=('deal', (0.230, -0.12, 0.460)), R=('deal', (0.230, -0.13, 0.460))), 'out'), (56, key(PKT, L=('deal', (0.250, -0.13, 0.480)), R=('deal', (0.250, -0.14, 0.480)), hd=(2, 6, 14), hip=(0.01, 0.03, -0.040))), (84, key(PKT, hd=(26, 0, 0), sp=(10, 0, 0), ch=(8, 0, 0))), (140, key(PKT, hd=(28, 0, 0), sp=(12, 0, 0), ch=(10, 0, 0), hip=(0.01, 0.03, -0.056)))])
C['Jackpot_DefeatHold'] = clip(110, [(0, key(PKT, hd=(28, 0, 0), sp=(12, 0, 0), ch=(10, 0, 0), hip=(0.01, 0.03, -0.056)))], loop=True, live=breathe(110, 0.9))
TRO = lambda z, **k: N(L=('up', (0.080, -0.110, z), dict(f=(-0.2, -0.2, 0.95), p=(-0.9, 0.1, 0.2), c=0.4)), R=('up', (0.080, -0.110, z), dict(f=(-0.2, -0.2, 0.95), p=(-0.9, 0.1, 0.2), c=0.4)), **k)
C['Jackpot_Trophy'] = clip(70, [(0, TRO(0.60, hip=(0, 0.02, -0.040), hd=(12, 0, 0))), (18, TRO(0.56, hip=(0, 0.05, -0.150), lean=(14, 0, 0), hd=(4, 0, 0)), 'out'), (38, TRO(0.985, hip=(0, 0, 0.01), lean=(-6, 0, 0), ch=(-8, 0, 0), hd=(-22, 0, 0)), 'in'), (48, TRO(0.980, hip=(0, 0.01, -0.030), lean=(-4, 0, 0), ch=(-8, 0, 0), hd=(-20, 0, 0)), 'out'), (70, TRO(0.980, hip=(0.02, 0.01, -0.030), lean=(-4, 0, -3), ch=(-8, 0, 0), hd=(-10, 0, 8)))])
C['Jackpot_TrophyHold'] = clip(110, [(0, TRO(0.980, hip=(0.02, 0.01, -0.030), lean=(-4, 0, -3), ch=(-8, 0, 0), hd=(-10, 0, 8)))], loop=True, live=breathe(110, 1.0))

# His Circuit Breaker's cutscene (casino.py): one hand up in the middle of everything he's holding in the air, and a snap of the fingers
SNP = N(hip=(0.02, 0.02, -0.020), lean=(-4, 18, 0), ch=(-4, 6, 0), hd=(-4, -12, 8), L=('hang', (0.190, -0.03, 0.430), dict(c=0.5)), R=('up', (0.190, -0.200, 0.930), dict(f=(-0.1, -0.2, 0.95), p=(-0.3, -0.9, 0.1), c=0.45)), tail=(34, 0))
C['Jackpot_Casino_Snap'] = clip(60, [(0, key(SNP, hip=(0.01, 0.03, -0.050), R=('up', (0.210, -0.140, 0.800), dict(c=0.2)))), (14, SNP, 'out'), (24, key(SNP, R=('up', (0.180, -0.200, 0.960), dict(f=(-0.1, -0.2, 0.95), p=(-0.3, -0.9, 0.1), c=0.6)), hip=(0.02, 0.02, -0.010))), (27, key(SNP, hip=(0.02, -0.01, -0.060), lean=(6, 26, 0), hd=(0, -16, 8), R=('up', (0.190, -0.260, 0.840), dict(f=(-0.1, -0.7, 0.7), p=(-0.3, -0.7, -0.6), c=0.95))), 'in'), (60, key(SNP, hip=(0.02, 0.0, -0.045), lean=(4, 24, 0), hd=(-2, -16, 10), R=('up', (0.190, -0.250, 0.850), dict(f=(-0.1, -0.6, 0.8), p=(-0.3, -0.7, -0.6), c=0.9))))])
