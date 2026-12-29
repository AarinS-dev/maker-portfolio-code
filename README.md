# Maker Portfolio Code: Aarin

Code from two of my live Roblox games and my BWSI team project. For the Roblox games, I shared the main game scripts instead of the full code because both games are live and could be copied. 

## Control A Friend

A 2-player obstacle course where each player controls their own character but sees through their friend's camera.

Play it: https://www.roblox.com/games/71277396495701

My role: I came up with the idea and design, tested the game, and helped my team's scripter with the code. We worked on it together, and it is shared with his permission.

| File | What it does |
|---|---|
| `PairClient.client.lua` | Runs on each player's device. Switches the camera to the partner, adds the "YOU" marker, and guides players to an open chamber. |
| `PairHandler.server.lua` | The main server script. Pairs players up, tells each player whose camera to use, and handles checkpoints, revives, and leaving. |
| `ObstacleHandler.server.lua` | Runs the obstacles, including buttons that only work for one player in the pair. |
| `ObstacleClient.client.lua` | Shows the obstacles on each player's screen, including the bridge that opens when two buttons are pressed at once. |
| `TutorialHandler.server.lua` | Tracks which tutorial step each player is on. |
| `TutorialClient.client.lua` | Shows the tutorial steps on screen. |
| `CollisionsMain.server.lua` | Lets players walk through each other. |
| `CollisionClient.client.lua` | Turns a part solid or not solid for one player. |

## Guess My Squishy Dumpling

Two players each pick a squishy. Tiles reveal pieces of the picture until someone guesses the other player's pick.

Play it: https://www.roblox.com/games/89054386877361

This game is built on a framework bought from Wazaply, a fellow Roblox developer. Part of the tile guessing system came from that framework. Shared with his permission. I added the 20x20 Extreme board.

| File | What it does |
|---|---|
| `GridManager.lua` | Splits the picture across the tiles and picks which tile to reveal, with a pull toward the center of the board. |
| `SpectatorRevealClient.client.lua` | Shows revealed tiles to people watching a match. |
| `RevealClient.client.lua` | Moves the camera over the board, flashes the tiles, and flips the chosen one. |
| `BoardImageClient.client.lua` | Builds the picture on each player's device so big boards don't lag. |
| `PixelateModule.lua` | Blurs a picture into blocks. |

## The Lost Souls of Jiangshi Island (BWSI)

A Unity game that tests how much players trust an AI helper that is sometimes wrong. Built by a team of five at MIT Beaver Works Summer Institute.

Play it: https://safm1rza.itch.io/lost-souls-of-jiangshi-island

My role: Team lead. I worked on the Oracle, the AI helper.

| Files | What they do | Who made them |
|---|---|---|
| `Oracle/loader.py` | Loads each version of the game's waves and stops if anything is missing or invalid. | Me |
| `Oracle/validator.py` | Checks that the three versions match except for where the Oracle's mistakes happen. | Me |
| Everything else | The rest of the game's scripts and wave settings. | Team Hopper: Aarin, Zhong, Safiullah, Brielle, and Iana |

Shared with permission from the program and my teammates. Player data and art are not included. The server link and password in `SessionUploader.cs` were removed.
