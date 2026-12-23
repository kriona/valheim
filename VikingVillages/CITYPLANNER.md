# City Planner

A design for a city-level planner. It decides what the city needs done, and each Viking decides how to do their part. A ✅ marks what's built.

## Why

A city's Vikings each work out the city's needs on their own. Every Viking that picks a job scans the chests, counts what other Vikings carry and checks the hold-backs. Two Vikings can come to different answers, and the same scan runs once for each of them.

Coordinating them has taken a rule for each pair of jobs that meet:

- Chest sharing, and a busy chest left for another in the same building
- The planting hold-back counting what Farmers carry
- The Chef's farm fetch leaving the planting onions
- Hand-overs between Vikings, by RPC across games
- The Baker keeping back the lox meat pies' cloudberries from deliveries
- The forage room and the Merchant's buying leaving out the households' chests
- Work claims, so two Vikings don't take the same work

Work claims are kept only among the Vikings one game runs (`ClaimWork`, `Life\VillageLifeClaims.cs`). With two players in a city, two Vikings run by different games can take the same work. A work claim lasts only while the job it was made for runs. The deliveries, the farm fetches and the Bakery's lox meat go by the claims on their orders instead (see [Taking an Order](#taking-an-order)), which hold across every game, so a chest someone else claimed for other work doesn't hold them up.

Each Viking's priorities also follow from its own job order. The city can't say "food is low, so the kitchens' work comes first" in one place.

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
- What each city Viking carries, read from the inventory saved on their ZDO for Vikings other games run (as `LookAtCarriers` does)
- What lies on the ground inside the city
- What's on the way: what the city's quests are for and what a trip to a trader buys, and once a quest has set out, what its Vikings and the cart bring home
- The hold-backs: the fields' planting and the Bakery's cloudberries, which the deliveries and the Brewer go by. The lox meat the Bakery keeps is counted by how much its chest is short of, for the Stock order
- How much of each foraged plant its chests keep, and how much lox meat it's short
- The food level, with its meals, days and PC and NPC Vikings (see `CityFood.Of`)

It's written to the anchor's ZDO, so every game reads the same counts. It's written when its counts change, and at least every 20 seconds. A game reads its own count when the anchor's is missing or more than a minute old. The Smith's orders already live on a ZDO this way (`CityOrders`).

The food level, the Foragers' room and whether the city needs lox meat read the ledger. The rest of the rules that read the city's counts move to it as their orders are built. Each Viking stops scanning every chest for itself.

Who lives in each building is left for the orders that need it.

## Work Orders

✅ The planner turns the ledger into work orders (`Cities\CityWorkOrders.cs`). An order says what to do and how much:

| Kind | Example | Taken by | Urgent |
| --- | --- | --- | --- |
| Make | Bake 20 bread | Chef, Baker or Brewer | While food is low, but never the Brewer's meads |
| Deliver | Take 40 cloudberries to the households | The item's deliverer, helped by the Maintenance Worker for the Chef or Baker further behind | While a household has none |
| Fetch | Bring 50 onions from the Farmhouse to the Cookhouse | Chef or Maintenance Worker | Never |
| Stock | Bring 40 lox meat from the Cookhouse to the Bakery | Maintenance Worker | Never |
| Farm | Plant 30 spots of the fields | Farmers | While food is low |
| Buy | Buy 80 meals from a trader | Merchant | While food is very low |

Each order has:

- The profession that takes it
- An amount: a Make order fills its chest less what's on the way, a Deliver order is what the households lack up to what its chests hold, a Fetch order is what the farm's chests can spare past the planting, counting what the city's Vikings carry toward the planting, a Stock order is what the stores hold, and a Buy order is the meals that bring the city back to 3 days, less those on the way
- Whether it's urgent, which puts it first

Orders come from the ledger. They're not a queue that builds up. Every game works them out from the same ledger, so every game sees the same orders. An order whose need is gone disappears, and its claim runs out. A lost message or a Viking who died can't leave the city stuck, since the next count puts things right.

### Taking an Order

Each Viking still does the work with its own jobs, like delivering or cooking. The orders say:

- When a cook works late: while food is low and it has a Make order open
- What a cook makes, and how much: only a food with its Make order open, a batch no bigger than the order
- Which professions a Viking takes up for the day: those with orders open come first, after a Hunter or Forager the city's quests need (see [Quests](#quests))
- When a delivery can't wait for the end of work: an urgent Deliver order sends the deliverer out
- Who makes a run: a Viking claims the Fetch or Stock order before it sets out, and it's the only claim the run needs
- Who carries each food or mead: a delivery trip claims the Deliver order of each item it takes, and leaves out an item someone else holds. It gives each back once that item's last chest has had its delivery
- How many meals the Merchant buys from a trader: the Buy order's amount, the cheapest a meal first

A Viking run by the anchor's game claims an order directly (`Cities\CityOrderClaims.cs`). A Viking run by another game asks the anchor's game by RPC, and takes the order on a later look once its claim shows on the anchor. Claims are kept on the anchor's ZDO, so they hold across every game. A Viking renews its claim every 10 seconds while its run goes on, even after the run has taken what the order counted. The claim is written again only once it's past half its time. A Viking gives its claim back as its run ends, the same way, and every claim it holds as it dies. A claim it never gives back, like one whose message was lost, lasts 2 minutes.

An order counts what's on the way. A Make order for bread is smaller while bread is coming home from a trader.

The cooks make their food only while its Make order is open, and make a batch of a meal no bigger than the order (`CityWorkOrders.MakeRoom`). The order is sized by the room in the food's chest less what's on the way, so the cooks stockpile each food until its chest is full, however many days of meals the city has.

## Quests

The planner tells the city's quests what it needs, and the quest code runs them. The quest code is shared with every village, and it already picks the city's quests on the anchor's game (`VillageQuests.Choose`).

### What the Planner Owns

- ✅ **The needs and their sizes.** The hunts and forages go by the ledger (`CityNeeds.Hunt` and `CityNeeds.Forage`, read by `CityGatherChoice`). The fireworks and capes checks still count the city themselves
- ✅ **What's on the way.** The hunts and forages count what quests are already bringing home. A quest of the same kind for the same thing never goes out twice (`Plan`)
- ✅ **One priority list.** While food is low (`CityNeeds.FoodFirst`), the hunts and forages come ahead of the fireworks and keeping warm, and Hunter and Forager come first among the professions a Viking takes up for the day (`CityNeeds.QuestWork`)
- ✅ **Who can be spared.** A Viking holding the claim on an open order stays home from quests, and so does one who took up a profession for the day that has an urgent order (`CityWorkOrders.KeepsHome`)

### What the Quest Code Keeps

- Turning a need into a quest of a kind and a destination (`ResourceBook`)
- Picking who goes, the food and gear they pack, travel, the off-screen simulation and coming home
- Every village's quests, which go on as they do now

## What Moves Into Orders

| Today | Becomes |
| --- | --- |
| The Chef and Baker cook until their chests are full (`SourceRoom`) | ✅ Make orders, sized by their chests' room less what's on the way |
| Deliveries at the end of a shift or when a source chest fills (`FindDeliveryWork`) | ✅ Deliver orders, one per item, which also send a delivery out at once when a household has none |
| The Baker's pie cloudberries kept back (`CityDeliveries.KeptBack`) | ✅ A hold-back in the ledger |
| The Chef's farm fetch (`FindFetchWork`, `FarmSpare`) | ✅ Fetch orders, net of the planting hold-back |
| The Maintenance Worker's lox meat and flour runs | ✅ Stock orders for the lox meat, with the flour runs left as they are |
| Working late while there's work left (`CityLateWork`) | ✅ A cook working late while the city has a Make order open for them |
| Taking up another profession for the day (`CityDayWork`) | ✅ Trying the professions with orders open first |
| The city's quest checks (`CityGatherChoice`, `FoodChoice`, `CityNeeds.Forage`) | ✅ The planner's needs list for the hunts and forages (see [Quests](#quests)) |
| Guards against a second trip for the same thing, like "unless a trip for them is already out" | ✅ What's on the way, in the ledger, for the hunts and forages |

## Stages

Each stage runs in game and can be tested before the next.

1. ✅ **The ledger.** Count the city on the anchor's game, what's on the way included, and write it to the anchor's ZDO. The existing rules read from it, with no change in what the Vikings do. The test log compares the anchor's ledger with each other game's own count (`City ledger differences from this game's own count, by what`).
2. ✅ **The food chain's orders.** Make, Deliver, Fetch, Stock and Farm orders for the Chef, Baker, Brewer, Maintenance Worker and Farmers, with claims across games. Working late and taking up a profession for the day go by the orders.
3. ✅ **Quests.** The needs list and the shared priority list, read by the city's quest checks, and the planner's say in who can be spared.
4. ✅ **Everything else.** Make orders for the Brewer's meads, and a Buy order for the meals the Merchant buys from a trader while food is low, the cheapest first. The Smith keeps the orders it already has on a ZDO (`CityOrders`), which the Vikings who need gear ask for and claim already.

## Logging

- ✅ A `Plan:` part in each city's snapshot, with each order open, its amount and who holds its claim
- ✅ The runs found with no order open, the claims not held and the claims refused, by order, in the totals
- ✅ The delivery trips sent out by a household out of something (`Delivery trips, by why`)
- ✅ Each order's amount wanted against the amount done by the end of the day, in the daily summary (`Orders day`, from `Debug\CityOrderLog.cs`), with its profession, how many times it opened and closed, the longest it stayed open, whether it was open as its profession's work ended and how long it has been open if it still is
- ✅ The order a Viking is working on, in their debug hover text (`DescribeOrders`), and every order of a city, with who holds its claim, listed by `vv_cityorders` (see [COMMANDS.md](COMMANDS.md#villages))

## Open Questions

- How often the ledger is counted - every 5 seconds, until a test run shows its cost
- Whether a Viking run by another game may start an order before its claim is answered, and give it back if the claim is refused - for now it waits
