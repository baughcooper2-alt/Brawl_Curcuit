"""Look at a .blend or .glb: blender -b --python view.py -- <file> <out.png> [views] [size]   (views: f,s,b,q,h ...)"""
import sys

import bpy
from mathutils import Vector

a = sys.argv[sys.argv.index('--') + 1:]
if a[0].endswith('.glb'):
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.ops.import_scene.gltf(filepath=a[0])
else:
    bpy.ops.wm.open_mainfile(filepath=a[0])
VIEWS = {  # eye direction, look-at, ortho height
    'f': ((0, -1, 0.04), (0, 0, 0.55), 1.2), 's': ((-1, 0, 0.04), (0, 0, 0.55), 1.2), 'b': ((0.2, 1, 0.1), (0, 0, 0.55), 1.2),
    'q': ((-0.55, -1, 0.12), (0, 0, 0.55), 1.2), 'Q': ((0.6, -1, 0.12), (0, 0, 0.55), 1.2),
    'h': ((-0.45, -1, 0.05), (0, -0.04, 0.88), 0.46), 'H': ((0, -1, 0.0), (0, -0.04, 0.88), 0.46), 't': ((0.5, -1, 0.1), (0.02, 0, 0.55), 0.5),
    'e': ((0.7, -0.6, 0.5), (0.07, 0.02, 0.94), 0.16), 'j': ((1, -0.35, 0.15), (0.13, 0, 0.42), 0.3), 'n': ((0.4, -1, -0.1), (0.1, 0, 0.69), 0.26),
    'S': ((1, -0.1, 0.04), (0, 0, 0.55), 1.2), 'k': ((1, 0.05, 0.05), (0.1, 0.03, 0.45), 0.36), 'c': ((0.1, 1, 0.05), (0, 0, 0.70), 0.62),
    'a': ((0.6, -1, 0.1), (0.33, 0, 0.47), 0.36), 'F': ((-0.8, -1, 0.5), (0, 0, 0.1), 0.42),
}
for o in bpy.data.objects:      # (light the game draws, not skin)
    if o.type == 'MESH' and ('glow' in o.name.lower()):
        o.hide_render = True
S = int(a[3]) if len(a) > 3 else 700
sc = bpy.context.scene
sc.render.engine = 'BLENDER_EEVEE'
sc.eevee.taa_render_samples = 16
sc.view_settings.view_transform = 'Standard'
w = bpy.data.worlds.new('w')
sc.world = w
w.use_nodes = True
w.node_tree.nodes['Background'].inputs[0].default_value = (0.62, 0.58, 0.64, 1)
w.node_tree.nodes['Background'].inputs[1].default_value = 0.75
for rot, e in (((0.9, 0.15, -0.6), 2.6), ((1.2, 0, 2.4), 1.6)):
    l = bpy.data.lights.new('l', 'SUN')
    l.energy, l.angle = e, 0.2
    o = bpy.data.objects.new('l', l)
    o.rotation_euler = rot
    sc.collection.objects.link(o)
cam = bpy.data.objects.new('c', bpy.data.cameras.new('c'))
cam.data.type = 'ORTHO'
sc.collection.objects.link(cam)
sc.camera = cam
sc.render.resolution_x, sc.render.resolution_y = int(S * 0.85), S
import os, tempfile
import numpy as np
d = tempfile.mkdtemp()
ims = []
for v in (a[2] if len(a) > 2 else 'fsbq'):
    dr, at, h = VIEWS[v]
    dr = Vector(dr).normalized()
    cam.location = Vector(at) + dr * 3
    cam.rotation_euler = (-dr).to_track_quat('-Z', 'Y').to_euler()
    cam.data.ortho_scale = h
    sc.render.filepath = os.path.join(d, v + '.png')
    bpy.ops.render.render(write_still=True)
    im = bpy.data.images.load(sc.render.filepath)
    ims.append(np.array(im.pixels[:], np.float32).reshape(im.size[1], im.size[0], 4))
row = np.concatenate(ims, 1)
im = bpy.data.images.new('sheet', row.shape[1], row.shape[0])
im.pixels.foreach_set(row.ravel())
im.filepath_raw, im.file_format = a[1], 'PNG'
im.save()
