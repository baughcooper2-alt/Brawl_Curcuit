"""Cairn's portrait, rendered off his model, for the match panel, the fighter select and the KO cards:
  blender -b --python art.py -- <glb> <out.png>          his head and shell, cut out
  python art.py <out.png>                                cropped and sized to ui/kit/portraits/cairn.png
Then `tools/ui/broadcast_art.py`'s busts() and hexagons() cut the panel's pictures from it."""
import os
import sys

HERE = os.path.dirname(os.path.abspath(__file__))
KIT = os.path.join(HERE, '../../../BrawlCircuit/Assets/StreamingAssets/ui/kit')


def render(glb, out):
    import bpy
    from mathutils import Vector
    bpy.ops.wm.read_factory_settings(use_empty=True)
    sc = bpy.context.scene
    sc.render.fps = 60
    bpy.ops.import_scene.gltf(filepath=glb)
    for o in bpy.data.objects:
        if o.name.startswith('Icosphere'):
            o.hide_render = True
    arm = next(o for o in bpy.data.objects if o.type == 'ARMATURE')
    act = bpy.data.actions.get('Cairn_Idle') or next(a for a in bpy.data.actions if 'Idle' in a.name)
    arm.animation_data.action = act
    if act.slots:
        arm.animation_data.action_slot = act.slots[0]
    sc.frame_set(0)
    sc.render.engine = 'BLENDER_EEVEE'
    sc.eevee.taa_render_samples = 32
    sc.view_settings.view_transform = 'Standard'
    sc.render.film_transparent = True
    sc.world = bpy.data.worlds.new('w')
    sc.world.use_nodes = True
    sc.world.node_tree.nodes['Background'].inputs[0].default_value = (0.42, 0.45, 0.52, 1)
    cam = bpy.data.objects.new('c', bpy.data.cameras.new('c'))
    cam.data.lens = 85
    sc.collection.objects.link(cam)
    sc.camera = cam
    d = Vector((-0.42, -1, 0.10)).normalized()
    q = (-d).to_track_quat('-Z', 'Y')
    cam.rotation_euler = q.to_euler()
    at = arm.matrix_world @ arm.pose.bones['head'].head + Vector((float(os.environ.get('AT_X', 0)), 0, float(os.environ.get('AT_Z', 0.04))))
    cam.location = at + d * (float(os.environ.get('WIDE', 0.8)) * 85 / 36)
    for e, c, a in ((3.0, (1, 0.96, 0.90), (-0.5, 0.7, 0.9)), (4.5, (0.55, 0.90, 1.0), (0.9, 0.5, -0.9)), (3.0, (0.5, 1.0, 0.95), (-1.0, 0.2, -0.8))):     # key, two cool rims
        l = bpy.data.lights.new('l', 'SUN')
        l.energy, l.color, l.angle = e, c, 0.15
        o = bpy.data.objects.new('l', l)
        sc.collection.objects.link(o)
        o.rotation_euler = (-(q @ Vector(a))).to_track_quat('-Z', 'Y').to_euler()
    sc.render.resolution_x = sc.render.resolution_y = 1600
    sc.render.filepath = os.path.abspath(out)
    bpy.ops.render.render(write_still=True)


def compose(src):
    from PIL import Image
    im = Image.open(src).convert('RGBA')
    im = im.crop(im.getchannel('A').point(lambda v: 255 if v > 12 else 0).getbbox())
    k = min(1194 / im.width, 1244 / im.height)
    im = im.resize((round(im.width * k), round(im.height * k)), Image.LANCZOS)
    c = Image.new('RGBA', (1254, 1254))
    c.alpha_composite(im, ((1254 - im.width) // 2, 1254 - im.height))
    c.save(os.path.join(KIT, 'portraits/cairn.png'))


if __name__ == '__main__':
    render(*sys.argv[sys.argv.index('--') + 1:][:2]) if '--' in sys.argv else compose(sys.argv[1])
