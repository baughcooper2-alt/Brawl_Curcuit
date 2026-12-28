"""The approved samples made of key poses (how he gets off, stops, jumps and lands: to be used as they are), and what every other clip is
built from. The idea throughout, from docs/scourge-motion.md: the anchor arrives first or last, never with him."""
from anatomy import *
from clips import SABATON, SLUNG, STANCE, TIP, curls, sprint, wave
from motion import at as pose_at
from motion import clip, key
from moves import M as MOVES, impact

C = {}
CLIP_OF = {}                                                  # move: (clip, where in it the blow lands)


def add(name, total, keys, **kw):
    C['Scourge_' + name] = clip(total, keys, **kw)


S = lambda **k: key(STANCE, **k)
G = S(plant=1.0, Rtip=TIP, heft=0.5)                          # standing, the anchor's point on the floor beside him
STILL = A(0, 0, 0)



def on_point(out, back, tip):
    """His right ankle with the steel boot tipped up on its point (tip: degrees), standing where a flat one would `back` behind him."""
    y, z = SABATON.at(-back, tip)
    return A(out, -y, z)


# --- Getting off, and stopping ---------------------------------------------------------------------------------------------
# his hips leave first; the anchor is still behind him when he's already falling forward, then swings up and thuds onto his shoulder
RUN0 = sprint(0.0)
LEAVE = S(hip=(0.010, -0.060, -0.075), lean=(16, -6, -4), sp=(-8, 2, 6), ch=(6, -8, -4), nk=(8, 6, -2), hd=(2, 4, 0), la=(0.115, -0.150, 0.110), lf=(-6, 10, 0), ra=on_point(0.130, 0.110, 12), rf=(12, 30, 0),
          R=('back', (0.330, 0.130, 0.560), dict(f=(0.12, 0.50, -0.85))), L=('back', (0.360, 0.200, 0.640)), fl=30, wind=A(0, 10, 0))
COIL = key(LEAVE, hip=(0, -0.055, -0.135), lean=(32, -20, -4), sp=(8, -6, 0), ch=(8, -10, -6), nk=(-14, 14, 4), hd=(6, 6, -2), la=(0.100, -0.200, 0.180), lf=(-4, 8, 0), ra=on_point(0.115, 0.185, 30), rf=(30, 18, 0),
           R=('back', (0.300, 0.150, 0.560), dict(f=(0.12, 0.62, -0.75))), L=('reach', (0.280, -0.250, 0.700), dict(f=(0.1, -0.9, 0.1))), fl=10, wind=A(0, 18, 0))
HOIST = key(COIL, hip=(0, -0.020, -0.040), lean=(27, -24, 0), sp=(6, 8, 0), ch=(4, 14, -6), la=(0.085, -0.260, 0.170), lf=(-8, 8, 0), ra=(0.100, 0.260, 0.190), rf=(68, 12, 0), rt=-24,
            R=('guard', (0.285, -0.020, 0.760), dict(f=(0.16, 0.96, 0.22), p=SLUNG['p'], e=(0.9, 0.2, -0.3))), L=('guard', (0.330, 0.060, 0.640), dict(f=(0.3, 0.2, -0.9))), wind=A(0, 21, 1), heft=0.12)
add('InitialDash', 13, [(0, LEAVE), (4, COIL, 'out'), (6, key(HOIST, Rat=COIL['Rat'], Rf=A(0.12, 0.85, -0.35), ch=COIL['ch']), 'in'), (9, HOIST, 'out'), (11.5, key(RUN0, heft=0.12, Rat=RUN0['Rat'] + A(0, 0, 0.030), Rf=RUN0['Rf'] + A(0, 0, 0.28)), 'lin'), (13, key(RUN0, heft=0.12), 'in')])

# he stops; the anchor doesn't: over his shoulder, into the deck ahead, and it hauls him up to it
HEELS = S(hip=(0, 0.075, -0.085), lean=(-9, -14, -2), sp=(-6, 0, 0), ch=(8, -2, -3), nk=(8, 8, 2), hd=(5, 2, -2), la=(0.110, -0.215, 0.085), lf=(-20, 10, 0), ra=(0.135, -0.060, 0.085), rf=(-14, 28, 0), lk=(0.35, -1, 0), rk=(0.6, -1, 0),
          R=('guard', (0.215, -0.120, 0.930), dict(f=(0.10, 0.72, 0.62), p=SLUNG['p'], e=(0.9, -0.3, -0.4))), L=('back', (0.370, 0.170, 0.740), dict(f=(0.25, 0.9, 0.1))), heft=0.05, fl=20, wind=A(0, 14, 0))
OVER = key(HEELS, hip=(0, 0.105, -0.135), lean=(-15, -10, -3), sp=(-8, 2, 0), ch=(6, 4, -2), hd=(6, 3, -2), la=(0.115, -0.245, 0.085), lf=(-26, 10, 0), ra=(0.140, -0.075, 0.085), rf=(-16, 30, 0),
           R=('up', (0.235, -0.150, 1.045), dict(f=(0.12, -0.10, 1.0), p=(-1, 0.1, 0.1), e=(1, 0.1, -0.2))), L=('wide', (0.410, 0.120, 0.760)), wind=A(0, 6, 0))
CAST = key(OVER, hip=(0, 0.070, -0.125), lean=(-4, -4, -4), sp=(-2, 8, -2), ch=(10, 14, -4), hd=(8, 2, -3), R=('reach', (0.200, -0.290, 0.900), dict(f=(0.06, -0.99, -0.12), p=(-1, 0, 0.1), e=(1, 0.2, -0.3))), wind=A(0, 2, 0))
BITE = key(CAST, hip=(0, 0.020, -0.130), lean=(8, 2, -5), sp=(4, 8, -2), ch=(10, 14, -4), nk=(-2, -2, 4), hd=(10, 0, -3), R=('reach', (0.190, -0.300, 0.700), dict(f=(0.05, -0.75, -0.65), p=(-1, 0, 0), e=(1, 0.3, 0.1))),
           plant=1.0, Rtip=(0.190, -0.760), heft=0.0, lf=(-10, 10, 0), rf=(-4, 30, 0), wind=STILL)
HAULED = key(BITE, hip=(-0.010, -0.130, -0.120), lean=(24, -4, -5), sp=(10, 0, -2), ch=(12, 0, -4), nk=(-16, 4, 5), hd=(8, 2, -3), Rtip=(0.255, -0.470), la=(0.125, -0.215, 0.085), lf=(0, 12, 0), ra=(0.140, 0.090, 0.110), rf=(26, 32, 0), rt=-16,
             L=('reach', (0.330, -0.230, 0.680), dict(f=(0.35, -0.9, -0.1))), fl=30, wind=A(0, -6, 0))
BACK = key(HAULED, hip=(0.020, 0.018, -0.070), lean=(-2, -2, 0), sp=(-12, 2, 8), ch=(4, -6, -4), nk=(16, 4, -4), hd=(3, 8, 1), Rtip=(0.400, -0.190), la=(0.150, -0.110, 0.085), lf=(0, 16, 0), ra=(0.152, 0.075, 0.085), rf=(0, 46, 0), rt=0, lk=(0.45, -1, 0), rk=(0.9, -0.8, 0),
           L=('hang', (0.370, 0.080, 0.600), dict(f=(0.2, -0.2, -1))), fl=48, wind=A(2, 0, 0))
add('Skid', 50, [(0, HEELS), (5, OVER, 'io'), (10, CAST, 'in'), (13, BITE, 'lin'), (16, key(BITE, hip=(0, -0.050, -0.150), lean=(16, 0, -6), Rtip=(0.200, -0.660)), 'lin'), (23, HAULED, 'out'), (27, key(HAULED, hip=(0, -0.110, -0.135), ch=(16, 0, -4), hd=(11, 2, -3), Rtip=(0.285, -0.400)), 'io'),
                 (37, BACK, 'io'), (42, key(G, hip=STANCE['hip'] + A(0, 0.022, -0.014), nk=BACK['nk'], hd=(4, 9, 2), Lat=(0.372, 0.170, 0.605), fl=56), 'io'), (50, G, 'io')])

# --- Off the ground ----------------------------------------------------------------------------------------------------------
# up: he throws the anchor, and it tows him. down: it turns over and takes him with it. It lands before he does.
SINK0 = S(hip=(0.010, 0.010, -0.085), lean=(14, -8, -4), sp=(-8, 2, 6), ch=(6, -10, -5), nk=(14, 4, -4), hd=(2, 8, 2), R=('back', (0.350, 0.110, 0.580), dict(f=(0.18, 0.42, -0.90))), L=('back', (0.365, 0.180, 0.610)), fl=40, wind=STILL)
SINK = key(SINK0, hip=(0, 0.040, -0.175), lean=(29, -16, -5), sp=(6, -4, 0), ch=(10, -10, -8), nk=(-14, 10, 4), hd=(3, 8, 0), R=('back', (0.340, 0.170, 0.590), dict(f=(0.16, 0.70, -0.70))), L=('back', (0.370, 0.190, 0.660)),
           la=(0.150, -0.095, 0.085), ra=(0.155, 0.080, 0.085), rf=(0, 46, 0), lk=(0.6, -1, 0), rk=(1.0, -0.8, 0), fl=20)
THROW = key(SINK, hip=(0, -0.030, 0.012), lean=(6, -6, 0), sp=(-10, 6, 0), ch=(-4, 12, 2), nk=(4, -2, 0), hd=(-4, 4, 0), R=('reach', (0.330, -0.210, 0.740), dict(f=(0.62, -0.72, -0.30), p=(-0.8, -0.5, -0.4), e=(1, 0.3, -0.1))), L=('back', (0.360, 0.130, 0.560)),
            la=(0.140, -0.075, 0.130), lf=(38, 14, 0), lt=-36, ra=on_point(0.145, 0.085, 28), rf=(28, 36, 0), lk=(0.3, -1, 0), rk=(0.5, -1, 0), heft=0.1, wind=A(0, 0, -12))
TOWED = key(THROW, hip=(0, 0.020, 0.040), lean=(-4, -8, 3), sp=(-14, 0, 3), ch=(-12, 2, 5), nk=(10, 0, -4), hd=(-14, 4, -2), R=('up', (0.215, -0.100, 1.080), dict(f=(0.05, -0.02, 1.0), p=(-1, 0.1, 0.1), e=(1, 0.2, -0.1))), L=('back', (0.340, 0.090, 0.520), dict(f=(0.2, 0.35, -1))),
            la=(0.105, 0.000, 0.105), lf=(62, 8, 0), lt=-14, lw=1, ra=(0.110, 0.075, 0.110), rf=(68, 14, 0), rt=-14, rw=1, heft=0.3, wind=A(0, 0, -20), fl=6)
AIR = key(TOWED, hip=(0, 0.035, 0.010), lean=(17, -16, 5), sp=(-9, -2, 4), ch=(-9, -4, 6), nk=(9, 8, -5), hd=(0, 6, -1), R=('up', (0.250, 0.015, 1.070), dict(f=(0.08, -0.38, 0.92), p=(-1, 0.1, 0.1), e=(1, 0.2, -0.1))),
          L=('back', (0.400, 0.120, 0.650), dict(f=(0.55, 0.45, -0.70))), la=(0.110, -0.165, 0.265), lf=(26, 8, 0), lt=0, lk=(0.35, -1, 0.2), ra=(0.115, 0.190, 0.185), rf=(78, 16, 0), rt=-8, rk=(0.45, -1, -0.3), heft=0.8, wind=A(0, 1, -9), fl=16)
# falling, his coat opens like an octopus's mantle
FALL = key(AIR, hip=(-0.020, 0.015, 0.060), lean=(16, -6, -11), sp=(-4, 4, -5), ch=(9, 4, -9), nk=(6, 0, 12), hd=(8, 4, -3), R=('down', (0.415, 0.000, 0.610), dict(f=(0.80, -0.34, -0.62), p=(-1, 0, -0.1), e=(0.7, 0.8, 0.2), c=0.6)),
           L=('up', (0.430, 0.150, 0.800), dict(f=(0.55, 0.40, 0.75), p=(-0.9, -0.2, 0.3), e=(0.6, 0.6, -0.6))), la=(0.150, -0.150, 0.215), lf=(4, 14, 0), lk=(0.6, -1, 0.2), ra=(0.140, 0.120, 0.275), rf=(56, 30, 0), rt=0, rk=(0.8, -1, 0), wind=A(0, 1, 30), fl=62, fr=54)
add('JumpSquat', 20, [(0, SINK0), (4.6, SINK, 'out'), (6.6, key(SINK, hip=(0, -0.010, -0.100), lean=(20, -10, -3), sp=(-2, 0, 0), heft=0.1, R=('wide', (0.440, 0.010, 0.640), dict(f=(0.85, 0.05, -0.45), p=(-0.4, 0, -0.9), e=(0.6, 0.9, 0.1)))), 'in'), (8.4, THROW, 'lin'), (10.4, key(TOWED, hip=(0, -0.005, 0.032), sp=(-13, 3, 2), ch=(-9, 8, 4), hd=(-10, 4, -1), R=('reach', (0.250, -0.270, 0.930), dict(f=(0.12, -0.92, 0.38), p=(-1, 0, 0.1), e=(1, 0.2, -0.2)))), 'lin'), (13, TOWED, 'out'), (20, AIR, 'io')], air=True)


def adrift(n, kick, arm):
    """Hanging in the air is never still: a slow roll through him, his legs treading as if in water, the free arm trailing a wave."""
    def live(f, k):
        t = f / n
        k.update(lean=k['lean'] + A(4.0 * wave(t), 0, 2.5 * wave(t + 0.2)), ch=k['ch'] + A(4.0 * wave(t - 0.12), 3.0 * wave(t - 0.1), 0), hd=k['hd'] + A(2.5 * wave(t - 0.2), 0, 0),
                 la=k['la'] + A(0, kick * wave(2 * t), 0.5 * kick * wave(2 * t + 0.25)), ra=k['ra'] + A(0, -kick * wave(2 * t - 0.08), 0.5 * kick * wave(2 * t + 0.6)), Lat=k['Lat'] + A(0.4 * arm * wave(2 * t), arm * wave(t + 0.1), arm * wave(2 * t + 0.3)),
                 Lt=curls(2 * t, (6, 10, 16, 22, 28), (6, 9, 12, 15, 18)))
    return live


add('Air', 84, [(0, AIR)], loop=True, air=True, live=adrift(84, 0.045, 0.026))
add('Fall', 84, [(0, FALL)], loop=True, air=True, live=adrift(84, 0.030, 0.034))

TOUCH = S(hip=(-0.010, 0.000, -0.045), lean=(12, -8, -7), sp=(-2, 2, -2), ch=(8, -2, -8), nk=(4, 6, 6), hd=(9, 6, -2), la=(0.160, -0.105, 0.095), lf=(10, 14, 0), ra=(0.155, 0.085, 0.130), rf=(26, 44, 0), rt=-10,
          L=('up', (0.430, 0.130, 0.800), dict(f=(0.6, 0.35, 0.75), e=(0.6, 0.6, -0.6))), plant=1.0, Rtip=TIP, heft=0.0, wind=A(0, 0, 26), fl=62, fr=50)
FOLD = key(TOUCH, hip=(-0.020, 0.045, -0.215), lean=(33, -12, -6), sp=(12, -4, -4), ch=(14, -8, -6), nk=(-4, 8, 6), hd=(17, 6, -2), la=(0.165, -0.105, 0.085), lf=(0, 18, 0), ra=(0.160, 0.085, 0.085), rf=(4, 50, 0), rt=0, lk=(0.9, -1, 0), rk=(1.1, -0.7, 0),
           L=('wide', (0.420, -0.060, 0.640), dict(f=(0.8, -0.5, -0.5))), wind=A(0, 0, 3), fl=34, fr=20)
SHOVE = key(FOLD, hip=(-0.005, 0.020, -0.095), lean=(24, -8, -3), sp=(10, 0, 2), ch=(14, -8, -6), nk=(2, 6, 2), hd=(14, 8, 0), lk=(0.6, -1, 0), rk=(1.0, -0.8, 0), L=('hang', (0.380, 0.020, 0.560), dict(f=(0.3, -0.3, -1))), wind=STILL, fl=40, fr=0)
add('Land', 36, [(0, TOUCH), (3, key(FOLD, ch=TOUCH['ch'], nk=TOUCH['nk'], hd=TOUCH['hd'], Lat=(0.435, 0.060, 0.760), hip=(-0.015, 0.035, -0.180)), 'out'), (6, FOLD, 'out'), (11, key(FOLD, hip=(-0.018, 0.040, -0.200), ch=(18, -8, -6), hd=(20, 6, -2), Lat=(0.410, -0.050, 0.560)), 'io'),
                 (20, SHOVE, 'io'), (28, key(G, hip=STANCE['hip'] + A(0, -0.016, 0.006), sp=(-14, 3, 14), ch=(10, -11, -4), nk=(16, 4, -6), hd=(6, 10, 2), Lat=(0.360, 0.150, 0.610), fl=50), 'io'), (36, G, 'io')])


# --- His cloak tentacles --------------------------------------------------------------------------------------------------
HIP_R, HIP_L, BACK_R, BACK_L = (-0.055, 0.045, 0.520), (0.055, 0.045, 0.520), (-0.050, 0.060, 0.750), (0.050, 0.060, 0.750)      # where one can come out from: under the coat, or the collar


def tent(**out):
    """Overrides for a key pose: t1..t4 = (how far out, [points, root to tip, in the space he stands in], which way its suckers face)."""
    import gear
    P, g, F = gear.STOW.copy(), np.zeros(4), gear.TFACE.copy()
    for n, (size, pts, *face) in out.items():
        i = int(n[1]) - 1
        P[i], g[i] = curve(np.array(pts, float), 6), size
        if face:
            F[i] = face[0]
    return dict(Tpath=P, Tg=g, Tface=F)



def mvs(move, name, keys, total=None, at=None, live=None, **kw):
    """The clip for a move: as long as the move, its blow on the move's own frame. 'away:<move>': the same move done without the anchor.
    Whatever its keys say, a blow runs up through him (chain) and he sinks into his stance before he straightens up in it (settled)."""
    m = MOVES.get(move.removeprefix('away:'))
    n = total or m['total']
    hit = impact(m) if at is None else at
    keys = [(*k, 'io')[:3] for k in keys]
    if 'taunt' not in move and keys[1][2] == 'io':
        keys[1] = (*keys[1][:2], 'out')                         # (he answers the button at once)
    keys = settled(keys)
    links = chain(keys, hit, n)

    def last(f, k):
        links(f, k)
        if live:
            live(f, k)
    add(name, n, keys, live=last, **kw)
    CLIP_OF[move] = ('Scourge_' + name, round(hit / n, 4))


LEAD = {'hip': 1.8, 'lean': 1.6, 'la': 2.0, 'ra': 1.6, 'lf': 2.0, 'rf': 1.6, 'sp': 1.0, 'ch': 0.5}      # frames each is ahead of his hands on the way to a blow
LAG = {'nk': 1.0, 'hd': 1.8, 'hat': 2.4, 'sp': 0.5, 'ch': 1.0, 'fl': 2.0, 'fr': 2.0}                    # and behind his hips after it


def chain(keys, hit, n):
    """Boots, hips, waist, chest, then his hands on the hit itself; his head and hat catch up after."""
    def live(f, k):
        if f < hit:
            for q, d in LEAD.items():
                k[q] = pose_at(keys, min(f + d * min(1, f / 3), hit))[q] + 0.0
        elif f > hit:
            for q, d in LAG.items():
                k[q] = pose_at(keys, max(f - d * min(1, (n - f) / 6), hit))[q] + 0.0
    return live


def settled(keys):
    """A long last slide home, broken in two: he comes in low, his weight a little past it, and rises into the pose."""
    (a, *_), (b, end, *_) = keys[-2], keys[-1]
    if b - a < 9:
        return keys
    low = key(end, hip=end['hip'] + A(0.004, -0.008, -0.020), lean=end['lean'] + A(3, 0, 0), ch=end['ch'] + A(3, 0, 0), hd=end['hd'] + A(4, 0, 0), fl=end['fl'] + 10)
    return [*keys[:-1], (a + 0.58 * (b - a), low, 'io'), (b, end, 'io')]


def an(at, f, p=(-1, 0, -0.1), e=(0.8, 0.6, -0.1), **k):
    """The anchor's arm: his wrist, and the way the anchor points from it."""
    return ('hang', at, dict(f=tuple(f), p=tuple(p), e=tuple(e), **k))


def arm(at, f, p=(-1, 0, -0.1), e=(0.7, 0.8, -0.1), **k):
    """The free one (or the right one with nothing in it)."""
    return ('hang', at, dict(f=tuple(f), p=tuple(p), e=tuple(e), **k))


def to(at, f, p=(-1, 0, 0), e=(1, 0.3, -0.3), **k):
    """Either one aimed at a place in the world, whatever his chest is doing: for the blow itself."""
    return ('reach', at, dict(f=tuple(f), p=tuple(p), e=tuple(e), w=1.0, **k))


BARE = dict(Rg=0.0, heft=0.0, plant=0.0)                       # his right one with nothing in it
LONG, COILED, WHIP = (2, 3, 4, 5, 6), (14, 26, 38, 48, 56), (-6, -8, -10, -14, -20)       # a tentacle's curl: out straight, rolled up, bent back by its own speed
FLAT = dict(la=(0.150, -0.095, 0.085), lf=(0, 16, 0), lt=0, lw=0, ra=(0.152, 0.075, 0.085), rf=(0, 48, 0), rt=0, rw=0, lk=(0.45, -1, 0), rk=(0.9, -0.8, 0))     # his boots as he stands
def feet_(l, r, lf=(0, 14, 0), rf=(0, 40, 0), **k):
    """Both boots flat: how far out and how far forward (-y) each is."""
    return dict(FLAT, la=(l[0], l[1], 0.085), ra=(r[0], r[1], 0.085), lf=lf, rf=rf) | k


STEP = feet_((0.120, -0.230), (0.140, 0.150), ra=on_point(0.140, 0.120, 14), rf=(14, 34, 0))           # a stride into it, up on the right boot's point


def later(b, a, *parts):
    """Key pose b with these parts of it still where a has them (what drags)."""
    return key(b, **{q: a[q] for q in parts})
