# Dvergr Wood

Allows Dvergr wood pieces to be built:

- Floors (1x1, 2x2), stairs and ladder
- Beams (1 m, 2 m, 26°, 45° and 67°) and poles (1 m and 2 m)
- Walls (1x1, half, full, 26°, 45° and 67°, and 26°, 45° and 67° inverted)
- Roof crosses (26°, 45° and 67°)
- Door, gate and shutter
- **New:** curved walls (full, half and quarter), curved floors (2x2 convex and concave) and spiral staircases (left and right)

Each costs as much Yggdrasil wood as its wood piece costs wood and requires a black forge to place. The spiral staircases are the game's Dvergr spiral staircases in the darker wood of the Dvergr towns' stairs, and cost the same.

<img src="images/dvergr-wood.jpg" alt="Dvergr wood build pieces" width="1000">

<img src="images/she's-curvy.jpg" alt="She's curvy" width="1000">

With [Jotunn](https://thunderstore.io/c/valheim/p/ValheimModding/Jotunn/) installed, the build menu gets a Dvergr tag holding every Dvergr piece on the hammer while you can build the Dvergr wood pieces. That includes the game's own, like the Dvergr wood pole (large), and those other mods add.

The Dvergr Stair Corner Wood Left from More Vanilla Build Prefabs ([Thunderstore](https://thunderstore.io/c/valheim/p/Searica/More_Vanilla_Build_Prefabs/), [Nexus Mods](https://www.nexusmods.com/valheim/mods/4905)) snaps like the Dvergr Spiral Staircase Left, which it's built like.

Uninstalling the mod turns all of the Dvergr wood pieces into regular wood pieces.

## No Flickering

Build pieces no longer flicker where they overlap, like a beam snapped to a pole. Where their surfaces meet, one is always drawn in front of the other.

- Works on every build piece, not just Dvergr wood, including ones other mods add
- Placing, snapping and support work as before, since the pieces themselves don't move
- Rank pieces to choose which is drawn in front, like poles in front of beams

## Configuration

`BepInEx\config\kriona.DvergrWood.cfg` is created on first run, and changes take effect as soon as the file is saved. You do not need to restart Valheim or rejoin the world.

- `Enabled` - `false` takes the Dvergr wood pieces off the hammer, shows the ones you've built as wood pieces (default `true`)
- `BuildableByPlayer` - `false` takes the Dvergr wood pieces off the hammer, while the ones already built stay Dvergr wood (default `true`). An admin who turns off build costs with `nocost` can still build them
	- **Note:** a mod that bundles this one can make the default `false` by adding `[BepInDependency("kriona.DvergrWood.NotBuildableByPlayer", BepInDependency.DependencyFlags.SoftDependency)]` to its plugin class, so only its own structures use Dvergr wood
- `CurvedWoodPieces` - `true` adds the curved walls and floors in regular wood too, costing wood at a workbench (default `false`). An admin who turns off build costs with `nocost` can always build them
- `StopFlicker` - `false` draws overlapping pieces as the game does (default `true`)
- `Spacing` - how far apart overlapping surfaces are kept, in millimeters, from 0.5 to 20. Raise it if pieces still flicker from far away (default `4`)
- `Ranks` - which pieces are drawn in front of others, by prefab name, each with a rank from 0 to 10, like `piece_dvergr_pole:2, wood_beam*:1`. A higher rank is drawn in front. A `*` at the end of a name covers every prefab starting with what comes before it. Pieces not listed are rank 0, and where two of the same rank overlap, which is in front differs from place to place (default empty)
	- A piece of a higher rank is drawn a little larger, by `Spacing` for each rank, so keep ranks low. At the default spacing, rank 10 adds about 4 centimeters to each side

## Installation

With a mod manager, install Dvergr Wood from [Thunderstore](https://thunderstore.io/c/valheim/p/Kriona/DvergrWood/) using r2modman or the Thunderstore Mod Manager (which install BepInExPack for Valheim), or from [Nexus Mods](https://www.nexusmods.com/valheim/mods/5194) using Vortex.

By hand:

1. Install BepInExPack for Valheim from [Thunderstore](https://thunderstore.io/c/valheim/p/denikson/BepInExPack_Valheim/) or [Nexus Mods](https://www.nexusmods.com/valheim/mods/3605)
2. Extract the zip into your Valheim folder, or copy `DvergrWood.dll` into `BepInEx\plugins`

Client-side only - the server doesn't need it. Other players need it to see the pieces as Dvergr wood.
