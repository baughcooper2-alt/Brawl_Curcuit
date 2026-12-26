"""See a fighter's GLB in its poses, lit softly, on the art's dark blue:

    blender -b --python look.py -- <file.glb> <out folder> <shot> [<shot> ...] [--dome cx,cy,cz,rx,ry,rz,cut]

shot: name,clip,frame(0..1),yaw,pitch,x,z,height[,size]    (yaw 0: from the front; clip '-': rest pose; frame as a share of the clip)"""
import math
import os
import sys

import bpy
from mathutils import Matrix, Vector

a = sys.argv[sys.argv.index('--') + 1:]
dome = None
if '--dome' in a:
    i = a.index('--dome')
    dome = [float(x) for x in a[i + 1].split(',')]
    del a[i:i + 2]
bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.gltf(filepath=a[0])
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import lamps  # noqa: E402
lamps.light()
sc = bpy.context.scene
arm = next(o for o in bpy.data.objects if o.type == 'ARMATURE')
for o in bpy.data.objects:
    if o.name.startswith('Icosphere'):
        o.hide_render = True
arm.animation_data_create()
for t in list(arm.animation_data.nla_tracks):
    arm.animation_data.nla_tracks.remove(t)
sc.render.engine = 'BLENDER_EEVEE'
sc.eevee.taa_render_samples = 24
sc.eevee.use_raytracing = True
sc.view_settings.view_transform = 'Standard'
w = sc.world = bpy.data.worlds.new('w')
w.use_nodes = True
nt = w.node_tree
bg = nt.nodes['Background']
lp, mx, b2 = nt.nodes.new('ShaderNodeLightPath'), nt.nodes.new('ShaderNodeMixShader'), nt.nodes.new('ShaderNodeBackground')
bg.inputs[0].default_value, bg.inputs[1].default_value = (0.80, 0.80, 0.86, 1), 0.62
b2.inputs[0].default_value = (0.036, 0.040, 0.092, 1)
nt.links.new(lp.outputs[0], mx.inputs[0]); nt.links.new(bg.outputs[0], mx.inputs[1]); nt.links.new(b2.outputs[0], mx.inputs[2])
nt.links.new(mx.outputs[0], nt.nodes['World Output'].inputs[0])
rig = bpy.data.objects.new('lights', None)
sc.collection.objects.link(rig)
for rot, e, c in (((0.75, 0.0, -0.45), 2.7, (1, 0.97, 0.93)), ((1.0, 0, 2.5), 1.6, (0.80, 0.86, 1)), ((1.25, 0, 0.9), 0.7, (1, 0.95, 0.92))):
    l = bpy.data.lights.new('l', 'SUN')
    l.energy, l.angle, l.color = e, 0.35, c
    o = bpy.data.objects.new('l', l)
    o.rotation_euler = rot
    o.parent = rig
    sc.collection.objects.link(o)
if dome:
    cx, cy, cz, rx, ry, rz, cut = dome
    bpy.ops.mesh.primitive_uv_sphere_add(segments=64, ring_count=32)
    d = bpy.context.object
    d.data.transform(Matrix.Diagonal((rx, ry, rz, 1)))
    import bmesh
    bm = bmesh.new(); bm.from_mesh(d.data)
    bmesh.ops.bisect_plane(bm, geom=bm.verts[:] + bm.edges[:] + bm.faces[:], plane_co=(0, 0, cut - cz), plane_no=(0, 0, 1), clear_inner=True)
    bm.to_mesh(d.data)
    for p in d.data.polygons:
        p.use_smooth = True
    m = bpy.data.materials.new('glass')
    m.use_nodes = True
    n = m.node_tree
    n.nodes.clear()
    out, tr, em, ms, lw = (n.nodes.new(k) for k in ('ShaderNodeOutputMaterial', 'ShaderNodeBsdfTransparent', 'ShaderNodeEmission', 'ShaderNodeMixShader', 'ShaderNodeLayerWeight'))
    lw.inputs[0].default_value = 0.35
    em.inputs[0].default_value = (0.42, 0.46, 0.58, 1)
    n.links.new(lw.outputs[1], ms.inputs[0]); n.links.new(tr.outputs[0], ms.inputs[1]); n.links.new(em.outputs[0], ms.inputs[2]); n.links.new(ms.outputs[0], out.inputs[0])
    m.surface_render_method = 'BLENDED'
    d.data.materials.append(m)
    pb = arm.data.bones['brain_dome']
    rest = arm.matrix_world @ pb.matrix_local
    off = rest.inverted() @ Matrix.Translation((cx, cy, cz))
cam = bpy.data.objects.new('c', bpy.data.cameras.new('c'))
cam.data.type = 'ORTHO'
sc.collection.objects.link(cam)
sc.camera = cam
for s in a[2:]:
    f = s.split(',')
    name, clip = f[:2]
    t, yaw, pitch, x, z, h = map(float, f[2:8])
    S = int(f[8]) if len(f) > 8 else 700
    if clip == '-':
        arm.animation_data.action = None
        for b in arm.pose.bones:
            b.matrix_basis = Matrix()
    else:
        act = next(k for k in bpy.data.actions if k.name.split('_' + arm.name)[0] == clip or k.name == clip)
        arm.animation_data.action = act
        if hasattr(arm.animation_data, 'action_slot') and act.slots:
            arm.animation_data.action_slot = act.slots[0]
        lo, hi = act.frame_range
        g = lo + (hi - lo) * t
        sc.frame_set(int(g), subframe=g % 1)
    bpy.context.view_layer.update()
    if dome:
        d.matrix_world = arm.matrix_world @ arm.pose.bones['brain_dome'].matrix @ off
    y, p = math.radians(yaw), math.radians(pitch)
    e = Vector((math.sin(y) * math.cos(p), -math.cos(y) * math.cos(p), math.sin(p)))
    c = Vector((x * math.cos(y), x * math.sin(y), z))
    cam.location = c + e * 5
    cam.rotation_euler = (-e).to_track_quat('-Z', 'Y').to_euler()
    cam.data.ortho_scale = h
    rig.rotation_euler = (0, 0, y)
    sc.render.resolution_x = sc.render.resolution_y = S
    sc.render.filepath = os.path.join(os.path.abspath(a[1]), name + '.png')
    bpy.ops.render.render(write_still=True)
