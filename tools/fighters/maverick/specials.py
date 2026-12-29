"""His specials and what the meter buys. On the ground they are all bad ideas he has had; in the air they are what he is for."""
from air import KNEES, MID
from basics import *
from grabs import LAID, PRONE, RISER, SAT, beat, off_again, up_on
from ground import EARS

# --- Bomb Toss, on the ground: over his shoulder for one, and an overarm lob with all of him behind it ------------------------------------------------------------
SET_ = dict(la=(.146, -.080, .080), ra=(.146, .110, .090), rf=(14, 14, 0), rt=-14)
FETCH = N(hip=(-.004, .030, -.040), lean=(-4, 16, -6), sp=(-2, 7, 0), ch=(-6, 18, -6), nk=(5, -18, 3), hd=(0, -4, -5), **SET_, L=arm('reachb', (.214, .106, .728)), R=arm('swing', (.300, -.190, .560)))
COCK = N(hip=(0, .050, -.050), lean=(-14, 12, -6), sp=(-6, 6, 0), ch=(-12, 12, -5), nk=(10, -10, 2), hd=(-4, -6, -4), la=(.146, -.130, .150), lf=(-24, 4, 0), lw=1, ra=(.146, .100, .080), rf=(0, 16, 0), L=arm('rise', (.330, .040, .800), c=.35), R=arm('swing', (.330, -.200, .600)), Lbh=1)
LOB = N(hip=(0, -.050, -.020), lean=(18, -14, 4), sp=(6, -6, 0), ch=(8, -16, 4), nk=(-14, 14, 0), hd=(-6, 6, 0), la=(.140, -.150, .080), ra=(.140, .100, .110), rf=(40, 12, 0), rt=-40, L=arm('rise', (.300, -.170, .900), f=(.10, -.70, .70), p=(-.60, -.60, -.50), c=.1), R=arm('flung', at(.050, .080, .050)), Lbh=1)
SENT = key(LOB, hip=(0, -.062, -.050), lean=(28, -20, 6), ch=(12, -20, 5), L=arm('limp', (.200, -.300, .420), c=0), Lbz=0)
WATCH = N(hip=(0, -.010, -.030), lean=(6, -10, 0), sp=(0, 0, 0), ch=(-2, -8, 0), nk=(-2, 6, 0), hd=(-10, 4, -8), la=(.142, -.110, .080), ra=(.140, .060, .080), rf=(0, 14, 0), Lbz=0, L=arm('hang', at(.020, -.040, .030)), R=arm('hang', at(.020, .010, .020)))
mvs('nspecial', 'BombToss', [(0, key(mix(G, FETCH, .55), still=0)), (5, FETCH, 'out'), (8, FETCH), (8.6, key(FETCH, Lbh=1)), (13, COCK, 'in'), (15, key(COCK, lean=(-17, 14, -7), hip=(0, .056, -.054))), (18, LOB, 'in'), (18.5, key(LOB, Lbz=0), 'lin'), (21.5, SENT, 'out'), (28, WATCH), (34, key(WATCH, hd=(-6, 4, 6))), (39, S(hip=(-.010, -.002, -.008), ch=(-6, -2, 1.5), nk=(5, 2, 0), Lbz=.5)), (44, G)], sides=True)

# in the air they come out of his beak: a gulp, and open. 2 to 10 is one of them, over and over as long as it's held
FULLB = A_(hip=(0, .030, .034), lean=(44, 0, 0), sp=(-7, 0, 0), ch=(-12, 0, 0), nk=(-26, 0, 0), hd=(-16, 0, 0), reach=.006, puff=1.15, pouch=(-6, 0), **wings(34, 8, 34, 18, 12, .05))
SPIT = A_(hip=(0, .044, .004), lean=(60, 0, 0), sp=(2, 0, 0), ch=(2, 0, 0), nk=(-6, 0, 0), hd=(46, 0, 0), reach=.030, jaw=30, puff=.1, pouch=(8, 0), **wings(-8, 10, -14, 22, -8, 0))
mvs('nspecialAir', 'BombDrop', [(0, key(AIR, still=0, puff=.5)), (2, key(mix(FULLB, SPIT, .25), still=0, jaw=4), 'out'), (6, FULLB, 'out'), (10, SPIT, 'in'), (12.5, key(SPIT, jaw=22, hd=(50, 0, 0), puff=-.2), 'out'), (17, key(AIR, still=0, hd=(10, 0, 0), jaw=0, **wings(26, 10, 22, 22, 12)), 'io'), (26, AIR)], air=True)

# nothing left: he reaches back, there is nothing, he shakes himself like a money box, and a feather falls out
PAT = key(FETCH, R=arm('hang', at(.020, .010, .010)), Lbz=0, Rbz=0)
SHAKEN = N(hip=(0, .020, -.070), lean=(26, 0, 0), sp=(8, 0, 0), ch=(8, 0, 0), nk=(-14, 0, 0), hd=(6, 0, 0), **WIDE, Lbz=0, Rbz=0, L=arm('loose', (.400, -.060, .540)), R=arm('loose', (.396, -.020, .520)))
SHRUG = N(hip=(-.010, .010, -.014), lean=(-3, -6, 0), sp=(-2, 0, 0), ch=(-5, 0, 0), nk=(3, 0, 0), hd=(6, -18, -14), Lbz=0, Rbz=0, L=arm('loose', (.420, -.110, .560), p=(.20, -.30, .90)), R=arm('loose', (.414, -.090, .550), p=(.20, -.30, .90)))


def money_box(f, k):
    a = bump(f, 13, 18, 29)
    k['turn'] = k['turn'] + A(0, 13 * sin(f * 1.75), 6 * sin(f * 1.75 + .8)) * a
    k['crate'] = k['crate'] + A(0, 10 * sin(f * 1.75 - 1.2), 12 * sin(f * 1.75 - 1.0)) * a
    k['hd'] = k['hd'] + A(0, 0, 9 * sin(f * 1.75 - .7)) * a


mvs('bombDry', 'NoBombs', [(0, key(mix(G, PAT, .5), still=0, Lbz=0, Rbz=0)), (5, PAT, 'out'), (8, key(PAT, L=arm('reachb', (.200, .120, .690)))), (11, key(PAT, L=arm('reachb', (.224, .110, .740)))), (17, SHAKEN, 'io'), (24, key(SHAKEN, hip=(0, .020, -.060))), (31, SHRUG, 'out'), (38, SHRUG), (46, key(G, Lbz=0, Rbz=0))], sides=True, live=money_box)
mvs('bombDryAir', 'NoBombsAir', [(0, key(AIR, still=0, puff=.3)), (5, key(FULLB, puff=.7), 'out'), (9, key(SPIT, jaw=32), 'in'), (12, key(SPIT, jaw=34, hd=(52, 0, 0))), (15, key(SPIT, jaw=30, hd=(50, 0, 9))), (18, key(SPIT, jaw=30, hd=(50, 0, -9))), (22, key(AIR, still=0, jaw=0, hd=(14, -14, -8), puff=-.3), 'io'), (30, AIR)], air=True)

# --- Banking Run: down, across and up in less time than it takes to say so ------------------------------------------------------------------------------------------------
TIP = A_(hip=(0, .040, .050), lean=(58, 0, 0), sp=(4, 0, 0), ch=(3, 0, 0), nk=(-16, 0, 0), hd=(12, 0, 0), reach=-.010, piv=MID, turn=(4, 0, -20), **wings(58, 34, 72, 50, 16, .30))
STOOP = A_(hip=(0, .010, .010), lean=(80, 0, 0), sp=(-2, 0, 0), ch=(-4, 0, 0), nk=(-34, 0, 0), hd=(4, 0, 0), reach=.034, piv=MID, turn=(32, 0, -30), **wings(8, 64, 16, 80, 8, .62))
FLATOUT = key(STOOP, turn=(0, 0, -34), lean=(84, 0, 0), hd=(2, 0, 0), **{**wings(22, 26, 30, 44, 8, .10), **wing('R', 14, 30, 20, 48, 8, .10)})
PULLUP = key(STOOP, turn=(-34, 0, -14), lean=(74, 0, 0), sp=(-7, 0, 0), ch=(-10, 0, 0), hd=(-4, 0, 0), **wings(-26, 16, -34, 28, -14, 0))
mvs('sspecialAir', 'BankingRun', [(0, key(mix(AIR, TIP, .7), still=0, piv=MID)), (3, TIP, 'out'), (8, STOOP, 'in'), (13.5, FLATOUT, 'lin'), (19, PULLUP, 'io'), (23, key(PULLUP, turn=(-30, 0, -4), **wings(-34, 14, -46, 28, -8, .10)), 'out'), (29, key(AIR, piv=MID, turn=(-8, 0, 2), lean=(56, 0, 0), **wings(26, 10, 22, 22, 12, .05))), (34, key(AIR, piv=MID))], air=True, sides=True)

# --- Backblast: a stick on his own chest, a moment to think about it, and away he goes ----------------------------------------------------------------------------------------
BANG = 14
TAKES = N(hip=(0, .010, -.030), lean=(8, 14, 0), sp=(4, 4, 0), ch=(4, 14, 0), nk=(-2, -10, 0), hd=(20, 8, 0), L=arm('vest', (.120, -.200, .450)), R=arm('hang', at(.030, -.020, .020)), Lth=1, Ltz=1.7)
BRACED = N(hip=(0, .030, -.082), lean=(-6, 18, 0), sp=(-4, 4, 0), ch=(-10, 14, 0), nk=(14, 0, 0), hd=(-14, 34, 16), **WIDE, L=arm('hold', (.040, -.290, .430), f=(-.80, -.45, .10), p=(.10, .95, 0), c=.8), R=arm('ears', (.196, -.060, .800)), Lth=1, Ltz=2.2)
BLOWN = N(turn=(-38, 0, 0), piv=MID, hip=(0, .060, .060), lean=(30, 0, 0), sp=(12, 0, 0), ch=(12, 0, 0), nk=(10, 0, 0), hd=(26, 0, 0), jaw=16, puff=-.4, la=(.140, -.240, .170), lf=(-34, 8, 0), lk=(.3, -1, .3), ra=(.134, -.220, .160), rf=(-26, 8, 0), rk=(.3, -1, .3), grip=-26, **OFF, L=arm('loose', (.290, -.330, .560), f=(.10, -.98, .10)), R=arm('loose', (.286, -.320, .530), f=(.10, -.98, .10)), Ltz=0)
SAILS = key(BLOWN, turn=(-74, 0, 6), lean=(8, 0, 0), sp=(2, 0, 0), ch=(0, 0, 0), nk=(14, 0, 0), hd=(4, 0, 8), la=(.150, -.130, .120), ra=(.144, -.080, .100), L=arm('loose', (.420, -.150, .660)), R=arm('loose', (.410, -.110, .620)))
THUD = key(LAID, turn=(-92, 0, 0), jaw=14, nk=(-28, 0, 0), hd=(-30, 0, 0), la=(.156, -.170, .220), ra=(.150, -.130, .190), Ltz=0, puff=-.4)
gone = lambda k, **o: key(k, Ltz=0, **o)
mvs('sspecial', 'Backblast', [(0, key(mix(G, TAKES, .7), still=0)), (3.4, TAKES, 'out'), (8, BRACED, 'io'), (13.2, key(BRACED, hip=(0, .034, -.094), hd=(-16, 40, 20))), (BANG, BLOWN, 'lin'), (17, key(BLOWN, turn=(-46, 0, 0), hip=(0, .070, .070)), 'out'), (27, SAILS), (36, key(SAILS, turn=(-86, 0, -4), hip=(0, .040, -.060))), (38.5, THUD, 'in'), (43, gone(LAID, turn=(-70, 0, 4)), 'out'), (48, gone(LAID, turn=(-84, 0, 0)), 'in'), (58, gone(LAID)),
    (67, gone(SAT), 'io'), (72, gone(SAT, hd=(10, 0, 20), sp=(4, 0, 4))), (77, gone(SAT, hd=(12, 0, -18), sp=(6, 0, -3))), (85, gone(RISER)), (91, S(hip=(-.010, -.002, -.012), ch=(-6, -2, 1.5), nk=(5, 2, 0), Ltz=.6)), (96, G)], sides=True, live=lambda f, k: (shake(f, k, .9) if 6 < f < BANG else rattle(f, k, 38, 1.2), None)[1], floor=(36, 96))

# --- Downdraft: the biggest beat he has -------------------------------------------------------------------------------------------------------------------------------------------
BIG = key(GATHER, still=0, hip=(0, .014, -.070), lean=(34, 0, 0), sp=(12, 0, 0), ch=(12, 0, 0), nk=(-20, 0, 0), hd=(-4, 0, 0), reach=-.022, puff=.9, la=(.140, -.060, .190), ra=(.136, -.030, .200), grip=34, **wings(80, 6, 92, 4, 12, .04, 0))
STROKE = key(AIR, still=0, hip=(0, -.024, .050), lean=(-10, 0, 0), sp=(-12, 0, 0), ch=(-20, 0, 0), nk=(4, 0, 0), hd=(-44, 0, 0), reach=.044, puff=-.4, la=(.092, .020, .060), lf=(66, 0, 0), ra=(.088, .000, .054), rf=(62, 0, 0), grip=20, **wings(-44, -14, -44, -10, -26, 0, 16))
ARROW = key(STROKE, lean=(17, 0, 0), sp=(-7, 0, 0), ch=(-11, 0, 0), nk=(-8, 0, 0), hd=(-46, 0, 0), reach=.044, la=(.100, -.010, .150), lf=(46, 0, 0), lk=(.4, -1, .2), ra=(.090, .060, .060), rf=(70, 0, 0), **wings(-46, 34, -56, 56, 4, .22, -6))
mvs('uspecial', 'Downdraft', [(0, key(BIG, hip=(0, .010, -.040), **wings(50, 12, 48, 20, 10, .30))), (4.4, BIG, 'out'), (6.4, key(BIG, hip=(0, .008, -.082), **wings(86, 2, 98, 0, 14, 0, -6)), 'out'), (9, STROKE, 'in'), (12, key(STROKE, hip=(0, -.020, .056), **wings(-66, -22, -78, -20, -14, 0, 18)), 'out'), (18, ARROW, 'io'), (28, key(ARROW, reach=.040, hd=(-34, 0, 0))), (36, key(FALL, still=0, lean=(-4, 0, 0), hd=(-6, 0, 0), jaw=0, puff=.2, **wings(34, -6, 40, 2, 4, 0, 10))), (44, key(FALL, still=0, **wings(56, 6, 48, 14, 10, .04, 12))), (52, FALL)], air=True)

# --- Pelican Dive: folds up, tips over, and is a bomb with a face -----------------------------------------------------------------------------------------------------------------------
STEEP = 69                                                                              # how far below level he is going
HOPUP = A_(piv=MID, hip=(0, .010, .050), lean=(18, 0, 0), sp=(6, 0, 0), ch=(4, 0, 0), nk=(-10, 0, 0), hd=(6, 0, 0), la=(.116, -.060, .200), lf=(20, 6, 0), ra=(.112, -.034, .190), rf=(24, 6, 0), grip=24, **wings(-34, 6, -36, 16, -12, .1))
OVERIT = A_(piv=MID, turn=(40, 0, 0), hip=(0, .010, .070), lean=(62, 0, 0), sp=(9, 0, 0), ch=(8, 0, 0), nk=(-4, 0, 0), hd=(22, 0, 0), reach=-.020, puff=.4, la=(.110, .000, .180), lf=(50, 0, 0), ra=(.106, .010, .170), rf=(50, 0, 0), grip=20, **wings(40, 40, 60, 60, 20, .45))
DART = A_(piv=MID, turn=(STEEP, 0, 0), hip=(0, 0, .010), lean=(88, 0, 0), sp=(-2, 0, 0), ch=(-3, 0, 0), nk=(-36, 0, 0), hd=(0, 0, 0), reach=.046, puff=-.7, la=(.076, .070, .070), lf=(70, -4, 0), ra=(.072, .060, .074), rf=(68, -4, 0), grip=16, **wings(-6, 74, -4, 86, 0, .80))


def whistling(f, k):
    if f > 18:
        a = min(1, (f - 18) / 6)
        for U, o in (('L', 0), ('R', 1.7)):
            k[U + 'fx'] = k[U + 'fx'] + 5 * sin(1.9 * f + o) * a
            k[U + 'wa'] = k[U + 'wa'] + A(2.0 * sin(1.3 * f + o), 0, 3 * sin(1.3 * f + o - .8), 0, 0, 0) * a
        k['turn'] = k['turn'] + A(0, 0, 3.0 * sin(TAU * f / 36)) * a


_dive = [(18, DART, 'in'), (21, key(DART, reach=.050)), (90, DART)]
mvs('dspecial', 'PelicanDive', [(0, key(SQ_ := key(CRUSH, still=0, piv=MID), hip=(0, .020, -.090), **HANDS)), (4, key(SQ_, hip=(0, .026, -.122), **wings(60, 16, 70, 26, 10, .2)), 'out'), (8, HOPUP, 'in'), (13.5, OVERIT, 'io'), *_dive], air=True, live=whistling)
mvs('dspecialAir', 'PelicanDiveAir', [(0, key(AIR, still=0, piv=MID, hip=(0, .020, .040), lean=(44, 0, 0), **wings(30, 20, 40, 34, 14, .2))), (6, key(HOPUP, hip=(0, .010, .080), **wings(10, 14, 30, 24, 4, .2)), 'out'), (13, OVERIT, 'io'), *_dive], air=True, live=whistling)
RISES = key(FALL, still=0, piv=MID, turn=(-10, 0, 0), lean=(-6, 0, 0), sp=(-6, 0, 0), ch=(-12, 0, 0), hd=(-16, 0, 0), jaw=6, **wings(62, -2, 72, 4, 10, 0, 8))
mvs('diveHit', 'DiveBounce', [(0, key(DART, turn=(44, 0, 0), reach=-.010, nk=(-20, 0, 0), hd=(14, 0, 0), **wings(10, 60, 14, 74, 8, .4))), (2, key(DART, turn=(24, 0, 0), reach=-.024, lean=(60, 0, 0), sp=(8, 0, 0), ch=(6, 0, 0), nk=(-10, 0, 0), hd=(20, 0, 0), **wings(20, 30, 26, 44, 10, .2)), 'out'), (6, key(RISES, turn=(-22, 0, 0), **wings(-30, 4, -34, 12, -14, 0, 8)), 'in'), (13, RISES, 'io'), (22, key(FALL, piv=MID, **wings(40, 8, 34, 18, 8, .06, 8))), (34, key(FALL, piv=MID))], air=True)
# in up to his goggles. His feet do what they can; then the crate's weight does it for him
PLANTED = key(DART, turn=(76, 0, 0), lean=(92, 0, 0), sp=(4, 0, 0), ch=(4, 0, 0), nk=(-30, 0, 0), hd=(4, 0, 0), reach=-.010, headw=1, la=(.120, .060, .100), lf=(40, 0, 0), ra=(.116, .040, .130), rf=(50, 0, 0), lk=(.5, -1, 0), rk=(.5, -1, 0), **wings(24, 20, 30, 30, 0, .1, 10))
DEEP, IN = .135, .16
WHOMP = bury(key(PLANTED, reach=-.030, sp=(12, 0, 0), ch=(12, 0, 0), la=(.140, -.040, .160), ra=(.134, -.060, .180), **wings(50, 10, 60, 20, 0, 0, 16)), DEEP + .02, IN)
STUCK = bury(hands(PLANTED, L=arm('prop', (.360, -.030, .800)), R=arm('prop', (.352, -.040, .800))), DEEP, IN)
HEAVED = bury(hands(key(PLANTED, turn=(66, 0, 0), reach=.020, hip=(0, .010, .020), la=(.120, -.100, .200), ra=(.116, -.090, .210)), L=arm('prop', (.350, -.080, .830)), R=arm('prop', (.344, -.080, .830))), DEEP - .02, IN)


POPPED = A_(piv=MID, hip=(0, .020, .000), lean=(6, 0, 0), sp=(8, 0, 0), ch=(4, 0, 0), nk=(-6, 0, 0), hd=(-20, 0, 0), jaw=14, la=(.150, -.150, .180), lf=(-20, 10, 0), ra=(.146, -.130, .170), rf=(-20, 12, 0), lk=(.5, -1, .3), rk=(.5, -1, .3), **HANDS, L=arm('loose', (.400, -.180, .640)), R=arm('loose', (.390, -.150, .620)))


def kicking(f, k):
    a = bump(f, 5, 10, 33)
    for n, o in (('la', 0.0), ('ra', np.pi)):
        k[n] = k[n] + A(0, .062 * sin(.95 * f + o), .040 * sin(.95 * f + o + 1.2)) * a
    k['turn'] = k['turn'] + A(2.5 * sin(.95 * f), 0, 6 * sin(.48 * f)) * a


mvs('diveLand', 'DiveLand', [(0, WHOMP), (1, WHOMP), (4, bury(key(PLANTED, hip=(0, 0, .020), **wings(40, 16, 46, 26, 0, .1, 14)), DEEP, IN), 'out'), (11, STUCK), (24, STUCK), (29, HEAVED, 'io'), (32, bury(hands(key(PLANTED, turn=(80, 0, 0), reach=-.024), L=arm('prop', (.360, -.050, .790)), R=arm('prop', (.352, -.056, .790))), DEEP, IN)), (34.5, bury(hands(key(PLANTED, turn=(60, 0, 0), reach=.040), L=arm('loose', (.400, -.120, .640)), R=arm('loose', (.390, -.100, .620))), -.02, IN - .02), 'in'), (38, key(POPPED, turn=(6, 0, 0), off=(0, .05, .17)), 'lin'),
    (42.5, key(SAT, lean=(-6, 0, 0), hd=(-4, 0, 0), jaw=8), 'in'), (45, key(SAT, hd=(17, 0, 0)), 'out'), (47.5, key(SAT, hd=(10, -10, -16))), (50.5, key(SAT, hd=(10, 10, 14))), (54.5, RISER, 'io'), (57.5, S(hip=(-.010, -.002, -.012), ch=(-6, -2, 1.5), nk=(5, 2, 0))), (60, G)], live=kicking, floor=(0, 60))

# --- Carpet Rollout: up and out of the picture; across it; and back as if nothing had happened -----------------------------------------------------------------------------------------------
LEVEL = A_(piv=MID, hip=(0, .030, .010), lean=(76, 0, 0), sp=(-4, 0, 0), ch=(-7, 0, 0), nk=(-30, 0, 0), hd=(4, 0, 0), reach=.026, la=(.090, .080, .076), lf=(66, -4, 0), ra=(.086, .070, .080), rf=(64, -4, 0), **wings(10, 8, 6, 16, 4, 0, 4))


def bombing(f, k):
    if 60 <= f < 128:                                                                    # each one gone is a load off: he bobs up, and the pouch swings
        u = (f - 62) % 8
        a = np.exp(-u / 2.2) * (1 if f >= 62 else 0)
        k['off'] = k['off'] + A(0, 0, .030 * a)
        k['jaw'], k['puff'] = 12 + 18 * a, .9 - .8 * a
        k['hd'] = k['hd'] + A(14 * a, 0, 0)
        for U in 'LR':
            k[U + 'wa'] = k[U + 'wa'] + A(-7 * a, 0, -11 * a, 0, -4 * a, 0)


mvs('super2', 'CarpetRollout', [(0, key(BIG, hip=(0, .010, -.060), **wings(40, 12, 40, 20, 10, .30))), (6, BIG, 'out'), (11, key(BIG, hip=(0, .008, -.090), **wings(88, 2, 100, 0, 14, 0, -6))), (14, STROKE, 'in'), (18, key(STROKE, hip=(0, -.020, .056), **wings(-66, -22, -78, -20, -14, 0, 18)), 'out'), (24, ARROW), (40, ARROW), (48, key(LEVEL, turn=(0, 0, -16))), (58, key(LEVEL, turn=(4, 0, 0)), 'io'), (128, key(LEVEL, turn=(4, 0, 0))), (136, key(FALL, still=0, piv=MID)), (147, FALL), (150, key(CRUSH, still=0, Lwg=.4, Rwg=.4), 'in'), (153, key(CRUSH, still=0, hip=(0, .032, -.122)), 'out'),
    (160, S(hip=(-.010, -.004, .000), lean=(-3, -5, -2), sp=(-4, -1, 1), ch=(-9, -2, 1.5), nk=(7, 2, 0), hd=(-4, 0, 0))), (172, G)], air=True, live=bombing)

# --- Warhead: his up special's motion, both wings slapped down, one on either side; and if they are under one, he is gone ---------------------------------------------------------------------
QUARTER = 46
LOOM = key(BIG, turn=(0, QUARTER, 0), hip=(0, .010, .020), lean=(-4, 0, 0), sp=(-5, 0, 0), ch=(-12, 0, 0), nk=(4, 0, 0), hd=(4, 0, 0), la=(.136, .010, .118), lf=(44, 4, 0), lw=0, lt=-44, ra=(.138, .024, .118), rf=(44, 10, 0), rw=0, rt=-44, grip=0, reach=.014, **wings(76, 2, 92, 0, 10, 0, 12))
SLAPPED = N(turn=(0, QUARTER, 0), hip=(0, .012, -.140), lean=(30, 0, 0), sp=(8, 0, 0), ch=(8, 0, 0), nk=(-28, 0, 0), hd=(8, 0, 0), reach=-.020, puff=.4, la=(.190, -.050, .080), lf=(0, 22, 0), lk=(1, -1, 0), ra=(.186, .000, .080), rf=(0, 26, 0), rk=(1, -1, 0), **wings(-38, -6, -52, -12, -16, 0, -8))
mvs('breaker', 'Warhead', [(0, key(mix(G, LOOM, .5), still=0, turn=(0, QUARTER * .5, 0), hip=(0, .012, -.060))), (3.5, key(LOOM, hip=(0, .010, -.090), lean=(14, 0, 0), ch=(4, 0, 0), la=(.156, -.020, .080), lf=(0, 10, 0), lt=0, ra=(.150, .040, .080), rf=(0, 16, 0), rt=0, **wings(46, 6, 56, 8, 8, .10)), 'out'), (8, LOOM, 'out'), (9.4, key(LOOM, **wings(80, 0, 98, -2, 12, 0, 14))), (12, SLAPPED, 'in'), (15, key(SLAPPED, hip=(0, .014, -.152), lean=(34, 0, 0)), 'out'), (24, SLAPPED), (32, key(SLAPPED, hip=(0, .012, -.110), lean=(20, 0, 0), **wings(-30, 2, -36, 4, 0, .1, 6))),
    (44, key(hands(S(hip=(-.004, .012, -.050), lean=(10, -4, -2), nk=(-8, 0, 0), hd=(6, 0, 0))), turn=(0, QUARTER * .5, 0))), (54, S(hip=(-.010, -.002, -.008), ch=(-6, -2, 1.5), nk=(5, 2, 0))), (62, G)], sides=True)
mvs('breakerThrow', 'WarheadLaunch', [(0, SLAPPED), (5, key(BIG, turn=(0, 20, 0), hip=(0, .012, -.110), lw=0, rw=0, la=(.170, -.040, .080), lf=(0, 16, 0), ra=(.166, .020, .080), rf=(0, 20, 0), grip=0, **wings(70, 6, 82, 8, 10, .1)), 'io'), (9, key(BIG, hip=(0, .010, -.120), lw=0, rw=0, la=(.160, -.040, .080), lf=(0, 12, 0), ra=(.156, .030, .080), rf=(0, 16, 0), grip=0, **wings(88, 2, 100, 0, 14, 0, -6))), (12, STROKE, 'in'), (15.5, key(STROKE, hip=(0, -.020, .056), **wings(-66, -22, -78, -20, -14, 0, 18)), 'out'), (22, ARROW), (70, ARROW)], air=True, sides=True, floor=(0, 9))
# the scene: up out of the cloud with it on his back, where his own bombs were, a slow roll one way and the other; and when he turns right over, it falls off
LADEN = key(LEVEL, lean=(75, 0, 0), sp=(-7, 0, 0), ch=(-13, 0, 0), nk=(-34, 0, 0), hd=(-4, 0, 0), reach=.020, gog=1, Lbz=0, Rbz=0, **wings(14, 4, 6, 6, -24, 0, 6))


def heavy(f, k):
    """It is too much for him and he will not have it noticed: every beat is hard work, and between them he sinks."""
    a, on = 1 - ease(f, 214, 226), 1 - ease(f, 238, 241)
    c = TAU * f / 58
    k['turn'] = k['turn'] + A(0, 0, 15 * sin(TAU * f / 132)) * a
    for U in 'LR':
        k[U + 'wa'] = k[U + 'wa'] + A(17 * sin(c), 3 * cos(c), 23 * sin(c - .6), 4 * cos(c - .5), 7 * cos(c), .06 * max(0, cos(c))) * a
    k['off'] = k['off'] + A(0, 0, -.030 * sin(c - 1.1)) * a
    k['crate'] = k['crate'] + A(3.0 * sin(c - 1.9), 0, 6 * sin(TAU * f / 132 - .9)) * a                       # it slides after him, late, each way
    k['hip'] = k['hip'] + A(0, 0, -.012 * sin(c - 1.7)) * a
    if f >= 222:                                                                                              # over he goes, and it leans out of the crate before it leaves; then he is light
        k['crate'] = k['crate'] + A(16 * ease(f, 228, 242), 0, 0) * on + A(-13 * np.exp(-(f - 241) / 7) * cos(TAU * (f - 241) / 15), 0, 0) * (1 - on)


def scene_clip():
    up = key(LADEN, turn=(-26, 0, 0))
    add('WarheadSoar', 300, [(0, up), (70, key(LADEN, turn=(-8, 0, 0))), (120, LADEN), (212, LADEN), (222, key(LADEN, turn=(0, 0, -24), **wings(30, 10, 34, 20, 8, .1))), (246, key(LADEN, turn=(0, 0, 184), **wings(16, 4, 14, 10, 4, 0)), 'io'), (254, key(LADEN, turn=(0, 0, 180), off=(0, 0, .11), hd=(12, 0, 0), **wings(-16, 4, -24, 12, 4, 0)), 'out'), (270, key(LADEN, turn=(0, 0, 180), off=(0, 0, .05), hd=(16, 0, 0), **wings(14, 4, 10, 10, 4, 0))), (300, key(LADEN, turn=(0, 0, 180), off=(0, 0, .08), hd=(10, 0, 0), **wings(20, 8, 20, 16, 4, 0)))], air=True, live=heavy)


scene_clip()
