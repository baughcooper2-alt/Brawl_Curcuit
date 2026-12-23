"""Blender's side of a rig: the armature and a part's vertex groups."""
import numpy as np

from anatomy import NAME, bones


def armature():
    import bpy
    ad = bpy.data.armatures.new(NAME + 'Rig')
    o = bpy.data.objects.new(NAME + 'Rig', ad)
    bpy.context.collection.objects.link(o)
    bpy.context.view_layer.objects.active = o
    bpy.ops.object.mode_set(mode='EDIT')
    for n, par, h, t in bones():
        b = ad.edit_bones.new(n)
        b.head, b.tail = h, t
        b.use_connect = False
        if par:
            b.parent = ad.edit_bones[par]
    bpy.ops.object.mode_set(mode='OBJECT')
    ad.display_type = 'STICK'
    return o


def bind(o, W, arm):
    for i, (n, _, _, _) in enumerate(bones()):
        ids = np.nonzero(W[:, i] > 0)[0]
        if len(ids):
            g = o.vertex_groups.new(name=n)
            for v in ids:
                g.add([int(v)], float(W[v, i]), 'REPLACE')
    o.parent = arm
    m = o.modifiers.new('Armature', 'ARMATURE')
    m.object = arm
