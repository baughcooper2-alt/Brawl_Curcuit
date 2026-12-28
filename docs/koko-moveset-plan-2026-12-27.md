# Koko: two movesets of his own (built 2026-12-27; not play-tested by the owner yet)

Asked by the owner on 2026-12-27: "back to fixing koko to be more unique as well", after Darwin's 18 new moves. The owner's answer:
"we should have seperate movesets for when the guns are in hands and mechanical hands i like the moves you gave tyhough". So the plan below was
built, and every other move the stances still shared was split as well. What was built is in the next section; the plan follows as written.

## What was built

Poses `tools/anim/koko_tricks.py`, numbers `tools/anim/koko_tricks_data.py`, effects `EffectsView.KokoTricks.cs`, checks `KokoKitChecks.cs`.
Start: the first frame that hits. Damage is before staleness.

| Arm Stance | What he does | Start | Damage |
|---|---|---|---|
| Jab 3 | both metal arms clap shut on them, one from above, one from below | 9 | 6 |
| Dash attack | the arms plant ahead of him and he pole-vaults, both feet out | 12 | 13 |
| Up tilt | the arms swing up from in front and behind and cross overhead like shears | 7 | 11 |
| Down tilt | one arm along the floor hooks an ankle and pulls them toward him | 8 | 7 |
| Up smash | up on the arms like stilts, then both blasters clash overhead | 15 | 18 |
| Down smash | the claws grip the floor, he whirls round on them, legs out | 16 | 15 |
| Neutral air | the arms windmill, four hits | 8 | 13 in all |
| Forward air | both arms hammer down; late and low, the tip knocks downward | 11 | 15 |
| Back air | both blasters fire behind him, and the kick pushes him forward | 12 | 15 |
| Up air | one arm, then the other, straight up like pistons | 8, 14 | 5 + 9 |
| Down air | a pogo stick: he bounces off people, shields and the floor | 12 | 13 |
| Forward throw | whirls them round twice and lets go | 30 | 12 |
| Back throw | over his head and slammed down behind (a suplex) | 19 | 12 |
| Up throw | held up on both muzzles, then both fire | 20 | 11 |
| Down throw | four drum hits, then one with both arms | 25 | 7.8 in all |

| Hand Stance | What he does | Start | Damage |
|---|---|---|---|
| Forward tilt | throws a spinning blaster; it hits again coming back, and his tail catches it | 6 | 5 + 3 |
| Up tilt | a backflip kick, with a shot up on the way over | 5 | 5 |
| Down tilt | the tail sweep, as before; the end of the tail now trips | 5 | 4 |
| Up smash | spins on his tail, both blasters firing straight up | 11 | 11.8 in all |
| Down smash | drops into the splits and shoots both ways | 11 | 10 |
| Neutral air | a cartwheel with a shot each way | 5 | 7 |
| Forward air | turns his back and cracks his tail like a whip; the tip is strongest | 6 | 9 |
| Back air | a mule kick with both feet | 7 | 10 |
| Forward throw, down throw | as before, now weaker and shorter than the arms' | 19, 20 | 5, 3 |
| Back throw | leaps over them, lands facing the other way, shoots them in the back | 24 | 8 |
| Up throw | tosses them up and keeps them there with four shots, then a double | 36 | 8 |

Rules kept from the owner: arms slow, long and strong; hands quick, close and light; the arms' tilts out-reach the hands'; back air and up smash
are still the finishers. In 280 level 9 computer fights he won 49% (44% before).

The swing trail follows the metal arms or the tail when `hitfx.json` says so (`trailPart`: `rig` or `tail`); before, it was drawn at his own
hands, which hang still in his air moves. Shots have no swing trail.

His pistons were also too short for their stroke, so at full reach the claw came apart from its arm; `tools/rigfix/koko_rods.py` made them longer.


## What is wrong now

- Nearly every move is a punch, a pistol-whip or a blast. The effects differ; the idea does not.
- The stances differ in speed and strength more than in what he does. Neutral air and forward air use the same clip in both, and all four
  throws have the same frames, damage and launch in both.
- The metal arms mostly carry the guns. They never climb, grip the floor, lift him or swing him, though he is a monkey with four arms.
- His tail does one attack.

## The idea

- **Arm Stance: the arms are a climbing machine.** They grip, plant, lift and throw him about. Slow, long, knockouts.
- **Hand Stance: a trick-shooting acrobat.** Flips, slides, tail and guns. Fast, close, combos.
- Darwin invents a new gadget for each move; Koko has one machine and finds a new way to use it each time. No new gadgets, so they stay apart.

## Arm Stance

| Move | New idea | Job |
|---|---|---|
| Jab 3 | both metal palms clap shut on them | pushes away |
| Dash attack | arms plant, he pole-vaults into a two-foot kick | longest dash attack he has, knocks away |
| Up tilt | a claw snaps shut overhead and flings them up | anti-air |
| Down tilt | an arm slides along the floor and yanks their ankle toward him | pulls in instead of pushing |
| Up smash | arms lift him like stilts, guns clash overhead | tall finisher, still frame 15 |
| Down smash | claws grip the floor, he whirls round on them, feet out | both sides |
| Neutral air | arms windmill round him | several hits |
| Forward air | both arms hammer down from above | strong; the far tip knocks downward |
| Back air | fires both guns behind; the kick throws him forward | still his finisher (15%, frame 12), now also moves him |
| Down air | arms reach down like a pogo stick, he bounces off whoever or whatever they hit | bounce |
| Forward throw | arms whirl them round twice and let go | knockout near the edge |
| Down throw | arms drum them into the floor | combo start |

## Hand Stance

| Move | New idea | Job |
|---|---|---|
| Forward tilt | tosses a spinning gun out and catches it with his tail | hits out and back |
| Up tilt | backflip kick, one shot up as he turns over | combo |
| Neutral air | cartwheel, a shot each way | combo |
| Forward air | tail whip | quick, long for this stance |
| Back throw | vaults over them, shoots them in the back | |
| Up throw | tosses them up and juggles them with shots | |

## Kept

Specials, Swap Blast, Overcharge, both power moves, the ultimate, forward smash, hand jabs, smashes and emotes.

## Limits to hold

- The owner's stance rules stay: Arms slow, long, strong; Hands fast, close, weak. Start frames and damage begin from today's numbers.
- Overcharge must still load only from hand shots, so new hand moves that drop a shot need their load checked.
- Pulling, bouncing and back air's push are new movement: check for endless combos and for getting home too easily, then the computer fights
  for balance (Darwin's 18 came out at 57% of 504).
- Guns stay fixed to the metal claw in the skeleton; the thrown gun is a separate copy while the held one is hidden.
