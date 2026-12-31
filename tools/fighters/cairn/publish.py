"""Puts Cairn in the game: his model where the game reads it, and his entry in models.json (which clip each state and move plays, where each
blow lands, his stride lengths). Run moves.py first; the results screen's clips go on afterwards (tools/anim/podium.py).
python3 publish.py [the built model]"""
import json
import os
import shutil
import sys

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.append(os.path.join(HERE, '../kit'))

from acts import C, CLIP_OF, STATES
from moves import SIZE, UNIT

GAME = os.path.join(HERE, '../../../BrawlCircuit/Assets/StreamingAssets')
BUILT = os.path.join(HERE, '../../../handoff/cairn/cairn.glb')


def write(P):
    raw = open(P, encoding='utf-8').read()
    d = json.loads(raw)
    prof = d['profiles'].setdefault('cairn', dict(file='assets/models/cairn.glb', rig='cairn', fit=1, look='painted', tintAmt=0, rimAmt=0.8, credit="Original Brawl Circuit fighter (built from the owner's key art by tools/fighters/cairn)"))
    tall = 22.0 / UNIT                                              # (strides are in his heights)
    prof['strides'] = {k: round(C['Cairn_' + STATES[k]][1] / tall, 3) for k in ('walkSlow', 'walk', 'run', 'dash')}
    prof['keepLunge'] = sorted(m for m in CLIP_OF if not m.startswith(('getup', 'taunt', 'ledge')))
    prof['ledgeShift'] = [SIZE, 0.0]
    prof['fullLanding'] = True
    d['rigs']['cairn'] = {'anims': None, 'rootBone': 'hips', 'states': {**{k: 'Cairn_' + v for k, v in STATES.items()}, 'clap': 'Cairn_Clap'}, 'moves': {k: list(v) for k, v in CLIP_OF.items()}}
    open(P, 'w', encoding='utf-8').write(json.dumps(d, indent=2, ensure_ascii=False) + '\n')
    print(len(STATES), 'states,', len(CLIP_OF), 'moves', prof['strides'])


if __name__ == '__main__':
    shutil.copyfile(sys.argv[1] if len(sys.argv) > 1 else BUILT, os.path.join(GAME, 'models/cairn.glb'))
    write(os.path.join(GAME, 'data/models.json'))
