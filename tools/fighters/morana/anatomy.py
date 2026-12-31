"""Morana's joints in the bind pose (metres, z up, facing -y, her left +x) and her bone list, shared by the sculpt, the rig and the animation.
Measured off handoff/wasp/morana-turnaround.jpg; she stands 1.0 m to the crown, her antennae reach 1.07.

Six limbs: two big arms (the kit's usual names), two small ones at the ribs (the same names with a 2), two legs. Her abdomen is a glass barrel on a stalk
that stretches, so it can come through between her legs. The mask, what is under it, the gun and what is see-through are meshes of their own on these
same bones (sculpt.PIECES), so the game can show or hide each."""
import os
import sys

import numpy as np

sys.path.append(os.path.join(os.path.dirname(os.path.abspath(__file__)), '../kit'))     # (the tools every fighter shares)
NAME = 'Morana'
A = lambda *v: np.array(v, dtype=float)
unit = lambda v: np.asarray(v, float) / np.linalg.norm(v)
MIRROR = A(-1, 1, 1)
SIDES = ((1, A(1, 1, 1)), (-1, MIRROR))

# --- the big arms ---
SHOULDER, ELBOW, WRIST = A(.118, .026, .748), A(.194, .036, .633), A(.262, .002, .515)
FORE = unit(WRIST - ELBOW)
ARM = unit(A(.16, -.20, -.96))                    # the way the left hand hangs
PALM = unit(A(-1, .10, 0) - ARM * (ARM @ A(-1, .10, 0)))                          # and its palm faces: in
FWD = np.cross(PALM, ARM)                         # towards the thumb: in front
# finger: how far forward of the hand's middle its knuckle sits, how far out from the wrist, its radius, its three lengths (the last is the claw)
FINGERS = {'index': (.0175, .078, .0128, (.033, .027, .042)), 'middle': (-.0165, .080, .0128, (.034, .027, .042))}


def _digit(k, spread, ln, bend=(-.10, .28, .85)):
    out = [k]
    for n, b in zip(ln, bend):
        out.append(out[-1] + unit(ARM + FWD * spread * (1 - max(0, b)) + PALM * b) * n)
    return out


def finger(n):
    """Knuckle, two joints and the claw's tip of a left finger."""
    f, out, _, ln = FINGERS[n]
    return _digit(WRIST + ARM * out + FWD * f - PALM * .004, f * 7, ln)


THUMB = [WRIST + ARM * .026 + FWD * .020 + PALM * .010, WRIST + ARM * .050 + FWD * .038 + PALM * .026, WRIST + ARM * .076 + FWD * .046 + PALM * .037, WRIST + ARM * .113 + FWD * .036 + PALM * .048]
THUMB_R = .0118

# --- the small arms ---
SHOULDER2, ELBOW2, WRIST2 = A(.090, -.006, .668), A(.138, .010, .592), A(.1700, -.022, .508)
FORE2 = unit(WRIST2 - ELBOW2)
ARM2 = unit(A(.08, -.16, -.98))
PALM2 = unit(A(-1, .30, 0) - ARM2 * (ARM2 @ A(-1, .30, 0)))
FWD2 = np.cross(PALM2, ARM2)
_k2 = lambda f: WRIST2 + ARM2 * .036 + FWD2 * f


def _digit2(f, ln=(.020, .016, .026), bend=(0, .25, .80)):
    out = [_k2(f)]
    for n, b in zip(ln, bend):
        out.append(out[-1] + unit(ARM2 + FWD2 * f * 10 * (1 - b) + PALM2 * b) * n)
    return out


CLAWS2 = {'claw_a': _digit2(.0100), 'claw_b': _digit2(-.0095)}
THUMB2 = [WRIST2 + ARM2 * .012 + FWD2 * .013 + PALM2 * .004, WRIST2 + ARM2 * .029 + FWD2 * .024 + PALM2 * .012, WRIST2 + ARM2 * .052 + FWD2 * .022 + PALM2 * .021]

# --- legs ---
HIP, KNEE, ANKLE = A(.057, .004, .478), A(.097, -.012, .290), A(.116, .050, .085)
TOE_WAY = unit(A(.34, -.94, 0))
HEEL = A(.108, .068, .030)
BALL = A(.150, -.024, .030)
TOE = BALL + TOE_WAY * .055

# --- head: measured off handoff/wasp/morana-head-views.webp. Its front view gives x and z, its side view y and z (both in the picture's own pixels) ---
PX, MID, CROWN = .00095, 199.6, 223
wide, up_, deep = lambda h: h * PX, lambda v: 1 - (v - CROWN) * PX, lambda u: -.096 + (940.4 - u) * PX       # h: pixels off the front view's middle; v: down; u: along the side view
at_px = lambda h, v, u: A(wide(h), deep(u), up_(v))
HEAD = A(0, .012, .800)
EYE, EYE_R = A(.0236, -.0220, .8866), .0550                                   # a big flat ball, so her long eye wraps the corner of her face as in the side view
HINGE = A(0, -.040, .842)
ANTENNA = [A(.0430, -.0060, .9880), A(.0480, -.0135, 1.0130), A(.0745, -.0480, 1.0646), A(.1105, -.0840, 1.0440), A(.1385, -.1200, 1.0030), A(.1570, -.1460, .9506)]
# her pincers, level by level: how far down the picture, outer edge, inner edge, the ridge down their front (off the middle); back and front (side view)
FANG = np.array([(388, 45.5, 39.5, 42.5, 899, 909), (391, 48.4, 37, 42.5, 898, 916), (395, 51, 32.5, 42.4, 896.5, 921.5), (400, 53, 24.2, 42.4, 895, 926.8), (405, 53.4, 19.8, 42.2, 892, 930), (410, 53.4, 19.8, 42, 889.5, 932.3),
                 (415, 52.3, 20.4, 41, 892, 934.3), (420, 50.2, 20.2, 37, 899, 935.6), (426, 46.6, 20.2, 31.5, 913, 936.6), (432, 41.3, 17.6, 26, 921.5, 937.2), (437, 35, 14.8, 21.3, 926.5, 937.5), (441, 28, 12.6, 16.5, 930.5, 937.6),
                 (444.3, 11.6, 11.2, 11.4, 936.5, 937.7)], float)
MAND = [at_px((o + i) / 2, v, (r + f) / 2) for v, o, i, _, r, f in FANG]


def _turn(axis, deg):
    a = np.radians(deg)
    x, y, z = axis
    k = np.array([[0, -z, y], [z, 0, -x], [-y, x, 0]], float)
    return np.eye(3) + np.sin(a) * k + (1 - np.cos(a)) * k @ k


def jaw_out(w=1.0):
    """How her left pincer sits while the mask is on: swung out and forward through the hole in its cheek. (turn, move)"""
    return _turn((1, 0, 0), -16 * w) @ _turn((0, 1, 0), -34 * w), A(.0140, -.0120, -.0020) * w


# --- the barrel ---
TANK0, TANK1 = A(0, .084, .557), A(0, .295, .3165)
BARREL = unit(TANK1 - TANK0)
TANK_L = float(np.linalg.norm(TANK1 - TANK0))
STING = TANK1 + BARREL * .100
STALK = [A(0, .046, .568), A(0, .062, .566), A(0, .076, .562), TANK0 + BARREL * .012]

# --- wings: root, two more along, tip (left) ---
WINGS = {'wing_up': [A(.053, .084, .778), A(.331, .300, .972)], 'wing_lo': [A(.050, .086, .757), A(.273, .249, .752)]}

# --- the shackle's chain, off her right forearm: (her right is -x) ---
CHAIN = [A(-.2935, .001, .540), A(-.3095, -.001, .523), A(-.3205, -.002, .487), A(-.3295, -.003, .455), A(-.3335, -.003, .418)]

# --- the gun: made lying along +x from its butt (sculpt it there), hung on her back by GUN_AT and GUN_WAY ---
GUN_L = .740
GUN_S = GUN_L / 1120                              # metres a pixel of the picture (handoff/wasp/morana-gun.webp)
gun_px = lambda x, y: A((x - 372) * GUN_S, 0, (250 - y) * GUN_S)                     # a place in the picture, off the pistol grip
_g = np.radians(62)
_x = unit(A(-np.cos(_g), .06, np.sin(_g)))        # up over her right shoulder
_n = unit(A(0, 1, 0) - _x * _x[1])                # its left side looks out behind her
GUN_R = np.stack([_x, _n, np.cross(_x, _n)], 1)
GUN_AT = A(.060, .172, .640)
on_back = lambda p: GUN_AT + np.asarray(p, float) @ GUN_R.T
LINE_N = 8


def gas_line():
    """The hose from the gun's butt down to the barrel's collar: hanging in a loop."""
    from forms import curve
    a, b = on_back(gun_px(186, 262)), TANK0 + BARREL * .030 + A(.052, .012, 0)
    return curve([a, a + A(.030, .014, -.040), (a + b) / 2 + A(.055, .035, -.075), b + A(.050, .030, -.030), b], LINE_N + 1)


def bones():
    """[(name, parent, head, tail)] with parents first."""
    b = [
        ('root', None, A(0, 0, 0), A(0, 0, .1)),
        ('hips', 'root', A(0, .008, .505), A(0, .006, .570)),
        ('spine', 'hips', A(0, .004, .575), A(0, .002, .650)),
        ('chest', 'spine', A(0, .002, .650), A(0, .010, .755)),
        ('neck', 'chest', A(0, .020, .760), HEAD),
        ('head', 'neck', HEAD, A(0, .006, .960)),
        ('jaw', 'head', HINGE, HINGE + A(0, -.052, -.018)),
        ('mask', 'head', A(0, -.030, .880), A(0, -.120, .860)),
        ('ruff', 'chest', A(0, .020, .800), A(0, -.060, .800)),
    ]
    for i in range(3):
        b.append((f'stalk{i + 1}', f'stalk{i}' if i else 'hips', STALK[i], STALK[i + 1]))
    b += [('tank', 'stalk3', STALK[3], TANK1), ('glass', 'tank', TANK0 + BARREL * .167, TANK0 + BARREL * .22), ('sting', 'tank', TANK1, STING),
          ('gun', 'chest', on_back(A(0, 0, 0)), on_back(gun_px(520, 250))), ('muzzle', 'gun', on_back(gun_px(1268, 133)), on_back(gun_px(1330, 133)))]
    L = gas_line()
    for i in range(LINE_N):
        b.append((f'line.{i:02d}', f'line.{i - 1:02d}' if i else 'gun', L[i], L[i + 1]))
    for s, m in (('.l', A(1, 1, 1)), ('.r', MIRROR)):
        def P(n, par, h, t):
            b.append((n + s, par if par in ('hips', 'chest', 'head', 'mask') else par + s, h * m, t * m))
        for i in range(4):
            P(f'ear{i + 1}', f'ear{i}' if i else 'head', ANTENNA[0 if i == 0 else i + 1], ANTENNA[i + 2])
        P('mandible', 'head', MAND[0], MAND[-1])
        P('shoulder', 'chest', A(.040, .022, .765), SHOULDER)
        P('upperarm', 'shoulder', SHOULDER, ELBOW)
        P('lowerarm', 'upperarm', ELBOW, WRIST)
        P('hand', 'lowerarm', WRIST, WRIST + ARM * .070)
        P('handslot', 'hand', WRIST + ARM * .070 + PALM * .030, WRIST + ARM * .070 + PALM * .030 + FWD * .05)
        for n in FINGERS:
            q = finger(n)
            for i in range(3):
                P(f'{n}{i + 1}', f'{n}{i}' if i else 'hand', q[i], q[i + 1])
        for i in range(3):
            P(f'thumb{i + 1}', f'thumb{i}' if i else 'hand', THUMB[i], THUMB[i + 1])
        P('shoulder2', 'chest', A(.050, -.004, .690), SHOULDER2)
        P('upperarm2', 'shoulder2', SHOULDER2, ELBOW2)
        P('lowerarm2', 'upperarm2', ELBOW2, WRIST2)
        P('hand2', 'lowerarm2', WRIST2, WRIST2 + ARM2 * .034)
        for n, q in CLAWS2.items():
            for i in range(3):
                P(f'{n}{i + 1}', f'{n}{i}' if i else 'hand2', q[i], q[i + 1])
        for i in range(2):
            P(f'claw_t{i + 1}', f'claw_t{i}' if i else 'hand2', THUMB2[i], THUMB2[i + 1])
        P('upperleg', 'hips', HIP, KNEE)
        P('lowerleg', 'upperleg', KNEE, ANKLE)
        P('foot', 'lowerleg', ANKLE, BALL)
        P('toes', 'foot', BALL, TOE)
        for n, (r, t) in WINGS.items():
            for i in range(3):
                P(f'{n}{i + 1}', f'{n}{i}' if i else 'chest', r + (t - r) * i / 3, r + (t - r) * (i + 1) / 3)
    for i in range(len(CHAIN)):                                    # (the last one marks the tip)
        t = CHAIN[i + 1] if i + 1 < len(CHAIN) else CHAIN[i] + (CHAIN[i] - CHAIN[i - 1]) * .4
        b.append((f'cloth_chain.{i:02d}', f'cloth_chain.{i - 1:02d}' if i else 'lowerarm.r', CHAIN[i], t))
    return b
