# Maverick, the Pelican Bomber: moveset

BOMBING RUN (concept 2 of `maverick-concepts.md`) with the owner's changes of 2026-12-27. The owner approved model, sample animations and
the whole set one after the other; since 2026-12-28 he is in the game (`characters/maverick.json`, `Sim/Engine/Maverick.cs`). The picture: `handoff/maverick/maverick-turnaround.webp`.

**Owner** marks a move the owner described; the rest stands as it was in the concept. Damage and frames are first targets to tune in play (1v1
matches add the game's x1.2). Hits (f) are the first active frame at 60 fps.

**Archetype:** air-to-ground bomber. He stays above you, bombs the floor, and has to land to reload.

## The rule: payload and altitude

- The rack holds **four bombs**. They fall straight down, go off on contact and never lie around. A small ring on the ground shows where the
  next one will land, and both players can see it. The two big ones on his back are the last two to go.
- **He only reloads standing on solid ground,** one every 0.75 seconds. Moving does not stop it; being hit does.
- **Glide:** hold jump while falling to spread his wings, up to 1.5 seconds each time he leaves the ground. He can attack out of it.
- **Altitude:** moves marked **▲** hit harder the further he has dropped: +1% for every 4 units, up to +8%.
- **Blind spot:** little of his covers the space above him, and what does is slow.

**Strengths:** pressure from above, a strong dive, long recovery, hard to pin down.
**Weaknesses:** someone above him, light, weak on the ground, landings you can see coming, little to threaten with when the rack is dry.

| Weight | Run | Air speed | Extra jumps | Height |
|---|---|---|---|---|
| 90 | 1.42 | 1.22 | 2, and the glide | 20 |

**How he moves:** clumsy on land, graceful in the air. On the ground everything waddles and drags; the moment he leaves it the lines go long and
clean and his head goes still.

## Movement

| Slot | Move |
|---|---|
| Idle | Proposed, for the sample animations: he stands with his chest out, wings hanging, the pouch swaying a beat behind his breath. Then one fuse behind him spits a spark. His eyes slide back to it. He reaches over his shoulder, pinches it out without turning round, and settles into the smirk again |
| Walk | A waddle, the crate too heavy for him, one wing out for balance |
| Jog | Flat-footed slapping run, crate bouncing out of time |
| Sprint | A take-off run: neck stretched, wings half open, feet nearly leaving the floor |
| Crawl | **Owner: none.** He crouches, and does not move while he does |
| Dodge roll | Runs two steps and tumbles like a bad landing |
| Air dodge | A crisp barrel roll. The one tidy thing he does |

## Ground attacks

| Slot | Move | Numbers | Source |
|---|---|---|---|
| Jab 1 | **Peck** | f4, 2% | |
| Jab 2 | **Peck Peck**, into the rapid jab | f4, 2% | |
| Jab 3 | None | | |
| Rapid jab | **Woodpecker**: a blur of beak | 0.6% a hit | |
| Rapid jab finisher | **Prop Wash**: one great flap of both wings | 4%, big push | |
| Dash attack | **Runway**: flat headlong dive that ends rising off the ground; he can jump out of the end | f8, 8% | |
| Forward tilt | **Bill Swing** | f8, 7% | |
| Up tilt | **Snap**: he looks straight up, opens his jaw wide, then snaps it shut | f9, 8% on the snap | **Owner** |
| Down tilt | **Webbed Slap** | f7, 5%, pops them up | |
| Forward smash | **Short Fuse**: holds the dynamite out in front of him while its fuse slowly burns down (the charge). Let go and it explodes, shoving him back | f19, 16%, charged 22% | **Owner** |
| Up smash | **Flak**: three small bursts in a widening cone | f16, 3 x 3% then 7% | |
| Down smash | **Clear the Deck**: slams both wings down, wind rolls out each way. **He faces the camera for it**, not left or right | f11, 11%, both sides | **Owner** (facing) |

A forward smash held until the fuse is gone goes off by itself.

## Air attacks

| Slot | Move | Numbers | Source |
|---|---|---|---|
| Neutral air | **Barrel Roll** | f6, 8%, late 5% | |
| Forward air | **Strafe**: wing edge first, body flat | f10, 10% | |
| Back air | **Air Brake**: turns round, comes upright for a moment and claps his wings together, then turns back the way he was going and carries on, keeping his speed | f11, 13% | **Owner** |
| Up air | **Backstroke**: lies flat on his back in the air and slaps his wings together above him, mouth open | f11, 9% | **Owner** |
| Down air | **Heel Drop** ▲: both feet, wings up | f15, 10%, up to 18% | |

## Specials

| Slot | Move | Details | Source |
|---|---|---|---|
| Neutral special | **Bomb Toss** | In the air, drops a bomb straight down: f10, 7%, keeps his drift. Hold for the whole rack, one every 8 frames. On the ground, a short overhand lob, f18, 9%. Dry, he shakes the crate and a feather falls out | |
| Side special, air | **Banking Run** | A **very quick** swoop down and back up: f8, 10%, the whole U in about 26 frames, so it covers ground faster than running does. Press special again to let go of a bomb at any point on the curve | **Owner** (speed) |
| Side special, ground | **Backblast** | He faces **away** from the direction pressed, sets off a stick of dynamite on his own chest and is blasted, back first, the way the player pressed. f14. **He takes 5%.** Anyone he hits, or caught in the blast, takes 18%. Then he is slow to get up: about 45 frames | **Owner** |
| Up special | **Downdraft** | One enormous flap sends him high into the air: f9. Under him, out to short and middle range, the gust drives fighters **down**: 5% close, wind alone further out | **Owner** |
| Down special | **Pelican Dive** ▲ | Folds his wings and drops at a steep angle, steerable a little. f18, 11%, up to 19%. Uses one bomb if he has one: it goes off where he lands, 6% more. A miss buries his beak in the floor for 34 frames. On the ground, he hops up first | |

## Grabs and throws

| Slot | Move | Numbers | Source |
|---|---|---|---|
| Standing grab | **Talons**: takes them round the body with his feet, the toes gripping in like a hawk's | f8 | **Owner** |
| Dash grab | A talon swoop just off the floor | f10 | |
| Pivot grab | Flutters round and drops on them | f10 | |
| Pummel | Pecks, his wings spread way out | 1.2% | **Owner** |
| Forward throw | Kicks out with both legs, sending them straight away | 8% | **Owner** |
| Back throw | Flies a loop with them held and lets go at the top, sending them back | 10% | **Owner** |
| Up throw | Reaches over his back for a bomb and sets it at their feet. It goes off and sends them up | 9% | **Owner** |
| Down throw | Hops up and drops them, with a bomb after them. It goes off **while they are still falling**, drives them down faster and bounces them high off the ground | 4 + 6% | **Owner** |

The two bomb throws always have a bomb; they spend one from the rack if there is one.

## Get-ups and ledge

| Slot | Move | Numbers |
|---|---|---|
| Get-up attack, face-up | Kicks the air, both feet, both ways | 6%, both sides |
| Get-up attack, face-down | Beats his wings flat on the floor until he is upright | 6%, both sides |
| Get-up attack after tripping | Falls over a second time, on purpose, onto them | 5% |
| Ledge attack | Hovers up past the edge and swoops in feet first | 8% |

## Meter

**Owner: two tiers only.** There is no level 1 super; one bar alone does nothing.

| Tier | Move |
|---|---|
| Super (2 of the 3 bars) | **CARPET ROLLOUT.** He leaves the top of the screen and a line of target rings runs across the stage. He crosses it dropping eight bombs, two at a time, **11.5% each** (**owner**: 8% more a bomb than the concept's 3.5%). The gaps between the rings are safe |
| Final Smash (3 bars) | **WARHEAD**, below |

### Final Smash (owner)

**The catch.** It starts with his up special's motion: both wings slap down, one on either side of him. If that hits an opponent he launches himself
high off the top of the screen and the scene begins. In the air there is a gust of wind under him as well, and that catches them too.

**The scene.**

1. A windy sky above the clouds. The camera shakes softly and lightly.
2. Maverick comes up through the clouds, wings spread, goggles down over his eyes. He rises and comes forward, closer to the camera. On his back, in
   place of the small bombs, he carries the warhead of a giant atomic bomb (owner, 2026-12-28: it used to be in his pouch). As he soars he tilts
   slowly from side to side, and it slides a little after him each way.
3. After a few seconds he rolls over, and as he turns the bomb falls off his back.
4. The camera follows the bomb down through the clouds, then speeds up past it to the stage, close enough to see the opponents well.
5. They look from side to side for him. A small shadow appears where they stand. A light, high whistle starts and grows louder and lower.
6. The shadow slowly gets larger and larger until they look straight up. They see it, and they look surprised.
7. Cut to the Earth from far away, floating in space. At its top left a mushroom cloud grows outward from the ground.

## Emotes

| Slot | Emote |
|---|---|
| Up | Licks a feather, tests the wind, nods as if that meant something |
| Down | Sits on the crate and rides an imaginary cockpit, engine noises and all |
| Right | Pilot's salute, pulls the goggles down, thumbs up |
| Left | Unrolls a map, turns it round, turns it round again, eats it |

## Effects (owner)

- Swiping attacks leave **white** trails and particles, and their contact effects are white too.
- Explosions look like explosions: yellow and orange cores in purple-grey smoke, as on the sheet.

## What the moves ask of the rig

| Moves | What he needs |
|---|---|
| Up tilt, up air, laugh | A jaw that opens very wide on a deep pouch, with a tongue; a neck that bends straight up |
| Final Smash | A crate that can carry a warhead, its two small bombs put away |
| Glide, flaps, up and back air, Final Smash | Wings that open from hands to a full fan and close again, both wings able to meet above and in front of him |
| Pecks | Two neck bones, so the head can shoot out |
| Grabs, throws, down air | Toes that grip, and legs that reach in front of him |
| Forward smash, ground side special | Each stick of dynamite on his vest on a bone of its own |
| Neutral special, up throw | The two bombs on bones of their own, arms that reach over his shoulders |
| Right emote, Final Smash | Goggles that slide down over his eyes |
| Everything | Loose parts: pouch, crest, tail, goggle strap ends, dynamite, fuses, crate |

## What the engine needs

Already there: hovering, extra jumps, falling shots, bursts, wind. New: reloading on the ground, damage by distance fallen, the target ring.
**Biggest risk:** he is dull to fight if he never comes down. The rack of four, the glide limit and reloading only on the ground are the guards;
do not loosen them first when tuning.
