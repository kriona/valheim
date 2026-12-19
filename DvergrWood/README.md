# Dvergr Wood

Allows Dvergr wood pieces to be built:

- Floors (1x1, 2x2), stairs and ladder
- Beams (1 m, 2 m, 26°, 45° and 67°) and poles (1 m and 2 m)
- Walls (1x1, half, full, 26°, 45° and 67°, and 26°, 45° and 67° inverted)
- Roof crosses (26°, 45° and 67°)
- Door, gate and shutter

Each costs as much Yggdrasil wood as its wood piece costs wood and requires a black forge to place.

<img src="images/dvergr-wood.jpg" alt="Dvergr wood build pieces" width="1000">

Uninstalling the mod turns all of the Dvergr wood pieces into regular wood pieces.

## Configuration

`BepInEx\config\kriona.DvergrWood.cfg` is created on first run, and changes take effect as soon as the file is saved. You do not need to restart Valheim or rejoin the world.

- `Enabled` - `false` takes the Dvergr wood pieces off the hammer and shows the ones you've built as wood pieces (default `true`)
- `BuildableByPlayer` - `false` takes the Dvergr wood pieces off the hammer, while the ones already built stay Dvergr wood (default `true`)
	- **Note:** a mod that bundles this one can make the default `false` by adding `[BepInDependency("kriona.DvergrWood.NotBuildableByPlayer", BepInDependency.DependencyFlags.SoftDependency)]` to its plugin class, so only its own structures use Dvergr wood

## Installation

With a mod manager, install Dvergr Wood from [Thunderstore](https://thunderstore.io/c/valheim/p/Kriona/DvergrWood/) using r2modman or the Thunderstore Mod Manager (which install BepInExPack for Valheim), or from [Nexus Mods](https://www.nexusmods.com/valheim/mods/5194) using Vortex.

By hand:

1. Install BepInExPack for Valheim from [Thunderstore](https://thunderstore.io/c/valheim/p/denikson/BepInExPack_Valheim/) or [Nexus Mods](https://www.nexusmods.com/valheim/mods/3605)
2. Extract the zip into your Valheim folder, or copy `DvergrWood.dll` into `BepInEx\plugins`

Client-side only - the server doesn't need it. Other players need it to see the pieces as Dvergr wood.
