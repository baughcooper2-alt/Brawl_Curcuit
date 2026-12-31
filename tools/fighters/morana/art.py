"""Morana's pictures for the menus and her portrait: see ../kit/art.py.
  blender -b --python art.py -- <glb> <work dir>     the poses, cut out
  python art.py <work dir>                           cropped and sized into ui/kit"""
import os
import sys

sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), '../kit'))
import art  # noqa: E402

SHOTS = {
    'full': ('Morana_Idle', 0, (-0.45, -1, 0.05), 0, 1.75, (0, 0.02, 0.56)),
    'vs': ('Morana_BarrelCheck', 10, (-0.95, -0.85, 0.05), 4, 1.95, (0, -0.12, 0.54)),
    'victory': ('Morana_BadAir', 40, (-0.35, -1, 0.04), 0, 1.75, (0, -0.02, 0.56)),
    'defeat': ('Morana_ShieldBreak', 40, (-0.45, -1, 0.08), 0, 1.75, (0, -0.02, 0.50)),
    'head': ('Morana_Idle', 0, (-0.50, -1, 0.04), 0, 0.76, None),
}
if __name__ == '__main__':
    art.main('morana', 'Morana', SHOTS, (0.95, 0.80, 0.10), aim=(0, -0.03, 0.115), rims=((1.0, 0.90, 0.45), (1.0, 0.72, 0.30)))
