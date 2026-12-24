# Brawl Circuit: motion and animation feel plan

Status: proposal, 2026-12-14. Nothing here is implemented yet. Approve it (or change it) and the work starts with
Phase 0.

Clean-IP rule: Smash Ultimate and Rivals of Aether II are studied for principles only. No motion data, frame tables,
retargeted animations or assets from either game go into this project.

## 1. What makes Smash and Rivals feel smooth

Sources: community study notes of Masahiro Sakurai's "Creating Games" videos, the Rivals of Aether II team's 80.lv
interview, a summary of Mariel Cartwright's (Skullgirls) GDC talk, SmashWiki, Ultimate modding tools. No public source
documents the engines' exact blending code, so the rules below are the published principles, not reverse-engineered
code.

1. **The press shows at once.** An attack jumps to its lead-in (wind-up) pose on the first frame instead of easing out
   of the stance, so the player sees the input register. A charge holds the lead-in and shakes.
2. **The hit freezes on a strong pose.** Hitstop freezes both fighters on the attack's key pose: exaggerated,
   asymmetric, twisted, readable from the farthest camera.
3. **Hitstop shakes the model, never the hitbox.** The victim shakes more, the attacker less. Fighters on the ground
   shake sideways only, so their feet never sink into the floor; fighters in the air shake in all directions. The
   shake starts big and decays to zero. Its length scales with the attack's strength.
4. **Damage snaps to a pain pose and blends.** The first damage frame is an extreme pain pose. The victim blends into it
   over about 4 frames during hitstop. Ground reactions come in high, middle and low, each light, medium or heavy.
   Launches twist the torso so the limbs read.
5. **Follow-through carries the weight.** The hit lands about a quarter to a third of the way through a move. The
   recovery is most of the move and is animated big. It never interpolates straight back to the stance. Cancel frames
   hand control back where players expect it.
6. **Key poses first.** Strong poses (Rivals II posed its 3D fighters from the original sprites' poses), one frame of
   anticipation, one frame of overshoot, smears to fill big gaps. Readable motion beats perfect frames.
7. **Frame-by-frame review.** The Rivals II team steps through every move one frame at a time to check key poses and
   that effects never hide the fighter at critical moments.
8. **Movement detail.** Ultimate added an initial-dash turnaround animation for every fighter. Jumps start with a
   strong rise and a quick apex. The camera does not lock vertically onto the fighter, so jump height reads.
9. **The model holds its shape.** 3D fighters keep limbs from collapsing with twist and helper bones driven by
   constraints, and with poses kept inside what the mesh can take. Guilty Gear Xrd went further, with hundreds of bones
   per fighter for 2D-style squash and stretch.

## 2. Where Brawl Circuit stands (measured)

Already good (keep):
- The sim runs at 60 ticks and the view interpolates poses between ticks (`subFrame`), so it is smooth at any refresh
  rate.
- Attack clips are time-warped so the strike lands on the first active frame.
- `HitReactor` (springs for flinch, launch, landing squash), hitstop shake that decays, a swing trail, frame-exact clips.
- 52 state clips per fighter: good coverage.
- Fighter skinning is forced to 4 bones per vertex (`GfxSettings`), and move smoothing is off for both fighters.

Measured problems (seam and pop audit of every clip handoff, run in Blender at 60 fps on the live models):

| Measure | Darwin | Koko |
|---|---|---|
| Clip handoffs checked | 121 | 113 |
| Median pose gap at a handoff | 41° | 75° |
| Handoffs with a velocity break over 20°/frame | 43 | 57 |
| Clips with a bone turning over 120° in one frame (an elbow, claw or tail flip) | 5 | 15 |
| Median worst frame-to-frame jolt inside a clip | 30°/frame | 57°/frame |

What the numbers mean:
- **The runtime blend kills motion.** `FighterView.Animate` snapshots the on-screen pose and blends from that frozen
  pose. Every switch drops the outgoing clip's velocity to zero, then slides into the new clip: a hitch, then a
  smear. This is worst on the 8 to 11-frame returns to idle and on the many handoffs where the body was moving fast.
- **Some clips flip limbs inside one frame.** Darwin's back air, getup attack, skid, down smash and up special. Koko's
  backpack arms in 12 moves and his tail in down air, up special and jab. These read as pops and as mesh distortion.
- **Koko's tail is keyed inconsistently.** The tail tip differs by 140° to 175° between his aerials and his fall, and
  by over 100° between most ground clips. It whips round at nearly every change.
- **Bad pose gaps baked into the clips.** Run to skid (179° on an arm), run to run-turn (169°), run-start to run
  (136°), tumble to fall (162°), double jump to fall (123°).
- **Hitstop shake follows the hit direction even on the ground**, so a grounded victim can bob vertically. The attacker
  never shakes.
- **The poses are timid.** Clips come from 4 to 6 script keys per move. The rig limits them: Darwin's fur opens past
  about 110° of arm raise, 35° sideways or 30° of twist. That rules out Smash-style extreme, twisted strike poses.
- **The mesh can't take strong poses.** The models are AI-generated, with loose fur clumps, no twist or helper bones,
  and plain linear skinning: candy-wrapper wrists, collapsing elbows, fur that opens up.

## 3. The plan

Acceptance numbers. These turn "smooth" into something that can be checked:
- No bone turns more than 120° in one frame in any clip, except a smear frame marked as one in the spec.
- At runtime, no transition changes any bone's angular velocity by more than 15° per frame, except the deliberate
  snaps into attacks and hits.
- Clip handoffs that are not attacks or hits have a pose gap under 30° on every deforming bone (the tail and backpack
  arms included).
- After the model rebuild, no frame of any clip stretches an edge more than 1.35× or squashes it below 0.6×
  (`animate.py` today allows 1.7× and 0.4×). No elbow or knee folds past 150°.
- Grounded hitstop shake is horizontal only. The attacker shakes at about a third of the victim's amplitude.
- Every move has: an input-to-lead-in pose within 1 to 2 frames, its strike at a quarter to a third of the move, and a
  follow-through that never eases straight back to the stance.

### Phase 0: lock in and instrument (2 to 3 days)

0.1. Commit and push the effects work first (27 sheets plus Darwin's particles). The animation work edits the same
     `FighterView.cs`, so the two must not tangle.
0.2. **Frame Lab** in Training:
     - pause and single-frame step;
     - 1/2 and 1/4 speed;
     - onion-skin ghosts of the last 3 poses;
     - a transition log of each clip change, with its gap and velocity break;
     - hitbox overlay (`CombatDebug` exists).
0.3. **Recorder:** scripted input runs captured to PNG sequences and GIFs, so every change gets a before and after.
     The runs:
     - dash dance;
     - jab, jab, jab;
     - run, turn, skid;
     - short-hop forward air into a landing;
     - hit, tumble, tech;
     - ledge catch and getup.
0.4. **Pipeline audits in `tools/anim`:** the seam and pop audit from this report becomes a tool that runs on every
     bake and fails a bake over the limits.

### Phase 1: runtime motion engine (about 2 weeks, no new art; the fastest big win)

1.1. **Inertialization replaces cross-fades.** At a clip change, the new clip plays at full weight at once. The
     difference from the old pose, and its velocity, decays away on a critically damped curve. Motion carries through
     every change, with no hitch and no mush, and it costs less than blending two clips.
1.2. **Transition rules:**
     - into an attack: the lead-in shows within 1 frame;
     - into a hit: the pain pose blends in over about 4 frames during hitstop;
     - out of a recovery: carry the follow-through's motion into the stance over 6 to 10 frames;
     - a profile can tune each pair (the existing `blends` table).
1.3. **Hitstop:**
     - grounded shake horizontal only;
     - the attacker shakes at about a third of the victim's amplitude;
     - amplitude scaled by camera zoom;
     - the frozen pose is exactly the clip's strike key.
1.4. **Procedural layers on top of the clips:**
     - lean into acceleration on runs and air drift;
     - landing squash scaled by fall speed, and a take-off stretch;
     - head and eyes look at the nearest rival;
     - **foot locking with IK**: feet stay planted and don't skate in idle, skid, turn, landing and grounded attacks,
       and follow the floor at platform edges;
     - **spring chains** for Koko's tail and backpack arms, and Darwin's brain wobble in the dome.
1.5. **Locomotion:**
     - a real dash clip, separate from run;
     - an initial-dash turnaround;
     - walk speed blended by stick tilt (slow and fast walk);
     - the skid and run-turn pivot on the planted foot.

### Phase 2: stop the model distorting (2 to 3 weeks; partly waits on the model rebuild)

2.1. **Stretch heatmap sheets:** every frame of every clip rendered with over-stretched areas coloured, so the worst
     spots are listed, not guessed.
2.2. **Twist and helper bones** (`tools/rigfix`):
     - add twist bones on upper arm, forearm and thigh, and spread their weights;
     - add volume helpers at elbows and knees;
     - a `HelperBones` component in the game drives them each frame from the joint angles (twist spread along the
       limb, volume pushed out as a joint bends).
2.3. **IK flip guards in `animate.py`:** the elbow and knee pole stays continuous, so no limb flips through. This
     fixes the 20 clips with over-120° flips. Koko's claws and tail get the same.
2.4. **The A-pose rebuilds** of both fighters, with the deformation spec in section 4, rigged and baked through the
     pipeline. The current models stay until the new ones pass.

### Phase 3: re-animate to the new standard (4 to 6 weeks for both fighters)

3.1. **`animate.py` v2:**
     - curve tangents per key;
     - holds;
     - one-frame overshoot and settle;
     - arcs for hands and feet;
     - per-bone delay for overlapping action;
     - squash and stretch through bone scale, where the mesh allows;
     - smear frames (a stretch plus the swing trail);
     - the stricter checks from Phase 0.
3.2. **Every move rebuilt the same way:**
     - stance;
     - an instant lead-in;
     - an exaggerated, twisted strike pose, frozen in hitstop;
     - a big follow-through;
     - a cancel frame;
     - an inertialized return.

     You review side and front pose sheets and GIFs of each batch before it goes in.
3.3. **Hit reactions:**
     - high, middle and low, each light, medium or heavy, on the ground;
     - hits in the air;
     - twisting launch poses and tumble spins;
     - wall, ceiling and floor bounces;
     - tech variants.
3.4. **New state clips:**
     - dash and dash turnaround;
     - jump and double jump backwards;
     - light and heavy landing;
     - each aerial's own landing;
     - slow and fast walk;
     - a run brake.
3.5. **Character acting** (lower priority): idle breathing variants, more taunts, victories.

### Phase 4: tune (1 week, then ongoing)

- A frame data audit against the targets above.
- Hitstop and hitstun curves.
- Jump arcs: a strong rise and a quick apex.
- Dash and run speeds, and the camera.
- Side-by-side recordings after every change.

Total: about 9 to 13 weeks. Phase 1 alone should make the biggest visible jump in smoothness, and it needs no new art.

Who animates: Claude, through the script pipeline (`tools/anim`), with your review of every batch. ChatGPT cannot
produce animation data. Optional later: a professional animator or Cascadeur for a final polish (licences cost money).

## 4. What ChatGPT should make

### A. Models (most important; Phase 2 waits on them)
Darwin and Koko A-pose rebuilds to a strict deformation spec:
- **Joint topology:** clean quad topology, with 3 edge loops at every elbow and knee, and 2 to 3 at the wrists,
  shoulders and hips.
- **Fur and loose parts:** a solid fur shell, with no loose clumps, shards or floating pieces.
- **Rigid parts:** Darwin's dome, and Koko's guns and claws, as separate rigid objects.
- **Skeleton:**
  - the standard skeleton names already used;
  - twist bones in the upper arms, forearms and thighs;
  - volume helpers at the elbows and knees;
  - face joints (jaw, brows, eyelids), not blend shapes, as Rivals II does.
- **Weights:** painted so a range-of-motion test passes: arm raised 160°, twist 60°, a deep squat, a high kick.
- **Deliverables:** that test clip, and a stretch report at 1.35× / 0.6×.

I'll write the exact prompt, with acceptance checks, once the plan is approved.

### B. Effects
- **Swing trails:** textures per fighter for `SwingTrail` at light, medium and heavy widths. Darwin's are violet
  psychic arcs; Koko's are brass and steel arcs.
- **Movement dust kit:**
  - a dash-start burst;
  - a footstep puff;
  - a turn-pivot scuff;
  - a jump take-off puff;
  - a double-jump ring per fighter (a psychic ring for Darwin, a jet kick for Koko);
  - a heavy-landing crack.
- The UI pack already prompted (lettering, animated buttons, animated menu).

### C. Maps
- A **Frame Lab stage** for review and tuning: a flat floor with a distance grid, neutral lighting and a plain
  background.
- A review of the current stages' ledges and backgrounds for readability. That needs no new art unless something
  fails.

## FLOW movement, motion lean and the test stage (added 2026-12-21)

The goal is MultiVersus-style easy movement with Smash Ultimate-style hits.

**FLOW movement preset**
- FLOW is the fourth entry in `mechanics.json` MOVEMENT_PRESETS. It was the default until 2026-12-24, when SNAP (Smash Ultimate-style jumps,
  `MatchRules.DefaultMovement = 4`) replaced it: see `docs/quality-review-2026-12-24.md`.
- Movement compared with each fighter's file:
  - ground speed ×1.35;
  - acceleration ×3, so a fighter reaches full speed almost at once;
  - traction ×1.8, so stops are short;
  - air speed ×1.5 and air acceleration ×2.6, for strong air control;
  - gravity ×1.15 and falling ×1.2, a little floatier than ULTIMATE (FAST);
  - full hop ×1.12, short hop and double jump ×1.15.
- Turnaround dash: no delay.
- Mechanics constants FLOW changes:
  - TURN_FRAMES 4 (was 11);
  - SKID_FRAMES 6 (was 15);
  - RUN_TURN_FRAMES 6 (was 12);
  - JUMP_SQUAT 2 (was 3);
  - LANDING_LAG_NORMAL 1 (was 2);
  - BUFFER_FRAMES 10 (was 9).
- Hits use ULTIMATE's settings: the same hitlag and HITBOXES_IN_HITLAG.
  - Hitbox shapes, priority and sweeps are unchanged.
- Saved rule sets: a set saved on the old default, ULTIMATE, before FLOW existed moves to FLOW once.
  - Every save now carries a `flow` marker, so a set that is later saved on ULTIMATE on purpose stays on ULTIMATE.
- The other presets can still be picked from GAME RULES > MOVEMENT.

**Animation**
- The turn, skid and run-turn clips follow the shorter states automatically, because the body turns over
  TURN_FRAMES + 2 frames.
- New sprung motion lean (`FighterView.MotionLean`). While a fighter moves freely, the body tips about the feet:
  - into the run;
  - forward as it speeds up and back as it brakes;
  - with its drift in the air;
  - by at most 9°, settling in about 15 frames;
  - never during a move, a hit, hitlag, shield or crouch.
- Tuning constants: LeanRun, LeanAccel, LeanAir, LeanStiff, LeanDamp.

**Test stage**
- The real maps are out of the stage select for now. `roster.json` lists them in `hiddenStages` and keeps loading them
  through `extraStages`, so saved setups and story fights still resolve. To bring them back, move the list into `stages`.
- The only stage offered is Proving Grounds (`proving`):
  - a flat deck with three soft platforms in Battlefield layout;
  - a navy-and-cyan backdrop with pillars and a back wall;
  - about 470 triangles and no textures.
- The model is built by a Blender script in the scratchpad. The model is `models/stages/proving.glb`; the stage data is
  `data/stages/proving.json`.
- The Frame Lab is still offered in training.
