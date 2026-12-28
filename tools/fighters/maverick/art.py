"""Maverick's pictures for the menus and his portrait: see kit/art.py.
  blender -b --python art.py -- <glb> <work dir>     the poses, cut out
  python art.py <work dir>                           cropped and sized into ui/kit"""
import os
import sys

sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), '../kit'))
import art  # noqa: E402

SHOTS = {
    'full': ('Maverick_Idle', 0, (-0.40, -1, 0.05), 0, 1.2, (0, -0.02, 0.54)),
    'vs': ('Maverick_BombToss', 14, (-0.9, -0.9, 0.05), 4, 1.35, (0, -0.10, 0.50)),
    'victory': ('Maverick_Salute', 40, (-0.35, -1, 0.04), 0, 1.3, (0, -0.02, 0.52)),
    'defeat': ('Maverick_Dizzy', 20, (-0.45, -1, 0.08), 0, 1.3, (0, -0.02, 0.52)),
    'head': ('Maverick_Idle', 0, (-0.60, -1, 0.05), 0, 0.60, None),
}
if __name__ == '__main__':
    art.main('maverick', 'Maverick', SHOTS, (0.55, 0.75, 1.0), aim=(0, -0.08, 0.05), rims=((0.75, 0.88, 1.0), (1.0, 0.85, 0.65)))
