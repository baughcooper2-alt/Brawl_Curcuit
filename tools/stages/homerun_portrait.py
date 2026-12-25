"""The training bag's picture for the menus (ui/kit/characters/bag-full.png), rendered from its game model.

    blender -b --python homerun_portrait.py -- <bag.glb> <out.png>
"""
import math
import sys

import bpy
from mathutils import Vector

glb, out = sys.argv[sys.argv.index("--") + 1:][:2]
bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.gltf(filepath=glb)
sc = bpy.context.scene
bpy.context.view_layer.update()
meshes = [o for o in sc.objects if o.type == "MESH"]
pts = [o.matrix_world @ Vector(c) for o in meshes for c in o.bound_box]
lo = Vector([min(p[i] for p in pts) for i in range(3)])
hi = Vector([max(p[i] for p in pts) for i in range(3)])
mid, size = (lo + hi) / 2, (hi - lo).length

turn = bpy.data.objects.new("turn", None)
sc.collection.objects.link(turn)
turn.location = mid
bpy.context.view_layer.update()
for o in [o for o in sc.objects if o.parent is None and o is not turn]:
    w = o.matrix_world.copy()
    o.parent = turn
    o.matrix_world = w
bpy.context.view_layer.update()
turn.rotation_euler = (0, 0, math.radians(float(sys.argv[-1]) if sys.argv[-1].lstrip("-").isdigit() else 25))

cam = bpy.data.objects.new("cam", bpy.data.cameras.new("cam"))
sc.collection.objects.link(cam)
cam.data.type = "ORTHO"
cam.data.ortho_scale = max(hi.z - lo.z, hi.x - lo.x, hi.y - lo.y) * 1.08
cam.data.clip_end = size * 20
cam.location = mid + Vector((0, -size * 4, size * 0.45))
cam.rotation_euler = (mid - cam.location).to_track_quat("-Z", "Y").to_euler()
sc.camera = cam


def light(at, energy, colour, wide):
    d = bpy.data.lights.new("l", "AREA")
    d.energy, d.color, d.size = energy * size * size, colour, wide * size
    o = bpy.data.objects.new("l", d)
    sc.collection.objects.link(o)
    o.location = mid + Vector(at) * size
    o.rotation_euler = (mid - o.location).to_track_quat("-Z", "Y").to_euler()


light((-1.6, -2.2, 2.0), 60, (1, 0.95, 0.88), 1.2)
light((2.2, -0.6, 0.6), 45, (0.35, 0.8, 1.0), 0.8)
light((-1.8, 1.8, 1.2), 70, (0.75, 0.45, 1.0), 0.8)
world = bpy.data.worlds.new("w")
sc.world = world
world.use_nodes = True
world.node_tree.nodes["Background"].inputs[0].default_value = (0.30, 0.36, 0.50, 1)
world.node_tree.nodes["Background"].inputs[1].default_value = 0.7
sc.render.engine = "CYCLES"
sc.cycles.samples = 64
sc.cycles.use_denoising = True
sc.render.film_transparent = True
sc.view_settings.view_transform = "Standard"
sc.render.resolution_x = sc.render.resolution_y = 700
sc.render.filepath = out
bpy.ops.render.render(write_still=True)
print("wrote", out)
