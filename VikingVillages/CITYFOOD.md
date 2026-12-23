# How a City Feeds Itself

This is how the code makes a city feed itself today. It was first read from the code at the Plains-22 test run's build, and is updated as entries are fixed. It's not the plan in [CITIES.md](CITIES.md). Each step names the code that runs it, under `VikingVillages\`. [Where the Rules Break Their Spirit](#where-the-rules-break-their-spirit) at the end lists each place the code works against what its rule is for, with what it did in Plains-22.

Positions are written `(x z y)`. A chest is named `Building:index`, the way `Cities\CityChests.cs` lists them.

## The Chain at a Glance

1. Farmers and Farm Guards grow onions, barley and flax on the two farms outside the gates. The harvest goes to the Farmhouse chests
2. Farmers put barley in the farms' 10 windmills. The Baker empties them, and the flour goes to the Bakery's flour chest
3. Lox come from the farms' pens, slaughtered by Farmers and Farm Guards, and from hunt quests. The meat goes to the Cookhouse's lox meat chest
4. Cloudberries come from forage quests and go to the Bakery, for the lox meat pies and the NPC Vikings
5. The Chef fetches onions from the Farmhouse, cooks lox meat and makes onion soup
6. The Baker makes bread and lox meat pies
7. The Chef and Baker deliver meals to the barracks, taverns and houses
8. Vikings eat from the chests at home, or from any chest when home has nothing
9. A Wandering Trader or Dvergr envoy gives the city their food when food is low, and the Merchant trades for meals at a Plains village

| Diet | Foods |
| --- | --- |
| PC Vikings | Onion Soup, Cooked Lox Meat, Lox Meat Pie - and the Dvergr foods ahead of these while there are any |
| NPC Vikings | Onion Soup, Bread, Cloudberries |

A PC viking eats cloudberries only to fill a free place when none of its own food can (`FindFoodChest`, `Life\VillageLifeFood.cs:731-747`). The food level leaves the cloudberries out, since the Bakery's chest of them would hold far more days than the meal chests (`CityFood.NPCMeals`).

A viking eats a food again once 60% of it has worn off (`Vikings\VikingFood.cs:63`).

## The Chests

Only one chest keeps each item by name. Something with a named home goes nowhere else (`CityChests.KeptBy`, `Cities\CityChests.cs:482-504`).

| Chest | Keeps |
| --- | --- |
| Farmhouse:0-1 (each farm) | Onion |
| Farmhouse:2-3 | Onion Seeds |
| Farmhouse:4-5 | Barley |
| Farmhouse:6-7 | Flax |
| Farmhouse:8 | Tools: 4 scythes, 5 cultivators, a butcher knife |
| Farmhouse:9 | Lox meat, pelts and trophies passing through |
| Cookhouse:0 | Onion |
| Cookhouse:1 | Onion Soup |
| Cookhouse:2 | Lox Meat |
| Cookhouse:3 | Cooked Lox Meat |
| Bakery:0 | Cloudberries |
| Bakery:1 | Barley Flour - the only chest that takes flour |
| Bakery:2 | Lox Meat Pie |
| Bakery:3 | Bread |
| Bakery:4 | Wood, bread dough and unbaked pies |

No Bakery chest keeps lox meat.

## How the City Judges "Enough"

Several different counts decide what gets done. None of them agree on what's counted.

The food level, lox meat needed and forage room are read from the city's ledger (see [CITYPLANNER.md](CITYPLANNER.md#the-ledger)). The game that owns the city's anchor counts the ledger every 5 seconds, and every game reads that count.

| Check | What it counts | Against | Decides |
| --- | --- | --- | --- |
| The food level (`CityFood.Of`, counted by `CityFood.CountFood`) | Every meal in every loaded city chest, plus meals carried by loaded vikings. All diets pooled | Meals a day for the loaded vikings only. Low under 3 days, very low under 2 and until back to 3 | The Merchant's food buying, NPCs leaving onion soup to PCs, Adventurers farming |
| A Harvest Festival's food (`CityFestival.HasFood`) | Each food of the two diets on its own, in the city's chests, carried and lying in it, from the ledger | 2 days of that food for all 68 Vikings (`CityFood.CountDiets`) | Whether the city can prepare for a Harvest Festival |
| A cook's source chest room (`SourceRoom`, `Life\VillageLifeCity.cs:498-523`) | Room in that one chest | Anything above 0 | Whether the Chef or Baker makes a food. Their only "enough" |
| The planting hold-back (`FieldHeld`, the city's from `CountReserve`, `Life\Jobs\VillageLifeFarmJob.cs:298, 471, 523`) | What every spot of the fields takes to plant, whatever is growing on it | Onions or barley in usable chests (`Stored`) | Whether the Chef makes onion soup, and whether barley goes to the windmills |
| Lox meat needed (`CityFood.LoxMeatNeeded`, counted by `CityFood.LoxMeatShort`) | Raw lox meat in loaded chests | All of Cookhouse:2's room, about 1,200 | Slaughter |
| Hunt need (`CityNeeds.Hunt`) | Raw lox meat in loaded chests, plus what quests out bring home | All of Cookhouse:2's room, about 1,200 | Hunt quests |
| Forage room (`CityNeeds.Forage`) | Chests, carried and lying in the city, less what the delivery chests hold, plus what quests out bring home | The room of the chests keeping it, leaving out the delivery chests (`CityNeeds.KeptLimit`) | Forage quests |
| Barley to buy (`FoodTrade.BarleyToBuy`, from `VillageQuests.BarleyChoice`) | Barley in chests, carried and lying in the city, plus what quests out bring home | The planting hold-back's barley, short by at least 50, up to what the coins pay for at 2 each and, as they set out, what the two going can carry | Buy barley quests (see [Buying Barley](QUESTS.md#buying-barley) in QUESTS.md) |
| Meals to trade for (`CityWorkOrders.MealsToBuy`, from `VillageQuests.MealsChoice`) | The food level's meals, plus those quests out bring home | 3 days of meals while food is low, short by at least 10, up to what the coins and spare treasure pay for and, as they set out, what the Merchant can carry | Trade for food quests (see [Trading at a Village](#trading-at-a-village)) |

"Usable chests" (`UsableChests`, `Life\VillageLifeStorage.cs:20-35`) are the village's loaded chests, without:
- a chest a player has open, or that a viking run by another game has open
- a chest this viking couldn't reach in the last 60s

Vikings run by the same game share a chest (`OpenByOther`, `Life\VillageLifeStorage.cs:150`). In single player, that's every viking.

Carried items and items on the ground are never in them.

## The Farms

### The Rotation

- Each field is split into 4 quarters by row. One quarter is ready each day (`Cities\CityFields.cs:22, 90, 350`)
- The Farmers harvest the ready quarter and plant it again
- A loaded spot outside today's quarter with nothing growing is planted after today's quarter (`PlantsAnyQuarter`, `Life\Jobs\VillageLifeFarmJob.cs:544`, looked at every 60s). Only working late keeps to today's quarter
- Ripe crops outside today's quarter wait for their own day (`CityFields.WorkedToday`, `CityFields.cs:169`). A crop takes 2.78 days to grow, so a spot planted more than about a day after its quarter's day isn't ripe on the next one and waits another 4 days
- While food is low, ripe barley in the quarters beside today's is harvested too (`CityFields.cs:169-182`)
- 1 spot in 4 of an onion field is a seed spot, planted with an onion. The rest are planted with onion seeds (`Farming\Crops.cs:333`)

### Who Farms

| Who | Harvest | Plant | Slaughter | Windmills | Hours |
| --- | --- | --- | --- | --- | --- |
| Farmer (NPC) | Yes, first | Yes | Yes | Fills them | 6:00-17:00, and late until done |
| Farm Guard (PC) | Only working late | Yes | Yes | No | 7:00-17:00, waking up to 30 minutes late, and late while their farm's Farmers are |
| Weaver | Flax only | Flax only | No | No | Its own |
| Took up Farmer for the day | From 11:30 | Yes | Yes | Fills them | Its own work time |

At most a quarter of the city's vikings farm at once, 16 of 64 (`AllowedDoing`, `Life\VillageLife.cs:144`).

A Farmer's chores come in this order (`FindOwnWork`, `Life\VillageLifeJobChoice.cs:729-1210`):
1. Wait at the gate when an enemy is near its farm
2. Tend the fields
3. Put away what it carries
4. Slaughter
5. Fill a windmill
6. Feed the livestock

Farm Guards keep the same order, without the gate wait (`FarmsFirst`, `:571`). In their work time, both leave loot lying about to others, so their packs keep room for planting stock. They still pick up what a lox they slaughtered drops. Only the Baker fuels the oven (`FindOvenFuelWork`, `Life\Jobs\VillageLifeMillJob.cs:394`). Farm Guards in their work time go after an enemy keeping a Farmer at the gate, as Adventurers do (`UpdateClearWay`, `Life\VillageLifeCityClearWay.cs:35`).

### A Farm Job

From `Life\Jobs\VillageLifeFarmJob.cs:817-2122`:
1. The viking takes a scythe if it will harvest, and a cultivator if anything needs planting. It never crafts one in a city
2. Each Farmer and Farm Guard has a home farm, the farms taken in turn by their place in their profession, so each farm has 2 Farmers and a Farm Guard (`HomeFarm`, `Life\VillageLifeHomeFarm.cs`). A Farmer's is the farm outside the gate they wait at in the morning
3. It takes seeds for every empty spot on its home farm, less what its own harvest will give (`PlanReady`, `:1055`). With nothing left to do at home, it takes them for both farms. The Farmers on one farm still each take for the whole farm, with nothing dividing the spots between them
4. It replants each spot it harvests first, then harvests the nearest ripe crop on its home farm, then plants the nearest empty spot there. Only then does it go to the other farm (`PickNext`, `:1275`)
5. A scythe swing harvests every ripe crop around it. A crop is only harvested while some single usable chest has room for all the viking carries of it plus the pick (`:792-797`)
6. Planting takes from carried seeds, then the carried harvest, then a chest on the farm it's planting, its Farmhouse's, and only then the nearest chest anywhere. A chest trip takes enough for every empty spot on that farm, up to what the viking can carry (`Fetch`, `FetchMore`, `:2037-2120`). Tools come from the home farm's Farmhouse first too
7. At the end, the Farmers and Farm Guards keep their tools through the workday. Leftover seeds and the harvest are carried until a later Loot job puts them away

### Tools

- The two farms have 8 scythes and 10 cultivators between them (`Cities\CityTools.cs:18-19`). Each Farmhouse keeps a scythe for each of its 2 Farmers, one for the Weaver and one anyone may use, and a cultivator for each of its 2 Farmers, its Farm Guard, the Weaver and helpers
- 4 Farmers and 2 Farm Guards keep 4 scythes and 6 cultivators all day (`CityTools.Keeps`). The Weaver takes a scythe and a cultivator for each round in the flax and puts them back after
- Everyone else, like one who takes up Farmer, leaves the chests' scythes and cultivators set aside: one for each Farmer, or for cultivators each Farm Guard, holding none, and one per Farmhouse for the Weaver less what it holds (`CityTools.HeldBackFor`, `Reserved`, `LeftToKeepers`). That leaves them the extra scythe and cultivator of each Farmhouse, 2 of each
- A worn or broken tool is repaired at the nearest forge that can repair it, a free one first, which for the fields is the Farmhouse's (`ToolRepair`, `Life\VillageLifeToolRepair.cs`, and `FindRepairStation`, `Life\Jobs\VillageLifeGearJob.cs:263`). A cultivator or scythe goes to the forge before a swing would take it under a tenth of its durability (`RepairsFirst`, `RepairsBeforeSwing`), and a worn one at the end of the job
- A viking who finds every forge that repairs the tool held by another viking waits by the nearest for up to 20 seconds (`RepairStationStep`). Mid-job, they then work on and try again 30 seconds later. At the end of the job they put the tool away worn. Plains-25 put 22 cultivators and 9 scythes away worn, every one because the forge was held, most at 17:05 as every farmer finished at once
- A Farmer or Farm Guard keeps a worn or broken tool of their own to repair, rather than taking another from the chest (`KeepOrPutAway`). A viking taking a tool from a chest takes the one with the most durability left (`TakeTool`)
- The Smith's goal makes a new tool only when the city has fewer than the Farmhouses keep. A broken tool still counts

### Slaughter

A Farmer or Farm Guard slaughters a lox when all of these hold (`FindCitySlaughterWork`, `Life\VillageLifeJobChoice.cs:586-594`):
- the Farmer or Farm Guard isn't wounded themselves. A wounded viking rests by the fire first. The lox's own health doesn't matter
- no one else is slaughtering
- the hunting share isn't used up (1 in 5 vikings)
- lox meat is needed: the loaded chests hold less raw lox meat than Cookhouse:2's room, about 1,200
- it can get the butcher knife

### Working Late

Farmers and Farm Guards work late (`CityLateWork.WorksLate`, `Cities\CityLateWork.cs:95`). They do so when today's quarter still has work at 17:00, until it's done or 5:00 (`LateActivity`, `Life\VillageLifeCityLate.cs:54-106`). A Farm Guard works late while a Farmer of its home farm does, or with none left, while the plots have work (`CityLateWork.GuardStartsLate` and `GuardKeepsLate`). Working late, it harvests with the spare scythe and plants within 15m of those Farmers outside the walls (`GuardedPoints`), keeps by them with an `EscortJob` when there's nothing that near, and goes after any enemy within 30m of them ahead of the fields (`GuardedFarmersThreats`), not running in while one is outside. A gate guard goes out with each Farmer at night, but not with a Farm Guard.

The Chef and Baker work late while the city's food is low or very low and the city has a Make order open for them, so their chests have room (`CityLateWork.KitchenWorkLeft`, see [CITYPLANNER.md](CITYPLANNER.md#work-orders)). They need to have cooked, made a meal or fueled the oven in the last 90s. Working late, they only cook, make meals and fuel the ovens (`LateChore`), through dusk and night. The Baker leaves the windmills for the day. They stop once the food is back to enough, their chests are full, or after 90s with none of that work.

Farmers, the Chef and the Baker run everywhere while working late and in their last hour of work (`CityLateWork.Hurries`, `:122-129`).

## Windmills and Flour

### Filling

Farmers and the Baker fill windmills, every 20s by day (`FindMillWork`, `Life\Jobs\VillageLifeMillJob.cs:65-137`):
- spare barley = barley in usable chests, less what the fields hold back, less what other vikings filling windmills have still to fetch, and what they carry toward them when a hand-over would count it (`OthersMillPending`, `MillPending`)
- wanted = room in Bakery:1, or 20 less the flour in the chests when Bakery:1 isn't usable
- load = the smallest of: wanted less the barley already queued in all windmills, spare barley, and the windmill's room
- A trip goes only when the load is at least half a windmill or covers all that's wanted (`MillLoadWorth`, `:336`)

### Emptying

- The game's windmill drops each full stack of 50 flour at its output by itself (`Smelter.QueueProcessed`)
- Below 50, the flour stays inside until someone uses its empty switch
- The Baker and the Maintenance Worker empty windmills. They use the switch and pick up flour within 4m of the output (`EmptyOut` and `PickUpMade`, `Life\VillageLifeSmelt.cs:428-500`)
- The Baker goes to a windmill only when the load plus the flour inside reaches half a windmill (`MillTripWorth`), or for any flour inside while Bakery:1 is short (`MillLeast`)
- Bakery:1 is short while it holds less than a day's baking or less than a stack (`MillLeast`, `DayBakingFlour`). A day's baking is the flour for a day of the bread and lox pies the city's vikings eat
- The Maintenance Worker goes to the windmill with the most flour inside and lying at its output, once that's half a windmill, or any while Bakery:1 is short, up to Bakery:1's room (`FindFlourWork`). While it's short, they go on to the next windmill holding flour as soon as they're done, each windmill once a round. Their test-log total of round sizes is "Windmill rounds by the Maintenance Worker, by trips". It's their chore after the fires, lights and repairs, ahead of sorting the chests. They skip a windmill with an enemy within 20m. Their test-log total is "Windmills emptied by the Maintenance Worker"

### When the Baker Goes

There are two ways the Baker reaches the windmills:
1. **The flour run** (`Life\VillageLifeJobChoice.cs:865`) comes right after cooking, but only when the usable chests hold under 10 flour, enough for one bread dough (`BakerShortOfFlour`, `MillJob.cs:223-244`)
2. **The mill chore** (`VillageLifeJobChoice.cs:1161`) comes near the bottom of its chore list, reached only when there's no cooking or meal to make. It fills and empties the windmills until Bakery:1 is full, so this is the only way the Baker builds up flour

### Flour on the Ground

- The Maintenance Worker picks up the stacks at a windmill's output when they empty it
- Otherwise the stacks the windmills drop are left to the Loot job
- All 10 windmills are out on the farms. NPC looters only loot inside the walls, but for the Farmers, Baker and Maintenance Worker, who loot on the farms too (`LootRange`, `Life\VillageLifeCity.cs:421`)
- The PC Farm Guards, Hunters, Woodcutters and the PC Forager loot it, and the Maintenance Worker
- The Farmers and the Baker leave loot lying in their work time, so they only pick it up in their free time (see [Who Farms](#who-farms))
- Flour goes only into Bakery:1

## The Chef

The Chef wakes at 5:00 and works 6:00-17:00 (`Cities\CitySchedule.cs:55`). With nothing to do in work time, the Chef has free time, since cooks can't take up another profession.

Its chores, in order:
1. **Deliver** meals in the last 1.5 hours of work or for a household out of a food, or at once when a source chest has room for less than a stack (`FindDeliveryWork`, `Life\Jobs\VillageLifeDeliverJob.cs`). While a Maintenance Worker or a Viking who took it up for the day is at work, only the source chest sends the Chef out (`DeliveryHelperAtWork`, `CityDeliveries.Due`)
2. **Short fetch** from the farm when Cookhouse:0 or Cookhouse:2 holds less than a stack (`FetchShort`, `:206-209`). Less than a stack only decides when it goes early. Every fetch takes as much as the Cookhouse chest has room for, up to what the viking can carry and the farm can spare (`FindFetchWork`, `:276-315`)
3. **Cook** lox meat on the iron cooking stations (`FindCookWork`, `Life\VillageLifeFood.cs:17-73`):
   - Raw meat comes from the nearest usable chest anywhere in the city, or from a viking carrying it when no chest holds any
   - It takes all but 2 lox meat, the one pie's worth kept for the Baker (`MealHeld`, `Life\Jobs\VillageLifeMealJob.cs:511-611`)
   - Nothing goes on a station that wouldn't be done before work ends
4. **A side meal** while the meat cooks: onion soup from chests within 12m of a cauldron within 12m (`Life\Jobs\VillageLifeCookJob.cs:399-402`)
5. **A meal** from any usable chest when there's no cooking
6. **Regular fetch** from the farm, onions first (`CityDeliveries.Fetches`, `Cities\CityDeliveries.cs:100-112`)

A meal is made when all of these hold (`FindMealWork`, `VillageLifeMealJob.cs:103-241`):
- its Make order is open: its source chest has room past what's on the way (`CityWorkOrders.MakeRoom`)
- the chests and other vikings' packs hold more of each ingredient than the fields hold back (see [Taking From Other Vikings](#taking-from-other-vikings))
- a free station is near
- it hasn't looked in the last 15s

It makes up to 10 at a time, never more than the chests hold past the hold-back (`CityMealBatch`, `:284-301`). It picks the food that feeds most, not the one most needed.

The farm fetch (`FindFetchWork`, `VillageLifeDeliverJob.cs:276-315`) moves onions from the nearest Farmhouse onion chest to Cookhouse:0. It takes as many as Cookhouse:0 has room for, up to what the farm can spare. The farm spares what its onion chests hold past the planting hold-back, less what other vikings carry (`FarmSpare`, `:236-267`). With nothing to spare, the Chef skips the trip.

The Maintenance Worker makes the same fetch whenever the Fetch order is open, after the flour and ahead of sorting the chests (`Life\VillageLifeJobChoice.cs`). One viking at a time holds each Fetch order, so the two never go for the same item at once.

## The Baker

The Baker keeps the Chef's hours.

Its chores, in order:
1. **Deliver**, the same as the Chef
2. **Cook** at the oven: dough or unbaked pies from a usable chest, while the oven is lit
3. **A side meal** while the oven bakes: bread dough or unbaked pies from chests within 12m of the oven. Every Bakery chest is 6-8m from the ovens, so that's Bakery:1's flour and Bakery:5's lox meat
4. **The flour run**, when flour is under 10
5. **A meal** from any usable chest, which can reach the Cookhouse's lox meat about 50m away
6. **The mill chore**, which also fuels the oven when it's at half or less

There is no Baker fetch and no handoff from the Chef. The Baker's lox meat is the 40 the Bakery's misc chest keeps (Bakery:5), which the Maintenance Worker stocks from Cookhouse:2 after the farm fetch, ahead of delivering for the cooks (`FindBakeryStockWork`, `Life\Jobs\VillageLifeSortChestsJob.cs`). The Chef never takes it to cook (`RawIn`, `Life\VillageLifeFood.cs:271`). Past those 40, it's whatever the Chef left in Cookhouse:2.

## Hunters

- A city's Hunters never hunt wild prey inside the city's ground. Their reach there is 0 (`Life\VillageLifeHunt.cs:236, 317`)
- They bring in meat on hunt quests, picked while lox meat is needed (`CityGatherChoice`, `Quests\VillageQuests.cs:1152-1172`)
- One food hunt can be out at a time, with 3-5 Hunters (`Quests\ResourceBook.cs:500-502`)
- A hunt rests a quarter of a day after it comes home before another can go
- Quests are picked from 6:00 to 14:24
- A hunt has no limit on its haul. Plains-22's brought home about 65 lox meat each, 1,037 in all
- Meat goes into Cookhouse:2, or Farmhouse:9 when that's full

## Foragers

- Forage quests bring cloudberries, raspberries and dandelions when the chests keeping them have room for 4 picks or more (`CityNeeds.cs:62-88`)
- A trip takes 2 Foragers, who pick as many plants as the chests have room for, up to 12 each - about 400 cloudberries between them. Between trips for the same plant they rest a quarter of a day
- With 3 Foragers, one trip goes at a time, so the cloudberry trips take turns with the raspberries and dandelions. A second goes at once only when a PC viking took up Forager for the day
- In Plains-27 and Plains-28, a cloudberry trip about every other day took the city from 270 cloudberries to over 1,100 within a week and then held it between 850 and 1,400, with about 160 used a day
- Every viking eating their whole diet would use about 230 a day (95 lox meat pies at 2 each and 40 eaten), more than the 200 or so a trip every other day brings
- A city's Foragers pick nothing wild on its ground (`CityChores.PicksWild`)
- At home they take a beehive's honey first once it holds 3 (`FindRipeHoneyWork`, `Life\Jobs\VillageLifeForageJob.cs`). With no hive ripe, the PC Forager takes up another profession for the day and still goes on the forage quests, unless they took up Hunter or Farmer while food is very low. The NPC Foragers have free time
- The PC Forager goes first for cloudberries, and the NPC Foragers for raspberries and dandelions. PC vikings who took up Forager for the day come next, then whoever is left (`CityQuests.ForageOrder`)

## Buying Food

### The Merchant

When a Wandering Trader is in town, the Merchant buys anything a chest keeps by name that has under 2 stacks, then under a quarter full, up to half full, with the coins past 500 (`CityTradeWants`).

- While food is low, a trader gives the city all their food (`FoodGiftJob`, or `EnvoyLife.RunPartyGift` for a Dvergr trader), and the Merchant buys only what the cooks make food from: onions, lox meat, barley and barley flour (`CityBuying.BuysWhileLow`)
- While food is low, the Merchant's shop buys Bread, Cooked Lox Meat and Onion Soup from players, the cheapest a meal first, as many as bring the city back to 3 days less the meals on the way (`CityWorkOrders.MealsToBuy`), spending the 500 coins kept back for food- While food is enough, the Merchant sells the trader its onion soup, cooked lox meat, lox meat pie, bread, barley and onions past half of what their chests can hold, or past what the fields hold back to plant with when that's more (`FoodSale`, `Cities\CityTraderDeal.cs`)
- A trader sells one whole stack at a time. Plains traders sell Bread at 25 and Cooked Lox Meat at 20, Mountains traders Onion Soup at 18 (`Trade\TraderStock.cs`)

### Trading at a Village

While food is low, the Merchant and an Adventurer go to a Plains village to trade for meals (`Cities\CityFoodTrips.cs`, see [A City's Meals](QUESTS.md#a-citys-meals) in QUESTS.md).

- They go for onion soup, cooked lox meat, lox meat pies and bread, a meal at a time of the one the city has the fewest days of (`Basket`). The count takes in every chest, what's carried and lying about, and what quests out bring home
- A meal costs a coin for every 5 of its health and stamina (`FoodTrade.PriceOf`). They pay with any coins, the 500 kept back included, then with the treasure the city sells (`Payment`)
- The village gives nothing up, as on any trip to trade at a village
- The hunts and forages are picked first. Then the trip for meals or the one for barley, whichever brings home more food for the time it takes (`BarleyFirst`), 5 barley counting as a meal. Neither is picked while the other is out (`VillageQuests.FoodTrips`)
- The meals count as on the way from when the quest is picked, so the shop buys that many fewer from players, and the cooks' Make orders shrink by as many

### The Dvergr Envoy

- The envoy buys the same food as a Wandering Trader, by the same rule: the city's onion soup, cooked lox meat, lox meat pie, bread, barley and onions past half of what their chests can hold, or past what the fields hold back to plant with when that's more, but none of them while food is low or very low (`CityTraderDeal.FoodSale`, called from `CityEnvoyTrade.Excess`)
- The city buys 10 each of three Dvergr foods with any coins, the 500 kept back included

## Taking Up a Profession for the Day

PC Adventurers, Hunters, Woodcutters and the Forager can take up another profession when their own has nothing to do (`Cities\CityDayWork.cs`, `VillageLife.FindDayWork`):
- It's tried once their own work finds nothing, every 60s
- The candidates are Hunter, Forager, Farmer, Woodcutter and Maintenance Worker, in a shuffled order. While food is low, Hunter comes first when the city needs a hunt and Forager when it needs a forage (`CityNeeds.QuestWork`), then the others with work orders open, then the rest (`CityDayWork.OrdersFirst`)
- When food is very low, an Adventurer tries only Hunter and Farmer. Farmer comes first when the city has a smaller share of the onions or barley it wants than of the lox meat (`CityNeeds.FarmFirst`). It wants the Cookhouse's chests of lox meat and onions full, and the barley its fields hold back
- The first that finds any chore at that moment is kept for the day
- An Adventurer takes up Hunter with no chore for it when food is very low and the city needs a hunt (`CityDayWork.TakesUpHunt`), and goes on its hunt quests. Until one sets out, they do a Farmer's chores, then a Maintenance Worker's (`FindWaitingWork`)

A Hunter's own chores never find work in a city, so a Hunter always takes up something. In Plains-22, Hunters took up Farmer 89 times and Maintenance Worker 35 times.

## Deliveries

- The Chef delivers Onion Soup and Cooked Lox Meat. The Baker delivers Bread, Lox Meat Pies and Cloudberries (`Cities\CityDeliveries.cs:34-83`)
- The Baker keeps back 100 cloudberries for the pies, a hold-back in the city's ledger (`KeptBack`)
- The Brewer leaves the Bakery the cloudberries for a day of the pies the city's Vikings eat, and at least those 100, and takes none of those delivered (`BrewerLeaves`, `Life\Jobs\VillageLifeBrewJob.cs`)
- Foraged cloudberries go to Bakery:0 first, since a delivery destination ranks after the delivered food's source chest when a viking puts it away (`TakesAfterSource`, `Life\VillageLifeStorage.cs:552-558`)
- Each goes to the barracks' food chests, the taverns, the Jarl's house and each house's misc chest. A cook skips its own house
- A building gets enough for 3 days for its loaded residents whose diet has that food, less what its chests hold (`Target`, `:164-172`)
- A delivery is looked for only when the cook picks a job or between cooking rounds
- A trip takes every item due, and with it every other item of the same deliverer that has a Deliver order open (`CityDeliveries.GoesAlong`)
- The Maintenance Worker, or a Viking who took it up for the day, delivers for the Chef or Baker, whichever has the larger total of open orders, in their last 1.5 hours of work or for an urgent Deliver order. It's their chore after the farm fetch and the Bakery's lox meat stock, ahead of sorting the chests (`FindDeliveryHelpWork`, `CityWorkOrders.MostBehind`). The claims on the Deliver orders keep them and the cook from carrying the same food or mead at once
- While one of them is at work, the Chef and Baker leave the end of work and urgent orders to them and deliver only when a source chest fills (`DeliveryHelperAtWork`). The test log counts each game hour a cook leaves an item this way (`Delivery hours a cook left to a helper at work`)

## Taking From Other Vikings

When no usable chest holds an ingredient, a cook, a meal maker, a viking filling a windmill or a viking feeding the hens takes it from the nearest viking of the city who carries it (`Life\VillageLifeHandOver.cs`):
- Farmers, Farm Guards and anyone on a farm job give only what they carry beyond what the fields still take (`HandOverSpare`, `KeepsForFields`, `:130-174`). Each keeps the whole city's planting need, so several farmers together keep more than one set
- Anyone else gives all their loot, except while cooking, making a meal or delivering. The Chef, Baker and Brewer never give (`GivesLoot`, `:182-193`)
- A viking another game runs is read from the inventory saved on its ZDO, looked at every 5s (`LookAtCarriers`, `:201`). It's asked by RPC, and its game decides how much to give (`RPC_HandOver`, `RPC_Handed`, `:489-540`)
- A cook making a meal while its food cooks keeps to the chests by its stations, and takes from no one
- What other vikings carry counts with the chests toward the planting hold-back, the meal batch size, the windmill load and the hen feed (`CarriedByOthers`, `:305`)

## Eating

### When a Viking Eats

A viking eats when it picks a job, or at any time in a raid:
- **Waking up:** a carried food of its own, then one from a chest, then it restocks its pack (`WakeUpJob`, `Life\VillageLifeJobChoice.cs:455-477`)
- **Free time and between jobs:** once a food is 60% worn off (`FindEatWork`, `:637-666`)
- **Dusk and night:** topping up to last until dawn (`FindNightEatWork`, `:587-608`)
- **In a raid:** a carried food of its own once one is 60% worn off, even in a fight (`UpdateRaidEating`), and wounded, from a chest too (`RaidJob`)

Outside a raid, nothing checks hunger partway through a job. The periodic look for work during a job (`Life\VillageLife.cs:3041-3150`) only reaches eating for Idle, Stroll, Pet, Lookout and shop jobs.

### Where From

- A viking eats from its home's chests first, then from any usable chest within its profession's range (`FoodChestFor`, `Life\VillageLifeFood.cs:754-789`)
- Those on the PC diet eat the Dvergr foods first whatever the food level, then their weakest food, or their strongest while food is low (`CityFood.KeepUpOrder`). The food they carry and what they pack for a quest that doesn't fight go in the same order, but always the weakest after the Dvergr foods
- An NPC leaves onion soup to the PCs while food is low, and everything when no PC food is left, cloudberries included (`CityLeavesFood`, `:566-578`)
- A wounded viking eats anything that's food, with no diet check, putting stamina food first when it has none yet (`FoodIn`, `:447-510`)

### Restocking

- On waking, a viking takes enough of each diet food from its home for a day, plus 2 healing meads (`Life\Jobs\VillageLifeRestockJob.cs:18-60`)
- It takes nothing when its pack is full

### Providers

The village providers rule (6 foods per viking) doesn't apply to cities (`Life\VillageLifeProvider.cs:30`).

## Where the Rules Break Their Spirit

Each entry gives:
- the rule and what it's for
- what the code does
- what it did in Plains-22

Marked **(guess)** where the code reading doesn't settle the effect.

### Planting Stock

1. **Fixed: the onion hold-back asked the chests for onions the farmers already carry.** What the farmers carry now counts with the chests (`CarriedByOthers`, `VillageLifeMealJob.cs:423`), and a cook short of onions takes them from a farmer's spare (see [Taking From Other Vikings](#taking-from-other-vikings)). The rule: keep enough onions to plant the empty spots. The code counted every empty spot's planting cost but only the onions in usable chests. The farmers set out with seeds for every empty spot and keep their harvest in their packs, so the chests must hold a second full set. Plains-22: "the fields hold back 321 Onion ..., the chests hold 39" with 1,709 onions in the city (`Plains-22.log:58045`). The Chef made no onion soup 110 times. The fields harvested 7,590 onions and planted 1,867

2. **Every farmer takes seeds for the whole city.** Partly fixed: each Farmer and Farm Guard now sizes its take on its home farm's empty spots, takes from that farm's Farmhouse first, and only goes to the other farm once its own has nothing left (`VillageLifeFarmJob.cs:1055, 2089`). The Farmers sharing a farm still each take for all of it. The rule: set out with what the day's work takes. The code sized each worker's take on every empty spot on both farms, and up to 16 work at once. The chests drain into packs, which feeds entry 1, and other farmers find no chest holds what they need. Plains-22: Hildigunn died carrying 425 Onion and 787 Onion Seeds, her pack full. Farm Guard Grima found "329 take Onion" and planted nothing in 807s (`Plains-22.log:65658`). Farmers still don't take from each other, so a farmer finding the chests empty still plants nothing

3. **A chest a player has open disappears from every count.** `UsableChests` drops a chest a player or another game has open (`VillageLifeStorage.cs:20-35`). For as long as they hold it:
   - the Farmhouse onion chest hides its onions from the Chef's hold-back and the farmers
   - Bakery:1 hides the flour from the Baker
   - a source chest's room reads as unlimited

   Plains-22 ran before vikings shared chests, so any viking at a chest hid it this way. Now another viking at a chest no longer does

4. **Fixed: the hold-back covered every quarter while behind.** In Plains-22 a city fell behind once any spot outside today's quarter was empty, and then worked every quarter. Plains-22 fell behind on day 29 and never caught up, so the hold-back grew from 118 to 366 onions. Now every empty spot is planted today, so the hold-back covering them all matches what's left to plant today

5. **Fixed: the city couldn't catch up.** While behind, every quarter's ripe crops were harvested too, which left more spots empty. The barley harvested beside today's quarter while food was low wasn't replanted (`ReplantSpot`), which put the city behind. Now harvests keep to today's quarter, and every harvested spot is replanted at once. Seed spots still need onions from usable chests, which entries 1-3 can keep empty

6. **The barley hold-back stops the grinding.** Spare barley for the windmills is chest barley less the barley hold-back (`VillageLifeMillJob.cs:105`), with the same blind spots as entry 1. It counts every barley spot in the city, whatever is growing on it, so the windmills grind only what's above a full replanting. Plains-25 ran out of barley to replant with when the hold-back counted only the empty spots. Plains-22: on days 33 and 35 the Baker had no work for three quarters of its time, with no flour and the windmills nearly empty (`Plains-22.log:18476`) **(guess at how much this caused)**. Partly fixed: a city short of the hold-back by 50 or more now buys the rest at a Plains village on a Buy barley quest, as far as its coins go (see [How the City Judges "Enough"](#how-the-city-judges-enough))

7. **A spot growing on untilled ground is charged its full planting cost**, though it only needs tilling (`VillageLifeFarmJob.cs:313, 331`). Small in Plains-22

### Flour

8. **The Baker only works the windmills when flour is nearly gone.** Partly fixed: the Maintenance Worker now empties the windmills and brings the flour in once one holds half a windmill, or any while Bakery:1 is short (see [Emptying](#emptying)), so the flour chest fills whatever the Baker is doing. The Baker's own trips also take any flour a windmill holds while Bakery:1 is short. The rule: the Baker grinds barley and carries the flour to the flour chest, until that chest is full. The code goes early only when the chests hold under 10 flour (`VillageLifeMillJob.cs:223-244`). Otherwise the mill chore waits until there's no cooking or meal to make, and baking bread from the flour chest keeps the Baker at the oven most of the day. Plains-22: 96 breads not made for want of flour, while the windmills held up to 216 ground

9. **Fixed: half a windmill or nothing.** A trip went only when the load plus the flour inside reached half a windmill, so a windmill holding under 25 flour with no barley to add waited until the game dropped a stack at 50. Plains-22 day 42: the windmills held 139 ground flour while the Bakery held 5 (`Plains-22.log:53750`). While Bakery:1 is short, any flour inside is now worth a trip, and the Maintenance Worker goes round the windmills holding some (see [Emptying](#emptying))

10. **The flour run can't see a busy flour chest.** While a player has Bakery:1 open, its room reads as unlimited and the run is skipped (`VillageLifeMillJob.cs:223-231`). In Plains-22 a looter at Bakery:1 did the same, which happened whenever looters queued there with flour. Vikings now share the chest, so only a player holding it skips the run

11. **The flour the windmills drop is left to a few vikings.** Partly fixed: the Maintenance Worker counts and picks up the stacks at a windmill's output when they empty it (see [Emptying](#emptying)). The NPC Farmers, Baker and Maintenance Worker now loot on the farms too, though the Farmers and Baker only in their free time (see [Flour on the Ground](#flour-on-the-ground)). The Baker's trip only counts flour inside a windmill, not the stacks on the ground. What Plains-22 saw, when only PC Farm Guards, Hunters, Woodcutters and Foragers looted on the farms: They carry it through other jobs, then queue at the one chest that takes flour. Plains-22: Solvi picked up 50 at 07:54 on day 41, went to eat, and put it away at 09:34. The Baker missed flour twice in between (`Plains-22.log:48632`). Up to 7 looters waited at Bakery:1 at once (`:48632-48637`), and 50 flour lay on the ground from 09:07 to 15:14 on day 42. Looters now share Bakery:1, so there's no queue. One that finds a player holding it puts the flour in another Bakery chest after 20s, and the Maintenance Worker sorts it into Bakery:1 later. The flour still waits for someone to pick it up

12. **Farmers grind without counting the flour already made.** What's wanted is Bakery:1's room less the barley queued (`VillageLifeMillJob.cs:349-360`). Flour inside the windmills, on the ground or carried isn't taken off

### Lox Meat

13. **Fixed: the Baker couldn't reach lox meat.** Bakery:5 now keeps 40 lox meat, enough for two batches of 10 pies, and starts with it. The Maintenance Worker keeps it stocked from Cookhouse:2, and the Chef doesn't cook it (see [The Baker](#the-baker)). It's within 12m of the oven, so the Baker's side meal can make pies. What Plains-22 saw: the rule: the Baker gets lox meat from the Chef and makes pies 10 at a time. No Bakery chest keeps lox meat, the Baker's side meal only uses chests within 12m of the oven, and the Baker has no fetch. Its only way is a meal from any chest, after the oven work ends, which bread keeps going all day. The Chef's cooking takes all but 2 lox meat, one pie's worth (`VillageLifeMealJob.cs:555-569`). Plains-22: pies fell from 275 to 19, and "LoxPie: short of LoxMeat" came up 253 times, while lox meat in the city rose from 40 to 508 **(guess at where those 508 sat)**

14. **Lox meat "needed" counts only raw meat.** The rule: with enough food that takes lox meat, the Hunters needn't hunt. The code counts raw lox meat in loaded chests against about 1,200 (`CityFood.cs:428-453`), ignoring cooked meat, pies and the food level. Hunting and slaughter stay on while the meals are full. They stop once 1,200 raw meat sits anywhere, even where the cooks don't reach it

15. **The Chef's regular farm fetch is always onions.** Onions come first, and Cookhouse:0 always has room while the Farmhouse has onions (`Cities\CityDeliveries.cs:107-111`, `VillageLifeDeliverJob.cs:255-270`). Lox meat comes only on a short fetch. Plains-22 fetched 1,395 onions and no lox meat. Little lox meat sits in Farmhouse:9 anyway, so the effect is small **(guess)**

16. **One hunt at a time.** Only one food hunt can be out, with at most 5 Hunters (`VillageQuests.cs:1693`, `ResourceBook.cs:500-502`). It rests a quarter day after coming home, and hunts are only picked before 14:24. That's about one hunt a day, around 65 lox meat, while the other Hunters do something else

### Cooking

17. **The cooks' "enough" is only "the source chest is full".** The rule: cook until the food chests are full and every household has 3 days. The code checks only the source chest's room (`Life\VillageLifeCity.cs:458-465`). It never looks at the food level or the households. It also makes the food that feeds most, not the one the city lacks (`VillageLifeMealJob.cs:169-208`). Partly fixed: the cooks make as many as their Make order asks for, their chest's room less what's on the way (`CityWorkOrders.MakeAmount`). The households and which food is lacking still aren't looked at

18. **Fixed: the Chef's farm fetch ignored the hold-back.** It moved onions from the Farmhouse into the Cookhouse up to Cookhouse:0's room, so the planting onions left the farm and the farmers walked into the city for them. Now it takes only what the farm can spare past the hold-back (see [The Chef](#the-chef))

19. **Cooked food isn't always put away between rounds.** A cook stows what it carries only in the best chest for it, and only when that's within 12m (`VillageLifeCookJob.cs:542-566`). Otherwise it carries the food until a Loot job **(guess at how often)**

### Who Works the Fields

20. **Taking up a profession means "a chore right now", not "the city needs it".** The first candidate with any job at that moment is kept for the day (`VillageLifeCityDayWork.cs:29-75`). Plains-22 was behind all run, so Farmer always had a chore. An empty spot in any quarter is still a Farmer chore, though those spots are now planted sooner. The Woodcutters farmed every day and never chopped, and wood fell from 450 to 227. Maintenance Worker always finds chests to sort

21. **A Hunter never hunts at home, so it always takes up something else**, whether lox meat is needed or not. Nobody took up Hunter in Plains-22

22. **Fixed: Adventurers kept going on quests while food was very low.** They tried Hunter, then Farmer, but Hunter never finds a chore. They now take up Hunter for the city's hunt quests when it's shortest of lox meat, or Farmer when it's shortest of onions or barley, and go only on that profession's quests, or along to buy barley or trade for meals. One picked for another quest before taking up either still goes on it

23. **Farmers work whatever the food level.** CITIES.md's "with enough food, their work time is free time" isn't built, and nothing gates taking up Farmer on the food level

24. **"A full chest of a food means its ingredients aren't harvested" isn't built.** A crop is harvested while a single chest has room for the viking's carried stack plus the pick (`VillageLifeFarmJob.cs:792-797`). The meal chests aren't looked at. A farmer carrying more onions than the roomiest onion chest can take stops harvesting onions, even with room spread over other chests

25. **Fixed: slaughter came before the fields.** A Farmer's chores put slaughter and the windmills ahead of tending the fields. Lox meat is "needed" nearly always (entry 14), so the first free Farmer often slaughtered first, against "harvesting happens as early in the day as it can". The fields now come ahead of loot, slaughter and the windmills for Farmers and Farm Guards (see [Who Farms](#who-farms)). Taking up Farmer for the day keeps the old order

26. **Farm Guards start an hour after the Farmers.** CITIES.md says they keep the Farmers' schedule. The code gives them 7:00-17:00 with up to 30 minutes late (`Cities\CitySchedule.cs:49, 85-101`), so planting starts after the harvest

27. **Fixed: those who took up Farmer took the keepers' and the Weaver's tools.** Only cultivators were held back, and from everyone but the Weaver, so in Plains-25 Farmers and Farm Guards reached empty tool chests, and Farmers missed scythes. Each Farmhouse now keeps a third scythe, and everyone but the Farmers, Farm Guards and Weaver takes only the extra scythe and cultivator of each Farmhouse. With 10-12 Vikings taking up Farmer a day, most still harvest by hand or plant nothing. That's the rule working as meant, since 2 of each tool are left to them. Plains-22: 165 farm jobs planted nothing for want of a cultivator, and 187 harvests were by hand for want of a scythe

28. **"Flax comes last" isn't built.** Harvests in today's quarter go by distance (`VillageLifeFarmJob.cs:677-701`)

### Eating

29. **The Watch doesn't eat on duty.** The watch post is picked before every eating path (`VillageLifeJobChoice.cs:180`), and the periodic look never lets a WatchPost job eat. 24 of the 48 PCs are Watch, on duty 12 hours

30. **The afternoon watch has no wake-up.** Its schedule is sleep 0-8, free 8-12, work 12-24 (`Cities\CitySchedule.cs:69`). It never gets the wake-up meal or restock, and can only eat in 8:00-12:00. Plains-22: Embla the Quiet had 74 health at 09:50 on day 43 and 37 at 18:57, with only bread left. She died at 04:31 on day 44 with 25 max health and nothing eaten (`Plains-22.log:57617, 59196, 60387`)

31. **A wounded viking eats the kitchens' ingredients and other diets' food.** The diet check only applies to topping up (`VillageLifeFood.cs:466, 500`). A wounded PC goes for bread, an NPC food. Plains-22 vikings ate 58 cloudberries, 44 onions, 34 honey and 10 yellow mushrooms from the chests, all ingredients the kitchens or the Brewer needed. The food then fills one of the 3 places for its whole time, so a diet food can't be eaten until it wears off

32. **The food level pools everything.** It counts bread toward PCs and pies toward NPCs. With pies gone, a PC's third food place stays empty while the level reads 900 meals **(guess that this caused most of the 192 meals gone without)**

33. **The food level counts only the vikings loaded.** Vikings on quests and the dead waiting to come back drop out (`CityFood.cs:256`). Day 43 read "enough, 3.1 days for 35 PC and 11 NPC" with 62 in the city. Day 44 read "enough, 3.5 days" because 18 had died. The level turns the Merchant's food buying on and off as quests come and go. Low has no margin, so it flips at exactly 3 days

34. **The food level ignores the world's food rate.** It uses the food's own burn time (`CityFood.cs:197-202`), as do restocks and deliveries. The vikings' eating uses the world's rate (`VikingFood.cs:514-517`)

35. **A full pack means no restock.** A farmer whose pack is full of seeds takes no food on waking (`VillageLifeRestockJob.cs:105`). Hildigunn left on a quest that way and died with nothing eaten (`Plains-22.log:60160, 60248`) **(guess that the full pack was why)**

36. **Long jobs don't stop for food.** Farm, Cook and Meal jobs and the Tavernkeepers' evening shift never reach eating

37. **Deliveries move little.** There were 32 delivery trips in 18 days, 29 of them at the end of work. The Baker delivered on 3 days. Most vikings ate from the Cookhouse and Bakery chests once home had nothing **(guess at why so few)**

38. **Some CITIES.md food rules aren't built:**
    - NPCs going without bread when the flour is needed for pies
    - NPCs giving their carried food to PCs
    - NPCs putting PCs first applies to every NPC, not only those whose profession keeps them in the city

### Buying

39. **The reserve buys a stack of bread.** The Merchant buys whole stacks, bread first (`Cities\CityBuying.cs:22`). On day 42, with food very low and 552 coins, it bought 20 bread for 500 and couldn't afford cooked lox meat, which is cheaper and in the PC diet (`Plains-22.log:54042`). Fixed: the Merchant buys the cheapest meal first (`CityBuying.FoodBuys`)

40. **Most traders sell no city meals.** The Merchant only buys the three meals, which only Plains and Mountains traders carry. On day 38, with food low, a Meadows trader came and the Merchant bought resin, arrows and wood (`Plains-22.log:37187`)

41. **Coins past the reserve go on stock the city should sell.** The Merchant tops up any chest that keeps an item by name, the Shop's treasure chest included. It bought Surtling Cores 3 times, which CITIES.md says are sold to the trader. The treasury sat near 500 all run, so food could only be bought with the reserve. Fixed: the Merchant never buys what the treasure chests keep, and sells the trader its surtling cores past 5 (`CityTraderDeal.LootStock`)

42. **Fixed: a city never traded for food on a quest.** Food could only be bought when a trader happened to come. A city low on food now sends its Merchant to trade for meals (see [Trading at a Village](#trading-at-a-village))

43. **The city spends its food reserve on Dvergr foods while food is fine** (`CityEnvoyTrade.cs`) **(guess at how often)**. Fixed: the Dvergr envoy no longer buys the city's meals and barley while food is low (see [The Dvergr Envoy](#the-dvergr-envoy))

44. **Day 41, food very low, a Mountains trader in town, no onion soup bought.** The Merchant had 654 coins and bought Surtling Cores and wolf pelts (`Plains-22.log:49075-49085`). Not traced. The trader may have had no soup in stock, or the food level may not have read low at that moment
