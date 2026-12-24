"""Scourge's clips. STANCE is the key art's own pose, fitted to it through its camera (feet planted wide, chest turned to the enemy, the anchor's
point on the floor beside him, his coat flung back): his idle and the pose everything starts from."""
from anatomy import *
from motion import base, clip, key
from gear import STEEL
from poser import FOOT, Pad, step, toe_bend

STANCE = key(base(), hip=A(0.022, -0.032, -0.024), lean=A(2, 0, 0), sp=A(-19, 3, 15.5), ch=A(2.5, -11, -4), nk=A(26, 4, -10), hd=A(-1, 11.5, 3),
             la=A(0.150, -0.095, 0.085), ra=A(0.152, 0.075, 0.085), lf=A(0, 16, 0), rf=A(0, 48, 0), lk=A(0.45, -1, 0), rk=A(0.9, -0.8, 0),
             R=('hang', (0.383, 0.064, 0.553), dict(f=(0.093, 0.073, -0.977), p=(-1, 0, -0.1), e=(0.746, 0.594, 0.18))),
             L=('hang', (0.350, 0.215, 0.620), dict(f=(0.05, 0.35, -1), p=(-1, 0, -0.1), e=(0.301, 1.082, -0.171))), fl=60, wind=A(4.0, 2.0, 0.4))


TIP = A(0.484, -0.018)                                         # where the anchor's point stands beside him


# --- Loops: posed a frame at a time ------------------------------------------------------------------------------------------
# (t runs 0 to 1. Each part of him is a few frames later than the one that carries it: hips, waist, chest, neck, free arm.)
def looped(n, fn, travel=0.0):
    c = clip(n, [(f, fn(f / n), 'lin') for f in range(n)], loop=True)
    return c[0], travel, True, c[3]


wave = lambda t: np.sin(TAU * t)
swell = lambda t, skew=0.35: np.sin(TAU * t + skew * np.sin(TAU * t))              # (drops faster than it gathers)


def beat(t, at, w):
    """1 at `at`, gone `w` either side of it, round the loop."""
    d = (t - at + 0.5) % 1.0 - 0.5
    return np.cos(np.clip(d / w, -1, 1) * np.pi) * 0.5 + 0.5


def curls(t, base_, amp, lag=0.09):
    """The free tentacle's curl, a wave running down it."""
    return A(*[b + a * wave(t - lag * i) for i, (b, a) in enumerate(zip(base_, amp))])


def idle(t):
    """The key art's stance on a deck that rolls: three swells a loop, no two the same size, the anchor's point left where it stands."""
    n = 3
    size = lambda late: 1.0 + 0.20 * wave(t - late / 300 + 0.10) + 0.10 * wave(2 * (t - late / 300) + 0.35)
    s = lambda late: swell(n * (t - late / 300)) * size(late)                       # (late: in frames)
    side = lambda late: wave(2 * (t - late / 300) + 0.20)
    S = STANCE
    # (weight right over the front boot, sunk into that knee; then up, over, and back onto his heels)
    k = key(S, hip=S['hip'] + A(0.018 * side(0), 0.002 - 0.050 * s(0), -0.018 - 0.022 * s(0) ** 2 - 0.016 * s(0)),
            lean=S['lean'] + A(3.6 * s(4), 2.0 * side(6), 2.6 * side(2)), sp=S['sp'] + A(-3.6 * s(1) + 3.6 * s(20), 0, -3.0 * side(10)),
            ch=S['ch'] + A(5.0 * s(15), 5.0 * s(18), -2.4 * side(18)), nk=S['nk'] + A(-4.0 * s(18), -2.0 * s(22), 0), hd=S['hd'] + A(4.0 * s(28), -2.0 * s(24), 2.4 * side(24)),
            plant=1.0, Rtip=TIP, heft=0.5, fl=60 + 9 * s(30), wind=S['wind'] * (1 + 0.35 * s(12)))
    k['Lat'] = S['Lat'] + A(0.016 * side(26), 0.040 * s(28), 0.014 * s(20))
    k['Lf'] = S['Lf'] + A(0.08 * side(30), 0.32 * s(34), 0)
    k['Lt'] = curls(n * t - 0.30, S['Lt'], (3, 5, 7, 9, 11))
    k['Ls'] = curls(2 * t, (0, 0, 0, 0, 0), (2, 3, 4, 5, 6))
    k['blink'] = max(beat(t, 0.395, 0.018), beat(t, 0.90, 0.018), beat(t, 0.935, 0.016))
    return k


SABATON = Pad(*STEEL)


def feet(k, t, l, r, back=0.0):
    """Both boots through a step (the right one is steel: no bend at the toe): each side (lands at, share of the loop it's down, its stride, tips as it lands / leaves, lift, how far out, turned out)."""
    for n, pad, (at, duty, stride, land, off, lift, out, turn) in (('l', FOOT, l), ('r', SABATON, r)):
        y, z, pt = step(pad, t - at, duty, stride, land, off, lift)
        k[n + 'a'], k[n + 'f'], k[n + 't'], k[n + 'k'] = A(out, back - y, z), A(pt, turn, 0), toe_bend(pt, t - at, duty) * (n == 'l'), A(0.22, -1, 0)
    return k


WALK = 0.80                                                    # metres a loop


def walk(t):
    """The anchor is winning: he drops onto his right boot and stays there, then heaves himself up and over onto a quick left step."""
    R_ = 0.46
    drop, late, last = beat(t, 0.585, 0.24), beat(t, 0.625, 0.26), beat(t, 0.675, 0.28)      # hips, chest, head
    light, heave = beat(t, 0.10, 0.14), beat(t, 0.93, 0.17)
    k = key(base(), hip=A(0.002 + 0.028 * np.cos(TAU * (t - 0.20)), -0.004 + 0.018 * wave(t - 0.35), -0.038 - 0.056 * drop - 0.018 * light + 0.018 * heave),
            lean=A(4 + 5 * heave, -13 - 7 * np.cos(TAU * t), -4 - 6 * drop + 4 * light), sp=A(-7 + 8 * late, 1 + 3 * np.cos(TAU * (t - 0.05)), -4 - 8 * late),
            ch=A(4 + 6 * last - 3 * heave, -3 + 5 * np.cos(TAU * (t - 0.08)), -6 - 9 * late), nk=A(17 - 6 * last, 5, 8 + 9 * late), hd=A(-2 + 4 * last, 1.5 * wave(t), -2 - 5 * last),
            fl=26 + 8 * wave(t - 0.2), wind=A(0, 5.5, 0.6))
    feet(k, t, (0.0, 0.58, WALK * 0.58, -18, 34, 0.052, 0.098, 14), (R_, 0.62, WALK * 0.62, -8, 24, 0.030, 0.112, 26))
    haul = beat(t, 0.02, 0.22)
    k.update(key(k, R=('hang', (0.318 - 0.012 * haul, 0.118 + 0.040 * haul - 0.02 * late, 0.505 - 0.010 * late), dict(f=(0.12, 0.62, -0.78), p=(-1, 0, -0.1), e=(0.6, 0.9, 0.1)))))
    sw = np.cos(TAU * (t - 0.60))                               # (the free arm goes with his right boot, late)
    k.update(key(k, L=('hang', (0.325, 0.050 - 0.105 * sw, 0.590 + 0.016 * sw * sw), dict(f=(0.10, -0.10 - 0.42 * np.cos(TAU * (t - 0.68)), -1), p=(-1, 0, -0.1), e=(0.55, 1, 0)))))
    k['Lt'] = curls(t - 0.42, (10, 14, 20, 26, 32), (5, 8, 11, 14, 17))
    k['blink'] = beat(t, 0.60, 0.05)
    return k


TRUDGE = 1.12


def jog(t):
    """A trudge: bent into the load, knees high, every boot stamped, the anchor hauled along behind at the end of his arm."""
    R_ = 0.48
    dl, dr = beat(t, 0.115, 0.17), beat(t, 0.60, 0.20)
    drop, late, last = dl * 0.75 + dr, 0.75 * beat(t, 0.165, 0.19) + beat(t, 0.655, 0.22), 0.75 * beat(t, 0.22, 0.20) + beat(t, 0.71, 0.23)
    k = key(base(), hip=A(0.026 * np.cos(TAU * (t - 0.17)), 0.016 - 0.024 * (beat(t, 0.38, 0.2) + beat(t, 0.88, 0.2)), -0.056 - 0.060 * drop),
            lean=A(20 - 5 * drop, -14 - 9 * np.cos(TAU * t), 4 * np.cos(TAU * (t - 0.15)) - 2), sp=A(5 + 6 * late, 1 + 4 * np.cos(TAU * (t - 0.05)), -3 * np.cos(TAU * (t - 0.15)) - 2),
            ch=A(4 + 8 * last, -8 + 9 * np.cos(TAU * (t - 0.09)), -4 - 3 * beat(t, 0.65, 0.25)), nk=A(-4 - 7 * last, 8, 4), hd=A(5 + 5 * last, 1, -2),
            fl=16 + 6 * wave(2 * t), wind=A(0, 10, 0.8))
    feet(k, t, (0.0, 0.46, TRUDGE * 0.46, -10, 42, 0.125, 0.098, 12), (R_, 0.47, TRUDGE * 0.47, -4, 30, 0.100, 0.110, 20))
    jerk = beat(t, 0.90, 0.20) + 0.7 * beat(t, 0.40, 0.18)       # (each push-off hauls the arm straight)
    k.update(key(k, R=('back', (0.268, 0.025 + 0.050 * jerk, 0.500 + 0.010 * jerk), dict(f=(0.12, -0.06 + 0.10 * jerk, -1.0), p=(-1, 0.1, -0.15), e=(0.75, 0.6, 0.2)))))
    sw = np.cos(TAU * (t - 0.55))
    k.update(key(k, L=('guard', (0.300, -0.070 - 0.150 * sw, 0.600 + 0.045 * sw), dict(f=(0.02, -0.62 - 0.45 * np.cos(TAU * (t - 0.63)), -0.62 + 0.35 * sw), p=(-1, 0, -0.1), e=(0.6, 1, -0.1)))))
    k['Lt'] = curls(t - 0.40, (12, 16, 22, 28, 34), (7, 10, 13, 16, 20))
    return k


SPRINT = 1.66
SLUNG = dict(f=(0.10, 0.95, -0.24), p=(-0.95, 0.10, 0.10), e=(0.85, -0.15, -0.8))      # the anchor over his shoulder, its head hanging down his back


def sprint(t):
    """The anchor slung over his shoulder, bowed under it: a heavy right boot, a light left one, his free tentacle flung out for balance."""
    R_ = 0.48
    dl, dr = beat(t, 0.10, 0.17), beat(t, 0.60, 0.19)
    fly = 0.8 * beat(t, 0.41, 0.15) + beat(t, 0.91, 0.17)
    drop, late, last = 0.6 * dl + dr, 0.6 * beat(t, 0.17, 0.19) + beat(t, 0.67, 0.21), 0.6 * beat(t, 0.24, 0.2) + beat(t, 0.74, 0.22)
    k = key(base(), hip=A(0.020 * np.cos(TAU * (t - 0.15)), -0.006, -0.058 - 0.046 * drop + 0.040 * fly),
            lean=A(23 - 4 * drop, -16 - 13 * np.cos(TAU * t), 4 * np.cos(TAU * (t - 0.12)) - 2), sp=A(7 + 5 * late, 3 + 7 * np.cos(TAU * (t - 0.04)), -3 * np.cos(TAU * (t - 0.12))),
            ch=A(5 + 7 * last, -2 + 13 * np.cos(TAU * (t - 0.08)), -5 - 3 * beat(t, 0.66, 0.25)), nk=A(-8 - 6 * last, 9, 4), hd=A(4 + 4 * last, 2, -2),
            fl=10, wind=A(0, 21, 1.5), heft=0.45)
    feet(k, t, (0.0, 0.29, SPRINT * 0.29, 0, 66, 0.165, 0.080, 8), (R_, 0.31, SPRINT * 0.31, 2, 40, 0.135, 0.090, 14), back=0.01)
    thud = late
    k.update(key(k, R=('guard', (0.205, -0.135, 0.880 - 0.018 * thud + 0.014 * fly), dict(f=tuple(A(*SLUNG['f']) + A(0, 0, 0.16 * fly - 0.05 * thud)), p=SLUNG['p'], e=SLUNG['e']))))
    sw = np.cos(TAU * (t - 0.52))
    k.update(key(k, L=('guard', (0.335, -0.010 - 0.215 * sw, 0.665 + 0.060 * sw), dict(f=(0.30, -0.45 - 0.75 * np.cos(TAU * (t - 0.60)), -0.45 + 0.35 * sw), p=(-1, 0, -0.3), e=(0.7, 0.9, 0.1)))))
    k['Lt'] = curls(t - 0.36, (8, 12, 18, 24, 30), (8, 12, 16, 20, 24))
    return k



def rig_check():
    """Not a move: throws every joint and hanging thing about, to see the rig hold together."""
    calm = key(STANCE, fl=0, wind=A(0, 0, 0))
    left, right = key(calm, hd=A(-6, 62, 0), nk=A(20, 20, -8)), key(calm, hd=A(-6, -48, 0), nk=A(20, -20, 0))
    crouch = key(calm, hip=A(0, 0.02, -0.170), lean=A(16, 0, 0), sp=A(4, 0, 0), ch=A(14, 0, 0), nk=A(-6, 0, 0), hd=A(4, 0, 0),
                 R=('hang', (0.36, 0.20, 0.62), dict(f=(0.35, 0.65, -0.75), p=(-1, 0, -0.1), e=(0.5, 1, 0.3))), L=('hang', (0.36, 0.20, 0.62), dict(f=(0.35, 0.65, -0.75), p=(-1, 0, -0.1), e=(0.5, 1, 0.3))))
    up = key(calm, hip=A(0, 0, 0.045), lean=A(-4, 0, 0), sp=A(-10, 0, 0), ch=A(-14, 0, 0), nk=A(4, 0, 0), hd=A(-16, 0, 0), R=('up', (0.30, -0.06, 1.12)), L=('up', (0.30, -0.06, 1.12)))
    wind_ = key(calm, hip=A(0, 0.03, -0.05), lean=A(4, -24, 0), sp=A(0, -24, 0), ch=A(6, -26, 0), nk=A(0, 20, 0), hd=A(0, 8, 0),
                R=('wide', (0.44, 0.24, 0.80)), L=('reach', (0.20, -0.36, 0.78)))
    swung = key(calm, hip=A(0, -0.05, -0.06), lean=A(6, 28, 0), sp=A(4, 26, 0), ch=A(8, 28, 0), nk=A(0, -22, 0), hd=A(0, -6, 0),
                R=('reach', (0.10, -0.40, 0.74)), L=('back', (0.40, 0.30, 0.74)))
    kick = key(calm, hip=A(-0.03, 0.02, 0.0), lean=A(-10, 0, 0), sp=A(4, 0, 0), ch=A(8, 0, 0), la=A(0.13, -0.42, 0.52), lw=0.0, lf=A(-24, 6, 0), R=('hang', (0.42, 0.10, 0.62)), L=('guard', (0.24, -0.24, 0.76)))
    return clip(270, [(0, calm), (18, left, 'out3'), (36, right, 'io'), (52, left, 'io'), (72, calm), (92, crouch, 'io'), (104, up, 'out3'), (132, up), (152, wind_, 'io'), (164, swung, 'out3'), (186, swung),
                      (208, kick, 'out'), (222, kick), (236, crouch, 'in'), (270, calm)])


def tendril_check():
    """Not a move either: his head and body at everyday speed, to see the weight of his face tendrils."""
    calm = key(STANCE, fl=0, wind=A(0, 0, 0))
    left, right = key(calm, hd=A(-2, 40, 2)), key(calm, hd=A(-2, -22, 2))
    down, up = key(calm, hd=A(20, 11, 3), nk=A(32, 4, -10)), key(calm, hd=A(-16, 11, 3))
    low, high = key(calm, hip=STANCE['hip'] + A(0, 0, -0.060)), key(calm, hip=STANCE['hip'] + A(0, 0, 0.100), sp=A(-22, 3, 14))
    land = key(calm, hip=STANCE['hip'] + A(0, 0, -0.095), lean=A(8, 0, 0), sp=A(-14, 3, 15))
    return clip(420, [(0, calm), (24, calm), (54, left, 'io'), (84, left), (120, right, 'io'), (150, right), (174, calm, 'io'), (194, down, 'io'), (222, up, 'io'), (244, calm, 'io'), (262, low, 'io'), (276, high, 'out'),
                      (290, land, 'in'), (320, calm, 'io'), (356, calm), (364, left, 'out3'), (420, left)])


def tendril_idle():
    """The rest of him held still, on a loop: only his tendrils live. (His real idle comes with his basic clips.)"""
    calm = key(STANCE, wind=A(0, 0, 0))
    return clip(480, [(0, calm), (480, calm)], loop=True)


CLIPS = {'Scourge_Idle': looped(300, idle), 'Scourge_Walk': looped(84, walk, WALK), 'Scourge_Jog': looped(48, jog, TRUDGE), 'Scourge_Sprint': looped(22, sprint, SPRINT)}
# for looking at the rig and the tendrils by themselves: baked only when asked for by name (kit/animate.py), never into the game's file
CHECKS = {'Scourge_RigCheck': rig_check(), 'Scourge_TendrilCheck': tendril_check(), 'Scourge_TendrilIdle': tendril_idle()}
