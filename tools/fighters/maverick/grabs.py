"""Everything he does to somebody he has hold of, and he has hold of them with his feet: round the body, toes in, like a hawk. His wings keep the pair of them up."""
from air import MID
from basics import *

HOVER = dict(lw=1, rw=1, lk=(.55, -1, .3), rk=(.55, -1, .3))
beat = lambda u, back=0, fold=.0, **k: wings(10 + 46 * u, 12 + back, 6 + 58 * u, 24 + back, 10 + 10 * u, fold, **k)      # a stroke: u 1 up .. -1 down
REACHED = A_(hip=(0, .040, .120), lean=(-38, 0, 0), sp=(2, 0, 0), ch=(4, 0, 0), nk=(14, 0, 0), hd=(12, 0, 0), la=(.122, -.196, .196), lf=(-14, 10, 0), ra=(.118, -.190, .186), rf=(-14, 10, 0), grip=-34, **{**HOVER, **beat(-.5, 10)})
HELD = A_(hip=(0, .060, .150), lean=(-24, 0, 0), sp=(3, 0, 0), ch=(4, 0, 0), nk=(4, 0, 0), hd=(18, 0, 0), la=(.112, -.186, .186), lf=(-14, -16, 0), ra=(.108, -.180, .178), rf=(-14, -16, 0), grip=44, **{**HOVER, **beat(.2)})
SPRING = N(hip=(0, .030, -.090), lean=(20, 0, 0), sp=(6, 0, 0), ch=(5, 0, 0), nk=(-16, 0, 0), hd=(12, 0, 0), **WIDE, **beat(1.0, 10))
MISSED = key(REACHED, hip=(0, .070, .070), lean=(-20, 0, 0), grip=46, la=(.116, -.170, .170), ra=(.112, -.150, .160), **beat(.8))
FEET = N(hip=(0, .040, -.090), lean=(16, 0, 0), sp=(6, 0, 0), ch=(5, 0, 0), nk=(-14, 0, 0), hd=(12, 0, 0), la=(.156, -.100, .080), ra=(.150, .040, .080), **wings(26, 10, 14, 24, -4, .3))
off_again = lambda f0, f1: [(f0, FEET, 'in'), (f0 + .35 * (f1 - f0), hands(key(CRUSH, still=0, hip=(0, .024, -.070), lean=(15, 0, 0)))), (f0 + .72 * (f1 - f0), S(hip=(-.010, -.002, -.010), ch=(-6, -2, 1.5), nk=(5, 2, 0), crup=.005)), (f1, G)]
mvs('grab', 'Grab', [(0, key(mix(G, SPRING, .8), still=0)), (3, SPRING, 'out'), (8, REACHED, 'in'), (10.5, key(REACHED, grip=46, hip=(0, .030, .126)), 'out'), (15, MISSED), *off_again(20, 34)], air=True)
SWOOP = key(REACHED, hip=(0, -.030, .030), lean=(-46, 0, 0), hd=(16, 0, 0), la=(.122, -.206, .206), ra=(.118, -.200, .192), **wings(40, 40, 52, 58, 24, .05))
mvs('dashGrab', 'DashGrab', [(0, N(hip=(0, -.020, -.070), lean=(34, 0, 0), sp=(4, 0, 0), nk=(-24, 0, 0), hd=(8, 0, 0), **STEP, **beat(.9, 16))), (4, key(SPRING, hip=(0, .010, -.070), lean=(6, 0, 0)), 'out'), (10, SWOOP, 'in'), (13, key(SWOOP, grip=46, hip=(0, -.036, .034), **beat(-.4, 20)), 'out'), (20, MISSED), *off_again(26, 42)], air=True)
ROUND = lambda yaw, **k: key(MISSED, turn=(0, yaw, 0), piv=MID, **k)
mvs('pivotGrab', 'PivotGrab', [(0, ROUND(140, hip=(0, .020, .010), lean=(6, 0, -8), **beat(1))), (3.5, ROUND(88, hip=(0, .020, .150), lean=(0, 0, -14), **beat(-.8)), 'out'), (6.8, ROUND(24, hip=(0, .030, .250), lean=(-10, 0, -8), la=(.116, -.120, .230), ra=(.112, -.110, .222), **beat(1)), 'lin'), (10, key(REACHED, turn=(0, 0, 0), piv=MID, hip=(0, -.010, .110)), 'in'), (12.5, key(REACHED, piv=MID, grip=46, hip=(0, -.016, .100)), 'out'), (18, key(MISSED, piv=MID)), *off_again(24, 40)], air=True, sides=True)


def hover(n, big=1.0, beats=1):
    """He beats, he rises; between beats the two of them sink."""
    def live(f, k):
        c = TAU * f * beats / n
        up = sin(c) + .25 * sin(2 * c)
        for U, o in (('L', 0), ('R', .1)):
            k[U + 'wa'] = k[U + 'wa'] + A(36 * sin(c - o), 6 * cos(c), 46 * sin(c - .6 - o), 6 * cos(c - .5), 8 * cos(c), .16 * max(0, cos(c))) * big
        k['off'] = k['off'] + A(0, 0, -.022 * sin(c - 1.2)) * big
        k['lean'], k['nk'] = k['lean'] + A(3 * up, 0, 0) * big, k['nk'] - A(2 * up, 0, 0) * big
    return live


add('GrabHold', 40, [(0, HELD)], loop=True, air=True, live=hover(40))
SPREADEAGLE = wings(16, 2, 14, 0, 6, 0, 6)
PKBACK = key(HELD, lean=(-34, 0, 0), ch=(-6, 0, 0), nk=(-24, 0, 0), hd=(2, 0, 0), reach=-.020, **SPREADEAGLE)
PKHIT = key(HELD, hip=(0, .030, .176), lean=(12, 0, 0), sp=(8, 0, 0), ch=(10, 0, 0), nk=(34, 0, 0), hd=(52, 0, 6), reach=.034, la=(.112, -.110, .150), ra=(.108, -.104, .142), lf=(-30, -16, 0), rf=(-30, -16, 0), **wings(22, 6, 24, 6, 14, 0, -8))
mvs('pummel', 'Pummel', [(0, key(PKBACK, lean=(-30, 0, 0), nk=(-16, 0, 0))), (2.6, PKBACK, 'out'), (6, PKHIT, 'in'), (8, key(PKHIT, hd=(58, 0, 8)), 'out'), (13, key(PKBACK, lean=(-26, 0, 0), nk=(-4, 0, 0), hd=(12, 0, 0))), (18, HELD)], air=True)

# --- forward: knees up to his chin, and out -------------------------------------------------------------------------------------------------------------------------------------
CHAMBER = key(HELD, hip=(0, .060, .130), lean=(4, 0, 0), sp=(10, 0, 0), ch=(8, 0, 0), nk=(4, 0, 0), hd=(26, 0, 0), la=(.112, -.120, .262), lk=(.7, -1, .8), ra=(.108, -.112, .254), rk=(.7, -1, .8), lf=(-34, -8, 0), rf=(-34, -8, 0), **beat(1, 14))
KICKED = key(HELD, hip=(0, -.010, .170), lean=(-68, 0, 0), sp=(-6, 0, 0), ch=(-8, 0, 0), nk=(30, 0, 0), hd=(2, 0, 0), jaw=8, la=(.100, -.080, .082), lf=(16, 6, 0), lk=(.3, -1, 0), ra=(.096, -.066, .080), rf=(16, 6, 0), rk=(.3, -1, 0), grip=-30, **{**wings(40, -10, 54, -4, 16, 0, 14), **wing('R', 32, -10, 46, -4, 16, 0, 14)})
mvs('fthrow', 'ForwardThrow', [(0, HELD), (3, key(HELD, lean=(-14, 0, 0), **beat(-.6))), (8.5, CHAMBER, 'out'), (10.6, key(CHAMBER, hip=(0, .066, .126))), (14, KICKED, 'in'), (17, key(KICKED, hip=(0, .040, .186), lean=(-74, 0, 0)), 'out'), (22, key(MISSED, hip=(0, .070, .120), lean=(-30, 0, 0), grip=0, **beat(-.7))), *off_again(27, 40)], air=True)

# --- back: nose up, over the top with them held, and lets go where there is nothing under them -----------------------------------------------------------------------------------------------
LOOPR = .42


def loop_(phi, k=HELD, lift=0.0, **o):
    a = np.radians(phi)
    return key(k, turn=(-phi, 0, 0), piv=MID, off=(0, -LOOPR * 1.0 * np.sin(a), LOOPR * (1 - np.cos(a)) * 1.15 + lift), **o)


LONG = dict(lean=(-8, 0, 0), ch=(-10, 0, 0), nk=(-6, 0, 0), hd=(2, 0, 0))
_q = [(9, 14, beat(-1)), (13, 46, beat(-.2)), (17, 82, beat(1)), (21, 116, beat(.1)), (25, 146, beat(-1)), (29, 170, beat(-.2)), (32, 188, beat(.9))]
mvs('bthrow', 'BackThrow', [(0, HELD), (5, key(HELD, piv=MID, off=(0, .030, -.060), lean=(-10, 0, 0), **beat(1.1)), 'out'), *[(f, loop_(p, **LONG, **w), 'lin') for f, p, w in _q], (34, loop_(200, grip=-34, la=(.110, -.120, .100), ra=(.106, -.110, .094), **LONG, **beat(1.0)), 'lin'), (40, loop_(262, k=AIR, **beat(.6)), 'lin'), (46, loop_(318, k=AIR, lift=.02, **beat(.1)), 'lin'),
    (52, key(FALL, turn=(-360, 0, 0), piv=MID, off=(0, .0, .100), still=0), 'out'), *[(f, key(k, turn=(-360, 0, 0), piv=MID), *e) for f, k, *e in off_again(56, 68)]], air=True, sides=False)

# --- up: puts them down, puts something else down, and steps back ------------------------------------------------------------------------------------------------------------------------------
DOWNFEET = N(hip=(0, .070, -.060), lean=(8, 0, 0), sp=(3, 0, 0), ch=(3, 0, 0), nk=(-8, 0, 0), hd=(8, 0, 0), la=(.146, .010, .080), ra=(.146, .110, .080), rf=(0, 14, 0), **wings(30, 14, 26, 28, 0, .3))
BACKFOOT = dict(la=(.146, .010, .080), ra=(.146, .110, .080), rf=(0, 14, 0))
OVERB = N(hip=(-.004, .066, -.030), lean=(-2, 14, -5), sp=(-2, 6, 0), ch=(-5, 14, -5), nk=(4, -14, 3), hd=(0, 6, -4), **BACKFOOT, L=arm('reachb', (.214, .106, .728)), R=arm('hang', at(.030, -.030, .020)))
SWUNG = N(hip=(0, .060, -.036), lean=(4, 4, 0), sp=(2, 0, 0), ch=(2, 4, 0), nk=(-4, -4, 0), hd=(8, -8, 0), **BACKFOOT, L=arm('rise', (.340, -.050, .690), c=.3), R=arm('hang', at(.030, -.030, .020)), Lbh=1)
SETDOWN = N(hip=(0, .010, -.120), lean=(44, -10, 0), sp=(12, -4, 0), ch=(12, -10, 0), nk=(-34, 8, 0), hd=(26, 0, 0), la=(.146, -.040, .080), ra=(.146, .110, .080), rf=(0, 14, 0), L=arm('ball', (.120, -.326, .268), w=1, f=(-.10, -.50, -.86), p=(-.50, -.80, .30), e=(.9, .3, .2)), R=arm('flung', at(.020, .050, .060)), Lbh=1)
from ground import EARS  # noqa: E402
DUCKS = N(hip=(0, .110, -.116), lean=(20, 14, 0), sp=(8, 6, 0), ch=(8, 10, 0), nk=(4, 0, 0), hd=(34, 24, 6), reach=-.022, la=(.160, .050, .080), lf=(0, 10, 0), ra=(.156, .160, .080), rf=(0, 24, 0), rk=(.7, -1, 0), Lbz=0, **EARS)
SHOVED = N(hip=(0, .170, -.050), lean=(-16, 6, 0), sp=(-4, 0, 0), ch=(-8, 0, 0), nk=(10, 0, 0), hd=(-14, 6, 0), la=(.160, .040, .120), lf=(-30, 10, 0), ra=(.156, .180, .080), rf=(0, 20, 0), Lbz=0, L=arm('loose', (.430, -.120, .660)), R=arm('loose', (.420, -.060, .600)))
mvs('uthrow', 'UpThrow', [(0, HELD), (6, key(DOWNFEET, grip=20), 'in'), (9, hands(key(DOWNFEET, hip=(0, .070, -.080)))), (12.5, key(mix(DOWNFEET, OVERB, .5), still=0, **HANDS, L=arm('swing', (.300, .020, .700)))), (16, OVERB, 'io'), (18, OVERB), (18.6, key(OVERB, Lbh=1)), (24, SWUNG, 'in'), (31, SETDOWN, 'io'), (34, SETDOWN), (34.5, key(SETDOWN, Lbz=0)), (39, key(mix(SETDOWN, DUCKS, .45), still=0, Lbz=0, L=arm('loose', (.330, -.160, .520)), R=arm('swing', (.330, -.020, .600)))), (44, DUCKS, 'io'), (47.4, key(DUCKS, hip=(0, .112, -.124))), (48, SHOVED, 'lin'), (51, key(SHOVED, hip=(0, .184, -.060), lean=(-22, 6, 0)), 'out'),
    (58, N(hip=(0, .110, -.080), lean=(16, 0, 0), la=(.156, .030, .080), ra=(.152, .140, .080), rf=(0, 16, 0), nk=(-10, 0, 0), hd=(-14, 0, 0), Lbz=0)), (66, S(hip=(-.010, .020, -.012), ch=(-6, -2, 1.5), nk=(5, 2, 0), hd=(-10, 0, 0), Lbz=.6)), (74, G)], air=True, sides=True, live=lambda f, k: rattle(f, k, 48, .7), floor=(0, 74))

# --- down: takes them up, lets go, and sends a bomb after them -------------------------------------------------------------------------------------------------------------------------------------
HIGH = lambda z, k=HELD, **o: key(k, off=(0, .020, z), **o)
BAY = A_(hip=(0, .020, .060), lean=(30, 0, 0), sp=(2, 0, 0), ch=(2, 0, 0), nk=(8, 0, 0), hd=(58, 0, 0), reach=.010, jaw=34, puff=.9, **wings(46, 14, 52, 26, 10, 0))
mvs('dthrow', 'DownThrow', [(0, HELD), (4, key(HELD, off=(0, 0, -.050), lean=(-12, 0, 0), **beat(1.1)), 'out'), (9, HIGH(.22, lean=(-4, 0, 0), **beat(-1.0)), 'in'), (14, HIGH(.56, **beat(.9))), (19.5, HIGH(.84, lean=(-4, 0, 0), **beat(-.8)), 'io'), (22, HIGH(.90, grip=-34, la=(.140, -.150, .180), ra=(.136, -.144, .172), hd=(40, 0, 0), jaw=8, puff=1.0, **beat(.8))), (25, HIGH(.92, BAY), 'lin'), (28, HIGH(.95, BAY, jaw=10, hd=(66, 0, 0), puff=-.2, **beat(-.4)), 'in'),
    (31, HIGH(.99, BAY, jaw=0, hd=(60, 0, 0), puff=-.2, lean=(12, 0, 0), **beat(.4)), 'lin'), (36, HIGH(1.0, FALL, still=0, hd=(44, 0, 0))), (50, HIGH(.42, FALL, still=0, hd=(30, 0, 0)), 'in'), (59, HIGH(.03, FALL, still=0), 'lin'), *off_again(60.5, 72)], air=True, floor=(58, 72))

# =====================================================================================================================================================================================================================
# On the floor, and up off it with a blow
# =====================================================================================================================================================================================================================
# on his back he is on his crate: it props him up, and everything else hangs off it
LAID = N(turn=(-80, 0, 0), sit=1, hip=(0, 0, 0), lean=(-6, 0, 0), sp=(-8, 0, 0), ch=(-10, 0, 0), nk=(-20, 0, 0), hd=(-22, 0, 8), jaw=6, la=(.150, -.110, .110), lf=(30, 14, 0), lk=(.7, -1, 0), ra=(.146, -.040, .100), rf=(36, 18, 0), rk=(.8, -1, 0), **OFF, L=arm('loose', (.410, .060, .560)), R=arm('loose', (.404, .080, .500)))
PRONE = N(sit=1, hip=(0, .020, -.150), lean=(88, 0, 0), sp=(2, 0, 0), ch=(-4, 0, 0), nk=(-34, 0, 0), hd=(8, 0, 16), la=(.130, .060, .090), lf=(60, 20, 0), ra=(.126, .030, .096), rf=(56, 20, 0), **OFF, L=arm('flat', (.440, -.080, .660)), R=arm('flat', (.430, -.040, .620)))
SAT = N(sit=1, hip=(0, .060, -.210), lean=(-12, 0, 0), sp=(6, 0, 0), ch=(5, 0, 0), nk=(-4, 0, 0), hd=(12, 0, 0), la=(.170, -.190, .085), lf=(-46, 14, 0), lk=(.5, -1, .5), ra=(.166, -.180, .085), rf=(-50, 16, 0), rk=(.5, -1, .5), L=arm('prop', (.330, .110, .130), w=1), R=arm('prop', (.330, .130, .130), w=1))
TUCKED = N(sit=1, hip=(0, 0, 0), lean=(10, 0, 0), sp=(12, 0, 0), ch=(10, 0, 0), nk=(20, 0, 0), hd=(34, 0, 0), headw=0, la=(.116, -.120, .220), lf=(-10, 4, 0), ra=(.112, -.110, .214), rf=(-10, 6, 0), lk=(.6, -1, .5), rk=(.6, -1, .5), **OFF, L=arm('chest', (.140, -.230, .440)), R=arm('chest', (.150, -.230, .400)))
RISER = N(hip=(0, .020, -.110), lean=(24, 0, 0), sp=(8, 0, 0), ch=(6, 0, 0), nk=(-18, 0, 0), hd=(8, 0, 0), reach=-.016, **WIDE, L=arm('limp', at(.040, -.080, .040)), R=arm('limp', at(.040, -.060, .040)))
up_on = lambda f0, f1: [(f0, RISER, 'out'), (f0 + .55 * (f1 - f0), S(hip=(-.010, -.002, -.012), ch=(-6, -2, 1.5), nk=(5, 2, 0), crup=.005)), (f1, G)]
flat_out = dict(la=(.100, -.040, .080), lf=(10, 4, 0), lk=(.2, -1, 0), ra=(.096, -.020, .080), rf=(10, 4, 0), rk=(.2, -1, 0))
KICKUP = key(LAID, turn=(-62, 0, 0), lean=(-16, 0, 0), sp=(2, 0, 0), ch=(4, 0, 0), nk=(16, 0, 0), hd=(20, 0, 0), headw=1, grip=-26, **flat_out)
KICKBACK = key(LAID, turn=(-166, 0, 0), lean=(-6, 0, 0), sp=(6, 0, 0), ch=(6, 0, 0), nk=(16, 0, 0), hd=(24, 0, 0), grip=-26, **{**flat_out, 'la': (.100, -.090, .092), 'ra': (.096, -.060, .086)})
turned_ = lambda f, k, *e: (f, key(k, turn=(-360, 0, 0)), *e)
mvs('getupAttack', 'GetUpAttack', [(0, LAID), (6, key(TUCKED, turn=(-98, 0, 0)), 'out'), (10.5, key(TUCKED, turn=(-92, 0, 0))), (15, KICKUP, 'in'), (17, key(KICKUP, turn=(-66, 0, 0)), 'out'), (21, KICKBACK, 'io'), (23.5, key(KICKBACK, turn=(-176, 0, 0)), 'out'), (30, key(TUCKED, turn=(-290, 0, 0)), 'io')] + [turned_(*q) for q in up_on(35, 46)])
# face down: beats the floor with both wings, square to you, until he is standing on it
YAW = 65
BEATUP = key(PRONE, turn=(0, YAW, 0), lean=(66, 0, 0), ch=(-14, 0, 0), nk=(-36, 0, 0), hd=(-4, 0, 0), jaw=6, **wings(46, 0, 60, 0, 6, 0, 8))
BEATEN = N(turn=(0, YAW, 0), hip=(0, .010, -.120), lean=(40, 0, 0), sp=(2, 0, 0), ch=(-8, 0, 0), nk=(-26, 0, 0), hd=(6, 0, 4), la=(.180, .070, .090), lf=(24, 20, 0), lt=-24, ra=(.176, .100, .090), rf=(24, 24, 0), rt=-24, **{**wings(-34, -8, -48, -16, -12, 0, -14), **wing('R', -38, -4, -50, -12, -12, 0, -14)})
mvs('getupAttackDown', 'GetUpAttackDown', [(0, PRONE), (3, key(BEATUP, turn=(0, YAW * .5, 0), sit=1), 'out'), (6.4, key(PRONE, turn=(0, YAW, 0), lean=(74, 0, 0), **wings(-6, -4, -12, -4, -6, 0, -12)), 'in'), (10.5, key(BEATUP, lean=(44, 0, 0), hip=(0, .020, -.100), sit=.6, **wings(56, 0, 74, 0, 8, 0, 12)), 'out'), (14, BEATEN, 'in'), (17, key(BEATEN, hip=(0, .010, -.130), lean=(44, 0, 0)), 'out'), (24, key(BEATEN, hip=(0, .006, -.060), lean=(16, 0, 0), la=(.156, -.010, .080), ra=(.150, .040, .080), lf=(0, 10, 0), rf=(0, 16, 0), lt=0, rt=0, **wings(20, 8, 26, 16, 4, .2))),
    (33, key(hands(S(hip=(-.004, .008, -.030), lean=(6, -4, -2), L=arm('hang', at(.03, -.03, .03)), R=arm('hang', at(.03, -.02, .03)))), turn=(0, YAW * .4, 0))), (46, G)], sides=True)
# tripped: gets up, thinks about it, and falls on them
WOBBLE = N(hip=(0, .020, -.020), lean=(-12, 0, 8), sp=(-6, 0, 0), ch=(-10, 0, 4), nk=(8, 0, 0), hd=(-6, 0, 10), **TIPTOE, L=arm('loose', (.430, -.060, .690)), R=arm('loose', (.420, .040, .560)))
FLOP = N(sit=1, hip=(0, -.140, -.130), lean=(90, 0, 0), sp=(-4, 0, 0), ch=(-8, 0, 0), nk=(-24, 0, 0), hd=(14, 0, -6), reach=.030, la=(.120, .070, .110), lf=(40, 14, 0), ra=(.114, .050, .120), rf=(30, 14, 0), **OFF, **wings(18, -24, 24, -34, 4, 0, 14))
mvs('getupAttackTrip', 'GetUpAttackTrip', [(0, SAT), (5, key(RISER, hip=(0, .050, -.080)), 'out'), (9.5, WOBBLE, 'io'), (11, key(WOBBLE, lean=(4, 0, 4))), (15, FLOP, 'in'), (17, key(FLOP, hip=(0, -.146, -.150), crup=.020), 'out'), (21, key(FLOP, crup=-.004)), (29, key(PRONE, hip=(0, -.060, -.140), lean=(60, 0, 0), nk=(-30, 0, 0), lw=0, rw=0, la=(.150, -.020, .080), ra=(.146, .060, .080), lf=(0, 10, 0), rf=(0, 14, 0), sit=0)), *up_on(34, 44)])
