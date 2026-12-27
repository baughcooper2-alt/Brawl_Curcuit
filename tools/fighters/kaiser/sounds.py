"""Kaiser's sounds, made here (nothing recorded; there was no dog in the game's library):  python3 sounds.py
  sounds/kaiser/*.wav   his gear, barks and the body-cam footage (Audio/Sfx.cs KaiserSound; breach.py)
  sounds/voice, lines   his efforts, yelps and barks; announcer, crowd, and the handler: macOS speech, placeholders for a
                        recorded voice (needs `say`; without it those files are left as they are)
Swap any of them for a recording of the same name."""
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
    """A dog's voice box: a buzzy source at pitch [(0-1, Hz)], torn up by rough (subharmonics), with breath in it."""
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


# --- his voice -----------------------------------------------------------------------------------------------------------
def bark(k=1.0, s=0.21, hard=1.0):
    x = voice(s, [(0, 300 * k), (0.14, 560 * k), (0.45, 470 * k), (1, 230 * k)], rough=0.55, breath=0.5 * hard, jitter=0.05)
    x = formants(x, [(620 * k ** .5, 170, 1.0), (1250 * k ** .5, 260, 0.9), (2500, 500, 0.45)])
    return x * env(s, [(0, 0), (0.05, 1), (0.40, 0.8), (0.72, 0.25), (1, 0)])


def growl(s, p=88, swell=((0, 0), (0.15, 0.8), (0.8, 1), (1, 0))):
    x = voice(s, [(0, p), (0.5, p * 1.18), (1, p * 0.92)], rough=0.9, breath=0.45, jitter=0.09)
    x = formants(x, [(330, 120, 1.0), (820, 220, 0.7), (1900, 500, 0.3)])
    return x * env(s, swell) * (0.75 + 0.25 * np.sin(2 * np.pi * 26 * T(s)))


def yelp(s, a, b, c):
    x = voice(s, [(0, a), (0.25, b), (1, c)], rough=0.12, breath=0.12, jitter=0.012)
    return formants(x, [(1000, 300, 1.0), (2100, 420, 0.7), (3300, 600, 0.3)]) * env(s, [(0, 0), (0.06, 1), (0.5, 0.75), (1, 0)])


gruff = lambda k, s=0.17: formants(voice(s, [(0, 210 * k), (0.3, 260 * k), (1, 150 * k)], rough=0.7, breath=0.7), [(480, 150, 1), (1100, 260, 0.6)]) * env(s, [(0, 0), (0.08, 1), (0.5, 0.5), (1, 0)])

# --- gear ----------------------------------------------------------------------------------------------------------------
thump = lambda s, f0, f1: np.sin(2 * np.pi * np.cumsum(curve(s, [(0, f0), (0.3, (f0 + f1) / 2), (1, f1)])) / R) * np.exp(-T(s) * 5 / s)
crack = lambda s, lo, hi, d=9: band(noise(s), lo, hi) * np.exp(-T(s) * d / s) * 3
tone = lambda s, f, d=4: np.sin(2 * np.pi * f * T(s)) * np.exp(-T(s) * d / s)
beep = lambda s, f: np.sin(2 * np.pi * f * T(s)) * env(s, [(0, 0), (0.05, 1), (0.9, 1), (1, 0)])

if __name__ == '__main__':
    for i, k in enumerate((1.0, 0.92, 1.07)):
        save(f'kaiser/bark_{i + 1}', room(bark(k)))
    save('kaiser/bark_big', room(mix((0, bark(0.86, 0.26, 1.3)), (0, 0.5 * thump(0.2, 160, 70))), 0.4, 0.25), 0.95)
    save('kaiser/growl', growl(1.9))
    for i in range(2):
        save(f'kaiser/bite_{i + 1}', mix((0, 0.9 * crack(0.05, 1500, 7000)), (0.004, thump(0.12, 190, 80)), (0.02, 0.35 * growl(0.22, 110 + 14 * i)), (0.03, 0.4 * crack(0.16, 500, 3500, 5))))
    for i in range(2):                                                                      # (what his bites land with: hitfx.json, layer mat_bite)
        save(f'combat/mat_bite_{i + 1}', mix((0, 0.9 * crack(0.05, 1500, 7000)), (0.004, 0.7 * thump(0.10, 210 + 20 * i, 90)), (0.02, 0.5 * gruff(1.0 + 0.1 * i, 0.14))))
    save('kaiser/doorshove', room(mix((0, 1.2 * thump(0.24, 105, 48)), (0.004, 0.45 * crack(0.07, 200, 1800)), (0.05, 0.35 * crack(0.05, 1200, 5200)), (0.11, 0.28 * crack(0.05, 1400, 5600)), (0.16, 0.2 * crack(0.04, 1500, 6000))), 0.4, 0.22), 0.85)   # (a shoulder: it holds, and rattles in its frame)
    save('kaiser/doorkick', room(mix((0, 1.4 * thump(0.35, 120, 42)), (0, 0.9 * crack(0.10, 300, 5000)), (0.03, 0.7 * crack(0.22, 900, 6500, 7)), (0.17, 0.8 * thump(0.2, 170, 70)), (0.17, 0.5 * crack(0.12, 400, 4000))), 0.5, 0.3), 0.95)
    save('kaiser/pin', mix((0, tone(0.18, 3900, 7)), (0, 0.6 * tone(0.18, 6100, 8)), (0.05, 0.5 * crack(0.03, 2500, 9000)), (0.12, 0.7 * tone(0.22, 2900, 8))), 0.5)
    save('kaiser/flashbang', mix((0, 2.2 * crack(0.5, 60, 9000, 8)), (0, 1.8 * thump(0.45, 110, 34)), (0.02, 0.30 * tone(2.2, 4150, 3.5) * env(2.2, [(0, 0), (0.05, 1), (1, 1)]))), 0.95)
    save('kaiser/nvg_on', mix((0, 0.8 * crack(0.03, 1500, 6000)), (0.02, 0.45 * np.sin(2 * np.pi * np.cumsum(curve(0.45, [(0, 900), (0.4, 5200), (1, 7600)])) / R) * env(0.45, [(0, 0), (0.1, 1), (1, 0)])), (0.02, 0.4 * tone(0.2, 380, 6))), 0.5)
    save('kaiser/nvg_off', mix((0, 0.35 * np.sin(2 * np.pi * np.cumsum(curve(0.22, [(0, 5200), (1, 700)])) / R) * env(0.22, [(0, 0.6), (1, 0)])), (0.12, crack(0.04, 1200, 6000))), 0.45)
    save('kaiser/mark', mix((0, beep(0.05, 2100)), (0.075, beep(0.09, 2800))), 0.45)
    save('kaiser/charge_stick', mix((0, crack(0.04, 700, 5000)), (0, 0.7 * thump(0.07, 260, 120)), (0.09, 0.5 * beep(0.045, 3100)), (0.17, 0.5 * beep(0.045, 3100))), 0.6)
    save('kaiser/click', mix((0, crack(0.02, 2000, 8000)), (0.035, 0.8 * crack(0.025, 1200, 6000))), 0.5)
    save('kaiser/baton', mix((0, 0.7 * crack(0.10, 1800, 8000, 3) * env(0.10, [(0, 0.1), (0.8, 1), (1, 0)])), (0.09, crack(0.03, 1500, 7000)), (0.09, 0.7 * tone(0.16, 2450, 8)), (0.09, 0.4 * tone(0.16, 3700, 9))), 0.6)
    rot = lambda s, p: band(sum(np.sign(np.sin(2 * np.pi * np.cumsum(curve(s, [(0, f * p[0]), (0.35, f * p[1]), (1, f * p[2])])) / R)) for f in (168, 173, 181, 189)), 150, 5200) + 0.4 * band(noise(s), 1500, 6000)
    save('kaiser/drone_up', rot(1.3, (0.5, 1.5, 1.2)) * env(1.3, [(0, 0), (0.2, 1), (0.6, 0.7), (1, 0)]), 0.5)
    save('kaiser/drone_off', rot(0.6, (1.2, 0.8, 0.35)) * env(0.6, [(0, 0.8), (1, 0)]), 0.4)
    save('kaiser/drone_shot', mix((0, np.sin(2 * np.pi * np.cumsum(curve(0.20, [(0, 3400), (0.3, 1200), (1, 260)])) / R) * env(0.2, [(0, 1), (1, 0)])), (0, 0.7 * crack(0.07, 900, 8000)), (0, 0.6 * thump(0.12, 200, 80))), 0.7)
    save('kaiser/radio', mix((0, 0.5 * beep(0.05, 1250)), (0.05, 0.5 * band(noise(0.28), 500, 3200) * env(0.28, [(0, 1), (0.8, 0.5), (1, 0)])), (0.33, 0.4 * beep(0.04, 950))), 0.4)
    save('kaiser/static', band(noise(0.3), 300, 8000) * env(0.3, [(0, 1), (0.8, 0.8), (1, 0)]), 0.5)

    for i, k in enumerate((1.0, 1.12, 0.9)):
        save(f'voice/kaiser_grunt_{i + 1}', gruff(k), 0.6)
    save('voice/kaiser_gruntHeavy_1', bark(0.95, 0.24), 0.8)
    save('voice/kaiser_gruntHeavy_2', mix((0, 0.5 * growl(0.28, 105)), (0.16, bark(1.0))), 0.8)
    save('voice/kaiser_damage_1', yelp(0.26, 700, 1150, 620), 0.65)
    save('voice/kaiser_damage_2', yelp(0.20, 820, 1000, 560), 0.6)
    save('voice/kaiser_damageHeavy_1', mix((0, yelp(0.36, 760, 1320, 520)), (0.34, 0.5 * yelp(0.24, 700, 820, 480))), 0.75)
    save('voice/kaiser_ko_1', mix((0, yelp(0.45, 800, 1450, 640)), (0.42, 0.8 * yelp(0.7, 900, 1050, 330))), 0.8)
    save('voice/kaiser_ko_2', yelp(1.1, 740, 1300, 300), 0.8)
    save('lines/kaiser_spawn', room(mix((0, 0.6 * growl(0.5, 92)), (0.5, bark(0.95)), (0.78, bark(1.0)))), 0.85)
    save('lines/kaiser_taunt_1', room(bark(0.97, 0.24)), 0.85)
    howl = formants(voice(1.7, [(0, 330), (0.25, 610), (0.75, 580), (1, 400)], rough=0.05, breath=0.08, jitter=0.006), [(620, 160, 1), (1250, 300, 0.3)]) * env(1.7, [(0, 0), (0.12, 1), (0.8, 0.8), (1, 0)])
    save('lines/kaiser_victory', room(mix((0, bark(1.0)), (0.27, bark(0.95)), (0.62, 0.8 * howl)), 0.6, 0.25), 0.85)


    # --- people ------------------------------------------------------------------------------------------------------------
    def say(text, who, rate=175):
        with tempfile.TemporaryDirectory() as d:
            p = os.path.join(d, 'a.wav')
            subprocess.run(['say', '-v', who, '-r', str(rate), '-o', p, '--data-format=LEI16@44100', text], check=True)
            with wave.open(p) as w:
                x = np.frombuffer(w.readframes(w.getnframes()), '<i2') / 32768
        on = np.flatnonzero(np.abs(x) > 0.01)
        return x[max(0, on[0] - 200):on[-1] + 1500]

    pitch = lambda x, k: np.interp(np.arange(0, len(x) - 1, k), np.arange(len(x)), x)       # (faster is higher)
    try:
        HANDLER, CALL = 'Reed (English (US))', 'Rocko (English (US))'
        g = pitch(say('Good boy.', HANDLER, 150), 0.93)
        g = np.tanh(3 * band(g, 380, 3000) / np.abs(g).max())                                   # over his radio
        save('kaiser/goodboy', mix((0, 0.35 * beep(0.045, 1250)), (0.05, g), (0.03, 0.05 * band(noise(len(g) / R + 0.05), 500, 3200)), (0.08 + len(g) / R, 0.3 * band(noise(0.08), 600, 3200))), 0.9)
        save('announcer/kaiser', room(pitch(say('Kaiser!', CALL, 140), 0.88), 0.5, 0.2), 0.9)
        save('announcer/kaiser_wins', room(pitch(say('Kaiser wins!', CALL, 145), 0.88), 0.5, 0.2), 0.9)
        crowd = np.zeros((int(6.01 * R), 2))
        for who in ('Reed (English (US))', 'Rocko (English (US))', 'Eddy (English (US))', 'Flo (English (US))', 'Sandy (English (US))', 'Shelley (English (US))'):
            v = say('Kaiser!', who, 160)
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
        save('crowd/kaiser_crowd_chant', wet * env(6.01, [(0, 0), (0.02, 1), (0.93, 1), (1, 0)])[:len(crowd), None], 0.8)
    except (OSError, subprocess.CalledProcessError) as e:
        print('no speech on this machine: announcer, crowd and handler not made', e)
