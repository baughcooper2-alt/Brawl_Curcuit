"""Checks the finished GLB as the game plays it (its own skin and keys, no Blender): python3 verify.py <glb> [clip ...]
Per clip: the lowest point of the mesh, his height and length, how well a loop closes, and how far any edge is stretched."""
import json
import struct
import sys

import numpy as np

b = open(sys.argv[1], 'rb').read()
n = struct.unpack('<I', b[12:16])[0]
G, B = json.loads(b[20:20 + n]), b[28 + n:]
T = {5121: np.uint8, 5123: np.uint16, 5125: np.uint32, 5126: np.float32}
W = {'SCALAR': 1, 'VEC2': 2, 'VEC3': 3, 'VEC4': 4, 'MAT4': 16}


def acc(i):
    a = G['accessors'][i]
    v = G['bufferViews'][a['bufferView']]
    o = v.get('byteOffset', 0) + a.get('byteOffset', 0)
    x = np.frombuffer(B, T[a['componentType']], a['count'] * W[a['type']], o).reshape(a['count'], -1)
    return x


def quat(q):
    x, y, z, w = q
    return np.array([[1 - 2 * (y * y + z * z), 2 * (x * y - z * w), 2 * (x * z + y * w)], [2 * (x * y + z * w), 1 - 2 * (x * x + z * z), 2 * (y * z - x * w)],
                     [2 * (x * z - y * w), 2 * (y * z + x * w), 1 - 2 * (x * x + y * y)]])


N = G['nodes']
par = {c: i for i, x in enumerate(N) for c in x.get('children', [])}
order = []


def walk(i):
    order.append(i)
    for c in N[i].get('children', []):
        walk(c)


for r in G['scenes'][0]['nodes']:
    walk(r)
nd = next(x for x in N if 'mesh' in x and not x['name'].endswith(('Glow', 'Extra')))
prims = G['meshes'][nd['mesh']]['primitives']
skin = G['skins'][nd['skin']]
IB = acc(skin['inverseBindMatrices']).reshape(-1, 4, 4).transpose(0, 2, 1)
at = prims[0]['attributes']
P = acc(at['POSITION']).astype(float)
J, Wt = acc(at['JOINTS_0']).astype(int), acc(at['WEIGHTS_0']).astype(float)
F = acc(prims[0]['indices']).astype(int).reshape(-1, 3)
E = np.unique(np.sort(np.concatenate([F[:, :2], F[:, 1:], F[:, ::2]]), 1), axis=0)
P4 = np.concatenate([P, np.ones((len(P), 1))], 1)
rest = np.linalg.norm(P[E[:, 0]] - P[E[:, 1]], axis=1)
E, rest = E[rest > 0.003], rest[rest > 0.003]
tris = sum(G['accessors'][p['indices']]['count'] // 3 for m in G['meshes'] for p in m['primitives'])
names = {x.get('name') for x in N}
need = ['hips', 'spine', 'chest', 'neck', 'head'] + [k + s for k in ('upperarm', 'lowerarm', 'hand', 'handslot', 'upperleg', 'lowerleg', 'foot', 'toes') for s in ('.l', '.r')]
print(f'{tris} triangles (budget 55000), {len(skin["joints"])} bones, missing names: {[k for k in need if k not in names]}, tangents: {"TANGENT" in at}, size {len(b) / 1e6:.1f} MB')
print(f'bind pose height {np.ptp(P[:, 1]):.3f}m')


def skinned(tr):
    M = {}
    for i in order:
        x = N[i]
        t, r, s = tr.get((i, 'translation'), x.get('translation', (0, 0, 0))), tr.get((i, 'rotation'), x.get('rotation', (0, 0, 0, 1))), tr.get((i, 'scale'), x.get('scale', (1, 1, 1)))
        m = np.eye(4)
        m[:3, :3] = quat(np.asarray(r, float)) * np.asarray(s, float)
        m[:3, 3] = t
        M[i] = M[par[i]] @ m if i in par else m
    K = np.stack([M[j] @ IB[k] for k, j in enumerate(skin['joints'])])
    out = np.zeros((len(P), 3))
    for c in range(4):
        out += np.einsum('nij,nj->ni', K[J[:, c]][:, :3], P4) * Wt[:, c:c + 1]
    return out, M


JN = [N[j]['name'] for j in skin['joints']]
own = np.array(JN)[J[np.arange(len(P)), Wt.argmax(1)]]
for a in G['animations']:
    if len(sys.argv) > 2 and a['name'] not in sys.argv[2:]:
        continue
    ch = [(c['target']['node'], c['target']['path'], acc(a['samplers'][c['sampler']]['input'])[:, 0], acc(a['samplers'][c['sampler']]['output'])) for c in a['channels']]
    end = max(c[2][-1] for c in ch)
    lo, hi, wide, worst, wt = (9, 0, ''), 0, 0, (0, 0, ''), 0
    K = 24
    first = None
    for i in range(K + 1):
        t = end * i / K
        tr = {}
        for nn, p, ts, v in ch:
            k = min(len(ts) - 1, int(np.searchsorted(ts, t - 1e-6)))
            tr[nn, p] = v[k]
        X, M = skinned(tr)
        j = X[:, 1].argmin()
        if X[j, 1] < lo[0]:
            lo = (X[j, 1], i / K, own[j])
        hi, wide = max(hi, X[:, 1].max()), max(wide, np.ptp(X[:, 2]))
        s = np.linalg.norm(X[E[:, 0]] - X[E[:, 1]], axis=1) / rest
        wt = max(wt, (s > 2.2).sum())
        q = s.argmax()
        if s[q] > worst[0]:
            worst = (s[q], i / K, own[E[q, 0]] + '/' + own[E[q, 1]])
        if first is None:
            first = X
    print(f"{a['name']:20s} {end:.2f}s  lowest {lo[0] * 1000:4.0f}mm at {lo[1]:.2f} ({lo[2]})  height {hi:.2f}m length {wide:.2f}m  loop gap {np.abs(X - first).max() * 1000:.2f}mm"
          f"  worst stretch {worst[0]:.1f}x at {worst[1]:.2f} ({worst[2]}), {wt} edges over 2.2x")
