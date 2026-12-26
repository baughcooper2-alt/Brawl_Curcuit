"""What leaves Briggs's hands, and the mine his ultimate ends in, as GLBs in models/props, painted with the same brushes as he is:
    blender -b --python props.py -- [name ...]
x is the way a thing faces, y up, z towards the viewer's left, in metres at his size. The boulder is 1 across the middle (radius 1)."""
import os
import sys
import types

import bpy
import numpy as np

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path[:0] = [HERE, os.path.join(HERE, '../kit')]
sys.modules['rig'] = types.SimpleNamespace(armature=lambda: None, bind=lambda *a: None, weights=lambda *a: None)      # (nothing to hang these on)
import finish  # noqa: E402
import paint  # noqa: E402
from gadgets import A, TAU, cart, cut_solid, planes, rock, tnt  # noqa: E402
from paint import C, FIRE, F, STUFF, Z, fbm, lamp, mix, smooth  # noqa: E402
from solid import Hard  # noqa: E402

OUT = os.path.join(HERE, '../../../BrawlCircuit/Assets/StreamingAssets/models/props')
at_size = lambda fn, k: lambda p, n: fn(p * k, n)


def vein(p, n):
    """Rock with ore glowing in its cracks."""
    c, h, r, m = STUFF['rock_plain'](p * 0.30, n)
    q = p + 0.35 * (np.stack([fbm(p * 1.7 + i * 9.1, 300 + i, 3) for i in range(3)], 1) - 0.5)
    d = np.abs(fbm(q * 1.05, 311, 2) - 0.5)
    k = smooth(0.016, 0.0, d) * (fbm(p * 1.3, 317, 2) > 0.47)
    on = k > 0.05
    return lamp(np.where(on[:, None], FIRE(k), c), h, r, m, on)


def boulder():
    h = Hard()
    v, f = cut_solid(*planes(91, 34, (1, 1, 1), 0.16), 0.07)
    h.put(v, f)
    return [('vein', h)]


def loaded(k=1.75):
    """The big one: rocks to the rim, and dynamite sticking out of them."""
    parts = cart()
    load, r = Hard(), np.random.default_rng(8)
    for i in range(16):
        rock(load, 200 + i, (r.uniform(-0.13, 0.13), r.uniform(-0.29, 0.29), 0.375 + r.uniform(-0.02, 0.07)), r.uniform(0.075, 0.12), n=16, bevel=0.06)
    out = {n: h for n, h in parts}
    out['rock_plain'] = load
    for i, (x, y, a) in enumerate(((0.05, -0.16, 0.5), (-0.07, 0.05, -0.4), (0.04, 0.20, 0.2))):
        for n, h in tnt(1.35):
            v = np.concatenate(h.v)
            c, s = np.cos(a), np.sin(a)
            v = np.stack([v[:, 1], v[:, 2], v[:, 0]], 1)                       # (on end)
            v = v @ np.array([[1, 0, 0], [0, c, s], [0, -s, c]]) + A(x, y, 0.50)
            out.setdefault(n, Hard()).put(v, h.f)
    for h in out.values():
        h.v = [np.concatenate(h.v) * k]
    return list(out.items())


# --- the mine ---------------------------------------------------------------------------------------------------------------------------
def tunnel(length=4.0, half=1.75, high=2.5):
    """A stretch of shaft along x: hacked rock on both sides and overhead (the side towards the camera left open), a rubble floor. Fits
    onto itself end to end."""
    r = np.random.default_rng(5)
    h, fl = Hard(), Hard()
    nx, na = 16, 15
    X = np.linspace(0, length, nx + 1)
    ang = np.linspace(-0.05, 0.62, na + 1) * np.pi
    bump = r.uniform(-0.18, 0.18, (nx, na + 1))
    bump = np.concatenate([bump, bump[:1]])
    P = np.array([[(x + (0 if i in (0, nx) else 0.10 * np.sin(7 * i + 3 * j)), np.cos(a) * (half + bump[i, j]), max(-0.1, np.sin(a) * (high + bump[i, j]))) for j, a in enumerate(ang)] for i, x in enumerate(X)])
    # flat facets: every triangle its own corners
    for i in range(nx):
        for j in range(na):
            a, b, c, d = P[i, j], P[i + 1, j], P[i + 1, j + 1], P[i, j + 1]
            for t in ((a, d, c), (a, c, b)) if (i + j) % 2 else ((a, d, b), (d, c, b)):
                h.put(np.array(t), [[0, 2, 1]])                                 # (seen from inside)
    ny = 10
    Y = np.linspace(-half * 1.7, half, ny + 1)
    zz = r.uniform(-0.03, 0.03, (nx, ny + 1))
    zz = np.concatenate([zz, zz[:1]])
    for i in range(nx):
        for j in range(ny):
            q = [A(X[a], Y[b], zz[a, b]) for a, b in ((i, j), (i + 1, j), (i + 1, j + 1), (i, j + 1))]
            fl.put(np.array(q), [[0, 1, 2], [0, 2, 3]])
    ore = Hard()
    for k in range(7):
        a = r.uniform(0.12, 0.62) * np.pi
        rock(ore, 400 + k, (r.uniform(0.4, length - 0.4), np.cos(a) * half * 1.02, np.sin(a) * high * 1.0), r.uniform(0.14, 0.30), n=16, bevel=0.05)
    return [('wall', h), ('floor', fl), ('vein_big', ore)]


def track(length=4.0, gauge=0.19):
    st, w = Hard(), Hard()
    for s in (1, -1):
        st.bevel_box((length / 2, s * gauge, 0.055), (length / 2, 0.016, 0.016), None, 0.004)
        st.bevel_box((length / 2, s * gauge, 0.034), (length / 2, 0.030, 0.006), None, 0.002)
    for i in range(10):
        a = 0.05 * np.sin(i * 5.1)
        w.bevel_box((length * (i + 0.5) / 10, 0.01 * np.sin(i * 3), 0.012), (0.055, 0.36, 0.018), np.array([[np.cos(a), -np.sin(a), 0], [np.sin(a), np.cos(a), 0], [0, 0, 1]]), 0.005)
    return [('steel', st), ('timber', w)]


def pillar(high=1.95):
    """One of the props that hold the roof up (its middle on the floor), a lantern hung off it."""
    w, ir, lm = Hard(), Hard(), Hard()
    w.bevel_box((0, 0, high / 2), (0.085, 0.085, high / 2), None, 0.012)
    ir.bevel_box((0, 0, 0.30), (0.095, 0.095, 0.035), None, 0.006)
    ir.bevel_box((0, 0, high - 0.24), (0.095, 0.095, 0.035), None, 0.006)
    ir.bevel_box((0, -0.15, high - 0.42), (0.012, 0.075, 0.012), None, 0.003)
    lm.tube([(0, -0.10), (0.050, -0.09), (0.062, -0.02), (0.050, 0.05), (0, 0.06)], (0, -0.21, high - 0.56), None, 12)
    ir.tube([(0.066, 0.05), (0.066, 0.065), (0.02, 0.10), (0, 0.10)], (0, -0.21, high - 0.56), None, 12)
    return [('timber', w), ('iron_big', ir), ('lantern', lm)]


def beam(half=1.35):
    w = Hard()
    w.bevel_box((0, 0, 0.10), (0.095, half, 0.10), None, 0.012)
    for s in (1, -1):
        a = 0.8 * s
        w.bevel_box((0, s * (half - 0.42), -0.18), (0.055, 0.055, 0.40), np.array([[1, 0, 0], [0, np.cos(a), -np.sin(a)], [0, np.sin(a), np.cos(a)]]), 0.008)
    return [('timber', w)]


def mountain():
    """Far too much dynamite."""
    out, r = {}, np.random.default_rng(3)
    crates = Hard()
    k = 0
    for ring, (rad, z, n) in enumerate(((1.15, 0.13, 13), (0.88, 0.40, 10), (0.60, 0.67, 7), (0.34, 0.94, 4), (0.0, 1.20, 1))):
        for i in range(n):
            a = TAU * (i + 0.4 * ring) / n
            c = A(np.cos(a) * rad, np.sin(a) * rad, z)
            k += 1
            t = a + r.uniform(-0.4, 0.4)
            R = np.array([[np.cos(t), -np.sin(t), 0], [np.sin(t), np.cos(t), 0], [0, 0, 1]])
            if k % 3 == 0:
                crates.bevel_box(c, (0.17, 0.17, 0.14), R, 0.012)
                continue
            for n_, h in tnt(2.1):
                out.setdefault(n_, Hard()).put(np.concatenate(h.v) @ (R @ np.array([[1, 0, 0], [0, 1, 0], [0, 0, 1.0]])).T + c, h.f)
    out['timber'] = crates
    return list(out.items())


def rocky(p, n):
    c, h, r, m = STUFF['rock_plain'](p * 0.36, n)
    k = smooth(0.0, 2.6, p[:, 2])[:, None]
    return c * (0.62 + 0.38 * k) * A(1.02, 0.94, 0.98), h, r, m


def ground(p, n):
    c, h, r, m = STUFF['rock_plain'](p * 0.9 + 3, n)
    return mix(c * A(0.60, 0.33, 0.24), C(44, 26, 22), 0.35 * smooth(0.45, 0.7, fbm(p * 2.2, 330, 3))), h, r, m


STUFF.update(vein=vein, vein_big=at_size(vein, 2.6), wall=rocky, floor=ground, timber=at_size(STUFF['wood'], 0.32), iron_big=at_size(STUFF['iron'], 0.5), lantern=lambda p, n: lamp(FIRE(0.45 + 0.5 * n[:, 2]), Z(p), F(p, 0.1), Z(p), np.ones(len(p), bool)))
ALL = dict(briggs_boulder=(boulder, 1024, 1), briggs_cart=(cart, 1024, 0), briggs_tnt=(tnt, 512, 2), briggs_bigcart=(loaded, 1024, 0), briggs_tunnel=(tunnel, 1024, 2), briggs_track=(track, 512, 2), briggs_pillar=(pillar, 512, 2), briggs_beam=(beam, 512, 2),
           briggs_tntpile=(mountain, 1024, 2))


def write(name):
    make, size, kind = ALL[name]
    bpy.ops.wm.read_factory_settings(use_empty=True)
    finish.SIZE = size
    objs = []
    for i, (painter, h) in enumerate(make()):
        v = np.concatenate(h.v)
        if name == 'briggs_cart' and painter == 'lamp':
            pass
        paint.PAINT['p_' + painter] = STUFF[painter]
        paint.SHARE['p_' + painter] = 1.0
        me = bpy.data.meshes.new(f'{painter}_{i}')
        me.from_pydata(v.tolist(), [], h.f)
        me.validate()
        o = bpy.data.objects.new(me.name, me)
        bpy.context.collection.objects.link(o)
        if painter not in ('wall', 'floor'):
            import bmesh
            bm = bmesh.new()
            bm.from_mesh(me)
            bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
            bm.to_mesh(me)
            bm.free()
        me.polygons.foreach_set('use_smooth', [True] * len(me.polygons))
        me.set_sharp_from_angle(angle=np.radians(28))
        o['painter'], o['weights'] = 'p_' + painter, None
        objs.append(o)
    work = os.path.join(os.environ.get('TEMP', '/tmp'), 'briggs_props')
    os.makedirs(work, exist_ok=True)
    finish.occlusion.__defaults__ = (24, 0.16)
    finish.run(objs, work, lambda *a: None)
    o = bpy.context.view_layer.objects.active
    n = np.empty(len(o.data.vertices) * 3)
    o.data.vertices.foreach_get('co', n)
    n = n.reshape(-1, 3)
    if kind == 0:                                                                 # (his things face -y; a shot faces x)
        n = np.stack([-n[:, 1], n[:, 0], n[:, 2]], 1)
    o.data.vertices.foreach_set('co', n.ravel())
    o.data.update()
    for m in o.data.materials:                                                    # (lit like him: colour, bumps, how it shines)
        m.name = 'briggs'
    o.name = o.data.name = name
    bpy.ops.object.select_all(action='DESELECT')
    o.select_set(True)
    p = os.path.join(OUT, name + '.glb')
    bpy.ops.export_scene.gltf(filepath=p, use_selection=True, export_format='GLB', export_yup=True, export_image_format='JPEG', export_jpeg_quality=88, export_animations=False, export_tangents=False)
    o.data.calc_loop_triangles()
    print('[prop]', name, len(o.data.loop_triangles), 'triangles', os.path.getsize(p) // 1024, 'KB', np.round(n.min(0), 2), np.round(n.max(0), 2), flush=True)


if __name__ == '__main__':
    for q in (sys.argv[sys.argv.index('--') + 1:] if '--' in sys.argv else []) or ALL:
        write(q)
