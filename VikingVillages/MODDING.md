# Modding Viking Villages

You can add to the villages with a [content pack](#content-packs), which is a folder of files and needs no code, or with a [plugin](#plugins).

- [Content Packs](#content-packs)
- [Plugins](#plugins)
- [Village Blueprints](#village-blueprints)
- [City Blueprints](#city-blueprints)
- [Removing Blueprints](#removing-blueprints)
- [Names](#names)
- [Lines and Talks](#lines-and-talks), with [Removing Lines](#removing-lines) and [Moments](#moments)
- [Village Events](#village-events)
- [Jobs](#jobs)
- [Professions](#professions)
- [Finding Vikings and Villages](#finding-vikings-and-villages)
- [Notifications](#notifications)
- [Multiplayer](#multiplayer)

## Content Packs

A pack is a folder called `VikingVillagesPack`, anywhere in `BepInEx\plugins`:

```
BepInEx\plugins\MyPack\VikingVillagesPack\
	Names.txt
	Lines.txt
	Blueprints\
		Remove.txt
		Meadows\Houses\My_House_A_1.blueprint
		Cities\Plains\Gate2.blueprint
```

Each part is optional. [ExampleVikingPack](../Examples/ExampleVikingPack) has names, lines and talks to copy.

Every pack installed is added as the game starts. `BepInEx\LogOutput.log` lists the packs found and anything in them that couldn't be used.

To share a pack on Thunderstore, put the `VikingVillagesPack` folder in a folder called `plugins` in your zip, and add `Kriona-VikingVillages` to the dependencies in your `manifest.json`.

## Plugins

[ExampleVikings](../Examples/ExampleVikings) is a complete mod that uses most of this. Copy its folder to start your own.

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

## City Blueprints

New cities use your buildings too. They go in `Cities\Plains` in the same `Blueprints` folder, and a building's file name says what it is:

- **Another of the usual ones** - add a number to [its name](Blueprints/README.md#how-a-city-is-built), like `Gate2` or `Bakery2`. Each new city picks one of them at random
- **A new kind of building** - give it any other name, like `Chapel`. Every new city gets one. [ExampleVikings](../Examples/ExampleVikings) has one to copy

When you build one:

- Another of the usual buildings needs the same crafting stations as the first, a door if that has one, and at least as many beds and chests
- A gate needs a Darkwood gate and a drawbridge. Gates, towers and wall pieces need the same double stone walls as the usual ones, so they join up
- Mark the ground with a layer of Wood Floor (2x2), which isn't built. [How a City Is Built](Blueprints/README.md#how-a-city-is-built) has the rest, like signs that mark chests and trees
- Keep the ground floor within 0.3 meters of the ground, or add steps, so Vikings can walk in
- New cities grow to make room for your buildings, with walls up to 83 meters from the middle in place of the usual 75. That fits a 30x30 meter building or four 20x20 ones, and usually a 40x40 one
- When a city still can't fit them all, it leaves out the largest added buildings. It always has every usual building, so one yours would have replaced is built instead
- A city already built keeps your building if your mod is taken out

To see them built, spawn a city with `vv_spawncity`.

## Removing Blueprints

Take out any building that `vv_blueprints` lists, and new villages and cities are built without it. In a pack, list them in `Blueprints\Remove.txt`, one on each line:

```
Meadows_House_A_1
Plains/Gate
```

A plugin takes them out one at a time:

```csharp
VikingApi.RemoveBlueprint("Plains/Gate");
```

- Put the folder first when there's more than one by that name
- The last blueprint of something every village or city needs stays, like the only gate. Add your own and you can take out the usual one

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

To stop new Vikings being given a name, put it under `[Remove]` in `Names.txt`, or call `VikingApi.RemoveName`:

```
[Remove]
Sigrid, Ulf
```

- Vikings who already have the name keep it
- With no names left, new Vikings go without one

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
VikingApi.AddLine(VikingMoment.ChatDay, VikingKinds.Vikings, "Have you tried the stew, {player}?");
VikingApi.AddTalk(VikingKinds.PC | VikingKinds.NPC, "Is it soup again, {name}?", "It's always soup.");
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

### Removing Lines

`[Remove]` in `Lines.txt` takes out any line in [DIALOG.md](DIALOG.md). A talk or a story goes by its first line. To take out all of the usual lines for a [moment](#moments), name it after a colon, and who stops saying them after another:

```
[Remove]
Not now, {player} - stand with us!

[Remove: ChatDay]

[Remove: Busy: NPC, Dvergr]
```

A plugin does the same:

```csharp
VikingApi.RemoveLine("Not now, {player} - stand with us!");
VikingApi.RemoveLines(VikingMoment.ChatDay, VikingKinds.Everyone);
```

- Write a line as `DIALOG.md` has it, with its placeholders
- Lines that mods and packs add for a moment stay when you take out the usual ones
- When nothing is left to say, they say nothing
- `ChatDay` and the other moments don't cover what Vikings say about the weather, quests and the like. Take those out line by line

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

## Village Events

A plugin can add an event that villages have on some days, like the [usual ones](EVENTS.md):

```csharp
VikingApi.AddEvent(new VikingEvent("mymod.gift", "Gift", GiveGift)
{
	Chance = 0.2f,
	Biomes = Heightmap.Biome.Meadows | Heightmap.Biome.BlackForest
});
```

```csharp
private static bool GiveGift(VikingVillage village)
{
	if (!village.FindOpenSpot(out Vector3 spot))
	{
		return false;
	}
	ItemDrop coins = Instantiate(ZNetScene.instance.GetPrefab("Coins"), spot + Vector3.up, Quaternion.identity).GetComponent<ItemDrop>();
	coins.SetStack(20);
	return true;
}
```

| Setting | Usually | |
|---|---|---|
| `Chance` | `0.1` | The chance a village has it on a day, up to 1 |
| `CooldownDays` | `6` | The days until the village can have it again |
| `Biomes` | `All` | The biomes of the villages that have it |
| `InVillages`, `InCities` | `true` | Whether villages and cities have it |
| `WindowStart`, `WindowEnd` | `0.25`, `0.75` | The time of day it can start in, from 0 at midnight to 1 |

- The ID starts with your mod's name and a dot. The village's cooldown is saved by it, so never change it
- Your code runs only in the game that runs the village. Use networked objects and messages for what every player should see
- Return false when it can't start yet. You're asked again every 2 seconds until the window closes
- If your code throws, the event is left out until the game restarts

Start yours in the village you're in with `vv_event mymod.gift`.

## Jobs

A plugin can add a job that Vikings do along with their [usual ones](JOBS.md). It has two parts: one finds work for a Viking, and the other does it a step at a time. In this one, Vikings with nothing to do bring wood to a shrine:

```csharp
VikingApi.AddJob(new VikingJob("mymod.offering", "make an offering", FindOffering, MakeOffering)
{
	When = VikingJobTime.WhenIdle,
	Pause = 600f
});
```

```csharp
private static bool FindOffering(VikingWorker worker)
{
	GameObject shrine = FindShrine(worker.Village);
	Container chest = worker.FindChestWith("Wood");
	if (shrine == null || chest == null || !worker.WorksAt(shrine.transform.position) || !worker.Claim(shrine))
	{
		return false;
	}
	worker.Data = (shrine, chest);
	return true;
}

private static bool MakeOffering(VikingWorker worker)
{
	(GameObject shrine, Container chest) = ((GameObject, Container))worker.Data;
	if (worker.Carried("Wood") == 0)
	{
		return worker.TakeFrom(chest, "Wood", 1) == VikingStep.Failed;
	}
	VikingStep walk = worker.WalkTo(shrine);
	if (walk == VikingStep.Done)
	{
		worker.Interact();
		worker.Use("Wood", 1);
	}
	return walk != VikingStep.Going;
}
```

| Setting | Usually | |
|---|---|---|
| `Who` | `Everyone` | Which [kinds of Vikings](#lines-and-talks) do it |
| `When` | `AfterChores` | `BeforeChores`, `AfterChores`, or `WhenIdle` for now and then when they have nothing to do |
| `Biomes` | `All` | The biomes of the villages that have it |
| `InVillages`, `InCities` | `true` | Whether villages and cities have it |
| `Profession` | none | The ID of [your profession](#professions) that does it, when it isn't for everyone |
| `Chance` | `0.25` | For `WhenIdle`, the chance an idle Viking looks for it, up to 1 |
| `Pause` | `30` | The seconds until the same Viking looks for it again |
| `Longest` | `300` | The most seconds they spend on it at a time |
| `Ended` | none | Called as the work ends, even when a fight cuts it short |

The `VikingWorker` is the Viking at work:

| Call | What it does |
|---|---|
| `Viking`, `Village` | Who they are and where they live |
| `Data` | Keeps anything you like until the work ends |
| `WorkedFor` | How many seconds they've been at it |
| `WorksAt(spot)` | Whether it's somewhere they'd work, with no enemy near and no player's ward |
| `Claim(thing)`, `Claim(name)` | Keeps other Vikings off it until the work ends |
| `WalkTo(spot, within, run)`, `WalkTo(thing)` | Walks them there |
| `FindChestWith(item)` | The nearest of the village's chests with the item, or null |
| `TakeFrom(chest, item, count)`, `PutIn(chest, item, count)` | Walks them to the chest, and takes items out or puts them in |
| `Carried(item)`, `Carry(item, count)`, `Use(item, count)` | Counts, gives them or uses up items they carry for the village |
| `Hold(item)`, `Swing()`, `Interact()` | Puts a tool in their hand for show, swings it, or has them reach out |
| `Sit()`, `SitOn(seat)`, `StandUp()` | Sits them on the floor or a seat, or gets them up |
| `Face(spot)`, `Say(line)`, `Emote(emote)` | Turns them, or has them speak or do an emote |

- The ID starts with your mod's name and a dot. The name after it shows under a Viking's own name while they're at it
- Walking, chests and seats take a while, so they return a `VikingStep`. Call them every step while it's `Going`, until it's `Done` or `Failed`
- While they look for work, they can only check and claim things
- Whatever they still carry when the work ends goes in the village's chests
- They do it by day in villages, and in their work time in cities, or their free time too for `WhenIdle`. Fights, meals and raids come first
- Your code runs only in the game that runs the Viking. Use networked objects and messages for what every player should see
- If your code throws, the job is left out until the game restarts

## Professions

A plugin can add a profession, which gives each new city more Vikings. This one adds a Priest who works in [your chapel](#city-blueprints), with a job only Priests do:

```csharp
VikingApi.AddProfession(new VikingProfession("mymod.priest", "Priest")
{
	Building = "Chapel"
});
VikingApi.AddJob(new VikingJob("mymod.pray", "pray", FindPrayer, Pray)
{
	Profession = "mymod.priest",
	When = VikingJobTime.WhenIdle
});
```

| Setting | Usually | |
|---|---|---|
| `Count` | `1` | How many each city has, up to 4 |
| `Who` | `NPC` | `NPC` for Vikings who stay home and run from danger, or `PC` for those who fight |
| `Building` | none | The city building they work in. They spend their work time there when they have nothing else to do |
| `RisesEarly` | `false` | Whether they get up at 5:00 and start work at 6:00, an hour before most |
| `Range` | `City` | How far they go for work: `City`, `CityAndFarms` or `Anywhere` |
| `Chores` | `None` | The city's chores they help with: `Repairs`, `Fires`, `Lights` and `Chests`, with `\|` between them |

- The ID starts with your mod's name and a dot. Cities are saved with it, so never change it
- Add a profession before its jobs
- Find their building in a job with `worker.Village.FindBuilding("Chapel", out Vector3 middle)`
- NPC Vikings live in a tavern and PC Vikings in the barracks. One can sleep where they work if you [mark a bed](Blueprints/README.md#how-a-city-is-built) in your building
- The taverns have only 2 beds to spare, so don't add many NPC Vikings
- When one dies, the city gets another. No one stands in for them until then
- Cities that were in the world before your mod don't get them
- Without your mod, those already in a city stay as Townsfolk with no work

[ExampleVikings](../Examples/ExampleVikings) has the whole Priest.

## Finding Vikings and Villages

| Call | What it tells you |
|---|---|
| `VikingApi.IsViking(character)` | Whether it's one of the Vikings or Dvergr of the villages |
| `VikingApi.IsNPCViking(character)` | Whether it's one who stays home and runs from danger |
| `VikingApi.IsDvergr(character)` | Whether it's one of the villages' Dvergr |
| `VikingApi.GetName(viking)` | Their name, or `""` |
| `VikingApi.Knows(viking, player)` | Whether they've met the player |
| `VikingApi.GetVillage(viking)` | The village they live in, or null |
| `VikingApi.FindVillage(point)` | The village or city a point is in, or null |
| `VikingApi.LoadedVillages()` | Every village and city loaded in this game |

A village is a `VikingVillage`, which tells you its `Name`, `Biome`, `IsCity`, `Middle` and `Radius`, and has `Vikings()`, `Fire()`, `Contains(point)`, `FindOpenSpot(out spot)` and, for a city's buildings, `FindBuilding(name, out middle)`:

```csharp
VikingVillage village = VikingApi.FindVillage(Player.m_localPlayer.transform.position);
if (village != null)
{
	Logger.LogInfo(village.Name + " has " + village.Vikings().Count + " Vikings");
}
```

- You can keep a `VikingVillage`. It's up to date each time you ask it, and `IsLoaded` is false while no one is near enough to have it loaded
- `Position` never changes, so save anything about a village by that. Its name can change
- Only change a village in the game that runs it, where `RunsHere` is true

## Notifications

```csharp
VikingApi.MetPlayer += (Character viking, Player player) => Logger.LogInfo(VikingApi.GetName(viking) + " met " + player.GetPlayerName());
```

| Event | When |
|---|---|
| `MetPlayer(viking, player)` | A Viking meets a player for the first time |
| `Died(viking, village)` | A Viking is dying. It isn't raised for one who falls on a quest |
| `ReturnedFromQuest(viking, village)` | A Viking comes home alive from a quest |

- Only the game that runs the Viking gets these, which can be any player's or the server. Your mod has to be in all of them to hear of every one
- `village` is null for a Viking with no village, or when it isn't loaded

## Multiplayer

- **Events, jobs and professions** - the server and every player need the same ones, or they can't join. They're told which are missing
- **Names, lines and talks** - each Viking uses those of the player nearby whose game runs them, and everyone sees the result. Players without your mod can still join
- **City blueprints** - the server and every player need the same ones, or they can't join. They're told which differ
- **Village blueprints** - only the game that builds a village uses them, which is the first to come near it, so give every player and the server the same ones. Everyone sees the village, whoever has them. A blueprint with pieces from another mod needs that mod on the server and in every player's game
