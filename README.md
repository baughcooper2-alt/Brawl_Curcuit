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

### Quick Play (testing matches)

The game opens on **QUICK PLAY**, one panel with plain buttons (`Runtime/UI/GameUI.QuickPlay.cs`). It needs no menu art. Pick:

- both fighters
- who player 2 is: a CPU and its level, a dummy that stands still, or a second player
- the stage
- the mode: versus, training or endless
- the stocks
- whether hitboxes show
- the surge meter: on, it fills as fighters deal and take damage; full, neutral special unleashes their Circuit Breaker

Then press START, or Enter, or Start on a controller. Each match returns to this panel, with the last picks kept.

In a match, a strip at the top lists the test keys:

| Key | Action |
| --- | --- |
| `2` | Hitboxes (red), hurtboxes (yellow), ECB and shield on or off |
| `3` | Slow motion |
| `4` | Frame step on or off |
| `5` | Advance one frame while frame step is on |
| `6` | Fill player 1's surge meter (surge meter on) |
| `0` | Reset positions and damage |
| `Esc` | Pause, then restart or quit |

**Keyboard controls**

- Player 1: WASD to move, J attack, K special, Space jump, L shield, U grab, and the arrow keys for smash attacks.
- Player 2: the arrow keys to move, `,` attack, `.` special, `/` jump, `'` shield, `;` grab.
- Controllers take over when they are plugged in.

F1 opens the full title menu, and F1 on the title screen comes back to Quick Play.

### Make your own moves (Move Lab)

Press **MOVE LAB** on Quick Play. The Studio opens on **QUICK START**, which makes a move in three clicks:

1. **Pick what the move is.** There are 12 recipes:
   - Punches: jab, big punch, uppercut, hammer slam, elbow
   - Kicks: front kick, high kick, low sweep, stomp, knee
   - Body: headbutt, shoulder charge
2. **Pick how it feels.** Choose the side, speed, power, reach, wind-up and launch. The fighter on the right plays the move straight away, and every change remakes it.
3. **Pick the move it replaces**, for example SIDE ATTACK (side + attack), then press **PUT IT IN AND TRY IT**. The game sets the move's animation, timing, hit zone, damage and launch, and the fighter does it on the dummy.

Each recipe is built from key poses that follow basic animation rules:

- **Wind-up:** the body pulls back first.
- **Strike:** the hit is fast, and the body's weight goes with it.
- **Follow-through:** the hit pose holds briefly, then the fighter eases back to standing.

Because of this, any mix of choices still looks like a real attack. Slower moves hit harder, so they stay fair.

To change a move further, use the steps below QUICK START:

- Drag the coloured dots on the fighter to reshape the move.
- Move the hit points.
- Fine-tune the move under IN A MATCH.

The recipes live in `Sim/Data/MoveRecipes.cs`, and the screen is `Runtime/UI/GameUI.MoveRecipes.cs`. A sim check makes sure every recipe with every mix of choices makes a valid move.
