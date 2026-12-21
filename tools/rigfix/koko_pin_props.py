# Koko v5 (monkey-fighter-v5.blend): the stand-in clips retargeted from the old Koko model animate only his body bones.
# His blasters (gun.l/r) and ammo clips (Clip.L/R) are root-relative bones in the v5 rig (socket switching baked in), so
# without keys they'd hang in the air. This gives every such clip: the idle's first-frame pose for every bone it doesn't
# key (servo arms, pack, jaws, fingers...), the blasters held in the claws (Socket_Claw.L/R, the rig's default "C/C"), and
# the ammo clips in their pouches (Socket_Pouch.L/R).
#
#     python -I koko_pin_props.py <in.glb> <out.glb> <idle clip> <clip prefix>
import json, struct, sys, os
import numpy as np
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from darwin_rig_v3 import save
import meshy_retarget as M

src, dst, idle_name, prefix = sys.argv[1:5]
j, b = M.load(src)
b = bytearray(b)


def acc(i):
    a = j['accessors'][i]; v = j['bufferViews'][a['bufferView']]
    o = v.get('byteOffset', 0) + a.get('byteOffset', 0)
    k = {'SCALAR': 1, 'VEC3': 3, 'VEC4': 4}[a['type']]
    return np.frombuffer(bytes(b[o:o + 4 * k * a['count']]), dtype='<f4').reshape(a['count'], k).astype(float)


def add(arr, typ, mm=False):
    arr = np.ascontiguousarray(arr, np.float32)
    while len(b) % 4: b.append(0)
    o = len(b); b.extend(arr.tobytes())
    j['bufferViews'].append({'buffer': 0, 'byteOffset': o, 'byteLength': arr.nbytes})
    a = {'bufferView': len(j['bufferViews']) - 1, 'componentType': 5126, 'count': int(arr.shape[0]), 'type': typ}
    if mm: a['min'] = arr.min(0).tolist(); a['max'] = arr.max(0).tolist()
    j['accessors'].append(a)
    return len(j['accessors']) - 1


def qm(q):
    x, y, z, w = q / np.linalg.norm(q)
    return np.array([[1 - 2 * (y * y + z * z), 2 * (x * y - z * w), 2 * (x * z + y * w)],
                     [2 * (x * y + z * w), 1 - 2 * (x * x + z * z), 2 * (y * z - x * w)],
                     [2 * (x * z - y * w), 2 * (y * z + x * w), 1 - 2 * (x * x + y * y)]])


def mq(m):
    t = np.trace(m)
    if t > 0:
        s = 0.5 / np.sqrt(t + 1); return np.array([(m[2, 1] - m[1, 2]) * s, (m[0, 2] - m[2, 0]) * s, (m[1, 0] - m[0, 1]) * s, 0.25 / s])
    i = int(np.argmax(np.diag(m)))
    if i == 0:
        s = 2 * np.sqrt(1 + m[0, 0] - m[1, 1] - m[2, 2]); return np.array([0.25 * s, (m[0, 1] + m[1, 0]) / s, (m[0, 2] + m[2, 0]) / s, (m[2, 1] - m[1, 2]) / s])
    if i == 1:
        s = 2 * np.sqrt(1 + m[1, 1] - m[0, 0] - m[2, 2]); return np.array([(m[0, 1] + m[1, 0]) / s, 0.25 * s, (m[1, 2] + m[2, 1]) / s, (m[0, 2] - m[2, 0]) / s])
    s = 2 * np.sqrt(1 + m[2, 2] - m[0, 0] - m[1, 1]); return np.array([(m[0, 2] + m[2, 0]) / s, (m[1, 2] + m[2, 1]) / s, 0.25 * s, (m[1, 0] - m[0, 1]) / s])


def trs(t, r, s):
    m = np.eye(4); m[:3, :3] = qm(r) * s; m[:3, 3] = t; return m


nodes = j['nodes']
idx = {n.get('name'): i for i, n in enumerate(nodes)}
par = {}
for i, n in enumerate(nodes):
    for c in n.get('children', []): par[c] = i
base = {i: {'translation': np.array(n.get('translation', [0, 0, 0]), float), 'rotation': np.array(n.get('rotation', [0, 0, 0, 1]), float),
            'scale': np.array(n.get('scale', [1, 1, 1]), float)} for i, n in enumerate(nodes)}
idle = next(a for a in j['animations'] if a['name'] == idle_name)
pose0 = {}
for c in idle['channels']:
    pose0[(c['target']['node'], c['target']['path'])] = acc(idle['samplers'][c['sampler']]['output'])[0]
PIN = {'gun.l': 'Socket_Claw.L', 'gun.r': 'Socket_Claw.R', 'Clip.L': 'Socket_Pouch.L', 'Clip.R': 'Socket_Pouch.R'}


def world(i, local, cache):
    if i in cache: return cache[i]
    m = trs(*local(i))
    if i in par: m = world(par[i], local, cache) @ m
    cache[i] = m; return m


done = 0
for an in j['animations']:
    if not an['name'].startswith(prefix): continue
    have = {(c['target']['node'], c['target']['path']): an['samplers'][c['sampler']] for c in an['channels']}
    # (the clip's densest key times: a constant two-key channel first would leave the blasters on two keys)
    times = acc(max(have.values(), key=lambda s: j['accessors'][s['input']]['count'])['input'])[:, 0]
    tmax = float(times[-1])
    tin = add(times.reshape(-1, 1), 'SCALAR', True)
    cin = add(np.array([[0.0], [tmax]]), 'SCALAR', True)
    vals = {}
    for key, s in have.items():
        ti = acc(s['input'])[:, 0]; vo = acc(s['output'])
        vals[key] = np.stack([np.interp(times, ti, vo[:, k]) for k in range(vo.shape[1])], 1)
    for f in range(len(times)):
        def local(i):
            out = []
            for p in ('translation', 'rotation', 'scale'):
                v = vals.get((i, p)); out.append(v[f] if v is not None else pose0.get((i, p), base[i][p]))
            return out
        cache = {}
        for g, sock in PIN.items():
            gi, si = idx[g], idx[sock]
            pw = world(par[gi], local, cache) if gi in par else np.eye(4)
            L = np.linalg.inv(pw) @ world(si, local, cache)
            sc = np.linalg.norm(L[:3, :3], axis=0)
            for p, v in (('translation', L[:3, 3]), ('rotation', mq(L[:3, :3] / sc)), ('scale', sc)):
                vals.setdefault(('pin', gi, p), []).append(v)
    for g in PIN:
        gi = idx[g]
        for p, typ in (('translation', 'VEC3'), ('rotation', 'VEC4'), ('scale', 'VEC3')):
            arr = np.array(vals[('pin', gi, p)])
            if p == 'rotation':
                for k in range(1, len(arr)):
                    if np.dot(arr[k], arr[k - 1]) < 0: arr[k] = -arr[k]
            an['channels'] = [c for c in an['channels'] if not (c['target']['node'] == gi and c['target']['path'] == p)]
            an['samplers'].append({'input': tin, 'output': add(arr, typ), 'interpolation': 'LINEAR'})
            an['channels'].append({'sampler': len(an['samplers']) - 1, 'target': {'node': gi, 'path': p}})
    pinned = {idx[g] for g in PIN}
    for (ni, p), v in pose0.items():
        if (ni, p) in have or ni in pinned or p not in ('translation', 'rotation', 'scale'): continue
        an['samplers'].append({'input': cin, 'output': add(np.array([v, v]), 'VEC4' if p == 'rotation' else 'VEC3'), 'interpolation': 'LINEAR'})
        an['channels'].append({'sampler': len(an['samplers']) - 1, 'target': {'node': ni, 'path': p}})
    done += 1
save(j, b, dst)
print('pinned', done, 'clips')
