# Too Low

Shows a brief "Too low" message when your pickaxe hits ground that is already at the game's 8m digging limit so you know to stop swinging.

- The message fades out quickly and clears as soon as you swing again
- Stays silent when the dig is blocked by a ward or a no-build area

<img src="images/TooLow.jpg" alt="The Too Low message being shown when digging too deep" width="750">

## Configuration

`BepInEx\config\kriona.TooLow.cfg` is created on first run, and is read again as soon as it's saved.

- `Enabled` - `false` disables this mod (default `true`)

## Installation

With a mod manager, install Too Low from [Thunderstore](https://thunderstore.io/c/valheim/p/Kriona/TooLow/) using r2modman or the Thunderstore Mod Manager (which install BepInExPack for Valheim), from [Hexium](https://valheim.hexium.gg/mods/Kriona/TooLow) using Gale, or from [Nexus Mods](https://www.nexusmods.com/valheim/mods/4345) using Vortex.

By hand:

1. Install BepInExPack for Valheim from [Thunderstore](https://thunderstore.io/c/valheim/p/denikson/BepInExPack_Valheim/), [Hexium](https://valheim.hexium.gg/mods/denikson/BepInExPack_Valheim) or [Nexus Mods](https://www.nexusmods.com/valheim/mods/3605)
2. Extract the zip into your Valheim folder, or copy `TooLow.dll` into `BepInEx\plugins`

Client-side only - other players and the server don't need it.
