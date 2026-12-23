"""Echo's joints moved to his 2026-12-23 picture: a smaller head, ears close on it, wings that stand up off his shoulders.

    python reskeleton.py <echo.glb> <echo_rig.glb>"""
import os
import sys

sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', 'kit'))
from rerig import rerig  # noqa: E402

both = lambda n, x, y, z: {n + '.l': (x, y, z), n + '.r': (-x, y, z)}
rerig(sys.argv[1], sys.argv[2], move={**both('ear', .118, -.085, 1.330), **both('wingtip', .365, .160, .960), **both('wing', .105, .040, 1.000)})
