"""The rest of getting about: jogging, stopping, turning, ducking, dodging, the ledge, and being knocked around.
On land everything he does is a near miss; in the air nothing is. Hit, his head goes first and the crate finishes the job."""
from air import MID
from basics import *
from ground import EARS
from grabs import LAID, PRONE, RISER, SAT, TUCKED, beat, up_on
from states import ARM, PALM, POLE, WRIST, arm as arm_, cyc, feet, gait, pose

part = lambda a, b, k, **o: key(mix(a, b, k), still=0, **o)
# --- the jog: flat feet, elbows out, the crate always half a beat out ---------------------------------------------------------------------------------------------------------
JOG_N, JOG_STRIDE, JOG_SPEED = 24, .262, .0310                                           # (.62 of the game's units a frame)
JOG_DUTY = JOG_STRIDE / (JOG_SPEED * JOG_N)


def jog(t):
    p = pose()
    c, u = TAU * t, 2 * t
    feet(p, t, JOG_DUTY, JOG_STRIDE, -20, 36, .046, x=.112, toe_out=8, knee=.38, mid=.010, flop=28, clear=.020, kick=.050, hold=.3, swing_pitch=34, carry=.5)
    over = cyc(t, (.17, 1.0), (.67, -1.0))
    high = cyc(u, (.18, -1.0), (.74, 1.0))
    late = cyc(u - .16, (.18, -1.0), (.74, 1.0))
    p['hips'] = A(.022 * over, .012, -.012 + .024 * high)
    p['hips_r'] = A(15 - 2.5 * high, -17 * cos(c - .1), 7.0 * over)
    p['spine'] = A(2, 6 * cos(c - .45), -2.0 * over)
    p['chest'] = A(-3 - 3.0 * late, 13 * cos(c - .55), -1.0 * over)
    p['neck'] = A(-7, 0, 0)
    p['head'] = A(3 - 1.5 * late, -1.5 * cos(c - .4), 1.5 * over)
    p['crate'] = A(5 * late, 5 * cos(c - 1.3), -5 * cyc(t - .16, (.17, 1.0), (.67, -1.0)))  # out of time
    for s, m, o in (('.l', 1, 0.0), ('.r', -1, np.pi)):
        ahead = cos(c + o + np.pi - .35)
        flap = sin(u * TAU - .9 + (.4 if m > 0 else 0))
        arm_(p, s, WRIST + A(.052 + .020 * flap, -.030 - .075 * ahead, .046 + .034 * flap), ARM + A(.80, -.50 * ahead, .30 + .30 * flap), PALM + A(.25, 0, -.60), POLE, .05, q=(4 - 8 * flap, 8 - 12 * flap, 12 - 16 * flap, 8 - 10 * flap), spread=8 + 5 * flap)
    return p


gait('Jog', JOG_N, JOG_SPEED * JOG_N, jog, .70)

# --- starting, stopping, turning -------------------------------------------------------------------------------------------------------------------------------------------------
RUNP = N(hip=(0, .010, .000), lean=(36, -8, 0), sp=(2, 0, 0), ch=(0, 4, 0), nk=(-14, 0, 0), hd=(4, 0, 0), reach=.020, la=(.100, -.110, .110), lf=(-6, 2, 0), ra=(.100, .130, .130), rf=(48, 4, 0), rt=-40, **wings(30, 20, 36, 32, 10, .1))
COIL = N(hip=(0, .040, -.090), lean=(24, 0, 0), sp=(8, 0, 0), ch=(7, 0, 0), nk=(-18, 0, 0), hd=(5, 0, 0), reach=-.016, la=(.140, -.050, .080), ra=(.136, .100, .092), rf=(20, 8, 0), rt=-20, **wings(52, 26, 66, 36, 12, .15))
SHOVE = N(hip=(0, -.050, -.040), lean=(44, -6, 0), sp=(0, 0, 0), ch=(-4, 4, 0), nk=(-16, 0, 0), hd=(1, 0, 0), reach=.026, la=(.106, -.150, .130), lf=(-14, 2, 0), ra=(.120, .150, .120), rf=(48, 6, 0), rt=-46, **wings(-20, 30, -30, 44, -8, .1))
add('InitialDash', 13, [(0, part(G, COIL, .7)), (5, COIL, 'out'), (9, SHOVE, 'in'), (13, RUNP, 'io')])
HEELS = N(hip=(0, .090, -.050), lean=(-17, 0, 0), sp=(-3, 0, 0), ch=(-4, 0, 0), nk=(11, 0, 0), hd=(3, 0, 0), reach=.004, la=(.150, -.150, .104), lf=(-26, 8, 0), lk=(.4, -1, .2), ra=(.146, -.070, .098), rf=(-22, 12, 0), rk=(.5, -1, .2), grip=-26, **{**wings(26, -34, 40, -54, 20, 0, 14), **wing('R', 16, -30, 30, -50, 20, 0, 14)})
SHUNT = N(hip=(0, -.020, -.070), lean=(30, 0, 0), sp=(8, 0, 0), ch=(8, 0, 0), nk=(-20, 0, 0), hd=(9, 0, 0), reach=.010, la=(.150, -.120, .080), lf=(0, 8, 0), ra=(.146, .030, .080), rf=(0, 14, 0), Lwg=.35, Rwg=.35, Lwa=(30, 30, 30, 44, 0, .3), Rwa=(24, 34, 24, 48, 0, .3))
add('Skid', 30, [(0, part(RUNP, HEELS, .65)), (4, HEELS, 'out'), (12, key(HEELS, hip=(0, .086, -.070), lean=(-14, 0, 0))), (16.5, SHUNT, 'in'), (20, key(SHUNT, hip=(0, -.026, -.082), lean=(33, 0, 0), Lwg=0, Rwg=0), 'out'), (25, S(hip=(-.010, -.004, -.006), lean=(-2, -5, -2), ch=(-6, -2, 1.5), nk=(6, 2, 0), crup=.006)), (30, G)])
# he looks round first, and the rest of him is brought along
ROUND = N(hip=(.012, .010, -.034), lean=(5, -34, -4), sp=(2, -10, 0), ch=(2, -16, 3), nk=(-3, 24, 0), hd=(4, 14, 4), la=(.146, -.030, .080), ra=(.140, .070, .080), L=arm('hang', at(.050, -.060, .050)), R=arm('hang', at(.060, .040, .060)), Lsp=8, Rsp=8)
add('Turn', 11, [(0, ROUND), (4.5, key(ROUND, hip=(-.006, .000, -.040), lean=(6, -10, 3), ch=(2, -4, 0), nk=(-3, 8, 0), hd=(4, 4, 0), crate=(0, -8, 5)), 'out'), (8, S(hip=(-.014, -.002, -.014), lean=(3, 2, -3), ch=(0, 3, 2), crate=(0, 6, -2)), 'in'), (11, G, 'out')])
add('DashTurn', 11, [(0, key(ROUND, hip=(0, .060, -.070), lean=(0, -30, -6), **wings(30, 20, 36, 30, 10, .3))), (4, key(COIL, hip=(0, .040, -.104)), 'out'), (8, SHOVE, 'in'), (11, RUNP)])
add('RunTurn', 14, [(0, key(HEELS, lean=(-12, -36, -6), nk=(6, 24, 0))), (6, key(COIL, hip=(.010, .060, -.116), lean=(20, -10, -4)), 'out'), (10.5, SHOVE, 'in'), (14, RUNP)])

# --- ducking: he does not move from there ----------------------------------------------------------------------------------------------------------------------------------------------
add('CrouchDown', 10, [(0, part(G, K, .55)), (5, key(K, hip=(-.004, .034, -.134), lean=(30, -4, -2)), 'out'), (10, K)])


def ducked(f, k):
    u = TAU * f / 120
    k['hip'] = k['hip'] + A(0, 0, .004 * sin(u))
    k['ch'] = k['ch'] + A(-1.6 * sin(u - .3), 0, 0)
    peek = bump(f, 66, 71, 96)                                                            # one look up to see whether it has gone off
    k['hd'], k['nk'], k['reach'] = k['hd'] + A(-9, 0, -6) * peek, k['nk'] + A(-5, 0, 0) * peek, k['reach'] + .014 * peek
    k['Lq'] = k['Lq'] + drum(f, 14, 6, 14)


add('Crouch', 120, [(0, K)], loop=True, live=ducked)
add('CrouchUp', 13, [(0, part(K, G, .35)), (6, S(hip=(-.010, -.004, .002), lean=(-2, -5, -2), ch=(-7, -2, 1.5), nk=(6, 2, 0), crup=.006), 'out'), (13, G)])

# --- the air ----------------------------------------------------------------------------------------------------------------------------------------------------------------------------------
PLUMB = key(FALL, still=0, lean=(-3, 0, 0), sp=(0, 0, 0), ch=(-4, 0, 0), nk=(4, 0, 0), hd=(24, 0, 0), jaw=0, puff=-.3, la=(.100, -.020, .072), lf=(28, 2, 0), ra=(.094, .000, .078), rf=(34, 2, 0), grip=10, **wings(58, 40, 80, 56, 8, .72))
add('FastFall', 26, [(0, PLUMB)], loop=True, air=True, live=lambda f, k: k.update(Lfx=k['Lfx'] + 5 * sin(TAU * f / 13), Rfx=k['Rfx'] + 5 * sin(TAU * f / 13 + 1.7), turn=k['turn'] + A(0, 0, 1.6 * sin(TAU * f / 26))))
GLIDE = key(AIR, lean=(70, 0, 0), nk=(-28, 0, 0), hd=(0, 0, 0), reach=.026, **wings(14, 4, 8, 12, 6, 0, 6))
add('Glide', 96, [(0, GLIDE)], loop=True, air=True, live=lambda f, k: (soar(96, .55)(f, k), k.update(lean=k['lean'] + A(0, 0, 6 * sin(TAU * f / 96)), Lfx=k['Lfx'] + 2.5 * sin(TAU * f / 12), Rfx=k['Rfx'] + 2.5 * sin(TAU * f / 12 + 2))))
PUFFED = key(FALL, still=0, lean=(-14, 0, 0), sp=(-4, 0, 0), ch=(-10, 0, 0), nk=(8, 0, 0), hd=(-12, 0, 10), jaw=15, tg=.7, puff=.2, la=(.150, -.110, .150), lf=(-10, 8, 0), ra=(.146, -.070, .140), rf=(4, 10, 0), **wings(58, -4, 74, 10, 0, .35, 16))


def paddling(f, k):
    """Nothing left in him: little useless beats."""
    c = TAU * f / 64
    for U, o in (('L', 0.0), ('R', 1.1)):
        k[U + 'wa'] = k[U + 'wa'] + A(10 * sin(4 * c + o), 0, 16 * sin(4 * c + o - .9), 0, 5 * cos(4 * c + o), .08 * sin(4 * c + o))
    k['la'], k['ra'] = k['la'] + A(0, .036 * sin(4 * c), .016 * cos(4 * c)), k['ra'] - A(0, .036 * sin(4 * c), .016 * cos(4 * c))
    k['lean'], k['hd'] = k['lean'] + A(4 * sin(2 * c), 0, 7 * sin(c)), k['hd'] + A(0, 0, 8 * sin(c - .8))


add('FallSpecial', 64, [(0, PUFFED)], loop=True, air=True, live=paddling)
add('LandHard', 24, [(0, key(CRUSH, still=0, hip=(0, .026, -.120), Lwg=.5, Rwg=.5, Lwa=(40, 10, 40, 20, 0, .3), Rwa=(40, 10, 40, 20, 0, .3))), (3, key(CRUSH, still=0, hip=(0, .040, -.146), lean=(38, 0, 0), hd=(20, 0, 0)), 'out'), (9, key(CRUSH, still=0, hip=(0, .036, -.130), lean=(34, 0, 0), hd=(16, 0, 6))), (18, S(hip=(-.010, -.002, -.012), lean=(0, -5, -2), ch=(-5, -2, 1.5), nk=(5, 2, 0), crup=.006)), (24, G)])

# --- keeping out of trouble ---------------------------------------------------------------------------------------------------------------------------------------------------------------------
HID = N(hip=(0, .020, -.070), lean=(12, 0, 0), sp=(6, 0, 0), ch=(6, 0, 0), nk=(-8, 0, 0), hd=(10, 0, 0), reach=-.020, **WIDE, **{**wings(2, -48, 10, -132, 72, .05, -6), **wing('R', -8, -44, -2, -126, 72, .05, -6)})
add('ShieldOn', 6, [(0, part(G, HID, .6)), (4, key(HID, hip=(0, .028, -.084)), 'out'), (6, HID)])
add('Shield', 60, [(0, HID)], loop=True, live=lambda f, k: k.update(hip=k['hip'] + A(0, 0, .004 * sin(TAU * f / 60)), ch=k['ch'] + A(-1.4 * sin(TAU * f / 60 - .4), 0, 0), Lfx=k['Lfx'] + 2 * sin(TAU * f / 60), Rfx=k['Rfx'] + 2 * sin(TAU * f / 60 + 1)))
add('ShieldOff', 11, [(0, part(HID, G, .3, Lwg=.7, Rwg=.7)), (6, S(hip=(-.010, -.004, -.004), ch=(-7, -2, 1.5), nk=(6, 2, 0), L=arm('loose', (.400, -.110, .500)), R=arm('loose', (.390, -.080, .490))), 'out'), (11, G)])
add('ShieldHit', 14, [(0, key(HID, hip=(0, .066, -.090), lean=(2, 0, 3), hd=(16, 0, 5), ra=(.156, .110, .080))), (3, key(HID, hip=(0, .082, -.104), lean=(0, 0, 3), hd=(18, 0, 6), ra=(.156, .110, .080)), 'out'), (14, HID)])
BURST = N(hip=(0, .090, -.010), lean=(-20, 0, 6), sp=(-7, 0, 0), ch=(-14, 0, 0), nk=(16, 0, 0), hd=(-24, 0, 12), jaw=16, la=(.150, -.110, .130), lf=(-24, 6, 0), ra=(.150, .130, .080), rf=(0, 14, 0), **{**wings(48, 24, 62, 30, 10, 0, 16), **wing('R', 34, 30, 44, 40, 10, 0, 16)})
SWAY = N(hip=(0, .020, -.050), lean=(5, 0, 0), sp=(2, 0, 0), ch=(2, 0, 0), nk=(-4, 0, 0), hd=(10, 0, 0), jaw=9, tg=.8, **WIDE, L=arm('limp', at(.030, -.030, .010)), R=arm('limp', at(.030, .010, .010)))
add('ShieldBreak', 40, [(0, key(BURST, lean=(-12, 0, 3))), (5, BURST, 'out'), (15, key(BURST, hip=(-.040, .070, -.050), lean=(2, 0, -9), hd=(4, 0, -14), Lwg=.4, Rwg=.4), 'in'), (26, key(SWAY, hip=(.040, .030, -.060), lean=(9, 0, 8), hd=(12, 0, 14))), (40, SWAY)])


def dizzy(f, k):
    c = TAU * f / 56
    k['hip'] = k['hip'] + A(.050 * sin(c), .040 * cos(c), -.012 * (1 - cos(2 * c)))
    k['lean'] = k['lean'] + A(13 * cos(c), 9 * sin(c - .4), 11 * sin(c))
    k['ch'] = k['ch'] + A(8 * cos(c - .7), 0, -5 * sin(c - .7))
    k['hd'] = k['hd'] + A(17 * cos(c - 1.3), 14 * sin(c - 1.3), 19 * sin(c - 1.3))
    k['crate'] = k['crate'] + A(0, 0, -6 * sin(c - 1.6))


add('Dizzy', 112, [(0, SWAY)], loop=True, live=dizzy)
# (a parry: both wings thrown open in their face, chest first)
OPENS = N(hip=(0, -.040, .006), lean=(-7, 0, 0), sp=(-7, 0, 0), ch=(-16, 0, 0), nk=(10, 0, 0), hd=(-6, 0, 0), reach=.012, **STEP, **{**wings(26, -6, 36, -10, 14, 0, -10), **wing('R', 16, -4, 26, -8, 14, 0, -10)})
add('Parry', 20, [(0, key(HID, hip=(0, .030, -.080))), (3, OPENS, 'in'), (6, key(OPENS, hip=(0, -.044, .010), **wings(34, 6, 44, 6, 16, 0, 4)), 'out'), *home(OPENS, 6, 20)])
DUCK = N(hip=(.036, .044, -.150), lean=(42, -10, -12), sp=(12, 0, 0), ch=(12, 0, 0), nk=(-6, 0, 0), hd=(40, 0, -8), reach=-.024, la=(.180, -.040, .080), lf=(0, 12, 0), lk=(.9, -1, 0), ra=(.150, .090, .080), rf=(0, 20, 0), rk=(.8, -1, 0), **EARS)
add('SpotDodge', 26, [(0, part(G, DUCK, .55)), (4, DUCK, 'out'), (15, key(DUCK, hip=(.034, .042, -.140))), (20, S(hip=(0, .010, -.040), lean=(4, 6, 0), hd=(2, 0, 0), L=arm('ears', (.210, -.080, .740)), R=arm('hang', at(.03, -.03, .03)))), (26, G, 'out')])


def rolls(n, way, first=5, last=22, frm=G):
    """One big flat step, and then the floor. Forward over his bill, backward over the crate."""
    trip = N(hip=(0, -.060, -.070), lean=(46, 0, 0), sp=(8, 0, 0), ch=(8, 0, 0), nk=(-10, 0, 0), hd=(16, 0, 0), la=(.130, -.150, .090), lf=(-6, 4, 0), ra=(.130, .120, .130), rf=(40, 8, 0), rt=-30, L=arm('loose', (.380, -.240, .640)), R=arm('loose', (.390, -.200, .600)))
    tips = N(hip=(0, .110, -.090), lean=(-28, 0, 0), sp=(2, 0, 0), ch=(0, 0, 0), nk=(12, 0, 0), hd=(8, 0, 0), la=(.140, -.140, .150), lf=(-30, 4, 0), ra=(.140, -.020, .080), rf=(-16, 8, 0), L=arm('loose', (.410, -.200, .680)), R=arm('loose', (.410, -.160, .640)))
    d, span = way, last - first
    ball = lambda a, **o: key(TUCKED, turn=(a * d, 0, 0), **o)
    return [(0, part(frm, trip if d > 0 else tips, .6)), (first, trip if d > 0 else tips, 'out'), (first + .24 * span, ball(80), 'in'), (first + .52 * span, ball(178), 'lin'), (first + .78 * span, ball(276), 'lin'), (last, key(RISER, sit=1, turn=(352 * d, 0, 0), hip=(0, .020, -.120)), 'io'), (last + .45 * (n - last), key(S(hip=(-.010, -.002, -.006), ch=(-6, -2, 1.5), nk=(5, 2, 0), crup=.007), turn=(360 * d, 0, 0))), (n, key(G, turn=(360 * d, 0, 0)))]


add('Roll', 30, rolls(30, 1))
add('RollBack', 35, rolls(35, -1, 6, 25))
add('TechRoll', 40, rolls(40, 1, 4, 28))
add('TechRollBack', 40, rolls(40, -1, 4, 28))
NEAT = A_(piv=MID, hip=(0, .020, .010), lean=(82, 0, 0), sp=(-2, 0, 0), ch=(-4, 0, 0), nk=(-34, 0, 0), hd=(1, 0, 0), reach=.034, la=(.080, .080, .074), lf=(68, -4, 0), ra=(.076, .070, .078), rf=(66, -4, 0), **wings(-10, 60, -14, 82, 2, .74))
spun = lambda d, k=NEAT, **o: key(k, turn=(0, 0, d), **o)
add('AirDodge', 49, [(0, spun(-14)), (3.5, spun(-22), 'out'), (9, spun(120), 'in'), (15, spun(270), 'lin'), (20, spun(356), 'lin'), (24, spun(366), 'out'), (27, spun(360)), (33, spun(360, k=GLIDE, piv=MID, **wings(24, 0, 24, 6, 10, 0, 10)), 'in'), (49, key(AIR, piv=MID, turn=(0, 0, 360)))], air=True)

# --- the ledge: he bites it (the edge: .33 m ahead of him, .88 up) -----------------------------------------------------------------------------------------------------------------------------
EDGE, UP_ = .33, .88


def bites(k, over=.085, bite=.020):
    d = bill(k)
    return key(k, off=k['off'] + A(0, -EDGE - over - d[1], UP_ + bite - d[2]))


HANGS = A_(hip=(0, .030, .000), lean=(-6, 0, 0), sp=(-2, 0, 0), ch=(-6, 0, 0), nk=(-6, 0, 0), hd=(-14, 0, 0), reach=.046, jaw=15, puff=.2, la=(.110, .020, .070), lf=(38, 4, 0), ra=(.106, .050, .066), rf=(46, 4, 0), **HANDS, L=arm('hang', at(-.010, .000, -.010)), R=arm('hang', at(-.010, .020, -.012)))
HUNG = bites(HANGS)


def dangling(f, k):
    """He hangs from his beak like a coat, all of him swinging under it but the beak."""
    u = TAU * f / 112
    before = k['off'].copy()
    k['turn'] = k['turn'] + A(5.0 * sin(u), 0, 3.0 * sin(u + .9))
    k['nk'] = k['nk'] - A(3.0 * sin(u), 0, 0)
    k['hd'] = k['hd'] - A(5.0 * sin(u), 0, 3.0 * sin(u + .9))                             # (the head is told in the world, before the turn)
    for a, o in (('la', 0.0), ('ra', .6)):
        k[a] = k[a] + A(0, .030 * sin(u - .9 + o), 0)
    for h, o in (('L', 0.0), ('R', .5)):
        k[h + 'at'] = k[h + 'at'] + A(0, .026 * sin(u - 1.1 + o), 0)
    k['off'] = before
    k['off'] = bites(k)['off']


add('LedgeHang', 112, [(0, HUNG)], loop=True, air=True, live=dangling)
add('LedgeCatch', 12, [(0, bites(key(HANGS, lean=(-24, 0, 0), jaw=30, reach=.060, la=(.120, -.120, .110), ra=(.116, -.090, .100), **wings(50, 10, 60, 20, 0, .2, 10)), .060, .040)), (4, bites(key(HANGS, lean=(12, 0, 0), jaw=12, reach=.060, la=(.110, .110, .100), ra=(.106, .130, .096))), 'out'), (8, bites(key(HANGS, lean=(-12, 0, 0), la=(.110, -.040, .080), ra=(.106, -.020, .076)))), (12, HUNG)], air=True)


def lift(f, rise, room=.40):
    """How far the game has carried him by frame f: (in over the edge, up)."""
    t = min(1.0, f / rise)
    return (EDGE + room) * t, UP_ * min(1.0, 1.3 * t)


def climb(rise, first):
    """Two beats, still biting on the first of them; on the second he's over."""
    a, b = .42 * first, first
    (ia, ua), (ib, ub) = lift(a, rise), lift(b, rise)
    held = key(HANGS, jaw=12, **wings(66, 0, 78, 6, 10, .1))
    d = bill(held)
    return [(0, HUNG), (a, key(held, off=(0, -EDGE - .085 - d[1] + ia, UP_ + .02 - d[2] - ua)), 'out'), (b, key(UP, still=0, jaw=0, lean=(18, 0, 0), off=(0, ib * .42, max(0, UP_ - ub) + .10), **wings(-46, 8, -52, 18, -18, 0, 10)), 'in')]


clear_ = lambda rise, f, k: key(k, off=k['off'] + A(0, .04 * (f < rise * .7), max(0.0, UP_ - lift(f, rise)[1])))
up_and = lambda rise, first, ks: climb(rise, first) + [(f, clear_(rise, f, k), *e) for f, k, *e in ks]
LIT = key(CRUSH, still=0, hip=(0, .026, -.100), Lwg=.35, Rwg=.35, Lwa=(34, 10, 34, 20, 0, .3), Rwa=(34, 10, 34, 20, 0, .3))
add('LedgeGetup', 33, up_and(18, 9, [(14, key(FALL, still=0, off=(0, .10, .05), **wings(44, 4, 44, 14, 8, 0, 8))), (19, LIT, 'in'), (22, key(CRUSH, still=0, hip=(0, .030, -.112)), 'out'), (28, S(hip=(-.010, -.002, -.008), ch=(-6, -2, 1.5), nk=(5, 2, 0), crup=.006)), (33, G)]), air=True)
add('LedgeRoll', 49, up_and(12, 6.5, [(f + 10, k, *e) for f, k, *e in rolls(39, 1, 4, 26, FALL)[1:]]))
add('LedgeJump', 10, [(0, HUNG), (4, climb(18, 9)[1][1], 'out'), (10, key(UP, off=(0, .02, .10)), 'in')], air=True)
add('LedgeTrumped', 30, [(0, HUNG), (6, key(FALL, still=0, lean=(-26, 0, -8), hd=(-18, 0, 10), jaw=20, tg=.5, off=HUNG['off'] * .4, **wings(50, -10, 66, 0, 0, .1, 16)), 'out'), (18, key(FALL, still=0, lean=(6, 0, 5))), (30, FALL)], air=True)
FLY = key(UP, still=0, lean=(12, 0, 0), hd=(6, 0, 0))
KICKS = N(hip=(0, -.040, .020), lean=(-34, 0, 0), sp=(-4, 0, 0), ch=(-6, 0, 0), nk=(20, 0, 0), hd=(8, 0, 0), la=(.110, -.250, .170), lf=(-12, 4, 0), ra=(.106, -.236, .160), rf=(-12, 4, 0), lk=(.4, -1, .3), rk=(.4, -1, .3), grip=-30, **OFF, **wings(46, 24, 60, 36, 14, 0, 12))
mvs('ledgeAttack', 'LedgeAttack', climb(14, 7) + [(12, clear_(14, 12, key(FLY, off=(0, .050, .180), **wings(66, 0, 80, 6, 12, 0, 6)))), (17, key(FLY, off=(0, .080, .280), lean=(4, 0, 0), la=(.116, -.060, .200), ra=(.112, -.040, .190), **wings(-40, 6, -46, 16, -14, 0, 8)), 'out'), (21, key(FLY, off=(0, .090, .290), lean=(-6, 0, 0), la=(.116, -.110, .240), ra=(.112, -.100, .230), hd=(18, 0, 0), **wings(56, 10, 70, 20, 12, 0, 6))),
    (25, key(KICKS, off=(0, -.020, .090)), 'in'), (28, key(KICKS, off=(0, -.040, .060), lean=(-38, 0, 0)), 'out'), (34, key(LIT, hip=(0, .040, -.090)), 'in'), (39, key(CRUSH, still=0, hip=(0, .034, -.116)), 'out'), (49, S(hip=(-.010, -.002, -.010), ch=(-6, -2, 1.5), nk=(5, 2, 0), crup=.006)), (56, G)], air=True)

# =====================================================================================================================================================================================================================
# Being hit
# =====================================================================================================================================================================================================================
LOOSE = lambda a, b, **k: dict(L=arm('loose', a, **k), R=arm('loose', b, **k), Lsp=14, Rsp=14)


def struck(name, n, first, hit, back, air=False):
    """At once in the worst of it; a little further; then the crate arrives, and he pulls himself together."""
    ks = [(0, first), (.18 * n, hit, 'out'), (.45 * n, back)]
    ks += [(n, key(AIR, piv=first['piv']))] if air else home(back, .45 * n, n)
    add(name, n, ks, air=air)


H1 = N(hip=(0, .050, -.024), lean=(-12, 8, 3), sp=(-5, 0, 0), ch=(-10, 6, 2), nk=(12, 6, 0), hd=(-24, 18, 14), jaw=9, reach=.020, la=(.146, -.060, .094), lf=(-12, 4, 0), ra=(.150, .110, .080), rf=(0, 16, 0), **LOOSE((.420, -.150, .600), (.430, -.090, .560)))
H2 = key(H1, hip=(0, .070, -.040), lean=(-16, 10, 4), hd=(-34, 24, 18), jaw=12, reach=.030)
H3 = N(hip=(0, .056, -.076), lean=(14, 4, 0), sp=(6, 0, 0), ch=(6, 0, 0), nk=(-6, 0, 0), hd=(16, -4, -6), reach=-.014, la=(.146, -.050, .080), ra=(.150, .110, .080), rf=(0, 16, 0), L=arm('limp', at(.040, -.080, .040)), R=arm('limp', at(.040, -.040, .030)))
struck('Hit', 22, H1, H2, H3)
struck('HitFront', 23, key(H1, hd=(-20, -22, -16), lean=(-12, -8, -3)), key(H2, hd=(-30, -28, -20), lean=(-16, -11, -4)), key(H3, hd=(16, 6, 6)))
HB = N(hip=(0, -.066, -.040), lean=(24, 0, 0), sp=(-7, 0, 0), ch=(-14, 0, 0), nk=(-22, 0, 0), hd=(-26, 0, 8), jaw=12, reach=.036, crup=.014, la=(.146, -.130, .080), ra=(.146, .080, .110), rf=(32, 12, 0), rt=-28, **LOOSE((.410, .080, .560), (.420, .100, .540)))
struck('HitBack', 23, key(HB, hip=(0, -.050, -.034), hd=(-18, 0, 6)), HB, key(H3, hip=(0, -.070, -.080), lean=(32, 0, 0), la=(.146, -.130, .080), ra=(.146, .060, .080)))
HA = N(hip=(0, .012, -.130), lean=(20, 0, 0), sp=(10, 0, 0), ch=(10, 0, 0), nk=(6, 0, 0), hd=(42, 0, 8), reach=-.032, puff=.8, la=(.176, -.040, .080), lf=(0, 16, 0), lk=(.9, -1, 0), ra=(.172, .040, .080), rf=(0, 20, 0), rk=(.9, -1, 0), **LOOSE((.430, -.120, .600), (.430, -.100, .590)))
struck('HitAbove', 23, key(HA, hip=(0, .012, -.108), hd=(34, 0, 6)), HA, key(HA, hip=(0, .012, -.096), hd=(22, 0, -8), puff=0))
HL = N(hip=(0, .026, .034), lean=(-12, 0, 0), sp=(-7, 0, 0), ch=(-10, 0, 0), nk=(8, 0, 0), hd=(-62, 0, 8), jaw=6, reach=.044, la=(.146, -.010, .124), lf=(44, 6, 0), lt=-44, ra=(.146, .050, .124), rf=(44, 10, 0), rt=-44, **LOOSE((.420, -.050, .480), (.420, -.030, .470)))
struck('HitBelow', 23, key(HL, hd=(-48, 0, 5)), HL, key(H3, hip=(0, .030, -.090)))
HAIR = key(AIR, still=0, piv=MID, lean=(2, 8, 4), ch=(-12, 0, 0), nk=(8, 0, 0), hd=(-26, 10, 12), jaw=10, la=(.130, -.110, .130), ra=(.126, -.060, .110), **wings(40, -10, 56, 0, 6, .10, 16))
struck('HitAir', 24, key(HAIR, lean=(8, 6, 3)), key(HAIR, turn=(-12, 0, 0), hd=(-34, 12, 14)), key(AIR, still=0, piv=MID, lean=(36, 0, -5), hd=(10, 0, -4), **wings(26, 12, 18, 26, 10, .2)), air=True)
HV = key(H2, hip=(0, .110, -.050), lean=(-27, 16, 7), sp=(-9, 4, 0), ch=(-16, 10, 4), nk=(18, 0, 0), hd=(-48, 28, 22), jaw=20, tg=.4, reach=.046, la=(.140, -.140, .130), lf=(-30, 4, 0), ra=(.156, .150, .080), **LOOSE((.420, -.230, .760), (.440, -.130, .720)))
struck('HitHeavy', 30, key(HV, lean=(-19, 12, 5), hd=(-34, 20, 16)), HV, key(H3, hip=(0, .080, -.106), lean=(20, 0, 0), hd=(26, 0, -10), ra=(.156, .150, .080)))
add('HitStagger', 36, [(0, key(HV, lean=(-19, 12, 5), hd=(-34, 20, 16))), (6, HV, 'out'), (14, key(H3, hip=(-.044, .080, -.070), lean=(4, 0, -12), la=(.120, .030, .140), hd=(10, 0, -18), ra=(.176, .150, .080), jaw=6), 'in'), (22, key(H3, hip=(.044, .070, -.090), lean=(16, 0, 11), la=(.170, .030, .080), ra=(.130, .120, .130), rf=(20, 16, 0), hd=(14, 0, 14))), *home(key(H3, la=(.160, .010, .080)), 22, 36)])

# --- off his feet ---------------------------------------------------------------------------------------------------------------------------------------------------------------------------------
THROWN = A_(piv=MID, hip=(0, .030, .010), lean=(-10, 0, 0), sp=(4, 0, 0), ch=(2, 0, 0), nk=(10, 0, 0), hd=(6, 0, 8), jaw=14, puff=-.2, la=(.146, -.200, .190), lf=(-20, 8, 0), lk=(.4, -1, .3), ra=(.140, -.160, .160), rf=(-10, 10, 0), rk=(.4, -1, .3), **HANDS, **LOOSE((.340, -.300, .640), (.350, -.280, .600)))
add('Launch', 40, [(0, key(THROWN, turn=(-24, 0, 0))), (7, key(THROWN, turn=(-54, 0, 6)), 'out'), (18, key(THROWN, turn=(-66, 0, 12), hd=(12, 0, -10))), (40, key(THROWN, turn=(-78, 0, -4)))], air=True, live=lambda f, k: rattle(f, k, 0, .8, 20))
BALLED = key(THROWN, lean=(16, 0, 0), sp=(12, 0, 0), ch=(10, 0, 0), nk=(16, 0, 0), hd=(30, 0, 0), headw=0, jaw=8, la=(.120, -.110, .200), ra=(.116, -.080, .180))
add('Tumble', 44, [(0, key(BALLED, turn=(-70, 0, 0)))], loop=True, air=True, live=lambda f, k: k.update(turn=A(-70 - 360 * f / 44, 0, 10 * sin(TAU * f / 44)), Lat=k['Lat'] + A(.03 * sin(TAU * f / 22), .05 * cos(TAU * f / 22), 0), Rat=k['Rat'] + A(.03 * cos(TAU * f / 22), .05 * sin(TAU * f / 22), 0),
    la=k['la'] + A(0, .03 * sin(TAU * f / 22), 0), ra=k['ra'] + A(0, .03 * cos(TAU * f / 22), 0)))
add('Thrown', 30, [(0, key(THROWN, turn=(-14, 0, 0))), (9, key(THROWN, turn=(-64, 0, 14)), 'out'), (30, key(THROWN, turn=(-80, 0, -6)))], air=True)
CAUGHT = A_(hip=(0, 0, .010), lean=(-6, 0, 0), sp=(2, 0, 0), ch=(-2, 0, 0), nk=(4, 0, 0), hd=(-10, 0, 0), la=(.120, -.020, .090), lf=(24, 6, 0), ra=(.116, .020, .084), rf=(30, 6, 0), **wings(24, 4, 34, 10, 6, .05, 8))


def struggling(f, k):
    u = TAU * f / 60
    for a, o in (('la', 0.0), ('ra', np.pi)):
        k[a] = k[a] + A(0, .056 * sin(3 * u + o), .022 * (1 + sin(3 * u + o + 1.2)))
    for U, o in (('L', 0.0), ('R', 2.4)):                                                 # each wing for itself
        k[U + 'wa'] = k[U + 'wa'] + A(30 * sin(3 * u + o), 6 * cos(3 * u + o), 40 * sin(3 * u + o - .7), 0, 8 * cos(3 * u + o), .15 * max(0, cos(3 * u + o)))
    k['lean'], k['hd'] = k['lean'] + A(0, 7 * sin(3 * u), 5 * sin(2 * u)), k['hd'] + A(0, -9 * sin(2 * u - .5), 5 * sin(u))


add('Captured', 60, [(0, CAUGHT)], loop=True, air=True, live=struggling)
add('CapturedHit', 10, [(0, key(CAUGHT, lean=(-20, 8, 4), hd=(-26, 14, 10), jaw=14)), (2, key(CAUGHT, lean=(-24, 10, 5), hd=(-32, 16, 12), jaw=16), 'out'), (10, CAUGHT)], air=True)
add('Stuck', 50, [(0, key(CAUGHT, lean=(10, 0, 0), sp=(8, 0, 0), hd=(8, 0, 0), **HANDS, L=arm('chest', (.120, -.230, .480)), R=arm('chest', (.140, -.230, .430))))], loop=True, air=True, live=lambda f, k: k.update(lean=k['lean'] + A(0, 5 * sin(TAU * f * 5 / 50), 4 * sin(TAU * f * 4 / 50)), hd=k['hd'] + A(0, 0, 6 * sin(TAU * f * 5 / 50 - 1))))

# --- on the floor: the crate has him propped up like a beetle ---------------------------------------------------------------------------------------------------------------------------------------------


def lying(f, k):
    u = TAU * f / 110
    k['ch'] = k['ch'] + A(-2.4 * sin(u), 0, 0)
    k['turn'] = k['turn'] + A(1.6 * sin(u - .4), 0, 2.4 * sin(u + 1))
    k['puff'], k['hd'] = k['puff'] + .3 * sin(u - .3), k['hd'] + A(0, 0, 5 * sin(u - .7))
    k['lf'] = k['lf'] + A(-18 * (bump(f, 60, 64, 70) + bump(f, 71, 75, 82)), 0, 0)         # one foot twitches


add('Lie', 110, [(0, LAID)], loop=True, live=lying)
add('LieDown', 26, [(0, key(LAID, turn=(-54, 0, 5), off=(0, 0, .02))), (4, key(LAID, turn=(-94, 0, 0), la=(.156, -.170, .200), ra=(.150, -.130, .170), jaw=16), 'out'), (11, key(LAID, turn=(-68, 0, -5))), (17, key(LAID, turn=(-86, 0, 3)), 'in'), (26, LAID)])
add('LieFaceDown', 110, [(0, PRONE)], loop=True, live=lambda f, k: k.update(ch=k['ch'] + A(-2.0 * sin(TAU * f / 110), 0, 0), puff=k['puff'] + .2 * sin(TAU * f / 110 - .3), crate=k['crate'] + A(1.5 * sin(TAU * f / 110 - .5), 0, 0)))
ROCK = lambda a, **o: key(TUCKED, turn=(a, 0, 0), **o)
add('GetUp', 30, [(0, LAID), (6, ROCK(-112, hd=(20, 0, 0)), 'out'), (14, key(SAT, hip=(0, .040, -.190), lean=(10, 0, 0)), 'in'), (20, RISER, 'out'), (25, S(hip=(-.010, -.002, -.006), ch=(-6, -2, 1.5), nk=(5, 2, 0), crup=.006)), (30, G)])
PUSHED = N(hip=(0, .030, -.130), lean=(56, 0, 0), sp=(-4, 0, 0), ch=(-12, 0, 0), nk=(-26, 0, 0), hd=(10, 0, 0), la=(.160, .040, .080), lf=(0, 12, 0), ra=(.156, .080, .092), rf=(16, 16, 0), rt=-16, L=arm('flat', (.300, -.290, .100), w=1), R=arm('flat', (.300, -.270, .100), w=1))
add('GetUpDown', 30, [(0, PRONE), (5, key(PRONE, hd=(16, 0, 0), ch=(4, 0, 0)), 'out'), (13, PUSHED), *up_on(20, 30)])
add('GetUpTrip', 30, [(0, SAT), (6, key(SAT, lean=(-18, 0, 0), la=(.160, -.180, .170), ra=(.156, -.170, .160)), 'out'), (13, key(SAT, sit=0, hip=(0, .020, -.150), lean=(20, 0, 0), la=(.156, -.030, .080), lf=(0, 12, 0), ra=(.152, .030, .080), rf=(0, 16, 0), lk=(.8, -1, 0), rk=(.8, -1, 0)), 'in'), *up_on(20, 30)])
add('Tech', 26, [(0, ROCK(-50)), (4, ROCK(-96), 'out'), (10.5, key(SQ_ := key(GATHER, still=0, sit=0), lw=0, rw=0, turn=(0, 0, 0), la=(.150, -.040, .080), lf=(0, 10, 0), ra=(.146, .040, .080), rf=(0, 16, 0), hip=(0, .030, -.100), grip=0), 'io'), (14.5, key(SQ_, lw=0, rw=0, hip=(0, .000, .010), lean=(8, 0, 0), la=(.140, -.004, .110), lf=(40, 6, 0), lt=-40, ra=(.138, .040, .110), rf=(40, 10, 0), rt=-40, grip=0, **wings(-36, 10, -44, 20, -12, .1)), 'out'), (20, key(CRUSH, still=0, hip=(0, .014, -.050), lean=(12, 0, 0), hd=(5, 0, 0)), 'in'), (26, G)])
# back in: he checks both ways, ruffles every feather he has, and is himself again
RUFF = N(hip=(-.004, .012, -.036), lean=(8, 0, 0), sp=(4, 0, 0), ch=(4, 0, 0), nk=(-6, 0, 0), hd=(8, 0, 0), puff=.5, L=arm('loose', (.400, -.060, .540)), R=arm('loose', (.396, -.030, .530)), Lsp=16, Rsp=16)


def ruffles(f, k):
    a = bump(f, 74, 82, 104)
    k['lean'] = k['lean'] + A(0, 9 * sin(f * 1.6), 5 * sin(f * 1.6 + .7)) * a
    k['hd'] = k['hd'] + A(0, 0, 12 * sin(f * 1.6 - .9)) * a
    k['crate'] = k['crate'] + A(0, 7 * sin(f * 1.6 - 1.2), 7 * sin(f * 1.6 - 1.1)) * a


add('Respawn', 150, [(0, K), (22, K), (30, key(K, hip=(0, .020, -.090), hd=(-4, 26, 0), reach=.010), 'out'), (46, key(K, hip=(0, .020, -.090), hd=(-4, 28, 0), reach=.010)), (52, key(K, hip=(0, .020, -.084), hd=(-4, -26, 0), reach=.010), 'out'), (66, key(K, hip=(0, .020, -.084), hd=(-4, -28, 0), reach=.010)), (76, RUFF), (102, RUFF), (112, S(hip=(-.010, -.004, .002), lean=(-3, -5, -2), sp=(-4, -1, 1), ch=(-9, -2, 1.5), nk=(7, 2, 0), hd=(-4, 0, 0), crup=.006), 'out'), (128, S(hip=(-.010, -.002, -.002), ch=(-7, -2, 1.5), nk=(6, 2, 0), hd=(-2, 0, 0))), (150, G)], live=ruffles)

STATES_ = dict(walk='Jog', dash='Run', initialDash='InitialDash', dashTurn='DashTurn', skid='Skid', runTurn='RunTurn', turn='Turn', crouchDown='CrouchDown', crouch='Crouch', crouchUp='CrouchUp', fastFall='FastFall', glide='Glide', landFallSpecial='LandHard', fallSpecial='FallSpecial', airDodge='AirDodge',
    shieldOn='ShieldOn', shield='Shield', shieldOff='ShieldOff', shieldHit='ShieldHit', shieldBreak='ShieldBreak', dizzy='Dizzy', parry='Parry', spotDodge='SpotDodge', roll='Roll', rollBack='RollBack', hit='Hit', hitHeavy='HitHeavy', hitFront='HitFront', hitBack='HitBack', hitAbove='HitAbove', hitBelow='HitBelow', hitAir='HitAir', hitStagger='HitStagger',
    launch='Launch', tumble='Tumble', thrown='Thrown', captured='Captured', capturedHit='CapturedHit', stuck='Stuck', lieDown='LieDown', lie='Lie', lieFaceDown='LieFaceDown', getUp='GetUp', getUpDown='GetUpDown', getUpTrip='GetUpTrip', tech='Tech', techRoll='TechRoll', techRollBack='TechRollBack', grabHold='GrabHold',
    hang='LedgeHang', ledgeWait='LedgeHang', ledgeCatch='LedgeCatch', ledgeGetup='LedgeGetup', ledgeRoll='LedgeRoll', ledgeJump='LedgeJump', ledgeTrumped='LedgeTrumped', respawn='Respawn')
