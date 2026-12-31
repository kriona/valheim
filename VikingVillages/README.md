# Viking Villages

NOTE: this mod has not been released, there are no existing villages, and breaking changes just mean I need to delete my test worlds.

New farms appear in every biome up to the Plains, each one a village, while the game's own abandoned farms stay as they were. Vikings move in, keep their village in repair, go about their lives, fight off whatever comes for them and come back after they die.

This page gives a short tour of each feature. Every detail of how it works is in [LOGIC.md](LOGIC.md), and every job the Vikings do, in the order they pick them, is in [JOBS.md](JOBS.md). How PC Vikings (Player Character), NPC Vikings (Non-Player Character), Dvergr Vikings and Zombie Apocalypse's zombie Vikings compare is in [VIKINGS.md](VIKINGS.md).

## Bugs

This mod is BEEFY, so I expect there to be bugs. If you have a GitHub account, please write up issues on [GitHub](https://github.com/kriona/valheim/issues?q=is%3Aissue+state%3Aopen+label%3A%22Mod%3A+VikingVillages%22).

## Villages

- Every farm in the Meadows becomes a village, and the world gets new farms in the Black Forest, the Swamp, the Mountains and the Plains, for 10 villages in each biome by default. Each village is home to a Viking for each bed in its houses - PC Vikings, and an NPC Viking in every five. Farms come in a range of sizes, bigger in and near harder biomes, and are built around their oaks rather than clearing them (see [Farms](LOGIC.md#farms))
- Its houses are fixed up and furnished - beds, chests stocked with food and supplies, tables, and a workbench and forge upgraded for the village's biome - and the abandoned houses nearby are taken in, as homes or as outposts. Every farmhouse is built from designs that come with the mod, grander in bigger villages - houses, a workbench building and a forge building up to the Mountains, and a cookhouse past the Meadows - and the abandoned houses taken in are rebuilt as new houses (see [Houses, Core and Outposts](LOGIC.md#houses-core-and-outposts) and [Furnishing](LOGIC.md#furnishing))
- The ground is flattened and dirt paths join the houses, crossing rivers on bridges, and run on to any village close by (see [Ground, Paths and Bridges](LOGIC.md#ground-paths-and-bridges))
- A Mountains or Plains village stands behind a stake wall with wooden gates where its paths run through, and its pens backed against it (see [Farms](LOGIC.md#farms))
- A bonfire burns in the middle of the village, with sitting logs around it, pushing back the fog (see [The Fire](LOGIC.md#the-fire))
- A village from the Black Forest on has clusters of barrels outside its houses, holding its wood, stone and resin - built back with barrel hoops its Vikings buy from Haldor, going for the coins first when they're short (see [Barrels](LOGIC.md#barrels))
- Half the villages from the Black Forest on have a training circle, where the Vikings spar with a training dummy in their free time to sharpen their weapon skills and blocking - and so can you (see [Training](LOGIC.md#training))
- A village from the Black Forest on keeps a cart that only its Vikings pull, parked beside a house, or on open ground where no house has room - fetched home when it's left outside, and built again when it's lost (see [The Cart](LOGIC.md#the-cart))
- A village by the sea has a boat moored at a dock of its biome's wood, with a path down to it, yours to take - like the Vikings' carts, but never a drakkar - once no Viking is near enough to see, a village in the Ashlands or the Deep North has a portal home to an easier one, and a village's paths are lit by torches its Vikings keep fueled - wisp torches against the mist in the Mistlands (see [Boats](LOGIC.md#boats), [Portals Home](LOGIC.md#portals-home) and [Lighting](LOGIC.md#lighting))
- A village from the Black Forest on grows its biome's crops in stone-fenced fields - carrots, turnips, onions, barley and flax, jotun puffs and magecaps, vineberries, and kale, oats and poteitr in the Deep North - and the easier biomes' crops its meals need, and from the Plains on grinds, bakes and spins them at a windmill, a food preparation table, an oven and a spinning wheel (see [Fields](LOGIC.md#fields) and [The Plains' Stations](LOGIC.md#the-plains-stations))
- A Meadows, Black Forest, Plains or Ashlands village has a forage patch by its fire - raspberry, blueberry or cloudberry bushes, or fiddleheads - which its Vikings pick as it grows back (see [Forage Patch](LOGIC.md#forage-patch))
- Its pens keep its biome's livestock - boars and deer, wolves, lox and hens, hares, Asksvin or moose and seals, and the easier biomes' animals its meals need - tame, helping defend the village, with hens the Vikings feed for their eggs (see [Livestock](LOGIC.md#livestock))
- Each village has a Norse name of its own, pinned on your map and shown as you walk in, and you can rename it (see [Village Names](LOGIC.md#village-names))
- A village counts as a player base - no random spawns inside it, and nothing dropped there despawns but what falls into a city's moat - and you can show how far it reaches as rings on the ground (see [Village Rings](LOGIC.md#village-rings))
- Monsters spawn around the Vikings as they do around you, out at a village's edges and outposts where you aren't - while raids still only come to players (see [Village Rings](LOGIC.md#village-rings))
- Each world has 3 walled cities in the Plains, home to 60 Vikings and their Jarl - built on a grid around a plaza, behind walls with towers, gates, drawbridges, stakes and a moat, with farms outside its gates, a portal hub to villages in 4 easier biomes, banners, capes and lights in the city's own colors, a Merchant whose shop sells the city's excess, buys what it needs and sells maps of the other cities, and taverns renting their beds for the night (see [Cities](LOGIC.md#cities) and [The City's Merchant](TRADER.md#the-citys-merchant))

## PC Vikings (Player Character)

- Each is a Viking of their village's biome - from the Meadows' rags and flint up to the Deep North's best gear, the harder the biome the likelier a strength belt and Haldor's wider and deeper pockets - and their skills rise as they use them, the way yours do (see [Who They Are](LOGIC.md#who-they-are), [Skills](LOGIC.md#skills), [Gear](LOGIC.md#gear) and [PROGRESSION.md](PROGRESSION.md))
- They wear the game's adrenaline trinkets, each the one that suits their gear and skills best, filling with adrenaline as they fight the way yours does, shown under their health bar - more of them start with one the harder their biome, and the rest get theirs from their village (see [Trinkets and Adrenaline](LOGIC.md#trinkets-and-adrenaline))
- They have Norse names of their own, each village has a leader, and you can rename those of a village you started (see [Names](LOGIC.md#names))
- They greet you as you arrive, talk to you and each other, remember you, and become old friends over time (see [Meeting and Talking](LOGIC.md#meeting-and-talking) and [DIALOG.md](DIALOG.md))
- They answer your emotes - waving back, coming when you wave them over, going after an enemy you point out, sitting with you, joining your dance, toasting a won raid at the fire and more - catch the yawn the mod adds, typed as `/yawn`, as they yawn at the fire themselves, shake the hand you hold out with `/shake`, and kiss you back with `/kiss` once they know you well (see [Emotes](LOGIC.md#emotes))
- Open a Viking's inventory to hand them gear, take it back, and see their skills, health and status effects (see [Their Inventory](LOGIC.md#their-inventory))
- Give a village's Vikings better gear to send them on harder quests (see [Quests Beyond the Village's Biome](QUESTS.md#quests-beyond-the-villages-biome))
- A stray hit with PvP off doesn't turn the village on you, and a Viking you angered forgives you once they've slept on it (see [Hurting a Viking](LOGIC.md#hurting-a-viking))
- A Viking who dies comes back in time, so a village wiped out fills up again (see [Coming Back and Joining](LOGIC.md#coming-back-and-joining))

## NPC Vikings (Non-Player Character)

- One in every five of a village's Vikings is a peaceful villager, dressed in their biome's tunics, dresses and hats rather than armor, who carries only a knife and is better at farming, cooking, crafting and fishing than the rest (see [NPC Vikings](LOGIC.md#npc-vikings) and [PROGRESSION.md](PROGRESSION.md#npc-vikings))
- They see to the village's chores first - cooking, repairs, loot, paths, wood and the smelters - leaving the PC Vikings free to fight, keep watch and adventure (see [Leaving Chores to NPC Vikings](JOBS.md#leaving-chores-to-npc-vikings))
- They run inside from danger, only fighting back with their knife when they're caught, and a raid or the night watch's alarm gets them up to shelter indoors until it has passed (see [Shelter](JOBS.md#shelter))
- They go foraging, find bees and trade with the traders, and the PC Vikings get the village's circlets, and its strength belts and pockets first (see [QUESTS.md](QUESTS.md))

## Viking AI

- They fight the zombies and monsters that threaten them rather than everything they see, and rush to help anyone attacked nearby (see [Picking Fights](LOGIC.md#picking-fights))
- They don't fight a losing fight: a Viking outnumbered away from home runs back for help, and one badly hurt hangs back to shoot or strike from behind (see [Away From Home](LOGIC.md#away-from-home) and [Hanging Back](LOGIC.md#hanging-back))
- They pick the weapon that hurts each enemy most, switching between bow and melee as a fight goes, and use power attacks when they're a smart move - a Viking with an atgeir keeps enemies staggered for the others (see [Weapons](LOGIC.md#weapons))
- They roll out of the way of the hardest hits, better the more they practice (see [Dodging](LOGIC.md#dodging))
- They gang up on monsters too tough for one of them, luring and shooting them until enough have gathered to charge, holding them off behind a shield good enough to take their blows, take cover from those they can't outrun or that shoot back, and leave roots to the archers (see [Tough Monsters and Roots](LOGIC.md#tough-monsters-and-roots))
- They keep out of flames and off deadly drops, open doors and keep right through the wide ones, go through the widest several abreast, squeeze past each other and you in a crowd, jump fences, ledges and gaps, keep off a village's roofs and get themselves unstuck (see [Hazards](LOGIC.md#hazards) and [Getting Around](LOGIC.md#getting-around))
- They carry torches at night, get wet and cold like you, eat and rest to heal, gather at the fire at dusk, sleep in their beds and keep a night watch (see [Torches and Circlets](LOGIC.md#torches-and-circlets), [Weather](LOGIC.md#weather), [Eating](LOGIC.md#eating) and [Dusk and Night](LOGIC.md#dusk-and-night))
- Around the fire each evening, one of them tells a story - a Norse myth, a tale of the game's world or one of their own - while the rest hush to listen, and then say what they made of it (see [Tell a Story](JOBS.md#tell-a-story))
- They form up around the fire when a raid comes, and mourn their dead (see [Raids](LOGIC.md#raids) and [The Dead](LOGIC.md#the-dead))
- They use the forsaken powers they know - in fights, at work and on long walks, and on their quests too, like the Elder's to heal faster in a burial chamber or Moder's to get home sooner - get yours when you use one near them, and teach them to each other (see [Forsaken Powers](LOGIC.md#forsaken-powers))
- Each biome changes how they get by - they keep off the Ashlands' lava, see only a little way in the Mistlands' mist, warm up by the fire in the Mountains' frost and hunt in parties from the Plains on (see [By Biome](LOGIC.md#by-biome))

## Village Work

- They repair and rebuild their village, paying what you'd pay for each piece - gathering wood for it, going out chopping trees whenever their chests run short, and working toward the rest ahead of their gear (see [Repairing and Rebuilding](LOGIC.md#repairing-and-rebuilding) and [Wood](LOGIC.md#wood))
- Their pieces drop what they're built from when they break, but never a boss's drop, which goes into the village's hidden store for building it back - so breaking a village never gives boss loot (see [Repairing and Rebuilding](LOGIC.md#repairing-and-rebuilding))
- With your hammer out, every destroyed piece of a village shows as a see-through, light blue copy, and the same piece snaps right into its place, so you can build it back yourself (see [Repairing and Rebuilding](LOGIC.md#repairing-and-rebuilding))
- They pick up loot and keep their chests tidy (see [Loot and Chests](LOGIC.md#loot-and-chests))
- They cook what they hunt, and make meals at the cauldron (see [Cooking](LOGIC.md#cooking))
- They stalk and hunt prey, forage and keep bees (see [Hunting](LOGIC.md#hunting) and [Foraging and Bees](LOGIC.md#foraging-and-bees)), and harvest and replant their fields with a cultivator (see [Tend the Fields](JOBS.md#tend-the-fields))
- One Viking in every five is a Provider, who sees to the village's food before its upkeep until the chests are well stocked (see [Providers](LOGIC.md#providers))
- They craft arrows, torches, tools, weapons, armor and trinkets, repair and upgrade their gear, and smelt ore toward the next piece of gear the village needs (see [Crafting and Gear](LOGIC.md#crafting-and-gear) and [The Village's Goal](LOGIC.md#the-villages-goal))
- What they can't get at home, they go out on quests for, out of sight - hunting, mining, raiding crypts, caves, putrid holes, infested mines, charred fortresses, Mörkhalla and the Deep North's ruins, hunting the monsters whose trophies and parts their trinkets and gear take - from bears to Bonemaw serpents, sailed out to on the Ashlands sea - blasting petrified gammeltrolls for gold with ember charges made from the embers of a Deep North village's Eternal Pyre, killing Eikthyr, killing the other bosses when a destroyed piece takes their drop, trading with Haldor for circlets, strength belts, pockets and Ymir flesh - going for the coins first when they're short - and trading for food at a village of the same biome when their own runs short - coming home hurt, or sometimes not at all (see [Quests](LOGIC.md#quests) and [QUESTS.md](QUESTS.md))

## Growing a Village

- A bed you build in a village brings it a new Viking, or a Dvergr for a bed from Dvergr Build Pieces, and a building with beds grows the village to take it in, with a path hoed out to it (see [Beds and Growing the Village](LOGIC.md#beds-and-growing-the-village))
- Start a village of your own at a bonfire you built, and disband it when you're done with it (see [Starting and Disbanding a Village](LOGIC.md#starting-and-disbanding-a-village))
- Make your own fires gathering fires, so a large village spreads out over them at night (see [Gathering Fires](LOGIC.md#gathering-fires))
- See everything in the village's chests at once from its fire (see [Village Stock](LOGIC.md#village-stock))
- The Vikings use the chests you build in their village too, and you can keep them out of any chest you choose (see [Village Chests](LOGIC.md#village-chests))
- Buy a city's Player House from its Jarl, and when a death costs you skills and you respawn in its beds, one of the city's Vikings runs over with food and potions (see [The Player House](LOGIC.md#the-player-house))
- A village welcomes you once you've met 9 in 10 of its Vikings, or when you started it, and a city once you own its Player House - until then, and while any of its Vikings is angry with you, you can only look in a city's chests and its Vikings' inventories, can't close its doors and chests to the Vikings, rename it or them, take their carts and boats or call them to your help, and can only repair and build back in a city. Only a village's founder can disband it (see [Being Welcome](LOGIC.md#being-welcome))

| Key | Look at | What it does |
| --- | --- | --- |
| E | A PC or NPC Viking | Talk to them |
| E | A Dvergr Viking, or any of the game's Dvergr who aren't your enemy | Talk to them - the Dvergr tell you their names (see [The Game's Dvergr](LOGIC.md#the-games-dvergr)) |
| Shift+E | A PC or NPC Viking of a village you or another player started | Rename them |
| I | A PC, NPC or Dvergr Viking | Open their inventory |
| E or T | A city's Merchant | Open their shop |
| E | A city's Viking who brought you food after you respawned in its Player House | Take the food and potions |
| E | A city's tavern bed | Rent it for the night for 10 coins, as your spawn point until morning, then sleep in it |
| I | A village's bonfire or campfire | Show the village's stock |
| N | A village's bonfire or campfire | Rename the village |
| V | A village's bonfire or campfire | Show or hide the village's rings |
| V | Another fire in a village | Make it a gathering fire, or an ordinary fire again |
| K | A chest you built in a village | Keep the Vikings out of it, or let them use it again |
| K | A door you built | Close it to the Vikings, who treat it as a wall, or open it to them again |
| V | A bonfire you built | Start a village |
| Shift+V | The bonfire of a village you started | Disband the village |
| Shift+E | Your own bed | Unclaim it |

Shift in these is the `AltKey` setting and K the `LockKey` setting, which each player can change (see [Configuration](#configuration)).

## Events

Each day, each of a nearby village's biome events that isn't on cooldown gets its own roll, so a village can have several events in a day. Each starts at a random time of day within its window (see [How Events Are Rolled](EVENTS.md#how-events-are-rolled)).

- **Traveling Vikings** - now and then a Viking from a far harder biome stops for the night at a village of the Meadows through the Plains. They gather at the fire, talk of their travels at sea and the villages they've been to, sit up by the fire all night and help defend the village, then trade some of their food for the village's and set off in the morning. Now and then one from the Mistlands, the Ashlands or the Deep North is a Dvergr instead, riding in on their valkyrie, asksvin or moose (see [EVENTS.md](EVENTS.md#dvergr-travelers)). A village with a portal to a harder biome also gets a visitor through it every 3 days, who stays until evening (see [EVENTS.md](EVENTS.md#portal-traveler)).
- **Wandering Traders** - now and then a trader comes to a village in the morning with a cart of wares and 1-4 guards. The trader trades from beside the village fire - buying and selling what the village's biome has to offer, buying what easier biomes' traders sell and the protection and battle idols up to the village's biome, and selling maps to places you haven't found yet (see [EVENTS.md](EVENTS.md#wandering-trader) and [TRADER.md](TRADER.md)). Now and then any of them is one of the game's own Dvergr instead - a trader looking a lot like Haldor or Hildir, or a guard pulling the cart on short legs (see [EVENTS.md](EVENTS.md#dvergr-traders)).
- **Dvergr Envoys** - now and then the Dvergr send an envoy to a Mistlands or Ashlands village for the day, with two Dvergr Vikings who once lived there, are old friends of the village or are glad to be among Vikings again. They talk with the villagers, pet the animals, and leave a gift before heading home (see [EVENTS.md](EVENTS.md#dvergr-envoy)).
- **Sailing** - now and then, while you're near the sea, a ship of Vikings from the Mountains or a harder biome sails past you on its way to the edge of the world, shouting to you about the sea serpents and leviathans they hunt, with Moder's wind behind them and torches lit at night. Climb aboard one that isn't bound for the Ashlands and they'll talk of their travels and put you ashore at the last land before the edge you could survive - or take you over it with them. Stand on a leviathan and a ship may sail by to wave at you, and stranded at sea with no stamina to reach the shore, a ship comes to rescue you. Wreck one and its crew build it again and come back for you (see [EVENTS.md](EVENTS.md#sailing)).

## Other Mechanics

- **Biome Progression** - nothing in this mod lets you skip ahead in biome progression (except a small amount of food).
- **Emotes** - added yawn, stretch, handshake and kiss emotes. Hold out your hand or lean in to kiss whoever you face - another player agrees by pressing the use key at you or doing it back, a Viking comes to shake your hand, and one who knows you well kisses you back (see [Emotes](LOGIC.md#emotes)).
- **News** - word of what you do gets around - the bosses you kill, your deaths, your firsts and achievements - and the Vikings of every village pass it on, while the villages hear about each other too (see [News](LOGIC.md#news) and [DIALOG.md](DIALOG.md)).
- **Dvergr Vikings** - some Vikings have taken work with the Dvergr in the Mistlands and the Ashlands, keeping to their outposts and patrols (see [Dvergr Vikings](LOGIC.md#dvergr-vikings)).
- **Dvergr Build Pieces** - this mod comes with Dvergr Build Pieces ([Thunderstore](https://thunderstore.io/c/valheim/p/Kriona/DvergrBuildPieces/), [Hexium](https://valheim.hexium.gg/mods/Kriona/DvergrBuildPieces), [Nexus Mods](https://www.nexusmods.com/valheim/mods/5194)) installed, which adds wood pieces in the Dvergr's planks to the hammer, built from Yggdrasil wood.
	- When bundled with Viking Villages, building your own Dvergr wood pieces is **disabled** by default so you can enjoy the Dvergr wood build pieces without it polluting your hammer menu. You can easily change this in the Dvergr Build Pieces config file.
- **Vikings With No Village** - a Viking with no village sets out for another village, on foot, through portals and across the sea in boats they build (see [Vikings With No Village](LOGIC.md#vikings-with-no-village)).
- **Valkyries** - this mod comes with Flight of the Valkyrie ([Thunderstore](https://thunderstore.io/c/valheim/p/Kriona/FlightOfTheValkyrie/), [Hexium](https://valheim.hexium.gg/mods/Kriona/FlightOfTheValkyrie), [Nexus Mods](https://www.nexusmods.com/valheim/mods/5080)) installed. Travelers from the Mistlands sometimes fly in on one, who roosts on the village's roofs (see [With Flight of the Valkyrie](LOGIC.md#with-flight-of-the-valkyrie)), and now and then on a clear day, a flight of Vikings of the Mistlands on valkyries passes over you in a V (see [EVENTS.md](EVENTS.md#flight-of-the-valkyries)). A drake raid sometimes brings two of them to help, shooting from the saddle (see [EVENTS.md](EVENTS.md#valkyries-drake-raid-assist)). Flight of the Valkyrie is also its own mod, for anyone who wants the Valkyries without the villages.

## With Other Mods

Viking Villages works on its own, and interacts with these mods when they're installed:

- **Chest Peek** ([Thunderstore](https://thunderstore.io/c/valheim/p/Kriona/ChestPeek/), [Hexium](https://valheim.hexium.gg/mods/Kriona/ChestPeek), [Nexus Mods](https://www.nexusmods.com/valheim/mods/4341)) - a village's stock, opened at its fire, has a list beside it of how much of each item its chests hold, the way Chest Peek lists a chest's (see [Village Stock](LOGIC.md#village-stock))
- **Clock Mod** ([Nexus Mods](https://www.nexusmods.com/valheim/mods/85)) - the name of the village you're in takes the clock's spot at the top of the screen, and the clock moves down under it until you leave, and inside a city's walls the city's time shows under its name unless the clock already shows the hours and minutes (see [Village Names](LOGIC.md#village-names))
- **Creature Marker** ([Thunderstore](https://thunderstore.io/c/valheim/p/Kriona/CreatureMarker/), [Hexium](https://valheim.hexium.gg/mods/Kriona/CreatureMarker), [Nexus Mods](https://www.nexusmods.com/valheim/mods/4342)) - it knows about the Vikings: their markers show the job under their name, leave the name out while a Viking's speech bubble shows it, group far-off city Vikings only with others of the profession you know them by, and color a traveling Viking's animal as theirs rather than yours
- **Flight of the Valkyrie** ([Thunderstore](https://thunderstore.io/c/valheim/p/Kriona/FlightOfTheValkyrie/), [Hexium](https://valheim.hexium.gg/mods/Kriona/FlightOfTheValkyrie), [Nexus Mods](https://www.nexusmods.com/valheim/mods/5080)) comes installed with this mod. Uninstalling it removes Valkyries from the game
- **Quick Fill** ([Thunderstore](https://thunderstore.io/c/valheim/p/Kriona/QuickFill/), [Hexium](https://valheim.hexium.gg/mods/Kriona/QuickFill), [Nexus Mods](https://www.nexusmods.com/valheim/mods/4343)) - the Vikings fill fires, lights and smelters in one go, the way it lets you, rather than a piece at a time (see [Stack the Fire](JOBS.md#stack-the-fire))
- **Skill Progress** ([Thunderstore](https://thunderstore.io/c/valheim/p/Kriona/SkillProgress/), [Hexium](https://valheim.hexium.gg/mods/Kriona/SkillProgress), [Nexus Mods](https://www.nexusmods.com/valheim/mods/4935)) - a Viking you know shows a small bar under their health bar for each skill they're training, with the skill's icon, the way Skill Progress shows yours (see [Skills](LOGIC.md#skills))
- **Torch Chores** ([Thunderstore](https://thunderstore.io/c/valheim/p/Kriona/TorchChores/), [Hexium](https://valheim.hexium.gg/mods/Kriona/TorchChores), [Nexus Mods](https://www.nexusmods.com/valheim/mods/5083)) - every chest in a village is a fuel chest to its Vikings, who keep the torches, sconces, braziers and fires within the village filled from them the way it fills yours, without marking a chest (see [Fill From the Chests](JOBS.md#fill-from-the-chests))
- **Water Tools** ([Nexus Mods](https://www.nexusmods.com/valheim/mods/3771)) - while they let you use your gear in water, the Vikings can use theirs too, rather than swimming ashore from a fight (see [Weapons](LOGIC.md#weapons))
- **Zombie Apocalypse** ([Thunderstore](https://thunderstore.io/c/valheim/p/Kriona/ZombieApocalypse/), [Hexium](https://valheim.hexium.gg/mods/Kriona/ZombieApocalypse), [Nexus Mods](https://www.nexusmods.com/valheim/mods/5076)) - a Viking who dies rises as a zombie with their name, gear and skills, and the Vikings know it - they stand ready over the dead, keep clear of poison clouds, talk of the dead walking, and line their weapons with silver (see [With Zombie Apocalypse](LOGIC.md#with-zombie-apocalypse))

Used in creating this mod:
- **PlanBuild** ([Nexus Mods](https://www.nexusmods.com/valheim/mods/1125)) - aletheia and I built the village/city buildings and used PlanBuild to save them as blueprints this mod uses (see [Houses, Core and Outposts](LOGIC.md#houses-core-and-outposts))

## Configuration

`BepInEx\config\kriona.VikingVillages.cfg` is created on first run, and changes take effect as soon as the file is saved. You do not need to restart Valheim or rejoin the world.

In multiplayer, every player uses the server's settings while connected to it, and gets its changes as soon as they're saved. A player's own settings come back when they leave the server.

Mod:

- `Enabled` - `false` disables this mod. Vikings and village data are kept in the world hidden until the mod is re-enabled. Village buildings, Viking boats, and Viking carts remain in the world. On a server, everyone uses the server's setting. Joining a server that has it on while you have it off asks whether to turn it on - **Yes** sets `Enabled = true` in your file, **Only For This Connection** turns it on until you leave the server and leaves your file as it is, and **No** goes back to the main menu - and turning it off while you're on that server takes you back to the main menu (default `true`)

Controls - each player's own, never replaced by the server's:

- `LockKey` - the key to press while looking at a door to close it to the Vikings or open it again, or at a chest in a village to keep them out of it or let them use it again, e.g. `K` or `LeftShift + K` - `None` uses `AltKey` with the use key instead. A gamepad always uses the game's own alternate button with the use key (default `K`)
- `AltKey` - the key to hold while pressing the use key to rename a Viking or unclaim your bed, and while pressing V at a village's fire to disband it, e.g. `LeftControl` or `LeftAlt` - either side of Ctrl, Shift, Alt and Command counts, and `None` uses the game's Alt Place key. A gamepad always uses the game's own alternate button (default `LeftShift`)
- `StandBesideChairs` - getting up from a chair, you stand on the floor in the direction you're heading, or on another side of the chair when there's no room there, rather than on the seat or the table in front of it. `false` leaves it to the game (default `true`)

Display - each player's own, never replaced by the server's:

- `ShowVikingSkillBars` - with Skill Progress ([Thunderstore](https://thunderstore.io/c/valheim/p/Kriona/SkillProgress/), [Hexium](https://valheim.hexium.gg/mods/Kriona/SkillProgress), [Nexus Mods](https://www.nexusmods.com/valheim/mods/4935)) installed and turned on, shows a bar with the skill's icon under the health bar of a Viking you know while they train a skill (default `true`)

Villages:

- `MeadowsVillages`, `BlackForestVillages`, `SwampVillages`, `MountainsVillages` and `PlainsVillages` - how many villages the world has in each biome. They're added where no one has been, and lowering one takes no village away (default `10` each)

Livestock:

- `UntameableLivestock` - villages keep deer, hares and seals in their pens too - animals you can't tame, kept calm so they stay put (default `true`)

Dvergr Vikings:

- `GearDropChance` - percent chance that a Dvergr Viking drops each piece of their gear when they die (default `5`)
- `GearDropMax` - most pieces of gear a Dvergr Viking drops (default `2`)

Debug - each player's own, never replaced by the server's:

- `DebugLog` - writes what the villages and Vikings are doing to the BepInEx console and `LogOutput.log`, for tracking down bugs. Warnings and errors are written either way, and a test run (see [COMMANDS.md](COMMANDS.md)) saves every line to its own file, writing its snapshots, totals and `Perf:` lines only there (default `false`)

To leave the villages abandoned, uninstall the mod.

## Console Commands

Viking Villages adds console commands for trying it out and testing it - spawning villages and boats, starting quests, sending Vikings off to other villages and logging test runs. Every one of them, and what it does, is listed in [COMMANDS.md](COMMANDS.md). With `debugmode` on, looking at a Viking or a village's bonfire shows what it's doing (see [Debug Mode](LOGIC.md#debug-mode)).

## Installation

With a mod manager, install Viking Villages from [Thunderstore](https://thunderstore.io/c/valheim/p/Kriona/VikingVillages/) using r2modman or the Thunderstore Mod Manager (which install BepInExPack for Valheim and Flight of the Valkyrie with it), from [Hexium](https://valheim.hexium.gg/mods/Kriona/VikingVillages) using Gale, or from [Nexus Mods](https://www.nexusmods.com/valheim/mods/5075) using Vortex.

By hand:

1. Install BepInExPack for Valheim from [Thunderstore](https://thunderstore.io/c/valheim/p/denikson/BepInExPack_Valheim/), [Hexium](https://valheim.hexium.gg/mods/denikson/BepInExPack_Valheim) or [Nexus Mods](https://www.nexusmods.com/valheim/mods/3605)
2. Extract the zip into your Valheim folder, or copy `VikingVillages.dll` and `FlightOfTheValkyrie.dll` into `BepInEx\plugins\VikingVillages`

## Multiplayer

In multiplayer, the server and every player need the same version of the mod. A server with it turns away a player without it, or with another version, and says why. On a server without it, the mod stays off and the player can still join - and its console commands don't work there, and its Vikings and village anchors can't be spawned there, since no one else would have them.

## For Modders

You can add or remove the buildings of villages and cities, and names, lines and talks for the Vikings, with or without writing code. Your plugin can also add village events, jobs and city professions, and find out about the villages and what their Vikings do. See the [modding guide](MODDING.md).

## Credits

- The building blueprints were built by aletheia and me
- The yawn, stretch, shake, and kiss icons on the emote wheel were drawn by [Lucia Pan](https://www.behance.net/luciapan)
- The village deer's snort is by [Dragon Studio](https://pixabay.com/users/dragon-studio-38165424/) via Pixabay
- The city taverns' music is "Lively Tavern" by [Alexander Nakarada](https://creatorchords.com/), licensed under [CC BY 3.0](https://creativecommons.org/licenses/by/3.0/), via [BreakingCopyright](https://breakingcopyright.com)
