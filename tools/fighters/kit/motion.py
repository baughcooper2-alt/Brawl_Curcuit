"""Clips authored as key poses. A key pose is a dict of plain numbers (key() makes one out of another); clip() eases between
them frame by frame, places the hands and feet, lets the tail, ears and pouches trail behind, and keeps him out of the floor.

Hands are given on the standing body in left-hand numbers (x out from the middle, -y forward, z up) and carried by the chest;
feet the same way, standing on the floor. An arm is (style, (x, y, z), {overrides}): STYLES has the usual hand turns."""
import json
import os
import struct

import numpy as np

from anatomy import *
import gear
from poser import M, REST, eul, in_chest, pose, settle, solve, torso

HERE = os.path.dirname(os.path.abspath(__file__))
STYLES = {                      # fingers point, palm faces, elbow sticks out, curl
    'hang': ((0.08, -0.25, -1), (-1, 0.15, 0), (0.55, 1, 0.05), 0.65),
    'guard': ((-0.26, -0.72, 0.62), (-0.95, 0.10, -0.25), (0.55, 0.60, -0.85), 1.0),
    'punch': ((0.0, -1, 0.02), (-0.25, 0, -1), (0.75, 0.55, -0.45), 1.0),
    'reach': ((-0.10, -1, 0.10), (-0.35, 0, -1), (0.6, 0.5, -0.7), 0.25),
    'back': ((0.10, 1, -0.15), (-1, 0, 0), (0.7, 0.3, 0.5), 0.9),
    'up': ((0.0, -0.10, 1), (0, -1, 0), (0.8, 0.5, -0.4), 0.5),
    'over': ((0.0, 0.45, 0.90), (-0.3, -0.9, 0.3), (0.75, -0.55, 0.3), 1.0),
    'down': ((0.0, -0.35, -1), (-1, 0.1, 0), (0.7, 0.8, 0.2), 1.0),
    'floor': ((0.05, -1, -0.12), (0, 0.12, -1), (0.6, 0.9, 0.3), 0.05),
    'cross': ((-0.90, -0.40, 0.35), (-0.3, 0.9, -0.2), (0.8, -0.3, -0.5), 0.9),
    'wide': ((1, -0.10, -0.15), (0, -0.4, -1), (0.2, 1, -0.2), 0.8),
    'head': ((-0.35, -0.25, 0.9), (-0.9, 0.2, -0.2), (0.9, -0.2, -0.2), 0.45),
}
SIDES = (('.l', 'L', 'l'), ('.r', 'R', 'r'))


def base():
    k = {'hip': A(0, 0, 0), 'lean': A(0, 0, 0), 'sp': A(0, 0, 0), 'ch': A(0, 0, 0), 'nk': A(0, 0, 0), 'hd': A(0, 0, 0), 'headw': 1.0, 'jaw': 0.0,
         'turn': A(0, 0, 0), 'piv': A(0, 0, 0.42), 'off': A(0, 0, 0), 'sit': 0.0, 'ear': A(0, 2), **gear.key()}
    for s, U, l in SIDES:
        k[U + 'at'], k[U + 'w'], k[U + 'ext'], k[U + 'form'] = A(0.24, -0.03, 0.40), 0.0, 0.0, np.zeros((len(FINGERS) + 2, 3))
        k[U + 'f'], k[U + 'p'], k[U + 'e'], k[U + 'c'] = [A(*v) if isinstance(v, tuple) else v for v in STYLES['hang']]
        k[l + 'a'], k[l + 'f'], k[l + 't'], k[l + 'k'], k[l + 'w'] = ANKLE.copy(), A(0, 6, 0), 0.0, A(0.14, -1, 0), 0.0
    return k


def key(b, **kw):
    """A copy of key pose b with changes. L / R: an arm (style, at, {f, p, e, c, w, ext, form}); la / ra: an ankle; everything else by name."""
    k = {n: (v.copy() if isinstance(v, np.ndarray) else v) for n, v in b.items()}
    for n, v in kw.items():
        if n in 'LR':
            st, at = v[0], v[1]
            f, p, e, c = STYLES[st]
            o = dict(f=f, p=p, e=e, c=c, w=0.0, ext=0.0, form=np.zeros((len(FINGERS) + 2, 3)))
            o.update(v[2] if len(v) > 2 else {})
            k[n + 'at'] = A(*at)
            for q in 'fpe':
                k[n + q] = A(*o[q])
            k[n + 'c'], k[n + 'w'], k[n + 'ext'], k[n + 'form'] = float(o['c']), float(o['w']), float(o['ext']), np.array(o['form'], float)
        elif n in ('la', 'ra') or isinstance(k[n], np.ndarray):
            v = A(*v) if isinstance(v, (tuple, list)) else np.asarray(v, float)
            if len(v) < len(k[n]):
                v = np.concatenate([v, k[n][len(v):]])
            k[n] = v
        else:
            k[n] = float(v)
    return k


def grip(stick, fingers):
    """Right-hand arm overrides that point what he's holding along `stick` (left-hand numbers), knuckles along `fingers`."""
    s, f = np.asarray(stick, float), np.asarray(fingers, float)
    s = s / np.linalg.norm(s)
    f = f - s * (f @ s)
    f /= np.linalg.norm(f)
    # (in left-hand numbers the stick is palm x fingers)
    return dict(f=tuple(f), p=tuple(np.cross(f, s)), c=1.0)


EASE = {'lin': lambda u: u, 'io': lambda u: u * u * (3 - 2 * u), 'in': lambda u: u * u, 'in3': lambda u: u ** 3, 'out': lambda u: 1 - (1 - u) ** 2,
        'out3': lambda u: 1 - (1 - u) ** 3, 'hit': lambda u: u ** 1.6}


def turned(fa, pa, fb, pb, k):
    """A hand's (fingers, palm) k of the way from one to the other, turning about one axis the short way round."""
    def frame(f, p):
        f = f / np.linalg.norm(f)
        p = p - f * (p @ f)
        p = p / np.linalg.norm(p)
        return np.stack([f, p, np.cross(f, p)], 1)
    P, Q = frame(fa, pa), frame(fb, pb)
    R = Q @ P.T
    ang = np.arccos(np.clip((np.trace(R) - 1) / 2, -1, 1))
    if ang < 1e-4:
        return Q[:, 0], Q[:, 1]
    S = (R + R.T) / 2 - np.cos(ang) * np.eye(3)                 # (the axis, sound even at half a turn)
    ax = S[:, np.argmax(np.diag(S))] / (1 - np.cos(ang))
    ax = ax / np.linalg.norm(ax)
    if ax @ A(R[2, 1] - R[1, 2], R[0, 2] - R[2, 0], R[1, 0] - R[0, 1]) < 0:
        ax = -ax
    v = P[:, :2]
    c, s = np.cos(ang * k), np.sin(ang * k)
    v = v * c + np.cross(ax, v.T).T * s + np.outer(ax, ax @ v) * (1 - c)
    return v[:, 0], v[:, 1]


def mix(a, b, k):
    o = {n: a[n] + (b[n] - a[n]) * k for n in a}
    for U in 'LR':                                              # a hand with a form of its own turns over whole: eased straight, it would snap round
        if a[U + 'form'].any() or b[U + 'form'].any():
            o[U + 'f'], o[U + 'p'] = turned(a[U + 'f'], a[U + 'p'], b[U + 'f'], b[U + 'p'], k)
    return o


def at(keys, f, loop=None):
    """The key pose at frame f of [(frame, pose, ease into it)]."""
    if f <= keys[0][0]:
        return keys[0][1]
    for (f0, a, _), (f1, b, e) in zip(keys, keys[1:]):
        if f <= f1:
            return mix(a, b, EASE[e]((f - f0) / (f1 - f0)))
    return keys[-1][1]


def place(k):
    """Key pose -> the solver's pose."""
    p = pose()
    p['hips'], p['hips_r'], p['spine'], p['chest'], p['neck'], p['head'] = k['hip'], k['lean'], k['sp'], k['ch'], k['nk'], k['hd']
    p['headw'], p['jaw'], p['turn'], p['piv'], p['off'] = k['headw'], k['jaw'], k['turn'], k['piv'], k['off'].copy()
    gear.place(k, p)
    D, H, _ = torso(p)
    for s, U, l in SIDES:
        m = M[s]
        w = k[U + 'w']                                  # 1: a hand put down somewhere, not carried by the chest
        p['hand' + s] = in_chest(p, k[U + 'at'] * m) * (1 - w) + k[U + 'at'] * m * w
        for q, n in (('f', 'fingers'), ('p', 'palm'), ('e', 'elbow')):
            v = k[U + q] * m
            v = in_chest(p, v, True) * (1 - w) + v * w
            p[n + s] = v if np.linalg.norm(v) > 1e-4 else A(0.01, -1, 0.02)
        p['curl' + s], p['ext' + s], p['form' + s] = k[U + 'c'], k[U + 'ext'], k[U + 'form']
        w = k[l + 'w']                                  # 1: a foot in the air, carried by the hips
        an = k[l + 'a'] * m
        p['ankle' + s] = an * (1 - w) + (H['hips'] + D['hips'] @ (an - REST['hips'])) * w
        ft = k[l + 'f'] * A(1, m[0], m[0])
        p['foot' + s] = ft + (k['lean'] * w if w else 0)
        p['toes' + s] = k[l + 't']
        kn = k[l + 'k'] * m
        p['knee' + s] = kn * (1 - w) + D['hips'] @ kn * w
    if hasattr(gear, 'hands'):                          # (a hand that goes with something of his own, wherever his head is)
        gear.hands(p, D, H)
    p['done'] = 1
    return p


_skin = None


def skin():
    """A thinned-out copy of his mesh with its weights, off the finished model (for the floor)."""
    global _skin
    if _skin is None:
        path = os.environ.get('FIGHTER_GLB', os.path.join(HERE, f'../../../BrawlCircuit/Assets/StreamingAssets/models/{NAME.lower()}.glb'))
        b = open(path, 'rb').read()
        n = struct.unpack('<I', b[12:16])[0]
        G, B = json.loads(b[20:20 + n]), b[28 + n:]

        def acc(i):
            a = G['accessors'][i]
            v = G['bufferViews'][a['bufferView']]
            t = {5121: np.uint8, 5123: np.uint16, 5126: np.float32}[a['componentType']]
            c = {'VEC3': 3, 'VEC4': 4}[a['type']]
            return np.frombuffer(B, t, a['count'] * c, v.get('byteOffset', 0) + a.get('byteOffset', 0)).reshape(-1, c)
        nd = next(x for x in G['nodes'] if 'mesh' in x and not x['name'].endswith(('Glow', 'Extra')))
        at = G['meshes'][nd['mesh']]['primitives'][0]['attributes']
        names = [G['nodes'][j]['name'] for j in G['skins'][nd['skin']]['joints']]
        names = [n if n in REST else 'head' for n in names]    # (a face put on since: its eyes and lids ride on the head)
        P, J, W = (acc(at[x]).astype(float) for x in ('POSITION', 'JOINTS_0', 'WEIGHTS_0'))
        P = np.stack([P[:, 0], -P[:, 2], P[:, 1]], 1)[::9]
        J, W = J[::9].astype(int), W[::9]
        body = ~np.char.startswith(np.array(names)[J[np.arange(len(J)), W.argmax(1)]], 'tail')   # (his tail bends where it lies)
        top = np.array(names)[J[np.arange(len(J)), W.argmax(1)]]
        body &= ~np.isin(top, gear.SCALED if hasattr(gear, 'carry') else ()) & ~np.char.startswith(top, 'cloth_')
        body &= ~np.isin(top, getattr(gear, 'LOOSE', ()))      # (nor what the physics keeps off it)
        if hasattr(gear, 'on_floor'):
            body &= gear.on_floor(P)                        # (what may go into the floor: claws)
        _skin = P[body], [np.array(names)[J[body, c]] for c in range(4)], W[body]
    return _skin


def lowest(p):
    P, J, W = skin()
    D, H, _, _ = solve(p)
    z = np.zeros(len(P))
    for c in range(4):
        for n in np.unique(J[c]):
            q = (J[c] == n) & (W[:, c] > 0)
            if q.any():
                z[q] += W[q, c] * ((P[q] - REST[n]) @ D[n][2] + H[n][2])
    return z.min()


def trail(x, lag, gain, cap, loop):
    """How far a thing hung on x is behind it: x's own past minus its present."""
    y = np.zeros_like(x)
    s = x[0] if not loop else x[-1]
    for turn in range(2 if loop else 1):
        for i in range(len(x)):
            s = s + (x[i] - s) / lag
            y[i] = s - x[i]
    return np.clip(gain * y, -cap, cap)


def clip(total, keys, loop=False, air=False, live=None, settle_feet=True):
    """(seconds, 0, loop, fn). total frames; keys [(frame, pose, ease)]; live(f, k): a last touch per frame (breathing, a shake)."""
    n = int(total)
    if loop:
        keys = keys + [(n, keys[0][1], keys[0][2] if len(keys[0]) > 2 else 'io')]
    keys = [(q[0], q[1], q[2] if len(q) > 2 else 'io') for q in keys]
    cache = {}

    def build():
        ks = [at(keys, f) for f in range(n + 1)]
        ks = [{a: (b.copy() if isinstance(b, np.ndarray) else b) for a, b in k.items()} for k in ks]
        if live:
            for f, k in enumerate(ks):
                live(f, k)
        ps = [place(k) for k in ks]
        up = np.array([k['hip'][2] + k['off'][2] for k in ks]) * 100
        pit = np.array([k['lean'][0] + k['turn'][0] for k in ks])
        yaw = np.array([k['lean'][1] + k['turn'][1] for k in ks])
        cp = np.array([k['lean'][0] + k['ch'][0] for k in ks])
        ep = trail(np.array([k['hd'][0] + k['turn'][0] for k in ks]), 2.5, -0.9, 34, loop) + trail(up, 2.5, -4.0, 26, loop)
        own = gear.swing(lambda x, *q: trail(x, *q, loop), ks, pit, yaw, up, cp, air)
        for f, (k, p) in enumerate(zip(ks, ps)):
            own(f, k, p)
            for s, m in (('.l', 1), ('.r', -1)):
                p['ear' + s] = A(k['ear'][0] + ep[f], k['ear'][1])
            turned = np.abs(k['turn']).max() > 1
            if not air and not turned and settle_feet and k['lw'] < 0.5 and k['rw'] < 0.5:
                settle(p)
            if not air or k['sit'] > 0:
                lo = lowest(p)
                p['off'] = p['off'] + A(0, 0, -lo * k['sit'] if k['sit'] > 0 and lo > 0 else max(0, -lo))
        if hasattr(gear, 'hang'):                           # what hangs, swung by the finished motion (kit/loose.py)
            gear.hang(ks, ps, loop, air)
        return ps

    def fn(t):
        if 'p' not in cache:
            cache['p'] = build()
        return cache['p'][min(n, int(round(t * n)))]
    return (n / 60.0, 0, loop, fn)
