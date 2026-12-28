# Flight of the Valkyrie

A valkyrie is the one who brings you to the world, and once you've befriended her she'll carry you on her back. Fly her over the treetops, have her catch you when you jump off, and watch her fight from the air - clawing, swooping, loosing feathers and snatching enemies up to drop them.

- [Bugs](#bugs)
- [Controls](#controls)
- [Finding Valkyries](#finding-valkyries)
- [Talking](#talking)
- [Feeding](#feeding)
- [Riding](#riding)
- [Flying](#flying) and [fast travel](#fast-travel)
- [On the Ground](#on-the-ground)
- [Fighting](#fighting), with what she does [in the air](#in-the-air), [hit and run](#hit-and-run), [her banish](#banish) and [her grab](#the-grab)
- [What She Says](#what-she-says) and [her names](#names)
- [With Viking Villages](#with-viking-villages) and [with Zombie Apocalypse](#with-zombie-apocalypse)
- [Console Commands](#console-commands), [Configuration](#configuration), [Installation](#installation) and [Multiplayer](#multiplayer)
- [For Modders](#for-modders)

## Bugs

If you have a GitHub account, please write up issues on [GitHub](https://github.com/kriona/valheim/issues?q=is%3Aissue+state%3Aopen+label%3A%22Mod%3A+FlightOfTheValkyrie%22).

## Controls

Every control but I, V and fast travel is one of the game's own, so it follows however you've bound it - the keys here are the game's defaults.

Getting on and off:

| Control | Default | What it does |
|---|---|---|
| Use, looking at her | E | Talks to her - the first time, she tells you her name. While she's angry with you, you can't |
| Use, looking at her back | E | Gets on her, once she's befriended and while she isn't angry with you |
| I, looking at her | I | Opens her inventory - her pack - beside yours, looking at her from in front or at her back from behind, once she's befriended and while she isn't angry with you. Both show it as "Inventory". I again closes it (see [Feeding](#feeding)) |
| V, looking at the valkyrie from the end of the game | V | Journeys to Valhalla, ending the game |
| Use, looking at nothing else | E | Gets you off her. Off her in the air more than 10 meters up, she catches you and carries you down (see [Riding](#riding)) |

Riding her:

| Control | Default | On the ground | In the air |
|---|---|---|---|
| Forward | W | Walks her the way you look, only while it's held | Flies her the way you look, and she keeps going once you let go |
| Backward | S | Stops her | Stops her, hovering |
| Left and right | A and D, or the arrow keys | Turns her to go that way - a quarter turn on its own, an eighth with forward | The same, flying |
| Run | Left Shift | Runs her | Flies her fast |
| Jump | Space | Takes off | Climbs |
| Crouch | Left Ctrl | - | Comes down, and lands her within 2 meters of the ground |
| Block, held | Right mouse | Turns her on the spot to face where you look | Climbs or comes down the way you look, at full speed from about 30 degrees up or down - jump and crouch win over it |
| Attack | Left mouse | Strikes with her claws | Swoops, raking with her claws as she flies past |
| Secondary attack | Middle mouse | Spins - but not while she's friendly where it would hit buildings | The same |
| Fast travel, on the map | Left Ctrl + middle mouse | - | Flies you to the spot you click (see [Fast Travel](#fast-travel)) |

Let go of everything in the air and she hovers. Jump and attacking never get you off her, as they would any other mount.

## Finding Valkyries

- `fv_spawnvalkyrie [color] [amount]` spawns a valkyrie in the color named, and `spawn VikingValkyrie` one in a random color (see [Console Commands](#console-commands))
- The `tame` command befriends her
- The valkyrie at the end of the game is already befriended, so you can talk to her and fly her. If she dies, another takes her place
- Once she's landed, a marker on the map shows where the valkyrie from the end of the game is at all times, except while you ride her
- With Viking Villages, a traveling Viking from the Mistlands sometimes flies in on one (see [With Viking Villages](#with-viking-villages))
- Each valkyrie is one of eight colors, picked at random as she's first spawned, each as likely: red, white, yellow, sky blue, pink, black, purple or orange, with every red of her body - the markings on her feathers and the rest - painted over in it
- The game's own valkyries come in the same random colors: the one who brings you to the world, and the one at the end of the game, who keeps hers. The Fallen Valkyrie stays as she is
- Once the main menu has shown for 6 seconds, a valkyrie flies across it from right to left, and 15 seconds after she's gone, she flies back the other way. She's in a random color each time you come to the main menu

## Talking

She's somewhere between a mount and a monster - a whole creature with her own mind. Taming her befriends her - she's willing to carry you then, and is friendlier.

- Every valkyrie has a name of her own from the moment she's spawned - one of the valkyries' names (see [Names](#names)) - but keeps it to herself. Until she tells you, she's plain Valkyrie to you
- The use key talks to her, tamed or not, unless she's angry with you - then there's no prompt to, and she won't be talked to. You can't pet her or rename her, and her name shows no taming, wild or tamed, over her or on the mount panel while you ride her - only "Hungry" after it while she is
- The first time you talk to her, she tells you her name, and you know her by it from then on - each player learns it for themselves. She never speaks first
- Befriending her counts as her telling you her name: in place of the game's "Valkyrie has been tamed", the player nearest her, within 30 meters, is told "{name} has been befriended" and knows her by it from then on
- She says little (see [What She Says](#what-she-says)). Wild, she's terse and neutral, and tamed, terse but friendly
- Hungry and befriended, she answers you about it in place of anything else, once she's told you her name. Wild, she keeps her hunger to herself
- Befriended, she answers some of your emotes, once every 10 seconds at most for each:
  - **Wave**, aimed at her - she's the one you face, within 8 meters: she says a word back. Standing, she waves back too with the wing on your side, 0.4 seconds after you wave. She puts it out as she does gliding, with the other folded, and beats it up and down twice, 1.2 times a second, before folding it again. She doesn't stretch her wings while she waves
  - **Come here**, aimed at her: she flies over and lands beside you, unless someone is riding her or she's already flying somewhere. She gives up after 20 seconds
  - **Point** at an enemy within 40 meters: every befriended valkyrie within 30 meters of you goes after it, the way she answers a call for help, when she's free to and has nothing to fight already

## Feeding

- She never picks food up off the ground the way other tame creatures do. She eats from her inventory - 5 columns and 2 rows of her own, which you open with I while looking at her once she's befriended (see [Controls](#controls)), and move things in and out of as you would a chest's
- Hungry, she eats one thing from her inventory, the first she'd eat in it, and is fed for 10 minutes, with the game's soothed effect. She eats whatever a player eats for health, and the raw version of any cooked food, like raw meat - whatever a cooking station turns into food
- She's spawned fed, with 5 raw Lox meat and 5 raw Seeker meat in her inventory
- "Hungry" shows after her name while she is - over her, and on the mount panel while you ride her
- When she dies, everything in her inventory drops where she fell
- Being fed never befriends her, the way keeping other creatures fed tames them - wild, she shows none of the game's taming either
- She never breeds
- With debug mode on, I opens any living valkyrie's inventory, wild or angry with you, with "(Debug)" after the key's line when it wouldn't open without it

## Riding

- She needs no saddle to be ridden - once she's befriended, you ride her on her bare back. Look at her back for the prompt to ride her. Until she's befriended, or while she's angry with you, you can't get on - but with debug mode on, you can ride any befriended valkyrie, angry with you or not, with "(Debug)" after the prompt to ride her when you couldn't without it
- When riding her, hold jump to take off and climb, and crouch to descend - she lands once she's within 2 meters of the ground. Steer and run as on any mount, flying slow or fast. Hover by letting go of everything
- On the ground she walks only while you hold forward (or left, right or run), and stops as soon as you let go. In the air she keeps going the way she was, as any mount does
- Left and right - the arrow keys, or your side keys and stick - turn her to go that way, on the ground or in the air: a quarter turn from where you look on their own, an eighth with forward
- Flying, hold block (right mouse) and she climbs or comes down the way you look - looking up or down more than a little, at full speed once you look about 30 degrees up or down. Jump and crouch win over it, and looking down far enough lands her
- Riding her, attack has her strike with her claws and secondary attack has her spin, on the ground or in the air - she turns to face where you look first. Each waits as long between uses as her own fighting does: 3 seconds for her claws and 10 for her spin
- In the air, her claws are a swoop instead, which rakes at once without rearing back first, so it lands on what you aimed at before she's flown past. It deals her claws' damage, reaches 4 meters and waits as long as her claws between uses
- Jump and attacking don't get you off her, but your other ways off a mount still do, mid-air too
- While she's friendly with you, you pass through her body rather than bump into it, so neither getting off her beside a cliff nor her moving about can shove you off a ledge - her attacks still hit you if she's turned on you, and yours hit her. Once she's angry with you, she's solid to you again
- While you ride her, the mount panel shows her own icon - a portrait of her head and shoulders, taken from her model the first time you ride one - and never another creature's. Should it fail to be taken, the panel shows no icon at all
- Get off her in the air more than 10 meters above the ground and she catches you in her talons, the way the valkyrie carries you in at the start of the game, shouting "Got you.", "I have you.", "Hold still." or "Careful." - up for 8 seconds, seen from 40 meters, with nothing she says covering it - flies you straight down with her wings spread wide, gently beating, at 20 meters a second while she's more than 50 meters above the ground or the water, slowing evenly to 7 meters a second - as fast as you run - by 30 meters and keeping to that the rest of the way, and lets go once your feet are within 1.5 meters of the ground or the water, so you land unhurt - the fall from where she caught you doesn't count. She doesn't when you wear a feather cape or anything else takes away all your fall damage, or over water deep enough to swim in, which breaks your fall anyway, unless there's land within 300 meters - then, more than 10 meters above the water, she catches you and carries you to the nearest shore at 15 meters a second, coming down the same way but no lower than 10 meters above the water, climbing over anything in her way, and once she's over land or at the shore, brings you straight down there. She lets go at most 10 seconds after she'd have flown you down from where she caught you, wherever she is - so however high you get off her, she brings you all the way down. Carrying you down comes before everything else - she picks no fights and makes no attacks until she's let go of you, though one she'd already started when she caught you finishes

## Flying

- She takes off tipping forward from standing into flight with her wings beating, and her landing is the flare and touchdown of the valkyrie's landing at the end of the game
- She beats her wings as she climbs, hovers and flies slowly, and glides as she comes down or flies fast, leaning into climbs, dives and turns. Each valkyrie keeps a wingbeat of her own, so valkyries flying together don't beat their wings in step
- With no rider, she flies only to fight (see [In the Air](#in-the-air)), and otherwise comes straight down and lands - but in a Viking Villages village, onto a roof (see [With Viking Villages](#with-viking-villages))
- However she's flown - by you or her AI - she climbs over what's in her way. She looks ahead for anything solid her body would fly into, farther the faster she's flying (3 to 12 meters), and rises over it at full climbing speed, keeping a little of her way forward, or none once it's within 1.5 meters. She doesn't while she's coming down, so you can still bring her down onto a slope
- Flying somewhere on her own - when you wave her over, or carrying a Viking Villages traveler or flying in its flights - she also looks 48 meters ahead for the tops of what's under her way, like one of the Plains' huge standing stones, and rises over them in time rather than flying up to them first: just steeply enough for her feet to be 3 meters over each one 4 meters before she reaches it, and never coming down so steeply that she couldn't
- However she's flown, she keeps out of water and tar: she comes down no nearer than 1.5 meters above the surface, waves and all, and nearer than that she's pushed back up, at full climbing speed once her feet touch it. She can't land on deep water. Should she end up in it while flying, she flies straight up out of it rather than swimming

### Fast Travel

Flying on her, Ctrl + middle-click on the map takes you both anywhere in the world. It isn't a cheat, and needs no `devcommands`.

- She flies off toward it, and after a moment of black flies in at the other end, leaving you in the air 30 meters above it
- It takes at least 8 seconds, as long as a portal, however near you're going
- Nothing can hurt either of you on the way
- What you carry comes along, even what a portal won't take

## On the Ground

- She stands like the valkyrie at the end of the game, her feet on the ground, and waddles slowly, even running
- With nothing to do, she mostly stands where she is, taking a step or two every half minute or so
- Standing about, she stretches her wings wide every 20 to 45 seconds, spreading them out to her sides as she does gliding, beating them slowly and gently a moment and folding them again
- She calls out now and then while she's idle - half the time every 20 seconds, half as often as the Fallen Valkyrie, and never at night, so she doesn't screech over a sleeping village
- She never slides down a slope she stands on, ridden or not - standing still, she holds her footing on slopes up to about 72 degrees
- She keeps out of fires' flames. Her paths bend around a lit fire on her own story to keep a meter clear of its flames - not one on a floor 2 meters or more above or below her - and when she gets within half a meter of flames anyway, she runs straight out until she's a meter clear. When something blocks the way out, she stops once she's past that half meter, or turns along the flames' edge to open ground when she isn't - looking far enough along it to get past them, and never past a wall in the way - and gives up on the flames for a few seconds when there's no way along it. Flying or ridden, she's left be

## Fighting

- She's on the Dvergr's side: friendly to you until you hurt her, and then she turns on you and stays angry, the way the Dvergr do. Hurting a Dvergr within 20 meters of her turns her on you too, and so does taking from the Dvergr's things near her. She fights the monsters the Dvergr fight
- She only takes up enemies near her: she sees 15 meters, hears an enemy only within 10 meters, and is alerted by an enemy she sees within 15 meters. One that hurts her she still turns on
- She answers a call for help - when a player is hurt by a monster, and with Viking Villages whenever its Vikings call for help - going after the attacker from as far as 40 meters off, when she has no rider, isn't carrying anyone and has nothing else to fight. Wildlife nobody's fighting she leaves alone
- She fights with her claws and spin, going straight for an enemy she spots without rearing up and screeching at it first:
  - Her claws deal 100 slash, 50 pierce, 50 chop and 20 spirit damage, and reach 3.5 meters from where she stands, as far as her talons get with her feet planted
  - Her spin deals 70 blunt, 130 pierce, 100 chop, 100 pickaxe and 40 spirit damage in a whirl of white. It hits everything within 8 meters of her feet in every direction - around her, above her and below her, in the air too - and her AI spins at an enemy within 8.33 meters, on the ground or in the air
  - Her claws, swoop and spin cut trees and mine rock as well as a bronze axe and pickaxe do - birches and the Swamp's ancient trees too - though not the Mistlands' Yggdrasil shoots, and never a standing oak
  - Her spin's chop and pickaxe damage tear down buildings, so while she's friendly - befriended, or not angry with you - she never spins where it would reach a building, yours or anyone's, using her other attacks instead - so flying more than 9 meters above every building, she spins freely over them. Riding her, your secondary attack doesn't spin her there either: she says "Not here.", "Too close." or "Not near the halls." Angry, she spins wherever she likes
- Striking with her claws on the ground, she keeps her feet planted and rears back only a little
- She goes after the enemies that can strike her in the air first - the nearest she can see, within her 15 meters, with an attack that throws or shoots, like an archer or a fuling shaman, or a player holding a bow, crossbow, staff or spear - and only then the nearest of the rest. Greydwarves' thrown stones hurt her too little to count
- She's immune to spirit damage and never staggers, resists lightning, and takes fire and poison like any other damage. Chopping and mining don't hurt her
- Blows and shots only land on her up to the top of her head, however she stands or flies - what strikes at the air over her head misses her
- She dies with a cry and falls limp from where she was. Her body lies 5 seconds, then vanishes in a burst of smoke, dropping 2-4 Celestial Feathers

### In the Air

With no rider, she takes off to fight from the air:

- A target that flies - a Deathsquito, bat, drake or Fallen Valkyrie
- A target she can't walk to - up a cliff, on a roof or across water - checked every 2 seconds
- A target more than a few steps past where her claws reach on the ground - 7 meters from its edge - which she flies to rather than waddling
- A creature that can't strike at range, which she fights hit and run (see [Hit and Run](#hit-and-run))
- Now and then in any fight on the ground - every 10 seconds there's a 15% chance she takes to the air for 10 to 15 seconds
- Any target at one of Viking Villages' cities (see [With Viking Villages](#with-viking-villages))

She stays up at least 4 seconds once she takes off, flying at least 3 meters above the ground, and lands once she can fight her target on the ground again, or 3 seconds after her fight's over. Her rider always decides for her instead.

In the air she has attacks of her own as well as her spin:

- Her claws, raked as she hovers, reaching 6 meters from below her, dealing her claws' damage
- Her swoop, dealing her claws' damage, every 6 seconds
- A spinning volley of feathers from 5 to 20 meters, every 10 seconds - 8 feathers loosed from her chest in a tight burst aimed at her target, up or down, 80 pierce damage each. Each flies straight at 45 meters a second, neither slowing nor falling, led at where her target will be when it gets there, strays at most 1.5 degrees, and hits what it passes within 0.3 meters of. One that misses stays stuck where it lands for 10 seconds, while one that hits a creature, or anything else that moves, is gone in a tenth of a second
- A screech that knocks back hard, 20 slash and 20 pierce damage within 5 meters, every 9 seconds

She strikes with her claws, swoop and screech however close she gets - even against something as big as Moder - and keeps her feather volley for a distance. Between strikes she hovers by her target, facing it.

### Hit and Run

A creature that can't strike at range - one with no attack that throws or shoots, like a wolf, boar, troll or draugr with an axe, or a greydwarf, whose thrown stones hurt her too little to count - can only hurt her when she's within its reach. With no rider, she fights one from above it:

- She hovers out of its reach - above its head by as far as its longest attack reaches, and 2 meters more - and 6 meters off to one side, facing it, loosing her feather volley whenever it's ready
- Whenever her swoop is ready, she dives at it, swoops once it's within 4 meters, and climbs straight back out of reach. A dive that doesn't get there in 4 seconds is given up
- She never fights a player this way, since a player can carry a bow, nor anything else that throws or shoots - an archer, a fuling shaman - which she fights the way she does any other target

### Banish

With no rider, she banishes the undead around her whenever two or more undead enemies are within 10 meters of her, on the ground or in the air - the undead being creatures of the Undead faction, like draugr, skeletons, ghosts and Zombie Apocalypse's zombies, or any weak to spirit damage:

- She casts a spirit nova with her spin, her spin's white whirl twice as bright, and a white ring bursting out 10 meters around her
- The nova is the spirit nova Zombie Apocalypse gives the Dvergr's mages - 112 spirit damage to everything hostile it reaches, as often as they cast it, every 7 seconds - but reaching twice as far
- She has it whether or not Zombie Apocalypse is installed

### The Grab

With no rider, she snatches an enemy in her talons, carries it up and drops it:

- She grabs at most once every 15 seconds, from the ground or the air, when her target is within 4 meters of her and stands over solid ground - never over water or lava - so it always lands on something hard
- The grab is a quick strike dealing 10 slash and 10 spirit damage. If it lands, she takes hold of her target and flies straight up with it for 2 seconds - about 20 meters - then lets go
- Once she lets go, she hovers and watches it fall, striking at nothing, until it lands or dies - at most 3 seconds - so the fall does its work before she fights on
- A player who's rolling as the grab lands isn't taken hold of, but still takes its damage if it hits
- A creature that falls hurts as much as a player falling as far would - nothing up to 4 meters, rising evenly to 100 at 20 meters - and the fall counts as her attack. A player takes the game's own fall damage
- Once dropped, a creature or player can't be grabbed again by any valkyrie for 60 seconds

She grabs players only when she's angry with them, and never one wearing a Feather Cape. Of the creatures, she grabs only those as tall as a Fenring or shorter and not much wider than a Greydwarf Brute, that don't fly, and none that are bosses, oozes, serpents, ghosts, shadows or roots and tendrils fixed in the ground:

- Asksvin Hatchling
- Baby Seal
- Boar and Piggy
- Captive Fuling
- Charred Marksman, Charred Twitcher, Charred Warlock and Charred Warrior
- Chicken and Hen
- Cultist
- Deer
- Draugr and Draugr Elite
- Fallen Warrior
- Fenring
- Fuling and Fuling Shaman
- Greydwarf, Greydwarf Brute and Greydwarf Shaman
- Greyling
- Hare
- Leech
- Neck
- Rancid Remains
- Seeker and Seeker Brood
- Skeleton
- Surtling
- Tick
- Ulv
- Wolf and Wolf Cub

## What She Says

She says little, and never speaks first - only when you talk to her, catch you, won't do as you ask or, befriended, answer your wave, wave her over or point out an enemy. There's no talking to one angry with you. She says it over her head in a speech bubble sized to the line, just above her health bar, with her name over the line when her health bar isn't showing - and when she's off screen, the bubble is pinned to the edge of the screen with her name, behind a gold arrow pointing her way. {name} is her name, which she keeps to herself until she tells you it - each player learns it for themselves.

| When | Seen within | Lines |
|---|---|---|
| You talk to her for the first time, wild - she tells you her name, and you know her by it from then on | 20 m, 6 s | "{name}."<br>"I am {name}."<br>"{name}. Remember it." |
| You talk to her for the first time, befriended | 20 m, 6 s | "I am {name}. Well met."<br>"{name}. Good to know you."<br>"Call me {name}." |
| You talk to her again, wild | 20 m, 6 s | "Yes?"<br>"Speak."<br>"What is it?"<br>"Hm."<br>"I am listening." |
| You talk to her again, befriended | 20 m, 6 s | "Yes, friend?"<br>"I'm here."<br>"Ready when you are."<br>"Good to see you."<br>"Shall we fly?" |
| You talk to her again, a Viking Villages traveler's valkyrie, still with her traveler, whom you can't ride - in place of the lines above | 20 m, 6 s | "Yes, friend?"<br>"I'm here."<br>"Good to see you."<br>"Fair skies, friend."<br>"Well met again." |
| You talk to her again, befriended and hungry - in place of the lines above | 20 m, 6 s | "I'm hungry, friend."<br>"Food, soon?" |
| She's befriended - shown to the player nearest her, within 30 m, in the middle of the screen in place of the game's "has been tamed", rather than said by her - and that player knows her name from then on | Middle of the screen | "{name} has been befriended" |
| She catches you as you get off her in the air over a dangerous fall - a call that has to be seen, which nothing she says covers while it shows | 40 m, 8 s | "Got you."<br>"I have you."<br>"Hold still."<br>"Careful." |
| You have her spin where it would hit buildings, riding her, and she won't | 20 m, 3 s | "Not here."<br>"Too close."<br>"Not near the halls." |
| You wave to her, befriended - waving back with the wing on your side while she stands | 20 m, 6 s | "Friend."<br>"I see you."<br>"Hail, friend." |
| You wave her over, befriended, and she flies to you | 20 m, 6 s | "Coming."<br>"On my way."<br>"I'm coming, friend." |
| You point out an enemy to her, befriended, and she goes after it | 20 m, 6 s | "I see it."<br>"Leave it to me."<br>"Mine." |

### Names

Each valkyrie is given one of these as she's spawned:

Alruna, Brynhildr, Eir, Galdrar, Geirajödr, Geiravör, Geirdriful, Geirölul, Geirskögul, Gerhilde, Göll, Göndul, Grimgerde, Gunnr, Helmwige, Herfjötur, Hjalmthrimul, Hjörthrimul, Hladgudr, Hljod, Hlökk, Hrist, Hrund, Mist, Ölrún, Ortlinde, Radgridr, Randgriz, Reginleif, Roßweiße, Róta, Sanngridr, Schwertleite, Siegrune, Sigrdrífa, Sigrún, Skalmöld, Skeggjöld, Skögul, Skuld, Sváfa, Sveidr, Svipul, Thögn, Thrima, Thrud, Walküre, Waltraute

## With Viking Villages

With Viking Villages ([Thunderstore](https://thunderstore.io/c/valheim/p/Kriona/VikingVillages/), [Hexium](https://valheim.hexium.gg/mods/Kriona/VikingVillages), [Nexus Mods](https://www.nexusmods.com/valheim/mods/5075)) installed, travelers from the Mistlands sometimes fly in on a valkyrie, flights of its Vikings on valkyries now and then pass over you in a V, two of them sometimes fly in to help against a drake raid, and she roosts on its villages' roofs, answers its Vikings' calls for help, and has them shout as she flies over. Defending one of its cities, she fights from the air out of her enemies' reach, and badly hurt, rests on a roof inside the walls until she's healed. On the main menu, the fourth valkyrie to fly across swoops down and carries off the Viking sitting by the fire, and every one after carries them across. Viking Villages' [LOGIC.md](../VikingVillages/LOGIC.md#with-flight-of-the-valkyrie) has the details.

Viking Villages comes with Flight of the Valkyrie, so there's no need to install it as well. With both installed anyway, only the newer copy of Flight of the Valkyrie runs, and any version of Flight of the Valkyrie works with any version of Viking Villages - what one has that the other doesn't know about yet is left out.

## With Zombie Apocalypse

With Zombie Apocalypse ([Thunderstore](https://thunderstore.io/c/valheim/p/Kriona/ZombieApocalypse/), [Hexium](https://valheim.hexium.gg/mods/Kriona/ZombieApocalypse), [Nexus Mods](https://www.nexusmods.com/valheim/mods/5076)) installed, a valkyrie who rises from her body comes back as a Zombie Valkyrie - a zombie Fallen Valkyrie, with its body, its fighting and its attacks - by Zombie Apocalypse's rules for any slain creature. Her body stays until she's up, never vanishing in smoke, and a tamed valkyrie rises only with its `TamedCreaturesRise` on.

Any version of Flight of the Valkyrie works with any version of Zombie Apocalypse.

## Console Commands

- `fv_spawnvalkyrie [color] [amount]` - needs `devcommands`. Spawns a valkyrie 6 meters in front of you - or as many as given, up to 10, side by side - of the color named: `red`, `white`, `yellow`, `skyblue`, `pink`, `black`, `purple` or `orange`, in any case. With no color, or `random`, each picks her own at random, as with the game's `spawn VikingValkyrie`
- `spawn VikingValkyrie` spawns a valkyrie in a random color, standing, and `tame` befriends her, so she can be ridden

## Configuration

`BepInEx\config\kriona.FlightOfTheValkyrie.cfg` is created on first run. In multiplayer, every player uses the server's settings while connected to it, except `MapMarker`, which each player sets for themselves.

- `Enabled` - `false` disables this mod. The valkyries are kept hidden in the world until the mod is re-enabled. On a server, everyone uses the server's setting. Joining a server that has it on while you have it off asks whether to turn it on - **Yes** sets `Enabled = true` in your file, **Only For This Connection** turns it on until you leave the server and leaves your file as it is, and **No** goes back to the main menu - and turning it off while you're on that server takes you back to the main menu (default `true`)
- `FastTravel` - lets you [fast travel](#fast-travel) while flying on a valkyrie (default `true`)
- `MapMarker` - shows where the valkyrie from the end of the game is on the map (default `true`)

## Installation

With a mod manager, install Flight of the Valkyrie from [Thunderstore](https://thunderstore.io/c/valheim/p/Kriona/FlightOfTheValkyrie/) using r2modman or the Thunderstore Mod Manager (which install BepInExPack for Valheim), from [Hexium](https://valheim.hexium.gg/mods/Kriona/FlightOfTheValkyrie) using Gale, or from [Nexus Mods](https://www.nexusmods.com/valheim/mods/5080) using Vortex.

By hand:

1. Install BepInExPack for Valheim from [Thunderstore](https://thunderstore.io/c/valheim/p/denikson/BepInExPack_Valheim/), [Hexium](https://valheim.hexium.gg/mods/denikson/BepInExPack_Valheim) or [Nexus Mods](https://www.nexusmods.com/valheim/mods/3605)
2. Extract the zip into your Valheim folder, or copy `FlightOfTheValkyrie.dll` into `BepInEx\plugins`

## Multiplayer

In multiplayer, the server and every player need the same version of the mod. A server with it turns away a player without it, or with another version, and says why. On a server without it, the player can still join - but its console command doesn't work there, and valkyries can't be spawned there, since no one else would have them. While it's turned off on the server (see [Configuration](#configuration)), the server lets in players without it.

A mod that adds its own kind of valkyrie is needed by the server and every player too.

## For Modders

Your mod can add colors, lines, names and new kinds of valkyrie, and be told what valkyries do - see the [modding guide](MODDING.md).
