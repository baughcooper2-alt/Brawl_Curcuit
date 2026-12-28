"""Cairn's states: his stance, how he gets about, and everything that isn't a move. What each is meant to say: docs/cairn-motion.md.
How a key pose reads: kit/motion.py; his neck, shell and tail: gear.py (poke, shell, shup, tail).

Two habits run through all of it. The head goes first and waits for the body. The shell comes last (gear.swing)."""
import numpy as np

import gear
from anatomy import *
from motion import STYLES, base, clip, key
from poser import FOOT, M, in_chest, pose, step, toe_bend

TAU = 2 * np.pi
sin, cos = np.sin, np.cos
W = dict(w=1.0)
w = lambda **k: dict(k, w=1.0)
_u = unit(WRIST - SHOULDER)
POLE = unit((ELBOW - SHOULDER) - _u * (_u @ (ELBOW - SHOULDER)))                     # the way his elbow sticks out as he stands
OPEN = ((1.5, 6, 0), (0, 5, 0), (-1, 5, 0), (0, 0, 0), (0, 0, 0))                    # (his hand as it was sculpted)
STYLES.update({                 # fingers point, palm faces, elbow sticks out, curl
    'hang': (tuple(ARM), tuple(PALM), tuple(POLE), 0.16),                            # the reference's: big hands hanging wide, half open
    'fist_': ((-0.12, -0.30, -0.95), (-0.90, 0.42, 0.0), (0.8, 0.75, 0.1), 0.95),    # hanging, shut
    'cocked': ((0.02, 0.10, -0.99), (-0.96, 0.10, 0.0), (0.55, 1.0, 0.25), 0.95),    # drawn back beside his hips
    'shove': ((0.30, -0.10, -0.95), (-0.15, 0.95, -0.15), (1, 0.35, 0.10), 0.10),    # pushing the ground away
    'paddle': ((0.42, -0.62, -0.66), (-0.45, 0.30, -0.84), (0.9, 0.65, 0.1), 0.12),  # out to the side, flat, like a flipper
    'brace': ((0.55, -0.55, 0.62), (0.10, -0.75, -0.66), (0.85, 0.5, -0.35), 0.10),  # up and out, ready for the ground
    'spread': ((0.80, -0.35, 0.42), (0.05, -0.62, -0.78), (0.35, 0.8, -0.5), 0.06), # flung out to the side and up by the fall
    'floor_': ((-0.22, -0.97, -0.05), (-0.05, 0.05, -1), (1, 0.55, 0.45), 0.10),     # a forearm laid along the floor
    'pick': ((-0.86, -0.42, -0.10), (-0.05, -0.12, -1), (1, 0.25, 0.10), 0.45),      # a finger at his brow, from above, clear of his face
    'look': ((-0.35, -0.20, 0.91), (0.35, 0.90, 0.30), (0.9, 0.5, -0.4), 0.30),      # the hand turned over to see what that was
    'tuck': ((-0.93, -0.30, 0.20), (0.05, 0.96, 0.25), (0.8, 0.1, -0.6), 0.85),      # folded across his chest
})
C = {}
B = base()
# --- the stance: the reference's, bone for bone -------------------------------------------------------------------------------------------
HANG = ('hang', tuple(WRIST), dict(form=OPEN))
G = key(B, L=HANG, R=HANG, la=tuple(ANKLE), ra=tuple(ANKLE), lf=(0, 0, 0), rf=(0, 0, 0), lk=(0.35, -1, 0), rk=(0.35, -1, 0))
S = lambda **k: key(G, **k)
STAND = {n: G[n] for n in ('la', 'lf', 'lk', 'lw', 'lt', 'ra', 'rf', 'rk', 'rw', 'rt')}
at = lambda x=0, y=0, z=0: tuple(WRIST + A(x, y, z))


def add(name, total, keys, **kw):
    C['Cairn_' + name] = clip(total, keys, **kw)


def cyc(u, *pts):
    """A loop's curve through (phase 0..1, value) points, level at each: the uneven beat a sine can't give."""
    u = u % 1.0
    P = [(pts[-1][0] - 1, pts[-1][1]), *pts, (pts[0][0] + 1, pts[0][1])]
    for (a, x), (b, y) in zip(P, P[1:]):
        if a <= u <= b:
            k = (u - a) / (b - a)
            return x + (y - x) * k * k * (3 - 2 * k)


def both(*lives):
    def live(f, k):
        for q in lives:
            q(f, k)
    return live


def breath(u, top=0.46, hold=0.60, down=0.80):
    """In slowly, held, dropped all at once, and a rest before the next: 0 empty .. 1 full."""
    return cyc(u, (0.02, 0.0), (top, 0.94), (hold, 1.0), (down, -0.14), (down + 0.09, 0.0))


# =====================================================================================================================
# Standing
# =====================================================================================================================
N_IDLE, FIRST = 312, 140


def idle(f, k):
    """Two breaths, no two alike: a plain one, then a bigger one that goes out as a grumble. His weight goes from one foot to the other."""
    one = f < FIRST
    u = f / FIRST if one else (f - FIRST) / (N_IDLE - FIRST)
    amp = 1.0 if one else 1.38
    b, late, head = (breath(u - d) * amp for d in (0.0, 0.035, 0.075))
    side = sin(TAU * f / N_IDLE - 0.6)
    k['hip'] = k['hip'] + A(0.013 * side, 0.004 * b, -0.010 + 0.011 * b)
    k['lean'] = k['lean'] + A(-0.8 * b, 0, 1.3 * side)
    k['sp'] = k['sp'] + A(-1.4 * b, 0, -0.5 * side)
    k['ch'] = k['ch'] + A(2.0 - 4.0 * late, 0.8 * sin(TAU * f / N_IDLE + 0.4), -0.7 * side)
    k['nk'] = k['nk'] + A(3.4 * head - 1.0, 0, 0)                                      # (the chest comes up round the head)
    k['poke'] = k['poke'] + 0.006 - 0.017 * head
    k['hd'] = k['hd'] + A(1.6 * head, 0, 0.8 * side)
    k['shup'] = k['shup'] + 0.004 * late
    for h, d in (('L', 0.06), ('R', 0.085)):                                          # (the shoulders carry the braces up; they swing back late)
        q = breath(u - d) * amp
        k[h + 'at'] = k[h + 'at'] + A(0.013 * q, -0.004 * q, 0.020 * q - 0.006)
        k[h + 'c'] = k[h + 'c'] + 0.05 * q
    if not one:                                                                        # "hrmph": two short shakes, dying away; the right hand shuts
        g = max(0.0, u - 0.66)
        k['hd'] = k['hd'] + A(2.5 * np.exp(-9 * g) * (g > 0), 5.0 * sin(TAU * g * 7.5) * np.exp(-11 * g) * min(1, g * 40), 0)
        k['Rc'] = k['Rc'] + 0.42 * cyc(u, (0.10, 0), (0.50, 1), (0.66, 1), (0.84, 0))
    k['tail'] = k['tail'] + A(1.5 * b, 5 * sin(TAU * f / N_IDLE * 2 - 1.0))


add('Idle', N_IDLE, [(0, G)], loop=True, live=idle)

# picks at the crystal on his brow. It stings
UPTO = S(hip=(0.012, 0.000, -0.014), ch=(2, 5, 0), nk=(2, 2, 0), hd=(8, 8, -9), poke=-0.006, L=('pick', (0.292, -0.345, 0.952), dict(form=OPEN)), R=('hang', at(0.006, 0.02, 0.004), dict(form=OPEN)))
PICK = key(UPTO, hd=(5, 9, -12), nk=(1, 3, -2), L=('pick', (0.246, -0.356, 0.966), dict(c=0.40, form=OPEN)))
STING = S(hip=(-0.012, 0.022, -0.030), lean=(-4, -2, -2), sp=(-3, -3, 0), ch=(-5, -8, 0), nk=(8, -4, 0), hd=(10, -16, 9), poke=-0.062, shup=0.003,
          L=('look', (0.330, -0.300, 0.660), dict(c=0.05, form=OPEN)), R=('fist_', at(0.018, 0.02, 0.022), dict(c=0.8, form=OPEN)))
GLARE = S(hip=(0.004, 0.006, -0.016), ch=(3, 5, 0), nk=(5, 3, 0), hd=(17, 12, -4), poke=0.012, L=('look', (0.262, -0.330, 0.590), dict(c=0.30, form=OPEN)), R=('hang', at(0.004), dict(form=OPEN)))


def grumble(a, b, deg, hz=2.6):
    """Shakes his head at it between frames a and b."""
    def live(f, k):
        if a <= f <= b:
            q = (f - a) / (b - a)
            k['hd'] = k['hd'] + A(0, deg * sin(TAU * hz * (f - a) / 60) * sin(np.pi * q) ** 0.7, 0)
    return live


add('IdleFidget', 214, [(0, G), (22, S(hip=(0.010, 0, -0.012), hd=(6, 6, -6), nk=(1, 0, 0), L=('hang', at(-0.020, -0.050, 0.060), dict(c=0.3, form=OPEN)))), (44, UPTO, 'io'), (56, PICK, 'out'), (63, UPTO), (70, PICK, 'out'), (77, key(PICK, L=('pick', (0.236, -0.358, 0.958), dict(c=0.56, form=OPEN)))),
    (81, key(STING, poke=-0.074, hip=(-0.014, 0.026, -0.036)), 'out3'), (88, STING), (102, key(STING, poke=-0.050, hd=(12, -10, 6))), (122, GLARE, 'io'), (152, key(GLARE, hd=(19, 13, -5), poke=0.020)),
    (170, key(GLARE, hd=(8, 2, 0), poke=0.004, L=('hang', at(-0.004, -0.050, 0.060), dict(c=0.75, form=OPEN)))), (192, S(hip=(0, 0, -0.020), hd=(3, 0, 0), poke=0.008, L=('hang', at(0.010, 0.012, -0.004), dict(c=0.4, form=OPEN)))), (214, G)], live=grumble(150, 192, 8))


# =====================================================================================================================
# Getting about
# =====================================================================================================================
def feet(p, t, duty, stride, land, off, lift, x=0.196, toe_out=0, knee=0.35, mid=0.0, **kw):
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
    p['form' + s] = np.array(OPEN, float)


def gait(name, frames, travel, fn):
    """A loop drawn as a function of its phase, with his shell and tail trailing as they do in a clip made of key poses."""
    made = {}

    def build():
        ps = [fn(i / frames) for i in range(frames)]
        ps.append(ps[0])
        ks = [dict(hip=p['hips'], lean=p['hips_r'], sp=p['spine'], ch=p['chest'], turn=A(0, 0, 0)) for p in ps]
        up = np.array([k['hip'][2] for k in ks]) * 100
        own = gear.swing(None, ks, np.array([k['lean'][0] for k in ks]), np.array([k['lean'][1] for k in ks]), up, np.array([k['lean'][0] + k['ch'][0] for k in ks]), False)
        for f, (k, p) in enumerate(zip(ks[:-1], ps[:-1])):
            own(f, k, p)
        return ps

    def pose_at(t):
        if 'p' not in made:
            made['p'] = build()
        return made['p'][int(round(t * frames)) % frames]
    C['Cairn_' + name] = (frames / 60, travel, True, pose_at)


REACH = lambda u: cyc(u, (0.10, -1.0), (0.42, 1.0), (0.62, 0.72))                      # the head: out fast, then it waits while he comes up under it
SINK = lambda u: cyc(u, (0.15, 1.0), (0.34, 0.62), (0.88, -1.0))                       # the body: dropped on the new foot, hauled up again slowly
WALK_STRIDE, WALK_DUTY = 0.265, 0.64


def walk(t):
    """The head reaches out and waits, the foot comes down like a post, and all of him drops onto it. Then the next one."""
    p = pose()
    c, u = TAU * t, 2 * t
    feet(p, t, WALK_DUTY, WALK_STRIDE, -9, 24, 0.074, hold=0.66, swing_pitch=10, carry=0.30, x=0.188, knee=0.40)
    over = cyc(t, (0.24, 1.0), (0.74, -1.0))                                           # (which foot he is on: +1 his left)
    late = cyc(t - 0.05, (0.24, 1.0), (0.74, -1.0))
    sink, soft = SINK(u), SINK(u - 0.07)
    p['hips'] = A(0.046 * over, 0.012 * cos(2 * c - 0.4), -0.038 - 0.026 * sink)
    p['hips_r'] = A(7 + 1.6 * sink, -9 * cos(c - 0.15), 5.5 * over)
    p['spine'] = A(3 + 1.2 * soft, 3 * cos(c - 0.5), -1.5 * late)
    p['chest'] = A(3 + 3.0 * SINK(u - 0.10), 11 * cos(c - 0.55), 1.8 * late)
    p['neck'] = A(-6 - 3.0 * SINK(u - 0.12), -3 * cos(c - 0.6), 0)
    p['poke'] = 0.002 + 0.030 * REACH(u)
    p['head'] = A(5 + 2.6 * SINK(u - 0.16), -2.0 * cos(c - 0.3), 2.0 * late)
    for s, o in (('.l', 0.0), ('.r', np.pi)):
        q = -cos(c + o - 0.55)                                                         # (1: forward, against his leg; the braces are slow to turn round)
        drop = SINK(u - 0.13)
        arm(p, s, WRIST + A(0.004 - 0.012 * q, -0.085 * q - 0.006, 0.010 * q * q - 0.010 * drop), ARM + A(0, -0.34 * -cos(c + o - 0.95), 0), PALM, POLE, 0.20 + 0.05 * q)
    return p


gait('Walk', 52, WALK_STRIDE / WALK_DUTY, walk)
STOMP_STRIDE, STOMP_DUTY = 0.300, 0.50


def stomp(t):
    """The walk at full speed: bent into it, shoulders first, the braces swung like weights to drag the rest along."""
    p = pose()
    c, u = TAU * t, 2 * t
    feet(p, t, STOMP_DUTY, STOMP_STRIDE, -7, 27, 0.084, hold=0.36, swing_pitch=24, carry=0.45, x=0.176, knee=0.36, mid=0.012)
    over, late = cyc(t, (0.21, 1.0), (0.71, -1.0)), cyc(t - 0.06, (0.21, 1.0), (0.71, -1.0))
    sink = SINK(u + 0.02)
    p['hips'] = A(0.034 * over, 0.004, -0.044 - 0.024 * sink)
    p['hips_r'] = A(17 + 2.0 * sink, -12 * cos(c - 0.1), 5.5 * over)
    p['spine'] = A(5, 4 * cos(c - 0.4), -2 * late)
    p['chest'] = A(5 + 4.0 * SINK(u - 0.06), 17 * cos(c - 0.45), 2.0 * late)
    p['neck'] = A(-13 - 3.0 * SINK(u - 0.10), -5 * cos(c - 0.5), 0)
    p['poke'] = 0.006 + 0.024 * REACH(u + 0.03)
    p['head'] = A(9 + 3.4 * SINK(u - 0.14), -2.5 * cos(c - 0.2), 2.0 * late)
    for s, o in (('.l', 0.0), ('.r', np.pi)):
        q = -cos(c + o - 0.40)
        arm(p, s, WRIST + A(-0.020 * q, -0.030 - (0.150 if q > 0 else 0.095) * q, 0.012 + 0.066 * max(0, q) + 0.010 * max(0, -q)), (-0.05, -0.30 - 0.60 * q, -0.85 + 0.25 * max(0, q)), (-0.90, 0.38, 0.0), (0.8, 0.75, 0.10), 0.80)
    return p


gait('Stomp', 29, STOMP_STRIDE / STOMP_DUTY, stomp)

# --- down: half into his shell, lying on his forearms -------------------------------------------------------------------------------------
LOW = dict(la=(0.276, 0.120, 0.082), lf=(0, 28, 0), lk=(1.0, 0.05, 0.25), ra=(0.276, 0.140, 0.082), rf=(0, 28, 0), rk=(1.0, 0.05, 0.25))
K = S(hip=(0, 0.075, -0.121), lean=(46, 0, 0), sp=(12, 0, 0), ch=(8, 0, 0), nk=(-46, 0, 0), hd=(6, 0, 0), poke=-0.050, tail=(-22, 0),
      L=('floor_', (0.300, -0.440, 0.104), dict(w=1.0, form=OPEN)), R=('floor_', (0.318, -0.405, 0.104), dict(w=1.0, form=OPEN)), **LOW)
add('CrouchDown', 10, [(0, key(K, hip=(0, 0.050, -0.062), la=(0.235, 0.070, 0.080), lf=(0, 16, 0), ra=(0.235, 0.080, 0.080), rf=(0, 16, 0), lean=(22, 0, 0), sp=(5, 0, 0), ch=(3, 0, 0), nk=(-14, 0, 0), poke=-0.040, L=('hang', at(-0.03, -0.10, 0.0), dict(form=OPEN)), R=('hang', at(-0.02, -0.08, 0.0), dict(form=OPEN)))),
    (4.5, key(K, hip=(0, 0.080, -0.110), poke=-0.075), 'in'), (6.5, key(K, hip=(0, 0.078, -0.129), hd=(12, 0, 0), poke=-0.078), 'out'), (10, K)])


def low_breath(f, k):
    """The whole shell goes up and down on one long breath; his eyes stay where they are."""
    b, late = breath(f / 156), breath(f / 156 - 0.06)
    k['hip'] = k['hip'] + A(0, 0.003 * b, 0.010 * b)
    k['lean'] = k['lean'] + A(-1.2 * b, 0, 0.8 * sin(TAU * f / 156))
    k['ch'] = k['ch'] + A(-3.0 * late, 0, 0)
    k['shup'] = k['shup'] + 0.007 * late
    k['nk'] = k['nk'] + A(3.0 * late, 0, 0)
    k['poke'] = k['poke'] - 0.010 * late
    k['hd'] = k['hd'] + A(0.8 * late, 0, 0)
    k['tail'] = k['tail'] + A(0, 9 * sin(TAU * f / 156 - 0.5))


add('Crouch', 156, [(0, K)], loop=True, live=low_breath)
# (rear first, as the animal does it; the front follows, and the head is the last to settle)
add('CrouchUp', 13, [(0, key(K, hip=(0, 0.070, -0.095), lean=(50, 0, 0))), (3.5, key(K, hip=(0, 0.055, -0.060), lean=(44, 0, 0), sp=(9, 0, 0), poke=-0.030, **STAND), 'out'),
    (8, S(hip=(0, 0.012, -0.024), lean=(10, 0, 0), sp=(3, 0, 0), ch=(2, 0, 0), nk=(-6, 0, 0), hd=(6, 0, 0), poke=0.030, L=('fist_', at(0.000, -0.070, 0.030), dict(c=0.6, form=OPEN)), R=('fist_', at(0.004, -0.050, 0.020), dict(c=0.6, form=OPEN)))),
    (13, key(G, hip=(0, 0, -0.008), poke=0.010), 'out')])

CRAWL_STRIDE, CRAWL_DUTY, CRAWL_N = 0.235, 0.56, 46


def crawl(t):
    """One arm swings out, over and down; he hauls himself up onto it, and his belly comes down on the other side. The shell rocks across."""
    p = pose()
    c, u = TAU * t, 2 * t
    pull = cyc(u, (0.14, -1.0), (0.52, 1.0), (0.80, -0.1))                             # (a haul for each arm: up on it, then dropped)
    over, late = cyc(t, (0.30, 1.0), (0.80, -1.0)), cyc(t - 0.07, (0.30, 1.0), (0.80, -1.0))      # (+1: on his left arm)
    p['hips'] = A(0.030 * over, 0.085 - 0.018 * pull, -0.104 + 0.012 * pull)
    p['hips_r'] = A(47 - 2.5 * pull, 9 * cos(c - 0.2), 8.0 * over)
    p['spine'] = A(11, 0, 4 * late)
    p['chest'] = A(7 - 4.0 * pull, 0, 5.0 * late)
    p['neck'] = A(-50 + 5.0 * pull, 0, 0)
    p['poke'] = -0.026 + 0.042 * cyc(u, (0.02, 1.0), (0.18, 0.85), (0.72, -1.0))       # (out as the arm goes out; he comes up to it)
    p['head'] = A(9 + 4 * cyc(u - 0.05, (0.14, 1.0), (0.52, -0.6)), 7 * cos(c - 0.5), 4.0 * late)
    p['tail'] = A(-20, 10 * cos(c - 1.0))
    for s, m, o in (('.l', 1, 0.0), ('.r', -1, 0.5)):
        q = (t + o) % 1.0
        if q < CRAWL_DUTY:                                                             # planted, and he goes over it
            k = q / CRAWL_DUTY
            f, up, out = 0.5 - k, 0.0, 0.0
        else:
            k = (q - CRAWL_DUTY) / (1 - CRAWL_DUTY)
            e = cyc(k * 0.999 / 2, (0.0, 0.0), (0.5, 1.0))
            f, up, out = -0.5 + e, sin(np.pi * k ** 0.80) ** 1.2, sin(np.pi * k)
        p['hand' + s] = A((0.322 + 0.080 * out) * m, -0.395 - CRAWL_STRIDE * f, 0.104 + 0.105 * up)
        p['fingers' + s] = A((-0.22 + 0.75 * out) * m, -0.97, -0.05 - 0.35 * up)
        p['palm' + s] = A(-0.05 * m, 0.05 - 0.35 * up, -1)
        p['elbow' + s] = A(1.0 * m, 0.55, 0.45 + 0.5 * up)
        p['curl' + s] = 0.10 + 0.32 * up + 0.10 * max(0.0, 0.3 - f) * (up == 0)
        p['form' + s] = np.array(OPEN, float)
        y, z, pt = step(FOOT, t + o + 0.50, 0.62, CRAWL_STRIDE * 0.62 / CRAWL_DUTY * 1.0, 0, 34, 0.030, hold=0.45, swing_pitch=20, carry=0.4)
        p['ankle' + s] = A(0.276 * m, 0.132 - y, z + 0.002)
        p['foot' + s] = A(pt, 28 * m, 0)
        p['toes' + s] = toe_bend(pt, t + o + 0.50, 0.62)
        p['knee' + s] = A(1.0 * m, 0.05, 0.25)
    return p


gait('Crawl', CRAWL_N, CRAWL_STRIDE / CRAWL_DUTY, crawl)

# =====================================================================================================================
# In the air
# =====================================================================================================================
DANGLE = dict(la=(0.226, -0.050, 0.098), lf=(12, 10, 0), lw=1, lk=(0.6, -1, 0), ra=(0.226, 0.076, 0.104), rf=(32, 10, 0), rw=1, rk=(0.6, -1, 0))
AIR = S(hip=(0, 0, 0.012), lean=(13, 0, 0), sp=(3, 0, 0), ch=(0, 0, 0), nk=(-15, 0, 0), hd=(2, 0, 0), poke=0.030, tail=(10, 0), L=('paddle', at(0.075, -0.100, 0.150), dict(form=OPEN)), R=('paddle', at(0.085, 0.050, 0.120), dict(form=OPEN)), **DANGLE)
FALL = S(hip=(0, 0.010, 0.020), lean=(36, 0, 0), sp=(3, 0, 0), ch=(-3, 0, 0), nk=(-24, 0, 0), hd=(12, 0, 0), poke=-0.034, shell=(-5, 0, 0), shup=0.024, tail=(34, 0),
         L=('spread', (0.500, -0.215, 0.700), dict(form=OPEN)), R=('spread', (0.505, -0.110, 0.735), dict(form=OPEN)),
         la=(0.285, 0.090, 0.128), lf=(26, 18, 0), lw=1, lk=(0.9, -1, 0), ra=(0.285, 0.170, 0.160), rf=(48, 18, 0), rw=1, rk=(0.9, -1, 0))
SQ = S(hip=(0, 0.034, -0.128), lean=(24, 0, 0), sp=(9, 0, 0), ch=(10, 0, 0), nk=(-6, 0, 0), hd=(20, 0, 0), poke=-0.080, L=('cocked', at(0.010, 0.090, 0.040), dict(form=OPEN)), R=('cocked', at(0.010, 0.105, 0.030), dict(form=OPEN)))
LONG = dict(la=(0.190, 0.030, 0.052), lf=(40, 0, 0), lt=-18, lw=1, lk=(0.35, -1, 0), ra=(0.190, 0.044, 0.056), rf=(44, 0, 0), rt=-18, rw=1, rk=(0.35, -1, 0))
UP = S(hip=(0, -0.010, 0.030), lean=(-3, 0, 0), sp=(-4, 0, 0), ch=(-9, 0, 0), nk=(-8, 0, 0), hd=(-9, 0, 0), poke=0.046, L=('shove', at(0.040, -0.010, -0.020), dict(form=OPEN)), R=('shove', at(0.044, 0.010, -0.024), dict(form=OPEN)), **LONG)
# (the squat's three frames in the game are the first 8.4 of these; his head and shoulders go in, then one shove)
add('JumpSquat', 20, [(0, key(SQ, hip=(0, 0.024, -0.070), lean=(14, 0, 0), hd=(12, 0, 0), poke=-0.045)), (5.6, SQ, 'out'), (8.4, key(SQ, hip=(0, 0.004, -0.050), lean=(8, 0, 0), sp=(2, 0, 0), ch=(4, 0, 0), poke=-0.046, L=('shove', at(0.030, 0.050, 0.020), dict(form=OPEN)), R=('shove', at(0.030, 0.060, 0.012), dict(form=OPEN))), 'in'),
    (11.5, UP, 'lin'), (15, key(UP, hip=(0, -0.004, 0.034), poke=0.050, lean=(0, 0, 0), ch=(-6, 0, 0))), (20, AIR)], air=True)


def paddle(n, hands, legs):
    """Off the ground and helpless about it: every limb goes slowly round after the floor it can't find, no two together."""
    def live(f, k):
        c = TAU * f / n
        for h, l, o in (('L', 'l', 0.0), ('R', 'r', np.pi)):
            k[h + 'at'] = k[h + 'at'] + A(0.020 * cos(c + o), -0.070 * sin(c + o), 0.042 * cos(c + o)) * hands
            k[h + 'f'] = k[h + 'f'] + A(0, -0.25 * sin(c + o - 0.6), 0.18 * cos(c + o - 0.6)) * hands
            k[l + 'a'] = k[l + 'a'] + A(0, 0.056 * sin(c + o), 0.030 * max(0, cos(c + o))) * legs
            k[l + 'f'] = k[l + 'f'] + A(13 * sin(c + o - 0.7), 0, 0) * legs
        k['lean'] = k['lean'] + A(1.5 * sin(2 * c), 0, 3.0 * sin(c + 0.4)) * hands
        k['ch'] = k['ch'] + A(0, 4.0 * sin(c - 0.3), 0) * hands
        k['hd'] = k['hd'] + A(1.5 * sin(2 * c - 1.0), -2.0 * sin(c - 0.6), 0) * hands
    return live


add('Air', 72, [(0, AIR)], loop=True, air=True, live=paddle(72, 1.0, 1.0))


def dread(f, k):
    """Braced for it: hardly anything moves but what the air moves."""
    c = TAU * f / 58
    k['shup'] = k['shup'] + 0.0035 * sin(4 * c)
    k['shell'] = k['shell'] + A(1.2 * sin(4 * c + 0.8), 0, 1.6 * sin(2 * c))
    k['poke'] = k['poke'] + 0.005 * sin(c)
    k['lean'] = k['lean'] + A(0, 0, 2.2 * sin(c))
    k['tail'] = k['tail'] + A(4 * sin(4 * c - 1), 5 * sin(2 * c))
    for h, o in (('L', 0.0), ('R', 2.4)):
        k[h + 'at'] = k[h + 'at'] + A(0.006 * sin(2 * c + o), 0.004 * sin(2 * c + o), 0.014 * sin(2 * c + o))
    k['la'], k['ra'] = k['la'] + A(0, 0.010 * sin(2 * c), 0.004 * sin(4 * c)), k['ra'] - A(0, 0.010 * sin(2 * c), 0.004 * sin(4 * c))


add('Fall', 58, [(0, FALL)], loop=True, air=True, live=dread)
IN = S(hip=(0, 0, -0.030), lean=(18, 0, 0), sp=(12, 0, 0), ch=(10, 0, 0), nk=(6, 0, 0), hd=(24, 0, 0), poke=-0.150, shell=(4, 0, 0), tail=(-30, 0),
       L=('tuck', (0.200, -0.330, 0.520), dict(form=OPEN)), R=('tuck', (0.215, -0.300, 0.450), dict(form=OPEN)),
       la=(0.205, -0.080, 0.215), lf=(14, 6, 0), lw=1, lk=(0.7, -1, 0.1), ra=(0.205, -0.060, 0.210), rf=(18, 6, 0), rw=1, rk=(0.7, -1, 0.1))
add('FastFall', 26, [(0, IN)], loop=True, air=True, live=lambda f, k: k.update(shell=k['shell'] + A(0.8 * sin(TAU * f / 6.5), 0, 1.2 * sin(TAU * f / 13)), poke=k['poke'] + 0.003 * sin(TAU * f / 13)))
# snapped shut; the light bursts out of the split on his left and kicks him up and over to his right
BLOWN = S(hip=(0, 0, 0.030), lean=(-8, -10, 0), sp=(-5, -4, 0), ch=(-10, -8, 0), nk=(-6, 0, 0), hd=(-6, 6, 8), poke=0.052, shell=(5, 0, 0), headw=0.6,
          L=('brace', at(0.050, 0.010, 0.300), dict(form=OPEN)), R=('paddle', at(0.055, 0.050, 0.060), dict(form=OPEN)),
          la=(0.255, -0.045, 0.098), lf=(24, 10, 0), lw=1, lk=(0.5, -1, 0), ra=(0.225, 0.085, 0.110), rf=(44, 8, 0), rw=1, rk=(0.5, -1, 0))
add('DoubleJump', 30, [(0, key(IN, poke=-0.100)), (3, key(IN, poke=-0.155, hip=(0, 0, -0.045), shell=(6, 0, 0)), 'out'), (5.5, key(IN, poke=-0.150, hip=(0, 0, -0.045), turn=(0, 0, -4), shell=(6, 0, 0))), (8.5, key(BLOWN, turn=(-6, 0, -24)), 'out3'), (14, key(BLOWN, turn=(-3, 0, -20), poke=0.046, L=('brace', at(0.055, -0.010, 0.240), dict(form=OPEN)))),
    (22, key(AIR, turn=(4, 0, 7), hd=(6, 0, -6))), (30, AIR)], air=True)
# feet; then the shell (gear.swing brings it down late); then, last, the head
HIT = S(hip=(0, 0.030, -0.140), lean=(27, 0, 0), sp=(9, 0, 0), ch=(9, 0, 0), nk=(-4, 0, 0), hd=(17, 0, 0), poke=-0.092, L=('fist_', at(0.022, -0.060, -0.010), dict(c=0.7, form=OPEN)), R=('fist_', at(0.026, -0.030, -0.014), dict(c=0.7, form=OPEN)))
add('Land', 38, [(0, key(FALL, hip=(0, 0.004, -0.052), lean=(24, 0, 0), nk=(-10, 0, 0), poke=-0.060, **STAND)), (2.4, key(HIT, hip=(0, 0.024, -0.122), L=('hang', at(0.050, -0.070, 0.120), dict(form=OPEN)), R=('hang', at(0.055, -0.030, 0.110), dict(form=OPEN))), 'out'), (5, HIT), (8.5, key(HIT, hip=(0.004, 0.034, -0.148), lean=(31, 0, 0), poke=-0.098, hd=(20, 0, 0))),
    (17, S(hip=(0, 0.014, -0.050), lean=(10, 0, 0), sp=(3, 0, 0), ch=(3, 0, 0), nk=(-1, 0, 0), hd=(11, 0, 0), poke=-0.076, L=('fist_', at(0.004, -0.026, -0.006), dict(c=0.5, form=OPEN)), R=('fist_', at(0.008, -0.010, -0.008), dict(c=0.5, form=OPEN)))),
    (22, S(hip=(0, 0.002, -0.016), lean=(2, 0, 0), nk=(1, 0, 0), hd=(6, 0, 0), poke=-0.060)), (28, S(hip=(0, 0, -0.014), nk=(0, 0, 0), hd=(0, 0, 0), poke=0.026), 'out'), (38, key(G, hip=(0, 0, -0.008), poke=0.004))], live=grumble(26, 38, 5, hz=5))

STATES = {'idle': 'Idle', 'idleFidget': 'IdleFidget', 'walkSlow': 'Walk', 'walk': 'Stomp', 'crouchDown': 'CrouchDown', 'crouch': 'Crouch', 'crouchUp': 'CrouchUp', 'crawl': 'Crawl',
          'jumpSquat': 'JumpSquat', 'air': 'Air', 'djump': 'DoubleJump', 'fall': 'Fall', 'fastFall': 'FastFall', 'land': 'Land'}
