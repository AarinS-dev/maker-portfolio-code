# Maker Portfolio Code: Aarin

Selected scripts from two of my live Roblox games. These are not the full codebases.

## Control A Friend

A 2-player obstacle course where each player controls their own character but sees through their friend's camera.

Play it: https://www.roblox.com/games/71277396495701

My role: I came up with the idea and design, tested the game, and helped with parts of the scripting. My team's scripter wrote most of the code, and it is shared with their permission.

| File | What it does |
|---|---|
| `PairClient.client.lua` | Runs on each player's device. Switches the camera to the partner, adds the "YOU" marker, and guides players to an open chamber. |
| `PairHandler.excerpt.server.lua` | Excerpt from the server script. Tells each player whose camera to use and runs the pairing countdown. |
| `ObstacleHandler.server.lua` | Runs the obstacles, including buttons that only work for one player in the pair. |

## Guess My Squishy Dumpling

Two players each pick a squishy. Tiles reveal pieces of the picture until someone guesses the other player's pick.

Play it: https://www.roblox.com/games/89054386877361

This game is built on a framework bought from Wazaply, a fellow Roblox developer. Part of the tile guessing system came from that framework. Shared with his permission, with the original comments left in.

| File | What it does |
|---|---|
| `GridManager.lua` | Splits the picture across the tiles and picks which tile to reveal, with a pull toward the center of the board. |
| `SpectatorRevealClient.client.lua` | Shows revealed tiles to people watching a match. |
