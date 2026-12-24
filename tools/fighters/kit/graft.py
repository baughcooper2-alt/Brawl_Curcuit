"""Put a new body on a fighter that already moves: the finished mesh goes into the old GLB, whose skeleton, rest pose and
clips stay as they are, byte for byte.  Also reads a GLB's joints (`joints`) so a sculpt can be built round them."""
import json
import struct

import numpy as np

KIND = {'SCALAR': 1, 'VEC2': 2, 'VEC3': 3, 'VEC4': 4, 'MAT4': 16}
TYPE = {5126: '<f4', 5121: 'u1', 5123: '<u2', 5125: '<u4'}


class Glb:
    def __init__(self, path):
        b = open(path, 'rb').read()
        n = struct.unpack('<I', b[12:16])[0]
        self.g, self.b = json.loads(b[20:20 + n]), b[28 + n:]

    def acc(self, i):
        a = self.g['accessors'][i]
        v = self.g['bufferViews'][a['bufferView']]
        k = KIND[a['type']]
        o = v.get('byteOffset', 0) + a.get('byteOffset', 0)
        t = np.dtype(TYPE[a['componentType']])
        s = v.get('byteStride', 0)
        if s and s != t.itemsize * k:
            r = np.frombuffer(self.b, 'u1', s * (a['count'] - 1) + t.itemsize * k, o)
            r = np.stack([r[j * s:j * s + t.itemsize * k] for j in range(a['count'])])
            return np.frombuffer(r.tobytes(), t).reshape(-1, k)
        return np.frombuffer(self.b, t, a['count'] * k, o).reshape(-1, k)

    def joints(self, skin=0):
        """{name: 4x4 rest matrix} in the order of the skin's joints (glTF axes: y up, facing +z)."""
        s = self.g['skins'][skin]
        ib = self.acc(s['inverseBindMatrices']).reshape(-1, 4, 4).transpose(0, 2, 1).astype(float)
        return {self.g['nodes'][j]['name']: np.linalg.inv(m) for j, m in zip(s['joints'], ib)}

    def parents(self):
        n = self.g['nodes']
        return {n[c]['name']: x['name'] for x in n for c in x.get('children', [])}


def _pack(chunks, g, data, target=None):
    while len(chunks) % 4:
        chunks.append(0)
    v = {'buffer': 0, 'byteOffset': len(chunks), 'byteLength': len(data)}
    if target:
        v['target'] = target
    chunks.extend(data)
    g['bufferViews'].append(v)
    return len(g['bufferViews']) - 1


def graft(src, dst, name, p, n, uv, w, f, images, keep=()):
    """p, n: kit axes (z up, facing -y), one row a corner; uv: v up; w: weights over the skin's joints; f: triangles.
    images: base colour, normal, occlusion/roughness/metal PNGs. Every mesh but those named in `keep` goes."""
    G = Glb(src)
    g = G.g
    p, n = (np.stack([a[:, 0], a[:, 2], -a[:, 1]], 1).astype('<f4') for a in (np.asarray(p, float), np.asarray(n, float)))
    uv = np.stack([uv[:, 0], 1 - uv[:, 1]], 1).astype('<f4')
    order = np.argsort(-w, 1)[:, :4]
    ww = np.take_along_axis(w, order, 1)
    ww = np.where(ww < 0.01, 0, ww)
    ww = (ww / ww.sum(1, keepdims=True)).astype('<f4')
    order = np.where(ww > 0, order, 0).astype('<u2')
    # corners alike in everything become one vertex
    key = np.concatenate([np.round(p * 1e5), np.round(n * 200), np.round(uv * 16384)], 1).astype(np.int64)
    _, first, inv = np.unique(key, axis=0, return_index=True, return_inverse=True)
    inv = inv.reshape(-1)
    f = inv[f]
    f = f[(f[:, 0] != f[:, 1]) & (f[:, 1] != f[:, 2]) & (f[:, 0] != f[:, 2])]
    p, n, uv, ww, order = (a[first] for a in (p, n, uv, ww, order))
    # out with the old
    dead = [i for i, x in enumerate(g['nodes']) if 'mesh' in x and x['name'] not in keep]
    first_dead = next(i for i in dead if 'skin' in g['nodes'][i])
    dead = [first_dead] + [i for i in dead if i != first_dead]
    skin = g['nodes'][first_dead]['skin']
    for i in dead[1:]:
        del g['nodes'][i]['mesh']
        g['nodes'][i].pop('skin', None)
        for x in g['nodes'] + g['scenes']:
            for k in ('children', 'nodes'):
                if i in x.get(k, []):
                    x[k] = [c for c in x[k] if c != i]
                    if not x[k]:
                        del x[k]
    used_m = {x['mesh'] for i, x in enumerate(g['nodes']) if 'mesh' in x and i != first_dead}
    B = bytearray(G.b)
    acc = []
    for a, t, target in ((p, 'VEC3', 34962), (n, 'VEC3', 34962), (uv, 'VEC2', 34962), (order, 'VEC4', 34962), (ww, 'VEC4', 34962), (f.reshape(-1, 1).astype('<u4'), 'SCALAR', 34963)):
        d = {'bufferView': _pack(B, g, a.tobytes(), target), 'componentType': {'f': 5126, 'u': 5125 if a.itemsize == 4 else 5123}[a.dtype.kind], 'count': len(a), 'type': t}
        if a is p:
            d['min'], d['max'] = p.min(0).tolist(), p.max(0).tolist()
        g['accessors'].append(d)
        acc.append(len(g['accessors']) - 1)
    g.setdefault('samplers', []).append({'magFilter': 9729, 'minFilter': 9987})
    tex = []
    for im, s in zip(images, ('basecolor', 'normal', 'orm')):
        g.setdefault('images', []).append({'bufferView': _pack(B, g, im), 'mimeType': 'image/png', 'name': name.lower() + '_' + s})
        g.setdefault('textures', []).append({'sampler': len(g['samplers']) - 1, 'source': len(g['images']) - 1})
        tex.append(len(g['textures']) - 1)
    g.setdefault('materials', []).append({'name': name + '_Body', 'doubleSided': False, 'normalTexture': {'index': tex[1]}, 'occlusionTexture': {'index': tex[2]},
                                          'pbrMetallicRoughness': {'baseColorTexture': {'index': tex[0]}, 'metallicRoughnessTexture': {'index': tex[2]}, 'metallicFactor': 1.0, 'roughnessFactor': 1.0}})
    g['meshes'].append({'name': name, 'primitives': [{'attributes': dict(zip(('POSITION', 'NORMAL', 'TEXCOORD_0', 'JOINTS_0', 'WEIGHTS_0'), acc[:5])), 'indices': acc[5],
                                                      'material': len(g['materials']) - 1}]})
    x = g['nodes'][first_dead]
    x['mesh'], x['skin'], x['name'] = len(g['meshes']) - 1, skin, name
    x.pop('weights', None)
    sweep(g, B, used_m | {x['mesh']}, dst)


def sweep(g, B, meshes, dst):
    """Drop the meshes, materials, pictures and data nothing uses any more, and write the GLB."""
    def renumber(key, used):
        used = sorted(used)
        new = {o: i for i, o in enumerate(used)}
        g[key] = [g[key][o] for o in used]
        return new
    m = renumber('meshes', meshes)
    for x in g['nodes']:
        if 'mesh' in x:
            x['mesh'] = m[x['mesh']]
    prims = [p for x in g['meshes'] for p in x['primitives']]
    mm = renumber('materials', {p['material'] for p in prims if 'material' in p})
    for p in prims:
        if 'material' in p:
            p['material'] = mm[p['material']]
    refs = []
    def walk(o):
        if isinstance(o, dict):
            for k, v in o.items():
                if k.endswith('Texture') and isinstance(v, dict) and 'index' in v:
                    refs.append(v)
                walk(v)
        elif isinstance(o, list):
            for v in o:
                walk(v)
    walk(g['materials'])
    if refs:
        t = renumber('textures', {r['index'] for r in refs})
        for r in refs:
            r['index'] = t[r['index']]
        im = renumber('images', {x['source'] for x in g['textures']})
        for x in g['textures']:
            x['source'] = im[x['source']]
    else:
        g.pop('textures', None), g.pop('images', None)
    slots = [(p['attributes'], k) for p in prims for k in p['attributes']] + [(p, 'indices') for p in prims if 'indices' in p]
    slots += [(t, k) for p in prims for t in p.get('targets', []) for k in t]
    slots += [(s, k) for a in g.get('animations', []) for s in a['samplers'] for k in ('input', 'output')] + [(s, 'inverseBindMatrices') for s in g['skins']]
    ac = renumber('accessors', {o[k] for o, k in slots})
    done = set()
    for o, k in slots:
        if (id(o), k) not in done:
            done.add((id(o), k))
            o[k] = ac[o[k]]
    vs = [(a, 'bufferView') for a in g['accessors'] if 'bufferView' in a] + [(i, 'bufferView') for i in g.get('images', []) if 'bufferView' in i]
    vs += [(a['sparse'][k], 'bufferView') for a in g['accessors'] if 'sparse' in a for k in ('indices', 'values')]                    # (face.py's shapes)
    bv = renumber('bufferViews', {o[k] for o, k in vs})
    for o, k in vs:
        o[k] = bv[o[k]]
    out = bytearray()
    for v in g['bufferViews']:
        while len(out) % 4:
            out.append(0)
        a = v.get('byteOffset', 0)
        v['byteOffset'] = len(out)
        out += B[a:a + v['byteLength']]
    while len(out) % 4:
        out.append(0)
    g['buffers'] = [{'byteLength': len(out)}]
    js = json.dumps(g, separators=(',', ':'), ensure_ascii=False).encode()
    js += b' ' * (-len(js) % 4)
    open(dst, 'wb').write(struct.pack('<4sIIII', b'glTF', 2, 28 + len(js) + len(out), len(js), 0x4E4F534A) + js + struct.pack('<II', len(out), 0x004E4942) + bytes(out))
