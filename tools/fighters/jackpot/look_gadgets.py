"""See the gadgets at true size in rows: blender -b --python look_gadgets.py -- <jackpot.blend> <out.png>"""
import sys, os
import bpy
import numpy as np
from mathutils import Matrix, Vector
sys.path.insert(0, os.getcwd())
from anatomy import GADGETS, SMALL, den
a = sys.argv[sys.argv.index('--') + 1:]
bpy.ops.wm.open_mainfile(filepath=a[0])
arm = next(o for o in bpy.data.objects if o.type == 'ARMATURE')
up = Matrix.Rotation(np.radians(90), 4, 'X')
for b in arm.pose.bones:
    if b.name in GADGETS:
        i = GADGETS.index(b.name)
        at = Vector(((i % 8 - 3.5) * 0.62, 0, 2.6 - (i // 8) * 0.85))
        lie = Matrix.Rotation(np.radians(55), 4, 'X') if b.name in ('wheel', 'bigchip') else up
        rot = lie if b.name not in ('fist', 'knuckles', 'bag', 'brolly', 'canopy', 'lid') else Matrix.Rotation(np.radians(-35), 4, 'Z') @ up
        M = Matrix.Translation(at) @ rot @ Matrix.Scale(1 / SMALL, 4) @ Matrix.Translation(-Vector(den(b.name)))
        b.matrix = M @ b.bone.matrix_local
        bpy.context.view_layer.update()
sc = bpy.context.scene
sc.render.engine = 'BLENDER_EEVEE'
sc.view_settings.view_transform = 'Standard'
w = sc.world = bpy.data.worlds.new('w'); w.use_nodes = True
w.node_tree.nodes['Background'].inputs[0].default_value = (.35, .35, .42, 1)
for rot, e in (((0.9, 0.15, -0.6), 2.6), ((1.2, 0, 2.4), 1.6)):
    l = bpy.data.lights.new('l', 'SUN'); l.energy = e
    o = bpy.data.objects.new('l', l); o.rotation_euler = rot; sc.collection.objects.link(o)
cam = bpy.data.objects.new('c', bpy.data.cameras.new('c')); cam.data.type = 'ORTHO'; cam.data.ortho_scale = 5.2
cam.location = (0, -6, 2.0); cam.rotation_euler = (np.radians(90), 0, 0)
sc.collection.objects.link(cam); sc.camera = cam
sc.render.resolution_x, sc.render.resolution_y = 1800, 960
sc.render.filepath = os.path.abspath(a[1])
bpy.ops.render.render(write_still=True)
