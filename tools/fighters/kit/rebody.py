"""A new body for a fighter that already moves: sculpt, unwrap, paint, skin to the skeleton in its old GLB, and graft it in.

    cd tools/fighters/<fighter>; blender -b --python ../kit/rebody.py -- <old.glb> <new.glb> [--draft]

sculpt.parts() gives dicts: name, painter, v, f, tris (0: as it is), and either skin (points -> weights over the rig's joints) or
w (weights, one row a vertex), attr (a painter's own numbers, one row a vertex), glow. The old GLB's skeleton, rest pose and clips
are kept (graft.py); its skinned meshes are replaced. --draft: 1024 textures, quick occlusion."""
import os
import sys
import time

import bpy
import numpy as np

sys.path[:0] = [os.getcwd(), os.path.dirname(os.path.abspath(__file__))]
sys.dont_write_bytecode = True
args = sys.argv[sys.argv.index('--') + 1:]
DRAFT = '--draft' in args
import finish  # noqa: E402
import paint  # noqa: E402
import sculpt  # noqa: E402
from anatomy import RIG  # noqa: E402
from graft import graft  # noqa: E402
from build_tools import make  # noqa: E402

t0 = time.time()
log = lambda *a: print(f'[rebody {time.time() - t0:5.0f}s]', *a, flush=True)
finish.SIZE = SIZE = 1024 if DRAFT else getattr(paint, 'SIZE', 2048)

bpy.ops.wm.read_factory_settings(use_empty=True)
objs, info, hairs = [], {}, []
for p in sculpt.parts():
    if p.get('tiles'):                                             # (hair: it wears the pictures of the part it names)
        hairs.append(p)
        continue
    o = make(p['name'], p['v'], p['f'], p['tris'])
    o['painter'] = p['painter']
    objs.append(o)
    info[o.name] = p
    o.data.calc_loop_triangles()
    log(p['name'], len(o.data.loop_triangles))
log('total', sum(len(o.data.loop_triangles) for o in objs))
for o in objs:
    finish.unwrap(o)
    k = info[o.name].get('texels', 1.0)
    if k != 1:
        uv = np.empty(len(o.data.loops) * 2); o.data.uv_layers[0].data.foreach_get('uv', uv); o.data.uv_layers[0].data.foreach_set('uv', uv * k)
finish.pick(objs)
bpy.ops.object.mode_set(mode='EDIT')
bpy.ops.mesh.select_all(action='SELECT')
bpy.ops.uv.select_all(action='SELECT')
bpy.ops.uv.pack_islands(rotate=True, scale=True, margin_method='FRACTION', margin=0.0012, shape_method='AABB')
bpy.ops.object.mode_set(mode='OBJECT')
log('unwrapped')
ao = finish.occlusion(objs, 12 if DRAFT else 32, sculpt.REACH if hasattr(sculpt, 'REACH') else 0.12)
log('occlusion')

uvs, at, tag, kinds, out = [], [], [], [], []
base = 0
for o in objs:
    me, p = o.data, info[o.name]
    me.calc_loop_triangles()
    L = np.array([t.loops[:] for t in me.loop_triangles])
    Vv = np.array([t.vertices[:] for t in me.loop_triangles])
    uv = np.empty(len(me.loops) * 2)
    me.uv_layers[0].data.foreach_get('uv', uv)
    uv = uv.reshape(-1, 2)
    co = np.array([v.co[:] for v in me.vertices])
    no = np.array([v.normal[:] for v in me.vertices])
    cn = np.array([c.vector[:] for c in me.corner_normals])
    ex = p.get('attr')
    ex = np.zeros((len(co), 4)) if ex is None else np.asarray(ex, float)
    W = p['w'] if p.get('w') is not None else p['skin'](co)
    if o['painter'] not in kinds:
        kinds.append(o['painter'])
    uvs.append(uv[L])
    shade = np.maximum(ao[o.name], p.get('open', 0.0))             # (open: a hand sculpted shut isn't dark inside when it opens)
    at.append(np.concatenate([co, no, shade[:, None], ex], 1)[Vv])
    tag.append(np.full(len(L), kinds.index(o['painter'])))
    lv = np.empty(len(me.loops), int)
    me.loops.foreach_get('vertex_index', lv)
    out.append((co[lv], cn, uv, np.asarray(W)[lv], L + base))
    base += len(lv)
    info[o.name]['uv'] = (uv, ex[lv])
for p in hairs:
    uv, e = info[p['tiles']]['uv']                                # each picture's place in the atlas: along, across -> uv
    a, got = np.asarray(p['attr'], float), np.zeros((len(p['v']), 2))
    k, ke = np.round(a[:, 2]).astype(int), np.round(e[:, 2]).astype(int)
    for i in np.unique(k):
        s = ke == i
        M = np.linalg.lstsq(np.concatenate([e[s][:, :2], np.ones((s.sum(), 1))], 1), uv[s], rcond=None)[0]
        got[k == i] = np.concatenate([a[k == i][:, :2], np.ones(((k == i).sum(), 1))], 1) @ M
    fs = np.array([t for q in p['f'] for t in ([q] if len(q) == 3 else [(q[0], q[1], q[2]), (q[0], q[2], q[3])])])
    out.append((np.asarray(p['v'], float), np.asarray(p['n'], float), got, np.asarray(p['w']), fs + base))
    base += len(p['v'])
    log(p['name'], len(fs), 'of hair')
uvs, at, tag = map(np.concatenate, (uvs, at, tag))
px, py, val, tg, tri = finish.rasterize(uvs, at, tag)
o = np.argsort(at[:, :, 6].max(1)[tri], kind='stable')              # where the map folds over itself, what is seen is painted last, over what is hidden
px, py, val, tg, tri = px[o], py[o], val[o], tg[o], tri[o]
log('texels', f'{len(np.unique(py * SIZE + px)) / SIZE ** 2:.0%} of the atlas used')
col, orm, hgt = np.zeros((len(px), 3)), np.zeros((len(px), 3)), np.zeros(len(px))
for i, k in enumerate(kinds):
    ids = np.nonzero(tg == i)[0]
    for s in range(0, len(ids), 400000):
        j = ids[s:s + 400000]
        n = val[j, 3:6]
        c, h, r, m = paint.PAINT[k](val[j, :3], n / np.maximum(1e-9, np.linalg.norm(n, axis=1, keepdims=True)), val[j, 7:])
        a = val[j, 6]
        shade = 0.46 + 0.54 * paint.smooth(0.20, 0.95, a)            # soft painted shadow in the creases, warm
        if k in getattr(paint, 'CLEAN', ()):
            shade = 0.75 + 0.25 * shade
        tint = np.stack([shade ** 0.84, shade, shade ** 1.04], 1)
        col[j] = np.clip(c * tint * (1 + 0.05 * n[:, 2:3]), 0, 1)
        orm[j] = np.stack([0.5 + 0.5 * a, np.broadcast_to(r, a.shape), np.broadcast_to(m, a.shape)], 1)
        hgt[j] = h
    log('painted', k)
mask = np.zeros((SIZE, SIZE), bool)
mask[py, px] = True
A_, B_, Q, H = (np.zeros((SIZE, SIZE, 3), np.float32) for _ in range(4))
H = H[..., 0]
A_[py, px], B_[py, px], H[py, px], Q[py, px] = col, orm, hgt, val[:, :3]
N = np.zeros((SIZE, SIZE, 3), np.float32)
N[..., 2] = 1
for ax, ch in ((1, 0), (0, 1)):                                    # the height's slope between neighbouring texels
    dh, dl = np.zeros((SIZE, SIZE)), np.zeros((SIZE, SIZE))
    for s in (1, -1):
        n2 = np.roll(Q, -s, ax)
        ok = mask & np.roll(mask, -s, ax)
        ln = np.linalg.norm(n2 - Q, axis=2)
        ok &= (ln < 0.008) & (ln > 1e-6)
        dh += np.where(ok, (np.roll(H, -s, ax) - H) * s, 0)
        dl += np.where(ok, ln, 0)
    N[..., ch] = np.clip(-dh / np.maximum(dl, 1e-6), -0.9, 0.9)
N /= np.linalg.norm(N, axis=2, keepdims=True)
folder = os.path.dirname(os.path.abspath(args[1]))
name = RIG['name'].lower()
for im, s, d in ((A_, '_basecolor', False), (N * 0.5 + 0.5, '_normal', True), (B_, '_orm', True)):
    finish.save(finish.spread(im, mask), name + s, folder, d)
log('textures')
bare = {o.name: p for o in objs for p in [info[o.name]] if p.get('bake_only')}
P, NN, UV, W, F = (np.concatenate(x) for x in zip(*out))
if bare:                                                           # (the hair's flat pictures aren't part of him)
    F = F[P[F[:, 0], 0] < 4]
graft(args[0], args[1], RIG['name'], P * RIG['scale'], NN, UV, W, F, [open(os.path.join(folder, name + s + '.png'), 'rb').read() for s in ('_basecolor', '_normal', '_orm')],
      keep=RIG.get('keep', ()))
log('grafted')
