# Writes data/stages/arena_v2.json: the original arena's gameplay (copied, unchanged), Arena V2's set, look and crowd.
import json, random, collections, sys
W, SA = sys.argv[1], sys.argv[2]
arena = json.load(open(SA + "/data/stages/arena.json", encoding="utf-8"))
seats = json.load(open(W + "/seats.json"))
STAND_Y = {"StandLo": -65, "StandUp": -12}
DECK_TOP = {"lower": 0.81 * 11.43, "upper": 2.40 * 11.43}   # the tier decks' tops above the stand's floor (source m x scale)
chairs = collections.defaultdict(list)
for e in seats: chairs[(e["stand"], e["tier"], round(e["x"], 0))].append(e)
rows = collections.defaultdict(list)
for (stand, tier, x), parts in chairs.items():
    pan = min(parts, key=lambda p: p["y"])
    rows[(stand, tier)].append({"x": x, "z": min(p["z"] for p in parts), "stand": stand, "tier": tier})
rng = random.Random(7)
KINDS = [("crowd_fox", 0.94), ("crowd_rabbit", 1.05), ("crowd_raccoon", 1.0)]
CLIPS = ["WaveLoop", "CheerLoop", "ChantLoop"]
actors = []
for (stand, tier), row in sorted(rows.items()):
    row.sort(key=lambda c: c["x"])
    base = STAND_Y[stand[:7]]
    lower_stand = stand.startswith("StandLo")
    keep = 0.45 if lower_stand else 0.6     # (the lower stands sit mostly under the deck's line: fewer fans there)
    for i, c in enumerate(row):
        if (i + int(stand[-1])) % 2: continue          # every other chair: the fans are wider than a chair's pitch
        if rng.random() > keep: continue
        kind, h = rng.choice(KINDS)
        height = rng.uniform(6.2, 7.4)
        actors.append({"model": "props/fx3d/" + kind, "clip": rng.choice(CLIPS),
                       "at": [c["x"] + rng.uniform(-0.4, 0.4), round(base + DECK_TOP[tier], 2), round(c["z"] - 2.6, 2)],
                       "yaw": round(180 + rng.uniform(-12, 12), 1), "scale": round(height / h, 2),
                       "phase": round(rng.uniform(0, 2), 2), "speed": round(rng.uniform(0.85, 1.15), 2)})
# no crowd for now (the user's call: empty seats until the spectators are made properly); floodlights on the upper
# tier's roof, sweeping (the old arena's animated spotlight, as filler)
import math
lay = json.load(open(W + "/layout.json"))
actors = []
for i, th in enumerate([-55, -25, 25, 55]):
    r = lay["rf"] + (3.06 + 2.31) * lay["S"]
    actors.append({"model": "props/fx3d/arena_spotlight", "clip": "LightSweepLoop",
                   "at": [round(r * math.sin(math.radians(th)), 1), round(lay["topY"], 1), round(lay["zc"] + r * math.cos(math.radians(th)), 1)],
                   "yaw": 180 + th, "scale": 60, "phase": round(i * 0.7, 2)})
print("crowd", len(actors))
st = {}
for k in ("solids", "platforms", "blast", "camera", "spawns", "respawn", "theme"): pass
st["id"] = "arena_v2"
st["name"] = "Brawl Circuit Arena V2"
st["description"] = "Test build of the remastered league floor: the stage on the field of an open stadium, the stands in a bowl far back, the big screen over them."
st["thumb"] = "arena_v2"
for k in ("solids", "platforms", "blast", "camera", "spawns", "respawn", "theme"): st[k] = arena[k]
# the stadium's moving lights (SceneryStage "spots"): the four floodlights on the roof throw sweeping beams and pools
# across the field and the deck (behind the fighters: a rim on them); two lamps high over the camera follow the
# fighters with a soft front light and cast their shadows back across the deck
def lamp(th):
    r = lay["rf"] + (3.06 + 2.31) * lay["S"]
    return [round(r * math.sin(math.radians(th)), 1), round(lay["topY"] + 45, 1), round(lay["zc"] + r * math.cos(math.radians(th)), 1)]
spots = [
    {"from": lamp(-25), "aim": [-60, 0, 0], "sweep": [140, 0, 40], "speed": 0.55, "phase": 0, "angle": 3.0, "color": "#9fe8ff", "intensity": 1.3, "beam": 0.24},
    {"from": lamp(25), "aim": [60, 0, 0], "sweep": [140, 0, 40], "speed": 0.5, "phase": 2.1, "angle": 3.0, "color": "#ffd98a", "intensity": 1.2, "beam": 0.24},
    {"from": lamp(-55), "aim": [-200, -70, 250], "sweep": [260, 0, 150], "speed": 0.4, "phase": 1.0, "angle": 3.0, "color": "#5ae6ff", "intensity": 1.0, "beam": 0.2},
    {"from": lamp(55), "aim": [200, -70, 250], "sweep": [260, 0, 150], "speed": 0.42, "phase": 3.3, "angle": 3.0, "color": "#ffc85a", "intensity": 1.0, "beam": 0.2},
    {"from": [-430, 560, -320], "aim": [-30, 0, 0], "sweep": [50, 0, 0], "speed": 0.35, "phase": 0.5, "angle": 6, "color": "#fff2e0", "intensity": 0.22, "shadow": 0.6},
    {"from": [430, 560, -320], "aim": [30, 0, 0], "sweep": [50, 0, 0], "speed": 0.33, "phase": 2.6, "angle": 6, "color": "#e8f4ff", "intensity": 0.22, "shadow": 0.6},
]
st["scenery"] = {
    "_about": "Arena V2 test set (tools: scratch build_arena_v2.py): the supplied FBX kit: the deck and platforms at the gameplay sizes, the field at y -70 behind the deck, two tiers of grandstands (x26) in a bowl 700-950 back, the jumbotron (x45) and booth on top, the tunnels on the field; a cartoon fan in every seat (backdrops/crowd/fans-a..d.png, drawn by make_fans.py).",
    "model": "arena_v2", "ownPlatforms": True, "far": 3000, "toon": 0, "shade": 0.8, "materialDetail": 1.0, "compressTextures": True,
    "mist": "#141a3c", "mistY": [-200, -420], "haze": [260, 1800, 0.2],
    "sky": {"file": "arena_v2_sky", "cover": True, "z": 2500},
        "crowd": {"sheet": "fans-{0}.png", "spec": "fans.json"},
    "receiveShadows": ["MainDeck", "Platform"], "castShadows": ["Platform"],
    "glassAlpha": 0.4,
    "actors": actors,
    "spots": spots,
}
st["look"] = {
    "_about": "Stadium night: a warm-white key from the front-right floodlights, a cyan fill from the left, navy shade, the stands and shell falling back into haze, bloom on the cyan / gold emitters only.",
    "key": {"color": "#fff2e0", "intensity": 1.0, "pitch": 52, "yaw": -18},
    "fill": {"color": "#46c8ff", "intensity": 0.16, "dir": [-0.7, 0.2, -0.6]},
    "ambient": {"sky": "#4a5678", "equator": "#2c3450", "ground": "#161b2c"},
    "rim": {"color": "#5ae6ff", "amount": 1.0, "side": -0.6},
    "shadows": {"strength": 0.82, "color": "#0b1840", "tint": 0.5, "contact": 0.75, "contactSize": 1.05},
    "set": {"shade": 0.85, "gloss": 0.2},
    "fog": {"color": "#18244e", "near": 200, "far": 1800, "amount": 0.34, "heightTop": -75, "heightBottom": -260,
            "heightAmount": 0.5, "glow": "#2ad0ff", "glowY": 150, "glowWidth": 120, "glowAmount": 0.05},
    "bloom": {"threshold": 0.86, "knee": 0.12, "intensity": 0.55, "tint": "#c8f4ff"},
    "grade": {"contrast": 1.06, "saturation": 1.03, "warmth": 0.0, "vignette": 0.14,
              "shadows": "#0c1a44", "highlights": "#fff2e2", "tone": 0.08,
              "lift": [0.0, 0.003, 0.012], "gamma": [1.0, 1.0, 1.0], "gain": [1.0, 1.0, 1.0]},
}
s = json.dumps(st, indent=2, ensure_ascii=False).replace("\n", "\r\n")
open(SA + "/data/stages/arena_v2.json", "w", encoding="utf-8", newline="").write(s)
