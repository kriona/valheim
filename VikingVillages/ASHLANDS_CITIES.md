# Viking Villages - Ashlands Cities

The plan for the cities of the Ashlands, where Vikings and Dvergr live together as they do in a harbor. It covers their food, and how traders reach them. [CITIES.md](CITIES.md) has what every city shares, and [MISTLANDS_CITIES.md](MISTLANDS_CITIES.md) the harbors it's compared with here.

**Status, 2027-01-01:** being built, though no city is placed yet (see [What the Mod Needs](#what-the-mod-needs)). Everything is suggested unless it says decided or built. Recipes, food stats and how plants grow are checked against the game's files, and what's left to settle is in [To Check](#to-check).

## Decided

- Half Vikings and half Dvergr, like the Mistlands cities
- **A walled city on land,** its walls of reinforced grausten, which charred fortresses are built of (see [The Walls](#the-walls))
- **Nothing outside the walls:** no farms, pens or dock
- **Shield generators** in every city, which the Maintenance Worker keeps fueled. The food plan counts on the dome always being up
- **Traders** come as often as the city needs to survive
  - Every trader from the Mistlands flies in on a valkyrie, and brings sap
  - The portal hub can have portals to a biome or two easier than the Mistlands

## Assumed

- 20 Vikings and 20 Dvergr, with the harbor's professions but for:
  - 2 Farmers in place of its 2 Fishers, since the sea there boils
  - 2 Chefs and 2 PC Foragers in place of its 1 and 3 (see [Who Does the Work](#who-does-the-work)). The second Chef is a Dvergr, and so are both PC Foragers
- The Watch has 2 gates to keep. Each shift has a guard at both, and one patrols the walls or the streets
- 14 PC Vikings, a PC Jarl and 3 mages among them, and 6 NPC Vikings
- Dvergr eat only to heal, as in a harbor

## The Walls

Reinforced grausten is the game's `Ashlands_Wall_2x2`, with its edges, corners and tops.

- **Only siege weapons hurt it,** like battering rams. Each has 1,500 health, and no pickaxe is good enough to damage it
- **Vikings repair it** (built), though players can't. The game doesn't count it as a building piece, so the Vikings have their own rule for it (`ReinforcedGrausten`)
- **Vikings build back a destroyed one** (built), for 6 grausten, as a grausten wall of the same size costs, since the game gives it no price. The city starts with 200 grausten and buys more from Ashlands traders
- **In blueprints** (built): Searica's mod places it and PlanBuild saves it, with some bugs. The city's are built for players without Searica's mod too
- **The Ashlands Gate** (built) is half of a charred fortress's gate that opens, without the spikes. Two fill a 4 meter gateway. It's on the hammer after the Flametal Gate, only with `nocost` on, and blueprints save it as `VikingAshlandsGate`
  - It has the Flametal Gate's health and price, so unlike the walls, any weapon hurts it. A Viking builds one back for 16 flametal
- **The layout** finds a city's walls, gates and stairs by their `stone_wall_4x2`, so it has to learn these 2 meter pieces. The Watch's guards only work Darkwood Gates and drawbridges, so they have to learn the Ashlands Gate

## The Site

`vv_scanashlands` finds the sites in a world and lists the 10 best. A site needs:

- All of its ground in the Ashlands and at least a meter above the water. The city is taken as 80 meters from its plaza to its edge until the blueprints say otherwise
- To be clear of charred fortresses, tombs and the other places every city keeps clear of

**The city clears the lava under it** (built, see [How a City Is Built](LOGIC.md#how-a-city-is-built) in LOGIC.md). In 24 made-up worlds, a typical site had lava over a quarter of its ground. Sites with no lava at all were rare, and the first 12 worlds had room for 3 cities on them at most.

**Sites with less lava come first.** A good site has lava over 20% at most, and the ground around it within 12 meters of the city's height. Most of those worlds had room for 4 to 7 cities on good sites, 1,500 meters apart. That was before keeping clear of the charred fortresses, so run the command in a few real worlds too.

## What Can Grow There

| Crop | In the Ashlands |
| --- | --- |
| Vineberries | Anywhere, since they stand the heat |
| Onions, carrots, turnips | Inside a shield generator's dome, which reaches 30 meters |
| Barley, flax, jotun puffs, magecaps | Never |
| Fiddleheads, smoke puffs | Can't be planted. They grow wild, and grow back after 5 and 4 hours |

**Kale, oats and poteitr** are left out, as food from the harder Deep North.

## The Diets

| Who | Foods | Max health | Max stamina |
| --- | --- | --- | --- |
| PC Vikings and the Viking Farmer | Ashlands feast, cooked asksvin tail, cooked volture meat | 240 | 173 |
| Other NPC Vikings | Ashlands feast, cooked asksvin tail, onion soup | 190 | 209 |
| PC Vikings and the Viking Farmer with no feasts | Cooked asksvin tail, cooked volture meat, onion soup | 185 | 158 |
| Viking mages | Ashlands feast, sizzling berry broth, marinated greens | 160 | 155 |
| Dvergr | Cooked asksvin tail, when injured | 1,000 for PC | -- |

- A harbor's PC Vikings have 195 health and 150 stamina
- The mages' foods give 218 eitr, the feast's 38 included

### The Foods

| Food | Health | Stamina | Eitr | Lasts | Eaten a day | Made from |
| --- | --- | --- | --- | --- | --- | --- |
| Ashlands feast (Ashlands Gourmet Bowl) | 75 | 75 | 38 | 50 min | 1 serving | 3 cooked asksvin tails, 5 vineberries, 2 Scorching Medleys, 1 fiery spice, for 10 servings |
| Cooked asksvin tail | 70 | 24 | -- | 20 min | 2.5 | 1 asksvin tail |
| Cooked volture meat | 70 | 24 | -- | 20 min | 2.5 | 1 volture meat |
| Onion soup | 20 | 60 | -- | 20 min | 2.5 | 3 onions |
| Sizzling berry broth | 28 | 14 | 85 | 25 min | 2 | 3 sap, 2 fiddleheads, 2 vineberries |
| Marinated greens | 32 | 16 | 95 | 30 min | 1.7 | 3 sap, 2 magecaps, 2 fiddleheads, 2 smoke puffs |
| Scorching Medley | 32 | 95 | -- | 25 min | Only in feasts | 3 jotun puffs, 3 onions, 3 fiddleheads, for 3 |

- **The cauldron** has to be level 6, for the greens and the medley
- **Eaten a day** is for a 30-minute day, eating a food again once it's 60% worn off

## What the City Needs a Day

| Food | Amount | For | From |
| --- | --- | --- | --- |
| Ashlands feasts | 2 | 20 servings, 10 to a feast | Baker |
| Asksvin tails | 59 | 30 for the PC diet, 13 for NPC Vikings, 6 for the feasts, about 10 to heal Dvergr | Hunters |
| Volture meat | 30 | The PC diet | Hunters |
| Onions | 42 | 38 for soup, 4 for the feasts | Field |
| Vineberries | 22 | 10 for the feasts, 12 for the mages | Vines |
| Fiddleheads | 26 | 4 for the feasts, 22 for the mages | Foragers |
| Smoke puffs | 10 | Mages | Foragers |
| Sap | 33 | Mages | Mistlands traders |
| Magecaps | 10 | Mages | Mistlands traders |
| Jotun puffs | 4 | Feasts | Mistlands traders |
| Fiery spice | 2 | Feasts | The Bog Witch |

To work it out for another size, each one adds this a day, their share of the feasts included:

| Who | Asksvin tails | Volture meat | Onions |
| --- | --- | --- | --- |
| On the PC diet | 2.8 | 2.5 | 0.2 |
| NPC Viking | 2.8 | -- | 7.7 |
| Viking mage | 0.3 | -- | 0.2 |
| Dvergr | About 0.5 | -- | -- |

Each mage also takes about 11 sap, 7.3 fiddleheads, 4 vineberries, 3.3 magecaps and 3.3 smoke puffs for the eitr foods.

## Who Does the Work

- **6 Hunters:** the meat takes about 54 prey a day, and a harbor's Hunters bring down about 60
  - Hunts lean toward the prey whose meat the city is shorter of, since a village's mix would bring about 88 tails and 25 volture meat, 5 volture meat short
- **2 Farmers**, a Viking and a Dvergr, who work inside the walls
  - **Onions:** a 15 by 15 meter field of 225 plants under the dome gives about 76 a day past those replanted, at the rate of a Plains city's fields
  - **Vineberries:** about 50 vines bearing berries, at 3 from each every 200 minutes. They climb the inside of the city's walls, so they take no room from its buildings
  - **Room for the vines:** about 150 meters of wall, with one planted every 3 meters within half a meter of it. The game lets only one vine in about that width bear berries at a time
- **2 Foragers:** about 5 trips a week for fiddleheads, 3 from a plant, and 6 for smoke puffs, 1 from a plant. Each Forager makes about 7 trips a week. They collect no sap
- **2 Chefs,** to cook about 89 pieces of meat a day and make the soup, medleys, broth and greens. A harbor cooks 68 pieces, which takes its one Chef nearly the whole day
- **The Baker** makes the feasts

### Stockpile

75 onion soup, which gives the 15 on the PC diet 2 days without feasts. It takes 225 onions, and the field's spare onions fill it in about 7 days.

## Traders

| From | Comes | How | What for |
| --- | --- | --- | --- |
| The Mistlands | Every 2 days, never left to chance | On valkyries | Sells sap, magecaps, jotun puffs and healing mead, and buys asksvin hides |
| The Ashlands, Plains or Mountains | 66% of the days between, as in other cities | By the road, or through the portal hub | Sells extras, and buys what the city has to spare |

- **What a Mistlands trader brings:** 2 stacks of sap, and a stack each of magecaps and jotun puffs. Two days take 66 sap, 20 magecaps and 8 jotun puffs
- **Kept in stock:** 200 sap, 60 magecaps and 24 jotun puffs, 6 days' worth, so the mages still eat after two missed visits
- **They buy asksvin hides** though other Mistlands traders don't, so what the city sells pays for what it buys in the same visit
- **Landing:** on the city's [landing spot](#the-landing-spot), since the plaza has the bonfire. They bring no cart, like a party that comes through a portal
- **Without Flight of the Valkyrie** they come by the road instead, just as often
- **The portal hub** has 2 portals, to a village in the Plains and one in the Mountains. The Mountains' traders sell onions and onion soup, for when the field falls short

### The Landing Spot

Ground every city keeps empty, so the valkyries always have somewhere to land.

- **Size:** 8 by 8 meters, with open sky above it. The city's layout puts no buildings, fires or trees there, so it needs no blueprint
- **One at a time:** each valkyrie comes down, lets her rider off and flies up before the next one lands. They leave the same way
- **Rooftops** (decided): the valkyries [roost on the city's roofs](LOGIC.md#roosting) while the trader and guards stay, as a traveler's does
- **Roofs they can stand on:** a full party needs 4 within 30 meters of the landing spot, flat or sloping 30 degrees at most, at least 2.5 meters up and with 5 meters clear above. The game's grausten roofs all slope 45 degrees, so some buildings need a flat top at least 3 meters across

### Buy

| Supply | Coins a day | From |
| --- | --- | --- |
| Sap | 264 | A Mistlands trader, at 8 each |
| Fiery spice | 80 | The Bog Witch, 200 for 5 |
| Magecaps | 80 | A Mistlands trader, at 8 each |
| Jotun puffs | 32 | A Mistlands trader, at 8 each |

- Everything here comes to 456 coins a day
- **Healing mead isn't in this.** Honey, blood clots and royal jelly don't come from the Ashlands, so the Merchants would buy major healing mead at 45 coins each

### Sell

Asksvin hides pay for it. Hunting only the meat the city needs brings about 59 hides a day, worth 590 coins at 10 each. That leaves about 134 coins a day, enough for nearly 3 healing meads.

## What the Mod Needs

In the order to build it:

1. **An Ashlands kind of city** (built): `CityKind.Ashlands`, with its professions, names and Watch
2. **Diets and cooking** (built): see [An Ashlands City's Food](CITYFOOD.md#an-ashlands-citys-food) in CITYFOOD.md
3. **Crops inside the walls** (built, but for where the layout puts them): see [In an Ashlands City](CITYFOOD.md#in-an-ashlands-city) in CITYFOOD.md
4. **Foraging** for fiddleheads and smoke puffs (built): see [Hunting and Foraging for a City](QUESTS.md#hunting-and-foraging-for-a-city) in QUESTS.md
5. **Hunts** for asksvin tails and volture meat, each by how short it is (built): see [Hunting and Foraging for a City](QUESTS.md#hunting-and-foraging-for-a-city) in QUESTS.md
6. **Fiery spice** (built): see [Buying Spice](QUESTS.md#buying-spice) in QUESTS.md
7. **Traders** (built, coming by the road for now): see [EVENTS.md](EVENTS.md#in-a-city-1) for when they come, [TRADER.md](TRADER.md#in-a-city) for what they bring and [JOBS.md](JOBS.md#trade-with-the-trader) for what the Merchants buy and sell
8. **Traders on valkyries,** taking turns at the [landing spot](#the-landing-spot) and flying out again. Travelers from the Mistlands already fly in and have their valkyries roost on roofs, and a harbor's valkyries already take turns at theirs
9. **Fueling the shield generators** (built): see [Fuel a Shield Generator](JOBS.md#fuel-a-shield-generator) in JOBS.md
10. **Reinforced grausten** (built, but for the layout reading walls made of it, which needs your blueprints): see [The Walls](#the-walls)
11. **Placing the city:** its layout, and a portal hub with 2 portals. It needs your blueprints
    - The search for [sites](#the-site) and clearing the lava under it are built
    - Its names and colors are built. Its names are those kept for the Ashlands, ending in -borg or -berg. Its color is picked as a [harbor's](MISTLANDS_CITIES.md#colors) is, going only by the other Ashlands cities
12. **Dialog** for life in the Ashlands (built): see [Dialog](#dialog)

What's left all waits for your blueprints: step 8, the layout's parts of steps 3 and 10, and step 11.

## Dialog

Built, and said once the cities are placed. The city's Vikings talk about their work and about living in the heat (see [In an Ashlands City](DIALOG.md#in-an-ashlands-city) in DIALOG.md). Its Dvergr have no lines about the city yet, as a harbor's do.

## Why Not the Others

**Onions stay.** The feasts need them anyway, and the one field covers both. Buying the soup instead would cost about 225 coins a day. Volture eggs have the same health and stamina, but they can't be eaten or cooked.

For the 12 on the PC diet who aren't mages, in place of the volture meat:

| Food | Health | Stamina | Why not |
| --- | --- | --- | --- |
| Mashed Meat | 100 | 34 | About 24 more fiddleheads a day, and as much volture meat as the Hunters can spare |
| Fiery Svinstew | 95 | 32 | About 24 smoke puffs a day, 14 more forage trips a week |
| Piquant Pie | 105 | 35 | About 80 barley a day from a Plains village, about 160 coins |

For the mages, Sparkling Shroomshake (90 eitr) in place of the marinated greens takes 9 more sap a day, about 72 coins.

## To Check

- **Vines:** that one planted every 3 meters nearly always bears berries low enough to pick, which is partly chance, so it takes a test in the game
- **Hunting:** that Hunters bring down as many prey a day in the Ashlands as in the Mistlands
- **Healing:** 10 tails a day for the Dvergr is the harbor's guess. Ashlands PC Dvergr have 1,000 health against 350, so they may eat more
- **Healing mead:** how many a day the city drinks

## Where the Numbers Come From

- **From the game's files:** food stats, recipes, what grows where, how wild plants grow back and what they give, the dome's reach and the spice's price
- **From the mod's docs and code:** hunt yields, a Plains city's onion harvest, trader prices and eating a food again at 60% worn off
