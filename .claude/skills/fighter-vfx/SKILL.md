---
name: fighter-vfx
description: How to design, build and review visual effects in Brawl Circuit so they are flashy, readable and never hide the fighters, based on Sakurai's 11 effects videos and the team's own rules. Use whenever adding, changing or reviewing a hit mark, guard mark, swing or blade trail, explosion, fire, smoke, dust, projectile, aura, charge glow, flash, screen shake, KO burst or ultimate effect, or when effects are called washed out, too bright, hazy, cluttered, weak, inconsistent, too small, too big or hard to see, even if the user names only the fighter or the move.
---

# Fighter VFX

An effect has one job: tell the player what just happened, in a fraction of a second, on any stage, without hiding who it
happened to. The usual failures are stacked glow that turns to white haze, a fighter buried in their own move, and one
effect scaled up instead of designed for its size.

When guidance conflicts, follow this order:

1. What the developers said about this effect, then [references/team-rules.md](references/team-rules.md).
2. This game's existing look and code: [references/our-game.md](references/our-game.md).
3. Sakurai's principles: the topic pages below, drawn from [references/transcripts.md](references/transcripts.md).

For body motion use `fighter-animation`. For stage light and mood use `game-visuals`. For new sheets use
`game-asset-pipeline`. For frame drops use `performance-optimization`.

## Which page to read

| Working on | Read |
|---|---|
| Glow, brightness, colour, flashes, status tints | [contrast-and-blending.md](references/contrast-and-blending.md) |
| Hit marks, guard marks, anything drawn over a fighter | [hit-marks.md](references/hit-marks.md) |
| Explosions, fire, smoke, how big something feels | [explosions-and-scale.md](references/explosions-and-scale.md) |
| Swing, punch, kick and weapon trails | [trails.md](references/trails.md) |
| Shake, rumble, camera kick | [screen-shake.md](references/screen-shake.md) |
| Particle counts, sheets, flat cards | [particles-and-billboards.md](references/particles-and-billboards.md) |
| Ordering a whole move's effects frame by frame | [frame-studies.md](references/frame-studies.md) |

An ultimate or KO usually needs several. Read the exact transcript too when a page's rule decides something important.

## Core rules

- **Contrast:** put dark or solid shapes with every bright one. Glow supports a shape; it is never the whole shape.
- **Fighters stay visible:** leave the centre open or keep the body partly visible.
- **Clear stages:** a strong effect starts, peaks, breaks up and ends. It is not one picture fading out.
- **Right scale:** a big effect needs denser detail, not the same detail enlarged.
- **Short life:** end quickly, but finish the ending. Multi-hits are shorter than single hits.
- **Match the blow:** a jab must not look like a smash. Design each size.
- **Belongs to the fighter:** shape, colour and material come from their weapon, element and personality.

## Steps

1. **Name the job** in one sentence: which moment, how strong, what the player must learn from it, how many frames it has.
   Take the frames, hitstop and hitboxes from the move's data. Never change gameplay numbers to suit an effect.
2. **Read** the topic page, `our-game.md`, and the code for the closest effect we already have.
3. **Plan the layers** as a short frame list: what appears, in front of or behind the fighter, solid or additive, bright or
   dark, when it leaves.
4. **Reuse first:** a preset or a `hitfx.json` entry, then an existing helper, then a new piece. A new shader is the last
   choice.
5. **Build**, with Low performance, reduced motion and reduced flashes handled in the same change.
6. **Capture and review** with the checklist. Name the weakest thing, fix it, capture again. Do this at least once.
7. **Report** with pictures: what changed, what was checked, what was not seen in motion. For a lasting effect on a
   fighter's body, show samples and wait for approval first.

## Review checklist

- [ ] Reads on the brightest stage and on the darkest.
- [ ] Reads at the closest and the farthest camera.
- [ ] Both fighters can still be found on the peak frame.
- [ ] No large area is plain white for more than a moment.
- [ ] Sits where the attack met the body, not at a fighter's centre by default.
- [ ] Frame by frame, each stage is distinct. At full speed, it reads as one event.
- [ ] Looks the same strength each time the same move is used.
- [ ] A busy four-player fight is still readable, and frame rate holds.
- [ ] Reduced motion, reduced flashes and Low performance still show what happened.
- [ ] Effects never read as a longer or larger hitbox than the real one.

Say plainly which boxes could not be checked. Still frames cannot prove timing.

## Limits

Use Smash for principles only. The pictures in `references/pictures` are screenshots of someone else's game, for study:
never put them, or a traced copy of them, in the game. Our shapes, colours and motifs are our own.

That folder is ignored by Git because the repo is public, so it may be missing on another computer. The rules stand without
it; the originals are attached to the HQ records listed in `references/transcripts.md`. Never force-add it.
