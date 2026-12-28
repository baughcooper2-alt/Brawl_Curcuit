"""Kaiser's gear, as small GLBs in models/props:  python3 props.py  (kit/propkit.py)"""
import os
import sys

import numpy as np

sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), '../kit'))
from propkit import GUN, O, STEEL, box, rot, tube, write  # noqa: E402

BLACK, OLIVE, TAN, RED, GREEN, ORANGE = '1b1d20', '4d5a34', '9b8a5c', 'ff3b30', '52ff6a', 'e07a24'


write('kaiser_baton', [
    ('grip', BLACK, tube([(-0.075, 0.0125), (-0.070, 0.0155), (0.060, 0.0145), (0.066, 0.012)]), O),
    ('collar', GUN, tube([(0.060, 0.0165), (0.074, 0.0165)]), O),
    ('stage1', STEEL, tube([(0.070, 0.0110), (0.190, 0.0110)]), O), ('ring', GUN, tube([(0.186, 0.0125), (0.196, 0.0125)]), O),
    ('stage2', STEEL, tube([(0.190, 0.0085), (0.345, 0.0080)]), O), ('tip', GUN, tube([(0.338, 0.006), (0.346, 0.0135), (0.362, 0.0135), (0.370, 0.006)]), O)])
FB = [('body', GUN, tube([(-0.046, 0.020), (-0.042, 0.024), (0.030, 0.024), (0.034, 0.020)]), O), ('band', '4f86b8', tube([(-0.012, 0.0248), (0.008, 0.0248)]), O),
      ('cap', STEEL, tube([(0.034, 0.013), (0.050, 0.013), (0.054, 0.009)]), O), ('lever', STEEL, box((0.020, 0.022, 0), (0.005, 0.066, 0.012)), O)]
write('kaiser_flashbang', FB)
write('kaiser_charge', [
    ('block', OLIVE, box((0, 0, 0), (0.090, 0.024, 0.064)), O), ('strap1', BLACK, box((-0.026, 0, 0), (0.010, 0.027, 0.067)), O), ('strap2', BLACK, box((0.026, 0, 0), (0.010, 0.027, 0.067)), O),
    ('pack', GUN, box((0, 0.018, 0), (0.030, 0.014, 0.036)), O), ('wire', ORANGE, tube([(-0.02, 0.003), (0.030, 0.003)], 0, (0, 0.017, 0.022)), O), ('glow_led', RED, box((0, 0.027, 0.006), (0.012, 0.006, 0.012)), O)])
write('kaiser_detonator', [('body', BLACK, tube([(-0.050, 0.013), (-0.046, 0.016), (0.046, 0.016), (0.050, 0.013)]), O), ('button', RED, tube([(0.050, 0.0085), (0.062, 0.0085)]), O), ('guard', GUN, box((0.017, 0.048, 0), (0.004, 0.034, 0.016)), O)])


def prongs(axis, at):
    out = []
    for k in range(3):
        for q, (l, y, d) in enumerate(((0.050, 0.020, 38), (0.030, 0.044, -30))):
            m = box((0, 0, 0), [(0.007, l, 0.007), (l, 0.007, 0.007)][axis == 0])
            m = rot(m, 2, d if axis else -d)
            off = np.array([y, 0.012 - q * 0.030, 0]) if axis else np.array([0.012 - q * 0.030, y, 0])
            m = rot((m[0] + off, m[1]), axis, 120 * k)
            out.append((f'prong{k}{q}', STEEL, m, at))
    return out


write('kaiser_launcher', [('barrel', GUN, tube([(-0.05, 0.020), (0.110, 0.020), (0.114, 0.024), (0.135, 0.024)]), O), ('drum', OLIVE, tube([(-0.024, 0.032), (0.024, 0.032)], 2, (0, 0.052, 0)), O), ('band', BLACK, tube([(0.086, 0.0225), (0.100, 0.0225)]), O)])
write('kaiser_hook', [('shaft', GUN, tube([(-0.050, 0.010), (0.036, 0.010), (0.056, 0.003)], 0), O)] + prongs(0, O))
D = [('hull', GUN, box((0, 0, 0), (0.130, 0.034, 0.090)), O), ('deck', OLIVE, box((0, 0.020, 0), (0.096, 0.012, 0.068)), O), ('battery', BLACK, box((-0.012, 0.030, 0), (0.054, 0.014, 0.040)), O),
     ('gimbal', BLACK, box((0.050, -0.024, 0), (0.030, 0.022, 0.034)), O), ('glow_eye', GREEN, tube([(0, 0.0115), (0.008, 0.0105)], 0, (0.065, -0.024, 0)), O), ('glow_tail', RED, box((-0.067, 0.004, 0), (0.006, 0.008, 0.020)), O)]
for i, (sx, sz) in enumerate(((1, 1), (1, -1), (-1, 1), (-1, -1))):
    hub = np.array([0.130 * sx, 0.014, 0.110 * sz])
    a = box((0, 0, 0), (0.115, 0.012, 0.014))
    a = rot(a, 1, -np.degrees(np.arctan2(0.075 * sz, 0.080 * sx)))
    D += [(f'arm{i}', GUN, (a[0] + hub * (0.72, 0, 0.72) + (0, 0.006, 0), a[1]), O), (f'motor{i}', BLACK, tube([(-0.012, 0.013), (0.014, 0.012)]), hub),
          (f'rotor{i}', STEEL, box((0, 0.018, 0), (0.135, 0.003, 0.012)), hub), (f'leg{i}', BLACK, box((0.050 * sx, -0.034, 0.040 * sz), (0.008, 0.040, 0.008)), O)]
write('kaiser_drone', D)
gun = [('mount', BLACK, box((0.010, -0.026, 0), (0.040, 0.020, 0.024)), O), ('barrel', STEEL, tube([(0, 0.0075), (0.090, 0.0075)], 0, (0.020, -0.034, 0)), O), ('glow_muzzle', GREEN, tube([(0, 0.0085), (0.010, 0.0085)], 0, (0.110, -0.034, 0)), O)]
write('kaiser_drone_armed', [p for p in D if p[0] not in ('gimbal', 'glow_eye')] + [('glow_eye', GREEN, box((0.066, 0.004, 0), (0.004, 0.010, 0.030)), O)] + gun)

# --- the house his Final Smash breaches (in his heights, not metres; breach.py lays it out) -------------------------------
# Written as the camera sees it: +x to the right, +z into the house, the front wall's face at z 0. (The game mirrors a model's
# x as it loads it, so `put` mirrors it here first.) Everything of one colour is one part: one draw each.
DW, DH, EAVE, TOP = 0.46, 1.72, 3.60, 2.20                                  # half the door's width, its height, the front wall's top, the hall's ceiling
XL, XS, XR, END = -0.95, 0.55, 1.45, 7.2                                    # the hall's left wall, the stairs' open side, their wall, the far end
WHITE, SEAM, TRIM, DECK, DECK2, GAP = 'f3efe2', 'b9b7ae', 'fbf8ec', '96714b', '866340', '3a2a1c'
WALL, WAINS, FLOOR, FLOOR2, RUG, RUGB, SHADE, WOOD, NAVY, GLASS = 'aca089', 'd8cfb6', '6f4c30', '644429', '6b2c2c', 'a88a5a', '0d0f11', '5a3b24', '2c3d52', '27333b'
LEAF, LEAF2, CLAY = '4b6b38', '5d8145', '9c5a3c'


def build(name, pieces):
    """pieces: [(colour, mesh as seen)]; mirrored, and merged by colour."""
    by = {}
    for c, (p, n) in pieces:
        by.setdefault(c, []).append((p, n))
    parts = []
    for c, ms in by.items():
        p, n = (np.concatenate([m[i] for m in ms]) * (-1, 1, 1) for i in (0, 1))
        p, n = (a.reshape(-1, 3, 3)[:, ::-1].reshape(-1, 3) for a in (p, n))    # (mirrored: the triangles wound the other way)
        parts.append((c if c.startswith('glow_') else f'part_{c}', c[-6:], (p, n), O))
    write(name, parts)


put = lambda c, x0, x1, y0, y1, z0, z1: (c, box(((x0 + x1) / 2, (y0 + y1) / 2, (z0 + z1) / 2), (x1 - x0, y1 - y0, z1 - z0)))
turned = lambda piece, axis, deg, about: (piece[0], rot(piece[1], axis, deg, about))
h = []
# the porch: an open deck in the sun, boards across, a dark gap between each; rails down its sides
for i, z in enumerate(np.arange(-4.6, 0, 0.165)):
    h.append(put((DECK, DECK2, DECK)[i % 3], -2.6, 2.6, -0.04, 0, z, min(0, z + 0.152)))
h += [put(GAP, -2.6, 2.6, -0.12, -0.045, -4.6, 0)]
for sx in (-2.55, 2.55):
    h += [put(TRIM, sx - 0.07, sx + 0.07, 0, 0.98, z - 0.07, z + 0.07) for z in (-4.4, -2.2, -0.12)]
    h += [put(TRIM, sx - 0.045, sx + 0.045, y, y + 0.05, -4.4, -0.1) for y in (0.10, 0.80)]
    h += [put(TRIM, sx - 0.018, sx + 0.018, 0.14, 0.80, z, z + 0.036) for z in np.arange(-4.2, -0.2, 0.17)]
# the front wall: white lap siding, each board leaning out over the one below
wall = [(-3.2, -DW - 0.13), (DW + 0.13, 3.2)]
for k, y in enumerate(np.arange(0.02, EAVE, 0.165)):
    for x0, x1 in wall + ([(-DW - 0.13, DW + 0.13)] if y > DH + 0.12 else []):
        h += [turned(put(WHITE, x0, x1, y, min(EAVE, y + 0.17), -0.028, 0.0), 0, 6.5, (0, y + 0.17, 0)), put(SEAM, x0, x1, y - 0.012, y + 0.004, -0.030, 0.01)]
h += [put(WHITE, x0, x1, 0, EAVE, 0, 0.10) for x0, x1 in wall] + [put(WHITE, -DW - 0.13, DW + 0.13, DH + 0.02, EAVE, 0, 0.10)]
# the door's frame and its sill
h += [put(TRIM, s * (DW + 0.075) - 0.075, s * (DW + 0.075) + 0.075, 0, DH + 0.10, -0.085, 0.14) for s in (-1, 1)]
h += [put(TRIM, -DW - 0.20, DW + 0.20, DH, DH + 0.15, -0.10, 0.14), put(TRIM, -DW - 0.24, DW + 0.24, DH + 0.15, DH + 0.19, -0.13, 0.02), put('6d6f70', -DW, DW, 0, 0.018, -0.07, 0.14)]
# a window each side, shutters on them; the lamp, the bell, a mat, a parcel, two pots
for s in (-1, 1):
    x = 1.62 * s
    h += [put(TRIM, x - 0.46, x + 0.46, 0.66, 1.76, -0.085, 0), put(GLASS, x - 0.38, x + 0.38, 0.75, 1.68, -0.092, -0.08), put('b9b3a5', x - 0.38, x - 0.20, 0.75, 1.68, -0.094, -0.09), put('b9b3a5', x + 0.20, x + 0.38, 0.75, 1.68, -0.094, -0.09),
          put(TRIM, x - 0.40, x + 0.40, 1.19, 1.24, -0.105, -0.08), put(TRIM, x - 0.02, x + 0.02, 0.72, 1.70, -0.105, -0.08), put(TRIM, x - 0.52, x + 0.52, 0.60, 0.67, -0.13, 0)]
    for q in (-1, 1):
        sx = x + 0.60 * q
        h.append(put(NAVY, sx - 0.12, sx + 0.12, 0.66, 1.76, -0.075, 0))
        h += [put('24334a', sx - 0.095, sx + 0.095, y, y + 0.03, -0.085, -0.07) for y in np.arange(0.72, 1.70, 0.065)]
h += [put(GUN, 0.72, 0.84, 1.30, 1.36, -0.12, -0.02), put(GUN, 0.73, 0.83, 1.55, 1.59, -0.17, -0.06), put('glow_ffe2a8', 0.75, 0.81, 1.37, 1.54, -0.145, -0.085), put(GUN, 0.77, 0.79, 1.34, 1.57, -0.075, -0.05),
      put(GUN, 0.635, 0.675, 0.92, 1.03, -0.06, -0.02), put('glow_8fc7ff', 0.647, 0.663, 0.945, 0.961, -0.064, -0.058),
      put('4a4034', -0.42, 0.42, 0, 0.016, -0.62, -0.13), put('5e5243', -0.37, 0.37, 0.004, 0.019, -0.57, -0.18), put('a97f50', 0.98, 1.30, 0, 0.22, -0.48, -0.20), put('c8b48c', 1.10, 1.17, 0.003, 0.224, -0.484, -0.196)]
rg = np.random.default_rng(5)
for x, z in ((-2.25, -0.42), (0.80, -0.36)):
    r = 1.0 if x < 0 else 0.82
    h.append((CLAY, tube([(0, 0.10 * r), (0.19 * r, 0.135 * r), (0.19 * r, 0.15 * r), (0.23 * r, 0.15 * r)], 1, (x, 0, z))))
    for i in range(26):
        a, u, l = rg.uniform(0, 360), rg.uniform(12, 62), rg.uniform(0.22, 0.42) * r
        m = rot(rot(box((0, l / 2, 0), (0.045, l, 0.010)), 0, u), 1, a)
        h.append(((LEAF, LEAF2)[i % 2], (m[0] + (x, 0.20 * r, z), m[1])))
# --- inside: a long hall, boards running down it, a runner; white panelling below a rail, plain paint over it
for i, x in enumerate(np.arange(XL, XR, 0.12)):
    h.append(put((FLOOR, FLOOR2, FLOOR)[i % 3], x, min(XR, x + 0.116), -0.06, 0.0, 0.10, END))
h += [put(GAP, XL, XR, -0.08, -0.03, 0.10, END), put(RUGB, -0.56, 0.24, 0, 0.012, 0.75, 6.4), put(RUG, -0.51, 0.19, 0.002, 0.016, 0.80, 6.35)]
h += [put(RUGB, -0.36, 0.04, 0.004, 0.0175, z, z + 0.05) for z in np.arange(1.2, 6.2, 0.55)]
h += [put('8d8b84', XL, XS, TOP, TOP + 0.05, 0.10, END), put('8d8b84', XS, XR, TOP, TOP + 0.05, 0.10, 2.5)]


def panelled(x, z0, z1, s):                                                 # s: which way the wall faces
    a, b = sorted((x, x - 0.08 * s))
    out = [put(WALL, a, b, 0, TOP, z0, z1)]
    q = lambda c, d, y0, y1, u, v: put(c, min(x, x + d * s), max(x, x + d * s), y0, y1, u, v)
    out += [q(WAINS, 0.012, 0, 0.72, z0, z1), q(TRIM, 0.030, 0, 0.13, z0, z1), q(TRIM, 0.034, 0.72, 0.77, z0, z1), q(TRIM, 0.045, TOP - 0.08, TOP, z0, z1)]
    n = max(1, round((z1 - z0) / 0.62))
    for i in range(n):
        u, v = z0 + (z1 - z0) * (i + 0.12) / n, z0 + (z1 - z0) * (i + 0.88) / n
        out += [q('c4bba3', 0.016, 0.20, 0.65, u, v), q(WAINS, 0.019, 0.225, 0.625, u + 0.025, v - 0.025)]
    return out


h += panelled(XL, 0.10, 3.05, 1) + panelled(XL, 3.75, END, 1) + panelled(XR, 0.10, 2.2, -1) + panelled(XS, 4.42, END, -1)
h += [put(WALL, XL - 0.08, XL, 1.62, TOP, 3.05, 3.75), put(SHADE, XL - 0.5, XL - 0.42, 0, 1.7, 2.9, 3.9), put(SHADE, XL - 0.5, XL, -0.02, 0.0, 3.05, 3.75)]    # (a dark room off the hall)
h += [put(TRIM, XL, XL + 0.035, 0, 1.66, z, z + 0.08) for z in (2.97, 3.75)] + [put(TRIM, XL, XL + 0.035, 1.62, 1.72, 2.95, 3.85)]
# the front wall seen from inside, and the far end: a back door with the daylight in its panes
h += [put(WALL, XL, -DW, 0, TOP, 0.10, 0.14), put(WALL, DW, XR, 0, TOP, 0.10, 0.14)]
h += [put(WALL, XL, XS, 0, TOP, END, END + 0.08), put(TRIM, -0.62, 0.22, 0, 1.76, END - 0.04, END), put('b9b8b1', -0.54, 0.14, 0, 1.68, END - 0.06, END - 0.03)]
h += [put('glow_cfe0e6', x, x + 0.26, y, y + 0.36, END - 0.075, END - 0.06) for x in (-0.48, -0.18) for y in (0.82, 1.22)]
# --- the stairs up the right side: white risers, wooden treads, a rail; what they climb to is only dark
N, Z0, RUN, RISE = 12, 1.55, 0.235, 0.165
for i in range(N):
    y, z = RISE * (i + 1), Z0 + RUN * i
    h += [put(TRIM if i % 2 else 'e6e7e4', XS, XR, 0 if i < 1 else y - RISE - 0.02, y - 0.03, z, z + RUN + 0.02), put(WOOD, XS - 0.03, XR, y - 0.03, y, z - 0.03, z + RUN + 0.01), put(WAINS, XS, XS + 0.05, 0, y - 0.03, z, z + RUN)]
    h += [put(TRIM, XS + 0.005, XS + 0.03, y, y + 0.62 + RISE * d, z + RUN * d, z + RUN * d + 0.026) for d in (0.2, 0.7)]
ln, sl = np.hypot(RUN * N, RISE * N), np.degrees(np.arctan2(RISE, RUN))
h += [(WOOD, tuple(a + (b if i == 0 else 0) for i, (a, b) in enumerate(zip(rot(box((0, 0, ln / 2), (0.065, 0.055, ln)), 0, -sl), ((XS + 0.018, RISE + 0.62, Z0), 0)))))]
h += [put(TRIM, XS - 0.035, XS + 0.065, 0, 0.92, Z0 - 0.10, Z0), put(WOOD, XS - 0.05, XS + 0.08, 0.92, 0.96, Z0 - 0.115, Z0 + 0.015)]
h += [put(WALL, XR, XR + 0.08, 0, TOP, 2.2, 4.5), put(SHADE, XR, XR + 0.08, TOP, 3.8, 2.4, 4.6), put(SHADE, XS - 0.05, XS, TOP + 0.05, 3.8, 2.5, 4.6), put(SHADE, XS, XR, TOP + 0.05, 3.8, 2.42, 2.5),
      put(SHADE, XS, XR, 1.96, 3.8, Z0 + RUN * N, Z0 + RUN * N + 0.08), put(SHADE, XS - 0.05, XR, 3.8, 3.86, 2.4, 4.6), put(WALL, XS, XR, 0, 1.96, Z0 + RUN * N, Z0 + RUN * N + 0.08)]
# a narrow table with a lamp, and pictures down the wall
h += [put(WOOD, XL, XL + 0.27, 0.66, 0.70, 1.55, 2.45)] + [put(WOOD, x, x + 0.03, 0, 0.66, z, z + 0.03) for x in (XL + 0.03, XL + 0.22) for z in (1.58, 2.39)]
h += [(NAVY, tube([(0, 0.05), (0.05, 0.065), (0.13, 0.05), (0.17, 0.02), (0.20, 0.018)], 1, (XL + 0.14, 0.70, 2.12))), ('glow_ffd694', tube([(0.19, 0.105), (0.35, 0.070)], 1, (XL + 0.14, 0.70, 2.12))), (CLAY, tube([(0, 0.05), (0.03, 0.075), (0.045, 0.08)], 1, (XL + 0.14, 0.70, 1.76)))]
for z, y, a, b, c in ((1.80, 1.26, 0.20, 0.26, '7f8f93'), (2.45, 1.32, 0.16, 0.20, 'b08d62'), (4.35, 1.28, 0.22, 0.17, '6f8462'), (5.10, 1.30, 0.15, 0.21, '94705c')):
    h += [put(WOOD, XL, XL + 0.025, y - b, y + b, z - a, z + a), put(TRIM, XL, XL + 0.029, y - b + 0.03, y + b - 0.03, z - a + 0.03, z + a - 0.03), put(c, XL, XL + 0.032, y - b + 0.08, y + b - 0.08, z - a + 0.08, z + a - 0.08)]
build('kaiser_house', h)

# the front door: hung on its left edge (x 0), six panels and a row of lights over them, its lock on the right
RED2, L = '6e2424', 2 * DW
d = [put('7c2a2a', 0.004, L - 0.004, 0.02, DH - 0.004, -0.032, 0.032)]
for z in (-1, 1):
    f = lambda c, x0, x1, y0, y1, t: put(c, x0, x1, y0, y1, min(0, z * t), max(0, z * t))
    d += [f(RED2, x, x + 0.33, y0, y1, 0.036) for x in (0.10, 0.49) for y0, y1 in ((0.14, 0.62), (0.76, 1.24))] + [f('8a3232', x + 0.05, x + 0.28, y0 + 0.05, y1 - 0.05, 0.042) for x in (0.10, 0.49) for y0, y1 in ((0.14, 0.62), (0.76, 1.24))]
    d += [f(GLASS, x, x + 0.215, 1.36, 1.58, 0.036) for x in (0.10, 0.3525, 0.605)]
    d += [f('b08a43', L - 0.115, L - 0.045, 0.80, 0.98, 0.040), ('c9a457', tube([(0.036, 0.018), (0.065, 0.018), (0.075, 0.036), (0.105, 0.036), (0.115, 0.020)] if z > 0 else [(-0.115, 0.020), (-0.105, 0.036), (-0.075, 0.036), (-0.065, 0.018), (-0.036, 0.018)], 2, (L - 0.08, 0.85, 0))),
          ('c9a457', tube([(0.036, 0.024), (0.050, 0.024)] if z > 0 else [(-0.050, 0.024), (-0.036, 0.024)], 2, (L - 0.08, 0.935, 0)))]
build('kaiser_door', d)

# --- what his handler's camera sees of the handler: a pistol from behind and above (no hands: the frame cuts it off), and his boot ---
S1, S2 = '403637', '2c2526'
p = [put(S1, -0.0135, 0.0135, 0, 0.020, -0.095, 0.105), put('4d4243', -0.0095, 0.0095, 0.020, 0.0245, -0.095, 0.105), put(S2, -0.0125, 0.0125, -0.022, 0, -0.080, 0.095), put(BLACK, -0.0145, 0.0145, -0.090, -0.012, -0.090, -0.040),
     put(BLACK, -0.0140, -0.0050, 0.0235, 0.0330, -0.090, -0.080), put(BLACK, 0.0050, 0.0140, 0.0235, 0.0330, -0.090, -0.080), put(BLACK, -0.0028, 0.0028, 0.0235, 0.0320, 0.088, 0.097),
     put('16181b', 0.0040, 0.0140, 0.006, 0.0250, -0.010, 0.032), ('16181b', tube([(0.1045, 0.0065), (0.1065, 0.0065)], 2, (0, 0.010, 0))),
     put(S2, -0.0120, 0.0120, -0.050, -0.024, 0.030, 0.088), ('16181b', tube([(0.086, 0.012), (0.100, 0.0135)], 2, (0, -0.037, 0))), ('glow_dfefff', tube([(0.0995, 0.0105), (0.1015, 0.0105)], 2, (0, -0.037, 0)))]
p += [put('glow_c8ffd8', x - 0.0016, x + 0.0016, 0.0275, 0.0307, z - 0.0008, z) for x, z in ((-0.0095, -0.0900), (0.0095, -0.0900), (0, 0.0880))]
p += [put(BLACK, s * 0.0137 - 0.0006, s * 0.0137 + 0.0006, 0.002, 0.018, z, z + 0.0025) for s in (-1, 1) for z in np.arange(-0.088, -0.050, 0.0055)]
build('kaiser_pistol', p)
# (the leg as it is mid-kick: the sole at +z, the shin running back to the knee, the toe up)
TROUSER, TROUSER2, BOOTC, SOLE = '2c2c30', '222226', '1d1b19', '100f0e'
sq = lambda c, m, x=1.0, y=1.0: (c, (m[0] * (x, y, 1), m[1]))
b = [sq(TROUSER, tube([(-0.95, 0.125), (-0.62, 0.105), (-0.50, 0.100), (-0.30, 0.088), (-0.17, 0.082), (-0.155, 0.075)], 2, n=20)), sq(TROUSER2, tube([(-0.585, 0.110), (-0.55, 0.114), (-0.46, 0.110), (-0.44, 0.100)], 2, n=20)),
     sq(BOOTC, tube([(-0.24, 0.066), (-0.225, 0.072), (-0.06, 0.066), (0.03, 0.062), (0.05, 0.05)], 2, n=20)), sq(TROUSER2, tube([(-0.185, 0.086), (-0.165, 0.088), (-0.155, 0.080)], 2, n=20)),
     (BOOTC, tube([(-0.075, 0.045), (-0.06, 0.060), (0.10, 0.060), (0.175, 0.052), (0.205, 0.030)], 1, (0, 0, 0.018), n=20)), put(SOLE, -0.062, 0.062, -0.085, 0.195, 0.066, 0.092), put(SOLE, -0.066, 0.066, -0.088, -0.02, 0.060, 0.104)]
b += [put(SOLE, -0.060, 0.060, y, y + 0.018, 0.090, 0.102) for y in np.arange(0.0, 0.19, 0.036)] + [put('3a3d40', -0.034, 0.034, 0.062 + 0.0 * i, 0.070, z, z + 0.008) for i, z in enumerate(np.arange(-0.20, -0.02, 0.028))]
build('kaiser_boot', b)
