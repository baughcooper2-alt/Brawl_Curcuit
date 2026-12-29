"""Kurenai's pictures for the menus and her portrait: see kit/art.py.
  blender -b --python art.py -- <glb> <work dir>     the poses, cut out
  python art.py <work dir>                           cropped and sized into ui/kit"""
import os
import sys

sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), '../kit'))
import art  # noqa: E402

SHOTS = {
    'full': ('Kurenai_Idle', 0, (-0.40, -1, 0.05), 0, 1.75, (0, -0.02, 0.60)),
    'vs': ('Kurenai_ForwardTilt', 7, (-0.9, -0.9, 0.05), 4, 1.9, (0, -0.12, 0.58)),
    'victory': ('Kurenai_VictoryPetalHold', 20, (-0.35, -1, 0.04), 0, 1.75, (0, -0.02, 0.60)),
    'defeat': ('Kurenai_Defeat', 24, (-0.45, -1, 0.08), 0, 1.75, (0, -0.02, 0.55)),
    'head': ('Kurenai_Idle', 0, (-0.42, -1, 0.05), 0, 0.72, None),
}
if __name__ == '__main__':
    art.main('kurenai', 'Kurenai', SHOTS, (0.95, 0.12, 0.20), aim=(0, -0.02, 0.10), rims=((1.0, 0.55, 0.55), (1.0, 0.92, 0.90)))
