# Creature Marker

Puts a colored arrow above nearby creatures, traders, fish, birds, leviathans, other players, monster spawners, things to pick, items on the ground, treasure chests, portals, tombstones, dungeon entrances and map pings. Creatures that are off-screen get an arrow pinned to the edge of the screen, pointing toward them, and only creatures higher up than you get one in the top half of the screen.

Note: this mod can help a lot if you have anxiety while playing the game, as monsters will no longer be able to sneak up on you.

- Separate colors for passive creatures, hostile creatures, creatures that are targeting you, bosses, fish, traders, leviathans and your tamed pets
- A red ! after the name of a creature that leaves you alone until provoked, or beside its arrow when it has no label, like the Dvergr, once it's been provoked - including other mods' friendly creatures that the game provokes the same way, like Viking Villages' PC Vikings. The Dvergr and Viking Villages' Vikings get one too while they're friendly but alerted. It's left out while the game shows its own ! above the creature
- Marks traders like Haldor, Hildir and the Bog Witch, and their pets like Halstein, including through portals with [PortalPreview](#portalpreview)
- Marks leviathans and lava leviathans, so they're easy to find when you want their chitin or flametal ore
- Marks other players who are sharing their position on the map, unless they're sneaking
- Marks the spawners that keep bringing out monsters, like greydwarf nests, body piles and bone piles, along with the hostile creatures, so you can find them and destroy them
- Farther off, creatures of the same kind whose markers sit close together on screen share one marker, like "Viking (x5)", so a crowd doesn't fill the screen
- Can mark every item lying on the ground, so dropped loot is easy to spot, with items of the same kind lying together farther off sharing one marker, like "Wood (x5)"
- Can mark every portal, labeled with its tag or the sign on it, so you can find your way back to the one you came through
- Marks tombstones, labeled with whose they are, so you can find your way back to your things after dying
- Marks dungeon entrances, like burial chambers, troll caves, sunken crypts, frost caves and infested mines, labeled with the dungeon's name, and the way out while you're inside - and can leave out the ones with a campfire by the entrance, so building one at each dungeon you've cleared takes its marker away
- Inside a dungeon, marks only what's in that dungeon, so the monsters, exits and treasure of a dungeon next to it don't show through the walls
- Can mark everything you can pick, like berry bushes, flint, mushrooms, thistle and crops, while there's something to pick, with a switch for each kind
- Can mark treasure chests that haven't been looted, including buried ones
- Marks map pings in the game's ping color, and shouts like a player's "I have arrived!" when they join in yellow, while the game shows them, however far away they are. When one is off-screen, the game's text moves behind its arrow at the screen edge
- Optional name, level and distance label on each marker, leaving out the name and level while the game shows its own above the creature, and the name while the creature's speech bubble names it, like a trader's or a talking Viking Villages Viking's
- Overlapping markers are drawn nearest on top, with a talking creature's over the rest, and under the game's own names, health bars and alert icons, your health, food, forsaken power and status effects, and the hammer's build menu
- A matching colored dot on the minimap and the large map for each marked creature
- Choose which creatures are marked - passive ones, hostile ones, or creature by creature, with separate switches for fish, birds and leviathans and a lowest level for creatures and fish
- Includes creatures added by other mods

## Screenshots

### An arrow appearing above a Deathsquito

<img src="images/Deathsquito.jpg" alt="An arrow appearing above a Deathsquito" width="1000">

### Showing names, distances, fish, and birds

<img src="images/AllSettings.jpg" alt="Showing names and distances" width="1000">

### Items on the ground

<img src="images/objects.jpg" alt="Items on the ground" width="1000">

### Portal Preview

<img src="images/portal-preview.jpg" alt="Portal Preview by Ivvty" width="750">

Support for Portal Preview ([Nexus](https://www.nexusmods.com/valheim/mods/3977), [Thunderstore](https://thunderstore.io/c/valheim/p/Ivvty/PortalPreview/), [Hexium](https://valheim.hexium.gg/mods/Ivvty/PortalPreview)) by Ivvty

## Configuration

### My Setup

These are the settings I have changed from the defaults when I play:

| Setting | Value | Description |
| --- | --- | --- |
| Max Distance | 75 | This gives you 25m of slightly smaller bad guys - helps you judge distance |
| Show Name | true | Ultimate anxiety-reducer |
| Show Level | true | |
| All Passive Creatures | true | It's nice to see them |
| Items On Ground | true | I hate leaving loot behind 😭 |
| Leviathan Max Distance | 500 | I want to see these guys anywhere |
| Player Max Distance | 500 | Where are my friends??? |
| Item Max Distance | 40 | I'm not going to go pick up loot that's really far away |
| Dungeon Max Distance | 500 | When I'm searching for dungeons, I'm looking EVERYWHERE |
| All Pickables | treasure | I don't want to miss any treasure, but I don't care about other pickables |
| Pickable Max Distance | 5 | I only want to see treasure I might miss when looting a room - I don't care about treasure in other rooms |

### Available Options

`BepInEx\config\kriona.CreatureMarker.cfg` is created when you first load a world with the mod, and changes take effect as soon as the file is saved. You do not need to restart Valheim or rejoin the world.

| Setting | Default | Description |
| --- | --- | --- |
| Enabled | true | `false` turns off everything the mod does - no markers on screen or on the map, and the creatures your game runs stop sharing their targets. Your settings and creature lines are kept |
| Show On Screen | true | Shows an arrow above each marked creature, pinned to the screen edge when it is off-screen |
| Show On Map | true | Shows a dot on the minimap and the large map for each marked creature, except while you are in a dungeon |
| Max Distance | 50 | How far away, in meters, a creature can be and still get a marker (5 - 500), unless its switch has a Max Distance of its own |
| Far Distance | 50 | How far away, in meters, a creature has to be for its marker to be drawn at Far Scale (5 - 500) |
| Far Scale | 0.66 | Size of the arrow and label of a creature beyond Far Distance (0.2 - 1). 1 keeps every marker full size |
| Creature Group Distance | 20 | How far away, in meters, creatures have to be for those of the same kind, color and star level - and of the same profession, for Viking Villages' city Vikings you've been introduced to - whose markers sit within about 60 pixels of each other on a 1080p screen to share one marker at their middle, named with how many there are and the stars they share, like "Viking (x5)" (0 - 500). Zombie Apocalypse's zombies share markers only with other zombies, like "Zombie Viking (x3)". A creature that has a red !, is talking or has the game's own name showing keeps its own marker, as do a Viking Villages wandering trader and their guard, and the map still shows a dot for each. 0 never groups them |
| Bob Height | 0 | How far, in pixels, an on-screen arrow bobs up and down (0 - 30). 0 disables bobbing |
| Show Name | false | Shows the creature's name with its marker |
| Show Distance | false | Shows the creature's distance with its marker |
| Show Level | false | Shows a ⭐ for each of a creature's stars, and a fish's level like Perch[3], after the name. Creatures without stars and level 1 fish show nothing |
| Passive Color | #40D940 | Marker color for creatures that won't attack you, including birds |
| Hostile Color | #FFD91A | Marker color for creatures that will, and for spawners like greydwarf nests and body piles |
| Angry Color | #FF801A | Marker color for hostile creatures that are targeting you - see [Multiplayer](#multiplayer) |
| Boss Color | #FF3333 | Marker color for bosses |
| Fish Color | #33CCFF | Marker color for fish |
| Pet Color | #FFF | Marker color for creatures you have tamed - a Viking Villages traveling Viking's animal, like their wolf or valkyrie, is the Viking's, and has Passive Color, or Hostile or Angry Color once its Viking turns on you |
| Trader Color | | Marker color for traders like Haldor, Hildir and the Bog Witch. Leave it blank to use Passive Color. Their pets, like Halstein, always use Passive Color |
| Leviathan Color | #B366FF | Marker color for leviathans and lava leviathans |
| Player Color | #FFF | Marker color for other players |
| Item Color | #FF66CC | Marker color for items lying on the ground |
| Portal Color | #B08EFF | Marker color for portals |
| Tombstone Color | #BBB | Marker color for tombstones |
| Dungeon Color | #C49A6C | Marker color for dungeon entrances and exits |
| Pickable Color | #C49A6C | Marker color for things you can pick |
| Treasure Chest Color | #33E6B8 | Marker color for treasure chests |
| All Passive Creatures | false | Marks every creature that won't attack you, including traders and their pets |
| All Hostile Creatures | true | Marks every creature that will attack you, and every spawner that brings them out, like a greydwarf nest, body pile or bone pile, named as the game names it when you hover over it. T.W.I.G. training dummies aren't included |
| All Fish | false | Marks every fish |
| All Birds | false | Marks every bird |
| All Leviathans | true | Marks every leviathan and lava leviathan. A leviathan's marker goes away once it starts diving after being hit |
| All Players | true | Marks every other player who is sharing their position on the map, except while they're sneaking |
| Items On Ground | false | Marks every item lying on the ground. A stack's name shows how many items are in it, like "Wood x5". Food placed on a table and fish, which follow All Fish, aren't included |
| Item Group Distance | 15 | How far away, in meters, items on the ground have to be for those of the same kind lying within 3 meters of each other to share one marker at their middle, named with how many there are, like "Wood (x5)" (0 - 500). 0 never groups them |
| All Portals | false | Marks every portal. Its name is the portal's tag, or the kind of portal when it has no tag. Put a sign on the portal to name it after the sign instead, like "To: Home". Start a portal's tag with `__` to hide its marker |
| Hide Portals In Your Wards | false | Leaves out a portal inside the area of a ward you built while the ward is on, so the portals at your bases don't fill the screen |
| All Tombstones | true | Marks every tombstone, yours and other players'. Its name is the name of the player who died there |
| All Dungeons | true | Marks the entrance of every dungeon, like a burial chamber, troll cave or sunken crypt, named after the dungeon, and its exit while you're inside |
| Hide Dungeons With Campfires | false | Leaves out a dungeon's entrance while a campfire stands within 10 meters of it, lit or not, so building one at each dungeon you've cleared takes its marker away |
| All Pickables | false | `true` marks everything you can pick, like berry bushes, flint, mushrooms, thistle, crops and the treasure in dungeons, while there's something to pick, named as the game names it when you hover over it. `treasure` marks only the treasure - anything picking can give that sells to a trader, like coins, amber, pearls, rubies, necklaces and gemstones, and the cores on stands, like surtling cores |
| Treasure Chests | false | Marks every treasure chest until it's opened or emptied, including buried ones. A chest opened by a player without the mod stays marked while there's something in it |
| Min Creature Level | 0 | Lowest level a creature needs to get a marker, which is its number of stars (0 - 9). 0 marks every creature, and 1 marks only creatures with stars. Traders, their pets, leviathans and spawners aren't affected |
| Min Fish Level | 1 | Lowest level a fish needs to get a marker (1 - 5). 1 marks fish of every level |
| City Viking Max Distance | 0 | With Viking Villages installed, how far away, in meters, one of its Vikings inside a city's walls can be and still get a marker (0 - 500), listed after the switches' Max Distances - so a city's crowd can be marked closer in than Vikings anywhere else. 0 uses Passive or Hostile Max Distance, as for a Viking anywhere else |
| Passive, Hostile, Fish, Bird, Leviathan, Player, Item, Portal, Tombstone, Dungeon, Pickable and Treasure Chest Max Distance | 0 | How far away, in meters, what each switch marks can be and still get a marker (0 - 500), listed together after the switches - Hostile Max Distance covers spawners and Passive Max Distance covers traders and their pets. 0 uses Max Distance. Map pings and shouts show however far away they are |

Every creature, trader, fish, bird, leviathan, spawner and kind of pickable also gets its own line, `Prefab = inherit/true/false ## Name`. `inherit` follows the All switches, while `true` or `false` always shows or hides that one's marker - so with All Pickables `true`, `Pickable_Carrot = false` leaves out the carrots in your farm, or with it off, `Pickable_Mushroom = true` marks only mushrooms. A trader's pet, like Halstein, gets its line the first time you come near it.

Colors can be `#RRGGBB` or a color name like `red`, `yellow`, `green`, `cyan` or `magenta`.

## Multiplayer

In multiplayer, each creature's AI runs in one player's game, usually the player who was nearby first, and only that game knows who the creature is targeting. Creature Marker shares that target with the other players, so Angry Color only goes to creatures that are targeting you, not ones chasing another player, a tamed creature or a deer.

When the player whose game runs a creature doesn't have the mod, nothing shares its target, and its marker uses Angry Color whenever it is alerted and after anyone - you, another player or another creature. If a player with the mod ran the creature earlier, the target they shared is kept until the creature calms down, so for a while it can still be the creature's old target.

## PortalPreview

With PortalPreview installed, traders and their pets get markers where you see them through a portal's preview of where it leads. PortalPreview saves a still picture of each portal's surroundings, and Creature Marker remembers the traders and pets that were there when it did, in `BepInEx\cache\kriona.CreatureMarker`. Other creatures aren't marked through portals, since they would have moved on by the time you look.

These markers follow the same switches and colors as traders and pets on this side of the portal, only show within the portal's opening, never over its frame, and don't get a dot on the map.

A portal showing a preview also hides the markers of whatever is behind it, since the preview covers them, while their dots stay on the map.

## Installation

With a mod manager, install Creature Marker from [Thunderstore](https://thunderstore.io/c/valheim/p/Kriona/CreatureMarker/) using r2modman or the Thunderstore Mod Manager (which install BepInExPack for Valheim), from [Hexium](https://valheim.hexium.gg/mods/Kriona/CreatureMarker) using Gale, or from [Nexus Mods](https://www.nexusmods.com/valheim/mods/4342) using Vortex.

By hand:

1. Install BepInExPack for Valheim from [Thunderstore](https://thunderstore.io/c/valheim/p/denikson/BepInExPack_Valheim/), [Hexium](https://valheim.hexium.gg/mods/denikson/BepInExPack_Valheim) or [Nexus Mods](https://www.nexusmods.com/valheim/mods/3605)
2. Extract the zip into your Valheim folder, or copy `CreatureMarker.dll` into `BepInEx\plugins`

Client-side only - other players and the server don't need it, though Angry Color is only exact for creatures run by players who have it (see [Multiplayer](#multiplayer)).
