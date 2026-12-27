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

PARTS = min(6, max(1, (os.cpu_count() or 4) - 2))
HERE = os.path.dirname(os.path.abspath(__file__))
BLENDER = os.environ.get('BLENDER', '/Applications/Blender.app/Contents/MacOS/Blender')
sys.path[:0] = [os.getcwd(), HERE]


def read(path):
    b = open(path, 'rb').read()
    n = struct.unpack('<I', b[12:16])[0]
    return json.loads(b[20:20 + n]), bytearray(b[28 + n:])


def add(G, B, G2, B2):
    """Appends the clips of the second file to the first, bone for bone by name. (The first may have more: a face, put on since.)"""
    to = {x.get('name'): i for i, x in enumerate(G['nodes'])}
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
        for h in c['channels']:
            h['target']['node'] = to[G2['nodes'][h['target']['node']]['name']]
        G['animations'].append(c)


def pack(G, B):
    """The buffer again with only what's still used in it."""
    used = [s[k] for c in G['animations'] for s in c['samplers'] for k in ('input', 'output')]
    used += [i for m in G['meshes'] for p in m['primitives'] for i in [*p['attributes'].values(), p.get('indices'), *(i for t in p.get('targets', []) for i in t.values())]] + [s.get('inverseBindMatrices') for s in G.get('skins', [])]
    acc = sorted({i for i in used if i is not None})
    holds = lambda a: [x for x in (a, *(a['sparse'][k] for k in ('indices', 'values') if 'sparse' in a)) if 'bufferView' in x]    # (a face's shapes are sparse: their data hangs off them)
    views = sorted({x['bufferView'] for i in acc for x in holds(G['accessors'][i])} | {i['bufferView'] for i in G.get('images', [])})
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
    for x in [*(x for a in G['accessors'] for x in holds(a)), *G.get('images', [])]:
        x['bufferView'] = at[x['bufferView']]
    for c in G['animations']:
        for s in c['samplers']:
            s['input'], s['output'] = to[s['input']], to[s['output']]
    for m in G['meshes']:
        for p in m['primitives']:
            p['attributes'] = {k: to[i] for k, i in p['attributes'].items()}
            p['targets'] = [{k: to[i] for k, i in t.items()} for t in p.get('targets', [])]
            if not p['targets']:
                del p['targets']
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
    gone = [c['name'] for c in G['animations'] if c['name'] not in clips]
    if gone:
        print('[kept]', ', '.join(gone), '(in the file, not in this folder\'s clips)')
    G['animations'].sort(key=lambda c: order.index(c['name']) if c['name'] in clips else len(order))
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
