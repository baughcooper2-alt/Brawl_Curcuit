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

Echo (`echo.py`, moves in `docs/echo-moveset.md`) is baked on his own live `echo.glb` too: bake what changed with `ANIM_ONLY`,
then copy the new clips in with `..\rigfix\add_clips.py`, run `seams.py`, and `apply.py`. His spec sets `BODY_FRAME` (wings and
ears turn with the body) and `FLOOR_FIT` (nothing pokes through the floor).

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

`darwin_meshy.py` (2026-12-18) is Darwin's spec on the Meshy model, for his new moveset (`docs/darwin-moveset.md`). It
holds the attacks with no Meshy clip: jab 1-3, dash attack, tilts, down smash and aerials. It also holds his fight-stance
idle, every state above, and walk, run, dash and hang, all from that stance. Bake it on the live `darwin.glb` (animate.py
drops the clips it holds). Copy the clips in with `../rigfix/add_clips.py`, close the hands with
`../rigfix/meshy_fists.py`, then run `apply.py`. The hands bake open. The Meshy GLB keeps no bone tails, so the spec sets
three options:
- `BONE_LENGTH_FROM_CHILD = True`: each limb bone's length is the distance to its child's joint, not the importer's
  guess, which made the forearm half its length.
- `BAD_EDGES = 6000`: his fur is many tiny strands, and the Meshy clips themselves tear over 5,100 edges by the check's
  measure while looking right. The fold and floor checks still apply.
- `RIGID_BELOW = 0`: one smooth skin, no loose clumps to pin.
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

## The seam and pop audit (`audit.py`)

Run it on a fighter's game GLB after every bake or clip install; it must print `PASS`:

```powershell
python audit.py $M\models\darwin.glb $M\data\models.json darwin --baseline audit_baseline_darwin.json
python audit.py $M\models\duddud.glb $M\data\models.json duddud --baseline audit_baseline_duddud.json
```

It reads the clips straight from the GLB (no Blender, about a second) and checks them as the game plays them:

- **Flips:** no bone may turn more than 120 degrees in one frame of any clip.
- **Gaps:** at every state change the game makes (idle to walk, run to skid, a dash into the run, ...), the end of one
  clip and the start of the next may differ by at most 30 degrees on any bone. A looping clip is tested at every 3rd
  frame, since the game can leave it anywhere. Handoffs into or out of an attack or a hit are exempt: those snap or
  blend on purpose.

It also reports each clip's worst jolt and each handoff's velocity break (`--report out.json` writes everything).
The live clips predate these limits (Darwin: 5 clips over the flip limit and 29 of 58 handoffs over the gap limit;
Koko: more, mostly his tail), so the baselines record today's values. The audit fails only a new check over its
limit, or a known one that got worse by more than 2 degrees, with exit code 1. After fixing clips (Phase 3), re-run
with `--write-baseline` to lock the gain in.

The angles are in the skeleton's own space: each bone's turn includes its parents', the way it shows on screen. So the
ends of chains (hands, tail tips, guns) carry the biggest numbers, and a gap here reads larger than the same handoff
measured per joint (RunStart to Run: 136 degrees on Darwin's hand here, 80 on the worst single joint). "29 of 58 over"
means 29 handoffs where some chain end jumps more than 30 degrees, not 29 broken clips; the runtime blend (Phase 1.1)
covers them meanwhile.

`tools/rigfix/add_clips.py ... --audit <models.json> <rig>` runs the audit on the model it writes and fails the same
way, so installing clips checks them in one step.

## The Frame Lab recorder's GIFs (`frames_to_gif.py`)

In a training match (you and a CPU dummy), press F7: the six scripted runs (dash dance, jab chain, run-turn-skid,
short hop forward air, hit-tumble-tech, ledge getup) are played and every frame saved to
`BrawlCircuit/Captures/MotionRuns/<fighter>/<run>/`, with `summary.txt` saying whether each run got where it meant to.
Then:

```powershell
python -I frames_to_gif.py ..\..\BrawlCircuit\Captures\MotionRuns
```

makes `<run>.gif` beside each folder (30 fps: half speed, every frame shown; `--fps`, `--scale` to change).

## A whole new set of clips at once (Darwin and Koko, 2026-12-22)

`darwin_gadgets.py` holds Darwin's bare-hand moves since 2026-12-27 (clips `Darwin_Gad_*`), on `darwin_moveset.py`'s poses. Its gadgets come from
`tools/fighters/darwin/gadgets.py`. Where they hit is set by hand in `darwin.json`: take only `models.json` from `apply_moveset.py` for them.

`koko_tricks.py` holds the moves that make Koko's stances two separate movesets (2026-12-27; clips `Koko_Rig_Arm_*` and `Koko_Trick_*`), on
`koko_moveset.py`'s poses. Its numbers come first, from `koko_tricks_data.py` (the clips are keyed on those frames); take only `models.json` from
`apply_moveset.py`. `gfly.r`, `gf.r`, `gu.r` in a pose send the blaster out of his hand through the air (his thrown forward tilt).

`darwin_moveset.py` and `koko_moveset.py` hold every clip of theirs (moves and states), written with `posekit.py`'s short
helpers. To change one and put it in the game, from `tools/anim` (`M` = `..\..\BrawlCircuit\Assets\StreamingAssets`):

1. `blender -b --python animate.py -- %M%\models\darwin.glb baked.glb darwin_moveset.py report.json` (`ANIM_ONLY=idle,air,jab1`
   bakes just those; for Koko, `duddud.glb` and `koko_moveset.py`).
2. One clip: `python ..\rigfix\add_clips.py %M%\models\darwin.glb baked.glb out.glb Darwin_Jab_1`. All of them:
   `python new_clips.py %M%\models\darwin.glb out.glb Darwin_ baked.glb`, which also throws every other clip out.
3. `python ease_snaps.py out.glb out2.glb darwin %M%\data` (or `duddud`) spreads one-frame flips of a limb or the tail over a few
   frames, leaving the poses on the frames that hit alone. Run it after 4 if the timings changed.
4. `python apply_moveset.py darwin darwin_moveset.py report.json %M%\data <out dir>` writes the fighter's JSON and
   `models.json`: clip names, timings, strides, hitboxes at the limb that hits, each move's `patch`.
   (`darwin_moveset.py` reads the live `darwin.json`; `BRAWL_DATA` points it at another copy.)

The older plans in `../rigfix/plans/` (`clip_fix.py`) are for the clips these replaced: running them on Darwin or Koko brings the
old set back.

Darwin's emote props (the bulb, the book) come from `..\props\darwin_emote_props.py`.

Koko (`docs/koko-moveset-2026-12-23-stances.md`) has two stances. Arm Stance: the backpack's arms hold his blasters. Hand Stance: both
blasters are in his own hands and the metal claws are free. The rules call it `recon` (Kaiser's goggles switch) with `"pose": "hands"`;
his Hand Stance moves are the `...H` ones, and any clip listed as `hands:<state or move>` is played instead of the plain one while he's in
it (`FighterView.Recon.cs`). In `koko_moveset.py`, `handed()` turns an Arm Stance clip into its Hand Stance one unless it has its own.
`koko_stances.py` wrote those rules into his JSON (once: it refuses to run on a file that already has them). His wrench is
a bone of its own on his belt: `ONBELT` / `INHAND` (`"clip.r"` 0 / 1) hand it over, drawn bigger while he holds it (`TOOL_BIG`).
`tail(..., curl=)` winds the end of his tail into its spiral (`TAIL_CURL`, degrees a bone). A finger list's `"across"` lays the thumb
over a closed fist, and `"sculpted"` closes a hand by the angles it was sculpted shut with (Darwin).

## The last step for Darwin, Koko and Echo: `supple.py` (2026-12-23)

    python tools/anim/supple.py <in.glb> <out.glb> <darwin|duddud|echo> BrawlCircuit/Assets/StreamingAssets/data

Their specs never bend the spine, and about half of their attacks froze for 5 or more frames after the hit (Kaiser: 4 of 24). This
shares the chest's bend with the spine and carries the body on after the last blow of an attack before it settles. Hit frames,
the clip's last frame, and hands and feet on the floor stay put. Run it once, on clips that haven't had it (it refuses otherwise): after new clips are
baked, start from the model at commit d9162a6, add the clips there, then run it. Frozen attacks went from 14 to 4 (Darwin),
20 to 8 (Koko) and 16 to 9 (Echo).

## The podium: trophy and clap (`podium.py`)

    python tools/anim/podium.py <StreamingAssets/models> <StreamingAssets/data/victories.json> [fighter...] [--preview <dir>]

Writes `<Name>_Trophy` (the raise), `<Name>_TrophyHold` (loop) and `<Name>_Clap` (loop) into all five fighters, their entries in
`victories.json` (clips, and where the trophy sits in the hand) and their `clap` state in `models.json`. `--preview` writes
copies with the trophy in hand and changes nothing in the game. **Run it last**: rebuilding a fighter (these tools, or
`tools/fighters/kit` for Kaiser and Grudge) drops these clips. Safe to run again.

Kaiser: raises it by the stem to attention, and salutes; claps stiffly and evenly. Grudge: gloats over it, thrusts it up in one
claw with the other thrown wide, and shakes it; claps grudgingly, unevenly, looking away.

## A change to a fighter's stance: `restance.py` (2026-12-25)

    python tools/anim/restance.py <old.glb> <new.glb> <out.glb> <idle clip> <bone,bone,...>

After a rebake of only the idle clip, this carries the change into the start and end of every other clip, so moves still begin and end
in the stance. It moves a limb only where it stood as in the old stance; strikes are left alone. Used for Darwin's calmer idle hands.

`darwin_gauntlets.py` and `koko_split.py` wrote the numbers of the 2026-12-27 moves (`docs/darwin-koko-moveset-2026-12-27.md`). They were each run once,
on the data as it was before; later tuning is in the JSON. Darwin's stances with gauntlets on are the states `g1:idle` and `g2:idle`.
