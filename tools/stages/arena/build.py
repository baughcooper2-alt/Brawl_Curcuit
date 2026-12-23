"""Builds the Brawl Circuit Arena: blender -b --python build.py -- <out.glb> <art folder> [part,part|all] [quick]"""
import os
import sys

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import bpy  # noqa: E402

bpy.ops.wm.read_factory_settings(use_empty=True)
from stagekit import Set  # noqa: E402
import bowl  # noqa: E402
import deck  # noqa: E402
from stagekit import jpeg, load, np  # noqa: E402

out, art, *rest = sys.argv[sys.argv.index('--') + 1:]
parts = rest[0] if rest else 'all'
quick = 'quick' in rest
st = Set()
M = {'cyan': st.material('glow_cyan', deck.CYAN), 'gold': st.material('glow_gold', deck.GOLD), 'warm': st.material('glow_warmwhite', (1, .93, .80))}
pic = lambda n: open(os.path.join(art, n), 'rb').read()
logo = load(os.path.join(os.path.dirname(os.path.abspath(__file__)), '../arena_v2/bcsn_display_logo.png'))[:, 60:-60, :3]
for k, n, b in (('ads', 'glow_ads', pic('ads.jpg')), ('ribbon', 'glow_ribbon', pic('ribbon.jpg')), ('display', 'glow_display', jpeg(logo, 92)), ('banner', 'banners', pic('banners.jpg'))):
    M[k] = st.material(n, maps=[b])
y, x = np.mgrid[:64, :256] / np.array([64., 256.])[:, None, None]
M['door'] = st.material('glow_door', maps=[jpeg(np.stack([.98 - .55 * (1 - y), .62 - .44 * (1 - y), .28 - .20 * (1 - y)], 2) * (.35 + .65 * np.sin(np.pi * x) ** .6)[..., None])])
c = (x * 4).astype(int)
w = np.array([(1.0, .74, .40), (.92, .60, .30), (.62, .72, .92), (1.0, .82, .56)])[c] * (.62 + .38 * y[..., None])
for i in range(26):                                                                        # people at the glass
    g = np.random.default_rng(i)
    a, k = g.random(), g.uniform(.72, .92)
    top = .50 + g.uniform(-.04, .06)
    w[(np.hypot((x - a) * 256 / 64 * k, y - top) < .055) | ((np.abs(x - a) * 4 * k < .085) & (y > top + .05))] *= .34
M['window'] = st.material('glow_window', maps=[jpeg(w)])
for s in 'abcd':
    M['crowd_' + s] = st.material('CrowdRow_' + s, maps=[jpeg(np.full((8, 8, 3), .5))], cut=True)
want = lambda p: parts == 'all' or p in parts.split(',')
if want('deck'):
    deck.main_deck(st, M, quick)
if want('plat'):
    deck.platforms(st, M, quick)
for n in ('bowl', 'screen', 'gates', 'legs', 'floor'):
    if want(n):
        getattr(bowl, n)(st, M, quick)
if want('crowd'):
    bowl.crowd(st, M)
st.write(out)
