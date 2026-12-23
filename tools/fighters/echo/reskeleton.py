"""Echo's joints moved to his short 2026-12-23 picture (handoff/echo-2026-12-23): two thirds of him is head and ears. Hips, legs and
trunk are about half as tall as they were, his arms four fifths as long, his shoulders and feet as wide. Every bone keeps its
direction, so his clips' keys (written for the tall body) are carried over by animate.py's FITTED (tools/anim/echo.py).

    python reskeleton.py <echo.glb> <echo_rig.glb>"""
import os
import sys

sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', 'kit'))
from rerig import rerig  # noqa: E402

both = lambda n, x, y, z: {n + '.l': (x, y, z), n + '.r': (-x, y, z)}
rerig(sys.argv[1], sys.argv[2], move={
    'hips': (0, -.120, .305), 'spine': (0, -.130, .385), 'chest': (0, -.130, .455), 'head': (0, -.120, .575),
    **both('upperarm', .170, -.120, .505), **both('lowerarm', .303, -.1245, .4075), **both('wrist', .4113, -.1353, .2703),
    **both('hand', .4233, -.1353, .2543), **both('handslot', .427, -.138, .160),
    **both('upperleg', .135, -.120, .300), **both('lowerleg', .1589, -.1120, .1834), **both('foot', .1721, -.0961, .0721), **both('toes', .222, -.236, .030),
    **both('ear', .245, -.090, 1.060), **both('wing', .085, .030, .500), **both('wingtip', .440, .130, .655), **both('scarf', .020, .070, .565)})
