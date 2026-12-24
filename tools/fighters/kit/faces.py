"""See a fighter's face make its expressions (no game needed): the finished GLB skinned here, pictured in Blender.

    python faces.py <file.glb> <out.png> [name:views[:key=value,...] ...]      views: f(ront) q(uarter) s(ide)
    keys: jaw, lidu, lidd (degrees), look, lookup (degrees), and any shape of face.py's (0..1)"""
import io
import json
import os
import subprocess
import sys
import tempfile

import numpy as np

sys.dont_write_bytecode = True
HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, HERE)
BLENDER = 'C:/Program Files/Blender Foundation/Blender 5.2/blender.exe'
SET = ['rest:fqs', 'shout:fqs:jaw=30,browDown=.6,lipUp=.5,lipDown=.4,cheek=.4', 'pain:fqs:jaw=24,browSad=.7,frown=.6,lidu=70,lidd=40,cheek=.8,lipUp=.5', 'shock:fqs:jaw=20,browUp=1,iris=1,narrow=.6,lidu=-12',
       'blink:fqs:lidu=75,lidd=18', 'grit:fqs:browDown=1,lipUp=.9,lipDown=.9,lidu=18,lidd=22,cheek=.7', 'smile:fqs:smile=1,cheek=.5,browCock=.8,look=15', 'dazed:fqs:jaw=12,browSad=.8,frown=.5,lidu=42,look=-12,lookup=10']


def rot(deg):
    a = np.radians(deg)
    return np.array([[1, 0, 0, 0], [0, np.cos(a), -np.sin(a), 0], [0, np.sin(a), np.cos(a), 0], [0, 0, 0, 1]])


def roty(deg):
    a = np.radians(deg)
    return np.array([[np.cos(a), 0, np.sin(a), 0], [0, 1, 0, 0], [-np.sin(a), 0, np.cos(a), 0], [0, 0, 0, 1]])


def pose(G, keys):
    """The body's meshes with its face made up so, the rest of him at rest: [(points, normals, uv, triangles, material)]"""
    from graft import TYPE
    g = G.g
    out = []
    nodes, par = g['nodes'], {c: i for i, x in enumerate(g['nodes']) for c in x.get('children', [])}
    from face import _trs
    for node in g['nodes']:
        if 'mesh' not in node or 'skin' not in node:
            continue
        sk = g['skins'][node['skin']]
        ib = G.acc(sk['inverseBindMatrices']).reshape(-1, 4, 4).transpose(0, 2, 1).astype(float)
        rest = {j: np.linalg.inv(m) for j, m in zip(sk['joints'], ib)}
        now = {}
        def world(j):
            if j in now:
                return now[j]
            n = nodes[j]['name']
            loc = np.linalg.inv(rest[par[j]]) @ rest[j] if par.get(j) in rest else None
            M = world(par[j]) @ loc if loc is not None else rest[j]
            k, _, s = n.partition('.')
            t = None
            if n == 'jaw':
                t = rot(keys.get('jaw', 0))
            elif k == 'lidu':
                t = rot(keys.get('lidu', 0))
            elif k == 'lidd':
                t = rot(-keys.get('lidd', 0))
            elif k == 'ball':
                t = roty(keys.get('look', 0)) @ rot(-keys.get('lookup', 0))
            if t is not None:                                       # (about the model's sideways axis, as it lies in this joint)
                R = rest[j][:3, :3]
                R = R / np.linalg.norm(R, axis=0)
                if k in ('lidu', 'lidd'):
                    T = t                                             # its own x is the line through the eye's corners
                else:
                    T = np.eye(4); T[:3, :3] = R.T @ t[:3, :3] @ R
                M = M @ T
            now[j] = M
            return M
        S = np.stack([world(j) @ m for j, m in zip(sk['joints'], ib)])
        mesh = g['meshes'][node['mesh']]
        names = mesh.get('extras', {}).get('targetNames', [])
        for pr in mesh['primitives']:
            a = pr['attributes']
            p, n = G.acc(a['POSITION']).astype(float).copy(), G.acc(a['NORMAL']).astype(float).copy()
            for nm, tg in zip(names, pr.get('targets', [])):
                if not keys.get(nm):
                    continue
                for key, arr in (('POSITION', p), ('NORMAL', n)):
                    sp = g['accessors'][tg[key]]['sparse']
                    f = lambda x, t, c: np.frombuffer(G.b, t, sp['count'] * c, g['bufferViews'][x['bufferView']]['byteOffset'])
                    arr[f(sp['indices'], '<u4', 1)] += keys[nm] * f(sp['values'], '<f4', 3).reshape(-1, 3)
            J, W = G.acc(a['JOINTS_0']).astype(int), G.acc(a['WEIGHTS_0']).astype(float)
            M = np.einsum('vk,vkij->vij', W, S[J])
            p = np.einsum('vij,vj->vi', M[:, :3, :3], p) + M[:, :3, 3]
            n = np.einsum('vij,vj->vi', M[:, :3, :3], n)
            z = lambda v: np.stack([v[:, 0], -v[:, 2], v[:, 1]], 1)
            uv = G.acc(a['TEXCOORD_0']).astype(float) if 'TEXCOORD_0' in a else np.zeros((len(p), 2))
            out.append((z(p), z(n) / np.maximum(1e-9, np.linalg.norm(n, axis=1, keepdims=True)), np.stack([uv[:, 0], 1 - uv[:, 1]], 1), G.acc(pr['indices']).reshape(-1, 3), pr['material']))
    return out


def main():
    from graft import Glb
    G = Glb(sys.argv[1])
    out = os.path.abspath(sys.argv[2])
    shots = sys.argv[3:] or SET
    tmp = tempfile.mkdtemp()
    g = G.g
    pics = {}
    for i, m in enumerate(g['materials']):
        t = m.get('pbrMetallicRoughness', {}).get('baseColorTexture')
        if t:
            im = g['images'][g['textures'][t['index']]['source']]
            v = g['bufferViews'][im['bufferView']]
            pics[i] = os.path.join(tmp, f'{i}.png')
            open(pics[i], 'wb').write(G.b[v['byteOffset']:v['byteOffset'] + v['byteLength']])
    h = G.joints()['head'][:3, 3]
    jobs = []
    for i, s in enumerate(shots):
        nm, views, *rest = s.split(':')
        keys = {k: float(v) for k, v in (x.split('=') for x in rest[0].split(','))} if rest else {}
        parts = pose(G, keys)
        f = {}
        for j, (p, n, uv, F, m) in enumerate(parts):
            f.update({f'p{j}': p, f'n{j}': n, f'u{j}': uv, f'f{j}': F, f'm{j}': m})
        np.savez(os.path.join(tmp, f's{i}.npz'), k=len(parts), **f)
        jobs.append((nm, views))
    json.dump(dict(pics=pics, jobs=jobs, head=[h[0], -h[2], h[1]], zoom=float(os.environ.get('ZOOM', 1)), up=float(os.environ.get('UP', 0))), open(os.path.join(tmp, 'job.json'), 'w'))
    n = max(1, min(3, len(jobs)))
    ps = [subprocess.Popen([BLENDER, '-b', '--python', os.path.join(HERE, 'faces_blender.py'), '--', tmp, str(i), str(n)], stdout=subprocess.PIPE, stderr=subprocess.STDOUT) for i in range(n)]
    for p in ps:
        t = p.communicate()[0].decode(errors='replace')
        if 'Error' in t:
            print(t[-1500:])
    from PIL import Image, ImageDraw
    Z = 330
    c = max(len(v) for _, v in jobs)
    two = 2 if len(jobs) > 4 else 1
    rows = -(-len(jobs) // two)
    W = Image.new('RGB', (c * Z * two, rows * Z))
    for i, (nm, views) in enumerate(jobs):
        for k, v in enumerate(views):
            im = Image.open(os.path.join(tmp, f'{i}{v}.png')).convert('RGB').resize((Z, Z), Image.LANCZOS)
            if k == 0:
                ImageDraw.Draw(im).text((8, 6), nm, fill=(255, 255, 255))
            W.paste(im, ((i % two) * c * Z + k * Z, i // two * Z))
    W.save(out, quality=92)


if __name__ == '__main__':
    main()
