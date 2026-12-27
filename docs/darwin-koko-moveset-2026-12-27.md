# Darwin and Koko: second moves (2026-12-27)

What the owner asked for, and the numbers built from it. "Asked" lines are the owner's; the rest is our reading of them.

## Koko

- **Asked:** split the stances clearly. Arms: slow, long reach, knockouts. Hands: fast, close, combos, weak knockouts.
  - Arms: tilts on frames 8 to 10, up smash 15, back air 12, forward smash 22. Hands: tilts on 5 and 6, aerials 5 to 9, smashes 11 to 15,
    and their knockback grows slowly, so they string together but do not finish.
- **Asked:** make swapping a move. Down special within 18 frames of landing a hit cuts the attack short into **Swap Blast** (`swapBlast`,
  and `swapBlastH` out of the Hand Stance): a small blast round him on frame 5, the blasters change hands on the same frame, and he is
  free again on frame 18. Hands to Arms pushes them out to where the metal arms reach. Arms to Hands pops them up close.
  One Swap Blast every 90 frames, so it extends a combo once and never loops.
- **Asked:** one real finisher. Arm-stance back air (15%, frame 12) and up smash (17%, frame 15).
- **Asked:** bring back Overcharge. Every shot that lands from his hands loads the cannon by 1 (the smash's beam by 3), up to 10. Full, the
  next shot from the arms is bigger and harder: 1.7 times for the heavy shot, 1.3 for the smash's beam. A knockout empties it.
- **Asked:** longer arm tilts. All three are now done with the metal arms, their pistons out, and reach past his fists.

## Darwin

- **Asked:** a gauntlet takes one second to build. It is on by frame 48 of 60. The left hand's is used up first, so with one gauntlet
  on it is always the right hand's.
- **Asked:** a different moveset with one gauntlet and with two.
  - **One gauntlet** (moves ending `G1`): a brawler with one heavy right hand. Everything is a single, committed blow, a step slower and longer
    than bare-handed. Jab is a straight into an uppercut hook.
  - **Two gauntlets** (`G2`): both hands, no rest. One-twos, claps and double hammers: quicker, wider, two hits where the other set has one.
    The forward smash fires a shock wave along the floor, and the down air buries whoever is standing under it.
  - Every attack in both sets that lands uses one of the gauntlet's 5 blows, however many times it hits. The last one breaks the gauntlet
    and hits hardest (1.35 times; the others 1.1). The bonus started at 1.3: he then won 71% of 168 computer fights, and 50% of 280 at 1.1.
- **Asked:** better power moves, with more of his genius in them.
  - **SUPER 1, BRAINSTORM** (1 bar): he thinks so hard that a storm cloud leaves his head, follows the nearest rival and strikes three times.
    It stops just before each strike, so running clear of it is the way out.
  - **SUPER 2, MIND SLAM** (2 bars): a ring closes on every rival near him. Whoever is still in theirs when it shuts is lifted by his mind, carried in
    front of him and slammed into the floor with his fist, and the floor bursts.

## Motion

Darwin with one gauntlet leads with the right shoulder: the metal fist is heavy, so it drags him forward and he recovers round it.
With two he is squarer and springs from side to side, fists always up. His supers are done with the brain, not the arms: the head leads, the brain
swells, and the hands only point. Koko's metal arms start late and arrive hard while his own body braces against them; his own hands stay quick and small.

## Building the clips

`tools/anim/darwin_moveset.py` and `koko_moveset.py` hold the poses, `darwin_gauntlets.py` and `koko_split.py` wrote the numbers (each was run once).
The face's bones must stay out of the clips: the game moves them itself, and a bake writes the eyes at 33 times their size.
`tools/rigfix/add_clips.py` now leaves them out.
