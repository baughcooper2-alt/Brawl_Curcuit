# Art to request (ChatGPT image generation)

What the game still draws with plain shapes or old screens, and what would lift it. Every item here is new art in the
same style as the UI kit you already supplied (glossy navy panels, silver bevels, red P1 / blue P2 light, Barlow
Condensed lettering). Clean IP only: original designs, no logos or characters from other games.

## Rules for every image

- PNG with a real transparent background (no checkerboard painted in), unless the item says "opaque".
- Sizes are for the 1920x1080 reference canvas. Bigger is fine if the proportions match.
- No text baked in unless the item says so: the game draws its own text, so a picture with words can't be translated
  or changed.
- When an item has states (idle / focused / pressed / disabled), make them the same size with the shape in the same
  place, so they swap without jumping.
- Nine-slice panels: keep the decoration in the outer 48 px border and a plain middle, so the panel can stretch.
- Name the files exactly as listed. Put them in one zip with a folder per section.

## 1. Results screen (highest priority: it still uses the old look)

| File | Size | What |
|---|---|---|
| `results/winner-banner.png` | 1600x300 | A wide plate behind "<NAME> WINS!" (the game writes the name). Gold trim, light rays. |
| `results/place-card-1.png` ... `place-card-4.png` | 420x620 each | Player result cards for 1st (gold), 2nd (silver), 3rd (bronze), 4th (steel). Empty middle for the fighter's picture and stats; a big empty circle at the top for the place number. |
| `results/place-card-glow-p1.png`, `-p2.png` | 460x660 | A red / blue edge glow drawn around a player's card when they press OK. |
| `results/stats-panel.png` | 900x700 | Nine-slice panel for the stats list (rows drawn by the game). |
| `results/ready-stamp.png` | 240x120 | A "ready" stamp/check badge that lands on a card when its player confirms. No text, just the check and the badge shape. |
| `results/background.png` | 1920x1080, opaque | The stadium at night with confetti and spotlights, darker in the middle so the cards read. |

## 2. Match callouts (the big words in a fight)

Each about 1600x420, transparent. These are the one place where baked text is right: make them as bold, slanted 3D
lettering with a silver bevel and coloured light.

- `callouts/ready.png`, `callouts/go.png` (the start)
- `callouts/game.png` (the match ends), `callouts/time.png` (time ran out)
- `callouts/sudden-death.png`
- `callouts/ko.png` (a smaller one, 900x300, flashes when someone is knocked out)
- `callouts/circuit-breaker.png` (when a Circuit Breaker fires)

## 3. Pause menu

- `pause/panel.png` 900x760 nine-slice panel with a darker, see-through middle (about 70% opaque).
- `pause/header.png` 900x140: the plate across the top that "PAUSED" sits on.
- The buttons reuse the kit's `button-main-*`.

## 4. Stage select

- The two stages (Brawl Circuit Arena, Canopy Outpost) use the renders from their 3D handoff for now. A painted
  640x360 card per stage (`stages/arena.png`, `stages/canopy.png`) would look better.
- `backdrops/arena_sky.png`, `backdrops/canopy_sky.png` 2048x1024, opaque: the sky behind each stage (now a plain
  gradient). The arena: the stadium's roof at night with lights. The canopy: a jungle sky with distant trees.
- `stages/random.png` 640x360: a "random stage" card (a question-mark shape, no letters).
- `components/stage-frame-idle.png`, `-focused.png` 680x400: the frame around a stage preview.

## 5. Character select extras

- `components/tile-random.png` 160x160: the "random fighter" tile.
- `components/tile-locked.png` 160x160: a locked slot (padlock), for fighters to come.
- `components/cursor-p1.png`, `cursor-p2.png`, `cursor-cpu.png` 96x96: each player's pointer token (a glove or chip
  shape in their colour, no letters).
- `components/fight-banner.png` 1920x160: the "ready to fight" strip across the screen once everyone has picked
  (the game writes the words).
- `components/swatch-idle.png`, `swatch-focused.png` 64x64: colour-choice buttons for alternate costumes.

## 6. Fighter art (for each fighter: Darwin, Koko)

- `characters/<id>-victory.png` 1200x1600: a full-body victory pose, the same rendering style as `<id>-full.png`.
- `characters/<id>-defeat.png` 1200x1600: clapping or disappointed, for the losers' cards.
- `icons/stock-<id>.png` 96x96: a small head icon for the stock counter in the match HUD.
- `characters/<id>-vs.png` 1920x1080: a dramatic key art for a "VS" screen before the match.

## 7. Controller and keyboard glyphs

The kit has only `prompt-a/b/x/y` (Xbox style). For Steam Input and the Deck:

- Xbox: `lb rb lt rt start select dpad-up dpad-down dpad-left dpad-right ls rs` (96x96 each).
- PlayStation: `cross circle square triangle l1 r1 l2 r2 options share dpad-* l3 r3`.
- Nintendo: `a b x y l r zl zr plus minus dpad-* ls rs`.
- Keyboard: a blank key cap (96x96) and a wide one (192x96); the game writes the letter on it.

Name them `prompts/<pad>-<button>.png`, e.g. `prompts/ps-cross.png`.

## 8. Effects (sprite sheets)

Each one a grid of frames on a transparent background, 4 columns x 4 rows, each frame 256x256 (sheet 1024x1024). Bright
centre, soft edge; drawn to be added on top of the scene (glow).

- `fx/hit-light.png`, `fx/hit-medium.png`, `fx/hit-heavy.png`: impact bursts, growing in size and spikiness.
- `fx/shield-bubble.png` (one frame, 512x512): a round energy shield, white so the game can tint it per player.
- `fx/dust-puff.png`: a landing / dash dust cloud.
- `fx/ko-blast.png`: the explosion of light when someone is knocked off the screen.
- `fx/psy-ring.png`: Darwin's psychic ring (pink/violet).
- `fx/muzzle-flash.png`: Koko's pistol flash (orange/yellow).
- `fx/landing-ring.png`: a flat shock ring on the floor (seen from slightly above).

## 9. Title, loading and splash

- `backgrounds/title.png` 1920x1080, opaque: the title-screen key art (both fighters facing off, the stadium behind).
  Leave the middle top free: the game puts the logo there.
- `backgrounds/loading.png` 1920x1080, opaque: a calmer version for the loading screen and tips.
- `logos/studio.png` 1200x600: your studio's logo for the splash, if you have one.

## 10. Store and Steam (needed before release, not in the game)

Steam's sizes: header capsule 920x430, small capsule 462x174, main capsule 1232x706, vertical capsule 748x896, library
capsule 600x900, library hero 3840x1240 (no text), library logo 1280x720 (transparent), page background 1438x810.
Each wants the logo and both fighters, readable when tiny.

## How to send them

Put the zip in Downloads and tell me its name, the same as the UI kits. I'll install each file, wire it into the
screen, and tell you anything that didn't fit.

## Which items need image-to-3D

Almost everything above is flat 2D art (PNG). Only these are worth making as 3D models (image to 3D, like the
pedestals and stages). They go to `models/props/` or `models/stages/` as GLB:

- **Victory stage** (`models/stages/victory.glb`): the set the winners stand on in the results screen. It's now a
  plain glowing grid floor. A stadium centre stage with a winners' podium (1st / 2nd / 3rd blocks) would replace it.
- **Results podium blocks** (`models/props/podium-1.glb`, `-2`, `-3`): as separate blocks, if they aren't part of
  the victory stage.
- **Trophy** (`models/props/trophy.glb`): held up or shown beside the winner.
- **More stages**: any new map, made the same way as the Arena and Canopy Outpost handoff.

Leave as 2D: buttons, panels, icons, callouts, glyphs, portraits, fighter poses, effect sprite sheets, skies and
store art. These are drawn flat on screen, so a 3D model would only make them slower and blurrier.
