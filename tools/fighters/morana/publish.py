"""Puts Morana in the game: her model where the game reads it, and her entry in models.json (which clip each state and move plays, where each
blow lands, her stride lengths). Run moves.py first; the results screen's clips go on afterwards (tools/anim/podium.py), then her colours.
    python3 publish.py [the built model: ../kit/animate.py, then ../kit/face.py]"""
import json
import os
import sys

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.append(os.path.join(HERE, '../kit'))

from acts import C, CLIP_OF, STATES
from graft import Glb, sweep
from moves import H, UNIT

GAME = os.path.join(HERE, '../../../BrawlCircuit/Assets/StreamingAssets')
BUILT = os.path.join(HERE, '../../../handoff/wasp/morana-animations.glb')


def write(P):
    d = json.loads(open(P, encoding='utf-8').read())
    prof = d['profiles'].setdefault('morana', dict(file='assets/models/morana.glb', rig='morana', fit=1, look='painted', tintAmt=0, rimAmt=0.8, credit="Original Brawl Circuit fighter (built from the owner's key art by tools/fighters/morana)"))
    tall = H / UNIT                                              # (strides are in her heights)
    prof['strides'] = {k: round(C['Morana_' + STATES[k]][1] / tall, 3) for k in ('walkSlow', 'walk', 'run', 'dash')}
    moves = {('pummel' if k == 'pummel1' else k): list(v) for k, v in CLIP_OF.items()}
    prof['keepLunge'] = sorted(m for m in moves if not m.startswith(('getup', 'taunt', 'ledge')))
    prof['fullLanding'] = True
    prof['seeThrough'] = ['Morana_Wings', 'Morana_Lens']
    d['rigs']['morana'] = {'anims': None, 'rootBone': 'hips', 'states': {**{k: 'Morana_' + v for k, v in STATES.items()}, 'clap': 'Morana_Clap', 'inject': 'Morana_Injection', 'injectOut': 'Morana_Injection'}, 'moves': moves}
    open(P, 'w', encoding='utf-8').write(json.dumps(d, indent=2, ensure_ascii=False) + '\n')
    print(len(STATES), 'states,', len(moves), 'moves', prof['strides'])


if __name__ == '__main__':
    m = Glb(sys.argv[1] if len(sys.argv) > 1 else BUILT)
    m.g['animations'] = [a for a in m.g['animations'] if not a['name'].startswith('Check_')]      # (poses for looking at, not for the game)
    sweep(m.g, m.b, set(range(len(m.g['meshes']))), os.path.join(GAME, 'models/morana.glb'))
    write(os.path.join(GAME, 'data/models.json'))
