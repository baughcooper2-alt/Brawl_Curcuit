# Movement, weight and ground contact (2026-12-27)

Fighters used to look as if they slid across the floor. This is what caused it, what changed, and how to tune it.

## What was wrong

1. **Swinging feet skimmed the floor.** In a run, Kaiser's, Grudge's and Briggs' feet never left it, so every step looked dragged.
2. **Nothing held a planted foot** while walking, running, dashing, braking or turning. Only attacks, shields and standing had planted feet.
3. **Dash clips ran on the clock**, not on how fast the body was going.
4. **Letting go of a dash glided.** The fighter went straight to standing and coasted about 15 frames, up to 1.7 body heights,
   on ordinary friction. A run braked twice as hard as a dash.

The run clips' stride lengths were fair. Simply raising friction or lowering speed would not have fixed 1 to 3.

## What changed

**Feet (drawing only).** `FighterView.Steps.cs`: every foot is planted or in the air. A planted foot stays where it touched
the floor and rolls heel to toe while the body passes over it, until the leg runs out or the clip swings it on. A swinging foot
is lifted clear. While braking, turning or standing the feet stay, and one that is left behind takes a step of its own. Hands
count when the clip puts them on the floor (Finn, Kaiser and Grudge on all fours, Darwin's knuckles). It follows the body's real
movement on screen, not the stick, and works at any frame rate. Going into an attack, the standing foot is handed over so it does
not jump. Feet that shuffle inside an attack clip take a low step.

**Weight (rules).** Each fighter's `ground` block in `data/characters/<id>.json`:

| | brake | dashRise (frames to full dash speed) | runTurn (frames) |
|---|---|---|---|
| Darwin, Briggs | 1.7 | 4 | 8 |
| Scourge | 2.7 | 3 | 7 |
| Finn | 2.0 | 3 | 7 |
| Kaiser | 2.1 | 2 | 6 |
| Grudge | 2.0 | 2 | 6 |
| Kroakus | 2.1 | 1 | 5 |
| Koko, Echo | 2.4 | 1 | 5 |

`brake` multiplies the fighter's own `traction`, and now applies to a released dash as well as a run. Scourge's is high because
his traction is the lowest. Wet floors, attacks, knockback and moves that slide on purpose are untouched. Top speeds, acceleration
in a run, jumps and knockback are unchanged.

**Weight (drawing).** Knees give on landing by how fast they fell, a little on every running step, before a dash and while
braking. Heavy bodies sink further and come up slower. They lean into speed and back against it. Everyone but Darwin
takes longer strides, so fewer steps (more below). Step sounds and dust now come at the moment a foot really lands. Darwin and Briggs shake the
ground very slightly when they run, and a little more when they land from high up; Scourge and Finn less.

**Slower legs and arms (asked for after the first preview).** Everyone but Darwin cycled so fast that the movement could not be seen.
Longer strides slow the clip for the same ground speed. Frames for one full run cycle (two steps), at 60 a second:

| | first | now |
|---|---|---|
| Darwin | 17 | 17 |
| Koko | 15 | 22 |
| Kaiser | 15 | 23 |
| Grudge | 11 | 22 |
| Echo | 14 | 20 |
| Kroakus | 11 | 21 |
| Briggs | 12 | 26 |
| Finn | 13 | 22 |
| Scourge | 19 | 24 |

Walks slowed too: Briggs 18 to 34 frames, Koko 18 to 25, Echo 16 to 25, Kroakus 16 to 28, Finn 17 to 27, Scourge 30 to 33. Ground speed is
unchanged. The settings are `strideLength` (run) and `walkStride`.

## Results

How far the carrying foot slid, as a share of how far the body went (60 frames a second):

| | run before | run now | tap dash before | tap dash now |
|---|---|---|---|---|
| Darwin | 39% | 8% | 74% | 20% |
| Koko | 58% | 9% | 88% | 7% |
| Kaiser | 62% | 2% | 86% | 7% |
| Grudge | 45% | 2% | 85% | 14% |
| Echo | 65% | 5% | 96% | 5% |
| Kroakus | 68% | 2% | 91% | 7% |
| Briggs | 63% | 3% | 79% | 6% |
| Finn | 65% | 5% | 86% | 10% |
| Scourge | 65% | 4% | 92% | 6% |

Walking slides 1 to 3% now, from 12 to 48%. The twelve scenes were also run at 30 and 144 frames a
second and the feet hold there too (four of them again with the slower legs).

**Balance.** 1,152 level 9 one-on-one computer matches: Echo 69%, Kroakus 66, Finn 57, Kaiser 49, Koko 47, Scourge 47, Darwin 46,
Grudge 38, Briggs 30. In 288 matches just before this change Koko won 58% and Briggs 38%, so those two may have lost a little.
All the rules checks pass.

## What is left

- **Dash attacks still slide.** They are lunges, and their clips hold a pose. A real fix is new footwork in those clips.
- **Koko and Echo are off the ground for more than half of a run.** Their legs are short for their speed, so it reads as bounding.
- **Finn's forward tilt** throws his back feet about in the clip itself.
- Nobody has felt this with a controller yet.
- Moving platforms and edges were seen in ordinary matches, not measured scene by scene.

## Tuning

- **How it looks:** `Resources/BrawlCircuit/LocomotionSettings.asset` in the Inspector, for everyone and per fighter: step height, foot
  lock, foot IK strength, stride length, playback limits, lean, landing / step / brake compression, recovery time, step dust, ground shake.
- **How it plays:** walk, dash and run speed, traction and the `ground` block in the fighter's JSON. They stay out of the Inspector asset
  because online matches need every player to have identical rules.
- **Debug overlay:** the 9 key in training, dev mode or the editor. Speed, heading speed, acceleration, grounded, clip and its playback
  speed, traction, which feet are down, how far they slid; green rings mark planted feet.
- **Measure it:** menu Brawl Circuit / Foot Slide Report (play mode).

## Files

New: `Runtime/View/FighterView.Steps.cs`, `LocomotionSettings.cs`, `LocomotionDebug.cs`, `Editor/FootSlideReport.cs`,
`Resources/BrawlCircuit/LocomotionSettings.asset`. Changed: `Runtime/View/FighterView.cs`, `FighterView.Layers.cs`,
`Runtime/GameLoop.cs`, `Runtime/UI/GameUI.cs`, `Sim/Data/GameData.cs`, `Sim/Engine/Actions.cs`, and the nine fighters' JSON.

## Dash attacks (2026-12-28)

The feet now take steps in dash attacks too (`FighterView.Steps.cs`, `Lunge`): low, quick ones, except in the attacks that really
slide, fly or roll (the `Glides` list there). Share of the attack a planted foot slides, before and after: Kaiser 38% to 4%, Briggs
46% to 7%, Scourge 47% to 5%, Darwin 78% to 42%, Echo 87% to 58%, Cairn 45% to 32%, Koko 34% to 29%. Grudge, Kroakus and Finn pounce
or slide by design and are unchanged.

## Runs matched to their steps (2026-12-30)

The owner: Koko and Echo ran too fast for their legs, Finn slid through his gallop; make each step move them, as Darwin's do. For every
fighter but Darwin, Tuga, Scourge and Maverick the ground speed came down and the stride was measured again from the clip, so the legs keep
the pace they had or slower. New in `LocomotionSettings`: `stepPush` (how much the body gains as a foot pushes off and loses as one lands;
drawing only), `pushAt` (when in the step) and `gallop` (one push for all four feet: Finn).
Run speed before and after: Koko 1.7 to 1.3, Echo 1.75 to 1.3; Finn now 1.4, Kroakus 1.55, Briggs 1.25, Kaiser 1.5, Grudge 1.45, Jackpot 1.5, Kurenai 1.55.
