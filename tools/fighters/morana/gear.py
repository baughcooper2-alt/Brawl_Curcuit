"""What only Morana has: two more arms at her ribs, four wings, a glass barrel on a stalk that stretches (behind her, over her back, or through between
her legs), a gun that hangs on her back or comes into her right hand with its hose after it, a mask that comes off, antennae and mandibles.
Used by kit/poser.py and kit/motion.py. Directions and places are left-hand numbers, as everywhere in the kit."""
import os

import numpy as np

from anatomy import *

S2 = (('.l', 'L', np.eye(3)), ('.r', 'R', np.diag([-1., 1, 1])))
STALKS = ['stalk1', 'stalk2', 'stalk3']
LINES = [f'line.{i:02d}' for i in range(LINE_N)]
LINKS = [f'cloth_chain.{i:02d}' for i in range(5)]
WING = [f'{n}{i}{s}' for n in ('wing_up', 'wing_lo') for i in (1, 2, 3) for s in ('.l', '.r')]
SMALL = [n + s for s in ('.l', '.r') for n in ('hand2', *(f'{c}{i}' for c in CLAWS2 for i in (1, 2, 3)), 'claw_t1', 'claw_t2')]
SCALED = [*STALKS, 'tank', 'glass', 'sting', 'gun', 'muzzle', *LINES, 'mask', 'ruff', 'mandible.l', 'mandible.r']                       # bones whose clips keep place and size too
CLAWS = [f'{n}3{s}' for n in (*FINGERS, 'thumb') for s in ('.l', '.r')]
LOOSE = [*LINKS, *WING, *SMALL, *CLAWS]                                                                    # (these may touch the floor without lifting her off it)
BOOT = [A(x, y, -.083) for x, y in ((-.028, .040), (.030, .036), (.004, -.020), (.050, -.030))]            # points of her sole, off the ankle
CAP = [A(x, y, -.028) for x, y in ((-.020, -.030), (.040, -.010), (.020, -.050), (.045, -.040))]           # and of the toe, off the joint it bends at
FOOT, PAW = (-.040, .080, .085), (-.012, .110, .050)                                                       # heel, where the toes bend, height of the ankle
MASK_UP = A(0, .040, .080), A(-67, 0, 0)                                                                  # how the mask sits pushed up on top of her head (moved, turned): how she wears it
GRIP, FORE_GRIP = gun_px(408, 252), gun_px(735, 250)                                                       # where a hand holds the gun
SMALL_REST = dict(at=A(*WRIST2), f=ARM2.copy(), p=PALM2.copy(), e=A(.5, 1, 0))


def key():
    """tank: the barrel turned (forward/under her +, to her left, rolled); tkat: moved, off the belt (metres). sting: metres out of its collar. glass: 1 whole .. 0 gone.
    gun: 0 on her back .. 1 in her right hand; fore: 1 her left hand is on its front grip; fore2: 1 the left small hand is. mask, maskr: how far it is off her face, turned about; pushed up on her head unless told (0, 0: over her face).
    maskz: its size (0: gone). md: her pincers thrown open, degrees. (While the mask is on they sit out through its holes, anatomy.jaw_out.) puff: ruff raised 0..1. an: antennae's outer joints, bent on.
    hose: how far the middle of the gun's hose is pulled off its hang (metres, the world's).
    L/R wu, wl: a wing up (+), back (+), twisted (degrees), off the picture's spread. L/R s: a small hand's place, sf / sp / se: as the big ones; sc: its curl. sw: 1: that place is the world's."""
    k = {'tank': A(0, 0, 0), 'tkat': A(0, 0, 0), 'sting': 0.0, 'glass': 1.0, 'gun': 0.0, 'fore': 0.0, 'fore2': 0.0, 'mask': MASK_UP[0].copy(), 'maskr': MASK_UP[1].copy(), 'maskz': 1.0, 'md': 0.0, 'puff': 0.0, 'an': 0.0, 'hose': A(0, 0, 0)}
    for _, U, _ in S2:
        k[U + 'wu'], k[U + 'wl'] = A(0, 0, 0), A(0, 0, 0)
        k[U + 's'], k[U + 'sf'], k[U + 'sp'], k[U + 'se'], k[U + 'sc'], k[U + 'sw'] = SMALL_REST['at'].copy(), SMALL_REST['f'].copy(), SMALL_REST['p'].copy(), SMALL_REST['e'].copy(), 0.0, 0.0
    return k


pose = key                                                                              # (the solver takes them as they are)


def place(k, p):
    for n in key():
        p[n] = k[n].copy() if isinstance(k[n], np.ndarray) else k[n]


def _frame(a, b):
    a = unit(a)
    b = np.asarray(b, float) - a * (a @ np.asarray(b, float))
    b = b / max(1e-9, np.linalg.norm(b))
    return np.stack([a, b, np.cross(a, b)], 1)


def solve(p, child):
    from poser import about, eul
    child('mask', eul(p['maskr']), p['mask'])
    child('ruff', np.eye(3), A(0, 0, .012) * p['puff'])
    child('gun', np.eye(3))
    child('muzzle', np.eye(3))
    for n in (*STALKS, 'tank', 'glass', 'sting', *LINES):                               # (free() puts these, once everything else stands)
        child(n, np.eye(3))
    on = min(1.0, max(0.0, p['maskz'])) * np.exp(-(np.linalg.norm(p['mask']) / .02) ** 2)                     # the mask on her face
    for s, U, S in S2:
        R, T = jaw_out(on)
        child('mandible' + s, S @ about(A(0, 0, 1), p['md']) @ R @ S, S @ T)
        for n, q in (('wing_up', p[U + 'wu']), ('wing_lo', p[U + 'wl'])):
            r, t = WINGS[n]
            d = unit(t - r)
            for i, g in ((1, .70), (2, .18), (3, .12)):
                R = about(A(0, -1, 0), q[0] * g) @ about(A(0, 0, 1), q[1] * g) @ about(d, q[2] * g)
                child(f'{n}{i}{s}', S @ R @ S)


def hand(p, child, s, m, D):
    """The big claws, and the rest of the antennae."""
    from poser import about
    S = S2[0 if s == '.l' else 1][2]
    claws(p['curl' + s], p['form' + s], p['ext' + s], s, S, child, FINGERS, THUMB, ARM, PALM, FWD)
    e = p['ear' + s]
    for i, g in ((3, .5), (4, .4)):
        child(f'ear{i}{s}', S @ about(A(1, 0, 0), -(e[0] * g + p['an'])) @ S)


def small_arm(p, D, H, s, U, S):
    """Its place told on the standing body and carried by the chest."""
    from poser import PARENT, REST, about, fr, two_bone

    def child(n, R):
        q = PARENT[n]
        D[n], H[n] = D[q] @ R, H[q] + D[q] @ (REST[n] - REST[q])
    w = p[U + 'sw']
    chest, at0 = D['chest'], H['chest']
    goal = (at0 + chest @ (S @ p[U + 's'] - REST['chest'])) * (1 - w) + (S @ p[U + 's']) * w
    f, pa, el = ((chest * (1 - w) + np.eye(3) * w) @ (S @ p[U + q]) for q in ('sf', 'sp', 'se'))
    child('shoulder2' + s, np.eye(3))
    child('upperarm2' + s, np.eye(3))
    root = H['upperarm2' + s]
    a, b = REST['lowerarm2' + s] - REST['upperarm2' + s], REST['hand2' + s] - REST['lowerarm2' + s]
    kn, wr, side, _ = two_bone(root, goal, el, np.linalg.norm(a), np.linalg.norm(b))
    D['upperarm2' + s] = fr(kn - root, side) @ fr(a, A(0, 1, 0)).T
    D['lowerarm2' + s], H['lowerarm2' + s] = fr(wr - kn, side) @ fr(b, A(0, 1, 0)).T, kn
    D['hand2' + s], H['hand2' + s] = _frame(f, pa) @ _frame(S @ ARM2, S @ PALM2).T, wr
    c = p[U + 'sc']
    hinge, ax = np.cross(ARM2, PALM2), np.cross(ARM2, -FWD2 * .5 + PALM2)
    for n in CLAWS2:
        for i, g in ((1, 62), (2, 70), (3, 30)):
            child(f'{n}{i}{s}', S @ about(hinge, g * c) @ S)
    for i, g in ((1, 34), (2, 40)):
        child(f'claw_t{i}{s}', S @ about(ax, g * c) @ S)


def claws(c, form, ext, s, S, child, lines, thumb, arm, palm, fwd):
    """Fingers of three joints, the last one the claw. c: -.4 thrown open .. 0 the picture's .. 1 shut."""
    from poser import about
    hinge = np.cross(arm, palm)
    for f, (knuckle, middle, spread) in zip(lines, form):
        for i, g, more in ((1, 64, knuckle - ext), (2, 62, middle), (3, 30, middle * .5)):
            child(f'{f}{i}{s}', S @ (about(palm, spread) if i == 1 else np.eye(3)) @ about(hinge, g * c + more) @ S)
    ax = np.cross(arm, palm - fwd * .55)
    for i, g in ((1, 26), (2, 40), (3, 26)):
        v = form[-2] if i == 1 else form[-1] if i == 2 else np.zeros(3)
        w = arm * v[0] + fwd * v[1] + palm * v[2]
        child(f'thumb{i}{s}', S @ (about(w, np.linalg.norm(w)) if np.linalg.norm(w) > 1e-6 else np.eye(3)) @ about(ax, g * c) @ S)


def leg(p, child, s, v):
    pass


def scale(p):
    return {'glass': (max(.001, p['glass']),) * 3, 'mask': (max(.001, p['maskz']),) * 3, 'ruff': (1 + .10 * p['puff'],) * 3}


def bezier(a, b, c, d, t):
    t = np.asarray(t, float)[:, None]
    return (1 - t) ** 3 * a + 3 * (1 - t) ** 2 * t * b + 3 * (1 - t) * t * t * c + t ** 3 * d


def _lay(names, P, D, H, side):
    """Bones along a line of points, each from its point to the next."""
    from rig import SEG
    for n, a, b in zip(names, P, P[1:]):
        h, t = SEG[n]
        D[n], H[n] = _frame(b - a, side) @ _frame(t - h, A(1, 0, 0)).T, a


def aim(D, s='.r'):
    """The gun's turn when it is in that hand: along the fingers, its top to the thumb."""
    S = S2[0 if s == '.l' else 1][2]
    R = D['hand' + s] @ S @ np.stack([ARM, PALM * S[0, 0] * -1, FWD], 1)
    u, _, v = np.linalg.svd(R)
    return u @ np.diag([1, 1, np.linalg.det(u @ v)]) @ v @ GUN_R.T


def free(p, D, H):
    """The barrel wherever it is swung, with its stalk drawn out after it; the gun in her hand; the hose between them; the chain hanging."""
    from poser import REST, about, toward
    for s, U, S in S2:
        small_arm(p, D, H, s, U, S)
    hip = D['hips']
    # the barrel turns about the end of the belt, not its own top
    pitch, yaw, roll = p['tank']
    R = hip @ about(A(0, 0, 1), yaw) @ about(A(1, 0, 0), -pitch) @ about(BARREL, roll)
    base = H['hips'] + hip @ (STALK[0] - REST['hips'])
    D['tank'] = R
    H['tank'] = base + R @ (STALK[3] - STALK[0]) + hip @ p['tkat']
    a = hip @ unit(STALK[1] - STALK[0])
    ln = np.linalg.norm(H['tank'] - base)
    k = min(.45 * ln, .09)
    P = bezier(base, base + a * k, H['tank'] - R @ BARREL * k, H['tank'], np.linspace(0, 1, 4))
    _lay(STALKS, P, D, H, D['hips'][:, 0])
    for n, move in (('glass', A(0, 0, 0)), ('sting', BARREL * p['sting'])):
        D[n], H[n] = R, H['tank'] + R @ (REST[n] - REST['tank'] + move)
    # the gun
    w = p['gun']
    if w > 0:
        G = aim(D)
        D['gun'], H['gun'] = toward(D['gun'], G, w), H['gun'] + (H['handslot.r'] - G @ GUN_R @ GRIP - H['gun']) * w
    D['muzzle'], H['muzzle'] = D['gun'], H['gun'] + D['gun'] @ (REST['muzzle'] - REST['gun'])
    # its hose: from the butt to the barrel's collar, hanging
    L0 = gas_line()
    a, b = H['gun'] + D['gun'] @ (L0[0] - REST['gun']), H['tank'] + R @ (L0[-1] - REST['tank'])
    rest = np.linalg.norm(np.diff(L0, axis=0), axis=1).sum()
    back = D['gun'] @ GUN_R @ A(-1, 0, 0)
    slack = np.sqrt(max(.0, rest ** 2 - np.linalg.norm(b - a) ** 2)) * .75
    out = R @ unit(A(.7, .7, 0))
    P = bezier(a, a + back * (.05 + .3 * slack) - A(0, 0, .55 * slack), b + out * (.05 + .35 * slack) - A(0, 0, .55 * slack), b, np.linspace(0, 1, LINE_N + 1))
    keep = np.exp(-(np.linalg.norm(D['gun'] - D['chest']) / .02) ** 2) * np.exp(-(np.linalg.norm(p['tank']) / 6) ** 2 - (np.linalg.norm(p['tkat']) / .02) ** 2)      # (as she is built, it lies as it was modelled)
    Q = np.array([H['gun'] + D['gun'] @ (q - REST['gun']) for q in L0])
    P = P + (Q - P) * keep + np.sin(np.pi * np.linspace(0, 1, len(P)))[:, None] ** .8 * p['hose']
    _lay(LINES, P, D, H, D['gun'] @ A(1, 0, 0))
    # the chain hangs (in the game it swings by itself)
    from rig import SEG
    top = H['lowerarm.r'] + D['lowerarm.r'] @ (REST[LINKS[0]] - REST['lowerarm.r'])
    D[LINKS[0]], H[LINKS[0]] = D['lowerarm.r'], top
    at = top + D['lowerarm.r'] @ (SEG[LINKS[0]][1] - SEG[LINKS[0]][0])
    for i, n in enumerate(LINKS[1:]):
        h, t = SEG[n]
        was = D['lowerarm.r'] @ unit(t - h)
        d = unit(was * (.35 if i == 0 else .06) + A(0, 0, -1))
        ax = np.cross(was, d)
        D[n], H[n] = about(ax, np.degrees(np.arctan2(np.linalg.norm(ax), was @ d))) @ D['lowerarm.r'], at
        at = at + d * np.linalg.norm(t - h)


def hands(p, D, H):
    """The left hand (big or small) on the gun's front grip, wherever the right one points it."""
    from poser import REST, fr
    if p['fore'] <= 0 and p['fore2'] <= 0:
        return
    m = MIRROR
    R = {'hand.r': fr(p['fingers.r'], p['palm.r']) @ fr(ARM * m, PALM * m).T}
    G = aim(R) @ GUN_R
    slot = p['hand.r'] + R['hand.r'] @ (REST['handslot.r'] - REST['hand.r'])
    g = slot + G @ (FORE_GRIP - GRIP)
    fwd, left = G[:, 0], G[:, 1]
    if p['fore'] > 0:
        w = p['fore']
        f, pa = unit(fwd * .8 + G[:, 2] * -.1 + left * -.35), -left
        L = fr(f, pa) @ fr(ARM, PALM).T
        p['hand.l'] = p['hand.l'] * (1 - w) + w * (g - L @ (REST['handslot.l'] - REST['hand.l']))
        p['fingers.l'], p['palm.l'] = p['fingers.l'] * (1 - w) + w * f, p['palm.l'] * (1 - w) + w * pa
        p['curl.l'] = p['curl.l'] * (1 - w) + .8 * w
    if p['fore2'] > 0:
        w = p['fore2']
        f, pa = unit(fwd * .8 - left * .4), -left
        L = _frame(f, pa) @ _frame(ARM2, PALM2).T
        at = g - L @ (ARM2 * .040 + PALM2 * .016)
        Dc, Hc = D['chest'], H['chest']
        back = lambda v: Dc.T @ v
        p['Ls'] = p['Ls'] * (1 - w) + w * (back(at - Hc) + REST['chest'])
        p['Lsf'], p['Lsp'], p['Lsc'] = p['Lsf'] * (1 - w) + w * back(f), p['Lsp'] * (1 - w) + w * back(pa), p['Lsc'] * (1 - w) + .7 * w


def swing(trail, ks, pit, yaw, up, cp, air):
    """What comes after her, a beat late: the barrel (she goes up or tips forward: it hangs back, down and under), the antennae's ends."""
    roll = np.array([k['lean'][2] + k['turn'][2] for k in ks])
    tp, ty = trail(pit, 6, -.5, 16) + trail(up, 6, -1.6, 16), trail(yaw, 7, .6, 18) - trail(roll, 6, .3, 8)
    nod = np.array([k['hd'][0] + k['turn'][0] for k in ks])
    an = trail(nod, 4, -.6, 20)

    def own(f, k, p):
        p['tank'] = p['tank'] + A(tp[f], ty[f], 0)
        p['an'] = p['an'] + an[f]
    return own
