# Maverick: motion brief

His moves: `docs/maverick-moveset.md`. His look: `handoff/maverick/maverick-turnaround.webp`.
**dev** = the owner said it; **inf** = inferred here, open to correction.

## What the developers asked for
- "Maintain the expression seen in the photo. Come up with an interesting idle animation." (dev)
- "The determined facial expression should be used exactly as displayed." (dev)
- "Notice how the wings appear as feathered wings from the outside, but the form of the feathers appear like rounded hands and fingers when
  seeing them from the palm side. When he is flying with his wings out, they should appear like normal wings." (dev)
- "No crawl for this character." (dev)
- "Utilize white particle effects and trails for swiping attacks and contact vfx aside from explosions which should look like explosions." (dev; for the moves)
- Order: model, then these sample clips, then the whole moveset, then playable. Each waits for a yes. (dev)
- Said of other fighters, and kept here: runs must not "feel and look like they are sliding" (Koko, Echo); what hangs has a "soft weighty wobble" (Scourge);
  head feathers must "hardly sway" (Scourge); keep the hands easy to see (Briggs).

## Character
- Personality: determined, cocky, unhurried. A pilot with a job to do. Danger on his own back bores him. (inf, from the face and the moveset)
- Archetype: air-to-ground bomber, light, weak on the ground. Expected: quick and nervous on his feet.
- Where he departs from it: he is not nervous at all. The ground is simply the wrong place for him, and he crosses it as if nobody were looking.
- Body: a big head and beak on a small round body, very short legs, big flat feet, and a crate of bombs heavier than he is.
- Attitude to fighting: a bombing run. Line it up, let go, leave.

## How that becomes movement
| Trait | What you see | Where it shows most |
|---|---|---|
| **Eyes on the target** | The beak stays level and still, as a bird's head does, while everything under it rocks | walk, run, air |
| **The load** | The crate moves a beat after he does and lands on him; he hitches it back up | idle, walk, landing |
| **Wrong place** | On the ground: waddle, flat slapping feet, hips rolling | walk, landing |
| **Right place** | Off it: long clean lines, slow strokes, no wasted motion | jump, double jump |
| Nothing hurries him | He looks first with his eyes, then moves one hand | fidget |

- Leads with: the head, then the chest. The hips and feet are left to cope.
- Rhythm on the ground: slap, rock, slap. In the air: one hard stroke, then a long glide.
- Weight: he is light, the crate is not. He stops at once and the crate does not.
- Resting line: the reference's A-pose, eased: weight on one leg, the other foot ahead, chest out, wings hanging like a gunslinger's hands.
- What trails: crate, bombs and fuses (heavy, a beat late), pouch (soft, slow), jacket fronts with the dynamite, tail. The crest hardly moves.
- Hands or wings: **hands on the ground, wings only when they carry him** (run, jump, fall). They open and fold like a fan.
- Signature: after anything that shakes the load he shrugs it back into place.
- Would never: crawl (dev), flap in a panic, look worried, turn his head to see what is behind him.

## Against the roster
| | Walk | Run | Jump | Landing |
|---|---|---|---|---|
| Darwin | Rolls on his knuckles | Gallops on his fists | Springs from a crouch | Slams both fists |
| Echo | Low and quick | Fast steps, wings shut | Flaps | Light |
| Finn | Rolls in little hops | Whole body gallops | Belly first | Bounces on his belly |
| Cairn | Head goes, body catches up | | One shove, paddles | Feet, shell, then the head |
| **Maverick** | **Body rocks under a head that does not** | **A take-off run that never quite leaves: one wing beat for every two steps** | **Wings thrown up, one stroke, then he glides** | **Feet slap down, wings fold, the crate lands on him, he hitches it** |

## Clips (stage 2: the samples)
| Clip | Intent and feeling | Start | Extreme | Settle | Frames | Source |
|---|---|---|---|---|---|---|
| Idle | On the job. Two breaths, a quick look aside and back, his feathers drum one after another, then he hitches the crate up | the stance | knees dip, shoulders heave, the bombs leave the crate a little | the crate lands, then bombs, fuses and pouch settle | 300, loop | dev (interesting, expression), inf (what he does) |
| IdleFidget | A fuse behind him spits a spark. He pinches it out without turning round, then blows on his fingers like a gunslinger | everything stops | eyes slide back; the hand goes over his shoulder; two feathers close on the fuse | the pouch fills, he blows the smoke away, back to the smirk | 252 | inf (put to the owner in the moveset) |
| Walk | A waddle with too much on his back | flat foot down | all of him over that foot, the other wing out for balance | the crate arrives and rocks him the other way | 36, loop | inf |
| Run | Trying to take off with his feet still on the floor | the downstroke, with a push | both feet off, wings low, beak out in front | wings come up on the next, shorter step | 22, loop | inf (take-off run) |
| JumpSquat | Wings snap open and up, then one stroke and both feet | down, wings high | long line from the toes to the beak, wings swept down | out into the glide | 20 (off the floor at 8.4) | inf |
| Air | Going up: level, wings out, still | | | | 60, loop | dev (normal wings) |
| DoubleJump | One huge stroke | wings meet over his head | driven down past his feet, body stretched | rocks once, level again | 30 | inf |
| Fall | Coming down: wings held up in a V, the pouch full of air, feet out for the ground | | | | 48, loop | inf |
| Land | Slap. Wings shut. Then the crate | feet reach | knees gone as the crate comes down on him | hitches it, chest out | 36 | inf |

Speeds assume he stands 20 units high (1 m = 20 units): run 1.42 a frame (moveset). The walk plays by ground covered.
The jog and the rest of the movement come with the moveset.

**Face** (the game drives it; the previews wear it): his sculpted face is his calm face, and he keeps it. Idle: blinks, eyes lead the look aside.
Fidget: eyes to the fuse, one brow up, a squint while he pinches, cheeks for the blow, then the smirk. Take-off and landing: beak clenched. Fall: beak a little open.

## Clips (stage 3: the moveset)
Everything he does now has a clip: 131 with the ones made both ways round. Moves with a side to them (marked **both**) are made once for each way he
faces, so he always shows his chest and face, never his back.

### How every blow is built
- Hips and the stepping foot go first, then the chest, and what strikes goes last (`overlap` in `basics.py`). The player's input shows by frame 2.
- An explosion is the exception: it throws all of him at once, in one frame. He is the one who gets hit.
- Wings swing open for a blow and are hands again before it is over, unless he is flying.
- Feather tips and toes are kept out of the floor by `gear.clear`.

### Attacks
Frames: the hit, then the whole move. "Shape": what is seen at the hit from the farthest camera.

| Move | What he does | Shape at the hit | Hit / all | From |
|---|---|---|---|---|
| Jab, jab 2 | Rears back, then the neck throws the beak in | long low line, one wing out behind | 4 / 18, 4 / 20 | concept |
| Rapid jab, finisher | Woodpecker; then both wings swept together and up, blowing them off | legs braced, only the head moves; then a wide open fan | 3 / 12 a round, 9 / 33 | concept |
| Forward tilt (**both**) | Swings the whole beak round like a bat, chest following | chest open, arms wide, beak across | 8 / 30 | concept |
| Up tilt | Looks straight up, jaw wide, snaps it shut, pleased | a straight column with the beak on top | 9 / 34 | **dev** |
| Down tilt | From the crouch, a flat foot slapped out along the floor | sitting low, one leg out | 7 / 26 | concept |
| Dash attack | Belly down like a plane with no wheels, and off the end of it | flat on the floor, wings up | 8 / 40 | concept |
| Forward smash (**both**) | Holds a stick out at arm's length and looks away, the other hand at his ear, while the fuse burns down. It blows him back on one heel | arm out in front, body pulled away from it | 19 / 56 | **dev** |
| Up smash | Hands over his ears, head down; his own flak goes off over him in four bursts | a ball, with the bursts above | 16 / 60 | concept |
| Down smash (**both**) | Turns to the camera, wings straight up, slaps both down | a wide W, facing out | 11 / 52 | concept, facing: **dev** |
| Neutral air (**both**) | One roll, wings out | a turning cross | 6 / 42 | concept |
| Forward air (**both**) | Strafing pass: one wing comes over and down | one wing high, one low in front | 10 / 42 | concept |
| Back air (**both**) | Turns round, upright, claps his wings; turns back and flies on | facing the other way, wings together in front | 11 / 48 | **dev** |
| Up air | Flat on his back, beak open, claps his wings above him | lying, wings meeting overhead | 11 / 44 | **dev** |
| Down air | Drops on his heels | wings straight up, legs straight down | 15 / 58 | concept |
| Bomb toss | Ground (**both**): over his shoulder for one, lobs it. Air: opens his beak and one falls out | thrown arm; open beak | 18 / 44, 10 / 26 | concept |
| Rack empty | Feels behind him, nothing there; a feather falls out instead | an empty hand | 24 / 46 | concept |
| Side special, air (**both**) | A very quick swoop through them and up again | a banked wing | 8 / 34 | **dev** |
| Side special, ground (**both**) | A stick held to his own chest. It throws him flat on his back, and he is slow to get up | chest first, all four limbs left behind | 14 / 96 | **dev** |
| Up special | One enormous flap; the air below goes down hard | stretched straight up, wings swept to his feet | 9 / 52 | **dev** |
| Down special | Folds up and drops beak first. Hits: bounces off. Misses: the beak sticks, he pulls it out | a dart | 18 / 90 | concept |
| Grab, dash grab, pivot grab | Off the floor, both feet out, takes them by the body | talons first, wings high | 8 / 34, 10 / 42, 10 / 40 | **dev** |
| Pummel | Wings spread as far as they go, pecks | wide wings, beak down | 6 / 18 | **dev** |
| Forward throw | Kicks both legs straight | flat in the air, legs out | 14 / 40 | **dev** |
| Back throw | A loop with them in his feet, lets go at the top | upside down | 29 / 68 | **dev** |
| Up throw (**both**) | A bomb off his back, set at their feet, ears covered | crouched away from the blast | 48 / 74 | **dev** |
| Down throw | Up with them, lets go, drops a bomb after them; it catches them falling | looking straight down, wings up | 22 and 31 / 72 | **dev** |
| Get-up attacks | On his back: kicks both legs up and over. On his front: beats both wings on the floor. Tripped: half up, wobbles, falls on them belly first | | 15 / 46, 14 / 46, 15 / 44 | inf |
| Ledge attack | Up over them, both heels in | | 25 / 56 | concept |
| Carpet Rollout | His up special's stroke, off the top, one level pass, eight bombs | small, level, high | 14 / 172 | concept, damage: **dev** |
| Warhead (**both**) | Both wings slapped down, one on either side; if it catches them, gone upward | the down smash's W, turned a quarter to us | 12 / 62 | **dev** |
| Warhead, the scene | Laden flight: every beat is hard work and between them he sinks. The warhead lies on his crate and slides after him, late, as he tilts left, right, left; he rolls over, it comes off on frame 242, and he bobs up, light and pleased | | 300 | **dev** |

### Everything else
| Clips | What is his about them |
|---|---|
| Jog, dash, stop, turns | The waddle, hurried. He stops with both wings thrown forward as brakes, and the crate pushes him on one step |
| Crouch | Down on his knees with one hand on the back of his head. He does not move while he is down (**dev**: no crawl) |
| Fast fall, glide, helpless fall | Wings straight up; wings level; wings up and limp |
| Shield | His own wings, hung in front of him like a cloak |
| Shield break, dizzy | Thrown open; then sways right round in a circle with his tongue out |
| Spot dodge, rolls, air dodge | Ducks under the crate; goes over it; one lazy barrel roll |
| Ledge | Hangs by his beak, hands free. Climbs with a wing beat |
| Hits | The head goes first and the crate arrives last, whatever hit him |
| Down, get-ups, techs | On his back he lies on the crate, legs up, like a turtle |
| Respawn | Crouched and looking about, then shakes his feathers out and is himself again |

### Emotes (**both**; he turns to whoever is watching)
Up: licks a feather, tests the wind, nods. Down: sits back on the crate and flies it, engine noises, banks both ways, climbs. Right: salute, goggles down,
thumbs up. Left: opens a map, turns it round, turns it round again, eats it.

## Effects (`tools/fighters/maverick/effects.py`)
- **White** for everything that swipes (dev): beak, wing or toes, whichever strikes. White star and splinters where a blow lands. White wind along the floor
  (down smash, Warhead) and straight down (up special, both meter moves).
- **Explosions** where something explodes (dev): white, then yellow, orange, and purple-grey smoke, as on the reference sheet.
- A fuse on any stick in his hand, that burns down as long as he holds it. A red ring where a bomb will land.

## Face (`faces.py`)
His sculpted face is still the resting one, in every clip. Going into a blow he narrows his eyes; at the hit he bares down; four frames later he is calm.
He shuts his eyes only for his own explosions. Pleased with himself after the up tilt, the throws that let go, the end of Carpet Rollout and every emote.
Wide eyes: his own chest blast, the beak stuck in the floor, a broken shield, thrown off a ledge.

## Rig correction made at this stage
The down on his chest and the skin at the front of his neck followed the pouch of his beak, so that it would not come through when the beak opens. It was
dragged out into a slab whenever he looked up or swung his head (up tilt, forward tilt, jabs, dive). Now the chest stays with the chest and the neck with
the neck (`rig.py`, rule `head`; `sculpt.py`, part `chest`). Shape, colours, textures, bones and the resting pose are the approved ones to the last digit;
1,150 points hang on other bones. All files in `handoff/maverick` have the correction since the owner's yes.

## Flags from `check_motion.py` that stay, and why
- "Moves as one block" (forward smash, up smash, up throw, ground side special, first frame of a missed dive): an explosion or the floor hits all of him at once.
- "Mirrored at the hit" (up tilt, ground side special): straight up, and straight in the chest.
- "One slide" (dive, launch, some aerials): he is falling or gliding; there is nothing to do but fall.
- "Same timing as another fighter" (raising the shield, hit in the air): two or three keys in a length the game fixes.
- From `verify.py`: the tips of the soft crest go into the floor for a few frames when he rolls over his head. The game moves the crest itself.

## Feedback
- 2026-12-27, model and rig: **approved**.
- 2026-12-27, sample animations (idle, idle fidget, walk, run, jump, second jump, fall, land): **approved** 2026-12-28 ("leave the sleeves as they are": the dark undersides of his sleeves stay). The jog and the rest of the movement come with the moveset.
- 2026-12-28, the whole moveset with the Final Smash scene and the rig correction: **approved** ("I approve, add him"). He is in the game since then (code, data, menus, HUD, sounds, colours); how he plays waits for the owner's word.
- 2026-12-28, the Final Smash scene: "Instead, he should carry it on his back and when he turns around, it falls off." Done: his beak stays shut, the warhead rides on the crate, bigger than before,
  and the camera looks down over his back while he has it and drops below him as it falls. Waits for the owner's yes.
