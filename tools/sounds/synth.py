#!/usr/bin/env python3
# tools/sounds/synth.py - small DSP helpers the synthesised sounds share (mono, 44.1 kHz, 16-bit WAVs).
import os, wave
import numpy as np

REPO = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))

OUT = os.path.join(REPO, "BrawlCircuit/Assets/StreamingAssets/sounds")

SR = 44100

rng = np.random.default_rng(11)

def save(name, sig, peak=0.85):
    sig = sig / max(1e-9, np.max(np.abs(sig))) * peak
    data = (np.clip(sig, -1, 1) * 32767).astype(np.int16)
    with wave.open(os.path.join(OUT, name + ".wav"), "wb") as f:
        f.setnchannels(1)
        f.setsampwidth(2)
        f.setframerate(SR)
        f.writeframes(data.tobytes())
    print("SOUND", name, round(len(sig) / SR, 2), "s")

def times(dur):
    return np.arange(int(SR * dur)) / SR

def resonator(x, fc, bw):
    """Two-pole band-pass (a formant / a resonance)."""
    r = np.exp(-np.pi * bw / SR)
    a1, a2 = -2 * r * np.cos(2 * np.pi * fc / SR), r * r
    y = np.zeros_like(x)
    y1 = y2 = 0.0
    g = 1 - r
    for i, v in enumerate(x):
        y0 = g * v - a1 * y1 - a2 * y2
        y[i] = y0
        y2, y1 = y1, y0
    return y

def env(t, attack, decay):
    return np.minimum(1, t / max(1e-4, attack)) * np.exp(-t * decay)

def place(sig, part, at):
    i = int(at * SR)
    n = min(len(part), len(sig) - i)
    if n > 0:
        sig[i:i + n] += part[:n]

def boom(dur, f0, f1, decay):
    t = times(dur)
    f = f1 + (f0 - f1) * np.exp(-t * 18)
    return np.sin(2 * np.pi * np.cumsum(f) / SR) * env(t, 0.003, decay)

def crack(dur, fc, bw, decay):
    t = times(dur)
    return resonator(rng.standard_normal(len(t)), fc, bw) * env(t, 0.001, decay)

def swoosh(dur, f0, f1, amp=1.0):
    t = times(dur)
    n = rng.standard_normal(len(t))
    out = np.zeros_like(t)
    seg = int(0.02 * SR)
    for i in range(0, len(t), seg):  # a band-pass sweeping from f0 to f1, a segment at a time
        u = i / len(t)
        fc = f0 + (f1 - f0) * u
        out[i:i + seg] = resonator(n[i:i + seg], fc, fc * 0.6)
    return out * np.sin(np.pi * np.minimum(1, t / dur)) ** 1.5 * amp

def blank(dur):
    return np.zeros(int(SR * dur))

def noise(dur):
    return rng.standard_normal(int(SR * dur))

def tone(f, dur, decay, partials=((1, 1.0),)):
    t = times(dur)
    return sum(a * np.sin(2 * np.pi * f * k * t) for k, a in partials) * env(t, 0.002, decay)

