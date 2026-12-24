"""Bake a fighter's clips in several Blenders at once and write one GLB. The same file as animate.py's, sooner.

    cd tools/fighters/<fighter>; python3 ../kit/bake.py <fighter.blend> <out.glb>               every clip
    cd tools/fighters/<fighter>; python3 ../kit/bake.py <fighter.blend> <out.glb> Clip,Clip     only these, put into the file that's there
"""
import json
import os
import struct
import subprocess
import sys
import tempfile

PARTS = 3
HERE = os.path.dirname(os.path.abspath(__file__))
BLENDER = os.environ.get('BLENDER', '/Applications/Blender.app/Contents/MacOS/Blender')
sys.path[:0] = [os.getcwd(), HERE]


def read(path):
    b = open(path, 'rb').read()
    n = struct.unpack('<I', b[12:16])[0]
    return json.loads(b[20:20 + n]), bytearray(b[28 + n:])


def add(G, B, G2, B2):
    """Appends the clips of the second file to the first. (Same model, so the same nodes.)"""
    assert [x.get('name') for x in G['nodes']] == [x.get('name') for x in G2['nodes']], 'the parts are not the same model'
    new = {}

    def accessor(i):
        if i not in new:
            a = dict(G2['accessors'][i])
            v = dict(G2['bufferViews'][a['bufferView']])
            data = B2[v.get('byteOffset', 0):v.get('byteOffset', 0) + v['byteLength']]
            B.extend(b'\0' * (-len(B) % 4))
            v['byteOffset'] = len(B)
            B.extend(data)
            G['bufferViews'].append(v)
            a['bufferView'] = len(G['bufferViews']) - 1
            G['accessors'].append(a)
            new[i] = len(G['accessors']) - 1
        return new[i]
    for c in G2['animations']:
        for s in c['samplers']:
            s['input'], s['output'] = accessor(s['input']), accessor(s['output'])
        G['animations'].append(c)


def pack(G, B):
    """The buffer again with only what's still used in it."""
    used = [s[k] for c in G['animations'] for s in c['samplers'] for k in ('input', 'output')]
    used += [i for m in G['meshes'] for p in m['primitives'] for i in [*p['attributes'].values(), p.get('indices')]] + [s.get('inverseBindMatrices') for s in G.get('skins', [])]
    acc = sorted({i for i in used if i is not None})
    views = sorted({G['accessors'][i]['bufferView'] for i in acc} | {i['bufferView'] for i in G.get('images', [])})
    out, at = bytearray(), {}
    for n, i in enumerate(views):
        v = G['bufferViews'][i]
        out.extend(b'\0' * (-len(out) % 4))
        o = v.get('byteOffset', 0)
        v['byteOffset'] = len(out)
        out.extend(B[o:o + v['byteLength']])
        at[i] = n
    G['bufferViews'] = [G['bufferViews'][i] for i in views]
    to = {i: n for n, i in enumerate(acc)}
    G['accessors'] = [G['accessors'][i] for i in acc]
    for x in [*G['accessors'], *G.get('images', [])]:
        x['bufferView'] = at[x['bufferView']]
    for c in G['animations']:
        for s in c['samplers']:
            s['input'], s['output'] = to[s['input']], to[s['output']]
    for m in G['meshes']:
        for p in m['primitives']:
            p['attributes'] = {k: to[i] for k, i in p['attributes'].items()}
            if 'indices' in p:
                p['indices'] = to[p['indices']]
    for s in G.get('skins', []):
        if 'inverseBindMatrices' in s:
            s['inverseBindMatrices'] = to[s['inverseBindMatrices']]
    return out


def main():
    blend, out, only = sys.argv[1], sys.argv[2], sys.argv[3].split(',') if len(sys.argv) > 3 else None
    from acts import C
    from clips import CLIPS
    clips = {**CLIPS, **C}
    jobs = [[] for _ in range(min(PARTS, len(only or clips)))]
    for n in sorted(only or clips, key=lambda n: -clips[n][0]):
        min(jobs, key=lambda j: sum(clips[x][0] for x in j)).append(n)
    files = []
    with tempfile.TemporaryDirectory(dir=os.path.dirname(os.path.abspath(out))) as tmp:
        run = [subprocess.Popen([BLENDER, '-b', '--python-exit-code', '1', '--python', os.path.join(HERE, 'animate.py'), '--', blend, f'{tmp}/{i}.glb', ','.join(j)], stdout=open(f'{tmp}/{i}.log', 'w'), stderr=subprocess.STDOUT) for i, j in enumerate(jobs)]
        for i, r in enumerate(run):
            if r.wait():
                sys.exit(open(f'{tmp}/{i}.log').read()[-3000:])
        for i in range(len(jobs)):
            print(''.join(x for x in open(f'{tmp}/{i}.log') if x.startswith('[clip]')), end='')
            files.append(read(f'{tmp}/{i}.glb'))
    if only:
        files.insert(0, read(out))
        files[0][0]['animations'] = [c for c in files[0][0]['animations'] if c['name'] not in only]
    (G, B), *rest = files
    for f in rest:
        add(G, B, *f)
    order = list(clips)
    G['animations'] = sorted((c for c in G['animations'] if c['name'] in clips), key=lambda c: order.index(c['name']))
    B = pack(G, B)
    B.extend(b'\0' * (-len(B) % 4))
    G['buffers'][0]['byteLength'] = len(B)
    j = json.dumps(G, separators=(',', ':')).encode()
    j += b' ' * (-len(j) % 4)
    with open(out, 'wb') as f:
        f.write(struct.pack('<III', 0x46546C67, 2, 28 + len(j) + len(B)) + struct.pack('<II', len(j), 0x4E4F534A) + j + struct.pack('<II', len(B), 0x004E4942) + B)
    print('[done]', len(G['animations']), 'clips', os.path.getsize(out))


if __name__ == '__main__':
    main()
