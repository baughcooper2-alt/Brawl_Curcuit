# Put the game's current move clips on a replacement fighter model that has the same skeleton.
#
#     python merge_clips.py <new.glb> <current.glb> <out.glb> [max_texture]
#
# The v6 rebuilds of Darwin and Koko keep the live bone names, parents, rest poses and bind matrices, so the clips baked
# for the old meshes play on them unchanged. This copies every animation of current.glb into new.glb (each channel
# retargeted to the node with the same name), shrinks embedded images larger than max_texture (default 2048) to that size,
# and repacks the binary chunk. It prints the largest rest-pose difference of any animated bone, which should be tiny.
# No Blender round-trip: materials, meshes, weights and node order of new.glb are left exactly as they are.
import json, struct, sys, io
import numpy as np
from PIL import Image

def load(p):
    d = open(p, 'rb').read()
    n = struct.unpack('<I', d[12:16])[0]
    j = json.loads(d[20:20 + n])
    o = 20 + n
    bl = struct.unpack('<I', d[o:o + 4])[0]
    b = d[o + 8:o + 8 + bl]
    assert len(j['buffers']) == 1
    return j, b

def vbytes(j, b, vi):
    v = j['bufferViews'][vi]; o = v.get('byteOffset', 0)
    return b[o:o + v['byteLength']]

v6, vb = load(sys.argv[1]); lv, lb = load(sys.argv[2]); out = sys.argv[3]
maxt = int(sys.argv[4]) if len(sys.argv) > 4 else 2048

# new binary: list of (view dict, bytes)
views = [(dict(v), vbytes(v6, vb, i)) for i, v in enumerate(v6['bufferViews'])]

# shrink images
for im in v6.get('images', []):
    vi = im['bufferView']; data = views[vi][1]
    pic = Image.open(io.BytesIO(data)); w, h = pic.size
    if max(w, h) <= maxt: continue
    s = maxt / max(w, h); pic2 = pic.resize((round(w * s), round(h * s)), Image.LANCZOS)
    bio = io.BytesIO()
    if im.get('mimeType') == 'image/png':
        if pic2.mode == 'RGBA' and pic2.getchannel('A').getextrema()[0] < 255: pic2.save(bio, 'PNG', optimize=True)
        else: pic2.convert('RGB').save(bio, 'JPEG', quality=92); im['mimeType'] = 'image/jpeg'
    else: pic2.convert('RGB').save(bio, 'JPEG', quality=92)
    views[vi] = (views[vi][0], bio.getvalue())
    print('image', im.get('name'), (w, h), '->', pic2.size, im['mimeType'], len(data), '->', len(bio.getvalue()))

# node maps and rest check
vname = {n.get('name'): i for i, n in enumerate(v6['nodes'])}
assert len(vname) == len(v6['nodes']), 'duplicate node names in v6'
lnodes = lv['nodes']
animated = sorted({c['target']['node'] for a in lv.get('animations', []) for c in a['channels']})
missing = [lnodes[i].get('name') for i in animated if lnodes[i].get('name') not in vname]
print('animated nodes', len(animated), 'missing in v6', missing)
worst = (0, None)
for i in animated:
    ln = lnodes[i]; vn = v6['nodes'][vname[ln.get('name')]]
    for k, dflt in (('translation', [0, 0, 0]), ('rotation', [0, 0, 0, 1]), ('scale', [1, 1, 1])):
        a = np.array(ln.get(k, dflt)); c = np.array(vn.get(k, dflt))
        if k == 'rotation' and np.dot(a, c) < 0: c = -c
        e = float(np.abs(a - c).max())
        if e > worst[0]: worst = (e, (ln.get('name'), k))
print('worst rest TRS diff', worst)

# copy animations
accmap = {}
v6.setdefault('accessors', [])
def copy_acc(ai):
    if ai in accmap: return accmap[ai]
    a = dict(lv['accessors'][ai]); lvv = lv['bufferViews'][a['bufferView']]
    nv = {k: lvv[k] for k in ('byteStride',) if k in lvv}; nv['buffer'] = 0
    views.append((nv, vbytes(lv, lb, a['bufferView'])))
    a['bufferView'] = len(views) - 1
    v6['accessors'].append(a); accmap[ai] = len(v6['accessors']) - 1
    return accmap[ai]
anims = []
for a in lv.get('animations', []):
    na = {k: v for k, v in a.items() if k not in ('channels', 'samplers')}
    na['samplers'] = [dict(s, input=copy_acc(s['input']), output=copy_acc(s['output'])) for s in a['samplers']]
    na['channels'] = [{'sampler': c['sampler'], 'target': dict(c['target'], node=vname[lnodes[c['target']['node']].get('name')])} for c in a['channels']]
    anims.append(na)
v6['animations'] = anims
print('animations copied', len(anims))

# repack
blob = bytearray(); newviews = []
for v, data in views:
    while len(blob) % 8: blob.append(0)
    v = dict(v); v['byteOffset'] = len(blob); v['byteLength'] = len(data); v['buffer'] = 0
    blob += data; newviews.append(v)
while len(blob) % 4: blob.append(0)
v6['bufferViews'] = newviews; v6['buffers'] = [{'byteLength': len(blob)}]
js = json.dumps(v6, separators=(',', ':')).encode()
js += b' ' * ((4 - len(js) % 4) % 4)
total = 12 + 8 + len(js) + 8 + len(blob)
with open(out, 'wb') as f:
    f.write(struct.pack('<III', 0x46546C67, 2, total))
    f.write(struct.pack('<I', len(js)) + b'JSON' + js)
    f.write(struct.pack('<I', len(blob)) + b'BIN\x00' + blob)
print('wrote', out, total)
