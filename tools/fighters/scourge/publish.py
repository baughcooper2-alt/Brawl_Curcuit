"""Writes Scourge's entry in models.json: which clip each state and move plays, where each blow lands, his stride lengths.  python3 publish.py"""
import json
import os

from acts import CLIP_OF, STATES
from away import JOG_AWAY, RUN_AWAY, WALK_AWAY
from clips import CLIPS
from moves import SIZE

P = os.path.join(os.path.dirname(os.path.abspath(__file__)), '../../../BrawlCircuit/Assets/StreamingAssets/data/models.json')
raw = open(P, encoding='utf-8').read()
d = json.loads(raw)
TALL = 1.184                                            # (strides are in his heights)
PACE = {k: CLIPS['Scourge_' + STATES[k]][1] for k in ('walkSlow', 'walk', 'run', 'dash')} | {'away:walkSlow': WALK_AWAY, 'away:walk': JOG_AWAY, 'away:run': RUN_AWAY, 'away:dash': RUN_AWAY}
prof = d['profiles'].setdefault('scourge', dict(file='assets/models/scourge.glb', rig='scourge', fit=1, look='painted', tintAmt=0, rimAmt=0.8, credit="Original Brawl Circuit fighter (built from the owner's key art by tools/fighters/scourge)"))
prof['strides'] = {k: round(v / TALL, 3) for k, v in PACE.items()}
prof['keepLunge'] = sorted(m for m in CLIP_OF if ':' not in m and not m.startswith(('getup', 'taunt', 'ledge')))
prof['ledgeShift'] = [SIZE, 0.0]
prof['goodSide'] = 1                                                # (menus show the art's side of him)
prof['attach'] = [dict(file='assets/models/props/scourge_anchor.glb', bone='handslot.r')]     # (props.py)
prof['fullLanding'] = True                                          # (his landing plays out at its own pace)
d['rigs']['scourge'] = {'anims': None, 'rootBone': 'hips', 'states': {k: 'Scourge_' + v for k, v in STATES.items()}, 'moves': {k: list(v) for k, v in CLIP_OF.items()}}
ind = 2 if raw.startswith('{\n  "') else 1 if raw.startswith('{\n "') else None
out = json.dumps(d, indent=ind, ensure_ascii=False)
open(P, 'w', encoding='utf-8').write(out + ('\n' if raw.endswith('\n') else ''))
print(len(STATES), 'states,', len(CLIP_OF), 'moves', prof['strides'])
