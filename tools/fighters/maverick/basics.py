"""What every move of Maverick's is built from. On the ground his head goes first and the crate catches up with him; in the air one long line, and one thing moves at a time.
Angles are his own (+ yaw: to his left). L and R arms are both in left-hand numbers. Clips run in the move's own frames (moves.py), so a blow lands where the table says."""
import numpy as np

from anatomy import *
from moves import M as MOVES, impact
from effects import TRAILS
from motion import EASE, STYLES, at as at_key, key, mix
from states import (AIR, C, CRUSH, DIP, FALL, G, GATHER, HEAVE, S, STAND, TAU, TRAIL, UP, add, at, both, bump, cos, cyc, drum, ease, sin, sink_in, soar, wings)  # noqa: F401

CLIP_OF = {}                                                                            # move: (clip, where in it the blow lands)
STYLES.update({                 # fingers point, palm faces, elbow sticks out, curl
    'flung': ((.62, .62, -.42), (-.60, .30, -.70), (.55, .75, .10), 0.0),               # thrown back out of the way
    'cover': ((-.62, -.30, .72), (.35, .85, .20), (.95, -.10, -.35), .10),              # up in front of his face
    'ears': ((-.50, .30, .80), (-.80, .20, -.55), (.98, -.10, .15), .15),               # clapped over the sides of his head
    'hold': ((-.10, -.98, .10), (-.96, .10, .05), (.70, .45, -.55), .78),               # a stick in his fist, straight out in front
    'vest': ((-.60, -.45, -.62), (-.40, .88, -.10), (.95, .25, -.10), .70),             # taking it off his chest
    'prop': ((.35, .55, -.76), (-.30, -.55, -.75), (.60, .70, .30), 0.0),               # put down behind him
    'flat': ((.55, -.80, -.18), (0, .20, -1), (.70, .65, .20), 0.0),                    # flat on the floor
    'ball': ((-.10, -.72, -.30), (-.90, -.15, -.35), (.85, .30, -.35), .30),            # round a bomb
    'reachb': ((.05, .75, .30), (-.55, .20, -.80), (.90, -.38, .28), .25),              # over his shoulder for one
    'loose': ((.70, -.10, .30), (-.20, -.30, -.90), (.60, .60, -.30), 0.0),             # flying about by itself
    'limp': ((.25, -.30, -.92), (-.85, .35, -.10), (.70, .65, .10), .08),
    'chest': ((-.86, -.36, .30), (.05, .92, -.20), (.90, .05, -.40), .15),              # laid on his chest
    'salute': ((-.42, -.10, .90), (-.10, -.75, -.60), (.98, -.05, .10), .02),
    'thumb': ((-.25, -.95, .05), (-.95, .20, .05), (.80, .45, -.40), .95),
    'wheel': ((-.35, -.85, .35), (-.80, .20, -.45), (.90, .20, -.40), .65),
})
TURNS = np.full((len(FINGERS) + 2, 3), 1e-9)                                            # (a hand with a form of its own, however slight, is turned over whole from pose to pose: eased straight, its palm would snap round)
arm = lambda style, xyz, **o: (style, tuple(xyz), dict(dict(form=TURNS), **o))


def wing(U, up, back, fup, fback, pitch=0, fold=0, fx=0, g=1):
    """One wing (wings() does both)."""
    return {U + 'wg': g, U + 'wa': (up, back, fup, fback, pitch, fold), U + 'fx': fx}


HANDS = dict(Lwg=0, Rwg=0, Lfx=0, Rfx=0)
Q0 = dict(Lq=(4, 7, 11, 8), Rq=(7, 11, 16, 12), Lsp=0, Rsp=0)
hands = lambda k, **o: key(k, **HANDS, **o)
N = lambda **k: S(still=0, **k)                                                         # a pose of a blow: his head goes with it
A_ = lambda **k: key(AIR, still=0, **k)
GONE = {'bh', 'bz', 'th', 'tz'}


def flip(k):
    """The same pose the other way round: his left for his right."""
    o = {n: (v.copy() if isinstance(v, np.ndarray) else v) for n, v in k.items()}
    for n in k:
        if n[0] in 'LR' and n[1:] and 'LR'.replace(n[0], '') + n[1:] in k:
            v = k['LR'.replace(n[0], '') + n[1:]]
            o[n] = v.copy() if isinstance(v, np.ndarray) else v
    for a, b in ((x + y, z + y) for x, z in (('l', 'r'), ('r', 'l')) for y in 'afkwt'):
        o[a] = k[b].copy() if isinstance(k[b], np.ndarray) else k[b]
    o['hip'] = o['hip'] * A(-1, 1, 1)
    for n in ('lean', 'sp', 'ch', 'nk', 'hd', 'turn', 'crate'):
        o[n] = o[n] * A(1, -1, -1)
    o['piv'], o['off'], o['pouch'], o['tail'] = o['piv'] * A(-1, 1, 1), o['off'] * A(-1, 1, 1), o['pouch'] * A(1, -1), o['tail'] * A(1, -1, 1)
    for n in ('Lfu', 'Rfu'):
        o[n] = o[n] * A(1, -1)
    return o


EASE['drive'] = lambda t: t * (.55 + .45 * t)                                           # already moving, and still gaining: the second half of a blow


def quick(keys):
    """What the player asked for shows by the second frame: he is most of the way into his wind-up as it starts."""
    (f0, a, *_), (f1, b, *e), *more = keys
    return [keys[0], (f1, b, 'out3' if f1 - f0 > 4.5 else 'out' if f1 - f0 > 3 else (e or ['io'])[0]), *more]


def overlap(keys, h, strikes):
    """A blow goes through him: hips and the foot he steps on first, then his chest, and what strikes last of all. strikes: what draws the trail ('bill', 'wing', 'foot')."""
    i = min(range(len(keys)), key=lambda j: abs(keys[j][0] - h))
    if i == 0:
        return keys
    a, b = keys[i - 1][0], keys[i][0]
    d = b - a
    if d < 1.4 or abs(b - h) > 2:
        return keys
    q = [(*k[:2], k[2] if len(k) > 2 else 'io') for k in keys]
    legs = [x + y for x in 'lr' for y in 'afkt']
    if d < 2.3:                                                                         # (a quick one: his hips are most of the way there before the rest of him starts)
        if i < 2:
            return keys
        o, hit = dict(keys[i - 1][1]), keys[i][1]
        for part, u in ((('hip', 'lean', *(() if 'foot' in strikes else legs)), .62), (('sp', 'ch'), .30)):
            o.update({n: o[n] + (hit[n] - o[n]) * u for n in part})
        return [*keys[:i - 1], (a, o, *keys[i - 1][2:]), *keys[i:]]
    first, mid, last = (at_key(q, a + d * u) for u in (.88, .64, .26))
    arms = [n for n in first if n[0] in 'LR' and n[1:]]
    o = dict(at_key(q, a + d * .56))
    part = {**{n: first for n in ('hip', 'lean')}, **{n: first for n in legs}, **{n: mid for n in ('sp', 'ch', 'nk', 'hd', 'jaw', 'reach', *arms)}}
    part.update({n: last for n in ((('nk', 'hd', 'jaw', 'reach') if 'bill' in strikes else arms if 'wing' in strikes else legs if 'foot' in strikes else ('nk', 'hd')))})
    for n, k in part.items():
        o[n] = k[n].copy() if isinstance(k[n], np.ndarray) else k[n]
    return [*keys[:i], (a + d * .56, o, 'in'), (b, keys[i][1], 'drive'), *keys[i + 1:]]


def mvs(move, name, keys, live=None, air=False, sides=False, total=None, hit=None, floor=None, **kw):
    """A move's clip. sides: keyed as he is seen facing left (his right the far side of him), and made the other way round too: that one is for facing right.
    So he shows his chest and face, never his back, whichever way he faces."""
    m = MOVES.get(move, {})
    n, h = total or m['total'], impact(m) if hit is None else hit
    if m.get('kind') != 'taunt' and total is None and hit is None:
        keys = overlap(quick(keys), h, {q[0].split('.')[0] for q in TRAILS.get(move, ())})
    if floor:
        touch = live

        def live(f, k):
            if touch:
                touch(f, k)
            k['fl'] = 1.0 if floor[0] <= f <= floor[1] else 0.0

    def one(name, move, keys, live):
        add(name, n, keys, live=live, air=air, **kw)
        CLIP_OF[move] = ('Maverick_' + name, round(h / n, 4))
    if not sides:
        return one(name, move, keys, live)

    def other(f, k):
        q = flip(k)
        live(f, q)
        k.update(flip(q))
    one(name + 'Left', move + 'Left', keys, live)
    one(name, move, [(q[0], q[1] if q[1] is G else flip(q[1]), *q[2:]) for q in keys], other if live else None)      # (he always comes back to the one stance)


def facing(keys, yaw, f_in, f_out):
    """An emote for whoever is watching: he hops round to them in the first frames and back at the end. Keyed with his far hand doing the work (R, seen facing left)."""
    total = keys[-1][0]
    out = [(f, G if f in (0, total) else key(k, turn=k['turn'] + A(0, yaw, 0)), *(e or ['io'])) for f, k, *e in keys]
    for f, half in ((f_in, .5), (total - f_out, .5)):                                    # off the floor with both feet as he comes round, so neither slides
        q = at_key(out, f)
        out = [x for x in out if abs(x[0] - f) > 1.5]
        out.append((f, key(q, turn=q['turn'] * A(1, 0, 1) + A(0, yaw * half, 0), off=q['off'] + A(0, 0, .050), la=q['la'] + A(0, 0, .012), ra=q['ra'] + A(0, 0, .012)), 'lin'))
    return sorted(out, key=lambda x: x[0])


def shake(f, k, amt, fast=2.3, what=('lean', 'ch')):
    """Strain: a tremble that doesn't repeat."""
    a = A(sin(fast * f) + .5 * sin(fast * 1.7 * f + 1), .7 * sin(fast * 1.31 * f + 2), .8 * sin(fast * .83 * f + .5)) * amt
    for n in what:
        k[n] = k[n] + a


def rattle(f, k, at_, amt=1.0, n=12):
    """What a bang does to him: a knock that rings and dies."""
    if at_ <= f < at_ + n:
        u = (f - at_) / n
        k['hip'] = k['hip'] + A(.004 * sin(f * 2.9), .010 * sin(f * 2.3), 0) * amt * (1 - u) ** 2
        k['ch'] = k['ch'] + A(3.0 * sin(f * 2.6), 1.6 * sin(f * 2.1), 1.8 * sin(f * 3.1)) * amt * (1 - u) ** 2


def aim(k, **arms):
    """Points an arm from his shoulder, whatever his chest is doing: L=(which way, how far, style, {overrides}) in standing left-hand numbers (out, -forward, up)."""
    from motion import place
    from poser import M, REST, solve, torso
    for h, (d, far, style, *o) in arms.items():
        s = '.l' if h == 'L' else '.r'
        f, p, e, c = STYLES[style]
        o = dict(dict(f=f, p=p, e=e, c=c), **(o[0] if o else {}))
        k = key(k, **{h: (style, (.3, -.3, .6), {})})
        for _ in range(3):
            q = place(k)
            D, H_, _ = torso(q)
            S0 = solve(dict(q, turn=A(0, 0, 0), off=A(0, 0, 0)))[1]['upperarm' + s]
            C_, m = D['chest'], M[s]
            loc = lambda v: tuple((C_.T @ (unit(v) * m)) * m)
            t = S0 + unit(d) * m * far
            k = key(k, **{h: (style, tuple((C_.T @ (t - H_['chest']) + REST['chest']) * m), dict(f=loc(o['f']), p=loc(o['p']), e=loc(o['e']), c=o['c']))})
    return k


BILL = A(0, -.300, .665)                                                                # the tip of his beak, standing


def bill(k):
    """Where the tip of his beak is in a pose, turned and moved as the pose has it."""
    from motion import place
    from poser import REST, settle, solve
    D, H_, *_ = solve(settle(place(k)))
    return H_['head'] + D['head'] @ (BILL - REST['head'])


def bury(k, deep, ahead=None):
    """Moves him so his beak is that deep in the floor (and that far ahead of where he stands)."""
    d = bill(k)
    return key(k, off=k['off'] + A(0, 0 if ahead is None else -ahead - d[1], -deep - d[2]))


# crouched: down behind his own knees with a hand on his goggles, as if something were about to go off (it generally is)
K = S(hip=(-.004, .034, -.122), lean=(27, -4, -2), sp=(9, 0, 0), ch=(8, 0, 0), nk=(-22, 0, 0), hd=(6, 0, 0), reach=-.020, pouch=(5, 0), la=(.160, -.030, .080), lf=(0, 8, 0), lk=(.70, -1, 0), ra=(.152, .056, .080), rf=(0, 16, 0), rk=(.75, -1, 0),
      L=arm('limp', at(.030, -.120, .030), c=.2), R=arm('ears', (.196, .128, .800)))
# feet: where he plants them. (ankle, foot turn, ...)
WIDE = dict(la=(.160, -.060, .080), lf=(0, 6, 0), lk=(.55, -1, 0), ra=(.156, .070, .080), rf=(0, 14, 0), rk=(.60, -1, 0))
STEP = dict(la=(.140, -.140, .080), lf=(0, 2, 0), lk=(.30, -1, 0), ra=(.140, .100, .100), rf=(28, 10, 0), rt=-28, rk=(.42, -1, 0))      # the left ahead, off the ball of the right
TIPTOE = dict(la=(.140, -.004, .118), lf=(44, 4, 0), lt=-44, ra=(.138, .040, .118), rf=(44, 10, 0), rt=-44)
OFF = dict(lw=1, rw=1)


def home(k, f0, f1, dip=.020, puffed=True):
    """Out of a blow and back to standing: his weight sinks, comes up a little too far, and the crate settles him."""
    d = f1 - f0
    low = key(mix(k, G, .55), hip=(-.008, .010, -.016 - dip), still=.3)
    high = S(hip=(-.010, -.002, -.008), ch=(-6, -2, 1.5), nk=(5, 2, 0), hd=(-1, 0, 0), L=('hang', at(.020, -.018, .026), dict(c=.12)), R=('hang', at(.012, .020, .020), dict(c=.14)))
    return [(f0 + .42 * d, low), (f0 + .74 * d, high if puffed else G), (f1, G)]


def down(k, f0, f1):
    """The same in the air: he levels out and lets the wings carry him."""
    d = f1 - f0
    return [(f0 + .55 * d, key(mix(k, AIR, .7), still=0)), (f1, AIR)]
