"""Her gas mask: worn pushed up on top of her head, pulled down over her face with the left hand (the right one is the gun's). One clip, Morana_MaskDown: up at its
start, down at its end. The game lays its arm, head and mask over whatever she is doing, and plays it backwards to push it up again (FighterView.Morana.cs)."""
import motion
import poser
from basics import *
from gear import MASK_UP
from mask import CAN_C, CAN_N
from states import add

N_, TAKE, DOWN = 30, 9, 17                                                              # its length; her claws have it; it is over her face


def held(m, c=.30, **kw):
    """The stance with the mask m of the way down (0 up, 1 on) and her left claws round its filter."""
    k = N(mask=MASK_UP[0] * (1 - m) + A(0, -.034, .012) * np.sin(np.pi * m), maskr=MASK_UP[1] * (1 - m), **kw)
    D, H, _, _ = poser.solve(poser.settle(motion.place(k)))
    can = H['mask'] + D['mask'] @ (CAN_C + CAN_N * .004 - poser.REST['mask'])
    out = D['mask'] @ CAN_N
    f = unit(A(-1, .10, .05) - out * .55)                                               # her claws come in from the side and close over the front of it
    p = unit(-out + f * (out @ f))
    at = can - f * .098 - p * .022
    return key(k, L=('up', tuple(at), dict(f=tuple(f), p=tuple(p), e=(1, -.10, -.55), c=c, w=1)))


nod = lambda m: dict(hd=(3 + 9 * np.sin(np.pi * m) - 5 * m, -14 + 6 * np.sin(np.pi * m), 0))
KEYS = [(0, G), (6, held(0, c=-.25, hd=(6, -10, 0)), 'out'), (TAKE, held(0, hd=(7, -9, 0)), 'io')]
KEYS += [(TAKE + (DOWN - TAKE) * u, held(m, **nod(m)), 'lin') for u, m in ((.3, .12), (.55, .36), (.78, .70), (1, 1))]
KEYS += [(19, held(1, hd=(1, -12, 0)), 'out'), (N_, key(G, mask=(0, 0, 0), maskr=(0, 0, 0)), 'io')]
add('MaskDown', N_, KEYS)
