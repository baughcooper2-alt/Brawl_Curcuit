#!/usr/bin/env python3
"""Every move of every fighter: does it have a sound, and is every sound named in the data really there?

    python tools/sounds/check_sounds.py [-v]     (-v: also what each move plays)

Fails on a sound that has no file, a cue for a move that does not exist, or a cue later than its move lasts. Moves with only the
shared swing, grab or throw sound are listed, not failed: a plain punch or kick needs no more.
"""
import glob, json, os, re, sys

A = os.path.join(os.path.dirname(os.path.abspath(__file__)), "../../BrawlCircuit/Assets/StreamingAssets/")
load = lambda p: json.load(open(A + "data/" + p, encoding="utf8"))
files = {os.path.relpath(f, A + "sounds")[:-4].replace("\\", "/") for f in glob.glob(A + "sounds/*/*.wav")}
bank = files | {re.sub(r"_\d+$", "", f) for f in files}
sheet, bad, seen = load("sounds.json")["fighters"], [], 0
plain = lambda k: k[:-2] if k[-2:] in ("G1", "G2") else k[:-1] if k.endswith("H") else k


def need(sound, where):
    if sound and sound not in bank: bad.append("%s: no such sound '%s'" % (where, sound))


for c, own in sheet.items():
    d = load("characters/%s.json" % c); moves, shots = d["moves"], d.get("projectiles", {})
    for k, cues in own.get("moves", {}).items():
        if k not in moves: bad.append("%s: a cue for '%s', which he does not have" % (c, k)); continue
        for q in cues:
            f, s = q.split()[:2]; need(s, c + " " + k)
            if int(f) > moves[k].get("total", 999): bad.append("%s %s: a cue on frame %s of %s" % (c, k, f, moves[k]["total"]))
    for sec in ("shots", "events", "loops"):
        for k, q in own.get(sec, {}).items():
            need(q.split()[0] if q else None, c + " " + k)
            if sec == "loops":
                there = k == "drone" or k == "drag" and "anchor" in d or (k[5:] in moves if k.startswith("move:") else any(p == k or k[-1] == "*" and p.startswith(k[:-1]) for p in shots))
                if not there: bad.append("%s: a loop for '%s', which he does not have" % (c, k))
    only = []
    for k, m in moves.items():
        seen += 1
        ev = m.get("events", [])
        for e in ev:
            if e["t"] == "sfx": need(e["id"], c + " " + k)
        what = own.get("moves", {}).get(k, own.get("moves", {}).get(plain(k), [])) + [e["id"] for e in ev if e["t"] in ("sfx", "fx", "proj")] + (["loop"] if "move:" + k in own.get("loops", {}) else [])
        if not what: only.append(k)
        if "-v" in sys.argv: print("%-8s %-16s %s" % (c, k, ", ".join(what)))
    print("%-8s %3d moves, only the shared sounds: %s" % (c, len(moves), " ".join(only) or "none"))
for name, sc in load("breakers.json")["scenes"].items():
    for e in sc.get("events", []):
        if e.get("sfx") and e["sfx"] not in files: bad.append("scene %s: no such file '%s'" % (name, e["sfx"]))
print("\n".join(bad) or "%d moves, every sound found" % seen)
sys.exit(1 if bad else 0)
