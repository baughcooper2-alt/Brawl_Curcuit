"""Flags bland or copied motion in a kit fighter's clips, straight from the key poses (no Blender, nothing written).

    python3 check_motion.py <fighter> [clip or move ...]

A flag is a question for the animator, not a failure. See SKILL.md, step 4."""
import json
import os
import subprocess
import sys

sys.dont_write_bytecode = True
ROOT = os.path.abspath(os.path.join(os.path.dirname(os.path.abspath(__file__)), '../../../..'))
FIGHTERS = os.environ.get('FIGHTERS_DIR', os.path.join(ROOT, 'tools/fighters'))
PARTS = {'hips': ('hip', 'lean', 'turn'), 'chest': ('sp', 'ch'), 'head': ('nk', 'hd'), 'left hand': ('Lat',), 'right hand': ('Rat',),
         'left foot': ('la',), 'right foot': ('ra',)}
PLACES = {'hip', 'Lat', 'Rat', 'la', 'ra'}                 # metres; the rest are degrees
STEP = 0.25                                                # frames between samples


def load(who):
    """{clip: (total, keys, loop)}, {move: (clip, impact frame)} as the fighter's own acts.py builds them."""
    home = os.path.join(FIGHTERS, who)
    sys.path[:0] = [home, os.path.join(FIGHTERS, 'kit')]
    os.chdir(home)
    import motion
    made, plain = {}, motion.clip

    def clip(total, keys, loop=False, **kw):
        c = plain(total, keys, loop=loop, **kw)
        if callable(keys):                                    # a gait given as a function of its phase: sampled
            keys = [(total * i / 8, keys(i / 8), 'lin') for i in range(9)]
        made[id(c)] = (float(total), [(float(k[0]), k[1], k[2] if len(k) > 2 else 'io') for k in keys], bool(loop))
        return c
    motion.clip = clip
    import acts
    clips = {n: made[id(c)] for n, c in acts.C.items() if id(c) in made}
    return clips, {m: (n, at * clips[n][0]) for m, (n, at) in acts.CLIP_OF.items() if n in clips}


def timing(clips):
    return {n.split('_', 1)[-1]: [t, [[f, e] for f, _, e in ks], loop] for n, (t, ks, loop) in clips.items() if len(ks) > 2}


def others(who):
    for o in sorted(os.listdir(FIGHTERS)):
        if o == who or not os.path.exists(os.path.join(FIGHTERS, o, 'acts.py')):
            continue
        r = subprocess.run([sys.executable, os.path.abspath(__file__), '--timing', o], capture_output=True, text=True)
        if r.returncode:
            print(f'(could not read {o} to compare timing: {(r.stderr.strip().splitlines() or ["no message"])[-1]})')
        else:
            yield o, json.loads(r.stdout.splitlines()[-1])


def check_move(total, keys, hit):
    import numpy as np
    from motion import at
    fr = np.arange(0, total + STEP / 2, STEP)
    ps = [at(keys, f) for f in fr]

    def track(names):
        return np.concatenate([np.array([p[n] for p in ps]) * (100 if n in PLACES else 0.5) for n in names], 1)
    tr = {n: track(q) for n, q in PARTS.items()}
    out = []
    # the blow: from the last key well before the hit to just after it
    a = max([f for f, _, _ in keys if f < hit - 0.6], default=0)
    if hit - a < 3:                                        # (a drive split by overlap keys: take in the whole of it)
        a = max([f for f, _, _ in keys if f <= hit - 3], default=0)
    b = min(total, hit + 3)
    w = (fr[:-1] >= a) & (fr[:-1] < b)
    v = {n: np.linalg.norm(np.diff(x, axis=0), axis=1)[w] / STEP for n, x in tr.items()}
    peak = {n: fr[:-1][w][x.argmax()] for n, x in v.items() if x.max() > 0.8}
    if len(peak) >= 3 and max(peak.values()) - min(peak.values()) < 0.75:
        out.append(f'moves as one block: {", ".join(peak)} all peak at frame {min(peak.values()):.0f}')
    elif len(peak) < 3:
        out.append(f'little of the body is in the blow ({", ".join(peak) or "nothing"} moves)')
    # how much of the way to its first extreme the body is by frame 2
    if hit >= 5:
        whole = np.concatenate(list(tr.values()), 1)
        away = np.linalg.norm(whole - whole[0], axis=1)
        first = next((f for f, _, _ in keys if f > 0), total)
        i, j = int(2 / STEP), int(round(min(first, hit) / STEP))
        if first > 2 and away[j] > 1 and away[i] < 0.6 * away[j]:
            out.append(f'slow to show the input: {100 * away[i] / away[j]:.0f}% of the way to its first key (frame {first:g}) by frame 2')
    # the way back
    f0, f1 = keys[-2][0], keys[-1][0]
    if len(keys) > 2 and f0 >= hit and f1 - f0 >= 10 and (f1 - f0) / total > 0.25:
        out.append(f'recovery is one slide: a single ease from frame {f0:g} to {f1:g} ({100 * (f1 - f0) / total:.0f}% of the move)')
    # both sides doing the same at the blow
    p = at(keys, hit)
    tw = sum(abs(p[n][1]) + abs(p[n][2]) for n in ('lean', 'sp', 'ch'))
    if np.linalg.norm(p['Lat'] - p['Rat']) < 0.04 and np.linalg.norm(p['la'] - p['ra']) < 0.06 and tw < 8:
        out.append('mirrored at the hit: arms and legs match and the torso has no twist')
    return out


def main():
    if sys.argv[1:2] == ['--timing']:
        print(json.dumps(timing(load(sys.argv[2])[0])))
        return
    if len(sys.argv) < 2:
        sys.exit(__doc__)
    who, want = sys.argv[1].lower(), set(sys.argv[2:])
    if not os.path.exists(os.path.join(FIGHTERS, who, 'acts.py')):
        sys.exit(f'{who} has no acts.py in {FIGHTERS}: this checks fighters built with tools/fighters/kit only')
    clips, moves = load(who)
    known = {x for n in clips for x in (n, n.split('_', 1)[-1])} | set(moves)
    if want - known:
        sys.exit(f'no such clip or move: {", ".join(sorted(want - known))}')
    notes = {}
    for m, (n, hit) in moves.items():
        t, ks, loop = clips[n]
        if not loop and len(ks) > 1:
            notes.setdefault(n, []).extend(x for x in check_move(t, ks, hit) if x not in notes.get(n, []))
    mine = timing(clips)
    for o, his in others(who):
        for n in clips:
            s = n.split('_', 1)[-1]
            if s in mine and mine[s] == his.get(s):
                notes.setdefault(n, []).append(f"timing is identical to {o}'s, key for key")
    names = {n: [m for m, (c, _) in moves.items() if c == n] for n in clips}
    shown = [n for n in clips if not want or n in want or n.split('_', 1)[-1] in want or want & set(names[n])]
    flagged = 0
    for n in shown:
        label = n + (f' ({", ".join(names[n])})' if names[n] else '')
        if notes.get(n):
            flagged += 1
            print(label, *('  - ' + x for x in notes[n]), sep='\n')
        elif want:
            print(label + ': no flags')
    print(f'{flagged} of {len(shown)} clips flagged. Attacks get every check; other clips are only compared for copied timing.')


if __name__ == '__main__':
    main()
