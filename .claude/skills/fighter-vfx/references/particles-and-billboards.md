# Particles and billboards

Sources: transcripts 11 (Limits on Particle Effects) and 7 (Billboards). HQ has no example pictures for Billboards.

## Particles: get more from fewer

Limits never went away, so each game aims for the most impact inside its own.

1. **Keep lives short.** The basic rule.
2. **Combine several into one.** What looks like many bubbles is several bubbles drawn on a few boards.
3. **Stagger timing**, so they do not all appear at once.
4. **Stagger positions.** Stacked particles are wasted.
5. **Draw them slightly larger**, instead of many tiny ones.

![Several bubbles on each board](pictures/particles-combined.jpg)
![One large board of flame](pictures/particles-large-billboard.jpg)

- Smash cannot match Tekken 7's richness: different hardware limits, camera distance and number of hit marks. Our camera and
  player count are closer to Smash's.
- Mixing white and black pixels keeps an effect visible on any background.
- *Kirby's Dream Land* placed its defeat stars by hand, frame by frame. A few well-placed pieces can beat a random spray.

## Billboards

A billboard is a flat polygon that always faces the camera. Most particles are billboards.

- Cheap, and best for things without solid substance, such as light and glow.
- Pausing an explosion and moving the camera reveals the flat cards. Extra touches such as sparks are still needed.
- Solid objects can look odd as billboards when the camera moves round them, like Smash's food items.
- **Y-axis billboards** turn only round the vertical axis. Using that setting on an effect by mistake can make it look thin.

For us: use cards for light, glow, smoke and sparks. Use meshes for solid things the camera can pass.
