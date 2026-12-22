# Clean up a live fighter GLB's clips in place: one-frame limb flips, loop seams, and old clips whose limbs sit in another
# rest pose than the fighter's current idle.
#
#     python clip_fix.py <in.glb> <out.glb> <plan.json>
#
# The plan is a JSON object; every key is optional and the steps run in this order:
#   "copy": [{"from": "<clip>", "to": "<new clip>"}]
#       A new clip with the same keys, its own copy of the rotation values (so later steps can change one and not the
#       other). The new values go at the end of the binary buffer; nothing already there moves.
#   "author": [{"name": "<new clip>", "frames": 30, "keys": [...]}]   (with "hinges" and "scale" at the plan's top level)
#       A new clip made from key poses by author.py (see there): the base clips' poses with the body turned and the arms
#       and legs placed by two-bone IK, eased between keys and written down at 60 fps. Runs first, so every later step can
#       work on it too (a "ground" entry keeps it out of the floor).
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
#       Clips made by "author" are always skipped: they are built continuous, so a fast step in one is the strike.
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
#   "unroll": {"clips": "*" or [...], "skip": [...], "hinge_clip": "<idle clip>",
#              "chains": [["upperarm.l", "lowerarm.l", "hand.l", 110, 95], ...]}
#       A limb whose upper bone is rolled about its own length (an arm or thigh turned half a turn, so the elbow or knee
#       points the wrong way and the skin wraps like a sweet wrapper) gets that roll moved, per key, from the upper bone
#       onto the lower one: upper = upper * T^-1, lower = T * lower, with T a turn about the upper bone's own length. The
#       lower bone's world pose (and so the hand or foot, and every hitbox past the elbow or knee) stays exactly where it
#       was; only the upper bone's roll and the twist the skin shows change. T is picked per key to keep a bent elbow or
#       knee folding toward its crease (the side it folds to in "hinge_clip", in the upper bone's own frame; a fold the
#       other way crushes the skin of the elbow's point) and both bones' twist (from their rest pose) under the chain's
#       limits (degrees: upper, lower), held smooth from key to key, and zero where the limb is already fine. A chain is
#       changed only where that clearly lowers its cost. Both bones need the same key times. A clip's first and last
#       keys are held as they are (the clips before and after it still meet it), except for the upper bones listed in
#       "free_ends": {"<clip>": {"start": [...], "end": [...]}} (an end that meets a clip changed the same way).
#       A loop belongs in "skip" unless the clips around it are unrolled too: the game can leave it at any key.
#   "yaw": [{"clip": "<clip>", "node": "hips", "up": 1, "ref": "<idle clip>", "keep": ["upperleg.l", "upperleg.r"],
#            "follow": ["foot.l", "foot.r"]}]
#       Keeps a clip's body facing forward: each rotation key of the node is turned back about the up axis (axis "up" of
#       the node's parent space) by however far the node faces away from where it faces on the ref clip's first key
#       (its forward, the node's z axis, flattened onto the floor; unwrapped over the keys). For turn clips made to swing
#       the whole body round 180 degrees: the game turns the body itself on the sim's clock, so the clip keeps only the
#       limbs' and spine's part of the turn. The node's children named in "keep" are given the turn back, so they keep
#       their world pose (legs whose feet stayed planted while the hips swung round, and so faced the old way: under a
#       body held forward they would face backward, twisted half a turn at the hip). Bones named in "follow" (below a
#       "keep" bone) are turned back with the body after all (feet that stepped round with the hips). Runs before "match",
#       so a "match" entry can then ease the limbs onto the next clip's pose by the end.
#   "ground": [{"clip": "<clip>", "scale": 25.19, "tol": 0.3, "mode": "lift" | "settle", "skip": ["tail"]}]
#       Keeps the skinned body out of the floor (world y 0). It poses the mesh at each key of the hips' translation (after
#       every step above) and finds its lowest point, leaving out vertices led by bones whose names start with a "skip"
#       entry (Koko's tail). "lift" raises the hips where the body sinks more than `tol` game units (`scale`: game units per
#       model unit), the lift spread over the keys around (at most `slope` game units a key, default 0.6) so it eases in and out and
#       never falls short. "settle" lowers the
#       whole clip so its lowest point over the clip meets the floor (a grounded clip that floats). The hips move in their
#       parent's space along the world's up, so the root rule keeps the change. A clip with no hips translation gets one.
#       Runs after "climb", before "retime".
#   "rehinge": ["<clip>", ...]   (with "hinges" at the plan's top level)
#       Puts each clip's elbows and knees back on their hinges in place (author.py's rehinge): every joint stays where it
#       is and every hand and foot faces the same way; only the arm and leg bones' roll about their length changes, so a
#       joint that bent sideways bends about its hinge. Runs after "ground", before "retime".
#   "rehinge_joint": ["<clip>", ...]   (with "hinges" at the plan's top level)
#       For limbs bent against their hinge (a knee bent backward): every shoulder / hip, wrist / ankle and the way each
#       hand and foot faces stay put, and the elbow / knee moves round to the side its hinge bends to (mirrored across the
#       hip-ankle line), instead of the bone rolling half a turn. Runs after "rehinge".
#   "retime": [{"clip": "<clip>", "map": [[0, 0], [12, 3], [20, 11]]}]
#       Moves a clip's keys in time: "map" is [old frame, new frame] points (60 fps), joined by straight lines and carried on
#       past the last point at the same speed. Squeezes a still lead-in (frames 0-12 into 0-3 above) so a clip played over a
#       short state shows its motion, not its wait. Changes only key times (the clip's time accessors, copied first where
#       another clip shares them). Runs last.
#   "translate": [{"node": "hips", "up": 2, "swap": [1, 2], "clips": {"<clip>": [<start dz>, <end dz>] | "flatten"}}]
#       Runs last. Fixes a translation channel's keys (model units, in the node's parent space). "swap" exchanges two
#       axes first (Koko's old clips store the hips' height in y; his rig's root is turned so z is up). Then, along axis
#       "up": a pair adds a height offset eased linearly from the first value at the clip's start to the second at its end
#       (each end of the clip set standing on the floor); "flatten" holds the axis at the node's rest value for the whole
#       clip (how the game showed it before it kept the hips' rise and fall); "rest" holds every axis at the rest value
#       (a climb whose node carries the whole body up and over a ledge the game's sim already moves it across).
#   "climb": [{"clip": "<clip>", "root": "root", "hips": "hips", "up": 1, "fwd": 2, "scale": 25.19, "total": 33,
#              "rise": 18, "hang": [7.8, 23.4], "top_in": 7.72, "after": 0.35}]
#       Runs after "translate". A ledge climb authored as if the body stayed put at the hang spot (its own root node
#       carries it up and over) while the game's sim also lifts the fighter from the hang spot (hang x outside, hang y
#       below the ledge) onto the stage over `rise` of `total` frames (up 1.3x as fast as across, then `after` units a
#       frame inward). The root node's keys are re-made so the body's authored path (root plus hips, from its first key)
#       is stretched to the sim's whole move and the sim's own progress is taken off: on screen the body climbs the way
#       it was authored, starts at the hang and ends standing where the sim puts it. "scale" is game units per model
#       unit. A roll off the ledge gives "after": 0 (the sim's roll travel is the roll's own).
#
# Apart from "copy", "translate" and "climb", only rotation key values change, in the binary buffer in place: the key times, counts, meshes,
# skin and every other byte stay as they are. Every change is printed. An output accessor that two channels share is never edited.
import json, os, struct, sys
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
        if not self.extra and not getattr(self, 'json_dirty', False):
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


def twist_of(q, a):
    """Signed turn (degrees, -180..180) of rotation q about unit axis a, splitting q as swing * twist."""
    t = np.degrees(2 * np.arctan2(np.sum(q[..., :3] * a, -1), q[..., 3]))
    return (t + 180) % 360 - 180


def about(a, deg):
    h = np.radians(np.asarray(deg, float)) / 2
    return np.concatenate([np.multiply.outer(np.sin(h), a), np.cos(h)[..., None]], -1)


UNROLL_CHAINS = [['upperarm.%s' % s, 'lowerarm.%s' % s, 'hand.%s' % s, 110, 95] for s in 'lr'] + \
                [['upperleg.%s' % s, 'lowerleg.%s' % s, 'foot.%s' % s, 60, 35] for s in 'lr']


def unroll(g, spec):
    clips = list(g.anims) if spec.get('clips', '*') == '*' else spec['clips']
    X = np.arange(-180, 180, 5.0); K = len(X)
    wrap = lambda d: (d + 180) % 360 - 180
    trans = (np.abs(wrap(X[:, None] - X[None])) / 30) ** 2
    node = lambda i: g.j['nodes'][i]
    def rot_vec(q, v):  # rotate v (3,) by each quaternion of q (F,4)
        u = q[..., :3]; w = q[..., 3:4]
        t = 2 * np.cross(u, np.broadcast_to(v, u.shape))
        return np.broadcast_to(v, u.shape) + w * t + np.cross(u, t)
    def bend(ql, au, al):  # the fold's normal (upper bone's frame) and the fold angle (degrees)
        f = rot_vec(ql, al); n = np.cross(au, f)
        return n / np.maximum(np.linalg.norm(n, axis=-1, keepdims=True), 1e-9), np.degrees(np.arccos(np.clip(f @ au, -1, 1)))
    hrot = g.rotations(spec['hinge_clip']) if spec.get('hinge_clip') in g.anims else {}
    for clip in clips:
        if clip in spec.get('skip', []) or clip not in g.anims: continue
        rot = g.rotations(clip)
        for up, lo, end, Lu, Ll in spec.get('chains', UNROLL_CHAINS):
            iu, il, ie = g.index.get(up), g.index.get(lo), g.index.get(end)
            if None in (iu, il, ie) or iu not in rot or il not in rot: continue
            su, t, qu = rot[iu]; sl, t2, ql = rot[il]
            if su['output'] in g.shared or sl['output'] in g.shared: continue
            if len(t) != len(t2) or np.abs(t - t2).max() > 1e-5:
                print('unroll %-26s %-11s skipped: the two bones have different key times' % (clip, up)); continue
            ru = np.array(node(iu).get('rotation', [0, 0, 0, 1.0])); rl = np.array(node(il).get('rotation', [0, 0, 0, 1.0]))
            au = np.array(node(il)['translation'], float); au /= np.linalg.norm(au)
            al = np.array(node(ie)['translation'], float); al /= np.linalg.norm(al)
            tu = twist_of(mul(inv(ru)[None], qu), au)
            F = len(qu)
            tl = np.stack([twist_of(mul(inv(rl)[None], mul(about(au, x)[None], ql)), al) for x in X], 1)
            over = lambda d, L: np.maximum(0, np.abs(d) - 0.8 * L) / L
            cost = over(wrap(tu[:, None] - X[None]), Lu) ** 2 + over(tl, Ll) ** 2
            if il in hrot:  # the fold: its normal turns with T (a turn about the upper bone's length)
                hn, _ = bend(hrot[il][2], au, al); H = hn.mean(0); H /= np.linalg.norm(H)
                n, flex = bend(ql, au, al)
                wgt = np.clip((flex - 20) / 40, 0, 1)
                for k, x in enumerate(X):
                    off = np.degrees(np.arccos(np.clip(np.sum(rot_vec(about(au, np.full(F, x)), n) * H, -1), -1, 1)))
                    cost[:, k] += 2 * wgt * (np.maximum(0, off - 40) / 90) ** 2
            base = cost[:, int(np.argmin(np.abs(X)))].copy()
            cost = cost + 0.01 * (X[None] / 90) ** 2
            free = spec.get('free_ends', {}).get(clip, {})  # the ends stay as they were, so the clips before and after still meet
            if up not in free.get('start', []): cost[0] += 10 * (X / 30) ** 2
            if up not in free.get('end', []): cost[-1] += 10 * (X / 30) ** 2
            dt = np.maximum(1, np.r_[1, np.diff(t)] * 60)
            acc = cost[0].copy(); back = np.zeros((F, K), int)
            for f in range(1, F):
                m = acc[:, None] + trans / dt[f]
                back[f] = m.argmin(0); acc = m.min(0) + cost[f]
            k = np.zeros(F, int); k[-1] = int(acc.argmin())
            for f in range(F - 1, 0, -1): k[f - 1] = back[f, k[f]]
            x = X[k]
            tl0 = tl[:, int(np.argmin(np.abs(X)))]
            before, after = float(base.sum()), float((cost[np.arange(F), k] - 0.01 * (x / 90) ** 2).sum())
            if base.max() < 0.05 or after > 0.7 * before or not np.any(x): continue
            T = about(au, x)
            nu, nl = norm(mul(qu, inv(T))), norm(mul(T, ql))
            for q in (nu, nl):
                for i in range(1, F):
                    if np.dot(q[i], q[i - 1]) < 0: q[i] = -q[i]
            assert ang(norm(mul(nu, nl)), norm(mul(qu, ql))).max() < 0.05, 'unroll moved the lower bone'
            g.write(su['output'], nu); g.write(sl['output'], nl)
            print('unroll %-26s %-11s twist up to %3.0f/%3.0f deg -> %3.0f/%3.0f, cost %.2f -> %.2f (moved up to %3.0f deg)' % (
                clip, up, np.abs(tu).max(), np.abs(tl0).max(), np.abs(wrap(tu - x)).max(), np.abs(tl[np.arange(F), k]).max(), before, after, np.abs(x).max()))


def parent_of(g, k):
    for i, nd in enumerate(g.j['nodes']):
        if k in nd.get('children', []): return i
    return None


def rot_at(g, clip, node, times):  # a node's rotation in a clip at the given times (its rest rotation if it has no keys)
    for c in g.anims[clip]['channels']:
        if c['target'].get('node') == node and c['target']['path'] == 'rotation':
            sm = g.anims[clip]['samplers'][c['sampler']]
            t = g.read(sm['input'])[:, 0]; q = norm(g.read(sm['output']))
            return np.array([sample(t, q, x) for x in times])
    r = np.array(g.j['nodes'][node].get('rotation', [0, 0, 0, 1.0]))
    return np.broadcast_to(r, (len(times), 4)).copy()


def rot_vec(q, v):  # each vector v turned by its quaternion q
    u, w = q[..., :3], q[..., 3:]
    return v + 2 * np.cross(u, np.cross(u, v) + w * v)


def about_each(a, deg):  # a turn about each axis a by its own angle (degrees)
    h = np.radians(np.asarray(deg, float))[..., None] / 2
    return np.concatenate([a * np.sin(h), np.cos(h)], -1)


def yaw(g, spec):
    clip, n = spec['clip'], g.index[spec['node']]
    up = np.zeros(3); up[int(spec.get('up', 1))] = 1

    def facing(q):  # the node's forward (its z axis turned by q), as a heading about `up` in degrees
        x, y, z, w = q[..., 0], q[..., 1], q[..., 2], q[..., 3]
        f = np.stack([2 * (x * z + w * y), 2 * (y * z - w * x), 1 - 2 * (x * x + y * y)], -1)
        f = f - np.multiply.outer(f @ up, up)
        a, b = np.roll(up, 1), np.roll(up, 2)  # two floor axes, a x b = up: a turn about up takes a toward b
        return np.degrees(np.arctan2(f @ b, f @ a))

    def rot_key(name):
        a = g.anims[name]
        for c in a['channels']:
            if c['target'].get('node') == n and c['target']['path'] == 'rotation':
                return a['samplers'][c['sampler']]['output']

    ref = facing(norm(g.read(rot_key(spec['ref']))[0])) if spec.get('ref') else 0.0
    out = rot_key(clip)
    assert out not in g.shared, 'yaw: a shared output accessor'
    q = norm(g.read(out))
    turn = np.degrees(np.unwrap(np.radians(facing(q) - ref)))
    qn = norm(mul(about(up, -turn), q))
    g.write(out, qn)
    hips_t = g.read(next(a_['input'] for a_ in g.anims[clip]['samplers'] if a_['output'] == out))[:, 0]
    # "keep" bones get the turn back (their world pose stays as it was), then "follow" bones are turned back with the body
    for names, sign in ((spec.get('keep', []), 1), (spec.get('follow', []), -1)):
        for name in names:
            k = g.index[name]
            sm = next(a_ for c in g.anims[clip]['channels'] if c['target'].get('node') == k and c['target']['path'] == 'rotation'
                      for a_ in [g.anims[clip]['samplers'][c['sampler']]])
            assert sm['output'] not in g.shared, 'yaw: a shared output accessor'
            tk = g.read(sm['input'])[:, 0]; qk = norm(g.read(sm['output']))
            # its parent's rotation in the node's parent space at these keys (the chain below the node, as edited so far)
            chain, p_ = [], parent_of(g, k)
            while p_ is not None and p_ != n: chain.append(p_); p_ = parent_of(g, p_)
            assert p_ == n, 'yaw: %s is not below %s' % (name, spec['node'])
            pw = np.broadcast_to(np.array([0, 0, 0, 1.0]), qk.shape).copy()
            for node in [n] + chain[::-1]: pw = norm(mul(pw, rot_at(g, clip, node, tk)))
            j = np.clip(np.searchsorted(hips_t, tk - 1e-6), 0, len(hips_t) - 1)  # (baked at the same rate as the node)
            ax = rot_vec(inv(pw), np.broadcast_to(up, (len(j), 3)))
            g.write(sm['output'], norm(mul(about_each(ax, sign * turn[j]), qk)))
    print('yaw %-30s %s faced %4.0f .. %4.0f deg off forward (range %4.0f .. %4.0f): turned back'
          % (clip, spec['node'], turn[0], turn[-1], turn.min(), turn.max()))


def retime(g, spec):
    clip = spec['clip']; a = g.anims[clip]
    pts = np.array(spec['map'], float) / 60.0
    assert len(pts) >= 2 and np.all(np.diff(pts[:, 0]) > 0) and np.all(np.diff(pts[:, 1]) > 0), 'retime: map must rise'

    def warp(t):
        k = (pts[-1, 1] - pts[-2, 1]) / (pts[-1, 0] - pts[-2, 0])
        return np.where(t <= pts[-1, 0], np.interp(t, pts[:, 0], pts[:, 1]), pts[-1, 1] + (t - pts[-1, 0]) * k)

    elsewhere = {s_['input'] for an in g.j['animations'] if an is not a for s_ in an['samplers']}
    done = {}
    for s_ in a['samplers']:
        ai = s_['input']
        if ai in done: s_['input'] = done[ai]; continue
        new = g.add_accessor(ai, g.read(ai)) if ai in elsewhere else ai
        t = warp(g.read(new)[:, 0])
        g.write(new, t[:, None])
        acc = g.j['accessors'][new]; acc['min'] = [float(np.float32(t.min()))]; acc['max'] = [float(np.float32(t.max()))]
        done[ai] = new; s_['input'] = new
    g.json_dirty = True
    end = max(float(g.read(s_['input'])[-1, 0]) for s_ in a['samplers'])
    print('retime %-30s map %s (frames): now %.1f frames long' % (clip, spec['map'], end * 60))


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


def translate(g, spec):
    node = g.index[spec['node']]; up = int(spec.get('up', 1)); sw = spec.get('swap')
    rest = g.j['nodes'][node].get('translation', [0, 0, 0])
    for clip, how in spec['clips'].items():
        a = g.anims[clip]
        ch = [c for c in a['channels'] if c['target']['node'] == node and c['target']['path'] == 'translation']
        if not ch: print('translate %-24s no %s translation' % (clip, spec['node'])); continue
        sm = a['samplers'][ch[0]['sampler']]
        assert sm['output'] not in g.shared, 'shared translation output in ' + clip
        t = g.read(sm['input'])[:, 0]; v = g.read(sm['output'])
        before = v[:, up].copy()
        if sw: v[:, [sw[0], sw[1]]] = v[:, [sw[1], sw[0]]]
        if how == 'flatten':
            v[:, up] = rest[up]
        elif how == 'rest':
            v[:, :] = rest
        else:
            u = (t - t[0]) / max(t[-1] - t[0], 1e-9)
            v[:, up] += how[0] + (how[1] - how[0]) * u
        g.write(sm['output'], v)
        print('translate %-24s %s: up %.3f..%.3f -> %.3f..%.3f' % (clip, how if how in ('flatten', 'rest') else 'swap+ramp' if sw else 'ramp',
              before.min(), before.max(), v[:, up].min(), v[:, up].max()))


def climb(g, spec):
    a = g.anims[spec['clip']]; up, fw = int(spec.get('up', 1)), int(spec.get('fwd', 2))
    def chan(node):
        ni = g.index[node]
        ch = [c for c in a['channels'] if c['target']['node'] == ni and c['target']['path'] == 'translation']
        sm = a['samplers'][ch[0]['sampler']]
        return sm, g.read(sm['input'])[:, 0], g.read(sm['output'])
    rs, rt, rv = chan(spec['root'])
    assert rs['output'] not in g.shared, 'shared root translation in ' + spec['clip']
    _, ht, hv = chan(spec['hips'])
    rest = g.j['nodes'][g.index[spec['root']]].get('translation', [0, 0, 0])
    sc, total, rise = float(spec['scale']), float(spec['total']), float(spec['rise'])
    hx, hy = spec['hang']; top_in, after = float(spec['top_in']), float(spec.get('after', 0))
    hips = np.stack([np.interp(rt, ht, hv[:, k]) for k in range(3)], 1)
    s = (rt - rt[0]) / max(rt[-1] - rt[0], 1e-9) * total
    sim_up = hy * np.minimum(1, 1.3 * s / rise) / sc
    sim_fw = ((hx + top_in) * np.minimum(1, s / rise) + after * np.maximum(0, s - rise)) / sc
    a_up = rv[:, up] - rest[up] + hips[:, up] - hips[0, up]
    a_fw = rv[:, fw] - rest[fw] + hips[:, fw] - hips[0, fw]
    ky = (sim_up[-1] + hips[-1, up] - hips[0, up]) / a_up[-1]
    kf = sim_fw[-1] / a_fw[-1]
    before = rv.copy()
    rv[:, up] = rest[up] + a_up * ky - sim_up - (hips[:, up] - hips[0, up])
    rv[:, fw] = rest[fw] + a_fw * kf - sim_fw
    g.write(rs['output'], rv)
    print('climb %-28s stretch up x%.2f fwd x%.2f: root up %.1f..%.1f -> %.1f..%.1f, fwd %.1f..%.1f -> %.1f..%.1f (game units)' % (
        spec['clip'], ky, kf, before[:, up].min() * sc, before[:, up].max() * sc, rv[:, up].min() * sc, rv[:, up].max() * sc,
        before[:, fw].min() * sc, before[:, fw].max() * sc, rv[:, fw].min() * sc, rv[:, fw].max() * sc))


def hips_translation(g, clip, node):
    """(sampler, times, values) of a node's translation in a clip; adds a channel holding its rest position if it has none."""
    a = g.anims[clip]
    ch = [c for c in a['channels'] if c['target']['node'] == node and c['target']['path'] == 'translation']
    if not ch:
        ins = max({sm['input'] for sm in a['samplers']}, key=lambda i: g.j['accessors'][i]['count'])
        like = next(i for i, ac in enumerate(g.j['accessors']) if ac['type'] == 'VEC3' and ac['componentType'] == 5126)
        n = g.j['accessors'][ins]['count']
        rest = np.array(g.j['nodes'][node].get('translation', [0, 0, 0.0]))
        out = g.add_accessor(like, np.repeat(rest[None], n, 0))
        a['samplers'].append({'input': ins, 'output': out, 'interpolation': 'LINEAR'})
        a['channels'].append({'sampler': len(a['samplers']) - 1, 'target': {'node': node, 'path': 'translation'}})
        g.json_dirty = True
        ch = [a['channels'][-1]]
    sm = a['samplers'][ch[0]['sampler']]
    if sm['output'] in g.shared:
        sm['output'] = g.add_accessor(sm['output'], g.read(sm['output'])); g.json_dirty = True
        uses = {}
        for an in g.j['animations']:
            for x in an['samplers']: uses[x['output']] = uses.get(x['output'], 0) + 1
        g.shared = {k for k, v in uses.items() if v > 1}
    return sm, g.read(sm['input'])[:, 0], g.read(sm['output'])


def ground(g, spec, poser):
    clip = spec['clip']; node = g.index[spec.get('node', 'hips')]
    sc = float(spec['scale']); tol = float(spec.get('tol', 0.3)) / sc; mode = spec.get('mode', 'lift')
    skip = tuple(spec.get('skip', []))
    b = poser.body
    keep = np.array([not g.names[int(d)].startswith(skip) for d in b['dom']]) if skip else np.ones(len(b['pos']), bool)
    sm, t, v = hips_translation(g, clip, node)
    T, R, S = poser.local(clip, t); W = poser.world(T, R, S)
    low = poser.skin(W)[:, keep, 1].min(1)
    if mode == 'settle':
        L = np.full(len(t), -max(0.0, low.min()))
    else:
        raw = np.maximum(0.0, -tol - low)
        # the least lift that is never short and changes by at most `slope` game units a key (eases in and out of a dip
        # without raising the keys around it more than that), then softened a little
        sl = float(spec.get('slope', 0.6)) / sc; L = raw.copy()
        for i in range(1, len(L)): L[i] = max(L[i], L[i - 1] - sl)
        for i in range(len(L) - 2, -1, -1): L[i] = max(L[i], L[i + 1] - sl)
        for _ in range(2): L = np.maximum(raw, np.convolve(np.r_[L[:1], L, L[-1:]], np.array([1, 2, 1.0]) / 4, 'valid'))
    p = poser.parent[node]
    for i in range(len(t)):
        if abs(L[i]) < 1e-9: continue
        M = W[i, p, :3, :3] if p >= 0 else np.eye(3)
        v[i] = v[i] + np.linalg.solve(M, np.array([0, L[i], 0]))
    g.write(sm['output'], v)
    T, R, S = poser.local(clip, t); low2 = poser.skin(poser.world(T, R, S))[:, keep, 1].min(1)
    print('ground %-34s %-6s lowest %.2f -> %.2f, highest low %.2f -> %.2f (game units), %d keys moved' % (
        clip, mode, low.min() * sc, low2.min() * sc, low.max() * sc, low2.max() * sc, int((np.abs(L) > 1e-9).sum())))


def main(src, dst, plan_path):
    g = Glb(src); plan = json.load(open(plan_path, encoding='utf-8'))
    for c in plan.get('copy', []):
        if c['to'] not in g.anims: g.copy_clip(c['from'], c['to']); print('copy %s -> %s' % (c['from'], c['to']))
    if plan.get('author'):
        sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
        from skin_eval import Poser
        import author as au
        poser = Poser(g); nodes = sorted({int(n) for n in poser.body['joints']})
        for spec in plan['author']:
            spec = dict(spec, hinges=spec.get('hinges') or plan.get('hinges'), scale=spec.get('scale') or plan.get('scale'))
            T, R = au.author(g, spec, poser)
            bases = sorted({k['from'][0] for k in spec['keys'] if 'from' in k})
            au.write_clip(g, spec['name'], T, R, nodes, g.index['hips'], bases, au.author.last_S)
            print('author %-34s %d frames from %d keys' % (spec['name'], int(spec['frames']), len(spec['keys'])))
    for spec in plan.get('retarget', []): retarget(g, spec)
    for spec in plan.get('hold_start', []): hold_start(g, spec)
    for clip in plan.get('seams', []): seam(g, clip)
    for spec in plan.get('yaw', []): yaw(g, spec)
    if plan.get('match'): match(g, plan['match'])
    df = plan.get('deflip')
    if df:
        clips = list(g.anims) if df.get('clips', '*') == '*' else df['clips']
        for clip in clips:
            # (an authored clip is built continuous: a fast step in it is a strike, not a flip, so deflip leaves it alone)
            if clip not in df.get('skip', []) and clip not in {sp['name'] for sp in plan.get('author', [])}:
                deflip(g, clip, float(df.get('limit', 75)), int(df.get('windows', {}).get(clip, df.get('window', 6))))
    for spec in plan.get('chain', []): chain(g, spec)
    for spec in plan.get('pose_from', []): pose_from(g, spec)
    for spec in plan.get('exaggerate', []): exaggerate(g, spec)
    if plan.get('unroll'): unroll(g, plan['unroll'])
    for spec in plan.get('translate', []): translate(g, spec)
    for spec in plan.get('climb', []): climb(g, spec)
    if plan.get('ground'):
        sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
        from skin_eval import Poser
        poser = Poser(g)
        for spec in plan['ground']: ground(g, spec, poser)
    if plan.get('rehinge'):
        sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
        from skin_eval import Poser
        import author as au
        au.rehinge(g, {'clips': plan['rehinge'], 'hinges': plan['hinges']}, Poser(g))
    if plan.get('rehinge_joint'):
        sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
        from skin_eval import Poser
        import author as au
        au.rehinge(g, {'clips': plan['rehinge_joint'], 'hinges': plan['hinges']}, Poser(g), move_joint=True)
    for spec in plan.get('retime', []): retime(g, spec)
    g.save(dst)


if __name__ == '__main__':
    main(*sys.argv[1:4])
