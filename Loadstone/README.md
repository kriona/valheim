# Loadstone

Press J while looking at a ward you built to keep the world around it loaded and running - your farm keeps growing, your smelters keep smelting and your animals keep breeding while you're away. Each press moves the ward on to the next setting:

- **Not kept loaded** - the ward performs it's normal wardly functions (the default)
- **Loaded when a player is near** - the area around the ward is loaded and runs for any player near enough to reach it, as if they were standing at the ward. It reaches as far as the game loads around you, and from one ward on to the next, so a line of wards keeps a whole base running while you're anywhere in it, up to 600 meters away
- **Always loaded** - the area around the ward is loaded and runs all the time, run by the server, whether anyone is near or not

The area kept loaded is the one the game loads around a player standing at the ward, by the world's simulation distance - not the ward's own circle. The setting is saved on the ward itself, so it's the same for every player and stays when you leave. Pressed at a ward, the key doesn't also do what the game does with it.

- The ward's hover text shows what it keeps loaded, with the key for the player who built it
- Only the player who built a ward can change it, as only they can turn the ward on and off
- A ward that's turned off keeps nothing loaded until it's turned on again, keeping its setting meanwhile - its hover text says so
- Only players' wards can be set - not the Dvergr's, and not Viking Villages' Viking wards, which already keep the world around them running while a player is near

An always loaded ward costs the server as much as a player standing there would, so keep them to the places that need them.

## Sharing Wards

A ward you build lets in the players of the wards around it - every ward its circle overlaps that you can use yourself, as its builder or a player added to it, with that ward's builder and the players added to it. A base shared by a group grows with each ward any of them builds, without the others having to be online to add themselves while its builder turns it off. You're told how many players it let in, and its hover text lists them. The game doesn't let a ward's builder take a player off it, so turn `ShareAccess` off before building a ward that should let in only you.

## Configuration

`BepInEx\config\kriona.Loadstone.cfg` is created on first run, and changes take effect as soon as the file is saved. You do not need to restart Valheim or rejoin the world.

- `Enabled` - `false` disables this mod, and the world around the wards unloads as it does when a player leaves. What each ward keeps loaded is kept until the mod is re-enabled (default `true`)
- `CycleKey` - the key to press while looking at a ward you built, optionally with modifiers, e.g. `J` or `LeftControl + J` - `None` turns the key off while keeping what each ward keeps loaded (default `J`)
- `ShareAccess` - `true` has a ward you build let in the players of the wards around it that you can use, while `false` leaves it letting in only you, as the game does (default `true`)

## Installation

With a mod manager, install Loadstone from [Thunderstore](https://thunderstore.io/c/valheim/p/Kriona/Loadstone/) using r2modman or the Thunderstore Mod Manager (which install BepInExPack for Valheim), or from [Nexus Mods](https://www.nexusmods.com/valheim/mods/5120) using Vortex.

By hand:

1. Install BepInExPack for Valheim from [Thunderstore](https://thunderstore.io/c/valheim/p/denikson/BepInExPack_Valheim/) or [Nexus Mods](https://www.nexusmods.com/valheim/mods/3605)
2. Extract the zip into your Valheim folder, or copy `Loadstone.dll` into `BepInEx\plugins`

On a server, the server needs it for any ward to be kept loaded, and so does every player who sets wards. A ward lets in the players of the wards around it when the player who builds it has the mod, whether the server or anyone else does. A ward kept loaded when a player is near only runs for the players who have it, while one kept always loaded runs on the server for everyone.
