# Online play

ONLINE in the main menu: SOLO (1 vs 1), TEAMS (2 vs 2), SQUADS (1 vs 1, three fighters each, one after another) and
TEAM SQUADS (2 vs 2, three fighters each). Found by searching (CASUAL or RANKED) or played in a room.

## What works without anything set up

Rooms on one network (two PCs in the same house). MAKE A ROOM starts a small server inside the game; other copies of the
game on the network find it by themselves in ONLINE > ROOMS, or join with the room's code. Windows may ask once whether the
game may use the network: allow it on private networks.

## What the internet needs

One machine that is always on and that everyone can reach: a small rented Linux server is enough, since the server only
passes button presses on and doesn't play the matches. On it:

1. Install the .NET 8 runtime.
2. On a PC with the .NET 8 SDK: `dotnet publish tools/server -c Release -o server-out`, and copy `server-out` over.
3. Run `dotnet brawl-circuit-server.dll --port 47800 --name "EUROPE" --ladder ladder.tsv`, kept running by the system
   (a systemd service, for instance).
4. Open UDP port 47800 in its firewall.
5. Put its address in `BrawlCircuit/Assets/StreamingAssets/data/online.json`, `"server": "play.example.com:47800"`, and
   build the game again. Until then a player can type the address in ONLINE > ROOMS > SERVER.

`ladder.tsv` holds the ranks: keep copies of it. `--ladder none` turns ranked play off.

Everyone in a match must have the same version of the game's fighters and stages; the server only puts equal ones together.

## How a match works

- **Every machine plays the whole match itself** from everybody's button presses. The match rules give the same result on
  every machine for the same presses, so only presses travel.
- **Nobody waits** (`Sim/Net/Rollback.cs`). Your own presses count two to four ticks later (the server picks it from the
  slowest ping). For the others the game assumes they're still holding what they last held; when the truth arrives and was
  different, the match goes back to that tick and plays forward again within one frame, up to ten ticks. Beyond that it
  stops and says who it's waiting for.
- **What you see** (`Runtime/GameLoop.Online.cs`): a hit or sound that turns out not to have happened isn't taken back, but
  a KO and the end of the match are only shown once they're certain. A fighter who turns out to be elsewhere slides there
  over a few frames.
- **The server has the last word** on presses and on who has left (`Sim/Net/GameServer.cs`). Someone who leaves, or isn't
  heard from for 6 seconds, is out of the match from the same tick everywhere, and loses it.
- **Every second the machines compare notes.** If their matches ever differ, the match is called off and nobody's rank moves.
- **Ranks:** a rating per mode, 1000 to begin with, moved by who you beat (Elo). SPARK, COPPER, SILVER, GOLD, VOLT, GRAND
  CIRCUIT. A season is three months; a new one starts everyone half way back to 1000. A result counts only when the
  players still there agree on it.
- **A player** is known by a random number their game made the first time it went online, kept in its settings. There are no
  accounts, names aren't reserved, and someone who changes PC starts again. Steam accounts can take its place later.

## Limits worth knowing

- Packets aren't encrypted. They hold names and button presses, nothing private.
- The server believes a match's result when the players agree. Two people working together can cheat the ladder.
- One connection per player: two people on one PC can't go online together yet.

## Checking it

- `SimTests` (`--only=online`): matches over a pretend network with 12% of packets lost and 15 to 75 ms delay, four players,
  squads, someone leaving, rooms, the search, the ladder, real sockets.
- `UIShots -onlineOnly` (Editor/OnlineShots.cs): every online screen, and real matches against pretend players.
