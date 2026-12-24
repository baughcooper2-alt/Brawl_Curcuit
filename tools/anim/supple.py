# supple.py <in.glb> <out.glb> <rig> <data dir> [linger]
# Gives Darwin's, Koko's and Echo's clips what Kaiser's and Grudge's have (their specs key only hips, chest and head, and most
# strikes stop dead in the hit pose). Run once, on clips that haven't had it (asset.extras.supple says so). No Blender.
#   1. Every clip: the chest's bend is shared with the spine (and the head's with the neck, where there is one). The chest and head
#      face exactly as before, and the hands stay where they were. It depends on the pose alone, so clips still meet as they did.
#   2. Every attack: after its last blow the body carries on the way it was going, then settles, instead of freezing. The first
#      frame of each blow and the last frame of the clip are untouched. Feet and hands on the floor stay there.
# With `linger` (a second pass, over the result of the first): wherever a move still stands dead still for 4 frames or more, the body
# keeps going with what it was doing and sways to rest, chest first, head and arms after it. Hit frames and planted feet stay put.
import json, os, sys
import numpy as np
sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', 'fighters', 'kit'))
from graft import Glb, _pack
import struct

FEEL = {  # peak: frames to the furthest point; deg: how far the chest carries; sink: hips, share of height; bounce: the swing back
    'darwin': dict(peak=5, deg=11, sink=.022, bounce=.15), 'duddud': dict(peak=4, deg=12, sink=.014, bounce=.35),
    'echo': dict(peak=3, deg=13, sink=.012, bounce=.4)}
SPINE, NECK = .45, .4


def qm(a, b):
    ax, ay, az, aw = np.moveaxis(a, -1, 0); bx, by, bz, bw = np.moveaxis(b, -1, 0)
    return np.stack([aw*bx+ax*bw+ay*bz-az*by, aw*by-ax*bz+ay*bw+az*bx, aw*bz+ax*by-ay*bx+az*bw, aw*bw-ax*bx-ay*by-az*bz], -1)
def qc(a): return a * np.array([-1, -1, -1, 1.])
def qr(q, v): t = 2 * np.cross(q[..., :3], v); return v + q[..., 3:] * t + np.cross(q[..., :3], t)
def norm(v): return v / np.maximum(np.linalg.norm(v, axis=-1, keepdims=True), 1e-9)
def qlog(q):
    q = np.where(q[..., 3:] < 0, -q, q); s = np.linalg.norm(q[..., :3], axis=-1, keepdims=True)
    return np.where(s < 1e-8, 2 * q[..., :3], q[..., :3] / np.maximum(s, 1e-9) * 2 * np.arctan2(s, q[..., 3:]))
def qexp(v):
    a = np.linalg.norm(v, axis=-1, keepdims=True); return np.concatenate([np.where(a < 1e-8, v / 2, v / np.maximum(a, 1e-9) * np.sin(a / 2)), np.cos(a / 2)], -1)
def between(a, b):
    a, b = norm(a), norm(b); return norm(np.concatenate([np.cross(a, b), 1 + (a * b).sum(-1, keepdims=True)], -1))
def mix(a, b, w): return qm(a, qexp(qlog(qm(qc(a), b)) * w))
def step(x): x = np.clip(x, 0, 1); return x * x * (3 - 2 * x)


class Rig:
    def __init__(s, g):
        s.N = g['nodes']; s.id = {n.get('name'): i for i, n in enumerate(s.N)}
        s.par = {c: i for i, n in enumerate(s.N) for c in n.get('children', [])}
        s.order = []; stack = [i for i in range(len(s.N)) if i not in s.par]
        while stack: i = stack.pop(); s.order.append(i); stack += s.N[i].get('children', [])
        s.rest = [(np.array(n.get('translation', [0, 0, 0]), float), np.array(n.get('rotation', [0, 0, 0, 1]), float), np.array(n.get('scale', [1, 1, 1]), float)) for n in s.N]

    def world(s, T, R, Sc):
        P, Q, K = {}, {}, {}
        for i in s.order:
            p = s.par.get(i)
            if p is None: P[i], Q[i], K[i] = T[i], R[i], Sc[i]
            else: P[i] = P[p] + qr(Q[p], K[p] * T[i]); Q[i] = qm(Q[p], R[i]); K[i] = K[p] * Sc[i]
        return P, Q, K


def main(src, dst, rig, data, mode=''):
    G = Glb(src); g = G.g
    second = mode == 'linger'; past = g['asset'].get('extras', {}).get('supple', 0)
    assert past == (1 if second else 0), 'already done, or out of order: start from the clips as they were baked, then linger'
    feel = FEEL[rig]; r = Rig(g); I = r.id
    moves = json.load(open(os.path.join(data, 'characters', rig + '.json'), encoding='utf-8'))['moves']
    mapped = json.load(open(os.path.join(data, 'models.json'), encoding='utf-8'))['rigs'][rig]['moves']
    use = {}
    for k, v in mapped.items():
        c = v[0] if isinstance(v, list) else v.get('clip') if isinstance(v, dict) else v
        m = moves.get(k)
        if m and (m.get('hitboxes') or second): use.setdefault(c, []).append((k, m))
    hips, spine, chest, head, neck = (I.get(n) for n in ('hips', 'spine', 'chest', 'head', 'neck'))
    limbs = []
    for a, b in (('upperarm', 'lowerarm'), ('upperleg', 'lowerleg')):
        for sd in '.l', '.r':
            u, l = I[a + sd], I[b + sd]
            e = next(c for c in r.N[l]['children'] if r.N[c]['name'] in ('hand' + sd, 'wrist' + sd, 'foot' + sd)); limbs.append((u, l, e, a == 'upperarm'))
    held = [I[n] for n in ('gun.l', 'gun.r', 'wrench', 'Clip.L', 'Clip.R') if n in I]
    hands = [I['hand.l'], I['hand.r']]
    B = bytearray(G.b); done = 0; worst = 0
    r0 = r.world(*[[x[k][None] for x in r.rest] for k in range(3)])[0]
    H = max(v[0][1] for v in (r0[head],)) - min(r0[l[2]][0][1] for l in limbs[2:]); ankle = np.mean([r0[l[2]][0][1] for l in limbs[2:]])
    for a in g['animations']:
        ch = {(c['target']['node'], c['target']['path']): a['samplers'][c['sampler']] for c in a['channels']}
        dur = max(float(G.acc(s['input']).max()) for s in a['samplers']); n = int(round(dur * 60)) + 1
        if n < 2 or (chest, 'rotation') not in ch: continue
        f = np.arange(n) / 60.
        def track(i, path, k):
            s = ch.get((i, path))
            if s is None: return np.repeat(r.rest[i][k][None], n, 0)
            t = G.acc(s['input']).reshape(-1).astype(float); v = G.acc(s['output']).astype(float).reshape(len(t), -1)
            j = np.clip(np.searchsorted(t, f + 1e-5) - 1, 0, len(t) - 1); m = np.minimum(j + 1, len(t) - 1)
            w = np.where(m > j, (f - t[j]) / np.maximum(t[m] - t[j], 1e-9), 0).clip(0, 1)[:, None]
            if s.get('interpolation') == 'STEP': w = w * 0 + (w > .999)
            if path != 'rotation': return v[j] * (1 - w) + v[m] * w
            b = np.where((v[j] * v[m]).sum(1)[:, None] < 0, -v[m], v[m]); return norm(v[j] * (1 - w) + b * w)
        T, R, Sc = ([track(i, p, k) for i in range(len(r.N))] for k, p in enumerate(('translation', 'rotation', 'scale')))
        P0, Q0, K0 = r.world(T, R, Sc); touched = set()

        def share(top, low, part):  # low takes `part` of top's bend; top faces as it did
            rest = r.rest[top][1][None]; d = qlog(qm(qc(rest), R[top]))
            turn = qm(qm(rest, qexp(d * part)), qc(rest)); was = R[low]
            R[low] = norm(qm(was, turn)); R[top] = norm(qm(qc(R[low]), qm(was, R[top]))); touched.update((top, low))
        if not second:
            share(chest, spine, SPINE)
            if neck is not None: share(head, neck, NECK)

        carry = np.zeros(n); ws = np.ones(n); starts = []
        plays = [m for _, m in use.get(a['name'], []) if m.get('kind') in ('ground', 'air', 'special')] if not second else []
        if second and use.get(a['name']) and n > 8:
            m = use[a['name']][0][1]; sc = 1 if abs(m['total'] + 1 - n) <= 3 else (n - 1) / max(1, m['total'])
            marks = [h['start'] for h in m.get('hitboxes', [])] + ([m['throw']['frame']] if m.get('throw') else []) + [e['f'] for e in m.get('events', []) if e.get('t') in ('proj', 'aim')]
            starts = sorted({min(n - 1, int(round(x * sc))) for x in marks}); body = [i for i in (hips, spine, chest, neck, head, *(I[x + d] for x in ('upperarm', 'lowerarm') for d in ('.l', '.r'))) if i is not None]
            still = np.mean([np.degrees(np.linalg.norm(qlog(qm(qc(R[i][:-1]), R[i][1:])), axis=1)) for i in body], 0) < .3
            guard = np.ones(n)
            for x in starts: guard *= 1 - np.exp(-((np.arange(n) - x) / 1.6) ** 2)
            first = starts[0] if starts else 3; k = first; sway = {i: np.zeros((n, 3)) for i in (spine, chest, head)}; arms = np.zeros((n, 3)); flap = np.zeros(n); side = qr(Q0[root_of(r, hips)][0], np.array([1., 0, 0])); fwd = qr(Q0[root_of(r, hips)][0], np.array([0, 0, 1.]))
            while k < n - 1:
                e = k
                while e < n - 1 and still[e]: e += 1
                if e - k < 4 or k < 2: k = max(e, k + 1); continue
                lo, hi = max(first, k - 3), min(n - 1, e + 4); t = np.arange(n); env = step((t - lo) / 4) * step((hi - t) / 5) * guard
                go = qlog(qm(Q0[chest][k], qc(Q0[chest][max(0, k - 5)]))); size = np.linalg.norm(go); d = go / size if size > .05 else side
                long = e - k; per = 2 * long if long < 10 else 18; deg = feel['deg'] * (.75 if long < 10 else .6)
                def wave(lag):  # carries on, then sways to rest (a long hold keeps breathing)
                    x = np.maximum(t - lo - lag, 0); return np.sin(2 * np.pi * x / per) * (.45 + .55 * np.exp(-x / 14)) * env
                v = np.radians(deg) * (d * wave(0)[:, None] + .35 * fwd * wave(per / 4)[:, None])
                sway[spine] += .45 * v; sway[chest] += .55 * v; sway[head] -= np.radians(deg) * .7 * d * wave(2.5)[:, None]; arms += np.radians(deg) * 1.1 * d * wave(4)[:, None]; flap += np.radians(deg) * 1.6 * wave(3); carry += env * (.6 + .4 * np.abs(wave(0))); k = e
            if np.any(carry):
                T[hips] = T[hips] + qr(qc(Q0[r.par[hips]]), np.stack([0 * carry, -feel['sink'] * .5 * H * carry, 0 * carry], 1)) / K0[r.par[hips]]; touched.add(hips)
                def turn(i, vec): Q = r.world(T, R, Sc)[1]; R[i] = norm(qm(qm(qc(Q[r.par[i]]), qexp(vec)), Q[i])); touched.add(i)
                for i in (spine, chest, head): turn(i, sway[i])
                for d in ('.l', '.r'): turn(I['upperarm' + d], arms * .6); turn(I['lowerarm' + d], arms * .5)
                for d, o in (('.l', 1), ('.r', -1)):  # (wings beat with it, the ears a little behind the head)
                    if 'wing' + d in I: turn(I['wing' + d], fwd * (flap * o)[:, None])
                    if 'ear' + d in I: turn(I['ear' + d], side * (np.roll(flap, 2) * .35)[:, None])
        if plays:
            m = plays[0]; sc = 1 if abs(m['total'] + 1 - n) <= 3 else (n - 1) / m['total']
            starts = sorted({min(n - 1, int(round(h['start'] * sc))) for h in m['hitboxes']}); hit = starts[-1]; left = n - 1 - hit
            if left >= 8 and hit >= 2:
                t = np.arange(n) - hit; pk = feel['peak']; end = max(pk + 3, left - 2)
                up = step(t / pk); down = 1 - step((t - pk) / (end - pk)) ** .8
                carry = np.where(t > 0, up * down, 0) + np.where(t > pk, -feel['bounce'] * np.sin(np.pi * np.clip((t - pk) / (end - pk), 0, 1) * 2) * down * .5, 0)
                go = qlog(qm(Q0[chest][hit], qc(Q0[chest][max(0, hit - 5)]))); size = np.linalg.norm(go)
                if size < .05: go = qr(Q0[root_of(r, hips)][hit], np.array([1., 0, 0])); size = .25
                e = go / size * np.radians(min(feel['deg'], max(4, np.degrees(size) * .4)))
                late = np.interp(np.arange(n) - 2, np.arange(n), carry); late[:hit + 1] = 0; late[-1] = 0
                ground = m['kind'] == 'ground'
                if ground:
                    p = r.par[hips]; dn = np.zeros((n, 3)); dn[:, 1] = -feel['sink'] * H * carry
                    T[hips] = T[hips] + qr(qc(Q0[p]), dn) / K0[p]; touched.add(hips)
                def turn(i, vec):  # turned in the world, on top of what it does
                    Q = r.world(T, R, Sc)[1]; R[i] = norm(qm(qm(qc(Q[r.par[i]]), qexp(vec)), Q[i])); touched.add(i)
                turn(spine, e * .45 * carry[:, None]); turn(chest, e * .55 * carry[:, None]); turn(head, -e * .75 * carry[:, None] + e * .45 * late[:, None])
        P1, Q1, _ = r.world(T, R, Sc)
        floor = ankle
        for u, l, e, arm in limbs:
            low = 1 - step((P0[e][:, 1] - (floor + .02 * H)) / (.12 * H)); w = np.where(carry != 0, low, 1.)
            if arm:  # (eased between riding with the body and staying put, so nothing jumps)
                free = np.abs(carry) / max(1e-6, np.abs(carry).max()); w = 1 - step(free * 3) * (1 - low)
            elif not np.any(carry): continue
            else: w = np.ones(n)
            w = w[:, None]; goal = P1[e] * (1 - w) + P0[e] * w; face = mix(Q1[e], Q0[e], w)
            A, E, L1, L2 = P1[u], P1[l], np.linalg.norm(P0[l] - P0[u], axis=1), np.linalg.norm(P0[e] - P0[l], axis=1)
            d = goal - A; D = np.linalg.norm(d, axis=1); D2 = np.clip(D, np.abs(L1 - L2) + 1e-4, (L1 + L2) * .9995); x = norm(d)
            pole = P0[l] - P0[u]; pole = pole - (pole * x).sum(1, keepdims=True) * x; pole2 = E - A; pole2 = pole2 - (pole2 * x).sum(1, keepdims=True) * x
            y = norm(np.where(np.linalg.norm(pole, axis=1, keepdims=True) > .02 * L1[:, None], pole, pole2))
            c = np.clip((L1**2 + D2**2 - L2**2) / (2 * L1 * D2), -1, 1); el = A + (x * c[:, None] + y * np.sqrt(1 - c * c)[:, None]) * L1[:, None]; tip = A + x * D2[:, None]
            Qu = qm(between(P0[l] - P0[u], el - A), Q0[u]); Ql = qm(between(P0[e] - P0[l], tip - el), Q0[l])
            R[u] = norm(qm(qc(Q1[r.par[u]]), Qu)); R[l] = norm(qm(qc(Qu), Ql)); R[e] = norm(qm(qc(Ql), face)); touched.update((u, l, e))
        P2, Q2, K2 = r.world(T, R, Sc)
        for i in held:  # what a hand holds stays in that hand
            hd = min(hands, key=lambda x: np.linalg.norm(P0[i] - P0[x], axis=1).min()); p = r.par[i]
            near = np.linalg.norm(P0[i] - P0[hd], axis=1); w = (1 - step((near - .10 * H) / (.08 * H)))[:, None]
            if p in hands or w.max() == 0: continue
            rel = qm(qc(Q0[hd]), Q0[i]); off = qr(qc(Q0[hd]), P0[i] - P0[hd]); QW = mix(Q2[i], qm(Q2[hd], rel), w); PW = P2[i] * (1 - w) + (P2[hd] + qr(Q2[hd], off)) * w
            R[i] = norm(qm(qc(Q2[p]), QW)); T[i] = qr(qc(Q2[p]), PW - P2[p]) / K2[p]; touched.add(i); touched.add((i, 'T'))
        if plays or starts:
            P2 = r.world(T, R, Sc)[0]
            for s in starts: worst = max(worst, max(np.linalg.norm(P2[x][s] - P0[x][s]) for x in hands) / H)
        clock = None
        for i in sorted({t if isinstance(t, int) else t[0] for t in touched}):
            for path, v in (('rotation', R[i]), ('translation', T[i] if i == hips and np.any(carry) or (i, 'T') in touched else None)):
                if v is None: continue
                if clock is None:
                    ff = f.astype('<f4'); g['accessors'].append({'bufferView': _pack(B, g, ff.tobytes()), 'componentType': 5126, 'count': n, 'type': 'SCALAR', 'min': [0.0], 'max': [float(ff[-1])]}); clock = len(g['accessors']) - 1
                v = v.copy()
                if path == 'rotation':
                    for k in range(1, n):
                        if v[k] @ v[k - 1] < 0: v[k] = -v[k]
                g['accessors'].append({'bufferView': _pack(B, g, v.astype('<f4').tobytes()), 'componentType': 5126, 'count': n, 'type': 'VEC4' if path == 'rotation' else 'VEC3'})
                a['samplers'].append({'input': clock, 'output': len(g['accessors']) - 1, 'interpolation': 'LINEAR'}); k = len(a['samplers']) - 1
                c = next((c for c in a['channels'] if c['target'] == {'node': i, 'path': path}), None)
                if c: c['sampler'] = k
                else: a['channels'].append({'sampler': k, 'target': {'node': i, 'path': path}})
        done += bool(np.any(carry))
        # samplers no channel plays any more
        live = sorted({c['sampler'] for c in a['channels']}); to = {o: k for k, o in enumerate(live)}
        a['samplers'] = [a['samplers'][o] for o in live]
        for c in a['channels']: c['sampler'] = to[c['sampler']]
    if second: g['asset']['extras']['supple'] = 2
    squeeze(g, B, dst); print(f'{rig}: {len(g["animations"])} clips, {done} attacks carried through; a hand on a hit frame moved at most {worst*100:.2f}% of his height')


def root_of(r, i):
    while i in r.par: i = r.par[i]
    return i


def squeeze(g, B, dst):  # leaves out data nothing points at, and writes the file
    used = set()
    for m in g.get('meshes', []):
        for p in m['primitives']:
            used |= set(p['attributes'].values()) | {p[k] for k in ('indices',) if k in p}
            for t in p.get('targets', []): used |= set(t.values())
    used |= {s['inverseBindMatrices'] for s in g.get('skins', []) if 'inverseBindMatrices' in s}
    for a in g['animations']:
        for s in a['samplers']: used |= {s['input'], s['output']}
    ids = sorted(used); at = {o: k for k, o in enumerate(ids)}; g['accessors'] = [g['accessors'][o] for o in ids]
    for m in g.get('meshes', []):
        for p in m['primitives']:
            p['attributes'] = {k: at[v] for k, v in p['attributes'].items()}
            if 'indices' in p: p['indices'] = at[p['indices']]
            if 'targets' in p: p['targets'] = [{k: at[v] for k, v in t.items()} for t in p['targets']]
    for s in g.get('skins', []):
        if 'inverseBindMatrices' in s: s['inverseBindMatrices'] = at[s['inverseBindMatrices']]
    for a in g['animations']:
        for s in a['samplers']: s['input'], s['output'] = at[s['input']], at[s['output']]
    holders = [a for a in g['accessors']] + [i for i in g.get('images', [])] + [a['sparse'][k] for a in g['accessors'] if 'sparse' in a for k in ('indices', 'values')]
    vs = sorted({h['bufferView'] for h in holders if 'bufferView' in h}); vt = {o: k for k, o in enumerate(vs)}; out = bytearray(); nv = []
    for o in vs:
        v = dict(g['bufferViews'][o]); s = v.get('byteOffset', 0)
        while len(out) % 4: out.append(0)
        v['byteOffset'] = len(out); out += B[s:s + v['byteLength']]; nv.append(v)
    for h in holders:
        if 'bufferView' in h: h['bufferView'] = vt[h['bufferView']]
    while len(out) % 4: out.append(0)
    g['bufferViews'] = nv; g['buffers'] = [{'byteLength': len(out)}]; g['asset'].setdefault('extras', {})['supple'] = max(1, g['asset'].get('extras', {}).get('supple', 0))
    j = json.dumps(g, separators=(',', ':')).encode(); j += b' ' * (-len(j) % 4)
    open(dst, 'wb').write(struct.pack('<4sII', b'glTF', 2, 28 + len(j) + len(out)) + struct.pack('<I4s', len(j), b'JSON') + j + struct.pack('<I4s', len(out), b'BIN\0') + out)


if __name__ == '__main__': main(*sys.argv[1:6])
