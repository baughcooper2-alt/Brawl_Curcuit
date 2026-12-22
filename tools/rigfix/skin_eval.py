# Pose a fighter GLB that clip_fix.py is editing: node world matrices at given clip times, and the skinned body (linear
# blend skinning, numpy only). clip_fix's steps change key values in memory; this reads them from there, so a step can see
# where the mesh is after the steps before it (the "ground" step uses it to keep the body out of the floor).
import numpy as np

COMP = {5126: ('<f4', 4), 5123: ('<u2', 2), 5121: ('u1', 1), 5125: ('<u4', 4), 5122: ('<i2', 2), 5120: ('i1', 1)}
NCOMP = {'SCALAR': 1, 'VEC2': 2, 'VEC3': 3, 'VEC4': 4, 'MAT4': 16}


def qmat(q):
    x, y, z, w = q[..., 0], q[..., 1], q[..., 2], q[..., 3]
    m = np.empty(q.shape[:-1] + (3, 3))
    m[..., 0, 0] = 1 - 2 * (y * y + z * z); m[..., 0, 1] = 2 * (x * y - z * w); m[..., 0, 2] = 2 * (x * z + y * w)
    m[..., 1, 0] = 2 * (x * y + z * w); m[..., 1, 1] = 1 - 2 * (x * x + z * z); m[..., 1, 2] = 2 * (y * z - x * w)
    m[..., 2, 0] = 2 * (x * z - y * w); m[..., 2, 1] = 2 * (y * z + x * w); m[..., 2, 2] = 1 - 2 * (x * x + y * y)
    return m


def slerp(a, b, t):
    a = a / np.linalg.norm(a, axis=-1, keepdims=True); b = b / np.linalg.norm(b, axis=-1, keepdims=True)
    d = np.sum(a * b, -1, keepdims=True); b = np.where(d < 0, -b, b); d = np.abs(d)
    t = t[..., None]
    th = np.arccos(np.clip(d, -1, 1)); s = np.sin(th); s = np.where(s < 1e-9, 1, s)
    r = np.where(d > 0.9995, a + (b - a) * t, (np.sin((1 - t) * th) * a + np.sin(t * th) * b) / s)
    return r / np.linalg.norm(r, axis=-1, keepdims=True)


class Poser:
    def __init__(self, g):
        self.g = g; j = g.j
        self.N = len(j['nodes'])
        self.parent = np.full(self.N, -1)
        for i, nd in enumerate(j['nodes']):
            for c in nd.get('children', []): self.parent[c] = i
        order, seen = [], set()
        def visit(i):
            if i in seen: return
            if self.parent[i] >= 0: visit(self.parent[i])
            seen.add(i); order.append(i)
        for i in range(self.N): visit(i)
        self.order = order
        self.rest_t = np.array([nd.get('translation', [0, 0, 0]) for nd in j['nodes']], float)
        self.rest_r = np.array([nd.get('rotation', [0, 0, 0, 1]) for nd in j['nodes']], float)
        self.rest_s = np.array([nd.get('scale', [1, 1, 1]) for nd in j['nodes']], float)
        self.body = self._body()

    def _acc(self, i):  # any accessor of the original file (mesh data is never edited)
        g = self.g; a = g.j['accessors'][i]; v = g.j['bufferViews'][a['bufferView']]
        dt, sz = COMP[a['componentType']]; k = NCOMP[a['type']]
        st = v.get('byteStride', sz * k); off = g.bin0 + v.get('byteOffset', 0) + a.get('byteOffset', 0); n = a['count']
        if st == sz * k: arr = np.frombuffer(bytes(g.d[off:off + n * k * sz]), dtype=dt).reshape(n, k)
        else: arr = np.stack([np.frombuffer(bytes(g.d[off + r * st:off + r * st + sz * k]), dtype=dt) for r in range(n)])
        arr = arr.astype(np.float64)
        if a.get('normalized') and dt != '<f4':
            arr = arr / ({1: 255.0, 2: 65535.0}[sz] if dt.lstrip('<').startswith('u') else {1: 127.0, 2: 32767.0}[sz])
        return arr

    def _body(self):
        j = self.g.j; best = None
        for nd in j['nodes']:
            if 'mesh' not in nd or 'skin' not in nd: continue
            sk = j['skins'][nd['skin']]
            for pr in j['meshes'][nd['mesh']]['primitives']:
                at = pr['attributes']
                if 'JOINTS_0' not in at: continue
                pos = self._acc(at['POSITION'])
                if best is not None and len(pos) <= len(best['pos']): continue
                w = self._acc(at['WEIGHTS_0']); w = w / np.maximum(w.sum(1, keepdims=True), 1e-9)
                best = dict(pos=pos, jidx=self._acc(at['JOINTS_0']).astype(int), w=w, joints=np.array(sk['joints']),
                            ibm=self._acc(sk['inverseBindMatrices']).reshape(-1, 4, 4).transpose(0, 2, 1))
        if best is not None:
            best['dom'] = best['joints'][best['jidx'][np.arange(len(best['pos'])), best['w'].argmax(1)]]
        return best

    def local(self, clip, times):
        """Local TRS of every node at the given times (seconds), from the clip's keys as they are now."""
        g = self.g; a = g.anims[clip]; F = len(times)
        T = np.repeat(self.rest_t[None], F, 0); R = np.repeat(self.rest_r[None], F, 0); S = np.repeat(self.rest_s[None], F, 0)
        for c in a['channels']:
            tg = c['target']; path = tg['path']
            if path not in ('translation', 'rotation', 'scale') or 'node' not in tg: continue
            s = a['samplers'][c['sampler']]
            ti = g.read(s['input'])[:, 0]; vo = g.read(s['output'])
            k = np.clip(np.searchsorted(ti, times, side='right') - 1, 0, len(ti) - 1); k2 = np.clip(k + 1, 0, len(ti) - 1)
            u = np.clip((times - ti[k]) / np.where(k2 > k, ti[k2] - ti[k], 1), 0, 1)
            if s.get('interpolation') == 'STEP': u = u * 0
            if path == 'rotation': R[:, tg['node']] = slerp(vo[k], vo[k2], u)
            else: (T if path == 'translation' else S)[:, tg['node']] = vo[k] + (vo[k2] - vo[k]) * u[:, None]
        return T, R, S

    def world(self, T, R, S):
        F = T.shape[0]
        L = np.zeros((F, self.N, 4, 4)); L[..., 3, 3] = 1
        L[..., :3, :3] = qmat(R) * S[..., None, :]; L[..., :3, 3] = T
        W = np.empty_like(L)
        for i in self.order:
            p = self.parent[i]
            W[:, i] = L[:, i] if p < 0 else W[:, p] @ L[:, i]
        return W

    def skin(self, W, chunk=6):
        b = self.body; p = np.concatenate([b['pos'], np.ones((len(b['pos']), 1))], 1); out = []
        for i in range(0, len(W), chunk):
            M = W[i:i + chunk, b['joints']] @ b['ibm'][None]
            bl = np.einsum('vk,fvkij->fvij', b['w'], M[:, b['jidx']])
            out.append(np.einsum('fvij,vj->fvi', bl, p)[..., :3])
        return np.concatenate(out, 0)
