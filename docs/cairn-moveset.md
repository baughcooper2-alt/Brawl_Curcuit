# Tuga: Specimen 09

Named Cairn until 2026-12-28. His id and file names are still `cairn`, as Koko's are `duddud`.

The moveset, 2026-12-27, being added to the game. The moves are the owner's; frames, damage and costs are my first balance, to
tune in play.

**Where it stands.** In the game as a playable character: model and clips, stats, every move and rule (`Sim/Engine/Cairn.cs`, tested by
`CairnKitChecks.cs`), the computer player's data, crystals, faces, effects, sounds, the crystal bar on the HUD, portraits, icons and
select-screen art, menu lists, arcade rival (Darwin) and ending, trophy and clap clips, four colour skins and Champion. Looked at move by
move in Unity. Not judged yet: how he feels in the hands, and how he sounds.

**Settled while building.** The down smash, Bedrock Slam, shard and Booster spend crystal on use, hit or miss; the rest only when they
land. The forward smash pays a quarter of its 25 uncharged, all of it after a second's charge. A new stock starts with half a bar. Geode
also shortens the 3-second pause threefold. With an empty bar a shard still does 6. There is no one-bar super. Whoever he holds is
shown on their knees in their own crouch.

A failed experiment. Researchers tried to infuse a giant tortoise's shell and skin with diamond. It did not take: unstable
crystals now grow out of him and his shell has split. He is very grumpy about it.

**Archetype:** the slowest and hardest-hitting heavyweight. His hits are only average for their speed until he spends crystal
on them, so keeping the bar up is the game.

## The crystal bar

A bar of 0 to 100. The crystals on his shell, brow and braces grow and shrink with it.

- **Grows** 6 a second while he is not hit: empty to full in about 17 s.
- **A hit** knocks off 1 for every 1% it deals (at least 4, at most 20) and stops growth for 3 s.
- **Spending:** a move marked with a cost takes it when it lands, and does the bonus. With less than the cost he spends what is
  left for that share of the bonus; with none, he does the plain move. Shots and the recovery spend when they are used.
- **Look:** blue and green trails on swipes and brace hits, and shards flying off the contact. With an empty bar the trail is
  pale and nothing shatters, so both players can read what he has.

## Body

Slowest of the roster in every ground speed and in the air.

| | Tuga | Slowest today |
|---|---|---|
| Walk | 0.44 | 0.52 (Briggs, Scourge) |
| First dash | 1.32 | 1.45 (Darwin) |
| Run | 1.10 | 1.25 (Scourge) |
| Air speed | 0.90 | 0.96 (Briggs) |

Weight 118, one double jump, falls fast.

| Movement | What he does |
|---|---|
| Idle | The stance and scowl of the reference picture: feet planted, arms hanging wide, head low and forward. Shoulders heave; now and then he picks at a crystal and grumbles |
| Walk, jog, sprint | Heavy stomp; arms swing wider; head low, shoulders first |
| Dash start and stop | Shoves off one foot; skids on both heels |
| Turnaround | Head turns first, shell follows late |
| Crouch and crawl | Sinks halfway into his shell; drags along on his forearms |
| Jump and double jump | Grunting two-footed hop; a burst of light from the fissures |
| Fall, fast fall, landing | Legs spread; tucks in and drops like a stone; lands with a thud |
| Shield | Pulls into his shell, braces crossed over the opening |
| Roll, spot dodge, air dodge | Shell roll; head snaps in; full tuck |
| Ledge and get-up | Hangs by one hand, heaves up shell first; spins on his back to rise |
| Taunts | Cracks knuckles; sits down and glares; flicks a shard away |

## Moves

Damage is the base figure (1v1 matches add the game's x1.2). "Hits" is the first active frame. "Crystal" is what it costs and
what it adds.

| Move | What he does | Hits | Damage | Crystal |
|---|---|---|---|---|
| Jab 1 to 5 | Right hook, right brace backhand, left hook, left brace backhand, headbutt | 7 / 7 / 8 / 8 / 12 | 3 / 3 / 3 / 3 / 7 | Headbutt: 4 for +3 |
| Dash attack | Runs, turns his shell to them and leaps backward into them; lands, rolls over and spins up facing forward | 14 | 14, late 9 | |
| Forward tilt | Long straight punch, brace first | 13 | 13 | |
| Up tilt | Straight punch upward, facing the camera | 11 | 11 | |
| Down tilt | Bends low, arms crossed, and sweeps them out at the feet. Trips | 11 | 9 | |
| Forward smash | Winds his fist back to his shell as if to grab a crystal, then punches | 26 | 17, charged 22 | Up to 25 with the charge: up to +10 |
| Up smash | Faces the camera, both arms bent at his sides, then both fists straight up like pistons | 22 | 18, charged 24 | |
| Down smash | On all fours, ready to jump; leaps, flips and crashes down on his shell | 30 | 18, charged 24 | 15: shards burst round him, +7 and wider |
| Neutral air | Shell spin | 9 | 11, late 7 | |
| Forward air | Winds the hand nearer the camera up to his face (right fist facing right, left fist facing left), then a backhand swipe with the brace | 18 | 15 | 6 for +4 |
| Back air | Rump-first shell bump | 14 | 15 | |
| Up air | Arms crossed overhead, then scissored apart; the braces hit | 12 | 12 | 6 for +4 |
| Down air | Two-footed stomp, drops hard | 18 | 16 | |
| Grab, pummel | One arm pulls them to their knees; punches straight down into the face | 10 | 2.2 | |
| Forward throw | Uppercut, launching them up and away | 24 | 12 | |
| Back throw | Lifts them overhead and slams them onto his shell; they fly off behind him | 36 | 14 | |
| Up throw | Both hands on the collar, lifts his arms straight up | 24 | 10 | |
| Down throw | Jumps with them in hand, winds back slowly, slams them down fast | 46 | 13 | |
| **Neutral special: Geode** | Withdraws into his shell. The bar grows 3x as fast, hits on the shell knock nothing off, and hits up to 6% do not flinch him. Grabs drag him out | in on 14 | | Grows |
| **Side special: Shard Shot** | Rips crystal off his back and throws it; hold for a bigger chunk. Bounces once, shedding pieces: 40% smaller, 40% less damage. A small one shatters on the first bounce | throws on 24, full charge 64 | 6 to 22 | 8 to 33 with the charge |
| **Up special: Booster** | Tucks in and fires his back crystals under him. More crystal, more height; with none, a weak hop | 16 | 8 | Up to 30 |
| **Down special: Bedrock Slam** | Raises both fists and slams. The ground shakes in front and launches upward. Ignores shields. If the fists land on them they are knocked into the ground. In the air he drops fists first | 28 | fists 18, quake 12 | 15: the quake travels twice as far |

A shot is "small" under 16 of crystal; that is where it stops surviving its bounce.

Two readings to confirm: forward throw "up and back" is taken as up and away from Tuga, and forward tilt spends nothing, so
that he always has one free long poke.

## Meter

- **Tier 1, Full Plating** (2 of the 3 bars): crystals cover his whole body for 6 s. Hits dealing under 15% (as dealt, after
  the 1v1 bonus) do not flinch him. He still takes the damage, grabs still work, and no crystal is lost.
- **Tier 2, Circuit Breaker** (full meter): he roars, turns to the camera, falls to his knees, then drops to all fours with his
  shell up. Massive crystals grow on his back and he fires barrage after barrage from it. The player turns his back through 180
  degrees, slowly.

## Look

The reference is `handoff/cairn/cairn-turnaround.jpg`. The model follows it exactly.

- Very squat and wide. A tan shell of thick ridged scutes rises above and behind his head; its front lip hoods it.
- The shell is split open high on his left, plates pushed apart, glowing turquoise fissures running down. **09** is stenciled on
  the lowest center scute.
- Crystals fan out of the split: blue-violet at the base, turquoise, then green at the tips.
- Blue-grey scaled skin, wrinkled at neck, elbows, knees and ankles. Glowing cracks on both shoulders and both forearms.
- A tan chest plate with glowing fissures, dark stitches, and a few small shards in the fissures.
- Scuffed gunmetal braces with rivets and diamond-shaped crystals standing proud of the metal.
- Torn charcoal shorts, and a brown waist strap knotted on his left with two hanging ends.
- Heavy scowl, clear eyes, hooked tan beak, three small shards on his left brow, and a crack from there past the eye to the cheek.

- **Faces:** calm (the scowl), angry, hit, big hit, scared, smug, eyes shut, roar. Shard Shot squints, Bedrock Slam roars.
- **Loose parts:** the two hanging ends of his waist strap.
