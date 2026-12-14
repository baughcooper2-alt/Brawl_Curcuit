# python -I write_weights.py <in.glb> <weights.json> <out.glb>
# Write smooth_tears.py's new top-4 weights into the body mesh's JOINTS_0 / WEIGHTS_0, in place (same byte size).
# Vertex i = the i-th vertex of mesh 0's primitives laid end to end (Blender's import order, checked).
import json, struct, sys
import numpy as np
src, wj, dst = sys.argv[1:4]
d = bytearray(open(src, 'rb').read()); n = struct.unpack('<I', d[12:16])[0]; j = json.loads(bytes(d[20:20 + n])); b0 = 20 + n + 8
DT = {5121: np.uint8, 5123: np.uint16, 5125: np.uint32, 5126: np.float32}
def view(ai):
    a = j['accessors'][ai]; v = j['bufferViews'][a['bufferView']]; dt = np.dtype(DT[a['componentType']])
    assert v.get('byteStride', dt.itemsize * 4) == dt.itemsize * 4, 'interleaved'
    off = b0 + v.get('byteOffset', 0) + a.get('byteOffset', 0)
    return np.frombuffer(d, dt, a['count'] * 4, off).reshape(-1, 4), a
skin = j['skins'][0]; jname = [j['nodes'][k].get('name') for k in skin['joints']]
prims = j['meshes'][0]['primitives']; starts = np.cumsum([0] + [j['accessors'][p['attributes']['POSITION']]['count'] for p in prims])
W = json.load(open(wj)); done = 0
for vi, wd in zip(W['vertices'], W['weights']):
    pi = int(np.searchsorted(starts, vi, 'right') - 1); li = vi - starts[pi]; pr = prims[pi]['attributes']
    J, _ = view(pr['JOINTS_0']); Wt, wa = view(pr['WEIGHTS_0'])
    items = sorted(wd.items(), key=lambda kv: -kv[1])[:4]
    js = [jname.index(k) for k, _ in items] + [0] * (4 - len(items)); ws = [w for _, w in items] + [0.0] * (4 - len(items))
    J.setflags(write=True); Wt.setflags(write=True)
    J[li] = js
    if Wt.dtype == np.float32: Wt[li] = np.array(ws) / sum(ws)
    else:
        mx = np.iinfo(Wt.dtype).max; q = np.round(np.array(ws) / sum(ws) * mx).astype(int); q[0] += mx - q.sum(); Wt[li] = q
    done += 1
open(dst, 'wb').write(d); print('wrote', dst, 'vertices', done)
