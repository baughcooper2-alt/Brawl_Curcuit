"""Frames of clips from a GLB, side by side: blender -b --python sheet.py -- <glb> <out.png> <clip:view[,clip:view]> [frames] [size]
Views: s side (facing right), f front, q three-quarter, b behind, h the head close up. A dark line marks the floor."""
import os
import sys
import tempfile

import bpy
import numpy as np
from mathutils import Vector

sys.path[:0] = [os.getcwd(), os.path.dirname(os.path.abspath(__file__))]      # (run it in the fighter's own folder)
from acts import CLIP_OF  # noqa: E402

a = sys.argv[sys.argv.index('--') + 1:]
N, S = int(a[3]) if len(a) > 3 else 8, int(a[4]) if len(a) > 4 else 300
bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.context.scene.render.fps = 60
bpy.ops.import_scene.gltf(filepath=a[0])
sc = bpy.context.scene
arm = next(o for o in bpy.data.objects if o.type == 'ARMATURE')
sc.render.engine = 'BLENDER_EEVEE'
sc.eevee.taa_render_samples = 8
sc.view_settings.view_transform = 'Standard'
w = bpy.data.worlds.new('w')
sc.world = w
w.use_nodes = True
w.node_tree.nodes['Background'].inputs[0].default_value = (0.50, 0.47, 0.53, 1)
for rot, e in (((0.9, 0.15, 0.7), 2.6), ((1.2, 0, -2.4), 1.4)):
    l = bpy.data.lights.new('l', 'SUN')
    l.energy, l.angle = e, 0.2
    o = bpy.data.objects.new('l', l)
    o.rotation_euler = rot
    sc.collection.objects.link(o)
bpy.ops.mesh.primitive_cube_add(size=1, location=(0, 0, -0.05))
fl = bpy.context.object
fl.scale = (1.6, 2.6, 0.1)
m = bpy.data.materials.new('floor')
m.use_nodes = True
m.node_tree.nodes['Principled BSDF'].inputs['Base Color'].default_value = (0.10, 0.10, 0.13, 1)
fl.data.materials.append(m)
cam = bpy.data.objects.new('c', bpy.data.cameras.new('c'))
cam.data.type = 'ORTHO'
sc.collection.objects.link(cam)
sc.camera = cam
VIEWS = {'r': (-1, 0, 0.05), 's': (1, 0, 0.03), 'f': (0, -1, 0.10), 'q': (0.75, -0.8, 0.28), 'b': (0.1, 1, 0.25), 'h': (0.6, -1, 0.05)}
sc.render.resolution_x = sc.render.resolution_y = S
d = tempfile.mkdtemp()
for g, group in enumerate(a[2].split('/')):      # (a / between clips starts another sheet: out.png, out1.png, out2.png ...)
    rows = []
    for spec in group.split(','):
        clip, v = spec.split(':')
        act = bpy.data.actions[clip]
        arm.animation_data.action = act
        if act.slots:
            arm.animation_data.action_slot = act.slots[0]
        end = act.frame_range[1]
        dr = Vector(VIEWS[v]).normalized()
        cam.rotation_euler = (-dr).to_track_quat('-Z', 'Y').to_euler()
        cam.data.ortho_scale = float(os.environ.get('SHEET_WIDE', 1.25)) if v != 'h' else 0.6
        row = []
        hit = next((i for n, i in CLIP_OF.values() if n == clip), None)
        for i in range(N):
            # (a move: into the blow, the blow, out of it; anything else: evenly)
            fr = end * i / N if hit is None else np.interp(i / (N - 1), [0, 0.375, 1], [0, 1, 2])
            if hit is not None:
                fr = end * (fr * hit if fr <= 1 else hit + (fr - 1) * (1 - hit) * 0.92)
            sc.frame_set(int(fr), subframe=fr % 1)
            at = Vector((0, -0.05, 0.50)) if v != 'h' else arm.matrix_world @ arm.pose.bones['head'].head
            cam.location = at + dr * 4
            sc.render.filepath = os.path.join(d, 'x.png')
            bpy.ops.render.render(write_still=True)
            im = bpy.data.images.load(sc.render.filepath, check_existing=False)
            row.append(np.array(im.pixels[:], np.float32).reshape(S, S, 4))
            bpy.data.images.remove(im)
        rows.append(np.concatenate(row, 1))
    r = np.concatenate(rows[::-1], 0)
    im = bpy.data.images.new('sheet', r.shape[1], r.shape[0])
    im.pixels.foreach_set(r.ravel())
    im.filepath_raw, im.file_format = a[1].replace('.png', f'{g or ""}.png'), 'PNG'
    im.save()
