Make two small 3D prop packs, one for each of the fighters Darwin and Koko in my original game Brawl Circuit. The props dress each fighter's backstage menu room so that a player can tell at a glance whose room it is. They must match the nine Brawl Circuit room FBXs you already made (Main Arena Backstage, Genetics Lab, Robotics Garage and the rest): the same navy, cyan and gold palette, the same chunky, clean, stylized sports-entertainment look, and the same export and material rules. Everything must be original, with no real brands, logos, text from other games, or recognizable characters.

THE FIGHTERS

Darwin's room is the Genetics Lab (BC_GeneticsLab.fbx).
- Who he is: a brainy beast with a big, oversized brain. He is a genius scientist-brawler who fights with purple telekinesis.
- His kit: energy discs, a portal device, a ray gun and power gauntlets.
- His colour accent inside the room's navy, cyan and gold: telekinetic purple and violet glow.

Koko's room is the Robotics Garage (BC_RoboticsGarage.fbx).
- Who he is: a scrappy mechanic brawler with a mechanical arm, who builds and tinkers.
- His kit: sparks, embers, welding, hydraulics and heavy tools.
- His colour accent inside the room's navy, cyan and gold: hot ember orange and amber glow.

DARWIN PACK (about 10 props)

1. A floating brain specimen tank: a tall glass cylinder with a stylized brain inside. The glass is a separate mesh.
2. A wall-mounted energy disc rack holding three of his discs, edge-on, with glowing rims.
3. A display pedestal for his portal device, with a small closed portal ring standing above it.
4. A ray gun on a weapon-display stand, behind a glass case. The glass is a separate mesh.
5. A pair of power gauntlets on a wall mount.
6. A chalkboard-style holo screen covered in abstract formulas and DNA spirals, with no readable words.
7. A telekinesis test rig: three small crates and a dumbbell frozen in mid-air above a base plate. Each floating object is a separate mesh so it can bob.
8. A cluttered desk with stacked books, beakers and a small brain-shaped trophy.
9. A wall banner with Darwin's original emblem: a stylized brain inside a hexagon. No text.
10. A floor decal ring with the same emblem, to sit around his podium.

KOKO PACK (about 10 props)

1. A spare mechanical arm hanging on a hoist chain. The arm and the chain are separate meshes.
2. A rolling tool chest in navy and gold, with drawers as separate meshes.
3. A welding station with a mask on a hook and a torch.
4. A half-built robot torso on a work stand, with exposed hydraulics.
5. A wall pegboard with wrenches and hammers. Each tool is a separate mesh.
6. An engine block or generator with glowing ember vents.
7. A tyre and parts stack with an oil drum.
8. A workbench vice holding a glowing hot metal bar.
9. A wall banner with Koko's original emblem: a gear clenched in a fist. No text.
10. A floor decal ring with the same emblem, to sit around his podium.

TECHNICAL RULES (same as the rooms)

Export and scale
- Export each prop as its own FBX, Y-up, in metres. Name them BC_Darwin_Prop_<Name>.fbx and BC_Koko_Prop_<Name>.fbx.
- Use realistic sizes next to a fighter about 1.75 m tall. Floor props are up to about 2.2 m tall.
- Put each pivot at the bottom centre, where the prop touches the floor or wall. Wall props have their pivot on the wall-facing side.

Size limits
- About 300 to 2,500 triangles per prop, and no more than about 18,000 for each pack.

Materials (the game finds glowing parts by these names)
- Use one shared material slot, BC_Environment_PBR, on the same BC_Environment texture atlas as rooms 01 and 03 to 09. Add atlas regions if you need them.
- Name glowing parts with emission material slots:
  - BC_Environment_Emission_Architecture_Cyan
  - BC_Environment_Emission_Architecture_Gold
  - BC_Environment_Emission_Podium_Gold
  - new for Darwin's purple: BC_Environment_Emission_Accent_Purple
  - new for Koko's orange: BC_Environment_Emission_Accent_Ember
- Name glass parts BC_Environment_Glass_Cyan.
- Embed the base colour and normal maps, as with the rooms.

Moving parts
- Make every part that should move a separate, clearly named mesh with a sensible pivot. Examples: Tank_Brain, Float_Crate_01, Hoist_Arm, Drawer_01.

Do not include
- Rigs, animation clips, colliders, lights, cameras or a background.

PLACEMENT FILE

Also give me a placement file for each pack: one JSON array per room, in the room's own root space (metres, Y-up, the root at the bottom of the plinth, the walk surface at +0.22 m, the front podium centred at about x 0, z +1.39, and the back wall at about z -2.7). Each entry is { "model": "BC_Darwin_Prop_<Name>", "pos": [x, y, z], "rotY": degrees, "scale": 1 }.

Placement rules
- Keep the front podium (radius 1.7 m) and the space in front of it clear, because the camera looks at the fighter from the front.
- Put the props along the back and side walls, and fill the empty spots in the existing room without blocking its built-in pieces.

QUALITY CHECK

Check every FBX by reimporting it cleanly in Blender. Report the triangle counts, the material slot names and the pivot positions, and include a preview render of each room with its props placed. Package everything as one zip with this structure:

- Props/Darwin/
- Props/Koko/
- Placement/darwin_lab.json
- Placement/koko_garage.json
- Textures/
- Preview/
- Unity-Import.txt
