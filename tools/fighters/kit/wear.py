"""Expressions for rendered pictures (portraits, icons, the VS and results art): Blender side. wear(armature, glb, who, picture)
after the frame is set. Keys as in faces.py: jaw, lidu, lidd, look, lookup in degrees; the rest are face.py's shapes."""
import math
import os
import sys

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
LOSE = dict(browSad=1.1, lidu=30, lidd=10, lookup=-10)
LOOKS = {
    'kaiser': dict(full=dict(browDown=.5, lipUp=.35), head=dict(jaw=7, browDown=.85, lipUp=.9, lipDown=.4, lidd=6), vs=dict(jaw=30, browDown=1, lipUp=.7, lipDown=.5, cheek=.3),
                   victory=dict(jaw=9, smile=1, cheek=.4, browUp=.25, lipUp=.2), defeat=dict(LOSE, frown=1, jaw=5)),
    'grudge': dict(full=dict(browDown=.7, lipUp=.6, lipDown=.3, jaw=5), head=dict(browDown=.9, lipUp=.9, lipDown=.5, jaw=9), vs=dict(jaw=28, browDown=1, lipUp=.8, lipDown=.5, cheek=.4),
                   victory=dict(jaw=14, smile=1, browCock=.9, cheek=.4), defeat=dict(LOSE, frown=1, jaw=6)),
    'darwin': dict(full=dict(browCock=.7, smile=.2), head=dict(browCock=.8, browDown=.2, smile=.3), vs=dict(jaw=17, browDown=.9, lipUp=.3, lipDown=.4),
                   victory=dict(jaw=14, smile=.6, browUp=.35, cheek=.5), defeat=dict(LOSE, browSad=1.2, frown=2.4, shut=.9)),
    'koko': dict(full=dict(browCock=.9, smile=.3), head=dict(browCock=1, smile=.4, jaw=5), vs=dict(jaw=24, browDown=.9, lipUp=.3, lipDown=.4),
                 victory=dict(jaw=20, smile=.6, browUp=.5, cheek=.4), defeat=dict(LOSE, browSad=1.2, frown=2.4, shut=.8)),
    'echo': dict(full=dict(browCock=.8, smile=.5), head=dict(browCock=.9, smile=.7, jaw=8), vs=dict(jaw=34, browDown=.9, lipUp=.6, lipDown=.5),
                 victory=dict(jaw=24, smile=.9, browUp=.3, cheek=.3), defeat=dict(LOSE, browSad=1.2, frown=2.1)),
    'kroakus': dict(full=dict(browDown=.5, lidu=14, smile=.25), head=dict(browDown=.7, browCock=.6, lidu=13, smile=.4), vs=dict(jaw=16, browDown=1.1, lipUp=.5, lipDown=.4, cheek=.3),
                    victory=dict(smile=1, browCock=.9, cheek=.5, lidu=16), defeat=dict(LOSE, browSad=1.3, frown=1.6, lidu=34)),
    'briggs': dict(full=dict(browDown=.4, browCock=.6, smile=.4), head=dict(browDown=.4, browCock=.8, smile=.7, cheek=.3), vs=dict(jaw=12, browDown=1.1, lipUp=.4, cheek=.3),
                   victory=dict(jaw=12, smile=1, browUp=.6, cheek=.6), defeat=dict(LOSE, browSad=1.4, frown=1.6, lidu=26)),
    'maverick': dict(full={}, head={}, vs=dict(browDown=.4), victory={}, defeat=dict(lidu=18)),
    'jackpot': dict(full=dict(smile=.7, browCock=.8, lidu=16), head=dict(smile=.8, browCock=.9, browDown=.3, lidu=13), vs=dict(jaw=17, browDown=1, lipUp=.6, lipDown=.3, cheek=.3),
                    victory=dict(smile=1, browCock=.9, cheek=.5, lidu=22, jaw=4), defeat=dict(LOSE, browSad=1.3, frown=1.6, lidu=20)),
    'kurenai': dict(full=dict(browDown=.35, smile=.3, lidu=17), head=dict(browDown=.6, browCock=.5, smile=.45, lidu=18), vs=dict(jaw=12, browDown=1.1, lipUp=.7, lipDown=.35, cheek=.4, lidu=10),
                    victory=dict(smile=.7, browCock=.6, lidu=26), defeat=dict(LOSE, browSad=1.3, frown=2.8, lidu=26)),
    'morana': dict(full=dict(browDown=.4), head=dict(browDown=.5, lidu=5), vs=dict(browDown=.9, lidd=6), victory=dict(browDown=.2, lidu=10), defeat=dict(browSad=.6, lidu=28, lidd=8)),      # (what shows of her through the mask's glass)
    'finn': dict(full=dict(jaw=12, smile=1, browUp=.4, cheek=.3), head=dict(jaw=15, smile=1.1, browUp=.5, cheek=.4), vs=dict(browDown=.5, cheek=.3, iris=.4),
                 victory=dict(jaw=26, smile=1, browUp=.6, cheek=.5), defeat=dict(LOSE, browSad=1.3, frown=1.4)),
    'cairn': dict(full=dict(browDown=.3), head=dict(browDown=.45, frown=.2, lidu=6), vs=dict(jaw=24, browDown=1.1, lipDown=.4, cheek=.6),
                  victory=dict(jaw=26, browDown=1, lipDown=.4, cheek=.5), defeat=dict(browSad=.9, frown=.9, lidu=32, lidd=8, jaw=6)),
    'maverick': dict(full=dict(), head=dict(), vs=dict(browDown=.8, cheek=.4), victory=dict(cheek=.5, browCock=.6), defeat=dict(browSad=1.1, lidu=24, lidd=6)),      # (his sculpted face, determined and half smiling, is the one the owner wants seen)
}


def wear(arm, glb, who, picture):
    import bpy
    from mathutils import Matrix, Vector
    from graft import Glb
    keys = LOOKS[who][picture]
    for o in bpy.data.objects:
        if o.type == 'MESH' and o.data.shape_keys:
            for k in o.data.shape_keys.key_blocks[1:]:
                k.slider_max = 5
                k.value = keys.get(k.name, 0)
    rest = Glb(glb).joints()
    for b in arm.pose.bones:                                     # (the last picture's off again: no clip moves these)
        if b.name.split('.')[0] in ('lidu', 'lidd', 'ball') or b.name == 'jaw' and not moved(arm, 'jaw'):
            b.matrix_basis = Matrix()
    bpy.context.view_layer.update()

    def turn(name, axis, deg):
        if not deg or name not in arm.pose.bones:
            return
        b = arm.pose.bones[name]
        p = b.parent
        D = (p.matrix @ p.bone.matrix_local.inverted()).to_3x3()       # how far the head has turned from rest
        at = b.matrix.translation.copy()
        b.matrix = Matrix.Translation(at) @ Matrix.Rotation(math.radians(deg), 4, (D @ axis).normalized()) @ Matrix.Translation(-at) @ b.matrix
        bpy.context.view_layer.update()
    turn('jaw', Vector((1, 0, 0)), keys.get('jaw', 0))
    for s in '.l', '.r':
        for n, k in (('lidu', 1), ('lidd', -1)):
            x = rest[n + s][:3, 0]
            turn(n + s, Vector((x[0], -x[2], x[1])), k * keys.get(n, 0))
        turn('ball' + s, Vector((1, 0, 0)), -keys.get('lookup', 0))
        turn('ball' + s, Vector((0, 0, 1)), keys.get('look', 0))


def moved(arm, bone):
    a = arm.animation_data.action
    try:
        curves = a.fcurves
    except AttributeError:
        curves = [c for l in a.layers for s in l.strips for b in s.channelbags for c in b.fcurves]
    return any('"' + bone + '"' in c.data_path for c in curves)
