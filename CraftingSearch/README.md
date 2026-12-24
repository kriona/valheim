# Crafting Search

Adds a search box above the list of items you can craft so you can find a recipe without scrolling through the whole list.

- Type part of an item's name to list only the recipes that match - case and spaces don't matter, so `ironsw` finds the Iron Sword
- Recipes also match by their materials, like the build menu's search, so `bronze` lists everything made with bronze as well as the bronze items (this can be turned off)
- Press F with the inventory open to focus the filter box

<img src="images/search.jpg" alt="Where my swords at" width="397">

## Configuration

`BepInEx\config\kriona.CraftingSearch.cfg` is created on first run, and changes take effect as soon as the file is saved. You do not need to restart Valheim or rejoin the world.

- `Enabled` - `false` disables this mod (default `true`)
- `SearchKey` - the key to press with the inventory open to start typing in the search box, optionally with modifiers, e.g. `F` or `LeftControl + F`, and `None` turns the key off while keeping the box (default `F`)
- `SearchMaterials` - also lists the recipes that use a material whose name holds the search text (default `true`)
- `KeepSearch` - keeps the search in the box when the inventory closes, rather than emptying it (default `false`)

## Installation

With a mod manager, install Crafting Search from [Thunderstore](https://thunderstore.io/c/valheim/p/Kriona/CraftingSearch/) using r2modman or the Thunderstore Mod Manager (which install BepInExPack for Valheim), from [Hexium](https://valheim.hexium.gg/mods/Kriona/CraftingSearch) using Gale, or from [Nexus Mods](https://www.nexusmods.com/valheim/mods/5156) using Vortex.

By hand:

1. Install BepInExPack for Valheim from [Thunderstore](https://thunderstore.io/c/valheim/p/denikson/BepInExPack_Valheim/), [Hexium](https://valheim.hexium.gg/mods/denikson/BepInExPack_Valheim) or [Nexus Mods](https://www.nexusmods.com/valheim/mods/3605)
2. Extract the zip into your Valheim folder, or copy `CraftingSearch.dll` into `BepInEx\plugins`

Client-side only - other players and the server don't need it.
