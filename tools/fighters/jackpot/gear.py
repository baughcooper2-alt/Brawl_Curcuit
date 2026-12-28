"""What only Jackpot has: a tail as big as his chest, a hat that comes off, and everything he conjures (gadgets.py); and the shape of his
shoes (used by kit/poser.py and kit/motion.py)."""
import numpy as np

from anatomy import *

REST = {b[0]: b[2] for b in bones()}

SCALED = GADGETS + ('hat',)                                                        # bones whose clips keep size and place too
BOOT = [A(x, y, -ANKLE[2]) for x in (-0.034, 0.034) for y in (0.050, 0.0, -0.060)]
CAP = [A(x, y, -BALL[2]) for x, y in ((-0.036, -0.030), (0.036, -0.030), (0.0, -0.066), (0.0, 0.0))]
FOOT, PAW = (-0.050, 0.090, float(ANKLE[2])), (-0.012, 0.090, 0.046)                # heel, ball, height of the joint
LOOSE = [b[0] for b in bones() if b[0].startswith('cloth_')]
TAILS = [f'tail.{i:02d}' for i in range(6)]
HELD = ('card_r', 'card_l', 'chip', 'dice', 'fan', 'deck', 'knuckles', 'fist', 'brolly', 'canopy', 'lid', 'bag')
SET = ('c1', 'c2', 'c3', 'c4', 'c5', 'c6', 'bigchip', 'wheel', 'slot', 'stool', 'table')
FLOOR = ('slot', 'stool', 'table')                                                  # (these stand up: x to his right, y up, z behind him)
GUN = ('brolly', 'canopy', 'bag')                                                  # gripped across the palm, not along the fingers

# How big each thing is (0: away). Held ones: h (1: in his left hand; card_l lives there anyway), t (its own tilt: about its length, its face,
# its width), o (moved along those). Set ones: at (a place in his own standing space), tr (pitch, yaw, roll).
# ring: his six cards circling him (how big), rr how far out, rturn how far round, rz how high off his hips, rtilt the ring's tilt (pitch, roll).
# pull: the machine's lever, degrees. hat: its tilt; hatup: how far it's off his head; hath: 1 it's in his right hand.
# Lhat, Rhat: 1 that hand's on the brim, wherever his head is. lidw: 1 the lid lies at lidat (turned lidtr), not in his hand.
# tail: (pitch, yaw) of the whole of it, + is up / to his left; tcurl: how much its tip rolls up; wag: it sways.
KEYS = dict(ring=0.0, rr=0.30, rturn=0.0, rz=0.10, rtilt=A(0, 0), pull=0.0, hat=A(0, 0, 0), hatup=0.0, hath=0.0, tail=A(0, 0), tcurl=0.0, wag=0.0,
            Lhat=0.0, Rhat=0.0, lidw=0.0, lidat=A(0, 0, 0.03), lidtr=A(0, 0, 0))
for _n in HELD:
    KEYS.update({_n: 0.0, _n + 'h': 1.0 if _n == 'card_l' else 0.0, _n + 't': A(0, 0, 0), _n + 'o': A(0, 0, 0)})
for _n in SET:
    KEYS.update({_n: 0.0, _n + 'at': A(0, -0.3, 0.6), _n + 'tr': A(0, 0, 0)})
copy = lambda: {n: (v.copy() if isinstance(v, np.ndarray) else v) for n, v in KEYS.items()}
STANDS = np.stack([A(-1, 0, 0), A(0, 0, 1), A(0, 1, 0)], 1)
CARDUP = np.stack([A(0, 0, 1), A(0, -1, 0), A(1, 0, 0)], 1)                          # a card standing up, its face ahead


def pose():
    return {**copy(), '_tail': np.zeros((6, 2)), '_hat': np.zeros(3), '_up': 0.0}


key = copy


def place(k, p):
    p.update({n: (k[n].copy() if isinstance(k[n], np.ndarray) else k[n]) for n in KEYS})


def onhat(p, D, H, s, w=1.0):
    """Finger and thumb on the brim, over his ear: out of the way of his face."""
    m = MIRROR if s == '.r' else A(1, 1, 1)
    R = D['head']
    spot = H['head'] + R @ (HAT * A(0, 1, 1) + A(0.190, 0.012, -0.030 + p['hatup']) * m - REST['head'])
    for n, v in (('hand', spot), ('fingers', R @ (A(-0.80, -0.18, 0.52) * m)), ('palm', R @ (A(-0.52, 0.05, -0.85) * m)), ('elbow', D['chest'] @ (A(1, 0.45, 0.15) * m))):
        p[n + s] = p[n + s] * (1 - w) + v * w
    p['curl' + s] = p['curl' + s] * (1 - w) + 0.42 * w


def hands(p, D, H):
    for s, n in (('.l', 'Lhat'), ('.r', 'Rhat')):
        if p[n] > 0:
            onhat(p, D, H, s, p[n])


def _frame(d, o):
    d = unit(d)
    o = unit(o - d * (o @ d))
    return np.stack([d, o, np.cross(d, o)], 1)


def solve(p, child):
    from poser import eul
    child('hat', eul(p['hat'] + p['_hat']), A(0, 0, p['hatup'] + p['_up']))
    for g in GADGETS:
        child(g, np.eye(3))
    for i, n in enumerate(TAILS):
        k = (0.55, 0.30, 0.15, 0.10, 0.05, 0.05)[i]
        child(n, eul((p['tail'][0] * k + p['tcurl'] * (0, 0.10, 0.2, 0.25, 0.25, 0.2)[i] + p['_tail'][i][0], p['tail'][1] * k + p['_tail'][i][1], 0)))
    p['_thigh'] = {}


def leg(p, child, s, v):
    """The coat's tails ride up off a raised thigh, and off one that goes back."""
    from poser import rx, ry
    m = 1 if s == '.l' else -1
    flex, out = np.degrees(np.arctan2(-v[1], -v[2])) - 3, np.degrees(np.arctan2(v[0], -v[2])) - 6
    up, back = np.clip(flex - 14, 0, 95), np.clip(-flex - 4, 0, 80)
    turn = {'side': rx(-0.42 * up + 0.55 * back) @ ry(-(0.70 * np.clip(out, 0, 60) + 0.12 * up) * m), 'back': rx(0.80 * back + 0.10 * up)}
    for n in LOOSE:
        a, i = n.split('.')
        if a.endswith(s.replace('.', '_')):
            child(n, turn[a.split('_')[2]] if i == '00' else np.eye(3))


def carry(p, D, H):
    """What he holds, now that his hands are placed (kit/poser.py), and what hangs in the air round him."""
    from poser import about, eul, toward
    twist = lambda t: about(A(1, 0, 0), t[0]) @ about(A(0, 1, 0), t[1]) @ about(A(0, 0, 1), t[2])
    for g in HELD:
        if p[g] <= 0:
            H[g] = H['chest']
            continue
        got = []
        for s, m in (('.r', MIRROR), ('.l', A(1, 1, 1))):
            h = D['hand' + s]
            if g in GUN:
                R, at = h @ _frame(FWD * m, PALM * m), H['handslot' + s]
            elif g in ('fist', 'knuckles'):
                R, at = h @ _frame(ARM * m, -PALM * m), H['hand' + s] + h @ (ARM * m) * 0.030
            elif g == 'lid':
                R, at = h @ _frame(FWD * m, -PALM * m), H['hand' + s] + h @ ((ARM * 0.040 - PALM * 0.045) * m)
            elif g == 'dice':
                R, at = h @ _frame(FWD * m, PALM * m), H['hand' + s] + h @ ((ARM * 0.055 + PALM * 0.050) * m)
            else:
                R, at = h @ _frame(ARM * m, PALM * m), H['hand' + s] + h @ ((ARM * 0.080 + PALM * 0.016) * m)
            got.append((R, at))
        w = p[g + 'h']
        R, at = (toward(got[0][0], got[1][0], w), got[0][1] * (1 - w) + got[1][1] * w) if 0 < w < 1 else got[int(w)]
        D[g] = R @ twist(p[g + 't'])
        H[g] = at + D[g] @ p[g + 'o']
    if p['lidw'] > 0 and p['lid'] > 0:
        D['lid'], H['lid'] = toward(D['lid'], eul(p['lidtr']) @ STANDS, p['lidw']), H['lid'] * (1 - p['lidw']) + p['lidat'] * p['lidw']
    for g in SET:
        if p[g] > 0:
            H[g], D[g] = p[g + 'at'].copy(), eul(p[g + 'tr']) @ (STANDS if g in FLOOR else CARDUP if g[0] == 'c' else np.eye(3))
        else:
            H[g], D[g] = H['chest'], np.eye(3)
    if p['ring'] > 0:
        T = about(A(1, 0, 0), p['rtilt'][0]) @ about(A(0, 1, 0), p['rtilt'][1])
        for i in range(6):
            a = np.radians(p['rturn'] + 60 * i)
            o = A(np.sin(a), -np.cos(a), 0)
            g = f'c{i + 1}'
            H[g] = H['hips'] + A(0, 0, p['rz']) + T @ (o * p['rr'])
            D[g] = T @ np.stack([A(0, 0, 1), o, np.cross(A(0, 0, 1), o)], 1)          # (their faces look outward)
    # the machine's arm: on its left as it faces him
    H['lever'], D['lever'] = (H['slot'] + D['slot'] @ (A(-0.172, 0.42, 0.0) * max(p['slot'], 1e-3)), D['slot'] @ about(A(1, 0, 0), p['pull'])) if p['slot'] > 0 else (H['chest'], np.eye(3))
    if p['hath'] > 0:
        R = D['hand.r'] @ _frame(ARM * MIRROR, PALM * MIRROR) @ np.stack([A(0, 0, 1), A(0, 1, 0), A(-1, 0, 0)], 1).T
        rim = H['handslot.r'] - R @ A(0, 0, -0.01) + R @ A(-0.085, 0, 0)
        H['hat'], D['hat'] = H['hat'] * (1 - p['hath']) + rim * p['hath'], toward(D['hat'], R, p['hath'])


def scale(p):
    big = lambda v: (max(0.02, float(v)) / SMALL,) * 3 if v > 0 else (0.05,) * 3
    out = {g: big(p[g]) for g in GADGETS if g != 'lever'}
    out['lever'] = big(p['slot'])
    if p['ring'] > 0:
        out.update({f'c{i}': big(p['ring']) for i in range(1, 7)})
    out['hat'] = (1.0,) * 3
    return out


def swing(trail, ks, pit, yaw, up, cp, air):
    """His tail arrives late and pats the floor; the hat hops when he drops and lags behind his head."""
    tp = trail(pit, 4, 0.35, 34) + trail(up, 4, 3.4, 34)
    ty = trail(yaw, 4, 0.50, 36)
    hd = np.array([k['hd'][0] + k['turn'][0] for k in ks])
    hr = np.array([k['hd'][2] + 0.5 * k['turn'][2] for k in ks])
    hp, hl = trail(hd, 2.5, 0.22, 7) + trail(up, 2.5, 0.35, 4), trail(hr, 2.5, 0.25, 7)
    hu = np.clip(trail(up, 3, 0.0015, 0.020), 0, 0.020)

    def own(f, k, p):
        a = [np.sin(2 * np.pi * f / 66.0 - 0.75 * i) for i in range(6)]
        p['_tail'] = np.array([[tp[f] * (0.30, 0.22, 0.18, 0.14, 0.10, 0.06)[i], (ty[f] + k['wag'] * a[i]) * (0.25, 0.28, 0.24, 0.20, 0.16, 0.10)[i]] for i in range(6)])
        p['_hat'], p['_up'] = A(hp[f], 0, hl[f]), hu[f]
    return own


def on_floor(P):
    """What the floor holds up: all of him."""
    return np.ones(len(P), bool)
