"""Kurenai's moves: each is as long as the move is (moves.py), its blow on the first frame that hits. What the owner asked of each is in
docs/kurenai-moveset.md, what each has to say in docs/kurenai-motion.md. Her way of striking: almost nothing, a hand closing on the grip;
then the whole cut inside two or three frames, hips first and the edge last; then she holds the end of it, quite still, and the sword goes home.
`cut` puts the sword where it has to be: the hand, the way the blade points and the way its edge looks, all in the world
(her left +x, ahead -y, up +z), before any `turn`."""
from states import *  # noqa: F401,F403
from states import AIR, BALL_, C, CLIP_OF, COIL, DNB, FALL, FLOOR, G, GH, HG, HILT, K, LEAP, N, PERCH, PULL, PUSH, RUN0, SEAT, SHOT, SITUP, SQ, STAND, STATES, TRIP, UPB, W, Z, across, breathe, raw, run, shiver, w, walk
from motion import mix
from moves import M as MOVES, impact

HIPS, LEGS = ('hip', 'lean', 'turn'), ('la', 'lf', 'lk', 'lt', 'lw', 'ra', 'rf', 'rk', 'rt', 'rw')
BACK, HEAD = ('sp', 'ch'), ('nk', 'hd', 'headw')
hand = lambda h: tuple(h + q for q in ('at', 'f', 'p', 'e', 'c', 'w', 'ext'))
LED = {'fair', 'breakerThrow', 'super1', 'breaker'}      # (moves whose own keys do it already, or that are all stillness)
GLANCES = {'bair', 'bthrow', 'dsmash', 'uthrow', 'breakerThrow', 'getupAttackDown', 'dspecial'}      # (moves she really looks away in)


def cut(k, at, blade, edge, two=0.0, **o):
    """The sword drawn. two: her left hand is on the grip as well (otherwise it stays on the sheath)."""
    b, e = A(*blade) / np.linalg.norm(blade), A(*edge)
    if abs(b[2]) < 0.45 and abs(e[2]) < 0.35:                                       # a level cut leans: its flat shows from the side, a line wouldn't
        edge = e - A(0, 0, 0.62) + b * (b[2] * 0.62)
    return across(k, at, blade, edge, two, **{**dict(Lsheath=0 if two else 1), **o})


def drawn(k, out, **o):
    """Still in the sheath, `out` of the way out of it (0.42 is all of it)."""
    return key(k, **{**HILT, **dict(sw=1, swr=90, Rout=out, swb=0), **o})


def beat(a, b, hips=0.8, back=0.55, head=0.6):
    """Between two poses with her hips most of the way there, her back half way, and the sword not started."""
    o = dict(mix(a, b, 0.12))
    for ks, q in ((HIPS + LEGS + ('tail', 'fan'), mix(a, b, hips)), (BACK, mix(a, b, back)), (HEAD, mix(a, b, head))):
        o.update({n: q[n] for n in ks})
    return o


def quick(keys):
    """The input shows at once: by the second frame her hand and back are most of the way into the wind-up, her legs only starting."""
    (f0, a, *_), (f1, b, *_) = keys[0], keys[1]
    if f1 - f0 < 3.5:
        return keys
    o = mix(a, b, 0.62)
    for ks, k in ((BACK + ('lean',), 0.82), (HEAD, 0.70), (hand('L') + hand('R') + ('Rhilt',), 0.80), (LEGS, 0.45)):
        q = mix(a, b, k)
        o.update({n: q[n] for n in ks})
    return [keys[0], (f0 + 2, o, 'out'), (f1, b, 'out')] + keys[2:]


def settle(keys):
    """She comes back in two: her body a little past the stance, her hands and head still on their way."""
    (f0, a, *_), (f1, b, *_) = keys[-2], keys[-1]
    if f1 - f0 < 7:
        return keys
    o = mix(a, b, 0.92)
    for ks, k in ((('hip', 'lean') + BACK, 1.12), (HEAD, 0.86), (hand('R'), 0.72), (LEGS, 1.0)):
        q = mix(a, b, k)
        o.update({n: q[n] for n in ks})
    o['turn'] = b['turn'].copy()
    return keys[:-1] + [(f0 + 0.56 * (f1 - f0), o, 'io'), (f1, b, 'io')]


def lead(keys, hit):
    """Into the blow from the ground up: where nothing is keyed between the wind-up and the hit, her hips get there first and the hand last."""
    for i in range(1, len(keys)):
        (f0, a, *_), (f1, b, *ease) = keys[i - 1], keys[i]
        if abs(f1 - hit) < 0.6 and f1 - f0 >= 2 and abs(np.asarray(a['turn'], float) - np.asarray(b['turn'], float)).max() < 100:
            return keys[:i] + [(f0 + 0.55 * (f1 - f0), beat(a, b), 'io'), (f1, b, *(ease or ['in']))] + keys[i + 1:]
    return keys


def mvs(move, name, keys, total=None, at=None, **kw):
    """Her eyes stay on whoever she's hitting, however far her body turns."""
    n = total or MOVES[move]['total']
    if move not in GLANCES and not move.startswith('taunt'):
        keys = [(q[0], key(q[1], hd=tuple(q[1]['hd'] * A(1, 0.3, 1))) if q[1]['headw'] == 1 else q[1], *q[2:]) for q in keys]
    hit = impact(MOVES[move]) if at is None else at
    if hit > 3:
        keys = quick(keys)
        if move not in LED and not move.startswith('taunt'):
            keys = lead(keys, hit)
    if not move.startswith('dair'):
        keys = settle(keys)
    C['Kurenai_' + name] = clip(n, keys, **kw)
    CLIP_OF[move] = ('Kurenai_' + name, round(hit / n, 4))


# --- how she stands behind a blow ------------------------------------------------------------------------------------------------------
SINK = dict(hip=(0.006, 0.030, -0.080), la=(0.130, 0.130, Z), lf=(0, 48, 0), ra=(0.108, -0.130, Z), rf=(0, 2, 0))
STEP = dict(hip=(0.000, -0.045, -0.105), la=(0.125, 0.190, Z + 0.016), lf=(14, 46, 0), lt=-14, lk=(0.6, -1, 0), ra=(0.100, -0.215, Z), rf=(0, 2, 0), rk=(0.3, -1, 0))
LUNGE = dict(hip=(0.000, -0.105, -0.165), la=(0.125, 0.255, Z + 0.036), lf=(28, 44, 0), lt=-28, lk=(0.5, -1, 0), ra=(0.095, -0.300, Z), rf=(0, 0, 0), rk=(0.3, -1, 0))
LOW = dict(hip=(0, 0.045, -0.262), la=(0.120, 0.190, Z + 0.050), lf=(46, 34, 0), lt=-44, lk=(0.7, -1, 0.1), ra=(0.120, -0.130, Z), rf=(0, 6, 0), rk=(0.45, -1, 0.3))
UPR = lambda **k: N(**{**dict(Rhilt=0), **k})
# the end of every string: the back of the blade finds the sheath's mouth, slides home, and clicks
def home(f0, f1, f2, end=None, **o):
    b = {**dict(hip=(0.012, 0.036, -0.062), lean=(4, 34, -2), hd=(9, -4, 5)), **o}
    return [(f0, drawn(N(**b), 0.30), 'io'), (f1, drawn(N(**b), 0.05), 'io'), (f1 + 1.2, drawn(N(**{**b, 'hip': A(*b['hip']) + A(0, 0, -0.008)}), 0.0), 'in'), (f2, end or N(Rhilt=0.35))]


# =====================================================================================================================
# Jabs, dash attack, tilts
# =====================================================================================================================
J1a = drawn(N(**SINK, lean=(8, 46, 0), sp=(5, 6, 0), ch=(4, 6, 0)), 0.10)
J1b = drawn(N(**SINK, lean=(9, 44, 0), sp=(5, 5, 0), ch=(4, 4, 0)), 0.36)
J1 = cut(N(**STEP, lean=(8, 12, 0), sp=(4, -6, 0), ch=(2, -8, 0), tail=(4, 14)), (-0.110, -0.430, 0.630), (0.04, -1, 0.02), (-1, 0, 0))
J1e = cut(N(**STEP, lean=(5, -2, 0), sp=(2, -8, 0), ch=(-2, -12, 0), tail=(6, 26)), (-0.390, -0.210, 0.690), (-0.93, 0.10, 0.30), (0.1, 0.98, 0.1))
mvs('jab1', 'Jab1', [(0, J1a), (2, J1b, 'out'), (3, cut(N(**STEP, lean=(8, 26, 0), ch=(3, 0, 0)), (0.030, -0.370, 0.610), (0.80, -0.60, 0.05), (-0.60, -0.80, 0)), 'lin'), (4, J1, 'lin'),
                     (5.5, cut(N(**STEP, lean=(6, 2, 0), sp=(3, -8, 0), ch=(0, -11, 0)), (-0.300, -0.350, 0.660), (-0.70, -0.70, 0.12), (-0.7, 0.7, 0)), 'lin'), (8, J1e, 'out'), (12, key(J1e, hip=(0, -0.038, -0.110)))] + home(16, 18.4, 20))
J2a = cut(N(**STEP, lean=(8, -8, 4), sp=(4, -8, 0), ch=(4, -12, 0), tail=(6, 24)), (-0.330, -0.130, 0.440), (-0.70, 0.05, -0.70), (0.4, -0.8, -0.5))
J2 = cut(N(**STEP, lean=(6, 22, -3), sp=(0, 6, 0), ch=(-3, 8, 0), tail=(4, -10)), (-0.060, -0.435, 0.690), (-0.08, -0.93, 0.36), (0.85, 0.10, 0.52))
J2e = cut(N(**STEP, lean=(0, 44, -6), sp=(-4, 8, 0), ch=(-8, 10, 0), hd=(4, -8, 6), tail=(4, -24)), (0.170, -0.260, 0.920), (0.66, 0.10, 0.74), (0.30, 0.90, -0.30), elbow=(-0.7, -0.5, 0.3))
mvs('jab2', 'Jab2', [(0, J2a), (3, key(J2a, lean=(10, -14, 5), hip=(0, -0.030, -0.120)), 'out'), (4, beat(J2a, J2), 'lin'), (5, J2, 'lin'), (6.5, cut(N(**STEP, lean=(2, 36, -5), ch=(-6, 10, 0)), (0.090, -0.370, 0.850), (0.36, -0.55, 0.75), (0.6, 0.6, 0.3)), 'lin'), (9, J2e, 'out'), (13, key(J2e, hip=(0, -0.038, -0.108)))] + home(17.5, 20, 22))
TAILS_ = dict(tail=(-16, 0), fan=0.62)
J3t = cut(N(hip=(0, 0.02, -0.110), lean=(14, 20, 0), sp=(6, 0, 0), headw=0, nk=(0, 30, 0), hd=(6, 40, 0), la=(0.095, 0.060, Z), ra=(0.095, -0.080, Z), **TAILS_), (-0.300, -0.060, 0.520), (-0.80, 0.55, -0.15), (-0.5, -0.8, 0))
J3a = cut(N(**STEP, lean=(8, -30, 4), sp=(4, -12, 0), ch=(2, -16, 0), tail=(6, 40), fan=1.1), (-0.330, 0.120, 0.660), (-0.45, 0.88, 0.10), (-0.88, -0.45, 0))
J3 = cut(N(**LUNGE, lean=(12, 24, -4), sp=(4, 4, 0), ch=(2, 8, 0), tail=(2, -6), fan=1.2), (-0.050, -0.540, 0.590), (-0.06, -1, 0.00), (1, 0, 0))
J3e = cut(N(**LUNGE, lean=(10, 58, -6), sp=(4, 10, 0), ch=(2, 14, 0), hd=(4, -8, 5), tail=(4, -34), fan=1.3), (0.270, -0.230, 0.640), (0.72, 0.66, 0.10), (-0.66, 0.72, 0), elbow=(-0.5, -0.6, 0.5))
T = lambda k, y: key(k, turn=(0, y, 0))
mvs('jab3', 'Jab3', [(0, key(J2e, lean=(4, 50, -4), hip=(0, 0, -0.090))), (3.5, T(J3t, 80), 'in'), (7, T(J3t, 176), 'lin'), (9, T(key(J3t, fan=1.0, tail=(-10, -16)), 226), 'lin'), (13, T(J3a, 338), 'out'), (15, T(beat(J3a, J3), 360), 'in'), (16, T(J3, 360), 'lin'),
                     (17.5, T(cut(N(**LUNGE, lean=(11, 44, -5), ch=(2, 12, 0)), (0.140, -0.430, 0.610), (0.62, -0.78, 0.04), (0.78, 0.62, 0)), 360), 'lin'), (20, T(J3e, 360), 'out'), (29, T(key(J3e, hip=(0, -0.092, -0.172)), 360))]
    + [(f, T(k, 360), *e) for f, k, *e in home(34, 37.5, 46)])
# dash attack: she goes under and through, and the sword is out when she's past
DA0 = drawn(key(RUN0, **LOW, lean=(46, 34, 0), sp=(8, 0, 0), nk=(-30, -10, 0), hd=(4, -8, 0), tail=(-20, 0), fan=0.6), 0.04)
DLOW = dict(LUNGE, hip=(0, -0.060, -0.232), la=(0.120, 0.310, Z + 0.050), lf=(46, 30, 0), lt=-44)
DA = cut(N(**DLOW, lean=(34, 14, 0), sp=(8, -4, 0), ch=(2, -6, 0), nk=(-24, 0, 0), tail=(-26, 10), fan=0.7), (-0.130, -0.500, 0.420), (0.05, -1, 0.02), (-1, 0, 0))
DAe = cut(N(**DLOW, lean=(24, -26, 4), sp=(6, -12, 0), ch=(-2, -18, 0), nk=(-18, 20, 0), tail=(-14, 30), fan=0.9), (-0.370, 0.080, 0.560), (-0.42, 0.90, 0.16), (0.9, 0.42, 0))
mvs('dashAttack', 'DashAttack', [(0, DA0), (6, drawn(DA0, 0.30, hip=(0, 0.030, -0.250), lean=(48, 46, 0)), 'out'), (8.6, cut(N(**DLOW, lean=(38, 32, 0), nk=(-26, 0, 0), tail=(-30, 0), fan=0.6), (0.060, -0.400, 0.400), (0.85, -0.52, 0), (-0.52, -0.85, 0)), 'in'), (10, DA, 'lin'),
                                 (12, cut(N(**DLOW, lean=(28, -10, 2), ch=(0, -12, 0), nk=(-20, 0, 0), tail=(-20, 20)), (-0.350, -0.330, 0.470), (-0.78, -0.62, 0.08), (-0.62, 0.78, 0)), 'lin'), (15, DAe, 'out'), (28, key(DAe, hip=(0, -0.040, -0.220), lean=(20, -26, 4)))] + home(33, 36.5, 44))
# forward tilt: one straight line, right to left, as long as she can make it
FT0 = drawn(N(**SINK, lean=(6, 36, 0)), 0.12)
FTa = cut(N(hip=(0.010, 0.070, -0.100), lean=(2, -26, 4), sp=(0, -10, 0), ch=(-2, -14, 0), nk=(0, 16, 0), la=(0.130, 0.140, Z), lf=(0, 50, 0), ra=(0.100, -0.120, Z + 0.020), rf=(-10, 0, 0), tail=(8, 30)), (-0.330, 0.110, 0.720), (-0.30, 0.90, 0.30), (-0.95, -0.30, 0), elbow=(-1, 0.2, 0.1))
FT = cut(N(**{**LUNGE, 'hip': A(0, -0.140, -0.180), 'ra': A(0.090, -0.340, Z)}, lean=(20, 34, -4), sp=(6, 6, 0), ch=(4, 10, 0), nk=(-14, 0, 0), tail=(-8, -8), fan=0.8), (0.000, -0.620, 0.570), (0.02, -1, 0.00), (1, 0, 0))
FTe = cut(N(**{**LUNGE, 'hip': A(0, -0.130, -0.176), 'ra': A(0.090, -0.340, Z)}, lean=(17, 48, -5), sp=(5, 8, 0), ch=(4, 12, 0), nk=(-12, 0, 0), tail=(0, -24), fan=1.0), (0.190, -0.500, 0.590), (0.70, -0.70, 0.06), (0.7, 0.7, 0), elbow=(-0.6, -0.3, 0.6))
mvs('ftilt', 'ForwardTilt', [(0, FT0), (2.5, drawn(N(**SINK, lean=(4, 24, 0)), 0.38), 'out'), (6, FTa, 'out'), (8, beat(FTa, FT, 0.85, 0.6), 'in'), (9, FT, 'lin'), (12, FTe, 'out'), (20, key(FTe, hip=(0, -0.118, -0.170)))] + home(26, 29.4, 34))
UTa = cut(N(hip=(0, 0.020, -0.190), lean=(26, 34, 0), sp=(8, 4, 0), nk=(-16, 0, 0), la=(0.125, 0.130, Z), ra=(0.115, -0.130, Z), tail=(12, 0)), (0.060, -0.330, 0.360), (0.55, -0.45, -0.70), (-0.3, -0.85, 0.35))
UT = cut(N(**STEP, lean=(8, 16, 0), sp=(0, -4, 0), ch=(-4, -6, 0), tail=(-10, 8)), (-0.080, -0.480, 0.500), (0.0, -0.93, -0.36), (0, -0.36, 0.93))
UTe = cut(N(hip=(0, 0.000, 0.022), lean=(-10, 6, 0), sp=(-8, -4, 0), ch=(-10, -6, 0), nk=(2, 0, 0), hd=(-22, 0, 0), la=(0.105, 0.080, Z + 0.036), lf=(34, 34, 0), lt=-30, ra=(0.100, -0.095, Z + 0.030), rf=(30, 2, 0), rt=-28, tail=(-34, 6), fan=0.8), (-0.140, -0.020, 1.020), (0.05, 0.36, 0.93), (0, 0.93, -0.36), elbow=(-0.9, -0.3, 0.2))
mvs('utilt', 'UpTilt', [(0, drawn(N(**SINK, lean=(14, 44, 0)), 0.16)), (3, drawn(N(hip=(0, 0.020, -0.170), lean=(24, 44, 0), nk=(-14, 0, 0)), 0.40), 'out'), (4.6, UTa, 'lin'), (6, UT, 'lin'), (7, cut(N(**STEP, lean=(2, 12, 0), ch=(-6, -6, 0)), (-0.100, -0.470, 0.700), (0, -0.96, 0.28), (0, 0.28, 0.96)), 'lin'),
                        (8, cut(mix(UT, UTe, 0.7), (-0.120, -0.310, 0.930), (0, -0.50, 0.87), (0, 0.87, 0.5), elbow=(-0.9, 0, 0)), 'lin'), (10.5, UTe, 'out'), (17, key(UTe, hip=(0, 0.006, 0.004)))] + home(23.5, 27, 32))
DTa = drawn(N(**LOW, lean=(40, 46, 0), sp=(10, 4, 0), nk=(-24, 0, 0), tail=(-14, 0)), 0.36)
DT = cut(N(**LOW, lean=(44, 14, 0), sp=(12, -4, 0), ch=(8, -8, 0), nk=(-34, 0, 0), tail=(-10, 10)), (-0.110, -0.450, 0.205), (0.05, -1, -0.10), (-1, 0, 0))
DTe = cut(N(**LOW, lean=(38, -10, 4), sp=(10, -8, 0), ch=(4, -14, 0), nk=(-30, 10, 0), tail=(-4, 26)), (-0.400, -0.180, 0.280), (-0.94, 0.20, -0.02), (0.2, 0.94, 0))
mvs('lowCut', 'DownTilt', [(0, drawn(K, 0.10)), (4, DTa, 'out'), (5.8, cut(N(**LOW, lean=(44, 32, 0), sp=(12, 2, 0), ch=(8, 0, 0), nk=(-32, 0, 0)), (0.060, -0.390, 0.220), (0.80, -0.60, -0.05), (-0.6, -0.8, 0)), 'lin'), (7, DT, 'lin'), (8.6, cut(mix(DT, DTe, 0.6), (-0.320, -0.370, 0.235), (-0.70, -0.70, -0.04), (-0.7, 0.7, 0)), 'lin'), (11, DTe, 'out'), (16, key(DTe, hip=(0, 0.050, -0.256)))]
    + [(20, drawn(K, 0.28)), (23, drawn(K, 0.0), 'in'), (26, K)])

# =====================================================================================================================
# Smashes
# =====================================================================================================================
FSa = drawn(N(hip=(0.022, 0.095, -0.150), lean=(14, 60, -4), sp=(8, 8, 0), ch=(6, 8, 0), nk=(-6, -20, 0), hd=(8, -8, 6), la=(0.135, 0.175, Z), lf=(0, 58, 0), lk=(0.9, -1, 0), ra=(0.110, -0.190, Z), rf=(0, 2, 0), tail=(14, -10), fan=1.25, saya=(-6, 0)), 0.10)
FSb = drawn(FSa, 0.34, hip=(0.024, 0.110, -0.172), lean=(18, 66, -5), tail=(20, -16), fan=1.4)
FS = cut(N(**{**LUNGE, 'hip': A(0, -0.120, -0.190), 'ra': A(0.095, -0.330, Z), 'la': A(0.125, 0.290, Z + 0.050), 'lf': A(40, 40, 0), 'lt': -38}, lean=(28, 4, 0), sp=(9, -8, 0), ch=(6, -12, 0), nk=(-20, 0, 0), tail=(-14, 26), fan=0.8), (-0.140, -0.600, 0.600), (0.04, -1, 0.05), (-1, 0, 0))
FSe = cut(N(**{**LUNGE, 'hip': A(0, -0.110, -0.186), 'ra': A(0.095, -0.330, Z), 'la': A(0.125, 0.290, Z + 0.050), 'lf': A(40, 40, 0), 'lt': -38}, lean=(8, -34, 4), sp=(2, -14, 0), ch=(-6, -20, 0), nk=(-4, 26, 0), hd=(5, -4, 4), tail=(4, 46), fan=1.3), (-0.340, 0.090, 0.800), (-0.34, 0.80, 0.50), (0.9, 0.36, 0), elbow=(-1, -0.2, 0))
mvs('fsmash', 'ForwardSmash', [(0, N(**SINK, **{k: v for k, v in HILT.items()}, lean=(6, 42, 0))), (10, FSa, 'out'), (17, FSb, 'io'), (19.4, beat(FSb, FS, 0.8, 0.5), 'in'), (20.2, cut(mix(FSb, FS, 0.85), (0.060, -0.470, 0.590), (0.84, -0.54, 0.04), (-0.54, -0.84, 0)), 'lin'), (21, FS, 'lin'),
                                (22.5, cut(mix(FS, FSe, 0.6), (-0.370, -0.420, 0.660), (-0.80, -0.58, 0.16), (-0.58, 0.8, 0)), 'lin'), (26, FSe, 'out3'), (40, key(FSe, hip=(0, -0.090, -0.176), Rat=(0.336, 0.080, 0.785)))] + home(46, 51, 60), live=shiver(9, 11, 0.8))
USa = drawn(N(hip=(0, 0.060, -0.215), lean=(30, 40, 0), sp=(10, 4, 0), ch=(4, 0, 0), nk=(-22, 0, 0), hd=(-4, 0, 0), la=(0.130, 0.115, Z), ra=(0.120, -0.110, Z), tail=(-24, 0), fan=0.7), 0.16)
USb = cut(key(USa, hip=(0, 0.050, -0.235), lean=(28, 10, 0)), (-0.120, -0.240, 0.420), (0.05, -0.25, 0.97), (0, -0.97, -0.25), 1)
US = cut(N(hip=(0, -0.006, 0.034), lean=(-4, 6, 0), sp=(-6, 0, 0), ch=(-10, 0, 0), nk=(0, 0, 0), hd=(-32, 0, 0), la=(0.095, 0.060, Z + 0.044), lf=(42, 26, 0), lt=-38, ra=(0.090, -0.075, Z + 0.040), rf=(40, 4, 0), rt=-36, tail=(30, 0), fan=1.6), (-0.030, -0.130, 1.030), (0.0, -0.06, 1), (0, -1, -0.06), 1, elbow=(-0.9, -0.4, 0))
mvs('usmash', 'UpSmash', [(0, N(**SINK, **HILT)), (7, USa, 'out'), (10, USb, 'lin'), (12, US, 'hit'), (15, key(US, hip=(0, -0.004, 0.026), tail=(22, 0), fan=1.75)), (24, key(US, hip=(0, 0.004, -0.006), tail=(34, 0), fan=1.5)), (27, key(US, hip=(0, -0.006, 0.036), tail=(10, 0), fan=2.0), 'in'), (36, key(US, hip=(0, 0.010, -0.030), hd=(-20, 0, 0), tail=(4, 0), fan=1.6))] + home(43, 47.5, 54), live=shiver(12, 27, 0.7))
DSa = drawn(N(hip=(0, 0.030, -0.180), lean=(24, 54, 0), sp=(8, 6, 0), nk=(-16, 0, 0), la=(0.140, 0.140, Z), ra=(0.130, -0.140, Z), tail=(4, -10)), 0.30)
WIDE = dict(la=(0.150, 0.190, Z), lf=(0, 60, 0), lk=(0.8, -1, 0), ra=(0.130, -0.210, Z), rf=(0, 2, 0), rk=(0.4, -1, 0))
DS1 = cut(N(hip=(0, -0.040, -0.215), lean=(26, 12, 0), sp=(8, -6, 0), ch=(4, -8, 0), nk=(-22, 0, 0), **WIDE, tail=(2, 14), fan=1.1), (-0.120, -0.490, 0.320), (0.04, -1, -0.05), (-1, 0, 0))
DS2 = cut(N(hip=(-0.010, 0.050, -0.215), lean=(14, -66, 6), sp=(4, -20, 0), ch=(0, -26, 0), nk=(-6, -20, 0), hd=(8, -128, 0), headw=0.9, **WIDE, tail=(0, 60), fan=1.0), (-0.130, 0.470, 0.340), (-0.04, 1, -0.05), (1, 0, 0), elbow=(-0.8, -0.4, 0.4))
DS2e = cut(N(hip=(-0.010, 0.056, -0.205), lean=(10, -84, 6), sp=(2, -24, 0), ch=(-4, -30, 0), nk=(-6, -20, 0), hd=(6, -132, 0), headw=0.9, **WIDE, tail=(4, 70), fan=1.2), (0.130, 0.440, 0.420), (0.76, 0.64, 0.08), (0.64, -0.76, 0), elbow=(-0.3, -0.6, 0.7))
mvs('dsmash', 'DownSmash', [(0, N(**SINK, **HILT)), (6, DSa, 'out'), (8.6, cut(mix(DSa, DS1, 0.7), (0.080, -0.400, 0.330), (0.82, -0.56, 0), (-0.56, -0.82, 0)), 'in'), (10, DS1, 'lin'), (12, cut(mix(DS1, DS2, 0.25), (-0.370, -0.310, 0.360), (-0.84, -0.54, 0), (-0.54, 0.84, 0)), 'lin'), (14.5, cut(mix(DS1, DS2, 0.55), (-0.430, -0.020, 0.420), (-0.95, 0.30, 0.05), (0.3, 0.95, 0)), 'out'),
                            (17, cut(mix(DS1, DS2, 0.92), (-0.330, 0.330, 0.370), (-0.62, 0.78, 0), (0.78, 0.62, 0)), 'in'), (18, DS2, 'lin'), (21, DS2e, 'out'), (33, key(DS2e, hip=(-0.008, 0.050, -0.190)))] + home(39.5, 44, 52))

# =====================================================================================================================
# In the air
# =====================================================================================================================
A_ = lambda **k: key(AIR, **k)
NAp = cut(A_(lean=(2, 10, 0), sp=(-4, -4, 0), ch=(-6, -8, 0), nk=(2, 0, 0), headw=0, hd=(0, 10, 0), la=(0.070, 0.090, 0.150), lf=(64, 10, 0), ra=(0.075, -0.120, 0.330), rf=(40, 4, 0), tail=(6, 0), fan=1.75), (-0.420, -0.060, 0.700), (-0.99, -0.05, 0.05), (0.0, 1, 0), L=('balance', (0.330, 0.000, 0.720)), Lsheath=0)
mvs('nair', 'NeutralAir', [(0, drawn(A_(lean=(8, 40, 0)), 0.14)), (3.5, drawn(A_(lean=(10, 58, 0), headw=0.3), 0.38), 'out'), (6, T(NAp, -60), 'in'), (12, T(NAp, -300), 'lin'), (18, T(NAp, -500), 'lin'), (24, T(key(NAp, fan=1.6), -640), 'out'), (31, T(key(NAp, tail=(20, 0), hip=(0, 0, 0.010)), -712), 'out')]
    + [(36, T(drawn(A_(headw=0.4), 0.28), -720)), (39, T(drawn(A_(headw=0.8), 0), -720), 'in'), (44, T(A_(), -720))], air=True)
FAa = cut(A_(lean=(-16, 0, 4), sp=(-8, -8, 0), ch=(-12, -12, 0), nk=(4, 0, 0), hd=(8, 0, 0), la=(0.100, 0.130, 0.230), lf=(66, 12, 0), ra=(0.095, 0.020, 0.200), rf=(56, 6, 0), tail=(26, 14), fan=1.2), (-0.200, 0.040, 1.000), (-0.35, 0.80, 0.50), (-0.2, -0.4, 0.85), 1, elbow=(-1, -0.4, 0.2))
FA1 = cut(A_(lean=(8, 18, -2), sp=(4, 2, 0), ch=(4, 2, 0), la=(0.100, -0.040, 0.300), lf=(30, 12, 0), ra=(0.095, -0.120, 0.300), rf=(20, 6, 0), tail=(-6, 0)), (-0.110, -0.350, 0.980), (-0.12, -0.62, 0.78), (0.1, -0.78, -0.62), 1, elbow=(-1, -0.2, 0))
FA = cut(A_(lean=(24, 30, -6), sp=(10, 6, 0), ch=(8, 8, 0), nk=(-14, 0, 0), la=(0.105, 0.060, 0.310), lf=(50, 12, 0), ra=(0.095, -0.150, 0.330), rf=(20, 6, 0), tail=(-20, -10), fan=0.9), (-0.030, -0.500, 0.680), (0.05, -1, -0.06), (0.35, 0, -0.95), 1)
FAe = cut(A_(lean=(38, 48, -10), sp=(14, 8, 0), ch=(10, 10, 0), nk=(-26, 0, 0), la=(0.110, 0.130, 0.290), lf=(66, 12, 0), ra=(0.095, -0.100, 0.330), rf=(34, 6, 0), tail=(-24, -26), fan=1.1), (0.130, -0.270, 0.350), (0.46, -0.05, -0.88), (0.3, 0.92, 0.1), 1)
mvs('fair', 'ForwardAir', [(0, drawn(A_(lean=(6, 36, 0)), 0.14)), (3.5, drawn(A_(lean=(0, 26, 0)), 0.38), 'out'), (8, FAa, 'out'), (10, beat(FAa, FA, 0.6, 0.5), 'in'), (11, FA1, 'lin'), (12, FA, 'lin'), (14, cut(mix(FA, FAe, 0.7), (0.060, -0.410, 0.470), (0.24, -0.62, -0.75), (0.3, 0.75, -0.6), 1), 'lin'), (17, FAe, 'out'), (26, key(FAe, lean=(32, 46, -8)))]
    + [(32, drawn(A_(), 0.28)), (35.5, drawn(A_(), 0), 'in'), (41, A_())], air=True)
BAa = A_(**HILT, hip=(0, 0, 0.0), lean=(4, 52, 0), sp=(16, 6, 0), ch=(10, 6, 0), nk=(0, 30, 0), hd=(6, 74, 0), headw=0.7, la=(0.090, -0.140, 0.330), lf=(20, 8, 0), ra=(0.090, -0.110, 0.300), rf=(24, 6, 0), tail=(34, 0), fan=0.55, tbend=(16, 0))
BA = A_(**HILT, hip=(0, -0.030, 0.010), lean=(34, 44, 0), sp=(-10, 14, 0), ch=(-14, 18, 0), nk=(-10, 40, 0), hd=(2, 128, 0), headw=0.7, la=(0.095, 0.150, 0.210), lf=(76, 10, 0), ra=(0.085, -0.090, 0.320), rf=(30, 4, 0), tail=(-52, -8), fan=0.40, tbend=(-2, 0))
mvs('bair', 'BackAir', [(0, A_(Rhilt=0.6, lean=(6, 44, 0))), (6, BAa, 'out'), (8, key(BA, tail=(-10, -4), tbend=(6, 0)), 'in'), (9, BA, 'lin'), (12, key(BA, fan=1.05, tail=(-50, -10), lean=(38, 44, 0)), 'out'), (18, key(BA, fan=1.0, tail=(-34, -8))), (28, A_(Rhilt=0.5, lean=(12, 34, 0))), (37, A_())], air=True)
UAa = cut(A_(lean=(18, 34, 0), sp=(8, 0, 0), nk=(-10, 0, 0), hd=(-14, 0, 0), la=(0.095, -0.060, 0.320), lf=(24, 10, 0), ra=(0.090, -0.110, 0.330), rf=(20, 6, 0), tail=(-10, 0)), (0.040, -0.370, 0.560), (0.40, -0.85, -0.10), (0, -0.1, 1))
UA1 = cut(A_(lean=(4, 16, 0), sp=(-2, -4, 0), ch=(-6, -6, 0), hd=(-26, 0, 0), la=(0.095, 0.020, 0.260), lf=(40, 10, 0), ra=(0.090, -0.100, 0.330), rf=(24, 6, 0), tail=(-24, 4)), (-0.100, -0.430, 0.900), (0, -0.88, 0.48), (0, 0.48, 0.88), elbow=(-0.9, 0, -0.3))
UA = cut(A_(lean=(-10, 8, 0), sp=(-8, -6, 0), ch=(-12, -8, 0), hd=(-36, 0, 0), la=(0.090, 0.090, 0.190), lf=(62, 10, 0), ra=(0.085, -0.040, 0.300), rf=(40, 6, 0), tail=(-40, 6), fan=0.8), (-0.120, -0.150, 1.060), (0, -0.20, 0.98), (0, 0.98, 0.2), elbow=(-0.9, -0.4, 0))
UAe = cut(A_(lean=(-24, 0, 0), sp=(-12, -8, 0), ch=(-14, -12, 0), hd=(-40, 0, 0), la=(0.090, 0.060, 0.170), lf=(66, 10, 0), ra=(0.085, -0.100, 0.330), rf=(36, 6, 0), tail=(-46, 10), fan=1.1), (-0.200, 0.190, 0.960), (-0.10, 0.96, 0.22), (0, 0.22, -0.96), elbow=(-1, -0.3, 0.3))
mvs('uair', 'UpAir', [(0, drawn(A_(lean=(12, 42, 0)), 0.16)), (3, drawn(A_(lean=(18, 44, 0), nk=(-10, 0, 0)), 0.40), 'out'), (5, UAa, 'lin'), (7, UA1, 'lin'), (8.4, UA, 'lin'), (10, cut(mix(UA, UAe, 0.6), (-0.150, 0.060, 1.040), (-0.03, 0.55, 0.83), (0, 0.83, -0.55), elbow=(-0.9, -0.4, 0.2)), 'lin'), (12.5, UAe, 'out'), (20, key(UAe, lean=(-18, 4, 0)))]
    + [(26, drawn(A_(), 0.28)), (29.5, drawn(A_(), 0), 'in'), (35, A_())], air=True)
DOWN = lambda k, at, **o: cut(k, at, (0, 0.02, 1), (0, -1, 0), 1, **{**dict(rev=1), **o})                             # (point down, out of the little finger's side)
DAa = DOWN(A_(lean=(-8, 12, 0), sp=(-8, 0, 0), ch=(-14, 0, 0), nk=(8, 0, 0), hd=(26, 0, 0), la=(0.095, 0.120, 0.260), lf=(66, 12, 0), ra=(0.090, 0.090, 0.240), rf=(66, 8, 0), tail=(20, 0), fan=1.2), (-0.050, -0.200, 1.010), elbow=(-1, -0.2, 0))
DAh = DOWN(A_(hip=(0, 0.02, 0.030), lean=(34, 8, 0), sp=(18, 0, 0), ch=(14, 0, 0), nk=(-10, 0, 0), hd=(40, 0, 0), la=(0.135, 0.080, 0.330), lf=(50, 20, 0), lk=(0.9, -1, 0), ra=(0.130, 0.040, 0.350), rf=(46, 18, 0), rk=(0.9, -1, 0), tail=(34, 0), fan=0.75), (-0.040, -0.190, 0.330), elbow=(-1, 0.3, 0.2))
mvs('dair', 'DownAir', [(0, drawn(A_(lean=(6, 34, 0)), 0.14)), (4, drawn(A_(lean=(-2, 24, 0)), 0.40), 'out'), (8.5, DAa, 'out'), (11.5, key(DAa, hip=(0, 0, 0.016), Rat=(0.050, -0.190, 1.035))), (14, DAh, 'in'), (16, key(DAh, hip=(0, 0.02, 0.018)), 'out'), (28, key(DAh, tail=(48, 0), fan=1.0)), (36, DOWN(A_(lean=(14, 20, 0)), (-0.080, -0.280, 0.520))), (41, drawn(A_(), 0.26)), (45, drawn(A_(), 0), 'in'), (50, A_())], air=True, live=shiver(14, 26, 0.6))

# =====================================================================================================================
# Holding on and letting go. Her left hand takes them; the tails do the lifting
# =====================================================================================================================
REACH = lambda y, z, **o: dict(Lsheath=0, L=('claw', (0.050, y, z), dict(c=o.pop('c', 0.10), w=1.0)), **o)
GRa = N(**{**SINK, 'hip': A(0.006, 0.050, -0.090)}, lean=(4, 40, 0), Lsheath=0, L=('claw', (0.180, 0.060, 0.620), dict(c=0.4)), R=('soft', (0.230, -0.060, 0.500)))
LS = dict(la=(0.100, -0.230, Z), lf=(0, 2, 0), lk=(0.3, -1, 0), ra=(0.125, 0.190, Z + 0.016), rf=(14, 40, 0), rt=-14, rk=(0.6, -1, 0))
GR = N(hip=(0, -0.050, -0.110), lean=(14, -30, 0), sp=(6, -8, 0), ch=(4, -12, 0), nk=(-10, 10, 0), **LS, **REACH(-0.500, 0.660), R=('soft', (0.230, 0.080, 0.500)), tail=(2, 14))
SNAP = key(GR, hip=(0, -0.044, -0.104), Lc=0.85)
mvs('grab', 'Grab', [(0, GRa), (4, key(GRa, lean=(6, 44, 0)), 'out'), (7, GR, 'in'), (9.5, SNAP, 'out'), (17, key(SNAP, Lat=(0.060, -0.440, 0.660), hip=(0, -0.030, -0.100))), (35, G)])
DG0 = key(RUN0, Rhilt=0, Lsheath=0, hip=(0, 0.03, -0.12), lean=(40, 24, 0), R=('soft', (0.230, 0.050, 0.500)), L=('claw', (0.190, 0.080, 0.600), dict(c=0.4)))
DG = key(GR, hip=(0, -0.110, -0.175), lean=(30, -30, 0), nk=(-20, 8, 0), la=(0.095, -0.320, Z), ra=(0.125, 0.260, Z + 0.040), rf=(30, 36, 0), rt=-30, Lat=(0.050, -0.600, 0.600), tail=(-18, 10), fan=0.7)
mvs('dashGrab', 'DashGrab', [(0, DG0), (6, key(DG0, lean=(42, 40, 0), **LS), 'out'), (10, DG, 'in'), (13, key(DG, Lc=0.85, hip=(0, -0.100, -0.170)), 'out'), (24, key(DG, Lc=0.85, hip=(0, -0.050, -0.130), lean=(18, -24, 0), nk=(-10, 8, 0), Lat=(0.060, -0.470, 0.640))), (43, G)])
mvs('pivotGrab', 'PivotGrab', [(0, key(GRa, turn=(0, -170, 0), headw=0.3)), (5, key(GRa, turn=(0, -70, 0), headw=0.3, tail=(10, -40), fan=1.2), 'out'), (9, key(GR, Lat=(0.050, -0.540, 0.660), hip=(0, -0.070, -0.120), tail=(4, 30)), 'in'), (11.5, key(SNAP, Lat=(0.050, -0.530, 0.660)), 'out'), (20, key(SNAP, Lat=(0.060, -0.440, 0.660))), (38, G)])
PUa = key(GH, lean=(0, -38, 0), ch=(0, -14, 0), R=('punch', (0.200, 0.110, 0.700), dict(w=1.0)))
PU = key(GH, hip=(0, -0.020, -0.080), lean=(12, 14, 0), sp=(4, 4, 0), ch=(4, 8, 0), Lat=(0.090, -0.300, 0.680), R=('punch', (0.040, -0.440, 0.790), dict(w=1.0)), tail=(0, -10))
mvs('pummel', 'Pummel', [(0, PUa), (3, key(PUa, lean=(-2, -42, 0)), 'out'), (5, PU, 'in'), (8, key(PU, hip=(0, -0.014, -0.076))), (15, GH)])
SHOVE = N(hip=(0, -0.060, -0.110), lean=(18, 0, 0), sp=(6, 0, 0), ch=(4, 0, 0), nk=(-12, 0, 0), **LS, Lsheath=0, L=('up', (0.080, -0.460, 0.660), dict(f=(0.1, -0.3, 0.95), p=(0, -1, -0.2), c=0.1, w=1.0)), R=('up', (0.080, -0.440, 0.640), dict(f=(0.1, -0.3, 0.95), p=(0, -1, -0.2), c=0.1, w=1.0)), tail=(-10, 0))
mvs('fthrow', 'ForwardThrow', [(0, GH), (3.5, key(SHOVE, hip=(0, 0.040, -0.090), lean=(4, 0, 0), Lat=(0.080, -0.280, 0.660), Rat=(0.080, -0.260, 0.640)), 'out'), (6.5, SHOVE, 'in'), (12, FSa, 'io'), (16, key(FSb, hip=(0.020, 0.080, -0.150)), 'out'), (18, cut(mix(FSb, FS, 0.8), (0.060, -0.450, 0.590), (0.84, -0.54, 0.04), (-0.54, -0.84, 0)), 'in'), (19.4, FS, 'lin'),
                               (21, cut(mix(FS, FSe, 0.6), (-0.370, -0.420, 0.660), (-0.80, -0.58, 0.16), (-0.58, 0.8, 0)), 'lin'), (24, FSe, 'out3'), (32, key(FSe, hip=(0, -0.090, -0.176)))] + home(36, 39.4, 46))
OVER = dict(tail=(58, 0), tbend=(20, 0), fan=0.42)                                        # up over her shoulders and down in front, all together
BT1 = key(GH, hip=(0, 0.020, -0.120), lean=(14, -10, 0), nk=(-8, 0, 0), **OVER)
BT2 = N(hip=(0, 0.070, -0.090), lean=(-16, 10, 0), sp=(-8, 0, 0), ch=(-10, 0, 0), nk=(4, 0, 0), hd=(-14, 0, 0), Lsheath=0, L=('balance', (0.300, -0.090, 0.760)), R=('balance', (0.300, -0.090, 0.740)), la=(0.130, 0.120, Z), ra=(0.120, -0.120, Z), tail=(30, 0), tbend=(6, 0), fan=0.5)
BT = N(hip=(0, -0.040, -0.130), lean=(34, 26, 0), sp=(10, 0, 0), ch=(4, 6, 0), nk=(-16, 30, 0), hd=(6, 120, 0), headw=0.6, Lsheath=0, L=('balance', (0.300, 0.020, 0.640)), R=('balance', (0.290, -0.140, 0.560)), la=(0.120, 0.130, Z), ra=(0.115, -0.170, Z), tail=(-40, -10), fan=0.7)
mvs('bthrow', 'BackThrow', [(0, GH), (6, BT1, 'out'), (12, key(BT1, hip=(0, 0.034, -0.140), tail=(54, 0))), (18, BT2, 'in'), (23, BT, 'in'), (26, key(BT, hip=(0, -0.050, -0.140), tail=(-54, -14), fan=1.2), 'out'), (34, key(BT, hip=(0, -0.030, -0.110), lean=(24, 28, 0), tail=(-34, 0), fan=1.1)), (48, G)])
UTh = N(hip=(0, 0.040, -0.215), lean=(26, 6, 0), sp=(8, 0, 0), nk=(-16, 0, 0), hd=(-4, 0, 0), Lsheath=0, L=('claw', (0.100, -0.300, 0.560), dict(w=1.0)), R=('soft', (0.230, -0.050, 0.480)), la=(0.125, 0.120, Z), ra=(0.120, -0.120, Z), tail=(66, 0), tbend=(26, 0), fan=0.5)
mvs('uthrow', 'UpThrow', [(0, GH), (7, UTh, 'out'), (13, N(hip=(0, 0.020, 0.010), lean=(-8, 20, 0), ch=(-8, 0, 0), hd=(-30, 0, 0), Rhilt=0.6, tail=(38, 0), tbend=(2, 0), fan=0.6), 'in'), (18, drawn(key(USa, hd=(-24, 0, 0), tail=(10, 0), tbend=(0, 0)), 0.30), 'io'), (21.5, key(UTa, hd=(-20, 0, 0)), 'io'), (23.4, UT, 'in'), (24.2, cut(mix(UT, UTe, 0.6), (-0.120, -0.380, 0.900), (0, -0.60, 0.80), (0, 0.8, 0.6), elbow=(-0.9, 0, 0)), 'lin'), (25.4, cut(mix(UT, UTe, 0.95), (-0.130, -0.160, 1.020), (0, -0.10, 1), (0, 1, 0.1), elbow=(-0.9, -0.2, 0.1)), 'lin'), (28, UTe, 'out'), (35, key(UTe, hip=(0, 0.006, 0.004)))]
    + home(40, 43.6, 50))
DTh = N(hip=(0, 0.060, -0.030), lean=(-14, 6, 0), sp=(-6, 0, 0), ch=(-10, 0, 0), hd=(-16, 0, 0), Lsheath=0, L=('up', (0.200, -0.180, 0.860)), R=('up', (0.200, -0.180, 0.840)), la=(0.125, 0.110, Z), ra=(0.120, -0.120, Z), tail=(42, 0), tbend=(6, 0), fan=0.5)
DTs = N(hip=(0, 0.040, -0.215), lean=(52, 4, 0), sp=(16, 0, 0), ch=(10, 0, 0), nk=(-26, 0, 0), hd=(14, 0, 0), Lsheath=0, L=('floor', (0.170, -0.340, 0.300), w()), R=('floor', (0.170, -0.340, 0.290), w()), la=(0.130, 0.150, Z), ra=(0.125, -0.150, Z), tail=(74, 0), tbend=(24, 0), fan=0.45)
mvs('dthrow', 'DownThrow', [(0, GH), (6, BT1, 'out'), (13, DTh, 'in'), (17, key(DTh, hip=(0, 0.064, -0.020)), 'out'), (21, DTs, 'in3'), (24, key(DTs, hip=(0, 0.036, -0.232)), 'out'), (31, key(DTs, tail=(56, 0), tbend=(16, 0), fan=0.7)), (46, G)], live=shiver(21, 25, 0.8))

# =====================================================================================================================
# Up off the floor, up off the ledge
# =====================================================================================================================
SWEEP = key(K, Rhilt=0, Lsheath=0, headw=0, hd=(-14, 0, 0), hip=(0, 0.020, -0.262), lean=(34, 0, 0), L=('balance', (0.260, -0.100, 0.500)), R=FLOOR(0.130, -0.230), tail=(-26, 0), fan=0.95)
mvs('getupAttack', 'GetUpAttack', [(0, UPB), (6, key(SITUP, headw=0, tail=(-10, 0)), 'out'), (10, T(SWEEP, 70), 'in'), (13, T(key(SWEEP, fan=1.2), 170), 'lin'), (18, T(key(SWEEP, fan=1.3), 350), 'lin'), (24, T(key(K, headw=0, hd=(-10, -6, 0), tail=(-6, -30), fan=1.2), 372), 'out'), (42, key(G, turn=(0, 360, 0), headw=0, hd=(-4, -20, 4)))])
mvs('getupAttackDown', 'GetUpAttackDown', [(0, DNB), (7, key(PUSH, headw=0), 'out'), (11, drawn(N(**LOW, lean=(40, 48, 0), nk=(-24, 0, 0)), 0.34), 'io'), (13, cut(N(**LOW, lean=(42, 30, 0), nk=(-30, 0, 0)), (0.060, -0.390, 0.240), (0.80, -0.60, -0.03), (-0.6, -0.8, 0)), 'lin'), (14, key(DT, Rat=(0.110, -0.450, 0.240)), 'lin'), (16, key(DTe, Rat=(0.400, -0.140, 0.300)), 'lin'), (18, key(DS2, hip=(-0.010, 0.050, -0.240), Rat=(0.130, 0.470, 0.260)), 'lin'), (21, key(DS2e, hip=(-0.010, 0.056, -0.232), Rat=(-0.130, 0.440, 0.330)), 'out'), (27, key(DS2e, hip=(-0.010, 0.050, -0.215)))]
    + home(33, 36.5, 42))
RING = cut(key(K, Rhilt=0, headw=0, hd=(-12, 0, 0), hip=(0, 0.020, -0.262), lean=(26, 0, 0), tail=(-20, 0), fan=1.1), (-0.390, -0.090, 0.240), (-0.99, -0.05, -0.08), (0, 1, 0))
mvs('getupAttackTrip', 'GetUpAttackTrip', [(0, UPB), (6, key(TRIP, headw=0), 'out'), (10, drawn(key(K, headw=0, hd=(-14, 0, 0), lean=(30, 46, 0)), 0.36), 'io'), (13, T(RING, -90), 'in'), (17, T(RING, -300), 'lin'), (21, T(key(RING, fan=1.3), -370), 'out')] + [(f, T(k, -360), *e) for f, k, *e in home(29, 32, 38)])
mvs('ledgeAttack', 'LedgeAttack', [(0, HG), (6, PULL, 'out'), (12, PERCH, 'in'), (16.5, DTa, 'io'), (18.6, cut(N(**LOW, lean=(44, 32, 0), sp=(12, 2, 0), ch=(8, 0, 0), nk=(-32, 0, 0)), (0.060, -0.390, 0.300), (0.80, -0.60, 0), (-0.6, -0.8, 0)), 'lin'), (20, key(DT, Rat=(0.110, -0.480, 0.280)), 'lin'), (22, cut(mix(DT, DTe, 0.6), (-0.330, -0.380, 0.320), (-0.70, -0.70, 0), (-0.7, 0.7, 0)), 'lin'), (25, key(DTe, Rat=(0.400, -0.160, 0.360)), 'out'), (33, key(DTe, hip=(0, 0.05, -0.24), Rat=(0.400, -0.150, 0.370)))] + home(39.5, 43.5, 50), air=True)

# =====================================================================================================================
# Specials
# =====================================================================================================================
# the blade drawn back low beside her, spirit running down it; then it goes up through the line it was aiming along
NSa = cut(N(hip=(0.010, 0.075, -0.150), lean=(10, -44, 4), sp=(4, -14, 0), ch=(4, -14, 0), nk=(-4, 34, 0), hd=(6, 0, 4), la=(0.130, 0.170, Z), lf=(0, 56, 0), ra=(0.110, -0.170, Z), rf=(0, 2, 0), tail=(12, 24), fan=1.35), (-0.260, 0.120, 0.420), (-0.16, 0.86, -0.42), (-0.1, -0.42, -0.9), 1, elbow=(-0.8, 0.2, 0.6))
NS = cut(N(**LUNGE, lean=(8, 18, -4), sp=(0, 4, 0), ch=(-4, 4, 0), nk=(-6, 0, 0), tail=(-16, 0), fan=0.8), (-0.080, -0.520, 0.680), (0, -0.93, 0.36), (0.15, 0.36, 0.93), 1)
NSe = cut(N(**LUNGE, lean=(-4, 34, -6), sp=(-6, 6, 0), ch=(-10, 8, 0), nk=(0, 0, 0), hd=(2, -6, 4), tail=(-4, -20), fan=1.2), (0.060, -0.250, 0.990), (0.26, 0.10, 0.96), (0.1, 0.96, -0.1), 1, elbow=(-0.9, -0.5, 0.2))
MNa = cut(N(hip=(0.006, 0.050, -0.135), lean=(4, 6, 0), sp=(4, 0, 0), ch=(2, 0, 0), nk=(2, -4, 0), hd=(12, -4, 3), la=(0.130, 0.130, Z), lf=(0, 44, 0), ra=(0.115, -0.150, Z), rf=(0, 4, 0), tail=(-6, 6), fan=1.7), (-0.040, -0.300, 0.640), (-0.10, -0.16, 0.98), (0.1, -0.98, -0.16), 1, elbow=(-0.9, -0.1, -0.3))
mvs('nspecial', 'GatherMoon', [(0, drawn(N(**SINK, lean=(6, 36, 0)), 0.14)), (3, drawn(N(**SINK, lean=(4, 18, 0)), 0.40, tail=(-14, 0), fan=0.6), 'out'), (6.4, cut(mix(N(**SINK), MNa, 0.7), (-0.190, -0.330, 0.560), (-0.45, -0.50, 0.74), (0.2, -0.8, -0.5), 0.4), 'lin'), (8, MNa, 'out'), (13, cut(key(MNa, hip=(0.004, 0.040, -0.110), fan=1.3), (-0.150, -0.330, 0.600), (-0.30, -0.80, 0.52), (0.2, -0.5, -0.85), 0.3), 'io')]
    + [(17, drawn(N(hip=(0.012, 0.036, -0.062), lean=(4, 34, -2)), 0.28), 'io'), (21, drawn(N(hip=(0.012, 0.036, -0.066), lean=(4, 36, -2), hd=(9, -4, 5)), 0.0), 'in'), (24, N(Rhilt=0.35))], at=8)
mvs('moonCut', 'SpiritCrescent', [(0, drawn(N(**SINK, lean=(6, 36, 0)), 0.24)), (4.4, NSa, 'out'), (6, key(NSa, hip=(0.008, 0.020, -0.180), lean=(14, -26, 2), fan=0.5), 'in'), (7.2, cut(mix(NSa, NS, 0.6), (-0.200, -0.330, 0.400), (-0.08, -0.80, -0.60), (0, -0.6, 0.8), 1), 'in'), (8, NS, 'lin'), (9.4, cut(mix(NS, NSe, 0.6), (-0.020, -0.440, 0.900), (0.10, -0.50, 0.86), (0.1, 0.86, 0.5), 1), 'lin'), (12, NSe, 'out3'), (19, key(NSe, hip=(0, -0.090, -0.150)))]
    + home(26, 29.6, 34))
GONE = key(SHOT, hip=(0, -0.080, -0.110), lean=(62, 6, 0), nk=(-34, 0, 0), tail=(-56, 0), fan=0.30)
# she goes through them behind the edge: the sword is out ahead of her from the first frame of the dash, and drawn back past them as she stops
SSt = cut(key(SHOT, Rhilt=0, hip=(0, -0.080, -0.110), lean=(60, 8, 0), sp=(6, -6, 0), ch=(2, -10, 0), nk=(-36, 0, 0), tail=(-56, 0), fan=0.30), (-0.120, -0.500, 0.500), (0.05, -1, 0.02), (-1, 0, 0))
SSe = cut(key(SHOT, Rhilt=0, hip=(0, -0.070, -0.120), lean=(50, -22, 4), sp=(4, -14, 0), ch=(-2, -20, 0), nk=(-32, 16, 0), tail=(-46, 22), fan=0.45), (-0.400, -0.020, 0.560), (-0.62, 0.77, 0.12), (0.77, 0.62, 0))
SSs = cut(N(hip=(0, 0.075, -0.190), lean=(8, -26, 4), sp=(6, -10, 0), ch=(-2, -16, 0), nk=(-8, 22, 0), la=(0.115, 0.060, Z), lf=(0, 44, 0), ra=(0.100, -0.230, Z + 0.010), rf=(-12, 2, 0), tail=(28, 18), fan=1.4), (-0.380, 0.070, 0.580), (-0.44, 0.88, 0.16), (0.88, 0.44, 0))
mvs('sspecial', 'PhantomStep', [(0, drawn(N(**SINK, lean=(16, 34, 0)), 0.16)), (4, drawn(key(COIL, hip=(0, 0.085, -0.200), lean=(44, 44, 0)), 0.40), 'out'), (6, SSt, 'in'), (8.5, key(SSt, lean=(58, 4, 0)), 'lin'), (11, cut(mix(SSt, SSe, 0.55), (-0.370, -0.340, 0.530), (-0.80, -0.60, 0.06), (-0.6, 0.8, 0)), 'lin'), (13.5, SSe, 'out'), (18, SSs, 'out'), (26, key(SSs, hip=(0, 0.060, -0.160), fan=1.2))] + home(32, 35.6, 40), air=True)
PC = cut(key(SHOT, Rhilt=0, hip=(0, -0.070, -0.090), lean=(48, 0, 0), sp=(6, -10, 0), ch=(2, -14, 0), nk=(-34, 0, 0), tail=(-44, 0), fan=0.45), (-0.200, -0.420, 0.560), (-0.36, -0.93, 0.05), (-0.93, 0.36, 0))
PCe = cut(key(SHOT, Rhilt=0, hip=(0, -0.060, -0.110), lean=(36, -30, 4), sp=(4, -14, 0), ch=(-4, -20, 0), nk=(-26, 20, 0), tail=(-30, 26), fan=0.7), (-0.370, 0.120, 0.600), (-0.40, 0.90, 0.16), (0.9, 0.4, 0))
mvs('phantomCut', 'PhantomCut', [(0, drawn(key(COIL, hip=(0, 0.060, -0.170)), 0.20)), (3.6, drawn(key(COIL, lean=(44, 46, 0)), 0.40), 'out'), (6, PC, 'in'), (8, cut(mix(PC, PCe, 0.6), (-0.390, -0.200, 0.580), (-0.93, -0.30, 0.10), (-0.3, 0.93, 0)), 'lin'), (12, PCe, 'out'), (20, cut(N(**{**DLOW, 'hip': A(0, 0.020, -0.180)}, lean=(14, -22, 4), sp=(4, -10, 0), ch=(-2, -16, 0), nk=(-8, 20, 0), tail=(16, 20), fan=1.2), (-0.370, 0.080, 0.600), (-0.40, 0.90, 0.10), (0.9, 0.4, 0))), (25, key(PCe, hip=(0, 0.030, -0.140), lean=(12, -18, 3), nk=(-6, 14, 0), **STAND))] + home(30, 33.4, 40), air=True)
USp = cut(A_(hip=(0, 0, 0.020), lean=(-4, 20, 0), sp=(-4, 0, 0), ch=(-6, 0, 0), headw=0, hd=(-20, 0, 0), la=(0.060, 0.060, 0.100), lf=(70, 6, 0), ra=(0.060, -0.080, 0.290), rf=(40, 4, 0), tail=(-20, 26), fan=1.7), (-0.180, -0.260, 0.720), (-0.10, -0.10, 1), (0, -1, -0.1), 1)
mvs('uspecial', 'CrimsonSpiral', [(0, drawn(N(hip=(0, 0.060, -0.150), lean=(20, 36, 0)), 0.20)), (3, drawn(N(hip=(0, 0.070, -0.220), lean=(30, 44, 0), nk=(-18, 0, 0), hd=(-10, 0, 0), tail=(-20, 0)), 0.38), 'out'), (6.4, cut(key(USa, hd=(-22, 0, 0)), (-0.110, -0.250, 0.460), (0.0, -0.20, 1), (0, -1, -0.2), 1), 'lin'), (8, USp, 'in'), (16, T(USp, 400), 'lin'), (22, T(key(USp, fan=1.4), 690), 'out'),
                                  (24, T(cut(mix(UAa, UA1, 0.5), (-0.040, -0.430, 0.600), (0.15, -0.95, 0.10), (0, 0.1, 1)), 720), 'lin'), (25.4, T(UA1, 720), 'lin'), (27, T(UA, 720), 'lin'), (30, T(key(UAe, lean=(-14, 4, 0)), 720), 'out'), (38, T(key(UAe, lean=(-10, 6, 0), tail=(20, 0), fan=1.6), 720))] + [(44, T(drawn(A_(), 0.26), 720)), (48, T(drawn(A_(), 0), 720), 'in'), (54, T(FALL, 720))], air=True)
# down special: side on, weight all on the back foot, the guard thumbed out, eyes shut
WAIT = drawn(N(hip=(0.026, 0.105, -0.140), lean=(-4, 62, -6), sp=(4, 6, 0), ch=(4, 6, 0), nk=(4, -30, 0), hd=(14, -8, 8), la=(0.130, 0.150, Z), lf=(0, 66, 0), lk=(0.9, -1, 0), ra=(0.095, -0.150, Z + 0.024), rf=(22, 0, 0), rt=-20, tail=(20, -14), fan=1.5), 0.045)
mvs('dtilt', 'FoxsPatience', [(0, N(**HILT, hip=(0.016, 0.060, -0.090), lean=(0, 44, -4))), (4, WAIT, 'out3'), (26, key(WAIT, hip=(0.026, 0.108, -0.150), hd=(17, -8, 9))), (31, key(WAIT, Rout=0.0, hd=(8, -8, 6)), 'in'), (46, G)], at=4)
# down special: a breath, everything drawn in; then her left hand opens behind her and somebody steps out of it. She doesn't turn to see
CGa = N(hip=(0.004, 0.030, -0.130), lean=(18, 22, 0), sp=(8, 0, 0), ch=(4, 4, 0), nk=(2, 0, 0), hd=(18, -4, 3), Lsheath=0, L=('chest', (0.020, -0.170, 0.640), dict(f=(-0.30, -0.40, 0.86), p=(0.2, 0.9, 0.3), c=0.7)), la=(0.120, 0.100, Z), ra=(0.110, -0.110, Z), tail=(-26, 0), fan=0.45)
CGb = N(hip=(0.010, 0.000, -0.050), lean=(-4, -14, 0), sp=(-4, -8, 0), ch=(-8, -14, 0), nk=(2, 14, 0), hd=(2, 6, -4), Lsheath=0, L=('wide', (0.360, 0.120, 0.720), dict(f=(0.80, 0.55, 0.25), p=(0.25, -0.45, 0.85), c=0.05, e=(0.4, 0.8, -0.4))), la=(0.130, 0.110, Z), lf=(0, 40, 0), ra=(0.110, -0.130, Z), tail=(10, 16), fan=1.1)
mvs('dspecial', 'CallGhost', [(0, N(Rhilt=0.5)), (5, CGa, 'out'), (9, CGb, 'hit'), (17, key(CGb, hip=(0.010, 0.004, -0.060), fan=1.3)), (26, N(Rhilt=0.35))], at=9)
FB0 = drawn(N(hip=(0, 0.080, -0.200), lean=(26, 62, 0), sp=(8, 6, 0), nk=(-18, 0, 0), la=(0.130, 0.160, Z), ra=(0.115, -0.150, Z), tail=(24, -20), fan=1.4), 0.36)
mvs('foxBehind', 'FoxBehind', [(0, WAIT), (9, FB0, 'out'), (13, key(FB0, hip=(0, 0.094, -0.215)), 'io'), (14.2, cut(mix(FB0, FS, 0.8), (0.060, -0.450, 0.590), (0.84, -0.54, 0.04), (-0.54, -0.84, 0)), 'in'), (15, FS, 'lin'), (16.4, cut(mix(FS, FSe, 0.6), (-0.370, -0.420, 0.660), (-0.80, -0.58, 0.16), (-0.58, 0.8, 0)), 'lin'), (19, FSe, 'out3'), (29, key(FSe, hip=(0, -0.090, -0.176)))] + home(34, 38, 44), air=True)

# =====================================================================================================================
# Powers and the ultimate
# =====================================================================================================================
SEAL = dict(f=(-0.10, -0.25, 0.96), p=(0.55, -0.80, -0.15), e=(0.9, 0.2, -0.5), c=0.62)                         # two fingers up before her face
S1 = N(hip=(0, 0.020, -0.070), lean=(-2, 14, 0), ch=(-4, 0, 0), nk=(2, -6, 0), hd=(8, -6, 3), R=('up', (0.045, -0.290, 0.760), SEAL), tail=(6, 0), fan=1.9)
mvs('super1', 'ThreeFoxes', [(0, N(R=('up', (0.090, -0.230, 0.680), SEAL), tail=(-10, 0), fan=0.7)), (6, key(S1, hip=(0, 0.040, -0.110), hd=(14, -6, 3), tail=(-24, 0), fan=0.6), 'out'), (9, S1, 'in'), (17, key(S1, hip=(0, 0.024, -0.076), fan=1.7)), (30, G)])
STUCK = dict(sw=0, swf=1, swat=(0.0, -0.270, 0.425))
PALMS = dict(Lsheath=0, Rhilt=0, L=('guard', (-0.012, -0.262, 0.492), dict(f=(-0.55, -0.80, -0.20), p=(0, 0.15, -1), c=0.62, w=1.0, e=(0.9, 0.3, -0.2))), R=('guard', (0.012, -0.256, 0.470), dict(f=(-0.55, -0.80, -0.20), p=(0, 0.15, -1), c=0.62, w=1.0, e=(0.9, 0.3, -0.2))))
S2p = key(N(hip=(0, 0.030, -0.130), lean=(14, 6, 0), sp=(8, 0, 0), ch=(4, 0, 0), nk=(4, 0, 0), hd=(24, 0, 0), la=(0.115, 0.090, Z), lf=(0, 24, 0), ra=(0.110, -0.060, Z), rf=(0, 10, 0), tail=(-20, 0), fan=0.7), **STUCK, **PALMS)
S2w = key(N(hip=(0, 0.010, 0.004), lean=(-8, 4, 0), sp=(-6, 0, 0), ch=(-12, 0, 0), nk=(-4, 0, 0), hd=(-14, 0, 0), Lsheath=0, L=('wide', (0.330, 0.000, 0.700), dict(f=(0.9, -0.3, 0.3), p=(0.2, -0.6, 0.75), c=0.15)), R=('wide', (0.330, -0.010, 0.700), dict(f=(0.9, -0.3, 0.3), p=(0.2, -0.6, 0.75), c=0.15)), la=(0.115, 0.090, Z), lf=(0, 24, 0), ra=(0.110, -0.060, Z), rf=(0, 10, 0), tail=(16, 0), fan=2.0), **STUCK)
S2u = DOWN(N(hip=(0, 0.010, 0.012), lean=(-4, 10, 0), ch=(-10, 0, 0), hd=(10, 0, 0), la=(0.115, 0.090, Z), lf=(0, 24, 0), ra=(0.110, -0.060, Z), rf=(0, 10, 0), tail=(10, 0)), (-0.020, -0.240, 0.960), elbow=(-1, -0.2, 0))
S2h = DOWN(N(hip=(0, 0.030, -0.140), lean=(16, 6, 0), sp=(10, 0, 0), ch=(6, 0, 0), hd=(24, 0, 0), la=(0.115, 0.090, Z), lf=(0, 24, 0), ra=(0.110, -0.060, Z), rf=(0, 10, 0), tail=(28, 0)), (-0.010, -0.270, 0.425), elbow=(-1, 0.2, 0.1))
mvs('super2', 'SpiritFire', [(0, drawn(N(**SINK), 0.16)), (5, drawn(N(lean=(2, 20, 0)), 0.40), 'out'), (12, S2u, 'out'), (16, key(S2u, hip=(0, 0.006, 0.024))), (20, S2h, 'in3'), (23, key(S2h, **STUCK, Rhilt=0, swb=0, rev=0), 'lin'), (27, S2p, 'io'), (35, key(S2p, hip=(0, 0.034, -0.142), fan=0.55)), (38.5, S2w, 'hit'), (47, key(S2w, hip=(0, 0.014, -0.010), fan=1.85)), (52, DOWN(N(tail=(6, 0), fan=1.4), (-0.020, -0.270, 0.560))), (55, drawn(N(), 0.20)), (58, drawn(N(), 0.0), 'in')], live=shiver(28, 37, 0.8))
AIM = drawn(N(hip=(0.024, 0.115, -0.225), lean=(34, 66, -4), sp=(10, 8, 0), ch=(6, 6, 0), nk=(-24, -24, 0), hd=(6, -8, 4), la=(0.135, 0.215, Z + 0.020), lf=(18, 58, 0), lt=-18, lk=(0.9, -1, 0), ra=(0.110, -0.230, Z), rf=(0, 2, 0), tail=(30, -14), fan=1.6, saya=(-14, 0)), 0.05)
BRe = cut(N(**DLOW, lean=(22, -30, 4), sp=(4, -14, 0), ch=(-4, -20, 0), nk=(-14, 26, 0), hd=(12, -2, 4), tail=(-10, 34), fan=0.9), (-0.370, 0.100, 0.620), (-0.44, 0.88, 0.16), (0.88, 0.44, 0))
mvs('breaker', 'NineMoons', [(0, N(**SINK, **HILT)), (7, AIM, 'out'), (22, key(AIM, hip=(0.026, 0.130, -0.244), tail=(40, -14), fan=1.8, Rout=0.02)), (25, drawn(key(AIM, hip=(0, 0.040, -0.230), lean=(46, 50, 0)), 0.38), 'in'), (27, key(DA, tail=(-50, 0), fan=0.3), 'lin'), (29, cut(mix(DA, BRe, 0.6), (-0.360, -0.330, 0.500), (-0.78, -0.62, 0.08), (-0.62, 0.78, 0)), 'lin'), (33, BRe, 'out'), (56, key(BRe, hip=(0, -0.040, -0.215)))] + home(64, 69, 76), live=shiver(8, 24, 0.5), air=True)
# out from under the moon and down on them: the match has her back as the blade goes in, and she stays there, on one knee, until it's over
DMh = cut(N(hip=(0, -0.030, -0.120), lean=(30, 20, -4), sp=(10, 4, 0), ch=(8, 6, 0), nk=(-18, 0, 0), la=(0.120, 0.180, Z + 0.080), lf=(40, 20, 0), ra=(0.105, -0.160, Z + 0.060), rf=(20, 6, 0), tail=(-34, 0), fan=0.6), (-0.040, -0.520, 0.620), (0.02, -0.90, 0.42), (0.1, -0.42, -0.90), 1)
DM = cut(N(**{**LOW, 'hip': A(0, -0.050, -0.255), 'la': A(0.125, 0.230, Z + 0.060), 'ra': A(0.120, -0.200, Z)}, lean=(48, 22, -4), sp=(14, 6, 0), ch=(10, 6, 0), nk=(-30, 0, 0), hd=(4, 0, 0), tail=(-30, 0), fan=1.0), (0.000, -0.500, 0.170), (0.10, -0.95, -0.28), (0.1, 0.28, -0.95), 1)
DMe = key(DM, hip=(0, -0.044, -0.270), nk=(-12, 0, 0), hd=(20, 0, 0), tail=(4, 0), fan=1.35)
mvs('breakerThrow', 'NineMoonsEnd', [(0, BRe), (26, key(BRe, hip=(0, -0.040, -0.215))), (28, DMh, 'lin'), (30, cut(mix(DMh, DM, 0.7), (-0.010, -0.560, 0.340), (0.06, -0.99, 0.05), (0.1, -0.05, -0.99), 1), 'lin'), (31, DM, 'lin'), (35, DMe, 'out'), (58, key(DMe, hip=(0, -0.040, -0.262), fan=1.15, tail=(-4, 0))), (70, cut(N(hip=(0.006, 0.030, -0.110), lean=(10, 20, 0), hd=(10, 0, 0)), (-0.250, -0.260, 0.440), (-0.35, -0.80, -0.48), (0.2, 0.4, -0.9)), 'io')] + home(80, 86, 96))

# =====================================================================================================================
# Emotes, coming on, winning, losing
# =====================================================================================================================
BOW = N(hip=(0, 0.075, -0.030), lean=(48, 0, 0), sp=(12, 0, 0), ch=(6, 0, 0), nk=(10, 0, 0), headw=0.4, hd=(34, 0, 0), Lsheath=1, R=('chest', (0.050, -0.190, 0.610)), la=(0.075, 0.020, Z), lf=(0, 12, 0), ra=(0.075, 0.000, Z), rf=(0, 10, 0), tail=(16, 0), fan=1.3)
TALLP = key(BOW, hip=(0, 0.004, -0.006), lean=(0, 0, 0), sp=(0, 0, 0), ch=(-3, 0, 0), nk=(0, 0, 0), headw=1, hd=(3, 0, 0), tail=(0, 0), fan=1.1)
mvs('tauntUp', 'EmoteUp_Bow', [(0, G), (16, TALLP, 'io'), (26, TALLP), (46, BOW, 'io'), (74, key(BOW, hip=(0, 0.078, -0.034), hd=(36, 0, 0))), (96, key(TALLP, hd=(0, -4, 6)), 'io'), (118, G)], at=46)
SITT = key(SEAT, hip=(0.0, 0.10, -0.215), lean=(-12, 18, -4), sit=0, hd=(4, -10, 10), L=('floor', (0.190, 0.150, 0.330), dict(w=1.0)), R=('up', (0.100, -0.215, 0.760), dict(f=(-0.5, -0.3, 0.8), p=(-0.3, 0.9, 0.2), c=0.35)), la=(0.080, -0.210, Z), lf=(0, 6, 0), lt=0, lk=(0.3, -1, 0.4), ra=(0.030, -0.250, 0.290), rf=(-14, 4, 0), rt=0, rk=(0.3, -1, 0.6), tail=(-44, 0), fan=1.15, tbend=(10, 0))
mvs('tauntDown', 'EmoteDown_Rest', [(0, G), (12, N(hip=(0, 0.04, -0.11), lean=(14, 20, 0), tail=(-30, 0), fan=0.8), 'io'), (28, SITT, 'io'), (34, key(SITT, hip=(0, 0.10, -0.235)), 'out'), (40, SITT), (72, key(SITT, hd=(0, 4, 14), ra=(0.030, -0.250, 0.300), rf=(-22, 4, 0))), (104, key(SITT, hd=(10, -12, 8))), (122, N(hip=(0, 0.04, -0.12), lean=(16, 24, 0))), (140, G)], at=34, live=breathe(140, 0.6))
WIPE = lambda q, **o: cut(N(hip=(0.016, 0.034, -0.056), lean=(2, 10, -3), hd=(20, 10, 8), Lsheath=0, L=('cross', (0.050, -0.250, 0.700), dict(f=(-0.9, -0.3, 0.2), p=(0, 0.2, 1), c=0.75, w=1.0))), (-0.190 - 0.26 * q, -0.270, 0.700 - 0.03 * q), (1, 0.05, 0.10), (0.1, -0.1, -1), 0, Lsheath=0, **o)
mvs('tauntSide', 'EmoteSide_Wipe', [(0, drawn(G, 0.05)), (10, drawn(N(), 0.40), 'io'), (24, cut(N(hd=(12, 0, 4)), (-0.240, -0.340, 0.760), (0.1, -0.35, 0.93), (0, -0.93, -0.35)), 'out'), (38, WIPE(0.0)), (72, WIPE(1.0)), (80, key(WIPE(1.0), Rat=(0.480, -0.300, 0.680))), (90, cut(N(hd=(2, -14, 6)), (-0.330, -0.250, 0.540), (-0.45, -0.60, -0.65), (-0.3, -0.6, 0.7)), 'out'), (98, drawn(N(hd=(2, -8, 6)), 0.38)), (108, drawn(N(hd=(4, -8, 6)), 0.04)), (111, drawn(N(hd=(8, -8, 8), hip=(0.012, 0.034, -0.062)), 0.0), 'in'), (132, G)], at=40)
STEAL = N(hip=(0.010, 0.030, -0.050), lean=(0, 24, 0), hd=(10, -4, 4), tail=(-6, 52), fan=0.55, tbend=(6, 16))
mvs('tauntLeft', 'EmoteLeft_Tails', [(0, G), (18, N(hd=(4, -18, 8), tail=(-4, 24), fan=0.8)), (34, key(STEAL, hd=(8, 26, 6))), (46, key(STEAL, hd=(12, 30, 12), R=('up', (0.200, -0.120, 0.730), dict(f=(-0.55, -0.55, 0.45), p=(-0.6, 0.6, -0.4), c=0.25)))), (62, key(STEAL, hd=(16, 26, 14), tail=(-10, 58), tbend=(8, 20), R=('up', (0.250, -0.090, 0.560), dict(f=(-0.55, -0.55, 0.45), p=(-0.6, 0.6, -0.4), c=0.25)))), (80, key(STEAL, hd=(6, -10, 12), R=('up', (0.200, -0.120, 0.720), dict(f=(-0.55, -0.55, 0.45), p=(-0.6, 0.6, -0.4), c=0.25)))), (98, N(hd=(2, -14, 10), tail=(0, 0), fan=1.3)), (120, G)], at=50)

CLP = N(hip=(0.012, 0.030, -0.046), lean=(-2, 10, -3), hd=(5, -6, 8), Lsheath=0)
CL = lambda q: key(CLP, L=('cross', (0.030 + 0.055 * q, -0.250, 0.640), dict(f=(-0.2, -0.6, 0.75), p=(-0.95, 0.0, -0.2), c=0.12)), R=('cross', (0.030 + 0.055 * q, -0.250, 0.655), dict(f=(-0.2, -0.6, 0.75), p=(-0.95, 0.0, -0.2), c=0.12)))
C['Kurenai_Clap'] = clip(56, [(0, CL(1)), (6, CL(0), 'in'), (9, CL(0.1)), (28, CL(1), 'out'), (34, CL(0), 'in'), (37, CL(0.1)), (56, CL(1), 'out')], loop=True)
# petals blow in and gather into her: she's there with her back half turned, tails closed round her; they open
ENTR = N(hip=(0, 0.02, -0.090), lean=(8, 70, 0), sp=(6, 6, 0), hd=(22, 20, 6), headw=0.4, tail=(-10, 40), fan=0.35, tbend=(0, 22), **HILT)
C['Kurenai_Entrance'] = clip(110, [(0, ENTR), (30, ENTR), (50, N(hip=(0, 0.02, -0.050), lean=(0, 20, 0), hd=(14, -4, 4), Rhilt=0.8, tail=(14, 0), fan=1.9, tbend=(0, 0)), 'out'), (66, N(hd=(10, -6, 4), Rhilt=0.4, fan=1.5)), (80, N(hd=(2, -8, 8))), (110, G)])
VS = cut(N(hip=(0, 0.02, -0.040), lean=(0, -10, 0), hd=(6, 10, 6)), (-0.360, -0.180, 0.560), (-0.70, -0.40, -0.55), (-0.3, -0.6, 0.7))
VE = N(hip=(0.016, 0.034, -0.052), lean=(-2, 40, -4), hd=(8, 2, 10), tail=(8, -8), fan=1.7)
C['Kurenai_VictorySheathe'] = clip(170, [(0, FSe), (14, FSe), (40, VS, 'io'), (52, key(VS, hd=(2, 4, 4))), (72, drawn(key(VE, hd=(16, 20, 8), fan=1.2), 0.34)), (100, drawn(key(VE, hd=(18, 20, 8), fan=1.0), 0.05)), (106, drawn(key(VE, hd=(20, 18, 8), fan=0.9), 0.05)), (109, drawn(key(VE, hd=(20, 18, 8), hip=(0.016, 0.034, -0.060), fan=0.9), 0), 'in'), (118, key(VE, **HILT, hd=(12, 10, 9), fan=1.9), 'out'), (140, VE), (170, VE)])
C['Kurenai_VictorySheatheHold'] = clip(132, [(0, VE)], loop=True, live=breathe(132, 1.0))
PET = N(hip=(0.012, 0.030, -0.046), lean=(-2, 16, -2), hd=(-14, 0, 8), R=('up', (0.110, -0.290, 0.720), dict(f=(-0.1, -0.75, 0.62), p=(-0.2, 0.60, 0.78), c=0.12)), tail=(4, 0))
VPe = cut(N(hip=(0, 0.01, -0.050), lean=(2, -20, 3), sp=(0, -8, 0), ch=(-4, -10, 0), hd=(8, 6, 8), tail=(6, 20), fan=1.6), (-0.380, 0.020, 0.700), (-0.60, 0.62, 0.50), (0.6, 0.7, 0))
C['Kurenai_VictoryPetal'] = clip(170, [(0, G), (22, key(PET, hd=(10, 0, 4))), (34, key(PET, Rat=(0.110, -0.290, 0.680), hd=(10, 0, 4))), (40, key(PET, Rat=(0.110, -0.280, 0.820)), 'in'), (62, key(PET, hd=(-24, 0, 8), Rat=(0.130, -0.240, 0.760))), (84, drawn(N(**SINK, hd=(-10, 0, 4), lean=(6, 44, 0)), 0.06)), (94, drawn(N(**SINK, hd=(4, 0, 2), lean=(8, 50, 0)), 0.12)), (97, J1, 'in'), (102, VPe, 'out'), (130, VPe), (170, VPe)])
C['Kurenai_VictoryPetalHold'] = clip(132, [(0, VPe)], loop=True, live=breathe(132, 0.9))
CURL = key(SEAT, hip=(0, 0.02, -0.330), lean=(26, 16, 0), sp=(16, 4, 0), ch=(12, 6, 0), nk=(10, 0, 0), headw=0.2, hd=(16, 20, 14), L=('chest', (0.070, -0.250, 0.480)), R=('chest', (0.080, -0.255, 0.470)), tail=(-58, 40), fan=0.6, tbend=(-4, 30))
C['Kurenai_VictoryCurl'] = clip(170, [(0, G), (20, N(hd=(-16, 0, 10), jaw=16, lean=(-6, 20, 0), R=('up', (0.100, -0.170, 0.860), dict(c=0.3)))), (44, N(hd=(-10, 0, 12), jaw=10, lean=(-4, 20, 0), R=('up', (0.100, -0.170, 0.850), dict(c=0.3)))), (62, key(SEAT, hip=(0, 0.02, -0.20), sit=0)), (84, SEAT), (118, CURL), (170, CURL)])
C['Kurenai_VictoryCurlHold'] = clip(150, [(0, CURL)], loop=True, live=breathe(150, 1.0))
LOST = key(SEAT, hip=(0, 0.02, -0.310), lean=(16, 8, 0), sp=(10, 0, 0), ch=(8, 0, 0), nk=(12, 0, 0), hd=(30, 0, 0), ear=(26, 20), L=('chest', (0.080, -0.215, 0.400)), R=('chest', (0.090, -0.220, 0.400)), tail=(-34, 0), fan=0.9)
C['Kurenai_Defeat'] = clip(140, [(0, N(hd=(10, 0, 0), ear=(16, 10))), (24, N(hip=(0, 0.03, -0.080), hd=(20, 0, 0), sp=(8, 0, 0), ear=(24, 16), R=('soft', (0.230, -0.080, 0.440)))), (60, key(LOST, hip=(0, 0.02, -0.20), sit=0)), (84, LOST), (140, key(LOST, hd=(33, 0, 0)))])
C['Kurenai_DefeatHold'] = clip(120, [(0, key(LOST, hd=(33, 0, 0)))], loop=True, live=breathe(120, 0.9))
# (held out in one hand, at her side: her arms are too short to lift it clear of her face)
TRO = lambda x, z, **o: N(R=('up', (x, -0.170, z), dict(f=(-0.45, -0.75, 0.40), p=(-0.1, 0.30, 0.95), c=0.35)), **o)
TRH = TRO(0.235, 0.700, hip=(0.014, 0.020, -0.034), lean=(-3, 12, -3), ch=(-4, 0, 0), hd=(2, 6, 9), fan=1.6)
C['Kurenai_Trophy'] = clip(70, [(0, TRO(0.150, 0.560, hip=(0, 0.02, -0.040), hd=(12, 14, 0))), (18, TRO(0.170, 0.500, hip=(0, 0.04, -0.120), lean=(12, 18, 0), hd=(14, 12, 0), fan=0.8), 'out'), (38, TRO(0.240, 0.790, hip=(0.012, 0, 0.008), lean=(-5, 4, -3), ch=(-6, 0, 0), hd=(-10, 14, 4), fan=1.9), 'in'), (48, TRO(0.235, 0.720, hip=(0.014, 0.020, -0.030), lean=(-3, 10, -3), ch=(-5, 0, 0), hd=(-4, 10, 6), fan=1.7), 'out'), (70, TRH)])
C['Kurenai_TrophyHold'] = clip(110, [(0, TRH)], loop=True, live=breathe(110, 1.0))
