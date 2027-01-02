# Blueprints

The `.blueprint` files here are the designs the mod builds with, in two folders:

- `Villages` - the designs village farmhouses are built with, in a folder per biome (see [Village Folders](#village-folders))
- `Cities` - the city's buildings, walls and gate (see [Buildings](../PLAINS_CITIES.md#buildings) in PLAINS_CITIES.md), in a folder per biome, like `Plains` (see [How a City Is Built](#how-a-city-is-built))

The build embeds every `.blueprint` file in both folders in `VikingVillages.dll`, but for those in a `Template` or `Templates` folder at any depth, and the mod reads them from there, so a new or changed design takes a rebuild. The `.png` beside each is PlanBuild's picture of it and isn't embedded.

The files are in PlanBuild's format, which PlanBuild and Infinity Hammer both save and load.

## Village Folders

Each biome has a folder named for it - `Meadows`, `Black Forest`, `Swamp`, `Mountains`, `Plains`, `Mistlands`, `Ashlands` or `Deep North`, with or without the spaces - and in it:

- `Houses` - the houses Vikings live in
- A folder per station building, like `Workbench` - and `Forge` from the Black Forest on. A village builds one design from each, and gets only the crafting stations these buildings have
- `Cookhouse` from the Black Forest on - the fire, cauldron and cooking stations the Vikings cook at. A village builds its cookhouse before its other station buildings
- `Template` - designs to start new ones from, which aren't built into the DLL
- `Bonfire.blueprint`, in the biome's folder itself - what a village builds in place of its bonfire, like a ring of stones around one. It needs a bonfire, and no tier, door or bed. Keep it within 3.5 meters of its middle
- `Windmill.blueprint`, in the biome's folder itself - what a village from the Plains on builds its windmill with. It needs a windmill, and no tier, door or bed. It's built with its lowest piece on the ground, and a biome with none uses the hardest easier biome's

A design's file name ends with its tier and then its number, each after an underscore, like `Meadows_House_A_1`, `Meadows_House_A_2` or `Meadows_Workbench_C_1`. A design with no tier is listed by `vv_blueprints` and not used.

A biome with no `Houses` folder builds the Meadows' houses. One with no station folders gets the workbench and forge every village gets, put up in its houses or under a shelter, rather than station buildings. One past the Meadows with no `Cookhouse` folder builds the cookhouse of the hardest easier biome that has one.

A Swamp design whose fire stands on the ground, like a cookhouse with its fire in a gap in its floor, is built on the highest and most even ground of 60 spots, so its fire is as far out of the water as the farm allows.

## Setting Up

1. Install PlanBuild (it needs Jötunn) for a test world - a client with PlanBuild can't join a server without it
2. In `BepInEx\config\marcopogo.PlanBuild.cfg`, turn off "Add player prefix to file name", so a design saves as `Meadows_House_A_1.blueprint` rather than `<Player>_Meadows_House_A_1.blueprint`
3. Copy the blueprints from `BepInEx\config\PlanBuild\blueprints` to their folder here
4. To edit a design from here in game, install Kriona Dev Tools ([Thunderstore](https://thunderstore.io/c/valheim/p/Kriona/KrionaDevTools/), [Hexium](https://valheim.hexium.gg/mods/Kriona/KrionaDevTools), [Nexus Mods](https://www.nexusmods.com/valheim/mods/5244)) and leave its `ReloadPlanBuildBlueprints` setting on. A blueprint copied into `BepInEx\config\PlanBuild\blueprints` then shows up on the Blueprint Rune within a second, and one copied over, or whose `.png` was, is loaded again. Without it, PlanBuild only finds new files when the game starts or from the refresh button on the Local tab of its blueprint list

## Seeing What's Made

- PlanBuild's blueprint list (End key) or the Blueprints tab on its Blueprint Rune
- The `vv_blueprints` console command, which lists the village designs and then the city buildings built into the DLL, each with its biome, folder and tier, pieces, size, doors, beds and chests, and anything wrong with it - unknown prefabs, pieces that aren't building pieces or reinforced grausten, and for a village design, no door, no tier or no biome's folder (not used), no bed, or a station building with no crafting station

## Making a Design

- Build with the game's own pieces only, on flat ground, furniture and all - beds, chests, a table and chairs, and the station with its upgrades in a station building. A design comes with its own furniture rather than being furnished
- Give a village design at least one door, which it's turned to face the bonfire by - one with no door isn't used
- Stand it on floors. Its lowest floor goes on the ground, and the floors within half a meter of it count as on the ground (see below). A design with no floor stands its lowest piece on the ground
- To keep the snow from showing through its floors, like a Mountains house, put its lowest piece 0.25 to 0.75 meters under its lowest floor, like a stair set into the ground at its door. The ground under its floors is dug that far down
- A raised design, like a Swamp house on stilts, has its lowest floor more than 1.5 meters above its lowest piece, measured from the pieces' middles, and a ladder or stair up to it. Without one, like a cookhouse whose roof beams reach down past its floor, it stands on its floor with what's lower in the ground. A raised design has no ground floors, and its stilts and ladders should reach 2 meters below its lowest floor. The ground under it and for a meter around it is raised or lowered to stay between 2 meters and half a meter below that floor. On dry, even ground it's built on the ground like any other design, without the pieces more than half a meter below its lowest floor but for its standing torches, so keep everything else above that
- Put PlanBuild's center marker on the ground at the doorway, so placing it again to edit lines up the same way. The mod lays a design out around the middle of its pieces, wherever its center was
- Select it with the Blueprint Rune and save it with a short name ending in its tier and number, like `Meadows_House_A_3`
- Copy it to its folder, rebuild the mod, and run `vv_blueprints` in game to check it

## Changing a Design

1. Place it from the Blueprint Rune, holding Ctrl to build it straight away (admins can, or a server that allows direct building)
2. Change it with the hammer
3. Select it and save it again under the same name
4. Copy it over the old file here and rebuild the mod

`keep-blueprint-headers.bat` in this folder puts back what saving a design again loses, from the last commit, in every changed design:

- Its first 4 lines - its name, creator, description and category
- Its snap points and the origin they count from, unless you saved it with new snap points. If less than half the design is still where it was, it leaves them out and says so

## How Every Design Is Built

- Its pieces are made new, so a design saved from damaged pieces is built undamaged
- Its fires and lights start full of fuel
- A ward is built as a Viking ward, which keeps no one out and keeps the world around it running while a player is near (see [Viking Wards](../LOGIC.md#viking-wards)). In a harbor's designs, in `Cities\Mistlands`, it looks like a Dvergr ward
- Under its ground floors, the ground is leveled to just under them and painted as path, and trees, rocks, pickables and building pieces that are neither the village's nor a player's are cleared away
- Within 2 meters of its ground floors, trees, logs, bushes and pickables are cleared away too, leaving the rocks and the grass
- Around its ground floors, the ground is leveled for a meter out and everywhere under its eaves - with the floors' tops, or just above the underside of 2x2 stone floors - banking back to the ground no steeper than about 27 degrees, and in front of each door from a ground floor to the outside it slopes to the floor no steeper than about 14 degrees, 1.5 meters either side of the door's middle
- A design whose lowest floors are stone floors sits on them the way you built it, with the ground at their feet rather than their tops, so steps up to its door stand on the ground
- A campfire or bonfire not standing on one of its floors, like a campfire out front, is set on the ground where it lands, once the ground is leveled. Every other piece that burns, like a hearth, standing torch, sconce or brazier, stands exactly where the design puts it

## How a Village Is Built

- Every farmhouse is built from a design of the village's biome - its station buildings first, its cookhouse leading and then one from each other station folder, then houses, the Meadows' when it has none - its doors turned toward the farm's middle as near as the game's 22.5-degree building steps allow, so what's built beside it lines up with it. It stands in the farmhouses' ring around the bonfire, or past it as far as keeps its front clear of the open ground around the bonfire - so how deep it is from its doors' side to its back decides how far out it stands, and a design with its doors on a long side or a corner needs a bigger farm, its back inside the fence. A station building that finds no room, or is too deep for the farm, is swapped for another design of its station folder, smallest first, so the village keeps the building, since its stations are never put up anywhere else. When none of them fits the ground as it is, the ground is raised or dug to the one that needs it least. A house that finds no room, or a station building none of whose folder's designs has room even then, is swapped for a tier A house, and only when none finds room is it built as the game's own farmhouse, furnished by the mod, in the Meadows. Past the Meadows the game's farmhouses are never built, and the farmhouse is left out - unless the village is short of the fewest houses it should have, when the ground is raised or dug to suit a tier A house. A farm left with no farmhouses at all stays an abandoned farm, with no village
- Each abandoned house the village takes in is torn down and built again where it stood as a tier A house, its doors toward the farm's middle the same way. When the design would crowd another house or an oak, or the ground is too uneven, each other tier A house is tried in its place, and only when none fits is it left standing and furnished
- The tiers it uses go by its number of farmhouses, station buildings included:
  - up to 3 - tier A
  - 4 - tiers A and B, with at least one B
  - 5 or more - tiers A, B and C, with at least one C

  The tier it needs can be a station building or a house
- Houses don't repeat until every one of the allowed tiers has been built, then come round again
- A design stands in the farmhouses' ring around the bonfire, its lowest floor at the average height of the ground under it, on ground that rises and falls no more than 2 meters under it. A raised design stands where the ground under it needs the least raising or lowering, on ground that needs no more than 3 meters, and can stand in the water as long as its lowest floor is at least a meter above it
- A station building's station is built with every upgrade from a biome before the village's, and each of its other upgrades one time in three. An upgrade is from the biome of the hardest material it takes, so the adze's bronze makes it a Black Forest upgrade. A cookhouse's cauldron is built with every extension the design has. The Vikings build the rest where the design had them, gathering the materials as they would to rebuild a piece, as far as the village's biome needs that level (see [Crafting Stations](../PROGRESSION.md#crafting-stations))
- Each building's Wood Dragon Adornments are built as a dragon, raven or wolf adornment, picked at random for the whole building
- Its pieces are repaired and rebuilt by the Vikings like the rest of their village
- It counts as a farmhouse - Vikings live in it, and it counts toward the village's 3 core houses

## How a City Is Built

- What each design is goes by its file name: `Plaza`, `Gate`, `Tower`, `Wall_Segment`, `Wall_Stairs` and `Farmhouse`, and every other design is one of the city's buildings - `Tavern` (or `Tavern_1`, `Tavern_2`) and `Barracks` among them, which the layout places by the plaza and the gates. A building with no design yet is left out. A city isn't built without a plaza, a gate, a tower and a wall piece, and without `Wall_Stairs` its walls have no stairs up to them
- To give cities a choice, add another design with a number, like `Gate2` or `Bakery_2`. Each new city picks one of each kind at random, so all of its gates match, and its two taverns are different designs when there's more than one. A city already in a world keeps the designs it was built from. Give a building's designs the same stations and at least as many beds and chests as the first. Mods and content packs add designs the same way (see [City Blueprints](../MODDING.md#city-blueprints) in MODDING.md)
- A design marks where the ground meets it with its lowest layer of Wood Floor (2x2), even where other pieces, like the poles and stone walls of the walls, gate and tower, reach down below it. Those floors aren't built: the design stands on the city's leveled ground at their height, with anything lower sunk into it. Use other floors for walkways and anything else built lower than a design's ground
- Wood Floor (1x1) in that same lowest layer marks a square meter of ground to paint dirt, and isn't built either - the ground under it is painted dirt even where a road or a path to a door would pave it. Higher up, Wood Floor (1x1) is built as it is. Like any piece, the markers count toward the design's footprint, so a dirt border around a building makes its plot bigger
- A Grausten Floor (1x1) right under one of those Wood Floor (1x1) markers makes it mark the square to pave with stone instead, and isn't built either. A Grausten Floor (1x1) anywhere else is built as it is - so one under a Wood Floor (2x2) marking the ground is a mistake, built below the ground rather than paving it: the unit tests fail on it, naming the blueprint and where the floors are, and the game's log shows it as an error
- The wall piece is a double wall of `stone_wall_4x2`, 4 meters long, its inside the side its walkway's low floors are on, or either side when it has none; the gate's opening is between its doors, its outside the side its drawbridge is on; and the tower is two double walls meeting at a corner, which run out to the design's edges to meet the walls beside it - the tower's own walls can be double walls too, as long as they stop short of its edges
- `Wall_Stairs` is a wall piece with stairs up to the walkway, a double wall of `stone_wall_4x2` with its stairs on its inside. Draw its stairs climbing either way: each gate gets one on either side, each climbing away from the gate, and each side without a gate one beside where its gate would stand, before or after it at random - the design built mirrored wherever its stairs have to climb the other way
- Draw a design facing whichever way suits it: each city building and village farmhouse is built mirrored half the time, left to right, for variety. A piece can only be turned, not flipped, so each piece is turned to stand as its own mirror image - which matches exactly for the game's pieces that are the same on two sides, and nearly for the few that aren't, like the smelter. Dvergr Build Pieces' pieces mirror too, with left and right spiral staircases swapped. A building's chests keep the roles they have as drawn
- Pieces the wall pieces, gates and towers share where they meet, like the poles at their ends, are built once
- A sign on a pole naming a tree - Birch, Oak, Beech, Pine, Fir or Timberwood - marks where a tree grows. Neither is built: the tree is grown there the way its sapling grows, in whichever of its shapes, turns and sizes leaves the beehives near it happy
- A sign on a pole naming a wild plant marks where it grows the same way, ready to pick: Raspberry, Blueberry, Cloudberry, Mushroom, Yellow Mushroom, Blue Mushroom, Jotun Puffs, Magecap, Dandelion, Thistle, Fiddlehead, Smoke Puff, Flax, Barley, Carrot Seeds, Turnip Seeds or Onion Seeds, in any case
- A sign on a pole reading T.W.I.G. marks where the game's training dummy, T.W.I.G., stands - at the pole's foot, facing the way the sign's text does. Neither is built. A city's PC Vikings train on every one marked, one Viking on each at a time, so leave 8 meters clear in front of it for archers
- A sign on a pole reading Idle, in any case, marks a spot to stand at the pole's foot, facing the way the sign's text does. Neither is built. In a shop or tavern, the shopkeeper or Tavernkeeper minding it stands at one that's free, picked at random, ahead of a spot on its floor. In `Tower` and `Gate`, a lookout keeps watch at one of them - a tower's lookout at one up on the walls, a gate's guard on the walls at one up there and the guard by the gate at one on the ground - so mark spots at both heights in a gate. With more than one to stand at, they move between them every couple of minutes. With a seat within 1.5 meters of the pole, they sit on it - a bear rug's seat is on its head. Elsewhere, like `Wall_Segment`, they mark nothing for now
- A sign on a pole reading Bed, in any case, marks the bed nearest the pole's foot, in the same building, as the bed of the Viking who works there - the Tavernkeeper in a tavern, the shopkeeper in a shop, the Jarl in the Jarl's house, and one of a [profession a mod adds](../MODDING.md#professions) in its building. Neither is built. In a building no one works in, like `Barracks`, it marks nothing
- A sign on a pole reading Music, a colon and a kind of music, like `Music: Tavern`, in any case, marks where that music plays from, at the pole's foot. Neither is built. Players hear it at full volume within 15 meters, fading out by 30. Walls, floors, roofs and closed doors between a player and the spot 1.2 meters above the pole's foot muffle it, but poles, beams and pillars don't. Each kind is a folder of tracks in `Cities\Music`, and each sign plays one of its kind's tracks, picked at random. A new track goes in its kind's folder as a mono Ogg Vorbis file. `Music: Tavern` plays only while a Tavernkeeper stands there playing it, facing the way the sign's text does, so put it in a tavern with room to stand at the pole's foot (see [Tavern Music](../LOGIC.md#tavern-music))
- A sign reading Chest, a colon and a job, like `Chest: Pantry`, in any case, gives the chest nearest it that job, within 1.5 meters of the chest's middle, so put it on the chest's front. It needs no pole, and isn't built. Chests with no sign take the jobs no sign names, in this order, from the bottom up. A mistake in the signs fails the unit tests, naming the blueprint and the sign, and shows as an error in the game's log
  - `Bakery`: Cloudberries, Barley Flour, Feasts (with their lox meat pies and spice), Bread, Wood, Misc, Raw Lox Meat
  - `Barracks`: Weapons, Arrows, Basic Arrows, Onion Soup, Cooked Lox Meat, Cooked Deer Meat (the lox meat pies), Meads, Mixed Food
  - `Brewery`: Honey, Mead Ingredients, Mead Bases, Meads, Wood, Misc
  - `Cookhouse`: Onions, Onion Soup, Pantry, Raw Lox Meat, Cooked Lox Meat, Wood, Misc
  - `Farmhouse`: Onions x2, Onion Seeds x2, Barley x2, Flax x2, Tools, Meat and Pelts
  - `Jarl`: Misc
  - `Shop`: Treasure x2, Coins x3, Misc
  - `Smithy`: Ore, Metal, Wood, Hides, Misc
  - `Storage_Hall`: Wood, Stone, Feathers, Resin, Fine Wood, Core Wood, Trophies, Parts, Extra Resources x2, Anything Else x2
  - `Tavern`: Food, Tankards (black metal)
  - `Weaver`: Linen Thread x2, Clothes, Caps x2 (black metal), Misc
- In a harbor blueprint, these buildings' chests have other jobs. Its other buildings have the same as above
  - `Bakery`: Cloudberries, Barley, Feasts (with their Misthare Supreme, porridge, seeker meat and spice), Wood, Misc
  - `Barracks`: Weapons, Arrows, Basic Arrows, Cooked Fish, Cooked Seeker Meat, Cooked Hare Meat, Meads, Mixed Food
  - `Cookhouse`: Raw Fish, Cooked Fish, Pantry, Raw Seeker Meat, Cooked Seeker Meat, Wood, Misc, Sap, Mushrooms
  - `Smithy`: Ore, Metal, Wood, Hides, Misc, Carapace
  - `Storage_Hall`: the same as above, and Tools
- In a harbor blueprint, a sign on a wood pole at the deck's edge reading Karve or Longship, facing the water, marks where that boat is moored. Neither is built. Boats don't fit under decks or bridges, so leave each a way out of its own building, about 10 meters wide for a karve and 15 for a longship. The mod keeps other buildings and bridges out of its way from there
- In a harbor blueprint, a sign on a wood pole reading Valkyrie marks the middle of a valkyrie's perch, its text facing the way she looks. One reading Landing marks where the valkyries come down for their riders, within 20 meters of the perches. Neither is built
- Any other sign is built with its text
- An item stand is built with the item the design shows on it, which PlanBuild saves with the stand, like a trophy on the wall or bread on a shelf
- An armor stand is built with the gear and pose the design shows on it, which PlanBuild saves the same way, any linen cape on it swapped for the city's colors
- Every piece touching the ground has the grass under it cleared, and the roads and the paths to the doors are paved
