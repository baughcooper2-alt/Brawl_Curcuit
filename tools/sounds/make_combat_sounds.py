#!/usr/bin/env python3
# =============================================================================
# tools/sounds/make_combat_sounds.py
# Brawl Circuit's combat sound library, synthesised from scratch (original sounds; mono, 44.1 kHz, 16-bit).
#
# The game's signature impact, "the circuit SMACK": a hard click and a bright noise snap (the sharp start), a
# pitched slap whose pitch drops fast (the cartoon "ack"), a fleshy mid-range formant, a short low punch and, its
# trademark, a quick electric "zing" (two partials a fifth apart, A6 + E7, with a fizz of crackle): the circuit
# shorting out, the same idea as the KO's blown-circuit lightning. Every impact tier is built on it:
#   hit_tap     light jab: short, high and snappy ("thwack")
#   hit_smack   medium: the signature itself ("SMACK!")
#   hit_whack   heavy: deeper, longer, with low end ("WHACK!")
#   hit_kraack  smash: an explosive version, distorted crack burst ("KRAAACK!")
# and layers the game stacks on top for stronger hits (CombatAudio picks and mixes them at run time):
#   hit_thump (bass), hit_crack (crunch texture), hit_boom (long sub tail for smashes / charged smashes),
#   hit_crit (the critical-hit stinger), hit_meteor (a deep downward impact), launch_whoosh (sent flying)
# plus shield hits, body thuds, a tech swish, swings (light / heavy / kick / blade / rapid / energy / charge) and
# material layers characters' attacks can add (metal, robot, electric, laser, wind, rock, water, fire, spin,
# cartoon, blade, magic, goo, jet, ice, wood).
#
# Several variations of each (a different seed and slight changes of pitch and decay), so repeated hits differ.
#
#   python3 tools/sounds/make_combat_sounds.py            (writes the WAVs + their Unity .meta files)
#   python3 tools/sounds/make_combat_sounds.py --report   (also prints levels / lengths, and checks a full
#                                                          smash stack mixed at the game's gains doesn't clip)
#   -> BrawlCircuit/Assets/StreamingAssets/sounds/combat/<category>_<n>.wav
#
# Brought over from the prototype. Its punch / kick hit, unarmed swing, shield guard and blow-away files were
# supplied recordings that can't ship; the versions here (hit_punch, hit_kick, swing_strike, shield_guard,
# launch_blowaway_s / _m / _l) are synthesised like the rest.
# =============================================================================
# After running this, run tools/sounds/real/make_real_sounds.py: it lays the real recordings back over the sounds it owns.
import os, sys, uuid, wave
import numpy as np

REPO = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
OUT = os.path.join(REPO, "BrawlCircuit/Assets/StreamingAssets/sounds/combat")
SR = 44100
REPORT = "--report" in sys.argv
made = {}


# --- DSP toolkit ------------------------------------------------------------------------------------
def times(dur):
    return np.arange(int(SR * dur)) / SR


def env(t, attack, decay):
    """Linear attack, exponential decay."""
    return np.minimum(1.0, t / max(attack, 1e-5)) * np.exp(-np.maximum(t - attack, 0) / decay)


def sweep_phase(t, f0, f1, tau):
    """Phase of a tone whose pitch glides f0 -> f1 exponentially (time constant tau)."""
    f = f1 + (f0 - f1) * np.exp(-t / tau)
    return 2 * np.pi * np.cumsum(f) / SR


def spectrum_filter(x, response):
    """Zero-phase filter: multiply the spectrum by response(freqs) (padded so nothing wraps round)."""
    n = len(x)
    m = 1 << int(np.ceil(np.log2(n * 2)))
    X = np.fft.rfft(x, m)
    f = np.fft.rfftfreq(m, 1 / SR)
    return np.fft.irfft(X * response(np.maximum(f, 1e-3)), m)[:n]


def bandpass(x, lo, hi, order=2):
    return spectrum_filter(x, lambda f: 1 / np.sqrt(1 + (f / hi) ** (2 * order)) / np.sqrt(1 + (lo / f) ** (2 * order)))


def lowpass(x, fc, order=2):
    return spectrum_filter(x, lambda f: 1 / np.sqrt(1 + (f / fc) ** (2 * order)))


def highpass(x, fc, order=2):
    return spectrum_filter(x, lambda f: 1 / np.sqrt(1 + (fc / f) ** (2 * order)))


def peak_band(x, fc, q):
    """A resonant band (gaussian bump on a log-frequency axis)."""
    return spectrum_filter(x, lambda f: np.exp(-0.5 * (np.log2(f / fc) * q) ** 2))


def svf_sweep(x, fc, q=0.7, stages=2):
    """Time-varying band-pass (Chamberlin state-variable filter, cascaded: 12 dB/oct skirts); fc: Hz per sample."""
    fq = 2 * np.sin(np.pi * np.minimum(fc, SR / 6) / SR)
    damp = 1 / q
    y = x
    for _ in range(stages):
        out = np.zeros_like(x)
        low = band = 0.0
        for i in range(len(x)):
            high = y[i] - low - damp * band
            band += fq[i] * high
            low += fq[i] * band
            out[i] = band
        y = out / max(1.0, q)
    return y


def comb(x, delay_ms, fb):
    """Feedback comb: a hollow, tube-like resonance."""
    d = max(1, int(SR * delay_ms / 1000))
    y = np.copy(x)
    for i in range(d, len(y)):
        y[i] += fb * y[i - d]
    return y


def softclip(x, drive):
    return np.tanh(x * drive) / np.tanh(drive)


def fade(x, ms_in=0.0, ms_out=8.0):
    x = np.copy(x)
    n_out = min(len(x), int(SR * ms_out / 1000))
    if n_out > 0:
        x[-n_out:] *= np.linspace(1, 0, n_out) ** 2
    n_in = int(SR * ms_in / 1000)
    if n_in > 0:
        x[:n_in] *= np.linspace(0, 1, n_in)
    return x


def trim_tail(x, floor=0.002):
    """Drop the silent end (keeps files small) with a short fade."""
    a = np.abs(x)
    idx = np.nonzero(a > floor * a.max())[0]
    end = min(len(x), (idx[-1] if len(idx) else len(x)) + int(SR * 0.01))
    return fade(x[:end], 0, 6)


def save(name, sig, peak):
    tail = np.max(np.abs(sig[-int(SR * 0.005):])) / max(1e-9, np.max(np.abs(sig)))
    if tail > 0.01:  # still sounding at the end of its buffer: it would be chopped off (give it a longer one)
        print("WARNING %s is cut off while still at %.0f dB" % (name, 20 * np.log10(tail)))
    sig = trim_tail(sig)
    sig = sig / max(1e-9, np.max(np.abs(sig))) * peak
    data = (np.clip(sig, -1, 1) * 32767).astype(np.int16)
    path = os.path.join(OUT, name + ".wav")
    with wave.open(path, "wb") as f:
        f.setnchannels(1)
        f.setsampwidth(2)
        f.setframerate(SR)
        f.writeframes(data.tobytes())
    meta = path + ".meta"
    if not os.path.exists(meta):  # keep the GUID once Unity knows the file
        with open(meta, "w") as f:
            f.write("fileFormatVersion: 2\nguid: %s\nDefaultImporter:\n  externalObjects: {}\n  userData: \n  assetBundleName: \n  assetBundleVariant: \n" % uuid.uuid4().hex)
    made[name] = data.astype(np.float64) / 32767
    return made[name]


# --- The signature: "the circuit SMACK" -------------------------------------------------------------------
def signature(rng, dur, body_f0, body_f1, body_tau, body_decay, formant, formant_decay, low_f0, low_f1, low_decay,
              snap_decay, zing, crackle, click=1.0, drive=1.8):
    dur = max(dur, 7 * max(body_decay, low_decay, formant_decay))  # room for every part to die away (trim_tail cuts the silence)
    t = times(dur)
    n = len(t)
    # 1. the click: one bright half cycle, the very first millisecond
    clk = np.where(t < 0.0011, np.sin(np.pi * t / 0.0011) * np.cos(2 * np.pi * 2600 * t), 0) * click
    # 2. the snap: a bright noise burst (1.5-7 kHz), gone in ~10 ms
    snap = bandpass(rng.standard_normal(n), 1500, 7000) * env(t, 0.0003, snap_decay) * 1.1
    # 3. the slap: a pitched "ack" falling fast, with its 2nd harmonic
    ph = sweep_phase(t, body_f0, body_f1, body_tau)
    slap = (np.sin(ph) + 0.32 * np.sin(2 * ph + 0.4) * env(t, 0.0005, body_decay * 0.45)) * env(t, 0.0008, body_decay)
    # 4. the fleshy formant: band of noise round `formant` Hz
    flesh = peak_band(rng.standard_normal(n), formant, 2.2) * env(t, 0.0006, formant_decay) * 1.4
    # 5. the low punch
    low = np.sin(sweep_phase(t, low_f0, low_f1, low_decay * 0.4)) * env(t, 0.002, low_decay)
    # 6. the trademark zing: A6 + E7 (a fifth), the slightest droop, and a fizz of bit-crushed crackle
    droop = 1 - 0.02 * (1 - np.exp(-t / 0.03))
    zp1 = 2 * np.pi * np.cumsum(1760 * droop) / SR
    zp2 = 2 * np.pi * np.cumsum(2637 * droop) / SR
    zing_sig = (np.sin(zp1) + 0.7 * np.sin(zp2)) * env(t, 0.001, 0.045) * zing
    fizz = np.round(rng.standard_normal(n) * 3) / 3  # coarse steps = an electric crackle
    fizz = highpass(fizz, 2500) * env(t, 0.0005, 0.012) * (rng.random(n) < 0.35) * crackle
    mix = clk + snap * 0.75 + slap * 0.95 + flesh * 0.45 + low * 0.8 + zing_sig * 0.22 + fizz * 0.25
    return softclip(mix, drive)


def tap(i):
    rng = np.random.default_rng(100 + i)
    k = 1 + (rng.random() - 0.5) * 0.14
    return signature(rng, 0.14, 760 * k, 280 * k, 0.010, 0.030, 1500 * k, 0.016, 210, 110, 0.035,
                     0.006, zing=0.75 + 0.3 * rng.random(), crackle=0.6, drive=1.5)


def smack(i):
    rng = np.random.default_rng(200 + i)
    k = 1 + (rng.random() - 0.5) * 0.14
    return signature(rng, 0.26, 540 * k, 170 * k, 0.018, 0.058, 950 * k, 0.030, 150, 62, 0.085,
                     0.009, zing=0.85 + 0.3 * rng.random(), crackle=0.9)


def whack(i):
    rng = np.random.default_rng(300 + i)
    k = 1 + (rng.random() - 0.5) * 0.12
    s = signature(rng, 0.42, 430 * k, 118 * k, 0.026, 0.085, 760 * k, 0.045, 125, 46, 0.15,
                  0.012, zing=0.9 + 0.3 * rng.random(), crackle=1.1, drive=2.2)
    return s


def kraack(i):
    rng = np.random.default_rng(400 + i)
    k = 1 + (rng.random() - 0.5) * 0.1
    core = signature(rng, 0.7, 380 * k, 96 * k, 0.03, 0.11, 640 * k, 0.06, 110, 38, 0.18,
                     0.016, zing=1.15, crackle=1.5, click=1.2, drive=2.6)
    t = times(len(core) / SR)
    n = len(t)
    # the explosive part: a dense crackling burst (grains of distorted noise) over the first 60 ms
    grains = np.zeros(n)
    for g in range(26):
        at = rng.random() ** 1.6 * 0.06
        u = np.clip(t - at, 0, None)
        grains += (t >= at) * bandpass(rng.standard_normal(n), 900, 5000) * np.exp(-u / 0.004) * (0.4 + rng.random() * 0.6)
    burst = softclip(grains * 0.9, 3.0) * env(t, 0.0005, 0.05)
    return softclip(core + burst * 0.55, 1.4)


# --- Layers -------------------------------------------------------------------------------------------
def thump(i):  # the bass layer: makes a hit feel heavy
    rng = np.random.default_rng(500 + i)
    t = times(1.2)
    f0 = 120 + 25 * rng.random()
    # one falling tone (a second low oscillator would beat against it: a "wub wub" wobble)
    body = np.sin(sweep_phase(t, f0, 42 + 6 * rng.random(), 0.045)) * env(t, 0.003, 0.15 + 0.03 * rng.random())
    knock = lowpass(rng.standard_normal(len(t)), 300) * env(t, 0.001, 0.02) * 2.5
    return softclip(body + knock, 1.6)


def crack(i):  # crunch / crack texture: physical force
    rng = np.random.default_rng(600 + i)
    t = times(0.45)
    n = len(t)
    sig = np.zeros(n)
    for g in range(14 + i * 3):
        at = rng.random() ** 2 * 0.07
        u = np.clip(t - at, 0, None)
        hi = 3000 + 3000 * rng.random()
        sig += (t >= at) * bandpass(rng.standard_normal(n), 700, hi) * np.exp(-u / (0.0025 + 0.004 * rng.random())) * (0.3 + rng.random())
    sig = softclip(sig * 1.2, 2.5) * env(t, 0.0004, 0.06)
    return sig


def boom(i):  # long sub tail for smashes (charge makes it louder)
    rng = np.random.default_rng(700 + i)
    t = times(2.0)
    n = len(t)
    sub = np.sin(sweep_phase(t, 75, 30, 0.2)) * env(t, 0.01, 0.3)
    rumble = lowpass(rng.standard_normal(n), 140, 3) * env(t, 0.015, 0.3) * 5
    air = bandpass(rng.standard_normal(n), 300, 1800) * env(t, 0.004, 0.18) * 0.5
    return softclip(sub + rumble * 0.5 + air * 0.4, 1.3)


def crit(i):  # the critical hit: KRA-THOOM with a bright ring and the circuit fizzing out
    rng = np.random.default_rng(800 + i)
    t = times(2.4)
    n = len(t)
    core = np.zeros(n)
    kr = kraack(i)
    core[: min(n, len(kr))] = kr[:n]
    ring = np.zeros(n)
    for f, a, d in ((1180, 1, 0.34), (2950, 0.7, 0.28), (4420, 0.5, 0.2), (6100, 0.3, 0.14), (1770, 0.6, 0.38)):
        ring += np.sin(2 * np.pi * f * (1 + 0.003 * i) * t + rng.random() * 6) * env(t, 0.002, d) * a
    sub = np.sin(sweep_phase(t, 95, 28, 0.25)) * env(t, 0.004, 0.32) * 1.2
    fizz = np.round(rng.standard_normal(n) * 2) / 2
    gate = (rng.random(n // 200 + 1) < 0.45).repeat(200)[:n]
    fizz = highpass(fizz, 3000) * gate * env(t, 0.02, 0.18) * 0.45
    return softclip(core * 0.85 + ring * 0.35 + sub + fizz, 1.5)


def meteor(i):  # a heavy downward impact
    rng = np.random.default_rng(900 + i)
    t = times(1.8)
    n = len(t)
    core = np.zeros(n)
    w = whack(i + 7)
    core[: min(n, len(w))] = w[:n]
    vwoom = np.sin(sweep_phase(t, 340, 38, 0.07)) * env(t, 0.002, 0.2) * 0.9
    rumble = lowpass(rng.standard_normal(n), 120, 3) * env(t, 0.02, 0.26) * 5
    return softclip(core * 0.7 + vwoom + rumble * 0.5, 1.6)


def launch_whoosh(i):  # sent flying: rushing air falling away
    rng = np.random.default_rng(1000 + i)
    dur = 0.55 + 0.15 * i
    t = times(dur * 2.2)
    n = len(t)
    fc = 2600 * np.exp(-t / (dur * 0.45)) + 350
    x = svf_sweep(rng.standard_normal(n), fc, 1.6)
    body = lowpass(rng.standard_normal(n), 500) * 3
    e = env(t, 0.008, dur * 0.35)
    return lowpass(x * 1.0 + body * 0.25, 7000) * e


# --- Shield, thuds, tech ------------------------------------------------------------------------------
def shield_hit(i, heavy=False):  # hollow, energetic: a bubble "thoom" with a ring
    rng = np.random.default_rng(1100 + i + (50 if heavy else 0))
    dur = 0.42 if heavy else 0.28
    t = times(dur * 2)
    n = len(t)
    f0 = (230 if heavy else 330) * (1 + (rng.random() - 0.5) * 0.1)
    bwomp = np.sin(sweep_phase(t, f0, f0 * 1.45, 0.05)) * env(t, 0.002, 0.07 if heavy else 0.05)
    hollow = comb(bandpass(rng.standard_normal(n), 400, 4000) * env(t, 0.0005, 0.012), 2.4 if heavy else 1.8, 0.86) * 0.35
    ring = sum(np.sin(2 * np.pi * f * t) * env(t, 0.001, d) * a for f, a, d in ((1240, 0.5, 0.12), (2890, 0.3, 0.08), (4170, 0.2, 0.05)))
    shimmer = highpass(rng.standard_normal(n), 5000) * env(t, 0.001, 0.03) * 0.3
    return softclip(bwomp + hollow + ring * (0.6 if heavy else 0.8) + shimmer, 1.4)


def land_thud(i):  # a body hitting the floor (knocked down, bounced)
    rng = np.random.default_rng(1200 + i)
    t = times(0.6)
    n = len(t)
    body = np.sin(sweep_phase(t, 105, 48, 0.03)) * env(t, 0.002, 0.08)
    dull = lowpass(rng.standard_normal(n), 600) * env(t, 0.001, 0.03) * 3
    slap = bandpass(rng.standard_normal(n), 900, 3000) * env(t, 0.0005, 0.008) * 0.6
    return softclip(body + dull * 0.6 + slap, 1.5)


def tech(i):  # a crisp recovery: a quick swish with a click
    rng = np.random.default_rng(1300 + i)
    t = times(0.32)
    n = len(t)
    fc = 1800 + 3500 * np.sin(np.pi * np.clip(t / 0.12, 0, 1))
    swish = svf_sweep(rng.standard_normal(n), fc, 1.2) * np.sin(np.pi * np.clip(t / 0.14, 0, 1))
    clk = np.where(t < 0.002, np.sin(np.pi * t / 0.002), 0) * 0.6
    return swish + clk


# --- Swings (separate from impacts: they play hit or miss) -----------------------------------------------
def swing(i, dur, lo, mid, hi_f, q, body=0.0, seed=0, sharp=1.0):
    rng = np.random.default_rng(1400 + seed * 10 + i)
    dur *= 1 + (rng.random() - 0.5) * 0.15
    t = times(dur)
    n = len(t)
    u = t / dur
    shape = np.sin(np.pi * np.clip(u, 0, 1) ** sharp)
    fc = lo + (mid - lo) * np.sin(np.pi * np.clip(u * 1.1, 0, 1)) + (hi_f - lo) * 0.0
    x = svf_sweep(rng.standard_normal(n), fc, q)
    if body > 0:
        x += lowpass(rng.standard_normal(n), 350) * body * 3
    return x * shape


def swing_light(i):
    return swing(i, 0.13, 900, 3200, 0, 1.4, seed=1, sharp=0.8)


def swing_heavy(i):
    return swing(i, 0.3, 300, 1300, 0, 1.0, body=0.35, seed=2, sharp=0.9)


def swing_kick(i):
    return swing(i, 0.19, 600, 4200, 0, 1.6, body=0.1, seed=3, sharp=0.6)


def swing_blade(i):  # cutting: high hiss plus a thin metallic "shing"
    rng = np.random.default_rng(1500 + i)
    s = swing(i, 0.22, 2500, 8000, 0, 1.8, seed=4, sharp=0.7)
    t = times(len(s) / SR)
    shing = sum(np.sin(2 * np.pi * f * t) * a for f, a in ((3350, 1), (5120, 0.6), (7380, 0.35))) * env(t, 0.03, 0.08) * 0.12
    return s + shing[: len(s)]


def swing_rapid(i):
    return swing(i, 0.075, 1400, 4500, 0, 1.6, seed=5, sharp=0.7)


def swing_energy(i):  # a release: a tone springing up with a fizzy rush
    rng = np.random.default_rng(1600 + i)
    t = times(0.64)
    n = len(t)
    tone = np.sin(sweep_phase(t, 1400, 260, 0.06)) * env(t, 0.004, 0.09) * 0.6
    rush = svf_sweep(rng.standard_normal(n), 900 + 4000 * np.exp(-t / 0.08), 1.2) * env(t, 0.003, 0.12)
    fizz = highpass(np.round(rng.standard_normal(n) * 2) / 2, 3000) * env(t, 0.001, 0.05) * 0.25
    return tone + rush + fizz


def charge(i):  # a smash starting to charge: a short rising shimmer
    rng = np.random.default_rng(1700 + i)
    t = times(1.10)
    n = len(t)
    ph = sweep_phase(t, 220, 880, 0.35)  # (glides up: f0 < f1)
    tone = (np.sin(ph) + 0.4 * np.sin(1.5 * ph)) * np.minimum(1, t / 0.4) * np.exp(-np.maximum(t - 0.42, 0) / 0.05) * 0.5
    air = svf_sweep(rng.standard_normal(n), 600 + 3000 * t / 0.55, 1.5) * np.minimum(1, t / 0.45) * np.exp(-np.maximum(t - 0.45, 0) / 0.04)
    return tone + air * 0.6


# --- Material / element layers (a character's or an attack's own flavour) ------------------------------------
def partials(t, spec, rng, detune=0.0):
    return sum(np.sin(2 * np.pi * f * (1 + detune) * t + rng.random() * 6) * env(t, 0.0008, d) * a for f, a, d in spec)


def mat_metal(i):  # clank
    rng = np.random.default_rng(2000 + i)
    t = times(0.80)
    s = partials(t, ((523, 1, 0.22), (1392, 0.7, 0.16), (2412, 0.5, 0.1), (3537, 0.35, 0.07), (4870, 0.2, 0.05)), rng, detune=(rng.random() - 0.5) * 0.08)
    clk = bandpass(rng.standard_normal(len(t)), 2000, 9000) * env(t, 0.0003, 0.004)
    return s * 0.6 + clk


def mat_robot(i):  # heavy mechanical: a low clunk, a servo whine, a rattle
    rng = np.random.default_rng(2100 + i)
    t = times(0.84)
    n = len(t)
    clunk = partials(t, ((176, 1, 0.12), (468, 0.7, 0.09), (884, 0.4, 0.06)), rng, detune=(rng.random() - 0.5) * 0.06)
    saw = 2 * ((np.cumsum(140 - 80 * np.minimum(1, t / 0.25)) / SR) % 1) - 1
    servo = lowpass(saw, 1800) * env(t, 0.02, 0.12) * 0.35
    rattle = bandpass(rng.standard_normal(n), 1500, 6000) * (np.sin(2 * np.pi * 38 * t) > 0.6) * env(t, 0.001, 0.08) * 0.4
    return clunk + servo + rattle


def mat_electric(i):  # zap
    rng = np.random.default_rng(2200 + i)
    t = times(0.52)
    n = len(t)
    saw = 2 * ((np.cumsum(110 + 40 * rng.standard_normal(n).cumsum() / np.sqrt(np.arange(1, n + 1)) ) / SR) % 1) - 1
    buzz = highpass(saw, 400) * env(t, 0.001, 0.09)
    crk = highpass(np.round(rng.standard_normal(n) * 2) / 2, 2500) * (rng.random(n) < 0.25) * env(t, 0.001, 0.06)
    return buzz * 0.6 + crk * 0.7


def mat_laser(i):  # an energy bolt landing: a falling "pew" ring with sizzle
    rng = np.random.default_rng(2300 + i)
    t = times(0.60)
    n = len(t)
    ph = sweep_phase(t, 2600 + 300 * i, 300, 0.035)
    pew = np.sin(ph) * np.sin(2 * np.pi * 63 * t + 1) * env(t, 0.001, 0.09)
    sizzle = highpass(rng.standard_normal(n), 4000) * env(t, 0.002, 0.07) * 0.5
    return pew + sizzle


def mat_wind(i):  # rushing wind gust
    rng = np.random.default_rng(2400 + i)
    t = times(0.90)
    n = len(t)
    fc = 600 + 2200 * np.sin(np.pi * np.clip(t / 0.4, 0, 1)) ** 0.7
    gust = svf_sweep(rng.standard_normal(n), fc, 0.9) * env(t, 0.012, 0.16)
    return gust + lowpass(rng.standard_normal(n), 300) * env(t, 0.01, 0.1) * 0.8


def mat_rock(i):  # rocky crunch: grains of stone and a thud
    rng = np.random.default_rng(2500 + i)
    t = times(0.70)
    n = len(t)
    s = np.zeros(n)
    for g in range(18):
        at = rng.random() ** 1.5 * 0.13
        u = np.clip(t - at, 0, None)
        s += (t >= at) * lowpass(rng.standard_normal(n), 1200 + 800 * rng.random()) * np.exp(-u / (0.006 + 0.01 * rng.random())) * (0.4 + rng.random())
    thud = np.sin(sweep_phase(t, 95, 45, 0.03)) * env(t, 0.002, 0.08)
    return softclip(s * 1.5, 2) * 0.7 + thud


def mat_water(i):  # splash with bubbles
    rng = np.random.default_rng(2600 + i)
    t = times(0.80)
    n = len(t)
    splash = bandpass(rng.standard_normal(n), 900, 6500) * env(t, 0.002, 0.08)
    bub = np.zeros(n)
    for b in range(10):
        at = 0.01 + rng.random() * 0.25
        u = np.clip(t - at, 0, None)
        f0 = 500 + rng.random() * 700
        bub += (t >= at) * np.sin(2 * np.pi * np.cumsum(f0 * (1 + 1.4 * np.minimum(1, u / 0.02))) / SR) * np.exp(-u / 0.018) * 0.5
    return splash + bub


def mat_fire(i):  # fiery burst: a whoomp with crackles
    rng = np.random.default_rng(2700 + i)
    t = times(0.90)
    n = len(t)
    whoomp = lowpass(rng.standard_normal(n), 900) * env(t, 0.01, 0.15) * 2.5
    crackles = highpass(rng.standard_normal(n), 2000) * (rng.random(n) < 0.012) * env(t, 0.005, 0.11) * 4
    return softclip(whoomp + crackles, 1.5)


def mat_spin(i):  # spinning energy (a whirling ball of chakra): a whirr that wobbles fast
    rng = np.random.default_rng(2800 + i)
    t = times(0.90)
    n = len(t)
    fc = 1400 + 900 * np.sin(2 * np.pi * (22 + 4 * i) * t)
    whirr = svf_sweep(rng.standard_normal(n), fc, 3.0) * env(t, 0.004, 0.16)
    tone = np.sin(2 * np.pi * np.cumsum(520 + 60 * np.sin(2 * np.pi * 22 * t)) / SR) * env(t, 0.004, 0.12) * 0.35
    return whirr + tone


def mat_cartoon(i):  # a cartoon "bonk": a springy wobbling tone and a wood-block click
    rng = np.random.default_rng(2900 + i)
    t = times(0.72)
    f = (300 + 40 * i) + 90 * np.sin(2 * np.pi * 17 * t) * np.exp(-t / 0.12)
    boing = np.sin(2 * np.pi * np.cumsum(f) / SR) * env(t, 0.001, 0.11)
    block = partials(t, ((820, 1, 0.025), (2140, 0.5, 0.015)), rng)
    return boing * 0.8 + block * 0.6


def mat_blade(i):  # a slicing hit
    rng = np.random.default_rng(3000 + i)
    t = times(0.64)
    shing = partials(t, ((3240, 1, 0.16), (5110, 0.6, 0.11), (7320, 0.4, 0.07)), rng, detune=0.01 * i)
    hiss = highpass(rng.standard_normal(len(t)), 5000) * env(t, 0.001, 0.05)
    return shing * 0.5 + hiss * 0.6


def mat_magic(i):  # sparkle and a soft chime
    rng = np.random.default_rng(3100 + i)
    t = times(0.90)
    n = len(t)
    s = np.zeros(n)
    for b in range(14):
        at = rng.random() * 0.25
        u = np.clip(t - at, 0, None)
        s += (t >= at) * np.sin(2 * np.pi * (2000 + rng.random() * 4000) * u) * np.exp(-u / 0.03) * 0.4
    chime = partials(t, ((1318, 1, 0.25), (1976, 0.6, 0.2)), rng)
    return s + chime * 0.4


def mat_goo(i):  # a squelch
    rng = np.random.default_rng(3200 + i)
    t = times(0.56)
    n = len(t)
    fc = 350 + 1300 * np.minimum(1, t / 0.12)
    return svf_sweep(lowpass(rng.standard_normal(n), 3000), fc, 4.0) * env(t, 0.004, 0.08)


def mat_jet(i):  # a burst of propulsion
    rng = np.random.default_rng(3300 + i)
    t = times(0.90)
    n = len(t)
    roar = lowpass(rng.standard_normal(n), 1500) * env(t, 0.006, 0.17) * 2
    hiss = bandpass(rng.standard_normal(n), 2000, 7000) * env(t, 0.004, 0.1) * 0.6
    pops = highpass(rng.standard_normal(n), 1000) * (rng.random(n) < 0.006) * env(t, 0.005, 0.1) * 3
    return softclip(roar + hiss + pops, 1.4)


def mat_ice(i):  # a crystalline crack
    rng = np.random.default_rng(3400 + i)
    t = times(0.60)
    crk = highpass(rng.standard_normal(len(t)), 3000) * env(t, 0.0003, 0.012)
    glass = partials(t, ((2210, 1, 0.12), (3870, 0.7, 0.09), (5530, 0.5, 0.06), (7960, 0.3, 0.04)), rng, detune=0.02 * i)
    return crk + glass * 0.45


def mat_wood(i):  # a knock
    rng = np.random.default_rng(3500 + i)
    t = times(0.36)
    return partials(t, ((455 * (1 + 0.04 * i), 1, 0.05), (1120, 0.6, 0.03), (2330, 0.25, 0.015)), rng)


def shield_break(i):  # the shield shattering: a glassy crash (a shower of bright shards), a hollow pop and a low drop
    rng = np.random.default_rng(3600 + i)
    t = times(1.6)
    n = len(t)
    pop = np.sin(sweep_phase(t, 420, 90, 0.05)) * env(t, 0.001, 0.09)
    crash = highpass(rng.standard_normal(n), 2500) * env(t, 0.0004, 0.05) * 1.2
    shards = np.zeros(n)
    for k in range(26):  # little pieces ringing out one after another
        at = int(SR * (0.002 + rng.random() ** 2 * 0.45))
        f = rng.uniform(2200, 7800)
        d = rng.uniform(0.02, 0.09)
        tt = t[: n - at]
        shards[at:] += np.sin(2 * np.pi * f * tt + rng.random() * 6) * env(tt, 0.0005, d) * rng.uniform(0.3, 1.0)
    drop = np.sin(sweep_phase(t, 160, 45, 0.18)) * env(t, 0.01, 0.22) * 0.8
    return softclip(pop * 0.9 + crash * 0.7 + shards * 0.35 + drop, 1.4)


def hit_finish(i):  # the finishing blow (a hit that will KO): a deep, slow BOOM under a cracking electric crash
    rng = np.random.default_rng(3700 + i)
    t = times(4.0)
    n = len(t)
    core = np.zeros(n)
    kr = kraack(i + 3)
    core[: min(n, len(kr))] = kr[:n]
    sub = np.sin(sweep_phase(t, 62, 24, 0.35)) * env(t, 0.006, 0.55) * 1.4
    rumble = lowpass(rng.standard_normal(n), 110, 3) * env(t, 0.02, 0.5) * 5
    gate = (rng.random(n // 160 + 1) < 0.5).repeat(160)[:n]
    zap = highpass(np.round(rng.standard_normal(n) * 2) / 2, 2000) * gate * env(t, 0.003, 0.22) * 0.5
    return softclip(core * 0.8 + sub + rumble * 0.45 + zap, 1.6)


# --- Originals in place of the prototype's supplied recordings ------------------------------------------------
def hit_punch(i):  # an unarmed punch landing: the signature, tighter and drier, with a knuckle click
    rng = np.random.default_rng(5100 + i)
    core = smack(i + 5)
    t = times(len(core) / SR)
    click = highpass(rng.standard_normal(len(t)), 3000) * env(t, 0.0004, 0.006) * 0.7
    body = np.sin(sweep_phase(t, 190, 85, 0.03)) * env(t, 0.002, 0.05) * 0.6
    return softclip(core * 0.8 + click + body, 1.3)


def hit_kick(i):  # a kick landing: heavier and lower than the punch, a thud under the snap
    rng = np.random.default_rng(5200 + i)
    core = whack(i + 5)
    t = times(len(core) / SR)
    thud = np.sin(sweep_phase(t, 130, 52, 0.05)) * env(t, 0.003, 0.09) * 0.9
    slap = bandpass(rng.standard_normal(len(t)), 700, 2600) * env(t, 0.001, 0.025) * 0.5
    return softclip(core * 0.7 + thud + slap, 1.3)


def swing_strike(i):  # a punch or kick cutting the air (played when it misses)
    return fade(swing(i, 0.2, 350, 1100, 2600, 1.1, body=0.15, seed=5300, sharp=1.3), 0, 40)


def shield_guard(i):  # a hit blocked: a hollow energy "thoom" and a bright shimmer
    rng = np.random.default_rng(5400 + i)
    t = times(0.45)
    thoom = np.sin(sweep_phase(t, 240, 120, 0.06)) * env(t, 0.002, 0.12)
    ring = (np.sin(2 * np.pi * 1320 * t) + 0.6 * np.sin(2 * np.pi * 1980 * t)) * env(t, 0.002, 0.09) * 0.35
    fizz = bandpass(rng.standard_normal(len(t)), 2500, 7000) * env(t, 0.001, 0.04) * 0.4
    return fade(softclip(thoom + ring + fizz, 1.2), 0, 120)


def blowaway(size):  # sent flying: a rush of air pulling away, longer and lower for bigger launches
    def make(i):
        rng = np.random.default_rng(5500 + 10 * size + i)
        dur = (0.5, 0.8, 1.15)[size]
        t = times(dur)
        n = rng.standard_normal(len(t))
        f0, f1 = ((1800, 600), (1400, 420), (1100, 300))[size]  # the band the rush sits in
        rush = bandpass(n, f1, f0)
        shape = env(t, dur * 0.06, dur * 0.35)
        tone_ = np.sin(sweep_phase(t, 900 - 200 * size, 260 - 60 * size, dur * 0.4)) * env(t, 0.01, dur * 0.3) * 0.12
        return fade(rush * shape + tone_, 0, dur * 400)
    return make


# --- Build ------------------------------------------------------------------------------------------
PEAKS = {  # per category: how hot the file is (CombatAudio's gains mix them; see the --report stack check)
    "hit_tap": 0.8, "hit_smack": 0.85, "hit_whack": 0.88, "hit_kraack": 0.9,
    "hit_thump": 0.7, "hit_crack": 0.5, "hit_boom": 0.6, "hit_crit": 0.85, "hit_meteor": 0.85, "launch_whoosh": 0.45,
    "shield_hit": 0.7, "shield_heavy": 0.75, "land_thud": 0.6, "tech": 0.45,
    "swing_light": 0.35, "swing_heavy": 0.45, "swing_kick": 0.4, "swing_blade": 0.4, "swing_rapid": 0.28, "swing_energy": 0.5, "charge": 0.35,
    "shield_break": 0.8, "hit_finish": 0.9,
    "hit_punch": 0.85, "hit_kick": 0.88, "swing_strike": 0.38, "shield_guard": 0.72,
    "launch_blowaway_s": 0.4, "launch_blowaway_m": 0.45, "launch_blowaway_l": 0.5,
}
MAT_PEAK = 0.55

BUILD = [
    ("hit_tap", tap, 4), ("hit_smack", smack, 4), ("hit_whack", whack, 4), ("hit_kraack", kraack, 3),
    ("hit_thump", thump, 3), ("hit_crack", crack, 3), ("hit_boom", boom, 2), ("hit_crit", crit, 2), ("hit_meteor", meteor, 2),
    ("launch_whoosh", launch_whoosh, 3),
    ("shield_hit", lambda i: shield_hit(i), 3), ("shield_heavy", lambda i: shield_hit(i, True), 2), ("land_thud", land_thud, 3), ("tech", tech, 2),
    ("swing_light", swing_light, 3), ("swing_heavy", swing_heavy, 3), ("swing_kick", swing_kick, 3), ("swing_blade", swing_blade, 3),
    ("swing_rapid", swing_rapid, 3), ("swing_energy", swing_energy, 2), ("charge", charge, 1),
    ("mat_metal", mat_metal, 3), ("mat_robot", mat_robot, 2), ("mat_electric", mat_electric, 2), ("mat_laser", mat_laser, 3),
    ("mat_wind", mat_wind, 2), ("mat_rock", mat_rock, 2), ("mat_water", mat_water, 2), ("mat_fire", mat_fire, 2), ("mat_spin", mat_spin, 2),
    ("mat_cartoon", mat_cartoon, 2), ("mat_blade", mat_blade, 2), ("mat_magic", mat_magic, 2), ("mat_goo", mat_goo, 2), ("mat_jet", mat_jet, 2),
    ("mat_ice", mat_ice, 2), ("mat_wood", mat_wood, 2),
    ("shield_break", shield_break, 2), ("hit_finish", hit_finish, 2),
    ("hit_punch", hit_punch, 2), ("hit_kick", hit_kick, 2), ("swing_strike", swing_strike, 3), ("shield_guard", shield_guard, 2),
    ("launch_blowaway_s", blowaway(0), 1), ("launch_blowaway_m", blowaway(1), 1), ("launch_blowaway_l", blowaway(2), 1),
]
ONLY = [a for a in sys.argv[1:] if not a.startswith("--")]  # categories to (re)build; none: all


def main():
    os.makedirs(OUT, exist_ok=True)
    folder_meta = OUT + ".meta"
    if not os.path.exists(folder_meta):
        with open(folder_meta, "w") as f:
            f.write("fileFormatVersion: 2\nguid: %s\nfolderAsset: yes\nDefaultImporter:\n  externalObjects: {}\n  userData: \n  assetBundleName: \n  assetBundleVariant: \n" % uuid.uuid4().hex)
    for cat, fn, count in BUILD:
        if ONLY and cat not in ONLY:
            continue
        for i in range(count):
            save("%s_%d" % (cat, i + 1), fn(i), PEAKS.get(cat, MAT_PEAK))
    print("wrote %d sounds to %s" % (len(made), os.path.relpath(OUT, REPO)))
    if REPORT:
        report()


def report():
    def stats(x):
        rms = np.sqrt(np.mean(x ** 2))
        mag = np.abs(np.fft.rfft(x))
        f = np.fft.rfftfreq(len(x), 1 / SR)
        centroid = np.sum(f * mag) / max(1e-9, np.sum(mag))
        low = np.sum(mag[f < 150] ** 2) / max(1e-9, np.sum(mag ** 2))
        return len(x) / SR, np.max(np.abs(x)), 20 * np.log10(max(rms, 1e-9)), centroid, low
    print("%-18s %6s %6s %7s %8s %6s" % ("sound", "len", "peak", "rms dB", "centroid", "low%"))
    for name in sorted(made):
        d, p, r, c, lo = stats(made[name])
        print("%-18s %6.2f %6.2f %7.1f %8.0f %5.0f%%" % (name, d, p, r, c, lo * 100))
    # The heaviest stack CombatAudio plays (CombatAudio.cs ImpactPlan, a fully charged smash that launches, plus a
    # character layer and the crit) at its gains: the mix must stay under full scale before the limiter.
    # (gains as Runtime/Audio/ImpactPlan.cs plans them, read off the roster report: a jab, a tilt, a heavy aerial, smashes
    # uncharged / fully charged with two character layers, a critical hit, a meteor)
    stacks = {
        "light jab": [("hit_tap_1", 0.60), ("mat_metal_1", 0.20)],
        "medium tilt": [("hit_smack_1", 0.78), ("hit_thump_1", 0.23)],
        "heavy aerial": [("hit_whack_1", 0.85), ("hit_thump_1", 0.48), ("hit_crack_1", 0.36), ("mat_robot_1", 0.43), ("mat_jet_1", 0.34), ("swing_light_1", 0.22)],
        "smash": [("hit_kraack_1", 0.88), ("hit_thump_1", 0.55), ("hit_crack_1", 0.47), ("hit_boom_1", 0.27), ("mat_blade_1", 0.48)],
        "full charge smash + 2 layers": [("hit_kraack_1", 0.88), ("hit_thump_1", 0.57), ("hit_crack_1", 0.49), ("hit_boom_1", 0.64), ("mat_robot_1", 0.54), ("mat_jet_1", 0.30)],
        "crit + layer": [("hit_crit_1", 0.88), ("hit_thump_1", 0.57), ("hit_crack_1", 0.49), ("hit_boom_1", 0.64), ("mat_metal_1", 0.5)],
        "meteor": [("hit_meteor_1", 0.88), ("hit_thump_1", 0.55), ("hit_crack_1", 0.46)],
    }
    # layers start a few ms apart, as ImpactPlan.Delay offsets them (their peaks don't stack; it reads as one punchier hit)
    delay = lambda cat: 0.0 if cat.startswith(("hit_tap", "hit_smack", "hit_whack", "hit_kraack", "hit_crit", "hit_meteor")) else \
        0.0015 if cat.startswith("hit_crack") else 0.006 if cat.startswith("hit_thump") else 0.012 if cat.startswith("hit_boom") else 0.008
    core_cats = ("hit_tap", "hit_smack", "hit_whack", "hit_kraack", "hit_crit", "hit_meteor")

    def fit(stack):  # ImpactPlan.Fit: the layers under the core give way to keep the stack within its budget
        peak = lambda c: PEAKS.get(c.rsplit("_", 1)[0], MAT_PEAK)
        core = sum(g * peak(c) for c, g in stack if c.startswith(core_cats))
        rest = sum(g * peak(c) for c, g in stack if not c.startswith(core_cats))
        if rest <= 0 or core + rest <= 1.22:
            return stack
        k = max(0.35, (1.22 - core) / rest)
        return [(c, g if c.startswith(core_cats) else g * k) for c, g in stack]

    for label, stack in stacks.items():
        stack = fit(stack)
        n = max(len(made[s]) for s, _ in stack) + int(SR * 0.02)
        mix = np.zeros(n)
        for s, g in stack:
            d = int(SR * delay(s))
            mix[d: d + len(made[s])] += made[s] * g
        # CombatAudioSettings master 0.75; over the MixLimiter's threshold (0.85) the limiter pulls it down
        print("%-30s peak x master 0.75: %.2f%s" % (label, np.max(np.abs(mix)) * 0.75, "  (limited)" if np.max(np.abs(mix)) * 0.75 > 0.85 else ""))


if __name__ == "__main__":
    main()
