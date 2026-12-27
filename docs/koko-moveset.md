# Koko (fighter id `duddud`): v5 model and moveset

> **2026-12-22: every clip remade.** The owner asked for all of Koko's animations to be scrapped and made again from
> `darwin-koko-moveset-2026-12-22.md`. The clips are now `Koko_*`, posed from scratch in `tools/anim/koko_moveset.py`; the
> `Koko_V5_*` and `DudDud_*` clips described below are gone from the model. His twin beam and up tilt puff are yellow-red
> instead of blue. Effects: `EffectsView.DarwinKoko.cs`.

> **2026-12-23: new model, new move sheet.** His hands are empty now: two blasters ride on his backpack's arms and a wrench
> hangs on his belt. Every clip was made again from `koko-moveset-2026-12-23.md`, on the model in `tools/fighters/koko`.

> **2026-12-27: stances split further.** Longer metal-arm tilts, quicker hand moves, Swap Blast, and the cannon loaded by hand
> shots: `darwin-koko-moveset-2026-12-27.md`.

Status as of 2026-12-19. Uncommitted, awaiting the owner's play-test.

## Model

- `models/duddud.glb` is the owner's v5 model (monkey-fighter-v5.blend) with its 61 authored actions baked to plain
  joint channels (IK, prop spaces and constraints baked out) as `Koko_V5_*` clips. Bones carry the game names (hips,
  spine, chest, head, upperarm.l, hand.r, gun.l/r for the blasters, handslot.l/r...).
- States the v5 pack has no clip for (shield, dodges, rolls, techs, ledge getup/roll/jump, dizzy, tumble, thrown,
  captured, respawn, turn, skid...) use Koko's old clips retargeted onto the v5 rig (`DudDud_*`). Their blasters are
  pinned in the servo claws and the rest of the gear holds the idle pose (tools/rigfix/koko_pin_props.py).
- The down special clip is split in two: `Koko_V5_d_special_reload` (60 frames) and `Koko_V5_d_special_tap` (22).
  Robo-Pummel's lunge is cut from the start of its clip (`Koko_V5_super_2_lunge`). Tool: tools/rigfix/split_clip.py.
- The old model, models.json and duddud.json are backed up in handoff/koko/backup-old-model-2026-12-19/.
- The old recolour skins (Cobalt, Jade, Royal, Arctic) were painted for the old model's UVs and are dropped from the
  profile. The textures are still on disk.

## Moveset

Frame cues follow monkey-fighter-animation-spec.md (60 fps, one clip frame = one sim frame).

| Input | Move |
| --- | --- |
| Jab 1 / 2 / 3 | left punch, right cross, point-blank double blaster shot |
| Jab 2 then Attack held | rapid jab, then the dual-blast finisher (`nextHold`) |
| Dash attack | shoulder slide into a haymaker |
| Tilts | forward: blaster hammer; up: uppercut and an energy puff; down: tail sweep that trips |
| Smashes | forward: charged twin plasma beam (piercing); up: two energy pillars in a V; down: spinning sweep both sides |
| Aerials | neutral: spark-ring somersault; forward: diving punch; back: twin blast behind; up: kick and an upward spread; down: dual burst that spikes, with a recoil hop |
| Neutral special | Twin Blaster Volley: hold to keep firing; the stick walks him slowly meanwhile |
| Side special | Servo Slam: the arms strike far ahead |
| Up special | Recoil Jet-Pack: rises on twin downward blasts that hit anyone beneath |
| Down special | Ammo Swap / Overcharge: the reload overcharges his next 3 shots (1.6x size, 1.5x damage). Used within 40 frames of landing a hit, it is a quick shockwave instead |
| Grabs, pummel, throws | servo-claw grabs; forward: slingshot plus a parting shot; back: over the head; up: hoist and fire up; down: slam and a point-blank blast |
| Emotes | up: hands on hips; down: clip flip; right: gunslinger twirl; left: crossed arms |
| Super 1 | BARRAGE: a cone of shots that stagger and push back |
| Super 2 | ROBO-PUMMEL: lunging catch into the combo and its blast |
| Ultimate | ARSENAL OVERDRIVE: rises and hovers (intangible), a downward barrage, then the mega-beam. Played in the match, no cutscene |

The amplified specials (`*Amp`), `burst` and `counterHit` are kept and point at the closest v5 clips.

## Settled on 2026-12-25

- Robo-Pummel deals its damage punch by punch, the last blast the biggest.
- Arsenal Overdrive leaps to the middle of the stage before it opens fire.

## Still open

- The old Monkey Business jungle cutscene (breakers.json `duddud_jungle`) is unused; its clips are gone from the model.
