# Tuga: motion brief

Named Cairn until 2026-12-28. His id and file names are still `cairn`, as Koko's are `duddud`.

His moves: `docs/cairn-moveset.md`. **dev** = the owner said it; **inf** = inferred here, open to correction.

## What the developers asked for
- "Maintain the expression seen in the photo. The idle animation should have the same stance." (dev)
- "He will be the slowest character in the game so far. Most of his attacks should have longer start up times and higher damage." (dev)
- "He is a failed experiment. Researchers tried infusing his shell and skin with diamonds but it didnt work well." Grumpy. (dev)
- "Foresee the idea of him hiding within his shell." (dev; the pose is in the reference sheet, bottom left: squat, braces crossed, eyes over them)
- "Keep all added features subtle." (dev, on the model; kept here for shakes, shivers and glows)
- Landing out of the dash attack he "gracefully rolls over back to his feet". (dev: heavy, but he knows his own body)

## Character
- Personality: sour, stubborn, tired of all this, proud of being immovable. (inf)
- Archetype: the slowest, hardest-hitting heavyweight. Expected: sinks deep, starts late, stops late.
- Where he departs from it: he is a tortoise. The neck goes in and out, and the head and the shell do not move with the body or with each other.
- Body: as wide as he is tall. Short legs like pillars, long heavy forearms in steel, a head carried low in front. The shell is the heaviest thing on him.
- Attitude to fighting: a chore that somebody else has caused. He never hurries and never celebrates with his whole body.

## How that becomes movement
| Trait | What you see | Where it shows most |
|---|---|---|
| **Head first** | The head reaches out ahead and stays put while the body hauls itself up under it | walk, crawl, turn, getting up |
| **Shell last** | The shell lands on him a beat after he lands: two thuds, not one | jump, landing, every stomp |
| The neck says how he feels | In when he braces or is annoyed, out when he strains or glares | jump, landing, hits, shield |
| Everything is a chore | Breath goes in slowly and is dropped all at once, like a sigh | idle, crouch |
| The crystals hurt | They sting when he picks at them; a burst from the split shoves him, he did not ask for it | fidget, double jump |

- Leads with: the head (low, forward), then the hips. The braces swing in after them. The shell is last.
- Rhythm: long gather, sudden drop, two-part settle.
- Weight: the deepest sink on the roster for a plain landing; the shell comes down 3 to 5 frames after the feet.
- Resting line: the reference's. Feet planted, arms hanging wide, head low and forward. It is square on, on purpose (dev); the life is in the
  breath and in his weight, never even on both feet.
- What trails: shell (heavy, one bounce), tail tip, strap ends (the game swings those).
- Signature habit: after anything heavy his head has been knocked into his collar. It comes back out last, annoyed.
- Would never: bounce on his toes, somersault for show, lift his chin at anyone, wave his arms for balance.

## Against the roster
| | Walk | Crawl | Jump | Landing |
|---|---|---|---|---|
| Darwin | Rolls on his knuckles | On his knuckles | Springs from a crouch | Slams both fists |
| Briggs | Arms swaying, claws in front | Fast and happy, a mole near the ground | Hauled up by the claws | Wide squat, hips haul him up |
| Grudge | Swaggers, shoulders rolling | Claws dig and flick | Bursts up, somersaults | Claws first |
| Kroakus | Silent, toe first, level | Low glide | The legs snap out straight | Light, two frames |
| Scourge | Lists to one side and drags | | Towed up by the anchor | Anchor first |
| Finn | Rolls in little hops | | Belly first | On his belly, bounces |
| **Tuga** | **Head goes, body catches up, foot comes down like a post** | **Shell rocking over his forearms, belly dropped on the floor each pull** | **Head ducks in, one shove, paddles like a lifted tortoise** | **Feet, then the shell, then the head comes out** |

## Clips (stage 1: movement)
Speeds are for the game's numbers in the moveset. The walk plays by ground covered, so its feet cannot slide.

| Clip | Intent and feeling | Start | Extreme | Settle | Frames | Source |
|---|---|---|---|---|---|---|
| Idle | The reference stance, breathing. Waiting for you to go away. | the reference | shoulders heaved up, head sunk between them | dropped in one sigh; the second one ends in a grumble (small head shake) | 312, loop | dev (stance, scowl), inf (breath) |
| IdleFidget | Picks at the crystal on his brow. It stings. | left hand comes up, slowly | head jerks into the collar | glares at the finger, shakes his head, back to it | 214 | dev (moveset), inf (which crystal) |
| Walk | A slow stomp. | head reaches | the foot drops, all of him drops with it | the shell arrives | 52, loop | dev |
| Stomp (full-speed walk) | The same, bent into it: shoulders first, braces swinging wide. | | | | 29, loop | dev |
| CrouchDown, Crouch, CrouchUp | Half into his shell, down on his forearms. Gets up rear first, like the animal. | | belly on the floor | one breath lifts the whole shell | 10, 156 loop, 13 | dev |
| Crawl | Hauls himself along on his forearms. | one arm swings out and over | the pull: he rises on it | belly drops, shell rocks to the other side | 46, loop | dev |
| JumpSquat | A grunting two-footed hop. | head and shoulders drop into the shell | one shove; neck and legs at full stretch, braces pushed down | the shell catches up | 20 (off the floor at 8.4) | dev |
| Air | Off the ground and not happy about it: paddles slowly. | | | | 72, loop | inf |
| DoubleJump | Pulls in; light bursts out of the split and kicks him up and over to the right. | snapped shut | flung open, off balance | rights himself | 30 | dev (burst of light), inf (the kick) |
| Fall | Belly down, limbs spread, braced for it. The shell rides up off his back. | | | | 58, loop | dev (legs spread) |
| FastFall | Everything in. A stone. | | | | 26, loop | dev |
| Land | Feet. Shell. Then the head. | | knees gone, head jammed into the collar | the head comes back out, one short shake | 38 | dev (thud), inf |

For the game, when he goes in (1 m = 20.2 units if he stands 22 high): full walk 1.24 m/s = .418 units a frame, slow walk .478 m/s = .161,
`crawlSpeed` .184 (the crawl plays in real time, so this one has to match), `fullLanding: true` so the whole landing plays when he stands still.

## Clips (stage 2: the moveset and the rest of the movement)
Frames and damage: `tools/fighters/cairn/moves.py`. What the owner asked each move to be is in `docs/cairn-moveset.md`; the last column says what was added to it here.

How a blow is built (inf): he snaps most of the way into the wind-up in two frames, head first, so the button is answered at once, and then creeps the rest.
The hips go first, the arm last, and the head is jammed into the collar as it lands, so the fist is always the farthest thing out. Afterwards the hips are back
first and the head last.

| Clip | The frame that has to read | Added here |
|---|---|---|
| Jab 1 to 4 | Hook across; brace straight out, knuckles up. Right, right, left, left | He walks into the left pair |
| Jab 5 | The whole of him tipped onto his skull, both arms thrown back | The neck is loaded: in, then out |
| Dash attack | Dome and crystals leading, limbs left behind | He turns one way all through, so the 09 comes round as he gets up |
| Forward tilt | One long line from the back foot to the fist | |
| Up tilt, up smash | Square to the camera; fists straight over his shoulders | Comes down after his fists, into a squat |
| Down tilt | Braces flat along the floor, belly almost on it | |
| Forward smash | Wind-up: the hand back over his shoulder on the crystals. Hit: the longest lunge he has | The other hand sights along the punch |
| Down smash | On his back in the middle of the burst, limbs in the air | He rocks before he can get up |
| Neutral air | A leaning top, crystals outermost | |
| Forward air | Brace out in front, wound up from his face | Mirrored clip for facing left, so it is always the hand near the camera |
| Back air | Folded like a shut knife, dome first | |
| Up air | The V as the braces come apart | |
| Down air | Legs locked out, arms dragged up | |
| Grab, pummel | One hand holds them down; the other is always cocked | |
| Throws | Uppercut under the chin; bent double with them on the crystals; both arms straight up; hanging in the air with them wound right back | Back throw: the shell bucks them off |
| Geode | The reference sheet's hiding pose | His eyes go one way, then the other; a shrug as something grows |
| Shard Shot | Bent double, hand on the big crystal, hauling against himself | It snaps and he staggers before he throws |
| Booster | Rocks back until the crystals point at the floor | |
| Falling helpless | On his back, paddling | The tortoise joke; he does not find it funny |
| Bedrock Slam | As tall as he gets; then both fists in the floor in front of his face | |
| Full Plating | Shut tight, shaking; then burst open | |
| Circuit Breaker | Roar with both arms up; knees; hands; three heaves, bigger each time | At the far ends of his aim he lies on the edge of his shell |
| Sprint, dash, skid, turns | Shoulders first; both heels in, fists dragged on ahead by their own weight; head round before the rest of him | The shell shunts him on after he has stopped |
| Shield, parry | Geode's pose on his feet; both braces shoved into it | |
| Spot dodge, rolls, air dodge | Head in and shell turned to it; over like a boulder; full tuck | |
| Ledge | One hand, all that weight | He hauls himself clear of the edge, then goes over it like a boulder |
| Hits | Head first, then the lid lands on him | From above, his head goes right into the collar |
| Knocked away, down | Shell first; on the floor he is a bowl and rocks | Gets up by spinning on the dome |
| Taunts | Knuckles, then neck; sits with his arms folded, one foot tapping; picks a splinter off his own brace, looks at it, flicks it away | |

`check_motion.py` still flags 26 of 120, on purpose: symmetrical because the owner asked for both arms (up smash, up air) or because it is a drop on both feet
or both fists (down air, Bedrock Slam in the air); all at once because he is one shell falling or landing (down smash, down throw, get-up spin, landings);
a slow start because nothing is being answered (taunts, the end of Circuit Breaker).
Two rules sit in `gear.py` for every clip: his tail lies on the floor and never through it, and a hand can't fold back over the end of a brace.

For the game, when he goes in: whoever he grabs needs a kneeling pose; `ledgeHang` is 7.3 ahead and 19.0 up; the crystals and what they cost are in
`tools/fighters/cairn/effects.py` and `moves.py`; `BreakerAim` is held at his aim, not played.

## Faces (inferred unless marked)
The scowl of the reference is his calm face (dev). He never smiles with his eyes.

| When | Face |
|---|---|
| Standing, walking | the reference's scowl (dev) |
| Take-off, heaving, charging | brows down, beak clenched |
| Falling | eyes narrowed, beak shut tight |
| Landing, small hits | one long blink |
| Big hits | beak open, brows up in the middle: pain, not anger |
| Hiding in his shell | only the glare |
| Shard Shot | one eye squints down the throw |
| Bedrock Slam, Circuit Breaker | a full roar |
| Taunts, win | smug: one brow up, beak shut |
| Headbutt, dash attack, down smash | eyes screwed shut on the hit: his own blow rattles his skull |
| Forward smash | one eye sights along the punch, then a roar |
| Holding someone, pummel, down throw | bored: lids half down |
| Thrown, on his back, falling helpless | furious, beak open |
| Picking off a splinter | one eye closed, then disgust |

Clip by clip, in the game's own parts: `tools/fighters/cairn/faces.py`.

## Loose parts
The two hanging ends of his waist strap (`cloth_strap_a`, `cloth_strap_b`) move by themselves in the game. The clips leave them alone.

## The podium
`tools/anim/podium.py` (run it again after every rebuilt model). Trophy: hauls it up one-handed from beside him, one curt thrust with a shout,
then lets it drop to his shoulder and looks away. Clap, when he lost: slow, with one late clap at the end. Both inferred.

## Feedback
- 2026-12-27, model: **approved**.
- 2026-12-27, movement clips (idle, fidget, walks, crouch, crawl, jump set): **approved**. Next: the full moveset and the remaining movement. He stays out of the game until that is approved too.
- 2026-12-27, full moveset and remaining movement: **approved**. He goes into the game as a playable character with the model as it is (no slimming down).
- 2026-12-28, in the game (my own look, not the owner's): held foes shown on their knees; swipe trails kept thin on short blows and left off body
  blows; Geode, Full Plating and the untouchable tint toned down so his shell keeps its colour; the ultimate's crystals grown by about 40%.
- 2026-12-28: the owner agreed to bigger runs for the heavy fighters. Longer reach, more bob and lean, a much bigger arm swing in the sprint, dash, dash turn and running turn. Same speed and cycle. A higher foot lift was tried and dropped: the shin snapped. Awaiting the verdict.
