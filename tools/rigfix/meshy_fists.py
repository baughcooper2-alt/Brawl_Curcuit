# Close Darwin's hands in clips baked by animate.py on the Meshy model (tools/anim/darwin_meshy.py bakes them open).
#
#     python meshy_fists.py <in.glb> <out.glb> <fist clip> <clip> [<clip> ...]
#
# Every finger node (thumb / index / middle / ring / pinky, either hand) of each named clip is held, the whole clip long,
# at its rotation in the first frame of <fist clip> (Darwin_Jab1: the old clips were retargeted with the fingers shut, by
# meshy_swap.py). The clip's own finger channels are dropped. Everything else in the GLB is left as it is; the new keys
# go on the end of the binary buffer, which is then packed again (only what is still used: add_clips.py leaves a replaced
# clip's keys behind).
import json, struct, sys
import numpy as np

FINGERS = ("thumb", "index", "middle", "ring", "pinky")


def load(p):
    d = open(p, 'rb').read()
    n = struct.unpack('<I', d[12:16])[0]
    j = json.loads(d[20:20 + n])
    o = 20 + n
    bl = struct.unpack('<I', d[o:o + 4])[0]
    return j, bytearray(d[o + 8:o + 8 + bl])


def compact(j, b):
    """Only the accessors and buffer views something still uses, packed again (add_clips.py leaves a replaced clip's
    keys in the buffer, and this script drops the clips' own finger keys)."""
    used = set()
    for m in j.get('meshes', []):
        for pr in m['primitives']:
            used.update(pr['attributes'].values())
            if 'indices' in pr: used.add(pr['indices'])
            for t in pr.get('targets', []): used.update(t.values())
    for s in j.get('skins', []):
        if 'inverseBindMatrices' in s: used.add(s['inverseBindMatrices'])
    for a in j.get('animations', []):
        for s in a['samplers']: used.update((s['input'], s['output']))
    amap = {o: n for n, o in enumerate(sorted(used))}
    j['accessors'] = [j['accessors'][o] for o in sorted(used)]
    for m in j.get('meshes', []):
        for pr in m['primitives']:
            pr['attributes'] = {k: amap[v] for k, v in pr['attributes'].items()}
            if 'indices' in pr: pr['indices'] = amap[pr['indices']]
            if 'targets' in pr: pr['targets'] = [{k: amap[v] for k, v in t.items()} for t in pr['targets']]
    for s in j.get('skins', []):
        if 'inverseBindMatrices' in s: s['inverseBindMatrices'] = amap[s['inverseBindMatrices']]
    for a in j.get('animations', []):
        for s in a['samplers']: s['input'], s['output'] = amap[s['input']], amap[s['output']]
    views = sorted({a['bufferView'] for a in j['accessors'] if 'bufferView' in a} |
                   {im['bufferView'] for im in j.get('images', []) if 'bufferView' in im})
    out, vmap, nv = bytearray(), {}, []
    for o in views:
        v = dict(j['bufferViews'][o]); s = v.get('byteOffset', 0)
        while len(out) % 4: out.append(0)
        out.extend(b[s:s + v['byteLength']]); v['byteOffset'] = len(out) - v['byteLength']
        vmap[o] = len(nv); nv.append(v)
    j['bufferViews'] = nv
    for a in j['accessors']:
        if 'bufferView' in a: a['bufferView'] = vmap[a['bufferView']]
    for im in j.get('images', []):
        if 'bufferView' in im: im['bufferView'] = vmap[im['bufferView']]
    return out


def save(p, j, b):
    b = compact(j, b)
    while len(b) % 4: b.append(0)
    j['buffers'][0]['byteLength'] = len(b)
    js = json.dumps(j, separators=(',', ':')).encode()
    js += b' ' * (-len(js) % 4)
    with open(p, 'wb') as f:
        f.write(struct.pack('<III', 0x46546C67, 2, 12 + 8 + len(js) + 8 + len(b)))
        f.write(struct.pack('<II', len(js), 0x4E4F534A)); f.write(js)
        f.write(struct.pack('<II', len(b), 0x004E4942)); f.write(bytes(b))


def read(j, b, ai):
    a = j['accessors'][ai]; v = j['bufferViews'][a['bufferView']]
    n = {'SCALAR': 1, 'VEC3': 3, 'VEC4': 4}[a['type']]
    assert a['componentType'] == 5126 and 'byteStride' not in v
    o = v.get('byteOffset', 0) + a.get('byteOffset', 0)
    return np.frombuffer(bytes(b[o:o + a['count'] * n * 4]), dtype='<f4').reshape(a['count'], n)


def add(j, b, arr, typ):
    while len(b) % 4: b.append(0)
    arr = np.ascontiguousarray(arr, dtype='<f4')
    j['bufferViews'].append({'buffer': 0, 'byteOffset': len(b), 'byteLength': arr.nbytes})
    b.extend(arr.tobytes())
    acc = {'bufferView': len(j['bufferViews']) - 1, 'componentType': 5126, 'count': len(arr), 'type': typ}
    if typ == 'SCALAR': acc['min'], acc['max'] = [float(arr.min())], [float(arr.max())]
    j['accessors'].append(acc)
    return len(j['accessors']) - 1


def main(src, dst, fist_clip, *clips):
    assert clips, 'name the clips to close the hands in'
    j, b = load(src)
    names = [n.get('name', '') for n in j['nodes']]
    finger = {i for i, n in enumerate(names) if n.split('.')[0].rstrip('0123456789') in FINGERS}
    anims = {a['name']: a for a in j['animations']}
    fa = anims[fist_clip]
    fist = {}
    for ch in fa['channels']:
        if ch['target']['path'] == 'rotation' and ch['target']['node'] in finger:
            fist[ch['target']['node']] = read(j, b, fa['samplers'][ch['sampler']]['output'])[0]
    assert fist, '%s has no finger rotations' % fist_clip
    for name in clips:
        a = anims[name]
        t = np.concatenate([read(j, b, s['input'])[:, 0] for s in a['samplers']])
        times = add(j, b, np.array([[t.min()], [t.max()]]), 'SCALAR')
        keep = [c for c in a['channels'] if c['target']['node'] not in finger]
        a['samplers'] = [a['samplers'][c['sampler']] for c in keep]  # (no sampler left without a channel)
        a['channels'] = [dict(c, sampler=k) for k, c in enumerate(keep)]
        for node, q in sorted(fist.items()):
            a['samplers'].append({'input': times, 'output': add(j, b, np.array([q, q]), 'VEC4'), 'interpolation': 'LINEAR'})
            a['channels'].append({'sampler': len(a['samplers']) - 1, 'target': {'node': node, 'path': 'rotation'}})
        print('%-22s fists on %d finger bones' % (name, len(fist)))
    save(dst, j, b)


if __name__ == '__main__':
    main(*sys.argv[1:])
