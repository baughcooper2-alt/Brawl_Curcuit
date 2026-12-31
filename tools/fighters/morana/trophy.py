"""Morana's place on the podium (data/victories.json): the trophy standing in her left claw, set by where that is in her own clip.  python3 trophy.py <glb>"""
import json
import os
import sys

import numpy as np

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path[:0] = [os.path.join(HERE, '../../anim')]
from supple import Glb  # noqa: E402

DATA = os.path.join(HERE, '../../../BrawlCircuit/Assets/StreamingAssets/data/victories.json')
CUP = 0.118                                                                    # metres for each of the trophy's units
G = Glb(sys.argv[1])
g, N = G.g, G.g['nodes']
up = {k: i for i, o in enumerate(N) for k in o.get('children', [])}
L = [[np.array(o.get('translation', (0, 0, 0)), float), np.array(o.get('rotation', (0, 0, 0, 1)), float)] for o in N]
an = next(a for a in g['animations'] if a['name'] == 'Morana_TrophyHold')
for c in an['channels']:
    p = {'translation': 0, 'rotation': 1}.get(c['target']['path'])
    if p is not None:
        a = g['accessors'][an['samplers'][c['sampler']]['output']]
        L[c['target']['node']][p] = np.frombuffer(bytes(G.b), np.float32, 3 + p, g['bufferViews'][a['bufferView']].get('byteOffset', 0) + a.get('byteOffset', 0)).astype(float)


def mat(q):
    x, y, z, w = q
    return np.array([[1 - 2 * (y * y + z * z), 2 * (x * y - z * w), 2 * (x * z + y * w)], [2 * (x * y + z * w), 1 - 2 * (x * x + z * z), 2 * (y * z - x * w)], [2 * (x * z - y * w), 2 * (y * z + x * w), 1 - 2 * (x * x + y * y)]])


def world(i):
    R, t = mat(L[i][1]), L[i][0]
    if i not in up:
        return R, t
    A, b = world(up[i])
    return A @ R, A @ t + b


at = {o['name']: world(i) for i, o in enumerate(N) if o.get('name', '').endswith('.l') or o.get('name') == 'head'}
H, h = at['hand.l']
grip = (at['index3.l'][1] + at['middle3.l'][1] + at['thumb3.l'][1]) / 3               # (inside the claw)
foot = grip - (0, 0.045, 0)
p, M = H.T @ (foot - h), H.T                                                   # (standing straight up in the world)
print('claw', grip.round(3), 'head', at['head'][1].round(3))
F = np.diag([-1.0, 1, 1])                                                      # the game mirrors x
p, M = F @ p, F @ M @ F
e = np.degrees([np.arcsin(np.clip(-M[1, 2], -1, 1)), np.arctan2(M[0, 2], M[2, 2]), np.arctan2(M[1, 0], M[1, 1])])       # (Unity's order: z, x, y)
d = json.load(open(DATA, encoding='utf-8'))
like = d['fighters']['briggs']
d['fighters']['morana'] = {**like, 'winsAt': 0.55, 'end': 2.6, 'clips': [{'t': 0, 'clip': 'Morana_Trophy', 'fade': 1}, {'t': 1.15, 'clip': 'Morana_TrophyHold', 'loop': True, 'fade': 6}],
                           'props': [{'id': 'trophy', 'scale': CUP, 'phases': [{'t': 0, 'bone': 'hand.l', 'pos': [round(float(v), 4) for v in p], 'rot': [round(float(v), 2) for v in e]}]}],
                           'events': [{**v, 't': 0.55, **({'bone': 'hand.l'} if 'bone' in v else {})} for v in like['events']]}
with open(DATA, 'w', encoding='utf-8', newline='\n') as f:
    f.write(json.dumps(d, indent=1, ensure_ascii=False) + '\n')
