# Make Darwin's Meshy-made moves (the Darwin_M_* cuts, tools/rigfix/meshy_swap.py) read bigger, and start and end them
# in his fight stance, so they hand over to the idle like the moves animate.py bakes.
#
#     python meshy_amp.py <in.glb> <out.glb> <models.json> [--write-models]
#
# For each clip in CLIPS:
# * every bone's turn is resampled at 30 fps;
# * "amp": the body and upper arms (AMP_BONES) turn that much further away from where the clip starts (1.2 = 20% more
#   wind-up and follow-through); the hips keep their own height and travel;
# * "hold": the pose at the strike ("at": the models.json impact, in seconds) is held that much longer;
# * "settle": after the held strike, the rest of the clip eases from the strike pose straight back into the stance
#   (in place of the clip's own follow-through);
# * the first LEAD_IN and the last LEAD_OUT seconds blend from and back into the idle's first pose (Darwin_IdleFight),
#   every bone, the fingers too, so the move starts and ends where the stance is.
# * an arm that would swing behind his back (the hand more than BEHIND_MAX behind the chest's back, in the chest's own
#   frame: the same measure as the distortion scan) is eased toward the idle's arm just enough to keep it beside him,
#   faded over a few frames either side so nothing pops.
# With --write-models, models.json "rigs".darwin."moves" gets each clip's new impact fraction (the strike lands at the same
# time into the clip; the clip is longer by the hold).
import json, sys, os
import numpy as np
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from meshy_fists import load, save, read, add  # (GLB read / write helpers)
import meshy_retarget as MR

CLIPS = {
    'Darwin_M_FSmash':   {'amp': 1.25, 'hold': 0.10, 'settle': True},  # (Meshy's follow-through curls the arm up by his head)
    'Darwin_M_USmash':   {'amp': 1.20, 'hold': 0.10},
    'Darwin_M_NSpecial': {'amp': 1.15, 'hold': 0.06},
    'Darwin_M_SSpecial': {'amp': 1.20, 'hold': 0.08},
    'Darwin_M_DSpecial': {'amp': 1.15, 'hold': 0.06},
}
MOVE_OF = {'Darwin_M_FSmash': 'fsmash', 'Darwin_M_USmash': 'usmash', 'Darwin_M_NSpecial': 'nspecial',
           'Darwin_M_SSpecial': 'sspecial', 'Darwin_M_DSpecial': 'dspecial'}
AMP_BONES = ('hips', 'spine', 'spine1', 'chest', 'upperarm.l', 'upperarm.r')
IDLE = 'Darwin_IdleFight'
LEAD_IN, LEAD_OUT, FPS = 0.10, 0.20, 30.0
BACK = -0.194      # the back of his chest, metres behind the chest joint (the distortion scan's bind-pose measure)
BEHIND_MAX = -0.08  # (negative: the hand stays at least this far in front of that)


def qmul(a, b):
    x1, y1, z1, w1 = a.T; x2, y2, z2, w2 = b.T
    return np.stack([w1 * x2 + x1 * w2 + y1 * z2 - z1 * y2, w1 * y2 - x1 * z2 + y1 * w2 + z1 * x2,
                     w1 * z2 + x1 * y2 - y1 * x2 + z1 * w2, w1 * w2 - x1 * x2 - y1 * y2 - z1 * z2], -1)


def qinv(q): return q * np.array([-1, -1, -1, 1.0])


def qpow(q, k):  # (unit quaternions, shortest way round)
    q = np.where(q[:, 3:4] < 0, -q, q)
    ang = 2 * np.arccos(np.clip(q[:, 3], -1, 1)); s = np.sin(ang / 2)
    ax = np.where(s[:, None] > 1e-8, q[:, :3] / np.maximum(s, 1e-8)[:, None], 0)
    a2 = ang * k / 2
    return np.concatenate([ax * np.sin(a2)[:, None], np.cos(a2)[:, None]], 1)


def slerp(a, b, t):
    a = np.array(a, float); b = np.array(b, float); t = np.asarray(t, float)[:, None]
    b = np.where((a * b).sum(-1, keepdims=True) < 0, -b, b)
    d = np.clip((a * b).sum(-1, keepdims=True), -1, 1); th = np.arccos(d); s = np.sin(th)
    w0 = np.where(s > 1e-6, np.sin((1 - t) * th) / np.where(s > 1e-6, s, 1), 1 - t)
    w1 = np.where(s > 1e-6, np.sin(t * th) / np.where(s > 1e-6, s, 1), t)
    q = w0 * a + w1 * b
    return q / np.linalg.norm(q, axis=-1, keepdims=True)


def sample(times, vals, t, rot):
    i = np.clip(np.searchsorted(times, t, side='right') - 1, 0, len(times) - 1); j2 = np.minimum(i + 1, len(times) - 1)
    span = np.where(times[j2] > times[i], times[j2] - times[i], 1)
    u = np.clip((t - times[i]) / span, 0, 1)
    if rot: return slerp(vals[i], vals[j2], u)
    return vals[i] + (vals[j2] - vals[i]) * u[:, None]


def smooth(u): u = np.clip(u, 0, 1); return u * u * (3 - 2 * u)


def frame_pose(rig, new, f):
    T, R = {}, {}
    for (node, path), v in new.items():
        if path == 'rotation': R[node] = MR.q2m(v[f])
        else: T[node] = v[f]
    return T, R


def axes(rig):
    """The fighter's forward / up in the GLB's world, and the chest's bind-pose world turn."""
    P, W = rig.world({}, {})
    i = rig.idx
    fwd = P[i['toes.l']] - P[i['foot.l']]; fwd[1] = 0; fwd /= np.linalg.norm(fwd)
    return fwd, W[i['chest']]


def behind(rig, T, R, side, fwd, chest0):
    P, W = rig.world(T, R)
    i = rig.idx
    turn = W[i['chest']] @ chest0.T
    f = turn @ fwd
    return BACK - (P[i['hand.' + side]] - P[i['chest']]) @ f


def keep_beside(rig, new, idle, side, n):
    fwd, chest0 = axes(rig)
    i = rig.idx
    arm = [i[b + '.' + side] for b in ('upperarm', 'lowerarm')]
    alpha = np.zeros(n)
    for f in range(n):
        T, R = frame_pose(rig, new, f)
        if behind(rig, T, R, side, fwd, chest0) <= BEHIND_MAX: continue
        lo, hi = 0.0, 1.0
        for _ in range(10):  # the least blend toward the idle's arm that keeps the hand beside him
            m = (lo + hi) / 2
            R2 = dict(R)
            for nd in arm:
                q = MR.slerp(new[(nd, 'rotation')][f], idle[(nd, 'rotation')], m)
                R2[nd] = MR.q2m(q)
            if behind(rig, T, R2, side, fwd, chest0) <= BEHIND_MAX: hi = m
            else: lo = m
        alpha[f] = hi
    if not alpha.any(): return
    # widen and soften: a few frames to ease in and out of the correction
    a = np.array([alpha[max(0, f - 3):f + 4].max() for f in range(n)])
    k = np.array([1, 2, 3, 2, 1.0]); k /= k.sum()
    a = np.maximum(alpha, np.convolve(np.pad(a, 2, mode='edge'), k, mode='valid'))
    for nd in arm:
        v = new[(nd, 'rotation')]
        new[(nd, 'rotation')] = slerp(v, np.repeat(idle[(nd, 'rotation')][None], n, 0), a)
    print('   %s arm kept beside him on %d frames (most %.2f toward the idle)' % (side, int((alpha > 0).sum()), alpha.max()))


def main(src, dst, models_p, write_models):
    j, b = load(src)
    names = [n.get('name', '') for n in j['nodes']]
    anims = {a['name']: a for a in j['animations']}
    models = json.load(open(models_p, encoding='utf-8'))
    rig_moves = models['rigs']['darwin']['moves']
    rig = MR.Rig(j)
    idle = {}
    for ch in anims[IDLE]['channels']:
        v = read(j, b, anims[IDLE]['samplers'][ch['sampler']]['output'])
        idle[(ch['target']['node'], ch['target']['path'])] = v[0].copy()
    for name, cfg in CLIPS.items():
        a = anims[name]
        T = max(float(read(j, b, s['input'])[-1, 0]) for s in a['samplers'])
        move = MOVE_OF[name]
        ti = rig_moves[move][1] * T
        h = cfg['hold']
        n = int(round((T + h) * FPS)) + 1
        tn = np.arange(n) / FPS
        ts = np.where(tn <= ti, tn, ti + np.maximum(0, tn - ti - h))  # source time for each new frame: the strike held
        w = smooth(tn / LEAD_IN) * smooth((tn[-1] - tn) / LEAD_OUT)  # 0 at both ends: the idle's pose
        if cfg.get('settle'):
            after = tn > ti + h
            ts = np.where(after, ti, ts)
            w = np.minimum(w, 1 - smooth((tn - ti - h) / (tn[-1] - ti - h)))
        tacc = add(j, b, tn[:, None], 'SCALAR')
        chans, samps, new = [], [], {}
        for ch in a['channels']:
            s = a['samplers'][ch['sampler']]; node, path = ch['target']['node'], ch['target']['path']
            if path not in ('rotation', 'translation'): continue
            times = read(j, b, s['input'])[:, 0]; vals = read(j, b, s['output']).astype(float)
            rot = path == 'rotation'
            v = sample(times, vals, ts, rot)
            if rot and names[node] in AMP_BONES:
                q0 = np.repeat(v[:1], len(v), 0)
                v = qmul(q0, qpow(qmul(qinv(q0), v), cfg['amp']))
            base = idle.get((node, path))
            if base is not None:
                if rot: v = slerp(np.repeat(base[None], len(v), 0), v, w)
                else: v = base[None] + (v - base[None]) * w[:, None]
            new[(node, path)] = v
        for side in 'lr':
            keep_beside(rig, new, idle, side, n)
        for (node, path), v in new.items():
            samps.append({'input': tacc, 'output': add(j, b, v, 'VEC4' if path == 'rotation' else 'VEC3'), 'interpolation': 'LINEAR'})
            chans.append({'sampler': len(samps) - 1, 'target': {'node': node, 'path': path}})
        a['samplers'], a['channels'] = samps, chans
        frac = round(ti / tn[-1], 4)
        print('%-20s %.3fs -> %.3fs, strike at %.3fs (fraction %.4f -> %.4f), amp %.2f'
              % (name, T, tn[-1], ti, rig_moves[move][1], frac, cfg['amp']))
        if write_models:
            rig_moves[move] = [name, frac]
            for amp, base_move in (('nspecialAmp', 'nspecial'), ('sspecialAmp', 'sspecial'), ('dspecialAmp', 'dspecial'), ('burst', 'dspecial')):
                if base_move == move and amp in rig_moves: rig_moves[amp] = [name, frac]
    save(dst, j, b)
    if write_models:
        with open(models_p, 'w', encoding='utf-8', newline='\n') as f:
            f.write(json.dumps(models, indent=2, ensure_ascii=False) + '\n')


if __name__ == '__main__':
    main(sys.argv[1], sys.argv[2], sys.argv[3], '--write-models' in sys.argv)
