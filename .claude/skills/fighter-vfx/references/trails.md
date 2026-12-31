# Swing and blade trails

Source: transcript 8 (Blade Trails). "Picture" marks what comes from a screenshot instead.

Trails give attacks strong impact and feel. Smash uses them for swords and similar blur for punches and kicks.

![A kick's trail](pictures/trail-kick.jpg)

## Two methods

| | Polygon path | Single mesh |
|---|---|---|
| How | Polygons along the weapon's path, like a folding fan, from delayed positions; the tail fades by transparency | One shaped mesh placed for one frame |
| Use for | Most swings | Ultra-fast strikes, where hitstop gives players time to see it |
| Risk | Following a very fast path gives an angular shape (picture) | Easy to miss if the attack does not land |
| Same every time? | Only if the sampled motion is the same | Yes, the shape is set |

![Polygon path](pictures/trail-polygon-path.jpg)
![Shown for a moment](pictures/trail-single-frame.jpg)

The last row of the table is our reasoning, and matters for the team's trail consistency task: see
[team-rules.md](team-rules.md).

## Swing angle

A flat horizontal slash is nearly invisible from the side. Smash adjusts the **animation** so the trail shows. If a trail
looks thin, check the swing's angle to the camera before widening the ribbon, and take the change to `fighter-animation`.

![The same slash, hidden and visible](pictures/trail-swing-angle.jpg)

## A look per fighter

| Fighter | Trail |
|---|---|
| Lucina | Standard blue |
| Marth | Sharp edges |
| Ike | Rough, heavy strokes |
| Young Link | Jagged, a strike more than a slash |
| Pit | Two colours, matching his weapon |
| Shulk | Electronic |
| Bayonetta | Her own flair |
| Pyra | Flames, as if the sword burns |
| Mii Swordfighter | Tailored to each weapon |
| Travis | Glowing beam katana, no quick fade |

![Two colours to match the weapon](pictures/trail-two-tone.jpg)

For ours, decide three things from the fighter: edge (clean, ragged, jagged), material (steel, fire, water, light) and
colours (from the weapon). Two fighters with the same three answers need another look.
