---
name: fighter-animation
description: How to plan, key, check and review fighter animation in Brawl Circuit so it is dynamic, readable and unique to the character. Use whenever adding or designing a new fighter, writing a moveset or motion brief, authoring or changing any clip (idle, walk, jump, land, dodge, attack, aerial, special, throw, taunt, hit reaction), planning a fighter's facial expressions, grips or left-facing versions, tuning move timing that affects a clip, or when animation is called bland, stiff, floaty, weak, robotic or same-y, even if the user names only the character or the move.
---

# Fighter animation

Every movement should involve the whole body, read at a glance from the farthest camera, and belong to that one
character. The usual failures here are a body that moves as one block, timid poses, and timing copied from the last
fighter. Knowing the principles has not been enough to prevent them, so follow the steps and look at the result.

When guidance conflicts, follow this order:

1. What the developers said about this move or character, then [references/team-rules.md](references/team-rules.md).
2. The character's personality and body.
3. How the archetype usually moves.
4. Sakurai's principles: the topic pages below, drawn from [references/transcripts.md](references/transcripts.md).

A developer's direction can break a principle on purpose (a comic, symmetrical pose, for example). Gameplay data is a
constraint throughout: fit clips to the frame counts and hitboxes in `moves.py`. If a move cannot look right in its
frames, say so and propose new numbers instead of quietly changing them.

This skill covers the body. For anything drawn around it (trails, hit marks, dust, glow, flashes, shake), use `fighter-vfx`.

## Which page to read

| Working on | Read | Pictures |
|---|---|---|
| Any clip: character, exaggeration, movement | [principles.md](references/principles.md) | |
| Attacks: wind-up, hit pose, follow-through, hit areas, timing | [attacks.md](references/attacks.md) | 01 to 04, 12 |
| Idles, taunts, held poses, silhouettes | [posing.md](references/posing.md) | 03, 05 |
| Flinches, staggers, launches | [damage.md](references/damage.md) | 07 |
| Expressions, hands, grips | [faces-and-hands.md](references/faces-and-hands.md) | 08, 11 |
| Squash, growing parts, whip curves, facing, blending | [body-tricks.md](references/body-tricks.md) | 06, 09, 10, 13 |
| What the game already does and where the gaps are | [our-game.md](references/our-game.md) | |
| Building it in `kit` | [keying-in-the-kit.md](references/keying-in-the-kit.md) | |

[picture-guide.md](references/picture-guide.md) says what each picture shows. Open the pictures for the topic in hand from
`references/pictures/` before posing: the before-and-after ones (03-10 to 03-12, 05-01, 08-06) teach the most. That folder is kept out of Git because the repo
is public, so it can be missing; the guide works without it. Never force-add it. Read the transcript when a rule decides something important.

## 1. Write the motion brief before any keys

Read everything the developers have given: the request, `docs/<fighter>-moveset.md`, key art, `handoff/<fighter>/`.
Then write `docs/<fighter>-motion.md` from [references/motion-brief.md](references/motion-brief.md). For a change to an
existing fighter, read their brief; if there is none, write the character part and the rows for the clips in hand.

The brief is where uniqueness is decided. Turn each personality trait into something visible: "reckless" is not usable
until it becomes "leads with the head, overshoots every strike, recovers off balance". Mark what the developers said
separately from what you inferred, so they can correct the inferences. Ask only when a gap would change the whole
character; otherwise infer, mark it, and go on.

Plan two more things in the brief for every fighter (the owner asked for both on all future characters): their **facial expressions**,
one for each kind of moment and one for each special and emote, and their **loose parts** (headband, skirt, chain, straps), which move by
themselves in the game when built as `cloth_` bones. `tools/fighters/README.md` says how to build both.

## 2. Design the key poses

Read [references/principles.md](references/principles.md) and the page for the kind of clip before posing.

- Settle the idle stance first. Nearly everything starts from it, so a late change to it ripples through every clip.
- For each attack, design the impact pose first, then the wind-up that contrasts with it, then the follow-through.
- For each movement clip, ask what this character does with it that no one else on the roster would.
- Push each pose past what looks sufficient. It will be small on screen and seen for a few frames.
- Plan the face, the grip and the view from the left side with the pose, not after it.

## 3. Key the motion

For fighters built with `tools/fighters/kit`, read [references/keying-in-the-kit.md](references/keying-in-the-kit.md).
It explains how to get overlap, arcs and overshoot from an interpolator that moves the whole body on one curve, and
which game behaviours affect the first and last keys. Darwin and Koko use another pipeline: follow
`tools/anim/README.md` and `tools/rigfix/README.md`, and apply the same principles.

Work in batches of 3 to 5 clips. Start with the idle, one light attack, one smash and the jump: they set the
character's motion language, and mistakes found there are cheap.

Do not start from another fighter's clip list and swap the poses. Shared timing makes two characters feel the same
even when every pose differs.

## 4. Check the numbers

    python3 .claude/skills/fighter-animation/scripts/check_motion.py <fighter> [clip or move ...]

It needs no Blender. It flags body parts that peak together, wind-ups that do not show, recoveries that are one long
slide, mirrored impact poses, and timing identical to another kit fighter. Flags are questions, not failures: fix each
one or be able to say why this move wants it. Passing does not mean a clip looks good: in a trial, a forward tilt
passed every check while its striking arm was still tucked against the body on the hit frame. Only the pictures showed it.

Then bake and run the fighter's existing checks, as its README describes (`kit/animate.py`, `kit/verify.py`). Run
`verify.py` on the installed model too and compare: long claws and thumbs already score badly on some clips, so look for
what your change made worse, especially a hand going under the floor in a deep crouch or recovery.

## 5. Look at it, critique it, revise it

Render contact sheets with `kit/sheet.py` and open the images. Render both side views, `s` and `r`: the game turns the
model instead of mirroring it, so players see both sides. For a move the sheet spaces frames around the hit; with 9
frames, the 4th is the hit itself. Start there, then compare with a sheet of the old clip if there is one. For each clip, answer in writing:

- Covering the detail and reading only the outline, is the action clear? Do the limbs separate from the body?
- At the impact frame, is this unmistakably a hit, and is the striking part extended toward the
  target, inside the hitbox given in `moves.py`?
- Does force travel through the body, or does everything arrive together?
- Is the outline already different on frame 1 or 2, and is the load held until just before the hit?
- Does the body carry on past the hit and use the recovery? On the last key, does the fighter look ready but not reset?
- Facing left, can you still see the face and the action? If not, does it have a `Left` version?
- Do the fingers wrap the weapon naturally wherever the pose is held, and does the face match the moment? Judge the face in the game or with `kit/faces.py`: clips do not hold it.
- With the costume removed, would you still know which fighter this is? Compare with another fighter's same clip.
- Does it do what the developers asked for?

Name the weakest thing in each clip and fix it, then render again. Do at least one such revision: first passes here
have consistently been too timid. Still frames hide rhythm, so also look at a GIF, a video or the game when possible.

## 6. Report

Show the user the sheets. Say what each clip is meant to express, which flags remain and why, and what has not been
seen in motion in the game. When the user approves or rejects something, record it with their reason under "Feedback"
in the fighter's motion brief. If it applies to every fighter, add it to `references/team-rules.md` in their words, with the date.

## Limits

Use other games for principles only. Do not copy their poses, frame data or motion (the project's clean-IP rule).
