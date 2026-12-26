"""Meshes from the sculpt: joined up, voxel steps smoothed off, thinned to a triangle count (as build.py does it)."""
import bpy
import numpy as np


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
    o = bpy.data.objects.new(name, me)
    bpy.context.collection.objects.link(o)
    import bmesh
    bm = bmesh.new()
    bm.from_mesh(me)
    if tris:
        bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    bm.to_mesh(me)
    bm.free()
    if tris:
        m = o.modifiers.new('s', 'SMOOTH')      # take the voxel steps off
        m.factor, m.iterations = 0.5, 2
        bpy.context.view_layer.objects.active = o
        bpy.ops.object.modifier_apply(modifier='s')
        decimate(o, tris)
    me = o.data
    me.polygons.foreach_set('use_smooth', [True] * len(me.polygons))
    return o
