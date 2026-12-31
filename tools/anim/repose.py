# repose.py <in.glb> <plan.py> <out.glb> [clip ...]
# Changes or adds clips on a finished fighter model, any rig, without Blender and without its whole build: a plan bends, turns
# and reaches on top of a clip that is there, at key frames, and everything between is worked out on every frame. Meshes, weights
# and the clips a plan does not name stay byte for byte as they are. The plans are in tools/anim/repose/ (its README says which model each starts from).
#
# CLEAR = [(bone-name-starts, ways, clips or None for all but the air ones named in AIR)] : after the plan, what of those bones still goes through the
# floor is swung out of it (floor.py), the first way that does it with little: {part: value} as below, or 'scale': {bone: k}.
#
# A plan has HEIGHT (the fighter's, game units) and PLAN = {clip: dict(...)}:
#   keys   [(frame, {part: value}, ease)]   ease into that key: "io" (default), "in" speeding up, "out" slowing, "lin"
#   base   a clip to start from (default: the clip itself), or (clip, frame) to hold one pose of it
#   frames how many frames a new clip has (default: as many as its base)
#   retime [(frame, base frame), ...]       which frame of the base is under which of this clip
#   plant  True (default): feet stay where the base has them while the body moves over them; False: they go with it (in the air)
#   hold   True: the last key's pose is kept to the end; False (default): everything is back on the base by the last frame
#   loop   True: the last frame is made the same as the first
#   calm   [bones]                          a joint that flips from one frame to the next turns over a few frames in its place
#   carry  {prop bone: hand bone}           a thing that is not the hand's child (a sword, a lid) goes where that hand goes, while the base has it there
# Every part has keys of its own: one that a key does not name goes on toward its next. Nothing named yet, or 0: as the base has it.
# Values are in the fighter's own frame, (forward, up, to his left), game units; turns are degrees (pitch, yaw, roll): + leans
# forward, turns to his left, tips to his left, on top of what the base does.
#   "at": (f, u, l)              the hips moved
#   "hips" "spine" "chest" "neck" "head" "<bone>": (p, y, r)     turned about its own joint, what hangs from it going along
#   "<bone>=": (p, y, r)         turned that far from its place in the bind pose, on the body as it now is, whatever the base does (wings, ears)
#   "face": (pitch, yaw)         the head looks that way in the world, whatever the body does
#   "hand.r" "hand.l" "foot.r" "foot.l": (f, u, l)               the wrist / ankle put there (elbow and knee follow)
#   "hand.r+" ...: (f, u, l)     moved that far from where it is
#   "elbow.r" "knee.l" ...: (f, u, l)      the way the elbow / knee points
#   "fist.r" "sole.l" ...: (p, y, r)       the hand / foot turned after that
#   "grip.r" "grip.l": (p, y, r)           the hand kept turned as the base has it in the world, however the arm now lies, and turned this far from there
#   "<bone>@": (f, u, l)         put there (a thrown chip, a prop)
#   "<bone>*": k                 1 + k times as big (a puffed belly: 0.3); it and all that hangs from it
#   None lets a hand, foot, face or elbow go back to the base
import importlib.util, json, math, os, sys
import numpy as np
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', 'fighters', 'kit'))
from graft import Glb, _pack
from supple import qm, qc, qr, norm, mix, between, squeeze, Rig

EASE = {'io': lambda u: u * u * (3 - 2 * u), 'in': lambda u: u * u, 'out': lambda u: 1 - (1 - u) ** 2, 'lin': lambda u: u}
FACE = ('eye.', 'ball.', 'lidu.', 'lidd.')


def W(v): return np.array([v[2], v[1], v[0]], float)   # (forward, up, left) -> the model's own axes


def Q(p, y=0, r=0):
    p, y, r = (math.radians(v) / 2 for v in (p, y, -r)); s, c = math.sin, math.cos
    return qm(qm(np.array([0, s(y), 0, c(y)]), np.array([s(p), 0, 0, c(p)])), np.array([0, 0, s(r), c(r)]))


def tracks(keys, n, hold):
    """{part: (n x k values, n weights)}"""
    parts = {}
    for k in keys:
        f, d, e = k[0], k[1], k[2] if len(k) > 2 else 'io'
        for p, v in d.items(): parts.setdefault(p, []).append((f, None if v is None else np.array(v, float) if np.ndim(v) else np.array([v], float), e))
    out = {}
    for p, ks in parts.items():
        put = not (p.endswith('+') or not p.endswith(('=', '@')) and p.split('.')[0] not in ('hand', 'foot', 'elbow', 'knee', 'face', 'grip'))   # a place, not a turn: let in and out by weight
        ks.sort(key=lambda x: x[0])
        if ks[0][0] > 0: ks.insert(0, (0, None, 'io'))
        if ks[-1][0] < n - 1: ks.append((n - 1, ks[-1][1] if hold else None, 'io'))
        size = next(len(v) for _, v, _ in ks if v is not None)
        val, wt = np.zeros((n, size)), np.zeros(n)
        for (f0, a, _), (f1, b, e) in zip(ks, ks[1:]):
            w0, w1 = a is not None, b is not None
            if put: a, b = (a if w0 else b), (b if w1 else a)
            a, b = (np.zeros(size) if v is None else v for v in (a, b))
            for f in range(f0, min(n - 1, f1) + 1):
                u = EASE[e]((f - f0) / max(1, f1 - f0)); val[f] = a + (b - a) * u; wt[f] = w0 + (w1 - w0) * u if put else 1
        out[p] = (val, wt)
    return out


class Body:
    def __init__(s, G, height):
        g = G.g; s.G, s.r = G, Rig(g); s.I = s.r.id; s.N = g['nodes']
        top = max(g['accessors'][p['attributes']['POSITION']]['max'][1] for m in g['meshes'] for p in m['primitives'] if 'JOINTS_0' in p['attributes'])
        s.k = top / height; s.par = s.r.par; s.clips = {a['name']: a for a in g['animations']}
        s.limb = {}
        for d in ('.l', '.r'):
            for a, u, l, e in (('hand', 'upperarm', 'lowerarm', ('wrist', 'hand')), ('foot', 'upperleg', 'lowerleg', ('foot',))):
                s.limb[a + d] = (s.I[u + d], s.I[l + d], next(s.I[x + d] for x in e if x + d in s.I))
        s.kids = {i: [c for c in x.get('children', [])] for i, x in enumerate(s.N)}

    def length(s, clip): return int(round(max(float(s.G.acc(x['input']).max()) for x in s.clips[clip]['samplers']) * 60)) + 1

    def sample(s, clip, at):
        """local (T, R, S) of every node at the given (fractional) frames"""
        a = s.clips[clip]; f = np.asarray(at, float) / 60; n = len(f)
        T, R, S = ([np.repeat(np.asarray(x[k], float)[None], n, 0) for x in s.r.rest] for k in range(3)); used = set()
        for c in a['channels']:
            i, path = c['target']['node'], c['target']['path']; sm = a['samplers'][c['sampler']]
            t = s.G.acc(sm['input']).reshape(-1).astype(float); v = s.G.acc(sm['output']).astype(float).reshape(len(t), -1)
            j = np.clip(np.searchsorted(t, f + 1e-5) - 1, 0, len(t) - 1); m = np.minimum(j + 1, len(t) - 1)
            w = np.where(m > j, (f - t[j]) / np.maximum(t[m] - t[j], 1e-9), 0).clip(0, 1)[:, None]
            if sm.get('interpolation') == 'STEP': w = w * 0 + (w > .999)
            if path == 'rotation': b = np.where((v[j] * v[m]).sum(1)[:, None] < 0, -v[m], v[m]); R[i] = norm(v[j] * (1 - w) + b * w)
            else: (T if path == 'translation' else S)[i] = v[j] * (1 - w) + v[m] * w
            used.add((i, path))
        return T, R, S, used


def make(B, name, p):
    base = p.get('base', name); held = None
    if isinstance(base, tuple): base, held = base
    n = p.get('frames') or B.length(base); src = np.full(n, float(held)) if held is not None else np.arange(n, dtype=float)
    if p.get('retime'): src = np.interp(np.arange(n), *zip(*p['retime']))
    elif held is None and n != B.length(base): src = src * (B.length(base) - 1) / (n - 1)
    T, R, S, used = B.sample(base, src); T0h = T[B.I['hips']].copy(); tr = tracks(p.get('keys', []), n, p.get('hold') or p.get('loop')); I, par = B.I, B.par
    grown = {I[x[:-1]] for x in tr if x[-1] == '*'}
    for x in (x for x in tr if x[-1] == '*'): S[I[x[:-1]]] = S[I[x[:-1]]] * (1 + tr[x][0][:, :1])
    P0, Q0, K0 = B.r.world(T, R, S); touched = set(); plant = p.get('plant', True)
    turns = [x for x in tr if x not in ('at', 'face') and x.split('.')[0] not in ('hand', 'foot', 'elbow', 'knee', 'fist', 'sole', 'grip') and not x.endswith(('+', '@', '*'))]
    assert all(x.rstrip('=') in I for x in turns), [x for x in turns if x.rstrip('=') not in I]
    turns.sort(key=lambda x: B.r.order.index(I[x.rstrip('=')])); depth = {i: k for k, i in enumerate(B.r.order)}
    hips = I['hips']
    for f in range(n):
        t = [x[f].copy() for x in T]; r = [x[f].copy() for x in R]; sc = [x[f] for x in S]
        world = lambda: B.r.world(t, r, sc)
        def set_world(i, q, wq): r[i] = norm(qm(qc(wq[par[i]]) if i in par else np.array([0, 0, 0, 1.]), q))
        if 'at' in tr:
            _, wq, wk = world(); pq = wq[par[hips]] if hips in par else np.array([0, 0, 0, 1.]); pk = wk[par[hips]] if hips in par else 1
            t[hips] = t[hips] + qr(qc(pq), W(tr['at'][0][f]) * B.k) / pk
        for x in turns:
            v = tr[x][0][f]
            if x[-1] == '=':
                if tr[x][1][f] <= 0: continue
                wq = world()[1]; i = I[x[:-1]]; set_world(i, mix(wq[i][None], qm(qm(qm(wq[par[i]], qc(B.rest_q[par[i]])), Q(*v)), B.rest_q[i])[None], tr[x][1][f])[0], wq); continue
            if np.abs(v).max() < 1e-6: continue
            wq = world()[1]; set_world(I[x], qm(Q(*v), wq[I[x]]), wq)
        if 'face' in tr and tr['face'][1][f] > 0:
            wq = world()[1]; h = I['head']; rest = B.head_rest; set_world(h, mix(wq[h][None], qm(Q(*tr['face'][0][f]), rest)[None], tr['face'][1][f])[0], wq)
        for x in ('hand.l', 'hand.r', 'foot.l', 'foot.r'):
            u, l, e = B.limb[x]; leg = x[0] == 'f'; el = ('knee' if leg else 'elbow') + x[4:]; tn = ('sole' if leg else 'fist') + x[4:]
            if not (x in tr or x + '+' in tr or el in tr or tn in tr or 'grip' + x[4:] in tr and not leg or (leg and plant)): continue
            wp, wq, _ = world(); goal = wp[e].copy(); eq = wq[e].copy()
            if leg and plant: goal = P0[e][f].copy(); eq = Q0[e][f].copy()
            if x in tr: goal = goal + (W(tr[x][0][f]) * B.k - goal) * tr[x][1][f]
            if x + '+' in tr: goal = goal + W(tr[x + '+'][0][f]) * B.k
            A, E, C = wp[u], wp[l], wp[e]; L1, L2 = np.linalg.norm(E - A), np.linalg.norm(C - E)
            if np.linalg.norm(goal - C) > 1e-6 or el in tr:
                d = goal - A; D = min(max(np.linalg.norm(d), abs(L1 - L2) + .12 * (L1 + L2)), (L1 + L2) * .995); d = d / max(1e-9, np.linalg.norm(d))
                old = norm(C - A); pole = E - A; pole = pole - pole.dot(old) * old; swing = between(old[None], d[None])[0]; pole = qr(swing, pole)
                if np.linalg.norm(pole) < .02 * L1: pole = qr(wq[I['hips']], np.array([0, 0, 1. if leg else -1.]))
                pole = pole - pole.dot(d) * d; pole = norm(pole)
                if el in tr and tr[el][1][f] > 0:
                    want = W(tr[el][0][f]); want = norm(want - want.dot(d) * d); a = math.atan2(np.cross(pole, want).dot(d), pole.dot(want)) * tr[el][1][f]
                    pole = pole * math.cos(a) + np.cross(d, pole) * math.sin(a)
                c = max(-1, min(1, (L1 * L1 + D * D - L2 * L2) / (2 * L1 * D))); mid = A + (d * c + pole * math.sqrt(1 - c * c)) * L1; tip = A + d * D
                # the upper bone takes the swing, and the turn of the bend with it, so the joint never folds sideways
                def frame(a, b):
                    a = norm(a); b = norm(b - b.dot(a) * a); return np.stack([a, b, np.cross(a, b)], 1)
                bend = norm(E - A + 1e-9 - (E - A).dot(old) * old) if np.linalg.norm((E - A) - (E - A).dot(old) * old) > .02 * L1 else qr(qc(swing), pole)
                R0 = frame(old, bend); R1 = frame(d, pole); m = R1 @ R0.T; whole = mat_q(m)
                uq = qm(whole, wq[u]); uq = qm(between(qr(whole, E - A)[None], (mid - A)[None])[0], uq)
                lq = qm(whole, wq[l]); lq = qm(between(qr(whole, C - E)[None], (tip - mid)[None])[0], lq)
                set_world(u, uq, wq); r[l] = norm(qm(qc(uq), lq)); touched.update((u, l))
                nq = qm(qm(lq, qc(wq[l])), wq[e]) if not leg else eq
                if leg and not plant: nq = qm(qm(lq, qc(wq[l])), wq[e])
                r[e] = norm(qm(qc(lq), nq)); touched.add(e)
            gp = 'grip' + x[4:]
            if not leg and gp in tr and tr[gp][1][f] > 0:
                wq = world()[1]; set_world(e, mix(wq[e][None], qm(Q(*tr[gp][0][f]), Q0[e][f])[None], tr[gp][1][f])[0], wq); touched.add(e)
            if tn in tr:
                wq = world()[1]; h = e if leg else I.get('hand' + x[4:], e); set_world(h, qm(Q(*tr[tn][0][f]), wq[h]), wq); touched.add(h)
        for i in range(len(t)): T[i][f] = t[i]; R[i][f] = r[i]
    carried = set()
    for x in (x for x in tr if x[-1] == '@'):
        i = I[x[:-1]]; P1, Q1, K1 = B.r.world(T, R, S); w = tr[x][1][:, None]; at = tr[x][0][:, ::-1] * B.k
        T[i] = T[i] * (1 - w) + qr(qc(Q1[par[i]]), at - P1[par[i]]) / K1[par[i]] * w; carried.add(i)
    for x, h in p.get('carry', {}).items():
        i, h = I[x], I[h]; P1, Q1, K1 = B.r.world(T, R, S); near = np.clip(5 - np.linalg.norm(P0[i] - P0[h], axis=1) / B.k, 0, 1)[:, None]; d = qm(Q1[h], qc(Q0[h]))
        wp = P0[i] * (1 - near) + (P1[h] + qr(d, P0[i] - P0[h])) * near; wq = mix(Q0[i], qm(d, Q0[i]), near); pp, pq, pk = P1[par[i]], Q1[par[i]], K1[par[i]]
        T[i] = qr(qc(pq), wp - pp) / pk; R[i] = norm(qm(qc(pq), wq)); carried.add(i)
    touched |= carried | {I[x.rstrip('=')] for x in turns} | ({I['head']} if 'face' in tr else set())
    for x in p.get('calm', []):
        i = I[x]; q = R[i].copy()
        for k in range(1, n):
            if q[k] @ q[k - 1] < 0: q[k] = -q[k]
        for _ in range(p.get('passes', 6)): q[1:-1] = norm(q[:-2] + 2 * q[1:-1] + q[2:])
        R[i] = q; touched.add(i)
    if p.get('loop'):
        for i in touched: R[i][-1] = R[i][0]
        T[hips][-1] = T[hips][0]
    write(B, name, base, n, T, R, S, used, touched, 'at' in tr, held is not None or name != base or bool(p.get('retime')) or n != B.length(name), scaled=grown, carried=carried)
    P2 = B.r.world(T, R, S)[0]; return n, P2


def mat_q(m):
    t = np.trace(m); q = np.empty(4)
    if t > 0: s = math.sqrt(t + 1) * 2; q[:] = (m[2, 1] - m[1, 2]) / s, (m[0, 2] - m[2, 0]) / s, (m[1, 0] - m[0, 1]) / s, s / 4
    else:
        i = int(np.argmax(np.diag(m))); j, k = (i + 1) % 3, (i + 2) % 3; s = math.sqrt(max(1e-12, m[i, i] - m[j, j] - m[k, k] + 1)) * 2
        q[i] = s / 4; q[j] = (m[j, i] + m[i, j]) / s; q[k] = (m[k, i] + m[i, k]) / s; q[3] = (m[k, j] - m[j, k]) / s
    return norm(q)


def write(B, name, base, n, T, R, S, used, touched, moved, whole, scaled=(), carried=()):
    g, bb = B.G.g, B.b
    def acc(a, kind, **kw):
        g['accessors'].append(dict(bufferView=_pack(bb, g, a.astype('<f4').tobytes()), componentType=5126, count=len(a), type=kind, **kw)); return len(g['accessors']) - 1
    a = B.clips.get(name)
    if a is None: a = dict(name=name, channels=[], samplers=[]); g['animations'].append(a); B.clips[name] = a
    want = {(i, 'rotation') for i in touched} | ({(B.I['hips'], 'translation')} if moved else set()) | {(i, 'scale') for i in scaled} | {(i, 'translation') for i in carried}
    if whole:
        want |= {(i, p) for i, p in used if not B.N[i]['name'].startswith(FACE) and B.N[i]['name'] != 'jaw' or B.N[i]['name'] == 'jaw' and B.jaw}; a['channels'], a['samplers'] = [], []
    clock = acc(np.arange(n) / 60., 'SCALAR', min=[0.0], max=[float(np.float32((n - 1) / 60))])
    for i, path in sorted(want):
        v = {'translation': T, 'rotation': R, 'scale': S}[path][i].copy()
        if path == 'rotation':
            for k in range(1, n):
                if v[k] @ v[k - 1] < 0: v[k] = -v[k]
        if whole and np.abs(v - v[0]).max() < 1e-6: v = v[[0, -1]]; inp = B.ends.setdefault(n, None) or acc(np.array([0, (n - 1) / 60.]), 'SCALAR', min=[0.0], max=[float(np.float32((n - 1) / 60))]); B.ends[n] = inp
        else: inp = clock
        a['samplers'].append(dict(input=inp, output=acc(v, 'VEC4' if path == 'rotation' else 'VEC3'), interpolation='LINEAR')); k = len(a['samplers']) - 1
        c = next((c for c in a['channels'] if c['target'] == {'node': i, 'path': path}), None)
        if c: c['sampler'] = k
        else: a['channels'].append(dict(sampler=k, target=dict(node=i, path=path)))
    live = sorted({c['sampler'] for c in a['channels']}); to = {o: k for k, o in enumerate(live)}
    a['samplers'] = [a['samplers'][o] for o in live]
    for c in a['channels']: c['sampler'] = to[c['sampler']]


def main(src, plan, dst, only=()):
    sp = importlib.util.spec_from_file_location('plan', plan); m = importlib.util.module_from_spec(sp); sys.path.insert(0, os.path.dirname(os.path.abspath(plan))); sp.loader.exec_module(m)
    G = Glb(src); extras = json.loads(json.dumps(G.g['asset'].get('extras'))) ; b = bytearray(G.b); G.b = b; B = Body(G, m.HEIGHT); B.b = b; B.ends = {}; B.jaw = getattr(m, 'JAW', False)
    rq = B.r.world([x[0] for x in B.r.rest], [x[1] for x in B.r.rest], [x[2] for x in B.r.rest])[1]; B.head_rest = rq[B.I['head']]; B.rest_q = rq
    # (one clip made from another starts from that one as the model has it, not as the plan leaves it: they come first)
    jobs = [(k, v) for k, v in m.PLAN.items() if not only or k in only]; jobs.sort(key=lambda kv: (kv[1].get('base', kv[0]) == kv[0]))
    for name, p in jobs: n, _ = make(B, name, p)
    for parts, ways, clips in getattr(m, 'CLEAR', []) if not only else []:
        import floor
        sk = floor.Skin(B, parts); done = []
        for c in [c for c in B.clips if (c in clips if clips else c not in getattr(m, 'AIR', ()))]:
            r = floor.clear(B, c, sk, ways)
            if r: write(B, c, c, r['n'], r['T'], r['R'], r['S'], r['used'], r['bones'], False, False, r['scaled']); done.append((round(r['now'], 1), c, round(r['was'], 1), round(r['most'], 2)))
        print('cleared', parts, len(done), 'clips; still lowest:', sorted(done)[:6])
    squeeze(G.g, b, dst)
    H = Glb(dst)                                       # (squeeze marks a model as suppled: only if it was)
    if extras is None: H.g['asset'].pop('extras', None)
    else: H.g['asset']['extras'] = extras
    j = json.dumps(H.g, separators=(',', ':')).encode(); j += b' ' * (-len(j) % 4); import struct; o = bytes(H.b[:H.g['buffers'][0]['byteLength']])
    open(dst, 'wb').write(struct.pack('<4sII', b'glTF', 2, 28 + len(j) + len(o)) + struct.pack('<I4s', len(j), b'JSON') + j + struct.pack('<I4s', len(o), b'BIN\0') + o)
    print(os.path.basename(dst), len(jobs), 'clips,', round(os.path.getsize(src) / 1e6, 1), 'MB ->', round(os.path.getsize(dst) / 1e6, 1), 'MB')


if __name__ == '__main__': main(sys.argv[1], sys.argv[2], sys.argv[3], sys.argv[4:])
