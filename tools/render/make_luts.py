#!/usr/bin/env python3
"""Colour lookup strips for the stages' grades (PostFx: stage JSON grade "lut" / "lutAmt"), written to
BrawlCircuit/Assets/StreamingAssets/luts/<name>.png: 32 slices of 32 x 32 side by side (1024 x 32), red across a
slice, green up it, blue picking the slice (the layout PostFx.shader's ApplyLut reads).

    python3 tools/render/make_luts.py

  warm_sunset  golden highlights, warm mids, shadows held a touch plum
  cool_night   moonlit: blues in the shadows and mids, highlights kept near white (night stages)
  painted_film a soft teal-and-orange film look, the skin tones and warm light lifted, the shade a little teal (for
               painted stages)
"""
import os
import numpy as np
from PIL import Image

N = 32
OUT = os.path.join(os.path.dirname(__file__), "..", "..", "BrawlCircuit/Assets/StreamingAssets/luts")


def identity():
    x = np.arange(N * N)
    r = (x % N) / (N - 1)
    b = (x // N) / (N - 1)
    g = np.arange(N)[::-1, None] / (N - 1)          # the PNG's top row is green 1 (it loads as the texture's top)
    R = np.broadcast_to(r[None, :], (N, N * N))
    G = np.broadcast_to(g, (N, N * N))
    B = np.broadcast_to(b[None, :], (N, N * N))
    return np.stack([R, G, B], -1).astype(np.float64)


def luma(c):
    return c[..., 0] * 0.299 + c[..., 1] * 0.587 + c[..., 2] * 0.114


def split(c, shadow, mid, high, amt):
    l = luma(c)[..., None]
    ws = np.clip(1 - l * 2, 0, 1)
    wh = np.clip(l * 2 - 1, 0, 1)
    wm = 1 - ws - wh
    tint = ws * np.array(shadow) + wm * np.array(mid) + wh * np.array(high)
    return c * (1 - amt) + c * tint * amt


def curve(c, contrast=1.0, pivot=0.45):
    return np.clip((c - pivot) * contrast + pivot, 0, 1)


def save(name, c):
    os.makedirs(OUT, exist_ok=True)
    Image.fromarray((np.clip(c, 0, 1) * 255 + 0.5).astype(np.uint8), "RGB").save(os.path.join(OUT, name + ".png"))
    print("wrote", name)


if __name__ == "__main__":
    base = identity()
    save("warm_sunset", curve(split(base, (1.02, 0.88, 1.06), (1.08, 0.98, 0.86), (1.12, 1.02, 0.82), 0.7), 1.06))
    save("cool_night", curve(split(base, (0.82, 0.92, 1.2), (0.9, 0.97, 1.1), (1.0, 1.0, 1.02), 0.75), 1.04))
    save("painted_film", curve(split(base, (0.9, 1.02, 1.06), (1.05, 1.0, 0.95), (1.07, 1.02, 0.92), 0.6), 1.05))
