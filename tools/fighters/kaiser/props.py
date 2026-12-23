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

# --- the kill house his Final Smash breaches (in his heights, not metres; breach.py lays it out) -------------------------
PLY, STUD, CONC, DARK, PAINT = '4f4230', '372c1d', '2c2e30', '17191b', '363c40'      # (the lights are out)
slab = lambda n, c, x0, x1, y0, y1, z0, z1: (n, c, box(((x0 + x1) / 2, (y0 + y1) / 2, (z0 + z1) / 2), (x1 - x0, y1 - y0, z1 - z0)), O)
W2, DW, DH, TOP, L0, RW, RL = 1.15, 0.62, 1.95, 2.55, -5.5, 2.9, 7.0       # corridor half width, door half width and height, ceiling, corridor start, room half width and length
house = [slab('floor', CONC, -RW, RW, -0.1, 0, L0, RL), slab('ceiling', DARK, -RW, RW, TOP, TOP + 0.1, L0, RL),
         slab('hallL', PAINT, -W2 - 0.1, -W2, 0, TOP, L0, 0), slab('hallR', PAINT, W2, W2 + 0.1, 0, TOP, L0, 0),
         slab('wallL', PAINT, -RW, -DW, 0, TOP, 0, 0.14), slab('wallR', PAINT, DW, RW, 0, TOP, 0, 0.14), slab('lintel', PAINT, -DW, DW, DH, TOP, 0, 0.14),
         slab('jambL', STUD, -DW - 0.07, -DW, 0, DH + 0.07, -0.04, 0.18), slab('jambR', STUD, DW, DW + 0.07, 0, DH + 0.07, -0.04, 0.18), slab('head', STUD, -DW - 0.07, DW + 0.07, DH, DH + 0.07, -0.04, 0.18),
         slab('sideL', PLY, -RW - 0.1, -RW, 0, TOP, 0, RL), slab('sideR', PLY, RW, RW + 0.1, 0, TOP, 0, RL), slab('back', PLY, -RW, RW, 0, TOP, RL, RL + 0.1),
         slab('lampbar', GUN, -0.5, 0.5, TOP - 0.07, TOP, 3.2, 3.5), slab('glow_lamp', 'c9d4d8', -0.45, 0.45, TOP - 0.085, TOP - 0.07, 3.25, 3.45)]
for i, z in enumerate(np.arange(0.9, RL, 1.0)):                             # bare studs along the plywood, and scuffed skirting in the hall
    house += [slab(f'studL{i}', STUD, -RW, -RW + 0.07, 0, TOP, z, z + 0.09), slab(f'studR{i}', STUD, RW - 0.07, RW, 0, TOP, z, z + 0.09)]
for i, x in enumerate((-2.1, -1.1, 0.0, 1.1, 2.1)):
    house.append(slab(f'studB{i}', STUD, x - 0.045, x + 0.045, 0, TOP, RL - 0.07, RL))
house += [slab('skirtL', DARK, -W2, -W2 + 0.03, 0, 0.16, L0, 0), slab('skirtR', DARK, W2 - 0.03, W2, 0, 0.16, L0, 0)]
for i, (x, z, a, b, c) in enumerate(((2.2, 5.6, 0.8, 0.8, 0.8), (2.35, 5.6, 0.5, 1.25, 0.5), (-2.3, 6.1, 0.9, 0.55, 0.9), (-2.4, 2.3, 0.6, 0.9, 0.6), (2.45, 2.0, 0.6, 0.45, 0.9))):
    house += [slab(f'crate{i}', PLY, x - a / 2, x + a / 2, 0, b, z - c / 2, z + c / 2), slab(f'band{i}', STUD, x - a / 2 - 0.02, x + a / 2 + 0.02, b * 0.42, b * 0.56, z - c / 2 - 0.02, z + c / 2 + 0.02)]
write('kaiser_killhouse', house)
# (hung on its left edge, its x mirrored as the game loads it: 0 to -1.24; the kick opens it, off its top hinge)
write('kaiser_door', [slab('leaf', '4a3421', -1.24, 0, 0.02, DH, -0.035, 0.035), slab('panel1', '3b2818', -1.08, -0.16, 1.08, 1.75, -0.05, 0.05), slab('panel2', '3b2818', -1.08, -0.16, 0.2, 0.9, -0.05, 0.05),
                      slab('plate', GUN, -1.22, -1.10, 0.86, 1.08, -0.045, 0.045), ('knob', STEEL, tube([(-0.11, 0.045), (-0.045, 0.045), (0.045, 0.045), (0.11, 0.045)], 2, (-1.16, 0.97, 0)), O)])
