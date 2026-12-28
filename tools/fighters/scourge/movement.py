"""Getting about and staying out of trouble, with the anchor in his hand. (Without it: away.py.)"""
from basics import *

# --- Turning round: the anchor swings wide as his counterweight, and he comes round after it --------------------------------------
SWUNG = S(hip=(0.020, 0.030, -0.075), lean=(6, -26, -8), sp=(-6, -14, 4), ch=(6, -18, -8), nk=(8, 20, 2), hd=(4, 26, 2), R=an((0.420, 0.090, 0.600), (0.95, 0.42, -0.22), (-0.2, 0, -1)), L=('cross', (0.120, -0.200, 0.640), dict(f=(-0.8, -0.5, -0.1))), heft=0.2, fl=36, fr=20,
          la=(0.130, -0.060, 0.085), ra=on_point(0.150, 0.080, 18), rf=(18, 30, 0))
CAME = S(hip=(-0.010, 0.010, -0.050), lean=(6, 8, -4), sp=(-12, 10, 10), ch=(4, 8, -4), nk=(18, -4, -4), hd=(2, 4, 2), R=an((0.330, -0.140, 0.560), (0.42, -0.72, -0.55)), L=('back', (0.380, 0.150, 0.640), dict(f=(0.5, 0.6, -0.5))), heft=0.6, fl=50)
add('Turn', 11, [(0, SWUNG), (5, CAME, 'io'), (11, key(G, plant=0.0, heft=0.8), 'io')])
add('DashTurn', 11, [(0, key(SWUNG, hip=(0.010, 0.085, -0.110), lean=(-8, -30, -6), la=(0.125, -0.190, 0.085), lf=(-18, 8, 0))), (4, key(CAME, hip=(0, 0.010, -0.120), lean=(20, 14, -4), sp=(4, 8, 0), R=an((0.400, -0.110, 0.620), (0.80, -0.50, -0.20), (-0.2, 0, -1)), heft=0.15), 'io'), (8, key(HOIST, heft=0.2), 'io'), (11, key(RUN0, heft=0.3), 'io')])
add('RunTurn', 12, [(0, key(HEELS, hip=(0.02, 0.100, -0.125), lean=(-14, -26, -8), R=an((0.420, 0.060, 0.700), (0.90, 0.40, 0.05), (-0.2, 0, -1)))), (5, key(CAME, hip=(-0.010, 0.040, -0.150), lean=(10, 16, -6), R=an((0.420, -0.150, 0.600), (0.70, -0.68, -0.15), (-0.2, 0, -1)), heft=0.1, la=(0.150, -0.140, 0.085), ra=on_point(0.140, 0.150, 24), rf=(24, 24, 0)), 'io'),
                      (9, key(HOIST, hip=(0, -0.040, -0.080), heft=0.2), 'io'), (12, key(RUN0, heft=0.3), 'io')])

# --- Down behind the anchor -----------------------------------------------------------------------------------------------------
LOW = key(FOLD, hip=(-0.030, 0.050, -0.245), lean=(34, -16, -6), sp=(15, -4, -4), ch=(13, -10, -6), nk=(-16, 12, 6), hd=(8, 10, -4), plant=1.0, Rtip=(0.360, -0.090), heft=0.3, L=arm((0.285, -0.200, 0.560), (0.15, -0.75, -0.62)), Lt=(8, 14, 22, 32, 42), wind=STILL, fl=44, fr=10)


def peer(f, k):
    """Down there he still sways, and one eye goes round under the brim."""
    t = f / 100
    k.update(hip=k['hip'] + A(0.008 * wave(t), 0, 0.010 * wave(2 * t)), lean=k['lean'] + A(1.5 * wave(2 * t - 0.05), 0, 2.2 * wave(t - 0.04)), ch=k['ch'] + A(2.5 * wave(2 * t - 0.12), 0, 0),
             hd=k['hd'] + A(1.5 * wave(2 * t - 0.2), 5 * wave(t - 0.1), 0), Lat=k['Lat'] + A(0, 0.010 * wave(t), 0.014 * wave(2 * t - 0.25)), Lt=curls(t, (10, 16, 24, 32, 42), (6, 9, 12, 14, 16)))


add('CrouchDown', 8, [(0, S(hip=(0, 0.020, -0.090), lean=(10, -10, -4), sp=(-4, 0, 6), plant=1.0, Rtip=(0.440, -0.040), heft=0.3, wind=A(0, 0, 14))), (5, key(LOW, hip=(-0.030, 0.050, -0.262), lean=(38, -16, -6), wind=A(0, 0, 14)), 'out'), (8, LOW)])
add('Crouch', 100, [(0, LOW)], loop=True, live=peer)
add('CrouchUp', 8, [(0, key(LOW, hip=(-0.02, 0.040, -0.200))), (5, key(G, hip=(0.020, -0.020, 0.000), lean=(6, 0, 0), nk=(18, 4, -10)), 'out'), (8, G)])

# --- In the air ------------------------------------------------------------------------------------------------------------------
# a squid's pulse: everything drawn in, then he snaps out long and his coat claps shut under him
GATHER = key(AIR, hip=(0, 0.020, 0.020), lean=(30, -12, 0), sp=(20, 0, 0), ch=(16, -4, 0), nk=(0, 6, 0), hd=(12, 6, 0), R=an((0.200, -0.210, 0.690), (0.20, -0.65, -0.72)), L=('guard', (0.170, -0.260, 0.660), dict(f=(-0.5, -0.4, -0.7))), Lt=COILED, la=(0.140, -0.190, 0.300), lf=(20, 10, 0), lw=0, lk=(0.8, -1, 0.3),
             ra=(0.150, -0.090, 0.290), rf=(30, 14, 0), rw=0, rk=(0.9, -1, 0), heft=0.1, fl=58, fr=46, wind=A(0, 0, 12))
PULSE = key(TOWED, hip=(0, 0.010, 0.060), lean=(-10, -10, 3), sp=(-14, 0, 2), ch=(-14, 4, 4), hd=(-10, 6, 0), R=('up', (0.200, -0.080, 1.090), dict(f=(0.03, 0.06, 1.0), p=(-1, 0.1, 0.1), e=(1, 0.2, -0.1))), L=arm((0.270, 0.110, 0.480), (0.12, 0.40, -1)), Lt=LONG, heft=0.1, fl=0, fr=0, wind=A(0, 0, -30))
add('DoubleJump', 26, [(0, key(AIR, heft=0.4)), (5, GATHER, 'out'), (7, key(GATHER, lean=(34, -12, 0)), 'lin'), (10, PULSE, 'hit'), (14, key(PULSE, hip=(0, 0.020, 0.050), lean=(-4, -12, 4), wind=A(0, 0, -18))), (26, AIR, 'io')], air=True)
LIMP = key(FALL, hip=(-0.020, 0.010, 0.050), lean=(-8, -16, -12), sp=(-12, 0, -8), ch=(-6, 0, -10), nk=(10, 0, 14), hd=(22, 14, -16), R=('down', (0.350, -0.030, 0.480), dict(f=(0.10, -0.10, -1.0), p=(-1, 0, -0.1), e=(0.7, 0.8, 0.2))), L=('up', (0.460, -0.060, 0.800), dict(f=(0.75, -0.35, 0.60), e=(0.6, 0.6, -0.6))),
           la=(0.130, -0.030, 0.150), lf=(40, 14, 0), ra=(0.120, 0.090, 0.190), rf=(62, 24, 0), heft=1.0, wind=A(0, 0, 20), fl=40, fr=34)


def limp(f, k):
    t = f / 72
    k.update(lean=k['lean'] + A(3 * wave(t), 5 * wave(t + 0.1), 4 * wave(t)), ch=k['ch'] + A(0, 0, 4 * wave(t - 0.1)), hd=k['hd'] + A(4 * wave(t - 0.2), 0, 6 * wave(t - 0.22)), Lat=k['Lat'] + A(0.020 * wave(t - 0.1), 0.030 * wave(t), 0), Lt=curls(t, (6, 10, 14, 18, 22), (8, 12, 15, 18, 20)),
             la=k['la'] + A(0, 0.02 * wave(t + 0.3), 0), ra=k['ra'] + A(0, -0.02 * wave(t + 0.25), 0))


add('FallSpecial', 72, [(0, LIMP)], loop=True, air=True, live=limp)
SMACK = key(FOLD, hip=(-0.030, 0.020, -0.262), lean=(46, -10, -8), sp=(18, -4, -4), ch=(16, -4, -6), nk=(-14, 6, 8), hd=(16, 6, 0), plant=1.0, Rtip=(0.400, -0.150), heft=0.0, L=arm((0.400, -0.200, 0.560), (0.6, -0.6, -0.5)), wind=A(0, 0, 24), fl=60, fr=44)
add('LandHard', 22, [(0, key(TOUCH, lean=(24, -8, -9), Rtip=(0.400, -0.140))), (3, SMACK, 'out'), (7, key(SMACK, hip=(-0.020, 0.030, -0.190), lean=(34, -10, -8), wind=A(0, 0, -6))), (11, key(SMACK, hip=(-0.024, 0.034, -0.215), hd=(18, 6, 0), wind=STILL)), (22, G, 'io')])
# wrapped round the anchor like an octopus round a rock, and turning
WRAPPED = key(AIR, hip=(0, 0.030, 0.050), lean=(38, 0, 0), sp=(22, 0, 0), ch=(18, 6, 0), nk=(8, 0, 0), hd=(30, 0, 0), headw=0.4, R=an((0.080, -0.200, 0.640), (-0.10, -0.24, -0.96)), L=('cross', (0.060, -0.250, 0.560), dict(f=(-0.95, -0.1, -0.3), p=(-0.2, 0.95, 0))), Lt=COILED, la=(0.100, -0.210, 0.400), lf=(30, 6, 0), lk=(1.2, -0.6, 0.2),
              ra=(0.095, -0.180, 0.340), rf=(36, 8, 0), rk=(1.2, -0.6, 0.2), heft=0.0, fl=46, fr=46, wind=STILL)
add('AirDodge', 49, [(0, key(AIR, hip=(0.02, 0.05, 0.02), lean=(-6, -22, 12))), (6, WRAPPED, 'out'), (30, key(WRAPPED, turn=(0, 360, 0), wind=A(0, 0, 0)), 'lin'), (39, key(AIR, turn=(0, 360, 0), hip=(0, 0.02, 0.03), lean=(6, -10, 4), L=('wide', (0.440, 0.040, 0.760)), Lt=LONG, heft=0.3)), (49, key(AIR, turn=(0, 360, 0)))], air=True)

# --- Dodging on the floor ----------------------------------------------------------------------------------------------------------
# he has no bones to break: he pours back and sideways out of it, round the anchor's point
POUR = key(G, hip=(0.075, 0.090, -0.165), lean=(-20, -18, 16), sp=(-26, -10, 14), ch=(-14, -12, 16), nk=(12, 8, -16), hd=(-8, 14, 16), Rtip=(0.330, 0.010), L=arm((0.420, 0.190, 0.560), (0.6, 0.6, -0.5)), Lt=LONG, la=(0.180, 0.020, 0.085), lf=(-4, 22, 0), ra=(0.140, -0.060, 0.085), rf=(0, 44, 0), fl=62, wind=A(0, 8, 0))
add('SpotDodge', 26, [(0, key(G, hip=(0.030, 0.030, -0.070), lean=(-6, -10, 6))), (4, POUR, 'out'), (12, key(POUR, hip=(0.020, 0.110, -0.190), lean=(-14, -10, -6), sp=(-24, -6, -8), ch=(-10, -4, -10), nk=(14, 8, 10), hd=(-4, 12, -8), wind=STILL)), (19, key(G, hip=(-0.010, -0.050, -0.090), lean=(14, -4, -4), sp=(0, 0, 4), ch=(8, -8, -4), nk=(8, 4, -4))), (26, G)])
# a whirlpool: one full turn on his heel, low, coat out flat, the anchor trailing round after him
WHIRL = S(hip=(0, 0.010, -0.215), lean=(24, 0, -6), sp=(12, -14, 0), ch=(8, -20, -4), nk=(-8, 14, 2), hd=(10, 20, 0), headw=0.3, R=an((0.440, 0.040, 0.560), (0.97, 0.20, -0.16), (-0.1, 0, -1)), L=('cross', (0.120, -0.240, 0.600), dict(f=(-0.85, -0.4, -0.2))), Lt=COILED, heft=0.0, fl=74, fr=66, wind=A(0, 0, 10), **feet_((0.120, -0.090), (0.120, 0.070)))


def whirl(name, n, s, to, end):
    add(name, n, [(0, key(WHIRL, hip=(0, 0.02 * s, -0.130), lean=(12, -14 * s, 0))), (4, key(WHIRL, turn=(0, 40 * s, 0)), 'out'), (int(n * 0.62), key(WHIRL, turn=(0, 330 * s, 0)), 'lin'), (int(n * 0.76), key(WHIRL, turn=(0, 360 * s, 0), hip=(0, to, -0.150), lean=(14, 10 * s, -4), sp=(0, 6 * s, 2), R=an((0.400, -0.120, 0.540), (0.55, -0.70, -0.42)), headw=1.0, fl=62, fr=20), 'out'), (n, key(G, turn=(0, 360 * s, 0), **end), 'io')])


whirl('Roll', 30, 1, -0.020, {})
whirl('RollBack', 35, -1, 0.040, {})

# --- Behind the anchor ---------------------------------------------------------------------------------------------------------------
GUARD = S(hip=(-0.010, 0.050, -0.130), lean=(20, 14, -6), sp=(8, 8, 0), ch=(8, 10, -4), nk=(-10, -10, 4), hd=(12, -4, 0), plant=1.0, Rtip=(0.060, -0.330), heft=0.0, R=an((0.075, -0.300, 0.600), (0, 0, -1), (-0.9, -0.3, 0), (0.9, 0.5, 0.2)), L=('reach', (0.090, -0.290, 0.570), dict(f=(-0.60, -0.62, 0.05), p=(-0.5, 0.75, 0.2), e=(1, 0.6, -0.3))), Lt=(10, 22, 34, 40, 44),
          fl=30, fr=10, **feet_((0.150, -0.140), (0.160, 0.130), rf=(0, 44, 0)))


def braced(f, k):
    t = f / 70
    k.update(hip=k['hip'] + A(0, 0.006 * wave(t), 0.006 * wave(2 * t)), ch=k['ch'] + A(1.6 * wave(t - 0.1), 0, 0), hd=k['hd'] + A(1.2 * wave(t - 0.2), 2 * wave(t), 0))


add('ShieldOn', 6, [(0, key(GUARD, hip=(-0.01, 0.02, -0.080), lean=(8, 4, -4), plant=0.6)), (3, key(GUARD, hip=(-0.01, 0.040, -0.155), lean=(26, 14, -6)), 'out'), (6, GUARD)])
add('Shield', 70, [(0, GUARD)], loop=True, live=braced)
add('ShieldOff', 11, [(0, GUARD), (4, key(GUARD, hip=(0, 0.0, -0.080), lean=(10, 4, -4), plant=0.0, heft=0.1, R=an((0.300, -0.250, 0.700), (0.45, -0.80, -0.20))), 'out'), (11, key(G, plant=0.6), 'io')])
add('ShieldHit', 14, [(0, key(GUARD, hip=(-0.01, 0.120, -0.190), lean=(34, 18, -8), sp=(16, 6, 0), nk=(-20, -10, 4), hd=(26, -6, 0), Rtip=(0.060, -0.270))), (2, key(GUARD, hip=(-0.01, 0.135, -0.200), lean=(30, 18, -8), Rtip=(0.060, -0.260)), 'lin'), (8, key(GUARD, hip=(-0.01, 0.040, -0.120)), 'io'), (14, GUARD, 'io')])
BURST = key(AIR, hip=(0.02, 0.060, 0.060), lean=(-34, 18, 14), sp=(-26, 6, 6), ch=(-20, 10, 8), nk=(-10, 0, 0), hd=(-30, 10, 14), R=an((0.440, 0.080, 0.940), (0.62, 0.30, 0.72)), L=('up', (0.420, 0.060, 0.960), dict(f=(0.6, 0.2, 0.8))), Lt=WHIP, la=(0.200, -0.180, 0.230), lf=(-10, 20, 0), ra=(0.170, -0.040, 0.170), rf=(30, 30, 0), heft=0.3, fl=50, fr=50, wind=A(0, -6, -10))
SLUMP = S(hip=(-0.050, 0.010, -0.120), lean=(16, -10, -12), sp=(12, 0, -8), ch=(12, 0, -8), nk=(2, 0, 0), hd=(22, 10, -14), headw=0.7, hat=(16, 0, -10), plant=1.0, Rtip=(0.330, -0.080), heft=0.3, L=arm((0.300, -0.140, 0.420), (0.05, -0.25, -1)), Lt=(4, 6, 8, 10, 12), blink=0.7, **feet_((0.170, -0.050), (0.130, 0.080), rf=(0, 30, 0)))
add('ShieldBreak', 40, [(0, BURST), (6, key(BURST, hip=(0.02, 0.08, 0.10), lean=(-44, 18, 18), hd=(-36, 10, 18)), 'out'), (26, key(BURST, lean=(-10, 6, 0), sp=(0, 0, 0), ch=(6, 0, 0), hd=(20, 4, 10), la=(0.150, -0.050, 0.090), ra=(0.140, 0.060, 0.090), wind=A(0, 0, 14))), (32, key(SLUMP, hip=(-0.05, 0.01, -0.190))), (40, SLUMP)], air=True)


def reel_(f, k):
    """Seeing stars: his whole body goes round on the anchor, his head last."""
    t = f / 100
    s, c = wave(t), np.cos(TAU * t)
    k.update(hip=k['hip'] + A(0.040 * s, 0.030 * c, -0.010 * wave(2 * t)), lean=k['lean'] + A(9 * np.cos(TAU * (t - 0.05)), 0, 10 * wave(t - 0.05)), sp=k['sp'] + A(6 * np.cos(TAU * (t - 0.11)), 0, 7 * wave(t - 0.11)), ch=k['ch'] + A(6 * np.cos(TAU * (t - 0.17)), 0, 7 * wave(t - 0.17)),
             hd=k['hd'] + A(12 * np.cos(TAU * (t - 0.28)), 6 * s, 14 * wave(t - 0.28)), Lat=k['Lat'] + A(0.02 * wave(t - 0.2), 0.05 * np.cos(TAU * (t - 0.2)), 0), blink=0.55 + 0.35 * wave(2 * t))


add('Dizzy', 100, [(0, SLUMP)], loop=True, live=reel_)
# knocked aside with the flat of it, eyes never leaving them
FLICK = S(hip=(0.010, -0.040, -0.085), lean=(10, 22, 4), sp=(-6, 14, 6), ch=(2, 18, 6), nk=(8, -18, -6), hd=(0, -6, 2), R=an((0.120, -0.340, 0.860), (-0.50, -0.42, 0.76), (-0.7, 0.4, -0.3), (1, 0.2, -0.3)), L=('back', (0.390, 0.140, 0.620)), heft=0.0, fl=64, wind=A(0, 0, 0), **STEP)
add('Parry', 20, [(0, FLICK), (3, key(FLICK, R=an((0.100, -0.330, 0.900), (-0.66, -0.20, 0.72), (-0.7, 0.4, -0.3), (1, 0.2, -0.3)), ch=(2, 22, 8)), 'out'), (9, key(FLICK, hip=(0.01, -0.02, -0.06), R=an((0.240, -0.280, 0.780), (0.10, -0.90, 0.30)), heft=0.4), 'io'), (20, G, 'io')])


# --- Waiting too long ------------------------------------------------------------------------------------------------------------------
LIFT = key(G, hip=STANCE['hip'] + A(0.012, 0.004, 0.012), plant=0.0, heft=0.15, R=an((0.375, 0.050, 0.625), (0.18, -0.20, -0.96)), hd=(0, 14, 5))
KNOCK = key(G, hip=STANCE['hip'] + A(-0.004, 0, -0.018), ch=STANCE['ch'] + A(5, 0, -2), hd=(5, 12, 2))
BRIM = key(G, hip=STANCE['hip'] + A(0.010, 0.012, 0.004), sp=STANCE['sp'] + A(2, 0, -4), ch=(6, -4, -8), nk=(24, 6, -4), hd=(10, 12, -8), L=('head', (0.215, -0.170, 0.985), dict(f=(-0.45, 0.05, 0.85), p=(-0.6, 0.5, 0.2), e=(1, -0.1, -0.5))), Lt=(8, 16, 26, 34, 40))
add('IdleFidget', 170, [(0, G), (16, LIFT), (21, KNOCK, 'in'), (32, key(KNOCK, hip=STANCE['hip'])), (42, LIFT), (47, KNOCK, 'in'), (62, G), (84, BRIM), (92, key(BRIM, hat=(9, 0, 5), hd=(12, 12, -12), Lat=(0.200, -0.180, 0.965))), (100, key(BRIM, hat=(-4, 0, -3), hd=(6, 12, -4), Lat=(0.225, -0.165, 1.000))), (112, key(BRIM, hat=(3, 0, 1), hd=(10, 10, -7))),
                        (118, key(BRIM, hat=(3, 0, 1), hd=(4, 12, 0), blink=1.0)), (122, key(BRIM, hat=(3, 0, 1), hd=(2, 12, 3))), (146, key(G, hat=(1, 0, 0), Lat=(0.390, 0.150, 0.610))), (170, G)])
