# Known patterns

What test runs show that's been looked into and isn't a bug. Triage leaves these out, unless a run shows what an entry says would make it one after all. Each entry says how to recognize it, why it's fine, and when it isn't

## Hitches once a game day, at the same time of day

- **Looks like:** one `Hitch:` warning of roughly 250-600ms in each game day, at the same game time each day to within a minute or two (07:42 in one run, around 08:30 in another), and the snapshot taken then shows a slowest frame of that size. One more as the village is generated at the start of the run. The overview lists every hitch's game time under its snapshots
- **Why it's fine:** it's the game's autosave, every 1800s, which is one game day - so it lands at the same time of day all run long, whichever time that is in a given run
- **An issue when:** hitches come at other times of day, run past a second, or grow longer through the run

## Hitches every 75 real minutes, at hh:mm:11

- **Looks like:** `Hitch:` warnings of 250ms to 1.2s exactly 75 real minutes apart, at 11-12 seconds past a quarter hour of real time (:09, :24, :39, :54), whatever the game time. A `Slow:` line in the same second names the game's BaseAI or Character list at 120-420ms, while no single update in it goes over about 40ms. More slow lists follow over the next 10 seconds. Plains-21 had eight of them
- **Why it's fine:** it's the user's PC, not the game. Windows does background work every 15 minutes (ClipSVC and Store license renewals in the event log at those seconds), and every fifth time slows everything for a few seconds. The vikings' AI takes most of it only because it's the biggest part of a fixed update. Hitches as the PC goes into or out of Modern Standby are the same
- **An issue when:** one update takes most of the hitch, the hitches drift off the real-time grid, or the time sits in one of the mod's sections every time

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

## Vikings reaching the sea short of the shore

- **Looks like:** a `reached the sea at` line for a viking on the road some 10-25m short of the waypoint it was walking to, often after a `Hop:` line about a wall or fence in its way and one of the totals' `Walks given up, by job: ... no job`
- **Why it's fine:** a road's waypoints are the middles of 32m squares on a map that knows no walls, so the last one before the sea can lie well past where a viking can walk. After one walk given up it goes on to the sea leg, and the crossing tries the walk to the water twice more, then builds the boat from where it stands and puts it on board, which is also how a viking shut in by walls gets out
- **An issue when:** it's more than about 25m short with open ground between, the group never gets on a boat or sets sail within a few minutes, or the same viking reaches the sea over and over

## A quest held at home by an idle enemy outside the village

- **Looks like:** `Quest:` lines where a quest `is held at home as it sets out`, `doesn't set out yet` or isn't picked, for an enemy up to 10m past the village's edge and "after no one", often a Deathsquito or a Greydwarf - then `sets out again after` some seconds, and is held again as the enemy drifts back
- **Why it's fine:** in a village without walls, an enemy after no one holds quests from within 10m of the edge, for 10 minutes at most, and one after someone from within 30m (`QuestHold`, QUESTS.md). In a city, those outside the walls hold them only while every gate has one within 30m of it, wherever that is past the city's edge
- **An issue when:** in a village without walls, every enemy the line lists is "after no one" and more than 10m past the edge, with none counted as "more", the same idle enemy holds quests for more than 10 minutes in all, a quest is held with no enemy in the lines around then, or a village goes days without a quest getting away for this

## Sparring stopped because the viking is wounded

- **Looks like:** `Training:` lines ending "stops sparring because it's wounded, after 14 swings of 14 tried", often with a heavy weapon like the Stagbreaker, and `piece_TrainingDummy` near the top of the totals' `Damage taken by vikings` - about 200 in a long run
- **Why it's fine:** the dummy hits back for about 1 damage a blow, about 7 a session, whatever the weapon. A viking with no food in them is at the base 25 max health, so about seven blows take them below the three quarters that counts as wounded (`Wounded`), and they stop and eat or rest as meant
- **An issue when:** a session costs much more than about 7 health, a `Hurt:` warning (written only when health itself falls) names the dummy as a hit seconds before, or a viking with food in them stops wounded after a few swings

## Most of a city's vikings calling the Barracks home

- **Looks like:** 40-odd of a city's 62 `came to the village ... calling the house at ... home` lines naming the same house, and the move-in line's `calling home` part giving the Barracks most of them
- **Why it's fine:** every unmarried PC Viking of a city lives in the Barracks (`CityHomes.DesignFor`), and the user chose to keep it that way. The arrival line reads the home after the wedding, so a viking who married into a spouse's house is logged with that house
- **An issue when:** a married viking still calls the Barracks home, a house other than the Barracks or a tavern holds more than 2, or vikings crowding its doors pile up `Stuck:` or `Twitching:` lines there

## A city's resin dropping by dozens in one day

- **Looks like:** Resin in a city's chests falling slowly for 10 game days or so, then by 70-80 in a single day, with the totals' `fuel filled from the chests` climbing by the same amount between two snapshots - around day 12 when the city was built on day 1. The wood torches' wood does the same about twice as often, and coal braziers come due with the resin
- **Why it's fine:** each of a city's ~84 resin lights burns about a tenth of a piece a day ("Fuel per game day" in the village snapshot), and Torch Chores only adds whole pieces, so lights built full together all have room for their next piece on the same day, about 11 days on
- **An issue when:** the drop comes again within a few days, is bigger than the city's resin lights, or the chests run out of resin with nothing bringing more - the Merchant buys a resin set only with 100 coins in hand, and the resin quest only goes out once the chests hold none

## A village's resin going into fire arrows

- **Looks like:** a village's resin falling by 8 or 16 in one day as `Fire Arrow` shows up in the totals' `Crafted`, then Vikings hunting greylings or greydwarfs for resin over the next few days. Run 55's Stormnes, in the Meadows, went from 20 to 2 on day 107
- **Why it's fine:** archers make the best arrows they can and leave only what the village's goal and missing pieces need (JOBS.md, Craft Arrows), not the lights' fuel. A full wood torch burns for about 22 game days and Torch Chores tops it up while there's resin, so the lights outlast a short gap. The hunts are mostly for more arrows and the Vikings' own hand torches
- **An issue when:** the village's lights go dark, or the chests stay out of resin for 10 game days or more with no hunt or quest bringing any back

## A village with coins that never buys belts or circlets

- **Looks like:** a village's `Goals:` lines with coins to spend climbing past what a circlet or belt costs, day after day, while its Vikings lack them, and no BuyCirclet or BuyBelt among its `Quest:` lines. Run 57's Northuldra, in the Black Forest, reached 1455 coins with 3 belts for 9 Vikings
- **Why it's fine:** a village picks about one quest a day, and food, its goal's quest and selling treasure all come before the trip to Haldor (QUESTS.md, A Village's Order). The goal nearly always has another quest while its gear is short of full quality. "Coins to spend" counts treasure too
- **An issue when:** a `Quest:` line passes over BuyCirclet or BuyBelt for a reason that doesn't hold, a village goes days with no quest at all and coins enough, or QUESTS.md's order has changed to put the trip sooner

## Foragers turned back again and again by the same monsters

- **Looks like:** `Food run:` lines of forages that brought back nothing, "fled from" a Greydwarf or Skeleton about 50m off, now and then around one spot outside the village
- **Why it's fine:** it's the rule in JOBS.md. A Viking sets out for forage outside the village with no danger within 60m of it, and turns back from an enemy within 50m of themselves, so a monster that wanders closer on the way, or that the path runs nearer to than the forage is, still turns them back. Each Viking remembers only where they turned back themselves (`turnedBackAt`), until no danger is within 60m of it. A trip takes under a minute
- **An issue when:** it happens several times in a day around one spot, as the 10m between the two distances is there to prevent - run 58's Northuldra, from before the 60m rule, had six on day 153. Also when a Viking is hurt or killed on such a trip, the same Viking sets out again with the monster still within 60m of where they turned back, foraging fails this way day after day while the village is short of food, or JOBS.md's rule has changed

## Monsters breaking a city's windmills

- **Looks like:** now and then a `Piece hit:` line naming a Plains monster (goblin, deathsquito) hitting a village's windmill, followed by a `Defend:` line sending a Farm Guard or another defender after it, and the windmill repaired or rebuilt within the day
- **Why it's fine:** a village's windmills aren't priority targets (`VillageMillTargetPatch`), but stay random targets as the game has them, so a monster chasing a player it can't reach still hits one within 10m of it
- **An issue when:** monsters walk to the windmills from afar (the `Piece hit:` line calls it "its target" with no player near), several windmills fall in a night, `Piece hit:` lines name living vikings again and again (a stray swing or shot in a fight damages a piece as a player's does, so one now and then is fine), a windmill falls with no hit logged (support), or a lost windmill isn't rebuilt within a game day or two

## A city built under an older layout

- **Looks like:** a string of problems on one side of a city at once, in a city the test log never saw built. Watch lines like `finds no spot up top for Gate 5 ... nothing on the walkway within 4.0m` hundreds of times, for a gate or tower with no drawbridge or walls there. Vikings falling into a moat from its far lip or swimming in it, with no barrier stopping them. A Merchant, Smith, Weaver or Tavernkeeper with no MindShop or trade lines all run, the traders keeping to the stall by the fire. A `City range:` line refusing walks to a piece of the city's own walls, or a missing piece "10m above the ground there". Thousands of `Crops:` lines leaving crops alone and failed `Chest:` walks at a farm the plan now has on another side of the city, and a building by the farms losing pieces over and over "for lack of support", as the ground is shaped to the new plan as it loads. Plains-20's Grjottoft and testlog-50's Hakonstad are the examples
- **How to tell:** search the run for `no longer lines up with what was built`. The warning near the start of a run names the buildings, gates and fields the plan and the city disagree on. A change to only the walls, towers, moat or terraces isn't noticed, and a run from before 2026-12-27 may lack the warning, so compare its gates with the run that built the city
- **Why it's fine:** the code works a city's plan out again from its seed (`CityBuilder.PlanOf`, `CityHomes.Places`, `CityMoat.Sites`, `CityRange`), so a change to the city layout or its blueprints since the city was built leaves the plan and what stands apart - walls, gates and moat 8-11m off, and buildings not matched to their houses within 1m. Viking Villages has no released worlds, so there's nothing to migrate: the run needs a city built by the current code
- **An issue when:** the city was built by the build the run ran - its `City timing:` lines are in the run, or the user says it's new - or the problem shows on a side where the built walls and gates match the plan's walk-up spots. Then it's a real bug in the layout, moat or range code. Name the commits to `CityLayout`, `CityPlan` or the city blueprints since the world was made, and tell the user the run's city is stale rather than filing each symptom

## A city's fields holding back crops while their spots are planted

- **Looks like:** `Held back` lines like "the fields hold back 1104 Onion for 0 spots that need planting", while the Chef or Baker goes short of onions or barley and the resources show about a thousand of each sitting in the Farmhouse day after day
- **Why it's fine:** it's the city's seed reserve, one full replanting of every spot of its fields whatever is growing there (JOBS.md, CITYFOOD.md), and the Farmhouse starts with it. Only what's above it is cooked or ground. The "0 spots" counts only today's quarter's empty spots, not the reserve's size
- **An issue when:** the count held back climbs past one replanting of the fields, crops above it sit uncooked while the cooks go short, or the stores fall under it with the fields left unplanted
