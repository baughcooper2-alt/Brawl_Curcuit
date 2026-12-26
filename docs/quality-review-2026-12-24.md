# Why the game doesn't look like Smash yet, and what to fix (2026-12-24)

Based on our own match pictures (Brawl Circuit arena, Proving Grounds, Canopy Outpost; High and Ultra), the drawing
code, the Sakurai videos the owner sent, and write-ups of how Smash Ultimate and MultiVersus are drawn. Principles
only: nothing here copies another game's art, motion or data.

## The short answer

The fighters are not short of detail: 55,000 to 97,000 triangles each, with three 2048 textures. The gap is in
how the picture is put together:

1. The backgrounds fight the fighters for attention.
2. The light on the fighters and on the stage falls off abruptly, so round shapes look less smooth than they are.
3. Fine painted grain (fur, scratches, floor marks) turns to noise at match distance.

So yes, colour is a large part of it, but mostly the stages' colour and contrast rather than the fighters'.

## What we measured

Match camera, High, 1920x1080. Light and spread run 0 to 1. Detail is the average change between neighbouring pixels.

| Stage | Behind the fighters: light | spread | detail | Darwin's body: light | Floor: light |
|---|---|---|---|---|---|
| Brawl Circuit arena | 0.26 | 0.15 | 0.025 | 0.30 | 0.58 |
| Canopy Outpost | 0.63 | 0.18 | 0.030 | 0.26 | 0.66 |
| Proving Grounds | 0.13 | 0.03 | 0.000 | 0.29 | 0.27 |

- In the arena, the crowd behind Darwin is almost as bright as he is and has *more* fine detail (0.025 against his 0.022).
- In Canopy, the background is over twice as bright as he is and about 3% of the picture is pure white. He reads as a dark shape.
- Fighters stand out best in Proving Grounds, the plainest room we have, because what is behind them is calm.

These are one picture per stage and one fighter, so they show the pattern, not exact targets.

## What to fix, in order

| # | Fix | Why it matters | Size |
|---|---|---|---|
| 1 | **Calm the backgrounds.** Crowd and signs darker, softer and less colourful; haze that grows with distance; Canopy's leaves and waterfall brought down | Biggest visible gain, helps every fighter at once | Small per stage; most of it is the stage's `look` block |
| 2 | **Light with real range.** Linear lighting and HDR, with a gentle roll-off to white | Smooth shading on round shapes, no burnt highlights, better glow | Large: every stage and fighter needs its colours re-matched. Try it on one stage first |
| 3 | **Smoother fighters.** Weaker fine grain at match distance, broader fur shapes, wider light-to-shade step | The "smoothness" that is missing | Medium; shader first, then textures fighter by fighter |
| 4 | **Stage light on the fighters.** Floor colour bouncing up, soft reflections on metal and glass, creases shaded on High too (Ultra only now) | Fighters look like they stand *in* the stage | Medium; watch the frame cost |
| 5 | **Quieter floors.** Fewer scratches, less contrast where fighters stand | The floor is the most looked-at part of the stage | Small |
| 6 | **Idle poses that show the face.** Darwin's fists cover his in the match view | Character reads from far away | Small |
| 7 | **Hit freeze polish.** Check that shake strength can be set per move, and that the attacker's limb creeps forward in the freeze | Heavier hits | Small. The rest of Sakurai's list (victim shakes more, shake fades, scales with camera distance) is already in |

Speed: the arena costs about 13 ms a frame to draw on a GTX 1650 at High, out of 16.7 ms for 60 FPS. Fixes 2 and 4 must
pay for themselves, for example by simplifying the crowd.

## What the videos say, and where we stand

| Point from the videos | Us |
|---|---|
| Ultimate's jump shoots up, brakes for a few frames, then falls under normal gravity | Added today (SNAP, below) |
| Mixed characters belong together when colour is held back enough for the stage's light to tint them, and texture detail is evened out | Partly: colours were fixed earlier; detail still varies between fighters |
| Near things strong contrast, far things weak; soften the background where fighters get lost | Missing: fix 1 |
| Each stage has one clear colour mood, with real depth and haze | Partly: the tools exist, the haze barely shows |
| Spend the effort at the centre of the screen and on the ground they stand on | Reversed in the arena: the crowd has the most detail |
| Draw the light: coloured light, colour shift between lit and shaded sides, air | Partly: fixes 2 and 4 |
| Effects should fly deep into the screen and out from behind bodies, and need dark parts to show on bright stages | Added today for knockouts; hit effects not reviewed |
| Someone goes over the final picture of everything, many times | Worth making a habit: one same-camera picture of every stage before each release |

## Built today

- **SNAP movement, the new default.** Full jumps cover about 55% of their height in the first 4 frames, then hang and
  drop. Double jumps are about as high as a full jump for most of the roster (Echo's is lower on purpose, he glides).
  Air steering is weaker than FLOW, which was a choice in RULES > MOVEMENT until 2026-12-25 (now everyone plays SNAP). 30 computer matches on each: SNAP 126 s a
  match, 133 knockouts, 2 falls without a hit; FLOW 142 s, 138 knockouts, 0 falls.
- **Knockout splash** in two parts, one behind the stage and one in front, with light rings that pass both sides.
- **The barrier.** A hexagon wall lights up as someone flies toward the edge, and shatters when they cross it.

## Sources

- Sakurai's channel: https://www.youtube.com/@sora_sakurai_en (Game Concepts RDrNWAHaKfI, Stages lvYN7JciOdk, Live
  Action and Animation luB-5GqW55Q, Supervising Sora qqjXBzWX3_A, Jump Physics noKsDZ-UPq8, Major and Minor Elements
  NBXt-Uq7dHg, Hit Stop tycbMSjDDLg, Drawing Light FuAtKjEuck8, Final Output MGPwDINsVbU, Flash and Smoke ZDopYzDX-Jg)
- https://www.ssbwiki.com/Jump, https://www.ssbwiki.com/Gravity, https://ultimateframedata.com/stats
- https://scanmountgoat.github.io/Smush-Material-Research/
- https://nintendoeverything.com/analyzing-the-art-style-of-every-smash-game/
- https://www.gameshub.com/news/features/multiversus-interview-relaunch-2024-2640479/

## Update: fixes 1, 2 and 4 are in (same day)

Same camera, High, before → after:

| Stage | Behind the fighters: light | detail | Pure white in the picture |
|---|---|---|---|
| Brawl Circuit arena | 0.26 → 0.20 | 0.026 → 0.013 | 0% → 0% |
| Canopy Outpost | 0.64 → 0.48 | 0.032 → 0.016 | 3.0% → 0% |
| Nightshift | 0.34 → 0.27 | 0.022 → 0.013 | 0.5% → 0% |
| Redrock | 0.56 → 0.45 | 0.026 → 0.014 | 1.9% → 0% |
| Tidebreak | 0.52 → 0.43 | 0.026 → 0.013 | 1.3% → 0% |
| Moonreed | 0.46 → 0.39 | 0.026 → 0.016 | 0.9% → 0% |

Creases on High come from the texture's fine relief only; contact shading between body parts is still Ultra only.
Still open: 3 (smoother fighters), 5 (quieter floors), 6 (idle poses), 7 (hit freeze).
