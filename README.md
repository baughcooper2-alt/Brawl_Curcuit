# Brawl Circuit

An original 3D platform fighter for Steam: percent-based knockback, blast zones, stocks, ledges, shields, dodges, grabs
and techs, on a deterministic 60 Hz simulation built for rollback netcode.

This is the commercial version. Only original or properly licensed content goes in. See [ROADMAP.md](ROADMAP.md) for
the plan and the clean-IP rule, and [CREDITS.md](CREDITS.md) for the license of every asset.

## Layout

```
BrawlCircuit/                    Unity 6 project (runtime not brought over yet)
  Assets/BrawlCircuit/Sim/       pure C# simulation (no UnityEngine): core, engine, AI, net
  Assets/BrawlCircuit/Tests/     sim checks (also run by SimTests)
  Assets/StreamingAssets/data/   fighters, stages and mechanics as JSON
SimTests/                        .NET console runner for the sim checks (no Unity needed)
```

## Run the sim checks

The project needs the .NET 8 SDK. The Unity 6 editor ships one, so there is no separate install:

```powershell
& "C:\Program Files\Unity\Hub\Editor\6000.6.4f1\Editor\Data\DotNetSdk\dotnet.exe" run -c Release --project SimTests
```

The command prints `ALL PASSED` and exits with 0 when every check passes. Pass `--only=<prefix>` to run some checks.
