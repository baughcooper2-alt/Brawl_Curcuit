# Install the Looks & Feel pack's voices, announcer and menu sounds into StreamingAssets/sounds (2026-12-13):
#   python -I install_looks_audio.py <unzipped Brawl-Circuit-Looks-and-Feel folder> <StreamingAssets/sounds>
# * voice/<character>_<what>_<n>: the fighters' efforts (grunt, gruntHeavy), hurts (damage, damageHeavy) and KO cries
#   (CombatAudio), Koko's under his rig id duddud;
# * lines/<character>_<line>: spawn, victory, taunts, laugh (VoiceLines, data/voices.json, the taunts' "voice" events);
# * announcer/<line>: GAME!, the names, CIRCUIT BREAKER!, the last five seconds, Sudden Surge (as sudden_death),
#   VICTORY!, "Ready... FIGHT!" and FIGHT! cut out of it (after its longest pause: its onset is printed; Sfx's
#   ReadyFightLead is that in frames);
# * ui/: the menu move / confirm / back and the character pick over the old ones, their silent tails trimmed, and the
#   results jingle. The music goes in as OGG (music_to_ogg.py, in Blender) and music/playlist.json.
import sys, os, wave, shutil, json
import numpy as np
pack, snd = sys.argv[1], sys.argv[2]
A = os.path.join(pack, "audio")
def read(p):
    with wave.open(p, "rb") as w:
        ch, sw, rate, n = w.getnchannels(), w.getsampwidth(), w.getframerate(), w.getnframes()
        assert sw == 2, p
        d = np.frombuffer(w.readframes(n), dtype=np.int16).reshape(-1, ch).astype(np.float32) / 32768
    return d, rate
def write(p, d, rate):
    os.makedirs(os.path.dirname(p), exist_ok=True)
    with wave.open(p, "wb") as w:
        w.setnchannels(d.shape[1]); w.setsampwidth(2); w.setframerate(rate)
        w.writeframes((np.clip(d, -1, 1) * 32767).astype(np.int16).tobytes())
def env(d, rate, win=0.01):
    m = np.abs(d).max(axis=1); k = max(1, int(rate * win))
    return np.array([m[i:i + k].max() for i in range(0, len(m), k)]), k
def trim_tail(d, rate, floor_db=-45, fade=0.02):
    e, k = env(d, rate); thr = 10 ** (floor_db / 20)
    idx = np.nonzero(e > thr)[0]
    end = min(len(d), (idx[-1] + 2) * k) if len(idx) else len(d)
    d = d[:end].copy(); f = min(len(d), int(rate * fade))
    d[-f:] *= np.linspace(1, 0, f)[:, None]
    return d
def cp(src, dst): os.makedirs(os.path.dirname(dst), exist_ok=True); shutil.copyfile(src, dst); print("  ", os.path.relpath(dst, snd))
# fighters' own voice sounds (CombatAudio: voice/<character>_<what>_<n>) and lines (VoiceLines: lines/<id>)
for pk, cid in (("darwin", "darwin"), ("koko", "duddud")):
    V = os.path.join(A, pk)
    for i in (1, 2, 3): cp(os.path.join(V, "attack_light_%02d.wav" % i), os.path.join(snd, "voice", "%s_grunt_%d.wav" % (cid, i)))
    for i in (1, 2): cp(os.path.join(V, "attack_heavy_%02d.wav" % i), os.path.join(snd, "voice", "%s_gruntHeavy_%d.wav" % (cid, i)))
    for i in (1, 2): cp(os.path.join(V, "hurt_light_%02d.wav" % i), os.path.join(snd, "voice", "%s_damage_%d.wav" % (cid, i)))
    cp(os.path.join(V, "hurt_heavy.wav"), os.path.join(snd, "voice", "%s_damageHeavy_1.wav" % cid))
    for i in (1, 2): cp(os.path.join(V, "ko_%02d.wav" % i), os.path.join(snd, "voice", "%s_ko_%d.wav" % (cid, i)))
    cp(os.path.join(V, "spawn.wav"), os.path.join(snd, "lines", cid + "_spawn.wav"))
    cp(os.path.join(V, "victory.wav"), os.path.join(snd, "lines", cid + "_victory.wav"))
    cp(os.path.join(V, "taunt_01.wav"), os.path.join(snd, "lines", cid + "_taunt_1.wav"))
    cp(os.path.join(V, "taunt_02.wav"), os.path.join(snd, "lines", cid + "_taunt_2.wav"))
    cp(os.path.join(V, "laugh.wav"), os.path.join(snd, "lines", cid + "_laugh.wav"))
# the announcer (Sfx.Announce: announcer/<line>)
N = os.path.join(A, "announcer")
for src, dst in (("game", "game"), ("darwin", "darwin"), ("koko", "duddud"), ("circuit_breaker", "circuit_breaker"),
                 ("sudden_surge", "sudden_death"), ("victory", "victory"), ("ready_fight", "ready_fight"),
                 ("count_5", "count_5"), ("count_4", "count_4"), ("count_3", "count_3"), ("count_2", "count_2"), ("count_1", "count_1")):
    cp(os.path.join(N, src + ".wav"), os.path.join(snd, "announcer", dst + ".wav"))
# FIGHT! alone (Sudden Death's restart, a match started without its countdown): the cue after the longest pause
d, rate = read(os.path.join(N, "ready_fight.wav"))
e, k = env(d, rate); quiet = e < 10 ** (-40 / 20)
best, run, start = (0, 0), 0, 0
for i, q in enumerate(quiet):
    if q: run = run + 1 if run else 1; start = i - run + 1 if run == 1 else start
    else:
        if run > best[0] and start > 3: best = (run, start)
        run = 0
gap_end = (best[1] + best[0]) * k
onset = gap_end / rate
fight = d[max(0, gap_end - int(0.01 * rate)):].copy()
write(os.path.join(snd, "announcer", "fight.wav"), fight, rate)
print("FIGHT onset in ready_fight: %.3f s (pause %.2f s)" % (onset, best[0] * k / rate))
# menu sounds: the pack's, trimmed of their silent tails, over the old ones
U = os.path.join(A, "ui")
for src, dst in (("ui_move", "menu_move"), ("ui_confirm", "menu_select"), ("ui_back", "menu_back"), ("ui_character_pick", "pick_select")):
    d, rate = read(os.path.join(U, src + ".wav")); d2 = trim_tail(d, rate)
    write(os.path.join(snd, "ui", dst + ".wav"), d2, rate); print("   ui/%s.wav %.2f s (was %.2f)" % (dst, len(d2) / rate, len(d) / rate))
d, rate = read(os.path.join(A, "music", "music_results.wav")); write(os.path.join(snd, "ui", "results_jingle.wav"), trim_tail(d, rate, -60, 0.05), rate)
print("   ui/results_jingle.wav")
