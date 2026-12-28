"""Maverick's menu art, rendered off his model (stand-ins for painted key art; swap any file for one of the same name):
  blender -b --python art.py -- <glb> <work dir> [pose ...]     the poses, cut out
  python3 art.py <work dir>                          cropped and sized into ui/kit (portraits, icons, characters, the pack's)"""
import os
import sys

HERE = os.path.dirname(os.path.abspath(__file__))
KIT = os.path.join(HERE, '../../../BrawlCircuit/Assets/StreamingAssets/ui/kit')
# name: (clip, frame, view from (his right is -x, he faces -y), tilt of the shot, lens width in metres, looked at)
SHOTS = {
    'full': ('Maverick_Idle', 0, (-0.42, -1, 0.14), 0, 1.62, (0, -0.02, 0.50)),
    'vs': ('Maverick_Strafe', 6, (-0.62, -1, 0.04), 0, 1.80, (0, -0.05, 0.52)),
    'victory': ('Maverick_ClearTheDeck', 7, (-0.30, -1, 0.02), 0, 1.80, (0, -0.02, 0.58)),
    'defeat': ('Maverick_Dizzy', 20, (-0.50, -1, 0.08), 0, 1.80, (0, -0.02, 0.50)),
    'head': ('Maverick_Idle', 0, (-0.44, -1, 0.10), 0, 0.98, None),
}


def render(glb, out, *only):
    import bpy
    from mathutils import Vector
    bpy.ops.wm.read_factory_settings(use_empty=True)
    sc = bpy.context.scene
    sc.render.fps = 60
    bpy.ops.import_scene.gltf(filepath=glb)
    arm = next(o for o in bpy.data.objects if o.type == 'ARMATURE')
    sc.render.engine = 'BLENDER_EEVEE'
    sc.eevee.taa_render_samples = 32
    sc.view_settings.view_transform = 'Standard'
    sc.render.film_transparent = True
    sc.world = bpy.data.worlds.new('w')
    sc.world.use_nodes = True
    sc.world.node_tree.nodes['Background'].inputs[0].default_value = (0.42, 0.43, 0.50, 1)
    cam = bpy.data.objects.new('c', bpy.data.cameras.new('c'))
    cam.data.lens = 85
    sc.collection.objects.link(cam)
    sc.camera = cam
    suns = []
    for e, c in ((3.0, (1, 0.96, 0.90)), (3.6, (1.0, 0.72, 0.42)), (2.4, (0.45, 0.62, 1.0))):      # key, a fire's light on the rim, a blue one
        l = bpy.data.lights.new('l', 'SUN')
        l.energy, l.color, l.angle = e, c, 0.15
        o = bpy.data.objects.new('l', l)
        sc.collection.objects.link(o)
        suns.append(o)
    sc.render.resolution_x = sc.render.resolution_y = 1600
    for name, (clip, f, view, roll, wide, at) in SHOTS.items():
        if only and name not in only:
            continue
        act = bpy.data.actions[clip]
        arm.animation_data.action = act
        if act.slots:
            arm.animation_data.action_slot = act.slots[0]
        sc.frame_set(f)
        sys.path.insert(0, os.path.join(HERE, '../kit'))
        import wear
        wear.wear(arm, glb, 'maverick', name)                        # (its expression: kit/wear.py)
        d = Vector(view).normalized()
        q = (-d).to_track_quat('-Z', 'Y')
        cam.rotation_euler = q.to_euler()
        cam.rotation_euler.rotate_axis('Z', roll * 0.01745)
        at = Vector(at) if at else arm.matrix_world @ arm.pose.bones['head'].head + Vector((-0.05, 0.12, 0.16))
        cam.location = at + d * (wide * 85 / 36)
        for o, a in zip(suns, ((-0.5, 0.7, 0.9), (0.9, 0.5, -0.9), (-1.0, 0.2, -0.8))):                       # (right, up, towards the camera)
            o.rotation_euler = (-(q @ Vector(a))).to_track_quat('-Z', 'Y').to_euler()
        sc.render.filepath = os.path.join(out, 'art_' + name + '.png')
        bpy.ops.render.render(write_still=True)


def compose(work):
    import numpy as np
    from PIL import Image, ImageDraw, ImageFilter
    raw = {}
    for n in SHOTS:
        i = Image.open(os.path.join(work, 'art_' + n + '.png')).convert('RGBA')
        raw[n] = i.crop(i.getchannel('A').point(lambda v: 255 if v > 12 else 0).getbbox())

    def put(img, size, box, name, base=None, anchor=(0.5, 1.0)):
        """img fitted into box of a canvas of this size."""
        c = base or Image.new('RGBA', size)
        x0, y0, x1, y1 = box
        k = min((x1 - x0) / img.width, (y1 - y0) / img.height)
        s = img.resize((max(1, round(img.width * k)), max(1, round(img.height * k))), Image.LANCZOS)
        c.alpha_composite(s, (round(x0 + (x1 - x0 - s.width) * anchor[0]), round(y0 + (y1 - y0 - s.height) * anchor[1])))
        if name:
            p = os.path.join(KIT, name)
            os.makedirs(os.path.dirname(p), exist_ok=True)
            c.save(p)
            print(name, c.size)
        return c

    put(raw['full'], (1536, 1024), (330, 20, 1206, 1000), 'characters/maverick-full.png')
    put(raw['vs'], (1920, 1080), (300, 24, 1700, 1056), 'characters/maverick-vs.png')
    put(raw['victory'], (1200, 1600), (90, 60, 1110, 1568), 'characters/maverick-victory.png')
    put(raw['defeat'], (1200, 1600), (90, 62, 1110, 1568), 'characters/maverick-defeat.png')
    head, full = raw['head'], raw['full']
    bust = full.crop((0, 0, full.width, int(full.height * 0.62)))
    bust = bust.crop(bust.getbbox())
    put(head, (1254, 1254), (30, 10, 1224, 1254), 'portraits/maverick.png')
    face = head.crop((int(head.width * 0.12), 0, int(head.width * 0.98), int(head.height * 0.80)))      # goggles, bill and collar: what a small icon has room for
    P = 'bc/Portraits/Maverick/'
    put(bust, (768, 768), (31, 100, 737, 700), P + 'chest_up.png')
    put(full, (768, 768), (60, 60, 708, 708), P + 'full_body.png')
    put(head, (512, 512), (20, 24, 492, 488), P + 'head.png')
    put(face, (128, 128), (4, 4, 124, 124), P + 'life_icon.png')
    sil = Image.new('RGBA', full.size, (27, 57, 84, 255))
    sil.putalpha(full.getchannel('A'))
    put(sil, (512, 512), (31, 30, 481, 482), P + 'silhouette.png')
    tile = Image.new('RGBA', (384, 332))
    mask = Image.new('L', (384 * 4, 332 * 4))
    ImageDraw.Draw(mask).polygon([(4 * x, 4 * y) for x, y in ((104, 17), (280, 17), (367, 166), (280, 315), (104, 315), (18, 166))], fill=255)
    mask = mask.resize((384, 332), Image.LANCZOS)
    inside = put(face, (384, 332), (30, 30, 354, 334), None, Image.new('RGBA', (384, 332), (8, 24, 40, 255)))
    tile.paste(inside, (0, 0), mask)
    tile.save(os.path.join(KIT, P + 'roster_tile.png'))
    icon = put(face, (128, 128), (6, 5, 122, 123), 'icons/stock-maverick-base.png')
    put(face, (96, 96), (4, 2, 92, 94), 'icons/stock-maverick.png')
    lum = np.asarray(icon.convert('L'), float)[..., None] / 255
    for n, dark, light in (('jade', (0, 46, 28), (150, 255, 170)), ('cobalt', (6, 28, 92), (150, 205, 255)), ('royal', (40, 10, 84), (222, 170, 255)), ('arctic', (30, 62, 84), (236, 250, 255))):
        k = np.clip(lum * 1.5, 0, 1)
        rgb = np.array(dark) * (1 - k) + np.array(light) * k
        out = Image.fromarray(np.dstack([rgb, np.asarray(icon.getchannel('A'))]).astype(np.uint8), 'RGBA')
        out.save(os.path.join(KIT, f'icons/stock-maverick-{n}.png'))
    # his select backdrop: the pack's own, its glow turned to a bomb's orange red
    bg = Image.open(os.path.join(KIT, 'bc/Fighter_Select/Backgrounds/darwin_background.png')).convert('RGB')
    a = np.asarray(bg, float)
    glow = np.clip(a[..., 0] - a[:40, :40, 0].mean(), 0, None)[..., None]
    col = a - glow * (1, 0.1, 0.62) + glow * (1.0, 0.36, 0.10)
    Image.fromarray(np.clip(col, 0, 255).astype(np.uint8)).convert('RGBA').save(os.path.join(KIT, 'bc/Fighter_Select/Backgrounds/maverick_background.png'))


if __name__ == '__main__':
    render(*sys.argv[sys.argv.index('--') + 1:]) if '--' in sys.argv else compose(sys.argv[1])
