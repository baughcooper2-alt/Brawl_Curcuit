"""What only Kurenai has: a katana that lives in its sheath, in her hand, in both hands, or stuck in the ground; seven tails that float in a
fan and can strike together; and the shape of her paws (used by kit/poser.py and kit/motion.py)."""
import numpy as np

import sculpt
from anatomy import *

REST = {b[0]: b[2] for b in bones()}
SCALED = ('sword',)                                                                # bones whose clips keep place and size too
BOOT = [A(x, y, -ANKLE[2]) for x in (-0.036, 0.040) for y in (0.046, 0.0, -0.060)]
CAP = [A(x, y, -BALL[2]) for x, y in ((-0.048, -0.030), (0.052, -0.030), (0.0, -0.066), (0.0, 0.0))]
FOOT, PAW = (-0.046, 0.098, float(ANKLE[2])), (-0.012, 0.090, 0.046)                # heel, ball, height of the joint
LOOSE = [b[0] for b in bones() if b[0].startswith('cloth_') and not b[0].startswith('cloth_tail')]
RS = sculpt.sword_frame()                                                          # x across the flat, y the cutting edge, z to the pommel

# sw: 1 the sword is in her right hand (0: in its sheath). swr: how far round it's turned in that hand, degrees (90 as she takes hold of it in the
# sheath, 0 edge along her knuckles, 180 edge back). swt: its own tilt in the hand (toward the edge, across). swo: slid along the grip. swb: her
# left hand is on the grip too. rev: 1 held upside down, the blade out of the little finger's side.
# swf: 1 it stands by itself at swat, turned swtr (pitch, yaw, roll; at zero it points straight down).
# Rout: with Rhilt, how far along the sheath the grip's been pulled out of it (0.42: the tip's just leaving).
# Rhilt, Lsheath: that hand really is on the sheathed grip / the sheath's mouth. saya: the sheath's tilt (pitch, yaw).
# tail: (pitch, yaw) of the whole fan, + is up and over / to her right; fan: how wide it's open (1 as built); troll: the fan turned about her
# back; tbend: each joint's own bend (pitch, yaw), so 30 curls them right over her head; wag: how far they drift; twag: how fast.
KEYS = dict(sw=0.0, swr=0.0, swt=A(0, 0), swo=0.0, swb=0.0, rev=0.0, swf=0.0, swat=A(0, -0.25, 0.40), swtr=A(0, 0, 0), Rhilt=0.0, Rout=0.0, Lsheath=0.0, saya=A(0, 0),
            tail=A(0, 0), fan=1.0, troll=0.0, tbend=A(0, 0), wag=1.0, twag=1.0)
copy = lambda: {n: (v.copy() if isinstance(v, np.ndarray) else v) for n, v in KEYS.items()}
key = copy


def pose():
    return {**copy(), '_tail': np.zeros((TAIL_N, 2)), '_f': 0.0, '_n': 66.0}


def place(k, p):
    p.update({n: (k[n].copy() if isinstance(k[n], np.ndarray) else k[n]) for n in KEYS})


def _saya(p):
    from poser import eul
    return eul((p['saya'][0], p['saya'][1], 0))


def sheathed(p, D, H):
    """The sheathed sword's turn from rest, and where its bone is, by the hips."""
    R = D['hips'] @ _saya(p)
    m = H['hips'] + D['hips'] @ (REST['sheath'] - REST['hips'])
    return R, m + R @ (REST['sword'] - REST['sheath']), m


def _give(p, s, w, hand, fingers, palm, elbow, curl):
    for n, v in (('hand', hand), ('fingers', fingers), ('palm', palm), ('elbow', elbow)):
        p[n + s] = p[n + s] * (1 - w) + v * w
    p['curl' + s] = p['curl' + s] * (1 - w) + curl * w


SLOT = ARM * 0.066 + PALM * 0.037                                                     # the middle of a closed fist, off the wrist


def _wrist(at, fingers, palm, forward, m):
    """Where a wrist is whose fist is closed round `at`."""
    return at - fingers * (SLOT @ ARM) - palm * (SLOT @ PALM)


def held(p, f, q):
    """The sword's frame (x flat, y edge, z pommel) in the right hand whose fingers point f and palm faces q."""
    from poser import about, unit as u
    f = u(f)
    q = u(q - f * (q @ f))
    th = np.cross(f, q)                                                             # (the thumb's side, a right hand)
    a = np.radians(p['swr'])
    z = -th if p['rev'] < 0.5 else th
    y = f * np.cos(a) - q * np.sin(a)
    F = np.stack([np.cross(y, z), y, z], 1)
    return F @ about(A(1, 0, 0), p['swt'][0]) @ about(A(0, 1, 0), p['swt'][1])


def hands(p, D, H):
    """Before the arms are solved: a hand that belongs on the grip or the sheath goes there."""
    if p['Rhilt'] > 0:
        R, at, m = sheathed(p, D, H)
        z = R @ RS[:, 2]
        f = D['hips'] @ A(1, 0, 0)
        f = f - z * (f @ z)
        f /= np.linalg.norm(f)
        q = np.cross(-z, f)
        _give(p, '.r', p['Rhilt'], _wrist(at + z * p['Rout'], f, q, None, None), f, q, D['chest'] @ A(-1, 0.10, -0.25), 0.92)
    if p['Lsheath'] > 0:
        R, at, m = sheathed(p, D, H)
        z = R @ RS[:, 2]
        q = D['hips'] @ A(-1, 0, 0)
        q = q - z * (q @ z)
        q /= np.linalg.norm(q)
        f = np.cross(z, q)
        _give(p, '.l', p['Lsheath'], _wrist(m - z * 0.036, f, q, None, None), f, q, D['chest'] @ A(0.9, 1, 0.1), 0.80)
    if p['swb'] > 0:
        F = held(p, p['fingers.r'], p['palm.r'])
        f = p['fingers.r'] / np.linalg.norm(p['fingers.r'])
        q = p['palm.r'] - f * (p['palm.r'] @ f)
        q /= np.linalg.norm(q)
        at = p['hand.r'] + f * (SLOT @ ARM) + q * (SLOT @ PALM) + F[:, 2] * (0.052 + p['swo'])
        fl = F[:, 1]
        ql = np.cross(fl, -F[:, 2])
        _give(p, '.l', p['swb'], _wrist(at, fl, ql, None, None), fl, ql, D['chest'] @ A(0.8, 0.5, -0.6), 0.95)


def solve(p, child):
    from poser import about, eul, unit as u
    child('sheath', _saya(p))
    child('sword', np.eye(3))
    c = 2 * np.pi * p['_f'] / p['_n']
    for k, (n, (d, cu, _, _)) in enumerate(FAN.items()):
        d, mid = u(d), u(A(0, 1.0, 0.45))
        ax = np.cross(mid, d)
        s = about(ax, (p['fan'] - 1) * np.degrees(np.arctan2(np.linalg.norm(ax), mid @ d))) if np.linalg.norm(ax) > 1e-6 else np.eye(3)
        for i in range(TAIL_N):
            w = p['wag'] * (2.2, 3.0, 4.2, 5.2, 5.6)[i]
            a = c * p['twag'] - 0.85 * i - 1.7 * k                                       # (each on its own time, the wave running out to its tip)
            r = eul((w * np.sin(a) + p['_tail'][i][0] + (p['tail'][0] if i == 0 else p['tbend'][0]), 0.9 * w * np.cos(a * 1.0 + 0.6 * k) + p['_tail'][i][1] + (p['tail'][1] if i == 0 else p['tbend'][1]), 0))
            child(f'{n}.{i:02d}', r @ about(A(0, 1, 0), p['troll']) @ s if i == 0 else r)
        child(f'{n}.{TAIL_N:02d}', np.eye(3))


def leg(p, child, s, v):
    """The coat's panels ride up off a raised thigh, and off one that goes back; the red sash off either."""
    from poser import rx, ry
    m = 1 if s == '.l' else -1
    flex, out = np.degrees(np.arctan2(-v[1], -v[2])) - 3, np.degrees(np.arctan2(v[0], -v[2])) - 6
    up, back = np.clip(flex - 14, 0, 95), np.clip(-flex - 4, 0, 80)
    side = np.clip(out, 0, 60)
    turn = {'front': rx(-0.62 * up + 0.20 * back) @ ry(-(0.55 * side + 0.26 * up) * m), 'side': rx(-0.40 * up + 0.50 * back) @ ry(-(0.70 * side + 0.16 * up) * m), 'back': rx(0.80 * back + 0.05 * up) @ ry(-0.40 * side * m)}
    for n in LOOSE:
        a, i = n.split('.')
        if a.startswith('cloth_skirt') and a.endswith(s.replace('.', '_')):
            child(n, turn[a.split('_')[2]] if i == '00' else np.eye(3))
    p['_up' + s] = up
    if s == '.r':
        lift = 0.5 * max(p['_up.l'], p['_up.r'])
        for n in LOOSE:
            if not n.startswith('cloth_skirt'):
                child(n, rx(-lift) if n in ('cloth_sash.00', 'cloth_chain_tassel.00') else np.eye(3))


def carry(p, D, H):
    """The sword, now that her hands are placed (kit/poser.py)."""
    from poser import eul, toward
    R, at, _ = sheathed(p, D, H)
    if p['sw'] > 0:
        h = D['hand.r']
        f, q = h @ (ARM * MIRROR), h @ (PALM * MIRROR)
        F = held(p, f, q)
        R1, at1 = F @ RS.T, H['hand.r'] + f * (SLOT @ ARM) + q * (SLOT @ PALM) + F[:, 2] * p['swo']
        if p['sw'] < 1:
            R1, at1 = toward(R, R1, p['sw']), at * (1 - p['sw']) + at1 * p['sw']
        R, at = R1, at1
    if p['swf'] > 0:
        F = eul(p['swtr']) @ np.diag([-1.0, -1.0, 1.0])
        R1, at1 = F @ RS.T, p['swat']
        R, at = toward(R, R1, p['swf']) if p['swf'] < 1 else R1, at * (1 - p['swf']) + at1 * p['swf']
    D['sword'], H['sword'] = R, at


def scale(p):
    return {'sword': (1.0,) * 3}


def swing(trail, ks, pit, yaw, up, cp, air):
    """Her tails come after her: each joint a little later than the one before it."""
    ty = [trail(yaw + 0.4 * np.array([k['ch'][1] for k in ks]), 2.5 + 1.3 * i, 0.55, 40) for i in range(TAIL_N)]
    tp = [trail(pit, 2.5 + 1.3 * i, 0.30, 26) + trail(up, 2.5 + 1.3 * i, 2.6, 30) for i in range(TAIL_N)]
    n = float(max(66, round((len(ks) - 1) / 66.0) * 66)) if len(ks) % 66 != 1 else 66.0
    n = (len(ks) - 1) / max(1, round((len(ks) - 1) / 66.0))                               # (whole waves in a loop)

    def own(f, k, p):
        p['_tail'] = np.array([[tp[i][f], ty[i][f]] for i in range(TAIL_N)]) * np.array([0.34, 0.26, 0.22, 0.18, 0.14])[:, None]
        p['_f'], p['_n'] = float(f), n
    return own


def on_floor(P):
    """What the floor holds up: all of her but the sheath's foot and the coat's hem (not weighted to her body)."""
    return np.ones(len(P), bool)
