# Animation principles

Distilled from ten Masahiro Sakurai videos on animation for Super Smash Bros., plus this project's own rule on
personality. They are principles for a side-view fighting game, not a style to copy.

- [Personality](#personality)
- [Exaggeration](#exaggeration)
- [The four parts of an attack](#the-four-parts-of-an-attack)
- [The impact pose](#the-impact-pose)
- [Stance and posing](#stance-and-posing)
- [Movement clips](#movement-clips)
- [Taking damage](#taking-damage)
- [Hitboxes](#hitboxes)
- [Facing and blending](#facing-and-blending)

## Personality

Start from who the character is: the described personality, how that archetype would move, and any direction on how a
move should look and feel. Two characters doing the same punch should differ in what leads, how much they commit, their
rhythm and how they recover, not only in the arm's position. The body matters as much as the mind: weight, limb length
and props rule some motions out and suggest others.

## Exaggeration

- Too little is the everyday problem and too much is rare. The action is small on screen and over quickly. Push past
  the point that seems enough, then judge at game size.
- Strict anatomical range is not the goal. Extreme twist between the upper and lower body, or a shoulder that travels
  with the reach, gives power. The character should still move like the kind of creature it is.
- Do not weaken a fast motion because one paused in-between frame distorts. That costs the momentum. Look harder at the
  impact pose, because hitstop holds it on screen, and at anything held for several frames.
- On a direct, linear motion, go past the end point and come back a little.

## The four parts of an attack

Decide these before keying: the idle pose, the impact pose, the frame the hit comes out, and the total frames.

**Idle.** The base of almost every action, on the ground and in the air. Make it solid, then leave it alone.

**Wind-up.**
- Change the pose drastically on the very first frame. A smooth drift out of idle hides that the input was accepted.
  The jump also warns the opponent.
- Contrast with the impact: coil before extending, sink before rising, turn away before turning in.
- Heavy moves need a real load, or they land without weight. Very fast jabs can have almost none. The time available
  sets how much, so do not add frames just for the wind-up.
- On chargeable moves the wind-up is held, so it has to work as a pose, with a tremble that shows strain.

**Attack.** The pose when the hitbox appears must be crisp and decisive. If this fails, the move fails.

**Follow-through.** The player is locked in place, so use the time: let the weight carry on, overshoot, catch balance,
settle. Do not stand around in something close to idle, and do not slide evenly back to it. Control returns before the
body needs to be fully at rest.

## The impact pose

Hitstop freezes this pose, so it is what the player remembers.

- Exaggerate it so that it reads from a distance.
- Keep the silhouette clean from the side: limbs clear of the body and of each other, each shape distinct.
- Avoid symmetry unless it is the point, as in comedy.
- Twist the torso. A flat side-on torso has no punch.
- Cross the centre line of the fighting plane. A strike that veers toward or away from the camera looks like a miss.
- For a swing, freeze slightly past the point of contact. Contact before the swing has gone through does not feel like
  a hit.
- Make it survive a little perspective, since the camera angle differs at the two sides of the screen.
- A small change (a wrist, an elbow, the far leg) can fix a silhouette. Try variants.

## Stance and posing

- Avoid symmetry and avoid facing dead ahead. Put the weight more on one side.
- Do not stack the head, chest, hips and legs in one straight column. Look for an S-curve.
- Tuck the chin; keep the neck off vertical.
- Lift and square the shoulders a little. Give the two arms different angles, slightly bent, without opening the
  armpits wide.
- Turn the wrists in slightly instead of continuing the forearm's line.
- Turn the feet out a little, one nearer the camera and one farther.
- Give hair, cloth, tails and wings flow and depth.

These suit a poised, heroic figure. Bend them for character: a timid one may collapse the shoulders, an arrogant one
may lift the chin.

## Movement clips

The videos say little about these directly, so this section applies the same ideas:

- A jump, landing, turn or dodge has the same parts as an attack: a load, an extreme and a settle, with the first change
  visible at once.
- The hips drive it. Chest, head and limbs follow at different times, and loose parts come last.
- Show weight in how far the body sinks, how fast it leaves and how long it takes to stop.
- Avoid pure side-on running and walking. A slight turn toward the camera shows the face and both sides of the body.
- Choose a different idea for each fighter, not just a different pose. Not everyone somersaults on a double jump.

## Taking damage

- The first frame is an extreme, pained pose, completely unlike idle, because hitstop shows it. For an instant, almost
  any extreme is acceptable.
- React near where the blow landed. Smash separates high, middle and low, each in three strengths, with another set for
  launches.
- Avoid symmetry. In a launch, twist the body so both arms and both legs show in the silhouette.
- Watch how far the pose moves the body: a reaction that throws it back too far can make a combo look, or be, out of
  reach.
- Pain is personality too. Decide whether the character is outraged, stoic, startled or theatrical.

## Hitboxes

- Hitboxes are larger than the limb on purpose, for play. The limb must still travel through that area, on the fighting
  plane.
- Pose and timing at the first active frame matter most. For a swing, the first active frame should sit slightly into
  the swing.
- A hitbox moved to excuse a badly placed animation widens the gap between what is seen and what hits. Fix the motion.

## Facing and blending

- A character who turns their back when facing one way loses their face and information. Smash mirrors poses to avoid
  this, except for asymmetrical fighters. Check both facings.
- Blending smooths changes between clips, but more of it means less punch. Keep it short, and never rely on it to
  supply a wind-up or a settle.
