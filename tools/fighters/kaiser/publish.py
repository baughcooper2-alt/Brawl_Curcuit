"""Writes Kaiser's entry in models.json: which clip each state and move plays, where each blow lands, his stride lengths.  python3 publish.py"""
import json
import os

from acts import CLIP_OF, STATES
from clips import CLIPS

P = os.path.join(os.path.dirname(os.path.abspath(__file__)), '../../../BrawlCircuit/Assets/StreamingAssets/data/models.json')
raw = open(P, encoding='utf-8').read()
d = json.loads(raw)
TALL = 1.095                                            # (strides are in his heights)
cyc = {k: v for k, v in STATES.items() if 'Kaiser_' + v in CLIPS and k.split(':')[-1] in ('walk', 'walkSlow', 'run', 'dash')}
prof = d['profiles']['kaiser']
prof['strides'] = {k: round(CLIPS['Kaiser_' + v][1] / TALL, 3) for k, v in cyc.items()}
prof['keepLunge'] = sorted(m for m in CLIP_OF if not m.startswith(('getup', 'taunt', 'ledge')))
prof['ledgeShift'] = [1.7, -0.2]                                    # (his paws on the lip)
d['rigs']['kaiser'] = {'anims': None, 'rootBone': 'hips', 'states': {k: 'Kaiser_' + v for k, v in STATES.items()}, 'moves': {k: list(v) for k, v in CLIP_OF.items()}}
ind = 2 if raw.startswith('{\n  "') else 1 if raw.startswith('{\n "') else None
out = json.dumps(d, indent=ind, ensure_ascii=False)
open(P, 'w', encoding='utf-8').write(out + ('\n' if raw.endswith('\n') else ''))
print(len(STATES), 'states,', len(CLIP_OF), 'moves', prof['strides'])
