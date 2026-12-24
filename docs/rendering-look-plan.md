# Rendering look upgrade: plan (2026-12-22)

Brawl Circuit renders on Unity 6000.0.32f1's built-in pipeline into an LDR gamma backbuffer, with its own post stack
(`Runtime/Render/PostFx.cs` + `Resources/BrawlCircuit/PostFx.shader`). This pass gives every stage its own lighting
and look, driven by one `look` block in the stage JSON. Proving Grounds and Frame Lab get profiles now. A new map
needs only its own block.

Budget: 60 fps on a mid-range PC (GTX 1650 / i3-10100F class) at High, so at most about **+0.5 ms** of render cost per
frame at 1080p. No new render passes and no second real-time light: everything added is a few shader instructions or
a uniform.

## What was there

- **Lights:** one directional sun (`GameLoop.SetupScene`, Euler 50/-30, soft shadows, strength 0.68), trilight
  ambient, `StageLighting` (stage rim on the fighters; sun and ambient from a living stage's painting or a
  `lighting` block). The authored colours were bent: the key lerped toward white, the ambient greyed and scaled.
- **The set shader (`SceneryLit`)** ignored the light completely. It didn't read the sun's colour, the ambient or any
  fill: `lit = texture × lerp(0.62, 1.12, n·l × shadow)`. A stage's light reached only the fighters, so the set and
  the fighters never sat in the same light.
- **Fighters (`Toon`):** cel step, rim, stage rim, ambient through SH. `_TrueColour` normalises the total light, so
  raising key intensity changes the key/ambient ratio and hue, not the brightness.
- **Shadows:** quality from `Gfx` (Soft, 512–4096, 1–4 cascades, StableFit), strength fixed at 0.68 and reset by
  every `Gfx.Apply`. Contact discs under the fighters were a fixed navy at 0.62.
- **Post:** bloom (threshold, a knee hard-wired to 0.5 × threshold, 4 levels), grade (exposure, contrast,
  saturation, warmth, lift, shoulder, vignette), split tone, LUT strip, depth fog and "calm" past the fighters, AO,
  light shafts, FXAA + sharpen. Its depth fog starts 60 units past the fighters' plane and ends 1400 past it, so it
  barely registers on a small set. It also reads the depth behind transparent effects.
- **Fog:** `RenderSettings.fog` is on, but no Brawl Circuit shader compiles fog variants, so it does nothing.
  `SceneryLit` has its own haze (by z) and mist (below a height).

## The `look` block

One block per stage. Every field is optional. A stage without a `look` block renders exactly as before: the old
`lighting` and `grade` blocks still work, and every new shader input is 0 = off.

```jsonc
"look": {
  "key":     { "color": "#f2f6ff", "intensity": 1.15, "pitch": 58, "yaw": -24 },   // the sun: colour, x the scene's 1.2, direction (degrees)
  "fill":    { "color": "#3fd8ff", "intensity": 0.35, "dir": [0.7, 0.15, -0.7] },  // shadowless wrap light from the other side (a shader term, not a Light)
  "ambient": { "sky": "#5d74a8", "equator": "#33456e", "ground": "#1a2440" },     // trilight, used as written
  "rim":     { "color": "#46e8ff", "amount": 1.0, "side": -0.6 },                  // the stage rim on the fighters (StageLighting)
  "shadows": { "strength": 0.8, "color": "#0a1430", "contact": 0.7, "contactSize": 1.0 },
  "set":     { "shade": 1.0, "gloss": 0.25 },                                      // how the set takes the light: sun shaping, glossy sheen on up-facing surfaces
  "fog":     { "color": "#1b3c6e", "near": 150, "far": 1400, "amount": 0.45,       // distance haze on the set (by depth behind the fighters)
               "heightTop": -20, "heightBottom": -260, "heightAmount": 0.8,        // height fog: thickening below heightTop, full at heightBottom
               "glow": "#2ad4ff", "glowAmount": 0.25 },                             // a glow band in the haze along the deck's height
  "bloom":   { "threshold": 0.82, "knee": 0.12, "intensity": 0.55, "tint": "#bff4ff" },
  "grade":   { "exposure": 1.0, "contrast": 1.06, "saturation": 1.04, "warmth": -0.05, "vignette": 0.14,
               "shadows": "#0a1838", "highlights": "#fff6ea", "tone": 0.14,         // split tone
               "lift": [0.0, 0.005, 0.02], "gamma": [1, 1, 1], "gain": [1, 1, 1],  // lift / gamma / gain curves per channel
               "lut": "cool_night", "lutAmount": 0.0 }
}
```

`StageLook` (`Runtime/Render/StageLook.cs`) parses the block once and feeds the existing pieces:
`StageLighting` (sun, fill, ambient, rim, shadow), `StageGrade` (bloom, grade, curves, LUT) and the set's materials
(through shader globals). `GraphicsChecks`-style range checks (`StageLook.InRange`) keep authored values inside
what the picture can take.

## The pieces

### 1. Per-stage light
- The key's colour, intensity and **direction** come from the profile. They're applied as the match starts and put
  back as it ends. Pitch and yaw matter in a side-on game: a steeper pitch keeps the platforms' shadows on the deck
  instead of off its back edge.
- **Fill** is a shader global (`_BC_FillLight`, `_BC_FillDir`) read by `Toon` and `SceneryLit` in their base pass:
  one wrapped `n·l`, no shadow, no extra draw call. (A second `Light` would need ForwardAdd passes, which neither
  shader has, and those cost a draw per object.)
- **Ambient** is set as authored (no greying), as trilight.

### 2. Shader pass on the set and the fighters
- **`SceneryLit`** gets a lit path behind a global switch (`_BC_Look` = 1 while a profiled stage is up; 0 keeps the
  old formula for every other stage and the menus). In that path: texture × (key colour × n·l × shadow + fill +
  hemisphere ambient). Shadowed light leans toward the stage's shadow colour instead of grey. There's a gloss sheen
  of the haze colour on up-facing surfaces (the deck reads as a polished floor), and the profile's haze and height fog
  apply. `glow_` parts stay self-lit. These are uniforms and plain branches, not `shader_feature` keywords: the set's
  materials are made at runtime, so keyword variants would be stripped from builds.
- **`Toon`** (fighters) adds the fill term and leans its shadowed band toward the stage's shadow colour
  (`_BC_ShadowTint`, 0 = off). The cel look, `_TrueColour` normalisation, rims and looks stay as they are.

### 3. Shadows
- Per-stage shadow **strength** goes through `Gfx` (`Gfx.stageShadowStrength`), so a graphics change mid-match keeps it.
- The shadow **colour** tints the shadowed side of the set and the fighters (above), so a shadow reads as cool,
  dark air instead of grey dirt.
- **Contact shadows** take the profile's colour, strength and size, so they're grounded on dark decks too.
- Shadow distance keeps following the camera (`Gfx.UpdateShadowDistance`), so the whole map goes on the play area.

### 4. Fog and depth
- **Distance haze** on the set, by depth behind the fighters' plane (`near` to `far`), toward the fog colour. It
  separates the deck, the pillars and the back wall by value.
- **Height fog** under the deck (thickening from `heightTop` down to `heightBottom`): the set sinks into its air
  instead of ending in a black hole, and a falling fighter reads as falling away.
- **Glow band:** a faint light in the haze at deck height, the "horizon" of an indoor set.
- All three live in `SceneryLit` (per pixel, on the set only), not in the post stack. Post fog reads the depth
  behind transparent effects, so it would wash out hit sparks and the player tags. The post depth fog and calm stay
  near 0 on profiled stages.

### 5. Subtle bloom
- The knee is now part of the profile (it was hard-wired at 0.5 × threshold, so a 0.75 threshold really started
  glowing at 0.375; that's why light fur and skin bloomed on Proving). A high threshold with a narrow knee lets only the
  neon strips, glows and sparks bloom.
- It stays LDR. The cost is unchanged (the same 4-level chain).

### 6. Colour grading
- **Lift / gamma / gain** per channel (ASC CDL-style curves) is added to the existing exposure, contrast,
  saturation, warmth, split tone, shoulder and vignette. A LUT strip (`StreamingAssets/luts/<name>.png`) still works
  for a map that wants a baked look.
- Grading is a few instructions in the composite pass that already runs.

## Performance rules
- No new passes, render targets or lights. The fill, shadow tint, haze, height fog and gloss are ALU in passes
  that already run. The post composite gains the curves only.
- The depth texture (an extra depth pass) is only on when the post's fog, calm or shafts are on. Profiled stages
  leave them at 0, so it's off unless AO asks for depth-normals.
- Verified with `Brawl Circuit > Look Check` (`Editor/LookCheck.cs`): 60 GPU-synced 1080p renders of the match camera
  per stage, at High and Ultra, before and after, plus Arena (no profile) as the no-change control.

## Adding a new map
1. Build its set as usual (`scenery.model`).
2. Copy the `look` block above into its JSON and change the colours. Start from Proving's block for a night or
   indoor set, or Frame Lab's for a neutral daylit one.
3. Run `Brawl Circuit > Look Check` with the map in `-stages` (or add it to `DefaultStages`) and compare the shots.

## Result (2026-12-22, built and checked in the editor)

Built as planned, merged with the Codex Arena V2 material-detail commit (e689b0a: normal / metal-rough / occlusion /
emissive maps on the set, `materialDetail` per map), which now works under both the old set lighting and the look
path. Extra from the check: a set only received shadows on nodes named like its `deck` (default "platform"), so
Proving's deck never took any. The scenery block now takes `receiveShadows` / `castShadows` (node-name prefix
lists): Proving's platforms cast on its deck, its deck, platforms and pillars take shadows.

`Brawl Circuit > Look Check`, GTX 1650 / i3-10100F, 1080p render cost of the match camera (ms, GPU-synced):

| stage | High before | High after | Ultra before | Ultra after |
|---|---|---|---|---|
| proving (profiled) | 3.05 | 3.50 | 4.24 | 4.55 |
| framelab (profiled) | 2.76 | 2.66 | 3.73 | 3.64 |
| arena (Codex material remaster) | 3.99 | 4.90 | 6.06 | 7.06 |
| canopy (no profile, control) | — | 4.02 | — | 6.56 |

Proving costs about 0.4 ms more (the platform shadow casters, the set's lighting); Frame Lab costs the same. All of
them are well inside 16.7 ms at 1080p on this card. Arena's +0.9 ms is the material-detail branch's, not this pass's.
Shots: `BrawlCircuit/Captures/LookCheck/` (`before_*`, `after_*`; the folder is git-ignored).

Not done yet: a play-test in a real match (moving camera, hits, a settings change mid-match, menu → match → menu);
tuning by eye on a monitor; Proving's deck is still a fairly saturated blue (lower `ambient.sky` or `set.shade` to
calm it).

## Second pass (2026-12-24): calm backgrounds, light with range, stage light on fighters

New in the `look` block (all optional):

- `back` {near, far, saturation, contrast, dim, tone, crowd, soft, sky}: the set fades from full strength at `near` to
  these values at `far`. `crowd` dims the crowd further, `soft` reads blurrier textures far away.
- `bounce` {color, amount, height}: the floor's colour lighting fighters from below, fading out by `height`.

How it is drawn: `Toon` and `SceneryLit` add their lights up in linear and encode back. On High and Ultra, with
post-processing on, the match camera keeps values above white and `PostFx` rolls them off (half by the strongest channel, half
each channel alone: all by the strongest turned gold orange, all alone washed it out). `StageReflection` films the
stage once into a small cube when a match loads, for metal. Fine creases darken from the normal map.

**The HDR format is R11G11B10** (Graphics settings, all three tiers): about 2 ms cheaper than the 16-bit one here. It has
**no alpha**, so any camera with a see-through background must set `allowHDR = false` (results, pedestals).

Render cost on High, same machine as above, ms: arena 12.0, aurora 9.8, canopy 11.1, moonreed 11.0, nightshift 12.1,
redrock 12.7, tidebreak 10.3, proving 8.7. Arena on Ultra: 17.3, just over the 16.7 that 60 FPS allows.

## Frame rate (2026-12-24)

The target is 60 FPS as the minimum: every frame within 16.67 ms, not just the average. Measure it in a release build with
`-bcbench` (how to use it: the top of `Runtime/Render/Benchmark.cs`), alone on the machine. i3-10100F, GTX 1650, 1920x1080,
High, four computer fighters, no vsync, 18 s a stage:

| stage | average FPS | 1% low | frames over 16.67 ms |
|---|---|---|---|
| proving | 172 | 134 | 0 of 3099 |
| canopy | 117 | 80 | 1 of 2097 |
| nightshift | 138 | 118 | 0 of 2488 |
| redrock | 137 | 119 | 0 of 2461 |
| moonreed | 121 | 106 | 0 of 2182 |
| aurora | 132 | 107 | 0 of 2378 |
| tidebreak | 136 | 114 | 0 of 2444 |
| arena_v2 | 111 | 96 | 8 of 2001 |

Before, arena_v2 ran at 41-49 FPS with every frame over. The arena's 8 were one burst of a quarter second; run again it had 0
to 3, and aurora had such a burst instead (5 frames, the worst 58 ms). Its cause isn't known.

What made the difference: each part's triangles put in a good order at load (`mesh.Optimize`), two frames in flight
(`maxQueuedFrames` 2: up to one more frame of input lag), code compiled at start (`CodeWarmup`), effect pictures unpacked in
the background (`SheetLoader`), effects, HUD and props made ready before the match, only the last three stages kept in memory,
and the HUD gone through once a frame, not twice (`useGUILayout`).

Still open:
- **A stage's first load takes 9-12 s**, about 7 of them compressing its textures (`tex.Compress`), as before this work.

**With vsync on** (the default) a few frames used to be shown for two refreshes (33 ms): 0 to 13 in a 30-35 s match on canopy.
Windows (the Balanced power plan) took the game's waiting for a light load and slowed the processor to 50-75%, so a busier frame took
twice as long. `CpuAwake` keeps one spare core busy at the lowest priority during a match (never on battery, in menus or paused):
no doubled frame in 30 s on each of the eight stages (four fighters, High), and the render thread's slowest 1% down from 7.5 ms to 3.7. A higher process
priority, Windows' own "high performance" request for a process, exclusive full screen and 3 frames in flight didn't help.
