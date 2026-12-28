"""Getting about, getting out of the way, and the ledge. He is slow to start, slow to stop, and whenever it gets difficult he becomes a boulder."""
from air import BALL_
from basics import *
from grabs import SQUAT
from specials import HIDE, RISER, W as _W  # noqa: F401
from states import arm as limb, feet, gait, stomp, POLE
from motion import pose

# --- sprint: head down behind his shoulders, and the ground shakes ----------------------------------------------------------------------------------------
SPRINT = 25


def sprint(t):
    p = pose()
    c, u = TAU * t, 2 * t
    feet(p, t, 0.372, 0.480, -16, 46, 0.150, hold=0.26, swing_pitch=34, carry=0.45, x=0.176, knee=0.50, mid=0.022)
    over, late = cyc(t, (0.13, 1.0), (0.63, -1.0)), cyc(t - 0.05, (0.13, 1.0), (0.63, -1.0))
    drop = lambda v: cyc(v, (0.28, 1.0), (0.72, -1.0))                                   # (lowest just after the foot is down)
    p['hips'] = A(0.042 * over, -0.036, -0.040 - 0.046 * drop(u))
    p['hips_r'] = A(33 + 6 * drop(u - 0.05), -21 * cos(c - 0.1), 10 * over)
    p['spine'] = A(6, 5 * cos(c - 0.4), -3 * late)
    p['chest'] = A(6 + 7 * drop(u - 0.10), 31 * cos(c - 0.4), 4 * late)
    p['neck'] = A(-23 - 5 * drop(u - 0.14), -11 * cos(c - 0.5), 0)
    p['poke'] = -0.026 + 0.022 * drop(u + 0.2)
    p['head'] = A(14 + 6 * drop(u - 0.18), -3 * cos(c - 0.2), 2.5 * late)
    p['shell_up'] = 0.014 - 0.022 * drop(u - 0.16)
    for s, o in (('.l', 0.0), ('.r', np.pi)):
        q = -cos(c + o - 0.35)
        limb(p, s, WRIST + A(0.045 - 0.055 * max(0, q), -0.040 - (0.270 if q > 0 else 0.230) * q, 0.040 + 0.200 * max(0, q) + 0.100 * max(0, -q)), (-0.12, -0.45 - 0.60 * q, -0.70 + 0.65 * max(0, q)), (-0.90, 0.38, 0.0), POLE, 0.85)
    return p


gait('Sprint', SPRINT, 0.480 / 0.372, sprint)
RUN = S(hip=(0.028, -0.036, -0.040), lean=(31, -21, 7), sp=(6, 5, -1), ch=(3, 28, 2), nk=(-20, -10, 0), hd=(10, -3, 1), poke=-0.006, L=arm('ribs', at(0.030, 0.180, 0.110)), R=arm('across', at(-0.030, -0.290, 0.220)), la=(0.176, -0.219, 0.100), lf=(-16, 0, 0), ra=(0.176, 0.167, 0.213), rf=(42, 0, 0), rt=-30)
COIL = S(hip=(0, 0.050, -0.120), lean=(26, -18, -4), sp=(8, -5, 0), ch=(8, -16, 0), nk=(-14, 12, 0), hd=(14, 0, 0), poke=-0.080, L=arm('across', at(-0.060, -0.200, 0.110)), R=arm('ribs', at(0.020, 0.130, 0.080)), la=(0.200, 0.050, 0.080), ra=(0.206, 0.110, 0.080), rf=(6, 14, 0))
SHOVE = S(hip=(0, -0.090, -0.070), lean=(38, 8, 2), sp=(4, 4, 0), ch=(4, 10, 0), nk=(-28, -6, 0), hd=(12, 2, 0), poke=0.0, L=arm('ribs', at(0.030, 0.140, 0.070)), R=arm('across', at(-0.040, -0.200, 0.150)), la=(0.180, -0.150, 0.170), lf=(-6, 0, 0), ra=(0.200, 0.120, 0.128), rf=(44, 10, 0), rt=-36)
add('InitialDash', 13, [(0, part(G, COIL, .7, .6, .8, .6)), (4, COIL, 'out'), (8.5, SHOVE, 'in'), (13, RUN, 'io')])
# both heels in, sat back against it; the shell keeps going and knocks him on
HEELS = S(hip=(0, 0.110, -0.110), lean=(-13, -12, 0), sp=(4, 0, 0), ch=(4, -6, 0), nk=(4, 6, 0), hd=(10, 0, 0), poke=-0.030, shell=(4, 0, 0), L=arm('spread', (0.500, -0.260, 0.660)), R=arm('spread', (0.500, -0.170, 0.640)), la=(0.216, -0.130, 0.098), lf=(-20, 8, 0), ra=(0.220, -0.070, 0.096), rf=(-18, 12, 0))
SHUNT = S(hip=(0, -0.060, -0.100), lean=(26, 0, 0), sp=(8, 0, 0), ch=(8, 0, 0), nk=(-10, 0, 0), hd=(18, 0, 0), poke=-0.080, shell=(9, 0, 0), shup=0.014, L=arm('fist_', at(0.040, -0.120, 0.050)), R=arm('fist_', at(0.040, -0.100, 0.040)), la=(0.216, -0.110, 0.080), ra=(0.220, -0.050, 0.080), rf=(0, 12, 0))
# his fists are dragged on ahead of him by their own weight, then sink with him as he grinds to a stop
DRAG = key(HEELS, L=arm('fist_', at(0.060, -0.250, 0.170)), R=arm('fist_', at(0.090, -0.200, 0.130)), poke=0.016)
add('Skid', 30, [(0, part(RUN, HEELS, .6, .5, .5, .5)), (4, DRAG, 'out'), (12, key(DRAG, hip=(0, 0.086, -0.150), lean=(-4, -6, 0), hd=(14, 0, 0), poke=-0.040, shell=(7, 0, 0), L=arm('fist_', at(0.050, -0.190, 0.060)), R=arm('fist_', at(0.070, -0.140, 0.040)))), (17, SHUNT, 'in'), (22, key(SHUNT, hip=(0, -0.030, -0.080), lean=(16, 0, 0), shell=(0, 0, 0), shup=0.0), 'out'), (30, G)])
# the head goes first; what it's attached to follows in its own time, and the shell last of all
LOOK = S(hip=(0.020, 0.010, -0.040), lean=(8, -26, -4), sp=(2, -10, 0), ch=(3, -14, 0), nk=(-2, 24, 0), hd=(9, 4, 4), poke=0.020, shell=(0, -9, -3), L=arm('fist_', at(0.030, 0.030, 0.030)), R=arm('fist_', at(0.030, -0.060, 0.030)), la=(0.196, -0.020, 0.110), lf=(-8, -10, 0))
add('Turn', 11, [(0, LOOK), (5, S(hip=(-0.014, -0.004, -0.050), lean=(10, -6, 5), sp=(2, -5, 0), ch=(4, -8, 0), nk=(-3, 8, 0), hd=(10, 5, 0), poke=0.008, shell=(0, -12, 4), L=arm('fist_', at(0.030, -0.040, 0.020)), R=arm('fist_', at(0.030, 0.0, 0.020))), 'out'), (8.5, S(hip=(0, 0, -0.024), lean=(7, 5, 0), ch=(3, 4, 0), hd=(7, 0, 0), shell=(0, 6, -2)), 'in'), (11, G, 'out')])
add('DashTurn', 11, [(0, key(LOOK, hip=(0.02, 0.080, -0.090), lean=(2, -30, -6))), (4.5, key(COIL, shell=(0, -12, 4), hip=(0, 0.040, -0.126)), 'out'), (8.5, SHOVE, 'in'), (11, RUN)])
add('RunTurn', 14, [(0, key(HEELS, lean=(-10, -34, -6), hd=(8, 2, 0), nk=(2, 26, 0))), (5, key(COIL, hip=(0.010, 0.060, -0.140), shell=(4, -14, 5), poke=-0.090), 'out'), (10, SHOVE, 'in'), (14, RUN)])

# --- shield: the same way in as Geode, but on his feet and ready to come out ---------------------------------------------------------------------------------------
UPHIDE = key(HIDE, hip=(0, 0.020, -0.104), lean=(17, 0, 0), poke=-0.150, shell=(7, 0, 0))
add('ShieldOn', 6, [(0, part(G, UPHIDE, .45, .5, .8, .6)), (3.5, key(UPHIDE, hip=(0, 0.024, -0.122), poke=-0.165, shell=(11, 0, 0)), 'out'), (6, UPHIDE)])
add('Shield', 72, [(0, UPHIDE), (36, key(UPHIDE, hip=(0, 0.022, -0.112), shell=(8, 0, 0), shup=0.003))], loop=True)
add('ShieldOff', 11, [(0, UPHIDE), (5, S(hip=(0, 0, -0.050), lean=(6, 0, 0), ch=(-4, 0, 0), hd=(5, 0, 0), poke=-0.070, shup=0.012, L=arm('fist_', at(0.060, -0.140, 0.080)), R=arm('fist_', at(0.060, -0.120, 0.070))), 'out'), (11, key(G, poke=0.012))])
add('ShieldHit', 14, [(0, key(UPHIDE, hip=(0, 0.075, -0.104), lean=(4, 0, 3), shell=(-5, 0, 4), poke=-0.170)), (5, key(UPHIDE, hip=(0, 0.010, -0.124), lean=(22, 0, -2), shell=(13, 0, -3)), 'out'), (14, UPHIDE)])
OPEN_ = S(hip=(0, 0.080, 0.0), lean=(-16, 0, 6), sp=(-8, 0, 0), ch=(-14, 0, 4), nk=(10, 0, 0), hd=(-20, 0, 10), poke=0.060, shell=(-8, 0, 0), shup=0.050, L=arm('flop', (0.500, -0.120, 0.860)), R=arm('flop', (0.500, -0.100, 0.840)), la=(0.216, -0.080, 0.130), lf=(-20, 8, 0), ra=(0.216, 0.080, 0.104), rf=(24, 12, 0), rt=-20)
REEL = S(hip=(0.020, 0.020, -0.090), lean=(20, 0, 8), sp=(8, 0, 0), ch=(8, 0, 4), nk=(6, 0, 0), hd=(26, 0, 14), poke=0.030, shell=(4, 0, 4), L=arm('limp', at(0.020, -0.100, -0.020)), R=arm('limp', at(0.030, -0.080, 0.010)), la=(0.226, -0.060, 0.080), ra=(0.216, 0.070, 0.080), rf=(0, 16, 0))
add('ShieldBreak', 40, [(0, UPHIDE), (4, OPEN_, 'out3'), (12, key(OPEN_, hip=(0, 0.095, -0.010), hd=(-26, 0, 14))), (20, key(REEL, lean=(6, 0, 4), shup=-0.010), 'in'), (28, key(REEL, hip=(0.030, 0.0, -0.110), lean=(26, 0, 10)), 'out'), (40, REEL)])


def dizzy(f, k):
    """His head goes round on the end of his neck; the shell goes round after it; his knees are not in charge."""
    u = TAU * f / 112
    k['hd'] = k['hd'] + A(9 * cos(u), 14 * sin(u), 12 * sin(u + 0.5))
    k['nk'] = k['nk'] + A(7 * cos(u + 0.3), 9 * sin(u + 0.3), 0)
    k['hip'] = k['hip'] + A(0.034 * sin(u - 0.6), 0.024 * cos(u - 0.6), 0.008 * cos(2 * u))
    k['lean'] = k['lean'] + A(4 * cos(u - 0.9), 0, -7 * sin(u - 0.9) - 8)
    k['shell'] = k['shell'] + A(3 * cos(u - 1.5), 0, 4 * sin(u - 1.5) - 4)
    for h, o in (('L', 0), ('R', 0.5)):
        k[h + 'at'] = k[h + 'at'] + A(0.016 * sin(u - 1.4 + o), 0.026 * cos(u - 1.4 + o), 0)


add('Dizzy', 112, [(0, REEL)], loop=True, live=dizzy)
# parry: the two braces, straight into it
SHUTOUT = aim(S(hip=(0, -0.070, -0.080), lean=(20, 0, 0), sp=(4, 0, 0), ch=(4, 0, 0), nk=(-10, 0, 0), hd=(12, 0, 0), poke=-0.090, shell=(5, 0, 0), la=(0.206, -0.130, 0.080), ra=(0.216, 0.100, 0.100), rf=(24, 14, 0), rt=-20), L=((-0.36, -1, 0.12), 0.345, 'guard', dict(f=(-0.75, -0.25, 0.65), p=(-0.3, 0.9, 0), e=(0.8, 0, -0.6))), R=((-0.36, -1, -0.02), 0.345, 'guard', dict(f=(-0.75, -0.25, 0.65), p=(-0.3, 0.9, 0), e=(0.8, 0, -0.6))))
add('Parry', 20, [(0, part(UPHIDE, SHUTOUT, .8, .8, .9, .9)), (2.5, SHUTOUT, 'out'), (8, key(SHUTOUT, hip=(0, -0.076, -0.094))), (20, G)])

# --- dodges ---------------------------------------------------------------------------------------------------------------------------------------------------------------
DUCK = S(hip=(0.040, 0.060, -0.130), lean=(12, -34, -13), sp=(6, -8, -4), ch=(6, -14, -5), nk=(-2, 10, 0), hd=(12, -20, -6), poke=-0.165, shell=(10, -6, -4), L=arm('across', (0.040, -0.380, 0.600)), R=arm('across', (0.080, -0.360, 0.520)), **SQUAT)
add('SpotDodge', 26, [(0, part(G, DUCK, .45, .5, .8, .5)), (4, DUCK, 'out'), (9, key(DUCK, hip=(0.044, 0.066, -0.144))), (15, key(DUCK, hip=(0.030, 0.050, -0.120), lean=(14, -20, -8))), (20, S(hip=(0, 0.010, -0.040), lean=(6, 6, 0), ch=(3, 4, 0), hd=(8, 0, 0), poke=-0.080, shell=(-3, 4, 0))), (26, key(G, poke=0.012), 'out')])


def rolls(n, way, times=1, first=0, last=None, end=None):
    """Tucks, goes over like a boulder, and is stood up by it. way: 1 forward, -1 back."""
    last = last or n * 0.76
    B_ = key(BALL_, sit=1.0, off=(0, 0, 0), poke=-0.150)
    T = 360 * way * times
    ks = [(first, S(hip=(0, 0.02 * way, -0.110), lean=(28, 0, 0), sp=(10, 0, 0), ch=(8, 0, 0), nk=(-6, 0, 0), hd=(20, 0, 0), poke=-0.100, L=arm('across', (0.140, -0.380, 0.580)), R=arm('across', (0.170, -0.360, 0.500)))),
          (first + 0.10 * n, key(B_, turn=(30 * way, 0, 0), hip=(0, 0, -0.030)), 'out')]
    m = 5 * times
    for i in range(1, m + 1):
        ks.append((first + 0.10 * n + (last - first - 0.10 * n) * i / m, key(B_, turn=(30 * way + (T - 58 * way) * i / m, 0, 0)), 'lin'))
    return ks + [(last + (n - last) * 0.42, key(RISER, turn=(T, 0, 0)), 'out'), (n, key(end or G, turn=(T, 0, 0)), 'io')]


add('Roll', 30, rolls(30, 1))
add('RollBack', 35, rolls(35, -1))
add('TechRoll', 40, rolls(40, 1))
add('TechRollBack', 40, rolls(40, -1))
MID = key(AIR, piv=(0, 0.050, 0.600))                                    # (he turns about his middle, shell and all, so it doesn't dip under his feet)
TUCKED = key(BALL_, poke=-0.160, piv=MID['piv'])
add('AirDodge', 49, [(0, part(MID, TUCKED, .5, .5, .8, .5)), (4, TUCKED, 'out'), (8, key(TUCKED, turn=(-20, 0, 0))), (29, key(TUCKED, turn=(-372, 0, 0)), 'lin'), (36, key(MID, turn=(-352, 0, 0), poke=-0.060, L=arm('spread', (0.500, -0.180, 0.740)), R=arm('spread', (0.500, -0.150, 0.730))), 'out'), (49, key(MID, turn=(-360, 0, 0)))], air=True)

# --- the ledge: one hand, all that weight (the edge: 0.36 m ahead of him, 0.94 m up) -----------------------------------------------------------------------------------------------
LIP = dict(f=(0.05, -0.95, 0.10), p=(0, -0.10, -1), e=(0.9, 0.3, -0.5), c=0.35, w=1)
HUNG = key(AIR, hip=(0.020, 0.030, -0.020), lean=(-5, -16, -9), sp=(-2, -5, -4), ch=(-4, -10, -5), nk=(0, 14, 0), hd=(-14, -6, 6), poke=0.0, shell=(-4, 0, -3), L=arm('hold_on', (0.150, -0.330, 0.945), **LIP), R=arm('limp', at(0.030, -0.030, -0.010)), la=(0.206, 0.0, 0.086), lf=(26, 8, 0), lw=1, ra=(0.200, 0.040, 0.076), rf=(34, 8, 0), rw=1)


def sway(f, k):
    u = TAU * f / 112
    k['lean'] = k['lean'] + A(3.0 * sin(u), 3 * sin(u - 0.4), 2.5 * sin(u + 0.8))
    k['shell'] = k['shell'] + A(2.4 * sin(u - 0.9), 0, 2.2 * sin(u - 0.2))
    for a, o in (('la', 0.0), ('ra', 0.5)):
        k[a] = k[a] + A(0, 0.022 * sin(u - 0.9 + o), 0)
    k['Rat'] = k['Rat'] + A(0, 0.022 * sin(u - 1.1), 0)
    k['hd'] = k['hd'] + A(1.5 * sin(2 * u), 6 * sin(u - 0.5), 0)


add('LedgeHang', 112, [(0, HUNG)], loop=True, air=True, live=sway)
add('LedgeCatch', 12, [(0, key(HUNG, hip=(0.02, 0.05, 0.010), lean=(-22, -20, -12), la=(0.2, -0.13, 0.110), ra=(0.2, -0.10, 0.100), shup=0.030)), (5.5, key(HUNG, hip=(0.02, 0.040, -0.028), lean=(9, -18, -12), la=(0.2, 0.09, 0.100), ra=(0.2, 0.12, 0.100), shup=-0.006, poke=-0.050), 'out'), (12, HUNG)], air=True)
# Up it. The game carries him from the hang to standing room in a straight line over `rise` frames (up at 1.3 times the pace, so he is level
# after 0.77 of it), and that line cuts the corner. So he keeps off the edge and pulls himself higher than he's carried, until he can go over it.
def lift(f, rise, ahead=0.36, up=0.94, room=0.40):
    """How far the game has carried him by frame f: (in over the edge, up)."""
    t = min(1.0, f / rise)
    return (ahead + room) * t, up * min(1.0, 1.3 * t)


def climb(rise, first):
    ks = [(0, HUNG)]
    for f, out, high, k in ((4, 0.09, 0.09, key(HUNG, hip=(0, 0.040, -0.034), lean=(4, 0, 0), sp=(2, 0, 0), ch=(0, 0, 0), nk=(-6, 6, 0), poke=0.020)),
                            (first, 0.17, 0.26, key(HUNG, hip=(0, 0.0, 0.040), lean=(40, 0, 0), sp=(14, 0, 0), ch=(8, 0, 0), nk=(-26, 0, 0), hd=(12, 0, 0), poke=-0.060, shell=(6, 0, 0), la=(0.216, 0.060, 0.170), ra=(0.216, 0.090, 0.150)))):
        went, rose = lift(f, rise)
        grip = arm('hold_on', (0.230, -0.345 + went - out, max(0.945 - rose - high, 0.16)), **LIP)
        ks.append((f, key(k, off=(0, out, high), L=grip, R=grip), 'in' if f == first else 'out'))
    return ks


def over(rise, f, k):
    """k, held up off the edge by as much as he is still being carried."""
    return key(k, off=(0, 0.05 * (f < rise * 0.7), max(0.0, 0.94 - lift(f, rise)[1])))


up_and = lambda rise, first, ks: climb(rise, first) + [(f, over(rise, f, k), *e) if f < rise * 0.77 else (f, k, *e) for f, k, *e in ks]
PULLUP = climb(18, 8)[2][1]
add('LedgeGetup', 33, up_and(18, 8, rolls(33, 1, 1, first=11, last=25)))
add('LedgeRoll', 49, up_and(12, 6.5, rolls(49, 1, 2, first=9.5, last=39)))
add('LedgeJump', 10, [(0, HUNG), (5.5, key(PULLUP, hip=(0, 0.02, -0.010), la=(0.210, -0.110, 0.210), ra=(0.210, -0.100, 0.200)), 'out'), (10, key(AIR, lean=(-4, 0, 0), ch=(-6, 0, 0), poke=0.030), 'out')], air=True)
add('LedgeTrumped', 30, [(0, HUNG), (7, key(FALL, lean=(-24, 0, -6), hd=(-10, 0, 0), poke=0.040, L=arm('flop', (0.480, -0.180, 0.860)), R=arm('flop', (0.490, -0.140, 0.820))), 'out'), (18, key(FALL, lean=(4, 0, 4))), (30, FALL)], air=True)

# --- up off the ledge or the floor with a blow ------------------------------------------------------------------------------------------------------------------------------------------
from specials import SLAM, SUNK, UPAGAIN, FLAT  # noqa: E402
B_ = key(BALL_, sit=1.0, off=(0, 0, 0))
mvs('ledgeAttack', 'LedgeAttack', climb(14, 8) + [(13, key(B_, turn=(60, 0, 0)), 'in'), (18, key(B_, turn=(200, 0, 0)), 'lin'), (22, key(B_, turn=(310, 0, 0)), 'lin'), (24.5, key(UPAGAIN, sit=1, turn=(352, 0, 0), L=arm('raise', (0.260, -0.340, 0.900)), R=arm('raise', (0.260, -0.340, 0.900)), hip=(0, -0.020, -0.060)), 'out'), (27, key(SLAM, turn=(360, 0, 0)), 'in'), (30, key(SUNK, turn=(360, 0, 0)), 'out'), (40, key(SUNK, turn=(360, 0, 0), hip=(0, -0.130, -0.136))), (49, key(UPAGAIN, turn=(360, 0, 0))), (60, key(G, turn=(360, 0, 0), poke=0.012))])
SPUN = aim(key(FLAT, turn=(0, 0, 0), sit=0, poke=-0.080, hd=(26, 0, 0), la=(0.300, -0.100, 0.120), lf=(4, 18, 0), ra=(0.300, -0.080, 0.110), rf=(6, 18, 0)), L=((0.98, -0.30, 0.25), 0.392, 'flop', dict(c=0.8)), R=((0.98, -0.30, 0.25), 0.392, 'flop', dict(c=0.8)))
top = lambda yaw, pitch=-90, **k: key(SPUN, turn=(pitch, yaw, 0), sit=1, **k)
STOOD = lambda yaw: [(39, key(RISER, turn=(0, yaw, 0)), 'out'), (50, key(G, turn=(0, yaw, 0), poke=0.012))]
mvs('getupAttack', 'GetUpAttack', [(0, FLAT), (7, key(TUCKED, sit=1, turn=(-96, 34, 0)), 'out'), (11, key(TUCKED, sit=1, turn=(-94, 40, 0))), (18, top(-180), 'in'), (23, top(-400), 'lin'), (29, top(-620, -84), 'out'), (34, key(B_, turn=(-46, -712, 0)), 'in')] + STOOD(-720))
PRONE = key(K, hip=(0, 0.060, -0.200), lean=(62, 0, 0), sp=(8, 0, 0), ch=(4, 0, 0), nk=(-40, 0, 0), hd=(20, 0, 14), poke=-0.030, sit=1, L=arm('floor_', (0.420, -0.420, 0.104), w=1), R=arm('floor_', (0.440, -0.300, 0.104), w=1, f=(0.4, -0.9, -0.1)))
SCYTHE = lambda yaw: key(aim(S(hip=(0, 0, -0.130), lean=(28, 0, 0), sp=(6, 0, 0), ch=(6, 0, 0), nk=(-14, 0, 0), hd=(12, 0, 0), poke=-0.100, **SQUAT), L=((1, -0.25, -0.35), 0.392, 'flop', dict(f=(0.95, -0.3, -0.2), c=0.8)), R=((0.10, -1, -0.35), 0.392, 'backhand', dict(f=(0.0, -1, -0.2)))), turn=(0, yaw, 0))
mvs('getupAttackDown', 'GetUpAttackDown', [(0, PRONE), (6, key(PRONE, hip=(0, 0.090, -0.180), poke=-0.100, hd=(24, 0, 0)), 'out'), (12, key(SCYTHE(60), L=arm('across', (0.10, -0.38, 0.52)), R=arm('across', (0.12, -0.36, 0.46))), 'io'), (17, SCYTHE(0), 'in'), (22, SCYTHE(-180), 'lin'), (28, SCYTHE(-330), 'lin'), (33, SCYTHE(-372), 'out')] + STOOD(-360))
SAT = S(hip=(0, 0.060, -0.200), lean=(-14, 0, 0), sp=(6, 0, 0), ch=(6, 0, 0), nk=(0, 0, 0), hd=(12, 0, 0), poke=-0.030, sit=1, L=arm('floor_', (0.400, 0.120, 0.110), w=1, f=(0.6, 0.6, -0.2)), R=arm('floor_', (0.410, 0.140, 0.110), w=1, f=(0.6, 0.6, -0.2)), la=(0.226, -0.210, 0.090), lf=(-46, 10, 0), ra=(0.226, -0.190, 0.090), rf=(-46, 12, 0), lk=(0.7, -0.4, 1), rk=(0.7, -0.4, 1))
KICK = key(SAT, hip=(0, -0.040, -0.150), lean=(-34, 0, 0), poke=-0.060, la=(0.190, -0.320, 0.170), lf=(-50, 6, 0), ra=(0.190, -0.310, 0.160), rf=(-50, 6, 0))
mvs('getupAttackTrip', 'GetUpAttackTrip', [(0, SAT), (5, key(SAT, la=(0.220, -0.150, 0.210), ra=(0.220, -0.130, 0.200), lean=(-4, 0, 0), sp=(14, 0, 0), poke=-0.080), 'out'), (10, key(SAT, la=(0.216, -0.130, 0.220), ra=(0.216, -0.110, 0.210), lean=(0, 0, 0), sp=(16, 0, 0), poke=-0.100)), (15, KICK, 'lin'), (19, key(KICK, hip=(0, -0.050, -0.150)), 'out'), (28, key(SAT, lean=(10, 0, 0))), (36, RISER, 'io'), (46, key(G, poke=0.012))], wind=10, lead=(1.4, 0.8, 1.0, 1.0))
