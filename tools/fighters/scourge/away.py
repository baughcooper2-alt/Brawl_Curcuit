"""Getting about without the anchor (it is out on its chain): no weight, no bones. He stands taller, his cloak tentacles do his walking for him, and everything about him
drifts. Registered under the game's 'away:' states; what's missing here (hits, dodges, ledges...) is his usual clip with nothing in the hand."""
import clips
from basics import *
from clips import CLIPS
from hurt import HOLDING, HOOKED, ONFACE

# --- Standing: upright, both arms loose, his weight wandering --------------------------------------------------------------------
E = S(**BARE, hip=(0.010, 0.010, 0.004), lean=(-2, 0, 0), sp=(-12, 2, 8), ch=(-4, -8, -2), nk=(20, 6, -6), hd=(-2, 12, 3), L=arm((0.395, 0.010, 0.660), (0.55, -0.45, -0.70), (-0.6, 0, -0.8)), R=arm((0.400, -0.050, 0.650), (0.60, -0.55, -0.60), (-0.6, 0, -0.8)), Lt=(6, 14, 24, 34, 42), Rt=(6, 14, 24, 34, 42), fl=54, wind=A(3, 2, 0.4), **feet_((0.125, -0.085), (0.130, 0.065), rf=(0, 44, 0)))
SOFT = lambda t, r=1.0: dict(Lt=curls(t, (6, 14, 24, 34, 42), r * A(9, 13, 16, 18, 20)), Rt=curls(t + 0.4, (6, 14, 24, 34, 42), r * A(9, 13, 16, 18, 20)))


def drift(f, k):
    """Standing in a current: it takes his hips, then his chest, then his arms, then the tips."""
    t = f / 200
    w = lambda d=0.0: wave(t - d)
    v = lambda d=0.0: wave(2 * t - d)
    k.update(hip=k['hip'] + A(0.016 * w(), 0.010 * v(0.1), 0.007 * v()), lean=k['lean'] + A(2.0 * v(0.05), 3 * w(0.05), -2.6 * w()), sp=k['sp'] + A(2.0 * v(0.12), 2 * w(0.1), 3.0 * w(0.06)), ch=k['ch'] + A(3.0 * v(0.2), 3 * w(0.16), 3.0 * w(0.14)), nk=k['nk'] + A(-3.0 * v(0.24), 0, -2.5 * w(0.2)),
             hd=k['hd'] + A(1.5 * v(0.3), 2.5 * w(0.25), 0), Lat=k['Lat'] + A(0.012 * w(0.2), 0.022 * w(0.24), 0.026 * v(0.3)), Rat=k['Rat'] + A(0.012 * w(0.45), 0.022 * w(0.5), 0.026 * v(0.62)), **SOFT(2 * t - 0.35))


add('AwayIdle', 200, [(0, E)], loop=True, live=drift)

# --- Walking: hands behind his back, tentacles pull him along the deck, two and two, and he doesn't lift a boot ---------------------
CLASP = dict(L=('back', (0.130, 0.200, 0.560), dict(f=(-0.75, 0.05, -0.65), p=(0, -0.9, 0.2), e=(1, 0.25, 0))), R=('back', (0.140, 0.215, 0.540), dict(f=(-0.75, 0.05, -0.65), p=(0, -0.9, 0.2), e=(1, 0.25, 0))), Lt=(10, 20, 30, 40, 46), Rt=(10, 20, 30, 40, 46))
LEGS_ = (0.0, 0.5, 0.25, 0.75)                                  # when each of the four takes hold, in the cycle
SIDE = (1, -1, 1, -1)


def strut(u, side, wide, ahead, stride, duty, lift, z0=0.44, y0=0.03):
    """One cloak tentacle walking: takes hold ahead, hauls the deck back past him, peels off tip last and swings over. (points root to tip, how it faces)"""
    u = u % 1.0
    if u < duty:
        y, z = -ahead + stride * u / duty, 0.022
        peel = max(0.0, (u / duty - 0.72) / 0.28)
    else:
        q = (u - duty) / (1 - duty)
        e = q * q * (3 - 2 * q)
        y, z, peel = -ahead + stride * (1 - e), 0.022 + lift * np.sin(np.pi * q) ** 1.2, 1 - q
    x = side * wide
    knee = 0.205 + 0.55 * z - 0.03 * peel                         # (down inside his coat and out under its hem)
    root = A(side * 0.055, y0, z0)
    return [root, A(side * wide * 0.40, y0 * 0.5 + 0.10 * y, 0.335), A(x * 0.86, 0.42 * y, knee), A(x * 1.08, 0.76 * y, 0.115 + 0.75 * z), A(x, y, z + 0.010 + 0.05 * peel), A(x * 0.94, y - 0.09 + 0.13 * peel, z + 0.05 * (1 - peel) * (u > duty) + 0.10 * peel ** 2)]


GLIDE = key(E, hip=(0, -0.010, 0.030), lean=(4, 0, 0), sp=(-14, 0, 4), ch=(-6, -4, 0), nk=(16, 4, -4), hd=(0, 10, 2), wind=A(1, 9, 0), fl=30, fr=16, **CLASP, la=(0.085, -0.020, 0.100), lf=(16, 10, 0), lt=0, ra=(0.090, 0.030, 0.105), rf=(24, 18, 0))


def pulled(n, stride, wide, ahead, duty, lift, surge, phases=LEGS_, z=0.0):
    def live(f, k):
        t = f / n
        k.update(tent(**{f't{i + 1}': (1.15, strut(t + p, SIDE[i], wide[i], ahead, stride, duty, lift), A(0, 0.35, -1)) for i, p in enumerate(phases)}))
        c = 2 * t - 0.12                                         # (two pulls a cycle: he surges on each, the rest of him a beat behind)
        k.update(hip=k['hip'] + surge * A(0.4 * wave(t), -1.0 * wave(c), 0.55 * wave(c + 0.2)) + A(0, 0, z), lean=k['lean'] + surge * A(110 * wave(c + 0.08), 0, 60 * wave(t)), ch=k['ch'] + surge * A(-90 * wave(c - 0.06), 90 * wave(t - 0.1), 0), nk=k['nk'] + surge * A(-60 * wave(c - 0.14), 0, 0), hd=k['hd'] + surge * A(50 * wave(c - 0.2), 0, 0),
                 la=k['la'] + surge * A(0, 1.6 * wave(c - 0.15), 0), ra=k['ra'] + surge * A(0, 1.8 * wave(c - 0.22), 0), Lt=k['Lt'] + A(3, 5, 7, 9, 10) * wave(2 * t), Rt=k['Rt'] + A(3, 5, 7, 9, 10) * wave(2 * t + 0.3))
    return live


WALK_AWAY, JOG_AWAY, RUN_AWAY, CRAWL_AWAY = 0.62, 0.94, clips.SPRINT, 0.655     # metres a loop
add('AwayWalk', 96, [(0, GLIDE)], loop=True, air=True, live=pulled(96, 0.62 * 0.62, (0.20, 0.20, 0.29, 0.29), 0.24, 0.62, 0.10, 0.022))

# --- Trotting: all six under him, up and down like a crab in a hurry -------------------------------------------------------------------
SHUFFLE = key(GLIDE, hip=(0, -0.020, 0.010), lean=(12, 0, 0), sp=(-6, 0, 0), ch=(-2, -4, 0), nk=(4, 4, -2), hd=(2, 8, 2), L=arm((0.400, 0.050, 0.640), (0.7, 0.2, -0.6)), R=arm((0.405, 0.030, 0.640), (0.7, 0.2, -0.6)), wind=A(0, 14, 0), fl=36, fr=30)
TROT = pulled(40, 0.94 * 0.5, (0.17, 0.17, 0.30, 0.30), 0.24, 0.5, 0.13, 0.026, (0.0, 0.5, 0.34, 0.84))


def shuffle(f, k):
    t = f / 40
    TROT(f, k)
    b = abs(np.sin(TAU * t)) ** 0.8                              # (a bounce off each pull)
    for s, U, p in (('l', 'L', 0.17), ('r', 'R', 0.67)):         # his boots make five and six
        u = (t + p) % 1.0
        y, z, pt = 0.0, 0.085, 0.0
        if u < 0.5:
            y = -0.20 + 0.94 * u
            pt = 24 * max(0, u / 0.5 - 0.6) / 0.4
            z = 0.085 + 0.05 * pt / 24
        else:
            q = (u - 0.5) / 0.5
            y, z, pt = 0.27 - 0.47 * q * q * (3 - 2 * q), 0.135 * (1 - q) + 0.085 * q + 0.075 * np.sin(np.pi * q), 24 * (1 - q) - 10 * q
        k[s + 'a'], k[s + 'f'] = A(0.090, y, z), A(pt, 10 if s == 'l' else 18, 0)
    k.update(hip=k['hip'] + A(0, 0, -0.030 + 0.050 * b), Lat=k['Lat'] + A(0.02 * wave(2 * t - 0.2), 0.03 * wave(t), 0.05 * wave(2 * t - 0.3)), Rat=k['Rat'] + A(0.02 * wave(2 * t - 0.25), -0.03 * wave(t), 0.05 * wave(2 * t - 0.36)), **SOFT(2 * t - 0.45, 1.3))


add('AwayJog', 40, [(0, SHUFFLE)], loop=True, live=shuffle)

# --- Flat out: one tentacle on his hat, the rest of him flapping behind it -----------------------------------------------------------------
def scoot(f, k):
    """His own run (clips.py's, quickened) with the anchor gone: lighter, bent further, everything he has streaming out behind."""
    n = 20
    t = f / n
    b = clips.sprint(t)
    for q in ('hip', 'lean', 'sp', 'ch', 'nk', 'hd', 'la', 'lf', 'lt', 'lk', 'ra', 'rf', 'rt', 'rk'):
        k[q] = b[q].copy() if isinstance(b[q], np.ndarray) else b[q]
    k.update(lean=k['lean'] * A(1, 0.5, 0.4) + A(8, 0, 0), sp=k['sp'] * A(1, 0.4, 0.3), ch=k['ch'] * A(0.6, 0.5, 0.3) + A(0, 5 * wave(t), 0), nk=k['nk'] + A(-6, 0, 0), hip=k['hip'] + A(0, 0, 0.012), hd=k['hd'] * A(1, 0.4, 0.3) + A(0, 8, 2), hat=A(4 * wave(2 * t), 0, 3 * wave(t)))
    s = lambda d: wave(2 * t - d)
    c = lambda d: wave(t - d)
    out = {}
    for i, (x, z, y, d) in enumerate(((0.16, 0.42, 0.62, 0.0), (0.17, 0.36, 0.58, 0.37), (0.10, 0.80, 0.60, 0.62), (0.12, 0.70, 0.66, 0.21))):
        sd = SIDE[i]
        hi = z > 0.6
        root = A(sd * 0.05, 0.05, 0.75 if hi else 0.50)
        amp = 0.055
        out[f't{i + 1}'] = (1.0, [root] + [root + (A(sd * x, y, z) - root) * q + A(sd * 0.5 * amp * q * c(d + 0.7 * q), 0, (0.10 * np.sin(np.pi * q) if hi else 0) + amp * (0.4 + 1.2 * q) * s(d + 0.75 * q)) for q in (0.22, 0.42, 0.62, 0.82, 1.0)], A(0, 0, -1))
    k.update(tent(**out))


RUNNING = key(E, L=('head', (0.190, -0.110, 0.990), dict(f=(-0.55, 0.15, 0.80), p=(-0.5, 0.6, 0.1), e=(1, 0.2, -0.4))), Lt=(10, 20, 30, 38, 44), R=arm((0.400, 0.170, 0.700), (0.45, 0.88, 0.05)), Rt=LONG, wind=A(0, 26, 0), fl=30, fr=30)
add('AwaySprint', 20, [(0, RUNNING)], loop=True, live=lambda f, k: (scoot(f, k), k.update(Rt=curls(2 * f / 20, (2, 3, 4, 6, 8), (8, 12, 16, 20, 22)), Rat=k['Rat'] + A(0.02 * wave(2 * f / 20), 0, 0.05 * wave(2 * f / 20 - 0.2)))))
R0 = clips.sprint(0.0)
RUN0_ = key(RUNNING, **{q: R0[q] for q in ('hip', 'lean', 'sp', 'ch', 'nk', 'hd', 'la', 'lf', 'lt', 'lk', 'ra', 'rf', 'rt', 'rk')})
NOW = tent(**{f't{i + 1}': (0.25, [A(SIDE[i] * 0.05, 0.05, z)] + [A(SIDE[i] * (0.05 + 0.10 * q), 0.05 + 0.45 * q, z - 0.10 * q) for q in (0.2, 0.4, 0.6, 0.8, 1.0)]) for i, z in enumerate((0.50, 0.50, 0.75, 0.75))})
OUT_ = NOW | dict(Tg=np.ones(4))
add('AwayDash', 11, [(0, key(LEAVE, **BARE, R=arm((0.330, 0.130, 0.560), (0.3, 0.8, -0.4)), L=('head', (0.215, -0.170, 0.960), dict(f=(-0.45, 0.05, 0.85), p=(-0.6, 0.5, 0.2), e=(1, -0.1, -0.5))), Lt=(10, 20, 30, 38, 44), **NOW)),
                     (4, key(COIL, **BARE, R=arm((0.380, 0.180, 0.620), (0.3, 0.95, -0.1)), Rt=LONG, L=('head', (0.190, -0.110, 0.990), dict(f=(-0.55, 0.15, 0.80), p=(-0.5, 0.6, 0.1), e=(1, 0.2, -0.4))), Lt=(10, 20, 30, 38, 44), **OUT_), 'out'), (8, key(RUN0_, hip=(0, -0.030, -0.020), la=(0.085, -0.260, 0.170), lf=(-8, 8, 0), ra=(0.100, 0.260, 0.190), rf=(68, 12, 0), rt=-24, **OUT_), 'out'), (11, key(RUN0_, **OUT_), 'in')])
# he stops on all of them at once, like a hand slapped on a table
CLAW = tent(t1=(1.0, [(0.055, 0.03, 0.44), (0.16, -0.10, 0.45), (0.24, -0.26, 0.30), (0.26, -0.38, 0.12), (0.26, -0.46, 0.025), (0.25, -0.56, 0.025)], A(0, 0.3, -1)), t2=(1.0, [(-0.055, 0.03, 0.44), (-0.17, -0.06, 0.45), (-0.27, -0.18, 0.30), (-0.30, -0.28, 0.12), (-0.31, -0.36, 0.025), (-0.32, -0.46, 0.025)], A(0, 0.3, -1)),
            t3=(1.0, [(0.05, 0.05, 0.75), (0.16, 0.20, 0.86), (0.26, 0.34, 0.84), (0.34, 0.44, 0.74), (0.40, 0.54, 0.70), (0.46, 0.64, 0.74)]), t4=(1.0, [(-0.05, 0.05, 0.75), (-0.16, 0.20, 0.82), (-0.27, 0.32, 0.76), (-0.36, 0.40, 0.64), (-0.44, 0.48, 0.58), (-0.52, 0.56, 0.60)]))
add('AwaySkid', 44, [(0, key(HEELS, **BARE, L=arm((0.420, 0.040, 0.820), (0.7, 0.1, 0.7)), R=arm((0.420, 0.080, 0.760), (0.7, 0.4, 0.5)), Lt=WHIP, Rt=WHIP, **CLAW)), (6, key(HEELS, **BARE, hip=(0, 0.110, -0.150), lean=(-17, -8, 0), L=arm((0.400, -0.180, 0.760), (0.5, -0.8, 0.2)), R=arm((0.410, -0.140, 0.700), (0.6, -0.7, 0.2)), Lt=LONG, Rt=LONG, **CLAW), 'out'),
                     (16, key(E, hip=(0, -0.040, -0.110), lean=(16, 0, 0), sp=(4, 0, 0), ch=(6, -4, 0), nk=(0, 6, 0), hd=(6, 10, 0), L=arm((0.380, -0.180, 0.640), (0.4, -0.8, -0.3)), R=arm((0.390, -0.150, 0.620), (0.5, -0.8, -0.3)), wind=A(0, -6, 0), **(CLAW | dict(Tg=A(0.9, 0.9, 0.8, 0.8)))), 'io'),
                     (27, key(E, hip=(0.01, 0.024, -0.012), lean=(-4, 0, 0), nk=(24, 6, -6), **(NOW | dict(Tg=A(0.35, 0.35, 0.2, 0.2)))), 'io'), (34, key(E, **(NOW | dict(Tg=np.zeros(4)))), 'io'), (44, E, 'io')])

# --- Crawling: flat on his belly, hauled along by an arm, then a tentacle, then the other arm... one of them over the top of his head --------------
BELLY = key(E, turn=(84, 0, 0), sit=1, headw=0, hip=(0, 0, 0), lean=(0, 0, 0), sp=(-8, 0, 0), ch=(-14, 0, 0), nk=(-34, 0, 0), hd=(-30, 0, 0), hat=(-8, 0, 0), la=(0.120, 0.020, 0.090), lf=(70, 14, 0), ra=(0.130, 0.000, 0.110), rf=(66, 22, 0), fl=8, fr=8, wind=A(0, 6, 0))
FLOORED = 0.115                                                  # (his chest's height, flat out)


def slither(n, going):
    def grab(u, x, near, far, lift, duty=0.55):
        """Where a limb's tip is: out ahead of him, hauled back beside him, over again."""
        u = u % 1.0
        if u < duty:
            return A(x, -far + (far - near) * u / duty, 0.03)
        q = (u - duty) / (1 - duty)
        e = q * q * (3 - 2 * q)
        return A(x, -near - (far - near) * e, 0.03 + lift * np.sin(np.pi * q))

    def live(f, k):
        t = f / n if going else 0.10
        s = f / n
        g = 1.0 if going else 0.0
        T = {}
        for i, (p, x, near, far, lift) in enumerate(((0.33, 0.27, 0.42, 0.78, 0.10), (0.83, -0.30, 0.38, 0.74, 0.10), (0.58, 0.07, 0.62, 0.98, 0.30), (0.08, -0.40, 0.10, 0.46, 0.09))):
            q = grab(t + p, x, near, far, lift)
            hi = i == 2                                          # (this one comes over the top of his head)
            root = A(SIDE[i] * 0.05, -0.33 if hi else -0.06, 0.20 if hi else 0.16)
            up = 0.36 if hi else 0.20
            T[f't{i + 1}'] = (1.0, [root, root + A(SIDE[i] * 0.06, -0.05, 0.08 if not hi else 0.20)] + [root + (q - root) * a + A(0, 0, up * np.sin(np.pi * a) ** 0.8 * (1 if hi else 0.8)) for a in (0.42, 0.66, 0.86)] + [q + A(0, -0.09, 0.0)], A(0, 0.3, -1))
        P = tent(**T)
        k.update(P)
        for U, p, m in (('L', 0.0, 1), ('R', 0.5, 1)):          # his arms, given on the floor
            q = grab(t + p, 0.27, 0.28, 0.64, 0.12)
            k[U + 'w'] = 1.0
            k[U + 'at'] = to_body(A(q[0], q[1] + 0.02, q[2] + 0.02))
            k[U + 'f'], k[U + 'p'], k[U + 'e'] = to_body(A(0.05, -1, 0.0), True), to_body(A(-0.15, 0, -1), True), to_body(A(1, 0.4, 0.5), True)
            k[U + 't'] = curls(2 * t + p, (-4, 0, 6, 12, 18), (8, 10, 12, 14, 16))
        w = wave
        k.update(lean=k['lean'] + A(0, 0, g * 7 * w(t + 0.05)), sp=k['sp'] + A(3 * g * w(2 * t), 0, -g * 8 * w(t)), ch=k['ch'] + A(-3 * g * w(2 * t - 0.1) + 1.5 * w(s), 0, g * 7 * w(t - 0.1)), hd=k['hd'] + A(2 * w(s), g * 6 * w(t) + 3 * w(s + 0.3), 0), off=k['off'] + A(0, -0.020 * g * w(4 * t), 0),
                 la=k['la'] + g * A(0.03 * w(t), 0, 0.02 * w(t)), ra=k['ra'] + g * A(-0.03 * w(t), 0, -0.02 * w(t)))
    return live


def to_body(v, turn=False):
    """A place (or a direction) on the floor, in the numbers of a body lying on its front (undoes BELLY's turn about its middle)."""
    from poser import eul
    R, piv = eul(BELLY['turn']), BELLY['piv']
    return R.T @ v if turn else R.T @ (v - piv - A(0, 0, FLOORED - 0.42 + 0.02)) + piv


add('AwayCrawl', 43, [(0, BELLY)], loop=True, live=slither(43, True))      # (played by the clock: CRAWL_AWAY in 43 frames is moves.py's crawlSpeed)
add('AwayCrouch', 120, [(0, BELLY)], loop=True, live=slither(120, False))


# --- Off the deck without it: he goes up like something let go under water ---------------------------------------------------------------------
FLOAT = key(AIR, **BARE, hip=(0, 0.030, 0.020), lean=(8, -4, 4), sp=(-10, 0, 3), ch=(-8, -2, 4), nk=(10, 4, -4), hd=(2, 8, 0), L=arm((0.430, 0.040, 0.800), (0.80, 0.25, 0.30)), R=arm((0.430, 0.080, 0.780), (0.80, 0.35, 0.20)), Lt=(4, 8, 12, 16, 20), Rt=(4, 8, 12, 16, 20), fl=22, fr=18)
SINKING = key(FALL, **BARE, hip=(0, 0.015, 0.060), lean=(10, -2, 2), sp=(-6, 0, 2), ch=(4, 0, 2), nk=(8, 2, 0), hd=(8, 6, 0), L=('up', (0.420, 0.060, 0.900), dict(f=(0.45, 0.25, 0.85), e=(0.6, 0.6, -0.6))), R=('up', (0.420, 0.100, 0.880), dict(f=(0.45, 0.35, 0.80), e=(0.6, 0.6, -0.6))), fl=62, fr=58)


def floating(n, kick, r):
    both = adrift(n, kick, r)

    def live(f, k):
        both(f, k)
        t = f / n
        k.update(Rat=k['Rat'] + A(0.4 * r * wave(2 * t + 0.4), r * wave(t + 0.5), r * wave(2 * t + 0.72)), Rt=curls(2 * t + 0.4, (6, 10, 16, 22, 28), (7, 10, 13, 16, 19)), Lt=curls(2 * t, (6, 10, 16, 22, 28), (7, 10, 13, 16, 19)))
    return live


add('AwayAir', 84, [(0, FLOAT)], loop=True, air=True, live=floating(84, 0.050, 0.036))
add('AwayFall', 84, [(0, SINKING)], loop=True, air=True, live=floating(84, 0.034, 0.042))
DUCK = key(SINK, **BARE, hip=(0, 0.020, -0.200), lean=(32, 0, 0), sp=(10, 0, 0), ch=(14, 0, 0), nk=(-16, 4, 0), L=arm((0.380, 0.180, 0.640), (0.4, 0.8, -0.4)), R=arm((0.380, 0.180, 0.640), (0.4, 0.8, -0.4)), Lt=COILED, Rt=COILED, wind=A(0, 0, 8))
SHOOT = key(TOWED, **BARE, lean=(-6, -2, 2), sp=(-14, 0, 2), ch=(-12, 0, 2), hd=(-12, 6, 0), L=arm((0.300, 0.060, 0.480), (0.15, 0.2, -1)), R=arm((0.300, 0.080, 0.480), (0.15, 0.25, -1)), Lt=LONG, Rt=LONG)
add('AwayJump', 20, [(0, key(DUCK, hip=(0, 0.01, -0.110), lean=(18, 0, 0))), (4.6, DUCK, 'out'), (8.4, key(THROW, **BARE, L=arm((0.340, 0.120, 0.540), (0.3, 0.4, -0.9)), R=arm((0.340, 0.120, 0.540), (0.3, 0.4, -0.9))), 'in'), (12, SHOOT, 'out'), (20, FLOAT, 'io')], air=True)
add('AwayDoubleJump', 24, [(0, key(FLOAT, lean=(14, 0, 0))), (5, key(FLOAT, hip=(0, 0.020, 0.020), lean=(30, 0, 0), sp=(20, 0, 0), ch=(16, 0, 0), nk=(0, 4, 0), hd=(12, 6, 0), L=arm((0.330, -0.200, 0.700), (0.1, -0.7, 0.4)), R=arm((0.330, -0.200, 0.700), (0.1, -0.7, 0.4)), Lt=COILED, Rt=COILED, la=(0.140, -0.190, 0.300), lf=(20, 10, 0), lw=0, lk=(0.8, -1, 0.3), ra=(0.150, -0.110, 0.290), rf=(30, 14, 0), rw=0, fl=58, fr=54, wind=A(0, 0, 14)), 'out'),
                            (9, key(SHOOT, hip=(0, 0.01, 0.060), fl=0, fr=0, wind=A(0, 0, -30)), 'hit'), (13, key(SHOOT, hip=(0, 0.02, 0.050), lean=(0, 0, 2), wind=A(0, 0, -16))), (24, FLOAT, 'io')], air=True)
add('AwayLand', 30, [(0, key(TOUCH, **BARE, lean=(10, 0, 0), L=('up', (0.430, 0.080, 0.840), dict(f=(0.6, 0.3, 0.75), e=(0.6, 0.6, -0.6))), R=('up', (0.430, 0.100, 0.820), dict(f=(0.6, 0.35, 0.75), e=(0.6, 0.6, -0.6))))), (4, key(FOLD, **BARE, hip=(0, 0.030, -0.170), lean=(26, 0, 0), sp=(8, 0, 0), ch=(10, 0, 0), hd=(12, 6, 0), L=arm((0.430, -0.080, 0.680), (0.8, -0.4, 0.1)), R=arm((0.430, -0.060, 0.660), (0.8, -0.4, 0.1)), Lt=LONG, Rt=LONG), 'out'),
                       (13, key(E, hip=(0, 0.016, -0.080), lean=(14, 0, 0), sp=(-2, 0, 4), ch=(6, -4, 0), nk=(10, 6, 0), hd=(6, 10, 0)), 'io'), (21, key(E, hip=(0.01, -0.004, 0.010), nk=(22, 6, -8)), 'io'), (30, E, 'io')])
add('AwayTurn', 11, [(0, key(E, hip=(0.02, 0.02, -0.050), lean=(2, -30, -6), sp=(-10, -16, 4), ch=(0, -20, -4), nk=(14, 26, 0), hd=(2, 26, 2), L=arm((0.360, -0.200, 0.700), (0.2, -0.9, -0.2)), R=arm((0.420, 0.160, 0.700), (0.6, 0.7, 0.1)), Lt=LONG, Rt=LONG)), (6, key(E, hip=(-0.01, 0.0, -0.030), lean=(2, 10, 2), ch=(-2, 6, 0), L=arm((0.420, 0.120, 0.720), (0.8, 0.5, 0))), 'io'), (11, E, 'io')])
add('AwayCrouchDown', 10, [(0, key(E, hip=(0, 0.010, -0.140), lean=(30, 0, 0), sp=(6, 0, 0), ch=(8, 0, 0), nk=(-10, 4, 0), hd=(6, 8, 0), L=arm((0.340, -0.240, 0.540), (0.2, -0.8, -0.5)), R=arm((0.340, -0.240, 0.540), (0.2, -0.8, -0.5)))), (5, key(BELLY, turn=(56, 0, 0), nk=(-24, 0, 0), hd=(-12, 0, 0), hat=(0, 0, 0), la=(0.130, 0.060, 0.120), lf=(40, 14, 0), ra=(0.140, 0.020, 0.150), rf=(40, 22, 0), L=('up', (0.260, -0.200, 0.900), dict(f=(0.1, -0.6, 0.8))), R=('up', (0.260, -0.200, 0.900), dict(f=(0.1, -0.6, 0.8)))), 'in'),
                             (7, key(BELLY, hd=(-18, 0, 0), L=('up', (0.270, -0.060, 1.020), dict(f=(0.1, 0, 1), p=(0, -1, 0))), R=('up', (0.270, -0.060, 1.020), dict(f=(0.1, 0, 1), p=(0, -1, 0)))), 'in'), (10, key(BELLY, L=('up', (0.270, -0.060, 1.020), dict(f=(0.1, 0, 1), p=(0, -1, 0))), R=('up', (0.270, -0.060, 1.020), dict(f=(0.1, 0, 1), p=(0, -1, 0)))), 'out')])
add('AwayCrouchUp', 10, [(0, key(BELLY, turn=(66, 0, 0), L=('up', (0.270, -0.060, 1.020), dict(f=(0.1, 0, 1), p=(0, -1, 0))), R=('up', (0.270, -0.060, 1.020), dict(f=(0.1, 0, 1), p=(0, -1, 0))))), (4, key(E, hip=(0, 0.02, -0.160), lean=(34, 0, 0), nk=(-6, 6, 0), hd=(6, 8, 0), L=arm((0.340, -0.240, 0.500), (0.2, -0.7, -0.7)), R=arm((0.340, -0.240, 0.500), (0.2, -0.7, -0.7))), 'io'), (10, E, 'out')])
HANGING = key(HOOKED, **BARE, hip=(0, 0.020, -0.050), lean=(-4, 0, 4), sp=(-6, 0, 4), ch=(-6, 0, 4), nk=(8, 4, -4), hd=(-12, 8, 0), L=to((0.080, -0.270, 1.020), (-0.05, -0.55, 0.85), (0, -0.85, -0.5), (1, 0.1, -0.3)), R=arm((0.390, 0.040, 0.560), (0.2, -0.1, -1)), Lt=(2, 10, 26, 40, 40), Rt=(6, 10, 14, 18, 22))
add('AwayLedgeHang', 120, [(0, HANGING)], loop=True, air=True, live=lambda f, k: k.update(hip=k['hip'] + A(0.010 * wave(f / 120), 0.012 * wave(f / 120 + 0.2), 0), lean=k['lean'] + A(2.5 * wave(f / 120), 0, 3 * wave(f / 120 + 0.05)), hd=k['hd'] + A(2 * wave(f / 120 - 0.2), 0, 0), la=k['la'] + A(0, 0.035 * wave(f / 120 - 0.1), 0), ra=k['ra'] + A(0, 0.045 * wave(f / 120 - 0.16), 0)))
add('AwayLedgeCatch', 12, [(0, key(HANGING, hip=(0, 0.060, 0.040), lean=(-24, 0, 4), la=(0.120, -0.240, 0.230), ra=(0.120, -0.170, 0.200), wind=A(0, 0, 20))), (4, key(HANGING, hip=(0, 0.030, -0.080), lean=(6, 0, 4), la=(0.110, 0.050, 0.130), ra=(0.120, 0.140, 0.180)), 'io'), (9, key(HANGING, hip=(0, 0.040, 0.015), lean=(12, 4, 2), la=(0.115, 0.110, 0.170), ra=(0.120, 0.190, 0.220)), 'io'), (12, HANGING, 'io')], air=True)
add('AwayGrabHold', 40, [(0, key(HOLDING, **BARE, R=arm((0.390, 0.150, 0.640), (0.5, 0.7, -0.5)))), (20, key(HOLDING, **BARE, hip=(0.01, 0.016, -0.058), hd=(2, 22, 0), Lt=(12, 28, 44, 54, 60), Rt=(12, 20, 30, 40, 46), R=arm((0.390, 0.150, 0.640), (0.5, 0.7, -0.5))))], loop=True)
