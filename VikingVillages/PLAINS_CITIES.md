# Viking Villages - Plains Cities

The design for the cities of the Plains: large, walled Viking towns with farms outside their gates. [CITIES.md](CITIES.md) has what every city shares, like schedules, jobs, marriage and quests. What's built so far is in [Cities](LOGIC.md#cities) in LOGIC.md. This file holds every agreed decision, the assumptions still to be confirmed, the questions still open and the projects the work is broken into.

- [Projects](#projects)
- [Open Questions](#open-questions)
- [Assumptions](#assumptions)
- [The City](#the-city)
- [Population](#population)
- [Homes and Beds](#homes-and-beds)
- [Professions](#professions)
- [Food](#food)
- [Gates](#gates)
- [Defense](#defense)
- [Quests](#quests)
- [Events](#events)
- [Items](#items)
- [Buildings](#buildings)

## Projects

Each project ends with something that runs in game and can be tested, and each builds on the ones before it. Dialog for a project's features is written with that project rather than saved for the end.

1. ✅**City generation** ([Cities](LOGIC.md#cities) and [Boats](LOGIC.md#boats) in LOGIC.md) - the city location, a new one of the mod's own on Plains ground, the flattened site left grass and cleared of trees and pickables, trees grown at the blueprints' tree markers, the plot grid built from your blueprints (corners first, doors facing a road), stone roads, stone paths to each door and down to a dock, walls with 4 towers, moat, gates and drawbridge, the 2 farms outside with their fields, pens, windmills, farmhouse, carts and signposts, the portal hub with its 4 new villages and their portals' signs, the city's name and color scheme (banners, capes, Light Color on wards and portals, Light Color bundled), starting chest contents, and "(Townsfolk)". The 61 Vikings move in running today's village AI, and a test run measures what 61 Vikings cost before anything else goes on top
2. ✅**Professions and schedules** ([The People](LOGIC.md#the-people) in LOGIC.md, [Mind the Shop](JOBS.md#mind-the-shop), [Wake Up](JOBS.md#wake-up) and [Wait at the Gate](JOBS.md#wait-at-the-gate) in JOBS.md) - each Viking's profession, homes and beds (houses, barracks' shared beds, taverns), the schedule clock (wake up, work, free time, tavern, sleep), staying in the city or the city and farm, walking the roads rather than alleys, running when late, free time and Mind the Shop, gathering at the taverns, the wake-up jobs, profession gear (circlets by night, helmets by day and in fights, belts, pockets, capes, harvester clothes, no torches), and the profession audit log. Every profession only idles or does today's jobs for now
3. ✅**The city's economy** ([Chests](LOGIC.md#chests) and [The People](LOGIC.md#the-people) in LOGIC.md, [Brew](JOBS.md#brew) and [Craft Better Gear](JOBS.md#craft-better-gear) in JOBS.md, [How a Quest Is Picked](QUESTS.md#how-a-quest-is-picked) in QUESTS.md) - each profession's work: fields on a 4-day rotation, the Baker, Chef, Brewer (fermenters on a 2-day rotation), Hunters, Woodcutters, Foragers, Farm Guards, Maintenance Worker, Smith (crafting new gear for the others), Weaver and Tavernkeepers, deliveries to the barracks, taverns and houses, the designated chests and "1 chest" stock targets, the food rules (eat at 60% worn off), a PC Viking taking up a needed profession for a day with nothing else to do, Adventurers hunting or farming in place of quests that aren't critical when food is very low, the Maintenance Worker sorting the chests, NPC Vikings putting the PC Vikings' food first, Farmers working late to finish their plots, keeping warm (lox capes, from lox hunts for the pelts), and the debug hover showing what each chest is for
4. ✅**Quests through portals** ([Coming Home](QUESTS.md#coming-home) and [Selling a City's Excess](QUESTS.md#selling-a-citys-excess) in QUESTS.md) - every village's quests leaving and coming home through a portal inside its borders (the city's portal hub, an Ashlands or Deep North village's portal home, or one you built), several quests at once, Adventurer and Merchant quests, the treasury, swapping linen capes for lox capes, the Jarl's trip for pockets, and selling the excess
5. ✅**Watch, gates and defense** ([Gates](LOGIC.md#gates) and [The Watch](LOGIC.md#the-watch) in LOGIC.md, [Keep the City's Watch](JOBS.md#keep-the-citys-watch) and [Defend the City](JOBS.md#defend-the-city) in JOBS.md, [Hazards](LOGIC.md#hazards) in LOGIC.md for keeping clear of stakes, and Project 7's [In a City](EVENTS.md#in-a-city) sections in EVENTS.md for the raid places of the Dvergr envoy, the traveling Vikings and the Wandering Trader's guard) - the four watch shifts and roles, relieving the watch, opening and closing the gates and drawbridge, waving to be let in, talking to a guard to have the gates opened, the moat barrier, keeping clear of stakes, shooting from the walls, the "too few fighting" alarm, raids (gate and wall positions, running out of arrows, fliers), and the Dvergr spells (Mistiles, the Fireball that doesn't explode)
6. ✅**Marriage and deaths** ([The People](LOGIC.md#the-people) in LOGIC.md) - marriages at generation, engagements, replacements (up to 5 a day, most needed first, between 6:30 and 7:30 or 15:30 and 16:30, couples together), promotions into a dead Viking's profession, the Jarl's succession, remembering a dead spouse, and couples kissing at bedtime and as they leave for work
7. ✅**Events** ([In a City](EVENTS.md#in-a-city) for travelers, [In a City](EVENTS.md#in-a-city-1) for the Wandering Trader and [In a City](EVENTS.md#in-a-city-2) for the Dvergr envoy and [Harvest Festival](EVENTS.md#harvest-festival) in EVENTS.md, [Travelers in a City](DIALOG.md#travelers-in-a-city), [Wandering Traders in a City](DIALOG.md#wandering-traders-in-a-city) and [Dvergr Envoys in a City](DIALOG.md#dvergr-envoys-in-a-city) in DIALOG.md, [In a City](TRADER.md#in-a-city) in TRADER.md, [Host the Dvergr Envoy](JOBS.md#host-the-dvergr-envoy) in JOBS.md; done: the city editions of the Traveling Viking, Wandering Trader and Dvergr Envoy, staggered arrivals and tavern beds, the envoy's mages trading with the Merchant and sitting with the Jarl and their spouse, the Jarl on the throne, and the envoy's fighting, and the Harvest Festival's stages, when it's prepared, its quests home before nightfall, the trip to Hildir for fireworks, fetching, wearing and taking back caps and Tankards ([Fetch Celebration Gear](JOBS.md#fetch-celebration-gear) in JOBS.md), the Brewer, Baker and Chef staying in their shops, and the festival's day off, the Farmers' morning in the onion and barley fields with an Adventurer helping each, its evening in the plaza with the Jarl's speech and fireworks ([Celebrate in the Plaza](JOBS.md#celebrate-in-the-plaza) in JOBS.md, [Harvest Festival](DIALOG.md#harvest-festival) in DIALOG.md) and no envoy or raid that day, what's said about it and the Wandering Trader's gift of food, and the wedding - its start once a couple has been engaged 3 days, the day's gathering, ceremony, kiss and fireworks ([Wedding](EVENTS.md#wedding) in EVENTS.md, [Weddings](DIALOG.md#weddings) in DIALOG.md); the couple's crowns, handed to them by the Jarl, who gets up ahead of them ([Hand Over the Wedding Crowns](JOBS.md#hand-over-the-wedding-crowns) in JOBS.md); what engaged Vikings and the city say of a wedding to players; the guests' and the Dvergr envoy's places through a raid, and the envoy fighting only in a raid or on the city's call ([Defend the City](JOBS.md#defend-the-city) in JOBS.md); [Dvergr Envoys in a City](TRADER.md#dvergr-envoys-in-a-city) in TRADER.md) - the city editions of the Traveling Viking (with travelers from the easier biomes coming through the portal hub), Wandering Trader (twice the food, what easier biomes' traders sell, and the Merchant buying what the city is low on) and Dvergr Envoy, guests claiming tavern beds, staggered arrivals, and the new Prepare for Harvest Festival, Harvest Festival, Prepare for Wedding, Wedding and Clean Up Celebration events, with fireworks and the kiss
8. ✅**Player house** ([The Player House](LOGIC.md#the-player-house) in LOGIC.md, [Bring Food After a Respawn](JOBS.md#bring-food-after-a-respawn) in JOBS.md) - buying the Player House from the Jarl for 4,000 coins, once you've met half the Vikings of the city, keeping its chests and portals out of the city's use, and a Viking bringing food and potions when you respawn there after a death that drained your skills
9. ✅**City planner** ([CITYPLANNER.md](CITYPLANNER.md)) - the city works out what its food chain needs done from one count of its stock, and its Vikings take that work as orders

Projects 2 and 3 are the biggest, and could each split again by profession: the food chain (Farmer, Farm Guard, Baker, Chef, Hunter, Forager) first, then the Brewer, Smith, Weaver, Tavernkeeper and Maintenance Worker.

## Open Questions

None for now.

## Assumptions

What the design takes for granted unless you say otherwise, on top of what holds for every city (see [Assumptions](CITIES.md#assumptions) in CITIES.md):

- ✅A city is a Plains city for every biome rule (`PROGRESSION.md`): its Vikings are Plains Vikings, its stations are upgraded for the Plains, and so on
- ✅Honeymaren, Elsa's wife in Arendelle, has a marriage candidate's profession picked at random like any Jarl's spouse
- ✅The Weaver crafts lox capes and Midsummer Crowns, and the Tavernkeepers the Horn of Celebration, since they already craft the city's caps and Tankards
- ✅Wolf hunts go to the Mountains with the Hunters, through the hub's portal when that's the soonest way
- ✅The Woodcutters' trees are the Plains' own when they give the wood the city wants
- ✅All the gates open and close together, except at night, when only the one someone waves at opens, and in a raid, when only the one nearest each Viking still outside stays open, and the gate guards at each gate handle their own gate - a third gate's guards are one of the Vikings patrolling the walls and one patrolling the streets, and a fourth's the other two
- ✅The gates go on the sides the ground suits best (see [Layout](#layout)), picked at random among sides that suit it as well
- ✅A village's borders, for quests through its portals, are its rings, and any portal joined to another counts - yours, the city's hub or an Ashlands or Deep North village's portal home - but not one inside a Player House (see [Player House](#player-house))
- ✅Rocks inside the walls are cleared along with the trees and pickables, so the flattened ground is open
- ✅Tar, and buildings no player built, like a fuling village, are cleared from the city's ground, and a location reaching into it is taken away whole (see [How a City Is Built](LOGIC.md#how-a-city-is-built) in LOGIC.md)
- ✅Buying a city's map from a Wandering Trader has the city built in the background, a few milliseconds a frame, so it's ready when you get there (see [Where Cities Stand](LOGIC.md#where-cities-stand) in LOGIC.md)
- ✅Bushes that are cut down grow back in 1 to 2 days, and the [Maintenance Worker](CITIES.md#maintenance-worker) replants the trees (see [How a City Is Built](LOGIC.md#how-a-city-is-built) in LOGIC.md)
- ✅Vikings avoid cutting the trees and bushes inside the walls (see [Weapons](LOGIC.md#weapons) in LOGIC.md), and valkyries leave them whole (see [With Flight of the Valkyrie](LOGIC.md#with-flight-of-the-valkyrie) in LOGIC.md)
- ✅Running low and running very low cover food too: the Merchant buys the cloudberries, onions and barley a trader sells when their chest is running very low or low - only the onions and barley while the city is low on food

## The City

### Where Cities Go

- Cities are new locations of the mod's own, added alongside the world's farms rather than taking their place - no farm is removed or replaced, and the villages stay as they are. That includes Plains villages: a farm in the Meadows that becomes a Plains village because the Plains is close by is still allowed
- The mod places 3 cities in a world, spread out, each with Plains under its walls, its moat and both farms, the ground around its walls near enough the city's height for the moat's bank to slope back to it gently, and the ground under its farms near enough for their terraces to follow it - the ground inside the walls is leveled however it lies, and the corners between the farms aren't checked. With too few spots like that, it still places all 3, on the best ground it has - steeper, nearer each other, or with another biome or the water under the walls and moat - as long as the middle is in the Plains with room for both farms (see [Where Cities Stand](LOGIC.md#where-cities-stand))
- Every zone under the walls, the moat and the farms has all four of its corners in the Plains too, since the game gives the ground of a zone the biome of its nearest corner, and the farms' crops only grow in the Plains
- Placing the world's cities, the `vv_scancities` report and `vv_spawncity` all check a spot's ground the same way
- No city stands within 546 meters of another - placed by the world or `vv_spawncity`, `confirm` or not - so a player running one city never runs another too (see [Where Cities Stand](LOGIC.md#where-cities-stand))
- Cities with large buildings from other mods or content packs are bigger, on spots with room for them, and stand a little farther apart (see [Where Cities Stand](LOGIC.md#where-cities-stand))
- A city is never placed within reach of the world's start, a dungeon's entrance, a boss's altar, the Ashlands' Charred Fortress and tombs, a trader's camp or one of Hildir's locations. It may go over any other location, like a fuling village, a tar pit or ruins whose only use is their vegvisir, which is taken away as the city is built - a vegvisir shows the way to a boss whose map the wandering traders sell, and the city's Merchant sells Yagluth's

### Layout

- Cities are larger than villages and grid-like, their buildings snapped to the plots of a grid rather than placed around a fire
- The ground inside is flattened completely flat, with city walls around it and a moat outside them
- The ground is left grass - the Plains' own ground, neither dirt nor paved - everywhere but the stone roads
- Every tree, stump, log, bush and pickable inside the walls is cleared away before the city is built, so the only trees inside are the ones the blueprints put there
- ✅A city with room left inside its walls gets one of the Plains' huge standing stones, which can't be mined (see [How a City Is Built](LOGIC.md#how-a-city-is-built) in LOGIC.md)
- ✅The open spaces left inside the walls get the Plains' bushes, scattered at random (see [How a City Is Built](LOGIC.md#how-a-city-is-built) in LOGIC.md)
- PlanBuild doesn't record saplings or trees, so a blueprint marks where a tree goes with a Wood Pole 1 m (`wood_pole`) with a sign on it, the sign's text naming the tree: Birch, Oak, Beech, Pine, Fir or Timberwood. Neither the pole nor the sign is built: the mod grows that tree there instead, as the game grows a sapling of it - one of the sapling's grown trees at random, turned at random and scaled between its sizes, whatever the biome, since nothing has to grow - or, when that would leave a beehive near it too covered for its bees, another of them, turned or sized another way (see [Cities](LOGIC.md#cities) in LOGIC.md). A sign naming a wild plant marks one the same way, grown there ready to pick, turned at random: Raspberry, Blueberry, Cloudberry (or Raspberries, Blueberries, Cloudberries), Mushroom, Yellow Mushroom, Blue Mushroom, Jotun Puffs, Magecap, Dandelion, Thistle, Fiddlehead, Smoke Puff, Flax, Barley, Carrot Seeds, Turnip Seeds or Onion Seeds - the names are matched whatever their case. A sign reading T.W.I.G. on a pole marks the game's training dummy, put up at the pole's foot facing the way the sign's text does (see [Cities](LOGIC.md#cities) in LOGIC.md). Any other sign, on a pole or not, is built as an ordinary sign
- Stone paths run inside the city along the grid lines, and the Vikings walk the roads rather than cutting through alleys - strolling included
- A stone path leads from the road to each building's door
- A 1x1 wood floor, stone stair or wood stair on the ground at the edge of a blueprint - its outermost floors, stairs and walls on the ground, whatever its roof reaches out over - with a road past that edge, gets a stone path out to the road as wide as the piece, so the two meet (see [Cities](LOGIC.md#cities))
- ✅With a boat moored by the city, a stone path leads from the nearest gate's road down to the dock (see [Boats](LOGIC.md#boats) in LOGIC.md)
- The fields, pens and farmhouses are outside the gate
- The city has 2 gates, or up to 4 where the ground past a side gives a way out, each with a pair of Darkwood Gates and a Timber Drawbridge, which close at night, and a farm outside the first two
- ✅A stone trail leads 20 meters out past the moat from each gate with no farm (see [Cities](LOGIC.md#cities) in LOGIC.md)
- Every building, the walls and the gate are built from your PlanBuild blueprints, placed by the mod. Each blueprint comes with its size in meters
- The city is laid out on north/east/south/west grid lines, built in this order:
  1. **The plaza**, with stone roads around it in a rectangle
  2. **The gates' sides** - never two on the same wall. Each side is rated by the ground out past it, where its farm would go, as the world made it:
     - Open: Plains at least 1 meter above the water and no more than 12 meters from the city's height
     - Steep: Plains at least 1 meter above the water, farther from the city's height - "steeper" when the farms have two flatter sides
     - Water: Plains reaching into the water
     - No farm: anything out of the Plains, where barley and flax don't grow

     The first two gates take the best sides, at random among the open ones, and get the farms. Without two open sides, the flattest steep ones make up the two. Every city the world places has two open or steep sides, so its farms never go on the last two kinds. Past the first two, every other side with a way out gets a gate too - a narrower, shorter strip than a farm takes, just past the gate's road out to where the moat's bank meets the world's ground, with no water, mountains or ground more than 12 meters from the city's under it, in any biome, even where no farm would fit - so a city with a way out on all four sides has 4 gates (see [Cities](LOGIC.md#cities) in LOGIC.md).

     The road from each gate to the plaza is wider (6 meters to start, to be tested in play), and the smaller roads between buildings (about 4 meters) run from the plaza toward the walls with no gate
  3. **The buildings** - one tavern by the plaza, then the other tavern on the first gate's road and the barracks on the second's, each as near the plaza as it fits, then the rest, each where it keeps the city smallest - reaching least far from the plaza along the grid lines, then closest to it - so the city fills out to the corners of its walls rather than leaving them empty, and the four quarters between the roads come out of different sizes, the plaza off the middle of the walls. Each building takes the first free spot of these, in order:
     1. The inside corner where a road meets the plaza's ring road, leaving a 1x1-meter space between the building's corner and the corner of the two roads
     2. Along a road or lane, reaching least far from the plaza

     Buildings keep 1 meter from the roads and from each other. The corners between the roads fill two rows deep - a row facing each road, and a row behind it, back to back, facing a 4-meter stone lane that runs across the city alongside the roads toward one pair of walls, or the ring road inside the walls where the row is the city's last, which leaves that lane out. Each wall is rounded out to whole wall pieces, which can leave extra ground before the ring road, so a building facing the ring road with nothing between them moves out across it to 1 meter from the road, like the rest. The lanes are spaced for two rows of the deepest of the buildings that go wherever there's room, and kept past the taverns and the barracks. The Cookhouse and the Bakery are laid out one right after the other, the second as near the first as it can be while still keeping the city small. Once every building has its spot, the Player House trades spots with whichever of the other buildings, taverns, barracks and kitchens aside, stands farthest from the barracks, where each fits the other's spot, so it's as far from the barracks as the city allows. Then a building with beehives on one side, like the Brewery, trades spots the same way with the building whose spot leaves the most open ground on that side, up to 30 meters, so buildings close by don't leave its hives too covered for their bees. A building on the city's edge counts the ring road past it as open. A building is turned so its door faces a road, and half the buildings are built mirrored, left to right, for variety. The city is laid out 12 times, with the same buildings, and keeps the layout reaching least far from the plaza, so its ground stays within reach of its middle
  4. **The ring road** - a 4-meter stone road all the way around inside the walls, so the watch can patrol it and reach every stair up onto them. The road to each gate runs on across it and the ground inside the walls, through the gate to its drawbridge
  5. **The walls** - the gates first, each drawbridge (4 meters wide) centered on its road, with a 12-meter stretch of wall with stairs up to the top on either side of it, each climbing away from the gate, and on each side without a gate, one such stretch beside where its gate would stand, on one side or the other at random. Then the 4 towers, one at each corner, then 4-meter wall pieces filling the gaps until the wall is solid. The walled rectangle is rounded up to the next size where every side fills with whole wall pieces, leaving a little extra open ground inside

### The Moat

- A trench with the ground lowered 8 meters, which has water in it where its floor ends up below sea level - dug as deep as the game lets ground be dug, so players can't dig it any deeper
- Narrower than the drawbridge's span, and narrow enough that archers on the walls can see down into it to shoot the monsters in it
- No way out: sheer sides, so a monster that falls in is trapped for the archers, and a player who falls in builds or digs their way out
- Where the ground outside lies lower than the city, like by the sea, the moat's outer side is only as high as that ground, and where it lies lower than the moat's floor, the moat opens straight out onto it
- A strip of ground between the foot of the walls and the moat, set with sharp stakes pointing outward
- ✅An invisible barrier keeps out the Vikings, the Dvergr and the traveling Vikings' animals - they can't walk in or be pushed in, under a raised drawbridge too, where it would crush them as it comes down. Players and monsters pass it
- ✅One of them that ends up down in the moat anyway is lifted out onto the ground past its outer side
- ✅Loot that falls into the moat is left there and despawns after an hour, as outside a base, since no Viking goes in after it. A Viking who dies at its edge drops their things on the bank (see [How a City Is Built](LOGIC.md#how-a-city-is-built) in LOGIC.md)

### The Farms

- 2 farms, one just outside each of the first two gates, each with a stone path running straight out from its gate's road and dirt paths across the rest
- A farm starts at the city's height by the moat, and where the ground farther out lies higher or lower, it steps up or down in terraces, each its fields and buildings flat across it, with a ramp between them (see [Cities](LOGIC.md#cities))
- Each farm has:
  - Onions: three 23x23 fields, 1,587 plants - about 540 onions a day from both farms past those replanted, for the 473 the city eats
  - Barley: a 21x21 field, 441 plants - about 273 barley a day from both farms past what's replanted, for the 230 the city grinds
  - Flax: a 5x10 field for now, to be tuned in play
  - A lox pen, if there's still room after the fields (no hens) - its lox are the city's livestock, tamed as they spawn like a farm's (see [Farms](LOGIC.md#farms-1) and [Livestock](LOGIC.md#livestock) in LOGIC.md)
  - An apiary of 8 beehives, for the Brewery's mead
  - 5 windmills, spread out so another windmill blocks the wind around their sails from one direction at most, without going out past the fields (see [Cities](LOGIC.md#cities))
  - A farmhouse closer to the gate, not in the way of the road out, with its forge and chests (see [Buildings](#buildings))
  - 2 carts, which the Farm Guards look after
  - 1 signpost, with a name from the villages' sign list - never one of the villages the hub's portals lead to
  - A roundpole fence along the moat's far side, from just past the gate's drawbridge out each way as far as its farthest field or pen
- The harvests count the extra crops the Farmers' Farming skill brings, about 24%

### Portal Hub

- 4 portals, each to a newly generated village in the Meadows, the Black Forest, the Swamp and the Mountains, found or made the way an Ashlands village's portal home finds its village
- Each portal is named after the city and its number, leading nowhere, until its village is found - all 4 found and joined a few seconds apart once the city is built, then each village set up in turn while the game is quiet, run until its paths, pieces and Vikings are all in and its crafting stations are put up, the same way as an Ashlands or Deep North village's portal home (see [The Portal Hub](LOGIC.md#the-portal-hub) and [Portals Home](LOGIC.md#portals-home) in LOGIC.md)
- A portal's village goes on your map only once you walk through the portal, or get there any other way - not as it's set up in the background while you're in the city (see [Village Names](LOGIC.md#village-names) in LOGIC.md)
- The hub's blueprint has no signs on its portals: the mod puts a sign on each portal's frame naming the village on the other side, the way it does for an Ashlands or Deep North village's portal home (see [Portals Home](LOGIC.md#portals-home) in LOGIC.md), and a sign on the village's portal naming the city

### Name and Colors

- A city takes a name from a list of its own, unique in the world, like Whiterun or Grimstad (see [City Names](NAMES.md#city-names) in NAMES.md)
- ✅([The People](LOGIC.md#the-people) in LOGIC.md) A city named Arendelle as it's built has Elsa as its NPC Jarl, married to Honeymaren, and Anna and Kristoff married to each other. One of Anna and Kristoff is a Baker, Brewer, Chef, Merchant, Smith or Weaver and the other any marriage candidate, and they share the shop's house. No one else there is given their 4 names, so once one dies, the Viking who replaces them has another name
- Each city gets a color scheme no other city in the world has, at random, until all 6 are taken: red, blue, green, yellow, orange (yellow capes) or purple (half red and half blue capes)
- A city named Arendelle is always green, and when one of the world's cities is named Arendelle, no other city is green (see [Cities](LOGIC.md#cities) in LOGIC.md)
- [Name and Colors](CITIES.md#name-and-colors) in CITIES.md has what a city's color goes on

### Kept From Villages

- The city's rings: a player base - no random spawns inside, nothing despawns but what lies down in the moat, base value for raids - and the V key to show them. No monster spawns inside the walls
- The carts: 2 on each farm, looked after by the Farm Guards
- Signs: 1 signpost on each farm
- ✅Boats: a city by the sea has a boat moored at a dock, as a village by the sea does, and its quests set out by boat from it the way a village's do, the road reaching the sea within 120 meters of the moat (see [Boats](LOGIC.md#boats) in LOGIC.md and [Sailing From the Village](QUESTS.md#sailing-from-the-village) in QUESTS.md), going out through a gate to reach the shore

## Population

The city has 61 Vikings, as many as its professions take.

| Profession | Kind | How many | Home |
| --- | --- | --- | --- |
| Jarl | PC or NPC, 50% each | 1 | Jarl's house, married |
| Watch | PC | 24, 6 to a shift | Barracks |
| Hunter | PC | 10 | Barracks, or a spouse's house |
| Adventurer | PC | 7 | Barracks last, else a tavern, or a spouse's house |
| Woodcutter | PC | 1 | Barracks |
| Farm Guard | PC | 2 | Barracks, or a spouse's house |
| Forager | PC | 1 | Barracks |
| Forager | NPC | 2 | A tavern, or a spouse's house |
| Farmer | NPC | 4, 2 to each farm | A tavern, or a spouse's house |
| Maintenance Worker | NPC | 1 | A tavern, or a spouse's house |
| Tavernkeeper | NPC | 2, 1 to each tavern | Their tavern |
| Baker, Brewer, Chef, Merchant, Smith, Weaver | NPC | 1 each | Their shop's house, married |

That's 45 PC Vikings, 15 NPC Vikings and the Jarl. The Jarl a city starts with always has a surname (a leader's byname).

## Homes and Beds

[Homes and Beds](CITIES.md#homes-and-beds) in CITIES.md has who sleeps where. This is how many beds that takes.

### How Many Barracks Beds

At most, 33 PC Vikings sleep in the barracks at once:

| Hours | Asleep in the barracks |
| --- | --- |
| 22:00-23:30 | Morning watch 6 + Day watch 6 + the other 21 PC Vikings = 33 |
| 23:30-0:00 | Day watch 6 + the other 21 = 27 |
| 0:00-5:00 | Day watch 6 + Afternoon watch 6 + the other 21 = 33 |
| 9:30-15:30 | Night watch 6 |
| 15:30-17:30 | Night watch 6 + Morning watch 6 = 12 |

The other 21 are the Hunters, Adventurers, the Woodcutter, the Farm Guards and the PC Forager. Each PC Viking married into a house is one fewer, up to 7, and each Adventurer away on a quest one fewer. The barracks has 36 beds, so it fits everyone.

### How Many Tavern Beds

The taverns have 12 shared beds, besides the Tavernkeepers' own. These may want one:

| Who | At most |
| --- | --- |
| The 4 Farmers, the 2 NPC Foragers and the Maintenance Worker | 7 |
| A Wandering Trader from the Plains and their 2 guards | 3 |
| A traveler | 1 |

Each of those NPC Vikings married into a house is one fewer. A Dvergr guest sleeps on a chair rather than in a bed. At most 11 beds are taken at once, leaving at least 1 for a player to rent. Each more a player rents on a night with every guest in leaves one Viking or guest sleeping on a chair or the floor.

## Professions

The professions whose work goes by a Plains city's food, farms and quests, and the Watch's posts. The rest are in [Professions](CITIES.md#professions) in CITIES.md, and the beds, stations and chests they all use are in [Buildings](#buildings).

### Watch

[Watch](CITIES.md#watch) in CITIES.md has their shifts.

- 24 Watch, 6 to a shift, so 12 are on watch at any hour
- Roles, for the 12 on watch: a lookout in each tower (4), 2 lookouts at each gate, and 2 patrolling the walls and 2 patrolling the city's streets - with 3 gates, one of each patrol guards the third gate, and with 4, the other two guard the fourth, leaving no patrols

### Adventurer

PC. Can be married; sleeps in the barracks, a tavern or their spouse's house (see [Homes and Beds](#homes-and-beds)).

- Work is questing:
  - Hunt fulings for black metal scrap, bringing home some wild barley too
  - Mine ore
  - Mine stone
  - Raid frost caves for coins - taking a lox cape from the Weaver Shop and leaving their linen cape there. With no way to keep warm in the city, they raid for coins elsewhere until there is (see [Keeping Warm](#keeping-warm))
  - Raid sunken crypts for iron scrap
  - Raid burial chambers for yellow mushrooms
  - ✅Go along with the Merchant on every quest they go on, buying or selling - the Merchant's spouse first, when they're an Adventurer (see [Who Goes](QUESTS.md#who-goes) in QUESTS.md)
  - ✅Hunt greydwarfs or greylings for resin, whichever brings home the most, unless the Woodcutters would bring more from trees (see [How a Quest Is Picked](QUESTS.md#how-a-quest-is-picked) in QUESTS.md)
  - With no quest, their work time is free time, and they may take up another profession for the day
- ✅**When food is very low**, the Adventurers put food first: they take up Hunter or Farmer for the day - Hunter when the city is shortest of lox or deer meat, Farmer when it's shortest of onions or barley and the fields have a quarter ready to harvest or plant - and then go only on that profession's quests. As Hunters they go on the city's hunt quests with the Hunters, and help in the fields and with the Maintenance Worker's chores until one sets out (see [Who Goes](QUESTS.md#who-goes) in QUESTS.md). One still goes along to buy barley or trade for food, the Merchant's spouse when they're an Adventurer. They still raid for coins too while the city has less than it keeps for spice (see [Buying Spice](QUESTS.md#buying-spice) in QUESTS.md). One with neither to do goes on their own quests, and an Adventurer already out on a quest isn't called back
- ✅On the [Harvest Festival](EVENTS.md#harvest-festival)'s morning, one for each [Farmer](#farmer) takes up Farmer for the day and helps with the onions and barley until they're done or it's noon
- Back from a quest: store the loot, repair their gear, swap the lox cape back for their linen cape at the Weaver Shop, and go on another quest when there's time for one that day (hunting greydwarfs for resin, say) - otherwise the rest of the day is free time
- They gather at the tavern and sleep only when they're back from their quest

### Farm Guard

PC. Sleeps in the barracks, or their spouse's house.

- Works 7:00-17:00, starting an hour after the Farmers
- Leaves the work that uses the Farming skill (harvesting) to the Farmers, and does the work that doesn't (planting, slaughtering), until they work late
- ✅Works late while a Farmer of their farm does, with no gate guard going out with them. Working late, they guard those Farmers: they harvest with the spare scythe and plant near them, and go after any enemy near them ahead of the fields (see [Tend the Fields](JOBS.md#tend-the-fields) in JOBS.md)
- ✅Tends the fields in their work time ahead of putting away loot and their other chores, leaving the loot lying about to others, as the Farmers do
- ✅Works their home farm first, with seeds from its own Farmhouse, one Farm Guard to each farm, and goes over to the other farm only once theirs has nothing left to plant (see [Tend the Fields](JOBS.md#tend-the-fields) in JOBS.md)
- ✅In their work time, goes after an enemy keeping a Farmer waiting at the gate (see [Wait at the Gate](JOBS.md#wait-at-the-gate) in JOBS.md)
- Uses Yagluth's power for a Farmer beside them in the fields whose power from the gate guards has worn off (see [Farmer](#farmer))
- Looks after the farms' carts
- ✅Keeps a cultivator from the Farmhouse's chest in their pack through their work time, and puts it back when it ends (see [Tend the Fields](JOBS.md#tend-the-fields) in JOBS.md)
- Fights - retreating into the city from monsters too dangerous for them
- In their work time, goes after a monster hitting a piece of the city - a windmill out on a farm, say - from anywhere in the city (see [Picking Fights](LOGIC.md#picking-fights) in LOGIC.md)

### Hunter

PC. Sleeps in the barracks, or their spouse's house.

- With enough lox and deer meat in the city (see [Chef](#chef)), they take up another needed profession for the day - Forager, Farmer, Woodcutter or Maintenance Worker - and only with none needed is their work time free time (see [Free Time](CITIES.md#free-time) in CITIES.md)
- They never hunt wild lox, or anything else wild, past the city's ground - while the city needs lox or deer meat, they go on hunt quests instead (see [How a Quest Is Picked](QUESTS.md#how-a-quest-is-picked))
- When it needs both, they split between a hunt for lox in the Plains and one for deer, by how short the city is of each (see [Who Goes](QUESTS.md#who-goes))
- A hunt quest comes home after the last kill. A Plains hunt brings home feathers too
- When the Weaver is short of lox pelts for lox capes, hunters go on a quest to hunt lox in the Plains
- When the Brewer is short of bloodbags for medium healing mead bases, hunters go on a quest to hunt leeches in the Swamp
- When the Brewer is short of neck tails for poison resistance mead bases, 3 hunters go on a quest to hunt necks in the Meadows
- They stock the chests when they're back

### Forager

2 NPC Foragers, who can be married and sleep in a tavern or their spouse's house, and 1 PC Forager, who sleeps in the barracks.

- ✅The PC Forager goes to the Plains for cloudberries first, and the NPC Foragers to the Meadows for dandelions and raspberries (see [Who Goes](QUESTS.md#who-goes) in QUESTS.md)
- ✅Each fills in on the other's trips when they're short of someone. When nothing is needed, the PC Forager takes up another needed profession for the day (see [Free Time](CITIES.md#free-time) in CITIES.md), and the NPC Foragers' work time is free time
- When the Brewer is short of thistle for poison resistance mead bases, 2 Foragers go on a quest to the Black Forest for it
- With the Bakery's cloudberry chest full, the PC Forager needn't forage for cloudberries
- They leave the beehives to the Brewer. While the Brewer is dead or standing in for another profession, they take the honey ahead of their other work, as soon as a hive holds 3, one short of full (see [Forage](JOBS.md#forage) in JOBS.md)
- ✅They go on a quest to find bees when a beehive was destroyed and needs building back
- ✅They pick nothing wild at home, in the city or on its farms - each plant comes from a forage quest, sent while the chests keeping it have room for more (see [How a Quest Is Picked](QUESTS.md#how-a-quest-is-picked))

### Baker

NPC. Stays in the city and farm, is married, sleeps in the Bakery's house.

- Wakes up at 5:00 (fixed)
- With the bread chest full, counting what's on its way to it, or without the barley it takes, they mind the shop (see [Free Time](CITIES.md#free-time) in CITIES.md). The food is still delivered at the end of the shift
- Work:
  - Grind the barley at the farm's windmills and carry the flour to the barley flour chest, a farm's windmills in one round - right after cooking when there's too little flour for a bread dough (see [Grind and Spin](JOBS.md#grind-and-spin) in JOBS.md)
  - Bake bread, making the dough up to 10 at a time, also while the oven bakes (see [Cook a Meal](JOBS.md#cook-a-meal) in JOBS.md) - putting nothing in the oven near the end of the shift that wouldn't be done before it ends
  - Get lox meat from the Chef - the Chef cooks lox meat first, so gets first pick of it
  - End of shift, and whenever the bread chest fills: deliver food, leaving the end of shift to the Maintenance Worker while they're at work
  - ✅Deliver cloudberries with the food, keeping back 100 for the feasts (see [Deliver Food and Mead](JOBS.md#deliver-food-and-mead) in JOBS.md)
  - ✅Bake lox meat pies, and make Plains feasts from them with bread, cloudberries and spice. The Maintenance Worker sets them out (see [Set Out the Feasts](JOBS.md#set-out-the-feasts) in JOBS.md)
- ✅Works late while the city is low on food and there's still baking to do, skipping free time, the tavern and sleep (see [The People](LOGIC.md#the-people) in LOGIC.md)
- Jobs: Mind the Shop, Cook, Cook a Meal, Fuel the Oven, Grind and Spin, Deliver Food
- With the food chests full, they still go to the farm to grind barley, until the barley flour chest is full too - then they stop going

### Brewer

NPC. Stays in the city and farm, is married, sleeps in the Brewery's house.

- With enough mead (the Brewery's mead chest full, counting what's brewing), or without what it takes (honey, say), they mind the shop (see [Free Time](CITIES.md#free-time) in CITIES.md)
- Work:
  - ✅Get cloudberries from the Bakery - only what the Baker can spare, leaving a day of the feasts' cloudberries (see [Brew](JOBS.md#brew) in JOBS.md)
  - Brew meads
  - Take the honey from the Brewery's beehives and the farms' apiaries about once a day, once they hold a honey each on average or the honey runs low, and ahead of the rest of their work once a hive holds 3, one short of full (see [Brew](JOBS.md#brew) in JOBS.md)
  - End of shift, and whenever the mead chest fills: deliver mead - all but the poison resistance mead, which stays in the Brewery for Vikings going on quests
- Fermenters: mead takes 1.33 days to mature, so it's brewed on a 2-day rotation - set to ferment on day 1, taken out on day 2. The Brewery has 4 fermenters; a new city starts with 2 brewing medium healing mead and 2 medium stamina mead, one of each at 0 seconds and the other at 1,800 seconds
- The Brewer keeps the fermenters alternating - 2 done one day, the other 2 the next - and waits to use a free fermenter when starting it then would break the pattern
- The Brewer only uses the Brewery's fermenters - the taverns' are for decoration
- A full chest means its ingredients aren't gathered - with the honey chest full, no one takes the hives' honey

### Chef

NPC. Stays in the city and farm, is married, sleeps in the Cookhouse's house.

- Wakes up at 5:00 (fixed)
- With the onion soup, cooked lox meat and cooked deer meat chests full (the deer meat only up to its stockpile while the city eats feasts, see [Food](#food)), counting what's on its way to them, or without what it takes (onions, lox meat, deer meat), they mind the shop (see [Free Time](CITIES.md#free-time) in CITIES.md). The food is still delivered at the end of the shift
- Work:
  - Cook lox and deer meat, whichever the city has less of cooked first, putting on none near the end of the shift that wouldn't be done before it ends
  - Go to the farm for onions and lox meat - ahead of the cooking once the Cookhouse runs short of either
  - Make onion soup, up to 10 at a time, while the meat cooks, and ahead of cooking more while the city has fewer days of soup than of cooked meat (see [Cook a Meal](JOBS.md#cook-a-meal) in JOBS.md)
  - End of shift, and whenever the onion soup, cooked lox meat or cooked deer meat fills its chest: deliver food, leaving the end of shift to the Maintenance Worker while they're at work. ✅While the city is low on food, the pantry's backup food goes along
- ✅Works late while the city is low on food and there's still cooking to do, skipping free time, the tavern and sleep (see [The People](LOGIC.md#the-people) in LOGIC.md)
- With the food chests full, they still go to the farm for onions and lox meat, until the onion and lox meat chests are full too - then they stop going
- However much food is made, its ingredients are gathered until their own chests are full - onions, barley, cloudberries and lox meat

### Farmer

NPC. Stays in the city and farm, can be married, sleeps in a tavern or their spouse's house.

- Wakes up at 5:00 (fixed)
- Harvests the day's quarter however much food the city has, so once the Bakery's barley flour chest is full, barley piles up in the Farmhouse's barley chests until they're full too
- A Farmer who hasn't finished the day's plots skips free time, the tavern and sleep until they're done, stopping to eat when they're hurt or their foods won't last until dawn (see [Tend the Fields](JOBS.md#tend-the-fields) in JOBS.md). At night, one of the nearest gate's 2 guards goes out with them, guarding them while they work, and comes back in with them, while the other always stays on watch at the gate
- Waiting at the gate for it to open at 6:00, gets Yagluth's power from a gate guard on watch within its reach, so they set out under it. Once it wears off with work in the fields that uses the Farming skill still to do, a Farm Guard beside them uses it again
- Does the work that takes the Farming skill (harvesting) first, and with nothing left to harvest, helps the Farm Guards with the planting while there's still some to do
- ✅A Viking who took up Farmer for the day (see [Free Time](CITIES.md#free-time) in CITIES.md) leaves the harvest to the Farmers until their work time is half over, at 11:30, planting and slaughtering in the meantime, and harvests as well after that (see [Tend the Fields](JOBS.md#tend-the-fields) in JOBS.md)
- ✅Puts the fields first in their work time: waiting at the gate while an enemy is near their farm, then tending the fields, ahead of putting away loot and their other chores. They leave the loot lying about to others, so their packs keep room for what they plant with (see [Tend the Fields](JOBS.md#tend-the-fields) in JOBS.md)
- ✅Works their home farm first, the one outside the gate they wait at in the morning, two Farmers to each farm, with seeds from its own Farmhouse, and goes over to the other farm only once theirs has nothing left to harvest or plant (see [Tend the Fields](JOBS.md#tend-the-fields) in JOBS.md)
- ✅Kept inside the walls by an enemy near their own farm or its gate, waits at the gate while the Farm Guards, those who took up Farmer for the day, every Adventurer at home and every Viking picked for a quest waiting to set out or held at home go out after it - only those with a bow against one that throws Vikings far, like a lox (see [Wait at the Gate](JOBS.md#wait-at-the-gate) in JOBS.md)
- ✅Harvests with a scythe from the Farmhouse's chest, each swing harvesting every crop ready around where it lands, the way a player's does, and picks by hand only what a swing misses or when no scythe can be had (see [Tend the Fields](JOBS.md#tend-the-fields) in JOBS.md)
- ✅Keeps their cultivator and scythe in their pack through their work time, and puts them back when it ends (see [Tend the Fields](JOBS.md#tend-the-fields) in JOBS.md)
- Grinds barley (but doesn't spin)
- Tends the fields of onions, barley and flax:
  - Crops grow on a rotation: barley, onions and flax take 2.78 days to grow, so each field runs a 4-day cycle - growing days 1-3, harvested day 4
  - A new city's crops are planted a quarter at each stage: 0 seconds, 1,800 seconds, 3,600 seconds and grown already, ready to harvest. A city built on a world's first day plants the 3,600-second quarter as the world's clock started, so it ripens later on the second day
  - The Farmers only work the quarter that's ready - harvesting it, then planting it again - one quarter a day
  - ✅([Tend the Fields](JOBS.md#tend-the-fields) in JOBS.md) Empty spots outside the day's quarter are planted again right away, after the day's quarter, while what's ripe there mostly waits for its own day
  - ✅([Farms](LOGIC.md#farms) in LOGIC.md) A city left with the day's quarter part done, and no one near it for days, comes back to that quarter rather than skipping it for a whole round
  - When the city is low on food, they also harvest barley that's ready in the quarters beside the one they're working that day. Once food isn't low, they leave ready barley in other quarters for its own day again
  - Each quarter of onions is planted with enough onions left to seed that the field keeps itself going
  - Harvesting (Farmers) and planting (Farm Guards and Farmers) happen as early in the day as they can
  - ✅([Tend the Fields](JOBS.md#tend-the-fields) in JOBS.md) The flax comes last on each farm, once the onions and barley there are done, and no one works late for it - though the [Weaver](#weaver), out at the gate as it opens on a day the flax is ready, usually harvests and plants it at the start of the day, leaving the Farmers nothing to do there
  - ✅On the [Harvest Festival](EVENTS.md#harvest-festival)'s day they still harvest and plant the onions and barley in the morning, leaving the flax, with an Adventurer helping each, and take the rest of the day off once those are done or at noon
- Pets the lox
- Slaughters lox, only while the city still needs lox meat
- At the end of the shift, takes what the livestock drops other than meat into the city - lox pelts to the Smithy, trophies to the Storage Hall
- ✅The city keeps the tools its Farmhouses start with: while it has fewer of one, lost or never made, its goal is making another, which the Smith crafts and takes out to the Farmhouse short of it (see [Work Toward the Goal](JOBS.md#work-toward-the-goal) in JOBS.md)

### Weaver

NPC. Stays in the city and farm, is married, sleeps in the Weaver Shop's house.

- Wakes up at 5:00 (fixed), and on a day the flax is ready waits at the gate to harvest it as the gates open
- Work: Mind the Shop, spin flax (but not grind) until the shop's linen thread chests are full, harvest the fields' flax and plant it again, get flax from the Farmhouse's chest, craft Celebratory Caps, craft lox capes, craft linen capes, craft Midsummer Crowns
- ✅Takes a scythe and a cultivator from the Farmhouse each time they tend the flax, and puts them back after (see [Tend the Fields](JOBS.md#tend-the-fields) in JOBS.md)
- **Craft lox capes** - when the Weaver Shop has fewer lox capes than Adventurers. Short of lox pelts, it sends the Hunters on a quest to hunt lox
- ✅**Craft linen capes** - when the Weaver Shop has fewer than 2, after everything else they craft and only from what the city's goal leaves. Every Viking arrives in one, so the spares are for one who has lost theirs (see [Swap Capes](JOBS.md#swap-capes) in JOBS.md)
- ✅**Craft Midsummer Crowns** - when the Jarl's wardrobe has fewer than 2, or fewer than 3 while the Jarl has no crown, so the 2 for a wedding stay there. The Vikings can craft them though the game has turned off the recipe: 10 dandelions at a workbench, from the Brewery's dandelions

## Food

[Keep Their Foods Up](JOBS.md#keep-their-foods-up) in JOBS.md has the diets and food levels as built.

- PC Vikings eat 3 foods in the morning - onion soup, cooked lox meat and a serving of a Plains feast - and each again once it's 60% worn off (40% left)
- ✅The feasts are set out on the tables of the barracks and the taverns, 9 at a time, and each feeds 10 Vikings (see [Eat From a Feast](JOBS.md#eat-from-a-feast) in JOBS.md). They're for the city's Vikings, so players can't eat them, while a feast a player sets down works as usual
- ✅The Mountains feast on the Jarl's table is only for show
- ✅With under a day of feasts left and no spice to make more, the city goes on the deer diet: PC Vikings eat cooked deer meat in place of the feasts. It goes back once it holds 3 days of feasts, counting those its spice will make. The Cookhouse's pantry keeps 5 cooked deer meat for each of them until then
- ✅PC Vikings also eat the Misthare Supreme, Honey Glazed Chicken and Meat Platters the city buys from a Dvergr envoy, ahead of their own foods while there are any, however much food the city has - the taverns, the barracks and every misc chest keep up to 20 of each (see [Dvergr Envoys in a City](TRADER.md#dvergr-envoys-in-a-city) in TRADER.md)
- ✅NPC Vikings eat 3 - onion soup, bread and cloudberries - the same way. The Farmers eat the PC Vikings' diet, since they work out in the fields among the dangers there
- ✅PC Vikings eat cloudberries only to fill a place none of their own foods can fill
- ✅The city's food level counts its meals without the cloudberries
- ✅In a raid, a Viking low on a food eats it right away if they carry it, even in a fight (see [Defend the City](JOBS.md#defend-the-city) in JOBS.md)
- ✅While the city is low on food, those on the PC Vikings' diet also eat its backup food - any food without a chest of its own, like cooked boar meat or a trader's sausages - the most health first. The Cookhouse's pantry keeps it, and the Chef's deliveries carry it to the households (see [Deliver Food and Mead](JOBS.md#deliver-food-and-mead) in JOBS.md)
- ✅When the city holds less barley than its fields need to replant every barley spot, every grain goes back into the fields and the windmills grind none. Then the Merchant and an Adventurer buy the rest at a Plains village, even while food is low (see [Buying Barley](QUESTS.md#buying-barley) in QUESTS.md)
- ✅When the city is low on food, all NPC Vikings but the Farmers put the PC Vikings first: they leave the onion soup for them. With no food left for the PC Vikings, they skip their meals
- Each Viking starts out having just eaten their own diet's foods - a PC Viking or a Farmer onion soup, cooked lox meat and cooked deer meat, any other NPC Viking onion soup, bread and cloudberries - and carrying 5-6 more of them, in place of the Plains Vikings' starting food (see [Starting Food](PROGRESSION.md#starting-food) in PROGRESSION.md)
- ✅The barracks' 5 food chests, each tavern's food chest and each house's misc chest start with 3 days of food and mead for the Vikings who live there, and the Cookhouse's and Bakery's chests of food with 3 days more for everyone outside the barracks - far short of full, so the Chef and Baker have cooking to do from the start. The Bakery starts with 3 days of feasts besides, so a new city has enough food

## Gates

"Open the gates" means lowering the Timber Drawbridge and opening the 2 Darkwood Gates; "close the gates" means closing the 2 Darkwood Gates and raising the drawbridge. The city has 2 to 4 gates, and they all open and close together - except at night outside a raid, when only the gate someone waves at opens, and in a raid, when only the gate nearest each Viking still outside stays open.

- ✅Every piece of a gate opens and closes together, its 2 Darkwood Gates swinging into the city side by side (see [Gates](LOGIC.md#gates) in LOGIC.md)
- ✅A city starts with its gates open by day or shut at night once it's built. After that, the gates never open or close on their own - a gate guard walks to their gate and reaches out to it: for all the gates at 6:00, at nightfall and for a raid, and at night for only their own when someone waves or asks. No other Viking touches the gates, and a closed gate is a wall to them (see [Gates](LOGIC.md#gates) in LOGIC.md and [Keep the City's Watch](JOBS.md#keep-the-citys-watch) in JOBS.md)
- ✅No hotkey opens or closes the gates, by day or night - a player can't use a Darkwood Gate or drawbridge of the gates, which shows only its name: a player who wants them opened waves or talks to a gate guard
- ✅Quests that leave by the road wait for the gates to open in the morning (see [Coming Home](QUESTS.md#coming-home) in QUESTS.md)
- ✅Quests through a portal inside the walls don't wait for the gates, or for enemies near them. They can leave from 5:00, once everyone going is up and has done their wake-up (see [How a Quest Is Picked](QUESTS.md#how-a-quest-is-picked) in QUESTS.md)
- The gates open at 6:00 and close at nightfall, whoever is still out. At night a gate opens only when someone waves at it or a player asks its guard, only that gate, and it closes once they're through. While an enemy is near a gate, it opens only for players and a Viking coming in ahead of the enemy, and Vikings heading out wait inside (see [Gates](LOGIC.md#gates) in LOGIC.md)
- At night, one of each gate's 2 guards stays by the gate and the other stands on the wall above it, watching for anyone outside who needs letting in. When someone outside waves, the one on the wall calls down "[Name], open the gates!", naming the guard below
- ✅With a player, a Viking or a guest standing on the drawbridge, the gates neither open nor close, and while one stands where the raised drawbridge would come down, they stay shut. At a player on the drawbridge, a guard shouts "In or out, make up your mind!" every so often, and the other guard now and then remarks "My cat does the same thing." or "My dog does the same thing."
- ✅A Viking shut out at night - a quest coming home, a Farmer working late coming in, or a guest - stands outside the nearest guarded gate past the moat, or beside its drawbridge when shut out on the strip of stakes between the walls and the moat, shouts and waves, and the night watch opens that gate. Guests who come together, like a Dvergr envoy, have one of them wave for all, and the gate stays open until they're through. A Farmer working late, or the guard going out with them, waves from inside to be let out (see [Gates](LOGIC.md#gates) in LOGIC.md and [Speech](DIALOG.md#speech) in DIALOG.md)
- A player coming to the gate from outside at night hears the guard on the wall shout "Greetings, traveler! Wave if you want us to let you enter the city." - or, from a guard who knows them, "Welcome back, [name]! Wave if you want us to let you enter again." The player has to use the wave emote

## Defense

### Combat

- ✅When the city is attacked outside a raid, each enemy draws only as many PC Vikings as it takes to fight it, while the rest carry on. The gate guards on watch are the first to take on an enemy outside the walls - the tower guards and everyone else leave it to them, joining only when there are too few gate guards near it (see [Picking Fights](LOGIC.md#picking-fights) in LOGIC.md). Those on the walls prefer to stay on them, Adventurers go to the gate guards, and only when 5 or fewer are left fighting, too few for the enemies they're up against, is the whole city called up
- ✅At night, outside a raid, the Vikings don't fight outside the walls: those inside leave the monsters out there to the guards on watch up on the walls, who shoot those that come near, moving along the walls for a clear shot (see [Keep the City's Watch](JOBS.md#keep-the-citys-watch) in JOBS.md), and one caught outside, PC or NPC, runs for the gates, waving as they come, and the gate closes behind them. With an enemy keeping a gate shut they run for another, and they only fight when they can't get away (see [Picking Fights](LOGIC.md#picking-fights) in LOGIC.md)
- ✅NPC Vikings on the farms run into the city. Inside, they're alert but carry on with their work, and only run and hide once an enemy is inside the walls or hurts them from outside (see [Shelter](JOBS.md#shelter) in JOBS.md). A Farmer with work left in the fields waits inside their own gate until no enemy is near their farm, then goes back out (see [Wait at the Gate](JOBS.md#wait-at-the-gate) in JOBS.md)
- ✅Outside a raid, an enemy that's a threat near the city brings the Adventurers to the gate guards, but one idling out on the farms, not inside the walls, is left to those clearing the way for the Farmers and quests (see [Defend the City](JOBS.md#defend-the-city) in JOBS.md)
- ✅Sleeping Vikings stay asleep through a fight - once 5 or fewer PC Vikings are awake and in the fight, and that's fewer than the enemies they're fighting take, they shout and wake everyone, and each Viking woken, PC or NPC, shouts to wake others. A lone enemy that takes one Viking to fight, like a fuling, never wakes the city, even with only one fighting it, and neither does an enemy outside the walls at night
- ✅Vikings with bows shoot monsters outside the city wall - never through the walls, never hitting the walls' pieces, and picking off monsters trapped in the moat

### Hazards

- ✅Vikings, the Dvergr and the traveling Vikings' animals can't walk or be pushed into the moat (see [The Moat](#the-moat))
- ✅Vikings keep clear of sharp stakes, Dvergr sharp stakes and Ashwood stakewalls, though they can still be pushed into them

### Raids

- ✅The raids of the city's biome can come for a player in it, whatever the player's own progress (see [Raids](LOGIC.md#raids) in LOGIC.md)
- ✅A raid that reaches any of a city's ground grows to cover all of it, walls, moat and farms. You're in the raid anywhere in the city, and the map's circle shows it. Villages near the city are caught in it only as far as it reached before it grew (see [Raids](LOGIC.md#raids) in LOGIC.md)
- ✅All Vikings outside the city drop their work and run inside. The gate guards close every gate but the one nearest each Viking still outside, and that one once they're in (see [Gates](LOGIC.md#gates) in LOGIC.md). The PC Vikings shout, and every Viking wakes up
- No monster spawns inside the walls
- ✅The gate guards, 3 Adventurers and any Dvergr support mages hold the gate (see [Defend the City](JOBS.md#defend-the-city) in JOBS.md, and [In a City](EVENTS.md#in-a-city-2) in EVENTS.md for the Dvergr). Everyone else who fights - PC Vikings, Dvergr mages and rogues, Dvergr Vikings, traveling Vikings and the Wandering Trader's guards - goes up on the walls to shoot: shooting from the side nearest the outside, moving along the side nearest the city, and never standing in the way of those moving. Valkyries fight from the air, out of reach of everything but fliers, and once badly hurt rest on a roof inside the walls until they're healed, fighting only what comes in through the gates (see [Defending a City](LOGIC.md#defending-a-city) in LOGIC.md)
- ✅An NPC Viking named Elsa goes up on the walls and casts Icebolt at the enemy
- ✅A Viking who runs out of arrows runs to the barracks for more - the best they can take, then practice arrows - or, with none there or an enemy inside the walls on the way, to the nearest other chest with some. With none in any chest, they craft wood arrows at the Smithy's workbench. With nothing to take or craft, they go to the gate. Once every archer is out of arrows, the drawbridge is lowered, the gates opened, and the Vikings go out to fight
- ✅Dvergr mages don't cast Fireball or Clusterbomb where it would hit the farms, fields or pens. They may cast a Fireball that doesn't explode when it hits the ground, doing damage only on a direct hit
- ✅Dvergr mages can cast Mistile at an enemy 1-50 meters away. Mistiles chase the enemy - from the gate, they fly over the gate and walls to them
- ✅The valkyries of the Valkyries Drake Raid Assist never come to a drake raid on a city (see [Valkyries Drake Raid Assist](EVENTS.md#valkyries-drake-raid-assist) in EVENTS.md)
- ✅A raid with fliers has the NPC Vikings run to the barracks and hide there, upstairs as well as down, shutting its doors behind them, and the sleeping watch shift wakes up and goes to the walls or a gate. The Adventurers, Elsa (an NPC Viking), traveling Vikings and the Wandering Trader's guards stay inside the city too rather than going to the gates, guarding the barracks and shooting the fliers, and the Dvergr envoy - mages, rogues and Dvergr Vikings - clusters together in the plaza. Until the barracks is built, the NPC Vikings hide in the houses instead and those guarding them guard the houses

## Quests

[Quests](CITIES.md#quests) in CITIES.md has who goes on each quest, and how many can be out at once.

### Keeping Warm

- ✅While the city has fewer lox capes than Adventurers, counting the capes worn on quests, the Weaver sends the Hunters on a lox hunt for the pelts, so the Weaver can make lox capes (see [Mind the Shop](JOBS.md#mind-the-shop) in JOBS.md and [How a Quest Is Picked](QUESTS.md#how-a-quest-is-picked) in QUESTS.md)
- ✅The quests for lox capes go ahead of others, like frost cave raids. Only buying spice or barley, going for the spice's coins, a celebration's fireworks and, while the city is low on food, the quests that bring food home go before them
- ✅Until the city can keep warm, the Adventurers raid for coins anywhere but the frost caves
- ✅Inside the walls, weather that's only cold or freezing at night doesn't make anyone cold or freeze them, you or the city's Vikings - only weather that's cold or freezing all day still does (see [Weather](LOGIC.md#weather) in LOGIC.md). Its farms, outside the walls, still get cold and freeze

## Events

[Events](CITIES.md#events) in CITIES.md has weddings, cleaning up after a celebration, and where guests sleep.

### Traveling Viking

[In a City](EVENTS.md#in-a-city) in EVENTS.md has the details.

- ✅66% chance a day, no cooldown, rolled twice a day - up to 2 traveling Vikings, from different biomes
- ✅Traveling Vikings can come from the easier biomes too, the Meadows through the Mountains. These arrive through the portal hub's portal from their biome and leave through it, and talk about visiting the city and its Vikings and about their village on the other side of the portal, rather than about traveling from one city to the next
- ✅A valkyrie lands outside the city, and perches on its buildings and walls. A wolf stays in a farm's farmhouse, outside the walls at night, even with its Viking come through a portal, lying down on its floor and getting up to fight
- ✅The traveling Viking stays in the city and farm and sleeps in a tavern
- ✅The Jarl comes to find them and say hello, unless busy with a Dvergr envoy

### Wandering Trader

See [In a City](EVENTS.md#in-a-city-1) in EVENTS.md, [In a City](TRADER.md#in-a-city) in TRADER.md and [Wandering Traders in a City](DIALOG.md#wandering-traders-in-a-city) in DIALOG.md.

- ✅66% chance a day, 1 day cooldown, so at most one comes a day, on days in a row too
- ✅Arrives between 9 and 11 in the morning
- ✅Comes from the Plains by the road, never from a harder biome
- ✅A Wandering Trader coming to a city by the road sells twice as much food as one coming to a Plains village - twice the bread, cooked lox meat, cloudberries and barley - so the city can stock up. It carries only what's right for the Plains, so it only buys the easier biomes' goods, like raspberries, copper and silver
- ✅Half the time, when the portal hub has a joined portal to a biome easier than the Plains, the trader comes through one of them instead, each as likely - picked once for the day, so a trader held back on the road waits to come by the road - buying and selling what their own biome's traders do - so the city gets the raspberries, dandelions, honey and deer hides of the Meadows, the copper and tin of the Black Forest, and the onions, onion seeds and silver of the Mountains from them
- ✅The Merchant buys what the city is low on from it, staying in the shop and calling the trader over to strike each deal (see [Merchant](CITIES.md#merchant) in CITIES.md and [Trade With the Trader](JOBS.md#trade-with-the-trader) in JOBS.md)
- ✅The cart is left on a farm, and the trader idles in the Merchant's shop, talking with the Merchant. When Dvergr are in the shop, or arrive to talk with the Merchant, the trader leaves and idles in the plaza. A trader who came through a portal has no cart
- ✅The trader and guards spend the night in the same tavern, the plaza's when they can, and leave in the morning - through the portal they came out of, for those who came through one
- ✅The guards stay in the city and farm; the trader stays in the city. The guard of a trader who came through a portal stays with the trader, and doesn't help defend the city - when a raid comes, both leave through their portal at once
- ✅The Jarl comes to find them and say hello, unless busy with a Dvergr envoy

### Dvergr Envoy (City Edition)

See [In a City](EVENTS.md#in-a-city-2) in EVENTS.md, [Host the Dvergr Envoy](JOBS.md#host-the-dvergr-envoy) in JOBS.md and [Dvergr Envoys in a City](DIALOG.md#dvergr-envoys-in-a-city) in DIALOG.md.

- ✅10% chance a day, 6 day cooldown
- ✅Arrives in the morning, leaves in the afternoon. That morning, the Jarl waits at the gate, saying the Dvergr are expected today
- ✅Comes from the end of the road out through the first gate's farm and walks in through the gate the Jarl waits at. No monsters spawn near that road the day it comes, until it's in
- ✅2 Dvergr rogues, 4 Dvergr mages (one of them the Ambassador, at 2 stars) and 2 Dvergr Vikings. The rogues and mages are [PC Dvergr](LOGIC.md#pc-dvergr)
- ✅Each shows "(Envoy)" after their name in purple, and the Ambassador "(Ambassador)"
- ✅The same Ambassador comes back each visit - a fire, ice or support mage with the same name and look, still knowing the players they told it to - until they die, when the next envoy brings a new one (see [In a City](EVENTS.md#in-a-city-2) in EVENTS.md)
- ✅The Ambassador, who speaks for the Dvergr, talks formally where the other Dvergr chat and grumble like the game's own, and with an Elsa for Jarl, the mages keeping with her talk about the cold too (see [Dvergr Envoys in a City](DIALOG.md#dvergr-envoys-in-a-city) in DIALOG.md)
- ✅The envoy fights by the Vikings' rules - it can't be attacked with PvP off, rather than by the Dvergr's usual faction rules - and fights the monsters it comes across, as the Dvergr do anywhere
- ✅The Dvergr Vikings stroll, stay in the city and farm, talk with many Vikings, and go into the shops - not the Merchant's - to talk with the shopkeepers
- ✅The Dvergr Vikings sit in the taverns now and then
- ✅The envoy's rogues and mages open and close the city's doors as its Vikings do (see [In a City](EVENTS.md#in-a-city-2) in EVENTS.md)
- ✅Inside the walls the whole envoy carries their weapons sheathed on their backs, drawing them in a fight or all through a raid, with an enemy in sight or not - the Dvergr Vikings their weapons and shields (see [Dvergr Vikings](LOGIC.md#dvergr-vikings) in LOGIC.md), the rogues their crossbows and the mages their staves, which lose their smoke and glow while slung (see [The Dvergr](LOGIC.md#the-dvergr) in LOGIC.md)
- ✅2 rogues stroll and stay in the city, going into the shops - not the Merchant's - to talk with the shopkeepers, and sit in the taverns now and then
- ✅([Dvergr Envoys in a City](TRADER.md#dvergr-envoys-in-a-city) in TRADER.md) 2 mages talk and trade with the Merchant - the Dvergr buying the city's excess with 500-1000 coins, the city buying their carapace arrows, Misthare Supreme, Honey Glazed Chicken and Meat Platters, which the PC Vikings eat, and black marble and Yggdrasil wood, which it stocks 2 stacks of without using - all but the foods only with the coins past the 500 it keeps back for food. No jobs or quests involve the Merchant while they're there
- ✅2 mages, the Ambassador among them, sit and talk with the Jarl in the Jarl's house - the Jarl on the throne, the Ambassador across from it, the other beside them and the Jarl's spouse across from that one. No jobs or quests involve the Jarl or the Jarl's spouse while they're there - the spouse needs to be there for the discussion, so it waits a while for one on their way, and one who comes later joins in then (see [In a City](EVENTS.md#in-a-city-2) in EVENTS.md)
- ✅The Ambassador and the Jarl are together the whole visit: the Ambassador meets the Jarl at the gate and walks in with them, stays by them through a raid, and the Jarl walks them back out to the gate as the envoy leaves
- ✅The other mage keeping with the Jarl and the Jarl's spouse are together the same way, the spouse waiting beside the Jarl at the gate

### Prepare for Harvest Festival

See [Harvest Festival](EVENTS.md#harvest-festival) in EVENTS.md.

- ✅A new city starts with a 6-day cooldown on it. 10% chance a day, 6 day cooldown
- ✅Only when the city has the food for every Viking to skip their chores for a day - if it eats 25 cooked lox meat and 50 bread a day, it needs 50 cooked lox meat and 100 bread in store, to make up for the day's food that won't be made tomorrow. Nothing else would run out in a day
- ✅Only when the city has the coins for fireworks - 10, or 5 when it's low on food, and a finale of 2 more in the city's color and a thunderstone or surtling core - a surtling core of the city's own half the time when it has one, and otherwise a thunderstone
- ✅Not while a wedding event or Clean Up Celebration is on
- ✅2 or more Vikings dying calls it off, and Clean Up Celebration comes the next day
- ✅In their free time and the tavern gathering, spread out so they don't all go at once, the Vikings living in the taverns and barracks fetch a Celebratory Cap from the Weaver and a Tankard from a tavern
- ✅The Merchant and a PC Adventurer (the Merchant's spouse first, when they're an Adventurer) go to buy fireworks from Hildir. They come in the color wanted, with no crafting - colored fireworks cost 10 coins more - in the city's color half the time, besides the finale's 2. For a thunderstone finale, they go on from Hildir to Haldor for one. They're kept in the Merchant's shop until they're needed
- ✅Only quests that will be home before nightfall can start, besides buying fireworks
- ✅The Brewer, Baker and Chef stay in their shops until 17:00, even with nothing left to do, and then go to the tavern

### Harvest Festival

- ✅Only comes from Prepare for Harvest Festival, once every Viking is home from every quest
- ✅2 or more Vikings dying calls it off, and Clean Up Celebration comes the next day
- ✅No Dvergr envoy and no raid that day
- ✅Vikings in houses take a Celebratory Cap and a Tankard from their house's chest as they wake
- ✅Everyone wears a Celebratory Cap - PC Vikings switch to helmets in a fight and circlets at night - and wears a Tankard sheathed on their belt. The Jarl has the Horn of Celebration. They take up their weapons in a fight, and sheathe their Tankard again after
- ✅They gather in the taverns from 17:00 as on any evening, and stay gathered there
- ✅At 21:00 everyone goes to the plaza, and the Jarl gives a short speech. Everyone raises their Tankard through it, the Jarl too, and sheathes it after
- ✅Fireworks at 21:30 - the Jarl sets them off in the plaza's bonfire, ending with the finale, its 2 fireworks and the thunderstone or surtling core all at once
- ✅Every Viking on patrol and 1 from each gate leave their posts to celebrate from 20:00 to 22:00, going back to their posts at 22:00
- ✅They mingle in the plaza before bed, putting their usual headgear back on as they head for bed
- ✅Nobody but the Watch and the Tavernkeepers does their chores that day - and the Farmers, who harvest and plant the onions and barley until noon, with an Adventurer helping each, and the Brewer, who makes one round of the beehives in the morning
- ✅Clean Up Celebration comes the next day

## Items

### Who Keeps Each Item Stocked

[Chests](LOGIC.md#chests) in LOGIC.md has how the Vikings keep each item to its chests, and how the chests are fitted to the blueprints.

| Item | Kept in | Made or brought by |
| --- | --- | --- |
| Onions, onion seeds, barley | Farmhouse, Cookhouse | Farmers |
| Flax | Farmhouse | Farmers |
| Barley flour | Bakery | Baker and Farmers (grinding) |
| Linen thread | Weaver Shop | Weaver (spinning) |
| Cloudberries | Bakery | PC Forager |
| Dandelions, raspberries | Brewery | NPC Foragers |
| Honey | Brewery | Brewer, from the Brewery's and the farms' hives |
| Bloodbags | Brewery | Hunters (hunt leeches) |
| Yellow mushrooms | Brewery | Adventurers (raid burial chambers) |
| Thistle | Brewery | Foragers (Black Forest) |
| Neck tails | Brewery | Hunters (hunt necks) |
| Lox meat | Cookhouse | Hunters, Farm Guards (slaughter) |
| Cooked lox meat, onion soup | Cookhouse | Chef |
| Bread | Bakery | Baker |
| Mead bases, medium healing and stamina meads | Brewery, barracks, houses | Brewer |
| Poison resistance mead, up to 20 | Brewery | Brewer |
| Arrows | Barracks | Smith |
| Needles | Smithy | Hunters (the deathsquitos at lox hunts) |
| Ore, black metal scrap, iron scrap | Smithy | Adventurers |
| Metal | Smithy | Smith (smelting) |
| Coal | Smithy | Smith |
| Tools (hammers, hoes, axes, pickaxes) | Smithy | Smith |
| Farm tools (scythe, cultivators, butcher knife) | Farmhouse | Smith, through the city's goal |
| Wood | Storage Hall, shops | Woodcutters (chop trees); the Maintenance Worker stocks the shops too |
| Fine wood, core wood | Storage Hall, Smithy (up to 100 each) | Woodcutters |
| Deer hides, leather scraps, troll hides, wolf pelts, lox pelts | Smithy, up to 4 slots each | Hunters, Farmers (slaughter), Adventurers |
| Stone | Storage Hall | Adventurers (mine stone) |
| Resin | Storage Hall | Adventurers (hunt greydwarfs or greylings), Woodcutters (chop trees) |
| Feathers | Storage Hall | Hunters (Plains hunts), Adventurers (burial chambers) |
| Trophies | Storage Hall | Hunters, Farmers, Adventurers |
| Dungeon loot | Storage Hall | Adventurers |
| Tar, up to 400 | Storage Hall | Adventurers (gather tar, in a Plains city) |
| Treasure, idols, surtling cores | Shop | Adventurers |
| Queen bees | Brewery | Foragers (find bees) |
| Coins | Shop | Adventurers, Merchant (selling) |
| Dverger circlets, strength belts | On the Vikings | Merchant (Haldor) |
| Wider and deeper pockets | On the Vikings | Each Viking goes to Haldor |
| Fireworks | Shop | Merchant (Hildir) |
| Spice, up to 100 | Bakery | Merchant (the Bog Witch) |
| Thunderstone, for a show's finale | Shop | Merchant (Haldor, on the trip to Hildir) |
| Celebratory Caps | Weaver Shop, every house | Weaver |
| Tankards | Taverns, every house | Tavernkeepers |
| ✅Linen capes | Weaver Shop, on the Vikings | Weaver, beyond the one every Viking starts with |
| ✅Harvester clothes | On the Farmers, any spares in the Weaver Shop | No one - Farmers start with them, and they can't be crafted since the game has turned off their recipes |
| Lox capes | Weaver Shop | Weaver, from lox pelts the Hunters bring from the Plains |
| Midsummer Crowns | Jarl's house | Weaver, from 10 dandelions at a workbench, though the game has turned off the recipe. A wedding gives the couple crowns anyway when the Jarl is short |
| Horn of Celebration | Jarl's house | Tavernkeepers, from its recipe |

### Items With No Home

Everything the city's work brings home now has a chest of its own. Wood and stone from foraging trips go to their Storage Hall chests, and the barley from fuling raids to the Farmhouse. Anything new, like a drop no one planned for, goes in the Storage Hall's chest for everything else - but a new food goes to the Cookhouse's pantry first. ✅Quests bring home only up to 2 stacks of anything new (see [What They Bring Back](QUESTS.md#what-they-bring-back) in QUESTS.md), so it doesn't fill that chest.

The healing potions a quest takes along are the Brewer's medium healing meads, delivered to the barracks, taverns and houses and kept in the Brewery's mead chest, which stores them once every place they're delivered to is full, so they need no chest of their own. The poison resistance meads for a quest that fights creatures that poison come from the same chest.

## Buildings

What each building needs, for the blueprints. A chest's tag, like `Chest: Clothes`, is the text of the sign that marks it (see [How a City Is Built](Blueprints/README.md#how-a-city-is-built) in the Blueprints README).

"1 chest" of something means one reinforced chest's worth of slots, 24, wherever they are - a player may move things around. A chest of another size says so where it's listed, like the Farmhouse's 5x2 chests. The Vikings keep like things together, and move them into and out of their own chests. Each chest keeps only what belongs in it: what a player puts in the wrong chest - a stack of stone in the wood chest, say - the Maintenance Worker moves to the chest it belongs in, sorting across as many chests as it takes (see [Maintenance Worker](CITIES.md#maintenance-worker)).

In debug mode, pointing at one of the city's chests shows what it's for - the items it holds and how many it's stocked to.

- **Bakery**
  - 2 beds
  - A food preparation table, for bread dough, lox meat pies and Plains feasts
  - Ovens
  - Chests:
    - `Chest: Cloudberries` - 1 chest of cloudberries, from the Foragers - starts with 2 stacks
    - `Chest: Barley Flour` - 1 chest of barley flour (from barley) - starts with 2 stacks
    - ✅`Chest: Feasts` - 1 black metal chest (32 slots) with up to 29 Plains feasts, 20 lox meat pies and 100 spice - starts with 15 feasts, 3 days of them
    - `Chest: Bread` - 1 black metal chest (32 slots) of bread (barley flour) - starts with 3 days of it for the Vikings outside the barracks
    - `Chest: Wood` - 1 chest with up to 200 wood, and 10 stacks each of the bread dough and unbaked lox meat pies waiting for the ovens - starts with 50 wood
    - `Chest: Misc` - 1 chest for misc: 2 Celebratory Caps, 2 Tankards, delivered food, and 2 Serving Trays - starts with 1 spare, beside the Baker's own
    - `Chest: Raw Lox Meat` - 1 chest with up to 40 lox meat for the pies, which the Maintenance Worker brings over from the Cookhouse and the Chef leaves alone - starts with 40
- **Barracks** (2 plots) - by the gate the tavern isn't by
  - 36 shared beds (see [Homes and Beds](#homes-and-beds))
  - 4 T.W.I.G.s
  - Chests:
    - `Chest: Weapons` - 1 chest of extra weapons and trinkets
    - `Chest: Arrows` - 1 chest of arrows: ironhead, fire and every better kind
    - `Chest: Basic Arrows` - 1 chest of practice arrows: wood, flinthead and bronzehead
    - 5 chests of food and mead, delivered, holding 3 days of it for the Vikings living there:
      - `Chest: Onion Soup` - 1 of onion soup
      - `Chest: Cooked Lox Meat` - 1 of cooked lox meat
      - `Chest: Cooked Deer Meat` - 1 of cooked deer meat
      - `Chest: Meads` - 1 of medium stamina and healing meads
      - `Chest: Mixed Food` - 1 of the rest of the onion soup and meads, with the Dvergr foods
- **Brewery / Meadery**
  - 2 beds
  - A mead ketill
  - A hearth
  - 4 fermenters
  - 8 beehives
  - Chests:
    - `Chest: Honey` - 1 chest of honey and raspberries - starts with 1 stack each
    - `Chest: Mead Ingredients` - 1 chest of bloodbags, dandelions and yellow mushrooms, 7 slots each, thistle, 2 slots, and neck tails, 1 slot - starts with 1 stack each of the first three
    - `Chest: Mead Bases` - 1 chest of mead bases
    - `Chest: Meads` - 1 chest of medium stamina mead (honey, cloudberries, yellow mushrooms) and medium healing mead (honey, bloodbags, raspberries, dandelions), 11 slots each, and up to 20 poison resistance mead (honey, thistle, neck tails, coal from the Smithy) - starts with 1 stack each
    - `Chest: Wood` - 1 chest with up to 200 wood - starts with 50
    - `Chest: Misc` - 1 chest for misc: 2 Celebratory Caps, 2 Tankards, delivered food, queen bees
- **City walls**
- **Cookhouse**
  - 2 beds
  - A level 2 cauldron, for onion soup
  - Iron cooking stations, for deer meat and lox meat, which the wooden ones can't cook
  - Chests:
    - `Chest: Onions` - 1 chest of onions, from the Farmers - starts with 2 stacks
    - `Chest: Onion Soup` - 1 black metal chest (32 slots) of onion soup - starts with 3 days of it for the Vikings outside the barracks
    - ✅`Chest: Pantry` - 1 black metal pantry chest (32 slots):
      - 16 slots of cooked deer meat - starts with 5 for each Viking on the PC Vikings' diet
      - 10 slots of raw deer meat, from the Hunters
      - 6 slots of the city's backup food - any food no chest is for, which those on the PC Vikings' diet eat while the city is low on food (see [Food](#food))
    - `Chest: Raw Lox Meat` - 1 black metal chest (32 slots) of lox meat, from the Hunters - starts with 2 stacks
    - `Chest: Cooked Lox Meat` - 1 black metal chest (32 slots) of cooked lox meat - starts with 3 days of it for the Vikings outside the barracks
    - `Chest: Wood` - 1 chest with up to 200 wood - starts with 50
    - `Chest: Misc` - 1 chest for misc: 2 Celebratory Caps, 2 Tankards, delivered food
- **Farmhouse** - one on each farm (see [The Farms](#the-farms))
  - A level 2 forge, for repairing scythes and cultivators
  - Chests (the 5x2 chests) - they start with what the farm's fields hold back to replant every spot, and about a day's grinding of barley past it:
    - `Chest: Onions` - 2 chests of onions - starts with 9 stacks
    - `Chest: Onion Seeds` - 2 chests of onion seeds - starts with 12 stacks
    - `Chest: Barley` - 2 chests of barley - starts with 6 stacks
    - `Chest: Flax` - 2 chests of flax - starts with 1 stack
    - `Chest: Tools` - 1 chest of tools: a butcher knife, 5 cultivators (the 2 Farmers', the Farm Guard's, the Weaver's and one for Vikings helping in the fields), 4 scythes (the 2 Farmers', the Weaver's and one anyone may use) - it keeps no more tools than it starts with, so one the Smith makes goes to the Farmhouse short of it
    - `Chest: Meat and Pelts` - 1 chest of things passing through: lox meat, lox pelts and trophies
- **Gates**
- **Jarl's house**
  - 2 beds
  - A meeting area
  - Chests:
    - `Chest: Misc` - 1 chest for misc: delivered food
    - 1 wardrobe: 2 Celebratory Caps, 2 Tankards, 2 Midsummer Crowns, and the Horn of Celebration
- **Player House** - for sale (see [Player House](#player-house))
  - Doors and chests labeled "not for Vikings" from the start
  - 2 beds
  - A storage area
  - 2 portals
- **Plaza**
  - Grass, with the city's stone road on all 4 sides
  - A bonfire, perhaps roofed against the rain, with a ring of stone pieces set in the ground
  - Sitting logs
  - Picnic tables and benches
  - A maypole
  - Fey lights or flower garlands
  - A ward
  - Dvergr lanterns
  - Birch trees in 3 of the corners
  - 2 stone fences meeting at a right angle in each corner
  - Maybe a fountain (a hot tub, turned off) and ivy
- **Portal hub**
  - 4 portals
- **Shop**
  - 2 beds
  - A counter
  - Chests:
    - `Chest: Treasure` - 2 chests of treasure: rubies, amber, amber pearls and silver necklaces (keeping 10 of each, selling the rest), and ✅protection and battle idols and surtling cores, sold to any Wandering Trader who buys them but for 2 stacks of surtling cores (20), kept for a celebration's finale and for building back a smelter, kiln or blast furnace. Full, with the coin chests full too, no more quests go out only for treasure (burial chamber raids still go for yellow mushrooms). Full with the coin chests not full, the Merchant goes on a Sell quest
    - `Chest: Coins` - 3 chests of coins - starting with 1 stack. Once 1 chest is full, about 24,000 coins, no more quests go out to gather coins; once all 3 are full, no more Sell quests go out either. The city still sells to players and traders then, and the coins with no room are gone
    - `Chest: Misc` - 1 chest for misc: 2 Celebratory Caps, 2 Tankards, delivered food, and the fireworks and a finale's thunderstone until they're needed
- **Smithy**
  - 2 beds
  - 2 charcoal kilns
  - A smelter
  - A blast furnace
  - A level 7 forge, for upgrading black metal weapons to quality 4
  - A level 5 workbench, for upgrading capes and workbench armor to quality 4
  - Chests:
    - `Chest: Ore` - 1 black metal chest (32 slots) of ore and coal - 4 slots each of copper ore, tin ore, iron scrap, iron ore, silver ore, black metal scrap, copper scrap and coal, starting with 4 stacks of coal
    - `Chest: Metal` - 1 black metal chest (32 slots) of metal - starts with 1 stack each of copper, tin, bronze, iron, silver and black metal
    - `Chest: Wood` - 1 chest with up to 400 wood, 100 fine wood and 100 core wood - starts with 100 wood
    - `Chest: Hides` - 1 chest of pelts and needles: deer hides, leather scraps (from boars), troll hides, wolf pelts, lox pelts and needles, 4 slots of each - starts with 2 stacks of needles
    - `Chest: Misc` - 1 chest of tools and misc: 2 hammers, 2 hoes, 2 black metal axes, 4 iron pickaxes, 2 Celebratory Caps, 2 Tankards, delivered food, and a farm tool no Farmhouse has room for, until the Maintenance Worker takes it out to one that has
- **Storage Hall**
  - A stonecutter
  - A level 5 workbench
  - Chests:
    - `Chest: Wood` - 1 chest of wood - full means no more wood is needed - starts with 4 stacks
    - `Chest: Stone` - 1 chest of stone - full means no more stone is needed - starts with 4 stacks
    - `Chest: Feathers` - 1 chest of feathers - full means no more feathers are needed - starts with 2 stacks
    - `Chest: Resin` - 1 chest of resin - full means no more resin is needed - starts with 2 stacks
    - `Chest: Fine Wood` - 1 chest of fine wood - full means no more fine wood is needed - starts with 2 stacks
    - `Chest: Core Wood` - 1 chest of core wood - full means no more core wood is needed - starts with 2 stacks
    - ✅`Chest: Trophies` - 1 chest of trophies - those not needed are sold to any Wandering Trader who buys them (see [Trade With the Trader](JOBS.md#trade-with-the-trader) in JOBS.md)
    - `Chest: Parts` - 1 black metal chest (32 slots) of loot from frost caves, sunken crypts and burial chambers: obsidian, crystals, wolf fangs, red jute, leather scraps, ancient bark, entrails, ooze, chains, flinthead arrows (which can be used for archery training), bone fragments and ectoplasm - and up to 400 tar, which a Plains city gathers when there's nothing else to go on and sells past 200 (see [Selling a City's Excess](QUESTS.md#selling-a-citys-excess) in QUESTS.md), and up to 100 each of black marble and Yggdrasil wood, bought from a Dvergr envoy and stocked without being used (see [Dvergr Envoys in a City](TRADER.md#dvergr-envoys-in-a-city) in TRADER.md)
    - ✅`Chest: Extra Resources` - 2 chests of resources beyond what their own chests hold, sold to the Wandering Trader, fine wood and core wood included (see [Trade With the Trader](JOBS.md#trade-with-the-trader) in JOBS.md)
    - `Chest: Anything Else` - 2 chests for everything with no home of its own (see [Items](#items)), and the backup food and raw deer meat the Cookhouse's pantry has no room for
- **Taverns** (2, each 2 plots) - one by a gate, one by the plaza
  - 7 beds
  - 2 fire pits
  - Fermenters, for decoration
  - Chests:
    - `Chest: Food` - 1 black metal chest (32 slots) of food, delivered - starts with 3 days of food and mead for the Vikings who sleep there
    - `Chest: Tankards` - 1 black metal chest of Tankards - starting with enough for every Viking living in the taverns and barracks, and only ever stocked up to that many, however empty the chests
- **Weaver Shop**
  - 2 beds
  - A spinning wheel
  - A level 5 workbench, for caps, capes and Midsummer Crowns
  - Chests:
    - `Chest: Linen Thread` - 2 chests of linen thread - starts with 1 stack
    - `Chest: Clothes` - 1 chest of spare clothes, 2 linen capes, and a lox cape for every Adventurer, for quests to freezing biomes - starts with no linen capes and with 4 fewer lox capes than there are Adventurers, so the Weaver has capes to craft from the start
    - `Chest: Caps` - 2 black metal chests of Celebratory Caps - starting with enough for every Viking living in the taverns and barracks, and only ever stocked up to that many, however empty the chests
    - `Chest: Misc` - 1 chest for misc: 2 Celebratory Caps, 2 Tankards, delivered food

Every workbench inside the walls needs to be level 5, since Vikings use the nearest one even when its level is too low for the work. Workbenches, forges and food preparation tables need a roof and walls around them, and the ketill, cauldron and cooking stations a fire under them.

### Player House

[The Player House](LOGIC.md#the-player-house) in LOGIC.md has the details of what's built so far, and [DIALOG.md](DIALOG.md) the Jarl's lines.

- A player buys it from the Jarl for 4,000 coins, pressing H at them, paid into the treasury. Coins the treasury has no room for are gone. Its doors and chests become theirs
- ✅Owning it is what makes the city welcome a player (see [Being Welcome](LOGIC.md#being-welcome) in LOGIC.md). Until then the city's own chests and its Vikings' inventories open to look at only, the player can't build, take down or damage anything in the city but repair it and build back what's waiting to be built back, can't rename the city, and its Vikings don't come when waved over or go to their help
- Only a player who has introduced themselves to at least half the Vikings living in the city can buy it. One who hasn't is told by the Jarl that they should meet more of them first, naming 1 or 2 Vikings they haven't met yet
- Its chests aren't the city's, before it's sold or after: the Vikings never store anything in them or take anything out, and with Torch Chores they're never used for fuel
- ✅The Vikings never use a portal inside it for quests
- ✅Its 2 portals lead nowhere until its owner links them. Each has a random name starting with `__`, which hides it from Creature Marker, until it's sold, then its own free name from CityHouse1 to CityHouse9, or a random one when those are taken
- ✅Until it's sold, no one can use its chests, beds, fires and lights, portals or workstations. Its fires and lights are built empty, and buying it fills them from the city's chests - the Vikings never fuel them
- ✅No other door or chest in a city can be closed to the Vikings
- ✅Once it's sold, the Vikings never build back any of its pieces - what its owner takes down or what's destroyed stays gone, as with a piece a player built
- ✅Respawning in its beds after a death that drained your skills brings a Viking with 2 each of cooked lox meat, onion soup (cooked deer meat on the deer diet), bread, healing and stamina meads - the Jarl when near and not busy, else a PC Viking with free time, else a Watch Viking patrolling the streets, and no one during a raid - who waits at the door for you to take them, then puts back what's left and restocks their own (see [The Player House](LOGIC.md#the-player-house) in LOGIC.md and [Bring Food After a Respawn](JOBS.md#bring-food-after-a-respawn) in JOBS.md)
