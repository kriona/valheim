using System.Collections.Generic;

namespace VikingVillages
{
	/// <summary>
	/// The quests a village's vikings go out on, off out of every player's sight, for what they can't get at home
	/// </summary>
	internal enum QuestKind
	{
		None,
		Hunt,
		Forage,
		ChopTrees,
		MineCopper,
		MineTin,
		MineSilver,
		RaidCrypts,
		RaidBurialChambers,
		HuntTrolls,
		HuntGoblins,
		SellTreasure,
		BuyCirclet,
		KillEikthyr,
		FindBees,
		HuntGhosts,
		RaidFrostCaves,
		BuyBelt,
		BuyWiderPockets,
		BuyDeeperPockets,
		HuntGreylings,
		HuntGreydwarfs,
		RaidGreydwarfNests,
		HuntFenrings,
		HuntGolems,
		HuntSeekers,
		RaidPutridHoles,
		HuntLavaBlobs,
		HuntJotnar,
		HuntMoles,
		BuyBarrelHoops,
		TradeFood,
		MineStone,
		RaidInfestedMines,
		RaidCharredFortresses,
		RaidMorkhalla,
		HuntBears,
		HuntViles,
		HuntAbominations,
		HuntWrithans,
		HuntGjall,
		HuntElaking,
		HuntBarka,
		MineSoftTissue,
		BuyYmirFlesh,
		HuntSerpents,
		RaidDeepNorthRuins,
		BlastGold,
		KillElder,
		KillBonemass,
		KillModer,
		KillYagluth,
		KillQueen,
		KillFader,
		GatherTar,
		SellExcess,
		BuyFireworks,
		BuyBarley,
		BuySpice,
		CollectSap,
		FetchHook,
		BuyMistlandsSpice,
		BuyBait,
		BuySupplies,
		BuyAshlandsSpice,
		BuyDeepNorthSpice
	}

	/// <summary>
	/// How a village gets an item - gathered around the village by the jobs it already has, crafted from a recipe,
	/// smelted from another item, or brought back from a quest
	/// </summary>
	internal enum SourceKind
	{
		Gather,
		Craft,
		Smelt,
		Quest
	}

	/// <summary>
	/// The kind of tool a quest takes for an item - none, a pickaxe for ore and a muddy scrap pile, or an axe for trees
	/// </summary>
	internal enum ToolKind
	{
		None,
		Pickaxe,
		Axe
	}

	/// <summary>
	/// One way a village gets an item
	/// </summary>
	internal class ResourceSource
	{
		public SourceKind Kind;

		/// <summary>
		/// For a craft or a smelt, the station's prefab name, or null for a recipe crafted anywhere, and the level the
		/// station has to be upgraded to - or for a gather, the piece of the village's it's gathered at, like the Eternal
		/// Pyre the embers are drawn to, or null for one gathered anywhere
		/// </summary>
		public string Station;
		public int StationLevel;

		/// <summary>
		/// For a craft, what it takes - each item's prefab name and how many - and how many one craft makes
		/// </summary>
		public List<KeyValuePair<string, int>> Ingredients = new List<KeyValuePair<string, int>>();
		public int Amount = 1;

		/// <summary>
		/// For a smelt, the item it's smelted from, the fuel the station burns, or null for one that burns none, and how
		/// much fuel each item smelted takes
		/// </summary>
		public string From;
		public string Fuel;
		public int FuelPer;

		/// <summary>
		/// For a quest, which one, the easiest biome a village going for the item can be, by VikingGear's order, the tool
		/// it takes and the tool tier that tool needs (see HitData.CheckToolTier)
		/// </summary>
		public QuestKind Quest;
		public int MinBiome;
		public ToolKind Tool;
		public int ToolTier;

		/// <summary>
		/// For a quest, the prefab of the rock or tree whose minimum tool tier ToolTier is read from (see
		/// ResourceBookGame), or null
		/// </summary>
		public string ToolTarget;
	}

	/// <summary>
	/// What a quest takes besides the tool for the item it's going for - the easiest biome a village going on it can be,
	/// by VikingGear's order, whether it goes underground and takes a torch or a Dverger circlet, the stations the
	/// village has to have, the coins it takes, counting the treasure the village could sell, how many vikings go on it
	/// and the most that can, and the beehives the village has to have fewer of
	/// </summary>
	internal class QuestRule
	{
		public QuestKind Kind;
		public int MinBiome;
		public bool NeedsLight;
		public string[] Stations = new string[0];
		public int Coins;

		/// <summary>
		/// For a quest that buys something from Haldor, how many of it each purchase at Coins brings, as he sells it - 3
		/// barrel hoops at once, and 1 of everything else
		/// </summary>
		public int Stack = 1;
		public int Vikings = 1;
		public int PlainsVikings = 1;
		public int MaxVikings = 1;
		public int HivesBelow;

		/// <summary>
		/// The most vikings that go from the Plains on, or 0 for the same as MaxVikings, and whether the extra vikings
		/// past those the quest needs go whenever the village can spare them, rather than only with more tools
		/// </summary>
		public int PlainsMaxVikings;
		public bool ExtrasJoin;

		/// <summary>
		/// Whether the extra vikings go whenever at least half the village stays home (see ResourceBook.HalfHomeQuests)
		/// </summary>
		public bool HalfStayHome;

		/// <summary>
		/// What the quest uses up where it goes, by prefab name, or "" for nothing, and how many - the deer trophies
		/// Eikthyr's altar takes to summon him, which the vikings take along from the village's chests and leave there, or
		/// the most ember charges blasting gold takes, of which they take along only what their haul needs (see
		/// QuestGame.Blast). The other bosses take none (see BossItems)
		/// </summary>
		public string Offering = "";
		public int OfferingCount;

		/// <summary>
		/// Gets the biome a village or its vikings' gear has to be up to for the quest to go for an item - the harder of
		/// the quest's and the item's
		/// </summary>
		/// <param name="source">The way the quest gets the item, or null</param>
		/// <returns>The biome, by VikingGear's order</returns>
		public int BiomeFor(ResourceSource source)
		{
			return((source != null) ? System.Math.Max(MinBiome, source.MinBiome) : MinBiome);
		}

		/// <summary>
		/// Gets how many vikings of a village go on the quest - from the Plains on, more where the monsters are worse, and
		/// fewer on one easy enough in their gear for a viking alone, like raiding burial chambers
		/// </summary>
		/// <param name="biome">The village's biome, by VikingGear's order</param>
		/// <returns>How many</returns>
		public int VikingsFor(int biome)
		{
			return((biome >= ResourceBook.Plains) ? PlainsVikings : Vikings);
		}

		/// <summary>
		/// Gets the most vikings of a village that go on the quest - more from the Plains on, when the quest says so
		/// </summary>
		/// <param name="biome">The village's biome, by VikingGear's order</param>
		/// <returns>How many</returns>
		public int MostFor(int biome)
		{
			int most = ((biome >= ResourceBook.Plains && PlainsMaxVikings > 0) ? PlainsMaxVikings : MaxVikings);
			return(System.Math.Max(most, VikingsFor(biome)));
		}
	}

	/// <summary>
	/// A tool a village can make or have for a quest - its prefab name, its kind and its tier
	/// </summary>
	internal class ToolEntry
	{
		public string Prefab;
		public ToolKind Kind;
		public int Tier;
	}

	/// <summary>
	/// Every way a village gets each item - from the game's recipes and smelters, the items its jobs gather, and the
	/// quests that bring items back - with the rules of each quest and the tools quests take
	/// </summary>
	/// <remarks>
	/// The quest rules and the items each quest brings back are written here (see AddQuests). The recipes, smelters,
	/// tool tiers and the prices of what's bought from Haldor come from the game once it has loaded them (see ResourceBookGame),
	/// so a book made in a test has only what the test adds
	/// </remarks>
	internal class ResourceBook
	{
		/// <summary>
		/// The biomes, by VikingGear's order
		/// </summary>
		public const int Meadows = 0;
		public const int BlackForest = 1;
		public const int Swamp = 2;
		public const int Mountain = 3;
		public const int Plains = 4;
		public const int Mistlands = 5;
		public const int AshLands = 6;
		public const int DeepNorth = 7;

		/// <summary>
		/// The prefab names of the stations quests need, the light vikings carry underground, and the coins and treasure
		/// Haldor trades in
		/// </summary>
		public const string Smelter = "smelter";
		public const string Kiln = "charcoal_kiln";
		public const string BlastFurnace = "blastfurnace";
		public const string EitrRefinery = "eitrrefinery";
		public const string Torch = "Torch";
		public const string Circlet = "HelmetDverger";
		public const string Coins = "Coins";
		public static readonly string[] Treasure = { "Amber", "AmberPearl", "Ruby", "SilverNecklace", "AncientCoin", "AncientGemstoneGreen", "AncientGemstoneOrange", "AncientGemstonePurple", "AncientGemstoneBlack" };

		/// <summary>
		/// What the quests to Haldor buy besides the circlet - the strength belt by its prefab name, and the wider and
		/// deeper pockets, which aren't items, by the keys Haldor sells them under (Trader.TradeItem.m_buyKey)
		/// </summary>
		public const string Belt = VikingUpgrades.BeltPrefab;
		public const string WiderPockets = "invslot1";
		public const string DeeperPockets = "invslot2";

		/// <summary>
		/// The barrel hoops a village's barrels are built back with (see VillageBarrels), which Haldor sells
		/// </summary>
		public const string BarrelHoops = "BarrelRings";

		/// <summary>
		/// The Ymir flesh the vikings' gear takes, which Haldor sells
		/// </summary>
		public const string YmirFlesh = "YmirRemains";

		/// <summary>
		/// The white fireworks Hildir sells, which a city buys for its celebrations - with those of other colors, which
		/// she sells it ready made (see CityFireworks)
		/// </summary>
		public const string Fireworks = "FireworksRocket_White";

		/// <summary>
		/// The spices a Plains, a Mistlands, an Ashlands and a Deep North feast take, which the Bog Witch sells (see CitySpice)
		/// </summary>
		public const string Spice = "SpicePlains";
		public const string MistlandsSpice = "SpiceMistlands";
		public const string AshlandsSpice = "SpiceAshlands";
		public const string DeepNorthSpice = "SpiceDeepNorth";

		/// <summary>
		/// The neck tails a city's poison resistance mead base takes
		/// </summary>
		public const string NeckTail = "NeckTail";

		/// <summary>
		/// The Eternal Pyre every village of the Deep North has (see VillagePyre), the embers it draws to it, which the
		/// vikings pick, the ember charges crafted from them, which blow petrified gammeltrolls apart where no pickaxe
		/// can break them, and the petrified tissue they give
		/// </summary>
		public const string EmberPyre = "piece_FaderEmbers";
		public const string Embers = "FaderEmber";
		public const string EmberCharge = "BombDynamite";
		public const string PetrifiedTissue = "GoldOre";

		/// <summary>
		/// The quests that buy something from a trader - Haldor, Hildir for fireworks, or the Bog Witch for spice
		/// </summary>
		public static readonly QuestKind[] Purchases = { QuestKind.BuyCirclet, QuestKind.BuyBelt, QuestKind.BuyWiderPockets, QuestKind.BuyDeeperPockets, QuestKind.BuyBarrelHoops, QuestKind.BuyYmirFlesh, QuestKind.BuyFireworks, QuestKind.BuySpice, QuestKind.BuyMistlandsSpice, QuestKind.BuyAshlandsSpice, QuestKind.BuyDeepNorthSpice, QuestKind.BuyBait };

		/// <summary>
		/// The quests that bring coins home, which a village short of the coins for what it has to buy goes on - the one
		/// worth the most to it that it can go on (see CoinWorth.Rank)
		/// </summary>
		public static readonly QuestKind[] CoinQuests = { QuestKind.RaidMorkhalla, QuestKind.RaidCharredFortresses, QuestKind.RaidPutridHoles, QuestKind.RaidInfestedMines, QuestKind.RaidBurialChambers, QuestKind.RaidCrypts, QuestKind.RaidFrostCaves, QuestKind.HuntGoblins, QuestKind.HuntTrolls };

		/// <summary>
		/// The fighting quests more vikings than they need go on while at least half the village stays home, for a safer
		/// fight and, but for infested mines, the bosses and the rarest monsters, more to bring home (see
		/// QuestRules.GroupSize)
		/// </summary>
		public static readonly QuestKind[] HalfHomeQuests = { QuestKind.HuntGoblins, QuestKind.HuntGolems, QuestKind.HuntSeekers, QuestKind.RaidPutridHoles, QuestKind.HuntJotnar, QuestKind.RaidInfestedMines, QuestKind.RaidMorkhalla, QuestKind.HuntViles, QuestKind.HuntGjall, QuestKind.HuntElaking, QuestKind.HuntBarka, QuestKind.RaidDeepNorthRuins, QuestKind.GatherTar, QuestKind.KillBonemass, QuestKind.KillModer, QuestKind.KillYagluth, QuestKind.KillQueen, QuestKind.KillFader };

		/// <summary>
		/// The quests whose creatures fly out of a melee weapon's reach, so only vikings with a ranged attack go on them
		/// (see QuestFightGame.FightsFromAfar)
		/// </summary>
		public static readonly QuestKind[] RangedQuests = { QuestKind.HuntGjall };

		/// <summary>
		/// Checks whether only vikings with a ranged attack go on a quest (see RangedQuests)
		/// </summary>
		/// <param name="kind">The quest</param>
		/// <returns>True when only they do</returns>
		public static bool TakesRanged(QuestKind kind)
		{
			return(System.Array.IndexOf(RangedQuests, kind) >= 0);
		}

		/// <summary>
		/// Gets what a quest to Haldor buys - an item's prefab name or the key of the pockets (see WiderPockets)
		/// </summary>
		/// <param name="kind">The quest</param>
		/// <returns>What it buys, or null for a quest that buys nothing</returns>
		public static string Bought(QuestKind kind)
		{
			switch (kind)
			{
				case QuestKind.BuyCirclet:
					return(Circlet);
				case QuestKind.BuyBelt:
					return(Belt);
				case QuestKind.BuyWiderPockets:
					return(WiderPockets);
				case QuestKind.BuyDeeperPockets:
					return(DeeperPockets);
				case QuestKind.BuyBarrelHoops:
					return(BarrelHoops);
				case QuestKind.BuyYmirFlesh:
					return(YmirFlesh);
				case QuestKind.BuyFireworks:
					return(Fireworks);
				case QuestKind.BuySpice:
					return(Spice);
				case QuestKind.BuyMistlandsSpice:
					return(MistlandsSpice);
				case QuestKind.BuyAshlandsSpice:
					return(AshlandsSpice);
				case QuestKind.BuyDeepNorthSpice:
					return(DeepNorthSpice);
				case QuestKind.BuyBait:
					return(MistlandsSupplies.Bait);
				default:
					return(null);
			}
		}

		/// <summary>
		/// Gets the quest that buys something from a trader (see Bought) - fireworks of every color from Hildir, and the
		/// thunderstone a city's show ends with from Haldor on the same trip
		/// </summary>
		/// <param name="bought">The item's prefab name, or the key of the pockets</param>
		/// <returns>The quest, or None for something no quest buys</returns>
		public static QuestKind PurchaseOf(string bought)
		{
			if (CityFireworks.IsBoughtForShow(bought))
			{
				return(QuestKind.BuyFireworks);
			}
			foreach (QuestKind kind in Purchases)
			{
				if (Bought(kind) == bought)
				{
					return(kind);
				}
			}
			return(QuestKind.None);
		}

		/// <summary>
		/// Checks whether a quest buys pockets, which are sewn into the buyer's clothes, so each viking who needs them
		/// goes along itself
		/// </summary>
		/// <param name="kind">The quest</param>
		/// <returns>True when it does</returns>
		public static bool BuysPockets(QuestKind kind)
		{
			return(kind == QuestKind.BuyWiderPockets || kind == QuestKind.BuyDeeperPockets);
		}

		/// <summary>
		/// Checks whether a quest buys something from Haldor
		/// </summary>
		/// <param name="kind">The quest</param>
		/// <returns>True when it does</returns>
		public static bool IsPurchase(QuestKind kind)
		{
			return(Bought(kind) != null);
		}

		/// <summary>
		/// Checks whether a quest trades - selling treasure to a trader, buying something from Haldor, or trading for
		/// food, buying barley or selling a city's excess at another village
		/// </summary>
		/// <param name="kind">The quest</param>
		/// <returns>True when it does</returns>
		public static bool IsTrade(QuestKind kind)
		{
			return(kind == QuestKind.SellTreasure || TradesAtVillage(kind) || IsPurchase(kind));
		}

		/// <summary>
		/// Checks whether a quest trades at another village rather than with a trader - trading for food, a city buying
		/// barley, or selling a city's excess
		/// </summary>
		/// <param name="kind">The quest</param>
		/// <returns>True when it does</returns>
		public static bool TradesAtVillage(QuestKind kind)
		{
			return(BuysAtVillage(kind) || kind == QuestKind.SellExcess);
		}

		/// <summary>
		/// Checks whether a quest buys what it went for at another village, paying for it there (see FoodTrade.Buy) -
		/// trading for food, a city buying barley, or a harbor its supplies
		/// </summary>
		/// <param name="kind">The quest</param>
		/// <returns>True when it does</returns>
		public static bool BuysAtVillage(QuestKind kind)
		{
			return(kind == QuestKind.TradeFood || kind == QuestKind.BuyBarley || kind == QuestKind.BuySupplies);
		}

		/// <summary>
		/// Gets what a quest to Haldor brings home as items - the item it buys, and nothing for pockets, which are sewn
		/// into the buyer's clothes there
		/// </summary>
		/// <param name="kind">The quest</param>
		/// <returns>The item's prefab name, or null</returns>
		public static string BoughtItem(QuestKind kind)
		{
			return((kind == QuestKind.BuyWiderPockets || kind == QuestKind.BuyDeeperPockets) ? null : Bought(kind));
		}

		/// <summary>
		/// The fewest beehives a village has before it no longer goes looking for bees - as many as it builds
		/// </summary>
		public const int HivesWanted = VillageHives.HivesMax;

		/// <summary>
		/// The items the village's own jobs gather in and around it - wood, stone and flint from the ground, resin from
		/// what it picks up, and the food foraging picks. Honey comes from the village's beehives, but only once looking
		/// for bees is no longer an option (see AddQuests)
		/// </summary>
		public static readonly string[] Gathered = { "Wood", "Stone", "Flint", "Resin", "Raspberry", "Blueberries", "Mushroom", "MushroomYellow", "Dandelion", "Thistle", "Cloudberry" };

		/// <summary>
		/// What the Krigen drop that the Deep North's gear takes - leather straps, and the molds of their medium and heavy
		/// armor - which hunting the jotnar and raiding Mörkhalla bring home
		/// </summary>
		public static readonly string[] KrigenDrops = { "Leatherstraps", "MoldArmormediumChest", "MoldArmorMediumLegs", "MoldArmorMediumHelmet", "MoldArmorGoldChest", "MoldArmorGoldLegs", "MoldArmorGoldHelmet" };

		/// <summary>
		/// The molds of the Deep North's weapons and shields, which raiding its ruins brings home - from the buried chests
		/// of its memorial places, the holes the Elaking crawl out of, their trash piles and the timber halls' chests
		/// </summary>
		public static readonly string[] RuinMolds = { "MoldAtgeir", "MoldAxe", "MoldAxe2H", "MoldBow", "MoldCrossbow", "MoldFistweapon", "MoldKnife", "MoldMace", "MoldMace2H", "MoldShieldBuckler", "MoldShieldRound", "MoldShieldTower", "MoldSpear", "MoldSword", "MoldSword2H" };

		/// <summary>
		/// The ways to get each item, by its prefab name, in the order they're tried
		/// </summary>
		public readonly Dictionary<string, List<ResourceSource>> Sources = new Dictionary<string, List<ResourceSource>>();

		/// <summary>
		/// The rules of each quest
		/// </summary>
		public readonly Dictionary<QuestKind, QuestRule> Quests = new Dictionary<QuestKind, QuestRule>();

		/// <summary>
		/// The pickaxes and axes the game has, easiest to make first
		/// </summary>
		public readonly List<ToolEntry> Tools = new List<ToolEntry>();

		/// <summary>
		/// Adds a way to get an item
		/// </summary>
		/// <param name="item">The item's prefab name</param>
		/// <param name="source">The way</param>
		public void Add(string item, ResourceSource source)
		{
			if (!Sources.TryGetValue(item, out List<ResourceSource> list))
			{
				list = new List<ResourceSource>();
				Sources[item] = list;
			}
			list.Add(source);
		}

		/// <summary>
		/// Gets the ways to get an item
		/// </summary>
		/// <param name="item">The item's prefab name</param>
		/// <returns>The ways, empty when there are none</returns>
		public List<ResourceSource> SourcesOf(string item)
		{
			return(Sources.TryGetValue(item, out List<ResourceSource> list) ? list : new List<ResourceSource>());
		}

		/// <summary>
		/// The easiest biome each item can be got in, by its prefab name, or null until it's first asked for (see BiomeOf)
		/// </summary>
		private Dictionary<string, int> biomes;

		/// <summary>
		/// Gets the easiest biome an item can be got in - the easiest of those its quests go from, or the hardest any of
		/// what it's crafted or smelted from takes. Worked out for every item the first time, so the book has to be
		/// filled by then
		/// </summary>
		/// <param name="item">The item's prefab name</param>
		/// <returns>The biome, by VikingGear's order, or -1 for an item the book has no way to get</returns>
		public int BiomeOf(string item)
		{
			if (biomes == null)
			{
				biomes = FindBiomes();
			}
			return(biomes.TryGetValue(item, out int biome) ? biome : -1);
		}

		/// <summary>
		/// Works out the easiest biome each item can be got in, going over the book until nothing gets easier, since an
		/// item's ingredients may be listed after it and items can be made from each other
		/// </summary>
		/// <returns>The biomes, by the items' prefab names, without those the book has no way to get</returns>
		private Dictionary<string, int> FindBiomes()
		{
			Dictionary<string, int> found = new Dictionary<string, int>();
			bool changed = true;
			while (changed)
			{
				changed = false;
				foreach (KeyValuePair<string, List<ResourceSource>> entry in Sources)
				{
					// What's gathered around a village grows in its biome, which its quests know
					bool quested = entry.Value.Exists((ResourceSource source) => source.Kind == SourceKind.Quest);
					foreach (ResourceSource source in entry.Value)
					{
						int biome = ((quested && source.Kind == SourceKind.Gather) ? -1 : SourceBiome(source, found));
						if (biome >= 0 && (!found.TryGetValue(entry.Key, out int known) || biome < known))
						{
							found[entry.Key] = biome;
							changed = true;
						}
					}
				}
			}
			return(found);
		}

		/// <summary>
		/// Works out the easiest biome one way of getting an item can be used in
		/// </summary>
		/// <param name="source">The way</param>
		/// <param name="found">The biomes found so far</param>
		/// <returns>The biome, or -1 while something it takes has none</returns>
		private int SourceBiome(ResourceSource source, Dictionary<string, int> found)
		{
			if (source.Kind == SourceKind.Gather)
			{
				return((source.Station == EmberPyre) ? DeepNorth : Meadows);
			}
			if (source.Kind == SourceKind.Quest)
			{
				return(Quests.TryGetValue(source.Quest, out QuestRule rule) ? rule.BiomeFor(source) : source.MinBiome);
			}
			List<string> takes = source.Ingredients.ConvertAll((KeyValuePair<string, int> ingredient) => ingredient.Key);
			if (source.Kind == SourceKind.Smelt)
			{
				takes.Add(source.From);
				if (source.Fuel != null)
				{
					takes.Add(source.Fuel);
				}
			}
			int hardest = -1;
			foreach (string item in takes)
			{
				if (!found.TryGetValue(item, out int biome))
				{
					return(-1);
				}
				hardest = System.Math.Max(hardest, biome);
			}
			return(hardest);
		}

		/// <summary>
		/// Adds a tool, keeping the list in order of tier
		/// </summary>
		/// <param name="prefab">The tool's prefab name</param>
		/// <param name="kind">Its kind</param>
		/// <param name="tier">Its tier</param>
		public void AddTool(string prefab, ToolKind kind, int tier)
		{
			Tools.RemoveAll((ToolEntry tool) => tool.Prefab == prefab);
			ToolEntry entry = new ToolEntry { Prefab = prefab, Kind = kind, Tier = tier };
			int at = Tools.FindIndex((ToolEntry tool) => tool.Tier > tier);
			Tools.Insert(((at < 0) ? Tools.Count : at), entry);
		}

		/// <summary>
		/// Adds the items the village's jobs gather (see Gathered)
		/// </summary>
		public void AddGathered()
		{
			foreach (string item in Gathered)
			{
				Add(item, new ResourceSource { Kind = SourceKind.Gather });
			}
			// Embers are only picked where the village has an Eternal Pyre drawing them in
			Add(Embers, new ResourceSource { Kind = SourceKind.Gather, Station = EmberPyre, StationLevel = 1 });
		}

		/// <summary>
		/// Adds the quests' rules and the items each brings back - the tool tier of each item's tool left at 0 for the
		/// game's to be read in from its ToolTarget (see ResourceBookGame), and the price of each purchase at 0 for Haldor's
		/// </summary>
		public void AddQuests()
		{
			string[] mining = { Smelter, Kiln };
			// 1-3 hunters, 3-5 from the Plains on, the extras going whenever the village can spare them
			QuestRule hunt = Rule(QuestKind.Hunt, Meadows, 1, 3, 3, false, new string[0]);
			hunt.PlainsMaxVikings = 5;
			hunt.ExtrasJoin = true;
			Rule(QuestKind.Forage, Meadows, 1, 2, 2, false, new string[0]);
			Rule(QuestKind.ChopTrees, Meadows, 1, 2, 3, false, new string[0]);
			Rule(QuestKind.MineStone, Meadows, 1, 2, 3, false, new string[0]);
			Rule(QuestKind.MineCopper, BlackForest, 2, 2, 4, false, mining);
			Rule(QuestKind.MineTin, BlackForest, 2, 2, 4, false, mining);
			Rule(QuestKind.MineSilver, Mountain, 3, 3, 5, false, mining);
			Rule(QuestKind.RaidCrypts, Swamp, 3, 3, 5, true, mining);
			// One viking clears them alone from the Plains on, for as much as 2 bring home (see QuestLoot.Sources)
			Rule(QuestKind.RaidBurialChambers, BlackForest, 2, 1, 2, true, new string[0]).PlainsMaxVikings = 1;
			Rule(QuestKind.HuntTrolls, BlackForest, 3, 3, 3, true, new string[0]);
			Rule(QuestKind.HuntGoblins, Plains, 3, 3, 5, false, new[] { BlastFurnace, Kiln });
			Rule(QuestKind.SellTreasure, Meadows, 2, 2, 2, false, new string[0]);
			Rule(QuestKind.BuyCirclet, BlackForest, 2, 2, 2, false, new string[0]);
			Rule(QuestKind.BuyBelt, BlackForest, 2, 2, 2, false, new string[0]);
			Rule(QuestKind.BuyWiderPockets, Mountain, 2, 2, 2, false, new string[0]);
			Rule(QuestKind.BuyDeeperPockets, Mistlands, 2, 2, 2, false, new string[0]);
			Rule(QuestKind.BuyBarrelHoops, BlackForest, 2, 2, 2, false, new string[0]);
			Rule(QuestKind.BuyFireworks, Meadows, 2, 2, 2, false, new string[0]);
			Rule(QuestKind.TradeFood, Meadows, 2, 2, 2, false, new string[0]);
			Rule(QuestKind.SellExcess, Meadows, 2, 2, 2, false, new string[0]);
			// A city buying the barley its fields hold back to plant with, at a Plains village (see FoodTrade.BarleyToBuy)
			Rule(QuestKind.BuyBarley, Plains, 2, 2, 2, false, new string[0]);
			// A city buying the spice its Plains feasts take from the Bog Witch (see CitySpice)
			Rule(QuestKind.BuySpice, Plains, 2, 2, 2, false, new string[0]);
			// A harbor buying its feasts' spice from her, bait from Haldor and barley, carrots and honey at a Plains village
			// (see MistlandsSupplies)
			Rule(QuestKind.BuyMistlandsSpice, Mistlands, 2, 2, 2, false, new string[0]);
			Rule(QuestKind.BuyBait, Mistlands, 2, 2, 2, false, new string[0]);
			Rule(QuestKind.BuySupplies, Mistlands, 2, 2, 2, false, new string[0]);
			// An Ashlands city and a Deep North city buying their feasts' spice from the Bog Witch
			Rule(QuestKind.BuyAshlandsSpice, AshLands, 2, 2, 2, false, new string[0]);
			Rule(QuestKind.BuyDeepNorthSpice, DeepNorth, 2, 2, 2, false, new string[0]);
			// Eikthyr's altar takes 2 deer trophies to summon him, as the game's offeraltar_deer has it
			QuestRule eikthyr = Rule(QuestKind.KillEikthyr, Meadows, 2, 2, 2, false, new string[0]);
			eikthyr.Offering = "TrophyDeer";
			eikthyr.OfferingCount = 2;
			Rule(QuestKind.FindBees, Meadows, 1, 1, 1, false, new string[0]).HivesBelow = HivesWanted;
			Rule(QuestKind.HuntGhosts, BlackForest, 2, 2, 2, true, new string[0]);
			Rule(QuestKind.RaidFrostCaves, Mountain, 3, 3, 3, true, new string[0]);
			// Getting resin for the village's torches - greylings from the Meadows on, greydwarfs from the Black Forest on
			Rule(QuestKind.HuntGreylings, Meadows, 2, 2, 2, false, new string[0]);
			Rule(QuestKind.HuntGreydwarfs, BlackForest, 2, 3, 3, false, new string[0]);
			// Getting what the trinkets vikings wear take (see AdrenalineTrinkets) - ancient seeds from greydwarf nests,
			// and the trophies and parts of each biome's monsters
			Rule(QuestKind.RaidGreydwarfNests, BlackForest, 2, 3, 3, false, new string[0]);
			Rule(QuestKind.HuntFenrings, Mountain, 2, 3, 3, false, new string[0]);
			Rule(QuestKind.HuntGolems, Mountain, 3, 3, 4, false, new string[0]);
			Rule(QuestKind.HuntSeekers, Mistlands, 3, 3, 4, false, new string[0]);
			Rule(QuestKind.RaidPutridHoles, AshLands, 3, 3, 4, true, new string[0]);
			Rule(QuestKind.HuntLavaBlobs, AshLands, 2, 3, 3, false, new string[0]);
			Rule(QuestKind.HuntJotnar, DeepNorth, 3, 3, 4, false, new string[0]);
			Rule(QuestKind.HuntMoles, DeepNorth, 2, 3, 3, false, new string[0]);
			// Raiding the places of the Mistlands on that hold the most coins - infested mines, charred fortresses, whose 4
			// chests take 4 vikings, and Mörkhalla
			Rule(QuestKind.RaidInfestedMines, Mistlands, 4, 4, 5, true, new string[0]);
			Rule(QuestKind.RaidCharredFortresses, AshLands, 4, 4, 4, false, new string[0]);
			Rule(QuestKind.RaidMorkhalla, DeepNorth, 3, 3, 4, true, new string[0]);
			// Getting what the vikings' gear takes that nothing else brings home - the hides, roots and parts of each
			// biome's monsters, soft tissue mined for the eitr refinery, Ymir flesh from Haldor, the Ashlands sea's
			// serpents, sailed out to in the village's boat, the molds in the Deep North's ruins, and petrified tissue for
			// the blast furnace, blown out of petrified gammeltrolls with a whole vein's ember charges (see GoldBlasts)
			Rule(QuestKind.HuntBears, BlackForest, 3, 3, 3, false, new string[0]);
			Rule(QuestKind.HuntViles, Plains, 3, 3, 4, false, new string[0]);
			Rule(QuestKind.HuntAbominations, Swamp, 3, 3, 3, false, new string[0]);
			Rule(QuestKind.HuntWrithans, Swamp, 2, 3, 3, false, new string[0]);
			Rule(QuestKind.HuntGjall, Mistlands, 3, 3, 4, false, new string[0]);
			Rule(QuestKind.HuntElaking, DeepNorth, 3, 3, 4, false, new string[0]);
			Rule(QuestKind.HuntBarka, DeepNorth, 3, 3, 4, false, new string[0]);
			Rule(QuestKind.MineSoftTissue, Mistlands, 3, 3, 5, false, new[] { EitrRefinery });
			Rule(QuestKind.BuyYmirFlesh, BlackForest, 2, 2, 2, false, new string[0]);
			Rule(QuestKind.HuntSerpents, AshLands, 4, 4, 4, false, new string[0]);
			Rule(QuestKind.RaidDeepNorthRuins, DeepNorth, 3, 3, 4, false, new string[0]);
			Rule(QuestKind.GatherTar, Plains, 3, 3, 4, false, new string[0]);
			Rule(QuestKind.CollectSap, Mistlands, 2, 2, 2, false, new[] { SapExtractors.Station });
			Rule(QuestKind.FetchHook, Mistlands, 1, 1, 1, false, new[] { HarborValkyries.Station });
			QuestRule blast = Rule(QuestKind.BlastGold, DeepNorth, 3, 3, 3, false, new[] { BlastFurnace, Kiln });
			blast.Offering = EmberCharge;
			blast.OfferingCount = GoldBlasts.ChargesPerVein;
			// Killing the bosses whose drops a village piece takes, which go into the village's hidden store (see
			// BossStore), none of which takes what a player summons them with (see BossItems)
			Rule(QuestKind.KillElder, BlackForest, 3, 3, 3, false, new string[0]);
			Rule(QuestKind.KillBonemass, Swamp, 3, 3, 4, false, new string[0]);
			Rule(QuestKind.KillModer, Mountain, 3, 3, 4, false, new string[0]);
			Rule(QuestKind.KillYagluth, Plains, 4, 4, 5, false, new string[0]);
			Rule(QuestKind.KillQueen, Mistlands, 4, 4, 5, true, new string[0]);
			Rule(QuestKind.KillFader, AshLands, 4, 4, 5, false, new string[0]);
			foreach (QuestKind kind in HalfHomeQuests)
			{
				Quests[kind].HalfStayHome = true;
			}
			Brings("CryptKey", QuestKind.KillElder, BlackForest);
			Brings("Wishbone", QuestKind.KillBonemass, Swamp);
			Brings("DragonTear", QuestKind.KillModer, Mountain);
			Brings("YagluthDrop", QuestKind.KillYagluth, Plains);
			Brings("QueenDrop", QuestKind.KillQueen, Mistlands);
			Brings("FaderDrop", QuestKind.KillFader, AshLands);
			Brings("RawMeat", QuestKind.Hunt, Meadows);
			Brings("LeatherScraps", QuestKind.Hunt, Meadows);
			Brings("DeerHide", QuestKind.Hunt, Meadows);
			Brings("DeerMeat", QuestKind.Hunt, Meadows);
			Brings("Feathers", QuestKind.Hunt, Meadows);
			Brings("TrophyDeer", QuestKind.Hunt, Meadows);
			Brings("WolfPelt", QuestKind.Hunt, Mountain);
			Brings("LoxPelt", QuestKind.Hunt, Plains);
			// The bloodbags a city's Brewer makes the medium healing mead base with, dropped by the Swamp hunt's leeches
			Brings("Bloodbag", QuestKind.Hunt, Swamp);
			// The neck tails its poison resistance mead base takes
			Brings(NeckTail, QuestKind.Hunt, Meadows);
			Brings("Raspberry", QuestKind.Forage, Meadows);
			Brings("Mushroom", QuestKind.Forage, Meadows);
			Brings("Dandelion", QuestKind.Forage, Meadows);
			Brings(QuestLoot.Flint, QuestKind.Forage, Meadows);
			Brings("Blueberries", QuestKind.Forage, BlackForest);
			Brings("Thistle", QuestKind.Forage, BlackForest);
			Brings("TurnipSeeds", QuestKind.Forage, Swamp);
			Brings("OnionSeeds", QuestKind.Forage, Mountain);
			Brings("Cloudberry", QuestKind.Forage, Plains);
			Brings(QuestLoot.JotunPuffs, QuestKind.Forage, Mistlands);
			Brings(QuestLoot.Magecap, QuestKind.Forage, Mistlands);
			Brings(CityFood.Fiddlehead, QuestKind.Forage, AshLands);
			Brings(CityFood.SmokePuff, QuestKind.Forage, AshLands);
			Brings(CityFood.Lingonberry, QuestKind.Forage, DeepNorth);
			Chops("Wood", Meadows, "Beech1");
			Chops("FineWood", Meadows, "Birch1");
			Chops("RoundLog", BlackForest, "Pinetree_01");
			Chops("ElderBark", Swamp, "SwampTree1");
			Chops("YggdrasilWood", Mistlands, "YggaShoot1");
			Chops("Blackwood", AshLands, "AshlandsTree1");
			Chops("Frostwood", DeepNorth, "Pinetree_Snow");
			// The boulders standing about the Meadows and the Black Forest, broken into the pieces a pickaxe mines stone from
			Mines("Stone", QuestKind.MineStone, Meadows, "Rock_3_frac");
			Mines("CopperOre", QuestKind.MineCopper, BlackForest, "rock4_copper");
			Mines("TinOre", QuestKind.MineTin, BlackForest, "MineRock_Tin");
			Mines("SilverOre", QuestKind.MineSilver, Mountain, "silvervein");
			Mines("IronScrap", QuestKind.RaidCrypts, Swamp, "mudpile2");
			Mines("Softtissue", QuestKind.MineSoftTissue, Mistlands, "giant_brain");
			Brings("MushroomYellow", QuestKind.RaidCrypts, Swamp);
			Brings("SurtlingCore", QuestKind.RaidBurialChambers, BlackForest);
			Brings("BoneFragments", QuestKind.RaidBurialChambers, BlackForest);
			Brings("Amber", QuestKind.RaidBurialChambers, BlackForest);
			Brings("AmberPearl", QuestKind.RaidBurialChambers, BlackForest);
			Brings("Ruby", QuestKind.RaidBurialChambers, BlackForest);
			Brings(Coins, QuestKind.RaidBurialChambers, BlackForest);
			Brings(Coins, QuestKind.RaidFrostCaves, Mountain);
			Brings(Coins, QuestKind.RaidCrypts, Swamp);
			Brings(Coins, QuestKind.HuntTrolls, BlackForest);
			Brings(Coins, QuestKind.HuntGoblins, Plains);
			Brings(Coins, QuestKind.RaidInfestedMines, Mistlands);
			Brings(Coins, QuestKind.RaidPutridHoles, AshLands);
			Brings(Coins, QuestKind.RaidCharredFortresses, AshLands);
			Brings(Coins, QuestKind.RaidMorkhalla, DeepNorth);
			Brings("MushroomYellow", QuestKind.RaidBurialChambers, BlackForest);
			Brings("MushroomYellow", QuestKind.HuntTrolls, BlackForest);
			Brings("Ruby", QuestKind.HuntTrolls, BlackForest);
			Brings("TrollHide", QuestKind.HuntTrolls, BlackForest);
			Brings("Resin", QuestKind.HuntGreylings, Meadows);
			Brings("Resin", QuestKind.HuntGreydwarfs, BlackForest);
			// Any axe cuts the trees that give the most resin (see QuestTargets.TreeBiome)
			Chops("Resin", Meadows, "Pinetree_01");
			Brings("GreydwarfEye", QuestKind.HuntGreydwarfs, BlackForest);
			Brings("BlackMetalScrap", QuestKind.HuntGoblins, Plains);
			Brings(Circlet, QuestKind.BuyCirclet, BlackForest);
			Brings(Belt, QuestKind.BuyBelt, BlackForest);
			Brings(BarrelHoops, QuestKind.BuyBarrelHoops, BlackForest);
			Brings("HardAntler", QuestKind.KillEikthyr, Meadows);
			Brings("QueenBee", QuestKind.FindBees, Meadows);
			Brings("Honey", QuestKind.FindBees, Meadows);
			Brings("Ectoplasm", QuestKind.HuntGhosts, BlackForest);
			Brings("JuteRed", QuestKind.RaidFrostCaves, Mountain);
			Brings("Crystal", QuestKind.RaidFrostCaves, Mountain);
			Brings("Obsidian", QuestKind.RaidFrostCaves, Mountain);
			Brings("WolfFang", QuestKind.RaidFrostCaves, Mountain);
			Brings("TrophyUlv", QuestKind.RaidFrostCaves, Mountain);
			Brings("TrophyCultist", QuestKind.RaidFrostCaves, Mountain);
			// What the trinkets take that a hunt brings home - the prey that drops it is already hunted
			Brings("TrophyLeech", QuestKind.Hunt, Swamp);
			Brings("WolfFang", QuestKind.Hunt, Mountain);
			Brings("TrophyLox", QuestKind.Hunt, Plains);
			Brings("ScaleHide", QuestKind.Hunt, Mistlands);
			Brings("TrophyMoose", QuestKind.Hunt, DeepNorth);
			// The seeds go into the village's hidden store, only as many as Heart of the Forest takes (see BossStore.SeedRoom)
			Brings(BossStore.Seed, QuestKind.RaidGreydwarfNests, BlackForest);
			Brings("TrophyGreydwarfShaman", QuestKind.RaidGreydwarfNests, BlackForest);
			Brings("TrophyFenring", QuestKind.HuntFenrings, Mountain);
			Brings("TrophySGolem", QuestKind.HuntGolems, Mountain);
			Brings("Mandible", QuestKind.HuntSeekers, Mistlands);
			Brings("TrophySeeker", QuestKind.HuntSeekers, Mistlands);
			Brings("MoltenCore", QuestKind.RaidPutridHoles, AshLands);
			Brings("TrophyMorgen", QuestKind.RaidPutridHoles, AshLands);
			Brings("SulfurStone", QuestKind.HuntLavaBlobs, AshLands);
			Brings("NornThread", QuestKind.HuntJotnar, DeepNorth);
			Brings("TrophyJotunWitch", QuestKind.HuntJotnar, DeepNorth);
			Brings("MoleClaws", QuestKind.HuntMoles, DeepNorth);
			// What the vikings' gear takes that a quest already brings home from what it fights or loots - the prey hunted
			// there, a crypt's chests, draugr elites and blobs, seekers, Morgen, the Charred and the Krigen
			Brings("FreezeGland", QuestKind.Hunt, Mountain);
			Brings("TrophyWolf", QuestKind.Hunt, Mountain);
			Brings("Needle", QuestKind.Hunt, Plains);
			Brings("AskHide", QuestKind.Hunt, AshLands);
			Brings("MooseHide", QuestKind.Hunt, DeepNorth);
			Brings("MooseSinew", QuestKind.Hunt, DeepNorth);
			Brings("SealHide", QuestKind.Hunt, DeepNorth);
			Brings("Ooze", QuestKind.RaidCrypts, Swamp);
			Brings("Chain", QuestKind.RaidCrypts, Swamp);
			Brings("TrophyDraugrElite", QuestKind.RaidCrypts, Swamp);
			Brings("Carapace", QuestKind.HuntSeekers, Mistlands);
			Brings("Carapace", QuestKind.RaidInfestedMines, Mistlands);
			// What a harbor's food and meads take (see HarborMines)
			Brings(HarborMines.RoyalJelly, QuestKind.RaidInfestedMines, Mistlands);
			Brings(HarborMines.BloodClot, QuestKind.RaidInfestedMines, Mistlands);
			// The flight for one comes first, as it takes one viking a few minutes, and a raid when no valkyrie can go
			Brings(SpireHooks.Hook, QuestKind.FetchHook, Mistlands);
			Brings(SpireHooks.Hook, QuestKind.RaidInfestedMines, Mistlands);
			Brings("CharredBone", QuestKind.RaidCharredFortresses, AshLands);
			Brings("CharredBone", QuestKind.RaidPutridHoles, AshLands);
			Brings("FlametalOreNew", QuestKind.RaidCharredFortresses, AshLands);
			Brings("MorgenSinew", QuestKind.RaidPutridHoles, AshLands);
			Brings("MorgenHeart", QuestKind.RaidPutridHoles, AshLands);
			foreach (string krigen in KrigenDrops)
			{
				Brings(krigen, QuestKind.HuntJotnar, DeepNorth);
				Brings(krigen, QuestKind.RaidMorkhalla, DeepNorth);
			}
			Brings("GemstoneRed", QuestKind.RaidCharredFortresses, AshLands);
			Brings("WolfHairBundle", QuestKind.RaidFrostCaves, Mountain);
			Brings("BjornHide", QuestKind.HuntBears, BlackForest);
			Brings("BjornPaw", QuestKind.HuntBears, BlackForest);
			Brings("TrophyBjorn", QuestKind.HuntBears, BlackForest);
			Brings("BjornHide", QuestKind.HuntViles, Plains);
			Brings("UndeadBjornRibcage", QuestKind.HuntViles, Plains);
			Brings("TrophyBjornUndead", QuestKind.HuntViles, Plains);
			Brings("Root", QuestKind.HuntAbominations, Swamp);
			Brings("Guck", QuestKind.HuntAbominations, Swamp);
			Brings("TrophyAbomination", QuestKind.HuntAbominations, Swamp);
			Brings("WrithanRoots", QuestKind.HuntWrithans, Swamp);
			Brings("TrophyWrithan", QuestKind.HuntWrithans, Swamp);
			Brings("Bilebag", QuestKind.HuntGjall, Mistlands);
			Brings("TrophyGjall", QuestKind.HuntGjall, Mistlands);
			Brings("ElakingHairBundle", QuestKind.HuntElaking, DeepNorth);
			Brings("TrophyElaking", QuestKind.HuntElaking, DeepNorth);
			Brings("BarkaBranch", QuestKind.HuntBarka, DeepNorth);
			Brings("TrophyBarka", QuestKind.HuntBarka, DeepNorth);
			Brings(YmirFlesh, QuestKind.BuyYmirFlesh, BlackForest);
			Brings(Spice, QuestKind.BuySpice, Plains);
			Brings(MistlandsSpice, QuestKind.BuyMistlandsSpice, Mistlands);
			Brings(AshlandsSpice, QuestKind.BuyAshlandsSpice, AshLands);
			Brings(DeepNorthSpice, QuestKind.BuyDeepNorthSpice, DeepNorth);
			Brings(MistlandsSupplies.Bait, QuestKind.BuyBait, Mistlands);
			Brings("BonemawSerpentTooth", QuestKind.HuntSerpents, AshLands);
			Brings("TrophyBonemawSerpent", QuestKind.HuntSerpents, AshLands);
			foreach (string mold in RuinMolds)
			{
				Brings(mold, QuestKind.RaidDeepNorthRuins, DeepNorth);
			}
			Brings(PetrifiedTissue, QuestKind.BlastGold, DeepNorth);
			Brings("Tar", QuestKind.GatherTar, Plains);
			Brings("TrophyGrowth", QuestKind.GatherTar, Plains);
			Brings(SapExtractors.Sap, QuestKind.CollectSap, Mistlands);
			Add("Honey", new ResourceSource { Kind = SourceKind.Gather });
		}

		/// <summary>
		/// Adds a quest's rule
		/// </summary>
		/// <param name="kind">The quest</param>
		/// <param name="biome">The easiest biome a village going on it can be</param>
		/// <param name="vikings">How many vikings go</param>
		/// <param name="plainsVikings">How many go from the Plains on</param>
		/// <param name="max">The most that can go, with more tools or when the village can spare them</param>
		/// <param name="light">Whether it goes underground and takes a torch or circlet</param>
		/// <param name="stations">The stations the village has to have</param>
		/// <returns>The rule</returns>
		private QuestRule Rule(QuestKind kind, int biome, int vikings, int plainsVikings, int max, bool light, string[] stations)
		{
			QuestRule rule = new QuestRule { Kind = kind, MinBiome = biome, Vikings = vikings, PlainsVikings = plainsVikings, MaxVikings = max, NeedsLight = light, Stations = stations };
			Quests[kind] = rule;
			return(rule);
		}

		/// <summary>
		/// Adds an item a quest brings back that takes no tool
		/// </summary>
		/// <param name="item">The item's prefab name</param>
		/// <param name="quest">The quest</param>
		/// <param name="biome">The easiest biome a village going for it can be</param>
		private void Brings(string item, QuestKind quest, int biome)
		{
			Add(item, new ResourceSource { Kind = SourceKind.Quest, Quest = quest, MinBiome = biome });
		}

		/// <summary>
		/// Adds an item chopping trees brings back, which takes an axe that can cut the tree it comes from
		/// </summary>
		/// <param name="item">The item's prefab name</param>
		/// <param name="biome">The easiest biome a village going for it can be</param>
		/// <param name="tree">The tree's prefab name</param>
		private void Chops(string item, int biome, string tree)
		{
			Add(item, new ResourceSource { Kind = SourceKind.Quest, Quest = QuestKind.ChopTrees, MinBiome = biome, Tool = ToolKind.Axe, ToolTarget = tree });
		}

		/// <summary>
		/// Adds an ore or scrap a quest mines, which takes a pickaxe that can break the rock it comes from
		/// </summary>
		/// <param name="item">The item's prefab name</param>
		/// <param name="quest">The quest</param>
		/// <param name="biome">The easiest biome a village going for it can be</param>
		/// <param name="rock">The rock's prefab name</param>
		private void Mines(string item, QuestKind quest, int biome, string rock)
		{
			Add(item, new ResourceSource { Kind = SourceKind.Quest, Quest = quest, MinBiome = biome, Tool = ToolKind.Pickaxe, ToolTarget = rock });
		}

		/// <summary>
		/// Gets a quest's rule
		/// </summary>
		/// <param name="kind">The quest</param>
		/// <returns>The rule, or null when the book has none</returns>
		public QuestRule RuleOf(QuestKind kind)
		{
			return(Quests.TryGetValue(kind, out QuestRule rule) ? rule : null);
		}
	}
}
