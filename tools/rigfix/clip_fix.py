# Clean up a live fighter GLB's clips in place: one-frame limb flips, loop seams, and old clips whose limbs sit in another
# rest pose than the fighter's current idle.
#
#     python clip_fix.py <in.glb> <out.glb> <plan.json>
#
# The plan is a JSON object; every key is optional and the steps run in this order:
#   "copy": [{"from": "<clip>", "to": "<new clip>"}]
#       A new clip with the same keys, its own copy of the rotation values (so later steps can change one and not the
#       other). The new values go at the end of the binary buffer; nothing already there moves.
#   "retarget": [{"to": "<idle clip>", "from_ends": {"<old clip>": 0 | -1, ...}, "bones": ["upperarm.l", ...],
#                 "clips": ["<old clip>", ...]}]
#       The old clips' pose for each bone is taken as the mean of the listed keys (old clips that start or end standing).
#       Every key of each named bone in each named clip is turned by the same rotation that takes that old standing pose
#       to the idle clip's first key (in the bone's parent space). The old clip's motion is kept, around the new pose.
#   (then "hold_start" and "seams", below, run before "match")
#   "match": {"bones": [...], "clips": {"<clip>": {"start": ["<clip>", 0 | -1 | "mean"], "end": [...]}}}
#       After the retarget: a clip's first and last keys are matched to the pose of the clip it comes from and the clip it
#       goes to (a key of it, or "mean" for a loop such as the run, which can hand over at any point). Each bone gets the
#       rotation that takes its start key to the start target and the one that takes its end key to the end target,
#       eased from one to the other over the clip; an end with no target keeps the other end's rotation, and an end
#       given as "keep" stays exactly as it is (only the other end moves). A clip's entry
#       may give its own "bones" list in place of the shared one.
#   "hold_start": [{"clip": "<loop clip>", "keys": 5, "min": 60, "still": 15}]
#       A loop clip that opens with a one-off change (Koko's sprint stows his guns in its first 5 keys, so every loop
#       re-stowed them): a channel that turns over `min` degrees in its first `keys` keys and then moves less than
#       `still` degrees a key holds its key-`keys` pose from the start. The blend into the clip does the one-off change.
#   "seams": ["<loop clip>", ...]
#       A looping clip whose last key differs from its first. A first key that is a one-key spike is replaced by the
#       halfway pose between its neighbours across the loop; otherwise the last 8 keys ease into the first pose.
#   "deflip": {"limit": 75, "clips": ["<clip>", ...] or "*", "skip": [...], "window": 6, "windows": {"<clip>": 3}}
#       Any rotation key step over `limit` degrees per 60 fps frame is spread over a wider window (at most `window`
#       keys each side, or the clip's own cap in "windows"): the keys in between are re-made as a slerp between the
#       window's ends. An out-and-back spike disappears; a real fast swing still happens, over a few more frames.
#       Attacks whose fast swing is the hit itself belong in "skip", so the strike stays on its active frames.
#   "pose_from": [{"clip": "<clip>", "bones": [...], "src": ["<clip>", <key>], "env": [0.05, 0.3, 0.75, 0.95]}]
#       Blends the listed bones toward another clip's pose at one key (a clenched fist from another move) by a trapezoid
#       over the clip's time: in from env[0] to env[1], held, out from env[2] to env[3]. A channel with too few keys for
#       that (a constant two-key finger) gets new keys of its own, on the clip's densest key times, appended to the
#       buffer; a bone with no channel at all is left as it is.
#   "exaggerate": [{"clip": "<clip>", "bones": [...], "factor": 1.3}]
#       Each listed bone's turn away from its pose at the clip's first key is made `factor` times as big (the same
#       motion, further), so a move that barely moves reads at a glance. The first key is unchanged. With "ref": "mean"
#       the turn is measured from the bone's mean pose over the clip instead (for a loop: a bigger stride about the same
#       middle pose, with both ends moved alike so the seam stays closed).
#   "chain": [{"clip": "<clip>", "bones": [...], "from": <key>, "to": <key>}]
#       A swing that turns too fast in world space only once each bone's turn is added along the arm (no one bone
#       steps over the limit): every listed bone is re-made as a slerp between keys `from` and `to`, the same window
#       for the whole chain, so the limb stays in one piece.
#
# Apart from "copy", only rotation key values change, in the binary buffer in place: the key times, counts, meshes,
# skin and every other byte stay as they are. Every change is printed. An output accessor that two channels share is never edited.
import json, struct, sys
import numpy as np


def load(p):
    d = bytearray(open(p, 'rb').read())
    n = struct.unpack('<I', d[12:16])[0]
    j = json.loads(bytes(d[20:20 + n]))
    return d, j, 20 + n + 8


class Glb:
    def __init__(self, path):
        self.d, self.j, self.bin0 = load(path)
        self.names = {i: n.get('name') for i, n in enumerate(self.j['nodes'])}
        self.index = {v: k for k, v in self.names.items()}
        self.anims = {a['name']: a for a in self.j.get('animations', [])}
        uses = {}
        for a in self.j.get('animations', []):
            for s in a['samplers']: uses[s['output']] = uses.get(s['output'], 0) + 1
        self.shared = {k for k, v in uses.items() if v > 1}
        self.extra = bytearray()
        self.bin_len = self.j['buffers'][0]['byteLength']

    def add_accessor(self, like, arr):
        """A new float accessor shaped like accessor `like`, holding arr, appended to the binary buffer."""
        while (self.bin_len + len(self.extra)) % 4: self.extra.append(0)
        off = self.bin_len + len(self.extra); data = arr.astype('<f4').tobytes(); self.extra += data
        self.j['bufferViews'].append({'buffer': 0, 'byteOffset': off, 'byteLength': len(data)})
        a = dict(self.j['accessors'][like]); a.pop('byteOffset', None); a.pop('min', None); a.pop('max', None)
        a['bufferView'] = len(self.j['bufferViews']) - 1
        a['count'] = int(arr.shape[0])
        self.j['accessors'].append(a)
        self._extra_views = getattr(self, '_extra_views', set()) | {a['bufferView']}
        return len(self.j['accessors']) - 1

    def copy_clip(self, src, dst):
        a = self.anims[src]
        new = {'name': dst, 'channels': [dict(c, target=dict(c['target'])) for c in a['channels']], 'samplers': []}
        for sm in a['samplers']:
            sm = dict(sm)
            if self.j['accessors'][sm['output']]['type'] == 'VEC4':
                sm['output'] = self.add_accessor(sm['output'], self.read(sm['output']))
            new['samplers'].append(sm)
        self.j['animations'].append(new); self.anims[dst] = new
        uses = {}
        for an in self.j['animations']:
            for x in an['samplers']: uses[x['output']] = uses.get(x['output'], 0) + 1
        self.shared = {k for k, v in uses.items() if v > 1}

    def _span(self, ai):
        a = self.j['accessors'][ai]; v = self.j['bufferViews'][a['bufferView']]
        if v.get('byteOffset', 0) >= self.bin_len:  # (appended by add_accessor: lives in self.extra)
            raise LookupError('extra')
        w = {'SCALAR': 1, 'VEC3': 3, 'VEC4': 4}[a['type']]
        assert a['componentType'] == 5126 and v.get('byteStride', w * 4) == w * 4, 'only tightly packed float keys'
        return self.bin0 + v.get('byteOffset', 0) + a.get('byteOffset', 0), a['count'], w

    def _where(self, ai):
        """(buffer, offset, count, width) of an accessor: the file's bytes, or the appended ones."""
        a = self.j['accessors'][ai]; v = self.j['bufferViews'][a['bufferView']]
        w = {'SCALAR': 1, 'VEC3': 3, 'VEC4': 4}[a['type']]
        if v.get('byteOffset', 0) >= self.bin_len:
            return self.extra, v['byteOffset'] - self.bin_len + a.get('byteOffset', 0), a['count'], w
        o, n, w = self._span(ai)
        return self.d, o, n, w

    def read(self, ai):
        buf, o, n, w = self._where(ai)
        return np.frombuffer(bytes(buf[o:o + n * w * 4]), dtype='<f4').reshape(n, w).astype(np.float64)

    def write(self, ai, arr):
        buf, o, n, w = self._where(ai)
        assert arr.shape == (n, w)
        buf[o:o + n * w * 4] = arr.astype('<f4').tobytes()

    def rotations(self, clip):
        """{node: (sampler, times, quats)} of the clip's rotation channels."""
        a = self.anims[clip]; out = {}
        for c in a['channels']:
            if c['target']['path'] != 'rotation': continue
            s = a['samplers'][c['sampler']]
            out[c['target']['node']] = (s, self.read(s['input'])[:, 0], self.read(s['output']))
        return out

    def save(self, path):
        if not self.extra:
            open(path, 'wb').write(self.d); return
        jl = struct.unpack('<I', self.d[12:16])[0]
        old_bin = bytes(self.d[self.bin0:self.bin0 + struct.unpack('<I', self.d[20 + jl:24 + jl])[0]])
        binary = old_bin[:self.bin_len] + bytes(self.extra)
        while len(binary) % 4: binary += b'\0'
        self.j['buffers'][0]['byteLength'] = len(binary)
        js = json.dumps(self.j, separators=(',', ':')).encode()
        while len(js) % 4: js += b' '
        out = struct.pack('<III', 0x46546C67, 2, 12 + 8 + len(js) + 8 + len(binary))
        out += struct.pack('<II', len(js), 0x4E4F534A) + js + struct.pack('<II', len(binary), 0x004E4942) + binary
        open(path, 'wb').write(out)


def norm(q): return q / np.linalg.norm(q, axis=-1, keepdims=True)
def mul(a, b):
    ax, ay, az, aw = np.moveaxis(a, -1, 0); bx, by, bz, bw = np.moveaxis(b, -1, 0)
    return np.stack([aw * bx + ax * bw + ay * bz - az * by, aw * by - ax * bz + ay * bw + az * bx,
                     aw * bz + ax * by - ay * bx + az * bw, aw * bw - ax * bx - ay * by - az * bz], -1)
def inv(q): return q * np.array([-1, -1, -1, 1.0])
def ang(a, b): return np.degrees(2 * np.arccos(np.clip(np.abs(np.sum(a * b, -1)), 0, 1)))
def slerp(a, b, u):
    if np.dot(a, b) < 0: b = -b
    d = float(np.clip(np.dot(a, b), -1, 1)); th = np.arccos(d)
    if th < 1e-6: return norm(a * (1 - u) + b * u)
    return (np.sin((1 - u) * th) * a + np.sin(u * th) * b) / np.sin(th)


def retarget(g, spec):
    idle = g.rotations(spec['to'])
    olds = {}
    for clip, k in spec['from_ends'].items():
        for n, (_, _, q) in g.rotations(clip).items(): olds.setdefault(n, []).append(q[k])
    for bone in spec['bones']:
        n = g.index[bone]
        qs = np.array(olds[n]); qs = np.where((qs @ qs[0])[:, None] < 0, -qs, qs); old = norm(qs.mean(0))
        new = idle[n][2][0] if n in idle else np.array(g.j['nodes'][n].get('rotation', [0, 0, 0, 1.0]))
        delta = norm(mul(new, inv(old)))
        print('retarget %-12s old stand -> idle %5.1f deg' % (bone, float(ang(old, new))))
        for clip in spec['clips']:
            rot = g.rotations(clip)
            if n not in rot: continue
            s, _, q = rot[n]
            if s['output'] in g.shared: print('  skip %s %s: shared keys' % (clip, bone)); continue
            g.write(s['output'], norm(mul(delta[None], q)))


def target_pose(g, ref, n):
    clip, k = ref
    rot = g.rotations(clip)
    if n not in rot: return np.array(g.j['nodes'][n].get('rotation', [0, 0, 0, 1.0]))
    q = rot[n][2]
    if k == 'mean':
        q = np.where((q @ q[0])[:, None] < 0, -q, q); return norm(q.mean(0))
    return q[k]


def match(g, spec):
    for clip, ends in spec['clips'].items():
        rot = g.rotations(clip)
        for bone in ends.get('bones', spec['bones']):
            n = g.index.get(bone)
            if n is None or n not in rot: continue
            s, t, q = rot[n]
            if s['output'] in g.shared or len(q) < 2: continue
            one = np.array([0, 0, 0, 1.0])
            tgt = {e: ends.get(e) if ends.get(e) != 'keep' else None for e in ('start', 'end')}
            d0 = one if ends.get('start') == 'keep' else norm(mul(target_pose(g, tgt['start'], n), inv(q[0]))) if tgt['start'] else None
            d1 = one if ends.get('end') == 'keep' else norm(mul(target_pose(g, tgt['end'], n), inv(q[-1]))) if tgt['end'] else None
            if d0 is None: d0 = d1
            if d1 is None: d1 = d0
            if d0 is None: continue
            before = (float(ang(q[0], target_pose(g, tgt['start'], n))) if tgt['start'] else 0,
                      float(ang(q[-1], target_pose(g, tgt['end'], n))) if tgt['end'] else 0)
            if max(before) < 3: continue
            for i in range(len(q)):
                u = i / (len(q) - 1); u = u * u * (3 - 2 * u)
                q[i] = norm(mul(slerp(d0, d1, u), q[i]))
            g.write(s['output'], q)
            print('match %-26s %-12s start %5.1f end %5.1f deg -> 0' % (clip, bone, before[0], before[1]))


def hold_start(g, spec):
    k = spec.get('keys', 5)
    for n, (s, t, q) in g.rotations(spec['clip']).items():
        if len(q) <= k + 2 or s['output'] in g.shared: continue
        if ang(q[0], q[k]) > spec.get('min', 60) and float(ang(q[k:-1], q[k + 1:]).max()) < spec.get('still', 15):
            print('hold %-28s %-14s first %d keys held at key %d (was %5.1f deg off)' % (spec['clip'], g.names[n], k, k, float(ang(q[0], q[k]))))
            q[:k] = q[k]; g.write(s['output'], q)


def seam(g, clip, n_ease=8, tol=8.0):
    for n, (s, t, q) in g.rotations(clip).items():
        if len(q) < 4 or s['output'] in g.shared: continue
        gap = float(ang(q[-1], q[0]))
        if gap <= tol: continue
        how = []
        if ang(q[0], q[1]) > 3 * max(1.0, float(ang(q[1], q[2]))) and ang(q[-1], q[1]) < gap:
            q[0] = norm(slerp(q[-1], q[1], 0.5)); how.append('first key was a spike')
        if float(ang(q[-1], q[0])) > tol:
            k = min(n_ease, len(q) - 2)
            for i in range(k):
                u = (i + 1) / k; u = u * u * (3 - 2 * u)
                q[len(q) - k + i] = norm(slerp(q[len(q) - k + i], q[0], u))
            how.append('last %d keys eased into the first' % k)
        g.write(s['output'], q)
        print('seam %-28s %-14s %5.1f deg -> %5.1f (%s)' % (clip, g.names[n], gap, float(ang(q[-1], q[0])), ', '.join(how)))


def chain(g, spec):
    rot = g.rotations(spec['clip']); a, z = spec['from'], spec['to']
    for bone in spec['bones']:
        s, t, q = rot[g.index[bone]]
        if s['output'] in g.shared: continue
        before = float(ang(q[a:z], q[a + 1:z + 1]).max())
        for k in range(a + 1, z): q[k] = norm(slerp(q[a], q[z], (k - a) / (z - a)))
        g.write(s['output'], q)
        print('chain %-30s %-12s keys %d-%d worst step %5.1f -> %5.1f deg' % (spec['clip'], bone, a, z, before, float(ang(q[a:z], q[a + 1:z + 1]).max())))


def sample(t, q, x):
    """The rotation track (times t, keys q) at time x, linear between keys and held past the ends."""
    j = int(np.searchsorted(t, x, side='right'))
    if j <= 0: return q[0]
    if j >= len(t): return q[-1]
    return norm(slerp(q[j - 1], q[j], (x - t[j - 1]) / max(1e-9, t[j] - t[j - 1])))


def pose_from(g, spec):
    a = g.anims[spec['clip']]
    rot = g.rotations(spec['clip'])
    # the clip's densest key times
    best = max((s['input'] for s in a['samplers']), key=lambda i: g.j['accessors'][i]['count'])
    times = g.read(best)[:, 0]
    u = (times - times[0]) / max(1e-6, times[-1] - times[0])
    e0, e1, e2, e3 = spec.get('env', [0.05, 0.3, 0.75, 0.95])
    env = np.clip(np.minimum((u - e0) / max(1e-6, e1 - e0), (e3 - u) / max(1e-6, e3 - e2)), 0, 1)
    env = env * env * (3 - 2 * env)
    src = g.rotations(spec['src'][0])
    for bone in spec['bones']:
        n = g.index.get(bone)
        if n is None or n not in rot or n not in src: continue
        s_, t, q = rot[n]
        target = src[n][2][spec['src'][1]]
        if len(q) != len(times):  # too few keys of its own: sample it on the dense times, in new keys
            qq = np.array([sample(t, q, x) for x in times])
            out = np.array([norm(slerp(qq[i], target, env[i])) for i in range(len(times))])
            new_s = {'input': best, 'output': g.add_accessor(s_['output'], out), 'interpolation': 'LINEAR'}
            a['samplers'].append(new_s)
            for c in a['channels']:
                if c['target']['node'] == n and c['target']['path'] == 'rotation': c['sampler'] = len(a['samplers']) - 1
        else:
            if s_['output'] in g.shared: continue
            out = np.array([norm(slerp(q[i], target, env[i])) for i in range(len(q))])
            g.write(s_['output'], out)
        print('pose %-26s %-10s toward %s key %d (peak %.0f deg)' % (spec['clip'], bone, spec['src'][0], spec['src'][1], float(ang(out, target).min())))


def exaggerate(g, spec):
    rot = g.rotations(spec['clip']); f = float(spec['factor'])
    for bone in spec['bones']:
        n = g.index.get(bone)
        if n is None or n not in rot: continue
        s_, t, q = rot[n]
        if s_['output'] in g.shared or len(q) < 3: continue
        if spec.get('ref') == 'mean':
            m = q.copy(); m[np.sum(m * q[0], axis=1) < 0] *= -1
            ref = norm(m.mean(axis=0))
        else:
            ref = q[0]
        out = q.copy()
        for i in range(len(q)):
            d = norm(mul(inv(ref), q[i]))
            if d[3] < 0: d = -d
            th = 2 * np.arccos(np.clip(d[3], -1, 1))
            if th < 1e-6: continue
            ax = d[:3] / np.sin(th / 2)
            th2 = min(np.pi * 0.95, th * f)
            out[i] = norm(mul(ref, np.concatenate([ax * np.sin(th2 / 2), [np.cos(th2 / 2)]])))
        g.write(s_['output'], out)
        print('exaggerate %-24s %-12s x%.2f: widest turn %5.1f -> %5.1f deg' % (spec['clip'], bone, f, float(ang(q, ref).max()), float(ang(out, ref).max())))


def deflip(g, clip, limit, max_w=6):
    fixed = 0
    for n, (s, t, q) in g.rotations(clip).items():
        if len(q) < 3 or s['output'] in g.shared or s.get('interpolation', 'LINEAR') != 'LINEAR': continue
        fps = 1.0 / max(1e-6, float(np.median(np.diff(t))))
        lim = limit * 60.0 / fps  # (per key, at this clip's key rate)
        before = float(ang(q[:-1], q[1:]).max())
        for _ in range(12):
            st = ang(q[:-1], q[1:]); m = int(st.argmax())
            if st[m] <= lim: break
            for w in range(2, max_w + 1):
                a, z = max(0, m + 1 - w), min(len(q) - 1, m + w)
                if ang(q[a], q[z]) / (z - a) <= lim * 0.6: break
            for k in range(a + 1, z):
                q[k] = norm(slerp(q[a], q[z], (k - a) / (z - a)))
        after = float(ang(q[:-1], q[1:]).max())
        if after < before - 0.5:
            g.write(s['output'], q); fixed += 1
            print('deflip %-34s %-14s worst step %5.1f -> %5.1f deg (window up to %d keys each side)' % (clip, g.names[n], before, after, max_w))
    return fixed


def main(src, dst, plan_path):
    g = Glb(src); plan = json.load(open(plan_path, encoding='utf-8'))
    for c in plan.get('copy', []):
        if c['to'] not in g.anims: g.copy_clip(c['from'], c['to']); print('copy %s -> %s' % (c['from'], c['to']))
    for spec in plan.get('retarget', []): retarget(g, spec)
    for spec in plan.get('hold_start', []): hold_start(g, spec)
    for clip in plan.get('seams', []): seam(g, clip)
    if plan.get('match'): match(g, plan['match'])
    df = plan.get('deflip')
    if df:
        clips = list(g.anims) if df.get('clips', '*') == '*' else df['clips']
        for clip in clips:
            if clip not in df.get('skip', []):
                deflip(g, clip, float(df.get('limit', 75)), int(df.get('windows', {}).get(clip, df.get('window', 6))))
    for spec in plan.get('chain', []): chain(g, spec)
    for spec in plan.get('pose_from', []): pose_from(g, spec)
    for spec in plan.get('exaggerate', []): exaggerate(g, spec)
    g.save(dst)


if __name__ == '__main__':
    main(*sys.argv[1:4])
