"""Kroakus's states: his stance, how he gets about, and everything that isn't a move (his moves are in acts.py). What each is meant
to say: docs/kroakus-motion.md. How a key pose reads: kit/motion.py; where his weapons are: gear.py (kl, kr, ku, cr ...)."""
import numpy as np

from anatomy import *
from motion import STYLES, base, clip, grip, key
from poser import FOOT, M, PAW, in_chest, pose, step, toe_bend

TAU = 2 * np.pi
sin, cos = np.sin, np.cos
W = dict(w=1.0)
w = lambda **k: dict(k, w=1.0)
STYLES.update({                 # fingers point, palm faces, elbow sticks out, curl
    'ward': ((-0.10, -0.60, 0.80), (0.10, -0.86, -0.50), (0.9, 0.35, -0.55), 0.10),       # an open hand held up in front: "come, then"
    'draw': ((-0.35, -0.70, -0.62), (-0.88, 0.05, 0.45), (1, 0.75, 0.20), 0.30),          # hovering over a knife's grip
    'side': ((0.12, -0.30, -0.95), (-0.95, -0.10, -0.05), (0.8, 0.8, 0.1), 0.22),         # hanging ready by his side
    'web': ((0.0, -0.75, -0.65), (0.0, 0.65, -0.75), (1, 0.35, 0.30), 0.04),              # spread, coming down on something
    'fling': ((0.80, 0.25, 0.30), (0.10, -0.85, -0.50), (0.5, 0.8, 0.1), 0.06),           # thrown wide, fingers spread
    'bow': ((-0.95, -0.15, 0.20), (0.0, 0.9, -0.3), (0.9, -0.35, -0.35), 0.15),           # an arm folded across
})
C = {}
B = base()
# --- the stance: a frog's deep, wide seat, back straight; one hand up and open, the other over his knife ----------------------------
G = key(B, hip=(0.006, 0.030, -0.092), lean=(10, 16, 0), sp=(2, 4, 0), ch=(-2, 6, 0), nk=(-4, -8, 0), hd=(3, -8, 3),
        L=('draw', (0.232, -0.135, 0.572)), R=('ward', (0.205, -0.262, 0.675)),
        la=(0.226, 0.055, 0.072), lf=(0, 30, 0), lk=(1, -1.1, 0), ra=(0.214, -0.062, 0.072), rf=(0, 16, 0), rk=(0.95, -1.4, 0))
S = lambda **k: key(G, **k)
STAND = {n: G[n] for n in ('la', 'lf', 'lk', 'lw', 'lt', 'ra', 'rf', 'rk', 'rw', 'rt')}


def add(name, total, keys, **kw):
    C['Kroakus_' + name] = clip(total, keys, **kw)


def still(f, k):
    """Hardly moving: he sinks and rises with one slow breath, his weight always over the same spot; only his fingers are restless."""
    u = TAU * f / 132
    s = sin(u)
    k['hip'] = k['hip'] + A(0.006 * sin(u - 0.6), 0, 0.0085 * s)
    k['ch'] = k['ch'] + A(-2.4 * sin(u - 0.35), 1.2 * sin(u - 0.8), 0)
    k['hd'] = k['hd'] + A(1.8 * sin(u - 0.9), 0, 1.6 * sin(u - 1.2))
    k['Rat'] = k['Rat'] + A(0.004 * sin(u - 1.2), 0.010 * sin(u - 0.9), 0.013 * sin(u - 0.7))
    k['Lat'] = k['Lat'] + A(0.005 * sin(u - 1.0), 0, 0.008 * sin(u - 0.9))
    k['Lc'] = k['Lc'] + 0.20 * max(0, sin(u * 2 + 0.6)) ** 4                                # (the hand by the knife opens and closes)


def breathe(n, amp=1.0):
    def live(f, k):
        s = sin(TAU * f / n)
        k['hip'] = k['hip'] + A(0, 0, 0.006 * amp * s)
        k['ch'] = k['ch'] + A(-1.8 * amp * sin(TAU * f / n - 0.4), 0, 0)
        k['hd'] = k['hd'] + A(1.2 * amp * sin(TAU * f / n - 0.9), 0, 0)
        for h, ph in (('L', 0.5), ('R', 0.9)):
            k[h + 'at'] = k[h + 'at'] + A(0, 0.004, 0.008) * sin(TAU * f / n - ph) * amp * (1 - k[h + 'w'])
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
# Getting about: always low, the head carried level
# =====================================================================================================================
def feet(p, t, duty, stride, land, off, lift, x=0.150, toe_out=12, knee=0.6, **kw):
    for s, m, o in (('.l', 1, 0.0), ('.r', -1, 0.5)):
        y, z, pt = step(FOOT, t + o, duty, stride, land, off, lift, **kw)
        p['ankle' + s] = A(x * m, ANKLE[1] - y, z)
        p['foot' + s] = A(pt, toe_out * m, 0)
        p['toes' + s] = toe_bend(pt, t + o, duty)
        p['knee' + s] = A(knee * m, -1, 0)


def arm(p, s, at, fingers, palm, elbow, curl):
    m = M[s]
    p['hand' + s] = in_chest(p, A(*at) * m)
    for q, v in (('fingers', fingers), ('palm', palm), ('elbow', elbow)):
        p[q + s] = in_chest(p, A(*v) * m, True)
    p['curl' + s] = curl


def walk(t):
    """One foot after the other, each lifted high, held, and set down toe first without a sound; the back never rises. Arms by his sides."""
    p = pose()
    t = (2 * t) % 1.0
    c = TAU * t
    feet(p, t, 0.60, 0.250, 12, 30, 0.085, x=0.168, toe_out=20, knee=0.95, hold=0.62, swing_pitch=26, carry=0.30)
    side, dip = sin(c + 0.2), cos(2 * c - 0.9)
    p['hips'] = A(0.026 * side, 0.020, -0.118 - 0.007 * dip)
    p['hips_r'] = A(13, -9 * cos(c), 3.5 * side)
    p['spine'] = A(3, 5 * cos(c - 0.2), -2.5 * side)
    p['chest'] = A(1 + 1.0 * dip, 10 * cos(c - 0.3), -1.5 * side)
    p['neck'] = A(-7, 0, 0)
    p['head'] = A(2, -2 * cos(c), 0)
    for s, o in (('.l', 0.0), ('.r', np.pi)):
        q = cos(c + o - 0.4)
        arm(p, s, (0.262, 0.012 + 0.040 * q, 0.452 + 0.006 * dip), (0.16, -0.38 + 0.15 * q, -0.90), (-0.85, 0.10, -0.42), (0.9, 0.75, 0.15), 0.16 + 0.06 * sin(c * 2 + o))
    return p


def jog(t):
    """The same crouch at a quick patter: one arm out in front to feel the way, the other trailing behind; neither pumps."""
    p = pose()
    c = TAU * t
    feet(p, t, 0.40, 0.290, 6, 46, 0.078, x=0.140, toe_out=14, knee=0.7, hold=0.24, swing_pitch=60, carry=0.55)
    side, dip = sin(c + 0.2), cos(2 * c - 1.3)
    p['hips'] = A(0.013 * side, 0.004, -0.100 - 0.015 * dip)
    p['hips_r'] = A(23 + 1.5 * dip, -9 * cos(c) + 6, 3 * side)
    p['spine'] = A(5, 4 * cos(c) + 6, -2 * side)
    p['chest'] = A(3 + 2 * cos(2 * c - 2.0), 6 * cos(c - 0.2) + 8, 0)
    p['neck'] = A(-12, -8, 0)
    p['head'] = A(1 + 2 * cos(2 * c - 2.4), -6 - 2 * cos(c), 2)
    b = cos(2 * c - 2.3)
    arm(p, '.r', (0.170, -0.262 + 0.012 * sin(c), 0.690 + 0.014 * b), (-0.18, -0.92, 0.36), (-0.30, -0.36, -0.88), (0.9, 0.25, -0.35), 0.10)
    arm(p, '.l', (0.250, 0.180 + 0.014 * sin(c - 0.4), 0.560 + 0.016 * b), (0.16, 0.80, -0.55), (-0.90, 0.25, 0.10), (0.75, 0.10, 0.70), 0.14)
    return p


def run(t):
    """Flat out: chest nearly level, one arm straight ahead of him and one straight back, held there like a drawn line; the push is a
    frog's: both joints snap straight, then he floats."""
    p = pose()
    c = TAU * t
    feet(p, t, 0.26, 0.350, -10, 56, 0.120, x=0.120, toe_out=8, knee=0.42, hold=0.10, swing_pitch=70, carry=0.55)
    dip = cos(2 * c - 1.65)                                                                  # lowest just after a foot lands
    side = sin(c + 0.2)
    p['hips'] = A(0.010 * side, 0.020, -0.104 - 0.020 * dip)
    p['hips_r'] = A(50 + 2.0 * dip, -9 * cos(c) + 6, 3.0 * side)
    p['spine'] = A(9 + 1.5 * cos(2 * c - 2.2), 5 * cos(c) + 6, -2 * side)
    p['chest'] = A(7 + 2.5 * cos(2 * c - 2.6), 7 * cos(c - 0.2) + 10, 0)
    p['neck'] = A(-24, -8, 0)
    p['head'] = A(-2 + 2.5 * cos(2 * c - 2.9), -4 - 2 * cos(c), 2 * side)
    b, r = cos(2 * c - 2.6), sin(c - 0.3)
    arm(p, '.r', (0.142 + 0.006 * r, -0.130, 0.915 + 0.014 * b), (-0.10, -0.52, 0.86 + 0.06 * b), (-0.72, -0.42, -0.50), (0.9, 0.30, 0.10), 0.05)
    arm(p, '.l', (0.196 + 0.008 * r, 0.170, 0.500 + 0.016 * b), (0.14, 0.46, -0.86 + 0.08 * b), (-0.94, 0.05, 0.0), (0.75, 0.20, 0.60), 0.12)
    return p


def crawl(t):
    """A frog's creep: belly just off the floor, the opposite hand and foot going forward together, elbows and knees out wide."""
    p = pose()
    c = TAU * t
    side = sin(c + 0.2)
    p['hips'] = A(0.016 * side, 0.150, -0.262 + 0.006 * cos(2 * c))
    p['hips_r'] = A(66, -8 * cos(c), 4 * side)
    p['spine'] = A(-4, 0, 5 * cos(c))
    p['chest'] = A(-6, 0, 7 * cos(c - 0.2))
    p['neck'] = A(-26, 0, 0)
    p['head'] = A(8, 3 * cos(c), 3 * side)
    for s, m, o in (('.l', 1, 0.0), ('.r', -1, 0.5)):
        y, z, pt = step(FOOT, t + o, 0.62, 0.150, 0, 34, 0.045, hold=0.4, swing_pitch=24, carry=0.4)
        p['ankle' + s] = A(0.232 * m, 0.105 - y, z)
        p['foot' + s] = A(pt, 34 * m, 0)
        p['toes' + s] = toe_bend(pt, t + o, 0.62)
        p['knee' + s] = A(1.0 * m, -0.7, 0.35)
        y, z, pt = step(PAW, t + o + 0.45, 0.62, 0.150, 0, 40, 0.050, hold=0.5, carry=0.4)
        p['hand' + s] = A(0.190 * m, -0.235 - y, z)
        a, b = cos(np.radians(pt)), sin(np.radians(pt))
        p['fingers' + s], p['palm' + s], p['elbow' + s] = A(0.25 * m, -a, -b), A(0, b, -a), A(1.0 * m, 0.4, 0.45)
        p['curl' + s], p['ext' + s] = 0.05, max(0.0, pt)
    return p


C['Kroakus_Idle'] = clip(132, [(0, G)], loop=True, live=still)
C['Kroakus_Walk'] = (1.60, 2 * 0.250 / 0.60, True, walk)
C['Kroakus_Jog'] = (0.62, 0.290 / 0.40, True, jog)
C['Kroakus_Run'] = (0.50, 0.350 / 0.26, True, run)
C['Kroakus_Crawl'] = (0.80, 0.150 / 0.62, True, crawl)


def raw(p, **k):
    """A solver pose off a movement clip as a key pose (feet and hands where they stand)."""
    q = key(B, hip=p['hips'], lean=p['hips_r'], sp=p['spine'], ch=p['chest'], nk=p['neck'], hd=p['head'], jaw=p['jaw'])
    for s, U, l in (('.l', 'L', 'l'), ('.r', 'R', 'r')):
        m = M[s]
        q[U + 'at'], q[U + 'w'], q[U + 'f'], q[U + 'p'], q[U + 'e'], q[U + 'c'], q[U + 'ext'] = p['hand' + s] * m, 1.0, p['fingers' + s] * m, p['palm' + s] * m, p['elbow' + s] * m, p['curl' + s], p['ext' + s]
        q[l + 'a'], q[l + 'f'], q[l + 't'], q[l + 'k'] = p['ankle' + s] * m, p['foot' + s] * A(1, m[0], m[0]), p['toes' + s], p['knee' + s] * m
    return key(q, **k)


RUN0 = raw(run(0.0))
# he folds down over his toes, then he's a line
COIL = S(hip=(0, 0.075, -0.185), lean=(44, 6, 0), sp=(12, 0, 0), ch=(8, 0, 0), nk=(-22, 0, 0), hd=(4, -4, 0), L=('back', (0.250, 0.120, 0.500), dict(c=0.15)), R=('web', (0.180, -0.235, 0.500)), la=(0.190, 0.075, 0.095), lf=(26, 18, 0), lt=-26, ra=(0.190, -0.050, 0.072))
SHOT = key(RUN0, hip=(0, -0.060, -0.075), lean=(48, 0, 0), la=(0.110, 0.300, 0.180), lf=(74, 6, 0), lt=-30, ra=(0.120, -0.150, 0.200), rf=(12, 8, 0))
add('InitialDash', 11, [(0, key(COIL, hip=(0, 0.060, -0.150), lean=(34, 8, 0))), (2.5, COIL, 'out'), (6.5, SHOT, 'out'), (11, RUN0)], air=True)
add('DashTurn', 11, [(0, key(RUN0, hip=(0, 0.05, -0.120))), (3.5, key(COIL, lean=(36, 34, 14), ch=(6, 18, 0), hd=(4, 26, 0)), 'out'), (7.5, SHOT, 'out'), (11, RUN0)], air=True)
# stops dead on the line: front leg straight out as a brake, back hand up for balance, and holds it
BRAKE = S(hip=(0, 0.100, -0.170), lean=(-6, 26, -4), sp=(4, 6, 0), ch=(2, 8, 0), nk=(0, -10, 0), hd=(4, -4, 0), R=('ward', (0.190, -0.285, 0.640)), L=('fling', (0.340, 0.120, 0.700)),
          la=(0.215, 0.100, 0.072), ra=(0.190, -0.205, 0.072), rf=(-6, 10, 0), rk=(0.5, -1, 0.1))
add('Skid', 15, [(0, key(BRAKE, lean=(10, 20, 0), hip=(0, 0.075, -0.140))), (3, BRAKE, 'out3'), (9, key(BRAKE, hip=(0, 0.090, -0.166))), (15, G)])
add('RunTurn', 12, [(0, key(BRAKE, lean=(16, 14, 0), hip=(0, 0.08, -0.150))), (3.5, key(BRAKE, lean=(12, 40, 14), ch=(4, 22, 0), hd=(4, 30, 0)), 'out'), (8, COIL, 'in'), (12, SHOT, 'out')])
add('Turn', 11, [(0, S(hip=(0, 0.02, -0.105))), (4.6, S(hip=(0, 0.02, -0.120), lean=(12, 34, 0), ch=(0, 20, 0), hd=(4, 26, 0), L=('ward', (0.200, -0.250, 0.640)), R=('draw', (0.232, -0.135, 0.572)))), (11, G)])
# straightens one finger at a time, looks over a shoulder, listens; settles lower than before
EAR = S(hip=(0.012, 0.030, -0.080), lean=(6, 30, 0), sp=(0, 8, 0), ch=(-3, 16, 0), hd=(-3, 44, -8), R=('ward', (0.170, -0.245, 0.760), dict(c=0.02)))
FLIP = lambda c: S(hip=(-0.010, 0.030, -0.084), lean=(8, -2, 0), ch=(0, -10, 0), hd=(14, -20, 6), L=('draw', (0.170, -0.215, 0.560), dict(f=(-0.55, -0.75, 0.30), p=(-0.2, 0.55, 0.8), c=c)), kl=1)
add('IdleFidget', 170, [(0, G), (16, EAR, 'out'), (44, key(EAR, hd=(-4, 47, -9))), (56, S(hip=(0, 0.03, -0.102), hd=(2, -24, 4))), (72, S(hip=(0, 0.03, -0.098), hd=(4, -26, 4))),
                        (86, key(FLIP(0.8), kl=0, L=('draw', (0.150, -0.150, 0.560), dict(c=0.9)))), (89, key(FLIP(0.9), L=('draw', (0.150, -0.160, 0.570), dict(c=0.95)))), (102, FLIP(0.95), 'out'), (126, key(FLIP(0.95), hd=(16, -18, 4))),
                        (140, key(FLIP(0.95), hd=(6, -10, 2), L=('draw', (0.150, -0.160, 0.570), dict(c=0.95)))), (143, key(FLIP(0.7), kl=0, hd=(4, -8, 2), L=('draw', (0.150, -0.150, 0.560), dict(c=0.7)))), (170, G)])

# --- down: a frog at the edge of a pond, hands between his feet ---
K = S(hip=(0, 0.125, -0.246), lean=(56, 6, 0), sp=(8, 0, 0), ch=(4, 0, 0), nk=(-30, -4, 0), hd=(0, -4, 0), L=('floor', (0.100, -0.185, 0.060), w(f=(0.10, -1, -0.10), e=(0.8, 0.5, 0.4))), R=('floor', (0.085, -0.215, 0.060), w(f=(0.10, -1, -0.10), e=(0.8, 0.5, 0.4))),
      la=(0.250, 0.030, 0.072), lf=(0, 38, 0), lk=(1, -0.55, 0.45), ra=(0.246, -0.012, 0.072), rf=(0, 34, 0), rk=(1, -0.6, 0.45))
add('CrouchDown', 7, [(0, S(hip=(0, 0.04, -0.150))), (4, key(K, hip=(0, 0.128, -0.258)), 'out'), (7, K)])
add('Crouch', 110, [(0, K)], loop=True, live=breathe(110, 0.8))
add('CrouchUp', 8, [(0, key(K, hip=(0, 0.10, -0.205))), (4.4, S(hip=(0, 0.03, -0.074)), 'out'), (8, G)])

# --- guard: arms crossed in front, bracers out, seat sunk ---
X = lambda dy=0.0: dict(L=('bow', (0.030, -0.225 + dy, 0.705), dict(f=(-0.55, -0.20, 0.80), p=(0.1, 0.95, 0.2), c=0.95)), R=('bow', (0.045, -0.255 + dy, 0.675), dict(f=(-0.60, -0.20, 0.78), p=(0.1, 0.95, 0.2), c=0.95)))
SH = S(hip=(0, 0.050, -0.142), lean=(14, 10, 0), sp=(6, 0, 0), ch=(6, 2, 0), nk=(0, -4, 0), hd=(10, -6, 0), la=(0.226, 0.090, 0.072), ra=(0.214, -0.080, 0.072), **X())
add('ShieldOn', 6, [(0, S(hip=(0, 0.03, -0.12), **X(0.05))), (3, key(SH, hip=(0, 0.052, -0.152)), 'out'), (6, SH)])
add('Shield', 80, [(0, SH)], loop=True, live=breathe(80, 0.6))
add('ShieldOff', 11, [(0, SH), (4, S(hip=(0, 0.02, -0.085), L=('fling', (0.300, -0.130, 0.560)), R=('ward', (0.230, -0.280, 0.640))), 'out'), (11, G)])
add('ShieldHit', 14, [(0, key(SH, hip=(0, 0.085, -0.150), lean=(4, 10, 0), hd=(18, -6, 0), **X(0.045))), (3, key(SH, hip=(0, 0.092, -0.156), lean=(2, 10, 0), **X(0.03)), 'out'), (8, key(SH, hip=(0, 0.060, -0.148))), (14, SH)])
# turned aside with one open hand, the other already on the knife
add('Parry', 20, [(0, SH), (2.5, S(hip=(0, -0.010, -0.110), lean=(8, 32, 0), ch=(0, 20, 0), hd=(2, -4, 0), R=('ward', (0.150, -0.300, 0.780), dict(f=(-0.45, -0.35, 0.82), p=(-0.65, -0.70, -0.2), c=0.02)), L=('draw', (0.190, -0.125, 0.555), dict(c=0.7))), 'out3'),
                  (9, S(hip=(0, -0.006, -0.114), lean=(8, 34, 0), ch=(0, 22, 0), hd=(2, -5, 0), R=('ward', (0.170, -0.290, 0.770), dict(f=(-0.45, -0.35, 0.82), p=(-0.65, -0.70, -0.2), c=0.02)), L=('draw', (0.190, -0.125, 0.555), dict(c=0.7)))), (20, G)])
FLOP = dict(L=('hang', (0.235, -0.060, 0.400), dict(c=0.2)), R=('hang', (0.235, -0.030, 0.400), dict(c=0.2)))
DZ = S(hip=(0, 0.01, -0.062), lean=(8, 0, 0), sp=(8, 0, 0), ch=(12, 0, 0), nk=(14, 0, 0), hd=(24, 0, 0), la=(0.180, 0.02, 0.072), ra=(0.180, -0.02, 0.072), jaw=12, **FLOP)
add('ShieldBreak', 40, [(0, SH), (4, S(hip=(0, 0.05, -0.02), lean=(-20, 0, 0), ch=(-16, 0, 0), nk=(-12, 0, 0), hd=(-30, 0, 0), jaw=18, L=('fling', (0.37, 0.03, 0.80)), R=('fling', (0.37, 0.01, 0.80))), 'out3'),
                        (17, S(hip=(0, 0.05, -0.04), lean=(-12, 0, 0), ch=(-8, 0, 0), hd=(-14, 0, 10), jaw=16, L=('fling', (0.35, 0.02, 0.62)), R=('fling', (0.35, 0.02, 0.60)))), (40, DZ)])
add('Dizzy', 110, [(0, key(DZ, hip=(0.022, 0, -0.062), lean=(6, 0, -7), hd=(22, 14, 12))), (28, key(DZ, hip=(0.024, -0.016, -0.09), lean=(13, 0, -8), hd=(32, 0, 18))), (55, key(DZ, hip=(0, 0.02, -0.055), lean=(2, 0, 0), hd=(8, -18, -4))), (82, key(DZ, hip=(-0.026, 0, -0.088), lean=(9, 0, 8), hd=(28, -12, -18)))], loop=True)

# =====================================================================================================================
# In the air: folded like a frog, then shot out straight
# =====================================================================================================================
AIR = S(hip=(0, 0, 0.0), lean=(16, 14, 0), sp=(6, 4, 0), ch=(2, 4, 0), nk=(-10, -6, 0), hd=(2, -8, 2), R=('ward', (0.215, -0.265, 0.640)), L=('fling', (0.320, 0.050, 0.700)),
        la=(0.205, -0.030, 0.190), lf=(30, 24, 0), lw=1, lk=(1, -0.9, 0.2), ra=(0.175, -0.130, 0.225), rf=(14, 16, 0), rw=1, rk=(0.9, -1, 0.3))
FALL = S(hip=(0, 0, 0.01), lean=(8, 12, 0), sp=(2, 2, 0), ch=(2, 4, 0), nk=(-2, -4, 0), hd=(14, -8, 0), L=('fling', (0.350, 0.020, 0.790)), R=('fling', (0.335, -0.120, 0.780)),
         la=(0.215, 0.010, 0.130), lf=(26, 26, 0), lw=1, lk=(1, -0.9, 0), ra=(0.200, -0.090, 0.160), rf=(12, 20, 0), rw=1, rk=(1, -0.9, 0.1))
LEAP = S(hip=(0, 0, 0.045), lean=(6, 8, 0), sp=(-3, 0, 0), ch=(-6, 0, 0), nk=(-6, 0, 0), hd=(-14, -4, 0), R=('up', (0.150, -0.150, 0.930), dict(c=0.05)), L=('back', (0.230, 0.140, 0.440), dict(c=0.1)),
         la=(0.120, 0.075, 0.085), lf=(72, 10, 0), lt=-18, lw=1, lk=(0.4, -1, 0), ra=(0.125, 0.030, 0.085), rf=(72, 10, 0), rt=-18, rw=1, rk=(0.4, -1, 0))      # (both legs straight behind him: a frog's jump)
add('JumpSquat', 20, [(0, S(hip=(0, 0.04, -0.150))), (5, key(K, hip=(0, 0.120, -0.255)), 'out'), (8.4, key(K, hip=(0, 0.095, -0.224), R=('web', (0.170, -0.215, 0.440)), L=('back', (0.240, 0.110, 0.430), dict(c=0.1)))), (10.5, LEAP, 'out'), (14.5, key(LEAP, hip=(0, 0, 0.040), lean=(8, 8, 0))), (20, AIR)], air=True)
add('Air', 48, [(0, AIR)], loop=True, air=True, live=breathe(48, 0.9))
add('Fall', 40, [(0, FALL)], loop=True, air=True, live=lambda f, k: k.update(Lat=k['Lat'] + A(0, 0.006, 0.012) * sin(TAU * f / 20), Rat=k['Rat'] + A(0, 0.006, 0.012) * sin(TAU * f / 20 + 1.4), la=k['la'] + A(0, 0.010 * sin(TAU * f / 40), 0)))
BALL_ = S(hip=(0, 0, 0.0), lean=(24, 0, 0), sp=(34, 0, 0), ch=(24, 0, 0), nk=(20, 0, 0), hd=(18, 0, 0), headw=0, L=('reach', (0.180, -0.225, 0.430), dict(f=(-0.85, -0.35, -0.35), p=(-0.2, 0.9, 0.2), c=0.4)), R=('reach', (0.180, -0.215, 0.400), dict(f=(-0.85, -0.35, -0.35), p=(-0.2, 0.9, 0.2), c=0.4)),
          la=(0.150, -0.165, 0.335), lf=(24, 12, 0), lw=1, lk=(0.75, -1, 0.35), ra=(0.150, -0.150, 0.322), rf=(24, 12, 0), rw=1, rk=(0.75, -1, 0.35))
# the second jump: a tight sideways screw, then the legs snap straight under him again
add('DoubleJump', 26, [(0, key(BALL_, headw=0)), (3, key(BALL_, turn=(0, 40, 0), hip=(0, 0, -0.02)), 'out'), (11, key(BALL_, turn=(0, 300, 0)), 'lin'), (14, key(LEAP, turn=(0, 360, 0), headw=0, hd=(-8, 0, 0)), 'out'), (19, key(LEAP, turn=(0, 360, 0), headw=0, hd=(-6, 0, 0))), (26, key(AIR, turn=(0, 360, 0), headw=0, hd=(8, 0, 0)))], air=True)
# lands on his hands as well as his feet, and is up again
add('Land', 14, [(0, key(FALL, hip=(0, 0, -0.03), **STAND)), (2.5, key(K, hip=(0, 0.115, -0.240)), 'out'), (6, key(K, hip=(0, 0.112, -0.226))), (14, G)])
HARD = key(K, hip=(0, 0.150, -0.272), lean=(68, 0, 0), sp=(10, 0, 0), nk=(-14, 0, 0), hd=(22, 0, 0), L=('floor', (0.240, -0.215, 0.060), W), R=('floor', (0.240, -0.225, 0.060), W), jaw=8)
add('LandHard', 24, [(0, key(HARD, hip=(0, 0.06, -0.17), lean=(28, 0, 0))), (3, HARD, 'out'), (11, key(HARD, hip=(0, 0.146, -0.262))), (24, G)])
HELP = S(hip=(0, 0, 0.02), lean=(-4, 0, 0), sp=(2, 0, 0), ch=(4, 0, 0), nk=(4, 0, 0), hd=(20, 0, 0), L=('fling', (0.330, 0.010, 0.860)), R=('fling', (0.330, 0.000, 0.860)), la=(0.190, -0.02, 0.130), lf=(34, 26, 0), lw=1, lk=(1, -0.8, 0), ra=(0.190, 0.01, 0.120), rf=(36, 26, 0), rw=1, rk=(1, -0.8, 0), jaw=6)
add('FallSpecial', 40, [(0, HELP)], loop=True, air=True, live=lambda f, k: k.update(lean=k['lean'] + A(0, 0, 4 * sin(TAU * f / 40)), la=k['la'] + A(0, 0.022 * sin(TAU * f / 20), 0), ra=k['ra'] - A(0, 0.022 * sin(TAU * f / 20), 0)))
# the air dodge: both hands flick a bomb down across him, and he's gone; out of it with his arms crossed (the game holds the end while he falls)
FLK = S(hip=(0, 0, 0.0), lean=(18, 0, 0), sp=(8, 0, 0), ch=(8, 0, 0), nk=(-4, 0, 0), hd=(12, 0, 0), L=('down', (0.110, -0.230, 0.420), dict(c=0.05, f=(-0.25, -0.45, -0.86))), R=('down', (0.110, -0.245, 0.400), dict(c=0.05, f=(-0.25, -0.45, -0.86))), la=(0.150, -0.080, 0.240), lf=(26, 14, 0), lw=1, ra=(0.150, -0.100, 0.235), rf=(26, 14, 0), rw=1)
OUTX = key(FLK, lean=(6, 0, 0), sp=(4, 0, 0), ch=(4, 0, 0), hd=(10, 0, 0), la=(0.170, -0.050, 0.170), ra=(0.170, -0.080, 0.180), **X())
add('AirDodge', 49, [(0, S(lean=(4, 0, 0), ch=(-6, 0, 0), L=('head', (0.200, -0.120, 0.880), dict(c=0.9)), R=('head', (0.200, -0.120, 0.880), dict(c=0.9)), **{n: FLK[n] for n in ('la', 'lf', 'lw', 'ra', 'rf', 'rw')})), (4, FLK, 'in'), (8, FLK), (14, OUTX), (30, OUTX), (49, FALL)], air=True)

# --- on the ground: gone sideways round his own middle; rolls are backwards over the shoulder, both ways ---
SPD = S(hip=(0, 0.075, -0.150), lean=(4, -58, 0), sp=(4, -8, 0), ch=(4, -14, 0), nk=(0, 20, 0), hd=(4, 0, 0), L=('ward', (0.150, -0.265, 0.640)), R=('back', (0.235, 0.120, 0.560), dict(c=0.1)), la=(0.200, 0.070, 0.072), ra=(0.200, -0.020, 0.072))
add('SpotDodge', 26, [(0, S(hip=(0, 0.05, -0.120), lean=(8, -14, 0))), (3, SPD, 'out3'), (16, key(SPD, lean=(4, -64, 0), hip=(0, 0.078, -0.156))), (26, G)])


def roll(n, end=G):
    """Sits back, rolls over his shoulder and springs up off his hands."""
    sit = key(K, headw=0, hd=(10, 0, 0), hip=(0, 0.13, -0.262), lean=(6, 0, 0), sp=(16, 0, 0), ch=(12, 0, 0), sit=1, L=('ward', (0.200, -0.230, 0.560)), R=('ward', (0.200, -0.230, 0.560)), la=(0.200, -0.05, 0.072), ra=(0.200, -0.05, 0.072))
    ball = key(BALL_, sit=1)
    prop = key(BALL_, sit=1, L=('up', (0.190, 0.020, 0.900), dict(f=(0, 0.75, 0.65), p=(0, -0.65, 0.75), c=0.05)), R=('up', (0.190, 0.020, 0.900), dict(f=(0, 0.75, 0.65), p=(0, -0.65, 0.75), c=0.05)))
    return [(0, S(headw=0, hip=(0, 0.06, -0.150))), (n * 0.13, sit, 'out'), (n * 0.30, key(ball, turn=(-95, 0, 0)), 'lin'), (n * 0.50, key(prop, turn=(-200, 0, 0)), 'lin'), (n * 0.64, key(prop, turn=(-275, 0, 0)), 'lin'),
            (n * 0.80, key(K, turn=(-360, 0, 0), headw=0, hd=(-20, 0, 0)), 'out'), (n, key(end, turn=(-360, 0, 0), headw=0, hd=(-1, 0, 0)))]


add('Roll', 30, roll(30))
add('RollBack', 35, roll(35))

# =====================================================================================================================
# Being hit, thrown, floored: long limbs flung out, big mouth open
# =====================================================================================================================
OW = lambda l, r: dict(L=('fling', l, dict(c=0.1)), R=('fling', r, dict(c=0.1)))
H1 = S(hip=(0, 0.070, -0.085), lean=(-14, -10, 0), sp=(-8, -4, 0), ch=(-10, -12, 0), nk=(-8, 0, 0), hd=(-18, -14, -8), jaw=14, **OW((0.340, -0.130, 0.620), (0.330, 0.030, 0.560)))
add('Hit', 22, [(0, H1), (4, key(H1, hip=(0, 0.086, -0.100), lean=(-18, -12, 0)), 'out'), (13, S(hip=(0, 0.05, -0.120), hd=(10, -4, 0))), (22, G)])
HA = S(hip=(0, 0.050, -0.185), lean=(26, 8, 0), sp=(14, 0, 0), ch=(12, 0, 0), nk=(12, 0, 0), hd=(34, 0, 0), jaw=8, **OW((0.330, -0.02, 0.480), (0.330, -0.02, 0.460)))
add('HitAbove', 22, [(0, HA), (4, key(HA, hip=(0, 0.055, -0.205)), 'out'), (22, G)])
HU = S(hip=(0, 0.045, -0.030), lean=(-10, 0, 0), sp=(-12, 0, 0), ch=(-14, 0, 0), nk=(-16, 0, 0), hd=(-44, 6, 0), jaw=16, la=(0.200, 0.06, 0.100), lf=(40, 26, 0), lt=-30, ra=(0.200, -0.05, 0.100), rf=(40, 14, 0), rt=-30, **OW((0.350, 0.01, 0.560), (0.340, -0.02, 0.580)))
add('HitBelow', 22, [(0, HU), (4, key(HU, hip=(0, 0.055, -0.024)), 'out'), (13, S(hip=(0, 0.04, -0.120))), (22, G)])
HB = S(hip=(0, -0.055, -0.080), lean=(26, 20, 0), sp=(-8, 4, 0), ch=(-18, 10, 0), nk=(-14, 0, 0), hd=(-24, 10, 0), jaw=12, **OW((0.330, 0.130, 0.720), (0.330, 0.100, 0.700)))
add('HitBack', 22, [(0, HB), (4, key(HB, hip=(0, -0.070, -0.095), lean=(30, 20, 0)), 'out'), (13, S(hip=(0, 0, -0.120))), (22, G)])
HS = key(H1, hip=(0, 0.100, -0.110), lean=(-26, -18, -6), hd=(-30, -20, -12), ra=(0.200, -0.170, 0.150), rf=(-20, 10, 0), jaw=20, **OW((0.350, -0.170, 0.780), (0.330, -0.060, 0.740)))
add('HitStagger', 32, [(0, HS), (5, key(HS, hip=(0, 0.120, -0.120), lean=(-30, -20, -6)), 'out'), (13, S(hip=(0.02, 0.09, -0.150), lean=(10, -20, 6), hd=(20, -10, 6), ra=(0.200, -0.02, 0.072), L=('fling', (0.330, -0.02, 0.56)), R=('fling', (0.330, 0.05, 0.50)))), (22, S(hip=(-0.01, 0.05, -0.130), lean=(16, 0, 0), hd=(10, 0, 0))), (32, G)])
FLOAT = dict(la=(0.210, -0.140, 0.260), lf=(10, 24, 0), lw=1, lk=(1, -0.9, 0.2), ra=(0.180, -0.05, 0.140), rf=(40, 16, 0), rw=1, rk=(0.9, -1, 0))
HF = key(H1, hip=(0, 0.02, 0.0), lean=(-24, -10, 0), hd=(-22, -14, -8), **FLOAT)
add('HitAir', 24, [(0, HF), (5, key(HF, lean=(-32, -12, 0)), 'out'), (24, key(HF, lean=(-16, -8, 0), jaw=6, hd=(-6, -8, 0)))], air=True)
H2 = key(H1, hip=(0, 0.080, 0.0), lean=(-38, -14, 0), sp=(-14, -4, 0), ch=(-14, -14, 0), hd=(-46, -14, -10), jaw=22, **FLOAT, **OW((0.330, -0.250, 0.780), (0.350, -0.120, 0.840)))
add('HitHeavy', 30, [(0, H2), (4.5, key(H2, lean=(-46, -16, 0)), 'out'), (30, key(H2, lean=(-40, -14, 0), jaw=14))], air=True)
LIMP = S(hip=(0, 0, 0.01), lean=(-10, 0, 0), sp=(-12, 4, 0), ch=(-10, 8, 0), nk=(-10, 0, 0), hd=(-14, 10, 0), headw=0, L=('fling', (0.360, -0.150, 0.740)), R=('fling', (0.350, 0.080, 0.700)),
         la=(0.200, 0.100, 0.130), lf=(48, 20, 0), lw=1, lk=(0.8, -1, 0), ra=(0.210, -0.110, 0.220), rf=(20, 24, 0), rw=1, rk=(1, -0.9, 0.2), jaw=14)
add('Launch', 40, [(0, key(LIMP, turn=(-58, 0, 0)))], loop=True, air=True, live=lambda f, k: k.update(Lat=k['Lat'] + A(0, 0.03 * sin(TAU * f / 20), 0.03 * sin(TAU * f / 20 + 1)), Rat=k['Rat'] + A(0, 0.03 * sin(TAU * f / 20 + 2), 0), la=k['la'] + A(0, 0.035 * sin(TAU * f / 20), 0), ra=k['ra'] + A(0, 0.035 * sin(TAU * f / 20 + 2.4), 0)))
add('Tumble', 44, [(0, LIMP), (10, key(LIMP, turn=(-90, 0, 0), sp=(-2, 4, 0)), 'lin'), (20.5, key(LIMP, turn=(-180, 0, 0)), 'lin'), (32, key(LIMP, turn=(-270, 0, 0), sp=(-2, 4, 0)), 'lin'), (43, key(LIMP, turn=(-352, 0, 0)), 'lin'), (43.99, key(LIMP, turn=(-360, 0, 0)), 'lin')], air=True)
add('Thrown', 30, [(0, key(LIMP, turn=(-40, 0, 0))), (30, key(LIMP, turn=(-80, 0, 0), la=(0.19, 0.0, 0.16)), 'out')], air=True)
CAP = S(hip=(0, 0.020, 0.0), lean=(-6, 0, 0), sp=(-4, 0, 0), ch=(-6, 0, 0), nk=(-8, 0, 0), hd=(-14, 6, 0), L=('head', (0.095, -0.190, 0.730), dict(c=0.4)), R=('head', (0.095, -0.200, 0.700), dict(c=0.4)), la=(0.170, -0.02, 0.120), lf=(44, 20, 0), lk=(1, -0.9, 0), ra=(0.170, 0.05, 0.110), rf=(46, 20, 0), rk=(1, -0.9, 0), jaw=10)
add('Captured', 48, [(0, CAP), (10, key(CAP, lean=(-4, 7, 3), hd=(-10, -8, 6), la=(0.17, -0.09, 0.16))), (24, key(CAP, hd=(-12, 0, 0))), (35, key(CAP, lean=(-6, -7, -3), hd=(-14, 14, -5), ra=(0.17, -0.03, 0.16)))], loop=True, air=True)
add('CapturedHit', 10, [(0, key(CAP, sp=(26, 0, 0), ch=(16, 0, 0), hd=(20, 0, 0), jaw=22, hip=(0, 0.07, 0.01))), (10, CAP)], air=True)
UPB = key(B, hip=(0, 0, 0), turn=(-90, 0, 0), sit=1, headw=0, sp=(4, 0, 0), ch=(4, 0, 0), nk=(8, 0, 0), hd=(14, 14, 0), L=('wide', (0.37, 0.04, 0.60), dict(f=(0.9, 0.1, -0.3), p=(0.2, -0.95, 0), c=0.12)), R=('wide', (0.35, 0.04, 0.52), dict(f=(0.6, 0.1, -0.75), p=(0.2, -0.95, 0), c=0.12)),
          la=(0.24, 0.02, 0.085), lf=(34, 34, 0), lk=(1, -0.8, 0), ra=(0.23, -0.10, 0.17), rf=(10, 26, 0), rk=(1, -0.9, 0), jaw=6)
add('Lie', 110, [(0, UPB)], loop=True, live=breathe(110, 0.5))
DNB = key(B, turn=(90, 0, 0), sit=1, headw=0, sp=(-4, 0, 0), ch=(-4, 0, 0), nk=(-20, 0, 0), hd=(-10, 26, 0), L=('up', (0.27, -0.07, 0.86), dict(p=(0, -1, 0), c=0.05)), R=('up', (0.31, -0.07, 0.74), dict(p=(0, -1, 0), c=0.05)),
          la=(0.24, 0.05, 0.10), lf=(70, 26, 0), lk=(1, -0.5, 0), ra=(0.25, -0.03, 0.17), rf=(66, 34, 0), rk=(1, -0.4, 0), jaw=5)
add('LieFaceDown', 110, [(0, DNB)], loop=True, live=breathe(110, 0.4))
add('LieDown', 26, [(0, key(LIMP, turn=(-60, 0, 0), hip=(0, 0, -0.10), lw=0, rw=0)), (5, key(UPB, turn=(-92, 0, 0)), 'in'), (13, key(UPB, sp=(10, 0, 0), la=(0.24, -0.07, 0.14), hd=(24, 14, 0))), (26, UPB)])
SITUP = S(hip=(0, 0.10, -0.292), lean=(-18, 0, 0), sit=1, sp=(18, 0, 0), ch=(14, 0, 0), nk=(2, 0, 0), hd=(6, 0, 0), L=('floor', (0.26, 0.16, 0.07), W), R=('ward', (0.210, -0.250, 0.600)), la=(0.24, -0.09, 0.072), lk=(1, -0.8, 0.6), ra=(0.23, -0.15, 0.072), rk=(1, -0.8, 0.6))
add('GetUp', 30, [(0, UPB), (9, key(SITUP, headw=0), 'io'), (18, key(K, headw=0.5)), (30, G)])
PUSH = key(B, hip=(0, 0.15, -0.210), lean=(74, 0, 0), sit=1, sp=(-6, 0, 0), ch=(-6, 0, 0), nk=(-22, 0, 0), hd=(16, 0, 0), L=('floor', (0.21, -0.180, 0.07), W), R=('floor', (0.21, -0.180, 0.07), W), la=(0.19, 0.33, 0.11), lf=(66, 16, 0), lt=-50, ra=(0.19, 0.31, 0.11), rf=(66, 16, 0), rt=-50)
add('GetUpDown', 30, [(0, DNB), (9, key(PUSH, headw=0)), (17, key(K, headw=0.5, hip=(0, 0.07, -0.22)), 'in'), (30, G)])
TRIP = key(SITUP, L=('floor', (0.23, 0.13, 0.12), W), R=('floor', (0.23, 0.12, 0.12), W))
add('GetUpTrip', 30, [(0, UPB), (7, key(TRIP, headw=0)), (14, key(TRIP, hip=(0, 0.06, -0.20), lean=(10, 0, 0), sit=0)), (22, K), (30, G)])
add('Tech', 26, [(0, key(BALL_, sit=1, turn=(-60, 0, 0))), (6, key(BALL_, sit=1, turn=(-180, 0, 0)), 'lin'), (12, key(BALL_, sit=1, turn=(-310, 0, 0)), 'lin'), (17, key(K, turn=(-360, 0, 0), headw=0, hd=(-20, 0, 0)), 'out'), (26, key(G, turn=(-360, 0, 0), headw=0, hd=(-1, 0, 0)))])
add('TechRoll', 40, roll(40))
add('TechRollBack', 40, roll(40))
STK = S(hip=(0, 0, -0.01), lean=(4, 0, 0), jaw=8, la=(0.17, 0, 0.08), lf=(0, 16, 0), ra=(0.17, 0.02, 0.08), rf=(0, 16, 0), **OW((0.36, -0.04, 0.64), (0.36, -0.04, 0.64)))
add('Stuck', 50, [(0, STK), (25, key(STK, lean=(4, 14, 5), jaw=12, **OW((0.36, -0.08, 0.72), (0.36, 0.02, 0.56))))], loop=True)

# =====================================================================================================================
# The ledge, coming back, holding on
# =====================================================================================================================
# (the edge is 0.23 m ahead of him and 0.92 m up: CharacterDef.ledgeHang)
HK = lambda c=0.22: w(f=(0, -0.80, 0.55), p=(0, -0.55, -0.80), c=c, e=(0.9, 0.3, -0.5))
HG = key(B, hip=(0, 0.03, 0.065), lean=(-2, 0, 0), sp=(-3, 0, 0), ch=(-6, 0, 0), nk=(-8, 0, 0), hd=(-20, 0, 0), L=('up', (0.120, -0.150, 0.905), HK()), R=('up', (0.120, -0.150, 0.905), HK()), la=(0.205, -0.050, 0.250), lf=(20, 26, 0), lk=(1, -0.8, 0), ra=(0.195, 0.000, 0.200), rf=(30, 22, 0), rk=(1, -0.8, 0))
add('LedgeHang', 96, [(0, HG)], loop=True, air=True, live=lambda f, k: k.update(lean=k['lean'] + A(2.5 * sin(TAU * f / 96), 0, 1.5 * sin(TAU * f / 96 + 1)), la=k['la'] + A(0, 0.015 * sin(TAU * f / 96 - 0.6), 0), ra=k['ra'] + A(0, 0.02 * sin(TAU * f / 96 - 1), 0)))
add('LedgeCatch', 12, [(0, key(HG, hip=(0, 0.05, 0.03), lean=(-24, 0, 0), la=(0.14, -0.10, 0.16), ra=(0.14, -0.08, 0.15))), (4, key(HG, lean=(12, 0, 0), hip=(0, 0.05, 0.05), la=(0.15, 0.13, 0.14), ra=(0.15, 0.16, 0.17)), 'out'), (12, HG)], air=True)
PULL = key(HG, hip=(0, 0.02, 0.03), lean=(18, 0, 0), sp=(8, 0, 0), L=('floor', (0.150, -0.190, 0.540), w(e=(0.9, 0.7, 0.5))), R=('floor', (0.150, -0.190, 0.540), w(e=(0.9, 0.7, 0.5))), la=(0.200, -0.03, 0.250), ra=(0.200, -0.06, 0.260), nk=(-14, 0, 0), hd=(-4, 0, 0))
PERCH = key(K, L=('floor', (0.110, -0.190, 0.060), W), R=('floor', (0.110, -0.215, 0.060), W), lean=(60, 0, 0))
add('LedgeGetup', 33, [(0, HG), (4, key(HG, hip=(0, 0.04, 0.045), la=(0.20, -0.06, 0.30), ra=(0.20, -0.05, 0.29))), (11, PULL, 'out'), (18, PERCH, 'in'), (24, key(PERCH, hip=(0, 0.120, -0.236))), (33, G)], air=True)
add('LedgeRoll', 49, [(0, HG), (8, PULL, 'out')] + [(14 + f * 35 / 40, key(k, turn=tuple(-k['turn'])), e) for f, k, e in ((0, key(PERCH, sit=1, headw=0, hd=(0, 0, 0)), 'in'), (10, key(BALL_, sit=1, turn=(-120, 0, 0)), 'lin'), (22, key(BALL_, sit=1, turn=(-290, 0, 0)), 'lin'), (30, key(K, turn=(-360, 0, 0), headw=0, hd=(-16, 0, 0)), 'out'), (40, key(G, turn=(-360, 0, 0), headw=0), 'io'))])
add('LedgeJump', 10, [(0, HG), (4.5, key(PULL, hip=(0, 0, 0.02), la=(0.20, -0.05, 0.28), ra=(0.20, -0.05, 0.28)), 'out'), (10, LEAP, 'out')], air=True)
add('LedgeTrumped', 30, [(0, HG), (8, key(FALL, lean=(-30, 0, 0), hd=(-20, 0, 0), jaw=12), 'out'), (30, FALL)], air=True)
# one long arm straight out, a fistful of collar; the other hand free and up behind him
GH = S(hip=(0, 0.004, -0.105), lean=(10, 26, 0), sp=(3, 6, 0), ch=(0, 10, 0), nk=(-4, -10, 0), hd=(3, -5, 2), R=('reach', (0.075, -0.300, 0.690), dict(c=0.75, f=(-0.15, -0.98, 0.08), p=(-0.95, 0.15, 0.10))), L=('fling', (0.300, 0.060, 0.640), dict(c=0.12)))
add('GrabHold', 44, [(0, GH), (22, key(GH, hip=(0, 0.006, -0.112), hd=(5, -18, 3), L=('fling', (0.300, 0.060, 0.652), dict(c=0.12)))), (44, GH)])
# back on his platform: sitting cross-legged in the air of it, hands folded, eyes down; he opens them when it's time
LOTUS = key(B, hip=(0, 0.06, -0.330), lean=(0, 0, 0), sp=(2, 0, 0), ch=(-3, 0, 0), nk=(2, 0, 0), hd=(12, 0, 0), L=('bow', (0.060, -0.190, 0.500), dict(f=(-0.80, -0.35, 0.45), p=(-0.2, 0.2, 0.95), c=0.10)), R=('bow', (0.060, -0.190, 0.485), dict(f=(-0.80, -0.35, 0.45), p=(-0.2, 0.2, 0.95), c=0.10)),
            la=(0.060, -0.165, 0.080), lf=(24, -60, 0), lk=(1, -0.35, 0.1), ra=(0.060, -0.190, 0.085), rf=(24, -60, 0), rk=(1, -0.35, 0.1))
add('Respawn', 100, [(0, LOTUS)], loop=True, live=breathe(100, 0.7))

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
