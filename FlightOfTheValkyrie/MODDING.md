# Modding Flight of the Valkyrie

Your mod can add colors, lines, names and whole new kinds of valkyrie, and be told what valkyries do.

- [Setup](#setup)
- [Colors](#colors)
- [Lines and Names](#lines-and-names)
- [Kinds of Valkyrie](#kinds-of-valkyrie) and [her attacks](#her-attacks)
- [Events](#events)
- [Finding and Flying Valkyries](#finding-and-flying-valkyries)
- [Multiplayer](#multiplayer)

## Setup

[ExampleValkyries](../Examples/ExampleValkyries) is a complete mod that uses most of this. Copy its folder to start your own.

1. Reference `FlightOfTheValkyrie.dll` in your project. `FlightOfTheValkyrie.xml` beside it shows the docs in your editor
2. Add the dependency to your plugin, so Flight of the Valkyrie loads first:

```csharp
[BepInPlugin("mymod", "My Mod", "1.0.0")]
[BepInDependency("kriona.FlightOfTheValkyrie", "1.0.0")]
public class Plugin : BaseUnityPlugin
```

3. Call `ValkyrieApi` from your plugin's `Awake`

Everything in `ValkyrieApi` and `Link` stays as it is in later versions, so your mod keeps working without a rebuild. Anything else in the mod can change.

To work without Flight of the Valkyrie too, use `BepInDependency.DependencyFlags.SoftDependency`. Keep every use of `ValkyrieApi` in a separate class, and only call that class when `Chainloader.PluginInfos` has `kriona.FlightOfTheValkyrie`.

## Colors

```csharp
ValkyrieApi.AddColor("mymod.teal", "teal", new Color32(0, 150, 140, 255));
```

Valkyries pick your color at random, as often as each of the others. `fv_spawnvalkyrie teal` spawns one.

The ID is saved with each valkyrie, so never change it. A player without your mod sees the valkyrie in one of the usual colors.

## Lines and Names

```csharp
ValkyrieApi.AddLines(ValkyrieLine.Wave, "Clear skies.", "Well flown.");
ValkyrieApi.AddLines(ValkyrieLine.WildIntroduction, "They call me {0}.");
ValkyrieApi.AddNames("Alice");
```

Yours are picked at random along with the usual ones. She says little, so keep a line to five words.

| `ValkyrieLine` | When she says it |
|---|---|
| `WildIntroduction` | Telling a player her name before she's befriended. Needs `{0}` where her name goes |
| `BefriendedIntroduction` | Telling a player her name once she's befriended. Needs `{0}` where her name goes |
| `WildAnswer` | Talked to again before she's befriended |
| `BefriendedAnswer` | Talked to again once she's befriended |
| `TravelerAnswer` | Talked to while she belongs to a Viking Villages traveler. The player can't ride her, so don't offer to fly |
| `HungryAnswer` | Talked to while she's befriended and hungry |
| `Catch` | Catching her rider as they fall |
| `NotHere` | Refusing to spin where it would hit buildings |
| `Wave` | A player waves to her |
| `ComeHere` | A player calls her over |
| `Point` | A player points out an enemy |

## Kinds of Valkyrie

```csharp
ValkyrieApi.AddKind("MyMod_StormValkyrie", (GameObject prefab) =>
{
	Humanoid body = prefab.GetComponent<Humanoid>();
	body.m_name = "Storm Valkyrie";
	body.m_health *= 1.5f;
	prefab.transform.localScale *= 1.2f;
});
```

You get a copy of the valkyrie's prefab to change. She's still befriended, ridden, fed and flown like any other. `spawn MyMod_StormValkyrie` spawns one.

- Your change runs once, as the first world loads. `ZNetScene.instance` has the game's prefabs by then
- The prefab name is saved in the world, so never change it
- Materials, meshes and attack items are shared with the usual valkyrie. Copy one before changing it, or you change every valkyrie
- Register any networked prefab you add, such as an attack or projectile, in `ZNetScene` in every world
- Nothing spawns your kind in the world by itself. Add your own spawns, such as through `SpawnSystem`
- **Taking your mod out of a world destroys its valkyries of your kind**, with what's in their inventories

### Her Attacks

Her attacks are the items in `Humanoid.m_defaultItems`. She and her rider find them by the name in `m_itemData.m_shared.m_name`, so keep that name on a copy that takes the place of one.

| Name | Attack |
|---|---|
| `ValkyrieClaws` | Her claws on the ground |
| `ValkyrieAirClaws` | Her claws in the air |
| `ValkyrieSpin` | Her spin |
| `ValkyrieSwoop` | Her swoop |
| `ValkyrieFeatherVolley` | Her volley of feathers |
| `ValkyrieScreech` | Her screech |
| `ValkyrieGrab` | Snatching an enemy up |
| `ValkyrieBanish` | Her banish |

An attack with another name is only used when she fights on her own, by the game's rules for creatures. Her rider can't use it.

## Events

```csharp
ValkyrieApi.Mounted += (Character valkyrie, Player player) => player.Message(MessageHud.MessageType.TopLeft, "Fly well");
```

Each event reaches only some players' games, so check who gets it before changing the world in one.

| Event | When | Who gets it |
|---|---|---|
| `Befriended(valkyrie, player)` | She's befriended. `player` is the nearest within 30 meters, or null | The game that runs her |
| `Mounted(valkyrie, player)` | A player gets on her | That player |
| `Dismounted(valkyrie, player)` | A player gets off her, but not when she dies under them | That player |
| `CaughtRider(valkyrie, player)` | She catches a player who got off in the air, right after `Dismounted` | That player |
| `TookOff(valkyrie)` | She takes off | Every player near her |
| `Landed(valkyrie)` | She lands | Every player near her |
| `Grabbed(valkyrie, enemy)` | She snatches an enemy up, which can be a player | The game that runs her |
| `Dropped(valkyrie, enemy)` | She lets it go. `enemy` is null when it's gone by then | The game that runs her |

The game that runs her is the one where `Character.IsOwner()` is true. That's her rider's while she's ridden.

## Finding and Flying Valkyries

`ValkyrieApi.IsValkyrie(character)` finds a valkyrie of any kind. `ValkyrieApi.PrefabName` is the usual one's prefab.

`Link` tells you about her, flies her and feeds her:

- `Link.Name(valkyrie)` - her name, whether or not the player knows it
- `Link.IsFlying(valkyrie)` - whether she's in the air
- `Link.Pilot(valkyrie, destination, land)` - flies her to a spot, and lands her there with `land`
- `Link.FlyAt(valkyrie, velocity)` - flies her at a speed in a direction
- `Link.FindOpenGround(near, out spot)` - finds a spot nearby she can land on
- `Link.SetPerch(valkyrie, spot, facing)` - gives her a home perch. She flies back to it with nothing to fight, guards the 160 meters around it and rests on it when she's badly hurt. Players can't ride her
- `Link.PickColor(valkyrie, taken)` - gives her one of the mod's 8 colors at random, leaving out those in `taken`
- `Link.Color(valkyrie)` - her color's number, for `taken`
- `Link.NeedsFood(valkyrie)` - whether she's befriended, hurt, hungry and out of food, so she isn't healing
- `Link.GiveFood(valkyrie, prefabName)` - puts one of a food in her inventory, and says whether she could take it

Call `SetPerch` and `PickColor` in the game that runs her. Call `Pilot` or `FlyAt` every update, in the game that runs her, while no one rides her. She goes back to flying herself once you stop.

## Multiplayer

- **Kinds** - the server and every player need the same ones. A player missing one, or with one the server doesn't have, is turned away and told which
- **Colors** - only players with your mod see them
- **Lines and names** - every player sees them, whoever has your mod
