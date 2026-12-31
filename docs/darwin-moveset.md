# Darwin: the new moveset

> **2026-12-27: new bare-hand moves.** Every normal, smash, aerial, grab and throw he does with nothing on his hands is now an invention:
> see `darwin-moveset-plan-2026-12-27.md`. The tables below describe the older ones.

> **2026-12-22: every clip remade.** The owner asked for all of Darwin's animations to be scrapped and made again from
> `darwin-koko-moveset-2026-12-22.md`. The clips are now `Darwin_*`, posed from scratch in `tools/anim/darwin_moveset.py`;
> none of the older clips described below are in the model any more. Rules that changed with it: Exposed Cortex 1.3x with
> next to no extra hitstun, gauntlets 1.35x and 2 s a hand (an interrupted build is kept), up special lifts him as well as
> the rock, on the ground and in the air (then he falls helpless; he can grab a ledge), down throw plants the rival for a
> moment. Effects: `EffectsView.DarwinKoko.cs`.

> **2026-12-23: new model** (`tools/fighters/darwin`), the same clips fitted to it.

Darwin's moveset is being rebuilt around the Meshy model and its motion packs, one batch at a time. This file holds the
design (from the owner, 2026-12-18) and, per move, where it stands in the game.

**Archetype:** high-risk, high-reward mid-range controller and heavyweight.
**Strengths:** battlefield control, gadgets, anti-airs, high burst damage.
**Weaknesses:** large head hurtbox; vulnerable to aerials and overheads.

## 2026-12-19: the v3 model and animation pack (current)

The owner supplied a re-rigged Darwin (`Darwin_Fighter.fbx`: 40-bone `DarwinRig`, exposed brain with its own `Brain`
bone and scale curves) with 53 move clips, then `Darwin_BasicStates.fbx` with 21 state clips. Both are installed in
`models/darwin.glb` by `tools/rigfix/darwin_rig_v3.py` (bones renamed to the game's names; takes named
`Darwin_V3_<take>`). The live model's old Meshy-rig clips were retargeted onto the new rig as stand-ins for the
states the packs don't cover. The old rig's files are backed up, untracked, in `handoff/darwin/backup-meshy-rig-2026-12-18/`.

- **Moves on the v3 pack:** every jab, tilt, smash, aerial and special, the three grabs, pummel, the four throws (also
  the Gravity Slam throws), the three get-up moves, ledge attack, and up / side / down taunts (`Emote_Up`, `Emote_Right`
  with the laugh, `Emote_Down`). Charged moves play start + release joined into one clip (`Darwin_V3_Smash_F`,
  `Darwin_V3_Smash_U`, `Darwin_V3_Special_Neutral`). Impact fractions come from the pack's `HitboxOn` / release cues.
- **States on the v3 pack:** all of them now. The first 21 came with the basic states pack; the other 32 (jump start,
  land, double jump, helpless fall and land, idle fidget, ledge catch / jump / roll / pushed off, tumble, thrown, captured,
  grab hold, lying face up and face down, tech and both tech rolls, turn, skid, run start / turn, initial dash, dash
  turn, shield hit / break, parry, dizzy, stuck, respawn) came with `Darwin-32-Remaining-States.zip`, merged with
  `add_clips.py`. `Thrown_Up` is mapped as `thrownUp` but nothing picks it yet. The face-down lie sits about 59 mm low
  by design (it matches the face-down get-up); lift the visual model if it clips the floor.
- **Crawl, left taunt, get-ups:** crouched, the stick to the side crawls (`crawlSpeed`, clip `Crawl_Prone`); the d-pad's
  left is a fourth taunt button (`Btn.TauntLeft`, move `tauntLeft` = `Emote_Left`; fighters without one do their side
  taunt); the get-up picks `State_GetUp_Trip` after a trip, `State_GetUp_FaceDown` after landing on his front.
- **METER MODE rule (Rules screen, under SURGE SPEED):** CLASSIC keeps the amplified specials and the Circuit Breaker.
  SUPERS (on by default, with the Surge Meter): right trigger + A (`Btn.Super`; both bumpers and the keyboard's Surge key
  do the same) plays the best super the meter has filled and spends only its bars (3: the ultimate, 2: SUPER 2, 1:
  SUPER 1). The stick's direction doesn't matter. The combo break stays on both bumpers and takes the whole meter. The HUD chips then show the fighter's `supers.names`
  (Darwin: BRAINSTORM, MIND SLAM, PORTAL). It goes over the wire in online matches.
- **Supers (remade 2026-12-27, `Sim/Engine/Genius.cs`):** SUPER 1, BRAINSTORM: a storm cloud leaves his head, follows the nearest
  rival and strikes three times, stopping just before each strike. SUPER 2, MIND SLAM: a ring closes on every rival near him, and whoever
  is still inside is carried over and slammed. The old disc traps are gone.
- **Ultimate: PORTAL** (replaces Checkmate as his Circuit Breaker; Checkmate is kept on file as `breakerMate`): a portal
  five of his heights ahead catches whoever is there (frames 22-40) and cuts to the lair cutscene (`breakers.json`
  `darwin_lair`, 2.9 s, the owner's lair model `props/darwin_lair.glb` with its keyed lever, ray and explosion, the four
  shot cameras from its manifest), three ray hits, then a launch.
- **Banana gun:** neutral special is the chargeable laser; side special throws the gun (item `banana_gun`). Walk over it
  to pick it up (the pickup clip plays); broken on someone, it reappears at the stage centre 3 s later. Anyone can pick
  it up and throw it (the item rules). The held gun is fitted to his right hand from the fit data.
- **Rock volley:** ground up special; the rock pops about two of his heights up and breaks into shards where it lands.
  In the air up special is still the old levitation recovery (`uspecialAir`).
- **Gauntlets (since 2026-12-27: a one-second build, and a moveset of their own with one on and with two;
  see `darwin-koko-moveset-2026-12-27.md`, which replaces the times and numbers here):** down special builds the right gauntlet
  (shield calls it off), the next one the left; both on, it does nothing. Punches (`punch` moves: jabs, forward tilt, forward smash, dash attack, forward air, the rock punch) hit
  1.5x and wear the gauntlet; the fifth breaks it. The old counter / reflect down special is gone. While it builds, the
  workpiece (props/gauntlet_{r|l}_build.glb, its build clip played over the 5 s) sits between his hands; the finished
  gauntlet appears on his hand when it's on.
- **Neutral air:** a forcefield, frames 9-19 reflect shots and bounce melee attackers off; a second one within 96 frames
  is the plain neutral air.
- **Passives:** Eureka (a special or projectile hit is a stack, up to 3, each +10% speed and knockback on his next
  physical strike) and Exposed Cortex (a hit on the top fifth of him does 1.5x and 12 frames more hitlag).
- **Checks:** `Tests/Editor/DarwinKitChecks.cs` covers all of the above in the sim.
- **Palette skins are off** until their textures are remade for the new model's UVs; the glass dome is gone (the brain
  is bare and grows with its scale curves).

Status key: **live** = in the game with its own animation and data; **anim only** = clip exists, mechanics still the old
move's; **old** = still the old psychic move; **needs code** = the design needs sim features that don't exist yet.

## Passives

| Passive | Design | Status |
|---|---|---|
| Exposed Cortex | The brain is a permanent hurtbox on top of his head. A hit there deals 1.5x damage and causes brief static hitstun. | needs code (per-hurtbox damage multiplier and a stun on that hurtbox). The head hurtbox is already refitted to the Meshy brain. |
| Galvanized Mind | A Gadget or Psychic hit grants 1 Eureka stack (max 3). Each stack makes his next physical strike 10% faster and stronger. | needs code (stacks, move tags, speed and knockback scaling) |

## Grounded normals

| Move | Design | Status |
|---|---|---|
| Jab, Calculated Strikes | 3 hits: quick backhand, low gut punch, short uppercut that pushes away. | **live** (`tools/anim/darwin_meshy.py`, clip `Darwin_Jab1M`-`Darwin_Jab3M`): backhand on frame 5, gut punch on 6, uppercut on 9 |
| Dash attack, Knuckle-Slide | Low shoulder slide that ducks under high projectiles and keeps the brain safe. | **live** (`tools/anim/darwin_meshy.py`, clip `Darwin_DashAttackM`): shoulder-first slide, hits on frames 8-22. Ducking under projectiles needs a low hurtbox (code). |
| Forward smash, Biomechanical Haymaker | Heavy charged wind-up punch, massive horizontal knockback. | **live** (Meshy `Calcualted_Haymaker`, cut to `Darwin_M_FSmash`): strike on frame 14, total 66 |
| Up smash, Cranial Guard Burst | Armored forearms raised overhead and flexed outward; hits jumpers; blocks the brain's 1.5x. | **live** (Meshy `Cranial_Guard`, cut to `Darwin_M_USmash`): hits on frames 16-24, total 58. The brain block needs Exposed Cortex first. |
| Down smash, Tectonic Clap | Both fists slam the ground either side; small shockwave pops grounded foes up. | **live** (`tools/anim/darwin_meshy.py`, clip `Darwin_DSmashM`): fists into the floor in front and behind on frame 15, then a wider pop on 18-20; charge from frame 10 |

## Tilts

| Move | Design | Status |
|---|---|---|
| Forward tilt, Measured Hook | Quick mid-range cross punch; his safest poke. | **live** (`tools/anim/darwin_meshy.py`, clip `Darwin_FTiltM`): hook on frame 8 |
| Up tilt, Arcing Uppercut | Arm sweeps up in an arc overhead; fast anti-air. | **live** (`tools/anim/darwin_meshy.py`, clip `Darwin_UTiltM`): the fist sweeps up over his head, three boxes on frames 8-15 |
| Down tilt, Low Sweep | Heavy arm extended low to trip. | **live** (`tools/anim/darwin_meshy.py`, clip `Darwin_DTiltM`): low swipe on frame 6, trips |

## Grounded specials

| Move | Design | Status |
|---|---|---|
| Neutral special, Tesla Banana | Tap: a metallic banana thrown straight to zap and interrupt combos. Hold: lobbed onto the ground as a magnetic trap that briefly stuns anyone who steps near. | **live, tap only** (Meshy `Tesla_Banana__Tap_Throw_`, cut to `Darwin_M_NSpecial`; projectile `teslaBanana` thrown on frame 24, total 52). It replaces the old Gravity Slam command grab. Hold needs code: one move playing its tap or hold clip, plus a stun trap (the `Magnetic_Trap` clip is ready). The projectile is drawn as a yellow ring until a banana prop exists. |
| Side special, Gravity Gauntlet | Ground slam projecting an anti-gravity field in front; nearby foes float upward for 1.5 s. | **live, first pass** (Meshy `Gravity_Gauntlet`, cut to `Darwin_M_SSpecial`): a field hit on frames 34-40 that holds them still for 90 frames (the existing `hold`), then pops them up. A true upward float needs code. The old psyWave and reflect are gone from it. |
| Up special, Momentum Swing | Hard-light tether fired diagonally up to swing to ledges; attack mid-swing drops into a shield-breaking Meteor Slam. | old (levitation). The sim has a grappling-hook tether (`MoveDef.tether`); the slam cancel needs code. The clip lifts the model off the floor, which the game doesn't follow yet. |
| Down special, Synapse Surge | Temple tap and static pulse; timed against a hit (even on the brain), it nullifies damage, reflects projectiles and pushes attackers back. | **live** (Meshy `Synapse_Surge`, cut to `Darwin_M_DSpecial`): counter frames 8-28 (melee) and reflect frames 8-28 (projectiles), total 58 |

## Aerials

| Move | Design | Status |
|---|---|---|
| Neutral air, Gyro Guard | Tucks into a ball with a ring of electricity; protects the brain from all angles. | **live** (`tools/anim/darwin_meshy.py`, clip `Darwin_NAirM`): tucked ball, hits on frames 5-20. The electric ring is the Electric_Light hit effect; a ring drawn around him needs an effect. |
| Forward air, Double-Knuckle Drop | Both fists swing forward and down in a heavy arc; edge-guarding. | **live** (`tools/anim/darwin_meshy.py`, clip `Darwin_FAirM`): both fists over the head, then down in front on frame 14 |
| Back air, Pivot Kick | Both legs kick backward; horizontal launch; brain tilted away. | **live** (`tools/anim/darwin_meshy.py`, clip `Darwin_BAirM`): both feet back on frame 9 |
| Up air, Skull Shield Swipe | Forearms clap overhead; blocks the brain's 1.5x. | **live** (`tools/anim/darwin_meshy.py`, clip `Darwin_UAirM`): forearms clap overhead on frame 9. The brain block needs Exposed Cortex first. |
| Down air, Meteor Slam | Both fists straight down; spike. | **live** (`tools/anim/darwin_meshy.py`, clip `Darwin_DAirM`): a stall, then the plunge (the old drop events, kept) with both fists down on frame 15; spikes at 270 degrees |

## Air specials

| Move | Design | Status |
|---|---|---|
| Orbital Toss | Banana thrown down at 45 degrees while hovering, to trap landing zones. | needs code (separate air version of a special) |
| Zero-G Pulse | Mid-air anti-gravity burst in front, suspending Darwin and anyone hit. | needs code (separate air version) |
| Momentum Swing (air) | Tether to walls, ceilings or ledges; attack cancels into a diving slam. | needs code |
| Air Synapse Surge | Parry pulse in the air; slight upward hop on a successful block. | partly: the ground version works in the air; the hop needs code |

## Air tilts

Forward air tilt (Quick Jab), up air tilt (Static Flick) and down air tilt (Heel Poke) need a new input layer: the game
has no air tilts today.

## Ultimate: 1000 IQ Singularity

Startup with a shielded brain; Phase 1 pulls foes in mid-range into a singularity; Phase 2 is 2 s of ticking electric
damage with a trajectory reticle; Phase 3 is a leaping overhead slam that shatters the orb and launches everyone; the
floor stays magnetized (slowing) for 3 s. The 6 s Meshy clip `_1000_IQ_SIngularity` is in the model. The old Checkmate
is still his Circuit Breaker. The pull, ticks, slam and slowing floor need code.

## Animation and tooling notes

- The Meshy clips are in `darwin.glb` as `Meshy_<name>`, and the moves above play cut copies named `Darwin_M_<Move>`.
  The cuts take out Meshy's long still holds so the moves play near real time. See `MOVE_CUTS` in
  `tools/rigfix/meshy_swap.py`.
- Every other move is an old clip retargeted onto the Meshy rig. Their hitboxes were moved with the bones they sit on,
  because the Meshy arms are about two-thirds as long as the old model's. Boxes with no bone nearby (down smash, the
  far up air box, one getup box) were left where they were.
- The old psychic effects (palm orb, barrier dome, charge sphere, brain glow, psyWave hand) are off the five live moves.
- Meshy hit reactions (`Hit_Reaction` is the big blow-back) and the idle, walk, jog and run clips are in the model but
  not yet mapped to states.

## Stance, states and effects (2026-12-18)

- **Idle**: a new fight stance (`Darwin_IdleFight`): low, chest forward, fists up at chest height. No neck to speak of,
  so a guard any higher hides his face. A chest-pound fidget (`Darwin_IdleFidget`) replaces the palm trick.
- **Every shared state** (shield, dodges, rolls, hits, tech, crouch, the ledge, turn, skid, double jump, respawn and the
  rest, from `tools/anim/states_more.py`), plus jump squat, air, fall, land, hang, walk, slow walk, run, the initial dash
  and the dash-dance turn, are rebaked from the new stance. So they hand over to each other without the old
  hands-behind-the-back pose. Walk and run are a striding skip and a bounding charge with the guard kept up, keyed to
  cover the ground the game moves him. The Meshy walk and run clips (`Meshy_Darwin_Walk`, `Meshy_Darwin_Run...`)
  cover about 40% of his game speed, so they would skate or play 2.4 times too fast.
- **Effects**: the old violet psychic look is off (`EffectsView.DarwinPsyFx = false`): the levitation field and wisps,
  palm orbs, barrier dome, brain glow, psy sheets, smear arc and burst. All `fx` events are gone from his moves. His hits
  use the Unity effect presets (`Resources/BrawlCircuit/VfxPresets`) named in `hitfx.json`: Normal_Light, Normal_Medium
  and Normal_Heavy by weight for his punches, kicks and smashes, and Electric_Light and Electric_Heavy for his gadget
  moves (Tesla Banana, Synapse Surge, Gravity Gauntlet, the up special, nair's electric ball). The amplified side
  special's rings, still gameplay, are drawn electric blue instead of violet.
- **Still on the old animation**: grabs, throws, pummel, get-up and ledge attacks, the up special, the amplified specials,
  the burst and the Circuit Breaker. Also getting up from lying down, lie, grab hold and the up taunt.

## Shield and boots (2026-12-30, at the owner's request; these replace what is said above)

- **Side special, BANANA SHIELD** (the banana gun throw is gone). He fiddles with a projector and tosses it down; where it lands a tall
  wall of light stands. Rivals' shots come back off it as his. Blows and shots wear it down (20 of damage breaks it). Broken or lost,
  there is none for 4 seconds. Asked for while one is out or on its way back, he throws up his hands to the camera (`sspecialNo`).
- **Down special, two more builds.** After both gauntlets, a right and a left anti-gravity boot. Gauntlets still wear out after five
  punches; the boots stay until he is KO'd. With all four on, down special in the air turns him over and he falls upward: he hangs from the
  underside of a platform and walks along it, or stands out from its side. 6 seconds in all, back when he stands on the ground. Down special
  again, an attack or a jump turns them off.
- **Up special in the air** is now a punch straight down, facing the camera. On the ground it is as it was.
- The light bulbs over his head are gone; the brain on his panel still counts Eureka.
- **Ultimate, PORTAL:** 8.4 seconds, the same damage in all. The laboratory, the chair, the coils and the scene are made by
  `tools/fighters/darwin/lair.py`. Whoever is caught really sits in the chair, whatever their size (`FighterView.SceneSit.cs`).
- Rules: `Sim/Engine/Darwin.cs`. Drawing: `EffectsView.Darwin.cs`, `FighterView.Darwin.cs`.
