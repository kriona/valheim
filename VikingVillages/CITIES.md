# Viking Villages - Cities

What every city shares. Cities are large Viking towns, run by Vikings who each have a profession and a daily schedule. Each kind of city has a file for the rest:

- [PLAINS_CITIES.md](PLAINS_CITIES.md) - the walled towns of the Plains: where they stand, how they're laid out, who lives there, their food, gates, defense, visitors, chests and buildings
- [MISTLANDS_CITIES.md](MISTLANDS_CITIES.md) - the plan for the harbors of the Mistlands, which aren't built yet

The rules here were worked out for the Plains cities, so their examples are from the Plains. Where a harbor differs, its file says how. What's built so far is in [Cities](LOGIC.md#cities) in LOGIC.md.

These files stay for good as the summary of cities. As each part is built, its details go into `LOGIC.md`, `JOBS.md`, `QUESTS.md`, `EVENTS.md`, `PROGRESSION.md` and `DIALOG.md` like the rest of the mod, each linking back here, and the section here shrinks to a summary linking to them.

- [Assumptions](#assumptions)
- [Name and Colors](#name-and-colors)
- [Homes and Beds](#homes-and-beds)
- [Schedules](#schedules)
- [Gear](#gear)
- [Professions](#professions)
- [Jobs](#jobs)
- [Marriage](#marriage)
- [Deaths](#deaths)
- [Quests](#quests)
- [Events](#events)
- [Dialog](#dialog)

## Assumptions

What the design takes for granted unless you say otherwise:

- ✅Cities are PC and NPC Vikings like the villages', with everything about them that isn't changed here - names, talking, inventories, hurting a Viking, weather, rest, forsaken powers, Zombie Apocalypse and the rest - but players can't rename them
- ✅The city counts as a village everywhere else in the mod - its name pin, news, neighbor talk, the village debug panel and console commands
- ✅Every PC Viking spawns with a Dverger circlet, so circlets are only bought to replace one that's lost
- ✅The Jarl, PC or NPC, has a circlet; an NPC Jarl never fights, so only a PC Jarl switches to a helmet for a fight
- ✅"Wake up" counts as part of a Viking's schedule, and a Viking woken early (by a fight or alarm) has their wake-up jobs done for them, eating straight away
- ✅The kiss is a pose built from bone rotations, like the yawn and stretch, since the mod can't add new animations
- ✅Vikings on quests are still the city's, as in villages, and come home through the portal they left by
- ✅A Viking who joins a city from the road, or one you spawn, only takes the place of a dead Viking it's waiting to replace, taking that profession - otherwise it moves on to another village
- A bed you build in a city brings no new Viking, since the city's population is fixed - ✅this is correct for now and may change after testing
- ✅Staying downstairs holds for houses. The taverns' and barracks' upstairs, where their shared beds are, are open to whoever sleeps there
- ✅In a fight, PC Vikings go upstairs after a monster that's up there, since leaving it there would leave the couple to it
- ✅The city's goal works like a village's (the weakest PC Viking's gear first, then trinkets, the butcher knife and the Farmhouses' scythes, cultivators and butcher knives ahead of both), but the Smith crafts its new pieces and puts them in the chests, while each Viking upgrades and lines their own gear. The city moves on to its next goal once an upgrade or a lining has everything it takes at hand. When the city is short of something, the goal's quests (ore, coins and the rest) go out for it
- ✅The city is "low on food" when it holds less than 3 days of meals for every Viking, counting the cooked food in every chest and the day's food its Vikings carry
- ✅Food is "very low" below 2 days of meals for every Viking, and stays very low until the chests hold 3 days' worth again, so the city stockpiles more before the Adventurers go back to their quests, and they don't switch back and forth from one day to the next
- ✅While food is low, the quests that bring food home (hunting and foraging, then buying barley and trading for food) go first, and the Vikings who can't help with food go on the rest
- ✅While the city is low on food, it buys no pockets, circlets, belts, barrel hoops or Ymir flesh from Haldor, keeping its coins for food. It still buys a celebration's fireworks
- ✅While the city is low on food, every visitor who sells food gives the city all of it instead: a Wandering Trader, Viking or Dvergr, and a Dvergr envoy
- ✅The Merchant buys what's running very low or running low up to half its chest, and sells its excess only past that - wood only past full chests, and linen thread past 200, which they never buy - so the city never buys and sells the same thing
- ✅Sort the Chests only sorts the city's own chests - those it was built with - never a chest you built, and never what's in a Viking's own inventory
- What's not mentioned here is left out of cities:
	- path torches and the Torches jobs - ✅Vikings currently don't settle new houses so won't need new paths or torches.
	- ✅the fire's fog push-back
	- barrels - ✅barrels will be included in the blueprints
	- ✅training circles - generation doesn't place one as it does in a village, since the barracks' blueprint has its own, with 4 T.W.I.G.s, where PC Vikings train in their free time
	- gathering fires - ✅Vikings only gather at taverns
	- starting or disbanding a village - ✅no player-started cities, only player-started villages

## Name and Colors

Each kind of city picks its names and colors its own way (see [Name and Colors](PLAINS_CITIES.md#name-and-colors) in PLAINS_CITIES.md, and [Names](MISTLANDS_CITIES.md#names) and [Colors](MISTLANDS_CITIES.md#colors) in MISTLANDS_CITIES.md).

- Its banners are that color, and every Viking wears a linen cape in it, as does every armor stand its blueprints put one on
- Once you've met a Viking, their profession shows after their name, like "(Smith)" - in white for the Watch, yellow for the Merchant, as a wandering trader's mark is, and light blue for everyone else. Before then, NPC Vikings show "(Townsfolk)" after their name in place of "(Villager)", in the same light blue, and PC Vikings nothing. The Jarl, PC or NPC, always shows "(Jarl)" after theirs in pink - over their health bar, when you look at them and on markers from mods that show their name
- With Light Color installed, its wards and portals glow in it, as do the portals in the villages its hub leads to, and its Dvergr pole lanterns - the plaza's, and those lighting each gate's road in to it - shine at 200% (see [Cities](LOGIC.md#cities)). Light Color is bundled with Viking Villages through `bundled-mods.txt`, as Flight of the Valkyrie is

| Color | Portal | Ward |
| --- | --- | --- |
| Red | #300 | #B00 |
| Blue | #003 | #008 |
| Green | #030 | green |
| Yellow | #660 | #660 |
| Orange | none | orange |
| Purple | #306 | #306 |

## Homes and Beds

[The People](LOGIC.md#the-people) in LOGIC.md has the details of what's built so far.

- Each married profession lives in a house with 2 beds, for them and their spouse - a building with a second floor has the beds for the Viking who runs it and their spouse
- Unmarried NPC Vikings sleep in a tavern; each tavern has a bed for its Tavernkeeper and 6 for Vikings or guests
- PC Vikings sleep in the barracks. Its beds are shared, named "Viking Bed", and any PC Viking of the city who isn't living in a house uses whichever is free - shifts sleep at different times, so no one has a bed of their own
- ✅Adventurers take the barracks' beds last - only one left over from the most the other Vikings living there need at once through the night - and otherwise sleep in a tavern
- ✅No player can claim a bed in a city - one it was built with or one a player built there - but those in the Player House once it's sold, while a village's beds stay theirs to claim. The Vikings never sleep in the Player House or call one of its beds their own
- ✅A tavern rents its beds to players for 10 coins a night, paid into the treasury - any but the Tavernkeeper's, while no one is sleeping in it, and one bed a player at a time. A player renting at night goes straight to sleep. The player can sleep there and it's their spawn point until the next morning, when the spawn point they had before comes back (see [The People](LOGIC.md#the-people) in LOGIC.md)
- A house's upstairs, with its bedroom, is only for the Vikings who live there. Every other Viking keeps to the ground floor - delivering food and mead, minding a shop or visiting. Only the Maintenance Worker goes up, to fuel the lights there, and anyone hiding in a house through a raid may hide upstairs too. So a house's chests that others deliver to are on its ground floor

## Schedules

[The People](LOGIC.md#the-people) in LOGIC.md and [Mind the Shop](JOBS.md#mind-the-shop) and [Wake Up](JOBS.md#wake-up) in JOBS.md have the details of what's built so far.

City Vikings work to a schedule set by their profession, and stick to it as closely as they can. All times are game time.

Unless the profession says otherwise:

| Time | What |
| --- | --- |
| 6:00-7:00 | Wake up |
| 7:00-17:00 | Work |
| 17:00-22:00 | Gather at the tavern |
| 22:00 | Sleep |

- Dawn is 6:00 and night falls at 18:00, the game's own times - every rule here that says "night" means after 18:00
- A Viking whose wake-up time isn't fixed wakes up a random 0-30 minutes late, which pushes their morning back - but they still finish work at 17:00. The Watch wake up 0-10 minutes late, leaving them 20-30 minutes to get to their shift
- ✅([How a Quest Is Picked](QUESTS.md#how-a-quest-is-picked) in QUESTS.md) Vikings leaving on a quest through a portal inside the walls get up at 5:00 that day, as the Farmers do. They still go to bed at 22:00
- ✅Waking up, a Viking may yawn or stretch ([Wake Up](JOBS.md#wake-up) in JOBS.md)
- A Viking late for work, or late to relieve someone on watch, runs rather than walks
- ✅([The People](LOGIC.md#the-people) in LOGIC.md) A Farmer, Chef or Baker jogs everywhere in the last hour of their work time and runs while working late
- ✅([The People](LOGIC.md#the-people) in LOGIC.md) Outside the city - past the walls and the moat, in the fields, the wilds or on the road - a city's Vikings always run
- ✅([The People](LOGIC.md#the-people) in LOGIC.md) A city stops while no player is near it. Coming back after a game hour or more, its Vikings start where their schedule has them now rather than where they stood, owing their wake-up jobs if they slept through it, and the food left cooking and the fires are paused for the time it was gone
- ✅([Wait at the Gate](JOBS.md#wait-at-the-gate) in JOBS.md, [Farmers at the Gate](DIALOG.md#farmers-at-the-gate) in DIALOG.md) A Viking whose work starts outside the gates - the Farmers, and the Weaver on a day the flax is ready to harvest, waking at 5:00 like them - aims to reach the gate at 5:55, so they're out as the gates open at 6:00. While they wait, they chat briefly with the gate guards about starting the day, and the Farmers about the city's food stores too
- Most Vikings stay inside the walls - their job says "stay in city". Some, like the Jarl, may go out to the farms but no farther - "stay in city + farm". Walking from one farm to the other may cross the ground between them. This applies to jobs, not quests
- ✅PC Vikings out on a farm who are attacked stand their ground, unless the monster is too tough for them to bring down alone and there are too few of them near to take it on together ([Tough Monsters and Roots](LOGIC.md#tough-monsters-and-roots) in LOGIC.md). Then they flee back into the city, but only once the NPC Vikings have fled - they stay and fight while an NPC Viking is still out on the farm near them, running in or stuck

### Free Time

- Free time comes in the schedule, and in place of work that isn't needed that day. In it, Vikings idle, stroll and talk
- The Baker, Brewer, Chef, Merchant, Smith, Weaver and Tavernkeepers never have free time in their work time: with nothing to do, they mind their shop or tavern until their shift ends
- An Adventurer, Hunter, Woodcutter or the PC Forager with nothing to do for their profession that day (an Adventurer with no quest, a Hunter with enough lox and deer meat in the city, a Woodcutter with enough wood, say) takes up a needed profession for the day: Hunter, Forager, Farmer, Woodcutter or Maintenance Worker, other than their own. They try them in an order of their own each day, Hunter and Forager first while food is low and the city needs a hunt or a forage, then those it has work orders open for (see [CITYPLANNER.md](CITYPLANNER.md#work-orders)), and keep the first with work for them until the day ends, going on that profession's quests that day as well as their own. Only with nothing needed in any of them is their work time free time. The Watch and the Farm Guards, whose work doesn't come and go, never take one up. When food is very low, Adventurers take up Hunter or Farmer ahead of their own quests (see [Adventurer](PLAINS_CITIES.md#adventurer) in PLAINS_CITIES.md), and Foragers and Woodcutters try what the city needs most first, then those two
- ✅PC Vikings also train on the barracks' T.W.I.G.s, up to 4 at once, whenever they have free time, after dark too, since the city is lit ([Train](JOBS.md#train) in JOBS.md), and teach forsaken powers whatever the hour, in their free time or at work with nothing to do, finding the Viking who lacks one wherever they are inside the walls, since shifts keep some from the tavern ([Teach a Forsaken Power](JOBS.md#teach-a-forsaken-power) in JOBS.md)

## Gear

[The People](LOGIC.md#the-people) in LOGIC.md has the details of what's built so far.

- ✅The Jarl has a Midsummer Crown, worn by day, a Dverger circlet at night, and (a PC Jarl) a helmet once a fight starts. A Viking who becomes Jarl gets a crown the Weaver crafts for them (see [Get the Jarl's Crown](JOBS.md#get-the-jarls-crown) in JOBS.md)
- Every PC Viking has a Dverger circlet: a helmet by day, the circlet at night, and a helmet once a fight starts
- NPC Vikings other than the Jarl have no circlet, and no NPC Viking has a torch
- Foragers want a strength belt and wider pockets
- The Merchant starts with a strength belt and wider pockets
- The Smith starts with a strength belt
- ✅Woodcutters keep a black metal axe of their own on them, which they start with. One without an axe keeps the next one they take from a chest for a chop trees quest
- Other NPC Vikings want neither a circlet nor wider pockets
- Farmers always wear harvester clothes, and no other Viking does
- ✅Who gets a strength belt first: the NPC professions that start with one, then Adventurers, then the other PC Vikings, then the other NPC Vikings (see [Traders](QUESTS.md#traders) in QUESTS.md)
- ✅Who gets wider pockets first: Adventurers, then the other PC Vikings, then NPC Vikings (see [Who Goes](QUESTS.md#who-goes) in QUESTS.md)
- New Vikings - the city's first and every replacement - arrive with their profession's gear. Buying quests only replace what's lost, or get what a profession wants but doesn't start with (the Foragers' belts and pockets, the Jarl's pockets)
- A Viking who comes in to replace one who died picks their profession before their starting gear is decided

## Professions

City Vikings do different jobs from village Vikings. Each Viking has a profession, which decides their jobs and schedule. The beds, stations and chests they use are listed by building in [Buildings](PLAINS_CITIES.md#buildings) in PLAINS_CITIES.md.

The professions here do the same work in every city. The rest go by what a city eats and which quests it goes on, so they're in its own file:

- Plains: the Adventurers, Farm Guards, Hunters, Foragers, Farmers, Baker, Brewer, Chef and Weaver (see [Professions](PLAINS_CITIES.md#professions) in PLAINS_CITIES.md)
- Mistlands: see [Who Lives There](MISTLANDS_CITIES.md#who-lives-there) in MISTLANDS_CITIES.md

✅Other mods can add professions (see [MODDING.md](MODDING.md#professions)). A new city has their Vikings on top of its own. They live in a tavern or the barracks, and spend their work time in their profession's building.

### Jarl

PC or NPC, 50% each. Stays in the city and farm, is married, sleeps in the Jarl's house.

- Shows "(Jarl)" after their name in pink, whether PC or NPC, even before you've met them (see [Name and Colors](#name-and-colors))
- ✅Talks to the other Vikings more often, starting about twice as many talks in their free time ([Talk](JOBS.md#talk) in JOBS.md)
- ✅Delivers the Chef's and Baker's food to the buildings most in need of it, in up to half of their idle time at work ([Deliver Food and Mead](JOBS.md#deliver-food-and-mead) in JOBS.md)
- Only leaves on a quest to buy their own wider pockets - the Merchant buys them a strength belt

### Watch

PC. Sleeps in the barracks. Each shift's roles are given out at random as it starts, and kept all shift. A Viking has to come to relieve each one on watch, the way a village's night watch is changed. How many there are and where they stand is up to the city (see [Watch](PLAINS_CITIES.md#watch) in PLAINS_CITIES.md and [Who Lives There](MISTLANDS_CITIES.md#who-lives-there) in MISTLANDS_CITIES.md).

| Shift | Watch | Free | Sleep | Wake up |
| --- | --- | --- | --- | --- |
| Morning | 0:00-12:00 | 12:00-15:30 | 15:30-23:30 | 23:30-0:00 |
| Day | 6:00-18:00 | 18:00-21:30 | 21:30-5:30 | 5:30-6:00 |
| Afternoon | 12:00-0:00 | 8:00-12:00 | 0:00-8:00 | - |
| Night | 18:00-6:00 | 6:00-9:30 | 9:30-17:30 | 17:30-18:00 |

- They open the gates at 6:00 and close them at night. A Viking who gets there later waves, and the guards open that gate for them
- Those on watch during the tavern gathering don't go to it

### Woodcutter

PC. Sleeps in the barracks.

- They carry wood from the Storage Hall to the Cookhouse, Bakery, Brewery and Smithy when one is short of 50 or more (see [Sort the Chests](JOBS.md#sort-the-chests) in JOBS.md)
- They go on chop trees quests until the city's wood chests are full, up to twice a day, and stock the chests when they're back (see [A City's Wood](QUESTS.md#a-citys-wood) in QUESTS.md)
- With enough wood in the city, or once it's too late in the day for another trip, they take up another needed profession for the day - Hunter, Forager, Farmer or Maintenance Worker - and only with none needed is their work time free time (see [Free Time](#free-time))
- ✅When the city needs resin and they'd bring home more than the Adventurers, or no Adventurers can go, they chop trees for it (see [How a Quest Is Picked](QUESTS.md#how-a-quest-is-picked) in QUESTS.md)
- ✅They keep an axe of their own on them all the time (see [Gear](#gear))

### Maintenance Worker

NPC. Goes wherever their work takes them, can be married, sleeps in a tavern or their spouse's house.

- Jobs: See to a Fire That's Out, Rebuild the Fire, Stack the Fire, Repair the Village, Clear Snow, Rebuild the Village, [Build Back a Lost Boat](JOBS.md#build-back-a-lost-boat), [Shut the Refinery's Gate](JOBS.md#shut-the-refinerys-gate), [Feed a Valkyrie](JOBS.md#feed-a-valkyrie) in a harbor, [Fuel a Shield Generator](JOBS.md#fuel-a-shield-generator) in an Ashlands city, Bring In the Flour, Fetch From the Farm, Deliver Food, Plant Trees, Sort the Chests
- Outside the walls, they keep away from enemies rather than repair or build back a piece with one near it (see [Repair the Village](JOBS.md#repair-the-village) in JOBS.md)
- ✅**Clear Snow** ([Clear Snow](JOBS.md#clear-snow) in JOBS.md) - only for a city in the Deep North, where none are built yet
- ✅**Bring In the Flour** ([Bring In the Flour](JOBS.md#bring-in-the-flour) in JOBS.md) - once the fires, lights and repairs are seen to, makes a round of the windmills of the farm with the most flour, taking barley along for them, and carries the flour to the Bakery's flour chest, so the Baker's flour doesn't wait on the Baker
- ✅**Fetch From the Farm** ([Deliver Food and Mead](JOBS.md#deliver-food-and-mead) in JOBS.md) - after the cooks' food and the flour, carries onions and lox meat from the Farmhouse to the Cookhouse while the city's Fetch order for them is open, so the Chef's onions don't wait on the Chef
- ✅**Deliver Food** ([Deliver Food and Mead](JOBS.md#deliver-food-and-mead) in JOBS.md) - ahead of the flour, delivers for the Chef or Baker, whichever has more of their orders undone, at the end of their shift, when a place is out of a food or when one of the Chef's chests fills. When a place is out of a food, or the places are short of a lot, it comes ahead of loot and repairs. The Chef leaves them every delivery and the Baker all but those for a full chest, so the cooks spend that time cooking
- ✅**Plant Trees** ([Plant Trees](JOBS.md#plant-trees) in JOBS.md) - replants the city's trees that were cut down, with the seeds the [Woodcutters](#woodcutter) bring home
- **Sort the Chests** ([Sort the Chests](JOBS.md#sort-the-chests) in JOBS.md) - once the fires, lights and repairs are seen to, goes through the city's chests and moves anything in the wrong one to the chest it belongs in (see [Who Keeps Each Item Stocked](PLAINS_CITIES.md#who-keeps-each-item-stocked) in PLAINS_CITIES.md), carrying as much as they can at a time, until each chest holds only its own things. Something with no chest of its own goes to the chest for its kind - weapons, shields and trinkets to the barracks' chest of extra weapons, worn gear to the Weaver Shop's chest of spare clothes and food to the Cookhouse's pantry - or else to the Storage Hall's chest for everything with no home, and something whose chest is full stays where it is until there's room. The pelts and trophies in the Farmhouse's chests they leave to the Farmers, who take them in at the end of their shift
- Stocks wood in the Cookhouse, Bakery, Brewery and Smithy when they're below their ideal (200 wood, 400 at the Smithy) - urgently below 20
- ✅Keeps 40 lox meat in the Bakery's lox meat chest for the Baker's pies, brought over from the Cookhouse's lox meat chest (see [Sort the Chests](JOBS.md#sort-the-chests) in JOBS.md)
- Fuels the lights, going into people's homes to fuel theirs too - the only Viking whose work takes them up into another Viking's upstairs (see [Homes and Beds](#homes-and-beds)). Coal comes from the Smith. The resin candles in the buildings get resin, which the game doesn't let you give one without Torch Chores' Refill Candles setting. With Torch Chores installed, the lights fill themselves and the Maintenance Worker finds no work there but the candles, which Torch Chores fills only with that setting on
- Neither the Vikings nor Torch Chores ever fuel a light or fire with fine wood or core wood. The game's fires only burn plain wood, and the Vikings already keep both for the recipes that ask for them, so this holds as long as a fire from another mod doesn't take them

### Merchant

NPC. Stays in the city, is married, sleeps in the Shop's house.

- Jobs:
  - Mind the Shop
  - Keep a shop for players, open all the time: selling the city's excess and spare healing and stamina mead, buying what the city needs as far as its coins go, keeping 500 back for food - listed first, under "Looking to Purchase" - and selling maps of the world's other cities with no limit, and Yagluth's map. Until you close the shop, you can buy back what you sold and sell back what you bought (see [The City's Merchant](TRADER.md#the-citys-merchant) in TRADER.md)
  - Trade with the Wandering Trader without leaving the shop: call the trader over and strike a deal settled through the city's chests, then shake on it ([Trade With the Trader](JOBS.md#trade-with-the-trader) in JOBS.md) - selling the treasure but the 10 each of rubies, amber, amber pearls and silver necklaces the treasury keeps, its protection and battle idols and all but 2 stacks (20) of its surtling cores, any wood its wood chests have no room for, any of the stone, feathers and resin past half its chest and the tar and linen thread past 200 each, its fine wood and core wood past half their chests, its spare trophies, its barley and onions past half their chests, its meals past half theirs while it has food enough, a harbor's [spare finds](MISTLANDS_CITIES.md#sell), and nothing else. Then buy, as far as the coins go and before anything goes toward the treasury:
    1. Whatever the city keeps a chest of that's running very low - less than 2 stacks of it - and the trader sells: wood, stone, feathers, resin, fine wood, core wood, and the rest of [Who Keeps Each Item Stocked](PLAINS_CITIES.md#who-keeps-each-item-stocked) in PLAINS_CITIES.md, like raspberries, dandelions, honey, onions or barley - up to half its chest
    2. Then, with the coins left, what's running low - less than a quarter of its chest - up to half its chest, but never wood, which the Woodcutters keep stocked
  - Of the arrows the barracks keep, both steps buy wood arrows for practice, and any other but flinthead and bronzehead while the city's chests hold fewer than 1000 that deal as much damage or more. Silver arrows are weighed only against silver arrows
  - Queen bees are bought only to build back destroyed beehives, one for each, in the first step. A trader sells them in sets of 2
  - Within each step, the Merchant buys a set of each thing in turn rather than all of one before the next, so the coins are spread across everything that's short instead of going on wood alone
  - While the city is low on food, both steps buy only what its cooks make food from - onions, lox meat, barley and barley flour. A Wandering Trader gives the city the rest of their food then (see [In a City](EVENTS.md#in-a-city-1) in EVENTS.md), and the Merchant buys nothing from a Dvergr envoy, who gives theirs too (see [Dvergr Envoys in a City](TRADER.md#dvergr-envoys-in-a-city) in TRADER.md)
  - The city keeps 500 coins back for food: its trips to buy barley and trade for food, the Dvergr envoy's food, and the bread, cooked lox meat and onion soup the shop buys from players while the city is low on food. Everything else is bought only with the coins past them
  - ✅It keeps 480 more back that only spice may spend, for the feasts, and raids for coins ahead of its other quests while it has less (see [Buying Spice](QUESTS.md#buying-spice) in QUESTS.md)
  - Go on Sell and Buy quests

### Smith

NPC. Stays in the city, is married, sleeps in the Smithy.

- With enough arrows, or without what it takes (metal, stone, wood), they mind the Smithy (Mind the Shop) until their shift ends - their work time is never free time
  - ✅Now and then they work at the Smithy's forge for show, giving it up to anyone who needs it (see [Mind the Shop](JOBS.md#mind-the-shop) in JOBS.md)
- Work:
  - Craft arrows - ✅first the wooden arrows the barracks' archers train with, keeping 288 in the practice arrow chest
  - ✅Stock tools - axes and pickaxes as a village does, and hammers, hoes and the Smithy's black metal axes while the city has fewer than 2 of any, after the goal's gear and the arrows (see [Stock Tools](JOBS.md#stock-tools) in JOBS.md)
  - ✅Make the farm tools the Farmhouses are short of - 4 scythes, 5 cultivators and a butcher knife each - and take each out to the Farmhouse short of it (see [Work Toward the Goal](JOBS.md#work-toward-the-goal) in JOBS.md)
  - Smelt ore
  - Make coal
  - ✅Craft new gear for the PC Vikings, trinkets included, and put it in the chests for them to take up (see [Craft Better Gear](JOBS.md#craft-better-gear) in JOBS.md)
  - ✅Deliver the arrows to the barracks in one trip, once there's nothing left to craft or their shift ends (see [Craft Arrows](JOBS.md#craft-arrows) in JOBS.md)

### Tavernkeeper

NPC. Stays in the city, sleeps in their tavern.

| Time | What |
| --- | --- |
| 2:00-10:00 | Sleep |
| 10:00-11:00 | Wake up |
| 11:00-16:00 | Free |
| 16:00-2:00 | Work - minding the tavern |

- Work: Mind the Tavern, play music, craft Tankards at the Smith's, and craft the Horn of Celebration
- ✅They're at the tavern's music spot before the evening's gathering starts at 17:00, and play once there's a crowd (see [Play Music](JOBS.md#play-music) in JOBS.md). Still to come: an instrument to hold and an animation for playing it
- They don't gather at the tavern with the others - they're minding it
- **Craft Horn of Celebration** - when the Jarl's wardrobe has none, from its recipe's ingredients, fetching or sending for whichever are missing

## Jobs

### What Every Viking Does

Whatever their profession - still kept to PC or NPC Vikings as today:

- Keep clear of roots, run out of flames, step away from poison, put themselves out, drop what slows them, run home, fight, wait for the dead, get out of a pen, get out of the water, walk back, mourn the dead
- Lighten the load, pick up kill loot, put away what a quest brought home, leave on a quest
- Eat, keep their foods up, keep warm, sleep, talk
- Gather at the tavern (everyone but the Watch on duty at the time and the Tavernkeepers, who mind the tavern instead)
- ✅Rest by the fire and get rested again, at the plaza's fire - by day and in their free time, never during the evening's gathering
- Put away loot, pick up loot (an NPC Viking only inside the walls, but for the Farmers, Baker and Maintenance Worker, who pick it up on the farms too, a PC Viking where their job takes them, and the Chef and Baker never in their work time), take up better gear, fill their quiver, get food, repair their gear at the Smithy and their cultivators and scythes at the farms' forges (see [Repair Their Gear](JOBS.md#repair-their-gear) in JOBS.md), teach a forsaken power
- ✅Get a missing weapon, upgrade their gear, line a weapon with silver (PC Vikings) - up to 3 upgrading or lining at once (see [Upgrade Their Gear](JOBS.md#upgrade-their-gear) in JOBS.md), after dark too, and for the Watch only in their free time, but for a missing weapon

### Jobs Cities Don't Have

- Keep guard, torches, craft a torch, take down a sitting log
- Craft better gear as a job for everyone - only the Smith does, for the chests
- Work toward the goal as a job for everyone - the city still has a goal, but only some work toward it: the Smith crafting, the PC Viking whose gear it upgrades or lines, and the Adventurers and Merchant on the quests it needs
- Train (as a job - PC Vikings train in their free time), silver arrows (taking them)
- Stand about - specific jobs handle idling
- Stock the chests with wood - no branches lie in the Plains, so the Woodcutters chop trees instead
- Get resin for the lights - no greylings or greydwarfs live in the Plains, so a quest gets it instead: the Adventurers hunting greydwarfs or greylings, or the Woodcutters chopping trees, whichever brings home the most
- Fuel the lights, for anyone but the Maintenance Worker

### New and Changed Jobs

- **Keep watch** - by day too
- **Mind the Shop** - stand in the shop, idling in a spot of their own
- **Mind the Tavern** - the Tavernkeepers' work, through the evening and the tavern gathering
- ✅**Gather at the tavern** - the evening's gathering, always in a tavern and never at the plaza's fire, even with a player resting there (see [Gather at the Fire](JOBS.md#gather-at-the-fire) in JOBS.md). A Viking with a tavern bed gathers at that tavern; the rest split evenly between the two. The Wandering Trader and their guards go to the same tavern, and so do married couples. They sit on its free chairs and talk with those near them. With no chair free, or no way in, they go to the other tavern, and with no way into either, they spend the evening at home. Those who live in a tavern go to the nearest building that's neither a tavern nor the Player House
- **Grind and spin** - no longer fuels the oven
- **Fuel the oven** - a job of its own
- **Collect food from the Farmer** - the Chef goes to the farm for the onions and lox meat they cook
- **Deliver food** - the Chef and Baker deliver 3 days of food for the PC Vikings living in the barracks, for every Viking living in the barracks, and for the 2 Vikings of each house - not their own, where it's already kept - at the end of their shift and whenever a chest their food comes from fills, every place short of any of their foods in one trip. The Maintenance Worker makes all the Chef's deliveries, and while they're at work, the Baker's at the end of shift and to places out of a food (see [Deliver Food and Mead](JOBS.md#deliver-food-and-mead) in JOBS.md)
- **Deliver mead** - the Brewer delivers 3 days of mead to the same places, their own house included
- ✅**Deliver arrows** - the Smith delivers the arrows they crafted to the barracks in one trip (see [Smith](#smith))
- **Sort the Chests** - the Maintenance Worker moves whatever's in the wrong chest to the one it belongs in (see [Maintenance Worker](#maintenance-worker))
- **Wake up** - each wake-up has a time to be done in: an hour for most professions, 30 minutes for the Watch, with every part done in that time:
  - Stretch or yawn
  - PC Vikings of every profession: restock arrows from the barracks chest, and eat their first meal
  - ✅Every Viking: restock the day's food and their healing and stamina meads from their home's food chests, so they don't go back to a chest to eat through the day (see [Wake Up](JOBS.md#wake-up) in JOBS.md)
  - A wake-up that's interrupted has them eat straight away

## Marriage

- The Jarl, Baker, Brewer, Chef, Merchant, Smith and Weaver are married. Each lives in a house with a second bed, shared with their spouse
- Marriage candidates are Adventurers, NPC Foragers, Farmers, Farm Guards, Hunters and the Maintenance Worker. Any two Vikings can marry, except the Jarl and a Farmer - a Farmer works the farms all day, and the Jarl's spouse spends the whole day with a [Dvergr Envoy](EVENTS.md#dvergr-envoy)
- ✅([The People](LOGIC.md#the-people) in LOGIC.md) The spouses of a new city's Jarl and shopkeepers each have a profession picked at random among those they can marry. Each profession is as likely, until the city's places for it run out. A harbor's NPC Forager isn't picked (see [Who Lives There](MISTLANDS_CITIES.md#who-lives-there) in MISTLANDS_CITIES.md)
- A Viking who marries moves in with their spouse. Candidates who don't marry sleep in the barracks or a tavern
- ✅([Kiss Their Spouse](JOBS.md#kiss-their-spouse) in JOBS.md) When a married couple are both in their house as one or both go to bed, they kiss - the wedding's kiss - just before going to sleep
- ✅([A Couple's Chat](JOBS.md#a-couples-chat) in JOBS.md, [Couples](DIALOG.md#couples) in DIALOG.md) A married or engaged couple have a couple's chat when they're near each other - in the morning once they're up, at the tavern in the evening and before going to bed - and whenever the two of them talk, the engaged couple about the wedding to come
- ✅Leaving for work in the morning, a married couple kiss each other before they go
- Vikings remember past wives and husbands, and now and then speak fondly of them

## Deaths

- Dead Vikings are replaced quickly: a Viking who dies by day is replaced between 6:30 and 7:30 the next morning, and one who dies overnight between 15:30 and 16:30. New Vikings only arrive by day
- ✅([The People](LOGIC.md#the-people) in LOGIC.md) At most 5 arrive a day, the most needed first - Hunters, then Farmers, Watch and the Merchant, then the rest. The others come on the following days
- A newly arrived Viking never becomes Jarl - the Jarl is always someone who already lives in the city - unless every Viking of the city is dead
- When a Baker, Brewer, Chef, Merchant, Smith or Weaver dies, an NPC Forager, Farmer or Maintenance Worker other than the widow or widower takes up the profession and moves into the house. They and the widow or widower are engaged rather than married. A new Viking comes in for the job of the one who changed
- ✅([The People](LOGIC.md#the-people) in LOGIC.md) Until a new Farmer, Chef or Baker comes, another Viking stands in for each, living as that profession - PC Vikings helping out first, then Adventurers at home, the Brewer, a Tavernkeeper, the Jarl, a gate guard from each gate, the Smith and the Merchant
- When the spouse of the Jarl or of one of those professions dies, the widow or widower marries a marriage candidate - an Adventurer, NPC Forager, Farmer or Maintenance Worker, but never a Farmer for the Jarl - who moves in. A new Viking comes in for the job of the one who died
- When the Jarl dies, an unmarried Watch, Adventurer, NPC Forager, Farmer or Maintenance Worker becomes Jarl - or, with none of those, any unmarried Viking living in the city, and a married one only when everyone is married. The widow or widower becomes Jarl only when everyone else is married. A new Viking comes in for the job of the one promoted
- ✅When both the Jarl and the Jarl's spouse die, one of the Watch becomes Jarl, engaged to another of the Watch, who swaps professions with an Adventurer - the Adventurer joins the Watch, and the spouse-to-be becomes an Adventurer. 2 new Vikings come in for the places left empty: the new Jarl's in the Watch, and whatever profession the dead spouse had
- ✅([The People](LOGIC.md#the-people) in LOGIC.md) When both Vikings of any other marriage die, the 2 who replace them arrive together, married to each other - a new Viking who would marry brings their spouse with them when another Viking is waiting to be replaced, even past the day's 5
- The survivor of a married couple marries whoever moves into their house
- ✅([The People](LOGIC.md#the-people) in LOGIC.md) All of this holds wherever a Viking dies, on a quest as at home

## Quests

- ✅Every village with a portal inside its borders, not only a city, uses it for quests: a quest whose road starts through that portal runs to it, stands in front of it, and is gone on the quest, with no time on the road before it, and comes home out of it. A city's quests look for places near its portals' far ends too, and go whichever way is soonest, but foragers going to the Meadows use the portal to a Meadows village whenever there's ground to forage by it (see [Where They Go and How Long They're Gone](QUESTS.md#where-they-go-and-how-long-theyre-gone) in QUESTS.md). Coming home with what the portal won't take, like ore, they come by the road planned without it (see [Coming Home](QUESTS.md#coming-home) in QUESTS.md)
- ✅Several quests can be out at once, foraging and hunting especially - as many as the city can spare the Vikings for, with no Viking on two (see [How a Quest Is Picked](QUESTS.md#how-a-quest-is-picked) in QUESTS.md)
- ✅When one party won't bring enough of something, the city sends a second for the rest (see [Second Parties](QUESTS.md#second-parties) in QUESTS.md)
- ✅Using a portal can cut a quest's time on the road a great deal - a portal to the right biome skips the walk there and back
- ✅A quest to a freezing biome takes lox capes from the Weaver, leaving their linen capes there (see [Swap Capes](JOBS.md#swap-capes) in JOBS.md)
- ✅As in a village, its Vikings leave what summons a boss for you to find, except deer trophies, and get coins in place of fuling totems. What a boss drops, and the ancient seeds a trinket takes, go into a hidden store only they can use (see [Boss Drops](QUESTS.md#boss-drops) in QUESTS.md)
- ✅A quest that takes extra Vikings can take every Adventurer (see [Who Goes](QUESTS.md#who-goes) in QUESTS.md)
- ✅Each quest goes with a profession (see [Who Goes](QUESTS.md#who-goes) in QUESTS.md) - the Hunters hunt, the Woodcutters chop trees, and the Adventurers go on every quest no other profession does
- ✅Forage - goes with the Forager profession, in the Plains and every easier biome, and from a harbor in the Mistlands too
- ✅Find bees - goes with the Forager profession
- ✅Collect sap - goes with a harbor's Foragers, with Adventurers filling in (see [Sap](QUESTS.md#sap) in QUESTS.md)
- Fetch a hook - an Adventurer flies up to a rock spire on one of a harbor's valkyries (see [Rock Spires](QUESTS.md#rock-spires) in QUESTS.md). Built, but waits for the harbor's [valkyries](MISTLANDS_CITIES.md#valkyries)
- ✅Sell treasure, buy circlets and belts - go with the Merchant
- ✅Circlets, belts and pockets are bought as often as the coins allow, never ahead of food, fireworks or keeping warm (see [Trips to Haldor for Gear](QUESTS.md#trips-to-haldor-for-gear) in QUESTS.md)
- ✅Sell excess - goes with the Merchant. A very short quest, through one of the hub's portals picked at random, once a day at most, while no Wandering Trader is in town to sell it to (see [Selling a City's Excess](QUESTS.md#selling-a-citys-excess) in QUESTS.md)
- ✅Trade for food - goes with the Merchant. While the city is low on food, they go to a village of its biome or an easier one for the meals the city is shortest of (see [A City's Meals](QUESTS.md#a-citys-meals) in QUESTS.md)
- ✅Buy wider pockets, buy deeper pockets - of the NPC Vikings, only the Foragers go (and the Jarl, for their own wider pockets), and of the PC Vikings, everyone. The Watch and the Farm Guards go one at a time, with an Adventurer taking over their work until they're back (see [Who Goes](QUESTS.md#who-goes) in QUESTS.md)
- ✅While Vikings lack pockets, the city keeps going on quests for coins until it can pay for them all, two at once when no other quest needs the Adventurers
- ✅Quests for coins stop once 1 coin chest is full, about 24,000 coins, and Sell quests once all 3 are (see [Buildings](PLAINS_CITIES.md#buildings) in PLAINS_CITIES.md, and [How a Quest Is Picked](QUESTS.md#how-a-quest-is-picked) and [Going for Coins](QUESTS.md#going-for-coins) in QUESTS.md)

## Events

Who visits, and the Harvest Festival, go by the kind of city (see [Events](PLAINS_CITIES.md#events) in PLAINS_CITIES.md and [Visitors by Ship](MISTLANDS_CITIES.md#visitors-by-ship) in MISTLANDS_CITIES.md).

✅Arrivals and departures are staggered, so 2 traveling Vikings, a Wandering Trader and a Dvergr envoy never all arrive at once.

✅Guests staying the night claim tavern beds once the tavern gathering ends - larger groups first, so a trader and their guards claim theirs before a lone traveling Viking - and give them up as they wake. With no beds left, they stay seated downstairs in the tavern.

### Clean Up Celebration

- ✅Can only be triggered by another event
- ✅In their free time, spread out, the Vikings living in the taverns and barracks take back what they used: Celebratory Caps to the Weaver Shop, Tankards to the taverns, and Midsummer Crowns to the Jarl, who puts them away - the couple find the Jarl wherever they are and give their crowns back to them, rather than going up to the Jarl's wardrobe

### Prepare for Wedding

See [Wedding](EVENTS.md#wedding) in EVENTS.md.

- ✅When two Vikings have been engaged for at least 3 days, the city has the coins for 5 fireworks and the finale, as for the Harvest Festival, and no harvest event, wedding event or Clean Up Celebration is on
- ✅2 or more Vikings dying calls it off, until tomorrow
- ✅The wedding party is the Jarl and the 2 Vikings marrying
- ✅In their free time and the tavern gathering, spread out, the Vikings living in the taverns and barracks, other than the wedding party, fetch a Celebratory Cap from the Weaver and a Tankard from a tavern
- ✅The Merchant and a PC Adventurer (the Merchant's spouse first, when they're an Adventurer) go to buy fireworks from Hildir, as for the Harvest Festival
- ✅Only quests that will be home before nightfall can start, besides buying fireworks

### Wedding

- ✅Only comes from Prepare for Wedding, once every Viking is home from every quest
- ✅2 or more Vikings dying calls it off, until tomorrow
- ✅No Dvergr envoy and no raid that day
- ✅Vikings in houses, other than the wedding party, take a Celebratory Cap and a Tankard from their house's chest as they wake
- ✅In the morning, the Jarl goes to the couple's house and gives them each a Midsummer Crown - from the Jarl's chest, or with too few there, they get one anyway. The couple wear their crowns all day
- ✅The Jarl gets up 30 minutes before the first of the couple, so they're at the couple's house before the couple leave for work, and hands each of them their crown - leaving it in a chest of the couple's home only when they can't reach them
- ✅Everyone but the wedding party wears a Tankard sheathed on their belt, and everyone works a normal day
- ✅At 17:00 they gather in the plaza, and the ceremony starts at 17:30. Every Viking on patrol and 1 from each gate leave their posts to join
  - ✅The wedding party wears their crowns, everyone else a Celebratory Cap
  - ✅The Jarl stands in front of the maypole facing the center of plaza, the couple in front of the Jarl, facing each other
  - ✅The Jarl gives a short speech
  - ✅Vows: everyone but the wedding party raises their Tankard, the couple say their vows, the Jarl pronounces them married, and the couple kiss - a new pose, holding each other's arms with their faces together - while everyone else cheers
  - ✅The Jarl sets off the fireworks in the plaza's bonfire, ending with the finale - the wedding's only show
  - ✅Everyone mingles for a while, then the Watch go back to their shifts, the couple go straight to bed, and everyone else gathers at the taverns early
- ✅Clean Up Celebration comes the next day

## Dialog

Every line goes in `DIALOG.md` as it's written, with who says it. Lines about the Jarl, spouses and couples are written for women and men alike.

- ✅A village's line that doesn't fit a city - cooking meat at the fire, the fence, taking a turn on the watch, chopping the firewood - has a city version, or is only said by the professions it suits, like the talk about the meat cooking only the Baker and Chef start ([Lines in a City](DIALOG.md#lines-in-a-city) in DIALOG.md)
- ✅Each profession has its own lines about its work, on top of the lines every Viking says ([Their Work in a City](DIALOG.md#their-work-in-a-city) in DIALOG.md)
- ✅Now and then, the Vikings talk about the villages on the other side of the portal hub, as an Ashlands or Deep North village's Vikings talk about the village through their portal home ([Speech](DIALOG.md#speech) and [Talks](DIALOG.md#talks) in DIALOG.md)

- ✅Married Vikings have warm lines with and about each other ([Couples](DIALOG.md#couples) in DIALOG.md)
- ✅Engaged Vikings too, and are excited about the wedding to come ([Weddings](DIALOG.md#weddings) and [Couples](DIALOG.md#couples) in DIALOG.md)
- The Jarl:
  - ✅Their own lines, and lines for anyone they talk to ([The Jarl](DIALOG.md#the-jarl) in DIALOG.md)
  - ✅Lines for Vikings talking well of the Jarl ([The Jarl](DIALOG.md#the-jarl) in DIALOG.md)
  - ✅Lines for the Jarl's spouse ([The Jarl](DIALOG.md#the-jarl) in DIALOG.md)
  - ✅While the Jarl is away (on the trip for their pockets, or any other quest), the city remarks on it: "We'll hold down the fort until X gets back", "I'm acting Jarl while X is gone" / "No you're not" ([The Jarl](DIALOG.md#the-jarl) in DIALOG.md)
- Dvergr envoys:
  - Rogues and mages talking with the Vikings
  - ✅The mages talking with the Merchant in the shop, and a rogue who meets them out of it: wares, prices, bartering, haggling, making deals ([Dvergr Envoys in a City](DIALOG.md#dvergr-envoys-in-a-city) in DIALOG.md)
  - Dvergr Vikings glad to be in the city, as in villages: "It's good to be back!", "Ah, I've missed a good mead", asking after another Viking (not the one they're talking to)
  - ✅Dvergr mages talking with the Jarl ([In the Jarl's House](DIALOG.md#in-the-jarls-house) in DIALOG.md), over the three scripts their visits follow: news of the Mistlands (the Queen, seekers and gjalls), of the city (Yagluth, fulings and berserkers) and of the Deep North; the treaty between the city and the Dvergr; both making sure trade flows and each other's settlements do well; the Jarl naming those who died (or that none have), the Dvergr saying some of theirs have passed too (or none); the Jarl making sure the Dvergr Vikings do their jobs well and are treated well by the Dvergr
  - Dvergr mages from the Mistlands giving the Jarl news of the Ashlands, which only an envoy from there does
- ✅Prepare for Harvest Festival ([Harvest Festival](DIALOG.md#harvest-festival) in DIALOG.md):
  - Low on food, hoping for a good harvest soon
  - Stocked with food, grateful for the good harvest they had
  - Farmers, Brewers, Bakers, Chefs, Hunters and Foragers on how hard they're working to prepare
  - Excited about the festival
- ✅Harvest Festival:
  - Low on food: hoping for a good harvest soon; traveling Vikings encouraging; a Wandering Trader giving the city their food, as on any visit while the city is low on food (see [In a City](EVENTS.md#in-a-city-1) in EVENTS.md), owning that it isn't much; praying to the harvest gods
  - Stocked with food: grateful for the good harvest; traveling Vikings and a Wandering Trader congratulating them; thanking the harvest gods
  - Hunters on their lox hunts
  - Farmers on how the farm work is going
  - Bakers and Chefs on how grateful they are
- The gate lines in [Gates](PLAINS_CITIES.md#gates) in PLAINS_CITIES.md
