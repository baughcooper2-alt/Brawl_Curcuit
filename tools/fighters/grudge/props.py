"""Grudge's things, as small GLBs in models/props:  python3 props.py  (kit/propkit.py)"""
import os
import sys

import numpy as np

sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), '../kit'))
from propkit import O, box, rot, tube, write  # noqa: E402

WOOD, WOOD_LO, HONEY, HONEY_HI, GLASS, LID, PAPER, PINK, BLACK, WHITE = 'b8773c', '7e4c25', 'f0a01c', 'ffd257', 'd88416', 'c98a4a', 'efdcb4', 'ff3d96', '241a1c', 'fff2dc'
up = lambda m, y: (m[0] + (0, y, 0), m[1])

# the honey wand: a turned stick with a ridged head
GRIP = [('stick', WOOD, tube([(-0.050, 0.0050), (-0.046, 0.0075), (0.080, 0.0060), (0.095, 0.0075)]), O), ('knob', WOOD_LO, tube([(-0.062, 0.0055), (-0.057, 0.0095), (-0.050, 0.0095), (-0.046, 0.0055)]), O)]
HEAD = [(f'ridge{i}', WOOD if i % 2 else WOOD_LO, tube([(0.094 + i * 0.0095, r * 0.62), (0.0965 + i * 0.0095, r), (0.1005 + i * 0.0095, r), (0.103 + i * 0.0095, r * 0.62)]), O) for i, r in enumerate((0.0135, 0.0185, 0.0205, 0.0205, 0.0180, 0.0130))]
write('grudge_wand_dry', GRIP + HEAD)
BLOB = tube([(0.088, 0.004), (0.092, 0.014), (0.104, 0.0215), (0.122, 0.0250), (0.140, 0.0225), (0.152, 0.0150), (0.157, 0.004)], n=18)
drop = lambda x, z, l, r: rot(tube([(-l, 0.0015), (-l * 0.86, r), (-l * 0.62, r * 0.85), (0, r * 0.5)], 0, (x, 0.126, z), 10), 1, 0)
write('grudge_wand', GRIP + HEAD[:1] + [('honey', HONEY, BLOB, O), ('shine', HONEY_HI, box((0.017, 0.133, 0.014), (0.006, 0.016, 0.005)), O), ('drip1', HONEY, drop(-0.016, 0.004, 0.040, 0.0065), O), ('drip2', HONEY, drop(-0.012, -0.012, 0.024, 0.0050), O)])

# the jar off her belt: squat, amber, a paper label with her claw mark on it
R = 0.050
JAR = [('glass', GLASS, tube([(-0.052, R * 0.80), (-0.046, R * 0.98), (0.026, R), (0.040, R * 0.80)], n=22), O), ('neck', LID, tube([(0.036, R * 0.84), (0.040, R * 0.90), (0.052, R * 0.90), (0.056, R * 0.84)], n=22), O),
       ('fill', HONEY_HI, tube([(0.0565, R * 0.74), (0.0600, R * 0.60)], n=22), O), ('label', PAPER, tube([(-0.032, R * 1.012), (0.016, R * 1.012)], n=22), O), ('run', HONEY, box((0, 0.028, R * 0.99), (0.012, 0.044, 0.008)), O), ('run2', HONEY, box((0.020, 0.036, R * 0.90), (0.010, 0.026, 0.010)), O)]
JAR += [(f'claw{k}', PINK, rot(box((k * 0.011, -0.008, R * 1.02), (0.0045, 0.032, 0.004)), 2, -14, (0, -0.008, 0)), O) for k in (-1, 0, 1)]
write('grudge_jar', JAR)

# the hive: a straw skep, one dark door, honey running out of it
prof = [(-0.100, 0.052), (-0.080, 0.086), (-0.050, 0.108), (-0.018, 0.116), (0.014, 0.112), (0.046, 0.096), (0.074, 0.070), (0.098, 0.036)]
HIVE = [(f'coil{i}', (LID, WOOD)[i % 2], tube([(y - 0.016, r * 0.90), (y - 0.009, r), (y + 0.009, r), (y + 0.016, r * 0.90)], n=20), O) for i, (y, r) in enumerate(prof)]
HIVE += [('cap', WOOD_LO, tube([(0.108, 0.020), (0.124, 0.012), (0.140, 0.010)], n=12), O), ('door', BLACK, tube([(0, 0.026), (0.010, 0.026)], 2, (0, -0.040, 0.104), 16), O), ('run', HONEY, box((0.004, -0.082, 0.103), (0.018, 0.050, 0.012)), O)]
write('grudge_hive', HIVE)

# a bee stinger the size of a dart, honey-yellow at the root
write('grudge_stinger', [('sting', BLACK, tube([(0.000, 0.0065), (0.020, 0.0050), (0.062, 0.0006)], n=10), O), ('root', HONEY, tube([(-0.018, 0.0045), (-0.010, 0.0085), (0.002, 0.0070)], n=10), O)])

# one bee of the swarm (faces +X like every prop that flies; the game draws thirty and flaps their wings)
wing = lambda s: rot(box((0, 0, 0), (0.030, 0.002, 0.052)), 1, 18 * s)
write('grudge_bee', [('body', HONEY, tube([(-0.034, 0.004), (-0.024, 0.017), (0, 0.022), (0.020, 0.019), (0.030, 0.008)], 0, n=12), O), ('band1', BLACK, tube([(-0.018, 0.0215), (-0.009, 0.0225)], 0, n=12), O), ('band2', BLACK, tube([(0.003, 0.0230), (0.011, 0.0220)], 0, n=12), O),
                    ('head', BLACK, tube([(0.024, 0.008), (0.032, 0.0145), (0.041, 0.0125), (0.046, 0.004)], 0, n=12), O), ('sting', BLACK, tube([(-0.054, 0.0005), (-0.034, 0.005)], 0, n=8), O),
                    ('wingL', WHITE, wing(1), (0, 0.022, 0.030)), ('wingR', WHITE, wing(-1), (0, 0.022, -0.030))])
