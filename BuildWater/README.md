# Build Water

Allows admins to build water for pools, ponds and moats that players can swim in:

- Each piece is 1 m deep and can stack on top of itself.
- Water stays only where walls, floors or the ground close it in on every side and underneath.
- Water you've placed doesn't drain while you hold your hammer with `nocost` on, so you can fill a whole pool before it does.
- Only a player with build costs turned off (through `nocost`) can build or remove water.
- PlanBuild copies it like any other piece.
- The curved pieces are made to fit the curved walls from Dvergr Build Pieces ([Thunderstore](https://thunderstore.io/c/valheim/p/Kriona/DvergrBuildPieces/), [Hexium](https://valheim.hexium.gg/mods/Kriona/DvergrBuildPieces), [Nexus Mods](https://www.nexusmods.com/valheim/mods/5194)) - in case you were wondering why there was curved water.

<img src="images/swimming-pool.jpg" alt="Let's go swimming!" width="1000">

*Flat ground made by Kriona Dev Tools ([Thunderstore](https://thunderstore.io/c/valheim/p/Kriona/KrionaDevTools/), [Hexium](https://valheim.hexium.gg/mods/Kriona/KrionaDevTools), [Nexus Mods](https://www.nexusmods.com/valheim/mods/5244)).*

## Configuration

`BepInEx\config\kriona.BuildWater.cfg` is created on first run, and changes take effect as soon as the file is saved. You do not need to restart Valheim or rejoin the world.

- `Enabled` - `false` takes the water pieces off the hammer and hides the water already built until it's turned back on. Joining a server that has it on while you have it off asks whether to turn it on - **Yes** sets `Enabled = true` in your file, **Only For This Connection** turns it on until you leave the server and leaves your file as it is, and **No** goes back to the main menu. Turning it off while you're on that server takes you back to the main menu (default `true`)

## Installation

With a mod manager, install Build Water from [Thunderstore](https://thunderstore.io/c/valheim/p/Kriona/BuildWater/) using r2modman or the Thunderstore Mod Manager (which install BepInExPack for Valheim), or from [Hexium](https://valheim.hexium.gg/mods/Kriona/BuildWater) using Gale.

By hand:

1. Install BepInExPack for Valheim from [Thunderstore](https://thunderstore.io/c/valheim/p/denikson/BepInExPack_Valheim/), [Hexium](https://valheim.hexium.gg/mods/denikson/BepInExPack_Valheim) or [Nexus Mods](https://www.nexusmods.com/valheim/mods/3605)
2. Extract the zip into your Valheim folder, or copy `BuildWater.dll` into `BepInEx\plugins`

In multiplayer, the server and every player need the same version of the mod. A server with it turns away a player without it, or with another version, and says why. On a server without it, the water pieces aren't on the hammer, since the server would delete the water.
