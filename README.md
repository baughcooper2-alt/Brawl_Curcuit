# Brawl Circuit

An original 3D platform fighter for Steam: percent-based knockback, blast zones, stocks, ledges, shields, dodges, grabs
and techs, on a deterministic 60 Hz simulation built for rollback netcode.

This is the commercial version. Only original or properly licensed content goes in. See [ROADMAP.md](ROADMAP.md) for
the plan and the clean-IP rule, and [CREDITS.md](CREDITS.md) for the license of every asset.

## Layout

```
BrawlCircuit/                    Unity 6 project
  Assets/BrawlCircuit/Sim/       pure C# simulation (no UnityEngine): core, engine, AI, net
  Assets/BrawlCircuit/Runtime/   game: loop, input, camera, views, effects, menus, VFX arena, Move Lab
  Assets/BrawlCircuit/Editor/    editor tools (Brawl Circuit > Set Up Project makes the boot scene)
  Assets/BrawlCircuit/Scenes/    CombatVFX_TestArena: the VFX arena and the Move Lab
  Assets/BrawlCircuit/Tests/     sim checks (also run by SimTests)
  Assets/StreamingAssets/data/   fighters, stages and mechanics as JSON
SimTests/                        .NET console runner for the sim checks (no Unity needed)
tools/rigfix/                    Blender scripts that clean up a fighter GLB and render stress poses
tools/anim/                      Blender scripts that keyframe and check the fighters' attacks and write their move data
```

## Run the sim checks

The project needs the .NET 8 SDK. The Unity 6 editor ships one, so there is no separate install:

```powershell
& "C:\Program Files\Unity\Hub\Editor\6000.6.4f1\Editor\Data\DotNetSdk\dotnet.exe" run -c Release --project SimTests
```

The command prints `ALL PASSED` and exits with 0 when every check passes. Pass `--only=<prefix>` to run some checks.

## Open in Unity

Open `BrawlCircuit/` with Unity 6000.0.32f1 (installed at `D:\Unity Editors\6000.0.32f1`) from Unity Hub, then run **Brawl Circuit > Set Up Project** once. That makes
`Scenes/Main.unity`, an empty boot scene (GameLoop builds everything at runtime), and puts it in the build. Press Play in
any scene to start the game. To build moves, open `Scenes/CombatVFX_TestArena`, press Play, and pick **MOVE LAB**. SAVE
there writes the fighter's file in `StreamingAssets/data/characters`.
