"""Echo's measures, read off his turnaround. Metres, z up, facing -y, his left is +x. His joints are the ones his clips were
made on (rest pose of models/echo.glb)."""
import os
import sys

import numpy as np

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, os.path.join(HERE, '..', 'kit'))
from graft import Glb  # noqa: E402

NAME = 'Echo'
RIG = {'name': NAME, 'scale': 1.0}
A = lambda *a: np.array(a, float)
MIRROR = A(-1, 1, 1)
SRC = os.environ.get('ECHO_RIG') or os.path.join(HERE, '../../../BrawlCircuit/Assets/StreamingAssets/models/echo.glb')
_T = np.array([[1, 0, 0, 0], [0, 0, -1, 0], [0, 1, 0, 0], [0, 0, 0, 1.0]])
REST = {n: _T @ m for n, m in Glb(SRC).joints().items()}
NAMES = list(REST)
J = {n: m[:3, 3] for n, m in REST.items()}
SH, EL, WR, HA = (J[n + '.l'] for n in ('upperarm', 'lowerarm', 'wrist', 'hand'))
HIP, KNEE, ANK, TOE = (J[n + '.l'] for n in ('upperleg', 'lowerleg', 'foot', 'toes'))
