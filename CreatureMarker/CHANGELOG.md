# Changelog

## 1.13.0
- Support Viking Villages, with City Viking Max Distance for the Vikings inside a city's walls
- Name a portal after a sign touching it, like "To: Home"

## 1.12.0
- Added an Enabled setting
- Don't mark T.W.I.G. training dummies
- Mark dungeon entrances and exits with All Dungeons, on by default. Hide Dungeons With Campfires leaves out the ones you've built a campfire at
- Mark treasure chests that haven't been looted with Treasure Chests, off by default
- Mark tombstones with All Tombstones, on by default
- Mark monster spawners, like greydwarf nests and body piles, with All Hostile Creatures
- Mark things you can pick, like berries, flint and crops, with All Pickables, off by default. Set it to `treasure` to mark only treasure
- Mark map pings and shouts, however far away they are
- Set a different Max Distance for each switch, like Hostile Max Distance
- Distant creatures of the same kind share one marker when they're close together, like "Greyling (x5)". Creature Group Distance sets how far away this starts
- Distant items of the same kind share one marker too, like "Wood (x5)", set with Item Group Distance
- Hide the portals at your bases with Hide Portals In Your Wards, or any portal by starting its tag with `__`
- Show a red ! on creatures like the Dvergr once they're provoked or alerted
- Only mark what's in the dungeon you're in, and nothing inside dungeons while you're outside
- Draw the nearest marker on top, and all markers behind the game's names, health bars, status display and build menu
- Leave the name off a marker while the creature's speech bubble shows it
- Hide markers behind a portal that's showing a PortalPreview preview
- Hide markers while logging out
- Fixed the config file reloading over and over when a dedicated server shares the game's config folder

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
