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
python ..\rigfix\seams.py darwin_anim.glb darwin_final.glb   # keeps texture seams closed when he moves
Copy-Item darwin_final.glb $M\models\darwin.glb
```

For DudDud, run `python ..\rigfix\split_props.py duddud_final.glb duddud_split.glb` after `seams.py` and copy that one
in: it cuts his pistols off his hands so the claws carry them without stretching strands between pistol and arm.

The GLB carries Blender's own tangents (`export_tangents`): the game's loader uses them for the normal map, which
lit every texture seam as a thin line on tangents it guessed itself.

`animate.py` reads the rigged GLB (bind pose, no clips) and does the following:

- It poses the rig from the spec's key poses, with its own forward kinematics and two-bone IK for the arms, the legs
  and DudDud's backpack arms. `animate.py`'s header lists the pose keys.
- It bakes one clip per move. The clips are named in the spec, for example `Darwin_FSmash`.
- Loose mesh pieces (fur clumps, trim, gun parts) move as one, so they do not shred. Pieces of a few vertices follow
  the piece they sit on.
- Darwin's fur is loose clumps with nothing under it. A fur-brown "undercoat" skin is built from spheres along his
  bones, so gaps between clumps show fur-coloured skin, not the background. An undercoat already on the input model
  (a model this script baked before) is taken off first, so they don't stack up; the clean rig is still the better input.
- Every frame of every clip is checked for mesh damage:
  - edges stretched over 1.7× or squashed under 0.4× (looser for the undercoat), allowing 40 bad edges. Darwin's
    loose clumps stretch past these on most poses without showing it, so for him render sheets of the big poses and look
  - an elbow or knee folded past 165°
  - a ground move sinking more than 2 cm through the floor (the report names the bone)

  A clip that fails is listed as `FAILED` and `apply.py` refuses it.
- It writes the report: per move, the check results and the hit points. A hit point is where a named bone is, in game
  units, at a named frame.
- With a sheet folder, it renders each key pose from the side and the front, for review.

A spec's `SMOOTH` (Darwin's: `{"freq": 0.6, "damp": 0.6, "lead": 2}`) runs every non-looping clip's spine, chest, neck,
head and arms through a damped spring that chases the keyed poses. Moves ease out of the stance instead of popping on frame 1,
carry a little past a strike and settle instead of freezing, and nothing flips in one frame. The legs are left as keyed, so
planted feet don't slide and the hips don't tear. On each hit frame the pose is pinned to the keyed one, so hitboxes keep their
reach and timing. A move that tears when smoothed is baked as keyed (the report's `"smooth": false`); a move's own
`"smooth": False` turns it off.

Attacks start from and recover into the fighter's stance. A ground attack (data kind `ground`) starts on the idle clip's
first pose and ends on it; an aerial (kind `air`) uses the air clip's first pose. A key's `None` ("back to neutral") means
that stance, not the bind pose. When the recovery after the last key is 8 frames or more, the hips dip a little low and
forward, then settle up into the stance. Get-up and ledge attacks only recover into it (they start lying down or hanging).
Specials do the same into the stance; a helpless one (an up special) recovers into the helpless fall's first pose and
the break (`burst`) into the air pose. Circuit Breaker clips are left as they are. State clips that start or end standing (turn, skid, run start, spot dodge, parry, hit, tech, shield off, the helpless landing, crouch down and up) use `S` in `states_more.py`, the stance (`{"__stance__": True}`), in place of the bind pose; the landing clip ends in it (`"stance_end": True`). `shieldOn` (the shield going up) and `crouchUp` (standing up from a crouch) are in-between clips of their own. `"from_stance": False` skips the start, `"recover": False` the whole thing.

A spec's `DESIGN_HEIGHT` is the height its box sizes were written for. After `scale_fighter.py` changes `HEIGHT`, `apply.py`
scales the spec's radii, events, holds, reflectors, throw points and shots by `HEIGHT / DESIGN_HEIGHT`.

`apply.py` writes each spec move's `data` into the fighter's JSON. Every hitbox sits on its hit point from the report,
unless the box gives its own `x` / `y`. It also maps the move to its clip in `models.json` (`rigs.<rig>.moves`). The
impact fraction is the first active frame, so the game's time-warp lands the clip's hit on that frame.

`darwin.py` and `duddud.py` are the specs. Darwin's follows the owner's move list (2026-12-09): so far its 15 attacks (jab 1-3, no rapid jab; dash attack, tilts,
smashes, aerials), the psychic ones with the violet `magic` spark in `data/hitfx.json`. DudDud (shown as Koko) follows the owner's move list
(2026-12-09): those 15 plus his specials (side special a ricochet trick-shot and down special a servo-dash pistol whip since
2026-12-10; `counterHit` is his old counter's strike, no longer used), grabs, pummel, throws, get-up attacks and ledge attack,
and 12 state clips, adding lying, lying down, getting up, holding and hanging.
Their headers give the rig's measurements. The damage and knockback numbers are a first pass: tune them in the Move
Lab or in the spec.
Each also has 7 state clips: idle, walk, run (also used for the dash), jump squat, air, fall and landing. `loco.py`
generates the idle, walk and run cycles, sampling sines and the feet's stance and swing every few frames. Its feet land on
the heel and push off from the toes, and each foot's ankle rises enough to keep a tipped foot out of the floor. A
looping clip (`"loop": True`) ends on its first pose. `apply.py` puts a state clip under `rigs.<rig>.states`. It also
turns a walk's or run's `cadence` (loops a second at full speed) into the profile's `strides`, from the fighter's speeds.
A walk or run that gives `"travel"` (metres the body moves in one loop, stride ÷ duty for `loco.py`'s gaits) sets its
stride from that instead, so the game plays one loop per that much ground and the planted feet don't skate.

DudDud's backpack arms take his pistols with `"grab"`. The claw's tip goes to the pistol's grip wherever his hand is,
and the pistol keeps the hand's angle while the claw holds it there, so nothing jumps when it changes hands. Pieces
weighted to the pistols (`SOLO_BONES`) stay all on them, so the grips leave his fists with the guns.

To iterate on a few clips, set `ANIM_ONLY=walk,run` before running `animate.py`. The output GLB then holds only those
clips, so do not copy it into the game.

Limits of the rigs:

- Darwin's fur opens up past about 110° of forward arm raise, 35° of sideways raise or 30° of upper-body twist. His
  "palms up" moves (up smash, up air) push the hands forward and up to about face height, not overhead.
- Darwin's legs are short (0.2 m, hips at 0.19 m), so a foot can't go much past hip height. His high kicks (up tilt,
  forward air) lean the body back to lift the foot and reach the rest with a bigger hitbox. A foot target at floor
  height sinks the shin: keep a planted or sweeping foot 3-8 cm up, and give the dash sweep a lift key on the way out.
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
- A spec's `DATA_MOVES` are moves with no clip of their own: each names the move whose clip it plays (`"like"`) and gives
  its own `data`; its boxes sit on that move's hit points unless they give `x` / `y`. Both specs use them for the Surge
  Meter's amplified specials (`nspecialAmp`...) and Darwin's break (`burst`, his psychic dome on his down special's clip).
- Koko's break (`burst`) backflips with the move's `viewFlip` (`{"from", "to", "turns"}`): the game turns the whole model
  over in the screen plane, since a keyed hip flip crushes the legs (their IK targets stay below him). A key that turns
  the hips past 180° also comes back the long way on the clip's automatic end key: give a last key that holds the turn.
- Darwin's Circuit Breaker, Checkmate, is all in `darwin.py`: its clips (`breaker`, the strikes, `breakerFinish`) and
  its `breaker` entry (in `CHAR`, with the `mate` numbers). The game moves him between rivals; the clips only pose him.
- A spec's `CHAR` sets top-level fields of the fighter's JSON. Darwin's `gearMoves` swaps his throws for his Gravity
  Slam's own (`gsFThrow` and so on) while the hold came from his neutral special (tag `grip:nspecial`).
- Lying down Darwin is on his front, hands well out in front. His legs are too short for a squat, so his push-up
  key kneels (feet behind him) before he stands.
- A throw's `"hold"` path (`[{"f", "x", "y", "vh"}]`, game units from his feet; `vh` -0.5 puts the opponent's middle
  there) carries the opponent along with the claws or hands until the release.
- Lying down DudDud is on his front, hands in a push-up. A move out of that pose must go through the push-up key
  (hips about 50°, hands under the shoulders) before standing, or the shoulders tear on the way.
- DudDud's tail is short, and the backpack covers his back. His up tilt bows forward so the tail can whip up behind
  the backpack instead of through it.

## Levitation (`HOVER`)

A spec's `HOVER` (metres) floats the fighter that far over the floor in every clip (Darwin: 0.05). The hips go up by it
and a leg marked `"plant"` hangs instead of standing: its foot sits a little under the hips, toes pointing down, never
below the floor (a deep crouch still puts the feet down). Clips that lie on the floor, hang from a ledge, tech-roll, get
up or play a Circuit Breaker keep their feet down (`NO_HOVER` in `animate.py`); a move entry's `"hover": False` or
`True` overrides that. It's applied after exaggeration, so it is never scaled.

## Exaggeration and the shared states

- A spec's `EXAGGERATE` scales every attack's keys away from the bind pose (turns, the hips' shift, the hands' and feet's
  reach, the wrists and ankles), so the moves read from the match camera. Each attack is baked at full strength, then
  with less reach, then less of both, until its mesh passes the check: the report's `check.amp` gives the shares kept
  (body, reach). The hit points move with the reach, so run `apply.py` after every bake.
- `states_more.py` builds the states both fighters share (shield, dodges, hits, tech, crouch, ledge, respawn...) from
  each fighter's own arm positions (`ARMS` in its spec). In a spin or a flip, hands and feet use `"rel": 1` so they turn
  with the body instead of staying behind.
- `apply.py ... --allow <clip>` lets a clip that fails the check go in anyway (Darwin's get-up attack, a known fault).
