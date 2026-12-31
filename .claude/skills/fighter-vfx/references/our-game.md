# Effects in our game

Read from the code on 2026-12-31, not from watching a match. Line-level details drift, so confirm in the file before relying
on one. Paths are under `BrawlCircuit/Assets/BrawlCircuit/` unless noted.

## Where things live

| Effect | File |
|---|---|
| A move's look: spark style, trail colour and style, preset | `../StreamingAssets/data/hitfx.json`, read by `Runtime/Feel/HitFx.cs` |
| Presets: sizes, colours, dark "ink", timing, shake, flash, trail | `Runtime/Feel/AttackEffectProfile.cs`; assets in `Resources/BrawlCircuit/VfxPresets` |
| How hard a hit feels, shake size | `Runtime/Feel/CombatFeel.cs`, `CombatTuning.cs` |
| Hit marks: blunt and blades / elements and explosions | `Runtime/View/EffectsView.HitMark.cs` / `EffectsView.SmashMark.cs` |
| Solid, hard-edged hit shapes in each fighter's style | `EffectsView.Anime.cs`, `AnimeFx.shader` |
| Swing trails | `SwingTrail.cs`, `Trail.shader`; fed by `FighterView.cs` |
| Flashes, rings, jets, bolts on one shared shader | `EffectsView.Fancy.cs`, `Vfx.shader` |
| Fire, acid, frost, energy / burning after a hit | `EffectsView.Elements.cs` / `EffectsView.Afflict.cs` |
| Smoke and dust | `PuffBatch.cs`, `ToonSmoke.shader`, `EffectsView.Motion.cs`, `EffectsView.Movement.cs` |
| Sprite sheets | `EffectsView.Sheets.cs`, `EffectsView.Fx60.cs`; see `docs/fx60-pack.md` |
| One fighter's own effects | `EffectsView.<Fighter>.cs`, `ProjectilesView.<Fighter>.cs` |
| KO | `EffectsView.Ko3D.cs`, `KoBurst3D*.cs`, `KoStyles.cs`; arena edge in `EffectsView.Barrier.cs` |
| Screen flash / fighter tint | `ScreenFlash` in `EffectsView.cs` / "Flashes" in `FighterView.cs` |
| Camera shake, kick, zoom punch, rumble | `CameraRig.cs`, `CameraSettings.cs` |

Effects are presentation only. They never change the simulation, hitstop, damage or hitboxes.

## Already in line with the transcripts

- Hit marks are layered, dark behind bright, sized by the blow, shorter for multi-hits, and hold through hitstop.
- `Vfx.shader` gives a hot heart, coloured body and a dark rim, so it reads on bright stages.
- A launch direction streak shows during hitstop (`DiArrow`).
- Smoke breaks into wisps instead of only fading.
- Puffs are batched into one mesh with a cap of 1024.
- Preset screen flashes are limited to one every 12 frames, and Reduced Flashes turns `ScreenFlash` off.

## Differences to weigh

These are observations, not approved changes. Ask before changing a look the owner has accepted.

- **Shake:** hits use one noise shake scaled by strength, leaning along the blow, plus a springy kick. Sakurai uses separate
  patterns by size. Landings and heavy steps kick vertically, and heavy runners have their own mostly vertical rumble. Shake
  already shrinks close in, and the look-at point moves with the camera.
- **Reduced Motion and hit shake:** heavy steps and rumble check the setting. No check was found for hit shake or the zoom
  punch in `GameLoop.cs`, `CameraRig.cs` or `EffectsView.cs`. Confirm in play.
- **Trail looks:** `SwingTrail` has looks for blades, heavy weapons, two-tone, electric, wind, flame and beam. With FX ART on
  NEW (the default) `FighterView` sets every fighter swing to "clean", so the styles in `hitfx.json` do not show; Morana's
  accents are also clean. The code gives a reason: a miss is plain white, and a hit earns the colour. That is a choice to
  raise with the team, not a bug.
- **Trail consistency:** the ribbon samples the moving limb or blade each drawn frame and fills the gaps, so its shape
  depends on the sampled motion. That fits the team's suspicion but has not been tested. Test one move many times at steady
  and uneven frame rates before choosing a fix. A set mesh for the fastest swings is the transcript's alternative.
- **Struck flash:** the fighter goes brighter for a few frames with no added shadow, and no scaling by camera distance was
  found in that code.

## Blending list, for the contrast review

- **Always additive shaders:** `Barrier`, `Fire`, `KoGlow`, `LightBeam`, `MenuParticle`, `Plasma`.
- **Premultiplied, so each effect chooses how much it covers:** `AnimeFx`, `EnergyBlast`, `FinishBurst`, `FlameBolt`, `FloorSlam`,
  `FoxTail`, `FrostPuff`, `FxSheet`, `GapRing`, `Hazard`, `LiquidBeam`, `MuzzleBurst`, `ShieldBubble`, `ShieldBurst`, `ShieldSwirl`,
  `SkinBolt`, `SpikeStar`, `TwinFlame`, `Vfx`.
- **Ordinary alpha:** `Bubble`, `ContactShadow`, `Ice`, `Storm`, `ToonSmoke`.
- **Set by the caller:** `Trail`, `Unlit`. Look for `additive: true` or `Mats.Glow`, which is additive by default.
- **Sheets:** `"additive"` in each `animation.json`; missing means additive. Now 69 of 100 sheets in `ui/kit/fx` and 274 of 366
  in `fx60` are additive. Start the review here, with the ones that play largest on bright stages.

## Fighter tints now

| Meaning | Tint |
|---|---|
| Invincible | Blinking grey-white |
| Intangible, dodging | Cool blue-grey |
| Charge starts | Short gold, then rim light |
| Just struck | White, a few frames |
| Checkmate hold | Violet |
| Shield close to breaking | Red pulse |

Fighters have more of their own in `FighterView.cs`. Check that list before adding a colour with a second meaning.

## Seeing the result

- **Combat VFX Test Arena:** `Scenes/CombatVFX_TestArena`. Preview effects, edit and save presets, free camera.
- **Brawl Circuit > Capture Hit Marks:** saves each hit frame by frame to `BrawlCircuit/Captures/HitMarks`. Add cases in
  `Runtime/Arena/HitCapture.cs`.
- **Brawl Circuit > Look Check:** stage pictures and render cost, in `Captures/LookCheck`.
- Test Low performance, Reduced Motion and Reduced Flashes as well as the defaults.
