"""Scourge's joints in the bind pose (metres, z up, facing -y, his left +x) and his bone list, shared by the sculpt, the rig and
the animation. Proportions measured off the owner's key art: long legs, a narrow waist, wide shoulders, huge cuffs, a huge hat.
Everything that hangs (face tendrils, coat, sash, feathers, pendant) is a chain of bones, so the physics can move it."""
import os
import sys

import numpy as np

sys.path.append(os.path.join(os.path.dirname(os.path.abspath(__file__)), '../kit'))     # (the tools every fighter shares)
NAME = 'Scourge'
A = lambda *v: np.array(v, dtype=float)
TAU = 2 * np.pi
MIRROR = A(-1, 1, 1)
SIDES = (('.l', A(1, 1, 1)), ('.r', MIRROR))

ARM = A(0.669, 0.0, -0.743)      # the bind pose's arm direction (left): 48 degrees below level
PALM = A(-0.743, 0.0, -0.669)    # the way the left hand's suckers face: in to the body
FWD = A(0, -1, 0)
FINGERS = {}                     # (his hands are tentacles: see LOBE and THUMB)

SHOULDER = A(0.190, 0.010, 0.794)
ELBOW = SHOULDER + ARM * 0.150 + A(0, 0.006, 0)
WRIST = ELBOW + ARM * 0.150 + A(0, -0.010, 0)
HIP, KNEE, ANKLE = A(0.066, 0.004, 0.500), A(0.078, -0.012, 0.262), A(0.082, 0.012, 0.085)
BALL, TOE = A(0.088, -0.080, 0.030), A(0.093, -0.148, 0.028)


# the head and hat are sculpted at one size and place, and set on his neck a little bigger and higher
HEAD_O, HEAD_K, HEAD_UP = A(0, 0, 0.800), 1.10, A(0, -0.006, 0.040)
on_head = lambda p: HEAD_O + (np.asarray(p, float) - HEAD_O) * HEAD_K + HEAD_UP
HAT_O, HAT_K = A(0, 0.004, 0.950), 0.89
on_hat = lambda p: on_head(HAT_O + (np.asarray(p, float) - HAT_O) * HAT_K + A(0, 0.006, -0.022))
off_head = lambda p: HEAD_O + (np.asarray(p, float) - HEAD_UP - HEAD_O) / HEAD_K


def curve(pts, n):
    """n points along a smooth curve through pts (Catmull-Rom, evenly spaced)."""
    p = np.asarray(pts, float)
    q = np.concatenate([[2 * p[0] - p[1]], p, [2 * p[-1] - p[-2]]])
    out = []
    for i in range(1, len(q) - 2):
        t = np.linspace(0, 1, 24, endpoint=False)[:, None]
        a, b, c, d = q[i - 1:i + 3]
        out.append(0.5 * (2 * b + (c - a) * t + (2 * a - 5 * b + 4 * c - d) * t ** 2 + (3 * b - a - 3 * c + d) * t ** 3))
    out = np.concatenate(out + [p[-1:]])
    s = np.concatenate([[0], np.cumsum(np.linalg.norm(np.diff(out, axis=0), axis=1))])
    u = np.linspace(0, s[-1], n)
    return np.stack([np.interp(u, s, out[:, i]) for i in range(out.shape[1])], 1)


# --- The hands: a long lobe that wraps, and a short one opposite it (left hand; the suckers face PALM / away from it) --
hand = lambda a, p, f=0.0: WRIST + ARM * a + PALM * p + FWD * f
LOBE = curve([hand(0.000, 0.000), hand(0.060, -0.022, 0.004), hand(0.130, -0.034, 0.010), hand(0.205, -0.022, 0.014), hand(0.270, 0.004, 0.012), hand(0.318, 0.030, 0.008)], 7)
THUMB = curve([hand(0.020, 0.010), hand(0.070, 0.044, 0.004), hand(0.120, 0.052, 0.008), hand(0.160, 0.040, 0.010)], 4)
GRIP = hand(0.118, 0.010, 0.006)         # the middle of what he holds
LOBE_R = [0.054, 0.046, 0.041, 0.035, 0.028, 0.019, 0.007]
THUMB_R = [0.044, 0.037, 0.030, 0.017]

# --- His face's tendrils: (root to tip, radii). r: his right. The five the art shows are traced off it; the far side mirrors them
TENDRILS = {
    'curl_r': ([(-0.096, -0.092, 0.853), (-0.142, -0.086, 0.836), (-0.170, -0.076, 0.818), (-0.188, -0.068, 0.797), (-0.1980, -0.069, 0.778), (-0.1950, -0.079, 0.765), (-0.1850, -0.091, 0.761), (-0.1700, -0.103, 0.768)],
               [0.0155, 0.0172, 0.0174, 0.0166, 0.0146, 0.0116, 0.0080, 0.0026]),
    'small_r': ([(-0.110, -0.078, 0.824), (-0.139, -0.080, 0.797), (-0.152, -0.085, 0.771), (-0.158, -0.090, 0.748), (-0.153, -0.095, 0.729)], [0.0124, 0.0122, 0.0102, 0.0066, 0.0020]),
    'mid_r': ([(-0.072, -0.100, 0.849), (-0.126, -0.114, 0.823), (-0.157, -0.124, 0.787), (-0.158, -0.128, 0.765), (-0.148, -0.130, 0.749), (-0.137, -0.130, 0.734), (-0.141, -0.132, 0.713), (-0.156, -0.136, 0.693), (-0.178, -0.140, 0.674)],
              [0.0215, 0.0220, 0.0210, 0.0194, 0.0170, 0.0142, 0.0106, 0.0068, 0.0024]),
    'long': ([(-0.034, -0.106, 0.861), (-0.074, -0.134, 0.812), (-0.092, -0.147, 0.778), (-0.087, -0.150, 0.752), (-0.059, -0.151, 0.732), (-0.016, -0.150, 0.715), (0.026, -0.148, 0.697), (0.056, -0.146, 0.674), (0.069, -0.144, 0.647), (0.056, -0.146, 0.622), (0.027, -0.150, 0.599), (-0.012, -0.154, 0.583)],
             [0.0225, 0.0250, 0.0262, 0.0258, 0.0246, 0.0228, 0.0206, 0.0182, 0.0154, 0.0122, 0.0076, 0.0024]),
    'mid_l': ([(0.000, -0.106, 0.856), (-0.010, -0.124, 0.822), (0.000, -0.129, 0.797), (0.027, -0.131, 0.777), (0.077, -0.129, 0.767), (0.122, -0.126, 0.754), (0.136, -0.126, 0.730), (0.125, -0.130, 0.705), (0.101, -0.136, 0.681)],
              [0.0176, 0.0162, 0.0158, 0.0156, 0.0146, 0.0136, 0.0118, 0.0084, 0.0020]),
    'drop_l': ([(0.070, -0.098, 0.850), (0.118, -0.104, 0.824), (0.150, -0.104, 0.790), (0.158, -0.102, 0.762), (0.152, -0.106, 0.736), (0.160, -0.112, 0.710), (0.180, -0.118, 0.690)], [0.0205, 0.0200, 0.0176, 0.0148, 0.0114, 0.0072, 0.0020]),
    'curl_l': ([(0.094, -0.090, 0.855), (0.138, -0.082, 0.842), (0.168, -0.070, 0.824), (0.184, -0.062, 0.802), (0.186, -0.064, 0.782), (0.176, -0.074, 0.772), (0.164, -0.084, 0.777)], [0.0155, 0.0168, 0.0168, 0.0156, 0.0128, 0.0084, 0.0026]),
}
T_BONES = {'small_r': 4, 'long': 8, 'drop_l': 5, 'curl_l': 5}      # (the others: 6)
INNER = {'long': (-0.84, -0.36, -0.42), 'mid_r': (0.80, -0.60, 0.0), 'mid_l': (0.30, -0.60, 0.55), 'drop_l': (-0.70, -0.60, 0.0), 'curl_r': (0.35, 0.10, -0.75), 'curl_l': (-0.35, 0.10, -0.75)}     # the way their suckers face


def tendril(n):
    """A tendril's joints, root to tip (as sculpted)."""
    return curve(TENDRILS[n][0], T_BONES.get(n, 6) + 1)


# --- His four cloak tentacles: folded away inside his coat but for the moves they come out on. In the bind pose each stands straight up
# (root to tip), its suckers facing front; gear.free lays it along whatever path a clip gives it
TENT_N, TENT_L = 8, 0.95
TENT = {f'tent{i + 1}': A(x, 0.040, 0.100) for i, x in enumerate((0.130, -0.130, 0.045, -0.045))}      # left, right, left, right
TENT_R = [0.030, 0.0350, 0.0345, 0.0320, 0.0285, 0.0240, 0.0185, 0.0125, 0.0030]
TENT_CUPS = [0.20, 0.30, 0.395, 0.485, 0.565, 0.64, 0.71, 0.775, 0.835, 0.89]
tentacle = lambda n: TENT[n] + np.linspace(0, TENT_L, TENT_N + 1)[:, None] * A(0, 0, 1)


# --- The coat's skirt, as a surface: azimuth (0 front, + to his left) and height ----------------------------------------
BELT_Z, HEM_Z = 0.572, 0.135
COAT = {'coat_f.r': -20, 'coat_s.r': -64, 'coat_b.r': -112, 'coat_t.r': -158, 'coat_t.l': 160, 'coat_b.l': 118, 'coat_s.l': 78, 'coat_f.l': 40}
EDGE_R, EDGE_L = -7.0, 33.0              # where the skirt's two front edges are (it hangs open over his left leg, as in the art)


def skirt(az, z, out=0.0):
    """The skirt's surface at azimuth az (degrees) and height z, `out` further from him."""
    a = np.radians(np.asarray(az, float))
    k = np.clip((BELT_Z - np.asarray(z, float)) / (BELT_Z - HEM_Z), -0.1, 1.2)
    side = np.abs(np.sin(a))
    rx_, ry_ = 0.104 + 0.152 * np.maximum(k, 0) ** 0.95, 0.094 + 0.136 * np.maximum(k, 0) ** 0.98
    r = 1 / np.sqrt((np.sin(a) / rx_) ** 2 + (np.cos(a) / ry_) ** 2) + out + 0.012 * np.sin(k * 3.0) * side
    return np.stack([r * np.sin(a), 0.004 - r * np.cos(a), np.broadcast_to(z, r.shape) + 0 * r], -1)


COAT_Z = [0.566, 0.440, 0.300, 0.150]
SASH = {'sash_a': [A(0.046, -0.112, 0.566), A(0.058, -0.144, 0.478), A(0.068, -0.158, 0.372), A(0.066, -0.164, 0.248)],
        'sash_b': [A(0.080, -0.100, 0.566), A(0.112, -0.126, 0.500), A(0.138, -0.138, 0.430), A(0.156, -0.144, 0.352)]}
FEATHER = {'plume_a': curve([(-0.070, 0.040, 1.015), (-0.112, 0.060, 1.082), (-0.172, 0.082, 1.122), (-0.236, 0.100, 1.122), (-0.292, 0.112, 1.092)], 5),
           'plume_b': curve([(-0.078, 0.045, 0.998), (-0.134, 0.068, 1.040), (-0.200, 0.088, 1.052), (-0.268, 0.106, 1.022), (-0.318, 0.116, 0.968)], 5)}
EYE, EYE_R = A(0.0425, -0.0630, 0.9035), 0.0335
KNOT = A(-0.072, -0.128, 0.566)          # the rope belt's knot, and the pendant anchor hanging off it
PENDANT = A(-0.080, -0.176, 0.482)
EPAULET = SHOULDER + A(0.022, -0.010, 0.068)


def bones():
    """[(name, parent, head, tail)] with parents first."""
    b = [
        ('root', None, A(0, 0, 0), A(0, 0, 0.1)),
        ('hips', 'root', A(0, 0.006, 0.515), A(0, 0.004, 0.580)),
        ('spine', 'hips', A(0, 0.004, 0.580), A(0, 0.008, 0.660)),
        ('chest', 'spine', A(0, 0.008, 0.660), A(0, 0.014, 0.808)),
        ('neck', 'chest', A(0, 0.014, 0.808), on_head((0, 0.002, 0.835))),
        ('head', 'neck', on_head((0, 0.002, 0.835)), on_head((0, 0.002, 1.000))),
        ('hat', 'head', on_hat(HAT_O), on_hat(HAT_O + A(0, 0, 0.10))),
        ('pendant1', 'hips', KNOT, PENDANT),
        ('pendant2', 'pendant1', PENDANT, PENDANT - A(0, 0, 0.09)),
    ]

    def chain(name, parent, pts):
        for i, (h, t) in enumerate(zip(pts, pts[1:])):
            b.append((f'{name}{i + 1}', parent if i == 0 else f'{name}{i}', A(*h), A(*t)))
    for n, p in FEATHER.items():
        chain(n, 'hat', on_hat(p))
    for n in TENDRILS:
        chain(n + '_', 'head', on_head(tendril(n)))
    for n, az in COAT.items():
        chain(n + '_', 'hips', [skirt(az, z) for z in COAT_Z])
    for n, p in SASH.items():
        chain(n, 'hips', p)
    for n in TENT:
        chain(n + '_', 'hips', tentacle(n))
    for s, m in SIDES:
        P = lambda n, par, h, t: b.append((n + s, par if par in ('hips', 'chest', 'head') else par + s, h * m, t * m))
        P('eye', 'head', on_head(EYE), on_head(EYE + FWD * 0.03))
        P('lid', 'head', on_head(EYE), on_head(EYE + A(0, 0, 0.03)))
        P('shoulder', 'chest', A(0.050, 0.012, 0.788), SHOULDER)
        P('epaulet', 'shoulder', EPAULET, EPAULET + A(0.04, 0, 0))
        P('upperarm', 'shoulder', SHOULDER, ELBOW)
        P('lowerarm', 'upperarm', ELBOW, WRIST)
        P('cuff', 'lowerarm', ELBOW + ARM * 0.030, WRIST)
        P('hand', 'lowerarm', WRIST, WRIST + ARM * 0.06)
        P('handslot', 'hand', GRIP, GRIP + ARM * 0.05)
        for i in range(1, len(LOBE) - 1):
            P(f'lobe{i}', 'hand' if i == 1 else f'lobe{i - 1}', LOBE[i], LOBE[i + 1])
        for i in range(1, len(THUMB) - 1):
            P(f'thumb{i}', 'hand' if i == 1 else f'thumb{i - 1}', THUMB[i], THUMB[i + 1])
        P('upperleg', 'hips', HIP, KNEE)
        P('lowerleg', 'upperleg', KNEE, ANKLE)
        P('foot', 'lowerleg', ANKLE, BALL)
        P('toes', 'foot', BALL, TOE)
    return b
