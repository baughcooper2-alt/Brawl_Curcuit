"""Finn from the turnaround's six sides, laid out as it is: blender -b --python view6.py -- <file.blend|.glb> <out.png> [clip:frame share]"""
import os
import sys
import tempfile

import bpy
import numpy as np
from mathutils import Vector

sys.path[:0] = [os.path.join(os.path.dirname(os.path.abspath(__file__)), '../kit')]
a = sys.argv[sys.argv.index('--') + 1:]
if a[0].endswith('.glb'):
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.ops.import_scene.gltf(filepath=a[0])
else:
    bpy.ops.wm.open_mainfile(filepath=a[0])
import lamps  # noqa: E402
lamps.light(1.2)
sc = bpy.context.scene
for o in bpy.data.objects:
    if o.name.startswith('Icosphere'):
        o.hide_render = True
arm = next((o for o in bpy.data.objects if o.type == 'ARMATURE'), None)
if arm and len(a) > 2:
    c, t = a[2].split(':')
    act = bpy.data.actions[c]
    arm.animation_data_create()
    arm.animation_data.action = act
    if act.slots:
        arm.animation_data.action_slot = act.slots[0]
    lo, hi = act.frame_range
    sc.frame_set(int(lo + (hi - lo) * float(t)))
sc.render.engine = 'BLENDER_EEVEE'
sc.eevee.taa_render_samples = 16
sc.view_settings.view_transform = 'Standard'
w = sc.world = bpy.data.worlds.new('w')
w.use_nodes = True
nt = w.node_tree
bg = nt.nodes['Background']
lp, mx, b2 = nt.nodes.new('ShaderNodeLightPath'), nt.nodes.new('ShaderNodeMixShader'), nt.nodes.new('ShaderNodeBackground')
bg.inputs[0].default_value, bg.inputs[1].default_value = (0.80, 0.82, 0.92, 1), 0.62
b2.inputs[0].default_value = (0.013, 0.014, 0.060, 1)
nt.links.new(lp.outputs[0], mx.inputs[0]); nt.links.new(bg.outputs[0], mx.inputs[1]); nt.links.new(b2.outputs[0], mx.inputs[2])
nt.links.new(mx.outputs[0], nt.nodes['World Output'].inputs[0])
rig = bpy.data.objects.new('lights', None)
sc.collection.objects.link(rig)
for rot, e in (((0.75, 0.0, -0.45), 2.6), ((1.0, 0, 2.5), 1.4), ((1.25, 0, 0.9), 0.7)):
    l = bpy.data.lights.new('l', 'SUN')
    l.energy, l.angle = e, 0.35
    o = bpy.data.objects.new('l', l)
    o.rotation_euler = rot
    o.parent = rig
    sc.collection.objects.link(o)
cam = bpy.data.objects.new('c', bpy.data.cameras.new('c'))
cam.data.type = 'ORTHO'
sc.collection.objects.link(cam)
sc.camera = cam
S = 512
sc.render.resolution_x = sc.render.resolution_y = S
cam.data.ortho_scale = S / 388
H = 0.515
PX = 1 / 388
views = [((0, -1, 0), 'Y', (0, 0, H), 0), ((1, 0, 0), 'Y', (0, 0.02, H), 90), ((-1, 0, 0), 'Y', (0, 0.02, H), -90), ((0, 1, 0), 'Y', (0, 0, H), 180), ((0, 0, 1), 'X', (0, 0.02, H), 90), ((0, 0, -1), 'x', (0, 0.02, H), 90), ]
d = tempfile.mkdtemp()
ims = []
from mathutils import Matrix
for e, up, at, yaw in views:
    e = Vector(e)
    if up == 'Y':
        m = (-e).to_track_quat('-Z', 'Y').to_matrix()
    else:                                        # from above and beneath: nose to the left, as in the picture
        r = Vector((0, 1, 0))
        m = Matrix((r, e.cross(r), e)).transposed()
    cam.matrix_world = Matrix.Translation(Vector(at) + e * 3) @ m.to_4x4()
    rig.rotation_euler = (0, 0, np.radians(yaw)) if e.z >= 0 else (np.pi, 0, 0)
    sc.render.filepath = os.path.join(d, 'x.png')
    bpy.ops.render.render(write_still=True)
    im = bpy.data.images.load(sc.render.filepath, check_existing=False)
    ims.append(np.array(im.pixels[:], np.float32).reshape(S, S, 4))
    bpy.data.images.remove(im)
row = np.concatenate([np.concatenate(ims[3:], 1), np.concatenate(ims[:3], 1)], 0)
im = bpy.data.images.new('sheet', row.shape[1], row.shape[0])
im.pixels.foreach_set(row.ravel())
im.filepath_raw, im.file_format = a[1], 'PNG'
im.save()
