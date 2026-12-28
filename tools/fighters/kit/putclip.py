"""Puts single clips from a fresh bake into a fighter's finished model, leaving everything else in it as it is.

    python putclip.py <finished.glb> <fresh bake.glb> <out.glb> <Clip_Name|all> [...] [--bones index,middle,...]

--bones: only the bones whose names start so (her fingers, say); the rest of the clip stays the finished one.
Bones are matched by name. The mesh, the face, the other clips and their order do not change."""
import json, struct, sys

SIZE, WIDE = {5120: 1, 5121: 1, 5122: 2, 5123: 2, 5125: 4, 5126: 4}, {'SCALAR': 1, 'VEC2': 2, 'VEC3': 3, 'VEC4': 4, 'MAT4': 16}


def load(path):
    d = open(path, 'rb').read()
    n = struct.unpack('<I', d[12:16])[0]
    return json.loads(d[20:20 + n]), bytearray(d[28 + n:28 + n + struct.unpack('<I', d[20 + n:24 + n])[0]])


def raw(j, b, i):
    a = j['accessors'][i]; v = j['bufferViews'][a['bufferView']]
    size = SIZE[a['componentType']] * WIDE[a['type']]
    if v.get('byteStride', size) != size: raise SystemExit('putclip: interleaved keys are not handled')
    o = v.get('byteOffset', 0) + a.get('byteOffset', 0)
    return bytes(b[o:o + a['count'] * size])


def put(j, b, dj, db, name, only=None):
    old = next(a for a in j['animations'] if a['name'] == name)
    new = next(a for a in dj['animations'] if a['name'] == name)
    at = {n.get('name'): i for i, n in enumerate(j['nodes'])}
    made = {}
    chans = [c for c in new['channels'] if not only or dj['nodes'][c['target']['node']]['name'].startswith(only)]

    def take(i):
        if i not in made:
            data = raw(dj, db, i)
            b.extend(b'\0' * (-len(b) % 4))
            j['bufferViews'].append({'buffer': 0, 'byteOffset': len(b), 'byteLength': len(data)})
            b.extend(data)
            a = {k: v for k, v in dj['accessors'][i].items() if k != 'byteOffset'}
            a['bufferView'] = len(j['bufferViews']) - 1
            j['accessors'].append(a)
            made[i] = len(j['accessors']) - 1
        return made[i]
    mine = {(at[dj['nodes'][c['target']['node']]['name']], c['target']['path']) for c in chans}
    kept = [c for c in old['channels'] if (c['target']['node'], c['target']['path']) not in mine]      # (what only the finished model has: its face)
    ss = [dict(old['samplers'][c['sampler']]) for c in kept]
    cs = [dict(c, sampler=i) for i, c in enumerate(kept)]
    for c in chans:
        s = new['samplers'][c['sampler']]
        ss.append(dict(s, input=take(s['input']), output=take(s['output'])))
        cs.append({'sampler': len(ss) - 1, 'target': dict(c['target'], node=at[dj['nodes'][c['target']['node']]['name']])})
    old['samplers'], old['channels'] = ss, cs
    print(name, len(chans), 'channels put in,', len(kept), 'kept')


def save(path, j, b):
    # what nothing points at any more goes
    used = set()
    def walk(o, key=None):
        if isinstance(o, dict):
            for k, v in o.items(): walk(v, k)
        elif isinstance(o, list):
            for v in o: walk(v, key)
        elif isinstance(o, int) and key in ACC: used.add(o)
    ACC = {'input', 'output', 'indices', 'inverseBindMatrices'}
    walk(j.get('skins')); walk([a['samplers'] for a in j['animations']])
    for m in j['meshes']:
        for p in m['primitives']:
            used.update(p['attributes'].values()); used.update(i for q in p.get('targets', []) for i in q.values())
            if 'indices' in p: used.add(p['indices'])
    keep = sorted(used); to = {o: i for i, o in enumerate(keep)}
    for s in j.get('skins', []):
        if 'inverseBindMatrices' in s: s['inverseBindMatrices'] = to[s['inverseBindMatrices']]
    for a in j['animations']:
        for s in a['samplers']: s['input'], s['output'] = to[s['input']], to[s['output']]
    for m in j['meshes']:
        for p in m['primitives']:
            p['attributes'] = {k: to[v] for k, v in p['attributes'].items()}
            if 'targets' in p: p['targets'] = [{k: to[v] for k, v in q.items()} for q in p['targets']]
            if 'indices' in p: p['indices'] = to[p['indices']]
    j['accessors'] = [j['accessors'][i] for i in keep]
    holders = [a for a in j['accessors']] + [a['sparse'][k] for a in j['accessors'] if 'sparse' in a for k in ('indices', 'values')] + [i for i in j.get('images', []) if 'bufferView' in i]
    views = sorted({h['bufferView'] for h in holders if 'bufferView' in h}); at = {o: i for i, o in enumerate(views)}
    out, vs = bytearray(), []
    for i in views:
        v = j['bufferViews'][i]; o = v.get('byteOffset', 0)
        out.extend(b'\0' * (-len(out) % 4))
        vs.append(dict(v, byteOffset=len(out))); out.extend(b[o:o + v['byteLength']])
    for h in holders:
        if 'bufferView' in h: h['bufferView'] = at[h['bufferView']]
    j['bufferViews'], b = vs, out
    b.extend(b'\0' * (-len(b) % 4))
    j['buffers'][0]['byteLength'] = len(b)
    t = json.dumps(j, separators=(',', ':'), ensure_ascii=False).encode()
    t += b' ' * (-len(t) % 4)
    open(path, 'wb').write(struct.pack('<4sII', b'glTF', 2, 28 + len(t) + len(b)) + struct.pack('<I4s', len(t), b'JSON') + t + struct.pack('<I4s', len(b), b'BIN\0') + b)


if __name__ == '__main__':
    args = sys.argv[1:]; only = None
    if '--bones' in args:
        i = args.index('--bones'); only = tuple(args[i + 1].split(',')); del args[i:i + 2]
    (j, b), (dj, db) = load(args[0]), load(args[1])
    have = {a['name'] for a in j['animations']}
    clips = [a['name'] for a in dj['animations'] if a['name'] in have] if args[3:] == ['all'] else args[3:]
    for clip in clips: put(j, b, dj, db, clip, only)
    save(args[2], j, b)
