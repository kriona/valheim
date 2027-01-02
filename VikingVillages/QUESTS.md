# Viking Villages - Quests

Everything a village's quests do, with the numbers they go by. [LOGIC.md](LOGIC.md#quests) has the short version, and [DIALOG.md](DIALOG.md) what the Vikings say about them.

## How a Quest Is Picked

A village looks for a quest every 10 seconds, on the client that runs it, and goes on the first in its order that it can - [a village's](#a-villages-order) or [a city's](#a-citys-order).

- A village has one quest out at a time, and rests a quarter of a game day after it comes back. One that [grows nothing](#villages-that-grow-nothing) can have two out, at least one of them for food
- A [city](CITIES.md#quests) has as many out as it can spare the Vikings for. Each rests a quarter of a game day after the last of the same quest for the same thing came back, or a tenth of a day for chopping trees for wood
- They set out between waking (about 6 in the morning) and about 2:30 in the afternoon (60% of the way through the day), while no enemy holds them back. A quest picked later waits for the next morning

A city's quest through a portal inside its walls doesn't need the gates, so it can set out from 5:00, once everyone going is up. For one picked before 5:00, they all get up at 5:00 that morning (see [Schedules](CITIES.md#schedules)). One picked later in the morning waits for the last of them to get up at their usual time. One with one of the Watch or a Farm Guard going for their own pockets still waits for 6:00, when the Adventurers who take over from them get up.

Hunting, foraging and chopping trees are always home before night falls at 6 in the evening, doing only as much as the daylight left after the road there and back allows. They wait for the next morning too without daylight enough for the least they're worth going for: 3 prey each, 4 plants each, or finding the trees and a minute of chopping. When their road is so long that even setting out as the Vikings wake leaves too little daylight for that, they go anyway, by day like any quest, and are gone overnight (see [How Long They're Gone](#how-long-theyre-gone)).

A village can only go on a quest when:

- Its biome isn't easier than the quest's or the item's, or enough of its Vikings have [better gear](#quests-beyond-the-villages-biome)
- It has the stations the quest needs
- It can spare the Vikings with 2 left at home. A Viking carrying loot that a chest has room for, like what they just brought home from a quest, isn't fit to go until they've put it away
- For a quest that takes a tool, like chopping trees, one of the Vikings fit to go carries one or the chests hold one

A quest it can't go on now is passed over for the next in the order, so chopping trees with no axe in the village doesn't hold up getting resin, barrel hoops or anything after it.

### Quests Beyond the Village's Biome

Give a village's PC Vikings better gear and it goes on harder quests, so a Meadows village in Plains gear can raid frost caves and hunt fulings.

- A Viking is geared for the biome of the weakest of their chest armor, leg armor and best weapon, but never for less than the biome they came from. Give them all three
- As many as the quest takes need gear for its biome, and 2 more Vikings have to stay home, so a quest for 3 takes a village of 5. A trip to a trader takes only one PC Viking geared for the trader's quest, and an NPC Viking can go along
- Quests for coins need no stations there. Any other quest still does, like a smelter and kiln for mining ore
- Gear or weapons from other mods count by their armor or damage
- Food and plain wood still come from the village's own biome
- A [city](CITIES.md#quests)'s quests go by its own biome only

### Leaving Together

The Vikings on a quest leave together. Each puts away the loot they carry, packs, goes to the spot they leave from and waits there for the rest (see [Leave on a Quest](JOBS.md#leave-on-a-quest) in JOBS.md).

They have 3 minutes to get ready, from when all of them have started packing or 3 minutes after they were called, whichever is sooner. The whole group gets more time when one of them takes the village's cart (a minute) or crafts torches (45 seconds for each, up to 3). When the time runs out:

- The quest is called off if one of them lacks the coins, treasure or tool they're to bring, or has no food at all for a quest that fights, which [Dvergr](LOGIC.md#pc-dvergr) can go without. Those who packed put it all back in the chests, and the village doesn't pick that quest again for a quarter of a game day
- Otherwise they leave, even without all the food and meads they wanted. One who's stuck on the way to the spot leaves from where they are
- One who hasn't started packing, or can't be reached, stays home. The quest is called off when nobody is left to go, or when only those staying home were to bring its coins, treasure or tool

On a quest that [sails from the village](#sailing-from-the-village), each gets on board their boat as soon as they've packed, and the boats wait there for the rest. The group has a minute and a half longer to get ready. When the quest is called off, those on board swim back to the shore. The village's own boat stays where it is, and a new one is broken up.

### Enemies Holding Quests Back

An enemy holds the quests back when it's within 30 meters of the village's edge and is one the Vikings would fight - not an animal that runs from people, a boar that isn't alerted, a leech that hasn't hurt anyone or one out in water too deep to fight it in. One that's after no one holds back the quests of a village without walls only within 10 meters of its edge. Outside the village's walls - or its ground, for a village without walls - one after no one holds them back for 10 minutes at most, so one idling out of reach doesn't hold them for good, but one that comes after someone starts that over.

A [city](CITIES.md#quests)'s quests are held back by an enemy inside its walls, and by those outside only while every gate has one within 30 meters of it. Otherwise they set out by a gate with no enemy within 30 meters of it or 20 meters of the way out to it, and come home the same way (see [Coming Back and Joining](LOGIC.md#coming-back-and-joining) in LOGIC.md). A quest through a portal inside the walls isn't held back by enemies at the gates, only by one inside the walls or a raid. While every gate has an enemy near it, the city passes over the quests that go by the road and picks from those through a portal.

While an enemy holds back a village's quests, its PC Vikings at home go after it (see [Clear the Way for a Quest](JOBS.md#clear-the-way-for-a-quest) in JOBS.md). While one holds back a city's quests, its Adventurers at home and the Vikings picked for a quest still waiting to set out or held at home go after it (see [Wait at the Gate](JOBS.md#wait-at-the-gate) in JOBS.md).

An enemy that would hold a quest back also keeps those still home from leaving once it's setting out:

- Once it's gone, they go on getting ready with the time they had left, or catch up with the others if those have gone
- With no one gone yet, the quest is called off after 90 seconds, or at once with one of the Watch or a Farm Guard on it, and the village picks again when it's safe
- With some gone, those still home when the trip is half over are left behind, and the others come home without them
- Those on board a boat stay home with the rest until the group leaves together, and sail on once it has

### A Village's Order

A village picks the first of these that it can go on. A city goes by [its own order](#a-citys-order), and a village that grows nothing by [its own rules](#villages-that-grow-nothing) in place of 1 to 3.

1. Hunting or foraging, taking turns, when the chests hold less than one food for each Viking, so the wounded have something to heal on
2. Hunting or foraging, taking turns, when the chests hold fewer than three foods for each Viking - leaving out the food in chests out of reach (see [JOBS.md](JOBS.md#get-food)) - and no food's been found around the village for half a day - no food or honey picked, and no prey gone for that drops meat or food, so hunting greylings for resin or picking flint doesn't count - or the chests have been short for half a day in all since the village's last quest for food, even while its Vikings find food around it to keep up with what they eat, that time counting again from each hunt or forage for food or trip to trade for food, and once the chests have stayed stocked for a whole day - or as soon as it runs low when the village can't be left, or when no wild prey is near (see 3), hunting first then. Once a hunt or forage for food has set out and the food is still short, the next turn goes to trading for food at another village (see [Trading for Food](#trading-for-food)), when the village can pay for at least 10 foods and can be left
3. Hunting, or foraging when no one can go hunting, when the chests hold fewer than six foods for each Viking, raw food included, and there's been no wild prey that drops food within 60 meters of the village for an hour. With prey near, its Vikings [hunt](JOBS.md#hunt) that instead
4. Chopping trees when its chests hold less than a quarter of its goal of 50 wood - 12 or less - for as much as it's short of the 50
5. The next step of the village's goal, when that step is a quest - what a destroyed piece takes to build back, ahead of its gear, like fine wood, barrel hoops or a boss's drop for its Eternal Pyre or wisp fountain (see [Boss Drops](#boss-drops)), ore for bronze or iron, tin for a new butcher knife from the Mountains on, core wood, an antler from Eikthyr, with Zombie Apocalypse ectoplasm for lining a weapon with silver, and what gear takes from the creatures and places a quest fights and loots - like ooze and chains from sunken crypts, carapace from seekers, Morgen sinew from putrid holes, flametal ore from charred fortresses, or leather straps and armor molds from the Krigen - and quests that go only for what the gear takes, like hunting bears for their hides, buying Ymir flesh from Haldor, sailing out after Bonemaw serpents for their teeth, raiding the Deep North's ruins for weapon molds or blasting petrified gammeltrolls for gold - and so on. Flint or stone the goal needs is gathered around the village while there's any within 60 meters past its edge. With none left there, the village goes foraging for the flint (see [Foraging](#foraging)), or mining for the stone when it has a pickaxe
6. Chopping trees whenever its chests hold less than its goal of 50 wood - a full stack, as it starts with - for as much as it's short of. Stranded with no axe in its chests or on its Vikings and less wood in its chests than a stone axe takes (5), it goes foraging for wood instead, which brings home at least the wood for one (see [Foraging](#foraging)) - unless it's a Meadows village with wood lying within 60 meters past its edge, whose Vikings stock the chests with it (see [Stock the Chests With Wood](JOBS.md#stock-the-chests-with-wood) in JOBS.md)
7. Mining stone when it's out of stone - fewer than 10 in its chests and none lying loose within 60 meters of it, the way its Vikings gather stone - or as soon as it runs low when the village can't be left
8. Getting resin for its torches when they need it - lights to fuel and none in its chests (see [Lighting](LOGIC.md#lighting) in LOGIC.md) - chopping trees when it's short of its wood goal too, since the trees bring resin home with the wood, and otherwise hunting for 20 resin: greylings in the Meadows, and from the Black Forest on, greylings or greydwarfs, whichever brings home the most, by what each drops on average and who the village can spare. 2 Vikings after greylings bring 16, 2 after greydwarfs 11 and 3 after greydwarfs, from the Plains on, about 17. A [city](CITIES.md#quests) weighs chopping trees against them, each Woodcutter chopping trees with a new black metal axe 5 to 13, more the better their skill (see [Chopping Trees](#chopping-trees)). When no one can go on the best, the next best goes. A Mistlands village goes chopping Yggdrasil shoots here when it has a place for another wisp torch and a wisp to build it with, but no Yggdrasil wood (see [Add Lighting](JOBS.md#add-lighting) in JOBS.md)
9. Barrel hoops for its barrels, from the Black Forest on, when barrels are destroyed and the chests and Vikings hold fewer hoops than it takes to build them all back - one each (see [Barrels](LOGIC.md#barrels) in LOGIC.md). When the coins and treasure pay for a purchase, it buys from Haldor as many as it's short of that they pay for, 3 hoops a purchase. When they don't, it goes for coins instead (see [Going for Coins](#going-for-coins)) until they pay for the hoops
10. Selling treasure to the nearest trader once its amber, pearls, rubies, silver necklaces, ancient coins and ancient gems are worth 100 coins
11. Buying from Haldor as often as the coins and treasure pay for it (see [Trips to Haldor for Gear](#trips-to-haldor-for-gear)) - in this order, pockets taking turns with the rest:
    1. Dverger circlets and strength belts (Megingjord), from the Black Forest on, on one trip: a circlet for every PC Viking still using torches and a city's Jarl without one, and a belt for every Viking with none of their own, less the spare ones they'd take up themselves - a Viking wearing another utility item, like a wisp light, takes up no spare belt - circlets first, then belts, as many as the coins and treasure pay for. While a wandering trader in the village has circlets or belts in stock, the village buys those from them instead (see [Trade With the Trader](JOBS.md#trade-with-the-trader) in JOBS.md)
    2. Wider pockets, from the Mountains on, for every Viking with none that the coins and treasure pay for
    3. Deeper pockets, from the Mistlands on, for every Viking with wider pockets but no deeper ones that the coins and treasure pay for
12. Going for coins when it wants a circlet, belt or pockets from Haldor as above, but the coins and treasure don't pay for even one (see [Going for Coins](#going-for-coins))

### Villages That Grow Nothing

A village past the Meadows with no fields, like most in the Mountains, goes out for its food instead. It doesn't wait to be short for a while, and has room for two quests at once:

- With fewer than three foods for each Viking, both can be for food: a hunt or forage, and a trip to trade for food. They take turns at going first
- From three to six foods for each Viking, one is for food, leaving the other for the rest of the order. Neither goes for food while raw food in the chests makes up the six
- When the second quest for food can't go, like a trade it can't pay for, the next in the order goes in its place. Two quests that aren't for food are never out together
- The second quest leaves at least half of the village's PC Vikings home
- It hunts for food in whichever biome, no harder than its own, a hunter brings the most home from. That goes by how far the nearest ground is, how many prey there's time for before night, the food they drop, and the goods they drop at 12 coins a food. So a Mountains village hunts in the Meadows when they're about as near as the Mountains, for over twice the meat. It doesn't count an easier biome across the sea
- A trip that pays waits until the last has left with its coins
- It never trades while it can't be left

### A City's Order

A [city](CITIES.md#quests) picks the first of these that it can go on, then looks again for the next. Steps that go with different professions rarely hold each other up, since each takes only its own Vikings (see [Who Goes](#who-goes)).

| | Quest | When | Who goes |
| --- | --- | --- | --- |
| 1 | [Buy spice](#buying-spice) | Under 3 days of it - 16 for a Plains city, 6 for a harbor or an Ashlands city | The Merchant and an Adventurer |
| 2 | [Go for coins](#going-for-coins) for spice | Its coins and spare treasure are worth less than 480 | Adventurers |
| 3 | [Hunt and forage](#hunting-and-foraging-for-a-city) while food is low | Food is [low](PLAINS_CITIES.md#food), and its chests are short of meat or plants | Hunters or Foragers |
| 4 | [Buy barley](#buying-barley), or [trade for meals](#a-citys-meals), then a harbor's [supplies and bait](#buying-a-harbors-supplies) | Less barley than replanting its fields takes, or food is low. The one that brings home more food for the time it takes goes first. A harbor goes once it's low on barley, carrots, honey or bait | The Merchant and an Adventurer |
| 5 | Buy fireworks, with the finale's thunderstone (see [Traders](#traders)) | It prepares for a [Harvest Festival](EVENTS.md#harvest-festival) or a [wedding](EVENTS.md#wedding) and is short of them | The Merchant and an Adventurer |
| 6 | [Keep warm](PLAINS_CITIES.md#keeping-warm), with what the Weaver's lox capes take | Fewer lox capes than Adventurers, less those away in the cold wearing one | Hunters for the pelts, or whoever the quest goes with |
| 7 | [Hunt and forage](#hunting-and-foraging-for-a-city) | Its chests are short of meat or plants | Hunters or Foragers |
| 8 | [Chop trees](#a-citys-wood) while wood is low | Under 550 wood | Woodcutters |
| 9 | [Raid infested mines](#infested-mines) for royal jelly or blood clots, or a [charred fortress](#charred-fortresses) for charred bones, while low | A harbor with under 78 royal jelly or 12 blood clots, or an Ashlands city with under 30 charred bones | Adventurers |
| 10 | The next step of its goal, as for [a village](#a-villages-order) (5) | That step is a quest | Mostly Adventurers |
| 11 | Forage for wood | No axe, and too little wood for a stone axe | Foragers |
| 12 | Mine stone | Out of stone, as for a village (7) | Adventurers |
| 13 | Get resin, as for a village (8) | Lights to fuel and no resin | Adventurers or Woodcutters, whichever bring home more |
| 14 | What the Midsummer Crowns, Celebratory Caps, Horn of Celebration, Tankards and the bases of the [meads its Brewer makes](JOBS.md#brew) take, in that order | Its Weaver, Tavernkeepers or Brewer are short of them | Whoever the quest goes with |
| 15 | [Raid infested mines](#infested-mines) for more royal jelly or blood clots, or a [charred fortress](#charred-fortresses) for more charred bones | A harbor with 148 royal jelly or 28 blood clots at most, or an Ashlands city with 76 charred bones at most | Adventurers |
| 16 | Buy barrel hoops, or go for the coins for them, as for a village (9) | Barrels are destroyed | The Merchant and an Adventurer, or Adventurers for coins |
| 17 | Sell treasure, all but 10 each of the rubies, amber, amber pearls and silver necklaces | The Shop's two treasure chests have no empty slot, and its three coin chests aren't full (71,928 coins) | The Merchant and an Adventurer |
| 18 | [Sell its excess](#selling-a-citys-excess) | It has some, no wandering trader is in town, and the coin chests aren't full. Once a day at most | The Merchant and an Adventurer |
| 19 | [Buy circlets, belts and pockets](#trips-to-haldor-for-gear) | Its coins and treasure pay for them | The Merchant and an Adventurer, or for pockets, whoever they're for |
| 20 | [Go for coins](#going-for-coins) for gear | They don't pay for a circlet or belt, or for all the pockets its Vikings lack | Adventurers |
| 21 | [Stockpile spice](#buying-spice) | Over 2,000 coins, and at least 20 spice short of its stockpile | The Merchant and an Adventurer |
| 22 | [Gather tar](#tar-pits) | A Plains city with less than 400 tar | Adventurers |
| 23 | [Collect sap](#sap) to spare | A harbor with no plants to forage for, and room for 100 more sap | Foragers, with Adventurers filling in |
| 24 | [Chop trees](#a-citys-wood) to fill its wood chests | Room for 300 more wood | Woodcutters |
| 25 | A [second party](#second-parties) for something a quest is already out for | What's on its way home isn't enough, and a whole party is free | Whoever the quest goes with |
| 26 | A second quest [for coins](#going-for-coins) | Its Vikings lack pockets it can't pay for, one quest for coins is out, and enough Adventurers stay free | Adventurers |

- While a city is low on food, it buys no circlets, belts, pockets, barrel hoops or Ymir flesh from Haldor, keeping its coins for food
- While it prepares for a Harvest Festival or a wedding or holds one, every quest but the trip for fireworks waits, unless it's hunting, foraging or chopping trees with daylight enough to be home before nightfall
- Until it keeps warm, its quests for coins never raid the frost caves

#### Hunting and Foraging for a City

A city's Vikings never hunt wild prey past its ground, and its Foragers pick nothing wild at home, so these quests are the only way it gets either. All of them count what its quests out are already bringing home.

- Its [Hunters](PLAINS_CITIES.md#hunter) hunt lox while all its chests hold less lox meat than fills the Cookhouse's chest of it
- They hunt deer while it holds less raw deer meat than the Cookhouse's pantry keeps, or on the feast diet, less than its emergency stockpile, raw and cooked together (see [CITYFOOD.md](CITYFOOD.md#the-chain-at-a-glance)). Of lox and deer, the one it's shorter of goes first
- An [Ashlands city's](ASHLANDS_CITIES.md#who-does-the-work) Hunters hunt asksvin and voltures on the same hunt, while its chests hold less asksvin tails or volture meat than they keep. They take more of whichever needs more kills to fill what's short, so short of 59 tails and 30 volture meat, about 4 asksvin and 6 voltures in 10 prey
- A [Deep North city's](DEEP_NORTH_CITIES.md#who-does-the-work) Hunters hunt moose and seals the same way, for moose meat and seal blubber. Short of 100 moose meat and 25 blubber, they take about 2 moose for each seal
- Its [Foragers](PLAINS_CITIES.md#forager) forage for cloudberries, then raspberries, then dandelions, for as many as the chests keeping them have room for, less what lies about the city or its Vikings carry. They go only when that's at least what one of them brings home from 4 plants (60 cloudberries, 4 raspberries or dandelions)
- A [harbor's](MISTLANDS_CITIES.md#hunt-fish-or-forage) Foragers forage for jotun puffs, then magecaps, ahead of those plants. It keeps 100 of each, and they go only when it has room for a full day's, 36
- An [Ashlands city's](ASHLANDS_CITIES.md#who-does-the-work) Foragers forage for fiddleheads, then smoke puffs, ahead of those plants. It keeps 200 fiddleheads and 100 smoke puffs, and they go only when it has room for a full day's, 36 fiddleheads or 12 smoke puffs
- A [Deep North city's](DEEP_NORTH_CITIES.md#who-does-the-work) Foragers forage for lingonberries ahead of those plants. It keeps 8 stacks, and they go only when it has room for 12
- The Foragers of a [harbor](MISTLANDS_CITIES.md#mead), an Ashlands city or a Deep North city go for cloudberries only when it has fewer than 30, and never for raspberries
- Only the Viking Forager of a [harbor](MISTLANDS_CITIES.md#who-lives-there), an Ashlands city or a Deep North city goes to the Meadows, for plants or bees. Its Dvergr Foragers keep to the harder biomes
- A [harbor's](MISTLANDS_CITIES.md#sap) Foragers [collect sap](#sap) ahead of those plants while it has less than 250, or less than the next step of its goal takes

### Trips to Haldor for Gear

A village or city buys its Vikings' circlets, belts and pockets by its coins and needs, with no days to wait between trips but the rest any quest takes:

- It buys none while it's low on food, for a village fewer than three foods for each Viking. A trip still waiting to set out then is given up on
- Pockets take turns with circlets and belts. When it's their turn and the coins don't pay for them, it saves up for them
- A village can spend every coin and piece of treasure in its chests. Everything else it buys comes earlier in its order and costs less than any gear, and it pays for food with its goods to spare too
- A city keeps 1,250 coins back: the 480 it keeps for spice, the 500 it keeps for food, and enough on top of the food's for the fireworks of a [Harvest Festival](EVENTS.md#harvest-festival). It spends the rest, and its treasure but for the 10 each of rubies, amber, amber pearls and silver necklaces it keeps
- A city also buys none while buying spice, barley or a harbor's supplies, going for the spice's coins, a celebration's fireworks, keeping warm or a harbor's raid for royal jelly or blood clots it's low on waits for its Adventurers
- A city has only one trip for the same thing out at a time. The next trip is picked once the last has left with its coins, and one for the same thing waits a quarter of a day after the last comes home

### Who Goes

Those with the quest's tool go first, then the toughest. How tough a Viking is goes by the health they have now, their armor and shield, and how hard they hit with their best weapon at their skill with it, all together: the toughest is the one the quest's [fight](#fights) would cost the smallest share of their health, going with others just like them and no healing meads. A quest with no fight, like mining or hunting for food, weighs them against a monster of the quest's biome instead: a greyling in the Meadows, a greydwarf in the Black Forest, a draugr in the Swamp, a wolf in the Mountains, a fuling in the Plains, a seeker in the Mistlands, a charred warrior in the Ashlands and a jotun warrior in the Deep North. Foraging and trading trips take the healthiest, after those the rest of this section puts first.

Only Vikings with a ranged attack hunt gjall, which fly out of reach: a bow or crossbow with ammo, or a mage's staff. A Dvergr mage goes when they throw fireballs or Icebolts, so support mages stay home.

A [city](CITIES.md#quests)'s quests go with its professions, and only Vikings of the professions a quest goes with are fit to go on it - a Viking who took up another profession for the day going on its quests as well as their own profession's. A Viking in the middle of one of the city's runs for its work orders stays home, and so does one who took up a profession for the day while the city urgently needs its work, like Farmer while food is low and the fields need planting (see [CITYPLANNER.md](CITYPLANNER.md#quests)). The rest of the rules for who goes, below, pick among them:

| Quest | Who goes |
| --- | --- |
| Hunting | Hunters, and Adventurers while food is very low |
| Chopping trees | Woodcutters |
| Foraging, finding bees | Foragers |
| Collecting sap | PC Foragers first, then those who took up Forager for the day, then Adventurers |
| Selling treasure, buying circlets, belts, barrel hoops, Ymir flesh, fireworks, spice or bait, trading for food, buying barley or a harbor's supplies, selling the excess | The Merchant, with an Adventurer along as the one PC Viking a trip to a trader takes - the Merchant's spouse first, when they're an Adventurer fit to go |
| Buying wider pockets | Whoever they're for: Adventurers first, then the other PC Vikings - Hunters, Woodcutters, the PC Forager, a PC Jarl, and one of the Watch or Farm Guards at a time - then the NPC Foragers and an NPC Jarl, with an Adventurer along when only NPC Vikings need them |
| Buying deeper pockets | The same, without the Jarl |
| Every other quest | Adventurers |

The Watch and the Farm Guards only go for their own pockets, and the city's other professions never go on quests. One of the Watch or Farm Guards goes at a time, and only while an Adventurer is home, free and fit to take over their work (see [The People](LOGIC.md#the-people) in LOGIC.md). None leaves during a raid on the city, while its food is very low, or while a quest the city puts ahead of its goal, like buying barley, waits for the Adventurers.

A quest that takes extra Vikings - one whose most is more than it needs, like hunting, mining or hunting goblins - has no most in a city: every Viking fit to go goes along, as many as have tools for one that takes them, always leaving 2 at home. So a city's hunt takes all its Hunters fit to go, but for those it leaves for its other hunt.

A city short of both lox and deer meat splits its Hunters between a hunt for each, by the share it lacks of what it wants of each. With 10 Hunters, half the lox meat and a third of the deer meat it wants, 4 go after lox and 6 after deer. Each hunt gets at least 3, and the deer hunt no more than it takes to bring home the deer meat the city is short of, at about 25 a Hunter. With fewer than 6 to spare, the hunt for the meat it's shorter of goes alone, with as many as it needs. A hunt for anything else, like lox pelts, leaves Hunters for the deer hunt the same way, and one for neck tails takes only 3.

A [harbor's](MISTLANDS_CITIES.md#hunt-fish-or-forage) Hunters go on one hunt in the Mistlands for both its meats, while its chests of raw seeker and hare meat have room.

While a city's [food is very low](PLAINS_CITIES.md#food), its Adventurers go on its hunts for lox and deer meat with the Hunters: those who took up Hunter for the day, and, unless the city is shorter of onions or barley than of either meat, those who have taken up nothing yet that day, since a hunt often sets out before their work starts at 7:00. When the city is about to buy barley or trade for meals, one of them stays home to go along with the Merchant - the Merchant's spouse, when they're one of them (see [Buying Barley](#buying-barley) and [A City's Meals](#a-citys-meals)). While the city needs coins for spice, enough of them for that quest stay home from the hunts too, and those who took up Hunter or Farmer still go on it (see [Buying Spice](#buying-spice)).

A city's PC [Forager](PLAINS_CITIES.md#forager) goes first for cloudberries, and its NPC Foragers for anything else it forages for. A PC Viking who took up Forager for the day goes next, then whoever else is fit to go, so an NPC Forager fills the second place on a cloudberry trip. A harbor's jotun puffs and magecaps go by the same order as cloudberries, but always take one Forager alone, so 2 more can collect sap. So do an Ashlands city's fiddleheads and smoke puffs, so both trips can be out together, and a Deep North city's lingonberries. A forage to the Plains, or to the Black Forest for the Brewer's thistle, always takes 2. One to the Meadows, for raspberries or dandelions, takes 2 when it can, but a Forager can go there alone, PC or NPC, so the two trips can be out together. While the city needs cloudberries and no trip for them is out, like while the last one's rest isn't over, a Meadows trip takes 2 only with 4 or more fit to go, and otherwise one alone. As on any quest, anyone who'd be expected to die there stays home (see [How Hurt They Come Home](#how-hurt-they-come-home)).

A city with several quests out has each out for something else - a hunt for lox, one for deer and a forage, say - unless it needs a [second party](#second-parties). No Viking is on two of them. A Viking picked for one, or out on one, isn't counted among those it can spare for the next, nor among the 2 left at home, and only one quest at a time takes the cart.

NPC Vikings only go foraging, finding bees, selling treasure, buying from Haldor or Hildir, trading for food, buying a city's barley, spice and supplies and selling a city's excess - every other quest fights or takes a weapon to the work, so they stay home from it, and those who can go count among those the village can spare. They go foraging and finding bees before the PC Vikings, and a trip to a trader takes one PC Viking and NPC Vikings in every other place while there are any - a trip to a trader, selling or buying, never goes with NPC Vikings alone, and waits for a PC Viking fit to go. On a trip for circlets and belts, barrel hoops or Ymir flesh, an NPC Viking goes first when one can, carrying the purse, and hands out or puts away what it bought once it's home - one each to the Vikings who lack them, PC Vikings first, or for a city's belts in the city's order (see [Traders](#traders)), so those who lack them needn't go. Pockets are sewn into the buyer's own clothes, so on a trip for them every Viking it buys them for goes - PC Vikings first, with more going than the quest's usual 2 when more need them, as long as 2 stay home - and a PC Viking beside them when none of them is one.

### Second Parties

When a city needs more of something than one party is bringing home, like abomination roots or bear hides, it sends a second party for the rest.

- The first party has to have set out, and what all its quests are bringing home has to leave it short
- It's picked after nearly every other quest, and needs a whole party free. It never takes Vikings another waiting quest needs, or the last free Adventurer, who goes along with the Merchant
- It rests as any quest does, so it waits a quarter of a day after the last party for the same thing came home
- Two parties for the same thing is the most
- There's never a second party for [sap](#sap), since the first empties the extractors, or for a boss or a trading trip. Quests for coins have [their own rule](#going-for-coins)

### Going for Coins

A village short of coins for something it has to buy from Haldor - barrel hoops for its destroyed barrels, or a circlet, strength belt or pockets for a Viking without them, when no wandering trader in the village has it - goes on the quest worth the most on average that it can go on and spare the Vikings for, PC Vikings only, since each of them fights. A quest is worth the coins it finds, and what a wandering trader in the village pays for its treasure, trophies and idols. In that order:

| Quest | Biome from | Coins on average | Treasure worth | Trophies worth | Idols worth | In all |
| --- | --- | --- | --- | --- | --- | --- |
| Raid Mörkhalla | Deep North | 45 | 1212 - ancient coins and gems | 39 | 299 | 1595 |
| Raid charred fortresses | Ashlands | 1042 | | 36 | 211 | 1289 |
| Raid putrid holes | Ashlands | 245 | | 4 | 95 | 344 |
| Raid frost caves | Mountains | 66 | 81 - rubies and silver necklaces | 39 | 123 | 309 |
| Raid infested mines | Mistlands | 202 | | 51 | 20 | 273 |
| Raid burial chambers | Black Forest | 57 | 141 - amber, rubies and silver necklaces | 19 | 19 | 236 |
| Raid sunken crypts | Swamp | 52 | 98 - amber, pearls and rubies | 22 | 12 | 184 |
| Hunt trolls | Black Forest | 92 | 46 - amber, pearls and rubies | 40 | 4 | 182 |
| Hunt goblins | Plains | 139, with the coins for the totem (see [Fulings](#fulings)) | | 16 | | 155 |

These numbers are from the game's own drops, which the village reads for itself, so a mod that changes them can change the order.

It passes over a quest that goes underground when no Viking has a torch or circlet, and one whose Vikings would all be expected to die. Everything else those quests find comes home too (see [What They Bring Back](#what-they-bring-back)).

A village goes for coins again after each, resting between them as after any quest, until the coins and treasure pay for what it wants, and then buys it. For circlets, belts and pockets, it waits a whole day after its last quest for coins came home, which has it out for them about every other day, and goes on none while it's low on food. A Meadows village goes for coins only once its Vikings have [better gear](#quests-beyond-the-villages-biome), since everything it buys from Haldor is from the Black Forest on.

A [city](CITIES.md#merchant) goes by its own rules for them:

- It keeps going until it can pay for all the pockets its Vikings lack, even while some of them are out buying theirs. It stops once its chests hold one coin chest's worth, 23,976 coins
- It goes again a quarter of a day after the last quest for coins came home at the soonest, so gathering tar gets its turn
- While its Vikings lack pockets it can't pay for, it has two quests for coins out at once, the second to the next place in its order. The second only goes when it leaves enough Adventurers free for any quest still waiting for them, and always one to go along with the Merchant. It never goes while the city is low on food
- It goes on none while buying spice, barley, a harbor's supplies or fireworks, keeping warm or a harbor's raid for royal jelly or blood clots it's low on waits for its Adventurers. While it's low on food, it goes only with fewer than the 980 coins it keeps for food and spice
- With less than the 480 it keeps for spice, it goes for coins ahead of its other quests instead (see [Buying Spice](#buying-spice))

## The Quests

Vikings is how many go - the second number from the Plains on - and up to how many go when the village has more of the tool, for a hunt, when the village can spare them, or for a fighting quest that takes no tool, while at least half the village stays home, and which kind: PC Vikings only, or NPC Vikings too, and who goes first (see [How a Quest Is Picked](#how-a-quest-is-picked)). Work is how long they're at it once they're there, in real time - which is the world's time - leaving out the road there and back, which comes on top of it (see [How Long They're Gone](#how-long-theyre-gone)), and Game time is the same in the game's hours, at the default day of 30 real minutes, each real minute 48 game minutes. Danger is the share of a Viking's health it would lose in half an hour of the work, with the group the quest takes and gear of the quest's biome - see [How Hurt They Come Home](#how-hurt-they-come-home) for what that comes to. A quest that kills creatures has no danger: the fight is worked out from the creatures' attacks and the Vikings' own gear instead - see [Fights](#fights).

| Quest | Biome from | Vikings | Needs | Goes to | Work | Game time | Danger | Brings back |
| --- | --- | --- | --- | --- | --- | --- | --- | --- |
| Hunt | Meadows | 1-3 PC, 3-5 PC from the Plains - the extras only when the village can spare them, and a city's Hunters fit to go | Daylight for 3 prey each, home before night - or gone overnight when the road is too long for that on any day | Ground of the biome they hunt in - see [Hunting](#hunting) - at least 150 m away when it's the village's own | 90 s a prey, for the hunter with the most | 1 h 12 min a prey | 20% | 3-10 prey each, and more by the hunters' average bow skill - see [Hunting](#hunting) |
| Forage | Meadows | 1, 2 from the Plains - NPC first, then PC - or 1-2 from a city to the Meadows and 1 from a harbor to the Mistlands (see [Who Goes](#who-goes)) | Daylight for 4 plants each, home before night - or gone overnight when the road is too long for that on any day | Ground of the biome they forage in - see [Foraging](#foraging) - at least 150 m away when it's the village's own | 75 s a plant, up to 15 min | 1 h a plant, up to 12 h | 10% | 4-12 plants each - see [Foraging](#foraging) |
| Chop trees | Meadows | 1 PC, 2 PC from the Plains, up to 3 | An axe that cuts the tree, and daylight for finding the trees and a minute of chopping, home before night - or gone overnight when the road is too long for that on any day | Ground of the village's own biome when trees there give the wood, going by where the game grows its trees - or else the hardest easier biome whose trees do, like the Black Forest's pines for core wood from the Swamp. For a city's resin, the biome no harder than its own whose trees give the most resin for the chopping, the Black Forest for its pines. Should the game's trees not be known yet, the Meadows' birches for fine wood, the Black Forest's pines for core wood, the Swamp's ancient trees for ancient bark, the Mistlands' Yggdrasil shoots for Yggdrasil wood, the Ashlands' trees for ashwood, the Deep North's snowy pines for timberwood, and the village's own biome for wood | 2 min, and as long as their axes take | 1 h 36 min, and as long as their axes take | 10% | See [Chopping trees](#chopping-trees) |
| Mine stone | Meadows | 1 PC, 2 PC from the Plains, up to 3 | A pickaxe | Ground of the village's own biome, where boulders stand nearly everywhere - but the Black Forest for a Swamp village, which has few, and the Mistlands for an Ashlands village, whose rocks break into grausten - at least 150 m away when it's the village's own | 2 min, and as long as their pickaxes take | 1 h 36 min, and as long as their pickaxes take | 10% | See [Mining](#mining) |
| Mine copper | Black Forest | 2 PC, up to 4 | A pickaxe that breaks copper, a smelter and a kiln | Ground of the Black Forest | 3 min, and as long as their pickaxes take | 2 h 24 min, and as long as their pickaxes take | 20% | See [Mining](#mining) |
| Mine tin | Black Forest | 2 PC, up to 4 | A pickaxe that breaks tin, a smelter and a kiln | Ground of the Black Forest | 3 min, and as long as their pickaxes take | 2 h 24 min, and as long as their pickaxes take | 15% | See [Mining](#mining) |
| Mine silver | Mountains | 3 PC, up to 5 | A pickaxe that breaks silver, a smelter and a kiln | Ground of the Mountains | 10 min, and as long as their pickaxes take | 8 h, and as long as their pickaxes take | 50% | See [Mining](#mining) |
| Mine soft tissue | Mistlands | 3 PC, up to 5 | A pickaxe that breaks giant brains - black metal - and an eitr refinery | Ground of the Mistlands | 10 min, and as long as their pickaxes take | 8 h, and as long as their pickaxes take | 50% | See [Mining](#mining) |
| Blast gold | Deep North | 3 PC | 4 ember charges, a whole vein's, of which they take along only what their haul needs - crafted from the embers picked at the village's Eternal Pyre first when the village has fewer - a blast furnace and a kiln | Ground of the Deep North | 10 min | 8 h | 60% | See [Blasting gold](#blasting-gold) |
| Raid sunken crypts | Swamp | 3 PC, up to 5 | A pickaxe that breaks muddy scrap piles, a torch or circlet, a smelter and a kiln | The nearest sunken crypts | 30 min, and as long as their pickaxes take | 24 h, and as long as their pickaxes take | A fight - see [Fights](#fights) | See [Sunken crypts](#sunken-crypts) |
| Raid burial chambers | Black Forest | 2 PC, 1 PC from the Plains | A torch or circlet | The nearest burial chambers | 15 min | 12 h | A fight - see [Fights](#fights) | See [Burial chambers](#burial-chambers) |
| Hunt ghosts | Black Forest | 2 PC | A torch or circlet, and Zombie Apocalypse, whose silver-lining takes ectoplasm | The nearest burial chambers | 15 min | 12 h | A fight - see [Fights](#fights) | See [Ghosts](#ghosts) |
| Raid frost caves | Mountains | 3 PC | A torch or circlet | The nearest frost caves | 15 min | 12 h | A fight - see [Fights](#fights) | See [Frost caves](#frost-caves) |
| Hunt trolls | Black Forest | 3 PC | A torch or circlet | The nearest troll caves | 15 min | 12 h | A fight - see [Fights](#fights) | See [Trolls](#trolls) |
| Hunt goblins | Plains | 3 PC, up to 5 | A blast furnace and a kiln | The nearest fuling villages | 20 min | 16 h | A fight - see [Fights](#fights) | See [Fulings](#fulings) |
| Hunt greylings | Meadows | 2 PC | | Ground of the Meadows, at least 150 m away when it's the village's own | 10 min | 8 h | A fight - see [Fights](#fights) | See [Greylings](#greylings) |
| Hunt greydwarfs | Black Forest | 2 PC, 3 PC from the Plains | | Ground of the Black Forest, at least 150 m away when it's the village's own | 10 min | 8 h | A fight - see [Fights](#fights) | See [Greydwarfs](#greydwarfs) |
| Raid greydwarf nests | Black Forest | 2 PC, 3 PC from the Plains | | Ground of the Black Forest, at least 150 m away when it's the village's own | 10 min | 8 h | A fight - see [Fights](#fights) | See [Greydwarf nests](#greydwarf-nests) |
| Hunt fenrings | Mountains | 2 PC, 3 PC from the Plains | | Ground of the Mountains, at least 150 m away when it's the village's own | 15 min | 12 h | A fight - see [Fights](#fights) | See [Fenrings](#fenrings) |
| Hunt stone golems | Mountains | 3 PC, up to 4 | | Ground of the Mountains, at least 150 m away when it's the village's own | 15 min | 12 h | A fight - see [Fights](#fights) | See [Stone golems](#stone-golems) |
| Hunt seekers | Mistlands | 3 PC, up to 4 | | Ground of the Mistlands, at least 150 m away when it's the village's own | 15 min | 12 h | A fight - see [Fights](#fights) | See [Seekers](#seekers) |
| Raid putrid holes | Ashlands | 3 PC, up to 4 | A torch or circlet | The nearest putrid holes | 20 min | 16 h | A fight - see [Fights](#fights) | See [Putrid holes](#putrid-holes) |
| Hunt lava blobs | Ashlands | 2 PC, 3 PC from the Plains | | Ground of the Ashlands, at least 150 m away when it's the village's own | 10 min | 8 h | A fight - see [Fights](#fights) | See [Lava blobs](#lava-blobs) |
| Hunt the jotnar | Deep North | 3 PC, up to 4 | | Ground of the Deep North, at least 150 m away when it's the village's own | 20 min | 16 h | A fight - see [Fights](#fights) | See [The jotnar](#the-jotnar) |
| Hunt eyeless ones | Deep North | 2 PC, 3 PC from the Plains | | Ground of the Deep North, at least 150 m away when it's the village's own | 15 min | 12 h | A fight - see [Fights](#fights) | See [Eyeless ones](#eyeless-ones) |
| Raid infested mines | Mistlands | 4 PC, up to 5 | A torch or circlet | The nearest infested mines | 20 min | 16 h | A fight - see [Fights](#fights) | See [Infested mines](#infested-mines) |
| Raid charred fortresses | Ashlands | 4 PC | | The nearest charred fortresses | 20 min | 16 h | A fight - see [Fights](#fights) | See [Charred fortresses](#charred-fortresses) |
| Raid Mörkhalla | Deep North | 3 PC, up to 4 | A torch or circlet | The nearest Mörkhalla | 20 min | 16 h | A fight - see [Fights](#fights) | See [Mörkhalla](#mörkhalla) |
| Hunt bears | Black Forest | 3 PC | | Ground of the Black Forest, at least 150 m away when it's the village's own | 15 min | 12 h | A fight - see [Fights](#fights) | See [Bears](#bears) |
| Hunt viles | Plains | 3 PC, up to 4 | | Ground of the Plains, at least 150 m away when it's the village's own | 15 min | 12 h | A fight - see [Fights](#fights) | See [Viles](#viles) |
| Hunt abominations | Swamp | 3 PC | | Ground of the Swamp, at least 150 m away when it's the village's own | 15 min | 12 h | A fight - see [Fights](#fights) | See [Abominations](#abominations) |
| Hunt writhans | Swamp | 2 PC, 3 PC from the Plains | | Ground of the Swamp, at least 150 m away when it's the village's own | 10 min | 8 h | A fight - see [Fights](#fights) | See [Writhans](#writhans) |
| Hunt gjall | Mistlands | 3 PC, up to 4 | | Ground of the Mistlands, at least 150 m away when it's the village's own | 15 min | 12 h | A fight - see [Fights](#fights) | See [Gjall](#gjall) |
| Hunt the Elaking | Deep North | 3 PC, up to 4 | | Ground of the Deep North, at least 150 m away when it's the village's own | 15 min | 12 h | A fight - see [Fights](#fights) | See [Elaking](#elaking) |
| Hunt Barka | Deep North | 3 PC, up to 4 | | Ground of the Deep North, at least 150 m away when it's the village's own | 15 min | 12 h | A fight - see [Fights](#fights) | See [Barka](#barka) |
| Hunt Bonemaw serpents | Ashlands | 4 PC | | The nearest deep water of the Ashlands sea, sailed out to in the village's boat (see [Sailing From the Village](#sailing-from-the-village)) | 20 min | 16 h | A fight - see [Fights](#fights) | See [Bonemaw serpents](#bonemaw-serpents) |
| Raid the Deep North's ruins | Deep North | 3 PC, up to 4 | | Whichever they get to soonest of the nearest memorial places, the Hole and the winding tunnels | 20 min | 16 h | A fight - see [Fights](#fights) | See [The Deep North's ruins](#the-deep-norths-ruins) |
| Kill Eikthyr | Meadows | 2 PC | | Eikthyr's altar | 5 min, or as long as the fight takes when that's longer | 4 h | A fight - see [Fights](#fights) | See [Eikthyr](#eikthyr) |
| Kill the Elder | Black Forest | 3 PC | A destroyed piece taking his swamp key | The Elder's altar | 5 min, or as long as the fight takes when that's longer | 4 h | A fight - see [Fights](#fights) | See [Boss Drops](#boss-drops) |
| Kill Bonemass | Swamp | 3 PC, up to 4 | A destroyed piece taking his wishbone | Bonemass's altar | 10 min, or as long as the fight takes when that's longer | 8 h | A fight - see [Fights](#fights) | See [Boss Drops](#boss-drops) |
| Kill Moder | Mountains | 3 PC, up to 4 | A destroyed piece taking her tear | Moder's altar | 15 min, or as long as the fight takes when that's longer | 12 h | A fight - see [Fights](#fights) | See [Boss Drops](#boss-drops) |
| Kill Yagluth | Plains | 4 PC, up to 5 | A destroyed piece taking his torn spirit, like a wisp fountain | Yagluth's altar | 10 min, or as long as the fight takes when that's longer | 8 h | A fight - see [Fights](#fights) | See [Boss Drops](#boss-drops) |
| Kill the Queen | Mistlands | 4 PC, up to 5 | A destroyed piece taking her majestic carapace, and a torch or circlet | The sealed door below an infested mine | 20 min, or as long as the fight takes when that's longer | 16 h | A fight - see [Fights](#fights) | See [Boss Drops](#boss-drops) |
| Kill Fader | Ashlands | 4 PC, up to 5 | A destroyed piece taking his kindled ribs, like an Eternal Pyre | Fader's altar | 15 min, or as long as the fight takes when that's longer | 12 h | A fight - see [Fights](#fights) | See [Boss Drops](#boss-drops) |
| Gather tar | Plains | 3 PC, up to 4 | | The nearest tar pits | 10 min | 8 h | A fight - see [Fights](#fights) | See [Tar Pits](#tar-pits) |
| Collect sap | Mistlands | 2 PC | A [harbor](MISTLANDS_CITIES.md#sap) | Ground of the Mistlands, always on foot | 6 min 40 s | 5 h 20 min | 10% | See [Sap](#sap) |
| Fetch a hook | Mistlands | 1 PC | A [harbor](MISTLANDS_CITIES.md#valkyries) valkyrie to ride | The nearest rock spire, always flying | 2 min, and 1 min 30 s for each spire after the first | 1 h 36 min | A fight - see [Fights](#fights) | See [Rock spires](#rock-spires) |
| Find bees | Meadows | 1 - NPC first, then PC | Fewer than 6 beehives in the village | Ground of the Meadows | 10 min | 8 h | 15% | See [Bees](#bees) |
| Sell treasure | Meadows | 2 - 1 PC and 1 NPC, or 2 PC when the village has no NPC to spare, and never 2 NPC | | Whichever trader they get to soonest of those the village can sell to - Hildir from the Meadows on, Haldor from the Black Forest on and the Bog Witch from the Swamp on | 2 min | 1 h 36 min | 5% | See [Traders](#traders) |
| Buy circlets and belts | Black Forest | 2 - an NPC carrying the purse and a PC, or 2 PC when there's no NPC to spare, and never 2 NPC | Coins and treasure enough | Haldor | 2 min | 1 h 36 min | 5% | See [Traders](#traders) |
| Buy wider pockets | Mountains | 2, or every Viking it buys them for while 2 stay home - PCs first, and a PC beside them when they're all NPCs, never only NPCs | Coins and treasure enough | Haldor | 2 min | 1 h 36 min | 5% | See [Traders](#traders) |
| Buy deeper pockets | Mistlands | As for wider pockets | Coins and treasure enough | Haldor | 2 min | 1 h 36 min | 5% | See [Traders](#traders) |
| Buy barrel hoops | Black Forest | 2 - an NPC carrying the purse and a PC, or 2 PC when there's no NPC to spare, and never 2 NPC | Destroyed barrels, and coins and treasure enough for 3 hoops | Haldor | 2 min | 1 h 36 min | 5% | See [Traders](#traders) |
| Buy fireworks | Meadows, or the Black Forest going on to Haldor | 2 - the Merchant carrying the purse and an Adventurer | A city preparing for a Harvest Festival or wedding, short of its fireworks or its finale's thunderstone | Hildir, then Haldor for a thunderstone | 2 min, split between the two | 1 h 36 min | 5% | See [Traders](#traders) |
| Buy spice | Plains | 2 - the Merchant carrying the purse and an Adventurer | A [city](PLAINS_CITIES.md#food) with under 16 spice and coins and spare treasure enough for 5, or with more than 2,000 coins and room to stockpile 20 more | The Bog Witch | 2 min | 1 h 36 min | 5% | See [Buying Spice](#buying-spice) |
| Buy Mistlands spice | Mistlands | 2, as for buying spice | A [harbor](MISTLANDS_CITIES.md#buy) with under 6 of it and coins and spare treasure enough for 5, or with more than 2,000 coins and under 21 of it | The Bog Witch | 2 min | 1 h 36 min | 5% | See [Buying Spice](#buying-spice) |
| Buy Ashlands spice | Ashlands | 2, as for buying spice | An [Ashlands city](ASHLANDS_CITIES.md) with under 6 of it and coins and spare treasure enough for 5, or with more than 2,000 coins and under 21 of it | The Bog Witch | 2 min | 1 h 36 min | 5% | See [Buying Spice](#buying-spice) |
| Buy bait | Mistlands | 2, as for buying spice | A harbor with under 51 bait | Haldor | 2 min | 1 h 36 min | 5% | See [Buying a Harbor's Supplies](#buying-a-harbors-supplies) |
| Buy supplies | Mistlands | 2, as for buying spice | A harbor with under 72 barley, 12 carrots or 20 honey | The nearest Plains village with fields - or one made up | 2 min | 1 h 36 min | 5% | See [Buying a Harbor's Supplies](#buying-a-harbors-supplies) |
| Buy Ymir flesh | Black Forest | 2 - an NPC carrying the purse and a PC, or 2 PC when there's no NPC to spare, and never 2 NPC | The village's goal short of Ymir flesh, and coins and treasure enough for one | Haldor | 2 min | 1 h 36 min | 5% | See [Traders](#traders) |
| Go for coins | Black Forest | As for the quest it goes on | Too few coins and treasure for barrel hoops, a circlet, a belt or pockets it wants, or for a city's spice | Whatever the quest goes to - raiding Mörkhalla, charred fortresses, putrid holes, infested mines, burial chambers, sunken crypts or frost caves, hunting trolls or hunting goblins, whichever is worth the most to it that it can go on - see [Going for Coins](#going-for-coins) | As for the quest | As for the quest | A fight - see [Fights](#fights) | The quest's coins and everything else it finds |
| Trade for food | Meadows | 2 - 1 PC and 1 NPC, or 2 PC when the village has no NPC to spare, and never 2 NPC | Short of food after a hunt or forage, and coins, treasure or goods to spare enough for at least 10 foods - or a [city](PLAINS_CITIES.md#food) low on food, with coins and spare treasure enough for 10 meals | A village of the same biome or an easier one with fields, or a Meadows village with pens - or one made up | 2 min | 1 h 36 min | 5% | See [Trading for Food](#trading-for-food) |
| Buy barley | A [city](PLAINS_CITIES.md#food) | 2, as for trading for food | Less barley than its fields hold back to replant with, by at least a stack, and coins enough for a stack | The nearest Plains village with fields - or one made up | 2 min | 1 h 36 min | 5% | See [Buying Barley](#buying-barley) |
| Sell excess | A [city](CITIES.md#merchant) | 2, as for trading for food | More wood than its wood chests keep, or stone, feathers or resin past half their chest, a day since the last came back, no wandering trader in town, and the Shop's three coin chests not full | The village through one of the hub's portals, picked at random | 1 min | Just the work, through the portal | 5% | See [Selling a City's Excess](#selling-a-citys-excess) |

## What They Bring Back

Every number is how many they bring home on average, worked out from the game's own drop tables the way the quests roll them, at the world's default resource rate - a world with more or less resources brings home more or less of everything. A thing they bring home less than once a quest is shown as how often, like "1 in 12". The numbers are for Vikings with no skill: each hunter brings home more by their own bow skill, and each forager or bee finder by their own farming skill, up to half as much again at 100 - so a hunter at 50 brings home a quarter more than the lists show, whoever else went.

They leave behind what the village wouldn't keep: of anything they don't use themselves, like hides and trophies, no more than tops up the stacks of it the village keeps - one of each trophy, every piece of gear, all the coins, two of anything else - counting what its chests already hold - so a food hunt from a village with its fill of deer hide brings home the meat and leaves the hides. Wood and food they always bring home, and the item the quest is for. A quest that would bring home nothing the village wants doesn't go, and the village rests as long as after a quest before it picks another.

A [city](CITIES.md)'s Vikings bring home as much of each thing as the chests that keep it have room for (see [Who Keeps Each Item Stocked](PLAINS_CITIES.md#who-keeps-each-item-stocked) in PLAINS_CITIES.md), trophies and coins included. Of gear, and of a thing [with no chest of its own](PLAINS_CITIES.md#items-with-no-home), they bring home what a village's would.

### Hunting

A hunt goes after what the village wants, in a biome no harder than the village's whose prey drops it, and takes only the prey that drops it - a Plains village short of leather scraps goes to the Meadows for boar, and never brings home anything of the Mountains. When more than one biome has it, like feathers, which every biome with birds has, they go to whichever they get to soonest. Hunting for food, it goes to the hardest biome no harder than the village's whose prey has meat, and takes only those - the Black Forest and the Swamp have none, so their villages hunt in the Meadows. A village that grows nothing hunts wherever it brings the most home instead (see [Villages That Grow Nothing](#villages-that-grow-nothing)). Each hunter takes 3-10 prey - as many as they can carry, as long as they're home before night, or on a hunt gone overnight, as many as they can carry up to 10. Some prey take more or less time to hunt than others: the Meadows' boar, necks and deer two thirds of a prey's time, a lox 8/3 and the Deep North's moose and seals 2 - so a hunter with daylight for 10 prey takes 15 in the Meadows, 3 lox or 5 moose and seals - and those that take longer are taken that much less often on the road. In the Plains, whatever the hunt is for, 2 deathsquitos come at each hunter and are killed for their needles, on top of the prey. Each hunter brings home more by their own bow skill, up to half as much again at 100, and since it rises evenly with the skill, the whole hunt brings home more by the hunters' average bow skill - a hunter at 100 and one at 0 together bring home a quarter more than the lists show for two. Each hunter's kills raise the skill of their bow, or with none, of the weapon they carry, the same as for every quest that fights. The numbers are for each hunter with no skill, with daylight for 10 prey, the most a hunt takes - fewer later in the day, when the road is long (see [How Long They're Gone](#how-long-theyre-gone)), or when their packs fill first - so the whole hunt brings home that many times the hunters who went: 1-3 of them, or 3-5 from the Plains on, like 45-75 lox meat for a Plains village.

For food:

A hunt for food takes the biome's prey with meat at random, each kind as often as the food it drops - a deer, with 2 meat, twice as often as a boar, with 1, so where there's more than one kind, the meatier ones make up most of the kill. Each biome below says how many of each kind make up the 10 prey.

- Meadows, Black Forest or Swamp village - in the Meadows, about 8.1 deer, 4.1 boar and 2.8 necks
  - Deer meat - 16.2
  - Deer hide - 16.2
  - Boar meat - 4.1
  - Leather scraps - 4.1
  - Deer trophy - 4.1
  - Neck tail - 2
  - Boar trophy - 0.6
  - Neck trophy - 0.1
- Mountains village - the Mountains hunt: 10 wolves
  - Wolf pelts - 15
  - Wolf meat - 10
  - Wolf fangs - 4
  - Wolf trophy - 1
- Plains village - the Plains hunt: 3 lox, and the 2 deathsquitos that come at them
  - Lox meat - 15
  - Lox pelts - 7.5
  - Needles - 2
  - Lox trophy - 0.3
  - Deathsquito trophy - 0.1
- Mistlands village - about 6 seekers and 4 hares
  - Bug meat - 9
  - Carapace - 9
  - Scale hide - 8
  - Hare meat - 4
  - Seeker trophy - 0.3
  - Hare trophy - 0.2
- Ashlands village - about 5.9 asksvin and 4.1 voltures
  - Asksvin tails - 14.7
  - Asksvin hide - 14.7
  - Asksvin bladders - 5.9
  - Feathers - 5.1
  - Volture meat - 4.1
  - Volture eggs - 3.1
  - Asksvin trophy - 0.6
  - Volture trophy - 0.4
- Deep North village - about 3.3 moose and 1.7 seals
  - Moose meat - 16.7
  - Moose hide - 8.3
  - Moose sinew - 8.3
  - Seal blubber - 4.2
  - Seal pelts - 4.2
  - Moose trophy - 0.3
  - Seal trophy - 0.2

For what the village wants:

A hunt for an item the village's next gear needs, like deer hide, takes only the prey that drops it, so every one of the prey is that kind - and the hunters bring home everything it drops that the village keeps, not only what they went for. A hunt for deer hide brings home 30 deer meat besides, where a food hunt in the Meadows brings home about 22 meat in all - 16.2 deer meat, 4.1 boar meat and 2 neck tails.

- Boar meat or leather scraps - 15 boar in the Meadows
  - Boar meat - 15
  - Leather scraps - 15
  - Boar trophy - 2.3
- Deer hide, deer meat or a deer trophy - 15 deer in the Meadows
  - Deer hide - 30
  - Deer meat - 30
  - Deer trophy - 7.5
- Feathers - 10 birds in whichever biome with them they get to soonest, each kind as often as the others:
  - Meadows or Black Forest - 5 crows and 5 seagulls
    - Feathers - 30
  - Plains - 10 seagulls, and the 2 deathsquitos that come at them
    - Feathers - 30
    - Needles - 2
    - Deathsquito trophy - 0.1
  - Ashlands, from the Ashlands on - 5 ash crows and 5 voltures
    - Feathers - 21
    - Volture meat - 5
    - Volture eggs - 3.8
    - Volture trophy - 0.5
- Wolf pelts, from the Mountains on - the Mountains hunt, as for food above, whose prey is all wolves already
- Lox pelts, from the Plains on - the Plains hunt, as for food above, whose prey is all lox already
- Bloodbags, for a [city](PLAINS_CITIES.md#hunter)'s medium healing mead bases - the leech hunt, as for leech trophies below
- Neck tails, for a [city](PLAINS_CITIES.md#hunter)'s poison resistance mead bases - 15 necks in the Meadows
  - Neck tails - 10.5
  - Neck trophy - 0.8
- Wolf trophies, from the Mountains on - the Mountains hunt, as for food above, so a village after one may hunt again and again
- Freeze glands, from the Mountains on - 10 drake hatchlings in the Mountains, shot down by hunters with bows
  - Freeze glands - 15
  - Drake trophy - 1
- Needles, from the Plains on - 10 deathsquitos in the Plains, shot down by hunters with bows, and the 2 more that come at each hunter
  - Needles - 12
  - Deathsquito trophy - 0.6
- Asksvin hide, from the Ashlands on - 10 asksvin in the Ashlands
  - Asksvin hide - 25
  - Asksvin tails - 25
  - Asksvin bladders - 10
  - Asksvin trophy - 1
- Moose hide or moose sinew, from the Deep North on - 5 moose in the Deep North, as for moose trophies below
- Seal pelts, from the Deep North on - 5 seals in the Deep North
  - Seal pelts - 12.5
  - Seal blubber - 12.5
  - Seal trophy - 0.5

What the trinkets their Vikings wear take (see [Trinkets and Adrenaline](LOGIC.md#trinkets-and-adrenaline)), each trophy as often as it drops for you, so a village after one may hunt again and again:

- Leech trophies, from the Swamp on - 10 leeches in the Swamp, shot from the bank
  - Bloodbags - 10
  - Leech trophy - 1
- Wolf fangs, from the Mountains on - the Mountains hunt, as for food above
- Lox trophies, from the Plains on - the Plains hunt, as for food above
- Scale hide, from the Mistlands on - 10 hares in the Mistlands
  - Scale hide - 20
  - Hare meat - 10
  - Hare trophy - 0.5
- Moose trophies, from the Deep North on - 5 moose in the Deep North
  - Moose meat - 25
  - Moose hide - 12.5
  - Moose sinew - 12.5
  - Moose trophy - 0.5

### Foraging

Foraging goes after what the village wants, in the biome it grows in, and picks that. Foraging for food, it goes to the hardest biome no harder than the village's where food grows, and picks what grows wild there - in the Black Forest, thistle as often as blueberries - with what grows along with it: a dandelion for every plant picked in the Meadows, and carrot seeds now and then in the Black Forest, one in a full day. Each forager picks 4-12 plants - as many as they're home before night for, or 12 when gone overnight - 1-2 of its fruit each, 3 for jotun puffs, magecaps and fiddleheads, 1 for smoke puffs, or a patch of 15-18 cloudberries, which grow so thickly across the Plains, each plant raising their farming skill as picking one raises yours. Foraging for a number of one plant, like a city's cloudberries, they pick only enough plants for it at the least each gives, still 4 at the least, and bring home no more than that number. Foraging for wood, which a village stranded with no axe and too little wood for a stone axe goes on, picks up branches, a wood from each - among its own biome's when they lie there, and otherwise among those of the Meadows or the Black Forest, the biomes with branches, whichever its Vikings reach first. Foraging for flint, which a village goes on when its goal needs some and there's none left around it, picks it up in the Meadows, one from each spot, and brings home all they find. Foraging for wood or flint raises no farming skill, and the skill brings home no more of either. Whatever they forage for, each forager also picks up what lies about the biome on the way - in the Meadows, the Black Forest and the Plains, the 5 wood and 4 stone a stone axe takes, so a village left with no axe and no wood can make one again.

What one forager brings home from a full day's foraging, 12 plants, in each biome - foraging for food there, or for the seeds in the Swamp and the Mountains. Foraging for one plant the village wants - raspberries, mushrooms or dandelions in the Meadows, blueberries or thistle in the Black Forest, cloudberries in the Plains - picks 18 of it, or 198 cloudberries, and foraging for flint 12, in place of the biome's plants and what grows along with them:

- Meadows - foraging for food from a Meadows village
  - Dandelions - 12
  - Raspberries - 9
  - Mushrooms - 9
  - Wood - 5
  - Stone - 4
- Black Forest - foraging for food from a Black Forest, Swamp or Mountains village
  - Blueberries - 9
  - Thistle - 9
  - Carrot seeds - 1
  - Wood - 5
  - Stone - 4
- Swamp - foraging for turnip seeds
  - Turnip seeds - 18
  - Wood - 5
  - Thistle - 4
- Mountains - foraging for onion seeds
  - Onion seeds - 18
  - Stone - 4
  - Bone fragments - 4
  - Treasure - what one of the chests in the Mountains' abandoned cabins, towers and ruins holds, rolled the way the game fills it: coins, amber, amber pearls, rubies, obsidian, frost arrows and onion seeds
- Plains - foraging for food from a Plains village or harder
  - Cloudberries - 198
  - Wood - 5
  - Stone - 4
- Mistlands - foraging for jotun puffs or magecaps from a harbor
  - Jotun puffs or magecaps - 36
- Ashlands - foraging for fiddleheads or smoke puffs from an Ashlands city
  - Fiddleheads - 36, or smoke puffs - 12
- Deep North - foraging for lingonberries from a Deep North city
  - Lingonberries - 18

Foraging for food never goes to the Swamp or the Mountains, as nothing that grows wild there is food - a Swamp or Mountains village forages for food in the Black Forest, and goes to its own biome only for the seeds. It never goes to the Mistlands, the Ashlands or the Deep North either, since the Plains' cloudberries bring home far more.

Yellow mushrooms don't grow in the open - a village gets them raiding [burial chambers](#burial-chambers) or [sunken crypts](#sunken-crypts), or hunting [trolls](#trolls) in their caves.

### Chopping Trees

As much of the wood they went for as they can carry, or as they cut in time to be home before night when they're home by night, unless their axes wear out first. A Viking carries about 300 less their gear, food and potions and their axe - room for about 120 wood, fine wood, core wood, ancient bark, Yggdrasil wood, ashwood or timberwood each, all of them weighing 2 - and 150 more with a strength belt, which a Mistlands Viking, who wears a wisp light in its slot at home, puts on for any quest outside the Mistlands. They bring home everything else the trees they fell drop too - from the standing tree as it falls and every log it breaks into, like resin, feathers and seeds - for as many trees as it takes to give the wood they cut, as much as they have room for once that wood is packed. The trees are those of the biome they cut in - the commonest there that drops the wood and that their axes cut, by where the game grows its trees - so plain wood cut in the Black Forest comes with a fir's resin and fir cones, and in the Meadows with a beech's seeds. Yggdrasil shoots take a black metal axe or Jotun Bane, and drop about as much plain wood as Yggdrasil wood.

A [city](CITIES.md#woodcutter)'s Woodcutters can go for resin instead, cutting the Black Forest's pines, which give 1 resin for every 3 trees on average. They cut until their axes wear out or it's time to be home before night, and bring the pines' wood and core wood home too.

- Wood, fine wood, core wood, ancient bark, Yggdrasil wood, ashwood or timberwood - about 120 each
- Everything else the trees drop, for that many trees
- On a city's trip for resin, 5 to 13 resin for each Woodcutter with a new black metal axe

#### A City's Wood

A [city](CITIES.md#woodcutter)'s Woodcutters go chopping trees until its wood chests are full - the Storage Hall's 1,200 and the shops' 1,000, 2,200 in all.

- They go once the chests have room for 300 wood, past what the city has lying about, carried and on its way home. That's about what one Woodcutter brings home with a new black metal axe and the cart
- It's picked after the Adventurers' other quests, all but a second one for coins, so an Adventurer who took up Woodcutter for the day goes on their own quests first
- Holding less than a quarter of what its chests keep, 550 wood, it goes ahead of its goal, after its food, fireworks and keeping warm
- While the city is low on food, they go only once it holds less than 550 wood
- They rest a tenth of a day between trips, time enough to put the wood away and mend the axe, so they can go twice a day

### Mining

As much stone or ore as they can carry, unless their pickaxes wear out first - about 245 weight's worth each, once their gear, food and potions and pickaxe are counted. Stone comes from the boulders standing about, broken into pieces the way your pickaxe breaks them. Soft tissue comes from the giant brains in the Mistlands' ground.

- Stone - about 120 each, weighing 2
- Copper ore - about 24 each, weighing 10
- Tin ore - about 30 each, weighing 8
- Silver ore - about 17 each, weighing 14
- Soft tissue - about 240 each, weighing 1

### Blasting Gold

No pickaxe breaks the petrified gammeltrolls of the Deep North, so the Vikings blow them apart with ember charges, the way you can, bringing home as much petrified tissue as they can carry - about 17 each, weighing 14 - for the blast furnace to smelt into gold. A charge breaks everything of a gammeltroll within 3 meters of where it goes off, and it takes 4 to break a whole one: the first splits it, and the next three break its 102 pieces, 71 of them, then 21, then the last 10. Each piece drops 2 or 3 things, a third of them petrified tissue and the rest stone, which they leave there - about 85 petrified tissue in all. They use only as many charges as what they can carry takes, so 3 Vikings, with room for about 52, take along 2 and leave the other 2 in the chests, and the most they get from one trip is a whole gammeltroll's.

A charge is crafted at a workbench, 10 at a time, from 2 seal hides and an ember - the seal hides hunted in the Deep North (see [Hunting](#hunting)) and the embers picked at the village's Eternal Pyre, which draws them to it day and night (see [Eternal Pyre](LOGIC.md#the-eternal-pyre) in LOGIC.md).

### Sunken Crypts

Iron scrap from the muddy scrap piles, as much as they can carry - about 24 each, weighing 10 - and what 1 crypt chest, 3 draugr, half a draugr elite and 1 blob for each of them drop, at least 1 chest, 3 draugr, 1 draugr elite and 1 blob - every one of them fought (see [Fights](#fights)). The iron scrap the chests hold is left out, since their pickaxes get it. Each of them picks 2 yellow mushrooms there too, each raising their farming skill as picking one raises yours. The numbers are for 3 Vikings, with 3 chests, 9 draugr, 2 draugr elites and 3 blobs - more go with more pickaxes, and bring home a share more each.

- Iron scrap - about 24 each
- Yellow mushrooms - 2 each
- Coins - 52
- Ancient bark - 33
- Poison arrows - 16
- Ironhead arrows - 16
- Entrails - 14
- Ooze - 4.5
- Amber - 3.9
- Chains - 2.6
- Rubies - 2.6
- Amber pearls - 2.6
- Draugr trophy - 0.9
- Blob trophy - 0.3
- Draugr elite trophy - 0.2
- Bronze protection idol - 0.2
- Bronze battle idol - 1 in 13
- Iron protection idol - 1 in 31
- Iron battle idol - 1 in 62

### Burial Chambers

What 4 chests, 8 skeletons, 2 rancid remains and a ghost drop, with 2 surtling core stands and 20 yellow mushrooms. Every one of the dead is fought (see [Fights](#fights)), and each mushroom raises the farming skill of whoever picks it as picking one raises yours. 2 Vikings go, or from the Plains on one alone, who brings home as much as 2.

- Coins - 57
- Flinthead arrows - 21
- Yellow mushrooms - 20
- Feathers - 16
- Bone fragments - 14
- Amber - 5.7
- Rubies - 4.3
- Ectoplasm - 3
- Surtling cores - 2
- Silver necklaces - 0.9
- Skeleton trophy - 0.8
- Wooden protection idol - 0.4
- Wooden battle idol - 0.2
- Rancid remains trophy - 0.2
- Ghost trophy - 1 in 10
- Bronze protection idol - 1 in 11
- Bronze battle idol - 1 in 22

### Ghosts

What 2 ghosts, 3 skeletons and a rancid remains for each of them drop, at least 2, 3 and 1 - every one of the dead fought (see [Fights](#fights)). The numbers are for 2 Vikings, with 4 ghosts, 6 skeletons and 2 rancid remains - a third Viking brings half as much again.

- Ectoplasm - 12
- Bone fragments - 12
- Skeleton trophy - 0.6
- Ghost trophy - 0.4
- Rancid remains trophy - 0.2

### Frost Caves

What 1 frost cave chest, 3 ulvs, a cultist and 2 bats for each of them drop - every creature fought (see [Fights](#fights)) - and the 20 crystal formations and 5 strands of Fenris hair in the cave. The numbers are for the 3 Vikings it takes, with 3 chests, 20 crystal formations, 5 strands, 9 ulvs, 3 cultists and 6 bats.

- Crystals - 70
- Coins - 66
- Obsidian - 20
- Wolf fangs - 6.7
- Red jute - 6
- Fenris hair - 5
- Rubies - 3.1
- Leather scraps - 3
- Iron protection idol - 1.8
- Ulv trophy - 0.9
- Silver necklaces - 0.6
- Cultist trophy - 0.3
- Silver protection idol - 1 in 8
- Silver battle idol - 1 in 15

### Trolls

What half a troll and two thirds of a troll cave chest for each of them drop, at least 1 troll and 2 chests - every troll fought (see [Fights](#fights)) - and the 4 yellow mushrooms each picks in the cave, at least 12. The numbers are for 3 Vikings, with 2 trolls, 2 chests and 12 yellow mushrooms.

- Coins - 92
- Bone fragments - 15
- Stone - 15
- Wood - 15
- Yellow mushrooms - 12
- Troll hide - 10
- Leather scraps - 4.8
- Deer hide - 3.6
- Rubies - 1.8
- Troll trophy - 1
- Silver necklaces - 0.3
- Wooden protection idol - 1 in 12
- Wooden battle idol - 1 in 23
- Bronze protection idol - 1 in 58
- Bronze battle idol - 1 in 58

### Greylings

What 8 greylings for each of them drop - every one fought (see [Fights](#fights)). The numbers are for the 2 Vikings it takes, with 16 greylings.

- Resin - 16

### Greydwarfs

What 4 greydwarfs, a greydwarf shaman and half a greydwarf brute for each of them drop, at least 1 brute - every one fought (see [Fights](#fights)). The numbers are for 2 Vikings, with 8 greydwarfs, 2 shamans and a brute - 3 from the Plains on take on 12, 3 and 2, and bring home about half as much again.

- Wood - 14
- Resin - 11
- Stone - 10
- Greydwarf eyes - 6
- Pukeberries - 3
- Dandelions - 1
- Greydwarf trophy - 0.4
- Greydwarf shaman trophy - 0.2
- Greydwarf brute trophy - 0.1

### Fulings

What 2 fulings, 1 fuling archer and a third of a fuling berserker for each of them drop, at least 2, 1 and 1, the wild barley growing in the village, picked once, however many go, raising the Farming skill of whoever picks it, and 100 coins for each fuling totem they'd find, there and on the village's totem pole - what a Plains trader pays for one. They leave the totems themselves for you (see [Boss Drops](#boss-drops)). The numbers are for 3 Vikings, with 6 fulings, 3 archers and 1 berserker - 5 Vikings take on 10, 5 and 2, and bring home about 1.7 times as much of all but the barley and the coins for the totem.

- Coins - 139, 110 of them for totems
- Black metal scrap - 18
- Barley - 2
- Fuling trophy - 0.9
- Fuling berserker trophy - 1 in 20

### Eikthyr

What Eikthyr drops, but never his trophy - no boss's trophy ever comes home from a quest, and it never counts as you having killed him. The antlers go into the village's hidden store, where only the Vikings can use them (see [Boss Drops](#boss-drops)).

- Hard antlers - 3

The first of them takes 2 deer trophies from the village's chests and leaves them on his altar to summon him, as you would. A village with fewer goes hunting deer for their trophies first. Each deer drops one half the time, so one hunt nearly always brings back enough.

### Boss Drops

A village goes to kill the other bosses only when a destroyed piece of its own takes the boss's drop to build back and its hidden store holds too little of it - an Eternal Pyre in the Deep North takes Fader's kindled ribs, and a wisp fountain in the Mistlands Yagluth's torn spirit. A boss's drop never comes home as an item: it goes into the village's hidden store, a count kept on the village that you can't open and only the Vikings' building and crafting takes from, and a piece of the village's own that takes one puts it back in the store when it breaks, rather than dropping it (see [Repairing and Rebuilding](LOGIC.md#repairing-and-rebuilding) in LOGIC.md) - so a village whose pyre is destroyed builds it back from the ribs it dropped, and only goes after Fader for a piece the store has nothing for. As with Eikthyr, no boss's trophy comes home, and it never counts as you having killed them.

Vikings need nothing to summon a boss but Eikthyr, in villages and cities alike. Each kill brings home what the boss drops, into the village's store:

| Boss | Drop |
| --- | --- |
| Eikthyr | 3 hard antlers |
| The Elder | 1 swamp key |
| Bonemass | 1 wishbone |
| Moder | 10 dragon tears |
| Yagluth | 3 torn spirits |
| The Queen | 5 majestic carapaces |
| Fader | 5 kindled ribs |

An antler pickaxe takes a hard antler, so a village goes after Eikthyr when it needs a pickaxe and its store has no antler left. One kill of Fader keeps a village in ribs for 5 pyres. No village piece takes the swamp key, wishbone, dragon tear or majestic carapace yet, so a village goes after the Elder, Bonemass, Moder and the Queen only once one does.

Vikings leave what summons the other bosses for you to find. They never make it or bring it home from a quest - withered bones, dragon eggs, fuling totems, sealbreakers, bells and the fragments of both. For each fuling totem a hunt would find, they get 100 coins instead (see [Fulings](#fulings)).

They gather ancient seeds only for Heart of the Forest, which takes 5. [Breaking greydwarf nests](#greydwarf-nests) brings home as many as one trinket still needs, and they go into the hidden store. Any in the village's chests count too.

They still pick up any of these items they find lying on the ground, and put them in their chests like other loot. They sell them to a Wandering Trader who buys them, but for the 5 ancient seeds a Heart of the Forest takes (see [Trade With the Trader](JOBS.md#trade-with-the-trader) in JOBS.md). They sell any swamp key or wishbone in their chests too, since they raid crypts and mine silver without one.

### Bees

A wild hive for each of them. The numbers are for the 1 Viking it takes.

- Honey - 4.5
- Queen bees - 1.5

### Traders

Selling treasure, the first of them takes along the village's amber, amber pearls, rubies, silver necklaces, ancient coins and ancient gems and comes home with what the trader pays for them - every trader pays what it's worth, as they do you. They go to whichever trader's camp they get to soonest of those the village can sell to: Hildir's camp in the Meadows for any village, Haldor in the Black Forest from the Black Forest on, and the Bog Witch's camp in the Swamp from the Swamp on - so a Meadows village only ever sells to Hildir. Those who went name the trader when they talk about it. Buying something, they always go to Haldor, who sells it, paying what he asks you - 620 coins for a circlet, 950 for a strength belt, 1000 for wider pockets, 2000 for deeper pockets, 100 for 3 barrel hoops and 120 for each Ymir flesh, read from his own price list - with coins and treasure alike, which he takes at what it's worth. Unlike you, they don't need to have beaten the Elder before he sells them Ymir flesh, Moder before wider pockets, or the Queen before deeper ones.

- Selling treasure - coins for the treasure, at least 100 worth, since that's when they go
- Buying circlets and belts - the first of them, an NPC Viking when one went, takes along the coins in the chests that pay for what they buy, with treasure making up what's short, and buys as many as it pays for of what the trip is for, circlets first, then belts. Home again, they hand them out - one each to the Vikings of the village who lack them, themselves among them when they lack one too - and bring home the coins left over. Circlets go only to PC Vikings and a city's Jarl, and belts to PC Vikings first. In a city, belts go to the Merchant and the Smith first, then the Adventurers, then the other PC Vikings, then the other NPC Vikings, passing over anyone away or with no room to carry one. One with no one to give it to goes in a chest, where a Viking who lacks it takes it up - a city's Viking handing a belt on to whoever is first in that order (see [Take Up Better Gear](JOBS.md#take-up-better-gear) in JOBS.md). A Viking who gets a circlet wears it in place of a torch, and one who gets a belt puts it on, or carries it in their pack in the Mistlands, where their wisp light takes its slot
- Buying barrel hoops - the first of them, an NPC Viking when one went, takes along every coin and piece of treasure in the chests and buys as many hoops as the trip is for that it pays for, 3 a purchase, then brings them home with the coins left over and puts them away in the chests, where the Vikings take them to build their barrels back
- Buying Ymir flesh - the first of them, an NPC Viking when one went, takes along every coin and piece of treasure in the chests and buys as much Ymir flesh as the village's goal wants that it pays for, one a purchase, then brings it home with the coins left over and puts it away in the chests for the gear the goal makes
- Buying fireworks - the Merchant takes along every coin and piece of treasure in the chests and buys as many of the fireworks the city is short of as it pays for - the 2 its show's finale wants in the city's color, less those of its color it has, and each of the rest in the city's color half the time and any color, white among them, the rest. Hildir sells a city its colored fireworks ready made, at 60 coins to the white's 50. When the finale is a thunderstone and the city has none, they go on from Hildir's camp to whichever of Haldor's they get to soonest and buy one for 50 coins first, before any firework, so it's never left out when the coins run short - the road there, on to Haldor's and home from there making up the trip, with half their time at each camp. They bring them home with the coins left over and put them away in the Merchant's shop until they're needed
- Buying wider or deeper pockets - each Viking it buys them for takes along a share of the coins and treasure in the chests that pays for theirs - coins first, with treasure making up what's short, a piece never split - and comes home with a row more in their inventory, wider pockets the 5th row and deeper pockets the 6th, and the coins left over. Deeper pockets only go on top of wider ones, so a Viking without wider pockets gets those first

### Trading for Food

- They go to a village of the village's own biome or an easier one that has fields, or a Meadows village with pens, among the 6 nearest, whichever they get to soonest - or, with none in the world yet, to a village made up, 5 minutes away each way. The village they go to gives nothing up: none of its chests are touched, and its name is what they talk about - the nearest farm of the biome they go to whose name was settled in advance, or one of the mod's own names
- They go for as much food as brings the chests up to six for each Viking, and never fewer than 10: two thirds of it meals of their biome - its cauldron's meals at the level the village's biome gives it that are among the best foods the village can make (see [Fields](LOGIC.md#fields)), the three that the village can't make first, those taking something it neither grows nor keeps, then the strongest - shared out evenly, and the rest the ingredients those meals take that the village neither grows nor keeps, for its own cauldron. When the purse doesn't pay for it all, it pays for the same share of each meal first, then of each ingredient. They go for no more than the one of them who pays can carry home
- A village that grows nothing - one past the Meadows with no fields, like most in the Mountains - buys the three cheapest meals that give at least half the health of its cauldron's strongest, so its coins go further. In the Mountains that's minced meat sauce, deer stew and black soup, 11 to 13 coins each, where serpent stew costs 21. From the Mountains on, it buys onions too, for its own cauldron to make onion soup, until it has a stamina food for each Viking. An onion costs 2 coins, so the soup costs 6 rather than 16. When the purse doesn't pay for it all, it pays for the same share of each
- They pay with coins and treasure first, and with the goods the village has to spare for what those don't pay for - what the chests hold past a full stack of each, or past 20 wolf fangs and 5 wolf trophies, or past what the fields hold back to plant with when that's more (see [Tend the Fields](JOBS.md#tend-the-fields) in JOBS.md), dearest first. Food costs a coin for every 5 of its health and stamina, and anything else its price as goods: a coin for wood, stone, flint, resin, feathers, coal and bone fragments, 2 for fine wood, round logs, leather scraps, greydwarf eyes, flax and barley, 3 for deer hide and barley flour, 4 for copper, tin, linen thread and wolf fangs, 6 for wolf pelts, 8 for bronze and troll hide, 10 for iron and lox pelts, 15 for silver and wolf trophies and 20 for black metal. They only go for what the purse pays for, and bring home what it bought, in that order, with the coins left over, everything they took along spent

#### A City's Meals

A [city](CITIES.md#quests) low on food sends its Merchant, with an Adventurer along, to trade for the meals its own Vikings eat. It goes the way a village's trip does, but for this:

- They go for onion soup, cooked lox meat, cooked deer meat and bread, always the one the city has the fewest days of for those who eat it, until it's back to 3 days of meals. Meals already on their way home count, and it goes for no fewer than 10
- They pay with the city's coins past the 480 kept for spice, the 500 kept back for food among them, then with its treasure past the 10 each of rubies, amber, amber pearls and silver necklaces it keeps. They take along only what the meals cost, and never pay with the city's goods, which it sells for coins (see [Selling a City's Excess](#selling-a-citys-excess))
- The Merchant pays and carries the meals home, so they buy no more than the Merchant has room for. It never goes without the Merchant
- It comes after hunting and foraging, which take none of the Merchant's time. Between this trip and one for barley, whichever brings home more food for the time it takes goes first, 5 barley counting as a meal, since that much bakes a loaf of bread. The other waits until the Merchant is home

### Buying Barley

- A [city](PLAINS_CITIES.md#food)'s fields hold back enough barley to replant every barley spot, and its windmills grind none below that (see [How the City Judges "Enough"](CITYFOOD.md#how-the-city-judges-enough) in CITYFOOD.md). While it holds less, every grain goes back into the fields and no bread gets made, so the Merchant and an Adventurer go to buy the rest
- They go for as much barley as the city is short of what its fields hold back, counting what's in its chests, carried and lying about and what its quests out are bringing home - at least a stack (50), and only what its coins pay for at 2 coins each, the price trading for food gives barley (see [Trading for Food](#trading-for-food)). A trip buys only what the two can carry home, so a bigger shortfall takes more trips, one out at a time
- It goes while the city is low on food, unless trading for meals brings home more (see [A City's Meals](#a-citys-meals)), and pays with any of its coins past the 480 kept for spice, the 500 the Merchant keeps back for food among them, since barley is food
- They go to the nearest Plains village with fields, among the 6 nearest, whichever they get to soonest - or to a village made up 5 minutes away each way - as trading for food does, and that village gives nothing up
- Each takes along the coins for as much barley as they have room to carry home - evenly, with more for the one with more room - and carries it home, and they put it away in the Farmhouse's barley chests

### Buying Spice

The Merchant and an Adventurer go to the Bog Witch's camp in the Swamp for the Plains spice a [city](PLAINS_CITIES.md#food)'s feasts take. She sells it to them whether or not Yagluth is dead, though you have to have killed him.

- They go while the city holds under 3 days of spice (16), ahead of its other quests, low food or not, and buy up to a week's (40). A set of 5 is 160 coins, read from her own price list, so a new city's 999 coins pay for 6 sets
- They pay with any of the city's coins, then with its treasure past what it keeps, taking along only what the spice costs
- The city keeps 480 coins, or treasure worth as much, for its next 3 sets. Nothing but spice spends them, food included
- With less than that, its Adventurers go for coins ahead of every quest but the trip for spice, low food or not (see [Going for Coins](#going-for-coins)). They go on one such quest at a time, resting a quarter of a day between them. A burial chambers raid brings home 198 coins and treasure on average
- With more than 2,000 coins, they stockpile up to a full stack (100) when the city has little else to go on, once there's room for at least 4 sets. That leaves the 480 for spice and the 500 for food
- The spice goes in the Bakery's feast chest
- A [harbor](MISTLANDS_CITIES.md#buy) buys the Mistlands spice the same way, at 180 coins for 5, whether or not the Queen is dead. Its feasts take less, so it goes under 6, buys up to 14 and stockpiles up to 40. The 480 coins it keeps pay for its next 2 sets
- An [Ashlands city](ASHLANDS_CITIES.md) buys fiery spice as a harbor does its own, at 200 coins for 5, whether or not Fader is dead
- A [Deep North city](DEEP_NORTH_CITIES.md) buys Seasoning of the Gourd the same way, at 220 coins for 5, whether or not the Deep North's boss is dead

### Buying a Harbor's Supplies

A [harbor](MISTLANDS_CITIES.md#buy)'s Merchant and an Adventurer buy what the Mistlands have none of. Low food doesn't hold these trips back.

| Supply | From | They go under | And buy up to | What it's for |
| --- | --- | --- | --- | --- |
| Barley | A Plains village, 2 coins each | 72, 3 days | 168, a week | 3 for each Yggdrasil porridge, which the feasts and the mages take |
| Carrots | The same village, 8 coins each | 12, 3 days | 28, a week | The feasts |
| Honey | The same village, 9 coins each | 20, 2 batches of mead | 50, a stack | Mead |
| Bait | Haldor, 10 coins for 20 | 51, 3 days | 200, 2 stacks | Fishing |

- Barley, carrots and honey come home from one trip. When it's low on one, they buy all three
- What's on its way home counts, and only one trip for bait and one to a village are out at a time
- They pay with the harbor's coins past the 480 kept for spice, then with its treasure past what it keeps. When that doesn't pay for all three, they buy less of what they want the most of
- The Merchant carries what the village sells them, so they buy no more than the Merchant has room for, and go for no fewer than 10 in all
- They go to the same villages as for [barley](#buying-barley)
- No one eats the carrots raw, even while food is low

### Selling a City's Excess

- A [city](CITIES.md#merchant) keeps as much wood as its wood chests hold, 2,200, and half a chest - 12 stacks - of its stone, feathers and resin, and sells the rest. While a wandering trader is in town, the Merchant sells it to them, along with the city's spare treasure, idols, surtling cores, trophies, fine wood, core wood and food (see [Trade With the Trader](JOBS.md#trade-with-the-trader) in JOBS.md). Otherwise the Merchant and an Adventurer take it on a quest, once a day at most, until the Shop's three coin chests are full (71,928 coins)
- They go through one of the portal hub's portals, picked at random, to the village on its other side, and come home out of it - a very short trip: about a minute selling, plus the short walk from the portal on the far side to the village and back. With the portals off or none of them joined, they walk there, or to a village made up 5 minutes away each way. The village they go to gives nothing up, and its name is what they say there
- Each takes along as much of the excess as they can carry, leaving 50 weight free for what they pack, in the order wood, stone, feathers, resin, and comes home with a coin for each, the price trading for food gives them (see [Trading for Food](#trading-for-food))
- A Plains city also keeps up to 400 tar, which it gathers near the last of [its order](#a-citys-order), for as much as it's short of 400 (see [Tar Pits](#tar-pits)). It sells the tar past 200 to a wandering trader in town and to players in its Merchant's shop (see [The City's Merchant](TRADER.md#the-citys-merchant) in TRADER.md), but never takes it on a Sell excess quest
- Linen thread past 200 it sells the same way as tar. Its Weaver [spins it](JOBS.md#grind-and-spin) from the farms' flax, so it never buys any

### Greydwarf Nests

What 2 greydwarf nests, 3 greydwarfs, a greydwarf shaman and half a greydwarf brute for each of them drop, at least 1 brute - every creature fought (see [Fights](#fights)). A village goes for the 5 ancient seeds and the shaman trophy Heart of the Forest takes. Each nest drops a seed. They bring home only as many as one trinket still needs, into the village's hidden store where you can't take them (see [Boss Drops](#boss-drops)). The numbers are for 2 Vikings, with 4 nests, 6 greydwarfs, 2 shamans and a brute.

- Ancient seeds - 4
- Greydwarf shaman trophy - 0.2
- And what the greydwarfs drop, as for [Greydwarfs](#greydwarfs)

### Fenrings

What a fenring for each of them drops - every one fought (see [Fights](#fights)). The numbers are for 2 Vikings, with 2 fenrings.

- Wolf fangs - 3
- Fenring trophy - 0.2

### Stone Golems

What a third of a stone golem for each of them drops, at least 1 golem - fought (see [Fights](#fights)). The numbers are for 3 Vikings, with 1 golem.

- Crystals - 10
- Stone - 7.5
- Stone golem trophy - 1 in 20

### Seekers

What 2 seekers and half a seeker soldier for each of them drop, at least 1 soldier - every one fought (see [Fights](#fights)). The numbers are for 3 Vikings, with 6 seekers and 1.5 soldiers.

- Carapace - 13.5
- Bug meat - 11
- Mandibles - 2.3
- Seeker trophy - 0.3
- Seeker soldier trophy - 1 in 13

### Putrid Holes

What a third of a Morgen for each of them drops, at least 1 - fought (see [Fights](#fights)) - a molten core stand each, picked for its core, and a stone chest each, the hole's 3 holding most of its coins. The numbers are for 3 Vikings, with 1 Morgen, 3 stands and 3 chests.

- Coins - 245
- Carapace arrows - 12
- Charred bones - 12
- Molten cores - 5.5
- Ashwood - 2.5
- Morgen sinew - 1.5
- Morgen heart - 0.8
- And now and then a protection or battle idol, or a Morgen trophy

### Infested Mines

What they find clearing a whole mine, the same however many go. The game builds each mine differently, so these are an average mine's:

- 16 seekers, 1 seeker soldier and 22 ticks
- 34 seeker broods, from about 50 eggs on the ground and ceiling. Half the eggs hatch as someone comes near or smashes them, and half the broods drop royal jelly
- 7 piles of royal jelly, 5 in each
- 4 black core stands, 2 of the Dvergr's chests and 1 treasure pile, a heap of their coins
- 2 crystals with a sealbreaker fragment in each. They leave the fragments for you, and find a black core in place of each

They fight every creature there (see [Fights](#fights)). On average, that brings home:

- Coins - 202
- Royal jelly - 52
- Carapace - 27
- Bug meat - 25.5
- Blood clots - 22
- Needle arrows - 12.7
- Sausages - 5.7
- Black cores - 6
- Minor healing meads - 1.9
- Minor stamina meads - 1.9
- Poison resistance meads - 1.9
- Mandibles - 1.5
- Tick trophy - 1.1
- Seeker trophy - 0.8
- Hooks - 0.8
- Dvergr tankards - 0.2
- Wooden greatswords - 0.2
- And now and then a protection or battle idol, or a seeker soldier's trophy

A [harbor](MISTLANDS_CITIES.md#blood-clots-and-royal-jelly) raids mines for its royal jelly and blood clots:

| Find | They go with at most | Ahead of its goal under | It keeps |
| --- | --- | --- | --- |
| Royal jelly | 148 | 78, 3 days | 200 |
| Blood clots | 28 | 12, 3 days | 50 |

- What's on its way home counts, and it never goes while another raid on a mine is out, even one for coins
- No one eats the royal jelly raw, even while food is low

### Charred Fortresses

What 1 of the fortress's chests, 2 molten core stands and a Charred warrior for each of them drop or give, and 5 Charred marksmen and 3 Charred warlocks for every 4 of them, at least 1 of each - every Charred fought (see [Fights](#fights)). The fortress has 4 chests, so 4 Vikings go, never more. Its ballistas aren't part of the fight. The numbers are for 4 Vikings, with 4 chests, 8 stands, 5 marksmen, 3 warlocks and 4 warriors.

- Coins - 1041
- Charred bones - 46
- Flametal ore - 45
- Molten cores - 11
- Charred skulls - 4.5
- Bloodstone - 2
- Iolite - 2
- Jade - 2
- Celestial feathers - 0.5
- And now and then a protection or battle idol, or a Charred trophy

### Mörkhalla

What 1 ancient chest, 1 Mörkhalla chest, 1 gem lying about the halls, 2 captive fulings, half a Krigen, a third of a Hexen and a shapeless pulp for each of them drop or give, at least 1 Krigen and 1 Hexen - every creature fought (see [Fights](#fights)). The Dvergr there are left be, since only players can anger them. Most of what it's worth is treasure - ancient coins and the gems Draumyx, Grimvarn, Solryth and Veydris - which the village sells or spends at Haldor's. The numbers are for 3 Vikings, with 3 ancient chests, 3 Mörkhalla chests, 3 gems, 6 captive fulings, 2 Krigen, 1 Hexen and 3 shapeless pulps.

- Coins - 45
- Ancient coins - 41
- Charred arrows - 14
- Bronze - 7.7
- Copper - 7.7
- Tin - 7.7
- Lingonberries - 6.6
- Leather straps - 4
- Nornathread - 2
- Black cores - 1.9
- Draumyx - 1.8
- Grimvarn - 1.8
- Solryth - 1.8
- Veydris - 1.8
- Medium healing meads - 1.7
- Medium stamina meads - 1.7
- Minor eitr meads - 1.7
- Dead pulp - 1.5
- Memorial coal - 0.4
- Shapeless pulp trophy - 0.3
- Krigen trophy - 0.2
- And now and then a protection or battle idol, a Hexen trophy, Bloodgold keys or a mold of Krigen or Hexen armor

### Lava Blobs

What 4 lava blobs for each of them drop - every one fought (see [Fights](#fights)). The numbers are for 2 Vikings, with 8 blobs.

- Sulfur - 12
- Proustite powder - 12
- Lava blob trophy - 0.8

### The Jotnar

What a Hexen and half a Krigen for each of them drop, at least 1 Krigen - every one fought (see [Fights](#fights)). The numbers are for 3 Vikings, with 3 Hexen and 1.5 Krigen.

- Nornathread - 6
- Leather straps - 3
- Hexen trophy - 0.3
- Bloodgold keys - 0.3
- Memorial coal - 0.3
- Krigen trophy - 0.15
- And now and then a mold of Hexen or Krigen armor

### Eyeless Ones

What 2 eyeless ones for each of them drop - every one fought (see [Fights](#fights)). The numbers are for 2 Vikings, with 4 eyeless ones.

- Long claws - 6
- Mold keys - 2
- Eyeless one trophy - 0.4

### Bears

What a bear for each of them drops - every one fought (see [Fights](#fights)). The numbers are for 3 Vikings, with 3 bears.

- Bear hide - 13.5
- Bear meat - 7.5
- Bear paws - 3
- Bear trophy - 0.3

### Viles

What a vile for each of them drops - every one fought (see [Fights](#fights)). The numbers are for 3 Vikings, with 3 viles.

- Bear meat - 7.5
- Vile ribcages - 6
- Bear hide - 4.5
- Rotten meat - 3.6
- Vile trophy - 0.3

### Tar Pits

What 2 small tar piles and a growth for each of them give, with a third of a big tar pile each, at least 1 - every growth fought (see [Fights](#fights)). It's for the darkwood poles of the docks in the Plains and the Mistlands, which take a tar each (see [Boats](LOGIC.md#boats)). The numbers are for 3 Vikings, with 6 small piles, 1 big pile and 3 growths.

- Tar - 42 (24 from the small piles, 15 from the big one and 3 from the growths)
- Growth trophy - 0.3

### Sap

What a [harbor's](MISTLANDS_CITIES.md#sap) 10 extractors on ancient roots hold when they get there, up to 100. A new harbor's are full.

- An extractor holds 10 sap and draws 1 a minute from its root
- A root holds 50 sap and grows back about 4.5 a game day
- They move an extractor to a new root when its root won't fill it by the next day
- The extractors are out of your sight, so you can't find or take them
- What they can't carry stays in the extractors

### Rock Spires

A [harbor](MISTLANDS_CITIES.md#grappling-hooks) short of a hook for its next grappling hook sends one Viking up to the top of a rock spire on a valkyrie. It's the only quest that always flies, since no road leads up there.

- The trip takes about 5 minutes for a spire 1 km away: a minute to fly off, a minute each way and 2 minutes there
- 3 spires in 4 have a chest on top with a seeker guarding it, and 6 chests in 7 hold a hook
- With no hook on the first, they fly on to the next, 4 at most. That takes 1 minute 30 seconds each, and 98 trips in 100 come home with a hook
- They ride a valkyrie of the harbor's that's home with 30% of her health or more. With none, the city goes to an [infested mine](#infested-mines) for the hook
- They take no cart, and pick nothing on the way

On average, a trip brings home:

- Coins - 36
- Needle arrows - 8.2
- Hooks - 1
- Wooden greatswords - 0.4
- What the seekers drop
- And now and then a protection or battle idol

### Abominations

What a third of an abomination for each of them drops, at least 1 - every one fought (see [Fights](#fights)). The numbers are for 3 Vikings, with 1 abomination.

- Roots - 5
- Guck - 4
- Abomination trophy - 0.5

### Writhans

What 2 writhans for each of them drop - every one fought (see [Fights](#fights)). The numbers are for 2 Vikings, with 4 writhans.

- Writhan roots - 6
- Writhan trophy - 0.4

### Gjall

What a gjall and 3 ticks drop, all of them fought (see [Fights](#fights)). A gjall drops 3 eggs at once, and a tick hatches from each.

- Blood clots - 3
- Bilebags - 1
- Gjall trophy - 0.3
- Tick trophy - 0.15

### Elaking

What an Elaking and half a lantern-bearing Elaking for each of them drop, at least 1 of each - every one fought (see [Fights](#fights)). The numbers are for 3 Vikings, with 3 Elaking and 2 lantern bearers.

- Elaking hair bundles - 7.5
- Mold keys - 1
- Elaking trophy - 0.5

### Barka

What half a Barka for each of them drops, at least 1 - every one fought (see [Fights](#fights)). The numbers are for 3 Vikings, with 2 Barka.

- Frozen branches - 2
- Barka trophy - 0.2

### Bonemaw Serpents

They sail out on the Ashlands sea in the village's boat to where its water runs deep, and fight what a quarter of a Bonemaw serpent for each of them drops, at least 1 - every one fought (see [Fights](#fights)). The numbers are for 4 Vikings, with 1 serpent.

- Bonemaw teeth - 9
- Bonemaw meat - 7
- Bonemaw trophy - 0.3

### The Deep North's Ruins

They go to whichever they get to soonest of the Deep North's memorial places, the Hole the Elaking crawl out of and the winding tunnels, and work through what 2 buried memorial chests, 1 hole and 1 pile of rubble for each of them, and half a timber hall chest, at least 1, give - fighting an Elaking for each of them (see [Fights](#fights)). The numbers are for 3 Vikings, with 6 memorial chests, 3 holes, 3 piles, 2 timber hall chests and 3 Elaking.

- Molds of Nord weapons and shields - 10 in all, about 0.7 of each of the 15
- Timberwood - 7
- Elaking hair bundles - 4.5
- Tasty mead - 3
- Molds of Nord staffs - 1.9
- Mold keys - 1.3
- Bear meat - 2
- Onions - 2
- Bread - 1.5
- Silver necklaces - 1
- Iron scrap - 0.7
- Elaking trophy - 0.3
- And now and then a flametal protection or battle idol

## Forsaken Powers

PC Vikings on a quest use the forsaken powers they know out there, the way they do in the world (see [Forsaken Powers](LOGIC.md#forsaken-powers) in LOGIC.md): each use reaches everyone on the quest and lasts 5 minutes, and the one who used it can't use another power for 20 minutes. They don't use one in the village as they leave. Out there they use:

- In a fight, the powers a Viking in the world would pick for it, counting the creatures that come at them at once, and at least 2 when they fight more than one, since the rest keep coming: none against a single creature or only the Meadows' creatures, and otherwise the Queen's against poison, Fader's against fire, Moder's against frost, then Yagluth's, Bonemass's and the Elder's against 3 or more at once, and the Elder's when the fight without powers would harm any of them by a tenth of their health or more after their healing meads - like raiding burial chambers, where the rancid remains' poison calls for the Queen's and the harm for the Elder's
- Mining or cutting trees, the Elder's, which has pickaxes and axes hit 60% harder
- Foraging, but not for wood or flint, or finding bees, Yagluth's, which raises Farming by 25 levels, so they find more
- Each as soon as one who knows it is ready, those who know it taking turns through work or a fight longer than 5 minutes. When two know a power, the one who knows fewer of the others wanted uses it, keeping the other free for theirs

What the powers do out there:

- In a fight, each counts for the share of it the power is on them: Bonemass's resistance to blunt, slash and pierce, Moder's to frost, the Queen's to poison, Fader's to fire and Yagluth's to lightning go into their resistances the way the game merges a power's with your armor's, and Yagluth's 10% more damage into their swings and an Elsa's spells
- The Elder's heals them 30% faster while it's on them, and what it heals more while the fight or the work harms them counts against their chance of dying, the way a healing mead's healing does
- At work, the Elder's and Yagluth's count for the share of the work they're on them - mining or chopping going 60% faster while the Elder's is, which takes less time and wears their tools less

And on the road:

- A quest that calls for none of these powers, or whose Vikings know none of those it calls for, uses Moder's both ways, those who know it taking turns as soon as each is ready again, getting them along 10% faster while it's on them
- A quest that keeps its powers for the work never uses Moder's on the way there. Once the work and the fight are done, those still ready use it on the way home, and a Moder's used in the fight that hasn't worn off - against a frost cave's cold, say - speeds them home for the time it has left
- They're due back as much sooner, and the server's own plan of their road, where they really go, runs as much faster

Coming home:

- One who used a power out there still can't use another until 20 minutes after they last used one, so one who used Moder's on the way home has the rest of their cooldown left
- The PC Vikings on the quest learn the powers they were under, the same as one given a power in the world
- One still under Moder's as they come home has it for the time it has left

## How Hurt They Come Home

The quests that kill creatures are worked out as fights, by the Vikings' own gear - see [Fights](#fights). Each of the other tables goes by the biome a Viking is geared for (see [Quests Beyond the Village's Biome](#quests-beyond-the-villages-biome)) - the quest's own biome and the two after it - and for the fewest and the most of them that go, like "2:" and "3:", gives the harm a Viking takes, how much of their health is still missing when they get home ("hurt after"), and their chance of dying out there. A Viking's harm doubles for each biome the quest is harder than their gear and halves for each easier, and goes down with more of them along - rounded down to a whole percent, so far easier quests do none. The harm is a share of a Viking's own max health on the quest - what their food gives them out there (see [LOGIC.md](LOGIC.md#eating)) - so it's the same share however well they're fed, while a better-fed Viking has more health to lose it from and heals faster on the way home. In a fight it's worked out at the health shown. Their harm is spread over their time at the work, and their food heals them through it and on the way home the way it does at home - its healing every 10 seconds, while they're below their max health - so a Viking with good food comes home with little of it left and one who went hungry with all of it. The "hurt after" columns are for a Viking who heals 70% of it on the way home. One who falls below half their health drinks a healing mead if they took one - the weakest that heals all they're missing, or else the strongest - and another only once the last one's effect is over, 2 minutes for the minor, medium and major meads, as for you. Harm past what they have leaves them at 10% of their health. The hunts are for a full day's hunting - 10 prey's time, or the 8 that 3 lox take in the Plains - and go by the biome they hunt in, for the fewest and most hunters a village of that biome sends.

A Viking can die on a quest, though it's rare: 7.5% for the square of the share of their health the quest harms them by, less what the healing meads they drink there heal, and never when that's under 1% - shown as "-" - so only a quest that takes more than a third of their health can kill them, like raiding burial chambers with a bronze spear, at 2.4%. One who dies doesn't come home: the others mourn them by name as they get back, the village remembers them, the neighbors hear of it, and in time another Viking comes in their place - what they carried, and any tool they took, is lost with them. A city also hands on their place, as for a death at home (see [The People](LOGIC.md#the-people) in LOGIC.md). A Viking whose gear is so far behind the quest that they'd be expected to lose all their health never goes on it - like one in the Meadows' gear mining silver, or one who'd lose it all in a quest's fight beside others as strong as them, after the healing meads they'd take along, like one with only a bronze mace and no mead against trolls, who shrug off blunt damage - and the quest waits for enough Vikings who can.

### Fights

A quest that kills creatures - raiding sunken crypts, burial chambers, frost caves, greydwarf nests, putrid holes, infested mines, charred fortresses, Mörkhalla and the Deep North's ruins, hunting ghosts, trolls, fulings, greylings, greydwarfs, fenrings, stone golems, seekers, lava blobs, the jotnar, eyeless ones, bears, viles, abominations, writhans, gjall, the Elaking, Barka and Bonemaw serpents, gathering tar, and killing Eikthyr, the Elder, Bonemass, Moder, Yagluth, the Queen and Fader - works out the fight as it sets out. They fight every creature they bring home the drops of, as many as [What They Bring Back](#what-they-bring-back) lists - like 3 draugr, half a draugr elite and a blob for each of them in a sunken crypt. The fight goes by each creature's own health, resistances and attacks and each Viking's weapons, skills, armor, shield and health:

- The creatures come at them a few at a time, one of each kind in turn: the dead of a crypt or burial chamber, greylings, lava blobs, the jotnar, eyeless ones, Mörkhalla's captive fulings, jotnar and shapeless pulps, writhans and the Elaking of the Deep North's ruins in twos, a frost cave's beasts and cultists, fulings, greydwarfs, at their nests too, seekers, an infested mine's too, a charred fortress's Charred and the Elaking in threes, and trolls, fenrings, stone golems, Morgen, bears, viles, abominations, gjall, Barka, Bonemaw serpents and Eikthyr alone. The Vikings bring down one at a time while the rest keep attacking
- Each Viking swings every 1.6 seconds with whatever hits the creature hardest through its resistances - their best melee weapon, their bow at 60% of its damage since it shoots more slowly, or their fists when they have neither - scaled by their skill with it the way yours is, as hard as yours would hit, and 75% of their swings land. Against a gjall, only their bow, crossbow or staff counts
- A Viking named Elsa casts her spells between her swings (see [Ice Spells](PROGRESSION.md#ice-spells) in PROGRESSION.md), as hard as her own biome's, at the middle of what her Elemental Magic rolls, and 75% of them land too. She casts Icebolt half the times it's ready, every 8 seconds, since the other half her enemy is too close for it, and Nova every 15 seconds while 2 or more of the creatures coming at once are still up, catching every one of them - so in threes, two thirds of the time, catching 2.5 on average. She swings only in the time she isn't casting: 1.5 seconds for each Icebolt and 1.7 for each Nova, with the rest before she takes up her weapon again. Neither spell counts against a creature immune or very resistant to frost
- Ticks and seeker broods are weak, and come in swarms of up to 6, apart from the rest. Each Viking takes on one at a time, bringing down no more than one with a hit
- A mage whose spell blasts, like a Staff of Embers' fireball, catches every one of a swarm that's still up. Their first blast lands before the swarm reaches anyone, 75% of the time, so with a mage along, ticks and broods do hardly any harm. They then cast every 5 seconds, or fight with their knife when that brings down more
- A PC Dvergr mage throws their strongest spell at whatever comes, a fireball or an Icebolt every 6 seconds. Both blast a swarm the same way
- Each creature uses each of its attacks as often as its own interval between them lets it, never more than once every 2 seconds, and 30% of them land. A creature that spawns with one of a few weapons, like a draugr's axe or bow, is weighed by the chance it has each. An attack that strikes all around, like Eikthyr's stomp or a blob's, hits every Viking, and the rest go to the strongest more - each Viking draws them by the square of how many of its hits they could take, their health over what a hit deals them through their shield and armor, so the strongest steps in front, losing a bigger share of their health to spare the rest: a Viking who could take twice as many hits draws 4 times as many, so one from a harder biome than the village's keeps the others on the quest safer. Alike Vikings share them evenly, and one a hit can't hurt at all draws every one of them. Poison, fire and spirit damage harm over time, and a new dose only takes the place of the last, so each attack's lands once at most
- A Viking with a shield blocks more of the hits that land the better their Blocking skill - 13% in the middle of the Meadows' range, 17% in the Black Forest's, 21% in the Swamp's, 25% in the Mountains' and 28% in the Plains', up to 42% at 100. Those go through its block power first, the way a block does for you - and every hit then goes through their armor, the way yours does. The world's player and enemy damage rates scale both sides' hits, and every creature counts as one with no stars
- A PC Viking dodges a share of the hits that would take 30% of their max health, by their Dodge skill (see [Dodging](PROGRESSION.md#dodging) in PROGRESSION.md)
- A Viking's trinket counts for the share of the fight its effect would be running, filling at about one adrenaline a second - a hit landed or blocked each second - so Iron Brooch, with 30 seconds of effect for 65 adrenaline, runs about a third of it: its 50 heal counts once, as 50 more health, and its 20 armor, a resistance's share of damage taken off and a damage or skill bonus for the weapon they fight with count for that share (see [Trinkets and Adrenaline](LOGIC.md#trinkets-and-adrenaline))
- A Viking drinks the healing meads they'd take along as the fight wears them down - the ones they carry for a quest already, then the chests', up to 2 - each time it leaves them below half their health and the last one's effect is over, the best of them healing as much as it heals, up to their full health. The fight's harm is spread evenly over it for this, and a mead's healing over 10 seconds counts at once. It's what's left after the meads that keeps a Viking home when they'd be expected to lose all their health
- Against creatures that poison, a Viking who doesn't resist poison drinks a poison resistance mead as the fight starts, one of their own or one from the chests. Its resistance counts for the first 10 minutes of the fight, less the share the Queen's power is on them. One who leaves without the mead takes the full harm
- The forsaken powers they use in the fight count for the share of it they're on them (see [Forsaken Powers](#forsaken-powers))
- The work there takes as long as the fight when that's longer than the quest's own, and a fight that would never end stops at half an hour. What it harms them by comes home the same as any quest's harm, the meads they really took along healing them through it, and their chance of dying out there goes by it the same way - as a share of their max health on the quest, from the food they eat out there, less what those meads heal

The numbers below are for Vikings alike, at the middle of their biome's skills - 6.5 in the Meadows, 19 in the Black Forest, 31 in the Swamp, 44 in the Mountains and 56 in the Plains - blocking at the same skill, using the forsaken powers Vikings of their gear's biome know (see [Forsaken Powers](#forsaken-powers)): Bonemass's in a frost cave and against goblins, as 3 come at once, and Yagluth's there too for Plains Vikings. The Elder's, which they also use in every fight here that harms them by a tenth of their health or more, heals them faster rather than taking any harm off, so it changes none of these numbers - and a quest that harms them less, or fights a single enemy like Eikthyr, uses no power in its fight. Fight is how long it takes in all.

### Kill Eikthyr

The Meadows, always 2 of them. Eikthyr has 500 health and no resistances, gores for 20 pierce every 5 seconds, charges for 15 lightning every 25 and stomps all around for 15 lightning every 40.

| Viking's gear | Fight | 2: harm | 2: hurt after | 2: died |
| --- | --- | --- | --- | --- |
| Meadows rags, flint spear and wood shield, 50 health | 61 s | 76% | 22.8% | 4.3% |
| Meadows leather, flint spear and wood shield, 70 health | 61 s | 40% | 12% | 1.2% |
| Black Forest troll leather, bronze mace and bronze buckler, 115 health | 30 s | 4% | 1.2% | - |

### Raid Burial Chambers

The Black Forest - 8 skeletons, 2 rancid remains and a ghost, for 2 Vikings or for one alone from the Plains on. Skeletons have 40 health, are weak to blunt and resist pierce, and swing swords for 25 slash or shoot bows for 20 pierce. Rancid remains have 100 health, the same weaknesses, and swing maces for 20 blunt and 30 poison. Ghosts have 60 health, resist slash, blunt and pierce, are weak to spirit, and slash for 25.

| Viking's gear | 2: fight | 2: harm | 2: hurt after | 2: died |
| --- | --- | --- | --- | --- |
| Black Forest troll leather, bronze mace and bronze buckler, 115 health | 28 s | 22% | 6.6% | - |
| Black Forest troll leather, bronze spear and bronze buckler, 115 health | 69 s | 56% | 16.8% | 2.4% |
| Swamp root armor, iron mace and banded shield, 155 health | 15 s | 4% | 1.2% | - |

### Hunt Ghosts

The Black Forest - 2 ghosts, 3 skeletons and a rancid remains each, in the same burial chambers (see [Raid Burial Chambers](#raid-burial-chambers)).

| Viking's gear | 2: fight | 2: harm | 2: hurt after | 2: died |
| --- | --- | --- | --- | --- |
| Black Forest troll leather, bronze mace and bronze buckler, 115 health | 46 s | 35% | 10.5% | - |
| Black Forest troll leather, bronze spear and bronze buckler, 115 health | 81 s | 68% | 20.4% | 3.5% |
| Swamp root armor, iron mace and banded shield, 155 health | 26 s | 8% | 2.4% | - |

### Hunt Trolls

The Black Forest, always 3 of them - 2 trolls, at 600 health, resistant to blunt and weak to pierce, punching for 60, slamming for 70 and throwing for 50, or swinging a log for 60-70. A Viking with the bronze mace goes only with a healing mead to take along.

| Viking's gear | 3: fight | 3: harm | 3: hurt after | 3: died |
| --- | --- | --- | --- | --- |
| Black Forest troll leather, bronze mace and bronze buckler, 115 health | Stays home - 106% | | | |
| Black Forest troll leather, bronze spear and bronze buckler, 115 health | 32 s | 35% | 10.5% | - |
| Swamp root armor, iron mace and banded shield, 155 health | 53 s | 38% | 11.4% | 1.1% |
| Swamp iron armor, iron mace and banded shield, 155 health | 53 s | 23% | 6.9% | - |

### Raid Sunken Crypts

The Swamp - 3 draugr, half a draugr elite and a blob each, at least 1 draugr elite. Draugr have 100 health and swing axes for 48 slash or shoot bows for 48 pierce, draugr elites have 200 and swing swords for 58 slash, and blobs have 50 and splash everyone near for 90 poison, which the root armor's helmet resists.

| Viking's gear | 3: fight | 3: harm | 3: hurt after | 3: died | 5: fight | 5: harm | 5: hurt after | 5: died |
| --- | --- | --- | --- | --- | --- | --- | --- | --- |
| Swamp root armor, iron mace and banded shield, 155 health | 31 s | 28% | 8.4% | - | 27 s | 21% | 6.3% | - |
| Swamp iron armor, iron mace and banded shield, 155 health | 31 s | 36% | 10.8% | - | 27 s | 32% | 9.6% | - |
| Plains lox armor, black metal sword and black metal shield, 195 health | 16 s | 16% | 4.8% | - | 15 s | 15% | 4.5% | - |

### Raid Frost Caves

The Mountains, always 3 of them - 3 ulvs, a cultist and 2 bats each. Ulvs have 50 health and bite for 80 slash or claw for 70, cultists have 200, are immune to fire and claw for 35 slash and 40 fire or spit flames for 50 fire, and bats have 10, resist slash, blunt and pierce, and bite for 20.

| Viking's gear | 3: fight | 3: harm | 3: hurt after | 3: died |
| --- | --- | --- | --- | --- |
| Mountains fenris armor, wolf fang spear and silver shield, 175 health | 17 s | 11% | 3.3% | - |
| Mountains fenris armor and draugr fang bow with obsidian arrows, 175 health | 20 s | 17% | 5.1% | - |
| Plains lox armor, black metal sword and black metal shield, 195 health | 11 s | 3% | 0.9% | - |

### Hunt Goblins

The Plains - 2 fulings, a fuling archer and a third of a berserker each. Fulings and archers have 175 health and hit for 85 with clubs, swords and spears, or 45 blunt and 45 fire with torches, and berserkers have 800 and hit for 130.

| Viking's gear | 3: fight | 3: harm | 3: hurt after | 3: died | 5: fight | 5: harm | 5: hurt after | 5: died |
| --- | --- | --- | --- | --- | --- | --- | --- | --- |
| Plains lox armor, black metal sword and black metal shield, 195 health | 22 s | 18% | 5.4% | - | 23 s | 11% | 3.3% | - |
| Plains padded armor, black metal sword and black metal shield, 195 health | 22 s | 11% | 3.3% | - | 23 s | 7% | 2.1% | - |

### Hunt Greylings and Greydwarfs

The Meadows' greylings, 8 for each of them, and the Black Forest's greydwarfs - 4 greydwarfs, a shaman and half a brute each - fought by the same rules as the rest.

### Hunt in the Meadows

| Viking's gear | 1: harm | 1: hurt after | 1: died | 3: harm | 3: hurt after | 3: died |
| --- | --- | --- | --- | --- | --- | --- |
| Meadows | 10% | 3% | - | 5% | 1.5% | - |
| Black Forest | 5% | 1.5% | - | 2% | 0.6% | - |
| Swamp | 2% | 0.6% | - | 1% | 0.3% | - |

### Hunt in the Mountains

| Viking's gear | 1: harm | 1: hurt after | 1: died | 3: harm | 3: hurt after | 3: died |
| --- | --- | --- | --- | --- | --- | --- |
| Mountains | 10% | 3% | - | 5% | 1.5% | - |
| Plains | 5% | 1.5% | - | 2% | 0.6% | - |
| Mistlands | 2% | 0.6% | - | 1% | 0.3% | - |

### Hunt in the Plains

| Viking's gear | 3: harm | 3: hurt after | 3: died | 5: harm | 5: hurt after | 5: died |
| --- | --- | --- | --- | --- | --- | --- |
| Plains | 8% | 2.4% | - | 6% | 1.8% | - |
| Mistlands | 4% | 1.2% | - | 3% | 0.9% | - |
| Ashlands | 2% | 0.6% | - | 1% | 0.3% | - |

### Hunt in the Mistlands

| Viking's gear | 3: harm | 3: hurt after | 3: died | 5: harm | 5: hurt after | 5: died |
| --- | --- | --- | --- | --- | --- | --- |
| Mistlands | 10% | 3% | - | 7% | 2.1% | - |
| Ashlands | 5% | 1.5% | - | 3% | 0.9% | - |
| Deep North | 2% | 0.6% | - | 1% | 0.3% | - |

### Hunt in the Ashlands

| Viking's gear | 3: harm | 3: hurt after | 3: died | 5: harm | 5: hurt after | 5: died |
| --- | --- | --- | --- | --- | --- | --- |
| Ashlands | 10% | 3% | - | 7% | 2.1% | - |
| Deep North | 5% | 1.5% | - | 3% | 0.9% | - |

### Hunt in the Deep North

| Viking's gear | 3: harm | 3: hurt after | 3: died | 5: harm | 5: hurt after | 5: died |
| --- | --- | --- | --- | --- | --- | --- |
| Deep North | 10% | 3% | - | 7% | 2.1% | - |

## Where They Go and How Long They're Gone

- On a trip to trade - selling treasure, buying from Haldor, trading for food or buying barley - with you near where they trade as their 2 minutes there start, you see them there: they walk in out of sight from 35 meters back along their road, go up to the trader - or the fire of the village they trade food or barley with - and face it, saying what they're there for, the trader greeting them once, and talk now and then until their time there is up (see [Where They Trade](DIALOG.md#where-they-trade) in DIALOG.md). Then they walk off 35 meters along their road home and on away from you, and are gone once no player is within 40 meters. They're only shown there, never along the rest of their road. What you see stands in for them: the quest goes on as it would have, so they can't be hurt there and their packs can't be opened, and what they bring home was worked out as they left
- A quest that goes to a kind of place - crypts, troll caves, fuling villages, traders, Eikthyr's altar - looks at the nearest 6 of them in a straight line. One that goes to ground of a biome looks for the nearest dry ground of it each of 8 ways out from the village, up to 6 km, as far as twice the nearest found. A sea hunt looks for deep water instead
- A [city](CITIES.md#quests)'s quests look around the far ends of its joined portals too - the nearest 6 places of the kind to each, traders and villages to trade with among them, or ground of the biome up to 1,500 meters from it. That's any joined portal inside its walls, the hub's first, up to 6 of them. A quest for ore or metal scrap only looks past portals that take it
- A city's foragers going to the Meadows use its portal to a Meadows village whenever there's ground to forage near its far end, even when other Meadows ground is sooner by road or sea. Selling a city's excess always goes through one of the hub's portals (see [Selling a City's Excess](#selling-a-citys-excess)). Every other quest takes the soonest way
- A city's hunters and foragers, and any quest going to ground near a portal's far end, keep at least 150 meters from the middle of other villages, and 30 meters from another city's walls and farms
- The server plans the road to whichever of those they can get to soonest - over land, keeping out of biomes harder than the village's where there's a way around, across the sea in the best boat the village's biome has, and through any pair of joined portals that gets them there sooner. A raft in the Meadows, a karve in the Black Forest and the Swamp, a longship from the Mountains to the Mistlands and in the Deep North, a drakkar in the Ashlands - only the drakkar crosses the Ashlands' boiling sea
- The road home leaves out the portals that won't take what they bring back - ore, iron scrap and black metal scrap - unless the portal takes everything or the world lets every portal take everything. In a world with portals turned off, they use none
- A quest's road is planned ahead, as the village decides on it, and again once a game day, so portals built or broken since count. A village that hears nothing back from the server about a road within 5 minutes asks again
- The server follows them the whole way. A portal on their road that's broken or no longer joined to its other end has them find another way from wherever they've got to, and come back later for it

### How Long They're Gone

A quest is gone for the road there, the work and the road back, one after the other - the road isn't part of the Work in [The Quests](#the-quests), but comes on top of it:

| Part | How long |
| --- | --- |
| The road there | The planned road's length on foot at 5 meters a second - over hills, around trees and across rivers alike - and across the sea at the speed of the boat they sail in: 3 meters a second on a raft, 6 in a karve, 7.5 in a longship and 8.5 in a drakkar. Ground in the Mistlands takes half again as long on foot, or a tenth longer with [grappling hooks](#grappling-hooks). In more than one boat, they go by the slowest. When they don't [sail from the village](#sailing-from-the-village), it's the best boat the village's biome has. Each portal they step through takes 5 seconds. A road starting through a portal inside the village counts only from that portal on, as they walk to it in person (see [Coming Home](#coming-home)). A quest with nowhere it can go takes 5 minutes each way |
| The work | The quest's Work - and for mining and chopping trees, as long as their tools take on top of it, and for a quest that fights, as long as the fight takes when that's longer (see below) |
| The road back | The road there, the other way - unless that road goes through a portal that won't take what they bring back, like ore, when the road home is planned again without it and can take far longer. The village's cart slows them on it by what it holds, by up to a quarter with a full load (see [Taking the Cart](#taking-the-cart)) |
| Sailing from the village | 90 seconds more, for getting on board and sailing out of sight (see [Sailing From the Village](#sailing-from-the-village)) |
| Flying from a harbor, to a [rock spire](#rock-spires) | One line there and one back at 15 meters a second, and 60 seconds more for getting on the valkyrie and flying out of sight |

- As the village sends them, it works out when they're due from the road it already knows, and makes that up to 2% longer or shorter at random
- As they leave the village, the server plans the whole trip again from where they left - the road there, the work and the road back - and they're due back that long after they left. So the time they take to get ready puts off when they're back. What the village says of when they're back follows it
- Hunting, foraging and chopping trees are home before night falls at 6 in the evening, so the road comes out of their work instead: they work only as long as the time left until night once the road there and back is taken off, and 3 minutes for getting ready
  - Sailing takes 90 seconds more off. The village's cart takes off a minute more and the time a full load would slow them, and stays home when that leaves too little
  - A day hour is longer than a night hour, so at the default day of 30 real minutes, 6 in the morning is 21 minutes before night
  - Setting out then for ground 1 km away on foot, 200 seconds each way, hunters have 680 seconds to hunt, 7 prey each at 90 seconds a prey. With ground 450 m away or nearer they have time for all 10, and with ground 1.5 km away, for 5
  - With too little time left for the least it's worth, they wait for the next morning
  - When they leave late or their road turns out longer, they work less and bring back that much less, to be back a minute before night. Left with too little time for the least it's worth, they do all their work, stay out overnight and come home at half past 6 in the morning
- One whose road is too long for even the least it's worth when it sets out by half past 6 in the morning - for hunters, ground about 1.9 km away or more on foot - goes anyway, like any other quest, and is gone overnight: hunting as long as 10 prey take each, as many as they can carry, foraging the most plants, 12 each, or chopping as much as they can carry - and coming home after dark, or the next day
- The other quests work as long as they take, however long the road, so a quest far from the village is gone that much longer, through the night and on into the next day when it has to be
- Mining and chopping trees take as long as their tools take to break off as much as they can all carry home without being slowed - each tool by its damage and their skill, against the health of the rock, or of the tree and every log it falls into, for what it drops, more tools getting it done sooner - on top of the Work, which is for finding the ore or trees. Each tool is worn by every hit, and comes back worn or broken

## Sailing From the Village

- When a quest's road takes to the sea within 120 meters of the village - of a [city's](PLAINS_CITIES.md#kept-from-villages) moat, for a city - through no portal, with at least 200 meters of sea to cross, they set out by boat from the village itself rather than walking out - and setting out takes 90 seconds longer, for them to get on board and sail away
- They take the village's own boats first - those no player built, like its moored boat or one Vikings left there, within 80 meters of its edge with nobody on board, and on the Ashlands' boiling sea only a drakkar. One with no clear water from where it lies to the quest's sea, like on the far side of the village, is left there. A ship of yours is never taken
- They sail in the smallest of those that holds them all, leaving the bigger ones for bigger groups. When none does, they fill the biggest, and the rest take the smallest that holds them
- Those the village's boats have no room for share out evenly among as many new boats as they take, the best kind the village's biome has, or a drakkar on a sea that boils. Once they've packed, the first of them walks down to the water's edge where they set sail and builds the new boats with one swing of the hammer, side by side. With no water deep enough there for a boat, the new boats' crews walk out on the quest the way they would without a boat, while the village's own boats still sail
- A new boat of the same kind as one the village lost on an earlier quest takes its place, and is moored at its home once they're back
- Each walks down to the water and gets on board their boat the way Vikings on the road do, jumping on or climbing the ladder - or, for a boat lying at the village's dock, walks out along the dock and jumps on board from beside it (see [Boats](LOGIC.md#boats)). When they can't get down to the water where their road takes to the sea, as across a swim too long for them, they set sail from the last ground toward it they can walk to, with water there for the new boats and a clear way out to sea. One who can't find a way down to the water at all walks out on the quest the way they would without a boat. When that's the one who builds the new boats, their crews walk out too. Those walking out wait at the spot a quest on foot leaves from, and leave when the boats do
- The boats wait at the shore until the group [leaves together](#leaving-together), then set off along their road across the sea, without waiting for you. One who's still getting on board has up to 30 seconds to. With their village no longer loaded, a boat sets off about 10 minutes after its crew was called, with whoever is on board
- The crew of a boat that came ashore bow first pushes it back off the shore and turns it out to sea before it sails, for up to a minute
- Once their boat is 150 meters out, or 40 meters out with no player within 80 meters of it, they're gone from the world on the quest, and the empty boat with them - it's noted on the quest, to come home with them. One whose crew never got on is left at the shore as it was, the village's own, or broken up, a new one
- A boat that gets stuck less than 150 meters out lets its crew off by the village. They swim to the nearest shore and walk out on the quest the way they would without a boat. The village's own boat is left where it got stuck until it's put back at its home (see [Boats](LOGIC.md#boats) in LOGIC.md), and a new one is broken up with one swing of the hammer
- A boat that still hasn't set off a minute and a half after the group was to leave lets its crew off the same way, to walk out on the quest
- When one dies before they're gone, on the boat or on foot, the others go on without them. With none left, the quest is called off, so the village can go on another
- Get on board yourself and you ride along, unless they're sailing into the Ashlands, where they take nobody (see [Sailing](LOGIC.md#sailing)): the one at the helm welcomes you aboard - "Coming with us, {player}? We'll put you ashore on the far side." - and the crew stays on board all the way across, however far from home it takes them, sailing on with you even once their village is no longer loaded. At the far shore they jump off and swim in the way Vikings on the road do, the one at the helm saying goodbye as they come ashore - "This is where we leave you, {player}. Safe travels!" - and breaking the boat up with one swing of the hammer once you're off it, or after a minute when you stay on. Then they walk off inland, away from the water, and are gone on the quest once no player is within 80 meters of them, they've walked 60 meters, or 40 seconds have passed. Their road there starts where they're gone, so the sea they sailed across with you isn't counted again, and they're back that much sooner. The village's own boat they broke up is built again for the way home, as it would be had they sailed it out of sight
- A quest whose road ends out at sea, like a sea hunt, has no far shore to put you ashore on, so its crew is gone once the boat passes the last of its waypoints and the boat stays for you, a ship like any other. A drakkar, which you can't take, turns back instead: its crew sails you to where they set out from and walks out on the quest from the village. Called off while you ride along, or a Viking washing up on the way by their village, the Vikings go back to their lives instead

## On the Way

- Each Viking takes along the food they'd eat for as long as they're gone, by how long each food lasts and going on with what they've eaten already, up to 9 foods, up to 2 healing meads, a stamina mead unless they have one, and a poison resistance mead to fight creatures that poison - no more than half of any stack in the chests. For a quest that kills creatures they take their strongest food, and for the rest the food they eat at home to keep their foods up - the weakest, so the strong food stays home for the wounded, or for a city's PC Vikings and Farmers, the Dvergr foods first, then the strongest while the city is low on food (see [Keep Their Foods Up](JOBS.md#keep-their-foods-up) in JOBS.md). A [mage](LOGIC.md#mages) takes two eitr foods and one health food at a time on any quest. Since they never eat two of one food at once, they take different foods when the chests have them, to keep all three places full
- PC and NPC Dvergr eat only to heal, so each takes just 3 foods, however long the quest - one each of the 3 that heal the most. They eat them once they're below 75% health, and put any they didn't eat back in the chests at home. Their max health is the same whatever they eat (see [PC Dvergr](LOGIC.md#pc-dvergr) in LOGIC.md)
- A city's Vikings take only the city's own meals, the ones they eat at home: onion soup and cooked lox meat for a PC Viking, and cooked deer meat on the deer diet, since a feast can't be carried, onion soup, bread and cloudberries for an NPC Viking (see [Food](PLAINS_CITIES.md#food) in PLAINS_CITIES.md). A harbor's take its own (see [A Harbor's Diets](CITYFOOD.md#a-harbors-diets) in CITYFOOD.md), and its Dvergr only cooked seeker and hare meat. The honey, raspberries and mushrooms the city keeps for its mead stay home
- Their torches burn down out there the way they do at home: all through the work on a quest that goes underground, and otherwise while they're out at night, from 6 in the evening to 6 in the morning. A Viking whose torches won't last that long crafts another before they leave - more for a long quest, like a sunken crypt raid, whose 30 minutes underground take about three torches - from wood and resin they carry or the chests hold. One with a Dverger circlet wears that instead and burns no torches. A torch that burns out is gone when they get home, and the rest come home burnt down
- Out there they go on with the foods they had eaten as they set out, and eat what they took as each runs out, never two of one food at once - and those foods set their max health while they're out, the same as at home. They come home still having eaten what hasn't worn off yet
- They're hurt by the quest's danger for as long as they're at it - twice as much for each biome the quest is harder than their gear, half for each easier, however many, and more with fewer of them than the quest takes, rounded down to a whole percent of their max health on the quest, what their food gives them there, so a quest far easier than their gear does them no harm - or on a quest that kills creatures, by the fight (see [Fights](#fights)), and come home as hurt as their food couldn't keep up with, drinking a healing mead when they fall below half their health. Their health as they set out counts, so one who leaves hurt comes home more hurt. A quest's biome is where it works - a hunt's or foraging's the biome they go to, so a Plains village's lox hunt is a Plains quest and its boar hunt a Meadows one, chopping trees the trees' biome, and selling treasure the trader's camp's. Those who come home come home at 10% health at least, and now and then one dies out there and doesn't come home at all - see [How Hurt They Come Home](#how-hurt-they-come-home)
- They pick a few things along the road - one for every 3 minutes they walk through a biome where something grows, up to 5 each - and hunters take a prey for every 5 minutes they walk through a biome with prey, up to 2 each - a lox three eighths as often and a moose or seal half as often - bringing home what it drops. Only biomes no harder than each Viking's own count, so a Meadows Viking crossing the Plains finds nothing there. Those out to mine, raid, gather tar, hunt ghosts or kill the Queen only pick on the way home, except those raiding greydwarf nests
- What they bring home is scaled by the world's resource rate, and their skills rise for the work they did - their weapon skill for every enemy they killed, their ranged weapon's on a gjall hunt, and a quarter as much for a tick or seeker brood

## Taking the Cart

- A quest takes the village's cart along when it would bring home more with it - when what it finds wouldn't all fit in its Vikings' packs. The village has to have its cart at home, standing in the village empty, with no one pulling it, or in a city, left empty on the wild ground beside its walls, where its Farm Guards don't go. The quest can't sail from the village (see [The Cart](LOGIC.md#the-cart) in LOGIC.md). How much a quest that mines, cuts trees or hunts takes is worked out with the cart's room counted in: its 18 slots and half its full load of 800 weight, shared out among them
- What they bring home is loaded the way it's carried best: the Vikings carry the heaviest things themselves, after what the quest was for, then the cart takes the heavy things left - weighing 2 or more, like wood, stone and ore - heaviest first, up to half its full load, then light things like trophies, hides and feathers, lightest first, a small stack of each - a twentieth of a full stack, from 1 to 5, so a single trophy - up to its full load. What doesn't fit is left behind
- The first of them pulls it, hooking it up after packing and pulling it out to the spot they leave from, where it's gone with them. When they can't - the cart's gone from home, or they can't get to it or get it out in time - they go without it, and what it would have brought home is left behind
- The cart slows them on the way home by what it holds - a quarter longer with a full load, and never more than half again as long. The full load and how much it slows them are estimates, so a test run notes how fast Vikings pull carts and what they hold, to put them right
- The one who pulled it comes home pulling it again, full, and pulls it into the village before anything else, even at night, parking it beside a house, or on open ground when no house has room (see [Look After the Cart](JOBS.md#look-after-the-cart) in JOBS.md). Then the Vikings take out as much as each can carry and put it away in the chests, like any loot. One who dies on the quest loses the cart with them. A cart not home 30 minutes after the quest was due - a game day at the default day length - counts as lost, and the village builds another

## Grappling Hooks

A [harbor's](MISTLANDS_CITIES.md#grappling-hooks) Vikings take its grappling hooks on quests on foot in the Mistlands, which gets them over the cliffs faster:

| A place in the Mistlands | Each way on foot | With hooks |
| --- | --- | --- |
| 1 km away | 5 minutes | 3 minutes 40 seconds |
| 2 km away | 10 minutes | 7 minutes 20 seconds |

- They go as fast as their slowest, so a quest takes a hook for each of them or none
- Raids on infested mines take them first. With no raid setting out that day, the quest they save the most time does
- They stay in the chests when they'd save less than a minute
- With 4 hooks to spare, a raid on infested mines goes with 4 Vikings rather than 5
- A quest with hooks leaves the village's cart at home, since no one swings a hook while pulling it
- Each takes a hook from a chest as they pack, repairing one too worn for the trip, and puts it back when they're home. A hook wears by one throw for every 20 meters of the Mistlands
- One who finds no hook left goes without, and the quest takes as long as with none

## Coming Home

- They all walk back in together from where they left the village, waiting for one who left after the others - or giving up on them 3 minutes after they're due, when they never left
- A quest that sailed from the village sails home. With a player within 210 meters of the shore it set sail from, each of its boats with any of its crew still living comes back out at sea, 150 meters out along the way it went, side by side, with them on board, and sails in. A boat left for the village goes to its home at the dock, or to any room at the dock when it has no home there (see [Boats](LOGIC.md#boats) in LOGIC.md). Any other sails to that shore, where they come ashore the way Vikings on the road do. They come back nearer the shore, down to 40 meters out, when the water there is too shallow or too far from the players for their games to run it. With no player that near, or no such spot, the boats are moored by the village and they come home the usual way. The village's own boats are left for it, and a new one only when it takes a lost boat's place or the village has no boat of its kind yet - the rest are broken up. A boat whose crew all died is lost with them, and the village's own is [built back](JOBS.md#build-back-a-lost-boat)
- They put what they brought home in the chests before anything else, even at night, and call their own houses home again
- Coins a [city](CITIES.md#merchant)'s quest earned that its coin chests have no room for are gone
- A village that can't be left - walled in, or ringed by water - sends them from the spot nearest its edge they can reach, and they come back there
- A [city](PLAINS_CITIES.md#gates)'s quests that leave by the road wait for its gates to open in the morning. With the gates still shut 3 minutes into the day, they leave the way a village that can't be left sends them. Once a city's quest sets out in the morning, each Viking going starts getting ready to leave as soon as their [wake-up](JOBS.md#wake-up) is done, by the road or through a portal
- A quest whose road starts through a portal inside the village - walking to it with no sea on the way, like a [city](CITIES.md#quests)'s hub portal, an Ashlands or Deep North village's portal home, or one you built - sends them to stand in front of it, and they're gone on the quest from there, with no time on the road before it, taking no cart or boat. They come home out of it, unless they bring home what the portal won't take, like ore, when they come by the road planned without it
- Coming back inside the village - to the spot a village that can't be left sent them from, or out of the portal they left through - they wait until no raid is on and no hostile creature is within 20 meters of that spot, wherever else around the village one is
- A quest not back 2 game days past when it was due is given up on
- While a quest waits to set out in the morning, every Viking of the village talks about it - those going about setting out at first light, naming the others going with them, and those staying about who's going - to each other and to you
- They talk about the quest for a game day after they're back, and about the trip itself for 12 game hours - hunting, foraging, chopping trees and mining stone are too ordinary to talk about, though the trip can be. Other villages within 3 km hear of a quest worth talking about coming home
- Disband the village while they're out and they go on to the village the rest of its Vikings went to once they're done. Start a village at its bonfire again and they still go on there first, then turn around for home

## Console Commands

The quest command, which needs `devcommands` - every other command is in [COMMANDS.md](COMMANDS.md):

- `vv_quest` - standing in a village, shows everything behind its quests - its goal and the next thing it does toward it, the quest it's on, what each Viking on it takes, works with and brings home, whether its food and wood are running out, its treasure, whether it's trapped, the roads to quests it knows and when its last quest came back
- `vv_quest <kind> [item]` - starts a quest of that kind at once, whatever the village wants, however long since its last and whatever the time of day - as long as its biome isn't too easy for the quest, it has the stations and coins the quest needs and it can spare the Vikings. Only the player whose game runs the village can start its quests - in single player, always you
  - The kinds are `Hunt`, `Forage`, `ChopTrees`, `MineStone`, `MineCopper`, `MineTin`, `MineSilver`, `MineSoftTissue`, `RaidCrypts`, `RaidBurialChambers`, `RaidFrostCaves`, `RaidGreydwarfNests`, `RaidPutridHoles`, `RaidInfestedMines`, `RaidCharredFortresses`, `RaidMorkhalla`, `RaidDeepNorthRuins`, `HuntGhosts`, `HuntTrolls`, `HuntGoblins`, `HuntGreylings`, `HuntGreydwarfs`, `HuntFenrings`, `HuntGolems`, `HuntSeekers`, `HuntLavaBlobs`, `HuntJotnar`, `HuntMoles`, `HuntBears`, `HuntViles`, `HuntAbominations`, `HuntWrithans`, `HuntGjall`, `HuntElaking`, `HuntBarka`, `HuntSerpents`, `BlastGold`, `KillEikthyr`, `KillElder`, `KillBonemass`, `KillModer`, `KillYagluth`, `KillQueen`, `KillFader`, `GatherTar`, `CollectSap`, `FetchHook`, `FindBees`, `SellTreasure`, `SellExcess`, `BuyCirclet`, `BuyBelt`, `BuyWiderPockets`, `BuyDeeperPockets`, `BuyBarrelHoops`, `BuyYmirFlesh`, `BuyFireworks`, `BuyBarley`, `BuySpice`, `BuyMistlandsSpice`, `BuyAshlandsSpice`, `BuyDeepNorthSpice`, `BuyBait`, `BuySupplies` and `TradeFood`, in any case - and a kind that isn't one lists them
  - `item` is what it's for, by its prefab name in any case, and the quest is after 20 of it - `vv_quest ChopTrees FineWood` or `vv_quest Hunt DeerHide`, say. With none, it goes for the first thing the quest brings back that the village can go for. An item the quest doesn't bring back lists the ones it does
  - The first time for a quest, the village asks the server for the road, and the quest starts on its own as soon as the server answers, saying so in the console and at the top left of the screen - or is given up on after 30 seconds
- `vv_quest due` - brings the village's quest home now, once its Vikings have left - only in single player, for the host or for an admin of the server, since the server keeps them
