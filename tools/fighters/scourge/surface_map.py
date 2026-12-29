"""What lies under every texel of his textures: which painter, where on him, which way it faces, how far from a hard edge and how much sky it sees.
skins.py paints his other looks from it, on the installed model's own texture layout. It builds him once more to find out (a few minutes):

    blender -b --python surface_map.py -- <folder>        # writes scourge.npz and scourge_extra.npz there, and the textures it built, to compare
"""
import os
import sys

import numpy as np

HERE = os.path.dirname(os.path.abspath(__file__))
os.chdir(HERE)
sys.path[:0] = [HERE, os.path.join(HERE, '../kit')]
import finish  # noqa: E402
import paint  # noqa: E402

folder = os.path.abspath(sys.argv[sys.argv.index('--') + 1])
os.makedirs(folder, exist_ok=True)
sys.argv = [*sys.argv[:sys.argv.index('--') + 1], os.path.join(folder, 'scourge.blend')]
raster, calls = finish.rasterize, []


def rasterize(uvs, at, tag):
    calls.clear()
    out = raster(uvs, at, tag)
    calls.append(out)
    return out


def noted(kind, painter):
    def run(p, n, *more):
        calls.append((kind, len(p), more[0] if more else np.ones(len(p))))
        return painter(p, n, *more)
    return run


save = finish.save


def saved(img, name, to, data):
    if name.endswith('_basecolor'):
        px, py, val, tg, _ = calls[0]
        kinds, near, at = [], np.ones(len(px)), {}
        for kind, n, e in calls[1:]:
            if kind not in kinds:
                kinds.append(kind)
                at[kind] = (np.nonzero(tg == len(kinds) - 1)[0], 0)
            ids, s = at[kind]
            near[ids[s:s + n]] = e
            at[kind] = ids, s + n
        np.savez(os.path.join(folder, name[:-len('_basecolor')] + '.npz'), px=px, py=py, val=val.astype(np.float32), tag=tg, near=near.astype(np.float32), kinds=kinds, size=finish.SIZE)
    return save(img, name, to, data)


finish.rasterize, finish.save = rasterize, saved
paint.PAINT = {k: noted(k, f) for k, f in paint.PAINT.items()}
exec(compile(open('../kit/build.py').read(), '../kit/build.py', 'exec'), {'__name__': '__main__', '__file__': os.path.abspath('../kit/build.py')})
