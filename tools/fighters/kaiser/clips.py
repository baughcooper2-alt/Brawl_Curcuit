"""Kaiser's clips. Each is (length in seconds, metres of ground in one loop or 0, loops, fn(t 0..1) -> pose)."""
import numpy as np

from anatomy import *
from poser import FOOT, PAW, in_chest, lerp, pose, settle, step, toe_bend

TAU = 2 * np.pi
sin = lambda t, ph=0.0: np.sin(TAU * (t + ph))
SD = (('.l', 1, 0.0), ('.r', -1, 0.5))


def legs(p, t, duty, stride, land, off, lift, width=0.0, toe_out=6, hold=0.25, swing=None, carry=0.55, phase=(0.0, 0.5), back=0.0, bow=0.12):
    for (s, m, _), ph in zip(SD, phase):
        y, z, pt = step(FOOT, t + ph, duty, stride, land, off, lift, hold=hold, swing_pitch=swing, carry=carry)
        p['ankle' + s] = A((0.092 + width) * m, 0.012 - (y - back), z)
        p['foot' + s] = A(pt, toe_out * m, 0)
        p['toes' + s] = toe_bend(pt, t + ph, duty)
        p['knee' + s] = A(bow * m, -1, 0)


def tail(p, t, lift, wag, sway=0.0, rate=1, ph=0.0):
    p['tail'] = np.array([[lift * (0.5 if i == 0 else 0.25) + sway * sin(rate * 2 * t, ph - 0.10 * i), wag * sin(rate * t, ph - 0.09 * i) * (0.6 + 0.3 * i)] for i in range(4)])


def pouches(p, t, amp, ph=0.0, rate=2):
    """They kick out just after each footfall and slap back."""
    b = lambda o: amp * (0.35 + 0.65 * sin(rate * t, ph + o))
    p['pouch'] = -np.array([b(0.0), b(-0.05), b(0.05), 0.9 * b(-0.1)])
    p['baton'] = 0.45 * amp * sin(rate * t, ph - 0.12)


def ears(p, back=0.0, out=0.0, t=0.0, flick=0.0, rate=2):
    for s, m, o in SD:
        p['ear' + s] = A(back + flick * sin(rate * t, 0.1 + 0.06 * m), out)


def recon(p, sweep=0.0, dip=0.0):
    """Goggles down over his eyes, their light out in front, trailing the head a little."""
    p['recon'] = 1.0
    p['beam_r'] = A(8 + dip, sweep, 0)


def scan(t, amp, hold=0.55):
    """A look to one side, held, then across to the other."""
    s = sin(t)
    return amp * np.sign(s) * abs(s) ** hold


def hand(p, s, at, fingers, palm, elbow, curl):
    """A hand placed on the standing body (left-hand numbers), carried by the chest."""
    m = A(1, 1, 1) if s == '.l' else MIRROR
    p['hand' + s] = in_chest(p, A(*at) * m)
    p['fingers' + s] = in_chest(p, A(*fingers) * m, True)
    p['palm' + s] = in_chest(p, A(*palm) * m, True)
    p['elbow' + s] = in_chest(p, A(*elbow) * m, True)
    p['curl' + s] = curl


SPRINT_STRIDE, SPRINT_DUTY = 0.28, 0.175


# =====================================================================================================================
def walk(t, rec=False):
    """A measured patrol walk: chest out, slow swing of the arms, ears up, his head turning one way then the other over two strides."""
    p = pose()
    c = (2 * t) % 1.0                                   # two strides a loop, one look each way
    legs(p, c, 0.62, 0.285, -20, 38, 0.030, width=-0.012, toe_out=9, hold=0.30)
    bob = np.cos(2 * TAU * (c - 0.06))
    p['hips'] = A(0.013 * sin(c, 0.04), 0, -0.022 - 0.0085 * bob)
    p['hips_r'] = A(1, -7 * np.cos(TAU * c), 2.6 * sin(c, 0.04))
    p['spine'] = A(-1.0, 5 * np.cos(TAU * c), -2.2 * sin(c, 0.04))
    p['chest'] = A(-2.5 + 0.8 * bob, 7.5 * np.cos(TAU * (c - 0.02)), -1.6 * sin(c, 0.02))
    p['neck'] = A(3, scan(t, 12), 0)
    p['head'] = A(1.5 - 1.2 * np.cos(2 * TAU * (c - 0.12)), scan(t, 34), -2.5 * sin(t))
    for s, m, o in SD:
        w = -np.cos(TAU * (c + o - 0.03))               # the arm swings against its own leg
        hand(p, s, (0.248, -0.030 - 0.085 * w, 0.402 + 0.020 * w * w + 0.012 * max(0, w)), (0.10, -0.22 - 0.40 * w, -1), (-1, 0.15, 0), (0.55, 1, 0.05), 0.72)
    ears(p, -6, 2, c, 2.0)
    tail(p, c, 6, 9, 1.5)
    pouches(p, c, 5, -0.10)
    return p


def recon_walk(t):
    """Stacked up: knees bent, back low, one hand out in front as if on the next man's shoulder, the light sweeping ahead."""
    p = pose()
    c = (2 * t) % 1.0
    legs(p, c, 0.68, 0.235, -9, 30, 0.030, width=0.016, toe_out=12, hold=0.40, bow=0.30)
    bob = np.cos(2 * TAU * (c - 0.06))
    p['hips'] = A(0.012 * sin(c, 0.03), 0.040, -0.082 - 0.004 * bob)
    p['hips_r'] = A(17, -5 * np.cos(TAU * c), 1.8 * sin(c, 0.03))
    p['spine'] = A(11, 2 * np.cos(TAU * c) + scan(t, 3), -1.2 * sin(c, 0.03))
    p['chest'] = A(8 + 0.6 * bob, 3 * np.cos(TAU * c) + scan(t, 5), 0)
    p['neck'] = A(-14, scan(t, 10), 0)
    p['head'] = A(5 - 0.6 * bob, scan(t, 36), -3 * sin(t))
    hand(p, '.l', (0.130, -0.285, 0.625 + 0.004 * bob), (0.05, -1, 0.20), (0, -0.10, -1), (0.8, 0.2, -0.9), 0.22)
    hand(p, '.r', (0.112, -0.155, 0.560 + 0.004 * bob), (-0.75, -0.75, 0.25), (-0.6, 0.55, -0.4), (0.9, 0.5, -0.8), 0.95)
    ears(p, 4, 4, c, 1.5)
    tail(p, c, -10, 5, 0.8)
    pouches(p, c, 3, -0.10)
    recon(p, scan(t - 0.02, 5))
    return p


def jog(t, rec=False):
    """A steady, upright trot: fists tucked at the chest, everything on his vest bouncing."""
    p = pose()
    legs(p, t, 0.40, 0.300, -12, 46, 0.062, width=-0.016, toe_out=5, hold=0.18, swing=58)
    air = np.cos(2 * TAU * (t - 0.205))                 # lowest with a foot under him, highest between steps
    p['hips'] = A(0.008 * sin(t, 0.06), 0, -0.027 - 0.024 * air)
    p['hips_r'] = A(5, -10 * np.cos(TAU * t), 2.5 * sin(t, 0.06))
    p['spine'] = A(1, 8 * np.cos(TAU * t), -2 * sin(t, 0.06))
    p['chest'] = A(1 + 1.6 * air, 11 * np.cos(TAU * (t - 0.02)), -1.0 * sin(t, 0.06))
    p['neck'] = A(-2, 0, 0)
    p['head'] = A(1.5 + 2.0 * np.cos(2 * TAU * (t - 0.27)), -1.5 * np.cos(TAU * t), 0)
    for s, m, o in SD:
        w = -np.cos(TAU * (t + o - 0.02))
        hand(p, s, (0.180 - 0.020 * w, -0.125 - 0.065 * w, 0.535 + 0.032 * w), (-0.26, -0.85, 0.42 + 0.20 * w), (-0.95, 0.25, -0.2), (0.55, 0.75, -0.75), 1.0)
    ears(p, 10, 2, t, 7.0)
    tail(p, t, 16, 12, 6)
    pouches(p, t, 17, -0.30)
    p['jaw'] = 3.0
    if rec:
        recon(p)
        p['beam_r'][0] += 1.5 * air
    return p


def sprint(t):
    """On all fours, a released dog: hind feet drive under him, the back uncoils, the paws reach and pull. Two moments off the floor."""
    p = pose()
    D, L = SPRINT_DUTY, SPRINT_STRIDE
    # hind feet, a beat apart, up on their toes
    for (s, m, _), ph in zip(SD, (0.05, -0.02)):
        y, z, pt = step(FOOT, t + ph, D, L, 22, 70, 0.050, mid=26, swing_pitch=100, hold=0.05, carry=0.50)
        p['ankle' + s] = A(0.098 * m, 0.012 + 0.185 - y, z)
        p['foot' + s] = A(pt, 6 * m, 0)
        p['toes' + s] = toe_bend(pt, t + ph, D)
        p['knee' + s] = A(0.42 * m, -1, 0.1)
    # coil: +1 gathered (all four under him), -1 stretched out flat
    coil = np.cos(TAU * (t - 0.02))
    rise = np.cos(2 * TAU * (t - 0.36))
    p['hips'] = A(0, 0.185 + 0.012 * coil, -0.112 + 0.008 * rise + 0.012 * coil)
    p['hips_r'] = A(73 - 17 * coil, 2.0 * sin(t), 0)
    p['spine'] = A(6 + 17 * coil, 0, 0)
    p['chest'] = A(5 + 14 * coil, -2.0 * sin(t), 0)
    p['neck'] = A(-24 - 8 * coil, 0, 0)
    p['head'] = A(17 + 5 * sin(t, 0.12), 0, 0)
    for (s, m, _), ph in zip(SD, (-0.47, -0.54)):
        u = (t + ph) % 1.0
        y, z, pt = step(PAW, u, D, L, 0, 62, 0.070, swing_pitch=75, hold=0.10, carry=0.55)
        p['hand' + s] = A(0.100 * m, -0.062 - y, z)
        c, q = np.cos(np.radians(pt)), np.sin(np.radians(pt))
        p['fingers' + s] = A(0.06 * m, -c, -q)
        p['palm' + s] = A(0, q, -c)
        p['elbow' + s] = A(0.35 * m, 1, 0.25)
        down = u < D
        k = (u - D) / (1 - D)
        p['curl' + s] = 0.10 if down else 0.10 + 0.55 * np.sin(np.pi * k) ** 2
        p['ext' + s] = max(0.0, pt) if down else 62 * max(0, 1 - 4 * k) ** 2
    for s, m, o in SD:
        p['ear' + s] = A(62 + 9 * sin(t, 0.15 + 0.05 * m), 5)
    p['tail'] = np.array([[(-22, -10, 4, 6)[i] + (9 + 5 * i) * sin(t, 0.42 - 0.10 * i), 3 * sin(t, -0.1 * i)] for i in range(4)])
    p['pouch'] = np.array([-9 + 9 * sin(2 * t, .1), -9 + 9 * sin(2 * t), -9 + 9 * sin(2 * t, .2), -12 * sin(2 * t, .1)])
    p['baton'] = 9 * sin(t, 0.2)
    p['jaw'] = 9 + 4 * sin(t, 0.3)
    return p


REST_SH = {'.l': SHOULDER, '.r': SHOULDER * MIRROR}


def recon_sprint(t):
    """Upright, so the goggles stay level: a hard, forward-leaning run."""
    p = pose()
    legs(p, t, 0.27, 0.360, 4, 56, 0.095, width=-0.022, toe_out=4, hold=0.12, swing=88, back=0.012)
    air = np.cos(2 * TAU * (t - 0.150))
    p['hips'] = A(0.006 * sin(t, 0.1), 0.022, -0.062 - 0.014 * air)
    p['hips_r'] = A(17, -13 * np.cos(TAU * (t + 0.03)), 2 * sin(t, 0.1))
    p['spine'] = A(7, 11 * np.cos(TAU * (t + 0.03)), 0)
    p['chest'] = A(5 + 1.5 * air, 15 * np.cos(TAU * (t + 0.02)), 0)
    p['neck'] = A(-14, 0, 0)
    p['head'] = A(6 + 1.2 * air, 0, 0)
    for s, m, o in SD:
        w = -np.cos(TAU * (t + o + 0.02))
        hand(p, s, (0.200 - 0.045 * max(0, w), -0.050 - 0.135 * w, 0.478 + 0.095 * max(0, w) + 0.012 * w), (-0.18, -0.75 - 0.2 * w, 0.15 + 0.75 * w), (-1, 0, 0), (0.50, 1, -0.60), 1.0)
    ears(p, 36, 3, t, 7)
    tail(p, t, 34, 9, 6)
    pouches(p, t, 15, -0.25)
    p['jaw'] = 4.0
    recon(p)
    return p


def crawl(t, rec=False):
    """Flat on his belly, chin just off the floor: opposite elbow and knee drawn up in turn, the body dragged after them."""
    p = pose()
    # (two strokes a loop, a left and a right)
    reach = 0.150
    p['hips'] = A(0.012 * sin(t, 0.05), 0.210, -0.296 + 0.005 * np.cos(2 * TAU * t))
    y1 = 8 * np.cos(TAU * (t - 0.02))
    p['hips_r'] = A(90, -y1 * 0.9, 0)
    p['spine'] = A(-5, 0, y1 * 0.9)
    p['chest'] = A(-9, 0, y1 * 0.6)
    p['neck'] = A(-42, 0, 0)
    p['head'] = A(9, 5 * np.cos(TAU * (t - 0.1)), 0)
    for s, m, o in SD:
        u = (t + o) % 1.0
        # the hand: planted while it pulls (first 60%), then slid forward low
        duty = 0.60
        if u < duty:
            f, up = 0.5 - u / duty, 0
        else:
            k = (u - duty) / (1 - duty)
            e = k * k * (3 - 2 * k)
            f, up = -0.5 + e, np.sin(np.pi * k)
        p['hand' + s] = A((0.155 + 0.030 * up) * m, -0.205 - reach * f, 0.052 + 0.020 * up)
        p['fingers' + s] = A(-0.30 * m, -1, -0.02 - 0.15 * up)
        p['palm' + s] = A(-0.15 * m, 0, -1)
        p['elbow' + s] = A(1.0 * m, 0.35, -0.02)
        p['curl' + s] = 0.05 + 0.35 * up
        p['ext' + s] = 8.0 * (1 - up)
        # the opposite knee: drawn up out to the side, then pushing him forward
        u = (t + o + 0.5) % 1.0
        if u < duty:
            f, up = 0.5 - u / duty, 0
        else:
            k = (u - duty) / (1 - duty)
            e = k * k * (3 - 2 * k)
            f, up = -0.5 + e, np.sin(np.pi * k)
        p['ankle' + s] = A((0.165 + 0.030 * (f + 0.5)) * m, 0.415 - reach * f, 0.060 + 0.008 * up)
        p['foot' + s] = A(6, 74 * m, -82 * m)
        p['knee' + s] = A(1.0 * m, -0.25, 0.02)
    for s, m, o in SD:
        p['ear' + s] = A(100 + 3 * sin(2 * t, 0.1), 4)
    p['tail'] = np.array([[(-40, -8, 8, 8)[i], 9 * sin(t, -0.1 * i)] for i in range(4)])
    p['pouch'] = np.array([0, 0, 0, 5 * sin(t)])
    p['press'] = 0.036                                  # his weight on the vest's pouches
    if rec:
        recon(p)
        p['beam_r'] = A(-2, 0, 0)
    return p


SPRINT_T, SPRINT_D = 0.35, SPRINT_STRIDE / SPRINT_DUTY
CLIPS = {
    'Kaiser_Walk': (1.90, 2 * 0.285 / 0.62, True, walk),
    'Kaiser_ReconWalk': (2.60, 2 * 0.235 / 0.68, True, recon_walk),
    # (two strides, as the walks are, so the game can blend a walk into a jog foot for foot)
    'Kaiser_Jog': (1.16, 0.600 / 0.40, True, lambda t: jog(2 * t % 1)),
    'Kaiser_ReconJog': (1.16, 0.600 / 0.40, True, lambda t: jog(2 * t % 1, True)),
    'Kaiser_Sprint': (SPRINT_T, SPRINT_D, True, sprint),
    'Kaiser_ReconSprint': ((0.360 / 0.27) / (0.85 * SPRINT_D / SPRINT_T), 0.360 / 0.27, True, recon_sprint),   # 15% slower over the ground
    'Kaiser_Crawl': (1.10, 0.150 / 0.60, True, crawl),
    'Kaiser_ReconCrawl': (1.10, 0.150 / 0.60, True, lambda t: crawl(t, True)),
}
