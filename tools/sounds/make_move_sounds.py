#!/usr/bin/env python3
# =============================================================================
# tools/sounds/make_move_sounds.py
# The sounds of moving about and of each fighter's own gear and powers, synthesised from scratch like the hits
# (make_combat_sounds.py, whose DSP toolkit this uses). Original sounds; mono, 44.1 kHz, 16-bit.
#
#   move/     feet on each kind of floor, jumps, landings, dashes, skids, rolls, dodges, ledges, shields, grabs, respawns
#   darwin/   his mind powers (hum, pulse, grip), banana gun, forge and gauntlets, blade discs, portal, emotes
#   koko/     his twin blasters, the arm mounts opening and closing, rockets, lock-on
#   echo/     sonar pings, sonic blasts and beams, wings, the belt's tune
#   ui/       the menus' extra sounds (hover, tab, toggle, slide, pause, error, count, cash-in)
#   hazard/   each stage's own danger: announced, striking, landing
#   item/     what drops in to pick up: landing, eaten, worn, thrown, going off
#   stage/    a quiet bed for each stage (wind, jungle, harbour, city, machines), as seamless loops
#
#   python3 tools/sounds/make_move_sounds.py [folder or folder/name ...]    (none: everything)
# What plays when: StreamingAssets/data/sounds.json (CombatAudio.Moves.cs reads it).
# =============================================================================
# After running this, run tools/sounds/real/make_real_sounds.py: it lays the real recordings back over the sounds it owns.
import os, sys, uuid, wave
import numpy as np
import make_combat_sounds as C
from make_combat_sounds import times, env, sweep_phase, bandpass, lowpass, highpass, peak_band, svf_sweep, comb, softclip, trim_tail

SR = 44100
ROOT = os.path.abspath(os.path.join(C.OUT, ".."))
TAU = 2 * np.pi
SOUNDS = []


def sound(name, count, peak, loop=False):
    def keep(fn):
        SOUNDS.append((name, count, peak, loop, fn))
        return fn
    return keep


# --- bits ---------------------------------------------------------------------------------------------------
def nz(r, t):
    return r.standard_normal(len(t))


def bump(t, at, width):
    """A smooth hill of volume centred on `at`."""
    return np.exp(-0.5 * ((t - at) / width) ** 2)


def modes(t, spec, r, spread=0.015):
    """Struck material: (frequency, loudness, ring time) partials, each a little off so no two are alike."""
    return sum(a * np.sin(TAU * f * (1 + r.uniform(-spread, spread)) * t + r.uniform(0, 6)) * env(t, 0.0006, d) for f, a, d in spec)


def tone(t, f, shape=((1, 1.0),)):
    """A tone gliding along `f` (Hz per sample, or one number)."""
    ph = TAU * np.cumsum(np.broadcast_to(f, t.shape)) / SR
    return sum(a * np.sin(k * ph) for k, a in shape)


def glide(t, f0, f1, dur):
    return f0 * (f1 / f0) ** np.clip(t / dur, 0, 1)


def add(x, part, at, gain=1.0):
    i = int(at * SR)
    n = min(len(part), len(x) - i)
    if n > 0:
        x[i:i + n] += part[:n] * gain
    return x


def air(r, t, f0, f1, dur, q=1.2):
    """A rush of air whose pitch goes f0 -> f1."""
    return svf_sweep(nz(r, t), glide(t, f0, f1, dur), q)


def echo_tail(x, delay=0.085, fb=0.38, taps=4, dull=3200):
    """A few soft repeats, each darker: a bit of room."""
    y = np.concatenate([x, np.zeros(int(SR * delay * taps))])
    tap = x
    for k in range(1, taps):
        tap = lowpass(tap, dull / k) * fb
        i = int(SR * delay * k)
        y[i:i + len(tap)] += tap
    return y


def shimmer(r, t, base, n=9, rise=1.0, gap=0.05):
    """A scatter of small bells."""
    x = np.zeros_like(t)
    for k in range(n):
        f = base * r.choice([1, 1.25, 1.5, 2, 2.5, 3]) * rise ** (k / n)
        p = times(0.3)
        add(x, np.sin(TAU * f * p) * env(p, 0.002, 0.07), k * gap * r.uniform(0.7, 1.2), 0.6)
    return x


# --- move/: feet -----------------------------------------------------------------------------------------------
@sound("move/step_metal", 5, 0.42)
def step_metal(i, r):
    t = times(0.22)
    return (np.sin(sweep_phase(t, 150, 78, 0.012)) * env(t, 0.001, 0.026) * 0.9
            + modes(t, ((412, .22, .03), (742, .16, .026), (1190, .11, .02), (1985, .06, .014)), r, 0.04)
            + bandpass(nz(r, t), 1800, 6000) * env(t, 0.0005, 0.006) * 0.35)


@sound("move/step_wood", 5, 0.42)
def step_wood(i, r):
    t = times(0.2)
    return (modes(t, ((172, .9, .026), (318, .5, .02), (566, .25, .014)), r, 0.05)
            + bandpass(nz(r, t), 900, 3500) * env(t, 0.0006, 0.007) * 0.4)


@sound("move/step_stone", 5, 0.4)
def step_stone(i, r):
    t = times(0.2)
    grit = bandpass(nz(r, t), 1600, 7000) * (env(t, 0.001, 0.012) + 0.35 * bump(t, 0.035 + 0.01 * r.random(), 0.012))
    return np.sin(sweep_phase(t, 130, 70, 0.012)) * env(t, 0.001, 0.02) + grit * 0.5


@sound("move/step_grass", 5, 0.34)
def step_grass(i, r):
    t = times(0.24)
    blades = sum(bump(t, r.uniform(0.01, 0.09), r.uniform(0.004, 0.012)) for _ in range(7))
    return lowpass(nz(r, t), 220) * env(t, 0.004, 0.03) * 2.2 + bandpass(nz(r, t), 1800, 7500) * blades * 0.3


@sound("move/land", 4, 0.55)
def land(i, r):
    t = times(0.32)
    cloth = bandpass(nz(r, t), 500, 2600) * (env(t, 0.004, 0.03) + 0.4 * bump(t, 0.07, 0.02))
    return np.sin(sweep_phase(t, 165, 62, 0.02)) * env(t, 0.001, 0.05) * 1.1 + lowpass(nz(r, t), 500) * env(t, 0.001, 0.02) + cloth * 0.45


@sound("move/jump", 4, 0.4)
def jump(i, r):
    t = times(0.26)
    kick = np.sin(sweep_phase(t, 170, 95, 0.02)) * env(t, 0.001, 0.022) * 0.7
    scuff = bandpass(nz(r, t), 900, 3600) * env(t, 0.001, 0.014) * 0.5
    lift = air(r, t, 480, 1900, 0.17, 1.1) * np.sin(np.pi * np.clip(t / 0.2, 0, 1)) ** 1.3
    return kick + scuff + lift * 0.9


@sound("move/djump", 4, 0.42)
def djump(i, r):
    t = times(0.3)
    puff = lowpass(nz(r, t), 700) * env(t, 0.004, 0.03) * 1.6
    lift = air(r, t, 700, 3000, 0.16, 1.4) * np.sin(np.pi * np.clip(t / 0.2, 0, 1)) ** 1.1
    fwip = tone(t, glide(t, 330, 760, 0.12)) * np.sin(np.pi * np.clip(t / 0.15, 0, 1)) * 0.22
    return puff + lift + fwip


@sound("move/dash", 4, 0.42)
def dash(i, r):
    t = times(0.3)
    scuff = bandpass(nz(r, t), 700, 3200) * env(t, 0.001, 0.022)
    rush = air(r, t, 420, 1700, 0.2, 1.0) * np.sin(np.pi * np.clip(t / 0.24, 0, 1)) ** 1.2
    return scuff * 0.8 + rush + lowpass(nz(r, t), 260) * env(t, 0.002, 0.03)


@sound("move/skid", 3, 0.34)
def skid(i, r):
    t = times(0.34)
    rough = 0.55 + 0.45 * np.sign(np.sin(TAU * np.cumsum(glide(t, 95, 48, 0.3)) / SR))
    rub = svf_sweep(nz(r, t), glide(t, 2600, 1100, 0.28), 1.3) * lowpass(rough, 900)
    return rub * np.minimum(1, t / 0.01) * np.exp(-np.maximum(t - 0.12, 0) / 0.05)


@sound("move/roll", 3, 0.4)
def roll(i, r):
    t = times(0.46)
    x = bandpass(nz(r, t), 350, 2200) * np.sin(np.pi * np.clip(t / 0.4, 0, 1)) * 0.35
    for at in (0.02, 0.15, 0.29):
        p = times(0.12)
        add(x, np.sin(sweep_phase(p, 140, 75, 0.015)) * env(p, 0.002, 0.024), at + r.uniform(-0.01, 0.01), 0.7)
    return x


@sound("move/dodge", 4, 0.4)
def dodge(i, r):
    t = times(0.26)
    x = air(r, t, 2600, 800, 0.2, 1.6) * np.sin(np.pi * np.clip(t / 0.22, 0, 1)) ** 0.8
    return comb(x, 1.6 + 0.3 * i, 0.45)


@sound("move/airdodge", 3, 0.42)
def airdodge(i, r):
    t = times(0.42)
    x = air(r, t, 800, 2900, 0.12, 1.3) * bump(t, 0.09, 0.045) + air(r, t, 2600, 700, 0.34, 1.2) * bump(t, 0.2, 0.07) * 0.6
    return comb(x, 2.4, 0.4) + tone(t, glide(t, 620, 990, 0.12)) * bump(t, 0.07, 0.03) * 0.15


@sound("move/fastfall", 3, 0.26)
def fastfall(i, r):
    t = times(0.24)
    return air(r, t, 3400, 900, 0.18, 2.2) * bump(t, 0.07, 0.04) + tone(t, glide(t, 1500, 520, 0.14)) * bump(t, 0.05, 0.028) * 0.35


@sound("move/ledge", 3, 0.48)
def ledge(i, r):
    t = times(0.26)
    slap = bandpass(nz(r, t), 900, 4200) * env(t, 0.0006, 0.012)
    second = bandpass(nz(r, t), 700, 3000) * env(np.maximum(t - 0.035, 0), 0.001, 0.012) * (t > 0.035) * 0.6
    return slap + second + modes(t, ((240, .7, .035), (505, .35, .028), (1240, .15, .02)), r, 0.03)


@sound("move/walljump", 3, 0.45)
def walljump(i, r):
    return add(np.pad(land(i, r), (0, 3000)) * 0.6, jump(i, r), 0.03, 1.4)


@sound("move/shield_up", 3, 0.42)
def shield_up(i, r):
    t = times(0.4)
    f = glide(t, 190, 430, 0.12)
    body = tone(t, f, ((1, 1), (1.5, .5), (2.01, .3))) * np.minimum(1, t / 0.012) * np.exp(-np.maximum(t - 0.08, 0) / 0.07)
    return body * (1 + 0.2 * np.sin(TAU * 38 * t)) + air(r, t, 900, 4200, 0.16, 1.8) * bump(t, 0.08, 0.04) * 0.5


@sound("move/shield_down", 2, 0.3)
def shield_down(i, r):
    t = times(0.28)
    f = glide(t, 420, 170, 0.14)
    return tone(t, f, ((1, 1), (1.5, .4))) * env(t, 0.006, 0.05) + air(r, t, 3200, 900, 0.14, 1.6) * bump(t, 0.05, 0.03) * 0.4


@sound("move/grab_catch", 3, 0.62)
def grab_catch(i, r):
    t = times(0.3)
    hold = lowpass(nz(r, t), 900) * env(t, 0.001, 0.016) * 1.4 + np.sin(sweep_phase(t, 210, 90, 0.014)) * env(t, 0.001, 0.035)
    grip = bandpass(nz(r, t), 700, 2600) * bump(t, 0.06, 0.014) * 0.7
    creak = modes(np.maximum(t - 0.045, 0), ((305, .3, .03), (610, .16, .02)), r) * (t > 0.045)
    return hold + grip + creak


@sound("move/grab_miss", 3, 0.36)
def grab_miss(i, r):
    t = times(0.24)
    snap = bandpass(nz(r, t), 1200, 4500) * env(np.maximum(t - 0.09, 0), 0.0006, 0.009) * (t > 0.09)
    return air(r, t, 700, 2400, 0.12, 1.5) * bump(t, 0.06, 0.03) + snap * 0.8


@sound("move/throw", 3, 0.5)
def throw(i, r):
    t = times(0.44)
    heave = air(r, t, 320, 1500, 0.24, 1.0) * bump(t, 0.17, 0.07)
    flap = bandpass(nz(r, t), 600, 2600) * (0.5 + 0.5 * np.sin(TAU * 29 * t)) * bump(t, 0.2, 0.06) * 0.45
    return heave + flap + lowpass(nz(r, t), 240) * bump(t, 0.17, 0.05) * 1.5


@sound("move/release", 2, 0.42)
def release(i, r):
    t = times(0.22)
    return bandpass(nz(r, t), 800, 3600) * env(t, 0.0008, 0.016) + tone(t, glide(t, 300, 560, 0.08)) * env(t, 0.002, 0.03) * 0.5


@sound("move/respawn", 1, 0.5)
def respawn(i, r):
    t = times(1.5)
    pad = sum(tone(t, f * (1 + 0.002 * k)) for k, f in enumerate((262, 392, 523, 659))) * np.minimum(1, t / 0.25) * np.exp(-np.maximum(t - 0.45, 0) / 0.25) * 0.22
    return pad + shimmer(r, t, 1046, 12, 1.5, 0.045) * 0.35 + air(r, t, 500, 3200, 0.5, 1.4) * bump(t, 0.35, 0.16) * 0.5


@sound("move/respawn_go", 2, 0.4)
def respawn_go(i, r):
    t = times(0.4)
    return tone(t, glide(t, 780, 330, 0.16), ((1, 1), (2, .3))) * env(t, 0.004, 0.06) * 0.6 + air(r, t, 3000, 800, 0.24, 1.3) * bump(t, 0.09, 0.05)


# --- darwin/ ------------------------------------------------------------------------------------------------------
def psy(t, f, wob=5.5, depth=0.035):
    """The mind-power voice: three close tones beating against each other, swimming in pitch."""
    f = np.broadcast_to(f, t.shape) * (1 + depth * np.sin(TAU * wob * t))
    return (tone(t, f) + tone(t, f * 1.007) + 0.55 * tone(t, f * 1.498) + 0.3 * tone(t, f * 2.996)) * (1 + 0.35 * np.sin(TAU * 27 * t))


@sound("darwin/hum", 3, 0.42)
def d_hum(i, r):
    t = times(0.7)
    x = psy(t, glide(t, 150, 320 + 20 * i, 0.4)) * np.minimum(1, t / 0.18) * np.exp(-np.maximum(t - 0.34, 0) / 0.07)
    return x + air(r, t, 700, 3800, 0.4, 2.0) * bump(t, 0.32, 0.1) * 0.9


@sound("darwin/pulse", 3, 0.62)
def d_pulse(i, r):
    t = times(0.7)
    wom = psy(t, glide(t, 520 - 25 * i, 105, 0.22), 9) * env(t, 0.003, 0.11)
    return echo_tail(softclip(wom * 0.5, 1.4) + air(r, t, 5200, 900, 0.3, 1.5) * env(t, 0.002, 0.07) * 0.7, 0.07, 0.3, 3)


@sound("darwin/grip", 2, 0.55)
def d_grip(i, r):
    t = times(0.55)
    suck = psy(t, glide(t, 210, 620, 0.2), 14) * (t / 0.2) ** 2 * (t < 0.2)
    lock = modes(np.maximum(t - 0.2, 0), ((640, .8, .06), (967, .5, .05), (1930, .25, .04)), r) * (t > 0.2)
    return suck * 0.55 + lock + air(r, t, 700, 4200, 0.2, 1.8) * bump(t, 0.17, 0.04)


@sound("darwin/lift", 2, 0.5)
def d_lift(i, r):
    t = times(0.8)
    return psy(t, glide(t, 130, 390, 0.5), 7, 0.05) * bump(t, 0.32, 0.15) + air(r, t, 400, 2600, 0.5, 1.4) * bump(t, 0.36, 0.13)


@sound("darwin/gun_up", 1, 0.42)
def d_gun_up(i, r):
    t = times(0.66)
    whine = tone(t, glide(t, 240, 1750, 0.5), ((1, 1), (2, .35), (3, .15))) * np.minimum(1, t / 0.1) * np.exp(-np.maximum(t - 0.5, 0) / 0.03)
    blips = sum(bump(t, 0.08 + k * 0.105, 0.012) for k in range(5)) * tone(t, 1320, ((1, 1), (3, .2)))
    return whine * 0.55 + blips * 0.5


@sound("darwin/gun_shot", 2, 0.72)
def d_gun_shot(i, r):
    t = times(0.75)
    f = glide(t, 2300, 170, 0.22)
    beam = softclip(tone(t, f, ((1, 1), (2, .5), (3, .35))) * (1 + 0.4 * np.sin(TAU * 71 * t)) * env(t, 0.002, 0.13), 2.2)
    kick = np.sin(sweep_phase(t, 190, 48, 0.03)) * env(t, 0.001, 0.1)
    return echo_tail(beam * 0.7 + kick + highpass(nz(r, t), 3500) * env(t, 0.001, 0.05) * 0.4, 0.09, 0.3, 3)


@sound("darwin/gun_throw", 1, 0.45)
def d_gun_throw(i, r):
    t = times(0.75)
    spin = 0.5 + 0.5 * np.sin(TAU * np.cumsum(glide(t, 9, 19, 0.7)) / SR)
    return air(r, t, 700, 1900, 0.6, 1.5) * spin ** 2 * bump(t, 0.3, 0.17) + tone(t, 210 + 60 * spin) * bump(t, 0.3, 0.17) * 0.2


@sound("darwin/forge", 4, 0.6)
def d_forge(i, r):
    t = times(0.5)
    clang = modes(t, ((1040, .8, .09), (1717, .55, .07), (2560, .4, .055), (3890, .25, .04), (415, .4, .05)), r, 0.02)
    sparks = highpass(nz(r, t), 4000) * (r.random(len(t)) < 0.02 + 0.2 * np.exp(-t / 0.05)) * env(t, 0.001, 0.11)
    return clang + sparks * 0.9 + np.sin(sweep_phase(t, 230, 80, 0.012)) * env(t, 0.001, 0.03) * 0.8


@sound("darwin/gauntlet_on", 1, 0.62)
def d_gauntlet_on(i, r):
    t = times(1.0)
    x = np.zeros_like(t)
    for k, at in enumerate((0.0, 0.11, 0.2)):
        p = times(0.2)
        add(x, modes(p, ((520 + 130 * k, .7, .03), (1180 + 90 * k, .4, .022), (150, .9, .03)), r) + bandpass(nz(r, p), 1500, 5500) * env(p, 0.0005, 0.007) * 0.6, at)
    q = times(0.7)
    return add(x, tone(q, glide(q, 180, 720, 0.25), ((1, 1), (2, .4), (3, .2))) * np.minimum(1, q / 0.05) * np.exp(-np.maximum(q - 0.25, 0) / 0.1) * 0.6, 0.28)


@sound("darwin/rip", 2, 0.72)
def d_rip(i, r):
    t = times(0.85)
    crumble = bandpass(nz(r, t), 250, 3200) * lowpass((r.random(len(t)) < 0.012).astype(float), 260) * 26
    return lowpass(nz(r, t), 160) * bump(t, 0.16, 0.09) * 5 + crumble * np.exp(-t / 0.2) + np.sin(sweep_phase(t, 95, 45, 0.08)) * env(t, 0.02, 0.14)


@sound("darwin/disc_up", 1, 0.45)
def d_disc_up(i, r):
    t = times(0.62)
    f = glide(t, 380, 1480, 0.45)
    ring = (np.sin(TAU * 2310 * t) + 0.6 * np.sin(TAU * 3475 * t)) * (0.5 + 0.5 * np.sin(TAU * np.cumsum(glide(t, 14, 62, 0.45)) / SR))
    return (tone(t, f, ((1, .6), (2.76, .25))) + ring * 0.35) * np.minimum(1, t / 0.22) * np.exp(-np.maximum(t - 0.45, 0) / 0.05)


@sound("darwin/disc_throw", 2, 0.58)
def d_disc_throw(i, r):
    t = times(0.7)
    chop = 0.45 + 0.55 * np.abs(np.sin(TAU * np.cumsum(glide(t, 48, 21, 0.6)) / SR))
    shing = modes(t, ((2310, .5, .16), (3475, .35, .13), (5210, .2, .09)), r)
    return shing * chop + air(r, t, 4200, 1100, 0.4, 1.5) * env(t, 0.006, 0.13) * chop * 1.2


@sound("darwin/portal", 1, 0.72)
def d_portal(i, r):
    t = times(1.7)
    whirl = air(r, t, 260, 1500, 0.8, 1.6) * (0.6 + 0.4 * np.sin(TAU * np.cumsum(glide(t, 4, 15, 1.1)) / SR)) * np.minimum(1, t / 0.12) * np.exp(-np.maximum(t - 0.9, 0) / 0.22)
    deep = softclip(psy(t, glide(t, 210, 62, 0.4), 6, 0.06) * env(t, 0.004, 0.42), 1.3)
    return whirl * 1.5 + deep + shimmer(r, t, 880, 10, 1.6, 0.08) * 0.3


@sound("darwin/step_behind", 1, 0.55)
def d_step_behind(i, r):
    t = times(0.5)
    return psy(t, glide(t, 900, 180, 0.12), 20) * env(t, 0.002, 0.05) * 0.5 + psy(np.maximum(t - 0.13, 0), glide(np.maximum(t - 0.13, 0), 200, 820, 0.1), 20) * bump(t, 0.21, 0.04) * 0.5 + air(r, t, 4200, 600, 0.3, 1.5) * bump(t, 0.12, 0.06)


@sound("darwin/chest", 3, 0.62)
def d_chest(i, r):
    t = times(0.3)
    return np.sin(sweep_phase(t, 148 + 8 * i, 74, 0.03)) * env(t, 0.001, 0.07) + lowpass(nz(r, t), 700) * env(t, 0.0008, 0.012) + modes(t, ((232, .35, .05),), r)


@sound("darwin/page", 3, 0.34)
def d_page(i, r):
    t = times(0.36)
    crackle = lowpass((r.random(len(t)) < 0.02).astype(float), 1500) * 12
    return bandpass(nz(r, t), 2200, 9000) * (bump(t, 0.08, 0.035) + 0.7 * bump(t, 0.2, 0.03)) * (0.6 + crackle * 0.5)


@sound("darwin/book_shut", 1, 0.55)
def d_book(i, r):
    t = times(0.3)
    return lowpass(nz(r, t), 900) * env(t, 0.001, 0.018) * 1.5 + np.sin(sweep_phase(t, 190, 100, 0.012)) * env(t, 0.001, 0.035) + bandpass(nz(r, t), 2000, 7000) * env(t, 0.004, 0.03) * 0.25


@sound("darwin/idea", 1, 0.5)
def d_idea(i, r):
    t = times(1.1)
    ding = modes(t, ((1568, .9, .28), (3136, .35, .16), (4720, .18, .1)), r, 0.001) + modes(np.maximum(t - 0.11, 0), ((2093, .8, .3), (4186, .3, .15)), r, 0.001) * (t > 0.11)
    return ding + bandpass(nz(r, t), 3000, 9000) * env(t, 0.0005, 0.004)


# --- koko/ --------------------------------------------------------------------------------------------------------
def blast(t, r, f0, f1, tau, body, crackle, drive=1.8):
    """A blaster shot: a falling tone over a dry kick and a spit of noise."""
    x = tone(t, f1 + (f0 - f1) * np.exp(-t / tau), ((1, 1), (2, .45), (3, .3)))
    return softclip(x * env(t, 0.0008, tau * 1.5) * 0.8 + np.sin(sweep_phase(t, 210, 60, 0.014)) * env(t, 0.0008, body) + bandpass(nz(r, t), 1500, 8000) * env(t, 0.0005, crackle) * 0.8, drive)


@sound("koko/shot", 5, 0.52)
def k_shot(i, r):
    t = times(0.3)
    return blast(t, r, 1900 + 120 * i, 320, 0.03, 0.035, 0.014)


@sound("koko/heavy", 2, 0.72)
def k_heavy(i, r):
    t = times(0.65)
    return echo_tail(blast(t, r, 1150, 120, 0.075, 0.12, 0.05, 2.4), 0.08, 0.28, 3)


@sound("koko/scatter", 3, 0.68)
def k_scatter(i, r):
    t = times(0.45)
    return blast(t, r, 1400, 180, 0.04, 0.08, 0.055, 2.6) + highpass(nz(r, t), 2500) * env(t, 0.0006, 0.05) * 0.35


@sound("koko/charge", 1, 0.42)
def k_charge(i, r):
    t = times(0.5)
    f = glide(t, 180, 1150, 0.38)
    return tone(t, f, ((1, 1), (2, .5), (3, .35), (5, .15))) * (0.6 + 0.4 * np.sin(TAU * 46 * t)) * np.minimum(1, t / 0.06) * np.exp(-np.maximum(t - 0.37, 0) / 0.03)


@sound("koko/beam", 1, 0.76)
def k_beam(i, r):
    t = times(1.0)
    f = 210 + 700 * np.exp(-t / 0.05) + 8 * np.sin(TAU * 11 * t)
    x = tone(t, f, ((1, 1), (2, .7), (3, .55), (4.02, .4), (6.01, .25))) * (0.75 + 0.25 * np.sin(TAU * 53 * t))
    return softclip((x + bandpass(nz(r, t), 1200, 7000) * 0.7) * np.minimum(1, t / 0.004) * np.exp(-np.maximum(t - 0.28, 0) / 0.13), 1.7) + np.sin(sweep_phase(t, 170, 44, 0.05)) * env(t, 0.001, 0.16)


@sound("koko/mount", 2, 0.52)
def k_mount(i, r):
    t = times(0.5)
    servo = tone(t, glide(t, 260, 690, 0.2) if i == 0 else glide(t, 690, 260, 0.2), ((1, .7), (2, .5), (3, .3))) * bump(t, 0.13, 0.06) * 0.5
    x = servo
    for at, f in ((0.0, 620), (0.24, 480), (0.29, 890)):
        p = times(0.16)
        add(x, modes(p, ((f, .8, .02), (f * 2.3, .4, .014)), r) + bandpass(nz(r, p), 1800, 7000) * env(p, 0.0004, 0.005), at)
    return x


@sound("koko/twirl", 3, 0.38)
def k_twirl(i, r):
    t = times(0.42)
    spin = np.abs(np.sin(TAU * np.cumsum(glide(t, 13, 8, 0.4)) / SR)) ** 3
    return bandpass(nz(r, t), 900, 4200) * spin * bump(t, 0.17, 0.1) + modes(np.maximum(t - 0.3, 0), ((1450, .4, .016), (2700, .2, .01)), r) * (t > 0.3)


@sound("koko/click", 3, 0.42)
def k_click(i, r):
    t = times(0.12)
    return modes(t, ((1750 + 180 * i, .6, .009), (3300, .4, .006), (720, .3, .012)), r) + bandpass(nz(r, t), 2500, 9000) * env(t, 0.0003, 0.003)


@sound("koko/rocket", 3, 0.7)
def k_rocket(i, r):
    t = times(0.85)
    roar = lowpass(nz(r, t), 900) * 1.6 + bandpass(nz(r, t), 900, 4500) * 0.5
    return roar * np.minimum(1, t / 0.012) * np.exp(-t / 0.17) + np.sin(sweep_phase(t, 150, 50, 0.03)) * env(t, 0.001, 0.09) + air(r, t, 900, 3300, 0.5, 1.2) * bump(t, 0.2, 0.12)


@sound("koko/thrust", 3, 0.6)
def k_thrust(i, r):
    t = times(0.55)
    return softclip((lowpass(nz(r, t), 700) * 1.6 + bandpass(nz(r, t), 1500, 6000) * 0.4) * np.minimum(1, t / 0.008) * np.exp(-np.maximum(t - 0.08, 0) / 0.08), 1.4) + tone(t, glide(t, 120, 260, 0.2)) * env(t, 0.004, 0.09) * 0.4


@sound("koko/lock", 1, 0.42)
def k_lock(i, r):
    t = times(0.5)
    x = np.zeros_like(t)
    for at, f, d in ((0, 1480, .025), (0.09, 1480, .025), (0.18, 2217, .09)):
        p = times(0.3)
        add(x, tone(p, f, ((1, 1), (3, .2))) * env(p, 0.001, d), at)
    return x


@sound("koko/shock", 2, 0.68)
def k_shock(i, r):
    t = times(0.6)
    return np.sin(sweep_phase(t, 240, 46, 0.05)) * env(t, 0.001, 0.14) + air(r, t, 2600, 350, 0.3, 1.2) * env(t, 0.003, 0.09)


@sound("koko/sling", 1, 0.45)
def k_sling(i, r):
    t = times(0.4)
    return tone(t, glide(t, 420, 1900, 0.14), ((1, 1), (1.5, .4))) * env(t, 0.003, 0.05) + air(r, t, 1200, 5200, 0.2, 1.6) * bump(t, 0.1, 0.05)


# --- echo/ --------------------------------------------------------------------------------------------------------
def sonar(t, f, d):
    return tone(t, f * (1 + 0.02 * np.exp(-t / 0.01)), ((1, 1), (2, .25), (2.76, .12))) * env(t, 0.0015, d)


@sound("echo/ping", 4, 0.45)
def e_ping(i, r):
    t = times(0.4)
    return echo_tail(sonar(t, (1320, 1480, 1660, 1760)[i], 0.07) + bandpass(nz(r, t), 4000, 11000) * env(t, 0.0005, 0.004) * 0.4, 0.075, 0.42, 4, 5200)


@sound("echo/pop", 4, 0.55)
def e_pop(i, r):
    t = times(0.34)
    wub = tone(t, glide(t, 880 + 70 * i, 210, 0.07), ((1, 1), (2, .4))) * env(t, 0.0015, 0.05)
    return echo_tail(softclip(wub + air(r, t, 6000, 1800, 0.12, 1.6) * env(t, 0.001, 0.03), 1.5), 0.055, 0.32, 3, 4200)


@sound("echo/wave", 3, 0.62)
def e_wave(i, r):
    t = times(0.6)
    x = tone(t, glide(t, 640 - 40 * i, 95, 0.2), ((1, 1), (1.5, .4), (2, .3))) * (0.7 + 0.3 * np.sin(TAU * 33 * t)) * env(t, 0.003, 0.11)
    return echo_tail(softclip(x, 1.6) + air(r, t, 3800, 700, 0.25, 1.4) * env(t, 0.003, 0.07) * 0.6, 0.075, 0.34, 3)


@sound("echo/gather", 2, 0.4)
def e_gather(i, r):
    t = times(0.55)
    pulse = 0.5 + 0.5 * np.sin(TAU * np.cumsum(glide(t, 12, 44, 0.4)) / SR)
    return tone(t, glide(t, 260, 1250, 0.4), ((1, 1), (2, .3))) * pulse * np.minimum(1, t / 0.12) * np.exp(-np.maximum(t - 0.38, 0) / 0.04) + air(r, t, 1200, 6500, 0.42, 2) * bump(t, 0.34, 0.08) * 0.7


@sound("echo/blast", 2, 0.78)
def e_blast(i, r):
    t = times(0.95)
    drop = softclip(np.sin(sweep_phase(t, 420, 41, 0.06)) * env(t, 0.001, 0.24) * 1.5, 1.8)
    shriek = tone(t, glide(t, 3400, 900, 0.18), ((1, 1), (1.02, .8))) * env(t, 0.002, 0.07) * 0.4
    return echo_tail(drop + shriek + bandpass(nz(r, t), 700, 8000) * env(t, 0.001, 0.08) * 0.8, 0.1, 0.33, 4)


@sound("echo/beam", 1, 0.66)
def e_beam(i, r):
    t = times(1.0)
    rings = 0.45 + 0.55 * np.abs(np.sin(TAU * 17 * t)) ** 0.6
    x = (tone(t, 740 + 260 * np.exp(-t / 0.05), ((1, 1), (1.5, .5), (2, .35))) + tone(t, 1488)) * rings
    return echo_tail(softclip(x * np.minimum(1, t / 0.005) * np.exp(-np.maximum(t - 0.42, 0) / 0.1), 1.3) + np.sin(sweep_phase(t, 180, 60, 0.03)) * env(t, 0.001, 0.09), 0.08, 0.3, 3)


@sound("echo/disc", 1, 0.55)
def e_disc(i, r):
    t = times(0.7)
    return (sonar(t, 990, 0.16) + sonar(np.maximum(t - 0.05, 0), 1485, 0.14) * (t > 0.05) * 0.7) * (0.6 + 0.4 * np.sin(TAU * 24 * t)) + air(r, t, 1500, 4500, 0.3, 1.8) * bump(t, 0.12, 0.07) * 0.8


@sound("echo/flap", 5, 0.5)
def e_flap(i, r):
    t = times(0.32)
    leather = bandpass(nz(r, t), 160, 1100) * bump(t, 0.07, 0.026) * 1.7
    snap = bandpass(nz(r, t), 1100, 4200) * bump(t, 0.1, 0.009) * 0.6
    return leather + snap + lowpass(nz(r, t), 170) * bump(t, 0.08, 0.03) * 2


@sound("echo/dive", 1, 0.5)
def e_dive(i, r):
    t = times(0.8)
    return tone(t, glide(t, 1900, 480, 0.6)) * bump(t, 0.3, 0.17) * 0.35 + air(r, t, 3600, 900, 0.65, 1.6) * bump(t, 0.32, 0.17)


@sound("echo/tether", 2, 0.5)
def e_tether(i, r):
    t = times(0.45)
    return tone(t, glide(t, 420, 1500, 0.09), ((1, 1), (2, .4))) * env(t, 0.003, 0.06) + modes(np.maximum(t - 0.1, 0), ((1180, .5, .05), (1770, .3, .04)), r) * (t > 0.1)


@sound("echo/slam", 1, 0.85)
def e_slam(i, r):
    t = times(1.3)
    return echo_tail(softclip(np.sin(sweep_phase(t, 260, 34, 0.09)) * env(t, 0.001, 0.34) * 1.6 + lowpass(nz(r, t), 1500) * env(t, 0.001, 0.1), 1.8) + tone(t, glide(t, 2600, 300, 0.4), ((1, .5), (1.5, .3))) * env(t, 0.003, 0.16) * 0.5, 0.11, 0.3, 4)


@sound("echo/tune", 3, 0.42)
def e_tune(i, r):
    t = times(0.4)
    return echo_tail(tone(t, (440, 554.4, 659.3)[i], ((1, 1), (3, .33), (5, .2))) * env(t, 0.002, 0.07), 0.09, 0.35, 3)


@sound("echo/shimmer", 1, 0.36)
def e_shimmer(i, r):
    t = times(1.0)
    return shimmer(r, t, 1480, 16, 1.7, 0.028)


@sound("echo/radar", 1, 0.45)
def e_radar(i, r):
    t = times(1.1)
    sweep = tone(t, glide(t, 520, 1180, 0.5)) * bump(t, 0.27, 0.13) * 0.45
    return echo_tail(sweep + sonar(np.maximum(t - 0.5, 0), 1760, 0.12) * (t > 0.5), 0.12, 0.45, 5, 5000)


# --- ui/ ----------------------------------------------------------------------------------------------------------
@sound("ui/hover", 1, 0.3)
def u_hover(i, r):
    t = times(0.09)
    return tone(t, 1240, ((1, 1), (2, .2))) * env(t, 0.001, 0.012) + bandpass(nz(r, t), 3000, 9000) * env(t, 0.0004, 0.003) * 0.4


@sound("ui/tab", 1, 0.42)
def u_tab(i, r):
    t = times(0.3)
    return air(r, t, 900, 4200, 0.13, 1.7) * bump(t, 0.07, 0.03) + tone(t, 660, ((1, 1), (2, .3))) * env(np.maximum(t - 0.07, 0), 0.001, 0.03) * (t > 0.07) * 0.7


@sound("ui/toggle_on", 1, 0.42)
def u_on(i, r):
    t = times(0.26)
    return tone(t, np.where(t < 0.06, 740, 1110), ((1, 1), (2, .25))) * (env(t, 0.001, 0.03) + env(np.maximum(t - 0.06, 0), 0.001, 0.045) * (t > 0.06))


@sound("ui/toggle_off", 1, 0.42)
def u_off(i, r):
    t = times(0.26)
    return tone(t, np.where(t < 0.06, 1110, 660), ((1, 1), (2, .25))) * (env(t, 0.001, 0.03) + env(np.maximum(t - 0.06, 0), 0.001, 0.045) * (t > 0.06))


@sound("ui/slide", 1, 0.26)
def u_slide(i, r):
    t = times(0.06)
    return tone(t, 1760, ((1, 1), (2, .2))) * env(t, 0.0008, 0.008)


@sound("ui/pause", 1, 0.55)
def u_pause(i, r):
    t = times(0.5)
    return tone(t, glide(t, 620, 205, 0.2), ((1, 1), (1.5, .4), (2, .25))) * env(t, 0.003, 0.09) + air(r, t, 3600, 500, 0.25, 1.3) * env(t, 0.004, 0.07) + np.sin(sweep_phase(t, 140, 60, 0.03)) * env(t, 0.001, 0.07)


@sound("ui/resume", 1, 0.5)
def u_resume(i, r):
    t = times(0.42)
    return tone(t, glide(t, 230, 700, 0.15), ((1, 1), (1.5, .4), (2, .25))) * env(t, 0.004, 0.08) + air(r, t, 600, 4200, 0.2, 1.4) * bump(t, 0.12, 0.05)


@sound("ui/error", 1, 0.46)
def u_error(i, r):
    t = times(0.36)
    beat = env(t, 0.002, 0.045) + env(np.maximum(t - 0.12, 0), 0.002, 0.06) * (t > 0.12)
    return softclip(tone(t, 196, ((1, 1), (2, .5), (3, .4))) + tone(t, 207), 1.4) * beat


@sound("ui/count", 1, 0.3)
def u_count(i, r):
    t = times(0.05)
    return tone(t, 1980, ((1, 1), (2, .3))) * env(t, 0.0006, 0.007)


@sound("ui/stamp", 1, 0.7)
def u_stamp(i, r):
    t = times(0.5)
    return np.sin(sweep_phase(t, 230, 58, 0.025)) * env(t, 0.001, 0.09) + bandpass(nz(r, t), 900, 6000) * env(t, 0.0006, 0.02) + modes(t, ((880, .3, .08), (1320, .25, .07)), r)


@sound("ui/unlock", 1, 0.6)
def u_unlock(i, r):
    t = times(1.6)
    x = np.zeros_like(t)
    for k, f in enumerate((523.3, 659.3, 784, 1046.5)):
        p = times(0.9)
        add(x, tone(p, f, ((1, 1), (2, .35), (3, .2))) * env(p, 0.003, 0.2 if k == 3 else 0.09), k * 0.085, 0.6)
    return x + shimmer(r, t, 1568, 12, 1.5, 0.05) * 0.3


# --- stage/: beds that loop --------------------------------------------------------------------------------------
LOOP = 14.0


def looped(x, over=2.0):
    """The end folded over the beginning, so it carries on without a seam."""
    n = int(over * SR)
    k = np.linspace(0, 1, n)
    y = x[:-n].copy()
    y[:n] = x[:n] * np.sqrt(k) + x[-n:] * np.sqrt(1 - k)
    return y


def slow(r, t, period, lo=0.0):
    """A level that drifts up and down."""
    n = int(t[-1] / period) + 3
    return lo + (1 - lo) * np.interp(t / period, np.arange(n), r.random(n) ** 1.3)


def wind(r, t, lo, hi, period=2.2):
    n = nz(r, t)
    return bandpass(n, lo, hi * 0.5) * slow(r, t, period, 0.25) + bandpass(n, hi * 0.5, hi) * slow(r, t, period * 0.7) * 0.8


def chirp(r, f, reps, gap, d):
    x = np.zeros(int(SR * (gap * reps + 0.3)))
    for k in range(reps):
        p = times(d * 3)
        add(x, tone(p, f * (1 + r.uniform(-.05, .05)) * (1 + 0.16 * np.sin(np.pi * p / (d * 3)))) * np.sin(np.pi * np.clip(p / (d * 2.4), 0, 1)) ** 2, k * gap)
    return x


@sound("stage/jungle", 1, 0.5, True)
def s_jungle(i, r):
    t = times(LOOP + 2)
    x = wind(r, t, 250, 2400, 2.6) * 0.5
    insects = bandpass(nz(r, t), 5200, 7600) * (0.5 + 0.5 * np.sin(TAU * 23 * t)) * slow(r, t, 3.1, 0.15) * 0.12
    x += insects
    for _ in range(17):
        add(x, chirp(r, r.choice([1900, 2450, 3100, 3900]), r.integers(2, 6), r.uniform(0.09, 0.2), r.uniform(0.02, 0.05)), r.uniform(0.3, LOOP - 1), r.uniform(0.02, 0.09))
    return x


@sound("stage/harbor", 1, 0.5, True)
def s_harbor(i, r):
    t = times(LOOP + 2)
    swell = (0.5 + 0.5 * np.sin(TAU * t / (LOOP / 3) - 1.2)) ** 2
    x = bandpass(nz(r, t), 120, 900) * (0.35 + swell) + bandpass(nz(r, t), 1500, 6500) * swell ** 2 * 0.35
    for at in (3.1, 9.4):
        p = times(1.6)
        add(x, modes(p, ((587, .5, .5), (1180, .3, .3), (1770, .15, .2)), r), at, 0.16)
    return x


@sound("stage/city", 1, 0.5, True)
def s_city(i, r):
    t = times(LOOP + 2)
    x = lowpass(nz(r, t), 260) * 1.6 + bandpass(nz(r, t), 260, 1500) * slow(r, t, 2.4, 0.2) * 0.3
    x += tone(t, 100, ((1, .5), (2, .7), (3, .3))) * 0.05 * (0.7 + 0.3 * slow(r, t, 0.4))
    for at in (2.2, 6.8, 11.0):
        p = times(2.4)
        add(x, svf_sweep(nz(r, p), 420 + 700 * bump(p, 1.1, 0.4), 1.1) * bump(p, 1.1, 0.42), at, 0.35)
    return x


@sound("stage/canyon", 1, 0.5, True)
def s_canyon(i, r):
    t = times(LOOP + 2)
    howl = svf_sweep(nz(r, t), 430 + 260 * slow(r, t, 1.7), 7) * slow(r, t, 2.1) * 0.35
    return wind(r, t, 120, 1800, 2.0) + howl


@sound("stage/reactor", 1, 0.5, True)
def s_reactor(i, r):
    t = times(LOOP + 2)
    # (whole cycles in the loop, so the hum meets itself)
    hum = tone(t, 55, ((1, 1), (2, .6), (3, .25), (4, .12))) * (0.8 + 0.2 * np.sin(TAU * t / (LOOP / 4)))
    return hum * 0.35 + bandpass(nz(r, t), 300, 2200) * (0.4 + 0.3 * np.sin(TAU * t / (LOOP / 6))) * 0.45 + tone(t, 880 + 3 * np.sin(TAU * t / (LOOP / 5))) * 0.012


@sound("stage/bamboo", 1, 0.5, True)
def s_bamboo(i, r):
    t = times(LOOP + 2)
    x = wind(r, t, 500, 5200, 2.3) * 0.8 + bandpass(nz(r, t), 200, 700) * 0.25
    for _ in range(6):
        p = times(0.35)
        add(x, modes(p, ((r.uniform(330, 560), .8, .04), (r.uniform(820, 1100), .35, .025)), r), r.uniform(0.5, LOOP - 1), r.uniform(0.05, 0.13))
    for at in (4.4, 12.0):
        p = times(1.8)
        add(x, modes(p, ((1244, .5, .5), (2489, .2, .3)), r, 0.002), at, 0.06)
    return x


@sound("stage/hall", 1, 0.5, True)
def s_hall(i, r):
    t = times(LOOP + 2)
    return lowpass(nz(r, t), 420) + bandpass(nz(r, t), 500, 1700) * 0.18 + tone(t, 60, ((1, 1), (2, .5))) * 0.06


# --- hazard/: the stages' own dangers (Sim/Engine/Hazards.cs): <what>_warn as it is announced, _go as it strikes ----------------
def horn(t, notes, buzz=0.45):
    return softclip(sum(tone(t, f, ((1, 1), (2, buzz), (3, buzz * .7), (4, buzz * .4))) for f in notes) / len(notes), 1.6)


@sound("hazard/warn", 1, 0.5)
def z_warn(i, r):
    t = times(0.75)
    x = np.zeros_like(t)
    for k in range(3):
        p = times(0.17)
        add(x, tone(p, 740 if k < 2 else 988, ((1, 1), (3, .28), (5, .1))) * env(p, 0.003, 0.055), k * 0.15)
    return x


@sound("hazard/laser_warn", 1, 0.42)
def z_laser_warn(i, r):
    t = times(1.3)
    f = glide(t, 180, 1250, 1.25)
    return tone(t, f, ((1, 1), (2, .4), (3.01, .25))) * np.clip(t / 1.2, 0, 1) ** 1.6 * (0.75 + 0.25 * np.sin(TAU * 21 * t)) * np.clip((1.3 - t) / 0.05, 0, 1)


@sound("hazard/laser_go", 1, 0.72)
def z_laser_go(i, r):
    t = times(0.95)
    a = np.clip((0.9 - t) / 0.3, 0, 1)
    hum = tone(t, 92, ((1, 1), (2, .8), (3, .5), (5, .3))) * (0.8 + 0.2 * np.sin(TAU * 34 * t))
    return (hum * 0.7 + bandpass(nz(r, t), 1200, 7000) * 0.35) * a * env(t, 0.004, 0.6) + np.sin(sweep_phase(t, 900, 60, 0.05)) * env(t, 0.001, 0.12) * 1.3


@sound("hazard/drone_warn", 1, 0.45)
def z_drone_warn(i, r):
    t = times(1.35)
    swell = np.sin(np.pi * np.clip(t / 1.3, 0, 1)) ** 1.2
    return tone(t, 205 + 6 * np.sin(TAU * 5 * t), ((1, 1), (2, .8), (4, .5), (7, .3))) * swell * (0.8 + 0.2 * np.sin(TAU * 52 * t)) + bandpass(nz(r, t), 900, 3800) * swell * 0.25


@sound("hazard/drone_go", 1, 0.5)
def z_drone_go(i, r):
    t = times(1.7)
    b = bump(t, 0.75, 0.38)
    f = 250 - 60 * np.clip((t - 0.55) / 0.4, 0, 1)
    return tone(t, f, ((1, 1), (2, .8), (4, .5), (7, .35))) * b * (0.8 + 0.2 * np.sin(TAU * 60 * t)) + air(r, t, 900, 420, 1.5) * b * 0.6


@sound("hazard/crate_warn", 1, 0.42)
def z_crate_warn(i, r):
    t = times(0.95)
    return tone(t, glide(t, 1500, 640, 0.95), ((1, 1), (2, .12))) * np.sin(np.pi * np.clip(t / 0.95, 0, 1)) ** 0.6


@sound("hazard/crate_land", 3, 0.75)
def z_crate_land(i, r):
    t = times(0.8)
    x = np.sin(sweep_phase(t, 170, 46, 0.03)) * env(t, 0.001, 0.12) * 1.3 + modes(t, ((196, .8, .05), (344, .6, .04), (610, .4, .03), (980, .25, .02)), r, 0.05)
    for _ in range(9):
        p = times(0.12)
        add(x, modes(p, ((r.uniform(320, 900), 1, .018), (r.uniform(900, 2100), .5, .01)), r), 0.02 + 0.4 * r.random() ** 1.5, r.uniform(0.15, 0.5))
    return x + bandpass(nz(r, t), 700, 5000) * env(t, 0.001, 0.05) * 0.5


@sound("hazard/sign_warn", 1, 0.45)
def z_sign_warn(i, r):
    t = times(1.3)
    buzz = tone(t, 120, ((1, .6), (2, 1), (4, .5), (8, .3), (12, .2)))
    gate = (np.interp(t / 0.055, np.arange(30), r.random(30)) > 0.45) * 1.0
    x = lowpass(buzz * gate, 5200) * 0.5
    for at in (0.3, 0.85):
        p = times(0.4)
        add(x, modes(p, ((410, .7, .09), (873, .4, .07), (1530, .2, .05)), r), at, 0.6)
    return x * np.clip((1.3 - t) / 0.1, 0, 1)


@sound("hazard/sign_land", 2, 0.78)
def z_sign_land(i, r):
    t = times(1.2)
    x = np.sin(sweep_phase(t, 190, 50, 0.03)) * env(t, 0.001, 0.11) * 1.2 + modes(t, ((233, .8, .12), (517, .6, .12), (911, .4, .1), (1730, .25, .07)), r, 0.03)
    return x + bandpass(nz(r, t), 3000, 11000) * env(t, 0.001, 0.09) * 0.7 + shimmer(r, t, 2600, 14, 1.2, 0.035) * 0.35


@sound("hazard/buggy_warn", 1, 0.55)
def z_buggy_warn(i, r):
    t = times(1.25)
    beep = (np.clip(np.sin(np.pi * np.clip(t / 0.2, 0, 1)) * 6, 0, 1) + np.clip(np.sin(np.pi * np.clip((t - 0.3) / 0.5, 0, 1)) * 9, 0, 1))
    return horn(t, (392, 494)) * beep * 0.8 + lowpass(tone(t, 62 + 40 * t, ((1, 1), (2, .8), (3, .6))), 420) * np.clip(t, 0, 1) * 0.5


@sound("hazard/buggy_go", 1, 0.68)
def z_buggy_go(i, r):
    t = times(1.7)
    b = bump(t, 0.62, 0.34)
    f = 150 - 48 * np.clip((t - 0.45) / 0.35, 0, 1)
    engine = softclip(tone(t, f, ((.5, .8), (1, 1), (1.5, .6), (2, .6), (3, .4), (4, .25))) * (0.75 + 0.25 * np.sin(TAU * f / 2 * t)), 1.8)
    return engine * b + bandpass(nz(r, t), 500, 4200) * b * 0.7


@sound("hazard/firework_warn", 1, 0.4)
def z_firework_warn(i, r):
    t = times(1.25)
    crackle = (r.random(len(t)) > 0.9975) * r.uniform(0.4, 1, len(t))
    return bandpass(nz(r, t), 3500, 10000) * (0.35 + 0.3 * slow(r, t, 0.05)) * np.clip(t * 4, 0, 1) * np.clip((1.25 - t) * 12, 0, 1) + highpass(crackle * 6, 1500)


@sound("hazard/firework_go", 3, 0.72)
def z_firework_go(i, r):
    t = times(1.5)
    rise = tone(t, glide(t, 700, 2300, 0.36), ((1, 1), (2, .2))) * np.clip((0.38 - t) / 0.05, 0, 1) * np.clip(t / 0.02, 0, 1) * 0.35 + air(r, t, 900, 5200, 0.36) * np.clip((0.4 - t) / 0.06, 0, 1) * 0.6
    p = times(1.05)
    pop = np.sin(sweep_phase(p, 210, 48, 0.035)) * env(p, 0.001, 0.14) * 1.4 + bandpass(nz(r, p), 400, 7000) * env(p, 0.001, 0.06)
    fizz = highpass((r.random(len(p)) > 0.994) * r.uniform(-1, 1, len(p)), 2500) * env(p, 0.05, 0.3) * 3
    return add(rise, pop + fizz, 0.37)


@sound("hazard/geyser_warn", 1, 0.45)
def z_geyser_warn(i, r):
    t = times(1.4)
    x = lowpass(nz(r, t), 170) * np.clip(t / 1.3, 0, 1) * 3
    for _ in range(16):
        p = times(0.1)
        add(x, np.sin(sweep_phase(p, r.uniform(260, 420), r.uniform(600, 950), 0.03)) * env(p, 0.004, 0.022), 1.2 * r.random() ** 0.6, r.uniform(0.2, 0.6))
    return x * np.clip((1.4 - t) / 0.08, 0, 1)


@sound("hazard/geyser_go", 2, 0.7)
def z_geyser_go(i, r):
    t = times(1.35)
    a = env(t, 0.012, 0.75) * np.clip((1.3 - t) / 0.4, 0, 1)
    return air(r, t, 700, 2600, 0.3, 0.8) * a + bandpass(nz(r, t), 2500, 9000) * a * 0.45 + np.sin(sweep_phase(t, 140, 48, 0.05)) * env(t, 0.002, 0.18) + shimmer(r, t, 2100, 8, 1.3, 0.06) * 0.2


@sound("hazard/wave_warn", 1, 0.5)
def z_wave_warn(i, r):
    t = times(1.7)
    bell = np.zeros_like(t)
    for at in (0.05, 0.6):
        p = times(1.0)
        add(bell, modes(p, ((523, 1, .28), (1249, .5, .2), (2090, .25, .12), (2790, .12, .08)), r, 0.004), at)
    return bell * 0.8 + bandpass(nz(r, t), 110, 700) * np.clip(t / 1.6, 0, 1) ** 1.5 * np.clip((1.7 - t) / 0.1, 0, 1) * 0.9


@sound("hazard/wave_go", 1, 0.72)
def z_wave_go(i, r):
    t = times(2.4)
    b = bump(t, 0.95, 0.5)
    return bandpass(nz(r, t), 90, 800) * b * 1.2 + bandpass(nz(r, t), 1200, 7500) * bump(t, 1.15, 0.45) * 0.5


# --- item/: what drops onto the stage to pick up (Sim/Engine/StageItems.cs) ----------------------------------------------------------
def chime(t, notes, gap=0.07, ring=0.22, shape=((1, 1), (2, .35), (3.01, .15))):
    x = np.zeros_like(t)
    for k, f in enumerate(notes):
        p = t[t < max(0.05, t[-1] - k * gap)]
        add(x, tone(p, f, shape) * env(p, 0.003, ring), k * gap)
    return x


def clang(t, r, base=520):
    return modes(t, ((base, 1, .16), (base * 1.52, .8, .2), (base * 2.31, .7, .12), (base * 3.87, .5, .09), (base * 5.4, .35, .05)), r, 0.03)


@sound("item/fall", 1, 0.32)
def i_fall(i, r):
    t = times(0.9)
    return bandpass(nz(r, t), 300, 2600) * bump(t, 0.12, 0.05) + bandpass(nz(r, t), 500, 1800) * bump(t, 0.4, 0.2) * (0.6 + 0.4 * np.sin(TAU * 13 * t)) * 0.5 + chime(t, (988, 1319), 0.09, 0.12) * 0.35


@sound("item/down", 2, 0.4)
def i_down(i, r):
    t = times(0.35)
    return modes(t, ((130, 1, .06), (240, .5, .04), (610, .3, .025)), r, 0.05) + bandpass(nz(r, t), 200, 1800) * env(t, 0.002, 0.05) * 0.6


@sound("item/snack", 1, 0.62)
def i_snack(i, r):
    t = times(0.95)
    x = np.zeros_like(t)
    for k, at in enumerate((0.0, 0.13, 0.25)):
        p = times(0.13)
        crunch = bandpass(nz(r, p), 900, 6500) * (r.random(len(p)) < 0.06 + 0.02 * k) * 3 + bandpass(nz(r, p), 300, 1500) * 0.7
        add(x, crunch * env(p, 0.002, 0.045), at)
    u = times(0.62)
    add(x, chime(u, (523, 659, 784, 1047), 0.055, 0.16) * 0.55, 0.32)
    return softclip(x / np.max(np.abs(x)) * 2.6, 1.6)


@sound("item/cell", 1, 0.55)
def i_cell(i, r):
    t = times(0.8)
    f = glide(t, 220, 1320, 0.34)
    return tone(t, f, ((1, 1), (2, .5), (3, .3))) * np.clip(t / 0.05, 0, 1) * np.clip((0.4 - t) / 0.08, 0, 1) + np.concatenate([np.zeros(int(.34 * SR)), chime(t[:-int(.34 * SR)], (1319, 1976), 0.05, 0.14)]) * 0.7


@sound("item/bolt", 1, 0.72)
def i_bolt(i, r):
    t = times(1.7)
    crack = bandpass(nz(r, t), 700, 9000) * env(t, 0.001, 0.07) * (0.5 + 0.5 * np.sign(np.sin(TAU * 61 * t)))
    rise = tone(t, glide(t, 110, 880, 0.5), ((1, 1), (2, .6), (3, .4), (4, .2))) * np.clip(t / 0.03, 0, 1) * np.clip((0.6 - t) / 0.12, 0, 1)
    x = crack * 0.9 + rise * 0.7
    u = times(1.1)
    add(x, sum(tone(u, f, ((1, 1), (2, .4), (3, .2))) for f in (523, 659, 784, 1047)) * env(u, 0.006, 0.42) * 0.4, 0.5)
    return x


@sound("item/boots", 1, 0.6)
def i_boots(i, r):
    t = times(0.95)
    jet = svf_sweep(nz(r, t), 300 * (12.0 ** np.clip(t / 0.5, 0, 1)), 1.6) * np.clip(t / 0.12, 0, 1) * np.clip((0.9 - t) / 0.4, 0, 1)
    return jet + chime(t, (392, 587, 880), 0.09, 0.13) * 0.5


@sound("item/take", 1, 0.4)
def i_take(i, r):
    t = times(0.25)
    return bandpass(nz(r, t), 500, 3800) * bump(t, 0.03, 0.014) + modes(t, ((340, .7, .04), (910, .4, .03)), r) * 0.6


@sound("item/throw", 2, 0.5)
def i_throw(i, r):
    t = times(0.4)
    return bandpass(nz(r, t), 250, 2400) * bump(t, 0.09, 0.045) * 1.2 + bandpass(nz(r, t), 1500, 6000) * bump(t, 0.13, 0.04) * 0.35


@sound("item/chair_land", 3, 0.55)
def i_chair_land(i, r):
    t = times(0.6)
    x = clang(t, r, 430 + 60 * i)
    u = times(0.3)
    add(x, clang(u, r, 610) * 0.45, 0.10 + 0.02 * i)
    return x


@sound("item/chair_hit", 3, 0.6)
def i_chair_hit(i, r):
    t = times(0.8)
    return softclip(clang(t, r, 330 + 45 * i) * 1.3 + tone(t, glide(t, 170, 55, 0.12)) * env(t, 0.001, 0.09) * 1.4 + bandpass(nz(r, t), 800, 7000) * env(t, 0.0005, 0.03) * 1.2, 1.5)


@sound("item/chair_bits", 1, 0.62)
def i_chair_bits(i, r):
    t = times(1.0)
    x = clang(t, r, 380) + bandpass(nz(r, t), 600, 6500) * env(t, 0.001, 0.08)
    for k in range(6):
        u = times(0.25)
        add(x, clang(u, r, r.uniform(600, 1700)) * r.uniform(.2, .45), 0.08 + k * r.uniform(.07, .1))
    return x


@sound("item/boom_land", 1, 0.5)
def i_boom_land(i, r):
    t = times(0.4)
    return modes(t, ((95, 1, .08), (210, .7, .05), (520, .4, .04), (1300, .3, .02)), r)


@sound("item/boom_go", 2, 0.8)
def i_boom_go(i, r):
    t = times(1.8)
    x = blast(t, r, 150, 30, 0.22, 1.0, 0.7, 2.4)
    for k in range(3):                                                      # its last beat, ringing out
        u = times(0.5)
        add(x, tone(u, glide(u, 120, 42, 0.16)) * env(u, 0.002, 0.13) * (0.7 - .18 * k), 0.24 + 0.17 * k)
    return x


# --- build ----------------------------------------------------------------------------------------------------------
def meta(path, folder=False):
    if not os.path.exists(path + ".meta"):
        with open(path + ".meta", "w") as f:
            f.write("fileFormatVersion: 2\nguid: %s\n%sDefaultImporter:\n  externalObjects: {}\n  userData: \n  assetBundleName: \n  assetBundleVariant: \n" % (uuid.uuid4().hex, "folderAsset: yes\n" if folder else ""))


def write(name, x, peak):
    x = x / max(1e-9, np.max(np.abs(x))) * peak
    path = os.path.join(ROOT, name + ".wav")
    if not os.path.isdir(os.path.dirname(path)):
        os.makedirs(os.path.dirname(path))
        meta(os.path.dirname(path), True)
    with wave.open(path, "wb") as f:
        f.setnchannels(1); f.setsampwidth(2); f.setframerate(SR)
        f.writeframes((np.clip(x, -1, 1) * 32767).astype(np.int16).tobytes())
    meta(path)


def main():
    only = [a.rstrip("/") for a in sys.argv[1:] if not a.startswith("--")]
    n = 0
    for k, (name, count, peak, loop, fn) in enumerate(SOUNDS):
        if only and not any(name == o or name.startswith(o + "/") for o in only):
            continue
        for i in range(count):
            r = np.random.default_rng(sum(ord(c) * (j + 1) for j, c in enumerate(name)) * 31 + i)
            x = np.asarray(fn(i, r), dtype=float)
            x = x - np.mean(x)
            if loop:
                x = looped(x)
            else:
                n_out = int(0.06 * SR)  # (never chopped off: the last moment always fades)
                if len(x) > 4 * n_out:
                    x[-n_out:] *= np.cos(np.linspace(0, np.pi / 2, n_out)) ** 2
                end = np.max(np.abs(x[-200:])) / np.max(np.abs(x))
                if end > 0.02:
                    print("WARNING %s_%d still sounds at its end (%.2f)" % (name, i + 1, end))
                x = trim_tail(x)
            f = np.fft.rfft(x); p = np.abs(f) ** 2; hz = np.fft.rfftfreq(len(x), 1 / SR)
            write(name if count == 1 else "%s_%d" % (name, i + 1), x, peak)
            n += 1
            if i == 0:
                rms = np.sqrt(np.mean((x / np.max(np.abs(x)) * peak) ** 2))
                print("%-20s x%d %5.2f s  rms %6.1f dB  centre %5.0f Hz  under 150 Hz %3.0f%%" % (name, count, len(x) / SR, 20 * np.log10(rms), np.sum(hz * p) / np.sum(p), 100 * np.sum(p[hz < 150]) / np.sum(p)))
    print("wrote", n, "sounds")


if __name__ == "__main__":
    main()
