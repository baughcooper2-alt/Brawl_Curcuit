"""Cuts his decals out of the owner's key art, straightened: python3 trace.py <key art>. Each PNG: red = where the decal is,
green = how light its paint is there. (Run once; the PNGs are what the build reads.)"""
import os
import sys

import numpy as np
from PIL import Image, ImageDraw, ImageFilter

HERE = os.path.dirname(os.path.abspath(__file__))
art = Image.open(sys.argv[1]).convert('RGB')


def straight(src, w, h):
    """The art's quad src (top left, top right, bottom right, bottom left) as a w x h picture."""
    rows, rhs = [], []
    for (x, y), (u, v) in zip([(0, 0), (w, 0), (w, h), (0, h)], src):
        rows += [[x, y, 1, 0, 0, 0, -u * x, -u * y], [0, 0, 0, x, y, 1, -v * x, -v * y]]
        rhs += [u, v]
    return art.transform((w, h), Image.PERSPECTIVE, np.linalg.solve(np.array(rows, float), np.array(rhs, float)), Image.BICUBIC)


def cut(im, lo, hi, keep=None, blue=0.40):
    """Pale paint on dark cloth; gold (little blue in it) doesn't count. keep: polygons the decal is inside of."""
    a = np.asarray(im.filter(ImageFilter.GaussianBlur(1.6)), float)
    lum = a @ [0.35, 0.45, 0.20]
    ok = (a[..., 2] / np.maximum(1, a[..., 0]) > blue).astype(float)
    m = np.clip((lum - lo) / (hi - lo), 0, 1) * ok
    if keep:
        k = Image.new('L', im.size, 0)
        for poly in keep:
            ImageDraw.Draw(k).polygon(poly, fill=255)
        m = m * (np.asarray(k) > 0)
    m = Image.fromarray((m * 255).astype(np.uint8)).filter(ImageFilter.MedianFilter(7)).filter(ImageFilter.GaussianBlur(2.2))
    m = np.clip((np.asarray(m, float) / 255 - 0.5) * 3.2 + 0.5, 0, 1)
    t = np.clip((np.asarray(im.filter(ImageFilter.GaussianBlur(2.5)), float) @ [0.35, 0.45, 0.20] - 95) / 110, 0, 1)
    return Image.fromarray((np.stack([m, t, 0 * m], 2) * 255).astype(np.uint8))


# the coat's front panel: right edge along its gold front edge, bottom at its gold hem
p = straight([(545, 800), (722, 800), (700, 1130), (395, 985)], 1040, 1280)
cut(p, 78, 112, [[(0, 470), (300, 440), (700, 600), (690, 780), (900, 800), (905, 900), (958, 1216), (700, 1216), (560, 1080), (440, 990), (300, 930), (0, 872)]]).save(os.path.join(HERE, 'waves.png'))
# the hat's octopus skull, stood upright
e = art.crop((700, 85, 836, 215)).resize((1088, 1040), Image.LANCZOS).rotate(17, Image.BICUBIC, center=(576, 520))
cut(e, 105, 150, [[(110, 225), (880, 225), (900, 960), (110, 960)]]).crop((222, 215, 877, 845)).save(os.path.join(HERE, 'skull.png'))
