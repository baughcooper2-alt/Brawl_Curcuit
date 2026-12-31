# echo_build.py <in.glb> <out.glb> <wings> <ears> : Echo's wings and ears that many times as big, in the model itself (skin, joints and bind
# pose), so every clip, skin and picture has them. The owner's wishes, 2026-12-30: his size stays, his wings grow, his ears shrink out of
# their way. Run once, before repose.py echo.py. His ears are the top of him, and the game sizes a model by its top: it prints the
# "fit" his profile in models.json then needs for his body to stay the size it was.
import json, os, struct, sys
import numpy as np
sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', '..', 'fighters', 'kit'))
from graft import Glb
src, dst, k, ke = sys.argv[1], sys.argv[2], float(sys.argv[3]), float(sys.argv[4])
G = Glb(src); g = G.g; b = bytearray(G.b); N = g['nodes']; at = {n.get('name'): i for i, n in enumerate(N)}
assert not g['asset'].get('extras', {}).get('wings'), 'already grown'
def put(i, v):
    a = g['accessors'][i]; bv = g['bufferViews'][a['bufferView']]; o = bv.get('byteOffset', 0) + a.get('byteOffset', 0); s = bv.get('byteStride', 0) or v.shape[1] * 4
    assert a['componentType'] == 5126
    for r in range(len(v)): b[o + r * s:o + r * s + v.shape[1] * 4] = v[r].astype('<f4').tobytes()
    if 'min' in a: a['min'], a['max'] = [float(np.float32(x)) for x in v.min(0)], [float(np.float32(x)) for x in v.max(0)]
J = {n: m.copy() for n, m in G.joints().items()}; tops = [0, 0]
for skin in g['skins']:
    ib = G.acc(skin['inverseBindMatrices']).copy(); names = [N[j]['name'] for j in skin['joints']]
    for d in ('.l', '.r'):
        c = J['wing' + d][:3, 3]; m = J['wingtip' + d].copy(); m[:3, 3] = c + (m[:3, 3] - c) * k
        ib[names.index('wingtip' + d)] = np.linalg.inv(m).T.reshape(16)
    put(skin['inverseBindMatrices'], ib)
for mi, me in enumerate(g['meshes']):
    for p in me['primitives']:
        A = p['attributes']
        if 'JOINTS_0' not in A: continue
        names = [N[j]['name'] for j in g['skins'][next(n['skin'] for n in N if n.get('mesh') == mi)]['joints']]
        v = G.acc(A['POSITION']).astype(float).copy(); j = G.acc(A['JOINTS_0']).astype(int); w = G.acc(A['WEIGHTS_0']).astype(float)
        if g['accessors'][A['WEIGHTS_0']]['componentType'] != 5126: w = w / w.sum(1, keepdims=True)
        tops[0] = max(tops[0], v[:, 1].max())
        for d in ('.l', '.r'):
            ids = [names.index(x + d) for x in ('wing', 'wingtip')]; share = (w * np.isin(j, ids)).sum(1)[:, None]
            v += share * (k - 1) * (v - J['wing' + d][:3, 3])
            share = (w * (j == names.index('ear' + d))).sum(1)[:, None]; v += share * (ke - 1) * (v - J['ear' + d][:3, 3])
        put(A['POSITION'], v); tops[1] = max(tops[1], v[:, 1].max())
for d in ('.l', '.r'):
    i = at['wingtip' + d]; N[i]['translation'] = [x * k for x in N[i]['translation']]
    for a in g['animations']:
        for c in a['channels']:
            if c['target'] == {'node': i, 'path': 'translation'}: o = a['samplers'][c['sampler']]['output']; put(o, G.acc(o).astype(float) * k)
g['asset'].setdefault('extras', {})['wings'] = k
js = json.dumps(g, separators=(',', ':')).encode(); js += b' ' * (-len(js) % 4)
open(dst, 'wb').write(struct.pack('<4sII', b'glTF', 2, 28 + len(js) + len(b)) + struct.pack('<I4s', len(js), b'JSON') + js + struct.pack('<I4s', len(b), b'BIN\0') + b)
print('wings', k, 'ears', ke, 'fit', round(float(tops[1] / tops[0]), 4))
