"""Building a stage set the way the fighters are built: shapes (sculpted fields or hard machine parts), one painted atlas a group,
and a GLB written straight out in game units. Sculpt in hundreds of units (a deck 156 wide is 1.56), x right, y away from the camera, z up."""
import json
import os
import struct
import sys
import tempfile
import types

import bpy
import numpy as np

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path[:0] = [HERE, os.path.join(HERE, '../../fighters/kit')]
for m in ('paint', 'rig'):
    sys.modules.setdefault(m, types.ModuleType(m))
_a = types.ModuleType('anatomy')
_a.NAME = 'stage'
sys.modules.setdefault('anatomy', _a)
import finish  # noqa: E402
from build_tools import make  # noqa: E402
from forms import Hard  # noqa: E402,F401
from pelage import edges  # noqa: E402
from sdf import Field, Shape, fbm, frame, noise, norm, smax, smin, smooth  # noqa: E402,F401

K = lambda *c: np.array(c, float) / 255
A = lambda *a: np.array(a, float)
mix = lambda a, b, t: a + (b - a) * np.clip(np.asarray(t, float), 0, 1)[..., None]
S = 100.0


# --- Shapes ---------------------------------------------------------------------------------------------------------------------
def poly2(P):
    """Signed distance (near enough) to a convex outline, counter-clockwise."""
    P = np.asarray(P, float)
    d = np.roll(P, -1, 0) - P
    n = np.stack([d[:, 1], -d[:, 0]], 1) / np.linalg.norm(d, axis=1, keepdims=True)
    c = (n * P).sum(1)
    return lambda q: np.max([q[:, 0] * n[i, 0] + q[:, 1] * n[i, 1] - c[i] for i in range(len(P))], 0)


def prism(P, z0, z1, k=.006, scale=None, mid=(0, 0), axes=(0, 1, 2)):
    """An outline standing from z0 to z1, its edges softened by k. scale(z): how big the outline is at each height."""
    f, P = poly2(P), np.asarray(P, float)
    i, j, h = axes
    mid = np.asarray(mid, float)

    def fn(p):
        s = np.ones(len(p)) if scale is None else scale(p[:, h])
        q = (np.stack([p[:, i], p[:, j]], 1) - mid) / s[:, None] + mid
        return smax(f(q) * s, np.abs(p[:, h] - (z0 + z1) / 2) - (z1 - z0) / 2, k).astype(np.float32)
    big = 1 if scale is None else float(np.max(scale(np.linspace(z0, z1, 9))))
    lo, hi = np.zeros(3), np.zeros(3)
    a, b = mid + (P.min(0) - mid) * big, mid + (P.max(0) - mid) * big
    lo[[i, j, h]], hi[[i, j, h]] = (*a, z0), (*b, z1)
    return Shape(fn, lo, hi)


def octagon(x, y0, y1, c):
    return [(-x + c, y0), (x - c, y0), (x, y0 + c), (x, y1 - c), (x - c, y1), (-x + c, y1), (-x, y1 - c), (-x, y0 + c)]


def rod(a, b, r, r2=None):
    from sdf import cone
    return cone(np.asarray(a, float), np.asarray(b, float), r, r if r2 is None else r2)


def disc(c, r, h, k=.006, r2=None):
    """A round drum about z."""
    c = np.asarray(c, float)
    r2 = r if r2 is None else r2

    def fn(p):
        t = np.clip((p[:, 2] - c[2] + h) / (2 * h), 0, 1)
        return smax(np.hypot(p[:, 0] - c[0], p[:, 1] - c[1]) - (r + (r2 - r) * t), np.abs(p[:, 2] - c[2]) - h, k).astype(np.float32)
    m = max(r, r2)
    return Shape(fn, c - A(m, m, h), c + A(m, m, h))


# --- Paint ----------------------------------------------------------------------------------------------------------------------
def worn(p, n, base, out, inn, bright=None, seed=0, dirt=1.0):
    """Painted metal that has been fought on: broad soft patches, brush marks, paint gone from the edges, grime in the creases and
    running down from them. Returns colour, height, roughness."""
    base = np.broadcast_to(np.asarray(base, float), p.shape)
    bright = np.clip(base * .55 + K(150, 146, 140) * .62, 0, 1) if bright is None else np.broadcast_to(np.asarray(bright, float), p.shape)
    w = fbm(p * 14, 17 + seed, 3)
    f = fbm(p * 52, 27 + seed, 2)
    st = fbm(np.stack([(p[:, 0] + p[:, 1]) * 150, (p[:, 0] - p[:, 1]) * 150, p[:, 2] * 16 + p[:, 0] * 14], 1), 19 + seed, 2)
    c = base * (.80 + .34 * w + .10 * (f - .5) + .10 * (st - .5))[:, None]
    fine = smooth(.30, .46, base[:, 0] - base[:, 2])                            # brass and gold: kept cleaner, a brushed shine
    c = c * (1 + fine * (.16 * n[:, 2] + .10 * smooth(.3, 1, n[:, 2]) + .05))[:, None]
    c = mix(c, base * .72, (.30 - .15 * fine) * smooth(.56, .24, w) * dirt)
    c = mix(c, base * .38 + K(30, 20, 14) * .5, .78 * inn * dirt)
    run = smooth(.52, .80, noise(np.stack([(p[:, 0] + p[:, 1]) * 62, p[:, 1] * 9, p[:, 2] * 5], 1), 23 + seed)) * (np.abs(n[:, 2]) < .6)
    c = mix(c, base * .52 + K(40, 26, 16) * .3, (.42 - .30 * fine) * run * dirt)
    chip = smooth(.44, .60, .55 * f + .45 * fbm(p * 120, 31 + seed, 2))
    c = mix(c, np.clip(base * 1.22 + .06, 0, 1), .55 * out)
    c = mix(c, bright, .85 * out * chip)
    sc = smooth(.70, .78, fbm(np.stack([(p[:, 0] + p[:, 2]) * 160, (p[:, 0] - p[:, 2] + p[:, 1]) * 13, p[:, 1] * 30], 1), 41 + seed, 2))
    c = mix(c, bright, (.40 - .25 * fine) * sc * smooth(.42, .62, w))
    h = -.0009 * out * chip - .0006 * sc + .0005 * (st - .5)
    return np.clip(c, 0, 1), h, np.clip(.52 + .22 * (w - .5) - .10 * out * chip + .2 * inn, .2, .95)


def hard(metal=.25, seed=0):
    """Painter for machine parts (forms.Hard): attributes are colour and how much of an edge it is."""
    def f(p, n, a):
        c, h, r = worn(p, n, a[:, :3], a[:, 3] * .9, np.zeros(len(p)), seed=seed)
        return c, h, r, metal
    return f


def cast(fn, col, metal=.25, seed=0, e=.010, bright=None, dirt=1.0):
    """Painter for a sculpted piece fn: col is a colour, or a function of (p, n) giving one a point."""
    def f(p, n, a):
        out, inn = edges(fn, p, e)
        c, h, r = worn(p, n, col(p, n) if callable(col) else col, out, inn, bright, seed, dirt)
        return c, h, r, metal
    return f


# --- Building -------------------------------------------------------------------------------------------------------------------
class Set:
    def __init__(self, log=print):
        self.mats, self.meshes, self.log = [], {}, log

    def material(self, name, colour=None, maps=None, **k):
        """colour: a plain one; maps: base, normal, orm as image bytes (mime image/jpeg)."""
        self.mats.append(dict(name=name, colour=colour, maps=maps, **k))
        return len(self.mats) - 1

    def add(self, node, mat, v, n, uv, f):
        self.meshes.setdefault(node, []).append((mat, np.asarray(v, np.float32), np.asarray(n, np.float32), np.asarray(uv, np.float32), np.asarray(f, np.uint32)))

    def plain(self, node, mat, v, faces, uv=None):
        """Flat-shaded faces with no painting (lights, screens, cards); uv: one list a face."""
        V, N, U, F = [], [], [], []
        for i, q in enumerate(faces):
            P = np.array([v[k] for k in q], float)
            m = norm(np.cross(P[1] - P[0], P[2] - P[0]))
            b = len(V)
            V += list(P); N += [m] * len(P); U += list(uv[i]) if uv is not None else [(0, 0)] * len(P)
            F += [(b, b + k, b + k + 1) for k in range(1, len(P) - 1)]
        self.add(node, mat, V, N, U, F)

    def group(self, name, parts, size=2048, copies=None, voxel=.02, margin=.0012, q=90, scale=1.0, tint=None):
        """Paint parts into one atlas and add them. part: node, v, f, paint, and a (attributes), tris (0: as it is), texels.
        copies: where else the same thing stands, for the shade between them [(3x3, offset)...]."""
        objs, info = [], {}
        for i, p in enumerate(parts):
            o = make(f'{name}{i}', np.asarray(p['v'], float), [tuple(int(k) for k in q) for q in p['f']], p.get('tris', 0))
            if not p.get('smooth', bool(p.get('tris'))):
                o.data.polygons.foreach_set('use_smooth', [False] * len(o.data.polygons))
            o['painter'] = name
            info[o.name] = p
            objs.append(o)
            finish.unwrap(o)
            k = p.get('texels', 1.0)
            if k != 1:
                u = np.empty(len(o.data.loops) * 2)
                o.data.uv_layers[0].data.foreach_get('uv', u)
                o.data.uv_layers[0].data.foreach_set('uv', u * k)
        finish.pick(objs)
        bpy.ops.object.mode_set(mode='EDIT')
        bpy.ops.mesh.select_all(action='SELECT')
        bpy.ops.uv.select_all(action='SELECT')
        bpy.ops.uv.pack_islands(rotate=True, scale=True, margin_method='FRACTION', margin=margin, shape_method='AABB')
        bpy.ops.object.mode_set(mode='OBJECT')
        uvs, at, tag, out = [], [], [], []
        for i, o in enumerate(objs):
            me, p = o.data, info[o.name]
            me.calc_loop_triangles()
            L = np.array([t.loops[:] for t in me.loop_triangles])
            lv = np.empty(len(me.loops), int)
            me.loops.foreach_get('vertex_index', lv)
            uv = np.empty(len(lv) * 2)
            me.uv_layers[0].data.foreach_get('uv', uv)
            uv = uv.reshape(-1, 2)
            co = np.array([v.co[:] for v in me.vertices])
            cn = np.array([c.vector[:] for c in me.corner_normals])
            ex = np.asarray(p['a'], float) if p.get('a') is not None and not p.get('tris') else np.zeros((len(co), 4))
            uvs.append(uv[L])
            at.append(np.concatenate([co[lv], cn, ex[lv]], 1)[L])
            tag.append(np.full(len(L), i))
            out.append((p['node'], co[lv], cn, uv, L))
        uvs, at, tag = map(np.concatenate, (uvs, at, tag))
        finish.SIZE = size
        px, py, val, tg, _ = finish.rasterize(uvs, at, tag)
        P, N = val[:, :3], val[:, 3:6]
        N = N / np.maximum(1e-9, np.linalg.norm(N, axis=1, keepdims=True))
        ao = openness(P, N, voxel, copies)
        self.log(name, len(uvs), 'triangles', f'{len(np.unique(py * size + px)) / size ** 2:.0%} of the atlas')
        col, orm, hgt = np.zeros((len(px), 3)), np.zeros((len(px), 3)), np.zeros(len(px))
        for i, o in enumerate(objs):
            ids = np.nonzero(tg == i)[0]
            for s in range(0, len(ids), 400000):
                j = ids[s:s + 400000]
                c, h, r, m = info[o.name]['paint'](P[j], N[j], val[j, 6:])
                sh = .30 + .70 * smooth(.05, .95, ao[j])
                c = np.clip(c * np.stack([sh ** .86, sh, sh ** 1.02], 1) * (.90 + .13 * N[j, 2:3]), 0, 1)
                col[j] = c if tint is None else np.clip(tint(P[j], N[j], c), 0, 1)
                orm[j] = np.stack([.45 + .55 * ao[j], np.broadcast_to(r, len(j)), np.broadcast_to(m, len(j))], 1)
                hgt[j] = h
        mask = np.zeros((size, size), bool)
        mask[py, px] = True
        C, B, Q, H = np.zeros((size, size, 3), np.float32), np.zeros((size, size, 3), np.float32), np.zeros((size, size, 3), np.float32), np.zeros((size, size), np.float32)
        C[py, px], B[py, px], Q[py, px], H[py, px] = col, orm, P, hgt
        M = np.zeros((size, size, 3), np.float32)
        M[..., 2] = 1
        for ax, ch in ((1, 0), (0, 1)):
            dh, dl = np.zeros((size, size), np.float32), np.zeros((size, size), np.float32)
            for s in (1, -1):
                n2 = np.roll(Q, -s, ax)
                ok = mask & np.roll(mask, -s, ax)
                ln = np.linalg.norm(n2 - Q, axis=2)
                ok &= (ln < .05) & (ln > 1e-6)
                dh += np.where(ok, (np.roll(H, -s, ax) - H) * s, 0)
                dl += np.where(ok, ln, 0)
            M[..., ch] = np.clip(-dh / np.maximum(dl, 1e-6), -.9, .9)
        M /= np.linalg.norm(M, axis=2, keepdims=True)
        maps = []
        for im, w in ((C, q), (M * .5 + .5, 92), (B, 88)):
            maps.append(jpeg(finish.spread(im, mask, 10)[::-1], w))
        mat = self.material(name, maps=maps)
        for node, v, n, uv, L in out:
            self.add(node, mat, v, n, uv, L)
        for o in objs:
            bpy.data.objects.remove(o)
        return mat

    def write(self, path):
        """glTF: x to the camera's left (the game mirrors it back), y up, z away; everything in game units."""
        turn = lambda v: np.stack([-v[:, 0], v[:, 2], v[:, 1]], 1)
        bl, views, acc, images, textures, mats = bytearray(), [], [], [], [], []

        def blob(b, target=None):
            while len(bl) % 4:
                bl.append(0)
            views.append({'buffer': 0, 'byteOffset': len(bl), 'byteLength': len(b), **({'target': target} if target else {})})
            bl.extend(b)
            return len(views) - 1

        def tex(b):
            images.append({'bufferView': blob(b), 'mimeType': 'image/png' if b[:4] == b'\x89PNG' else 'image/jpeg'})
            textures.append({'source': len(images) - 1, 'sampler': 0})
            return {'index': len(textures) - 1}
        for m in self.mats:
            e = {'name': m['name'], 'doubleSided': True, 'pbrMetallicRoughness': {'baseColorFactor': [*(m['colour'] if m['colour'] is not None else (1, 1, 1)), m.get('alpha', 1)], 'metallicFactor': 0, 'roughnessFactor': .8}}
            if m['maps']:
                b = m['maps']
                e['pbrMetallicRoughness']['baseColorTexture'] = tex(b[0])
                if len(b) > 1:
                    e['normalTexture'] = tex(b[1])
                    t = tex(b[2])
                    e['pbrMetallicRoughness'].update(metallicRoughnessTexture=t, metallicFactor=1, roughnessFactor=1)
                    e['occlusionTexture'] = t
            if m.get('cut'):
                e['alphaMode'], e['alphaCutoff'] = 'MASK', .5
            mats.append(e)
        nodes, meshes, tris = [], [], 0
        for name, prims in self.meshes.items():
            ps = []
            for mat in sorted({p[0] for p in prims}):
                q = [p for p in prims if p[0] == mat]
                off = np.cumsum([0] + [len(p[1]) for p in q])
                v, n, uv = (np.concatenate([p[i] for p in q]) for i in (1, 2, 3))
                f = np.concatenate([p[4] + o for p, o in zip(q, off)]).astype(np.uint32)
                tris += len(f)
                key = np.round(np.concatenate([v * 2e4, n * 200, uv * 3e4], 1)).astype(np.int64)                   # shared corners once
                _, first, inv = np.unique(key, axis=0, return_index=True, return_inverse=True)
                v, n, uv, f = (turn(v[first]) * S).astype('<f4'), turn(n[first]).astype('<f4'), uv[first].astype('<f4') * [1, -1] + [0, 1], inv.ravel()[f]
                at = {}
                for k, x, t in (('POSITION', v, 'VEC3'), ('NORMAL', n, 'VEC3'), ('TEXCOORD_0', uv.astype('<f4'), 'VEC2')):
                    acc.append({'bufferView': blob(x.tobytes(), 34962), 'componentType': 5126, 'count': len(x), 'type': t,
                                **({'min': x.min(0).tolist(), 'max': x.max(0).tolist()} if k == 'POSITION' else {})})
                    at[k] = len(acc) - 1
                acc.append({'bufferView': blob(f.astype('<u4').tobytes(), 34963), 'componentType': 5125, 'count': f.size, 'type': 'SCALAR'})
                ps.append({'attributes': at, 'indices': len(acc) - 1, 'material': mat})
            meshes.append({'name': name, 'primitives': ps})
            nodes.append({'name': name, 'mesh': len(meshes) - 1})
        while len(bl) % 4:
            bl.append(0)
        j = {'asset': {'version': '2.0', 'generator': 'Brawl Circuit stagekit'}, 'scene': 0, 'scenes': [{'nodes': list(range(len(nodes)))}], 'nodes': nodes, 'meshes': meshes, 'materials': mats,
             'textures': textures, 'images': images, 'samplers': [{'magFilter': 9729, 'minFilter': 9987, 'wrapS': 10497, 'wrapT': 10497}], 'accessors': acc, 'bufferViews': views, 'buffers': [{'byteLength': len(bl)}]}
        t = json.dumps(j, separators=(',', ':')).encode()
        t += b' ' * (-len(t) % 4)
        with open(path, 'wb') as f:
            f.write(struct.pack('<III', 0x46546C67, 2, 28 + len(t) + len(bl)) + struct.pack('<II', len(t), 0x4E4F534A) + t + struct.pack('<II', len(bl), 0x004E4942) + bytes(bl))
        self.log('wrote', path, tris, 'triangles', len(bl) // 1024, 'KB', len(nodes), 'nodes')


def jpeg(a, q=90):
    """An (h, w, 3) picture, top row first, as JPEG bytes."""
    h, w = a.shape[:2]
    im = bpy.data.images.new('_out', w, h, alpha=False, is_data=True)
    px = np.ones((h, w, 4), np.float32)
    px[..., :3] = np.clip(a[::-1], 0, 1)
    im.pixels.foreach_set(px.ravel())
    p = os.path.join(tempfile.gettempdir(), f'_stage{os.getpid()}.jpg')
    im.file_format = 'JPEG'
    im.save(filepath=p, quality=q)
    bpy.data.images.remove(im)
    with open(p, 'rb') as f:
        b = f.read()
    os.remove(p)
    return b


def png_save(a, path):
    """An (h, w, 4) picture, top row first, to a PNG file, its colours as they are."""
    im = bpy.data.images.new('_out', a.shape[1], a.shape[0], alpha=True, is_data=True)
    im.alpha_mode = 'CHANNEL_PACKED'
    im.pixels.foreach_set(np.clip(a[::-1], 0, 1).astype(np.float32).ravel())
    im.file_format = 'PNG'
    im.save(filepath=path)
    bpy.data.images.remove(im)


def load(path):
    """A picture file as (h, w, 4), top row first."""
    im = bpy.data.images.load(path)
    im.colorspace_settings.name = 'Non-Color'
    im.alpha_mode = 'CHANNEL_PACKED'
    a = np.empty(im.size[0] * im.size[1] * 4, np.float32)
    im.pixels.foreach_get(a)
    a = a.reshape(im.size[1], im.size[0], 4)[::-1].copy()
    bpy.data.images.remove(im)
    return a


def openness(P, N, h, copies=None):
    """0 in a crease .. 1 in the open, a value a point: how full the space just off the surface is, near and further out."""
    Q = [P] + [P @ np.asarray(R).T + np.asarray(o) for R, o in (copies or [])]
    lo, hi = P.min(0) - 10 * h, P.max(0) + 10 * h
    n = np.ceil((hi - lo) / h).astype(int) + 1
    g = np.zeros(n, np.float32)
    for q in Q:
        i = np.floor((q - lo) / h).astype(int)
        i = i[((i >= 0) & (i < n)).all(1)]
        g[i[:, 0], i[:, 1], i[:, 2]] = 1

    def blur(x, r):
        for ax in range(3):
            c = np.cumsum(np.concatenate([np.zeros_like(np.take(x, [0], ax)), x], ax), ax, dtype=np.float64)
            m = x.shape[ax]
            a, b = np.clip(np.arange(m) - r, 0, m), np.clip(np.arange(m) + r + 1, 0, m)
            x = ((np.take(c, b, ax) - np.take(c, a, ax)) / (2 * r + 1)).astype(np.float32)
        return x
    ao = np.zeros(len(P))
    for r, w, full in ((1, .32, .34), (3, .38, .20), (6, .30, .12)):
        b = blur(g, r)
        q = (P + N * h * (r + 1.3) - lo) / h - .5
        i = np.clip(np.floor(q).astype(int), 0, n - 2)
        t = np.clip(q - i, 0, 1)
        s = 0
        for a in (0, 1):
            for c in (0, 1):
                for d in (0, 1):
                    s = s + (t[:, 0] if a else 1 - t[:, 0]) * (t[:, 1] if c else 1 - t[:, 1]) * (t[:, 2] if d else 1 - t[:, 2]) * b[i[:, 0] + a, i[:, 1] + c, i[:, 2] + d]
        ao += w * np.clip(s / full, 0, 1)
    return 1 - np.clip(ao, 0, 1)
