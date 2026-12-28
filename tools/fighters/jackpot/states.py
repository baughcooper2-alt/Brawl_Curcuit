"""Jackpot's states: his stance, how he gets about, and everything that isn't a move (his moves are in acts.py). What each is meant
to say: docs/jackpot-motion.md. How a key pose reads: kit/motion.py; what he holds: gear.py (card_r, chip, ring, hat, tail ...)."""
import numpy as np

from anatomy import *
from motion import STYLES, base, clip, grip, key
import gear
from poser import FOOT, M, PAW, in_chest, pose, step, toe_bend, torso

TAU = 2 * np.pi
sin, cos = np.sin, np.cos
W = dict(w=1.0)
w = lambda **k: dict(k, w=1.0)
Z = float(ANKLE[2])                                       # how high his ankle is, standing
STYLES.update({                 # fingers point, palm faces, elbow sticks out, curl
    'deal': ((0.12, -0.88, 0.28), (-0.30, 0.25, 0.92), (0.65, 0.75, -0.30), 0.18),        # palm up, as if showing you the card
    'hide': ((-0.88, 0.30, -0.25), (0.05, 0.95, 0.10), (1, 0.55, 0.05), 0.35),            # behind his back
    'show': ((0.86, -0.25, 0.22), (0.05, -0.55, 0.82), (0.35, 0.90, -0.35), 0.08),        # thrown wide, palm to the crowd
    'brim': ((-0.55, -0.30, 0.78), (-0.72, 0.32, -0.58), (1, -0.10, -0.35), 0.50),        # finger and thumb on the brim of his hat
    'flick': ((0.02, -1, 0.10), (-0.55, 0.05, -0.82), (0.75, 0.45, -0.50), 0.10),         # the wrist's just let go
    'paw': ((0.02, -0.82, -0.52), (0.0, 0.50, -0.85), (0.85, 0.55, 0.20), 0.38),          # a raccoon's hooked fingers
    'loose': ((0.15, -0.30, -0.94), (-0.95, -0.20, -0.05), (0.75, 0.85, 0.10), 0.30),
    'coat': ((-0.75, -0.55, 0.30), (-0.25, 0.92, 0.10), (0.95, 0.10, -0.40), 0.45),       # on his lapel
})
C = {}
_key = key


def key(b, **k):
    """A hand given the 'brim' style really goes to the brim (gear.onhat)."""
    q = _key(b, **k)
    for u in 'LR':
        if u in k and u + 'hat' not in k:
            q[u + 'hat'] = 1.0 if k[u][0] == 'brim' else 0.0
    return q


B = base()
# --- the stance: weight back on one leg, hip out, one shoulder to you; a card in the open hand, the other hand out of sight -------------
G = key(B, hip=(0.026, 0.024, -0.040), lean=(3, 24, -5), sp=(5, 4, 3), ch=(5, 6, 4), nk=(0, -10, 0), hd=(6, -12, 6),
        R=('deal', (0.215, -0.205, 0.585)), L=('hide', (0.115, 0.140, 0.545)), card_r=1,
        la=(0.128, 0.078, Z), lf=(0, 38, 0), lk=(0.55, -1, 0), ra=(0.128, -0.092, Z), rf=(0, 10, 0), rk=(0.35, -1, 0), tail=(10, 14), tcurl=10)
S = lambda **k: key(G, **k)
N = lambda **k: key(G, **{"card_r": 0, **k})                     # with nothing in his hand
STAND = {n: G[n] for n in ('la', 'lf', 'lk', 'lw', 'lt', 'ra', 'rf', 'rk', 'rw', 'rt')}


def add(name, total, keys, **kw):
    C['Jackpot_' + name] = clip(total, keys, **kw)


def still(f, k):
    """He breathes with his shoulders and rocks on his hip; the card walks over his knuckles; the tail sways on its own time."""
    u = TAU * f / 132
    s = sin(u)
    k['hip'] = k['hip'] + A(0.010 * sin(u - 0.4), 0, 0.008 * s - 0.003)
    k['lean'] = k['lean'] + A(0, 1.5 * sin(u - 0.7), 1.6 * sin(u - 0.4))
    k['ch'] = k['ch'] + A(-2.6 * sin(u - 0.4), 1.5 * sin(u - 0.9), -1.2 * sin(u - 0.4))
    k['hd'] = k['hd'] + A(2.0 * sin(u - 1.1), 2.5 * sin(u - 1.4), 1.6 * sin(u - 1.3))
    k['Rat'] = k['Rat'] + A(0.006 * sin(u - 1.0), 0.008 * sin(2 * u), 0.014 * sin(u - 0.9))
    q = (f % 66) / 66
    e = np.clip((q - 0.30) / 0.52, 0, 1)
    e = e * e * (3 - 2 * e)
    k['card_rt'] = A(360 * e, 0, 14 * sin(np.pi * e))
    k['card_ro'] = A(0.012 * sin(np.pi * e), 0, 0.020 * sin(2 * np.pi * e))
    k['Rform'][:3, 0] = 16 * np.array([sin(np.pi * np.clip(1.6 * e - 0.3 * i, 0, 1)) for i in range(3)])
    k['wag'] = 16.0


def breathe(n, amp=1.0):
    def live(f, k):
        s = sin(TAU * f / n)
        k['hip'] = k['hip'] + A(0, 0, 0.006 * amp * s)
        k['ch'] = k['ch'] + A(-1.8 * amp * sin(TAU * f / n - 0.4), 0, 0)
        k['hd'] = k['hd'] + A(1.2 * amp * sin(TAU * f / n - 0.9), 0, 0)
        k['tail'] = k['tail'] + A(3, 7) * amp * sin(TAU * f / n - 1.2)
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
# Getting about: he strolls; with no time to show off, he runs low like a raccoon
# =====================================================================================================================
def feet(p, t, duty, stride, land, off, lift, x=0.085, toe_out=9, knee=0.30, **kw):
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
    if style == 'brim':
        D, H, _ = torso(q)
        gear.onhat(q, D, H, s)


def sway(p, c, up, side, lag=0.9):
    p['tail'], p['tcurl'] = A(up + 4 * sin(2 * c - lag), side * sin(c - lag)), 10.0


def walk(t):
    """A stroll with nowhere to be: hips swing one way, shoulders roll the other, one hand behind his back, the card fanning his chin."""
    p = pose()
    c = TAU * t
    feet(p, t, 0.60, 0.270, -17, 30, 0.045, x=0.058, toe_out=13, hold=0.42, swing_pitch=34, carry=0.45)
    side, dip = sin(c + 0.2), cos(2 * c - 0.9)
    p['hips'] = A(0.024 * side, 0.010, -0.026 - 0.011 * dip)
    p['hips_r'] = A(-3, -10 * cos(c) + 6, -5.5 * side)
    p['spine'] = A(3, 7 * cos(c - 0.2), 4.5 * side)
    p['chest'] = A(2 + 1.2 * dip, 11 * cos(c - 0.35), 4.5 * side)
    p['neck'] = A(-2, 0, 0)
    p['head'] = A(3 + 1.5 * cos(2 * c - 1.6), -6 - 3 * cos(c - 0.4), 5 + 2 * side)
    q = cos(c + np.pi - 0.4)
    arm(p, '.r', (0.205 + 0.010 * q, -0.150 - 0.055 * q, 0.560 + 0.015 * dip + 0.018 * q), 'deal')
    arm(p, '.l', (0.112, 0.145, 0.545 + 0.004 * dip), 'hide')
    p['card_r'], p['card_rt'] = 1.0, A(0, 0, 12 * q)
    sway(p, c, 12, 16)
    return p


def jog(t):
    """Late for a sure thing: leaning in, loose wrists, light on his toes."""
    p = pose()
    c = TAU * t
    feet(p, t, 0.36, 0.340, -10, 48, 0.095, x=0.062, hold=0.24, swing_pitch=62, carry=0.55)
    side, dip = sin(c + 0.2), cos(2 * c - 1.45)
    p['hips'] = A(0.012 * side, 0.000, -0.052 - 0.020 * dip)
    p['hips_r'] = A(16 + 2 * dip, -13 * cos(c), -3 * side)
    p['spine'] = A(5, 6 * cos(c - 0.1), 2 * side)
    p['chest'] = A(3 + 2.5 * cos(2 * c - 2.2), 15 * cos(c - 0.3), 2 * side)
    p['neck'] = A(-8, 0, 0)
    p['head'] = A(3 + 2.5 * cos(2 * c - 2.6), -3 * cos(c), 3)
    for s, o in (('.l', 0.0), ('.r', np.pi)):
        q = cos(c + o - 0.35)                                                       # (+: this arm is back, with its own leg ahead)
        arm(p, s, (0.200, -0.105 + 0.150 * q, 0.560 + 0.030 * cos(2 * c - 2.4) - 0.030 * q), 'loose', 0.25, f=(-0.10, -0.75 + 0.55 * q, 0.45 - 0.55 * q), p=(-0.80, 0.10, -0.55))
    sway(p, c, 26, 15)
    p['hat'] = A(3 * cos(2 * c - 2.9), 0, 0)
    return p


def run(t):
    """Flat out, a raccoon with the takings: bent low over long bounds, one hand clamped on his hat, the tail straight out behind."""
    p = pose()
    c = TAU * t
    feet(p, t, 0.215, 0.410, -14, 62, 0.150, x=0.052, toe_out=5, knee=0.22, hold=0.10, swing_pitch=88, carry=0.55)
    dip, side = cos(2 * c - 1.35), sin(c + 0.2)
    p['hips'] = A(0.008 * side, 0.030, -0.082 - 0.030 * dip)
    p['hips_r'] = A(37 + 4 * dip, -15 * cos(c), -3.5 * side)
    p['spine'] = A(10 + 3 * cos(2 * c - 2.0), 8 * cos(c - 0.1), 2 * side)
    p['chest'] = A(7 + 4 * cos(2 * c - 2.4), 14 * cos(c - 0.25), 0)
    p['neck'] = A(-22, 0, 0)
    p['head'] = A(3 + 4 * cos(2 * c - 2.8), -2 * cos(c), 2 * side)
    b = cos(2 * c - 2.5)
    arm(p, '.l', (0.176, -0.085, 0.900 + 0.008 * b), 'brim')
    q = cos(c + np.pi - 0.3)
    arm(p, '.r', (0.215, 0.010 + 0.190 * q, 0.545 - 0.020 * abs(q) + 0.012 * b), 'loose', 0.45, f=(-0.05, -0.55 + 0.75 * q, 0.35 - 0.75 * q), p=(-0.85, 0.1, -0.45))
    p['tail'], p['tcurl'] = A(4 + 9 * cos(2 * c - 2.8), 9 * sin(c - 0.8)), 0.0
    p['ear.l'] = p['ear.r'] = A(34, 6)
    return p


def crawl(t):
    """A raccoon at a dustbin: round-backed, on his fingertips, opposite hand and foot together."""
    p = pose()
    c = TAU * t
    side = sin(c + 0.2)
    p['hips'] = A(0.014 * side, 0.120, -0.222 + 0.008 * cos(2 * c))
    p['hips_r'] = A(74, -7 * cos(c), 4 * side)
    p['spine'] = A(14, 0, 4 * cos(c))
    p['chest'] = A(6, 0, 6 * cos(c - 0.2))
    p['neck'] = A(-40, 0, 0)
    p['head'] = A(8, 4 * cos(c), 3 * side)
    for s, m, o in (('.l', 1, 0.0), ('.r', -1, 0.5)):
        y, z, pt = step(FOOT, t + o, 0.62, 0.150, 0, 34, 0.040, hold=0.4, swing_pitch=24, carry=0.4)
        p['ankle' + s] = A(0.125 * m, 0.130 - y, z)
        p['foot' + s] = A(pt, 20 * m, 0)
        p['toes' + s] = toe_bend(pt, t + o, 0.62)
        p['knee' + s] = A(0.7 * m, -1, 0.35)
        y, z, pt = step(PAW, t + o + 0.45, 0.62, 0.150, 0, 40, 0.045, hold=0.5, carry=0.4)
        p['hand' + s] = A(0.110 * m, -0.200 - y, z + 0.030)
        a, b = cos(np.radians(pt + 28)), sin(np.radians(pt + 28))
        p['fingers' + s], p['palm' + s], p['elbow' + s] = A(0.12 * m, -a, -b), A(0, b, -a), A(0.8 * m, 0.7, 0.35)
        p['curl' + s], p['ext' + s] = 0.05, 20 + max(0.0, pt)
    p['tail'], p['tcurl'] = A(-16, 14 * sin(c - 0.8)), 26.0
    return p


C['Jackpot_Idle'] = clip(132, [(0, G)], loop=True, live=still)
C['Jackpot_Walk'] = (0.90, 0.270 / 0.60, True, walk)
C['Jackpot_Jog'] = (0.48, 0.340 / 0.36, True, jog)
C['Jackpot_Run'] = (0.40, 0.410 / 0.215, True, run)
C['Jackpot_Crawl'] = (0.70, 0.150 / 0.62, True, crawl)


def raw(p, **k):
    """A solver pose off a movement clip as a key pose (feet and hands where they stand)."""
    q = key(B, hip=p['hips'], lean=p['hips_r'], sp=p['spine'], ch=p['chest'], nk=p['neck'], hd=p['head'], jaw=p['jaw'], tail=p['tail'], tcurl=p['tcurl'])
    for s, U, l in (('.l', 'L', 'l'), ('.r', 'R', 'r')):
        m = M[s]
        q[U + 'at'], q[U + 'w'], q[U + 'f'], q[U + 'p'], q[U + 'e'], q[U + 'c'], q[U + 'ext'] = p['hand' + s] * m, 1.0, p['fingers' + s] * m, p['palm' + s] * m, p['elbow' + s] * m, p['curl' + s], p['ext' + s]
        q[l + 'a'], q[l + 'f'], q[l + 't'], q[l + 'k'] = p['ankle' + s] * m, p['foot' + s] * A(1, m[0], m[0]), p['toes' + s], p['knee' + s] * m
    return key(q, **k)


RUN0 = raw(run(0.0))
BRIM = ('brim', (0.176, -0.085, 0.900))                   # left hand on his hat
LOOSE_ = ('loose', (0.225, -0.030, 0.500))
SHOW = ('show', (0.330, -0.060, 0.680))
# he drops his weight, hand to hat, and he's gone from under it
COIL = N(hip=(0, 0.085, -0.150), lean=(34, 8, 0), sp=(10, 0, 0), ch=(6, -10, 0), nk=(-20, 0, 0), hd=(6, -6, 0), L=BRIM, R=('loose', (0.225, 0.150, 0.500)), la=(0.095, 0.110, Z + 0.030), lf=(26, 12, 0), lt=-26, ra=(0.110, -0.075, Z), rf=(0, 6, 0), tail=(20, 0), tcurl=20)
SHOT = key(RUN0, hip=(0, -0.045, -0.050), lean=(46, 0, 0), la=(0.070, 0.300, 0.230), lf=(78, 6, 0), lt=-30, ra=(0.075, -0.160, 0.250), rf=(6, 6, 0), tail=(-8, 0), tcurl=0)
add('InitialDash', 11, [(0, key(COIL, hip=(0, 0.060, -0.115), lean=(26, 10, 0))), (2.5, COIL, 'out'), (6.5, SHOT, 'out'), (11, RUN0)], air=True)
add('DashTurn', 11, [(0, key(RUN0, hip=(0, 0.05, -0.110))), (3.5, key(COIL, lean=(26, 40, 14), ch=(6, 18, 0), hd=(4, 30, 0), tail=(16, -40)), 'out'), (7.5, SHOT, 'out'), (11, RUN0)], air=True)
# leans right back, heels dig in, the coat goes on without him; shoes together, and he's never been in a hurry
BRAKE = N(hip=(0, 0.115, -0.120), lean=(-20, 20, -4), sp=(6, 6, 0), ch=(8, 8, 0), nk=(4, -10, 0), hd=(8, -8, 0), L=BRIM, R=('show', (0.330, -0.060, 0.620)),
          la=(0.105, -0.080, Z + 0.012), lf=(-16, 16, 0), lk=(0.3, -1, 0.2), ra=(0.100, -0.195, Z + 0.018), rf=(-20, 4, 0), rk=(0.25, -1, 0.2), tail=(30, 10), tcurl=24)
add('Skid', 16, [(0, key(BRAKE, lean=(2, 16, 0), hip=(0, 0.075, -0.100))), (3, BRAKE, 'out3'), (9, key(BRAKE, hip=(0, 0.105, -0.112), lean=(-17, 20, -4))), (16, G)])
add('RunTurn', 12, [(0, key(BRAKE, lean=(4, 14, 0), hip=(0, 0.08, -0.110))), (3.5, key(BRAKE, lean=(-4, 52, 12), ch=(4, 26, 0), hd=(4, 34, 0), tail=(20, -46)), 'out'), (8, COIL, 'in'), (12, SHOT, 'out')])
SPIN_ = N(hip=(0, 0.01, -0.030), lean=(2, 44, 0), ch=(0, 22, 0), hd=(4, 34, 0), L=('coat', (0.075, -0.150, 0.640)), R=('coat', (0.075, -0.160, 0.600)), la=(0.075, 0.02, Z), lf=(-8, 40, 0), ra=(0.075, -0.02, Z), rf=(-8, 40, 0), tail=(14, -44))
add('Turn', 11, [(0, S(hip=(0.01, 0.02, -0.045))), (4.6, SPIN_, 'out'), (11, G)])
# admires his nails; a chip appears, goes up, comes down, and there never was a chip
NAILS = N(hip=(0.030, 0.026, -0.040), lean=(-2, 20, -6), hd=(20, 14, 10), R=('coat', (0.140, -0.215, 0.730), dict(f=(-0.25, -0.30, 0.92), p=(0.10, 0.90, 0.30), c=0.42)))
CHIP = lambda **k: N(**{**dict(R=('deal', (0.190, -0.225, 0.620), dict(c=0.35)), chip=1), **k})
add('IdleFidget', 180, [(0, G), (12, key(NAILS, hd=(14, 6, 8)), 'out'), (18, NAILS), (44, key(NAILS, hd=(22, 12, 12), ch=(3, 4, 4))), (50, key(NAILS, R=('coat', (0.110, -0.150, 0.690)))), (64, key(NAILS, R=('coat', (0.110, -0.155, 0.680)), hd=(4, -14, 4))),
                        (76, CHIP(hd=(12, -4, 6))), (81, CHIP(hd=(12, -4, 6), hip=(0.026, 0.024, -0.058), R=('deal', (0.190, -0.225, 0.590), dict(c=0.35))), 'out'), (85, CHIP(hd=(0, -6, 6), R=('deal', (0.190, -0.230, 0.670), dict(c=0.05)), chipt=(0, 0, 60), chipo=(0, 0.03, 0)), 'in'),
                        (100, CHIP(hd=(-20, -8, 6), chipt=(0, 0, 900), chipo=(0, 0.300, 0), R=('deal', (0.190, -0.225, 0.630), dict(c=0.05))), 'out'), (115, CHIP(hd=(8, -6, 6), chipt=(0, 0, 1800), R=('deal', (0.190, -0.225, 0.600), dict(c=0.40))), 'in'),
                        (119, CHIP(hd=(12, -6, 6), chipt=(0, 0, 1800), R=('deal', (0.190, -0.215, 0.570), dict(c=0.9))), 'out'), (130, key(CHIP(hd=(6, -16, 8), chipt=(0, 0, 1800)), chip=0.5, R=('deal', (0.190, -0.225, 0.640), dict(c=1.0)))), (136, N(hd=(4, -18, 10), R=('show', (0.250, -0.200, 0.700), dict(c=0.0))), 'out'),
                        (152, N(hd=(4, -16, 10), R=('show', (0.250, -0.200, 0.690), dict(c=0.0)))), (166, S(card_r=0.6, R=('deal', (0.200, -0.180, 0.600), dict(c=0.5)))), (180, G)])

# --- down: on his haunches behind his own knees, one hand on the floor, the other still out of sight ---
K = N(hip=(0, 0.110, -0.250), lean=(54, 14, 0), sp=(14, 0, 0), ch=(10, 0, 0), nk=(-38, -6, 0), hd=(4, -8, 4), R=('floor', (0.105, -0.165, 0.085), w(f=(0.05, -0.90, -0.42), p=(0, 0.42, -0.90), e=(0.9, 0.6, 0.2), ext=24)), L=('hide', (0.120, 0.130, 0.560)),
      la=(0.120, 0.090, Z + 0.024), lf=(22, 26, 0), lt=-22, lk=(0.75, -1, 0.3), ra=(0.125, -0.060, Z), rf=(0, 14, 0), rk=(0.55, -1, 0.3), tail=(-18, 26), tcurl=34)
add('CrouchDown', 7, [(0, N(hip=(0, 0.05, -0.120))), (4, key(K, hip=(0, 0.112, -0.262)), 'out'), (7, K)])
add('Crouch', 110, [(0, K)], loop=True, live=breathe(110, 0.9))
add('CrouchUp', 8, [(0, key(K, hip=(0, 0.08, -0.170), R=('loose', (0.200, -0.180, 0.440)))), (4.4, N(hip=(0.02, 0.02, -0.024)), 'out'), (8, G)])

# --- guard: a fan of cards between him and you, and his eyes over the top of it ---
FAN = lambda y=-0.235, z=0.700, x=0.050, **k: dict(R=('up', (x, y, z), dict(f=(-0.10, -0.12, 0.98), p=(0.05, 0.98, 0.10), e=(0.9, 0.2, -0.5), c=0.25)), fan=1.35, **k)
SH = N(hip=(0.010, 0.050, -0.105), lean=(10, 26, 0), sp=(8, 0, 0), ch=(8, -8, 0), nk=(0, -12, 0), hd=(12, -8, 4), L=BRIM, la=(0.130, 0.110, Z), ra=(0.125, -0.080, Z), tail=(4, 24), tcurl=20, **FAN())
add('ShieldOn', 6, [(0, N(hip=(0.01, 0.03, -0.080), L=BRIM, **dict(FAN(-0.20, 0.64), fan=0.4))), (3, key(SH, hip=(0.010, 0.054, -0.114), fan=1.5), 'out'), (6, SH)])
add('Shield', 80, [(0, SH)], loop=True, live=breathe(80, 0.6))
add('ShieldOff', 11, [(0, SH), (3, key(SH, fan=0.5, R=('flick', (0.200, -0.270, 0.660))), 'out'), (5, N(hip=(0.01, 0.02, -0.050), R=('flick', (0.260, -0.250, 0.640)), L=('hide', (0.16, 0.10, 0.58))), 'out'), (11, G)])
add('ShieldHit', 14, [(0, key(SH, hip=(0.010, 0.085, -0.115), lean=(0, 26, 0), hd=(20, -8, 4), **FAN(-0.165))), (3, key(SH, hip=(0.010, 0.094, -0.122), lean=(-3, 26, 0), **FAN(-0.180)), 'out'), (8, key(SH, hip=(0.010, 0.060, -0.110))), (14, SH)])
# one card, edge on, and it's stopped the lot
PAR = N(hip=(0.016, -0.004, -0.050), lean=(2, 40, 0), ch=(-2, 22, 0), hd=(2, -2, 10), card_r=1.3, R=('up', (0.110, -0.290, 0.760), dict(f=(-0.10, -0.35, 0.92), p=(0.30, -0.90, -0.30), c=0.2)), L=('hide', (0.115, 0.140, 0.545)))
add('Parry', 20, [(0, SH), (2.5, PAR, 'out3'), (10, key(PAR, hip=(0.018, 0, -0.054))), (20, G)])
FLOP = dict(L=('hang', (0.200, -0.050, 0.420), dict(c=0.2)), R=('hang', (0.200, -0.040, 0.420), dict(c=0.2)))
DZ = N(hip=(0, 0.01, -0.030), lean=(6, 0, 0), sp=(8, 0, 0), ch=(12, 0, 0), nk=(12, 0, 0), hd=(20, 0, 0), la=(0.110, 0.03, Z), ra=(0.110, -0.03, Z), jaw=10, tail=(-14, 0), hat=(0, 0, 10), **FLOP)
add('ShieldBreak', 40, [(0, SH), (4, N(hip=(0, 0.05, 0.0), lean=(-18, 0, 0), ch=(-14, 0, 0), nk=(-12, 0, 0), hd=(-28, 0, 0), jaw=18, hatup=0.05, L=('show', (0.340, 0.03, 0.80)), R=('show', (0.340, 0.01, 0.80)), tail=(40, 0)), 'out3'),
                        (17, N(hip=(0, 0.05, -0.02), lean=(-10, 0, 0), ch=(-8, 0, 0), hd=(-12, 0, 10), jaw=16, hatup=0.01, L=('show', (0.320, 0.02, 0.62)), R=('show', (0.320, 0.02, 0.60)))), (40, DZ)])
# he's dealing to somebody who isn't there
DEAL = lambda x, c=0.1: ('deal', (x, -0.240, 0.560), dict(c=c))
add('Dizzy', 112, [(0, key(DZ, hip=(0.022, 0, -0.035), lean=(4, 0, -7), hd=(18, 14, 12), L=DEAL(0.09, 0.6), R=DEAL(0.09, 0.4), card_r=1)), (14, key(DZ, hip=(0.026, -0.006, -0.045), lean=(6, 6, -8), hd=(24, 10, 14), L=DEAL(0.09, 0.6), R=('flick', (0.200, -0.270, 0.540)), card_r=0.6), 'in'), (28, key(DZ, hip=(0.024, -0.016, -0.055), lean=(11, 0, -8), hd=(28, 0, 18), L=DEAL(0.09, 0.6), R=DEAL(0.09, 0.4)), 'io'),
                    (56, key(DZ, hip=(0, 0.02, -0.028), lean=(0, 0, 0), hd=(6, -18, -4), L=DEAL(0.09, 0.6), R=DEAL(0.09, 0.4), card_r=1)), (70, key(DZ, hip=(-0.016, 0.01, -0.040), lean=(4, -4, 5), hd=(16, -14, -12), L=DEAL(0.09, 0.6), R=('flick', (0.220, -0.250, 0.560)), card_r=0.6), 'in'), (84, key(DZ, hip=(-0.026, 0, -0.054), lean=(8, 0, 8), hd=(26, -12, -18), L=DEAL(0.09, 0.6), R=DEAL(0.09, 0.4)))], loop=True)

# =====================================================================================================================
# In the air: up off one leg with the other knee high, a hand on his hat
# =====================================================================================================================
LEAP = N(hip=(0, 0, 0.035), lean=(-2, 16, 0), sp=(-4, 0, 0), ch=(-6, 4, 0), nk=(0, -8, 0), hd=(-10, -8, 4), L=BRIM, R=('show', (0.300, -0.090, 0.760)),
         la=(0.085, 0.070, 0.105), lf=(64, 10, 0), lt=-20, lw=1, lk=(0.3, -1, 0), ra=(0.090, -0.145, 0.360), rf=(24, 6, 0), rw=1, rk=(0.3, -1, 0.4), tail=(-22, 0), tcurl=6)
AIR = N(hip=(0, 0, 0.0), lean=(8, 18, 0), sp=(6, 4, 0), ch=(4, 4, 0), nk=(-4, -8, 0), hd=(6, -10, 4), R=('show', (0.310, -0.110, 0.660)), L=('show', (0.290, 0.060, 0.620)),
        la=(0.110, 0.080, 0.215), lf=(48, 14, 0), lw=1, lk=(0.4, -1, 0.1), ra=(0.105, -0.110, 0.270), rf=(18, 8, 0), rw=1, rk=(0.4, -1, 0.3), tail=(4, 8), tcurl=14)
FALL = N(hip=(0, 0, 0.005), lean=(4, 14, 0), sp=(3, 2, 0), ch=(4, 4, 0), nk=(4, -4, 0), hd=(16, -10, 2), L=('show', (0.330, 0.020, 0.750)), R=('show', (0.330, -0.080, 0.720)),
         la=(0.115, 0.040, 0.165), lf=(32, 14, 0), lw=1, lk=(0.4, -1, 0), ra=(0.110, -0.075, 0.200), rf=(14, 10, 0), rw=1, rk=(0.4, -1, 0.1), tail=(44, 0), tcurl=18)
SQ = N(hip=(0.010, 0.085, -0.178), lean=(28, 16, 0), sp=(12, 0, 0), ch=(8, 0, 0), nk=(-16, -8, 0), hd=(4, -8, 2), L=('loose', (0.190, 0.150, 0.560)), R=('loose', (0.235, 0.120, 0.500)), la=(0.110, 0.070, Z), ra=(0.115, -0.070, Z), tail=(24, 10), tcurl=26)
add('JumpSquat', 20, [(0, N(hip=(0.01, 0.05, -0.110), lean=(14, 20, 0))), (5, SQ, 'out'), (8.4, key(SQ, hip=(0.008, 0.060, -0.140), lean=(18, 16, 0), L=('brim', (0.180, -0.020, 0.760)))), (10.5, LEAP, 'out'), (14.5, key(LEAP, hip=(0, 0, 0.030), lean=(2, 16, 0))), (20, AIR)], air=True)
add('Air', 48, [(0, AIR)], loop=True, air=True, live=breathe(48, 0.9))
add('Fall', 40, [(0, FALL)], loop=True, air=True, live=lambda f, k: k.update(Lat=k['Lat'] + A(0, 0.006, 0.014) * sin(TAU * f / 20), Rat=k['Rat'] + A(0, 0.006, 0.014) * sin(TAU * f / 20 + 1.4), la=k['la'] + A(0, 0.010 * sin(TAU * f / 40), 0), tail=k['tail'] + A(5, 6) * sin(TAU * f / 20 + 2)))
BALL_ = N(hip=(0, 0, 0.0), lean=(20, 0, 0), sp=(34, 0, 0), ch=(24, 0, 0), nk=(20, 0, 0), hd=(18, 0, 0), headw=0, L=('coat', (0.130, -0.225, 0.470), dict(c=0.6)), R=('coat', (0.130, -0.215, 0.440), dict(c=0.6)),
          la=(0.090, -0.150, 0.345), lf=(20, 8, 0), lw=1, lk=(0.4, -1, 0.35), ra=(0.090, -0.135, 0.330), rf=(20, 8, 0), rw=1, rk=(0.4, -1, 0.35), tail=(-60, 0), tcurl=-40)
# the second jump: a big chip under his shoe, knees up over it, and he steps off it
CH2 = dict(bigchipat=(0, -0.02, 0.045))
add('DoubleJump', 28, [(0, key(BALL_, headw=1, hd=(20, 0, 0), lean=(16, 14, 0), sp=(16, 0, 0), ch=(12, 0, 0), bigchip=0.4, bigchipat=(0, -0.02, 0.100))), (3, key(SQ, hip=(0, 0.05, -0.110), lw=1, rw=1, la=(0.075, 0.05, 0.230), ra=(0.075, -0.05, 0.230), bigchip=1.0, bigchipat=(0, -0.01, 0.110)), 'out'), (6, key(LEAP, la=(0.080, 0.050, 0.085), bigchip=1.05, bigchipat=(0, 0.02, -0.06), bigchiptr=(0, 60, 0)), 'in'),
                       (10, key(LEAP, lean=(-6, 30, 0), R=('show', (0.330, -0.070, 0.820)), bigchip=0.7, bigchipat=(0, 0.03, -0.24), bigchiptr=(20, 200, 0)), 'out'), (13, key(LEAP, bigchip=0, bigchipat=(0, 0.03, -0.34), bigchiptr=(40, 300, 0)), 'lin'), (19, key(LEAP, lean=(2, 18, 0))), (28, AIR)], air=True)
# foot, foot, sink; the tail pats the floor after him
add('Land', 14, [(0, key(FALL, hip=(0, 0, -0.03), **STAND)), (2.5, key(SQ, hip=(0.012, 0.082, -0.170), R=SHOW, L=('show', (0.300, 0.05, 0.560)), tail=(-26, 0)), 'out'), (6, key(SQ, hip=(0.014, 0.066, -0.150), R=('show', (0.280, -0.09, 0.600)), L=('loose', (0.190, 0.100, 0.540)), tail=(-8, 8))), (14, G)])
HARD = key(K, hip=(0, 0.130, -0.262), lean=(62, 0, 0), sp=(12, 0, 0), nk=(-10, 0, 0), hd=(26, 0, 0), L=('floor', (0.145, -0.150, 0.085), w(f=(0.05, -0.90, -0.42), p=(0, 0.42, -0.90), ext=24)), R=('floor', (0.145, -0.165, 0.085), w(f=(0.05, -0.90, -0.42), p=(0, 0.42, -0.90), ext=24)), jaw=6, hat=(20, 0, 0), tail=(-30, 0))
add('LandHard', 26, [(0, key(HARD, hip=(0, 0.06, -0.15), lean=(24, 0, 0), hat=(0, 0, 0), hatup=0.03)), (3, HARD, 'out'), (11, key(HARD, hip=(0, 0.125, -0.240))), (17, N(hip=(0, 0.03, -0.090), hd=(14, 0, 0), hat=(12, 0, 0), L=BRIM)), (20, N(hip=(0.01, 0.024, -0.060), hd=(2, -8, 0), L=('brim', (0.180, -0.080, 0.925)))), (26, G)])
HELP = N(hip=(0, 0, 0.02), lean=(-6, 0, 0), sp=(2, 0, 0), ch=(4, 0, 0), nk=(4, 0, 0), hd=(18, 0, 0), L=('show', (0.320, 0.010, 0.840)), R=BRIM, la=(0.120, -0.02, 0.175), lf=(38, 14, 0), lw=1, lk=(0.6, -1, 0), ra=(0.120, 0.02, 0.165), rf=(40, 14, 0), rw=1, rk=(0.6, -1, 0), jaw=8, tail=(50, 0))
add('FallSpecial', 40, [(0, HELP)], loop=True, air=True, live=lambda f, k: k.update(lean=k['lean'] + A(0, 0, 5 * sin(TAU * f / 40)), la=k['la'] + A(0, 0.030 * sin(TAU * f / 20), 0), ra=k['ra'] - A(0, 0.030 * sin(TAU * f / 20), 0), Lat=k['Lat'] + A(0, 0.02, 0.02) * sin(TAU * f / 20)))
# the air dodge: turns edge-on, like a card, and there's nothing there to hit
EDGE = N(hip=(0, 0, 0.0), lean=(-4, 84, 0), sp=(-2, 0, 0), ch=(-4, 0, 0), nk=(0, 0, 0), hd=(2, 0, 0), headw=0, L=('coat', (0.050, -0.150, 0.660)), R=('coat', (0.050, -0.170, 0.620)), la=(0.055, 0.020, 0.125), lf=(50, 4, 0), lw=1, ra=(0.055, -0.010, 0.135), rf=(50, 4, 0), rw=1, tail=(-40, 0), tcurl=-10)
add('AirDodge', 49, [(0, key(AIR, lean=(6, 30, 0), headw=0.5)), (4, EDGE, 'out'), (9, key(EDGE, lean=(-4, 264, 0)), 'lin'), (14, key(EDGE, lean=(-2, 444, 0)), 'lin'), (30, key(EDGE, lean=(0, 446, 0))), (49, key(FALL, lean=(4, 374, 0), headw=0, hd=(8, -4, 0)))], air=True)

# --- on the ground: a card as tall as he is, and he's behind it; rolls go over one shoulder with the coat wrapped ---
SPD = N(hip=(0.010, 0.085, -0.050), lean=(-2, -76, 0), sp=(0, -4, 0), ch=(-2, -6, 0), nk=(0, 40, 0), hd=(6, 8, 0), L=('coat', (0.060, -0.150, 0.660)), R=('coat', (0.060, -0.170, 0.620)), la=(0.075, 0.110, Z), lf=(0, -40, 0), ra=(0.075, 0.030, Z), rf=(0, 60, 0), tail=(-10, 20),
        c1=7.2, c1at=(0.02, -0.200, 0.250), c1tr=(0, 0, 0))
add('SpotDodge', 26, [(0, N(hip=(0.01, 0.05, -0.060), lean=(4, -20, 0), c1=1.5, c1at=(0.02, -0.18, 0.60))), (3, SPD, 'out3'), (15, key(SPD, lean=(-2, -80, 0), hip=(0.010, 0.090, -0.056))), (18, key(SPD, lean=(-2, -40, 0), c1=3, c1at=(0.02, -0.20, 0.60), c1tr=(0, 90, 0)), 'in'), (19.5, key(SPD, lean=(0, -20, 0), c1=0, c1at=(0.02, -0.20, 0.60), c1tr=(0, 130, 0), la=G['la'], lf=G['lf'], ra=G['ra'], rf=G['rf'])), (26, G)])


def roll(n, end=G):
    """Dives over one shoulder, the coat wrapped round him, and comes up on his feet with a hand to his hat."""
    dive = key(K, headw=0, hd=(20, 0, 0), hip=(0, 0.02, -0.210), lean=(50, 0, 0), sp=(20, 0, 0), ch=(14, 0, 0), sit=1, L=('coat', (0.110, -0.215, 0.480)), R=('floor', (0.120, -0.260, 0.110), dict(c=0.05)))
    ball = key(BALL_, sit=1)
    up = key(K, headw=0, hd=(-14, 0, 0), L=BRIM, R=('floor', (0.150, -0.150, 0.110), W))
    return [(0, N(headw=0, hd=(10, 0, 0), hip=(0, 0.04, -0.110), lean=(20, 0, 0))), (n * 0.15, dive, 'out'), (n * 0.34, key(ball, turn=(115, 0, 10)), 'lin'), (n * 0.52, key(ball, turn=(215, 0, 6)), 'lin'), (n * 0.66, key(ball, turn=(300, 0, 0)), 'lin'),
            (n * 0.80, key(up, turn=(360, 0, 0)), 'out'), (n, key(end, turn=(360, 0, 0), headw=0, hd=(-1, 0, 0)))]


flipped = lambda ks: [(f, key(k, turn=tuple(-k['turn'])), *e) for f, k, *e in ks]
add('Roll', 30, roll(30))
add('RollBack', 35, flipped(roll(35)))

# =====================================================================================================================
# Being hit, thrown, floored: the cool goes, the hat nearly does
# =====================================================================================================================
OW = lambda l, r: dict(L=('show', l, dict(c=0.12)), R=('show', r, dict(c=0.12)))
H1 = N(hip=(0, 0.070, -0.060), lean=(-14, -14, 0), sp=(-8, -6, 0), ch=(-10, -14, 0), nk=(-8, 0, 0), hd=(-18, -16, -8), jaw=12, hatup=0.010, hat=(-8, 0, 0), tail=(20, 20), **OW((0.310, -0.150, 0.620), (0.310, 0.050, 0.540)))
add('Hit', 22, [(0, H1), (4, key(H1, hip=(0, 0.088, -0.076), lean=(-18, -16, 0)), 'out'), (13, N(hip=(0, 0.05, -0.090), hd=(10, -4, 0), L=BRIM)), (22, G)])
HA_ = N(hip=(0, 0.050, -0.160), lean=(26, 8, 0), sp=(14, 0, 0), ch=(12, 0, 0), nk=(12, 0, 0), hd=(32, 0, 0), jaw=8, hat=(16, 0, 0), **OW((0.300, -0.02, 0.480), (0.300, -0.02, 0.460)))
add('HitAbove', 22, [(0, HA_), (4, key(HA_, hip=(0, 0.055, -0.180)), 'out'), (13, N(hip=(0, 0.03, -0.080), hat=(8, 0, 0), L=BRIM)), (22, G)])
HU = N(hip=(0, 0.045, 0.0), lean=(-10, 0, 0), sp=(-12, 0, 0), ch=(-14, 0, 0), nk=(-16, 0, 0), hd=(-42, 6, 0), jaw=16, hatup=0.045, hat=(-14, 0, 0), la=(0.110, 0.06, Z + 0.040), lf=(40, 16, 0), lt=-30, ra=(0.110, -0.05, Z + 0.040), rf=(40, 8, 0), rt=-30, tail=(-20, 0), **OW((0.320, 0.01, 0.560), (0.320, -0.02, 0.580)))
add('HitBelow', 22, [(0, HU), (4, key(HU, hip=(0, 0.055, 0.004)), 'out'), (13, N(hip=(0, 0.04, -0.090), L=BRIM)), (22, G)])
HB_ = N(hip=(0, -0.055, -0.055), lean=(26, 20, 0), sp=(-8, 4, 0), ch=(-18, 10, 0), nk=(-14, 0, 0), hd=(-24, 10, 0), jaw=12, tail=(30, 0), **OW((0.310, 0.130, 0.720), (0.310, 0.100, 0.700)))
add('HitBack', 22, [(0, HB_), (4, key(HB_, hip=(0, -0.070, -0.070), lean=(30, 20, 0)), 'out'), (13, N(hip=(0, 0, -0.090), L=BRIM)), (22, G)])
HS = key(H1, hip=(0, 0.100, -0.085), lean=(-26, -18, -6), hd=(-30, -20, -12), ra=(0.115, -0.170, Z + 0.080), rf=(-20, 8, 0), jaw=20, hatup=0.03, **OW((0.330, -0.170, 0.780), (0.320, -0.040, 0.740)))
add('HitStagger', 32, [(0, HS), (5, key(HS, hip=(0, 0.120, -0.095), lean=(-30, -20, -6)), 'out'), (13, N(hip=(0.02, 0.09, -0.110), lean=(10, -20, 6), hd=(20, -10, 6), ra=(0.115, -0.02, Z), hat=(10, 0, 6), **OW((0.310, -0.02, 0.56), (0.310, 0.05, 0.50)))), (22, N(hip=(-0.01, 0.05, -0.090), lean=(14, 0, 0), hd=(10, 0, 0), hat=(10, 0, 0), L=BRIM)), (32, G)])
FLOAT = dict(la=(0.120, -0.140, 0.305), lf=(10, 14, 0), lw=1, lk=(0.6, -1, 0.2), ra=(0.110, -0.03, 0.180), rf=(44, 10, 0), rw=1, rk=(0.5, -1, 0))
HF = key(H1, hip=(0, 0.02, 0.0), lean=(-24, -10, 0), hd=(-22, -14, -8), **FLOAT)
add('HitAir', 24, [(0, HF), (5, key(HF, lean=(-32, -12, 0)), 'out'), (24, key(HF, lean=(-16, -8, 0), jaw=6, hd=(-6, -8, 0)))], air=True)
H2 = key(H1, hip=(0, 0.080, 0.0), lean=(-38, -14, 0), sp=(-14, -4, 0), ch=(-14, -14, 0), hd=(-44, -14, -10), jaw=22, hatup=0.035, **FLOAT, **OW((0.310, -0.250, 0.780), (0.330, -0.120, 0.840)))
add('HitHeavy', 30, [(0, H2), (4.5, key(H2, lean=(-46, -16, 0)), 'out'), (30, key(H2, lean=(-40, -14, 0), jaw=14))], air=True)
LIMP = N(hip=(0, 0, 0.01), lean=(-10, 0, 0), sp=(-12, 4, 0), ch=(-10, 8, 0), nk=(-10, 0, 0), hd=(-14, 10, 0), headw=0, hatup=0.015, L=('show', (0.330, -0.150, 0.740)), R=('show', (0.330, 0.080, 0.700)),
         la=(0.120, 0.120, 0.170), lf=(52, 12, 0), lw=1, lk=(0.5, -1, 0), ra=(0.125, -0.120, 0.265), rf=(22, 14, 0), rw=1, rk=(0.6, -1, 0.2), jaw=14, tail=(10, 0))
add('Launch', 40, [(0, key(LIMP, turn=(-58, 0, 0)))], loop=True, air=True, live=lambda f, k: k.update(Lat=k['Lat'] + A(0, 0.03 * sin(TAU * f / 20), 0.03 * sin(TAU * f / 20 + 1)), Rat=k['Rat'] + A(0, 0.03 * sin(TAU * f / 20 + 2), 0), la=k['la'] + A(0, 0.04 * sin(TAU * f / 20), 0), ra=k['ra'] + A(0, 0.04 * sin(TAU * f / 20 + 2.4), 0), tail=k['tail'] + A(12, 14) * sin(TAU * f / 20 + 1)))
add('Tumble', 44, [(0, LIMP), (10, key(LIMP, turn=(-90, 0, 0), sp=(-2, 4, 0)), 'lin'), (20.5, key(LIMP, turn=(-180, 0, 0)), 'lin'), (32, key(LIMP, turn=(-270, 0, 0), sp=(-2, 4, 0)), 'lin'), (43, key(LIMP, turn=(-352, 0, 0)), 'lin'), (43.99, key(LIMP, turn=(-360, 0, 0)), 'lin')], air=True)
add('Thrown', 30, [(0, key(LIMP, turn=(-40, 0, 0))), (30, key(LIMP, turn=(-80, 0, 0), la=(0.12, 0.0, 0.20)), 'out')], air=True)
CAP = N(hip=(0, 0.020, 0.0), lean=(-6, 0, 0), sp=(-4, 0, 0), ch=(-6, 0, 0), nk=(-8, 0, 0), hd=(-14, 6, 0), L=('head', (0.080, -0.170, 0.700), dict(c=0.5)), R=('head', (0.080, -0.180, 0.670), dict(c=0.5)), la=(0.105, -0.02, 0.165), lf=(46, 12, 0), lk=(0.5, -1, 0), ra=(0.105, 0.05, 0.155), rf=(48, 12, 0), rk=(0.5, -1, 0), jaw=10, tail=(-30, 0))
add('Captured', 48, [(0, CAP), (10, key(CAP, lean=(-4, 7, 3), hd=(-10, -8, 6), la=(0.105, -0.10, 0.21))), (24, key(CAP, hd=(-12, 0, 0))), (35, key(CAP, lean=(-6, -7, -3), hd=(-14, 14, -5), ra=(0.105, -0.04, 0.21)))], loop=True, air=True)
add('CapturedHit', 10, [(0, key(CAP, sp=(26, 0, 0), ch=(16, 0, 0), hd=(20, 0, 0), jaw=22, hip=(0, 0.07, 0.01))), (10, CAP)], air=True)
FLAT_ = dict(tail=(-34, 40), tcurl=0)
UPB = key(B, hip=(0, 0, 0), turn=(-90, 0, 0), sit=1, headw=0, sp=(4, 0, 0), ch=(4, 0, 0), nk=(8, 0, 0), hd=(14, 14, 0), L=('wide', (0.33, 0.04, 0.60), dict(f=(0.9, 0.1, -0.3), p=(0.2, -0.95, 0), c=0.2)), R=('wide', (0.30, 0.04, 0.50), dict(f=(0.6, 0.1, -0.75), p=(0.2, -0.95, 0), c=0.2)),
          la=(0.13, 0.02, 0.120), lf=(34, 20, 0), lk=(0.6, -1, 0), ra=(0.13, -0.11, 0.21), rf=(10, 14, 0), rk=(0.6, -1, 0), jaw=6, hat=(10, 0, 0), **FLAT_)
add('Lie', 110, [(0, UPB)], loop=True, live=breathe(110, 0.5))
DNB = key(B, turn=(90, 0, 0), sit=1, headw=0, sp=(-4, 0, 0), ch=(-4, 0, 0), nk=(-20, 0, 0), hd=(-12, 26, 0), L=('up', (0.22, -0.07, 0.84), dict(p=(0, -1, 0), c=0.1)), R=('up', (0.26, -0.07, 0.72), dict(p=(0, -1, 0), c=0.1)),
          la=(0.13, 0.05, 0.14), lf=(70, 14, 0), lk=(0.6, -1, 0), ra=(0.14, -0.03, 0.21), rf=(66, 18, 0), rk=(0.6, -1, 0), jaw=5, tail=(0, 30), tcurl=-10)
add('LieFaceDown', 110, [(0, DNB)], loop=True, live=breathe(110, 0.4))
add('LieDown', 26, [(0, key(LIMP, turn=(-60, 0, 0), hip=(0, 0, -0.10), lw=0, rw=0)), (5, key(UPB, turn=(-92, 0, 0)), 'in'), (13, key(UPB, sp=(10, 0, 0), la=(0.13, -0.07, 0.18), hd=(24, 14, 0), hatup=0.02)), (26, UPB)])
SITUP = N(hip=(0, 0.10, -0.300), lean=(-18, 0, 0), sit=1, sp=(18, 0, 0), ch=(14, 0, 0), nk=(2, 0, 0), hd=(8, 0, 0), L=('floor', (0.22, 0.16, 0.08), W), R=BRIM, la=(0.14, -0.13, Z), lk=(0.7, -1, 0.6), ra=(0.13, -0.19, Z), rk=(0.7, -1, 0.6), tail=(-30, 40))
add('GetUp', 30, [(0, UPB), (9, key(SITUP, headw=0), 'io'), (18, key(K, headw=0.5, L=BRIM)), (30, G)])
PUSH = key(B, hip=(0, 0.13, -0.200), lean=(74, 0, 0), sit=1, sp=(-6, 0, 0), ch=(-6, 0, 0), nk=(-22, 0, 0), hd=(16, 0, 0), L=('floor', (0.16, -0.180, 0.08), W), R=('floor', (0.16, -0.180, 0.08), W), la=(0.11, 0.33, 0.15), lf=(66, 8, 0), lt=-50, ra=(0.11, 0.31, 0.15), rf=(66, 8, 0), rt=-50, tail=(-30, 0))
add('GetUpDown', 30, [(0, DNB), (9, key(PUSH, headw=0)), (17, key(K, headw=0.5, hip=(0, 0.06, -0.19)), 'in'), (30, G)])
TRIP = key(SITUP, L=('floor', (0.20, 0.13, 0.13), W), R=('floor', (0.20, 0.12, 0.13), W))
add('GetUpTrip', 30, [(0, UPB), (7, key(TRIP, headw=0)), (14, key(TRIP, hip=(0, 0.06, -0.18), lean=(10, 0, 0), sit=0)), (22, K), (30, G)])
add('Tech', 26, [(0, key(BALL_, sit=1, turn=(-60, 0, 0))), (6, key(BALL_, sit=1, turn=(-180, 0, 0)), 'lin'), (12, key(BALL_, sit=1, turn=(-310, 0, 0)), 'lin'), (17, key(K, turn=(-360, 0, 0), headw=0, hd=(-20, 0, 0)), 'out'), (26, key(G, turn=(-360, 0, 0), headw=0, hd=(-1, 0, 0)))])
add('TechRoll', 40, roll(40))
add('TechRollBack', 40, flipped(roll(40)))
STK = N(hip=(0, 0, -0.01), lean=(4, 0, 0), jaw=8, la=(0.10, 0, 0.13), lf=(0, 10, 0), ra=(0.10, 0.02, 0.13), rf=(0, 10, 0), **OW((0.33, -0.04, 0.64), (0.33, -0.04, 0.64)))
add('Stuck', 50, [(0, STK), (25, key(STK, lean=(4, 14, 5), jaw=12, **OW((0.33, -0.08, 0.72), (0.33, 0.02, 0.56))))], loop=True)

# =====================================================================================================================
# The ledge, coming back, holding on
# =====================================================================================================================
HK = lambda c=0.30: w(f=(0, -0.80, 0.55), p=(0, -0.55, -0.80), c=c, e=(0.9, 0.3, -0.5))
HG = key(B, hip=(0, 0.03, 0.055), lean=(-2, 14, 0), sp=(-3, 0, 0), ch=(-6, 0, -4), nk=(-8, 0, 0), hd=(-18, -6, 4), R=('up', (0.080, -0.150, 0.905), HK()), L=('coat', (0.130, -0.140, 0.620)), la=(0.105, -0.060, 0.260), lf=(24, 12, 0), lk=(0.5, -1, 0.2), ra=(0.095, 0.010, 0.170), rf=(44, 10, 0), rk=(0.4, -1, 0), tail=(-20, 0), tcurl=30)
add('LedgeHang', 96, [(0, HG)], loop=True, air=True, live=lambda f, k: k.update(lean=k['lean'] + A(2.5 * sin(TAU * f / 96), 3 * sin(TAU * f / 96), 1.5 * sin(TAU * f / 96 + 1)), la=k['la'] + A(0, 0.018 * sin(TAU * f / 96 - 0.6), 0), ra=k['ra'] + A(0, 0.024 * sin(TAU * f / 96 - 1), 0), tail=k['tail'] + A(6, 18) * sin(TAU * f / 96 - 1.6)))
TWO = dict(L=('up', (0.105, -0.150, 0.905), HK()), R=('up', (0.105, -0.150, 0.905), HK()))
add('LedgeCatch', 12, [(0, key(HG, hip=(0, 0.05, 0.03), lean=(-24, 0, 0), la=(0.09, -0.10, 0.20), ra=(0.09, -0.08, 0.19), **TWO)), (4, key(HG, lean=(12, 0, 0), hip=(0, 0.05, 0.05), la=(0.09, 0.13, 0.18), ra=(0.09, 0.16, 0.21), **TWO), 'out'), (12, HG)], air=True)
FLR = lambda x, y, z=0.090: ('floor', (x, y, z), w(e=(0.9, 0.7, 0.5)))
PULL = key(HG, hip=(0, 0.02, 0.03), lean=(18, 0, 0), sp=(8, 0, 0), L=FLR(0.125, -0.190, 0.555), R=FLR(0.125, -0.190, 0.555), la=(0.105, -0.03, 0.300), ra=(0.105, -0.06, 0.310), nk=(-14, 0, 0), hd=(-4, 0, 0))
PERCH = key(K, L=FLR(0.115, -0.190), R=FLR(0.115, -0.215), lean=(48, 0, 0))
add('LedgeGetup', 33, [(0, HG), (4, key(HG, hip=(0, 0.04, 0.035), la=(0.105, -0.06, 0.34), ra=(0.105, -0.05, 0.33), **TWO)), (11, PULL, 'out'), (18, PERCH, 'in'), (24, key(PERCH, hip=(0, 0.080, -0.180), L=BRIM)), (33, G)], air=True)
add('LedgeRoll', 49, [(0, HG), (8, PULL, 'out')] + [(14 + f * 35 / 40, k, e) for f, k, e in ((0, key(PERCH, sit=1, headw=0, hd=(0, 0, 0)), 'in'), (10, key(BALL_, sit=1, turn=(120, 0, 0)), 'lin'), (22, key(BALL_, sit=1, turn=(290, 0, 0)), 'lin'), (30, key(K, turn=(360, 0, 0), headw=0, hd=(-16, 0, 0), L=BRIM), 'out'), (40, key(G, turn=(360, 0, 0), headw=0), 'io'))])
add('LedgeJump', 10, [(0, HG), (4.5, key(PULL, hip=(0, 0, 0.02), la=(0.105, -0.05, 0.33), ra=(0.105, -0.05, 0.33)), 'out'), (10, LEAP, 'out')], air=True)
add('LedgeTrumped', 30, [(0, key(HG, **TWO)), (8, key(FALL, lean=(-30, 0, 0), hd=(-20, 0, 0), jaw=12), 'out'), (30, FALL)], air=True)
# they hang in the air in a ring of cards; he only has to point
GH = N(hip=(0.020, 0.012, -0.050), lean=(2, 28, -4), sp=(3, 6, 2), ch=(0, 10, 3), nk=(-2, -12, 0), hd=(4, -10, 8), R=('flick', (0.090, -0.285, 0.700), dict(f=(-0.10, -0.95, 0.30), p=(-0.30, 0.25, 0.92), c=0.22)), L=('hide', (0.115, 0.140, 0.545)),
       **{f'c{i}': 1.25 for i in range(1, 5)}, c1at=(0.13, -0.40, 0.66), c2at=(-0.13, -0.42, 0.62), c3at=(0.12, -0.44, 0.40), c4at=(-0.12, -0.40, 0.38), c1tr=(0, 60, 0), c2tr=(0, -60, 0), c3tr=(0, 120, 0), c4tr=(0, -120, 0))
add('GrabHold', 44, [(0, GH), (22, key(GH, hip=(0.026, 0.014, -0.055), hd=(6, -20, 9), c1at=(0.14, -0.40, 0.63), c2at=(-0.14, -0.42, 0.65), c3at=(0.13, -0.44, 0.43), c4at=(-0.13, -0.40, 0.36))), (44, GH)])
# back on his platform: legs crossed on a big chip in the air, fanning himself
THRONE = key(B, hip=(0, 0.06, -0.280), lean=(-10, 16, 0), sp=(4, 0, 0), ch=(2, 0, 0), nk=(4, 0, 0), hd=(6, -8, 8), la=(0.090, -0.190, 0.230), lf=(18, 8, 0), lk=(0.4, -1, 0.4), ra=(0.000, -0.250, 0.290), rf=(-10, 10, 0), rk=(0.3, -1, 0.6), L=('floor', (0.200, 0.130, 0.240), w(f=(0.3, 0.3, -0.9), p=(-0.6, 0, -0.6))), R=('up', (0.130, -0.200, 0.720), dict(f=(-0.2, -0.2, 0.95), p=(-0.2, 0.95, 0.2), c=0.25)), fan=1.1,
             bigchip=1.35, bigchipat=(0, 0.03, 0.090), tail=(-4, 24), tcurl=16)
add('Respawn', 100, [(0, THRONE)], loop=True, live=lambda f, k: (breathe(100, 0.7)(f, k), k.update(fant=A(0, 0, 16 * sin(TAU * f / 25)))))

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
