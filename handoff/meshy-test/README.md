# Meshy motion test (Darwin), 2026-12-18

TEST ONLY. Nothing is committed. The live `darwin.glb`, `models.json` and every existing Darwin move are unchanged.

Source file: `D:\baugh\Documents\Meshy_AI_Brainy_Beast_20261218_animated_mixamo_All_animation.glb` (103 MB). The request named
`Darwin-Meshy-Motion-Test.glb`, but no file with that name was attached. This is the file that was used.

## Clips in the file (18, all 30 fps)

| # | Clip (exact name) | Duration |
|---|---|---|
| 1 | Running | 0.633 s |
| 2 | Walking | 1.033 s |
| 3 | Calcualted_Haymaker (sic) | 1.967 s |
| 4 | Cranial_Guard | 1.967 s |
| 5 | Tesla_Banana__Tap_Throw_ | 1.967 s |
| 6 | Tesla_Banana__Magnetic_Trap_ | 1.967 s |
| 7 | Gravity_Gauntlet | 1.967 s |
| 8 | Synapse_Surge | 1.967 s |
| 9 | Momentum_Swing___Meteor_Slam_ | 1.967 s |
| 10 | _1000_IQ_SIngularity | 5.967 s |
| 11 | Darwin_Idle | 3.967 s |
| 12 | Darwin_Walk | 1.967 s |
| 13 | Darwin_Jog | 1.967 s |
| 14 | Darwin_Run___Alternating_KNuckle_Drive | 1.967 s |
| 15 | Face_Punch_Reaction | 2.833 s |
| 16 | Hit_Reaction | 1.633 s |
| 17 | Hit_Reaction_1 | 1.200 s |
| 18 | Slap_Reaction | 4.833 s |

## Skeleton and bind pose check

- Meshy: Mixamo-style rig with 54 joints (3 spine bones, full fingers, 8 extra `Bone_0xx` leaf bones), A-pose, about 1.65 m tall, faces +Z.
- Live Darwin: custom rig with 36 joints (`hips, spine, chest, neck, head, brain_dome, ...`, `vol_*` helpers, no fingers). Its bind pose has the forearms bent forward, and the two sides are not the same. It is about 0.7 units tall and faces +Z.
- In both files the node rest pose matches the skin bind (largest difference below 1e-6), so a retarget from the rest pose is valid.
- Darwin's rest limb directions differ from Meshy's: upper arms 10-14°, forearms 63-90°, thighs 36°. Because of this, the retarget copies the pose (it matches limb directions) and does not copy raw rotations.
- `brain_dome`, `handslot.*` and `vol_*` are not mapped. They keep their rest pose relative to their parent bone. This keeps the dome rigid on the head, and the runtime glass dome still attaches to `brain_dome`.
- Some clips were authored at an angle to +Z (hit reactions 46-58°, knuckle run 41°). Each clip is turned about Y so that its first frame faces +Z.

## Findings

**Calculated Haymaker.** The check was run in the hips' own frame (each fist's speed split into forward, up and sideways parts, so the 180° spin does not hide or fake a strike). It finds **ONE real strike, not three**:
- f0-1: the right fist is already out ahead at belly height (0.50 body heights ahead, 0.29 up), moving slowly (3.8). This is the clip's starting pose, not a punch thrown in the clip.
- f2-6: spinning wind-up. The left fist pulls back.
- **f7 (sim frame 14 at native speed): the strike.** The left fist sweeps forward at 7 units/s relative to the hips, at head height, while the hips face about 90° off (toward the camera), so it reads as a spinning backhand. The right fist swings backward at the same moment, behind the body.
- f10-36: long hold, turned away. f40-52: slow turn back (under 1.4 units/s relative to the hips).
- No forward-low peak (gut punch) and no upward-dominant peak (uppercut). If those hits are wanted, they must be authored again.

**Contact position at f7 (left fist, model space, approximate, from Darwin's 24-unit game height):** about 14 game units ahead of the feet and 22 up (0.60 and 0.91 body heights). Darwin's current fsmash hitbox 0 is at x 20.3, y 15.4, so the backhand is higher and closer. In the temporary mapping the Haymaker is on **forward smash** with impact set to f7, so the swing lands on fsmash's first active frame (17). After the impact, the remaining 1.7 s plays in fsmash's 37 frames (about 2.8x fast).

**Tesla Banana Tap Throw.** It is **an underhand toss.** The right hand drops to belly height at f17-18 (0.21 body heights above the hips, below the shoulder at 0.40), then rises through the release while moving forward (vertical speed +3.8 at f19-20), and follows through high (f21-22). **Release is at about f19 (sim frame 38)**: the hand passes shoulder height on the way up, about 14 game units ahead and 16 up. **Both feet are NOT planted.** The Meshy source already slides each foot about 11% of body height and lifts the left foot. The retarget roughly doubles that: on Darwin the feet slide 20-21% of body height, and the right toe dips about 6% of body height below the floor. It is mapped to **side special**. sspecial has no hitbox; the game anchors its timing to the projectile event (psyWave spawns at sim f11), so the release lines up with the projectile spawn.

**Hit reactions.** `Hit_Reaction` is the big blow-back: the hips travel about 0.7 m backward in the source. It is mapped to big hits. A heavy grounded hit (power 0.55 or more) plays it as `hitStagger`. A launch freezes it at 30% (about f15, mid-recoil) as `hitHeavy`. `Hit_Reaction_1` is mapped to normal hits. The game plays a flinch over 22 + 12 x power frames, so the 1.2-1.6 s clips run about 2-3x fast. The rig's root bone is `hips`, so in the game the hips' horizontal travel is always stripped (the sim's knockback moves the fighter): the blow-back reads as a recoil in place. `Face_Punch_Reaction` and `Slap_Reaction` are available in the viewer only.

Other strike peaks (frame @30): Momentum Swing f20 and f39; Gravity Gauntlet f10 and f31; Magnetic Trap f23; Cranial Guard up f6-7.

## Preview

`*.gif` in this folder: left is the Meshy Darwin playing the clip, right is the live Darwin with the retargeted clip. Side camera, the same side as the gameplay camera.

## Launch the in-game test

1. Open the project in Unity 6000.0.32f1 and press Play.
2. Choose TRAINING and pick Darwin as P1. For the hit reactions, also pick a Darwin dummy and hit it.
3. Keys during the match:
   - **F10**: clip viewer on/off (on Windows F10 can also open the Editor's menu mode; click the Game view again if [ ] stops responding). The first Darwin loops the chosen Meshy clip at the normal gameplay camera.
   - **[ ]**: previous/next clip. The card at top left shows the clip, the frame @30, the sim frame and the contact notes.
   - **F11**: temporary mapping on/off. Idle/walk/run, hits, big hits, fsmash = Haymaker, side special = Tesla throw.
   - **4 / 5**: frame step / next frame. **3**: slow motion. **7**: ghosts. **2**: hitboxes (use these to check the contact frames).

## Files (all uncommitted)

- `tools/rigfix/meshy_retarget.py`: the retarget (`python -I meshy_retarget.py <meshy.glb> <live darwin.glb> <out.glb> [report.json]`)
- `meshytest_anims.glb` (the old Darwin with the test clips) has been removed. The Meshy model itself is now Darwin; see "Model swap" below.
- NOTE: `GameLoop.cs` and `FighterView.cs` also hold earlier uncommitted work. If either is committed without the two `*.MeshyTest.cs` files, the build breaks. Remove the tagged lines first, or commit them together.
- `BrawlCircuit/Assets/BrawlCircuit/Runtime/GameLoop.MeshyTest.cs`, `View/FighterView.MeshyTest.cs` (+ .meta)
- Lines tagged `MeshyTest` / `MeshyLib`: 3 in `GameLoop.cs` and 2 in `FighterView.cs`

To remove the test, delete the files above and those tagged lines.

## Model swap (2026-12-18, uncommitted)

The Haymaker curled the arm on the old Darwin, so Darwin's model is now the Meshy one:

```powershell
python -I tools\rigfix\meshy_swap.py <meshy.glb> <old darwin.glb> darwin_meshy.glb
python -I tools\rigfix\seams.py darwin_meshy.glb darwin_seams.glb
& "C:\Program Files\Blender Foundation\Blender 5.2\blender.exe" -b --python tools\rigfix\meshy_tangents.py -- darwin_seams.glb darwin.glb
python -I tools\rigfix\meshy_skins.py <base colour jpg taken from darwin.glb> BrawlCircuit\Assets\StreamingAssets\textures\darwin
```

- The mesh and rig are Meshy's, with the game's bone names. New bones: `brain_dome` (the brain, for the glass dome) and `handslot.l/r`.
- The 94 old moves are retargeted onto the new rig, with closed fists. The 18 Meshy clips are included as authored (`Meshy_<name>`), and the test harness plays them from darwin.glb.
- The four palette skins are rebuilt for the new texture (fur recoloured only). In models.json the material is `Darwin_Meshy`.
- The seam/pop audit passes against the baseline. Strides are unchanged: the foot sweep per body height is within 10% of the old model.
- Not yet fixed: the new arms are about 2/3 as long as the old ones, so in the old attacks the fists stop up to about 10 game units short of the hitboxes.
