# Finn: motion brief

His moves, word for word from the owner: `docs/finn-moveset.md`. His look: `handoff/finn/finn-turnaround.webp`.
**dev** = the owner said it; **inf** = inferred here, open to correction.

## What the developers asked for
- "he has 4 leggs so he will be different from the rest especially wiht his move set." (dev)
- "add sharp teeth but keep him cute." (dev)
- Water is his weapon: puddles, squirts, blasts, waves, geysers. (dev)
- He eats people whole and they struggle inside. (dev)
- He laughs through his own ultimate. (dev)

## Character
- A puppy in the body of a shark. Everything is a game, including being hit. (inf, from "happily", "excitedly", "like a dog", "giggling")
- He doesn't know how heavy he is: he throws his belly at things and it works. (inf)
- Archetype: heavy-ish all-rounder with zones of water. Departure: **he fights with his face, belly and tail, never with his feet**.
- Body: one fat drop from nose to tail, short legs set wide, a tail as long as his legs are short. He has no waist and no neck: turning his head turns the front half of him.

## How that becomes movement
| Trait | What you see | Where |
|---|---|---|
| Puppy | The tail wags the rump: the hips go with it. Hop-steps instead of steps. Mouth open whenever he is happy | idle, walk, jog, emotes |
| Belly first | He lands on it, slides on it, spins on it and bounces off it. The belly squashes, wobbles and settles last | landings, dash attack, down smash, down special |
| Full of water | Before every spit the belly fills (it swells, the front lifts), then empties in one go and he is pushed back | all water moves |
| Swimmer | Off the ground he is suddenly graceful: legs trail, the body snakes from head to tail | fast fall, air dodge, back air, ultimate |
| Too eager | Bites overshoot; he scrambles his feet back under him | chomps, grab miss, turn |

- Leads with: the nose. The hips follow, the tail arrives last and carries on past. Weight: chubby, two bounces to settle.
- Trails: tail (3 bones and two flukes), dorsal fin (2 bones), belly and cheeks (swell and squash).
- Would never: punch or claw with a paw, stand still like a statue, look mean for more than a second.
- Signature: after a big move he gives one shake or wag, very pleased with himself.

## Against the roster
Everyone else stands on two legs with a torso over the hips. Finn is a long low shape: his attacks tip the whole body like a seesaw on the front or the back feet, or spin it flat. Koko is bouncy on his toes, Finn bounces on his belly. Briggs is heavy and slow, Finn heavy and quick to get going again. Darwin gallops on his knuckles with arms, Finn's gallop bends the whole body and both pairs of feet meet under him.

## Clips
Frames are in `tools/fighters/finn/moves.py`.

| Clip | Wind-up / start | Impact / extreme | Follow-through | Source |
|---|---|---|---|---|
| Idle | wide stance, mouth a little open | belly breathes, tail wags the rump | loop; fidget: tongue out, head tilt, wag doubles | dev |
| Walk / jog | body rolls side to side, two feet at a time in little hops | highest in the middle of each hop | loop, belly jiggles | dev |
| Sprint | full gallop: front feet reach, back feet gather under the chest | all four off the floor twice | loop | dev |
| Jab 1 / rapid / finisher | sits back on the hind legs | nose first, body stretched | bounces back / quick pecks / lunge, mouth wide, snap | dev |
| Dash attack | pounces | belly slide, legs out, spray both sides | paddles, gets up | dev |
| Forward tilt | nose away, body bent like a bow | rump whips round, tail long in front | hops back round | dev |
| Up tilt | front dips | rears up, nose to the sky | drops onto the front feet, belly bounces | dev |
| Down tilt | chin low, cheeks full | squirt along the floor | shakes his nose | dev |
| Forward smash | belly fills, front lifts, cheeks round | whole body thrown forward, blast | pushed back on his heels, burps | dev |
| Up smash | crouch, gills bright | chest up, two streams meet overhead | shakes the drops off | dev |
| Down smash | flops on the belly, legs in | flat spin, tail out | dizzy half turn too far | dev |
| Neutral air | blows up like a ball, legs stick out | ring of water | floppy, deflated | dev |
| Forward air | head back, mouth wide | lunge and snap | body snakes after it | dev |
| Back air | body bends away | tail straight behind, heavy | carried round | dev |
| Up air | curls | arched back, jet from the mouth | sinks | dev |
| Down air | nose tucks under | rolls over, tail cracks down | finishes the somersault | dev |
| Inhale / spit | mouth huge, front low, belly fills | head snaps forward | hiccup | dev |
| Wave ride | belly down on the wave | front high like a surfer, legs out | hops off | dev |
| Water jet up | mouth points down | body nearly upright, tail flapping | spread legs, falls | dev |
| Belly slam | hop, all four legs out | flat, belly wide | bounce, stands | dev |
| Grab, pummel, throws, get-ups, ledge, rolls, emotes | as written | | | dev |
| Trophy / clap | sits up with the trophy on top of his head, grinning (tried on his nose first: his face pointed at the ceiling) / slaps the floor with both front feet | | | inf |
| Victories | tail-chase and flop / howl with a fountain / surf in on a wave | | | inf |

## Faces (inferred unless marked)
Always a little too happy. Big eyes do most of the work, the teeth show in every open mouth: small, sharp, white triangles with round gums, so they read as a puppy's.

| When | Face |
|---|---|
| Standing | open smile, now and then the tongue (dev) |
| Biting | eyes wide with joy, jaw as far as it goes, then shut tight with full cheeks |
| Filling up | cheeks round, eyes crossed a little, lips shut |
| Spraying | mouth a small round hole, eyes squeezed |
| Holding someone | lips shut, cheeks full, eyes looking about innocently |
| Tail chase | eyes on the tail, tongue out |
| Hit | eyes shut, mouth square; big hits: tiny pupils |
| Dizzy | half-shut lids, tongue hanging |
| Asleep | lids shut, small smile |
| Losing | sad brows, big eyes |

## Feedback
- 2026-12-25, the owner, on the first model: "make his eyes bigger so he looks cuter he looks a little odd". Eyes made larger; keep them the biggest thing on his face.
- 2026-12-25, the owner: "i also think his mouth should be bigger and more teeth". Mouth widened, 28 small sharp teeth.
- 2026-12-25, found while making the preview: his lids stopped halfway (asleep, he looked smug) and gums showed past the corners of his mouth when hurt.
  Lids now shut fully (`lidU` 140, `lidD` 48 in `FighterView.Face.cs`) and `CLING` in `visage.py` keeps the gums behind the lips. Look at new expressions
  close up in the game, not only in Blender.
- 2026-12-25, the user, after seeing the preview: "when he grabs people and puts them in their mouth hes mouth should grow bigger like theres soemone actually
  in there"; "when he throws them out of his mouth it should look better it just looks like they pop out"; "on the ultimate you should make the hits throughout
  the ultimate look like they are actually damaging him". Done: four shapes of his own (`more` in `visage.py`: `stuffed`, `kickL`, `kickR`, `kickF`, driven by
  `Mouthful` in `FighterView.Finn.cs`), a throw that starts small at his lips and stretches out with a blast of water (`OutOfHisMouth`, `SpitOut`), and
  seven blows in the ultimate, each with the match's own hit mark, a held picture, a flattened body and a cry of pain (`hit` events in `deep.py`).

Forward tilt (2026-12-28): his back feet skated; he now hops into it (`spring` in `acts.py`). One clip can be put into the finished model with `tools/fighters/kit/putclip.py`.

Ledge climbs (2026-12-28): he floated high above the stage in the climb, the roll and the ledge attack, because the clips raised him and the game
(`Climb` in `Actions.cs`) raised him as well. The poses are still set out from the hang, but `lifted` in `states.py` takes the game's share off again.
`climb` hauls him clear of the edge first (a puppy over a garden wall), then tips him in. In the roll the tip of his tail may dip through the floor for a few frames.

## Deep Sea Rampage (2026-12-30)

`Finn_BigDeepThrow`: once he is down on his belly the tail goes from side to side, six swings, while he laughs (`tools/anim/repose/finn.py`).

Owner, 2026-12-30: the ultimate felt like quick cuts; he should yell up and glow as it starts. `Finn_BigDeep` is now the howl of his win, quicker (head back by frame 13), and he rides the wave in `Finn_WaveRide`.
