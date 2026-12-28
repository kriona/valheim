# Modding Viking Villages

You can add to the villages with a [content pack](#content-packs), which is a folder of files and needs no code, or with a [plugin](#plugins).

- [Content Packs](#content-packs)
- [Plugins](#plugins)
- [Village Blueprints](#village-blueprints)
- [Names](#names)
- [Lines and Talks](#lines-and-talks), with [Moments](#moments)
- [Multiplayer](#multiplayer)

## Content Packs

A pack is a folder called `VikingVillagesPack`, anywhere in `BepInEx\plugins`:

```
BepInEx\plugins\MyPack\VikingVillagesPack\
	Names.txt
	Lines.txt
	Blueprints\
		Meadows\Houses\My_House_A_1.blueprint
```

Each part is optional.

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

## Names

New Vikings pick your names at random along with the [usual ones](NAMES.md). In a pack, they go in `Names.txt`:

```
[Female]
Alice, Jane

[Male]
Oswin, Edric
```

A plugin adds them one at a time:

```csharp
VikingApi.AddFemaleName("Alice");
VikingApi.AddMaleName("Oswin");
```

- A name is one word of up to 24 characters. Vikings add their own bynames
- A creature's, a god's or a place's name is never picked, since the Vikings turn those down

## Lines and Talks

Vikings pick your lines and talks at random along with the [usual ones](DIALOG.md). A line is for one [moment](#moments), and a talk is a few lines two Vikings say in turn.

In a pack, they go in `Lines.txt`. Each heading is a moment, or `Talk`, with who says it after a colon. Without that, it's every Viking who isn't a Dvergr. Talks have a blank line between them, and a line starting with `#` is a comment:

```
[ChatDay]
Have you tried the stew, {player}?

[Spotted: PC]
{enemy}! Leave it to me!

[Talk: Everyone]
Is it soup again, {name}?
It's always soup.

Cold morning.
Then stand closer to the fire, {name}.
```

A plugin adds them one at a time:

```csharp
VikingApi.AddLine(VikingMoment.ChatDay, VikingSpeakers.Vikings, "Have you tried the stew, {player}?");
VikingApi.AddTalk(VikingSpeakers.PC | VikingSpeakers.NPC, "Is it soup again, {name}?", "It's always soup.");
```

| Who | |
|---|---|
| `PC` | Vikings who fight and go on quests |
| `NPC` | Vikings who stay home and run from danger |
| `Vikings` | Both of those |
| `Dvergr` | Dvergr who live in the villages and cities |
| `Everyone` | All of them |

- A line can have up to 200 characters, and a talk 2 to 4 lines
- Both Vikings in a talk have to be ones it's for
- In a talk, `{name}` is the one being spoken to, and `{village}` is their village. Dvergr never have a talk with `{village}` in it
- A line with `{village}` is only said in a village with a name

### Moments

| Moment | When | Placeholders |
|---|---|---|
| `FirstMeeting` | They greet a player they've never met. Their own name follows the line | `{village}` |
| `GreetDay`, `GreetNight` | They greet a player they know | `{player}`, `{village}` |
| `ChatDay`, `ChatNight` | A player they know talks to them | `{player}`, `{village}` |
| `Busy` | A player talks to them in a fight | |
| `Swimming` | A player talks to them as they swim | |
| `Sleepy` | A player talks to them in bed | |
| `Named` | A player names them | `{name}` |
| `Goodnight` | They leave the fire for bed | `{village}` |
| `Mourn` | They mourn one of their village. Dvergr don't | `{fallen}` |
| `Spotted` | They spot an enemy | `{enemy}` |
| `Help` | They're badly hurt | |
| `Alarm` | They wake the village to an enemy. Only PC Vikings and Dvergr | `{enemy}`, `{village}` |
| `Raid` | They call the village to arms. Only PC Vikings and Dvergr | `{village}` |
| `Flee` | They run from danger or a raid. Only NPC Vikings and Dvergr | |
| `Cornered` | They're caught and fight back. Only NPC Vikings and Dvergr | |

## Multiplayer

- **Names, lines and talks** - each Viking uses those of the player nearby whose game runs them, and everyone sees the result. Players without your mod can still join
- **Blueprints** - only the game that builds a village uses them, which is the first to come near it, so give every player and the server the same ones. Everyone sees the village, whoever has them. A blueprint with pieces from another mod needs that mod on the server and in every player's game
