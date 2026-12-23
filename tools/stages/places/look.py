"""A quick look at a built place, about as a match sees it: blender -b --python look.py -- <glb> <out prefix> <sky.png> <crowd folder> <place> <key r,g,b,power> <sky r,g,b,power> [fog r,g,b,near,far,amount] d,y,x,pitch ..."""
import math
import os
import sys

import bpy
from mathutils import Vector

glb, out, sky, crowd, place, key, amb, fog, *shots = sys.argv[sys.argv.index('--') + 1:]
num = lambda s: [float(q) for q in s.split(',')]
bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.gltf(filepath=glb)
sc = bpy.context.scene
fg = num(fog)
for m in bpy.data.materials:
    if not m.use_nodes:
        continue
    t = m.node_tree
    p = t.nodes.get('Principled BSDF')
    if not p:
        continue
    b = p.inputs['Base Color']
    if m.name.startswith('CrowdRow'):
        im = bpy.data.images.load(os.path.join(crowd, f'{place}-{m.name[9]}.png'))
        n = t.nodes.new('ShaderNodeTexImage'); n.image = im
        mp = t.nodes.new('ShaderNodeMapping'); mp.inputs['Scale'].default_value = (.25, .25, 1); mp.inputs['Location'].default_value = (0, .75, 0)
        uv = t.nodes.new('ShaderNodeUVMap')
        t.links.new(uv.outputs[0], mp.inputs[0]); t.links.new(mp.outputs[0], n.inputs[0]); t.links.new(n.outputs[0], b)
        g = t.nodes.new('ShaderNodeMath'); g.operation = 'GREATER_THAN'; g.inputs[1].default_value = .5
        t.links.new(n.outputs[1], g.inputs[0]); t.links.new(g.outputs[0], p.inputs['Alpha'])
    src = b.links[0].from_socket if b.is_linked else None
    if m.name.startswith('glow') or m.name.startswith('CrowdRow'):
        e = p.inputs['Emission Color']
        if src: t.links.new(src, e)
        else: e.default_value = b.default_value
        p.inputs['Emission Strength'].default_value = 1.1 if m.name.startswith('glow') else .45
    # the air: a mix toward the fog colour by how far back it is
    o = next(n for n in t.nodes if n.type == 'OUTPUT_MATERIAL')
    ge, sx, mr, mx, em = (t.nodes.new(k) for k in ('ShaderNodeNewGeometry', 'ShaderNodeSeparateXYZ', 'ShaderNodeMapRange', 'ShaderNodeMixShader', 'ShaderNodeEmission'))
    em.inputs[0].default_value = (*[c ** 2.2 for c in fg[:3]], 1)
    mr.inputs[1].default_value, mr.inputs[2].default_value, mr.inputs[3].default_value, mr.inputs[4].default_value = -fg[4], -fg[3], fg[5], 0
    t.links.new(ge.outputs['Position'], sx.inputs[0]); t.links.new(sx.outputs[1], mr.inputs[0]); t.links.new(mr.outputs[0], mx.inputs[0])
    t.links.new(o.inputs[0].links[0].from_socket, mx.inputs[1]); t.links.new(em.outputs[0], mx.inputs[2]); t.links.new(mx.outputs[0], o.inputs[0])
w = bpy.data.worlds.new('w'); sc.world = w; w.use_nodes = True
a = num(amb)
w.node_tree.nodes['Background'].inputs[0].default_value = (*[c ** 2.2 for c in a[:3]], 1); w.node_tree.nodes['Background'].inputs[1].default_value = a[3]
k = num(key)
s = bpy.data.objects.new('s', bpy.data.lights.new('s', 'SUN')); s.data.energy, s.data.color, s.data.angle = k[3], k[:3], .05
s.rotation_euler = (math.radians(-42), 0, math.radians(22)); sc.collection.objects.link(s)
for x, h in ((-40, 34), (40, 24)):                                             # two stand-ins, fighter sized
    bpy.ops.mesh.primitive_cylinder_add(radius=h * .28, depth=h, location=(-x, 0, h / 2))
c = bpy.data.objects.new('c', bpy.data.cameras.new('c')); sc.collection.objects.link(c); sc.camera = c
c.data.sensor_fit = 'VERTICAL'; c.data.angle = math.radians(38); c.data.clip_end, c.data.clip_start = 6000, 1
bg = bpy.data.materials.new('sky'); bg.use_nodes = True
t = bg.node_tree; t.nodes.clear()
im = t.nodes.new('ShaderNodeTexImage'); im.image = bpy.data.images.load(sky); e = t.nodes.new('ShaderNodeEmission'); o = t.nodes.new('ShaderNodeOutputMaterial')
t.links.new(im.outputs[0], e.inputs[0]); t.links.new(e.outputs[0], o.inputs[0])
bpy.ops.mesh.primitive_plane_add(size=1); pl = bpy.context.object; pl.data.materials.append(bg)
sc.render.engine = 'BLENDER_EEVEE'; sc.render.resolution_x, sc.render.resolution_y = 1600, 900
sc.view_settings.view_transform = 'Standard'
sc.render.image_settings.file_format = 'JPEG'
sc.eevee.taa_render_samples = 24
for i, q in enumerate(shots):
    d, y, x, p = num(q)
    p = math.radians(p)
    c.location = (-x, d * math.cos(p), y + d * math.sin(p))
    c.rotation_euler = (Vector((-x, 0, y)) - c.location).to_track_quat('-Z', 'Y').to_euler()
    f = c.rotation_euler.to_quaternion() @ Vector((0, 0, -1))
    dist = 2500
    pl.location = c.location + f * dist
    pl.rotation_euler = c.rotation_euler
    hh = 2 * dist * math.tan(math.radians(19)) * 1.1
    pl.scale = (hh * 16 / 9, hh, 1)
    sc.render.filepath = f'{out}{i}.jpg'
    bpy.ops.render.render(write_still=True)
