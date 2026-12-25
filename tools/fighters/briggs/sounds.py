"""Briggs's sounds, made here (nothing recorded):  python3 sounds.py
  sounds/briggs/*.wav    dirt, rock, iron and dynamite (Audio/Sfx.cs, and the moves' own sfx events)
  sounds/voice, lines    his efforts and yelps: a big chest, a gruff, friendly growl
  sounds/announcer       this computer's own speech (Windows), placeholders for a recorded voice; skipped where there's none
Swap any of them for a recording of the same name."""
import os
import subprocess
import sys
import tempfile
import wave

import numpy as np

sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), '../kit'))
from synth import R, T, band, crack, curve, env, formants, mix, noise, rng, room, save, thump, tone, voice

CHEST = [(380, 130, 1.0), (840, 200, 0.75), (2050, 380, 0.28)]
iron = lambda s, f, d=4: sum(tone(s, f * k, d * (1 + 0.5 * i)) * a for i, (k, a) in enumerate(((1, 1), (1.83, 0.7), (2.76, 0.6), (4.21, 0.4), (5.40, 0.3))))
air = lambda s, lo, hi, pts: band(noise(s), lo, hi) * env(s, pts) * 2.2


def effort(s, a, b, c, rough=0.45):
    x = formants(voice(s, [(0, a), (0.2, b), (1, c)], rough=rough, breath=0.4, jitter=0.03), CHEST) * env(s, [(0, 0), (0.07, 1), (0.55, 0.8), (1, 0)])
    return x / np.abs(x).max()


def laugh(n, a=150, gap=0.17):
    return mix(*[(i * gap, (1 - 0.07 * i) * effort(0.15, a * (1.12 - 0.04 * i), a * 1.3 * (1 - 0.03 * i), a * 0.8, 0.3)) for i in range(n)])


def stones(s, n, lo=300, hi=2600, low=0.6):
    """Rocks knocking against each other, thinning out."""
    out = np.zeros(int(s * R) + R // 3)
    for i in range(n):
        k = int((i / n) ** 1.3 * s * R + rng.uniform(0, 0.02) * R)
        a = rng.uniform(0.35, 1) * (1 - 0.6 * i / n)
        for x in (crack(0.05, lo, hi, rng.uniform(9, 18)) * a, thump(0.09, rng.uniform(140, 260), rng.uniform(60, 110)) * a * low):
            out[k:k + len(x)] += x
    return out


def speak(text, rate=-1):
    """Windows' own voice, as samples; None where there's none."""
    with tempfile.TemporaryDirectory() as d:
        p = os.path.join(d, 'a.wav')
        c = ("Add-Type -AssemblyName System.Speech; $s = New-Object System.Speech.Synthesis.SpeechSynthesizer; $s.SelectVoiceByHints('Male'); $s.Rate = %d; "
             "$s.SetOutputToWaveFile('%s', (New-Object System.Speech.AudioFormat.SpeechAudioFormatInfo(44100, 'Sixteen', 'Mono'))); $s.Speak('%s'); $s.Dispose()") % (rate, p, text)
        subprocess.run(['powershell', '-NoProfile', '-Command', c], check=True, capture_output=True)
        with wave.open(p) as w:
            x = np.frombuffer(w.readframes(w.getnframes()), '<i2') / 32768
    on = np.flatnonzero(np.abs(x) > 0.01)
    x = x[max(0, on[0] - 200):on[-1] + 1500]
    return np.interp(np.arange(0, len(x) - 1, 0.86), np.arange(len(x)), x)


if __name__ == '__main__':
    S = lambda n, x, v: save('briggs/' + n, x, v)
    dig = lambda k: mix((0, air(0.16, 250, 2600 * k, [(0, 0), (0.25, 1), (1, 0)])), (0.02, 0.7 * stones(0.16, 7)), (0, 0.5 * thump(0.10, 170 * k, 70)))
    for i, k in enumerate((1.0, 1.18, 0.88)):
        S(f'dig_{i + 1}', dig(k), 0.6)
    S('dig', mix((0, dig(1)), (0.13, 0.9 * dig(1.15)), (0.27, 0.8 * dig(0.9))), 0.7)
    S('heave', mix((0, air(0.26, 300, 3600, [(0, 0), (0.45, 1), (1, 0)])), (0.04, 0.35 * thump(0.16, 130, 60))), 0.5)
    S('rail_out', mix((0, 0.8 * stones(0.25, 9)), (0.05, 0.7 * iron(0.7, 410, 4)), (0.07, 0.4 * iron(0.6, 587, 5)), (0, 0.8 * thump(0.2, 150, 50))), 0.75)
    S('clang', mix((0, crack(0.05, 900, 7000)), (0, iron(0.7, 330, 5)), (0, 0.9 * thump(0.16, 170, 60))), 0.85)
    S('fuse', band(noise(0.75), 3500, 13000) * (0.6 + 0.4 * band(noise(0.75), 5, 60) * 3) * env(0.75, [(0, 0), (0.06, 1), (0.9, 0.8), (1, 0)]) * 2, 0.4)
    t = T(0.6)
    S('drill', mix((0, (0.6 * np.sign(np.sin(2 * np.pi * np.cumsum(curve(0.6, [(0, 42), (0.3, 78), (1, 60)])) / R)) * band(noise(0.6), 300, 3200) * 2 + 0.35 * np.sin(2 * np.pi * np.cumsum(curve(0.6, [(0, 180), (0.3, 330), (1, 250)])) / R)) * env(0.6, [(0, 0), (0.15, 1), (0.8, 0.9), (1, 0)])), (0.05, 0.4 * stones(0.5, 14))), 0.6)
    S('rocks', mix((0, stones(0.45, 16)), (0, 0.9 * thump(0.28, 110, 42)), (0, air(0.35, 180, 1500, [(0, 0.6), (0.2, 1), (1, 0)]))), 0.8)
    S('shatter', mix((0, crack(0.10, 300, 5200, 9)), (0, 1.1 * thump(0.24, 150, 48)), (0.02, 1.0 * stones(0.55, 24, 400, 3600))), 0.85)
    S('rockslide', mix(*[(0.13 * i, (0.7 + 0.06 * i) * stones(0.5, 12, 220, 2000)) for i in range(7)], (0, 1.1 * band(noise(1.4), 30, 170) * env(1.4, [(0, 0), (0.3, 1), (0.8, 0.8), (1, 0)]) * 3)), 0.95)
    putt = lambda s, r: np.maximum(0, np.sin(2 * np.pi * np.cumsum(curve(s, r)) / R)) ** 4 * band(noise(s), 70, 900) * 3
    S('cart_out', mix((0, 0.7 * stones(0.3, 10)), (0.08, 0.8 * iron(0.5, 262, 6)), (0.16, putt(0.75, [(0, 14), (1, 34)]) * env(0.75, [(0, 0), (0.2, 1), (1, 0)]))), 0.8)
    S('cart_run', mix((0, putt(0.55, [(0, 32), (1, 34)]) * env(0.55, [(0, 0), (0.1, 1), (0.9, 1), (1, 0)])), (0, 0.45 * crack(0.04, 900, 5000)), (0.26, 0.45 * crack(0.04, 900, 5000)), (0, 0.2 * iron(0.4, 196, 7))), 0.4)
    S('brake', band(noise(0.35), 2300, 5200) * env(0.35, [(0, 0), (0.1, 1), (0.7, 0.7), (1, 0)]) * 2 + 0.3 * np.sin(2 * np.pi * np.cumsum(curve(0.35, [(0, 2900), (1, 2300)])) / R) * env(0.35, [(0, 0), (0.1, 1), (1, 0)]), 0.35)
    S('crash', mix((0, 1.2 * thump(0.4, 125, 38)), (0, crack(0.18, 300, 6000, 7)), (0.01, 0.8 * iron(0.8, 247, 4)), (0.06, 0.6 * iron(0.6, 392, 5)), (0.05, 0.7 * stones(0.5, 14)), (0.18, 0.4 * iron(0.5, 523, 6))), 0.95)
    S('erupt', mix((0, 1.3 * thump(0.5, 115, 34)), (0, crack(0.22, 200, 3800, 6)), (0.02, stones(0.7, 26)), (0, air(0.6, 150, 1800, [(0, 0.7), (0.1, 1), (1, 0)]))), 0.95)
    S('slam', mix((0, 1.3 * thump(0.42, 120, 36)), (0, crack(0.12, 250, 3200, 8)), (0.03, 0.6 * stones(0.35, 11))), 0.95)
    S('plunger_out', mix((0, 0.8 * crack(0.03, 900, 5000)), (0.05, air(0.14, 700, 4200, [(0, 0), (0.8, 1), (1, 0)])), (0.18, crack(0.04, 700, 4500)), (0.18, 0.3 * iron(0.2, 700, 12))), 0.5)
    S('click', mix((0, crack(0.02, 1800, 9000)), (0.05, 0.7 * crack(0.02, 1200, 6000)), (0.05, 0.4 * thump(0.05, 300, 160))), 0.6)
    S('clack', mix((0, crack(0.03, 700, 5000)), (0, 0.5 * iron(0.18, 880, 14))), 0.5)
    S('sparkle', mix(*[(0.055 * i, 0.55 * tone(0.6, f, 6)) for i, f in enumerate((1318.5, 1568, 1975.5, 2637, 3136))]), 0.4)
    S('pocket', mix((0, air(0.10, 500, 3600, [(0, 0), (0.4, 1), (1, 0)])), (0.11, 0.7 * thump(0.07, 220, 110))), 0.4)
    bite = lambda k: mix((0, crack(0.05, 700 * k, 3800, 12)), (0, 0.4 * thump(0.06, 240, 130)))
    S('munch', mix((0, bite(1)), (0.16, 0.6 * bite(0.8)), (0.33, 0.6 * bite(0.7)), (0.50, 0.5 * bite(0.75))), 0.4)
    for i in range(2):
        S(f'step_{i + 1}', mix((0, thump(0.14, 105 + 12 * i, 40)), (0.01, 0.25 * stones(0.08, 3))), 0.45)

    for i, k in enumerate((1.0, 1.12, 0.92)):
        save(f'voice/briggs_grunt_{i + 1}', effort(0.18, 112 * k, 160 * k, 92 * k), 0.6)
    save('voice/briggs_gruntHeavy_1', effort(0.42, 100, 188, 78, 0.6), 0.8)
    save('voice/briggs_gruntHeavy_2', mix((0, effort(0.18, 118, 150, 112)), (0.15, effort(0.34, 128, 215, 84, 0.6))), 0.8)
    save('voice/briggs_damage_1', effort(0.22, 200, 250, 125, 0.35), 0.65)
    save('voice/briggs_damage_2', effort(0.26, 175, 215, 105, 0.45), 0.62)
    save('voice/briggs_damageHeavy_1', effort(0.48, 190, 310, 98, 0.5), 0.78)
    save('voice/briggs_ko_1', effort(0.95, 210, 335, 84, 0.45), 0.82)
    save('voice/briggs_ko_2', effort(1.2, 235, 300, 72, 0.45), 0.8)
    save('lines/briggs_spawn', room(mix((0, 0.5 * stones(0.3, 9)), (0.25, effort(0.34, 110, 165, 95)), (0.72, laugh(3, 135)))), 0.85)
    save('lines/briggs_taunt_1', room(laugh(4, 140)), 0.8)
    save('lines/briggs_victory', room(mix((0, effort(0.40, 120, 225, 130, 0.35)), (0.5, laugh(6, 148))), 0.5, 0.22), 0.85)
    try:
        for f, text in ('briggs', 'Briggs!'), ('briggs_wins', 'Briggs wins!'):
            x = speak(text)
            save('announcer/' + f, room(x + 0.35 * band(x, 80, 260), 0.5, 0.2), 0.9)
    except (OSError, subprocess.CalledProcessError, IndexError) as e:
        print('no speech on this machine: announcer not made', e)
