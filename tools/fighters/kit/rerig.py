"""Move, re-hang or add joints in a fighter's GLB before a new body is built on it. Directions stay as they were; joints that
aren't named stay where they are. The clips in the file still belong to the old skeleton: bake new ones.

    from rerig import rerig
    rerig(src, dst, move={'ear.l': (x, y, z)}, parent={'gun.l': 'Claw.L'}, add={'wrench': ('hips', (x, y, z))}, point={'arm.l': (x, y, z)})   # kit axes, metres"""
import json
import struct

import numpy as np

from graft import Glb, _pack

T = np.array([[1, 0, 0, 0], [0, 0, 1, 0], [0, -1, 0, 0], [0, 0, 0, 1.0]])      # kit axes to glTF's


def local(n):
    if 'matrix' in n:
        return np.array(n['matrix'], float).reshape(4, 4).T
    x, y, z, w = n.get('rotation', (0, 0, 0, 1))
    m = np.eye(4)
    m[:3, :3] = np.array([[1 - 2 * (y * y + z * z), 2 * (x * y - z * w), 2 * (x * z + y * w)], [2 * (x * y + z * w), 1 - 2 * (x * x + z * z), 2 * (y * z - x * w)],
                          [2 * (x * z - y * w), 2 * (y * z + x * w), 1 - 2 * (x * x + y * y)]]) * np.array(n.get('scale', (1, 1, 1)))
    m[:3, 3] = n.get('translation', (0, 0, 0))
    return m


def quat(m):
    t = np.trace(m)
    if t > 0:
        s = 2 * np.sqrt(t + 1)
        q = ((m[2, 1] - m[1, 2]) / s, (m[0, 2] - m[2, 0]) / s, (m[1, 0] - m[0, 1]) / s, s / 4)
    else:
        i = int(np.argmax(np.diag(m)))
        j, k = (i + 1) % 3, (i + 2) % 3
        s = 2 * np.sqrt(max(1e-12, 1 + m[i, i] - m[j, j] - m[k, k]))
        q = [0, 0, 0, (m[k, j] - m[j, k]) / s]
        q[i], q[j], q[k] = s / 4, (m[j, i] + m[i, j]) / s, (m[k, i] + m[i, k]) / s
    q = np.array(q)
    return (q / np.linalg.norm(q)).tolist()


def rerig(src, dst, move=None, parent=None, add=None, point=None):
    """point: joints turned (the shortest way) so they look at a place."""
    move, parent, add = dict(move or {}), dict(parent or {}), dict(add or {})
    G = Glb(src)
    g, N = G.g, G.g['nodes']
    up = {c: i for i, n in enumerate(N) for c in n.get('children', [])}
    W = {}

    def world(i):
        if i not in W:
            W[i] = (world(up[i]) if i in up else np.eye(4)) @ local(N[i])
        return W[i]
    for i in range(len(N)):
        world(i)
    skin = g['skins'][0]
    idx = {N[j]['name']: j for j in skin['joints']}
    ib = np.linalg.inv(G.acc(skin['inverseBindMatrices']).reshape(-1, 4, 4).transpose(0, 2, 1).astype(float))
    bind = {j: m for j, m in zip(skin['joints'], ib)}                            # where each joint rests, as the skin sees it
    off = {j: W[j] @ np.linalg.inv(bind[j]) for j in bind}                       # (node pose against bind pose: the same for all, or nearly)
    for n, (p, at) in add.items():
        N.append({'name': n})
        i = len(N) - 1
        idx[n] = i
        skin['joints'].append(i)
        m = np.eye(4)
        bind[i], off[i] = m, off[idx[p]]
        N[idx[p]].setdefault('children', []).append(i)
        up[i] = idx[p]
        move[n] = at
    for n, p in parent.items():
        i = idx[n]
        o = N[up[i]]
        o['children'].remove(i)
        if not o['children']:
            del o['children']
        N[idx[p]].setdefault('children', []).append(i)
        up[i] = idx[p]
    for n, at in move.items():
        bind[idx[n]] = bind[idx[n]].copy()
        bind[idx[n]][:3, 3] = (T @ np.array([*at, 1.0]))[:3]
    for n, at in (point or {}).items():
        m = bind[idx[n]] = bind[idx[n]].copy()
        y = m[:3, 1] / np.linalg.norm(m[:3, 1])
        d = (T @ np.array([*at, 1.0]))[:3] - m[:3, 3]
        d /= np.linalg.norm(d)
        v, c = np.cross(y, d), y @ d
        k = np.array([[0, -v[2], v[1]], [v[2], 0, -v[0]], [-v[1], v[0], 0]])
        m[:3, :3] = (np.eye(3) + k + k @ k / (1 + c)) @ m[:3, :3]
    new = {i: (off[i] @ bind[i] if i in bind else W[i]) for i in range(len(N))}
    for i in bind:
        m = np.linalg.inv(new[up[i]]) @ new[i] if i in up else new[i]
        s = np.linalg.norm(m[:3, :3], axis=0)
        n = N[i]
        n.pop('matrix', None)
        n['translation'], n['rotation'] = m[:3, 3].tolist(), quat(m[:3, :3] / s)
        if np.abs(s - 1).max() > 1e-4:
            n['scale'] = s.tolist()
        else:
            n.pop('scale', None)
    B = bytearray(G.b)
    a = np.stack([np.linalg.inv(bind[j]).T for j in skin['joints']]).astype('<f4')
    g['accessors'].append({'bufferView': _pack(B, g, a.tobytes()), 'componentType': 5126, 'count': len(a), 'type': 'MAT4'})
    skin['inverseBindMatrices'] = len(g['accessors']) - 1
    while len(B) % 4:
        B.append(0)
    g['buffers'][0]['byteLength'] = len(B)
    j = json.dumps(g, separators=(',', ':')).encode()
    j += b' ' * (-len(j) % 4)
    open(dst, 'wb').write(struct.pack('<4sII', b'glTF', 2, 28 + len(j) + len(B)) + struct.pack('<I4s', len(j), b'JSON') + j + struct.pack('<I4s', len(B), b'BIN\0') + bytes(B))
