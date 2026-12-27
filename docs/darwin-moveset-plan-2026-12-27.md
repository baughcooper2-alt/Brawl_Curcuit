# Darwin's bare-hand moves

Status: approved ("Build all 18") and built on 2026-12-27. Awaiting the owner's play-test.

Where things are: numbers in `data/characters/darwin.json`; poses in `tools/anim/darwin_gadgets.py`; gadget models and their own clips in
`tools/fighters/darwin/gadgets.py`; fire, sparks and the psychic hand in `EffectsView.Gadgets.cs`; the opening dome in `FighterView.Dome.cs`;
checks in `DarwinKitChecks.GadgetMoves`. The clips are named `Darwin_Gad_*`: the old ones stay for the moves that still use them (his throws with
the gun in hand, breaker and amplified moves).

In 504 fights between level 9 computers he won 57%, against 58% for the old moves.

The owner's feedback: Darwin feels incomplete, and his moves feel lame beside everyone else's. The newer fighters have
something of their own on nearly every move. Darwin's normals and throws are plain swings with no gadget, effect or
second part. The idea: he is a genius in a gorilla's body, so every move is an invention, his brain, or both.

| Move | Now | Proposed |
|---|---|---|
| Jab | Three punches | Two punches, then a brain pulse that pops them away |
| Dash attack | Shoulder bump | Jetpack Misfire: a homemade rocket drags him in headfirst |
| Forward tilt | Overhead slap | Giant wrench swing; press again for a second swing |
| Up tilt | Arm sweep | A tesla coil springs out of his dome and zaps above him |
| Down tilt | Low poke | Slides a banana peel out; it trips them |
| Forward smash | Double fist | Rocket Hammer: a huge hammer; charging lights its rocket |
| Up smash | Uppercut | Brain Geyser: the dome opens and a psychic blast goes straight up |
| Down smash | Ground pound | The same pound, and floor slabs burst up on both sides |
| Neutral air | Forcefield | The forcefield, which now bursts at the end |
| Forward air | Double fist | Pulls a boulder from nowhere and smashes it over them |
| Back air | Kick | Rocket boot kick |
| Up air | Swipe | Propeller spin: several hits and a small lift |
| Down air | Stomp | Rides a giant iron weight down; it cracks the floor |
| Grab | Arm grab | A psychic hand that reaches further |
| Forward throw | Toss | Loads them in a cannon and fires them |
| Back throw | Toss | Drops them through a portal; they fly out behind him |
| Up throw | Toss | Straps them to a rocket that takes off and explodes |
| Down throw | Slam | Shocks them in his invention chair; they bounce up for a combo |

Kept: his four specials, Brainstorm, Mind Slam, the Portal, and both gauntlet sets.
