"""The rest of her moves: jogging, crawling and rolling, the attacks off the floor and off the ledge, and her four emotes. What each is meant to say: docs/morana-motion.md."""
import os

from basics import *
from clips import KNEEL
from ground import DRAW, LOW
from states import AIR, FOUR, add, cos, cyc, feet, sin

TAU = 2 * np.pi

# --- getting about ------------------------------------------------------------------------------------------------------------------------------------
JOG_N, JOG_STRIDE, JOG_DUTY = 34, .42, .32
JOG = N(hip=(0, .030, -.030), lean=(24, 0, 0), sp=(5, 0, 0), ch=(3, 0, 0), nk=(-4, -4, 0), hd=(4, -8, 0), L=arm('back', (.215, .125, .545), (-.55, .55, -.65), (-.4, -.3, -.85), (1, .5, .1), .55), R=arm('hang', (.290, -.140, .600), (.20, -.75, -.60), (-.80, .05, -.45), (1, .4, .3), -.05), tank=(-2, 0, 0), ear=(40, 2), hose=(.05, .02, -.02), **wings(-34, 30))


def jog(f, k):
    """Long and even, and nothing above the hips joins in: the left claw keeps the hose off her legs, only the right arm swings."""
    t = f / JOG_N
    c = TAU * t
    feet(k, t, JOG_DUTY, JOG_STRIDE, 10, 50, .085, .085, 7, .24, mid=.030, kick=.060, warp=lambda q: .7 * q + .3 * q ** 2, hold=.2, carry=.55)
    high, over = (lambda d=0.0: cyc(2 * (t - d), (.14, -1.0), (.62, 1.0))), (lambda d=0.0: cyc(t - d, (.12, 1.0), (.62, -1.0)))
    more(k, hip=(.014 * over(), 0, .024 * high()), lean=(-2.5 * high(.05), -11 * cos(c - .2), 4 * over()), sp=(0, 6 * cos(c - .5), -2 * over(.04)), ch=(-1.5 * high(.09), 11 * cos(c - .7), -4 * over(.08)), nk=(1.5 * high(.08), -2 * cos(c - .6), 0))
    more(k, Rat=(0, -.062 * cos(c - .8), -.010 * high(.1)), Rf=(0, -.30 * cos(c - .9), 0), Lat=(0, .008 * cos(c - .8), .006 * high(.1)), tank=(6 * high(.14), 11 * cos(c - 1.4), 0), ear=(4 * high(.2), 0))
    digits(k, 'R', [9 * high(.14), 10 * high(.2), 4 * high(.17)])


add('Jog', JOG_N, [(0, JOG)], travel=JOG_STRIDE / JOG_DUTY, loop=True, live=jog)
LOWDOWN = pose(FOUR, hip=(0, .070, -.200), tank=(20, 0, 0))                              # (the barrel trails low behind her, not up in the air: the owner)
add('Crouch', 120, [(0, LOWDOWN)], loop=True, live=lambda f, k: (more(k, hip=(0, 0, .006 * sin(TAU * f / 120)), ch=(-2.5 * sin(TAU * f / 120), 0, 0), nk=(2.5 * sin(TAU * f / 120), 0, 0), puff=.3 + .3 * sin(TAU * f / 120 - .3), tank=(3 * sin(TAU * f / 120 - .8), 0, 0)), more(k, Rsc=.5 * (bump(f, 70, 73, 77) + bump(f, 80, 83, 87)))))
CRAWL_N, REACHES, PLANTED = 40, .20, .62
CRAWL = pose(FOUR, hip=(0, .110, -.272), lean=(77, 0, 0), sp=(0, 0, 0), ch=(-4, 0, 0), nk=(-40, 0, 0), hd=(4, -10, 0), lk=(1, -.45, .35), rk=(1, -.45, .35), tank=(32, 0, 0), l=small((.150, -.120, .600), (.1, -.7, .5), c=.4), r=small((.140, -.130, .590), (.1, -.7, .5), c=.4), puff=.3, **wings(-30, 30))


def crawl(f, k):
    """Opposite corners go together, each one set down before the next is lifted; the elbows and knees are the highest thing about her; the barrel drags low behind."""
    c = TAU * f / CRAWL_N
    for q, o, x, mid in (('L', .5, .235, -.235), ('R', 0, .235, -.235), ('la', .05, .215, .130), ('ra', .55, .215, .130)):
        u = (f / CRAWL_N + o) % 1.0
        s = (u - PLANTED) / (1 - PLANTED)
        y = mid + REACHES * (u / PLANTED - .5 if s < 0 else .5 - s * s * (3 - 2 * s))
        z = 0 if s < 0 else sin(np.pi * s) ** 1.2
        if len(q) == 1:
            v = claw(x, y)
            for n, w in zip(('at', 'f', 'p', 'e', 'c', 'w'), (v[1], *(v[2][n] for n in 'fpecw'))):
                k[q + n] = A(*w) if isinstance(w, tuple) else float(w)
            k[q + 'at'] = k[q + 'at'] + A(0, 0, .028 + .070 * z)
            k[q + 'c'] += .12 * z
        else:
            roll = max(0, u / PLANTED - .55) / .45 if s < 0 else 1 - s
            k[q], k[q[0] + 'f'], k[q[0] + 't'], k[q[0] + 'w'] = A(x, y, .095 + .035 * roll + .040 * z), A(12 + 34 * roll, 26, 0), -30 * roll, 0.0
    more(k, hip=(.012 * sin(c), 0, .006 * cos(2 * c)), lean=(0, 7 * cos(c), 5 * sin(c)), ch=(0, -9 * cos(c - .3), -6 * sin(c - .3)), nk=(0, 2 * cos(c), 0), tank=(3 * cos(2 * c - .8), 9 * sin(c - 1.1), 0))


add('Crawl', CRAWL_N, [(0, CRAWL)], travel=REACHES / PLANTED, loop=True, live=crawl)

# --- the rolls: she never rolls. Flat, a hand's breadth off the floor, and up again ------------------------------------------------------------------------
GLIDE = key(LOW, hip=(0, -.030, -.285), lean=(80, 0, 0), sp=(2, 0, 0), ch=(0, 0, 0), nk=(-38, 0, 0), hd=(2, -8, 0), Rat=(.225, .080, .560), Rf=(.35, .35, -.9), Rp=(-.4, .9, 0), Re=(1, .5, .2), Lat=(.230, .080, .560), tank=(8, 0, 0), md=0, **wings(-46, 46))
BACKGLIDE = pose(AIR, hip=(0, .040, -.270), lean=(-56, 0, 0), sp=(6, 0, 0), ch=(8, 0, 0), nk=(40, 0, 0), hd=(6, -8, 0), la=(.090, -.210, .150), lf=(-40, 4, 0), ra=(.085, -.190, .190), rf=(-34, 4, 0), lw=0, rw=0, lk=(.35, -.4, 1), rk=(.35, -.4, 1), tank=(66, 0, 0), L=arm('wide', (.330, -.110, .700), (.7, -.7, .2), (-.3, -.6, -.8), c=-.1), R=arm('wide', (.320, -.140, .690), (.6, -.8, .2), (-.3, -.6, -.8), c=-.1), **wings(-30, 20))
UPAGAIN = N(hip=(0, .036, -.120), lean=(28, 0, 0), nk=(-16, 0, 0), tank=(-40, 0, 0))
flutter = lambda n: lambda f, k: buzz(k, f, 18 * bump(f, 2, 7, .8 * n), n, 3)
add('Roll', 30, [(0, N(hip=(0, 0, -.150), lean=(44, 0, 0), nk=(-28, 0, 0), tank=(-20, 0, 0))), (4, GLIDE, 'out'), (16, key(GLIDE, hip=(0, -.040, -.280), lean=(82, 0, 0)), 'lin'), (22, UPAGAIN, 'io'), (30, G, 'io')], settle_feet=False, live=flutter(30))
add('RollBack', 35, [(0, N(hip=(0, .060, -.130), lean=(4, 0, 0), tank=(10, 0, 0))), (5, BACKGLIDE, 'out'), (20, key(BACKGLIDE, hip=(0, .050, -.262), lean=(-59, 0, 0)), 'lin'), (27, UPAGAIN, 'io'), (35, G, 'io')], settle_feet=False, live=flutter(35))

# --- off the floor --------------------------------------------------------------------------------------------------------------------------------------
# on her back, the gun and the barrel under her: propped up on them, limbs folded over her like something swatted
LAID = N(turn=(-90, 0, 0), piv=(0, 0, .42), off=(0, 0, -.250), headw=0, hip=(0, 0, 0), lean=(0, 0, 0), sp=(6, 0, 0), ch=(4, 0, 0), nk=(12, 0, 0), hd=(6, 0, 0), la=(.150, -.180, .330), ra=(.140, -.110, .250), lf=(16, 14, 0), rf=(26, 14, 0), lk=(.7, -1, .2), rk=(.7, -1, .2), tank=(44, 0, 0),
         L=arm('guard', (.260, -.170, .720), (-.1, -.7, .4), (-.6, .4, -.6), (1, .6, 0), .3), R=arm('hang', (.330, .010, .600), (.5, -.3, -.8), (-.4, -.9, 0), (1, .6, 0), .1), l=small((.120, -.150, .640), (-.3, -.9, .2), c=.6), r=small((.110, -.150, .620), (-.3, -.9, .2), c=.6), **wings(-20, -10))
add('LieUp', 100, [(0, LAID)], loop=True, live=lambda f, k: more(k, ch=(-3 * sin(TAU * f / 100), 0, 0), puff=.4 + .4 * sin(TAU * f / 100 - .3), rf=(-16 * (bump(f, 60, 63, 68) + bump(f, 69, 72, 78)), 0, 0), Lsc=.4 * bump(f, 20, 23, 28)))
SPUN = N(piv=(0, 0, .3), hip=(0, .010, -.215), lean=(44, 0, 0), sp=(8, 0, 0), ch=(4, 0, 0), nk=(-28, 0, 0), hd=(4, 0, 0), headw=0, la=(.150, .020, .085), ra=(.150, -.010, .085), lk=(1, -.8, 0), rk=(1, -.8, 0), L=arm('wide', (.330, -.050, .680), (.8, -.5, -.3), (-.2, -.6, -.8), c=-.2), R=arm('wide', (.330, -.050, .680), (.8, -.5, -.3), (-.2, -.6, -.8), c=-.2), tank=(-46, 0, 0), sting=.02, md=20, **wings(-20, 24))
spin = lambda d, **k: key(SPUN, turn=(0, d, 0), **k)
KICKED = key(LAID, turn=(-52, 0, 0), off=(0, .020, -.140), la=(.150, -.150, .250), ra=(.145, -.110, .230), tank=(-8, 0, 0), tkat=(0, 0, -.02), hd=(16, 0, 0), puff=1)
mvs('getupAttack', 'TankKick', [(0, LAID), (5, key(LAID, tank=(70, 0, 0), la=(.140, -.240, .420), ra=(.135, -.230, .400), sp=(14, 0, 0), ch=(10, 0, 0)), 'out'), (9, KICKED, 'in'), (12, spin(-70, hip=(0, .020, -.150)), 'lin'), (15, spin(-180), 'lin'), (21, spin(-360), 'lin'), (25, spin(-388, tank=(-40, -24, 0)), 'out'), (33, key(UPAGAIN, turn=(0, -360, 0), piv=(0, 0, .3), headw=0, hd=(2, -8, 0)), 'io'), (46, key(G, turn=(0, -360, 0), piv=(0, 0, .3)), 'io')], settle_feet=False)
FLAT = N(hip=(0, .060, -.372), lean=(86, 0, 0), sp=(2, 0, 0), ch=(0, 0, 0), nk=(-12, 0, 0), hd=(30, -30, 0), la=(.140, .400, .100), lf=(70, 12, 0), lt=0, ra=(.150, .330, .100), rf=(66, 22, 0), rt=0, lk=(.8, -.2, -.5), rk=(1, -.1, -.4), L=arm('floor', (.285, -.270, .070), (.1, -1, -.15), (-.1, .15, -1), (1, .4, .4), .05, 1), R=arm('floor', (.300, -.080, .080), (.5, -1, -.3), (-.2, .3, -1), (1, .5, .4), .1, 1), l=small((.170, -.110, .070), (.1, -1, -.3), (0, .3, -1), (1, .5, .5), .2, 1), r=small((.170, -.100, .070), (.1, -1, -.3), (0, .3, -1), (1, .5, .5), .2, 1), tank=(-40, 0, 0), **wings(-40, 30))
add('LieDownFace', 100, [(0, FLAT)], loop=True, live=lambda f, k: more(k, ch=(-2 * sin(TAU * f / 100), 0, 0), puff=.3 + .3 * sin(TAU * f / 100 - .3), Lwu=(4 * bump(f, 40, 43, 50), 0, 0), Rwu=(4 * bump(f, 44, 47, 54), 0, 0)))
ARCH = N(hip=(0, .070, -.150), lean=(70, 6, 0), sp=(6, 0, 0), ch=(4, 8, 4), nk=(-40, -12, 0), hd=(6, -8, 0), la=(.195, .230, .110), lf=(26, 26, 0), lt=-22, ra=(.195, .260, .115), rf=(30, 26, 0), rt=-26, lk=(1, -.5, 0), rk=(1, -.5, 0), L=claw(.235, -.300), R=claw(.225, -.320), l=small((.170, -.090, .560), (.4, -.5, -.6), c=.1), r=small((.170, -.090, .560), (.4, -.5, -.6), c=.1), tank=(98, 0, 0), tkat=(0, -.03, -.03), sting=.02, md=24, puff=1, **wings(30, 0))
mvs('getupAttackDown', 'BothWays', [(0, FLAT), (4, key(FLAT, hd=(12, -10, 0), ch=(8, 0, 0), hip=(0, .070, -.360)), 'out'), (10, key(ARCH, tank=(30, 0, 0), sting=0, hip=(0, .080, -.170)), 'io'), (12, key(ARCH, tank=(24, 0, 0), sting=0, puff=1.2, hip=(0, .076, -.140))), (14, ARCH, 'in'), (22, key(ARCH, hip=(0, .066, -.142), tank=(103, 0, 0)), 'lin'), (30, key(UPAGAIN, hip=(0, .040, -.140), tank=(10, 0, 0)), 'io'), (46, G, 'io')], settle_feet=False, live=lambda f, k: more(k, tank=(0, 9 * sin(f * 1.3), 0)) if 14 <= f <= 23 else None)
SAT = N(hip=(0, .120, -.375), lean=(-16, 0, 0), sp=(12, 0, 0), ch=(10, 0, 0), nk=(4, 0, 0), hd=(6, -8, 0), la=(.170, -.270, .085), lf=(-16, 16, 0), ra=(.180, -.190, .085), rf=(-4, 20, 0), lk=(.6, -.6, 1), rk=(.6, -.6, 1), tank=(-30, 0, 0), tkat=(0, .02, .05), L=arm('floor', (.280, .160, .130), (.5, .5, -.8), (-.3, .4, -.8), (1, .4, .4), 0, 1), R=arm('floor', (.290, .130, .130), (.5, .4, -.8), (-.3, .4, -.8), (1, .4, .4), 0, 1))
add('SitUp', 100, [(0, SAT)], loop=True, live=lambda f, k: more(k, ch=(-2 * sin(TAU * f / 100), 0, 0), puff=.3 + .3 * sin(TAU * f / 100)))
KN = pose(KNEEL, gun=1, fore=0, hd=(4, -8, 0))
SW1 = key(KN, hip=(-.01, .040, -.262), lean=(12, -24, 0), sp=(4, -16, 0), ch=(2, -16, 0), nk=(-2, 42, 0), R=arm('wide', (.325, .080, .660), (.80, .60, .05), (.60, -.80, 0), (.5, .9, -.2), .8), L=arm('reach', (.225, -.200, .640), (-.2, -1, -.1), (-.5, .1, -.8), c=0))
SW2 = key(KN, hip=(.01, -.010, -.270), lean=(20, 18, 0), sp=(4, 15, 0), ch=(3, 16, 0), nk=(-6, -36, 0), R=arm('punch', (.225, -.205, .760), (.32, -.88, .36), (-.94, -.34, 0), (1, .5, .1), .8), L=arm('wide', (.320, .080, .650), (.7, .4, -.6), (-.3, -.9, .1), c=-.1), md=20)
mvs('getupAttackTrip', 'FromTheKnees', [(0, SAT), (4, key(SW1, gun=0, fore=0, **REACH), 'io'), (7.6, SW1, 'out'), (9.6, early(SW1, SW2, 'hip', 'lean', 'nk'), 'in'), (12, SW2, 'lin'), (16, key(SW2, lean=(18, 28, 0), sp=(4, 22, 0), ch=(3, 26, 0), nk=(-6, -60, 0), Rat=(.080, -.225, .740), Rf=(-.60, -.72, .30), Rp=(-.78, .62, 0), md=0), 'out'), (24, key(SW1, hip=(0, .020, -.200), lean=(14, -6, 0), sp=(3, -6, 0), ch=(2, -6, 0), nk=(-4, 12, 0), Rat=(.300, .060, .780), Rf=(.35, .40, .85), Rp=(.2, -.9, .35)), 'io'), (34, key(DRAW, hip=(0, .030, -.080)), 'io'), (44, G, 'io')], settle_feet=False)

# --- off the ledge. Told where she will stand: the edge is ROOM behind her, the floor's height is 0. The game carries her up in RISE_N frames, so the clip takes that off again
EDGE, UP_, ROOM, RISE_N = .30, .95, .34, 14
on_edge = lambda x, c=.35: arm('floor', (x, ROOM - .030, .038), (0, -1, -.25), (0, .15, -1), (1, .6, -.2), c, 1)
HANGS = N(hip=(0, ROOM + .135, -.945), lean=(-4, 0, 0), sp=(2, 0, 0), ch=(0, 0, 0), nk=(6, 0, 0), hd=(-22, -8, 0), la=(.110, .040, .110), lf=(40, 8, 0), ra=(.105, -.060, .190), rf=(24, 8, 0), lw=1, rw=1, L=on_edge(.165), R=on_edge(.155), tank=(8, 0, 0), l=small((.120, -.150, .700), (-.1, -.8, .7), c=.3), r=small((.120, -.150, .690), (-.1, -.8, .7), c=.3), **wings(-10, 0))


def carried(f, k):
    if os.environ.get('SEEN'):                                                          # (for a film of the clip alone: as it looks in the game)
        return
    t = min(1.0, f / RISE_N)
    k['off'] = k['off'] - A(0, (EDGE + ROOM) * (1 - t), -UP_ * (1 - min(1.0, 1.3 * t)))


OVEREDGE = pose(HANGS, hip=(0, ROOM + .150, -.900), lean=(2, 0, 0), hd=(-6, -8, 0), nk=(0, 0, 0), gun=1, R=arm('punch', (.150, ROOM + .075, .085), (-.02, -1, .06), (-1, .02, 0), (1, .7, -.3), .8, 1), la=(.120, -.060, .200), ra=(.110, .020, .130))
FIRED = key(OVEREDGE, hip=(0, ROOM + .180, -.925), lean=(-10, 0, 0), hd=(-10, -8, 0), Rat=(.150, ROOM + .125, .115), Rf=(-.02, -1, .34), tank=(40, 0, 0), md=26, la=(.120, -.130, .190), ra=(.110, -.080, .130), **wings(-30, 14))
VAULT = pose(AIR, hip=(0, ROOM - .110, -.170), lean=(56, 0, 0), nk=(-34, 0, 0), hd=(8, -8, 0), la=(.180, -.140, .330), ra=(.170, -.180, .370), lw=1, rw=1, L=arm('floor', (.235, ROOM - .330, .128), (.1, -.5, -1), (-.35, .85, -.3), (1, .45, .35), 0, 1), gun=1, R=arm('punch', (.225, -.150, .700), (.10, -.10, 1), (-1, -.1, 0), (1, .5, .1), .8), tank=(-10, 0, 0), **wings(30, 0))
mvs('ledgeAttack', 'OverTheEdge', [(0, HANGS), (5, pose(HANGS, hip=(0, ROOM + .150, -.965), **REACH), 'out'), (8, pose(HANGS, hip=(0, ROOM + .150, -.965), **REACH)), (14, OVEREDGE, 'io'), (19, key(OVEREDGE, hip=(0, ROOM + .150, -.906), hd=(-2, -8, 0))), (22, early(key(OVEREDGE, hip=(0, ROOM + .150, -.906)), FIRED, 'R', 'md', 'hd'), 'in'), (24, FIRED, 'out'), (29, key(OVEREDGE, hip=(0, ROOM + .160, -.950), Rat=(.150, ROOM + .090, .085)), 'io'), (34, VAULT, 'in'), (40, pose(G, hip=(0, .062, -.198), lean=(51, 0, 0), sp=(9, 0, 0), ch=(5, 0, 0), nk=(-34, 0, 0), L=claw(.245, -.215), gun=1, R=arm('punch', (.290, .000, .700), (.30, -.30, .85), (-.4, -.8, -.1), (1, .5, 0), .8), tank=(-50, 0, 0)), 'in'), (48, pose(DRAW, hip=(0, .040, -.100)), 'io'), (60, G, 'io')], air=True, live=carried)
add('Hang', 80, [(0, HANGS)], loop=True, air=True, live=lambda f, k: (more(k, hip=(0, .010 * sin(TAU * f / 80), 0), lean=(3 * sin(TAU * f / 80), 0, 2 * sin(TAU * f / 80 + 1)), la=(0, .020 * sin(TAU * f / 80 - .8), 0), ra=(0, .020 * sin(TAU * f / 80 - 1.6), 0), tank=(6 * sin(TAU * f / 80 - 1), 0, 0)), carried(0, k)))

# --- emotes: she would sooner not -------------------------------------------------------------------------------------------------------------------------
# up: a small meter held up to the air; it says what she thought it would
READ = N(hip=(0, .020, -.046), lean=(6, -10, 0), sp=(2, -4, 0), ch=(-3, -6, 0), nk=(2, 18, 0), hd=(6, -14, 0), r=small((.110, -.170, .775), (-.20, -.45, 1), (-.9, .1, -.1), (1, .5, -.3), .45), tank=(0, 0, 0))
shakes = lambda f, a, deg: -deg * sin(TAU * (f - a) / 18) * ease(f, a, a + 5) * (1 - ease(f, a + 31, a + 38)) if a <= f <= a + 38 else 0


def reading(f, k):
    sweep = sin(TAU * (f - 22) / 44) * bump(f, 20, 34, 66)
    more(k, lean=(0, 9 * sweep, 0), ch=(0, 8 * sweep, 0), nk=(0, -10 * sweep, 0), hd=(0, 7 * sweep + shakes(f, 82, 17), 0))
    more(k, ear=(10 * bump(f, 66, 70, 80), 0), Lsc=.4 * (bump(f, 30, 33, 37) + bump(f, 48, 51, 55)))


mvs('tauntUp', 'BadAir', [(0, G), (10, key(READ, Rs=(.140, -.150, .600), Rsf=(-.1, -.9, -.2)), 'out'), (18, READ, 'out'), (66, key(READ, hip=(0, .016, -.040)), 'lin'), (70, key(READ, hd=(24, -4, 0), Rs=(.085, -.180, .755)), 'out'), (80, key(READ, hd=(24, -4, 0), Rs=(.085, -.180, .755))), (86, key(READ, hd=(4, -14, 0), Rs=(.100, -.170, .730)), 'out'), (122, key(READ, hd=(4, -14, 0), Rs=(.120, -.160, .680)), 'lin'), (134, key(G, Rs=(.150, -.050, .520)), 'io'), (150, G, 'io')], live=reading)
# down: a new filter, put in by the small hands; the big arms are folded and stay so
FOLD = dict(L=arm('cross', (.010, -.205, .660), (-.95, .10, .10), (-.10, .90, .30), (1, -.35, -.5), .35), R=arm('cross', (.010, -.170, .630), (-.95, .20, -.05), (-.10, .90, .30), (1, -.35, -.5), .35))
BOX = N(hip=(0, .026, -.040), lean=(4, 0, 0), sp=(2, 0, 0), ch=(0, 0, 0), nk=(4, 0, 0), hd=(12, -10, 0), **FOLD, l=small((.095, -.150, .560), (.2, -.8, -.4), c=.2), r=small((.095, -.150, .560), (.2, -.8, -.4), c=.2), tank=(4, 0, 0))
MASKED = key(BOX, hd=(20, -8, 0), nk=(10, 0, 0), Ls=(.060, -.165, .735), Lsf=(-.25, -.55, .85), Lsp=(-.9, .1, -.2), Lsc=.35, Rs=(.060, -.170, .740), Rsf=(-.25, -.55, .85), Rsp=(-.9, .1, -.2), Rsc=.35)
AWAY = key(MASKED, hd=(10, -10, 0), Rs=(.120, -.195, .690), Rsf=(.1, -1, .3), Lsf=(-.25, -.6, .75))
twist = lambda f, a, b: 26 * sin(np.pi * (f - a) / (b - a)) if a <= f <= b else 0
mvs('tauntDown', 'NewFilter', [(0, G), (12, BOX, 'out'), (22, MASKED, 'io'), (34, MASKED), (37, AWAY, 'in'), (44, key(AWAY, Rs=(.150, -.110, .560), Rsf=(.4, -.3, -.9), Rsc=.5), 'io'), (47, key(AWAY, Rs=(.150, -.110, .560), Rsf=(.4, -.3, -.9), Rsc=-.2), 'out'), (56, key(AWAY, Rs=(.130, -.040, .520), Rsf=(-.2, .1, -1), Rsc=.4), 'io'), (66, key(AWAY, Rsc=.4), 'io'), (74, key(MASKED, Rs=(.066, -.190, .738))), (78, MASKED, 'in'), (96, MASKED), (106, BOX, 'io'), (124, key(BOX, hip=(0, .016, -.018), lean=(-5, 0, 0), sp=(-3, 0, 0), ch=(-9, 0, 0), nk=(8, 0, 0), hd=(2, -12, 0), puff=1.3, **wings(16, -4)), 'io'), (132, key(BOX, hip=(0, .016, -.018), lean=(-5, 0, 0), sp=(-3, 0, 0), ch=(-9, 0, 0), nk=(8, 0, 0), hd=(2, -12, 0), puff=1.3, **wings(16, -4))), (150, key(BOX, hip=(0, .034, -.060), lean=(12, 0, 0), puff=0), 'out'), (170, G, 'io')],
    live=lambda f, k: more(k, hd=(0, 0, .35 * twist(f, 24, 33) - .35 * twist(f, 80, 94)), Rsf=(.012 * twist(f, 24, 33) - .012 * twist(f, 80, 94), 0, 0)))
# right: a line on the floor. That side is yours
TOE = N(hip=(.030, .060, -.070), lean=(4, -6, 0), sp=(3, 0, 0), ch=(2, 0, 0), nk=(0, 6, 0), hd=(20, -4, 0), la=(.150, .050, .085), lf=(0, 16, 0), ra=(.240, -.245, .130), rf=(46, 10, 0), rt=-20, tank=(-8, 0, 0))
LINE = key(TOE, ra=(-.110, -.275, .130), rf=(46, -14, 0), lean=(6, 8, 0), hd=(22, -2, 0), tank=(-8, -14, 0))
THERE = N(hip=(0, -.010, -.060), lean=(13, -16, 0), sp=(3, -12, 0), ch=(0, -14, 0), nk=(-2, 32, 0), hd=(2, -4, 0), la=(.165, -.120, .085), ra=(.165, .060, .085), L=arm('reach', (.175, -.232, .770), (-.08, -1, -.12), (-.9, .1, -.35), (1, .3, .1), .10), md=8)
mvs('tauntSide', 'TheLine', [(0, G), (10, key(TOE, ra=(.230, -.220, .200)), 'io'), (15, TOE, 'in'), (32, LINE, 'io'), (38, key(LINE, ra=(-.050, -.200, .190), rf=(20, 4, 0), rt=0), 'out'), (46, key(THERE, Lat=(.230, -.120, .820), Lf=(.1, -.5, .85)), 'io'), (50, THERE, 'in'), (66, THERE), (69, key(THERE, Lat=(.180, -.205, .735), Lf=(-.05, -1, -.45)), 'in'), (74, THERE, 'out'), (104, key(THERE, hip=(0, -.006, -.066)), 'lin'), (130, G, 'io')], settle_feet=False, live=lambda f, k: digits(k, 'L', [-18 * ease(f, 44, 50) * (1 - ease(f, 104, 116)), 60 * ease(f, 44, 50) * (1 - ease(f, 104, 116)), 30 * ease(f, 44, 50) * (1 - ease(f, 104, 116))]))
# left: her back to you, one puff over the shoulder, and she comes out of it
TURNED = N(turn=(0, 180, 0), piv=(0, 0, .3), hip=(0, .020, -.040), lean=(6, 0, 0), ch=(-4, 0, 0), nk=(2, 0, 0), hd=(6, 30, 0), gun=1, R=arm('up', (.190, -.120, .800), (-.05, .92, .34), (-1, -.05, 0), (1, -.3, -.6), .8), tank=(-4, 0, 0))
PUFF = key(TURNED, Rat=(.190, -.140, .780), Rf=(-.05, .86, .46), hd=(2, 34, 0), lean=(9, 0, 0), tank=(6, 0, 0))


def through(f, k):
    if 82 <= f <= 136:
        t, w = (f - 82) / 48, bump(f, 82, 92, 136)
        a = key(k)
        feet(a, t, .55, .24, 8, 30, .050, .115, 12, .32, mid=.012, hold=.45, carry=.30)
        for n in LEGS:
            k[n] = k[n] + (a[n] - k[n]) * w
        more(k, lean=(0, -9 * w * cos(TAU * t), 3 * w * sin(TAU * t)), ch=(0, 10 * w * cos(TAU * t - .7), 0), tank=(0, 9 * w * cos(TAU * t - 1.2), 0), hip=(.02 * w * sin(TAU * t), 0, 0))


mvs('tauntLeft', 'OverHerShoulder', [(0, DRAW), (8, key(DRAW, turn=(0, 20, 0), piv=(0, 0, .3)), 'out'), (24, key(TURNED, Rat=(.260, -.080, .820), Rf=(.1, .2, 1)), 'io'), (32, TURNED, 'out'), (60, TURNED), (64, PUFF, 'in'), (68, key(TURNED, Rat=(.190, -.115, .805)), 'out'), (76, TURNED), (92, N(turn=(0, 360, 0), piv=(0, 0, .3), hip=(0, .026, -.070), lean=(17, 0, 0), nk=(-8, 0, 0), hd=(2, -8, 0), gun=1, R=arm('punch', (.290, .040, .740), (.35, .40, .85), (.2, -.9, .35), (1, .6, 0), .8), puff=.6), 'io'), (108, key(DRAW, turn=(0, 360, 0), piv=(0, 0, .3)), 'io'), (118, N(turn=(0, 360, 0), piv=(0, 0, .3), hip=(0, .020, -.062), lean=(16, 0, 0), hd=(3, -9, 0)), 'io'), (156, key(G, turn=(0, 360, 0), piv=(0, 0, .3)), 'io')], settle_feet=False, live=through)
STATES_ = {'walkSlow': 'Walk', 'walk': 'Jog', 'crouch': 'Crouch', 'crawl': 'Crawl', 'roll': 'Roll', 'rollBack': 'RollBack', 'lie': 'LieUp', 'lieFaceDown': 'LieDownFace', 'hang': 'Hang'}
