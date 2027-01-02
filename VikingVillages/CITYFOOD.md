# How a City Feeds Itself

This is how the code makes a city feed itself today. The plan it's built from is in [PLAINS_CITIES.md](PLAINS_CITIES.md) and [CITIES.md](CITIES.md). Each step names the code that runs it, and a function named without its class is in `VillageLife` or one of its jobs. [Where the Rules Break Their Spirit](#where-the-rules-break-their-spirit) at the end lists each place the code works against what its rule is for, with what it did in the testlog-34 test run.

A chest is named `Building:index`, in the order `CityChests.Roles` lists them.

## The Chain at a Glance

1. Farmers and Farm Guards grow onions, barley and flax on the two farms outside the gates. The harvest goes to the Farmhouse chests
2. Farmers put barley in the farms' 10 windmills. The Baker empties them, and the flour goes to the Bakery's flour chest
3. Lox come from the farms' pens, slaughtered by Farmers and Farm Guards, and from hunt quests. The meat goes to the Cookhouse's lox meat chest
4. Cloudberries come from forage quests and go to the Bakery, for the NPC Vikings and the feasts
5. The Chef fetches onions from the Farmhouse, cooks lox and deer meat, whichever the city has less of cooked first (`RawChests`), and makes onion soup
6. The Baker makes bread, lox meat pies and Plains feasts. A feast takes 3 bread, 2 pies, 5 cloudberries and 1 spice, and feeds 10
7. The Chef and Baker deliver meals to the barracks, taverns and houses. The feasts are set out on the tables of the barracks and taverns
8. Vikings eat from the chests at home, or from any chest when home has nothing, and a serving a day from a feast
9. A Wandering Trader or Dvergr envoy gives the city their food when food is low, and the Merchant trades for meals at a Plains village

| Diet | Foods |
| --- | --- |
| PC: PC Vikings and Farmers (`CityFood.OnPCDiet`) | Onion Soup, Cooked Lox Meat, and Plains Feast or Cooked Deer Meat by the city's diet - and the Dvergr foods ahead of these while there are any |
| NPC: the other NPC Vikings | Onion Soup, Bread, Cloudberries |

The PC diet's third food goes by the city's diet, kept in its ledger (`CityFood.Diet`). A new city is on the feast diet.

- **Feast diet:** the third food is the Plains feast. The city keeps 5 cooked deer meat for each viking on the PC diet, not counted as food and eaten only while food is very low (`CityFood.DeerMeatKept`). The Chef cooks no more than that (`CityFood.CookedDeerRoom`)
- **Deer diet:** the third food is cooked deer meat. The stockpile goes out to the households with the next delivery, due at once since they hold none. The Hunters go for deer until the pantry's raw deer meat is full

The city changes diets each time its ledger is counted (`VillageLife.CountDiet`, `CityFood.NextDiet`):

- To the deer diet with under a day of feasts left, 50 servings, and no spice
- Back to the feast diet once its servings and those its spice will make come to 3 days, 150
- Only while the Bakery's feast chest and every table a feast goes on are loaded (`CityFeasts.Loaded`), and once its counts have called for the change for 30 seconds (`CityFood.CallFor`)

The Baker keeps making feasts on either diet, and they're set out only on the feast diet.

### The Feasts

The city's 50 Vikings on the PC diet eat about 5 feasts a day, a serving each.

- 9 stand out at a time, 5 in the barracks and 2 in each tavern (`CityFeasts.Spots`). Any feast in the city's design is one but the Jarl's Mountains feast, which is never eaten or counted
- The Maintenance Worker or their helper for the day sets a new one out where one is gone or eaten up, and the Baker does while neither is at work (`FeastServeJob`)
- A viking eats in the building they live in while a feast there has servings left, and otherwise in the nearest building with any. They take from its most eaten feast, so only one in each building is part eaten (`CityFeasts.Pick`)
- The food level counts the servings set out and 10 for each feast in the chests (`CityFeasts.ServingsIn`)
- A player can't eat the city's feasts, take them from its chests or take them down (`CityFeastPatches`)
- No viking eats from the Bakery's chest of feasts, wounded or not (`LeavesInChest`)

### A Harbor's Diets

A [harbor](MISTLANDS_CITIES.md#the-diets) eats seeker meat, hare meat and fish in place of the Plains city's food. No harbors are placed yet.

| Diet | With feasts (`Diet.MistlandsFeast`) | Without (`Diet.Mistlands`) |
| --- | --- | --- |
| PC | Cooked Seeker Meat, Cooked Fish, Mistlands Feast | Cooked Seeker Meat, Cooked Hare Meat, Cooked Fish |
| NPC | Cooked Hare Meat, Cooked Fish, Mistlands Feast | Cooked Hare Meat, Cooked Fish |
| Dvergr, when injured (`CityFood.HealsDvergr`) | Cooked Seeker Meat, Cooked Hare Meat | The same |

- **Changing diets:** it changes between the two as a Plains city does, by its Mistlands spice
- **Its stockpile:** with feasts, the pantry keeps 5 cooked hare meat for each viking on the PC diet, 70 in all (`CityFood.SharedStockKept`). It isn't counted as food or toward a Harvest Festival's, and deliveries leave it there. Those on the PC diet eat it while food is very low. NPC Vikings and Dvergr take only what's past it, unless they're wounded (`LeavesStockpile`). Without feasts, it goes out to the households
- **While food is low,** the NPC Vikings leave the fish and the feasts to those on the PC diet, and go on eating the hare meat (`CityFood.LeftForPC`, `CityFood.EatsFeast`)
- **Cooking:** the Chef cooks all three. The Baker makes no bread or lox meat pies (`CityFood.Makes`)
- **Deliveries:** the Chef's food goes out as a Plains city's does, and the Baker has none to deliver. No one fetches food from a farm (`CityDeliveries.Delivers`, `Fetches`)
- **Hunting:** one hunt in the Mistlands brings home both meats, for as much as fills the chests of raw seeker and hare meat (`CityFood.Hunted`, `CityNeeds.Hunt`)
- **Buying while food is low:** the Merchant buys cooked seeker meat, hare meat and fish from players. From traders they buy raw seeker meat, hare meat and fish, barley and carrots, and are given the rest of the trader's food (`CityBuying`). They make no trips to trade for meals

### A Harbor's Feasts

A [harbor](MISTLANDS_CITIES.md#the-feasts) makes Mistlands feasts in place of the Plains feasts (`CityFeasts.Of`).

- **A feast takes** 1 Misthare Supreme, 3 cooked seeker meat, 1 Yggdrasil porridge and 1 Mistlands spice, and feeds 10
- **The Baker** makes the feasts and bakes the Misthare Supreme, from 1 hare meat, 3 jotun puffs and 2 carrots
- **The Chef** makes the porridge at the cauldron, from 4 sap, 3 barley and 2 royal jelly. They make porridge ahead of cooking by the days of feasts it's enough for (`VillageLife.DaysHeld`)
- **The cooked seeker meat** fills the feasts' 20 before the Cookhouse's chest of it (`CityFeasts.ShortOf`)
- **The Misthare Supreme** is left for the feasts, even one an envoy sold them (`CityFood.EatsDvergrFood`)

### A Harbor's Mages

A [harbor's](MISTLANDS_CITIES.md#mages-eitr-food) Viking mages eat seeker aspic and Yggdrasil porridge, with a serving of the Mistlands feast as their health food (`CityMageFood`). Its Dvergr mages eat only when injured, like its other Dvergr.

- **The Chef** makes both at the cauldron, until the Cookhouse's wood chest holds 3 days' worth for the Viking mages the harbor keeps (`CityMages.StartedVikings`), those out on quests too. That's 15 aspic and 18 porridge for 3 mages, which a new harbor starts with
- **What the Chef makes first:** the porridge the feasts lack, then whichever of the two the mages have fewer days of, and then the other (`CityMageFood.First`, `ExtraFeeds`)
- **Royal jelly:** aspic takes only what the feasts' porridge leaves (`CityMageFood.LeftForFeasts`), and the Brewer's major healing mead only what both leave (`CityMageFood.LeftByBrewer`)
- **On waking,** a mage takes a day's worth from the Cookhouse, 2 of each, wherever they live (`FindRestockChest`). They take none of the fish or meat at home, but cooked seeker meat when there are no feasts
- **Eating from a chest:** a mage looks through the whole harbor for eitr food before filling a place with something else (`FoodChestFor`)
- **No one else** eats it, wounded or not (`LeavesInChest`)

The food level counts a mage as eating the whole PC diet, so the harbor cooks slightly more than it needs. The Baker may take porridge for a feast from the mages' chest.

### An Ashlands City's Food

An [Ashlands city](ASHLANDS_CITIES.md#the-diets) goes by a harbor's rules with its own foods. No Ashlands cities are placed yet.

| Diet | With feasts (`Diet.AshlandsFeast`) | Without (`Diet.Ashlands`) |
| --- | --- | --- |
| PC | Cooked Asksvin Tail, Cooked Volture Meat, Ashlands Feast | Cooked Asksvin Tail, Cooked Volture Meat, Onion Soup |
| NPC | Cooked Asksvin Tail, Onion Soup, Ashlands Feast | Cooked Asksvin Tail, Onion Soup |
| Dvergr, when injured | Cooked Asksvin Tail | The same |

- **Its stockpile** is onion soup, 75 for the 15 on the PC diet, kept in the Cookhouse's chest of it
- **A feast takes** 3 cooked asksvin tails, 5 vineberries, 2 Scorching Medleys and 1 fiery spice, and feeds 10. The Baker makes nothing else
- **The Chefs** cook both meats and make the soup, the medleys and the mages' sizzling berry broth and marinated greens. The medleys the feasts lack come first, then the mages' food, then the soup
- **The mages' food** takes only the plants and sap the feasts leave. A new city starts with 3 days of it for 3 mages, 18 broth and 15 greens
- **Mead:** the Brewer makes only medium stamina mead, and delivers the major healing mead the city buys
- **Buying while food is low:** the Merchants buy cooked asksvin tails, cooked volture meat and onion soup from players, and raw asksvin tails and volture meat, onions and vineberries from traders

### A Deep North City's Food

A [Deep North city](DEEP_NORTH_CITIES.md#the-diets) goes by a harbor's rules too. No Deep North cities are placed yet.

| Diet | With feasts (`Diet.DeepNorthFeast`) | Without (`Diet.DeepNorth`) |
| --- | --- | --- |
| PC | Cooked Moose Meat, Meat in Bread, Deep North Feast | Cooked Moose Meat, Meat in Bread, Cooked Seal Blubber |
| NPC | Cooked Moose Meat, Cooked Seal Blubber, Deep North Feast | Cooked Moose Meat, Cooked Seal Blubber |
| Dvergr, when injured | Cooked Seal Blubber | The same |

- **Its stockpile** is cooked seal blubber, 75 for the 15 on the PC diet, kept in the Bakery's chest of it
- **A feast takes** 3 cooked moose meat, 5 poteitr, 2 oat flour and 1 Seasoning of the Gourd, and feeds 10
- **The Chef** cooks the moose meat, and makes the Meat in Bread and the mages' Meatballs and Poteitr
- **The Baker** makes the feasts, and bakes the seal blubber and the mages' oven pancakes. They deliver the blubber
- **The mages' food** takes only the moose meat, poteitr and oat flour the feasts leave. A new city starts with 3 days of it for 3 mages, 18 meatballs and 15 pancakes
- **Oats** go through a windmill twice, from seeds to oats and from oats to flour (see [Oats](#oats))
- **Mead:** as in an Ashlands city
- **Buying while food is low:** the Merchants buy cooked moose meat, Meat in Bread and cooked seal blubber from players, and what the cooks make them from off traders

### Other Food

A viking on the PC diet eats cloudberries only to fill a free place when none of its own food can (`FindFoodChest`). In a Deep North city they eat lingonberries the same way.

While food is low, those on the PC diet also eat backup food. That's any food no chest keeps by name, like a trader's sausages (`CityFood.BackupFood`). A harbor's raw carrots and royal jelly are left for its Chef and Baker, and the food made for its feasts and mages for them.

A viking eats a food again once 60% of it has worn off (`VikingFood.CityTopUpShare`).

## The Chests

Something a chest keeps by name goes only into the chests that name it, never into a pantry or misc chest (`CityChests.KeptBy`). Only while a player has that chest open does it go in another in the same building, after a wait, to be sorted later (`StopGapChestFor`).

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
| Cookhouse:2 | The pantry: 16 slots of cooked deer meat, 10 of raw deer meat and 6 of backup food, all of it together |
| Cookhouse:3 | Lox Meat |
| Cookhouse:4 | Cooked Lox Meat |
| Cookhouse:5 | Wood |
| Bakery:0 | Cloudberries |
| Bakery:1 | Barley Flour - the only chest that takes flour |
| Bakery:2 | 29 Plains feasts, 20 lox meat pies and 100 spice (see [Buying Spice](QUESTS.md#buying-spice) in QUESTS.md) |
| Bakery:3 | Bread |
| Bakery:4 | Wood, bread dough and unbaked pies |
| Bakery:6 | 40 lox meat for the pies |

A harbor's chests keep the same, apart from these (`CityChests.MistlandsRoles`):

| Chest | Keeps |
| --- | --- |
| Cookhouse:0 | Raw Fish |
| Cookhouse:1 | Cooked Fish |
| Cookhouse:2 | The pantry: 10 slots of cooked hare meat, 16 of raw hare meat and 6 of backup food, all of it together |
| Cookhouse:3 | Raw Seeker Meat |
| Cookhouse:4 | Cooked Seeker Meat |
| Cookhouse:5 | 200 wood, and up to 8 slots each of seeker aspic and Yggdrasil porridge for the mages |
| Bakery:1 | Barley |
| Bakery:2 | 10 Mistlands feasts, 10 Misthare Supreme, 10 Yggdrasil porridge, 20 cooked seeker meat and 40 Mistlands spice |
| Bakery:3 and 6 | Nothing |
| Bakery:4 | Wood and unbaked Misthare Supreme |
| Brewery:1 | 200 royal jelly, which the Chef takes from too, 50 blood clots, 350 yellow mushrooms and 50 dandelions |

An Ashlands city's keep the same as a Plains city's, apart from these (`CityChests.AshlandsRoles`):

| Chest | Keeps |
| --- | --- |
| Cookhouse:2 | The pantry: 13 slots each of cooked and raw volture meat and 6 of backup food, all of it together |
| Cookhouse:3 | Raw Asksvin Tails |
| Cookhouse:4 | Cooked Asksvin Tails |
| Cookhouse:5 | 200 wood, and up to 8 slots each of sizzling berry broth and marinated greens for the mages |
| Cookhouse:7 | 200 sap |
| Cookhouse:8 | 200 fiddleheads, 100 smoke puffs, 60 magecaps and 24 jotun puffs |
| Bakery:1 | Vineberries |
| Bakery:2 | 10 Ashlands feasts, 20 cooked asksvin tails, 20 Scorching Medleys and 40 fiery spice |
| Bakery:3 and 6 | Nothing |
| Bakery:4 | Wood |
| Storage_Hall:1 | Stone, and 200 grausten to build back its walls, which its Merchants buy from Ashlands traders with under 100 left |
| Storage_Hall:12 | Onion and vineberry seeds, 3 cultivators and 3 scythes, as the city has no Farmhouse, and 100 charred bones for the shield generators |
| Brewery:0 | Honey |
| Brewery:1 | 350 yellow mushrooms and 50 dandelions |
| Smithy:5 | Asksvin hides |

A Deep North city's keep the same as a Plains city's, apart from these (`CityChests.DeepNorthRoles`):

| Chest | Keeps |
| --- | --- |
| Cookhouse:0 | Poteitr and kale |
| Cookhouse:1 | Meat in Bread |
| Cookhouse:2 | The pantry: backup food |
| Cookhouse:3 | Raw Moose Meat |
| Cookhouse:4 | Cooked Moose Meat |
| Cookhouse:5 | 200 wood, and up to 8 slots each of Meatballs and Poteitr and oven pancakes for the mages |
| Bakery:0 | 8 slots of lingonberries and 4 of cloudberries, which only its stamina mead takes |
| Bakery:1 | Oat seeds, oats and oat flour |
| Bakery:2 | 10 Deep North feasts, 20 cooked moose meat and 40 Seasoning of the Gourd |
| Bakery:3 | Cooked Seal Blubber |
| Bakery:4 | Wood and unbaked oven pancakes |
| Bakery:6 | 12 slots of raw seal blubber |
| Storage_Hall:12 | Kale and poteitr seeds, 3 cultivators and 3 scythes, and 100 charred bones for the shield generators |
| Brewery:0 | Honey |
| Brewery:1 | 350 yellow mushrooms and 50 dandelions |
| Smithy:5 | Moose hides, moose sinew and seal pelts |

The last two chests of the Storage Hall take the backup food and raw deer meat, or a harbor's raw hare meat or an Ashlands city's raw volture meat, the pantry has no room for. The Maintenance Worker moves the meat to the pantry once it has room.

## How the City Judges "Enough"

Several different counts decide what gets done. None of them agree on what's counted.

The food level, lox meat needed and forage room are read from the city's ledger (see [CITYPLANNER.md](CITYPLANNER.md#the-ledger)). The game that owns the city's anchor counts the ledger every 5 seconds, and every game reads that count.

| Check | What it counts | Against | Decides |
| --- | --- | --- | --- |
| The food level (`CityFood.Of`, counted by `CityFood.CountFood`) | Every meal in every loaded city chest, plus meals carried by loaded vikings. All diets pooled, the Dvergr foods included, and cloudberries and backup food left out | Meals a day for the loaded vikings only. Low under 3 days, very low under 2 and until back to 3 | Traders' and the envoy's gifts, the Merchant's food buying and trips for meals, hunts and forages going first (`CityNeeds.FoodFirst`), other shopping trips waiting (`CityQuests.WaitsForFood`), the cooks working late, who eats what, and Adventurers hunting and farming |
| A Harvest Festival's food (`CityFestival.HasFood`) | Each food of the two diets on its own, in the city's chests, carried and lying in it, from the ledger | 2 days of that food for all 61 Vikings (`CityFood.CountDiets`) | Whether the city can prepare for a Harvest Festival |
| A cook's source chest room (`SourceRoom`, `CityWorkOrders.MakeRoom`) | Room in that one chest, less what's on the way | Anything above 0 | Whether the Chef or Baker makes a food. Their only "enough" |
| The planting hold-back (`FieldHeld`, the city's from `CountReserve`) | What every spot of the fields takes to plant, whatever is growing on it | Onions or barley in usable chests (`Stored`) and other vikings' packs | Whether the Chef makes onion soup, and whether barley goes to the windmills |
| Lox meat needed (`CityFood.LoxMeatNeeded`, counted by `CityFood.LoxMeatShort`) | Raw lox meat in loaded chests | All of Cookhouse:3's room, 640 | Slaughter |
| Lox hunt need (`CityNeeds.Hunt`) | Raw lox meat in loaded chests, plus what quests out bring home | All of Cookhouse:3's room, 640 | Hunt quests for lox |
| Deer hunt need (`CityNeeds.HuntDeer`) | Raw deer meat in chests, carried and lying in the city, plus what quests out bring home. On the feast diet, the cooked deer meat too, but not what's been delivered | The pantry's 200 raw, or on the feast diet, the emergency stockpile of 5 for each viking on the PC diet (`CityFood.DeerMeatWanted`) | Hunt quests for deer |
| Forage room (`CityNeeds.Forage`) | Chests, carried and lying in the city, less what the delivery chests hold, plus what quests out bring home | The room of the chests keeping it, leaving out the delivery chests (`CityNeeds.KeptLimit`) | Forage quests |
| Barley to buy (`FoodTrade.BarleyToBuy`, from `VillageQuests.BarleyChoice`) | Barley in chests, carried and lying in the city, plus what quests out bring home | The planting hold-back's barley, short by at least 50, up to what the coins pay for at 2 each and, as they set out, what the two going can carry | Buy barley quests (see [Buying Barley](QUESTS.md#buying-barley) in QUESTS.md) |
| Meals to trade for (`CityWorkOrders.MealsToBuy`, from `VillageQuests.MealsChoice`) | The food level's meals, plus those quests out bring home | 3 days of meals while food is low, short by at least 10, up to what the coins and spare treasure pay for and, as they set out, what the Merchant can carry | Trade for food quests (see [Trading at a Village](#trading-at-a-village)) |

The food level leaves the cloudberries out, since the Bakery's chest of them would hold far more days than the meal chests (`CityFood.NPCMeals`).

"Usable chests" (`UsableChests`) are the village's loaded chests, without:
- a chest a player has open, or that a viking run by another game has open
- a chest this viking couldn't reach in the last 60s

Vikings run by the same game share a chest (`OpenByOther`). In single player, that's every viking.

Carried items and items on the ground are never in them.

## The Farms

### The Rotation

- Each field is split into 4 quarters by row. One quarter is ready each day (`CityFields`)
- The Farmers harvest the ready quarter and plant it again
- A loaded spot outside today's quarter with nothing growing is planted after today's quarter (`PlantsAnyQuarter`, looked at every 60s). Only working late keeps to today's quarter
- Ripe crops outside today's quarter wait for their own day (`CityFields.WorkedToday`), except some barley while food is low. A crop takes 2.78 days to grow, so a spot planted more than about a day after its quarter's day isn't ripe on the next one and waits another 4 days
- While food is low, ripe barley in the quarters beside today's is harvested too
- 1 spot in 4 of an onion field is a seed spot, planted with an onion. The rest are planted with onion seeds (`Crops.IsSeedSpot`)

### In an Ashlands City

- The field of onions is inside the walls, and works by the same rotation
- **The dome:** onions are only planted inside a shield generator's dome, where the heat can't kill them (`FarmFields.TooHot`). While it's down, their spots wait
- **Vines** climb the walls, outside the rotation (`CityVines`). The Farmers pick their berries on any day, and plant a spot whose vine is gone with vineberry seeds
- **On reinforced grausten,** the city's vines climb where yours can't, since the game only lets vines climb building pieces (`CityVines.WallFor`)

### Who Farms

| Who | Harvest | Plant | Slaughter | Windmills | Hours |
| --- | --- | --- | --- | --- | --- |
| Farmer (NPC) | Yes, first | Yes | Yes | Fills them | 6:00-17:00, and late until done |
| Farm Guard (PC) | Only working late | Yes | Yes | No | 7:00-17:00, waking up to 30 minutes late, and late while their farm's Farmers are |
| Weaver | Flax only | Flax only | No | No | 6:00-17:00 |
| Took up Farmer for the day | From 11:30 | Yes | Yes | Fills them | Its own work time |

At most a quarter of the city's vikings farm at once, 16 of 61 (`AllowedDoing`).

A Farmer's chores come in this order (`FindOwnWork`):
1. Eat
2. Wait at the gate when an enemy is near its farm
3. Tend the fields
4. Put away what it carries
5. Take the farm's pelts and trophies into the city at the end of its shift or working late (`FindFarmDropsWork`)
6. Slaughter
7. Fill a windmill
8. Feed the livestock

Farm Guards put the fields first too (`FarmsFirst`), and mend the pens' fences ahead of them. Those who took up Farmer tend the fields after their other chores, just ahead of feeding the livestock.

In their work time, Farmers and Farm Guards leave loot lying about to others, so their packs keep room for planting stock. They still pick up what a lox they slaughtered drops.

An enemy keeping a Farmer at the gate is cleared away by these vikings (`UpdateClearWay`):
- Farm Guards in their work time or working late
- those who took up Farmer
- Adventurers at home
- those waiting to set out on a quest

### A Farm Job

The steps of a `FarmJob`:
1. The viking takes a scythe if it will harvest, and a cultivator if anything needs planting. It never crafts one in a city
2. Each Farmer and Farm Guard has a home farm, the farms taken in turn by their place in their profession, so each farm has 2 Farmers and a Farm Guard (`HomeFarm`). A Farmer's is the farm outside the gate they wait at in the morning
3. It takes its share of the seeds for the empty spots on its home farm, less what the harvest there will give (`PlanReady`, `SeedsToTake`). With nothing left to do at home, it takes its share for both farms. The share is an even part for each viking planting there: those tending the fields there who plant that crop, and the farm's own Farmers and Farm Guards in their work time (`SharesPlanting`, `SeedShare`). A lone Farmer takes all of it
4. It replants each spot it harvests first, then harvests the nearest ripe crop on its home farm, then plants the nearest empty spot there. The flax waits until the onions and barley there have nothing left for it (`CityFieldWork.Turns`). Only then does it go to the other farm (`PickNext`)
5. A scythe swing harvests every ripe crop around it. A crop is only harvested while some single usable chest has room for all the viking carries of it plus the pick (`Harvests`, `AnyHasRoom`). The room leaves out what others are bringing, and what those tending the fields carry to plant with past what the empty spots take, which comes back to the chests (`LookAtHauls`, `AddComingBack`)
6. Planting takes from carried seeds, then the carried harvest, then a chest on the farm it's planting, its Farmhouse's, and only then the nearest chest anywhere. A chest trip takes the viking's share of what the empty spots on that farm still take, at least 20 while they take that many, up to what it can carry (`Fetch`, `FetchMore`). A viking who has planted its share goes back for a share of what's left, until no spot is empty. Tools come from the home farm's Farmhouse first too
7. At the end, the Farmers and Farm Guards keep their tools through the workday. Leftover seeds and the harvest are carried until a later Loot job puts them away

### Tools

- The two farms have 8 scythes and 10 cultivators between them (`CityTools.ScythesPerFarm`, `CultivatorsPerFarm`). Each Farmhouse keeps a scythe for each of its 2 Farmers, one for the Weaver and one anyone may use, and a cultivator for each of its 2 Farmers, its Farm Guard, the Weaver and helpers
- 4 Farmers and 2 Farm Guards keep 4 scythes and 6 cultivators all day (`CityTools.Keeps`). The Weaver takes a scythe and a cultivator for each round in the flax and puts them back after
- Everyone else, like one who takes up Farmer, leaves the chests' scythes and cultivators set aside: one for each Farmer, or for cultivators each Farm Guard, holding none, and one per Farmhouse for the Weaver less what it holds (`CityTools.HeldBackFor`, `Reserved`, `LeftToKeepers`). That leaves them the extra scythe and cultivator of each Farmhouse, 2 of each
- A worn or broken tool is repaired at the nearest forge that can repair it, which for the fields is the Farmhouse's (`ToolRepair`, `FindRepairStation`). A cultivator or scythe goes to the forge before a swing would take it under a tenth of its durability (`RepairsFirst`, `RepairsBeforeSwing`), and a worn one at the end of the job
- Any number of vikings repair their tools at one forge at once, each at their own spot around it (`PickStationSpot`). One who can't get to the forge mid-job works on and tries again 30 seconds later, and at the end of the job puts the tool away worn
- A Farmer or Farm Guard keeps a worn or broken tool of their own to repair, rather than taking another from the chest (`KeepOrPutAway`). A viking taking a tool from a chest takes the one with the most durability left (`TakeTool`)
- The Smith's goal makes a new tool only when the city has fewer than the Farmhouses keep. A broken tool still counts

### Slaughter

A Farmer or Farm Guard slaughters a lox when all of these hold (`FindCitySlaughterWork`):
- the Farmer or Farm Guard isn't wounded themselves. A wounded viking rests by the fire first. The lox's own health doesn't matter
- no one else is slaughtering
- the hunting share isn't used up (1 in 5 vikings)
- lox meat is needed: the loaded chests hold less raw lox meat than Cookhouse:3's room, 640
- it can get the butcher knife

### Working Late

Farmers work late when today's quarter of the onions or barley still has work at 17:00, until it's done or 5:00 (`CityLateWork.WorksLate`, `LateActivity`). The flax doesn't count, and no one working late touches it (`CityFieldWork.Works`).

A Farm Guard works late while a Farmer of its home farm does, or with none left, while the plots have work (`CityLateWork.GuardStartsLate`, `GuardKeepsLate`). Working late:
- it harvests with the spare scythe and plants within 15m of those Farmers outside the walls (`GuardedPoints`)
- it keeps by them when there's nothing that near to do (`FindGuardEscort`)
- it goes after any enemy within 30m of them ahead of the fields (`GuardedFarmersThreats`)
- it doesn't run in while one of them is outside, and waits inside after dark once they all are in (`GuardWaitsInside`)

A gate guard goes out with each Farmer at night, but not with a Farm Guard.

The Chef and Baker work late while the city's food is low or very low and the city has a Make order open for them, so their chests have room (`CityLateWork.KitchenWorkLeft`, see [CITYPLANNER.md](CITYPLANNER.md#work-orders)). They need to have cooked, made a meal or fueled the oven in the last 90s. Working late, they only cook, make meals and fuel the ovens (`LateChore`), through dusk and night. The Baker leaves the windmills for the day. They stop once the food is back to enough, their chests are full, or after 90s with none of that work.

Farmers, the Chef and the Baker jog everywhere in their last hour of work and run while working late (`CityLateWork.HurryPace`).

## Windmills and Flour

### Filling

Farmers and the Baker fill windmills, every 20s by day (`FindMillWork`):
- spare barley = barley in usable chests and other vikings' packs, less what the fields hold back, less what other vikings filling windmills have still to fetch, and what they carry toward them when a hand-over would count it (`OthersMillPending`, `MillPending`)
- wanted = room in Bakery:1, or 20 less the flour in the chests when Bakery:1 isn't usable
- load = the smallest of: wanted less the barley already queued in all windmills, spare barley, and the windmill's room
- A trip goes only when the load is at least half a windmill or covers all that's wanted (`MillLoadWorth`)
- A windmill's barley comes from its own farm's Farmhouse (`FindGrinding`, `MillChests`). A farm spares what its chests hold past an equal share of the fields' hold-back, never more than the city can spare (`FarmSpare`). When no farm has enough of its own for a trip, it comes from the city's chests that are on no farm, or a viking carrying some
- What's spare is worked out again at the chest, so barley others took meanwhile never comes out of the hold-back (`MillJob.MayTake`)

### Emptying

- The game's windmill drops each full stack of 50 flour at its output by itself (`Smelter.QueueProcessed`)
- Below 50, the flour stays inside until someone uses its empty switch
- The Baker and the Maintenance Worker empty windmills. They use the switch and pick up flour within 4m of the output (`EmptyOut`, `PickUpMade`)
- Both make a round of one farm's windmills (`MillJob.NextStation`, `NextOfRound`). They take along barley for them (`RoundLoad`), then go to the nearest left with flour inside or lying at its output, or with room for the barley they still carry. It ends at dusk, at the end of their work time, with no room for more flour in their pack or Bakery:1, or with no windmill left
- Two of them never go around the same farm at once (`RoundOnFarm`)
- Bakery:1 is short while it holds less than a day's baking or less than a stack (`FlourShort`, `DayBakingFlour`). A day's baking is the flour for a day of the bread the city's vikings eat
- While Bakery:1 is short, both go to the farm whose windmills hold the most flour, once that's enough for a bread dough (`FindFlourFarm`)
- Otherwise the Baker goes to a windmill once the load plus the flour there reaches half a windmill (`MillTripWorth`), and the Maintenance Worker to the farm with the most flour once one of its windmills holds half a windmill
- It's the Maintenance Worker's chore after the fires, lights and repairs, ahead of sorting the chests (`FindFlourWork`). They skip a windmill with an enemy within 20m
- Each round is a `Mill round:` line in the log, with the test-log totals "Windmill rounds, by windmills visited" and "Windmill rounds, by what they moved"

### Oats

A Deep North city's windmills grind oats, and stand inside the walls with no farm beside them.

- **Filling:** they're filled the way a village's are (`FindMillWork`), with oat seeds to grind into oats and oats to grind into flour, whichever the windmill has room for more of. Both are ground until Bakery:1 is full
- **Emptying:** the Maintenance Worker, and the Baker while Bakery:1 is short of flour, empty one windmill at a time, the one with the most flour first, and then those with oats (`BringMilled`)
- **Short of flour** for the Baker's flour run is less than a feast takes, 2

### When the Baker Goes

There are two ways the Baker reaches the windmills:
1. **The flour run** comes right after cooking, but only when the usable chests hold under 10 flour (`BakerShortOfFlour`). That's one craft of bread dough, which makes 2 loaves
2. **The mill chore** (`FindMillWork`) comes near the bottom of its chore list, reached only when there's no cooking or meal to make. It fills and empties the windmills until Bakery:1 is full, so this is the only way the Baker builds up flour

### Flour on the Ground

- The Maintenance Worker and the Baker pick up the stacks at a windmill's output when they empty it
- Otherwise the stacks the windmills drop are left to the Loot job
- All 10 windmills are out on the farms. NPC looters only loot inside the walls, but for the Farmers, Baker and Maintenance Worker, who loot on the farms too (`LootRange`)
- The PC Farm Guards, Hunters, Woodcutters and the PC Forager loot it, and the Maintenance Worker
- The Farmers and the Baker leave loot lying in their work time, so they only pick it up in their free time (see [Who Farms](#who-farms))
- Flour goes only into Bakery:1

## The Chef

The Chef wakes at 5:00 and works 6:00-17:00 (`CitySchedule`). With nothing to do in work time, the Chef minds the Cookhouse, since cooks can't take up another profession.

Its chores, in order:
1. **Deliver** meals in the last 1.5 hours of work or for a household out of a food, or at once when a source chest has room for less than a stack (`FindDeliveryWork`). While the city has a Maintenance Worker, or a Viking who took it up for the day is at work, the Chef leaves all of this to them (`DeliveryHelper`, `CityDeliveries.HandsOver`)
2. **Short fetch** from the farm when Cookhouse:0 or Cookhouse:3 holds less than a stack (`FetchShort`). Less than a stack only decides when it goes early
3. **Cook** lox meat on the iron cooking stations (`FindCookWork`):
   - Raw meat comes from the nearest usable chest anywhere in the city, or from a viking carrying it when no chest holds any
   - It takes all but 2 lox meat, the one pie's worth kept for the Baker (`MealHeld`)
   - Nothing goes on a station that wouldn't be done before work ends
4. **A side meal** while the meat cooks: onion soup at a cauldron within 15m, from chests within 15m of the first station they cook at (`CookJob.WorkOnSideMeal`). Every Cookhouse chest is within 14m of all four stations. With the stations empty, the soup comes ahead of more meat once the city has a quarter day less of it than of the meat it would cook next, until the two are level, unless food is low (`CookJob.StartMealAhead`, `CityFood.MealFirst`)
5. **A meal** from any usable chest when there's no cooking
6. **Regular fetch** from the farm, onions first, and lox meat when the onions can't be fetched (`CityDeliveries.Fetches`)

A meal is made when all of these hold (`FindMealWork`):
- its Make order is open: its source chest has room past what's on the way (`CityWorkOrders.MakeRoom`)
- the chests and other vikings' packs hold more of each ingredient than the fields hold back (see [Taking From Other Vikings](#taking-from-other-vikings))
- a free station is near
- it hasn't looked in the last 15s

It makes up to 10 at a time, never more than the chests hold past the hold-back (`CityMealBatch`). It picks the food that feeds most, not the one most needed.

The farm fetch (`FindFetchWork`) moves onions from the nearest Farmhouse onion chest to Cookhouse:0, or lox meat from Farmhouse:9 to Cookhouse:3. It takes as much as the Cookhouse chest has room for, up to what the viking can carry and the farm can spare. The farm spares the onions its chests hold past the planting hold-back, less what other vikings carry (`FarmSpare`).

The Maintenance Worker makes the same fetch whenever the Fetch order is open, after the flour and ahead of sorting the chests. One viking at a time holds each Fetch order, so the two never go for the same item at once.

## The Baker

The Baker keeps the Chef's hours.

Its chores, in order:
1. **Deliver**, the same as the Chef
2. **Cook** at the Bakery's three ovens, all in one round (`CookTogether`): unbaked pies before dough (`RawBestFirst`) from a usable chest, in the ovens that are lit. Between rounds, once no delivery is due, the Baker fuels the emptiest oven down to half (`FindCookBreakWork`)
3. **A side meal** while the ovens bake: feasts, bread dough or unbaked pies from chests within 15m of the oven. Every Bakery chest is 6-8m from the ovens, so that's Bakery:1's flour and Bakery:5's lox meat
4. **The flour run**, when flour is under 10
5. **A meal** from any usable chest, which can reach the Cookhouse's lox meat about 50m away
6. **The mill chore**, which also fuels the emptiest oven once it's down to half. Only the Baker does (`FindOvenFuelWork`)

There is no Baker fetch and no handoff from the Chef. The Baker's lox meat is the 40 in Bakery:5, which the Maintenance Worker stocks from Cookhouse:3 (`FindBakeryStockWork`). That comes after the farm fetch and ahead of delivering for the cooks, or ahead of picking up loot while Bakery:5 holds under 20 (`CityChests.StockUrgent`). The Chef never takes it to cook (`RawIn`). Past those 40, it's whatever the Chef left in Cookhouse:3.

## Hunters

- At home, a city's Hunters hunt only prey that wanders onto the city's own ground, which is rare (`FindPrey`)
- They bring in meat on hunt quests, one for lox and one for deer, each picked while that meat is needed (`VillageQuests.CityGatherChoice`)
- Both can be out at once, but never two for the same meat. Each takes 3 Hunters or more, and 2 Vikings always stay home (`QuestRules.GroupSize`)
- The fit Hunters are split by the share the city lacks of each meat (`CityQuests.HuntParty`). The deer hunt takes no more than the city needs, at 25 deer meat each, and the lox hunt gets the rest. A hunt leaves the other's share home even while the other rests
- A Hunter holding an urgent work order stays home (`CityWorkOrders.KeepsHome`)
- While food is very low, Adventurers who took up Hunter go along (`CityQuests.JoinsFoodHunt`). One stays home when a trip for barley or meals needs an Adventurer, and a raid's party of them while the city needs coins for spice (`CityQuests.KeptForCoins`)
- A hunt rests a quarter of a day after it comes home before another can go (`QuestRules.RestOf`)
- A hunt has no limit on its haul. testlog-34's brought home about 65 lox meat each, 1,037 in all
- Lox meat goes into Cookhouse:3, or Farmhouse:9 when that's full. Deer meat goes into the pantry, Cookhouse:2, or Storage_Hall:10 and 11 when that's full

A city picks its quests at any hour, and they set out until 14:24 (`VillageQuests.CanSetOutNow`). Quests going by road set out from 6:00, once the gates are fully open (`VillageQuests.WaitsForGates`). Quests going through a portal can set out from 5:00, once everyone going is up (`CityQuests.SetsOutByPortal`). Either way, each Viking starts getting ready to leave as soon as their wake-up is done (`FindWakeUpWork`). For one through a portal picked before 5:00, everyone going gets up at 5:00 that morning (`CityEarlyRise`). One picked later waits for the last of them, up between 6:00 and 6:30. Hunts and forages also need enough daylight left to be home before night.

## Foragers

- Forage quests bring cloudberries, raspberries and dandelions when the chests keeping them have room for 4 picks or more (`CityNeeds.Forage`)
- A trip takes 2 Foragers, or 1 to the Meadows when no more can be spared (`CityQuests.ForageParty`). They pick as many plants as the chests have room for, up to 12 each - about 400 cloudberries between 2. Between trips for the same plant they rest a quarter of a day
- With 3 Foragers, 2 can be out for cloudberries while the third is out alone for raspberries or dandelions
- In testlog-39 and testlog-40, a cloudberry trip about every other day took the city from 270 cloudberries to over 1,100 within a week and then held it between 850 and 1,400, with about 160 used a day
- The NPC Vikings eat about 40 a day, well under the 200 or so a trip every other day brings
- A city's Foragers pick nothing wild on its ground (`CityChores.PicksWild`)
- At home they leave the honey to the Brewer. Only with no one working as Brewer do they take a beehive's honey first once it holds 3 (`FindRipeHoneyWork`). Otherwise the PC Forager takes up another profession for the day and still goes on the forage quests, unless they took up Hunter or Farmer while food is very low. The NPC Foragers have free time
- The PC Forager goes first for cloudberries, and the NPC Foragers for raspberries and dandelions. PC vikings who took up Forager for the day come next, then whoever is left (`CityQuests.ForageOrder`)

## Buying Food

### The Merchant

When a Wandering Trader is in town, the Merchant buys anything a chest keeps by name that has under 2 stacks, then under a quarter full, up to half full, with the coins past the 980 kept for food and spice (`CityTradeWants`). They never buy the meals the cooks deliver or the treasure the city sells.

- While food is low, the Merchant buys only what the cooks make food from: onions, lox meat, deer meat, barley and barley flour (`CityBuying.BuysWhileLow`). A trader gives the city all their other food (`FoodGiftJob`, or `EnvoyLife.RunPartyGift` for a Dvergr trader)
- While food is low, the Merchant's shop buys Bread, Cooked Lox Meat and Onion Soup from players, the cheapest a meal first, as many as bring the city back to 3 days less the meals on the way (`CityWorkOrders.MealsToBuy`), spending the 500 coins kept back for food but not the 480 kept for spice (`CityBuying.Spendable`)
- The Merchant sells the trader barley and onions past half of what their chests can hold, or past what the fields hold back to plant with when that's more (`CityTraderDeal.FoodSale`). They sell onion soup, cooked lox meat and bread by the same rule, but only while food is enough. They never sell cooked deer meat
- A trader sells one whole stack at a time. Plains traders sell Bread at 25 and Cooked Lox Meat at 20, Mountains traders Onion Soup at 18 (`TraderStock`)

### Trading at a Village

While food is low, the Merchant and an Adventurer go to a Plains village to trade for meals (`CityFoodTrips`, see [A City's Meals](QUESTS.md#a-citys-meals) in QUESTS.md).

- They go for onion soup, cooked lox meat, cooked deer meat and bread, a meal at a time of the one the city has the fewest days of (`Basket`). The count takes in every chest, what's carried and lying about, and what quests out bring home
- A meal costs a coin for every 5 of its health and stamina (`FoodTrade.PriceOf`). They pay with any coins past the 480 kept for spice, the 500 kept back for food included, then with the treasure the city sells (`Payment`)
- The village gives nothing up, as on any trip to trade at a village
- The hunts and forages are picked first. Then the trip for meals or the one for barley, whichever brings home more food for the time it takes (`BarleyFirst`), 5 barley counting as a meal. Neither is picked while the other is out (`VillageQuests.FoodTrips`)
- The meals count as on the way from when the quest is picked, so the shop buys that many fewer from players, and the cooks' Make orders shrink by as many

### The Dvergr Envoy

- While food is low, the envoy gives the city 10 each of three Dvergr foods (`CityEnvoyTrade.Donations`). The city buys none
- While food is enough, the city buys up to 10 of each with any coins past the 480 kept for spice, the 500 kept back for food included, until it holds 2 stacks (`CityEnvoyTrade.Purchases`)
- The envoy buys the same food as a Wandering Trader, by the same rule (`CityEnvoyTrade.Excess`)

## Taking Up a Profession for the Day

PC Adventurers, Hunters, Woodcutters and the Forager can take up another profession when their own has nothing to do (`FindDayWork`, `CityDayWork.Candidates`):
- It's tried once their own work finds nothing, every 60s
- The candidates are Hunter, Forager, Farmer, Woodcutter and Maintenance Worker, in a shuffled order. While food is low, Hunter comes first when the city needs a hunt and Forager when it needs a forage (`CityNeeds.QuestWork`), then the others with work orders open, then the rest (`CityDayWork.OrdersFirst`)
- When food is very low, an Adventurer tries only Hunter and Farmer. Farmer comes first when the city has a smaller share of the onions or barley it wants than of the lox or deer meat (`CityNeeds.FarmFirst`). It wants the Cookhouse's chests of lox meat and onions full, the deer meat its hunts go by, and the barley its fields hold back
- When food is very low, a Forager or Woodcutter puts Hunter and Farmer ahead of the shuffled rest, though a needed profession or one with work orders still comes first
- The first that finds any chore at that moment is kept for the day
- A Woodcutter takes up none until 14:24 while the city wants wood (`CityDayWork.WaitsForTrees`)
- An Adventurer takes up Hunter with no chore for it when food is very low and the city needs a hunt (`CityDayWork.TakesUpHunt`), and goes on its hunt quests. Until one sets out, they do a Farmer's chores, then a Maintenance Worker's (`FindWaitingWork`)
- An Adventurer who took up Hunter or Farmer still raids for coins while the city's coins and treasure are worth less than the 480 it keeps for spice (`CitySpice.NeedsCoins`, `CityQuests.Goes`). Only a claim on a work order keeps them home from it

A Hunter's own chores hardly ever find work in a city, so a Hunter nearly always takes up something. In testlog-34, Hunters took up Farmer 89 times and Maintenance Worker 35 times.

## Deliveries

- The Chef delivers Onion Soup, Cooked Lox Meat and Cooked Deer Meat. The Baker delivers Bread and Cloudberries (`CityDeliveries`)
- While food is low, the Chef's trip also carries backup food from the pantry, a day of meals for those on the PC diet at each place (`CityDeliveries.CarriesBackup`)
- The Baker keeps back 100 cloudberries for the pies, a hold-back in the city's ledger (`KeptBack`)
- The Brewer leaves the Bakery the cloudberries for a day of the pies the city's Vikings eat, and at least those 100, and takes none of those delivered (`BrewerLeaves`)
- Foraged cloudberries go to Bakery:0 first, since a delivery destination ranks after the delivered food's source chest when a viking puts it away (`CityDeliveries.TakesAfterSource`)
- Each goes to the barracks' food chests, the taverns, the Jarl's house and each house's misc chest. A cook skips its own house
- A building gets enough for 3 days for its loaded residents whose diet has that food, less what its chests hold (`CityDeliveries.Target`)
- A delivery is looked for only when the cook picks a job or between cooking rounds
- A trip takes every item due, and with it every other item of the same deliverer that has a Deliver order open (`CityDeliveries.GoesAlong`)
- The Maintenance Worker, or a Viking who took it up for the day, delivers for the Chef or Baker, whichever has the larger total of open orders, in their last 1.5 hours of work, for an urgent Deliver order, or when one of the Chef's source chests fills. With an urgent order, or 100 or more of the cook's foods to deliver, it comes ahead of loot and repairs, at most once every 5 minutes (`CityDeliveries.ComesFirst`). Otherwise it's their chore after the repairs, fires and lights, ahead of the flour (`FindDeliveryHelpWork`, `CityWorkOrders.MostBehind`). The claims on the Deliver orders keep them and the cook from carrying the same food or mead at once
- While one of them is at work, the Baker leaves the end of work and urgent orders to them and delivers only when a source chest fills (`DeliveryHelper`). The Chef leaves them every delivery, at any hour while the city has its own Maintenance Worker (`CityDeliveries.HandsOver`). The test log counts each game hour a cook leaves an item this way (`Delivery hours a cook left to a helper`)
- The Jarl delivers the Chef's or Baker's food in place of idling, while they've spent less of the day's work time delivering than idling (`FindJarlDelivery`, `CityIdleShare`). A trip goes to the 3 buildings most in need (`CityDeliveries.ShortTrip`). They don't count as a helper, so the cooks leave nothing to them
- The Jarl keeps the food of a trip their own work broke into, and goes on with it afterward (`PauseJarlDelivery`). Every other trip counts what they're bringing, whichever player's game runs it (`JarlBrings`)

## Taking From Other Vikings

When no usable chest holds an ingredient, a cook, a meal maker, a viking filling a windmill or a viking feeding the hens takes it from the nearest viking of the city who carries it (`HandOver`):
- Farmers, Farm Guards and anyone on a farm job give only what they carry beyond what the fields still take (`HandOverSpare`, `KeepsForFields`). Each keeps the whole city's planting need, so several farmers together keep more than one set
- Anyone else gives all their loot, except while cooking, making a meal or delivering. The Chef, Baker and Brewer never give (`GivesLoot`)
- A viking another game runs is read from the inventory saved on its ZDO, looked at every 5s (`LookAtCarriers`). It's asked by RPC, and its game decides how much to give (`RPC_HandOver`, `RPC_Handed`)
- A cook making a meal while its food cooks keeps to the chests by its stations, and takes from no one
- What other vikings carry counts with the chests toward the planting hold-back, the meal batch size, the windmill load and the hen feed (`CarriedByOthers`)

## Eating

### When a Viking Eats

A viking eats when it picks a job, or at any time in a raid or while farming late:
- **Waking up:** a carried food of its own, then one from a chest, then it restocks its pack (`WakeUpJob`)
- **Free time and between jobs:** once a food is 60% worn off (`FindEatWork`)
- **Dusk and night:** topping up to last until dawn (`FindNightEatWork`)
- **Farming late:** a Farmer or Farm Guard stops for a carried food, and goes to a chest when wounded or when its foods won't last until dawn (`EatWhileLate`)
- **In a raid:** a carried food of its own once one is 60% worn off, even in a fight (`UpdateRaidEating`), and wounded, from a chest too (`RaidJob`)
- **On watch:** only when a fight or an alarm cut its wake-up short. It eats a carried food, and goes to a chest only when wounded or out of food (`WatchWakeUpEat`)

Nothing else checks hunger partway through a job. The periodic look for work during a job (`Live`) only reaches eating for Idle, Stroll, Pet, Lookout and shop jobs.

### Where From

- A viking eats from its home's chests first, then from any usable chest within its profession's range (`FoodChestFor`)
- Those on the PC diet eat the Dvergr foods first whatever the food level, then their weakest food, or their strongest while food is low (`CityFood.KeepUpOrder`). The food they carry goes in the same order, and so does what they pack for a quest that doesn't fight. What they eat on the road out of your reach is always the weakest after the Dvergr foods
- With three foods eaten, a stronger food, like a Dvergr one, can take the place of one that's 60% worn off (`VikingFood.Fits`)
- A viking on the NPC diet leaves onion soup to those on the PC diet while food is low, and everything when no PC food is left, cloudberries included (`CityLeavesFood`)
- A wounded viking eats anything that's food but what the fields hold back, with no diet check, putting stamina food first when it has none yet (`FoodIn`)

### Restocking

- On waking, a viking takes enough of each diet food from its home for a day, plus 2 healing meads, medium or in a harbor major, and a medium stamina mead (`RestockJob`)
- It takes nothing when its pack is full

### Providers

The village providers rule (6 foods per viking) doesn't apply to cities (`IsProvider`).

## Where the Rules Break Their Spirit

Each entry gives:
- the rule and what it's for
- what the code does
- what it did in testlog-34

Marked **(guess)** where the code reading doesn't settle the effect, **Fixed** where the code follows the rule, and **Settled** where the rule in PLAINS_CITIES.md is what the code does. Entries keep their numbers.

### Planting Stock

1. **Fixed: the onion hold-back asked the chests for onions the farmers already carry.** What the farmers carry now counts with the chests (`CarriedByOthers`), and a cook short of onions takes them from a farmer's spare (see [Taking From Other Vikings](#taking-from-other-vikings)). The rule: keep enough onions to plant the empty spots. The code counted every empty spot's planting cost but only the onions in usable chests. The farmers set out with seeds for every empty spot and keep their harvest in their packs, so the chests must hold a second full set. testlog-34: "the fields hold back 321 Onion ..., the chests hold 39" with 1,709 onions in the city (`testlog-34.log`, day 43 10:48). The Chef made no onion soup 110 times. The fields harvested 7,590 onions and planted 1,867

2. **Fixed: every farmer took seeds for the whole city.** Each Farmer and Farm Guard sizes its take on its home farm's empty spots, shared evenly by the vikings planting there, takes from that farm's Farmhouse first, and only goes to the other farm once its own has nothing left (`PlanReady`, `FetchMore`, `SeedShare`). What they carry past what the spots take counts as coming back to the chests, so the harvest doesn't fill its room (`AddComingBack`). The rule: set out with what the day's work takes. The code sized each worker's take on every empty spot on both farms, and up to 16 work at once. The chests drain into packs, which feeds entry 1, and other farmers find no chest holds what they need. testlog-34: Hildigunn died carrying 425 Onion and 787 Onion Seeds, her pack full. Farm Guard Grima found "329 take Onion" and planted nothing in 807s (`testlog-34.log`, day 45 15:00). Farmers still don't take from each other, so a farmer finding the chests empty still plants nothing

3. **A chest a player has open disappears from every count.** `UsableChests` drops a chest a player or another game has open. For as long as they hold it:
   - the Farmhouse onion chest hides its onions from the Chef's hold-back and the farmers
   - Bakery:1 hides the flour from the Baker
   - a source chest's room reads as unlimited

   testlog-34 ran before vikings shared chests, so any viking at a chest hid it this way. Now another viking at a chest no longer does

4. **Fixed: the hold-back covered every quarter while behind.** In testlog-34 a city fell behind once any spot outside today's quarter was empty, and then worked every quarter. testlog-34 fell behind on day 29 and never caught up, so the hold-back grew from 118 to 366 onions. Now every empty spot is planted the same day. The hold-back covers every spot of the fields, whatever is growing on it, so it stays the same however many are empty (`CountReserve`)

5. **Fixed: the city couldn't catch up.** While behind, every quarter's ripe crops were harvested too, which left more spots empty. The barley harvested beside today's quarter while food was low wasn't replanted, which put the city behind. Now harvests keep to today's quarter, but for that barley, and every harvested spot is replanted at once (`QueueReplant`). Seed spots still need onions from usable chests, which entries 1-3 can keep empty

6. **The barley hold-back stops the grinding.** Partly fixed: a city short of the hold-back by 50 or more buys the rest at a Plains village on a Buy barley quest, as far as its coins go (see [How the City Judges "Enough"](#how-the-city-judges-enough)). Grinding nothing below the hold-back is PLAINS_CITIES.md's rule, so the windmills still stand idle until the barley is back above a full replanting (`FindMillWork`). testlog-37 ran out of barley to replant with when the hold-back counted only the empty spots. testlog-34: on days 33 and 35 the Baker had no work for three quarters of its time, with no flour and the windmills nearly empty (`testlog-34.log`, day 33 10:09) **(guess at how much this caused)**

7. **A spot growing on untilled ground is charged its full planting cost** in what a farmer sets out with, though it only needs tilling (`PlanSpots`, `FetchMore`). Small in testlog-34

### Flour

8. **The Baker only works the windmills when flour is nearly gone.** Partly fixed: the Maintenance Worker now empties the windmills and brings the flour in once one holds half a windmill, or a farm's hold enough for a bread dough while Bakery:1 is short (see [Emptying](#emptying)), so the flour chest fills whatever the Baker is doing. Each trip, the Baker's too, goes around all of a farm's windmills. The rule: the Baker grinds barley and carries the flour to the flour chest, until that chest is full. The code goes early only when the chests hold under 10 flour (`BakerShortOfFlour`). Otherwise the mill chore waits until there's no cooking or meal to make, and baking bread from the flour chest keeps the Baker at the oven most of the day. testlog-34: 96 breads not made for want of flour, while the windmills held up to 216 ground

9. **Fixed: half a windmill or nothing.** A trip went only when the load plus the flour inside reached half a windmill, so a windmill holding under 25 flour with no barley to add waited until the game dropped a stack at 50. testlog-34 day 42: the windmills held 139 ground flour while the Bakery held 5 (`testlog-34.log`, 10:15). While Bakery:1 is short, enough for a bread dough between a farm's windmills is now worth a trip, which goes around them all (see [Emptying](#emptying))

10. **The flour run can't see a busy flour chest.** While a player has Bakery:1 open, its room reads as unlimited and the run is skipped (`BakerShortOfFlour`). In testlog-34 a looter at Bakery:1 did the same, which happened whenever looters queued there with flour. Vikings now share the chest, so only a player holding it skips the run

11. **The flour the windmills drop is left to a few vikings.** Partly fixed: the Maintenance Worker and the Baker count and pick up the stacks at a windmill's output when they empty it (see [Emptying](#emptying)). The NPC Farmers, Baker and Maintenance Worker now loot on the farms too, though the Farmers and Baker only in their free time (see [Flour on the Ground](#flour-on-the-ground)). In testlog-34, only PC Farm Guards, Hunters, Woodcutters and Foragers looted on the farms. They carried the flour through other jobs, then queued at the one chest that takes it. Solvi picked up 50 at 07:54 on day 41, went to eat, and put it away at 09:34. The Baker missed flour twice in between. Up to 7 looters waited at Bakery:1 at once (`testlog-34.log`, day 41 07:54), and 50 flour lay on the ground from 09:07 to 15:14 on day 42. Looters now share Bakery:1, so there's no queue. One that finds a player holding it puts the flour in another Bakery chest after 20s, and the Maintenance Worker sorts it into Bakery:1 later. The flour still waits for someone to pick it up

12. **Farmers grind without counting the flour already made.** What's wanted is Bakery:1's room less the barley queued (`MillLoad`). Flour inside the windmills, on the ground or carried isn't taken off

### Lox Meat

13. **Fixed: the Baker couldn't reach lox meat.** Bakery:5 now keeps 40 lox meat, enough for two batches of 10 pies, and starts with it. The Maintenance Worker keeps it stocked from Cookhouse:3, and the Chef doesn't cook it (see [The Baker](#the-baker)). It's within 15m of the oven, so the Baker's side meal can make pies. The rule: the Baker has lox meat for pies 10 at a time. In testlog-34 no Bakery chest kept any, so the Baker made pies only from a meal after the oven work ended, which bread kept going all day. testlog-34: pies fell from 275 to 19, and "LoxPie: short of LoxMeat" came up 253 times, while lox meat in the city rose from 40 to 508 **(guess at where those 508 sat)**

14. **Settled: lox meat "needed" counts only raw meat.** PLAINS_CITIES.md has the Hunters stockpile lox meat until there's enough to fill its chest, however much food is made from it. The code does the same: it counts raw lox meat in loaded chests against 640 (`CityFood.LoxMeatShort`), whatever the cooked meat, pies and food level. Hunting and slaughter stop once 640 raw meat sits anywhere, even where the cooks don't reach it

15. **The Chef's regular farm fetch is nearly always onions.** Partly fixed: the fetch goes for lox meat when the onions can't be fetched, as when Cookhouse:0 is full, the farm has none to spare or the Maintenance Worker holds the onion order (`FindFetchWork`). The Maintenance Worker fetches lox meat too. Onions still come first otherwise. testlog-34 fetched 1,395 onions and no lox meat. Little lox meat sits in Farmhouse:9 anyway, so the effect is small **(guess)**

16. **One hunt at a time.** Partly fixed: every fit Hunter goes on a hunt (`QuestRules.GroupSize`), split between one for lox and one for deer (`CityQuests.HuntParty`). Only one of each can be out, it rests a quarter day after coming home, and it sets out by 14:24. In testlog-34 at most 5 Hunters went, about one hunt a day, around 65 lox meat, while the others did something else

### Cooking

17. **Settled: the cooks' "enough" is only "the source chest is full".** PLAINS_CITIES.md has the cooks stop once their own chests are full, counting what's on its way, whatever the households hold. The code does the same (`CityWorkOrders.MakeRoom`). A cook with more than one meal to make still picks the one that feeds most, not the one the city lacks (`FindMealWork`)

18. **Fixed: the Chef's farm fetch ignored the hold-back.** It moved onions from the Farmhouse into the Cookhouse up to Cookhouse:0's room, so the planting onions left the farm and the farmers walked into the city for them. Now it takes only what the farm can spare past the hold-back (see [The Chef](#the-chef))

19. **Cooked food isn't always put away between rounds.** A cook stows what it carries only in the best chest for it, and only when that's within 15m (`CookJob.StartStow`). Otherwise it carries the food until a Loot job **(guess at how often)**

### Who Works the Fields

20. **Taking up a profession means "a chore right now", not "the city needs it".** Partly fixed: professions the city needs a hunt or forage from are tried first while food is low, then those with work orders open (`CityDayWork.OrdersFirst`). The first with any chore at that moment is still kept for the day (`FindDayWork`), and Maintenance Worker always finds chests to sort. testlog-34 was behind on planting all run, so Farmer always had a chore. The Woodcutters farmed every day and never chopped, and wood fell from 450 to 227

21. **A Hunter hardly ever hunts at home, so it nearly always takes up something else**, whether lox meat is needed or not. Partly fixed: hunt quests go ahead of others while food is low, and when it's very low Adventurers take up Hunter to join them. Nobody took up Hunter in testlog-34

22. **Fixed: Adventurers kept going on quests while food was very low.** They tried Hunter, then Farmer, but Hunter hardly ever finds a chore. They now take up Hunter for the city's hunt quests when it's shortest of lox meat, or Farmer when it's shortest of onions or barley, and go only on that profession's quests, or along to buy barley or trade for meals. One picked for another quest before taking up either still goes on it

23. **Settled: Farmers work whatever the food level.** PLAINS_CITIES.md has them harvest the day's quarter however much food the city has, and the code does

24. **A crop is left standing when no single chest has room for it.** It's harvested while one chest has room for the viking's carried stack plus the pick (`Harvests`, `AnyHasRoom`). Harvesting however full the meal chests are is PLAINS_CITIES.md's rule (entry 23), so this check is what's left. A farmer carrying more onions than the roomiest onion chest can take stops harvesting onions, even with room spread over other chests

25. **Fixed: slaughter came before the fields.** A Farmer's chores put slaughter and the windmills ahead of tending the fields. Lox meat is "needed" nearly always (entry 14), so the first free Farmer often slaughtered first, against "harvesting happens as early in the day as it can". The fields now come ahead of loot, slaughter and the windmills for Farmers and Farm Guards (see [Who Farms](#who-farms)). Taking up Farmer for the day keeps the old order

26. **Settled: Farm Guards start an hour after the Farmers.** PLAINS_CITIES.md has them work 7:00-17:00, and so does the code (`CitySchedule`)

27. **Fixed: those who took up Farmer took the keepers' and the Weaver's tools.** Only cultivators were held back, and from everyone but the Weaver, so in testlog-37 Farmers and Farm Guards reached empty tool chests, and Farmers missed scythes. Each Farmhouse now keeps a third scythe, and everyone but the Farmers, Farm Guards and Weaver takes only the extra scythe and cultivator of each Farmhouse. With 10-12 Vikings taking up Farmer a day, most still harvest by hand or plant nothing. That's the rule working as meant, since 2 of each tool are left to them. testlog-34: 165 farm jobs planted nothing for want of a cultivator, and 187 harvests were by hand for want of a scythe

28. **Fixed: flax didn't come last.** Harvests in today's quarter went by distance, flax included. Now everyone but the Weaver leaves a farm's flax until its onions and barley have nothing left for them, and doesn't work late for it (`CityFieldWork`). It still comes ahead of slaughter and the windmills, since what's missed waits 4 days for its next turn. The Weaver usually harvests the flax before the Farmers reach it

### Eating

29. **The Watch doesn't eat on duty.** Partly fixed: they eat carried food in a raid (`UpdateRaidEating`), and before taking their post when their wake-up was cut short (`WatchWakeUpEat`). Otherwise the watch post is picked before every eating path (`FindWatchPost`), and the periodic look never lets a WatchPost job eat. 24 of the 45 PCs are Watch, on duty 12 hours

30. **The afternoon watch has no wake-up.** Its schedule is sleep 0-8, free 8-12, work 12-24 (`CitySchedule`). It never gets the wake-up meal or restock, and can only eat in 8:00-12:00. testlog-34: Embla the Quiet had 74 health at 09:50 on day 43 and 37 at 18:57, with only bread left. She died at 04:31 on day 44 with 25 max health and nothing eaten (`testlog-34.log`)

31. **A wounded viking eats the kitchens' ingredients and other diets' food.** The diet check only applies to topping up (`FoodIn`). Only what the fields hold back is left alone. A wounded PC goes for bread, an NPC food. testlog-34 vikings ate 58 cloudberries, 44 onions, 34 honey and 10 yellow mushrooms from the chests, all ingredients the kitchens or the Brewer needed. The food then fills one of the 3 places for its whole time, so a diet food can't be eaten until it wears off

32. **The food level pools everything** (`CityFood.CountFood`). It counts bread toward PCs and pies toward NPCs. With pies gone, a PC's third food place stays empty while the level reads 900 meals **(guess that this caused most of the 192 meals gone without)**

33. **The food level counts only the vikings loaded.** Vikings on quests and the dead waiting to come back drop out (`CityFood.CountFood`). Day 43 read "enough, 3.1 days for 35 PC and 11 NPC" with 62 in the city. Day 44 read "enough, 3.5 days" because 18 had died. Everything that goes by the level turns on and off as quests come and go. Low has no margin, so it flips at exactly 3 days (`CityFood.LevelFor`)

34. **The food level ignores the world's food rate.** It uses the food's own burn time (`CityFood.BurnTime`), as do restocks and deliveries. The vikings' eating uses the world's rate (`VikingFood.Lasts`)

35. **A full pack means no restock.** A farmer whose pack is full of seeds takes no food on waking (`TakeRestock`). Hildigunn left on a quest that way and died with nothing eaten (`testlog-34.log`, day 44 04:12) **(guess that the full pack was why)**

36. **Long jobs don't stop for food.** Partly fixed: Farmers and Farm Guards farming late stop to eat (`EatWhileLate`), and everyone eats carried food in a raid. By day, Farm jobs don't stop, and Cook and Meal jobs and the Tavernkeepers' evening shift never do

37. **Deliveries move little.** Partly fixed: the Maintenance Worker delivers for the cooks, a household out of a food gets it at once, and a trip takes everything with a Deliver order open (see [Deliveries](#deliveries)). In testlog-34 there were 32 delivery trips in 18 days, 29 of them at the end of work. The Baker delivered on 3 days. Most vikings ate from the Cookhouse and Bakery chests once home had nothing **(guess at why so few)**

38. **Settled: NPC Foragers put the PC Vikings first too.** PLAINS_CITIES.md asks it of all NPC Vikings but the Farmers, and the code has everyone on the NPC diet do it (`CityLeavesFood`)

### Buying

39. **Fixed: the reserve bought a stack of bread.** The Merchant bought whole stacks, bread first. On day 42, with food very low and 552 coins, it bought 20 bread for 500 and couldn't afford cooked lox meat, which is cheaper and in the PC diet (`testlog-34.log`, 12:12). A trader now gives the city its food while food is low, and the Merchant buys the cheapest meal first from players (`CityBuying.FoodBuys`)

40. **Fixed: most traders sold no city meals.** The Merchant only bought the three meals, which only Plains and Mountains traders carry. On day 38, with food low, a Meadows trader came and the Merchant bought resin, arrows and wood (`testlog-34.log`, 10:27). Every trader now gives the city all their food while food is low, and the Merchant also goes to trade for meals (see [Buying Food](#buying-food))

41. **Fixed: coins past the reserve went on stock the city should sell.** The Merchant topped up any chest that keeps an item by name, the Shop's treasure chest included. It bought Surtling Cores 3 times, which PLAINS_CITIES.md says are sold to the trader. The treasury sat near 500 all run, so food could only be bought with the reserve. The Merchant now never buys what the treasure chests keep, and sells the trader its surtling cores past 5 (`CityTraderDeal.LootStock`)

42. **Fixed: a city never traded for food on a quest.** Food could only be bought when a trader happened to come. A city low on food now sends its Merchant to trade for meals (see [Trading at a Village](#trading-at-a-village))

43. **Settled: the city spends its food reserve on Dvergr foods while food is fine** (`CityEnvoyTrade.Purchases`). CITIES.md lists them as one of the reserve's uses. While food is low, the Dvergr give the city these foods and it buys none (see [The Dvergr Envoy](#the-dvergr-envoy))

44. **Fixed: day 41, food very low, a Mountains trader in town, no onion soup bought.** The Merchant had 654 coins and bought Surtling Cores and wolf pelts (`testlog-34.log`, 09:40). Why wasn't traced. A trader now gives its food while food is low, and the Merchant then buys only what the cooks make food from (`CityBuying.BuysWhileLow`)
