"""What every move of Cairn's is built from. A blow starts at his feet and arrives at his fist (drive); afterwards his hips are back first and his
head last, still jammed in the collar (home). Angles are his own: + yaw is to his left. L and R arms are both in left-hand numbers."""
import numpy as np

from anatomy import *
from motion import at as pose_at, clip, key
from moves import M as MOVES, impact
from states import AIR, B, C, FALL, G, HANG, HIT as LANDED, IN, K, OPEN, S, STAND, add, at, base, both, breath, cos, cyc, grumble, sin, TAU
from motion import STYLES

CLIP_OF = {}                                                                            # move: (clip, where in it the blow lands)
SETS = dict(hips=('hip', 'lean', 'turn', 'piv', 'off', 'sit', 'la', 'ra', 'lf', 'rf', 'lt', 'rt', 'lk', 'rk', 'lw', 'rw'), trunk=('sp', 'ch', 'shell', 'shup', 'tail'),
            head=('nk', 'hd', 'headw', 'poke', 'jaw', 'ear'), arms=tuple(h + q for h in 'LR' for q in ('at', 'f', 'p', 'e', 'c', 'w', 'ext', 'form')))
STYLES.update({                 # fingers point, palm faces, elbow sticks out, curl
    'punch': ((0.05, -1.0, -0.05), (-0.25, 0.0, -1.0), (1.0, 0.25, 0.05), 1.0),         # straight out, knuckles up
    'hook': ((-0.70, -0.72, 0.0), (-0.55, 0.60, -0.55), (1.0, -0.05, 0.25), 1.0),       # coming round the side
    'backhand': ((-0.10, -1.0, 0.10), (-1.0, 0.10, -0.10), (0.55, 0.30, -0.80), 0.85),  # the back of the brace leads
    'across': ((-0.90, -0.42, 0.10), (0.10, 0.60, -0.80), (0.85, -0.10, -0.50), 0.9),   # laid across his chest
    'load': ((-0.05, -0.55, 0.83), (-0.95, 0.10, 0.0), (0.45, 0.90, -0.20), 1.0),       # drawn back beside the shoulder
    'ribs': ((0.05, -0.95, 0.25), (-0.95, 0.05, 0.05), (0.35, 1.0, -0.15), 1.0),        # drawn back low, at his ribs
    'raise': ((0.0, -0.10, 1.0), (-0.90, 0.10, 0.10), (0.9, 0.1, -0.35), 1.0),          # straight up
    'curl_': ((0.05, -0.10, 1.0), (-0.25, 0.95, 0.10), (0.80, 0.30, -0.80), 1.0),       # bent up at his side
    'over': ((0.0, 0.55, 0.83), (-0.9, 0.2, 0.1), (0.8, -0.5, 0.35), 0.9),              # reaching back over the shoulder
    'low': ((0.10, -0.97, -0.20), (-0.55, 0.20, -0.80), (0.9, 0.5, 0.2), 0.8),          # along the floor
    'grab': ((0.02, -1.0, 0.12), (-0.55, -0.10, -0.80), (0.95, 0.35, -0.30), 0.45),     # a hand reaching to take hold
    'have': ((-0.05, -0.92, 0.10), (-0.80, -0.10, -0.55), (0.95, 0.35, -0.30), 0.80),   # and holding on
    'down_': ((0.0, -0.35, -0.94), (-0.9, 0.2, 0.0), (0.9, 0.35, 0.2), 1.0),            # fists straight down
    'guard': ((-0.93, -0.22, 0.30), (0.0, 0.85, 0.50), (0.90, -0.35, -0.55), 0.9),      # a forearm across the opening of his shell
    'flop': ((0.75, 0.10, 0.65), (-0.2, -0.5, 0.8), (0.7, 0.6, -0.4), 0.20),            # thrown out loose
    'limp': ((0.25, -0.35, -0.90), (-0.7, 0.4, -0.2), (0.8, 0.7, 0.1), 0.22),
    'hold_on': ((0.0, 0.0, 1.0), (0.0, -1.0, 0.0), (0.9, 0.2, -0.3), 0.75),             # up over an edge
})


def aim(k, hold=False, **arms):
    """Points an arm from his shoulder: L=(which way, how far, style, {overrides}), the way in the standing body's own left-hand numbers
    (out, -forward, up) whatever his chest is doing, since a fist given in chest numbers goes at the floor as soon as he leans in.
    hold: the hand stays put in the world too, not only the direction."""
    from motion import place
    from poser import M, torso, solve
    for h, (d, far, style, *o) in arms.items():
        s = '.l' if h == 'L' else '.r'
        f, p, e, c = STYLES[style]
        o = dict(dict(f=d, p=p, e=e, c=c), **(o[0] if o else {}))
        k = key(k, **{h: arm(style, (0.3, -0.3, 0.6))})
        for _ in range(3):                                              # (his collarbone moves with the reach, so where it starts from does too)
            q = place(k)
            D, H, _ = torso(q)
            S = solve(dict(q, turn=A(0, 0, 0), off=A(0, 0, 0)))[1]['upperarm' + s]
            C_, m = D['chest'], M[s]
            loc = lambda v: tuple((C_.T @ (unit(v) * m)) * m)
            t = S + unit(d) * m * far
            at = (C_.T @ (t - H['chest']) + A(0, -0.020, 0.520)) * m
            k = key(k, **{h: arm(style, at, f=loc(o['f']), p=loc(o['p']), e=loc(o['e']), c=o['c'])})
    return k


arm = lambda style, at, **o: (style, tuple(at), dict(dict(form=OPEN), **o))
REST_L, REST_R = arm('hang', WRIST), arm('hang', WRIST)


def part(a, b, hips=0.0, trunk=0.0, head=0.0, arms=0.0):
    """Between two poses, each part of him its own share of the way."""
    from motion import mix
    r = {}
    for name, k in (('hips', hips), ('trunk', trunk), ('head', head), ('arms', arms)):
        m = mix(a, b, k)
        for n in SETS[name]:
            if n in m:
                r[n] = m[n]
    return {n: r.get(n, a[n]) for n in a}


def start(wind, k=0.5, of=None):
    """The first frame: already going (the game blends into it, so a clip that began at rest would wait twice)."""
    return part(of or G, wind, hips=k, trunk=0.8 * k, head=k, arms=0.7 * k)


def deeper(w, k=1.12, sink=0.010):
    """The end of a wind-up, wound a little tighter."""
    return key(w, hip=w['hip'] - A(0, 0, sink), lean=w['lean'] * A(1, k, 1), sp=w['sp'] * A(1, k, 1), ch=w['ch'] * A(1, k, 1))


def drive(keys, wind, hit, lead=(0.60, 0.92, 0.85, 1.6)):
    """From the wound-up pose at frame `wind` to the blow at `hit`: his hips go first, then the chest, and the arm is dragged after them.
    All of him is in the pose he was given when it lands."""
    out = [k for k in keys if k[0] <= wind]
    for f in range(int(wind) + 1, int(hit)):
        u = (f - wind) / (hit - wind)
        p = [pose_at(keys, wind + (hit - wind) * u ** q) for q in lead]
        out.append((f, {n: next(p[i][n] for i, s in enumerate(('hips', 'trunk', 'head', 'arms')) if n in SETS[s]) if any(n in q for q in SETS.values()) else p[1][n] for n in p[0]}, 'lin'))
    late = [k for k in keys if k[0] >= hit]
    return out + [(late[0][0], late[0][1], 'lin')] + late[1:]


def home(F, f0, n, to=None, sink=0.022, out=0.012, tail=1.0):
    """From the end of the follow-through back to standing: hips, chest, arms, and last of all the head comes out of the collar."""
    to = to or G
    d = n - f0
    a = part(F, to, hips=0.60, trunk=0.35, head=0.15, arms=0.25)
    a = key(a, hip=a['hip'] - A(0, 0, sink), poke=min(a['poke'], -0.030))
    b = part(F, to, hips=1.0, trunk=0.92, head=0.60, arms=0.85)
    b = key(b, hip=b['hip'] - A(0, 0, sink * 0.45), poke=-0.034)
    return [(f0 + 0.36 * d, a, 'io'), (f0 + 0.72 * d, b, 'io'), (n, key(to, poke=to['poke'] + out, hip=to['hip'] - A(0, 0, 0.004 * tail)), 'out')]


def flip(k):
    """The same pose in a mirror."""
    o = {n: (v.copy() if isinstance(v, np.ndarray) else v) for n, v in k.items()}
    for n in k:
        if n[0] in 'LR' and n[1:] in ('at', 'f', 'p', 'e', 'c', 'w', 'ext', 'form'):
            o[n] = k['LR'['RL'.index(n[0])] + n[1:]]
        elif n in ('la', 'lf', 'lt', 'lk', 'lw', 'ra', 'rf', 'rt', 'rk', 'rw'):
            o[n] = k['lr'['rl'.index(n[0])] + n[1:]]
    for n in ('lean', 'sp', 'ch', 'nk', 'hd', 'turn', 'shell'):
        o[n] = o[n] * A(1, -1, -1)
    for n in ('hip', 'piv', 'off'):
        o[n] = o[n] * A(-1, 1, 1)
    o['tail'] = o['tail'] * A(1, -1)
    return o


MADE = {}


def mvs(move, name, keys, wind=None, hit=None, left=False, total=None, live=None, lead=(0.60, 0.92, 0.85, 1.6), **kw):
    """The clip for a move, as long as the move, landing on its frame. wind: the frame of its last wound-up key. left: also the mirrored one,
    for when he faces the other way (moves that turn to the camera)."""
    m = MOVES[move]
    n, hit = total or m['total'], impact(m) if hit is None else hit
    keys = [(*k, 'io')[:3] for k in keys]
    if keys[1][2] == 'io':
        keys[1] = (*keys[1][:2], 'out')
    if wind is not None and keys[1][0] >= 4:                                            # snaps most of the way into the wind-up, head first, and only then creeps: slow to hit, not slow to answer
        keys.insert(1, (2, part(keys[0][1], keys[1][1], hips=0.68, trunk=0.76, head=0.92, arms=0.70), 'out'))
    if wind is not None:
        keys = drive(keys, wind, hit, lead)
    MADE[move] = keys
    C['Cairn_' + name] = clip(n, keys, live=live, **kw)
    CLIP_OF[move] = ('Cairn_' + name, round(hit / n, 4))
    if left:
        turned = (lambda f, k: _through(live, f, k)) if live else None
        C['Cairn_' + name + 'Left'] = clip(n, [(f, flip(p), e) for f, p, e in keys], live=turned, **kw)
        CLIP_OF[move + 'Left'] = ('Cairn_' + name + 'Left', round(hit / n, 4))


def _through(live, f, k):
    q = flip(k)
    live(f, q)
    k.update(flip(q))


def strain(a, b, amp=0.004, hz=11):
    """Trembling with effort between two frames (a held wind-up is never still)."""
    def live(f, k):
        if a <= f <= b:
            q = min(1, (f - a) / 4, (b - f + 1) / 2) * amp
            k['hip'] = k['hip'] + A(q * sin(TAU * hz * f / 60), 0, 0.5 * q * sin(TAU * (hz + 3) * f / 60))
            k['ch'] = k['ch'] + A(150 * q * sin(TAU * hz * f / 60 + 1), 0, 100 * q * sin(TAU * hz * f / 60))
            for h in 'LR':
                k[h + 'at'] = k[h + 'at'] + A(0, q * sin(TAU * (hz + 2) * f / 60), q * cos(TAU * hz * f / 60))
    return live


def quake(a, b, amp=0.010, hz=9):
    """The floor kicks him: shakes that die away from frame a to b."""
    def live(f, k):
        if a <= f <= b:
            q = amp * (1 - (f - a) / (b - a)) ** 2
            k['hip'] = k['hip'] + A(0, 0, q * sin(TAU * hz * (f - a) / 60))
            k['ch'] = k['ch'] + A(180 * q * sin(TAU * hz * (f - a) / 60 - 0.8), 0, 0)
            k['shup'] = k['shup'] + 0.7 * q * (1 + sin(TAU * hz * (f - a) / 60 - 1.4))
    return live


FACE = 62                                                                                # degrees round to the camera from the way he fights
