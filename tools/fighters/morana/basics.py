"""What every move of Morana's is built from. Angles are her own (+ yaw: to her left). L and R arms are both in left-hand numbers, l and r (the small ones) too."""
from clips import STANCE as G, pose, small
from motion import clip, key
from anatomy import *
from moves import M as MOVES
from states import C, buzz, bump, claw, digits, ease, more, wings  # noqa: F401

CLIP_OF = {}                                                                            # move: (clip, where in it the blow lands)
N = lambda **k: pose(G, **k)
arm = lambda style, xyz, f, p, e=(1, .4, .2), c=-.12, w=0: (style, xyz, dict(f=f, p=p, e=e, c=c, w=w))
LEGS = [x + y for x in 'lr' for y in 'afktw']


def flip(k):
    """The same pose the other way round: her left for her right."""
    o = {n: (v.copy() if isinstance(v, np.ndarray) else v) for n, v in k.items()}
    for n, v in k.items():
        q = {'L': 'R', 'R': 'L'}.get(n[0]) if n[0] in 'LR' else {'l': 'r', 'r': 'l'}.get(n[0]) if n in LEGS else None
        if q:
            o[q + n[1:]] = v.copy() if isinstance(v, np.ndarray) else v
    for n in ('hip', 'piv', 'off', 'tkat', 'mask', 'hose'):
        o[n] = o[n] * A(-1, 1, 1)
    for n in ('lean', 'sp', 'ch', 'nk', 'hd', 'turn', 'tank', 'maskr'):
        o[n] = o[n] * A(1, -1, -1)
    return o


def early(a, b, *names):
    """Pose a with only the named parts of b already there: hips and feet go first, what strikes comes last. 'legs', 'L', 'R', 'l', 'r': all of those."""
    o = key(a)
    for n in names:
        for q in (LEGS if n == 'legs' else [x for x in a if x[0] == n and n in 'LR'] if n in ('L', 'R') else [n]):
            o[q] = b[q].copy() if isinstance(b[q], np.ndarray) else b[q]
    return o


def mvs(move, name, keys, live=None, air=False, facing=False, **kw):
    """A move's clip. facing: she turns to the camera in it; keyed as seen facing right, and made the other way round for facing left. (Or the keys for facing left, where the same hand has to do it.)"""
    hit, total = MOVES[move]

    def stops(keys):
        """She is there well before the end, and still; the barrel is not. (A long way back to standing is never one slide.)"""
        (a, _, *_), (b, k, *e) = keys[-2:]
        if b - a < 10:
            return keys
        return [*keys[:-1], (a + .52 * (b - a), key(k, hip=k['hip'] + A(0, .006, -.012), lean=k['lean'] + A(3, 0, 0), nk=k['nk'] - A(3, 0, 0), tank=k['tank'] + A(15, 0, 0), puff=k['puff'] + .3), 'io'), keys[-1]]

    def one(move, name, keys, live):
        s, _, loop, fn = clip(total, stops(keys), live=live, air=air, **kw)
        C['Morana_' + name], CLIP_OF[move] = (s, 0, loop, fn), ('Morana_' + name, round(hit / total, 4))
    one(move, name, keys, live)
    if isinstance(facing, list):
        one(move + 'Left', name + 'Left', facing, live)
    elif facing:
        def other(f, k):
            q = flip(k)
            live(f, q)
            k.update(flip(q))
        one(move + 'Left', name + 'Left', [(f, k if k is G else flip(k), *e) for f, k, *e in keys], other if live else None)


# her hand on the gun where it hangs, then the gun in it
REACH = dict(R=arm('back', (-.040, .150, .665), (-.9, .35, .1), (.2, .3, -1), (1, .6, .3), .7))
