"""Builds the menus' 3D sets: blender -b --python build.py -- <arena|podium|hall|a room's name> <out.glb> <art folder> [quick]"""
import os
import sys

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, HERE)
import bpy  # noqa: E402

bpy.ops.wm.read_factory_settings(use_empty=True)
import arena  # noqa: E402
from arena import *  # noqa: E402,F401,F403

what, out, art, *rest = sys.argv[sys.argv.index('--') + 1:]
quick = 'quick' in rest
kit.QUICK = quick
st = Set()
pic = lambda n: open(os.path.join(art, n), 'rb').read()
M = {'cyan': st.material('glow_cyan', (1, 1, 1)), 'gold': st.material('glow_gold', (1, 1, 1)), 'ring': st.material('glow_ring', (1, 1, 1)), 'warm': st.material('glow_warmwhite', (1, .93, .80))}


def lit(st):
    """The glow in a gate, and the boxes' windows with people at the glass (as ../arena/build.py)."""
    y, x = np.mgrid[:64, :256] / np.array([64., 256.])[:, None, None]
    door = np.stack([.98 - .55 * (1 - y), .62 - .44 * (1 - y), .28 - .20 * (1 - y)], 2) * (.35 + .65 * np.sin(np.pi * x) ** .6)[..., None]
    w = np.array([(1.0, .74, .40), (.92, .60, .30), (.62, .72, .92), (1.0, .82, .56)])[(x * 4).astype(int)] * (.62 + .38 * y[..., None])
    for i in range(26):
        g = np.random.default_rng(i)
        a, k = g.random(), g.uniform(.72, .92)
        top = .50 + g.uniform(-.04, .06)
        w[(np.hypot((x - a) * 256 / 64 * k, y - top) < .055) | ((np.abs(x - a) * 4 * k < .085) & (y > top + .05))] *= .34
    return st.material('glow_door', maps=[jpeg(door)]), st.material('glow_window', maps=[jpeg(w)])


if what == 'arena':
    for k, n, b in (('ads', 'glow_ads', 'ads.jpg'), ('ribbon', 'glow_ribbon', 'ribbon.jpg'), ('banner', 'banners', 'banners.jpg')):
        M[k] = st.material(n, maps=[pic(b)])
    M['door'], M['window'] = lit(st)
    for s in 'abcd':
        M['crowd_' + s] = st.material('CrowdRow_' + s, maps=[jpeg(np.full((8, 8, 3), .5))], cut=True)
    bowl.SLICES = range(-16, 17)                                            # all the way round but the passage's mouth
    bowl.FAR = [k for k in bowl.SLICES if abs(k) > 9]                       # behind every camera but the one turning to a room
    bowl.bowl(st, M, True)
    bowl.gates(st, M, quick)
    bowl.crowd(st, M)
    shrink(st)
    floors(st, M, quick)
elif what == 'podium':
    podium(st, M, quick)
elif what == 'hall':
    M['banner'] = st.material('banners', maps=[pic('banners.jpg')])
    hall(st, M, pic, -12.6 * MET, -26 * MET, 5.2 * MET, 3.6 * MET)
else:
    import rooms
    rooms.build(what, st, M, pic, quick)
used = sorted({p[0] for ps in st.meshes.values() for p in ps})              # (only the materials something wears)
at = {m: i for i, m in enumerate(used)}
st.mats = [st.mats[m] for m in used]
st.meshes = {k: [(at[p[0]], *p[1:]) for p in ps] for k, ps in st.meshes.items()}
st.write(out)
