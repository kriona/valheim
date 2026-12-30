# City Planner

The planner decides what a city needs done, and each Viking decides how to do their part. A ✅ marks what's built.

## Why

Each Viking picks their own jobs. The planner gives them all one count of what the city has, and says in one place what it needs first.

Jobs that meet also have their own rules:

- Chest sharing, and a busy chest left for another in the same building
- The planting hold-back counting what Farmers carry
- The Chef's farm fetch leaving the planting onions
- Hand-overs between Vikings, by RPC across games
- The Baker keeping back the feasts' cloudberries from deliveries
- The forage room and the Merchant's buying leaving out the households' chests
- Work claims, so two Vikings don't take the same work

Work claims are kept only among the Vikings one game runs (`ClaimWork`, `Life\VillageLifeClaims.cs`). With two players in a city, two Vikings run by different games can take the same work. A work claim lasts only while the job it was made for runs. The deliveries, the farm fetches and the Bakery's lox meat go by the claims on their orders instead (see [Taking an Order](#taking-an-order)), which hold across every game, so a chest someone else claimed for other work doesn't hold them up.

## What Stays With Each Viking

Each Viking's AI keeps everything that depends on where it is and what's around it:

- Moving, doors, gates, running and getting unstuck
- Fighting, fleeing and raids
- Eating, sleeping, resting and keeping warm
- Free time, the tavern, celebrations and talk
- How a piece of work is done - walking to a chest, cooking at a station, harvesting a field

The planner never moves a Viking or picks their next step.

## The Ledger

✅ The ledger is the city's count of what it has (`Cities\CityLedger.cs`, counted by `VillageLife.CountLedger`). The game that owns the city's anchor counts it every 5 seconds while the city is loaded (`Village.IsOwner`).

It counts:

- Each item in the city's chests, apart from the chests food is delivered to, whose items are counted on their own as the households'
- What each city Viking carries, read from the inventory saved on their ZDO for Vikings other games run (`CarriedBy`)
- What lies on the ground inside the city and in Vikings' tombstones there
- What's on the way: what the city's quests are for and what a trip to a trader buys, and once a quest has set out, what its Vikings and the cart bring home
- The Chef's and Baker's food under way in the city: the bread dough and unbaked pies as what they bake into, and the food on the stations, carried to be put away or lying about. Raw meat and flour aren't counted, nor is food being delivered, in a tombstone or lying where the Vikings have given up on getting to it (`CityFood.CountUnderWay`)
- The meads under way in the city: those its mead bases and the Brewery's fermenters will make, and those carried to be put away or lying about. The meads Vikings carry to drink are left out (`CityBrewing.CountUnderWay`)
- The hold-backs: what the fields take to plant and the Bakery's cloudberries
- How much of each foraged plant and of wood its chests keep, how much deer meat its Hunters keep it stocked with, and how much lox meat it's short
- What the orders are worked out from: the room for each food and mead, how far each household is below 3 days of each for those who live there, what the farm can spare, the lox meat the Bakery is short of and the spots to plant
- The food level, with its meals, days and PC and NPC Vikings (see `CityFood.Of`)
- The servings of its feasts, and by them and its spice, the diet it's on (see [CITYFOOD.md](CITYFOOD.md#the-chain-at-a-glance))

It's written to the anchor's ZDO, so every game reads the same counts. It's written when its counts change, and at least every 20 seconds. A game reads its own count when the anchor's is missing or more than a minute old.

These go by the ledger:

- The food level
- What those on the PC Vikings' diet eat, a feast or cooked deer meat
- The [work orders](#work-orders)
- Whether the Hunters are needed for lox or deer meat, and how they split between the two, and the [quests](#quests) for food and wood
- The cloudberries the deliveries and the Brewer leave in the Bakery
- How many meals the Merchant buys from players (`CityWorkOrders.MealsToBuy`)
- Whether there's food for a Harvest Festival (`CityFestival.HasFood`)

A Viking still looks in the chests for what a job takes: a meal's ingredients, or what a delivery, fetch or stocking run carries and has room for. The jobs that leave the fields their planting read it from the fields (`FieldHeld`).

## Work Orders

✅ The planner turns the ledger into work orders (`Cities\CityWorkOrders.cs`). An order says what to do and how much:

| Kind | Example | Taken by | Urgent |
| --- | --- | --- | --- |
| Make | Bake 20 bread | Chef, Baker or Brewer | While food is low, but never the Brewer's meads |
| Deliver | Take 40 cloudberries to the households | The item's deliverer, helped by the Maintenance Worker for the Chef or Baker further behind, and by the Jarl in their idle time | While a household has none |
| Fetch | Bring 50 onions from the Farmhouse to the Cookhouse | Chef or Maintenance Worker | Never |
| Stock | Bring 40 lox meat from the Cookhouse to the Bakery | Maintenance Worker | Never |
| Farm | Plant 30 spots of the fields | Farmers | While food is low |

Each order has:

- The profession that takes it
- An amount:
  - Make: the room in the food's or mead's chest, less what's on the way and under way in the city. The cooks and the Brewer stock each food and mead until its chest is full, however many days of it the city has. On the feast diet, cooked deer meat stops at the emergency stockpile (see [The Chain at a Glance](CITYFOOD.md#the-chain-at-a-glance) in CITYFOOD.md)
  - Deliver: what the households lack, up to what the chests it comes from hold past what they keep back
  - Fetch: the Cookhouse's room, up to what the farm's chests can spare past the planting. What the city's Vikings carry counts toward the planting
  - Stock: what the Bakery is short of, up to what the Cookhouse holds
  - Farm: the spots that need planting
- Whether it's urgent, which puts it first

Orders come from the ledger. They're not a queue that builds up. Every game works them out from the same ledger, so every game sees the same orders. An order whose need is gone disappears. A lost message or a Viking who died can't leave the city stuck, since the next count puts things right.

### Taking an Order

Each Viking still does the work with its own jobs, like delivering or cooking. The orders say:

- When the Chef or Baker works late: while food is low, they have a Make order open and there's kitchen work they can do (`CityLateWork.KitchenWorkLeft`)
- What the Chef or Baker makes, and how much: only a food with its Make order open, a batch of a meal no bigger than the order (`CityWorkOrders.MakeRoom`). The dough and unbaked pies already made, which the order has counted, are still baked while the chest has room for them (`CityWorkOrders.CookRoom`)
- Which mead bases the Brewer makes: only those of a mead whose Make order asks for at least the 6 meads a base makes (`CityBrewing.BaseWanted`)
- Which professions a Viking takes up for the day: those with orders open come first, after a Hunter or Forager the city's quests need while food is low (`CityDayWork.OrdersFirst` and `CityNeeds.QuestWork`). While food is very low, an Adventurer tries only Hunter and Farmer, Farmer first when the city is shorter of onions or barley than of lox or deer meat (`CityNeeds.FarmFirst`)
- When a delivery can't wait for the end of work: an urgent Deliver order sends the deliverer out. The Baker leaves theirs to the Maintenance Worker while one is at work, and the Chef while the city has one
- When the Maintenance Worker delivers ahead of loot and repairs: with an urgent Deliver order, or a cook's Deliver orders adding up to 100 or more (`CityDeliveries.ComesFirst`)
- Who makes a run: a Viking claims the Fetch or Stock order before it sets out, and it's the only claim the run needs
- Who carries each food or mead: a delivery trip claims the Deliver order of each item it takes, and leaves out an item someone else holds. It gives each back once that item's last chest has had its delivery. The Jarl gives each back as soon as they've picked the item up, and the other trips leave out what they're bringing (`VillageLife.JarlBrings`)

Make and Farm orders aren't claimed.

A Viking run by the anchor's game claims an order directly (`Cities\CityOrderClaims.cs`). A Viking run by another game asks the anchor's game by RPC, and takes the order on a later look once its claim shows on the anchor. Claims are kept on the anchor's ZDO, so they hold across every game. A Viking renews its claim every 10 seconds while its run goes on, even after the run has taken what the order counted. The claim is written again only once it's past half its time. A Viking gives its claim back as its run ends, the same way, and every claim it holds as it dies. A claim it never gives back, like one whose message was lost, lasts 2 minutes.

What the Jarl is bringing is noted on their own ZDO instead, so every game leaves it out (`Cities\CityJarlTrip.cs`). The note lists each chest's position, the food and how many. The game running the Jarl writes it as the trip starts, while the Jarl still holds the claims, and again as each chest gets its delivery. It's renewed like a claim, and cleared as the trip ends or the Jarl dies. If another player's game takes over the Jarl partway, it clears the note and the Jarl puts the food back.

### What Goes Without an Order

- Tapping the fermenters, and setting them with the mead bases already made, which the Make orders have counted. The base set is the one whose mead has the largest share of its place in the chest left to fill, and only with room for all 6 meads (`CityBrewing.BrewNext`)
- The deliveries a household isn't out of, which go out in the last hour and a half of work or once the chest they come from fills (`CityDeliveries.Due`). They still claim their Deliver orders
- The backup food, which goes along on the Chef's deliveries while food is low (`CityDeliveries.CarriesBackup`)
- The Maintenance Worker's flour runs, the shops' wood and sorting the chests (`FindFlourWork` and `FindSortWork`)
- The Woodcutters stocking the shops' wood (`FindWoodcutterShopWork`)
- The Farmers' work in the fields, working late included, which goes by the fields themselves

## Quests

The planner tells the city's quests what it needs, and the quest code runs them. The quest code is shared with every village, and it picks the city's quests on the anchor's game (`VillageQuests.Choose`).

### What the Planner Owns

- ✅ **The needs and their sizes.** The hunts and forages go by the ledger (`CityNeeds.Hunt`, `CityNeeds.HuntDeer` and `CityNeeds.Forage`, read by `CityGatherChoice`), and so do the trips for wood (`CityNeeds.WantsWood`, read by `CityWoodChoice`) and the trips for barley and meals (`BarleyChoice` and `MealsChoice`). The rest, like the fireworks and capes, count the city themselves
- ✅ **What's on the way.** The hunts, forages and trips for barley and meals count what quests are already bringing home. A second quest of the same kind for the same thing goes only when what's on the way leaves the city short (`SecondPartyChoice`, by the rules in `SecondParties`). A trip for barley and one for meals are never out at once, as they share the Merchant (`FoodTrips`)
- ✅ **One priority list.** The Merchant's trip for spice comes first while the city is short of it (`SpiceChoice`). The Adventurers' raid for the spice's coins comes next, while the city has less than it keeps for spice (`SpiceCoinsChoice`). Then come the trips for barley, and for meals while food is low, then the fireworks, keeping warm, and the hunts and forages. While food is low (`CityNeeds.FoodFirst`), the hunts and forages come ahead of all but the spice and its coins. Stockpiling spice comes near the last, before tar. Wood comes after them while it's low (`CityNeeds.WoodLow`), and otherwise last, after the city's goal and every other quest. A harbor's mine raid for royal jelly or blood clots comes right before the goal while it's low on either, and otherwise after what its crafters keep (`MineChoice`)
- ✅ **Who can be spared.** A Viking holding the claim on an open order stays home from quests, and so does one who took up a profession for the day that has an urgent order (`CityWorkOrders.KeepsHome`). Only a claim keeps one home from a raid for the spice's coins

### What the Quest Code Keeps

- Turning a need into a quest of a kind and a destination (`ResourceBook`)
- Picking who goes, the food and gear they pack, travel, the off-screen simulation and coming home
- Every other village's quests

## Logging

- ✅ A `Plan:` part in each city's snapshot, with each order open, its amount and who holds its claim
- ✅ How the anchor's ledger differs from each other game's own count (`City ledger differences from this game's own count, by what`)
- ✅ The runs found with no order open, and the claims not held, refused and lost partway through a run, by order, in the totals
- ✅ The delivery trips, by what sent them out, like a household out of something (`Delivery trips, by why`)
- ✅ The food the Jarl delivers, what broke into their trips, and why an idle Jarl made none (`Jarl's idle looks with no delivery, by why`)
- ✅ Each order's amount wanted against the amount done by the end of the day, in the daily summary (`Orders day`, from `Debug\CityOrderLog.cs`), with its profession, how many times it opened and closed, the longest it stayed open, whether it was open as its profession's work ended and how long it has been open if it still is
- ✅ The order a Viking is working on, in their debug hover text (`DescribeOrders`), and every order of a city, listed by `vv_cityorders` (see [COMMANDS.md](COMMANDS.md#villages))

## Open Questions

- How often the ledger is counted - every 5 seconds, until a test run shows its cost
- Whether a Viking run by another game may start an order before its claim is answered, and give it back if the claim is refused - for now it waits
