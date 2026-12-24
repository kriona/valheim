# Who's Online

Lists the other players on the server when you join in a popup and in chat.

- Shown once per connection, the first time you spawn - not on respawns after death
- Only runs on servers hosted by someone else

## Screenshots

### When another player is online

<img src="images/kriona.jpg" alt="When another player is online" width="750">

### When no one else is online

<img src="images/Alone.jpg" alt="When no one else is online" width="750">

## Configuration

`BepInEx\config\kriona.WhosOnline.cfg` is created on first run, and is read again as soon as it's saved.

- `Enabled` - `false` disables this mod (default `true`)
- `PopupSeconds` - how long the popup stays on screen, in seconds, from 1 to 120 (default `10`)
- `ChatSeconds` - how long the chat window stays open with the list, in seconds, from 1 to 120, unless a newer message or opening the chat changes it (default `10`)

## Installation

With a mod manager, install Who's Online from [Thunderstore](https://thunderstore.io/c/valheim/p/Kriona/WhosOnline/) using r2modman or the Thunderstore Mod Manager (which install BepInExPack for Valheim), from [Hexium](https://valheim.hexium.gg/mods/Kriona/WhosOnline) using Gale, or from [Nexus Mods](https://www.nexusmods.com/valheim/mods/4347) using Vortex.

By hand:

1. Install BepInExPack for Valheim from [Thunderstore](https://thunderstore.io/c/valheim/p/denikson/BepInExPack_Valheim/), [Hexium](https://valheim.hexium.gg/mods/denikson/BepInExPack_Valheim) or [Nexus Mods](https://www.nexusmods.com/valheim/mods/3605)
2. Extract the zip into your Valheim folder, or copy `WhosOnline.dll` into `BepInEx\plugins`

Client-side only - other players and the server don't need it.
