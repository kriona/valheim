# Viking Villages - Jobs

Everything a PC or NPC Viking does in their village, with the numbers it goes by - NPC Vikings, the village's peaceful villagers, do most of the same jobs, and the ones that differ are in [NPC Vikings](#npc-vikings), and what a traveling Viking visiting the village does is in [Travelers](#travelers). [LOGIC.md](LOGIC.md) covers what their work adds up to and how they fight, get around and look after themselves, [QUESTS.md](QUESTS.md) what they do once they've left on a quest, and [DIALOG.md](DIALOG.md) what they say as they go about it.

Times of day are shares of the game's day, as the game counts it: 0.25 is dawn, about 6 in the morning, 0.5 noon and 0.75 nightfall, about 6 in the evening. Dusk is from 0.71, about 5 in the afternoon, until night. Seconds are real seconds - at the default day of 30 real minutes, each real minute is 48 game minutes.

## Every Job

Everything the Vikings do, most important first. What's higher up stops what's lower down: the jobs marked Always drop whatever a Viking is doing, by day a Viking picks the first of the numbered jobs they can do, and with no work they roll between the ones at the bottom, by weight - see [How a Job Is Picked](#how-a-job-is-picked) for the whole order. The NPC column says whether an NPC Viking does it too: Yes, No, or First for the village's chores, which a PC Viking leaves to an NPC Viking with nothing better to do (see [NPC Vikings](#npc-vikings)).

| Job | When | What they do | NPC |
| --- | --- | --- | --- |
| [Run out of flames](#run-out-of-flames) | Always | Run clear of a fire's flames | Yes |
| [Step away from poison](#step-away-from-poison) | Always | With Zombie Apocalypse, keep 3 m from poison clouds and corpses that might leave one | Yes |
| [Step away from wild beehives](#step-away-from-wild-beehives) | Always | Keep a meter out of a wild beehive's stings, unless taking it out | Yes |
| [Keep clear of roots](#keep-clear-of-roots) | Always | Back away from hostile roots, calling an archer to shoot them | Yes |
| [Put themselves out](#put-themselves-out) | Always | Run into water when on fire | Yes |
| [Drop what slows them](#drop-what-slows-them) | Always | Drop what they can't carry when they have to fight or run | Yes |
| [Shelter](#shelter) | Always | Run into a house from an enemy, and stay inside until the danger has passed | Yes - and only NPC Vikings do it |
| [Run home](#run-home) | Always | Run to the village's core when losing a fight or in danger outside | No - they [shelter](#shelter) instead |
| [Fight](#fight) | Always | Go after threats and help fellows who are attacked | No - they [shelter](#shelter), fighting back with their knife only when caught |
| [Wait for the dead](#wait-for-the-dead) | Always | Stand ready by a corpse about to rise | No |
| [Get off a roof](#get-off-a-roof) | Always | In a village, walk or climb down to the ground | Yes |
| [Get out of a pen](#get-out-of-a-pen) | Always | Leave a pen they have no work in | Yes |
| [Get out of the water](#get-out-of-the-water) | Always | Walk to dry ground | Yes |
| [Walk back](#walk-back) | Always | Return when more than 75 m past the village's edge | Yes |
| [Kiss their spouse](#kiss-their-spouse) | A city's married couple within 3 m of each other, as either goes to bed or leaves for work | Step in toward each other and kiss - going to bed, after a last chat | Yes |
| [Shake hands](#shake-hands) | A city's Jarl meeting and parting from the Dvergr envoy's Ambassador, the Jarl's spouse from the other mage keeping with the Jarl, its Merchant after a trade, and a free Viking you hold your hand out to | Step in and clasp forearms | Yes |
| [Kiss you](#kiss-you) | A free Viking who knows you well, when you lean in to kiss them | Step in and kiss | Yes |
| [Mourn the dead](#mourn-the-dead) | Day or night | Grieve by a fallen Viking of their village, then put away their gear | Yes |
| [Answer an emote](#answer-an-emote) | A free Viking, when you wave them over, sit, rest or dance near them | Come over, sit or dance with you | Yes |
| [Keep guard](#keep-guard) | In a village, during a raid | Stand around the fire, facing out, with their weapon drawn | No - they [shelter from the raid](#shelter-from-a-raid) |
| [Defend the city](#defend-the-city) | In a city, during a raid - and for its Adventurers in their work or free time, when a threat comes within 30 m of the city's edge | Hold the gate nearest the enemy, or in a raid shoot down from the walls | Only an NPC Elsa, from the walls - the rest [shelter from the raid](#shelter-from-a-raid) |
| [Shelter from a raid](#shelter-from-a-raid) | During a raid | Stand inside their house - in a city, work on inside the walls, and hide only from fliers or once an enemy is inside | Yes - and only NPC Vikings do it |
| [Lighten the load](#lighten-the-load) | Day or night, first | Put away or drop what they can't carry | Yes |
| [Host the Dvergr envoy](#host-the-dvergr-envoy) | A city's Jarl and Merchant while a Dvergr envoy's mages keep with them, and the Jarl's spouse with the Jarl, next | Keep to their house with the mages, the Jarl on the throne | Yes |
| [Pick up kill loot](#pick-up-kill-loot) | Day or night, next | Pick up what an enemy they fought dropped | Yes |
| [Put away what a quest brought home](#put-away-what-a-quest-brought-home) | Day or night, next | Store what a quest brought back | Yes |
| [Bring food after a respawn](#bring-food-after-a-respawn) | A city's Jarl, a PC Viking in their free time or a Watch Viking patrolling the streets, when a player respawns in the Player House after a death that drained their skills, day or night, next | Fetch food and potions, wait at the house's door and throw them to the player, then put back what's left and restock their own | Yes - only an NPC Jarl |
| [Take out a wild beehive](#take-out-a-wild-beehive) | Day, next | Shoot or strike a wild beehive they see near home, and bring its queen bee back | No - they [step away](#step-away-from-wild-beehives) from its stings |
| [Take out a spawner](#take-out-a-spawner) | Day or night, next | Shoot or strike a greydwarf nest, body pile or other spawner of monsters they see near home | No |
| [Celebrate in the plaza](#celebrate-in-the-plaza) | A city's Vikings and guests on the Harvest Festival's evening, from 21:00 to 22:00, and on a wedding's day from 17:00 to 18:20, next | Stand about the plaza's fire and mingle, and see the speech or ceremony and the fireworks | Yes |
| [Keep the city's watch](#keep-the-citys-watch) | A city's Watch on shift, day or night, next | Stand by a tower or gate, or walk the walls, the plaza or a harbor's decks | Yes |
| [Wait for the Dvergr envoy](#host-the-dvergr-envoy) | A city's Jarl in their work or free time while a Dvergr envoy is expected, next | Wait inside the gate | Yes |
| [Welcome a traveler](#welcome-a-traveler) | A city's Jarl in their work or free time, next | Go to a traveler new to the city, or a player they've never met inside the walls, and welcome them | Yes |
| [Mind the shop](#mind-the-shop) | A city's shopkeepers and Tavernkeepers when their schedule has them there, next | Stand at their own spot in their shop or tavern | Yes - and only NPC Vikings do it, since every shopkeeper and Tavernkeeper is one |
| [Fetch celebration gear](#fetch-celebration-gear) | A city's Vikings while it prepares for, holds or cleans up after a celebration, next | Fetch a Celebratory Cap and a Tankard, and take them back after | Yes |
| [Fetch and put back the fireworks](#fetch-and-put-back-the-fireworks) | A city's Jarl in their work or free time on a celebration's day, and after it, next | Fetch the fireworks for the show, and put back any left | Yes |
| [Hand over the wedding crowns](#hand-over-the-wedding-crowns) | A city's Jarl from when they're up on a wedding's morning, and in their work or free time after it, next | Hand each of the couple a Midsummer Crown, and put back any left or given back | Yes |
| [Wake up](#wake-up) | A city's Vikings getting up, next | Eat, fill their quiver, restock the day's food and mead from their home's food chests, then stand about at home | Yes |
| [Wait at the gate](#wait-at-the-gate) | A city's Farmers once their wake-up is done, and its Weaver on a day the flax is ready, next - and a Farmer inside the walls just before tending the fields, while an enemy is near | Be at the nearest gate with a farm outside by 5:55, and wait inside it for their work to start, chatting with a gate guard - or wait inside it until no enemy is near, then go back out to the fields | Yes |
| [See to a fire that's out](#see-to-a-fire-thats-out) | Day or night, awake, ahead of all other work | Build back the village's fire when it's destroyed, or stack it when it has burnt out | Yes |
| [Keep watch](#keep-watch) | Night | Patrol the village with a torch and wake it to danger | No |
| [Pick wisps](#pick-wisps) | Night, on watch in the Mistlands | Pick the wisps at the village's fountain and put them in a chest | No |
| [Sleep](#sleep) | Night | Go to bed, a chair or their house's floor | Yes - but a raid or the night watch's alarm wakes them (see [Shelter](#shelter)) |
| [Torches](#torches) | Dusk and night | Hold a torch, and craft one when short | Yes |
| [Teach a forsaken power](#teach-a-forsaken-power) | Dusk - in a city, free time, or at work with nothing to do | Use a power beside a Viking who doesn't know it | No - and they're never taught one |
| [Gather at the fire](#gather-at-the-fire) | Dusk | Stand or sit in a ring around the fire | Yes |
| [Tell a story](#tell-a-story) | Once an evening, with 3 of them gathered at a fire - never in a city | Tell the others a story, a line at a time | Yes - but none about their own adventures or fighting |
| [Clear the way for a quest](#clear-the-way-for-a-quest) | Day, while an enemy holds back a village's quests | Go after the enemy, so the quest can set out | No |
| [Leave on a quest](#leave-on-a-quest) | Day, first | Put away the loot they carry, pack what the quest spends, a tool, food and meads, then head out | Foraging, finding bees and trading only |
| [Eat](#eat) | Day 1, and dusk and night while awake | Eat from the chests when hurt | Yes |
| [Rest by the fire](#rest-by-the-fire) | Day 2, and in a city free time after dark | Sit by the fire when hurt until rested | Yes |
| [Keep their foods up](#keep-their-foods-up) | Day 3, and dusk and night while awake | Eat while there's food to spare | Yes |
| [Eat from a feast](#eat-from-a-feast) | In a city, first on waking up, and before keeping their foods up | Eat a serving of one of the city's feasts | Only a city's Farmers |
| [Keep warm](#keep-warm) | Day 4, and in a city free time after dark | Sit by a fire or go inside in freezing weather | Yes |
| [Get a hammer](#get-a-hammer) | Day, after keeping warm, with no hammer that works | Repair theirs, or take one from the chests, or craft one | Yes |
| [Get a missing weapon](#craft-a-second-weapon) | In a city, before putting away loot | Take a weapon from the chests, or craft one | No |
| [Go round the ripe beehives](#brew) | In a city, before putting away loot, once a beehive holds 3 honey | Take the honey from the beehives, the ripe ones first | Only a city's Brewer |
| [Wait at the gate, then tend the fields](#tend-the-fields) | A city's Farmers and Farm Guards in their work time, before putting away loot | Wait inside the gate while an enemy is near their farm, then harvest and plant | Yes |
| [Work the Meadows farm](#work-the-meadows-farm) | A Deep North city's first Farmer and first Farm Guard in their work time, before putting away loot | Go through the portal to the city's farm, and bring the harvest home | Only the Farmer |
| [Put away loot](#put-away-loot) | Day 5 | Put what they carry in the chests | Yes |
| [Pick up loot](#pick-up-loot) | Day 6 | Gather items lying around the village | First |
| [Swap capes](#swap-capes) | In a city, after loot, and as a quest to a freezing biome sets out | Take a lox cape from the Weaver Shop for the quest, leaving their own cape, and swap back once home - or get a linen cape there when they have none | Yes |
| [Get the Jarl's crown](#get-the-jarls-crown) | In a city, after swapping capes | Take a Midsummer Crown from the wardrobe when they have none | Only a city's Jarl |
| [Trade with the trader](#trade-with-the-trader) | Day 7 | While a wandering trader is there, sell them treasure, surplus and the dump pile, and buy what the village needs | First |
| [Set out the feasts](#set-out-the-feasts) | In a city, ahead of delivering food | Put a feast on each table without one | Only a city's Maintenance Worker, or the Baker with none at work |
| [Deliver food and mead](#deliver-food-and-mead) | In a city, ahead of cooking, in the last 1.5 hours of their work, and whenever the chest a food or mead comes from fills - for the Maintenance Worker, ahead of picking up loot when it can't wait, and otherwise after the fire and the lights, ahead of bringing in the flour. For the Jarl, in place of idling | Carry food and mead to the barracks, taverns and houses | Only a city's Chef, Baker and Brewer, and the Maintenance Worker and Jarl for the Chef and Baker |
| [Brew](#brew) | In a city, after cooking a meal | Tap the Brewery's ready fermenters, set the empty ones on their days, make mead bases and take the beehives' honey | Only a city's Brewer |
| [Fetch from the farm](#deliver-food-and-mead) | In a city, after cooking a meal - for the Maintenance Worker, after bringing in the flour | Carry onions and lox meat from the Farmhouse to the Cookhouse | Only a city's Chef and Maintenance Worker |
| [Fetch flour](#grind-and-spin) | In a city, after cooking and before a meal, while the chests hold too little flour for a bread dough | Fill the windmills and take out the flour they've ground | Only a city's Baker |
| [Cook](#cook) | Day 8 | Cook raw meat at the cooking stations | First |
| [Cook a meal](#cook-a-meal) | Day 9 | Make a meal at the cauldron or food preparation table | First |
| [Take up better gear](#take-up-better-gear) | Day 10 | Put on better gear from the chests | Only a strength belt no PC Viking wants, or any in a city, and a circlet for a city's Jarl |
| [Fill their quiver](#fill-their-quiver) | Day 11 | Take arrows from the chests | No |
| [Get food](#get-food) | Day 12 | Short of food, [hunt](#hunt) prey that drops it, or with none about, slaughter livestock | First, slaughtering only |
| [Slaughter](#slaughter) | Day 12, as part of getting food, and weight 60 with no work - in a city, day work while it's short of lox meat | Kill one of the village's livestock for its meat | First, with the village's butcher knife or their own knife - in a city, only its Farmers and Farm Guards |
| [Take the honey](#forage) | Day 12, after getting food | Take the honey once a beehive holds 3, that hive first - in a city, only its Foragers, while no Brewer does | First |
| [Provide food](#provide-food) | Day 12, after taking the honey | A village's Providers, until the chests hold 6 foods for each Viking: tend the fields, feed the hens, hunt prey that drops food and forage | Yes, but for hunting |
| [Make paths](#make-paths) | Day 13 | Hoe paths to new buildings, bridging water | First |
| [Build bridges](#build-bridges) | Day 13, after making paths | In a Swamp village, build a bridge to a place they'd have to swim to for a repair | First |
| [Repair the village](#repair-the-village) | Day 14 | Fix damaged pieces | First |
| [Clear snow](#clear-snow) | Day 15 | In the Deep North, knock heavy snow off pieces and the ground | First |
| [Repair their gear](#repair-their-gear) | Day 16 - below 60%, after getting a hammer, and before bed | Fix worn gear at the workbench, forge, black forge or galdr table | Yes - their clothes and knife |
| [Rebuild the fire](#rebuild-the-fire) | Day 17 | Build back the village's fire | First |
| [Take down a sitting log](#take-down-a-sitting-log) | Day 18 | Take down the logs by an old fire for their core wood | First |
| [Look after the cart](#look-after-the-cart) | Day 19 | Unload, fetch back or build the village's cart, and empty and take down old ones | First |
| [Build back a lost boat](#build-back-a-lost-boat) | Day 19, after the cart | Build back a boat of the village's that was lost on a quest | First - in a city, only its Maintenance Worker |
| [Build more chests](#build-more-chests) | Day 20 | Build a chest when the chests run low on room | First |
| [Feed a valkyrie](#feed-a-valkyrie) | In a harbor, ahead of rebuilding | Give a hurt, hungry valkyrie something to eat | Only a harbor's Maintenance Worker |
| [Fuel a shield generator](#fuel-a-shield-generator) | In a city, after feeding a valkyrie | Keep a city's shield generators full of charred bones | Only a city's Maintenance Worker |
| [Rebuild the village](#rebuild-the-village) | Day 21 - a pen's fence ahead of putting away loot | Build back destroyed pieces | First |
| [Stack the fire](#stack-the-fire) | Day 22 | Put wood on the fire | First |
| [Fuel the lights](#fuel-the-lights) | Day 23 | Put resin in the village's torches as they burn down | First - in a city, only its Maintenance Worker |
| [Add lighting](#add-lighting) | Day 24 | Build a torch by a door or along a path that has none | First |
| [Bring in the flour](#bring-in-the-flour) | In a city, after adding lighting | Empty the windmills and carry their flour to the Bakery | Only a city's Maintenance Worker |
| [Plant trees](#plant-trees) | In a city, after bringing in the flour and fetching from the farm | Replant the city's trees that were cut down | Only a city's Maintenance Worker |
| [Sort the chests](#sort-the-chests) | In a city, after delivering food - a shop's wood nearly out ahead of repairing, and the Bakery's lox meat nearly out ahead of picking up loot | Carry what's in the wrong chest to its own, and wood to the shops | Only a city's Maintenance Worker, and its Woodcutters for the shops' wood |
| [Get resin for the lights](#get-resin-for-the-lights) | Day 25 | Out of resin, hunt greylings or greydwarfs near the village for it | No |
| [Fill from the chests](#fill-from-the-chests) | With Torch Chores, on each of its rounds | Fill the village's fires and lights from its chests, without walking to them | Yes |
| [Craft arrows](#craft-arrows) | Day 26 | Make the best arrows the village can | Only a city's Smith |
| [Craft a torch](#craft-a-torch) | Day 27 | Make a torch when theirs is missing or worn | Yes |
| [Craft a second weapon](#craft-a-second-weapon) | Day 28 | Make a crude bow, or an axe or club | No |
| [Craft better gear](#craft-better-gear) | Day 29 | Make a weapon, shield or armor better than their own | No - in a city, only its Smith, for the chests |
| [Upgrade their gear](#upgrade-their-gear) | Day 30 | Raise a piece of their gear one quality | No |
| [Work toward the goal](#work-toward-the-goal) | Day 31 | Craft materials and forage flint, stone or embers for the village's goal | First |
| [Smelt](#smelt) | Day 31, for the goal - and in a city, after stocking tools too | Fuel and fill the smelters and kilns | First - in a city, only its Smith |
| [Fuel the oven](#fuel-the-oven) | Day 32 | From the Plains on, put wood in the oven once it's down to half | First - in a city, only its Baker |
| [Grind and spin](#grind-and-spin) | Day 32, after fueling the oven | From the Plains on, grind barley and spin flax | First |
| [Stock tools](#stock-tools) | Day 33 - ahead of Day 21 while the village has no axe | Make axes, pickaxes and cultivators for the chests, and in a city hammers, hoes and axes | First |
| [Line a weapon with silver](#line-a-weapon-with-silver) | Day 34 | With Zombie Apocalypse, line a weapon with silver | No |
| [Silver arrows](#silver-arrows) | Day 35 | With Zombie Apocalypse, take or craft silver arrows | No |
| [Tend the fields](#tend-the-fields) | Day 36 | Harvest the village's crops and plant the empty spots | First |
| [Feed the hens](#feed-the-hens) | Day 37 | Put down feed for the village's hungry hens, so they lay eggs | First |
| [Build a beehive](#build-a-beehive) | Day 38 | Build a hive with a queen bee | First |
| [Talk](#talk) | Day, weight 25, 65 for a city's Jarl, or 10 for a Dvergr | Chat with another Viking | Yes |
| [Pet animals](#pet-animals) | Day, weight 10 | Pet one of the village's livestock | Yes |
| [Stock the chests with wood](#stock-the-chests-with-wood) | Day, weight 15 - ahead of Day 21 in a Meadows village with no axe and too little wood for one | Gather wood from the ground into the chests | First |
| [Forage](#forage) | Day, weight 15, or 60 short of food | Pick honey, berries, mushrooms and flint | First |
| [Hunt](#hunt) | Day, weight 15, or 60 short of food | Hunt prey near the village, from the Plains on in parties | No |
| [Get rested again](#get-rested-again) | Day, weight 15 | Sit by the fire until rested | Yes |
| [Train](#train) | Day, weight 15 | Spar with the village's training dummy | No |
| [Keep a lookout](#keep-a-lookout) | Day, weight 10 | Stand a while up the village's tower, saying what they see | Yes |
| [Stroll](#stroll) | Day, weight 40 | Walk to an open spot in the village | Yes |
| [Stand about](#stand-about) | Day, weight 25 | Stand and look around | Yes |

## How a Job Is Picked

A Viking does one job at a time, and picks the next once it's done. A Viking who has just loaded stands about for up to a second before picking their first, so a village's Vikings don't all pick at once. What they pick goes in this order, the first that fits:

1. [Lighten the load](#lighten-the-load) when they carry more than they can - day or night, before anything else
2. [Keep guard](#keep-guard) while a raid is on the village - or in a city [defend it](#defend-the-city), which its Adventurers also do outside a raid
3. [Pick up kill loot](#pick-up-kill-loot) for 45 seconds after an enemy they fought dies
4. [Put away what a quest brought home](#put-away-what-a-quest-brought-home)
5. By day, [take out a wild beehive](#take-out-a-wild-beehive) they see near home
6. [Take out a spawner](#take-out-a-spawner) of monsters they see near home
7. At night: [put away](#put-away-loot) what they carry when food for a chest is among it, [eat](#eat) when hurt or [keep their foods up](#keep-their-foods-up) so they last until dawn, [craft a torch](#torches) when theirs won't see them through, then [pick wisps](#pick-wisps) or [keep watch](#keep-watch) for the watch, then once it's their bedtime [repair badly worn gear](#repair-their-gear) and [sleep](#sleep), or else [gather at the fire](#gather-at-the-fire)
8. At dusk: [take food off the cooking stations](#cook), [put away](#put-away-loot) what they carry when food for a chest is among it, so the village can eat it that night, [eat](#eat) when hurt or [keep their foods up](#keep-their-foods-up) so they last until dawn, [craft a torch](#torches), [teach a forsaken power](#teach-a-forsaken-power), then [gather at the fire](#gather-at-the-fire)
9. By day: the first of the [day's work](#day-work) they can do, in order
10. By day, with no work: one of the [rolled jobs](#rolled-jobs) at random, by weight

Other mods can add jobs (see [MODDING.md](MODDING.md#jobs)). Each comes ahead of the village's chores, just before [putting away loot](#put-away-loot), or after all of the day's work, or before the rolled jobs, by its own chance. One done before the rolled jobs is dropped for work like strolling is. Vikings do them by day - in a [city](CITIES.md#schedules) in their work time, or for one before the rolled jobs, their free time too - and never during a raid. A job can be for only one [added profession](MODDING.md#professions). With no work, those Vikings mind their profession's building through their work time.

On top of all of this come the things they do [whatever their job](#whatever-their-job) - running out of flames, fighting, running home and the like - which drop the job they're on. Once a fight is over, they pick a job again from the top.

A [city](CITIES.md#schedules)'s Vikings keep to their schedule first: right after putting away what a quest brought home, and going on with [bringing a player food after a respawn](#bring-food-after-a-respawn) when something cut it short, then putting back what's left of it and restocking, they go to bed by day when it says, [keep the city's watch](#keep-the-citys-watch) on their shift, [mind the shop](#mind-the-shop) when it has them there, and while getting up do their [wake-up jobs](#wake-up) and nothing else. Of the village's chores, each takes on only their own profession's, in their work time (see [The People](LOGIC.md#the-people) in LOGIC.md), and the Maintenance Worker also [sorts the chests](#sort-the-chests).

They look again while they're at a job:

- Every second, in a city, for a player who respawned in its Player House and needs [food brought](#bring-food-after-a-respawn) - the one Viking picked drops what they're doing
- Every 2 seconds, for a body of the village's to [mourn](#mourn-the-dead)
- Every 5 seconds, by day, a Viking standing about, strolling, petting an animal or keeping a lookout looks for work, and drops what they're doing for it - a Viking talking isn't pulled away for work. By day, one standing about, strolling, petting, keeping a lookout or picking up loot also drops it to take done food off a cooking station before it burns - in a [city](PLAINS_CITIES.md#chef), only the Chef and Baker in their work time, who do all of its cooking, each at their own stations
- Every 5 seconds, by day, a Viking who's freezing at any job but eating, resting, keeping watch or lightening their load drops it to [keep warm](#keep-warm)
- Every 5 seconds, for loot after a fight - see [Pick up kill loot](#pick-up-kill-loot) and [Pick up loot](#pick-up-loot)
- Every 5 seconds, by day, a PC Viking at a job they'd drop for loot after a fight, or foraging, looks for a wild beehive near home to [take out](#take-out-a-wild-beehive)
- Every 5 seconds, day or night, a PC Viking at a job they'd drop for loot after a fight, or foraging, looks for a spawner of monsters near home to [take out](#take-out-a-spawner)
- Every 5 seconds at dusk, a Viking gathered at the fire looks for someone to [teach a forsaken power](#teach-a-forsaken-power) - and a city's Vikings with nothing to do in their free or work time, whatever the hour

Dusk ends most of the day's work: hunting, foraging, tending the fields, feeding the hens, stocking wood, picking up loot (but not after a fight, and food they carry for a chest is still put away), crafting weapons and gear, upgrading, smelting, silver-lining, making paths and building bridges and beehives stop as dusk comes. A [city](CITIES.md) is lit through the night, so its Vikings craft, upgrade and line gear after dark too. Repairing, rebuilding, stacking the fire, cooking, crafting arrows and talking are finished first.

### A Few at Once

Some jobs only a few Vikings of a village do at once, counted across every player's game:

| Job | How many at once |
| --- | --- |
| Stock the chests with wood | 1 for every 4 Vikings, or part of 4 |
| Forage | 1 for every 4 Vikings, or part of 4 |
| Tend the fields | 1 for every 4 Vikings, or part of 4 |
| Hunt | 1 for every 5 Vikings, or part of 5 - a hunting party's members aside, who are never NPC Vikings |
| Pet animals | 1 for every 6 Vikings, or part of 6 |
| Build a beehive, make paths, build a bridge, feed the hens, train, pick wisps | 1 |
| Craft a second weapon, craft better gear, craft for the goal, stock tools | 1 between them - in a city, what the Smith crafts for the chests doesn't count |
| Upgrade gear, line a weapon with silver | 1 between them - in a [city](CITIES.md), 1 for every 25 Vikings, or part of 25 |

A village's [Providers](#provide-food) take a place at hunting, foraging and tending the fields ahead of the rest: for them, only the other Providers doing it count.

A cooking station, cauldron, food preparation table, mead ketill, smelter, windmill, spinning wheel, oven being fueled or fire being stacked is held by the Viking at it, so no other Viking uses it until they're done - or 90 seconds after they stop keeping their hold on it, when they die, say. Any number of Vikings and players use a workbench, forge or other crafting station at once (see [Where They Stand](#where-they-stand)). A piece to repair or rebuild, loot and wood on the ground are each worked on by one Viking at a time.

### Leaving the Village

In a village of more than 2 Vikings, a Viking only goes out of the village for wood, loot, prey or forage while another Viking is at home - inside the village and not heading out. Otherwise they look for it inside the village only.

A city's Viking whose profession keeps them in the city, or the city and its farms, never goes out of the village for any of these, and gives up a walk at any job to a spot past where their profession goes - all but leaving on or coming home from a quest, coming to a player, keeping guard, mourning, picking up loot after a fight, taking a farm tool to a Farmhouse, guarding a Farmer working late and bringing food to a player who respawned in the Player House (see [The People](LOGIC.md#the-people) in LOGIC.md). They only eat from and put things in chests where their profession goes. Inside the city every Viking at a job walks along the roads to anywhere over 12 meters away, rather than between the buildings - but for a spot up on the walls they're up on already, which they walk to along the walkway.

Out of the village, a Viking after wood, loot or forage who finds an enemy within 50 meters drops it and [runs home](#run-home). A single greyling with nothing else near doesn't count - they fight it. Harmless prey doesn't count either - an animal that only runs, like a deer, or a boar, neck or hen that isn't alerted.

### Chests

The Vikings use any chest in the village's rings or inside one of its houses that's open to everyone, whoever built it - not a cart, ship or tombstone, one you've kept them out of with K (see [Village Chests](LOGIC.md#village-chests) in LOGIC.md), one a player has open, or one whose player is within 6 meters of it. Vikings reach into a chest together, so they never wait for each other. The exception is on a server, where each player's game runs the Vikings near them, and Vikings run by different games take turns. They reach a chest the way you do: within 3.5 meters of their eyes and 5 of their feet, with nothing in between, so never through a floor, wall or door. Other Vikings, players, crops, plants, items lying about and hanging decorations, like garlands, mistletoe and banners, don't block their reach. They walk toward the nearest [good spot](#where-they-stand) by it, on the chest's floor or the floor below it and never on a floor over it, so a chest stacked on or beside another, under a shelf of them or high on one, is reached from the floor in front. They use it as soon as they reach it on the way, reaching in for 0.8 seconds, which also merges its part-stacks. One passing under that spot in the room below a chest upstairs, or over it on the stairs above a chest downstairs, more than 1.5 meters below or above it, follows their way on to it rather than stopping there.

They keep their chests tidy:

- Each chest keeps a slot free for wood until it holds some, and one for food until it holds some
- Wood fills at most half of a chest's slots
- Anything else only tops up its stacks, or goes in as a new stack when the chest has none of it and the village's chests hold fewer than 2 stacks of it. They keep 3 axes and 4 pickaxes, a torch for each of the village's Vikings, at least 2 - only 2 in a [city](CITIES.md) - and every piece of other gear - armor, shields, weapons, trinkets and belts - while the chests have room, for a Viking who takes it up later
- A village keeps all its coins while its chests have room, at most one stack in each chest
- What doesn't fit anywhere is dropped outside the village to despawn, on the village's pile - see [Put away loot](#put-away-loot)

### Where They Stand

A Viking walks to a good spot to use a chest, cooking station, cauldron or crafting station, or any other piece in a house, like a fermenter, smelter, fire or light:

- They reach the thing from it, with nothing in between
- It's on the floor of the house the thing is in, with a way to it that never leaves the house - so never outside a wall, or in a gap behind a hearth they can't get into. Outdoors, it has a way to it from the village's open ground, or is in the same pen
- It's at least a meter clear of every fire's flames, lit or not

With no good spot, they take one in the house nearer a fire, but never in its flames, and then one outside the house. With none of those, they walk as near the thing as they can.

At a workbench, forge or other crafting station, each Viking works from their own spot, at least 0.9 meters from any other Viking or player there, and keeps it until they leave. The first takes its front, and the rest the next free spots around it. With every spot taken, they share the front.

They sit down on a chair or bench in a house from the floor beside it, on the same side of the wall.

### Taking From Another Viking

A Viking who needs something to cook, make a meal, grind or feed the hens takes it from another Viking of the village when no chest holds it. They walk up to the nearest Viking who carries some and reach out for 0.8 seconds. This works on a server too, when a different player's game runs the other Viking.

- A Farmer or Farm Guard gives only what they carry beyond what the fields still take to plant (see [Tend the Fields](#tend-the-fields)), and anyone tending the fields does the same
- Any other Viking gives all the loot they carry, except while cooking, making a meal or delivering. In a city, the Chef, Baker and Brewer never give
- A Viking they can't catch within 45 seconds, or who gives nothing, they leave alone for 60 seconds

What the Farmers carry counts with the chests toward what the fields hold back for planting, so the chests needn't hold a second set of it.

### Wood

The wood for rebuilding, stacking the fire, arrows, torches and crafting comes from the village's chests first, smallest stack first, then branches and wood on the ground within 60 meters past the village's edge - carrying up to 20 at a time, or all a job takes when that's more, like a windmill's 30. Only for rebuilding do they take wood that leaves them encumbered (see [Rebuild the Village](#rebuild-the-village)). It's always plain wood: fine wood and core wood are harder to come by, so they never spend either as wood, keeping them for recipes that ask for them by name, and put any they find away as loot.

A Viking who finds no wood skips work that takes it for 60 seconds, unless they carry some or a chest has some - each Viking for themselves.

### Giving Up

A Viking works at a workbench, forge or other crafting station the way you do: within the distance the game lets you use it from, like 2 meters for a workbench and 1.7 for a forge, with nothing between their eyes and it. They walk to a [good spot](#where-they-stand) 1 to 1.4 meters in front of it, the way it faces, and work at it as soon as they're near enough - or from behind it when there's none in front, like a forge in a city building built mirrored, which faces the wall behind it, or else at its ends. A cauldron over a fire they also work at from their spot outside its flames. They reach a cooking station, smelter, kiln, windmill, fermenter, beehive, fire, light, bed, item on the ground or something to pick, like a crop or berries, the way they reach a chest (see [Chests](#chests)): within 3.5 meters of their eyes, with nothing in between. They walk toward it and use it as soon as they reach it on the way. They swing a hammer the same way, but from within 8 meters as you do, at a piece to repair, clear of snow or take down, or at the spot where they build one. Once they're at the spot they walked to for it, they reach a piece high above them, like a roof, as long as nothing is in between. Something a Viking can't get to - a chest, as well as one they've walked up to only on the floor under or over it, an item, prey, a cooking station, a crafting station they were going to work at, or were freed on the way to (see [Getting Around](LOGIC.md#getting-around) in LOGIC.md), or one still behind a wall once they've reached its front - they leave alone for 60 seconds, and a piece to repair or clear snow off for 5 minutes - for that work alone, so a chest they couldn't get to to repair is still one they eat from, store in and take from. Once 3 tries by at least 2 Vikings have failed within 10 minutes, every Viking leaves it alone for 30 minutes, then an hour, and so on up to 2 hours each time it happens again, and a Viking whose own 3 tries have failed within 10 minutes leaves it alone the same way, whether or not anyone else tried. Neither counts a chest, a cooking station, or a try by a Viking stranded off the ground they walk on - up on a roof, say - or held up in or at another house more than 2 meters from it, who only leaves it alone for the 60 seconds, nor a try at something where the game hasn't yet worked out the ground around it for walking, as just after a city's Vikings move in, after which that Viking leaves it alone for only 5 seconds, nor a city's Viking setting out to repair or clear snow off a piece their profession keeps them from walking to (see [Repair the Village](#repair-the-village)), who only leaves it alone for the 5 minutes.

A Viking who walks for 10 seconds without getting half a meter nearer gives up on where they were going - moving a meter counts as getting somewhere, since the way can lead away first, but one pacing back and forth for 30 seconds without getting half a meter nearer or going 4 meters from where they were gives up too. A walk put off for more than 5 seconds, for a fight or other work, counts from the start again when they take it up. After 3 seconds held up, they open or close a door beside them, or jump a low obstacle like a pen's fence, up to 3 times - one going into a pen with a gate goes in through it, opening and closing it like a house's door, and one going into a pen with no way in walks first to a side of its fence low enough to jump and jumps from there, choosing one they could jump back out over when there is one, and one shut in a pen who can't jump the way they're going goes over the lowest side around them that leads out, climbing it at once when it's too high to jump and no more than 2.5 meters above their feet, and otherwise climbing over on their 4th jump out, however far apart the jumps come - and after 1 second, they ask Vikings standing about, strolling, talking, petting an animal or standing at the fire within 2.5 meters ahead of them to step 2 meters aside. A way on that runs through the fence of a field or pen against their knees, coming out within a meter past it, counts as no way around, so they jump it.

A ward keeps the Vikings from repairing, rebuilding, clearing snow and taking down logs inside it, the same as it keeps out players it doesn't permit.

## Whatever Their Job

These come before any job, in this order, and drop the job they're on.

### Run Out of Flames

Within half a meter of a fire's flames, checked 5 times a second, they get up and run straight away from the fire's middle - even in a fight - until they're a meter clear. Not while sitting or lying. When something in their way - like the cauldron's extensions - keeps them from getting a quarter meter farther for 1.5 seconds, they stop there if they're past half a meter of the flames. Nearer than that, they turn along the flames' edge, 45, 90 or 135 degrees to either side, nearest straight out first, the first way with open ground along it that's past half a meter of them - looked for every 1.5 meters along it, out as far as the flames reach from the fire's middle and 2.5 meters more, so a Viking pinned between a hearth and the wall behind it finds the floor clear of the flames along the wall, and never past a wall in the way. When there's no such way, or it's blocked too, they walk a path to the nearest of 12 spots in a ring around the fire, half a meter past where they'd stop, that's on open ground clear of the flames, with nothing solid between them and the path's first corner - off the floor's paths behind a hearth, the nearest path can start on the far side of the wall. When there's no path there either, or it's blocked too, they give up on the flames for 5 seconds so they can walk out another way.

### Step Away From Poison

With Zombie Apocalypse, a poison cloud, or a zombie's corpse that might leave one, within 3 meters has them run straight away from it - even in a fight - until they're 3 meters clear. They keep their job and pick it up again once they're clear, unless they were sitting or lying down.

When their job takes them to a spot within 3 meters of poison, they stop a meter short of where they'd have to step away and wait for it to go - a cloud only lasts moments. After 10 seconds they give up on the spot, the way they give up on one they can't reach, so a watch goes on to its next stop and loot is left alone for a while.

### Step Away From Wild Beehives

Within a meter of the reach of a wild beehive's bees - 4 meters from the hive - they run straight away from it, even in a fight, until they're out of it, unless they're [taking it out](#take-out-a-wild-beehive). They keep their job and pick it up again once they're clear, unless they were sitting or lying down. This is how NPC Vikings deal with a wild beehive, and a PC Viking who's left it alone for a while after giving up on it.

### Keep Clear of Roots

A hostile root within 6 meters has them back straight away from it, even in a fight. An archer keeps shooting it from there, outside its lash. One fighting hand to hand calls the nearest archer of the village to it once a root is within 15 meters - at most every 15 seconds - who goes after it, or with no archer in the village, warns the others to keep clear.

### Put Themselves Out

On fire and out of the water, they look every 2 seconds for water deep enough to soak them - at least 0.4 meters - within 24 meters, never the Ashlands' boiling sea, and run into it, even in a fight.

### Drop What Slows Them

Carrying more than they can with an enemy to fight or while running away, they drop the heaviest of what they can spare on the spot, only as much as takes them back under what they can carry, for a fellow to carry off later. A city's Merchant only does while rebuilding a piece, and otherwise keeps what players traded them until they reach a chest (see [Lighten the Load](#lighten-the-load)).

### Run Home

Home is the village's core, not its edge. A Viking away from it runs home:

- Foraging, when an enemy goes for them or they were hurt in the last second
- Out of the village for wood or loot, when an enemy goes for them - or for wood, loot or forage, when an enemy is within 50 meters
- Hunting, below half their health, or when an enemy that isn't their prey or a greyling goes for them
- Fighting, checked twice a second, the first of these:
  - Badly hurt (see [Hanging Back](#hanging-back)) - and a hunter below half their health too
  - A PC Viking within 15 meters is badly hurt and away from home too - they run home with them
  - 4 or more enemies that fight back within 15 meters
  - No PC Viking within 15 meters, and hurt in the last 5 seconds - unless they're hunting or it's a lone greyling
- Past the village's edge, fighting a [tough monster](#fight) they aren't charging with enough fellows
- Outside a city's walls at night, outside a raid, with an enemy to fight or hurt in the last 5 seconds - they run in through the nearest gate with guards, waving as they come for the guards to open it, until they're 3 meters inside the walls, clear of the gateway, and a Farmer or Farm Guard working late stops for the night (see [Picking Fights](LOGIC.md#picking-fights) in LOGIC.md). With an enemy on their way to a gate kept shut because of it, they fight as they would by day. A Farm Guard working late beside a Farmer still outside stays to fight, running in only when wounded or from a monster too tough for them. A Farm Guard who runs in keeps working late while a Farmer of their farm still does

A lone greyling never sends them home: they fight it - but outside a city's walls at night they run in from it too.

Past the village's edge - for a city, past its walls and farms, out to 4 meters past a farm's ground and its path - they never call for help, neither by being hurt nor by shouting, so the Vikings at home aren't drawn out after them. Through a raid they're ready for, they still call from within 20 meters past the edge, and in another village they call its Vikings.

They run without fighting to the village's rally point - 4 meters from the fire, or when the fire is fenced in or gone, the doorstep of an outer door on a house's ground floor - shouting for help every 6 seconds, once they're back where they can call, while an enemy that fights back is within 15 meters. One who ran for being alone stops as soon as a PC Viking is within 15 meters; the rest keep running until they're home. At home, with none of the village within 6 meters, they run on to the nearest, and then turn to fight. One who can't get home - stuck for 10 seconds - stands and fights.

### Fight

They go after an enemy when it's a threat: inside the village, within 10 meters, alerted, after someone, or attacking a building. At night, only one inside the village, or after them or someone or something in the village, is a threat - the night's monsters outside that leave the village alone are left alone, unless they attack a Viking or the Vikings are called to help. In a city at night, outside a raid, a Viking inside the walls, on the ground or off duty up on the walls, leaves every enemy outside them alone, calls for help and the city's call to get up included, and lets go of one they were already after unless it's within 6 meters or they were hurt in the last 5 seconds, while the guards on watch up on the walls, towers and gates shoot those within 30 meters (see [Picking Fights](LOGIC.md#picking-fights) in LOGIC.md). They leave alone:

- Animals that only run, like deer, hares and birds - unless it's the prey they're hunting, or a zombie
- Animals that run from people until they're alerted, like boars and hens, until they are - unless it's the prey they're hunting, or a zombie
- Leeches that haven't hurt a player or Viking yet
- Sleeping monsters, and for one fighting hand to hand, those swimming or in water more than a meter deep
- The village's livestock, unless they're slaughtering it

Archers go for enemy archers first, as though they were a fifth nearer.

They come to help:

- A player, PC Viking or NPC Viking hurt by a monster calls the PC Vikings within 30 meters, who drop what they're doing and go after the attacker - unless they're already fighting a nearer enemy. So does a monster hitting a building in a village
- Once a second, a Viking with no enemy, awake and above three quarters of their health joins a PC Viking they can see within 20 meters fighting an enemy within 30 meters of them

They leave a hunter's prey to the hunter and their [hunting party](#hunting-parties), even once it turns on the hunter. Its hits on those hunting it call no one. It's everyone's fight once it goes after someone who isn't hunting it or attacks a building, or once the hunter shouts for help or drops below half their health.

They leave an enemy to the others once enough are after it - as many as it takes to fight it and one more, never fewer than 2 - unless it's after them. In a city, outside a raid, they leave one outside the walls to the gate guards on watch when there are that many of them near it (see [Picking Fights](LOGIC.md#picking-fights) in LOGIC.md).

They give up on an enemy more than 40 meters past the village's edge - 70 for one that hurt them, that they were called against or joined against in the last 15 seconds, and 80 for the prey they're hunting - and on a monster that throws them faster than 24 meters a second as soon as it's past the edge. They don't swim after an enemy out in deep water: one without a bow leaves it alone, and an archer shoots it from the shore while it's within 20 meters, leaving it alone too once they're swimming themselves. One who finds themselves swimming in a fight, where they can't attack (unless Water Tools is on), swims for the dry ground within 16 meters with the shortest way there and leaves that enemy alone for 30 seconds - unless it comes within 4 meters of them, or within 20 of an archer. One fighting hand to hand goes around or over a pen's fence between them and an enemy within 8 meters, for up to 10 seconds, jumping it after 3 seconds getting no nearer.

They switch to their bow when 3 or more of their fellows are already at the enemy, they can't walk to it, it's flying or in deep water, or they're luring it.

They call an enemy out by name at most every 15 seconds each - 2 seconds apart from any other Viking's call, and not the same enemy again for a minute.

#### Tough Monsters

A monster is tough when it would take more of a Viking's swings to bring it down than of its hardest hits to bring down the Viking, each through the other's armor - a swing with the weapon they'd fight with, a bow counted at 60% for shooting more slowly, and fists only with no weapon - and a monster's bow with the best arrows it carries, and a zombie Viking's hits by its skill and its biome's melee scaling, or by its biome's punch when it fights with its fists. It takes 1.25 times the square root of those odds in Vikings like them to fight it - rounded up, and never more than half again the odds - so a troll takes about 5 Vikings of the Black Forest, and those gathered against it go by the harmonic mean of what each works out, rounded up, so each brings its share. One who works out more than the village's loaded PC Vikings takes cover on their own and isn't counted. Until that many PC Vikings of the village who aren't badly hurt, in bed or resting are near and after it, they keep clear, as long as enough are near enough to come - within 30 meters, or taking cover from it - or an archer can shoot it - one within 30 meters of it whose shot at it, once weighed, isn't blocked with no spot to shoot from:

- The Viking it's after lures it, keeping 1.5-4 meters beyond its reach, backing off at a run and turning 70° aside when the way back leads into a city's moat or off ground they can walk on, or gets them nowhere, and standing to fight when every way back is blocked
- The rest keep 8 meters beyond its reach, or as far as the lure plus 3 meters, up to 22 - archers shooting, the others facing it
- Gathering against one that shoots or throws, they all keep at least 20 meters from it, facing it without shooting
- They shout for help
- One coming at a Viking - within 25 meters and after them - or hurting them, more than 3 meters nearer than the monster they're after, is turned on in its place

A monster that shoots or throws, or runs more than 5% faster than the Viking - a flyer at its fast flight - isn't lured: with too few near enough to come, they take cover in their house instead, or the nearest house 20 meters or more from it when it's within 20 meters of their own, shouting for help and fighting back only when caught - and so do they against any tough monster that takes more Vikings than the village has loaded. They only take cover from one within 30 meters of them or after a Viking. Any other they let go for 10 minutes, until it comes that near or goes after a Viking.

Archers don't hide from one that shoots or throws, like a troll, when as many of them can shoot it as it takes Vikings to fight it. Those within 30 meters of it shoot it together from 8 meters beyond its reach, and keep on while they're no more than one short. They still take cover from one that runs faster than them.

Once enough have gathered, they all charge, and keep on while they're no more than one short, unless they're badly hurt. With neither enough fellows nor an archer who can shoot it, against one they could lure, they fight it anyway.

A monster whose hardest hit throws a Viking faster than 24 meters a second - its attack's push times 2.5 over their body's mass, less for gear that slows them, as the game pushes you - is fought hand to hand by a Viking who can't block it only in a charge, tough or not. They charge it once it's down to a third of its health and as many as it takes to fight it, at least 2, are near and after it. While it's after no one, archers sent after it wait 20-22.5 meters beyond its reach until as many archers as it takes are there, for up to 60 seconds after the last came, and go in at once when it goes after anyone. A city doesn't send archers it outruns with their bow in hand until it's down to a third of its health, when they come to charge it. Archers shoot it from 8 meters beyond its reach, the Viking it's after keeping that far off too, and with no archer who can shoot it, or when it can't be lured and too few archers can shoot it together, they take cover from it. They give it up as soon as it's past the village's edge.

A Viking with a shield and a one-handed weapon can block a monster when its hardest hit, against their shield's block power with their Blocking skill (power plus half again at full skill), lets through less than half their stagger line, a blocked hit - its push cut by the share of block power the hit took - throws them at 24 meters a second or less, and what gets through, past their armor, takes 4 hits or more to bring them down. Short of enough to charge - or until it's weak enough to charge, for one that throws them far - the one within call who can take the most blocked hits holds a tough monster off: they walk in to their weapon's reach, hold their shield up, and swing only when it's staggered or within 0.8 seconds after its attack ends, while the rest keep 8 meters beyond its reach and shoot. Never a flyer.

#### Hanging Back

A Viking is badly hurt below 1.5 times the hardest hit, through their armor, of an enemy fighting within 15 meters - at least a quarter of their health and at most 60%, rechecked twice a second in a fight and back to a quarter out of one. A badly hurt Viking at home hangs back until they're 15% of their health above that line - 40% when it's a quarter - as long as at least one fellow above half their health is within 15 meters and the enemies within 15 meters don't outnumber them - otherwise they fight on. Hanging back, they shout for help every 6 seconds.

An archer hanging back:

- Shoots the nearest enemy within 20 meters, moving for a clear shot but never nearer the enemy or out of the core
- Backs away from an enemy within 8 meters until it's 11 meters off, and from one that shoots or throws and is after them until it's 20 meters off
- Keeps shooting from up on a city's walls, however near the enemies below come

One without a bow or arrows:

- Keeps 5 meters from enemies that fight hand to hand and 20 from those that shoot or throw, stepping back 3 meters at a time, across the core when a step would leave it
- Runs from any enemy within 20 meters that's after them, for 3 seconds after it stops coming
- Otherwise strikes an enemy within 15 meters that's after someone else from behind - circling 4 meters out without crossing in front of it, then closing in once within 50° of its back

### Wait for the Dead

With nothing to fight and awake, a corpse about to rise within 25 meters - and no more than 40 meters past the village's edge - has them stand 1.5-4.5 meters past the reach of what it rises as, with their weapon drawn, facing it. Only as many come as it takes to fight the zombie and 1 more, at least 2, and the rest keep at what they're doing. The corpse of a Viking draws everyone. The one who killed it always comes, and stands 4 meters past its reach, since the zombie goes after them first. The first to stand ready by one of their own village says goodbye. As it gets up, a melee fighter stands 1.5 meters past its reach and an archer where they stand, both backing away when nearer. They keep 8 meters past the reach of a zombie they'd keep clear of in a fight (see [Fight](#fight)). Once it's up, they go for it. This comes before mourning and every job, keeping guard included.

### Get Off a Roof

Out of a fight - with no enemy as their target, not waiting for the dead, not aiming at a bird or prey, not ready for a raid and with no deathsquito after them, even while alerted or just hurt - a village's Viking on a roof heads for the nearest ground within 10 meters, however far below them, that's out of any pen, clear of fires, open to the sky rather than under the roof and has a way to the village's open ground, checked every second. When it's within a meter of them seen from above, or 1.5 meters or more below them within 3 meters, they climb straight down to it; otherwise they stop what they're doing and walk there, climbing down to it when walking leaves them still on the roof - standing over it, or getting no nearer for 10 seconds. With no such ground, they give up for 15 seconds. A [city's](CITIES.md) Vikings walk its roofs, so they never need to get off one.

### Get Out of a Pen

With no danger near, checked every 2 seconds, a Viking in a pen leaves it for the rally point, jumping the fence when there's no other way out - unless they're in it to forage, pet an animal, pick up loot or wood, stack a fire, slaughter, repair a piece they can only reach from inside it, build back a piece of its fence, wall or gate with the wood for it in hand, or shake hands with someone in it or have their hand shaken there (see [Shake Hands](#shake-hands)) - one carrying loot to the chests leaves too. In the village, a pen is anywhere open to the sky with no way to the village's open ground, so a big pen's far side counts as well as a small one. A spot in a house that its outer doors lead to never counts, like a balcony upstairs while the doors are shut for the night. They keep heading out until they're at the rally point, give up, or have a way there, checked every 2 seconds. A city's Viking outside its walls goes by the open ground past the moat outside the nearest gate instead, since the gates shut at night - out there, only somewhere fenced off from the ground outside counts, like a pen of a farm outside the gates, and one shut out at night walks in by calling at the gate (see [Gates](PLAINS_CITIES.md#gates) in PLAINS_CITIES.md). One who gives up still shut in is put at the nearest spot within 9 meters with a way to that open ground - or, with no such spot, stays where they are until they've tried to walk for a minute and a half without getting anywhere, and are freed like any other Viking held up that long (see [Getting Around](LOGIC.md#getting-around) in LOGIC.md).

### Get Out of the Water

Standing in water at two checks 3 seconds apart, having moved less than a meter, they walk to the dry ground within 16 meters with the shortest way there, outside any pen, or up the stairs at the end of a village's dock when that's shorter and they aren't under them. With none, they give up for 20 seconds.

Swimming with less than half their stamina left, and too little to get across, they swim for ground they can stand on within 32 meters, the shallows included - even while running from an enemy. About to wade ashore on their way, they carry on. They pick the ground with the shortest swim to it, going around a dock in the way, or the stairs at the end of a village's dock when that's a shorter swim. Under or right beside the stairs, they swim for the shore instead. With none, they swim on and look again every 3 seconds. When they can't get there, held up for 10 seconds, or can't stand up there within 3, they make for other ground more than 8 meters from it, up to 3 in all before they give up and look again 3 seconds later. They wade on until the water is shallow enough to stand in through the waves, settling for deeper ground when their stamina won't get them that far. Once there, they drop what weighs them down and rest until they have all their stamina back, for up to 40 seconds, unless an enemy is after them. On a swim home longer than their full stamina lasts, they only make for ground nearer home, until they have no stamina left. Then any ground will do, even back where they set out.

When the ladder of a boat within 32 meters is a shorter swim than any ground, they climb aboard and rest on its deck instead, on any boat that isn't under way, yours included. Rested, or after 40 seconds, they jump off and swim to the nearest land their stamina gets them to, on the way home land nearer home when they can. If the boat sails off with them, they stay aboard until it has stopped within 30 meters of land for 3 seconds and they've rested.

### Walk Back

More than 75 meters past the village's edge with nothing to fight, they run back to the rally point, stopping as soon as they're inside the village. Shaking hands, or having their hand shaken, they finish first (see [Shake Hands](#shake-hands)) - and so does a city's Viking past where their profession goes.

A city's Viking past where their profession goes - outside the walls, or past the farms for those who go out to them - walks back to their home's doorstep once nothing keeps them out there, checking every 2 seconds, and stops as soon as they're back within it. One who gives up the walk, finding no way back, goes about their jobs for 10 seconds before looking again.

### Kiss Their Spouse

A city's married couple kiss as either goes to bed - after a last chat when they can have one (see [A Couple's Chat](#a-couples-chat)) - and as either leaves for work in the morning, when they're within 3 meters of each other, both awake and neither fighting (see [Marriage](CITIES.md#marriage) in CITIES.md). Both stop what they're doing, step in toward each other for up to 2.5 seconds until they're half a meter apart, and kiss with the wedding's kiss (see [Wedding](EVENTS.md#wedding) in EVENTS.md), one heart rising over them. They stand facing each other for the 4 seconds it lasts, then carry on - to bed, or to work.

### Shake Hands

A city's Jarl and Merchant shake hands with those they deal with, dropping what they're doing, and every Viking shakes hands with the visitors they greet (see [The People](LOGIC.md#the-people) in LOGIC.md for the handshake itself):

- **Greeting visitors**, without leaving the talk: the first time one of the village's Vikings and a traveler, a wandering trader or their guard talk, whoever starts it steps in and shakes the other's hand as the talk starts - but not with one who sits by the fire through it (see [Travelers](#travelers) and [Wandering Traders](#wandering-traders)) - and a Viking who comes up to greet one of a Dvergr envoy steps in and shakes their hand as they get there, then talks, unless they sit in a chair (see [Dvergr Envoys](#dvergr-envoys))
- **The Jarl** shakes the hand of the Dvergr envoy's Ambassador as the two meet inside the city's first gate, and again as they part there - and the Jarl's spouse that of the other mage keeping with the Jarl (see [Host the Dvergr Envoy](#host-the-dvergr-envoy)). A traveler they welcome standing they shake hands with without leaving the talk, stepping in as the welcome starts, and you right after they welcome you on your first visit (see [Welcome a Traveler](#welcome-a-traveler))
- **The Merchant** shakes on each trade: with a wandering trader once they've traded with them (see [Trade With the Trader](#trade-with-the-trader)), with the Dvergr mage they strike their deal with once the two have talked it over (see [Host the Dvergr Envoy](#host-the-dvergr-envoy)), and with you once you close their shop, when you bought or sold something there you didn't trade back (see [The City's Merchant](TRADER.md#the-citys-merchant) in TRADER.md)
- **You**, when you hold out your hand to a Viking in their free time who isn't in a seat (see [Emotes](LOGIC.md#emotes) in LOGIC.md)

They walk to within 1.5 meters of whoever they shake hands with - when they're no more than 8 meters off - and step in for up to 2 seconds until they're 0.75 meters apart - 0.85 with one of the Dvergr, 1 when they kneel to them, and 0.95 between two, whose cloaks stand out wider - slowing to a quarter of their walk over the last half meter so they don't bump into them, then clasp forearms and stand facing them for the 3 seconds it lasts - kneeling to one of the Dvergr half a second before and standing back up after, so it lasts 4.3 (see [LOGIC.md](LOGIC.md)). They give up after 15 seconds of not getting to them, or once they're more than 16 meters off. A Viking or one of the Dvergr they go to stops and stands facing them until they're done.

### Kiss You

A Viking in their free time who isn't in a seat and knows you well - an old friend - kisses you back when you lean in to kiss them (see [Emotes](LOGIC.md#emotes) in LOGIC.md), dropping what they're doing. They walk to within 1.5 meters of you when you're no more than 8 meters off, step in for up to 2.5 seconds until you're half a meter apart, and kiss with the wedding's kiss (see [Wedding](EVENTS.md#wedding) in EVENTS.md), one heart rising over the two of you, as you lean in to them too. They stand facing you for the 4 seconds it lasts, then carry on. They give up after 15 seconds of not getting to you, or once you're more than 16 meters off.

### Mourn the Dead

Every 2 seconds, a Viking with nothing to fight looks for the body of a Viking of their village that stays dead, within 25 meters, with no hostile creature but harmless prey within 20 meters of it. Not while keeping watch, asleep, hunting, cooking, lightening their load, swimming or during a raid, and only once for each body. They leave a body floating in water too deep to wade.

Up to 5 mourn each body. Each walks to 1.8 meters from it, 72° around from the last - or mourns from where they are when they can't get there but are within 6 meters - and stands by it. When that spot is by a fire, lit or not, within 1.75 meters past its flames - a body lying on a hearth, say - they turn around the body 30° at a time, one way and then the other, for a spot clear of it, then try 3.6 and 5.4 meters out, and with none clear, mourn from 6 meters out on the side they come from. They stand there for 15-25 seconds, kneeling first, then kneeling, crying, despairing or bowing their head every 5-9 seconds. The first says goodbye with the dead Viking's name, and each after them does half the time.

Afterwards, they take what the dead Viking left in their tombstone and dropped, the way they [pick up kill loot](#pick-up-kill-loot), and put it away.

### Answer an Emote

A Viking in their free time drops it to answer some of your emotes (see [Emotes](LOGIC.md#emotes) in LOGIC.md). Free time means strolling, standing about, petting an animal, keeping a lookout, talking, at the fire without needing its warmth, or already answering one:

- **Come over** when you wave them over by day, once their village welcomes you (see [Being Welcome](LOGIC.md#being-welcome)): they jog, or run from more than 10 meters off, to 1.8 meters from you and stay facing you for 10 seconds. They give up after 20 seconds of trying, or when you get more than 40 meters away. The same happens when you cry or despair, with them comforting you.
- **Sit with you** when you sit on the floor: they sit 1.1 meters to the side of you, facing your way. They give up after 20 seconds of trying to get there, sit where they got to when that's within 3 meters, and stay down until you get up, for 5 seconds to 3 minutes.
- **Sit at the fire** when you rest or relax within 8 meters of a gathering fire: the 2 nearest within 25 meters come, sitting on the ring you're on, a step to either side of you, the same way. In a city, no one comes while it [gathers in its taverns](#gather-at-the-fire), and those already with you leave as the gathering begins.
- **Dance** when you dance, headbang or vibe: they dance on the spot, facing you, until within 1.5 seconds of you stopping, or for 3 minutes at most.
- **Repair a piece you point out**, at once - or, while they're at work, as the next thing they do.
- **Mourn a body you kneel at**, as they [mourn the dead](#mourn-the-dead): every Viking of the village within 40 meters, even at work. They don't when they wouldn't mourn on their own - keeping watch, hunting, cooking, lightening their load, swimming, during a raid or when the body floats in deep water - or when they're mourning already.

Telling a Viking at work no has them drop that job, and every time they'd pick that kind of job in the next 5 minutes, they stroll instead.

## Raids

A raid is on a village while the game's event reaches over its edge and is running - always, for raids that don't pause, or while a player is near.

Each Viking notices it once they're awake. In a village, the night watch, at dusk or night, roars and wakes everyone to it. Otherwise a Viking calls the raid out by name, once every 5 minutes for each village. In a city, the first PC Viking to notice it roars and wakes everyone, at any hour, at most once every 5 minutes. They drop whatever they're doing, unless they're keeping guard or watch, eating, lightening their load or resting by the fire while hurt.

Until the raid is over, a Viking only:

- Lightens their load
- Keeps watch, at night, for the watch
- Takes done food off a cooking station, before it burns - but not with an enemy to go after or hurt in the last 5 seconds (see [Cook](#cook))
- Eats, when below three quarters of their health with food they can eat in a chest - or else rests by the fire, by day
- Keeps guard - everyone else, the wounded too at dusk and night, or in a city [defends it](#defend-the-city)

No loot is picked up, nothing put away, no one taught a power, no quest leaves, and no one mourns.

### Keep Guard

They stand around the fire they gather at, weapon drawn, facing out and looking around 60° either way every 2-4 seconds:

- Archers in the evening's ring - 4-5.5 meters from a bonfire, 2.5-3.5 from any other fire
- Those fighting hand to hand 3 meters beyond them - 8.5-10 meters from a bonfire, 6.5-7.5 from any other fire
- In freezing weather, a Viking whose gear doesn't resist frost keeps guard in the evening's ring whatever they fight with, within the fire's warmth - no farther out than half a meter inside where it ends. The cold never pulls them off guard to warm up, even with no fire, when they keep guard in the cold

Each Viking keeps to a side of the fire of their own, give or take 10°, trying up to 12 spots fanned out from it - out of the water, houses and pens. With no fire, or no spot found, they stand anywhere open in the core. Every 20-40 seconds they move to a new spot.

They fight the raid together. A Viking keeping guard goes to any fight one of the village's Vikings is in, and answers any call for help, anywhere in the village or within 20 meters past its edge - seen or not, and however far off - unless enough others are already after the enemy (see [Fight](#fight)).

### Defend the City

In a city, the PC Vikings take their places at the walls rather than around the plaza's fire (see [Raids](PLAINS_CITIES.md#raids) in PLAINS_CITIES.md), weapon drawn, facing out away from the city's middle and looking around 60° either way every 2-4 seconds, and picking their place again every 20-40 seconds as the raid moves. The cold never pulls them off it.

- **Holding the gate:** the Watch whose role today is at a gate, the first 3 of the city's Adventurers, and anyone with no bow and arrows stand 5 meters inside the gate nearest the raid, spread 8 meters along it
- **Up on the walls:** every other archer goes up the walls' stairs onto the walkway of the side facing the raid, spread over 30 meters around the point across from its middle, and shoots down at it from a spot at the walkway's outer edge that no other has taken. The spots are 2 meters apart, 8 meters or more from the towers and 3.5 from a gate's middle. With no way to an enemy outside, they pick their bow (see [Weapons](LOGIC.md#weapons)). An archer with no way up found holds the gate instead - picking their place again after 5 seconds, rather than 20-40, until the game's navigation mesh there has been built again since they first looked, with the walls there loaded long enough for all their pieces to have arrived, so a walkway it doesn't have yet, as just after the city loads or comes back after being unloaded, is found once it does
- **Moving along the walls:** an archer up there whose enemy is out of reach or out of sight for 1.5 seconds looks for another spot, trying the 6 nearest free ones on their side within bowshot of it, every 2 seconds. They run to the first with a clear shot along the walkway's inner side, behind those shooting at its outer edge, and stay there at least 8 seconds before moving again. With no such spot, they go across from the raid when it has moved on, or else stay where they are rather than come down. They don't back away from a tough enemy outside the walls while they're up there
- **Eating:** a PC or NPC Viking of the city, hurt or not and even in a fight, eats a food they carry of their own once a food of theirs has 40% left - half left below three quarters of their health - or a place is free (see [Keep Their Foods Up](#keep-their-foods-up)). They eat where they stand, one food every 5 seconds at most, and never mid-swing. Only a PC Viking below three quarters of their health with nothing to fight leaves their place to eat from a chest
- **Running out of arrows:** an archer up on the walls who runs out comes down for more, giving up their spot and taking a free one once they're back. They run to the barracks' chests first ([Fill Their Quiver](#fill-their-quiver)), unless an enemy inside the walls is within 10 meters of the direct line there - then to the nearest other chest with arrows for their bow. With none to take they craft a batch ([Craft Arrows](#craft-arrows)). With none to take or craft, they hold the gate. Once every archer of the city has run out with none to be had, the gates open, the drawbridges come down, and everyone who fights heads out of the gate nearest the raid to 8 meters past the moat, fighting whatever they meet
- **Outside a raid:** when an enemy that's a threat - one the Vikings would go after (see [Picking Fights](LOGIC.md#picking-fights) in LOGIC.md) - comes within 30 meters past the city's edge, an Adventurer at home picking a job in their work or free time joins the gate guards, 5 meters inside the gate nearest it, until no such enemy is that near. Here only an enemy inside the walls counts as in the city, not one out on its farms, so one idling out there, not alerted and after no one, is left to those clearing the way (see [Wait at the Gate](#wait-at-the-gate)) rather than keeping the Adventurers at the gate. One due in bed, getting up or at the tavern keeps to their schedule, and eating comes first: they eat the day's food they carry, and go to a chest while wounded or with their foods running out, before taking their place. Any Viking up on the walls, towers or gates - like a lookout - takes their bow to an enemy outside the walls rather than coming down to it, and at night those on watch up there move along the walls for a clear shot (see [Keep the City's Watch](#keep-the-citys-watch))
- **Clearing the way:** an enemy that keeps a Farmer waiting at a gate or holds back the city's quests, threat or not, has as many as it takes to fight it go out after it, of the Adventurers at home and the Vikings picked for a quest waiting to set out, with the Farm Guards and those who took up Farmer for the day for one keeping the Farmers in - only those with a bow against one that throws Vikings far, like a lox. They close in to bowshot and shoot it, keeping out of its reach. One who gives up on it, after a minute without getting anywhere against it, isn't sent after it again for 10 minutes unless it comes after someone (see [Wait at the Gate](#wait-at-the-gate))
- **Defending the city's pieces:** a monster hitting a piece of the city - a windmill out on a farm, say - is gone after by the same Vikings and by the Farm Guards in their work time, from anywhere in the city, not only within 30 meters of it, as many as it takes to fight it (see [Picking Fights](LOGIC.md#picking-fights) in LOGIC.md)
- **Against fliers:** with a raid that sends fliers, the Adventurers stay inside, guarding the barracks the NPC Vikings hide in - 2 meters out from it, on the side facing the city's middle, up to 75° either way, picked again each time they pick their place - facing out from it and shooting the fliers, and so does an NPC Elsa, casting Icebolt at them. Until the barracks is built, they each guard a house instead - their own pick, 2 meters out from it toward the city's middle. The rest take their places as usual
- **The city's guests:** traveling Vikings and a Wandering Trader's guards take their places the same way - up on the walls with a bow, holding the gate without one - and guard the barracks against fliers as the Adventurers do. A Dvergr envoy takes places too: support mages hold the gate, the rest go up on the walls, and against fliers they all cluster together in the plaza, 4 meters around its fire (see [In a City](EVENTS.md#in-a-city-2) in EVENTS.md)
- **Elsa:** an NPC Viking named Elsa goes up on the walls too, rather than [sheltering](#shelter-from-a-raid), and casts Icebolt down at the nearest enemy within 50 meters past the city's edge whenever her spell is ready and the bolt would hit (see [Names](LOGIC.md#names) in LOGIC.md). With no way up found, she shelters

## Night and Dusk

### Gather at the Fire

From dusk until their bedtime - not exactly at nightfall - they stand in a ring around the fire, facing it. One at a time they talk around it, every 12-25 seconds - a line to the ring or a few words with the one beside them, after the story one of them tells each evening (see [Tell a Story](#tell-a-story) and [Talks](DIALOG.md#talks) in DIALOG.md). While no one there is speaking, and all through a story, one of them yawns or stretches every 15-40 seconds, or every 9-24 at night - a yawn 70% of the time, and always one for a Viking sitting down, though they also stretch in their seat now and then ([Sitting](LOGIC.md#sitting)). It's never the one telling the story, whose own yawn or stretch stops as they start it, or anyone saying something just then.

They go to the gathering fire nearest their home with room - the village's own fire, or one you made a gathering fire, not fenced into a pen - or with none with room, the one least crowded for its size. A bonfire has room for 17, any other fire 10, standing 1.75 meters apart, and when more come, the ring widens. Each keeps 1.25 meters from another's place - where they stand, or the seat they sit on - so none stand on top of another, and a seat that close to where someone stands isn't taken. With no fire at all, they stand at their house's doorstep.

35% of them sit down, each at a moment of their own between 0.725 and 0.74 of the day, as the torches come out - a free seat first, like a log, bench or chair within 3 meters of the ring, or else the ground, facing a neighbor sitting within 2 meters, or the fire. One below three quarters of their health sits at once, in the fire's warmth. The village's own fire has 2 sitting logs.

In a thunderstorm, they gather inside their house instead, standing on its floor until bedtime. Light rain doesn't send them in.

A city's Vikings gather when their schedule's evening at the tavern begins, at 17:00 for most - the Watch's free time goes on into the dark instead - and go inside a tavern until bedtime - those who live in a tavern in their own, the others in whichever the fewest are gathered in (see [The People](LOGIC.md#the-people) in LOGIC.md and [Schedules](CITIES.md#schedules)). They never gather at the plaza's fire.

In the tavern, each sits on a free chair downstairs. With none free they take one in the other tavern, and with none there either they stand on the first one's floor - as does a Viking whose spouse is in the first already, or a Wandering Trader or one of their guards, rather than leave the others. One who finds no way into a tavern goes to the other, and tries the first again after 2 minutes. With no way into either, or neither standing, they spend the evening inside their home - or, for a guest or one who lives in a tavern, the nearest house that isn't a tavern or the Player House. They take a chair across a table from someone already seated first, then one beside someone, and the nearest of those. Every 5-15 seconds, one not already talking starts a [talk](#talk) 60% of the time with another gathered within 4 meters - their spouse or betrothed when they're near, half the time - and both stay where they are for it. One seated only talks with someone in front of them, up to 3.5 meters away and 55° to either side, or right beside them, within 1.5 meters and not behind.

### Tell a Story

Each evening, as soon as 3 of the village are within 10 meters of one of its gathering fires, one of them tells the others a story, before anything else is said there - the story picked first, then one of those there who'd tell it. It's a Norse myth, a tale of the game's world, a nod to the films' Thor, Loki, Oden and Hel, which those listening aren't sure is how it went, or a tale of their own. Each biome's villages have 19 stories no other biome's tell (see [Stories by Biome](DIALOG.md#stories-by-biome) in DIALOG.md). It's never one of the last 12 told in the village, and an NPC Viking never tells the 6 about their own adventures or fighting, which only PC Vikings tell (see [Fireside Stories](DIALOG.md#fireside-stories) in DIALOG.md). A village named Arendelle also tells the tales of Frozen - told by Elsa, Anna or Kristoff in their own words when the one it's about is at the fire, never by a Viking named after someone else in it, with those named after someone in it commenting only as themselves, and a Hans or Olaf there always saying it was a different one (see [Arendelle's Stories](DIALOG.md#arendelles-stories)). They tell one the same way each time you rest or relax at the fire by day, after the talk that starts the 2 minutes of talk there. The talk at the fire goes on 7-13.5 seconds after the last comment stops showing.

A city's Vikings tell no stories, in its taverns or at its fire.

They tell it a line at a time, each line showing for 7 seconds, 7.5 seconds apart. Once it's over, 1 to 3 of those listening each say what they made of it, 6.5 seconds apart, a different Viking for each - laughing or cheering along with some of them, when they're standing.

From the first line until the last comment stops showing, the Vikings of the village within 10 meters of that fire say nothing else - no talk at the fire, no goodnights as they head to bed, nothing about the weather, and nothing to you. Talk to one of them and they hush you instead: the teller asks you to sit and listen, and the rest ask you to keep quiet. They still wave at you when you come, and a Viking who notices danger speaks up, which ends the story for all of them. A raid or the morning ends it too, while bedtime doesn't - those within 10 meters of the fire stay up until the story's over, then head to bed as they would have. When the teller leaves the fire partway through, they say they'll finish it another time and the story ends, while one listening who leaves just doesn't comment.

### Teach a Forsaken Power

At dusk, a Viking who knows a forsaken power another of the village doesn't - awake, in the village, and not being taught by anyone else - and whose power is ready again, walks to within 3 meters of them and uses it, so every PC or Dvergr Viking within its 10 meters who didn't know it learns it. They teach the power of the latest boss the other doesn't know, stand facing them for 2 seconds, and go back to the gathering. They give up when dusk is over, after a minute, or when they can't get there. Not during a raid.

A city has no gathering at dusk, and its Vikings' shifts differ, so a city's PC Vikings teach whatever the hour (see [Free Time](CITIES.md#free-time) in CITIES.md). Every 5 seconds, one standing about, strolling, petting an animal or keeping a lookout in their free time - or in work time with nothing to do - looks for someone to teach, the same way, and teaches them wherever they are inside the walls - at work or on watch too, but never out on the farms. They give up when their free and work time is over, as they go to the tavern, to bed or to celebrate, after a minute, or when they can't get there.

### Torches

Everyone holds a torch from 0.72 of the day until dawn, unless they're within 8 meters of a gathering fire or resting - and the watch from dusk. A Viking wearing a Dverger circlet of their own needs none.

At dusk or night, a Viking with no torch takes one that's less than half worn from the chests, or else crafts one - and so does the watch, when their torches won't burn through the rest of their shift, checked every 5 seconds. In a raid, the watch leaves it until the raid is over. They only use what they carry or the chests hold, never gathering anything in the dark, and with nothing to make one from try again a minute later. A city's Vikings never craft one (see [Gear](CITIES.md#gear)).

By day, a Viking with no torch, or only one worn down to half, gets another - see [Craft a torch](#craft-a-torch).

### Keep Watch

One Viking for every 10 in the village keeps watch each night - one for up to 10 Vikings, two for 11-20, and so on, counting only those loaded. The watch is picked as dusk comes, from the PC Vikings who haven't kept watch that night - an NPC Viking never keeps it - the one of the hardest biome, by the gear they came with, at random among equals, so a Viking from a harder biome than the rest keeps watch first, and the one woken at midnight is the strongest of those left. A village that has had no watch by nightfall - one whose Vikings came at night, or that first loads after dark - picks it from those still awake, never waking anyone for it.

The watch gathers at the fire like everyone else and starts their round as they'd go to bed, 0-60 seconds after nightfall. They walk from the doorstep of each house in the village's core - or 2 meters outside a house with no doors - to a spot on the outer edge of the village fire's ring and back around, starting at the nearest, stopping 3-6 seconds at each and looking around every 1.5-3 seconds. The spot by the fire is due north of it, or else the first of 8 spots around the ring, going on from there, that's outside the houses and can be walked to from the village's open ground - with none of them, they leave the fire out of their round.

- **Noises:** listening every second, the watch goes to look where they heard a player they couldn't see within 10 meters, calling out first - for up to 30 seconds - saying something when they find them, or that there's nothing there, then looks around for 3 seconds and goes back to their round. They leave that player's noises alone for 3 minutes after
- **Alarms:** the watch roars at an enemy they fight within 30 meters of the village's edge, at most every 20 seconds, standing for 1.5 seconds. Every Viking of the village wakes. NPC Vikings shelter inside their houses, and PC Vikings go after the nearest enemy within 30 meters of its edge that enough others aren't already after (see [Fight](#fight)), then go back to bed once there's nothing left to fight
- **Freezing weather:** a watch whose gear doesn't resist frost keeps watch from a spot in the warmth of the fire they'd gather at, or with no fire burning, inside their house - still listening, and back on their round once the weather clears
- **Midnight:** each watch wakes a Viking who hasn't kept watch that night, walking to within 2 meters of them and facing them for 2.5 seconds - or handing over from where they are when they can't get there, or after 90 seconds anyway - and goes to bed, after up to a minute by the fire. With no one left to wake, they keep watch on
- **A watch who dies:** before nightfall, another is picked in their place. At night, only a Viking who sees it happen - awake, not keeping watch already that night, within 30 meters - takes the watch, saying so. A watch who dies before waking the next leaves them sleeping

The watch ends at dawn.

A [city](CITIES.md#watch) keeps none of this night watch - its Watch keep watch by their shifts instead (see [Keep the City's Watch](#keep-the-citys-watch)).

### Pick Wisps

In a Mistlands village, the night watch picks the wisps drawn to the village's wisp fountain, or to one a player built there, and puts them in the village's chests. The village builds its [wisp torches](LOGIC.md#lights-against-the-mist) with them.

- **When:** every 5 seconds on their round, the watch looks for a wisp circling a fountain. After a trip there, they leave the wisps alone for 2 minutes
- **How long:** they pick each wisp that comes within reach, and give up after 10 seconds with none
- **How many:** until the chests hold 2 full stacks, 100 wisps, counting those the village's Vikings carry - or have no room for more
- **What comes first:** they don't start while wounded, freezing, in a raid or due to wake the next watch, and leave the fountain when any of those comes up

### Keep the City's Watch

A city's Watch Viking on shift picks it right after [putting away what a quest brought home](#put-away-what-a-quest-brought-home), ahead of everything below it, by day or night. The 12 on watch at any hour - 2 shifts - hold a lookout on each of the 4 towers, 2 at each gate - one by it and one up on it - 2 walking the walls and 2 walking around the plaza, the two of each round going opposite ways. A third gate takes one of each round for its guards - the walls' one of the shifts by the gate, the plaza's one of the shifts up on it - and a fourth gate the other two, so a city with 4 gates has no rounds. Each shift's 6 roles are dealt out at random each day, the same on every client, and kept all shift - the Night shift's from the evening it starts. While one of the Watch is away buying their own pockets, an Adventurer keeps their shift and roles, and the others keep theirs (see [The People](LOGIC.md#the-people) in LOGIC.md).

- **Lookouts** walk to their post - up on their tower's top floor, or for a gate's, one 6 meters in from the gate and the other up on the gate, 2 meters to the side of the way through - running when they're over 6 meters away, and stand there looking out away from the city's middle, turning up to 60° every 4-8 seconds. When their tower's or gate's blueprint marks spots with Idle signs (see [the Blueprints README](Blueprints/README.md#how-a-city-is-built)), they stand at one of those instead - a tower's lookout and the gate's guard up on it at one up on the walls, the guard by the gate at one on the ground - picked at random, looking out the way its sign faces. With more than one at their height, they move to another every 2-3 minutes. They sit on a free seat by the sign, as in [Mind the Shop](#mind-the-shop). With none at their height, they keep their usual post
- **Rounds** walk the corners of their loop in turn, standing 4 seconds at each and looking out - the walls' patrol going along the walkway from tower to tower, and the streets' around the road around the plaza. A Viking starting their watch heads first for the corner nearest the Viking they relieve, while they still wait, or else for the one nearest them
- **In a [harbor](MISTLANDS_CITIES.md#who-lives-there)** (from when harbors are placed), the 6 on watch are 4 at the Gate and 2 walking around the harbor. Each shift has 3 roles: a guard on the Gate's deck, one upstairs and a round
  - **The Gate's guards** each keep one of the 4 spots its Idle signs mark, facing land. One who finds no way upstairs stands on the deck for 5 minutes, 2 meters behind a guard there, then tries again. There are no gates to work and no Farmers to go out with
  - **Rounds** pass every building by the bridges, the 2 going opposite ways. Their stops are on a bridge beside each building
- **Up on the walls:** a post up top is the nearest spot on the walkway, at least 4.5 meters above the city's ground and never part way up a tower's stepladders, to where it should be, within 3 meters, which the Vikings reach up the walls' stairs beside the gates, and beside where a gate would stand on a side without one - a tower's top too, along the walkway or up the stepladders inside it, whichever way is shorter (see [Getting Around](LOGIC.md#getting-around)). A Viking who's under their post, or beside the wall below it - even only a meter or two below it, like on a tower's landing under its top - follows their path to the stairs rather than stopping there, going through any door on their way first, and on up whichever way it leads, to the top of any stepladders on it, leaving the road below behind. Held up against something built on their way up, like a pole at the foot of the stairs, they step aside off it as on any walk. When no spot up top is found for every point of a role, they keep watch on the ground instead - a tower's lookout 7 meters in from its corner, a gate's 6 meters in from it, and the walls' patrol along the ring road under the walls - looking again every 5 seconds until the game's navigation mesh there has been built again since they first looked, with the walls there loaded long enough for all their pieces to have arrived - so a walkway the navigation mesh doesn't have yet, as just after the city loads or comes back after being unloaded, is found once it does - and otherwise looking again after a minute. A Viking who finds no way up to their spot, gives up their walk there, gets stuck climbing up to it, or is freed after getting nowhere on the way up, keeps watch on the ground the same way for the next 5 minutes, then tries up top again
- **Moving for a clear shot:** at night, outside a raid, a guard on watch up on the walls shoots an enemy outside them from their post, taking it on once it's within 30 meters and keeping to their post or round while it's farther off. With the enemy in bowshot but no clear shot at it for 1.5 seconds, they move along the walls to a spot with one, picked and walked to as in [a raid](#defend-the-city), and stay there at least 8 seconds. A gate's guard goes no farther than 15 meters from the gate and a tower's lookout 25 from their corner, while the walls' patrol keeps to the side they're on. A gate's guard stays at their post while the one below is away. Only one guard looks for a spot every half second. Once the enemy is dead or gone, they go back to their post or round
- **Going out with a Farmer working late:** at night, the guard on the ground at whichever gate is nearest a Farmer [working late](#tend-the-fields) outside the walls goes out to them, while the one up on the gate always stays on watch there to let them back in. With 2 Farmers out by that gate, the guard goes from one to the other every minute. They keep 4 meters to the Farmer's side with weapons drawn, running to catch up when over 12 meters behind, and look out away from them every 3-6 seconds. A guard at their post looks for such a Farmer every 5 seconds. Once the Farmer is back inside, done, or it's day, they go back to their posts. A guard whose watch ends while out with a Farmer stays by them until the next shift's guard comes, or for 90 seconds. The gate closes while they're out, and they wave to be let out and back in
- **Working the gates:** the gates never open or close on their own - whenever they should (see [Gates](LOGIC.md#gates) in LOGIC.md), the guard by each gate walks to 3.5 meters inside their gate, on their own side of the way in, just past where the Darkwood Gates' ends swing to - running from over 8 meters away - faces it and reaches out, shouting that the gates are opening or closing (see [Speech](DIALOG.md#speech) in DIALOG.md), and every piece of all the gates moves together a moment later - or at night, only those of the gate someone waved at, and through a raid with a Viking still outside, only those of their own gate. Held up on the way for 3 seconds within 3 meters of that spot - inside the gate, at least half a meter past its line, and on the ground - like by a crowd at the gate, they work the gates from where they stand. Whichever of them reaches out first does it, and the guard up on the gate comes down to do it once the gates have waited 15 seconds for the one below - or at once, while each gate's guards work only their own, when the one below is away. A gate still waiting after 30 seconds then is worked by another gate's guards, each from their own gate. It comes before anything but [lightening their load](#lighten-the-load), through a raid too, and they leave their post, their round or their place in a raid for it when they look for work every 5 seconds - but not a Farmer they're out with or a fight. The guard by the gate does break off keeping clear of a [tough monster](#tough-monsters) or taking cover from it to work the gates, unless it's after them, it caught them, or it's within 8 meters past its reach of their spot. At night, outside a raid, the guard up on the gate breaks off shooting an enemy outside the walls too, coming down once the gates have waited as long as above - trying again after 10 seconds when their way down fails. While someone stands on a lowered drawbridge, where a raised one would come down, or in the gateway of a gate closing at night, they wait there, trying again every second, and give up after 60 seconds to look again. A piece of the gates built back after it broke comes back shut, and they put it right the same way
- Every 60 seconds they look at their jobs again, so anything more pressing takes over
- **Relieving the watch:** once their shift's watch is over, they stay where they stand, looking out, until the Viking of the shift taking over who has their role comes within 6 meters - the Afternoon shift relieving the Morning shift and the Morning the Afternoon, the Night the Day and the Day the Night - and hand the watch over with a word (see [DIALOG.md](DIALOG.md)), or leave after 90 seconds when no one comes
### Host the Dvergr Envoy

While two of a [Dvergr envoy's](EVENTS.md#in-a-city-2) mages keep with a city's Merchant in their shop, and two with the Jarl in their house, the Merchant and the Jarl keep to their houses with them, and talk with them when they come to talk once they're in their place - the Jarl on the throne, the Merchant at their spot in the shop - so a talk never holds them up on their way there, in a doorway (see [Dvergr Envoys in a City](DIALOG.md#dvergr-envoys-in-a-city)) - dropping standing about, strolling, petting, looking out or minding their house to do it. They take up nothing else while the mages are there - not even eating from the chests, only what food they carry, as they sit down - and go on no quest. Only a fight gets them up. In a city without the Jarl's house, the Jarl and their spouse neither wait for the envoy nor host it, and without the shop, the Merchant doesn't host it.

- **The Jarl** sits on the throne in the Jarl's house, and their spouse - married or engaged - sits with them in the chair directly across from the second mage, since they need to be there for the discussion. The spouse comes whatever their schedule says, dropping whatever they're doing - their work, getting out of bed or leaving their watch - for anything but a raid or a fight, and neither they nor the Jarl go on a quest from the morning the envoy is expected until it has left. A spouse who is the Merchant keeps with their own mages in their shop instead (see [In a City](EVENTS.md#in-a-city-2) in EVENTS.md for where the mages sit). They stay seated, talking with the mages from there, until the mages go - the Ambassador's talks taking in the Jarl, the spouse and the other mage by turns, each looking at whoever spoke last (see [In the Jarl's House](DIALOG.md#in-the-jarls-house)). With no throne, the Jarl takes the chair nearest the middle of the house
- **The Merchant**, and the Jarl or spouse when their chair isn't free, keep to a spot on their house's floor, facing the nearest of the mages, and look again at what to do every 30 seconds

Once at their spot with a mage within 6 meters, the Merchant strikes their deal with the Dvergr, once a visit (see [Dvergr Envoys in a City](TRADER.md#dvergr-envoys-in-a-city) in TRADER.md). While the city is low on food, the Dvergr give it their food, and the Merchant buys nothing from them. Once the two have talked it over, the Merchant goes up to the mage and shakes on it, then goes back to their spot (see [Shake Hands](#shake-hands)).

On a morning a Dvergr envoy is expected, the Jarl, up and about in their work or free time - or still getting up, once the envoy is on its way in - waits inside the city's first gate instead until the Ambassador meets them there, saying once that the Dvergr are expected. Then they shake the Ambassador's hand (see [Shake Hands](#shake-hands)) and walk them in to their house, stopping to wait whenever the Ambassador is more than 5 meters behind, and sit down with the mages.

The Jarl's spouse does the same with the other mage keeping with the Jarl, waiting 2.5 meters along the gate from the Jarl without saying anything - up and about in their work or free time, still getting up once the envoy is on its way in, and from then on whatever their schedule says, dropping whatever they're doing, as they do to sit with the mages.

As the envoy leaves, the Jarl gets up and sees the Ambassador out, and the spouse the other mage, walking within 2.5 meters of them to the city's first gate, where they shake hands and part. They give up after 120 seconds. When another of the envoy has died, the mages leave without them.

### Welcome a Traveler

A city's Jarl, up and about in their work or free time, goes to find each [traveler](EVENTS.md#in-a-city) new to the city once they're inside the walls or on one of its farms, where the Jarl's work takes them - the nearest first - dropping standing about, strolling, petting, looking out or minding their house to do it. Once within 4 meters and the traveler is strolling or standing about, they talk, the Jarl welcoming them (see [Travelers in a City](DIALOG.md#travelers-in-a-city)) - stepping in for up to 2 seconds, once the two have met, until they're 0.75 meters apart - or 0.85 with one of the Dvergr - and shaking the traveler's hand as the welcome starts (see [Shake Hands](#shake-hands)). A traveler sitting by the fire is welcomed in their seat, without a handshake. A Jarl who can't get to them, or hasn't caught them free within 2 minutes, starts over at once. A traveler is welcomed once. A [Dvergr traveler](EVENTS.md#dvergr-travelers) is welcomed the same way once they've come to their spot by the plaza's fire and are free to talk - standing, strolling or sitting in a tavern chair - after the Viking travelers waiting for it, and the Jarl doesn't step in to shake hands with one sitting (see [Dvergr Travelers](DIALOG.md#dvergr-travelers)). Of a [wandering trader's](EVENTS.md#in-a-city-1) party, the Jarl welcomes only the trader, once they've come to the Merchant's shop (see [Wandering Traders in a City](DIALOG.md#wandering-traders-in-a-city)).

After the travelers, the Jarl goes to welcome you the first time you're inside the city's walls, if they've never met you - the nearest such player first. Within 4 meters they welcome you to the city (see [Speech](DIALOG.md#speech)) and shake your hand. A Jarl who can't get to you within a minute, or sees you leave the walls, gives up and leaves you be for 10 minutes, so a player who keeps moving off takes up little of their day. Meeting the Jarl any other way first gets you the same welcome, without the handshake.

### Mind the Shop

A city's Baker, Brewer, Chef, Merchant, Smith and Weaver mind their shop in their work time when there's no [day work](#day-work) for them (see [Free Time](CITIES.md#free-time)). The shops are minded until 17:00. The Tavernkeepers mind their tavern all through their work, 16:00-2:00, in place of gathering. They walk to a spot of their own - one its blueprint marks with an Idle sign (see [the Blueprints README](Blueprints/README.md#how-a-city-is-built)), picked at random from those no other Viking minding it keeps within 1.25 meters and that are on the ground Vikings walk on, or with none free, a spot on its floor - kept each time, and picked again when another Viking minding it stands within 1.25 meters of it, when it's no longer on the ground Vikings walk on, after they couldn't get to it - passing over a marked spot they couldn't get to for 5 minutes - or, on the floor, once a marked spot is free. They stand there 60-120 seconds, looking around every 3-6 seconds - up to 60° either side of the way a marked spot's sign faces - then pick their next job. Once they've had a marked spot for 90-150 seconds, they move to another free one the next time they mind it. With a free seat within 1.5 meters of a marked spot, like a chair or a bear rug's head, they sit on it for 90-150 seconds instead of standing. If they find no way to the seat, they stand at the spot and pass over the seat for 5 minutes. A shopkeeper minding their shop in their work time drops it for any work that comes up, looking every 5 seconds. Only their own shop or tavern is minded, never a building they were put up in until the city had theirs.

Every 60-180 seconds while minding the Smithy, the Smith works at its forge for 20-40 seconds. It's only for show: it makes, repairs and wears down nothing. They never start while someone else is at the forge or on the way to it, and stop when someone comes to it or talks to them, when work comes up and when their work time ends.

#### Play Music

A Tavernkeeper plays music in their tavern in their work time, ahead of crafting and minding it, while at least 4 Vikings are on its ground floor and no raid is on. They look every 5 seconds while minding the tavern. They walk to the spot its blueprint marks with a Music sign, and play there, facing the way the sign does. If they find no way to it, they pass it over for 5 minutes.

From the start of their work at 16:00 until 18:00, an hour into the evening's gathering, they wait at the spot for a crowd, looking around every 3-6 seconds. After a wedding, they wait there again from 18:20 until 19:20. When their work starts, they leave off standing about, strolling, petting an animal, talking or resting by the fire to go there, but finish any other job first. They rest on while wounded.

See [Tavern Music](LOGIC.md#tavern-music) in LOGIC.md for when it stops and how far it's heard.

#### City Crafts

The Weaver and Tavernkeepers craft what the city keeps, in their work time ahead of minding the shop or tavern, looking every 15 seconds - the first thing their profession makes that the city holds fewer of, counting what they carry and what another of them is crafting, that its chests for it have room for past those, and that its stations and chests can make, going out for nothing it's short of:

| Who | Crafts, in order | Kept in | How many |
| --- | --- | --- | --- |
| Weaver | Lox capes | The Weaver Shop's chest of spare clothes, which a new city starts with 3 in | One for each Adventurer, 7 |
| Weaver | Midsummer Crowns - 10 dandelions at a workbench, though the game has turned their recipe off | The Jarl's wardrobe | 2, and 1 more while the Jarl has none |
| Weaver | Celebratory Caps | The Weaver Shop's 2 chests of caps | One for every Viking sleeping in the taverns and barracks |
| Weaver | Linen capes, in the city's colors, only from what the [city's goal](#work-toward-the-goal) leaves | The Weaver Shop's chest of spare clothes | 2 |
| Tavernkeeper | The Horn of Celebration, from its recipe though the game has turned it off | The Jarl's wardrobe | 1 |
| Tavernkeeper | Tankards | Every tavern's chest of Tankards | One for every Viking sleeping in the taverns and barracks, across the taverns |

They craft one at a time, the way [arrows](#craft-arrows) are crafted, and carry each as loot, which they put away in its chest. See [Weaver](PLAINS_CITIES.md#weaver) and [Tavernkeeper](CITIES.md#tavernkeeper).

### Wake Up

A city's Viking getting up (see [Schedules](CITIES.md#schedules)) [eats](#keep-their-foods-up) while the chests hold food enough to go around - or [eats](#eat) when hurt - and a PC Viking [fills their quiver](#fill-their-quiver). Then they restock from their home's food chests - the barracks' chests or a tavern's chest of delivered food and mead, a house's misc chest, or for the Chef, Baker and Brewer the chests they deliver from too - the nearest holding what they're short of first (see [Wake Up](CITIES.md#jobs) in CITIES.md). They take the day's food: for each food of their own diet, as many as they eat in a day, each eaten again once it's 60% worn off, the way the deliveries are counted - and 2 medium healing meads (major in a harbor or an Ashlands city) and a medium stamina mead of their own, an NPC Viking leaving the PC Vikings' food while the city is low on food. A harbor's mage takes seeker aspic and Yggdrasil porridge from the Cookhouse instead (see [A Harbor's Mages](CITYFOOD.md#a-harbors-mages) in CITYFOOD.md), and an Ashlands city's mage sizzling berry broth and marinated greens. They eat that food through the day and night before going to a chest for more, and drink the meads when they need them (see [Meads](LOGIC.md#meads) in LOGIC.md). The food they carry counts toward the city's food along with its chests'. With that done, one on a quest that's setting out starts getting ready to leave (see [How a Quest Is Picked](QUESTS.md#how-a-quest-is-picked) in QUESTS.md). The others [stand about](#stand-about) inside their home until their work starts, never looking for other work - a Farmer, and the Weaver on a day the flax is ready, until it's time to [wait at the gate](#wait-at-the-gate).

A wake-up cut short - by a fight or an alarm that lasts past its end - leaves them owing these jobs, so once it's over they eat straight away, then fill their quiver and restock, ahead of their watch, shop or other work. So does one missed while no player was near the city, for a Viking who starts awake where their schedule has them as it runs again (see [The People](LOGIC.md#the-people) in LOGIC.md). A Watch Viking whose watch has begun takes their post first. They eat first only when hurt or out of food, and fill their quiver first only when they have fewer than 40 arrows. Otherwise they fill their quiver and restock once their watch is over.

### Wait at the Gate

A city's Farmers work outside the walls from 6:00, as the gates open (see [Schedules](CITIES.md#schedules) in CITIES.md), and so does its Weaver on a day there's flax in the fields to harvest, so once their wake-up is done, each sets out for a gate with a farm outside it in time to be there by 5:55 - the Farmers taking turns over the two in the order of their ZDOs, the same on every client, so the first and third go to the first gate and the second and fourth to the second, and the Weaver to the nearest - working out the walk from how far the gate is, taking the roads as 1.4 times a straight line. They wait 9 meters in from the gate, past its guards, at one of 4 places 1.6 meters apart across the road, facing the gate. The 2 Farmers at a gate each have their own place.

1-4 seconds after getting there, each chats with a guard of that gate on watch within 15 meters - the Night shift's, up on the gate at that hour - a Farmer about starting the day or, half the time, the city's food stores, the Weaver about the flax, and the guard answers in kind 3 seconds later (see [Farmers at the Gate](DIALOG.md#farmers-at-the-gate) in DIALOG.md). A guard answers one at a time, 15 seconds apart, so one with no guard free looks again every 3 seconds. Each chats once a morning, facing the guard after, and goes out to the fields as their work starts.

A gate guard on watch within 10 meters of a Farmer waiting there who isn't under Yagluth's power uses it for them, so they set out for the fields under it (see [Forsaken Powers](LOGIC.md#forsaken-powers) in LOGIC.md) - a Farm Guard uses it again once it wears off out in the fields.

A Farmer inside the walls in their work time - or working late - with work left in the fields waits inside their own gate, ahead of putting away loot and their other chores, the one they wait at in the morning, while an enemy they'd fight is within 30 meters of that gate, the path out from it or the farm outside it, rather than going back out to it: after running in from the farms (see [Combat](PLAINS_CITIES.md#combat) in PLAINS_CITIES.md), say, or through a raid once they're inside. An enemy across the city, near the other farm, doesn't keep them in. They don't chat with the guards, look every 2 seconds whether the enemy has gone, and go back out to the fields once it has, or stop waiting as their work ends.

While a Farmer waits for an enemy to go, or an enemy holds back the city's quests (see [How a Quest Is Picked](QUESTS.md#how-a-quest-is-picked) in QUESTS.md), the city clears the way: every Farm Guard in their work time or working late, and every Viking who took up Farmer for the day (see [Free Time](CITIES.md#free-time) in CITIES.md) in their work time, for the Farmers, and every Adventurer at home and every Viking picked for a quest still waiting to set out or held at home, in their work or free time, for either, drop what they're doing and go after the nearest such enemy, looking every 2 seconds - as many to each enemy as it takes to fight it, so a deathsquito draws two and the rest go after the others. A Viking already fighting, asleep, in a raid or leaving on a quest keeps to that, and one of the Watch waiting to leave for pockets keeps to their post. Only those with a bow go after an enemy that throws Vikings far, like a lox, to shoot it, since none ever charges one, and they leave it alone once it's past the city's edge, as they never follow one out there (see [Fight](#fight)). They also leave alone one out of their reach, one outside the walls at night, one farther past the city's edge than they'd follow it, and one enough of them are already after.

### Sleep

Every Viking but the watch goes to bed at a bedtime of their own, 0-60 seconds after nightfall - most within about 15 seconds - or once the story at their fire is over, when one is still being told (see [Tell a Story](#tell-a-story)). One woken in the night goes straight back.

They take their own bed first, then a bed in their own house, then the nearest - any bed in a house of the village's core, or a bed that brought a Viking anywhere in the village, that no player has claimed and no other Viking holds. The bed they take becomes their own. With no bed, they sit on a free chair in their own house, or on its floor at least 2 meters from its doors and, where there's room, a step clear of its tables, posts and walls - indoors, under its roof and in the room behind its door - or anywhere under its roof downstairs, in a house whose doors are all upstairs, like a city's tavern, whose ground floor opens through arches - rather than on the ground outside its walls. With no house of the village standing, they sit out by the fire instead, where they got to on the way.

- They walk to the floor beside the bed, on the side facing them where there's room to stand, and lie down as soon as they reach the bed on their way, the way they reach a chest (see [Chests](#chests)). When they stop near that spot with the bed still out of reach, like behind a pole at the head of a loft's stairs, they step on along their path to it for up to 2 seconds. Still out of reach, they count as held up short of it
- They sit on a chair from its own floor. Standing on the floor below a chair upstairs is being held up short of it, and one over a chair downstairs on the stairs follows their path on to it rather than stopping there
- A Viking standing on the floor under their bed or chair, like in a barracks' training room below its bunks, follows their path to the stairs rather than stopping there, going through any door on their way first - and finding no way up from where they stand counts as being held up
- When an open door stands between them and the bed they've walked up to, they go around its free end to get in. Held up on the way to a bed, they wait 3 seconds and try again twice, then pass that bed over for a game day - so a bed on a floor they can't get up to doesn't cost them a bed every night - and head for the next free bed they'd take. With none, they sit on the floor for the night, walking to a spot indoors at least 2 meters from its doors and clear of the fire and sitting where they are only when they can't get there - or by the fire, with no house standing. A day later they try the bed again, in case the way there has opened
- A player taking their bed gets them up to find another
- On a chair, the floor or by the fire, they look for a free bed every 15-45 seconds through the night and go to one they find
- Pushed more than a meter off their spot on the floor, they go back to it
- Asleep, they see nothing, only hear within 25 meters, and don't greet, mourn or join fights

They wake 1-61 seconds after dawn - most within about 16 - and half of them stretch, and half of the rest yawn as they head off. One who slept in a bed wakes rested, for the game's rested time and more for the bed's comfort, and one who slept in a chair or on the floor in a fire's warmth can too. When players sleep through the night, the Vikings wake the same way.

## Day Work

By day, a Viking does the first of these they can, in this order - but for lightening the load, picking up kill loot and putting away what a quest brought home, which come before any job, day or night, and taking out a wild beehive or a spawner, which come before them.

### Leave on a Quest

A quest of their village setting out with them on it - between 0.24 and 0.6 of the day, with no enemy holding it back (see [How a Quest Is Picked](QUESTS.md#how-a-quest-is-picked) in QUESTS.md), like one within 30 meters of the village that's after someone, or within 10 meters when it's after no one - drops whatever they're doing. Only lightening their load comes first. They jog about the village as they get ready, and grab no loot they go by.

Before packing, they [put the loot they carry in the chests](#put-away-loot), a Jarl's deliveries included, so the village keeps it. They spend up to a minute on it, and stop once the group has only 2 minutes left to get ready. What no chest takes, or they don't get to, goes along with them. Then they:

1. Pack what the quest spends, like coins or treasure
2. Take the quest's tool from the nearest chest that has it. A city's Woodcutter keeps an axe they take as their own (see [Gear](CITIES.md#gear) in CITIES.md). When the quest goes with a harbor's grappling hooks, they take one of those too (see [Grappling Hooks](QUESTS.md#grappling-hooks) in QUESTS.md)
3. Pack the food they'd eat for as long as they're gone - by how long each food lasts, going on with what they've eaten already, up to 9 - up to 2 healing meads, and a stamina mead unless they have one. For a quest that fights creatures that poison, one who doesn't resist poison and has no poison resistance mead takes one. For a quest that kills creatures they take their strongest food, and for the rest the food they'd keep their foods up on (see [Keep Their Foods Up](#keep-their-foods-up)). A mage takes two eitr foods and one health food at a time on any quest. A PC or NPC Dvergr takes only one each of the 3 foods that heal the most. They take no more than half of any stack of food or potions, from each chest once
4. Look through the chests again every 10 seconds for the tool, for what the quest spends when they haven't enough of it to trade or to leave there, or for food when they have none at all for a quest that fights
5. The first of them says where they're going and when they'll be back
6. When the quest takes the village's cart, the first of them hooks it up and pulls it along (see [Taking the Cart](QUESTS.md#taking-the-cart) in QUESTS.md)
7. Jog out of the village to a spot outside it and wait there until everyone on the quest is ready, then they're all gone. When the quest sails from the village, they wait on board their boat instead (see [Sailing From the Village](QUESTS.md#sailing-from-the-village) in QUESTS.md)

They have 3 minutes, longer with the cart, torches to craft or a boat to board. When it runs out they leave from wherever they are, or the quest is called off (see [Leaving Together](QUESTS.md#leaving-together) in QUESTS.md). One still fighting or asleep leaves as soon as they're done, until half the trip is over. The time stands still while an enemy holds the quest back.

When an enemy comes before they've left, those still home stay and go about their day, defending the village, until it's gone (see [How a Quest Is Picked](QUESTS.md#how-a-quest-is-picked) in QUESTS.md). One whose quest is called off, or goes on without them, puts what they packed back in the chests. See [QUESTS.md](QUESTS.md) for the rest.

### Clear the Way for a Quest

By day, while an enemy holds back a village's quests (see [How a Quest Is Picked](QUESTS.md#how-a-quest-is-picked) in QUESTS.md), its PC Vikings at home drop what they're doing and go after the nearest such enemy, looking every 2 seconds - as many to each as go after any enemy (see [Fight](#fight)), while the rest go on with their day. One below three quarters of their health, running home, already fighting, asleep, in a raid or leaving on a quest that isn't held back doesn't go, nor does a traveler. They leave alone an enemy out of their reach. Only those with a bow go after one that throws Vikings far, like a lox, and only while it's in the village, as they never follow one out. A city's Vikings do this by their schedule and profession (see [Wait at the Gate](#wait-at-the-gate)).

### Eat

Below three quarters of their health, with food they can eat in a chest, they eat. They eat the food in the nearest chest that heals fastest, or with two alike, the one that adds the most health - and with one of their three places free and no stamina food eaten yet, a stamina food first, one giving more stamina than health like carrot soup, the fastest healing of those, for the healing every food gives - one food each time, eating again as long as they still want to, up to three different foods, and each again once half worn off, the way you can. With three eaten, a food that heals faster can take the place of one that's half worn off. With none they can eat, they look again a minute later. They eat at dusk and at night too, whenever they're up and about - heading to bed, woken for the watch or after a fight - but never get out of bed to eat.

### Rest by the Fire

Below three quarters of their health and not rested, with a gathering fire in the village, they sit in its warmth - a free seat first - until they're rested. With nowhere warm to sit, or not resting after a minute sitting - cold, wet or burning - they give up for a minute. They stop at dusk - in a city, once their free time ends, since it goes on into the dark (see [Free Time](CITIES.md#free-time) in CITIES.md).

In any rain, the Swamp's too, unless their spot is under a roof, they sit on their house's floor instead until they're above three quarters of their health, the rain stops, or dusk.

Below half their health with nothing to fight, they use the Elder's power, when they know it and it's ready.

### Keep Their Foods Up

While the chests hold three foods for each Viking or more, they keep their foods up for the health they add - with less, the food is left for the wounded. The food counted leaves out a chest a Viking couldn't get to in the last 10 minutes, held up within 10 meters of it or at the house it's in, until one opens it, unless that Viking couldn't get to the two chests they tried before it either, and what the fields hold back for planting. They eat a food once one of their three places is free, or one of theirs has a tenth of it left - a [city's](PLAINS_CITIES.md#food) Viking once it has 40% left. In the worn off food's place they eat the same food again or a stronger one. At dusk and at night, whenever they're up and about, they eat one of theirs again sooner, once what's left of it wouldn't last until dawn - but never before half of it has worn off, the way you can - so they don't go to bed or fight the night on foods that run out before morning. Of all the chests' food they can eat, they eat the weakest - and of two alike, the one that heals slower - from the nearest chest that has it, so the strongest food is left for the wounded and for fights (see [LOGIC.md](LOGIC.md#eating)). An NPC Viking, who doesn't fight, eats stamina food first - the one in the nearest chest giving the most stamina - leaving the health food for those who do. A [mage](LOGIC.md#mages) keeps up two eitr foods and one health food, the strongest there are, and the others leave the eitr food to them. They only eat a food that does them good: one that raises their max health by a point or more, counting what they've eaten already, or any food while they're below their max health, to heal. A Viking who finds no food to keep their foods up looks again 15 seconds later.

A [city's](PLAINS_CITIES.md#food) Vikings keep their foods up whatever the chests hold, and only on their own diet: a PC Viking onion soup, cooked lox meat and a serving of a Plains feast (see [Eat From a Feast](#eat-from-a-feast)), or cooked deer meat while the city is out of feasts, and the Misthare Supreme, Honey Glazed Chicken and Meat Platters the city buys from a Dvergr envoy (see [Dvergr Envoys in a City](TRADER.md#dvergr-envoys-in-a-city) in TRADER.md), eating those first while there are any since they're better, however much food the city has - an NPC Viking onion soup, bread and cloudberries. The Farmers eat the PC Vikings' diet, since they work out in the fields. A Viking on the PC Vikings' diet with a place free and none of their own food to eat fills it with cloudberries. The cloudberries aren't counted in the city's food. The city is low on food while its chests hold less than 3 days of those meals for every Viking - each Viking eating each of their foods again once it's 60% worn off - and very low below 2 days, staying very low until it's back to 3 days. While it's low, those on the PC Vikings' diet also eat the city's backup food - any food without a chest of its own, which the Cookhouse's pantry keeps - and after the Dvergr foods eat the food with the most health first rather than the least, from the chests or their own pack. The NPC Vikings leave the onion soup to them, and with none of their food or backup food left the NPC Vikings go without. In the log, each change of the city's food level says how many meals and days it has.

No one eats what the Bakery keeps for the feasts, wounded or not. A [harbor's](MISTLANDS_CITIES.md#the-diets) Vikings eat seeker meat, hare meat, fish and Mistlands feasts instead, and its NPC Vikings leave 70 cooked hare meat in the pantry for the PC Vikings to eat while food is very low (see [A Harbor's Diets](CITYFOOD.md#a-harbors-diets) in CITYFOOD.md). An Ashlands city's eat asksvin tails, volture meat, onion soup and Ashlands feasts, and leave 75 onion soup the same way (see [An Ashlands City's Food](CITYFOOD.md#an-ashlands-citys-food) in CITYFOOD.md). A Deep North city's eat moose meat, Meat in Bread, seal blubber and Deep North feasts, and leave 75 cooked seal blubber (see [A Deep North City's Food](CITYFOOD.md#a-deep-north-citys-food) in CITYFOOD.md).

### Keep Warm

In freezing weather, unless their gear resists frost, they sit in the warmth of the gathering fire nearest their home with room, until the weather clears. With no fire burning, still freezing 10 seconds after they get to it, or within a minute of failing to warm up there, they stand inside their house instead. They stop at dusk - in a city, once their free time ends, since it goes on into the dark (see [Free Time](CITIES.md#free-time) in CITIES.md).

### Get a Hammer

Building, repairing or taking down anything takes a hammer of their own, which each piece wears down as it wears yours. They start with one by their biome (see [Hammer](PROGRESSION.md#hammer) in PROGRESSION.md). A Viking with no hammer that works leaves that work to the others, and every 20 seconds looks at getting one: they repair a broken one at the workbench, or else take one from the nearest chest that holds one, or else craft one, gathering what the village is short of for it. When you open that chest first, they wait for it or go to another, as for a [cultivator](#tend-the-fields). A broken one they couldn't repair goes in a chest once they have another. They stop at dusk.

### Put Away Loot

Loot they carry goes to the chest that takes it best - one whose part-stacks take all of it, then one with a part-stack, then one that has some, then the nearest. With no chest taking all of it, as much as fits goes in the chest that takes part of it best, the same way - topping up a part-stack first - and the rest goes on to the next. A chest with room for it that a player has open, they walk up to and wait by until it's free - up to 20 seconds in all, since a city keeps each item in only a chest or two. After that, in a city, it goes in another chest of the same building with room for it, within 15 meters, for the Maintenance Worker to [sort](#sort-the-chests) later. With no chest with room for any more of it:

- Wood or food is put down where they stand
- Something a destroyed piece of the village takes to build back besides its plain wood - a barrel's hoop, say, or a pyre's stone - they keep, and build the piece back with it themselves (see [Rebuild the Village](#rebuild-the-village))
- Arrows or bolts go to the village's Vikings whose bow or crossbow shoots them, as spares - the Viking carrying them first, then those with the least ammo for their bow - each carrying up to 3 full stacks of their bow's ammo in all, as far as their pack and the weight they can carry go, and readying their best. Only what's left over once every one of them has 3 stacks is carried out of the village, as below
- A [city](CITIES.md)'s Vikings put coins down where they stand, and leave them lying until a coin chest has room
- Anything else is carried out of the village by day and dropped there to despawn, marked so no Viking puts it away again - on the village's pile, beside what its Vikings dropped outside before while any of it is still there, or else 3-50 meters past its edge, as near it as they can. Either way it's at least 3 meters from any of your bases, with no enemy but harmless prey within 50 meters. They look for a spot they can walk to, leaving a pile across the water for a new one, and swim only when they find none and the swim isn't too far for them (see [Stamina](LOGIC.md#stamina)). In a village they can't leave yet, or with nowhere to drop it - an enemy by the pile, say - they hold on to it, put away the rest of what they carry, and try again 15 seconds later. After 3 minutes with nowhere to drop it, they put it down where they stand, and if that's in the village, it's loot again half a game day later. With a monster within 50 meters of them on the way, other than a lone greyling, they head home with it, and don't set out again while one is still within 50 meters of where they turned back - the same 15 seconds and 3 minutes apply. A city Viking whose profession keeps them in the city puts it down where they stand right away, for a Viking who may leave to carry out. At dusk and at night they hold on to it until day. When dusk falls on their way out, they turn back, or drop it first when they're already past the village's edge. When the chests get room for all of it before they're past the edge, they turn back and put it away, once for each stack

In a [city](CITIES.md) at night, a Viking inside the walls takes nothing to a chest outside them, like a Farmhouse's. They put it in a chest inside when one takes it, and otherwise hold on to it until morning. A Farmer or Farm Guard working late, a Viking still outside, and everyone during a raid use the chests outside as by day.

Better gear among it is put on at once.

Loot comes ahead of cooking, so it doesn't lie about while the cooks are busy. Done food is still taken off a cooking station before it burns, by a Viking at loot work too. By day, raw meat they carry goes to a lit cooking station with room first, and into a chest when no Viking can cook at one. In a [city](PLAINS_CITIES.md#chef), the stations are left to the Chef and Baker in their work time, so the rest put raw meat in a chest and never take food off a station. The Chef and Baker leave the loot lying about to the rest of the city in their work time, so their cooking comes first, and only put away what they carry. The Farmers and Farm Guards leave it too, so their packs keep room for what they plant with. They still pick up what an enemy they fought drops, like a slaughtered lox's meat.

### Pick Up Loot

An item that's come to rest within 10 meters past the village's edge - and lain there 2 seconds, or 30 for one a player dropped - is picked up when a chest has room for any of it, it's something the Vikings don't use and they can carry it out, by day, or it's a barrel hoop while one of the village's barrels is down. Arrows and bolts that dropped where they landed are picked up too, and put away for the village's archers - not fish, food set out as a piece, what a Viking dropped outside, or what lies in a fire's flames or half a meter past them, lit or not, where their paths never go. They take as much as they can carry, then the next within 15 meters, then put it away - going on to the next the same way when the one they were after is gone before they reach it, grabbed as they came near or taken by another Viking. Of wood or food, and of coins in a [city](CITIES.md), they take only what the chests have room for, less what they and the village's other Vikings are already carrying there, and leave the rest lying until there's room. So does a Viking who can't leave the village with anything else, and everyone at dusk and at night. They don't set out for loot whose room is already taken by what others are on their way to pick up. What others carry for a quest, a delivery, a cooking station or the spots they're about to plant doesn't count. One Viking gathers a pile: loot within 6 meters of what another Viking is on their way to pick up is left to them, until they've headed off to the chests (see [Loot and Chests](LOGIC.md#loot-and-chests)).

In a village, an NPC Viking leaves loot alone while an enemy is within 20 meters of it.

In a city, whose ground reaches past its walls, an NPC Viking only picks up loot inside the walls, out to the moat's near bank - but for the Farmers, Baker and Maintenance Worker, who pick it up out on the farms too - and a PC Viking only where their profession's jobs take them (see [Schedules](CITIES.md#schedules)) - only what an enemy they fought dropped takes them anywhere (see [Pick up kill loot](#pick-up-kill-loot)). At night, a Viking inside the walls leaves other loot outside them until morning, with the same exceptions as for [the chests out there](#put-away-loot). No Viking picks up what lies more than a meter down in a city's moat, which despawns an hour after it dropped (see [The Moat](PLAINS_CITIES.md#the-moat)).

An item lying where they can't walk to, like on a shelf, they pick up from the floor up to 3.5 meters below it, when they can reach it from there with nothing in between.

When they can't get any nearer to any other item they're after, or can't reach it once they're there - up on a roof, behind a fence or tucked in a corner - and it's within 2 meters of them, they pull it in the way your autopickup does and take it once it reaches them. One further off they leave alone for a while and try the next.

Loot they reach for 3 times in a row without getting any of it, they leave alone for a minute. Loot too far to swim to, they leave alone for 5 minutes (see [Stamina](LOGIC.md#stamina)). The same goes for a Viking's tombstone in the water under a dock, when they can't reach it or tire swimming to it.

For 2 minutes after a fight, picking up loot also comes before standing about, strolling, petting an animal, talking, gathering at the fire and resting for the night - and before repairing, rebuilding, stacking the fire, stocking wood, crafting arrows and repairing gear, which the Viking drops for it - going on through dusk and night. Not for a Viking below three quarters of their health or keeping watch.

Whatever their job, a Viking also grabs loot they go by - within 2 meters of them, the reach of your own autopickup, lying within 10 meters past the village's edge, that they'd pick up and have room for and no other Viking is after - looking every half second. It goes in their pack at once, and they put it away later, the way they put away any loot they carry. Not while there's danger near, they're seated, in bed or swimming, they're lightening their load, or they're [leaving on a quest](#leave-on-a-quest).

### Celebrate in the Plaza

On the evening of a city's [Harvest Festival](EVENTS.md#harvest-festival), from 21:00 to 22:00, everyone up then - the Tavernkeepers, the city's guests and the Watch who leave their posts for it too - walks to the plaza, dropping standing about, the tavern's gathering or minding their shop for it. Each picks a spot on the plaza or the road around it, at least 5 meters from the fire, and stands there facing the fire, moving on to another spot every 10-20 seconds before and after the speech - a game hour being 75 seconds. Nobody pulls out a torch there, as the fire lights the plaza. At 22:00 they head for bed, and the Watch back to their posts.

The Jarl stands 4 meters from the fire, facing out, and gives a speech there from 21:05 to 21:25, a line every 5 game minutes. Through it everyone stays put, facing the Jarl - when the Jarl is within 12 meters of the fire - and holding up their Tankard, and at its last line, the toast, they drink to it with the toast emote, 30% of them calling out. After it they hang their Tankards back at their belts.

At 21:30 the Jarl walks up to within 3 meters of the fire and, while it burns, sets off the fireworks they carry in it one every 2 seconds, the way a player throwing one in does, calling out as the first goes up. They keep 2 in the city's color back for the finale, and once the rest are gone, wait 4 seconds more and set off the finale - those 2 and the finale's thunderstone or surtling core - all at once. They keep to their spot by the fire until then, and mingle with the rest after.

On a city's [wedding](EVENTS.md#wedding) day the same goes from 17:00 to 18:20, with the ceremony in place of the speech. The Jarl stands 1.5 meters out from the plaza's maypole toward the plaza's middle - or from the fire when no maypole is loaded - and the couple 2 meters further out, 1.4 meters apart, facing each other, the Jarl facing them; the crowd picks spots at least 4 meters from the couple. From 17:30 to 18:00 the crowd keeps still facing the couple, holding up their Tankards from the vows on, and the wedding party keep to their spots until 18:00. As the Jarl names the couple wed, the couple step in to half a meter apart, or as near as they get in 1.5 seconds, and kiss - leaning in until their faces meet, heads tilted, each holding the other's upper arms, for 4 seconds, with one heart rising above them as their faces meet - the crowd cheers - 30% of them calling out - and the Jarl marries them. At 18:00 the Jarl sets off the fireworks, then the wedding party mingle with the rest.

The city's Dvergr guests stand and mingle with the crowd, but have no Tankard to hold up, and don't toast, cheer or call out.

### Fetch and Put Back the Fireworks

On the day of a city's celebration, until its show, a city's Jarl up and about with no fireworks fetches every firework from the nearest chest holding any - the Merchant's shop, where they're kept - and with no thunderstone or surtling core for the finale (see [Harvest Festival](EVENTS.md#harvest-festival) in EVENTS.md), one of whichever it is from the nearest chest holding one, carrying them for the show (see [Celebrate in the Plaza](#celebrate-in-the-plaza)). Once the day is over, in their work or free time, they put back what they still carry in the nearest chest that keeps it with room for it. They look every 20 seconds.

### Hand Over the Wedding Crowns

On a city's [wedding](EVENTS.md#wedding) day, a city's Jarl gets up 30 minutes before the first of the couple to get up from their night's sleep before 17:00, or at their own time when that's earlier, and stays up from then on. From as soon as they're up until the city gathers at 17:00, before their own wake-up jobs, they bring each of the couple a Midsummer Crown. They fetch as many as are wanted from their wardrobe, where the city keeps 2, and when it holds none they have the rest made, so the couple get one anyway. Then they walk up to each of the couple once they're up - waiting for one still asleep - and hand them their crown, following them for up to 90 seconds before trying again. When the Jarl can't reach one of them - not loaded on the Jarl's client, somewhere the Jarl's work doesn't take them, or with no room for the crown - they leave the crown in a chest of that one's home instead, one keeping nothing in particular first, for them to take (see [Fetch Celebration Gear](#fetch-celebration-gear)). One of the couple who already holds a crown, or whose home's chests already hold one, is skipped. Once every crown is handed over, or after 17:00, they put back any they still carry in their wardrobe in their work or free time - the couple's crowns too, which they give back to the Jarl during the Clean Up Celebration (see [Fetch Celebration Gear](#fetch-celebration-gear)). They look every 20 seconds.

### Bring Food After a Respawn

When a player respawns in a bed of a [city's](PLAINS_CITIES.md#player-house) Player House after a death that drained their skills - not while they were under the game's No Skill Drain - one of the city's Vikings brings them food and potions (see [The Player House](LOGIC.md#the-player-house) in LOGIC.md). No one comes during a raid. The first of these who can comes, dropping what they're doing:

1. The Jarl, PC or NPC, within 40 m of the player, whatever else they're doing - unless they're waiting for, hosting or seeing off a Dvergr envoy, asleep, celebrating in the plaza or handing over the wedding crowns
2. The nearest PC Viking in their free time, while they're standing about, strolling, petting, looking out from a tower, talking, training or gathering - the Jarl too when they're farther from the player
3. The nearest of the Watch Vikings patrolling the streets on their shift, leaving the patrol with no one to cover it - a city with 4 gates has none, its street patrols guarding the gates

Only Vikings in a fight, leaving on a quest or already bringing someone's food never come. They bring 2 each of cooked lox meat, onion soup (cooked deer meat while the city is on the [deer diet](PLAINS_CITIES.md#food)), bread, medium healing mead and medium stamina mead, a harbor's Vikings cooked seeker meat, cooked hare meat and cooked fish in place of the food, an Ashlands city's cooked asksvin tails, cooked volture meat and onion soup, a Deep North city's cooked moose meat, Meat in Bread and cooked seal blubber, and all three major healing mead in place of medium. What they carry of their own counts toward it, and the rest they fetch, running each time to the nearest chest from where they stand that holds any of what they're still short of - whatever it's for, a household's, a tavern's or the barracks' as much as a shop's - and taking all they still need from it. When no chest holds enough of something, they bring what there is - and with none of any of it, they give up. Then they run to just outside the Player House's door nearest the player and wait there, calling out as they arrive and once more as the player comes within 8 m. Once they have everything they could find, their hover text shows "Take food and potions" in place of Talk, wherever they are - press E within 5 m of them and they throw it all to land at your feet, what they fetched before their own, wishing you luck, or saying they couldn't find everything. No Viking picks it up as loot.

They give up when a raid comes, when the player leaves the city, when the player has been gone 30 seconds - dead, say, until they respawn - or after waiting a game hour at the door. A player whose ask no Viking takes up within a game hour stops asking, and one who dies again before it's handed over keeps their ask, so the same Viking carries on. When the city unloads while a Viking is bringing it, they give it up as soon as it loads again.

After, before going back to their duties, they put back what they fetched and didn't hand over - each in the chest the city keeps it in first, then one already holding some, then any with room - and when they gave away food or mead of their own, they restock the day's food and their meads from their home's food chests (see [Wake Up](#wake-up)).

### Fetch Celebration Gear

While a [city](PLAINS_CITIES.md#prepare-for-harvest-festival) prepares for a [Harvest Festival](EVENTS.md#harvest-festival), its Vikings who live in the taverns and the barracks each fetch a Celebratory Cap from the Weaver Shop's chests and a Tankard from a tavern's, whichever holds one nearest them, in their free time and the tavern's gathering - leaving the gathering a while for it. So they don't all go at once, each first looks at a random time in the first 4 minutes of their free time that day, then every 20 seconds.

On the festival's day, the rest - the Vikings with houses of their own - take a cap and a Tankard from their own house's chests as soon as they're up, work or not, and the Jarl the Horn of Celebration from their wardrobe in place of a Tankard. A Viking of the taverns or barracks who still has none fetches them then too.

A wedding goes the same way, but the Jarl and the couple take no cap or Tankard. The Jarl hands each of the couple a Midsummer Crown as they get up on the day, or when the Jarl can't reach them leaves it in their own home's chests for them to take (see [Hand Over the Wedding Crowns](#hand-over-the-wedding-crowns)), and they wear it in place of their helmet by day.

During the Clean Up Celebration, in their free time and spread out the same way, each takes back what they used: a Viking with a house to their own house's chests, and the rest caps to the Weaver Shop and Tankards to a tavern, to the nearest chest with room for them. The couple instead find the Jarl wherever they are, when the Jarl is up with room for it, walk up to them and give their crown back, following them for up to 90 seconds before trying again - the Jarl puts it in their wardrobe (see [Hand Over the Wedding Crowns](#hand-over-the-wedding-crowns)). Any still held after it are taken back the same way.

The Weaver and Tavernkeepers count the caps and Tankards held by the Vikings of the taverns and barracks with their chests, so they don't craft more while they're out.

### Swap Capes

In a [city](CITIES.md#quests), a Viking setting out on a quest to the Mountains or the Deep North first jogs to the Weaver Shop's clothes chest, once a quest, and swaps the cape they wear for a lox cape, leaving their own in the chest - unless they already have a lox cape, or the chest holds none, when they go as they are. Back home, after putting away their loot, they swap it back for a linen cape from the same chest, looking every 30 seconds while the chest has none.

A city's Viking with no cape at all, like one you took it from, gets a linen cape from the same chest, looking as often. That's the only way they get a new one: the Smith makes no capes, and they take no other cape from the chests. They [upgrade](#upgrade-their-gear) the one they wear.

### Get the Jarl's Crown

A [city's](CITIES.md#gear) Jarl with no Midsummer Crown, like a Viking who took a dead Jarl's place, takes one from their wardrobe to keep, looking every 30 seconds. They leave the 2 kept for a [wedding](EVENTS.md#wedding), so they wait until the Weaver has crafted another (see [Mind the Shop](#mind-the-shop)).

### Trade With the Trader

While a wandering trader is trading in the village (see [EVENTS.md](EVENTS.md#wandering-trader)), one Viking at a time - once they've put away the loot they carry - fetches what to trade from the village's chests, walks up to the trader and trades with them, at the trader's prices (see [TRADER.md](TRADER.md)) - but not while the trader's in danger, with a raid on, alerted or an enemy that fights back within 20 meters of them. They look for a trip every 20 seconds, and each trip is one of these, the first there's anything for. From the chests, they never sell what the village's goal takes or what the trinkets its PC Vikings want take (see 4):

1. **Selling treasure** - the amber, amber pearls, rubies, silver necklaces, ancient coins and ancient gems in the chests
2. **Selling what there's too much of** - whatever the trader buys past what the village keeps: 2 full stacks of anything, and of trophies only 2 deer trophies, for summoning Eikthyr. They keep no protection or battle idols, swamp keys or wishbones, and none of [what summons the other bosses](QUESTS.md#boss-drops) but 5 ancient seeds. Food, raw meat included, they sell only while the chests are left with 6 foods for each Viking. They take as much as they can carry without being slowed
3. **Selling the dump pile** - what lies on the village's pile, within 60 meters past its edge, that the trader buys, as much as they can carry
4. **Buying what the village needs** - with the coins in the chests, as many sets as the coins pay for, the trader has and they can carry along with the coins spent on them, in this order: what the next step toward the village's goal is after (see [Work Toward the Goal](#work-toward-the-goal)), what the preferred trinket of each PC Viking without one takes, past what the village has - its recipe's items, and for one the village smelts or crafts, like refined eitr, what that takes, so they buy the sap and soft tissue when the trader has no refined eitr, but ancient seeds for only one trinket - a set of arrows while the chests hold fewer than 100, counting those Vikings are carrying to them, and an archer would use it - the arrows are better than those they carry, or they're missing enough to [refill their quiver](#fill-their-quiver) - choosing the arrows that do the most damage of those the coins left pay for, but never silver arrows - a set each of the 2 foods with the cheapest sets that the chests have room for while the village is short of food, then a Dverger circlet and a strength belt for each Viking who lacks one, less the spare ones they'd take up themselves and none while a trip to Haldor for them is out, which they hand out once they're back, the way a trip to Haldor's does

The trader buys at most 4 stacks of each item from the village in a visit, over all its trips. The village sells any number up to that, down to one, at the same share of the set's price a player gets (see [TRADER.md](TRADER.md)).

They never sell gear or tools they could use themselves - an axe, a torch, a fishing rod, a circlet or a belt - or anything upgraded. What they bought, the coins left and anything the trader wouldn't take they put away like loot. While a trader has a circlet or belt in stock, the village buys it from them rather than going to Haldor for it (see [QUESTS.md](QUESTS.md)). They only trade with a trader whose game runs the village too.

In a [city](CITIES.md#merchant), only the Merchant trades with the trader, and never leaves their shop for it. Every 20 seconds, while the city has something to sell the trader or something it needs that the trader sells, the Merchant - once they've put away what they carry, and walking back into the shop first when they're out of it - calls the trader over. The trader walks up to them, 1.2 meters from them on the side they come from, the trader's guards keeping to their spots, and the two strike a deal settled through the city's chests, as the Merchant's deal with the [Dvergr envoy](#host-the-dvergr-envoy) is: what the city sells is taken out of its chests and the coins it brings put in, then what it buys is paid for, first from the coins that didn't fit and then from those in the chests, and put in the chests that keep it, with whatever doesn't fit carried off to put away like loot. Coins left over once the coin chests are full are gone, so a rich city still sells. The Merchant shakes the trader's hand on any deal (see [Shake Hands](#shake-hands)), and the trader goes back to their spot in the shop. A trader who doesn't come within 45 seconds - held talking to a player, say - is called again on a later look. The trader buys at most 4 stacks of each item from the city in a visit, and any number up to that, as from a village. In each deal the city:

1. **Sells its treasure** - but for the 10 each of rubies, amber, amber pearls and silver necklaces its treasury keeps (see [Merchant](CITIES.md#merchant) in CITIES.md) - and the loot kept with it that the trader buys: its protection and battle idols, its surtling cores past 2 stacks (20), and any [boss items](QUESTS.md#boss-drops) in its chests, swamp keys and wishbones among them, but for 5 ancient seeds
2. **Sells its excess** - the wood its wood chests have no room for, the stone, feathers and resin past half their chest, the tar and linen thread past 200 each, and the fine wood and core wood past half of what the chests keeping them by name keep (see [Selling a City's Excess](QUESTS.md#selling-a-citys-excess) in QUESTS.md)
3. **Sells its spare trophies** - those the trader buys, a Plains trader the Plains' and every easier biome's, and one through the portal hub their own biome's and easier ones', past the most any one thing takes: a piece of gear its Vikings craft or upgrade, like a wolf cape's wolf trophy or a Stagbreaker's 8 deer trophies at its last upgrade, a piece of the city built back, like the Brewery's bear rug, or the 2 deer trophies that summon Eikthyr. It never sells a boss's trophy
4. **Sells its spare food** - its onion soup, cooked lox meat, bread, barley and onions past half of what the chests keeping them by name keep, or past what the fields hold back to plant with when that's more. While it's short of food, it sells only the barley and onions
5. **Sells a harbor's spare finds** - in a [Mistlands harbor](MISTLANDS_CITIES.md#sell), mostly to a trader from the Mistlands: what its chests hold past 150 carapace, 250 sap, 200 royal jelly, 50 blood clots, 20 mandibles, 15 black cores, 2 hooks and 2 seeker trophies, and past half a chest (240) each of raw seeker meat, hare meat and fish. It keeps what its goal has set aside on top of these, and sells no meat or fish while it's short of food. An [Ashlands city](ASHLANDS_CITIES.md#sell) sells its asksvin hides past 50 and what its goal has set aside, and a [Deep North city](DEEP_NORTH_CITIES.md#sell) its moose hides, moose sinew and seal pelts the same way. No city sells anything else, or its dump pile, to the trader
6. **Buys in rounds**, with the coins it has and those its sales just brought in, a set of each thing in turn within a round so the coins are spread across all of them: first whatever its chests keep by name that's running very low - under 2 stacks - and the trader sells; then, with the coins left, whatever's running low - under a quarter of what its chests keep - but wood, which the Woodcutters keep stocked. It buys each up to half of what its chests keep, and never treasure, idols or surtling cores, the food and mead its Chef, Baker and Brewer deliver, the lox meat pies its Baker makes for the feasts, or the linen thread its Weaver spins. A harbor buys sap only with less than 96, 3 days of it, and only up to that. An Ashlands city buys sap up to 200, magecaps up to 60 and jotun puffs up to 24 from any trader who has them, even while it's short of food and with the coins it keeps back for food, and major healing mead up to half of what its Brewery keeps. A Deep North city buys crops the same way, but only once it has under 3 days of one: poteitr up to 200, oats up to 150 with its oat flour counted, and kale up to 120. It buys major healing mead as an Ashlands city does. A city buys queen bees only for destroyed beehives, and only the arrows its archers would use (see [Merchant](CITIES.md#merchant) in CITIES.md). While it's short of food, it buys only what its cooks make food from - onions, lox meat, barley and barley flour - since the trader gives it the rest of their food (see [In a City](EVENTS.md#in-a-city-1) in EVENTS.md). It keeps 500 coins back for food, for its trips to buy barley and what players sell it, and 480 more for spice (see [Buying Spice](QUESTS.md#buying-spice) in QUESTS.md)

### Cook

They cook at the village's cooking stations, and bake at its oven from the Plains on - within 12 meters past its edge or inside a house - nearest first, one Viking at a station and the other stations within 4.5 meters of it, the same fire or a city Bakery's three ovens:

1. A station with done food on it, lit or not
2. A lit station with raw food on it
3. A lit station with room, when they carry raw meat or a chest within reach has some

Fighting comes first, in a raid or out of one. A PC Viking who senses an enemy they'd go after, or was hurt in the last 5 seconds, doesn't start at a station, even with done food on it. One at a station or on their way to it drops it once they're hurt or go after an enemy.

They cook at a station as soon as they reach it the way you do, within 3.5 meters of their eyes with nothing in between (see [Chests](#chests)) - but their other stations don't count as in between, so they reach both stations side by side on a hearth from one spot. At a station over a fire, they walk toward a spot 1.75 meters past its flames on the station's side - or, when that isn't a [good spot](#where-they-stand), the nearest side 30 degrees at a time that is, like the open front of a hearth set in a wall, or the room in front of two hearths side by side. At a station with no fire under it, like an oven, they walk toward the good spot nearest it. They take done food off first, putting raw food on 0.8 seconds a piece, then wait by them for it to cook - each piece raising their cooking skill. What they take off may give a bonus piece, the way it does for you. They don't put on raw food the cauldron's meals need. Food over a fire gone out is left there. Once nothing is left cooking on their stations and they carry no more, they fetch as much from a chest as the stations hold - what cooks into the food that adds the most health and stamina first, like the lox pies before the bread dough - or from another Viking with no chest holding any (see [Taking From Another Viking](#taking-from-another-viking)) - never while food is on them, which would burn while they're away, since no other Viking takes food off the stations they hold. They leave out a chest a Viking couldn't get to in the last 10 minutes, until one opens it, the way the village's food count does. Done food that turns up on their stations while they're on the way, like food you put on, has them go back for it first. A station they can't get to they leave to another Viking, and go on cooking at the others - trying it again after 60 seconds or more, once nothing is left on the others. With no other station for the raw meat they carry, they put it in a chest.

From dusk, they finish what's on the stations without fetching more - see [How a Job Is Picked](#how-a-job-is-picked). A city's Chef or Baker [working late](LOGIC.md#the-people) keeps cooking, making meals and fueling the oven through dusk and night.

In a [city](PLAINS_CITIES.md#chef), only the Chef and Baker cook, and only their own foods while the city's order for each is open (see [Work Orders](CITYPLANNER.md#work-orders)) - until the chest each is delivered from is full, counting those on their way home, on the stations, carried to be put away or lying about, however many days of meals the city has. The Chef cooks lox and deer meat, fetching whichever cooks into the food the city has less of, and leaving the Bakery's lox meat alone (see [Sort the Chests](#sort-the-chests)). While the city eats feasts, they cook deer meat only up to its stockpile (see [Food](PLAINS_CITIES.md#food) in PLAINS_CITIES.md). The Baker bakes the bread in the oven. They still take done food off their own stations in their work time - the Chef never sees to the oven, nor the Baker to the cooking stations - and no other Viking of the city looks at the stations at all. So near the end of their work, they put on only food that will be done at least 10 seconds before it ends, leaving time to take it off. While their food cooks, they make a meal at their building's cauldron or food preparation table rather than wait (see [Cook a Meal](#cook-a-meal)), and go back to their stations as soon as anything on them is done. Each time their stations are empty, they first put what they carry in the chests within 15 meters of them - the food they took off and the meals they made - and then a delivery or a fetch from the farm that has come due takes over (see [Deliver Food and Mead](#deliver-food-and-mead)), or for the Baker an oven to fuel (see [Fuel the Oven](#fuel-the-oven)). While the dough the Baker makes keeps the ovens going past one load, they also put away what they carry between meals, once they have at least 10 pieces those chests have room for, so the bread and pies can go into the next feast. They keep the dough and unbaked pies for the ovens. With their orders done, their work time is free time, or minding their shop while the city prepares for a celebration (see [Mind the Shop](#mind-the-shop)).

### Cook a Meal

Every 15 seconds, by day or while working late - and at once after making a meal - they look at the village's cauldron - usable the way it is for you, under a roof - and from the Plains on its food preparation table, one Viking at each at a time, for the meal one of them can make from what the chests and the other Vikings hold (see [Taking From Another Viking](#taking-from-another-viking)) that adds the most health, stamina and eitr, among those the chests hold fewer than 10 of - or of a stamina food, one giving more stamina than health, fewer than one for each Viking of the village, so there's never too much of it. Of an eitr food, one giving more eitr than health or stamina, they keep 2 for each of the village's [mages](LOGIC.md#mages). With an oven, the dough and uncooked pies it bakes into a meal count too, by the meal - bread dough by the bread, an unbaked lox pie by the lox meat pie - with what's already made counted alongside it. They fetch what it takes, work at the station for 3 seconds - from outside the fire's flames at the cauldron - and put the meal away, and the dough and pies go in the oven to bake like any raw food. When the only chest holding something the meal takes is one you have open, they walk up to it and wait until it's free - up to 20 seconds in all, as with loot - before giving up on the meal. What the meals need of the raw food in the chests - one meal's worth for each, like the raw lox meat a lox pie takes - is kept back from the cooking stations. A [city](PLAINS_CITIES.md#chef) keeps it back only for the meals its Chef and Baker make.

A city's Baker makes Plains feasts at the Bakery's food preparation table, each from 3 bread, 2 lox meat pies, 5 cloudberries and 1 spice. They make them whichever diet the city is on (see [Food](PLAINS_CITIES.md#food) in PLAINS_CITIES.md), until the Bakery's chest holds 29.

A harbor's Baker makes Mistlands feasts instead, up to 10, each from 1 Misthare Supreme, 3 cooked seeker meat, 1 Yggdrasil porridge and 1 Mistlands spice. The Baker bakes the Misthare Supreme, and the Chef makes the porridge and cooks the seeker meat (see [A Harbor's Feasts](CITYFOOD.md#a-harbors-feasts) in CITYFOOD.md). The Chef also makes seeker aspic and porridge for its mages, after the feasts' porridge (see [A Harbor's Mages](CITYFOOD.md#a-harbors-mages) in CITYFOOD.md). No harbors are placed yet.

An Ashlands city's Baker makes only Ashlands feasts, and its Chefs make the Scorching Medleys for them before anything else (see [An Ashlands City's Food](CITYFOOD.md#an-ashlands-citys-food) in CITYFOOD.md).

A Deep North city's Baker makes its feasts and oven pancakes and bakes its seal blubber, and its Chef makes the rest (see [A Deep North City's Food](CITYFOOD.md#a-deep-north-citys-food) in CITYFOOD.md).

In a Plains [city](PLAINS_CITIES.md#chef), the Chef makes only onion soup, and the Baker only bread dough, lox meat pies and Plains feasts, each while the city's order for it is open, as for cooking (see [Cook](#cook)), rather than up to 10. The dough and unbaked pies already made count toward the order. They make up to 10 at a time: they fetch what all of them take in one go and make them one after another at the station, 3 seconds each - as many as the food's order asks for, the chests hold the makings of beyond what the fields hold back, and they can carry the makings of. When the chests or their back give out partway, they make what they got the makings of. They also make meals while their food cooks (see [Cook](#cook)), using only a meal station and chests within 15 meters of their cooking stations. They leave the meal a moment to see to the cooking stations, and start the craft they were partway through again once they're back.

The Chef makes onion soup ahead of cooking more meat when the city runs short of it. With the stations empty, they compare how many days the city's onion soup and the cooked meat they'd make next would last everyone who eats them. Once the soup is a quarter of a day behind, they make soup, a batch at a time, until it has caught up. They cook on instead while the city is low on food, since that makes more food in the same time, or when the chests by their stations don't hold what the soup takes.

### Pick Up Kill Loot

For 45 seconds after an enemy they fought dies, a Viking who isn't below three quarters of their health or carrying more than they can picks up what it dropped within 8 meters of where it died - however far from the village, but not in a fire's flames or half a meter past them, or down in a city's moat - when no enemy is within 50 meters, and only as much as the village's chests have room for, except gear they'd put on themselves, then whatever else they can carry within 15 meters. This comes first, before any job, the night watch included, and goes on through dusk and night.

For the first 10 seconds after a kill, they also pick up loot the way your autopickup does - anything within 2 meters of them that drops from a kill and picks itself up for you, that they'd pick up and have room for and no other Viking is after, pulled in toward them and taken once it reaches them, still fighting or not, anywhere. Not while they're seated, in bed, carrying more than they can or [leaving on a quest](#leave-on-a-quest).

### Take Out a Wild Beehive

By day, a PC Viking who sees a wild beehive within 20 meters of them, and within 40 meters of their village's edge, takes it out - one Viking to a hive. They take it up ahead of any day work, and drop for it anything they'd drop for loot after a fight, or foraging, looking every 5 seconds. A Viking below three quarters of their health, an NPC Viking or a traveler leaves it alone.

- An archer shoots it from where they can see it within 15 meters, out of the bees' reach, an arrow every 2.5 seconds. Out of arrows, they go in with their weapon
- Without a bow, they walk under it and hit it with their weapon until it falls, stung all the while
- Once it falls, they pick up its queen bee and whatever else it dropped, the way they pick up [kill loot](#pick-up-kill-loot), and put it away. In a village where bees live, a Viking then [builds a beehive](#build-a-beehive) with it
- They give up on a hive they can't get to, or haven't hurt for 20 seconds - one hung too high for their weapon, say - and leave it alone for a while, keeping out of its bees' reach. They also give up at dusk, or once they're below three quarters of their health, stepping out of the bees' reach

### Take Out a Spawner

Day or night, a PC Viking who sees a greydwarf nest, body pile or other spawner of monsters within their view range of 50 meters, and within 40 meters of their village's edge, is alerted and takes it out. They take it up ahead of any day work or their jobs at dusk and night, and drop for it anything they'd drop for loot after a fight, or foraging, looking every 5 seconds. A Viking below three quarters of their health, an NPC Viking or a traveler leaves it alone. So does every Viking with a spawner of animals, or of the Bog Witch's Kvastur, which leave players alone.

- An archer shoots it from where they can see it within 15 meters, an arrow every 2.5 seconds. Out of arrows, they go in with their weapon
- Without a bow, they walk up to it and hit it with their weapon until it falls
- They fight what it sends at them like any enemy, then go back to it
- Once it falls, they pick up what it dropped, the way they pick up [kill loot](#pick-up-kill-loot), and put it away
- They give up on a spawner they can't get to, or haven't hurt for 20 seconds, and leave it alone for a while. They also give up once they're below three quarters of their health

### Put Away What a Quest Brought Home

Back from a quest, they put away what they found, the food and meads they packed and didn't use and the tool they took, before anything else - even at night. By day, raw meat goes to a lit cooking station with room first - in a city, only for the Chef and Baker in their work time. A Dverger circlet they brought home for themselves, they wear.

### Lighten the Load

Carrying more than they can, with something to spare, they lighten their load before anything else but the piece they're rebuilding (see [Rebuild the Village](#rebuild-the-village)), day or night - before gathering at the fire, keeping watch or going to bed, and before keeping guard in a raid. What they can spare is anything they carry for the village, or of their own that they don't keep - they always keep the gear they wear, their best melee weapon and bow, the arrows for it, their shield, torches, their hammer, their axe if they're a city's Woodcutter and a Dverger circlet. They put the heaviest of it in the nearest chest with room within 20 meters - only as much as takes them back under what they can carry - or with no chest, drop it where they stand, until they're no longer slowed. In a fight they drop it on the spot - see [Drop What Slows Them](#drop-what-slows-them).

A city's Merchant can be left carrying more than they can by what players trade at their shop, since they take all of it rather than leave any on the ground for a player to pick up (see [The City's Merchant](TRADER.md#the-citys-merchant) in TRADER.md). Every 5 seconds, laden like that, they drop whatever they're doing - minding the shop included, but not shaking hands (see [Shake Hands](#shake-hands)) or rebuilding a piece - to lighten their load, walking it to the nearest of the city's chests with room, however far, and trying the next when they can't reach one. They only drop it where they stand once no chest in the city has room or can be reached, and never drop it for a fight.

### Take Up Better Gear

A chest holding gear better than their own - never broken - they put on, carrying what it replaces to a chest:

- Armor with more armor, or for an empty slot - and in freezing weather, a piece that resists frost when nothing they wear does. A city's Vikings get their capes another way (see [Swap Capes](#swap-capes))
- A shield that blocks more - or any shield when they have none - unless their best melee weapon takes both hands
- A weapon that does more damage than their best of its kind, melee or ranged - for a [mage](LOGIC.md#mages), only a knife
- A utility item with a worn effect, for an empty utility slot. In a city, a Viking who takes a strength belt from a chest or finds one as loot hands it to the first in the city's order who is home and lacks one (see [Traders](QUESTS.md#traders) in QUESTS.md), and keeps it only when no one is ahead of them
- A Dverger circlet, when a PC Viking or a city's Jarl has none
- The trinket they prefer, by their gear and skills as they are now, when they don't wear it already (see [Trinkets and Adrenaline](LOGIC.md#trinkets-and-adrenaline)) - their old one going in a chest for whoever prefers it

In a city, the tools in the Smithy's chest, like its black metal axes, are only borrowed for quests and work, never taken up as gear.

### Fill Their Quiver

An archer missing at least a batch of their 100 arrows - 20 for wood arrows - with arrows for their bow in a chest, or with arrows in a chest better than their best, takes the 100 best of their own and the chest's, putting back their own that don't make the cut while the chest has room, and shoots their best first. One who already has better arrows leaves the chests' wooden ones for [training](#train).

In a village they go to the nearest such chest. In a [city](PLAINS_CITIES.md#raids) they go to the barracks' chest of good arrows first, then its practice arrows, and to the nearest other chest only when the barracks has none they need or they couldn't get to it in the last minute. They leave out arrows another archer is already on their way to take. They fetch [silver arrows](#silver-arrows) in the same order.

### Get Food

While the chests hold fewer than three foods for each Viking, getting more comes ahead of making paths and the village's upkeep, so a village kept busy repairing after attacks still gets meat. The food in a chest a Viking couldn't get to in the last 10 minutes doesn't count until one opens it, so a village whose food is out of reach still goes for more - unless that Viking couldn't get to the two chests they tried before it either, which says more about them than the chest, or was stranded off the ground they walk on, or held up in or at another house, at a door or gate that isn't the chest's house's, or anywhere else more than 10 meters from the chest and not at its house. Until the whole village has been loaded around you for 15 seconds, its food counts as enough, since its chests may not all be there yet. Not below three quarters of their health, and with fewer hunting than one for every 5 Vikings:

1. They [hunt](#hunt) the nearest wild prey that drops food and that they hunt themselves - leaving alone prey that drops none, like a draugr or a leech, and birds
2. With no wild prey about that drops food for any of the village's hunters, they [slaughter](#slaughter) one of the village's livestock

With neither, they go on to the rest of their work, and foraging still comes up four times as often among the [rolled jobs](#rolled-jobs) - as does hunting with prey near that drops food, not for birds or greylings. With no wild prey that drops food near for an hour, the village sends Vikings out on a hunting quest, already once the chests hold fewer than six foods for each Viking (see [How a Quest Is Picked](QUESTS.md#how-a-quest-is-picked)). A village's Providers go on getting food until the chests are well stocked (see [Provide Food](#provide-food)).

### Provide Food

Each village has 1 Provider for every 5 Vikings, or part of 5 - its Vikings out on quests counted too, but not its [Dvergr](LOGIC.md#pc-dvergr) - who see to its food first. They're picked at random by the client running the village from its PC Vikings, who hunt, and from its NPC Vikings only when there's no PC Viking left to pick, and stay Providers through world loads, renames and trips away. While a Provider is out on a quest, the village picks another in their place, and once all its Vikings are home it lets go of the Providers it has too many of, NPC Vikings first. A city has no Providers - its professions see to its food (see [The People](LOGIC.md#the-people) in LOGIC.md).

By day, until the chests hold 6 foods for each Viking - twice what keeps the village from being short (see [Get Food](#get-food)) - a Provider puts food ahead of making paths and the village's upkeep, doing the first of these they can:

1. [Tend the fields](#tend-the-fields)
2. [Feed the hens](#feed-the-hens)
3. [Hunt](#hunt) the nearest wild prey that drops food - a PC Viking not below three quarters of their health, an archer or anyone in a village with no archer, leading a [hunting party](#hunting-parties) for it from the Plains on
4. [Forage](#forage)

Cooking and meals at the cauldron already come ahead of getting food, and short of food a Provider hunts and slaughters like every Viking (see [Get Food](#get-food)). A Provider never leaves cooking, meals, the fields, the hens, foraging or slaughtering to an NPC Viking (see [Leaving Chores to NPC Vikings](#leaving-chores-to-npc-vikings)), and takes a place at hunting, foraging and tending the fields ahead of the village's other Vikings (see [A Few at Once](#a-few-at-once)). With the chests well stocked, they go on to the rest of their work like any Viking. In debug mode, a Provider's hover says so among their personality.

### Make Paths

A building of yours that grew a village no player started, with no path to the rest of it - while the village has a workbench, no other Viking is making paths and it isn't a thunderstorm - gets a path from its door to the nearest other house's. It comes ahead of the village's upkeep, since only one Viking makes paths at a time and the rest see to the upkeep.

1. They get a hoe from a chest, or craft one at the workbench, going out for its stone when the village has too little
2. They hoe the path every 1.5 meters, swinging every 1.2 seconds, clearing branches, stones and bushes as they go, the hoe wearing down as yours does
3. Water no wider than the village's bridges span - 14 meters for wood - is crossed on a bridge like theirs, wood, or grausten in the Ashlands and the Deep North, paying for its floors as you would - gathering the wood for a wooden one, or taking a stone one's grausten from the chests, 4 a floor, and leaving the bridge out when the chests hold too little - and hammer up when they reach the bank. The village repairs and rebuilds it like its other pieces
4. A broken hoe is repaired at the workbench. Once it's done, they repair the hoe and put it in a chest, even their own

A Viking called away partway - by a fight, the cold, dusk or the like - puts the hoe away, and whoever takes the path up next, them or another, carries on from the spot and bridge it was left at. A house with no way through is given up on.

### Build Bridges

In a Swamp village, a piece to repair or rebuild that the Vikings would have to swim to, like one of a hut standing in the water, gets a bridge first. One Viking with a hammer builds it by day, out of a thunderstorm.

1. They plan the shortest way over the water from the village's dry ground, at most 30 meters, around trees, buildings and islets
2. They gather all its wood from the chests and the ground, paying for each piece as you would
3. They build it with one swing from the village's side: wood floors half a meter over the water, with wood poles under both ends and every third floor, and stairs down at the far end

The rest of the Vikings leave the pieces there until the bridge is built, for up to 20 minutes. With no way for one, no wood to be had or no way to where it starts, they swim there as before and don't try for a bridge again for 30 minutes. A piece you point out to a Viking they repair at once, swimming if they have to.

The village repairs and rebuilds the bridge as far as 12 meters past its edge, but doesn't grow to take it in.

### Repair the Village

A piece of the village below full health - within 12 meters past its edge or inside a house, those you built included, but only one you could build with a hammer, never the world's own props like a fuling camp's lox ribs - they repair, the nearest first, with one swing of a hammer, taking nothing. In a village, an NPC Viking leaves a piece alone while an enemy is within 20 meters of it, and a PC Viking does while one that's alerted is. In a [city](CITIES.md#maintenance-worker), only the pieces on the ground it cleared and built on count - inside its walls out past the moat, and its farms and the banks around them - along with its dock, so the world's own ruins out beside its walls are left alone, and each Viking only takes up a piece their profession lets them walk to - wherever it stands for the Maintenance Worker, or a Hunter, Forager or Woodcutter working as one for the day. Outside the walls, past the moat's near bank, an NPC Viking leaves a piece alone while an enemy that fights back is within 20 meters of it, and turns back from one when an enemy comes that near, rather than going out among the enemies. A piece the rain is wearing down - out in it with no roof over it, as the game wears your own - they leave until it's dry while it's above half its health, since the wet would only wear it down again. One under water, like a dock's poles, never dries, so they leave it at the half health the water wears it to, and only repair it once something else has damaged it further. A pen's fence or wall they repair from outside the pen, going in only for a piece they can't reach from outside it. A piece out over water or standing in it, like the dock's floor and its poles, they repair from the floor beside or above it, through that floor, rather than swimming under it. With no such floor in reach, they swim to it, but leave it for 5 minutes when the swim there and back takes more than 80% of their full stamina. In a Swamp village, a piece across the water waits for a bridge (see [Build Bridges](#build-bridges)). A piece high above where they'd stand, with something between it and their eyes there, like the top of a tower's spire, they leave without walking there. Held up on the way - stuck, 90 seconds without getting 2 meters nearer the spot they walk to than they've been, so a long walk across a city goes on as long as they're getting somewhere, or at that spot with something between them and the piece - they repair it from where they stand if it's within 8 meters of their eyes, through whatever is in the way, as far as your own hammer reaches. Otherwise they leave it for 5 minutes.

### Clear Snow

In the Deep North, a piece in the village's rings - those you built included - with heavy snow on it is cleared with one swing of a hammer, knocking all its snow off, the nearest first. Then the nearest deep snow on the village's ground, outside its houses, cleared within 4 meters with one swing. Like a repair, they give up on either once they go 90 seconds without getting 2 meters nearer the spot they walk to than they've been.

### Repair Their Gear

A piece of their gear below three quarters of its durability sends them to the nearest of the village's workbenches, forges, black forges and galdr tables whose level can repair it - under a roof, and lit when it needs fire - where they repair every worn piece it can, most worn first, 1.5 seconds each, raising their crafting skill. The village's butcher knife counts while a Viking keeps it to repair (see [Slaughter](#slaughter)), and goes back in a chest once they're done.

A piece below 60%, other than a cultivator or scythe, is repaired ahead of loot and most other work, though not for 2 minutes after a fight, when loot comes first. It's also repaired before they go to bed, unless they're one of a city's Watch with their watch 2.5 hours away or less. Quests, eating and a post on watch still come first. They leave it for later while they're below three quarters of their health or freezing, during a raid, or outside a city's walls at night. When they can't get to the station within 5 minutes, they go on to bed or their work and don't put the repair first again for 10 minutes.

In a [city](CITIES.md), they repair their gear at the Smithy, or at another station inside the walls when the Smithy's can't repair it or be reached. The farms' forges repair only cultivators and scythes, which go to the nearest farm forge whose level is high enough. They go to the Smithy's instead when no farm forge can be reached, like at night with the gates shut, or when the Viking's profession keeps them inside the walls.

A weapon below three quarters is worn out when the only station that repairs it isn't one their biome's villages get (see [Crafting Stations](PROGRESSION.md#crafting-stations)). Skoll and Hati, which only the black forge repairs, is worn out this way before the Ashlands. A Viking swaps it for a weapon from the chests that isn't worn out, the next time they look there for better gear, and puts the worn one away. They never take up a worn out weapon.

### Rebuild the Fire

The village's bonfire or campfire, destroyed, is built back with one swing once what it takes is at hand, paying for it as you would - a bonfire's surtling core, 5 elder bark, 5 fine wood and 5 core wood, or a campfire's 5 stone and 2 wood - taken from the chests or what they carry. It dropped all of that as it broke, which they pick up and put away like any loot (see [Rebuild the Village](#rebuild-the-village)). Gathering fires you made aren't.

### Take Down a Sitting Log

The village took up a new fire, and one of the sitting logs it built by the old one still stands - they knock it down with one swing. It drops the 2 core wood it's built from, which they pick up and put away like any loot, and which builds it back around the new fire.

### Look After the Cart

Every village from the Black Forest on keeps a cart, which you can open but not pull while a Viking is within 100 meters, but not in the Ashlands (see [The Cart](LOGIC.md#the-cart) and [Taking the Vikings' Carts and Boats](LOGIC.md#taking-the-vikings-carts-and-boats) in LOGIC.md). One Viking at a time, each looking every 10 seconds:

1. Takes what a cart brought to the village out of it, as much as they can carry, reaching in the way you open one, as they do a chest (see [Chests](#chests)), and puts it away in the chests like any loot, then comes back for the rest. An old cart is emptied wherever it stands. With no room to carry anything, they leave the cart alone for a while, and they leave one you have open
2. Takes down an old cart once it's empty - one swing, dropping nothing. Old carts are those that turned up again after the village built another, and those [left behind on the road](LOGIC.md#taking-the-vikings-carts-and-boats) near it
3. Fetches the village's cart back when it stands outside the village or a city's walls, or in a gateway of a city or a stake wall - walking to its handle, hooking it up the way you do and pulling it home to a spot beside a house, nearest where it stood, or else on the nearest open ground in the village when no house has room (see [The Cart](LOGIC.md#the-cart)). When it snags on something and holds them up for 3 seconds, they walk on 4.5 meters without it, and it's set down on their way behind them and hooked up again. One that tips over or comes loose for 3 seconds is set down behind them where they are
4. Builds a cart when the village has none - from nothing, like their boats, putting it up with one swing beside a house, or else on open ground in the village when no house has room

They go out to an old cart only while another Viking is home, in a village of more than 2, with no enemy within 50 meters of it but harmless prey or a lone greyling, and never to one in a ward. A city's Farm Guards go no farther than its farms, for its own cart too.

Building, fetching, taking one down and emptying one outside the village end at dusk, and a fight unhooks the cart where it stands. A Viking who came home from a quest pulling the cart brings it into the village before anything else, even at night, as part of [putting away what a quest brought home](#put-away-what-a-quest-brought-home). When they can't pull it, they try again after a minute.

### Build Back a Lost Boat

A boat of the village's that was lost on a quest is built back where it was moored (see [Boats](LOGIC.md#boats) in LOGIC.md) - from nothing, like all their boats, with one swing of a hammer from the dock beside it, or from the shore. One Viking at a time, each looking every 10 seconds.

Where they can't get within 8 meters of its home, they build it from the water's edge instead, in the nearest water deep enough, and it's moved to its home once no player is near.

They go only while another Viking is home, in a village of more than 2, with no enemy near the spot, and never to one in a ward or with a ship lying in it. One who can't get there, or finds no water deep enough, tries again after 5 minutes. It ends at dusk.

### Build More Chests

For 10 minutes after a lot comes into the village at once - Vikings coming home from a quest, travelers arriving, or a cart being emptied - one Viking at a time looks every 15 seconds at the village's own chests, every chest the Vikings use (see [Chests](#chests)), yours included. When they have fewer than 4 free slots between them, they build a wood chest - gathering its 10 wood like any piece's, then putting it up with one swing - in a house of the village's core holding fewer than 4 chests, the two it was furnished with and two more: against a wall as near one of its chests as fits, within 4 meters, or in a house with none, as near its middle, keeping the way from a door to every bed and piece clear, the way the house was furnished, houses holding a chest first and then the nearest. The chest is one of the village's own pieces, which they build back like the rest. With no room in any house, they don't look again until more comes in. It ends at dusk.

### Shut the Refinery's Gate

A [city](CITIES.md#maintenance-worker)'s Maintenance Worker shuts the iron gate of its eitr refinery once it has stood open for 20 seconds with no player, Viking or Dvergr inside (see [The Eitr Refinery](LOGIC.md#the-eitr-refinery) in LOGIC.md). They leave it to anyone who goes in before they get there.

### Feed a Valkyrie

A harbor's Maintenance Worker feeds one of its valkyries who is hurt, hungry and out of food, so she can heal (see [Valkyries](MISTLANDS_CITIES.md#valkyries) in MISTLANDS_CITIES.md). No harbors are placed yet.

- Hurt is below 75% health, or still resting after she withdrew from a fight
- They look every 20 seconds in their work time, and wait until she has landed
- They take one hare meat from a chest, or a raw fish with no hare meat, and put it in her inventory. From the deck, they can reach her up on her perch

### Fuel a Shield Generator

A city's Maintenance Worker keeps its shield generators full of charred bones, since a dome shrinks as its fuel runs down - from 30 meters to 10. An Ashlands city's onions grow under it (see [ASHLANDS_CITIES.md](ASHLANDS_CITIES.md)). No Ashlands cities are placed yet.

- They look every 20 seconds in their work time, and go as soon as a generator has room for a bone, the emptiest first
- They bring as many bones from the chests as it takes, 10 for an empty one, and put them in one at a time
- The city keeps 100 bones, and its Adventurers storm [charred fortresses](QUESTS.md#charred-fortresses) for more

### Rebuild the Village

A piece of the village that was destroyed is built back, the lowest first - only one you could build with a hammer, never the world's own props like a fuling camp's lox ribs - and so is each station upgrade a blueprint building was built without that the village's biome needs, where the design had it - and a house with nothing left standing last, each with one swing - paying what you'd pay for it: all of its plain wood, and the rest of what it takes, like stone, fine wood or iron, taken from what they carry or the chests first, so a piece waits until the chests hold all of it - and its boss drop, like a pyre's kindled ribs, taken from the village's hidden store (see [Repairing and Rebuilding](LOGIC.md#repairing-and-rebuilding) in LOGIC.md). They carry everything a piece takes at once, even when it's more than they can carry, like an oven's or a blast furnace's, and walk there encumbered. They can build past a crafting station or its upgrades, like a workbench's upgrade behind the workbench, but not through a wall. Laden like that, they leave done food and loot until the piece is built, but still [drop what slows them](#drop-what-slows-them) for a fight. Cut short by anything else, they [lighten their load](#lighten-the-load) first. A piece with an enemy near it, a pen's fence included, waits as it does for [repairs](#repair-the-village). In a [city](CITIES.md#maintenance-worker), each Viking only takes up a piece their profession lets them walk to, and an NPC Viking keeps away from one outside the walls with an enemy near it, as for [repairs](#repair-the-village). Short of what a piece takes, the village works toward it ahead of its gear (see [Work Toward the Goal](#work-toward-the-goal)), and what a piece dropped as it broke they pick up from where it lies like any loot. A piece of a pen's fence, wall or gate comes first, ahead of putting away loot and everything after it, since the gap lets the pen's animals out - they build it back from inside the pen when that's where their way to it leads, and one a Viking couldn't get to, or left to get out of a pen before building it, is left to its turn with the rest for 5 minutes. A piece they keep failing to get to they give up on for a while, as they do anything out of their reach (see [Repairing and Rebuilding](LOGIC.md#repairing-and-rebuilding) in LOGIC.md). A barrel takes a barrel hoop as well as its wood, and stays down while the village has none - what a destroyed piece takes lying in the village, like a hoop while a barrel is down, they pick up even with no chest room for it, and keep to build the piece back rather than carry it out, so a Viking carrying it builds it back themselves rather than leave it to an NPC Viking (see [Barrels](LOGIC.md#barrels) in LOGIC.md). A fence section or beehive with nothing to hold it up where it stood goes onto the ground under it, the way a farm's are as it's laid out, and one over ground more than 2 meters down isn't built back at all, nor is a piece that would stand wholly under the ground, where nothing holds it up, or one that would end up anywhere but where it stood - a fence section is never raised to meet the ground. The village's training dummy, destroyed, is built back after the pieces that aren't in ruins, where it stood and facing the way it did, for its 5 fine wood, 10 bronze nails and 5 ectoplasm (see [Training](LOGIC.md#training) in LOGIC.md).

### Stack the Fire

The village's fire, or a gathering fire, that isn't full and has no other Viking at it, they stack with up to 12 wood in one go, a piece every 0.8 seconds, from outside its flames - or with Quick Fill ([Thunderstore](https://thunderstore.io/c/valheim/p/Kriona/QuickFill/), [Hexium](https://valheim.hexium.gg/mods/Kriona/QuickFill), [Nexus Mods](https://www.nexusmods.com/valheim/mods/4343)) installed, all they carry that fits at once, the way it lets you. With Torch Chores installed, a fire whose wood is in the chests is filled from them instead (see [Fill From the Chests](#fill-from-the-chests)), so they only stack it with wood they gather from around the village.

The village's other fires that burn wood are restocked the same way once they've burnt down to half. These are the fire pits and hearths of its houses and the campfires players built in it. A city's Player House's fires are left to the player. A fire beside an eitr refinery waits until the refinery has stopped, unless it's down to 2 wood (see [The Eitr Refinery](LOGIC.md#the-eitr-refinery) in LOGIC.md).

### See to a Fire That's Out

The village's own fire gone or burnt out comes ahead of everything but a fight. Every 3 seconds each Viking who's awake looks at it, and the first free to do so drops whatever they're doing - but keeping watch, guarding through a raid, eating, resting by the fire while wounded or lightening their load - to see to it, one Viking at a time: a destroyed fire they build back the way they [rebuild the fire](#rebuild-the-fire), once what it takes is at hand, unless a ward keeps them from building there, and one that has burnt out to no fuel at all they [stack](#stack-the-fire) with wood, while there's wood in the chests or around the village to get. A fire that has only burnt low is stacked in the usual turn. With Torch Chores installed and wood in the chests, a burnt-out fire is left to [fill from the chests](#fill-from-the-chests), which relights it on its next round.

### Fuel the Lights

The village's lights (see [Lighting](LOGIC.md#lighting) in LOGIC.md) burn day and night. Once one in the village's core or on its dock has burnt down to half - a standing torch, a resin candle, or a sconce, brazier or other torch a player built there - one Viking at a time takes its fuel from the village's chests, as much as the burnt-down lights take up to 20, and walks to each, nearest first, filling it a piece every 0.8 seconds, or all that fits at once with Quick Fill installed, up to 40 pieces in one go. What they have left they put back in a chest. The wisp torches of the Mistlands burn nothing, so they're never fueled, but the wood torch on the dock there is. A resin candle takes resin from them too, so it never goes dark for good - the game doesn't let you refill one without Torch Chores' Refill Candles setting. A candle that was put out - by a player, or by rain on one outdoors - they switch back on as they fill it, the way your E does, but one that's still wet they leave out, since the rain would only put it out again. With Torch Chores installed, a light whose fuel is in the chests is filled from them instead (see [Fill From the Chests](#fill-from-the-chests)), so they only carry fuel to one when the chests have none and they carry some - but for the resin candles, which Torch Chores fills only with its Refill Candles setting on, so otherwise they always carry resin to those.

### Add Lighting

Every 30 seconds the village looks first for a door of a house in its core, not built from a blueprint, with no light within 3 meters - its fire, gathering fires, torches and wisp torches, and the torches still to be built back after they were destroyed - and then along the lines its paths run between its houses for a stretch in its core more than 10 meters from every light. That's a new house or path, like one added for a player's bed. In the Mistlands, the paths near a wisp fountain count as lit too. One Viking at a time takes what the torch is made of from the village's chests - resin, and iron for an iron torch, or a wisp and Yggdrasil wood for a wisp torch - and gets any plain wood it takes, then builds the village's torch (see [Lighting](LOGIC.md#lighting)) with one swing - by a door, 1 meter out from the wall and 1.8 meters to the side of the doorway, on whichever side has room, off the lines its paths run along, the way the torches by its doors go up as it's laid out, or along a path, on open, level ground 1.5-2.5 meters beside the path's paint, off the path, out of the houses and the water. A spot with no room for a torch is left for 10 minutes. The torch is one of the village's own pieces from then on, built back when it's destroyed.

A wisp torch waits until the night watch has [picked a wisp](#pick-wisps) for it. With a wisp but no Yggdrasil wood, the village goes on a quest for the wood (see [How a Quest Is Picked](QUESTS.md#how-a-quest-is-picked) in QUESTS.md).

### Deliver Food and Mead

A [city](CITIES.md#jobs)'s Chef, Baker and Brewer do this, ahead of their cooking - everything they deliver in the last hour and a half of their work, and at any time in their work what has filled the chest it comes from, down to room for less than a stack, so their making goes on, and what a place they deliver to has none of (checked every 15 seconds while there's nothing to deliver). The Chef leaves every delivery to the Maintenance Worker, making them only in a city without one. While a Maintenance Worker is at work, the Baker leaves the end of work and the places out of a food to them, and goes out only for a chest that has filled. The Chef's food is onion soup and cooked lox meat from the Cookhouse's chests, and its cooked deer meat while the city is on the [deer diet](PLAINS_CITIES.md#food), the Baker's bread and cloudberries from the Bakery's, keeping back 100 cloudberries for the feasts, and the Brewer's medium stamina and healing meads from the Brewery's. Each goes to the barracks' and taverns' food chests and every house's misc chest - the Chef and Baker leaving out their own house, where their food is kept already - until it holds 3 days of it for the Vikings who live there: each food for those whose diet has it, eaten again once it's 60% worn off, and a mead of each kind a day for everyone. The barracks' 5 food chests count together, each taking what it keeps until it's full. A trip takes everything due to go out at once, and with it every other item they deliver that a place is short of: they take each item from the chest it's kept in, then go to every place short of it, the nearest first, putting in as much as it's short of and the chest has room for - as much in all as the chests it comes from hold and they can carry, by weight and free slots. They jog the whole round. While the city is low on food, a trip of the Chef's, by the Chef or a Maintenance Worker, also carries the city's backup food from the Cookhouse's pantry and the Storage Hall: each place gets a day of meals for those on the PC Vikings' diet who live there, counting the meals of their diet it holds, the food with the most health going first. With too little for everyone, each place gets its share by how short it is. A trip goes out even when the backup food is all it carries. The backup food goes only in the chests the food is delivered to, which take it only from a delivery.

A harbor's Chef has cooked seeker meat, hare meat and fish to deliver, an Ashlands city's Chefs onion soup, cooked asksvin tails and cooked volture meat, and a Deep North city's Chef cooked moose meat and Meat in Bread. The Baker has nothing to deliver but a Deep North city's cooked seal blubber, and the Brewer has major healing mead in place of medium (see [A Harbor's Diets](CITYFOOD.md#a-harbors-diets) in CITYFOOD.md).

The [Maintenance Worker](CITIES.md#maintenance-worker), or a Viking who took it up for the day, delivers for the Chef or the Baker, whichever has more of their orders undone (see [Work Orders](CITYPLANNER.md#work-orders)). They go in the last hour and a half of their work, when a place is out of a food, or when a chest the Chef's food comes from has filled. A trip comes ahead of picking up loot and repairing, once they've put away any loot they carry, when a place is out of a food or the places are short of 100 or more of the cook's foods in all. They pick at most one trip that way every 5 minutes. Any other trip comes after the repairs, the fire and the lights, and ahead of bringing in the flour. A trip is the one the cook would make. Only one Viking at a time carries each food or mead, and a trip leaves out what someone else is carrying (see [Work Orders](CITYPLANNER.md#work-orders)).

The [Jarl](CITIES.md#jarl) delivers the Chef's and Baker's food too, in up to half of their idle time at work, whenever a place is short of it:

- A trip takes the place of a chat, petting an animal, keeping a lookout, strolling or standing about. Everything else they do comes first, and breaks into a trip they're on. They go on with the trip afterward, keeping the food with them
- They set out only while they've spent less time delivering than idling that day, so a trip may run a little over
- A trip goes to at most 3 buildings - those out of a food first, then those with the smallest share of one left. They visit the nearest first
- The food is the Chef's or the Baker's - whichever a place is out of, then whichever has more of their orders undone. They leave out any food someone else is carrying, and carry no backup food
- Once they've picked a food up, the Maintenance Worker can carry more of it at the same time, leaving out what the Jarl is bringing
- They make no trips on a day a Dvergr envoy is expected or visiting, during a celebration or after dark, and start none in the last hour and a half of their work. Food they still carry then goes back to the chest it came from

The Chef also fetches what the Cookhouse cooks with from the farm, after their cooking and meals: onions from the Farmhouse's onion chests and lox meat from its chest of things passing through, as much as the Cookhouse's chest of it has room for and they can carry, until that chest is full. They leave the farm the onions its fields still need for planting, less what the Farmers carry (see [Tend the Fields](#tend-the-fields)). Once the Cookhouse's chest of either holds less than a stack, the fetch comes ahead of their cooking, since the meals they make while their food cooks come from the Cookhouse's chests.

The [Maintenance Worker](CITIES.md#maintenance-worker) fetches the same, after bringing in the flour and ahead of sorting the chests. Only one Viking at a time takes the city's fetch of each (see [Work Orders](CITYPLANNER.md#work-orders)).

A city's Vikings eat from their own home's chests first, where their food is delivered, and only when those hold nothing they eat now from the city's other chests.

### Set Out the Feasts

A [city](PLAINS_CITIES.md#food) has 9 places for its Plains feasts, 5 on the barracks' tables and 2 in each tavern. The Maintenance Worker, or a Viking who took it up for the day, puts a new feast from the Bakery wherever one is gone or eaten up. The Baker does it while neither is at work.

- They take a Serving Tray for it, their own or the spare from the Bakery's misc chest, and repair it at a workbench once it's worn
- One Viking at a time does this, taking as many feasts as there are empty places
- A place whose table is gone waits until it's rebuilt
- A table they can't get to is left alone for 5 minutes, or longer after several tries
- On a diet without feasts, none are set out

### Eat From a Feast

A city's PC Vikings and Farmers, and the NPC Vikings of a city past the Plains while food is enough, walk to a feast and eat a serving about once a day, first thing as they wake up when they can. They eat in the building they live in while a feast there has servings left, and otherwise in the nearest building with any, from its most eaten feast.

The city's feasts are for its Vikings. A player who tries to eat one, or to take one from the city's chests, is told "The feast is for the city's Vikings". A feast that's broken drops nothing.

### Brew

Only a [city](PLAINS_CITIES.md#brewer)'s Brewer does this, in their work time, ahead of the farm fetching and the rest of the chores. The Brewery's 4 fermenters run on a 2-day rotation (see [Chests](LOGIC.md#chests) in LOGIC.md): mead takes 1.33 days to ferment, so each fermenter is set one day and tapped the next, 2 each day.

1. A fermenter whose mead is ready is tapped the way you tap it, and the Brewer picks up the meads that pour out and puts them in the Brewery's mead chest
2. An empty fermenter is set only on its own days - every other day - so the pairs stay a day apart. A fermenter tapped early waits for its day. Of the mead bases the chests hold, it's set with the one whose mead has the largest share of its place in the mead chest left to fill, once what's already fermenting or on its way there is counted. So the poison resistance mead, kept only up to 20, has its turn beside the healing and stamina meads, kept up to 110 each. With no base held whose mead's share of the chest has room left for the 6 meads a base makes, nothing is set, and the Brewer minds their shop (see [Mind the Shop](#mind-the-shop))

With no fermenter to tap or set, the Brewer makes mead bases at the Brewery's mead ketill, the way a meal is made at the cauldron (see [Cook a Meal](#cook-a-meal)) - keeping 2 of each made ahead, one for each fermenter of the pair set each day, while the city's order for its mead asks for the 6 meads a base makes (see [Work Orders](CITYPLANNER.md#work-orders)). So they stockpile each mead until its share of the chest is full, however many days of mead the city has, counting the meads on their way home, the bases already made and what's fermenting. They take what a base needs from any of the city's chests, like the Smithy's coal for the poison resistance mead, but cloudberries only from those the Baker can spare: they leave the Bakery enough for the feasts the city's Vikings eat in a day, and at least the 100 kept back from deliveries, and never take those delivered to the houses and taverns.

A [harbor](MISTLANDS_CITIES.md#mead)'s Brewer makes major healing mead and medium stamina mead. They leave the Chef enough royal jelly for all the porridge and seeker aspic the feasts and mages are short of. No harbors are placed yet.

An Ashlands or Deep North city's Brewer makes only medium stamina mead.

With nothing else to brew, by day, the Brewer goes round the city's beehives - the Brewery's and the farms' apiaries. A round is due once the hives hold a honey each on average, which is about once a day, or once the city's chests hold fewer than 20 honey and the hives at least 8 between them. A hive makes a honey every 16 game hours and holds 4, and a full hive makes no more. So once a hive is ripe, holding 3 honey, the round comes ahead of putting away loot, cooking and brewing. They take the honey from each hive that holds any, the ripe ones first and then the nearest, until none is left that they can carry and a chest has room for. Then they put it in the Brewery's honey chest.

On the [Harvest Festival](EVENTS.md#harvest-festival)'s day, the Brewer makes one round in the morning, starting before noon, and does no brewing. A hive counts as ripe at 2 honey that day, since it could fill before the next day's round. Once there's no honey left that they can take, they have the rest of the day off. With no one working as Brewer, one Forager takes the honey instead, once a hive is ripe.

### Plant Trees

A [city's](CITIES.md#maintenance-worker) Maintenance Worker replants the trees of the city that were cut down, nearest first, by day in their work time and not in a thunderstorm. A tree is noticed missing within a minute.

1. They get what planting the tree takes you, 1 birch seed for a birch, from the city's chests. The Woodcutters bring seeds home from their [chop trees quests](QUESTS.md#a-citys-wood)
2. They get a cultivator, leaving those set aside for the Farmers, Farm Guards and Weaver
3. If the tree's stump is still there, or a log lies within 2 meters, they get a black metal axe from the Smithy and chop it up, swinging every 1.2 seconds. Their hits do an axe's damage and raise their Woodcutting skill, as yours do
4. They plant the sapling with a swing of the cultivator

Both tools wear down as yours do. They repair one that breaks before going on, and one below half its durability after the last tree, then put both back. Without the seeds or a tool, the tree waits until the city has them. They leave a tree they can't get to alone for 5 minutes, and never plant where you've built something.

### Sort the Chests

Only a [city](CITIES.md#maintenance-worker)'s Maintenance Worker does this, in their work time, once the repairs, the fire and the lights are seen to, the cooks' food is delivered, the flour is brought in and the farm's onions and lox meat are fetched (see [Deliver Food and Mead](#deliver-food-and-mead)). Each of the city's chests keeps only its own things (see [Chests](LOGIC.md#chests) in LOGIC.md):

1. A shop's wood chest - the Bakery's, Cookhouse's and Brewery's up to 200 wood, the Smith's up to 400 - below what it keeps is stocked from the Storage Hall's wood chests, the emptiest first, carrying as much as it's short of and they can carry. One below 20 wood is stocked ahead of the repairs
2. The Bakery's lox meat chest below the 40 it keeps for the Baker's pies is stocked from the Cookhouse's lox meat chest, carrying as much as it's short of and they can carry. This comes right after the farm fetch. Below 20 lox meat, a batch of pies' worth, it comes ahead of picking up loot, once they've put away any loot they carry. Only one Viking at a time makes this run, the Maintenance Worker or one who took it up for the day, whichever game runs them (see [CITYPLANNER.md](CITYPLANNER.md#taking-an-order)). The Chef never takes the Bakery's lox meat to cook
3. Then something in a chest that doesn't keep it - a stack of stone in a shop's chest, say - or that only passes through, is carried to the nearest chest that keeps it with room for it, as much as that chest takes and they can carry. Something whose chest is full or open to a player stays where it is until it's free. Anything but lox meat in the Farmhouse's chests they leave to the Farmers, below

What they carry is carried like loot, so a trip cut short still ends with it put away in a chest that keeps it. Only the chests a city was built with are sorted - never a chest you built.

The Farmers do that part themselves (see [Farmer](PLAINS_CITIES.md#farmer)): in the last hour of their shift, after the fields but ahead of their other chores, they take the lox pelts and trophies passing through the Farmhouse's chests to the chests that keep them - the trophies to the Storage Hall, the pelts to the Smith - and anything else in a Farmhouse chest that doesn't keep it, leaving the lox meat for the Chef to fetch.

The [Woodcutters](CITIES.md#woodcutter) stock the shops' wood too, whenever a shop is short of 50 or more, ahead of the chores of a profession they took up for the day.

### Get Resin for the Lights

With lights to fuel or a torch to add and no resin in the chests, a PC Viking [gathers it](#craft-a-torch) the way they do for a torch of their own - hunting greylings near the village, or from the Black Forest on, greylings or greydwarfs, whichever they expect more resin from (see [Hunt](#hunt)). The village also sends a quest for resin (see [How a Quest Is Picked](QUESTS.md#how-a-quest-is-picked) in QUESTS.md).

### Fill From the Chests

With Torch Chores ([Thunderstore](https://thunderstore.io/c/valheim/p/Kriona/TorchChores/), [Hexium](https://valheim.hexium.gg/mods/Kriona/TorchChores), [Nexus Mods](https://www.nexusmods.com/valheim/mods/5083)) installed and turned on, every one of the village's chests is a fuel chest to its Vikings, with no need to mark one. On each of Torch Chores' rounds - every 10 seconds unless its Interval says otherwise - one Viking of the village at a time tops up every fire within the village that burns fuel from the chests: its torches, sconces, braziers, its fire and gathering fires, hearths, and any other you've built there, whether or not Torch Chores' own settings leave that kind of fire out. Each takes as many whole pieces of its fuel as fit, from the chest nearest it first and the next when that runs out, with the sound and flare of fuel going in unless Torch Chores' Fill Effects is off. A resin candle filled this way that was put out is switched back on, unless it's wet, as when they [fuel the lights](#fuel-the-lights) by hand. Nothing outside the village is filled, and nobody walks to the chests or the fires for it - the Viking only has to be in the village and not fighting.

The Vikings still [fuel the lights](#fuel-the-lights) and [stack the fire](#stack-the-fire) by hand when the chests have none of the fuel, with what they carry or gather - and out of resin, they still [go out for it](#get-resin-for-the-lights). The oven isn't a fire to Torch Chores, so they keep [fueling it](#fuel-the-oven) themselves.

### Craft Arrows

An archer missing at least a batch of their 100 arrows crafts more, when they have fewer than 40, or the chests and what they carry hold 40 more wood than a batch takes - and no chest has arrows for them. They make the arrows that do the most damage that the village has the station and everything but the wood for - flint, fire, bronze and the like - leaving what the village's goal needs (see [Work Toward the Goal](#work-toward-the-goal)), or else wood arrows at the workbench, 8 wood for 20. Silver arrows are left for [silver arrows](#silver-arrows).

While they have an arrow left, they first go out for what the best arrows the village's stations can make are short of - flint, feathers or resin, say - rather than settle for worse. They craft batch after batch, each raising their crafting skill and perhaps giving a bonus the way crafting does for you, until their quiver's full, they run out of something, or they can't get to the station - going on past dusk.

In a village, an archer at the chest takes an ingredient only while there's still enough for the batch beyond what the goal needs, since others may have taken some first. Otherwise, one already carrying part of the batch goes on to the best arrows they can still make at that station, and one carrying none of it stops.

A [city](CITIES.md#smith)'s Smith also crafts arrows for its barracks, in their work time, after the Vikings' own. The wooden arrows its archers [train](#train) with come first: once the barracks' practice chest is 72 short of 288, a training session for each of its 4 T.W.I.G.s, they craft until it has them all. Then they craft the best arrows the city's stations can make from what its chests hold - among those the barracks keeps, which leaves out silver arrows - a batch at a time, while the barracks' chest for them has room for another batch past the arrows already carried for it. With the chest full, or the city short of what the arrows take, they don't craft.

The Smith carries the arrows until there's nothing left to craft or smelt, then takes them all to the barracks in one trip. They go sooner when their work time ends, when they can't carry another batch, when they have all the wooden arrows the practice chest is short of, when the barracks' chest for the other arrows they carry is empty, or during a raid. Arrows a Smith drops as they die are picked up and put away like any loot.

### Craft a Torch

By day, a Viking with no torch, or only one worn down to half, takes one from the village's chests that's less than half worn. With none there, they craft one where they stand - going out for the resin when the chests have none, hunting greylings or greydwarfs for it, which only PC Vikings do. With two or more, or a Dverger circlet of their own, they don't. See [Torches](#torches) for dusk and night.

### Craft a Second Weapon

One Viking at a time:

- With no bow, when the village's chests and what they carry hold the wood for a crude bow and a batch of wood arrows, they craft a crude bow at the workbench - going out for leather scraps when the chests are short
- With only a bow, they craft a flint axe when the village has any flint, going out for the rest - or a stone axe when there's stone in the chests or to be found, going out for it - or else a club, from wood
- A [mage](LOGIC.md#mages) with no knife crafts a flint knife, going out for what the chests are short of

In a [city](CITIES.md), they get the missing weapon ahead of picking up loot and the rest of their chores: one from the chests they'd take up, or else one they craft from what the chests hold, going out for nothing. A Viking on watch gets it before going to their post, looking at most every 2 minutes.

### Craft Better Gear

Every 15 seconds, while no other Viking is arming themselves, they look for the best weapon, shield and armor better than their own, and while they wear no trinket the one they prefer, that the village's stations, upgraded far enough, and chests can make, wood included. They craft the first of a melee weapon, a bow, a shield, chest, legs, head and shoulder armor, then the trinket, and put it on, carrying what it replaces to a chest - never a shield while their best melee weapon takes both hands. They don't go out for anything for it, and they leave what a destroyed piece of the village takes to build back (see [Work Toward the Goal](#work-toward-the-goal)).

In a [city](CITIES.md#smith), only the Smith crafts new gear, in their work time, for the city's PC Vikings to take up from the chests in their own time:

- **The goal's piece:** when the city's [goal](#work-toward-the-goal) is a new piece and the city has everything it takes, ahead of the tools and the smelting
- **Spare gear:** with the tools stocked, nothing left to smelt and the arrows taken to the barracks, every 30 seconds they look for gear to craft from what the chests hold past what the goal needs and what the city [keeps for tools and arrows](#upgrade-their-gear) - for the PC Viking with the weakest gear who'd take some up, the best of the first kind they want, in the order above

They make only what a PC Viking would take up, never a second piece of a kind while one that Viking would take up waits in a chest, and only while a chest that keeps it has room. Weapons, shields and trinkets go to the barracks, and armor to the Weaver Shop. They never make a black metal axe as gear, since the Smithy keeps those as [tools](#stock-tools).

### Upgrade Their Gear

A piece of theirs below its top quality, lowest quality first, whose station is upgraded far enough for the next quality, with everything that quality takes in the chests besides what the village's goal needs - unless the upgrade is the goal - they take to the station and raise one quality, at full durability. One Viking at a time.

In a [city](CITIES.md), 1 for every 25 Vikings upgrades at a time, so 3 in a city of 61. They leave alone what other Vikings are already crafting or upgrading with. They also keep 20 iron, 20 black metal, 20 needles, 10 bronze and 5 linen thread in the chests for tools and arrows, unless the upgrade is the goal.

The Watch upgrade in their free time, never on watch, and start none in the last 2.5 hours before a watch.

### Work Toward the Goal

The village picks a goal every minute - first, what a destroyed piece of the village takes to build back besides its plain wood, when the chests, the Vikings and its hidden store of boss drops hold too little of it and the village can get it: the fire and training dummy first, then the lowest pieces, passing over one whose materials are all at hand, which is simply [rebuilt](#rebuild-the-village), and one whose materials the village can't get. A piece whose next step is a quest, like the training dummy's ectoplasm, waits while another needs something the village gathers, crafts or smelts at home, so a windmill's iron nails are crafted rather than waiting on the quest. Only what the chests and the Vikings hold counts as at hand, as it does for rebuilding, never what lies on the ground, so nails lying where no one can get to them are crafted again rather than waited on - and what a piece at hand takes is set aside for it, so with two windmills lost and the nails for one, the village works toward the second's. It stays in the chests until the piece is built back: arrows, upgrades, linings and better gear only use what's beyond it, and so does the next goal. A piece the Vikings have all [given up on](LOGIC.md#repairing-and-rebuilding) is passed over while they leave it alone, with nothing set aside for it. Then, from the Mountains on, a new butcher knife when it has none left in its chests, on its Vikings or lying in the village and can get one, ahead of any gear. A [city](PLAINS_CITIES.md#farmer) then makes one more of a farm tool while it has fewer than its Farmhouses keep between them - 4 scythes, 5 cultivators and a butcher knife each, its chests and its Vikings counted, a broken one included since it's repaired at the forge - the scythe first, then the cultivator, then the butcher knife, passing over one it can't get. The Smith crafts it and takes it out to the Farmhouse short of it, the only chest with room for it, going out to the farm for it though they otherwise stay inside the walls. A [harbor](MISTLANDS_CITIES.md#grappling-hooks) then makes a grappling hook when it has fewer than 16, those out on quests counted, and everything one takes is at hand. It goes out for what a hook is short of only when it has no other goal; otherwise the next piece of gear for its weakest PC Viking, since NPC Vikings never craft or upgrade gear for themselves: an upgrade of what they wear, lowest quality first, else the least valuable thing they'd take up of each kind, else with Zombie Apocalypse a silver lining for a weapon - and only once no PC Viking has any of these the village can get, the preferred trinket of its weakest PC Viking without one (see [Trinkets and Adrenaline](LOGIC.md#trinkets-and-adrenaline)). A butcher knife takes 4 tin and 2 wood at the forge, so a village with no tin smelts its tin ore, or goes on a quest to mine tin, and once it has the tin, a Viking crafts the knife and puts it in a chest. The Vikings never build or upgrade stations themselves, so a goal that needs a station the village doesn't have is passed over. The steps toward it that are quests go out as [quests](QUESTS.md), and what can be gathered is gathered by the jobs that do. What the goal needs stays in the chests for it - [arrows](#craft-arrows), [upgrades](#upgrade-their-gear) and [linings](#line-a-weapon-with-silver) other than the goal itself only use what's beyond it. The rest is done here, checked every 15 seconds:

1. **Smelting:** the ore the goal needs is [smelted](#smelt)
2. **Crafting:** what the goal's gear is made from, like bronze, is crafted and put in a chest - going out for what it's short of
3. **Foraging:** flint or stone the goal's gear takes, or the embers drawn to the village's Eternal Pyre for the ember charges that blast gold (see [The Eternal Pyre](LOGIC.md#the-eternal-pyre)), is [foraged](#forage) for, picking only that, when there's some within reach and no other Viking is foraging. With no flint or stone left within 60 meters past the village's edge, the village goes on a quest for it (see [How a Quest Is Picked](QUESTS.md#how-a-quest-is-picked) in QUESTS.md)

The gear itself is then made by [crafting better gear](#craft-better-gear) or [upgrading](#upgrade-their-gear).

Once everything an upgrade or a lining takes is at hand, it's left to the Viking whose gear it is, and the village picks its next goal. The materials are set aside, for one Viking's upgrade when several have the same piece, so the next goal is planned with what's left. In a city, one that would dip into the metal kept for tools and arrows stays the goal, since only the goal may use it.

In a city, the Smith crafts the goal's new pieces for the chests, while upgrades and linings are done by the Vikings whose gear it is. A new piece is passed over while no chest that keeps it has room, or while one of its kind the Viking would take up waits in a chest.

### Smelt

They see to the smelters and kilns as they check on the [goal](#work-toward-the-goal), one Viking at each:

1. **Fuel:** a smelter with ore in it and too little fuel for it is topped up from the chests, ahead of the goal's other steps
2. **Ore:** when smelting is the goal's next step, its ore goes in the nearest smelter or kiln of its kind - usable the way it is for you - with the fuel for all of it, a piece every 0.6 seconds, fuel first - or with Quick Fill installed, all the fuel at once, then all the ore. A kiln's wood keeps 20 back for the village. The bars it drops are picked up as loot

An eitr refinery is only filled or fueled once it has stopped (see [The Eitr Refinery](LOGIC.md#the-eitr-refinery) in LOGIC.md).

In a [city](CITIES.md#smith), only the Smith smelts. They also smelt beyond the goal, in their work time, after stocking the tools: each metal the Smithy's metal chest keeps that's smelted from ore the city's chests hold, while that chest has room for it, then coal at the kiln while the chest of ore and coal has room for it and the Storage Hall's wood chest is at least half full, so the wood goes to the shops first. The bars and coal are picked up and put away like any loot.

### Fuel the Oven

From the Plains on, they look at the ovens every 20 seconds by day, one Viking at each. Once one is down to half its fuel, the emptiest first, they take as much wood from the chests as tops it up and put it in a piece at a time. One they can't get to they leave alone for a while. In a [city](PLAINS_CITIES.md#baker), only the Baker fuels the Bakery's three ovens, also between rounds of baking, and after dark too while [working late](LOGIC.md#the-people).

### Grind and Spin

From the Plains on, every 20 seconds by day, one Viking at each station. In a [city](PLAINS_CITIES.md#farmer), only the Farmers and the Baker grind, and only the Weaver spins:

1. With fewer than 20 flour, or linen thread, in the chests, and more barley, or flax, than the fields hold back for planting (see [Tend the Fields](#tend-the-fields)), leaving out what other Vikings are already taking to a windmill or spinning wheel, they take enough - barley from another Viking when no chest holds it (see [Taking From Another Viking](#taking-from-another-viking)) - to make up the 20, less what the windmills or spinning wheels already have in them, and put it in a piece at a time, the way they [smelt](#smelt). They go to the windmill or spinning wheel with room for the most, the nearest of those alike. A trip fills at least half of it, or else all the chests want - so a nearly full windmill waits rather than being topped up a few at a time. What it makes is picked up as loot. A [city](PLAINS_CITIES.md#baker) grinds barley until the Bakery's barley flour chest is full rather than up to 20, so the Baker has enough to bake with. Its Weaver spins flax until the Weaver Shop's two linen thread chests are full, 2,400 thread, so the Merchant has some to [sell](#trade-with-the-trader). A city's windmill gets its barley from its own farm's Farmhouse, which keeps its farm's share of what the fields hold back. Only when no farm has enough of its own for a trip does it come from the city's other chests, or a Viking carrying some
2. A Deep North city's windmills grind oats instead (see [Oats](CITYFOOD.md#oats) in CITYFOOD.md)
3. In any other city, the Baker goes to the windmills right after cooking, ahead of making a meal, when the chests hold less flour than a bread dough takes, and otherwise in this job's turn, as the Farmers do:
   - The Baker makes a round of one farm's windmills. At each they put in barley, empty it with its switch, the way a player does, and pick up its flour. Then they go on to the farm's nearest windmill left that holds flour or has room for the barley they still carry
   - While the Bakery's flour chest holds less than a day's baking or a stack, they go to the farm whose windmills hold the most flour, once that's enough for a bread dough. Otherwise they go to the windmill where they can put in the most barley and take out the most flour, once that's at least half a windmill
   - They take along as much of the farm's barley as its windmills have room for, up to half of what they can carry and never less than half a windmill's
   - The round ends when they've been to every windmill worth going to, can carry no more flour or the Bakery wants no more, or their work day is over. They carry the flour to the Bakery's flour chest, and any barley left back to a chest

### Bring In the Flour

A [city's](CITIES.md#maintenance-worker) Maintenance Worker brings the windmills' flour in for the Baker, so it reaches the Bakery whatever the Baker is busy with. Every 20 seconds by day, in their work time, once the repairs, the fire and the lights are seen to, they look at the windmills. They go to the farm whose windmills hold the most flour, counting what's ground and the stacks dropped at their outputs, once one of them holds at least half a windmill. While the Bakery's flour chest holds less than a day's baking or a stack, enough for a bread dough between them is worth the trip. They make a round of the farm's windmills the way the Baker does, taking barley along for them (see [Grind and Spin](#grind-and-spin)), and put the flour in the Bakery's flour chest. Like their repairs, they leave a windmill alone while an enemy is within 20 meters of it, and one another Viking is at. The Baker and the Maintenance Worker never make a round of the same farm at once.

The dough the food preparation table makes is baked in the oven by whoever cooks, the way meat is cooked on the cooking stations (see [Cook](#cook) and [Cook a Meal](#cook-a-meal)).

### Stock Tools

Every 20 seconds, while no other Viking is arming themselves and once the whole village has been loaded around you for 15 seconds, so its chests are all there, they count the village's axes and pickaxes - in the chests and on every Viking - and craft for a chest:

1. With fewer than 3 axes, the best axe the village can make, never a battleaxe - or a stone axe, going out for its stone
2. From the Black Forest on, with no axe that cuts fine wood, the best that does
3. From the Black Forest on, with fewer than 4 pickaxes, the best pickaxe the village can make
4. With fields and no cultivator, in the chests or on a Viking, a cultivator, going out for what it's short of. With more than one field and only one cultivator, a second, so two Vikings can plant at once - only once the village has the axes and pickaxes above, and only from what the chests hold past what the goal needs. A city's Farmhouses keep their own instead (see [Work Toward the Goal](#work-toward-the-goal))
5. In a [city](CITIES.md#smith), with fewer than 2 hammers or 2 hoes in the chests, or 2 black metal axes in the Smithy's, a hammer first, then a hoe, then an axe, for the Smithy's chest of tools. Those a Viking is bringing back to a chest or has on a quest count, but not the hammer each Viking keeps to work with. The Smith makes them only from what the chests hold past what the goal needs, and only with no [arrows](#craft-arrows) wanted at the barracks

While the village has no axe at all, they make one ahead of the work that burns wood - rebuilding, stacking the fire, arrows and the rest - so the wood for it isn't spent first.

### Line a Weapon With Silver

With Zombie Apocalypse, a weapon of their own that it can line with silver, the one they wield first, is lined at its forge once the chests hold the silver and ectoplasm it takes, besides what the village's [goal](#work-toward-the-goal) needs unless the lining is the goal - without going out for them, and keeping its quality and durability. Linings count along with [upgrades](#upgrade-their-gear) toward how many Vikings do them at once, and a city's Watch line at the same hours as they upgrade.

### Silver Arrows

With Zombie Apocalypse, checked every 15 seconds, an archer whose bow would hurt the dead more with silver arrows, down to fewer than 20, takes up to 50 from a chest - or crafts them, when the chests hold all but the wood, until they have 50. Silver arrows don't count toward their 100.

### Tend the Fields

Every 15 seconds, in a village with fields (see [Fields](LOGIC.md#fields) in LOGIC.md), they look at what grows in them, one Viking for every 4 in the village or part of 4:

1. **Setting out:** they take a scythe when they'll harvest a crop a scythe harvests, and a cultivator when they'll plant. They also take an even share of what the spots to plant take past what the harvest will give, less what they already carry. A Viking planting alone takes enough for every spot
2. **Harvesting:** the nearest crop ready to pick, or berries on a vine, that they have room to carry and the chests have room for past what others are already bringing and what will come back unplanted, picked the way you pick it - a bonus by their Farming skill, scaled by the world's resource rate, raising Farming. They go in through the field's gate, the way they get into a pen, and jump the fence only when they can't use it
   - **Replanting:** right after a harvest, they plant the spots of the crops they picked, before harvesting on - not a vine's, which goes on growing, nor one in an Ashlands city whose dome is down (see [In an Ashlands City](CITYFOOD.md#in-an-ashlands-city) in CITYFOOD.md). With no cultivator they can get, they go on harvesting and leave the spots for a Viking who has one
   - **With a scythe:** when a chest they may use holds a scythe, like a city's Farmhouse chest, they swing it at a crop a scythe harvests the way you do, from within its reach. Each swing harvests every crop around where it lands that's ready and theirs to harvest - out to the scythe's harvest radius, wider with their Farming skill, the way yours does - each picked as above, and clears away any plant in the fields that isn't healthy, so its spot can be planted again - in a city only in the quarter of each field that's ready that day (see below). A plant with no room to grow is left, since it grows once the crop crowding it is picked. A swing that harvests anything wears the scythe down as yours wears, and it's repaired at the forge before it wears out, as the cultivator is. A crop the swing misses is picked by hand, and with no scythe they can get or use, they pick everything by hand
3. **Planting:** once nothing's left to harvest, the nearest spot with nothing growing, when the village has a cultivator and they have what the spot is planted with - its crop's seeds, or the crop itself for a spot that grows seeds, like a carrot for carrot seeds. They plant with what they took for planting first, then with what they harvested, and only then go back to a chest for more, taking their share of what the spots left take, at least 20 while the spots take that many. They keep going back until every spot is planted or the chests run out. They swing the cultivator at each spot the way you plant: a swing tills a spot whose ground has lost its tilling, and the next plants it, using up what it's planted with, raising Farming and wearing the cultivator down as yours wears. Before a swing would wear it below a tenth of its durability, they take it to the nearest of the village's forges that can repair it, a farm's first in a city (see [Repair Their Gear](#repair-their-gear)), and repair it, the way you do, so it never breaks. A broken one is repaired before they plant on, and they stop when there's no forge that can repair it or they can't get there. While every cultivator they could plant with is broken and the village has no forge to repair one, they leave the spots unplanted and only harvest. A spot with something growing on ground that isn't tilled, which won't grow until it is, is tilled again with a swing, taking nothing
4. **Short of what to plant with:** with spots to plant and nothing in the chests to plant them with, they go out for it instead, foraging the wild plants that give it, like the carrot seeds growing in the Black Forest - never a crop growing on tilled ground

A city's Weaver tends only the flax - harvesting it, then planting its spots with the Farmhouse's flax and a cultivator from its chest - and leaves the rest to the Farmers (see [Weaver](PLAINS_CITIES.md#weaver) in PLAINS_CITIES.md).

Everyone else in a city's fields leaves the flax for last: they turn to a farm's flax only once its other crops have nothing left for them to harvest or plant, and then finish it before looking at the other crops again.

They stop once the planting is done, when their pack is too full to take what a spot is planted with, or at dusk. A worn cultivator or scythe is repaired first, unless night falls, at the same forge as while they work. Then they put away what they harvested, the cultivator, the scythe and what's left of what they plant with.

A [city's](PLAINS_CITIES.md#farmer) Farmers and Farm Guards tend the fields in their work time ahead of putting away loot and their other chores, since the crops are on a clock. Only a Farmer waiting at the gate for an enemy near their farm to go comes first (see [Wait at the Gate](#wait-at-the-gate)).

Each of a city's Farmers and Farm Guards has a home farm, the farms taken in turn, so each farm has 2 Farmers and a Farm Guard. While a Farm Guard is away buying their own pockets, an Adventurer works their farm and hours (see [The People](LOGIC.md#the-people) in LOGIC.md). A Farmer's home farm is the one outside the gate they wait at in the morning. They harvest and plant there first, sharing what its spots take with the others who work it, from its Farmhouse chests. They go over to the other farm only once their own has nothing left to harvest or plant. Wherever they plant, they take what they plant with from that farm's Farmhouse first, and from another chest only when none there holds it.

A city with a [farm in the Meadows](LOGIC.md#the-meadows-farm) sends its first Farmer and first Farm Guard there in their work time, once the city's own fields have nothing left for them (see [Work the Meadows Farm](#work-the-meadows-farm)).

A [city's](PLAINS_CITIES.md#farmer) Farmers keep a cultivator and a scythe in their pack through their work time, and its Farm Guards a cultivator, rather than putting them away after each job. A worn or broken one stays with them to be repaired, rather than swapped for another from the chest. They put them away when their work time ends. The Weaver takes a scythe and a cultivator from the Farmhouse for each round in the flax and puts them back before going on with their other work. A Viking carrying a cultivator or scythe on its way to a chest works with that one rather than fetching another. Each Farmhouse sets a scythe and a cultivator aside for the Weaver, and the chests' scythes and cultivators are set aside for the Farmers and Farm Guards who keep them and have none, one each. Anyone else, like a Viking who took up Farmer for the day, takes only what's beyond those - the extra scythe and cultivator each Farmhouse keeps for helpers. Without a cultivator they only harvest, and without a scythe they harvest by hand.

A Viking setting out for a cultivator or scythe in a chest claims it, so the others count it gone and don't walk to a chest whose last one is already spoken for. Without a free one, they go without, as above. When the chest holding the cultivator or scythe is one you have open, they take one from another chest holding one, or else walk up to it and wait until it's free - up to 20 seconds, as with loot. In a city they never craft one in its place, since the Smith makes them (see [Work Toward the Goal](#work-toward-the-goal)).

What the fields are planted with is held back in the chests: no Viking eats, or cooks a meal with, the last of a crop the fields' spots are planted with - as many as those spots take, like the carrots of a carrot bed's seed plants. A city holds back what every spot of its fields takes too, whatever is growing on it, so it never runs out of what it plants with - its meals, windmills and trades use only what's above that.

A [city's](PLAINS_CITIES.md#farmer) fields run on a 4-day rotation (see [Farms](LOGIC.md#farms) in LOGIC.md): its Farmers and Farm Guards only work the quarter of each field that's ready today, harvesting it and planting it again, and leave the other three growing. Only the Farmers harvest, since it takes the Farming skill - both plant - until a Farm Guard works late beside them (see below). A Viking who took up Farmer for the day (see [Free Time](CITIES.md#free-time) in CITIES.md) plants and slaughters like a Farm Guard until the Farmers' work time is half over, at 11:30, so the Farmers get the morning's harvest, and harvests as well from then on - unless they're helping on the Harvest Festival's morning, when they harvest from the start. While the city is low on food, the Farmers also harvest barley that's ready in the quarters on either side of today's.

A spot outside today's quarter with nothing growing - one left empty while no one was near, or barley harvested beside today's quarter - is planted again right away, after today's quarter. The city looks at its other quarters once a minute. Apart from that barley, what's ripe outside today's quarter waits for its own day.

On the [Harvest Festival](EVENTS.md#harvest-festival)'s day, the Farmers and an Adventurer for each of them work today's quarter of the onion and barley fields only, leaving the flax, from the start of their work time until noon. The first Adventurer by their order helps the first Farmer, the next the second, and so on, leaving out any setting out on a quest, and take up Farmer for the day (see [Free Time](CITIES.md#free-time) in CITIES.md), so they harvest as well as plant. They take on no other chore, look every 30 seconds at whether the onions and barley have work left, and have the rest of the day off once they don't - or at noon, when a job in the fields stops where it is and puts away what it harvested.

A city's Farmer or Farm Guard whose work time ends at 17:00 with today's quarter of the onions or barley still to harvest or plant works late, leaving the flax. A Farm Guard also works late while a Farmer of their farm does, joining them from free time, the tavern or bed, and stops once none does. Working late, they skip free time, the tavern and sleep, carrying on through dusk and night, and take on nothing but the fields, then the farm's pelts and trophies, looking every 30 seconds at whether the plots are done. At each look they also eat as they would at night: the food they carry of their own where they stand, and when they're hurt or their foods won't last until dawn, they stop to [eat](#eat) or [keep their foods up](#keep-their-foods-up) from a chest, then go back out. Once the plots are done - or at 5:00, when they wake for the next day - they go back to their schedule. They keep to today's quarter, leaving empty spots in the others for the next day. At night they wave to be let out and back in (see [Gates](LOGIC.md#gates) in LOGIC.md), and a gate guard goes out with the Farmers (see [Keep the City's Watch](#keep-the-citys-watch)). A Farm Guard working late guards the Farmers of their farm. They harvest with the spare scythe and plant within 15 meters of those Farmers, and keep by them when there's nothing to do that near. They go after any enemy within 30 meters of them ahead of the fields. After dark, while those Farmers are all inside the walls, they wait for them rather than work the fields alone.

### Work the Meadows Farm

A city's first Farmer and first Farm Guard bring home the crops of its [farm in the Meadows](LOGIC.md#the-meadows-farm), in their work time:

1. **Setting out:** before 15:00, when the farm has something for them to harvest or plant. The Farm Guard also goes while the Farmer is there. They put away any loot they carry first, and don't set out during a raid
2. **Taking along:** a cultivator when neither they nor the farm's chest has one, and a scythe for the Farmer. When the chest has fewer than 20 of a crop's seeds, they bring enough to make 50. They also bring what the city has of any spare portal materials the chest lacks
3. **Through the portal:** they walk to the city's portal to the farm and come out of the one there
4. **At the farm:** they [tend the fields](#tend-the-fields) out of the farm's chest and do no other work. Only the Farmer harvests, and the Farm Guard helps with the replanting. With nothing left to plant, the Farm Guard stays within 6 meters of the Farmer
5. **In danger:** the Farm Guard fights, and the Farmer runs to the portal's open ground. Neither calls the city for help, and a raid on the city doesn't bring them home
6. **Going home:** once nothing is left to do or their pack is full, and at 16:00 at the latest, ahead of the tavern. They leave their tools and up to 50 of each crop's seeds in the farm's chest and carry the rest home
7. **Back in the city:** they repair worn tools at the forge, which the farm doesn't have, then put away the harvest. They wait 2 minutes before another trip

With a player at the farm and none near the city, those at the farm still work and go home on time. They put the harvest away once the city runs again, and no one sets out until then.

When the farm's portal is destroyed, a Viking there with a working hammer builds it back from the spares in the farm's chest, ahead of any other work, and its sign too if that's gone. They pick up what the old one dropped and put it in the chest as the new spares. The others farm on, or wait for the portal when it's time to go home.

With either portal gone, no one sets out. Anyone at the farm who can't build its portal back, or finds the city's gone, turns up in the middle of the city, once it runs.

### Feed the Hens

Every 20 seconds, one Viking at a time looks for the village's hungry hens. With one hungry and something it eats in the chests or carried by another Viking - barley, dandelions, beech or birch seeds, or carrot, onion or turnip seeds - beyond what the fields hold back for planting (see [Tend the Fields](#tend-the-fields)), they take one for each hungry hen (see [Taking From Another Viking](#taking-from-another-viking)), then walk up to each, jumping into its pen, and put one down at its feet, where the hen eats it. What they put down is the hens', and no Viking picks it up as loot. A fed hen lays eggs, which the Vikings pick up as loot and put away. They stop at dusk, or once every hen is fed or they have nothing left to feed them.

### Build a Beehive

Only in a Meadows, Black Forest or Plains village, where bees live. With fewer than 6 beehives in the village, a queen bee carried or in a chest, the wood for one, and no thunderstorm, one Viking at a time builds one: they take the queen, get 10 wood, and build it in the open, on flat ground in the village's core that its bees take to, off the paths, out of houses and pens and at least 5 meters from any other hive. The village repairs and rebuilds it like its other pieces.

## Rolled Jobs

With no work, a Viking picks one of these at random, by weight among those they can do:

| Job | Weight | When |
| --- | --- | --- |
| Talk | 25, 65 for a city's Jarl, or 10 for a [Dvergr](LOGIC.md#pc-dvergr) | Another Viking of the village within 30 meters is strolling or standing about |
| [Talk with the Dvergr envoy](#dvergr-envoys) | 30, or 400 to greet them | One of a Dvergr envoy within 30 meters is standing or strolling about - or anywhere in the village to greet them, while the Viking is in it - and no wandering trader is left to greet |
| Pet animals | 10 | The village has livestock, it isn't raining, and fewer are petting than one for every 6 Vikings |
| Stock the chests with wood | 15 | A chest has room for wood, they've found wood in the last minute, and fewer are stocking than one for every 4 Vikings |
| Forage | 15, or 60 while the chests hold fewer than three foods for each Viking | A beehive has honey, or there's something to forage, and fewer are foraging than one for every 4 Vikings |
| Get rested again | 15 | Not rested, before 0.6 of the day, no rain at all, and the village has a gathering fire |
| Hunt | 15, or 60 while the chests hold fewer than three foods for each Viking and prey they hunt that drops food is near | Not below three quarters of their health, prey to hunt, and fewer hunting than one for every 5 Vikings |
| [Slaughter](#slaughter) | 60 | The chests hold fewer than three foods for each Viking, no wild prey about that drops food for the village's hunters, livestock that does, not below three quarters of their health, fewer hunting than one for every 5 Vikings, and no other Viking slaughtering |
| Train | 15 | A PC Viking of the village, not a visitor, with a melee weapon or a bow that isn't too worn to [train](#train) with, one of the village's training dummies standing with no other Viking training on it, not below three quarters of their health, and they haven't trained in the last 10 minutes |
| Keep a lookout | 10 | The village's farm has a lookout tower standing, with its stepladders, it isn't raining, no other Viking is up it, and they haven't kept a lookout in the last 10 minutes |
| Stroll | 40 | It isn't raining |
| Stand about | 25 | Always |

So with nothing else to do, a Viking talks, strolls or stands about - 25, 40 and 25 in 90, or 65, 40 and 25 in 130 for a city's [Jarl](CITIES.md#jarl). Counting the time each takes, the Jarl starts about twice as many talks as another Viking with as much free time. In their work time, the Jarl [delivers food](#deliver-food-and-mead) in place of some of these while places are short of it.

A Viking from a harder biome than the village's, by the gear they came with, is safer out of the village than the rest, so stocking the chests with wood, foraging and hunting each weigh 3 times as much for them - 45, or 180 short of food. The Swamp's own rain, which hardly lets up, doesn't stop them strolling, petting or talking outside, but it does keep them from getting rested again.

### Talk

They pick a Viking at random within 30 meters who's strolling or standing about, who stops to talk, and both walk to within 1.8 meters for 10-30 seconds - counting from when they set out. They take turns of 3-6 seconds, each with a line, gesturing at three in ten of them, about a newcomer, a quest one of them came back from or is out, or anything else - the time of day, the weather, a fight in the last 5 minutes, being hurt, their beards, the village and its dead, what's in the chests, the village their portal leads to. See [DIALOG.md](DIALOG.md).

Each village has one joker, picked at random from its Vikings by the client running the village - never one named Elsa or Anna. Half the talks the joker starts, when they aren't about a newcomer, a quest, a fight in the night or the village sharing a name with one of them, are one of their bad puns (see [Puns](DIALOG.md#puns) in DIALOG.md). The joker stays the joker through world loads, renames and trips away, and the village picks another once they die or join another village.

In the rain, they look for one standing under a roof first, or else take the other inside their own house to talk, clear of its doors, with 30 seconds to get there. With no house, they don't talk in the rain.

#### A Couple's Chat

A city's married or engaged couple have a couple's chat whenever the two of them talk (see [Marriage](CITIES.md#marriage) in CITIES.md, and [Couples](DIALOG.md#couples) in DIALOG.md for what they say) - the married couple warmly, the engaged couple about the wedding to come. Out of the rain, half the time a city Viking picks someone to talk to, they pick their spouse, or the one they're to wed, when they're among those free to talk. Besides that, when this client runs both of them, they have a chat once a day on each of these, for 10-30 seconds:

- **The morning:** once both are up, with their [wake-up](#wake-up) done and standing about at home
- **The tavern:** gathered at the same tavern in the evening (see [Free Time](CITIES.md#free-time) in CITIES.md), one getting up 1 time in 10 at each 5-second look for work while the other is there
- **Before bed:** as either goes to bed, with the other within 30 meters, awake, not fighting, and standing about, strolling, gathered or heading to bed - a last chat of 8-12 seconds, then a [kiss](#kiss-their-spouse) when they're still within 3 meters, before they go to sleep. With the other farther or busy, they kiss only when they're within 3 meters

### Pet Animals

One of the village's livestock - the animals of its farm's pens, so a village you started has none - picked at random inside the village, or an animal a traveling Viking brought, in it or within 25 meters past its edge (see [EVENTS.md](EVENTS.md#their-animals)). In a city, only an animal where their profession goes is picked, so the Vikings who stay inside the walls leave the farms' pens alone. At night, a Viking inside the walls only pets an animal inside them. They walk to it, jumping into its pen, reach out, and stand facing it for 2.5 seconds as the hearts show.

### Stock the Chests With Wood

They gather up to 20 wood from the ground - branches and wood within 60 meters past the village's edge, never from another chest - as much as the chest has room for, and put it away there. Finding none, they leave it for a minute.

In a Meadows village stranded with no axe - in the chests or on a Viking - and less wood in its chests than a stone axe takes (5), one Viking at a time does this ahead of Day 21 rather than when it's rolled, until the chests hold enough for [Stock Tools](#stock-tools) to make one. With no wood lying about, or in a village of any harder biome, the village goes foraging for wood instead, among the branches of its own biome when they lie there and otherwise of an easier biome, which brings home at least what a stone axe takes (see [How a Quest Is Picked](QUESTS.md#how-a-quest-is-picked) in QUESTS.md).

No one does this in a city, as no branches lie in the Plains. Its [Woodcutters](CITIES.md#woodcutter) chop trees for its wood.

### Forage

They pick, the nearest first, within 60 meters past the village's edge and with no danger within 50 meters of it, or within 60 for forage outside the village:

- Honey from a beehive of the village's, first every time
- Food that grows back, like berries and mushrooms, the village's forage patch included (see [Forage Patch](LOGIC.md#forage-patch)) - not crops you planted
- What the cauldron's meals take that grows back, like thistle and dandelions, when the village has a cauldron
- Flint
- Stone, only when they're after it for a hoe or axe

They only pick what they can carry and the chests have room for, jumping into pens for it, picking the way you do - a bonus by their skill, scaled by the world's resource rate, raising their farming skill, with no bonus or skill from flint and stone. They get anything else a plant gives too, like poteitr's seeds. They stop after 10, honey included, or at dusk, and put it away. With Yagluth's power, they use it as they start.

One turned back by an enemy on a trip out of the village for forage, wood or loot leaves all three alone out that way until no danger is within 60 meters of where they turned back. They still gather in the village and on its other sides - or only in the village, when they hadn't left it yet as they turned back. What an enemy they fought dropped they still [pick up](#pick-up-kill-loot).

They also forage, or hunt, for what crafting is short of - see [Craft Arrows](#craft-arrows), [Craft a Second Weapon](#craft-a-second-weapon) and [Make Paths](#make-paths).

A [city's](PLAINS_CITIES.md#forager) Foragers leave the wild plants on its ground, and the honey to the Brewer (see [Brew](#brew)). They take the honey only while the Brewer is dead or standing in for another profession. They go on quests for the city's plants (see [Foraging](QUESTS.md#foraging) in QUESTS.md).

A village's Vikings, and a city's Foragers with no Brewer to do it, forage as work, rather than when it's rolled, as soon as one of its beehives is ripe, holding 3 of the 4 honey it holds, since a full hive makes no more honey until it's taken. They take the ripe hive's honey first. They do it after [getting food](#get-food) and ahead of the chores of a profession they took up for the day.

### Hunt

An archer, or anyone in a village with no archer, hunts - and short of food, they hunt prey that drops it as day work too (see [Get Food](#get-food)). What counts as prey for them is their biome's and every earlier biome's, standing on ground no harder than their own biome's:

| Biome | Prey | Only for archers |
| --- | --- | --- |
| Meadows | Boar, necks, and greylings only for their resin | Deer |
| Black Forest | Greylings, and greydwarfs only for their resin | |
| Swamp | Draugr | Leeches |
| Mountains | Wolves | Drake hatchlings |
| Plains | Lox | Deathsquitos |
| Mistlands | Hares, seekers | |
| Ashlands | Asksvin | Voltures |
| Deep North | Moose, seals | |

Zombie prey counts too, young ones never, and archers also hunt birds. They take the nearest within 60 meters past the village's edge with no dangerous enemy within 50 meters of it - so a dangerous one like a greydwarf, a lox or a wolf only with no other dangerous monster near it, its own kind included - or for an archer, a landed bird nearer than it and within 50 meters of them. After resin, they take the greyling or greydwarf they expect the most from ahead of a nearer one: each drops 1, doubled by each star.

1. They run there, and within 60 meters crouch and stalk it, swinging around to come at its back when that's 30-90° around
2. Fighting hand to hand, they take it on from 8 meters
3. An archer stops as far off as their arrows fly true - 15-50 meters - and shoots every 2.5 seconds, aiming ahead of it and over it for the drop, until it comes within 10 meters or after 8 arrows, then closes in
4. A bird they shoot at from 20 meters, every 2.5 seconds, for up to 6 arrows, and pick up its feathers. With no clear shot at it, they close in until they have one. Still without one 10 meters from it, or when it flies off and lands more than 50 meters from them, they leave it alone for a minute
5. Once it's dead, they pick up what it dropped within 8 meters, for 20 seconds and as long as they keep finding more, fighting it if it rises. They claim everything it dropped as they gather it, so the village's other Vikings leave it to them, and they leave alone what another Viking was already on the way to pick up

Prey out in deep water is only for archers. Prey that gets more than 80 meters past the village's edge, or onto harder ground, they leave for a minute, and look for more - and so they do prey out in deep water when they have no bow, or once they're swimming after it themselves. They fight any greyling on the way, run from any other enemy within 50 meters but harmless prey, and run home below half their health. They give up after 3 minutes - but not while picking up the kill's drops - and at dusk. With Eikthyr's power, they use it as they leave the village.

#### Hunting Parties

From the Plains on, prey that isn't only for archers - the earlier biomes' too - is hunted by a party, archers or not, alone only the prey that is. A Viking with 2 or more fellows within 30 meters strolling or standing about, above three quarters of their health, leads up to 4. In a [city](PLAINS_CITIES.md#hunter), only the fellows whose profession takes them wherever their work goes - the Hunters, Foragers and Woodcutters - go with them, since the party follows its leader out past the walls (see [The People](LOGIC.md#the-people) in LOGIC.md):

1. They gather within 6 meters of the leader, for up to 30 seconds
2. The leader stalks the prey to 20 meters, the rest following within 5
3. They all attack at once. The one the prey goes after keeps just out of its reach while the rest fight it
4. Only the leader picks up the drops, the others going back to their day

One who can't get to the leader drops out. The party breaks up below 3 before the fight, or when the prey gets away, and with the leader gone, another leads. They don't leave prey on harder ground while it's after one of them. When it goes out in deep water during the fight, those with a bow fight on from the shore.

### Slaughter

Short of food, with no wild prey about that drops any - counting the prey only archers hunt when the village has an archer - they slaughter one of the village's livestock, the nearest, the way they hunt it, and cook its meat. Only one Viking of the village slaughters at a time, however many hunt. It's part of [getting food](#get-food), ahead of the village's upkeep, and among the rolled jobs for a Viking with no work. Its pen brings another back once its spawner's wait is up (see [LOGIC.md](LOGIC.md#livestock)), so a farm with pens always has some meat.

In a [city](PLAINS_CITIES.md#farmer), only the Farmers and Farm Guards slaughter, and by its need for lox meat rather than how much food it has: while all its chests together hold less lox meat than fills the Cookhouse's chest of it, they slaughter its lox in their work time, ahead of the rest of their chores. The Hunters never slaughter, and never hunt wild prey past the city's ground - they go on [hunt quests](QUESTS.md#how-a-quest-is-picked) for lox and deer meat instead.

A Viking's every blow on their own village's livestock is a critical hit, doing double damage, whatever they strike it with. They walk up to the animal until their swing reaches its body, and swing from where they are when something has held them off for 3 seconds. When they've swung at the animal for 10 seconds without hurting it - one standing up on its pen's wall, say, which every swing meets first - they leave the animal alone for a while. An animal in a pen they slaughter from inside it, never across its fence - one standing up on top of the pen's wall counts as in the pen too, so they go in through its gate rather than walking up to it from outside. From the gateway they can already strike an animal within reach of their swing with nothing between them, taking the nearest of the same kind when the one they came for is out of reach, unless they have a bow and no butcher knife. One with only a bow to slaughter it with who is too near the animal to shoot it steps back to a spot in the pen with a clear shot (see [Weapons](LOGIC.md#weapons) in LOGIC.md). With no such spot for 10 seconds, they leave the animal alone for a while too.

A village from the Mountains on keeps a butcher knife in its chests, which only hurts tame animals. A PC or NPC Viking about to slaughter takes it out of the nearest chest holding it, or picks it back up when they're already carrying it to a chest, and strikes the animal with it, then puts it back in a chest - an NPC Viking kept up inside by danger still puts it back before standing inside their house. With the knife below three quarters of its durability and a forge that can repair it, they keep it until they've [repaired it](#repair-their-gear) instead. A PC Viking holds off slaughtering while the knife is busy - another Viking has it, or the chest holding it is in use or one they're leaving alone after failing to reach it - for up to 90 seconds, starting the wait over once they've gone a minute without finding it busy, and goes on to other work meanwhile. Once that wait is up, or with the knife lost, they slaughter with their own weapon. An NPC Viking doesn't wait, slaughtering with their own knife when they can't take the village's. A village that loses its butcher knife makes a new one as its [goal](#work-toward-the-goal).

With Zombie Apocalypse, a slaughtered animal stays dead only when the killing blow comes from a butcher knife or a silver weapon. A Viking without a butcher knife slaughters with a weapon of theirs lined with silver, and doesn't go for the village's knife. In a village that keeps a knife, one with neither holds off slaughtering for as long as the knife is busy, NPC Vikings too. One who goes to a chest for the knife and comes away without it leaves the slaughter for later. One whose knife breaks mid-slaughter leaves the animal alone.

### Get Rested Again

Not rested, before 0.6 of the day, with no rain at all - the Swamp's own included - and a gathering fire in the village, they sit in its warmth the way they [rest by the fire](#rest-by-the-fire), a free seat first, until they're rested. Rain catching them out in the open, or dusk - in a city, the end of their free time, which goes on into the dark - ends it, and with nowhere warm to sit, or not resting after a minute sitting, they give up for a minute.

### Train

In a village with a training circle, or a city (see [Training](LOGIC.md#training) in LOGIC.md), a PC Viking with a melee weapon or a bow trains on its dummy, T.W.I.G., for 3 minutes - hand to hand, or with their bow, taking turns between them when they have both, and always with their bow when it's all they have. A crossbow doesn't count, since it shoots bolts rather than arrows.

One Viking trains on each T.W.I.G. at a time. A city's barracks has 4, two in each of its training rooms, so up to 4 train at once. Each takes the nearest free one with no one training beside it, or else the nearest free one, and keeps it until they're done.

- **Hand to hand**, they walk to 1.5 meters in front of the dummy and spar with it, their melee weapon drawn, beside their shield. They swing at it whenever their last swing is done, 0.4-1.5 seconds apart. Knocked more than 2.5 meters from it, they walk back in front of it, stepping straight in for the last 2.5 meters - and when they can't step all the way back within 3 seconds, they spar from where they got to, walking back again only once they're knocked another meter farther
- **With their bow**, they first get 72 wooden arrows, enough to shoot the whole 3 minutes. In a city they take them from the chests, the barracks' first, which the Smith [keeps stocked](#craft-arrows), and shoot as many as they got - with none to be had, they train hand to hand and it's still their bow's turn next time, or with only a bow, they don't train. In a village they take those in the chests, the nearest chest first, then craft the rest at the workbench in batches of 20 for 8 wood, the way they [craft arrows](#craft-arrows), getting the wood from the chests or the ground. They only craft a batch that leaves the chests and what they carry at least 40 wood. When they can't craft all 72, they train with the arrows they have. With none to be had, they train hand to hand instead, or with only a bow, they don't train. Then they stand 8 meters from the dummy, or as far as they have a clear shot when a wall or anything else solid is in the way, and shoot only wooden arrows at it, readied in place of any better ones, every 2.5 seconds, aiming over it for the arrow's drop, until the time's up or the wooden arrows run out. In a city, they hold their fire while a Viking or player is within a meter of the line to the dummy. Knocked more than 3 meters from their spot, they walk back to it. With no clear spot at least 4 meters from the dummy, they train hand to hand instead and it's still their bow's turn next time - or with only a bow, they take another dummy, or don't train for 10 minutes when none has a clear spot. Once they stop, they ready their best arrows again, and put the wooden ones left over in a chest for the next archer to train with - unless wooden arrows are the best they have, when they keep them

They train with one weapon all session, the best that's fit for it. One below three quarters of its durability is [repaired](#repair-their-gear) first when a station can repair it. They stop before a swing or shot would take it below a tenth, so it never breaks on the dummy. With no station to repair it, they train with it down to that tenth, and then not again until it's repaired.

Each hit raises that weapon's skill the way yours rises - Bows for an arrow - and the dummy swings or throws back with its feeble blows, which they raise their shield against the way they do an enemy's, each block raising their Blocking. They also roll out of the way of its blows to train their Dodge (see [Dodging](LOGIC.md#dodging) in LOGIC.md) - a third of them with a shield, and every one they have the stamina for without one or with their bow. They time their rolls by their skill, never roll into anyone training beside them, and walk back to their spot after. Its blows don't count as a fight - nobody comes to help, and they keep training - and it stops swinging at them the moment they stop. Their swings and arrows, and its blows back, never harm the pieces around it, like the floor it stands on. Now and then they say something as they train, but not while a skill they train is about to reach a new level or just after one did, so their bragging about it isn't crowded (see [DIALOG.md](DIALOG.md)). They stop at dusk, below three quarters of their health, or when the dummy is destroyed, and don't train again for 10 minutes. A city is lit through the night, so its PC Vikings train whenever they have free time, after dark too, and never stop for dusk (see [Free Time](CITIES.md#free-time) in CITIES.md). They stop at their bedtime instead, and the Watch when their watch starts, even while they're still getting arrows to train with. If they hadn't started shooting by then, they train hand to hand next time.

### Keep a Lookout

A farm can have the game's lookout tower among its rooms, a wooden floor up on poles reached by two stepladders - while its floor and a stepladder still stand, one Viking at a time climbs it, giving up if they aren't up within 45 seconds. Up there they stand for 40-75 seconds, looking out away from the village's middle and turning every 4-8 seconds, and say what they see: their first line a few seconds after reaching the top, then more now and then - an enemy out past the village within 60 meters, a wild animal, the light going late in the day, or just the view (see [DIALOG.md](DIALOG.md)). Talking to them gets an answer about keeping watch. A village you started has no tower, since its farm has no rooms.

### Stroll

They walk to an open spot in the village's core - outside its houses and pens, out of the water and away from the fire. In a [city](CITIES.md) at night, a Viking inside the walls only strolls inside them. By day, a Viking who'd stand about inside a house strolls out instead, out of the way of its chests and door.

### Stand About

For 4-12 seconds, looking a new way every 3-6 seconds. In the rain, inside their house, at least 2 meters from its doors and clear of the fire.

## NPC Vikings

One in every five of a village's Vikings is an NPC Viking, a peaceful villager who goes about the same life as the PC Vikings - eating, sleeping, gathering at the fire, mourning and talking - but never fights, keeps watch or guard, hunts, cuts trees, uses a forsaken power or takes up a weapon other than their knife, or a shield, and, other than a [city](CITIES.md#smith)'s Smith, leaves every job that arms the village to the PC Vikings. They have no need of an axe, since trees are only felled on [quests](QUESTS.md), by PC Vikings, and stocking the chests with wood only takes what lies on the ground. The [jobs table](#every-job) says which they do.

### Leaving Chores to NPC Vikings

The village's chores - picking up loot, trading with a wandering trader, cooking and cauldron meals, making paths, building bridges, repairing, clearing snow, rebuilding and stacking the fire and the village, fueling and adding lights, taking down sitting logs, the cart, more chests, fueling and filling smelters and crafting for the village's goal, grinding, spinning and fueling the oven, stocking tools, tending the fields, feeding the hens, building beehives, stocking the chests with wood, foraging and slaughtering livestock - are done by NPC Vikings first. An NPC Viking is free for one by day while they're at home in the village and not wounded, standing about, strolling, petting an animal, keeping a lookout or talking, noted on them every 5 seconds, so it holds on any client. A PC Viking who finds a chore while one of the village's NPC Vikings is free leaves it - letting go of what they claimed - and does the next thing they would. Free NPC Vikings look for work every 5 seconds, so they take it on.

A PC Viking leaves a chore for up to 15 seconds from when they first found it waiting, then takes it on themselves, so a chore no NPC Viking can get to still gets done. A chore that went unseen for 10 seconds starts its wait over. Loot a PC Viking already carries they put away themselves. A [Provider](#provide-food) leaves none of the food chores - cooking, meals at the cauldron, tending the fields, feeding the hens, foraging and slaughtering - to an NPC Viking.

An NPC Viking never hunts wild prey, but slaughters the village's livestock - with the village's butcher knife from the Mountains on, when a chest holds it, and with their own knife otherwise (see [Slaughter](#slaughter)).

### Shelter

An NPC Viking with an enemy after them or near - one that's a threat the way it is for a PC Viking (see [Fight](#fight)) - or hurt a moment ago drops what they're doing, cries out and runs to a spot on the floor of their house, or the nearest standing house of their village - or, with the enemy within 20 meters of that house, the standing house nearest them that's 20 meters or more from it - or with none standing, the village's rally point, where the others gather to fight - shouting for help every 6 seconds while an enemy that fights back is within 15 meters. Out of the village, they run home to it. They stay inside, facing the enemy, until 12 seconds after the danger has passed and no threat is left in the village or within 10 meters of it - in a city, inside its walls. The village's livestock, and an animal they're slaughtering, are no danger.

In a city (see [Combat](PLAINS_CITIES.md#combat) in PLAINS_CITIES.md), an NPC Viking inside the walls or up on them carries on with their work while an enemy is outside the walls, by day or night, in a raid or not. They only run and hide from one inside the walls or flying over the ground there, or when they were hurt in the last 5 seconds, like by an arrow from outside. One outside the walls runs in from any enemy that's a threat, as above - at night, outside a raid, through the gates first (see [Picking Fights](LOGIC.md#picking-fights) in LOGIC.md).

They're caught when they've been hit while trying to get away for 3 seconds without getting 1 meter farther from the enemy, or when they can't get away with the enemy within 4 meters. Caught, they cry out and fight back with their knife - or their fists, without one - until 3 seconds after they were last hit, then run again.

They never come to help in a fight, join one or stand ready by a corpse about to rise. The night watch's alarm, or a city's call to get up, gets them up from their bed or seat or off what they're doing, and they stay up, standing inside their house clear of its doors, until 20 seconds after the raid is over and no hostile creature within 10 meters of the village is a threat the way it is for a PC Viking (see [Fight](#fight)) - in a city, until none but harmless prey is inside its walls - then they go back to what they'd do, at night to bed. Staying up, they aren't free to talk or take on a chore. One carrying the village's butcher knife back from a slaughter puts it in a chest first.

### Shelter From a Raid

A raid wakes an NPC Viking asleep in bed or resting, the way the night watch's alarm does. Noticing it, by day or night, they cry out that they're going inside, once each, and until the raid is over they only take done food off a cooking station, eat while wounded, or stand inside their house, clear of its doors - and stay up inside for 20 seconds after it's over and no threat is within 10 meters of the village, or in a city none is inside its walls.

In a city (see [Raids](PLAINS_CITIES.md#raids) in PLAINS_CITIES.md), an NPC Viking stays alert but carries on with their work inside the walls instead, and wherever they are, working or hiding, eats the food they carry as their foods run low (see [Defend the City](#defend-the-city)). Every city Viking's work keeps them inside the walls through a raid, so one out on the farms runs in, to 5 meters inside the nearest gate. Against a raid that sends fliers, like deathsquitos or gjalls, they run to the barracks and hide there, and once inside shut any of its outer doors standing open, every 2 seconds, while no one is in the doorway. Once an enemy is inside the walls without fliers, or with no barracks built, they hide in the nearest house instead, whoever's it is. Wherever they hide, half of them go upstairs, 2.5-7 meters above its ground floor, when it has an upper floor under its roof, and the rest stay on its ground floor - picking again every 20-40 seconds, so they go back to their work once neither holds.

## Travelers

A traveling Viking visiting the village (see [EVENTS.md](EVENTS.md#traveling-viking)) is a PC Viking who does none of its work - no chores, quests, watch, teaching, picking up loot or mourning. Whatever their job, they fight, run home and get out of trouble like any PC Viking (see [Whatever Their Job](#whatever-their-job)), and they eat from their own pack rather than the chests, checking every 10 seconds whether they're wounded or a food needs keeping up, the way a Viking on the road does. Otherwise they pick:

1. **Keep guard**, through a raid (see [Keep Guard](#keep-guard))
2. **Gather at the fire** from dusk, sitting the whole night - on a free seat when there's one, at once once night falls, and through any storm - until it's day (see [Gather at the Fire](#gather-at-the-fire))
3. **Trade their food**, once it's 1-2 game hours after the village wakes on the morning after they came: they walk to the nearest village chest with food in it - or else one with room - open it, take 3-4 of the food it holds most of and leave 3-4 of their own, foods they didn't just take first. With no chest, or none reached within a game hour, they go without trading
4. **Leave**, once they've traded: they say goodbye, walk to a spot 8-16 meters outside the farm's fence and then away from you, and are gone once no player is within 40 meters. One with a lox, asksvin or moose walks out to it instead, gets on and rides off away from the village, and one with a valkyrie walks out to her, waits for her to land if she's in the air, gets on and is flown off, gone once no player is within 80 meters. They walk when they can't get to their animal
5. By day, otherwise, one of these at random - **talking** with one of them, four times as likely as for the village's Vikings, since they have no work to do - one strolling or standing about, or one sitting by the fire within 30 meters, half the time when there are both, out of the rain. They walk up to one sitting by the fire and talk with them where they sit, who turns to face them unless they're on a seat, and the talk ends if they get up; **sitting by the fire** a while, about as likely as talking is for the village's Vikings, sitting down at once in its warmth, on a free seat when there's one, for 1-2.5 minutes or until dusk; and as likely as for the village's Vikings, **petting** one of its livestock or their own animal, **resting by the fire** until they're rested, **strolling** and **standing about** - all but standing about left out in the rain. Talking is 100 to sitting by the fire's 60, petting's 10, resting's 15, strolling's 40 and standing about's 25, so their own animal, always there to pet, doesn't take up their day. One who finds no way to a place by the fire doesn't try sitting or resting there again for a minute

A [portal traveler](EVENTS.md#portal-traveler) does the same, but trades their food and leaves between dusk and nightfall on the day they came, getting up from the fire to do it, and walks back to the portal to go home.

The first time a traveler and one of the village's Vikings talk, whoever starts it steps in and shakes the other's hand as the talk starts, unless the Viking sits by the fire through it (see [Shake Hands](#shake-hands)).

A traveler who came on a lox, asksvin or moose arrives riding it, sitting in its saddle while it carries them in, and gets off once it's inside the village - or to fight, with an enemy that fights back within 15 meters. One who came with a valkyrie arrives on her back as she flies them in from farther out, and gets off once she's landed with them just outside the village's edge - or, with an enemy that fights back within 15 meters, once she's landed where she is, to fight. While they ride, they do nothing else.

Whatever their job, with nothing to fight they take up whatever their animal is fighting, however far off. They leave it to their animal when it's farther past the village's edge than they'd follow an enemy, or at night outside the walls of a city they're inside.

### Dvergr Travelers

A [Dvergr traveler](EVENTS.md#dvergr-travelers) does what a Viking traveler does, but for these:

- They rest by the fire by day only while they're below 75% health
- In a city they sit in a tavern chair until 6:00, since the taverns have no beds for a Dvergr

## Wandering Traders

A wandering trader and their 1-4 guards (see [EVENTS.md](EVENTS.md#wandering-trader)) are travelers too - an NPC Viking and PC Vikings who do none of the village's work - with a day of their own, the first of these that fits:

1. **Shelter or keep by the trader**, through a raid - the trader standing inside the standing house of the village's core nearest them, clear of its doors, and the guards keeping within 2.5 meters of them, fighting off what comes
2. **Mourn**, once one of them has died - walking to where they fell and grieving there for 15-25 seconds, with a word of farewell. They grieve from where they stand when that's in water too deep to wade, when they can't get there or after 2 minutes of walking, and leave without grieving when they're swimming
3. **Leave**, once it's the afternoon or one of them has died: the trader and the one pulling the cart say goodbye. The first guard still alive pulls it, or the trader with none left. They hook up the cart and pull it 25 meters past the village's edge before heading on away from the village's middle, 10 meters a step, out of your sight - turning 45 or 90 degrees aside where the ground ahead can't be walked, and walking away from you only where none of it can - and the trader keeps within 3 meters of them, each other guard up to 1.5 meters farther back than the one before. They're gone once no player is within 40 meters, and the cart with them. When all have died, the cart stays where it is
4. **Arrive**, until they've come to the village's middle: the first guard pulls the cart in to 3 meters inside the village's edge and sets it down, the others keeping by them the same way, then all walk to the trader's spot 5 meters from the gathering fire and introduce themselves
5. By day, otherwise - the trader stands at their spot, walking back to it when they've left it, and talks with any of the village's Vikings who come up to them. Each guard picks one of these at random, by weight: **talking**, 100, as a traveler does, **going back to the trader** to stand by them for 30-60 seconds, 50, **strolling**, 40, **standing about**, 25, and **petting** the village's animals, 10

The village's Vikings come up to greet them, one at a time, once they've reached the middle - each while they're in the village, so one out foraging greets them once they're back - talking with whichever of them is standing or strolling about - far more likely than any other talk, once for each Viking - and shaking their hand as the talk starts (see [Shake Hands](#shake-hands)).

A [Dvergr trader or guard](EVENTS.md#dvergr-traders) has the same day. In a city they sit the night out in a tavern chair, until 6:00.

## Dvergr Envoys

A Dvergr envoy (see [EVENTS.md](EVENTS.md#dvergr-envoy)) - two Dvergr rogues, a Dvergr mage and two Dvergr Vikings, or in the Ashlands three Dvergr rogues and two Dvergr Vikings - does none of the village's work, and fights with the game's own AI. With nothing to fight, each has a day of their own, the first of these that fits:

1. **Leave**, once another of the envoy has died, or it's the afternoon and no raid is on: the first of the Dvergr Vikings, or else the mage, or else a rogue, first hands the village its gift, walking up to one of the village's Vikings within 30 meters - one standing or strolling about if there is one, or else any up and about in the village and not resting or sitting - and talking with them, the gift going to the nearest of the village's Vikings after a minute with no one to hand it to, or into a chest when none is up and about. The rest of the envoy go on with their day until it's given, or for 2 minutes at most. Then they say goodbye, walk 25 meters past the village's edge on the side they came in from, and head off out of your sight, gone once no player is within 40 meters. When one of them has died, the rest leave at once without the gift
2. **Arrive**, until they've come to their spot 6 meters from the gathering fire, spread out around it
3. **Keep to their spot** by the fire through a raid
4. By day, otherwise, one of these at random, by weight: **talking** with one of the village's Vikings within 30 meters who's strolling or standing about, 100 for a Dvergr Viking and 30 for the Dvergr, walking up to them and taking turns of 3-5 seconds with a line each (see [Dvergr Envoys](DIALOG.md#dvergr-envoys)); **going back to their spot** to stand there for 20-40 seconds, 20; **strolling**, 40; **standing about** for 4-12 seconds, 25; and **petting** one of the village's animals no other of the envoy is petting, 10, a Dvergr Viking reaching out as the village's Vikings do

The village's Vikings come up to greet them once each has reached their spot - from anywhere in the village, so one out foraging greets them once they're back - far more likely than any other talk, with one of the envoy for each Viking, stepping in and shaking their hand before they talk (see [Shake Hands](#shake-hands)) - and to talk with them after that, a little more likely than with each other (see [Rolled Jobs](#rolled-jobs)). The one who starts a talk walks up to the other, who stops and turns to face them. PC and NPC Dvergr leave the envoy to the Vikings, but in a [harbor](MISTLANDS_CITIES.md#what-they-say) they greet and talk with its rogues and mages too.
