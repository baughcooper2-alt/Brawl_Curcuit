"""Surfaces the rebodied fighters share: brush streaks, fur locks, worn machine parts. Colour, height, roughness, metal."""
import numpy as np

from sdf import fbm, noise, smooth

K = lambda *c: np.array(c, float) / 255
mix = lambda a, b, t: a + (b - a) * np.clip(np.asarray(t, float), 0, 1)[..., None]


def _brush(p, d, seed, across=420, run=26):
    d = np.asarray(d, float) / np.linalg.norm(d)
    t = (p @ d)[:, None] * d
    return np.clip((fbm((p - t) * across + t * run + 7, seed, 2) - 0.5) * 1.8 + 0.5, 0, 1)


def _lock(a, lo, md, hi, dk):
    t, x, side, k = a[:, 0], a[:, 1], a[:, 2], np.round(a[:, 3])
    fan = x * (1.0 - 0.35 * t)
    st = fbm(np.stack([fan * 13 + k * 13.7, t * 2.2 + k * 3.1, k * 1.7], 1), 21, 2)
    st = np.clip((0.65 * st + 0.35 * noise(np.stack([fan * 30 + k * 5.3, t * 4.0, k * 2.3], 1), 25) - 0.5) * 1.6 + 0.5, 0, 1)
    c = mix(lo, md, smooth(0.10, 0.60, st) * 0.75 + 0.25)
    c = mix(c, hi, 0.65 * smooth(0.55, 1.0, st) + 0.20 * (1 - x * x) * t)
    c = mix(c, md, 0.55 * smooth(0.40, 0.0, t))
    c = mix(c, dk, 0.40 * smooth(0.88, 1.0, np.abs(x)) * smooth(0.2, 0.5, t))
    return mix(c, lo, 0.7 * (side < 0.5)), (st - 0.5) * 0.0013, np.full(len(t), 0.80), 0.0


def gear(p, n, a):
    col, e = a[:, :3], a[:, 3]
    w = fbm(p * 55, 17, 3)
    chip = smooth(0.52, 0.60, fbm(p * 170, 19, 2) * 0.6 + w * 0.4)
    st = _brush(p, np.array([0.3, 0.2, 1.0]), 20, 700, 60)
    c = col * (0.90 + 0.16 * w + 0.06 * (st - 0.5))[:, None]
    c = mix(c, c * 0.72, 0.6 * smooth(0.46, 0.28, w))
    c = mix(c, np.clip(col * 1.12 + 0.13, 0, 1), 0.62 * smooth(0.5, 0.9, e))                 # bevels catch the light
    c = mix(c, np.clip(col * 0.6 + 0.36, 0, 1), 0.65 * smooth(0.5, 0.9, e) * chip)          # and lose their paint
    sat = col.max(1) - col.min(1)
    met = np.where(sat < 0.14, 0.22, 0.0)
    return np.clip(c, 0, 1), -0.0004 * chip * (e > 0.5) + (st - 0.5) * 0.0001, np.where(sat < 0.14, 0.44, 0.40) + 0.12 * (w - 0.5), met
