# The palette skins for the Meshy Darwin: his base colour with only the fur recoloured to each skin's swatch.
#
#     python -I meshy_skins.py <base colour image> <out folder>
#
# Fur is the dark red-brown (hue under 35 degrees, saturated, value under 0.62); the tan skin (lighter), the pink brain and
# the grey metal keep their colours. Each fur pixel keeps its shading: swatch x (its brightness / the fur's mean).
import sys, os
import numpy as np
from PIL import Image

SKINS = {'cobalt': (0.26, 0.485, 0.827), 'jade': (0.235, 0.687, 0.517), 'royal': (0.634, 0.313, 0.755),
         'arctic': (0.665, 0.748, 0.809)}

def main(src, outd):
    im = np.asarray(Image.open(src).convert('RGB')).astype(np.float32) / 255
    hsv = np.asarray(Image.open(src).convert('HSV')).astype(np.float32) / 255
    h, s, v = hsv[..., 0] * 360, hsv[..., 1], hsv[..., 2]
    fur = ((h < 35) | (h > 350)) & (s > 0.45) & (v < 0.62)
    lum = im @ np.array([0.299, 0.587, 0.114], np.float32)
    k = lum / max(1e-4, float(lum[fur].mean()))
    print('fur share', round(float(fur.mean()), 3))
    for name, sw in SKINS.items():
        out = im.copy()
        col = np.clip(np.array(sw, np.float32)[None, None, :] * k[..., None] * 0.8, 0, 1)
        out[fur] = col[fur]
        Image.fromarray((out * 255).astype(np.uint8)).save(os.path.join(outd, name + '.jpg'), quality=90)

if __name__ == '__main__':
    main(*sys.argv[1:3])
