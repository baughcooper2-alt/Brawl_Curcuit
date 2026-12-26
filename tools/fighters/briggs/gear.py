"""What only Briggs has: a crate that rides on his back (and can come off it), rocks that sink when somebody else needs the room, a helmet that
gets knocked about, its headlamp, and everything he pulls out (gadgets.py); and the shape of his boots (used by kit/poser.py and kit/motion.py)."""
import numpy as np

from anatomy import *

SCALED = GADGETS + ('lamp_beam', 'pack', 'ore', 'helmet')                           # bones whose clips keep size and place too
BOOT = [A(x, y, -0.118) for x in (-0.085, 0.085) for y in (0.138, 0.0, -0.090)]
CAP = [A(x, y, -0.053) for x, y in ((-0.090, -0.030), (0.090, -0.030), (0.0, -0.090), (0.0, 0.03))]
FOOT, PAW = (-0.138, 0.145, 0.120), (-0.04, 0.10, 0.10)                             # heel, ball, height of the joint
LOOSE = [b[0] for b in bones() if b[0].startswith('cloth_')]
HELD = ('rail', 'tnt', 'plunger', 'nugget', 'gem', 'lunch')
SET = ('gems', 'seat', 'cart')

# For each thing he pulls out, how big it is (0: away). Held ones also say where (h): 0 in his right hand, -1 in his left, 1 between the two, and
# how far they're turned about their own x there (r). Set ones stand at a place on the floor (at) and turned (tr: pitch, yaw, roll).
# pk: his crate's own tilt (pitch, yaw, roll); pkw 1: it's off his back, at pkat, turned pktr; ore: how much of the rocks show;
# hat: the helmet's tilt; hatup: how far it's off his head; beam: his headlamp's light.
KEYS = dict(pk=A(0, 0, 0), pkw=0.0, pkat=A(0, 0.3, 0.6), pktr=A(0, 0, 0), ore=1.0, hat=A(0, 0, 0), hatup=0.0, beam=0.0)
for _n in HELD:
    KEYS.update({_n: 0.0, _n + 'h': 0.0, _n + 'r': 0.0})
for _n in SET:
    KEYS.update({_n: 0.0, _n + 'at': A(0, 0, 0), _n + 'tr': A(0, 0, 0)})
copy = lambda: {n: (v.copy() if isinstance(v, np.ndarray) else v) for n, v in KEYS.items()}


def pose():
    return {**copy(), '_pk': np.zeros(3), '_hat': np.zeros(3), '_up': 0.0}


key = copy


def place(k, p):
    p.update({n: (k[n].copy() if isinstance(k[n], np.ndarray) else k[n]) for n in KEYS})


def _frame(d, o):
    d = unit(d)
    o = unit(o - d * (o @ d))
    return np.stack([d, o, np.cross(d, o)], 1)


def solve(p, child):
    from poser import eul, rx
    child('pack', eul(p['pk'] + p['_pk']))
    child('ore', np.eye(3), A(0, 0, -0.26 * (1 - p['ore'])))
    child('helmet', eul(p['hat'] + p['_hat']), A(0, 0, p['hatup'] + p['_up']))
    child('lamp_beam', np.eye(3))
    for g in GADGETS:
        child(g, np.eye(3))
    p['_thigh'] = {}


def leg(p, child, s, v):
    """The pouches ride up off a raised thigh; the kerchief lies on a folded chest."""
    from poser import rx
    flex = np.degrees(np.arctan2(-v[1], -v[2]))
    child('pouch' + s, rx(-0.62 * np.clip(flex - 22, 0, 85)))
    if s == '.r':
        for n in LOOSE:
            child(n, np.eye(3))


def carry(p, D, H):
    """What he holds, now that his hands are placed (kit/poser.py); the crate when it's off his back."""
    from poser import about, eul, toward
    if p['pkw'] > 0:
        w = p['pkw']
        rel = D['pack'].T @ (H['ore'] - H['pack'])
        dr = D['pack'].T @ D['ore']
        H['pack'] = H['pack'] * (1 - w) + p['pkat'] * w
        D['pack'] = toward(D['pack'], eul(p['pktr']), w)
        H['ore'], D['ore'] = H['pack'] + D['pack'] @ rel, D['pack'] @ dr
    slot, turn = {}, {}
    for s, m in (('.l', A(1, 1, 1)), ('.r', MIRROR)):
        slot[s] = H['hand' + s] + D['hand' + s] @ ((ARM * 0.105 + PALM * 0.040) * m)
        turn[s] = D['hand' + s] @ _frame(FWD * m, PALM * m)
    x = slot['.l'] - slot['.r']
    mid = _frame(x if np.linalg.norm(x) > 1e-3 else A(1, 0, 0), D['chest'] @ A(0, 0.15, 1))
    for g in HELD:
        if p[g] <= 0:
            H[g] = H['chest']
            continue
        h = p[g + 'h']
        s = '.r' if h >= 0 else '.l'
        R, at = turn[s], slot[s]
        if h > 0:
            R, at = toward(R, mid, h), at * (1 - h) + (slot['.l'] + slot['.r']) / 2 * h
        H[g], D[g] = at, R @ about(A(1, 0, 0), p[g + 'r'])
    for g in SET:
        H[g], D[g] = (p[g + 'at'].copy(), eul(p[g + 'tr'])) if p[g] > 0 else (H['chest'], np.eye(3))


def scale(p):
    big = lambda v: (max(0.02, float(v)) / SMALL,) * 3 if v > 0 else (0.05,) * 3
    out = {g: big(p[g]) for g in GADGETS}
    out['lamp_beam'] = big(p['beam'])
    out['ore'] = (0.25 + 0.75 * min(1, p['ore'] * 1.4),) * 3
    return out


def swing(trail, ks, pit, yaw, up, cp, air):
    """The crate lags behind his back and slaps into it; the helmet hops when he drops and lags behind his head."""
    hd = np.array([k['hd'][0] + k['turn'][0] for k in ks])
    hy = np.array([k['hd'][1] + k['turn'][1] for k in ks])
    hr = np.array([k['hd'][2] + 0.5 * k['turn'][2] for k in ks])
    rl = np.array([k['lean'][2] + k['ch'][2] for k in ks])
    pp = trail(cp, 3, -0.40, 13) + trail(up, 3, -1.5, 13)
    py, pr = trail(yaw, 3, 0.45, 14), trail(rl, 3, 0.55, 12)
    hp, hw, hl = trail(hd, 2.5, 0.40, 9) + trail(up, 2.5, 0.5, 5), trail(hy, 2.5, 0.35, 10), trail(hr, 2.5, 0.35, 9)
    hu = np.clip(trail(up, 3, 0.0016, 0.022), 0, 0.022)
    hang = np.array([-np.clip(0.32 * (k['lean'][0] + k['sp'][0] + k['ch'][0]), 0, 15) for k in ks])       # (it hangs: bent forward, its foot swings in to his back)

    def own(f, k, p):
        p['_pk'] = A(np.clip(pp[f], -16, 9) + hang[f], py[f], pr[f])
        p['_hat'], p['_up'] = A(hp[f], hw[f], hl[f]), hu[f]
    return own


def on_floor(P):
    """What the floor holds up: him, not his claws (they dig in)."""
    q = P * np.where(P[:, :1] < 0, MIRROR, A(1, 1, 1))
    return ~((q[:, 0] > 0.30) & ((q - WRIST) @ ARM > 0.075))
