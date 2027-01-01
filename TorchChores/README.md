# Torch Chores

Press U while looking at a chest to make it a fuel chest. Every 10 seconds, the torches, sconces, braziers, campfires, hearths and other fires around you are topped up with their fuel - resin, wood, coal, or whatever else they burn - from the chest. Can optionally fill shield generators, ballistas and hot tubs, and allow you to refuel resin candles.

- Each fire takes its fuel from the nearest fuel chest that has some, and from the next one when that runs out
- Every kind of fire can be turned on or off on its own, so you can leave campfires or hearths out, for example
- The hover text shows how much of each fuel the fires it fills burn in a game day, like "Daily: Wood x10, Resin x3.6"
- Works on any chest you can open under the game's ward and privacy rules
- Only fires near you, which the game has loaded, are filled
- Each fire filled shows a message in the top left, like "Filled Sconce with Resin x3", and plays the sound and flare of fuel going in (either can be turned off)
- When a fire takes the last of its fuel from the fuel chests in range of it, a warning in the middle of the screen says they're out of it, like "Fuel chests are out of Resin"

<img src="images/filled-torch.jpg" alt="A torch being filled" width="500">

<img src="images/fuel-chest.jpg" alt="A fuel chest" width="500">

## Configuration

`BepInEx\config\kriona.TorchChores.cfg` is created when you first load a world with the mod, and changes take effect as soon as the file is saved. You do not need to restart Valheim or rejoin the world.

| Setting | Default | Description |
| --- | --- | --- |
| Enabled | true | `false` turns off everything the mod does - fuel chests keep their mark, so they fill fires again once it's back on |
| Fuel Chest Key | U | The key to press while looking at a chest, optionally with modifiers before it, e.g. `G` or `LeftControl + U`. `None` turns the key off while keeping fuel chests as they are. If you put it on the same key as your Forsaken Power, pressing it on a chest doesn't use the power |
| Interval | 10 | Seconds between each round of filling (1 - 600) |
| Range | 0 | How far from a fuel chest, in meters, the fires it fills can be (0 - 1000). 0 fills every fire the game has loaded around you |
| Fill Messages | true | `true` shows a message in the top left each time a fire is filled from a fuel chest |
| Fill Effects | true | `true` plays the sound and flare of fuel going into a fire at each fire filled from a fuel chest. In multiplayer, a fire another player's game runs still plays them, since the fuel goes in through their game |
| Refill Candles | false | `true` lets you refill resin candles with resin, which the game doesn't allow - from your hotbar, by holding the use key, or with the use key once it's burned out - and fuel chests fill them like any other fire. Pressing the use key on a lit candle still puts it out |
| Fill Shield Generators | false | `true` lets fuel chests fill shield generators with bone fragments, or charred bones when they have no bone fragments |
| Fill Ballistas | false | `true` lets fuel chests fill ballistas with bolts. A ballista with bolts left gets more of the same kind. An empty one gets the kind it last held, or another kind when the fuel chests have none of it |
| Fill Hot Tubs | false | `true` lets fuel chests fill hot tubs with wood |

Every kind of fire that takes fuel also gets its own line at the end of the file, `Prefab = true/false ## Name`, so `fire_pit = false` stops fuel chests filling campfires. Every kind starts as `true`. The resin candle has a line too, which only matters while Refill Candles is on.

## Multiplayer

- Fuel chests are marked on the chest itself, so every player with the mod fills fires from the ones you've made
- Fuel is taken from a chest only once its owner's game has handed it over, the same way the game does when you open a chest, so two players never take from it at once. A chest someone has open isn't used until they close it

## Installation

With a mod manager, install Torch Chores from [Thunderstore](https://thunderstore.io/c/valheim/p/Kriona/TorchChores/) using r2modman or the Thunderstore Mod Manager (which install BepInExPack for Valheim), from [Hexium](https://valheim.hexium.gg/mods/Kriona/TorchChores) using Gale, or from [Nexus Mods](https://www.nexusmods.com/valheim/mods/5083) using Vortex.

By hand:

1. Install BepInExPack for Valheim from [Thunderstore](https://thunderstore.io/c/valheim/p/denikson/BepInExPack_Valheim/), [Hexium](https://valheim.hexium.gg/mods/denikson/BepInExPack_Valheim) or [Nexus Mods](https://www.nexusmods.com/valheim/mods/3605)
2. Extract the zip into your Valheim folder, or copy `TorchChores.dll` into `BepInEx\plugins`

Client-side only - other players and the server don't need it.
