using System.Collections.Generic;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// What the vikings say about their village's quests (see VillageQuests) - while one waits to set out in the
	/// morning, as it sets out, to a player riding along on its boat, while it's out, about it for a day once they're back, and coming home to a village whose
	/// vikings all died while they were gone. Hunting,
	/// foraging and chopping trees are too ordinary to talk about (see QuestRules.WorthTalkingAbout). The lines are in
	/// DIALOG.md too
	/// </summary>
	internal static class QuestSpeech
	{
		/// <summary>
		/// The tokens lines are filled in at - roughly when a quest is due back, like "tomorrow" (see TravelTime.Phrase),
		/// the names of the vikings out on it, the names of the others who went with the one speaking, the player's name,
		/// the name of one of the village's dead, and the trader they sold treasure to (see NameTrader)
		/// </summary>
		public const string WhenToken = "{when}";
		public const string AwayToken = "{away}";
		public const string WithToken = "{with}";
		public const string PlayerToken = "{player}";
		public const string FallenToken = "{fallen}";
		public const string TraderToken = "{trader}";

		/// <summary>
		/// How likely a talk between two vikings is about a quest waiting for the morning, by any of them, about a quest
		/// out, by one at home, and about a quest just back, by one who went on it, and how likely a viking answers a
		/// player about them
		/// </summary>
		public const float SoonTalkChance = 0.3f;
		public const float SoonAnswerChance = 0.4f;
		public const float AwayTalkChance = 0.3f;
		public const float BackTalkChance = 0.5f;
		public const float AwayAnswerChance = 0.4f;
		public const float BackAnswerChance = 0.6f;

		/// <summary>
		/// How long the vikings who went on a quest talk about it once they're back, in game days
		/// </summary>
		public const float BackDays = 1f;

		/// <summary>
		/// The talks about a quest waiting for the morning started by a viking going on it with one staying, by the
		/// quest - with the names of the others going, the talks naming them left out when it goes alone - and the talks
		/// about any quest
		/// </summary>
		internal static readonly Dictionary<QuestKind, string[][]> GoingTalks = new Dictionary<QuestKind, string[][]>
		{
			{ QuestKind.MineCopper, new[] { new[] { "{with} and I go mining copper in the morning.", "Bring back enough to keep the smelter busy." } } },
			{ QuestKind.MineTin, new[] { new[] { "{with} and I go down to the shore after tin in the morning.", "Watch for trolls by the water." } } },
			{ QuestKind.MineSilver, new[] { new[] { "{with} and I climb the mountain for silver in the morning.", "Take a cloak. Take two." } } },
			{ QuestKind.RaidCrypts, new[] { new[] { "{with} and I go into the sunken crypts in the morning.", "Keep your feet out of the bog." } } },
			{ QuestKind.RaidBurialChambers, new[] { new[] { "{with} and I go raiding a burial chamber in the morning.", "Bring back amber, not bones." } } },
			{ QuestKind.HuntTrolls, new[] { new[] { "{with} and I go after a troll in the morning.", "A troll? On purpose?", "Its hide makes good armor." } } },
			{ QuestKind.HuntGoblins, new[] { new[] { "{with} and I go raiding the fulings in the morning.", "Bring back black metal, then." } } },
			{ QuestKind.SellTreasure, new[] { new[] { "{with} and I take our treasure to {trader} in the morning.", "Don't let them cheat you." } } },
			{ QuestKind.BuyCirclet, new[] { new[] { "{with} and I go to Haldor for a circlet in the morning.", "Then the dark won't trouble you much longer." } } },
			{ QuestKind.BuyBelt, new[] { new[] { "{with} and I go to Haldor for a strength belt in the morning.", "Then the firewood's yours when you're back." } } },
			{ QuestKind.BuyWiderPockets, new[] { new[] { "{with} and I go to Haldor for wider pockets in the morning.", "Pockets? I'll believe it when I see them." } } },
			{ QuestKind.BuyBarrelHoops, new[] { new[] { "{with} and I go to Haldor for barrel hoops in the morning.", "Good. A barrel without hoops is just a pile of staves." } } },
			{ QuestKind.BuyFireworks, new[] { new[] { "{with} and I go to Hildir for fireworks in the morning.", "Bring back plenty. A celebration needs a good show." } } },
			{ QuestKind.TradeFood, new[] { new[] { "{with} and I go to {trader} to trade for food in the morning.", "Bring back something better than turnips." } } },
			{ QuestKind.BuyBarley, new[] { new[] { "{with} and I go to {trader} for barley in the morning.", "Good. The fields have swallowed every grain we had." } } },
			{ QuestKind.BuySpice, new[] { new[] { "{with} and I go to the Bog Witch for spice in the morning.", "Hold your nose, and don't drink anything she offers." } } },
			{ QuestKind.BuyMistlandsSpice, new[] { new[] { "{with} and I leave the mist for the Bog Witch's spice in the morning.", "A swamp for a change. Mind the leeches." } } },
			{ QuestKind.BuyAshlandsSpice, new[] { new[] { "{with} and I leave the ash for the Bog Witch's spice in the morning.", "Wet boots for a change. Enjoy it." } } },
			{ QuestKind.BuyDeepNorthSpice, new[] { new[] { "{with} and I leave the snow for the Bog Witch's spice in the morning.", "Mud that isn't frozen. I'm almost jealous." } } },
			{ QuestKind.BuyBait, new[] { new[] { "{with} and I go to Haldor for bait in the morning.", "Good. An empty hook catches nothing." } } },
			{ QuestKind.BuySupplies, new[] { new[] { "{with} and I go to {trader} for barley, carrots and honey in the morning.", "Good. Nothing like that grows in this mist." } } },
			{ QuestKind.BuyDeeperPockets, new[] { new[] { "{with} and I go back to Haldor for deeper pockets in the morning.", "Wider wasn't enough for you?" } } },
			{ QuestKind.KillEikthyr, new[] { new[] { "{with} and I go to face Eikthyr in the morning.", "The stag himself? May Thor keep you." } } },
			{ QuestKind.FindBees, new[] { new[] { "{with} and I go looking for wild bees in the morning.", "Wrap up well. Bees sting." } } },
			{ QuestKind.HuntGhosts, new[] { new[] { "{with} and I go hunting ghosts in the morning.", "Rather you than me." } } },
			{ QuestKind.RaidFrostCaves, new[] { new[] { "{with} and I go up to the frost caves in the morning.", "Take a torch. And your warmest cloak." } } },
			{ QuestKind.HuntGreylings, new[] { new[] { "{with} and I go after greylings in the morning.", "Those little things? What for?", "Resin. The torches won't burn on wishes." } } },
			{ QuestKind.HuntGreydwarfs, new[] { new[] { "{with} and I go into the forest after greydwarfs in the morning.", "Watch for their stones.", "And their shamans." } } },
			{ QuestKind.RaidGreydwarfNests, new[] { new[] { "{with} and I go to break greydwarf nests in the morning.", "Then the forest will be a little quieter." } } },
			{ QuestKind.HuntFenrings, new[] { new[] { "{with} and I go up the mountain after fenrings in the morning.", "Fenrings? They only come out under the moon.", "Then we'll wait for it." } } },
			{ QuestKind.HuntGolems, new[] { new[] { "{with} and I go after a stone golem in the morning.", "Take a mace. Swords won't do much against stone." } } },
			{ QuestKind.HuntSeekers, new[] { new[] { "{with} and I go into the mist after seekers in the morning.", "Keep a wisp close. You won't see them coming." } } },
			{ QuestKind.RaidPutridHoles, new[] { new[] { "{with} and I go down a putrid hole in the morning.", "Where the Morgen sleep? Don't wake them.", "We mean to." } } },
			{ QuestKind.HuntLavaBlobs, new[] { new[] { "{with} and I go after lava blobs in the morning.", "Keep your boots off the lava." } } },
			{ QuestKind.HuntJotnar, new[] { new[] { "{with} and I go after the jotnar in the morning.", "The Hexen too?", "The Hexen most of all." } } },
			{ QuestKind.HuntMoles, new[] { new[] { "{with} and I go after the eyeless ones in the morning.", "They hear you before you see them." } } },
			{ QuestKind.RaidInfestedMines, new[] { new[] { "{with} and I go down an infested mine in the morning.", "Where the seekers nest? Take a light.", "And a sharp blade." } } },
			{ QuestKind.RaidCharredFortresses, new[] { new[] { "{with} and I go to storm a charred fortress in the morning.", "Past the ballistas?", "Past them, and over the walls." } } },
			{ QuestKind.RaidMorkhalla, new[] { new[] { "{with} and I go into Mörkhalla in the morning.", "The jotnar's great hall?", "And its treasure." } } },
			{ QuestKind.HuntBears, new[] { new[] { "{with} and I go after a bear in the morning.", "Mind its claws. And its other claws." } } },
			{ QuestKind.HuntViles, new[] { new[] { "{with} and I go after the viles in the morning.", "The dead bears? Out on the plains?", "The very same." } } },
			{ QuestKind.HuntAbominations, new[] { new[] { "{with} and I go after an abomination in the morning.", "The walking roots of the swamp? You'll need more than an axe.", "We'll bring two." } } },
			{ QuestKind.HuntWrithans, new[] { new[] { "{with} and I go after writhans in the morning.", "In the swamp? Watch your step." } } },
			{ QuestKind.HuntGjall, new[] { new[] { "{with} and I go after a gjall in the morning.", "The flying thing that spits fire? Bring your bow." } } },
			{ QuestKind.HuntElaking, new[] { new[] { "{with} and I go after the Elaking in the morning.", "The ones that crawl out of the holes?", "Those." } } },
			{ QuestKind.HuntBarka, new[] { new[] { "{with} and I go after a Barka in the morning.", "The walking tree of the north? It'll whip you flat." } } },
			{ QuestKind.MineSoftTissue, new[] { new[] { "{with} and I dig soft tissue out of the mist in the morning.", "Out of those giant brains? Bring a strong stomach." } } },
			{ QuestKind.BuyYmirFlesh, new[] { new[] { "{with} and I go to Haldor for Ymir flesh in the morning.", "Flesh of the first giant. What a thing to sell." } } },
			{ QuestKind.HuntSerpents, new[] { new[] { "{with} and I sail out after a bonemaw in the morning.", "On that boiling sea? Keep the boat off the lava." } } },
			{ QuestKind.RaidDeepNorthRuins, new[] { new[] { "{with} and I go digging in the old ruins in the morning.", "The memorials and the holes? What's there?", "Molds for the forge, if we're lucky." } } },
			{ QuestKind.BlastGold, new[] { new[] { "{with} and I blow up a petrified gammeltroll in the morning.", "With the ember charges? Stand well back.", "There's gold inside, if we don't bury ourselves." } } },
			{ QuestKind.KillElder, new[] { new[] { "{with} and I go to face the Elder in the morning.", "The great tree? Take fire with you." } } },
			{ QuestKind.KillBonemass, new[] { new[] { "{with} and I go to face Bonemass in the morning.", "Take every poison mead we have." } } },
			{ QuestKind.KillModer, new[] { new[] { "{with} and I go to face Moder in the morning.", "Wrap up warm. Her breath is colder than the peaks." } } },
			{ QuestKind.KillYagluth, new[] { new[] { "{with} and I go to face Yagluth in the morning.", "The fulings' king? Mind his fire." } } },
			{ QuestKind.KillQueen, new[] { new[] { "{with} and I go to face the Queen in the morning.", "Under the mines? Take light, and plenty of it." } } },
			{ QuestKind.KillFader, new[] { new[] { "{with} and I go to face Fader in the morning.", "The dragon of the Ashlands? May Thor keep you." } } },
			{ QuestKind.GatherTar, new[] { new[] { "{with} and I go for tar at the pits in the morning.", "Mind the growths. They stick to you." } } },
			{ QuestKind.CollectSap, new[] { new[] { "{with} and I empty the sap extractors in the morning.", "Mind the mist between the roots." } } },
			{ QuestKind.FetchHook, new[] { new[] { "I'm flying up to the rock spires for a hook in the morning, {name}.", "Hold on tight. It's a long way down." } } },
			{ QuestKind.None, new[] { new[] { "{with} and I set out at first light.", "Then get some sleep while you can." }, new[] { "I'm off in the morning, {name}.", "Mind you come back in one piece." } } }
		};

		/// <summary>
		/// The talks about a quest waiting for the morning between two vikings going on it, by the quest, and the talks
		/// about any quest
		/// </summary>
		internal static readonly Dictionary<QuestKind, string[][]> FellowTalks = new Dictionary<QuestKind, string[][]>
		{
			{ QuestKind.MineCopper, new[] { new[] { "Is your pickaxe sharp, {name}? The copper won't dig itself out.", "Sharp as it'll ever be." } } },
			{ QuestKind.MineTin, new[] { new[] { "Tin tomorrow, {name}. Mind the trolls by the water.", "I'll mind them from a distance." } } },
			{ QuestKind.MineSilver, new[] { new[] { "Have you a warm cloak for the mountain, {name}?", "Wolf fur. It'll have to do." } } },
			{ QuestKind.RaidCrypts, new[] { new[] { "The crypts tomorrow, {name}. Have you a torch?", "Two. And something for the smell." } } },
			{ QuestKind.RaidBurialChambers, new[] { new[] { "A burial chamber tomorrow, {name}. Bring a torch.", "And a club for the skeletons." } } },
			{ QuestKind.HuntTrolls, new[] { new[] { "Tomorrow we hunt a troll, {name}.", "I haven't slept for thinking about it." } } },
			{ QuestKind.HuntGoblins, new[] { new[] { "The fulings won't see us coming tomorrow, {name}.", "Not if we keep quiet about it." } } },
			{ QuestKind.SellTreasure, new[] { new[] { "Have you counted the amber for {trader}, {name}?", "Every piece. We won't be cheated." } } },
			{ QuestKind.BuyCirclet, new[] { new[] { "Have you got the coins for Haldor, {name}?", "Every one we have. A circlet doesn't come cheap." } } },
			{ QuestKind.BuyBelt, new[] { new[] { "Megingjord tomorrow, {name}.", "Then we'll carry the forest home." } } },
			{ QuestKind.BuyWiderPockets, new[] { new[] { "Wider pockets tomorrow, {name}.", "No more leaving loot behind." } } },
			{ QuestKind.BuyBarrelHoops, new[] { new[] { "Barrel hoops tomorrow, {name}.", "Then the wood has somewhere to go again." } } },
			{ QuestKind.BuyFireworks, new[] { new[] { "Fireworks tomorrow, {name}.", "Hildir had better have them in our color." } } },
			{ QuestKind.TradeFood, new[] { new[] { "Do you think {trader} will have much to spare, {name}?", "More than we have, at least." } } },
			{ QuestKind.BuyBarley, new[] { new[] { "Will {trader} sell us enough barley, {name}?", "Enough to sow, and some for the mills, I hope." } } },
			{ QuestKind.BuySpice, new[] { new[] { "Do you trust the Bog Witch's spice, {name}?", "I trust how it tastes." } } },
			{ QuestKind.BuyMistlandsSpice, new[] { new[] { "How does the Bog Witch know what goes with seeker, {name}?", "I've never dared to ask." } } },
			{ QuestKind.BuyAshlandsSpice, new[] { new[] { "How does the Bog Witch make a spice this hot in a swamp, {name}?", "Best not to know." } } },
			{ QuestKind.BuyDeepNorthSpice, new[] { new[] { "Where does the Bog Witch find a gourd in a swamp, {name}?", "I don't think she finds them. I think she grows them." } } },
			{ QuestKind.BuyBait, new[] { new[] { "All that way for bait, {name}?", "The fish won't bite on good wishes." } } },
			{ QuestKind.BuySupplies, new[] { new[] { "Will {trader} have honey for us too, {name}?", "Honey, carrots and barley. I'll carry what I can." } } },
			{ QuestKind.BuyDeeperPockets, new[] { new[] { "Deeper pockets tomorrow, {name}.", "Then we'll never leave a scrap behind." } } },
			{ QuestKind.KillEikthyr, new[] { new[] { "Tomorrow we face the stag, {name}.", "Keep clear of his lightning." } } },
			{ QuestKind.FindBees, new[] { new[] { "Wild bees tomorrow, {name}. Follow the buzzing.", "And run from it after." } } },
			{ QuestKind.HuntGhosts, new[] { new[] { "Ghosts tomorrow, {name}. Bring something silver.", "And a torch. Lots of torches." } } },
			{ QuestKind.RaidFrostCaves, new[] { new[] { "The frost caves tomorrow, {name}.", "Cultists, wolves and bats. I can hardly wait." } } },
			{ QuestKind.HuntGreylings, new[] { new[] { "Greylings tomorrow, {name}. Mind they don't steal your boots.", "They can have the boots. We want their resin." } } },
			{ QuestKind.HuntGreydwarfs, new[] { new[] { "Greydwarfs tomorrow, {name}. They throw stones.", "Then we'll keep our shields up." } } },
			{ QuestKind.RaidGreydwarfNests, new[] { new[] { "Nests tomorrow, {name}. Break them fast or they keep coming.", "Then we'll swing first." } } },
			{ QuestKind.HuntFenrings, new[] { new[] { "Fenrings tomorrow night, {name}. Have you heard them howl?", "I'd rather not hear it up close." } } },
			{ QuestKind.HuntGolems, new[] { new[] { "A stone golem tomorrow, {name}.", "Hit it until it stops moving. That's the plan." } } },
			{ QuestKind.HuntSeekers, new[] { new[] { "Seekers tomorrow, {name}. Have you a wisp?", "And a strong stomach for those mandibles." } } },
			{ QuestKind.RaidPutridHoles, new[] { new[] { "The putrid hole tomorrow, {name}. Can you stand the stench?", "I'll breathe through my mouth." } } },
			{ QuestKind.HuntLavaBlobs, new[] { new[] { "Lava blobs tomorrow, {name}. Don't let one burst on you.", "Then I'll hit it from as far off as I can." } } },
			{ QuestKind.HuntJotnar, new[] { new[] { "The jotnar tomorrow, {name}. Giants, every one.", "The bigger they are, the more there is to hit." } } },
			{ QuestKind.HuntMoles, new[] { new[] { "Eyeless ones tomorrow, {name}. Tread lightly.", "They'll hear my knees creak anyway." } } },
			{ QuestKind.RaidInfestedMines, new[] { new[] { "The infested mine tomorrow, {name}. Ticks on the walls, seekers in the halls.", "And Dvergr coins in the treasure rooms." } } },
			{ QuestKind.RaidCharredFortresses, new[] { new[] { "A charred fortress tomorrow, {name}. Archers on every wall.", "Then keep your shield up." } } },
			{ QuestKind.RaidMorkhalla, new[] { new[] { "Mörkhalla tomorrow, {name}. Gemstones lying on the floor, they say.", "And jotnar standing over them." } } },
			{ QuestKind.HuntBears, new[] { new[] { "Bears tomorrow, {name}. Ever wrestled one?", "Once. Only once." } } },
			{ QuestKind.HuntViles, new[] { new[] { "Viles tomorrow, {name}. Bears that won't stay dead.", "Then we'll make them." } } },
			{ QuestKind.HuntAbominations, new[] { new[] { "An abomination tomorrow, {name}. Watch for a tree that moves.", "In the swamp, they all look like they might." } } },
			{ QuestKind.HuntWrithans, new[] { new[] { "Writhans tomorrow, {name}. They hide in the roots.", "Then we'll look twice at every root." } } },
			{ QuestKind.HuntGjall, new[] { new[] { "A gjall tomorrow, {name}. Keep your shield over your head.", "And my bow ready." } } },
			{ QuestKind.HuntElaking, new[] { new[] { "The Elaking tomorrow, {name}. Their hair is worth the trouble.", "If we keep our heads." } } },
			{ QuestKind.HuntBarka, new[] { new[] { "A Barka tomorrow, {name}. Stay out of reach of its branches.", "They reach farther than you'd think." } } },
			{ QuestKind.MineSoftTissue, new[] { new[] { "Soft tissue tomorrow, {name}. Hold your nose.", "I'll hold my breath too." } } },
			{ QuestKind.BuyYmirFlesh, new[] { new[] { "Ymir flesh tomorrow, {name}.", "Haldor will want a good price for it." } } },
			{ QuestKind.HuntSerpents, new[] { new[] { "A bonemaw tomorrow, {name}. Its teeth are as long as my arm.", "Then don't put your arm near them." } } },
			{ QuestKind.RaidDeepNorthRuins, new[] { new[] { "The ruins tomorrow, {name}. Bring a shovel.", "And a sword for whatever lives in them." } } },
			{ QuestKind.BlastGold, new[] { new[] { "Gammeltrolls tomorrow, {name}. You carry the ember charges.", "Why me?", "You throw farther." } } },
			{ QuestKind.KillElder, new[] { new[] { "We face the Elder tomorrow, {name}.", "Mind his roots. They come up under your feet." } } },
			{ QuestKind.KillBonemass, new[] { new[] { "Bonemass tomorrow, {name}. Bring a mace.", "And something for the stink, if we had it." } } },
			{ QuestKind.KillModer, new[] { new[] { "Moder tomorrow, {name}. Bring your bow.", "I'll bring every arrow we have." } } },
			{ QuestKind.KillYagluth, new[] { new[] { "Yagluth tomorrow, {name}. Keep moving when he calls the fire down.", "I'll be faster than you, at least." } } },
			{ QuestKind.KillQueen, new[] { new[] { "The Queen tomorrow, {name}. Bring a torch.", "Two. You always drop yours." } } },
			{ QuestKind.KillFader, new[] { new[] { "Fader tomorrow, {name}. Stay out of his fire.", "I'll stay behind you, then." } } },
			{ QuestKind.GatherTar, new[] { new[] { "Tar pits tomorrow, {name}. Wear something you don't mind ruining.", "Everything I own is ruined already." } } },
			{ QuestKind.CollectSap, new[] { new[] { "Ten extractors to empty tomorrow, {name}.", "Five each, then. No swapping when yours are uphill." } } },
			{ QuestKind.FetchHook, new[] { new[] { "The rock spires tomorrow, {name}. Don't look down.", "We're flying. Where else would I look?" } } },
			{ QuestKind.None, new[] { new[] { "Ready for the morning, {name}?", "As ready as I'll ever be." }, new[] { "Have you packed for the morning, {name}?", "Food, a torch and a sharp edge.", "That'll do." } } }
		};

		/// <summary>
		/// The talks about a quest waiting for the morning started by a viking staying with one going, by the quest, and
		/// the talks about any quest
		/// </summary>
		internal static readonly Dictionary<QuestKind, string[][]> SeeOffTalks = new Dictionary<QuestKind, string[][]>
		{
			{ QuestKind.MineCopper, new[] { new[] { "Copper in the morning, {name}?", "As much as I can carry." } } },
			{ QuestKind.MineTin, new[] { new[] { "Off to the shore for tin, {name}?", "At first light. Bronze needs it." } } },
			{ QuestKind.MineSilver, new[] { new[] { "Up the mountain for silver tomorrow, {name}?", "If the drakes let us." } } },
			{ QuestKind.RaidCrypts, new[] { new[] { "Into the sunken crypts in the morning, {name}?", "Iron doesn't fetch itself." } } },
			{ QuestKind.RaidBurialChambers, new[] { new[] { "Raiding the dead in the morning, {name}?", "They won't miss their amber." } } },
			{ QuestKind.HuntTrolls, new[] { new[] { "You're really going after a troll in the morning, {name}?", "Someone has to." } } },
			{ QuestKind.HuntGoblins, new[] { new[] { "The fulings, {name}? In the morning?", "Black metal won't wait." } } },
			{ QuestKind.SellTreasure, new[] { new[] { "Off to {trader} with the treasure, {name}?", "At first light. Coins weigh less than amber." } } },
			{ QuestKind.BuyCirclet, new[] { new[] { "A Dverger circlet tomorrow, {name}?", "If Haldor will part with one." } } },
			{ QuestKind.BuyBelt, new[] { new[] { "Off to Haldor for that belt, {name}?", "In the morning. Then the wood comes in faster." } } },
			{ QuestKind.BuyWiderPockets, new[] { new[] { "Pockets, {name}? You're paying good coin for pockets?", "Wait until you see what they hold." } } },
			{ QuestKind.BuyBarrelHoops, new[] { new[] { "All the way to Haldor for hoops, {name}?", "Unless you can bend iron into a ring yourself." } } },
			{ QuestKind.BuyFireworks, new[] { new[] { "Off to Hildir for the fireworks, {name}?", "At first light. Keep them away from the fire until we're back." } } },
			{ QuestKind.TradeFood, new[] { new[] { "Off to {trader} for food, {name}?", "Someone has to. The chests won't fill themselves." } } },
			{ QuestKind.BuyBarley, new[] { new[] { "Off to {trader} for barley, {name}?", "The fields take it all, and the mills stand still." } } },
			{ QuestKind.BuySpice, new[] { new[] { "Off to the Bog Witch for spice, {name}?", "At first light. A feast is nothing without it." } } },
			{ QuestKind.BuyMistlandsSpice, new[] { new[] { "Off to the Bog Witch, {name}?", "At first light. Our feasts are waiting on her spice." } } },
			{ QuestKind.BuyAshlandsSpice, new[] { new[] { "Off to the Bog Witch, {name}?", "At first light. No one else has spice hot enough for our feasts." } } },
			{ QuestKind.BuyDeepNorthSpice, new[] { new[] { "Off to the Bog Witch, {name}?", "At first light. Moose needs her spice, or it's only moose." } } },
			{ QuestKind.BuyBait, new[] { new[] { "Off to Haldor for bait, {name}?", "Our hooks are nearly bare." } } },
			{ QuestKind.BuySupplies, new[] { new[] { "Off to {trader}, {name}?", "For all that won't grow here. Barley, carrots, honey." } } },
			{ QuestKind.BuyDeeperPockets, new[] { new[] { "Back to Haldor again in the morning, {name}?", "Wider pockets were only the start." } } },
			{ QuestKind.KillEikthyr, new[] { new[] { "Eikthyr in the morning, {name}?", "For his antlers. We need a pickaxe." } } },
			{ QuestKind.FindBees, new[] { new[] { "Off after wild bees in the morning, {name}?", "Honey doesn't come from nowhere." } } },
			{ QuestKind.HuntGhosts, new[] { new[] { "Ghost hunting in the morning, {name}?", "We need their ectoplasm." } } },
			{ QuestKind.RaidFrostCaves, new[] { new[] { "Up to the frost caves in the morning, {name}?", "Past the snow line, at first light." } } },
			{ QuestKind.HuntGreylings, new[] { new[] { "Off after greylings in the morning, {name}?", "The torches are thirsty for resin." } } },
			{ QuestKind.HuntGreydwarfs, new[] { new[] { "Into the forest after greydwarfs tomorrow, {name}?", "Their resin keeps our torches burning." } } },
			{ QuestKind.RaidGreydwarfNests, new[] { new[] { "Breaking nests in the morning, {name}?", "Before there are any more greydwarfs about." } } },
			{ QuestKind.HuntFenrings, new[] { new[] { "Fenrings, {name}? Up the mountain at night?", "Their trophy won't come any other way." } } },
			{ QuestKind.HuntGolems, new[] { new[] { "A stone golem, {name}? You're sure?", "Its trophy is for a trinket. And its crystals for luck." } } },
			{ QuestKind.HuntSeekers, new[] { new[] { "Into the mist after seekers in the morning, {name}?", "Their mandibles are wanted at the forge." } } },
			{ QuestKind.RaidPutridHoles, new[] { new[] { "A putrid hole in the morning, {name}?", "There are molten cores down there, if the Morgen let us take them." } } },
			{ QuestKind.HuntLavaBlobs, new[] { new[] { "Off after lava blobs in the morning, {name}?", "We need their sulfur." } } },
			{ QuestKind.HuntJotnar, new[] { new[] { "The jotnar in the morning, {name}?", "The Hexen spin Nornathread. We need it." } } },
			{ QuestKind.HuntMoles, new[] { new[] { "Eyeless ones in the morning, {name}?", "Their claws are long, and we need them." } } },
			{ QuestKind.RaidInfestedMines, new[] { new[] { "Down an infested mine in the morning, {name}?", "The Dvergr left their coins behind. Someone should have them." } } },
			{ QuestKind.RaidCharredFortresses, new[] { new[] { "A charred fortress in the morning, {name}?", "Its chests are full of coins. The Charred won't miss them." } } },
			{ QuestKind.RaidMorkhalla, new[] { new[] { "Into Mörkhalla in the morning, {name}?", "The jotnar keep more treasure in that hall than we'll ever see." } } },
			{ QuestKind.HuntBears, new[] { new[] { "Bear hunting in the morning, {name}?", "Their hides make the warmest cloaks." } } },
			{ QuestKind.HuntViles, new[] { new[] { "Hunting viles in the morning, {name}?", "Their ribs make good gear, strange as it sounds." } } },
			{ QuestKind.HuntAbominations, new[] { new[] { "An abomination in the morning, {name}?", "Its roots are tough, and we need them." } } },
			{ QuestKind.HuntWrithans, new[] { new[] { "Writhans in the morning, {name}?", "Their roots make good gear, if we can catch them." } } },
			{ QuestKind.HuntGjall, new[] { new[] { "A gjall in the morning, {name}?", "Its bile is worth the burns." } } },
			{ QuestKind.HuntElaking, new[] { new[] { "Hunting the Elaking in the morning, {name}?", "We need their hair for our gear." } } },
			{ QuestKind.HuntBarka, new[] { new[] { "A Barka in the morning, {name}?", "Its branches are frozen hard, and we need them." } } },
			{ QuestKind.MineSoftTissue, new[] { new[] { "Digging soft tissue in the morning, {name}?", "We need it for the eitr refinery." } } },
			{ QuestKind.BuyYmirFlesh, new[] { new[] { "All the way to Haldor for Ymir flesh, {name}?", "There's nowhere else to get it." } } },
			{ QuestKind.HuntSerpents, new[] { new[] { "Sailing after a bonemaw in the morning, {name}?", "We need its teeth." } } },
			{ QuestKind.RaidDeepNorthRuins, new[] { new[] { "Off to the ruins in the morning, {name}?", "The old ones buried their molds there." } } },
			{ QuestKind.BlastGold, new[] { new[] { "Off to blast the gammeltrolls in the morning, {name}?", "No pick will break them, so the embers will have to." } } },
			{ QuestKind.KillElder, new[] { new[] { "The Elder in the morning, {name}?", "At first light. I've already sharpened my axe." } } },
			{ QuestKind.KillBonemass, new[] { new[] { "Bonemass in the morning, {name}?", "If the smell doesn't turn us back first." } } },
			{ QuestKind.KillModer, new[] { new[] { "Moder in the morning, {name}?", "We'll climb until we hear her wings." } } },
			{ QuestKind.KillYagluth, new[] { new[] { "Yagluth in the morning, {name}?", "We need what he leaves behind for the wisps' fountain." } } },
			{ QuestKind.KillQueen, new[] { new[] { "The Queen in the morning, {name}?", "Down below the mines. Save me some supper." } } },
			{ QuestKind.KillFader, new[] { new[] { "Fader in the morning, {name}?", "We need his kindled ribs for the pyre." } } },
			{ QuestKind.GatherTar, new[] { new[] { "Off to the tar pits in the morning, {name}?", "The dock's poles won't build themselves." } } },
			{ QuestKind.CollectSap, new[] { new[] { "Out to the ancient roots in the morning, {name}?", "The extractors will be full by then." } } },
			{ QuestKind.FetchHook, new[] { new[] { "Up to the rock spires in the morning, {name}?", "The Dvergr left their hooks up there. We need one more than they do." } } },
			{ QuestKind.None, new[] { new[] { "Off at first light, {name}?", "At first light." }, new[] { "Come back to us, {name}.", "I mean to." } } }
		};

		/// <summary>
		/// The talks about a quest waiting for the morning between two vikings staying, by the quest - with the names of
		/// those going - and the talks about any quest
		/// </summary>
		internal static readonly Dictionary<QuestKind, string[][]> StayingTalks = new Dictionary<QuestKind, string[][]>
		{
			{ QuestKind.MineCopper, new[] { new[] { "{away} will be off after copper at first light.", "Then the smelter won't be cold for long." } } },
			{ QuestKind.MineTin, new[] { new[] { "{away} will go down to the shore for tin come morning.", "Then we'll have bronze before long." } } },
			{ QuestKind.MineSilver, new[] { new[] { "{away} will be up the mountain after silver come morning.", "Wolves and drakes up there. I hope they pack a cloak." } } },
			{ QuestKind.RaidCrypts, new[] { new[] { "{away} will go into the sunken crypts come morning.", "Better them than me. The draugr don't stay down." } } },
			{ QuestKind.RaidBurialChambers, new[] { new[] { "{away} will go into a burial chamber come morning.", "Let's hope the dead left something behind." } } },
			{ QuestKind.HuntTrolls, new[] { new[] { "{away} will go troll hunting at first light.", "I'll have the salve ready." } } },
			{ QuestKind.HuntGoblins, new[] { new[] { "{away} will raid a fuling village come morning.", "Out on the Plains? Brave. Or mad." } } },
			{ QuestKind.SellTreasure, new[] { new[] { "{away} will take our treasure to {trader} come morning.", "Then we'll finally have room in the chests." } } },
			{ QuestKind.BuyCirclet, new[] { new[] { "{away} will go to Haldor for a circlet come morning.", "A fortune for a light on the head." } } },
			{ QuestKind.BuyBelt, new[] { new[] { "{away} will go to Haldor for a strength belt come morning.", "All those coins for a belt?" } } },
			{ QuestKind.BuyWiderPockets, new[] { new[] { "{away} will go to Haldor for wider pockets come morning.", "Haldor would sell the wind if someone paid for it." } } },
			{ QuestKind.BuyBarrelHoops, new[] { new[] { "{away} will go to Haldor for barrel hoops come morning.", "Good. I'm tired of stepping over loose staves." } } },
			{ QuestKind.BuyFireworks, new[] { new[] { "{away} will go to Hildir for fireworks come morning.", "I can't wait to see the sky light up." } } },
			{ QuestKind.TradeFood, new[] { new[] { "{away} will go to {trader} to trade for food come morning.", "Good. My belly has been grumbling for days." } } },
			{ QuestKind.BuyBarley, new[] { new[] { "{away} will go to {trader} for barley come morning.", "Good. I miss the smell of fresh bread." } } },
			{ QuestKind.BuySpice, new[] { new[] { "{away} will go to the Bog Witch for spice come morning.", "Better them than me. That swamp stinks." } } },
			{ QuestKind.BuyMistlandsSpice, new[] { new[] { "{away} will go to the Bog Witch for our spice come morning.", "At least they'll see the sky on the way." } } },
			{ QuestKind.BuyAshlandsSpice, new[] { new[] { "{away} will go to the Bog Witch for fiery spice come morning.", "As if it isn't hot enough here." } } },
			{ QuestKind.BuyDeepNorthSpice, new[] { new[] { "{away} will go to the Bog Witch for our spice come morning.", "I hope they shake the snow off first. She hates a wet floor." } } },
			{ QuestKind.BuyBait, new[] { new[] { "{away} will go to Haldor for bait come morning.", "Then there'll be fish for a good while." } } },
			{ QuestKind.BuySupplies, new[] { new[] { "{away} will go to {trader} for barley, carrots and honey come morning.", "I hope they don't eat the honey on the way home." } } },
			{ QuestKind.BuyDeeperPockets, new[] { new[] { "{away} will go back to Haldor for deeper pockets come morning.", "Nothing's ever enough for some folk." } } },
			{ QuestKind.KillEikthyr, new[] { new[] { "{away} will face Eikthyr at first light.", "Then we'll hear thunder over the meadow tomorrow." } } },
			{ QuestKind.FindBees, new[] { new[] { "{away} will go looking for wild bees come morning.", "Then we'll have mead by winter." } } },
			{ QuestKind.HuntGhosts, new[] { new[] { "{away} will go into the burial chambers after ghosts come morning.", "I won't sleep easy until they're back." } } },
			{ QuestKind.RaidFrostCaves, new[] { new[] { "{away} will go up into the frost caves come morning.", "Colder than the mountain itself, they say." } } },
			{ QuestKind.HuntGreylings, new[] { new[] { "{away} will go after greylings come morning.", "Good. The torches are burning low." } } },
			{ QuestKind.HuntGreydwarfs, new[] { new[] { "{away} will go after greydwarfs come morning.", "The forest is full of them. They won't have to look far." } } },
			{ QuestKind.RaidGreydwarfNests, new[] { new[] { "{away} will break greydwarf nests come morning.", "Good. Fewer greydwarfs at the fence." } } },
			{ QuestKind.HuntFenrings, new[] { new[] { "{away} will go after fenrings come morning.", "And stay out until the moon's up. I don't like it." } } },
			{ QuestKind.HuntGolems, new[] { new[] { "{away} will hunt a stone golem come morning.", "A mountain that walks. And they want to fight it." } } },
			{ QuestKind.HuntSeekers, new[] { new[] { "{away} will go into the mist after seekers come morning.", "I hope they come back with all their limbs." } } },
			{ QuestKind.RaidPutridHoles, new[] { new[] { "{away} will go down a putrid hole come morning.", "We'll smell them before we see them when they're back." } } },
			{ QuestKind.HuntLavaBlobs, new[] { new[] { "{away} will hunt lava blobs come morning.", "I'll have water ready for the burns." } } },
			{ QuestKind.HuntJotnar, new[] { new[] { "{away} will go after the jotnar come morning.", "Giants. As if the cold weren't enough." } } },
			{ QuestKind.HuntMoles, new[] { new[] { "{away} will hunt eyeless ones come morning.", "Better them than me. Those claws." } } },
			{ QuestKind.RaidInfestedMines, new[] { new[] { "{away} will go down an infested mine come morning.", "Into the Dvergr's old halls? Better them than me." } } },
			{ QuestKind.RaidCharredFortresses, new[] { new[] { "{away} will storm a charred fortress come morning.", "The Charred won't give up their coins easily." } } },
			{ QuestKind.RaidMorkhalla, new[] { new[] { "{away} will go into Mörkhalla come morning.", "Into the jotnar's hall? Brave or foolish, I can't tell." } } },
			{ QuestKind.HuntBears, new[] { new[] { "{away} will hunt bears come morning.", "Let's hope the bears don't hunt them first." } } },
			{ QuestKind.HuntViles, new[] { new[] { "{away} will hunt viles come morning.", "A bear was bad enough alive." } } },
			{ QuestKind.HuntAbominations, new[] { new[] { "{away} will hunt an abomination come morning.", "A tree that walks and hits back. Rather them than me." } } },
			{ QuestKind.HuntWrithans, new[] { new[] { "{away} will hunt writhans come morning.", "Those twisting things? I'd rather wade the swamp blind." } } },
			{ QuestKind.HuntGjall, new[] { new[] { "{away} will hunt a gjall come morning.", "I've seen one burn a whole hillside." } } },
			{ QuestKind.HuntElaking, new[] { new[] { "{away} will hunt the Elaking come morning.", "I've heard them howl in the dark. I'm staying here." } } },
			{ QuestKind.HuntBarka, new[] { new[] { "{away} will hunt a Barka come morning.", "Chopping a tree that fights back. Only in the north." } } },
			{ QuestKind.MineSoftTissue, new[] { new[] { "{away} will dig soft tissue come morning.", "From a giant's brain. I'm not sure I want to know." } } },
			{ QuestKind.BuyYmirFlesh, new[] { new[] { "{away} will go to Haldor for Ymir flesh come morning.", "I hope it doesn't smell like it sounds." } } },
			{ QuestKind.HuntSerpents, new[] { new[] { "{away} will sail after a bonemaw come morning.", "Out on the burning sea. I'd stay ashore." } } },
			{ QuestKind.RaidDeepNorthRuins, new[] { new[] { "{away} will raid the old ruins come morning.", "Digging up the ancestors. I hope they don't mind." } } },
			{ QuestKind.BlastGold, new[] { new[] { "{away} will blast a gammeltroll come morning.", "We'll hear it from here, I'd wager." } } },
			{ QuestKind.KillElder, new[] { new[] { "{away} will face the Elder at first light.", "Then the forest will be quieter for it." } } },
			{ QuestKind.KillBonemass, new[] { new[] { "{away} will face Bonemass at first light.", "Better them than me. The stink alone would drop me." } } },
			{ QuestKind.KillModer, new[] { new[] { "{away} will face Moder at first light.", "Then pray she stays on the ground." } } },
			{ QuestKind.KillYagluth, new[] { new[] { "{away} will face Yagluth at first light.", "The fulings' king? I'll have a mead waiting for them." } } },
			{ QuestKind.KillQueen, new[] { new[] { "{away} will face the Queen at first light.", "Down there, among all those seekers? Brave." } } },
			{ QuestKind.KillFader, new[] { new[] { "{away} will face Fader at first light.", "In all that ash and fire. I don't envy them." } } },
			{ QuestKind.GatherTar, new[] { new[] { "{away} will go to the tar pits at first light.", "They'll come back black from head to toe." } } },
			{ QuestKind.CollectSap, new[] { new[] { "{away} will go for sap at first light.", "Good. The refinery is always thirsty." } } },
			{ QuestKind.FetchHook, new[] { new[] { "{away} will fly up to the rock spires at first light.", "Better them than me. I get dizzy on the stairs." } } },
			{ QuestKind.None, new[] { new[] { "{away} will be off at first light.", "Then we'll have their work to do as well." }, new[] { "Come morning, {away} will be gone, {name}.", "Let's give them a good meal tonight." } } }
		};

		/// <summary>
		/// What a viking going on a quest waiting for the morning says to a player about it, by the quest - with the
		/// names of the others going, the lines naming them left out when it goes alone - and about any quest
		/// </summary>
		internal static readonly Dictionary<QuestKind, string[]> GoingAnswers = new Dictionary<QuestKind, string[]>
		{
			{ QuestKind.MineCopper, new[] { "I'm off mining copper at first light, {player}. We'll have bronze before long." } },
			{ QuestKind.MineTin, new[] { "I'm going down to the shore for tin in the morning, {player}." } },
			{ QuestKind.MineSilver, new[] { "I'm off up the mountain for silver at first light, {player}." } },
			{ QuestKind.RaidCrypts, new[] { "I go into the sunken crypts for iron at first light. Wish me luck, {player}." } },
			{ QuestKind.RaidBurialChambers, new[] { "I'm off to raid a burial chamber in the morning, {player}." } },
			{ QuestKind.HuntTrolls, new[] { "I'm going troll hunting in the morning, {player}. Troll hunting!" } },
			{ QuestKind.HuntGoblins, new[] { "I'm off to raid a fuling village at first light, {player}." } },
			{ QuestKind.SellTreasure, new[] { "I'm taking our treasure to {trader} in the morning, {player}." } },
			{ QuestKind.BuyCirclet, new[] { "I'm going to Haldor for a circlet at first light, {player}." } },
			{ QuestKind.BuyBelt, new[] { "I'm off to Haldor for a strength belt at first light, {player}." } },
			{ QuestKind.BuyWiderPockets, new[] { "I'm going to Haldor for wider pockets in the morning, {player}." } },
			{ QuestKind.BuyBarrelHoops, new[] { "I'm going to Haldor for barrel hoops in the morning, {player}. Our barrels won't mend themselves." } },
			{ QuestKind.BuyFireworks, new[] { "I'm going to Hildir for fireworks in the morning, {player}. We're celebrating!" } },
			{ QuestKind.TradeFood, new[] { "I'm going to {trader} to trade for food in the morning, {player}. Our chests are nearly bare." } },
			{ QuestKind.BuyBarley, new[] { "I'm going to {trader} for barley in the morning, {player}. Our fields take every grain we have." } },
			{ QuestKind.BuySpice, new[] { "I'm going to the Bog Witch for spice in the morning, {player}. No one else sells it." } },
			{ QuestKind.BuyMistlandsSpice, new[] { "I'm going to the Bog Witch in the morning, {player}. Our feasts need her spice." } },
			{ QuestKind.BuyAshlandsSpice, new[] { "I'm going to the Bog Witch for fiery spice in the morning, {player}. Our feasts need it." } },
			{ QuestKind.BuyDeepNorthSpice, new[] { "I'm going to the Bog Witch for spice in the morning, {player}. Nothing like it grows in the snow." } },
			{ QuestKind.BuyBait, new[] { "I'm going to Haldor for bait in the morning, {player}. We're nearly out." } },
			{ QuestKind.BuySupplies, new[] { "I'm going to {trader} for barley, carrots and honey in the morning, {player}. None of it grows here." } },
			{ QuestKind.BuyDeeperPockets, new[] { "I'm going back to Haldor for deeper pockets in the morning, {player}." } },
			{ QuestKind.KillEikthyr, new[] { "I go to face Eikthyr at first light, {player}. We need his antlers." } },
			{ QuestKind.FindBees, new[] { "I'm off to find wild bees in the morning, {player}." } },
			{ QuestKind.HuntGhosts, new[] { "I'm going after ghosts in the burial chambers at first light, {player}." } },
			{ QuestKind.RaidFrostCaves, new[] { "I'm off to raid the frost caves at first light, {player}." } },
			{ QuestKind.HuntGreylings, new[] { "I'm off to hunt greylings for resin at first light, {player}. The torches need it." } },
			{ QuestKind.HuntGreydwarfs, new[] { "I'm off into the forest after greydwarfs at first light, {player}. We need their resin." } },
			{ QuestKind.RaidGreydwarfNests, new[] { "I'm off to break greydwarf nests at first light, {player}. There are too many of them about." } },
			{ QuestKind.HuntFenrings, new[] { "I'm off up the mountain after fenrings in the morning, {player}." } },
			{ QuestKind.HuntGolems, new[] { "I'm going after a stone golem at first light, {player}. Wish me a strong arm." } },
			{ QuestKind.HuntSeekers, new[] { "I'm off into the mist after seekers in the morning, {player}." } },
			{ QuestKind.RaidPutridHoles, new[] { "I'm going down a putrid hole for molten cores at first light, {player}." } },
			{ QuestKind.HuntLavaBlobs, new[] { "I'm off to hunt lava blobs for sulfur in the morning, {player}." } },
			{ QuestKind.HuntJotnar, new[] { "I'm going after the jotnar at first light, {player}. The Hexen first." } },
			{ QuestKind.HuntMoles, new[] { "I'm off to hunt eyeless ones for their claws in the morning, {player}." } },
			{ QuestKind.RaidInfestedMines, new[] { "I'm going down an infested mine for the Dvergr's coins at first light, {player}." } },
			{ QuestKind.RaidCharredFortresses, new[] { "I'm off to storm a charred fortress at first light, {player}. Its chests are full of coins." } },
			{ QuestKind.RaidMorkhalla, new[] { "I'm going into Mörkhalla for its treasure at first light, {player}." } },
			{ QuestKind.HuntBears, new[] { "I'm off to hunt bears for their hides at first light, {player}." } },
			{ QuestKind.HuntViles, new[] { "I'm off to hunt viles on the plains at first light, {player}." } },
			{ QuestKind.HuntAbominations, new[] { "I'm off into the swamp after an abomination at first light, {player}." } },
			{ QuestKind.HuntWrithans, new[] { "I'm off into the swamp after writhans at first light, {player}." } },
			{ QuestKind.HuntGjall, new[] { "I'm off into the mist after a gjall at first light, {player}." } },
			{ QuestKind.HuntElaking, new[] { "I'm off to hunt the Elaking at first light, {player}." } },
			{ QuestKind.HuntBarka, new[] { "I'm off to hunt a Barka for its frozen branches at first light, {player}." } },
			{ QuestKind.MineSoftTissue, new[] { "I'm off into the mist to dig soft tissue at first light, {player}." } },
			{ QuestKind.BuyYmirFlesh, new[] { "I'm going to Haldor for Ymir flesh in the morning, {player}. Our forge needs it." } },
			{ QuestKind.HuntSerpents, new[] { "I'm sailing out after a bonemaw at first light, {player}." } },
			{ QuestKind.RaidDeepNorthRuins, new[] { "I'm off to raid the old ruins for molds at first light, {player}." } },
			{ QuestKind.BlastGold, new[] { "I'm off to blow a petrified gammeltroll apart for its gold at first light, {player}." } },
			{ QuestKind.KillElder, new[] { "I go to face the Elder at first light, {player}. My axe is sharp enough." } },
			{ QuestKind.KillBonemass, new[] { "I go to face Bonemass at first light, {player}. Wish us luck in the swamp." } },
			{ QuestKind.KillModer, new[] { "I go to face Moder at first light, {player}. I've packed every arrow I have." } },
			{ QuestKind.KillYagluth, new[] { "I go to face Yagluth at first light, {player}. We need his torn spirit for the wisps' fountain." } },
			{ QuestKind.KillQueen, new[] { "I go to face the Queen at first light, {player}. Under the mines, behind the sealed door." } },
			{ QuestKind.KillFader, new[] { "I go to face Fader at first light, {player}. We need his kindled ribs for the pyre." } },
			{ QuestKind.GatherTar, new[] { "I'm off to the tar pits at first light, {player}. We've no tar left." } },
			{ QuestKind.CollectSap, new[] { "I'm off to empty our sap extractors at first light, {player}." } },
			{ QuestKind.FetchHook, new[] { "I'm flying up to the rock spires at first light, {player}. We can't make a grappling hook without a hook." } },
			{ QuestKind.None, new[] { "I'm off at first light, {player}.", "{with} and I set out in the morning, {player}." } }
		};

		/// <summary>
		/// What a viking staying says to a player about a quest waiting for the morning, by the quest - with the names of
		/// those going - and about any quest
		/// </summary>
		internal static readonly Dictionary<QuestKind, string[]> StayingAnswers = new Dictionary<QuestKind, string[]>
		{
			{ QuestKind.MineCopper, new[] { "{away} will be off mining copper in the morning, {player}." } },
			{ QuestKind.MineTin, new[] { "{away} will go down to the shore after tin in the morning, {player}." } },
			{ QuestKind.MineSilver, new[] { "{away} will be off up the mountain for silver in the morning, {player}." } },
			{ QuestKind.RaidCrypts, new[] { "{away} will go into the sunken crypts for iron in the morning, {player}." } },
			{ QuestKind.RaidBurialChambers, new[] { "{away} will be raiding a burial chamber come morning, {player}." } },
			{ QuestKind.HuntTrolls, new[] { "{away} will go troll hunting at first light, {player}." } },
			{ QuestKind.HuntGoblins, new[] { "{away} will raid a fuling village in the morning, {player}." } },
			{ QuestKind.SellTreasure, new[] { "{away} will take our treasure to {trader} in the morning, {player}." } },
			{ QuestKind.BuyCirclet, new[] { "{away} will go to Haldor for a Dverger circlet in the morning, {player}." } },
			{ QuestKind.BuyBelt, new[] { "{away} will go to Haldor for a strength belt in the morning, {player}." } },
			{ QuestKind.BuyWiderPockets, new[] { "{away} will go to Haldor for wider pockets in the morning, {player}." } },
			{ QuestKind.BuyBarrelHoops, new[] { "{away} will go to Haldor for barrel hoops in the morning, {player}." } },
			{ QuestKind.BuyFireworks, new[] { "{away} will go to Hildir for fireworks in the morning, {player}." } },
			{ QuestKind.TradeFood, new[] { "{away} will go to {trader} to trade for food in the morning, {player}." } },
			{ QuestKind.BuyBarley, new[] { "{away} will go to {trader} for barley in the morning, {player}." } },
			{ QuestKind.BuySpice, new[] { "{away} will go to the Bog Witch for spice in the morning, {player}." } },
			{ QuestKind.BuyMistlandsSpice, new[] { "{away} will go to the Bog Witch for our feasts' spice in the morning, {player}." } },
			{ QuestKind.BuyAshlandsSpice, new[] { "{away} will go to the Bog Witch for fiery spice in the morning, {player}." } },
			{ QuestKind.BuyDeepNorthSpice, new[] { "{away} will leave the snow for the Bog Witch's spice in the morning, {player}." } },
			{ QuestKind.BuyBait, new[] { "{away} will go to Haldor for bait in the morning, {player}." } },
			{ QuestKind.BuySupplies, new[] { "{away} will go to {trader} for barley, carrots and honey in the morning, {player}." } },
			{ QuestKind.BuyDeeperPockets, new[] { "{away} will go back to Haldor for deeper pockets in the morning, {player}." } },
			{ QuestKind.KillEikthyr, new[] { "{away} will go to face Eikthyr in the morning, {player}. For his antlers." } },
			{ QuestKind.FindBees, new[] { "{away} will go looking for wild bees in the morning, {player}." } },
			{ QuestKind.HuntGhosts, new[] { "{away} will hunt ghosts in the burial chambers in the morning, {player}." } },
			{ QuestKind.RaidFrostCaves, new[] { "{away} will raid the frost caves in the morning, {player}." } },
			{ QuestKind.HuntGreylings, new[] { "{away} will hunt greylings for resin in the morning, {player}." } },
			{ QuestKind.HuntGreydwarfs, new[] { "{away} will hunt greydwarfs for resin in the morning, {player}." } },
			{ QuestKind.RaidGreydwarfNests, new[] { "{away} will break greydwarf nests in the morning, {player}." } },
			{ QuestKind.HuntFenrings, new[] { "{away} will go up the mountain after fenrings in the morning, {player}." } },
			{ QuestKind.HuntGolems, new[] { "{away} will hunt a stone golem in the morning, {player}." } },
			{ QuestKind.HuntSeekers, new[] { "{away} will go into the mist after seekers in the morning, {player}." } },
			{ QuestKind.RaidPutridHoles, new[] { "{away} will go down a putrid hole in the morning, {player}." } },
			{ QuestKind.HuntLavaBlobs, new[] { "{away} will hunt lava blobs for sulfur in the morning, {player}." } },
			{ QuestKind.HuntJotnar, new[] { "{away} will go after the jotnar in the morning, {player}." } },
			{ QuestKind.HuntMoles, new[] { "{away} will hunt eyeless ones in the morning, {player}." } },
			{ QuestKind.RaidInfestedMines, new[] { "{away} will go down an infested mine in the morning, {player}." } },
			{ QuestKind.RaidCharredFortresses, new[] { "{away} will storm a charred fortress in the morning, {player}." } },
			{ QuestKind.RaidMorkhalla, new[] { "{away} will go into Mörkhalla in the morning, {player}." } },
			{ QuestKind.HuntBears, new[] { "{away} will hunt bears in the morning, {player}." } },
			{ QuestKind.HuntViles, new[] { "{away} will hunt viles in the morning, {player}." } },
			{ QuestKind.HuntAbominations, new[] { "{away} will hunt an abomination in the morning, {player}." } },
			{ QuestKind.HuntWrithans, new[] { "{away} will hunt writhans in the morning, {player}." } },
			{ QuestKind.HuntGjall, new[] { "{away} will hunt a gjall in the morning, {player}." } },
			{ QuestKind.HuntElaking, new[] { "{away} will hunt the Elaking in the morning, {player}." } },
			{ QuestKind.HuntBarka, new[] { "{away} will hunt a Barka in the morning, {player}." } },
			{ QuestKind.MineSoftTissue, new[] { "{away} will dig soft tissue in the morning, {player}." } },
			{ QuestKind.BuyYmirFlesh, new[] { "{away} will go to Haldor for Ymir flesh in the morning, {player}." } },
			{ QuestKind.HuntSerpents, new[] { "{away} will sail out after a bonemaw in the morning, {player}." } },
			{ QuestKind.RaidDeepNorthRuins, new[] { "{away} will raid the old ruins in the morning, {player}." } },
			{ QuestKind.BlastGold, new[] { "{away} will blast a gammeltroll for its gold in the morning, {player}." } },
			{ QuestKind.KillElder, new[] { "{away} will go to face the Elder in the morning, {player}." } },
			{ QuestKind.KillBonemass, new[] { "{away} will go to face Bonemass in the morning, {player}." } },
			{ QuestKind.KillModer, new[] { "{away} will go to face Moder in the morning, {player}." } },
			{ QuestKind.KillYagluth, new[] { "{away} will go to face Yagluth in the morning, {player}. For the wisps' fountain." } },
			{ QuestKind.KillQueen, new[] { "{away} will go to face the Queen in the morning, {player}." } },
			{ QuestKind.KillFader, new[] { "{away} will go to face Fader in the morning, {player}. For the pyre." } },
			{ QuestKind.GatherTar, new[] { "{away} will go for tar at the pits in the morning, {player}." } },
			{ QuestKind.CollectSap, new[] { "{away} will go for sap in the morning, {player}." } },
			{ QuestKind.FetchHook, new[] { "{away} will fly up to the rock spires for a hook in the morning, {player}." } },
			{ QuestKind.None, new[] { "{away} will be off at first light, {player}.", "{away} will be away on a quest come morning, {player}." } }
		};

		/// <summary>
		/// What one of the vikings setting out on a quest with no lines of its own says as they go - with roughly when
		/// they'll be back
		/// </summary>
		internal static readonly string[] DepartureLines =
		{
			"We're off! Expect us back {when}.",
			"Keep the fire going - we'll be back {when}.",
			"Don't wait up. We should be home {when}.",
			"Right, we're away. Back {when}, if the gods allow.",
			"Off we go. Look for us {when}."
		};

		/// <summary>
		/// What one of the vikings setting out on a quest says as they go, by the quest, naming where they're going - with
		/// roughly when they'll be back
		/// </summary>
		internal static readonly Dictionary<QuestKind, string[]> QuestDepartures = new Dictionary<QuestKind, string[]>
		{
			{ QuestKind.Hunt, new[] { "We're off hunting. Back {when}, with meat if the gods allow." } },
			{ QuestKind.Forage, new[] { "We're off foraging. Look for us {when}." } },
			{ QuestKind.ChopTrees, new[] { "We're off to fell some trees. Back {when}, with wood." } },
			{ QuestKind.MineStone, new[] { "We're off to fetch stone. Back {when}." } },
			{ QuestKind.MineCopper, new[] { "We're off after copper! Expect us back {when}." } },
			{ QuestKind.MineTin, new[] { "Down to the shore for tin. Back {when}." } },
			{ QuestKind.MineSilver, new[] { "Up the mountain for silver! Look for us {when}." } },
			{ QuestKind.RaidCrypts, new[] { "Into the sunken crypts for iron. Back {when}, if the draugr allow." } },
			{ QuestKind.RaidBurialChambers, new[] { "Off to raid a burial chamber. Back {when}." } },
			{ QuestKind.HuntTrolls, new[] { "Troll hunting! We'll be back {when}." } },
			{ QuestKind.HuntGoblins, new[] { "We're off to raid the fulings. Back {when}, with black metal." } },
			{ QuestKind.SellTreasure, new[] { "We're taking our treasure to {trader}. Back {when}." } },
			{ QuestKind.BuyCirclet, new[] { "Off to Haldor for a circlet. Back {when}." } },
			{ QuestKind.BuyBelt, new[] { "Off to Haldor for a strength belt. Back {when}." } },
			{ QuestKind.BuyWiderPockets, new[] { "Off to Haldor for wider pockets. Back {when}." } },
			{ QuestKind.BuyDeeperPockets, new[] { "Back to Haldor for deeper pockets. Home {when}." } },
			{ QuestKind.BuyBarrelHoops, new[] { "Off to Haldor for barrel hoops. Back {when}." } },
			{ QuestKind.BuyFireworks, new[] { "Off to Hildir for fireworks! Back {when}." } },
			{ QuestKind.TradeFood, new[] { "We're off to {trader} to trade for food. Back {when}." } },
			{ QuestKind.BuyBarley, new[] { "We're off to {trader} to buy barley. Back {when}." } },
			{ QuestKind.BuySpice, new[] { "We're off to the Bog Witch for spice. Back {when}." } },
			{ QuestKind.BuyMistlandsSpice, new[] { "We're off to the Bog Witch for the feasts' spice. Back {when}." } },
			{ QuestKind.BuyAshlandsSpice, new[] { "We're off to the Bog Witch for fiery spice. Back {when}." } },
			{ QuestKind.BuyDeepNorthSpice, new[] { "We're off to the Bog Witch for gourd spice. Back {when}." } },
			{ QuestKind.BuyBait, new[] { "Off to Haldor for bait. Back {when}." } },
			{ QuestKind.BuySupplies, new[] { "We're off to {trader} for barley, carrots and honey. Back {when}." } },
			{ QuestKind.SellExcess, new[] { "We're off to sell what we can spare. Back {when}." } },
			{ QuestKind.KillEikthyr, new[] { "We go to face Eikthyr! Expect us back {when}." } },
			{ QuestKind.FindBees, new[] { "We're off to find wild bees. Back {when}, stung or not." } },
			{ QuestKind.HuntGhosts, new[] { "We're off to hunt ghosts. Back {when}, if they let us." } },
			{ QuestKind.RaidFrostCaves, new[] { "Up to the frost caves! Look for us {when}." } },
			{ QuestKind.HuntGreylings, new[] { "We're off after greylings for resin. Back {when}." } },
			{ QuestKind.HuntGreydwarfs, new[] { "Into the forest after greydwarfs. Back {when}." } },
			{ QuestKind.RaidGreydwarfNests, new[] { "We're off to break greydwarf nests. Back {when}." } },
			{ QuestKind.HuntFenrings, new[] { "Up the mountain after fenrings. Look for us {when}." } },
			{ QuestKind.HuntGolems, new[] { "We're off after a stone golem. Back {when}." } },
			{ QuestKind.HuntSeekers, new[] { "Into the mist after seekers. Back {when}." } },
			{ QuestKind.RaidPutridHoles, new[] { "We're off down a putrid hole. Back {when}, smelling of it." } },
			{ QuestKind.HuntLavaBlobs, new[] { "We're off after lava blobs for sulfur. Back {when}." } },
			{ QuestKind.HuntJotnar, new[] { "We're off after the jotnar! Back {when}, if the gods allow." } },
			{ QuestKind.HuntMoles, new[] { "We're off after the eyeless ones. Back {when}." } },
			{ QuestKind.RaidInfestedMines, new[] { "Down an infested mine we go. Back {when}." } },
			{ QuestKind.RaidCharredFortresses, new[] { "We're off to storm a charred fortress! Look for us {when}." } },
			{ QuestKind.RaidMorkhalla, new[] { "Into Mörkhalla! Expect us back {when}." } },
			{ QuestKind.HuntBears, new[] { "We're off bear hunting. Back {when}." } },
			{ QuestKind.HuntViles, new[] { "We're off after the viles. Back {when}." } },
			{ QuestKind.HuntAbominations, new[] { "Into the swamp after an abomination. Back {when}." } },
			{ QuestKind.HuntWrithans, new[] { "Into the swamp after writhans. Back {when}." } },
			{ QuestKind.HuntGjall, new[] { "We're off after a gjall. Back {when}." } },
			{ QuestKind.HuntElaking, new[] { "We're off after the Elaking. Back {when}." } },
			{ QuestKind.HuntBarka, new[] { "We're off after a Barka. Back {when}." } },
			{ QuestKind.MineSoftTissue, new[] { "Into the mist for soft tissue. Back {when}." } },
			{ QuestKind.BuyYmirFlesh, new[] { "Off to Haldor for Ymir flesh. Back {when}." } },
			{ QuestKind.HuntSerpents, new[] { "We sail after a bonemaw! Look for us {when}." } },
			{ QuestKind.RaidDeepNorthRuins, new[] { "We're off to dig in the old ruins. Back {when}." } },
			{ QuestKind.BlastGold, new[] { "We're off to blast a gammeltroll. Back {when}, if we don't bury ourselves." } },
			{ QuestKind.KillElder, new[] { "We go to face the Elder! Expect us back {when}." } },
			{ QuestKind.KillBonemass, new[] { "We go to face Bonemass! Back {when}, if the gods allow." } },
			{ QuestKind.KillModer, new[] { "We go to face Moder! Look for us {when}." } },
			{ QuestKind.KillYagluth, new[] { "We go to face Yagluth! Expect us back {when}." } },
			{ QuestKind.KillQueen, new[] { "We go down to face the Queen! Back {when}." } },
			{ QuestKind.KillFader, new[] { "We go to face Fader! Back {when}, if the gods allow." } },
			{ QuestKind.GatherTar, new[] { "We're off to the tar pits. Back {when}, black from head to toe." } },
			{ QuestKind.CollectSap, new[] { "We're off to empty the sap extractors. Back {when}." } },
			{ QuestKind.FetchHook, new[] { "I'm off to the rock spires for a hook. Back {when}, if I don't look down." } }
		};

		/// <summary>
		/// What the one at the helm of a quest's boat setting out says to a player who comes aboard, who rides along to the
		/// far shore, and as it comes ashore there with the player near, before the quest's vikings walk off on it
		/// </summary>
		internal static readonly string[] RideAlongLines =
		{
			"Coming with us, {player}? We'll put you ashore on the far side.",
			"Along for the crossing, {player}? We land on the far shore.",
			"A passenger! Sit tight, {player} - we're bound for the far shore."
		};
		internal static readonly string[] RideFarewellLines =
		{
			"This is where we leave you, {player}. Safe travels!",
			"Thanks for the company, {player}. We go on from here.",
			"Our quest goes on from here, {player}. Farewell!"
		};

		/// <summary>
		/// The talks of two vikings at home about a quest that's out, by the quest - with the names of those out on it -
		/// and the talks about any quest
		/// </summary>
		internal static readonly Dictionary<QuestKind, string[][]> AwayTalks = new Dictionary<QuestKind, string[][]>
		{
			{ QuestKind.MineCopper, new[] { new[] { "Think {away} found the copper yet?", "If anyone can find it, it's them." }, new[] { "Quiet without {away} banging on rocks.", "Enjoy it. There'll be ore to smelt soon enough." } } },
			{ QuestKind.MineTin, new[] { new[] { "{away} went down to the shore after tin.", "Tin's easy to find. It's the trolls by the water that worry me." }, new[] { "Bronze needs tin, {name}.", "And {away} went to fetch it." } } },
			{ QuestKind.MineSilver, new[] { new[] { "{away} went up the mountain for silver.", "Wolves and drakes up there. I hope they took a cloak." }, new[] { "Silver's buried deep, {name}.", "Then let's hope {away} dug deep." } } },
			{ QuestKind.RaidCrypts, new[] { new[] { "{away} went into the sunken crypts.", "The swamp swallows the careless.", "Then let's hope they were careful." }, new[] { "I hate thinking of {away} down in those crypts.", "Iron doesn't fetch itself, {name}." } } },
			{ QuestKind.RaidBurialChambers, new[] { new[] { "{away} went into a burial chamber.", "Skeletons and ghosts. Better them than me." }, new[] { "Think {away} will bring back amber?", "If the dead left any." } } },
			{ QuestKind.HuntTrolls, new[] { new[] { "{away} went after a troll.", "A troll? On purpose?", "Its hide makes good armor, they said." }, new[] { "Do you hear that crashing in the forest, {name}?", "That'll be {away} and the troll. I hope." } } },
			{ QuestKind.HuntGoblins, new[] { new[] { "{away} went to raid the fulings.", "Brave. Or mad.", "Out on the Plains it's the same thing." }, new[] { "Black metal, they said. Worth the fulings' spears, I hope.", "We'll know soon enough." } } },
			{ QuestKind.SellTreasure, new[] { new[] { "{away} took our amber to {trader}.", "I hope they come back with coins and not some trinket or other." }, new[] { "{trader} drives a hard bargain.", "{away} can haggle with the best of them." } } },
			{ QuestKind.BuyCirclet, new[] { new[] { "{away} went to Haldor for a Dverger circlet.", "No more torches in the dark, then." }, new[] { "A circlet costs a fortune, {name}.", "A fortune well spent, if it keeps the dark away." } } },
			{ QuestKind.BuyBelt, new[] { new[] { "{away} went to Haldor for a strength belt.", "Good. Someone has to carry all this wood." }, new[] { "All those coins for a belt, {name}?", "Megingjord isn't just any belt. Wait until you see what it lifts." } } },
			{ QuestKind.BuyWiderPockets, new[] { new[] { "{away} went to Haldor for wider pockets.", "Haldor sells pockets?", "For enough coin, Haldor sells anything." }, new[] { "Who pays good coin for pockets, {name}?", "Anyone who's had to leave loot behind." } } },
			{ QuestKind.BuyBarrelHoops, new[] { new[] { "{away} went to Haldor for barrel hoops.", "About time. There are staves all over the village." }, new[] { "Coins for hoops, {name}?", "Better than the barrels lying in pieces." } } },
			{ QuestKind.BuyFireworks, new[] { new[] { "{away} went to Hildir for fireworks.", "I hope they don't set them off on the way home." }, new[] { "All those coins on fireworks, {name}?", "Once a season. We've earned it." } } },
			{ QuestKind.TradeFood, new[] { new[] { "{away} went to {trader} to trade for food.", "I hope they don't come back with only turnips." }, new[] { "Trading our goods for food, {name}?", "Better than going hungry." } } },
			{ QuestKind.BuyBarley, new[] { new[] { "{away} went to {trader} for barley.", "Then the mills can turn again." }, new[] { "Coins for barley, {name}?", "Better than sowing every grain and baking none." } } },
			{ QuestKind.BuySpice, new[] { new[] { "{away} went to the Bog Witch for spice.", "I hope they looked before they sniffed." }, new[] { "All those coins on spice, {name}?", "You've never had a feast without it." } } },
			{ QuestKind.BuyMistlandsSpice, new[] { new[] { "{away} went to the Bog Witch for spice.", "Then seeker will taste of something again." } } },
			{ QuestKind.BuyAshlandsSpice, new[] { new[] { "{away} went to the Bog Witch for fiery spice.", "Then our mouths will burn as much as our boots." } } },
			{ QuestKind.BuyDeepNorthSpice, new[] { new[] { "{away} went to the Bog Witch for our spice.", "All that way, and they'll complain of the warmth." } } },
			{ QuestKind.BuyBait, new[] { new[] { "{away} went to Haldor for bait.", "I hope they counted it before they paid." } } },
			{ QuestKind.BuySupplies, new[] { new[] { "{away} went to {trader} for barley, carrots and honey.", "I haven't seen a carrot in days." } } },
			{ QuestKind.BuyDeeperPockets, new[] { new[] { "{away} went back to Haldor for deeper pockets.", "Weren't the wider ones enough?", "Nothing's ever enough for {away}." }, new[] { "All our coins for deeper pockets, {name}.", "Deep enough to lose a hammer in, I hope." } } },
			{ QuestKind.KillEikthyr, new[] { new[] { "{away} went to face Eikthyr.", "The stag? For his antlers?", "For a pickaxe, they said." }, new[] { "Thunder over the meadow, {name}. Hear it?", "That'll be {away} and the stag." } } },
			{ QuestKind.FindBees, new[] { new[] { "{away} went looking for wild bees.", "I hope they bring back more honey than stings." }, new[] { "Wild hives are hard to find, {name}.", "Follow the buzzing, they said." } } },
			{ QuestKind.HuntGhosts, new[] { new[] { "{away} went into a burial chamber after ghosts.", "On purpose?", "Ectoplasm, they said. For silvering blades." }, new[] { "How do you kill something that's already dead, {name}?", "Ask {away} when they get back." } } },
			{ QuestKind.RaidFrostCaves, new[] { new[] { "{away} went up into the frost caves.", "Cultists and wolves in the dark. I hope they took a torch." }, new[] { "The frost caves are colder than the mountain itself, {name}.", "Then let's hope {away} wrapped up warm." } } },
			{ QuestKind.HuntGreylings, new[] { new[] { "{away} went after greylings for resin.", "Better than sitting in the dark." }, new[] { "How much trouble can a greyling be, {name}?", "Ask {away} when they're back." } } },
			{ QuestKind.HuntGreydwarfs, new[] { new[] { "{away} went into the forest after greydwarfs.", "For resin, they said. And their eyes." }, new[] { "Greydwarfs never come alone, {name}.", "Neither did {away}." } } },
			{ QuestKind.RaidGreydwarfNests, new[] { new[] { "{away} went to break greydwarf nests.", "Good. There were too many of them about." }, new[] { "A nest keeps spitting greydwarfs until it's broken, {name}.", "Then I hope {away} swings hard." } } },
			{ QuestKind.HuntFenrings, new[] { new[] { "{away} went up the mountain after fenrings.", "At night? Under the moon?", "That's when they come out." }, new[] { "Hear that howling, {name}?", "I hope it's the fenrings and not {away}." } } },
			{ QuestKind.HuntGolems, new[] { new[] { "{away} went after a stone golem.", "A golem? With what, a hammer?", "A big one, I hope." }, new[] { "The mountain shook just now, {name}.", "That'll be {away} and the golem." } } },
			{ QuestKind.HuntSeekers, new[] { new[] { "{away} went into the mist after seekers.", "Those things with too many legs?", "And mandibles, they said." }, new[] { "Can you see anything in that mist, {name}?", "No. I hope {away} can." } } },
			{ QuestKind.RaidPutridHoles, new[] { new[] { "{away} went down a putrid hole.", "With a Morgen in it?", "For molten cores, they said." }, new[] { "I can smell the Ashlands from here, {name}.", "Wait until {away} gets back." } } },
			{ QuestKind.HuntLavaBlobs, new[] { new[] { "{away} went after lava blobs for sulfur.", "They burst, you know.", "They know." }, new[] { "Sulfur stinks, {name}.", "Then the chests will stink when {away} is back." } } },
			{ QuestKind.HuntJotnar, new[] { new[] { "{away} went after the jotnar.", "The giants of the north?", "And their witches, the Hexen." }, new[] { "Nornathread, {name}. Spun by the Hexen themselves.", "And {away} means to take it from them." } } },
			{ QuestKind.HuntMoles, new[] { new[] { "{away} went after the eyeless ones.", "For their claws, they said." }, new[] { "How does something with no eyes find you, {name}?", "Ask {away}. They'll know by now." } } },
			{ QuestKind.RaidInfestedMines, new[] { new[] { "{away} went down an infested mine.", "Where the seekers breed?", "For the Dvergr's coins, they said." }, new[] { "I keep thinking of those ticks, {name}.", "Then stop. {away} can look after themselves." } } },
			{ QuestKind.RaidCharredFortresses, new[] { new[] { "{away} went to storm a charred fortress.", "With its ballistas on the walls?", "And its mages behind them." }, new[] { "A fortress full of Charred, {name}.", "And {away} went anyway. For its coins." } } },
			{ QuestKind.RaidMorkhalla, new[] { new[] { "{away} went into Mörkhalla.", "The jotnar's hall?", "For its gemstones, they said." }, new[] { "Do you think the jotnar count their treasure, {name}?", "I hope not, for {away}'s sake." } } },
			{ QuestKind.HuntBears, new[] { new[] { "{away} went after the bears.", "For their hides, they said." }, new[] { "Have you ever seen a bear stand up, {name}?", "Taller than a door. {away} had better be quick." } } },
			{ QuestKind.HuntViles, new[] { new[] { "{away} went out after the viles.", "Dead bears, walking the plains. I'll never get used to it." }, new[] { "What does a vile want, {name}?", "Nothing good. Ask {away} when they're back." } } },
			{ QuestKind.HuntAbominations, new[] { new[] { "{away} went after an abomination.", "For its roots and guck, they said." }, new[] { "Can you even kill something made of roots, {name}?", "{away} will find out." } } },
			{ QuestKind.HuntWrithans, new[] { new[] { "{away} went after the writhans.", "For their roots, they said." }, new[] { "Have you seen a writhan move, {name}?", "Once. It's like watching a knot untie itself." } } },
			{ QuestKind.HuntGjall, new[] { new[] { "{away} went after a gjall.", "For its bile, they said." }, new[] { "Can you hear a gjall from here, {name}?", "No. And I hope {away} can't either." } } },
			{ QuestKind.HuntElaking, new[] { new[] { "{away} went after the Elaking.", "For their hair, they said." }, new[] { "Do the Elaking ever sleep, {name}?", "Not when someone's hunting them." } } },
			{ QuestKind.HuntBarka, new[] { new[] { "{away} went after a Barka.", "For its frozen branches, they said." }, new[] { "How do you fell a tree that walks, {name}?", "Ask {away} when they're back." } } },
			{ QuestKind.MineSoftTissue, new[] { new[] { "{away} went into the mist for soft tissue.", "The giants' brains still fizz, they say." }, new[] { "Do you think the giants remember anything, {name}?", "If they do, I hope it isn't {away}." } } },
			{ QuestKind.BuyYmirFlesh, new[] { new[] { "{away} went to Haldor for Ymir flesh.", "For the forge, they said." }, new[] { "Coins for a giant's flesh, {name}?", "Better than hunting the giant." } } },
			{ QuestKind.HuntSerpents, new[] { new[] { "{away} sailed out after a bonemaw.", "For its teeth, they said." }, new[] { "How big is a bonemaw, {name}?", "Bigger than the boat {away} took, I'd guess." } } },
			{ QuestKind.RaidDeepNorthRuins, new[] { new[] { "{away} went digging in the old ruins.", "For molds, they said." }, new[] { "Who do you think buried those chests, {name}?", "Whoever it was, {away} is digging them up now." } } },
			{ QuestKind.BlastGold, new[] { new[] { "{away} took the ember charges out to the gammeltrolls.", "For the gold in them, they said." }, new[] { "Did you hear that rumble, {name}?", "That'll be {away} at the gammeltrolls." } } },
			{ QuestKind.KillElder, new[] { new[] { "{away} went to face the Elder.", "The great tree himself?", "With sharp axes and plenty of fire." }, new[] { "Smell that, {name}? Smoke from the forest.", "That'll be {away} at the Elder." } } },
			{ QuestKind.KillBonemass, new[] { new[] { "{away} went to face Bonemass.", "In the swamp?", "Where else? Nobody would have him any nearer." }, new[] { "I hope {away} took enough poison mead, {name}.", "They took all we had." } } },
			{ QuestKind.KillModer, new[] { new[] { "{away} went up the mountain to face Moder.", "The dragon herself?", "In all that snow, too." }, new[] { "Is it colder today, {name}?", "That'll be Moder's breath. {away} must have found her." } } },
			{ QuestKind.KillYagluth, new[] { new[] { "{away} went to face Yagluth.", "The fulings' king?", "What's left of him." }, new[] { "Fire on the horizon, {name}. See it?", "That'll be {away} and Yagluth." } } },
			{ QuestKind.KillQueen, new[] { new[] { "{away} went down to face the Queen.", "Under the mines? In the dark?", "They took plenty of torches." }, new[] { "I keep thinking of {away} down in the dark, {name}.", "Then think of them coming back up." } } },
			{ QuestKind.KillFader, new[] { new[] { "{away} went to face Fader.", "In the Ashlands?", "Where else would you keep a fire dragon?" }, new[] { "The sky's red to the south, {name}.", "That'll be {away} and Fader." } } },
			{ QuestKind.GatherTar, new[] { new[] { "{away} went to the tar pits.", "With the growths about?", "And every bucket we have." }, new[] { "Can you smell tar, {name}?", "That'll be {away} coming home, I hope." } } },
			{ QuestKind.CollectSap, new[] { new[] { "{away} went out for sap.", "To the ancient roots? Is there any left in them?", "It grows back, if you're patient." }, new[] { "Have you ever tasted sap, {name}?", "Once. {away} dared me." } } },
			{ QuestKind.FetchHook, new[] { new[] { "{away} flew up to the rock spires for a hook.", "Who keeps a hook up there?", "Someone who can climb." }, new[] { "Would you fly up to a spire, {name}?", "Ask me when {away} is back in one piece." } } },
			{ QuestKind.None, new[] { new[] { "Any word from {away}?", "Not yet. They'll be back {when}." }, new[] { "It's quiet without {away}, {name}.", "Too quiet. I'll be glad when they're back." } } }
		};

		/// <summary>
		/// What a viking at home says to a player about a quest that's out, by the quest - with the names of those out on
		/// it - and about any quest
		/// </summary>
		internal static readonly Dictionary<QuestKind, string[]> AwayAnswers = new Dictionary<QuestKind, string[]>
		{
			{ QuestKind.MineCopper, new[] { "{away} went mining copper, {player}. We'll have bronze before long." } },
			{ QuestKind.MineTin, new[] { "{away} went down to the shore after tin, {player}." } },
			{ QuestKind.MineSilver, new[] { "{away} went up the mountain for silver, {player}." } },
			{ QuestKind.RaidCrypts, new[] { "{away} went into the sunken crypts for iron. Pray for them, {player}." } },
			{ QuestKind.RaidBurialChambers, new[] { "{away} went raiding a burial chamber, {player}." } },
			{ QuestKind.HuntTrolls, new[] { "{away} went troll hunting. Troll hunting, {player}!" } },
			{ QuestKind.HuntGoblins, new[] { "{away} went to raid a fuling village, {player}." } },
			{ QuestKind.SellTreasure, new[] { "{away} took our treasure to {trader}, {player}." } },
			{ QuestKind.BuyCirclet, new[] { "{away} went to buy a circlet from Haldor, {player}." } },
			{ QuestKind.BuyBelt, new[] { "{away} went to buy a strength belt from Haldor, {player}." } },
			{ QuestKind.BuyWiderPockets, new[] { "{away} went to Haldor for wider pockets, {player}. Room for a little more loot." } },
			{ QuestKind.BuyBarrelHoops, new[] { "{away} went to Haldor for barrel hoops, {player}. Our barrels need them." } },
			{ QuestKind.BuyFireworks, new[] { "{away} went to Hildir for fireworks, {player}. You'll see them soon enough." } },
			{ QuestKind.TradeFood, new[] { "{away} went to {trader} to trade for food, {player}. The chests were nearly bare." } },
			{ QuestKind.BuyBarley, new[] { "{away} went to {trader} for barley, {player}. The fields took all we had." } },
			{ QuestKind.BuySpice, new[] { "{away} went to the Bog Witch for spice, {player}. I hope they mind the leeches." } },
			{ QuestKind.BuyMistlandsSpice, new[] { "{away} went to the Bog Witch, {player}. Our feasts were short of her spice." } },
			{ QuestKind.BuyAshlandsSpice, new[] { "{away} went to the Bog Witch for fiery spice, {player}. Our feasts were short of it." } },
			{ QuestKind.BuyDeepNorthSpice, new[] { "{away} went to the Bog Witch for gourd spice, {player}. Our feasts were short of it." } },
			{ QuestKind.BuyBait, new[] { "{away} went to Haldor for bait, {player}. No bait, no fish." } },
			{ QuestKind.BuySupplies, new[] { "{away} went to {trader} for barley, carrots and honey, {player}. The mist grows none of it." } },
			{ QuestKind.BuyDeeperPockets, new[] { "{away} went to Haldor for deeper pockets, {player}. Wider ones weren't enough." } },
			{ QuestKind.KillEikthyr, new[] { "{away} went to face Eikthyr, {player}. For his antlers." } },
			{ QuestKind.FindBees, new[] { "{away} went looking for wild bees, {player}." } },
			{ QuestKind.HuntGhosts, new[] { "{away} went hunting ghosts in the burial chambers, {player}. We need their ectoplasm." } },
			{ QuestKind.RaidFrostCaves, new[] { "{away} went raiding the frost caves, {player}. Up past the snow line." } },
			{ QuestKind.HuntGreylings, new[] { "{away} went hunting greylings for resin, {player}. For the torches." } },
			{ QuestKind.HuntGreydwarfs, new[] { "{away} went into the forest after greydwarfs, {player}. The torches need their resin." } },
			{ QuestKind.RaidGreydwarfNests, new[] { "{away} went to break greydwarf nests, {player}. There were too many of them about." } },
			{ QuestKind.HuntFenrings, new[] { "{away} went up the mountain after fenrings, {player}." } },
			{ QuestKind.HuntGolems, new[] { "{away} went after a stone golem, {player}. A walking mountain." } },
			{ QuestKind.HuntSeekers, new[] { "{away} went into the mist after seekers, {player}." } },
			{ QuestKind.RaidPutridHoles, new[] { "{away} went down a putrid hole for molten cores, {player}." } },
			{ QuestKind.HuntLavaBlobs, new[] { "{away} went hunting lava blobs for sulfur, {player}." } },
			{ QuestKind.HuntJotnar, new[] { "{away} went after the jotnar, {player}. For the Hexen's Nornathread." } },
			{ QuestKind.HuntMoles, new[] { "{away} went hunting eyeless ones, {player}. For their long claws." } },
			{ QuestKind.RaidInfestedMines, new[] { "{away} went down an infested mine for coins, {player}." } },
			{ QuestKind.RaidCharredFortresses, new[] { "{away} went to storm a charred fortress, {player}. For the coins in its chests." } },
			{ QuestKind.RaidMorkhalla, new[] { "{away} went into Mörkhalla, {player}. For the treasure the jotnar keep." } },
			{ QuestKind.HuntBears, new[] { "{away} went hunting bears in the forest, {player}. For their hides and paws." } },
			{ QuestKind.HuntViles, new[] { "{away} went hunting viles on the plains, {player}. For their hides and ribs." } },
			{ QuestKind.HuntAbominations, new[] { "{away} went into the swamp after an abomination, {player}. For its roots." } },
			{ QuestKind.HuntWrithans, new[] { "{away} went into the swamp hunting writhans, {player}. For their roots." } },
			{ QuestKind.HuntGjall, new[] { "{away} went into the mist hunting a gjall, {player}. For its bilebag." } },
			{ QuestKind.HuntElaking, new[] { "{away} went hunting the Elaking, {player}. For their hair." } },
			{ QuestKind.HuntBarka, new[] { "{away} went hunting a Barka, {player}. For its frozen branches." } },
			{ QuestKind.MineSoftTissue, new[] { "{away} went into the mist to dig soft tissue, {player}. For the eitr refinery." } },
			{ QuestKind.BuyYmirFlesh, new[] { "{away} went to Haldor for Ymir flesh, {player}. Our forge needs it." } },
			{ QuestKind.HuntSerpents, new[] { "{away} sailed out on the Ashlands sea after a bonemaw, {player}. For its teeth." } },
			{ QuestKind.RaidDeepNorthRuins, new[] { "{away} went to raid the old ruins of the north, {player}. For molds for the forge." } },
			{ QuestKind.BlastGold, new[] { "{away} went to blast a petrified gammeltroll with ember charges, {player}. For its gold." } },
			{ QuestKind.KillElder, new[] { "{away} went to face the Elder, {player}." } },
			{ QuestKind.KillBonemass, new[] { "{away} went to face Bonemass in the swamp, {player}." } },
			{ QuestKind.KillModer, new[] { "{away} went up the mountain to face Moder, {player}." } },
			{ QuestKind.KillYagluth, new[] { "{away} went to face Yagluth, {player}. For the wisps' fountain." } },
			{ QuestKind.KillQueen, new[] { "{away} went down under the mines to face the Queen, {player}." } },
			{ QuestKind.KillFader, new[] { "{away} went to face Fader in the Ashlands, {player}. For the pyre." } },
			{ QuestKind.GatherTar, new[] { "{away} went to gather tar at the pits, {player}." } },
			{ QuestKind.CollectSap, new[] { "{away} went to empty our sap extractors, {player}. For the eitr refinery." } },
			{ QuestKind.FetchHook, new[] { "{away} flew up to the rock spires, {player}. We need a hook for a grappling hook." } },
			{ QuestKind.None, new[] { "{away} went out on a quest, {player}. Back {when}, they said.", "We're short-handed until {away} gets back, {player}." } }
		};

		/// <summary>
		/// The talks a viking who went on a quest starts about it once it's back, by the quest - with the names of the
		/// others who went, for the talks that name them - and about any quest
		/// </summary>
		internal static readonly Dictionary<QuestKind, string[][]> BackTalks = new Dictionary<QuestKind, string[][]>
		{
			{ QuestKind.MineCopper, new[] { new[] { "{with} and I dug enough copper for a dozen axes.", "Then the smelter's busy tonight." }, new[] { "My arms ache from all that digging, {name}.", "Copper doesn't come out of the rock on its own." } } },
			{ QuestKind.MineTin, new[] { new[] { "Tin from the shore, {name}. {with} carried more than I did.", "Then the bronze can start." }, new[] { "The tin was right by the water.", "And the trolls?", "We didn't stay to ask." } } },
			{ QuestKind.MineSilver, new[] { new[] { "The mountain was cold, {name}. Ask {with} - we nearly froze.", "But you brought silver?", "We brought silver." }, new[] { "I never want to see another drake.", "Then I hope you dug enough silver." } } },
			{ QuestKind.RaidCrypts, new[] { new[] { "The crypts stank, {name}. {with} and I won't forget it.", "Did you get the iron?", "Every scrap we could carry." }, new[] { "The draugr down there don't stay down.", "Then why go back?", "Iron, {name}. Always iron." } } },
			{ QuestKind.RaidBurialChambers, new[] { new[] { "Skeletons everywhere, {name}. {with} smashed most of them.", "Any treasure?", "Amber, bones and dust." }, new[] { "It was so dark in there, {name}.", "Good thing you took a torch." } } },
			{ QuestKind.HuntTrolls, new[] { new[] { "We brought down a troll! {with} took the first swing.", "And lived to tell it. Impressive." }, new[] { "Have you ever smelled a troll up close, {name}?", "I'll take your word for it." } } },
			{ QuestKind.HuntGoblins, new[] { new[] { "The fulings didn't see us coming. {with} saw to that.", "Black metal?", "Enough to make the forge sing." }, new[] { "The Plains are no place for the careless, {name}.", "And yet here you are." } } },
			{ QuestKind.SellTreasure, new[] { new[] { "{trader} tried to cheat us, {name}. {with} wasn't having it.", "So you got the coins?", "Every last one." }, new[] { "{trader} had all sorts of strange things for sale, {name}.", "Did you buy any of them?", "Only with my eyes." } } },
			{ QuestKind.BuyCirclet, new[] { new[] { "Look, {name} - a Dverger circlet!", "No more torches, then." }, new[] { "Haldor wanted every coin we had, {name}.", "Was it worth it?", "Ask me in the dark." } } },
			{ QuestKind.BuyBelt, new[] { new[] { "Megingjord, {name}! Haldor's own strength belt.", "Then whoever wears it carries the firewood." }, new[] { "Haldor wanted a fortune for that belt, {name}.", "Was it worth it?", "Ask me when the wood's in." } } },
			{ QuestKind.BuyWiderPockets, new[] { new[] { "Haldor sold us wider pockets, {name}.", "Pockets? For all those coins?", "Wait until you see what they hold." }, new[] { "Wider pockets mean fewer trips, {name}.", "Then they're worth every coin." } } },
			{ QuestKind.BuyBarrelHoops, new[] { new[] { "Hoops from Haldor, {name}. Now for the barrels.", "I'll fetch the wood." }, new[] { "Haldor's hoops weren't cheap, {name}.", "Cheaper than losing what the barrels hold." } } },
			{ QuestKind.BuyFireworks, new[] { new[] { "Fireworks from Hildir, {name}! They're in the Merchant's shop.", "Keep them away from the fire until the night." }, new[] { "Hildir had them ready in every color, {name}.", "Did you get ours?", "Plenty of them." } } },
			{ QuestKind.TradeFood, new[] { new[] { "{trader} had food to spare, {name}. {with} struck a fair bargain.", "Then we eat well tonight." }, new[] { "Their fields at {trader} are bigger than ours, {name}.", "Then ours will have to grow." } } },
			{ QuestKind.BuyBarley, new[] { new[] { "{trader} sold us barley, {name}. {with} carried half of it.", "Then the mills can turn again." }, new[] { "Barley from {trader}, {name}. Enough to sow, with some left for the mills.", "Then we'll have bread again." } } },
			{ QuestKind.BuySpice, new[] { new[] { "Spice from the Bog Witch, {name}. It's in the Bakery.", "I could smell it from the gate." }, new[] { "The Bog Witch tried to sell us a potion too, {name}.", "Did you buy it?", "I like my hair where it is." } } },
			{ QuestKind.BuyMistlandsSpice, new[] { new[] { "The Bog Witch had our spice, {name}.", "Then there's a feast in it for us." } } },
			{ QuestKind.BuyAshlandsSpice, new[] { new[] { "The Bog Witch had our fiery spice, {name}.", "Then keep some water near at the next feast." } } },
			{ QuestKind.BuyDeepNorthSpice, new[] { new[] { "The Bog Witch had our gourd spice, {name}.", "Good. I can nearly smell the feast from here." } } },
			{ QuestKind.BuyBait, new[] { new[] { "Bait from Haldor, {name}. Don't leave it in the sun.", "What sun?" } } },
			{ QuestKind.BuySupplies, new[] { new[] { "{trader} sold us barley, carrots and honey, {name}.", "Then the kitchens can stop complaining." } } },
			{ QuestKind.BuyDeeperPockets, new[] { new[] { "Deeper pockets from Haldor, {name}. You can't find the bottom.", "Then don't drop anything you want back." }, new[] { "Haldor swears there's nothing deeper than these pockets, {name}.", "Except his coin purse." } } },
			{ QuestKind.KillEikthyr, new[] { new[] { "Eikthyr is down, {name}! {with} and I saw to it.", "The stag himself?", "Antlers and all." }, new[] { "My hair's still standing up from the stag's lightning.", "It suits you, {name}." } } },
			{ QuestKind.FindBees, new[] { new[] { "We found wild bees, {name}.", "And the stings to prove it, I see." }, new[] { "Honey, {name}! Straight from a wild hive.", "Save some for the rest of us." } } },
			{ QuestKind.HuntGhosts, new[] { new[] { "Ghosts are cold, {name}. Colder than the grave. {with} felt it too.", "But you got the ectoplasm?", "Enough to line a blade or two." }, new[] { "I keep hearing wailing, {name}.", "That's just the wind.", "I hope so." } } },
			{ QuestKind.RaidFrostCaves, new[] { new[] { "The frost caves were full of cultists, {name}. {with} took on the worst of them.", "Was it worth it?", "Red jute, crystals and a chill I can't shake." }, new[] { "Bats everywhere in those caves, {name}.", "Better bats than fenrings.", "There were those too." } } },
			{ QuestKind.HuntGreylings, new[] { new[] { "Greylings everywhere, {name}. {with} kept count.", "And the resin?", "Enough to keep the torches lit." }, new[] { "Those little things bite, {name}.", "Then I hope the resin was worth it." } } },
			{ QuestKind.HuntGreydwarfs, new[] { new[] { "We broke a whole pack of greydwarfs, {name}. {with} took down the shaman.", "Any resin?", "Plenty." }, new[] { "Stones bounced off my shield all day, {name}.", "But the torches will burn tonight." } } },
			{ QuestKind.RaidGreydwarfNests, new[] { new[] { "We broke the nests, {name}. {with} smashed the last one.", "All of them?", "Every one we could find." }, new[] { "Greydwarfs kept crawling out until the nest fell, {name}.", "Then it's good you broke it." } } },
			{ QuestKind.HuntFenrings, new[] { new[] { "Fenrings, {name}! {with} and I fought them under the moon.", "And you're still in one piece?", "Mostly." }, new[] { "I'll hear that howling in my sleep, {name}.", "At least you're home to sleep." } } },
			{ QuestKind.HuntGolems, new[] { new[] { "We broke a stone golem, {name}. {with} hit it until it crumbled.", "And it didn't crush you?", "Not quite." }, new[] { "My arms are still ringing from that golem, {name}.", "Stone doesn't bruise. You do." } } },
			{ QuestKind.HuntSeekers, new[] { new[] { "Seekers everywhere in that mist, {name}. {with} kept them off my back.", "Did you get the mandibles?", "Still twitching." }, new[] { "I keep hearing clicking, {name}.", "That's just the fire.", "I hope so." } } },
			{ QuestKind.RaidPutridHoles, new[] { new[] { "We went down a putrid hole, {name}. {with} faced the Morgen.", "And the molten cores?", "Still warm." }, new[] { "I'll never get that smell out of my clothes, {name}.", "Then sleep downwind." } } },
			{ QuestKind.HuntLavaBlobs, new[] { new[] { "The lava blobs burst all over us, {name}. {with} got the worst of it.", "But you got the sulfur?", "And the burns." }, new[] { "Everything smells of sulfur, {name}.", "Then it was a good hunt." } } },
			{ QuestKind.HuntJotnar, new[] { new[] { "We fought the jotnar, {name}. {with} brought down a Hexen.", "And her thread?", "Nornathread, as much as she had." }, new[] { "The jotnar are bigger up close, {name}.", "They always are." } } },
			{ QuestKind.HuntMoles, new[] { new[] { "The eyeless ones came up out of the snow, {name}. {with} was ready.", "And their claws?", "Long enough to dig a cellar." }, new[] { "They knew where we were the whole time, {name}.", "But you came home anyway." } } },
			{ QuestKind.RaidInfestedMines, new[] { new[] { "We went down an infested mine, {name}. {with} held off a seeker soldier.", "And the treasure?", "Dvergr coins, heaps of them." }, new[] { "A tick got me on the neck, {name}.", "Let me look.", "Leave it. It's gone now." } } },
			{ QuestKind.RaidCharredFortresses, new[] { new[] { "We stormed a charred fortress, {name}. {with} took down a mage.", "And the chests?", "Heavy with coins." }, new[] { "I still hear those ballistas, {name}.", "You're home now. Nothing's shooting at you." } } },
			{ QuestKind.RaidMorkhalla, new[] { new[] { "We went into Mörkhalla, {name}. {with} stood up to a Krigen.", "And the treasure?", "Gemstones and ancient coins, all we could carry." }, new[] { "Mörkhalla's halls go on forever, {name}.", "But you found your way out." } } },
			{ QuestKind.HuntBears, new[] { new[] { "The bear stood up taller than a door, {name}. {with} didn't flinch.", "And the hide?", "Warm enough for the whole winter." }, new[] { "My arms still ache from that bear, {name}.", "Better your arms than your neck." } } },
			{ QuestKind.HuntViles, new[] { new[] { "The viles stank worse than the swamp, {name}. {with} could hardly breathe.", "And you?", "I just held my breath." }, new[] { "We brought back a vile's ribs, {name}.", "I won't ask what they're for." } } },
			{ QuestKind.HuntAbominations, new[] { new[] { "The abomination rose right out of the bog, {name}. {with} hacked at it till it fell.", "And the roots?", "We dragged them all the way home." }, new[] { "I'll be picking guck out of my hair for a week, {name}.", "Wash it in the river. Twice." } } },
			{ QuestKind.HuntWrithans, new[] { new[] { "The writhans came out of the roots all at once, {name}. {with} was ready for them.", "And their roots?", "A good bundle." }, new[] { "My boots will never be dry again, {name}.", "That's the swamp for you." } } },
			{ QuestKind.HuntGjall, new[] { new[] { "The gjall spat fire at us all day, {name}. {with} brought it down.", "And the bilebag?", "Whole. We carried it like an egg." }, new[] { "I smell of smoke and bile, {name}.", "I noticed." } } },
			{ QuestKind.HuntElaking, new[] { new[] { "The Elaking came at us out of the snow, {name}. {with} stood firm.", "And their hair?", "Bundles of it." }, new[] { "Their eyes glow in the dark, {name}.", "Then I'm glad you're back in the light." } } },
			{ QuestKind.HuntBarka, new[] { new[] { "The Barka swung its branches like whips, {name}. {with} got under them.", "And brought it down?", "Like any other tree, in the end." }, new[] { "My shield has bark stuck in it, {name}.", "Better your shield than you." } } },
			{ QuestKind.MineSoftTissue, new[] { new[] { "The giant's brain still fizzed when we dug into it, {name}. {with} wouldn't touch it bare-handed.", "Who would?", "Me, it turns out." }, new[] { "I'll smell the mist on me for days, {name}.", "Better the mist than a seeker's bite." } } },
			{ QuestKind.BuyYmirFlesh, new[] { new[] { "Ymir flesh from Haldor, {name}. Now for the forge.", "I'll stoke the fire." }, new[] { "Haldor's prices don't get any lower, {name}.", "Neither does the flesh of a giant." } } },
			{ QuestKind.HuntSerpents, new[] { new[] { "The bonemaw came up right under the boat, {name}. {with} held the tiller.", "And its teeth?", "A whole sack of them." }, new[] { "I can still feel the sea rocking, {name}.", "You're on dry land now." } } },
			{ QuestKind.RaidDeepNorthRuins, new[] { new[] { "We dug up the old memorials, {name}. {with} found a mold in nearly every chest.", "And the Elaking?", "We left fewer of them than we found." }, new[] { "The holes go down further than you'd think, {name}.", "Then I'm glad you came back up." } } },
			{ QuestKind.BlastGold, new[] { new[] { "The gammeltroll went up in pieces, {name}. {with} threw the first charge.", "And the gold?", "Petrified, but gold." }, new[] { "My ears are still ringing, {name}.", "That's what ember charges will do." } } },
			{ QuestKind.KillElder, new[] { new[] { "The Elder is down, {name}! {with} and I felled him.", "The great tree himself?", "Roots and all." }, new[] { "I'm still picking splinters out of my hair, {name}.", "Leave a few. They suit you." } } },
			{ QuestKind.KillBonemass, new[] { new[] { "Bonemass is down, {name}! {with} and I broke him apart.", "And the stink?", "Still on me. Stand back." }, new[] { "I'll never wash this swamp out of my clothes, {name}.", "Then you'll sleep outside tonight." } } },
			{ QuestKind.KillModer, new[] { new[] { "Moder is down, {name}! {with} and I brought her out of the sky.", "The dragon herself?", "Wings and all." }, new[] { "I still can't feel my fingers, {name}.", "Hold them by the fire a while." } } },
			{ QuestKind.KillYagluth, new[] { new[] { "Yagluth is down, {name}! {with} and I put out his fire.", "The fulings' king himself?", "What was left of him." }, new[] { "My hair is singed, {name}.", "It'll grow back." } } },
			{ QuestKind.KillQueen, new[] { new[] { "The Queen is dead, {name}! {with} and I saw to it.", "Down in the dark?", "And we found our way back up." }, new[] { "I see her mandibles every time I close my eyes, {name}.", "Then keep them open a while." } } },
			{ QuestKind.KillFader, new[] { new[] { "Fader is down, {name}! {with} and I saw to it.", "The great dragon of the Ashlands?", "Ribs and all." }, new[] { "I've ash in places I won't name, {name}.", "Then don't name them." } } },
			{ QuestKind.GatherTar, new[] { new[] { "We filled every bucket with tar, {name}. {with} fell in twice.", "Only twice?", "That we saw." }, new[] { "I'll be scraping tar off my boots for a week, {name}.", "Do it outside." } } },
			{ QuestKind.CollectSap, new[] { new[] { "We emptied every extractor, {name}. {with} carried the last of it uphill.", "And you?", "I carried the first of it." }, new[] { "My hands still stick to everything, {name}.", "Then don't shake mine." } } },
			{ QuestKind.FetchHook, new[] { new[] { "You can see all of the Mistlands from the top of a spire, {name}.", "What does it look like?", "Mist." }, new[] { "Seekers nest on top of those spires, {name}.", "And you went up there for a hook?" } } },
			{ QuestKind.None, new[] { new[] { "We made it back, {name}.", "In one piece?", "Mostly." }, new[] { "{with} and I are home.", "And not empty-handed, I see." } } }
		};

		/// <summary>
		/// What a viking who went on a quest says about it to a player once it's back, by the quest - with the names of
		/// the others who went, for the lines that name them - and about any quest
		/// </summary>
		internal static readonly Dictionary<QuestKind, string[]> BackAnswers = new Dictionary<QuestKind, string[]>
		{
			{ QuestKind.MineCopper, new[] { "Copper, {player}! {with} and I carried home all we could lift." } },
			{ QuestKind.MineTin, new[] { "Tin for the bronze, {player}. {with} found a good seam." } },
			{ QuestKind.MineSilver, new[] { "We brought silver down from the mountain, {player}. {with} dug most of it." } },
			{ QuestKind.RaidCrypts, new[] { "We went into the sunken crypts, {player}. {with} and I came out with iron." } },
			{ QuestKind.RaidBurialChambers, new[] { "We raided a burial chamber, {player}! {with} nearly got lost in the dark." } },
			{ QuestKind.HuntTrolls, new[] { "We killed a troll, {player}! Ask {with} if you don't believe me." } },
			{ QuestKind.HuntGoblins, new[] { "We raided the fulings, {player}. {with} fought like a bear." } },
			{ QuestKind.SellTreasure, new[] { "{trader} paid well for our treasure, {player}. {with} drove the bargain." } },
			{ QuestKind.BuyCirclet, new[] { "Haldor's circlet, {player}! No more torches for us." } },
			{ QuestKind.BuyBelt, new[] { "We bought Haldor's strength belt, {player}. More wood on every trip from now on." } },
			{ QuestKind.BuyWiderPockets, new[] { "We bought wider pockets from Haldor, {player}. More room for loot." } },
			{ QuestKind.BuyBarrelHoops, new[] { "We bought barrel hoops from Haldor, {player}. The barrels will be back up soon." } },
			{ QuestKind.BuyFireworks, new[] { "We bought fireworks from Hildir, {player}. Wait until you see them go up." } },
			{ QuestKind.TradeFood, new[] { "We traded for food at {trader}, {player}. The chests aren't so bare now." } },
			{ QuestKind.BuyBarley, new[] { "We bought barley at {trader}, {player}. The mills can turn again." } },
			{ QuestKind.BuySpice, new[] { "We bought spice from the Bog Witch, {player}. My cloak still smells of it." } },
			{ QuestKind.BuyMistlandsSpice, new[] { "We have the Bog Witch's spice, {player}. The feasts can go on." } },
			{ QuestKind.BuyAshlandsSpice, new[] { "We have the Bog Witch's fiery spice, {player}. Don't rub your eyes near it." } },
			{ QuestKind.BuyDeepNorthSpice, new[] { "We have the Bog Witch's gourd spice, {player}. It warms you like a fire." } },
			{ QuestKind.BuyBait, new[] { "We bought bait from Haldor, {player}. Now for the fish." } },
			{ QuestKind.BuySupplies, new[] { "We went to {trader} for what won't grow here, {player}." } },
			{ QuestKind.BuyDeeperPockets, new[] { "We bought deeper pockets from Haldor, {player}. Deep enough to lose a hammer in." } },
			{ QuestKind.KillEikthyr, new[] { "We faced Eikthyr, {player}! {with} and I brought back his antlers." } },
			{ QuestKind.FindBees, new[] { "I found wild bees, {player}. They found me too." } },
			{ QuestKind.HuntGhosts, new[] { "We hunted ghosts in a burial chamber, {player}. {with} and I brought back their ectoplasm." } },
			{ QuestKind.RaidFrostCaves, new[] { "We raided a frost cave, {player}! {with} and I brought back red jute and crystals." } },
			{ QuestKind.HuntGreylings, new[] { "We brought back resin from the greylings, {player}. {with} got more of them than I did." } },
			{ QuestKind.HuntGreydwarfs, new[] { "We hunted greydwarfs in the forest, {player}. {with} and I brought back resin for the torches." } },
			{ QuestKind.RaidGreydwarfNests, new[] { "We broke greydwarf nests, {player}. {with} and I smashed every one we found." } },
			{ QuestKind.HuntFenrings, new[] { "We hunted fenrings under the moon, {player}! {with} and I made it back." } },
			{ QuestKind.HuntGolems, new[] { "We brought down a stone golem, {player}! {with} struck the last blow." } },
			{ QuestKind.HuntSeekers, new[] { "We hunted seekers in the mist, {player}. {with} and I brought back their mandibles." } },
			{ QuestKind.RaidPutridHoles, new[] { "We raided a putrid hole, {player}. {with} and I brought back molten cores." } },
			{ QuestKind.HuntLavaBlobs, new[] { "We hunted lava blobs, {player}. {with} and I brought back sulfur, and burns to show for it." } },
			{ QuestKind.HuntJotnar, new[] { "We fought the jotnar, {player}! {with} and I brought back Nornathread." } },
			{ QuestKind.HuntMoles, new[] { "We hunted the eyeless ones, {player}. {with} and I brought back their long claws." } },
			{ QuestKind.RaidInfestedMines, new[] { "We raided an infested mine, {player}. {with} and I brought back the Dvergr's coins." } },
			{ QuestKind.RaidCharredFortresses, new[] { "We stormed a charred fortress, {player}! {with} and I brought back its coins." } },
			{ QuestKind.RaidMorkhalla, new[] { "We raided Mörkhalla, {player}! {with} and I brought back gemstones and ancient coins." } },
			{ QuestKind.HuntBears, new[] { "We hunted bears, {player}. {with} and I brought back their hides and paws." } },
			{ QuestKind.HuntViles, new[] { "We hunted viles, {player}. {with} and I brought back their hides and ribs." } },
			{ QuestKind.HuntAbominations, new[] { "We felled an abomination, {player}. {with} and I brought back its roots and guck." } },
			{ QuestKind.HuntWrithans, new[] { "We hunted writhans, {player}. {with} and I brought back their roots." } },
			{ QuestKind.HuntGjall, new[] { "We brought down a gjall, {player}. {with} and I carried home its bilebag." } },
			{ QuestKind.HuntElaking, new[] { "We hunted the Elaking, {player}. {with} and I brought back their hair." } },
			{ QuestKind.HuntBarka, new[] { "We felled a Barka, {player}. {with} and I brought back its frozen branches." } },
			{ QuestKind.MineSoftTissue, new[] { "We dug soft tissue out of the mist, {player}. {with} and I brought back all we could carry." } },
			{ QuestKind.BuyYmirFlesh, new[] { "We bought Ymir flesh from Haldor, {player}. The forge will be busy." } },
			{ QuestKind.HuntSerpents, new[] { "We hunted a bonemaw on the Ashlands sea, {player}. {with} and I brought back its teeth." } },
			{ QuestKind.RaidDeepNorthRuins, new[] { "We raided the old ruins, {player}. {with} and I brought back molds for the forge." } },
			{ QuestKind.BlastGold, new[] { "We blew a gammeltroll apart, {player}. {with} and I brought back all the petrified tissue we could carry." } },
			{ QuestKind.KillElder, new[] { "We felled the Elder, {player}! {with} and I saw to it." } },
			{ QuestKind.KillBonemass, new[] { "We broke Bonemass apart, {player}! {with} and I came back in one piece." } },
			{ QuestKind.KillModer, new[] { "We brought Moder down, {player}! {with} and I saw to it." } },
			{ QuestKind.KillYagluth, new[] { "We faced Yagluth, {player}! {with} and I brought back his torn spirit for the wisps' fountain." } },
			{ QuestKind.KillQueen, new[] { "We faced the Queen, {player}! {with} and I found our way back up from the dark." } },
			{ QuestKind.KillFader, new[] { "We faced Fader, {player}! {with} and I brought back his kindled ribs for the pyre." } },
			{ QuestKind.GatherTar, new[] { "We're back from the tar pits, {player}. {with} and I brought back all the tar we could carry." } },
			{ QuestKind.CollectSap, new[] { "We're back with the sap, {player}. {with} and I found the extractors full." } },
			{ QuestKind.FetchHook, new[] { "I'm back from the rock spires, {player}. It's a long way down." } },
			{ QuestKind.None, new[] { "We're back, {player}! {with} and I didn't come home empty-handed.", "Home again, {player}. It was a long trip." } }
		};

		/// <summary>
		/// What a viking says coming home from a quest to a village whose vikings all died while it was gone, and as it
		/// mourns each of them by name
		/// </summary>
		internal static readonly string[] AloneLines =
		{
			"What happened while we were gone?!",
			"Where is everyone?!",
			"No... not all of them.",
			"We were only gone a little while...",
			"Hello? Is anyone here?"
		};
		internal static readonly string[] MournLines =
		{
			"{fallen}... I should have been here.",
			"I'm sorry I wasn't here, {fallen}.",
			"Rest now, {fallen}. We'll remember you.",
			"Not you too, {fallen}...",
			"Save me a seat in Valhalla, {fallen}."
		};

		/// <summary>
		/// What a viking says coming home from a quest, mourning by name one who went with it and died out there
		/// </summary>
		internal static readonly string[] CompanionMournLines =
		{
			"We couldn't save {fallen}.",
			"{fallen} fought to the end. I saw it.",
			"We came home without {fallen}...",
			"Feast well in Valhalla, {fallen}.",
			"It should have been me, not {fallen}."
		};

		/// <summary>
		/// Picks what one of the vikings setting out on a quest says as they go, naming where they're going
		/// </summary>
		/// <param name="kind">The quest</param>
		/// <param name="when">Roughly when they're due back, like "tomorrow", or "now"</param>
		/// <returns>The line, filled in but for the trader (see NameTrader)</returns>
		public static string Departure(QuestKind kind, string when)
		{
			return(Fill(Pick(DepartureLinesOf(kind)), ((when == "now") ? "soon" : when), "", "", ""));
		}

		/// <summary>
		/// Gets the lines one of the vikings setting out on a quest picks from as they go - the quest's own, or for a
		/// quest with none, the lines for any quest
		/// </summary>
		/// <param name="kind">The quest</param>
		/// <returns>The lines</returns>
		internal static string[] DepartureLinesOf(QuestKind kind)
		{
			return(QuestDepartures.TryGetValue(kind, out string[] own) ? own : DepartureLines);
		}

		/// <summary>
		/// Picks what the one at the helm of a quest's boat setting out says to a player who comes aboard
		/// </summary>
		/// <param name="player">The player's name</param>
		/// <returns>The line</returns>
		public static string RideAlong(string player)
		{
			return(Fill(Pick(RideAlongLines), "", "", "", player));
		}

		/// <summary>
		/// Picks what the one at the helm of a quest's boat says to a player who rode along, as it comes ashore past the
		/// sea
		/// </summary>
		/// <param name="player">The player's name</param>
		/// <returns>The line</returns>
		public static string RideFarewell(string player)
		{
			return(Fill(Pick(RideFarewellLines), "", "", "", player));
		}

		/// <summary>
		/// Picks a talk about a quest waiting for the morning, by whether the viking starting it and the one it talks to
		/// are going on it
		/// </summary>
		/// <param name="kind">The quest</param>
		/// <param name="names">The names of the vikings going on it but the two talking</param>
		/// <param name="leaderGoes">Whether the viking starting the talk is going on it</param>
		/// <param name="partnerGoes">Whether the viking it talks to is going on it</param>
		/// <returns>The talk's lines, filled in but for the name of the one spoken to, or null when there's none</returns>
		public static string[] SoonTalk(QuestKind kind, List<string> names, bool leaderGoes, bool partnerGoes)
		{
			return(SoonTalk(kind, names, leaderGoes, partnerGoes, Roll()));
		}

		/// <summary>
		/// Picks a talk about a quest waiting for the morning, by a roll - one about the quest or about any quest, between
		/// one going and one staying naming the others going, between two going, between one staying and one going, or
		/// between two staying naming those going
		/// </summary>
		/// <param name="kind">The quest</param>
		/// <param name="names">The names of the vikings going on it but the two talking</param>
		/// <param name="leaderGoes">Whether the viking starting the talk is going on it</param>
		/// <param name="partnerGoes">Whether the viking it talks to is going on it</param>
		/// <param name="roll">A roll from 0 up, picking the talk</param>
		/// <returns>The talk's lines, filled in but for the name of the one spoken to, or null when there's none</returns>
		internal static string[] SoonTalk(QuestKind kind, List<string> names, bool leaderGoes, bool partnerGoes, int roll)
		{
			string joined = JoinNames(names);
			string[][] talks;
			if (leaderGoes)
			{
				talks = (partnerGoes ? Candidates(FellowTalks, kind, true, WithToken) : Candidates(GoingTalks, kind, joined.Length > 0, WithToken));
			}
			else if (partnerGoes)
			{
				talks = Candidates(SeeOffTalks, kind, true, AwayToken);
			}
			else
			{
				talks = Candidates(StayingTalks, kind, joined.Length > 0, AwayToken);
			}
			if (talks.Length == 0)
			{
				return(null);
			}
			return(FillAll(PickRolled(talks, VikingSpeech.FirstLine, roll), "", (leaderGoes ? "" : joined), (leaderGoes ? joined : ""), ""));
		}

		/// <summary>
		/// Picks what a viking says to a player about a quest waiting for the morning
		/// </summary>
		/// <param name="kind">The quest</param>
		/// <param name="names">The names of the vikings going on it but the one speaking</param>
		/// <param name="goes">Whether the viking speaking is going on it</param>
		/// <param name="player">The player's name</param>
		/// <returns>The line, or null when there's none</returns>
		public static string SoonAnswer(QuestKind kind, List<string> names, bool goes, string player)
		{
			return(SoonAnswer(kind, names, goes, player, Roll()));
		}

		/// <summary>
		/// Picks what a viking says to a player about a quest waiting for the morning, by a roll - one about the quest or
		/// about any quest, by one going naming the others going, the lines naming them left out when it goes alone, or by
		/// one staying naming those going
		/// </summary>
		/// <param name="kind">The quest</param>
		/// <param name="names">The names of the vikings going on it but the one speaking</param>
		/// <param name="goes">Whether the viking speaking is going on it</param>
		/// <param name="player">The player's name</param>
		/// <param name="roll">A roll from 0 up, picking the line</param>
		/// <returns>The line, or null when there's none</returns>
		internal static string SoonAnswer(QuestKind kind, List<string> names, bool goes, string player, int roll)
		{
			string joined = JoinNames(names);
			List<string> lines = Lines((goes ? GoingAnswers : StayingAnswers), kind, joined.Length > 0, (goes ? WithToken : AwayToken));
			if (lines.Count == 0)
			{
				return(null);
			}
			return(Fill(PickRolled(lines, (string line) => line, roll), "", (goes ? "" : joined), (goes ? joined : ""), player));
		}

		/// <summary>
		/// Picks a talk at home about a quest that's out - one about the quest or about any quest
		/// </summary>
		/// <param name="kind">The quest</param>
		/// <param name="away">The names of the vikings out on it</param>
		/// <param name="when">Roughly when they're due back</param>
		/// <returns>The talk's lines, filled in but for the name of the one spoken to</returns>
		public static string[] AwayTalk(QuestKind kind, List<string> away, string when)
		{
			return(AwayTalk(kind, away, when, Roll()));
		}

		/// <summary>
		/// Picks a talk at home about a quest that's out, by a roll
		/// </summary>
		/// <param name="kind">The quest</param>
		/// <param name="away">The names of the vikings out on it</param>
		/// <param name="when">Roughly when they're due back</param>
		/// <param name="roll">A roll from 0 up, picking the talk</param>
		/// <returns>The talk's lines, filled in but for the name of the one spoken to, or null when there's none</returns>
		internal static string[] AwayTalk(QuestKind kind, List<string> away, string when, int roll)
		{
			string names = JoinNames(away);
			string[][] talks = Candidates(AwayTalks, kind, names.Length > 0, AwayToken);
			return((talks.Length > 0) ? FillAll(PickRolled(talks, VikingSpeech.FirstLine, roll), when, names, "", "") : null);
		}

		/// <summary>
		/// Picks what a viking at home says to a player about a quest that's out
		/// </summary>
		/// <param name="kind">The quest</param>
		/// <param name="away">The names of the vikings out on it</param>
		/// <param name="when">Roughly when they're due back</param>
		/// <param name="player">The player's name</param>
		/// <returns>The line, or null when there's none for a quest of no named vikings</returns>
		public static string AwayAnswer(QuestKind kind, List<string> away, string when, string player)
		{
			string names = JoinNames(away);
			List<string> lines = Lines(AwayAnswers, kind, names.Length > 0, AwayToken);
			return((lines.Count > 0) ? Fill(LineMemory.Choose(lines), when, names, "", player) : null);
		}

		/// <summary>
		/// Picks a talk a viking who went on a quest starts about it once it's back - one about the quest or about any
		/// quest, leaving out those naming the others when it went alone
		/// </summary>
		/// <param name="kind">The quest</param>
		/// <param name="companions">The names of the others who went</param>
		/// <returns>The talk's lines, filled in but for the name of the one spoken to</returns>
		public static string[] BackTalk(QuestKind kind, List<string> companions)
		{
			return(BackTalk(kind, companions, Roll()));
		}

		/// <summary>
		/// Picks a talk a viking who went on a quest starts about it once it's back, by a roll
		/// </summary>
		/// <param name="kind">The quest</param>
		/// <param name="companions">The names of the others who went</param>
		/// <param name="roll">A roll from 0 up, picking the talk</param>
		/// <returns>The talk's lines, filled in but for the name of the one spoken to, or null when there's none</returns>
		internal static string[] BackTalk(QuestKind kind, List<string> companions, int roll)
		{
			string names = JoinNames(companions);
			string[][] talks = Candidates(BackTalks, kind, names.Length > 0, WithToken);
			return((talks.Length > 0) ? FillAll(PickRolled(talks, VikingSpeech.FirstLine, roll), "", "", names, "") : null);
		}

		/// <summary>
		/// Picks what a viking who went on a quest says to a player about it once it's back
		/// </summary>
		/// <param name="kind">The quest</param>
		/// <param name="companions">The names of the others who went</param>
		/// <param name="player">The player's name</param>
		/// <returns>The line</returns>
		public static string BackAnswer(QuestKind kind, List<string> companions, string player)
		{
			string names = JoinNames(companions);
			List<string> lines = Lines(BackAnswers, kind, names.Length > 0, WithToken);
			return((lines.Count > 0) ? Fill(LineMemory.Choose(lines), "", "", names, player) : null);
		}

		/// <summary>
		/// Picks what a viking cries out coming home from a quest to a village whose vikings all died
		/// </summary>
		/// <returns>The line</returns>
		public static string Alone()
		{
			return(Pick(AloneLines));
		}

		/// <summary>
		/// Picks what a viking says mourning one of its village who died while it was out on a quest
		/// </summary>
		/// <param name="fallen">The dead viking's name</param>
		/// <returns>The line</returns>
		public static string Mourn(string fallen)
		{
			return(Mourn(fallen, Roll()));
		}

		/// <summary>
		/// Picks what a viking says mourning one of its village who died while it was out on a quest, by a roll
		/// </summary>
		/// <param name="fallen">The dead viking's name</param>
		/// <param name="roll">A roll from 0 up, picking the line</param>
		/// <returns>The line</returns>
		internal static string Mourn(string fallen, int roll)
		{
			return(LineMemory.PickBy(MournLines, (int count) => roll % count).Replace(FallenToken, fallen));
		}

		/// <summary>
		/// Picks what a viking says coming home from a quest, mourning one who went with it and died out there
		/// </summary>
		/// <param name="fallen">The dead viking's name</param>
		/// <returns>The line</returns>
		public static string MournCompanion(string fallen)
		{
			return(MournCompanion(fallen, Roll()));
		}

		/// <summary>
		/// Picks what a viking says coming home from a quest, mourning one who went with it and died out there, by a roll
		/// </summary>
		/// <param name="fallen">The dead viking's name</param>
		/// <param name="roll">A roll from 0 up, picking the line</param>
		/// <returns>The line, starting with a capital</returns>
		internal static string MournCompanion(string fallen, int roll)
		{
			string line = LineMemory.PickBy(CompanionMournLines, (int count) => roll % count).Replace(FallenToken, fallen);
			return((line.Length > 0) ? char.ToUpperInvariant(line[0]) + line.Substring(1) : line);
		}

		/// <summary>
		/// Rolls a number to pick a line or talk by
		/// </summary>
		/// <returns>The roll, from 0 up</returns>
		private static int Roll()
		{
			return(Random.Range(0, int.MaxValue));
		}

		/// <summary>
		/// Joins names the way they're said - "Ragna", "Ragna and Ulf", "Ragna, Ulf and Sigrid" - each by its first name,
		/// without its byname, unless two of them share it (see VikingNames.CallName)
		/// </summary>
		/// <param name="names">The names</param>
		/// <returns>The names joined, or "" for none</returns>
		internal static string JoinNames(List<string> names)
		{
			List<string> whole = names.FindAll((string name) => !string.IsNullOrEmpty(name));
			List<string> firsts = whole.ConvertAll((string name) => VikingNames.CallName(name));
			List<string> named = new List<string>();
			for (int i = 0; i < whole.Count; i++)
			{
				string first = firsts[i];
				bool shared = (firsts.FindAll((string other) => string.Equals(other, first, System.StringComparison.OrdinalIgnoreCase)).Count > 1);
				named.Add(shared ? whole[i] : first);
			}
			if (named.Count <= 1)
			{
				return((named.Count == 1) ? named[0] : "");
			}
			return(string.Join(", ", named.GetRange(0, named.Count - 1)) + " and " + named[named.Count - 1]);
		}

		/// <summary>
		/// Lists the talks about a quest and about any quest that fit - leaving out those with a token for names when
		/// there are none to fill it with
		/// </summary>
		/// <param name="talks">The talks, by quest</param>
		/// <param name="kind">The quest</param>
		/// <param name="named">Whether there are names to fill the token with</param>
		/// <param name="token">The token for names</param>
		/// <returns>The talks</returns>
		internal static string[][] Candidates(Dictionary<QuestKind, string[][]> talks, QuestKind kind, bool named, string token)
		{
			List<string[]> found = new List<string[]>();
			foreach (QuestKind key in new[] { kind, QuestKind.None })
			{
				if (talks.TryGetValue(key, out string[][] lines))
				{
					found.AddRange(RemovedLines.All.Kept(Fitting(lines, named, token)));
				}
			}
			return(found.ToArray());
		}

		/// <summary>
		/// Lists the talks that fit - leaving out those with a token for names when there are none to fill it with
		/// </summary>
		/// <param name="talks">The talks</param>
		/// <param name="named">Whether there are names to fill the token with</param>
		/// <param name="token">The token for names</param>
		/// <returns>The talks</returns>
		internal static string[][] Fitting(string[][] talks, bool named, string token)
		{
			return(System.Array.FindAll(talks, (string[] talk) => named || !System.Array.Exists(talk, (string line) => line.Contains(token))));
		}

		/// <summary>
		/// Lists the lines about a quest and about any quest that fit - leaving out those with a token for names when
		/// there are none to fill it with
		/// </summary>
		/// <param name="lines">The lines, by quest</param>
		/// <param name="kind">The quest</param>
		/// <param name="named">Whether there are names to fill the token with</param>
		/// <param name="token">The token for names</param>
		/// <returns>The lines</returns>
		internal static List<string> Lines(Dictionary<QuestKind, string[]> lines, QuestKind kind, bool named, string token)
		{
			List<string> found = new List<string>();
			foreach (QuestKind key in new[] { kind, QuestKind.None })
			{
				if (lines.TryGetValue(key, out string[] some))
				{
					found.AddRange(RemovedLines.All.Kept(System.Array.FindAll(some, (string line) => named || !line.Contains(token))));
				}
			}
			return(found);
		}

		/// <summary>
		/// Fills in a line's tokens in one pass, so a name that reads like a token is said as it was given
		/// </summary>
		/// <param name="line">The line</param>
		/// <param name="when">Roughly when a quest is due back</param>
		/// <param name="away">The names of the vikings out on it</param>
		/// <param name="with">The names of the others who went with the one speaking</param>
		/// <param name="player">The player's name</param>
		/// <returns>The line filled in</returns>
		internal static string Fill(string line, string when, string away, string with, string player)
		{
			Dictionary<string, string> values = new Dictionary<string, string>
			{
				{ WhenToken, when },
				{ AwayToken, away },
				{ WithToken, with },
				{ PlayerToken, player }
			};
			string filled = System.Text.RegularExpressions.Regex.Replace(line, "\\{(?:when|away|with|player)\\}", (System.Text.RegularExpressions.Match token) => values[token.Value]);
			return((filled.Length > 0) ? char.ToUpperInvariant(filled[0]) + filled.Substring(1) : filled);
		}

		/// <summary>
		/// Names the trader in a line filled in, capitalizing it at the start of the line
		/// </summary>
		/// <param name="line">The line, or null</param>
		/// <param name="trader">What the vikings call the trader, like "Hildir" or "the Bog Witch"</param>
		/// <returns>The line with the trader named, or null</returns>
		public static string NameTrader(string line, string trader)
		{
			if (line == null || !line.Contains(TraderToken))
			{
				return(line);
			}
			string named = line.Replace(TraderToken, trader);
			return(line.StartsWith(TraderToken, System.StringComparison.Ordinal) ? char.ToUpperInvariant(named[0]) + named.Substring(1) : named);
		}

		/// <summary>
		/// Names the trader in each line of a talk (see NameTrader)
		/// </summary>
		/// <param name="talk">The talk's lines, or null</param>
		/// <param name="trader">What the vikings call the trader</param>
		/// <returns>The lines with the trader named, or null</returns>
		public static string[] NameTrader(string[] talk, string trader)
		{
			return((talk != null) ? System.Array.ConvertAll(talk, (string line) => NameTrader(line, trader)) : null);
		}

		/// <summary>
		/// Fills in each line of a talk
		/// </summary>
		/// <param name="talk">The talk's lines</param>
		/// <param name="when">Roughly when a quest is due back</param>
		/// <param name="away">The names of the vikings out on it</param>
		/// <param name="with">The names of the others who went with the one speaking</param>
		/// <param name="player">The player's name</param>
		/// <returns>The lines filled in</returns>
		private static string[] FillAll(string[] talk, string when, string away, string with, string player)
		{
			return(System.Array.ConvertAll(talk, (string line) => Fill(line, when, away, with, player)));
		}

		/// <summary>
		/// Picks one of some lines or talks by a roll for the viking lines are picked for (see VikingSpeech.Speaker) - in a
		/// city, out of those said there and as said there (see CityLines)
		/// </summary>
		/// <typeparam name="T">What's picked from, a line or a talk</typeparam>
		/// <param name="options">What it could say, at least one</param>
		/// <param name="key">The line each starts with</param>
		/// <param name="roll">A roll from 0 up</param>
		/// <returns>One of them</returns>
		private static T PickRolled<T>(IList<T> options, System.Func<T, string> key, int roll)
		{
			CityLines.Place place = CityLines.Of(VikingSpeech.Speaker, VikingSpeech.Listener);
			List<T> said = CityLines.Fitting(options, key, place);
			return(CityLines.Placed(said[roll % said.Count], key, place));
		}

		/// <summary>
		/// Picks one of a set of lines at random, leaving out the viking's last when there are others (see LineMemory)
		/// </summary>
		/// <param name="lines">The lines</param>
		/// <returns>One of them</returns>
		private static string Pick(string[] lines)
		{
			return(LineMemory.Choose(lines));
		}
	}
}
