# Sakurai VFX transcripts

The 11 entries from the Brawl Circuit HQ, copied word for word on 2026-12-31, with the team's own inline notes left in.
They are timestamped summaries of the videos, not Sakurai's spoken words. **Do not edit the text in the blocks.** If HQ
changes, copy the entry again. Known errors are listed under an entry as "Correction", never fixed inside it.

Timestamps point into the linked video.

## 1. "Pop Effects"

HQ record `cd659741-249e-47f6-8400-dc9f77fad90b`. Video: <https://www.youtube.com/watch?v=kcYDrtRvuKg&list=PLgKCjZ2WsVLS_VcVMrFF6eeiI_ER7c6a2&index=1>

```text
What Game Effects Are (0:03-0:18): Sakurai defines visual effects as on-screen elements like hit sparks and says he will share his practical insights on these ambiguous visual expressions.

How *ADDITIVE BLENDING* Works (0:22-0:46): He explains that effects like explosions or flashes often use additive blending. Unlike simple translucency—which shifts colors toward the original effect—additive blending adds the effect's color values onto the background, pushing the result toward white. (We need to really look into additive blending and how its used throughout the game of smash)

Limits of Additive Blending (0:49-1:20): While stacking additive layers can make simple drawings look convincing quickly, relying on it too heavily makes the screen look hazy, overly bright, and lacking impact. It also struggles to stand out except against dark backgrounds, which feels limiting unless an entire game stays dark. <----- contrast in our game needs looked at too. 

Pairing With Crisp Shapes & Dark Contrast (1:26-2:04): Sakurai recommends combining additive effects with sharp, deliberate artwork such as polygons or solid fills—noting that Super Smash Bros. Ultimate aims for a clean anime look across its effects. Because bright effects can get lost on light backgrounds, mixing in darker elements helps preserve contrast and legibility.
Broader Design Contrast (2:08-2:21): Extending the lesson beyond effects, he advises creating contrast by pairing opposing design elements—such as adding straight lines to curved shapes—so visuals stand out clearly.
```

## 2. Characters vs Effects

HQ record `be7c742c-56d9-4064-8877-0638492aab5f`. No video link in HQ (video 2 of the "Effects" playlist linked from the other entries).

```text
The core problem (0:03-0:12): Making attacks feel impactful often requires flashy visuals, though it is fairly common for characters to get buried and become hard to see inside heavy special effects.

2D games vs. 3D space (0:14-0:47): In 2D games, you simply give characters a higher display priority than effects, which usually looks fine. In 3D games—especially non-overhead views—forcing characters to draw on top of everything can cause depth issues and look unnatural.

Workarounds in Super Smash Bros. (0:49-1:42): Sakurai shares how Super Smash Bros. keeps fighters readable without losing impact, such as drawing Terry clearly through ground-slam effects during Power Dunk (0:59-1:08), keeping Captain Falcon partly visible during Falcon Punch (1:10-1:17), varying effect heights front-to-back on Chrom's up special so the center stays clear (1:19-1:32), and keeping Inkling visible through Final Smash aura effects (1:35-1:42).

Outlines and hands-on tools (1:43-2:01): Adding outlines around character models is another way to make them stand out, though Sakurai notes that some concepts are easier to grasp when experimenting directly inside a development tool.
```

## 3. Fire, Blast, & Smoke Effects

HQ record `70ee9c89-94d6-41bd-8686-73336f572708`. Video: <https://www.youtube.com/watch?v=ZDopYzDX-Jg&list=PLgKCjZ2WsVLS_VcVMrFF6eeiI_ER7c6a2&index=3>

```text
Introduction to Explosion Effects (0:04-0:12): Sakurai explains that creating a good explosion takes more than just having a blast of orange fire puff up and fade out.
Pixel Explosions in Star Force (0:14-0:47): He highlights Star Force (released in 1984 by Tecmo, then called Tehkan), praising its five-frame pixel explosion pattern moving from flash to blast to smoke, noting how well crafted it was for a shoot 'em up of its era.
Smash Bros. Explosion Stages (0:49-2:19): Breaking down Super Smash Bros. explosions, he covers the instantaneous flash with long light rays and dark contrast (0:57-1:22), the sharp central blast and sparks without extending hitboxes across the whole smoke duration (1:24-1:47), the shift into dark smoke as flames linger and converge (1:49-1:59), and letting the explosion finish cleanly so it feels impactful rather than cut too short for gameplay speed (2:02-2:19).
Extras and Variations (2:21-3:14): He notes quick flash accents (2:21-2:30), screen flashes and screen shake for extra weight (2:31-2:45), differences between ground and air explosions such as Young Link's bomb (2:46-3:02), and adapting effects for unique explosions like Smart Bombs (3:05-3:14).
```

## 4. VFX in Slow Motion

HQ record `ecf3c4bb-9d6e-4ace-a8df-c1e44263e138`. Video: <https://www.youtube.com/watch?v=353K_6kPqeE&list=PLgKCjZ2WsVLS_VcVMrFF6eeiI_ER7c6a2&index=4>

```text
Introduction (0:03-0:20): Because visual effects pack so much information into a split second, they are hard to take in at a glance. This episode shows a variety of Super Smash Bros. Ultimate effects in slow motion with the backgrounds removed.
Observation & Animations (0:21-0:34): Closely observing things is a shortcut to success in any creation, so use this as a reference. It also lets you clearly see character animations and perspective—let's begin this special episode.
Wrapping Up (10:58-11:16): Visual effects normally pass by fast in games and can go unnoticed, but turning them off makes the action look pretty bland.
Final Advice (11:17-11:24): Having the same actions does not make a game feel the same, so add plenty of exciting effects to bring your game to life.
```

## 5. Screen Shake

HQ record `cb793362-7e63-4aee-8361-8aa1a4e2762b`. Video: <https://www.youtube.com/watch?v=2JXR7IASSog&list=PLgKCjZ2WsVLS_VcVMrFF6eeiI_ER7c6a2&index=5>

```text
Introduction & Caution: Screen shake is great for showing big impact and should be used, starting from Kirby's Adventure, though overdoing it can make the screen hard to see (0:03-0:22).
Two Main Methods: You can either move the camera in 3D space—where distant objects may barely move—or move the rendered image afterward, which shakes the whole screen including UI but can expose black edges (0:26-0:58).
Center Point: Because distant targets might barely shake with a moving camera, you need to think about moving the center point the camera looks at, potentially syncing or moving it more than the camera itself (1:01-1:25).
Smash Bros. Shake Patterns: Super Smash Bros. uses distinct patterns rather than just scaling one shake, including small (mostly vertical), medium (adding horizontal movement), large (stronger), and sustained vertical shakes for terrain movement, which shouldn't shake too much side-to-side (1:27-2:12).
Implementation Tricks: Shake size adjusts based on camera zoom/distance and field of view—such as toning it down on narrow stages like Flat Zone—and typically starts strong, tapers off, and includes controlled randomness (even inspired in the past by jiggling a mouse) (2:14-3:04).
Conclusion: Games without screen shake feel bland, and even subtle shakes on attacks make a big difference; getting it right in 3D/polygon games takes care, but it's well worth the effort (3:07-3:30).
```

Correction (from the screenshots):

- The subtitle lists four sizes, "large, medium, small, and extra-small". The entry leaves out extra-small.

## 6. Hit Marks (VFX)

HQ record `d42b1d82-23f8-46b9-ad45-9e34dfbb66e0`. Video: <https://www.youtube.com/watch?v=B-P4ysHSjCg&list=PLgKCjZ2WsVLS_VcVMrFF6eeiI_ER7c6a2&index=6>

```text
Introduction & Examples: Visual effects shown when an opponent gets hit are called hit marks (0:03). Sakurai's games often use flashy, comic-like hit marks, though realistic games adjust the balance so they don't look odd, sometimes using splashes instead (0:12-0:33). He shows examples in slow motion from Super Smash Bros. Ultimate and notes guard marks are a related type (0:34-1:10).
Criterion 1 – Flashiness: Hit marks should match the impact and feel flashy to clearly show the effect and increase excitement (1:15-1:34).
Criterion 2 – Distinctness/Contrast: Effects need clear definition rather than looking faint or washed out (1:35-1:49).
Criterion 3 – Accurate Placement: Hit marks should appear where attack and hurtboxes overlap; because Smash Bros. pulls the camera back and uses larger hitboxes, positioning can be tricky (1:51-2:14).
Criterion 4 – Combining Elements: Rather than a single flat graphic, combining shockwaves, splashes, or sparks for mechanical targets adds clarity against changing backgrounds without getting too cluttered (2:16-2:39).
Criterion 5 – Not Obscuring Characters: Hit marks shouldn't hide characters too much, and simply lowering opacity can leave terrain standing out awkwardly (2:40-2:59).
Criterion 6 – Proper Duration: Multi-hit moves use shorter marks while single hits last a bit longer, though fading out fairly quickly is generally recommended depending on the game (3:01-3:20).
Criterion 7 – Brightness Contrast: Marks should stay readable against both light and dark backgrounds by mixing bright and dark tones, such as adding a dark backdrop (3:20-3:51).
Hitstop & Bonus Tip: Hit marks usually keep moving during hitstop, so you can make good use of that extra time (3:51-4:11). As a bonus in Smash Bros. Ultimate, directional input during hitstop shows the launch path or trajectory adjustment (4:13-4:40).
```

Correction (from the screenshots):

- Criterion 5 says "lowering opacity". The video's subtitle (2:52) says "lowering the hit marks' display priority": drawing them behind, not making them fainter.
- Criterion 2 is titled "Balanced Visuals" on screen (1:35).

## 7. Billboards (VFX)

HQ record `23878dff-121b-490d-974a-43f7ba82f8dc`. Video: <https://www.youtube.com/watch?v=_o29OOOarPY&list=PLgKCjZ2WsVLS_VcVMrFF6eeiI_ER7c6a2&index=7>

```text
0:03-0:10: Billboards are polygons that always face the camera, usually as flat boards.
0:14-0:25: In Super Mario 64, the rolling iron balls on the slope are made of billboards—each is a single flat image with no animation.
0:30-0:39: Similar billboards are used for King Bob-omb, where his eyes and crown are 3D models while his black body is a billboard.
0:47-0:56: This fits into effects because particles and similar elements are mostly rendered using billboards.
1:00-1:07: Pausing an explosion and moving the camera reveals the flat image layout, though extra touches like sparks are still needed.
1:10-1:17: Because they are flat polygons, rendering cost is relatively low, making billboards great for things without solid substance like light or glow.
1:21-1:27: Food items in Smash Bros. have traditionally been billboards, which can look a bit odd if you move the camera around them.
1:30-1:41: Settings like y-axis billboards rotate only around the y-axis toward the camera, though applying that to effects by mistake can make them look thin.
1:45-1:54: In today's detailed games, billboards are rarely noticeable, making them harder to spot, so this overview sums them up.
```

## 8. Blade Trails

HQ record `8ffe642d-170b-4568-9e96-aa02582a7dd1`. Video: <https://www.youtube.com/watch?v=X0GdWg2Q7z8&list=PLgKCjZ2WsVLS_VcVMrFF6eeiI_ER7c6a2&index=8>

```text
What Blade Trails Are: Sakurai calls the visual effect left behind a sword swing a "blade trail," noting there is no single universal term for it, and points out that 3D games handle it differently from 2D games (0:03-0:29). In Super Smash Bros., similar blur effects are also used for punches and kicks (0:30-0:41).
Polygon Path Method: Most commonly, polygons are generated along the sword's path—like a folding fan—using delayed positions and semi-transparency to fade out (0:45-1:11). Because fast swings can look choppy or hard to see from the side, developers often adjust animations rather than relying on a flat horizontal slash (1:12-1:32).
Single-Mesh / Single-Frame Method: Less often, a single 2D mesh is placed for just a single frame on ultra-fast strikes, where hitstop helps players notice the brief effect (1:35-2:04).
Character Variations: Different characters use tailored trails—such as a standard blue trail for Lucina (2:17-2:23), sharp edges for Marth (2:24-2:33), rough/heavy strokes for Ike (2:34-2:39), a jagged striking look for Young Link (2:40-2:46), two-tone colors for Pit (2:47-2:54), an electronic look for Shulk (2:55-3:00), a distinctive flair for Bayonetta (3:01-3:07), flames for Pyra (3:08-3:15), custom trails per weapon for Mii Swordfighter (3:16-3:21), and a glowing beam-katana look without a quick fade for Travis (3:22-3:28).
Why They Matter: Creating and adjusting 3D blade trails and animations takes significant effort, yet they are essential for giving attacks strong impact and game feel (3:31-3:48).
```

## 9. VFX Sizes

HQ record `5724a12f-8a5f-4972-a279-07a17567961b`. No video link in HQ (video 9 of the "Effects" playlist linked from the other entries).

```text
0:03–0:08: Just like with characters and stages, you need to match the sense of scale properly.
0:08–0:28: When it comes to effects—especially things like flames—a common issue is that a flame as big as or bigger than a character can end up looking like a candle flame, or at best a torch. This happens very often and is an easy trap to fall into.
0:28–0:34: In terms of how it's drawn, it means the visual cues or direction aren't conveying enough scale.
0:34–0:50: During supervision, I gave an example like this for the flames coming from Pyra's sword—showing the level of density needed when the sword's flames looked like a candle flame, asking for a better sense of scale.
0:50–1:05: Here is how the finished version turned out. It was still a bit understated, perhaps due to texture memory limits.
1:06–1:20: For flames, you can increase the number of loops drawn as flames.
1:21–1:37: Sometimes particle boards or similar elements are used, though since effects are constantly moving, they don't need to be overly detailed—making them rough and fast is key.
1:38–1:53: I ended up focusing mostly on flames this time, though of course it applies to more than just flames. As a rule of thumb for creating effects, keep the size of the world in mind and give them the right sense of scale.
```

## 10. Flashing Effects

HQ record `f6721948-2de8-4184-8057-6f0fcc39f838`. Video: <https://www.youtube.com/watch?v=Mmw39T_dBLI&list=PLgKCjZ2WsVLS_VcVMrFF6eeiI_ER7c6a2&index=10>

```text
What flashing is: Flashing means lighting up the entire screen or a character; it is a personal term rather than an official one (0:07-0:17).
Retro vs. modern games: Modern ports tend to be milder due to stricter regulations, whereas older games on CRT displays were much brighter and flashier (0:18-0:30).
Screen vs. character flashes: Flashing the screen boosts impact over a large area like screen shake, while flashing a character highlights status changes (0:31-0:49).
Additive color & contrast issues: Adding color—such as alternating normal colors with white—can lower contrast, blend into bright backgrounds, or feel washed out when applied evenly (0:50-1:35).
Contrast & Super Smash Bros. Ultimate: Older games mixed bright and dark flashes for visibility, while Super Smash Bros. Ultimate added shadows so bright hits do not wash out (1:36-2:18).
Camera distance & status cues: Flash intensity can vary with camera distance; white flashes can show invulnerability on getup, yellow flashes can show throw invulnerability, and rim lighting or status lighting can show state changes (2:19-3:44).
Brief timing & display quirks: Because flashes usually last only a moment and can look different depending on LCD response times, they take care to get right when adding impact (3:45-4:00).
```

## 11. Limits on Particle Effects

HQ record `8d7405f5-f96b-4d16-a224-7960de48e3e3`. Video: <https://www.youtube.com/watch?v=jAQv4PTQvQE&list=PLgKCjZ2WsVLS_VcVMrFF6eeiI_ER7c6a2&index=12>

```text
(0:03) Effects that burst outward in large quantities are generally called particles, meaning tiny grains.
(0:12) This includes billboards, which were discussed earlier, as well as particle filters.
(0:30) Particle-like effects have appeared since Kirby's Dream Land, when even displaying anything was tough.
(0:39) Restrictions eased as hardware power grew and particle processing got lighter, though they never hit zero.
(0:49) Using tons of particles would be great, but since that's not possible, developers set rules and limits.
(0:56) The basic rule is to keep lifespans short, even though having effects linger longer on screen would be nice.
(1:21) A particle counter shows how many are active; what looks like many water bubbles from a sphere is actually multiple bubbles drawn on a few boards.
(1:40) Staggering timing avoids spawning many particles at once and reduces how many appear simultaneously.
(1:54) Staggering positions avoids overlapping, since stacked particles are wasted.
(2:07) Making effects slightly larger helps get more value out of each displayed billboard rather than having tiny ones.
(2:25) Rich effects like in Tekken 7 are enviable, though Super Smash Bros. has different hardware limits, camera distances, and hit mark counts.
(2:40) Still, they worked hard to recreate them, even if rapid multi-hits cannot match everything.
(2:57) Each game has to aim for maximum impact within its acceptable limits.
(3:04) Defeat effects in the original Kirby's Dream Land look like particles across several patterns.
(3:20) Those stars were actually placed by hand frame by frame using only position coordinates, with no movement code or data.
(3:33) Explosions from bombs and similar effects are built the same way using only placement patterns.
(3:43) Many of these were clicked together using a tool running on the Famicom—using more memory, yet running lightly.
(3:54) Inhaling effects can also be called particles, using randomized movement patterns.
(3:58) Mixing white and black pixels ensures visibility against any background color.
(4:10) Back then, spending 8 or 16 graphics slots on 2- or 4-pixel art felt wasteful, and older hardware's scarcity mindset shaped a frugal approach to game making.
```
