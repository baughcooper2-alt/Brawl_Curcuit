# Animation and feel review: Darwin v3 and Koko v5 (2026-12-21)

Status: findings and proposed fixes. Nothing in the game has been changed yet. Pick a batch and the work starts.

This review follows `docs/animation-feel-plan.md`. Most of that plan's Phase 1 is already in the game, so this
document lists what still looks wrong **with Phase 1 in place**, on the live models (Darwin's v3 pack and Koko's v5
pack, both uncommitted).

Clean-IP rule: MultiVersus and Smash were looked at for principles only. No frame data, posing or motion was copied.

## How this was checked

- **Every move and state recorded.** The Frame Lab recorder (F7 in training) gained a full survey on Shift+F7: the six
  scripted runs, eight basic states, and every move each fighter has. That is 36 runs for Darwin and 36 for Koko,
  recorded at 960x540, one PNG per frame, on the Frame Lab stage. The camera now follows jumps and launches.
- **Contact sheets** are in `C:\Brawl_Curcuit\BrawlCircuit\Captures\review\` (the folder is gitignored):

  | Sheet | What it shows |
  |---|---|
  | `d_jab3.png`, `d_runturnskid.png`, `d_dashdance.png` | Darwin's jab chain, run, run-turn, skid, dash dance |
  | `d2_ground.png` | Darwin's tilts, dash attack, up smash, grab, forward and back throw |
  | `d2_air.png`, `d2_air_zoom.png` | Darwin's aerials, specials, double jump |
  | `move_fsmash.png` | Darwin's forward smash, charge to recovery |
  | `d_states.png` | Darwin's walk, crouch, shield, spot dodge, jumps, air dodge, ledge getup |
  | `k_move.png` | Koko's dash dance, run-turn, walk, jumps, roll, air dodge, a hit and tech |
  | `k2_ground.png`, `k2_air.png` | Koko's jab, tilts, dash attack, smashes, aerials, specials |

- **Seam and pop audit** (`tools/anim/audit.py`) on both live models. It could not read the new packs at first: they
  use STEP keys on bones that never move. The audit now reads STEP keys (they were all constant, so nothing is hidden
  there). Key density is fine: 302 of 313 clips have 30 or more keys a second.
- **MultiVersus training** (the community-run OpenVersus build) for a short side-by-side: run, jab, jump, air attack,
  special, double jump, the training bot's hit reactions.

Audit results:

| | Darwin | Koko |
|---|---|---|
| Clips | 206 | 107 |
| Clips with a bone turning over 120° in one frame | 9 | 7 |
| State handoffs checked | 58 | 58 |
| Handoffs with a pose gap over 30° | 27 (median gap 10°) | 52 (median gap 85°) |

## What MultiVersus does that we don't (principles)

1. **Side-on silhouettes.** Fighters stand and attack in a three-quarter side view toward the opponent, so every strike
   reads in silhouette. Our fighters often face the camera, and some attacks (Darwin's back air, Koko's jabs) turn the
   body toward the viewer, which hides the strike.
2. **Committed key poses.** A jab is a deep lunge with the weapon fully out along the attack line. The body travels
   with the hit. Our attacks are mostly arm motions on an upright body.
3. **No standing in the air.** Jumps tuck one knee up; the double jump tucks both legs into a ball. Our fighters keep
   straight, standing legs in the air, and the double jump looks the same as the first jump.
4. **Big, readable hit reactions.** The training bot twists and flails on every hit. Our flinches are a small lean.
5. **Light effects.** Small, soft dust rings; a charge is a short full-body flash. Our dust stacks up as opaque white
   lumps, and charge glows swallow the whole body.
6. **The camera frames the fighters large.**

## Findings, ranked by how often a player sees them

Each item: what is wrong, the evidence, the fix, and the check that proves it fixed.

### 1. Koko's run pops on every stride (seen constantly)
- **Evidence:** `Koko_V5_sprint` loop seam: the right upper arm is 85° apart between the last and first frame. The audit
  also flags a 171° turn at frame 1.
- **Fix:** re-close the loop in the clip (blend the last 6 to 8 frames into the first pose in `tools/anim`), or trim it
  to a clean cycle.
- **Check:** loop seam under 10°; recorder `runturnskid` sheet with no arm jump.

### 2. Koko mixes his old clips into the new pack (every movement change)
- **Evidence:** 38 of Koko's states still play old `DudDud_*` clips: crouch, shield, rolls, spot and air dodge, tech,
  ledge, double jump, turn, run-turn, skid, run-start, dash-turn, hit-heavy, tumble and more. Their arms sit 85° to
  126° away from `Koko_V5_idle` (left forearm), so nearly every change into or out of them snaps. This is the 85°
  median gap.
- **Fix, either:**
  - make the missing states in the v5 style (preferred: ask the model owner for a v5 states pack); or
  - for now, retarget each old clip's arm, backpack and tail rotations onto the v5 idle pose and keep only the body
    motion. That is a script pass, with no new art.
- **Check:** Koko handoffs over 30° drop from 52 to under 10; median under 15°.

### 3. Aerials and jumps stand upright in the air (every jump)
- **Evidence:** `d2_air_zoom.png`: neutral, back and up air are standing poses lifted off the ground, with straight
  legs. Darwin's double jump (`Darwin_V3_State_DoubleJump`) reads the same as his first jump; Koko's double jump is
  the old `DudDud_DJump`.
- **Fix:**
  - a procedural air-leg layer in `FighterView.Layers.cs`: knees bend and tuck while airborne, more on the rise, open
    before landing;
  - a double-jump tuck-and-open (or flip) on top of the djump clip;
  - a list of aerials that need new clips (Darwin's neutral, back and up air).
- **Check:** recorder `fullhop`, `djump` and aerial sheets show bent legs and a clear second-jump shape.

### 4. Attacks read weak: small, front-on, frozen ends (every attack)
- **Evidence:**
  - Darwin's jab 1 is an open-palm push. Jab 3 ends in a 16-frame frozen arms-out hold (`d_jab3.png`, frames 33 to
    49).
  - Darwin's back air turns him to face the camera with arms spread (`Darwin_V3_Air_B`: a 133° hand flip at frame
    15).
  - Darwin's up tilt flips the hand 141° in one frame (`Darwin_V3_Tilt_U`, frame 13). The sheet shows a handstand pop.
  - Neutral air is the body standing still inside a dome effect.
  - Koko's jab and forward tilt barely move; his body stays front-on.
- **Fix:**
  - **fix the 16 flip clips:** clamp and smooth the flagged bones in `tools/anim`;
  - **turn the body side-on during moves:** add a move yaw so the strike faces along the attack line (most fighters
    in MultiVersus and Smash are about 30° off pure profile);
  - **settle frozen ends:** add a short ease-out on the last held pose (a small overshoot and sag) so no clip ends
    dead still;
  - **re-pose the weakest moves** in a later content pass: Darwin's jab 1, back air, neutral air and up air; Koko's jab
    and forward tilt.
- **Check:** audit flips at 0 for these clips; sheets show the strike in silhouette.

### 5. Effects hide the fighter (every hit, dash and landing)
- **Evidence:**
  - Dust renders as opaque white lumps that stack for about 20 frames (dash dance, run, landing; every sheet).
  - Smash charge glows cover the whole body (`move_fsmash.png` frames 24 to 34).
  - Neutral air's dome hides the pose.
- **Fix:**
  - dust: soft and partly transparent, smaller, fading in 8 to 12 frames, at most 3 at once per fighter;
  - charge: a rim light pulse and a short flash instead of a sphere;
  - dome: thinner and more see-through.
- **Check:** the fighter's silhouette stays readable on every sheet frame.

### 6. Hit reactions are small
- **Evidence:** `k2_ground.png` and `d2_ground.png`: the dummy only leans a little when hit. Koko's heavy hit and
  tumble are old clips.
- **Fix:** scale `HitReactor`'s flinch by the hit's strength (a twist of the spine and head, arms thrown). Use the new
  tumble clips where the packs have them.
- **Check:** recorder hit sheets show a clear pain pose for 4 or more frames.

### 7. Smaller items
- **Darwin's run** barely changes pose from frame to frame, so it reads as a glide (`d_runturnskid.png`, frames 26 to
  46). Stride amplitude needs raising; this is a clip edit.
- **Darwin's run-turn** balls up with his back to the camera (frames 48 to 58).
- **Darwin's skid** snaps to idle (frames 74 to 78): a longer blend out of the skid.
- **Darwin's dash-turn** is an upright wide squat.
- **Grab hold** is frozen for about 100 frames: add a breathing and struggle layer.
- **Landing:** the visual landing is 2 frames (FLOW's landing lag). Let the view keep its squash a few frames longer
  than the sim, with no change to frame data.
- **Darwin's down special** never returns to standing within 200 frames in the recorder. Check whether that is meant.

### Model distortion (not measured yet)
The 960x540 sheets can't show stretching. The only distortion evidence so far is the 16 clips with over-120° flips,
which twist the mesh for a frame. Phase 2.1 of the old plan (stretch heatmap sheets) should come before any guess at
weights or helper bones.

## Status of the old plan's Phase 1

| Item | Status |
|---|---|
| 1.1 Inertialization | Partly done. Dead blending keeps the old pose moving, but the new clip still cross-fades in over 2 to 8 frames. |
| 1.2 Transition rules | Done (`TransitionFrames`, profile `blends`). |
| 1.3 Hitstop shake rules | Not checked in this pass. |
| 1.4 Procedural layers | Done: look, planted feet, tail and backpack springs, motion lean. Not done: take-off stretch, air legs. |
| 1.5 Locomotion | Done: dash, dash-dance turnaround, tilt walk, run-turn pivot. |

## Proposed order

| Batch | Contents | Needs new art? |
|---|---|---|
| A | Koko's run loop seam and the 16 flip clips (items 1 and 4, first part) | No |
| B | Koko's old clips: retarget to the v5 pose (item 2) | No (new v5 states later) |
| C | Air legs and double-jump tuck; landing squash hold (item 3) | No |
| D | Effects clean-up: dust, charge, dome (item 5) | No |
| E | Move yaw toward profile, settled ends, bigger hit reactions (items 4 and 6) | No |
| F | Re-posed moves and new v5 states | Yes: clips from the model owner or new keys |

Each batch ends with a re-record (Shift+F7 in training) and the audit, before and after.

## Batch results (2026-12-21, uncommitted, awaiting play-test)

All six batches were worked the same day. Nothing is committed. The original models are kept in
`handoff/anim-batches-2026-12-21/` (`darwin.glb`, `duddud.glb`), and both live models are rebuilt from them by
`tools/rigfix/clip_fix.py` with the plans in `tools/rigfix/plans/` (`darwin_v3_cleanup.json`, `koko_v5_cleanup.json`).
To undo a clip edit, change the plan and rebuild from the originals; never edit the live file in place.

Audit, deforming bones only, turn pairs (turn, run-turn, dash-turn) left out because they turn by design:

| Fighter | Flips over 120° | Handoffs over 30° (of 50) | Median handoff gap |
|---|---|---|---|
| Darwin, before | 9 | 20 | 10° |
| Darwin, after | 1 (an unused getup-attack clip) | 20 | 10° |
| Koko, before | 7 | 44 | 85° |
| Koko, after | 0 | 15 | 23° |

### A. Koko's run seam and the flip clips: done
- `Koko_V5_sprint_loop`, a copy of the sprint with its first 5 keys held and its last 8 keys eased into the first, now
  plays for run and dash (`models.json`). `initialDash` keeps the original sprint, with its gun stow.
- `deflip` (at most 75° a frame, eased over up to 6 keys either side) on every clip of both fighters. Koko's down smash
  and up tilt are left alone, because their fast swing is the hit. Four fast attacks get a narrower window.
- Darwin's back air and up tilt flipped along the whole arm. A `chain` ease over the arm's keys fixes them together.

### B. Koko's old clips fitted to the v5 pose: done
- Every `DudDud_*` clip has its arm, gun and clip-bone rotations moved by the mean gap between the old clips' standing
  ends and `Koko_V5_idle`.
- `match` then blends each clip's start and end onto the pose of the state it leaves and enters (idle, the run loop,
  the fall loop, ledge hang, crouch hold, downed, shield).
- Koko's median handoff gap fell from 85° to 23°.

### C. Air legs, double-jump tuck, landing squash: done
- `FighterView.Layers.cs` adds a two-bone knee tuck in the air:
  - strongest on the double jump;
  - more on the rise than the fall;
  - eased out before landing;
  - only on legs that hang straight.
- `HitReactor` adds a landing squash sized by the fall speed, a small stretch on take-off and one on each air jump.
- Darwin's double jump adds a front flip over 22 frames: profile flag `djumpFlip`, on for Darwin in `models.json`.
  An aerial, dodge or hit during the flip makes the body roll on to upright over about 5 frames, never snap. That
  cut-short case is compiled but has not been recorded yet (double jump then attack, with F7 on).
  Koko's double jump fires both pistols down, so he has no flip.

### D. Effects: done
- **Foot dust:** soft, at 55% opacity, 75% of the old size, at most 2 puffs a burst, and gone in 8 to 12 frames.
- **Dust sheets** (land crack, big and small puffs, skid dust): lower alpha. The pivot scuff is about two-thirds its
  old size.
- **Charge:** the whole-body gold blink is gone. A short, faint flash starts the charge, then a pulsing white rim light
  (`UpdateChargeRim`) and a smaller, fainter swirl.
- **Darwin's neutral-air barrier:** alpha 0.85 to 0.45.
- **Dodge invincibility tint** (rolls, spot dodge, tech): about half as bright. It used to wash the fighter white for
  about 16 frames. Compiled; not yet seen in the recorder.

### E. Move yaw, settled ends, hit reactions, grab hold, skid: done
- **Move yaw:** attacks turn the body 14° further side-on, eased in and out.
- **Settled ends:** a clip that stops moving before its end (`GlbClip.Settle`) plays its follow-through out to the
  settled point, so it does not freeze on a held key.
  - This does not reach Darwin's jab 3. Its still stretch is in the middle of the clip (keys 11 to 16 barely move,
    then it recovers), so the clip never settles before its end. The arms-out hold at frames 34 to 49 is unchanged.
    It needs the clip re-timed (keys moved, which `clip_fix.py` cannot do yet) or a new jab 3 from the owner.
- **Hit reactions:** `CombatTuning` torso bend, head jerk, twist, arm fling and body tip are each about a third
  stronger.
- **Grab hold:** spine and chest breathe and strain.
- **Skid:** the blend into idle was already 11 frames, so it is unchanged.

### F. Re-posed moves: partly done (script edits only)
- **Darwin's jab 1:** both hands close into fists, using the finger pose of his forward smash and dash attack.
- **Koko's jab 1 and jab 2:** the chest turn is ×1.8 (17° to 30°) and the hips turn ×1.35 (same motion, further).
- **Koko's forward tilt:** the hips turn ×1.35 (32° to 43°). The clip has no chest motion to make bigger.
- **Darwin's knuckle run:** hips ×1.8, chest ×1.4, head ×1.5 about the run's mean pose, so the body bobs. Leg swing
  and stride are unchanged, so the feet do not slide.
- **Back air and up tilt:** the flips are fixed (batch A). The poses themselves are the owner's.

### Left for the model owner (new art)
- Darwin's neutral air and up air are standing poses. The knee tuck helps, but these moves need new clips.
- Koko still has no v5 clip for crouch, shield, rolls, spot and air dodge, tech, ledge, double jump, turn, run-turn,
  skid, run-start, dash-turn, heavy hit or tumble. The fitted old clips stand in until a v5 states pack arrives.
- Koko's walk stows both guns on the back, so idle to walk swings the hands about 170° over the blend. The pack has
  unused `Koko_V5_walk_enter_armed` and `Koko_V5_walk_exit_armed` clips. The owner should decide whether Koko walks
  armed (wire those clips as walk start and stop) or stowed (keep as is).

### Still open
- Darwin's jab 3 arms-out hold (see E).
- Darwin's down special still does not return to standing within 200 frames in the recorder (`move:dspecial` "ran out
  of time"). This was already noted in item 7, before these batches; it is not new.
- The remaining Koko gaps (15 handoffs over 30°) are on bones the old clips have no channel for (the claw, a
  shoulder) or on loops measured at their worst frame (run to skid, air to anything).
- Model distortion (the stretch heatmap, old plan 2.1) was not part of these batches.
