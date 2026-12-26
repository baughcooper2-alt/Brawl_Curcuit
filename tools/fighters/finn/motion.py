"""Finn's clips as key poses. A key pose is a dict of plain numbers (key() makes one out of another); clip() eases between them frame by
frame, plants or carries the four paws, lets tail, fin, belly and cheeks trail and wobble by themselves, and keeps him on the floor.

  hip     the middle of him moved (x left, y back, z up), metres        lean    the whole trunk (pitch nose down +, yaw to his left +, roll)
  sp      bend between rump and front: pitch + arches his back, yaw + bends him to his left like a C, roll twists front against rump
  hd      his head on the front of him                                  jaw     degrees open; tg: tongue out 0..1, tgy: which way
  tl      tail: curl a bone (+ up and over his back), swing a bone (+ to his left), twist of the flukes;  ts: 1 laid straight out behind
  bl      belly's size (wide, long, high); ck: cheeks' size              sit     1: his belly lies on the floor, whatever the height
  L, R    front paws, l, r hind paws: 'at' where the joint is in left-hand numbers, 'w' 0 stands on the floor .. 1 carried by the body,
          'f' the paw's turn, 't' toes bent (+ down)                    turn    all of him turned about piv (a somersault), off: moved after"""
import os
import tempfile

import numpy as np

import gear  # noqa: F401
from anatomy import *
from poser import AT, CEN, M, POLE, REST, eul, in_body, pose, settle, solve, trunk

PAWS = (('L', 'F', '.l'), ('R', 'F', '.r'), ('l', 'H', '.l'), ('r', 'H', '.r'))
SIDES = (('.l', 'L', 'l'), ('.r', 'R', 'r'))
TWIST = 40


def base():
    k = dict(hip=A(0, 0, 0), lean=A(0, 0, 0), sp=A(0, 0, 0), ch=A(0, 0, 0), nk=A(0, 0, 0), hd=A(0, 0, 0), jaw=0.0, tg=0.0, tgy=0.0, bl=A(1, 1, 1), ck=1.0, tl=A(0, 0, TWIST), ts=0.0,
             sit=0.0, turn=A(0, 0, 0), piv=CEN.copy(), off=A(0, 0, 0))
    for n, l, s in PAWS:
        k[n + ('at' if n in 'LR' else 'a')], k[n + 'w'], k[n + 'f'], k[n + 't'] = AT[l].copy(), 0.0, A(0, 0, 0), 0.0
        k[n + 'k'] = POLE[l].copy()
    return k


def key(b, **kw):
    """A copy of key pose b with changes. L / R (front paws) and la / ra (hind) take a place, or (place, {w, f, t, k})."""
    k = {n: (v.copy() if isinstance(v, np.ndarray) else v) for n, v in b.items()}
    for n, v in kw.items():
        if n in ('L', 'R', 'la', 'ra', 'Lat', 'Rat'):
            c, o = (v if isinstance(v[0], (tuple, list, np.ndarray)) else (v, None))
            q = n[0]
            k[q + ('at' if q in 'LR' else 'a')] = A(*c)
            for a, x in (o or {}).items():
                k[q + a] = A(*x) if isinstance(x, (tuple, list)) else float(x)
        elif isinstance(k[n], np.ndarray):
            v = A(*v) if isinstance(v, (tuple, list)) else np.asarray(v, float)
            k[n] = np.concatenate([v, k[n][len(v):]])
        else:
            k[n] = float(v)
    return k


EASE = {'lin': lambda u: u, 'io': lambda u: u * u * (3 - 2 * u), 'in': lambda u: u * u, 'in3': lambda u: u ** 3, 'out': lambda u: 1 - (1 - u) ** 2,
        'out3': lambda u: 1 - (1 - u) ** 3, 'hit': lambda u: u ** 1.6}


def mix(a, b, k):
    return {n: a[n] + (b[n] - a[n]) * k for n in a}


def at(keys, f, loop=None):
    if f <= keys[0][0]:
        return keys[0][1]
    for (f0, a, _), (f1, b, e) in zip(keys, keys[1:]):
        if f <= f1:
            return mix(a, b, EASE[e]((f - f0) / (f1 - f0)))
    return keys[-1][1]


def place(k):
    """Key pose -> the solver's pose."""
    p = pose()
    for n in ('hip', 'lean', 'hd', 'jaw', 'tg', 'tgy', 'tl', 'ts', 'turn', 'piv'):
        p[n] = k[n]
    p['nk'], p['sp'], p['off'], p['belly'], p['cheek'] = k['nk'] + k['ch'], k['sp'], k['off'].copy(), k['bl'].copy(), A(k['ck'], k['ck'])
    feet(k, p)
    p['done'] = 1
    return p


def feet(k, p):
    D, H = trunk(p)
    for n, l, s in PAWS:
        m, w = M[s], k[n + 'w']
        c = k[n + ('at' if n in 'LR' else 'a')] * m
        p[l + s] = c * (1 - w) + in_body(D, H, l, c) * w
        t = k[n + 'f'] * A(1, m[0], m[0])
        p[l + 'f' + s] = t + (k['lean'] + (0.5 if l == 'F' else -0.5) * k['sp']) * w
        p[l + 't' + s] = k[n + 't']
        q = k[n + 'k'] * m
        p[l + 'k' + s] = q * (1 - w) + D['chest' if l == 'F' else 'hips'] @ q * w


_skin = None


def skin():
    """A thinned-out copy of his skin with its weights (for the floor): (places, bones, weights, trunk only)."""
    global _skin
    if _skin is None:
        here = os.path.dirname(os.path.abspath(__file__))
        t = max(os.path.getmtime(os.path.join(here, f)) for f in ('sculpt.py', 'rig.py', 'anatomy.py'))
        c = os.path.join(tempfile.gettempdir(), f'finn_skin_{int(t)}.npz')
        if not os.path.exists(c):
            import rig
            import sculpt
            v, _ = sculpt.skin().mesh()
            v = np.asarray(v, float)[::23]
            np.savez(c, v=v, w=rig.weights(v, 'skin'))
        z = np.load(c)
        from rig import NAMES
        i = np.argsort(-z['w'], 1)[:, :4]
        w = np.take_along_axis(z['w'], i, 1)
        top = np.array(NAMES)[i[:, 0]]
        body = np.isin(top, ('hips', 'spine', 'chest', 'neck', 'head', 'belly', 'cheek.l', 'cheek.r'))
        _skin = z['v'], np.array(NAMES)[i], w / w.sum(1, keepdims=True), body
    return _skin


def lowest(p, all=False, extra=None):
    P, J, W, body = skin()
    D, H, S, _ = solve(p)
    if not all:
        P, J, W = P[body], J[body], W[body]
    z = np.zeros(len(P))
    for c in range(4):
        for n in np.unique(J[c] if J.shape[0] == 4 else J[:, c]):
            q = (J[:, c] == n) & (W[:, c] > 0)
            if q.any():
                d = P[q] - REST[n]
                if n in ('belly', 'cheek.l', 'cheek.r'):
                    s = S[n]
                    d = d * A(s[0], s[2], s[1])
                z[q] += W[q, c] * (d @ D[n][2] + H[n][2])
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


def spring(x, hz, damp, gain, cap, loop):
    """The same, on a spring: it swings past and comes back (hz: how fast it wobbles, damp: 0 for ever .. 1 not at all)."""
    w, y = 2 * np.pi * hz / 60, np.zeros_like(x)
    s, v = x[0], 0.0
    for turn in range(3 if loop else 1):
        for i in range(len(x)):
            for _ in range(2):
                v += (w * w * (x[i] - s) - 2 * damp * w * v) / 2
                s += v / 2
            y[i] = s - x[i]
    return np.clip(gain * y, -cap, cap)


def follow(ks, ps, air, loop):
    """Tail, fin, belly and cheeks after what the rest of him does."""
    g = lambda f: np.array([f(k) for k in ks])
    up = g(lambda k: k['hip'][2] + k['off'][2])
    fwd, sx = g(lambda k: k['hip'][1] + k['off'][1]), g(lambda k: k['hip'][0])
    pit = g(lambda k: k['lean'][0] - 0.5 * k['sp'][0] + k['turn'][0])
    yaw = g(lambda k: k['lean'][1] - 0.5 * k['sp'][1] + k['turn'][1])
    rol = g(lambda k: k['lean'][2] + 0.5 * k['turn'][2])
    hp = g(lambda k: k['hd'][0] + k['lean'][0] + 0.5 * k['sp'][0])
    ty, tp = g(lambda k: k['tl'][1]), g(lambda k: k['tl'][0])
    side = [spring(yaw, 3.2 - 0.35 * i, 0.38, -(0.12 + 0.05 * i), 9 + 3 * i, loop) + trail(ty, 2 + i, 0.30 * i, 14, loop) + trail(sx, 3, 90, 12, loop) for i in range(5)]
    tip = [spring(pit, 3.0 - 0.3 * i, 0.38, 0.12 + 0.05 * i, 9 + 3 * i, loop) + spring(up, 3.4 - 0.3 * i, 0.32, 70 + 25 * i, 10 + 2 * i, loop) + trail(tp, 2 + i, 0.30 * i, 14, loop)
           + trail(fwd, 3, -35, 10, loop) for i in range(5)]
    fr = spring(rol, 4.5, 0.30, 0.55, 16, loop) + spring(yaw, 4.5, 0.30, 0.25, 14, loop)
    fp = spring(pit, 4.5, 0.30, 0.35, 12, loop) + trail(fwd, 3, -60, 12, loop)
    bz = spring(up, 4.2, 0.20, 0.55, 0.030, loop)
    cz = spring(up + 0.004 * hp, 5.0, 0.22, 1.2, 0.10, loop)
    for f, p in enumerate(ps):
        p['tb'] = [A(tip[i][f], side[i][f]) for i in range(5)]
        p['fk'] = A(tip[4][f] * 0.7, 0.4 * tip[3][f])
        p['fin'] = A(fp[f], fr[f])
        p['bo'] = p['bo'] + A(0, 0, bz[f])
        p['belly'] = p['belly'] * A(1 - 1.4 * bz[f], 1, 1 + 2.2 * bz[f])
        p['cheek'] = p['cheek'] * (1 - 0.5 * cz[f])


def lay(ps, loop):
    """The turns that keep his tail off the floor, worked out a frame at a time and then eased into each other."""
    if not any(p['floor'] > 0 for p in ps):
        return
    n = len(ps)
    for wide in (1.9, 1.2, 0.7):
        F = []
        for p in ps:
            solve(p)
            F.append([p.get('lay', {}).get(i, np.eye(3)) for i in range(5)])
            p.pop('lay', None)
        F = np.array(F)
        if np.abs(F - np.eye(3)).max() < 1e-3:
            break
        w = np.exp(-0.5 * (np.arange(-5, 6) / wide) ** 2)
        for f, p in enumerate(ps):
            ix = np.arange(f - 5, f + 6)
            ix = ix % (n - 1) if loop else np.clip(ix, 0, n - 1)
            u, _, v = np.linalg.svd(np.tensordot(w, F[ix], 1))
            u[..., 2] *= np.sign(np.linalg.det(u @ v))[:, None]
            p['tf'] = u @ v @ p.get('tf', np.array([np.eye(3)] * 5))
    for p in ps:
        p['floor'] = 0.0


def clip(total, keys, loop=False, air=False, live=None, travel=0, ground=False):
    """(seconds, travel, loop, fn). total frames; keys [(frame, pose, ease)]; live(f, k): a last touch a frame (breath, a shake).
    ground: whatever of him is lowest just touches the floor, however he is turned (rolling, lying on his back)."""
    n = int(total)
    if loop and callable(keys):
        pass
    elif loop:
        keys = keys + [(n, keys[0][1], keys[0][2] if len(keys[0]) > 2 else 'io')]
    if not callable(keys):
        keys = [(q[0], q[1], q[2] if len(q) > 2 else 'io') for q in keys]
    cache = {}

    def build():
        ks = [keys(f / n) if callable(keys) else at(keys, f) for f in range(n + 1)]
        ks = [{a: (b.copy() if isinstance(b, np.ndarray) else b) for a, b in k.items()} for k in ks]
        if not callable(keys) and not loop:                   # his rump starts and stops a moment before his front does: a push that runs through him
            for f, k in enumerate(ks[:-1]):
                q = at(keys, min(n, f + 1.6))
                k['hip'], k['lean'] = q['hip'].copy(), q['lean'].copy()
        if live:
            for f, k in enumerate(ks):
                live(f, k)
        ps = [place(k) for k in ks]
        for k, p in zip(ks, ps):                              # his tail lies along the floor when he rears up (unless he is turning over)
            a = np.abs((k['turn'][[0, 2]] + 180) % 360 - 180).max()
            p['floor'] = 0.0 if air or ground else float(np.clip((30 - a) / 20, 0, 1))
        follow(ks, ps, air, loop)
        for k, p in zip(ks, ps):
            if ground:
                p['off'] = p['off'] + A(0, 0, -lowest(p, True))
                continue
            if air:
                continue
            if np.abs(k['turn']).max() > 1:
                p['off'] = p['off'] + A(0, 0, max(0, -lowest(p, True)))
                continue
            lo = lowest(p)
            dz = -lo * k['sit'] if lo > 0 else -lo
            if abs(dz) > 1e-5:
                p['hip'] = p['hip'] + A(0, 0, dz)
                feet(k, p)
            settle(p)
        lay(ps, loop)
        return ps

    def fn(t):
        if 'p' not in cache:
            cache['p'] = build()
        return cache['p'][min(n, int(round(t * n)))]
    return (n / 60.0, travel, loop, fn)
