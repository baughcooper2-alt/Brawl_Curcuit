"""Kroakus's sounds, made here (nothing recorded):  python3 sounds.py
  sounds/kroakus/*.wav   his blades, chain, smoke, tongue (Audio/Sfx.cs)
  sounds/voice, lines    his efforts and yelps, low in the throat with a croak under them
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

THROAT = [(430, 150, 1.0), (980, 220, 0.8), (2300, 420, 0.30)]                               # wide and deep
hum = lambda s, a, b: np.sin(2 * np.pi * np.cumsum(curve(s, [(0, a), (1, b)])) / R) * env(s, [(0, 0), (0.6, 1), (1, 0)])
ring = lambda s, f, d=4: sum(tone(s, f * k, d * (1 + 0.5 * i)) * a for i, (k, a) in enumerate(((1, 1), (2.76, 0.6), (5.40, 0.35), (8.93, 0.18))))   # struck steel
air = lambda s, lo, hi, pts: band(noise(s), lo, hi) * env(s, pts) * 2.2


def croak(s, rate=(46, 62), f=(340, 420), depth=0.85):
    """The frog in him: a train of throaty clicks, rising a little."""
    r = curve(s, [(0, rate[0]), (0.6, rate[1]), (1, rate[1] * 0.9)])
    ph = np.cumsum(r) / R % 1
    x = np.sin(2 * np.pi * np.cumsum(curve(s, [(0, f[0]), (1, f[1])])) / R) + 0.6 * np.sin(4.1 * np.pi * np.cumsum(curve(s, [(0, f[0]), (1, f[1])])) / R)
    return formants(x * (1 - depth + depth * np.exp(-6 * ph)) + 0.05 * noise(s), THROAT) * env(s, [(0, 0), (0.12, 1), (0.75, 0.9), (1, 0)])


def effort(s, a, b, c, rough=0.35):
    x = formants(voice(s, [(0, a), (0.2, b), (1, c)], rough=rough, breath=0.45, jitter=0.03), THROAT) * env(s, [(0, 0), (0.06, 1), (0.5, 0.75), (1, 0)])
    return x / np.abs(x).max() + 0.35 * croak(s, (55, 75)) / 1.0


def chain(s, n, lo=2100, hi=5200):
    """Links running over each other."""
    out = np.zeros(int(s * R) + R // 4)
    for i in range(n):
        k = int((i + rng.uniform(0, 0.7)) / n * s * R)
        x = ring(0.05, rng.uniform(lo, hi), 9) * rng.uniform(0.35, 1) + 0.5 * crack(0.05, 3000, 11000, 14)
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
    return np.interp(np.arange(0, len(x) - 1, 0.86), np.arange(len(x)), x)                    # (deeper, and slower with it)


if __name__ == '__main__':
    save('kroakus/draw', mix((0, air(0.20, 2500, 11000, [(0, 0), (0.7, 1), (1, 0.2)])), (0.10, 0.55 * ring(0.55, 2350, 5)), (0.13, 0.4 * ring(0.5, 2790, 5))), 0.6)
    save('kroakus/chain_ready', mix((0, 0.7 * chain(0.28, 9)), (0.10, air(0.22, 500, 3200, [(0, 0), (0.5, 1), (1, 0)]))), 0.45)
    save('kroakus/chain_throw', mix((0, 0.9 * air(0.26, 600, 6000, [(0, 0.3), (0.2, 1), (1, 0)])), (0.02, 0.8 * chain(0.34, 16)), (0, 0.5 * thump(0.12, 210, 90))), 0.7)
    save('kroakus/chain_bite', mix((0, crack(0.05, 1800, 9000)), (0, 0.9 * ring(0.4, 1480, 6)), (0.01, 0.8 * thump(0.14, 190, 70)), (0.05, 0.5 * chain(0.22, 7))), 0.8)
    save('kroakus/chain_reel', 0.8 * chain(0.45, 22, 1700, 4300), 0.5)
    save('kroakus/chain_swing', mix((0, air(0.34, 350, 3000, [(0, 0), (0.35, 1), (1, 0)])), (0.04, 0.5 * chain(0.30, 10))), 0.6)
    whirl = lambda s, r: band(noise(s), 500, 4200) * (0.45 + 0.55 * np.maximum(0, np.sin(2 * np.pi * r * T(s))) ** 2) * 2
    save('kroakus/crescent_throw', mix((0, air(0.24, 500, 6500, [(0, 0.2), (0.25, 1), (1, 0)])), (0.05, 0.9 * whirl(0.62, 13) * env(0.62, [(0, 0.4), (0.2, 1), (1, 0)])), (0, 0.4 * ring(0.6, 1180, 4))), 0.8)
    save('kroakus/crescent_back', mix((0, 0.8 * whirl(0.30, 17) * env(0.30, [(0, 0), (0.8, 1), (1, 0.4)])), (0.27, 0.8 * ring(0.5, 1320, 6)), (0.27, 0.7 * thump(0.10, 260, 120))), 0.6)
    for i in range(2):
        save(f'kroakus/smoke_{i + 1}', mix((0, 0.9 * crack(0.05, 500, 5000)), (0, 1.1 * thump(0.16, 150 + 14 * i, 55)), (0.02, air(0.60, 250, 2400, [(0, 0.5), (0.10, 1), (0.4, 0.4), (1, 0)]))), 0.7)
    save('kroakus/launch', mix((0, crack(0.07, 700, 8000)), (0, 0.9 * thump(0.22, 190, 60)), (0.01, air(0.42, 600, 7500, [(0, 0.4), (0.12, 1), (1, 0)])), (0.02, 0.45 * ring(0.6, 2350, 5))), 0.85)
    for i in range(3):
        save(f'kroakus/cut_{i + 1}', mix((0, crack(0.06, 2600 - 200 * i, 12000)), (0, 0.7 * ring(0.22, 2500 + 330 * i, 7)), (0, 0.6 * thump(0.08, 230, 110))), 0.7)
    save('kroakus/crash', mix((0, 1.2 * thump(0.45, 120, 36)), (0, crack(0.25, 250, 4500, 7)), (0.03, 0.5 * chain(0.30, 9)), (0.05, air(0.5, 200, 1600, [(0, 1), (0.3, 0.4), (1, 0)]))), 0.95)
    lick = lambda s, a, b: np.sin(2 * np.pi * np.cumsum(curve(s, [(0, a), (1, b)])) / R) * env(s, [(0, 0), (0.1, 1), (1, 0)]) + 0.5 * air(s, 400, 2600, [(0, 1), (1, 0)]) / 2
    save('kroakus/tongue', mix((0, lick(0.10, 260, 900)), (0.09, 0.9 * crack(0.05, 500, 3500)), (0.09, 0.7 * thump(0.08, 260, 120)), (0.20, 0.8 * lick(0.13, 780, 240))), 0.75)
    save('kroakus/gulp', mix((0, 0.9 * lick(0.09, 420, 170)), (0.12, 1.0 * lick(0.12, 150, 330)), (0.34, 0.5 * croak(0.28, (24, 38), (240, 300)))), 0.6)
    save('kroakus/wall', mix((0, 0.8 * crack(0.05, 400, 2600)), (0.01, 0.7 * lick(0.07, 500, 260)), (0, 0.6 * thump(0.08, 170, 90))), 0.5)

    for i, k in enumerate((1.0, 1.10, 0.92)):
        save(f'voice/kroakus_grunt_{i + 1}', effort(0.17, 150 * k, 215 * k, 125 * k), 0.6)
    save('voice/kroakus_gruntHeavy_1', effort(0.38, 140, 255, 110, 0.5), 0.8)
    save('voice/kroakus_gruntHeavy_2', mix((0, effort(0.16, 170, 220, 160)), (0.13, effort(0.32, 180, 290, 120, 0.5))), 0.8)
    save('voice/kroakus_damage_1', effort(0.20, 260, 330, 170, 0.25), 0.65)
    save('voice/kroakus_damage_2', effort(0.24, 230, 290, 140, 0.4), 0.62)
    save('voice/kroakus_damageHeavy_1', effort(0.44, 250, 400, 130, 0.4), 0.78)
    save('voice/kroakus_ko_1', mix((0, effort(0.85, 280, 430, 110, 0.35)), (0.1, 0.5 * croak(0.7, (70, 30), (500, 240)))), 0.82)
    save('voice/kroakus_ko_2', effort(1.1, 300, 390, 95, 0.35), 0.8)
    save('lines/kroakus_spawn', room(mix((0, croak(0.42, (34, 52), (270, 380))), (0.50, croak(0.55, (38, 66), (300, 460))))), 0.85)
    save('lines/kroakus_taunt_1', room(mix((0, croak(0.20, (50, 70), (380, 470))), (0.28, croak(0.34, (40, 58), (300, 400))))), 0.8)
    save('lines/kroakus_victory', room(mix((0, 0.8 * effort(0.30, 170, 260, 150, 0.2)), (0.42, croak(0.30, (36, 50), (280, 340))), (0.80, croak(0.75, (36, 72), (300, 500)))), 0.5, 0.22), 0.85)
    try:
        for f, text in ('kroakus', 'Master Crow-uh-kus!'), ('kroakus_wins', 'Master Crow-uh-kus wins!'):
            x = speak(text)
            save('announcer/' + f, room(x + 0.35 * band(x, 80, 260), 0.5, 0.2), 0.9)
    except (OSError, subprocess.CalledProcessError, IndexError) as e:
        print('no speech on this machine: announcer not made', e)

if __name__ == '__main__' or __name__ == 'jade':                             # the end of Thousand Cuts: hand signs, a giant kunai of jade, its fall, the strike, the burst
    for i, f in enumerate((620, 700, 780)):
        save('kroakus/sign_%d' % (i + 1), room(mix((0, 0.9 * thump(0.09, 190, 90)), (0, 0.5 * air(0.05, 900, 5000, [(0, 1), (1, 0)])), (0.015, 0.35 * ring(0.42, f, 6))), 0.3, 0.2), 0.6)
    save('kroakus/jade_rise', room(mix((0, air(0.95, 300, 3800, [(0, 0), (0.75, 1), (1, 0.1)])), (0, 0.6 * hum(0.95, 98, 196)), *[(0.12 * i, 0.22 * ring(0.7, 520 * 1.26 ** i, 3)) for i in range(5)]), 0.5, 0.25), 0.7)
    save('kroakus/jade_fall', mix((0, air(0.34, 500, 7000, [(0, 0.1), (0.8, 1), (1, 0)])), (0, 0.3 * hum(0.30, 900, 220))), 0.75)
    save('kroakus/jade_strike', room(mix((0, thump(0.55, 130, 38)), (0, 0.35 * crack(0.20, 300, 5000)), (0, 0.55 * ring(1.0, 410, 3)), (0.02, 0.5 * air(0.4, 120, 1800, [(0, 1), (1, 0)]))), 0.5, 0.25), 0.9)
    save('kroakus/jade_burst', room(mix((0, thump(0.75, 105, 30)), (0, 0.4 * crack(0.30, 500, 8000)), (0, 0.8 * air(0.8, 200, 6000, [(0, 1), (0.2, 0.5), (1, 0)])), *[(0.03 + 0.045 * i, 0.26 * ring(0.5, 1500 + 377 * (i * 5 % 7), 6)) for i in range(9)]), 0.6, 0.28), 0.95)
