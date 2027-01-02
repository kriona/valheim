# Kriona Dev Tools

Console commands and building tweaks I made while building other mods.

Press F5 to open the console. The commands need the game's `devcommands` on.

To use the commands on a server you join, you need to be an admin and have Server Devcommands ([Thunderstore](https://thunderstore.io/c/valheim/p/JereKuusela/Server_devcommands/), [Hexium](https://valheim.hexium.gg/mods/JereKuusela/Server_devcommands), [Nexus Mods](https://www.nexusmods.com/valheim/mods/1308)) installed.

## Functionality

- `zz_dev` - turns on god mode, ghost mode, debug mode and no build cost, heals you, repairs your gear and clears the weather, fog and mist. Run it again to turn it all off
	- With Recent Logins ([Thunderstore](https://thunderstore.io/c/valheim/p/Kriona/RecentLogins/), [Hexium](https://valheim.hexium.gg/mods/Kriona/RecentLogins), [Nexus Mods](https://www.nexusmods.com/valheim/mods/5155)), if you leave a world with it on, logging back in runs `zz_dev` again. The game's `nospawn` is remembered the same way
- `zz_undo` - undoes the last piece you placed or took down, or the last ground you leveled. Run it again to go further back, up to 20
- `zz_redo` - redoes what you undid
- `zz_levelground <meters> [circle] [floor] [confirm]` - levels the ground around you (see [Leveling Ground](#leveling-ground))
- `zz_repairbuild [meters]` - repairs every damaged building piece around you, or only those within that many meters
- `zz_mist [on|off]` - turns fog and mist off or on for you, including the Mistlands'
- `zz_navmesh [once|path|edge] [meters]` - shows where creatures can walk (see [Navmesh](#navmesh))
- `heal tame`, `heal friendly` and `heal all` - the game's `heal`, for more than just you: every tamed creature, every creature that isn't your enemy, or every creature
- With `debugmode` on, Ctrl + middle-click teleports you to where you're looking, like it does on the map
	- With FarLands ([Thunderstore](https://thunderstore.io/c/valheim/p/Ivvty/FarLands/), [Hexium](https://valheim.hexium.gg/mods/Ivvty/FarLands), [Nexus Mods](https://www.nexusmods.com/valheim/mods/4606)) installed, you can teleport to the distant land it shows
- With `nocost` on:
	- The hammer, hoe, cultivator and other building tools don't wear down
	- The hammer shows every build piece in color, since you can place it without its materials
	- Crafting station upgrades can be placed anywhere, even if the location is invalid or no station is within range
	- The hammer can take down boats, as long as nobody is aboard
- With PlanBuild installed, its Blueprint Rune can select the Deep North's petrified gammeltrolls and gold veins, so you can save them in blueprints. Place them with direct build, since a planned blueprint leaves them out
- F7 in the main menu lets you fly around the scene behind it (for funsies)

## Undo and Redo

- Only what you did is undone, not pieces destroyed by monsters, other players, or lack of support
- A chest you took down comes back with what was in it
- Redoing or undoing a piece costs or returns its materials, unless `nocost` is on
- Works with PlanBuild's Blueprint Rune, for blueprints you place, things you delete and ground you shape
- The history lasts until you leave the world

## Leveling Ground

`zz_levelground 10` levels a square reaching 10 meters out from you in each direction, up to 64, to the height you're standing at. Trees, rocks, bushes and plants in it are removed, and no grass grows on it.

- `circle` levels a circle instead
- `floor` covers the ground with stone floors
- `confirm` is needed when there are building pieces in the way, including the walls and floors of the Ashlands' ruins and fortresses. It destroys them, along with what's in any chests
- The game only lets ground be raised or dug 8 meters
- `zz_undo` puts everything back, including destroyed pieces and chests

### Dev Ground

The game has its own `location` command can also level ground, as a circle of dirt in front of you:

- `location DevGround1 SAVE` - levels 8 meters out from its center
- `location DevGround2 SAVE` - levels 20 meters out from its center

Without `SAVE`, the game stops saving the world until you restart it - handy if you don't want the changes to be permanent.

The downside: it only works in a world you're hosting. On a server, it does nothing - even for an admin with Server Devcommands. Also, you can't customize the distance.

## Navmesh

`zz_navmesh` draws the navmesh, which is where the game lets humanoid creatures walk, for 12 meters around you or as many as you give, up to 32. Run it again to hide it.

- Green - can be walked to from where you stand
- Yellow - can't be walked to from where you stand
- Pink - the way across the edges of the navmesh's tiles, which are 32 meters wide. A floor the pink doesn't cross is cut off there
- Blue - ladders the Vikings of Viking Villages ([Thunderstore](https://thunderstore.io/c/valheim/p/Kriona/VikingVillages/), [Hexium](https://valheim.hexium.gg/mods/Kriona/VikingVillages), [Nexus Mods](https://www.nexusmods.com/valheim/mods/5075)) can climb

The words after it show other things:

- `once` - draws it only where you stand, rather than following you
- `path` - draws the way a creature would walk to the spot you're looking at, and says why it stops short
- `edge` - lists the floors joined along the nearest tile edge (needs Viking Villages)

While it's shown, press E on a beehive to see what's blocking its bees. Red lines are blocked and green ones are clear.

What it says in the console is also written to `BepInEx\LogOutput.log`, so you can copy it.

## Configuration

`BepInEx\config\kriona.KrionaDevTools.cfg` is created on first run, and changes take effect as soon as the file is saved. You do not need to restart Valheim or rejoin the world.

- `Enabled` - `false` disables this mod (default `true`)
- `AllowedCharacters` - the names of the characters that can use this mod, separated by commas, like `Alice, Jane` (default empty - allows everyone)
- `BuildSmokeTransparency` - how transparent the smoke that appears when you build or repair a piece is, as a percentage. `0` is the game's normal smoke and `100` hides it (default `90`)
- `CloseMapAfterTeleport` - closes the map after Ctrl + middle-click on it teleports you (default `true`)
- `ReloadPlanBuildBlueprints` - with PlanBuild installed, adds, updates and removes its blueprints as you change the files in its blueprints folder, without restarting the game (default `true`)

## Installation

With a mod manager, install Kriona Dev Tools from [Thunderstore](https://thunderstore.io/c/valheim/p/Kriona/KrionaDevTools/) using r2modman or the Thunderstore Mod Manager (which install BepInExPack for Valheim), from [Hexium](https://valheim.hexium.gg/mods/Kriona/KrionaDevTools) using Gale, or from [Nexus Mods](https://www.nexusmods.com/valheim/mods/5244) using Vortex.

By hand:

1. Install BepInExPack for Valheim from [Thunderstore](https://thunderstore.io/c/valheim/p/denikson/BepInExPack_Valheim/), [Hexium](https://valheim.hexium.gg/mods/denikson/BepInExPack_Valheim) or [Nexus Mods](https://www.nexusmods.com/valheim/mods/3605)
2. Extract the zip into your Valheim folder, or copy `KrionaDevTools.dll` into `BepInEx\plugins`

Client-side only - other players and the server don't need it.

## Extra: Publishing Mods

The scripts in [my mods' repository](https://github.com/kriona/valheim#releasing) publish a mod to GitHub, Thunderstore, Hexium and Nexus Mods with one command. They aren't part of this mod's download.

1. Raise the version in the mod's `Plugin.cs` and describe the changes in its `CHANGELOG.md`
2. Run `.\build-release.ps1 ModName` to build and package it
3. Commit, push and merge into main
4. Run `.\build-release.ps1 ModName -Publish` to release it everywhere

To update only the Nexus Mods descriptions, run `.\build-bbcode.ps1 -Publish`.

The [repository's README](https://github.com/kriona/valheim/blob/main/README.md#releasing) covers the API keys you need and the extra steps for a mod's first release.
