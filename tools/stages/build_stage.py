# Build a stage set for the game from an assembled battlefield GLB (MainDeck, PlatformLeft / Right / Center,
# BackgroundScenery, plus any extra display nodes).
#
#   blender -b --python build_stage.py -- <assembled.glb> <out.glb> <deck_top> [<scale> <side_y> <centre_y> <bg_scale> <ratio>
#                                                                               <turn> <lift> <shift_x>]
#
# deck_top: the height (source units) of the deck's flat stone/metal top, which becomes the sim's floor (y 0).
# scale: source units to stage units (6.5: the 24-unit deck becomes the game's 156-wide deck).
# side_y / centre_y: where the soft platforms' tops go, in stage units (the game's tuned 27 / 54).
# bg_scale: the background scenery grown about the origin by this much more, so it fills the widest camera shot.
# ratio: decimation kept on every mesh (the generated meshes are far denser than they need to be).
# turn: 1 (default) turns the set round (below); 0 for a pack already exported for the game's axes (the five-stage pack).
# lift: 1 (default) lifts the soft platforms to side_y / centre_y; 0 keeps them where the art has them (their ropes,
#   cranes and stems hold them there), and the stage JSON's platforms take the art's heights instead.
# shift_x: source units added to every x before scaling, to centre the deck's walkable span on 0.
#
# The set is turned 180 degrees about the vertical, so the source's "behind" (Blender +Y) lands behind the fighters
# (the game's +z) once GlbLoader mirrors x.
import bpy, sys, mathutils

argv = sys.argv[sys.argv.index("--") + 1:]
src, out = argv[0], argv[1]
deck_top = float(argv[2])
scale = float(argv[3]) if len(argv) > 3 else 6.5
side_y = float(argv[4]) if len(argv) > 4 else 27.0
centre_y = float(argv[5]) if len(argv) > 5 else 54.0
bg_scale = float(argv[6]) if len(argv) > 6 else 2.4
ratio = float(argv[7]) if len(argv) > 7 else 0.5
turn = int(argv[8]) if len(argv) > 8 else 1
lift = int(argv[9]) if len(argv) > 9 else 1
shift_x = float(argv[10]) if len(argv) > 10 else 0.0

bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.gltf(filepath=src)
objs = [o for o in bpy.context.scene.objects if o.type == 'MESH']


def top_height(o):
    """The median height of the upward faces near the gameplay line: the surface fighters stand on."""
    zs = []
    m3 = o.matrix_world.to_3x3()
    for p in o.data.polygons:
        n = (m3 @ p.normal).normalized()
        c = o.matrix_world @ p.center
        if n.z > 0.85 and abs(c.y) < 1.0:
            zs.append(c.z)
    zs.sort()
    return zs[len(zs) * 3 // 4] if zs else o.matrix_world.translation.z


# 1. bake every object's transform into its mesh (so moving / scaling below is plain world space)
for o in objs:
    o.data = o.data.copy()
    o.data.transform(o.matrix_world)
    o.matrix_world = mathutils.Matrix.Identity(4)

# 2. platforms: lift each to its tuned height (source units, before the deck shift and the scale)
for o in (objs if lift else []):
    if o.name.startswith(("PlatformLeft", "PlatformRight")):
        want = side_y / scale + deck_top
    elif o.name.startswith("PlatformCenter"):
        want = centre_y / scale + deck_top
    else:
        continue
    dz = want - top_height(o)
    o.data.transform(mathutils.Matrix.Translation((0, 0, dz)))
    print("platform", o.name, "moved", round(dz, 3))

# 3. the background grown so it fills the view behind the stage
bg = mathutils.Matrix.Scale(bg_scale, 4)
for o in objs:
    if o.name.startswith(("BackgroundScenery", "BrawlCircuitLogo", "JumbotronDisplay", "Crowd")):
        o.data.transform(bg)

# 4. deck top to 0, centred, scale to stage units, turn round
world = mathutils.Matrix.Rotation(3.14159265 if turn else 0.0, 4, 'Z') @ mathutils.Matrix.Scale(scale, 4) @ mathutils.Matrix.Translation((shift_x, 0, -deck_top))
for o in objs:
    o.data.transform(world)
    o.data.update()

# 5. fewer triangles (the tiny display quads are left alone)
for o in objs:
    if len(o.data.polygons) < 1000 or ratio >= 1:
        continue
    bpy.context.view_layer.objects.active = o
    md = o.modifiers.new("dec", 'DECIMATE')
    md.ratio = ratio
    bpy.ops.object.modifier_apply(modifier=md.name)

for o in objs:
    ws = [mathutils.Vector(c) for c in o.bound_box]
    print("out", o.name, "tris", sum(len(p.vertices) - 2 for p in o.data.polygons),
          "min", [round(min(v[i] for v in ws), 1) for i in range(3)], "max", [round(max(v[i] for v in ws), 1) for i in range(3)])

bpy.ops.export_scene.gltf(filepath=out, export_format='GLB', export_apply=True, export_yup=True)
