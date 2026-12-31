"""Her specials and her two supers. What each is meant to say: docs/morana-motion.md."""
from air import hold_up
from basics import *
from clips import LATCH, UNDER
from ground import DRAW
from states import AIR, FALL, WALK, WALK_DUTY, WALK_N, WALK_STRIDE, add, cos, feet, sin

TAU = 2 * np.pi
sting = .020

# --- neutral special: the gun low, swaying slowly from side to side; the small left hand steadies it -------------------------------------------
LOWGUN = N(hip=(0, .034, -.078), lean=(17, 0, 0), sp=(5, 0, 0), ch=(3, 0, 0), nk=(-8, 0, 0), hd=(4, -10, 0), gun=1, fore2=1, R=arm('punch', (.150, -.130, .545), (-.16, -1, -.24), (-1, .16, 0), (1, .6, -.1), .8), L=arm('hang', (.330, -.060, .580), (.45, -.45, -1), (-.75, -.6, 0), c=-.1), tank=(-10, 0, 0), puff=.2)


def sway(f, k, n, much=1.0):
    c = TAU * f / n
    more(k, lean=(0, 9 * much * sin(c), 1.5 * much * sin(c)), ch=(1.0 * sin(2 * c), 12 * much * sin(c - .35), 0), nk=(0, -18 * much * sin(c - .3), 0), hip=(.012 * much * sin(c - .2), 0, .003 * sin(2 * c)), tank=(1.5 * sin(2 * c), -12 * much * sin(c - .9), 0))
    digits(k, 'L', [7 * sin(3 * c), 7 * sin(3 * c - .9), 0])


mvs('nspecial', 'FumeStart', [(0, DRAW), (4, key(DRAW, hip=(0, .040, -.074)), 'out'), (9, key(LOWGUN, Rat=(.220, .040, .620), fore2=0), 'io'), (14, LOWGUN, 'out')])
add('Fume', 160, [(0, LOWGUN)], loop=True, live=lambda f, k: sway(f, k, 160))


def creep(back):
    def live(f, k):
        t = (1 - f / WALK_N if back else f / WALK_N) % 1.0
        feet(k, t, WALK_DUTY, WALK_STRIDE * .55, 8, 24, .040, .115, 10, .32, mid=.012, hold=.45, carry=.30)
        more(k, hip=(.018 * cos(TAU * t - 1.6), 0, -.008 * cos(2 * TAU * t)), lean=(0, -4 * cos(TAU * t), 0))
        sway(f, k, WALK_N, .35)
    return live


add('FumeWalk', WALK_N, [(0, LOWGUN)], travel=WALK_STRIDE * .55 / WALK_DUTY, loop=True, live=creep(False))
add('FumeWalkBack', WALK_N, [(0, LOWGUN)], travel=WALK_STRIDE * .55 / WALK_DUTY, loop=True, live=creep(True))
AIRGUN = pose(AIR, gun=1, fore2=1, R=arm('punch', (.150, -.140, .560), (-.14, -1, -.55), (-1, .14, 0), (1, .6, -.1), .8), L=arm('hang', (.330, -.090, .640), (.45, -.45, -.8), (-.75, -.6, 0), c=-.1))
add('FumeAir', 48, [(0, AIRGUN)], loop=True, air=True, live=lambda f, k: (sway(f, k, 48, .5), buzz(k, f, 14, 48)))
mvs_end = [(0, LOWGUN), (5, key(LOWGUN, Rat=(.230, .010, .640), Rf=(.2, -.3, .9), Rp=(-1, .1, .2), fore2=0), 'in'), (11, DRAW, 'out'), (20, G, 'io')]
add('FumeEnd', 20, mvs_end)
# empty: the trigger clicks, twice; she tips the gun up and taps its gauge with a small claw
GAUGE = N(hip=(0, .026, -.052), lean=(9, -8, 0), nk=(-2, 8, 0), hd=(20, -6, 0), gun=1, R=arm('punch', (.110, -.190, .600), (-.45, -.70, .55), (-.8, .6, 0), (1, .6, -.1), .8), l=small((.050, -.200, .640), (-.6, -.6, -.3), c=.3))
add('FumeDry', 54, [(0, LOWGUN), (3, key(LOWGUN, hip=(0, .026, -.072), Rc=.95), 'out'), (6, LOWGUN), (10, key(LOWGUN, Rc=.95), 'out'), (13, LOWGUN), (22, GAUGE, 'io'), (26, key(GAUGE, Ls=(.040, -.215, .612)), 'in'), (29, GAUGE, 'out'), (32, key(GAUGE, Ls=(.040, -.215, .612)), 'in'), (35, GAUGE, 'out'), (40, key(GAUGE, hd=(4, -10, 0))), (47, DRAW, 'io'), (54, G, 'io')])

# --- side special: she springs, and has them on their back ----------------------------------------------------------------------------------------
COIL = N(hip=(0, .090, -.190), lean=(46, 0, 0), sp=(8, 0, 0), ch=(4, 0, 0), nk=(-30, 0, 0), hd=(2, -8, 0), la=(.175, .010, .085), ra=(.170, .070, .095), rf=(12, 30, 0), rt=-10, lk=(1, -.8, 0), rk=(1, -.8, 0), L=arm('back', (.330, .090, .660), (.6, .5, -.4), (-.4, -.4, -.9), c=-.2), R=arm('back', (.320, .070, .660), (.6, .5, -.4), (-.4, -.4, -.9), c=-.2), tank=(-40, 0, 0), puff=1, md=14, **wings(30, 0))
LEAP = pose(LATCH, hip=(0, -.090, .130), lean=(38, -10, 0), ch=(3, -14, 5), nk=(-10, 22, 0), hd=(2, -8, 0), ra=(.150, -.130, .260), rf=(18, -8, 0), tank=(10, 0, 0), tkat=(0, 0, 0), sting=0, L=arm('reach', (.225, -.235, .800), (.05, -1, .15), (-.5, .1, -.9), c=-.25), R=arm('over', (.290, -.080, .930), (.05, -.75, .65), (-.3, -.7, -.7), (1, .2, -.2), c=-.2), md=30, puff=.6, **wings(-30, 24))
mvs('sspecial', 'Spring', [(0, key(COIL, hip=(0, .060, -.130), lean=(34, 0, 0))), (6, COIL, 'out3'), (12, key(COIL, hip=(0, .100, -.204))), (14.4, early(COIL, LEAP, 'hip', 'lean', 'legs'), 'in'), (16, LEAP, 'lin'), (24, key(LEAP, hip=(0, -.090, .060)), 'lin'), (30, N(hip=(0, -.020, -.205), lean=(52, 0, 0), nk=(-32, 0, 0), L=claw(.240, -.270), R=claw(.230, -.290), tank=(-30, 0, 0)), 'out'), (44, G, 'io')], live=lambda f, k: buzz(k, f, 14 * bump(f, 13, 16, 28), 44, 4), settle_feet=False, air=True)
hold2 = lambda x, y, z: small((x, y, z), (-.25, -.55, -.8), (-.4, .5, -.7), (1, .4, .4), .45, 1)
PIN = N(hip=(0, -.010, -.250), lean=(48, 0, 0), sp=(8, 0, 0), ch=(4, 0, 0), nk=(-22, 0, 0), hd=(26, -10, 0), la=(.190, -.050, .085), lf=(0, 12, 0), ra=(.185, .010, .085), rf=(0, 16, 0), lk=(1, -.7, .2), rk=(1, -.7, .2), l=hold2(.105, -.255, .200), r=hold2(.105, -.265, .195), L=arm('guard', (.270, -.190, .830), (.05, -.75, .65), (-.3, -.7, -.7), (1, .5, .3), -.05), R=arm('guard', (.260, -.200, .840), (.05, -.75, .65), (-.3, -.7, -.7), (1, .5, .3), -.05),
        tank=(-24, 0, 0), md=16, puff=.7, **wings(14, 4))
add('Pin', 30, [(0, PIN)], loop=True, live=lambda f, k: more(k, hip=(.004 * sin(TAU * f / 15), 0, .004 * sin(TAU * f / 30)), ch=(1.2 * sin(TAU * f / 15), 0, 1.5 * sin(TAU * f / 30)), tank=(4 * sin(TAU * f / 30 - 1), 0, 0)))
up = key(PIN, lean=(42, -14, 0), ch=(0, -16, -4), nk=(-18, 26, 0), Rat=(.265, .010, .930), Rf=(.3, .1, .95), Rp=(0, -.95, .2))
rake = key(PIN, hip=(0, -.024, -.252), lean=(40, 12, 0), ch=(4, 16, 4), nk=(-18, -24, 0), Rat=(.090, -.255, .755), Rf=(-.35, -.90, -.15), Rp=(-.6, .3, -.7), md=26)
for m, n, fl in (('pinClawR', 'PinClawR', False), ('pinClawL', 'PinClawL', True)):
    q = flip if fl else key
    mvs(m, n, [(0, q(up)), (2, q(key(up, ch=(-2, -20, -5))), 'out'), (3.9, q(early(up, rake, 'hip', 'lean', 'nk')), 'in'), (5, q(rake), 'lin'), (8, q(key(rake, Rat=(-.005, -.235, .720))), 'out'), (14, PIN, 'io')])
STAB = key(PIN, hip=(0, .020, -.062), lean=(8, 0, 0), sp=(10, 0, 0), ch=(10, 0, 0), nk=(0, 0, 0), hd=(28, -10, 0), tank=(84, 0, 0), tkat=(0, -.060, -.075), sting=sting, md=26, **wings(30, 0))
lift = key(PIN, hip=(0, .020, -.040), lean=(16, 0, 0), sp=(6, 0, 0), ch=(4, 0, 0), nk=(-6, 0, 0), tank=(42, 0, 0), tkat=(0, -.02, -.02), Ls=(.090, -.215, .300), Rs=(.090, -.225, .300))
mvs('pinNeedle', 'PinNeedle', [(0, key(lift, tank=(10, 0, 0), hip=(0, .01, -.140))), (5, lift, 'out'), (7.6, early(lift, STAB, 'hip', 'lean', 'sp', 'L', 'R'), 'in'), (9, STAB, 'lin'), (18, key(STAB, hip=(0, .020, -.070))), (23, lift, 'in'), (30, PIN, 'io')], live=lambda f, k: more(k, tank=(1.5 * sin(f * 2.4), 0, 0)) if 9 <= f <= 18 else None)
add('PinOff', 30, [(0, PIN), (4, N(hip=(0, .040, -.180), lean=(40, 0, 0), nk=(-24, 0, 0), tank=(-40, 0, 0)), 'out'), (9, pose(AIR, hip=(0, .080, .100), lean=(4, 0, 0)), 'lin'), (15, N(hip=(0, .080, -.130), lean=(28, 0, 0), nk=(-18, 0, 0), tank=(-40, 0, 0)), 'in'), (30, G, 'io')], settle_feet=False)

# --- up special: straight up on the wings, then wherever she likes ----------------------------------------------------------------------------------
CROUCH = N(hip=(0, .050, -.190), lean=(44, 0, 0), sp=(8, 0, 0), nk=(-30, 0, 0), hd=(-10, -8, 0), lk=(1, -.8, 0), rk=(1, -.8, 0), tank=(-40, 0, 0), puff=1, **wings(40, -6))
SHOOT = pose(AIR, hip=(0, -.010, .060), ch=(-6, 8, 4), lean=(6, 0, 0), sp=(-4, 0, 0), nk=(0, 0, 0), hd=(-26, -8, 0), la=(.080, .060, .100), lf=(68, 6, 0), ra=(.085, -.070, .215), rf=(50, 6, 0), L=arm('hang', (.240, .050, .490), (.12, .1, -1), (-.8, .5, 0), c=0), R=arm('hang', (.240, .040, .490), (.12, .1, -1), (-.8, .5, 0), c=0), tank=(30, 0, 0), md=14, ear=(40, 0), **wings(0, 6))
mvs('uspecial', 'TakeWing', [(0, key(CROUCH, hip=(0, .040, -.130))), (5, CROUCH, 'out'), (7.6, early(CROUCH, SHOOT, 'hip', 'lean', 'nk', 'hd'), 'in'), (9, SHOOT, 'lin'), (26, key(SHOOT, hip=(0, -.010, .066)), 'lin')], live=lambda f, k: buzz(k, f, 44 * ease(f, 2, 8), 26, 26 / 9), air=True)
FLY = pose(AIR, hip=(0, .020, .010), lean=(52, 0, 0), sp=(6, 0, 0), ch=(2, 0, 0), nk=(-28, 0, 0), hd=(2, -8, 0), la=(.095, .060, .180), lf=(62, 8, 0), ra=(.090, .020, .230), rf=(56, 8, 0), tank=(12, 0, 0), ear=(60, 4), L=arm('hang', (.235, -.215, .650), (.12, -.9, -.42), (-.8, .1, -.45), c=-.12), R=arm('hang', (.235, -.225, .640), (.12, -.9, -.42), (-.8, .1, -.45), c=-.12), **wings(10, 14))
add('FreeFlight', 48, [(0, FLY)], loop=True, air=True, live=hold_up)
SPENT = pose(FALL, lean=(20, 0, 0), sp=(10, 0, 0), ch=(10, 0, 0), nk=(8, 0, 0), hd=(34, -10, 0), L=arm('hang', (.300, .040, .580), (.35, .1, -1), (-.8, .2, 0), c=.1), R=arm('hang', (.290, .020, .570), (.3, 0, -1), (-.8, .2, 0), c=.1), la=(.12, .03, .13), ra=(.11, -.02, .16), lf=(40, 8, 0), rf=(34, 8, 0), tank=(-10, 0, 0), puff=.4, **wings(-66, 16))
add('Spent', 48, [(0, SPENT)], loop=True, air=True, live=lambda f, k: more(k, lean=(2 * sin(TAU * f / 48), 0, 4 * sin(TAU * f / 48 + 1)), tank=(5 * sin(TAU * f / 24), 5 * sin(TAU * f / 48), 0), Lwu=(3 * sin(TAU * f / 8), 0, 0), Rwu=(3 * sin(TAU * f / 8 + 1), 0, 0), Lat=(0, .010 * sin(TAU * f / 48), 0), Rat=(0, -.010 * sin(TAU * f / 48), 0)))

# --- down special: the barrel through between her legs, and a glob out of the needle -------------------------------------------------------------------
W1 = pose(UNDER, hip=(0, .030, -.085), lean=(8, 0, 0), sp=(10, 0, 0), ch=(8, 0, 0), nk=(-4, 0, 0), hd=(6, -8, 0), tank=(70, 0, 0), tkat=(0, -.02, -.085), sting=0, puff=.6)
H1 = pose(UNDER, hip=(0, .075, -.050), sp=(12, -6, 0), ch=(10, -9, 3), nk=(-4, 14, 0), Lat=(.345, .010, .590), Rat=(.300, -.150, .600), sting=sting, md=22, hd=(4, -8, 0), puff=.2, **wings(-24, 14))
mvs('dspecial', 'Resin', [(0, N(hip=(0, .020, -.100), lean=(22, 0, 0), nk=(-12, 0, 0), tank=(20, 0, 0))), (6, W1, 'out3'), (11, key(H1, sting=0, hip=(0, .050, -.040)), 'io'), (15.5, key(H1, sting=0, hip=(0, .040, -.070), tank=(100, 0, 0), puff=1, md=4), 'io'), (18, H1, 'in3'), (21, key(H1, hip=(0, .095, -.056), lean=(-19, 0, 0), tank=(118, 0, 0)), 'out'), (28, key(H1, sting=0, md=0), 'io'), (36, W1, 'io'), (46, G, 'io')], live=lambda f, k: more(k, tank=(1.6 * sin(f * 2.7), 0, 0)) if 11 <= f <= 16 else None)

# --- super 1: the needle in, kept in, and out ------------------------------------------------------------------------------------------------------------
IN = pose(UNDER, hip=(0, -.020, -.030), tank=(131, 0, 0), lean=(-14, 0, 0), hd=(6, -8, 0), la=(.200, -.110, .085), ra=(.200, .070, .085), sting=sting, md=26, L=arm('reach', (.170, -.235, .800), (-.15, -1, .1), (-.9, .2, -.2), c=.5), R=arm('reach', (.170, -.240, .790), (-.15, -1, .1), (-.9, .2, -.2), c=.5), l=small((.100, -.180, .660), (-.3, -1, 0), (-.8, .3, -.4), c=.5), r=small((.100, -.180, .660), (-.3, -1, 0), (-.8, .3, -.4), c=.5))


def inject(f, k):
    """While it is in: the barrel squeezes, slowly, three times; she does not blink."""
    if 14 <= f <= 102:
        q = .5 - .5 * cos(TAU * (f - 14) / 29.3)
        more(k, tank=(4 * q + .8 * sin(f * 2.2), 0, 0), hip=(0, -.012 * q, -.004 * q), ch=(-3 * q, 0, 0), puff=.7 * q, Lwu=(8 * q, 0, 0), Rwu=(8 * q, 0, 0), hd=(3 * q, 0, 0))
        k['sting'] = sting * (.55 + .45 * q)


OUT = pose(UNDER, hip=(0, .090, -.040), sting=0, tank=(96, 0, 0), hd=(6, -8, 0), md=10)
mvs('super1', 'Injection', [(0, key(W1, hip=(0, .070, -.110))), (6, W1, 'out3'), (10, early(W1, IN, 'hip', 'legs', 'L', 'R'), 'in'), (12, IN, 'in'), (102, IN, 'lin'), (106, key(OUT, sting=0), 'out'), (114, N(hip=(0, .070, -.060), lean=(8, 0, 0), hd=(14, -10, 0), tank=(20, 0, 0)), 'io'), (128, N(hip=(0, .040, -.044), lean=(10, 0, 0), hd=(18, -12, 0)), 'io'), (142, N(hip=(0, .036, -.050), hd=(20, -13, 0))), (150, G, 'io')], live=inject)

# --- the Final Smash: one strong pose, held, while the barrel fills past what it can hold ------------------------------------------------------------------
HELD = pose(AIR, hip=(0, .010, .040), lean=(-8, 0, 0), sp=(-6, 0, 0), ch=(-10, 0, 0), nk=(10, 0, 0), hd=(8, -12, 0), L=arm('wide', (.375, .010, .700), (.85, -.35, -.35), (-.2, -.95, -.2), (.3, 1, -.3), -.35), R=arm('wide', (.365, -.020, .690), (.80, -.45, -.35), (-.2, -.95, -.2), (.3, 1, -.3), -.35), l=small((.235, -.090, .600), (.7, -.7, -.2), (-.3, -.7, -.6), (.6, 1, 0), -.15), r=small((.230, -.100, .595), (.7, -.7, -.2), (-.3, -.7, -.6), (.6, 1, 0), -.15),
            la=(.120, .050, .120), lf=(56, 12, 0), ra=(.115, -.090, .270), rf=(42, 12, 0), tank=(18, 0, 0), md=20, puff=1, **wings(16, -8))


def press(much):
    def live(f, k):
        a = much(f)
        buzz(k, f, 34, 60, 3)
        more(k, tank=(2.6 * a * sin(f * TAU / 60 * 23), 2.2 * a * sin(f * TAU / 60 * 19), 0), hip=(.0024 * a * sin(f * TAU / 60 * 21), 0, .008 * sin(f * TAU / 60)), ch=(.7 * a * sin(f * TAU / 60 * 17), 0, 0))
        for U in 'LR':
            digits(k, U, [3 * a * sin(f * TAU / 60 * 22), 3 * a * sin(f * TAU / 60 * 18), 0])
    return live


add('PressureStart', 36, [(0, key(CROUCH, hip=(0, .040, -.120))), (7, key(CROUCH, tank=(10, 0, 0)), 'out'), (16, key(SHOOT, hip=(0, 0, .040)), 'in'), (26, key(HELD, hip=(0, .010, .056), lean=(-13, 0, 0)), 'out'), (36, HELD, 'io')], air=True, live=lambda f, k: buzz(k, f, 34 * ease(f, 8, 16), 36, 3))
add('PressureHold', 60, [(0, HELD)], loop=True, air=True, live=press(lambda f: .6))
add('PressureLast', 60, [(0, HELD)], loop=True, air=True, live=press(lambda f: 1.7))
BURST = key(HELD, hip=(0, -.050, .090), lean=(26, 0, 0), sp=(-14, 0, 0), ch=(-18, 0, 0), nk=(-6, 0, 0), hd=(-10, -10, 0), tank=(-40, 0, 0), glass=0, md=34, **wings(-40, 20))
add('PressureBurst', 56, [(0, key(HELD, tank=(26, 0, 0))), (2, BURST, 'in'), (12, key(BURST, hip=(0, -.040, .080), tank=(-26, 0, 0)), 'out'), (28, pose(FALL, glass=0), 'io'), (40, N(hip=(0, .040, -.150), lean=(34, 0, 0), nk=(-22, 0, 0), tank=(-30, 0, 0), glass=0), 'in'), (56, key(G, glass=0), 'io')], air=True)
STATES_ = {'sspecialHold': 'Pin', 'sspecialEnd': 'PinOff', 'nspecialHold': 'Fume', 'nspecialWalk': 'FumeWalk', 'nspecialWalkBack': 'FumeWalkBack', 'nspecialAir': 'FumeAir', 'nspecialEnd': 'FumeEnd', 'nspecialDry': 'FumeDry', 'uspecialFly': 'FreeFlight', 'fallSpecial': 'Spent',
           'final': 'PressureStart', 'finalHold': 'PressureHold', 'finalLast': 'PressureLast', 'finalBurst': 'PressureBurst'}
