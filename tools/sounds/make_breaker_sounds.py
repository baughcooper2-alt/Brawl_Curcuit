#!/usr/bin/env python3
# =============================================================================
# tools/sounds/make_breaker_sounds.py
# The sounds every Circuit Breaker shares (mono, 44.1 kHz, 16-bit), synthesised here (no recordings) -> sounds/rules/.
# Played by Runtime/Audio/Sfx.cs. Brought over from the prototype without its per-character breaker sounds.
#
#   rules/breaker_call  a breaker's call-out: a charging riser into a hit
#   rules/slowmo        a cutscene catch's slow motion: time dragging down, a low groan of a whoosh
#   rules/scene_cut     the cut to the cutscene: a deep whoomp under a bright swish
#
#   python3 tools/sounds/make_breaker_sounds.py
# =============================================================================
import os, sys, uuid, wave
import numpy as np

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from synth import save as _save, times, SR, OUT  # noqa: E402  (shared helpers)

rng = np.random.default_rng(29)
META = "fileFormatVersion: 2\nguid: %s\n%sDefaultImporter:\n  externalObjects: {}\n  userData: \n  assetBundleName: \n  assetBundleVariant: \n"


def save(sub, name, sig, peak=0.85):
    folder = os.path.join(OUT, sub)
    if not os.path.isdir(folder):
        os.makedirs(folder)
        with open(folder + ".meta", "w") as f:
            f.write(META % (uuid.uuid4().hex, "folderAsset: yes\n"))
    fade = min(len(sig), int(0.01 * SR))
    sig = sig.copy()
    sig[-fade:] *= np.linspace(1, 0, fade)
    _save(sub + "/" + name, sig, peak)
    m = os.path.join(folder, name + ".wav.meta")
    if not os.path.exists(m):  # keep the GUID once Unity knows the file
        with open(m, "w") as f:
            f.write(META % (uuid.uuid4().hex, ""))


# --- building blocks (filters by FFT: fast on long sounds) ---------------------------------------------------------------
def blank(d):
    return np.zeros(int(SR * d))


def noise(d):
    return rng.standard_normal(int(SR * d))


def band(x, lo, hi):
    """x through a soft-edged band-pass from lo to hi Hz."""
    X = np.fft.rfft(x)
    f = np.fft.rfftfreq(len(x), 1 / SR)
    m = np.clip((f - lo * 0.7) / (lo * 0.6 + 1e-9), 0, 1) * np.clip((hi * 1.4 - f) / (hi * 0.8), 0, 1)
    return np.fft.irfft(X * m, len(x))


def mix(*xs):
    """Sounds laid over each other from their starts (the longest sets the length)."""
    out = np.zeros(max(len(x) for x in xs))
    for x in xs:
        out[:len(x)] += x
    return out


def env(t, a, d):
    return np.minimum(1, t / max(1e-4, a)) * np.exp(-t * d)


def place(sig, part, at, gain=1.0):
    i = int(at * SR)
    n = min(len(part), len(sig) - i)
    if n > 0 and i >= 0:
        sig[i:i + n] += part[:n] * gain


def sweep(f0, f1, d, curve=1.0):
    t = times(d)
    f = f0 + (f1 - f0) * (t / d) ** curve
    return np.sin(2 * np.pi * np.cumsum(f) / SR)


def boom(d, f0, f1, decay):
    t = times(d)
    f = f1 + (f0 - f1) * np.exp(-t * 18)
    return np.sin(2 * np.pi * np.cumsum(f) / SR) * env(t, 0.003, decay)


def crack(d, lo, hi, decay):
    t = times(d)
    return band(noise(d), lo, hi) * env(t, 0.0008, decay)


def whoosh(d, lo0, hi0, lo1, hi1):
    """Noise whose band slides from (lo0, hi0) to (lo1, hi1), swelling and fading."""
    t = times(d)
    out = np.zeros_like(t)
    n = noise(d)
    seg = int(0.03 * SR)
    for i in range(0, len(t), seg):
        u = i / max(1, len(t))
        part = n[max(0, i - seg):i + 2 * seg]
        part = band(part, lo0 + (lo1 - lo0) * u, hi0 + (hi1 - hi0) * u)
        out[i:i + seg] = part[seg if i >= seg else 0:][:len(out[i:i + seg])]
    return out * np.sin(np.pi * np.clip(t / d, 0, 1)) ** 1.4


def metal(d, f, decay):
    t = times(d)
    return sum(a * np.sin(2 * np.pi * f * k * t) * np.exp(-t * decay * (1 + k * 0.3)) for k, a in ((1, 1), (2.32, 0.6), (3.87, 0.35), (5.4, 0.2)))

# --- every breaker --------------------------------------------------------------------------------------------------
def rules():
    d = 0.8
    t = times(d)
    s = sweep(120, 900, d, 1.6) * (t / d) ** 1.5 * 0.35 + whoosh(d, 300, 900, 2000, 6000) * (t / d) ** 2 * 0.8
    place(s, mix(boom(0.3, 140, 60, 10) * 0.9, crack(0.2, 1500, 6000, 25) * 0.6), 0.62)
    save("rules", "breaker_call", s)
    d = 1.5
    t = times(d)
    s = sweep(320, 70, d, 0.6) * env(t, 0.05, 1.6) * 0.5 + whoosh(d, 1500, 5000, 100, 600) * 0.9
    s += band(noise(d), 40, 160) * env(t, 0.1, 1.2) * 2.5
    save("rules", "slowmo", s)
    d = 0.7
    t = times(d)
    s = mix(boom(d, 110, 40, 5) * 1.2, whoosh(0.35, 3000, 9000, 1500, 5000) * 0.6)
    save("rules", "scene_cut", s)



if __name__ == "__main__":
    rules()
