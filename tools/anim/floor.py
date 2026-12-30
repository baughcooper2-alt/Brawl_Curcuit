# floor.py <model.glb> <height> [bone-name-start ...] : how far each clip puts the skin on those bones (default: all) under the floor (game units), and when.
# clear() is what repose.py's CLEAR uses: wings and tails that go through the floor are swung out of it, only as far and as long as needed.
import os, sys
import numpy as np
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from supple import qm, qc, qr, norm, mix


class Skin:
    def __init__(s, B, parts, most=500):
        G, g = B.G, B.G.g; s.B, s.V = B, []
        for mi, me in enumerate(g['meshes']):
            node = next((n for n in g['nodes'] if n.get('mesh') == mi), {})
            for p in me['primitives']:
                A = p['attributes']
                if 'JOINTS_0' not in A or 'skin' not in node: continue
                js = g['skins'][node['skin']]['joints']; nm = [g['nodes'][j]['name'] for j in js]; j = G.acc(A['JOINTS_0']).astype(int); w = G.acc(A['WEIGHTS_0']).astype(float); w = w / w.sum(1, keepdims=True)
                v = G.acc(A['POSITION']).astype(float); ib = G.acc(g['skins'][node['skin']]['inverseBindMatrices']).reshape(-1, 4, 4).transpose(0, 2, 1).astype(float)
                ok = np.array([not parts or n.startswith(tuple(parts)) for n in nm]); ids = np.nonzero((w * ok[j]).sum(1) > .5)[0]
                if not len(ids): continue
                ids = ids[::max(1, len(ids) // most)]; jobs = []
                for k in range(4):
                    for b in np.unique(j[ids, k][w[ids, k] > 0]):
                        m = np.nonzero((j[ids, k] == b) & (w[ids, k] > 0))[0]; jobs.append((js[b], m, w[ids, k][m], v[ids][m] @ ib[b][:3, :3].T + ib[b][:3, 3]))
                s.V.append((len(ids), jobs))

    def low(s, T, R, S):
        P, Q, K = s.B.r.world(T, R, S); n = len(T[0]); best = np.full(n, 9e9)
        for size, jobs in s.V:
            y = np.zeros((n, size))
            for i, m, w, l in jobs: y[:, m] += w * (P[i][:, None, 1] + qr(Q[i][:, None, :], K[i][:, None, :] * l[None])[..., 1])
            best = np.minimum(best, y.min(1))
        return best / s.B.k


def bend(B, T, R, S, way, a):
    """the pose with `way` ({bone: turn, 'bone=': place, 'scale': k}) let in by a (one share a frame)"""
    from repose import Q
    R = list(R); S = list(S); I, par = B.I, B.par
    for x in sorted((x for x in way if x != 'scale'), key=lambda x: B.r.order.index(I[x.rstrip('=')])):
        i = I[x.rstrip('=')]; wq = B.r.world(T, R, S)[1]
        if x[-1] == '=': q = mix(wq[i], qm(qm(qm(wq[par[i]], qc(B.rest_q[par[i]])[None]), Q(*way[x])[None]), B.rest_q[i][None]), a[:, None])
        else: q = qm(np.stack([Q(*(np.array(way[x]) * k)) for k in a]), wq[i])
        R[i] = norm(qm(qc(wq[par[i]]), q))
    for x, k in way.get('scale', {}).items(): S[I[x]] = S[I[x]] * (1 + (k - 1) * a)[:, None]
    return R, S


def clear(B, clip, skin, ways, limit=-.2, reach=2):
    n = B.length(clip); T, R, S, used = B.sample(clip, np.arange(n)); full = (T, R, S); pick = np.unique(np.r_[np.arange(0, n, 3), n - 1]); T, R, S = ([x[pick] for x in y] for y in full); y0 = skin.low(T, R, S)
    if y0.min() >= limit: return None
    grid = np.linspace(0, 1, 7); best = None; m = len(pick)
    for way in ways:
        Y = np.stack([y0] + [skin.low(T, *bend(B, T, R, S, way, np.full(m, g))) for g in grid[1:]]); need = np.zeros(m)
        for f in range(m):
            ok = np.nonzero(Y[:, f] >= limit)[0]; need[f] = grid[ok[0]] if len(ok) else grid[Y[:, f].argmax()]
        left = Y.max(0).min(); score = (max(0, limit - left) * 3 + need.max() + .3 * need.mean())
        if best is None or score < best[0]: best = score, way, need
        if left >= limit and need.max() < .6: break
    _, way, need = best; need = np.interp(np.arange(n), pick, need); T, R, S = full; pad = np.pad(need, 8, 'edge'); a = np.max([np.roll(pad, k) for k in range(-reach - 2, reach + 3)], 0); g = np.exp(-.5 * (np.arange(-4, 5) / 1.8) ** 2); a = np.convolve(a, g / g.sum(), 'same')[8:-8]
    R2, S2 = bend(B, T, R, S, way, a); y1 = skin.low(T, R2, S2)
    return dict(n=n, T=T, R=R2, S=S2, used=used, bones={B.I[x.rstrip('=')] for x in way if x != 'scale'}, scaled={B.I[x] for x in way.get('scale', {})}, was=y0.min(), now=y1.min(), most=a.max(), way=way)


if __name__ == '__main__':
    import repose
    G = repose.Glb(sys.argv[1]); B = repose.Body(G, float(sys.argv[2])); sk = Skin(B, sys.argv[3:]); rows = []
    for c in B.clips:
        n = B.length(c); at = np.arange(0, n, 2); y = sk.low(*B.sample(c, at)[:3]); rows.append((y.min(), c, at[y.argmin()], n - 1, int((y < -.3).sum()) * 2))
    for y, c, f, n, k in sorted(rows):
        if y < -.3: print(f'{c:28} {y:6.2f} at {f:3}/{n}  frames under {k}')
