# Brawl Circuit

Before planning, creating or changing any fighter, moveset or animation, use the `fighter-animation` skill
(`.claude/skills/fighter-animation`). This includes vague requests such as "polish Kaiser" and larger tasks where
animation is only one part.

Before planning, creating, changing or reviewing any visual effect (hit marks, trails, explosions, projectiles, auras,
flashes, screen shake, KO and ultimate effects), use the `fighter-vfx` skill (`.claude/skills/fighter-vfx`). Use both skills
when a move's motion and effects change together.

## Interface work

Before designing, building, reviewing or changing any menu, HUD or other screen, read `docs/ui-guide.md` and open the
skills it names for the job. In short:

- **Order of authority:** the owner's pictures and words, then this game's existing look (`docs/ui-guide.md`), then the
  skills. A skill's own art style never overrides the first two.
- **Skills** (`.claude/skills`): `game-ui-ux` for every screen; `game-ux-ui-design` when matching a reference picture or
  building a new screen; `gamedev-ui-ux` for scaling, HUD and focus rules; `game-ui` for its checklists only, not its ink-outline
  style; `game-detail-bar` for a last polish pass; `game-asset-pipeline` for new art or sound; `game-visuals` for lights,
  materials and particles; `audio-design` for sound; `performance-optimization` when frames drop; `using-unity` first for
  any Unity engine question (its index points to the right guide).
- **The bar:** animated menus, 3D fighters on screen, hover / focus / selected / pressed states on everything, controller,
  keyboard and mouse alike, sound on every action, a steady 60 FPS, reduced motion respected. Smash Ultimate and MultiVersus
  are the measure for quality only: every shape, icon and word is our own.
- **Keep what works:** read the current code first, change the drawing and leave game rules, routes and saved settings alone.
- **Prove it:** run UI Shots, look at the pictures beside the reference, fix what is wrong, and run them again before
  calling a screen done.
