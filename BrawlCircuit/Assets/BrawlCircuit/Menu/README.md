# Brawl Circuit — Unity menu props

Note (2026-12-24): the menus no longer use these props. The arena, podiums and rooms are built in code now: `tools/stages/menu/README.md`.

Four modeled environment props based on the supplied Brawl Circuit references. Use the **FBX** files from `Assets/BrawlCircuit/Menu/Models/` in Unity. The same-name **GLB** files under `Model Previews/` are material-rich inspection copies (no Unity glTF importer required if you use FBX). All four are static game assets; no character rigs or clips were modified or included.

## Import

1. Copy `Assets/BrawlCircuit/Menu/Models/` into the corresponding folder in your existing Unity project. These are FBX exports in metres using a Y-up axis preset. Start at importer scale 1 with file units respected; check world dimensions and facing before applying any extra transform. Every exported model root is at floor level. The character-dependent sizes below are starting points; compare in your scene to the actual Darwin mesh and capsule.
2. Build prefabs from the imported assets so camera anchors, colliders, materials, and animation stay separate from source FBX. Use the shipped named material assignments. There are no external textures; colors are material-based. FBX import into URP/HDRP can change roughness/smoothness, metallic appearance, and emission. Use pipeline-appropriate shaders and turn on emission on the named cyan and amber renderers if the importer doesn't carry it over. Add bloom only if desired.
3. Animate transforms, LED intensity, and separate VFX in Unity. The prop models themselves contain no baked animation. Keep the existing Darwin and Koko rigs; use the game's menu or combat idle as a placeholder before authoring custom menu clips.

## Placement and mesh details

| FBX stem | Bounds (width × height × depth) | Triangles | Placement |
|---|---:|---:|---|
| `BC_Menu_FighterPlatform` | 2.280 × 0.399 × 2.280 m | 10,648 | Root at floor, center. Place fighter feet at local height **0.392 m**, on the **1.59 m** clear standing circle inside the inlay. `P04_Standing_Deck` is separate. Drive `P11_Cyan_LED_1` through `4` for player colors or lock-in pulses. |
| `BC_Menu_EntranceArch` | 3.650 × 3.449 × 1.014 m | 16,800 | Root between the feet. The modeled opening is physically unobstructed; a centered **1.80 m wide × 2.70 m high** rectangle was sampled through its depth. Build colliders around the frame, not one box across the opening. `A10_Amber_Guide_*` and `A13_Cyan_Pylon_Light_*` are separate, as are the keystone and rear service lenses. |
| `BC_Menu_CustomizationWorkstation` | 1.740 × 1.875 × 0.759 m | 8,918 | Floor root centered on the bench; counter height **0.900 m**. The lamp has base, lower arm, upper arm and head pivots. Drawer fronts can slide independently; there are no drawer interiors. The lamp is a pivoted assembly, not a rigged character. |
| `BC_Menu_StadiumSeatingModule` | 5.099 × 2.370 × 2.869 m | 13,568 | Pivot on wedge bisector at floor level. Place the module root **8.56 m from arena center**, with the **seat faces facing the center**. Rotate copies in **30°** steps around the common center (12 for a full circle); do not rotate in place or mirror alternating modules. In the exported FBX axis convention the local center offset is `(0, 0, -8.56)` m; use the direction the seat fronts face if your importer rebakes axes. The rails are capped per module, not welded across adjacent wedges. |

These are close-up menu models. For a stadium full of repeated modules, reuse one prefab/mesh and shared materials, and add a simpler LOD if profiling shows it is needed. Optional extras from the source brief (a separate locker bank, floodlights, scoreboard and equipment rack) and character animation work are not part of the four-prop set.

**Verification:** Reimported all four FBX files in Blender, measured exported bounds and floor pivots, inspected multiple GLB views, checked 97 standing-deck samples and the solid underside, and sampled 513 paths through the arch. Checked the seating wedge repeat seams and workstation articulation. Unity scene import, the project's shader mapping, and actual fighter fit were not run.
