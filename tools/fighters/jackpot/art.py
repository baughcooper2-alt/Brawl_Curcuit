"""Jackpot's pictures for the menus and his portrait: see kit/art.py.
  blender -b --python art.py -- <glb> <work dir>     the poses, cut out
  python art.py <work dir>                           cropped and sized into ui/kit"""
import os
import sys

sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), '../kit'))
import art  # noqa: E402

SHOTS = {
    'full': ('Jackpot_Idle', 0, (-0.40, -1, 0.05), 0, 1.75, (0, -0.02, 0.54)),
    'vs': ('Jackpot_ForwardTilt_ChipKnuckles', 7, (-0.9, -0.9, 0.05), 4, 1.9, (0, -0.12, 0.54)),
    'victory': ('Jackpot_VictoryFan', 40, (-0.35, -1, 0.04), 0, 1.7, (0, -0.02, 0.56)),
    'defeat': ('Jackpot_DefeatHold', 20, (-0.45, -1, 0.08), 0, 1.75, (0, -0.02, 0.50)),
    'head': ('Jackpot_Idle', 0, (-0.42, -1, 0.05), 0, 0.72, None),
}
if __name__ == '__main__':
    art.main('jackpot', 'Jackpot', SHOTS, (1.0, 0.80, 0.24), aim=(0, -0.02, 0.10), rims=((1.0, 0.90, 0.60), (0.45, 1.0, 0.65)))
