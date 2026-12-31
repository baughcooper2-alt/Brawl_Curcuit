"""A fighter, from nothing: sculpt, unwrap, paint, rig, skin.

    cd tools/fighters/<fighter>; blender -b --python ../kit/build.py -- <out.blend> [--draft] [--prop <module>]

--draft: flat colours, no unwrap or paint. --prop: a thing he holds instead (the module's NAME, TEXTURE and parts()), unskinned; its .glb is saved beside
the blend.
"""
import importlib
import os
import sys
import time

import bpy
import numpy as np

sys.path[:0] = [os.getcwd(), os.path.dirname(os.path.abspath(__file__))]      # (run it in the fighter's own folder)
import rig  # noqa: E402
import sculpt  # noqa: E402

args = sys.argv[sys.argv.index('--') + 1:]
DRAFT = '--draft' in args
PROP = importlib.import_module(args[args.index('--prop') + 1]) if '--prop' in args else None
t0 = time.time()
log = lambda *a: print(f'[build {time.time() - t0:5.0f}s]', *a, flush=True)


def decimate(o, tris):
    o.data.calc_loop_triangles()
    n = len(o.data.loop_triangles)
    if n > tris:
        m = o.modifiers.new('d', 'DECIMATE')
        m.ratio = tris / n
        m.use_collapse_triangulate = True
        bpy.context.view_layer.objects.active = o
        bpy.ops.object.modifier_apply(modifier='d')


def make(name, v, f, tris):
    me = bpy.data.meshes.new(name)
    me.from_pydata(np.asarray(v).tolist(), [], f)
    me.validate()
    hide = rig.hidden(name, np.asarray(v))
    if hide is not None and hide.any():      # skin under the clothes: gone, so it can't poke through
        import bmesh
        bm = bmesh.new()
        bm.from_mesh(me)
        bm.verts.ensure_lookup_table()
        bmesh.ops.delete(bm, geom=[bm.verts[i] for i in np.nonzero(hide)[0]], context='VERTS')
        bm.to_mesh(me)
        bm.free()
    o = bpy.data.objects.new(name, me)
    bpy.context.collection.objects.link(o)
    import bmesh
    bm = bmesh.new()
    bm.from_mesh(me)
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    bm.to_mesh(me)
    bm.free()
    if tris:
        m = o.modifiers.new('s', 'SMOOTH')      # take the voxel steps off
        m.factor, m.iterations = 0.5, 2
        bpy.context.view_layer.objects.active = o
        bpy.ops.object.modifier_apply(modifier='s')
        decimate(o, tris)
    elif name.removesuffix('.l').removesuffix('.r') in getattr(sculpt, 'LEAN', {}):      # a hard part, drawn finer than the game needs it
        decimate(o, sculpt.LEAN[name.removesuffix('.l').removesuffix('.r')])
    me = o.data
    me.polygons.foreach_set('use_smooth', [True] * len(me.polygons))
    if not tris and getattr(sculpt, 'CRISP', False):      # hard parts: flat faces, all the turning on their bevels
        m = o.modifiers.new('w', 'WEIGHTED_NORMAL')
        m.mode, m.weight, m.keep_sharp = 'FACE_AREA', 100, False
        bpy.context.view_layer.objects.active = o
        bpy.ops.object.modifier_apply(modifier='w')
    return o


bpy.ops.wm.read_factory_settings(use_empty=True)


def made(parts):
    out = []
    for name, painter, v, f, tris, w in parts:
        o = make(name, v, f, tris)
        o['painter'], o['weights'] = painter, w
        if painter in getattr(rig, 'SHARP', {}):      # (blades and the like keep their edges)
            o.data.set_sharp_from_angle(angle=np.radians(rig.SHARP[painter]))
        out.append(o)
        o.data.calc_loop_triangles()
        log(name, len(o.data.loop_triangles))
    return out


PIECES = () if PROP else getattr(sculpt, 'PIECES', (('Extra', sculpt.EXTRA_TEXTURE, sculpt.extra),) if hasattr(sculpt, 'extra') else ())      # (name, texture, parts)
objs = made((PROP or sculpt).parts())
log('total', sum(len(o.data.loop_triangles) for o in objs))

if DRAFT:
    from paint import FLAT
    for o in objs + [o for _, _, more in PIECES for o in made(more())]:
        m = bpy.data.materials.new(o.name)
        c = FLAT[o['painter']]
        m.diffuse_color = (*c, 1)
        m.use_nodes = True
        b = m.node_tree.nodes['Principled BSDF']
        b.inputs['Base Color'].default_value = (*c, 1)
        b.inputs['Roughness'].default_value = 0.6
        o.data.materials.append(m)
else:
    import finish
    folder = os.path.dirname(os.path.abspath(args[0]))
    if PROP:
        finish.SIZE, finish.paint.PACK = PROP.TEXTURE, 'AABB'      # (tight packing takes minutes over a rope's many facets)
        finish.run(objs, folder, log, PROP.NAME, False)
        bpy.ops.export_scene.gltf(filepath=os.path.join(folder, PROP.NAME.lower() + '.glb'), export_format='GLB', export_yup=True, export_apply=True, export_tangents=False, export_animations=False)
    else:
        finish.run(objs, folder, log)
        for tag, size, more in PIECES:                                # what only comes out now and then, comes off, or is see-through: a mesh and a texture of its own, on the same bones
            finish.SIZE = size
            finish.run(made(more()), folder, log, sculpt.NAME + '_' + tag)
bpy.ops.wm.save_as_mainfile(filepath=os.path.abspath(args[0]))
log('saved')
