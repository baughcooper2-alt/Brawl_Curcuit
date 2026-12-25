"""Echo's voice, made here (nothing recorded):  python3 sounds.py
  sounds/voice, lines    a small, quick bat: squeaks and chirps with a rasp in them, and a cackle
  sounds/announcer       this computer's own speech (Windows), placeholders for a recorded voice; skipped where there's none
  sounds/crowd           the arena chanting his name, and Briggs's
Swap any of them for a recording of the same name."""
import os
import subprocess
import sys
import tempfile
import wave

import numpy as np

sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), '../kit'))
from synth import R, T, band, env, formants, mix, noise, pitch, rng, room, save, voice

SNOUT = [(720, 190, 1.0), (1750, 320, 0.85), (3300, 520, 0.45)]     # a short throat: everything sits high


def yip(s, a, b, c, rough=0.25, trill=0.0):
    x = formants(voice(s, [(0, a), (0.25, b), (1, c)], rough=rough, breath=0.35, jitter=0.025), SNOUT)
    x = x * (1 - trill * (0.5 + 0.5 * np.sin(2 * np.pi * 34 * T(s)))) * env(s, [(0, 0), (0.05, 1), (0.5, 0.75), (1, 0)])
    return x / np.abs(x).max()


def cackle(n, a=430, gap=0.115):
    return mix(*[(i * gap, (1 - 0.06 * i) * yip(0.10, a * (1.15 - 0.03 * i), a * 1.45 * (1 - 0.02 * i), a * 0.85, 0.3)) for i in range(n)])


def chirp(s, a, b):
    """A sonar chirp behind the voice."""
    return np.sin(2 * np.pi * np.cumsum(np.interp(T(s) / s, [0, 1], [a, b])) / R) * env(s, [(0, 0), (0.1, 1), (1, 0)])


def speak(text, who, rate=-1):
    with tempfile.TemporaryDirectory() as d:
        p = os.path.join(d, 'a.wav')
        c = ("Add-Type -AssemblyName System.Speech; $s = New-Object System.Speech.Synthesis.SpeechSynthesizer; $s.SelectVoiceByHints('%s'); $s.Rate = %d; "
             "$s.SetOutputToWaveFile('%s', (New-Object System.Speech.AudioFormat.SpeechAudioFormatInfo(44100, 'Sixteen', 'Mono'))); $s.Speak('%s'); $s.Dispose()") % (who, rate, p, text)
        subprocess.run(['powershell', '-NoProfile', '-Command', c], check=True, capture_output=True)
        with wave.open(p) as w:
            x = np.frombuffer(w.readframes(w.getnframes()), '<i2') / 32768
    on = np.flatnonzero(np.abs(x) > 0.01)
    return x[max(0, on[0] - 200):on[-1] + 1500]


def chant(ident, name):
    """Forty-odd people calling the name together, six times."""
    n = int(6.01 * R)
    crowd = np.zeros((n, 2))
    for who, k in (('Male', 1.0), ('Female', 1.0), ('Male', 0.9), ('Female', 1.1)):
        v = pitch(speak(name + '!', who, 1), k)
        for _ in range(11):
            q, pan, late = pitch(v, rng.uniform(0.86, 1.16)), rng.uniform(0.15, 0.85), rng.uniform(0, 0.09)
            for beat in range(6):
                a = int((0.1 + beat * 0.95 + late + rng.uniform(0, 0.03)) * R)
                m = min(len(q), n - a)
                if m > 0:
                    crowd[a:a + m] += q[:m, None] * [1 - pan, pan]
    air = np.stack([band(noise(6.01), 400, 3500) for _ in range(2)], 1)[:n]
    crowd = crowd / np.abs(crowd).max() + 0.10 * air / np.abs(air).max()
    wet = np.stack([room(crowd[:, c], 0.7, 0.5)[:n] for c in range(2)], 1)
    save('crowd/' + ident + '_crowd_chant', wet * env(6.01, [(0, 0), (0.02, 1), (0.93, 1), (1, 0)])[:n, None], 0.8)


if __name__ == '__main__':
    for i, k in enumerate((1.0, 1.14, 0.9)):
        save(f'voice/echo_grunt_{i + 1}', yip(0.13, 360 * k, 520 * k, 300 * k), 0.6)
    save('voice/echo_gruntHeavy_1', yip(0.34, 330, 640, 270, 0.4, 0.3), 0.8)
    save('voice/echo_gruntHeavy_2', mix((0, yip(0.12, 380, 480, 360)), (0.10, yip(0.30, 420, 720, 290, 0.4))), 0.8)
    save('voice/echo_damage_1', yip(0.18, 620, 780, 400, 0.2), 0.65)
    save('voice/echo_damage_2', yip(0.22, 560, 690, 340, 0.3), 0.62)
    save('voice/echo_damageHeavy_1', yip(0.40, 600, 930, 320, 0.35, 0.25), 0.78)
    save('voice/echo_damageHeavy_2', yip(0.44, 540, 840, 300, 0.4, 0.35), 0.78)
    save('voice/echo_ko_1', yip(0.85, 640, 1020, 250, 0.3, 0.3), 0.82)
    save('voice/echo_ko_2', yip(1.05, 700, 900, 220, 0.35, 0.4), 0.8)
    save('lines/echo_spawn', room(mix((0, 0.35 * chirp(0.20, 1500, 3400)), (0.16, yip(0.24, 380, 560, 330)), (0.48, cackle(4)))), 0.85)
    save('lines/echo_taunt_1', room(cackle(6, 450)), 0.8)
    save('lines/echo_victory', room(mix((0, yip(0.32, 400, 760, 480, 0.25, 0.3)), (0.38, cackle(8, 440)), (1.32, 0.35 * chirp(0.3, 1400, 3800))), 0.5, 0.22), 0.85)
    try:
        for f, text in ('echo', 'Echo!'), ('echo_wins', 'Echo wins!'):
            x = pitch(speak(text, 'Male'), 0.86)
            save('announcer/' + f, room(x + 0.35 * band(x, 80, 260), 0.5, 0.2), 0.9)
        chant('echo', 'Echo')
        chant('briggs', 'Briggs')
    except (OSError, subprocess.CalledProcessError, IndexError) as e:
        print('no speech on this machine: announcer not made', e)
