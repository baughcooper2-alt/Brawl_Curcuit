# The Darwin v3 rig (owner-supplied Darwin_Fighter.fbx, 2026-12-19: 40 bones, exposed brain) put into the game's bone
# naming, and the live game's state clips (idle, jumps, shield, hits, ledge... none of them in the v3 pack) retargeted
# onto it as stand-ins until Meshy-authored versions arrive.
#
#   1. python -I darwin_rig_v3.py rename <v3.glb from the FBX> <out.glb>
#        bones renamed to the names the game looks up (Hips -> hips, Forearm.L -> lowerarm.l, Thigh.L -> upperleg.l,
#        PropSocket.R -> handslot.r, ...); the pack's takes "DarwinRig|<Clip>" become "Darwin_V3_<Clip>".
#   2. python -I darwin_rig_v3.py retarget <old live darwin.glb> <renamed v3.glb> <out.glb> <clip> [<clip> ...]
#        the named old clips retargeted onto v3 with meshy_retarget.py's pose copy (world-space change of each mapped
#        bone; the neck, shoulders and toes the v3 rig lacks are carried by the bones either side). Clips keep their names.
import json, struct, sys, os
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import meshy_retarget as M

RENAME = {'Root': 'root', 'Hips': 'hips', 'Spine': 'spine', 'Chest': 'chest', 'Head': 'head', 'Brain': 'brain_dome',  # (the name the game's brain effects look up)
          'PropSocket.L': 'handslot.l', 'PropSocket.R': 'handslot.r'}
for s in ('L', 'R'):
    RENAME.update({'UpperArm.' + s: 'upperarm.' + s.lower(), 'Forearm.' + s: 'lowerarm.' + s.lower(), 'Hand.' + s: 'hand.' + s.lower(),
                   'Thigh.' + s: 'upperleg.' + s.lower(), 'Shin.' + s: 'lowerleg.' + s.lower(), 'Foot.' + s: 'foot.' + s.lower()})
    for fg in ('Index', 'Middle', 'Ring', 'Pinky', 'Thumb'):
        for k in ('1', '2'): RENAME[fg + k + '.' + s] = fg.lower() + k + '.' + s.lower()

BODY = ['hips', 'spine', 'chest', 'head'] + [b + '.' + s for s in 'lr' for b in ('upperarm', 'lowerarm', 'hand', 'upperleg', 'lowerleg', 'foot')]


def save(j, b, p):
    js = json.dumps(j, separators=(',', ':')).encode()
    js += b' ' * (-len(js) % 4)
    b = bytes(b) + b'\0' * (-len(b) % 4)
    j['buffers'][0]['byteLength'] = len(b)
    js = json.dumps(j, separators=(',', ':')).encode(); js += b' ' * (-len(js) % 4)
    out = struct.pack('<III', 0x46546C67, 2, 28 + len(js) + len(b)) + struct.pack('<II', len(js), 0x4E4F534A) + js + struct.pack('<II', len(b), 0x004E4942) + b
    open(p, 'wb').write(out)


def rename(src, dst):
    j, b = M.load(src)
    for n in j['nodes']:
        if n.get('name') in RENAME: n['name'] = RENAME[n['name']]
    for a in j['animations']:
        a['name'] = 'Darwin_V3_' + a['name'].split('|')[-1]
    save(j, b, dst)
    print('renamed', sum(1 for n in j['nodes'] if n.get('name') in RENAME.values()), 'bones;', len(j['animations']), 'clips')


def retarget(old, v3, dst, clips):
    keep = set(clips)
    real = M.load

    def load(p):
        j, b = real(p)
        if os.path.abspath(p) == os.path.abspath(old):
            j['animations'] = [a for a in j['animations'] if a['name'] in keep]
            missing = keep - {a['name'] for a in j['animations']}
            if missing: print('not in the old model:', sorted(missing))
        return j, b
    M.load = load
    M.MAP = {b: b for b in BODY}
    M.LIMB = {}
    for s in 'lr':
        M.LIMB.update({'upperarm.' + s: ('lowerarm.' + s, 'lowerarm.' + s), 'lowerarm.' + s: ('hand.' + s, 'hand.' + s),
                       'upperleg.' + s: ('lowerleg.' + s, 'lowerleg.' + s), 'lowerleg.' + s: ('foot.' + s, 'foot.' + s)})
    M.main(old, v3, dst)
    # keep the old names (meshy_retarget prefixes "Meshy_" and adds "@inplace" copies: drop those)
    j, b = real(dst)
    j['animations'] = [a for a in j['animations'] if not a['name'].endswith('@inplace')]
    for a in j['animations']:
        if a['name'].startswith('Meshy_'): a['name'] = a['name'][6:]
    save(j, b, dst)
    print('retargeted', len(j['animations']), 'clips')


if __name__ == '__main__' and sys.argv[1] == 'rename': rename(*sys.argv[2:4])
if __name__ == '__main__' and sys.argv[1] == 'retarget': retarget(sys.argv[2], sys.argv[3], sys.argv[4], sys.argv[5:])


# 3. python -I darwin_rig_v3.py join <in.glb> <out.glb> <new name>=<first>+<second> [...]
#      a charged move's start and release clips played as one (the game has one clip per move; its charge holds the
#      move's clip in place, so the start's last pose is the hold): every channel of the second is shifted to follow
#      the first (the shared channels, resampled at 60 a second). The two parts stay in the model too.
def join(src, dst, specs):
    import numpy as np
    j, b = M.load(src)
    b = bytearray(b)
    A = {a['name']: a for a in j['animations']}

    def add(arr, typ):
        arr = np.ascontiguousarray(arr, np.float32)
        while len(b) % 4: b.append(0)
        off = len(b); b.extend(arr.tobytes())
        j['bufferViews'].append({'buffer': 0, 'byteOffset': off, 'byteLength': arr.nbytes})
        acc = {'bufferView': len(j['bufferViews']) - 1, 'componentType': 5126, 'count': len(arr), 'type': typ}
        if typ == 'SCALAR': acc['min'] = [float(arr.min())]; acc['max'] = [float(arr.max())]
        j['accessors'].append(acc)
        return len(j['accessors']) - 1

    def chans(a):
        out = {}
        for c in a['channels']:
            s = a['samplers'][c['sampler']]
            out[(c['target']['node'], c['target']['path'])] = (M.acc(j, b, s['input'])[:, 0], M.acc(j, b, s['output']))
        return out

    def at(t, x, tt):  # linear sample (quaternions renormalised)
        y = np.stack([np.interp(tt, t, x[:, k]) for k in range(x.shape[1])], 1)
        if x.shape[1] == 4: y /= np.linalg.norm(y, axis=1, keepdims=True)
        return y

    for spec in specs:
        name, parts = spec.split('=')
        p1, p2 = parts.split('+')
        c1, c2 = chans(A[p1]), chans(A[p2])
        d1 = max(t[-1] for t, _ in c1.values()); d2 = max(t[-1] for t, _ in c2.values())
        n1 = int(round(d1 * 60)); n2 = int(round(d2 * 60))
        t1 = np.arange(n1) / 60.0; t2 = np.arange(n2 + 1) / 60.0
        tt = np.concatenate([t1, d1 + t2])
        anim = {'name': name, 'channels': [], 'samplers': []}
        tin = add(tt[:, None], 'SCALAR')
        for key in sorted(set(c1) | set(c2)):
            x1 = at(*c1[key], t1) if key in c1 else at(*c2[key], np.zeros_like(t1))
            x2 = at(*c2[key], t2) if key in c2 else at(*c1[key], np.full_like(t2, d1))
            if x1.shape[1] == 4 and np.dot(x1[-1], x2[0]) < 0: x2 = -x2
            out = add(np.concatenate([x1, x2]), {3: 'VEC3', 4: 'VEC4'}[x1.shape[1]])
            anim['samplers'].append({'input': tin, 'output': out, 'interpolation': 'LINEAR'})
            anim['channels'].append({'sampler': len(anim['samplers']) - 1, 'target': {'node': key[0], 'path': key[1]}})
        j['animations'] = [a for a in j['animations'] if a['name'] != name] + [anim]
        print(f'{name}: {p1} ({n1} frames) + {p2} ({n2}) = {n1 + n2} frames at 60')
    save(j, b, dst)


if __name__ == '__main__' and sys.argv[1] == 'join':
    join(sys.argv[2], sys.argv[3], sys.argv[4:])
