"""Her attacks in the air, and the rest of what she does up there. What each is meant to say: docs/morana-motion.md."""
from basics import *
from clips import CURL, HOVER
from states import AIR, FALL, add, sin

A_ = lambda **k: pose(AIR, **k)
FOLD = dict(la=AIR['la'], ra=AIR['ra'], lf=AIR['lf'], rf=AIR['rf'], lw=1, rw=1)

# --- neutral air: a somersault, the needle out behind her drawing a full circle ----------------------------------------------------------------
BALL = pose(CURL, la=(.080, -.150, .345), ra=(.085, -.090, .300), rf=(44, 6, 0), ch=(22, 12, 6), Rat=(.150, -.150, .560), tank=(-34, 0, 0), sting=.020, md=10, **wings(-60, 30))
turn = lambda d, **k: key(BALL, turn=(d, 0, 0), **k)
mvs('nair', 'Somersault', [(0, A_(lean=(34, 0, 0), sp=(12, 0, 0), ch=(8, 0, 0), tank=(6, 0, 0), turn=(-10, 0, 0), piv=(0, -.02, .72))), (3, turn(12, sting=0), 'out'), (7, turn(80), 'in'), (24, turn(385), 'lin'), (29, key(BALL, turn=(378, 0, 0), lean=(30, 0, 0), sp=(14, 0, 0), ch=(10, 0, 0), sting=.01), 'out'),
                           (35, pose(FALL, turn=(360, 0, 0), piv=(0, -.02, .72), tank=(-50, 0, 0)), 'io'), (42, pose(FALL, turn=(360, 0, 0), piv=(0, -.02, .72)), 'io')], air=True)

# --- forward air: both arms of the side nearest the camera, straight across ----------------------------------------------------------------------
W1 = A_(lean=(14, -20, 0), sp=(4, -16, 0), ch=(2, -18, -4), nk=(-6, 42, 0), hd=(5, -6, 0), R=arm('wide', (.340, .085, .800), (.80, .45, .40), (.35, -.9, -.1), (.5, .8, -.4), -.25), r=small((.235, .040, .690), (.85, .35, .3), (.3, -.9, -.1), (.4, 1, 0), -.1), L=arm('reach', (.240, -.215, .700), (0, -1, -.2), (-.5, .1, -.8), c=0), tank=(10, -12, 0), md=10)
H1 = A_(lean=(24, 22, 0), sp=(5, 16, 0), ch=(3, 18, 4), nk=(-10, -44, 0), hd=(6, -6, 0), R=arm('cross', (.180, -.225, .815), (-.05, -.95, .22), (-.95, .10, -.35), (1, .1, .1), -.22), r=small((.115, -.178, .710), (-.1, -1, .15), (-.9, .1, -.4), (1, .4, .1), -.05), L=arm('wide', (.330, .100, .640), (.6, .6, -.5), (-.3, -.9, .1), c=0), tank=(-6, 14, 0), md=24, puff=.4,
        la=(.130, .080, .200), lf=(56, 10, 0), ra=(.120, -.150, .320), rf=(20, 14, 0))
F1 = key(H1, lean=(24, 30, 0), sp=(5, 22, 0), ch=(3, 26, 6), nk=(-10, -66, 0), Rat=(.010, -.215, .720), Rf=(-.85, -.50, -.10), Rp=(-.5, .85, 0), Rs=(.005, -.165, .650), Rsf=(-.9, -.5, -.1), md=8)
mvs('fair', 'AcrossTheFace', [(0, key(W1, Rat=(.330, .010, .740))), (4, W1, 'out'), (6, key(W1, lean=(14, -23, 0))), (7.6, early(W1, H1, 'hip', 'lean', 'legs', 'nk'), 'in'), (9, H1, 'lin'), (13, F1, 'out'), (18, key(F1, lean=(20, 22, 0), tank=(4, 18, 0)), 'io'), (26, pose(FALL, lean=(12, 6, 0)), 'io'), (34, FALL, 'io')], air=True, facing=True)

# --- back air: the barrel swings up and stabs behind her ------------------------------------------------------------------------------------------
W2 = A_(lean=(-4, 0, 0), sp=(10, -8, 0), ch=(8, -10, 0), nk=(-6, -6, 0), hd=(4, -40, 0), tank=(66, 0, 0), tkat=(0, -.03, -.05), md=6, la=(.13, -.13, .30), ra=(.12, -.18, .33))
H2 = A_(hip=(0, -.040, .030), lean=(44, 0, 0), sp=(4, -14, 0), ch=(0, -18, 0), nk=(-26, -10, 0), hd=(2, -74, 0), tank=(-2, 0, 0), tkat=(0, .105, .010), sting=.020, md=24, puff=.5, la=(.110, -.080, .240), lf=(30, 10, 0), ra=(.105, -.150, .300), rf=(20, 10, 0),
        L=arm('hang', (.300, -.200, .690), (.3, -.9, -.2), (-.7, -.1, -.6), c=-.1), R=arm('wide', (.340, -.020, .700), (.7, -.4, -.4), (-.4, -.7, -.5), c=-.2), **wings(-34, 14))
mvs('bair', 'NeedleBack', [(0, key(W2, tank=(46, 0, 0), tkat=(0, -.01, -.02))), (4, W2, 'out'), (6.5, key(W2, tank=(72, 0, 0), lean=(-6, 0, 0)), 'io'), (8.6, early(key(W2, tank=(26, 0, 0), tkat=(0, .02, -.02)), H2, 'hip', 'lean', 'nk', 'hd'), 'in'), (10, H2, 'lin'), (13, key(H2, tkat=(0, .115, .014)), 'out'), (17, key(H2, tkat=(0, .02, 0), tank=(-20, 0, 0), sting=.01, md=0), 'io'), (24, pose(FALL, lean=(18, 0, 0), hd=(12, -30, 0), tank=(14, 0, 0)), 'io'), (36, FALL, 'io')], air=True, facing=True)

# --- up air: claw over claw, three times each -------------------------------------------------------------------------------------------------------
BLOWS = (7, 10, 13, 16, 19, 23)
UPW = A_(hip=(0, 0, .010), lean=(16, 0, 0), sp=(6, 0, 0), ch=(4, 0, 0), nk=(-20, 0, 0), hd=(-16, -8, 0), L=arm('guard', (.215, -.170, .790), (-.1, -.4, 1), (-.2, -1, -.3), (1, .4, -.4), 0), R=arm('guard', (.205, -.180, .780), (-.1, -.4, 1), (-.2, -1, -.3), (1, .4, -.4), 0), tank=(20, 0, 0))
UPH = A_(hip=(0, 0, .040), lean=(4, 0, 0), sp=(-3, 0, 0), ch=(-5, 0, 0), nk=(-4, 0, 0), hd=(-32, -8, 0), L=arm('up', (.200, -.080, .985), (-.10, -.12, 1), (0, -1, 0), (1, .3, -.1), -.1), R=arm('up', (.200, -.080, .985), (-.10, -.12, 1), (0, -1, 0), (1, .3, -.1), -.1), la=(.110, .040, .190), lf=(58, 8, 0), ra=(.105, -.010, .230), rf=(52, 8, 0), tank=(6, 0, 0), md=14, puff=.3, **wings(-10, 10))
LOWH = ((.225, -.120, .800), (-.05, -.6, .8), (-.2, -.9, -.4))


def climb(f, k):
    """Each arm in turn shoots up past the other, which rakes down as it goes; her shoulders see-saw under them. The last one is the long one."""
    r_, l_ = (max(bump(f, b - 3, b, b + 3.4) for b in BLOWS[i::2]) for i in (0, 1))
    if not 4 <= f <= 30:
        return
    on = ease(f, 4, 6) * (1 - ease(f, 26, 30))
    for U, u, s in (('R', r_, -1), ('L', l_, 1)):
        big = .035 if U == 'L' and f > 20 else 0
        reach = A(.165, -.050, 1.005 + big)
        want = A(*LOWH[0]) + (reach - A(*LOWH[0])) * u + A(.05, -.05, 0) * np.sin(np.pi * u)
        k[U + 'at'] = k[U + 'at'] * (1 - on) + want * on
        for q, i, top in (('f', 1, A(-.1, -.15, 1)), ('p', 2, A(0, -1, .1))):
            k[U + q] = k[U + q] * (1 - on) + (A(*LOWH[i]) * (1 - u) + top * u) * on
        k[U + 'c'] = -.2 * u + .25 * (1 - u)
        more(k, ch=(0, 0, 13 * s * -u * on), sp=(0, 9 * s * -u * on, 0), lean=(0, 0, 4 * s * -u * on))
        k[U + 's'] = k[U + 's'] + (A(.150, -.110, .790) - k[U + 's']) * (1 - u) * on * .8
        k[U + 'sf'] = k[U + 'sf'] * (1 - on) + A(.1, -.4, 1) * on


mvs('uair', 'ClawOverClaw', [(0, UPW), (4, key(UPW, hip=(0, 0, .002)), 'out'), (5.7, early(UPW, UPH, 'hip', 'legs', 'lean', 'tank'), 'in'), (7, UPH, 'lin'), (19, UPH, 'lin'), (23, key(UPH, hip=(0, 0, .066), lean=(0, 0, 0), hd=(-36, -8, 0)), 'in'), (27, key(UPH, hip=(0, 0, .050)), 'out'), (35, pose(FALL, hd=(6, -9, 0)), 'io'), (44, FALL, 'io')], live=climb, air=True)

# --- down air: she drops on the needle ----------------------------------------------------------------------------------------------------------------
W3 = A_(hip=(0, .010, .060), lean=(26, 0, 0), sp=(10, 0, 0), ch=(6, 0, 0), nk=(-16, 0, 0), hd=(16, -8, 0), tank=(-44, 0, 0), L=arm('wide', (.330, .040, .860), (.7, -.2, .7), (0, -.9, -.4), (.8, .4, -.6), -.1), R=arm('wide', (.320, .010, .880), (.6, -.3, .75), (0, -.9, -.4), (.8, .4, -.6), -.1), la=(.14, -.12, .34), ra=(.13, -.17, .37), puff=.8, **wings(34, -8))
H3 = A_(hip=(0, .010, -.010), lean=(-8, 0, 0), sp=(12, 0, 0), ch=(12, 0, 0), nk=(4, 0, 0), hd=(24, -8, 0), tank=(52, 0, 0), tkat=(0, -.040, -.090), sting=.020, L=arm('hang', (.330, -.090, .640), (.45, -.35, -.8), (-.7, -.5, .1), (.9, .3, .9), -.15), R=arm('hang', (.300, .060, .610), (.35, .25, -.9), (-.7, .5, 0), (.9, .3, .9), -.1), la=(.190, -.150, .345), lf=(-6, 26, 0), ra=(.185, -.160, .360), rf=(-6, 26, 0), lk=(1, -.8, .5), rk=(1, -.8, .5), md=26, puff=1, ear=(-24, 6), **wings(56, 4))
mvs('dair', 'DrainCover', [(0, key(W3, tank=(-16, 0, 0), hip=(0, .010, .030))), (5, W3, 'out'), (10, key(W3, hip=(0, .012, .074), tank=(-50, 0, 0)), 'io'), (13, early(key(W3, tank=(10, 0, 0)), H3, 'legs', 'lean', 'sp', 'ch'), 'in'), (15, H3, 'in'), (32, key(H3, hip=(0, .010, -.016)), 'lin'), (37, key(H3, tank=(30, 0, 0), tkat=(0, -.01, -.03), sting=0, md=0), 'io'), (46, FALL, 'io')], air=True, live=lambda f, k: more(k, Lwu=(3.5 * sin(f * 1.9), 0, 0), Rwu=(3.5 * sin(f * 1.9 + 1), 0, 0)) if f > 14 else None)

# --- the second jump, the hover, the air dodge ------------------------------------------------------------------------------------------------------------
GATHER = A_(hip=(0, .020, -.030), lean=(34, 0, 0), sp=(12, 0, 0), ch=(10, 0, 0), nk=(-24, 0, 0), hd=(2, -8, 0), tank=(40, 0, 0), la=(.15, -.13, .36), ra=(.14, -.19, .40), **wings(46, -10))
SNAP = A_(hip=(0, -.010, .070), lean=(2, 0, 0), sp=(-8, 0, 0), ch=(-10, 0, 0), nk=(4, 0, 0), hd=(-16, -8, 0), tank=(34, 0, 0), la=(.10, .07, .12), ra=(.10, .04, .16), lf=(64, 8, 0), rf=(58, 8, 0), L=arm('hang', (.290, .060, .540), (.35, .2, -1), (-.6, .7, 0), c=-.25), R=arm('hang', (.280, .040, .540), (.3, .1, -1), (-.6, .7, 0), c=-.25), **wings(-52, 6, -18))
add('DoubleJump', 30, [(0, key(GATHER, hip=(0, .012, -.010))), (3.5, GATHER, 'out'), (6.5, SNAP, 'in'), (10, key(SNAP, Lwu=(38, 0, 0), Rwu=(38, 0, 0), Lwl=(30, 0, 0), Rwl=(30, 0, 0), tank=(44, 0, 0)), 'lin'), (13, key(SNAP, hip=(0, -.006, .060)), 'lin'), (21, pose(AIR, tank=(34, 0, 0)), 'io'), (30, AIR, 'io')], air=True, live=lambda f, k: buzz(k, f, 16 * bump(f, 12, 16, 30), 30, 3))


def hold_up(f, k):
    """The wings are one blur; everything under them hangs, and swings a little."""
    c = 2 * np.pi * f / 48
    buzz(k, f, 40, 48, 3)
    more(k, hip=(.004 * sin(c), 0, .010 * sin(2 * c)), lean=(1.5 * sin(c + .5), 0, 2.0 * sin(c)), tank=(5 * sin(2 * c - 1.1), 6 * sin(c - .8), 0), la=(0, .012 * sin(c - .7), .006 * sin(2 * c - .6)), ra=(0, .012 * sin(c - 1.5), .006 * sin(2 * c - 1.2)), ear=(3 * sin(4 * c), 0))
    for U, d in (('L', 0), ('R', 1.4)):
        more(k, **{U + 'at': (.004 * sin(c + d), .006 * sin(2 * c + d), .008 * sin(2 * c + d - .8))})
        digits(k, U, [7 * sin(2 * c + d), 7 * sin(2 * c + d - .9), 3 * sin(c)])


add('Hover', 48, [(0, pose(HOVER, hip=(0, 0, 0), ch=(4, 0, 0), nk=(-12, -4, 0), hd=(6, -12, 0)))], loop=True, air=True, live=hold_up)
WRAP = A_(hip=(0, .010, .020), lean=(18, 0, 0), sp=(16, 0, 0), ch=(16, 0, 0), nk=(-6, 0, 0), hd=(12, -10, 0), L=arm('cross', (.030, -.185, .690), (-.75, -.1, .65), (-.3, .9, .2), (1, -.1, -.4), .3), R=arm('cross', (.050, -.200, .650), (-.80, -.1, .55), (-.3, .9, .2), (1, -.1, -.4), .3), l=small((.060, -.140, .580), (-.8, -.5, .2), c=.5), r=small((.060, -.150, .560), (-.8, -.5, .2), c=.5),
          tank=(48, 0, 0), la=(.095, -.110, .350), ra=(.090, -.150, .370), puff=.9, Lwu=(-34, -92, 0), Rwu=(-34, -92, 0), Lwl=(-22, -84, 0), Rwl=(-22, -84, 0))
add('AirDodge', 36, [(0, key(A_(), Lwu=(20, -30, 0), Rwu=(20, -30, 0))), (4, WRAP, 'out'), (22, key(WRAP, hip=(0, .010, .022)), 'lin'), (27, A_(lean=(12, 0, 0), sp=(0, 0, 0), ch=(-4, 0, 0), L=arm('wide', (.330, -.040, .720), (.7, -.5, -.3), (-.3, -.7, -.6), c=-.25), R=arm('wide', (.320, -.070, .720), (.6, -.6, -.3), (-.3, -.7, -.6), c=-.25), **wings(22, 4)), 'out'), (36, FALL, 'io')], air=True)
STATES_ = {'djump': 'DoubleJump', 'hover': 'Hover', 'airDodge': 'AirDodge'}
