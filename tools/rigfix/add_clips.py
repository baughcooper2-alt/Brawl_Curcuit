# Add newly baked clips to a fighter model that is already in the game, leaving everything else in it as it is.
#
#     python add_clips.py <live.glb> <baked.glb> <out.glb> <clip> [<clip> ...] [--audit <models.json> <rig>]
#
# The live models are not animate.py's output any more (merge_clips.py put the clips on the v6 rebuilds, then
# smooth_tears.py, the roughness settings and fist_adjust.py changed them), so a new clip can't come from a full re-bake.
# Bake just the new clips instead (ANIM_ONLY=... animate.py, on the model the live clips were baked on: same skeleton),
# then copy them in with this. Each named animation of baked.glb is copied into live.glb, its channels retargeted to the
# nodes with the same names; one of the same name already there is replaced. Meshes, weights, materials, images and the
# other clips are left byte for byte as they are. It prints the largest rest-pose difference of any bone the new clips
# animate, which should be tiny (the same skeleton).
# --audit: then runs tools/anim/audit.py on out.glb against tools/anim/audit_baseline_<rig>.json and exits with its code
# (1: a clip or handoff over the limits). Its handoffs come from models.json's states, so add the new clips there first.
import re
import json, os, struct, sys
import numpy as np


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


args = sys.argv[1:]
audit_with = None
if '--audit' in args:
    k = args.index('--audit'); audit_with = args[k + 1:k + 3]; del args[k:k + 3]
    assert len(audit_with) == 2, '--audit needs <models.json> <rig>'
lv, lb = load(args[0]); bk, bb = load(args[1]); out = args[2]; want = args[3:]
assert want, 'name the clips to add'
views = [(dict(v), vbytes(lv, lb, i)) for i, v in enumerate(lv['bufferViews'])]

lname = {n.get('name'): i for i, n in enumerate(lv['nodes'])}
assert len(lname) == len(lv['nodes']), 'duplicate node names in live'
banims = {a.get('name'): a for a in bk.get('animations', [])}
missing = [c for c in want if c not in banims]
assert not missing, 'not in the bake: %s' % missing

bnodes = bk['nodes']
# the face's bones are the game's to move (FighterView.Face): a bake writes them at scale 1, and the eyes are built at 0.03
FACE = re.compile(r'(eye|ball|lid[ud])\.[lr]$|jaw$')
animated = sorted({ch['target']['node'] for name in want for ch in banims[name]['channels']})
lost = [bnodes[i].get('name') for i in animated if bnodes[i].get('name') not in lname]
assert not lost, 'bones the new clips animate that the live model lacks: %s' % lost
worst = (0, None)
for i in animated:
    bn = bnodes[i]; ln = lv['nodes'][lname[bn.get('name')]]
    for k, dflt in (('translation', [0, 0, 0]), ('rotation', [0, 0, 0, 1]), ('scale', [1, 1, 1])):
        a = np.array(bn.get(k, dflt)); c = np.array(ln.get(k, dflt))
        if k == 'rotation' and np.dot(a, c) < 0: c = -c
        e = float(np.abs(a - c).max())
        if e > worst[0]: worst = (e, (bn.get('name'), k))
print('bones animated', len(animated), 'worst rest TRS diff', worst)

accmap = {}
def copy_acc(ai):
    if ai in accmap: return accmap[ai]
    a = dict(bk['accessors'][ai]); bv = bk['bufferViews'][a['bufferView']]
    nv = {k: bv[k] for k in ('byteStride',) if k in bv}; nv['buffer'] = 0
    views.append((nv, vbytes(bk, bb, a['bufferView'])))
    a['bufferView'] = len(views) - 1
    lv['accessors'].append(a); accmap[ai] = len(lv['accessors']) - 1
    return accmap[ai]

anims = [a for a in lv.get('animations', []) if a.get('name') not in want]
replaced = len(lv.get('animations', [])) - len(anims)
for name in want:
    a = banims[name]
    na = {k: v for k, v in a.items() if k not in ('channels', 'samplers')}
    na['samplers'] = [dict(s, input=copy_acc(s['input']), output=copy_acc(s['output'])) for s in a['samplers']]
    na['channels'] = [{'sampler': c['sampler'], 'target': dict(c['target'], node=lname[bnodes[c['target']['node']].get('name')])}
                      for c in a['channels'] if not FACE.match(bnodes[c['target']['node']].get('name') or '')]
    anims.append(na)
lv['animations'] = anims
print('added', len(want), 'replaced', replaced, 'clips now', len(anims))
# (a replaced clip's old accessors stay in the file unused: harmless, and nothing else's indices move)

blob = bytearray(); newviews = []
for v, data in views:
    while len(blob) % 8: blob.append(0)
    v = dict(v); v['byteOffset'] = len(blob); v['byteLength'] = len(data); v['buffer'] = 0
    blob += data; newviews.append(v)
while len(blob) % 4: blob.append(0)
lv['bufferViews'] = newviews; lv['buffers'] = [{'byteLength': len(blob)}]
js = json.dumps(lv, separators=(',', ':')).encode()
js += b' ' * ((4 - len(js) % 4) % 4)
total = 12 + 8 + len(js) + 8 + len(blob)
with open(out, 'wb') as f:
    f.write(struct.pack('<III', 0x46546C67, 2, total))
    f.write(struct.pack('<I', len(js)) + b'JSON' + js)
    f.write(struct.pack('<I', len(blob)) + b'BIN\x00' + blob)
print('wrote', out, total)

if audit_with:
    here = os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', 'anim')
    sys.path.insert(0, here)
    import audit
    models, rig = audit_with
    sys.exit(audit.main([out, models, rig, '--baseline', os.path.join(here, 'audit_baseline_%s.json' % rig)]))
