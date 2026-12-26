"""How a built set looks from the menus' own cameras: blender -b --python look.py -- <out prefix> <sky.png> <crowd folder> <shot,shot..> <glb[:x,y[,turn]]>...
Shots: title home solo versus page (the arena), room (CUSTOMIZE, in a fighter's room), hall. Metres, y away from the title camera."""
import math
import os
import sys

import bpy
from mathutils import Matrix, Vector

out, sky, crowd, shots, *glbs = sys.argv[sys.argv.index('--') + 1:]
bpy.ops.wm.read_factory_settings(use_empty=True)
M = 24 / 1.75
SHOTS = dict(title=((0, -8.6, 1.8), (0, 0, 1.45)), home=((-1.85, -4.3, 1.6), (-.85, 1.5, 1.2)), solo=((-2, -3, 2.2), (-.5, 1.5, 1.2)), versus=((0, -7.6, 1.6), (0, 0, 1.2)),
             page=((-1.2, -6.2, 1.25), (-.68, 1.78, 1.25)), four=((0, -8.6, 1.5), (0, 0, 1)), hall=((0, -13.2, 1.65), (0, -26, 1.5)))
SPOT, POS, AT = Vector((-5.6, 1.6)), Vector((-1.5, -3)), Vector((-4.66, 1.17))
a = math.atan2(*(AT - POS))                                                    # CUSTOMIZE's camera, turned to look straight into the room
turn = lambda v: (v.x * math.cos(a) - v.y * math.sin(a), v.x * math.sin(a) + v.y * math.cos(a))
SHOTS['room'] = ((*turn(POS - SPOT), 1.2), (*turn(AT - SPOT), 1.26))
for g in glbs:
    p, _, at = g.partition('@')
    x, y, r = ([float(q) for q in at.split(',')] + [0, 0, 0])[:3] if at else (0, 0, 0)
    old = set(bpy.data.objects)
    bpy.ops.import_scene.gltf(filepath=p)
    for o in set(bpy.data.objects) - old:
        if o.parent is None:                                                   # back from the game's axes: x to the right, y away
            o.matrix_world = Matrix.Translation((x * M, y * M, 0)) @ Matrix.Rotation(math.radians(r), 4, 'Z') @ Matrix.Scale(-1, 4, (0, 1, 0)) @ Matrix.Scale(-1, 4, (1, 0, 0)) @ o.matrix_world
room = shots.startswith('room')
for m in bpy.data.materials:
    if not m.use_nodes or not (p := m.node_tree.nodes.get('Principled BSDF')):
        continue
    t, b = m.node_tree, p.inputs['Base Color']
    p.inputs['Metallic'].default_value = 0
    for l in list(p.inputs['Metallic'].links):
        t.links.remove(l)
    if m.name.startswith('CrowdRow'):
        n = t.nodes.new('ShaderNodeTexImage'); n.image = bpy.data.images.load(os.path.join(crowd, f'fans-{m.name[9]}.png'))
        mp = t.nodes.new('ShaderNodeMapping'); mp.inputs['Scale'].default_value = (.25, .25, 1); mp.inputs['Location'].default_value = (0, .75, 0)
        t.links.new(t.nodes.new('ShaderNodeUVMap').outputs[0], mp.inputs[0]); t.links.new(mp.outputs[0], n.inputs[0]); t.links.new(n.outputs[0], b)
        g = t.nodes.new('ShaderNodeMath'); g.operation = 'GREATER_THAN'; g.inputs[1].default_value = .5
        t.links.new(n.outputs[1], g.inputs[0]); t.links.new(g.outputs[0], p.inputs['Alpha'])
    if m.name.startswith(('glow', 'CrowdRow')):
        e = p.inputs['Emission Color']
        if b.is_linked: t.links.new(b.links[0].from_socket, e)
        else: e.default_value = dict(glow_cyan=(.02, .55, 1, 1), glow_gold=(1, .4, .02, 1), glow_ring=(1, .4, .02, 1)).get(m.name.split('.')[0], b.default_value)
        p.inputs['Emission Strength'].default_value = 1.1 if m.name.startswith('glow') else .4
sc = bpy.context.scene
w = bpy.data.worlds.new('w'); sc.world = w; w.use_nodes = True
w.node_tree.nodes['Background'].inputs[0].default_value = (.12, .14, .30, 1); w.node_tree.nodes['Background'].inputs[1].default_value = 1.3
s = bpy.data.objects.new('s', bpy.data.lights.new('s', 'SUN')); s.data.energy, s.data.color, s.data.angle, s.data.use_shadow = 2.6, (1, .93, .84), .05, not room
s.rotation_euler = (math.radians(38), 0, math.radians(18)); sc.collection.objects.link(s)
for x, y in ([(0, 0)] if room else [(-2.6, 0), (2.6, 0), (0, 1.4)]):           # stand-ins, fighter sized
    bpy.ops.mesh.primitive_cylinder_add(radius=6, depth=22, location=(x * M, y * M, 14.4))
c = bpy.data.objects.new('c', bpy.data.cameras.new('c')); sc.collection.objects.link(c); sc.camera = c
c.data.sensor_fit = 'VERTICAL'; c.data.angle = math.radians(30); c.data.clip_end, c.data.clip_start = 3000, 1
sc.render.engine = 'BLENDER_EEVEE'; sc.render.resolution_x, sc.render.resolution_y = 1600, 900
sc.view_settings.view_transform = 'Standard'; sc.render.image_settings.file_format = 'JPEG'; sc.eevee.taa_render_samples = 16
bg = bpy.data.materials.new('sky'); bg.use_nodes = True
t = bg.node_tree; t.nodes.clear()
im = t.nodes.new('ShaderNodeTexImage'); im.image = bpy.data.images.load(sky); e = t.nodes.new('ShaderNodeEmission'); o = t.nodes.new('ShaderNodeOutputMaterial')
t.links.new(im.outputs[0], e.inputs[0]); t.links.new(e.outputs[0], o.inputs[0])
bpy.ops.mesh.primitive_plane_add(size=1); pl = bpy.context.object; pl.data.materials.append(bg)
for n in shots.split(','):
    p, q = (Vector(v) * M for v in SHOTS[n])
    c.location = p
    c.rotation_euler = (q - p).to_track_quat('-Z', 'Y').to_euler()
    pl.location = p + (q - p).normalized() * 1500
    pl.rotation_euler = c.rotation_euler
    h = 2 * 1500 * math.tan(math.radians(15)) * 1.1
    pl.scale = (h * 16 / 9, h, 1)
    sc.render.filepath = f'{out}{n}.jpg'
    bpy.ops.render.render(write_still=True)
