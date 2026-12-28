"""Puts Maverick in the game: his model where the game reads it, and his entry in models.json (which clip each state and move plays, where each
blow lands, his stride lengths). His faces (faces.py) go in data/faces.json. Run moves.py first; the results screen's clips go on afterwards (tools/anim/podium.py), then his colours
(palettes/palettes.py maverick).   python3 publish.py [the built model]"""
import json
import os
import shutil
import sys

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.append(os.path.join(HERE, '../kit'))

from acts import C, CLIP_OF, STATES
from faces import WHEN
from moves import H, UNIT

GAME = os.path.join(HERE, '../../../BrawlCircuit/Assets/StreamingAssets')
BUILT = os.path.join(HERE, '../../../handoff/maverick/maverick-animations.glb')


def write(P):
    d = json.loads(open(P, encoding='utf-8').read())
    prof = d['profiles'].setdefault('maverick', dict(file='assets/models/maverick.glb', rig='maverick', fit=1, look='painted', tintAmt=0, rimAmt=0.8, credit="Original Brawl Circuit fighter (built from the owner's key art by tools/fighters/maverick)"))
    tall = H / UNIT                                              # (strides are in his heights)
    prof['strides'] = {k: round(C['Maverick_' + STATES[k]][1] / tall, 3) for k in ('walkSlow', 'walk', 'run', 'dash')}
    prof['keepLunge'] = sorted(m for m in CLIP_OF if not m.startswith(('getup', 'taunt', 'ledge')))
    prof['fullLanding'] = True
    rig = d['rigs'].setdefault('maverick', {'anims': None, 'rootBone': 'hips'})
    rig['states'] = {**{k: 'Maverick_' + v for k, v in STATES.items()}, 'clap': 'Maverick_Clap'}
    rig['moves'] = {**{k: list(v) for k, v in CLIP_OF.items()}}
    open(P, 'w', encoding='utf-8').write(json.dumps(d, indent=2, ensure_ascii=False) + '\n')
    print(len(STATES), 'states,', len(CLIP_OF), 'moves', prof['strides'])


def faces(P):
    """Each clip's [{f: frame, x / y: degrees he looks to his right / up, lids: 0 as made .. 1 shut, jaw: 0..1, and the shapes of his face}]."""
    was = json.loads(open(P, encoding='utf-8').read()) if os.path.exists(P) else {}
    side = dict(lidu=('lids', 1 / 72), look=('x', -1), lookup=('y', 1), jaw=('jaw', 1 / 24))      # (FighterView.Face.cs, KindOf: lidU 72, jaw 24)
    key = lambda f, k: dict(f=f, **{side.get(n, (n, 1))[0]: round(float(v) * side.get(n, (n, 1))[1], 3) for n, v in k.items() if n != 'lidd'})
    was['maverick'] = {'Maverick_' + n: [key(f, k) for f, k in w] for n, w in WHEN.items()}
    open(P, 'w', encoding='utf-8').write('{\n' + ',\n'.join(' %s: {\n%s\n }' % (json.dumps(c), ',\n'.join('  %s: %s' % (json.dumps(n), json.dumps(w)) for n, w in t.items())) for c, t in was.items()) + '\n}\n')
    print(len(was['maverick']), 'clips with a face of their own')


if __name__ == '__main__':
    shutil.copyfile(sys.argv[1] if len(sys.argv) > 1 else BUILT, os.path.join(GAME, 'models/maverick.glb'))
    write(os.path.join(GAME, 'data/models.json'))
    faces(os.path.join(GAME, 'data/faces.json'))
