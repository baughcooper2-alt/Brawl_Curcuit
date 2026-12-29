"""Scourge's menu art, rendered off his model, anchor in hand (stand-ins for painted key art; swap any file for one of the same name):
  blender -b --python art.py -- <glb> <anchor glb> <work dir>     the poses, cut out
  python3 art.py <work dir>                          cropped and sized into ui/kit (portraits, icons, characters, the pack's)
And the little heads of his other looks (skins.py), after palettes.py has made its own from the portrait:
  blender -b --python art.py -- <glb> <anchor glb> <work dir>/<look> <look>     each look's
  python3 art.py <work dir> --looks                  all of them, into ui/kit/icons"""
import os
import sys

HERE = os.path.dirname(os.path.abspath(__file__))
KIT = os.path.join(HERE, '../../../BrawlCircuit/Assets/StreamingAssets/ui/kit')
# name: (clip, frame, view from (his right is -x, he faces -y), tilt of the shot, lens width in metres, looked at)
SHOTS = {
    'full': ('Scourge_Idle', 0, (-0.16, -1, 0.03), 0, 1.50, (0, -0.06, 0.58)),
    'vs': ('Scourge_Fsmash_Batter', 13, (-0.7, -0.9, 0.0), 3, 1.90, (0, -0.04, 0.78)),
    'victory': ('Scourge_Taunt_Beard', 39, (-0.2, -1, 0.0), 0, 1.45, (0, -0.02, 0.58)),
    'defeat': ('Scourge_Dizzy', 50, (-0.5, -1, -0.30), 0, 1.50, (0, -0.06, 0.55)),
    'head': ('Scourge_Idle', 0, (-0.20, -1, 0.02), 0, 0.70, None),
}


def wear(glb, look):
    """Put another look's paint on the model just loaded."""
    import bpy
    for n in ('scourge', 'scourge_extra'):
        new = bpy.data.images.load(os.path.join(os.path.dirname(os.path.abspath(glb)), 'skins', f'{n}-{look}.jpg'))
        for m in bpy.data.materials:
            for t in m.node_tree.nodes if m.node_tree else ():
                if t.type == 'TEX_IMAGE' and t.image and t.image.name.split('.')[0] == n + '_basecolor':
                    t.image = new


def render(glb, anchor, out, look=None):
    import json
    import struct
    import bpy
    import numpy as np
    from mathutils import Matrix, Vector
    bpy.ops.wm.read_factory_settings(use_empty=True)
    sc = bpy.context.scene
    sc.render.fps = 60
    bpy.ops.import_scene.gltf(filepath=glb)
    if look:
        wear(glb, look)
    arm = next(o for o in bpy.data.objects if o.type == 'ARMATURE')
    # the anchor hangs straight from handslot.r in the game: the same here, by where that bone was bound in the file
    raw = open(glb, 'rb').read()
    n = struct.unpack('<I', raw[12:16])[0]
    G = json.loads(raw[20:20 + n])
    skin = G['skins'][0]
    acc = G['accessors'][skin['inverseBindMatrices']]
    at = 28 + n + G['bufferViews'][acc['bufferView']].get('byteOffset', 0) + acc.get('byteOffset', 0)
    i = [G['nodes'][j]['name'] for j in skin['joints']].index('handslot.r')
    bind = np.linalg.inv(np.frombuffer(raw, '<f4', 16, at + 64 * i).reshape(4, 4).T)
    C = np.array([[1, 0, 0, 0], [0, 0, -1, 0], [0, 1, 0, 0], [0, 0, 0, 1.0]])                       # glTF's axes to Blender's
    slot = arm.data.bones['handslot.r'].matrix_local.inverted() @ Matrix((C @ bind @ C.T).tolist())
    before = set(bpy.data.objects)
    bpy.ops.import_scene.gltf(filepath=anchor)
    held = [(o, o.matrix_world.copy()) for o in set(bpy.data.objects) - before if o.type == 'MESH']
    for o, m in held:
        o.parent = None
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
    for e, c in ((3.0, (1, 0.95, 0.88)), (4.5, (0.65, 0.85, 1.0)), (3.0, (1.0, 0.72, 0.20))):      # key, a cool rim, a yellow one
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
        for o, m in held:
            o.matrix_world = arm.matrix_world @ arm.pose.bones['handslot.r'].matrix @ slot @ m
        d = Vector(view).normalized()
        q = (-d).to_track_quat('-Z', 'Y')
        cam.rotation_euler = q.to_euler()
        cam.rotation_euler.rotate_axis('Z', roll * 0.01745)
        at = Vector(at) if at else arm.matrix_world @ arm.pose.bones['head'].head + Vector((0, -0.03, 0.10))
        cam.location = at + d * (wide * 85 / 36)
        for o, a in zip(suns, ((-0.5, 0.7, 0.9), (0.9, 0.5, -0.9), (-1.0, 0.2, -0.8))):                       # (right, up, towards the camera)
            o.rotation_euler = (-(q @ Vector(a))).to_track_quat('-Z', 'Y').to_euler()
        sc.render.filepath = os.path.join(out, 'art_' + name + '.png')
        bpy.ops.render.render(write_still=True)


def heads(work):
    """The looks' heads, cut as his own is (palettes.py). Aurora's runs through its three colours from left to right."""
    import numpy as np
    from PIL import Image
    sys.path.insert(0, os.path.join(HERE, '../palettes'))
    from palettes import FLOW, apply, repaint, table

    def head(look):
        i = Image.open(os.path.join(work, look, 'art_head.png')).convert('RGBA')
        i = i.crop(i.getchannel('A').point(lambda v: 255 if v > 12 else 0).getbbox())
        k = min(1194 / i.width, 1244 / i.height)
        i = i.resize((round(i.width * k), round(i.height * k)), Image.LANCZOS)
        c = Image.new('RGBA', (1254, 1254))
        c.alpha_composite(i, (round(30 + (1194 - i.width) * .5), 1254 - i.height))
        return c.resize((160, 160), Image.LANCZOS)
    for look in ('albino', 'blue-ring', 'admiral', 'aurora'):
        i = head(look)
        if look == 'aurora':
            f = FLOW['scourge', look]
            a = [np.asarray(q).astype(float) for q in (i, *(apply(table(lambda c, k=k: repaint(c, f['parts'], k)), i) for _, k in f['stops']))]
            x = np.clip((np.arange(160)[None, :] + .35 * np.arange(160)[:, None] - 28) / 160, 0, 1)[..., None] * 2
            i = Image.fromarray((a[0] * np.clip(1 - x, 0, 1) + a[1] * (1 - np.abs(x - 1)) + a[2] * np.clip(x - 1, 0, 1)).round().astype(np.uint8), 'RGBA')
        i.save(os.path.join(KIT, 'icons', f'stock-scourge-{look}.png'))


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

    put(raw['full'], (1536, 1024), (330, 20, 1206, 1000), 'characters/scourge-full.png')
    put(raw['vs'], (1920, 1080), (300, 24, 1700, 1056), 'characters/scourge-vs.png')
    put(raw['victory'], (1200, 1600), (90, 60, 1110, 1568), 'characters/scourge-victory.png')
    put(raw['defeat'], (1200, 1600), (90, 62, 1110, 1568), 'characters/scourge-defeat.png')
    head, full = raw['head'], raw['full']
    bust = full.crop((0, 0, full.width, int(full.height * 0.60)))
    bust = bust.crop(bust.getbbox())
    put(head, (1254, 1254), (30, 10, 1224, 1254), 'portraits/scourge.png')
    face = head.crop((int(head.width * 0.12), 0, int(head.width * 0.86), int(head.height * 0.90)))      # hat, face and tendrils: what a small icon has room for
    P = 'bc/Portraits/Scourge/'
    put(bust, (768, 768), (31, 100, 737, 700), P + 'chest_up.png')
    put(full, (768, 768), (60, 60, 708, 708), P + 'full_body.png')
    put(head, (512, 512), (20, 24, 492, 488), P + 'head.png')
    put(face, (128, 128), (2, 3, 126, 126), P + 'life_icon.png')
    sil = Image.new('RGBA', full.size, (27, 57, 84, 255))
    sil.putalpha(full.getchannel('A'))
    put(sil, (512, 512), (31, 30, 481, 482), P + 'silhouette.png')
    tile = Image.new('RGBA', (384, 332))
    mask = Image.new('L', (384 * 4, 332 * 4))
    ImageDraw.Draw(mask).polygon([(4 * x, 4 * y) for x, y in ((104, 17), (280, 17), (367, 166), (280, 315), (104, 315), (18, 166))], fill=255)
    mask = mask.resize((384, 332), Image.LANCZOS)
    inside = put(face, (384, 332), (22, 20, 362, 336), None, Image.new('RGBA', (384, 332), (8, 24, 40, 255)))
    tile.paste(inside, (0, 0), mask)
    tile.save(os.path.join(KIT, P + 'roster_tile.png'))
    icon = put(face, (128, 128), (3, 4, 125, 125), 'icons/stock-scourge-base.png')
    put(face, (96, 96), (2, 2, 94, 94), 'icons/stock-scourge.png')
    lum = np.asarray(icon.convert('L'), float)[..., None] / 255
    for n, dark, light in (('jade', (0, 46, 28), (150, 255, 170)), ('cobalt', (6, 28, 92), (150, 205, 255)), ('royal', (40, 10, 84), (222, 170, 255)), ('arctic', (30, 62, 84), (236, 250, 255))):
        k = np.clip(lum * 1.5, 0, 1)
        rgb = np.array(dark) * (1 - k) + np.array(light) * k
        out = Image.fromarray(np.dstack([rgb, np.asarray(icon.getchannel('A'))]).astype(np.uint8), 'RGBA')
        out.save(os.path.join(KIT, f'icons/stock-scourge-{n}.png'))
    # his select backdrop: the pack's own, its glow turned deep yellow
    bg = Image.open(os.path.join(KIT, 'bc/Fighter_Select/Backgrounds/darwin_background.png')).convert('RGB')
    a = np.asarray(bg, float)
    glow = np.clip(a[..., 0] - a[:40, :40, 0].mean(), 0, None)[..., None]
    col = a - glow * (0.4, 1.0, 1.0) + glow * (0.75, 1.42, -0.35)
    Image.fromarray(np.clip(col, 0, 255).astype(np.uint8)).convert('RGBA').save(os.path.join(KIT, 'bc/Fighter_Select/Backgrounds/scourge_background.png'))


if __name__ == '__main__':
    if '--' in sys.argv:
        args = sys.argv[sys.argv.index('--') + 1:]
        if len(args) > 3:
            SHOTS = {'head': SHOTS['head']}
        render(*args[:4])
    else:
        (heads if '--looks' in sys.argv else compose)(sys.argv[1])
