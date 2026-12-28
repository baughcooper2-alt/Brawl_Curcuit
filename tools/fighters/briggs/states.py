"""Briggs's states: his stance, how he gets about, and everything that isn't a move (his moves are in acts.py). What each is meant to say:
docs/briggs-motion.md. How a key pose reads: kit/motion.py; the crate, the helmet and what he pulls out: gear.py (pk, ore, hat, rail ...)."""
import numpy as np

from anatomy import *
from motion import STYLES, base, clip, key, lowest, place
from poser import FOOT, M, PAW, in_chest, pose, solve, step, toe_bend

TAU = 2 * np.pi
sin, cos = np.sin, np.cos
W = dict(w=1.0)
w = lambda **k: dict(k, w=1.0)
STYLES.update({                 # claws point, palm faces, elbow sticks out, curl
    'claw': ((0.02, -0.44, -0.90), (-0.72, 0.55, -0.30), (0.95, 0.45, 0.10), 0.18),       # hanging in front of him, turned out like a mole's
    'load': ((0.20, 0.45, 0.87), (-0.25, -0.88, 0.42), (0.95, 0.35, -0.10), 0.12),        # cocked behind the shoulder
    'rake': ((0.0, -1.0, -0.05), (-0.95, -0.05, -0.30), (0.95, 0.35, 0.05), 0.10),        # out in front, edge first
    'press': ((0.10, -0.45, 0.88), (-0.05, -0.90, -0.42), (0.95, 0.30, -0.25), 0.02),     # both palms against something
    'scoop': ((0.05, -0.80, 0.60), (-0.20, 0.55, 0.80), (0.9, 0.55, -0.1), 0.16),         # a shovel, open side up
    'high': ((0.12, -0.10, 0.98), (-0.20, -0.95, -0.10), (0.95, -0.15, -0.15), 0.06),
    'dig': ((0.05, -0.50, -0.86), (-0.10, 0.80, -0.55), (0.95, 0.45, 0.35), 0.12),        # into the floor, scooping towards him
    'trail': ((0.22, 0.86, -0.45), (-0.90, 0.10, -0.10), (0.90, 0.20, 0.45), 0.22),       # tucked back
    'fling': ((0.86, -0.12, 0.34), (0.10, -0.92, -0.35), (0.35, 0.85, -0.20), 0.05),
    'gate': ((-0.42, -0.12, 0.90), (0.20, 0.96, 0.18), (0.75, -0.55, -0.60), 0.22),       # a forearm across the front of him
    'hug': ((-0.88, -0.36, 0.05), (-0.25, 0.92, 0.10), (0.95, 0.10, 0.05), 0.24),         # wrapped round something
    'strap': ((-0.15, 0.62, 0.75), (-0.30, 0.55, -0.70), (0.95, -0.55, 0.10), 0.30),      # back over the shoulder, on the crate's rim
})
C = {}
B = base()
# --- the stance: hunched, feet wide, hips forward under the crate, both claws hanging ahead of him; his left side nearer the fight -------
G = key(B, hip=(0.010, -0.012, -0.038), lean=(13, 14, -1.5), sp=(5, 3, 1), ch=(8, 5, 1), nk=(-6, -8, 0), hd=(1, -6, -3),
        L=('claw', (0.300, -0.235, 0.440), dict(f=(0.02, -0.54, -0.84))), R=('claw', (0.375, -0.130, 0.425), dict(f=(0.12, -0.42, -0.90))),
        la=(0.215, -0.050, 0.120), lf=(0, 22, 0), lk=(0.45, -1, 0), ra=(0.225, 0.080, 0.120), rf=(0, 30, 0), rk=(0.75, -1, 0))
S = lambda **k: key(G, **k)
STAND = {n: G[n] for n in ('la', 'lf', 'lk', 'lw', 'lt', 'ra', 'rf', 'rk', 'rw', 'rt')}


SLOW = {'ShieldOn', 'ShieldOff', 'ShieldHit', 'Parry', 'HitAir', 'HitHeavy', 'Captured', 'LedgeJump', 'LedgeTrumped'}     # (the weight on his back gets there late)


def add(name, total, keys, **kw):
    if name in SLOW:
        keys = [(round(q[0] * (1 + 0.28 * (1 - q[0] / total)), 1), *q[1:]) for q in keys]
    C['Briggs_' + name] = clip(total, keys, **kw)


# --- the crate is a solid thing: what may lie or roll on it --------------------------------------------------------------------------------
_c, _s = np.cos(np.radians(7)), np.sin(np.radians(7))
_CR = np.array([[1, 0, 0], [0, _c, -_s], [0, _s, _c]])
CORNERS = np.array([CRATE + _CR @ A(x * 0.212 * q, y * 0.150 * q, z) for x in (-1, 1) for y in (-1, 1) for z, q in ((-0.185, 0.82), (0.185, 1.0))]
                   + [CRATE + _CR @ A(x, y, 0.33) for x in (-0.13, 0.0, 0.13) for y in (-0.05, 0.05)])


def ground(f, k):
    """Whatever is lowest, crate and rocks too, just touches the floor (for lying and rolling: clips made with air=True)."""
    p = place(k)
    D, H, _, _ = solve(p)
    q = CORNERS if k['ore'] > 0.5 else CORNERS[:8]
    lo = min(lowest(p), ((q - PACK) @ D['pack'].T + H['pack'])[:, 2].min() if k['pkw'] < 0.5 else 9)
    k['off'] = k['off'] + A(0, 0, -lo)


def still(f, k):
    """A slow heavy breath that lifts the crate; the claws hang and sway after it, and one of them taps when he has nothing to dig."""
    u = TAU * f / 144
    s = sin(u)
    k['hip'] = k['hip'] + A(0.008 * sin(u - 0.7), 0.003 * s, 0.0095 * s)
    k['lean'] = k['lean'] + A(0, 0, 1.2 * sin(u - 0.7))
    k['ch'] = k['ch'] + A(-3.4 * sin(u - 0.3), 1.6 * sin(u - 1.0), 0)
    k['hd'] = k['hd'] + A(2.2 * sin(u - 1.0), 1.5 * sin(u - 1.6), 1.6 * sin(u - 1.3))
    k['pk'] = k['pk'] + A(-2.4 * sin(u - 1.0), 0, 1.6 * sin(u - 1.4))
    k['Lat'] = k['Lat'] + A(0.006 * sin(u - 1.4), 0.014 * sin(u - 1.1), 0.010 * sin(u - 1.0))
    k['Rat'] = k['Rat'] + A(-0.006 * sin(u - 1.6), 0.016 * sin(u - 1.5), 0.010 * sin(u - 1.2))
    k['Lc'] = k['Lc'] + 0.24 * max(0, sin(u * 3 + 0.4)) ** 6 * (0.5 - 0.5 * cos(u))


def breathe(n, amp=1.0):
    def live(f, k):
        s = sin(TAU * f / n)
        k['hip'] = k['hip'] + A(0, 0, 0.007 * amp * s)
        k['ch'] = k['ch'] + A(-2.4 * amp * sin(TAU * f / n - 0.4), 0, 0)
        k['hd'] = k['hd'] + A(1.5 * amp * sin(TAU * f / n - 0.9), 0, 0)
        k['pk'] = k['pk'] + A(-2.0 * amp * sin(TAU * f / n - 0.8), 0, 0)
        for h, ph in (('L', 0.6), ('R', 1.1)):
            k[h + 'at'] = k[h + 'at'] + A(0, 0.005, 0.009) * sin(TAU * f / n - ph) * amp * (1 - k[h + 'w'])
    return live


def shiver(a, b, deg, hz=11):
    """Straining under a load between frames a and b."""
    def live(f, k):
        if a <= f <= b:
            q = sin(TAU * hz * f / 60)
            k['ch'] = k['ch'] + A(deg * 0.5 * q, deg * q, deg * 0.4 * q)
            k['pk'] = k['pk'] + A(0, 0, deg * 1.5 * sin(TAU * hz * f / 60 + 2))
            for h in 'LR':
                k[h + 'at'] = k[h + 'at'] + A(0, 0, 0.0030 * deg * sin(TAU * hz * f / 60 + 1))
    return live


def both(*lives):
    def live(f, k):
        for q in lives:
            q(f, k)
    return live


# =====================================================================================================================
# Getting about
# =====================================================================================================================
def feet(p, t, duty, stride, land, off, lift, x=0.195, toe_out=20, knee=0.5, mid=0.0, **kw):
    for s, m, o in (('.l', 1, 0.0), ('.r', -1, 0.5)):
        y, z, pt = step(FOOT, t + o, duty, stride, land, off, lift, **kw)
        p['ankle' + s] = A(x * m, ANKLE[1] - mid - y, z)
        p['foot' + s] = A(pt, toe_out * m, 0)
        p['toes' + s] = toe_bend(pt, t + o, duty)
        p['knee' + s] = A(knee * m, -1, 0)


def arm(p, s, at, fingers, palm, elbow, curl):
    m = M[s]
    p['hand' + s] = in_chest(p, A(*at) * m)
    for q, v in (('fingers', fingers), ('palm', palm), ('elbow', elbow)):
        p[q + s] = in_chest(p, A(*v) * m, True)
    p['curl' + s] = curl


thud = lambda c, late=0.0: max(0.0, cos(2 * c - late)) ** 3          # a bump twice a cycle, just after each foot comes down


def walk(t):
    """Heavy and in no hurry: each foot comes down flat, his whole weight rolls over it, and the claws swing after like buckets on ropes."""
    p = pose()
    t = (2 * t) % 1.0
    c = TAU * t
    feet(p, t, 0.62, 0.215, -14, 30, 0.052, x=0.190, toe_out=22, knee=0.55, hold=0.52, swing_pitch=18, carry=0.35)
    side, dip = sin(c + 0.35), cos(2 * c - 0.9)
    p['hips'] = A(0.034 * side, -0.004, -0.046 - 0.014 * dip)
    p['hips_r'] = A(11 + 1.5 * dip, -12 * cos(c), 5.5 * side)
    p['spine'] = A(5, 6 * cos(c - 0.3), -4 * side)
    p['chest'] = A(8 + 3.0 * cos(2 * c - 1.8), 11 * cos(c - 0.5), -3 * side)
    p['neck'] = A(-6, 0, 0)
    p['head'] = A(1 + 2.5 * cos(2 * c - 2.4), -3 * cos(c - 0.3), 3 * sin(c - 0.6))
    p['pk'] = A(-4 * thud(c, 1.3), 5 * cos(c - 1.2), 4 * sin(c - 0.7))
    for s, o in (('.l', 0.0), ('.r', np.pi)):
        q = cos(c + o - 0.9)                                                                  # (behind the step they belong to)
        arm(p, s, (0.350, -0.100 + 0.105 * q, 0.405 + 0.022 * q * q - 0.008 * dip), (0.10, -0.30 + 0.30 * cos(c + o - 1.4), -0.95), (-0.80, 0.40, -0.25), (0.95, 0.45, 0.1), 0.18 + 0.05 * sin(c * 2 + o))
    return p


def jog(t):
    """Leaning into it, elbows out, forearms going up and down like the rods of an engine."""
    p = pose()
    c = TAU * t
    feet(p, t, 0.42, 0.245, -8, 46, 0.075, x=0.180, toe_out=16, knee=0.45, mid=0.02, hold=0.20, swing_pitch=46, carry=0.5)
    side, dip = sin(c + 0.3), cos(2 * c - 1.2)
    p['hips'] = A(0.024 * side, -0.010, -0.052 - 0.024 * dip)
    p['hips_r'] = A(21 + 2.5 * dip, -13 * cos(c), 5 * side)
    p['spine'] = A(6, 6 * cos(c - 0.2), -3 * side)
    p['chest'] = A(8 + 4 * cos(2 * c - 2.1), 15 * cos(c - 0.35), -2 * side)
    p['neck'] = A(-12, 0, 0)
    p['head'] = A(-1 + 3 * cos(2 * c - 2.6), -4 * cos(c), 2 * side)
    p['pk'] = A(-7 * thud(c, 1.7), 5 * cos(c - 1.2), 5 * sin(c - 0.6))
    for s, o in (('.l', 0.0), ('.r', np.pi)):
        q = cos(c + o - 0.5)                                                                  # (1: forward and up)
        arm(p, s, (0.330 - 0.050 * q, -0.150 + 0.130 * q * -1, 0.500 + 0.130 * q), (-0.05, -0.80, 0.10 + 0.62 * q), (-0.90, 0.20, 0.10), (0.95, 0.55, -0.15), 0.42)
    return p


def run(t):
    """A ram: helmet down, crate up, both claws swept back; the short legs hammer the floor and it all shakes."""
    p = pose()
    c = TAU * t
    feet(p, t, 0.36, 0.400, -8, 60, 0.170, x=0.165, toe_out=10, knee=0.40, mid=0.030, hold=0.10, swing_pitch=66, carry=0.6)
    dip, side = cos(2 * c - 1.5), sin(c + 0.3)
    p['hips'] = A(0.032 * side, 0.020, -0.058 - 0.050 * dip)
    p['hips_r'] = A(43 + 8 * dip, -20 * cos(c), 9 * side)
    p['spine'] = A(6 + 4.0 * cos(2 * c - 2.0), 9 * cos(c), -5 * side)
    p['chest'] = A(8 + 8.0 * cos(2 * c - 2.4), 21 * cos(c - 0.3), -4 * side)
    p['neck'] = A(-16, 0, 0)
    p['head'] = A(1 + 7 * cos(2 * c - 2.8), -9 * cos(c), 3 * side)
    p['pk'] = A(-15 * thud(c, 2.0) + 4, 7 * cos(c - 1.0), 10 * sin(c - 0.7))
    b = cos(2 * c - 2.7)
    for s, o in (('.l', 0.0), ('.r', np.pi)):
        q = cos(c + o - 0.6)
        arm(p, s, (0.385, 0.115 - 0.130 * q, 0.440 + 0.040 * b - 0.060 * q), (0.24, 0.55 - 0.45 * q + 0.08 * b, -0.76 - 0.20 * q), (-0.90, 0.20, 0.05), (0.90, 0.10, 0.55), 0.24)  # (they row: one hauled up behind as the other comes through)
    return p


def crawl(t):
    """All fours and quick: this is how he's happiest. The claws reach out, dig in and haul the floor towards him."""
    p = pose()
    c = TAU * t
    side = sin(c + 0.2)
    p['hips'] = A(0.026 * side, 0.110, -0.135 + 0.010 * cos(2 * c))
    p['hips_r'] = A(60, -13 * cos(c), 7 * side)
    p['spine'] = A(0, 0, 7 * cos(c))
    p['chest'] = A(0, 0, 11 * cos(c - 0.3))
    p['neck'] = A(-24, 0, 0)
    p['head'] = A(6 + 3 * cos(2 * c - 1), 5 * cos(c), 5 * side)
    p['pk'] = A(4 * cos(2 * c - 1.5), 0, 9 * sin(c - 0.6))
    for s, m, o in (('.l', 1, 0.0), ('.r', -1, 0.5)):
        y, z, pt = step(FOOT, t + o, 0.60, 0.150, 0, 40, 0.045, hold=0.3, swing_pitch=30, carry=0.4)
        p['ankle' + s] = A(0.240 * m, 0.190 - y, z)
        p['foot' + s] = A(pt, 34 * m, 0)
        p['toes' + s] = toe_bend(pt, t + o, 0.60)
        p['knee' + s] = A(1.0 * m, -0.7, 0.2)
        u = (t + o + 0.45) % 1.0
        if u < 0.60:                                                                          # hauling
            q = u / 0.60
            y, z, d = 0.085 - 0.170 * q, 0.200 + 0.012 * sin(np.pi * q), 0.25 + 1.05 * q
        else:                                                                                 # lifted out, over and in again
            q = (u - 0.60) / 0.40
            e = q * q * (3 - 2 * q)
            y, z, d = -0.085 + 0.170 * e, 0.200 + 0.115 * sin(np.pi * q), 1.30 * (1 - e) ** 2 - 1.1 * 2 * q * (1 - q) + 0.25 * e
        p['hand' + s] = A(0.285 * m, -0.265 - y, z)
        p['fingers' + s] = A(0.10 * m, -cos(d), -sin(d))
        p['palm' + s] = A(-0.15 * m, sin(d) * 0.98, -cos(d))
        p['elbow' + s] = A(1.0 * m, 0.45, 0.35)
        p['curl' + s] = 0.12
    return p


def back(t):
    """Small careful steps away, claws up between him and whoever it is."""
    p = pose()
    c = TAU * t
    feet(p, -t, 0.66, 0.120, -6, 14, 0.036, x=0.205, toe_out=22, knee=0.6, hold=0.6, swing_pitch=8, carry=0.3)
    side, dip = sin(c + 0.2), cos(2 * c - 0.9)
    p['hips'] = A(0.024 * side, 0.030, -0.072 - 0.008 * dip)
    p['hips_r'] = A(8, 8 * cos(c) + 8, 3 * side)
    p['spine'] = A(6, 0, -2 * side)
    p['chest'] = A(10, -6 * cos(c) + 6, 0)
    p['neck'] = A(-4, 0, 0)
    p['head'] = A(4, -4, 2 * side)
    p['pk'] = A(-3 * dip, 0, 3 * sin(c - 0.8))
    b = 0.012 * sin(2 * c)
    arm(p, '.l', (0.215, -0.285, 0.640 + b), (-0.10, -0.62, 0.78), (-0.30, -0.70, -0.60), (0.95, 0.4, -0.35), 0.10)
    arm(p, '.r', (0.250, -0.235, 0.590 - b), (-0.12, -0.70, 0.70), (-0.30, -0.65, -0.65), (0.95, 0.4, -0.35), 0.12)
    return p


C['Briggs_Idle'] = clip(144, [(0, G)], loop=True, live=still)
C['Briggs_Walk'] = (2.10, 2 * 0.215 / 0.62, True, walk)
C['Briggs_Jog'] = (0.74, 0.245 / 0.42, True, jog)
C['Briggs_Run'] = (0.56, 0.400 / 0.36, True, run)
C['Briggs_Crawl'] = (0.72, 0.170 / 0.60, True, crawl)
C['Briggs_WalkBack'] = (1.10, 0.120 / 0.66, True, back)


def raw(p, **k):
    """A solver pose off a movement clip as a key pose (feet and hands where they stand)."""
    q = key(B, hip=p['hips'], lean=p['hips_r'], sp=p['spine'], ch=p['chest'], nk=p['neck'], hd=p['head'], jaw=p['jaw'], pk=p['pk'])
    for s, U, l in (('.l', 'L', 'l'), ('.r', 'R', 'r')):
        m = M[s]
        q[U + 'at'], q[U + 'w'], q[U + 'f'], q[U + 'p'], q[U + 'e'], q[U + 'c'], q[U + 'ext'] = p['hand' + s] * m, 1.0, p['fingers' + s] * m, p['palm' + s] * m, p['elbow' + s] * m, p['curl' + s], p['ext' + s]
        q[l + 'a'], q[l + 'f'], q[l + 't'], q[l + 'k'] = p['ankle' + s] * m, p['foot' + s] * A(1, m[0], m[0]), p['toes' + s], p['knee' + s] * m
    return key(q, **k)


RUN0 = raw(run(0.0))
BACKS = dict(L=('trail', (0.355, 0.110, 0.425), dict(f=(0.24, 0.60, -0.76))), R=('trail', (0.355, 0.120, 0.420), dict(f=(0.24, 0.60, -0.76))))
# sits back on one foot, crate and all, then shoves off it
COIL = S(hip=(0.010, 0.085, -0.105), lean=(26, -16, 4), sp=(10, -4, 0), ch=(10, -8, 0), nk=(-12, 10, 0), hd=(6, 8, 0), L=('claw', (0.260, -0.260, 0.460)), R=('trail', (0.360, 0.150, 0.440)),
         la=(0.190, -0.150, 0.120), lf=(-10, 12, 0), ra=(0.210, 0.170, 0.135), rf=(16, 26, 0), rt=-16)
SHOVE = S(hip=(0, -0.070, -0.060), lean=(48, 14, -4), sp=(6, 4, 0), ch=(4, 4, 0), nk=(-20, -8, 0), hd=(4, -4, 0), pk=(10, 0, 0), **BACKS,
          la=(0.170, -0.200, 0.190), lf=(4, 8, 0), lk=(0.4, -1, 0.1), ra=(0.170, 0.225, 0.215), rf=(62, 12, 0), rt=-40)
add('InitialDash', 11, [(0, key(COIL, hip=(0.01, 0.060, -0.085), lean=(24, -6, 2))), (3, COIL, 'out'), (6.5, SHOVE, 'in'), (11, RUN0)])
add('DashTurn', 11, [(0, key(COIL, hip=(0, 0.05, -0.080), lean=(10, 10, -6))), (4, key(COIL, lean=(18, 44, 16), sp=(8, 14, 0), ch=(8, 20, 0), hd=(6, 26, 0), pk=(0, -16, 12), L=('fling', (0.360, -0.130, 0.560)), R=('trail', (0.350, 0.160, 0.460))), 'out'), (7.5, SHOVE, 'in'), (11, RUN0)])
# sits down against his own weight, one claw ploughing the floor; the crate comes up behind and pushes him on
BRAKE = S(hip=(0.02, 0.135, -0.125), lean=(-10, 24, 12), sp=(4, 6, 4), ch=(8, 6, 4), nk=(0, -8, 0), hd=(6, -6, -8), L=('fling', (0.400, -0.120, 0.720)), R=('dig', (0.400, 0.090, 0.255), w(f=(0.22, -0.40, -0.90), p=(-0.2, 0.85, -0.45))),
          la=(0.200, -0.115, 0.130), lf=(-18, 12, 0), lk=(0.4, -1, 0.1), ra=(0.250, 0.150, 0.120), rf=(0, 40, 0))
NUDGE = S(hip=(0.005, -0.050, -0.052), lean=(27, 10, 0), sp=(8, 0, 0), ch=(12, 2, 0), nk=(-12, -6, 0), hd=(6, -4, 0), pk=(14, 0, 0), L=('claw', (0.290, -0.275, 0.440), dict(f=(0.02, -0.7, -0.7))), R=('claw', (0.350, -0.200, 0.410), dict(f=(0.1, -0.6, -0.78))))
add('Skid', 15, [(0, key(BRAKE, lean=(8, 20, 8), hip=(0.015, 0.080, -0.085))), (3.5, BRAKE, 'out3'), (8, key(BRAKE, hip=(0.02, 0.120, -0.118), pk=(-10, 0, 0))), (11.6, NUDGE, 'in'), (15, key(G, hip=(0.01, -0.018, -0.046), lean=(16, 14, -1)), 'out')])
add('RunTurn', 12, [(0, key(BRAKE, lean=(6, 16, 8), hip=(0.02, 0.09, -0.100))), (4, key(BRAKE, lean=(14, 46, 18), sp=(6, 14, 0), ch=(10, 22, 0), hd=(8, 34, 0), pk=(0, -20, 16)), 'out'), (8, COIL, 'in'), (12, SHOVE, 'out')])
add('Turn', 11, [(0, S(hip=(0.02, 0.01, -0.052), lean=(14, 26, 3), hd=(3, 14, 0))), (4, S(hip=(0.03, 0.02, -0.075), lean=(16, 40, 6), sp=(6, 12, 0), ch=(10, 18, 0), hd=(6, 40, 0), pk=(0, -24, 10), L=('claw', (0.330, -0.200, 0.440)), R=('claw', (0.330, -0.200, 0.410)))),
                 (7.5, S(hip=(-0.012, -0.02, -0.050), lean=(15, 8, -4), ch=(10, -4, 0), pk=(0, 15, -9), R=('claw', (0.400, -0.040, 0.410)))), (11, G)])
# shrugs the crate up onto his shoulders, looks into one claw for something shiny, blows on it, back to work
SHRUG0 = S(hip=(0.010, 0.010, -0.082), lean=(20, 10, 0), ch=(14, 4, 0), hd=(12, -4, 0), L=('claw', (0.310, -0.190, 0.385)), R=('claw', (0.360, -0.130, 0.375)))
SHRUG1 = S(hip=(0.010, -0.040, -0.004), lean=(0, 12, 0), sp=(-3, 2, 0), ch=(-6, 4, 0), nk=(4, -6, 0), hd=(-6, -8, 4), pk=(-15, 0, 4), hatup=0.03, L=('claw', (0.340, -0.060, 0.480)), R=('claw', (0.370, 0.010, 0.480)), lf=(8, 22, 0), rf=(8, 30, 0))
LOOK_ = S(hip=(-0.020, 0.0, -0.045), lean=(10, -4, 3), sp=(4, -4, 0), ch=(8, -6, 0), hd=(18, 22, 8), L=('scoop', (0.200, -0.270, 0.585), dict(f=(-0.35, -0.62, 0.62), p=(-0.45, 0.62, 0.62), c=0.24)))
add('IdleFidget', 190, [(0, G), (14, SHRUG0, 'io'), (20, SHRUG1, 'in'), (25, key(SHRUG1, hip=(0.01, -0.02, -0.062), lean=(17, 12, 0), ch=(12, 4, 0), hd=(8, -6, 0), pk=(10, 0, -3), hatup=0, L=('claw', (0.310, -0.190, 0.395)), R=('claw', (0.365, -0.140, 0.385))), 'in'), (38, G),
                        (56, G), (72, LOOK_, 'io'), (100, key(LOOK_, hd=(20, 18, 14), hip=(-0.022, 0.002, -0.050), Lat=(0.195, -0.275, 0.600))), (112, key(LOOK_, hd=(24, 16, 4), nk=(4, 0, 0), ch=(2, -6, 0))), (116, key(LOOK_, hd=(30, 16, 4), nk=(10, 0, 0), ch=(14, -6, 0)), 'in'), (132, key(LOOK_, hd=(14, 18, 10))), (166, key(G, hip=(0.016, -0.01, -0.046))), (190, G)])

# --- down: both claws on the floor, ready to go under ---
K = S(hip=(0.005, 0.085, -0.140), lean=(48, 8, 0), sp=(8, 0, 0), ch=(8, 0, 0), nk=(-26, -4, 0), hd=(4, -4, -2), L=('dig', (0.290, -0.290, 0.205), w(f=(0.05, -0.62, -0.78), p=(-0.15, 0.78, -0.60))), R=('dig', (0.300, -0.220, 0.200), w(f=(0.08, -0.55, -0.83), p=(-0.15, 0.80, -0.55))),
      la=(0.245, 0.060, 0.120), lf=(0, 32, 0), lk=(1, -0.8, 0.1), ra=(0.245, 0.135, 0.120), rf=(0, 38, 0), rk=(1, -0.8, 0.1))
add('CrouchDown', 8, [(0, S(hip=(0, 0.02, -0.080), lean=(24, 8, 0))), (4, key(K, hip=(0.005, 0.090, -0.158), hd=(10, -4, 0), pk=(8, 0, 0)), 'in'), (8, K, 'out')])


def paws(f, k):
    breathe(120, 0.8)(f, k)
    for h, o in (('L', 0.0), ('R', 0.5)):                                                     # the claws knead the floor in turn
        q = max(0, sin(TAU * (f / 60 + o))) ** 4
        k[h + 'at'] = k[h + 'at'] + A(0, -0.012, 0.018) * q
        k[h + 'c'] = k[h + 'c'] + 0.10 * q


add('Crouch', 120, [(0, K)], loop=True, live=paws)
add('CrouchUp', 9, [(0, key(K, hip=(0.005, 0.06, -0.110))), (5, S(hip=(0.01, -0.030, -0.016), lean=(6, 12, 0), ch=(2, 4, 0), pk=(-9, 0, 0)), 'out'), (9, G)])

# --- guard: forearms crossed in front of him ---
X = lambda dy=0.0, dz=0.0: dict(L=('gate', (0.045, -0.300 + dy, 0.640 + dz)), R=('gate', (0.050, -0.345 + dy, 0.600 + dz)))
SH = S(hip=(0.005, 0.035, -0.092), lean=(16, 8, 0), sp=(6, 0, 0), ch=(9, 2, 0), nk=(0, -4, 0), hd=(12, -6, 0), la=(0.235, -0.040, 0.120), ra=(0.240, 0.110, 0.120), **X())
add('ShieldOn', 6, [(0, S(hip=(0, 0.02, -0.070), **X(0.05, -0.06))), (3, key(SH, hip=(0.005, 0.040, -0.108), hd=(16, -6, 0), pk=(6, 0, 0)), 'out'), (6, SH)])
add('Shield', 88, [(0, SH)], loop=True, live=breathe(88, 0.7))
add('ShieldOff', 11, [(0, SH), (4, S(hip=(0.005, -0.030, -0.030), lean=(6, 12, 0), ch=(0, 4, 0), pk=(-8, 0, 0), L=('fling', (0.380, -0.200, 0.560)), R=('fling', (0.390, -0.150, 0.540))), 'out'), (11, G)])
add('ShieldHit', 14, [(0, key(SH, hip=(0.005, 0.090, -0.100), lean=(4, 8, 0), hd=(22, -6, 0), pk=(-12, 0, 0), **X(0.05, 0.02))), (3, key(SH, hip=(0.005, 0.105, -0.112), lean=(1, 8, 0), hd=(20, -6, 0), **X(0.045, 0.02)), 'out'), (8, key(SH, hip=(0.005, 0.040, -0.102), pk=(7, 0, 0))), (14, SH)])
# bats it aside with the back of a forearm
PY = S(hip=(0, -0.040, -0.070), lean=(10, 34, 0), sp=(2, 10, 0), ch=(2, 22, 0), hd=(3, -8, 0), pk=(0, -14, 6), R=('gate', (0.220, -0.330, 0.760), dict(f=(0.35, -0.35, 0.87), p=(0.10, 0.93, 0.30), c=0.35)), L=('trail', (0.350, 0.100, 0.480)))
add('Parry', 20, [(0, key(SH, ch=(8, -14, 0))), (2.5, PY, 'out3'), (9, key(PY, lean=(10, 37, 0), ch=(2, 25, 0), Rat=(0.250, -0.310, 0.750))), (20, G)])
FLOP = dict(L=('claw', (0.320, -0.170, 0.370), dict(f=(0.05, -0.15, -0.99))), R=('claw', (0.340, -0.130, 0.360), dict(f=(0.05, -0.10, -0.99))))
DZ = S(hip=(0, 0.01, -0.052), lean=(14, 0, 0), sp=(10, 0, 0), ch=(16, 0, 0), nk=(12, 0, 0), hd=(24, 0, 0), hat=(6, 0, 22), jaw=10, la=(0.215, -0.02, 0.120), ra=(0.215, 0.05, 0.120), **FLOP)
OUTX_ = lambda z: dict(L=('fling', (0.440, -0.020, 0.660 + z), dict(f=(0.75, 0.05, 0.65))), R=('fling', (0.440, -0.040, 0.640 + z), dict(f=(0.80, 0.0, 0.55))))
add('ShieldBreak', 40, [(0, key(SH, lean=(4, 8, 0), **OUTX_(0.0))), (4, S(hip=(0, 0.07, -0.010), lean=(-22, 0, 0), sp=(-8, 0, 0), ch=(-14, 0, 0), nk=(-10, 0, 0), hd=(-26, 0, 0), jaw=18, hatup=0.07, hat=(-18, 0, 10), pk=(-14, 0, 0), **OUTX_(0.10)), 'out3'),
                        (15, S(hip=(0.02, 0.06, -0.050), lean=(-10, 0, 6), ch=(-4, 0, 0), hd=(-8, 0, 12), jaw=14, hatup=0.0, hat=(4, 0, 18), **OUTX_(-0.10))), (26, S(hip=(-0.01, 0.0, -0.070), lean=(20, 0, -5), ch=(16, 0, 0), hd=(26, 0, -8), jaw=12, hat=(8, 0, 24), pk=(12, 0, 0), **FLOP), 'in'), (40, DZ)])
add('Dizzy', 120, [(0, key(DZ, hip=(0.034, 0, -0.052), lean=(10, 0, -10), hd=(20, 14, 16), hat=(4, 0, 30), pk=(0, 0, 9))), (30, key(DZ, hip=(0.020, -0.034, -0.080), lean=(22, 4, -5), hd=(32, 0, 12), hat=(10, 0, 22), pk=(9, 0, 3))),
                   (60, key(DZ, hip=(-0.034, 0.006, -0.052), lean=(12, 0, 10), hd=(18, -16, -12), hat=(4, 0, -8), pk=(0, 0, -9))), (90, key(DZ, hip=(-0.014, 0.046, -0.076), lean=(0, -4, 4), hd=(6, -4, -4), hat=(-4, 0, 10), pk=(-9, 0, -3)))], loop=True)

# =====================================================================================================================
# In the air
# =====================================================================================================================
AIR = S(hip=(0, 0, 0.0), lean=(12, 14, 0), sp=(5, 4, 0), ch=(6, 4, 0), nk=(-8, -6, 0), hd=(4, -8, 2), L=('claw', (0.330, -0.250, 0.560), dict(f=(0.18, -0.72, -0.55))), R=('claw', (0.410, -0.090, 0.580), dict(f=(0.50, -0.45, -0.62))),
        la=(0.195, -0.070, 0.215), lf=(16, 20, 0), lw=1, lk=(0.8, -1, 0.2), ra=(0.205, 0.050, 0.180), rf=(34, 26, 0), rw=1, rk=(0.9, -1, 0))
FALL = S(hip=(0, 0, 0.0), lean=(6, 10, 0), sp=(2, 2, 0), ch=(4, 2, 0), nk=(0, -4, 0), hd=(16, -8, 0), pk=(-10, 0, 0), hatup=0.015, L=('fling', (0.430, -0.060, 0.740), dict(f=(0.72, -0.10, 0.62))), R=('fling', (0.440, -0.020, 0.700), dict(f=(0.80, -0.05, 0.50))),
         la=(0.215, -0.050, 0.190), lf=(10, 28, 0), lw=1, lk=(1, -0.9, 0.1), ra=(0.215, 0.055, 0.175), rf=(24, 30, 0), rw=1, rk=(1, -0.9, 0.1))
LEAP = S(hip=(0, -0.010, 0.030), lean=(0, 8, 0), sp=(-4, 0, 0), ch=(-8, 2, 0), nk=(-2, 0, 0), hd=(-16, -4, 0), pk=(10, 0, 0), L=('high', (0.290, -0.150, 0.915)), R=('high', (0.300, -0.080, 0.945)),
         la=(0.165, 0.040, 0.115), lf=(54, 14, 0), lt=-26, lw=1, lk=(0.4, -1, 0), ra=(0.175, 0.085, 0.120), rf=(60, 18, 0), rt=-26, rw=1, rk=(0.4, -1, 0))
SQUAT = key(K, hip=(0.005, 0.070, -0.150), lean=(44, 4, 0), L=('trail', (0.350, 0.130, 0.420)), R=('trail', (0.350, 0.150, 0.410)), nk=(-18, 0, 0), hd=(2, 0, 0), pk=(9, 0, 0), la=(0.235, 0.010, 0.120), ra=(0.240, 0.090, 0.120))
add('JumpSquat', 20, [(0, key(SQUAT, hip=(0, 0.04, -0.105), lean=(30, 6, 0))), (4.5, SQUAT, 'out'), (8.4, key(SQUAT, hip=(0, 0.015, -0.080), lean=(22, 6, 0), ch=(2, 0, 0), L=('claw', (0.340, -0.150, 0.430)), R=('claw', (0.360, -0.120, 0.430))), 'in'), (11, LEAP, 'out'), (14.5, key(LEAP, hip=(0, 0, 0.026), lean=(4, 8, 0), pk=(-8, 0, 0), hatup=0.02)), (20, AIR)], air=True)
add('Air', 54, [(0, AIR)], loop=True, air=True, live=breathe(54, 1.0))


def flap(f, k):
    s = sin(TAU * f / 22)
    k['Lat'] = k['Lat'] + A(0, 0.006, 0.016) * s
    k['Rat'] = k['Rat'] + A(0, 0.006, 0.016) * sin(TAU * f / 22 + 1.5)
    k['la'] = k['la'] + A(0, 0.014 * sin(TAU * f / 44), 0)
    k['pk'] = k['pk'] + A(3 * s, 0, 2 * sin(TAU * f / 22 + 1))


add('Fall', 44, [(0, FALL)], loop=True, air=True, live=flap)
# claws together, straight down, the crate on top of him
DIVE = S(hip=(0, 0, 0.02), lean=(54, 0, 0), sp=(8, 0, 0), ch=(10, 0, 0), nk=(-12, 0, 0), hd=(24, 0, 0), L=('dig', (0.140, -0.290, 0.560), dict(f=(-0.06, -0.72, -0.69), p=(-0.85, 0.4, 0))), R=('dig', (0.140, -0.290, 0.560), dict(f=(-0.06, -0.72, -0.69), p=(-0.85, 0.4, 0))),
         la=(0.180, 0.100, 0.260), lf=(56, 16, 0), lw=1, lk=(0.8, -1, 0), ra=(0.180, 0.130, 0.240), rf=(60, 16, 0), rw=1, rk=(0.8, -1, 0))
add('FastFall', 30, [(0, DIVE)], loop=True, air=True, live=lambda f, k: k.update(pk=k['pk'] + A(-6 + 3 * sin(TAU * f / 10), 0, 2 * sin(TAU * f / 15)), lean=k['lean'] + A(0, 0, 1.5 * sin(TAU * f / 30))))
BALL_ = S(hip=(0, 0, 0.0), lean=(26, 0, 0), sp=(22, 0, 0), ch=(22, 0, 0), nk=(16, 0, 0), hd=(18, 0, 0), headw=0, L=('hug', (0.180, -0.310, 0.470), dict(f=(-0.72, -0.20, -0.62))), R=('hug', (0.190, -0.330, 0.430), dict(f=(-0.72, -0.20, -0.62))),
          la=(0.170, -0.145, 0.275), lf=(16, 14, 0), lw=1, lk=(0.75, -1, 0.35), ra=(0.170, -0.130, 0.262), rf=(18, 14, 0), rw=1, rk=(0.75, -1, 0.35))
# a slow, round somersault; the crate swings him over
add('DoubleJump', 28, [(0, key(LEAP, hip=(0, 0, -0.01), lean=(14, 0, 0), headw=0)), (3, key(BALL_, turn=(14, 0, 0)), 'out'), (9, key(BALL_, turn=(120, 0, 0), pk=(-10, 0, 0)), 'in'), (16, key(BALL_, turn=(268, 0, 0), pk=(-6, 0, 0)), 'lin'), (21, key(FALL, turn=(350, 0, 0), headw=0, hd=(6, 0, 0), pk=(8, 0, 0)), 'out'), (28, key(AIR, turn=(360, 0, 0), headw=0, hd=(8, 0, 0)))], air=True)
WIDE = dict(la=(0.275, -0.040, 0.120), lf=(0, 34, 0), lk=(1, -0.8, 0), ra=(0.280, 0.080, 0.120), rf=(0, 40, 0), rk=(1, -0.8, 0), lw=0, rw=0)
LD = S(hip=(0, 0.040, -0.148), lean=(28, 6, 0), sp=(8, 0, 0), ch=(12, 0, 0), nk=(-8, 0, 0), hd=(16, -4, 0), pk=(13, 0, 0), L=('claw', (0.400, -0.220, 0.350)), R=('claw', (0.420, -0.160, 0.350)), **WIDE)
add('Land', 14, [(0, key(FALL, hip=(0, 0, -0.050), pk=(-6, 0, 0), **STAND)), (2.6, LD, 'out'), (6, key(LD, hip=(0, 0.030, -0.128), pk=(-5, 0, 0), lean=(22, 6, 0))), (14, G)])
HARD = key(K, hip=(0, 0.080, -0.172), lean=(60, 0, 0), sp=(10, 0, 0), ch=(10, 0, 0), nk=(-12, 0, 0), hd=(24, 0, 0), hat=(14, 0, 0), pk=(16, 0, 0), L=('dig', (0.370, -0.260, 0.185), W), R=('dig', (0.380, -0.230, 0.185), W), jaw=8, la=(0.280, 0.04, 0.120), ra=(0.285, 0.10, 0.120))
add('LandHard', 24, [(0, key(HARD, hip=(0, 0.05, -0.110), lean=(28, 0, 0), pk=(-8, 0, 0), hat=(0, 0, 0))), (3, HARD, 'out'), (6, key(HARD, hip=(0, 0.075, -0.150), pk=(-6, 0, 0), lean=(54, 0, 0))), (11, key(HARD, hip=(0, 0.080, -0.162), pk=(4, 0, 0))), (18, S(hip=(0.01, -0.03, -0.040), lean=(18, 8, 0), hat=(6, 0, 0), pk=(-6, 0, 0))), (24, G)])
HELP = S(hip=(0, 0, 0.01), lean=(-6, 0, 0), sp=(2, 0, 0), ch=(4, 0, 0), nk=(2, 0, 0), hd=(22, 0, 0), hatup=0.03, pk=(-12, 0, 0), jaw=6, L=('fling', (0.420, -0.03, 0.830), dict(f=(0.55, -0.1, 0.82))), R=('fling', (0.420, -0.03, 0.830), dict(f=(0.55, -0.1, 0.82))),
         la=(0.200, -0.06, 0.170), lf=(20, 26, 0), lw=1, lk=(1, -0.8, 0), ra=(0.200, 0.02, 0.150), rf=(30, 26, 0), rw=1, rk=(1, -0.8, 0))
add('FallSpecial', 40, [(0, HELP)], loop=True, air=True, live=lambda f, k: k.update(lean=k['lean'] + A(0, 0, 5 * sin(TAU * f / 40)), la=k['la'] + A(0, 0.040 * sin(TAU * f / 20), 0), ra=k['ra'] - A(0, 0.040 * sin(TAU * f / 20), 0),
                                                                                Lat=k['Lat'] + A(0, 0.03 * cos(TAU * f / 20), 0.025 * sin(TAU * f / 20)), Rat=k['Rat'] + A(0, -0.03 * cos(TAU * f / 20), -0.025 * sin(TAU * f / 20))))
# the air dodge: a ball of fur and claws
CURL = key(BALL_, headw=1, hd=(30, 0, 0), L=('gate', (0.090, -0.330, 0.640), dict(f=(-0.62, -0.10, 0.76))), R=('gate', (0.100, -0.390, 0.580), dict(f=(-0.66, -0.10, 0.72))))
add('AirDodge', 49, [(0, key(AIR, lean=(6, 0, 0), hd=(12, 0, 0), L=('fling', (0.400, -0.140, 0.640)), R=('fling', (0.400, -0.140, 0.620)))), (4, CURL, 'out3'), (12, key(CURL, lean=(32, 0, 0), pk=(8, 0, 0))), (28, key(CURL, lean=(24, 0, 0))), (34, key(FALL, lean=(-4, 10, 0), ch=(-6, 0, 0)), 'out'), (49, FALL)], air=True)
# down a hole that shuts over his head, then up out of it (the game throws the earth)
DOWN_ = key(K, headw=1, lw=0, rw=0, L=('gate', (0.150, -0.260, 0.760), dict(f=(-0.40, 0.25, 0.88))), R=('gate', (0.160, -0.300, 0.720), dict(f=(-0.40, 0.25, 0.88))), lean=(20, 0, 0), hip=(0, 0.02, -0.120), hd=(24, 0, 0))
add('SpotDodge', 26, [(0, key(DOWN_, hip=(0, 0.02, -0.110), off=(0, 0, -0.06))), (3, key(DOWN_, off=(0, 0, -0.52)), 'in'), (6, key(DOWN_, off=(0, 0, -0.66)), 'out'), (13, key(DOWN_, off=(0, 0, -0.64))), (17.5, key(LEAP, off=(0, 0, 0.02), lw=0, rw=0, hd=(-4, 0, 0)), 'in'), (20, key(LEAP, off=(0, 0, 0.05), lw=0, rw=0, hd=(0, 0, 0)), 'out'), (23, key(LD, hip=(0, 0.03, -0.10))), (26, G)], air=True)


def roll(n, way=1, end=G):
    """Shoulders under, over the crate with a bump, and up onto his feet; way -1: backwards, claws over his face."""
    tuck = key(BALL_, L=CURLS[0], R=CURLS[1]) if way < 0 else BALL_
    t = lambda d: (way * d, 0, 0)
    dip = key(tuck, lw=0, rw=0, la=(0.215, 0.02, 0.120), ra=(0.215, 0.06, 0.120), lf=(0, 20, 0), rf=(0, 20, 0), hip=(0, 0.03, -0.135), lean=(40, 0, 0) if way > 0 else (4, 0, 0), headw=0)
    up_ = key(SQUAT, turn=t(360), headw=0, hd=(-10, 0, 0), hip=(0, 0.05, -0.130), L=('claw', (0.340, -0.200, 0.400)), R=('claw', (0.360, -0.160, 0.390)))
    return [(0, key(dip, hip=(0, 0.02, -0.095), lean=(26, 0, 0) if way > 0 else (10, 0, 0))), (n * 0.12, dip, 'out'), (n * 0.30, key(tuck, turn=t(100)), 'in'), (n * 0.48, key(tuck, turn=t(190), pk=(6, 0, 0)), 'lin'), (n * 0.62, key(tuck, turn=t(275), pk=(-6, 0, 0)), 'lin'),
            (n * 0.78, up_, 'out'), (n, key(end, turn=t(360), headw=0, hd=(-1, 0, 0)))]


CURLS = ('gate', (0.090, -0.330, 0.640), dict(f=(-0.62, -0.10, 0.76))), ('gate', (0.100, -0.390, 0.580), dict(f=(-0.66, -0.10, 0.72)))


def lay(name, total, keys, live=None, **kw):
    """A clip on the floor in any position: it rests on whatever is lowest."""
    add(name, total, keys, air=True, live=both(live, ground) if live else ground, **kw)


lay('Roll', 30, roll(30))
lay('RollBack', 35, roll(35, -1))

# =====================================================================================================================
# Being hit, thrown, floored: the crate and the helmet get it worst
# =====================================================================================================================
OW = lambda l, r: dict(L=('fling', l, dict(c=0.08)), R=('fling', r, dict(c=0.08)))
H1 = S(hip=(0, 0.080, -0.060), lean=(-14, -12, 2), sp=(-6, -4, 0), ch=(-8, -14, 0), nk=(-6, 0, 0), hd=(-18, -14, -8), jaw=14, hat=(-12, 0, -8), hatup=0.03, pk=(-13, 0, 6), **OW((0.420, -0.200, 0.600), (0.420, -0.040, 0.520)))
add('Hit', 22, [(0, H1), (4, key(H1, hip=(0, 0.098, -0.072), lean=(-18, -14, 2), hat=(-6, 0, -12)), 'out'), (10, S(hip=(0, 0.02, -0.080), lean=(22, 6, 0), ch=(14, 0, 0), hd=(14, -4, 0), hat=(8, 0, 6), pk=(14, 0, -4)), 'in'), (15, S(hip=(0.01, -0.02, -0.050), hat=(2, 0, 3), pk=(-5, 0, 0))), (22, G)])
HA = S(hip=(0, 0.050, -0.150), lean=(26, 8, 0), sp=(12, 0, 0), ch=(14, 0, 0), nk=(10, 0, 0), hd=(34, 0, 0), jaw=8, hat=(16, 0, 0), pk=(12, 0, 0), **WIDE, **OW((0.420, -0.12, 0.420), (0.420, -0.10, 0.400)))
add('HitAbove', 22, [(0, HA), (4, key(HA, hip=(0, 0.055, -0.166)), 'out'), (10, key(HA, hip=(0, 0.03, -0.120), pk=(-8, 0, 0), hat=(8, 0, 6))), (22, G)])
HU = S(hip=(0, 0.045, 0.0), lean=(-12, 0, 0), sp=(-10, 0, 0), ch=(-12, 0, 0), nk=(-12, 0, 0), hd=(-40, 6, 0), jaw=16, hat=(-16, 0, 6), hatup=0.06, pk=(-16, 0, 0), la=(0.205, 0.0, 0.135), lf=(30, 26, 0), lt=-26, ra=(0.210, 0.08, 0.135), rf=(30, 24, 0), rt=-26, **OW((0.430, -0.06, 0.540), (0.430, -0.04, 0.560)))
add('HitBelow', 22, [(0, HU), (4, key(HU, hip=(0, 0.055, 0.004)), 'out'), (11, S(hip=(0, 0.02, -0.110), lean=(20, 4, 0), hat=(8, 0, 0), pk=(12, 0, 0)), 'in'), (22, G)])
HB = S(hip=(0, -0.080, -0.060), lean=(30, 20, 0), sp=(-6, 4, 0), ch=(-14, 10, 0), nk=(-12, 0, 0), hd=(-22, 10, 0), jaw=12, hat=(14, 0, 0), pk=(15, 10, 0), la=(0.200, -0.170, 0.120), **OW((0.430, 0.060, 0.700), (0.430, 0.060, 0.680)))
add('HitBack', 22, [(0, HB), (4, key(HB, hip=(0, -0.098, -0.072), lean=(34, 20, 0)), 'out'), (11, S(hip=(0, -0.01, -0.076), lean=(4, 14, 0), pk=(-12, 0, 0), hat=(-4, 0, 0))), (22, G)])
HS = key(H1, hip=(0, 0.110, -0.075), lean=(-24, -20, -6), hd=(-28, -20, -12), ra=(0.210, 0.180, 0.120), la=(0.205, -0.120, 0.190), lf=(-20, 14, 0), jaw=20, hatup=0.06, hat=(-22, 0, -14), pk=(-16, 0, 10), **OW((0.440, -0.200, 0.780), (0.430, -0.100, 0.720)))
add('HitStagger', 32, [(0, HS), (5, key(HS, hip=(0, 0.132, -0.084), lean=(-28, -22, -6)), 'out'), (12, S(hip=(0.03, 0.09, -0.110), lean=(8, -16, 8), hd=(18, -10, 6), hat=(10, 0, 16), pk=(-8, 0, -12), la=(0.215, 0.050, 0.120), ra=(0.215, 0.190, 0.120), **OW((0.420, -0.12, 0.50), (0.430, 0.02, 0.44)))),
                      (20, S(hip=(-0.02, 0.0, -0.090), lean=(28, 4, -5), hd=(14, 0, -4), hat=(8, 0, -8), pk=(14, 0, 6)), 'in'), (26, S(hip=(0.01, -0.02, -0.050), hat=(2, 0, 4), pk=(-5, 0, 0))), (32, G)])
FLOAT = dict(la=(0.215, -0.150, 0.230), lf=(-6, 24, 0), lw=1, lk=(1, -0.9, 0.2), ra=(0.205, -0.020, 0.170), rf=(26, 24, 0), rw=1, rk=(0.9, -1, 0))
HF = key(H1, hip=(0, 0.02, 0.0), lean=(-24, -12, 0), hd=(-22, -14, -8), **FLOAT)
add('HitAir', 24, [(0, HF), (5, key(HF, lean=(-32, -14, 0)), 'out'), (24, key(HF, lean=(-14, -8, 0), jaw=6, hd=(-6, -8, 0), pk=(4, 0, 0), hat=(-2, 0, 4), hatup=0))], air=True)
H2 = key(H1, hip=(0, 0.080, 0.0), lean=(-36, -14, 0), sp=(-10, -4, 0), ch=(-12, -14, 0), hd=(-44, -14, -10), jaw=22, hatup=0.08, hat=(-24, 0, -12), pk=(-16, 0, 10), **FLOAT, L=('fling', (0.300, -0.300, 0.780), dict(f=(0.35, -0.75, 0.55))), R=('fling', (0.380, -0.230, 0.820), dict(f=(0.55, -0.60, 0.58))))
add('HitHeavy', 30, [(0, H2), (4.5, key(H2, lean=(-44, -16, 0)), 'out'), (30, key(H2, lean=(-38, -14, 0), jaw=14, hatup=0.04))], air=True)
LIMP = S(hip=(0, 0, 0.01), lean=(-10, 0, 0), sp=(-8, 4, 0), ch=(-8, 8, 0), nk=(-8, 0, 0), hd=(-14, 10, 0), headw=0, jaw=14, hatup=0.03, L=('fling', (0.430, -0.220, 0.720)), R=('fling', (0.440, 0.020, 0.660)),
         la=(0.210, 0.090, 0.180), lf=(44, 24, 0), lw=1, lk=(0.8, -1, 0), ra=(0.220, -0.140, 0.230), rf=(0, 28, 0), rw=1, rk=(1, -0.9, 0.2))


def limp(f, k):
    k['Lat'] = k['Lat'] + A(0, 0.04 * sin(TAU * f / 20), 0.04 * sin(TAU * f / 20 + 1))
    k['Rat'] = k['Rat'] + A(0, 0.04 * sin(TAU * f / 20 + 2), 0)
    k['la'] = k['la'] + A(0, 0.035 * sin(TAU * f / 20), 0)
    k['ra'] = k['ra'] + A(0, 0.035 * sin(TAU * f / 20 + 2.4), 0)
    k['pk'] = k['pk'] + A(8 * sin(TAU * f / 20 + 1), 0, 6 * sin(TAU * f / 20))
    k['hat'] = k['hat'] + A(8 * sin(TAU * f / 20 + 2), 0, 8 * sin(TAU * f / 20 + 1))


add('Launch', 40, [(0, key(LIMP, turn=(-58, 0, 0)))], loop=True, air=True, live=limp)
add('Tumble', 48, [(0, LIMP), (11, key(LIMP, turn=(-90, 14, 0), sp=(-2, 4, 0)), 'lin'), (22.5, key(LIMP, turn=(-180, 0, 0)), 'lin'), (35, key(LIMP, turn=(-270, -14, 0), sp=(-2, 4, 0)), 'lin'), (47, key(LIMP, turn=(-352, 0, 0)), 'lin'), (47.99, key(LIMP, turn=(-360, 0, 0)), 'lin')], air=True)
add('Thrown', 30, [(0, key(LIMP, turn=(-40, 0, 0))), (30, key(LIMP, turn=(-80, 0, 0), la=(0.21, 0.0, 0.17)), 'out')], air=True)
CAP = S(hip=(0, 0.020, 0.0), lean=(-4, 0, 0), sp=(-2, 0, 0), ch=(-4, 0, 0), nk=(-6, 0, 0), hd=(-14, 6, 0), jaw=10, L=('head', (0.230, -0.260, 0.660), dict(c=0.2)), R=('head', (0.230, -0.270, 0.630), dict(c=0.2)), la=(0.200, -0.04, 0.150), lf=(30, 20, 0), lk=(1, -0.9, 0), ra=(0.200, 0.05, 0.140), rf=(34, 20, 0), rk=(1, -0.9, 0))
add('Captured', 48, [(0, CAP), (10, key(CAP, lean=(-2, 9, 4), hd=(-10, -10, 6), la=(0.20, -0.12, 0.19), pk=(0, -9, 6))), (24, key(CAP, hd=(-12, 0, 0))), (35, key(CAP, lean=(-4, -9, -4), hd=(-14, 16, -5), ra=(0.20, -0.06, 0.19), pk=(0, 9, -6)))], loop=True, air=True)
add('CapturedHit', 10, [(0, key(CAP, sp=(22, 0, 0), ch=(16, 0, 0), hd=(20, 0, 0), jaw=22, hip=(0, 0.07, 0.01), hatup=0.04, hat=(10, 0, 8))), (10, CAP)], air=True)
# flat on his back he's a turtle: propped on the crate, legs and claws in the air, nothing touching down
UPB = key(B, hip=(0, 0, 0), turn=(-62, 0, 0), headw=0, sp=(4, 0, 0), ch=(2, 0, 0), nk=(4, 0, 0), hd=(8, 16, 0), hat=(10, 0, 10), jaw=6, L=('wide', (0.440, -0.03, 0.560), dict(f=(0.75, 0.30, -0.55), p=(0.2, -0.95, 0), c=0.12)), R=('wide', (0.430, 0.00, 0.490), dict(f=(0.55, 0.35, -0.75), p=(0.2, -0.95, 0), c=0.12)),
          la=(0.24, -0.06, 0.135), lf=(20, 34, 0), lk=(1, -0.8, 0), ra=(0.23, -0.15, 0.200), rf=(4, 30, 0), rk=(1, -0.9, 0))
lay('Lie', 110, [(0, UPB)], loop=True, live=breathe(110, 0.6))
DNB = key(B, turn=(86, 0, 0), headw=0, sp=(-3, 0, 0), ch=(-3, 0, 0), nk=(-18, 0, 0), hd=(-10, 24, 0), hat=(-12, 0, 0), jaw=5, L=('up', (0.36, -0.13, 0.80), dict(f=(0.2, 0, 1), p=(0, -1, 0), c=0.1)), R=('up', (0.40, -0.13, 0.70), dict(f=(0.4, 0, 0.9), p=(0, -1, 0), c=0.1)),
          la=(0.24, 0.05, 0.13), lf=(50, 30, 0), lk=(1, -0.5, 0), ra=(0.25, -0.02, 0.17), rf=(48, 34, 0), rk=(1, -0.4, 0))
lay('LieFaceDown', 110, [(0, DNB)], loop=True, live=breathe(110, 0.5))
lay('LieDown', 26, [(0, key(LIMP, turn=(-48, 0, 0), lw=0, rw=0)), (5, key(UPB, turn=(-66, 0, 0), pk=(-6, 0, 0)), 'in'), (11, key(UPB, turn=(-54, 0, 0), la=(0.24, -0.13, 0.20), hd=(20, 14, 0), pk=(4, 0, 0)), 'out'), (17, key(UPB, turn=(-65, 0, 0)), 'in'), (26, UPB)])
PUSH = key(B, hip=(0, 0.12, -0.135), lean=(66, 0, 0), sp=(-4, 0, 0), ch=(-4, 0, 0), nk=(-22, 0, 0), hd=(14, 0, 0), L=('dig', (0.330, -0.300, 0.190), W), R=('dig', (0.340, -0.290, 0.190), W), la=(0.23, 0.30, 0.15), lf=(40, 20, 0), lt=-34, ra=(0.23, 0.27, 0.15), rf=(40, 20, 0), rt=-34)
ROCK_ = key(UPB, turn=(-20, 0, 0), sp=(16, 0, 0), ch=(14, 0, 0), hd=(10, 0, 0), la=(0.24, -0.16, 0.150), ra=(0.24, -0.14, 0.150), L=('dig', (0.350, -0.170, 0.300)), R=('dig', (0.360, -0.150, 0.300)))
# rocks on the crate until he tips forward onto his claws, then shoves the whole lot upright
lay('GetUp', 30, [(0, UPB), (5, key(UPB, turn=(-78, 0, 0), la=(0.24, -0.16, 0.24), ra=(0.23, -0.18, 0.25)), 'out'), (12, ROCK_, 'in'), (18, key(K, headw=0.5, hip=(0, 0.07, -0.150), pk=(10, 0, 0)), 'out'), (24, S(hip=(0.01, -0.03, -0.030), lean=(8, 10, 0), pk=(-9, 0, 0))), (30, G)])
add('GetUpDown', 30, [(0, key(PUSH, headw=0, hip=(0, 0.16, -0.190), lean=(80, 0, 0))), (8, key(PUSH, headw=0.3), 'out'), (16, key(K, headw=0.7, hip=(0, 0.07, -0.150)), 'io'), (23, S(hip=(0.01, -0.03, -0.030), lean=(8, 10, 0), pk=(-9, 0, 0))), (30, G)])
lay('GetUpTrip', 30, [(0, key(UPB, turn=(-44, 0, 0))), (9, ROCK_, 'in'), (16, key(K, headw=0.7, hip=(0, 0.07, -0.150), pk=(8, 0, 0)), 'out'), (23, S(hip=(0.01, -0.03, -0.030), lean=(8, 10, 0), pk=(-9, 0, 0))), (30, G)])
# slaps the floor and bounces up off the crate
lay('Tech', 26, [(0, key(UPB, turn=(-50, 0, 0), la=(0.24, -0.16, 0.24), ra=(0.23, -0.18, 0.25))), (4, key(UPB, turn=(-72, 0, 0), la=(0.24, -0.16, 0.26), ra=(0.23, -0.18, 0.27)), 'out'), (10, ROCK_, 'in'), (15, key(K, headw=0.7, hip=(0, 0.06, -0.150)), 'out'), (20, S(hip=(0.01, -0.03, -0.024), lean=(4, 10, 0), pk=(-9, 0, 0))), (26, G)])
lay('TechRoll', 40, roll(40))
lay('TechRollBack', 40, roll(40, -1))
STK = S(hip=(0, 0, -0.01), lean=(4, 0, 0), jaw=8, la=(0.20, 0.02, 0.120), lf=(0, 16, 0), ra=(0.20, 0.05, 0.120), rf=(0, 16, 0), **OW((0.430, -0.10, 0.62), (0.430, -0.10, 0.62)))
add('Stuck', 50, [(0, STK), (25, key(STK, lean=(4, 16, 6), jaw=12, hat=(0, 0, 14), pk=(0, -10, 8), **OW((0.430, -0.14, 0.72), (0.430, -0.02, 0.52))))], loop=True)

# =====================================================================================================================
# The ledge, coming back, holding on
# =====================================================================================================================
# (the edge is 0.32 m ahead of him and 0.89 m up: CharacterDef.ledgeHang)
HOOK = lambda c=0.30: w(f=(0, -0.80, 0.42), p=(-0.10, -0.42, -0.90), c=c, e=(0.95, 0.2, -0.4))
HG = key(B, hip=(0, 0.02, 0.045), lean=(-4, 0, 0), sp=(-2, 0, 0), ch=(-4, 0, 0), nk=(-6, 0, 0), hd=(-18, 0, 0), pk=(-14, 0, 0), L=('up', (0.215, -0.180, 0.870), HOOK()), R=('up', (0.215, -0.180, 0.870), HOOK()), la=(0.205, -0.030, 0.200), lf=(24, 26, 0), lk=(1, -0.8, 0), ra=(0.200, 0.030, 0.170), rf=(32, 24, 0), rk=(1, -0.8, 0))
SWAY = lambda f, k: k.update(lean=k['lean'] + A(3 * sin(TAU * f / 108), 0, 2.5 * sin(TAU * f / 108 + 1)), la=k['la'] + A(0, 0.018 * sin(TAU * f / 108 - 0.6), 0), ra=k['ra'] + A(0, 0.024 * sin(TAU * f / 108 - 1), 0), pk=k['pk'] + A(4 * sin(TAU * f / 108 - 1), 0, 3 * sin(TAU * f / 108)))
add('LedgeHang', 108, [(0, HG)], loop=True, air=True, live=SWAY)
ONE = key(HG, R=('fling', (0.440, 0.040, 0.560), dict(f=(0.6, 0.2, -0.7))), lean=(-6, -20, 10), ch=(-4, -14, 0), hd=(-14, 14, 0))
add('LedgeCatch', 12, [(0, key(ONE, hip=(0, 0.05, 0.02), lean=(-24, -24, 12), la=(0.18, -0.14, 0.17), ra=(0.18, -0.12, 0.17), pk=(6, 0, 0))), (4.5, key(ONE, lean=(10, -20, 10), hip=(0, 0.05, 0.03), la=(0.19, 0.12, 0.15), ra=(0.19, 0.15, 0.17), pk=(-16, 0, 0)), 'out'), (12, HG)], air=True)
PULL = key(HG, hip=(0, 0.02, 0.02), lean=(20, 0, 0), sp=(8, 0, 0), ch=(6, 0, 0), L=('dig', (0.290, -0.310, 0.560), w(f=(0.05, -0.92, -0.38), p=(-0.1, 0.38, -0.92))), R=('dig', (0.290, -0.310, 0.560), w(f=(0.05, -0.92, -0.38), p=(-0.1, 0.38, -0.92))), la=(0.210, -0.02, 0.235), ra=(0.210, -0.04, 0.240), nk=(-14, 0, 0), hd=(2, 0, 0), pk=(-6, 0, 0))
PERCH = key(K, lean=(52, 0, 0), pk=(12, 0, 0))
add('LedgeGetup', 33, [(0, HG), (5, key(HG, hip=(0, 0.04, 0.02), la=(0.21, -0.05, 0.24), ra=(0.21, -0.04, 0.24))), (12, PULL, 'out'), (18, PERCH, 'in'), (24, key(PERCH, hip=(0.005, 0.080, -0.132), pk=(-4, 0, 0))), (28, S(hip=(0.01, -0.03, -0.034), lean=(9, 10, 0), pk=(-8, 0, 0))), (33, G)], air=True)
lay_ = roll(35)
add('LedgeRoll', 49, [(0, HG), (9, PULL, 'out')] + [(15 + f * 34 / 35, k, e) for f, k, e in ((q[0], q[1], q[2] if len(q) > 2 else 'io') for q in lay_)], air=True, live=lambda f, k: ground(f, k) if f >= 15 else None)
add('LedgeJump', 10, [(0, HG), (4.5, key(PULL, hip=(0, 0, 0.0), la=(0.21, -0.05, 0.25), ra=(0.21, -0.05, 0.25)), 'out'), (10, LEAP, 'out')], air=True)
add('LedgeTrumped', 30, [(0, HG), (8, key(FALL, lean=(-30, 0, 0), hd=(-20, 0, 0), jaw=12, pk=(-14, 0, 0)), 'out'), (30, FALL)], air=True)
# whoever it is, shut between two shovels
GH = S(hip=(0, -0.030, -0.066), lean=(12, 6, 0), sp=(5, 0, 0), ch=(4, 2, 0), nk=(-4, -4, 0), hd=(6, -4, 3), L=('hug', (0.215, -0.330, 0.560), dict(f=(-0.42, -0.90, 0.10), p=(-0.90, 0.40, 0.10), c=0.18)), R=('hug', (0.215, -0.320, 0.570), dict(f=(-0.42, -0.90, 0.10), p=(-0.90, 0.40, 0.10), c=0.18)), la=(0.235, -0.080, 0.120), ra=(0.235, 0.110, 0.120))
add('GrabHold', 48, [(0, GH), (24, key(GH, hip=(0, -0.022, -0.076), hd=(8, -10, 4), pk=(4, 0, 0)))], loop=True)
# they broke out of his claws: back two steps, the crate swinging / he breaks out of somebody else's
add('CatchCut', 30, [(0, key(H1, hip=(0, 0.07, -0.050), jaw=6, **OW((0.430, -0.230, 0.640), (0.430, -0.180, 0.620)))), (7, key(H1, hip=(0.02, 0.115, -0.090), lean=(-8, -8, 6), ra=(0.215, 0.200, 0.120), jaw=6, pk=(-14, 0, -8), **OW((0.430, -0.160, 0.560), (0.430, -0.060, 0.500))), 'out'),
                     (15, S(hip=(-0.01, 0.050, -0.100), lean=(20, 0, -4), la=(0.215, 0.030, 0.120), ra=(0.225, 0.160, 0.120), hd=(12, 0, 0), pk=(12, 0, 6)), 'in'), (30, G)])
add('CaptureCut', 30, [(0, key(H1, lean=(-10, -30, 4), hip=(0, 0.06, -0.040), jaw=10, **OW((0.440, -0.120, 0.760), (0.440, -0.060, 0.740)))), (8, key(H1, hip=(0, 0.105, -0.080), lean=(-6, -10, 0), jaw=4, hat=(4, 0, 14), pk=(-12, 0, 6)), 'out'), (18, S(hip=(0, 0.03, -0.090), lean=(20, 6, 0), hat=(6, 0, 8), pk=(10, 0, 0)), 'in'), (30, G)])

# --- somebody in the crate: bent under them, one claw back over his shoulder to keep them in, their legs kicking (the game's) ---
LOAD = S(hip=(0.010, -0.020, -0.066), lean=(26, 10, 0), sp=(7, 2, 0), ch=(9, 2, 0), nk=(-12, -6, 0), hd=(4, -6, -3), ore=0, R=('strap', (0.300, 0.030, 0.840)), L=('claw', (0.310, -0.235, 0.440)), la=(0.235, -0.060, 0.120), ra=(0.240, 0.090, 0.120))


def fidgety(n):
    """Whoever's in there won't sit still, and it throws him about."""
    def live(f, k):
        u = TAU * f / n
        j = sin(u * 3) + 0.6 * sin(u * 5 + 1)
        k['pk'] = k['pk'] + A(3.5 * j, 0, 5 * sin(u * 2 + 0.6))
        k['lean'] = k['lean'] + A(1.6 * sin(u * 3 - 0.7), 0, 2.2 * sin(u * 2 - 0.3))
        k['hip'] = k['hip'] + A(0.010 * sin(u * 2 - 0.5), 0, 0.007 * sin(u * 3 - 1.0))
        k['hd'] = k['hd'] + A(0, 0, 3 * sin(u * 2 - 1))
        k['Lat'] = k['Lat'] + A(0, 0.014 * sin(u * 2 - 1.2), 0.008 * sin(u * 3))
    return live


add('Carry', 84, [(0, LOAD)], loop=True, live=fidgety(84))


def carry_walk(t):
    """The walk again with a whole person's more weight on it."""
    p = walk(t)
    c = TAU * ((2 * t) % 1.0)
    side = sin(c + 0.35)
    p['hips'] = p['hips'] + A(0.010 * side, -0.006, -0.020)
    p['hips_r'] = p['hips_r'] + A(15, 0, 3 * side)
    p['neck'] = p['neck'] - A(8, 0, 0)
    p['ore'] = 0.0
    p['pk'] = p['pk'] + A(4 * sin(3 * c), 0, 5 * sin(2 * c + 0.6))
    arm(p, '.r', (0.300, 0.030, 0.840), (-0.15, 0.62, 0.75), (-0.30, 0.55, -0.70), (0.95, -0.55, 0.10), 0.30)
    return p


C['Briggs_CarryWalk'] = (1.70, 2 * 0.215 / 0.62, True, carry_walk)
add('CarryAir', 48, [(0, key(LOAD, hip=(0, 0, 0.0), lean=(18, 10, 0), **{n: AIR[n] for n in ('la', 'lf', 'lk', 'lw', 'ra', 'rf', 'rk', 'rw')}))], loop=True, air=True, live=fidgety(48))
# back on his platform: knocks the helmet straight, tugs the kerchief, waits
TIP = S(hip=(0.010, 0.0, -0.036), lean=(9, 10, 0), sp=(3, 2, 0), ch=(5, 4, 0), hd=(10, -8, -6), hat=(10, 0, 16), R=('high', (0.250, -0.200, 0.800), dict(f=(-0.62, -0.10, 0.70), p=(-0.45, 0.65, -0.45), c=0.10)))
add('Respawn', 150, [(0, key(G, hat=(8, 0, 14))), (22, key(G, hat=(8, 0, 14), hd=(6, -10, -10))), (42, TIP, 'io'), (52, key(TIP, hat=(-6, 0, -9), hd=(4, -6, 6), Rat=(0.235, -0.190, 0.830)), 'in'), (62, key(TIP, hat=(0, 0, 3), hd=(8, -6, 0))), (72, key(TIP, hat=(0, 0, 0), hd=(6, -6, 0), hip=(0.01, -0.01, -0.030))), (96, key(G, hat=(0, 0, 0))), (136, key(G, hat=(0, 0, 0), hd=(-2, -8, 2)))], loop=True)

STATES = {
    'idle': 'Idle', 'idleFidget': 'IdleFidget', 'walkSlow': 'Walk', 'walk': 'Jog', 'run': 'Run', 'dash': 'Run', 'initialDash': 'InitialDash', 'dashTurn': 'DashTurn', 'skid': 'Skid', 'runTurn': 'RunTurn', 'turn': 'Turn', 'crawl': 'Crawl', 'walkBack': 'WalkBack',
    'crouchDown': 'CrouchDown', 'crouch': 'Crouch', 'crouchUp': 'CrouchUp', 'jumpSquat': 'JumpSquat', 'air': 'Air', 'fall': 'Fall', 'fastFall': 'FastFall', 'djump': 'DoubleJump', 'land': 'Land', 'landFallSpecial': 'LandHard', 'fallSpecial': 'FallSpecial', 'airDodge': 'AirDodge',
    'shieldOn': 'ShieldOn', 'shield': 'Shield', 'shieldOff': 'ShieldOff', 'shieldHit': 'ShieldHit', 'shieldBreak': 'ShieldBreak', 'dizzy': 'Dizzy', 'parry': 'Parry', 'spotDodge': 'SpotDodge', 'roll': 'Roll', 'rollBack': 'RollBack',
    'hit': 'Hit', 'hitHeavy': 'HitHeavy', 'hitFront': 'Hit', 'hitBack': 'HitBack', 'hitAbove': 'HitAbove', 'hitBelow': 'HitBelow', 'hitAir': 'HitAir', 'hitStagger': 'HitStagger', 'launch': 'Launch', 'tumble': 'Tumble', 'thrown': 'Thrown',
    'captured': 'Captured', 'capturedHit': 'CapturedHit', 'catchCut': 'CatchCut', 'captureCut': 'CaptureCut', 'stuck': 'Stuck', 'lieDown': 'LieDown', 'lie': 'Lie', 'lieFaceDown': 'LieFaceDown', 'getUp': 'GetUp', 'getUpDown': 'GetUpDown', 'getUpTrip': 'GetUpTrip',
    'tech': 'Tech', 'techRoll': 'TechRoll', 'techRollBack': 'TechRollBack', 'grabHold': 'GrabHold', 'hang': 'LedgeHang', 'ledgeWait': 'LedgeHang', 'ledgeCatch': 'LedgeCatch', 'ledgeGetup': 'LedgeGetup', 'ledgeRoll': 'LedgeRoll', 'ledgeJump': 'LedgeJump',
    'ledgeTrumped': 'LedgeTrumped', 'respawn': 'Respawn', 'carry': 'Carry', 'carryWalk': 'CarryWalk', 'carryAir': 'CarryAir',
}
CLIP_OF = {}                                                                              # (move: (clip, share of it at the hit)): acts.py fills it
