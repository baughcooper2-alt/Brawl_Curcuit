# Briggs: motion brief

His moves, word for word from the owner: `docs/briggs-moveset.md`. Read the row there before keying a clip. His look: `handoff/briggs/briggs-turnaround.webp`.
**dev** = the owner said it; **inf** = inferred here, open to correction.

## What the developers asked for
- "Heavyweight grappler / underground ambush specialist." (dev)
- "his run will cause the slight shaking of the arena [to show how heavy he is]". (dev)
- "Stands slightly hunched with his enormous digging claws hanging forward." (dev)
- He carries people in his rock backpack, their legs kicking out of the top, and walks, jogs and jumps with them. (dev)
- His helmet and backpack shake, tilt and shift with him in turns, hits, dizziness, defeat and the respawn. (dev)

## Character
- Hard worker, loves his job: digging, blasting and finding shiny things delight him. Cocky half smile, never angry for long. (inf, from the picture's smirk and the taunts)
- Heavy but not slow-witted: he plans a job, then puts all his weight into it. (inf)
- Archetype: the grappler. Departure: he is a **miner at work**. Every attack is a job done with a tool: rake, shovel, drill, rail, dynamite, cart. (inf)
- Body: as wide as he is tall, short bowed legs in huge boots, no neck, forearms and claws that weigh more than his legs, and a crate of rock on his back that pulls him backwards.

## How that becomes movement
| Trait | What you see | Where |
|---|---|---|
| Heavy arms | The claws drag behind the body, arrive last and carry on past; they swing like buckets on ropes. He never flicks them | all |
| Crate on his back | The hips push forward to balance it. When he stops the crate arrives late and shoves him one more small step | turn, stop, landings, back air |
| Worker | He braces before he heaves: feet wide, weight down, then hips up and through | smashes, up tilt, throws |
| Digger | Hands turn outward like a mole's, palms back. Close to the ground he is suddenly fast and happy | crouch, crawl, burrow, down tilt |
| Enjoys it | The smile grows with the size of the bang | up smash, detonator, victories |

- Leads with: the hips and the crate, then a shoulder. The claw comes last. Weight: the heaviest; four to six frames to stop. Recovery: he drops into a wide squat and hauls himself up by the hips.
- Trails: the crate and its rocks (`pack`, `ore`), the helmet (`helmet`), the neckerchief (game cloth).
- Would never: stand on one foot for style, strike with a straight thin arm, spin on his toes, hold perfectly still.
- Signature: after a big blow he shrugs the crate back up onto his shoulders.

## Against the roster
Darwin: knuckles, big arcs from the shoulder, roars -> Briggs rakes and scoops from the hips, grunts and grins. Koko: bouncy. Kaiser: upright, square. Grudge: also claws, but rakes fast, overshoots, off balance ->
Briggs's claws are shovels: one wide load, wrist turned out, feet planted. Echo: hangs and glides. Kroakus: straight lines and still holds -> Briggs round paths and late weight.
Jump: only he throws both claws up to lift himself. Double jump: a slow round somersault with the crate swinging him over. Landing: only he sinks wide and the crate bumps him after. Dodge: only he goes into a hole. Run: a low ram with both claws tucked back.

## Clips
Frames are in `tools/fighters/briggs/moves.py`.

| Clip | Wind-up / start | Impact / extreme | Follow-through | Source |
|---|---|---|---|---|
| Idle | hunched, claws hanging in front, feet wide | breath lifts the crate; a claw taps | loop | dev |
| Walk / jog / run | heavy steps, arms swaying / leaning, forearms pumping / low, claws tucked back | the floor shakes under the run | loop | dev |
| Walk backward | claws up in front, small careful steps | | loop | dev |
| Jab 1 / 2 / 3 | claw by the ear | swipe across / swipe with the other / both claws driven in together | arms cross and hang | dev |
| Dash attack | shoulder drops | shoulder first, crate behind it | stumbles on, two steps | dev |
| Forward tilt | claw out behind | flat sweep, arm long | claw swings past, body turns after it | dev |
| Up tilt | claw on the floor by the back foot | scooped up over his head | weight goes up on the back foot, sits back down | dev |
| Down tilt | squat, both claws behind | scraped forward along the floor, stones fly | digs in, hauls back up | dev |
| Forward smash | tears a rail out of the ground, up on the shoulder like a bat | swung flat through, both hands | the rail wraps round him | dev |
| Up smash | pulls out the bundle, fuse lit | tossed straight up, ducks, bang | peeks up, pleased | dev |
| Down smash | digs fast between his feet | bursts back out, claws round in a ring | sinks to a squat | dev |
| Neutral air | curls | level spin, claws out both sides | the claws carry him half a turn more | dev |
| Forward air | claw high behind his head | chopped down in front | curls over it | dev |
| Back air | tucks and turns | crate first into them | crate drags him upright | dev |
| Up air | claws by his knees | both thrown up together | open arms | dev |
| Down air | claws up, then points them down | drill, whole body spinning head down | pulls out / sticks in the floor | dev |
| Boulder | tears a boulder out of the floor | shoves it with both palms | watches it go | dev |
| Minecart | stamps, the cart comes out of the ground, hops in | rides low, claws on the rim | vaults out | dev |
| Burrow | dives in claws first | a ridge of earth runs along | bursts out claws up | dev |
| Drill up | crouch, claws together | arms overhead, body turning | falls, arms wide | dev |
| Grab / miss | arms wide | claps shut round them | stumbles forward on a miss | dev |
| Throws, backpack throws | as written | | | dev |
| Rockslide / Runaway Cart / Mining Meltdown | as written | | | dev |
| Taunts, entrance, victories, defeat | as written | | | dev |
| Trophy / clap | the trophy held up in both claws like the best nugget he ever dug / big slow claps, claws clacking | | | inf |

## Faces (inferred unless marked)

A good-natured tough: one-sided smile, heavy lids. Teeth only when he strains or laughs.

| When | Face |
|---|---|
| Standing | the picture's smirk, eyes half shut (dev, the picture) |
| Heaving something heavy | eyes squeezed, teeth together |
| TNT, detonator | grin gets wider, then eyes shut at the bang |
| Gold and gems | eyes wide, mouth open, delighted |
| Sandwich | chews, eyes closed |
| Headlamp | one eye narrowed, looking about |
| Hit | eyes shut, mouth square |

## Feedback
- 2026-12-24, on the model: "can we actually get rid of the barrels on his wrists and just make his arms there with like maybe a wrist gadget or sorts or nothing"; it will "help see the hands and claws better". The barrel bracers of the picture are gone: furry forearms, one slim leather cuff with a gold buckle, bare-skinned knuckles. Keep hands and claws clear of the body and easy to see in every pose.
- 2026-12-28: the owner agreed to fix his braking and to a bigger run ("Yes, all three"). Lean 43 degrees, more bob and twist, the crate rocks, one row of claws hauls up behind as the other comes through. Same speed and cycle. Awaiting the verdict.
