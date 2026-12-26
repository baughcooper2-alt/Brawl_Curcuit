"""Poses Finn: a fat drop on four legs. A pose is a dict of plain numbers and vectors (metres, degrees, in the rig's space: z up, facing -y,
his left +x); solve() turns it into every bone's place. The trunk is one arch: it is placed as a whole (hip, lean), bent between rump and
front (sp), and his head turns on the front of it (hd). The four paws go where they're told and the legs follow (they stretch a little).

Angles are (pitch, yaw, roll): pitch + tips his nose down, yaw + turns it to his left, roll + leans him to his left."""
import numpy as np

from anatomy import *
from rig import BONES, NAMES

REST = {n: h for n, _, h, _ in BONES}
PARENT = {n: p for n, p, _, _ in BONES}
M = {'.l': A(1, 1, 1), '.r': MIRROR}
CEN = A(0, 0.0, 0.385)                                                     # the middle of him: what he leans about
X = A(1, 0, 0)
TAILS = [f'tail.{i:02d}' for i in range(5)]
TAIL_DIR = [unit(TAIL[i + 1] - TAIL[i]) for i in range(4)] + [A(0, 0, 1)]
STRAIGHT = A(-18, -34, -32, -16, -10)                                      # each tail bone's turn that lays it out straight behind him


JAW = 1.18                                                # (his mouth opens this much wider than the clips say)

def rx(d):
    c, s = np.cos(np.radians(d)), np.sin(np.radians(d))
    return np.array([[1, 0, 0], [0, c, -s], [0, s, c]])


def ry(d):
    c, s = np.cos(np.radians(d)), np.sin(np.radians(d))
    return np.array([[c, 0, s], [0, 1, 0], [-s, 0, c]])


def rz(d):
    c, s = np.cos(np.radians(d)), np.sin(np.radians(d))
    return np.array([[c, -s, 0], [s, c, 0], [0, 0, 1]])


eul = lambda e: rz(e[1]) @ rx(e[0]) @ ry(e[2])


def about(axis, d):
    x, y, z = unit(axis)
    c, s = np.cos(np.radians(d)), np.sin(np.radians(d))
    K = np.array([[0, -z, y], [z, 0, -x], [-y, x, 0]])
    return np.eye(3) + s * K + (1 - c) * K @ K


def fr(d, side):
    d = unit(d)
    s = unit(np.asarray(side, float) - d * np.dot(side, d))
    return np.stack([d, s, np.cross(d, s)], 1)


LIMBS = {'F': ('upperarm', 'lowerarm', 'hand', 'fingers'), 'H': ('upperleg', 'lowerleg', 'foot', 'toes')}
POLE = {'F': unit(ELBOW - (SHOULDER + WRIST) / 2 + A(0.03, 0.02, 0)), 'H': unit(KNEE - (HIP + ANKLE) / 2 + A(0.03, -0.01, 0))}
AT = {'F': WRIST, 'H': ANKLE}


def _sole(paw, joint):
    """Points of the underside of a paw, off its joint."""
    d = np.radians(SPLAY)
    f, o = A(np.sin(d), -np.cos(d), 0), A(np.cos(d), np.sin(d), 0)
    P = [paw + f * a + o * b for a, b in ((-0.085, 0), (-0.05, 0.07), (-0.05, -0.07), (0.03, 0.095), (0.03, -0.095))] + [paw + f * a + o * b for a, b in ((0.105, 0.03), (0.105, -0.03), (0.075, 0.09), (0.075, -0.09))]
    return np.array([A(p[0], p[1], 0) for p in P]) - joint


SOLE = {'F': _sole(PAW, WRIST), 'H': _sole(HINDPAW, ANKLE)}


def pose():
    p = dict(hip=A(0, 0, 0), lean=A(0, 0, 0), sp=A(0, 0, 0), hd=A(0, 0, 0), nk=A(0, 0, 0), jaw=0.0, tg=0.0, tgy=0.0, belly=A(1, 1, 1), bo=A(0, 0, 0), cheek=A(1, 1),
             tl=A(0, 0, 0), ts=0.0, tb=[A(0, 0)] * 5, fk=A(0, 0), fin=A(0, 0))
    for s, m in M.items():
        for l in 'FH':
            p[l + s], p[l + 'f' + s], p[l + 't' + s], p[l + 'k' + s] = AT[l] * m, A(0, 0, 0), 0.0, POLE[l] * m
    return p


def trunk(p):
    R = eul(p['lean'])
    D, H = {'root': np.eye(3)}, {'root': A(0, 0, 0)}
    sp = p['sp'] / 2
    D['spine'], D['hips'], D['chest'] = R, R @ eul(-sp), R @ eul(sp)
    H['spine'] = CEN + p['hip'] + R @ (REST['spine'] - CEN)
    H['hips'] = H['spine'] - D['hips'] @ (REST['spine'] - REST['hips'])
    H['chest'] = H['spine'] + R @ (REST['chest'] - REST['spine'])
    D['neck'] = D['chest'] @ eul(p['nk'] + 0.40 * p['hd'])
    H['neck'] = H['chest'] + D['chest'] @ (REST['neck'] - REST['chest'])
    D['head'] = D['chest'] @ eul(p['nk'] + p['hd'])
    H['head'] = H['neck'] + D['neck'] @ (REST['head'] - REST['neck'])
    return D, H


def in_body(D, H, l, v):
    """A place given on the standing body, carried along by its front (F) or its rump (H)."""
    b = 'chest' if l == 'F' else 'hips'
    return H[b] + D[b] @ (np.asarray(v) - REST[b])


def two_bone(root, target, pole, a, b):
    d = target - root
    L = np.linalg.norm(d)
    k = np.clip(L / ((a + b) * 0.995), 1.0, 1.55)
    a, b = a * k, b * k
    over = max(0.0, L - (a + b))
    L2 = np.clip(L, abs(a - b) * 1.05 + 0.02, (a + b) * 0.999)
    u = d / max(L, 1e-9)
    side = unit(pole - u * np.dot(pole, u))
    x = (a * a - b * b + L2 * L2) / (2 * L2)
    return root + u * x + side * np.sqrt(max(0, a * a - x * x)), root + u * L2, side, over


TAIL_ON = [REST[TAILS[i + 1]] - REST[TAILS[i]] for i in range(4)] + [FLUKE - REST[TAILS[4]]]       # from each tail bone to where the next begins (the last: a fluke's tip)
CLEAR = (0.085, 0.066, 0.052, 0.045, 0.024)


def _lay(h, D, i, back, w):
    """A tail bone turned up just enough that what it carries lies on the floor instead of under it."""
    for v0 in ((TAIL_ON[i],) if i < 4 else (TAIL_ON[4], TAIL_ON[4] * A(-1, 1, 1), A(0, 0.02, 0.06))):
        v = D @ v0
        L = np.linalg.norm(v)
        need = CLEAR[i] - h[2]
        if v[2] >= need:
            continue
        flat = A(v[0], v[1], 0) + A(back[0], back[1], 0) * 0.35 * L
        z = np.clip(need, -L, L * 0.98)
        to = unit(flat) * np.sqrt(L * L - z * z) + A(0, 0, z)
        ax = np.cross(v, to)
        if np.linalg.norm(ax) > 1e-7:
            D = about(ax, w * np.degrees(np.arctan2(np.linalg.norm(ax), v @ to))) @ D
    return D


def solve(p):
    """{bone: (turn from the bind pose, head)}, {bone: scale}, {limb: how far (m) its target was out of reach}."""
    D, H = trunk(p)
    over, S = {}, {}

    def child(n, R, move=A(0, 0, 0)):
        q = PARENT[n]
        D[n], H[n] = D[q] @ R, H[q] + D[q] @ (REST[n] - REST[q] + move)
    child('jaw', rx(p['jaw'] * (JAW if p['jaw'] > 0 else 1)))
    t = p['tg']
    child('tongue.0', rx(-10 * t - 0.45 * min(p['jaw'], 40)) @ rz(0.5 * p['tgy']), A(0, -0.045 * t, 0.018 * t))
    child('tongue.1', rx(38 * t) @ rz(p['tgy']), A(0, -0.050 * t, 0.004 * t))
    child('belly', np.eye(3), p['bo'])
    for i, s in enumerate(M):
        child('cheek' + s, np.eye(3))
        c = p['cheek'][i]
        S['cheek' + s] = (c, c, c)
    b = p['belly']
    S['belly'] = (b[0], b[2], b[1])                                        # (the bone's own axes: x, up, back)
    # the tail: curl and swing shared out along it, the twist at its end
    for i, n in enumerate(TAILS):
        w = (0.7, 1.0, 1.1, 1.1, 0.8)[i]
        R = rx(p['tl'][0] * w + STRAIGHT[i] * p['ts'] + p['tb'][i][0])
        R = about(np.cross(TAIL_DIR[i], X), p['tl'][1] * w + p['tb'][i][1]) @ R
        if i >= 3:
            R = R @ about(TAIL_DIR[i], p['tl'][2] * 0.5)
        if 'tf' in p:
            R = p['tf'][i] @ R
        child(n, R)
        if p.get('floor', 0) > 0:
            free, D[n] = D[n], _lay(H[n], D[n], i, D['hips'] @ A(0, 1, 0), p['floor'])
            q = D[PARENT[n]]
            p.setdefault('lay', {})[i] = q.T @ D[n] @ free.T @ q
    for s, m in M.items():
        child('fluke' + s, rx(p['fk'][0]) @ ry(p['fk'][1] * m[0]))
    child('fin.0', rx(p['fin'][0]) @ ry(p['fin'][1]))
    child('fin.1', rx(1.3 * p['fin'][0]) @ ry(1.3 * p['fin'][1]))
    for s, m in M.items():
        # a front leg's shoulder gives a little toward where the paw is going
        q = H['chest'] + D['chest'] @ (REST['shoulder' + s] - REST['chest'])
        cur, want = D['chest'] @ unit(WRIST * m - REST['shoulder' + s]), unit(p['F' + s] - q)
        ax = np.cross(cur, want)
        ang = np.degrees(np.arctan2(np.linalg.norm(ax), cur @ want))
        g = about(ax, min(26, ang * 0.28)) if np.linalg.norm(ax) > 1e-6 else np.eye(3)
        child('shoulder' + s, D['chest'].T @ g @ D['chest'])
        for l, (n0, n1, n2, n3) in LIMBS.items():
            n0, n1, n2, n3 = n0 + s, n1 + s, n2 + s, n3 + s
            par = 'shoulder' + s if l == 'F' else 'hips'
            J = H[par] + D[par] @ (REST[n0] - REST[par])
            a, b = REST[n1] - REST[n0], REST[n2] - REST[n1]
            pole = POLE[l] * m
            kn, an, side, o = two_bone(J, p[l + s], p[l + 'k' + s], np.linalg.norm(a), np.linalg.norm(b))
            over[l + s] = o
            D[n0], H[n0] = fr(kn - J, side) @ fr(a, pole).T, J
            D[n1], H[n1] = fr(an - kn, side) @ fr(b, pole).T, kn
            D[n2], H[n2] = eul(p[l + 'f' + s]), an
            child(n3, rx(p[l + 't' + s]))
        child('handslot' + s, np.eye(3))
    if 'turn' in p and (np.abs(p['turn']).max() > 1e-6 or np.abs(p['off']).max() > 1e-9):      # the whole posed body turned about a point
        R, piv = eul(p['turn']), p['piv']
        for n in H:
            if n != 'root':
                H[n], D[n] = R @ (H[n] - piv) + piv + p['off'], R @ D[n]
    return D, H, S, over


def settle(p):
    """Lifts each planted paw just enough that no part of its sole is under the floor."""
    for s, m in M.items():
        for l in 'FH':
            z = (SOLE[l] * m @ eul(p[l + 'f' + s]).T)[:, 2].min() + p[l + s][2]
            if z < 0:
                p[l + s] = p[l + s] - A(0, 0, z)
    return p
