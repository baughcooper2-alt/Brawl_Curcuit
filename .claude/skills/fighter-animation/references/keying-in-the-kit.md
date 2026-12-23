# Keying in tools/fighters/kit

Clips live in the fighter's `acts.py` and `clips.py`. Read the head of `kit/motion.py` for the pose vocabulary and an
existing `acts.py` for syntax only. Do not take its timings.

## What the interpolator does, and how to work with it

`motion.at` blends **every** value between two keys on one shared ease. With only wind-up, impact and settle keys, the
hips, chest, head and hands start, peak and stop on the same frame. This is the main reason clips look bland.

**Overlap.** Insert in-between keys in which some parts have moved on and others have not:

```python
# (frame, pose, ease INTO it). WIND and HIT are full key poses; the hit is on frame 18.
(14, WIND),
(16, key(WIND, hip=HIT['hip'], lean=HIT['lean'], la=HIT['la'], ra=HIT['ra']), 'in'),     # hips and feet go; the arm drags
(17, key(HIT, Rat=ARM_LATE), 'lin'),                                                     # chest whips through; hand still behind
(18, HIT, 'lin'),                                                                        # the hand arrives
```

`key(b, **kw)` copies `b` and changes only what is named; `L=` / `R=` set a whole arm, `Lat` / `Rat` only the wrist's
place. Values you do not name stay as they were in `b`, which is what makes a part drag.

- Fast moves have room for only a frame of lead. Heavy ones can use 2 or 3. On a 3-frame jab, put the offset in the
  wind-up and the follow-through instead.
- Avoid `'io'` between closely spaced keys: it stops the motion at each one. Use `'in'` into the action, `'lin'`
  through it, `'out'` after it.
- Hands are carried by the chest unless `w=1`, so a chest that leads already moves the hand. To make the hand drag, hold
  its place back.

**Arcs.** Hand and foot positions travel in straight lines between keys. Add a middle key off the line for any swing,
and turn the wrist through it.

**Overshoot and settle.** After the impact, key a pose past it, then a smaller return, then a settle with a different
part arriving last. For example: hand at +2 frames, hips at +4, head and free arm at +7.

**Secondary motion.** `gear.swing` and `trail` make hair, cloth and tails follow by themselves. They follow the body, so
they cannot rescue one that moves as a block. A new fighter's `gear.py` needs its own lags and limits.

**Alive holds.** Use `live=` for breath, tremble and strain. A held pose with nothing moving looks frozen.

## What the game does at the ends of a clip

Verified in `FighterView.cs` (`TransitionFrames`, `MoveSel`) in December 2026. Check again if clips behave otherwise.

- The clip is time-warped so that its impact lands on the first active frame. `mvs()` works that fraction out from
  `moves.py`; `impact()` there gives the frame.
- The view blends into a move over about 2 frames by itself. A key of the stance at frame 0 therefore delays the
  wind-up a second time. Start at, or most of the way to, the wind-up pose. Follow-ups such as jab 2 start from the end
  of the previous clip.
- The view blends out of a move to idle over about 10 frames. The last key need not be the exact stance. A settled but
  still characterful pose, on its way back, keeps the recovery alive.
- Hits blend in over about 4 frames, during hitstop. Put the extreme pain pose at frame 0.
- The model turns to face left; it is not mirrored. A clip that hides its action or face on that side can have a second
  version registered under the move's key plus `Left`.
- Besides `hit` and `hitHeavy`, the view looks for `hitFront`, `hitBack`, `hitAbove`, `hitBelow`, `hitAir` and
  `hitStagger`. Add them for a new fighter so that reactions depend on where the blow landed.

A move's `swing` settings (`blendIn`, `blendOut`, `hold`, `windup`, `follow`, `smooth`) can override the feel. Try to
fix the clip first.
