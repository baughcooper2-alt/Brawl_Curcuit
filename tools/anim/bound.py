# bound.py <in.glb> <out.glb> <duddud|echo|darwin> <models.json>
# Koko's and Echo's walks, jogs and sprints: their legs, made again (2026-12-23: "their runs feel and look like they are sliding").
# With legs this short the old cycles took 10 to 16 tiny steps a second. Here each foot lands ahead of him, stays on its spot of the
# floor while he passes over it, rolls off its toes and swings through high, and he is in the air between steps: about 7 steps a second.
# Darwin's sprint is a gorilla's gallop (`gallop` below): closed fists down, feet in behind them, a push, and a flight.
# The rest of the body keeps its own clip, played at the same point of the step. Works on the finished model, and writes the
# strides (ground covered a loop, in body heights) into models.json. It can be run again on its own result.
# A fifth word, `surge`, also throws Darwin's back into the gallop (SURGE below): once only, on a clip that has not had it yet.
import json, os, sys
import numpy as np
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from supple import Rig, Glb, _pack, squeeze, qm, qc, qr, norm, qexp

# as the game draws them (measured there, 2026-12-23): units a metre; it turns a body this far to the camera, so a step covers less of the
# floor than it does of the model; and it tips a runner about the feet, 3.2 degrees for each unit of speed (FighterView: LeanRun)
SIZE = {'echo': 8.33, 'duddud': 10.14, 'darwin': 25.80}; TURN = np.cos(np.radians(25)); LEAN = 3.2
PACE = 1.215  # everyone really moves this much faster than the speed in their file
N = 49  # keys a loop's clip has, two a frame (the game plays it by distance)
# every: frames a loop takes at full speed (or at that `share` of it: a slow walk); touch: metres the foot is planted for; hop: the rise between steps; drop: how much lower than his own
# clip he rides; lean: degrees added to the torso's pitch; twist: how far the hips swing with the legs, the chest against them; nod: how
# far the chest dips as he lands; kick / drive: how high the foot goes behind and in front (shares of the leg); roll: degrees he rolls off his toes
SPEC = {
    'echo': (dict(clips=['Echo_Sprint'], keys=['run', 'dash'], speed='runSpeed', every=14, touch=.40, hop=.125, drop=-.045, kick=.60, drive=.80, roll=48, fold=42, lean=10, twist=11, nod=4),
             dict(clips=['Echo_Jog'], keys=['walk'], speed='walkSpeed', every=17, touch=.32, hop=.085, drop=-.035, kick=.48, drive=.58, roll=42, fold=42, lean=4, twist=8, nod=3),
             dict(clips=['Echo_Walk'], keys=['walkSlow'], speed='walkSpeed', share=.4, every=17, touch=.34, hop=-.022, drop=-.012, kick=.24, drive=.16, roll=30, fold=34, lean=0, twist=7, nod=1.5, elbows=48)),
    'duddud': (dict(clips=['Koko_Sprint', 'Koko_H_Sprint'], keys=['run', 'dash'], speed='runSpeed', every=15, touch=.50, hop=.095, drop=-.02, kick=.47, drive=.72, roll=46, fold=40, lean=0, twist=10, nod=5),
               dict(clips=['Koko_Jog', 'Koko_H_Jog'], keys=['walk'], speed='walkSpeed', every=18, touch=.42, hop=.070, drop=-.01, kick=.48, drive=.52, roll=40, fold=42, lean=0, twist=8, nod=4),
               dict(clips=['Koko_Walk', 'Koko_H_Walk'], keys=['walkSlow'], speed='walkSpeed', share=.4, every=20, touch=.36, hop=-.028, drop=-.012, kick=.26, drive=.18, roll=30, fold=36, lean=0, twist=9, nod=2)),
    # (fists / feet: when in the loop they land, how far they stay down for, metres, how far to the side; lag: the left ones land this much later)
    'darwin': (dict(clips=['Darwin_Sprint'], keys=['run', 'dash'], speed='runSpeed', every=17, gallop=True, fists=(.13, .31, .24), feet=(.42, .27, .115), lag=.045, fist='Darwin_Jog'),
               dict(clips=['Darwin_Jog'], keys=['walk'], speed='walkSpeed', every=24, touch=.29, hop=.020, drop=-.006, kick=.42, drive=.42, roll=36, fold=40, lean=0, twist=7, nod=3),
               dict(clips=['Darwin_Walk'], keys=['walkSlow'], speed='walkSpeed', share=.4, every=34, touch=.25, hop=-.020, drop=-.010, kick=.24, drive=.16, roll=28, fold=34, lean=0, twist=7, nod=2))}


# Darwin's back in the gallop, on top of his own clip (2026-12-28: "bigger poses in the heavy runs"). Degrees and metres; each is a wave once a loop, at its
# most at the phase given: hips pitched nose down as the fists take his weight, the chest folding over them, then thrown open as he flies.
SURGE = dict(hips=(9, .24), chest=(-15, .36), head=(9, .40), bob=(.035, .74), roll=(5, .30), fist=.21, foot=.13)


def spline(ts, ps, t, v0, v1):
    """Through these points, leaving at v0 and arriving at v1 (per unit of t)."""
    ts, ps = np.array(ts, float), np.array(ps, float); m = np.zeros_like(ps)
    m[1:-1] = (ps[2:] - ps[:-2]) / (ts[2:] - ts[:-2])[:, None]; m[0], m[-1] = v0, v1
    i = int(np.clip(np.searchsorted(ts, t, 'right') - 1, 0, len(ts) - 2)); h = ts[i+1] - ts[i]; s = (t - ts[i]) / h
    return (2*s**3-3*s**2+1)*ps[i] + (s**3-2*s**2+s)*h*m[i] + (-2*s**3+3*s**2)*ps[i+1] + (s**3-s**2)*h*m[i+1]


def frame(y, x):  # a turn whose y is along `y` and whose x leans to `x` (the knee's hinge: a thigh never points along it)
    y = norm(y); x = norm(x - (x @ y) * y); z = np.cross(x, y); M = np.stack([x, y, z], -1); w = np.sqrt(max(1e-9, 1 + M[0, 0] + M[1, 1] + M[2, 2])) / 2
    if w < .1:
        k = np.linalg.eigh(np.array([[M[0,0]-M[1,1]-M[2,2],0,0,0],[M[0,1]+M[1,0],M[1,1]-M[0,0]-M[2,2],0,0],[M[0,2]+M[2,0],M[1,2]+M[2,1],M[2,2]-M[0,0]-M[1,1],0],[M[2,1]-M[1,2],M[0,2]-M[2,0],M[1,0]-M[0,1],M[0,0]+M[1,1]+M[2,2]]])/3)[1][:, -1]
        return k
    return np.array([(M[2,1]-M[1,2])/(4*w), (M[0,2]-M[2,0])/(4*w), (M[1,0]-M[0,1])/(4*w), w])


def main(src, dst, who, models, surge=None):
    G = Glb(src); g = G.g; r = Rig(g); I = r.id; B = bytearray(G.b)
    text = open(models, encoding='utf-8').read(); md = json.loads(text); prof = md['profiles'][who]
    ch = json.load(open(os.path.join(os.path.dirname(models), 'characters', who + '.json'), encoding='utf-8')); H = ch['height']
    unit = SIZE[who] * TURN  # floor covered a metre of the model
    P0, Q0, _ = (x for x in r.world(*[[x[k][None] for x in r.rest] for k in range(3)]))
    legs = [(I['upperleg' + s], I['lowerleg' + s], I['foot' + s], off) for s, off in (('.r', 0.), ('.l', .5))]
    # the ball of the foot, from its ankle (where it rolls), and its tip
    sk = g['skins'][0]['joints']; own = [sk.index(I[k]) for k in ('foot.l', 'toes.l') if k in I and I[k] in sk]; v = []
    for m in g['meshes']:
        for p in m['primitives']:
            a = p['attributes']
            if 'JOINTS_0' in a: v.append(G.acc(a['POSITION'])[(np.isin(G.acc(a['JOINTS_0']), own) * G.acc(a['WEIGHTS_0'])).sum(1) > .8])
    v = np.concatenate(v); ank = P0[I['foot.l']][0]; tip = v[:, 2].max() - ank[2]; ball = tip * (.72 if 'toes.l' in I else .94);  # (a foot of one piece rolls off its toe tips)
    heel = ank[2] - v[:, 2].min(); sole = ank[1] - v[:, 1].min()
    strides = {}; opens = {}

    def read(a, n):  # every joint's place, turn and size over n even frames
        cs = {(c['target']['node'], c['target']['path']): a['samplers'][c['sampler']] for c in a['channels']}; dur = max(float(G.acc(s['input']).max()) for s in a['samplers']); at = np.linspace(0, dur, n)
        def track(i, path, k):
            s = cs.get((i, path))
            if s is None: return np.repeat(r.rest[i][k][None], n, 0)
            t = G.acc(s['input']).reshape(-1).astype(float); q = G.acc(s['output']).astype(float).reshape(len(t), -1)
            if path == 'rotation':
                for j in range(1, len(q)):
                    if q[j] @ q[j-1] < 0: q[j] = -q[j]
            o = np.stack([np.interp(at, t, q[:, c]) for c in range(q.shape[1])], 1); return norm(o) if path == 'rotation' else o
        return (*([track(i, p, k) for i in range(len(r.N))] for k, p in enumerate(('translation', 'rotation', 'scale'))), dur)

    def write(a, T, R, K, rate):
        n = len(T[0]); t = (np.arange(n) / rate).astype('<f4'); had = {(c['target']['node'], c['target']['path']) for c in a['channels']}; a['samplers'] = []; a['channels'] = []
        g['accessors'].append({'bufferView': _pack(B, g, t.tobytes()), 'componentType': 5126, 'count': n, 'type': 'SCALAR', 'min': [0.0], 'max': [float(t[-1])]}); clock = len(g['accessors']) - 1
        for i in range(len(r.N)):
            for k, (path, V) in enumerate((('translation', T), ('rotation', R), ('scale', K))):
                if (i, path) not in had and np.allclose(V[i], r.rest[i][k], atol=1e-6): continue
                o = V[i].copy()
                if path == 'rotation':
                    for j in range(1, n):
                        if o[j] @ o[j-1] < 0: o[j] = -o[j]
                g['accessors'].append({'bufferView': _pack(B, g, o.astype('<f4').tobytes()), 'componentType': 5126, 'count': n, 'type': 'VEC4' if path == 'rotation' else 'VEC3'})
                a['samplers'].append({'input': clock, 'output': len(g['accessors']) - 1, 'interpolation': 'LINEAR'}); a['channels'].append({'sampler': len(a['samplers']) - 1, 'target': {'node': i, 'path': path}})
    def bend(i, j, A, goal, hinge, L, ref):  # two bones to a goal, bent about `hinge` -> their turns in the world, the elbow or knee, the end
        D = goal - A; n = np.linalg.norm(D); m = np.clip(n, abs(L[0] - L[1]) * 1.02, sum(L) * .995); x = D / n; t = A + x * m
        c = np.clip((L[0]**2 + m*m - L[1]**2) / (2 * L[0] * m), -1, 1); h = norm(hinge - (hinge @ x) * x); k = A + (x * c + np.cross(x, h) * np.sqrt(1 - c*c)) * L[0]
        return (qm(frame(k - A, h), qm(qc(frame(ref[0], ref[2])), Q0[i][0])), qm(frame(t - k, h), qm(qc(frame(ref[1], ref[2])), Q0[j][0])), t, n - m)

    def gallop(sp, name, stride, tip_, rise):
        a = next(x for x in g['animations'] if x['name'] == name); T, R, K, _ = read(a, N); ph = np.arange(N) / (N - 1); hips = I['hips']; miss = []
        FT, FR, FK, _ = read(next(x for x in g['animations'] if x['name'] == sp['fist']), 3)
        for s in ('.l', '.r'):  # the hands closed, all the way round
            for f in ('index', 'middle', 'ring', 'pinky', 'thumb'):
                for q in ('1', '2'): R[I[f+q+s]] = np.repeat(FR[I[f+q+s]][:1], N, 0)
        if surge:
            wave = lambda k: SURGE[k][0] * np.cos(2 * np.pi * (ph - SURGE[k][1]))
            def turn(i, x, z=0 * ph):  # about the world's own axes: x, nose down; z, a shoulder dropped
                P, Q, _ = r.world(T, R, K); more = np.stack([qexp(np.radians(np.array([a, 0, b]))) for a, b in zip(x, z)]); top = Q[r.par[i]] if r.par[i] >= 0 else np.repeat(np.array([[0, 0, 0, 1.]]), N, 0)
                R[i] = norm(np.array([qm(qc(top[f]), qm(more[f], Q[i][f])) for f in range(N)]))
            turn(hips, wave('hips'), wave('roll')); turn(I['chest'], wave('chest')); turn(I['head'], wave('head')); T[hips] = T[hips] + np.stack([0 * ph, wave('bob'), 0 * ph], 1)
        P, Q, _ = r.world(T, R, K); mid = P[hips][:, 2].mean() - P0[hips][0][2]; up = np.array([0, 1., 0])
        def path(p, at, touch, back, front, lift, reach):  # -> z of the touching point, its height, how far through the plant, planted?
            d = touch / stride; p = (p - at) % 1
            if p < d: return front - p / d * touch, 0., p / d, True
            w = (p - d) / (1 - d); go = -(1 - d) * stride; pts = [(back, 0.), (back - reach[0], lift * .55), (.5 * (back + front), lift), (front + reach[1], lift * .55), (front, 0.)]
            z, y = spline((0, .2, .55, .86, 1), pts, w, (go * .35, .5 * lift), (go * .5, -2.5 * lift)); return z, max(0., y), 1 - w, False
        for side, late in (('.r', 0), ('.l', sp['lag'])):
            out = 1. if side == '.l' else -1.
            # --- fists: knuckles down, palm back; the contact is the skin of the closed fist itself
            at, touch, wide = sp['fists']; u, l, e = I['upperarm'+side], I['lowerarm'+side], I['hand'+side]
            L = [np.linalg.norm(P0[l][0] - P0[u][0]), np.linalg.norm(P0[e][0] - P0[l][0])]; ref = (P0[l][0] - P0[u][0], P0[e][0] - P0[l][0]); ref = (*ref, norm(np.cross(ref[1], ref[0])))
            kin = [e] + [I[f+q+side] for f in ('index', 'middle', 'ring', 'pinky', 'thumb') for q in ('1', '2')]; skin = []
            Fw = r.world([x[:1] for x in T], [x[:1] for x in R], [x[:1] for x in K])
            for m in g['meshes']:
                for pr in m['primitives']:
                    c = pr['attributes']
                    if 'JOINTS_0' not in c: continue
                    v0 = G.acc(c['POSITION']).astype(float); J = G.acc(c['JOINTS_0']).astype(int); W = G.acc(c['WEIGHTS_0']).astype(float); b = np.array(sk)[np.take_along_axis(J, W.argmax(1)[:, None], 1)[:, 0]]
                    for i in kin:
                        q = v0[(b == i) & (W.max(1) > .4)]
                        if len(q) == 0: continue
                        loc = qr(np.repeat(qc(Q0[i][0])[None], len(q), 0), q - P0[i][0]); w = qr(np.repeat(Fw[1][i][0][None], len(q), 0), loc) + Fw[0][i][0]
                        skin.append(qr(np.repeat(qc(Fw[1][e][0])[None], len(q), 0), w - Fw[0][e][0]))
            skin = np.concatenate(skin); row = norm(P0[I['pinky1'+side]][0] - P0[I['index1'+side]][0]); axis = P0[I['middle1'+side]][0] - P0[e][0]; axis = norm(axis - (axis @ row) * row); palm = np.cross(axis, row) * out  # (all four knuckles level on the floor)
            palm = palm * np.sign(palm @ (P0[I['middle2'+side]][0] - P0[I['middle1'+side]][0] - axis * .043)); base = qm(qc(frame(axis, palm)), Q0[e][0])
            grip = lambda deg: qm(qexp(np.array([np.radians(deg), 0, 0])), qm(frame(-up, np.array([0, 0, -1.])), base))
            world = lambda q: qr(np.repeat(q[None], len(skin), 0), skin)
            still = world(grip(0)); low = still[:, 1].min(); spot = skin[still[:, 1] < low + .012].mean(0); far = P[u][:, 2].mean() - mid + .03; front, back = far + touch * .55, far - touch * .45
            RU, RL, RE = [], [], []
            for f in range(N):
                z, y, s, down = path(ph[f] - late, at, touch, back, front, SURGE['fist'] if surge else .15, (.03, .02))
                deg = (np.interp(s, (0, 1), (-9, 13)) if down else np.interp(s, (0, .3, .75, 1), (-9, -16, 34, 13))) - tip_
                q = grip(deg); w = world(q); lie = qr(q[None], spot[None])[0]; goal = np.array([out * wide - lie[0], y + (z * rise) - w[:, 1].min(), z + mid - lie[2]])
                A = P[u][f]; pole = np.array([out * .95, .1, -.45]); x = norm(goal - A); hinge = np.cross(pole, x); qu, ql, t, m = bend(u, l, A, goal, hinge, L, ref)
                if down: miss.append(('fist', m))
                # half the turn of the wrist is made by the forearm
                rel = qm(q, qc(qm(ql, qm(qc(Q0[l][0]), Q0[e][0])))); fore = norm(goal - (A + qr(qm(qu, qc(Q0[u][0]))[None], ref[0][None])[0])); tw = 2 * np.arctan2(rel[:3] @ fore, rel[3]); tw = (tw + np.pi) % (2 * np.pi) - np.pi; ql = qm(qexp(fore * tw * .5), ql)
                RU.append(qm(qc(Q[r.par[u]][f]), qu)); RL.append(qm(qc(qu), ql)); RE.append(qm(qc(ql), q))
            for i, q in ((u, RU), (l, RL), (e, RE)): R[i] = norm(np.array(q))
            # --- feet: land under him behind the fists, push off the toes, trail out behind and tuck through
            at, touch, wide = sp['feet']; u, l, e = I['upperleg'+side], I['lowerleg'+side], I['foot'+side]
            L = [np.linalg.norm(P0[l][0] - P0[u][0]), np.linalg.norm(P0[e][0] - P0[l][0])]; ref = (P0[l][0] - P0[u][0], P0[e][0] - P0[l][0], np.array([1., 0, 0]))
            hip = P[u][:, 2].mean() - mid; front, back = hip + touch * .50 + ball * .75, hip - touch * .50 + ball * .75; RU, RL, RE = [], [], []
            for f in range(N):
                z, y, s, down = path(ph[f] - late, at, touch, back, front, SURGE['foot'] if surge else .13, (.12, -.02))
                deg = 44 * max(0, (s - .35) / .65) ** 1.5 if down else np.interp(s, (0, .25, .55, .85, 1), (0, -12, 30, 62, 44))
                c, n_ = np.cos(np.radians(deg)), np.sin(np.radians(deg)); lift = max(ball * n_, -heel * n_) + sole * c
                goal = np.array([out * wide, y + z * rise + lift, z + mid - ball * c + sole * n_]); A = P[u][f]
                qu, ql, t, m = bend(u, l, A, goal, np.array([1., 0, -out * .28]), L, ref)
                if down: miss.append(('foot', m))
                q = qm(qexp(np.array([np.radians(deg - tip_), 0, 0])), Q0[e][0]); RU.append(qm(qc(Q[r.par[u]][f]), qu)); RL.append(qm(qc(qu), ql)); RE.append(qm(qc(ql), q))
            for i, q in ((u, RU), (l, RL), (e, RE)): R[i] = norm(np.array(q))
        write(a, T, R, K, 120); opens[name] = [(R[i][0], T[i][0]) for i in range(len(r.N))]
        print(f"{name}: {60 / sp['every']:.1f} bounds a second; out of reach by at most: " + ', '.join(f"{k} {max(0, max(m for n, m in miss if n == k)) * unit:.2f}" for k in ('fist', 'foot')) + ' units; shoulder', P[I['upperarm.l']][:, 1].round(2)[::6], 'hip', P[I['upperleg.l']][:, 1].round(2)[::6])

    for sp in SPEC[who]:
        if sp.get('gallop'):
            stride = ch[sp['speed']] * PACE * sp['every'] / unit; tip_ = LEAN * ch[sp['speed']] * PACE
            for k in sp['keys']: strides[k] = round(float(stride * unit / H), 3)
            for name in sp['clips']: gallop(sp, name, stride, tip_, TURN * np.tan(np.radians(tip_)))
            continue
        stride = ch[sp['speed']] * PACE * sp.get('share', 1) * sp['every'] / unit; d = sp['touch'] / stride; tip_ = LEAN * ch[sp['speed']] * PACE * sp.get('share', 1); rise = TURN * np.tan(np.radians(tip_))
        for k in sp['keys']: strides[k] = round(float(stride * unit / H), 3)
        if who == 'duddud':
            for k in sp['keys']: strides['hands:' + k] = strides[k]
        for name in sp['clips']:
            a = next(x for x in g['animations'] if x['name'] == name)
            T, R, K, _ = read(a, N); ph = np.arange(N) / (N - 1)
            P, Q, _ = r.world(T, R, K); hips = I['hips']
            L = [np.linalg.norm(P[l][0] - P[u][0]) for u, l, e, o in legs][0], [np.linalg.norm(P[e][0] - P[l][0]) for u, l, e, o in legs][0]; leg = sum(L)
            joint = np.mean([P[u][:, 1].mean() for u, _, _, _ in legs]); jz = np.mean([P[u][:, 2].mean() for u, _, _, _ in legs])
            side = {e: P[e][:, 0].mean() for _, _, e, _ in legs}; mid = P[hips][:, 2].mean() - P0[hips][0][2]  # (the game keeps the hips over the spot they rest at)
            def foot(p):  # -> where the ankle is (z from the hips, height) and how far the foot is tipped, toes down
                p %= 1
                def roll(deg, at): c, s = np.cos(np.radians(deg)), np.sin(np.radians(deg)); return at - ball * c + sole * s, ball * s + sole * c
                front = sp['touch'] * .50 + ball * .62; back = front - sp['touch']  # (of the ball)
                if p < d:
                    s = p / d; deg = sp['roll'] * max(0, (s - .35) / .65) ** 1.6; return (*roll(deg, front - s * sp['touch']), deg, True)
                w = (p - d) / (1 - d); go = -(1 - d) * stride; z0, y0 = roll(sp['roll'], back); z1, y1 = roll(0, front)
                hi = joint; k, v = sp['kick'], sp['drive']  # (trails out behind, folds up under him, then the knee comes through high)
                pts = [(z0, y0), (back - ball - .10 * leg, hi - leg * (1 - .62 * k)), (-.62 * leg, hi - leg * (1 - k)), (.12 * leg, hi - leg * (1 - .82 * k)), (front - ball - .02 * leg, hi - leg * (1 - v * .62)), (z1 + .08 * leg, y1 + .12 * leg), (z1, y1)]
                z, y = spline((0, .18, .42, .64, .80, .93, 1), pts, w, (go * .25, .55 * leg), (go * .6, -.9 * leg))
                deg = float(np.interp(w, (0, .2, .5, .72, .88, 1), (sp['roll'], sp['fold'], sp['fold'] * .55, 0, -12, 0)))
                c, s = np.cos(np.radians(deg)), np.sin(np.radians(deg)); low = max(tip * s, -heel * s) + sole * c  # (toes and heel stay off the floor on the way)
                return z, max(y, low + .058 * np.sin(np.pi * w) ** .6), deg, False
            # up between steps, lowest as he passes over a planted foot; never higher than the planted leg reaches
            bob = np.zeros(N)
            for f in range(N):
                q = (ph[f] - d / 2) % .5 / .5; bob[f] = sp['hop'] * (4 * q * (1 - q)) - sp['hop'] * .45 - sp['drop']
            def turn(i, vec):  # turned in the world, on top of what it does
                Q = r.world(T, R, K)[1]; R[i] = norm(qm(qm(qc(Q[r.par[i]]), qexp(vec)), Q[i]))
            rad = np.radians; swing = np.cos(2 * np.pi * (ph - d / 4)); soft = np.cos(4 * np.pi * (ph - d / 2 - .06)); o = 0 * ph
            yaw = rad(sp['twist']) * swing; dip = rad(sp['nod']) * soft  # (swing: 1 with the right leg forward)
            turn(hips, np.stack([o, yaw, yaw * .35], 1))
            turn(I['spine'], np.stack([o + rad(sp['lean']) * .5 + dip * .4, -yaw * .9, -yaw * .35], 1)); turn(I['chest'], np.stack([o + rad(sp['lean']) * .5 + dip * .6, -yaw * .9, o], 1))
            late = np.interp((ph - .05) % 1, ph, dip); turn(I['head'], np.stack([o - rad(sp['lean']) * .8 - late * .7, yaw * .8, o], 1))
            for e in ('.l', '.r'):  # (elbows: degrees more bend, so long arms clear the floor)
                if sp.get('elbows'): turn(I['lowerarm' + e], np.stack([o - rad(sp['elbows']), o, o], 1)); turn(I['hand' + e], np.stack([o + rad(sp['elbows']) * .35, o, o], 1))
            jump = P[hips][:, 1] - P[hips][:, 1].mean()
            T[hips] = T[hips] + qr(qc(Q[r.par[hips]]), np.stack([0 * bob, bob - jump, 0 * bob], 1)) / r.world(T, R, K)[2][r.par[hips]]
            for _ in range(3):
                P, Q, S = r.world(T, R, K); over = np.zeros(N)
                for f in range(N):
                    for u, l, e, off in legs:
                        z, y, deg, down = foot(ph[f] - off); y += (z + jz - mid) * rise
                        if not down: continue
                        gap = np.array([side[e] - P[u][f, 0], z + jz - P[u][f, 2]]); most = np.sqrt(max(1e-6, (leg * .985) ** 2 - gap @ gap)) + y; over[f] = max(over[f], P[u][f, 1] - most)
                if over.max() < 1e-4: break
                soft = np.maximum(over, .5 * np.maximum(np.roll(over[:-1], 1), np.roll(over[:-1], -1))[np.arange(N) % (N - 1)])
                T[hips] = T[hips] - qr(qc(Q[r.par[hips]]), np.stack([0 * soft, soft, 0 * soft], 1)) / S[r.par[hips]]
            P, Q, S = r.world(T, R, K); slip = []
            for u, l, e, off in legs:
                out = np.sign(side[e]); across = np.array([1., 0, -out * .28])
                bones = [(u, P0[l][0] - P0[u][0]), (l, P0[e][0] - P0[l][0])]; RU, RL, RE = [], [], []; last = None
                for f in range(N):
                    z, y, deg, down = foot(ph[f] - off); y += (z + jz - mid) * rise; deg -= tip_; A = P[u][f]; goal = np.array([side[e], y, z + jz]); D = goal - A; n = np.linalg.norm(D); m = min(n, leg * .995); x = D / n; t = A + x * m
                    if down:
                        slip.append(n - m)
                    c = np.clip((L[0]**2 + m*m - L[1]**2) / (2 * L[0] * m), -1, 1); hinge = norm(across - (across @ x) * x); pole = np.cross(x, hinge); k = A + (x * c + pole * np.sqrt(1 - c*c)) * L[0]
                    side0 = np.array([1., 0, 0])
                    qu = qm(frame(k - A, hinge), qm(qc(frame(bones[0][1], side0)), Q0[u][0])); ql = qm(frame(t - k, hinge), qm(qc(frame(bones[1][1], side0)), Q0[l][0])); qe = qm(qexp(np.array([np.radians(deg), 0, 0])), Q0[e][0])
                    RU.append(qm(qc(Q[r.par[u]][f]), qu)); RL.append(qm(qc(qu), ql)); RE.append(qm(qc(ql), qe))
                for i, q in ((u, RU), (l, RL), (e, RE)): R[i] = norm(np.array(q))
                toe = next((c for c in r.N[e].get('children', []) if 'toe' in r.N[c]['name']), None)
                if toe is not None:  # flat on the floor as the heel comes up
                    R[toe] = norm(np.stack([qm(r.rest[toe][1], np.array([0, 0, 0, 1.])) for f in range(N)]))
            write(a, T, R, K, 120); opens[name] = [(R[i][0], T[i][0]) for i in range(len(r.N))]
            print(f"{name}: {2 * 60 / sp['every']:.1f} steps a second, planted {d:.0%} of the loop, planted foot out of reach by at most {max(slip) * unit:.2f} units")
    # the moves that lead into a run end on its first pose: their last frames turn toward the new one
    st = md['rigs'][who]['states']
    for pre in ('', 'hands:'):
        for key in ('initialDash', 'dashTurn', 'runStart'):
            a = next((x for x in g['animations'] if x['name'] == st.get(pre + key)), None)
            if a is None: continue
            dur = max(float(G.acc(s['input']).max()) for s in a['samplers']); n = int(round(dur * 60)) + 1; T, R, K, _ = read(a, n); m = min(n - 1, 9)
            w = np.clip((np.arange(n) - (n - 1 - m)) / m, 0, 1); w = (w * w * (3 - 2 * w))[:, None]
            for i, (q, t) in enumerate(opens[st[pre + 'run']]):
                q = q if q @ R[i][-1] >= 0 else -q; R[i] = norm(np.where((R[i] @ q)[:, None] < 0, -R[i], R[i]) * (1 - w) + q * w); T[i] = T[i] * (1 - w) + t * w
            write(a, T, R, K, 60); print('  ' + a['name'] + ': runs into the new first step')
    squeeze(g, B, dst)
    # only this fighter's strides change in the file
    k = text.index('"strides"', text.index('"' + who + '"', text.index('"profiles"'))); o = text.index('{', k); e = text.index('}', o)
    new = dict(prof['strides'], **strides); inner = text[o:e+1]; nl = '\n' in inner
    text = text[:o] + (json.dumps(new) if not nl else '{' + ','.join(inner[1:inner.index('"')] + json.dumps(a) + ': ' + json.dumps(b) for a, b in new.items()) + inner[inner.rstrip('}').rstrip().__len__():]) + text[e+1:]
    json.loads(text); open(models, 'w', encoding='utf-8', newline='').write(text); print(who, new)


if __name__ == '__main__': main(*sys.argv[1:6])
