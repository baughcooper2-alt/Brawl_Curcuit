"""Kroakus's clips so far: his stance and his run. His moves wait for the owner's moveset. What each is meant to say:
docs/kroakus-motion.md. How a key pose reads: kit/motion.py."""
import numpy as np

from anatomy import *
from motion import STYLES, base, clip, key
from poser import FOOT, M, in_chest, pose, step, toe_bend

TAU = 2 * np.pi
sin = np.sin
STYLES.update({                 # fingers point, palm faces, elbow sticks out, curl
    'ward': ((-0.10, -0.60, 0.80), (0.10, -0.86, -0.50), (0.9, 0.35, -0.55), 0.10),       # an open hand held up in front: "come, then"
    'draw': ((-0.35, -0.70, -0.62), (-0.88, 0.05, 0.45), (1, 0.75, 0.20), 0.30),          # hovering over a knife's grip
})
C = {}
B = base()
# --- the stance: a frog's deep, wide seat, back straight; one hand up and open, the other over his knife ----------------------------
G = key(B, hip=(0.006, 0.030, -0.092), lean=(10, 16, 0), sp=(2, 4, 0), ch=(-2, 6, 0), nk=(-4, -8, 0), hd=(3, -8, 3),
        L=('draw', (0.232, -0.135, 0.572)), R=('ward', (0.205, -0.262, 0.675)),
        la=(0.226, 0.055, 0.072), lf=(0, 30, 0), lk=(1, -1.1, 0), ra=(0.214, -0.062, 0.072), rf=(0, 16, 0), rk=(0.95, -1.4, 0))


def still(f, k):
    """Hardly moving: he sinks and rises with one slow breath, his weight always over the same spot; only his fingers are restless."""
    u = TAU * f / 132
    s = sin(u)
    k['hip'] = k['hip'] + A(0.006 * sin(u - 0.6), 0, 0.0085 * s)
    k['ch'] = k['ch'] + A(-2.4 * sin(u - 0.35), 1.2 * sin(u - 0.8), 0)
    k['hd'] = k['hd'] + A(1.8 * sin(u - 0.9), 0, 1.6 * sin(u - 1.2))
    k['Rat'] = k['Rat'] + A(0.004 * sin(u - 1.2), 0.010 * sin(u - 0.9), 0.013 * sin(u - 0.7))
    k['Lat'] = k['Lat'] + A(0.005 * sin(u - 1.0), 0, 0.008 * sin(u - 0.9))
    k['Lc'] = k['Lc'] + 0.20 * max(0, sin(u * 2 + 0.6)) ** 4                                # (the hand by the knife opens and closes)


def run(t):
    """Low and level, chest far forward and arms thrown out behind him; each push is a frog's: both joints snap straight, then he floats."""
    p = pose()
    c = 2 * np.pi * t
    for s, m, o in (('.l', 1, 0.0), ('.r', -1, 0.5)):
        y, z, pt = step(FOOT, t + o, 0.26, 0.350, -10, 56, 0.120, hold=0.10, swing_pitch=70, carry=0.55)
        p['ankle' + s] = A(0.120 * m, ANKLE[1] - y, z)
        p['foot' + s] = A(pt, 8 * m, 0)
        p['toes' + s] = toe_bend(pt, t + o, 0.26)
        p['knee' + s] = A(0.42 * m, -1, 0)
    dip = np.cos(2 * c - 1.65)                                                                  # lowest just after a foot lands
    side = np.sin(c + 0.2)
    p['hips'] = A(0.010 * side, -0.010, -0.066 - 0.020 * dip)
    p['hips_r'] = A(33 + 2.0 * dip, -11 * np.cos(c), 3.0 * side)
    p['spine'] = A(9 + 1.5 * np.cos(2 * c - 2.2), 7 * np.cos(c), -2 * side)
    p['chest'] = A(7 + 2.5 * np.cos(2 * c - 2.6), 11 * np.cos(c - 0.2), 0)
    p['neck'] = A(-16, 0, 0)
    p['head'] = A(-2 + 2.5 * np.cos(2 * c - 2.9), -3 * np.cos(c), 2 * side)
    for s, m, o in (('.l', 1, 0.0), ('.r', -1, 0.5)):
        w = np.cos(c + TAU * o - 0.5)
        mm = M[s]
        p['hand' + s] = in_chest(p, A(0.245 + 0.012 * np.cos(2 * c - 2.4), 0.215 + 0.030 * w, 0.520 + 0.018 * np.cos(2 * c - 2.8)) * mm)
        for q, v in (('fingers', A(0.12, 0.62, -0.78 + 0.12 * np.cos(2 * c - 3.2))), ('palm', A(-0.92, 0.10, 0.25)), ('elbow', A(0.75, 0.25, 0.60))):
            p[q + s] = in_chest(p, v * mm, True)
        p['curl' + s] = 0.18 + 0.08 * np.cos(2 * c - 3.0)
    return p


C['Kroakus_Idle'] = clip(132, [(0, G)], loop=True, live=still)
C['Kroakus_Run'] = (0.50, 0.350 / 0.26, True, run)
CLIP_OF = {}                                                                              # (move: (clip, share of it at the hit))
