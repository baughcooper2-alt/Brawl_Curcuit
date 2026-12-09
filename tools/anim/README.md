# anim

Blender 5.2 scripts that keyframe the launch fighters' attacks and their idle, walk, run and jump clips, check every frame
for mesh damage, and write the clips and move data into the game.

```powershell
& "C:\Program Files\Blender Foundation\Blender 5.2\blender.exe" -b --python animate.py -- <in.glb> <out.glb> <spec.py> <report.json> [<sheet_dir>]
python apply.py <spec.py> <report.json> <character.json> <models.json>
```

For example, for Darwin (run from `tools/anim`, `M` = `..\..\BrawlCircuit\Assets\StreamingAssets`):

```powershell
& "C:\Program Files\Blender Foundation\Blender 5.2\blender.exe" -b --python animate.py -- $M\models\darwin.glb darwin_anim.glb darwin.py darwin_report.json sheets
python apply.py darwin.py darwin_report.json $M\data\characters\darwin.json $M\data\models.json
Copy-Item darwin_anim.glb $M\models\darwin.glb
```

`animate.py` reads the rigged GLB (bind pose, no clips) and does the following:

- It poses the rig from the spec's key poses, with its own forward kinematics and two-bone IK for the arms, the legs
  and DudDud's backpack arms. `animate.py`'s header lists the pose keys.
- It bakes one clip per move. The clips are named in the spec, for example `Darwin_FSmash`.
- Loose mesh pieces (fur clumps, trim, gun parts) move as one, so they do not shred. Pieces of a few vertices follow
  the piece they sit on.
- Darwin's fur is loose clumps with nothing under it. A dark "undercoat" skin is built from spheres along his
  bones, so gaps between clumps show fur-coloured skin, not the background.
- Every frame of every clip is checked for mesh damage:
  - edges stretched over 1.7× or squashed under 0.4× (looser for the undercoat), allowing 40 bad edges
  - an elbow or knee folded past 165°
  - a ground move sinking more than 2 cm through the floor (the report names the bone)

  A clip that fails is listed as `FAILED` and `apply.py` refuses it.
- It writes the report: per move, the check results and the hit points. A hit point is where a named bone is, in game
  units, at a named frame.
- With a sheet folder, it renders each key pose from the side and the front, for review.

`apply.py` writes each spec move's `data` into the fighter's JSON. Every hitbox sits on its hit point from the report,
unless the box gives its own `x` / `y`. It also maps the move to its clip in `models.json` (`rigs.<rig>.moves`). The
impact fraction is the first active frame, so the game's time-warp lands the clip's hit on that frame.

`darwin.py` and `duddud.py` are the specs. Darwin's holds 15 moves: jab 1-3, dash attack, the tilts, smashes and aerials. DudDud's follows the owner's move list
(2026-12-09): those 15 plus his specials (down special a claw counter, its strike `counterHit`), grabs, pummel, throws, get-up attacks and ledge attack,
and 12 state clips, adding lying, lying down, getting up, holding and hanging.
Their headers give the rig's measurements. The damage and knockback numbers are a first pass: tune them in the Move
Lab or in the spec.
Each also has 7 state clips: idle, walk, run (also used for the dash), jump squat, air, fall and landing. `loco.py`
generates the idle, walk and run cycles, sampling sines and the feet's stance and swing every few frames. Its feet land on
the heel and push off from the toes, and each foot's ankle rises enough to keep a tipped foot out of the floor. A
looping clip (`"loop": True`) ends on its first pose. `apply.py` puts a state clip under `rigs.<rig>.states`. It also
turns a walk's or run's `cadence` (loops a second at full speed) into the profile's `strides`, from the fighter's speeds.

DudDud's backpack arms take his pistols with `"grab"`. The claw's tip goes to the pistol's grip wherever his hand is,
and the pistol keeps the hand's angle while the claw holds it there, so nothing jumps when it changes hands. Pieces
weighted to the pistols (`SOLO_BONES`) stay all on them, so the grips leave his fists with the guns.

To iterate on a few clips, set `ANIM_ONLY=walk,run` before running `animate.py`. The output GLB then holds only those
clips, so do not copy it into the game.

Limits of the rigs:

- Darwin's fur opens up past about 110° of forward arm raise, 35° of sideways raise or 30° of upper-body twist.
- DudDud's shoulders tear if the elbow points the wrong way. For a fist up high (an uppercut), point the pole down and
  out, `(0, -1, -1)`. For a fist low (a wind-up or a punch down), point it back, `(-1, -0.3, -0.3)`. Keep the fist
  under about 0.62 m, and add an arc key in front of the shoulder so the fist swings around it, not through it.
- Moves can fire projectiles (`"events"` with `"t": "proj"`) defined in the spec's `PROJECTILES`; `apply.py` writes
  them into the fighter's `projectiles`. A move with no hitboxes (a shot, a throw, a pummel) takes its clip's strike
  frame from its first shot, its throw or pummel frame, or the spec's `"impact"`.
- `duddud_breaker.py` writes DudDud's Circuit Breaker cutscene into `data/breakers.json` and its `breaker` entry (scene
  length, the hits dealt in it) into `duddud.json`. Run it after `apply.py`. Its clips (`DudDud_BreakerCall`,
  `DudDud_BreakerShot`) are in `duddud.py` with no move data: the cutscene plays them by name.
- A spec's `ALIASES` (`{"pivotGrab": "grab"}`) gives a move another move's data and clip.
- A throw's `"hold"` path (`[{"f", "x", "y", "vh"}]`, game units from his feet; `vh` -0.5 puts the opponent's middle
  there) carries the opponent along with the claws or hands until the release.
- Lying down DudDud is on his front, hands in a push-up. A move out of that pose must go through the push-up key
  (hips about 50°, hands under the shoulders) before standing, or the shoulders tear on the way.
- DudDud's tail is short, and the backpack covers his back. His up tilt bows forward so the tail can whip up behind
  the backpack instead of through it.
