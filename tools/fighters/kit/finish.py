"""Unwrap every part into one atlas, paint it (paint.py), light it with baked occlusion, and skin it to the rig (rig.py)."""
import os

import bpy
import numpy as np
from mathutils import Vector
from mathutils.bvhtree import BVHTree

import paint
from anatomy import NAME
import rig

SIZE = int(os.environ.get('TEXTURE', 2048))          # (TEXTURE=1024: a quick look)
GLOW = ('glow', 'beam')


def pick(objs, active=None):
    bpy.ops.object.select_all(action='DESELECT')
    for o in objs:
        o.select_set(True)
    bpy.context.view_layer.objects.active = active or objs[0]


def unwrap(o):
    """Smart-projected islands; the body's head apart from the rest, so it can have more of the picture."""
    me = o.data
    me.uv_layers.new(name='UVMap')
    n = len(me.polygons)
    c = np.empty(n * 3)
    me.polygons.foreach_get('center', c)
    c = c.reshape(-1, 3)
    groups = [np.ones(n, bool)]
    if o.name == 'body':
        hd = (c[:, 2] > 0.728) & (np.abs(c[:, 0]) < 0.2)
        groups = [g for g in (hd, ~hd) if g.any()]
    split = getattr(paint, 'SPLIT', {}).get(o['painter'])            # (fingers and the like: a number for each face; those with different numbers never share an island, so none lies over another)
    if split:
        k = split(c)
        groups = [k == i for i in np.unique(k)]
    scale = np.zeros(n)
    pick([o])
    for g in groups:
        me.polygons.foreach_set('select', g)
        me.update()
        bpy.context.tool_settings.mesh_select_mode = (False, False, True)
        bpy.ops.object.mode_set(mode='EDIT')
        bpy.ops.uv.smart_project(angle_limit=np.radians(getattr(paint, 'ANGLE', 62)), island_margin=0.0, area_weight=0.4, scale_to_bounds=False)
        bpy.ops.object.mode_set(mode='OBJECT')
        big = {**{'eyes': 2.6, 'lens': 2.0, 'patch': 2.2, 'brows': 1.5, 'lids': 1.3, 'goggles': 1.3, 'buckle': 1.3}, **getattr(paint, 'SHARE', {})}.get(o['painter'], 1.0)
        scale[g] = 1.55 if o.name == 'body' and g is groups[0] else big
    # true size, times the part's share
    me.calc_loop_triangles()
    uv = np.empty(len(me.loops) * 2)
    me.uv_layers[0].data.foreach_get('uv', uv)
    uv = uv.reshape(-1, 2)
    ls = np.array([p.loop_start for p in me.polygons])
    lt = np.array([p.loop_total for p in me.polygons])
    poly = np.repeat(np.arange(n), lt)
    ar = np.array([p.area for p in me.polygons])
    x, y = uv[:, 0], uv[:, 1]
    nx = np.arange(len(uv)) + 1
    nx[ls + lt - 1] = ls
    a2 = np.abs(np.bincount(poly, x * y[nx] - x[nx] * y, n)) / 2
    for g in groups:
        k = np.sqrt(ar[g].sum() / max(1e-12, a2[g].sum()))
        uv[g[poly]] *= (k * scale[g][0])
    me.uv_layers[0].data.foreach_set('uv', uv.ravel())


def occlusion(objs, rays=48, reach=0.16):
    """How much sky each vertex sees, 0..1 (every part in the way counts, except the light)."""
    vs, fs, n = [], [], 0
    off = getattr(paint, 'LIFTS_OFF', ())            # (painters whose parts come away: what they sit on must not keep their shadow)
    for o in objs:
        if o['painter'] in off:
            continue
        vs += [v.co for v in o.data.vertices]
        fs += [[i + n for i in p.vertices] for p in o.data.polygons]
        n += len(o.data.vertices)
    t = BVHTree.FromPolygons(vs, fs)
    k = np.arange(rays) + 0.5
    ph, th = np.arccos(1 - k / rays), np.pi * (1 + 5 ** 0.5) * k
    hemi = [Vector((np.cos(a) * np.sin(p), np.sin(a) * np.sin(p), np.cos(p))) for a, p in zip(th, ph)]
    out = {}
    for o in objs:
        r = np.empty(len(o.data.vertices))
        for i, v in enumerate(o.data.vertices):
            q = Vector((0, 0, 1)).rotation_difference(v.normal)
            s = v.co + v.normal * 0.0015
            hit = 0.0
            for d in hemi:
                h = t.ray_cast(s, q @ d, reach)
                if h[3] is not None:
                    hit += (1 - h[3] / reach) * d.z
            r[i] = 1 - hit / (rays * 0.5)
        out[o.name] = np.clip(r, 0, 1)
    return out


def ridges(o, sharp=20, step=None):
    """A finder of the distance to a part's nearest hard outer edge (where paint chips and catches the light), or None."""
    step = step or getattr(paint, 'EDGE_STEP', 0.002)             # (finer: no beads along a worn edge)
    import bmesh
    from mathutils.kdtree import KDTree
    bm = bmesh.new()
    bm.from_mesh(o.data)
    pts = []
    for e in bm.edges:
        if len(e.link_faces) == 2 and e.calc_face_angle_signed(0) > np.radians(sharp):
            a, b = e.verts[0].co, e.verts[1].co
            n = max(1, int((b - a).length / step))
            pts += [a.lerp(b, (i + 0.5) / n) for i in range(n)]
    bm.free()
    if not pts:
        return None
    t = KDTree(len(pts))
    for i, p in enumerate(pts):
        t.insert(p, i)
    t.balance()
    return t


def rasterize(uvs, attrs, tag):
    """Triangles (T, 3, 2) in 0..1 with corner attributes (T, 3, K) -> texel list. A sliver that falls between the texels' middles takes the
    one it lies on, if that is free: left bare, it would wear whatever its neighbour in the picture bleeds into it."""
    P = uvs * SIZE - 0.5
    px, py, vals, tags, tri, bare = [], [], [], [], [], []
    for i in range(len(P)):
        a, b, c = P[i]
        x0, y0 = np.floor(P[i].min(0)).astype(int)
        x1, y1 = np.ceil(P[i].max(0)).astype(int)
        gx, gy = np.meshgrid(np.arange(x0, x1 + 1), np.arange(y0, y1 + 1))
        gx, gy = gx.ravel(), gy.ravel()
        det = (b[0] - a[0]) * (c[1] - a[1]) - (c[0] - a[0]) * (b[1] - a[1])
        if abs(det) < 1e-9:
            bare.append(i)
            continue
        w1 = ((gx - a[0]) * (c[1] - a[1]) - (c[0] - a[0]) * (gy - a[1])) / det
        w2 = ((b[0] - a[0]) * (gy - a[1]) - (gx - a[0]) * (b[1] - a[1])) / det
        w = np.stack([1 - w1 - w2, w1, w2], 1)
        s = w.min(1) > -0.02
        if not s.any():
            bare.append(i)
            continue
        px.append(gx[s])
        py.append(gy[s])
        vals.append(w[s] @ attrs[i])
        tags.append(np.full(s.sum(), tag[i]))
        tri.append(np.full(s.sum(), i))
    f = np.concatenate
    px, py = np.clip(f(px), 0, SIZE - 1), np.clip(f(py), 0, SIZE - 1)
    bare = np.array(bare, int)
    x, y = np.clip(np.rint(P[bare].mean(1)).astype(int), 0, SIZE - 1).T
    _, one = np.unique(y * SIZE + x, return_index=True)
    one = one[~np.isin((y * SIZE + x)[one], py * SIZE + px)]
    bare = bare[one]
    return np.r_[px, x[one]], np.r_[py, y[one]], np.r_[f(vals), attrs[bare].mean(1)], np.r_[f(tags), tag[bare]], np.r_[f(tri), bare]


def spread(img, mask, steps=10):
    """Bleed the islands' edges outward, so mipmaps don't pull in the background."""
    img, mask = img.copy(), mask.copy()
    for _ in range(steps):
        acc, cnt = np.zeros_like(img), np.zeros(mask.shape, np.float32)
        for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1)):
            m = np.roll(mask, (dy, dx), (0, 1))
            acc += np.roll(img, (dy, dx), (0, 1)) * m[..., None]
            cnt += m
        new = ~mask & (cnt > 0)
        img[new] = acc[new] / cnt[new][:, None]
        mask |= new
    img[~mask] = img[mask].mean(0)
    return img


def save(img, name, folder, data, alpha=None):
    im = bpy.data.images.new(name, SIZE, SIZE, alpha=alpha is not None, is_data=data)
    if data:
        im.colorspace_settings.name = 'Non-Color'
    im.pixels.foreach_set(np.concatenate([img, np.ones((SIZE, SIZE, 1)) if alpha is None else alpha], 2).astype(np.float32).ravel())
    im.alpha_mode = 'CHANNEL_PACKED'
    im.filepath_raw = os.path.join(folder, name + '.png')
    im.file_format = 'PNG'
    im.save()
    im.pack()
    return im


def join(objs, name):
    pick(objs)
    bpy.ops.object.join()
    bpy.context.object.name = bpy.context.object.data.name = name
    m = bpy.context.object.modifiers.new('t', 'TRIANGULATE')   # (its tangents need triangles)
    bpy.ops.object.modifier_move_to_index(modifier='t', index=0)
    bpy.ops.object.modifier_apply(modifier='t')
    for k in ('painter', 'weights'):
        if k in bpy.context.object:
            del bpy.context.object[k]


def run(objs, folder, log, name=NAME, skin=True):
    """The whole finish. A thing he holds has its own name and no skin; a painter may hand back a fifth value, the light it gives off.
    paint.SEE_THROUGH: painter -> how solid each place is (0..1); a mesh with such a part gets a see-through material."""
    solid = [o for o in objs if o['painter'] not in GLOW]
    glow = [o for o in objs if o['painter'] in GLOW]
    for o in solid:
        unwrap(o)
    pick(solid)
    bpy.ops.object.mode_set(mode='EDIT')
    bpy.ops.mesh.select_all(action='SELECT')
    bpy.ops.uv.select_all(action='SELECT')
    bpy.ops.uv.pack_islands(rotate=True, scale=True, margin_method='FRACTION', margin=getattr(paint, 'MARGIN', 0.0018), shape_method=getattr(paint, 'PACK', 'CONVEX'))
    bpy.ops.object.mode_set(mode='OBJECT')
    log('unwrapped')
    ao = occlusion(solid)
    log('occlusion')

    uvs, at, tag, kinds, whose = [], [], [], [], []
    edged = getattr(paint, 'EDGED', ())                 # (painters that also want how far each point is from a hard edge)
    for o in solid:
        me = o.data
        me.calc_loop_triangles()
        L = np.array([t.loops[:] for t in me.loop_triangles])
        Vv = np.array([t.vertices[:] for t in me.loop_triangles])
        uv = np.empty(len(me.loops) * 2)
        me.uv_layers[0].data.foreach_get('uv', uv)
        co = np.array([v.co[:] for v in me.vertices])
        no = np.array([v.normal[:] for v in me.vertices])
        if o['painter'] not in kinds:
            kinds.append(o['painter'])
        uvs.append(uv.reshape(-1, 2)[L])
        at.append(np.concatenate([co, no, ao[o.name][:, None]], 1)[Vv])
        tag.append(np.full(len(L), kinds.index(o['painter'])))
        whose.append(np.full(len(L), solid.index(o)))
    uvs, at, tag, whose = map(np.concatenate, (uvs, at, tag, whose))
    px, py, val, tg, tri = rasterize(uvs, at, tag)
    first = np.full(SIZE * SIZE, -1)
    first[(py * SIZE + px)[::-1]] = np.arange(len(px))[::-1]
    clash = np.linalg.norm(val[first[py * SIZE + px], :3] - val[:, :3], axis=1) > 0.008
    log('overlapping texels:', int(clash.sum()))
    log('texels', len(px), f'{len(np.unique(py * SIZE + px)) / SIZE ** 2:.0%} of the atlas used')
    col, orm, hgt, lum = np.zeros((len(px), 3)), np.zeros((len(px), 3)), np.zeros(len(px)), None
    clear = {k: v for k, v in getattr(paint, 'SEE_THROUGH', {}).items() if k in kinds}
    see = np.ones((len(px), 1)) if clear else None
    for i, k in enumerate(kinds):
        ids = np.nonzero(tg == i)[0]
        if k in edged:
            near = np.full(len(ids), 1.0)
            for w in np.unique(whose[tri[ids]]):
                find = ridges(solid[w])
                if find:
                    q = np.nonzero(whose[tri[ids]] == w)[0]
                    near[q] = [find.find(x)[2] for x in val[ids[q], :3].tolist()]
        for s in range(0, len(ids), 400000):
            j = ids[s:s + 400000]
            p, n = val[j, :3], val[j, 3:6]
            more = (near[s:s + 400000],) if k in edged else ()
            c, h, r, m, *own = paint.PAINT[k](p, n / np.maximum(1e-9, np.linalg.norm(n, axis=1, keepdims=True)), *more)
            if own:
                lum = np.zeros((len(px), 3)) if lum is None else lum
                lum[j] = own[0]
            if k in clear:
                see[j, 0] = clear[k](p)
            a = val[j, 6]
            shade = 0.50 + 0.50 * paint.smooth(0.25, 0.95, a)                    # soft painted shadow in the creases
            if k in ('eyes', 'lens'):
                shade = 0.8 + 0.2 * shade
            lift = getattr(paint, 'BRIGHT', {}).get(k, 0)                       # (what keeps its light even in the creases: a share, or a function of the place)
            lift = lift(p) if callable(lift) else lift
            shade, a = shade + (1 - shade) * lift, a + (1 - a) * lift
            top = 1 + 0.05 * n[:, 2]
            tint = np.stack([shade ** 0.88, shade ** 1.0, shade ** 1.02], 1)     # (warm in the shade)
            col[j] = np.clip(c * tint * top[:, None], 0, 1)
            orm[j] = np.stack([0.55 + 0.45 * a, r, m], 1)
            hgt[j] = h
        log('painted', k)
    grid = lambda a, ch: np.zeros((SIZE, SIZE, ch), np.float32) if ch else None
    mask = np.zeros((SIZE, SIZE), bool)
    mask[py, px] = True
    A_, B_, H, Q = grid(0, 3), grid(0, 3), np.zeros((SIZE, SIZE)), grid(0, 3)
    A_[py, px], B_[py, px], H[py, px], Q[py, px] = col, orm, hgt, val[:, :3]
    # normal map: the height's slope between neighbouring texels of the same surface
    N = np.zeros((SIZE, SIZE, 3), np.float32)
    N[..., 2] = 1
    for ax, ch in ((1, 0), (0, 1)):
        dh, dl = np.zeros((SIZE, SIZE)), np.zeros((SIZE, SIZE))
        for s in (1, -1):
            n2 = np.roll(Q, -s, ax)
            ok = mask & np.roll(mask, -s, ax)
            ln = np.linalg.norm(n2 - Q, axis=2)
            ok &= (ln < 0.004) & (ln > 1e-6)
            dh += np.where(ok, (np.roll(H, -s, ax) - H) * s, 0)
            dl += np.where(ok, ln, 0)
        N[..., ch] = np.clip(-dh / np.maximum(dl, 1e-6), -0.9, 0.9)
    N /= np.linalg.norm(N, axis=2, keepdims=True)
    if clear:
        S_ = grid(0, 1)
        S_[py, px] = see
    ims = [save(spread(A_, mask), name.lower() + '_basecolor', folder, False, spread(S_, mask) if clear else None), save(spread(N * 0.5 + 0.5, mask), name.lower() + '_normal', folder, True), save(spread(B_, mask), name.lower() + '_orm', folder, True)]
    if lum is not None:
        E_ = grid(0, 3)
        E_[py, px] = lum
        ims.append(save(spread(E_, mask), name.lower() + '_glow', folder, False))
    log('textures')

    mat = bpy.data.materials.new(name + '_Body')
    mat.use_nodes = True
    nt = mat.node_tree
    bs = nt.nodes['Principled BSDF']
    tx = []
    for im in ims:
        t = nt.nodes.new('ShaderNodeTexImage')
        t.image = im
        tx.append(t)
    nt.links.new(tx[0].outputs[0], bs.inputs['Base Color'])
    if clear:
        nt.links.new(tx[0].outputs[1], bs.inputs['Alpha'])
        mat.surface_render_method = 'BLENDED'
        mat.use_backface_culling = False
    nm = nt.nodes.new('ShaderNodeNormalMap')
    nt.links.new(tx[1].outputs[0], nm.inputs['Color'])
    nt.links.new(nm.outputs[0], bs.inputs['Normal'])
    sp = nt.nodes.new('ShaderNodeSeparateColor')
    nt.links.new(tx[2].outputs[0], sp.inputs[0])
    nt.links.new(sp.outputs[1], bs.inputs['Roughness'])
    nt.links.new(sp.outputs[2], bs.inputs['Metallic'])
    if lum is not None:
        nt.links.new(tx[3].outputs[0], bs.inputs['Emission Color'])
        bs.inputs['Emission Strength'].default_value = 1

    if not skin:
        for o in solid:
            o.data.materials.append(mat)
        return join(solid, name)

    def light(name, rgb, alpha, power):
        m = bpy.data.materials.new(name)
        m.use_nodes = True
        b = m.node_tree.nodes['Principled BSDF']
        b.inputs['Base Color'].default_value = (*rgb, 1)
        b.inputs['Alpha'].default_value = alpha
        b.inputs['Emission Color'].default_value = (*rgb, 1)
        b.inputs['Emission Strength'].default_value = power
        b.inputs['Roughness'].default_value = 1
        m.surface_render_method = 'BLENDED'
        m.use_backface_culling = False
        return m
    # (the game adds up the beam's cones, 18 surfaces deep at the goggles, each at 0.8 of this colour: Mats.GlowParts)
    lg, bm = (light(*m) for m in paint.LIGHTS)          # (what its 'glow' and 'beam' parts are lit with)
    arm = bpy.data.objects.get(NAME + 'Rig') or rig.armature()
    for o in objs:
        o.data.materials.append(mat if o in solid else lg if o['painter'] == 'glow' else bm)
        p = np.array([v.co[:] for v in o.data.vertices])
        rig.bind(o, rig.weights(p, o['weights']), arm)
    log('skinned')
    for grp, n in ((solid, name), (glow, name + '_Glow')):
        if grp:
            join(grp, n)
    log('joined')
