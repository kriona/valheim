# Snap Points

Gives chests, resource stacks, tables, benches, banners, armor stands, item stands and portals snap points, so they line up with each other the way walls and floors do. Any other build piece can be given snap points (or have its snap points taken away) via config.

- A snap point is added at each corner of the build piece - chests can be placed side by side in neat rows
- The top corners let you stack build pieces that can be built on, like tables and metal bar stacks, or lay a floor over a row of chests. Chests and piles can't be built on each other, so they don't offer to snap on top of one another
- Works with wood stacks, stone and coal piles, metal bar stacks and the other resource stacks, so storage walls line up
- Tables snap end to end for long banquet tables, with benches lined up beside them
- Banners snap by their wooden hanger as well as their cloth, so the cloths can hang edge to edge
- Armor stands snap 1m apart with room for the armor, as well as close together by their bodies
- Item stands line up in rows and grids on walls and floors, and snap to the corners of walls and floors
- Portals snap side by side by their frames, so a portal hub lines up in a neat row
- The large Dvergr Wood Beams from Dvergr Build Pieces or More Vanilla Build Prefabs snap side by side, either touching or 1m apart like the decks of the Dvergr harbors
- Cycle through the corners by hand with the game's snap point key (E) to pick which corner snaps
	- You can disable snap points (hold Left Shift) to let you free-place a piece.

<img src="images/chests-row.jpg" alt="Chests snapped next to each other" width="750">

<img src="images/chests-stacked.jpg" alt="Chests snapped on top of each other" width="750">

## Snapping Tricks

When placing two chests, you **cannot** snap a chest by attempting to snap to the side of the chest. This is because chests don't support other build pieces, so you can't try to support it on the side of the chest. You **must** look at the floor, which will snap to the side of the chest but will attempt to use the floor as support (and succeed).

❌No:

<img src="images/invalid-placement.jpg" alt="Chests can't snap onto to each other" width="750">

✅Yes:

<img src="images/valid-placement.jpg" alt="Chests can snap next to each other" width="750">

## Configuration

`BepInEx\config\kriona.SnapPoints.cfg` is created the first time you load a world, and changes take effect as soon as the file is saved. You do not need to restart Valheim or rejoin the world.

Build pieces only appear in Configuration Manager once a world is loaded.

The file starts with `Enabled` - `false` turns off everything the mod does, taking away the snap points it added and giving back the ones a piece set to `false` lost, while the file keeps every piece's value (default `true`).

After it, the file has one line per build piece, grouped by the tool that builds it, with the piece's name in game after `##`:

```
Enabled = true ## false turns off the mod, default true

piece_chest_wood = true ## Chest
rug_wolf = inherit ## Wolf rug
piece_chest_private = false ## Personal chest
```

- `true` - adds a snap point at each corner of the piece, keeping any snap points it has from the game
- `false` - takes away all of the piece's snap points
- `inherit` - leaves the piece's snap points as the game's default

Every chest, the resource stacks and piles, the tables, the benches, the banners, the armor stands, the item stands, the portals and the large Dvergr Wood Beam start as `true`, and everything else starts as `inherit`. This includes the Dvergr chests, crate, table, banner and beam from Dvergr Build Pieces ([Thunderstore](https://thunderstore.io/c/valheim/p/Kriona/DvergrBuildPieces/), [Hexium](https://valheim.hexium.gg/mods/Kriona/DvergrBuildPieces), [Nexus Mods](https://www.nexusmods.com/valheim/mods/5194)) and More Vanilla Build Prefabs ([Thunderstore](https://thunderstore.io/c/valheim/p/Searica/More_Vanilla_Build_Prefabs/), [Nexus Mods](https://www.nexusmods.com/valheim/mods/4905)).

Build pieces added by other mods are added to the file when a world loads. The line of a piece from Dvergr Build Pieces also decides the snap points of the pieces you've built with it.

## Installation

With a mod manager, install Snap Points from [Thunderstore](https://thunderstore.io/c/valheim/p/Kriona/SnapPoints/) using r2modman or the Thunderstore Mod Manager (which install BepInExPack for Valheim), from [Hexium](https://valheim.hexium.gg/mods/Kriona/SnapPoints) using Gale, or from [Nexus Mods](https://www.nexusmods.com/valheim/mods/4370) using Vortex.

By hand:

1. Install BepInExPack for Valheim from [Thunderstore](https://thunderstore.io/c/valheim/p/denikson/BepInExPack_Valheim/), [Hexium](https://valheim.hexium.gg/mods/denikson/BepInExPack_Valheim) or [Nexus Mods](https://www.nexusmods.com/valheim/mods/3605)
2. Extract the zip into your Valheim folder, or copy `SnapPoints.dll` into `BepInEx\plugins`

Client-side only - other players and the server don't need it.
