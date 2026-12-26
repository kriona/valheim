# Viking Villages - Events

Every event a village can have on a day, and how a village rolls for them, and the events the world itself has (see [World Events](#world-events)). [LOGIC.md](LOGIC.md) has everything else the villages do, [PROGRESSION.md](PROGRESSION.md#events) the events of each biome, and [COMMANDS.md](COMMANDS.md#events) the command for trying them out.

Times of day are shares of the game's day, as the game counts it: 0 is midnight, 0.25 dawn, about 6 in the morning, 0.5 noon and 0.75 nightfall, about 6 in the evening.

## How Events Are Rolled

- A village rolls for its events the first time it's loaded on a day, on the game that runs it - at midnight while you're there, or when you first come near it later in the day. It only rolls once it has living Vikings loaded and isn't being disbanded
- Each event of the village's biome that's off its cooldown gets a roll of its own against its chance, so a village can have several events on a day, or none
- Each event rolled starts at a random time within its window - or from now to the end of its window when the village is rolled partway through it. Rolled after its window has closed, it doesn't happen that day
- An event waits past its time while it can't start yet, like the Traveling Viking during a raid. One that still can't start by the end of its window is missed - but one whose time falls in its window's last moments, or that's rolled then, always gets a try, so it can start a moment after its window closes
- The biome a Traveling Viking or a Wandering Trader's party comes from is picked on the event's first try, saved on the village, and kept for every try that day until they come - so one held back on the road by an enemy near the village waits to come by the road, rather than coming through a city's [portal hub](CITIES.md#portal-hub) from another biome instead. It's picked again only once they can no longer come from there - the hub's portal to their biome is no longer joined, or at a city another traveler from that biome has arrived first
- The rolls are kept only for as long as the game is running, and only by the game that runs the village. A village no player is near has no events, and one you leave before an event starts misses it - unless you're back before its window closes
- The day an event starts is saved on the village, and its cooldown counts from that day, so a missed event doesn't count toward its cooldown. A cooldown of 6 days means the event can start again on the 6th day after the day it last started

## Events

### Traveling Viking

| Chance a day | Cooldown | Village biomes | Arrives |
| --- | --- | --- | --- |
| 10% | 6 days | Meadows to the Plains | Between noon (0.5) and two game hours before dusk (0.627, about 3 in the afternoon) |

A PC Viking from a biome at least three harder than the village's stops by for the night - from the Mountains to the Deep North for a Meadows village, and only the Deep North for a Plains one, each biome as likely. They don't come while a raid is on the village or an enemy holds back its newcomers (see [Coming Back and Joining](LOGIC.md#coming-back-and-joining) in LOGIC.md), and come from outside the fence, out of your sight, walking in the way a newcomer does.

**Who they are**

- Rolled up as a Viking of their own biome, with its gear, skills, health and odds - never given a bow because the village has none. They have a name no Viking of the village goes by, and no byname
- They arrive having just eaten three of their biome's foods, and carrying 25-30 more (see [Starting Food](PROGRESSION.md#starting-food))
- They're only visiting, so they're never one of the village's own - they take no bed, keep no watch, go on no quests and don't count toward its Vikings. One who dies isn't mourned or brought back, and with Zombie Apocalypse rises as a zombie like any PC Viking
- They never learn, use or teach a forsaken power
- You can talk to them, and they greet you and pass on your news, but you can't rename them or open their inventory
- Once they know you, they have "(Traveler)" after their name in pink, and with `debugmode` on, always

**Where they come from and go**

They come from one village and are on their way to another, picked at random from every village in the world - those you've found and those with only a name settled for them yet - and 10 far-off villages no village in the world goes by. The far-off villages stay the same in a world, and when one comes to be a village's name, the next unused name takes its place. When either of their villages has Vikings, they know a few of them by name and mention them now and then.

**Their visit**

- By day they mostly talk with the village's Vikings and sit by the fire a while, and now and then rest by it or pet the village's animals, but do none of its chores (see [JOBS.md](JOBS.md#travelers)). The first time they talk with each of the village's Vikings, they shake hands as the talk starts (see [Shake Hands](JOBS.md#shake-hands) in JOBS.md). They eat their own food when they're hurt or to keep their foods up
- They fight off anything that threatens the village, like its own PC Vikings, and keep guard through a raid
- At dusk they gather at the fire with the rest, and sit by it the whole night - on a sitting log or other seat when there's one free - right through any storm
- In the morning, 1-2 game hours after the village wakes, they go to the nearest village chest with food in it, take 3-4 of the food it holds most of and leave 3-4 of their own, then say goodbye, walk out past the village's edge and head off out of your sight. They're gone once no player is within 40 meters of them
- A traveler can't reach a chest in a game hour sets off without trading
- The village talks about them while they're there and for 2 game days after they were due to leave, but stops once they die (see [Travelers](DIALOG.md#travelers))

#### Their Animals

Half the travelers from a biome with an animal bring one along, tamed, with 0-2 stars, each as likely:

| Traveler's biome | Animal | Saddled | Where it keeps |
| --- | --- | --- | --- |
| Mountains | Wolf | No | By its traveler |
| Plains | Lox | Yes | At the village's edge |
| Mistlands | Valkyrie, with Flight of the Valkyrie | Yes | On a roof |
| Ashlands | Asksvin | Yes | At the village's edge |
| Deep North | Moose | Yes | At the village's edge |

The valkyries are [Flight of the Valkyrie](../FlightOfTheValkyrie/README.md)'s, so without it a traveler from the Mistlands comes without one.

- It comes in beside its traveler, and is named once they have a name, with one of its kind's names (see [Animal Names](NAMES.md#animal-names)) that isn't its traveler's own - but a valkyrie, who has a name of her own from the start, which she tells you herself (see [Talking](../FlightOfTheValkyrie/README.md#talking) in Flight of the Valkyrie's README)
- A wolf keeps by its traveler wherever they go outdoors, and waits at the door of a house they go into, never going inside - but at a city, where it lies in a farmhouse (see [In a City](#in-a-city))
- A lox, asksvin or moose carries its traveler in, riding in its saddle, along its own path toward the middle of the village. At a village's stake wall it goes in through the gates nearest its way, opening them if they're shut and shutting them behind it. They get off once it's inside the village, and it goes back to wait at the spot outside the fence where they came in. With an enemy within 15 meters, they get off to fight and walk the rest of the way, the animal keeping by them
- A valkyrie flies her traveler in from 50 meters farther out, 15 meters above the ground, rising in time over anything high ahead, like one of the Plains' huge standing stones (see Flight of the Valkyrie's [README](../FlightOfTheValkyrie/README.md#flying)), and lands with them on open ground near the village's middle - the nearest within 30 meters with nothing built, no tree and no rock within 4 meters of it, or her spot just past the village's edge when there's none - where they get off. She then flies up to the nearest roof she can stand on and roosts there while they stay (see [Roosting](LOGIC.md#roosting) in LOGIC.md), coming down to defend the village when it's attacked and going back up to a roof once it's safe. With an enemy that fights back within 15 meters of them as they fly in, she lands where she is and they get off to fight. When there's nowhere out of your sight that far out, they start from where they'd have walked in from
- As a valkyrie flies her traveler in, once she's within 60 meters of the village's edge and before she's in it, the village's Viking nearest her who's awake and not fighting shouts that she's coming and from which way - like "A valkyrie, coming in from the north!" - once for each arrival (see [Speech](DIALOG.md#speech) in DIALOG.md)
- As they leave, a traveler with a lox, asksvin or moose walks out to it, gets on and rides off away from the village, gone once no player is within 40 meters of them. A traveler with a valkyrie calls her by name from where they stand, 3 seconds after saying goodbye (see [Travelers](DIALOG.md#travelers) in DIALOG.md), and waits for her - she comes down from her roof to open ground near them, they walk over and get on, and she flies them off, gone once no player is within 80 meters, since she's seen far off in the sky. One whose valkyrie hasn't come within a minute, or who can't get to their animal, walks
- It fights off anything that threatens its traveler or the village, and whatever its traveler fights it takes up too, however far off - and its traveler takes up whatever it fights, unless it's farther from the village than they'd follow an enemy or outside a city's walls at night. A wolf goes back to its traveler after a fight, a valkyrie up to a roof, and any other animal to its spot
- It's angry at you whenever its traveler is, and hurting it counts as hurting its traveler - it angers them, however far off, and every Viking within 20 meters of either of them, and they forgive you the same way. It's never at odds with the Vikings, angry or not
- You can't hurt a valkyrie or her traveler without PVP turned on, the same as another player - her traveler even once she's dead, and she until she stays on with the village. With your PvP off, your Staff of Protection shields them both, unless her traveler is angry at you
- You can pet it, and so can the village's Vikings and its traveler, but you can't tell it to follow or stay, rename it or ride it - looking at its back or saddle, you pet it the same way. A valkyrie you talk to rather than pet, her back too, and neither the village's Vikings nor her traveler pet her
- It goes with its traveler as they set off - a wolf at their side, a lox, asksvin or moose carrying them and a valkyrie flying them - and heads off out of your sight once they're gone, gone once no player is within 40 meters of it, or for a valkyrie, flies off and is gone once no player is within 80 meters. A traveler who leaves while you're away takes it too
- When its traveler dies, it stays on with the village as an ordinary tamed animal, keeping its name and saddle, and you can tell it what to do, rename it and ride it like any of your own. The Vikings still pet it, and it's still never at odds with them

**When you leave**

A traveler waits where they are while no player is near, like the village's own Vikings. Come back before they were due to leave and the visit goes on. Come back after it, and they've traded their food at a chest and gone, a few seconds after the village loads.

#### Dvergr Travelers

A traveler from the Mistlands or the Ashlands is one of the game's own Dvergr from there 20% of the time, rather than a PC Viking - from the Mistlands a rogue or a mage at even odds, each kind of mage as likely, and from the Ashlands always their rogue. They visit the way a Viking traveler does, with these differences:

- They come from one village and go on to another, and bring their biome's animal half the time, the same as a Viking traveler - an Ashlands asksvin or, with Flight of the Valkyrie, a Mistlands valkyrie, which they ride and fly in and out on, sitting in its saddle with their legs bent around it, and getting off where a Viking would. On the ground they walk in to a spot by the village's fire, as a [Dvergr envoy](#dvergr-envoy) does
- They have a Dvergr's name, which they tell you the first time you talk to them (see [The Game's Dvergr](LOGIC.md#the-games-dvergr) in LOGIC.md), and once they know you, "(Traveler)" after it in pink - with `debugmode` on, always
- They're as hard to hurt as an envoy's Dvergr: you can't without PVP turned on, the village's Vikings and tamed animals never fight them, and they open and close a city's doors (see [Dvergr Envoy](#dvergr-envoy))
- By day they mostly talk with the village's Vikings, sit by the fire a while, pet the village's animals and stroll about. The village's Vikings come to greet them once they've reached the fire, shaking their hand, as they do an envoy
- From dusk they sit by the fire all night, on a free seat by it - a sitting log, bench or chair outside the houses, clear of the flames and no farther out than the ring the Vikings gather in - posed sitting by bending their bones, as an envoy's Dvergr sit; with none free, they stand at their spot by the fire, facing it, looking again every 10 seconds
- They carry no food, since the game keeps none for its creatures. In the morning they still go to the nearest village chest with food in it, take 3-4 of the food it holds most of and leave 3-4 of their own biome's foods - those they didn't take first (see [Starting Food](PROGRESSION.md#starting-food))
- They fight anything that threatens the village, and take up whatever their animal fights, the way a Viking traveler does
- They speak as the game's Dvergr do, chatty and grumbling about their knees, the noise and the Vikings' wooden walls, and the village talks about them while they're there and after they've gone (see [Dvergr Travelers](DIALOG.md#dvergr-travelers) in DIALOG.md)
- `vv_event traveler <biome> dvergr` sends one at once (see [COMMANDS.md](COMMANDS.md#vv_event))

#### In a City

A [city](CITIES.md#traveling-viking) has its own edition of the event:

| Chance a day | Cooldown | Arrives |
| --- | --- | --- |
| 66%, rolled twice a day | None | As in a village, at least half a game hour after the last guest of the day |

- A city has up to 2 travelers at once, each from a different biome - any but the Plains, each as likely
- One from the Meadows, Black Forest, Swamp or Mountains comes out of the portal hub's portal to their biome, from the village on its other side, and only while that portal is joined. Rather than waiting on an enemy that holds back the city's newcomers, they wait only until no raid is on and no hostile creature but harmless prey is within 20 meters of the portal, wherever else around the city one is - as Vikings coming home out of it do (see [Coming Home](QUESTS.md#coming-home) in QUESTS.md). They talk about that village and about visiting the city (see [Travelers in a City](DIALOG.md#travelers-in-a-city)), and go home through the same portal, walking into it once they've traded their food
- One from the Mistlands, Ashlands or Deep North comes by the road or sea and leaves the same way, as in a village - and one from the Mistlands or the Ashlands is one of the game's Dvergr 20% of the time (see [Dvergr Travelers](#dvergr-travelers)), who strolls the city, goes into its shops and sits a while in its taverns by day, as an envoy's Dvergr do, and spends the night in a free tavern chair from 20:00, standing in the tavern when there's none, until they're up at 6:00 - joining the crowd in the plaza for a [Harvest Festival](#harvest-festival) or a [wedding](#wedding), without a cap or Tankard
- The city's guests arrive at least half a game hour apart, and a traveler leaves at least half a game hour apart from the city's other travelers
- They stay in the city and on its farms, and keep the city's evening: free all day, in a tavern with the city's Vikings from 20:00, and from 22:15 - after a [trader's party](#in-a-city-1), which claims its beds first - in a free tavern bed - never one a Viking calls their own - or, with none free, on a chair in the tavern or its ground floor. They're up at 6:00
- The Jarl comes to find each of them and welcome them, shaking their hand (see [Welcome a Traveler](JOBS.md#welcome-a-traveler) in JOBS.md)
- Through a raid they take places as the city's PC Vikings do, rather than keeping guard - up on the walls with a bow, holding the gate nearest the raid without one, and against fliers guarding the barracks (see [Defend the City](JOBS.md#defend-the-city) in JOBS.md). A Dvergr traveler takes a place as a [Dvergr envoy](#in-a-city-2) does
- Their animals: a wolf, which comes through the portal with its traveler from the Mountains, keeps to the farmhouse of one of the city's farms, outside the walls day and night, rather than by its traveler. It walks in through the farmhouse's door, opening and closing it the way the Vikings do, and lies down on the floor, its body on the ground, at the spot farthest from the farmhouse's doors, chests, crafting stations and torches, clear of its walls and furniture, facing the nearest door. It gets up to fight an enemy within 25 meters, or once it's hurt, staying up 15 seconds after, and goes back in to lie down once it's safe - and it still takes up whatever its traveler fights, however far off. One that can't get to its spot within a minute lies down wherever it got to, and until the farmhouse is loaded and built with room for it, it keeps around the middle of the farm. A valkyrie lands her traveler outside the walls, at her spot past the city's edge, and they walk in through the gate, while she roosts on the city's buildings and walls. A lox, asksvin or moose waits outside the walls where its traveler came in, as at a village's edge

### Wandering Trader

| Chance a day | Cooldown | Village biomes | Arrives | Leaves |
| --- | --- | --- | --- | --- |
| 10% | 6 days | Every biome | Between just after dawn (0.27) and about 8 in the morning (0.33) | In the afternoon (0.65), or 3 game hours after arriving when that's later |

An NPC Viking trader comes to trade, with a PC Viking who guards them and pulls their cart of wares - or now and then one or both of them is one of the game's Dvergr (see [Dvergr Traders](#dvergr-traders)). They don't come while a raid is on the village or an enemy holds back its newcomers (see [Coming Back and Joining](LOGIC.md#coming-back-and-joining) in LOGIC.md), and come from outside the fence, out of your sight, walking in the way a newcomer does. What they trade, and for how much, is in [TRADER.md](TRADER.md).

**Who they are**

- Both are from the same biome - the village's own half the time, one harder a quarter of the time and two harder a quarter, but never past the Deep North, so an Ashlands village's are from the Ashlands or the Deep North, each as likely, and a Deep North village's always from the Deep North
- Each is rolled up as a Viking of that biome, the trader as an NPC Viking and the guard as a PC Viking, never given a bow because the village has none, with a name no Viking of the village goes by and no byname. They arrive having eaten three of their biome's foods, and carrying 5-6 more
- They're only visiting, so they're never the village's own - no bed, watch, quests or chores, and they don't count toward its Vikings. One who dies isn't brought back, and with Zombie Apocalypse rises as a zombie like any PC or NPC Viking
- They never learn, use or teach a forsaken power, and you can't rename them or open their inventory. The trader's wares are kept apart from their inventory, so they weigh nothing and never drop
- The trader always has "(Trader)" after their name in yellow, so they show as Viking (?) (Trader) until they know you. The guard shows as Viking (?) until then, and after with "(Guard)" in yellow after their name - with `debugmode` on, always

**Their visit**

- The guard pulls the cart in toward the middle of the village and sets it down 3 meters inside its edge, on the side they came in from, full of crates, though there's nothing in it. You can't open it, and like the Vikings' own carts, you can't pull it while they're near (see [Taking the Vikings' Carts and Boats](LOGIC.md#taking-the-vikings-carts-and-boats) in LOGIC.md). The trader keeps by the guard as they come in
- Then they walk to the village's middle, the trader to a spot 5 meters from its gathering fire, on the cart's side, and the guard beside them. Each introduces themselves as they get there - greeting the nearest player within 20 meters and getting to know every player that near - and the village's Vikings come up to greet them, one at a time, shaking their hand - each while they're in the village, so one out foraging greets them once they're back (see [Shake Hands](JOBS.md#shake-hands) in JOBS.md)
- The trader stays at their spot to trade, talking with any of the village's Vikings who come up to them. Talk to them and they open their wares (see [TRADER.md](TRADER.md)), standing still facing you for as long as you have them open, even past their time to leave - but not while they're in danger, with a raid on, alerted or an enemy that fights back within 20 meters of them, when they put you off and close their wares. The village's Vikings trade with them too, one at a time - selling their treasure, what they have too much of and what lies on their dump pile, and buying what they need (see [Trade With the Trader](JOBS.md#trade-with-the-trader) in JOBS.md). The guard strolls about, stands about, talks with the village's Vikings and pets the village's animals, and every so often goes back to stand by the trader for 30-60 seconds
- Through a raid, the trader hides in the standing house of the village's core nearest them, the way the village's NPC Vikings do, and the guard keeps by them, fighting off anything that comes near. They go back to their day once it's over, and leave only once it's over
- When one of them dies, the other walks to where they fell, mourns them and leaves at once, pulling the cart away - the trader pulls it when the guard died. When both die, the cart stays where it is, an empty cart of the Vikings' that you can open like their own
- In the afternoon they say goodbye. The guard walks to the cart, hooks it up and pulls it out past the village's edge, 25 meters out on the side they came in from, then heads on away from the village out of your sight, turning aside where the ground ahead can't be walked, and the trader keeps by them. They're gone, cart and all, once no player is within 40 meters of them
- The village talks about them while they're there and for 2 game days after they were due to leave, but stops once the trader dies (see [Wandering Traders](DIALOG.md#wandering-traders))

**When you leave**

They wait where they are while no player is near, like the village's own Vikings. Come back before they were due to leave and the visit goes on. Come back after it, and they're gone with their cart, a few seconds after the village loads.

#### Dvergr Traders

Either of the party can be one of the game's own Dvergr rather than a Viking, by the biome they come from:

| From | Trader | Guard |
| --- | --- | --- |
| The Meadows to the Plains | Both are Dvergr 20% of the time, and Vikings otherwise | |
| The Mistlands | Dvergr half the time | Dvergr half the time, each rolled on its own |
| The Ashlands | Dvergr half the time | Dvergr half the time, each rolled on its own |
| The Deep North | Always a Viking | Always a Viking |

- A Dvergr trader is a rogue - the Ashlands' rogue from the Ashlands - who wears Haldor's or Hildir's model, each as likely, and walks with the Dvergr's own walk, the model's bones following a hidden Dvergr's as they move. Haldor's stands about as Haldor does, with his own greeting, talking, buying and selling moves. Hildir's stands up straight as Hildir does, turning her head to look at you, but with her arms hanging at her sides rather than her hands on her hips, even as she greets you and trades. Haldor's sits only where the trader sits, like a tavern chair in a city, with Haldor's own sitting down and getting up, and Hildir's sits there as the Dvergr do. A trader wearing Hildir's has a woman's Dvergr name, and half of them wear Hildir's red dress with its green and maroon beads, while the rest each wear one of five other colors, each as likely, with beads to match: blue with amber and white, green with amber and maroon, purple with gold and teal, ochre with blue and maroon, or charcoal with red and silver. The bodice stays white, and every player sees the same dress on the same trader
- A Dvergr guard is a rogue or a mage from the Mistlands at even odds, each kind of mage as likely, and from the Ashlands always their rogue, as for a [Dvergr traveler](#dvergr-travelers). One from an easier biome is one of the Mistlands
- They visit the way a party of Vikings does - pulling the cart in and setting it down, walking to the middle, introducing themselves, trading from the same spot, hiding and keeping by the trader through a raid, mourning each other and pulling the cart away in the afternoon - with these differences:
  - They have a Dvergr's name, which they tell you the first time you talk to them (see [The Game's Dvergr](LOGIC.md#the-games-dvergr) in LOGIC.md). A trader in Haldor's or Hildir's model shows as Trader (?) until then - or Dvergr (Trader) with `debugmode` on - and after with their name alone, and a Dvergr guard with "(Rogue)" or "(Mage)" after theirs, and both with "(Trader)" or "(Guard)" in yellow after that - with `debugmode` on, always
  - The Dvergr guard pulls the cart with its handle lowered to their height, 0.6 meters off the ground. A Dvergr trader pulls it once the guard has died
  - The trader carries no weapons and never fights: they run from anything that comes at them. A Dvergr guard fights what comes near the trader, and they're as hard to hurt as an envoy's Dvergr (see [Dvergr Envoy](#dvergr-envoy))
  - When both are Dvergr, they talk with each other now and then - the guard as one of the things they do by day, and the trader as they go back to standing at their spot
  - They speak as the game's Dvergr do, chatty and grumbling about the cart, their knees and the noise, and a trader in Haldor's or Hildir's model hears about the likeness now and then (see [Dvergr Traders](DIALOG.md#dvergr-traders) in DIALOG.md)
- In a city they trade from the Merchant's shop the same way, or from the plaza while a Dvergr envoy's mages are in the shop. They spend the evening and night in a free tavern chair, standing in the tavern when there's none, and join the plaza's celebrations, as a Dvergr traveler does. Through a raid a Dvergr trader hides in the nearest of the city's buildings and a Dvergr guard takes a place on the walls or at the gate, or in the plaza against fliers, as an envoy's Dvergr do, and a party that came through a portal leaves through it
- `vv_event trader dvergr` sends a party of two Dvergr at once, and `dvergrtrader` or `dvergrguard` only the one (see [COMMANDS.md](COMMANDS.md#vv_event))

#### In a City

A [city](CITIES.md#wandering-trader) has its own edition of the event:

| Chance a day | Cooldown | Arrives | Leaves |
| --- | --- | --- | --- |
| 66% | 1 day, so at most one comes a day, on days in a row too, but never while another trader is still in the city | Between 9 and 11 in the morning (0.375 to 0.458), at least half a game hour after the last guest of the day | The next morning, as a traveler does, at least half a game hour apart from the city's other guests |

- Half the time, when the city's [portal hub](CITIES.md#portal-hub) has a joined portal to a biome easier than the Plains, the trader and guard come out of it from one of those biomes, each as likely - and otherwise they come by the road, from a biome picked as for a Plains village. The way they come is picked once for the day, so a party held back on the road keeps waiting to come by the road (see [How Events Are Rolled](#how-events-are-rolled)). A party coming out of a portal waits only until no raid is on and no hostile creature is within 20 meters of it, wherever else around the city one is, as a traveler out of one does
- One who comes by the road comes stocked for the city: a Plains trader's wares with twice the bread, cooked lox meat and barley and 2 stacks of cloudberries (see [TRADER.md](TRADER.md#in-a-city)). One who comes through a portal trades what their own biome's traders do, buying and selling its goods, like the raspberries, copper or silver the city keeps
- The guard of a party that came by the road sets the cart down in the middle of the city's farm nearest where they came in, outside the walls, and pulls it away from there the next morning. A party that came through a portal has no cart, and goes home through the same portal the next morning
- The guard of a party that came through a portal stays at its spot beside the trader's all day, walking back to it after a talk, never off about the city or its farms
- The trader trades from the Merchant's shop rather than by the fire, and the guard stands beside them there, 2.5 meters from their spot toward the middle of the shop. The trader stays inside the walls, and the guard in the city and on its farms
- The Jarl comes to find the trader and welcome them once they're in the shop, shaking their hand (see [Welcome a Traveler](JOBS.md#welcome-a-traveler) in JOBS.md)
- Through a raid the trader hides as the city's NPC Vikings do - in the barracks against fliers, or the nearest house once an enemy is inside the walls - and the guard takes a place as the city's PC Vikings do rather than keeping by them - up on the walls with a bow, holding the gate nearest the raid without one, and against fliers guarding the barracks (see [Defend the City](JOBS.md#defend-the-city) in JOBS.md). A party that came through a portal doesn't help defend the city: as soon as a raid comes, both walk back to their portal and leave through it for good
- What a party that came through a portal says leaves out their cart and the road, with lines of the portal in its place (see [Wandering Traders in a City](DIALOG.md#wandering-traders-in-a-city))
- They keep the city's evening together: in the tavern nearest the plaza from 20:00, and from 22:00 in a free bed there - never one a Viking calls their own, and never in any other house, the one the trader shelters in through the rain included - or, with none free, on a chair or the ground floor. They're up at 6:00
- The city's Merchant trades with them without leaving the shop, calling the trader over to strike a deal settled through the city's chests - selling its spare treasure and excess, buying what the city is low on - and shakes the trader's hand on each deal, the trader going back to their spot after (see [Trade With the Trader](JOBS.md#trade-with-the-trader) and [Shake Hands](JOBS.md#shake-hands) in JOBS.md)
- What they say about leaving in the afternoon, or about the middle of the village, they say about staying the night and the Merchant's shop instead (see [Wandering Traders in a City](DIALOG.md#wandering-traders-in-a-city))
- While the city is low on food, the trader gives it all the food they have for sale, before trading, or as soon as it turns low with them there. They still sell what the city's cooks make food from, like onions and barley. Each food goes in the nearest chest with room for it, a food without its own chest in the Cookhouse's pantry (see [Food](CITIES.md#food) in CITIES.md). What there's no room for they keep for sale, looking for room again every 5 minutes. They and the guard are sorry for its hard times (see [Wandering Traders in a City](DIALOG.md#wandering-traders-in-a-city))

### Dvergr Envoy

| Chance a day | Cooldown | Village biomes | Arrives | Leaves |
| --- | --- | --- | --- | --- |
| 10% | 6 days | The Mistlands and the Ashlands | Between just after dawn (0.27) and about 8 in the morning (0.33) | In the afternoon (0.65), or 3 game hours after arriving when that's later |

The Dvergr send an envoy to a Mistlands village - two Dvergr rogues, a Dvergr mage and two Dvergr Vikings - or to an Ashlands village, from the Ashlands' Dvergr - three of their rogues and two Dvergr Vikings (see [Dvergr Vikings](LOGIC.md#dvergr-vikings)). They don't come while a raid is on the village or an enemy holds back its newcomers (see [Coming Back and Joining](LOGIC.md#coming-back-and-joining) in LOGIC.md), and come together from outside the fence, out of your sight, walking in the way a newcomer does.

**Who they are**

- The Dvergr are the game's own - the Mistlands' rogues, with a plain, fire, ice or support mage, each as likely, or the Ashlands' rogues, with three times the health. Inside the village they carry their weapons slung on their backs until a fight (see [The Dvergr](LOGIC.md#the-dvergr) in LOGIC.md). Two Dvergr Vikings come, made the way the outposts' of the envoy's biome are, with its gear
- Each Dvergr Viking is one of three, each as likely - one of the village's own who left to work for the Dvergr, an old friend who has come along with the Dvergr before, or one who has spent years with the Dvergr and is glad to be among Vikings again. What they say goes by it, and by the biome they come from (see [Dvergr Envoys](DIALOG.md#dvergr-envoys))
- They're only visiting, so they're never the village's own - no beds, watch, quests or chores, and they don't count toward its Vikings
- You can't hurt any of them without PvP turned on, the same as the village's PC Vikings, in place of the Dvergr's own rules. With PvP on, hurting one angers it and every Dvergr and Viking within 20 meters, as hurting a Viking does. Angry or not, they're never at odds with the Vikings or the village's tamed animals, and the kill commands spare them unless they're angry at you or your PvP is on. With your PvP off, your Staff of Protection shields them as it shields the village's PC Vikings, unless they're angry at you
- You can talk to the Dvergr Vikings, who greet you and pass on your news, and to the Dvergr, pressing E at them, who tell you their name the first time, as the game's Dvergr do anywhere (see [The Game's Dvergr](LOGIC.md#the-games-dvergr) in LOGIC.md), and then chat and grumble about the visit the way the game's own Dvergr do, and turn to you a while when they're standing about or strolling. What the Dvergr say now and then, greeting you and as you walk off is about their visit, in place of the game's own lines for the Dvergr at home in their mines and the wilds (see [Dvergr Envoys](DIALOG.md#dvergr-envoys) in DIALOG.md)

**Their visit**

- Each walks in to a spot of their own 6 meters from the village's gathering fire, spread out around it, the first on the side they came in from
- The village's Vikings come up to greet them, each Viking greeting one of them and shaking their hand - kneeling to one of the Dvergr - while they're in the village, so one out foraging greets them once they're back (see [Shake Hands](JOBS.md#shake-hands) in JOBS.md)
- By day they stand about, stroll about the village, pet its animals, go back to their spots by the fire a while and talk with the village's Vikings - the Dvergr Vikings far more than the Dvergr - and the village's Vikings come up to talk with them too (see [JOBS.md](JOBS.md#dvergr-envoys))
- They fight off anything that threatens the village, and help the village's Vikings fight a raid - going after the raider nearest them, anywhere in the village or within 20 meters past its edge, whenever they have nothing to fight, and keeping to their spots by the fire between raiders. They leave only once it's over
- In the afternoon, one of them hands the village a gift - the first of the Dvergr Vikings, or else the mage, or else the first of the rogues. They walk up to one of the village's Vikings within 30 meters - one standing or strolling about if there is one, or else any who's up and about in the village - and hand it over as they talk, and the Viking carries it to one of the village's chests. With no one to hand it to for a minute, it goes to the nearest of the village's Vikings who's up and about, wherever they are. If there are none, they put it in the chest the Vikings would, and it's lost only when no chest has room. The rest of the envoy waits up to 2 minutes for it
- The gift is one of these, each as likely:

| Envoy from | Gifts |
| --- | --- |
| The Mistlands | 2-3 black cores, 10-15 soft tissue, 15-20 black marble, 5-8 blue jute, or 3-5 Dvergr extractors |
| The Ashlands | 15-20 grausten, 15-20 blackwood, 5-8 ceramic plates, 10-15 sulfur, or 3-5 flametal ore |

- Then they say goodbye, walk out past the village's edge, 25 meters out on the side they came in from, and head off out of your sight. They're gone once no player is within 40 meters of them
- When one of them dies, the rest leave at once, without handing over the gift, a Dvergr Viking saying why - or through a raid, they stay and fight until it's over, then leave the same way
- The village talks about them while they're there and for 2 game days after they were due to leave, but stops once one of them dies (see [Dvergr Envoys](DIALOG.md#dvergr-envoys))

**When you leave**

They wait where they are while no player is near, like the village's own Vikings. Come back before they were due to leave and the visit goes on. Come back after it, and they're gone a few seconds after the village loads, having handed their gift to one of the village's Vikings, or left it in a chest.

#### In a City

A [city](CITIES.md#dvergr-envoy-city-edition) has its own edition of the event:

| Chance a day | Cooldown | Arrives | Leaves |
| --- | --- | --- | --- |
| 10% | 6 days | As in a village, at least half a game hour after the last guest of the day | In the afternoon, as in a village, at least half a game hour apart from the city's other guests |

- The envoy comes from the Mistlands: two Dvergr rogues, four Dvergr mages, each of a kind picked for them - but the Ambassador, the 2-star mage - and two Dvergr Vikings
- One to a Mistlands city comes from the Ashlands instead, with the Ashlands' rogues, [mages](LOGIC.md#ashlands-mages) and Dvergr Vikings, the Ambassador an Ashlands mage too. There are no Mistlands cities yet
- The same Ambassador comes with each envoy to a city: a fire, ice or support mage, picked for the city's first envoy, with a name of their own (see [The Game's Dvergr](LOGIC.md#the-games-dvergr) in LOGIC.md). The city keeps their name, their kind of mage and the players they've told their name to, so a player who met them still sees their name on the next visit, and they talk to them as someone they know. Once the Ambassador dies, the city forgets them, and the next envoy brings a new Ambassador, of a kind picked again, whom no one knows
- While they're in the city, each of them shows "(Envoy)" after their name in purple, and the 2-star mage, who keeps with the Jarl, "(Ambassador)" - on their hover text and over their health bar
- They don't come on the day of a [Harvest Festival](#harvest-festival) or a wedding
- They come together from the far end of the stone path out through the first gate's farm, in your sight or not, and walk in along it through the gate where the Jarl waits for them - not while an enemy holds back the city's newcomers, or is within 20 meters of the path's end or the way from it to the gate, or 30 meters of the gate. From the start of the day they're expected until they've all come to their spots in the city, no monster spawns within 60 meters of that path or the gate - the world's own, an event's or a raid's
- Any of them still outside the walls at night wave to be let in, one for all of those at the gate (see [Gates](LOGIC.md#gates) in LOGIC.md)
- That morning, the Jarl waits inside the city's first gate for them, saying the Dvergr are expected - getting up for it straight away once the envoy is on its way in - and the Jarl's spouse waits 2.5 meters along the gate from them, coming whatever their schedule says once the envoy is on its way in (see [Host the Dvergr Envoy](JOBS.md#host-the-dvergr-envoy) in JOBS.md)
- The Ambassador and the Jarl are together the whole visit. The Ambassador walks in to the gate and waits there for the Jarl, up to 120 seconds, then shakes their hand and walks in with them to the Jarl's house, the Jarl leading and waiting whenever the Ambassador falls more than 5 meters behind. The Jarl and their spouse leave open the doors they open on the way in while either mage keeping with the Jarl is still walking in behind them, and on the way out to the gate, so the mages aren't shut out - the doors close once everyone is through. As the envoy leaves, the Jarl gets up and walks the Ambassador out to the gate, where the two shake hands and the Ambassador says goodbye and goes on out (see [Shake Hands](JOBS.md#shake-hands) in JOBS.md), waiting whenever the Jarl falls more than 5 meters behind, up to 120 seconds in all. When another of the envoy has died, the Ambassador leaves at once without the Jarl, and with no Jarl in the city it goes about the visit alone. The other mage keeping with the Jarl does the same with the Jarl's spouse, meeting them at their spot by the gate, and goes about the visit alone when the Jarl has no spouse, or their spouse is the Merchant
- Two of the mages keep with the Merchant in their shop, and two - one of them at 2 stars - with the Jarl in their house, talking with them (see [Dvergr Envoys in a City](DIALOG.md#dvergr-envoys-in-a-city)). Those with the Merchant stand in a ring in the shop. Those with the Jarl sit facing the Jarl on the throne: the Ambassador, the 2-star mage, in the chair directly across from the throne, and the other mage in the nearest chair beside the Ambassador's facing the same way, while the Jarl's spouse sits in the chair directly across from that mage (see [Host the Dvergr Envoy](JOBS.md#host-the-dvergr-envoy) in JOBS.md). Every client works the seats out the same way from where the house's chairs stand, and a mage with no chair facing the right way takes the free one nearest where they'd sit. Their animations have no sitting, so their sitting is posed by bending their bones, their weapons slung on their backs and their hands on their thighs, and everyone sees it. They talk with the Jarl from their chairs, and get up when they leave or for a fight. Those with the Merchant start a talk with them now and then, standing at their spot between. With the Jarl, the Ambassador holds one talk after another through the whole visit, 5-10 seconds apart, the other mage and the Jarl's spouse joining in from their chairs - each visit following one of three scripts, never the one the city's last visit followed, so no line is said twice in a visit (see [In the Jarl's House](DIALOG.md#in-the-jarls-house) in DIALOG.md). Before the first talk, the Ambassador waits up to 60 seconds for the Jarl's spouse to take their seat, as long as they're up, in the city and not in a fight, with no raid on. A spouse who comes later joins in from the next talk on. A talk broken off by a fight isn't started again, and once the script is done they sit on quietly. The Merchant strikes a deal with the mages once a visit, the Dvergr buying the city's excess and the city buying the arrows, food, black marble and Yggdrasil wood they brought (see [Dvergr Envoys in a City](TRADER.md#dvergr-envoys-in-a-city) in TRADER.md), and shakes the mage's hand on it. The Merchant, the Jarl and the Jarl's spouse keep to their houses while they're there, taking up no other work and going on no quest, and the Jarl welcomes no traveler. The spouse sits in whatever their schedule says - getting out of bed or leaving their watch for it - and neither they nor the Jarl go on a quest from the morning the envoy is expected until it has left
- A Wandering Trader in the Merchant's shop goes out to the plaza while the mages are there, and back once they've gone
- The rogues stroll the city, inside the walls, and the Dvergr Vikings the city and its farms. Now and then they go into one of the shops - the Baker's, the Chef's, the Brewer's, the Smith's or the Weaver's, never the Merchant's - and talk with whoever's there, and they talk with the city's Vikings they pass, a rogue about trade when it's the Merchant
- The rogues and mages open the doors in their way and close them behind them, as the city's Vikings do, so they get into the Jarl's house and the shops whether or not anyone holds the doors for them
- Now and then each Dvergr Viking and rogue goes into one of the taverns and sits in a free chair there for 40-80 seconds - one no Viking has claimed and no player or Viking sits in - talking from it with any of the city's Vikings who come up to them. The rogues, whose animations have no sitting, are posed sitting the way the mages are in the Jarl's house
- They fight the monsters they come across, as the Dvergr do anywhere - the Ambassador and the other mage keeping with the Jarl too, getting up from their chairs for it
- From when a raid on the city begins until it's over, the rogues and mages are alert with their weapons drawn, wherever they are and with an enemy in sight or not. A rogue sitting in a tavern gets up for it, while a mage sitting with the Jarl keeps their staff slung until they get up. They still go after only the enemies they'd notice without the raid
- Through a raid they take places as the city's PC Vikings do, picking again every 20-40 seconds as the raid moves: the support mages hold the gate nearest the raid, and the rest go up on the walls on the raid's side, each at a spot no other has taken - or hold the gate with no way up found, picking again after 5 seconds while the game's navigation mesh there hasn't caught up with the walls, as the city's archers do. Against fliers they all cluster together in the plaza instead, each at its own spot on a ring 4 meters around the plaza's fire, facing out (see [Defend the City](JOBS.md#defend-the-city) in JOBS.md). The Ambassador takes no place of its own: it stays sitting while the Jarl does, and keeps within 2.5 meters of the Jarl once they're up, running to catch up when more than 8 meters behind - and the other mage keeping with the Jarl the same with the Jarl's spouse

### Harvest Festival

Only a [city](CITIES.md#prepare-for-harvest-festival) has it. The city prepares for a day, holds the festival once every Viking is home, and cleans up the day after.

| Chance a day | Cooldown | Starts |
| --- | --- | --- |
| 10% | 6 days | Between just after dawn (0.27) and noon (0.5) |

**Prepare for Harvest Festival**

- A new city waits 6 days for its first, counted from the first day its events are rolled
- It only starts when the city has the food for every Viking to skip a day's chores: 2 days of each food they eat, for all 63 of them. That's about 315 onion soup, 260 cooked lox meat, 104 servings of its feasts (or 260 cooked deer meat on the deer diet, see [Food](CITIES.md#food)), 50 bread and 80 cloudberries. Raw lox meat, dough and the like don't count, since nobody cooks that day
- It also takes the coins for its fireworks: 10 at most 60 coins each, or 5 when it's low on food (see [The People](LOGIC.md#the-people)), and the finale's 2 more and a 50-coin thunderstone
- Wood and resin aren't checked, since the city's fires and lights burn only about 6 wood and 13 resin a day
- It never starts while another celebration is on or waiting
- The show ends with a finale of 2 fireworks in the city's color and a thunderstone or a surtling core, which a fire sets off as a firework too - a surtling core from the city's own chests half the time when they hold one, and otherwise a thunderstone, picked as the city starts preparing
- The Merchant and an Adventurer - the Merchant's spouse when they're one - go to Hildir for the fireworks the Merchant's shop is short of, the finale's 2 in the city's color and half the rest, and for a thunderstone finale the shop has none for, on to Haldor's for one, staying half their time at each (see [Traders](QUESTS.md#traders) in QUESTS.md)
- While it prepares, quests only set out when they'll be home before nightfall - hunting, foraging and chopping trees with daylight enough for them - besides the trip for fireworks. A quest planned before then waits until the festival is over
- The Vikings of the taverns and barracks fetch a Celebratory Cap from the Weaver Shop and a Tankard from a tavern, in their free time and the tavern's gathering, spread out (see [Fetch Celebration Gear](JOBS.md#fetch-celebration-gear) in JOBS.md)
- 2 or more of the city's Vikings dying calls it off, and the Clean Up Celebration comes the next day

**Harvest Festival**

- It comes the day after the preparations began, once every Viking is home from every quest - by noon, or it waits for the next day, still preparing
- The Vikings with houses take a Celebratory Cap and a Tankard from their house's chests as they get up - the Jarl the Horn of Celebration in place of a Tankard
- All day, until they head for bed, everyone wears their cap in place of their helmet or the Jarl's crown, and their Tankard hanging at their belt in place of the weapon on their back. A PC Viking puts their helmet on in a fight and their circlet at night, as on any day, and takes up their weapons in a fight, hanging their Tankard back at their belt after
- Nobody does their chores that day - their work time is free time - but the Watch, who keep watch, and the Tavernkeepers, who keep the taverns, and the Farmers and the Brewer in the morning
- The Brewer makes one round of the beehives from 7:00, so none fills up, then has the rest of the day off, with no brewing. With no one working as Brewer, a Forager makes it (see [Brew](JOBS.md#brew) in JOBS.md)
- The Farmers still harvest and plant today's quarter of the onion and barley fields from 6:00, leaving the flax, and an Adventurer goes out to help each of them from 7:00 - the first by their order for the first Farmer, the next for the second, and so on, leaving out any setting out on a quest - taking up Farmer for the day, so the work goes faster. They take on nothing but the fields, and have the rest of the day off once the onions and barley are done, or at noon with work still left (see [Tend the Fields](JOBS.md#tend-the-fields) in JOBS.md)
- They gather in the taverns from 17:00, as on any evening. At 20:00 every Viking on patrol and one of each gate's two Vikings on watch leave their posts to join in, going back to them at 22:00
- At 21:00 everyone up then goes to the plaza - the Tavernkeepers and the city's guests too - standing about the plaza's fire until they head for bed at 22:00, and mingling before and after the Jarl's speech, moving to another spot every 10-20 seconds. The Watch of the day shift, due in bed at 21:30, stay up until then (see [Celebrate in the Plaza](JOBS.md#celebrate-in-the-plaza) in JOBS.md)
- From 21:05 to 21:25 the Jarl gives a speech from beside the fire, a line every 5 game minutes (see [Harvest Festival](DIALOG.md#harvest-festival) in DIALOG.md). Through it everyone stays put, facing the Jarl and holding up their Tankard - the Jarl their Horn of Celebration - and at its last line, the toast, they all drink to it, some calling out. After it they hang their Tankards back at their belts
- That morning the Jarl fetches the fireworks from the chests they're kept in, and the finale's thunderstone or surtling core. At 21:30 they walk up to the plaza's fire and set them off in it, one every 2 seconds, the way you throw one in, keeping 2 in the city's color back, then after 4 seconds more the finale, those 2 and the thunderstone or surtling core all at once - and put back any left the next day
- A Wandering Trader in the city that day, with the city low on food, gives it their food (see [In a City](#in-a-city-1)), saying it's for the festival and isn't much
- The city's Vikings, travelers and Wandering Traders talk about it while it prepares and on the day (see [Harvest Festival](DIALOG.md#harvest-festival) in DIALOG.md)
- Quests only set out when they'll be home before nightfall, as while preparing
- No Dvergr envoy comes that day, and no raid comes for a player in or near the city - within a raid's reach of its walls
- 2 or more of the city's Vikings dying calls it off, and the Clean Up Celebration comes the next day

**Clean Up Celebration**

- It comes the day after the festival, and lasts the day
- In their free time, spread out, the Vikings take back what they used - caps to the Weaver Shop, Tankards to the taverns, and those with houses both to their own house's chests

### Wedding

Only a [city](CITIES.md#prepare-for-wedding) has it. Two of its Vikings engaged - one who took up a dead Viking's place and the widow or widower (see [Deaths](CITIES.md#deaths)) - wed once they've been engaged 3 days. The city prepares for a day, holds the wedding once every Viking is home, and cleans up the day after. It isn't rolled: the city looks for a couple to wed every 30 seconds while no celebration is on.

**Prepare for Wedding**

- It starts for the couple engaged the longest, once they've been engaged 3 days and the city has the coins for the wedding's 5 fireworks, at most 60 coins each, and its finale's 2 more and a 50-coin thunderstone, as at the Harvest Festival - while no celebration is on or waiting, and not on a day one ended or was called off
- The wedding party is the Jarl and the couple
- The Merchant and an Adventurer go to Hildir for the fireworks, and on to Haldor's for a thunderstone finale, as for the Harvest Festival, and quests only set out when they'll be home before nightfall
- The Vikings of the taverns and barracks, but the wedding party, fetch a Celebratory Cap and a Tankard, as for the Harvest Festival
- 2 or more of the city's Vikings dying calls it off until the next day, when it starts again - and one of the couple dying calls it off for good

**Wedding**

- It comes the day after the preparations began, once every Viking is home from every quest - by noon, or it waits for the next day, still preparing
- The Vikings with houses, but the wedding party, take a Celebratory Cap and a Tankard from their house's chests as they get up, and everyone but the wedding party wears their Tankard at their belt all day, until they head for bed
- In the morning the Jarl gets up 30 minutes before the first of the couple and hands each of them a Midsummer Crown once they're up - from their wardrobe, or made when it holds too few - which they wear by day (see [Hand Over the Wedding Crowns](JOBS.md#hand-over-the-wedding-crowns) in JOBS.md)
- Everyone works a normal day. At 17:00 everyone up then goes to the plaza - the Tavernkeepers and the city's guests too - and puts on their Celebratory Cap. Every Viking on patrol and one of each gate's two Vikings on watch leave their posts to join in until 18:20 (see [Celebrate in the Plaza](JOBS.md#celebrate-in-the-plaza) in JOBS.md)
- The Jarl stands before the plaza's maypole, facing out, and the couple before the Jarl, facing each other. Everyone else stands about the plaza, keeping 4 meters from the couple, and from 17:30 keeps still, facing the couple
- The ceremony runs a line every 5 game minutes from 17:30 (see [Weddings](DIALOG.md#weddings) in DIALOG.md): the Jarl's speech in three lines, the couple's vows - everyone but the wedding party holding up their Tankard from then on - and the Jarl naming them wed, when the couple step in and kiss - leaning in, their hands on each other's arms and their faces together, with a heart rising above them - the crowd cheers and the couple are married
- At 18:00 the Jarl sets off the fireworks in the plaza's fire, ending with the finale, as at the Harvest Festival, fetching them that day the same way
- Everyone mingles until 18:20, when the Watch go back to their posts, the couple go straight to bed, and everyone else goes to the taverns early, gathering there until bed
- No Dvergr envoy comes that day, and no raid comes for a player in or near the city
- 2 or more of the city's Vikings dying, or one of the couple dying, calls it off until the next day
- The couple are married at the ceremony, or as the day ends when it didn't get that far, and the Clean Up Celebration comes the next day, when the Vikings take back their caps and Tankards as after the festival, and the couple give their crowns back to the Jarl, who puts them away in their wardrobe

## World Events

Events that belong to no village. The server rolls for them and keeps them, so they go on whether or not any village is near.

### Sailing

| Chance a day | Cooldown | Where | Comes |
| --- | --- | --- | --- |
| 15% | 1 day between ships | Near the sea, within 8,500 meters of the middle of the world, out of the Ashlands and the Deep North | As soon as a player is there |

A ship of Vikings sails past a player out at sea on its way to sail off the edge of the world.

**How it's rolled**

- The world rolls once a day, the first time the server looks that day, while no ship is waiting and the event is off its cooldown. A day always passes between ships, so a ship that comes on day 10 lets the world roll again on day 12
- A ship that comes up waits, across days if need be, until a player is out in the world with the sea within 100 meters of them, within 8,500 meters of the middle of the world - 2,000 meters short of where the water ends - and out of the Ashlands and the Deep North. It then comes to the first such player
- The cooldown counts from the day the ship comes, not the day it was rolled
- What's waiting is kept by the server, so it carries on after the world is saved and loaded again

**Its way**

- It passes the player out on the water 30-90 meters from them, in water at least 4 meters deep, as far in front of where they look and as near them as it can, and sails from there to the edge of the world
- Its way keeps to the sea, and a longship keeps out of the Ashlands' boiling water, going around it. A drakkar sails through it
- With no way from there to the edge - like from a lake the sea fills with no way out - no ship comes, and it waits to try again the next day
- It sets out 10 meters inside the edge of the ground loaded around the player, where the game runs the world, so it comes in from out of sight. Where it sets out is as near where the player looks as it can be while turning the ship least to head on past them, at least 40 meters from where it passes them, with water at least 4 meters deep all the way there. With nowhere like that, no ship comes, and it waits to try again the next day
- It comes in under sail, put on the water without the sound of building it - already riding the water where it floats, its sail up and turned to the wind, and at the speed that wind holds it at, as if it had been sailing all along. Caught on rocks or land, it makes for the next point of its way
- Its way is planned from the shape of the world, so it looks ahead every quarter of a second for what's on the water - sea ice, rocks, other ships and the shore - as far as it sails in 5 seconds, 15-45 meters, and never past where it's making for. With something in the way, it turns off it as little as gets it clear, 20, 40, 60, 80 or 110 degrees, trying the side it last turned to first. With something within 15 meters straight ahead, it takes in sail to Slow, and when it can't sail 8 meters any way it looks, it backs off for 3 seconds. It does all this whatever it's doing - sailing its way, coming to a player or stopping to let them off

**The ship**

- A longship for Vikings of the Mountains, the Plains or the Mistlands, and a drakkar for those of the Ashlands or the Deep North, with 5-10 PC Vikings of that biome on board - never NPC or Dvergr Vikings. Each is rolled up like any Viking of the biome, with its gear, but belongs to no village
- At night, up to 4 of them, never more than half, hold torches, and never the one at the helm. The rest have no light, putting away any dverger circlet
- Halfway through the time it's expected to be within the ground loaded around the player, one of them who isn't at the helm uses Moder's power for the wind, and one does again every 5 minutes after. Every PC Viking of the Mountains and later knows it (see [Forsaken Powers](LOGIC.md#forsaken-powers)). The ship uses no other power for the wind
- While a player who isn't on it is within 60 meters, one of them who isn't at the helm shouts to them now and then - about the sea serpents they hunt, the leviathans they look for and the edge of the world they sail to (see [DIALOG.md](DIALOG.md#sailing))
- Once it's past the player and about to sail out of the ground loaded around every player, with no player on board, it leaves the world with its crew - all but any swimming within 60 meters of a player, who go their own way. It goes the same way once it sails over the edge of the world, or once nobody of its crew has been on it for a while
- The ship and its crew are never saved with the world. Each is gone as soon as the ground it's on unloads for the player whose game sails it - the player it came to, or a player on board, who takes it over - like when that player goes through a portal, and once that player leaves the world. A ship that unloads before the player it came to has seen it comes again later. A player who takes its helm with none of its Vikings near makes it their own, saved like any ship

**On board**

- A player can climb aboard. While a player who isn't on board swims within 15 meters of the ship, it holds still for up to 40 seconds for each, and one of its Vikings calls them up the ladder. It doesn't hold for anyone near the edge of the world
- One of them welcomes each player who comes aboard, and every 25-40 seconds while it sails one of them talks to a player on board - about a boss that has fallen in the world, a village they passed through, one of the world's cities by name, the sea serpents and leviathans they hunt, or Valhalla. While a player is on board, the Vikings don't shout to those outside
- A player who falls off is come about for, as on any Vikings' boat
- With players on board, the ship looks along the rest of its way for the last point within 1,000 meters of land every one of them is safe in - land of a biome no harder than that of the best piece of armor each wears, counting the Vikings' own armor of each biome along with the wolf armor and cape and drake helmet of the Mountains and the mage armor of the Mistlands and the Ashlands, and the Meadows for a player wearing none. It looks again whenever what they're safe in changes, until it has let them off once
- As the ship comes within 100 meters of that point, one of its Vikings tells them it's the last land before the edge, and it turns for the shore and stops off it, where the water is at least 3 meters deep and at least 1.5 meters deep for 12 meters all around, so its hull is clear of the shallows. It sails under full sail until 120 meters off, then takes in sail and brakes to a stop there as a rescue ship stops beside a player (see Rescue Ships below). One of them tells them to get off, and wishes each luck as they do. It waits 2 minutes, or 15 seconds once nobody is left on board, then sails on to the edge of the world from there
- With no such land on its way, one of them tells the players on board once to swim back while they can
- Within 400 meters of where the game takes ships and swimmers over the edge of the world, the Vikings but the one at the helm stand at their seats and cheer, headbang and toast, and 40 meters short of it two or three of them call out to see everyone in Valhalla. A player still on board goes over the edge with the ship and dies as the game has them die sailing over it in a ship of their own

**Seen or not**

- The ship counts as seen once it's on the screen of the player it came to, within 300 meters, with its hull or the top of its mast not hidden behind the ground
- A ship that leaves without being seen gives the day back, as if it never came, and another comes later - from an hour after it left to the end of the next day

#### Leviathan Ships

A player who stands on a leviathan gets a ship to sail past them, without the world's roll.

- 10-40 seconds after a player first stands on a leviathan - once for each leviathan in a session - their game asks the server for a ship. The ship comes only while the event is off its cooldown, so none came the day before, out of the Ashlands and the Deep North and within 8,500 meters of the middle of the world, as a ship waiting would, and not while another ship is being sent
- It comes like a passing ship, setting out from the edge of the ground loaded around the player and passing them out on the water, from wherever they are by then. It counts as the day's ship - a ship waiting is called off, and the cooldown starts. With no water deep enough near them or no way to the edge, none comes and any ship waiting stays waiting
- While a player who isn't on board is within 60 meters, it slows to half sail as it goes by, its Vikings but the one at the helm stand at their seats and wave, and they shout about the leviathan in place of the passing lines (see [DIALOG.md](DIALOG.md#sailing))
- After that it's like any passing ship, but for coming again when nobody saw it

#### Rescue Ships

A player stranded at sea - swimming with no shore or boat they could reach on the stamina they have left - gets a ship of Vikings to rescue them.

- Every second, a swimming player's game works out how far they can swim on the stamina they have, as the game uses it - by their swim skill, what they wear, their status effects and the world's stamina rate, at their swimming speed, since stamina doesn't come back while swimming. With the nearest ship, or ground by the world's shape shallow enough to stand up in, farther than 80% of that, they're stranded
- Stranded for 5 seconds, a ship is sent to them like a passing ship - setting out from the edge of the ground loaded around them, with water deep enough near them and a way from there to the edge of the world, and with neither, none comes. Its Vikings are from the Ashlands or the Deep North with that biome's drakkar in their waters, and otherwise from any biome from the Mountains on. A rescue isn't kept out of the Ashlands, the Deep North or the 2,000 meters short of the edge, and isn't held back by the cooldown
- A rescue counts as the day's ship - a ship waiting is called off, and the cooldown starts. A player gets one rescue a swim, and another only once they've been out of the water
- A Sailing ship already within 300 meters of them, run by their game, with nobody on board and not stopping to let players off or near the edge, turns back to rescue them in place of another being sent
- One of its Vikings calls out as its ladder comes within 60 meters, and it brings its ladder nearest the player up beside them - at half sail, Slow within 60 meters, and with its sail down within 25 meters, gliding in and braking evenly to a stop with the ladder about 2 meters from them, setting a little sail again only if it would stop short. One of them asks whether they want rescuing, and again every 30 seconds while it holds still beside them. When they drift more than 12 meters from the ladder, it comes for them again
- A passing ship holding still for a swimmer near it brakes to a stop the same way
- Once they climb aboard, one of them asks after them, and it sails to the nearest land they're safe in by their best piece of armor (see On board above), stops off it and lets them off as a passing ship lets players off at the last land - waiting 2 minutes, or 15 seconds once nobody is left on board - before sailing on to the edge of the world
- When they don't climb aboard within 2 minutes of it first stopping beside them, one of them wishes them luck and it sails on to the edge of the world. It does too when they get out of the water some other way, die or go out of reach

#### Wrecks

A Sailing ship broken at sea is built again by its own crew.

- As it breaks, its Viking at the helm - or the first of the rest of its crew loaded, when that one isn't - swims for the nearest shore like any Viking wrecked at sea, and the rest tread water where it went down, calling out now and then, without tiring. With none of its crew loaded, it's gone with them, and broken going over the edge of the world, it takes them with it
- Ashore, that Viking finds where a ship goes in the water toward where it went down, says so, walks to the water's edge and builds it again with one swing of the hammer, as a Viking on the road builds a boat. With no water deep enough there, it goes its own way like any Viking wrecked at sea
- The ship built again is the same ship - its Vikings, what it came for, whether it was seen, its torches, Moder's power and whether it let players off already - with the Viking who built it at their seat. It sails back to where it went down, comes about for each of its crew there and anyone who was on board, as for anyone overboard, then goes on its way to the edge of the world
- A player who was on board and is in the water near its crew treading water gets no rescue ship, as their own comes back for them
- Its crew tread water for 10 minutes at most - after that, or when it never comes, they swim for the shore and go their own way like any Viking wrecked at sea

### Flight of the Valkyries

| Chance a day | Cooldown | Where | Comes |
| --- | --- | --- | --- |
| 10% | 5 days | Over a player out in the world, in the daytime and out of the rain | At a time picked between about 7 in the morning (0.3) and 5 in the afternoon (0.7) |

3-5 riders of the Mistlands, each riding a valkyrie, fly over a player in a V - PC Vikings, with at least 1 and at most a quarter of them the game's Dvergr. It's [Flight of the Valkyrie](../FlightOfTheValkyrie/README.md)'s valkyries they ride, so it only happens with that installed and on, on the server and on the player's game.

**How it's rolled**

- The world rolls once a day, the first time the server looks that day, while the event is off its cooldown. It comes up at a time picked at random in its window - or from then to the end of the window when the world rolls partway through it, and not at all when the window has closed
- Once its time comes, the server asks a player out in the world - not in a dungeon - to have it fly over them. When it's raining where they are, it's dark or they're indoors, it asks again 30 seconds later, taking each player out in the world in turn
- One that hasn't flown over anybody by the end of its window is missed, and the world rolls again the next day. The cooldown counts from the day it flies, so a flight that comes on day 10 lets the world roll again on day 15
- What's waiting is kept by the server, so it carries on after the world is saved and loaded again

**Its line**

- They fly a straight line across the ground loaded around the player, passing 5-30 meters to one side of them. The line is picked out of 12 ways around them - the one that keeps the flight lowest over them, coming toward them from ahead of where they look where it can
- They come in from 12 meters inside the edge of the ground loaded around the player, at least 60 meters before they reach them, so they come in from out of sight
- They keep 25 meters above the highest ground or water within 20 meters to each side of their line, and 6 meters above the top of the highest thing standing there - one of the Plains' huge standing stones, a tree or a building - where the ground is loaded, climbing ahead of anything high and coming down after it no more steeply than 35 cm a meter, so they rise before a hill or a standing stone rather than into it. Each valkyrie still rises over anything ahead and climbs over anything in her way, as she does whenever she's flown by code or however she's flown (see Flight of the Valkyrie's [README](../FlightOfTheValkyrie/README.md#flying))
- They fly at a valkyrie's fast flying speed, as fast as a player flies one holding run. Each of theirs can fly 25% faster than that, to catch up to her place in the V when she falls behind it

**The flight**

- The Vikings are PC Vikings rolled up like any of the Mistlands, with its gear, but they belong to no village, and each sits in the saddle of a tamed valkyrie the whole way
- At least 1 of the riders, and at most a quarter of them, is one of the game's Dvergr of the Mistlands rather than a Viking - a rogue or a mage at even odds, each kind of mage as likely, as a [Dvergr traveler](#dvergr-travelers) is. Each number between is as likely, so with 3-5 riders it's always 1. A Dvergr never leads, and rides in any other place in the V, each as likely. They sit the saddle as a Dvergr traveler does, straddling it with their legs bent around it, their weapon slung on their back, and do nothing else the whole way
- They fly in a V: the lead at its point, and the rest taking turns to her left and right, each 7 meters farther out to the side and 6 meters farther back than the last on that side. Each keeps to her place as the V moves along the line, flying faster to catch up to it when she's behind
- The lead valkyrie cries out every 6-11 seconds, the Fallen Valkyrie's call at its full loudness, and the rest fly in silence, making not even their own idle calls
- They pay no mind to anything below. Nothing takes them for an enemy and nothing can hurt them or their riders, and you can't get on one of their valkyries
- The Vikings of a village they fly over shout at them as at any valkyrie flying over (see [With Flight of the Valkyrie](LOGIC.md#with-flight-of-the-valkyrie) in LOGIC.md)
- Each valkyrie is taken away with her rider once she's about to fly out of the ground loaded around every player, 10 meters before she would. A player who follows them keeps them flying, on along the line 600 meters past where it would have left the ground loaded around the player they came to, and past that, each is taken away once no player is within 80 meters of her
- The valkyries and their riders are never saved with the world. Each is gone as soon as the ground she's in unloads for the player whose game flies her, like when that player goes through a portal, and once that player leaves the world

### Valkyries Drake Raid Assist

| Chance | Cooldown | Where | Comes |
| --- | --- | --- | --- |
| 33% a drake raid, never one on a city | None | The drake raid | As the raid starts |

2 PC Vikings of the Mistlands, each riding a valkyrie, fly in to help fight a drake raid - the game's raid that sends drakes. It's [Flight of the Valkyrie](../FlightOfTheValkyrie/README.md)'s valkyries they ride, so it only happens with that installed and on, on the server and on the player's game.

**How it's rolled**

- Each drake raid rolls once, as the server first sees it on. The raid it rolled for is kept by the server, so a raid that carries on after the world is saved and loaded again isn't rolled for again
- A raid whose area reaches over a city's ground never brings them, since the city's own Vikings defend it
- When it comes up, the server asks the game of a player in the raid to send them, asking again 30 seconds later when it can't, taking each player in the raid in turn. A raid with no player in it waits for one

**Coming in**

- They start side by side, 16 meters apart, 12 meters inside the edge of the ground loaded around that player, coming in to the raid's middle from ahead of where the player looks where the ground loaded reaches at least 40 meters out that way, and otherwise from the way it reaches farthest
- They fly at 80% of a valkyrie's fast flying speed, slowing as they come to where they're going. As they reach the raid, each Viking shouts that they've come to join the battle (see [DIALOG.md](DIALOG.md#valkyries-drake-raid-assist)), and the first valkyrie cries out, the Fallen Valkyrie's call at its full loudness. Otherwise they fly in silence, making not even their own idle calls

**The fight**

- With nothing to fight, each hovers 18 meters over the ground, or anything built on it, 8 meters to her side of the raid's middle - never landing
- While there's an enemy within 10 meters past the raid's reach, each goes after the nearest to her, hovering 16 meters across from it on her side of it and 4 meters to her side of the other, at least 18 meters over the ground and 8 meters over the enemy, but never more than 10 meters past the raid's reach
- Each Viking shoots their bow at the nearest enemy within 40 meters - standing up in the saddle, turned to face it, as a Viking on a boat stands up at its seat to shoot, and aiming ahead of it and over it for the arrow's drop. They sit back down 3 seconds after the last enemy is gone. Their quiver is filled again whenever it's down to 10 arrows, so they never run out
- Nothing takes them for an enemy, so nothing goes after them or hits them, and nothing can hurt them or their riders. You can't get on one of their valkyries

**Leaving**

- Once the raid has been over for 6 seconds, each Viking wishes the player luck and they fly off out from the raid's middle, climbing until they're 36 meters over the ground. Each valkyrie is taken away with her rider once she's about to fly out of the ground loaded around every player, 10 meters before she would, or 90 seconds after setting off with no player within 80 meters of her
- Like a flight's, the valkyries and their riders are never saved with the world, and each is gone as soon as the ground she's in unloads for the player whose game flies her, like when that player goes through a portal, and once that player leaves the world
