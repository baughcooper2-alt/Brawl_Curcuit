"""What he does when nobody is being bombed."""
from basics import *
from grabs import SAT

# --- up: licks a feather, holds it to the wind, and nods as if that had told him something ---------------------------------------------------------------------------
EASY = dict(R=arm('hang', at(.018, .014, .008), c=.06))
TOLICK = N(hip=(-.006, .010, -.016), lean=(3, 8, -2), sp=(1, 3, 0), ch=(1, 8, 0), nk=(-6, -8, 0), hd=(14, -8, -10), L=arm('tips', (.150, -.330, .520), f=(-.30, -.30, .90)), Lq=(-8, 44, 66, 60), jaw=16, **EASY)
LICK0, LICK1 = key(TOLICK, tg=.75, jaw=20, L=arm('tips', (.140, -.330, .500), f=(-.30, -.30, .90))), key(TOLICK, tg=1, jaw=16, hd=(-4, -8, -12), nk=(-10, -8, 0), L=arm('tips', (.140, -.330, .470), f=(-.30, -.30, .90)))
WET = N(hip=(-.012, .000, .000), lean=(-4, -4, -3), sp=(-3, 0, 0), ch=(-9, -4, 3), nk=(6, 2, 0), hd=(-14, 12, 8), reach=.012, L=arm('salute', (.300, -.110, .930), f=(.04, -.05, 1), p=(-.30, -.90, 0), c=0), Lq=(-8, 40, 62, 60), **EASY)
SENSE = key(WET, hd=(-6, 26, -12), ch=(-7, 2, 2), hip=(-.006, .000, -.008))
NOD = N(hip=(-.008, .004, -.020), lean=(2, -4, -2), sp=(0, 0, 0), ch=(-2, -4, 2), nk=(-2, 2, 0), hd=(17, 0, 0), L=arm('salute', (.300, -.130, .820), f=(.04, -.10, 1), p=(-.30, -.90, 0), c=0), Lq=(-8, 40, 62, 60), **EASY)
mvs('tauntUp', 'TestTheWind', facing([(f, flip(k), *e) for f, k, *e in [(0, G), (10, key(TOLICK, jaw=0, hd=(4, -8, -4)), 'io'), (18, key(TOLICK, jaw=14)), (25, LICK0, 'out'), (37, LICK1, 'io'), (42, key(LICK1, tg=0, jaw=4), 'out'), (47, key(TOLICK, jaw=0, hd=(4, -4, 0), L=arm('swing', (.320, -.230, .600), f=(.10, -.50, .86)))), (66, WET, 'io'), (78, WET), (84, SENSE, 'out'), (106, key(SENSE, hd=(-7, 27, -13))), (112, key(NOD, hd=(-6, 0, 0)), 'io'), (117, NOD, 'in'), (121, key(NOD, hd=(3, 0, 0))), (125, key(NOD, hd=(13, 0, 0)), 'in'), (131, key(NOD, hd=(1, 0, 0))), (150, G)]], 38, 5, 9), sides=True,
    live=lambda f, k: k.update(Rsp=k['Rsp'] + 2 * sin(f * .55) * bump(f, 58, 70, 110), crate=k['crate'] + A(0, 0, 1.5 * sin(f * .2) * bump(f, 58, 70, 110))))

# --- down: the crate is a seat, the air in front of him an instrument panel, and he does the engine himself ------------------------------------------------------------------------
COCKPIT = N(sit=1, turn=(-46, 0, 0), hip=(0, .040, -.120), lean=(10, 0, 0), sp=(12, 0, 0), ch=(10, 0, 0), nk=(12, 0, 0), hd=(44, 0, 0), la=(.120, -.230, .230), lf=(-30, 4, 0), lk=(.4, -1, .5), ra=(.116, -.220, .222), rf=(-30, 4, 0), rk=(.4, -1, .5), **OFF, L=arm('wheel', (.130, -.330, .500)), R=arm('wheel', (.130, -.330, .500)), puff=.6, tail=(48, 0, 0))
BANK = lambda s, **k: key(COCKPIT, turn=(-46, 0, 14 * s), hd=(44, 10 * s, -9 * s), L=arm('wheel', (.150, -.330, .500 - .060 * s)), R=arm('wheel', (.150, -.330, .500 + .060 * s)), **k)
CLIMB = key(COCKPIT, turn=(-66, 0, 0), hd=(26, 0, 0), L=arm('wheel', (.126, -.270, .470)), R=arm('wheel', (.126, -.270, .470)), la=(.120, -.236, .250), ra=(.116, -.226, .242), tail=(88, 0, 0))


def engine(f, k):
    a = bump(f, 44, 58, 172)
    k['puff'] = k['puff'] + .40 * sin(f * 2.1) * a
    k['jaw'] = k['jaw'] + (4 + 3 * sin(f * 2.1 + .6)) * a
    k['ch'] = k['ch'] + A(.7 * sin(f * 1.9), .5 * sin(f * 2.3), 0) * a
    k['crate'] = k['crate'] + A(1.2 * sin(f * 2.2 + 1), 0, 1.0 * sin(f * 1.7)) * a
    k['ra'] = k['ra'] + A(0, -.020, .006) * sin(f * .30) * a


mvs('tauntDown', 'Cockpit', facing([(0, G), (9, key(K, L=arm('prop', (.330, .110, .180)), R=arm('prop', (.330, .130, .180))), 'io'), (20, key(COCKPIT, turn=(-10, 0, 0), hd=(14, 0, 0), hip=(0, .070, -.200), lw=0, rw=0, la=(.150, -.140, .080), lf=(0, 8, 0), ra=(.146, -.120, .080), rf=(0, 10, 0), L=arm('prop', (.340, .080, .160)), R=arm('prop', (.340, .090, .160))), 'in'), (30, key(COCKPIT, turn=(-54, 0, 0)), 'out'), (36, COCKPIT), (46, key(COCKPIT, L=arm('wheel', (.250, -.300, .560), c=0))), (54, COCKPIT), (74, BANK(1)), (86, BANK(1)), (104, BANK(-1)), (116, BANK(-1)), (134, CLIMB, 'io'), (150, CLIMB), (164, COCKPIT, 'in'), (168, key(COCKPIT, turn=(-36, 0, 0)), 'out'),
    (178, key(SAT, L=arm('hang', at(.04, -.04, .05)), R=arm('hang', at(.04, -.03, .05)))), (190, key(CRUSH, still=0, hip=(0, .030, -.100))), (200, S(hip=(-.010, -.002, -.010), ch=(-7, -2, 1.5), nk=(5, 2, 0))), (210, G)], 34, 5, 6), sides=True, live=engine)

# --- right: salute; goggles down; thumb up --------------------------------------------------------------------------------------------------------------------------------------------------
TALLER = dict(hip=(-.004, -.002, .000), lean=(-3, 0, 0), sp=(-4, 0, 0), ch=(-10, 0, 0), nk=(7, 0, 0), hd=(-3, 0, 0), reach=.012, la=(.118, .000, .080), lf=(0, 6, 0), ra=(.116, .020, .080), rf=(0, 10, 0))
SAL = N(**TALLER, L=arm('salute', (.236, -.160, .800)), R=arm('hang', at(-.020, .030, -.010), c=0))
AWAY = N(**{**TALLER, 'hd': (-6, 0, -5)}, L=arm('swing', (.400, -.250, .780), f=(.40, -.70, .60), c=0), R=arm('hang', at(-.010, .030, -.006), c=0))
GRIPS = N(hip=(-.008, .006, -.022), lean=(3, 0, 0), sp=(1, 0, 0), ch=(1, 0, 0), nk=(-4, 0, 0), hd=(10, 0, 0), L=arm('salute', (.170, -.190, .800), f=(-.70, .10, .70), c=.55), R=arm('salute', (.170, -.190, .800), f=(-.70, .10, .70), c=.55))
PULLED = key(GRIPS, hd=(-2, 0, 0), gog=1, L=arm('salute', (.176, -.200, .740), f=(-.70, .10, .70), c=.55), R=arm('salute', (.176, -.200, .740), f=(-.70, .10, .70), c=.55))
THUMB = N(hip=(-.012, -.010, -.010), lean=(2, -16, -3), sp=(-2, -4, 0), ch=(-6, -14, 3), nk=(4, 14, 0), hd=(-3, 16, 12), gog=1, la=(.142, -.050, .080), L=arm('salute', (.270, -.320, .640), f=(.05, -.15, 1), p=(-.95, .20, .05), c=0), Lq=(-14, 74, 86, 84), R=arm('hang', at(.010, .040, .010), c=.3))
mvs('tauntSide', 'Salute', facing([(f, flip(k), *e) for f, k, *e in [(0, G), (8, N(hip=(-.004, .010, -.030), lean=(5, 0, 0), sp=(2, 0, 0), ch=(3, 0, 0), hd=(5, 0, 0), L=arm('swing', (.340, -.200, .560)), R=arm('hang', at()))), (18, SAL, 'out'), (34, SAL), (39, AWAY, 'in'), (43, key(AWAY, L=arm('swing', (.410, -.260, .750), f=(.40, -.76, .50), c=0)), 'out'), (55, GRIPS, 'io'), (59, GRIPS), (63, PULLED, 'in'), (69, key(PULLED, hd=(-4, 0, 0))), (78, key(THUMB, hip=(-.008, .006, -.026), ch=(2, -4, 0), L=arm('swing', (.300, -.180, .520), c=.8)), 'io'), (88, THUMB, 'out'), (91, key(THUMB, hip=(-.012, -.008, -.016))), (112, THUMB), (124, key(GRIPS, gog=.5), 'io'), (128, key(GRIPS, gog=0, hd=(6, 0, 0))), (140, G)]], 40, 4, 6), sides=True)

# --- left: reads a map three ways up, and settles the matter ----------------------------------------------------------------------------------------------------------------------------------
def held(tilt, y=-.330, z=.500, wide=.170, **k):
    """Both hands on the map's edges, the map turned by tilt degrees."""
    a = np.radians(tilt)
    dx, dz = wide * cos(a), wide * sin(a)
    f = lambda m: (.10 * m, -.55, .83)
    return dict(L=arm('wheel', (max(.02, dx), y, z + dz), c=.55), R=arm('wheel', (max(.02, dx), y, z - dz), c=.55), **k)


READ = N(hip=(-.008, .012, -.020), lean=(3, 0, -1), sp=(3, 0, 0), ch=(3, 0, 0), nk=(-2, 0, 0), hd=(22, 0, 0), **held(0))
ROLLED = N(hip=(-.004, .012, -.026), lean=(4, 0, 0), sp=(3, 0, 0), ch=(4, 0, 0), nk=(-4, 0, 0), hd=(16, 0, 0), **held(0, z=.480, wide=.050))
TWIST = lambda t, **k: key(READ, **held(t, wide=.150), **k)
EATS = N(hip=(-.004, .000, -.024), lean=(8, 0, 0), sp=(3, 0, 0), ch=(3, 0, 0), nk=(-6, 0, 0), hd=(6, 0, 0), jaw=30, puff=.6, L=arm('wheel', (.090, -.330, .560), c=.7), R=arm('wheel', (.090, -.330, .560), c=.7))
CHEW = N(hip=(-.008, .004, -.014), lean=(-1, 0, 0), sp=(-1, 0, 0), ch=(-4, 0, 0), nk=(4, 0, 0), hd=(-6, 0, 0), puff=1.2, L=arm('hang', at(.02, -.04, .03)), R=arm('hang', at(.02, -.03, .03)))
GULP = key(CHEW, hip=(-.008, .000, .002), hd=(-34, 0, 0), nk=(-6, 0, 0), reach=.024, puff=.5)


def paper(f, k):
    k['jaw'] = k['jaw'] + 7 * max(0, sin((f - 132) * .75)) * bump(f, 132, 138, 154)
    k['pouch'] = k['pouch'] + A(0, 10 * sin((f - 132) * .75)) * bump(f, 132, 138, 156)


mvs('tauntLeft', 'Map', facing([(0, G), (12, ROLLED, 'io'), (16, ROLLED), (22, READ, 'out'), (36, key(READ, hd=(24, 14, 4))), (50, key(READ, hd=(24, -14, 0))), (56, key(READ, hd=(20, 0, 10)), 'io'), (66, TWIST(88, hd=(20, 0, 16)), 'io'), (72, key(READ, hd=(22, 0, 14))), (86, key(READ, hd=(24, 10, 22))), (92, key(READ, hd=(20, 0, 0)), 'io'), (102, TWIST(88, hd=(20, 0, -12)), 'io'), (108, key(READ, hd=(24, 0, -16))), (118, key(READ, hd=(8, 0, 0), nk=(2, 0, 0)), 'io'), (123, EATS, 'in'), (128, key(EATS, jaw=2, hd=(-4, 0, 0), L=arm('wheel', (.120, -.300, .520), c=.2), R=arm('wheel', (.120, -.300, .520), c=.2)), 'in'), (136, CHEW), (154, CHEW),
    (161, GULP, 'io'), (166, key(GULP, puff=-.2, hd=(-30, 0, 0)), 'in'), (174, key(CHEW, puff=.1, hd=(4, 0, 0), L=arm('chest', (.080, -.200, .420)), R=arm('hang', at())), 'io'), (182, key(CHEW, puff=0, hd=(2, 0, 0), L=arm('chest', (.080, -.200, .400)), R=arm('hang', at()))), (190, G)], 34, 5, 7), sides=True, live=paper)
