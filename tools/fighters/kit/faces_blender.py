"""faces.py's pictures (Blender side)."""
import json
import os
import sys

import bpy
import numpy as np
from mathutils import Vector

tmp, me_, of = sys.argv[sys.argv.index('--') + 1:]
job = json.load(open(os.path.join(tmp, 'job.json')))
bpy.ops.wm.read_factory_settings(use_empty=True)
sc = bpy.context.scene
sc.render.engine = 'BLENDER_EEVEE'
sc.eevee.taa_render_samples = 16
sc.view_settings.view_transform = 'Standard'
sc.render.resolution_x = sc.render.resolution_y = 480
w = sc.world = bpy.data.worlds.new('w')
w.use_nodes = True
w.node_tree.nodes['Background'].inputs[0].default_value = (.42, .47, .55, 1)
for d, e in (((-1, -2, 2), 2.8), ((2, -1, .5), 1.2)):
    l = bpy.data.lights.new('l', 'SUN'); l.energy = e
    o = bpy.data.objects.new('l', l); sc.collection.objects.link(o)
    o.rotation_euler = (-Vector(d)).to_track_quat('-Z', 'Y').to_euler()
mats = {}
for i, p in list(job['pics'].items()) + [('-1', None)]:
    m = mats[int(i)] = bpy.data.materials.new(i)
    m.use_nodes = True
    m.use_backface_culling = True
    b = m.node_tree.nodes['Principled BSDF']
    b.inputs['Roughness'].default_value = .65
    if p:
        t = m.node_tree.nodes.new('ShaderNodeTexImage')
        t.image = bpy.data.images.load(p)
        m.node_tree.links.new(t.outputs[0], b.inputs['Base Color'])
cam = bpy.data.cameras.new('c'); cam.type = 'ORTHO'
co = bpy.data.objects.new('c', cam); sc.collection.objects.link(co); sc.camera = co
h = Vector(job['head'])
for i, (nm, views) in enumerate(job['jobs']):
    if i % int(of) != int(me_):
        continue
    z = np.load(os.path.join(tmp, f's{i}.npz'))
    obs = []
    for j in range(int(z['k'])):
        p, n, uv, F, m = (z[f'{c}{j}'] for c in 'pnufm')
        me = bpy.data.meshes.new('m')
        me.from_pydata(p.tolist(), [], F.tolist())
        lv = np.empty(len(me.loops), int); me.loops.foreach_get('vertex_index', lv)
        me.uv_layers.new().data.foreach_set('uv', uv[lv].reshape(-1))
        me.polygons.foreach_set('use_smooth', [True] * len(me.polygons))
        me.normals_split_custom_set_from_vertices(n.tolist())
        me.materials.append(mats.get(int(m), mats[-1]))
        o = bpy.data.objects.new('m', me); sc.collection.objects.link(o); obs.append(o)
    s = .40 * job['zoom']
    cam.ortho_scale = s
    c = h + Vector((0, -.08, .06 + job['up']))
    for v in views:
        d = Vector({'f': (0, -1, .02), 'q': (-.7, -.75, .05), 's': (-1, -.02, 0), 'u': (-.3, -.8, -.5)}[v]).normalized()
        co.location = c + d * 3
        co.rotation_euler = (-d).to_track_quat('-Z', 'Y').to_euler()
        sc.render.filepath = os.path.join(tmp, f'{i}{v}.png')
        bpy.ops.render.render(write_still=True)
    for o in obs:
        bpy.data.objects.remove(o)
