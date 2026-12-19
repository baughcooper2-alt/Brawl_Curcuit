# Cut a piece out of a glb clip as a new clip of its own (resampled at 60 fps, starting at 0), keeping the original.
#     python -I split_clip.py <in.glb> <out.glb> <clip> <new name> <from frame> <to frame> [<clip> <new> <from> <to>]...
# (Koko's down special: one 82-frame clip holding the 60-frame reload and the 22-frame shockwave tap.)
import sys, os
import numpy as np
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from darwin_rig_v3 import save
import meshy_retarget as M

src, dst = sys.argv[1:3]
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


args = sys.argv[3:]
for k in range(0, len(args), 4):
    name, new, f0, f1 = args[k], args[k + 1], int(args[k + 2]), int(args[k + 3])
    an = next(a for a in j['animations'] if a['name'] == name)
    t = np.arange(f0, f1 + 1) / 60.0
    tin = add((t - t[0]).reshape(-1, 1), 'SCALAR', True)
    out = {'name': new, 'samplers': [], 'channels': []}
    for c in an['channels']:
        s = an['samplers'][c['sampler']]
        ti = acc(s['input'])[:, 0]; vo = acc(s['output'])
        if vo.shape[0] != ti.shape[0]: continue  # (cubic: not handled)
        v = np.stack([np.interp(t, ti, vo[:, q]) for q in range(vo.shape[1])], 1)
        if c['target']['path'] == 'rotation': v /= np.linalg.norm(v, axis=1, keepdims=True)
        out['samplers'].append({'input': tin, 'output': add(v, {1: 'SCALAR', 3: 'VEC3', 4: 'VEC4'}[v.shape[1]]), 'interpolation': 'LINEAR'})
        out['channels'].append({'sampler': len(out['samplers']) - 1, 'target': dict(c['target'])})
    j['animations'] = [a for a in j['animations'] if a['name'] != new] + [out]
    print(new, f1 - f0, 'frames')
save(j, b, dst)
