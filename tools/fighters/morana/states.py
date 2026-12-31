"""Morana's standing and getting about. What each is meant to say: docs/morana-motion.md.

Two habits run through all of it. Her head stays where it is while everything under it moves. The barrel is late.
How a key pose reads: kit/motion.py; her own parts: gear.py. Gaits are the stance with a live() that places her feet from the phase."""
from clips import STANCE as G, pose, small
from motion import clip, key
from anatomy import *
from poser import FOOT, step, toe_bend

TAU = 2 * np.pi
sin, cos = np.sin, np.cos
C = {}


def add(name, total, keys, travel=0.0, **kw):
    s, _, loop, fn = clip(total, keys, **kw)
    C['Morana_' + name] = (s, travel, loop, fn)


def ease(f, a, b):
    """0 before frame a, 1 after frame b."""
    k = np.clip((f - a) / (b - a), 0, 1)
    return k * k * (3 - 2 * k)


bump = lambda f, a, top, b: ease(f, a, top) * (1 - ease(f, top, b))                      # 0, up to 1 at frame top, back to 0 at frame b


def cyc(u, *pts):
    """A loop's curve through (phase 0..1, value) points, level at each."""
    u = u % 1.0
    P = [(pts[-1][0] - 1, pts[-1][1]), *pts, (pts[0][0] + 1, pts[0][1])]
    for (a, x), (b, y) in zip(P, P[1:]):
        if a <= u <= b:
            return x + (y - x) * ease(u, a, b)


def more(k, **kw):
    """Adds to what a key pose has."""
    for n, v in kw.items():
        k[n] = k[n] + (A(*v) if isinstance(v, tuple) else v)


def buzz(k, f, deg, n, beat=5):
    """Wings beating `deg` either way, a beat every `beat` frames (n: the loop's length, which holds whole beats); the lower pair a little behind."""
    b = TAU * round(n / beat) * f / n
    for U, o in (('L', 0.0), ('R', .5)):
        more(k, **{U + 'wu': (deg * sin(b + o), .25 * deg * cos(b + o), .5 * deg * cos(b + o)), U + 'wl': (.8 * deg * sin(b + o - .9), .2 * deg * cos(b + o - .9), .4 * deg * cos(b + o - .9))})


def digits(k, U, curls):
    """A big hand's claws each their own way: degrees shut (+) or thrown open (-) for index, middle and thumb."""
    form = k[U + 'form'].copy()
    form[0] += A(curls[0], .7 * curls[0], 0)
    form[1] += A(curls[1], .7 * curls[1], 0)
    k[U + 'form'] = form
    k[U + 'c'] = k[U + 'c'] + curls[2] / 90


# =====================================================================================================================
# Standing
# =====================================================================================================================
IDLE_N, ONE = 312, 156
breath = lambda f, late=0: cyc((f - late) / ONE, (.03, 0.0), (.44, 1.0), (.52, .97), (.70, -.42), (.90, -.14))      # a long way in, held, let go harder than it came, past empty


def idle(f, k):
    """Two breaths. The second one deeper; the snap of her head between them; the small hands never still."""
    deep = 1.0 + .14 * cos(TAU * (f - 230) / IDLE_N)
    b, sh, late = (breath(f, d) * deep for d in (0, 7, 14))
    held = bump(f % ONE, 58, 74, 96)                                                    # (full: it takes strength to keep it in)
    out = bump(f % ONE, 82, 100, 138)                                                   # (letting it go)
    side = sin(TAU * f / IDLE_N - .6)
    more(k, hip=(.012 * side, .014 * b, .026 * b - .004), lean=(-7.0 * b, 1.5 * side, 1.3 * side), sp=(-5.5 * b, 0, -.6 * side), ch=(-9.5 * sh + .6 * held * sin(f * 1.3), -1.0 * side, -.8 * side), nk=(13 * sh, 0, 0), puff=max(0.0, 1.3 * late + .12))
    for U, d, s in (('L', 5, 1), ('R', 9, -1)):
        q = breath(f, d) * deep
        more(k, **{U + 'at': (.030 * q, -.016 * q, .052 * q)})                          # shoulders and arms go up with it
        shut = 30 * breath(f, d + 8) * deep
        digits(k, U, [shut - 13 * bump(f % ONE, 88 + d, 104 + d, 146), shut * .8 - 13 * bump(f % ONE, 94 + d, 110 + d, 152), shut * .7 - 8 * out])
        w = breath(f, d + 7) * deep
        shiver = 2.6 * out * sin(f * 2.1 + s) + 1.3 * held * sin(f * 2.6 + s)
        more(k, **{U + 'wu': (17 * w + shiver, -10 * w, 0), U + 'wl': (13 * w + shiver * .8, -8 * w, 0)})
        more(k, **{U + 's': (.007 * sin(TAU * f / ONE + d) + .010 * q, .005 * cos(TAU * f / 104 + d), .014 * q)})
    # a claw ticking: right hand, twice, then the left; quick and exact
    for U, frames in (('R', (22, 31, 190, 199, 208)), ('L', (118, 127, 282))):
        more(k, **{U + 'sc': .55 * sum(bump(f, a, a + 3, a + 7) for a in frames) + .16 * max(0, breath(f, 10))})
    # she looks at you from another side, the way they do: there in one snap, and dead still
    tilt = ease(f, 150, 155) - ease(f, 236, 242)
    more(k, hd=(2.5 * tilt - 2.0 * b + 1.5 * out, 5 * tilt, -13 * tilt), nk=(0, 0, -5 * tilt), hip=(.006 * tilt, 0, 0))
    more(k, ear=(12 * bump(f, 148, 153, 164) + 9 * bump(f, 60, 64, 74) - 7 * bump(f, 233, 238, 250), 7 * tilt), tank=(3.5 * late, -3 * side, 0))


add('Idle', IDLE_N, [(0, G)], loop=True, live=idle)

# =====================================================================================================================
# Getting about. A metre of hers is 23 of the game's units (proposed height)
# =====================================================================================================================
SIDE = (('L', 'l', 1, 0.0), ('R', 'r', -1, .5))
WALK_N, WALK_STRIDE, WALK_DUTY = 48, .440, .55
WALK = pose(G, hip=(0, .020, -.058), lean=(15, 0, 0), sp=(5, 0, 0), ch=(4, 0, 0), nk=(-8, -3, 0), hd=(3, -9, 0))


def feet(k, t, duty, stride, land, off, lift, x, toe_out, knee, mid=0.0, warp=None, kick=0.0, **kw):
    for _, l, m, o in SIDE:
        u = (t + o) % 1.0
        q = np.clip((u - duty) / (1 - duty), 0, 1)
        if warp and q > 0:
            u = duty + (1 - duty) * min(.9999, warp(q))
        y, z, pt = step(FOOT, u, duty, stride, land, off, lift, **kw)
        z += kick * sin(np.pi * min(1, q / .62)) ** 2
        k[l + 'a'], k[l + 'f'], k[l + 't'], k[l + 'k'], k[l + 'w'] = A(x, ANKLE[1] - mid - y, z), A(pt, toe_out, 0), toe_bend(pt, u, duty), A(knee, -1, 0), 0.0


def walk(f, k):
    """The boot goes out quickly, stops in the air, and is put down toe first. Shoulders roll over it; the head has nothing to do with it."""
    t = f / WALK_N
    c = TAU * t
    feet(k, t, WALK_DUTY, WALK_STRIDE, 11, 38, .062, .100, 9, .30, mid=.012, warp=lambda q: 1 - (1 - q) ** 1.9, hold=.40, carry=.30)
    over = lambda late=0.0: cyc(t - late, (.25, 1.0), (.75, -1.0))                       # +1: her weight is on the left foot
    drop = lambda late=0.0: cyc(2 * (t - late), (.10, 1.0), (.58, -1.0))                 # lowest just after a boot takes her weight
    more(k, hip=(.026 * over(), 0, -.013 * drop()), lean=(1.8 * drop(.02), -13 * cos(c - .1), 4.5 * over(.02)), sp=(0, 7 * cos(c - .5), -3.0 * over(.05)),
         ch=(1.5 * drop(.06), 16 * cos(c - .75), -6.5 * over(.10)), nk=(-1.5 * drop(.07), -4 * cos(c - .7), 2 * over(.10)), hd=(0, -1.5 * cos(c - .5), 0))
    for U, _, m, o in SIDE:
        g = cos(c + (0 if m > 0 else np.pi) - .95)                                       # (+: this arm is behind; the arms go with the other leg, late)
        lift = cyc(t + (0 if m > 0 else .5) - .10, (.25, 1.0), (.75, -1.0))              # that shoulder is up while her weight is on it
        more(k, **{U + 'at': (.006 * lift, .046 * g, .016 * lift), U + 'f': (0, .32 * g, 0)})
        digits(k, U, [9 * g, 9 * cos(c + (0 if m > 0 else np.pi) - 1.5), 5 * g])
        more(k, **{U + 's': (0, -.012 * cos(c + (0 if m > 0 else np.pi) - .4), .008 * drop(.08)), U + 'sc': .5 * bump((t + o) % 1.0, .30, .35, .44)})
        more(k, **{U + 'wu': (3 * drop(.12) - 4, 9, 0), U + 'wl': (3 * drop(.15) - 4, 8, 0)})
    more(k, tank=(-3.0 * drop(.12), 15 * cos(c - 1.25), 0), ear=(4 * drop(.15), 0))


add('Walk', WALK_N, [(0, WALK)], travel=WALK_STRIDE / WALK_DUTY, loop=True, live=walk)

RUN_N, RUN_STRIDE, RUN_TRAVEL = 28, .360, 1.55 / 23 * 28
RUN_DUTY = RUN_STRIDE / RUN_TRAVEL
RUN = pose(G, hip=(0, .040, -.012), lean=(35, 0, 0), sp=(4, 0, 0), ch=(2, 0, 0), nk=(4, -2, 0), hd=(5, -6, 0), headw=1,
           L=('hang', (.235, -.205, .625), dict(f=(.12, -.90, -.42), p=(-.80, .10, -.45), e=(1, .35, .35), c=-.12)), R=('hang', (.235, -.205, .625), dict(f=(.12, -.90, -.42), p=(-.80, .10, -.45), e=(1, .35, .35), c=-.12)),
           l=small((.128, -.128, .640), (-.30, -.75, .55), (-.5, -.2, -.8), (1, .5, -.3), .35), r=small((.120, -.140, .625), (-.30, -.80, .45), (-.5, -.2, -.8), (1, .5, -.3), .45),
           Lwu=(-88, 40, 0), Rwu=(-88, 40, 0), Lwl=(-62, 36, 0), Rwl=(-62, 36, 0), tank=(2, 0, 0), puff=.25, ear=(92, 4))


def run(f, k):
    """One boot stabs the floor, and she floats a long way on the wings with both legs behind her."""
    t = f / RUN_N
    c = TAU * t
    feet(k, t, RUN_DUTY, RUN_STRIDE, 6, 58, .105, .072, 4, .16, mid=.060, kick=.130, warp=lambda q: .55 * q + .45 * q ** 2.4, hold=.15, swing_pitch=82, carry=.80)
    high = lambda late=0.0: cyc(2 * (t - late), (.12, -1.0), (.62, 1.0))                 # lowest on the boot, highest in the middle of the float
    over = lambda late=0.0: cyc(t - late, (.09, 1.0), (.59, -1.0))
    more(k, hip=(.008 * over(), 0, .046 * high()), lean=(-5.0 * high(.05), -12 * cos(c - .2), 4 * over()), sp=(2.0 * high(.02), 6 * cos(c - .5), -2 * over(.03)), ch=(-2.5 * high(.09), 11 * cos(c - .7), -3 * over(.06)), nk=(3 * high(.08), 0, 0), hd=(-1.0 * high(.08), 0, 0))
    for U, _, m, o in SIDE:
        g = cos(c + (0 if m > 0 else np.pi) - .8)
        more(k, **{U + 'at': (.004 * g, .052 * g, -.024 * high(.12) + .014 * g), U + 'f': (0, .22 * g, -.20 * high(.16))})
        digits(k, U, [10 * high(.14), 12 * high(.20), 6 * high(.17)])
        more(k, **{U + 's': (0, .010 * g, -.008 * high(.12))})
    buzz(k, f, 11, RUN_N, 28 / 6)
    more(k, tank=(9 * high(.13), 10 * cos(c - 1.5), 0), ear=(5 * high(.2), 0))


add('Run', RUN_N, [(0, RUN)], travel=RUN_TRAVEL, loop=True, live=run)

# =====================================================================================================================
# The jump
# =====================================================================================================================
wings = lambda up, back, twist=0, low=None: dict(Lwu=(up, back, twist), Rwu=(up, back, twist), Lwl=low or (.8 * up, .8 * back, .8 * twist), Rwl=low or (.8 * up, .8 * back, .8 * twist))
claw = lambda x, y, c=.02: (('floor', (x, y, .128), dict(f=(.10, -.34, -1), p=(-.35, .85, -.3), e=(1, .45, .35), c=c, w=1)))       # the tips of a big hand's claws on the floor
# (the squat's three frames in the game are the first 8.4 of these)
SQUAT = pose(G, hip=(0, .070, -.205), lean=(52, 0, 0), sp=(9, 0, 0), ch=(5, 0, 0), nk=(-34, -3, 0), hd=(0, -6, 0), la=(.185, .020, .090), ra=(.180, -.030, .090), lf=(6, 34, 0), rf=(2, 38, 0), lk=(1.1, -.75, .1), rk=(1.1, -.75, .1),
             L=claw(.235, -.250), R=claw(.225, -.290), l=small((.150, -.130, .585), (-.1, -1, -.3), c=.6), r=small((.140, -.140, .575), (-.1, -1, -.3), c=.6), tank=(-46, 0, 0), puff=.9, **wings(24, 6))
SHOVE = pose(SQUAT, hip=(0, .020, -.085), lean=(33, 0, 0), sp=(3, 0, 0), ch=(-4, 0, 0), nk=(-22, -3, 0), hd=(-6, -6, 0), la=(.165, .030, .100), ra=(.160, -.010, .096), lf=(24, 26, 0), rf=(18, 28, 0), lt=-24, rt=-18, lk=(.8, -1, 0), rk=(.8, -1, 0), tank=(-52, 0, 0), **wings(30, 0))
UP = pose(G, hip=(0, -.010, .060), lean=(9, 0, 0), sp=(-7, 0, 0), ch=(-9, 0, 0), nk=(0, -3, 0), hd=(-14, -6, 0), la=(.090, .075, .118), ra=(.098, .040, .096), lf=(64, 8, 0), rf=(58, 10, 0), lt=14, rt=14, lk=(.4, -1, 0), rk=(.4, -1, 0), lw=0, rw=0,
          L=('hang', (.275, .060, .520), dict(f=(.30, .20, -1), p=(-.6, .75, 0), e=(1, .3, .2), c=-.25)), R=('hang', (.265, .030, .515), dict(f=(.25, .10, -1), p=(-.6, .75, 0), e=(1, .3, .2), c=-.25)),
          l=small((.185, -.060, .530), (.3, -.1, -1), c=0), r=small((.175, -.080, .520), (.2, -.1, -1), c=0), tank=(8, 0, 0), puff=.1, ear=(18, 0), **wings(-40, 10, -14))
AIR = pose(G, hip=(0, .010, .030), lean=(24, 0, 0), sp=(9, 0, 0), ch=(5, 0, 0), nk=(-20, -5, 0), hd=(4, -10, 0), la=(.135, -.075, .285), ra=(.120, -.165, .345), lf=(34, 18, 0), rf=(16, 18, 0), lt=14, rt=10, lk=(.80, -1, .45), rk=(.80, -1, .55), lw=1, rw=1,
           L=('hang', (.285, -.215, .665), dict(f=(.22, -.95, -.30), p=(-.70, -.10, -.60), e=(1, .40, .40), c=-.08)), R=('hang', (.262, -.240, .700), dict(f=(.08, -1, -.15), p=(-.70, -.10, -.65), e=(1, .40, .40), c=.02)),
           l=small((.150, -.150, .585), (-.1, -.8, -.6), c=.3), r=small((.130, -.160, .600), (-.2, -.9, -.4), c=.4), tank=(20, 0, 0), puff=.2, ear=(14, 0), Lwu=(6, 6, 0), Lwl=(4, 5, 0), Rwu=(-12, 4, 0), Rwl=(-6, 4, 0))
FALL = pose(G, hip=(0, .005, .010), lean=(9, -6, 0), sp=(6, -7, 0), ch=(8, -11, 5), nk=(2, 8, -4), hd=(19, -9, 0), la=(.150, .055, .125), ra=(.135, -.105, .185), lf=(24, 14, 0), rf=(-4, 16, 0), lt=6, rt=0, lk=(.45, -1, 0), rk=(.50, -1, .1), lw=1, rw=1,
            L=('reach', (.262, -.205, .660), dict(f=(.05, -1, -.22), p=(-.45, .10, -.9), e=(1, .35, .1), c=-.18)), R=('over', (.262, .135, .900), dict(f=(.12, -.80, .55), p=(-.15, -.55, -.85), e=(1, .35, -.35), c=.02)),
            l=small((.205, -.120, .620), (.5, -.8, -.1), (-.5, -.3, -.8), c=0), r=small((.180, -.150, .610), (.3, -.95, 0), (-.5, -.3, -.8), c=0), tank=(-34, 0, 0), puff=1.0, ear=(-16, 4), Lwu=(24, -6, 8), Lwl=(19, -5, 6), Rwu=(6, -10, 8), Rwl=(10, -8, 6))
hangs = lambda f: 1 - ease(f, 12, 20)


def spring(f, k):
    """One hard beat of the wings as she goes, then they are only a shiver."""
    a = ease(f, 14, 20)
    buzz(k, f, 6 * a, 20, 5)


add('JumpSquat', 20, [(0, key(SQUAT, hip=(0, .050, -.150), lean=(40, 0, 0), tank=(-22, 0, 0))), (5, SQUAT, 'out'), (8.4, SHOVE, 'in'), (10.4, pose(UP, tank=(-34, 0, 0), L=claw(.245, -.200), R=claw(.235, -.230), la=(.130, .060, .125), ra=(.130, .020, .112), hip=(0, 0, .030), **wings(12, 4)), 'lin'),
                          (12.4, pose(UP, tank=(-10, 0, 0)), 'lin'), (15.5, pose(UP, hip=(0, -.004, .056), lean=(15, 0, 0), sp=(-2, 0, 0), ch=(-3, 0, 0), nk=(-6, -4, 0), hd=(-7, -8, 0), tank=(16, 0, 0), ra=(.110, -.040, .200), rf=(52, 12, 0), **wings(-22, 14)), 'out'), (20, key(AIR, lw=0, rw=0), 'io')], air=True, live=spring)


def rise(f, k):
    c = TAU * f / 40
    buzz(k, f, 14, 40)
    more(k, hip=(0, 0, .006 * sin(c)), lean=(1.5 * sin(c + 1), 0, 1.5 * sin(c)), tank=(5 * sin(c - .9), 3 * cos(c), 0), la=(0, .010 * sin(c - .5), .010 * cos(c)), ra=(0, .010 * sin(c - 1.4), .010 * cos(c - .9)))
    for U, d in (('L', 0), ('R', 1.6)):
        more(k, **{U + 'at': (.004 * sin(c + d), .006 * cos(c + d), .008 * sin(c + d - .7))})
        digits(k, U, [8 * sin(c + d), 8 * sin(c + d - .8), 4 * sin(c + d - .4)])


def drop(f, k):
    """Her wings catch what they can of the air and shake with it."""
    c = TAU * f / 40
    buzz(k, f, 4.5, 40, 4)
    more(k, lean=(1.5 * sin(c), 0, 2.2 * sin(c + .6)), tank=(6 * sin(2 * c), 4 * sin(c), 0), puff=.12 * sin(5 * c), ear=(5 * sin(4 * c), 0), la=(0, .016 * sin(c), .012 * cos(c)), ra=(0, -.016 * sin(c), -.012 * cos(c)))
    for U, d in (('L', 0), ('R', 2.2)):
        more(k, **{U + 'at': (.008 * sin(c + d), .006 * cos(c + d), .010 * sin(c + d - .6)), U + 'wl': (4 * sin(5 * c + d), 0, 0)})
        digits(k, U, [9 * sin(2 * c + d), 9 * sin(2 * c + d - .9), 0])


add('Air', 40, [(0, AIR)], loop=True, air=True, live=rise)
add('Fall', 40, [(0, FALL)], loop=True, air=True, live=drop)

TOUCH = pose(FALL, hip=(0, .010, -.030), lean=(14, 0, 0), la=G['la'], ra=G['ra'], lf=G['lf'], rf=G['rf'], lw=0, rw=0, lt=0, rt=0, hd=(12, -10, 0), tank=(-44, 0, 0))
GIVE = pose(SQUAT, hip=(0, .050, -.140), lean=(37, 0, 0), sp=(8, 0, 0), ch=(4, 0, 0), nk=(-22, -4, 0), hd=(7, -10, 0), la=G['la'], ra=G['ra'], lf=G['lf'], rf=G['rf'], lk=(.8, -1, 0), rk=(.8, -1, 0), tank=(-62, 0, 0), puff=.7, **wings(34, -6),
            L=('floor', (.290, -.190, .300), dict(f=(.25, -.45, -1), p=(-.35, .85, -.3), e=(1, .45, .35), c=-.2, w=1)), R=('floor', (.275, -.225, .270), dict(f=(.25, -.45, -1), p=(-.35, .85, -.3), e=(1, .45, .35), c=-.2, w=1)))
FOUR = pose(SQUAT, hip=(0, .062, -.195), lean=(50, 0, 0), nk=(-33, -4, 0), hd=(2, -12, 0), la=G['la'], ra=G['ra'], lf=G['lf'], rf=G['rf'], lk=(.95, -.85, .1), rk=(.95, -.85, .1), L=claw(.250, -.235), R=claw(.235, -.275), tank=(-40, 0, 0), puff=.2, **wings(6, 14))
THUD = key(FOUR, hip=(0, .040, -.182), lean=(46, 0, 0), sp=(12, 0, 0), tank=(34, 0, 0), puff=0, hd=(3, -13, 0), **wings(-10, 16))
RISE = pose(G, hip=(0, .034, -.096), lean=(24, 0, 0), sp=(9, 0, 0), ch=(4, 0, 0), nk=(-16, -4, 0), hd=(1, -14, 0), L=('hang', (.325, -.120, .560), dict(f=(.45, -.45, -1), p=(-.75, -.60, 0), e=(1, .55, .25), c=.10)), R=('hang', (.305, -.150, .550), dict(f=(.30, -.40, -1), p=(-.75, -.60, 0), e=(1, .55, .25), c=.14)), tank=(-14, 0, 0))
TALL = key(G, hip=(0, .024, -.040), lean=(9, 0, 0), sp=(2, 0, 0), ch=(-3, 0, 0), nk=(1, -4, 0), hd=(1, -14, 0), puff=.6, tank=(4, 0, 0), **wings(6, -4))
# (the claw she held back over her shoulder comes round in front and down: it is the last hand to the floor)
SLAM = key(TOUCH, hip=(0, .026, -.080), lean=(25, 0, 0), sp=(7, 0, 0), ch=(8, 4, 0), nk=(-10, 0, 0), hd=(9, -10, 0), tank=(-54, 0, 0), L=('floor', (.280, -.260, .440), dict(f=(.15, -.75, -.7), p=(-.35, .55, -.7), e=(1, .45, .35), c=-.2, w=1)), R=('over', (.290, -.215, .800), dict(f=(.10, -1, -.10), p=(-.3, .1, -.95), e=(1, .35, .10), c=-.15)))
add('Land', 38, [(0, TOUCH), (1.6, SLAM, 'lin'), (3.4, key(GIVE, R=('floor', (.285, -.290, .400), dict(f=(.20, -.80, -.6), p=(-.35, .55, -.7), e=(1, .45, .35), c=-.2, w=1))), 'lin'), (5, FOUR, 'out'), (7, key(FOUR, hip=(0, .064, -.200), tank=(-12, 0, 0)), 'in'), (9.5, THUD, 'lin'), (13, key(FOUR, hip=(0, .056, -.186), tank=(-4, 0, 0), puff=0, **wings(0, 12)), 'out'), (21, RISE), (29, TALL, 'io'), (38, G)])

STATES = {'idle': 'Idle', 'walk': 'Walk', 'run': 'Run', 'jumpSquat': 'JumpSquat', 'air': 'Air', 'fall': 'Fall', 'land': 'Land'}
