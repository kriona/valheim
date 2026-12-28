# Modding Viking Villages

You can add to the villages with a [content pack](#content-packs), which is a folder of files and needs no code, or with a [plugin](#plugins).

- [Content Packs](#content-packs)
- [Plugins](#plugins)
- [Village Blueprints](#village-blueprints)
- [Multiplayer](#multiplayer)

## Content Packs

A pack is a folder called `VikingVillagesPack`, anywhere in `BepInEx\plugins`:

```
BepInEx\plugins\MyPack\VikingVillagesPack\
	Blueprints\
		Meadows\Houses\My_House_A_1.blueprint
```

Every pack installed is added as the game starts. `BepInEx\LogOutput.log` lists the packs found and anything in them that couldn't be used.

To share a pack on Thunderstore, put the `VikingVillagesPack` folder in a folder called `plugins` in your zip, and add `Kriona-VikingVillages` to the dependencies in your `manifest.json`.

## Plugins

1. Reference `VikingVillages.dll` in your project. `VikingVillages.xml` beside it shows the docs in your editor
2. Add the dependency to your plugin, so Viking Villages loads first:

```csharp
[BepInPlugin("mymod", "My Mod", "1.0.0")]
[BepInDependency("kriona.VikingVillages", "1.0.0")]
public class Plugin : BaseUnityPlugin
```

3. Call `VikingApi` from your plugin's `Awake`

Everything in `VikingApi` stays as it is in later versions, so your mod keeps working without a rebuild. Anything else in the mod can change.

To work without Viking Villages too, use `BepInDependency.DependencyFlags.SoftDependency`. Keep every use of `VikingApi` in a separate class, and only call that class when `Chainloader.PluginInfos` has `kriona.VikingVillages`.

## Village Blueprints

New villages pick your buildings at random along with the usual ones. Villages already in the world stay as they are.

Build them in game and save them with [PlanBuild](https://www.nexusmods.com/valheim/mods/1125) or Infinity Hammer. In a pack, they go in its `Blueprints` folder. A plugin adds a folder of them:

```csharp
VikingApi.AddBlueprints(Path.Combine(Path.GetDirectoryName(Info.Location), "Blueprints"));
```

Each goes in a folder for its biome, and in that, a folder for what it is:

| Biome | Folders |
|---|---|
| `Meadows` | `Houses`, `Workbench` |
| `Black Forest`, `Swamp`, `Mountains`, `Plains` | `Houses`, `Cookhouse`, `Workbench`, `Forge` |

- The file name ends with a tier and a number, like `My_House_A_1`. Villages of up to 3 houses use tier A, 4 adds tier B, and 5 or more adds tier C
- It needs a door, or the Vikings couldn't get in
- A house is home to one Viking for each bed
- `Cookhouse`, `Workbench` and `Forge` buildings need their crafting station, since a village gets no other
- Build with the game's own pieces, on floors, and furnish it - nothing is added to it
- Every village of the biome builds one of each station building, so yours shares that place with the usual ones

[Making a Design](Blueprints/README.md#making-a-design) has the finer points, like houses on stilts.

Check your buildings with `vv_blueprints`, which says what's wrong with each. To see them built, spawn a village with `vv_spawnvillage`.

## Multiplayer

- **Blueprints** - only the game that builds a village uses them, which is the first to come near it, so give every player and the server the same ones. Everyone sees the village, whoever has them. A blueprint with pieces from another mod needs that mod on the server and in every player's game
