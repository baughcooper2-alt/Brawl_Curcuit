# Motion deep dive: Darwin and Koko, every clip (2026-12-21)

Status: findings and a TO DO list. Nothing in the game has been changed by this pass yet.

This document follows `docs/animation-review-2026-12-21.md` (batches A-F, committed in f421ab9). That review looked at
feel and readability. This one asks a narrower question for every clip both fighters play: **could this animal move like
this?** Darwin is a gorilla and Koko is a monkey. Both are enhanced, but their baseline movement should stay animal-like.
It also covers the engine-side causes of bad motion (root motion, timing warps, contact with the floor and ledge).

Clean-IP rule: Smash Ultimate, Rivals of Aether 2 and MultiVersus were used for principles only. No frame data, poses or
motion were copied, and no captures of those games are kept.

## How this was checked

| Check | What it does | Where |
|---|---|---|
| Clip inventory and play speed | Every clip each state or move plays, how many frames it is played over, and the speed jump at the windup/recovery seam (`FighterView.MoveSel` time warp ported to Python) | scratch `deep/timing.py` |
| Anatomy scan | Every used clip, every frame: elbow/knee bending off the hinge or backward, joint range (swing and twist) against ape limits, jitter, snaps, hip pops, mesh stretch and collapse, floor sink, floating, foot slide, self-penetration, Koko's guns and tail | scratch `deep/anatomy.py` |
| Hitbox vs limb | For each hitbox on its first active frame: is any limb inside it? | in `anatomy.py` |
| Floor contact under the game's root rule | Lowest body vertex per grounded clip with the hips handled exactly as `FighterView.cs:3101` handles them | scratch `deep/floor.py`, `deep/kfloor.py` |
| Facing and tilt | Chest yaw and tilt per clip (turns, spins, tumbles) | scratch `deep/yaw.py` |
| Blender renders | 2,060 renders: 8 side frames and 2 front frames of every used clip, at 60 fps | scratch `deep/rd`, `deep/rk` |
| In-game recordings | The Shift+F7 Frame Lab survey (36 runs per fighter) from the last pass | `D:\BrawlCircuit_Captures_2026-12-21\MotionRuns_pass3` |

The scratch scripts are not in the repo. They read the live GLBs and `models.json` only.

Scale: Darwin is 24 units tall (model scale 25.19 units per metre of model), Koko is 15.5 units tall (12.40). Every
distance below is in game units unless it says otherwise.

### Fix routes

- **VIEW**: code in `Runtime/View` (how a clip is played).
- **DATA**: `models.json` / character JSON values.
- **CLIP**: a `clip_fix` step rebuilt from the `handoff/anim-batches-2026-12-21/` originals (keys rewritten by script).
- **SIM**: frame counts or state timing in the simulation.
- **ART**: needs a new or re-made animation from the model owner. A script can't make it look right.

Severity: **S1** seen constantly or breaks the body; **S2** seen often or clearly wrong for the animal; **S3** polish.

---

## Part 1. Engine-side problems (affect many clips at once)

### 1.1 S1, VIEW: Koko's root motion uses the wrong axis

`FighterView.cs:3101` keeps the hips bone's **local y** from the clip and resets local x and z to rest:

```csharp
rootBone.localPosition = new Vector3(rootBoneRest.x, rootBone.localPosition.y, rootBoneRest.z);
```

That assumes the hips' parent is not rotated. It is true for Darwin (parent `root` has an identity rotation). Koko's
`root` node is rotated so that its local **z is world up** and its local **y is world forward**. So on Koko the game:

- **throws away all vertical hip motion.** He never lowers into a crouch, a jump squat, a landing or a lie-down. His feet
  float instead. The recorded crouch run shows it: his legs bend and his feet lift off the floor.
- **keeps forward and back hip motion.** On his old `DudDud_*` clips that is a 3.8 to 5.1 unit shove forward (see 1.2).

Measured foot height above the floor (game units), now and with the axis fixed:

| Clip | State | Now | Fixed |
|---|---|---|---|
| Koko_V5_crouch_hold | crouch | +1.2 (floats) | 0.0 |
| Koko_V5_sprint_loop | run, dash | +0.7 to +2.3 (never touches) | 0.0 to +1.2 |
| Koko_V5_crawl | crawl | +1.6 to +2.0 | 0.0 to +0.4 |
| Koko_V5_downed_face_up / face_down | lie, lieFaceDown | +1.8 / +2.3 | +0.6 / +0.5 |
| Koko_V5_pummel | pummel | +0.5 | 0.0 |
| Koko_V5_jump_start | jumpSquat | 0 to +1.4 | 0 to +0.7 |
| Koko_V5_land_hard / land_soft | landing | up to +1.6 / +0.8 | 0.0 |
| Koko_V5_d_smash, throws, tilts | attacks | up to +2.2 | 0.0 |

Fix (VIEW): keep only the component of the hips position along the parent's up axis. The pattern is already at
`FighterView.cs:3049` (`rootBone.parent.InverseTransformDirection(Vector3.up)`). Store the up axis once at load, then
project: rest + up * dot(clip - rest, up). Darwin's result is unchanged.

Coupled changes, to make in the same batch:

- With vertical motion kept, `Koko_V5_ledge_hang` and `ledge_attack` drop 7.5 units (they were authored hanging). Retune
  the ledge grip at the same time (1.3).
- `FitShared` and `Retarget` (`FighterView.cs:1913-1984`) also treat local `.y` as height. Koko's `hipsRest.y` is
  -0.008, so a shared or retargeted clip on Koko would scale hip travel by about 0. No Koko state uses that path today
  (all his clips are his own), but the Move Lab can add one. Use the same up axis there.

### 1.2 S1, CLIP: Koko's old `DudDud_*` clips have their hips axes swapped

The 34 `DudDud_*` clips Koko still uses store the hips translation as `[0, 0.306, -0.008]`; the v5 clips store
`[0, -0.008, 0.335]`. The old clips were made for a rig whose root was not rotated. In the game this is the 3.8 to 5.1
unit forward shove on: shield (all five), turn, run turn, skid, run start, dash turn, crouch down/up, spot dodge, rolls,
tech and tech rolls, parry, air dodge, idle fidget, ledge catch/getup/roll/jump/trumped, double jump, helpless fall,
respawn, captured, stuck, dizzy, heavy hit, tumble, thrown, lie down, get up.

Fix (CLIP): swap the hips y and z keys back in those clips and add a constant height offset so the standing frame stands
on the floor. With the swap and the axis fix, they still sit 0.6 to 0.9 units low (the old rig's hips were lower), so the
offset is about +0.065 model units (+0.8 game units). Check each against the floor afterwards.

### 1.3 S2, DATA: neither fighter's hands reach the ledge

The sim hangs a fighter at `ledge.y - ledgeHangY` (Darwin 23.4, Koko 15.5). Neither profile sets `ledgeShift`, the view
offset that moves a hang clip's hands onto the lip. Darwin's hands top out at 18.0 in `Ledge_Hang`, so they hang 5.4
units below the ledge surface, gripping air. Koko's hang will move once 1.1 lands.

Fix (DATA): set `ledgeShift` per profile from the hand position in the hang clip (after 1.1). Check against a ledge in
the Frame Lab.

### 1.4 S2, SIM/VIEW: clips played much faster or slower than they were made

From `timing.py`. A "speed jump" is the ratio between the play speed just before and just after the impact point.
Above about 3:1 the move pops instead of snapping.

| Fighter | Clip / state | Problem |
|---|---|---|
| Darwin | fsmash | 4.9:1 speed jump at the hit |
| Darwin | fthrow, gsFThrow, gsUThrow | 3.4 to 3.9:1 |
| Darwin | uspecialAmp | 3.2:1 |
| Darwin | pummel, bthrow, burst, breakerThrow | windup played 2.3x to 2.7x fast |
| Darwin | dspecial, dspecialLeft | recovery at x0.00 (a 300-frame hold, then a 100:1 jump) |
| Darwin | jumpSquat, turn, runTurn, skid | played 2.7x, 4.2x, 3.2x, 4.5x fast (fixed state lengths of 2, 4, 6, 6 frames) |
| Koko | dspecial | windup x2.6, recovery x0.33, 7.7:1 jump |
| Koko | breaker | 8.9:1 jump |
| Koko | burst | windup x5.5 |
| Koko | nspecialAmp, uspecialAmp | windup x2.4, x2.7 |
| Koko | rapidJab, super2 | recovery x0.21, x0.16 (crawls) |
| Koko | jumpSquat, turn, runTurn, skid, initialDash | 3.4x, 3.0x, 3.3x, 3.3x, 3.1x fast |

The fast state clips (turn, skid, jump squat) are fine in principle: Smash and MultiVersus play those states in a handful
of frames too. The problem is that the clips were made long, so 3 to 4 times speed turns their key poses into a blur.
Fix: CLIP trims of the dead frames at each end (so the key pose lands inside the state's frames), not longer states.
The attack seams need the impact fraction in `models.json` moved to where the clip's own contact frame is (DATA).

### 1.5 S3, VIEW: unverified (since confirmed and fixed in batch 3)

- **Turn clips may double-spin on Darwin.** Darwin's Turn, RunTurn and DashTurn clips rotate the chest from 0° to about
  180°. Neither profile sets `turnInClip` or `runTurnInClip`, so the view also swings the body round by 180°. Each clip
  could add its own half-turn on top. The in-game run-turn frames (40 to 51) don't show it clearly. Check in a slowed
  Frame Lab run before changing anything.

---

## Part 2. Darwin (gorilla): clip by clip

Gorilla baseline, from the sources at the end:

- Gorillas move on their knuckles. Upright walking is rare and short. The chest sits forward of the legs and the arms are
  longer than the legs (intermembral index about 116).
- Standing bipedally they keep the hips and knees bent and the trunk leaned forward. The lumbar spine is short and stiff,
  so the bend comes from the hips, not the lower back.
- Gorilla wrists stay fairly neutral when knuckle-walking (chimpanzees bend theirs back more).
- The body is heavy (Darwin is 128). Big moves should load the legs and plant the feet. Acrobatics (handsprings,
  somersaults, backflips) read wrong for a heavy gorilla.

### 2.1 Posture: S1, ART

| Clip | State | What is wrong | Fix |
|---|---|---|---|
| Darwin_V3_State_Idle, IdleFidget | idle | Fully upright: vertical spine, straight knees, arms hanging at the sides. Reads as a man in a gorilla suit. | ART: a hunched idle with bent hips and knees, chest forward, knuckles near or on the floor. Interim CLIP option: add a forward hip bend, knee bend and arm reach as a pose layer. |
| Darwin_V3_Walk, Darwin_V3_Jog | walkSlow, walk | Upright two-legged walk. A gorilla knuckle-walks. | ART: a slow four-limb knuckle walk. The run (KnuckleRun) is already four-limbed and good. |
| Jump, Fall, Hit_Light, Dizzy, Land, JumpStart, Shield clips | various | All built on the upright idle, so the whole kit stands straight between moves. | Follows from the idle. Re-key the base poses once the idle changes. |

### 2.2 Movement a gorilla would not make: S2, ART

| Clip | State | What is wrong | Fix |
|---|---|---|---|
| Darwin_V3_Tilt_U | utilt | A full handstand cartwheel: upside down at frames 13 to 25. In the game, the fist is held still from frame 18 to 30, then he flips. | ART: an overhead swat or a two-arm clap above the head, feet planted. |
| Darwin_V3_Throw_Back | bthrow, gsBThrow | A backflip with the victim: upside down at frames 22 to 37, confirmed in the recording. | ART: a heave over the shoulder or a turn-and-hurl, feet planted. |
| Darwin_V3_Recovery_FaceUp, Recovery_Trip | getupAttack, getupAttackTrip | A backward somersault from the floor. | ART: a ground sweep, or a push-up swipe on the knuckles. |
| Dodge_ForwardRoll, Dodge_BackwardRoll, TechRoll_Forward/Backward | roll, rollBack, techRoll, techRollBack | Head-over-heels somersaults. They are common in the genre, but heavy for a gorilla. | S3. Optional ART: a four-limb bound or tumble with hand plants. |
| Darwin_V3_Jab_3 | jab3 | Arms held straight out to both sides (a T-pose) from frame 12 to 24. | ART or CLIP: a hook or a shove with both palms. |
| Darwin_V3_Air_N | nair, nairPlain | Barely moves in 35 frames. In the game it is a crouched body inside the dome effect, with no strike. | ART: a spinning arm swing or both arms flung out. |
| Darwin_V3_Air_D, Air_B, Air_U | dair, bair, uair | Small arm motions on a standing body with straight legs. bair turns to face the camera. | ART: a two-fist hammer down, a back kick or back fist, a clap overhead. |
| Old `Darwin_*` clips (CounterHit, NSpecial, SSpecial, DSpecial, USpecial, Breaker set) | counterHit, the Amp specials, burst, breaker parts | From the pre-v3 kit: upright, standing on tiptoe. Grounded ones float 1.1 to 1.6 units. Hands pass deep into the chest (up to 3x the hand's radius). | ART: replace with v3-style clips. Interim CLIP: lower them to the floor. |

### 2.3 Joints: S2, CLIP where marked

From the anatomy scan. **Hinge-backward** means the elbow or knee bends the wrong way. Elbows can go a little past
straight, but not 100° or more.

| Clip | State | Measured | Notes |
|---|---|---|---|
| ShieldBreak | shieldBreak | left elbow 160° backward at frame 18 | CLIP: clamp |
| TechRoll_Forward/Backward | techRoll, techRollBack | elbow 158 to 161° backward | inside the somersault |
| Ledge_Climb | ledgeGetup | left knee 149° backward at frames 20 to 24 | CLIP |
| LedgeRoll, Ledge_Attack, LedgePushedOff | ledge states | elbow 144 to 149° backward | CLIP |
| DashTurn | dashTurn | right elbow 140° backward; hand into chest | CLIP |
| Air_B | bair | right elbow 140° backward, frames 13 to 23 | ART (2.2) |
| Thrown_Up, Throw_Down, Throw_Back | thrownUp, dthrow, bthrow | elbow 123 to 145° backward | CLIP |
| RunTurn, Turn | runTurn, turn | knee 113° / 75° backward | CLIP |
| Special_Up_RockVolley | uspecial | left elbow 117° backward | CLIP |
| Tilt_U, Smash_D, BananaPickup | utilt, dsmash, hatPickup | 98°, 66°, 57° backward | CLIP for dsmash and hatPickup |

**Twist** readings of 175 to 180° (forearm or thigh turned half a turn about its length) come up in about 25 clips:
ledge states, rolls, throws, turns, getups. Some are real (Ledge_Hang shows a twisted forearm at every frame). A swing
and twist split can also wrap at 180°, so read these as "check by eye". The ledge set and the throws come first.

**Hands through the body**: CounterHit, the Amp specials and the Breaker set (up to 3x the hand radius, into the chest).
Also LieDown (1.9x), Throw_Forward (1.9x), Emote_Right (1.7x), the gauntlet equips (1.7x, hand through the other
forearm), InitialDash (1.6x, hand into thigh).

### 2.4 Floor contact: S2, CLIP

Lowest body point against the floor in grounded clips (Darwin's root rule is correct, so this is what the game shows):

| Clip | State | Measured |
|---|---|---|
| Darwin_LieDown | lieDown | sinks 3.4 into the floor (frames 14 to 26), hips jump 1.2 in one frame at 13 |
| Recovery_FaceDown | getupAttackDown | sinks 2.2 |
| BananaPickup | hatPickup | sinks 2.1 (the hand going under the floor) |
| Crawl_Prone | crawl | sinks 1.5 to 1.8 the whole time |
| GetUp_FaceDown, GetUp_Trip | getUpDown, getUpTrip | sinks 1.7, 1.4 |
| Special_Up_RockVolley | uspecial | sinks 1.6 (the ground slam) |
| Lying_FaceDown | lieFaceDown | sinks 1.5 the whole time |
| State_Skid | skid | sinks 1.5 |
| Smash_F, DashTurn | fsmash, dashTurn | sinks 1.1 |
| Grab clips, Throw_Forward, Turn, RunTurn, KnuckleRun | grab, pivotGrab, dashGrab, fthrow, turn, runTurn, run | sinks 0.6 to 0.9 (knuckles and toes) |
| CounterHit, the Amp specials | counterHit, n/s/dspecialAmp, burst | floats 1.1 to 1.6 |
| Lying_FaceUp | lie | floats 0.7, legs held up in the air |

A knuckle pressing 0.3 into the floor is fine. Anything past about 0.6 shows.

### 2.5 Hitboxes no limb is in: S2, DATA or CLIP

On the hitbox's first active frame (side view), no limb is inside these. Darwin's root rule drops forward hip travel
(up to 2.3 on dashAttack and 9 on the ledge moves), so some gaps may be partly that.

| Move | Hitbox | Gap | Nearest limb |
|---|---|---|---|
| dashGrab | 0 and 1 | 3.5 to 4.1 | head |
| dashAttack | 2 (frame 13) | 3.0 | right hand |
| usmash | 1 (frame 17) | 2.7 | right hand |
| grab, pivotGrab | 0 (frame 7) | 2.4 to 2.6 | head |
| fair | 0 (frame 11) | 2.2 | head |
| jab3, grab | 0 / 1 | 0.7 | hand |

Held for a re-check: getupAttack and getupAttackTrip (gaps of 6.0 and 6.3, depend on the somersault clips in 2.2).
Not a defect: breaker hitbox 0 (it is the portal, not a limb).

---

## Part 3. Koko (monkey): clip by clip

Monkey baseline: light and quick. Mostly four-limbed on the ground. Upright for short spells with bent hips and knees.
The tail is a balance limb: it counter-swings in jumps and turns and curls up when he lands or stops. Koko has a
backpack with servo arms and two guns, so the gear must stay attached and the arms must not pass through it.

### 3.1 From the numbers (before the renders)

| Clip | State | Measured | Fix |
|---|---|---|---|
| Koko_V5_sprint_loop | run, dash | right upper arm twisted 177° all cycle; snaps up to 109°/frame²; hand into thigh, forearm into spine | ART or CLIP |
| Koko_V5_sprint | initialDash | left upper arm twisted 177°; right elbow 38° backward | CLIP |
| DudDud_Roll, RollBack, TechRoll(s), AirDodge, LedgeRoll | roll states | chest turns through ±180° of yaw with at most 20 to 34° of tilt: an upright spin on the spot, not a tumble | ART (check against the renders) |
| DudDud_RunTurn, Skid, RunStart, DashTurn | turn states | upper arm twisted 178 to 180° | CLIP |
| DudDud_LieDown | lieDown | upper arm twisted 162°, right knee 40° backward, hand 3x into hips | ART |
| DudDud_Ledge* and Koko_V5_ledge_hang | ledge states | tail.08 bent 80° (limit 55); forearm or hand through the head (1.7x to 3.8x) | CLIP |
| Koko_V5_d_tilt | dtilt | tail.01 bent 162° and twisted 173° | CLIP |
| Koko_V5_ledge_attack | ledgeAttack | tail.06 bent 126°, twisted 172° | CLIP |
| Koko_V5_d_smash | dsmash | right thigh twisted 179° | CLIP |
| Koko_V5_f_air | fair | right upper arm twisted 158° | CLIP |
| Koko_V5_d_special_reload | dspecial | upper arm twisted 180°; hand into head | CLIP |
| Koko_V5_emote_down / emote_left | taunts | upper arm twisted 180° for 80 frames | CLIP |
| Koko_V5_super_2_robo_pummel_combo | super2Combo | left thigh twisted 178° | CLIP |
| Koko_V5_jab_1 | jab1 | forearm through the spine | CLIP |
| DudDud_Dizzy | dizzy | right elbow 55° backward | CLIP |

### 3.2 Hitboxes no limb is in: S2

| Move | Hitbox | Gap | Nearest |
|---|---|---|---|
| jab1, jab2 | 0 | 5.1 to 5.5 | hand (the strongest rows: the fist never reaches the box) |
| usmash | 2 | 5.6 | right muzzle |
| uair | 0 | 2.7 | tail.07 |
| sspecial | 0 | 2.5 | left muzzle |
| jab3, fair, utilt, grab, dtilt, fsmash, ftilt | 0 | 0.7 to 1.8 | muzzle or hand |

Koko's guns are props: many of his boxes are placed for the gun barrel. The jab rows are fist moves, so the gap is real.
The in-game recordings agree: ftilt and utilt show almost no body motion at the hit.

### 3.3 From the renders

Koko's acrobatics (the nair and uair flips, the ledge attack) suit a monkey and stay. What doesn't:

| Clip | State | What is wrong | Fix |
|---|---|---|---|
| DudDud_Roll, RollBack, TechRoll, TechRollBack, AirDodge | rolls, air dodge | Confirmed: he stands upright and spins on the spot (his back to the camera at frame 17). Nothing tumbles. | ART: a forward tumble or a low four-limb scamper; for the air dodge, a tuck. |
| DudDud_Tumble, DudDud_Thrown | tumble, thrown | A still sitting pose for the whole clip. A launched monkey should flail or spin. | ART, or VIEW: spin the body on the launch angle. |
| DudDud_DJump | djump | Almost no motion in 24 frames (the view adds a tuck since batch C). | ART: a tuck or a flip with the tail swinging round. |
| DudDud_Dizzy, Respawn, Parry, Turn, CrouchDown | those states | Nearly still. Dizzy should sway; parry should flinch back. | ART for dizzy and parry. |
| DudDud_RunTurn | runTurn | Legs splay wide apart (front view); servo arms droop into the legs. | ART |
| Koko_V5_u_smash, u_tilt | usmash, utilt | Barely move. The recording shows no upward strike at the hit. The usmash box sits 5.6 units from any limb. | ART or CLIP: raise the guns or arms through the box. |
| Koko_V5_f_smash, f_tilt, jab_1/2/3, n_special, super_1 | ground attacks | A gun or a palm pushed forward on an upright body. No step, no lean, no load. ftilt turns his back to the camera. | ART: step in and lean with the shot; small recoil back. |
| Koko_V5_b_air, d_air | bair, dair | Small arm motions, legs unchanged. | ART |
| Koko_V5_u_special_recoil_jetpack | uspecial, uspecialAmp, burst | Standing still while the jetpack fires. | ART: legs tucked, body tipped with the thrust. |
| Koko_V5_sprint_loop, sprint | run, dash, initialDash | Upright two-legged sprint. Fine for his design, but the arm twist (3.1) and the float (1.1) are real. | Optional ART: a four-limb gallop for the run. |

---

## Part 4. TO DO, in order

Script work first (no new art needed), then the list for the model owner.

**Batch 1: root motion and contact (VIEW, CLIP, DATA)**

1. Done. VIEW: hips root rule along the parent's up axis (1.1). Same in `FitShared` and `Retarget`.
2. Done. CLIP: swap the hips axes back in the `DudDud_*` clips and set their height (1.2).
3. Done. DATA: `ledgeShift` for both fighters so the hands grip the lip (1.3).
4. CLIP: lift or lower the floor-contact rows in 2.4 and the Koko rows left after step 2 (see "Left from batch 1").
5. Re-run the hitbox-vs-limb check under the new rule.

**Batch 1 results (done 2026-12-21, not committed, awaiting play-test)**

- `FighterView.cs`: the hips keep only their motion along the parent's up axis (`UpAxis`, snapped to the nearest axis:
  y on Darwin, z on Koko). The across motion now comes off the hips' parent node, not the hips, so every bone that hangs
  off the rig root goes back with the body. That matters for Koko: his blasters and ammo clips are root-level bones,
  and his v5 sprint, dash attack, ledge hang and throws carry up to 1.7 units of forward hip motion. A clip that doesn't
  key the parent finds it at rest each frame. A clip change's blend takes the parent from the old pose with its shift
  put back, so the fade doesn't take the across motion off twice. The hitbox-to-limb pose sampler uses the same rule.
  `FitShared` and `Retarget` rescale the hips' height along the same axis.
- `clip_fix.py` has two new steps. `translate` rewrites a translation channel (axis swap, start/end height ramp,
  `flatten`, `rest`). `climb` re-makes a ledge climb's root keys against the sim's rise (below).
- Koko (`koko_v5_cleanup.json`, `translate`):
  - the 38 grounded and air `DudDud_*` clips get the hips' y and z swapped, plus a height ramp that stands each end
    on the floor;
  - the 5 old ledge clips and `Koko_V5_ledge_hang` / `ledge_attack` keep the hips at the height the game showed
    before, so the ledge spots don't move.
- Koko's blasters, new finding (S1, CLIP): in all 43 `DudDud_*` clips the blasters floated 5 to 7 units off the servo
  claws, in front of him at hip height, visible in every roll, shield, spot dodge and ledge getup. Batch B turned the
  arms after `koko_pin_props.py` had pinned the blasters. Fixed by running the pin again after `clip_fix`. The pin now
  samples on the clip's densest key times; the gap is 0.0 to 1.0 unit.
- Darwin's ledge climb and ledge roll, new finding (S1, CLIP): both clips lifted the root node 19 units and carried
  the body 8 units forward, as if he stayed at the hang spot. The sim lifts him too, so he climbed about twice as high
  and stood a full body height above the stage for about 20 frames. `climb` stretches the authored path to the sim's
  whole move (23.4 up, 7.8 + 7.72 + 0.35/frame across) and takes off the sim's own progress. He now pulls up, crouches
  at the edge and stands on the stage. During the climb the hurtbox runs ahead of the body, which is harmless while
  he's intangible (frames 1 to 30 of 33).
- `ledgeShift`: Darwin [3.8, 3.5], Koko [4.4, 6.5] (game units, toward the ledge and up). Measured from the hang
  clips' wrists against the sim's hang offsets, then set 0.5 to 0.8 lower and 0.3 further in, so the palm, not
  the wrist, sits on the lip.
- Checked in the editor with Frame Lab recordings, now on `D:\BrawlCircuit_Captures_2026-12-21\MotionRuns_batch1`:
  - Koko full survey before and after the gun pin;
  - Darwin full survey after the view change: no visible change on the eight runs compared side by side (run-turn,
    dash dance, roll, fsmash, dash attack, utilt, crouch, walk);
  - Darwin's six runs after each climb change.

  Koko's crouch now lowers onto the floor, and his shield, rolls and spot dodge sit over his shadow and hurtbox. Both
  hang poses grip the lip.
- `tools/anim/audit.py` on both live GLBs gives the same failures as the committed ones. Darwin still has 1 flip over
  120°, Koko 0. Koko's handoff gaps over the limit went from 26 to 25 (median 26°).
- Not yet seen on screen: Darwin's ledge roll (rebuilt by `climb`, checked by numbers only; it vaults to about 10 units
  above the stage around sim frame 28) and both fighters' ledge attack and ledge jump. The Frame Lab recorder has no
  run for these. Check them in the play-test.
- Rebuild order for the live GLBs:
  1. `clip_fix.py <handoff glb> <out> plans/<fighter>_cleanup.json`.
  2. Koko only: `koko_pin_props.py <out> <out2> Koko_V5_idle DudDud_`.

  Both steps are byte-exact repeatable from `handoff/anim-batches-2026-12-21/`.

**Left from batch 1**

- Koko mid-clip dips under the floor after the fix (game units): `DudDud_DashTurn` -1.7, `Koko_V5_sprint` (initial dash)
  -1.7, `DudDud_LieDown` -1.4, `Koko_V5_dash_attack` -1.1, `DudDud_GetUp` -0.6, `Koko_V5_d_smash` -0.6.
- Darwin's rows in 2.4 are unchanged.
- Darwin's root node also moves straight up and down in rolls (-2.4 to +4.9), tech rolls (about ±3), dash attack
  (+3.4), fsmash (+3.2) and utilt (+16.6, the cartwheel). That is rise and fall, which the rule keeps. It needs a look
  only where it sinks: the rolls' -2.4.

**Batch 2: joints (CLIP)**

6. ~~Clamp backward elbows and knees (2.3, 3.1) to a few degrees past straight.~~ Done another way, see below.
7. ~~Check each 175 to 180° twist by eye. Unwrap the real ones.~~ Done (Darwin), see below.
8. ~~Koko's tail.~~ Checked, no change, see below.
9. Push hands and forearms out of the body where they pass in (2.3, 3.1). Still to do, see below.

**Batch 2 results (done 2026-12-21, not committed, awaiting play-test)**

- What the flags were. 54 of Darwin's 59 backward elbows and knees came with a half-turn roll of the upper arm or thigh
  in the same frames. A roll of the upper bone about its own length turns the elbow's crease to the wrong side, so the
  forearm then folds against the skin of the elbow's point and the skin twists like a sweet wrapper. The learnt hinge
  axes match Darwin's rest pose and idle (knees within 2°, elbows within 26°), so the flags are real folds relative to
  the skin. They are not a measuring error.
- The fix is not a clamp. A clamp would move the hands and feet, and with them the hitboxes. The new `unroll` step in
  `tools/rigfix/clip_fix.py` moves the roll from the upper bone onto the lower one, key by key: upper = upper·T⁻¹,
  lower = T·lower, with T a turn about the upper bone's length. The lower bone's world pose is unchanged. The step
  asserts this, so hands, feet and every hitbox past the elbow or knee stay exactly where they were. T is solved per key
  (a smoothed path over a 5° grid). The solve keeps a bent elbow or knee folding toward its crease (the fold side in
  the idle clip) and both bones' twist under ape limits (upper arm 110°, forearm 95°, thigh 60°, shin 35°). The first
  and last keys stay as they were so the clips around still meet. Plain loops are skipped, because the game can leave
  them at any key. The ledge clips have the arms' hang-side ends free, so catch, hang, climb, roll, jump and attack
  meet each other.
- Darwin plan: `"unroll"` with `hinge_clip` Darwin_V3_State_Idle, the loops in `skip` and the ledge set in
  `free_ends`. 154 limb chains in 80-odd clips changed.
- Result (anatomy re-scan of Darwin's used clips): backward bends 59 → 23. Every elbow is fixed except three in the turn
  clips, where the held ends limit it. Twist flags went 136 → 111 and sideways bends 111 → 83.
- Renders before and after (zoomed, no heat):
  - back throw: the shins were pinched to a point at the ankle and are now round;
  - trip getup, ledge attack and dash turn: the twisted creases at the shoulder and elbow are gone;
  - shield break, tech roll and ledge hang: the same or a little cleaner.
- `tools/anim/audit.py` on the new Darwin gives the same failures as before batch 2, with the same summary (1 flip;
  27 handoffs over 30°, median 10°). Holding the clip ends was needed for that: without it five new gaps of 31 to 72°
  opened (idle to shield, idle to turn, ledge getup, lie to getup).
- Frame Lab full survey of Darwin (38 runs, recordings in `D:\BrawlCircuit_Captures_2026-12-21\MotionRuns_batch2`):
  the back throw, down throw, roll, run-turn and ledge getup frames hold the same poses and positions as before, with
  no pops. `move:dspecial` runs out of recorder time, as it did before the change.
- Koko: tried and taken back out. His forearms never twist in his clips, and the unrolled arms (sprint, run turn, jog,
  taunts, dizzy, rolls) looked no different in renders. His live GLB is unchanged by batch 2. His 6 backward elbows
  (38 to 55°: dizzy, rolls, initial dash) and the lie-down knees stay listed.
- Koko's tail: the dtilt flag (tail.01 162°) is the tail sweep passing in front of him, and the ledge attack flag
  (tail.06 126°) is the tail whip. Both read as the attack in renders. tail.08 at 80° in the ledge set is a tight tip
  curl. The 55° per-joint limit is too strict for a monkey's tail, so there is no change.
- Rebuild: `python -I tools/rigfix/clip_fix.py handoff/anim-batches-2026-12-21/darwin.glb <out>
  tools/rigfix/plans/darwin_v3_cleanup.json` gives the live darwin.glb byte for byte. Koko's two-step rebuild is
  unchanged.

**Left from batch 2**

- Knees 75 to 120° backward in Darwin's turns (Turn, RunTurn, DashTurn) and rolls (rolls, tech rolls, tumble, ledge
  roll). These clips turn the hips half round while the feet stay put, so the thighs twist half a turn. No roll of the
  thigh fixes that without breaking the shin. They need re-keyed legs that pivot with the hips (ART, or a pose step with
  foot IK).
- Hands and forearms in the body (step 9), confirmed in renders: in Darwin's counter (`Darwin_CounterHit`) and neutral
  Amp special (`Darwin_NSpecial`), the left forearm passes through his jaw and face. In the Breaker finish, the right
  hand sits inside his chin. Moving these arms moves the hand and its hitbox, so the fix needs a pose step that keeps
  hitboxes where they are, then a hitbox re-check. The doc's ART list already asks for v3-style replacements of these
  old `Darwin_*` clips. That is the better fix if the model owner can make them.

**Batch 3: timing (CLIP, DATA)**

10. ~~Trim the dead frames from the fast state clips (turn, run turn, skid, jump squat, initial dash) so their key pose
    lands inside the state's frames (1.4).~~ Done, see below.
11. ~~Move the impact fractions to the clips' own contact frames for the moves with jumps over 3:1 (1.4).~~ Done, see
    below.

**Batch 3 results**

- Re-measured first. Skid already plays at its own length and carries on into the stand (the view's turn/skid carry),
  and Darwin's jump squat already reaches its lowest point (clip frame 5 of 13) at the end of the squat. Darwin's
  other state clips have motion all the way through, with no dead frames to trim.
- Darwin's turn clips double-spun (1.5, answering step 12). Turn, RunTurn and DashTurn swing his hips round 180°
  (Turn 0 to 180°, RunTurn -2 to 184°, DashTurn 12 to 192°), while the view also swings the whole body round. A new
  `clip_fix` step, `yaw`, turns each rotation key of the hips back about the up axis by however far they face away from
  idle's first frame. The hips now face forward through all three clips (within 1°). The chest keeps its own small lead
  and lag (about ±20°), and the view does the turn itself on the game's clock.
  - The source clips swing the hips round but leave the thighs and upper arms facing the old way, while the feet and
    hands step round with the body. That is the "knees backward in turns" item from batch 2. Turning only the hips back
    would have moved that half-turn into the legs. So `yaw` also has `keep` (the thighs and upper arms keep their world
    pose) and `follow` (the feet and hands turn back with the body). It runs before `match`, and new `match` entries ease
    the limbs onto the next clip's first pose by the end (idle for Turn, the knuckle run for RunTurn and DashTurn).
    Renders show natural limbs mid-turn, with no twisting.
  - Audit: Darwin's handoffs over 30° went from 27 to 24. turn>idle, runTurn>run and dashTurn>run now pass (all were
    177-180° before). runTurn>skid went from 180° to 63°. The other FAIL lines are the same as before. In game, his run turn and dash dance now
  swing round once, through the camera side. Letting the clips turn the body (`turnInClip` / `runTurnInClip`) was
  tried and dropped. On FLOW's 4-frame turn and 6-frame run turn the clip has turned only a little by the time an
  action can cut it. Its body would then be facing mostly backward, and the fade would have to cover about 160° in a
  few frames, sometimes the wrong way round.
- Koko's run turn was still for 14 of its 20 frames, then swung its arms in the last 4. Over FLOW's 6-frame run turn
  that swing landed in about one frame (up to 140° per game frame). A new `clip_fix` step, `retime`, squeezes the still
  lead-in (frames 0-13 into 0-3) and stretches the end swing (frames 16-20 into 4-10). The clip is now 10 frames long,
  and the fastest bone moves about 45° per game frame.
- Koko's jump squat reached its lowest point at clip frame 9-10 of 16, after the 0.42 mark where the squat ends and
  takeoff begins, so he was still crouching as he left the ground. `retime` maps frame 10 to frame 4 of a 10-frame
  clip. The lowest point now lands at the end of the squat, and takeoff is the extension.
- Koko's initial dash plays his whole 34-frame sprint start (3.1x). It matches the run loop only on its last frame, so
  there is no clean cut. It is left as is.
- Impact fractions (`models.json`), set from where the hand actually is in each clip:
  - Darwin forward throw (`fthrow`, `gsFThrow`) 0.5 to 0.4: the release now lands as the hand finishes its fling
    (clip frames 12-13), not 4 frames after it.
  - Darwin back throw (`bthrow`, `gsBThrow`) 0.48 to 0.35: the opponent passes over his head as his hands do, and the
    release lands with his hands behind him (clip frame 21). Before, his hands were already low behind him while the
    opponent was still overhead. Windup was 2.3x fast and is now 1.6x.
  - Darwin up throw (`uthrow`, `gsUThrow`) 0.52 to 0.44: the release lands at the top of his hands' lift (clip frame
    16-17).
  - Koko jetpack (`uspecial`, `uspecialAmp`, `burst`) 0.229 to 0.104: the clip's push-off (frame 5, the hips rising)
    now lands on the launch frame. Before, the push-off showed 6 frames before the plain up special's launch, and the
    burst's windup played at 5.5x.
  - Koko rapid jab: the loop is the first 12 frames of a 50-frame move (`animThen` to the finisher at frame 12), but
    the clip's follow-through was spread over all 50, so the loop only ever showed its first third. The second jab
    never appeared. The view now ends a clip at its `animThen` frame (FighterView `MoveSel`), so the loop plays the
    whole jab pair.
  - Koko super 2 (`super2`, the lunge grab): `swing.hold` 8 keeps the reach pose for 8 frames after the grab window.
    Before, the last 3 clip frames were spread over 19 game frames. The clip has no recovery of its own (an ART job).
- Left as they are, and why:
  - Darwin fsmash: its 4.9:1 is between two holds inside the clip (the charge and the punch held out), so it doesn't
    show.
  - Darwin pummel: the jab is already on its frame. It plays fast (4 game frames) because the pummel is short.
  - Darwin dspecial (both sides): a 300-frame build that hands over to the equip clip. The scan's 100:1 is not real.
  - Darwin breakerThrow, uspecialAmp; Koko dspecial, breaker, nspecialAmp: there is no single contact to set them by.
    They need checking by eye in the play-test.
  - `timing.py` doesn't model `animThen` or `swing.hold`, so it still flags rapid jab and super 2.
- Checks: Koko's audit FAIL list is unchanged (Darwin's is above). Koko's rebuild matched the old live file byte for
  byte before his plan changed. The Frame Lab six runs were recorded for both fighters, plus both full surveys (Koko 36
  ok, Darwin 35 ok with dspecial timing out as before). In game, Darwin's run turn and dash dance swing round once, and
  the new back throw keeps him arching back while the opponent passes overhead. Recordings are in
  `D:\BrawlCircuit_Captures_2026-12-21\MotionRuns_batch3`. No recorded run covers a standing turn, rapid jab, super 2,
  the Amp jetpack or the burst, so check those by hand.
- The `animThen` view change applies to every fighter. Only Koko's rapid jab is affected; Darwin's dspecial hands
  over at its first active frame, so nothing changes there.
- Rebuild: Darwin, `clip_fix` with `darwin_v3_cleanup.json` (it now has `yaw`). Koko, `clip_fix` with
  `koko_v5_cleanup.json` (it now has `retime`), then `koko_pin_props.py`. Both reproduce the live files.

**Batch 4: verify**

12. ~~Turn double-spin check on Darwin (1.5).~~ Found and fixed in batch 3.
13. ~~Calibrate the mesh-stretch check against idle and heat-render the top rows.~~ Done in batch 4.
14. ~~Frame Lab survey for both fighters~~ (done), then the owner play-tests.

**Batch 4 results (done 2026-12-21, not committed, awaiting play-test)**

- Stretch, calibrated: an edge now counts only where it is half again as long as the longest that edge ever gets in
  the fighter's own idle, walk, jog, run, crouch, shield, jump and fall clips, and longer by over 1.5% of body height.
  The scripts are `stretch.py` and `heat.py`, copied to `handoff/anim-batches-2026-12-21/tools/`.
  - Darwin: 39 of 110 clips flag 10 or more edges (before calibration, nearly all of them did). Koko: 9 of 96, none
    over 11 edges (tail and upper arms), so Koko has no stretch defect.
  - Darwin's top rows are the tucked clips: forward and back roll, tech rolls, ledge roll (240-280 edges), tumble and
    utilt (about 100). Heat plots put the stretched vertices in thin streaks at the ankle and knee creases, not mid-limb,
    and the knees bend no further than in the knuckle run (93-125° against 129°). So these are skin folds in a tight
    tuck, not a skin-weight fault. The renders do show the tucked legs merging into the belly in the rolls. A cleaner
    tuck needs corrective shapes or better crease weights in the model (ART), not a looser roll: a tight tuck is right
    for an ape.
  - The check confirms batch 3: Turn went from 225 stretched edges to 0, RunTurn from 278 to 73, DashTurn from 228 to 41.
- Hitbox vs limb, re-run with the game's root rule (the hips' travel off the up axis is taken off the whole body, as
  `FighterView.RootRule` does). The earlier tables in 2.5 and 3.2 used the clips' raw hip travel. With the rule:

  | Fighter | Move | Hitbox | Gap before | Gap now | Nearest |
  |---|---|---|---|---|---|
  | Darwin | dashGrab | 0, 1 | 3.5, 4.1 | 4.3, 4.6 | hands |
  | Darwin | grab, pivotGrab | 0 | 2.6, 2.4 | 3.8, 3.6 | right hand |
  | Darwin | grab, pivotGrab | 1 | 0.7, 0.5 | 1.7, 1.5 | right hand |
  | Darwin | dashAttack | 2 | 3.0 | 3.6 | left foot |
  | Darwin | usmash, fair | 1, 0 | 2.7, 2.2 | 2.8, 2.2 | hand, head |
  | Darwin | getupAttack, getupAttackTrip | 0 | 6.3, 6.1 | 4.7, 4.2 | leg, head |
  | Koko | jab1, jab2 | 0 | 5.5, 5.1 | 5.7, 5.7 | fists |
  | Koko | usmash | 2 | 5.6 | 5.6 | right gun |
  | Koko | sspecial | 0 | 2.5 | 3.6 | left gun |
  | Koko | counterHit, dashAttack, dashGrab | 0 | 0.3, 0.0, -0.3 | 1.5, 0.8, 0.9 | head, claw |

  Darwin's grabs lunge the hips forward about 1.9 units and come back by the end. The root rule cancelled that lunge, so
  in the game the hand never got near the grab box. The owner chose to keep the lunge:
  - New profile option `keepLunge` (models.json, read in `ModelLibrary.cs`): rig move keys whose clips keep the hips'
    forward travel. `FighterView.RootRule` now takes the move key and, for those moves, leaves the forward part of the
    across motion on the hips; travel backward still comes off, so the dash grab no longer steps back first.
  - Darwin's list: grab (also played by pivotGrab), dashGrab, pivotGrab, dashAttack.
  - Gaps now: grab and pivotGrab hand box (1) 1.7 and 1.5 down to 0.7 and 0.5; outer box (0) 3.8 and 3.6 down to 2.6
    and 2.4; dashGrab 4.3 and 4.6 down to 3.5 and 4.1; dashAttack hit 2 from 3.6 to 3.0.
  - The outer grab boxes and dashGrab still sit 2.4-4.1 units ahead of the body at their first frame: that is the box
    placement (the grab's reach), not the animation. Shortening it is a balance change, left to the owner.
  - In game (Darwin's survey, `darwin_survey_lunge`), the grab and dash attack reach visibly further toward the dummy,
    with no pop into the hold or back to idle.
- Recordings: Koko's six runs again after the run-turn change (`koko_six_b4`, no regressions). Both surveys are in
  `D:\BrawlCircuit_Captures_2026-12-21\MotionRuns_batch3`.
- Still open from earlier batches: batch 1 step 4 (the floor-contact rows) and batch 2's hands passing through the
  body on the old `Darwin_*` clips. Neither was done in batch 4.

**Batch 5: new clips made in code, floor contact, joints (in progress 2026-12-22, not committed, awaiting play-test)**

The owner asked for the ART rows to be made rather than waited for. The Move Lab's Bake writes only runtime `custom::`
clips (to `data/custom_anims`, which can't ship), so the new clips are authored in Python, inside the same byte-exact
rebuild as every other fix. No outside motion data was used: the key poses are written by hand from how gorillas and
monkeys move.

- New `tools/rigfix/author.py` and `clip_fix.py` step `author` (runs first). A clip is a list of keys: a base pose
  (`"from": [clip, frame]`), the hips' offset, body bends (hips, spine, chest, head as pitch, yaw, roll) and where each
  hand and foot goes, in game units in the fighter's frame. Between keys:
  - each hand travels on an arc about its shoulder (direction and reach eased apart), not a straight line through the
    chest; a limb a key leaves out follows the base clip, eased in and out;
  - each arm and leg is solved on its own hinge (the learned elbow and knee axes in the plan's `hinges`), with no roll
    about its length beyond the base pose's own, and a soft reach limit so the elbow never snaps straight;
  - an automatic keep-out pushes each hand and forearm out of the head, chest, hips and legs (capsules fitted to the
    mesh), never deeper than the base pose already has them, smoothed over the frames so the hand eases round.
- Authored clips are 1:1 in game frames, so a move's impact in `models.json` is its first active frame over its total.
- `clip_fix.py` step `ground` (floor contact): lifts the hips where the body sinks under the floor, eased over the keys
  around. It is used on Koko's four floor rolls (lowest point -5.7 before, -0.3 after). The 2.4 rows for Darwin were
  fixed by the re-authored clips and `rehinge_joint` (body under the floor 22 to 12, table below), not all of them.
- `clip_fix.py` step `rehinge`: puts sideways elbows and knees back on their hinges in place (every joint stays put and
  every hand and foot faces the same way; only the bones' roll changes). Step `rehinge_joint` fixes the backward ones by
  moving the joint: the hip and ankle stay put and the knee comes round to the front (mirrored across the hip-ankle line,
  on the rest pose's hinge plane, with the shin untwisted on the thigh), eased in and out over each clip's first and last
  4 frames so its neighbours still meet it.
- Darwin, re-authored on the v3 body (`Darwin_V5_*`, in `darwin_v3_cleanup.json`):
  - utilt (overhead swat beside the brain dome), jab 3 (two-palm shove up), back throw (heave over the shoulder with a
    turn of the trunk), both getup attacks (swipes on the way up);
  - nair, dair, bair, uair on the fall pose (guard, then a real strike: double-fist hammer, back fist, two-arm sweep up);
  - counter hit, Amp neutral, side and down specials and the burst (the old `Darwin_*` clips on the old body);
  - the Circuit Breaker strikes (palm heel, overhand hammer, push kick, the double-fist launcher) and the amped up
    special (coil, spring, burst out arms wide) and its air version (two-arm sweep up).
  - `breakerMate` in `models.json` is never read: the move plays the `breaker` key (`m.anim`), so it was left alone.
  - The wind-ups of the strikes are kept under 75 degrees a frame: `clip_fix`'s `deflip` (run on every clip) smooths
    any faster step as a flip and was eating the first frame of a one-frame wind-up.
- Darwin, fixed in place: `rehinge` on 18 clips (fall, jump, double jump, lying, getup, spot dodge, run start, helpless
  fall and land, initial dash, fsmash, dsmash, ledge attack, rock volley, both disc supers, banana pickup, emote);
  `rehinge_joint` on both rolls, both tech rolls, tumble, run turn, dash turn, and the legs of ledge catch and ledge roll
  (hanging from the ledge the arms point straight up, where the rest roll is undefined, so they stay as they were).
- Koko: jab 1 and jab 2 are new step-in jabs (`Koko_V5b_jab_1/2`): the lead foot steps, the hips drive forward and turn,
  the other hand stays up as a guard. `keepLunge` gets jab1 and jab2 so the step shows in game. The inner jab box now
  has the fist in it on its first frame (gap 5.7 to -0.7); the outer box, placed 12 units out, is still 2.1 beyond a
  4-unit arm: that is the box, a balance call for the owner. `rehinge` on 18 retargeted `DudDud_*` clips (shield set,
  spot dodge, parry, hit heavy, tumble, thrown, tech set, run turn, captured set) and `rehinge_joint` on the rolls,
  dizzy, the v5 sprint and the legs of the lie-down.
- `author.write_clip` keeps every channel the base clips animate (props, the pack, fingers), and
  `koko_pin_props.py` takes a comma-separated prefix list. Koko's build is now `clip_fix`, then
  `koko_pin_props.py <out> <out2> Koko_V5_idle DudDud_,Koko_V5b_`.
- Results, whole clip sets, against the committed models:

  | Darwin | before | now |
  |---|---|---|
  | knees and elbows bent backward (all high) | 14 | 0 |
  | bent sideways | 60 | 11 |
  | bones wrung about their length (high) | 79 (41) | 38 (11) |
  | hand or forearm in the body (high) | 135 (60) | 94 (35) |
  | body under the floor (high) | 22 (9) | 12 (5) |

  Koko, over the 23 clips repaired in place: sideways 26 to 6, backward 12 to 10, wrung (high) 6 to 3, hand in body
  (high) 9 to 11 (the lie-down's arms meet the moved legs).
- Handoffs (`audit.py`): every Darwin move that now starts and ends on the idle went from 95-171 degrees to about 10
  (Breaker set, Amp specials, counter, jab 3). The aerials and the air up special start and end on the fall pose (0
  degrees against fall). `lie>getUp` rose from 5 to 35 degrees, the cost of putting the lying pose's elbows and knees on
  their hinges. Koko's FAIL list is unchanged.
- Hitboxes: every new Darwin clip has a limb in each box on its first active frame.
- Second pass (2026-12-22):
  - Authored keys now land. A check of every authored hand and foot key found 13 Darwin clips more than 1 unit off: `deflip`
    was smoothing the authored strikes (authored clips are now always skipped by it), some trunk turns had the wrong sign
    (back throw, bair, the getup swipes), and a few targets were out of reach (dair, counter). All are now within 2.5
    units and 1.1 of the limb's length. Koko's jab hands were past full reach (129 and 138 degree flips); pulled in, no
    flips left. Darwin's air up specials now end on the helpless fall.
  - Koko's shield set, spot dodge and rolls: `rehinge_joint` on the hands with a new per-clip `"ease": 0` (fixed on
    every frame). Backward elbows and knees over the repaired clips: 12 to 2 (the lie-down's knees on its first frames).
  - Koko's rolls, tech rolls and air dodge (`Koko_V5b_roll`, `_roll_back`, `_tech_roll`, `_tech_roll_back`,
    `_air_dodge`) are tucked somersaults: chin and knees in, the hips turning round the ball's centre, the tail curled up
    along the back (it stays within 1.6 units of the floor), the floor rolls lifted by `ground`. The rolls start from
    the shield hold and end facing the way they started (the view turns him after, as the sim flips his facing).
  - Koko's double jump (`Koko_V5b_djump`, a tucked front flip off the jetpack), tumble (`Koko_V5b_tumble`, a windmilling
    loop) and thrown (`Koko_V5b_thrown`, balled up, then flung open into the tumble).
  - Koko's gun attacks ftilt, fsmash, jab 3, usmash and utilt (`Koko_V5b_*`) keep the owner's clips as the base and add a
    step in, a lean into the shot and a recoil (fsmash rocks back to load first; usmash and utilt dip and spring up). The
    servo arms keep their aim while the trunk leans. `keepLunge` now holds jab1, jab2, jab3, ftilt and fsmash.
  - `koko_pin_props.py` takes the plan as an optional 5th argument: a clip authored from one base clip keeps its
    blasters held where that clip holds them (by the claw or the hand, whichever is nearer, at the same offset), instead
    of always in the claws. Koko's build: `clip_fix`, then
    `koko_pin_props.py <out> <out2> Koko_V5_idle DudDud_,Koko_V5b_ tools/rigfix/plans/koko_v5_cleanup.json`.
  - `author.py`: body keys may turn other bones (turned in the body's frame); `rehinge_joint` takes `"ease"`.
- Checks: both models rebuild byte for byte from the plans. Audit: no clip over the flip limit for either fighter;
  Koko's handoffs over 30 degrees are 26 of 58, as before, except `shield>roll`, now 86 degrees (a socket bone; the
  body's own gap is smaller) and `airDodge>fall`, now 3. Renders of the rolls, air dodge, double jump, tumble, thrown and
  the five gun attacks were checked by eye. In the game's Frame Lab (Shift+F7 survey, recordings in
  `D:\BrawlCircuit_Captures_2026-12-21\MotionRuns_batch5`): Koko's step-in jabs read with no pop, and Darwin's new
  utilt, back throw, bair and uair play in game. Not yet seen in game: Koko's new rolls, air dodge, double jump, tumble,
  thrown and gun attacks.
- Hitboxes that are a balance call, not a clip fix: Koko's outer jab box (12 units out, 2.4 beyond the fist), usmash
  box 2 (25 units up, 5.3 above the highest gun), fsmash (1.3 short of the muzzle, about as before).
- Left: Koko's dizzy sway, parry flinch, bair, dair and the jetpack; Darwin's hunched idle and knuckle walk.

**For the model owner (ART), by priority**

- Darwin: a hunched idle and a knuckle walk (2.1). These change the whole kit's look.
- ~~Darwin: new utilt, back throw and getup attacks with no flips (2.2).~~ Made in batch 5.
- ~~Darwin: nair, dair, bair, uair with a real strike (2.2); jab 3 without the T-pose.~~ Made in batch 5.
- ~~Darwin: v3-style replacements for the old `Darwin_*` clips (counter, Amp specials, Breaker set).~~ Made in batch 5.
- ~~Koko: rolls, tech rolls and air dodge that tumble instead of spin (3.3).~~ Made in batch 5.
- ~~Koko: ground attacks with a step and a lean; usmash and utilt that reach their boxes (3.2, 3.3).~~ Made in batch 5 (ftilt, fsmash, jab 3, usmash, utilt; usmash box 2 is out of reach by design).
- Koko: tumble, thrown, dizzy, parry, double jump and the jetpack up special (3.3).

## Part 5. Scanner notes (what the counts don't mean)

- Mesh stretch is calibrated against each fighter's own idle and locomotion since batch 4 (see "Batch 4 results").
  Mesh collapse (crushed triangles) is still not calibrated: it fires on 80 of Darwin's 110 clips, mostly the head and
  chest in tucked, chin-to-chest poses, so no collapse row is listed as a defect.
- The Koko rows from the first scan used the clips' own hips. They were re-checked with the game's rule (Part 1).

## Sources

- Knuckle-walking wrists, gorilla vs chimpanzee: https://journals.biologists.com/jeb/article/223/14/jeb224360/224550/ ;
  https://pmc.ncbi.nlm.nih.gov/articles/PMC13781622/ ; https://www.nature.com/articles/s41598-025-21780-2
- Short, stiff ape lumbar spine: https://pmc.ncbi.nlm.nih.gov/articles/PMC6955348 ;
  https://par.nsf.gov/servlets/purl/10161299
- Chimpanzee bent-hip, bent-knee walking: https://www.frontiersin.org/articles/10.3389/fbioe.2023.1140262
- Intermembral index: https://en.wikipedia.org/wiki/Intermembral_index
- Primate tails in balance: https://par.nsf.gov/biblio/10313928
- Anticipation, smears and follow-through in fighting-game animation (Skullgirls GDC talk):
  https://www.gdcvault.com/play/mediaProxy.php?sid=1021657 ;
  https://www.rivalslib.com/workshop_guide/art/anticipation_action_recovery.html
