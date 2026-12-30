# Master Kroakus: motion brief

His moves, word for word from the owner: `docs/kroakus-moveset.md`. Read the row there before keying a clip.
**dev** = the owner said it; **inf** = inferred here, open to correction.

## What the developers asked for
- A frog ninja master who carries every weapon on him: the crescent on his back, the chained kunai on his hip, two knives in his front pockets. (dev)
- "excellent jumping, acceleration and aerial movement"; clings to walls and leaps off them. (dev)
- "ninja stance ... his body is low"; sprint "full sprint with his body low and one hard in front and one behind" (arms: one in front, one behind). (dev)
- "consider ... the movement on clothing": headband, sash, skirt and chain move by themselves (`cloth_` bones). (dev)

## Character
- Calm (never hurried between moves), exact (stops dead on a line), sly (smoke, tongue, the innocent look after the fly), old-school polite (bows). (inf)
- Archetype: the ninja; quick, hit and vanish. Departure: he is a **frog**: wide low seat, power from both legs snapping straight, tongue, belly-down landings. (inf)
- Body: big head, long thin arms, long springy legs, light. No neck to speak of: he turns the whole head and chest.
- Attitude: trained for it; does no more than is needed.

## How that becomes movement
| Trait | What you see | Where |
|---|---|---|
| Exact | Wind-up is small and early, the strike is one frame-long snap to a long straight line, then he **holds** it 3-5 frames before anything moves | tilts, smashes, jab |
| Frog | The legs fold under him (heels up by the seat) and shoot out straight behind | jump, dash, nspecial, wall |
| Calm | The head stays level and on the opponent while the body turns under it | all |
| Ninja | Weapons are drawn out of their place on his body and put back in it; the free hand is always up and open, palm out | all weapon moves |

- Leads with: the hips (low), then a straight arm. Weight: light; two frames to stop. Recovery: into `ward` hand first, then the hips rise, then the drawing hand comes home.
- Trails: headband, sash, skirt, chain (game). Would never: flail, roar, stagger on purpose, show his back in the idle.
- Signature: the open left/right "ward" hand finishes every ground move in front of him.

## Against the roster
Darwin: heavy, knuckles, big arcs -> Kroakus straight lines and holds. Koko: bouncy, never still -> still between moves. Kaiser: upright boxer/soldier -> low and wide.
Grudge: rakes, overshoots, off balance -> stops on the line, balanced on one foot if he has to. Echo: hangs and glides -> snaps and folds.
Jump: only he tucks to a ball and then shoots both legs straight. Landing: only he lands on hands and feet. Dodge: only he goes in smoke.

## Clips
Frames are in `tools/fighters/kroakus/moves.py`. s = start, x = extreme, e = end.

| Clip | Wind-up / start | Impact / extreme | Follow-through | Source |
|---|---|---|---|---|
| Idle | deep seat, right hand open in front, left over a knife | slow breath | loop | dev (low ninja stance) |
| Walk | arms at his sides, low, heel-toe, one step after another | long low step | loop | dev |
| Jog | low, one arm in front, one behind | | loop | dev |
| Sprint | body lower, chest forward, one arm straight ahead, one straight back; held, not pumped | frog push | loop | dev |
| Jab 1 / 2 | knife hand across the far shoulder | slash across the body, right then left arm | arm stops out wide | dev |
| Jab 3 | hand in the pocket | smoke bomb flicked down ahead | hops back out of the smoke, hand up | dev |
| Dash attack | drops onto a hip | slides, leading leg straight, kick lifts | rolls up through the back knee | dev |
| Forward tilt | hand to his back | crescent swung flat across, arm straight | crescent out behind, back to its place | dev |
| Up tilt | chain hand low behind | kunai whips over his head | hand across, chain wraps | dev |
| Down tilt | squats, both knives | sweeps both ways, arms out like a cross | knives back | dev |
| Forward smash | both arms reach back, coiled | both knives across the body, lunge | crossed past the far hip, hold | dev |
| Up smash | crescent up overhead on one hand | spins it | last push up on his toes | dev |
| Down smash | crouch, chain hand back | full turn low, chain out flat | sinks, hand on the floor | dev |
| Neutral air | knives drawn | upright tornado, arms out | opens, legs down | dev |
| Forward air | right knife high | slash, then left slash | arms crossed low | dev |
| Back air | looks over his shoulder, knee tucked | straight leg out behind | leg folds | dev |
| Up air | rolls back | spinning heel straight up | round to upright | dev |
| Down air | chain hand up | throws straight down | slams feet first / floats spread | dev |
| Neutral special | knees bent, knives at his sides | flies, body in one line, both arms thrown out | six slashes, three an arm | dev |
| Side special | stance, crescent in the back hand | long throw, arm straight | waits with the hand open | dev |
| Up special | kunai in the back hand | throw along the aim | hauls hand over hand / kick / spike | dev |
| Down special | bomb dropped | backflip in the smoke | lands low / dagger from behind | dev |
| Grab / dash grab | right hand out / head and body out, mouth wide | hand closes / tongue out | drawn in | dev |
| Pummel | hand back open | slap | | dev |
| Throws | as written | | | dev |
| Get-ups, ledge | as written | | | dev |
| Emotes | as written | | | dev |
| Roll | backwards over the shoulder (both directions roll backwards) | | | dev |
| Air dodge | both hands flick bombs | gone | out of smoke, arms crossed | dev |
| Trophy / clap | holds the trophy up on one flat hand like a tray, other hand behind his back / small, exact claps in front of the face, then a bow | | | inf |

## Faces (inferred unless marked)

An old master: calm, narrow-eyed, amused. He goes quiet before he strikes instead of snarling. The game drives them all
(`FighterView.Face.cs`, his own in `KroakusFace`).

| When | Face |
|---|---|
| Aiming the crescent dash | one eye shut along the blade |
| Smoke dodge | half-closed eyes and a small smile: gone already |
| Tongue grab | mouth wide open while the tongue is out, snapped shut as it comes home |
| Thousand Cuts | eyes nearly closed, then open and cold |
| Crescent on a finger | one brow up, watching it, pleased |
| Bow | eyes closed all the way down, a smile coming up |
| Knives rubbed together | a slow grin at whoever is next |
| The fly | eyes hunt for it, snap, then eyes shut as he swallows (frogs do), then very pleased |

## Feedback
(none yet)

## Feedback

- 2026-12-30, owner: the ultimate should end with him over the rival, a run of hand signs, and a giant glowing jade kunai called down by them, like
  a jutsu. He faces the camera for the signs, since from the side one hand hides the other.
