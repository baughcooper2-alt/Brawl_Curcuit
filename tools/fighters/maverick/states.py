"""Maverick's states: his stance and how he gets about. What each is meant to say: docs/maverick-motion.md.
How a key pose reads: kit/motion.py; his wings, load and still head: gear.py.

Two habits run through all of it. His head keeps still while he rocks under it. The crate is late, and lands on him."""
import numpy as np

import gear
from anatomy import *
from motion import STYLES, base, clip, key
from poser import M, Pad, eul, in_chest, pose, rx, step, toe_bend

TAU = 2 * np.pi
sin, cos = np.sin, np.cos
_u = unit(WRIST - SHOULDER)
POLE = unit((ELBOW - SHOULDER) - _u * (_u @ (ELBOW - SHOULDER)))                      # the way his elbow sticks out as he stands
STYLES.update({                 # fingers point, palm faces, elbow sticks out, curl
    'hang': (tuple(ARM), tuple(PALM), tuple(POLE), 0.0),                              # the reference's: feathers hanging, loose
    'fuse': ((0.10, 0.80, 0.55), (-0.75, 0.35, -0.55), (0.90, -0.38, 0.28), 0.12),    # over his shoulder to the fuse behind him
    'tips': ((-0.10, -0.52, 0.85), (-0.25, 0.80, 0.45), (0.95, 0.20, -0.45), 0.0),    # a finger held up in front of his beak
    'swing': ((0.40, -0.88, 0.05), (-0.85, -0.40, -0.10), (0.75, 0.62, -0.20), 0.05), # on its way up, in front of him
    'rise': ((0.10, 0.35, 0.95), (-0.95, -0.10, 0.15), (0.80, -0.35, 0.25), 0.10),    # past his ear, elbow leading
    'back': ((0.35, 0.10, 0.95), (-0.85, 0.30, 0.20), (0.75, 0.40, -0.55), 0.10),     # and down again
    'over': ((0.40, -0.90, 0.15), (-0.72, -0.38, 0.58), (0.75, 0.62, -0.25), 0.15),   # turning over as it drops from his beak
})
C = {}
B = base()
at = lambda x=0, y=0, z=0: tuple(WRIST + A(x, y, z))

# --- the stance: the reference's A-pose, eased: his weight on his right leg, the left foot ahead, chest out, wings hanging like a gunslinger's hands ----------
G = key(B, hip=(-.010, .004, -.016), lean=(1, -5, -2.0), sp=(-2, -1, 1.0), ch=(-3, -2, 1.5), nk=(3, 2, 0), hd=(0, 0, 0),
        L=('hang', at(.012, -.022, .012), {}), R=('hang', at(.004, .018, .004), {}), Lq=(4, 7, 11, 8), Rq=(7, 11, 16, 12), still=.7,
        la=(.146, -.004, .080), lf=(0, 4, 0), lk=(.30, -1, 0), ra=(.140, .046, .080), rf=(0, 10, 0), rk=(.42, -1, 0))
S = lambda **k: key(G, **k)
STAND = {n: G[n] for n in ('la', 'lf', 'lk', 'lw', 'lt', 'ra', 'rf', 'rk', 'rw', 'rt')}


def add(name, total, keys, **kw):
    C['Maverick_' + name] = clip(total, keys, **kw)


def cyc(u, *pts):
    """A loop's curve through (phase 0..1, value) points, level at each: the uneven beat a sine can't give."""
    u = u % 1.0
    P = [(pts[-1][0] - 1, pts[-1][1]), *pts, (pts[0][0] + 1, pts[0][1])]
    for (a, x), (b, y) in zip(P, P[1:]):
        if a <= u <= b:
            k = (u - a) / (b - a)
            return x + (y - x) * k * k * (3 - 2 * k)


def ease(f, a, b):
    """0 before frame a, 1 after frame b."""
    k = np.clip((f - a) / (b - a), 0, 1)
    return k * k * (3 - 2 * k)


def bump(f, a, top, b):
    """0, up to 1 at frame top, and back to 0 at frame b."""
    return ease(f, a, top) * (1 - ease(f, top, b))


def both(*lives):
    def live(f, k):
        for q in lives:
            q(f, k)
    return live


# =====================================================================================================================
# Standing
# =====================================================================================================================
N_IDLE = 300
breath = lambda f, late=0: cyc((f - late) / 112, (.04, 0.0), (.44, 1.0), (.56, .94), (.90, 0.0))      # in, held a moment, let go


def drum(f, first, gap, deep, order=(0, 1, 2, 3), wide=15):
    """His feathers tapping one after another."""
    q = np.zeros(4)
    for i, n in enumerate(order):
        a = first + i * gap
        q[n] = deep * bump(f, a, a + wide * .42, a + wide)
    return q


def idle(f, k):
    """Two breaths; a quick look aside, held dead still, and back; his feathers drum on nothing; then he hitches the crate up and it lands on him."""
    done = 1 - ease(f, 205, 224)                                                        # (the breath is held for the hitch)
    b, late, soft = (breath(f, d) * done for d in (0, 5, 11))
    side = sin(TAU * f / N_IDLE - .9)
    k['hip'] = k['hip'] + A(.009 * side, .002 * b, .005 * b - .003)
    k['lean'] = k['lean'] + A(-.6 * b, 0, 1.0 * side)
    k['sp'] = k['sp'] + A(-1.3 * b, 0, -.5 * side)
    k['ch'] = k['ch'] + A(-3.4 * late, 1.0 * sin(TAU * f / N_IDLE + .5), -.6 * side)
    k['nk'] = k['nk'] + A(2.6 * soft, 0, 0)
    k['puff'] = k['puff'] + .22 * soft
    for h, d in (('L', 7), ('R', 10)):
        q = breath(f, d) * done
        k[h + 'at'] = k[h + 'at'] + A(.010 * q, -.003 * q, .013 * q - .004)
        k[h + 'sp'] = k[h + 'sp'] + 3.0 * q
    # the look: birds turn their heads in jumps, and between them the head does not move at all
    look = ease(f, 78, 84) - ease(f, 150, 157)
    k['hd'] = k['hd'] + A(1.5 * look - 2.2 * bump(f, 212, 222, 246), -17 * look, -5 * look)
    k['nk'] = k['nk'] + A(0, -7 * look, 0)
    k['Rq'], k['Lq'] = k['Rq'] + drum(f, 158, 5, 34) + drum(f, 181, 4, 24), k['Lq'] + drum(f, 24, 6, 12)


DIP = S(hip=(-.010, .010, -.050), lean=(7, -5, -2.0), sp=(3, -1, 1), ch=(5, -2, 1.5), nk=(-6, 2, 0), hd=(2, 0, 0), reach=-.010, L=('hang', at(.004, .004, -.012), dict(c=.18)), R=('hang', at(-.002, .040, -.018), dict(c=.22)), Lq=(4, 7, 11, 8), Rq=(7, 11, 16, 12))
HEAVE = S(hip=(-.008, -.008, .000), lean=(-3, -5, -2.0), sp=(-5, -1, 1), ch=(-9, -2, 1.5), nk=(8, 2, 0), hd=(-2, 0, 0), reach=.006, crup=.010, L=('hang', at(.022, -.010, .046), dict(c=.30)), R=('hang', at(.016, .026, .040), dict(c=.34)), Lq=(4, 7, 11, 8), Rq=(7, 11, 16, 12))
LANDS = S(hip=(-.012, .008, -.036), lean=(4, -5, -2.0), sp=(1, -1, 1), ch=(2, -2, 1.5), nk=(-2, 2, 0), L=('hang', at(.016, -.018, .004), dict(c=.06)), R=('hang', at(.008, .022, -.004), dict(c=.06)))
add('Idle', N_IDLE, [(0, G), (206, G), (219, DIP, 'io'), (225, key(DIP, hip=(-.010, .010, -.053)), 'io'), (234, HEAVE, 'io'), (237, key(HEAVE, hip=(-.008, -.008, -.002)), 'io'), (243, key(LANDS, hip=(-.012, .007, -.028), lean=(2, -5, -2.0)), 'in'), (247, LANDS, 'out'), (256, S(hip=(-.010, .003, -.013), ch=(-4, -2, 1.5)), 'io'), (272, G, 'io')], loop=True, live=idle)

# A fuse behind him spits. He goes still, looks at it out of the corner of his eye, pinches it out over his shoulder, and blows on his fingertips.
STOP = S(hip=(-.010, .004, -.012), sp=(-3, -1, 1), ch=(-5, -2, 1.5), nk=(4, 2, 0), L=('hang', at(.018, -.026, .018), dict(c=0)), Lq=(-6, -6, -6, -4), Rq=(-6, -6, -6, -4), Lsp=9, Rsp=9, still=.9)
LIFT = S(hip=(.004, .004, -.016), lean=(0, -7, 2), sp=(-1, -3, 2), ch=(-3, -6, 3), nk=(3, 5, 0), hd=(0, -3, 0), R=('rise', (.335, -.030, .690), {}), Rq=(0, 14, 24, 6), still=.9)
SWING = S(hip=(-.002, .004, -.018), lean=(1, -6, 0), sp=(-1, -2, 1.5), ch=(-3, -4, 2), nk=(3, 4, 0), hd=(0, -2, 0), R=('swing', (.330, -.105, .515), {}), Rq=(0, 14, 24, 6), still=.9)
OVER = S(hip=(.012, .000, -.018), lean=(-1, -9, 4), sp=(-2, -5, 3), ch=(-4, -10, 5), nk=(4, 9, -3), hd=(1, -5, 2), R=('fuse', (.246, .070, .735), {}), Rq=(-4, 10, 30, -8), Rsp=8, still=.9)
PINCH = key(OVER, ch=(-5, -11, 5), Rq=(24, 34, 44, 30), Rsp=0)
TIPS = S(hip=(-.004, .014, -.024), lean=(7, 8, -2), sp=(3, 5, 0), ch=(3, 9, 0), nk=(-15, -14, 0), hd=(6, -9, -4), R=('tips', (.128, -.212, .545), {}), Rq=(-4, 46, 66, 34), still=.4)
FILL = key(TIPS, hip=(-.004, .022, -.016), lean=(3, 8, -2), ch=(-3, 10, 0), nk=(-6, -14, 0), hd=(0, -9, -4), puff=1.0, pouch=(-6, 0))
BLOW = key(TIPS, hip=(-.004, .002, -.030), lean=(11, 7, -2), ch=(7, 8, 0), nk=(-20, -13, 0), hd=(12, -10, -4), puff=-.6, pouch=(10, 0), Rq=(-14, 40, 60, 28))
FLICK = S(hip=(-.010, .002, -.020), ch=(-2, 0, 1.5), nk=(3, 0, 0), hd=(1, -5, -2), R=('hang', at(.040, -.060, .070), dict(c=.35)), Rq=(20, 24, 28, 14))
PROUD = S(hip=(-.012, .000, -.010), lean=(-1, -5, -2), sp=(-3, -1, 1), ch=(-7, -2, 1.5), nk=(5, 2, 0), hd=(-3, 0, 0), R=('hang', at(.018, .014, .008), dict(c=0)), Rq=(-8, -6, -2, -6), Rsp=10, puff=.2)


def sparking(f, k):
    """The lit fuse jumps about until he has it; his other hand drums once while the smoke clears."""
    if f < 90:
        a = bump(f, 8, 14, 96)
        k['Rfu'] = k['Rfu'] + A(9 * sin(f * 1.9) + 5 * sin(f * 3.1), 8 * sin(f * 2.3 + 1)) * a
    k['Rfu'] = k['Rfu'] + A(26, -14) * bump(f, 84, 90, 100)
    k['Lq'] = k['Lq'] + drum(f, 40, 5, 26) + drum(f, 208, 5, 14)
    b = .5 - .5 * cos(TAU * max(0, f - 176) / 76)
    k['ch'], k['puff'] = k['ch'] + A(-1.6 * b, 0, 0), k['puff'] + .10 * b


add('IdleFidget', 252, [(0, G), (10, G), (15, STOP, 'out'), (44, STOP), (55, SWING, 'in'), (66, LIFT, 'lin'), (78, OVER, 'out'), (86, OVER), (90, PINCH, 'in'), (103, key(PINCH, ch=(-5, -12, 5.5))), (114, key(LIFT, R=('back', (.325, -.040, .690), {}), Rq=(20, 30, 40, 22)), 'in'),
    (128, TIPS, 'out'), (134, TIPS), (147, FILL, 'io'), (151, FILL), (158, BLOW, 'io'), (170, key(BLOW, puff=-.35, hd=(7, -20, -5)), 'out'), (178, S(hip=(-.007, .006, -.026), lean=(4, 2, -2), sp=(1, 2, 1), ch=(1, 4, 1), nk=(-5, -7, 0), hd=(4, -7, -3), R=('over', (.250, -.190, .500), {}), Rq=(4, 30, 42, 20)), 'io'), (185, FLICK, 'lin'), (191, key(FLICK, R=('hang', at(.052, -.010, .030), dict(c=0)), Rq=(-14, -12, -10, -10), Rsp=12), 'out'), (204, PROUD, 'io'), (228, PROUD), (252, G)], live=sparking)


# =====================================================================================================================
# Getting about
# =====================================================================================================================
class Sole(Pad):
    """His foot over the floor. Coming off it, his long toes lie still and the foot folds up about the joint inside them: about the sole under that joint, as the kit has it, the toes creep."""

    def at(self, ahead, pitch, lift=0.0):
        if pitch <= 0:
            return super().at(ahead, pitch, lift)
        b, h, c, s = ANKLE[1] - FOOT[1], ANKLE[2] - FOOT[2], cos(np.radians(pitch)), sin(np.radians(pitch))
        return ahead + b - b * c + h * s, FOOT[2] + h * c + b * s + lift


SOLE = Sole(*gear.FOOT)
TIPS_ = [t - FOOT - A(0, 0, .021) for _, t in TOES.values()]


def lowest(p, s):
    """How far the lowest part of a foot hangs under its ankle: heel, ball or a toe's tip, bent and curled as they are."""
    F, m = eul(p['foot' + s]), M[s]
    T = F @ rx(p['toes' + s] + p['grip' + s])
    J = FOOT - ANKLE
    return min((F @ (J * m))[2] + min((T @ (q * m))[2] for q in TIPS_), (F @ ((HEEL - ANKLE - A(0, 0, .030)) * m))[2], (F @ ((J - A(0, 0, .034)) * m))[2])


def feet(p, t, duty, stride, land, off, lift, x=.128, toe_out=0, knee=.35, mid=0.0, flop=0.0, clear=.012, kick=0.0, **kw):
    """Big flat feet: the toes come down last and slap, and hang as the foot swings, clear of the floor all the way."""
    for s, m, o in (('.l', 1, 0.0), ('.r', -1, .5)):
        u = (t + o) % 1.0
        y, z, pt = step(SOLE, u, duty, stride, land, off, lift, **kw)
        k = np.clip((u - duty) / (1 - duty), 0, 1)
        p['foot' + s] = A(pt, toe_out * m, 0)
        p['toes' + s] = toe_bend(pt, u, duty)
        p['grip' + s] = flop * (sin(np.pi * min(1, k * 1.25)) - 1.1 * bump(k, .62, .90, 1.0))
        z += kick * sin(np.pi * min(1, k / .55)) ** 2
        if k > 0:                                                                        # (a soft floor under the swing, not a shelf it bumps along)
            room = z + lowest(p, s) - clear * sin(np.pi * k) ** .5
            z += .5 * (np.hypot(room, .010 * sin(np.pi * k)) - room)
        p['ankle' + s] = A(x * m, ANKLE[1] - mid - y, z)
        p['knee' + s] = A(knee * m, -1, 0)


def arm(p, s, at_, fingers, palm, elbow, curl, q=(0, 0, 0, 0), spread=0.0):
    m = M[s]
    p['hand' + s] = in_chest(p, A(*at_) * m)
    for n, v in (('fingers', fingers), ('palm', palm), ('elbow', elbow)):
        p[n + s] = in_chest(p, A(*v) * m, True)
    p['curl' + s], p['q' + s], p['spread' + s] = curl, A(*q), spread


def gait(name, frames, travel, fn, still):
    """A loop drawn as a function of its phase; what hangs trails as it does in a clip made of key poses, and his head keeps still."""
    made = {}

    def build():
        ps = [fn(i / frames) for i in range(frames)]
        ks = [dict(hip=p['hips'], lean=p['hips_r'], sp=p['spine'], ch=p['chest'], hd=p['head'], turn=A(0, 0, 0), Lwa=p['wa.l'], Rwa=p['wa.r']) for p in (*ps, ps[0])]
        own = gear.swing(None, ks, *(np.array(v) for v in ([k['lean'][0] for k in ks], [k['lean'][1] for k in ks], [k['hip'][2] * 100 for k in ks], [k['lean'][0] + k['ch'][0] for k in ks])), False)
        for f, (k, p) in enumerate(zip(ks, ps)):
            own(f, k, p)
        gear.steady([*ps, ps[0]], [still] * (frames + 1), True)
        return ps

    def pose_at(t):
        if 'p' not in made:
            made['p'] = build()
        return made['p'][int(round(t * frames)) % frames]
    C['Maverick_' + name] = (frames / 60, travel, True, pose_at)


WALK_N, WALK_STRIDE, WALK_DUTY = 36, .250, .60
DROP = lambda u: cyc(u, (.16, 1.0), (.62, -1.0), (.90, -.35))                           # the body: dropped flat on the new foot, up over it, and tipped off


def walk(t):
    """All of him goes over each foot in turn, and the wing on the other side goes out to save it. His head has nothing to do with it."""
    p = pose()
    c, u = TAU * t, 2 * t
    feet(p, t, WALK_DUTY, WALK_STRIDE, -15, 30, .058, x=.118, toe_out=7, knee=.42, flop=18, clear=.012, hold=.42, swing_pitch=12, carry=.35)
    over, late = cyc(t, (.27, 1.0), (.77, -1.0)), cyc(t - .07, (.27, 1.0), (.77, -1.0))    # (+1: on his left foot)
    sink = DROP(u)
    p['hips'] = A(.040 * over, .006, -.032 - .013 * sink)
    p['hips_r'] = A(7 + 1.5 * sink, -13 * cos(c - .15), 9.5 * over)
    p['spine'] = A(1, 4 * cos(c - .5), -1.5 * late)
    p['chest'] = A(-2 + 2.5 * DROP(u - .10), 11 * cos(c - .6), 1.0 * late)
    p['neck'] = A(-4, 0, 0)
    p['head'] = A(1.5 + 1.0 * DROP(u - .14), -1.5 * cos(c - .4), 1.6 * late)
    for s, m, o in (('.l', 1, .5), ('.r', -1, 0.0)):
        out = cyc(t + o - .05, (.27, 1.0), (.77, -1.0)) * .5 + .5                       # (1: he is over the other foot, and this one is out)
        fan = cyc(t + o - .13, (.27, 1.0), (.77, -1.0)) * .5 + .5
        ahead = cos(c + (0 if m > 0 else np.pi) - .5)                                   # (it swings with the other leg)
        arm(p, s, WRIST + A(.010 + .052 * out, .030 * ahead - .010, .004 + .062 * out), ARM + A(.62 * fan, .18 * ahead, .34 * fan), PALM + A(0, 0, -.55 * fan), POLE, 0.0, q=(8 - 14 * fan, 12 - 18 * fan, 18 - 24 * fan, 10 - 16 * fan), spread=2 + 12 * fan)
    return p


gait('Walk', WALK_N, WALK_STRIDE / WALK_DUTY, walk, .80)

RUN_N, RUN_STRIDE, RUN_SPEED = 22, .260, .0710                                           # (1.42 of the game's units a frame, a metre being 20 of them)
RUN_TRAVEL = RUN_SPEED * RUN_N
RUN_DUTY = RUN_STRIDE / RUN_TRAVEL
BEAT = lambda t: cyc(t, (.02, 1.0), (.36, -1.0), (.52, -.72))                           # one stroke down over the first step, up again over the second


def run(t):
    """A take-off that never quite leaves: a slap, a wing beat that carries him, a second slap while the wings come up, and again. The beak is a gunsight."""
    p = pose()
    c = TAU * t
    feet(p, t, RUN_DUTY, RUN_STRIDE, -10, 46, .040, x=.096, toe_out=3, knee=.28, mid=.036, flop=24, clear=.030, kick=.085, hold=.25, swing_pitch=66, carry=.60)
    high = cyc(t, (.075, -1.0), (.34, 1.0), (.575, -.85), (.82, .62))                    # (the step the stroke carries is the long one)
    soft = cyc(t - .05, (.075, -1.0), (.34, 1.0), (.575, -.85), (.82, .62))
    over = cyc(t, (.08, 1.0), (.58, -1.0))
    p['hips'] = A(.012 * over, .020, .020 + .048 * high)
    p['hips_r'] = A(39 - 6.0 * soft, -15 * cos(c - .1), 4.5 * over)
    p['spine'] = A(3, 5 * cos(c - .4), -1.5 * over)
    p['chest'] = A(1 - 4.0 * soft, 10 * cos(c - .5), -1.5 * over)
    p['neck'] = A(-14, 0, 0)
    p['reach'] = .020
    p['head'] = A(5 - 2.0 * soft, 0, 0)
    for s, o in (('.l', 0.0), ('.r', .018)):
        a, b = BEAT(t - o), BEAT(t - o - .06)
        going = BEAT(t - o + .03) - BEAT(t - o - .03)                                    # (- while they are driven down)
        p['wg' + s] = 1.0
        p['wa' + s] = A(9 + 55 * a, 18 + 6 * a, 2 + 62 * b, 30 + 6 * b, 12 + 22 * going, .04 + .40 * max(0.0, going))
        arm(p, s, WRIST, ARM, PALM, POLE, 0.0)
    return p


gait('Run', RUN_N, RUN_TRAVEL, run, .60)

# =====================================================================================================================
# In the air: his own place. Wings
# =====================================================================================================================
wings = lambda up, back, fup, fback, pitch=0, fold=0, fx=0, r=None: dict(Lwg=1, Rwg=1, Lfx=fx, Rfx=fx, Lwa=(up, back, fup, fback, pitch, fold), Rwa=r or (up, back, fup, fback, pitch, fold))
TRAIL = dict(la=(.098, .075, .082), lf=(58, -4, 0), lw=1, lk=(.30, -1, 0), ra=(.094, .040, .100), rf=(52, -4, 0), rw=1, rk=(.30, -1, 0), grip=8)
AIR = S(hip=(0, .040, .020), lean=(52, 0, 0), sp=(-5, 0, 0), ch=(-8, 0, 0), nk=(-22, 0, 0), hd=(1, 0, 0), reach=.022, **TRAIL, **wings(18, 10, 10, 24, 10))
FALL = S(hip=(0, 0, .012), lean=(4, 0, 0), sp=(1, 0, 0), ch=(-4, 0, 0), nk=(4, 0, 0), hd=(12, 0, 0), jaw=9, puff=.85, crup=.012, pouch=(-7, 0),
         la=(.150, -.050, .108), lf=(-16, 8, 0), lw=1, lk=(.45, -1, .1), ra=(.146, -.014, .126), rf=(-8, 10, 0), rw=1, rk=(.45, -1, .1), grip=-16, **wings(50, 6, 40, 14, 8, .06, 10))
SQ = S(hip=(0, .030, -.112), lean=(29, 0, 0), sp=(9, 0, 0), ch=(8, 0, 0), nk=(-22, 0, 0), hd=(8, 0, 0), reach=-.020, pouch=(6, 0), **wings(64, 24, 76, 34, 12, .18))
UP = S(hip=(0, -.004, .036), lean=(14, 0, 0), sp=(-6, 0, 0), ch=(-10, 0, 0), nk=(-8, 0, 0), hd=(-15, 0, 0), reach=.030, la=(.100, .058, .074), lf=(58, 0, 0), lw=1, ra=(.098, .042, .070), rf=(56, 0, 0), rw=1, grip=14, **wings(-52, 12, -48, 22, -18, 0))
# (the squat's three frames in the game are the first 8.4 of these)
add('JumpSquat', 20, [(0, key(SQ, hip=(0, .018, -.060), lean=(16, 0, 0), hd=(4, 0, 0), **wings(34, 14, 40, 20, 6, .45))), (5.4, SQ, 'out'), (8.4, key(SQ, hip=(0, .004, -.040), lean=(12, 0, 0), sp=(2, 0, 0), ch=(0, 0, 0), nk=(-12, 0, 0), hd=(-6, 0, 0), reach=.010, **wings(6, 6, 44, 14, -20, 0)), 'in'),
    (11.5, UP, 'lin'), (14.5, key(UP, hip=(0, -.002, .034), lean=(26, 0, 0), hd=(-9, 0, 0), **wings(-42, 10, -60, 26, -6, .25))), (20, AIR)], air=True)


def soar(n, much):
    """Long and still: one slow stroke, the tips a moment after the arms, hardly anything else."""
    def live(f, k):
        c = TAU * f / n
        for U, o in (('L', 0.0), ('R', .12)):
            k[U + 'wa'] = k[U + 'wa'] + A(8 * sin(c - o), 2 * cos(c - o), 11 * sin(c - .55 - o), 3 * cos(c - .55 - o), 5 * cos(c - o), .10 * max(0, cos(c - o))) * much
        k['hip'] = k['hip'] + A(0, 0, -.007 * sin(c - .5)) * much
        k['lean'] = k['lean'] + A(1.5 * sin(c + .6), 0, 2.0 * sin(c + 1.2)) * much
        k['la'], k['ra'] = k['la'] + A(0, .010, .006) * sin(c - 1.2) * much, k['ra'] + A(0, .010, .006) * sin(c - 1.9) * much
    return live


add('Air', 60, [(0, AIR)], loop=True, air=True, live=soar(60, 1.0))


def sink_in(f, k):
    """The air holds him up by the wings: they tremble, the feather ends most; the pouch is a second parachute."""
    c = TAU * f / 48
    for U, o in (('L', 0.0), ('R', 1.9)):
        k[U + 'wa'] = k[U + 'wa'] + A(3 * sin(c + o), 0, 4 * sin(c + o - .7), 0, 2 * sin(2 * c + o), .03 * sin(c + o))
        k[U + 'fx'] = k[U + 'fx'] + 3.5 * sin(4 * c + o) + 2 * sin(6 * c + 2 * o)
    k['lean'] = k['lean'] + A(1.2 * sin(c), 0, 3.0 * sin(c + .4))
    k['puff'], k['jaw'] = k['puff'] + .16 * sin(4 * c + 1), k['jaw'] + 1.2 * sin(4 * c)
    k['crup'] = k['crup'] + .003 * sin(3 * c)
    k['la'], k['ra'] = k['la'] + A(0, .012 * sin(2 * c), .008 * sin(2 * c + 1)), k['ra'] - A(0, .012 * sin(2 * c), .008 * sin(2 * c + 1))


add('Fall', 48, [(0, FALL)], loop=True, air=True, live=sink_in)
# one huge stroke: the wings meet over his head and are driven down past his feet
GATHER = S(hip=(0, .010, -.020), lean=(24, 0, 0), sp=(8, 0, 0), ch=(8, 0, 0), nk=(-14, 0, 0), hd=(2, 0, 0), reach=-.016, la=(.130, -.040, .170), lf=(10, 6, 0), lw=1, lk=(.6, -1, .1), ra=(.126, -.020, .180), rf=(14, 6, 0), rw=1, rk=(.6, -1, .1), grip=26, **wings(76, 4, 86, 6, 12, .16))
DRIVE = key(UP, hip=(0, -.012, .044), lean=(6, 0, 0), sp=(-9, 0, 0), ch=(-15, 0, 0), nk=(-4, 0, 0), hd=(-24, 0, 0), **wings(-60, -6, -62, -2, -24, 0))
add('DoubleJump', 30, [(0, key(GATHER, lean=(30, 0, 0), **wings(44, 12, 34, 22, 10, .45))), (4, GATHER, 'out'), (6.5, key(GATHER, hip=(0, .004, -.014), lean=(14, 0, 0), sp=(2, 0, 0), ch=(0, 0, 0), hd=(-4, 0, 0), **wings(46, 0, 72, 4, -18, 0)), 'in'), (10, key(DRIVE, **wings(-44, -6, -46, -2, -24, 0)), 'lin'), (13.5, key(DRIVE, hip=(0, -.006, .046), **wings(-64, -10, -74, -4, -10, .08)), 'out'),
    (20, key(AIR, lean=(36, 0, 0), hd=(-7, 0, 0), **wings(-8, 10, -26, 28, 10, .42))), (26, key(AIR, lean=(56, 0, 0), hd=(4, 0, 0), **wings(25, 10, 20, 22, 12, .05))), (30, AIR)], air=True)

# feet; wings shut; then the crate comes down on him; then he hitches it up
REACH = S(hip=(0, .004, -.022), lean=(7, 0, 0), ch=(-2, 0, 0), nk=(2, 0, 0), hd=(10, 0, 0), jaw=5, puff=.5, crup=.014, **wings(38, 10, 42, 22, 12, .15, 8))
FLAT_ = S(hip=(0, .016, -.078), lean=(17, 0, 0), sp=(4, 0, 0), ch=(4, 0, 0), nk=(-10, 0, 0), hd=(8, 0, 0), crup=.016, reach=-.004, **wings(8, 6, 0, 18, -6, .35, 0))
CRUSH = S(hip=(0, .030, -.112), lean=(28, 0, 0), sp=(9, 0, 0), ch=(9, 0, 0), nk=(-20, 0, 0), hd=(12, 0, 0), crup=-.004, reach=-.020, puff=-.3, L=('hang', at(.058, -.060, .060), dict(c=.05)), R=('hang', at(.060, -.030, .050), dict(c=.05)), Lsp=12, Rsp=12)
add('Land', 36, [(0, REACH), (3, FLAT_, 'out'), (4.5, key(FLAT_, hip=(0, .018, -.082), Lwg=.55, Rwg=.55), 'lin'), (7.5, key(CRUSH, Lwg=0, Rwg=0), 'in'), (10, key(CRUSH, hip=(0, .031, -.116)), 'out'),
    (18, S(hip=(-.004, .010, -.040), lean=(9, -2, -1), sp=(1, 0, 0), ch=(1, 0, 1), nk=(-6, 0, 0), hd=(5, 0, 0), L=('hang', at(.020, -.034, .010), dict(c=.22)), R=('hang', at(.012, .010, .004), dict(c=.22)))),
    (24, S(hip=(-.010, -.004, -.002), lean=(-2, -5, -2), sp=(-4, -1, 1), ch=(-7, -2, 1.5), nk=(6, 2, 0), hd=(-2, 0, 0), crup=.006, L=('hang', at(.024, -.014, .040), dict(c=.26)), R=('hang', at(.016, .022, .034), dict(c=.28))), 'io'), (29, S(hip=(-.010, .006, -.028), lean=(3, -5, -2), ch=(0, -2, 1.5)), 'in'), (36, G, 'out')])

STATES = {'idle': 'Idle', 'idleFidget': 'IdleFidget', 'walkSlow': 'Walk', 'run': 'Run', 'jumpSquat': 'JumpSquat', 'air': 'Air', 'djump': 'DoubleJump', 'fall': 'Fall', 'land': 'Land'}
