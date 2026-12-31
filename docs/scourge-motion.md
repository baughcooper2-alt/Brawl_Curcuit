# Scourge: motion brief

## What the developers asked for

On the character, from the request:

- "Maintain the expression seen in the photo. The idle animation should have the same stance, bobbing back and forth."
- "The tendrils on his face should have clean physics and flop naturally. The same goes for the flow of his clothing. Everything should feel very fluid."
- "His anchor will be a big part of his kit, and the physics of it will need to feel natural as well."
- "The tentacles behind him can be removed entirely ... they only come out on certain moves."

On movement, from his moveset document. Home: the anchor is in his hand. Away: it is out on its chain.

| | Home | Away |
|---|---|---|
| Walk | "Lopsided walk. The anchor sleeve hangs low and drags his shoulder down." | "Upright, hands behind his back. Glides forward as his tentacles slowly pull him forward" |
| Jog | "A trudge." | "A bouncing shuffle with all six leg tentacles used" |
| Sprint | "Anchor slung over his shoulder. Long skid to a stop." | "Holds his hat on his head with one tentacle, the rest flopping about. Faster than Home sprint" |

## Character

- Personality (inferred from the art and the emotes): grim, unhurried, contemptuous, stubborn, vain about his hat and his anchor.
- Archetype: the heavy pirate captain. Expected: slow, big single blows, shrugs things off.
- Where he departs from it: there are no bones in him. A stiff heavy moves in blocks. He moves in one long wave from the boots up.
- Body: long legs, narrow waist, wide shoulders, huge cuffs and hat. The anchor is as long as his leg, so it cannot hang straight down at arm's length: it leans, drags or gets carried.
- Attitude to fighting: a chore he is very good at. He never looks away from his enemy.

## How that becomes movement

| Trait | What you see | Where it shows most |
|---|---|---|
| The anchor outweighs his patience | It moves last and stops last. He goes to it, never the other way round. | Walk, trudge, skid, landing |
| A lifetime on deck | He stands as if the floor rolls: weight goes over one boot and comes back, never quite the same twice | Idle, walk |
| No bones | Hips go first, then waist, chest, neck; each is late by a few frames | Everything |
| Contempt | Head level and scowl fixed on the enemy while the body sways under it | Idle, walk, run |
| Stubborn | Hauls instead of adjusting his grip; no quick little corrections | Trudge, dash, skid |

- Leads with: the hips on his own, the anchor shoulder (his right) when loaded.
- Rhythm: a sea swell. Slow gather, heavy drop. He holds at the top and rushes the way down.
- Weight: sinks deep on the anchor side, shallow on the other. Takes longest of anyone to stop.
- Resting line: the key art's. Feet planted wide, spine leaning back, head pushed forward, chest turned to the enemy, anchor's point on the floor.
- What trails, stiffest first: feathers (they hardly sway), anchor, cuffs, coat skirt, face tendrils, sash. All of it is simulated (`kit/loose.py`, and the anchor's weight in `gear.py`).
- Signature habit: the anchor arrives first or last, never with him. It tows him into a jump, drags him down from it, lands before his boots do, and overruns him when he stops.
- Would never: bounce on his toes, scurry, flail, look at the floor, flip.

## Against the roster

| | Walk | Run | Jump | Landing |
|---|---|---|---|---|
| Darwin | Rolls on his knuckles | All fours, powerful | Springs from a crouch | Slams both fists |
| Koko | Light and springy | Scampers, guns out | Flips off recoil | Catches himself lightly |
| Kaiser | Measured patrol | Drops to all fours | Trained tuck and somersault | Absorbs it, back on guard |
| Grudge | Low scrappy scurry | Head down on all fours | Digs out of the ground | Claws first |
| **Scourge** | **Lists to one side and drags** | **Upright under cargo, one heavy step and one light** | **Heaves the anchor up and is towed after it** | **Anchor first, then folds down over it** |

## Clips (stage 2: movement samples, all Home)

| Clip | Intent and feeling | Start | Extreme | Settle | Frames | Source |
|---|---|---|---|---|---|---|
| Idle | A captain on a rolling deck, waiting for you to try something. Anchor's point stays where it stands and the shank rocks in his grip. | The art's pose | Weight forward over the front boot; then back on his heels | Three swells a loop, each a different size | 300, loop | dev (stance, bob); inferred (deck, planted anchor) |
| Walk | The anchor is winning. He lists to the right, and its point scrapes behind him. | Right boot lands, he drops onto it | Shoulder at its lowest, held | Heaves up and over onto a quick left step | 84, loop | dev; inferred (uneven step, scrape) |
| Jog | Trudge: hauling cargo up a beach. Bent into it, arm stretched out behind, surging with each step. | Knee up high | Boot stamps, whole weight on it | The anchor catches up in a jerk | 48, loop | dev ("a trudge"); inferred (haul) |
| InitialDash | Swings the anchor up onto his shoulder with his hips, and is already falling forwards. | Hips go, anchor left behind | Anchor passes over the top | Thuds onto the shoulder on the first stride | 13 | inferred |
| Sprint | A docker at full tilt. Bowed under the shank, free tentacle throwing itself forward for balance. | Push off | Long flight, coat streaming | Heavy landing on the right, light on the left | 22, loop | dev; inferred (uneven step) |
| Skid | He stops. The anchor does not: it goes over his shoulder, bites the deck in front and drags him up to it. | Heels in, thrown back | Arm hauled out straight, anchor in the floor ahead | Carried over his front boot, then sinks back into the stance | 50 | dev ("long skid"); inferred (anchor overruns) |
| JumpSquat | Sinks and winds the anchor back, then throws it upwards. | Deep, anchor low behind | Whole body one long line up through the arm | Boots are the last thing to leave | 20 (leaves the floor at 8) | inferred |
| Air | Towed. The anchor is above, he trails under it on a long slant, treading as if in water. | | | Slow sway | 84, loop | inferred |
| Fall | The anchor has turned over and is taking him down. Free tentacle streams upwards, coat opens like an octopus's mantle. | | | Slow sway | 84, loop | inferred |
| Land | Anchor thuds first, boots next, then he folds down over it. Shoves himself upright off the shank. | Anchor down, legs reaching | Folded, hat low, coat belling up | Hips rise first, head last | 36 | inferred |

## Clips (stage 3: the rest, Home and Away)

Two ideas run through all of it. **Home**, every blow is the anchor's: he only starts it, and has to go where it goes. **Away**, he is what he
always was underneath: no weight, no bones, all reach. The cloak tentacles come out for the moves the document gives them, for walking and
crawling Away, and never otherwise. "dev" marks what the document says; the rest is ours.

### Getting about

| Clip | Intent and feeling | Frames | Source |
|---|---|---|---|
| IdleFidget | Bored of you: two taps of the anchor's point on the deck, then the free tentacle sets his hat straight | 170 | inferred |
| Turn, DashTurn, RunTurn | The anchor swings wide as the counterweight and he comes round after it | 11, 11, 12 | inferred |
| CrouchDown, Crouch, CrouchUp | Folds down over the anchor till only the hat shows, one eye under the brim | 8, 100 loop, 8 | inferred |
| DoubleJump | A squid's pulse: gathers everything in, then snaps out long, coat clapping shut under him | 26 | inferred |
| FallSpecial | Hung from one shoulder by the weight, limp, head rolling | 36 loop | inferred |
| LandHard | The anchor hits so hard that he bounces off it | 22 | inferred |
| AirDodge | Curls himself round the anchor like an octopus round a rock | 49 | inferred |
| SpotDodge | No bones: pours back and sideways out of the blow, the anchor's point never leaving the floor | 26 | inferred |
| Roll, RollBack | A whirlpool: one low full turn on his heel, coat out flat, the anchor trailing round. Never a somersault | 30, 35 | inferred |
| Shield set | The anchor stood in front of him, shoulder behind it | 6, 70 loop, 11, 14 | inferred |
| ShieldBreak, Dizzy | Thrown up off his boots; then hangs on the anchor, hat over his eyes, tendrils slack | 40, 100 | inferred |
| Parry | Knocks it aside with the flat of the anchor, without looking impressed | 20 | inferred |
| **Away:** Idle | Upright, both arms loose and curling, weight drifting. Taller than Home | 200 loop | inferred |
| **Away:** Walk | "Upright, hands behind his back. Glides forward as his tentacles slowly pull him forward" | 96 loop | dev |
| **Away:** Jog | "A bouncing shuffle with all six leg tentacles used" | 36 loop | dev |
| **Away:** Sprint | "Holds his hat on his head with one tentacle, the rest flopping about" | 24 loop | dev |
| **Away:** Crawl | "Flat on his belly, arms and tentacles pull him forwards, one by one, some from over his head" | 96 loop | dev |

### Being hit, down, on a ledge

| Clip | Intent and feeling | Frames | Source |
|---|---|---|---|
| Hit, HitHeavy | Outraged, not hurt. The blow goes through him in a wave and the anchor holds him to the spot | 22, 30 | inferred |
| Launch, Tumble | The anchor goes one way and he goes the other, turning about it | 40, 44 loop | inferred |
| Thrown, Captured, CapturedHit, Stuck | Held by the collar he glares; struggling is all tentacle | 30, 48, 10, 50 | inferred |
| LieDown, Lie, LieFaceDown | Flat out, one arm still on the anchor | 26, 110, 110 | inferred |
| GetUp, GetUpDown, GetUpTrip | Hauls himself up the shank; front down, he shoves off the sleeve | 30 | inferred |
| Tech set | Slaps the floor with a tentacle and is up | 26, 40, 40 | inferred |
| Ledge set | The anchor hooks over the edge and he hangs off it. Caught, his weight goes on down after the grip has stopped, then swings him in under the lip. Trumped, the anchor drags him round once before he falls | 96, 12, 33, 49, 10, 30 | inferred from the ledge attack |
| GrabHold, Respawn | Collar in one tentacle at arm's length; on the platform he leans on the anchor | 40, 90 | dev (collar) |

### Attacks (Home / Away)

| Move | Home | Away | Source |
|---|---|---|---|
| Jab 1 | A backhand off the free tentacle, thrown from the hip like shooing a gull | same | dev |
| Jab 2 | The loaded sleeve: he shrugs the shoulder and the weight does it | the other tentacle | dev |
| Jab 3, rapid, finish | | one out of the cloak; then all six; then an uppercut that lifts him off his heels | dev |
| Dash attack | Shoulder in first with the anchor on it, then the anchor flung after them | a slide on his back, boots driving straight up | dev |
| Forward tilt | He does not move. A tentacle comes out of the coat and is gone | same | dev ("sneaky quick") |
| Up tilt | A lazy arm waved overhead, front to back | same | dev |
| Down tilt | One leg tentacle sweeps along the floor while he looks straight ahead | same | dev |
| Forward smash | Batter's stance; the swing goes right round, him with it, and he lets go | bends back till his hat nearly touches, then both arms come over | dev |
| Up smash | From his side, over, all the way to the other side; it pulls him onto his toes | hunched holding his belly, then opens: all four burst out | dev |
| Down smash | Dragged round once, throwing sparks | both arms slapped flat, either side | dev |
| Neutral air | A figure of eight round himself, body leaning against it each half | coat spinning, all tentacles out | dev |
| Forward air | Overhand: the anchor goes over and takes his head and chest down after it | a right hook, open tentacle | dev |
| Back air | Flintlock over the shoulder; he does not look; the kick throws him | same | dev |
| Up air | Slings it straight up, waits under it, catches it | a flick | dev |
| Down air | Drops it out of the sleeve as if he had forgotten it; then it reminds him | six stamping, like treading grapes | dev |
| Neutral special | Arm out dead straight, off hand gripping it; the shot shoves him back | hand over hand, leaning his weight on the chain | dev |
| Side special | Two turns overhead, then let go | both tentacles on the chain, feet leave the floor | dev |
| Up special | Throws it straight up and goes with it, stretched | flails everything down once | dev |
| Down special | Lifts it in both, holds, drives it in | arms open, waiting for it; caught, he turns with it | dev |
| Grab, dash grab, pivot grab | The free tentacle takes the collar, and curls | same | dev (collar); the other two are ours |
| Pummel | Anchor into the gut, slow | slaps, back and forth | dev |
| Throws | Forward: ours, off the anchor's swing. Back: over his shoulder. Up: tossed off both hands. Down: pinned, then he is above them on a jet of ink | same | dev but forward |
| Supers | ALL HANDS HEAVE: one great pull. KEELHAUL: under, over and back | | ours |
| Kraken | Tips his hat, steps backwards off the ship | | dev |
| Get-up attacks, ledge attack | As written: onto the mantle and six legs kick a ring; shoves off the sleeve; one annoyed sweep; hooks the edge and vaults up behind it | | dev |
| Emotes | As written | | dev |

## Feedback

- December 2026, model and rig: approved.
- December 2026, face tendrils, first version: rejected. "His face tentacles move way too fast for the movement of his head and body. They should have a soft weighty wobble to them as he moves."
- December 2026, face tendrils, second version: weight approved, life missing. Asked for movement through the whole tendril including the thick part near the face, waves that travel from base to tip, sections that react one after another, each tendril independent, and a gentle undulation that never freezes. Third version approved.
- December 2026, colours: more saturation, closer to the art. Approved after the change.
- December 2026, movement samples (Idle, Walk, Jog, InitialDash, Sprint, Skid, JumpSquat, Air, Fall, Land): approved, to be used as they are. The anchor flying over his head in the skid was ours, not asked for, and was approved with the rest.
- December 2026, the full moveset (stage 3): built on the ten approved samples unchanged. Waiting for feedback.
- December 2026, coat: the left side flung up and out (copied from the key art) was rejected. "It should remain down like the other side of him." Both sides now hang at rest and flare alike in a move.
- December 2026, sash and hat feathers: the sash must not cut through the coat; the feathers "flicker and flap quite a bit in game. Reduce their motion so they hardly sway." Both approved after the change. (The flicker was the simulation: a short, stiff chain on plain `stiff` springs shakes itself apart in a fast move. Use `hz` / `damp` for those.)
- Only the coat, sash and feathers of the installed clips were replaced for this, in all 159; everything else in them is as approved before.
- 30 December 2026, walk and run: "feel too fast". Three slower paces shown (15%, 27.5% and 40% slower legs and body, same ground speed and same clips: `walkStride` and `strideLength` in LocomotionSettings.asset, today's 1.1 and 1.3 divided by 0.85, 0.725 or 0.6, with `trailFoot` on, or his boots land twice a step). **B, 27.5% slower, chosen**: `strideLength` 1.793, `walkStride` 1.517, `trailFoot` on. Ground speed stays as it was.
- 30 December 2026, asked for: "a slow scraping vfx as he drags his anchor against the ground, and a very faint scraping noise". Both play only while the anchor's lowest point is really on the floor (`FighterView.AnchorDrag`), so they stop as he heaves it up between steps, and there is none in the sprint, where it is over his shoulder. Waiting for feedback.
