"""Writes Grudge's entry in models.json: which clip each state and move plays, where each blow lands, her stride lengths.  python3 publish.py"""
import json
import os

from acts import CLIP_OF, STATES
from clips import CLIPS

P = os.path.join(os.path.dirname(os.path.abspath(__file__)), '../../../BrawlCircuit/Assets/StreamingAssets/data/models.json')
raw = open(P, encoding='utf-8').read()
d = json.loads(raw)
TALL = 1.109                                            # (strides are in her heights)
prof = d['profiles'].setdefault('grudge', dict(file='assets/models/grudge.glb', rig='grudge', fit=1, look='painted', tintAmt=0, rimAmt=0.8, credit="Original Brawl Circuit fighter (built from the owner's key art by tools/fighters/grudge)"))
prof['strides'] = {k: round(CLIPS['Grudge_' + STATES[k]][1] / TALL, 3) for k in ('walkSlow', 'walk', 'run', 'dash')}
prof['keepLunge'] = sorted(m for m in CLIP_OF if not m.startswith(('getup', 'taunt', 'ledge')))
prof['ledgeShift'] = [1.0, 0.0]                                     # (her claws over the lip)
prof['goodSide'] = 1                                                # (menus show her grin and plaster)
d['rigs']['grudge'] = {'anims': None, 'rootBone': 'hips', 'states': {k: 'Grudge_' + v for k, v in STATES.items()}, 'moves': {k: list(v) for k, v in CLIP_OF.items()}}
ind = 2 if raw.startswith('{\n  "') else 1 if raw.startswith('{\n "') else None
out = json.dumps(d, indent=ind, ensure_ascii=False)
open(P, 'w', encoding='utf-8').write(out + ('\n' if raw.endswith('\n') else ''))
print(len(STATES), 'states,', len(CLIP_OF), 'moves', prof['strides'])
