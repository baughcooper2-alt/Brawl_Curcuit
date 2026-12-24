"""Writes Kroakus's entry in models.json: which clip each state and move plays, where each blow lands, his stride lengths.  python3 publish.py"""
import json
import os

from acts import C, CLIP_OF, STATES

P = os.path.join(os.path.dirname(os.path.abspath(__file__)), '../../../BrawlCircuit/Assets/StreamingAssets/data/models.json')


def write(P):
    raw = open(P, encoding='utf-8').read()
    d = json.loads(raw)
    prof = d['profiles'].setdefault('kroakus', dict(file='assets/models/kroakus.glb', rig='kroakus', fit=1, look='painted', tintAmt=0, rimAmt=0.8, credit="Original Brawl Circuit fighter (built from the owner's key art by tools/fighters/kroakus)"))
    prof['strides'] = {k: round(C['Kroakus_' + STATES[k]][1] / TALL, 3) for k in ('walkSlow', 'walk', 'run', 'dash')}   # (in his heights)
    prof['keepLunge'] = sorted(m for m in CLIP_OF if not m.startswith(('getup', 'taunt', 'ledge')))
    prof['ledgeShift'] = [1.0, 0.0]                                 # (his fingers over the lip)
    prof['goodSide'] = 1
    d['rigs']['kroakus'] = {'anims': None, 'rootBone': 'hips', 'states': {**{k: 'Kroakus_' + v for k, v in STATES.items()}, 'clap': 'Kroakus_Clap'}, 'moves': {k: list(v) for k, v in CLIP_OF.items()}}
    ind = 2 if raw.startswith('{\n  "') else 1 if raw.startswith('{\n "') else None
    out = json.dumps(d, indent=ind, ensure_ascii=False)
    open(P, 'w', encoding='utf-8').write(out + ('\n' if raw.endswith('\n') else ''))
    print(len(STATES), 'states,', len(CLIP_OF), 'moves', prof['strides'])


TALL = 1.1
if __name__ == '__main__':
    write(P)
