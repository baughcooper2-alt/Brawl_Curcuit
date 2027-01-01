# What our game already does

Read from the code and data on 2026-12-31, not checked in play. Look again before relying on a detail. Code paths
are under `BrawlCircuit/Assets/BrawlCircuit/`, data under `BrawlCircuit/Assets/StreamingAssets/data/`.

## Timing

Attacks end and control returns when the move's `total` frames are up (`Sim/Engine/Actions.cs`). There is no separate cancel frame, so a clip's last key is
the pose the player gets control in. Jabs can go on earlier through their `window`.

Middle value of first hit ÷ total frames, for each fighter's jabs, tilts and smashes:

| Fighter | | Fighter | | Fighter | |
|---|---|---|---|---|---|
| Grudge | 20% | Darwin | 24% | Finn | 27% |
| Kroakus | 21% | Jackpot | 25% | Maverick | 27% |
| Kurenai | 21% | Scourge | 25% | Morana | 27% |
| Kaiser | 23% | Briggs | 27% | Cairn (Tuga) | 28% |
| | | | | Koko, Echo | 29% |

That is inside Smash's usual fifth to third. The latest is Briggs' down smash (28 of 62). Longest: Cairn's down smash (84), and Cairn's and Scourge's forward smashes (74).

## Hit reactions

`Runtime/View/HitReactor.cs` chooses the clip in this order: launched, `launch`; strong and on the ground, `hitStagger`; otherwise by direction, `hitFront`, `hitBack`, `hitAbove`,
`hitBelow` or `hitAir`; otherwise `hit`.

- Above and below come from which way the blow **pushes**, not where it lands.
- Where it lands is used for a bend added on top of the clip: a high hit snaps the head, a low one folds the body. That covers part of Smash's high/mid/low.
- **Kaiser and Grudge have only `hit`, `hitHeavy` and `launch`.** In `models.json` the rest of the roster also has the five directional clips and `hitStagger`. These two are the clearest gap.
- `docs/animation-hit-review-2026-12-30.md` lists what looked wrong, fighter by fighter. Its note that Darwin, Koko and Echo lack directional clips is out of date.

## Faces

`Runtime/View/FighterView.Face.cs` runs on top of every clip: gritted teeth or focus in the wind-up, a shout that opens about two frames before the hit, a grin if it
landed, a wince or scream when hit, shock when launched, blinking and watching the nearest rival at rest. The size follows the damage.

- `KindOf` sets each fighter's jaw angle, lids, and how cocky, fierce or sour they are. This is where a jaw that opens too little is fixed.
- A fighter's own faces for their own moves go in a method like `KroakusFace`. Preview all expressions with `tools/fighters/kit/faces.py`.

## Facing

The model turns to face left. A move registered under its name plus `Left` is used instead on that side. In `models.json`:

- Many: Maverick (20), Cairn (13). Some: Morana (5), Darwin (3).
- **Only a left taunt or two:** Kaiser, Grudge, Echo, Kroakus, Briggs, Finn, Scourge, Jackpot, Kurenai, Koko. Their attacks need looking at from both sides.

## Squash

`HitReactor` squashes the whole body on landings, launches and bounces. It keeps the volume by widening as it flattens. Inside clips, only soft parts change size so far (Finn's belly and cheeks, Morana's ruff); no
fighter's `gear.py` grows a fist.

## Blending

`TransitionFrames` in `Runtime/View/FighterView.cs`: into a move 2 frames, move to move 3, into a hit or launch 4, out of a launch 8. A move's `swing.blendIn` and `swing.blendOut`, and the rig's
own blends, override these.
