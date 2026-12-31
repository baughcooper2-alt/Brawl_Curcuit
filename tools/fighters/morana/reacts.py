"""What happens to her, and how she gets out of it: starts, stops and turns, the shield, every blow she takes, the floor, the ledge, coming back.
What each is meant to say: docs/morana-motion.md.

One habit runs through all of it. Her eyes are the first thing back: she is looking at you again before the rest of her has its balance."""
import os

from basics import *
from ground import LOW
from rest import EDGE, FLAT, GLIDE, BACKGLIDE, HANGS, LAID, LOWDOWN, ROOM, SAT, UP_, UPAGAIN, VAULT
from states import AIR, C, FALL, FOUR, RUN, SQUAT, UP, add, cos, cyc, run, sin

TAU = 2 * np.pi
flung = lambda x, y, z, f, c=-.3: ('wide', (x, y, z), dict(f=f, p=(-.25, -.6, -.8), e=(1, .5, .3), c=c, w=0))
soft = lambda n, amt: lambda f, k: more(k, ch=(-amt * sin(TAU * f / n), 0, 0), puff=.25 + .25 * sin(TAU * f / n - .3), tank=(amt * sin(TAU * f / n - .8), 0, 0))

# --- starts, stops, turns ----------------------------------------------------------------------------------------------------------------------------------
RUN0 = key(RUN)
run(0, RUN0)
SHOVE = N(hip=(0, -.030, -.130), lean=(50, 0, 0), sp=(6, 0, 0), ch=(4, 0, 0), nk=(-30, -4, 0), hd=(4, -8, 0), la=(.150, .150, .100), lf=(24, 14, 0), lt=-24, ra=(.150, .210, .125), rf=(44, 16, 0), rt=-40, lk=(.6, -1, .1), rk=(.6, -1, .1),
          L=arm('back', (.300, .080, .560), (.35, .55, -.8), (-.4, -.8, .2), (1, .5, .2), -.1), R=arm('back', (.290, .060, .555), (.35, .55, -.8), (-.4, -.8, .2), (1, .5, .2), -.1), tank=(-30, 0, 0), puff=.6, **wings(40, -10))
add('InitialDash', 13, [(0, N(hip=(0, .010, -.090), lean=(28, 0, 0), sp=(7, 0, 0), nk=(-16, -4, 0), tank=(-20, 0, 0), **wings(24, 0))), (4, SHOVE, 'out'), (8, key(SHOVE, hip=(0, -.060, -.070), lean=(46, 0, 0), tank=(-8, 0, 0), **wings(-50, 26)), 'in'), (13, RUN0, 'io')], settle_feet=False)
HEELS = N(hip=(0, .150, -.180), lean=(-10, -8, 0), sp=(12, 0, 0), ch=(12, 0, 0), nk=(6, 6, 0), hd=(4, -14, 0), la=(.165, -.190, .092), lf=(-14, 18, 0), ra=(.170, -.080, .086), rf=(-6, 26, 0), lk=(.6, -.8, .4), rk=(.6, -.8, .4), R=arm('floor', (.330, .150, .140), (.45, -.35, -1), (-.3, .8, -.3), (1, .4, .4), 0, 1),
          L=arm('wide', (.345, -.150, .680), (.6, -.75, .1), (-.2, -.5, -.85), (1, .4, .1), -.25), tank=(34, 0, 0), puff=.5, **wings(48, -26))
add('Skid', 20, [(0, key(HEELS, hip=(0, .090, -.110), lean=(6, -4, 0), R=arm('wide', (.340, .090, .420), (.5, -.1, -1), (-.3, .8, -.3), (1, .4, .4), 0))), (4, HEELS, 'out'), (12, key(HEELS, hip=(0, .140, -.170), lean=(-4, -8, 0), tank=(44, 0, 0))), (20, N(hip=(0, .044, -.080), lean=(18, 0, 0), nk=(-9, -4, 0), tank=(-16, 0, 0)), 'io')], settle_feet=False)
# (the game has turned her already: her shoulders and the barrel are what is still coming round, the head is there)
ROUND = N(hip=(.010, .040, -.096), lean=(20, -34, -5), sp=(5, -12, 0), ch=(3, -14, 0), nk=(-8, 44, 0), hd=(3, -8, 0), la=(.180, .050, .086), lf=(8, 10, 0), ra=(.160, -.090, .092), rf=(12, 40, 0), rt=-10, tank=(-16, -34, 0), **wings(20, 6))
add('Turn', 11, [(0, ROUND), (5, key(ROUND, hip=(.004, .036, -.080), lean=(17, -10, -2), sp=(5, -4, 0), ch=(3, -5, 0), nk=(-6, 12, 0), tank=(-12, 20, 0)), 'out'), (11, G, 'io')])
add('DashTurn', 11, [(0, key(ROUND, hip=(.012, .070, -.130), lean=(26, -40, -8), **wings(44, 0))), (5, key(SHOVE, lean=(42, -12, -4), nk=(-26, 10, 0), tank=(-20, -26, 0)), 'out'), (11, RUN0, 'io')], settle_feet=False)
add('RunTurn', 14, [(0, key(HEELS, lean=(-4, -46, -6), nk=(4, 44, 0), hd=(4, -10, 0), tank=(30, -40, 0))), (6, key(SHOVE, hip=(.010, .040, -.150), lean=(34, -22, -8), nk=(-20, 22, 0), tank=(-16, -30, 0)), 'io'), (14, RUN0, 'in')], settle_feet=False)
add('CrouchDown', 8, [(0, N(hip=(0, .040, -.110), lean=(28, 0, 0), sp=(7, 0, 0), nk=(-16, -4, 0), tank=(-26, 0, 0))), (5, key(LOWDOWN, hip=(0, .074, -.214), tank=(-50, 0, 0)), 'in'), (8, LOWDOWN, 'out')])
add('CrouchUp', 11, [(0, key(LOWDOWN, hip=(0, .056, -.160), lean=(38, 0, 0), nk=(-24, -4, 0))), (6, N(hip=(0, .022, -.034), lean=(8, 0, 0), tank=(-22, 0, 0), puff=.4), 'out'), (11, G, 'io')])
add('LandHard', 26, [(0, key(FALL, lean=(18, 0, 0), la=G['la'], ra=G['ra'], lf=G['lf'], rf=G['rf'], lw=0, rw=0, lt=0, rt=0, hip=(0, .030, -.090))), (3, key(FOUR, hip=(0, .070, -.222), lean=(56, 0, 0), nk=(-20, -4, 0), hd=(18, -8, 0), tank=(-66, 0, 0), puff=1), 'in'), (7, key(FOUR, hip=(0, .074, -.232), lean=(58, 0, 0), nk=(-20, -4, 0), hd=(20, -8, 0), tank=(20, 0, 0)), 'out'),
                     (14, key(FOUR, hd=(2, -12, 0), puff=.8), 'io'), (26, N(hip=(0, .044, -.090), lean=(20, 0, 0), nk=(-12, -4, 0), tank=(-20, 0, 0)), 'io')])

# --- standing about: she swings the barrel round to where she can see it, taps the glass twice, and is not pleased with what is left ------------------------
LOOKS = N(hip=(-.030, .020, -.052), lean=(10, 26, 3), sp=(2, 12, 0), ch=(-2, 14, 4), nk=(8, 14, 0), hd=(20, 26, 8), tank=(22, 62, 0), tkat=(.03, -.02, .04), L=arm('wide', (.350, -.050, .700), (.55, .30, .55), (-.1, -.9, .2), (1, .4, -.3), .15), l=small((.215, .020, .560), (.5, .6, -.6), (-.4, .1, -.8), c=.35))
add('IdleFidget', 220, [(0, G), (16, key(LOOKS, tank=(14, 30, 0), hd=(6, 0, 2)), 'io'), (26, LOOKS, 'out'), (92, key(LOOKS, hip=(-.034, .018, -.056)), 'lin'), (100, N(hip=(-.010, .024, -.050), lean=(12, 8, 0), nk=(-2, 0, 0), hd=(4, -14, 0), tank=(4, 40, 0)), 'io'), (112, N(hip=(0, .026, -.048), nk=(-3, -4, 0), tank=(-14, -16, 0)), 'io'), (132, G, 'io'), (220, G)],
    live=lambda f, k: (more(k, Lsc=.5 * (bump(f, 46, 49, 53) + bump(f, 56, 59, 63)), Ls=(.014 * (bump(f, 46, 49, 53) + bump(f, 56, 59, 63)), .030 * (bump(f, 46, 49, 53) + bump(f, 56, 59, 63)), 0), glass=0, ch=(-4 * bump(f, 140, 168, 184), 0, 0), puff=.9 * bump(f, 140, 168, 188), nk=(4 * bump(f, 140, 168, 184), 0, 0)),
                       more(k, tank=(4 * sin(f * .5) * bump(f, 26, 30, 44), 0, 0))))

# --- keeping out of trouble ----------------------------------------------------------------------------------------------------------------------------------
# both forearms crossed, the wings folded round outside them; one eye on you over the top
SH = N(hip=(0, .050, -.104), lean=(20, 0, 0), sp=(8, 0, 0), ch=(9, 0, 0), nk=(-12, 0, 0), hd=(2, -10, 0), L=arm('cross', (.010, -.225, .740), (-.62, -.12, .78), (-.30, .90, .20), (1, -.05, -.5), .2), R=arm('cross', (.030, -.250, .690), (-.68, -.12, .70), (-.30, .90, .20), (1, -.05, -.5), .2),
       l=small((.070, -.190, .600), (-.7, -.4, .5), c=.5), r=small((.080, -.190, .570), (-.7, -.4, .5), c=.5), tank=(-40, 0, 0), puff=.6, Lwu=(-24, -96, 0), Rwu=(-24, -96, 0), Lwl=(-14, -88, 0), Rwl=(-14, -88, 0))
add('ShieldOn', 6, [(0, key(SH, hip=(0, .038, -.074), lean=(16, 0, 0), Lwu=(-10, -40, 0), Rwu=(-10, -40, 0), Lwl=(-6, -36, 0), Rwl=(-6, -36, 0))), (4, key(SH, hip=(0, .054, -.116)), 'out'), (6, SH)])
add('Shield', 72, [(0, SH)], loop=True, live=soft(72, 1.6))
add('ShieldOff', 11, [(0, key(SH, Lwu=(-10, -50, 0), Rwu=(-10, -50, 0), Lwl=(-6, -46, 0), Rwl=(-6, -46, 0))), (5, N(hip=(0, .026, -.044), lean=(8, 0, 0), ch=(-3, 0, 0), L=arm('wide', (.370, -.110, .600), (.6, -.5, -.7), (-.5, -.7, 0), (1, .5, .2), -.2), R=arm('wide', (.360, -.130, .595), (.5, -.5, -.7), (-.5, -.7, 0), (1, .5, .2), -.2)), 'out'), (11, G, 'io')])
add('ShieldHit', 14, [(0, key(SH, hip=(0, .110, -.124), lean=(8, 4, 3), hd=(8, -10, 4), ra=(.170, .070, .092), rf=(14, 24, 0), rt=-12)), (3, key(SH, hip=(0, .126, -.132), lean=(5, 5, 4), hd=(4, -10, 4), ra=(.170, .070, .092), rf=(14, 24, 0), rt=-12), 'out'), (14, SH, 'io')])
LIMP = N(piv=(0, 0, .46), headw=0, hip=(0, 0, .010), lean=(-8, 0, 0), sp=(-8, 4, 0), ch=(-8, 6, 0), nk=(-8, 0, 0), hd=(-12, 8, 4), la=(.140, -.090, .250), lf=(30, 14, 0), ra=(.130, .070, .170), rf=(46, 12, 0), lw=1, rw=1, lk=(.6, -1, .1), rk=(.6, -1, .1), L=flung(.350, -.170, .780, (.55, -.70, .35)), R=flung(.355, .010, .720, (.80, -.15, .25)),
         l=small((.215, -.120, .660), (.6, -.7, .3), c=-.2), r=small((.210, -.060, .640), (.8, -.3, .2), c=-.2), tank=(-30, 0, 0), md=22, jaw=8, puff=.8, ear=(24, 14), **wings(-10, -30))
add('ShieldBreak', 40, [(0, key(LIMP, lw=0, rw=0, la=(.160, -.060, .100), ra=(.150, .060, .110), lf=(20, 14, 0), rf=(30, 14, 0), lean=(-18, 0, 0), hd=(-30, 0, 6))), (6, key(LIMP, lean=(-26, 0, 0), sp=(-14, 0, 0), ch=(-14, 0, 0), hd=(-34, 0, 8)), 'out'), (18, key(LIMP, lean=(-6, 0, 0), hd=(-10, 0, -6))), (28, key(LIMP, lw=0, rw=0, la=G['la'], ra=G['ra'], lf=G['lf'], rf=G['rf'], lean=(16, 0, 0), hip=(0, .040, -.060), hd=(10, 0, 0)), 'in'),
                        (40, N(hip=(0, .050, -.130), lean=(26, 0, 5), nk=(8, 0, 0), hd=(26, 0, 10), headw=.3, tank=(-20, 0, 0), jaw=8, **wings(-26, 20)), 'out')], air=True)
# on her feet and not at home: she turns about the needle, which is all that holds her up; the small hands look for the mask
SWAY = N(hip=(0, .070, -.110), lean=(14, 0, 0), sp=(12, 0, 0), ch=(12, 0, 0), nk=(10, 0, 0), hd=(20, -4, 0), headw=.35, la=(.200, -.060, .086), ra=(.200, -.020, .086), lf=(0, 30, 0), rf=(0, 34, 0), L=arm('hang', (.300, -.180, .470), (.15, -.3, -1), (-.8, -.4, 0), (1, .5, .3), .1), R=arm('hang', (.300, -.150, .460), (.15, -.3, -1), (-.8, -.4, 0), (1, .5, .3), .1),
         l=small((.090, -.170, .760), (-.3, -.5, .8), (-.9, .1, -.2), c=.1), r=small((.085, -.170, .740), (-.3, -.5, .8), (-.9, .1, -.2), c=.1), tank=(-52, 0, 0), jaw=7, ear=(-10, 12), **wings(-34, 14))


def dizzy(f, k):
    c = TAU * f / 112
    more(k, hip=(.040 * sin(c), .022 * cos(c), -.008 * cos(2 * c)), lean=(5 * cos(c), 0, 9 * sin(c)), ch=(3 * cos(c - .5), 0, 6 * sin(c - .5)), hd=(9 * cos(c - 1.1), 8 * sin(c - .9), 12 * sin(c - 1.1)), tank=(5 * cos(c - 1.6), -12 * sin(c - .8), 0), ear=(12 * sin(3 * c), 0))
    for U, d in (('L', 0), ('R', .7)):
        more(k, **{U + 'at': (.020 * sin(c - .9 - d), .020 * cos(c - .9 - d), 0), U + 'sc': .25 * (1 + sin(5 * c + d)), U + 'wu': (6 * sin(4 * c + d), 0, 0)})


add('Dizzy', 112, [(0, SWAY)], loop=True, live=dizzy)
OPENS = N(hip=(0, -.030, -.070), lean=(12, -14, 0), sp=(2, -10, 0), ch=(-8, -12, 0), nk=(0, 24, 0), hd=(2, -8, 0), la=(.180, -.120, .086), ra=(.180, .060, .096), rf=(12, 26, 0), rt=-10, L=arm('wide', (.375, -.070, .800), (.70, -.45, .55), (.20, .85, .40), (.8, .4, -.6), -.3), R=arm('wide', (.372, .020, .760), (.85, .10, .45), (.10, .85, .40), (.8, .4, -.6), -.3), md=24, puff=1, tank=(10, 0, 0), **wings(26, 20))
add('Parry', 20, [(0, key(SH, hip=(0, .040, -.100))), (3, OPENS, 'in'), (7, key(OPENS, hip=(0, -.036, -.076)), 'out'), (12, key(OPENS, hip=(0, -.026, -.070), md=6)), (20, G, 'io')])
# not a step, not a hop: the feet stay where they are and the rest of her is somewhere else
SLIP = N(hip=(.075, .060, -.140), lean=(-22, 34, -26), sp=(-8, 14, -8), ch=(-6, 16, -8), nk=(12, -40, 22), hd=(0, -12, 6), L=arm('wide', (.340, .040, .600), (.7, .5, -.5), (-.2, -.9, 0), (1, .5, .2), -.2), R=arm('cross', (.080, -.190, .700), (-.6, -.3, .7), (-.3, .9, .2), (1, -.1, -.4), .2), lk=(1, -.7, 0), rk=(.9, -.8, 0), tank=(36, 30, 0), puff=.4, **wings(-20, 40))
add('SpotDodge', 26, [(0, N(hip=(.030, .044, -.094), lean=(-4, 14, -10), nk=(4, -14, 8))), (4, SLIP, 'out'), (15, key(SLIP, hip=(.082, .066, -.146), lean=(-24, 36, -27)), 'lin'), (20, N(hip=(.010, .040, -.090), lean=(17, -8, 0), nk=(-8, 6, 0), tank=(-10, -20, 0)), 'io'), (26, G, 'io')], live=lambda f, k: buzz(k, f, 16 * bump(f, 1, 6, 20), 26, 3))

# --- being hit -----------------------------------------------------------------------------------------------------------------------------------------------
BACKFOOT = dict(la=(.170, -.040, .090), lf=(-8, 16, 0), ra=(.175, .130, .100), rf=(18, 30, 0), rt=-16)


def struck(name, n, a, b, c, live=None):
    """Thrown (a), as far as it goes (b), and caught (c): her eyes are back on you by then, the rest is not."""
    add(name, n, [(0, a), (3, b, 'out'), (round(.42 * n), c, 'io'), (round(.72 * n), key(c, hip=.4 * c['hip'] + .6 * G['hip'], lean=.4 * c['lean'] + .6 * G['lean'], sp=.4 * c['sp'] + .6 * G['sp'], ch=.4 * c['ch'] + .6 * G['ch'], nk=.4 * c['nk'] + .6 * G['nk'], tank=(14, 0, 0)), 'io'), (n, G, 'io')], live=live)


HA = N(hip=(0, .080, -.050), lean=(-14, 14, 4), sp=(-8, 8, 2), ch=(-10, 10, 3), nk=(-6, 6, 4), hd=(-22, 22, 14), jaw=8, md=16, puff=.6, **BACKFOOT, L=flung(.375, -.190, .690, (.50, -.80, .10)), R=flung(.360, .060, .640, (.85, .10, -.2)), l=small((.225, -.130, .640), (.6, -.7, .2), c=-.2), r=small((.205, -.080, .600), (.8, -.3, 0), c=-.2), tank=(20, 0, 0), ear=(24, 10), **wings(30, -30))
HB = key(HA, hip=(0, .110, -.066), lean=(-20, 18, 6), hd=(-30, 28, 18), tank=(34, 0, 0))
HC = N(hip=(0, .100, -.110), lean=(26, 8, 0), sp=(8, 4, 0), ch=(6, 4, 0), nk=(-16, -10, 0), hd=(3, -14, 0), **BACKFOOT, tank=(-24, 0, 0), L=arm('hang', (.330, -.150, .520), (.35, -.5, -1), (-.7, -.6, 0), (1, .5, .25), -.15), R=arm('hang', (.320, -.110, .500), (.3, -.4, -1), (-.7, -.6, 0), (1, .5, .25), -.15), puff=.5)
struck('Hit', 22, HA, HB, HC)
struck('HitFront', 23, key(HA, lean=(-14, -14, -4), sp=(-8, -8, -2), ch=(-10, -10, -3), nk=(-6, -6, -4), hd=(-20, -30, -16)), key(HB, lean=(-20, -18, -6), sp=(-8, -8, -2), ch=(-10, -10, -3), nk=(-6, -6, -4), hd=(-28, -36, -20)), key(HC, lean=(26, -8, 0)))
BEHIND = N(hip=(0, -.080, -.060), lean=(30, 0, 0), sp=(-10, 0, 0), ch=(-18, 0, 0), nk=(-24, 0, 0), hd=(-30, -6, 8), jaw=8, md=16, la=(.175, -.150, .088), lf=(0, 14, 0), ra=(.170, .080, .112), rf=(30, 24, 0), rt=-26, L=flung(.365, .100, .620, (.7, .6, -.2)), R=flung(.360, .120, .600, (.75, .55, -.3)), tank=(-60, 0, 0), puff=.6, ear=(-20, 10), **wings(-20, 40))
struck('HitBack', 23, key(BEHIND, hip=(0, -.060, -.050)), key(BEHIND, hip=(0, -.100, -.070), hd=(-36, -6, 10)), key(HC, hip=(0, -.050, -.120), lean=(34, 0, 0), la=(.175, -.150, .088), lf=(0, 14, 0), ra=(.170, .060, .100), nk=(-24, -6, 0)))
DOWNON = N(hip=(0, .060, -.170), lean=(40, 0, 4), sp=(16, 0, 0), ch=(14, 0, 0), nk=(14, 0, 0), hd=(42, 0, 8), jaw=5, L=flung(.360, -.060, .470, (.7, -.3, -.7)), R=flung(.355, -.040, .460, (.7, -.3, -.7)), lk=(.9, -.8, 0), rk=(.9, -.8, 0), tank=(30, 0, 0), ear=(-26, 16), **wings(50, -10))
struck('HitAbove', 23, DOWNON, key(DOWNON, hip=(0, .066, -.196), tank=(46, 0, 0)), key(HC, hip=(0, .050, -.140), lean=(32, 0, 0), la=G['la'], ra=G['ra'], lf=G['lf'], rf=G['rf'], rt=0, nk=(-22, -6, 0)))
LIFTED = N(hip=(0, .040, .030), lean=(-8, 0, -4), sp=(-14, 0, 0), ch=(-18, 0, 0), nk=(-14, 0, 0), hd=(-46, 8, -8), jaw=10, md=20, la=(.150, .010, .130), lf=(44, 14, 0), lt=-30, ra=(.145, -.030, .126), rf=(42, 18, 0), rt=-30, L=flung(.360, -.110, .780, (.6, -.5, .6)), R=flung(.355, -.060, .760, (.65, -.4, .6)), tank=(-56, 0, 0), puff=.8, ear=(26, 10), **wings(-30, -10))
struck('HitBelow', 23, LIFTED, key(LIFTED, hip=(0, .050, .046), hd=(-54, 8, -10)), key(HC, hip=(0, .070, -.110), la=G['la'], ra=G['ra'], lf=G['lf'], rf=G['rf'], rt=0))
BLOWN = pose(LIMP, lean=(-12, 14, 6), hd=(-22, 20, 12))
add('HitAir', 24, [(0, BLOWN), (4, key(BLOWN, lean=(-22, 18, 9), hd=(-32, 26, 16)), 'out'), (12, pose(AIR, headw=1, lean=(26, 0, 0), nk=(-16, -6, 0), hd=(4, -12, 0), tank=(-20, 0, 0)), 'io'), (24, AIR, 'io')], air=True)
# harder: the back boot catches her, and a claw goes to the floor
HH = key(HB, hip=(0, .130, -.080), lean=(-28, 20, 8), sp=(-14, 10, 2), ch=(-14, 12, 3), hd=(-40, 30, 20), md=26, jaw=12, ra=(.185, .200, .110), rf=(30, 34, 0), rt=-28)
CATCH = N(hip=(0, .130, -.210), lean=(44, 18, 6), sp=(10, 8, 0), ch=(8, 10, 0), nk=(-26, -26, 0), hd=(6, -14, 0), la=(.185, -.080, .086), lf=(0, 18, 0), ra=(.185, .210, .110), rf=(30, 34, 0), rt=-28, lk=(.8, -.9, .1), rk=(.9, -.7, 0), R=claw(.300, -.170), L=arm('wide', (.350, -.020, .640), (.8, .1, -.5), (-.2, -.9, 0), (1, .5, .2), -.2), tank=(-44, 0, 0), puff=1, md=14, **wings(34, 0))
struck('HitHeavy', 30, key(HH, hip=(0, .100, -.064)), HH, CATCH)
struck('HitStagger', 36, key(HH, hip=(0, .100, -.064), hd=(-30, -30, -14), lean=(-24, -20, -8), sp=(-14, -10, 0), ch=(-14, -12, 0)), key(HH, hip=(0, .140, -.090), hd=(-38, -34, -18), lean=(-30, -22, -10), sp=(-14, -10, 0), ch=(-14, -12, 0)), key(CATCH, hip=(0, .140, -.230)))
wave = lambda n, a: lambda f, k: more(k, Lat=(0, a * sin(TAU * f / n), a * sin(TAU * f / n + 1)), Rat=(0, a * sin(TAU * f / n + 2), a * cos(TAU * f / n)), la=(0, a * sin(TAU * f / n), 0), ra=(0, a * sin(TAU * f / n + 2.4), 0), tank=(10 * sin(TAU * f / n + 1), 8 * cos(TAU * f / n), 0), hd=(4 * sin(TAU * f / n - .6), 0, 3 * cos(TAU * f / n)))
add('Launch', 40, [(0, key(LIMP, turn=(-56, 0, 0)))], loop=True, air=True, live=wave(20, .026))
add('Tumble', 44, [(0, key(LIMP, lean=(12, 0, 0), sp=(10, 4, 0), ch=(10, 6, 0), hd=(16, 8, 4), la=(.130, -.150, .300), ra=(.120, -.090, .260)))], loop=True, air=True, live=lambda f, k: (wave(22, .024)(f, k), more(k, turn=(-60 - 360 * f / 44, 0, 8 * sin(TAU * f / 44)))))
add('Thrown', 30, [(0, key(LIMP, turn=(-24, 0, 0))), (9, key(LIMP, turn=(-62, 0, 8)), 'out'), (30, key(LIMP, turn=(-80, 0, -4), la=(.140, -.140, .280)), 'out')], air=True, live=lambda f, k: wave(20, .016)(f, k))
# held up by the throat: she does not kick. She works at the hand, one claw at a time, and looks at whose it is
HELD_ = pose(AIR, hip=(0, .020, .010), lean=(-6, 0, 0), sp=(-4, 0, 0), ch=(-6, 0, 0), nk=(-6, 0, 0), hd=(8, -4, 0), la=(.120, -.010, .150), ra=(.115, .040, .130), lf=(44, 12, 0), rf=(50, 12, 0), lw=0, rw=0, lt=10, rt=10, lk=(.5, -1, 0), rk=(.5, -1, 0), L=arm('head', (.110, -.180, .720), (-.40, -.55, .60), (-.75, .1, -.4), (1, .3, -.3), .35), R=arm('head', (.115, -.190, .690), (-.40, -.55, .60), (-.75, .1, -.4), (1, .3, -.3), .35),
             l=small((.150, -.160, .600), (.1, -1, .2), c=.2), r=small((.145, -.160, .580), (.1, -1, .2), c=.2), tank=(-46, 0, 0), ear=(10, 8), puff=.8, **wings(-20, 10))
add('Captured', 60, [(0, HELD_)], loop=True, air=True, live=lambda f, k: (more(k, lean=(0, 5 * sin(TAU * f / 60), 3 * sin(TAU * f / 60)), hd=(0, -4 * sin(TAU * f / 60), 0), la=(0, .014 * sin(TAU * f / 60), 0), ra=(0, .014 * sin(TAU * f / 60 - 1), 0), tank=(6 * sin(TAU * f / 30), 0, 0), Lsc=.4 * bump(f, 10, 13, 18), Rsc=.4 * bump(f, 40, 43, 48)),
    digits(k, 'L', [24 * bump(f, 4, 8, 14), 24 * bump(f, 12, 16, 22), 0]), digits(k, 'R', [24 * bump(f, 32, 36, 42), 24 * bump(f, 40, 44, 50), 0]), buzz(k, f, 9 * bump(f, 20, 28, 40), 60, 4)))
add('CapturedHit', 10, [(0, key(HELD_, hip=(0, .070, .010), lean=(10, 0, 0), sp=(20, 0, 0), ch=(14, 0, 0), hd=(20, -4, 8), jaw=10, md=14, la=(.130, -.110, .190), ra=(.125, -.070, .170))), (3, key(HELD_, hip=(0, .080, .014), lean=(14, 0, 0), sp=(22, 0, 0), ch=(14, 0, 0), hd=(24, -4, 10), jaw=10, md=14, la=(.130, -.130, .200), ra=(.125, -.090, .180)), 'out'), (10, HELD_, 'io')], air=True)
add('Stuck', 50, [(0, N(hip=(0, .010, -.010), lean=(10, 0, 0), sp=(4, 0, 0), hd=(10, -8, 0), la=(.110, 0, .120), ra=(.110, .020, .120), lf=(20, 8, 0), rf=(20, 8, 0), L=arm('wide', (.360, -.060, .600), (.8, -.4, -.5), (-.1, -.5, -.9), (1, .4, .1), -.1), R=arm('wide', (.355, -.040, .590), (.8, -.4, -.5), (-.1, -.5, -.9), (1, .4, .1), -.1), tank=(26, 0, 0), puff=.6))], loop=True, air=True,
    live=lambda f, k: (more(k, lean=(0, 13 * sin(TAU * f / 25), 3 * sin(TAU * f / 50)), nk=(0, -11 * sin(TAU * f / 25), 0), tank=(0, 14 * sin(TAU * f / 25 - 1), 0)), buzz(k, f, 24, 50, 5)))

# --- on the floor, and off it --------------------------------------------------------------------------------------------------------------------------------
add('LieDown', 26, [(0, key(LAID, turn=(-54, 0, 0), off=(0, 0, -.130), la=(.150, -.210, .400), ra=(.140, -.180, .360), hd=(-10, 0, 0))), (4, key(LAID, turn=(-92, 0, 0), la=(.150, -.240, .420), ra=(.140, -.200, .380), hd=(-14, 0, 6), tank=(56, 0, 0), jaw=8), 'in'), (11, key(LAID, turn=(-80, 0, 5), off=(0, 0, -.200), hd=(14, 0, 0), tank=(30, 0, 0)), 'out'), (17, key(LAID, tank=(52, 0, 0)), 'in'), (26, LAID, 'out')], settle_feet=False)
# from her back: she does not sit up. The barrel straightens under her and stands her up like a folding rule
PROP = key(LAID, turn=(-46, 0, 0), off=(0, .030, -.150), la=(.165, -.110, .150), ra=(.155, -.060, .150), lf=(-10, 14, 0), rf=(-4, 16, 0), tank=(-4, 0, 0), tkat=(0, 0, -.02), hd=(20, -8, 0), nk=(4, 0, 0), L=arm('wide', (.340, .010, .640), (.7, .3, -.7), (-.2, -.9, 0), (1, .5, .2), -.1), R=arm('wide', (.340, .020, .630), (.7, .3, -.7), (-.2, -.9, 0), (1, .5, .2), -.1))
add('GetUp', 30, [(0, LAID), (5, key(LAID, tank=(58, 0, 0), la=(.150, -.200, .380), ra=(.140, -.180, .350), hd=(14, -8, 0)), 'out'), (12, PROP, 'in'), (19, key(UPAGAIN, piv=(0, 0, .42)), 'io'), (24, N(hip=(0, .020, -.030), lean=(9, 0, 0), puff=.5, tank=(-30, 0, 0), piv=(0, 0, .42)), 'out'), (30, key(G, piv=(0, 0, .42)), 'io')], settle_feet=False)
PRESS = N(hip=(0, .100, -.190), lean=(72, 0, 0), sp=(2, 0, 0), ch=(-4, 0, 0), nk=(-40, 0, 0), hd=(4, -8, 0), la=(.180, .200, .110), lf=(30, 24, 0), lt=-26, ra=(.180, .240, .115), rf=(34, 26, 0), rt=-30, lk=(1, -.5, 0), rk=(1, -.5, 0), L=claw(.250, -.260), R=claw(.245, -.280), l=small((.170, -.090, .560), (.4, -.5, -.6), c=.1), r=small((.170, -.090, .560), (.4, -.5, -.6), c=.1), tank=(-50, 0, 0), puff=.8, **wings(30, 0))
add('GetUpDown', 30, [(0, FLAT), (5, key(FLAT, hd=(12, -10, 0), ch=(6, 0, 0), **wings(20, 0)), 'out'), (13, PRESS, 'io'), (20, UPAGAIN, 'in'), (25, N(hip=(0, .020, -.030), lean=(9, 0, 0), puff=.5, tank=(-26, 0, 0)), 'out'), (30, G, 'io')], settle_feet=False)
add('GetUpTrip', 30, [(0, SAT), (6, key(SAT, lean=(2, 0, 0), hip=(0, .110, -.360), la=(.180, -.140, .086), ra=(.185, -.080, .086), lf=(0, 18, 0), rf=(0, 22, 0), tank=(-60, 0, 0)), 'out'), (14, key(LOWDOWN, hip=(0, .070, -.210)), 'in'), (21, UPAGAIN, 'io'), (30, G, 'io')], settle_feet=False)
CAUGHT = key(FOUR, piv=(0, 0, .3))
add('Tech', 26, [(0, key(CAUGHT, turn=(-58, 0, 0), off=(0, 0, .060))), (5, key(CAUGHT, hip=(0, .074, -.224), lean=(56, 0, 0), tank=(-60, 0, 0), puff=1), 'in'), (11, key(CAUGHT, hip=(0, .070, -.214))), (18, key(UPAGAIN, piv=(0, 0, .3)), 'io'), (26, key(G, piv=(0, 0, .3)), 'io')], settle_feet=False)
flutter = lambda n: lambda f, k: buzz(k, f, 18 * bump(f, 3, 9, .8 * n), n, 3)
for name, way, down in (('TechRoll', GLIDE, (82, -.040)), ('TechRollBack', BACKGLIDE, (-59, .050))):
    add(name, 40, [(0, key(way, piv=(0, 0, .3), turn=(-40 if down[0] > 0 else -14, 0, 0), off=(0, 0, .050))), (6, key(way, piv=(0, 0, .3)), 'out'), (24, key(way, piv=(0, 0, .3), hip=(0, down[1], -.278), lean=(down[0], 0, 0)), 'lin'), (32, key(UPAGAIN, piv=(0, 0, .3)), 'io'), (40, key(G, piv=(0, 0, .3)), 'io')], settle_feet=False, live=flutter(40))


# --- the ledge. Told where she will stand (rest.py); the game carries her up in `rise` frames, so the clip takes that off again ------------------------------
def rides(rise):
    def live(f, k):
        if not os.environ.get('SEEN'):
            t = min(1.0, f / rise)
            k['off'] = k['off'] - A(0, (EDGE + ROOM) * (1 - t), -UP_ * (1 - min(1.0, 1.3 * t)))
    return live


still = lambda f, k: rides(1e9)(0, k)
add('LedgeCatch', 12, [(0, key(HANGS, hip=(0, ROOM + .180, -.930), lean=(-20, 0, 0), la=(.115, -.130, .220), ra=(.110, -.170, .280), hd=(-26, -8, 0), tank=(-34, 0, 0), **wings(40, -10))), (4, key(HANGS, hip=(0, ROOM + .120, -.985), lean=(10, 0, 0), la=(.110, .110, .110), ra=(.105, .060, .150), tank=(38, 0, 0)), 'out'), (8, key(HANGS, hip=(0, ROOM + .140, -.935), lean=(-8, 0, 0), tank=(-6, 0, 0))), (12, HANGS, 'io')], air=True, live=still)
HAUL = key(HANGS, hip=(0, ROOM + .110, -.640), lean=(16, 0, 0), sp=(8, 0, 0), nk=(-14, 0, 0), hd=(-2, -8, 0), la=(.140, -.060, .260), ra=(.120, .020, .150), tank=(26, 0, 0), puff=.8, **wings(50, 0))
OVER_ = pose(VAULT, gun=0, R=claw(.235, ROOM - .360), L=claw(.235, ROOM - .330))
add('LedgeGetup', 33, [(0, HANGS), (4, key(HANGS, hip=(0, ROOM + .140, -.975), tank=(-10, 0, 0), **wings(40, 0)), 'out'), (10, HAUL, 'in'), (16, OVER_, 'lin'), (21, key(FOUR, hip=(0, .066, -.200)), 'in'), (27, UPAGAIN, 'io'), (33, G, 'io')], air=True, live=rides(18))
add('LedgeRoll', 49, [(0, HANGS), (3, key(HANGS, hip=(0, ROOM + .140, -.970), **wings(40, 0)), 'out'), (8, HAUL, 'in'), (13, key(OVER_, hip=(0, ROOM - .200, -.190), lean=(70, 0, 0)), 'lin'), (18, GLIDE, 'out'), (32, key(GLIDE, hip=(0, -.040, -.280), lean=(82, 0, 0)), 'lin'), (40, UPAGAIN, 'io'), (49, G, 'io')], air=True, live=lambda f, k: (buzz(k, f, 18 * bump(f, 10, 16, 40), 49, 3), rides(12)(f, k)))
add('LedgeJump', 10, [(0, HANGS), (4, key(HANGS, hip=(0, ROOM + .135, -.985), la=(.150, .010, .200), ra=(.145, -.030, .220), tank=(-20, 0, 0), **wings(56, -6)), 'out'), (10, pose(UP, hip=(0, ROOM + .080, -.800), **wings(-60, 14)), 'in')], air=True, live=still)
LET = pose(FALL, lean=(-28, 0, -8), hd=(-20, 0, 10), jaw=8, L=flung(.340, -.200, .860, (.4, -.5, .8)), R=flung(.335, -.180, .840, (.45, -.45, .8)), **wings(40, -20))
add('LedgeTrumped', 30, [(0, key(HANGS, off=(0, -(EDGE + ROOM), UP_))), (6, key(LET, off=(0, .05, .05)), 'out'), (18, key(FALL, lean=(20, 0, 5))), (30, FALL, 'io')], air=True)

# --- back in, and a hand for whoever won -------------------------------------------------------------------------------------------------------------------
# she is let down with her arms folded and goes through her own list: wings, claws, gun. None of it is for you
CROSSED = dict(L=arm('cross', (.010, -.205, .660), (-.95, .10, .10), (-.10, .90, .30), (1, -.35, -.5), .35), R=arm('cross', (.010, -.170, .630), (-.95, .20, -.05), (-.10, .90, .30), (1, -.35, -.5), .35))
WAITS = N(hip=(0, .020, -.030), lean=(6, 0, 0), sp=(2, 0, 0), ch=(-2, 0, 0), nk=(0, -6, 0), hd=(8, -12, 0), tank=(-2, 0, 0), **CROSSED)
add('Respawn', 120, [(0, WAITS)], loop=True, live=lambda f, k: (soft(120, 3)(f, k), more(k, Rsc=.5 * (bump(f, 70, 73, 77) + bump(f, 80, 83, 87)), hd=(0, 0, -9 * (ease(f, 30, 34) - ease(f, 62, 66)))), buzz(k, f, 14 * bump(f, 90, 96, 112), 120, 4)))
# beaten: only the small hands clap, slowly, and the big ones stay where they were
PALMS = N(hip=(0, .026, -.040), lean=(9, 0, 0), sp=(3, 0, 0), nk=(-2, -6, 0), hd=(5, -14, 0), l=small((.060, -.205, .640), (-.10, -1, .35), (-1, .05, 0), (1, .5, .1), .05), r=small((.060, -.205, .640), (-.10, -1, .35), (-1, .05, 0), (1, .5, .1), .05))
add('Clap', 88, [(0, PALMS)], loop=True, live=lambda f, k: (soft(88, 1.6)(f, k), [more(k, **{U + 's': (.060 * (1 - bump(f % 44, 6, 12, 17) - .0), 0, .010 * (1 - bump(f % 44, 6, 12, 17)))}) for U in 'LR']))

# won: up out of the small hands in one claw (her left: the gun stands over the other shoulder), straight to where everyone can see it, and there it stays. She is
# looking at you, not at it. (Keyed on her right and turned round)
grips = lambda xyz, f=(-.30, -.92, .10): arm('wide', xyz, f, (-.92, .30, 0), (1, .35, -.3), .55)
BELLY = N(hip=(0, .030, -.066), lean=(15, 0, 0), sp=(5, 0, 0), ch=(4, 0, 0), nk=(-2, 0, 0), hd=(20, 0, 0), tank=(-14, 0, 0), R=grips((.060, -.250, .555)), l=small((.045, -.235, .500), (-.35, -.9, .1), (-1, -.2, 0), c=.4), r=small((.050, -.235, .500), (-.35, -.9, .1), (-1, -.2, 0), c=.4))
ALOFT = N(hip=(-.014, .010, -.026), lean=(0, 12, -4), sp=(-3, 6, 0), ch=(-7, 9, 3), nk=(4, -14, 0), hd=(8, -16, -4), tank=(6, -10, 0), puff=.5, R=grips((.352, -.110, .815), (.10, -.95, .30)), L=arm('wide', (.300, -.040, .490), (.25, -.35, -.95), (-.85, .10, -.25), (1, .5, .2), .05), **wings(26, 8))
add('Trophy', 70, [(f, flip(k), *e) for f, k, *e in [(0, BELLY), (18, key(BELLY, hip=(0, .044, -.128), lean=(24, 6, 0), hd=(16, -6, 0), tank=(-34, 0, 0), R=grips((.075, -.240, .485)), **wings(-22, -10)), 'out'), (30, key(ALOFT, hip=(-.010, .006, .004), lean=(-6, 16, -5), hd=(2, -16, -4), tank=(34, -20, 0), R=grips((.330, -.080, .870), (.16, -.90, .42)), **wings(60, 26)), 'in'),
                   (42, key(ALOFT, hip=(-.016, .014, -.040), lean=(3, 10, -3), tank=(-10, -6, 0), R=grips((.356, -.120, .795), (.08, -.98, .20))), 'io'), (56, ALOFT, 'io'), (70, ALOFT)]])
add('TrophyHold', 120, [(0, flip(ALOFT))], loop=True, live=lambda f, k: (soft(120, 3.2)(f, k), more(k, hd=(0, 10 * sin(TAU * f / 120), 0), Ls=(0, 0, .008 * sin(TAU * f / 120 - .5)))))

STATES_ = dict(idleFidget='IdleFidget', dash='Run', initialDash='InitialDash', dashTurn='DashTurn', skid='Skid', runTurn='RunTurn', turn='Turn', crouchDown='CrouchDown', crouchUp='CrouchUp', landFallSpecial='LandHard', shieldOn='ShieldOn', shield='Shield', shieldOff='ShieldOff', shieldHit='ShieldHit', shieldBreak='ShieldBreak',
               dizzy='Dizzy', parry='Parry', spotDodge='SpotDodge', hit='Hit', hitHeavy='HitHeavy', hitFront='HitFront', hitBack='HitBack', hitAbove='HitAbove', hitBelow='HitBelow', hitAir='HitAir', hitStagger='HitStagger', launch='Launch', tumble='Tumble', thrown='Thrown', captured='Captured', capturedHit='CapturedHit', stuck='Stuck',
               lieDown='LieDown', getUp='GetUp', getUpDown='GetUpDown', getUpTrip='GetUpTrip', tech='Tech', techRoll='TechRoll', techRollBack='TechRollBack', ledgeWait='Hang', ledgeCatch='LedgeCatch', ledgeGetup='LedgeGetup', ledgeRoll='LedgeRoll', ledgeJump='LedgeJump', ledgeTrumped='LedgeTrumped', respawn='Respawn', clap='Clap')
