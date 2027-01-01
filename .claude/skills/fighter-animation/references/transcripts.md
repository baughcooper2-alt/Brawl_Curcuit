# Sakurai animation transcripts

The 13 entries from the Brawl Circuit HQ, copied word for word on 2026-12-31. They are timestamped summaries of the videos,
not Sakurai's spoken words. **Do not edit the text in the blocks.** If HQ changes, copy the entry again. Where the text and the
captions in the pictures disagree, a "Correction" under the entry says which to follow.

What the pictures show is in [picture-guide.md](picture-guide.md), by the same entry numbers.

## 1. Breaking Down Attack Animations

HQ record `06548bcd-4c62-4d98-9db8-1c4aa2d5c6a2`. Pictures: 8.

```text
Introduction: Attack animations in many games are broken down into four parts in the games I make (0:02-0:10): standby (0:12), lead-in (0:17), attack (0:19), and follow-through (0:21). Let's look at each of these four one by one (0:22).
Standby: Standby is the base pose from which everything starts (0:26-0:30). Most actions are built from ground standby or aerial standby, so making a solid pose that doesn't waver at the start is essential (0:31-0:39).
Lead-in: Lead-in, also called anticipation or wind-up, is the pose starting the attack, like raising a weapon to strike (0:43-0:49). In my games, I often make a big movement on the very first frame, jumping straight into a pose (0:50-0:55). Normally, moving smoothly from standby to lead-in takes time, but jumping to a big pose right away shows the player their input was registered and gives opponents a cue to dodge (0:58-1:14).
Attack: Attack is the core pose of the strike—the moment the hitbox appears or the movement right around it (1:18-1:25). Because a freeze called hitstop often happens on impact, I make sure the pose looks sharp at the moment the hitbox comes out or hits the opponent—if that fails, the whole thing fails (1:27-1:41).
Follow-through: Follow-through, or recovery, is the time after the hitbox ends when the character is locked in animation and returns to standby (1:43-1:53). Since the player can't act during this time, I avoid leaving the character looking half-back in standby and use the full time for the animation (1:56-2:02). Separately, we set cancel frames in follow-through so players can act—like moving, jumping, or attacking—before fully returning to standby (2:06-2:21). Up through Super Smash Bros. Melee, that system wasn't there, so you couldn't act until returning completely to standby, which can feel heavy and stiff (2:26-2:33).
Specifying Animations: As I mentioned before, when having someone create animations, I specify four points: the standby pose, attack pose, attack start frame, and total frames (meaning time until cancel) (2:38-2:55). Since lead-in sits between standby and attack, and follow-through sits between attack and total frames, defining these helps animators picture the motion—though in practice I also give many direct instructions (2:59-3:14). I might talk more about lead-in, attack, and follow-through later if I feel like it (3:18-3:22).
```

## 2. Making Lead-ins instant and Responsive

HQ record `b4aa7e22-d91d-4dda-b3f0-38d63e60c2dc`. Pictures: 6.

```text
(0:03) As I mentioned in the previous motion category,
(0:07) a lead-in is the pose from pressing the action button until the attack actually comes out.
(0:15) Other ways to call it are anticipation or wind-up.
(0:19) For details, please refer to the breakdown of attack motions.
(0:26) In Super Smash Bros. Ultimate, smash holds shake right in the middle of the lead-in pose, so let's look at a few examples.
(0:42) There are characteristics compared to other games.
(0:45) First, the pose changes quite dramatically the moment you press the button.
(0:51) Normally, interpolation from the idle pose increases the feeling of skipped frames if not done carefully.
(0:58) However, Smash prioritizes responsiveness, immediately returning a reaction to accepted inputs.
(1:06) Delays from online or TV issues can't be helped since they can't be prevented, but returning a reaction right when player input is accepted is ideal.
(1:19) By the way, attacks with almost no lead-in actually exist.
(1:24) For example, Zero Suit Samus's jab comes out in one frame after reaction.
(1:33) So a game can still work even without a lead-in.
(1:37) For example, Final Fight's jab comes out instantaneously and can be mashed—it feels great with such good responsiveness.
(1:45) However, in online games, that wind-up can also serve to cover up network lag.
(1:54) Also, without a solid wind-up or lead-in, it can lack the feeling of a hard-hitting attack.
(2:01) So it's not simply a matter of making things faster.
(2:09) Either way, how about considering lead-ins from the perspective of clearly conveying input acceptance?
```

**Correction:** 0:51 reads as if easing out of idle causes the skipped look. The caption in the video says the opposite: "Normally, you'd interpolate from the standby pose to try and avoid having the animation skip." Smash leaves that easing out on purpose, to answer the button at once.

**Correction:** The video's own title is "Making Lead-ins Instant and Impactful".

## 3. Attack Poses

HQ record `d664f4f0-0149-4543-a32c-40736a6df747`. Pictures: 12.

```text
0:04 - 0:13: In games with combat exchanges, attack animations are of course important. Whether they feel good or bad changes how the game feels quite a bit.
0:16 - 0:25: Among all types of motions, these especially affect how fun the game is, and I want to focus specifically on the pose at the moment an attack lands.
0:29 - 0:36: When an attack lands in Smash Bros., hitstop occurs. The composition during hitstop sticks in the viewer's mind the most, so that part is crucial.
0:39 - 0:44: That's why, when specifying attack motions with figure photos, I generally shape that exact moment.
0:46 - 0:51: There's a mountain of know-how, of course, but I'll share a few key points.
0:53 - 0:56: Make movements slightly exaggerated overall so they're clear even from a distance.
1:00 - 1:05: Have attacks cross the center line; if they stray toward the background or foreground, things that should hit won't.
1:09 - 1:19: Don't make symmetrical poses—that is, left-right symmetrical. Only do so when it's comical or intentional.
1:23 - 1:27: Avoid making the torso completely sideways as much as possible; twist it slightly to give the pose contrast.
1:31 - 1:39: For choreography, make it possible to hitstop slightly turned back within range. If you hit after swinging all the way through, it lacks the feeling of impact.
1:43 - 1:50: Make sure poses hold up with some perspective, since the left and right hands on screen look slightly different depending on the camera angle.
1:52 - 2:00: And this part is important: make sure the silhouette looks clean, aiming for a view where limb movement is clear and each silhouette stands out.
2:04 - 2:09: There's no end to it and it's case-by-case, so I'll leave it around here.
2:11 - 2:17: Since Smash Bros. is a side-view game, the silhouette seen from the side is naturally prioritized—getting this right is absolute.
2:21 - 2:37: This is a supervision video from Smash Bros. supervision. The motion designer submitted it with this motion, but it's better to make the pose look like this. Silhouettes can change a lot from small tweaks.
2:42 - 2:48: You can develop this intuition by moving physical objects around. Let's master poses that pop.
```

**Correction:** 1:31 says a hit after swinging all the way through lacks impact. The captions say the opposite: "For sword swings, make the hit stop kick in once the sword has been swung out a bit, when possible. If you apply it when the sword hasn't fully swung, you'll lose some of that 'hit' feeling." Entry 12 (1:30) agrees with the captions. Follow the captions.

## 4. Follow-Throughs Make the Impact

HQ record `0cbfc5d3-5bf3-4b54-bbad-81e37098db7e`. Pictures: 20.

```text
0:03–0:13: A follow-through is the action that becomes an opening after an attack—sometimes simply called end lag. For details, please watch the episode breaking down attack motions.
0:17–0:22: You might think the movement after finishing an attack isn't very important, yet it's actually the part that catches the eye the most.
0:29–0:49: In a competitive action game like Super Smash Bros., fast attack response is better, so the transition from stance to attack is generally quick. However, when there's mind games involved, if there isn't a proper opening after a strong attack, the game becomes way too shallow.
0:49–1:00: Specifically, a standard attack finishes in roughly under a second. Even among larger smash attacks with long openings, those exceeding one second are relatively few overall.
1:03–1:20: Attacks usually activate in roughly the first one-third to one-quarter of the total time—or if fast, around one-fifth. That means the remaining time is all follow-through: short leading into the attack, and long after it.
1:24–1:27: Here, let's show various attack startups and endings in Smash Bros.
2:42–2:54: Because there are cancel frames, the time when you can't act is shown as lag. With active hitboxes and such, I hope you see how long the opening is during a normal attack.
2:57–3:09: Because the time is long, the time it stays on screen is also long. Conversely, the attack itself ends in an instant—literally a fraction of a second.
3:10–3:16: That's why the follow-through has to be a motion that clearly conveys what the character was just doing before.
3:19–3:37: A follow-through is an action that eventually returns to idle, but you shouldn't just linearly interpolate back to idle. During the allotted time, hold the attack action as long as possible up to the acceptable limit, and express the weight and momentum of the attack that just happened.
3:40–3:56: Also, cancel frames are set partway through returning to the idle pose—that's the timing when player input is accepted. Naturally, the pose at the moment of cancellation needs to look recovered enough that it seems playable. That balance matters too.
4:01–4:08: The follow-through after an attack finishes should be animated just as carefully right to the end as the attack itself, without letting up.
```

## 5. Posing Suggestions

HQ record `003c72dd-6ff1-41f7-a144-081ecd870520`. Pictures: 3.

```text
(0:02) For example,
(0:05) holding an articulated action figure
(0:07) and whooshing it around—in Japan they apparently call that "bundodo."
(0:11) That might actually be a pretty good pastime
(0:15) for motion designers.
(0:19) It might not suit those pursuing realistic movement,
(0:22) but having solid posing
(0:24) is super important.
(0:28) Especially in Japan, there are tons of great action figures
(0:30) and such. How do you
(0:33) nail a pose, and what makes a good angle?
(0:37) Actually holding a 3D object in your hands
(0:40) teaches you a lot, so I definitely think
(0:43) trying it out is a good idea.
(0:46) For example,
(0:48) figures like this one are really well made.
(0:52) It's the figma Pit,
(0:55) and if you just have him stand normally, it looks like this,
(0:58) which feels kind of underwhelming. Even for the same
(1:02) standing pose, how about doing something like this?
(1:06) It looks sleek and sharp, right?
(1:08) It varies depending on the type of figure, for example,
(1:12) avoiding symmetry—that is, left-right symmetry—and also
(1:15) avoiding a straight-on front view.
(1:18) Tuck the chin in,
(1:18) and don't make the neck angle straight vertical.
(1:21) Likewise, for the upper body,
(1:23) torso, and legs, avoid lining them up straight in a row; in some cases
(1:27) people call it making an "S" or "G" curve.
(1:30) Angle it so you can see the flow of the scarf.
(1:33) The skirt part
(1:34) was stiff and couldn't be adjusted,
(1:36) but give movement to things that sway.
(1:39) Raise the shoulders slightly within a natural range—
(1:41) lift them a bit.
(1:43) Show the left and right arms from different angles,
(1:46) bend them slightly, and keep the silhouette in mind.
(1:49) Don't open the armpits too wide.
(1:52) Bend the wrists slightly inward toward you, rather than placing them
(1:56) straight along the line of the forearm.
(1:58) Don't align the center of gravity dead-center left-to-right; shift it
(2:02) slightly off-balance.
(2:03) For the foot angles,
(2:04) angle them slightly outward in a V-like stance, and seen from the camera,
(2:08) don't line them up parallel—place one slightly forward and one back.
(2:11) Give the wings a sense of depth and volume, and so on.
(2:14) Even in a static standing pose, there are lots of things
(2:17) to think about. Still, in the end,
(2:21) it isn't just theory or know-how—it's about
(2:23) what feels good.
(2:25) Of course, for dynamic poses with motion, there are even
(2:28) more ways to think about it.
(2:31) When you search character names, they often rank high—
(2:34) Super Smash Bros. artwork,
(2:36) including the finishing touches, is really well done.
(2:39) Those kinds of poses count too, of course,
(2:41) and without solid posing fundamentals,
(2:44) it gets really tough.
(2:49) To build that intuition, I really think there's nothing better
(2:52) than handling physical 3D objects, so everyone,
(2:56) why not give playing around with them a try?
```

## 6. Squashing and Scaling

HQ record `0fa5f6d1-ea18-48bf-a354-bcc993b46e37`. Pictures: 1.

```text
Why Scaling Matters (0:30-0:43): Moving and rotating happen all the time, while scaling is less common. Still, don't underestimate it—for certain things, it makes a huge difference.
Bouncing Ball Example (0:45-1:06): Suppose you animate a bouncing ball. Even a quick GIF like this isn't bad, but adding scaling changes it to this—the texture feels completely different, almost like you can touch it.
Squash and Stretch (1:08-1:17): Flattening or scaling like this is called squash and stretch, and it's great for adding texture and momentum.
Keeping Mass Consistent (1:18-1:29): When animating this kind of movement, generally assume mass stays the same. If you squash it vertically, stretching it horizontally works well.
Kirby's Volume & Mass (1:31-2:23): Kirby's crouching and landing have deformed since the Game Boy days, and 3D models do it too. Simply flattening him makes him lose volume. Daily reports from back then noted not just scaling him, but aiming for volume like pixel art or an oval course, since simple vertical squashing makes a circle feel plain. There was talk of using blend shapes—interpolating between two models—to add volume at the edges, though it's more than just simple scaling. Small scale motions are used in subtle places too.
Exaggeration & Wrap-Up (2:27-2:38): Mario's fist growing bigger when he punches is more like exaggeration, which is slightly different from this. If your motion feels like it's missing something, try putting effort into introducing scalin
```

**Correction:** HQ's text stops mid-word at the end ("introducing scalin"). The ball and Kirby examples have no pictures in HQ.

## 7. Damage Animations

HQ record `ddb85982-62e5-4e0b-887d-d8a083cdf8b7`. Pictures: 22.

```text
Introduction: I want to talk about animations when taking damage (0:03). In Smash Bros., we assume a character immediately switches to a painful-looking pose the moment they take damage (0:12).
First Frame & Extreme Poses: The first frame of a damage animation is easy to see because hit stop is applied, so showing a painful pose there is important (0:20). While some games make damage and standby poses similar, we use extreme poses that look completely different from standby so you can tell from afar that a character took damage (0:33).
Interpolation: However, we don't jump straight into the damage animation instantaneously (0:49). Using motion interpolation, we transition from the hit pose into the first frame of the damage animation—creating a brief connection, which I touched on in the hit stop video (0:54).
Hitbox Reach & Combo Issues: Because characters always enter a damage pose no matter how they get hit, long hurtboxes can cause them to animate taking damage far away (1:12). While extending hurtboxes during hit stop has benefits, we prioritize the feeling of getting hit (1:23). We also ran into an issue where weak attacks against certain stances could push opponents away and cause follow-up combos to whiff, tied to the target's top node position—a problem that comes with changing stances (1:34).
Reaction Types: Smash Bros. damage reactions are split into high, mid, and low, reacting near the point of impact (2:01). On the ground, there are also small, medium, and large reaction strengths, making nine combinations in total (2:12), plus various knockback animations (High, mid, low, spinning, and upward knockmbacks) (2:28).
Unique Body Types: Unlike other fighting games where almost everyone is humanoid, Smash Bros. features many unique body types, and even humanoids vary with swords, shields, or other weapons (2:39). If everyone had standard human proportions we could reuse motions, which makes adding even one fighter quite a bit of work (2:56).
Readability & Silhouette: For every damage animation, we avoid symmetry and focus on keeping the silhouette clear—like twisting the body on knockback so arms and legs read clearly, though sideways knockback looks different (3:11). We craft damage animations carefully so both the attacker and the one getting hit feel the impact (3:31).
Kirby Super Star Aside: As a small aside, here is how I wrote Kirby's damage patterns in the Kirby Super Star planning document (3:39). Drawn from memory of the time, it shows that for just a split second, going this extreme is fine—the more punch, the better for making intense moments stand out (3:51).
```

**Correction:** 1:23 "extending hurtboxes during hit stop" means freezing the victim in the stretched pose they were hit in. Caption: "While there are merits to applying hit stop on the extended hitbox frame, we instead opt to emphasize the sense of impact."

## 8. Facial Animations

HQ record `1b00db1b-fa48-4aae-8e08-a9b17f894f47`. Pictures: 8.

```text
0:04: Facial animations refer to character expressions.
0:10-0:18: Even though characters are small and hard to see clearly in Super Smash Bros. Ultimate, we still put serious effort into making them.
0:18-0:27: First, take a look at various expressions using Zelda as an example; she isn't overly expressive, yet she still has plenty of expressions.
0:27-0:37: Since this is a game that doesn't need lip-syncing or subtle expression changes, I want the overall movement to feel energetic.
0:37-0:49: During development, we set the direction by retouching artwork before making the models, though most of the submitted drawings only showed small expression changes.
0:49-1:00: This was Wolf's damage face at the time; while it could work as-is, I retouched it to show how much more effort I wanted.
1:00-1:13: Considering the jaw structure of creatures like wolves, making it this strong feels right—it's better to push movements bigger than what already feels like a lot of effort.
1:13-1:28: There are several common pitfalls, like showing the top and bottom whites of the eyes when widening them or keeping top and bottom front teeth from clashing, though I'll skip those since they vary completely depending on a game's goals.
1:28-1:40: In cutting-edge games, expressiveness has grown enough to read emotions from slight expression differences.
1:40-1:48: Realistic and comical styles do things differently, but since CG tends to lose information, exaggerating is probably just right.
1:52-1:57: By the way, robot-style expressions like these count as facial animations too.
1:57-2:08: For Steve, blinking is his only facial animation, so we have to make up for it with movement, prioritizing staying true to the source material.
```

**Correction:** 1:13 lists eye whites above and below the iris as a pitfall, but Mario and Wario are shown doing it and the caption is cut off in both pictures. Treat it as a caution, not a ban.

## 9. Flipped Animations

HQ record `ee495b73-007c-42d6-a191-d5dc87ce6106`. Pictures: 5.

```text
0:03 - 0:10: Links are facing each other—one is facing toward us, and the other has its back turned.
0:10 - 0:17: Marios are facing each other—one is facing toward us, and the other is also facing toward us.
0:17 - 0:30: This is flipped animation, a technique that mirrors poses and movements horizontally. There didn't seem to be an official name for it, so I call it this within my development team. It's a unique specification specific to games.
0:33 - 0:42: In Street Fighter II, characters are drawn as sprites—that is, pixel art—so horizontally flipped images are used.
0:42 - 0:52: In the case of Street Fighter IV, it's made of polygons, yet it still follows II and flips horizontally.
0:52 - 1:00: This takes quite a bit of work. You don't have to change every single animation, though it makes various aspects of management more troublesome.
1:00 - 1:07: A right straight becomes a left straight, and you have to quickly swap which hand holds an item.
1:08 - 1:15: It's hard to apply to horizontally asymmetrical fighters, so it isn't used for characters holding swords.
1:15 - 1:21: Why do this? Because it looks better, of course.
1:21 - 1:33: Up until around Super Smash Bros. Brawl, it wasn't there, so if you made it normally, the character on the right would turn their back. You couldn't see their expression, and there was less visual information. Since we're going to the trouble, it's better if they face forward.
1:33 - 1:42: Because the Smash Bros. games are viewed from the side, things can look odd in various places.
1:42 - 1:50: For example, Kirby's running animation—if you view it straight-on, it looks like this, running at an angle.
1:50 - 1:57: Even though he's running diagonally, when viewed normally you can see his face and get proper visual information.
1:57 - 2:05: Past titles didn't have flipped animation, so runs and such had to be viewed straight from the side.
2:05 - 2:14: Viewing from straight to the side isn't very fun, because during half the movement you can't see things like the face.
2:14 - 2:21: I wanted to introduce this as an example of the ingenuity put into animation.
2:21 - 2:39: As a side note, in Street Fighter II there's a character named Dee Jay, and he wears trunks that say "MAXIMUM." Why "MAXIMUM"? Because it's a combination of letters that still works when flipped horizontally into a mirror image—the trick pays off.
2:40 - 2:58: Actually, it's a coincidence, but the Maxim Tomato in Kirby can also be made cleanly by flipping horizontally, which is why it ended up with a design featuring an "M."
```

## 10. Animation Blending

HQ record `483a4cf4-0227-42c4-8ceb-168d47f59bdc`. Pictures: 2.

```text
Animation Blending Overview (0:04): Animation blending is a technique that combines two or more animations.
Cancel Frames & Attacks (0:11-0:38): For example, in the episode explaining different attack animations, I talked about cancel frames. After an attack or a set window of recovery, you enter cancel frames where inputs are accepted. If you input an action during or after cancel frames, instead of snapping abruptly, the pose blends the input action with the motion after the cancel frame.
Idle & Attack Transitions to Walking (0:38-1:33): Transitioning from idle to walking feels natural. Transitioning from an attack to walking also looks smooth. Looking at the exact moment of entering a walk from idle versus from an attack, there is only one walk animation, yet the starting pose is quite different—that is the effect of animation blending.
Blend Strength & Timing (1:33-1:54): With animation blending, you can specify the blend strength and duration. However, as mentioned in the episode on motion interpolation, adding more intermediate motions reduces snappy impact, and mechanical interpolation can break down. So it shouldn't take too long—keep it quick and snappy.
Shield Shifting (1:54-2:07): Also, shifting your shield is another example of animation blending, combining a motion that circles the perimeter with a motion fixed in the center.
Smash Bros. vs. 3D Games (2:07-2:35): That said, animation blending does not have a huge impact in fast-paced Super Smash Bros. It probably shines even more in 3D games—separating upper and lower body control, adapting footsteps to terrain, tilting weapons or stances, and state transitions—getting so complex you can barely tell how much is blended.
Ongoing Research & Robotics (2:35-3:02): It is not just about making motions lively or filling gaps cleanly with tech; research on this likely continues somewhere endlessly. Perhaps robotics does something similar too.
```

## 11. Portraying Fingers

HQ record `bdd096fd-c555-4f35-97d4-6000e9b6e1c8`. Pictures: 2.

```text
(0:03) When holding something in your hand, it can easily look awkward or get caught.
(0:11) You shouldn't hold things like this; instead, it should be like this (0:18).
(0:19) Gripping an object perpendicular to the hand is natural, while matching the movement of the forearm makes it diagonal relative to the hand (0:25).
(0:31) A bad example looks too much like an action figure.
(0:34) In eras with fewer polygons or simpler structures, it couldn't be helped, but using finger angles to make the grip look natural is important (0:42).
(0:47) On the other hand, fingers are complex relative to their small size, so when considering processing load, they're often the first thing cut back (0:51).
(0:57) That doesn't mean the model disappears, but they may appear to move while actually locked in place (1:00), or a few finger patterns are created and swapped between (1:07).
(1:14) I've sometimes felt that the number of movable fingers reflects a hardware's performance, though that really applies when running the same game under the same rules (1:20), and for developers using high-spec hardware, it may already be old news (1:26).
(1:33) Either way, when making a game, cost-effectiveness is always factored in; if fingers on a game screen have deep hierarchical structures and are constantly calculated, it becomes a significant loss (1:39).
(1:51) Depending on the hardware and your goals, omitting what can be omitted and putting processing power toward what matters is always a key consideration (1:54).
```

**Correction:** 0:19 says the object is perpendicular "to the hand". The caption says "directly perpendicular to your fingers".

## 12. Always Keep Attack Collision in Mind

HQ record `950dc982-d5a4-4c4c-a9a7-c694e65fb110`. Pictures: 3.

```text
Side-view & silhouette (0:03-0:13): Smash Bros. is a side-scrolling/side-view game, so a good side-view silhouette is prioritized, which creates a common issue during development.
Attack hitboxes (0:16-0:33): Attack collision isn't placed directly in the shape of a sword or fist, but covers a wider area.
Fast movement (0:34-0:47): Because Smash Bros. has intense, fast movement, hitboxes are larger so attacks land without feeling frustrating.
Median line & visual mismatch (0:48-1:29): If an attack's range doesn't pass through the median line, it's hard to hit. Even if planners place hitboxes to make it connect regardless of animation path, it creates a bigger mismatch between visuals and hits. Some size difference between visuals and hitboxes is fine for fun, but differing animation positions cause bigger breakdowns.
Timing & clean poses (1:30-2:12): Timing when collision appears and clean poses for likely hits matter. Hitstop happens here and lingers in memory, and on a finishing blow the screen freezes sharply. Weak-looking poses are bad here, so collision may start slightly past the peak of a sword swing. Always keep collision timing and range in mind when making attack animations.
Animators & game feel (2:13-2:30): Strictly speaking, planners tune gameplay, so animators might feel excluded, but animation strongly affects game feel—so everyone should work with the game itself in mind.
```

## 13. Limitations of Skeletons

HQ record `ee527eb6-ef16-42d7-99f9-02db01069050`. Pictures: 2.

```text
0:03: When animating characters in CG, setting up a skeleton makes movement much easier.
0:11: Real-world moving things basically move from the base to the tip. For example, wrist position is determined by moving from shoulder to elbow, then elbow to wrist.
0:27: In the CG world, this is called FK, or Forward Kinematics.
0:34: On the other hand, a mechanism where grabbing and moving the hand position determines shoulder and elbow angles is called IK, or Inverse Kinematics.
0:46: Either way, it's convenient for editing and makes expressing ground contact easier. It's been around since I started studying CG, so it has a long history and feels fundamental.
1:02: By the way, the structural units themselves are called bones or joints.
1:12: As for my thoughts on skeletons—there may be places already doing this, but since it might spark someone's realization, I'll share it.
1:23: A joint's range of motion is naturally 180 degrees. Can't we make it bend back further?
1:33: In other words, this is what I mean: wanting to express what can only go left as the image on the right, bending past straight to make animation livelier.
1:47: Simply bending skeletons backward would probably make everyday use harder, like IK joints bending the wrong way.
2:01: Still, precisely because it's CG, there are times you want to exaggerate beyond logic.
2:06: Adding more joints or structural units could allow a lot, though there's processing load and motion designers need cartoon-like sensibility, so in games like Smash Bros. we haven't built it in that far. I proposed it early in development, though it remains an unsolved challenge.
2:27: Either way, I think animation's appeal lies beyond common sense. I don't want to get boxed into a framework.
2:38: I used skeletons as an example this time, but similar things probably apply elsewhere.
2:45: Getting caught in convenient existing systems makes it harder to break out of them, and we end up drawing limit lines in our heads.
2:54: Creative works are free, so I want to push past limits with various ideas.
```
