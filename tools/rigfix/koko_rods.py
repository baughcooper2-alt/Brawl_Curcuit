"""Koko's pistons, long enough for their stroke: `python koko_rods.py <in.glb> <out.glb>`.

Each backpack arm has two rods that slide 0.18 m out of their sleeves (SERVO_SLIDE in tools/anim/koko_moveset.py), but the
rods were only 0.14-0.16 m long, so at full reach the claw came apart from its arm. This moves the hidden end of each rod
further back down its sleeve; at rest it is still inside. Safe to run twice."""
import json, struct, sys
import numpy as np
LONG = {'ServoRod': 0.231, 'ServoRod2': 0.233}   # from the joint back to the hidden end, metres
b = bytearray(open(sys.argv[1], 'rb').read()); n = struct.unpack_from('<I', b, 12)[0]
j = json.loads(b[20:20 + n]); base = 28 + n
TYPES = {5121: 'u1', 5123: '<u2', 5125: '<u4', 5126: '<f4'}; WIDE = {'SCALAR': 1, 'VEC2': 2, 'VEC3': 3, 'VEC4': 4, 'MAT4': 16}
def view(i):
    a = j['accessors'][i]; v = j['bufferViews'][a['bufferView']]; t = np.dtype(TYPES[a['componentType']]); w = WIDE[a['type']]
    return np.ndarray((a['count'], w), t, b, base + v.get('byteOffset', 0) + a.get('byteOffset', 0), (v.get('byteStride', t.itemsize * w), t.itemsize))
for node in j['nodes']:
    if 'skin' not in node: continue
    skin = j['skins'][node['skin']]; inv = view(skin['inverseBindMatrices']).reshape(-1, 4, 4)
    names = [j['nodes'][k]['name'] for k in skin['joints']]
    for pr in j['meshes'][node['mesh']]['primitives']:
        at = pr['attributes']; P = view(at['POSITION']); J = view(at['JOINTS_0']); Wt = view(at['WEIGHTS_0'])
        top = J[np.arange(len(J)), Wt.argmax(1)]
        for k, name in enumerate(names):
            kind = name.split('.')[0].rstrip('LR_') if name.split('.')[0] not in LONG else name.split('.')[0]
            if kind not in LONG: continue
            on = np.where(top == k)[0]
            if not len(on): continue
            local = np.c_[P[on], np.ones(len(on))] @ inv[k]                  # (row vectors: glTF keeps matrices by column)
            far = local[:, 1] < local[:, 1].min() / 2; step = -LONG[kind] - local[:, 1].min()
            print(name, len(on), 'hidden end', round(float(local[:, 1].min()), 3), 'moved', round(float(step), 3), 'vertices', int(far.sum()))
            local[far, 1] += step
            P[on] = (local @ np.linalg.inv(inv[k]))[:, :3]
        a = j['accessors'][at['POSITION']]; lo, hi = P.min(0), P.max(0)
        assert (lo >= np.array(a['min']) - 1e-4).all() and (hi <= np.array(a['max']) + 1e-4).all()
open(sys.argv[2], 'wb').write(b)
