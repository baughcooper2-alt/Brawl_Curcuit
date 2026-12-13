# Reduce one of the 3D effect prop pack's models (StreamingAssets/models/props/fx3d) for the game: fewer triangles on the
# small and repeated props, smaller embedded textures; skins and clips kept.
#
#   blender -b --python reduce_fx3d.py -- <in.glb> <out.glb> <ratio> <max_tex_px>
#
# Used (2026-12-13, from the pack's original exports): ratio 0.4 for rock_01..05, rocks_orbit, impact_star and
# shockwave_ring; 0.2 energy_bullet; 0.35 smoke_puff_cluster; 0.25 muzzle_flash_cone; 0.5 the crowd animals; all of those
# at 512 px. The glow props (barrier dome / sphere, energy orb, psychic hands, brain glow shells) kept their meshes
# (ratio 1) at 512 px: the game draws them in one flat tint. The banner and spotlight kept their meshes at 1024 px.
import bpy, sys

a = sys.argv[sys.argv.index("--") + 1:]
src, out, ratio, maxpx = a[0], a[1], float(a[2]), int(a[3])
bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.gltf(filepath=src)
before = after = 0
for o in [o for o in bpy.context.scene.objects if o.type == 'MESH']:
    before += sum(len(p.vertices) - 2 for p in o.data.polygons)
    if ratio < 1:
        bpy.context.view_layer.objects.active = o
        md = o.modifiers.new("dec", 'DECIMATE')
        md.ratio = ratio
        # ahead of the armature modifier, so the rest mesh is what's reduced
        while o.modifiers.find("dec") > 0:
            bpy.ops.object.modifier_move_up(modifier="dec")
        bpy.ops.object.modifier_apply(modifier="dec")
    after += sum(len(p.vertices) - 2 for p in o.data.polygons)
for img in bpy.data.images:
    w, h = img.size
    if max(w, h) > maxpx:
        k = maxpx / max(w, h)
        img.scale(max(1, int(w * k)), max(1, int(h * k)))
print("REDUCED", src, before, "->", after, [tuple(i.size) for i in bpy.data.images])
bpy.ops.export_scene.gltf(filepath=out, export_format='GLB', export_yup=True, export_animations=True, export_skins=True)
