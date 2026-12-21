# The seam and pop audit (animation-feel plan, Phase 0.4): checks a fighter's clips the way the game plays them, straight
# from the GLB (no Blender), and fails when a clip or a clip handoff is over the plan's limits.
#
#     python audit.py <fighter.glb> <models.json> <rig> [--baseline <file>] [--write-baseline] [--report <out.json>]
#
# Per clip (every animation in the GLB), sampled at 60 fps:
#   - flip: the most any bone turns in one frame (degrees). Limit: 120 (an elbow, claw or tail flipping over).
#   - jolt: the largest frame-to-frame change of a bone's angular velocity inside the clip (degrees per frame), reported.
# Per handoff (the state changes the game makes, through models.json's rigs.<rig>.states; moves start and end in the
# stance and are checked as idle > move > idle):
#   - gap: the largest difference of any bone between the end of one clip and the start of the next (degrees). A looping
#     clip can be left anywhere, so it's tested at every 3rd frame and the worst counts. Limit: 30, except handoffs
#     into or out of an attack or a hit (those snap or blend on purpose).
#   - break: the change of angular velocity across the handoff (degrees per frame), reported (the game's runtime
#     carries motion through a change; Phase 1.1).
# Rotations are compared in the skeleton's own space (each bone's turn with its parents'), so a hip turn counts on every
# bone under it, as it shows. Fingers, volume helpers, hand slots and eyes are left out.
#
# The live clips predate these limits, so a baseline (--write-baseline) records each check's current value: the audit
# then fails only a NEW check over its limit, or a known one that got worse (by more than 2 degrees). Fix a clip and
# re-write the baseline to lock the gain in. Exit code 1 on a failure.
import json, struct, sys, math
import numpy as np

FLIP, GAP, SLACK = 120.0, 30.0, 2.0
SKIP = ('finger', 'thumb', 'index', 'middle', 'ring', 'pinky', 'vol_', 'eye', 'handslot')
LOOPS = {'idle', 'walk', 'walkSlow', 'run', 'dash', 'crouch', 'shield', 'fall', 'tumble', 'fallSpecial', 'dizzy', 'respawn',
         'captured', 'stuck', 'hang', 'ledgeWait', 'air', 'lie', 'grabHold'}
HITS = ('hit', 'hitHeavy', 'tumble', 'thrown', 'capturedHit', 'shieldHit', 'ledgeTrumped', 'shieldBreak')
# the state changes the game makes (FighterView.Pick), as models.json state keys
PAIRS = [('idle', 'walk'), ('walk', 'idle'), ('idle', 'initialDash'), ('initialDash', 'run'), ('initialDash', 'dashTurn'),
         ('dashTurn', 'run'), ('idle', 'runStart'), ('runStart', 'run'), ('run', 'skid'), ('run', 'runTurn'),
         ('runTurn', 'run'), ('runTurn', 'skid'), ('skid', 'idle'), ('idle', 'turn'), ('turn', 'idle'), ('walk', 'turn'),
         ('idle', 'jumpSquat'), ('jumpSquat', 'air'), ('air', 'fall'), ('djump', 'fall'), ('air', 'djump'),
         ('fall', 'land'), ('air', 'land'), ('land', 'idle'), ('land', 'walk'), ('land', 'run'),
         ('idle', 'crouchDown'), ('crouchDown', 'crouch'), ('crouch', 'crouchUp'), ('crouchUp', 'idle'),
         ('idle', 'shieldOn'), ('shieldOn', 'shield'), ('shield', 'shieldOff'), ('shieldOff', 'idle'), ('shield', 'spotDodge'),
         ('spotDodge', 'idle'), ('shield', 'roll'), ('roll', 'idle'), ('rollBack', 'idle'), ('parry', 'idle'),
         ('hit', 'idle'), ('hitHeavy', 'tumble'), ('tumble', 'fall'), ('tumble', 'lie'), ('lie', 'getUp'), ('getUp', 'idle'),
         ('tech', 'idle'), ('techRoll', 'idle'), ('fall', 'fallSpecial'), ('fallSpecial', 'landFallSpecial'),
         ('landFallSpecial', 'idle'), ('ledgeCatch', 'ledgeWait'), ('ledgeWait', 'ledgeGetup'), ('ledgeGetup', 'idle'),
         ('ledgeWait', 'ledgeRoll'), ('ledgeRoll', 'idle'), ('ledgeWait', 'ledgeJump'), ('ledgeJump', 'fall'),
         ('fall', 'ledgeCatch'), ('airDodge', 'fall'), ('respawn', 'fall'), ('dizzy', 'idle')]


def load(p):
    d = open(p, 'rb').read()
    n = struct.unpack('<I', d[12:16])[0]
    j = json.loads(d[20:20 + n])
    o = 20 + n
    bl = struct.unpack('<I', d[o:o + 4])[0]
    return j, d[o + 8:o + 8 + bl]


def acc(j, b, i):
    a = j['accessors'][i]; v = j['bufferViews'][a['bufferView']]
    k = {'SCALAR': 1, 'VEC3': 3, 'VEC4': 4}[a['type']]
    st = v.get('byteStride', 4 * k)
    off = v.get('byteOffset', 0) + a.get('byteOffset', 0)
    if st == 4 * k:
        return np.frombuffer(b, dtype='<f4', count=a['count'] * k, offset=off).reshape(a['count'], k).astype(np.float64)
    return np.array([np.frombuffer(b, dtype='<f4', count=k, offset=off + r * st) for r in range(a['count'])], dtype=np.float64)


def qmul(a, b):  # (x, y, z, w), batched
    ax, ay, az, aw = a[..., 0], a[..., 1], a[..., 2], a[..., 3]
    bx, by, bz, bw = b[..., 0], b[..., 1], b[..., 2], b[..., 3]
    return np.stack([aw * bx + ax * bw + ay * bz - az * by, aw * by - ax * bz + ay * bw + az * bx,
                     aw * bz + ax * by - ay * bx + az * bw, aw * bw - ax * bx - ay * by - az * bz], -1)


def qinv(a): return a * np.array([-1, -1, -1, 1])


def angle(a, b):  # degrees between rotations, batched
    d = np.abs(np.sum(a * b, -1)).clip(0, 1)
    return np.degrees(2 * np.arccos(d))


def rotvec(a, b):  # the turn from a to b as a rotation vector (degrees), batched
    r = qmul(qinv(a), b)
    r = np.where(r[..., 3:4] < 0, -r, r)
    s = np.linalg.norm(r[..., :3], axis=-1, keepdims=True)
    ang = 2 * np.arctan2(s, r[..., 3:4])
    return np.degrees(np.where(s > 1e-9, r[..., :3] / np.maximum(s, 1e-12) * ang, 0 * r[..., :3]))


class Rig:
    def __init__(self, path):
        self.j, self.b = load(path)
        nodes = self.j['nodes']
        self.parent = {c: i for i, n in enumerate(nodes) for c in n.get('children', [])}
        skin = self.j['skins'][0]
        self.joints = [i for i in skin['joints'] if not any(s in (nodes[i].get('name') or '').lower() for s in SKIP)]
        self.names = [nodes[i].get('name') for i in self.joints]
        self.rest = np.array([nodes[i].get('rotation', [0, 0, 0, 1]) for i in range(len(nodes))], dtype=np.float64)
        self.anims = {a.get('name'): a for a in self.j.get('animations', [])}
        self.cache = {}

    def frames(self, clip):
        """The clip's skeleton-space bone rotations at 60 fps: (frames, bones, 4)."""
        if clip in self.cache: return self.cache[clip]
        a = self.anims.get(clip)
        if a is None: self.cache[clip] = None; return None
        tracks, dur = {}, 0.0
        for c in a['channels']:
            if c['target']['path'] != 'rotation': continue
            s = a['samplers'][c['sampler']]
            # (linear keys are blended, step keys held; a cubic spline stores 3 values a key and isn't baked here)
            interp = s.get('interpolation', 'LINEAR')
            if interp not in ('LINEAR', 'STEP'):
                raise ValueError('%s: %s keys (only LINEAR and STEP are supported)' % (clip, interp))
            t = acc(self.j, self.b, s['input'])[:, 0]; q = acc(self.j, self.b, s['output'])
            tracks[c['target']['node']] = (t, q, interp == 'STEP'); dur = max(dur, float(t[-1]))
        n = max(2, int(round(dur * 60)) + 1)
        times = np.arange(n) / 60.0
        local = np.repeat(self.rest[None], n, 0)
        for node, (t, q, step) in tracks.items():
            idx = np.clip(np.searchsorted(t, times) - 1, 0, len(t) - 2) if len(t) > 1 else np.zeros(n, int)
            if len(t) == 1: local[:, node] = q[0]; continue
            u = ((times - t[idx]) / np.maximum(t[idx + 1] - t[idx], 1e-9)).clip(0, 1)[:, None]
            if step: u = (u >= 1).astype(u.dtype)  # (a step key holds until the next one)
            q0, q1 = q[idx], q[idx + 1]
            q1 = np.where(np.sum(q0 * q1, -1, keepdims=True) < 0, -q1, q1)
            m = q0 * (1 - u) + q1 * u
            local[:, node] = m / np.linalg.norm(m, axis=-1, keepdims=True)
        world = {}
        def w(i):
            if i in world: return world[i]
            p = self.parent.get(i)
            world[i] = local[:, i] if p is None else qmul(w(p), local[:, i])
            return world[i]
        out = np.stack([w(i) for i in self.joints], 1)
        self.cache[clip] = out
        return out


def clip_checks(rig, clip):
    f = rig.frames(clip)
    if f is None or len(f) < 2: return None
    step = angle(f[:-1], f[1:])                   # (frames-1, bones)
    t, bi = np.unravel_index(int(step.argmax()), step.shape)
    out = {'flip': round(float(step.max()), 1), 'flip_at': int(t), 'flip_bone': rig.names[bi]}
    if len(f) >= 3:
        v = rotvec(f[:-1], f[1:]); d = np.linalg.norm(v[1:] - v[:-1], axis=-1)
        t, bi = np.unravel_index(int(d.argmax()), d.shape)
        out.update(jolt=round(float(d.max()), 1), jolt_at=int(t) + 1, jolt_bone=rig.names[bi])
    return out


def handoff(rig, ca, cb, loop_a):
    A, B = rig.frames(ca), rig.frames(cb)
    if A is None or B is None: return None
    ends = range(1, len(A), 3) if loop_a else [len(A) - 1]
    worst = None
    for ia in ends:
        g = angle(A[ia], B[0]); gi = int(g.argmax())
        brk = 0.0
        if ia >= 1 and len(B) > 1:
            brk = float(np.linalg.norm(rotvec(B[0], B[1]) - rotvec(A[ia - 1], A[ia]), axis=-1).max())
        if worst is None or g[gi] > worst['gap']:
            worst = {'gap': round(float(g[gi]), 1), 'gap_bone': rig.names[gi], 'break': round(brk, 1)}
    return worst


def audit(glb, models, rig_name):
    rig = Rig(glb)
    m = json.load(open(models, encoding='utf-8'))['rigs'][rig_name]
    states, moves = m.get('states', {}), m.get('moves', {})
    res = {'clips': {}, 'handoffs': {}}
    for name in sorted(rig.anims):
        c = clip_checks(rig, name)
        if c: res['clips'][name] = c
    def check(a, b, label, exempt):
        h = handoff(rig, a, b, label.split('>')[0] in LOOPS)
        if h: res['handoffs'][label] = dict(h, exempt=exempt)
    for a, b in PAIRS:
        if a in states and b in states:
            check(states[a], states[b], a + '>' + b, a in HITS or b in HITS)
    if 'idle' in states:
        for mv, v in sorted(moves.items()):
            clip = v[0] if isinstance(v, list) else v
            if clip in rig.anims:
                check(states['idle'], clip, 'idle>move:' + mv, True)
                check(clip, states['idle'], 'move:' + mv + '>idle', True)
    return res


def failures(res, base):
    bad = []
    bc, bh = (base or {}).get('clips', {}), (base or {}).get('handoffs', {})
    for name, c in res['clips'].items():
        if c['flip'] > FLIP:
            known = bc.get(name, {}).get('flip')
            if known is None or c['flip'] > known + SLACK:
                bad.append('%s: a bone turns %.0f deg in one frame (%s, frame %d; limit %.0f%s)' % (
                    name, c['flip'], c['flip_bone'], c['flip_at'], FLIP, '' if known is None else ', was %.0f' % known))
    for label, h in res['handoffs'].items():
        if h['exempt'] or h['gap'] <= GAP: continue
        known = bh.get(label, {}).get('gap')
        if known is None or h['gap'] > known + SLACK:
            bad.append('%s: %.0f deg pose gap (%s; limit %.0f%s)' % (label, h['gap'], h['gap_bone'], GAP,
                                                                     '' if known is None else ', was %.0f' % known))
    return bad


def main(argv):
    if len(argv) < 3:
        print(__doc__ or open(__file__).read().split('\nimport')[0]); return 2
    glb, models, rig = argv[:3]
    opt = argv[3:]
    def arg(k):
        return opt[opt.index(k) + 1] if k in opt and opt.index(k) + 1 < len(opt) else None
    res = audit(glb, models, rig)
    if arg('--report'): json.dump(res, open(arg('--report'), 'w'), indent=1)
    bpath = arg('--baseline')
    if '--write-baseline' in opt:
        assert bpath, '--write-baseline needs --baseline <file>'
        json.dump(res, open(bpath, 'w'), indent=1)
        print('baseline written:', bpath)
    base = json.load(open(bpath)) if bpath and '--write-baseline' not in opt else None
    over_flip = sum(1 for c in res['clips'].values() if c['flip'] > FLIP)
    gaps = [h['gap'] for h in res['handoffs'].values() if not h['exempt']]
    print('%s: %d clips, %d over the %.0f deg flip limit; %d handoffs checked, %d over the %.0f deg gap limit (median %.0f deg)' % (
        rig, len(res['clips']), over_flip, FLIP, len(gaps), sum(g > GAP for g in gaps), GAP, float(np.median(gaps)) if gaps else 0))
    if '--write-baseline' in opt: return 0  # (today's values are the baseline: nothing to fail against)
    bad = failures(res, base)
    for line in bad: print('FAIL', line)
    if not bad: print('PASS' + (' (against the baseline)' if base else ''))
    return 1 if bad else 0


if __name__ == '__main__':
    sys.exit(main(sys.argv[1:]))
