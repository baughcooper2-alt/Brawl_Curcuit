"""Puts Morana in the game: her model where the game reads it, and her entry in models.json (which clip each state and move plays, where each
blow lands, her stride lengths). Run moves.py first; the results screen's clips go on afterwards (tools/anim/podium.py), then her colours.
    python3 publish.py [the built model: ../kit/animate.py, then ../kit/face.py]"""
import json
import os
import sys

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.append(os.path.join(HERE, '../kit'))

from acts import C, CLIP_OF, STATES
import numpy as np

from graft import Glb, sweep
from moves import H, UNIT

GAME = os.path.join(HERE, '../../../BrawlCircuit/Assets/StreamingAssets')
BUILT = os.path.join(HERE, '../../../handoff/wasp/morana-animations.glb')


def tank(m, part='Morana_Tank', bone='glass'):
    """The glass of her barrel, taken off her body to be a part of its own (same skin, same paint): the game draws how full it is (FighterView.Morana.cs)."""
    g, buf = m.g, bytearray(m.b)
    nd = next(n for n in g['nodes'] if n.get('name') == 'Morana')
    pr = g['meshes'][nd['mesh']]['primitives'][0]
    at = pr['attributes']
    tri = m.acc(pr['indices']).reshape(-1, 3)
    J, W = m.acc(at['JOINTS_0']), m.acc(at['WEIGHTS_0'])
    top = J[np.arange(len(J)), W.argmax(1)]
    on = (top[tri] == g['skins'][nd['skin']]['joints'].index(next(i for i, n in enumerate(g['nodes']) if n.get('name') == bone))).all(1)
    assert 300 < on.sum() < 5000, on.sum()

    def put(a, like, target):
        a = np.ascontiguousarray(a)
        buf.extend(b'\0' * (-len(buf) % 4))
        g['bufferViews'].append(dict(buffer=0, byteOffset=len(buf), byteLength=a.nbytes, target=target))
        buf.extend(a.tobytes())
        old = g['accessors'][like]
        new = {k: v for k, v in old.items() if k in ('componentType', 'type', 'normalized')}
        g['accessors'].append(dict(new, bufferView=len(g['bufferViews']) - 1, count=a.size if old['type'] == 'SCALAR' else len(a)))
        if 'min' in old and old['type'] != 'SCALAR':
            g['accessors'][-1].update(min=a.min(0).tolist(), max=a.max(0).tolist())
        return len(g['accessors']) - 1
    used, small = np.unique(tri[on], return_inverse=True)
    kind = tri.dtype
    mat = dict(g['materials'][pr['material']], name=part + '_Body')
    g['materials'].append(mat)
    g['meshes'].append(dict(name=part, primitives=[dict(attributes={k: put(m.acc(i)[used], i, 34962) for k, i in at.items()}, indices=put(small.reshape(-1).astype(kind), pr['indices'], 34963), material=len(g['materials']) - 1)]))
    pr['indices'] = put(tri[~on].reshape(-1), pr['indices'], 34963)
    g['nodes'].append(dict(name=part, mesh=len(g['meshes']) - 1, skin=nd['skin']))
    i = g['nodes'].index(nd)
    next(x['children'] for x in [*g['nodes'], *({'children': s['nodes']} for s in g['scenes'])] if i in x.get('children', ())).append(len(g['nodes']) - 1)
    m.b = bytes(buf)


def write(P):
    d = json.loads(open(P, encoding='utf-8').read())
    prof = d['profiles'].setdefault('morana', dict(file='assets/models/morana.glb', rig='morana', fit=1, look='painted', tintAmt=0, rimAmt=0.8, credit="Original Brawl Circuit fighter (built from the owner's key art by tools/fighters/morana)"))
    tall = H / UNIT                                              # (strides are in her heights)
    prof['strides'] = {k: round(C['Morana_' + STATES[k]][1] / tall, 3) for k in ('walkSlow', 'walk', 'run', 'dash')}
    moves = {('pummel' if k == 'pummel1' else k): list(v) for k, v in CLIP_OF.items()}
    prof['keepLunge'] = sorted(m for m in moves if not m.startswith(('getup', 'taunt', 'ledge')))
    prof['fullLanding'] = True
    prof['seeThrough'] = ['Morana_Wings', 'Morana_Lens']
    d['rigs']['morana'] = {'anims': None, 'rootBone': 'hips', 'states': {**{k: 'Morana_' + v for k, v in STATES.items()}, 'clap': 'Morana_Clap', 'maskDown': 'Morana_MaskDown', 'inject': 'Morana_Injection', 'injectOut': 'Morana_Injection'}, 'moves': moves}
    open(P, 'w', encoding='utf-8').write(json.dumps(d, indent=2, ensure_ascii=False) + '\n')
    print(len(STATES), 'states,', len(moves), 'moves', prof['strides'])


if __name__ == '__main__':
    m = Glb(sys.argv[1] if len(sys.argv) > 1 else BUILT)
    m.g['animations'] = [a for a in m.g['animations'] if not a['name'].startswith('Check_')]      # (poses for looking at, not for the game)
    tank(m)
    sweep(m.g, m.b, set(range(len(m.g['meshes']))), os.path.join(GAME, 'models/morana.glb'))
    write(os.path.join(GAME, 'data/models.json'))
