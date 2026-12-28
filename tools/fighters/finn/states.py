"""Finn's states: his stance, how he gets about, and everything that isn't a move (his moves are in acts.py). What each is meant to say:
docs/finn-motion.md. How a key pose reads: motion.py."""
import numpy as np

from anatomy import *
from motion import base, clip, key, lowest

TAU = 2 * np.pi
sin, cos = np.sin, np.cos
C = {}
B = base()
SMILE = 26


def legs(F=None, H=None, ff=(0, 0, 0), hf=(0, 0, 0), w=1, ft=0, ht=0, R=None, r=None):
    """Both front paws at F and both hind ones at H (left-hand numbers), or R / r for the right ones; w: 1 carried by the body, 0 on the floor."""
    o = {}
    if F is not None:
        o['L'], o['R'] = (F, dict(w=w, f=ff, t=ft)), (R or F, dict(w=w, f=ff, t=ft))
    if H is not None:
        o['la'], o['ra'] = (H, dict(w=w, f=hf, t=ht)), (r or H, dict(w=w, f=hf, t=ht))
    return o


STAND = legs(tuple(WRIST), tuple(ANKLE), w=0)
TUCK = legs((0.240, -0.250, 0.150), (0.245, 0.200, 0.150), (40, 0, 0), (45, 0, 0), ft=20, ht=25)
SPREAD = legs((0.455, -0.370, 0.275), (0.450, 0.340, 0.260), (-8, 18, -30), (18, 18, -30), ft=-10)
SWIM = legs((0.310, -0.080, 0.190), (0.220, 0.440, 0.270), (75, 0, -10), (85, 0, 0), ft=25, ht=30)
REACH = legs((0.250, -0.480, 0.250), (0.235, 0.450, 0.235), (-22, 0, 0), (80, 0, 0), ft=-15, ht=30)
FLAT = legs((0.460, -0.330, 0.082), (0.440, 0.300, 0.082), (0, 26, 0), (0, 22, 0), w=0)
# --- the stance: on four wide feet, chest up, mouth open in a grin, tail over his back ---------------------------------------------------
G = key(B, hip=(0, 0.004, -0.010), lean=(-3, 5, 0), sp=(0, 4, 0), hd=(-3, 2, 0), jaw=SMILE, tg=0.12, tl=(4, 6, 40),
        L=(tuple(WRIST + A(0.006, -0.018, 0)), {}), R=(tuple(WRIST + A(0.006, 0.016, 0)), {}))
S = lambda **k: key(G, **k)


def add(name, total, keys, **kw):
    C['Finn_' + name] = clip(total, keys, **kw)


def wag(n, times, amp=1.0, breath=1):
    """The tail wags the rump: the hips go one way, the tail the other, the head answers; the belly breathes."""
    def live(f, k):
        u = TAU * times * f / n
        b = sin(TAU * breath * f / n)
        k['sp'] = k['sp'] + A(0, 5.0 * amp * sin(u), 3.0 * amp * sin(u - 0.4))
        k['tl'] = k['tl'] + A(3 * cos(2 * u), 15 * amp * sin(u + 0.5), 0)
        k['hip'] = k['hip'] + A(0.010 * amp * sin(u), 0, 0.006 * b - 0.004 * amp * cos(2 * u))
        k['hd'] = k['hd'] + A(1.6 * sin(TAU * breath * f / n - 0.7), -3.0 * amp * sin(u - 0.7), 2.0 * amp * sin(u - 1.0))
        k['bl'] = k['bl'] * A(1 + 0.030 * b, 1, 1 + 0.045 * b)
        k['jaw'] = max(0.0, k['jaw'] + 2.4 * b * min(1, k['jaw'] / 10))
    return live


def breathe(n, amp=1.0, times=1):
    def live(f, k):
        s = sin(TAU * times * f / n)
        k['bl'] = k['bl'] * A(1 + 0.035 * amp * s, 1, 1 + 0.05 * amp * s)
        k['hd'] = k['hd'] + A(1.6 * amp * sin(TAU * times * f / n - 0.7), 0, 0)
        k['tl'] = k['tl'] + A(0, 6 * amp * sin(TAU * times * f / n + 0.4), 0)
    return live


def shake(a, b, deg, hz=11):
    def live(f, k):
        if a <= f <= b:
            q = sin(TAU * hz * f / 60)
            k['lean'] = k['lean'] + A(0, 0, deg * q)
            k['hd'] = k['hd'] + A(0, deg * 0.5 * sin(TAU * hz * f / 60 + 1), deg * 0.8 * sin(TAU * hz * f / 60 + 0.8))
    return live


def both(*fs):
    def live(f, k):
        for q in fs:
            q(f, k)
    return live


# =====================================================================================================================
# Getting about
# =====================================================================================================================
def step(t, duty, st, kick=0.0):
    """One paw's cycle: (how far back, lift 0..1, toes down)."""
    t %= 1.0
    if t < duty:
        u = t / duty
        return -st / 2 + st * u, 0.0, 26 * max(0.0, (u - 0.72) / 0.28) ** 1.5
    u = (t - duty) / (1 - duty)
    e = u * u * (3 - 2 * u)
    return st / 2 - st * e + kick * sin(np.pi * u) * (1 - u), sin(np.pi * u) ** 0.85, 26 * (1 - u) ** 2 + 34 * sin(np.pi * min(1, u * 1.35)) * (1 - u) - 16 * sin(np.pi * u) * u


def paws(k, ph, duty, st, lift, kick=0.0, wide=0.0, mid=(0.0, 0.0)):
    """The four paws at phases ph (L, R, l, r)."""
    for n, o, q, j in zip('LRlr', ph, (WRIST, WRIST, ANKLE, ANKLE), (0, 0, 1, 1)):
        y, z, pt = step(o, duty, st, kick if j == 0 else -kick * 0.6)
        k[n + ('at' if j == 0 else 'a')] = q + A(wide, y + mid[j], lift * z)
        k[n + 'f'] = A(pt, 0, 0)
        k[n + 't'] = -0.7 * max(0, pt) if z == 0 else 0.25 * max(0, pt)
    return k


def waddle(t, duty, st, lift, roll, hop, jaw):
    """Both feet of one side at a time, rolling over onto the other: each step is a little hop."""
    a = TAU * (t - duty / 2)
    s = cos(a)
    k = key(B, hip=(0.026 * s, 0, hop * (abs(s) ** 1.3 - 0.42)), lean=(-2 + 2.5 * cos(2 * a + 0.6), -4.5 * sin(a), roll * s), sp=(2.5 * cos(2 * a), 9 * sin(a + 0.3), -4 * s),
            hd=(-2 - 4 * cos(2 * a + 1.0), -7 * sin(a), -0.65 * roll * cos(a - 0.5)), jaw=jaw + 4 * cos(2 * a + 0.8), tg=0.25, tl=(5 + 5 * cos(2 * a + 1), -20 * sin(a + 0.2), TWIST_))
    return paws(k, (t, t + 0.5, t + 0.10, t + 0.60), duty, st, lift)


TWIST_ = 40
C['Finn_Walk'] = clip(38, lambda t: waddle(t, 0.54, 0.235, 0.050, 8.0, 0.026, 22), loop=True, travel=0.235 / 0.54)
C['Finn_Jog'] = clip(26, lambda t: waddle(t, 0.40, 0.280, 0.070, 10.0, 0.050, 27), loop=True, travel=0.280 / 0.40)


def back(t):
    k = waddle(-t % 1.0, 0.56, 0.190, 0.045, 7.0, 0.022, 14)
    k['hd'] = k['hd'] + A(4, 0, 0)
    return k


C['Finn_WalkBack'] = clip(36, back, loop=True, travel=0.190 / 0.56)


def gallop(t, st=0.36, duty=0.24, big=1.0):
    """Front feet reach, the back bends, both pairs meet under him, the hind ones throw him forward; twice a stride nothing touches the floor."""
    dn = cos(TAU * (t - 0.165))                                       # on the front feet
    ga = cos(TAU * (t - 0.42))                                        # gathered
    k = key(B, hip=(0, 0.012 * sin(TAU * t), big * 0.034 * cos(2 * TAU * (t - 0.415)) + 0.006), lean=(big * 11 * dn - 2, 0, 1.5 * sin(TAU * t)), sp=(big * 15 * ga, 2 * sin(TAU * t), 0),
            hd=(-big * (9 * dn + 7 * cos(TAU * (t - 0.30))) - 2, 0, 0), jaw=28 + 7 * cos(TAU * (t - 0.60)), tg=0.75 + 0.25 * sin(TAU * t), tgy=9 * sin(TAU * t + 1),
            tl=(-6 + 20 * cos(TAU * (t - 0.02)), 5 * sin(TAU * t), TWIST_), ts=0.50, bl=(1 + 0.03 * ga, 1 - 0.05 * ga, 1 + 0.06 * ga))
    return paws(k, (t, t - 0.09, t - 0.50, t - 0.59), duty, st, 0.085, kick=0.20, mid=(-0.035 - 0.02 * big, 0.0))


C['Finn_Run'] = clip(27, gallop, loop=True, travel=0.36 / 0.24)


def scoot(t):
    """Flat on his belly: the front paws reach and pull, the rump wriggles after, the bent legs push."""
    c = TAU * t
    k = key(B, sit=1, hip=(0.018 * sin(c), 0.012 * cos(2 * c), 0), lean=(0, -4 * sin(c), 3 * sin(c)), sp=(-3, 14 * sin(c + 0.4), 0), hd=(5, -9 * sin(c), 3 * sin(c)), jaw=6, tl=(-22, -20 * sin(c + 0.3), TWIST_), ts=0.55,
            bl=(1.10, 1.02, 0.86), ck=1.05)
    for n, o, q, sx in (('L', 0.0, (0.400, -0.350, 0.082), 1), ('R', 0.5, (0.400, -0.350, 0.082), 1), ('l', 0.55, (0.400, 0.255, 0.082), 1), ('r', 0.05, (0.400, 0.255, 0.082), 1)):
        y, z, pt = step(t + o, 0.60, 0.20)
        k[n + ('at' if n in 'LR' else 'a')] = A(*q) + A(0, y, 0.030 * z)
        k[n + 'f'] = A(0.4 * pt, 22, 0)
    return k


C['Finn_Crawl'] = clip(46, scoot, loop=True, travel=0.20 / 0.60)

RUN0 = gallop(0.92)
COIL = S(hip=(0, 0.085, -0.060), lean=(-7, 0, 0), sp=(12, 0, 0), hd=(8, 0, 0), jaw=8, tl=(16, 0, 40), L=(0.300, -0.200, 0.082), R=(0.300, -0.200, 0.082), la=(0.300, 0.190, 0.082), ra=(0.300, 0.190, 0.082))
SPRING = S(hip=(0, -0.080, 0.030), lean=(-9, 0, 0), sp=(-12, 0, 0), hd=(-4, 0, 0), jaw=32, tg=0.4, tl=(-16, 0, 40), ts=0.7, **legs((0.255, -0.450, 0.240), None, (-20, 0, 0)), la=((0.300, 0.330, 0.100), dict(f=(40, 0, 0), t=-25)),
           ra=((0.300, 0.330, 0.100), dict(f=(40, 0, 0), t=-25)))
add('InitialDash', 11, [(0, key(COIL, hip=(0, 0.05, -0.045))), (2.6, COIL, 'out'), (6.6, SPRING, 'in'), (11, RUN0)])
SIDEW = S(hip=(0.03, 0.03, -0.045), lean=(-6, 44, 9), sp=(6, 34, 0), hd=(2, 24, 6), jaw=30, tl=(6, 34, 40), L=((0.36, -0.29, 0.16), dict(f=(20, 40, 0))), R=((0.24, -0.29, 0.16), dict(f=(20, 40, 0))))
add('DashTurn', 11, [(0, key(COIL, lean=(-6, 12, 3))), (4, SIDEW, 'out'), (7, key(SPRING, lean=(-9, 10, 3), tl=(-6, -28, 40))), (11, RUN0)])
# dash stop: down on his belly, then the front feet dig in
SLIDE = S(sit=1, hip=(0, 0.02, 0), lean=(3, 0, 0), hd=(-12, 0, 0), jaw=34, tg=0.5, tl=(4, 0, 40), ts=0.45, bl=(1.12, 1.05, 0.82), **legs((0.420, -0.400, 0.110), (0.420, 0.360, 0.110), (-26, 20, 0), (40, 20, 0), w=0))
DIGIN = S(hip=(0, 0.070, -0.090), lean=(11, 0, 0), sp=(8, 0, 0), hd=(-15, 0, 0), jaw=12, tl=(26, 0, 40), bl=(1.06, 0.96, 1.0), L=((0.330, -0.400, 0.098), dict(f=(-26, 0, 0), t=18)), R=((0.330, -0.400, 0.098), dict(f=(-26, 0, 0), t=18)),
          la=(0.340, 0.230, 0.082), ra=(0.340, 0.230, 0.082))
add('Skid', 15, [(0, key(SLIDE, sit=0.5)), (3, SLIDE, 'out'), (8.5, key(DIGIN, hip=(0, 0.045, -0.100)), 'io'), (11.5, DIGIN, 'out'), (15, key(DIGIN, hip=(0, 0.04, -0.050), lean=(5, 0, 0)))])
# turning round: a hop, with the tail swung round behind
HOPT = S(hip=(0.01, 0, 0.055), lean=(-4, 48, 7), sp=(4, 26, 0), hd=(0, 26, 6), jaw=32, tl=(2, 38, 40), **legs((0.330, -0.255, 0.170), (0.320, 0.235, 0.160), (30, 0, 0), (35, 0, 0)))
add('RunTurn', 12, [(0, key(DIGIN, lean=(6, 12, 4))), (4.5, HOPT, 'out'), (8, S(hip=(0, 0.02, -0.050), lean=(0, 10, 0), tl=(6, -30, 40), sp=(0, -10, 0)), 'in'), (12, RUN0)])
add('Turn', 11, [(0, S(hip=(0, 0.01, -0.035), lean=(-2, 22, 3))), (3.5, key(HOPT, lean=(-3, 38, 6)), 'out'), (6.6, S(hip=(0, 0.004, -0.045), lean=(-1, 8, -2), sp=(0, -8, 0), tl=(6, -34, 40), bl=(1.05, 1, .93)), 'in'), (11, G)])

# =====================================================================================================================
# Standing and crouching
# =====================================================================================================================
C['Finn_Idle'] = clip(144, [(0, G)], loop=True, live=wag(144, 5, 0.85, 2))
TILT = S(hip=(0.008, 0.01, -0.012), lean=(-5, 6, 2), hd=(-4, 16, 24), tg=0.95, jaw=22)
SITS = S(hip=(0, 0.045, -0.055), lean=(-17, 6, 0), sp=(-4, 0, 0), hd=(6, 4, 0), jaw=14, tl=(-4, 0, 40))
add('IdleFidget', 190, [(0, G), (18, key(TILT, tg=0.3), 'io'), (26, TILT), (66, key(TILT, hd=(-3, 20, 26), tgy=8)), (78, S(hd=(-6, -14, -20), tg=1, jaw=26)), (112, S(hd=(-5, -18, -22), tg=1, tgy=-8, jaw=26)), (124, SITS, 'io'),
                        (138, key(SITS, jaw=44, hd=(-10, 0, 0), bl=(1.05, 1, 1.05)), 'io'), (152, key(SITS, jaw=2, ck=1.1), 'in'), (170, S(jaw=20)), (190, G)], live=both(wag(190, 9, 1.0, 3), shake(154, 166, 7, 9)))
LOW = S(sit=1, hip=(0, 0.02, 0), lean=(0, 4, 0), hd=(6, 3, 0), jaw=8, tg=0, ck=1.05, bl=(1.12, 1.03, 0.84), tl=(10, 0, 40), **legs((0.420, -0.335, 0.082), (0.410, 0.290, 0.082), (0, 20, 0), (0, 20, 0), w=0))
add('CrouchDown', 8, [(0, S(hip=(0, 0.01, -0.06))), (4, key(LOW, bl=(1.18, 1.05, 0.74)), 'in'), (8, LOW, 'out')])
add('Crouch', 120, [(0, LOW)], loop=True, live=wag(120, 4, 0.45, 2))
add('CrouchUp', 9, [(0, key(LOW, sit=0.5, hip=(0, 0.02, -0.05))), (5, S(hip=(0, -0.01, 0.022), lean=(-7, 5, 0), bl=(0.95, 1, 1.08)), 'out'), (9, G)])

# =====================================================================================================================
# In the air
# =====================================================================================================================
SQUAT = S(hip=(0, 0.02, -0.120), lean=(-2, 0, 0), sp=(5, 0, 0), hd=(4, 0, 0), jaw=4, tg=0, ck=1.08, bl=(1.12, 1.0, 0.86), tl=(20, 0, 40), L=(0.345, -0.262, 0.082), R=(0.345, -0.262, 0.082), la=(0.340, 0.246, 0.082), ra=(0.340, 0.246, 0.082))
LEAP = S(hip=(0, -0.01, 0.050), lean=(-24, 0, 0), sp=(-9, 0, 0), hd=(-8, 0, 0), jaw=34, tg=0.3, tl=(-16, 0, 40), ts=0.55, bl=(0.94, 1.02, 1.05), **legs((0.310, -0.300, 0.085), (0.290, 0.285, 0.040), (45, 0, 0), (60, 0, 0), ft=25, ht=25))
AIR = S(hip=(0, 0, 0.030), lean=(-13, 0, 0), sp=(2, 0, 0), hd=(2, 0, 0), jaw=24, tg=0.1, tl=(0, 0, 40), ts=0.2, **TUCK)
FALL = S(hip=(0, 0, 0.020), lean=(5, 0, 0), sp=(-7, 0, 0), hd=(-6, 0, 0), jaw=30, tg=0.5, tl=(12, 0, 40), bl=(1.03, 1, 0.97), **SPREAD)
add('JumpSquat', 20, [(0, key(SQUAT, hip=(0, 0.01, -0.070))), (4.5, SQUAT, 'out'), (8.4, key(SQUAT, hip=(0, 0, -0.100))), (13, LEAP, 'out'), (20, AIR)], air=False)


def drift(f, k):
    u = TAU * f / 54
    k['sp'] = k['sp'] + A(0, 6 * sin(u), 0)
    k['tl'] = k['tl'] + A(5 * cos(u), 20 * sin(u + 0.8), 0)
    k['lean'] = k['lean'] + A(1.5 * cos(u), 0, 2.5 * sin(u - 0.5))


def wiggle(f, k):
    u = TAU * f / 22
    k['sp'] = k['sp'] + A(0, 8 * sin(u), 0)
    k['tl'] = k['tl'] + A(0, 30 * sin(u + 0.7), 0)
    k['hd'] = k['hd'] + A(0, -6 * sin(u), 0)
    for n, ph in (('Lat', 0), ('Rat', 2.6), ('la', 1.4), ('ra', 4.1)):
        k[n] = k[n] + A(0.012 * cos(TAU * f / 22 + ph), 0, 0.022 * sin(TAU * f / 22 + ph))


add('Air', 54, [(0, AIR)], loop=True, air=True, live=drift)
add('Fall', 44, [(0, FALL)], loop=True, air=True, live=wiggle)
DIVE = S(hip=(0, 0, 0.060), lean=(64, 0, 0), sp=(-8, 0, 0), hd=(-6, 0, 0), jaw=5, tg=0, tl=(-4, 0, 60), ts=0.95, bl=(0.93, 1.04, 0.95), ck=0.95, **SWIM)


def swim(n, times, amp=1.0):
    """The whole of him snakes: head, body, tail, each a little after the one before."""
    def live(f, k):
        u = TAU * times * f / n
        k['hd'] = k['hd'] + A(0, 9 * amp * sin(u + 1.0), 0)
        k['lean'] = k['lean'] + A(0, 5 * amp * sin(u + 0.6), 0)
        k['sp'] = k['sp'] + A(0, 13 * amp * sin(u), 0)
        k['tl'] = k['tl'] + A(0, -26 * amp * sin(u - 0.9), 0)
    return live


add('FastFall', 30, [(0, DIVE)], loop=True, air=True, live=swim(30, 2))
BALL = S(hip=(0, 0, 0.06), lean=(0, 0, 0), sp=(26, 0, 0), hd=(26, 0, 0), jaw=4, tg=0, ck=1.12, tl=(34, 0, 40), bl=(1.06, 0.92, 1.05), **legs((0.235, -0.215, 0.165), (0.235, 0.175, 0.165), (55, 0, 0), (-20, 0, 0)))
add('DoubleJump', 28, [(0, key(LEAP, hip=(0, 0, 0.02), lean=(4, 0, 0))), (3, key(BALL, turn=(20, 0, 0)), 'out'), (9, key(BALL, turn=(135, 0, 0)), 'lin'), (15, key(BALL, turn=(270, 0, 0), jaw=20), 'lin'),
                       (20, key(FALL, turn=(345, 0, 0), jaw=36), 'out'), (28, key(AIR, turn=(360, 0, 0)))], air=True)
LANDS = S(hip=(0, 0.01, -0.115), lean=(3, 0, 0), sp=(-4, 0, 0), hd=(9, 0, 0), jaw=6, ck=1.12, bl=(1.14, 1.02, 0.84), tl=(-14, 0, 40), L=(0.372, -0.275, 0.082), R=(0.372, -0.275, 0.082), la=(0.364, 0.262, 0.082), ra=(0.364, 0.262, 0.082))
add('Land', 14, [(0, key(LANDS, hip=(0, 0, -0.050), jaw=24, tl=(20, 0, 40))), (2.6, LANDS, 'out'), (7.5, S(hip=(0, 0, 0.016), lean=(-5, 2, 0), bl=(0.95, 1, 1.07), jaw=28)), (14, G)])
SPLAT = S(sit=1, hip=(0, 0, 0), lean=(2, 0, 0), sp=(-8, 0, 0), hd=(12, 0, 0), jaw=20, tg=0.7, ck=1.2, bl=(1.26, 1.08, 0.70), tl=(-20, 0, 40), ts=0.4, **legs((0.480, -0.360, 0.082), (0.470, 0.330, 0.082), (0, 30, 0), (0, 26, 0), w=0))
BOUNCE = S(hip=(0, 0, 0.050), lean=(-7, 0, 0), sp=(5, 0, 0), hd=(-8, 0, 0), jaw=32, bl=(0.94, 0.98, 1.12), tl=(18, 0, 40), **legs((0.400, -0.300, 0.120), (0.390, 0.280, 0.120), (15, 0, -10), (20, 0, -10)))
add('LandHard', 24, [(0, key(SPLAT, bl=(1.15, 1.04, 0.85))), (3, SPLAT, 'out'), (9.5, BOUNCE, 'out'), (14, S(hip=(0, 0, -0.085), bl=(1.10, 1, 0.90), jaw=12, hd=(8, 0, 0)), 'in'), (19, S(hip=(0, 0, 0.004))), (24, G)])
HELP = S(hip=(0, 0, 0.02), lean=(-8, 0, 0), sp=(-14, 0, 0), hd=(-10, 0, 0), jaw=36, tg=0.9, tl=(22, 0, 40), **SPREAD)


def paddle(f, k):
    u = TAU * f / 40
    k['lean'] = k['lean'] + A(0, 0, 7 * sin(u))
    k['tl'] = k['tl'] + A(0, 22 * sin(2 * u), 0)
    k['tgy'] = 10 * sin(2 * u)
    for n, ph in (('Lat', 0), ('Rat', np.pi), ('la', np.pi), ('ra', 0)):
        k[n] = k[n] + A(0, 0.060 * cos(2 * u + ph), 0.040 * sin(2 * u + ph))


add('FallSpecial', 40, [(0, HELP)], loop=True, air=True, live=paddle)
SPIRAL = S(hip=(0, 0, 0.06), lean=(-2, 0, 0), sp=(0, 0, 0), jaw=4, tg=0, tl=(0, 0, 60), ts=0.95, bl=(0.93, 1.03, 0.95), **SWIM)
add('AirDodge', 49, [(0, key(AIR, turn=(0, 0, -14))), (4, key(SPIRAL, turn=(0, 0, 40)), 'out'), (13, key(SPIRAL, turn=(0, 0, 250)), 'lin'), (22, key(SPIRAL, turn=(0, 0, 390)), 'out'), (31, key(FALL, turn=(0, 0, 366))), (49, key(AIR, turn=(0, 0, 360)))],
    air=True, live=swim(49, 3, 0.7))

# =====================================================================================================================
# Defending himself
# =====================================================================================================================
SH = S(hip=(0, 0.012, -0.055), lean=(-4, 5, 0), sp=(6, 0, 0), hd=(8, 0, 0), jaw=0, tg=0, ck=1.18, bl=(1.05, 0.98, 1.0), tl=(26, 0, 40), L=(0.300, -0.235, 0.082), R=(0.300, -0.235, 0.082), la=(0.300, 0.205, 0.082), ra=(0.300, 0.205, 0.082))
add('ShieldOn', 6, [(0, S(hip=(0, 0.01, -0.03), jaw=12)), (3, key(SH, hip=(0, 0.02, -0.075), ck=1.28), 'out'), (6, SH)])
add('Shield', 88, [(0, SH)], loop=True, live=wag(88, 3, 0.5, 2))
add('ShieldOff', 11, [(0, SH), (4.5, S(hip=(0, -0.01, 0.018), lean=(-7, 5, 0), jaw=34, bl=(0.96, 1, 1.05)), 'out'), (11, G)])
add('ShieldHit', 14, [(0, key(SH, hip=(0, 0.065, -0.065), lean=(-11, 5, 0), hd=(20, 0, 0), bl=(1.1, 0.9, 1.0))), (3, key(SH, hip=(0, 0.080, -0.075), lean=(-12, 5, 0), hd=(24, 0, 0)), 'out'), (9, key(SH, hip=(0, -0.006, -0.050))), (14, SH)])
PY = S(hip=(0, -0.045, -0.010), lean=(-14, 10, 0), sp=(-6, 6, 0), hd=(-12, 6, 0), jaw=38, bl=(1.1, 1.0, 1.1), tl=(-10, 20, 40))
add('Parry', 20, [(0, key(SH, hip=(0, 0.03, -0.06))), (2.5, PY, 'out3'), (9, key(PY, hip=(0, -0.02, -0.010), lean=(-10, 8, 0))), (20, G)])
SEAT = S(hip=(0, 0.090, -0.075), lean=(-34, 0, 0), sp=(6, 0, 0), hd=(20, 0, 0), jaw=16, tg=0.9, bl=(1.12, 1.0, 1.06), tl=(-26, 0, 40), ts=0.5, **legs((0.265, -0.215, 0.110), None, (58, 0, 0)), la=((0.360, 0.080, 0.100), dict(f=(-34, 14, 0))),
         ra=((0.360, 0.080, 0.100), dict(f=(-34, 14, 0))))
add('ShieldBreak', 40, [(0, key(SH, lean=(-12, 0, 0), hip=(0, 0.04, -0.03))), (4, S(hip=(0, 0.02, 0.100), lean=(-30, 0, 0), sp=(-14, 0, 0), hd=(-22, 0, 0), jaw=44, tg=0.6, tl=(-18, 0, 40), ts=0.5, **SPREAD), 'out'),
                        (17, key(SEAT, hip=(0, 0.08, 0.045)), 'in'), (21, key(SEAT, hip=(0, 0.095, -0.095), bl=(1.24, 1.0, 0.94), jaw=24), 'out'), (29, key(SEAT, hip=(0, 0.09, -0.055))), (40, SEAT)])


def woozy(f, k):
    u = TAU * f / 120
    k['lean'] = k['lean'] + A(4 * cos(2 * u), 0, 9 * sin(u * 2))
    k['hd'] = k['hd'] + A(9 * cos(2 * u - 0.7), 14 * sin(2 * u - 0.7), 15 * sin(2 * u - 1.0))
    k['tgy'] = 14 * sin(2 * u - 1.6)
    k['tl'] = k['tl'] + A(0, 12 * sin(2 * u - 1.4), 0)


add('Dizzy', 120, [(0, SEAT)], loop=True, live=woozy)
# flat as a rug, and back up like a spring
RUG = S(sit=1, lean=(0, 0, 0), sp=(-6, 0, 0), hd=(12, 0, 0), jaw=0, ck=1.12, bl=(1.36, 1.10, 0.52), tl=(-30, 0, 40), ts=0.75, **legs((0.490, -0.350, 0.082), (0.480, 0.330, 0.082), (0, 30, 0), (0, 26, 0), w=0))
add('SpotDodge', 26, [(0, S(hip=(0, 0, -0.07))), (3.5, RUG, 'in'), (13, key(RUG, bl=(1.33, 1.09, 0.56))), (18, S(hip=(0, 0, 0.075), lean=(-6, 0, 0), jaw=36, bl=(0.88, 0.97, 1.22), tl=(12, 0, 40), L=(0.29, -0.262, 0.105), R=(0.29, -0.262, 0.105), la=(0.285, 0.246, 0.100), ra=(0.285, 0.246, 0.100)), 'out'),
                      (22, S(hip=(0, 0, -0.030), bl=(1.06, 1, 0.95))), (26, G)])
BL = key(BALL, hip=(0, 0, 0.0))
add('Roll', 31, [(0, key(COIL, lean=(8, 0, 0), jaw=4)), (3.5, key(BL, turn=(38, 0, 0)), 'out'), (9.5, key(BL, turn=(150, 26, 40)), 'lin'), (16, key(BL, turn=(258, -20, -30)), 'lin'), (21.5, key(BL, turn=(338, 0, 0), jaw=16), 'lin'),
                 (25, key(LANDS, turn=(360, 0, 0)), 'out'), (31, key(G, turn=(360, 0, 0)))])
TSLAP = S(hip=(0, 0.03, -0.04), lean=(-16, 0, 0), sp=(-8, 0, 0), hd=(-6, 0, 0), jaw=20, tl=(-44, 0, 10), ts=0.8, L=((0.31, -0.29, 0.13), dict(f=(20, 0, 0))), R=((0.31, -0.29, 0.13), dict(f=(20, 0, 0))))
add('RollBack', 31, [(0, S(hip=(0, 0, -0.03), tl=(20, 0, 20))), (3.5, TSLAP, 'in'), (7, key(BL, turn=(-60, 0, 0)), 'out'), (12.5, key(BL, turn=(-170, 0, 0)), 'lin'), (18, key(BL, turn=(-275, 0, 0)), 'lin'), (22, key(BL, turn=(-345, 0, 0), jaw=16), 'lin'),
                     (25, key(LANDS, turn=(-360, 0, 0)), 'out'), (31, key(G, turn=(-360, 0, 0)))])

# =====================================================================================================================
# Being hit: every one starts at its worst
# =====================================================================================================================
H1 = S(hip=(0, 0.080, -0.030), lean=(-17, -12, 3), sp=(-6, -12, 0), hd=(-24, -14, -8), jaw=26, tg=0.5, ck=0.86, bl=(1.05, 0.88, 1.05), tl=(28, -20, 40))
add('Hit', 22, [(0, H1), (4, key(H1, hip=(0, 0.100, -0.055), lean=(-14, -14, 2)), 'out'), (11, S(hip=(0, 0.01, -0.050), lean=(7, 4, 0), hd=(12, 4, 0), jaw=8)), (22, G)])
HB = S(hip=(0, -0.080, -0.030), lean=(15, 14, 0), sp=(-14, 10, 0), hd=(-24, 8, 0), jaw=30, tg=0.4, tl=(34, 14, 40), bl=(1.05, 0.9, 1.0))
add('HitBack', 22, [(0, HB), (4, key(HB, hip=(0, -0.095, -0.055), lean=(18, 14, 0)), 'out'), (11, S(hip=(0, 0.01, -0.045), lean=(-6, 5, 0), hd=(8, 0, 0), jaw=10)), (22, G)])
HA = S(sit=0.7, hip=(0, 0.01, -0.12), lean=(6, 0, 0), sp=(-10, 0, 0), hd=(26, 0, 0), jaw=2, ck=1.25, bl=(1.22, 1.04, 0.74), tl=(20, 0, 40), **legs((0.420, -0.330, 0.082), (0.410, 0.300, 0.082), (0, 20, 0), (0, 20, 0), w=0))
add('HitAbove', 22, [(0, HA), (4, key(HA, sit=1, bl=(1.28, 1.05, 0.66)), 'out'), (11, S(hip=(0, 0, 0.012), hd=(-4, 0, 0), jaw=16)), (22, G)])
HU = S(hip=(0, 0.045, 0.050), lean=(-28, -6, 0), sp=(-10, 0, 0), hd=(-22, -4, 0), jaw=20, tg=0.3, bl=(0.95, 0.95, 1.12), tl=(-20, 0, 40), L=((0.31, -0.300, 0.200), dict(w=1, f=(40, 0, 0))), R=((0.31, -0.300, 0.200), dict(w=1, f=(40, 0, 0))))
add('HitBelow', 22, [(0, HU), (4, key(HU, hip=(0, 0.050, 0.062), lean=(-31, -6, 0)), 'out'), (11, S(hip=(0, 0, -0.070), lean=(5, 0, 0), hd=(12, 0, 0), jaw=4, bl=(1.08, 1, 0.9)), 'in'), (22, G)])
HS = S(hip=(0, 0.110, -0.040), lean=(-24, -20, -8), sp=(-8, -18, 0), hd=(-28, -20, -14), jaw=40, tg=0.8, ck=0.8, bl=(1.06, 0.84, 1.08), tl=(34, -26, 40), L=((0.36, -0.24, 0.150), dict(f=(40, 0, 0))))
add('HitStagger', 32, [(0, HS), (5, key(HS, hip=(0, 0.135, -0.065)), 'out'), (13, S(hip=(0.03, 0.07, -0.070), lean=(6, -10, 10), hd=(20, -8, 14), jaw=14, tg=0.7)), (20, S(hip=(-0.02, 0.03, -0.040), lean=(2, 8, -7), hd=(10, 6, -10), jaw=18, tg=0.4)), (32, G)])
HF = S(hip=(0, 0.04, 0.03), lean=(-26, -14, 4), sp=(-14, -10, 0), hd=(-24, -10, -6), jaw=32, tg=0.6, tl=(28, -16, 40), ts=0.3, **legs((0.400, -0.420, 0.260), (0.380, 0.360, 0.200), (-15, 0, -10), (50, 0, -10)))
add('HitAir', 24, [(0, HF), (5, key(HF, lean=(-32, -14, 4)), 'out'), (24, key(HF, lean=(-12, -6, 0), sp=(-4, 0, 0), hd=(-6, -4, 0), jaw=16))], air=True)
H2 = key(HF, hip=(0, 0.06, 0.03), lean=(-40, -16, 6), sp=(20, -14, 0), hd=(18, -12, 0), jaw=46, tg=0.9, ck=0.8, bl=(1.05, 0.80, 1.05), **legs((0.330, -0.480, 0.330), (0.320, 0.080, 0.080), (-30, 0, 0), (-30, 0, 0)))
add('HitHeavy', 30, [(0, H2), (4.5, key(H2, lean=(-58, -26, 10), hd=(-30, -20, -14), jaw=50), 'out'), (13, key(H2, lean=(-34, 12, -8), sp=(12, 10, 0), hd=(16, 18, 10), jaw=30), 'io'), (22, key(H2, lean=(-24, -10, 6), hd=(-4, -12, -8), jaw=36), 'io'), (30, key(H2, lean=(-30, -6, 0), jaw=26))], air=True, live=lambda f, k: limp(f, k))
LIMP = S(hip=(0, 0, 0.03), lean=(-8, 0, 0), sp=(-16, 0, 0), hd=(-20, 0, 0), jaw=34, tg=1.0, tl=(14, 0, 40), ts=0.3, **SPREAD)


def limp(f, k):
    u = TAU * f / 40
    k['tl'] = k['tl'] + A(10 * cos(2 * u), 22 * sin(2 * u), 0)
    k['tgy'] = 16 * sin(2 * u)
    k['lean'] = k['lean'] + A(0, 0, 8 * sin(u))
    for n, ph in (('Lat', 0), ('Rat', 2.0), ('la', 4.2), ('ra', 1.1)):
        k[n] = k[n] + A(0, 0.040 * cos(2 * u + ph), 0.050 * sin(2 * u + ph))


add('Launch', 40, [(0, key(LIMP, turn=(-52, 0, 0)))], loop=True, air=True, live=limp)
add('Tumble', 48, [(0, LIMP), (12, key(LIMP, turn=(-90, 14, 0)), 'lin'), (24, key(LIMP, turn=(-180, 0, 0)), 'lin'), (36, key(LIMP, turn=(-270, -14, 0)), 'lin'), (48, key(LIMP, turn=(-360, 0, 0)), 'lin')], air=True,
    live=lambda f, k: k.update(tgy=16 * sin(TAU * f / 24), tl=k['tl'] + A(0, 18 * sin(TAU * f / 24), 0)))
add('Thrown', 30, [(0, key(LIMP, turn=(-30, 0, 0))), (30, key(LIMP, turn=(-76, 0, 0)), 'out')], air=True, live=limp)
CAP = S(hip=(0, 0.02, 0.10), lean=(-46, 0, 0), sp=(8, 0, 0), hd=(24, 0, 0), jaw=6, ck=1.1, tl=(-8, 0, 40), ts=0.5, **legs((0.330, -0.290, 0.165), (0.300, 0.290, 0.090), (55, 0, 0), (55, 0, 0), ft=20, ht=20))


def squirm(f, k):
    u = TAU * f / 48
    k['sp'] = k['sp'] + A(0, 9 * sin(2 * u), 0)
    k['tl'] = k['tl'] + A(0, 24 * sin(2 * u + 0.8), 0)
    k['hd'] = k['hd'] + A(0, 10 * sin(2 * u + 2), 5 * sin(2 * u))
    for n, ph in (('Lat', 0), ('Rat', np.pi), ('la', np.pi), ('ra', 0)):
        k[n] = k[n] + A(0, 0.045 * cos(4 * u + ph), 0.030 * sin(4 * u + ph))


add('Captured', 48, [(0, CAP)], loop=True, air=True, live=squirm)
add('CapturedHit', 10, [(0, key(CAP, sp=(24, 0, 0), hd=(-12, 0, 0), jaw=34, tg=0.6, bl=(1.05, 0.85, 1.0))), (10, CAP)], air=True)
OOPS = S(hip=(0, 0.060, -0.040), lean=(-14, 0, 0), hd=(-10, 0, 0), jaw=44, tg=0.7, ck=0.9, tl=(26, 0, 40))
add('CatchCut', 30, [(0, key(OOPS, hip=(0, 0.04, -0.02))), (6, key(OOPS, hip=(0, 0.095, -0.065), jaw=30), 'out'), (16, S(hip=(0, 0.02, -0.045), lean=(4, 4, 0), hd=(10, 0, 0), jaw=2, ck=1.1)), (30, G)])
add('CaptureCut', 30, [(0, key(H1, lean=(-14, 0, 0), jaw=34)), (7, key(H1, hip=(0, 0.110, -0.060), lean=(-10, 0, 0)), 'out'), (17, S(hip=(0, 0.02, -0.050), lean=(5, 0, 0), hd=(8, 0, 0), jaw=12)), (30, G)], live=shake(12, 24, 5))
STK = S(sit=1, hip=(0, 0, 0), lean=(-26, 0, 0), sp=(-6, 0, 0), hd=(-14, 0, 0), jaw=20, tg=0.3, tl=(4, 0, 40), bl=(1.1, 1, 0.9), **legs((0.430, -0.380, 0.260), (0.400, 0.300, 0.082), (-10, 20, 0), (0, 20, 0), w=0))
add('Stuck', 50, [(0, STK), (25, key(STK, lean=(-30, 0, 6), jaw=32))], loop=True, live=squirm)

# =====================================================================================================================
# Down and up again: his back is round, so he rocks on it like a turtle
# =====================================================================================================================
UPT = legs((0.330, -0.250, 0.120), (0.320, 0.235, 0.110), (30, 0, 0), (34, 0, 0), ft=20, ht=20)
BACKD = S(turn=(0, 0, 180), sp=(-4, 0, 0), lean=(0, 0, 0), hd=(4, 0, 0), jaw=22, tg=0.8, tl=(-14, 0, 40), ts=0.6, bl=(1.10, 1.02, 0.90), **UPT)
add('LieDown', 26, [(0, key(LIMP, turn=(-40, 0, 150))), (5, key(BACKD, turn=(4, 0, 180), bl=(1.24, 1.05, 0.72)), 'in'), (11, key(BACKD, off=(0, 0, 0), turn=(-5, 0, 188), bl=(0.98, 1.0, 1.06)), 'out'), (18, key(BACKD, turn=(2, 0, 175))), (26, BACKD)], ground=True)


def kicky(n, amp=1.0):
    def live(f, k):
        u = TAU * f / n
        k['turn'] = k['turn'] + A(0, 0, 5 * amp * sin(u))
        k['tl'] = k['tl'] + A(0, 12 * amp * sin(u), 0)
        for q, ph in (('Lat', 0), ('Rat', np.pi), ('la', np.pi), ('ra', 0)):
            k[q] = k[q] + A(0, 0.030 * amp * cos(2 * u + ph), 0.020 * amp * sin(2 * u + ph))
    return live


add('Lie', 90, [(0, BACKD)], loop=True, ground=True, live=kicky(90))
FACED = key(SPLAT, jaw=10, tg=0.8, hd=(10, 14, 8), bl=(1.18, 1.05, 0.78), ck=1.1)
add('LieFaceDown', 90, [(0, FACED)], loop=True, live=breathe(90, 1.0))
add('GetUp', 30, [(0, BACKD), (6, key(BACKD, turn=(0, 0, 214), tl=(-10, 24, 40)), 'out'), (13, key(BACKD, turn=(0, 0, 96), tl=(0, -26, 40), sp=(6, 0, 0)), 'in'), (18, key(LANDS, turn=(0, 0, 8)), 'out'), (23, S(hip=(0, 0, 0.012))), (30, G)])
add('GetUpDown', 30, [(0, FACED), (7, key(LOW, sit=1, hd=(8, 0, 0), jaw=2, bl=(1.20, 1.04, 0.74)), 'out'), (14, S(hip=(0, 0.05, -0.030), lean=(9, 0, 0), sp=(6, 0, 0), hd=(6, 0, 0), jaw=12, tl=(16, 0, 40)), 'io'), (21, S(hip=(0, -0.01, 0.014), lean=(-6, 0, 0))), (30, G)],
    live=shake(14, 26, 6, 9))
add('GetUpTrip', 24, [(0, key(SEAT, jaw=8)), (8, key(SEAT, hip=(0, 0.05, -0.050), lean=(-20, 0, 0)), 'out'), (14, S(hip=(0, 0.01, -0.050), lean=(4, 0, 0), hd=(8, 0, 0), jaw=10), 'in'), (24, G)])
add('Tech', 26, [(0, key(LANDS, sit=0.6, hip=(0, 0, -0.10))), (3.5, key(SPLAT, tg=0.2), 'out'), (10, key(BOUNCE, hip=(0, 0, 0.075)), 'out'), (16, S(hip=(0, 0, -0.070), bl=(1.06, 1, .93)), 'in'), (26, G)])
add('TechRoll', 40, [(0, key(LANDS, jaw=4)), (5, key(BL, turn=(40, 0, 0)), 'out'), (13, key(BL, turn=(160, 24, 30)), 'lin'), (21, key(BL, turn=(270, -18, -24)), 'lin'), (28, key(BL, turn=(342, 0, 0), jaw=14), 'lin'), (32, key(LANDS, turn=(360, 0, 0)), 'out'), (40, key(G, turn=(360, 0, 0)))])
add('TechRollBack', 40, [(0, key(LANDS, jaw=4)), (5, key(BL, turn=(-36, 0, 0)), 'out'), (13, key(BL, turn=(-150, 0, 0)), 'lin'), (21, key(BL, turn=(-262, 0, 0)), 'lin'), (28, key(BL, turn=(-342, 0, 0), jaw=14), 'lin'), (32, key(LANDS, turn=(-360, 0, 0)), 'out'), (40, key(G, turn=(-360, 0, 0)))])

# =====================================================================================================================
# The ledge: by his teeth
# =====================================================================================================================
LIP = A(0, -0.379, 0.800)                                              # the corner, from his feet (moves.py: ledgeHang)
HG = S(hip=(0, -0.215, -0.085), lean=(-66, 0, 0), sp=(-6, 0, 0), hd=(8, 0, 0), jaw=17, tg=0, ck=1.1, bl=(1.02, 1.02, 0.98), tl=(-12, 0, 40), ts=0.8, L=((0.250, -0.450, 0.862), dict(f=(-4, 0, 0), t=14)), R=((0.250, -0.450, 0.862), dict(f=(-4, 0, 0), t=14)),
       **legs(None, (0.285, 0.290, 0.090), hf=(62, 0, 0), ht=20))


def dangle(f, k):
    u = TAU * f / 108
    k['sp'] = k['sp'] + A(2 * sin(2 * u), 7 * sin(u), 0)
    k['tl'] = k['tl'] + A(5 * sin(2 * u), 22 * sin(u - 0.8), 0)
    for n, ph in (('la', 0), ('ra', np.pi)):
        k[n] = k[n] + A(0, 0.045 * max(0, sin(4 * u + ph)) * (sin(u) > 0), 0.020 * sin(4 * u + ph) * (sin(u) > 0))


add('LedgeHang', 108, [(0, HG)], loop=True, air=True, live=dangle)
add('LedgeCatch', 12, [(0, key(HG, hip=(0, -0.190, -0.030), lean=(-50, 0, 0), jaw=40, tl=(20, 0, 40))), (4, key(HG, hip=(0, -0.205, -0.140), lean=(-72, 0, 0), tl=(16, 0, 40), bl=(0.95, 1.06, 0.95)), 'out'), (12, HG)], air=True)
UP2 = key(LOW, off=(0, -0.72, 0.80), sit=0, hip=(0, 0, -0.142), jaw=6, **legs((0.420, -0.335, 0.082), (0.410, 0.290, 0.082), (0, 20, 0), (0, 20, 0), w=0))


def lifted(name, rise, glide, stop, down=None):
    """The poses of the climbs are set out from where he hangs. The game carries him up onto the stage by itself (Actions.Climb: in a line
    over `rise` frames, up at 1.3 times the pace, then `glide` metres a frame further in until frame `stop`), so that much is taken off again:
    else he goes up twice and floats. From frame `down` his lowest point stays on the floor, however he is turned
    (his tail lifts him 10 cm at most: he rolls on his back, he doesn't stand on it)."""
    secs, travel, loop, fn = C['Finn_' + name]
    n, done = int(round(secs * 60)), {}

    def grounded(t):
        f = min(n, int(round(t * n)))
        if f not in done:
            p = dict(fn(t))
            p['off'] = p['off'] + A(0, carried(f, rise, glide, stop), -0.80 * min(1.0, 1.3 * f / rise))
            if down is not None and f >= down:
                p['off'] = p['off'] - A(0, 0, max(lowest(p, True), lowest(p) - 0.10) * min(1.0, (f - down + 1) / 4))
            done[f] = p
        return done[f]
    C['Finn_' + name] = (secs, travel, loop, grounded)


def carried(f, rise, glide, stop):
    """How far in the game has taken him from where he hangs, metres (7.2 out to the hang and 9.4 in to standing room, of his 19 units)."""
    return 16.6 / 19 * min(1.0, f / rise) + glide * max(0, min(f, stop) - rise)


GETUP, ROLLUP, HITUP = (18, 0.35 / 19, 33), (12, 30 / 31 / 19, 43), (14, 0.2 / 19, 56)
over = lambda how, f, k=G, z=0.80, **kw: key(k, off=(0, -carried(f, *how), z), **kw)      # k where the game has him by frame f


def climb(over_by):
    """Up from the hang, a puppy over a garden wall: he hauls himself up clear of the wall, hind paws scrabbling at it by turns, and only then
    tips in over the edge, on the stage by frame over_by. Poses and places from where he hangs."""
    hook = lambda y, z: ((0.250, -0.450 - y, max(0.10, 0.862 - z)), dict(f=(-4, 0, 0), t=14))            # paws that stay on the edge
    up = lambda y, z, **k: key(HG, off=(0, y, z), L=hook(y, z), R=hook(y, z), **k)
    return [(0, HG),
            (over_by * 0.24, up(0.07, 0.16, hip=(0.03, -0.215, -0.06), lean=(-68, 0, 7), la=((0.285, 0.18, 0.15), dict(w=1, f=(40, 0, 0))))),
            (over_by * 0.48, up(0.12, 0.50, hip=(-0.03, -0.215, -0.04), lean=(-60, 0, -7), jaw=12, ra=((0.285, 0.18, 0.15), dict(w=1, f=(40, 0, 0)))), 'io'),
            (over_by * 0.76, up(-0.12, 0.90, hip=(0, -0.120, 0.0), lean=(-34, 0, 0), jaw=10, tl=(-24, 0, 40), la=((0.300, 0.230, 0.200), dict(w=1, f=(60, 0, 0))), ra=((0.300, 0.250, 0.170), dict(w=1, f=(60, 0, 0)))), 'lin')]


add('LedgeGetup', 33, climb(22) + [(22, UP2, 'in'), (28, key(UP2, off=(0, -0.95, 0.85), hip=(0, 0, -0.03), jaw=24)), (33, over(GETUP, 33))], air=True)
lifted('LedgeGetup', *GETUP)
RB = lambda f, t: over(ROLLUP, f, BL, turn=(t, 0, 0))
add('LedgeRoll', 49, climb(15) + [(17, key(RB(17, 46), off=(0, -0.84, 0.82), tl=(-10, 0, 40), ts=0.5), 'in'), (24, RB(24, 150), 'lin'), (32, RB(32, 262), 'lin'), (39, RB(39, 342), 'lin'), (43, over(ROLLUP, 43, LANDS, turn=(360, 0, 0)), 'out'), (49, over(ROLLUP, 49, turn=(360, 0, 0)))], air=True)
lifted('LedgeRoll', *ROLLUP, down=15)
add('LedgeJump', 10, [(0, HG), (4.5, key(HG, hip=(0, -0.215, -0.16), jaw=4, bl=(1.12, 0.95, 1.05), tl=(24, 0, 40)), 'out'), (10, LEAP, 'out')], air=True)
add('LedgeTrumped', 30, [(0, HG), (8, key(LIMP, lean=(-30, 0, 0)), 'out'), (30, FALL)], air=True)

# =====================================================================================================================
# Someone in his mouth; carrying things in his teeth; coming back
# =====================================================================================================================
FULL = S(hip=(0, 0.022, -0.014), lean=(-12, 5, 0), hd=(-9, 0, 0), jaw=0, tg=0, ck=1.20, bl=(1.04, 1.0, 1.04), tl=(12, 0, 40))


def chewing(f, k):
    u = TAU * f / 48
    k['cheekside'] = 0
    k['hd'] = k['hd'] + A(5 * sin(3 * u), 12 * sin(2 * u), 12 * sin(3 * u + 1))
    k['hip'] = k['hip'] + A(0.022 * sin(2 * u + 0.5), 0, 0.010 * abs(sin(3 * u)))
    k['ck'] = k['ck'] + 0.12 * sin(5 * u)
    k['jaw'] = 4 * max(0, sin(4 * u))
    k['tl'] = k['tl'] + A(0, 16 * sin(3 * u), 0)


add('GrabHold', 48, [(0, FULL)], loop=True, live=chewing)
HAUL = S(hip=(0, 0.02, -0.02), lean=(-10, 5, 0), hd=(-6, 0, 0), jaw=12, tg=0, ck=1.05, tl=(14, 0, 40))
add('Carry', 84, [(0, HAUL)], loop=True, live=wag(84, 3, 0.8, 1))


def carry_walk(t):
    k = waddle(t, 0.54, 0.235, 0.050, 9.0, 0.024, 12)
    k['lean'], k['jaw'], k['tg'] = k['lean'] + A(-8, 0, 0), 12, 0
    return k


C['Finn_CarryWalk'] = clip(40, carry_walk, loop=True, travel=0.235 / 0.54)
add('CarryAir', 48, [(0, key(AIR, lean=(-16, 0, 0), jaw=12, tg=0))], loop=True, air=True, live=drift)
add('Respawn', 150, [(0, G), (20, S(hd=(-14, 10, 10), jaw=20)), (52, S(hd=(-12, -16, -12), jaw=22, tg=0.6)), (76, SITS, 'io'), (92, key(SITS, jaw=40, tg=0.9)), (120, S(tg=0.6)), (150, G)], live=wag(150, 6, 1.0, 2))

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
