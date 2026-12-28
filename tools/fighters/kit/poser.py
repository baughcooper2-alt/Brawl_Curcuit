"""Poses a fighter: a pose is a dict of plain numbers and vectors (metres, degrees, in the rig's space: z up, facing -y, his left
+x); solve() turns it into every bone's place by forward kinematics and two-bone IK. All turns are measured from the bind pose,
so nothing here depends on bone rolls.

Angles are (pitch, yaw, roll): pitch + tips forward, yaw + turns to his left, roll + leans to his left."""
import numpy as np

from anatomy import *
import gear
from rig import BONES, NAMES

REST = {n: h for n, _, h, _ in BONES}
PARENT = {n: p for n, p, _, _ in BONES}
M = {'.l': A(1, 1, 1), '.r': MIRROR}
unit = lambda v: np.asarray(v, float) / max(1e-9, np.linalg.norm(v))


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


def part_way(a, b, k, m):
    """The turn that brings direction a a share k of the way to b (both the left hand's; m mirrors them)."""
    a, b = unit(a * m), unit(b * m)
    ax = np.cross(a, b)
    return about(ax, k * np.degrees(np.arctan2(np.linalg.norm(ax), a @ b)))


def fr(d, side):
    d = unit(d)
    s = np.asarray(side, float) - d * np.dot(side, d)
    s = unit(s)
    return np.stack([d, s, np.cross(d, s)], 1)


def toward(a, b, k):
    """The turn a share k of the way from a to b."""
    r = b @ a.T
    ang = np.degrees(np.arccos(np.clip((np.trace(r) - 1) / 2, -1, 1)))
    ax = A(r[2, 1] - r[1, 2], r[0, 2] - r[2, 0], r[1, 0] - r[0, 1])
    return a if ang < 1e-3 or np.linalg.norm(ax) < 1e-6 else about(ax, ang * k) @ a


def pose():
    """Standing at ease: everything at zero, arms hanging."""
    p = {'hips': A(0, 0, 0), 'hips_r': A(0, 0, 0), 'spine': A(0, 0, 0), 'chest': A(0, 0, 0), 'neck': A(0, 0, 0), 'head': A(0, 0, 0), 'jaw': 0.0,
         **gear.pose()}                                  # (what's their own: a tail, things that swing)
    for s in ('.l', '.r'):
        m = M[s]
        p['hand' + s] = A(0.225, -0.02, 0.385) * m      # wrist
        p['fingers' + s] = A(0.05, -0.15, -1) * m       # the way the fingers point, the palm faces, and the elbow sticks out
        p['palm' + s] = A(-1, 0, 0) * m
        p['elbow' + s] = A(0.5, 1, 0) * m
        p['curl' + s] = 0.35                            # 0 open, 1 a fist
        p['ext' + s] = 0.0                              # degrees the fingers are bent back at the knuckles (a paw pushing off)
        p['form' + s] = np.zeros((len(FINGERS) + 2, 3))  # the hand's own shape on top of its curl (see fist)
        p['ankle' + s] = ANKLE * m
        p['foot' + s] = A(0, 5, 0) * A(1, m[0], m[0])
        p['toes' + s] = 0.0
        p['knee' + s] = A(0.12, -1, 0) * m
        p['ear' + s] = A(0, 0)                          # back (+), out (+)
    return p


def lerp(a, b, t):
    return {k: a[k] + (b[k] - a[k]) * t for k in a}


def torso(p):
    """Places and turns down to the head."""
    D, H = {'root': np.eye(3)}, {'root': A(0, 0, 0)}

    def child(n, R, move=A(0, 0, 0)):
        if n not in PARENT:                             # (no ears, or a jaw that comes with the face)
            return
        q = PARENT[n]
        D[n] = D[q] @ R
        H[n] = H[q] + D[q] @ (REST[n] - REST[q] + move)
    H['hips'] = REST['hips'] + p['hips']
    D['hips'] = eul(p['hips_r'])
    child('spine', eul(p['spine']))
    child('chest', eul(p['chest']))
    if hasattr(gear, 'neck'):                           # (one of its own: more joints, or one that goes in and out)
        gear.neck(p, child)
    else:
        child('neck', eul(p['neck']))
    child('head', np.eye(3))
    D['head'] = eul(p['head'])                          # the head's turn is the world's, so he can keep his eyes level
    if p.get('headw', 1.0) < 1:                         # (or, headw 0, goes with his neck)
        D['head'] = toward(D[PARENT['head']] @ eul(p['head']), D['head'], p['headw'])
    return D, H, child


def in_chest(p, v, turn=False):
    """A place (or, with turn, a direction) given on the standing body, carried along by the chest."""
    D, H, _ = torso(p)
    return D['chest'] @ v if turn else H['chest'] + D['chest'] @ (np.asarray(v) - REST['chest'])


def two_bone(root, target, pole, a, b):
    d = target - root
    L = np.linalg.norm(d)
    over = max(0.0, L - (a + b) * 0.998)
    L2 = min(L, (a + b) * 0.998)
    L2 = max(L2, abs(a - b) * 1.05 + 0.02)
    u = d / max(L, 1e-9)
    side = unit(pole - u * np.dot(pole, u))
    x = (a * a - b * b + L2 * L2) / (2 * L2)
    return root + u * x + side * np.sqrt(max(0, a * a - x * x)), root + u * L2, side, over


def fist(p, child, s, m):
    """Fingers and thumb, open to closed; then each its own way by the hand's form, in degrees added to the curl's: a row a finger
    (bent at the knuckle, bent at the middle joint, spread away from the thumb), then the thumb's two joints (turns about the hand's
    length, the way across to the index finger, and the way the palm faces)."""
    hinge = np.cross(ARM * m, PALM * m)
    c, form = p['curl' + s], p['form' + s]
    for f, (knuckle, middle, spread) in zip(FINGERS, form):
        child(f + '1' + s, about(PALM * m, spread * m[0]) @ about(hinge, -14 + 90 * c - p['ext' + s] + knuckle))
        child(f + '2' + s, about(hinge, -24 + 112 * c + middle))
    # a fist's thumb folds down across the front of its fingers
    k = min(1, 1.15 * c)
    own = [about((ARM * v[0] + FWD * v[1] + PALM * v[2]) * m, np.linalg.norm(v) * m[0]) for v in form[-2:]]
    t1 = own[0] @ part_way(THUMB[1] - THUMB[0], ARM * 0.80 + PALM * 0.62 + FWD * 0.28, k, m)
    child('thumb1' + s, t1)
    child('thumb2' + s, t1.T @ own[1] @ part_way(THUMB[2] - THUMB[1], ARM * 0.30 + PALM * 0.42 - FWD * 0.80, k, m))


def solve(p):
    """{bone: (turn from the bind pose, head)}, {bone: scale}, {limb: how far (m) its target was out of reach}."""
    D, H, child = torso(p)
    over = {}
    if 'jaw' in REST:
        child('jaw', rx(-p['jaw'] * -1))
    gear.solve(p, child)
    for s, m in M.items():
        for k in ('1', '2') if 'ear1' + s in REST else ():
            e = p['ear' + s] * (0.7 if k == '1' else 0.45)
            child('ear' + k + s, rx(-e[0]) @ ry(e[1] * m[0]))
        # arm: the collarbone gives a little toward the reach, then IK
        t = p['hand' + s]
        q = H['chest'] + D['chest'] @ (REST['shoulder' + s] - REST['chest'])
        cur, want = D['chest'] @ unit(REST['upperarm' + s] - REST['shoulder' + s]), unit(t - q)
        ax = np.cross(cur, want)
        ang = np.degrees(np.arctan2(np.linalg.norm(ax), cur @ want))
        g = about(ax, min(24, ang * 0.20)) if np.linalg.norm(ax) > 1e-6 else np.eye(3)
        child('shoulder' + s, D['chest'].T @ g @ D['chest'])
        S = H['shoulder' + s] + D['shoulder' + s] @ (REST['upperarm' + s] - REST['shoulder' + s])
        a, b = REST['lowerarm' + s] - REST['upperarm' + s], REST['hand' + s] - REST['lowerarm' + s]
        el, wr, side, o = two_bone(S, t, p['elbow' + s], np.linalg.norm(a), np.linalg.norm(b))
        over['arm' + s] = o
        D['upperarm' + s], H['upperarm' + s] = fr(el - S, side) @ fr(a, A(0, 1, 0)).T, S
        D['lowerarm' + s], H['lowerarm' + s] = fr(wr - el, side) @ fr(b, A(0, 1, 0)).T, el
        D['hand' + s], H['hand' + s] = fr(p['fingers' + s], p['palm' + s]) @ fr(ARM * m, PALM * m).T, wr
        # (the forearm rolls part of the way with the hand, as a real one does)
        rel = D['lowerarm' + s].T @ D['hand' + s]
        w = unit(b)
        pv = unit(np.cross(w, A(0, 1, 0)))
        pr = rel @ pv
        pr = pr - w * (pr @ w)
        if np.linalg.norm(pr) > 0.2:
            tw = np.degrees(np.arctan2(np.cross(pv, unit(pr)) @ w, pv @ unit(pr)))
            D['lowerarm' + s] = D['lowerarm' + s] @ about(w, np.clip(tw, -150, 150) * 0.40)
        child('handslot' + s, np.eye(3))
        if hasattr(gear, 'hand'):                       # (a hand that isn't one: tentacles)
            gear.hand(p, child, s, m, D)
        else:
            fist(p, child, s, m)
        # leg
        J = H['hips'] + D['hips'] @ (REST['upperleg' + s] - REST['hips'])
        a, b = REST['lowerleg' + s] - REST['upperleg' + s], REST['foot' + s] - REST['lowerleg' + s]
        kn, an, side, o = two_bone(J, p['ankle' + s], p['knee' + s], np.linalg.norm(a), np.linalg.norm(b))
        over['leg' + s] = o
        D['upperleg' + s], H['upperleg' + s] = fr(kn - J, side) @ fr(a, A(0, -1, 0)).T, J
        D['lowerleg' + s], H['lowerleg' + s] = fr(an - kn, side) @ fr(b, A(0, -1, 0)).T, kn
        D['foot' + s], H['foot' + s] = eul(p['foot' + s]), an
        child('toes' + s, rx(p['toes' + s]))
        gear.leg(p, child, s, D['hips'].T @ unit(kn - J) * m)
    if hasattr(gear, 'carry'):                          # what he's holding, now that his hands are placed
        gear.carry(p, D, H)
    if 'turn' in p:                                     # the whole posed body turned about a point (a flip, a roll, lying down)
        R, piv = eul(p['turn']), p['piv']
        for n in H:
            if n == 'root':
                continue                                # (it stays where the game stands him)
            H[n] = R @ (H[n] - piv) + piv + p['off']
            D[n] = R @ D[n]
    if 'loose' in p:                                    # what hangs is where the physics put it (kit/loose.py)
        for n in NAMES:
            if n in p['loose']:
                D[n], H[n] = p['loose'][n], H[PARENT[n]] + D[PARENT[n]] @ (REST[n] - REST[PARENT[n]])
    if hasattr(gear, 'free'):                           # bones it puts where it likes, whatever they hang from
        gear.free(p, D, H)
    return D, H, gear.scale(p), over


# --- Feet and paws that stay where they're put -------------------------------------------------------------------------
BOOT, CAP = gear.BOOT, gear.CAP           # points of the sole and of the toe cap, off the ankle and the ball
STIFF = getattr(gear, 'STIFF', {})        # {side: more points of a boot whose toe doesn't bend, off the ankle (left-hand numbers)}


def settle(p):
    """Lifts an ankle just enough that no part of its boot, toe cap included, is under the floor; the same for a hand's fingers."""
    if FINGERS and min(p['hand.l'][2], p['hand.r'][2]) < 0.20:
        D, H, _, _ = solve(p)
        for s, m in M.items():
            low = min(min(H[f + '2' + s][2], (H[f + '2' + s] + D[f + '2' + s] @ ((finger(f)[2] - finger(f)[1]) * m))[2] + 0.004) - FINGERS[f][2] for f in FINGERS)
            if low < 0:
                p['hand' + s] = p['hand' + s] - A(0, 0, low)
    for s, m in M.items():
        F = eul(p['foot' + s])
        T = F @ rx(p['toes' + s])
        low = min([(F @ (q * m))[2] for q in (*BOOT, *STIFF.get(s, ()))] + [(F @ ((BALL - ANKLE) * m) + T @ (q * m))[2] for q in CAP]) + p['ankle' + s][2]
        if low < 0:
            p['ankle' + s] = p['ankle' + s] - A(0, 0, low)
    return p


def toe_bend(pitch, u, duty):
    """Toes flat on the floor while the heel lifts, straightening over the first part of the swing."""
    k = max(0.0, u % 1.0 - duty) / (1 - duty)
    return -max(0.0, pitch) * (1.0 - 0.7 * min(1, k / 0.45) ** 2 * (3 - 2 * min(1, k / 0.45)))


class Pad:
    """A foot (or a paw) rolling over the floor: `joint` is the ankle or wrist over a flat sole reaching from `heel` to `ball`
    along the ground (metres ahead of the joint), `high` above it."""

    def __init__(self, heel, ball, high):
        self.heel, self.ball, self.high = heel, ball, high

    def at(self, ahead, pitch, lift=0.0):
        """(how far ahead, how high) the joint is when the sole's middle stands `ahead`, tipped `pitch` (+ heel up)."""
        c, s = np.cos(np.radians(pitch)), np.sin(np.radians(pitch))
        piv = self.ball if pitch > 0 else self.heel
        return ahead + piv + (-piv * c + self.high * s), self.high * c + (piv if pitch > 0 else piv) * s + lift


FOOT, PAW = Pad(*gear.FOOT), Pad(*gear.PAW)


def step(pad, u, duty, stride, land, off, lift, mid=0.0, swing_pitch=None, carry=0.55, hold=0.25):
    """One limb's cycle at phase u: planted for `duty` of it (the floor carries it back `stride`), then through the air.
    Returns (ahead, high, pitch). land / off: the sole's tip as it comes down and leaves; hold: share of the stance spent flat."""
    u = u % 1.0

    def stance(k):
        f0, f1 = 0.22, 1 - (1 - 0.22) * (1 - hold)
        pt = land * (1 - k / f0) if k < f0 else mid if k < f1 else off * ((k - f1) / (1 - f1)) ** 1.35
        return (*pad.at(stride * (0.5 - k), pt), pt)
    if u < duty:
        return stance(u / duty)
    k = (u - duty) / (1 - duty)
    a, b = stance(1.0), stance(0.0)
    v = -stride * (1 - duty) / duty * carry
    h = lambda p0, p1, v0, v1: (2 * k ** 3 - 3 * k ** 2 + 1) * p0 + (k ** 3 - 2 * k ** 2 + k) * v0 + (-2 * k ** 3 + 3 * k ** 2) * p1 + (k ** 3 - k ** 2) * v1
    y = h(a[0], b[0], v, v)
    e = k * k * (3 - 2 * k)
    z = a[1] + (b[1] - a[1]) * e + lift * np.sin(np.pi * k ** 0.85) ** 1.3
    top = swing_pitch if swing_pitch is not None else off * 0.9
    pt = a[2] * (1 - k) ** 2 + 2 * k * (1 - k) * top + b[2] * k ** 2
    floor = pad.at(0, pt)[1] + 0.004 * np.sin(np.pi * k)
    return y, max(z, floor), pt
