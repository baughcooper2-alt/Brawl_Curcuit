# Attacks

From entries 1, 2, 3, 4 and 12. Pictures in brackets are explained in [picture-guide.md](picture-guide.md).

Fix four things before keying: the idle pose, the hit pose, the frame the hit comes out, and the total frames. The last two come from `moves.py`.

## Idle

The base of almost every action. Make it solid on the ground and in the air (01-05), then leave it alone.

## Wind-up

- **Change the whole outline on frame 1.** Head height, facing and weapon side can all change at once (02-03, 02-04, 01-06 to 01-07).
  Easing out of idle hides that the press was accepted.
- **Oppose the hit.** Coil before extending, sink before rising, turn away before turning in (01-02 against 01-03, 04-09 against 04-10).
- **Load heavy moves.** Without a real wind-up they land without weight. Very fast jabs can have almost none (02-05, 02-06). The
  frames available decide how much; do not add frames for it.
- **Hold the load, then strike fast.** DK's arms are still fully back two frames before his hit (04-15). Spend the time on the
  wound-up pose, not on a slow drift toward the target.
- **Charged moves hold this pose**, so it must stand up as a picture, with a tremble that shows strain.
- **It warns the opponent** (01-08). Two moves with different answers should not share a wind-up.

## The hit pose

Hitstop freezes it, so it is what players remember. If it fails, the move fails.

- Exaggerate until it reads from the farthest camera.
- Make one long line through the body into the striking part (01-03, 03-01, 04-06).
- Twist the torso. A flat side-on torso has no punch.
- Break symmetry, even with both arms in the blow: turn the head, stagger the hands (03-03, 03-04). Full symmetry only when it is the joke.
- Keep all four limbs separate, with background showing between them (03-08, 03-09).
- Before redoing a weak pose, try a small twist with the weight pushed over the front foot (03-10 to 03-12).

## Where a swing stops

- **Hitstop should catch the weapon after it has swung out**, slightly past the peak (03-05, 12-03). Caught before that, it loses the
  feeling of a hit. HQ's text for entry 3 says the reverse; see its correction.
- In our game the clip's impact is lined up with the first active frame, so key the impact pose itself a little into the swing.
- Keep the strike on the fighting line. If it veers toward or away from the camera it looks like a miss, even if the numbers hit (03-06).

## Hit areas

- They are larger than the limb on purpose (12-01, 12-02). The limb must still travel through them.
- Do not move a hitbox to excuse a badly placed clip. That widens the gap between what is seen and what hits. Fix the motion.
- Some mismatch is fine for fun. A limb in a different place from its hit is not.

## Follow-through

This is most of the move and stays on screen longest, so animate it as carefully as the strike, right to the end.

- **Hold the attack's shape as long as you can**, and let weight and momentum carry on past the hit (04-03, 04-07, 04-19).
- **Never ease evenly back to idle**, and never stand around in something close to it while the player is still locked.
- **When control returns, look ready but not reset** (04-04, 04-08, 04-16). Here control returns when the move's `total` frames are up, so this is
  the last key of the clip. Idle comes afterwards, in the blend.
- **Let loose parts finish last** (04-07, 04-12).

## Timing reference

Read from the pictures for entry 4. The transcript says hits come at about a third to a quarter of the move, a fifth if fast, and
that few smashes last more than a second. DK shows that a heavy move may go later.

| Move | Hit frame | Control returns | Hit comes at |
|---|---|---|---|
| Rosalina | 7 | 38 | 18% |
| Marth | 8 | 34 | 24% |
| R.O.B. | 15 | 55 | 27% |
| Mario | 15 | 48 | 31% |
| Donkey Kong | 22 | 55 | 40% |

Use this to understand the proportions, never as numbers to copy. Our moves already sit in this range ([our-game.md](our-game.md)), so weak
attacks here are usually a posing problem, not a frame-data one.
