# python -I fist_adjust.py <in.glb> <out.glb> <degrees> <light>
# Spin each fist (primitive with material Darwin_Fist_Skin, 100% on hand.l / hand.r) about a line through its centroid
# parallel to its hand bone's rest Y axis, and lighten its base-colour image: c' = 1 - (1 - c) * (1 - light).
import json, struct, sys, io, math
import numpy as np
from PIL import Image
src, dst, deg, light = sys.argv[1], sys.argv[2], float(sys.argv[3]), float(sys.argv[4])
d = bytearray(open(src, 'rb').read()); n = struct.unpack('<I', d[12:16])[0]; j = json.loads(bytes(d[20:20 + n])); b0 = 20 + n + 8
DT = {5121: np.uint8, 5123: np.uint16, 5125: np.uint32, 5126: np.float32}; K = {'SCALAR': 1, 'VEC2': 2, 'VEC3': 3, 'VEC4': 4, 'MAT4': 16}
def acc(i):
    a = j['accessors'][i]; v = j['bufferViews'][a['bufferView']]
    assert 'byteStride' not in v or v['byteStride'] == np.dtype(DT[a['componentType']]).itemsize * K[a['type']]
    return np.frombuffer(d, DT[a['componentType']], a['count'] * K[a['type']], b0 + v.get('byteOffset', 0) + a.get('byteOffset', 0)).reshape(a['count'], -1)
skin = j['skins'][0]; names = [j['nodes'][k]['name'] for k in skin['joints']]; IBM = acc(skin['inverseBindMatrices']).reshape(-1, 4, 4)
mat = next(i for i, m in enumerate(j['materials']) if m['name'] == 'Darwin_Fist_Skin')
for pr in j['meshes'][0]['primitives']:
    if pr['material'] != mat: continue
    at = pr['attributes']; P = acc(at['POSITION']); N = acc(at['NORMAL']); J = acc(at['JOINTS_0']); W = acc(at['WEIGHTS_0'])
    T = acc(at['TANGENT']) if 'TANGENT' in at else None
    for s in 'lr':
        bi = names.index('hand.' + s); M = np.linalg.inv(IBM[bi].T); ax = M[:3, 1] / np.linalg.norm(M[:3, 1])
        sel = (J[:, 0] == bi) & (W[:, 0] > 0.99); c = P[sel].mean(0)
        t = math.radians(deg); kx = np.array([[0, -ax[2], ax[1]], [ax[2], 0, -ax[0]], [-ax[1], ax[0], 0]])
        R = np.eye(3) + math.sin(t) * kx + (1 - math.cos(t)) * kx @ kx
        P[sel] = (P[sel] - c) @ R.T + c; N[sel] = N[sel] @ R.T
        if T is not None: T[sel, :3] = T[sel, :3] @ R.T
        print(s, 'turned', int(sel.sum()), 'vertices', deg, 'deg about', ax.round(3), 'through', c.round(3))
    pa = j['accessors'][at['POSITION']]; pa['min'] = P.min(0).tolist(); pa['max'] = P.max(0).tolist()
# lighten the fist image
ti = j['materials'][mat]['pbrMetallicRoughness']['baseColorTexture']['index']; im = j['images'][j['textures'][ti]['source']]
views = [bytes(d[b0 + v.get('byteOffset', 0): b0 + v.get('byteOffset', 0) + v['byteLength']]) for v in j['bufferViews']]
pic = Image.open(io.BytesIO(views[im['bufferView']])); mode = pic.mode
a = np.asarray(pic.convert('RGBA')).astype(np.float32) / 255; print('fist image mean before', a[..., :3].mean((0, 1)).round(3))
a[..., :3] = 1 - (1 - a[..., :3]) * (1 - light); print('after', a[..., :3].mean((0, 1)).round(3))
out = Image.fromarray((a * 255 + 0.5).astype(np.uint8), 'RGBA').convert(mode if mode in ('RGB', 'RGBA') else 'RGBA')
bio = io.BytesIO(); out.save(bio, 'PNG', optimize=True); views[im['bufferView']] = bio.getvalue()
blob = bytearray(); nv = []
for v, data in zip(j['bufferViews'], views):
    while len(blob) % 8: blob.append(0)
    v = dict(v); v['byteOffset'] = len(blob); v['byteLength'] = len(data); blob += data; nv.append(v)
while len(blob) % 4: blob.append(0)
j['bufferViews'] = nv; j['buffers'] = [{'byteLength': len(blob)}]
js = json.dumps(j, separators=(',', ':')).encode(); js += b' ' * ((4 - len(js) % 4) % 4)
open(dst, 'wb').write(struct.pack('<III', 0x46546C67, 2, 28 + len(js) + len(blob)) + struct.pack('<I', len(js)) + b'JSON' + js + struct.pack('<I', len(blob)) + b'BIN\x00' + blob)
print('wrote', dst)
