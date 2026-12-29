"""Kurenai's states: her stance, how she gets about, and everything that isn't a move (her moves are in acts.py). What each is meant
to say: docs/kurenai-motion.md. How a key pose reads: kit/motion.py; the sword and the tails: gear.py."""
import numpy as np

from anatomy import *
from motion import STYLES, base, clip, grip, key
import gear
from poser import FOOT, M, PAW, in_chest, pose, step, toe_bend, torso

TAU = 2 * np.pi
sin, cos = np.sin, np.cos
W = dict(w=1.0)
w = lambda **k: dict(k, w=1.0)
Z = float(ANKLE[2])                                       # how high her ankle is, standing
STYLES.update({                 # fingers point, palm faces, elbow sticks out, curl
    'open': ((0.10, -0.62, -0.78), (-0.55, -0.55, 0.45), (0.60, 0.90, 0.10), 0.22),       # low and open, as if letting you go first
    'soft': ((0.12, -0.35, -0.93), (-0.92, -0.10, -0.10), (0.70, 0.95, 0.10), 0.30),      # hanging easy
    'balance': ((0.72, -0.35, -0.45), (0.10, -0.55, -0.82), (0.40, 0.95, -0.10), 0.14),   # out to the side, palm down
    'paw': ((0.02, -0.82, -0.52), (0.0, 0.50, -0.85), (0.85, 0.55, 0.20), 0.35),          # a fox's hooked fingers
    'claw': ((0.0, -0.92, 0.30), (-0.20, -0.25, -0.90), (0.75, 0.50, -0.40), 0.30),
    'chest': ((-0.80, -0.45, 0.25), (0.05, 0.98, 0.10), (0.95, 0.10, -0.35), 0.20),       # laid on her own chest
})
C = {}
B = base()
# --- the stance: turned three-quarters, weight on the back foot; left hand on the sheath, the other open and low -------------------------
G = key(B, hip=(0.012, 0.034, -0.052), lean=(2, 30, -2), sp=(4, 4, 1), ch=(3, 4, 1), nk=(2, -12, 0), hd=(5, -8, 4),
        R=('open', (0.232, -0.165, 0.520)), Lsheath=1, saya=(4, 0),
        la=(0.130, 0.105, Z), lf=(0, 48, 0), lk=(0.65, -1, 0), ra=(0.108, -0.105, Z), rf=(0, 4, 0), rk=(0.30, -1, 0), tail=(6, 6))
N = lambda **k: key(G, **k)
STAND = {n: G[n] for n in ('la', 'lf', 'lk', 'lw', 'lt', 'ra', 'rf', 'rk', 'rw', 'rt')}
FREE = dict(Lsheath=0)                                     # (both hands away from the sword)
HILT = dict(Rhilt=1, Lsheath=1)                            # right hand on the grip, left on the sheath


# Her own clock: she answers a blow at once and is slow to give up her poise again; she turns and stops early and lets the tails finish it.
PACE = {**{k: 0.88 for k in ('Hit', 'HitAbove', 'HitBelow', 'HitBack', 'HitStagger', 'HitAir', 'HitHeavy', 'ShieldHit', 'CapturedHit')}, **{k: 0.90 for k in ('Skid', 'DashTurn', 'RunTurn', 'Turn', 'InitialDash', 'CrouchDown', 'ShieldOn', 'Land')},
        'ShieldBreak': 1.10, 'Tumble': 1.0, 'Trophy': 1.08}


def add(name, total, keys, **kw):
    if not kw.get('loop'):
        keys = [(total * (k[0] / total) ** PACE.get(name, 1.0), *k[1:]) if 0 < k[0] < total else k for k in keys]
    C['Kurenai_' + name] = clip(total, keys, **kw)


def still(f, k):
    """She hardly moves: a slow breath in the shoulders, the open hand and the ears a little after it. The tails see to the rest."""
    u = TAU * f / 132
    s = sin(u)
    k['hip'] = k['hip'] + A(0.005 * sin(u - 0.4), 0, 0.007 * s - 0.003)
    k['lean'] = k['lean'] + A(0.8 * s, 1.2 * sin(u - 0.7), 0.7 * sin(u - 0.4))
    k['ch'] = k['ch'] + A(-2.6 * sin(u - 0.4), 1.2 * sin(u - 0.9), 0)
    k['hd'] = k['hd'] + A(1.4 * sin(u - 1.1), 1.4 * sin(u - 1.4), 0.8 * sin(u - 1.3))
    k['Rat'] = k['Rat'] + A(0.004 * sin(u - 1.0), 0.004 * sin(u - 1.2), 0.011 * sin(u - 0.9))
    q = f % 132
    k['ear'] = k['ear'] + A(14 * np.exp(-((q - 88) / 3.0) ** 2) + 9 * np.exp(-((q - 97) / 3.0) ** 2), 0)      # (a flick)
    k['wag'] = 1.5


def breathe(n, amp=1.0):
    def live(f, k):
        s = sin(TAU * f / n)
        k['hip'] = k['hip'] + A(0, 0, 0.006 * amp * s)
        k['ch'] = k['ch'] + A(-1.8 * amp * sin(TAU * f / n - 0.4), 0, 0)
        k['hd'] = k['hd'] + A(1.1 * amp * sin(TAU * f / n - 0.9), 0, 0)
        for h, ph in (('L', 0.5), ('R', 0.9)):
            k[h + 'at'] = k[h + 'at'] + A(0, 0.004, 0.008) * sin(TAU * f / n - ph) * amp * (1 - k[h + 'w'])
        k['wag'] = max(k['wag'], 1.3)
    return live


def shiver(a, b, deg, hz=14):
    """Straining to hold still between frames a and b."""
    def live(f, k):
        if a <= f <= b:
            q = sin(TAU * hz * f / 60)
            k['ch'] = k['ch'] + A(0, deg * q, deg * 0.4 * q)
            for h in 'LR':
                k[h + 'at'] = k[h + 'at'] + A(0, 0, 0.0022 * deg * sin(TAU * hz * f / 60 + 1))
    return live


# =====================================================================================================================
# Getting about: her head stays level; everything under it moves
# =====================================================================================================================
def feet(p, t, duty, stride, land, off, lift, x=0.085, toe_out=6, knee=0.26, **kw):
    for s, m, o in (('.l', 1, 0.0), ('.r', -1, 0.5)):
        y, z, pt = step(FOOT, t + o, duty, stride, land, off, lift, **kw)
        p['ankle' + s] = A(x * m, ANKLE[1] - y, z)
        p['foot' + s] = A(pt, toe_out * m, 0)
        p['toes' + s] = toe_bend(pt, t + o, duty)
        p['knee' + s] = A(knee * m, -1, 0)


def arm(q, s, at, style, curl=None, **o):
    m = M[s]
    f, pl, e, c = STYLES[style]
    q['hand' + s] = in_chest(q, A(*at) * m)
    for n, v in (('fingers', o.get('f', f)), ('palm', o.get('p', pl)), ('elbow', o.get('e', e))):
        q[n + s] = in_chest(q, A(*v) * m, True)
    q['curl' + s] = c if curl is None else curl


def own(p, t, tail, fan=1.0, wag=1.0, bend=(0, 0), **k):
    """The tails and whatever hand is on the sword, once the body's placed. One wave runs down each tail a stride."""
    p['tail'], p['fan'], p['wag'], p['tbend'], p['_f'], p['_n'] = A(*tail), fan, wag, A(*bend), t, 1.0
    p.update(k)
    D, H, _ = torso(p)
    gear.hands(p, D, H)
    return p


def walk(t):
    """One line, heel to toe, as if there were a string through the top of her head. The free hand swings; the other never leaves the sheath."""
    p = pose()
    c = TAU * t
    feet(p, t, 0.60, 0.285, -15, 32, 0.046, x=0.044, toe_out=7, hold=0.40, swing_pitch=36, carry=0.45)
    side, dip = sin(c + 0.2), cos(2 * c - 0.9)
    p['hips'] = A(0.017 * side, 0.004, -0.028 - 0.010 * dip)
    p['hips_r'] = A(1, -9 * cos(c) + 9, -4.0 * side)
    p['spine'] = A(1, 5 * cos(c - 0.2), 3.2 * side)
    p['chest'] = A(0 + 1.0 * dip, 9 * cos(c - 0.35), 2.0 * side)
    p['neck'] = A(1, -4, 0)
    p['head'] = A(4, -2, 1.5)
    q = cos(c + np.pi - 0.35)
    arm(p, '.r', (0.222, -0.045 - 0.105 * -q, 0.470 + 0.018 * abs(q)), 'soft', f=(0.06, -0.35 + 0.35 * q, -0.93))
    return own(p, t, (5 + 3 * cos(2 * c - 1.6), 8 * sin(c - 0.9)), 1.0, 1.1, Lsheath=1.0, saya=A(4 + 3 * cos(2 * c - 1.2), 0))


def jog(t):
    """Quick and light on her toes, leaning after whoever she's seen."""
    p = pose()
    c = TAU * t
    feet(p, t, 0.37, 0.350, -8, 48, 0.092, x=0.046, toe_out=4, hold=0.24, swing_pitch=60, carry=0.55)
    side, dip = sin(c + 0.2), cos(2 * c - 1.45)
    p['hips'] = A(0.010 * side, 0.000, -0.056 - 0.018 * dip)
    p['hips_r'] = A(17 + 2 * dip, -11 * cos(c) + 8, -2.5 * side)
    p['spine'] = A(4, 5 * cos(c - 0.1), 1.5 * side)
    p['chest'] = A(2 + 2 * cos(2 * c - 2.2), 12 * cos(c - 0.3), 1.5 * side)
    p['neck'] = A(-9, -4, 0)
    p['head'] = A(4 + 1.5 * cos(2 * c - 2.6), -2, 0)
    q = cos(c + np.pi - 0.35)
    arm(p, '.r', (0.225, -0.060 + 0.145 * q, 0.505 - 0.030 * q), 'soft', 0.35, f=(0.0, -0.70 + 0.55 * q, -0.55 - 0.3 * q))
    return own(p, t, (-6 + 5 * cos(2 * c - 2.0), 8 * sin(c - 0.9)), 0.80, 0.9, Lsheath=1.0, saya=A(-4 + 4 * cos(2 * c - 1.6), 0))


def run(t):
    """Low and level over long steps, right hand already on the grip, the tails straight out behind her."""
    p = pose()
    c = TAU * t
    feet(p, t, 0.215, 0.430, -8, 66, 0.140, x=0.040, toe_out=3, knee=0.18, hold=0.10, swing_pitch=88, carry=0.55)
    dip, side = cos(2 * c - 1.35), sin(c + 0.2)
    p['hips'] = A(0.006 * side, 0.030, -0.096 - 0.024 * dip)
    p['hips_r'] = A(43 + 3 * dip, -13 * cos(c) + 6, -2.5 * side)
    p['spine'] = A(6 + 2 * cos(2 * c - 2.0), 7 * cos(c - 0.1), 1.5 * side)
    p['chest'] = A(3 + 3 * cos(2 * c - 2.4), 8 * cos(c - 0.25) + 8, 0)
    p['neck'] = A(-26, -8, 0)
    p['head'] = A(5 + 2 * cos(2 * c - 2.8), -1.5 * cos(c), 0)
    p['ear.l'] = p['ear.r'] = A(30, 4)
    return own(p, t, (-30 + 7 * cos(2 * c - 2.6), 6 * sin(c - 0.8)), 0.55, 0.75, Rhilt=1.0, Lsheath=1.0, saya=A(-16 + 3 * cos(2 * c - 1.8), 0))


def crawl(t):
    """Stalking: belly low, toes and fingertips, the sword held out of the way."""
    p = pose()
    c = TAU * t
    side = sin(c + 0.2)
    p['hips'] = A(0.012 * side, 0.120, -0.222 + 0.006 * cos(2 * c))
    p['hips_r'] = A(76, -7 * cos(c), 4 * side)
    p['spine'] = A(6, 0, 4 * cos(c))
    p['chest'] = A(0, 0, 6 * cos(c - 0.2))
    p['neck'] = A(-36, 0, 0)
    p['head'] = A(4, 2 * cos(c), 0)
    for s, m, o in (('.l', 1, 0.0), ('.r', -1, 0.5)):
        y, z, pt = step(FOOT, t + o, 0.62, 0.150, 0, 34, 0.040, hold=0.4, swing_pitch=24, carry=0.4)
        p['ankle' + s] = A(0.120 * m, 0.130 - y, z)
        p['foot' + s] = A(pt, 18 * m, 0)
        p['toes' + s] = toe_bend(pt, t + o, 0.62)
        p['knee' + s] = A(0.7 * m, -1, 0.35)
        y, z, pt = step(PAW, t + o + 0.45, 0.62, 0.150, 0, 40, 0.045, hold=0.5, carry=0.4)
        p['hand' + s] = A(0.105 * m, -0.210 - y, z + 0.030)
        a, b = cos(np.radians(pt + 28)), sin(np.radians(pt + 28))
        p['fingers' + s], p['palm' + s], p['elbow' + s] = A(0.12 * m, -a, -b), A(0, b, -a), A(0.8 * m, 0.7, 0.35)
        p['curl' + s], p['ext' + s] = 0.05, 20 + max(0.0, pt)
    return own(p, t, (-34, 12 * sin(c - 0.8)), 0.60, 1.2, saya=A(-30, 0))


C['Kurenai_Idle'] = clip(132, [(0, G)], loop=True, live=still)
C['Kurenai_Walk'] = (0.92, 0.285 / 0.60, True, walk)
C['Kurenai_Jog'] = (0.52, 0.350 / 0.37, True, jog)
C['Kurenai_Run'] = (0.44, 0.430 / 0.215, True, run)
C['Kurenai_Crawl'] = (0.70, 0.150 / 0.62, True, crawl)


def raw(p, **k):
    """A solver pose off a movement clip as a key pose (feet and hands where they stand)."""
    q = key(B, hip=p['hips'], lean=p['hips_r'], sp=p['spine'], ch=p['chest'], nk=p['neck'], hd=p['head'], jaw=p['jaw'], tail=p['tail'], fan=p['fan'], tbend=p['tbend'], saya=p['saya'], Rhilt=p['Rhilt'], Lsheath=p['Lsheath'], ear=p['ear.l'])
    for s, U, l in (('.l', 'L', 'l'), ('.r', 'R', 'r')):
        m = M[s]
        q[U + 'at'], q[U + 'w'], q[U + 'f'], q[U + 'p'], q[U + 'e'], q[U + 'c'], q[U + 'ext'] = p['hand' + s] * m, 1.0, p['fingers' + s] * m, p['palm' + s] * m, p['elbow' + s] * m, p['curl' + s], p['ext' + s]
        q[l + 'a'], q[l + 'f'], q[l + 't'], q[l + 'k'] = p['ankle' + s] * m, p['foot' + s] * A(1, m[0], m[0]), p['toes' + s], p['knee' + s] * m
    return key(q, **k)


RUN0 = raw(run(0.0))
OUT = ('balance', (0.300, -0.060, 0.600))
# she folds over the hilt, tails up; then she's a line along the floor
COIL = N(hip=(0, 0.085, -0.165), lean=(38, 26, 0), sp=(10, 0, 0), ch=(4, 0, 0), nk=(-26, -10, 0), hd=(6, -8, 0), **HILT, la=(0.100, 0.150, Z + 0.030), lf=(26, 20, 0), lt=-26, ra=(0.105, -0.070, Z), rf=(0, 4, 0), tail=(8, 0), fan=1.0, saya=(-12, 0))
SHOT = key(RUN0, hip=(0, -0.050, -0.085), lean=(54, 6, 0), la=(0.060, 0.330, 0.240), lf=(80, 4, 0), lt=-30, ra=(0.070, -0.190, 0.220), rf=(4, 4, 0), tail=(-44, 0), fan=0.40)
add('InitialDash', 11, [(0, key(COIL, hip=(0, 0.060, -0.125), lean=(28, 26, 0))), (2.5, COIL, 'out'), (6.5, SHOT, 'out'), (11, RUN0)], air=True)
add('DashTurn', 11, [(0, key(RUN0, hip=(0, 0.05, -0.120))), (3.5, key(COIL, lean=(28, 54, 12), ch=(4, 18, 0), hd=(4, 30, 0), tail=(14, -40), fan=1.3), 'out'), (7.5, SHOT, 'out'), (11, RUN0)], air=True)
# sits back on both paws and slides; coat and tails go past her; one hand out, then it comes home
BRAKE = N(hip=(0, 0.120, -0.135), lean=(-16, 34, -4), sp=(8, 4, 0), ch=(6, 4, 0), nk=(6, -14, 0), hd=(6, -8, 0), Lsheath=1, R=('balance', (0.310, -0.120, 0.600)),
          la=(0.115, -0.050, Z + 0.012), lf=(-14, 34, 0), lk=(0.5, -1, 0.2), ra=(0.095, -0.205, Z + 0.018), rf=(-18, 2, 0), rk=(0.25, -1, 0.2), tail=(34, 0), fan=1.15)
add('Skid', 16, [(0, key(BRAKE, lean=(8, 30, 0), hip=(0, 0.075, -0.110))), (3, BRAKE, 'out3'), (9, key(BRAKE, hip=(0, 0.110, -0.126), lean=(-13, 34, -4), tail=(44, 0))), (16, G)])
add('RunTurn', 12, [(0, key(BRAKE, lean=(6, 24, 0), hip=(0, 0.08, -0.120))), (3.5, key(BRAKE, lean=(0, 66, 12), ch=(4, 24, 0), hd=(4, 34, 0), tail=(18, -46), fan=1.3), 'out'), (8, COIL, 'in'), (12, SHOT, 'out')])
add('Turn', 11, [(0, N(hip=(0.01, 0.02, -0.060))), (4.6, N(hip=(0, 0.01, -0.044), lean=(2, 58, 0), ch=(0, 16, 0), hd=(4, 40, 0), R=('open', (0.200, -0.150, 0.500)), la=(0.075, 0.02, Z), lf=(-8, 40, 0), ra=(0.075, -0.02, Z), rf=(-8, 40, 0), tail=(12, -44), fan=1.2), 'out'), (11, G)])
# the thumb pushes the guard out a finger's width; she looks along the inch of steel; it clicks home
BARE = N(hip=(0.014, 0.036, -0.056), lean=(3, 36, -3), hd=(24, 22, 10), nk=(4, 0, 0), **HILT, sw=1, swr=90, Rout=0.0)
add('IdleFidget', 180, [(0, G), (20, key(BARE, hd=(12, 6, 6), Rout=0)), (30, key(BARE, Rout=0.055), 'out'), (62, key(BARE, Rout=0.070, hd=(26, 24, 12))), (96, key(BARE, Rout=0.070, hd=(24, 20, 9))), (108, key(BARE, hd=(8, -4, 4), Rout=0.064)), (112, key(BARE, hd=(5, -8, 4), Rout=0.0), 'in'),
                        (118, key(BARE, hd=(3, -10, 5), hip=(0.014, 0.034, -0.060))), (146, key(BARE, hd=(5, -8, 6))), (160, N(R=('open', (0.215, -0.200, 0.560)), hd=(5, -9, 5))), (180, G)])

# --- down: on her heels, one knee nearly on the floor, hand on the grip ---
K = N(hip=(0, 0.085, -0.262), lean=(34, 28, 0), sp=(10, 0, 0), ch=(6, 0, 0), nk=(-22, -14, 0), hd=(3, -8, 3), **HILT, la=(0.115, 0.150, Z + 0.055), lf=(48, 30, 0), lt=-46, lk=(0.70, -1, 0.1), ra=(0.120, -0.085, Z), rf=(0, 8, 0), rk=(0.45, -1, 0.3), tail=(-26, 10), fan=0.95, saya=(-14, 0))
FLOOR = lambda x, y, z=0.085: ('floor', (x, y, z), w(f=(0.05, -0.90, -0.42), p=(0, 0.42, -0.90), e=(0.9, 0.6, 0.2), ext=24))
add('CrouchDown', 7, [(0, N(hip=(0, 0.05, -0.130), **HILT)), (4, key(K, hip=(0, 0.087, -0.274)), 'out'), (7, K)])
add('Crouch', 110, [(0, K)], loop=True, live=breathe(110, 0.9))
add('CrouchUp', 8, [(0, key(K, hip=(0, 0.07, -0.180))), (4.4, N(hip=(0.012, 0.030, -0.036), Rhilt=0.4)), (8, G)])

# --- guard: the sheathed sword across her, both hands ---
SH = N(hip=(0.005, 0.060, -0.120), lean=(8, 22, 0), sp=(8, 0, 0), ch=(8, 0, 0), nk=(-2, -10, 0), hd=(10, -8, 2), Rhilt=0, Lsheath=0, L=('guard', (0.120, -0.250, 0.560)), R=('guard', (0.120, -0.255, 0.700)), la=(0.130, 0.120, Z), ra=(0.125, -0.090, Z), tail=(16, 0), fan=1.25)


def across(k, hand, blade, edge, two=1.0, **o):
    """The sword in her right hand (world places: her left +x, ahead -y), pointing along `blade`, its edge looking along `edge`."""
    m = A(-1, 1, 1)
    e = o.pop('elbow', (-0.8, 0.5, -0.4))
    return key(k, **{**dict(sw=1, swr=0, Rhilt=0, Rout=0, swb=two, R=('guard', tuple(A(*hand) * m), dict(grip(A(*blade) * m, A(*edge) * m), e=tuple(A(*e) * m), w=1.0))), **o})


SH = across(SH, (-0.090, -0.250, 0.560), (0.42, -0.12, 0.90), (0.05, -1, -0.10))
add('ShieldOn', 6, [(0, key(SH, hip=(0.005, 0.040, -0.090))), (3, key(SH, hip=(0.005, 0.064, -0.130)), 'out'), (6, SH)])
add('Shield', 80, [(0, SH)], loop=True, live=breathe(80, 0.6))
add('ShieldOff', 11, [(0, SH), (4, N(**HILT, sw=1, swr=90, Rout=0.16, hip=(0.01, 0.04, -0.075)), 'out'), (7, N(**HILT, sw=1, swr=90, Rout=0), 'out'), (11, G)])
add('ShieldHit', 14, [(0, across(SH, (-0.090, -0.185, 0.560), (0.42, 0.05, 0.90), (0.05, -1, -0.10), hip=(0.005, 0.090, -0.130), lean=(-3, 22, 0), hd=(16, -8, 2))), (3, across(SH, (-0.090, -0.180, 0.555), (0.42, 0.07, 0.90), (0.05, -1, -0.10), hip=(0.005, 0.102, -0.136), lean=(-6, 22, 0), hd=(14, -8, 2)), 'out'), (8, key(SH, hip=(0.005, 0.068, -0.124))), (14, SH)])
# one hand's width of blade, and the blow stops on it
PAR = N(hip=(0.010, 0.000, -0.066), lean=(4, 44, 0), ch=(-2, 12, 0), hd=(3, -4, 6), **HILT, sw=1, swr=90, Rout=0.17, tail=(20, 0), fan=1.4)
add('Parry', 20, [(0, key(SH, hip=(0.005, 0.04, -0.10))), (2.5, PAR, 'out3'), (10, key(PAR, hip=(0.012, 0.004, -0.070))), (13, key(PAR, Rout=0), 'in'), (20, G)])
FLOP = dict(FREE, L=('hang', (0.200, -0.050, 0.420), dict(c=0.2)), R=('hang', (0.200, -0.040, 0.420), dict(c=0.2)))
DZ = N(hip=(0, 0.01, -0.040), lean=(6, 0, 0), sp=(8, 0, 0), ch=(12, 0, 0), nk=(12, 0, 0), hd=(20, 0, 0), la=(0.110, 0.03, Z), lf=(0, 12, 0), ra=(0.110, -0.03, Z), jaw=8, ear=(20, 14), tail=(-34, 0), fan=0.8, **FLOP)
add('ShieldBreak', 40, [(0, SH), (4, N(hip=(0, 0.05, 0.0), lean=(-18, 0, 0), ch=(-14, 0, 0), nk=(-12, 0, 0), hd=(-28, 0, 0), jaw=18, tail=(46, 0), fan=1.7, **{**FLOP, 'L': ('wide', (0.330, 0.03, 0.78)), 'R': ('wide', (0.330, 0.01, 0.80))}), 'out3'),
                        (17, N(hip=(0, 0.05, -0.03), lean=(-10, 0, 0), ch=(-8, 0, 0), hd=(-12, 0, 10), jaw=14, tail=(20, 0), fan=1.4, **{**FLOP, 'L': ('balance', (0.310, 0.02, 0.60)), 'R': ('balance', (0.310, 0.02, 0.58))})), (40, DZ)])
add('Dizzy', 112, [(0, key(DZ, hip=(0.024, 0, -0.045), lean=(4, 0, -8), hd=(18, 12, 12))), (28, key(DZ, hip=(0.026, -0.016, -0.066), lean=(12, 0, -8), hd=(28, 0, 16), R=('chest', (0.060, -0.180, 0.640)))), (56, key(DZ, hip=(0, 0.02, -0.036), lean=(0, 0, 0), hd=(6, -14, -4), R=('head', (0.080, -0.150, 0.800)))),
                    (84, key(DZ, hip=(-0.026, 0, -0.062), lean=(8, 0, 9), hd=(26, -12, -16)))], loop=True)

# =====================================================================================================================
# In the air: straight up with her legs together, and the tails push down like a jellyfish
# =====================================================================================================================
LEAP = N(hip=(0, 0, 0.040), lean=(-4, 26, 0), sp=(-5, 0, 0), ch=(-6, 2, 0), nk=(0, -8, 0), hd=(-12, -10, 2), R=('balance', (0.250, -0.030, 0.470)), la=(0.060, 0.065, 0.075), lf=(72, 8, 0), lt=-24, lw=1, lk=(0.2, -1, 0), ra=(0.055, -0.050, 0.170), rf=(62, 4, 0), rw=1, rk=(0.2, -1, 0.2), tail=(-64, 0), fan=0.45, tbend=(-4, 0))
AIR = N(hip=(0, 0, 0.0), lean=(6, 26, 0), sp=(6, 2, 0), ch=(4, 2, 0), nk=(-4, -10, 0), hd=(6, -10, 2), R=('balance', (0.290, -0.080, 0.590)), la=(0.095, 0.090, 0.225), lf=(54, 14, 0), lw=1, lk=(0.4, -1, 0.1), ra=(0.085, -0.075, 0.250), rf=(30, 6, 0), rw=1, rk=(0.3, -1, 0.3), tail=(4, 0), fan=1.10)
FALL = N(hip=(0, 0, 0.005), lean=(4, 24, 0), sp=(3, 2, 0), ch=(4, 2, 0), nk=(4, -8, 0), hd=(14, -10, 2), R=('balance', (0.320, -0.060, 0.700)), la=(0.085, 0.035, 0.160), lf=(40, 10, 0), lw=1, lk=(0.3, -1, 0), ra=(0.080, -0.060, 0.195), rf=(26, 6, 0), rw=1, rk=(0.3, -1, 0.1), tail=(22, 0), fan=1.05, tbend=(10, 0))
SQ = N(hip=(0.005, 0.080, -0.190), lean=(28, 28, 0), sp=(12, 0, 0), ch=(8, 0, 0), nk=(-18, -10, 0), hd=(4, -8, 2), R=('soft', (0.245, 0.090, 0.480)), la=(0.110, 0.095, Z), ra=(0.110, -0.080, Z), tail=(12, 0), fan=1.15, tbend=(2, 0))
add('JumpSquat', 20, [(0, N(hip=(0.005, 0.05, -0.120), lean=(14, 28, 0), tail=(8, 0))), (5, SQ, 'out'), (8.4, key(SQ, hip=(0.004, 0.050, -0.140), lean=(16, 26, 0), tail=(10, 0))), (10.5, LEAP, 'out'), (14.5, key(LEAP, hip=(0, 0, 0.034), lean=(0, 26, 0), tail=(-54, 0))), (20, AIR)], air=True)
add('Air', 48, [(0, AIR)], loop=True, air=True, live=breathe(48, 0.9))
add('Fall', 40, [(0, FALL)], loop=True, air=True, live=lambda f, k: k.update(Rat=k['Rat'] + A(0, 0.006, 0.014) * sin(TAU * f / 20 + 1.4), la=k['la'] + A(0, 0.010 * sin(TAU * f / 40), 0), tail=k['tail'] + A(5, 5) * sin(TAU * f / 20 + 2)))
BALL_ = N(hip=(0, 0, 0.0), lean=(20, 0, 0), sp=(32, 0, 0), ch=(22, 0, 0), nk=(18, 0, 0), hd=(16, 0, 0), headw=0, Lsheath=0, L=('chest', (0.120, -0.225, 0.470), dict(c=0.6)), R=('chest', (0.120, -0.215, 0.440), dict(c=0.6)),
          la=(0.085, -0.150, 0.345), lf=(20, 8, 0), lw=1, lk=(0.4, -1, 0.35), ra=(0.085, -0.135, 0.330), rf=(20, 8, 0), rw=1, rk=(0.4, -1, 0.35), tail=(62, 0), fan=0.7, tbend=(26, 0))
# the second jump: the tails sweep once under her and she turns on it
add('DoubleJump', 28, [(0, key(SQ, hip=(0, 0.02, -0.050), lw=1, rw=1, la=(0.070, 0.05, 0.260), lf=(40, 6, 0), ra=(0.070, -0.05, 0.270), rf=(30, 6, 0), tail=(18, 0), fan=1.5, tbend=(2, 0))), (3, key(SQ, hip=(0, 0.02, -0.070), lean=(24, 40, 0), lw=1, rw=1, la=(0.070, 0.05, 0.280), lf=(40, 6, 0), ra=(0.070, -0.05, 0.290), rf=(30, 6, 0), tail=(26, 0), fan=1.6, tbend=(4, 0)), 'out'),
                       (7, key(LEAP, lean=(-6, 120, 0), headw=0.4, tail=(-60, -20), fan=1.2), 'in'), (12, key(LEAP, lean=(-4, 250, 0), headw=0, hd=(-6, 0, 0), tail=(-66, -24), fan=0.7), 'lin'), (18, key(LEAP, lean=(0, 366, 0), headw=0, hd=(-4, -16, 0), tail=(-40, -10), fan=0.6), 'out'), (28, key(AIR, lean=(6, 386, 0), headw=0, hd=(2, -20, 0)))], air=True)
# one paw, the other knee; the coat and tails come down after
add('Land', 14, [(0, key(FALL, hip=(0, 0, -0.03), **STAND)), (2.5, key(SQ, hip=(0.008, 0.078, -0.180), R=('balance', (0.300, -0.080, 0.580)), tail=(14, 0)), 'out'), (6, key(SQ, hip=(0.010, 0.066, -0.160), R=('balance', (0.280, -0.09, 0.560)), tail=(-14, 0), fan=1.2)), (14, G)])
HARD = key(K, hip=(0, 0.085, -0.275), lean=(56, 16, 0), sp=(12, 0, 0), nk=(-18, 0, 0), hd=(20, 0, 0), Rhilt=0, R=FLOOR(0.110, -0.215), jaw=4, tail=(30, 0), fan=1.3)
add('LandHard', 26, [(0, key(HARD, hip=(0, 0.05, -0.16), lean=(24, 20, 0), tail=(26, 0))), (3, HARD, 'out'), (11, key(HARD, hip=(0, 0.082, -0.262), hd=(8, -4, 0), tail=(-24, 0), fan=1.1)), (18, N(hip=(0, 0.04, -0.110), hd=(8, -6, 0))), (26, G)])
HELP = N(hip=(0, 0, 0.02), lean=(-8, 10, 0), sp=(-4, 0, 0), ch=(-4, 0, 0), nk=(4, 0, 0), hd=(14, -4, 0), Lsheath=0, L=('balance', (0.320, 0.030, 0.800)), R=('balance', (0.320, 0.020, 0.780)), la=(0.090, -0.02, 0.165), lf=(46, 10, 0), lw=1, lk=(0.5, -1, 0), ra=(0.090, 0.03, 0.190), rf=(50, 10, 0), rw=1, rk=(0.5, -1, 0), tail=(20, 0), fan=1.5, tbend=(8, 0))
add('FallSpecial', 40, [(0, HELP)], loop=True, air=True, live=lambda f, k: k.update(lean=k['lean'] + A(0, 0, 4 * sin(TAU * f / 40)), la=k['la'] + A(0, 0.026 * sin(TAU * f / 20), 0), ra=k['ra'] - A(0, 0.026 * sin(TAU * f / 20), 0), Lat=k['Lat'] + A(0, 0.02, 0.02) * sin(TAU * f / 20), wag=1.8))
# the air dodge: thin and sideways, tails wrapped round her
EDGE = N(hip=(0, 0, 0.0), lean=(-6, 96, 4), sp=(-4, 0, 0), ch=(-6, 0, 0), nk=(0, 0, 0), hd=(2, -30, 0), headw=0, Lsheath=0, L=('chest', (0.070, -0.170, 0.660)), R=('chest', (0.070, -0.180, 0.620)), la=(0.055, 0.030, 0.120), lf=(60, 4, 0), lw=1, ra=(0.050, -0.010, 0.150), rf=(60, 4, 0), rw=1, tail=(-30, 38), fan=0.35, tbend=(0, 20))
add('AirDodge', 49, [(0, key(AIR, lean=(6, 40, 0), headw=0.5)), (4, EDGE, 'out'), (14, key(EDGE, lean=(-4, 250, 4)), 'lin'), (22, key(EDGE, lean=(-2, 380, 2), tail=(-10, 24), fan=0.6), 'out'), (49, key(FALL, lean=(4, 384, 0), headw=0, hd=(8, -18, 0)))], air=True)
# on the ground: she turns side on and lets it by; the roll is one low turn inside her own tails
SPD = N(hip=(-0.030, 0.090, -0.075), lean=(-14, 92, 10), sp=(-6, 6, 0), ch=(-6, 4, 0), nk=(0, -30, 0), hd=(4, -8, 0), Lsheath=1, R=('chest', (0.070, -0.180, 0.640)), la=(0.075, 0.120, Z), lf=(0, 60, 0), ra=(0.075, 0.010, Z), rf=(0, -40, 0), tail=(0, 40), fan=0.6, tbend=(0, 14))
add('SpotDodge', 26, [(0, N(hip=(0.0, 0.05, -0.070), lean=(0, 54, 4))), (3, SPD, 'out3'), (15, key(SPD, lean=(-16, 98, 11), hip=(-0.032, 0.096, -0.080))), (20, key(SPD, lean=(-2, 50, 2), hip=(0, 0.05, -0.060), nk=(0, -14, 0)), 'in'), (26, G)])


def roll(n, end=G):
    """Drops to one hand and goes round once, low, with the tails wrapped about her."""
    low = key(K, Rhilt=0, Lsheath=0, headw=0.0, hd=(-10, 0, 0), hip=(0, 0.02, -0.262), lean=(44, 20, 0), L=('chest', (0.100, -0.200, 0.560)), R=FLOOR(0.120, -0.240), tail=(-10, 40), fan=0.6, tbend=(0, 16))
    wrap = key(low, R=('chest', (0.100, -0.200, 0.540)), tail=(-6, 60), fan=0.5, tbend=(0, 22), lean=(36, 0, 0), la=(0.100, 0.080, Z + 0.02), ra=(0.100, -0.060, Z))
    up = key(K, headw=0.0, hd=(-8, -10, 0), Lsheath=1)
    return [(0, N(headw=0, hd=(6, 0, 0), hip=(0, 0.04, -0.120), lean=(20, 26, 0))), (n * 0.15, low, 'out'), (n * 0.42, key(wrap, turn=(0, 130, 0)), 'lin'), (n * 0.66, key(wrap, turn=(0, 260, 0)), 'lin'),
            (n * 0.80, key(up, turn=(0, 340, 0)), 'out'), (n, key(end, turn=(0, 360, 0), headw=0, hd=(-4, -20, 4)))]


flipped = lambda ks: [(f, key(k, turn=tuple(-k['turn'])), *e) for f, k, *e in ks]
add('Roll', 30, roll(30))
add('RollBack', 35, flipped(roll(35)))

# =====================================================================================================================
# Being hit, thrown, floored: the calm goes for as long as it hurts
# =====================================================================================================================
OW = lambda l, r: dict(Lsheath=0, Rhilt=0, L=('balance', l, dict(c=0.12)), R=('balance', r, dict(c=0.12)))
H1 = N(hip=(0, 0.075, -0.070), lean=(-14, -10, 0), sp=(-8, -6, 0), ch=(-10, -14, 0), nk=(-8, 0, 0), hd=(-16, -18, -8), jaw=10, ear=(34, 10), tail=(-30, 20), fan=1.3, **OW((0.300, -0.150, 0.620), (0.300, 0.050, 0.540)))
BACKTO = N(hip=(0.005, 0.05, -0.090), hd=(8, -6, 0), ear=(16, 6), tail=(14, 0), R=('chest', (0.070, -0.190, 0.600)))
add('Hit', 22, [(0, H1), (4, key(H1, hip=(0, 0.094, -0.086), lean=(-18, -12, 0), tail=(-44, 26)), 'out'), (13, BACKTO), (22, G)])
HA_ = N(hip=(0, 0.050, -0.170), lean=(28, 8, 0), sp=(14, 0, 0), ch=(12, 0, 0), nk=(12, 0, 0), hd=(34, 0, 0), jaw=7, ear=(34, 14), tail=(18, 0), fan=1.2, **OW((0.290, -0.02, 0.480), (0.290, -0.02, 0.460)))
add('HitAbove', 22, [(0, HA_), (4, key(HA_, hip=(0, 0.055, -0.190), tail=(30, 0)), 'out'), (13, BACKTO), (22, G)])
HU = N(hip=(0, 0.045, 0.0), lean=(-10, 0, 0), sp=(-12, 0, 0), ch=(-14, 0, 0), nk=(-16, 0, 0), hd=(-42, 6, 0), jaw=14, ear=(30, 10), la=(0.105, 0.06, Z + 0.040), lf=(40, 16, 0), lt=-30, ra=(0.105, -0.05, Z + 0.040), rf=(40, 8, 0), rt=-30, tail=(-56, 0), fan=0.9, **OW((0.310, 0.01, 0.560), (0.310, -0.02, 0.580)))
add('HitBelow', 22, [(0, HU), (4, key(HU, hip=(0, 0.055, 0.004)), 'out'), (13, BACKTO), (22, G)])
HB_ = N(hip=(0, -0.055, -0.065), lean=(26, 26, 0), sp=(-8, 4, 0), ch=(-18, 10, 0), nk=(-14, 0, 0), hd=(-24, 10, 0), jaw=10, ear=(30, 10), tail=(20, 0), fan=1.7, **OW((0.300, 0.130, 0.720), (0.300, 0.100, 0.700)))
add('HitBack', 22, [(0, HB_), (4, key(HB_, hip=(0, -0.070, -0.080), lean=(30, 26, 0), tail=(36, 0)), 'out'), (13, BACKTO), (22, G)])
HS = key(H1, hip=(0, 0.105, -0.095), lean=(-26, -14, -6), hd=(-30, -20, -12), ra=(0.110, -0.170, Z + 0.080), rf=(-20, 8, 0), jaw=16, tail=(-50, 30), fan=1.5, **OW((0.320, -0.170, 0.780), (0.310, -0.040, 0.740)))
add('HitStagger', 32, [(0, HS), (5, key(HS, hip=(0, 0.124, -0.105), lean=(-30, -16, -6)), 'out'), (13, N(hip=(0.02, 0.09, -0.125), lean=(10, 0, 6), hd=(20, -10, 6), ear=(24, 10), ra=(0.115, -0.02, Z), tail=(30, -10), **OW((0.300, -0.02, 0.56), (0.300, 0.05, 0.50)))), (22, N(hip=(-0.01, 0.05, -0.105), lean=(16, 20, 0), hd=(12, 0, 0), R=('chest', (0.070, -0.190, 0.590)), ear=(16, 8))), (32, G)])
FLOAT = dict(la=(0.115, -0.140, 0.305), lf=(10, 14, 0), lw=1, lk=(0.6, -1, 0.2), ra=(0.105, -0.03, 0.180), rf=(44, 10, 0), rw=1, rk=(0.5, -1, 0))
HF = key(H1, hip=(0, 0.02, 0.0), lean=(-24, -10, 0), hd=(-22, -14, -8), tail=(-10, 14), fan=1.6, **FLOAT)
add('HitAir', 24, [(0, HF), (5, key(HF, lean=(-32, -12, 0)), 'out'), (24, key(HF, lean=(-16, -8, 0), jaw=5, hd=(-6, -8, 0)))], air=True)
H2 = key(H1, hip=(0, 0.080, 0.0), lean=(-38, -14, 0), sp=(-14, -4, 0), ch=(-14, -14, 0), hd=(-44, -14, -10), jaw=20, tail=(-20, 20), fan=1.8, **FLOAT, **OW((0.300, -0.250, 0.780), (0.320, -0.120, 0.840)))
add('HitHeavy', 30, [(0, H2), (4.5, key(H2, lean=(-46, -16, 0)), 'out'), (30, key(H2, lean=(-40, -14, 0), jaw=12))], air=True)
LIMP = N(hip=(0, 0, 0.01), lean=(-10, 0, 0), sp=(-12, 4, 0), ch=(-10, 8, 0), nk=(-10, 0, 0), hd=(-14, 10, 0), headw=0, Lsheath=0, L=('balance', (0.320, -0.150, 0.740)), R=('balance', (0.320, 0.080, 0.700)),
         la=(0.115, 0.120, 0.170), lf=(52, 12, 0), lw=1, lk=(0.5, -1, 0), ra=(0.120, -0.120, 0.265), rf=(22, 14, 0), rw=1, rk=(0.6, -1, 0.2), jaw=12, ear=(24, 14), tail=(14, 0), fan=1.6, wag=2.2, twag=2)
add('Launch', 40, [(0, key(LIMP, turn=(-58, 0, 0)))], loop=True, air=True, live=lambda f, k: k.update(Lat=k['Lat'] + A(0, 0.03 * sin(TAU * f / 20), 0.03 * sin(TAU * f / 20 + 1)), Rat=k['Rat'] + A(0, 0.03 * sin(TAU * f / 20 + 2), 0), la=k['la'] + A(0, 0.04 * sin(TAU * f / 20), 0), ra=k['ra'] + A(0, 0.04 * sin(TAU * f / 20 + 2.4), 0), tail=k['tail'] + A(12, 10) * sin(TAU * f / 20 + 1)))
add('Tumble', 44, [(0, LIMP), (10, key(LIMP, turn=(-90, 0, 0), sp=(-2, 4, 0)), 'lin'), (20.5, key(LIMP, turn=(-180, 0, 0)), 'lin'), (32, key(LIMP, turn=(-270, 0, 0), sp=(-2, 4, 0)), 'lin'), (43, key(LIMP, turn=(-352, 0, 0)), 'lin'), (43.99, key(LIMP, turn=(-360, 0, 0)), 'lin')], air=True)
add('Thrown', 30, [(0, key(LIMP, turn=(-40, 0, 0))), (30, key(LIMP, turn=(-80, 0, 0), la=(0.12, 0.0, 0.20)), 'out')], air=True)
CAP = N(hip=(0, 0.020, 0.0), lean=(-6, 0, 0), sp=(-4, 0, 0), ch=(-6, 0, 0), nk=(-8, 0, 0), hd=(-14, 6, 0), Lsheath=0, L=('head', (0.080, -0.170, 0.700), dict(c=0.5)), R=('head', (0.080, -0.180, 0.670), dict(c=0.5)), la=(0.100, -0.02, 0.165), lf=(46, 12, 0), lk=(0.5, -1, 0), ra=(0.100, 0.05, 0.155), rf=(48, 12, 0), rk=(0.5, -1, 0), jaw=8, ear=(28, 14), tail=(-46, 0), fan=0.8)
add('Captured', 48, [(0, CAP), (10, key(CAP, lean=(-4, 7, 3), hd=(-10, -8, 6), la=(0.100, -0.10, 0.21))), (24, key(CAP, hd=(-12, 0, 0))), (35, key(CAP, lean=(-6, -7, -3), hd=(-14, 14, -5), ra=(0.100, -0.04, 0.21)))], loop=True, air=True)
add('CapturedHit', 10, [(0, key(CAP, sp=(26, 0, 0), ch=(16, 0, 0), hd=(20, 0, 0), jaw=18, hip=(0, 0.07, 0.01))), (10, CAP)], air=True)
# on her back the tails are under her, spread on the floor
UPB = key(B, hip=(0, 0, 0), turn=(-90, 0, 0), sit=1, headw=0, sp=(4, 0, 0), ch=(4, 0, 0), nk=(8, 0, 0), hd=(14, 14, 0), L=('wide', (0.33, 0.04, 0.60), dict(f=(0.9, 0.1, -0.3), p=(0.2, -0.95, 0), c=0.2)), R=('wide', (0.30, 0.04, 0.50), dict(f=(0.6, 0.1, -0.75), p=(0.2, -0.95, 0), c=0.2)),
          la=(0.13, 0.02, 0.120), lf=(34, 20, 0), lk=(0.6, -1, 0), ra=(0.13, -0.11, 0.21), rf=(10, 14, 0), rk=(0.6, -1, 0), jaw=5, ear=(10, 20), tail=(58, 0), fan=1.5, tbend=(4, 0), wag=0.5)
add('Lie', 110, [(0, UPB)], loop=True, live=breathe(110, 0.5))
DNB = key(B, turn=(90, 0, 0), sit=1, headw=0, sp=(-4, 0, 0), ch=(-4, 0, 0), nk=(-20, 0, 0), hd=(-12, 26, 0), L=('up', (0.22, -0.07, 0.84), dict(p=(0, -1, 0), c=0.1)), R=('up', (0.26, -0.07, 0.72), dict(p=(0, -1, 0), c=0.1)),
          la=(0.13, 0.05, 0.14), lf=(70, 14, 0), lk=(0.6, -1, 0), ra=(0.14, -0.03, 0.21), rf=(66, 18, 0), rk=(0.6, -1, 0), jaw=4, ear=(20, 16), tail=(-50, 0), fan=1.2, wag=0.6)
add('LieFaceDown', 110, [(0, DNB)], loop=True, live=breathe(110, 0.4))
add('LieDown', 26, [(0, key(LIMP, turn=(-60, 0, 0), hip=(0, 0, -0.10), lw=0, rw=0, wag=0.5, twag=1)), (5, key(UPB, turn=(-92, 0, 0)), 'in'), (13, key(UPB, sp=(10, 0, 0), la=(0.13, -0.07, 0.18), hd=(24, 14, 0))), (26, UPB)])
WD = w(f=(0.05, -0.90, -0.42), p=(0, 0.42, -0.90), e=(0.9, 0.6, 0.3), ext=24)
SITUP = N(hip=(0, 0.10, -0.300), lean=(-18, 0, 0), sit=1, sp=(18, 0, 0), ch=(14, 0, 0), nk=(2, 0, 0), hd=(8, 0, 0), Lsheath=0, L=('floor', (0.22, 0.16, 0.08), WD), R=('chest', (0.070, -0.190, 0.600)), la=(0.14, -0.13, Z), lf=(0, 10, 0), lk=(0.7, -1, 0.6), ra=(0.13, -0.19, Z), rk=(0.7, -1, 0.6), tail=(0, 0), fan=1.3)
add('GetUp', 30, [(0, UPB), (9, key(SITUP, headw=0), 'io'), (18, key(K, headw=0.5)), (30, G)])
PUSH = key(B, hip=(0, 0.13, -0.200), lean=(74, 0, 0), sit=1, sp=(-6, 0, 0), ch=(-6, 0, 0), nk=(-22, 0, 0), hd=(16, 0, 0), L=('floor', (0.16, -0.180, 0.08), WD), R=('floor', (0.16, -0.180, 0.08), WD), la=(0.11, 0.33, 0.15), lf=(66, 8, 0), lt=-50, ra=(0.11, 0.31, 0.15), rf=(66, 8, 0), rt=-50, tail=(-20, 0))
add('GetUpDown', 30, [(0, DNB), (9, key(PUSH, headw=0)), (17, key(K, headw=0.5, hip=(0, 0.06, -0.20)), 'in'), (30, G)])
TRIP = key(SITUP, L=('floor', (0.20, 0.13, 0.13), WD), R=('floor', (0.20, 0.12, 0.13), WD))
add('GetUpTrip', 30, [(0, UPB), (7, key(TRIP, headw=0)), (14, key(TRIP, hip=(0, 0.06, -0.19), lean=(10, 10, 0), sit=0)), (22, K), (30, G)])
add('Tech', 26, [(0, key(BALL_, sit=1, turn=(-60, 0, 0))), (6, key(BALL_, sit=1, turn=(-180, 0, 0)), 'lin'), (12, key(BALL_, sit=1, turn=(-310, 0, 0)), 'lin'), (17, key(K, turn=(-360, 0, 0), headw=0, hd=(-20, -8, 0)), 'out'), (26, key(G, turn=(-360, 0, 0), headw=0, hd=(-4, -20, 4)))])
add('TechRoll', 40, roll(40))
add('TechRollBack', 40, flipped(roll(40)))
STK = N(hip=(0, 0, -0.01), lean=(4, 0, 0), jaw=6, la=(0.10, 0, 0.13), lf=(0, 10, 0), ra=(0.10, 0.02, 0.13), rf=(0, 10, 0), tail=(20, 0), fan=1.3, **OW((0.32, -0.04, 0.64), (0.32, -0.04, 0.64)))
add('Stuck', 50, [(0, STK), (25, key(STK, lean=(4, 14, 5), jaw=10, **OW((0.32, -0.08, 0.72), (0.32, 0.02, 0.56))))], loop=True)

# =====================================================================================================================
# The ledge, coming back, holding on
# =====================================================================================================================
HK = lambda c=0.30: w(f=(0, -0.80, 0.55), p=(0, -0.55, -0.80), c=c, e=(0.9, 0.3, -0.5))
HG = key(B, hip=(0, 0.03, 0.055), lean=(-2, 14, 0), sp=(-3, 0, 0), ch=(-6, 0, -4), nk=(-8, 0, 0), hd=(-18, -6, 4), R=('up', (0.080, -0.150, 0.905), HK()), Lsheath=1, la=(0.090, -0.030, 0.190), lf=(44, 12, 0), lk=(0.5, -1, 0.2), ra=(0.080, 0.020, 0.160), rf=(52, 10, 0), rk=(0.4, -1, 0), tail=(-40, 0), fan=0.75)
add('LedgeHang', 96, [(0, HG)], loop=True, air=True, live=lambda f, k: k.update(lean=k['lean'] + A(2.5 * sin(TAU * f / 96), 3 * sin(TAU * f / 96), 1.5 * sin(TAU * f / 96 + 1)), la=k['la'] + A(0, 0.018 * sin(TAU * f / 96 - 0.6), 0), ra=k['ra'] + A(0, 0.024 * sin(TAU * f / 96 - 1), 0), tail=k['tail'] + A(6, 12) * sin(TAU * f / 96 - 1.6), wag=1.6))
TWO = dict(Lsheath=0, L=('up', (0.105, -0.150, 0.905), HK()), R=('up', (0.105, -0.150, 0.905), HK()))
add('LedgeCatch', 12, [(0, key(HG, hip=(0, 0.05, 0.03), lean=(-24, 0, 0), la=(0.09, -0.10, 0.20), ra=(0.09, -0.08, 0.19), **TWO)), (4, key(HG, lean=(12, 0, 0), hip=(0, 0.05, 0.05), la=(0.09, 0.13, 0.18), ra=(0.09, 0.16, 0.21), **TWO), 'out'), (12, HG)], air=True)
FLR = lambda x, y, z=0.090: ('floor', (x, y, z), w(e=(0.9, 0.7, 0.5)))
PULL = key(HG, hip=(0, 0.02, 0.03), lean=(18, 0, 0), sp=(8, 0, 0), Lsheath=0, L=FLR(0.125, -0.190, 0.555), R=FLR(0.125, -0.190, 0.555), la=(0.105, -0.03, 0.300), ra=(0.105, -0.06, 0.310), nk=(-14, 0, 0), hd=(-4, 0, 0), tail=(20, 0), fan=1.2)
PERCH = key(K, Rhilt=0, Lsheath=0, L=FLR(0.115, -0.210), R=FLR(0.115, -0.225), lean=(48, 10, 0))
add('LedgeGetup', 33, [(0, HG), (4, key(HG, hip=(0, 0.04, 0.035), la=(0.105, -0.06, 0.34), ra=(0.105, -0.05, 0.33), **TWO)), (11, PULL, 'out'), (18, PERCH, 'in'), (24, key(K, hip=(0, 0.070, -0.190))), (33, G)], air=True)
add('LedgeRoll', 49, [(0, HG), (8, PULL, 'out')] + [(12 + f * 37 / 40, k, *e) for f, k, *e in roll(40)[1:]], air=True)
add('LedgeJump', 10, [(0, HG), (4.5, key(PULL, hip=(0, 0, 0.02), la=(0.105, -0.05, 0.33), ra=(0.105, -0.05, 0.33)), 'out'), (10, LEAP, 'out')], air=True)
add('LedgeTrumped', 30, [(0, key(HG, **TWO)), (8, key(FALL, lean=(-30, 0, 0), hd=(-20, 0, 0), jaw=10, Lsheath=0, L=('balance', (0.320, -0.06, 0.700))), 'out'), (30, FALL)], air=True)
# held by the collar at the end of her left arm; the right hangs ready
GH = N(hip=(0.010, 0.010, -0.066), lean=(4, -16, 0), sp=(3, -4, 0), ch=(0, -8, 0), nk=(-2, 8, 0), hd=(5, 6, 4), Lsheath=0, L=('claw', (0.080, -0.330, 0.690), dict(c=0.75, w=1.0)), R=('claw', (0.230, 0.020, 0.560), dict(c=0.7)), la=(0.110, -0.110, Z), lf=(0, 6, 0), lk=(0.35, -1, 0), ra=(0.125, 0.095, Z), rf=(0, 40, 0), rk=(0.6, -1, 0), tail=(14, 0), fan=1.15)
add('GrabHold', 44, [(0, GH), (22, key(GH, hip=(0.012, 0.012, -0.072), hd=(6, 2, 5), Lat=(0.080, -0.326, 0.698))), (44, GH)])
# back on her platform: knees together on her own tails, hands in her lap, eyes shut
SEAT = key(B, hip=(0, 0.02, -0.300), lean=(0, 14, 0), sit=1, sp=(2, 0, 0), ch=(0, 0, 0), nk=(4, 0, 0), hd=(8, -8, 4), L=('chest', (0.060, -0.200, 0.440)), R=('chest', (0.075, -0.205, 0.440)), la=(0.080, 0.150, 0.100), lf=(66, 4, 0), lt=-30, lk=(0.25, -1, 0.05), ra=(0.080, 0.150, 0.100), rf=(66, 4, 0), rt=-30, rk=(0.25, -1, 0.05), tail=(10, 0), fan=1.35)
add('Respawn', 100, [(0, SEAT)], loop=True, live=breathe(100, 0.8))

STATES = {
    'idle': 'Idle', 'idleFidget': 'IdleFidget', 'walkSlow': 'Walk', 'walk': 'Jog', 'run': 'Run', 'dash': 'Run', 'initialDash': 'InitialDash', 'dashTurn': 'DashTurn', 'skid': 'Skid', 'runTurn': 'RunTurn', 'turn': 'Turn', 'crawl': 'Crawl',
    'crouchDown': 'CrouchDown', 'crouch': 'Crouch', 'crouchUp': 'CrouchUp', 'jumpSquat': 'JumpSquat', 'air': 'Air', 'fall': 'Fall', 'djump': 'DoubleJump', 'land': 'Land', 'landFallSpecial': 'LandHard', 'fallSpecial': 'FallSpecial', 'airDodge': 'AirDodge',
    'shieldOn': 'ShieldOn', 'shield': 'Shield', 'shieldOff': 'ShieldOff', 'shieldHit': 'ShieldHit', 'shieldBreak': 'ShieldBreak', 'dizzy': 'Dizzy', 'parry': 'Parry', 'spotDodge': 'SpotDodge', 'roll': 'Roll', 'rollBack': 'RollBack',
    'hit': 'Hit', 'hitHeavy': 'HitHeavy', 'hitFront': 'Hit', 'hitBack': 'HitBack', 'hitAbove': 'HitAbove', 'hitBelow': 'HitBelow', 'hitAir': 'HitAir', 'hitStagger': 'HitStagger', 'launch': 'Launch', 'tumble': 'Tumble', 'thrown': 'Thrown',
    'captured': 'Captured', 'capturedHit': 'CapturedHit', 'stuck': 'Stuck', 'lieDown': 'LieDown', 'lie': 'Lie', 'lieFaceDown': 'LieFaceDown', 'getUp': 'GetUp', 'getUpDown': 'GetUpDown', 'getUpTrip': 'GetUpTrip', 'tech': 'Tech', 'techRoll': 'TechRoll',
    'techRollBack': 'TechRollBack', 'grabHold': 'GrabHold', 'hang': 'LedgeHang', 'ledgeWait': 'LedgeHang', 'ledgeCatch': 'LedgeCatch', 'ledgeGetup': 'LedgeGetup', 'ledgeRoll': 'LedgeRoll', 'ledgeJump': 'LedgeJump', 'ledgeTrumped': 'LedgeTrumped',
    'respawn': 'Respawn',
}
CLIP_OF = {}                                                                              # (move: (clip, share of it at the hit)): acts.py fills it
