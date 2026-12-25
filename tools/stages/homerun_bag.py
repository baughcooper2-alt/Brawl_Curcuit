"""Home-Run's punching bag: blender -b --python tools/stages/homerun_bag.py -- <models/bag.glb>
A stitched canvas drum, a gold band round its middle with a navy bolt on each of its four sides, leather round both ends."""
import os
import sys

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, os.path.join(HERE, 'places'))
import bpy  # noqa: E402

bpy.ops.wm.read_factory_settings(use_empty=True)
from kit import *  # noqa: E402,F401,F403

H_, R_ = 1.9, .62
CANVAS, GOLD, NAVY, LEATHER = K(240, 232, 214), K(255, 176, 28), K(18, 34, 82), K(158, 84, 34)
BOLT = [(.03, .33), (-.20, -.05), (-.03, -.05), (-.08, -.33), (.20, .07), (.03, .07), (.13, .33)]


def radius(z):
    t = z / H_
    return R_ * (.90 + .13 * np.sin(np.pi * np.clip(t, 0, 1)) ** .8)


st = Set()
F = Field((-.8, -.8, -.06), (.8, .8, H_ + .06), .013)
F.add(Shape(lambda p: smax(np.hypot(p[:, 0], p[:, 1]) - radius(p[:, 2]) - .010 * np.sin(np.arctan2(p[:, 1], p[:, 0]) * 5 + 2 * p[:, 2]), np.abs(p[:, 2] - H_ / 2) - H_ / 2, .09).astype(np.float32), A(-.75, -.75, -.03), A(.75, .75, H_ + .03)))
for z in (.17, H_ - .17):                                                   # a rope sewn in near each end
    F.add(Shape(lambda p, z=z: np.hypot(np.hypot(p[:, 0], p[:, 1]) - radius(z) - .006, p[:, 2] - z).astype(np.float32) - .026, A(-.75, -.75, z - .05), A(.75, .75, z + .05)), .012)
for i in range(4):                                                          # the seams between the bolts
    a = np.pi / 4 + i * np.pi / 2
    d = A(np.cos(a), np.sin(a), 0)
    F.cut(rod(d * (radius(.9) + .035) + A(0, 0, .22), d * (radius(.9) + .035) + A(0, 0, H_ - .22), .022), .01)


def inside(u, v, poly):
    hit = np.zeros(len(u), bool)
    for (x0, y0), (x1, y1) in zip(poly, poly[1:] + poly[:1]):
        cross = (y0 > v) != (y1 > v)
        with np.errstate(divide='ignore', invalid='ignore'):
            hit ^= cross & (u < (x1 - x0) * (v - y0) / (y1 - y0 if y1 != y0 else 1) + x0)
    return hit


def col(p, n):
    x, y, z = p.T
    a = np.arctan2(y, x)
    r = np.hypot(x, y)
    w, g, t = fbm(p * 4, 3, 4), fbm(p * 34, 5, 3), fbm(p * [60, 60, 14], 8, 2)
    c = CANVAS * (.80 + .26 * w + .14 * (g - .5) + .12 * (t - .5))[:, None]
    da = np.mod(a + np.pi / 4, np.pi / 2) - np.pi / 4
    v = z - H_ / 2
    ink = smooth(.36, .48, fbm(p * 15, 11, 3) + .19) * (r > .4)
    wear = (.86 + .28 * w)[:, None]
    c = mix(c, GOLD * wear, smooth(.475, .465, np.abs(v)) * ink)
    c = mix(c, NAVY * wear, np.maximum(inside(da * R_, v, BOLT) * 1.0, smooth(.475, .465, np.abs(v)) * smooth(.415, .425, np.abs(v))) * ink)
    for zz in (.17, H_ - .17):
        rope = np.maximum(smooth(.012, .022, r - radius(z)) * smooth(.13, .11, np.abs(z - zz)), smooth(-.02, .02, (zz - z) * (1 if zz < 1 else -1)) * (r > .3))
        c = mix(c, LEATHER * (.7 + .6 * w)[:, None], rope)
    c = mix(c, K(190, 176, 150) * (.7 + .5 * w)[:, None], (np.abs(n[:, 2]) > .8) * 1.0)
    return c


sculpt(st, 'bag', [('Bag', F, 9000, col, dict(e=.02, seed=3, crease=.7, chip=.25, bump=.004, wet=.88))], 1024, .05)
st.write(sys.argv[sys.argv.index('--') + 1])
