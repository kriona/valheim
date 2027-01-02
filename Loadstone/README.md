# Loadstone

Press J while looking at a ward you built or that lets you in to keep the world around it loaded and running - your farm keeps growing, your smelters keep smelting and your animals keep breeding while you're away. Each press moves the ward on to the next setting:

- **Not kept loaded** - the ward performs it's normal wardly functions (the default)
- **Loaded when a player is near** - the area around the ward is loaded and runs for any player near enough to reach it, as if they were standing at the ward. This allows you to extend simulation distance when you're nearby. It reaches as far as the game loads around a player, from one ward on to the next, so a line of wards keeps a whole base running while you're anywhere in it (up to 600 meters away)
- **Loaded through a portal** - the area around the ward is loaded and runs while a player is near the other end of a portal inside the ward's circle, however far away that is. A farm in the Meadows keeps running while you're at a base in the Mountains. Set it on the ward at the farm, and at the base too if you want the base loaded while you're at the farm. It only reaches through one portal
- **Always loaded** - the area around the ward is loaded and runs all the time, run by the server, whether anyone is near or not

The area kept loaded is the one the game loads around a player standing at the ward, by the world's simulation distance (not the ward's circle, which is smaller). The setting is saved on the ward itself, so it's the same for every player and stays when you leave.

- A ward's builder and the players it lets in can change it
- A ward that's turned off doesn't load anything

An always loaded ward costs the server as much as a player standing there would, and one loaded through a portal costs your game about as much again as the area around you, so keep them to the places that need them.

<img src="images/loadstone.jpg" alt="A loadstone ward" width="500">

## Sharing Wards

A ward you build lets in the players of the wards around it. A base shared by a group grows with each ward any of them builds, without the others having to be online to add themselves while its builder turns it off. You're told how many players it let in, and its hover text lists them. The game doesn't let a ward's builder take a player off it, so turn `ShareAccess` off before building a ward that should let in only you.

## Configuration

`BepInEx\config\kriona.Loadstone.cfg` is created on first run, and changes take effect as soon as the file is saved. You do not need to restart Valheim or rejoin the world.

- `Enabled` - `false` disables this mod, and the world around the wards unloads as it does when a player leaves. What each ward keeps loaded is kept until the mod is re-enabled (default `true`)
- `CycleKey` - the key to press while looking at a ward you built or that lets you in, optionally with modifiers, e.g. `J` or `LeftControl + J` - `None` turns the key off while keeping what each ward keeps loaded (default `J`)
- `ShareAccess` - `true` has a ward you build let in the players of the wards around it that you can use, while `false` leaves it letting in only you, as the game does (default `true`)

## Installation

With a mod manager, install Loadstone from [Thunderstore](https://thunderstore.io/c/valheim/p/Kriona/Loadstone/) using r2modman or the Thunderstore Mod Manager (which install BepInExPack for Valheim), from [Hexium](https://valheim.hexium.gg/mods/Kriona/Loadstone) using Gale, or from [Nexus Mods](https://www.nexusmods.com/valheim/mods/5120) using Vortex.

By hand:

1. Install BepInExPack for Valheim from [Thunderstore](https://thunderstore.io/c/valheim/p/denikson/BepInExPack_Valheim/), [Hexium](https://valheim.hexium.gg/mods/denikson/BepInExPack_Valheim) or [Nexus Mods](https://www.nexusmods.com/valheim/mods/3605)
2. Extract the zip into your Valheim folder, or copy `Loadstone.dll` into `BepInEx\plugins`

On a server, the server needs it for any ward to be kept loaded, and so does every player who sets wards. A ward lets in the players of the wards around it when the player who builds it has the mod, whether the server or anyone else does. A ward kept loaded when a player is near or through a portal only runs for the players who have it, while one kept always loaded runs on the server for everyone.
