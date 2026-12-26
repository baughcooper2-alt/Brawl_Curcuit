# Echo: motion brief

Written 2026-12-23. The full kit and the owner's words on each move are in `docs/echo-moveset.md`.

## Character

- **Said by the owner:** sprint leans 30-35 degrees with a rigid spine, high knees, an aggressive push-off, both arms straight back and
  the wings narrow; jog leans 15-20 degrees with the arms slightly behind; the walk is upright and steady.
- **Inferred:** light and sharp. He leads with the head, and his wings and ears arrive a few frames after his body.

## Rules for changing his clips

- Runs and walks: change the numbers in `tools/anim/bound.py`, not the clips. It needs a model that has not been through `supple.py ... linger`.
- His size there (`SIZE`) is measured in the game. If the game draws him at another size, measure it again or his feet will slide.

## Feedback

- 2026-12-23: the owner: "for koko and echo their runs feel and look like they are sliding", and "smoothen out the rest of the moves".
  Run, jog and walk rebuilt; moves that stood still now carry on and settle. Awaiting the owner's verdict.
- 2026-12-23: fixed the drift at his slowest walk, and bent his elbows there: his claws were scraping the floor.

## On the podium (2026-12-23)

The owner: "create for all characters a clapping animation for 2nd and 3rd place and then when you are first you are holding the trophy up showing it off".

**Trophy:** nearly as big as him: a heave, the wings snap open, a wobble, and it is up beside his face. **Clap:** small, quick and sulky, looking away. Made by `tools/anim/podium.py`. (The character of each is inferred, not the owner's words.)
