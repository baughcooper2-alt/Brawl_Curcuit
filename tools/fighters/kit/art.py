"""Menu art for a fighter, rendered off the finished model. Their own art.py holds SHOTS and calls main():

  cd tools/fighters/<fighter>; blender -b --python art.py -- <glb> <work dir>     the poses, cut out
  python art.py <work dir>                                                       cropped and sized into ui/kit

SHOTS: name -> (clip, frame, view from (his right is -x, he faces -y), tilt of the shot, lens width in metres, looked at).
A shot looked at None is of the head: aim (metres off the head bone) says where."""
import os
import sys

HERE = os.path.dirname(os.path.abspath(__file__))
KIT = os.path.join(HERE, '../../../BrawlCircuit/Assets/StreamingAssets/ui/kit')


def render(glb, out, who, SHOTS, aim=(-0.015, -0.03, 0.115), rims=((0.65, 0.85, 1.0), (0.45, 1.0, 0.55)), hide=()):
    import bpy
    from mathutils import Vector
    sys.path.insert(0, HERE)
    import wear
    bpy.ops.wm.read_factory_settings(use_empty=True)
    sc = bpy.context.scene
    sc.render.fps = 60
    bpy.ops.import_scene.gltf(filepath=glb)
    for o in bpy.data.objects:
        if o.name.startswith(('Icosphere', *hide)):
            o.hide_render = True
    arm = next(o for o in bpy.data.objects if o.type == 'ARMATURE')
    sc.render.engine = 'BLENDER_EEVEE'
    sc.eevee.taa_render_samples = 32
    sc.view_settings.view_transform = 'Standard'
    sc.render.film_transparent = True
    sc.world = bpy.data.worlds.new('w')
    sc.world.use_nodes = True
    sc.world.node_tree.nodes['Background'].inputs[0].default_value = (0.42, 0.44, 0.50, 1)
    cam = bpy.data.objects.new('c', bpy.data.cameras.new('c'))
    cam.data.lens = 85
    sc.collection.objects.link(cam)
    sc.camera = cam
    suns = []
    for e, c in ((3.0, (1, 0.95, 0.88)), (4.5, rims[0]), (3.0, rims[1])):
        l = bpy.data.lights.new('l', 'SUN')
        l.energy, l.color, l.angle = e, c, 0.15
        o = bpy.data.objects.new('l', l)
        sc.collection.objects.link(o)
        suns.append(o)
    sc.render.resolution_x = sc.render.resolution_y = 1600
    for name, (clip, f, view, roll, wide, at) in SHOTS.items():
        act = bpy.data.actions[clip]
        arm.animation_data.action = act
        if act.slots:
            arm.animation_data.action_slot = act.slots[0]
        sc.frame_set(f)
        wear.wear(arm, glb, who, name)
        d = Vector(view).normalized()
        q = (-d).to_track_quat('-Z', 'Y')
        cam.rotation_euler = q.to_euler()
        cam.rotation_euler.rotate_axis('Z', roll * 0.01745)
        at = Vector(at) if at else arm.matrix_world @ arm.pose.bones['head'].head + Vector(aim)
        cam.location = at + d * (wide * 85 / 36)
        for o, a in zip(suns, ((-0.5, 0.7, 0.9), (0.9, 0.5, -0.9), (-1.0, 0.2, -0.8))):
            o.rotation_euler = (-(q @ Vector(a))).to_track_quat('-Z', 'Y').to_euler()
        sc.render.filepath = os.path.join(os.path.abspath(out), 'art_' + name + '.png')
        bpy.ops.render.render(write_still=True)


def compose(work, who, folder, SHOTS, glow, portrait=True):
    """glow: the select backdrop's light, (red, green, blue) shares of the pack's own."""
    import numpy as np
    from PIL import Image, ImageDraw
    raw = {}
    for n in SHOTS:
        i = Image.open(os.path.join(work, 'art_' + n + '.png')).convert('RGBA')
        raw[n] = i.crop(i.getchannel('A').point(lambda v: 255 if v > 12 else 0).getbbox())

    def put(img, size, box, name, base=None, anchor=(0.5, 1.0)):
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

    put(raw['full'], (1536, 1024), (250, 20, 1286, 1000), f'characters/{who}-full.png')
    put(raw['vs'], (1920, 1080), (300, 24, 1700, 1056), f'characters/{who}-vs.png')
    put(raw['victory'], (1200, 1600), (60, 60, 1140, 1568), f'characters/{who}-victory.png')
    put(raw['defeat'], (1200, 1600), (60, 62, 1140, 1568), f'characters/{who}-defeat.png')
    head, full = raw['head'], raw['full']
    bust = full.crop((0, 0, full.width, int(full.height * 0.62)))
    bust = bust.crop(bust.getbbox())
    P = f'bc/Portraits/{folder}/'
    if portrait:
        put(head, (1254, 1254), (30, 10, 1224, 1254), f'portraits/{who}.png')
    put(bust, (768, 768), (31, 100, 737, 700), P + 'chest_up.png')
    put(full, (768, 768), (60, 60, 708, 708), P + 'full_body.png')
    put(head, (512, 512), (20, 24, 492, 488), P + 'head.png')
    put(head, (128, 128), (4, 4, 124, 124), P + 'life_icon.png')
    sil = Image.new('RGBA', full.size, (27, 57, 84, 255))
    sil.putalpha(full.getchannel('A'))
    put(sil, (512, 512), (31, 30, 481, 482), P + 'silhouette.png')
    tile = Image.new('RGBA', (384, 332))
    mask = Image.new('L', (384 * 4, 332 * 4))
    ImageDraw.Draw(mask).polygon([(4 * x, 4 * y) for x, y in ((104, 17), (280, 17), (367, 166), (280, 315), (104, 315), (18, 166))], fill=255)
    mask = mask.resize((384, 332), Image.LANCZOS)
    tile.paste(put(head, (384, 332), (54, 26, 330, 334), None, Image.new('RGBA', (384, 332), (8, 24, 40, 255))), (0, 0), mask)
    tile.save(os.path.join(KIT, P + 'roster_tile.png'))
    icon = put(head, (128, 128), (6, 5, 122, 123), f'icons/stock-{who}-base.png')
    put(head, (96, 96), (4, 2, 92, 94), f'icons/stock-{who}.png')
    lum = np.asarray(icon.convert('L'), float)[..., None] / 255
    for n, dark, light in (('jade', (0, 46, 28), (150, 255, 170)), ('cobalt', (6, 28, 92), (150, 205, 255)), ('royal', (40, 10, 84), (222, 170, 255)), ('arctic', (30, 62, 84), (236, 250, 255))):
        k = np.clip(lum * 1.5, 0, 1)
        c = np.array(dark) * (1 - k) + np.array(light) * k
        Image.fromarray(np.dstack([c, np.asarray(icon.getchannel('A'))]).astype(np.uint8), 'RGBA').save(os.path.join(KIT, f'icons/stock-{who}-{n}.png'))
    bg = Image.open(os.path.join(KIT, 'bc/Fighter_Select/Backgrounds/darwin_background.png')).convert('RGB')
    a = np.asarray(bg, float)
    g = np.clip(a[..., 0] - a[:40, :40, 0].mean(), 0, None)[..., None]
    col = a - g * (0.4, 1.0, 1.0) + g * glow
    Image.fromarray(np.clip(col, 0, 255).astype(np.uint8)).convert('RGBA').save(os.path.join(KIT, f'bc/Fighter_Select/Backgrounds/{who}_background.png'))
    metas()


def metas():
    """Unity's note beside every new file (the owner's editor is often open, so nothing else writes them)."""
    import uuid
    for d, ds, fs in os.walk(KIT):
        for n in ds + fs:
            p = os.path.join(d, n)
            if n.endswith('.meta') or os.path.exists(p + '.meta'):
                continue
            open(p + '.meta', 'w', newline='\n').write(f'fileFormatVersion: 2\nguid: {uuid.uuid4().hex}\n' + ('folderAsset: yes\n' if os.path.isdir(p) else '') + 'DefaultImporter:\n  externalObjects: {}\n  userData: \n  assetBundleName: \n  assetBundleVariant: \n')
            print('meta', p[len(KIT) + 1:])


def main(who, folder, SHOTS, glow, portrait=True, **k):
    if '--' in sys.argv:
        render(*sys.argv[sys.argv.index('--') + 1:][:2], who, SHOTS, **k)
    else:
        compose(sys.argv[1], who, folder, SHOTS, glow, portrait)
