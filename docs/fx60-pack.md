# FX60 effect pack (owner-supplied, 2026-12-19)

The owner's 60 fps flipbook pack (Brawl-Circuit-FX60.zip) is installed at `StreamingAssets/fx60`:
- `fx/` holds every colour sheet.
- `tint/` holds only the greyscale copies the game tints with a player's colour.
- `animation.json`, `catalog.csv` and `HANDOFF.md` are the pack's own files.

The preview video and Preview.html stay in the zip.

The code is in `Runtime/View/EffectsView.Fx60.cs`. **OPTIONS > FX ART: NEW / OLD** switches between this pack and the old
effects; the choice is saved as `bc.fx60`.

## What plays

- **Shared, through aliases.** The old sheet names the game already plays now load the new art:
  - hit sparks (light, medium, heavy), critical, spike, smash launch
  - parry, grab catch, throw release
  - landings, skid, dash start, jump-off, double jump, tech, wall bounce
  - ledge grab, shield bubble (start, loop, end), shield hit, shield break
  - respawn platform and arrival, dizzy stars, meter ready, smash charge

  The old drawn hit marks and the 3D star are off while the new pack is on. A KO adds the edge column, tinted and turned
  toward the stage.
- **Loops with phases.** Any `-loop` sheet plays its `-start` once when it appears and its `-end` once when it goes.
- **Koko:**
  - muzzle flashes on each blaster
  - gold bolts, and overcharged bolts drawn bigger
  - overcharge body and blaster glow, the overcharge-ready flash, the ammo clip glints
  - shockwave tap
  - forward smash: plasma charge at both guns, the plasma beam shot, heat haze, plasma impact
  - V pillars, down smash spin, side blasts and floor sparks
  - up tilt puffs, spark ring, down air cone and recoil smoke, up air bolts
  - volley flashes and casings
  - servo thrust, clamp and reel-back
  - jet-pack jets, rise smoke and scorch
  - throws, tail sweep, haymaker smear, slide trail
  - BARRAGE cone, strobe and casings
  - ROBO-PUMMEL lock, combo, close shots and finisher
  - ARSENAL OVERDRIVE: rise, servo split, reticles on rivals, barrage rain, megabeam start and loop, impact, whiteout
  - emote twirl glint, spinning blaster blur
  - dodge afterimage
- **Darwin:**
  - banana gun flash, laser shot and impact, gun respawn, thrown-gun blur
  - disc trails, trap pulse once it's down, disc shock, twin-disc trails, release and lift
  - rock throw dust, trail and impact
  - gauntlet build sparks, gauntlet on, glow on a hand that wears one, fifth-punch shatter
  - forcefield loop and guard ripple
  - Eureka 1/2/3 over his head, Eureka spend, Cortex stun flash
  - gravity field and rival float
  - portal swirl and the caught flash
  - trip and face-down get-up sweeps
  - dodge afterimage

Placement and sizes are first guesses, made without seeing them in Unity. Tune them in the `Cues` table and the size
numbers in EffectsView.Fx60.cs.

## Not wired yet

- **Shared:** launch trail, KO speed trail, tech wall, run and sprint footsteps, breaker callout.
- **Darwin:** disc laser tether, held-disc glow, disc landing clamp, Cortex weak-point loop, portal pull and exit, lair
  cutscene screen hits, sparks and steam (the cutscene uses its own effects view), crawl puff.
- **Koko:** overdrive scorch.
- **Stage:** all 5 effects (motes, fireflies, platform drop, water and leaf splash).
