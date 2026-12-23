"""Small props as GLBs in models/props (metres, at the fighter's scale; the game reads flat colours). Held things sit in the fist: +Y
runs out past the thumb. Parts named glow_* are drawn as light. Used by each fighter's props.py."""
import json
import os
import struct

import numpy as np

OUT = os.path.join(os.path.dirname(os.path.abspath(__file__)), '../../../BrawlCircuit/Assets/StreamingAssets/models/props')
GUN, STEEL = '34383d', '9aa3ab'                           # (the metals)
O = (0, 0, 0)


def rgb(h):                                               # (the game works in gamma space and reads the factor as it is)
    return [round(int(h[i:i + 2], 16) / 255, 4) for i in (0, 2, 4)] + [1]


def flat(tris):
    """Triangles (n, 3, 3) -> positions and flat normals."""
    t = np.asarray(tris, float)
    n = np.cross(t[:, 1] - t[:, 0], t[:, 2] - t[:, 0])
    n /= np.maximum(1e-12, np.linalg.norm(n, axis=1))[:, None]
    return t.reshape(-1, 3), np.repeat(n, 3, 0)


def box(at, size):
    c, s = np.array(at, float), np.array(size, float) / 2
    out = []
    for ax in range(3):
        for sg in (1, -1):
            u, v = np.roll(np.eye(3), 0, 0)[(ax + 1) % 3] * s[(ax + 1) % 3], np.eye(3)[(ax + 2) % 3] * s[(ax + 2) % 3]
            o = c + np.eye(3)[ax] * s[ax] * sg
            q = [o - u - v, o + u - v, o + u + v, o - u + v]
            q = q if sg > 0 else q[::-1]
            out += [[q[0], q[1], q[2]], [q[0], q[2], q[3]]]
    return flat(out)


def tube(rings, axis=1, at=(0, 0, 0), n=14):
    """A turned solid: rings [(along the axis, radius)], closed at both ends, smooth round."""
    A = np.linspace(0, 2 * np.pi, n, endpoint=False)
    e = np.eye(3)
    ax, u, v = e[axis], e[(axis + 1) % 3], e[(axis + 2) % 3]
    P, N = [], []
    ring = lambda h, r: np.array([np.array(at) + ax * h + (u * np.cos(a) + v * np.sin(a)) * r for a in A])
    rad = np.array([u * np.cos(a) + v * np.sin(a) for a in A])
    for (h0, r0), (h1, r1) in zip(rings, rings[1:]):
        a, b = ring(h0, r0), ring(h1, r1)
        sl = np.array([r0 - r1, h1 - h0]) / max(1e-9, np.hypot(r0 - r1, h1 - h0))
        nr = rad * sl[1] + ax * sl[0]
        for i in range(n):
            j = (i + 1) % n
            for t in ((a, i), (b, j), (b, i)), ((a, i), (a, j), (b, j)):
                for w, k in t:
                    P.append(w[k])
                    N.append(nr[k])
    for (h, r), s in ((rings[0], -1), (rings[-1], 1)):
        a, c = ring(h, r), np.array(at) + ax * h
        for i in range(n):
            j = (i + 1) % n
            P += [c, a[i], a[j]] if s > 0 else [c, a[j], a[i]]
            N += [ax * s] * 3
    return np.array(P), np.array(N)


def rot(mesh, axis, deg, about=(0, 0, 0)):
    a = np.radians(deg)
    e = np.roll(np.eye(3), 0, 0)
    i, j = (axis + 1) % 3, (axis + 2) % 3
    R = np.eye(3)
    R[i, i], R[i, j], R[j, i], R[j, j] = np.cos(a), -np.sin(a), np.sin(a), np.cos(a)
    return (mesh[0] - about) @ R.T + about, mesh[1] @ R.T


def write(name, parts):
    """parts: [(node name, colour, mesh, node position)]."""
    parts = [(n, ('glow_' if n.startswith('glow_') else 'c') + c, m, at) for n, c, m, at in parts]
    cols = sorted({c for _, c, _, _ in parts})
    g = dict(asset=dict(version='2.0', generator='Brawl Circuit tools/fighters/kit/propkit.py'), scene=0, scenes=[dict(nodes=list(range(len(parts))))], nodes=[], meshes=[],
             materials=[dict(name=c, pbrMetallicRoughness=dict(baseColorFactor=rgb(c[-6:]), metallicFactor=0.4 if c[-6:] in (GUN, STEEL) else 0.0, roughnessFactor=0.55)) for c in cols], accessors=[], bufferViews=[])
    buf = b''
    for node, col, (P, N), at in parts:
        ids = []
        for a, t, ct, ty in ((P, np.float32, 5126, 'VEC3'), (N, np.float32, 5126, 'VEC3'), (np.arange(len(P)), np.uint16, 5123, 'SCALAR')):
            b = np.asarray(a, t).tobytes()
            g['bufferViews'].append(dict(buffer=0, byteOffset=len(buf), byteLength=len(b)))
            ac = dict(bufferView=len(g['bufferViews']) - 1, componentType=ct, count=len(P), type=ty)
            if ty == 'VEC3':
                ac.update(min=[float(x) for x in np.asarray(a, t).min(0)], max=[float(x) for x in np.asarray(a, t).max(0)])
            g['accessors'].append(ac)
            ids.append(len(g['accessors']) - 1)
            buf += b + b'\0' * (-len(b) % 4)
        g['meshes'].append(dict(name=node, primitives=[dict(attributes=dict(POSITION=ids[0], NORMAL=ids[1]), indices=ids[2], material=cols.index(col))]))
        g['nodes'].append(dict(name=node, mesh=len(g['meshes']) - 1, translation=[float(x) for x in at]))
    g['buffers'] = [dict(byteLength=len(buf))]
    j = json.dumps(g, separators=(',', ':')).encode()
    j += b' ' * (-len(j) % 4)
    open(os.path.join(OUT, name + '.glb'), 'wb').write(struct.pack('<III', 0x46546C67, 2, 28 + len(j) + len(buf)) + struct.pack('<II', len(j), 0x4E4F534A) + j + struct.pack('<II', len(buf), 0x004E4942) + buf)
    print(name, sum(len(m[0]) // 3 for _, _, m, _ in parts), 'triangles')
