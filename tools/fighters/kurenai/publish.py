"""Writes Kurenai's entry in models.json: which clip each state and move plays, where each blow lands, her stride lengths.  python publish.py"""
import json
import os

import acts  # noqa: F401  (fills CLIP_OF)
from states import C, CLIP_OF, STATES

P = os.path.join(os.path.dirname(os.path.abspath(__file__)), '../../../BrawlCircuit/Assets/StreamingAssets/data/models.json')
TALL = 1.166                                                        # her height in the model, to the tips of her ears


def write(P):
    raw = open(P, encoding='utf-8', newline='').read()
    nl = '\r\n' if '\r\n' in raw else '\n'
    raw = raw.replace('\r\n', '\n')
    d = json.loads(raw)
    prof = d['profiles'].setdefault('kurenai', dict(file='assets/models/kurenai.glb', rig='kurenai', fit=1, look='painted', tintAmt=0, rimAmt=0.8, credit="Original Brawl Circuit fighter (built from the owner's key art by tools/fighters/kurenai)"))
    prof['strides'] = {k: round(C['Kurenai_' + STATES[k]][1] / TALL, 3) for k in ('walkSlow', 'walk', 'run', 'dash')}   # (in her heights)
    prof['keepLunge'] = sorted(m for m in CLIP_OF if not m.startswith(('getup', 'taunt', 'ledge')))
    prof['ledgeShift'] = [1.0, 0.0]                                 # (her fingers over the lip)
    prof['goodSide'] = 1
    d['rigs']['kurenai'] = {'anims': None, 'rootBone': 'hips', 'states': {**{k: 'Kurenai_' + v for k, v in STATES.items()}, 'clap': 'Kurenai_Clap'}, 'moves': {k: list(v) for k, v in CLIP_OF.items()}}
    ind = 2 if raw.startswith('{\n  "') else 1 if raw.startswith('{\n "') else None
    out = json.dumps(d, indent=ind, ensure_ascii=False) + ('\n' if raw.endswith('\n') else '')
    open(P, 'w', encoding='utf-8', newline='').write(out.replace('\n', nl))
    print(len(STATES), 'states,', len(CLIP_OF), 'moves', prof['strides'])


if __name__ == '__main__':
    write(P)
