"""Bakes a few clips straight into a fighter's finished GLB: no Blender and no .blend file, a second or two a clip.

    cd tools/fighters/<fighter>; python ../kit/quickbake.py <finished.glb> <out.glb> Clip,Clip        [--compare: write nothing, only say how far each clip is from the one in the file]

The same poses as animate.py's (it calls the same solver); the bones' rest places are read from the GLB. Only the named clips change:
the mesh, the face, the face's keys in those clips and every other clip stay as they are."""
import os
import struct
import sys

import numpy as np

sys.path[:0] = [os.getcwd(), os.path.dirname(os.path.abspath(__file__))]
sys.dont_write_bytecode = True
import putclip  # noqa: E402

YUP = np.array([[1, 0, 0, 0], [0, 0, 1, 0], [0, -1, 0, 0], [0, 0, 0, 1.0]])      # Blender's axes to glTF's
FPS = 60


def mat(q):
    x, y, z, w = q
    return np.array([[1 - 2 * (y * y + z * z), 2 * (x * y - z * w), 2 * (x * z + y * w)], [2 * (x * y + z * w), 1 - 2 * (x * x + z * z), 2 * (y * z - x * w)], [2 * (x * z - y * w), 2 * (y * z + x * w), 1 - 2 * (x * x + y * y)]])


def quat(m):
    k = np.array([[m[0, 0] - m[1, 1] - m[2, 2], 0, 0, 0], [m[0, 1] + m[1, 0], m[1, 1] - m[0, 0] - m[2, 2], 0, 0], [m[0, 2] + m[2, 0], m[1, 2] + m[2, 1], m[2, 2] - m[0, 0] - m[1, 1], 0],
                  [m[2, 1] - m[1, 2], m[0, 2] - m[2, 0], m[1, 0] - m[0, 1], m[0, 0] + m[1, 1] + m[2, 2]]]) / 3
    return np.linalg.eigh(k)[1][:, -1]


def rest(j):
    """Every node's place in the world as the model rests."""
    par = {c: i for i, n in enumerate(j['nodes']) for c in n.get('children', [])}
    done = {}

    def at(i):
        if i not in done:
            n = j['nodes'][i]
            m = np.eye(4)
            m[:3, :3] = mat(n.get('rotation', (0, 0, 0, 1))) * np.array(n.get('scale', (1, 1, 1)))
            m[:3, 3] = n.get('translation', (0, 0, 0))
            done[i] = at(par[i]) @ m if i in par else m
        return done[i]
    return {n.get('name'): at(i) for i, n in enumerate(j['nodes'])}, par


def main():
    args = [a for a in sys.argv[1:] if a != '--compare']
    compare = '--compare' in sys.argv
    import gear
    from acts import C
    from clips import CLIPS
    from poser import settle, solve
    from rig import BONES, NAMES
    clips = {**CLIPS, **C}
    par = {n: p for n, p, _, _ in BONES}
    j, b = putclip.load(args[0])
    ids = {n.get('name'): i for i, n in enumerate(j['nodes'])}
    W, up = rest(j)
    R = {n: np.linalg.inv(YUP) @ W[n] for n in NAMES}                              # (as Blender has them: animate.py's RESTM)
    for name in args[2].split(','):
        length, travel, loop, fn = clips[name]
        n = max(2, int(round(length * FPS)))
        T, Q, S = ({k: [] for k in NAMES} for _ in range(3))
        short = {}
        for f in range(n + 1):
            p = fn(0.0 if loop and f == n else f / n)
            D, H, sc, over = solve(p if p.get('done') else settle(p))
            for k, v in over.items(): short[k] = max(short.get(k, 0), v)
            G = {}
            for k in NAMES:
                g = np.eye(4)
                g[:3, :3] = D[k] @ R[k][:3, :3]
                g[:3, 3] = H[k]
                G[k] = g
                top = G[par[k]] if par[k] else np.linalg.inv(YUP) @ (W[j['nodes'][up[ids[k]]]['name']] if ids[k] in up else np.eye(4))
                lo = np.linalg.inv(top) @ g
                q = quat(lo[:3, :3])
                Q[k].append(-q if Q[k] and Q[k][-1] @ q < 0 else q)
                T[k].append(lo[:3, 3])
                S[k].append(sc.get(k, (1, 1, 1)))
        anim = next((a for a in j['animations'] if a['name'] == name), None)
        if anim is None:                                                             # a new clip: it keys what the first one does, and no face
            like = next(a for a in j['animations'] if a['name'] in clips)
            anim = dict(name=name, samplers=like['samplers'], channels=[c for c in like['channels'] if j['nodes'][c['target']['node']].get('name') in par and c['target']['path'] != 'weights'])
            j['animations'].append(anim)
        if compare:
            far = {}
            for c in anim['channels']:
                k, path = j['nodes'][c['target']['node']].get('name'), c['target']['path']
                if k not in par or path == 'weights': continue
                s = anim['samplers'][c['sampler']]
                t = np.frombuffer(putclip.raw(j, b, s['input']), '<f4')
                v = np.frombuffer(putclip.raw(j, b, s['output']), '<f4').reshape(len(t), -1)
                new = np.array({'translation': T, 'rotation': Q, 'scale': S}[path][k])
                at = np.clip(np.rint(t * FPS).astype(int), 0, n)
                d = np.degrees(2 * np.arccos(np.clip(np.abs((v * new[at]).sum(1)), 0, 1))) if path == 'rotation' else np.abs(v - new[at]).max(1)
                far[path] = max(far.get(path, (0, '')), (float(d.max()), k))
            print(name, n, 'frames', far)
            continue
        had = {(c['target']['node'], c['target']['path']) for c in anim['channels']}

        def put(a, kind, **k):
            data = np.asarray(a, '<f4').tobytes()
            b.extend(b'\0' * (-len(b) % 4))
            j['bufferViews'].append({'buffer': 0, 'byteOffset': len(b), 'byteLength': len(data)})
            b.extend(data)
            j['accessors'].append({'bufferView': len(j['bufferViews']) - 1, 'componentType': 5126, 'count': len(a), 'type': kind, **k})
            return len(j['accessors']) - 1
        kept = [c for c in anim['channels'] if j['nodes'][c['target']['node']].get('name') not in par or c['target']['path'] == 'weights']   # (his face)
        ss = [dict(anim['samplers'][c['sampler']]) for c in kept]
        cs = [dict(c, sampler=i) for i, c in enumerate(kept)]
        clock = put(np.arange(n + 1) / FPS, 'SCALAR', min=[0.0], max=[n / FPS])
        for k in NAMES:
            for path, v, kind in (('translation', T, 'VEC3'), ('rotation', Q, 'VEC4'), ('scale', S, 'VEC3')):
                if path != 'rotation' and k not in ('hips', *gear.SCALED) and (ids[k], path) not in had: continue
                ss.append({'input': clock, 'output': put(v[k], kind), 'interpolation': 'LINEAR'})
                cs.append({'sampler': len(ss) - 1, 'target': {'node': ids[k], 'path': path}})
        anim['samplers'], anim['channels'] = ss, cs
        print(name, n, 'frames,', len(cs) - len(kept), 'channels,', len(kept), 'of the face kept; out of reach (mm)', {k: round(v * 1000) for k, v in short.items() if v > 1e-3})
    if not compare: putclip.save(args[1], j, b)


if __name__ == '__main__':
    main()
