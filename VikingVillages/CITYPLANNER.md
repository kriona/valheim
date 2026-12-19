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

Work claims are kept only among the Vikings one game runs (`ClaimWork`, `Life\VillageLifeClaims.cs`). With two players in a city, two Vikings run by different games can take the same work.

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
- The hold-backs: the fields' planting, the Bakery's lox meat and cloudberries
- How much of each foraged plant its chests keep, and how much lox meat it's short
- The food level, with its meals, days and PC and NPC Vikings (see `CityFood.Of`)

It's written to the anchor's ZDO, so every game reads the same counts. It's written when its counts change, and at least every 20 seconds. A game reads its own count when the anchor's is missing or more than a minute old. The Smith's orders already live on a ZDO this way (`CityOrders`).

The food level, the Foragers' room and whether the city needs lox meat read the ledger. The rest of the rules that read the city's counts move to it as their orders are built. Each Viking stops scanning every chest for itself.

Who lives in each building is left for the orders that need it.

## Work Orders

The planner turns the ledger into work orders. An order says what to do and how much:

| Kind | Example |
| --- | --- |
| Make | Bake 20 bread |
| Deliver | Take 40 cloudberries from the Bakery to the west tavern |
| Fetch | Bring 50 onions from the Farmhouse to the Cookhouse |
| Stock | Bring 40 lox meat from the Cookhouse to the Bakery |

Each order has:

- The professions that may take it
- An amount
- A priority, set by the city's needs - while food is low, the kitchens' orders and their deliveries come first
- The Viking who claimed it, if any, and when the claim runs out

Orders come from the ledger each time it's counted. They're not a queue that builds up. An order whose need is gone disappears, and one that's still needed keeps its place and its claim. A lost message or a Viking who died can't leave the city stuck, since the next count puts things right.

### Taking an Order

A Viking looking for work takes the highest-priority open order its profession may take, within the ground its profession reaches (`CityReaches`). It then does the work with the jobs it uses today, like delivering or cooking.

A Viking run by the anchor's game claims an order directly. A Viking run by another game asks the anchor's game by RPC, the way hand-overs work, and waits for the answer before starting. Claims are kept on the anchor's ZDO, so they hold across every game.

An order ends when its amount is done. So a job lasts one order rather than a whole shift, and a Viking checks its food between orders.

An order counts what's on the way. A Make order for bread is smaller while the Merchant's bread is coming with a trader.

## Quests

The planner tells the city's quests what it needs, and the quest code runs them. The quest code is shared with every village, and it already picks the city's quests on the anchor's game (`VillageQuests.Choose`).

### What the Planner Owns

- **The needs and their sizes.** It lists what the city is short of, how many and how urgent - "300 cloudberries, food level low". The city's quest checks read this list instead of counting the city again (`CityGatherChoice`, `FoodChoice`, the fireworks and capes checks, `CityNeeds.Forage`)
- **What's on the way.** A need counts what quests and traders are already bringing. Nothing goes out twice for the same need
- **One priority list.** Quests and the work in the city share it. While food is low, hunting comes ahead of the city's goal and ahead of a Woodcutter's work for the day
- **Who can be spared.** A quest takes Foragers, Hunters and Adventurers from their orders. Before it does, the quest code asks the planner whether the city's open orders still have someone to do them (see `Spared`)

### What the Quest Code Keeps

- Turning a need into a quest of a kind and a destination (`ResourceBook`)
- Picking who goes, the food and gear they pack, travel, the off-screen simulation and coming home
- Every village's quests, which go on as they do now

## What Moves Into Orders

| Today | Becomes |
| --- | --- |
| The Chef and Baker cook until their chests are full (`SourceRoom`) | Make orders, sized by the days of food the city is short |
| Deliveries at the end of a shift or when a source chest fills (`FindDeliveryWork`) | Deliver orders, one per household short of food |
| The Baker's pie cloudberries kept back (`CityDeliveries.KeptBack`) | A hold-back in the ledger |
| The Chef's farm fetch (`FindFetchWork`, `FarmSpare`) | Fetch orders, net of the planting hold-back |
| The Maintenance Worker's lox meat and flour runs | Stock and Fetch orders |
| Working late while there's work left (`CityLateWork`) | Working late while the city has open orders for the profession |
| Taking up another profession for the day (`CityDayWork`) | Taking open orders of a profession the city needs |
| The city's quest checks (`CityGatherChoice`, `FoodChoice`, `CityNeeds.Forage`) | The planner's needs list (see [Quests](#quests)) |
| Guards against a second trip for the same thing, like "unless a trip for them is already out" | What's on the way, in the ledger |

## Stages

Each stage runs in game and can be tested before the next.

1. ✅ **The ledger.** Count the city on the anchor's game, what's on the way included, and write it to the anchor's ZDO. The existing rules read from it, with no change in what the Vikings do. The test log compares the anchor's ledger with each other game's own count (`City ledger differences from this game's own count, by what`).
2. **The food chain's orders.** Make, Deliver, Fetch and Stock orders for the Chef, Baker, Maintenance Worker and Farmers, with claims across games. Working late and taking up a profession for the day go by the orders.
3. **Quests.** The needs list and the shared priority list, read by the city's quest checks, and the planner's say in who can be spared.
4. **Everything else.** The Brewer, the Smith and the Merchant's buying.

## Logging

- A `Plan:` line for each city every snapshot, with the orders open, claimed and done, by kind
- Each order's amount wanted against the amount done by the end of the day, in the daily summary
- Orders whose claim ran out before they were done, by kind and profession, which points at work that doesn't get done

## Open Questions

- How often the ledger is counted - every 5 seconds, until a test run shows its cost
- Whether an order shows in a Viking's debug hover text, and a command lists a city's orders
- Whether a Viking run by another game may start an order before its claim is answered, and give it back if the claim is refused
