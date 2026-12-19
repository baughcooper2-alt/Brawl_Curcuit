# Retarget a Meshy / Mixamo-rigged animation pack onto Darwin's live skeleton, as a separate TEST file.
#
#     python -I meshy_retarget.py <meshy.glb> <live darwin.glb> <out.glb> [report.json]
#
# Writes out.glb = the live Darwin model (mesh, skin, materials unchanged) whose animations are ONLY the retargeted
# Meshy clips, each named "Meshy_<source name>", plus an in-place copy "Meshy_<source name>@inplace" (the hips' net
# horizontal travel taken out, for game states whose position the sim owns). The live darwin.glb is only read.
#
# How it maps (pose copy, not a raw rotation copy: the two binds differ, Mixamo A-pose vs Darwin's bent-forward arms):
#   * every mapped bone takes the source bone's world-space change from its own rest (D = S(t) * S_rest^-1);
#   * limb bones (upper / lower arm and leg) first turn Darwin's rest direction onto the source's rest direction (C), so
#     Darwin's arm points where the source arm points: T(t) = D * C * T_rest;
#   * hips, spine, chest, neck, head, shoulders, hands, feet and toes take D alone (feet stay flat when the source's are);
#   * unmapped bones (brain_dome, handslot.*, vol_* helpers) keep their rest pose relative to their parent, so the
#     brain dome stays rigid on the head;
#   * the hips' travel is scaled by the leg-length ratio, and each clip is turned about Y so its first frame faces +Z
#     (some Meshy clips were authored facing 45-57 degrees off).
# The report (json) holds per-clip fist / foot tracks used for contact-frame and foot-plant checks.
import json, struct, sys, os
import numpy as np

sys.path.insert(0, os.path.dirname(__file__))

CT = {5126: np.float32, 5123: np.uint16, 5121: np.uint8, 5125: np.uint32}
NC = {'SCALAR': 1, 'VEC2': 2, 'VEC3': 3, 'VEC4': 4, 'MAT4': 16}

MAP = {
    'hips': 'mixamorig:Hips', 'spine': 'mixamorig:Spine', 'chest': 'mixamorig:Spine2', 'neck': 'mixamorig:Neck',
    'head': 'mixamorig:Head',
    'shoulder.l': 'mixamorig:LeftShoulder', 'upperarm.l': 'mixamorig:LeftArm', 'lowerarm.l': 'mixamorig:LeftForeArm',
    'hand.l': 'mixamorig:LeftHand',
    'shoulder.r': 'mixamorig:RightShoulder', 'upperarm.r': 'mixamorig:RightArm', 'lowerarm.r': 'mixamorig:RightForeArm',
    'hand.r': 'mixamorig:RightHand',
    'upperleg.l': 'mixamorig:LeftUpLeg', 'lowerleg.l': 'mixamorig:LeftLeg', 'foot.l': 'mixamorig:LeftFoot',
    'toes.l': 'mixamorig:LeftToeBase',
    'upperleg.r': 'mixamorig:RightUpLeg', 'lowerleg.r': 'mixamorig:RightLeg', 'foot.r': 'mixamorig:RightFoot',
    'toes.r': 'mixamorig:RightToeBase',
}
# limb bone -> (its child on Darwin, its child on the source): the directions matched at rest
LIMB = {
    'upperarm.l': ('lowerarm.l', 'mixamorig:LeftForeArm'), 'lowerarm.l': ('hand.l', 'mixamorig:LeftHand'),
    'upperarm.r': ('lowerarm.r', 'mixamorig:RightForeArm'), 'lowerarm.r': ('hand.r', 'mixamorig:RightHand'),
    'upperleg.l': ('lowerleg.l', 'mixamorig:LeftLeg'), 'lowerleg.l': ('foot.l', 'mixamorig:LeftFoot'),
    'upperleg.r': ('lowerleg.r', 'mixamorig:RightLeg'), 'lowerleg.r': ('foot.r', 'mixamorig:RightFoot'),
}


def load(p):
    d = open(p, 'rb').read()
    n = struct.unpack('<I', d[12:16])[0]
    j = json.loads(d[20:20 + n])
    o = 20 + n
    bl = struct.unpack('<I', d[o:o + 4])[0]
    return j, d[o + 8:o + 8 + bl]


def acc(j, b, i):
    a = j['accessors'][i]
    v = j['bufferViews'][a['bufferView']]
    o = v.get('byteOffset', 0) + a.get('byteOffset', 0)
    dt = CT[a['componentType']]
    nc = NC[a['type']]
    x = np.frombuffer(b, dt, a['count'] * nc, o).reshape(a['count'], nc)
    return x.astype(np.float64)


def q2m(q):
    x, y, z, w = q / np.linalg.norm(q)
    return np.array([[1 - 2 * (y * y + z * z), 2 * (x * y - z * w), 2 * (x * z + y * w)],
                     [2 * (x * y + z * w), 1 - 2 * (x * x + z * z), 2 * (y * z - x * w)],
                     [2 * (x * z - y * w), 2 * (y * z + x * w), 1 - 2 * (x * x + y * y)]])


def m2q(m):
    t = np.trace(m)
    if t > 0:
        s = np.sqrt(t + 1) * 2
        q = [(m[2, 1] - m[1, 2]) / s, (m[0, 2] - m[2, 0]) / s, (m[1, 0] - m[0, 1]) / s, 0.25 * s]
    else:
        i = np.argmax(np.diag(m))
        if i == 0:
            s = np.sqrt(1 + m[0, 0] - m[1, 1] - m[2, 2]) * 2
            q = [0.25 * s, (m[0, 1] + m[1, 0]) / s, (m[0, 2] + m[2, 0]) / s, (m[2, 1] - m[1, 2]) / s]
        elif i == 1:
            s = np.sqrt(1 + m[1, 1] - m[0, 0] - m[2, 2]) * 2
            q = [(m[0, 1] + m[1, 0]) / s, 0.25 * s, (m[1, 2] + m[2, 1]) / s, (m[0, 2] - m[2, 0]) / s]
        else:
            s = np.sqrt(1 + m[2, 2] - m[0, 0] - m[1, 1]) * 2
            q = [(m[0, 2] + m[2, 0]) / s, (m[1, 2] + m[2, 1]) / s, 0.25 * s, (m[1, 0] - m[0, 1]) / s]
    q = np.array(q)
    return q / np.linalg.norm(q)


def slerp(a, b, t):
    d = np.dot(a, b)
    if d < 0: b, d = -b, -d
    if d > 0.9995:
        r = a + t * (b - a)
        return r / np.linalg.norm(r)
    th = np.arccos(d)
    return (np.sin((1 - t) * th) * a + np.sin(t * th) * b) / np.sin(th)


def ortho(m):
    u, _, vt = np.linalg.svd(m)
    r = u @ vt
    if np.linalg.det(r) < 0: u[:, -1] *= -1; r = u @ vt
    return r


def arc(a, b):  # minimal rotation taking direction a onto b
    a = a / np.linalg.norm(a); b = b / np.linalg.norm(b)
    v = np.cross(a, b); c = np.dot(a, b)
    if c < -0.9999:
        ax = np.cross(a, [1, 0, 0])
        if np.linalg.norm(ax) < 1e-6: ax = np.cross(a, [0, 1, 0])
        ax /= np.linalg.norm(ax)
        return 2 * np.outer(ax, ax) - np.eye(3)
    vx = np.array([[0, -v[2], v[1]], [v[2], 0, -v[0]], [-v[1], v[0], 0]])
    return np.eye(3) + vx + vx @ vx / (1 + c)


class Rig:
    def __init__(self, j):
        self.j = j
        self.n = j['nodes']
        self.par = {}
        for i, x in enumerate(self.n):
            for c in x.get('children', []): self.par[c] = i
        self.idx = {x.get('name'): i for i, x in enumerate(self.n)}
        self.order = []
        seen = set()

        def visit(i):
            if i in seen: return
            if i in self.par: visit(self.par[i])
            seen.add(i); self.order.append(i)
        for i in range(len(self.n)): visit(i)
        self.rt = {}; self.rr = {}; self.rs = {}
        for i, x in enumerate(self.n):
            self.rt[i] = np.array(x.get('translation', [0, 0, 0]), float)
            self.rr[i] = np.array(x.get('rotation', [0, 0, 0, 1]), float)
            self.rs[i] = np.array(x.get('scale', [1, 1, 1]), float)

    def world(self, T, R):  # T, R: dict node -> local translation (3) / rotation matrix; returns world pos, rot
        WP, WR = {}, {}
        for i in self.order:
            t, r = T.get(i, self.rt[i]), R.get(i)
            if r is None: r = q2m(self.rr[i])
            if i in self.par:
                p = self.par[i]
                WP[i] = WP[p] + WR[p] @ t
                WR[i] = WR[p] @ r
            else:
                WP[i], WR[i] = t.copy(), r.copy()
        return WP, WR


def sample(j, b, anim, rig, t):
    T, R = {}, {}
    for ch in anim['channels']:
        node = ch['target']['node']; path = ch['target']['path']
        if path not in ('translation', 'rotation'): continue
        s = anim['samplers'][ch['sampler']]
        key = (id(anim), ch['sampler'])
        if key not in sample.cache: sample.cache[key] = (acc(j, b, s['input'])[:, 0], acc(j, b, s['output']))
        ti, vo = sample.cache[key]
        k = np.searchsorted(ti, t) - 1
        k = max(0, min(len(ti) - 2, k)) if len(ti) > 1 else 0
        if len(ti) == 1: v = vo[0]; f = 0
        else:
            f = np.clip((t - ti[k]) / max(1e-9, ti[k + 1] - ti[k]), 0, 1)
        if path == 'translation':
            T[node] = vo[k] * (1 - f) + vo[min(k + 1, len(vo) - 1)] * f
        else:
            R[node] = q2m(slerp(vo[k], vo[min(k + 1, len(vo) - 1)], f))
    return T, R
sample.cache = {}


def main(src_p, live_p, out_p, rep_p=None):
    sj, sb = load(src_p)
    lj, lb = load(live_p)
    S, L = Rig(sj), Rig(lj)
    skin = lj['skins'][0]['joints']
    skin_names = [L.n[i]['name'] for i in skin]

    SPw, SRw = S.world({}, {})
    LPw, LRw = L.world({}, {})
    SRw = {k: ortho(v) for k, v in SRw.items()}
    LRw = {k: ortho(v) for k, v in LRw.items()}
    si = lambda nm: S.idx[nm]
    li = lambda nm: L.idx[nm]

    # rest alignment for limbs
    C = {}
    for tb, (tc, sc) in LIMB.items():
        td = LPw[li(tc)] - LPw[li(tb)]
        sd = SPw[si(sc)] - SPw[si(MAP[tb])]
        C[tb] = arc(td, sd)
    hip_s, hip_l = si(MAP['hips']), li('hips')
    k_leg = (LPw[hip_l][1] - LPw[li('foot.l')][1]) / (SPw[hip_s][1] - SPw[si(MAP['foot.l'])][1])
    print(f'leg ratio {k_leg:.4f}; limb rest alignment (deg):',
          {b: round(float(np.degrees(np.arccos(np.clip((np.trace(c) - 1) / 2, -1, 1)))), 1) for b, c in C.items()})

    new_anims = []  # (name, times, {node: (T array or None, Q array)})
    report = {'leg_ratio': k_leg, 'clips': {}}
    for anim in sj['animations']:
        dur = max(acc(sj, sb, s['input'])[-1, 0] for s in anim['samplers'])
        n = int(round(dur * 30)) + 1
        times = np.linspace(0, dur, n)
        # yaw so frame 0's hips face +Z
        T0, R0 = sample(sj, sb, anim, S, 0.0)
        P0, W0 = S.world(T0, R0)
        f0 = ortho(W0[hip_s]) @ SRw[hip_s].T @ np.array([0, 0, 1.0])
        yaw = np.arctan2(f0[0], f0[2])
        cy, sy = np.cos(-yaw), np.sin(-yaw)
        Y = np.array([[cy, 0, sy], [0, 1, 0], [-sy, 0, cy]])
        rot = {i: [] for i in skin}
        hips_t = []
        track = {'t': times.tolist(), 'hand.l': [], 'hand.r': [], 'foot.l': [], 'foot.r': [], 'toes.l': [], 'toes.r': [],
                 'head': [], 'brain_dome': [], 'hips_fwd': [], 'hips': [], 'hips_rot': [], 'shoulder.r': [], 'shoulder.l': []}
        for t in times:
            Ts, Rs = sample(sj, sb, anim, S, t)
            SP, SR = S.world(Ts, Rs)
            # target world rotations
            TW = {}
            TP = {}
            for i in L.order:
                nm = L.n[i].get('name')
                p = L.par.get(i)
                if nm in MAP:
                    s = si(MAP[nm])
                    D = Y @ ortho(SR[s]) @ SRw[s].T
                    TW[i] = D @ C.get(nm, np.eye(3)) @ LRw[i]
                else:
                    TW[i] = (TW[p] if p is not None else np.eye(3)) @ q2m(L.rr[i])
            # hips position
            hp = LPw[hip_l] + Y @ (SP[hip_s] - SPw[hip_s]) * k_leg
            hips_t.append(hp)
            locR = {}
            for i in L.order:
                p = L.par.get(i)
                locR[i] = (TW[p].T @ TW[i]) if p is not None else TW[i]
            for i in skin: rot[i].append(m2q(locR[i]))
            WP, _ = L.world({hip_l: hp}, locR)
            for key in ('hand.l', 'hand.r', 'foot.l', 'foot.r', 'toes.l', 'toes.r', 'head', 'brain_dome', 'hips', 'shoulder.r', 'shoulder.l'):
                if key in L.idx: track[key].append(WP[li(key)].round(5).tolist())  # (a target rig may lack some)
            fw = TW[hip_l] @ LRw[hip_l].T @ np.array([0, 0, 1.0])
            track['hips_fwd'].append(fw.round(4).tolist())
            track['hips_rot'].append((TW[hip_l] @ LRw[hip_l].T).round(5).tolist())
        # quaternion continuity
        for i in skin:
            q = rot[i]
            for a in range(1, len(q)):
                if np.dot(q[a], q[a - 1]) < 0: q[a] = -q[a]
        hips_t = np.array(hips_t)
        name = 'Meshy_' + anim['name']
        new_anims.append((name, times, rot, hips_t))
        inp = hips_t.copy()
        ramp = np.linspace(0, 1, len(inp))[:, None]
        drift = (inp[-1] - inp[0]) * ramp
        inp[:, 0] -= drift[:, 0]; inp[:, 2] -= drift[:, 2]
        new_anims.append((name + '@inplace', times, rot, inp))
        report['clips'][name] = {'source': anim['name'], 'duration': float(dur), 'yaw_fix_deg': float(np.degrees(yaw)),
                                 'track': track}
        print(f'{name:48s} {dur:.3f}s  {n} frames @30  yaw fix {np.degrees(yaw):6.1f}  hips travel {np.round(hips_t[-1]-hips_t[0],3)}')

    # build the output: live json + bin, animations replaced
    out = json.loads(json.dumps(lj))
    bin_ = bytearray(lb)
    while len(bin_) % 4: bin_.append(0)

    def add(arr, typ, mm=False):
        arr = np.ascontiguousarray(arr, np.float32)
        o = len(bin_)
        bin_.extend(arr.tobytes())
        while len(bin_) % 4: bin_.append(0)
        out['bufferViews'].append({'buffer': 0, 'byteOffset': o, 'byteLength': arr.nbytes})
        a = {'bufferView': len(out['bufferViews']) - 1, 'componentType': 5126, 'count': int(arr.shape[0]), 'type': typ}
        if mm: a['min'] = arr.min(0).tolist(); a['max'] = arr.max(0).tolist()
        out['accessors'].append(a)
        return len(out['accessors']) - 1

    # drop the live clips' data from the copy: keep only the accessors / views the mesh, skin and images use
    keep_acc = set()
    for m in out.get('meshes', []):
        for p in m['primitives']:
            keep_acc.update(p['attributes'].values())
            if 'indices' in p: keep_acc.add(p['indices'])
            for tg in p.get('targets', []): keep_acc.update(tg.values())
    for s in out.get('skins', []):
        if 'inverseBindMatrices' in s: keep_acc.add(s['inverseBindMatrices'])
    keep_view = {out['accessors'][a]['bufferView'] for a in keep_acc if 'bufferView' in out['accessors'][a]}  # (an all-zero accessor has none)
    keep_view.update(im['bufferView'] for im in out.get('images', []) if 'bufferView' in im)
    nb = bytearray(); vmap = {}; views = []
    for vi, v in enumerate(out['bufferViews']):
        if vi not in keep_view: continue
        o = v.get('byteOffset', 0)
        data = bin_[o:o + v['byteLength']]
        nv = dict(v); nv['byteOffset'] = len(nb)
        nb.extend(data)
        while len(nb) % 4: nb.append(0)
        vmap[vi] = len(views); views.append(nv)
    amap = {}; accs = []
    for ai, a in enumerate(out['accessors']):
        if ai not in keep_acc: continue
        na = dict(a)
        if 'bufferView' in a: na['bufferView'] = vmap[a['bufferView']]
        amap[ai] = len(accs); accs.append(na)
    for m in out.get('meshes', []):
        for p in m['primitives']:
            p['attributes'] = {k: amap[v] for k, v in p['attributes'].items()}
            if 'indices' in p: p['indices'] = amap[p['indices']]
            if 'targets' in p: p['targets'] = [{k: amap[v] for k, v in tg.items()} for tg in p['targets']]
    for s in out.get('skins', []):
        if 'inverseBindMatrices' in s: s['inverseBindMatrices'] = amap[s['inverseBindMatrices']]
    for im in out.get('images', []):
        if 'bufferView' in im: im['bufferView'] = vmap[im['bufferView']]
    out['bufferViews'] = views; out['accessors'] = accs; bin_ = nb

    anims = []
    for name, times, rot, hips_t in new_anims:
        ti = add(times[:, None], 'SCALAR', mm=True)
        sam, chs = [], []
        for i in skin:
            qa = add(np.array(rot[i]), 'VEC4')
            sam.append({'input': ti, 'output': qa, 'interpolation': 'LINEAR'})
            chs.append({'sampler': len(sam) - 1, 'target': {'node': i, 'path': 'rotation'}})
        ha = add(hips_t, 'VEC3')
        sam.append({'input': ti, 'output': ha, 'interpolation': 'LINEAR'})
        chs.append({'sampler': len(sam) - 1, 'target': {'node': hip_l, 'path': 'translation'}})
        anims.append({'name': name, 'samplers': sam, 'channels': chs})
    out['animations'] = anims
    out['buffers'] = [{'byteLength': len(bin_)}]
    out.setdefault('extras', {})['note'] = 'TEST ONLY: Meshy clips retargeted onto live Darwin (tools/rigfix/meshy_retarget.py)'
    js = json.dumps(out, separators=(',', ':')).encode()
    while len(js) % 4: js += b' '
    total = 12 + 8 + len(js) + 8 + len(bin_)
    with open(out_p, 'wb') as f:
        f.write(struct.pack('<III', 0x46546C67, 2, total))
        f.write(struct.pack('<II', len(js), 0x4E4F534A)); f.write(js)
        f.write(struct.pack('<II', len(bin_), 0x004E4942)); f.write(bin_)
    print('wrote', out_p, total, 'bytes,', len(anims), 'clips')
    if rep_p: json.dump(report, open(rep_p, 'w'))


if __name__ == '__main__':
    if len(sys.argv) < 4:
        print(open(__file__).read().split('\nimport')[0]); sys.exit(2)
    main(*sys.argv[1:5])
