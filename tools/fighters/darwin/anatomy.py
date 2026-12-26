"""Darwin's measures, read off his turnaround (docs: handoff/references). Metres, z up, facing -y, his left is +x.
His joints are the ones his clips were made on (rest pose of models/darwin.glb): the body is built round them."""
import os
import sys

import numpy as np

sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', 'kit'))
from graft import Glb  # noqa: E402

NAME = 'Darwin'
RIG = {'name': NAME, 'scale': 1.0}
A = lambda *a: np.array(a, float)
MIRROR = A(-1, 1, 1)
SRC = os.environ.get('DARWIN_RIG') or os.path.join(os.path.dirname(os.path.abspath(__file__)), '../../../BrawlCircuit/Assets/StreamingAssets/models/darwin.glb')
_T = np.array([[1, 0, 0, 0], [0, 0, -1, 0], [0, 1, 0, 0], [0, 0, 0, 1.0]])      # glTF axes to these
REST = {n: _T @ m for n, m in Glb(SRC).joints().items()}
NAMES = list(REST)
J = {n: m[:3, 3] for n, m in REST.items()}

COLLAR = A(0, -0.005, 0.722)
COLLAR_R = A(0.137, 0.146, 0.021)
BRAIN = A(0, 0.004, 0.788)
BRAIN_R = A(0.108, 0.113, 0.080)
FIST = 50, 59          # how far his clips close the fingers' two joints: the hands are sculpted closed, then opened to the rest pose
