#!/usr/bin/env python3
# tools/fx/make_step_dust.py : the dust a foot kicks up (docs/smash-weight-study-2026-12-28.md). Drawn from scratch: a low fan of
# points thrown back off the foot, which balls up into a cloud, is eaten away from inside and ends as two curls.
# Writes ui/kit/fx/step-cloud.png (the foot at the right, the dust to its left) and its line in animation.json.
import json, os, uuid
import numpy as np
from PIL import Image
OUT = os.path.join(os.path.dirname(os.path.abspath(__file__)), "../../BrawlCircuit/Assets/StreamingAssets/ui/kit/fx")
N, SS, COLS, ROWS = 192, 3, 4, 3
S = N * SS
yy, xx = np.mgrid[0:S, 0:S] / S
FOOT = (0.86, 0.86)
r = np.random.default_rng(12)

def ball(cx, cy, rad): return rad - np.hypot(xx - cx, yy - cy)                     # > 0 inside
def merge(ds, k=0.018): return k * np.log(sum(np.exp(np.clip(d / k, -60, 60)) for d in ds))  # rounded together
def tongue(ang, ln, w):                                                            # a point thrown from the foot
    dx, dy = -np.cos(ang), -np.sin(ang); u = (xx - FOOT[0]) * dx + (yy - FOOT[1]) * dy; v = np.abs((xx - FOOT[0]) * -dy + (yy - FOOT[1]) * dx)
    s = np.clip(u / ln, 0, 1); return np.where((u > 0) & (u < ln), w * np.sqrt(s) * (1 - s) * 2.6 - v, -1.0)

LOBES = [(0.64, 0.75, 0.125), (0.48, 0.70, 0.155), (0.32, 0.76, 0.12), (0.52, 0.80, 0.11), (0.41, 0.60, 0.095), (0.21, 0.80, 0.07)]
BITES = [(0.47, 0.94, 1.3), (0.70, 0.88, .75), (0.35, 0.60, .55), (0.60, 0.585, .5), (0.24, 0.90, .7)]

def cell(i):
    if i < 2:                                                                      # the kick
        g = (0.72, 1.0)[i]
        d = np.max([tongue(a, l * g, w) for a, l, w in ((0.05, .74, .055), (0.27, .66, .06), (0.52, .52, .055), (0.85, .34, .045))], 0)
        d = np.maximum(d, merge([ball(0.80, 0.82, .06 * g), ball(0.70, 0.80, .075 * g), ball(0.60, 0.80, .06 * g)]))
    else:
        p = (i - 2) / 9.0; grow = 0.86 + 0.32 * min(1, p * 2.2); drift = -0.05 * p; lift = -0.10 * p * p
        d = merge([ball(x + drift * (1 + j % 3), y + lift * (1 + .5 * (j % 2)), R * grow * (1 - 0.62 * max(0, p - .35) / .65)) for j, (x, y, R) in enumerate(LOBES)])
        if i == 2: d = np.maximum(d, np.max([tongue(a, l, w) for a, l, w in ((0.05, .76, .04), (0.3, .7, .045))], 0))
        if p > .25:                                                                # eaten away from inside
            q = (p - .25) / .75
            for x, y, m in BITES: d = np.minimum(d, -merge([ball(x + drift, y + lift, 0.2 * m * q ** .75), ball(x + drift + .07 * m, y + lift - .05 * m, 0.13 * m * q)], .012))
    d = np.minimum(d, (0.88 - yy) * 1.0)                                           # the floor
    a = np.clip(d * S / 2.2 + .5, 0, 1)
    lit = np.clip((0.80 - yy + (0.5 - xx) * .12) * 9, 0, 1) * np.clip(d / 0.03, 0, 1)  # white above, a cool shade under and at the rim
    lit = lit * lit * (3 - 2 * lit)
    lo, hi = np.array([188, 200, 224.]), np.array([255, 255, 255.])
    rgb = lo + (hi - lo) * (0.35 + .65 * lit)[..., None]
    fade = 1 if i < 9 else (0.85, 0.6, 0.3)[i - 9]
    im = Image.fromarray(np.dstack([rgb, a * 255 * fade]).astype(np.uint8), "RGBA")
    big = np.asarray(im, float); al = big[..., 3:] / 255; pre = np.dstack([big[..., :3] * al, big[..., 3]])
    sm = pre.reshape(N, SS, N, SS, 4).mean((1, 3)); al = sm[..., 3:] / 255
    return np.dstack([np.where(al > .002, sm[..., :3] / np.maximum(al, .002), 235), sm[..., 3]]).clip(0, 255).astype(np.uint8)

sheet = np.zeros((ROWS * N, COLS * N, 4), np.uint8)
for i in range(12): sheet[i // COLS * N:(i // COLS + 1) * N, i % COLS * N:(i % COLS + 1) * N] = cell(i)
path = os.path.join(OUT, "step-cloud.png"); Image.fromarray(sheet, "RGBA").save(path, optimize=True)
if not os.path.exists(path + ".meta"):
    open(path + ".meta", "w").write("fileFormatVersion: 2\nguid: %s\nDefaultImporter:\n  externalObjects: {}\n  userData: \n  assetBundleName: \n  assetBundleVariant: \n" % uuid.uuid4().hex)
spec = os.path.join(OUT, "animation.json"); raw = open(spec, encoding="utf-8").read()
if '"fx/step-cloud.png"' not in raw:
    line = {"file": "fx/step-cloud.png", "size": [COLS * N, ROWS * N], "transparent": True, "frames": 12, "columns": COLS, "rows": ROWS, "cell": [N, N], "frame_order": "row-major",
            "suggested_fps": 30, "loop": False, "additive": False, "pivot": list(FOOT), "scale": 1.0, "source": "tools/fx/make_step_dust.py"}
    at = raw.index("{") + 1; raw = raw[:at] + '\n  "fx/step-cloud.png": ' + json.dumps(line) + "," + raw[at:]
    open(spec, "w", encoding="utf-8", newline="").write(raw)
json.load(open(spec, encoding="utf-8"))
