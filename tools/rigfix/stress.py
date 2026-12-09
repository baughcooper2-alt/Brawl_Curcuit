# Render a GLB fighter in stress poses: rest, arms up, punch, kick, twist.
# blender -b --python stress.py -- in.glb out_prefix
import bpy, sys, math
from mathutils import Vector, Euler

argv = sys.argv[sys.argv.index("--") + 1:]
src, out = argv[0], argv[1]
bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.gltf(filepath=src)
for o in list(bpy.data.objects):
    if o.type == "MESH" and o.parent is None:
        bpy.data.objects.remove(o)
arm = next(o for o in bpy.data.objects if o.type == "ARMATURE")
if arm.animation_data: arm.animation_data.action = None

def find(*names):
    for n in names:
        if n in arm.pose.bones: return arm.pose.bones[n]
    return None

R = {
    "uaL": find("upperarm.l", "upper_arm.L"), "uaR": find("upperarm.r", "upper_arm.R"),
    "faL": find("lowerarm.l", "forearm.L"), "faR": find("lowerarm.r", "forearm.R"),
    "thL": find("upperleg.l", "thigh.L"), "thR": find("upperleg.r", "thigh.R"),
    "shL": find("lowerleg.l", "shin.L"), "shR": find("lowerleg.r", "shin.R"),
    "spine": find("spine"), "chest": find("chest"), "head": find("head"),
}

def aim(pb, direction):
    """Point a pose bone along a world direction (rotation in its own space)."""
    bpy.context.view_layer.update()
    M = arm.matrix_world @ pb.matrix
    cur = (M.to_3x3() @ Vector((0, 1, 0))).normalized()
    q = cur.rotation_difference(Vector(direction).normalized())
    pw = (arm.matrix_world @ pb.matrix).to_quaternion()
    new = q @ pw
    parent = (arm.matrix_world @ pb.parent.matrix).to_quaternion() if pb.parent else arm.matrix_world.to_quaternion()
    rest_rel = (pb.parent.bone.matrix_local.inverted() @ pb.bone.matrix_local).to_quaternion() if pb.parent else pb.bone.matrix_local.to_quaternion()
    pb.rotation_mode = "QUATERNION"
    pb.rotation_quaternion = rest_rel.inverted() @ parent.inverted() @ new

def reset():
    for pb in arm.pose.bones:
        pb.rotation_mode = "QUATERNION"; pb.rotation_quaternion = (1, 0, 0, 0); pb.location = (0, 0, 0)

# glTF is Y-up but Blender import converts to Z-up; the model faces -Y.
UP, FWD, OUT = (0, 0, 1), (0, -1, 0), (1, 0, 0)
poses = {
    "rest": [],
    "armsup": [("uaL", (0.2, 0, 1)), ("faL", (0.1, 0, 1)), ("uaR", (-0.2, 0, 1)), ("faR", (-0.1, 0, 1))],
    "punch": [("uaR", (-0.15, -1, 0.1)), ("faR", (-0.1, -1, 0.1)), ("uaL", (0.6, 0.6, -0.5)), ("faL", (0.3, -0.5, 0.4))],
    "tpose": [("uaL", (1, 0, 0)), ("faL", (1, 0, 0)), ("uaR", (-1, 0, 0)), ("faR", (-1, 0, 0))],
    "kick": [("thR", (-0.1, -1, 0.2)), ("shR", (-0.1, -1, 0)), ("thL", (0.2, 0.3, -1))],
}

scene = bpy.context.scene
scene.render.engine = "BLENDER_WORKBENCH"
scene.display.shading.light = "STUDIO"
scene.display.shading.color_type = "TEXTURE"
scene.render.resolution_x = scene.render.resolution_y = 640
scene.world = bpy.data.worlds.new("w"); scene.world.color = (0.35, 0.38, 0.42)
cam = bpy.data.objects.new("cam", bpy.data.cameras.new("cam"))
scene.collection.objects.link(cam); scene.camera = cam
cam.data.type = "ORTHO"; cam.data.ortho_scale = 1.6

for name, sets in poses.items():
    reset()
    for role, d in sets:
        if R.get(role) is not None: aim(R[role], d)
    bpy.context.view_layer.update()
    for view, loc, rot in (("front", (0, -4, 0.45), (math.radians(90), 0, 0)),
                           ("side", (4, 0, 0.45), (math.radians(90), 0, math.radians(90)))):
        cam.location = loc; cam.rotation_euler = rot
        scene.render.filepath = f"{out}_{name}_{view}.png"
        bpy.ops.render.render(write_still=True)
print("DONE")
