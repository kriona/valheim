# Dvergr Build Pieces

Allows Dvergr pieces to be built:

- In both dark ("Wood") and tan ("Town"):
	- Floors (1x1, 2x2)
	- Stairs and ladder
	- Tall ladder (4 m), which takes you up to the floor at its top when you use it, even from the water. Use it at the top to go back down. Stack them to climb higher in one go. Rain and water never wear it down
	- Beams (1 m, 2 m, 26°, 45° and 67°)
	- Poles (1 m and 2 m)
	- Walls (1x1, half, full, 26°, 45° and 67°, and 26°, 45° and 67° inverted)
	- Curved floors (2x2 convex and concave)
	- Curved beams (2 m on the quarter walls, 4 m on the full and half walls)
	- Curved walls (full, half and quarter)
	- Roof crosses (26°, 45° and 67°)
	- Roofs with black marble shingles - slopes, ridges, o-corners and i-corners (26°, 45° and 67°)
	- Spiral staircases (left and right)
	- Spiral staircase bases (left and right), which can also be climbed by a straight flight from the side across from the top step
	- Door, gate, hexagonal gate
	- Shutter
	- Bed
	- Chair
	- Stool
	- Table
	- Shelf
	- Barrel
	- Crate
	- Chests (regular and large)
- Banner
- Curtain
- Demisters (regular and large). Aim at a ceiling to hang one with its whole ball showing
- Large beam. For an evenly spaced deck, lay them across two others and they snap into place every meter
- Large poles
- Large wall
- Tall black marble column (8 m), built at a stonecutter. A large pole snaps to the center of its top, and 2x2x2 black marble blocks snap to its top and bottom

Each wood piece costs as much Yggdrasil wood as its wood piece costs wood and requires a black forge to place. The Dvergr Wood Gate and Dvergr Town Gate also cost 1 copper, for their metal bands, and are as strong as a darkwood gate. Roofs also cost 1 black marble.

Dvergr Wood pieces turn gray when they're worn, by rain and water or by damage.

The Dvergr props cost what they do in More Vanilla Build Prefabs. The chests start empty. The regular chests hold as much as a reinforced chest, the large ones as much as a blackmetal chest, and the crate is a small chest (3x2). You can sit on the chairs and stools, but you can't sleep in the bed. With Viking Villages, building the bed in a village brings a Dvergr to live there.

PlanBuild copies the Dvergr pieces like any other piece. Select both halves of a curved wall or beam to copy it.

## Screenshots

### "Dvergr Wood"

<img src="images/dvergr-wood.jpg" alt="Dvergr wood build pieces" width="1000">

### "Dvergr Town"

<img src="images/dvergr-town.jpg" alt="Dvergr town build pieces" width="1000">

### She's Curvy

<img src="images/she's-curvy.jpg" alt="She's curvy" width="1000">

### Furniture and Roofs

<img src="images/furniture-and-roofs.jpg" alt="She's curvy" width="1000">

### Hammer Menu

<img src="images/hammer-menu.jpg" alt="Hammer menu" width="1000">

*Flat ground made by Kriona Dev Tools ([Thunderstore](https://thunderstore.io/c/valheim/p/Kriona/KrionaDevTools/), [Hexium](https://valheim.hexium.gg/mods/Kriona/KrionaDevTools), [Nexus Mods](https://www.nexusmods.com/valheim/mods/5244)).*

Uninstalling the mod turns all of the Dvergr wood pieces into regular wood pieces, and the roofs into shingle roofs.

## More Vanilla Build Prefabs

Dvergr Build Pieces takes over the Dvergr props it shares with More Vanilla Build Prefabs ([Thunderstore](https://thunderstore.io/c/valheim/p/Searica/More_Vanilla_Build_Prefabs/), [Nexus Mods](https://www.nexusmods.com/valheim/mods/4905)) and leaves the rest to it. Its versions leave the hammer, and the ones you've already built with it become Dvergr Build Pieces'.

## No Flickering

Build pieces no longer flicker where they overlap, like a beam snapped to a pole. Where their surfaces meet, one is always drawn in front of the other.

- Works on every build piece, not just Dvergr wood, including ones other mods add
- Placing, snapping and support work as before, since the pieces themselves don't move
- Rank pieces to choose which is drawn in front, like poles in front of beams

## Configuration

`BepInEx\config\kriona.DvergrBuildPieces.cfg` is created on first run, and changes take effect as soon as the file is saved. You do not need to restart Valheim or rejoin the world.

- `Enabled` - `false` takes the Dvergr wood pieces off the hammer, shows the ones you've built as wood pieces and the game's props. Joining a server that has it on while you have it off asks whether to turn it on - **Yes** sets `Enabled = true` in your file, **Only For This Connection** turns it on until you leave the server and leaves your file as it is, and **No** goes back to the main menu. Turning it off while you're on that server takes you back to the main menu (default `true`)
- `BuildableByPlayer` - `false` takes the Dvergr wood pieces off the hammer, while the ones already built stay Dvergr wood (default `true`). An admin who turns off build costs with `nocost` can still build them
	- **Note:** a mod that bundles this one can make the default `false` by adding `[BepInDependency("kriona.DvergrBuildPieces.NotBuildableByPlayer", BepInDependency.DependencyFlags.SoftDependency)]` to its plugin class, so only its own structures use Dvergr wood
- `CurvedWoodPieces` - `true` adds the curved walls, beams and floors in regular wood too, costing wood at a workbench (default `false`). An admin who turns off build costs with `nocost` can always build them
- `StopFlicker` - `false` draws overlapping pieces as the game does (default `true`)
- `Spacing` - how far apart overlapping surfaces are kept, in millimeters, from 0.5 to 20. Raise it if pieces still flicker from far away (default `4`)
- `Ranks` - which pieces are drawn in front of others, by prefab name, each with a rank from 0 to 10, like `piece_dvergr_pole:2, wood_beam*:1`. A higher rank is drawn in front. A `*` at the end of a name covers every prefab starting with what comes before it. Pieces not listed are rank 0, and where two of the same rank overlap, which is in front differs from place to place (default empty)
	- A piece of a higher rank is drawn a little larger, by `Spacing` for each rank, so keep ranks low. At the default spacing, rank 10 adds about 4 centimeters to each side

## Installation

With a mod manager, install Dvergr Build Pieces from [Thunderstore](https://thunderstore.io/c/valheim/p/Kriona/DvergrBuildPieces/) using r2modman or the Thunderstore Mod Manager (which install BepInExPack for Valheim), from [Hexium](https://valheim.hexium.gg/mods/Kriona/DvergrBuildPieces) using Gale, or from [Nexus Mods](https://www.nexusmods.com/valheim/mods/5194) using Vortex.

By hand:

1. Install BepInExPack for Valheim from [Thunderstore](https://thunderstore.io/c/valheim/p/denikson/BepInExPack_Valheim/), [Hexium](https://valheim.hexium.gg/mods/denikson/BepInExPack_Valheim) or [Nexus Mods](https://www.nexusmods.com/valheim/mods/3605)
2. Extract the zip into your Valheim folder, or copy `DvergrBuildPieces.dll` into `BepInEx\plugins`

In multiplayer, the server and every player need the same version of the mod. A server with it turns away a player without it, or with another version, and says why. On a server without it, you can still build the pieces, but players without the mod see them as wood pieces.
