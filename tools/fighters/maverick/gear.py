"""What only Maverick has: hands that open into wings, a head that keeps still while he rocks, and a load on his back that is always a beat late
(crate, bombs, fuses, pouch, jacket fronts, tail); and the shape of his feet. Used by kit/poser.py and kit/motion.py.

A wing is told by six angles (L/Rwa, degrees): the upper arm's height over level and how far back it points, the same two for the forearm, its pitch (+ front
edge up) and how far it is folded shut (0 spread .. 1). They are measured from level, not from his chest, so a wing stays flat when he leans. L/Rwg is how much of a
wing it is: 0 a hand, placed like anybody's hand; 1 a wing."""
import os

import numpy as np

from anatomy import *

S2 = (('.l', 'L', np.eye(3)), ('.r', 'R', np.diag([-1., 1, 1])))
HANDS = [f'{n}{i}{s}' for s in ('.l', '.r') for n in DIGITS for i in (1, 2, 3)] + [f'thumb{i}{s}' for s in ('.l', '.r') for i in (1, 2)]
FANS = [n + s for s in ('.l', '.r') for n in FAN]
SCALED = [*FANS, *(n + s for s in ('.l', '.r') for n in ('cuff', 'wrist_down', 'hand', 'one1', 'two1', 'three1', 'bomb')), 'pouch', 'crate', 'neck2', 'stick_a.l', 'stick_a.r', 'goggles', 'tongue1']   # bones whose clips keep place and size too
LOOSE = [*HANDS, *FANS, 'hand.l', 'hand.r', 'wrist_down.l', 'wrist_down.r']           # (feathers may brush the floor without lifting him off it)
STRIPS = {n: [f'cloth_{n}.{i:02d}' for i in range(len(pts))] for n, (_, pts) in CLOTH.items()}
BOOT = [A(x, y, -.080) for x, y in ((-.030, .055), (.010, .060), (-.024, -.020), (.040, -.010))]                      # points of his sole, off the ankle
CAP = [A(x, y, -.034) for x, y in ((-.060, -.140), (.037, -.160), (.130, -.088), (.000, -.040))]                      # and of his toes, off the joint they bend at
FOOT, PAW = (-.052, .050, .080), (-.012, .110, .050)                                  # heel, where the toes bend, height of the joint
PREVIEW = bool(os.environ.get('PREVIEW'))                                             # (the crest and the goggles' ties swing: in the game they do that themselves)
HANG_WING = A(-44, 0, -44, 0, 0, 1)                                                   # a wing that hangs just as the hand does


def pose():
    p = {'pouch': A(0, 0), 'puff': 0.0, 'crate': A(0, 0, 0), 'crate_up': 0.0, 'tail': A(0, 0, 0), 'reach': 0.0, 'crest': A(0, 0), 'tie': A(0, 0)}
    for s, _, _ in S2:
        p['wg' + s], p['wa' + s], p['fx' + s], p['q' + s], p['spread' + s], p['grip' + s] = 0.0, HANG_WING.copy(), 0.0, np.zeros(4), 0.0, 0.0
        p['bomb' + s], p['bomb_up' + s], p['fuse' + s], p['flap' + s] = A(0, 0), 0.0, A(0, 0), A(0, 0)
        p['bh' + s], p['bz' + s], p['th' + s], p['tz' + s] = 0.0, 1.0, 0.0, 1.0
    p['gog'], p['tg'] = 0.0, 0.0
    return p


def key():
    """L/Rwg, L/Rwa: wings (above). fx: feathers bent up by the air (degrees). q: extra curl of each feather finger and the thumb (degrees); sp: fingers spread.
    pouch: swung back, to his left; puff: blown up (1: a fifth bigger). crate: turned on his back; crup: metres off it. fu: a fuse bent back, to his left.
    bh / bz: his bomb of that side in that hand (0 on the crate .. 1) and its size (0: gone); th / tz: the same for a stick of dynamite off his vest.
    gog: goggles pulled down over his eyes. tg: tongue out. tail: up, to his left, fanned out. reach: metres his neck is stretched. fl: 1 in a clip off the floor: the floor is there all the same, now. still: how much of his rocking his neck takes out before it gets to his head."""
    k = {'pouch': A(0, 0), 'puff': 0.0, 'crate': A(0, 0, 0), 'crup': 0.0, 'tail': A(0, 0, 0), 'reach': 0.0, 'still': 0.0, 'grip': 0.0, 'gog': 0.0, 'tg': 0.0, 'fl': 0.0}
    for _, U, _ in S2:
        k[U + 'wg'], k[U + 'wa'], k[U + 'fx'], k[U + 'q'], k[U + 'sp'], k[U + 'fu'] = 0.0, HANG_WING.copy(), 0.0, np.zeros(4), 0.0, A(0, 0)
        k[U + 'bh'], k[U + 'bz'], k[U + 'th'], k[U + 'tz'] = 0.0, 1.0, 0.0, 1.0
    return k


def place(k, p):
    p['pouch'], p['puff'], p['crate'], p['crate_up'], p['tail'], p['reach'] = k['pouch'].copy(), k['puff'], k['crate'].copy(), k['crup'], k['tail'].copy(), k['reach']
    for s, U, _ in S2:
        p['wg' + s], p['wa' + s], p['fx' + s], p['q' + s], p['spread' + s], p['fuse' + s], p['grip' + s] = k[U + 'wg'], k[U + 'wa'].copy(), k[U + 'fx'], k[U + 'q'].copy(), k[U + 'sp'], k[U + 'fu'].copy(), k['grip']
        p['bh' + s], p['bz' + s], p['th' + s], p['tz' + s] = (k[U + n] for n in ('bh', 'bz', 'th', 'tz'))
    p['gog'], p['tg'] = k['gog'], k['tg']


def neck(p, child):
    from poser import eul
    child('neck', eul(p['neck'] * .55))
    child('neck2', eul(p['neck'] * .45), A(0, 0, 1) * p['reach'])


def solve(p, child):
    from poser import eul, rx, ry, rz
    child('pouch', rx(p['pouch'][0]) @ rz(p['pouch'][1]))
    child('pouch_tip', rx(p['pouch'][0] * .7) @ rz(p['pouch'][1] * .6))
    child('tongue1', rx(-14 * p['tg']), A(0, -.95, .30) * .150 * p['tg'])
    child('tongue2', rx(-26 * p['tg']))
    child('goggles', rx(46 * p['gog']), A(0, -.047, -.034) * p['gog'])
    child('crate', eul(p['crate']), A(0, .30, .95) * p['crate_up'])
    for s, _, S in S2:
        child('bomb' + s, rx(p['bomb' + s][0]) @ ry(p['bomb' + s][1]), A(0, 0, 1) * p['bomb_up' + s])
        child('fuse' + s, rx(-p['fuse' + s][0]) @ ry(p['fuse' + s][1]))
        child('jacket' + s, rx(-p['flap' + s][0]) @ ry(p['flap' + s][1]))
        child('stick_a' + s, rx(-p['flap' + s][0] * .35))
        child('stick_b' + s, rx(-p['flap' + s][0] * .45))
    up, side, fan = p['tail']
    for n, g in (('tail_m', 0), ('tail_l', 1), ('tail_r', -1)):
        child(n, rz(side + g * fan) @ rx(up * (1 if g == 0 else .85)))
    for n, bs in STRIPS.items():
        a, b = p['crest'] if n in CREST else p['tie']
        for i, b_ in enumerate(bs):
            child(b_, rx(-a * (.6 + .3 * i)) @ ry(b * (.6 + .3 * i)))


def leg(p, child, s, v):
    from poser import rx, rz
    m = 1 if s == '.l' else -1
    for n, g in (('in', -1), ('mid', 0), ('out', 1)):
        child(f'toe_{n}{s}', rz(g * m * .22 * abs(p['grip' + s])) @ rx(p['grip' + s]))


def scale(p):
    """The feathers that are only there in flight grow as the wing opens, and the fleece cuff gives way to the down over his wrist."""
    from sdf import smooth
    out = {'pouch': (1 + .16 * p['puff'], 1 + .10 * p['puff'], 1 + .14 * p['puff'])}
    for s, _, _ in S2:
        w = float(np.clip(p['wg' + s], 0, 1))
        k = 1 + (OPEN_HAND[1] - 1) * w
        out['hand' + s] = (k,) * 3
        out['bomb' + s], out['stick_a' + s] = (max(.001, p['bz' + s]),) * 3, (max(.001, p['tz' + s]),) * 3
        for n, (_, g) in OPEN.items():
            out[n + '1' + s] = ((1 + (g - 1) * w) / k,) * 3
        out['cuff' + s] = (max(.001, 1 - float(smooth(.15, .60, w))),) * 3
        out['wrist_down' + s] = (max(.001, float(smooth(.12, .55, w))),) * 3
        for i, n in enumerate(FAN):                                                   # (from the hand inwards, one after another, as a fan is drawn)
            out[n + s] = (max(.001, float(smooth(.08 + .07 * i, .66 + .08 * i, w))),) * 3
    return out


def free(p, D, H):
    """What he has taken in his hand: a bomb off the crate, which keeps itself upright, or a stick off his vest, held in his fist with the fuse at the thumb."""
    from poser import PARENT, REST, toward
    for s, _, S in S2:
        for n, w, goal, R in (('bomb' + s, p['bh' + s], H['handslot' + s] + D['hand' + s] @ (S @ PALM) * .066, np.eye(3)),
                              ('stick_a' + s, p['th' + s], H['handslot' + s] + D['hand' + s] @ (S @ FWD) * .046, D['hand' + s] @ frame(S @ FWD, S @ PALM) @ frame(S @ STICK_WAY['a'], S @ PALM).T)):
            if w <= 0:
                continue
            was, at = D[n], H[n]
            to, on = toward(was, R, w), at + (goal - at) * w
            if n[0] == 's':                                                           # (its bone starts at the fuse: it is the middle that's held)
                on = on + to @ (S @ STICK_WAY['a']) * STICK_H * w
            for c in PARENT:                                                          # (its own fuse goes with it)
                q = c
                while q is not None and q != n:
                    q = PARENT[q]
                if q == n and c != n:
                    H[c], D[c] = on + to @ was.T @ (H[c] - at), to @ was.T @ D[c]
            D[n], H[n] = to, on


# --- Hands and wings -------------------------------------------------------------------------------------------------------------------------
def frame(a, b):
    a = unit(a)
    b = unit(b - a * (a @ b))
    return np.stack([a, b, np.cross(a, b)], 1)


_e = swept(OPEN_HAND[0])
FLAT = frame(_e, -OUTER) @ frame(ARM, PALM).T                                         # the hand laid flat into the wing, off the forearm


def _swing(a, b):
    from poser import about
    ax = np.cross(a, b)
    return about(ax, np.degrees(np.arctan2(np.linalg.norm(ax), a @ b)))


LEAD = {n: _swing(FLAT @ unit(DIGITS[n][0][3] - DIGITS[n][0][0]), swept(a)) @ FLAT for n, (a, _) in OPEN.items()}     # and its three feathers, off the forearm


def level(chest):
    """The space wings are told in: his chest's own way round and lean to the side, without its tip forward."""
    x = chest[:, 0]
    z = unit(A(0, 0, 1) - x * x[2])
    return np.stack([x, np.cross(z, x), z], 1)


def blade(up, back, pitch):
    """A stretch of wing (the left's): along it, and toward its trailing edge."""
    u, b, q = np.radians([up, back, pitch])
    along = A(np.cos(u) * np.cos(b), np.cos(u) * np.sin(b), np.sin(u))
    aft = A(-np.sin(b), np.cos(b), 0)
    return along, aft * np.cos(q) - np.cross(along, aft) * np.sin(q)


def hand(p, child, s, m, D):
    from poser import about, ry, toward
    S = S2[0 if s == '.l' else 1][2]
    w = float(np.clip(p['wg' + s], 0, 1))
    k = w * w * (3 - 2 * w)
    up, back, fup, fback, pitch, fold = p['wa' + s]
    bend = p['fx' + s]
    if w > 0:
        L = level(D['chest'])
        put = lambda R: L @ S @ R @ S                                                 # (a turn told for the left wing, in level space)
        lift = np.clip(.22 * (up + 44), -6, 30)
        child('shoulder' + s, toward(D['chest'].T @ D['shoulder' + s], S @ ry(-lift) @ S, k))
        Ru = put(frame(*blade(up, back, pitch * .6)) @ frame(ELBOW - SHOULDER, BACK).T)
        Rf = put(frame(*blade(fup, fback, pitch)) @ frame(FORE, BACK).T)
        U, F, was = toward(D['upperarm' + s], Ru, k), toward(D['lowerarm' + s], Rf, k), D['hand' + s]
        child('upperarm' + s, D['shoulder' + s].T @ U)
        child('lowerarm' + s, U.T @ F)
        child('hand' + s, F.T @ toward(was, F @ S @ about(-BACK, .35 * bend) @ FLAT @ S, k))
        child('handslot' + s, np.eye(3))
    child('cuff' + s, np.eye(3))
    child('wrist_down' + s, np.eye(3))
    c = 60 * p['curl' + s]
    for j, (n, g) in enumerate((('one', 1), ('two', .1), ('three', -1))):
        a = c + p['q' + s][j]
        shut = about(PALM, g * p['spread' + s]) @ about(-FWD, a)
        d = swept(OPEN[n][0])
        lead = about(-BACK, .35 * bend) @ FLAT
        lie = about(OUTER, -(OPEN[n][0] - 14) * .7 * fold) @ LEAD[n]
        flat = lead.T @ about(np.cross(d, OUTER), .55 * bend) @ lie
        child(f'{n}1{s}', S @ toward(shut, flat, k) @ S)
        ax = lie.T @ np.cross(d, OUTER)
        for i, (gc, gb) in ((2, (1.25, .45)), (3, (1.0, .45))):
            child(f'{n}{i}{s}', S @ toward(about(-FWD, a * gc), about(ax, gb * bend), k) @ S)
    t = (c + p['q' + s][3]) * .8 * (1 - k)
    for i in (1, 2):
        child(f'thumb{i}{s}', S @ about(PALM, (1.2 * p['spread' + s] if i == 1 else 0) * (1 - k)) @ about(-FWD * .6 - PALM * .6, t) @ S)
    for n, (r, t_, _) in FAN.items():
        d = unit(t_ - r)
        a = np.degrees(np.arctan2(d @ BACK, d @ FORE))
        shut = max(fold, 1 - k)
        child(n + s, S @ about(OUTER, -(a - 24) * .85 * shut) @ about(np.cross(d, OUTER), .7 * bend) @ S)


# --- What comes after him ----------------------------------------------------------------------------------------------------------------------
def spring(x, hz, damp, gain, cap):
    """What rides loosely on x (one value a frame): how far it is from where x has it. It overshoots and comes to rest."""
    w, dt = 2 * np.pi * hz, 1 / 60
    y, v = np.zeros(len(x)), 0.0
    for lap in range(3 if abs(x[0] - x[-1]) < 1e-6 else 1):                           # (a loop runs until it meets itself)
        q = x[0] + (y[-1] if lap else 0.0)
        for i in range(len(x)):
            for _ in range(2):
                v += (w * w * (x[i] - q) - 2 * damp * w * v) * dt / 2
                q += v * dt / 2
            y[i] = q - x[i]
    return cap * np.tanh(gain * y / cap)


def swing(trail, ks, pit, yaw, up, cp, air):
    """The crate lands on him late and hard, its bombs after it; the pouch is soft and slow; the jacket fronts and tail are light. Wing feathers bend against the stroke."""
    col = lambda n, i: np.array([k[n][i] for k in ks])
    roll = col('lean', 2) + col('sp', 2) + col('ch', 2) + col('turn', 2)
    turn = col('lean', 1) + col('sp', 1) + col('ch', 1) + col('turn', 1)
    side = col('hip', 0) * 100
    cu = spring(up, 4.2, .26, .0040, .020)                                            # metres off his back
    cp_, cr = spring(cp, 3.6, .34, .22, 5), spring(roll + .7 * side, 3.4, .30, .42, 6.5)
    bu, br = np.maximum(0, spring(up + 100 * cu, 5.6, .22, .0034, .013)), spring(roll + .7 * side + cr, 4.4, .22, .55, 9)
    fp, fr = spring(up + 100 * cu, 5.0, .16, 2.4, 24) + spring(cp, 4.6, .18, .6, 16), spring(roll + side, 4.6, .16, 1.1, 18)
    nod = col('hd', 0) + col('turn', 0)
    pp, py = spring(up, 2.3, .22, 2.6, 13) + spring(nod, 2.1, .24, .55, 13), spring(col('hd', 1) + col('turn', 1) + .8 * side, 2.0, .22, .55, 12)
    pu = spring(up, 2.6, .24, .16, .5)
    jp, jr = spring(up, 3.0, .20, 1.8, 16) + spring(cp, 2.8, .22, -.5, 14), spring(roll + turn * .4 + side, 2.8, .20, .5, 8)
    tp, ty = spring(up, 3.4, .24, 2.6, 24) + spring(pit, 3.0, .3, .35, 14), spring(turn + 2.2 * side, 3.0, .22, .8, 22)
    flex = {U: spring(col(U + 'wa', 2), 5.2, .55, .62, 24) for U in 'LR'}
    if PREVIEW:
        kp, kr = spring(up, 5.0, .7, .5, 4) + spring(nod, 5.0, .7, .10, 4), spring(col('hd', 1) + side, 5.0, .7, .10, 3)
        zp, zr = spring(up, 2.6, .2, 2.2, 22) + spring(nod, 2.4, .2, .7, 18), spring(col('hd', 1) + 1.5 * side, 2.4, .2, .8, 20)

    def own(f, k, p):
        p['crate'] = p['crate'] + A(cp_[f] - 90 * cu[f], 0, cr[f])
        p['crate_up'] = max(-.005, p['crate_up'] + cu[f])
        p['pouch'], p['puff'] = p['pouch'] + A(pp[f], py[f]), p['puff'] + pu[f]
        p['tail'] = p['tail'] + A(tp[f], ty[f], 0)
        for s, U, S in S2:
            g = S[0, 0]
            p['bomb_up' + s], p['bomb' + s] = bu[f] * (1 if g > 0 else .86), A(cp_[f] * .4, br[f])
            p['fuse' + s] = p['fuse' + s] + A(fp[f] * (1 if g > 0 else 1.15), fr[f])
            p['flap' + s] = A(jp[f], jr[f])
            p['fx' + s] = p['fx' + s] + flex[U][f] * p['wg' + s]
        if PREVIEW:
            p['crest'], p['tie'] = A(kp[f], kr[f]), A(zp[f], zr[f])
    return own


def hang(ks, ps, loop, air):
    steady(ps, [k['still'] for k in ks], loop)
    clear(ps, [1 if not air or k['fl'] > .5 else 0 for k in ks], air)


def clear(ps, floor, air):
    """Keeps his feather fingers out of the floor (they lie on it), and in a clip off the floor his toes: hand, wing or foot is lifted as much as it needs, a little before and after too, so nothing jumps."""
    from poser import eul, solve
    from rig import SEG
    n = len(ps)
    if not any(floor):
        return
    tips = {s: [(b, SEG[b][1], SEG[b][0]) for b in (d + '3' + s for d in DIGITS)] for s in ('.l', '.r')}
    toes = {s: [('toes' + s, TOES[t][1] * A(m[0, 0], 1, 1), SEG['toes' + s][0]) for t in TOES] for s, _, m in S2}
    look = [f for f in range(n) if floor[f]]
    for _ in range(4):
        need = {(w, s): np.zeros(n) for w in ('hand', 'foot') for s in ('.l', '.r')}
        for f in look:
            D, H, _, _ = solve(ps[f])
            for w, q in (('hand', tips), ('foot', toes if air else {})):
                for s, pts in q.items():
                    need[w, s][f] = max(0, .004 - min((D[b] @ (t - h) + H[b])[2] for b, t, h in pts))
        if max(x.max() for x in need.values()) < .003:
            return
        for (w, s), x in need.items():
            if x.max() < .003:
                continue
            i = np.arange(n)
            wide = np.maximum.reduce([np.interp(i + d, i, x) for d in (-1, 0, 1)])
            g = np.exp(-.5 * ((i[:, None] - i) / 1.6) ** 2)
            x = np.maximum(x, (g @ wide) / g.sum(1))
            for f in range(n):
                p, up = ps[f], eul(ps[f]['turn']).T @ A(0, 0, x[f]) if 'turn' in ps[f] else A(0, 0, x[f])
                if x[f] < 1e-4:
                    continue
                if w == 'foot':
                    p['ankle' + s] = p['ankle' + s] + up
                else:
                    p['hand' + s] = p['hand' + s] + up * (1 - p['wg' + s])
                    p['wa' + s] = p['wa' + s] + A(130, 0, 190, 0, 0, 0) * up[2] * p['wg' + s]


def steady(ps, share, loop):
    """His head keeps its place while he rocks: the neck bends, leans and stretches to make up for it, as a bird's does. share: 0 not at all .. 1 all of it, a frame."""
    from poser import torso
    if max(share) <= 0:
        return
    at = np.array([torso(p)[1]['head'] for p in ps])
    n = len(ps) - 1 if loop else len(ps)
    if loop:
        want = np.repeat(at[:n].mean(0)[None], len(ps), 0)
    else:                                                                             # (what is quick is rocking; what is slow is him moving his head)
        t = np.arange(len(ps))
        g = np.exp(-.5 * ((t[:, None] - t) / 9.0) ** 2)
        want = (g @ at) / g.sum(1, keepdims=True)
    done = {}
    for p, a, w, q in zip(ps, at, want, share):
        if q <= 0 or id(p) in done:
            continue
        done[id(p)] = 1
        goal = a + (w - a) * q
        for _ in range(4):
            here = torso(p)[1]['head']
            miss = goal - here
            if np.linalg.norm(miss) < 2e-4:
                break
            J = np.zeros((3, 3))
            for i, (n_, e, h) in enumerate((('neck', A(1, 0, 0), 1.0), ('neck', A(0, 0, 1), 1.0), ('reach', 1.0, .002))):
                old = p[n_]
                p[n_] = old + e * h
                J[:, i] = (torso(p)[1]['head'] - here) / h
                p[n_] = old
            d = np.linalg.solve(J.T @ J + np.diag([1e-6, 1e-6, 1e-3]), J.T @ miss)
            p['neck'] = p['neck'] + A(np.clip(d[0], -14, 14), 0, np.clip(d[1], -14, 14))
            p['reach'] = float(np.clip(p['reach'] + d[2], -.022, .030))
