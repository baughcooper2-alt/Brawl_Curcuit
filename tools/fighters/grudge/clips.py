"""How Grudge gets about: walk, jog, sprint, crawl. Each is (length in seconds, metres of ground in one loop or 0, loops, fn(t 0..1) -> pose)."""
import numpy as np

from anatomy import *
from poser import FOOT, PAW, in_chest, pose, step, toe_bend

TAU = 2 * np.pi
sin = lambda t, ph=0.0: np.sin(TAU * (t + ph))
cos = lambda t, ph=0.0: np.cos(TAU * (t + ph))
SD = (('.l', 1, 0.0), ('.r', -1, 0.5))


def legs(p, t, duty, stride, land, off, lift, width=0.0, toe_out=10, hold=0.25, swing=None, carry=0.55, back=0.0, bow=0.45):
    for s, m, ph in SD:
        y, z, pt = step(FOOT, t + ph, duty, stride, land, off, lift, hold=hold, swing_pitch=swing, carry=carry)
        p['ankle' + s] = A((ANKLE[0] + width) * m, ANKLE[1] - (y - back), z)
        p['foot' + s] = A(pt, toe_out * m, 0)
        p['toes' + s] = toe_bend(pt, t + ph, duty)
        p['knee' + s] = A(bow * m, -1, 0)


def hand(p, s, at, fingers, palm, elbow, curl):
    """A hand placed on the standing body (left-hand numbers), carried by the chest."""
    m = A(1, 1, 1) if s == '.l' else MIRROR
    p['hand' + s] = in_chest(p, A(*at) * m)
    p['fingers' + s] = in_chest(p, A(*fingers) * m, True)
    p['palm' + s] = in_chest(p, A(*palm) * m, True)
    p['elbow' + s] = in_chest(p, A(*elbow) * m, True)
    p['curl' + s] = curl


def loose(p, t, amp, ph=0.0, rate=2, hair=1.0):
    """Mohawk, jacket and honey jar, each a beat behind the footfalls."""
    h = sin(rate * t, ph)
    p['hair'] = np.array([[-amp * hair * sin(rate * t, ph - 0.05 * i) * (0.7 + 0.25 * i), 0.5 * amp * hair * sin(rate * t / 2, ph - 0.05 * i)] for i in range(3)])
    p['flap'] = np.array([amp * (0.8 + 0.9 * sin(rate * t, ph - 0.08)), amp * (0.8 + 0.9 * sin(rate * t, ph - 0.02))])
    p['jar'] = A(1.1 * amp * h, 0.9 * amp * sin(rate * t / 2, ph))


# =====================================================================================================================
def walk(t):
    """A swaggering stomp: wide, heavy steps, each shoulder rolled over its own planted foot, claws hanging and clicking as they fall."""
    p = pose()
    c = (2 * t) % 1.0
    legs(p, c, 0.60, 0.250, -26, 34, 0.052, width=0.026, toe_out=20, hold=0.42)
    drop = cos(2 * c, -0.10)                                      # (down hard just after each foot lands)
    side = sin(c, 0.03)
    p['hips'] = A(0.026 * side, 0.004, -0.044 - 0.013 * drop)
    p['hips_r'] = A(6, -8 * cos(c), 5.0 * side)
    p['spine'] = A(3 + 1.5 * drop, 5 * cos(c), -3.0 * side)
    p['chest'] = A(2 + 2.0 * drop, 13 * cos(c, -0.02), 7.0 * side)
    p['neck'] = A(-4, 0, 0)
    p['head'] = A(5 + 2.5 * cos(2 * c, -0.17), -5 * cos(c), 3.5 * side)
    for s, m, o in SD:
        w = -cos(c, o - 0.03)
        tap = max(0.0, cos(2 * c, -0.13)) ** 8                    # (the claws rattle together as the foot lands)
        hand(p, s, (0.268 + 0.012 * drop, -0.060 - 0.085 * w, 0.392 + 0.018 * w * w + 0.012 * max(0, w)), (0.02, -0.40 - 0.35 * w, -0.95), (-0.45, 0.65, -0.35), (1, 0.55, 0.30), 0.12 + 0.26 * tap)
    p['ear.l'] = p['ear.r'] = A(4 * drop, 3)
    loose(p, c, 6.5, -0.16)
    return p


def jog(t):
    """A low, scrappy scurry: turned a little side-on, the front claw up and the back one cocked, ready to swing at any step."""
    p = pose()
    legs(p, t, 0.42, 0.262, -6, 44, 0.060, width=0.012, toe_out=12, hold=0.20, swing=56)
    air = cos(2 * t, -0.42)
    p['hips'] = A(0.010 * sin(t, 0.06), 0.022, -0.082 - 0.016 * air)
    p['hips_r'] = A(23, -13 - 6 * cos(t), 3.5 * sin(t, 0.06))
    p['spine'] = A(7, -4 + 5 * cos(t), -2.5 * sin(t, 0.06))
    p['chest'] = A(5 + 2.5 * air, -8 + 9 * cos(t, -0.02), -2 * sin(t, 0.06))
    p['neck'] = A(-14, 8, 0)
    p['head'] = A(6 + 2.0 * cos(2 * t, -0.54), 1 - 1.5 * cos(t), -3)
    w = cos(t, -0.02)
    hand(p, '.l', (0.245, -0.240 + 0.030 * w, 0.640 + 0.020 * w + 0.012 * air), (-0.05, -0.85, -0.45), (-0.15, 0.50, -0.85), (1, 0.30, 0.10), 0.22 + 0.06 * sin(2 * t))
    hand(p, '.r', (0.292, 0.012 + 0.055 * w, 0.520 - 0.018 * w + 0.012 * air), (0.35, -0.60, -0.55), (-0.30, 0.55, -0.70), (1, 0.55, 0.45), 0.30 + 0.06 * sin(2 * t, 0.2))
    p['ear.l'] = p['ear.r'] = A(16 + 6 * sin(2 * t, 0.1), 2)
    loose(p, t, 11, -0.30)
    p['jaw'] = 2.0
    return p


SPRINT_STRIDE, SPRINT_DUTY = 0.235, 0.20


def sprint(t):
    """All fours, head down like a battering ram, her shoulders pumping over her claws."""
    p = pose()
    D, L = SPRINT_DUTY, SPRINT_STRIDE
    for (s, m, _), ph in zip(SD, (0.06, -0.03)):
        y, z, pt = step(FOOT, t + ph, D, L, 18, 66, 0.044, mid=22, swing_pitch=92, hold=0.05, carry=0.50)
        p['ankle' + s] = A(0.112 * m, 0.200 - y, z)
        p['foot' + s] = A(pt, 10 * m, 0)
        p['toes' + s] = toe_bend(pt, t + ph, D)
        p['knee' + s] = A(0.75 * m, -1, 0.1)
    coil = cos(t, -0.02)
    rise = cos(2 * t, -0.72)
    p['hips'] = A(0.006 * sin(t), 0.150 + 0.014 * coil, -0.120 + 0.010 * rise + 0.012 * coil)
    p['hips_r'] = A(74 - 13 * coil, 3.0 * sin(t), 3 * sin(t))
    p['spine'] = A(4 + 13 * coil, 0, 0)
    p['chest'] = A(4 + 11 * coil, -3.0 * sin(t), 5 * sin(t, 0.1))
    p['neck'] = A(-2 - 4 * coil, 0, 0)
    p['head'] = A(47 + 4 * sin(t, 0.12), 0, 2 * sin(t))                # (brow first)
    for (s, m, _), ph in zip(SD, (-0.45, -0.56)):
        u = (t + ph) % 1.0
        y, z, pt = step(PAW, u, D, L, 0, 58, 0.066, swing_pitch=70, hold=0.10, carry=0.55)
        p['hand' + s] = A(0.150 * m, -0.175 - y, z)
        c, q = np.cos(np.radians(pt)), np.sin(np.radians(pt))
        p['fingers' + s] = A(0.05 * m, -c, -q)
        p['palm' + s] = A(0, q, -c)
        p['elbow' + s] = A(1.0 * m, 0.55, 0.35)
        down = u < D
        k = (u - D) / (1 - D)
        p['curl' + s] = 0.06 if down else 0.06 + 0.42 * np.sin(np.pi * k) ** 2
        p['ext' + s] = max(0.0, pt) if down else 58 * max(0, 1 - 4 * k) ** 2
    for s, m, o in SD:
        p['ear' + s] = A(44 + 8 * sin(t, 0.15 + 0.05 * m), 3)
    loose(p, t, 14, 0.20, rate=1, hair=0.9)
    p['jaw'] = 3 + 2 * sin(t, 0.3)
    return p


def crawl(t):
    """Belly down in a trench of her own: one claw digs in ahead and drags her through, the other flicks its dirt out behind her."""
    p = pose()
    reach = 0.135
    p['hips'] = A(0.014 * sin(t, 0.05), 0.160, -0.255 + 0.006 * cos(2 * t))
    yw = 10 * cos(t, -0.02)
    p['hips_r'] = A(86, -yw * 0.9, 0)
    p['spine'] = A(-5, 0, yw * 0.8)
    p['chest'] = A(-8, 0, yw * 0.8)
    p['neck'] = A(-30, 0, 0)
    p['head'] = A(20 + 3 * cos(2 * t, -0.1), 6 * cos(t, -0.1), 3 * sin(t))
    duty = 0.50
    for s, m, o in SD:
        u = (t + o) % 1.0
        if u < duty:                                              # digging in and hauling back
            f, up, fl = 0.5 - u / duty, 0.0, 0.0
        else:
            k = (u - duty) / (1 - duty)
            e = k * k * (3 - 2 * k)
            f, up = -0.5 + e, np.sin(np.pi * k)
            fl = np.exp(-((k - 0.16) / 0.13) ** 2)               # (the flick: palm turned up and out behind)
        p['hand' + s] = A((0.205 + 0.050 * up + 0.030 * fl) * m, -0.190 - reach * f + 0.050 * fl, 0.066 + 0.055 * up)
        p['fingers' + s] = A((0.05 + 0.55 * fl) * m, -1 + 1.2 * fl, -0.45 * (1 - up) - 0.10 + 0.2 * fl)
        p['palm' + s] = A((0.0 - 0.1 * fl) * m, 0.35 + 0.2 * fl, -1 + 0.7 * fl)
        p['elbow' + s] = A(1.0 * m, 0.45, 0.25)
        p['curl' + s] = 0.34 * (1 - up) + 0.08
        p['ext' + s] = 0.0
        u = (t + o + 0.5) % 1.0
        if u < 0.6:
            f, up = 0.5 - u / 0.6, 0
        else:
            k = (u - 0.6) / 0.4
            f, up = -0.5 + k * k * (3 - 2 * k), np.sin(np.pi * k)
        p['ankle' + s] = A((0.185 + 0.030 * (f + 0.5)) * m, 0.320 - 0.115 * f, 0.070 + 0.010 * up)
        p['foot' + s] = A(10, 66 * m, -66 * m)
        p['knee' + s] = A(1.0 * m, -0.30, 0.05)
    for s, m, o in SD:
        p['ear' + s] = A(52 + 5 * sin(2 * t, 0.1), 3)
    loose(p, t, 4, 0.1)
    return p


CLIPS = {
    'Grudge_Walk': (1.80, 2 * 0.250 / 0.60, True, walk),
    # (two strides, as the walk is, so the game can blend one into the other foot for foot)
    'Grudge_Jog': (0.98, 2 * 0.262 / 0.42, True, lambda t: jog(2 * t % 1)),
    'Grudge_Sprint': (0.33, SPRINT_STRIDE / SPRINT_DUTY, True, sprint),
    'Grudge_Crawl': (0.94, 0.135 / 0.50, True, crawl),
}
