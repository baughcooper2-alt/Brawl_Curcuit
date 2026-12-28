# Koko: motion brief

Written 2026-12-23, after his two stances were built (`docs/koko-moveset-2026-12-23-stances.md` has the full kit and the owner's notes).

## Character

- **Said by the owner:** a compact, big-headed mechanic monkey; two blasters; Arm Stance (the backpack's arms hold them) and Hand
  Stance (his own hands do); a lifted tail in sprint and crawl; a clear hand-off when he swaps; sturdy for his size.
- **Inferred:** cocky and quick. He leads with the chest, grins at the target, and lets the machine do the heavy work: in Arm Stance the
  metal arms kick back and his body braces against them; in Hand Stance his shoulders take the recoil and the free claws balance him.

## What makes each stance read

| | Arm Stance | Hand Stance |
|---|---|---|
| Outline | blasters high either side of his hair, hands empty | blasters low in front, open claws up behind |
| Rhythm | slow wind-up, one big shot, long settle | short, even beats; little settle between shots |
| Neutral special | both barrels at once, thrown back a step | left, right, left, right while he walks |
| Close hits | fists, wrench and tail | pistol-whips; claws do the grabbing |

## Two movesets (2026-12-27)

- **Said by the owner:** "back to fixing koko to be more unique as well"; "we should have seperate movesets for when the guns are in hands and mechanical hands".
- **Arm Stance, a climbing machine:** the arms plant, vault, lift, whirl and drum; he is what they throw about. Heavy wind-up, one hard stop, long settle.
- **Hand Stance, a trick-shooting acrobat:** he turns over, round or upside down in nearly every move, tail as a fifth limb, and lands cocky.
- (Inferred) One machine used a new way each time, never a new gadget: gadgets are Darwin's.
- The metal arms must work in the plane he fights in (one ahead and one behind, or one above and one below). Out to his sides they can't be
  seen from the match camera: the first clap, shears and stilts were posed that way and had to be redone.

## Rules for changing his clips

- A gun in his hand must never drift off it: it rides the metal claw in the skeleton, so `ease_snaps.py` puts it back after smoothing.
- Reach: his own hands are shorter than the metal arms. Hit places are measured from the clip (`apply_moveset.py`).

## Feedback

- 2026-12-23: the owner wants the guns back (an empty-handed set was made and dropped).
- 2026-12-23: the owner: "for koko and echo their runs feel and look like they are sliding", and "smoothen out the rest of the moves".
  Run, jog and walk were rebuilt (`tools/anim/bound.py`): a planted foot moves back exactly as fast as the ground, both feet leave the
  floor between running steps. Moves that stood still now carry on and settle (`supple.py ... linger`). Awaiting the owner's verdict.

## On the podium (2026-12-23)

The owner: "create for all characters a clapping animation for 2nd and 3rd place and then when you are first you are holding the trophy up showing it off".

**Trophy:** a crouch, a hop, and it is pumped up beside his head in his right fist (his head is too big to reach over). **Clap:** fast and bouncy. Made by `tools/anim/podium.py`. (The character of each is inferred, not the owner's words.)
