"""Koko's measures, read off his turnaround. Metres, z up, facing -y, his left is +x. His joints are the ones his clips were
made on (rest pose of models/duddud.glb)."""
import os
import sys

import numpy as np

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, os.path.join(HERE, '..', 'kit'))
from graft import Glb  # noqa: E402

NAME = 'Koko'
RIG = {'name': NAME, 'scale': 1.0}
A = lambda *a: np.array(a, float)
MIRROR = A(-1, 1, 1)
SRC = os.environ.get('KOKO_RIG') or os.path.join(HERE, '../../../BrawlCircuit/Assets/StreamingAssets/models/duddud.glb')
_T = np.array([[1, 0, 0, 0], [0, 0, -1, 0], [0, 1, 0, 0], [0, 0, 0, 1.0]])
REST = {n: _T @ m for n, m in Glb(SRC).joints().items()}
NAMES = list(REST)
J = {n: m[:3, 3] for n, m in REST.items()}
TAIL = [J['tail.%02d' % i] for i in range(1, 12)]
TAIL.append(TAIL[-1] + REST['tail.11'][:3, 1] * 0.050)
