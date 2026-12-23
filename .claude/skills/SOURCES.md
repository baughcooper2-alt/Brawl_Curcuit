# Where the interface skills came from

Installed 2026-12-23 from six packages. Each skill folder keeps its licence. To update one, copy it again from its source
and keep the folder names below.

| Skill folder | Package | Version | Licence |
|---|---|---|---|
| `game-ui-ux` | parodyband/game-ui-ux | f36ba36 | MIT |
| `using-unity` | Unity-Technologies/unity-agent-plugin | c2eab5c (0.1.12-beta) | Unity Companion License |
| `game-detail-bar`, `game-asset-pipeline` | Xyloforge/claude-game-skills | e5ef9c2 | MIT |
| `game-ux-ui-design` | SillyToolValley/game-ux-ui-skill | b13b9cb | MIT |
| `game-ui` | maitrithanh/game-ui-skill | 9dec518 | MIT |
| `gamedev-ui-ux`, `audio-design`, `performance-optimization`, `game-visuals` | gamedev-skills/awesome-gamedev-agent-skills | 2edd54a | Apache-2.0 |

Left out on purpose:

- `gamedev-ui-ux` is that library's `game-ui-ux`, renamed because parodyband's has the same name.
- The rest of the gamedev-skills library: other engines, or copies of skills the owner already has (game feel, cameras, combat,
  input, Unity animation / physics / scripting).
- The Unity plugin's start-up hook. The line in `CLAUDE.md` does its job.
- `game-ux-ui-design`'s optional `ui-ref` command-line tool. The skill works without it.
