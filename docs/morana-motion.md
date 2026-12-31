# Morana: motion brief

Her moves: `docs/morana-moveset.md`. Her look: `handoff/wasp/`. **dev** = the owner said it; **inf** = inferred here, open to correction.

## What the developers asked for
- "Maintain the expression seen in the photo." (dev)
- "The idle animation should have the same stance. She should look menacing and ready to attack. She takes long deep breaths like she is angry." (dev)
- "Utilize yellow particle effects and trails for swiping attacks and contact vfx." (dev; for the moves)
- "Maintain her body type. She is tall and slender with a slim waist." (dev)
- "She is unbothered and determined to complete an objective. She is like an assassin." "A cold-hearted exterminator killer." (dev)
- Not too human: a wasp with six limbs, whose legs and arms have "the shape and form of wasp legs". (dev)
- "The gas mask should be removable." Above 110% it flies off. (dev)
- She carries the gun on her back when she walks and runs, and draws it only for the moves that need it. (dev)
- Order: model and rig, then sample clips, then the whole moveset, then playable. Each waits for a yes. (dev)

## Character
- Personality: cold, patient, exact, angry underneath. The anger shows only in her breath. (inf, from the idle the owner described)
- Archetype: area-denial controller. Expected: keeps away, hides behind her gas.
- Where she departs from it: she walks **into** her own cloud. She is not hiding; it is where she works.
- Body: long legs, long heavy forearms, tiny waist, a glass barrel heavier than her chest hanging off it, two small quick arms at the ribs.
- Attitude to fighting: a job on a list. No flourish, no taunt she means.

## How that becomes movement
| Trait | What you see | Where it shows most |
|---|---|---|
| **Eyes on the target** | The head stays low and level; the body turns under it | idle, walk, turn |
| **Two sets of hands, two tempers** | The big arms hang heavy and slow; the small ones are never quite still, a finger ticking, a claw testing | idle, walk, waiting |
| **An insect, not a woman in a suit** | Limbs move in clipped steps with a dead stop after each: nothing eases in softly | turn, crouch, get up, shield |
| **The barrel** | It swings a beat after her hips and pulls her back; the venom in it slops | run, stop, landing |
| **Anger held down** | Long breath in through the filter, shoulders and ruff rise, wings lift; then let go slowly, wings shiver | idle, after a smash |

- Leads with: the head, then the claws. The hips arrive last, with the barrel behind them.
- Rhythm: still, still, *strike*, still. The hold before and after is hers; the strike has no travel to admire.
- Weight: light on her feet, heavy behind. She stops at once; the barrel does not.
- Resting line: the hero picture's. Feet wide, knees bent, trunk pitched forward, big arms hung wide with the claws open, small arms bent forward, head down,
  looking out from under her brow.
- What trails: antennae, shackle chain, fur ruff, hoses, barrel, wings (folded back when she runs, a blur when she hovers).
- Signature: after a hit she lets the breath go through the filter.
- Would never: hurry, laugh, look away first, put a hand on her hip.

## Against the roster
| | Idle | Walk | Jump | Landing |
|---|---|---|---|---|
| Kurenai | Upright, tails drifting | Glides | Leaps, tails after her | Silent |
| Maverick | Rocks under a still head | Waddles | One stroke, glides | Feet slap, crate lands on him |
| Echo | Squat, quick | Low and quick | Flaps | Light |
| **Morana** | **Bent forward, breathing hard, claws open** | **Long slow stalk, head level, barrel swinging against each step** | **Legs fold up like an insect's, wings buzz once** | **Feet, then the big claws' tips, then the barrel** |

## Face
With the mask on only her eyes, lids and brows show, through the lenses: they carry everything. With it off her jaw plate and mandibles join in.
| Moment | Face |
|---|---|
| Standing | The picture's: level heavy brow, lids a third down, eyes straight ahead |
| Striking | Lids narrow, brow down, mandibles open |
| Hit | Eyes wide, small iris, mandibles thrown apart |
| Gas (specials) | Lids half shut, unmoved |
| Mask knocked off | One frame of shock, then narrower than before |
| Winning | Nothing changes. She blinks once |

## The rig, and what each part is for
| Part | Bones | For |
|---|---|---|
| Big arms | shoulder, upper, fore, hand, two fingers of three joints, a thumb of two | swats, grabs, claw work; carry her in the down smash |
| Small arms | their own shoulder, upper, fore, hand, fingers and thumb | jabs, pummel, holding the gun's front grip, the pin in the side special |
| Legs | hip, knee, ankle, toes | legs flat out to both sides, kneeling, kicks |
| Barrel | a three-joint stalk that stretches, the barrel, the stinger | between her legs (down special), over her back (up tilt), round in a circle (neutral air), stabbing (super 1) |
| Barrel glass | its own piece | breaks in the Final Smash |
| Wings | each of the four: root and two more along it | folded, spread, fluttering |
| Mask | its own piece and bone; its straps ride on it | knocked off above 110% |
| Pincers | own bones, part of her body: always the same ones. While the mask is on they swing outward by themselves, through its two holes | bite, snarl |
| Gun | own piece; one bone from her back to her hand, muzzle marked | eight moves draw it |
| Gas line | eight joints from the gun's butt to the barrel | follows the gun wherever it is |
| Loose | antennae, shackle chain, ruff, hoses | trail by themselves |

## Clips
Stage 2, the samples (`tools/fighters/morana/states.py`). Clips run at 60 frames a second.

| Clip | Intent and feeling | Start | Extreme | Settle | Frames | Source |
|---|---|---|---|---|---|---|
| **Idle** (loop) | Angry and holding it. The stance of the picture, breathing: two long breaths, never the same twice | The stance | In: trunk rears up, shoulders and ruff rise, wings lift, claws draw half shut. Held for a moment, trembling | Out, faster: she sinks lower and further forward than she began, claws spread, wings shiver. Once a loop her head tilts in one snap, holds dead still, snaps back | 312 | dev (stance, menace, long deep angry breaths); inf (the tilt, the claws) |
| **Walk** (loop) | A stalk. She has all day and you do not | Toe set down first, without a sound | The lifted boot stops dead in the air ahead of her before it comes down | Weight rolls on to it; the shoulders roll over it like a cat's; the barrel swings the other way, late. Head level throughout | 48, 0.80 m | dev (gun on her back); inf (rest) |
| **MaskDown** | Putting on her work face. Laid over whatever she is doing; backwards, it pushes the mask up again | Mask up on her head | Left claws round the filter, one short pull, head dips into it | Hand drops, mask on | 30: has it at 9, on at 17 | dev |
| **Run** (loop) | A wasp flying at you that only uses the floor to push off | One boot stabs down | Long float between steps, both legs trailing, wings swept back and buzzing | Big claws dangle low in front, ready to snatch; small arms folded up; barrel streams behind | 28, 1.89 m | dev (gun on her back); inf (rest) |
| **JumpSquat** | Off the floor with every limb she has | All six down: knees out wide like a grasshopper's, claws on the floor, barrel cocked up behind | Legs and arms shove together; one hard beat of the wings | Into the rise | 20 (squat: the first 8.4) | inf |
| **Air** (loop) | A wasp in flight | | Legs folded up under her, barrel curled under and forward, claws hanging open, wings buzzing | | 40 | inf |
| **Fall** (loop) | Coming down on something | | Right claw cocked back over her shoulder, left one reaching for the target, legs reaching down one after the other, barrel floating up behind, wings held up and shaking | | 40 | inf |
| **Land** | Nothing hurts her | Boots | Then the claw she held back slams down; both claws' tips on the floor | Then the barrel, which swings down late and shoves her; she comes up head first, eyes never off the target | 38 | inf |

Changed from the plan above: on landing it is the big claws that touch the floor. The small arms are too short to reach it without folding her in half.
Checked (2026-12-30): the pictures from both sides, that planted boots stay put, that loops close, that nothing goes through the floor. Not yet seen in the game.
Proposed for stage 4: height 23, walk speed about .46, run 1.55 (as in the moveset), `fullLanding` on, so the landing plays out.
Not in this batch: second jump, hover, turn, crouch, dash start, skid.

### Stage 3: the moves
What each move is comes from `docs/morana-moveset.md` (the owner's words win). Frames: first hit / total, first targets. Her rule for every blow: still, *strike*, still.
The gun is drawn only for the moves marked gun: her hand goes to it on her back first, and it is back there before she can act again.
Swipes and hits get yellow trails and particles (dev): `tools/fighters/morana/effects.py` lists them by move and frame. Each claw leaves its own line; a hit opens one cell of a honeycomb and throws bits of comb (inf).
Down smash and down throw face the camera (dev), and forward air uses the arms nearest it (dev), so each has a second version for facing left; back air has one too.
Files: `ground.py`, `air.py`, `specials.py`, `grabs.py`, `rest.py`; timing in `moves.py`. Nothing of this is in the game.
On every way back to standing she stops well before the end and the barrel swings on (`stops()` in `basics.py`).

| Move | Intent and feeling | Wind-up | Impact pose | Follow-through | Frames | Source |
|---|---|---|---|---|---|---|
| Jab 1 | Brushing something off a table | Left shoulder back, both left arms out wide | Both left arms across her front, big one leading, small one just under it, chest wrung to her right | Claws carry past her far hip; the right side is already loaded | 4 / 16 | dev |
| Jab 2 | The other half of it | Jab 1's end | Both right arms across, a step deeper | Both shoulders ride up, arms rising | 5 / 18 | dev |
| Jab 3 | Enough | Both big arms over her head, trunk reared back, one held beat | Both claws driven down in front, trunk folded over them, barrel thrown up behind | Barrel drops, she looks up from under her brow | 8 / 30 | dev |
| Dash attack | Low Pass: a wasp under a door | One dip of the head | Flat along the floor, right shoulder first, wings a blur, legs streaming | Boots catch, claws rake the floor, barrel overtakes her | 8 / 38 | kept |
| Forward tilt (gun) | A length of pipe | Hand to the gun, hips turned away | Gun level across at chest height, swung one-handed, hips through first | Swings past, its weight turns her, back over the shoulder | 9 / 32 | kept |
| Up tilt | She does not even look | Folds forward, small hands on her knees | Barrel straight up over her back, venting | It drops and bounces, she straightens | 7 / 28 | kept |
| Down tilt | Hose Drag | Sinks, left claw takes the slack hose | Hose cracked out low along the floor | Pulled in hand over hand | 7 / 26 | kept |
| Forward smash (gun) | Point Blank | Gun drawn and drawn back at the hip, shaking with the charge | Long lunge, nozzle planted, whole body behind it in one line | Recoil lifts the muzzle and slides her back a boot's length | 19 / 52 | kept |
| Up smash (gun) | Artillery | Down on one knee, gun stood on its butt, both hands on it (the charge) | Gun bolt upright, she is pressed down by the shot, head turned from it but eyes on the target | Muzzle smokes, she rises round it | 16 / 48 | dev |
| Down smash | Faces the camera | Low on all four arms, boots just off the floor, knees folded in (the charge) | Both legs straight out, one to each side | Legs drop, she walks herself up on her arms | 12 / 44 | dev |

**In the air**

| Move | Intent and feeling | Wind-up | Impact pose | Follow-through | Frames | Source |
|---|---|---|---|---|---|---|
| Neutral air | Forward somersault | Tucks | Balled up, needle out, drawing a full circle | Opens into the fall | 7 / 42 | dev |
| Forward air | Both arms of the side nearest the camera | Both thrown out wide behind her | Straight across at face height | Past her far shoulder | 9 / 34 | dev |
| Back air | Needle Back | Barrel swung forward under her, she looks over her shoulder | Barrel straight out behind, trunk thrown forward against it | Sinks, she looks back round | 10 / 36 | kept |
| Up air | One arm, then the other, three times each | Both claws up at her chin | An arm at full stretch, the other already going up; shoulders see-saw | The last reach is the longest | 7, 10, 13, 16, 19, 23 / 44 | dev |
| Down air | Drain Cover: she sits down on you | Trunk forward, barrel cocked up behind | Knees spread, barrel straight down, needle first | Stays there until she lands | 15 / 46 | kept |
| Second jump, hover, air dodge | | Gathers; hangs under a blur of wings; wings wrapped round her, dead still | | | 30; loop; 36 | dev (hover), kept |

**Specials, grabs, meter**

| Move | What you see | Frames | Source |
|---|---|---|---|
| Neutral special (gun) | Gun low, small left hand on it, swaying slowly side to side; can creep forward and back, or fall with it. Empty: the trigger clicks twice, she tips it up and taps the gauge | 14, then held | dev |
| Side special | Coils, springs with one claw cocked; pins them on their back between her boots with the small hands. Attack: claw after claw, right then left. Special: she rises off them and puts the needle in | 16 / 44; claw 5 / 14; needle 9 / 30 | dev |
| Up special | Deep crouch, straight up, then flies flat, legs trailing; afterwards hangs limp, wings down | 9 / 26, then held | dev |
| Down special | Barrel through between her legs, squeezes, lobs a glob off the needle | 18 / 46 | dev |
| Grab, dash grab, pivot grab | Left claw round the throat; the pivot grab shoots back over her shoulder while she still looks the way she ran, then the rest of her comes round. The game has turned her already when it starts, so the clip begins with her back to them | 8 / 32, 11 / 38, 9 / 36 | dev (first two), kept |
| Pummel | Three clips: right claw, small right, small left. Never the one that holds | 4 / 14 each | dev |
| Forward throw (gun) | Free hand fetches the gun, muzzle to their chest, fires | 26 / 46 | dev |
| Back throw | Turns with them, jumps, both boots on their torso (they stand upright, facing her), kicks; the same turn carries on through the landing until she faces forward again | 28 / 52 | dev |
| Up throw (gun) | Flue: sat on the muzzle, claw on their chest to steady them, fired up | 28 / 50 | kept |
| Down throw | Up off their feet by the throat, held there a beat; the arm yanks across her, she turns toward the camera after it, their neck pinned to the floor behind her. Facing left, her right hand does it | 34 / 68 | dev |
| Super move | Needle in, held 1.5 seconds while the barrel squeezes three times, out; she stands and watches them go down | 12 / 150 | dev |
| Final Smash | Rises, one held pose, trembling harder as it builds; then the barrel bursts and she is thrown | start 36, held loops, burst 56 | dev |

**Off the floor, the ledge, emotes, getting about**

| Move | What you see | Frames | Source |
|---|---|---|---|
| Get-up, face up | Barrel kicks off the floor, she comes up spinning, needle passing in front and then behind | 15, 21 / 46 | kept |
| Get-up, face down | Up on four claws, barrel under her, spraying both ways | 14 / 46 | kept |
| Get-up, tripped (gun) | One flat swing from her knees | 12 / 44 | kept |
| Ledge attack (gun) | Muzzle over the edge first, a blast, then she climbs after it | 22 / 60 | kept |
| Up emote | Holds a small meter up to the air, reads it, shakes her head | 150 | kept |
| Down emote | Big arms folded; the small hands twist out a filter, put in another; one long breath to try it | 170 | kept |
| Right emote | Draws a line with her toe, points past it, then at the line | 130 | kept |
| Left emote (gun) | Her back to you, one puff over the shoulder, walks out through it | 156 | kept |
| Dodge roll | Flat glide a hand's breadth off the floor, and back | 30, 35 | kept |
| Jog, crawl, crouch | Left claw keeps the hose off her legs; on four limbs, opposite corners together; low on her claws | loops | kept, dev (gun on her back) |

Flags left by `check_motion.py`, on purpose: a gunshot jolts all of her at once (up smash, forward and up throw, ledge attack); pummels are four frames; both-boots moves are mirrored because they use both boots;
moves whose first frame is already the wind-up read as "slow to show"; two hits that are only the barrel or the needle read as "little of the body".
Every move was checked to end facing forward in her stance (the game never turns a fighter at the end of a move).
Still to make, with the step that makes her playable: being hit, launched and thrown, shielding, dizzy, turning, skidding, plain get-ups and ledge climbs, the gas cloud and the meter and filter she holds in two emotes.

### Stage 4: what happens to her
`tools/fighters/morana/reacts.py`. One habit runs through all of it: her eyes are the first thing back. She is looking at you again before the rest of her has its balance. (All of this is inferred, not asked for.)

| Clips | Intent and feeling |
|---|---|
| InitialDash, Skid, Turn, RunTurn, DashTurn | She shoves off from both hands' height with the wings beating down; stops on her heels with a claw to the floor. Turning, the head is there first and the barrel comes round last |
| CrouchDown, CrouchUp, LandHard | Down onto the small hands, up again barrel last |
| IdleFidget | Swings the barrel round to where she can see it, taps the glass twice, not pleased with what is left |
| Shield, ShieldOn, ShieldOff, ShieldHit, Parry | Forearms crossed, wings folded round outside them, one eye on you over the top |
| ShieldBreak, Dizzy | On her feet and not at home: she turns about the needle, which is all that holds her up; the small hands look for the mask |
| SpotDodge | Not a step and not a hop: the feet stay, the rest of her is somewhere else |
| Hit, HitFront, HitBack, HitAbove, HitBelow, HitAir, HitHeavy, HitStagger | The blow goes through her from where it landed: chest, then neck, then barrel. On the heavy ones the back boot catches her and a claw goes to the floor |
| Launch, Tumble, Thrown, Stuck | Limbs flung wide and late, the barrel dragging her round |
| Captured, CapturedHit | Held by the throat she does not kick. She works at the hand one claw at a time and looks at whose it is |
| LieDown, GetUp, GetUpDown, GetUpTrip, Tech | She does not sit up: the barrel straightens under her and stands her up like a folding rule |
| LedgeCatch, LedgeGetup, LedgeRoll, LedgeJump, LedgeTrumped | One claw takes the edge, the wings do the rest |
| Respawn | Let down with her arms folded, through her own list: wings, claws, gun. None of it is for you |
| Clap | Beaten: only the small hands clap, slowly |
| Trophy, TrophyHold | Won: the cup goes up in one claw, straight to where everyone can see it, and stays. She is looking at you, not at it |

### Where the blows land
Measured on the clips (2026-12-30) at 23 units to the metre, from the point between her feet, for the hitboxes of stage 4. Behind her is minus.

| Move | Frame | What lands | Ahead | Up |
|---|---|---|---|---|
| jab1 | 4 | claw.l | 11.8 | 14.9 |
| jab2 | 5 | claw.r | 12.8 | 13.1 |
| jab3 | 8 | claw.r | 12.4 | 6.4 |
| dashAttack | 8 | ahead | 12.3 | 8.1 |
| ftilt | 9 | muzzle | 22.5 | 14.1 |
| utilt | 7 | needle | 2.8 | 22.6 |
| dtilt | 7 | hose | 15.1 | 0.0 |
| fsmash | 19 | muzzle | 26.6 | 12.5 |
| usmash | 16 | muzzle | 3.1 | 20.8 |
| dsmash | 12 | boot.l | 14.2 | 2.1 |
| dsmash | 12 | boot.r | -11.9 | 2.1 |
| nair | 7 | needle | 0.4 | 28.0 |
| fair | 9 | claw.r | 10.5 | 15.0 |
| bair | 10 | needle | -11.0 | 12.9 |
| uair | 7 | claw.r | 1.7 | 27.9 |
| uair | 10 | claw.l | 1.7 | 27.9 |
| uair | 13 | claw.r | 1.7 | 27.9 |
| uair | 16 | claw.l | 1.7 | 27.9 |
| uair | 19 | claw.r | 1.7 | 27.9 |
| uair | 23 | claw.l | 0.5 | 29.1 |
| dair | 15 | needle | -0.7 | -0.1 |
| grab | 8 | claw.l | 12.5 | 14.0 |
| dashGrab | 11 | claw.l | 13.3 | 11.7 |
| pivotGrab | 9 | claw.l | 11.4 | 17.6 |
| pummel1 | 4 | claw.r | 11.2 | 12.8 |
| pummel2 | 4 | claw2.r | 7.8 | 12.4 |
| pummel3 | 4 | claw2.l | 7.2 | 12.3 |
| fthrow | 26 | muzzle | 13.7 | 19.6 |
| bthrow | 28 | boot.l | -7.6 | 16.0 |
| uthrow | 28 | muzzle | 8.4 | 19.7 |
| dthrow | 34 | claw.l | -8.5 | 2.8 |
| sspecial | 16 | claw.l | 14.9 | 12.6 |
| pinClawR | 5 | claw.r | 9.0 | 2.5 |
| pinClawL | 5 | claw.l | 9.0 | 2.5 |
| pinNeedle | 9 | needle | 5.6 | 0.6 |
| super1 | 12 | needle | 11.7 | 10.9 |
| super1 | 103 | needle | 10.5 | 8.5 |
| uspecial | 9 | ahead | 4.5 | 20.2 |
| getupAttack | 15 | needle | 8.9 | 13.7 |
| getupAttack | 21 | needle | -8.4 | 14.5 |
| getupAttackDown | 14 | needle | -2.7 | 0.4 |
| getupAttackTrip | 12 | muzzle | 21.4 | 8.6 |
| ledgeAttack | 22 | muzzle | 2.6 | 9.1 |

## Feedback

- 2026-12-30, model, first version: **denied** by the owner. Main forearms too thick; the pincers must be the same with and without the mask, poking out through holes in it;
  head "egg shaped", to be modelled from `handoff/wasp/morana-head-views.webp` (jaw line, eye size, shape and spacing, brow ridges, antennae, mandibles, every crease);
  richer yellow skin, deeper black boots. Also: no long rounds of tests, show the model and ask.
- 2026-12-30, model, second version. The owner: the blue eyes in `morana-head-views.webp` were an error in the picture, back to **brown**;
  darken the eyelids and eye bags to match the reference. No other complaint was made.
- 2026-12-30, model, third version (brown eyes, dark lids and eye bags): **approved** by the owner. Stage 2 started: idle, walk, run and jump only; no full moveset yet.
- 2026-12-30, sample clips (idle, walk, run, jump with rise, fall and landing): shown to the owner in `handoff/wasp/animations/`: **approved** the same day, no changes asked for. Stage 3 (the whole moveset) started; making her playable still waits for a yes.
- 2026-12-30, whole moveset: first version finished, filmed to `handoff/wasp/moveset/`: **approved** by the owner the same day ("Make her playable"). Stage 4 started, with two notes: the gas of her Final Smash must be large, a radius of about **half the stage's length**; her gas and her liquid need **a more yellow tint**.
- 2026-12-30, playable, first version (waiting for the owner): her cloud's radius is half the floor's length on any stage (`final.share` in `moves.py`), the camera goes out to its edge, solid gas is always drawn behind the
  fighters and only thin haze in front. Found by playing her and put right: light swipes had a magenta trail (from the shared `Slash_Light` preset), a grabbed fighter stood out of her claw's reach (`holdAt`), and whoever is on
  the needle hung flat instead of standing on it (`victimPose`).

- 2026-12-30, owner: in the crouch and the crawl the barrel was "pointed so high". It trails behind her now, about level with the floor.
- 2026-12-30, owner: "Try a new look for her": the mask pushed up on top of her head, pulled down with the hand that doesn't take the gun for the neutral air, her own mist and her Final Smash. Built and seen in the game; **waiting for the owner's yes or no**.
- 2026-12-30, owner, back throw: "the opponent's model should not lay horizontal": they stand upright and face her, so her boots press on their torso.
- 2026-12-30, owner, down throw: the first one (carried round, slammed on their back) "was misunderstood". Lifted by the throat, held briefly, then pulled to the ground by the neck, her arm crossing over as she turns. **Approved** by the owner the same day ("All good").
