# Make the Meshy Darwin model the game's Darwin: the Meshy mesh and rig, with the game's bone names and every clip.
#
#     python -I meshy_swap.py <meshy.glb> <live darwin.glb> <out.glb> [--only Clip1,Clip2] [--tex 2048] [--report r.json]
#
# * The Mixamo bones get the game's names (hips, spine, chest, neck, head, shoulder.l, upperarm.l, lowerarm.l, hand.l,
#   upperleg.l, lowerleg.l, foot.l, toes.l...). Spine1, the fingers and Meshy's Bone_0xx leaf bones keep their own names.
# * New bones: brain_dome (under head; the brain's vertices are moved onto it, rigidly, so FighterView.Dome.cs can size
#   the glass dome from them) and handslot.l / handslot.r (under the hands, at the palm; the old model's slot rotation).
# * Clips: every clip of the live darwin.glb, retargeted onto this rig by pose copy (meshy_retarget.py's method, the other
#   way round), with the fingers held in a fist taken from a Meshy clip (Face_Punch_Reaction at 1.82 s); then each Meshy clip as authored, named
#   "Meshy_<name>" (turned so its first frame faces +Z; scale keys dropped).
# * Images shrunk to --tex (default 2048); the base colour as JPEG. The material is named "Darwin_Meshy".
import json, struct, sys, os, io
import numpy as np
from PIL import Image

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import meshy_retarget as M

RENAME = {
    'mixamorig:Hips': 'hips', 'mixamorig:Spine': 'spine', 'mixamorig:Spine1': 'spine1', 'mixamorig:Spine2': 'chest',
    'mixamorig:Neck': 'neck', 'mixamorig:Head': 'head',
}
for side, s in (('Left', 'l'), ('Right', 'r')):
    RENAME.update({
        f'mixamorig:{side}Shoulder': f'shoulder.{s}', f'mixamorig:{side}Arm': f'upperarm.{s}',
        f'mixamorig:{side}ForeArm': f'lowerarm.{s}', f'mixamorig:{side}Hand': f'hand.{s}',
        f'mixamorig:{side}UpLeg': f'upperleg.{s}', f'mixamorig:{side}Leg': f'lowerleg.{s}',
        f'mixamorig:{side}Foot': f'foot.{s}', f'mixamorig:{side}ToeBase': f'toes.{s}',
    })
    for fng in ('Thumb', 'Index', 'Middle', 'Ring'):
        for k in (1, 2, 3):
            RENAME[f'mixamorig:{side}Hand{fng}{k}'] = f'{fng.lower()}{k}.{s}'

# live (source) bone -> new rig bone with the same job
MAPPED = ['hips', 'spine', 'chest', 'neck', 'head'] + [f'{b}.{s}' for s in 'lr' for b in
          ('shoulder', 'upperarm', 'lowerarm', 'hand', 'upperleg', 'lowerleg', 'foot', 'toes')]
LIMB = {f'{u}.{s}': f'{l}.{s}' for s in 'lr' for u, l in
        (('upperarm', 'lowerarm'), ('lowerarm', 'hand'), ('upperleg', 'lowerleg'), ('lowerleg', 'foot'))}
# Darwin's new moves made from Meshy clips: (clip name in the GLB, the 30 fps frame ranges kept). The cuts take out the long
# still holds Meshy pads its clips with, so the game's move timing can play them near real time.
MOVE_CUTS = {
    'Calcualted_Haymaker': [('Darwin_M_FSmash', [(0, 15), (35, 59)])],       # strike f7; the hold after it cut
    'Cranial_Guard': [('Darwin_M_USmash', [(0, 15), (45, 59)])],             # forearms over the head f9-12
    'Tesla_Banana__Tap_Throw_': [('Darwin_M_NSpecial', [(3, 45)])],          # release f20 (f17 here)
    'Gravity_Gauntlet': [('Darwin_M_SSpecial', [(0, 14), (30, 53)])],        # main push f33-36 (f18 here)
    'Synapse_Surge': [('Darwin_M_DSpecial', [(0, 13), (41, 59)])],           # hands at the temples f8
}
FINGERS = [f'{f}{k}.{s}' for s in 'lr' for f in ('thumb', 'index', 'middle', 'ring') for k in (1, 2, 3)]


def mat_trs(t, q, s=(1, 1, 1)):
    m = np.eye(4); m[:3, :3] = M.q2m(np.array(q, float)) @ np.diag(s); m[:3, 3] = t
    return m


def main(argv):
    src_p, live_p, out_p = argv[:3]
    only = None; tex = 2048; rep_p = None
    if '--only' in argv: only = set(argv[argv.index('--only') + 1].split(','))
    if '--tex' in argv: tex = int(argv[argv.index('--tex') + 1])
    if '--report' in argv: rep_p = argv[argv.index('--report') + 1]

    mj, mb = M.load(src_p)
    lj, lb = M.load(live_p)
    out = json.loads(json.dumps(mj))
    nodes = out['nodes']
    for n in nodes:
        if n.get('name') in RENAME: n['name'] = RENAME[n['name']]
    idx = {n.get('name'): i for i, n in enumerate(nodes)}
    skin = out['skins'][0]
    ibm = M.acc(mj, mb, skin['inverseBindMatrices']).reshape(-1, 4, 4).transpose(0, 2, 1)  # column-major -> rows

    T = M.Rig(out)
    WP, WR = T.world({}, {})
    L = M.Rig(lj)
    LP, LR = L.world({}, {})

    # --- vertices, for the brain and the palms -------------------------------------------------------------------------
    prim = out['meshes'][0]['primitives'][0]
    pos = M.acc(mj, mb, prim['attributes']['POSITION'])
    uv = M.acc(mj, mb, prim['attributes']['TEXCOORD_0'])
    ja = mj['accessors'][prim['attributes']['JOINTS_0']]
    jt = {5121: np.uint8, 5123: np.uint16}[ja['componentType']]
    v = mj['bufferViews'][ja['bufferView']]
    joints = np.frombuffer(mb, jt, ja['count'] * 4, v.get('byteOffset', 0) + ja.get('byteOffset', 0)).reshape(-1, 4).copy()
    wts = M.acc(mj, mb, prim['attributes']['WEIGHTS_0']).copy()
    jlist = list(skin['joints'])
    head_j = jlist.index(idx['head'])
    top = joints[np.arange(len(joints)), np.argmax(wts, axis=1)]

    # base colour at each vertex: the brain is the pink-red part on the head
    bc = mj['materials'][0]['pbrMetallicRoughness']['baseColorTexture']['index']
    im = mj['images'][mj['textures'][bc]['source']]
    vv = mj['bufferViews'][im['bufferView']]
    pic = Image.open(io.BytesIO(mb[vv.get('byteOffset', 0):vv.get('byteOffset', 0) + vv['byteLength']])).convert('RGB')
    small = np.asarray(pic.resize((1024, 1024), Image.BILINEAR)).astype(float)
    px = np.clip((uv[:, 0] % 1) * 1023, 0, 1023).astype(int); py = np.clip((uv[:, 1] % 1) * 1023, 0, 1023).astype(int)
    col = small[py, px]
    r, g, b = col[:, 0], col[:, 1], col[:, 2]
    pinkish = (r > 120) & (r > g * 1.35) & (b > g * 0.9)  # pink / red-violet; the fur is brown (b well under g)
    headY = WP[idx['head']][1]
    brain = (top == head_j) & pinkish & (pos[:, 1] > headY + 0.02)
    print('brain vertices', int(brain.sum()), 'of', int((top == head_j).sum()), 'on the head')

    # --- new bones -----------------------------------------------------------------------------------------------------
    def add_bone(name, parent, wpos, wrot):
        pw = np.eye(4); pw[:3, :3] = WR[parent]; pw[:3, 3] = WP[parent]
        w = np.eye(4); w[:3, :3] = wrot; w[:3, 3] = wpos
        loc = np.linalg.inv(pw) @ w
        nodes.append({'name': name, 'translation': loc[:3, 3].tolist(), 'rotation': M.m2q(M.ortho(loc[:3, :3])).tolist()})
        ni = len(nodes) - 1
        nodes[parent].setdefault('children', []).append(ni)
        jlist.append(ni)
        return ni, np.linalg.inv(w)

    new_ibm = []
    bp = pos[brain]
    dome_pos = np.array([bp[:, 0].mean(), bp[:, 1].min(), bp[:, 2].mean()]) if len(bp) else WP[idx['head']]
    bd, ib = add_bone('brain_dome', idx['head'], dome_pos, WR[idx['head']]); new_ibm.append(ib)
    for s in 'lr':
        h = idx[f'hand.{s}']; m1 = idx[f'middle1.{s}']
        palm = (WP[h] + WP[m1]) / 2
        hs, ib = add_bone(f'handslot.{s}', h, palm, LR[L.idx[f'handslot.{s}']]); new_ibm.append(ib)
    bd_j = jlist.index(bd)
    joints[brain] = 0; wts[brain] = 0
    joints[brain, 0] = bd_j; wts[brain, 0] = 1.0
    skin['joints'] = jlist
    ibm_all = np.concatenate([ibm, np.array(new_ibm)], 0)

    T = M.Rig(out)
    WP, WR = T.world({}, {})
    WR = {k: M.ortho(x) for k, x in WR.items()}
    LRo = {k: M.ortho(x) for k, x in LR.items()}

    # --- retarget the live clips -----------------------------------------------------------------------------------------
    C = {}
    for tb, tc in LIMB.items():
        td = WP[idx[tc]] - WP[idx[tb]]
        sd = LP[L.idx[tc]] - LP[L.idx[tb]]
        C[tb] = M.arc(td, sd)
    k_leg = (WP[idx['hips']][1] - WP[idx['foot.l']][1]) / (LP[L.idx['hips']][1] - LP[L.idx['foot.l']][1])
    print(f'leg ratio {k_leg:.3f}; limb alignment (deg):',
          {b: round(float(np.degrees(np.arccos(np.clip((np.trace(c) - 1) / 2, -1, 1)))), 1) for b, c in C.items()})

    # the fist: the fingers' local rotations from a Meshy clip frame where both hands are shut
    fist = {}
    fa = [a for a in mj['animations'] if a['name'] == 'Face_Punch_Reaction'][0]  # (both hands shut tightest here)
    Ts, Rs = M.sample(mj, mb, fa, M.Rig(mj), 1.82)
    for f in FINGERS:
        i = idx[f]
        fist[i] = Rs.get(i, M.q2m(T.rr[i]))

    skin_nodes = jlist
    anims = []
    report = {}
    hip = idx['hips']
    for a in lj['animations']:
        if only and a['name'] not in only: continue
        dur = max(M.acc(lj, lb, s['input'])[-1, 0] for s in a['samplers'])
        times = np.array(sorted(set(np.round(np.concatenate([M.acc(lj, lb, s['input'])[:, 0] for s in a['samplers']]), 5))))
        rot = {i: [] for i in skin_nodes}; hips_t = []
        tr = {'hand.l': [], 'hand.r': [], 'foot.l': [], 'foot.r': [], 'toes.l': [], 'toes.r': [], 'hips': []}
        for t in times:
            Tl, Rl = M.sample(lj, lb, a, L, t)
            SP, SR = L.world(Tl, Rl)
            TW = {}
            for i in T.order:
                nm = nodes[i].get('name'); p = T.par.get(i)
                if nm in MAPPED:
                    s = L.idx[nm]
                    D = M.ortho(SR[s]) @ LRo[s].T
                    TW[i] = D @ C.get(nm, np.eye(3)) @ WR[i]
                elif i in fist:
                    TW[i] = TW[p] @ fist[i]
                else:
                    TW[i] = (TW[p] if p is not None else np.eye(3)) @ M.q2m(T.rr[i])
            hp = WP[hip] + (SP[L.idx['hips']] - LP[L.idx['hips']]) * k_leg
            hips_t.append(hp)
            loc = {}
            for i in T.order:
                p = T.par.get(i)
                loc[i] = TW[p].T @ TW[i] if p is not None else TW[i]
            for i in skin_nodes: rot[i].append(M.m2q(loc[i]))
            P2, _ = T.world({hip: hp}, loc)
            for key in tr: tr[key].append(P2[idx[key]].round(5).tolist())
        for i in skin_nodes:
            q = rot[i]
            for n in range(1, len(q)):
                if np.dot(q[n], q[n - 1]) < 0: q[n] = -q[n]
        anims.append((a['name'], times, rot, np.array(hips_t)))
        report[a['name']] = {'t': times.tolist(), **tr}
        print(f"  {a['name']:28s} {dur:.3f}s {len(times)} keys")

    # --- the Meshy clips as authored -------------------------------------------------------------------------------------
    S0 = M.Rig(mj)
    for a in mj['animations']:
        name = 'Meshy_' + a['name']
        if only and name not in only and a['name'] not in only: continue
        dur = max(M.acc(mj, mb, s['input'])[-1, 0] for s in a['samplers'])
        times = np.linspace(0, dur, int(round(dur * 30)) + 1)
        T0, R0 = M.sample(mj, mb, a, S0, 0.0)
        P0, W0 = S0.world(T0, R0)
        hs = S0.idx['mixamorig:Hips']
        _, WR0 = S0.world({}, {})
        f0 = M.ortho(W0[hs]) @ M.ortho(WR0[hs]).T @ np.array([0, 0, 1.0])
        yaw = np.arctan2(f0[0], f0[2]); cy, sy = np.cos(-yaw), np.sin(-yaw)
        Y = np.array([[cy, 0, sy], [0, 1, 0], [-sy, 0, cy]])
        rot = {i: [] for i in skin_nodes}; hips_t = []
        rest_h = np.array(T.rt[hip])
        for t in times:
            Tm, Rm = M.sample(mj, mb, a, S0, t)
            for i in skin_nodes:
                if i == hip:
                    rot[i].append(M.m2q(Y @ Rm.get(i, M.q2m(T.rr[i]))))  # (the hips' parent is the unturned armature)
                else:
                    rot[i].append(M.m2q(Rm[i]) if i in Rm else np.array(T.rr[i]))
            hpos = Tm.get(hip, rest_h)
            hips_t.append(np.array([rest_h[0], 0, rest_h[2]]) + Y @ (hpos - np.array([rest_h[0], 0, rest_h[2]])))
        for i in skin_nodes:
            q = rot[i]
            for n in range(1, len(q)):
                if np.dot(q[n], q[n - 1]) < 0: q[n] = -q[n]
        anims.append((name, times, rot, np.array(hips_t)))
        print(f'  {name:28s} {dur:.3f}s yaw fix {np.degrees(yaw):.1f}')
        for mname, keep in MOVE_CUTS.get(a['name'], []):  # the move's own cut: still holds taken out (30 fps frame ranges)
            sel = [k for lo, hi in keep for k in range(lo, hi + 1) if k < len(times)]
            anims.append((mname, np.arange(len(sel)) / 30.0, {i: [rot[i][k] for k in sel] for i in rot}, np.array(hips_t)[sel]))
            print(f'  {mname:28s} {(len(sel) - 1) / 30:.3f}s cut from {name} {keep}')

    # --- write ------------------------------------------------------------------------------------------------------------
    # binary: only the mesh's vertex data, indices and images are kept; everything else is written fresh
    bin_ = bytearray(); views = []; accs = []

    def put(data, target=None):
        o = len(bin_); bin_.extend(data)
        while len(bin_) % 4: bin_.append(0)
        vw = {'buffer': 0, 'byteOffset': o, 'byteLength': len(data)}
        if target: vw['target'] = target
        views.append(vw); return len(views) - 1

    def put_acc(arr, ctype, typ, target=None, mm=False, norm=False):
        arr = np.ascontiguousarray(arr)
        vi = put(arr.tobytes(), target)
        a = {'bufferView': vi, 'componentType': ctype, 'count': int(arr.shape[0]), 'type': typ}
        if norm: a['normalized'] = True
        if mm: a['min'] = arr.reshape(arr.shape[0], -1).min(0).tolist(); a['max'] = arr.reshape(arr.shape[0], -1).max(0).tolist()
        accs.append(a); return len(accs) - 1

    nrm = M.acc(mj, mb, prim['attributes']['NORMAL'])
    ind_a = mj['accessors'][prim['indices']]
    ind_t = {5125: np.uint32, 5123: np.uint16}[ind_a['componentType']]
    iv = mj['bufferViews'][ind_a['bufferView']]
    ind = np.frombuffer(mb, ind_t, ind_a['count'], iv.get('byteOffset', 0) + ind_a.get('byteOffset', 0)).copy()
    wts = wts / np.maximum(wts.sum(1, keepdims=True), 1e-9)
    newprim = {
        'attributes': {
            'POSITION': put_acc(pos.astype(np.float32), 5126, 'VEC3', 34962, mm=True),
            'NORMAL': put_acc(nrm.astype(np.float32), 5126, 'VEC3', 34962),
            'TEXCOORD_0': put_acc(uv.astype(np.float32), 5126, 'VEC2', 34962),
            'JOINTS_0': put_acc(joints.astype(np.uint16), 5123, 'VEC4', 34962),
            'WEIGHTS_0': put_acc(wts.astype(np.float32), 5126, 'VEC4', 34962),
        },
        'indices': put_acc(ind.astype(np.uint32), 5125, 'SCALAR', 34963),
        'material': 0, 'mode': 4,
    }
    out['meshes'][0]['primitives'] = [newprim]
    skin['inverseBindMatrices'] = put_acc(ibm_all.transpose(0, 2, 1).reshape(-1, 16).astype(np.float32), 5126, 'MAT4')

    mat = out['materials'][0]
    mat['name'] = 'Darwin_Meshy'
    new_images = []
    for ii, imj in enumerate(mj['images']):
        vw = mj['bufferViews'][imj['bufferView']]
        p = Image.open(io.BytesIO(mb[vw.get('byteOffset', 0):vw.get('byteOffset', 0) + vw['byteLength']])).convert('RGB')
        if max(p.size) > tex: p = p.resize((tex, tex), Image.LANCZOS)
        is_base = mj['textures'][bc]['source'] == ii
        bio = io.BytesIO()
        if is_base: p.save(bio, 'JPEG', quality=92); mime = 'image/jpeg'
        else: p.save(bio, 'PNG', optimize=True); mime = 'image/png'
        new_images.append({'name': imj.get('name', f'Image_{ii}'), 'mimeType': mime, 'bufferView': put(bio.getvalue())})
    out['images'] = new_images

    out_anims = []
    for name, times, rot, hips_t in anims:
        ti = put_acc(times.astype(np.float32)[:, None], 5126, 'SCALAR', mm=True)
        sam, chs = [], []
        for i in skin_nodes:
            qa = put_acc(np.array(rot[i], np.float32), 5126, 'VEC4')
            sam.append({'input': ti, 'output': qa, 'interpolation': 'LINEAR'})
            chs.append({'sampler': len(sam) - 1, 'target': {'node': i, 'path': 'rotation'}})
        ha = put_acc(hips_t.astype(np.float32), 5126, 'VEC3')
        sam.append({'input': ti, 'output': ha, 'interpolation': 'LINEAR'})
        chs.append({'sampler': len(sam) - 1, 'target': {'node': hip, 'path': 'translation'}})
        out_anims.append({'name': name, 'samplers': sam, 'channels': chs})
    out['animations'] = out_anims
    out['bufferViews'] = views; out['accessors'] = accs
    out['buffers'] = [{'byteLength': len(bin_)}]
    out['asset'] = {'version': '2.0', 'generator': 'tools/rigfix/meshy_swap.py'}
    js = json.dumps(out, separators=(',', ':')).encode()
    while len(js) % 4: js += b' '
    total = 12 + 8 + len(js) + 8 + len(bin_)
    with open(out_p, 'wb') as f:
        f.write(struct.pack('<III', 0x46546C67, 2, total))
        f.write(struct.pack('<II', len(js), 0x4E4F534A)); f.write(js)
        f.write(struct.pack('<II', len(bin_), 0x004E4942)); f.write(bin_)
    print('wrote', out_p, round(total / 1e6, 1), 'MB,', len(out_anims), 'clips')
    if rep_p: json.dump(report, open(rep_p, 'w'))


if __name__ == '__main__':
    if len(sys.argv) < 4:
        print(open(__file__).read().split('\nimport')[0]); sys.exit(2)
    main(sys.argv[1:])
