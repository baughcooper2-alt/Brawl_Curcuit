"""Tuga's pictures for the menus (the versus screen, HOME, CUSTOMIZE, results, the select backdrop): see kit/art.py. His head portrait
is art.py's. (His id, and every file, is still `cairn`: Tuga is the name players see.)"""
import os
import sys

sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), '../kit'))
import art  # noqa: E402

SHOTS = {
    'full': ('Cairn_Idle', 0, (-0.40, -1, 0.07), 0, 1.9, (0, -0.05, 0.52)),
    'vs': ('Cairn_ForwardSmash', 27, (-0.9, -0.9, 0.05), 4, 2.4, (0, -0.10, 0.52)),
    'victory': ('Cairn_TauntKnuckles', 60, (-1, -0.30, 0.04), 0, 2.2, (0, -0.02, 0.60)),
    'defeat': ('Cairn_Dizzy', 20, (-0.45, -1, 0.08), 0, 1.9, (0, -0.02, 0.50)),
    'head': ('Cairn_Idle', 0, (-0.42, -1, 0.10), 0, 0.8, None),
}
if __name__ == '__main__':
    art.main('cairn', 'Tuga', SHOTS, (0.16, 0.86, 0.80), portrait=False, aim=(0, 0, 0.04), rims=((0.55, 0.90, 1.0), (0.5, 1.0, 0.95)))
