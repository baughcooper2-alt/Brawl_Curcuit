"""Kurenai's place on the podium (data/victories.json): the trophy held out in her right hand, set by where that is in her own clip.  python trophy.py <glb>"""
import json
import os
import struct
import sys

import numpy as np

DATA = os.path.join(os.path.dirname(os.path.abspath(__file__)), '../../../BrawlCircuit/Assets/StreamingAssets/data/victories.json')
b = open(sys.argv[1], 'rb').read()
n = struct.unpack('<I', b[12:16])[0]
G, B = json.loads(b[20:20 + n]), b[28 + n:]
N, W = G['nodes'], {'SCALAR': 1, 'VEC3': 3, 'VEC4': 4}


def acc(i):
    a = G['accessors'][i]
    return np.frombuffer(B, np.float32, a['count'] * W[a['type']], G['bufferViews'][a['bufferView']].get('byteOffset', 0) + a.get('byteOffset', 0)).reshape(a['count'], -1)


def mat(q):
    x, y, z, w = q
    return np.array([[1 - 2 * (y * y + z * z), 2 * (x * y - z * w), 2 * (x * z + y * w)], [2 * (x * y + z * w), 1 - 2 * (x * x + z * z), 2 * (y * z - x * w)], [2 * (x * z - y * w), 2 * (y * z + x * w), 1 - 2 * (x * x + y * y)]])


def world(name):
    """Where every bone is in the first frame of a clip."""
    L = [[np.array(o.get('translation', (0, 0, 0)), float), np.array(o.get('rotation', (0, 0, 0, 1)), float)] for o in N]
    an = next(a for a in G['animations'] if a['name'] == name)
    for c in an['channels']:
        p = {'translation': 0, 'rotation': 1}.get(c['target']['path'])
        if p is not None:
            L[c['target']['node']][p] = acc(an['samplers'][c['sampler']]['output'])[0].astype(float)
    M, up = {}, {k: i for i, o in enumerate(N) for k in o.get('children', [])}

    def of(i):
        if i not in M:
            R, t = mat(L[i][1]), L[i][0]
            M[i] = (of(up[i])[0] @ R, of(up[i])[0] @ t + of(up[i])[1]) if i in up else (R, t)
        return M[i]
    return {o['name']: of(i) for i, o in enumerate(N)}


P = world('Kurenai_TrophyHold')
CUP = 0.125                                                                    # metres for each of the trophy's units
(R, r), (_, l) = P['handslot.r'], P['handslot.l']
foot = r - (0, 0.055, 0)                                                       # its foot, a hand's breadth under where she holds it
H, h = P['hand.r']
p, M = H.T @ (foot - h), H.T                                                   # (standing straight up in the world)
print('hands', r.round(3), l.round(3))
F = np.diag([-1.0, 1, 1])                                                      # the game mirrors x
p, M = F @ p, F @ M @ F
e = np.degrees([np.arcsin(np.clip(-M[1, 2], -1, 1)), np.arctan2(M[0, 2], M[2, 2]), np.arctan2(M[1, 0], M[1, 1])])       # (Unity's order: z, x, y)
d = json.load(open(DATA, encoding='utf-8'))
like = d['fighters']['briggs']
beat = 0.8
d['fighters']['kurenai'] = {**like, 'winsAt': beat, 'end': 2.6, 'clips': [{'t': 0, 'clip': 'Kurenai_Trophy', 'fade': 1}, {'t': 1.15, 'clip': 'Kurenai_TrophyHold', 'loop': True, 'fade': 6}],
                            'props': [{'id': 'trophy', 'scale': CUP, 'phases': [{'t': 0, 'bone': 'hand.r', 'pos': [round(float(v), 4) for v in p], 'rot': [round(float(v), 2) for v in e]}]}]}
with open(DATA, 'w', encoding='utf-8', newline='\n') as f:
    f.write(json.dumps(d, indent=1, ensure_ascii=False) + '\n')
