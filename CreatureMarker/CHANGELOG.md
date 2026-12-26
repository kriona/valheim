# Changelog

## 1.12.0
- Added an Enabled setting
- T.W.I.G. training dummies aren't marked
- Creatures of the same kind, color and star level, and of the same profession for Viking Villages' city Vikings you've been introduced to, farther away than the new Creature Group Distance setting, default 20 meters, share one marker while their markers sit close together on screen, named like "Viking (x5)" with the stars they share, so a crowd like a Viking Villages city doesn't fill the screen. With Zombie Apocalypse installed, zombies share markers only with other zombies, named like "Zombie Viking (x3)". A creature that has a red !, is talking or has the game's own name showing keeps its own marker, as do a Viking Villages wandering trader and their guard, and the map still shows a dot for each one. 0 never groups them
- Mark things you can pick, like berry bushes, flint, mushrooms, thistle and crops, while there's something to pick, with the All Pickables switch, off by default, and the Pickable Color setting, default #C49A6C (tan). Set All Pickables to treasure to mark only the treasure, like the coins, amber, pearls, rubies, necklaces and surtling cores in dungeons. Each kind has a line of its own, so you can mark only some of them
- Each switch has a Max Distance of its own, listed together in a section of their own - Passive, Hostile, Fish, Bird, Leviathan, Player, Item, Portal, Tombstone, Dungeon and Pickable Max Distance - so hostile creatures can be marked from farther away than passive ones, say. 0, the default, uses Max Distance
- Mark dungeon entrances, like burial chambers, troll caves, sunken crypts, frost caves and infested mines, with the All Dungeons switch, on by default, and the Dungeon Color setting, default #C49A6C (tan). The name is the dungeon's, and inside a dungeon its exit is marked too. Turn on Hide Dungeons With Campfires, off by default, to leave out an entrance with a campfire within 10 meters, so building one at each dungeon you've cleared takes its marker away
- Inside a dungeon, only what's in that dungeon is marked, and nothing outside it, so the monsters, exits and treasure of a dungeon next to it don't show through the walls. Outside, nothing inside a dungeon is marked
- Turn on Hide Portals In Your Wards, off by default, to leave out the portals inside the area of a ward you built while the ward is on, so All Portals marks the portals out in the world but not the ones at your bases
- Hide a portal's marker by starting its tag with `__`
- Mark spawners that keep bringing out monsters, like greydwarf nests, body piles and bone piles, in Hostile Color along with the hostile creatures, following All Hostile Creatures, with a line of their own for each kind. The name is the one the game shows when you hover over it
- Mark tombstones, with the All Tombstones switch, on by default, and the Tombstone Color setting, default #BBB (light gray). The name is the player who died there
- Mark map pings in the game's ping color, and shouts like the "I have arrived!" a player sends when they join in the game's yellow, for as long as the game shows them, whatever Max Distance is. The arrow sits above the game's own text, which moves behind the arrow when it's pinned to the screen edge, and the label leaves out the name since that text shows who sent it
- A creature that leaves you alone until provoked, like the Dvergr, gets a red ! after its name once it's been provoked, or beside its arrow while its label shows nothing. The Dvergr and Viking Villages' Vikings get one too while they're friendly but alerted. It's left out while the game shows its own ! above the creature
- Markers are drawn behind the hammer's build menu, which they showed through
- With Zombie Apocalypse installed, zombie animals like deer and hares are now marked as hostile creatures, and turn to Angry Color when they're after you
- With PortalPreview installed, a portal showing a preview hides the markers of creatures and things behind it
- A dedicated server sharing the game's config folder no longer has the config file rewritten and reloaded over and over - reading the file after it's saved doesn't write it back, and a line for a creature this game hasn't seen keeps its name
- A creature whose name runs to more than one line, like a Viking Villages Viking's with its job under it, has its level and distance after the first line, and its label shows only the first line while the creature is off-screen
- A creature whose speech bubble already names it, like a talking Viking Villages Viking or a trader, has its label leave the name out, so it isn't shown twice
- A Viking Villages traveling Viking's animal, like their wolf or valkyrie, is marked in Passive Color rather than Pet Color, since it's the Viking's rather than yours - or Hostile or Angry Color once its Viking turns on you. Once its Viking dies and it stays on with the village, it's yours, in Pet Color
- With Viking Villages installed, the new City Viking Max Distance setting sets how far away its Vikings inside a city's walls get a marker, so a city's crowd can be marked closer in than Vikings elsewhere. 0, the default, uses Passive or Hostile Max Distance as before
- With Items On Ground, items of the same kind lying within 3 meters of each other share one marker once they're farther away than the new Item Group Distance setting, default 15 meters, named like "Wood (x5)". 0 never groups them
- Markers that overlap are drawn nearest on top, with a talking creature's marker over the rest, and the game's own names, health bars and alert icons and the hammer's build menu are drawn over the markers - though the names and health bars go behind the large map and the loading screen while either shows
- Markers and the game's names and health bars are hidden as you log out, rather than staying on the black screen while the main menu loads

## 1.11.0
- Support portals, with the All Portals switch, off by default, and the Portal Color setting, default #B08EFF (lavendar). Still not changing the mod name

## 1.10.0
- With PortalPreview ([Nexus](https://www.nexusmods.com/valheim/mods/3977), [Thunderstore](https://thunderstore.io/c/valheim/p/Ivvty/PortalPreview/), [Hexium](https://valheim.hexium.gg/mods/Ivvty/PortalPreview)) installed, mark the traders and pets you can see through a portal's preview. Is this useful? Not really. Is it cool as hell? Absolutely

## 1.9.0
- Support items on the ground, with the Items On Ground switch, off by default, and the Item Color setting, default #FF66CC (pink). No I'm not changing the mod name

## 1.8.2
- Mark the Valkyrie who carries players into a new world as a passive creature with a gray (#888) marker like Oden's - she's marked when All Passive Creatures is on or her own line is true, including while she's carrying you
- Place the markers after the camera moves each frame, so a marker on a creature that moves in steps, like the Valkyrie, holds still instead of flickering between two spots
- Rename Odin to Oden, per the game's lore

## 1.8.1
- Mark Odin, the hooded figure who watches you from a distance, and his ravens Hugin and Munin while they're landed, as passive creatures with a gray (#888) marker - they're marked when All Passive Creatures is on or their own line is true
- Only pin an off-screen arrow to the top half of the screen when the creature is higher up than you, so a creature behind you on level ground gets its arrow in the bottom half

## 1.8.0
- Support leviathans and lava leviathans, with the All Leviathans switch, on by default, and the Leviathan Color setting, default #B366FF (purple)
- Support other players who are sharing their position on the map and aren't sneaking, with the All Players switch, on by default, and the Player Color setting, default #FFF (white)
- Move a trader's arrow above their speech bubble while they are talking, so it doesn't cover what they say

## 1.7.0
- Added the Angry Color setting, default #FF801A (orange), for hostile creatures that are targeting you
- In multiplayer, each creature's target is shared with the other players who have the mod, so Angry Color only goes to creatures that are after you - see Multiplayer in the README for creatures run by players without the mod
- Bob Height defaults to 0, so arrows don't bob unless you turn it on

## 1.6.0
- Replaced the All Creatures switch with All Passive Creatures, which marks every creature that won't attack you, including traders and their pets - a config file with the old All Creatures = true turns on All Passive Creatures, All Hostile Creatures and All Birds, so the same creatures stay marked
- Added the All Birds switch, off by default, to mark every bird
- Added the Min Creature Level setting, the number of stars a creature needs to get a marker, default 0
- Added the Min Fish Level setting, default 1 (suggested by DarkFreezer)
- Hide the on-screen markers while the loading screen is shown, like when going through a portal

## 1.5.1
- Draw markers above the minimap, so an arrow on the top right of the screen isn't hidden behind it
- Hide the on-screen markers while the large map is open

## 1.5.0
- Support birds

## 1.4.0
- Hide the mod's name and level when the game is already showing this info
- Make sure the marker arrow doesn't overlap the game's info
- Traders like Haldor, Hildir and the Bog Witch, and their pets like Halstein, can be marked too, each with its own line in the config file, and are marked by All Creatures
- Added the Trader Color setting for traders, blank by default to use Passive Color - their pets use Passive Color
- Added the Pet Color setting for creatures you have tamed, default #FFF

## 1.3.1
- Support BepInEx Configuration Manager (reported by DB451)

## 1.3.0
- Fish can be marked too, each with its own line in the config file and a new Fish Color setting (suggested by DarkFreezer)
- Added the Show Level setting, off by default, which shows a ⭐ per star after a creature's name, and a fish's level after its name like Perch[3] (suggested by DarkFreezer)
- Added the Far Distance and Far Scale settings - markers of creatures further away than 50 meters are drawn at two thirds size
- Added the Bob Height setting for how far on-screen arrows bob up and down, 0 to disable bobbing

## 1.2.1
- Shows a message when the config file is reloaded

## 1.2.0
- Config changes take effect as soon as the file is saved; you don't need to restart Valheim or rejoin the world

## 1.1.0
- Marked creatures within Max Distance get a dot on the minimap and the large map in their marker color
- Added the Show On Screen and Show On Map settings, both on by default, to turn the arrows and the map dots on or off

## 1.0.0
- Initial release
