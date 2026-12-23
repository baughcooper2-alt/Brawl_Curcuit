"""Numbers for the clips, no Blender needed: python3 check.py [clip ...]
For each: how far any limb is from reaching its target, how far planted soles sink or slide, and how close the loop closes."""
import sys

import numpy as np

from clips import CLIPS
from poser import M, settle, solve
from anatomy import A
from rig import NAMES

SOLE = [A(0.092, 0.090, 0), A(0.092, -0.075, 0)]        # heel, ball
bad = 0
for name in sys.argv[1:] or CLIPS:
    T, travel, loop, fn = CLIPS[name]
    n = 60
    over, low, top, slide = {}, 9, 0, []
    prev = None
    turn = 0
    for i in range(n + 1):
        D, H, S, o = solve(settle(fn(i / n if not loop else (i / n) % 1.0)))
        for k, v in o.items():
            over[k] = max(over.get(k, 0), v * 1000)
        pts = {}
        for s, m in M.items():
            for j, q in enumerate(SOLE):
                pts[s, 'heel' if not j else 'ball'] = H['foot' + s] + D['foot' + s] @ (q * m - A(0.092, 0.012, 0.070) * m)
        low = min(low, min(q[2] for q in pts.values()), min(H[f + '2' + s][2] - 0.018 for f in ('index', 'middle', 'ring', 'pinky') for s in M))
        top = max(top, max(H['head'][2] + (D['head'] @ A(0, 0.012, 0.21))[2], 0))
        if prev:
            for k, q in pts.items():
                if q[2] < 0.004 and prev[0][k][2] < 0.004 and travel and 'Sprint' not in name and 'Crawl' not in name:
                    slide.append(abs((q - prev[0][k])[1] * n - travel) / travel)
            for b in NAMES:
                c = (np.trace(prev[1][b].T @ D[b]) - 1) / 2
                turn = max(turn, np.degrees(np.arccos(np.clip(c, -1, 1))))
        prev = (pts, D)
    print(f'{name:20s} {T:.2f}s travel {travel:.2f}m ({travel / T:.2f} m/s)  lowest {low * 1000:5.0f}mm  helmet top {top:.2f}m  fastest turn {turn:4.0f} deg/60th'
          f'  foot drift {100 * np.median(slide) if slide else 0:3.0f}%  short of target (mm):', {k: round(v) for k, v in over.items() if v > 0.5})
