"""Writes Finn's entry in models.json (which clip each state and move plays, where each blow lands, his stride lengths) and, off the
installed model, his place on the podium in victories.json, the trophy balanced on his head:  python publish.py"""
import json
import os
import struct
import sys

sys.path.append(os.path.join(os.path.dirname(os.path.abspath(__file__)), '../kit'))

from acts import C, CLIP_OF, STATES

P = os.path.join(os.path.dirname(os.path.abspath(__file__)), '../../../BrawlCircuit/Assets/StreamingAssets/data/models.json')


def write(P):
    raw = open(P, encoding='utf-8').read()
    d = json.loads(raw)
    prof = d['profiles'].setdefault('finn', dict(file='assets/models/finn.glb', rig='finn', fit=1, look='painted', tintAmt=0, rimAmt=0.8, credit="Original Brawl Circuit fighter (built from the owner's turnaround by tools/fighters/finn)"))
    prof['strides'] = {k: round(C['Finn_' + STATES[k]][1] / TALL, 3) for k in ('walkSlow', 'walk', 'run', 'dash')}   # (in his heights)
    prof['keepLunge'] = sorted(m for m in CLIP_OF if not m.startswith(('getup', 'taunt', 'ledge')))
    prof['ledgeShift'] = [1.0, 0.0]                                 # (his front paws over the lip)
    d['rigs']['finn'] = {'anims': None, 'rootBone': 'hips', 'states': {**{k: 'Finn_' + v for k, v in STATES.items()}, 'clap': 'Finn_Clap'}, 'moves': {k: list(v) for k, v in CLIP_OF.items()}}
    ind = 2 if raw.startswith('{\n  "') else 1 if raw.startswith('{\n "') else None
    out = json.dumps(d, indent=ind, ensure_ascii=False)
    open(P, 'w', encoding='utf-8').write(out + ('\n' if raw.endswith('\n') else ''))
    print(len(STATES), 'states,', len(CLIP_OF), 'moves', prof['strides'])


def nose(glb):
    """Where the trophy stands and how it is turned, seen from the bone of his head, at the end of Finn_Trophy."""
    import numpy as np
    from sculpt import face_y
    b = open(glb, 'rb').read()
    n = struct.unpack('<I', b[12:16])[0]
    g, B = json.loads(b[20:20 + n]), b[28 + n:]

    def acc(i):
        a = g['accessors'][i]
        v = g['bufferViews'][a['bufferView']]
        w = {'SCALAR': 1, 'VEC3': 3, 'VEC4': 4, 'MAT4': 16}[a['type']]
        return np.frombuffer(B, np.float32, a['count'] * w, v.get('byteOffset', 0) + a.get('byteOffset', 0)).reshape(-1, w).astype(float)

    def mat(t, q, s):
        x, y, z, w = q
        R = np.array([[1 - 2 * (y * y + z * z), 2 * (x * y - z * w), 2 * (x * z + y * w)], [2 * (x * y + z * w), 1 - 2 * (x * x + z * z), 2 * (y * z - x * w)], [2 * (x * z - y * w), 2 * (y * z + x * w), 1 - 2 * (x * x + y * y)]])
        M = np.eye(4)
        M[:3, :3], M[:3, 3] = R * np.asarray(s), t
        return M
    trs = [[np.array(o.get('translation', (0, 0, 0)), float), np.array(o.get('rotation', (0, 0, 0, 1)), float), np.array(o.get('scale', (1, 1, 1)), float)] for o in g['nodes']]
    an = next(a for a in g['animations'] if a['name'] == 'Finn_Trophy')
    for c in an['channels']:
        k = {'translation': 0, 'rotation': 1, 'scale': 2}.get(c['target']['path'])
        if k is not None:
            trs[c['target']['node']][k] = acc(an['samplers'][c['sampler']]['output'])[-1]
    up = {c: i for i, o in enumerate(g['nodes']) for c in o.get('children', [])}

    def world(i):
        M = mat(*trs[i])
        return world(up[i]) @ M if i in up else M
    skin = next(s for s in g['skins'] if any(g['nodes'][j]['name'] == 'head' for j in s['joints']))
    k = next(k for k, j in enumerate(skin['joints']) if g['nodes'][j]['name'] == 'head')
    W, ibm = world(skin['joints'][k]), acc(skin['inverseBindMatrices'])[k].reshape(4, 4).T
    z = np.linspace(0.50, 0.71, 43)                                 # down the middle of his face: the place that is highest now
    P = np.stack([0 * z, z, -face_y(0 * z, z), 1 + 0 * z], 1) @ ibm.T
    p = P[np.argmax((P @ W.T)[:, 1])][:3]
    R = W[:3, :3] / np.linalg.norm(W[:3, :3], axis=0)
    M = np.diag([-1, 1, 1]) @ R.T @ np.diag([-1, 1, 1])             # upright, seen from the bone (the game mirrors x)
    e = np.degrees([np.arcsin(np.clip(-M[1, 2], -1, 1)), np.arctan2(M[0, 2], M[2, 2]), np.arctan2(M[1, 0], M[1, 1])])
    return [round(float(v), 4) for v in (-p[0], p[1], p[2])], [round(float(v), 2) for v in e]


def podium(glb, file):
    pos, rot = nose(glb)
    fx = lambda k, at, **o: dict(t=0.64, fx=k, at=at, **o)
    d = dict(title='Champion', winsAt=0.64, end=2.6, enterUntil=0, clips=[dict(t=0, clip='Finn_Trophy', fade=1), dict(t=1.0, clip='Finn_TrophyHold', loop=True, fade=6)],
             props=[dict(id='trophy', scale=0.125, phases=[dict(t=0, bone='head', pos=pos, rot=rot)])],
             events=[fx('confetti', [-0.8, 0.45, 0], n=34), fx('confetti', [0.8, 0.45, 0], n=34), fx('sparkles', [0, 0.3, 0], bone='head')])
    v = json.load(open(file, encoding='utf-8'))
    v['fighters']['finn'] = d
    with open(file, 'w', encoding='utf-8', newline='\n') as f:
        f.write(json.dumps(v, indent=1, ensure_ascii=False) + '\n')
    print('trophy on his head at', pos, rot)


TALL = 1.0
if __name__ == '__main__':
    write(P)
    podium(os.path.join(os.path.dirname(P), '../models/finn.glb'), os.path.join(os.path.dirname(P), 'victories.json'))
