"""Moves one band of colours in the effect sheets to another, keeping how bright and how strong each pixel is.
python recolour.py <from hue 0..1> <to hue 0..1> <new hue 0..1> <png>...    (Darwin's teal and blue -> purple: .40 .70 .76)
Run it once: the new hue should lie outside the band, so a second run changes nothing."""
import sys
import numpy as np
from PIL import Image

lo, hi, new = map(float, sys.argv[1:4])
for f in sys.argv[4:]:
    im = Image.open(f).convert('RGBA')
    a = np.asarray(im)[..., 3:]
    hsv = np.asarray(im.convert('RGB').convert('HSV')).copy()
    h = hsv[..., 0] / 255.
    m = (h >= lo) & (h <= hi) & (hsv[..., 1] > 12)
    if not m.any():
        continue
    hsv[..., 0] = np.where(m, np.uint8(round(new * 255)), hsv[..., 0])
    rgb = np.asarray(Image.fromarray(hsv, 'HSV').convert('RGB'))
    out = np.where(m[..., None], rgb, np.asarray(im)[..., :3])
    Image.fromarray(np.concatenate([out, a], 2), 'RGBA').save(f, optimize=True)
    print(f.replace('\\', '/').split('/')[-1], round(100 * m.mean()), '%')
