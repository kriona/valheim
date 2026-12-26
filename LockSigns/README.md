# Lock Signs

Press K while looking at a sign to lock it, so pressing the use key (E) on it no longer opens its text for editing. Handy if you hang signs near chests and want to open the chest, not the sign.

- Locks are yours - other players can still edit a sign you've locked, and don't see the lock
- Locks are saved with your character, for each world separately
- Works on any sign you can edit under the game's ward rules

<img src="icon.png" alt="A locked sign" width="256">

## Configuration

`BepInEx\config\kriona.LockSigns.cfg` is created on first run, and changes take effect as soon as the file is saved. You do not need to restart Valheim or rejoin the world.

- `Enabled` - `false` disables this mod. Lock settings are kept until the mod is re-enabled (default `true`)
- `LockKey` - the key to press while looking at a sign, optionally with modifiers, e.g. `L` or `LeftControl + K` - `None` turns the key off while keeping locked signs locked (default `K`)

## Installation

With a mod manager, install Lock Signs from [Thunderstore](https://thunderstore.io/c/valheim/p/Kriona/LockSigns/) using r2modman or the Thunderstore Mod Manager (which install BepInExPack for Valheim), from [Hexium](https://valheim.hexium.gg/mods/Kriona/LockSigns) using Gale, or from [Nexus Mods](https://www.nexusmods.com/valheim/mods/5074) using Vortex.

By hand:

1. Install BepInExPack for Valheim from [Thunderstore](https://thunderstore.io/c/valheim/p/denikson/BepInExPack_Valheim/), [Hexium](https://valheim.hexium.gg/mods/denikson/BepInExPack_Valheim) or [Nexus Mods](https://www.nexusmods.com/valheim/mods/3605)
2. Extract the zip into your Valheim folder, or copy `LockSigns.dll` into `BepInEx\plugins`

Client-side only - other players and the server don't need it.
