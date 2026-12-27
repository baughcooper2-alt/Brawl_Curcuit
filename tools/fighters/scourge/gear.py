"""What only Scourge has: tentacles for hands, an anchor in one of them, and everything that hangs off him, swung by real physics
(kit/loose.py): face tendrils, coat skirt, sash, feathers, the anchor charm. The anchor in his hand has its own weight (heft). Used by kit/poser.py and kit/motion.py."""
import numpy as np

from anatomy import *
import loose
import rig
from anchor import BIG

TENTS = [f'{n}_{i + 1}' for n in TENT for i in range(TENT_N)]
SCALED = [*TENTS, 'lowerleg.l']                                               # (bones whose place and size are baked too)
BOOT = [A(x, y, -0.085) for x in (-0.045, 0.045) for y in (0.058, 0.0, -0.085)]
CAP = [A(x, y, z) for x, y, z in ((-0.045, -0.040, -0.030), (0.045, -0.040, -0.030), (0, -0.080, -0.028), (0, -0.075, 0.010))]
FOOT, PAW = (-0.055, 0.090, 0.085), (-0.012, 0.086, 0.048)                          # heel, ball, height of the joint
STEEL = (-0.055, 0.184, 0.084)                                                       # his right boot: armour, it tips up on its point
STIFF = {'.r': [A(0.010, -0.188, -0.084)]}
N_LOBE, N_THUMB = len(LOBE) - 2, len(THUMB) - 2
unit = lambda v: np.asarray(v, float) / max(1e-9, np.linalg.norm(v))


def about(axis, d):
    from poser import about as f
    return f(axis, d)


# --- Hands -----------------------------------------------------------------------------------------------------------------
def _follow(joints, path, inner, axis):
    """The turns (from the bind pose, in the hand) that lay a tentacle's bones along a path, its suckers facing the axis."""
    p = curve(path, 200)
    s = np.concatenate([[0], np.cumsum(np.linalg.norm(np.diff(p, axis=0), axis=1))])
    at = lambda q: np.array([np.interp(q, s, p[:, i]) for i in range(3)])
    ln = np.concatenate([[0], np.cumsum(np.linalg.norm(np.diff(joints, axis=0), axis=1))])
    P, out = np.eye(3), []
    for i in range(len(joints) - 1):
        a, b = at(ln[i]), at(ln[i + 1])
        d = unit(b - a)
        Q = loose.turn(P @ unit(joints[i + 1] - joints[i]), d) @ P
        c = (a + b) / 2
        want = axis[0] + axis[1] * ((c - axis[0]) @ axis[1]) - c
        want = unit(want) + FWD * 1.15                     # (his suckers show a little to the front, as in the art)
        want = unit(want - d * (want @ d))
        have = Q @ inner
        have = unit(have - d * (have @ d))
        Q = about(d, np.degrees(np.arctan2(np.cross(have, want) @ d, have @ want))) @ Q
        out.append(P.T @ Q)
        P = Q
    return out


def _wrap():
    c, ax = GRIP, ARM
    polar = lambda a, r, psi: WRIST + ARM * a + PALM * 0.010 + FWD * 0.006 + r * (-PALM * np.cos(np.radians(psi)) - FWD * np.sin(np.radians(psi)))
    lobe = [LOBE[1], polar(0.095, 0.066, 0), polar(0.145, 0.082, 8), polar(0.195, 0.072, 30), polar(0.232, 0.060, 72), polar(0.250, 0.056, 128), polar(0.262, 0.054, 180)]
    thumb = [THUMB[1], polar(0.105, 0.066, 184), polar(0.140, 0.074, 180), polar(0.185, 0.062, 174)]
    return _follow(LOBE[1:], lobe, PALM, (c, ax)), _follow(THUMB[1:], thumb, -PALM, (c, ax))


WRAP = None
# how the anchor (anchor.py) sits in his right hand, in the bind pose: its shank along his palm's length, turned to show a flat of its crown
HOLD = about(-ARM * MIRROR, -45) @ np.stack([PALM * MIRROR, np.cross(-ARM * MIRROR, PALM * MIRROR), -ARM * MIRROR], 1)


def hand(p, child, s, m, D):
    """grip 1: wrapped round what he holds; 0: his own curl (each bone toward his palm) and sway (forward)."""
    global WRAP
    if WRAP is None:
        WRAP = _wrap()
    from poser import toward
    child('cuff' + s, np.eye(3))
    child('epaulet' + s, toward(np.eye(3), D['shoulder' + s].T @ D['upperarm' + s], 0.22))
    S = np.diag(m)
    g = np.clip(p['grip' + s], 0, 1)
    hinge = np.cross(ARM, PALM)
    for n, k, sg in (('lobe', 0, 1), ('thumb', 1, -1)):
        for i, w in enumerate(WRAP[k]):
            R = about(PALM * sg, -p[n + '_sway' + s][i]) @ about(hinge, sg * p[n + s][i])
            R = toward(R, w, g) if g > 0 else R
            child(f'{n}{i + 1}{s}', S @ R @ S)


# --- What hangs -------------------------------------------------------------------------------------------------------------
def _outer(az):
    """The way a panel of his coat faces, the front ones turned to his sides."""
    a = np.radians(az)
    return unit(A(np.sin(a) * 1.8, -np.cos(a), 0))


# each face tendril's own life, no two alike: how fast it wobbles (the longer, the slower), how soon that dies, and how long a jolt takes to run down it (s); then the wave that always runs
# down it: how far the tip goes (of its length), waves a second, waves along it, the plane it sways in, where it starts
LIFE = {'curl_r': (2.00, 0.34, 0.20, 0.085, 0.56, 0.75, 20, 0.00), 'small_r': (2.20, 0.36, 0.16, 0.110, 0.66, 0.60, 75, 0.37),
        'mid_r': (1.60, 0.36, 0.27, 0.080, 0.41, 0.85, -25, 0.71), 'long': (1.40, 0.32, 0.36, 0.055, 0.34, 1.05, 10, 0.18),
        'mid_l': (1.55, 0.36, 0.30, 0.080, 0.49, 0.80, 50, 0.55), 'drop_l': (1.50, 0.42, 0.23, 0.080, 0.45, 0.70, -50, 0.86),
        'curl_l': (2.05, 0.36, 0.18, 0.085, 0.73, 0.70, -15, 0.29)}


SLAB = 0.016                                                     # how thick the coat is to his sash, inwards
OVER = tuple(n + i for n in ('coat_f.l', 'coat_fs.l', 'coat_s.l') for i in ('', '1', '2'))      # the panels his short sash tail lies over (fs: the cloth between the two)


def _chains():
    C, ch = {}, rig.CHAINS
    face = ('chest_', 'belly', 'hips_', 'upperarm.l', 'upperarm.r', 'cuff.l', 'cuff.r')
    for n in TENDRILS:                                           # heavy flesh: they ride along with his head, trail it a little, and wobble slowly to rest
        j, b, r = ch[n]
        hz, damp, late, reach, *swim = LIFE[n]
        reach *= np.linalg.norm(np.diff(j, axis=0), axis=1).sum()
        C[n] = loose.Chain(j, b, r, hz=(hz, hz * 0.8), damp=damp, throw=0.18, late=late, swim=(reach, *swim), weight=0.35, wind=0.12, fat=0.022 if n in ('long', 'mid_r', 'mid_l', 'drop_l') else 0.018, hits=face, limit=24)
    names = sorted(COAT, key=lambda n: -(COAT[n] - 360 if COAT[n] > 13 else COAT[n]))
    legs = ('hips_', 'thigh.l', 'thigh.r', 'knee.l', 'knee.r', 'shin.l', 'shin.r')
    for i, n in enumerate(names):
        j, b, r = ch[n]
        C[n] = loose.Chain(j, b, r, stiff=(0.060, 0.022), drag=0.050, weight=0.55, wind=1.0, fat=0.016, hits=legs, limit=46, out=_outer(COAT[n]), links=[(names[i + 1], 1.0)] if i + 1 < len(names) else [])
    for n in SASH:
        j, b, r = ch[n]
        C[n] = loose.Chain(j, b, r, hz=(2.0, 1.6), damp=0.45, throw=0.45, late=0.06, weight=0.6, wind=0.8, fat=0.010, hits=legs, limit=48)
    C['sash_b'].hits, C['sash_b'].out = legs + OVER, _outer(COAT['coat_f.l'])      # (the short tail lies on his coat; the long one hangs in its opening)
    for n in FEATHER:
        j, b, r = ch[n]
        C[n] = loose.Chain(j, b, r, hz=(5.0, 4.0), damp=0.75, throw=0.03, weight=0.05, wind=0.03, fat=0.0, limit=2)      # (stiff quills: they hardly sway)
    for s, m in SIDES:                                           # the bell cuffs swing on his forearms
        a = np.array([ELBOW + ARM * 0.030, ELBOW + ARM * 0.182]) * m
        C['cuff' + s] = loose.Chain(a, ['cuff' + s], 'lowerarm' + s, stiff=(0.011, 0.011), drag=0.09, weight=1.0, wind=0.10, fat=0.0, sag=1.0, limit=17)
    C['pendant'] = loose.Chain(np.array([KNOT, PENDANT, PENDANT - A(0, 0, 0.09)]), ['pendant1', 'pendant2'], 'hips', stiff=(0.02, 0.02), drag=0.13, weight=1.0, wind=0.05, fat=0.060, hits=legs, limit=70)
    return C


HUNG = _chains()
LOOSE = [b for c in HUNG.values() for b in c.bones]


FLARE = {'coat_f': (0.35, 0.10), 'coat_s': (1.15, 0.75), 'coat_b': (0.38, 0.06), 'coat_t': (0.08, 0.10)}      # (each panel's share: at the waist, and at each joint below)


def bend(k):
    """The coat's flare lifts it out from him by so many degrees, both sides alike: at rest it hangs."""
    out = {}
    for n, (root, more) in FLARE.items():
        for s, _ in SIDES:
            a = k['flare']
            if abs(a) > 0.01:
                z = np.radians(COAT[n + s])
                ax = A(-np.cos(z), -np.sin(z), 0)
                out[n + s] = about(ax, a * root), about(ax, a * more)
    return out


def body(D, H):
    """The solid shapes cloth and tendrils slide off: his own trunk and limbs, where the pose has them."""
    at = lambda b, q: H[b] + D[b] @ (np.asarray(q, float) - rig.SEG[b][0])
    out = {'chest_': (at('chest', (0, 0.010, 0.765)), at('chest', (0, 0.006, 0.665)), 0.126, 0.104), 'belly': (at('spine', (0, 0.006, 0.660)), at('spine', (0, 0.006, 0.590)), 0.090, 0.086),
           'hips_': (at('hips', (0, 0.006, 0.590)), at('hips', (0, 0.006, 0.520)), 0.088, 0.094)}
    for s, m in SIDES:
        out['upperarm' + s] = (H['upperarm' + s], H['lowerarm' + s], 0.066, 0.060)
        out['cuff' + s] = (H['lowerarm' + s], H['hand' + s], 0.060, 0.130)
        out['thigh' + s] = (H['upperleg' + s], H['lowerleg' + s], 0.074, 0.074 if s == '.l' else 0.062)
        out['knee' + s] = (at('lowerleg' + s, rig.SEG['lowerleg' + s][0] + A(0, -0.012, 0.030)), at('lowerleg' + s, rig.SEG['lowerleg' + s][0] + A(0, -0.012, -0.030)), *((0.082, 0.082) if s == '.l' else (0.098, 0.098)))      # (the left, bare of armour, is slimmer: his coat drapes over it)
        out['shin' + s] = (H['lowerleg' + s], H['foot' + s], 0.076 if s == '.l' else 0.060, 0.060)
    return out


def over(D, H):
    """body(), and his coat's left front as it hangs this frame: thick on the inside, so the sash always comes to rest on top of it."""
    out = body(D, H)
    line = {}
    for n in ('coat_f.l', 'coat_s.l'):
        j = rig.CHAINS[n][0]
        line[n] = np.array([H[f'{n}_{i + 1}'] - D[f'{n}_{i + 1}'] @ _outer(COAT[n]) * SLAB for i in range(3)] + [H[n + '_3'] + D[n + '_3'] @ (j[3] - j[2] - _outer(COAT[n]) * SLAB)])
    line['coat_fs.l'] = (line['coat_f.l'] + line['coat_s.l']) / 2
    for n, p in line.items():
        for i in range(3):
            out[n if i == 0 else f'{n}{i}'] = (p[i], p[i + 1], SLAB + 0.006, SLAB + 0.006)
    return out


# --- The kit's hooks -----------------------------------------------------------------------------------------------------------
def pose():
    p = {'Tpath': STOW, 'Tg': np.zeros(4), 'Tface': TFACE, 'hat': A(0, 0, 0), 'blink': 0.0, 'gaze': A(0, 0), 'cuff': A(0, 0), 'bootless': 0.0}
    for s, _ in SIDES:
        p['grip' + s] = 0.0
        p['lobe' + s], p['lobe_sway' + s] = np.zeros(N_LOBE), np.zeros(N_LOBE)
        p['thumb' + s], p['thumb_sway' + s] = np.zeros(N_THUMB), np.zeros(N_THUMB)
    return p


def key():
    """Lt / Rt: a hand's curl, root to tip, in degrees (Ls / Rs its sway forward, Lth / Rth its short lobe); Rg 1: holding the anchor;
    bootless 1: his left boot is off (his leg ends at the knee, and a tentacle can come out of it; the boot in his hand is a prop);
    Tpath, Tg, Tface, Tlive, Tturn: his cloak tentacles (see paths()); flare: how far the coat is flung out, both sides (degrees); wind: the air going past him, m/s^2 on his cloth.
    heft: how much the anchor's weight has its own way (1: it swings from his grip; 0: his arm drives it, a couple of frames behind; -1: on the very frame, for a blow); plant: 1 with its
    point stood on the floor at Rtip (out, forward -), his hand riding on it."""
    return {'Tpath': STOW.copy(), 'Tg': np.zeros(4), 'Tface': TFACE.copy(), 'Tlive': 1.0, 'Tturn': 0.0, 'bootless': 0.0, 'heft': 1.0, 'plant': 0.0, 'Rtip': A(0.40, 0), 'hat': A(0, 0, 0), 'blink': 0.0, 'gaze': A(0, 0), 'flare': 0.0, 'wind': A(0, 0, 0), 'Lg': 0.0, 'Rg': 1.0, 'Lt': A(6, 10, 16, 22, 28), 'Rt': A(6, 10, 16, 22, 28), 'Ls': np.zeros(5), 'Rs': np.zeros(5), 'Lth': A(8, 14), 'Rth': A(8, 14)}


def place(k, p):
    p['hat'], p['blink'], p['gaze'], p['Tpath'], p['Tg'] = k['hat'], k['blink'], k['gaze'], STOW, np.zeros(4)
    p['bootless'] = k['bootless']
    for s, U in (('.l', 'L'), ('.r', 'R')):
        p['grip' + s], p['lobe' + s], p['lobe_sway' + s], p['thumb' + s], p['thumb_sway' + s] = k[U + 'g'], k[U + 't'], k[U + 's'], k[U + 'th'], np.zeros(N_THUMB)


def solve(p, child):
    from poser import eul, rx, rz
    child('hat', eul(p['hat']))
    for s, m in SIDES:
        child('eye' + s, rz(p['gaze'][1]) @ rx(p['gaze'][0]))
        child('lid' + s, rx(68 * p['blink']))
    for b in LOOSE:
        if not b.startswith('cuff'):                             # (on an arm not solved yet: hand() has them)
            child(b, np.eye(3))


def leg(p, child, s, v):
    pass


def scale(p):
    return {n + '_1': (max(1e-3, g),) * 3 for n, g in zip(TENT, p['Tg'])} | {'lowerleg.l': (max(1e-3, 1 - p['bootless']),) * 3}


# --- His cloak tentacles ---------------------------------------------------------------------------------------------------------
# A clip gives each a path of six points, root to tip (Tpath), in the space he stands in: the first goes with his body (it is up inside his coat), the second half
# with it, the rest are where the clip says. Tg: how far out each is (0: folded away, 1: its full size).
# Tturn 1: the paths are given on the standing body and go round with its turn (a spin), each point as late as it is far out.
STOW = np.array([[[TENT[n][0] * 0.5, 0.030, 0.560]] * 6 for n in TENT]) + np.linspace(0, 1, 6)[None, :, None] * A(0, 0.05, -0.30)


def paths(ks, ps, loop):
    """Each frame's tentacles, off its keys: the root leads and the tip arrives last, on the keyed frame (a wave down the whole of it), and they are never still."""
    from poser import eul
    n = len(ks)
    m = n - 1 if loop else n
    for f, (k, p) in enumerate(zip(ks, ps)):
        p['Tg'] = np.clip(k['Tg'], 0, 1.2)
        if p['Tg'].max() < 1e-3:
            p['Tpath'] = STOW
            continue
        P = np.zeros((4, 6, 3))
        for j in range(6):
            t = f + 0.75 * (5 - j)
            t = t % m if loop else min(t, n - 1)
            i = int(t)
            a, b = ks[i], ks[(i + 1) % m if loop else min(i + 1, n - 1)]
            P[:, j] = a['Tpath'][:, j] * (1 - t + i) + b['Tpath'][:, j] * (t - i)
            if k['Tturn'] > 0.5:
                q = np.clip(f - 0.45 * j, 0, n - 1)
                c, d, u = ks[int(q)], ks[min(int(q) + 1, n - 1)], q % 1
                R = eul(c['turn'] * (1 - u) + d['turn'] * u)
                P[:, j] = (P[:, j] - k['piv']) @ R.T + k['piv'] + k['off']
        sec, c = m / 60, max(1, round(m / 60 * 0.9))
        for i in range(4):                                       # (its own slow life, more toward the tip, square to the way it lies)
            d = unit(P[i, 5] - P[i, 1])
            a = unit(np.cross(d, A(0.3, 0.2, 1)))
            b = np.cross(d, a)
            for j in range(2, 6):
                s = TAU * (c * f / m - 0.17 * j + 0.31 * i)
                P[i, j] += k['Tlive'] * (0.010 * (j - 1)) * (a * np.sin(s) + b * 0.7 * np.sin(s * 1.0 + 1.9 + i))
        p['Tpath'], p['Tface'] = P, k['Tface']


TFACE = np.tile(A(0, -0.55, -0.85), (4, 1))


def free(p, D, H):
    """Lays each cloak tentacle's bones along its path, its suckers facing Tface."""
    from poser import REST
    for i, (n, T) in enumerate(zip(TENT, p['Tpath'])):
        T = T.copy()
        b = 'chest' if T[0][2] > 0.64 else 'hips'
        go = lambda q: H[b] + D[b] @ (q - REST[b])
        T[0], T[1] = go(T[0]), (go(T[1]) + T[1]) / 2 if p['Tg'][i] > 1e-3 else go(T[1])
        j = curve(T, TENT_N + 1)
        if p['Tg'][i] <= 1e-3:
            j = T[0] + np.linspace(0, TENT_L, TENT_N + 1)[:, None] * A(0, 0, -1)
        e, was = None, A(0, 0, 1)
        for q in range(TENT_N):
            d = unit(j[q + 1] - j[q] + A(0, 0, 1e-6))
            w = p['Tface'][i] - d * (p['Tface'][i] @ d)
            if e is None:
                e = unit(w) if np.linalg.norm(w) > 0.05 else unit(np.cross(d, A(1, 0, 0.01)))
            else:
                e = loose.turn(was, d) @ e
                e = e + w * 0.45
                e = unit(e - d * (e @ d))
            was = d
            D[f'{n}_{q + 1}'] = np.stack([np.cross(-e, d), -e, d], 1)     # (in the bind pose: up z, its suckers facing -y)
            H[f'{n}_{q + 1}'] = j[q]


def swing(trail, ks, pit, yaw, up, cp, air):
    return lambda f, k, p: None                              # (nothing of his is faked: hang() swings it all)


REACH = 0.588                                                # his wrist to the anchor's point, along his fingers
EDGE = [A(x, y, BIG.tip + h) for x, h, y in [(0, 0, 0)] + [(s * a, b, 0) for s in (-1, 1) for a, b in (BIG.notch, *BIG.outer)]]


def heft(ks, ps, loop, air):
    """The anchor's weight: from where his arm would point it, it lags, swings past and settles like a pendulum in his grip, and never goes
    through the floor. Changes the right hand of each pose."""
    from poser import REST, solve
    spin = [_turned(p) for p in ps]
    at, want, grip = [], [], []
    for p, R in zip(ps, spin):
        D, H, _, _ = solve(p)
        at.append(H['hand.r'])
        want.append(unit(R @ p['fingers.r']))
        grip.append(D['hand.r'])
    n, held = len(ps), [k['Rg'] > 0.5 for k in ks]
    m = n - 1 if loop else n                                  # (a loop's last frame is its first)
    arc = REST['handslot.r'] - REST['hand.r']
    dt, sub = 1 / 60, 6
    d, v, out = want[0].copy(), np.zeros(3), [None] * n
    for i in range(3 * m if loop else n):
        f = i % m
        k = ks[f]
        h = np.clip(k['heft'], 0, 1)
        w = TAU * 9.0 * (1.25 / 9.0) ** h * (30 / 9.0) ** np.clip(-k['heft'], 0, 1)      # (free: a slow, heavy swing; held: as stiff as his arm; -1: there on the very frame, for a blow)
        z = 1.0 - 0.62 * h
        past = lambda j: at[(f + j) % m] if loop else at[min(max(f + j, 0), m - 1)]
        jolt = (past(1) - 2 * at[f] + past(-1)) / dt ** 2 if loop or 0 < f < m - 1 else np.zeros(3)
        jolt = jolt * min(1, 60 / max(1e-6, np.linalg.norm(jolt)))
        if i:
            for _ in range(sub):
                e = np.cross(d, want[f])
                a = w * w * np.cross(e, d) * (np.arctan2(np.linalg.norm(e), d @ want[f]) / max(1e-6, np.linalg.norm(e))) - 2 * z * w * v - h * (jolt - d * (jolt @ d)) / 0.45
                v = v + a * dt / sub
                d = unit(d + v * dt / sub)
                v = v - d * (v @ d)
        wrist, d1 = at[f], d
        q = np.clip(k['plant'], 0, 1) ** 3                    # (coming down, it takes hold only as it lands)
        if q > 0:                                             # stood on its point: his hand rides on top of it
            tip = A(-k['Rtip'][0], k['Rtip'][1], 0.0)
            up = unit(tip - wrist)
            d1 = unit(d * (1 - q) + up * q)
            wrist = wrist + (tip - up * REACH - wrist) * q
        if not held[f]:
            out[f] = None
            continue

        def low(d2):
            Q = _swing(want[f], d2) @ grip[f]
            return (wrist + Q @ arc)[2] + min((Q @ (HOLD @ e))[2] for e in EDGE)
        if not air and low(d1) < 0:                           # on the floor: it trails out flatter, or lifts his hand if it's upright
            side = A(d1[0], d1[1], 0)
            if np.linalg.norm(side) > 0.25 and q < 0.5:
                a0, a1, ax = 0.0, 60.0, np.cross(d1, unit(side))
                for _ in range(12):
                    a = (a0 + a1) / 2
                    a0, a1 = (a, a1) if low(about(ax, a) @ d1) < 0 else (a0, a)
                d2 = about(ax, a1) @ d1
                v = v - d2 * (v @ d2)
                down = unit(A(0, 0, -1) + d2 * d2[2])
                v = v - down * max(0, v @ down)               # (dead weight: it doesn't bounce)
                d = d1 = d2
            wrist = wrist + A(0, 0, max(0, -low(d1)))
        out[f] = wrist - at[f], _swing(want[f], d1)
    for f, (p, R) in enumerate(zip(ps, spin)):
        if out[f % m if loop else f] is not None:
            move, Q = out[f % m if loop else f]
            p['hand.r'], p['fingers.r'], p['palm.r'] = p['hand.r'] + R.T @ move, R.T @ Q @ R @ p['fingers.r'], R.T @ Q @ R @ p['palm.r']


def _turned(p):
    from poser import eul
    return eul(p['turn']) if 'turn' in p else np.eye(3)


def _swing(a, b):
    """The shortest turn from direction a to b."""
    ax = np.cross(a, b)
    return about(ax, np.degrees(np.arctan2(np.linalg.norm(ax), a @ b))) if np.linalg.norm(ax) > 1e-7 else np.eye(3)


GUST = {n: 0.2 if n in TENDRILS else 1.0 for n in HUNG}          # (cloth flaps in a gust; the heavy flesh of his face mostly feels the steady push)


def hang(ks, ps, loop, air):
    """Runs the physics over a finished clip: the anchor first (it moves his hand), then every hanging bone's turn, a frame."""
    from poser import REST, solve
    n = max(1, len(ks) - 1)
    paths(ks, ps, loop)
    heft(ks, ps, loop, air)
    for p in ps:
        p.pop('loose', None)

    def run(names, shapes):
        gust = np.array([[GUST[n]] for n in names])
        turns = loose.simulate({n: HUNG[n] for n in names}, [solve(p)[:2] for p in ps], shapes, REST, loop, 90, lambda f: wind(f, gust), bend=lambda f: bend(ks[f]), floor=None if air else 0.0)
        for p, t in zip(ps, turns):
            p['loose'] = {**p.get('loose', {}), **t}

    def wind(f, gust):                                       # (never steady: it gusts, on whole cycles so a loop closes)
        t = 2 * np.pi * f / n
        c = max(1, round(n / 55))
        return ks[f]['wind'] * (1 + gust * (0.22 * np.sin(c * t) + 0.12 * np.sin(2 * c * t + 1.3)))
    run([n for n in HUNG if n not in SASH], body)
    run([n for n in HUNG if n in SASH], over)                # (after his coat: it lies on it)
