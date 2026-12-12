# Known patterns

What test runs show that's been looked into and isn't a bug. Triage leaves these out, unless a run shows what an entry says would make it one after all. Each entry says how to recognize it, why it's fine, and when it isn't

## Hitches once a game day, at the same time of day

- **Looks like:** one `Hitch:` warning of roughly 250-600ms in each game day, at the same game time each day to within a minute or two (07:42 in one run, around 08:30 in another), and the snapshot taken then shows a slowest frame of that size. One more as the village is generated at the start of the run. The overview lists every hitch's game time under its snapshots
- **Why it's fine:** it's the game's autosave, every 1800s, which is one game day - so it lands at the same time of day all run long, whichever time that is in a given run
- **An issue when:** hitches come at other times of day, run past a second, or grow longer through the run

## Things given up on for longer and longer

- **Looks like:** `Given up:` lines for the same item or piece at the same spot, leaving it alone for 30, then 60, 90 and 120 minutes
- **Why it's fine:** that's VillageGiveUps working as meant, for things the vikings can't reach - like coins lying on a roof or something across water
- **An issue when:** the thing lies on open ground they walk over (check the spot against other lines there, like `Loot:` reasons or vikings standing close by), or many different things in the same part of the village are given up on, which points at that part being cut off

## Exceptions from other mods

- **Looks like:** an `Exception` with no `VikingVillages.` or `Kriona.` frame in its stack, counted again in every snapshot and filling the totals' `Game: exceptions` - like `MissingFieldException: Field not found: bool .InstanceRenderer.m_frustumCull` from `ValheimMods.Shared.GpuGrass` after a game update
- **Why it's fine:** it isn't this repo's code. Triage lists it under "Outside this repo", so the user knows to update or report that mod
- **An issue when:** a `VikingVillages.` or `Kriona.` frame is anywhere in the stack, even below another mod's

## Vikings waiting at doors

- **Looks like:** `Door:` lines by the hundreds, vikings waiting at a door for another crossing it or standing in the doorway, most of them at the doors of the busiest houses
- **Why it's fine:** vikings take turns at doors, and every wait is written
- **An issue when:** one viking waits at the same door for minutes, two wait on each other, or a viking named as standing in a doorway stays there - and `Stuck:` lines for the vikings waiting there back that up

## An empty village held by hostiles for game days

- **Looks like:** after a wipe, snapshot after snapshot with `Vikings loaded: 0`, `Respawns: N waiting, next due` and `Enemies within 10m: ... holding back the vikings due for` a growing number of minutes, the same few creatures (swamp skeletons, the village's own dead risen as zombies) in each, until a `Came back past enemies: N vikings together` line
- **Why it's fine:** the dead come due one a game day, and while hostiles have held the village they wait until enough are due to outnumber them, then come together (LOGIC.md's Coming Back). Creatures with no target idle around where they spawned or fell for as long as they like, so they don't leave on their own. The snapshot says why a due viking hasn't come yet - no spot to come from, or how many of how many are due
- **An issue when:** the group that comes loses its first fight, the snapshot gives no reason or a reason that doesn't fit, or the count of vikings due stops growing a day at a time

## No cooking where there's no meat

- **Looks like:** no `Cook` or `Meal` jobs in the totals and `Eaten` no higher than the food the village was stocked with, in a biome whose wild prey drops no food - like the Swamp, whose leeches and draugr drop bloodbags and entrails
- **Why it's fine:** cooking needs raw food in the chests and every cauldron meal the chests could make needs something they don't hold, so a village whose pen is empty has nothing to cook. The snapshot's `Food:` part shows the raw food, livestock and wild prey behind it
- **An issue when:** the `Food:` part shows raw food in the chests, livestock in the pens or wild prey that drops food near while food is low, and no `Hunt (food)`, `Slaughter` or `Cook` jobs follow

## Loot despawning outside the village with a monster near it

- **Looks like:** `Despawned:` warnings ending "it lies outside the village with a monster near it", often Coins and Entrails a few meters past the village's edge after night spawns or a raid's creatures were killed there, and the totals' `Loot despawned, by why it was left` mostly "monster near it"
- **Why it's fine:** outside the village's rings the game despawns items after an hour, and the vikings leave loot outside alone while a hostile creature is near it, on purpose, so they don't walk out into a fight for a few coins
- **An issue when:** the item is inside the village, nothing hostile is near it in the lines around then, or it's a fallen viking's gear - the "vikings busy" reason for gear is the loot order, not this

## Quest groups long overdue at a village no one is near

- **Looks like:** `Snapshot of travel:` lines for a group of another village, `due 2792s ago`, at about a spot 50-60 meters from that village's middle - often as a run starts, after a world load or moving away from an earlier village
- **Why it's fine:** a group that's done stands where it left the village and waits there until the village is loaded and owned by a client, then walks in (VillageTravel.Deliver; LOGIC.md's Arriving). The spot is the village's exit, so it's home, not still on the road. The village waits for it too, giving up only once it has been run here for 2 minutes (QuestRules.GiveUpOnQuest)
- **An issue when:** the group's own village is loaded - a player in it, or it's the run's village - and the group still doesn't walk in, or the village writes "never came back" for a group that then arrives

## Sparring stopped because the viking is wounded

- **Looks like:** `Training:` lines ending "stops sparring because it's wounded, after 14 swings of 14 tried", often with a heavy weapon like the Stagbreaker, and `piece_TrainingDummy` near the top of the totals' `Damage taken by vikings` - about 200 in a long run
- **Why it's fine:** the dummy hits back for about 1 damage a blow, about 7 a session, whatever the weapon. A viking with no food in them is at the base 25 max health, so about seven blows take them below the three quarters that counts as wounded (`Wounded`), and they stop and eat or rest as meant
- **An issue when:** a session costs much more than about 7 health, a `Hurt:` warning (written only when health itself falls) names the dummy as a hit seconds before, or a viking with food in them stops wounded after a few swings

## Most of a city's vikings calling the Barracks home

- **Looks like:** 40-odd of a city's 62 `came to the village ... calling the house at ... home` lines naming the same house, and the move-in line's `calling home` part giving the Barracks most of them
- **Why it's fine:** every unmarried PC Viking of a city lives in the Barracks (`CityHomes.DesignFor`), and the user chose to keep it that way. The arrival line reads the home after the wedding, so a viking who married into a spouse's house is logged with that house
- **An issue when:** a married viking still calls the Barracks home, a house other than the Barracks or a tavern holds more than 2, or vikings crowding its doors pile up `Stuck:` or `Twitching:` lines there

## Rocks on a city's banks named as still shaping its ground

- **Looks like:** `City: a terrain modifier of rock4_heath(Clone) at ... still shapes the ground of the city at ..., reaching 10.2m around` (or 4.1m), and `HeathRockPillar(Clone) ... reaching 6.0m around`, a dozen or more as the city's ground is leveled, for rocks out on its banks. They often come in pairs about 10m apart, one at 10.2m and one at 4.1m, which are one rock's two modifiers
- **Why it's fine:** these rocks' terrain modifiers only paint dirt, with no level or smooth, so they never move the ground. `CityClearing` keeps wild growth where the bank barely moves (`CityPlan.KeepsGrowth`), and the warning names every world modifier in the site, giving its paint radius as its reach
- **An issue when:** the named modifier is on something other than wild rocks or growth, like a location's part or a dungeon's rooms (the fuling camp that pulled a city's ground 6m off its plan), or the ground there sits visibly off the bank's slope in game

## A city's resin dropping by dozens in one day

- **Looks like:** Resin in a city's chests falling slowly for 10 game days or so, then by 70-80 in a single day, with the totals' `fuel filled from the chests` climbing by the same amount between two snapshots - around day 12 when the city was built on day 1. The wood torches' wood does the same about twice as often, and coal braziers come due with the resin
- **Why it's fine:** each of a city's ~84 resin lights burns about a tenth of a piece a day ("Fuel per game day" in the village snapshot), and Torch Chores only adds whole pieces, so lights built full together all have room for their next piece on the same day, about 11 days on
- **An issue when:** the drop comes again within a few days, is bigger than the city's resin lights, or the chests run out of resin with nothing bringing more - the Merchant buys a resin set only with 100 coins in hand, and the resin quest only goes out once the chests hold none
