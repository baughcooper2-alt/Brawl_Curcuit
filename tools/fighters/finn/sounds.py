"""Finn's sounds, made here (nothing recorded):  python sounds.py
  sounds/finn/*.wav      water, bubbles, his mouth, his tail (Audio/Sfx.cs, and the moves' own sfx events)
  sounds/voice, lines    a small, round, happy voice: yips, giggles, one sad moan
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

PUP = [(620, 170, 1.0), (1500, 260, 0.7), (3100, 480, 0.35)]
air = lambda s, lo, hi, pts: band(noise(s), lo, hi) * env(s, pts) * 2.2
sweep = lambda s, pts: np.sin(2 * np.pi * np.cumsum(curve(s, pts)) / R)


def cry(s, a, b, c, rough=0.12, breath=0.25):
    x = formants(voice(s, [(0, a), (0.35, b), (1, c)], rough=rough, breath=breath, jitter=0.02), PUP) * env(s, [(0, 0), (0.08, 1), (0.6, 0.8), (1, 0)])
    return x / np.abs(x).max()


def giggle(n, a=430, gap=0.115):
    return mix(*[(i * gap, (1 - 0.06 * i) * cry(0.10, a * (1 + 0.05 * (i % 2)), a * 1.30, a * 0.92)) for i in range(n)])


def bub(f, s=0.07):
    """One bubble: a little rising note."""
    return sweep(s, [(0, f), (1, f * 1.75)]) * env(s, [(0, 0), (0.12, 1), (1, 0)])


def bubbles(s, n, lo=320, hi=1300):
    return mix(*[(float(rng.uniform(0, s)), float(rng.uniform(0.3, 1)) * bub(float(np.exp(rng.uniform(np.log(lo), np.log(hi)))), float(rng.uniform(0.035, 0.085)))) for _ in range(n)])


def splash(s, k=1.0, deep=1.0):
    """Water hitting something and falling back."""
    return mix((0, air(s, 500 * k, 7500 * k, [(0, 0), (0.04, 1), (0.25, 0.45), (1, 0)])), (0, 0.8 * air(s * 0.7, 160 * k, 900 * k, [(0, 0), (0.06, 1), (1, 0)])), (0, 0.8 * deep * thump(0.16, 170 * k, 58)), (0.05, 0.45 * bubbles(s, int(14 * s / 0.4), 500 * k, 1900 * k)))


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
    S = lambda n, x, v: save('finn/' + n, x, v)
    S('huff', mix((0, air(0.16, 400, 3000, [(0, 0), (0.5, 1), (1, 0)])), (0.03, 0.3 * cry(0.10, 330, 420, 300))), 0.35)
    S('peck', mix((0, crack(0.03, 900, 5200)), (0, 0.5 * thump(0.06, 300, 150))), 0.45)
    S('chomp', mix((0, crack(0.05, 700, 6500, 10)), (0.012, 0.8 * crack(0.04, 1500, 9000, 12)), (0, 0.8 * thump(0.12, 240, 80)), (0.05, 0.25 * splash(0.18, 1.3, 0))), 0.75)
    S('slide', mix((0, air(0.55, 900, 6000, [(0, 0), (0.1, 1), (0.6, 0.6), (1, 0)])), (0, 0.4 * band(noise(0.5), 180, 700) * env(0.5, [(0, 0), (0.1, 1), (1, 0)]) * 2), (0.05, 0.4 * bubbles(0.4, 12))), 0.55)
    S('tail', mix((0, air(0.22, 260, 2600, [(0, 0), (0.45, 1), (1, 0)])), (0.10, 0.7 * thump(0.10, 200, 80)), (0.10, 0.5 * splash(0.16, 1.2, 0))), 0.55)
    S('squirt', mix((0, air(0.24, 1500, 9000, [(0, 0), (0.08, 1), (0.6, 0.6), (1, 0)])), (0, 0.35 * sweep(0.16, [(0, 900), (1, 420)]) * env(0.16, [(0, 0), (0.1, 1), (1, 0)])), (0.12, 0.35 * bubbles(0.15, 6, 700, 2200))), 0.5)
    S('fill', mix((0, air(0.34, 500, 4200, [(0, 0), (0.8, 1), (1, 0)])), (0, 0.45 * sweep(0.34, [(0, 160), (1, 430)]) * env(0.34, [(0, 0), (0.8, 1), (1, 0)])), (0.04, 0.4 * bubbles(0.26, 8, 300, 800))), 0.5)
    S('blast', mix((0, 1.1 * splash(0.7, 0.85, 1.4)), (0, air(0.5, 900, 9000, [(0, 0), (0.05, 1), (0.6, 0.6), (1, 0)])), (0, 0.6 * thump(0.3, 130, 42))), 0.9)
    S('charge', mix((0, 0.6 * sweep(0.5, [(0, 130), (1, 360)]) * (0.75 + 0.25 * np.sin(2 * np.pi * 14 * T(0.5))) * env(0.5, [(0, 0), (0.85, 1), (1, 0)])), (0, 0.5 * bubbles(0.45, 16, 260, 900)), (0, 0.4 * tone(0.5, 880, 3))), 0.5)
    S('flop', mix((0, 1.0 * thump(0.16, 190, 62)), (0, 0.6 * crack(0.05, 400, 2600)), (0.01, 0.5 * splash(0.25, 1.1, 0))), 0.65)
    S('spin', mix((0, air(0.6, 350, 3600, [(0, 0), (0.2, 1), (0.8, 0.8), (1, 0)]) * (0.6 + 0.4 * np.sin(2 * np.pi * 9 * T(0.6)))), (0, 0.5 * splash(0.55, 1.1, 0))), 0.6)
    S('burst', mix((0, splash(0.5, 1.15, 1.0)), (0, 0.8 * sweep(0.12, [(0, 240), (1, 900)]) * env(0.12, [(0, 0), (0.1, 1), (1, 0)])), (0.04, 0.8 * bubbles(0.35, 16))), 0.75)
    S('shake', mix(*[(0.055 * i, 0.8 * air(0.06, 700, 6000, [(0, 0), (0.4, 1), (1, 0)])) for i in range(6)], (0, 0.4 * bubbles(0.35, 8, 900, 2600))), 0.4)
    S('spit', mix((0, 0.9 * crack(0.04, 500, 3600)), (0, 0.8 * sweep(0.10, [(0, 520), (1, 190)]) * env(0.10, [(0, 0), (0.1, 1), (1, 0)])), (0.01, 0.8 * splash(0.3, 1.2, 0.5))), 0.7)
    S('pop', mix((0, crack(0.025, 900, 9000)), (0, 0.9 * sweep(0.07, [(0, 620), (1, 1500)]) * env(0.07, [(0, 0), (0.1, 1), (1, 0)])), (0.03, 0.4 * bubbles(0.12, 5, 900, 2400))), 0.6)
    S('geyser', mix((0, 1.1 * splash(0.95, 0.75, 1.6)), (0, air(0.9, 600, 8000, [(0, 0), (0.12, 1), (0.7, 0.7), (1, 0)])), (0, 0.8 * band(noise(0.9), 40, 220) * env(0.9, [(0, 0), (0.2, 1), (1, 0)]) * 3)), 0.9)
    S('slam', mix((0, 1.3 * thump(0.42, 130, 36)), (0, crack(0.10, 250, 3000, 8)), (0.01, 0.9 * splash(0.6, 0.85, 0.6))), 0.95)
    S('sniff', mix(*[(0.13 * i, (0.7 + 0.15 * i) * air(0.10, 1400, 6500, [(0, 0), (0.6, 1), (1, 0)])) for i in range(3)]), 0.35)
    S('sneeze', mix((0, cry(0.16, 420, 640, 700, 0.1, 0.5)), (0.17, 1.2 * air(0.30, 900, 9500, [(0, 0), (0.05, 1), (0.4, 0.5), (1, 0)])), (0.17, 0.8 * cry(0.20, 760, 520, 260, 0.3, 0.5)), (0.20, 0.5 * splash(0.3, 1.3, 0))), 0.75)
    S('inhale', mix((0, air(0.85, 350, 3800, [(0, 0), (0.25, 0.8), (0.85, 1), (1, 0)])), (0, 0.4 * sweep(0.85, [(0, 130), (1, 300)]) * env(0.85, [(0, 0), (0.7, 1), (1, 0)])), (0, 0.4 * bubbles(0.8, 18, 260, 900))), 0.6)
    S('gulp', mix((0, 0.9 * crack(0.03, 500, 3000)), (0.05, sweep(0.12, [(0, 460), (0.5, 170), (1, 260)]) * env(0.12, [(0, 0), (0.2, 1), (1, 0)])), (0.20, 0.8 * bub(210, 0.12)), (0.18, 0.5 * thump(0.12, 150, 70))), 0.75)
    S('wave', mix((0, air(1.1, 250, 5200, [(0, 0), (0.3, 1), (0.8, 0.7), (1, 0)])), (0, 0.8 * band(noise(1.1), 60, 380) * env(1.1, [(0, 0), (0.3, 1), (1, 0)]) * 3), (0.1, 0.5 * bubbles(0.8, 26))), 0.75)
    S('jump', mix((0, 0.8 * cry(0.13, 420, 690, 610)), (0, 0.6 * splash(0.22, 1.3, 0.3))), 0.5)
    S('giggle', giggle(6), 0.6)
    S('whirl', mix((0, air(1.5, 220, 3000, [(0, 0), (0.4, 0.9), (0.9, 1), (1, 0)]) * (0.65 + 0.35 * np.sin(2 * np.pi * np.cumsum(curve(1.5, [(0, 2.5), (1, 8)])) / R))), (0, 0.8 * band(noise(1.5), 50, 260) * env(1.5, [(0, 0), (0.5, 1), (1, 0)]) * 3), (0, 0.4 * bubbles(1.4, 40, 260, 1000))), 0.75)
    S('erupt', mix((0, 1.3 * thump(0.5, 115, 34)), (0, 1.2 * splash(1.1, 0.7, 1.4)), (0.02, air(0.8, 400, 8000, [(0, 0.7), (0.08, 1), (1, 0)]))), 0.95)
    S('bubble', mix((0, bub(420, 0.16)), (0.07, 0.6 * bub(640, 0.10)), (0.02, 0.25 * air(0.12, 700, 4000, [(0, 0), (0.4, 1), (1, 0)]))), 0.5)
    S('tide', mix((0, air(1.8, 120, 3200, [(0, 0), (0.7, 1), (1, 0)])), (0, 1.0 * band(noise(1.8), 30, 180) * env(1.8, [(0, 0), (0.7, 1), (1, 0)]) * 3), (0.3, 0.4 * bubbles(1.3, 30, 200, 800))), 0.9)
    S('blow', mix((0, air(0.6, 600, 2600, [(0, 0), (0.3, 1), (0.8, 0.8), (1, 0)])), (0.05, 0.4 * sweep(0.5, [(0, 260), (1, 420)]) * env(0.5, [(0, 0), (0.5, 1), (1, 0)]))), 0.4)
    S('yawn', cry(0.95, 330, 520, 190, 0.05, 0.6), 0.5)
    S('snore', mix((0, air(0.6, 160, 900, [(0, 0), (0.6, 1), (1, 0)]) * (0.55 + 0.45 * np.sin(2 * np.pi * 24 * T(0.6)))), (0.72, 0.5 * sweep(0.5, [(0, 760), (0.5, 900), (1, 520)]) * env(0.5, [(0, 0), (0.3, 1), (1, 0)]))), 0.35)
    S('huh', cry(0.24, 380, 470, 720), 0.55)
    S('twinkle', mix(*[(0.06 * i, 0.55 * tone(0.7, f, 5)) for i, f in enumerate((784, 987.8, 1174.7, 1568, 1975.5, 2349.3))]), 0.42)
    S('scamper', mix(*[(0.075 * i, (0.6 + 0.4 * (i % 2)) * mix((0, thump(0.05, 230, 110)), (0, 0.35 * crack(0.02, 900, 4000)))) for i in range(12)]), 0.45)
    # under the sea (deep.py)
    S('under', mix((0, 1.3 * band(noise(3.0), 30, 150) * env(3.0, [(0, 0), (0.15, 1), (0.7, 0.8), (1, 0)]) * 3), (0.1, 0.5 * bubbles(2.6, 34, 180, 700)), (0.4, 0.22 * tone(2.2, 146.8, 1.2)), (0.4, 0.18 * tone(2.2, 220, 1.2))), 0.7)
    S('current', mix((0, air(0.9, 100, 1400, [(0, 0), (0.45, 1), (1, 0)])), (0.05, 0.5 * bubbles(0.7, 18, 240, 900))), 0.6)
    S('bonk', mix((0, thump(0.22, 210, 70)), (0, 0.5 * bub(300, 0.14)), (0.03, 0.4 * bubbles(0.4, 9, 300, 1100))), 0.75)
    S('boing', mix((0, thump(0.16, 170, 80)), (0.01, 0.8 * sweep(0.42, [(0, 190), (0.25, 520), (0.55, 330), (1, 460)]) * env(0.42, [(0, 0), (0.05, 1), (1, 0)])), (0.04, 0.4 * bubbles(0.4, 9, 300, 1100))), 0.72)
    for i in range(2):
        S(f'step_{i + 1}', mix((0, 0.8 * thump(0.08, 170 + 25 * i, 75)), (0, 0.35 * crack(0.03, 600, 3200)), (0.01, 0.2 * air(0.06, 900, 4000, [(0, 0), (0.3, 1), (1, 0)]))), 0.32)
        S(f'wet_{i + 1}', splash(0.18, 1.2 + 0.2 * i, 0.3), 0.4)

    for i, k in enumerate((1.0, 1.14, 0.90)):
        save(f'voice/finn_grunt_{i + 1}', cry(0.13, 400 * k, 560 * k, 380 * k), 0.55)
    save('voice/finn_gruntHeavy_1', cry(0.32, 360, 640, 330, 0.25), 0.72)
    save('voice/finn_gruntHeavy_2', mix((0, cry(0.12, 420, 520, 430)), (0.12, cry(0.28, 440, 760, 360, 0.25))), 0.72)
    save('voice/finn_damage_1', cry(0.18, 720, 640, 400), 0.6)
    save('voice/finn_damage_2', cry(0.20, 640, 760, 430, 0.2), 0.6)
    save('voice/finn_damageHeavy_1', cry(0.42, 700, 900, 340, 0.3), 0.72)
    save('voice/finn_ko_1', cry(0.85, 640, 1000, 260, 0.2), 0.78)
    save('voice/finn_ko_2', mix((0, cry(0.95, 760, 880, 240, 0.15)), (0.75, 0.6 * bubbles(0.5, 14, 300, 900))), 0.78)
    save('lines/finn_spawn', room(mix((0, 0.8 * splash(0.4)), (0.28, cry(0.20, 430, 700, 620)), (0.56, giggle(4)))), 0.8)
    save('lines/finn_taunt_1', room(giggle(8)), 0.75)
    save('lines/finn_victory', room(mix((0, cry(0.55, 340, 720, 690, 0.05)), (0.55, 0.7 * splash(0.5, 0.9)), (0.85, giggle(7))), 0.5, 0.22), 0.8)
    try:
        for f, text in ('finn', 'Finn!'), ('finn_wins', 'Finn wins!'):
            x = speak(text)
            save('announcer/' + f, room(x + 0.35 * band(x, 80, 260), 0.5, 0.2), 0.9)
    except (OSError, subprocess.CalledProcessError, IndexError) as e:
        print('no speech on this machine: announcer not made', e)
