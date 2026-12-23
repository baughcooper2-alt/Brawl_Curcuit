"""A small synth for the fighters' sounds (sounds.py in each one's folder): noise bands, a throat, thumps, cracks and beeps, a
room, macOS speech for the placeholder announcer, and save() into the game's sounds folder."""
import os
import subprocess
import tempfile
import wave

import numpy as np

OUT = os.path.join(os.path.dirname(os.path.abspath(__file__)), '../../../BrawlCircuit/Assets/StreamingAssets/sounds')
R = 44100
rng = np.random.default_rng(7)
T = lambda s: np.arange(int(s * R)) / R
noise = lambda s: rng.uniform(-1, 1, int(s * R))
curve = lambda s, pts: np.interp(T(s) / s, *zip(*pts))


def band(x, lo, hi, soft=0.25):
    """Band-passed by its spectrum (soft: the skirts, in octaves)."""
    f = np.fft.rfftfreq(len(x), 1 / R) + 1e-6
    g = 1 / (1 + (lo / f) ** (2 / soft)) / (1 + (f / hi) ** (2 / soft))
    return np.fft.irfft(np.fft.rfft(x) * g, len(x))


def formants(x, peaks):
    """A throat: resonances [(Hz, width, gain)] on a flat floor."""
    f = np.fft.rfftfreq(len(x), 1 / R)
    g = 0.04 + sum(a / (1 + ((f - c) / w) ** 2) for c, w, a in peaks)
    return np.fft.irfft(np.fft.rfft(x) * g / (1 + (f / 7500) ** 4), len(x))


def voice(s, pitch, rough=0.0, breath=0.2, jitter=0.02):
    """A voice box: a buzzy source at pitch [(0-1, Hz)], torn up by rough (subharmonics), with breath in it."""
    p = curve(s, pitch) * (1 + jitter * band(noise(s), 5, 60) * 8)
    ph = np.cumsum(p) / R
    saw = 2 * (ph % 1) - 1
    x = np.tanh(2.2 * saw) + 0.5 * np.sin(4 * np.pi * ph)
    x *= 1 - rough * (0.5 + 0.5 * np.sin(np.pi * ph + 1.2 * np.sin(2 * np.pi * 37 * T(s))))
    return x + breath * band(noise(s), 700, 6000) * 3


env = lambda s, pts: np.interp(T(s) / s, *zip(*pts))
mix = lambda *l: sum(np.pad(a, (int(d * R), max(0, max(int(e * R) + len(b) for e, b in l) - int(d * R) - len(a)))) for d, a in l)


def room(x, s=0.25, wet=0.18):
    ir = noise(s) * np.exp(-T(s) * 5 / s)
    n = len(x) + len(ir)
    w = np.fft.irfft(np.fft.rfft(x, n) * np.fft.rfft(ir, n), n)
    return np.pad(x, (0, len(ir))) + wet * w / (np.abs(w).max() + 1e-9) * np.abs(x).max()


def save(name, x, peak=0.85, stereo=None):
    x = np.asarray(x, float)
    x = x - x.mean(0)
    k = min(len(x) // 4, 200)
    fade = np.ones(len(x))
    fade[:60], fade[-k:] = np.linspace(0, 1, 60), np.linspace(1, 0, k)
    x = x * (fade if x.ndim == 1 else fade[:, None])
    x = np.tanh(1.3 * x / np.abs(x).max())
    x = x / np.abs(x).max() * peak
    path = os.path.join(OUT, name + '.wav')
    os.makedirs(os.path.dirname(path), exist_ok=True)
    with wave.open(path, 'wb') as w:
        w.setnchannels(x.ndim)
        w.setsampwidth(2)
        w.setframerate(R)
        w.writeframes((x * 32767).astype('<i2').tobytes())
    print(name, round(len(x) / R, 2), 's')

thump = lambda s, f0, f1: np.sin(2 * np.pi * np.cumsum(curve(s, [(0, f0), (0.3, (f0 + f1) / 2), (1, f1)])) / R) * np.exp(-T(s) * 5 / s)
crack = lambda s, lo, hi, d=9: band(noise(s), lo, hi) * np.exp(-T(s) * d / s) * 3
tone = lambda s, f, d=4: np.sin(2 * np.pi * f * T(s)) * np.exp(-T(s) * d / s)
beep = lambda s, f: np.sin(2 * np.pi * f * T(s)) * env(s, [(0, 0), (0.05, 1), (0.9, 1), (1, 0)])


def say(text, who, rate=175):
    with tempfile.TemporaryDirectory() as d:
        p = os.path.join(d, 'a.wav')
        subprocess.run(['say', '-v', who, '-r', str(rate), '-o', p, '--data-format=LEI16@44100', text], check=True)
        with wave.open(p) as w:
            x = np.frombuffer(w.readframes(w.getnframes()), '<i2') / 32768
    on = np.flatnonzero(np.abs(x) > 0.01)
    return x[max(0, on[0] - 200):on[-1] + 1500]


pitch = lambda x, k: np.interp(np.arange(0, len(x) - 1, k), np.arange(len(x)), x)       # (faster is higher)


def announce(ident, name, lines=()):
    """The announcer's call of the name, "<name> wins!", any other lines [(file, text)], and the crowd chanting it."""
    CALL = 'Rocko (English (US))'
    for f, text in ((ident, name + '!'), (ident + '_wins', name + ' wins!')) + tuple(lines):
        save('announcer/' + f, room(pitch(say(text, CALL, 142), 0.88), 0.5, 0.2), 0.9)
    crowd = np.zeros((int(6.01 * R), 2))
    for who in ('Reed (English (US))', 'Rocko (English (US))', 'Eddy (English (US))', 'Flo (English (US))', 'Sandy (English (US))', 'Shelley (English (US))'):
        v = say(name + '!', who, 160)
        for _ in range(7):
            q, pan, late = pitch(v, rng.uniform(0.86, 1.14)), rng.uniform(0.15, 0.85), rng.uniform(0, 0.09)
            for beat in range(6):
                a = int((0.1 + beat * 0.95 + late + rng.uniform(0, 0.03)) * R)
                n = min(len(q), len(crowd) - a)
                if n > 0:
                    crowd[a:a + n] += q[:n, None] * [1 - pan, pan]
    air = np.stack([band(noise(6.01), 400, 3500) for _ in range(2)], 1)[:len(crowd)]
    crowd = crowd / np.abs(crowd).max() + 0.10 * air / np.abs(air).max()
    wet = np.stack([room(crowd[:, c], 0.7, 0.5)[:len(crowd)] for c in range(2)], 1)
    save('crowd/' + ident + '_crowd_chant', wet * env(6.01, [(0, 0), (0.02, 1), (0.93, 1), (1, 0)])[:len(crowd), None], 0.8)
