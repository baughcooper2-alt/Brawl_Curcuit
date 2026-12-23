"""Builds one of the six places: blender -b --python build.py -- <place> <out.glb> <art folder> [part,part|all] [quick]"""
import importlib
import json
import os
import sys

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, HERE)
import bpy  # noqa: E402

bpy.ops.wm.read_factory_settings(use_empty=True)
import kit  # noqa: E402

name, out, art, *rest = sys.argv[sys.argv.index('--') + 1:]
kit.QUICK = 'quick' in rest
want = rest[0].split(',') if rest and rest[0] not in ('all', 'quick') else None
stage = json.load(open(os.path.join(HERE, '../../../BrawlCircuit/Assets/StreamingAssets/data/stages', name + '.json'), encoding='utf8'))
place = importlib.import_module(name)
st, cr = kit.Set(), kit.Crowd()
pic = lambda n: open(os.path.join(art, name + '_' + n), 'rb').read()
M = place.materials(st, pic)
for f in place.PARTS:
    if want is None or f.__name__ in want:
        print('building', f.__name__, flush=True)
        f(st, M, cr, stage)
if cr.at:
    cr.people(st, name)
st.write(out)
