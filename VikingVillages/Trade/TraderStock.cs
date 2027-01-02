using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// What a wandering merchant trades - the lists of what it sells and buys by the village's biome, how many it
	/// starts with, the set each trade is made in and what a set costs, the same both ways (see TRADER.md)
	/// </summary>
	/// <remarks>
	/// A village gets the list for every biome, its own biome's list, and each "and harder" list from an easier biome
	/// or its own - so a Swamp merchant doesn't sell the Meadows' raspberries, though it buys them, as it buys everything
	/// a merchant of an easier biome sells and the trophies one buys (see LinesFor), and the protection and battle idols
	/// of its biome's tier and every easier one (see Idols). What a merchant only buys starts with none in stock, and once
	/// sold to it can be bought back like the rest
	/// </remarks>
	internal static class TraderStock
	{
		/// <summary>
		/// The biomes by their indexes in VikingGear's tables, easiest first
		/// </summary>
		internal const int Meadows = 0;
		internal const int BlackForest = 1;
		internal const int Swamp = 2;
		internal const int Mountains = 3;
		internal const int Plains = 4;
		internal const int Mistlands = 5;
		internal const int Ashlands = 6;
		internal const int DeepNorth = 7;

		/// <summary>
		/// How many of fishing bait a set holds, as Haldor sells it
		/// </summary>
		internal const int BaitSet = 20;

		/// <summary>
		/// Which biomes a list is for - every biome, one alone, or one and every harder biome
		/// </summary>
		internal enum Reach
		{
			Every,
			Only,
			AndHarder
		}

		/// <summary>
		/// One thing a merchant trades - the item's prefab, how much of it the merchant starts with, in whole stacks or
		/// in items, whether it only buys it, what one of it costs in coins, and whether it's only traded while Zombie
		/// Apocalypse runs in the world
		/// </summary>
		internal class Line
		{
			public string Prefab;
			public int Stacks;
			public int Count;
			public bool BuyOnly;
			public float Price;
			public bool Zombies;

			/// <summary>
			/// How many of it one trade is for, or 0 to go by its stack (see SetSize)
			/// </summary>
			public int Set;

			/// <summary>
			/// Whether the merchant always comes with all of what it starts with, rather than a random share of it (see
			/// StartLeast)
			/// </summary>
			public bool Full;

			/// <summary>
			/// Copies the line
			/// </summary>
			/// <returns>The copy</returns>
			public Line Copy()
			{
				return(new Line { Prefab = Prefab, Stacks = Stacks, Count = Count, BuyOnly = BuyOnly, Price = Price, Zombies = Zombies, Set = Set, Full = Full });
			}
		}

		/// <summary>
		/// A list of what a merchant trades, and the biomes it's for
		/// </summary>
		internal class StockList
		{
			public Reach Reach;
			public int Biome;
			public Line[] Lines;
		}

		/// <summary>
		/// Makes a line the merchant starts with whole stacks of
		/// </summary>
		/// <param name="prefab">The item's prefab</param>
		/// <param name="stacks">How many stacks</param>
		/// <param name="price">What one of it costs</param>
		/// <returns>The line</returns>
		private static Line Stack(string prefab, int stacks, float price)
		{
			return(new Line { Prefab = prefab, Stacks = stacks, Price = price });
		}

		/// <summary>
		/// Makes a line the merchant starts with a number of
		/// </summary>
		/// <param name="prefab">The item's prefab</param>
		/// <param name="count">How many</param>
		/// <param name="price">What one of it costs</param>
		/// <returns>The line</returns>
		private static Line Count(string prefab, int count, float price)
		{
			return(new Line { Prefab = prefab, Count = count, Price = price });
		}

		/// <summary>
		/// Makes a line the merchant only buys - traded in whole stacks, or one at a time for what goes in sets of one
		/// </summary>
		/// <param name="prefab">The item's prefab</param>
		/// <param name="price">What one of it costs</param>
		/// <returns>The line</returns>
		private static Line Buys(string prefab, float price)
		{
			return(new Line { Prefab = prefab, BuyOnly = true, Price = price });
		}

		/// <summary>
		/// Makes a line the merchant only buys, one at a time whatever its stack
		/// </summary>
		/// <param name="prefab">The item's prefab</param>
		/// <param name="price">What one of it costs</param>
		/// <returns>The line</returns>
		private static Line BuysEach(string prefab, float price)
		{
			return(new Line { Prefab = prefab, Count = 1, BuyOnly = true, Price = price });
		}

		/// <summary>
		/// Marks a line as something a merchant always comes with all of, traded a set at a time small enough for a city to
		/// top up what it keeps
		/// </summary>
		/// <param name="line">The line</param>
		/// <param name="set">How many one trade is for</param>
		/// <returns>The line, marked</returns>
		private static Line Supply(Line line, int set)
		{
			line.Full = true;
			line.Set = set;
			return(line);
		}

		/// <summary>
		/// Marks a line as only traded while Zombie Apocalypse runs in the world, like the silver arrows that hurt its
		/// zombies most
		/// </summary>
		/// <param name="line">The line</param>
		/// <returns>The line, marked</returns>
		private static Line WithZombies(Line line)
		{
			line.Zombies = true;
			return(line);
		}

		/// <summary>
		/// Makes the list of the protection and battle idols of a tier, which a merchant of the biome the tier belongs to
		/// buys, and every harder one - the Wooden idols in the Meadows to the Bloodgold idols in the Deep North, each
		/// worth IdolPrice more a tier
		/// </summary>
		/// <param name="tier">The idols' tier, the same as their biome's index, from 0 for the Wooden idols</param>
		/// <returns>The list</returns>
		private static StockList Idols(int tier)
		{
			float price = IdolPrice * (tier + 1);
			return(For(Reach.AndHarder, tier, BuysEach("Upgrader" + tier + "Armor", price), BuysEach("Upgrader" + tier + "Weapon", price)));
		}

		/// <summary>
		/// What a Wooden protection or battle idol sells for, and how much more one of each tier above is worth - the game
		/// gives them no value of their own
		/// </summary>
		internal const float IdolPrice = 20f;

		/// <summary>
		/// Makes a list of what a merchant trades
		/// </summary>
		/// <param name="reach">Which biomes it's for</param>
		/// <param name="biome">The biome, unless it's for every biome</param>
		/// <param name="lines">What's on it</param>
		/// <returns>The list</returns>
		private static StockList For(Reach reach, int biome, params Line[] lines)
		{
			return(new StockList { Reach = reach, Biome = biome, Lines = lines });
		}

		/// <summary>
		/// Treasure, which "Sell Treasure" sells, and what it's worth - what the game says it is, as Haldor pays
		/// </summary>
		internal static readonly Dictionary<string, int> Treasure = new Dictionary<string, int>
		{
			{ "Amber", 5 },
			{ "AmberPearl", 10 },
			{ "Ruby", 20 },
			{ "SilverNecklace", 30 },
			{ "AncientCoin", 10 },
			{ "AncientGemstoneGreen", 55 },
			{ "AncientGemstoneOrange", 95 },
			{ "AncientGemstonePurple", 135 },
			{ "AncientGemstoneBlack", 175 }
		};

		/// <summary>
		/// Checks whether an item is a trophy, by how the game names their prefabs
		/// </summary>
		/// <param name="prefab">The item's prefab name</param>
		/// <returns>True when it is</returns>
		internal static bool IsTrophy(string prefab)
		{
			return(prefab.StartsWith("Trophy", System.StringComparison.Ordinal));
		}

		/// <summary>
		/// Every list of what a merchant trades. The Black Forest's trolls drop TrophyFrostTroll, whatever its name says
		/// </summary>
		internal static readonly StockList[] Lists = new StockList[]
		{
			For(Reach.Every, Meadows,
				Stack("Stone", 2, 1f), Stack("Wood", 2, 1f), Stack("Resin", 2, 2f), Stack("Feathers", 1, 2f), Count("Torch", 5, 10f), Stack("Pukeberries", 1, 1f),
				Count("Ruby", 10, 20f), Count("Amber", 10, 5f), Count("AmberPearl", 10, 10f), Count("SilverNecklace", 10, 30f), Stack("LeatherScraps", 1, 2f), Stack("Coal", 1, 2f),
				Buys("AncientCoin", 10f), Buys("AncientGemstoneGreen", 55f), Buys("AncientGemstoneOrange", 95f), Buys("AncientGemstonePurple", 135f), Buys("AncientGemstoneBlack", 175f)),
			For(Reach.Only, Meadows,
				Count("AxeStone", 3, 20f), Count("KnifeFlint", 1, 20f), Count("DeerHide", 20, 3f), Stack("ArrowWood", 2, 1f), Stack("ArrowFire", 2, 2f), Stack("ArrowFlint", 2, 2f),
				Stack("Raspberry", 1, 2f), Stack("Mushroom", 1, 2f), Stack("Dandelion", 1, 2f), Stack("Honey", 1, 3f), Stack("CookedMeat", 1, 5f), Count("Acorn", 3, 10f), Count("BeechSeeds", 10, 2f), Count("BirchSeeds", 10, 3f),
				Count("QueenBee", 2, 200f),
				Buys("NeckTailGrilled", 4f), Buys("CookedDeerMeat", 6f), Buys("TrophyBoar", 5f), Buys("TrophyDeer", 5f), Buys("TrophyNeck", 5f), Buys("HardAntler", 30f)),
			For(Reach.Only, BlackForest,
				Count("Copper", 10, 10f), Count("Tin", 10, 8f), Count("KnifeCopper", 1, 60f), Stack("ArrowFlint", 2, 2f), Stack("ArrowFire", 2, 2f), Stack("ArrowBronze", 2, 3f),
				Stack("Blueberries", 1, 2f), Stack("Carrot", 1, 4f), Stack("MinceMeatSauce", 1, 12f), Count("FirCone", 10, 3f), Count("PineCone", 10, 3f), Count("CarrotSeeds", 10, 5f), Stack("Thistle", 1, 3f),
				Count("MeadHealthMinor", 5, 12f), Count("MeadStaminaMinor", 5, 12f), Count("BjornHide", 10, 8f), Count("TrollHide", 10, 10f), Count("MushroomYellow", 50, 4f),
				Buys("CookedBjornMeat", 10f), Buys("TrophyGreydwarf", 5f), Buys("TrophyGreydwarfBrute", 15f), Buys("TrophyGreydwarfShaman", 10f), Buys("TrophyFrostTroll", 40f),
				Buys("TrophyBjorn", 25f), Buys("TrophySkeleton", 10f), Buys("TrophySkeletonPoison", 40f), Buys("TrophyGhost", 30f), Buys("BjornPaw", 6f), Buys("AncientSeed", 15f)),
			For(Reach.AndHarder, BlackForest,
				Count("HelmetDverger", 1, 620f), Count("BeltStrength", 1, 950f), Count("FishingRod", 1, 350f), Count("FishingBait", 2 * BaitSet, 0.5f), Count("AxeBronze", 2, 150f),
				Stack("GreydwarfEye", 1, 2f), Stack("RoundLog", 1, 2f), Stack("FineWood", 1, 2f), Count("SurtlingCore", 5, 15f)),
			For(Reach.Only, Swamp,
				Count("Iron", 10, 20f), Stack("ArrowIron", 2, 5f), Stack("ArrowPoison", 2, 5f), Stack("Turnip", 1, 5f), Stack("TurnipStew", 1, 15f), Stack("Sausages", 1, 15f),
				Count("FirCone", 10, 3f), Count("TurnipSeeds", 10, 6f), Stack("ElderBark", 1, 3f), Count("VineGreenSeeds", 10, 65f / 3f), Count("Root", 10, 10f),
				Count("MeadHealthMedium", 5, 25f), Count("MeadStaminaMinor", 5, 12f), Count("MeadPoisonResist", 5, 20f),
				Buys("TrophyAbomination", 60f), Buys("TrophyBlob", 10f), Buys("TrophyDraugr", 15f), Buys("TrophyDraugrElite", 25f), Buys("TrophyLeech", 10f), Buys("TrophySurtling", 15f),
				Buys("TrophyWraith", 40f), Buys("TrophySkeleton", 10f), Buys("TrophyWrithan", 30f), Buys("WitheredBone", 20f), Buys("CryptKey", 50f)),
			For(Reach.AndHarder, Swamp,
				Count("Chain", 10, 100f), Count("MeadFrostResist", 5, 25f)),
			For(Reach.Only, Mountains,
				Count("Silver", 10, 30f), Stack("ArrowObsidian", 2, 5f), Stack("ArrowFrost", 2, 6f), Stack("Onion", 1, 6f), Stack("OnionSoup", 1, 18f), Stack("WolfMeatSkewer", 1, 20f),
				Count("FirCone", 10, 3f), Count("OnionSeeds", 10, 7f), Stack("Obsidian", 1, 3f), Count("FreezeGland", 10, 5f), Count("WolfPelt", 10, 6f),
				Count("MeadHealthMedium", 5, 25f), Count("MeadStaminaMinor", 5, 12f),
				Buys("TrophyCultist", 40f), Buys("TrophyHatchling", 20f), Buys("TrophyFenring", 30f), Buys("TrophySGolem", 50f), Buys("TrophyUlv", 30f), Buys("TrophyWolf", 15f),
				Buys("WolfClaw", 15f), Buys("WolfHairBundle", 10f), Buys("WolfFang", 4f), Buys("DragonEgg", 100f), Buys("Wishbone", 300f)),
			For(Reach.AndHarder, Mountains,
				Count("Iron", 20, 20f), Stack("Crystal", 1, 6f), Stack("JuteRed", 1, 15f), WithZombies(Stack("ArrowSilver", 2, 6f))),
			For(Reach.Only, Plains,
				Count("BlackMetal", 10, 40f), Stack("ArrowNeedle", 2, 7f), Stack("Bread", 1, 25f), Stack("CookedLoxMeat", 1, 20f),
				Count("BirchSeeds", 10, 3f), Count("Barley", 10, 6f), Count("Flax", 10, 6f), Stack("LinenThread", 1, 12f), Stack("Needle", 1, 3f), Count("MeadHealthMedium", 5, 25f),
				Buys("Cloudberry", 2f), Buys("CookedChickenMeat", 20f), Buys("TrophyDeathsquito", 20f), Buys("TrophyGoblin", 15f), Buys("TrophyGoblinBrute", 40f), Buys("TrophyGoblinShaman", 30f), Buys("TrophyGrowth", 25f),
				Buys("TrophyLox", 30f), Buys("TrophyBjornUndead", 40f), Buys("LoxPelt", 8f), BuysEach("GoblinTotem", 100f), Buys("YagluthDrop", 100f)),
			For(Reach.AndHarder, Plains,
				Stack("Tar", 1, 3f), Count("MeadStaminaMedium", 5, 25f)),
			For(Reach.Only, Mistlands,
				Stack("YggdrasilWood", 1, 4f), Stack("Sap", 1, 8f), Stack("Softtissue", 1, 6f), Stack("ScaleHide", 1, 8f), Stack("ArrowCarapace", 2, 8f), Stack("BoltCarapace", 2, 8f), Stack("BoltBlackmetal", 2, 8f),
				Stack("CookedHareMeat", 1, 20f), Stack("Salad", 1, 25f), Stack("MushroomJotunPuffs", 1, 8f), Stack("SeekerAspic", 1, 35f), Stack("MisthareSupreme", 1, 40f), Count("MeadEitrMinor", 5, 35f),
				Buys("CookedBugMeat", 25f), Buys("TrophyHare", 20f), Buys("TrophyGjall", 60f), Buys("TrophySeeker", 20f), Buys("TrophySeekerBrute", 50f), Buys("TrophyTick", 30f),
				Buys("DvergrKey", 200f), Buys("QueenDrop", 100f), Buys("Carapace", 8f), Buys("Mandible", 10f), Buys("RoyalJelly", 6f), Buys("MushroomMagecap", 8f), Buys("Wisp", 25f),
				Buys("BlackCore", 30f), Buys("GiantBloodSack", 6f), Buys("Hook", 30f), Buys("Bilebag", 20f), Buys("BugMeat", 12f), Buys("HareMeat", 10f), Buys("FishRaw", 1f)),
			For(Reach.AndHarder, Mistlands,
				Stack("BlackMarble", 1, 8f), Count("MeadHealthMajor", 5, 45f)),
			For(Reach.Only, Ashlands,
				Count("FlametalNew", 10, 60f), Stack("Blackwood", 1, 5f), Stack("ArrowCharred", 2, 10f), Stack("BoltCharred", 2, 10f), Stack("BoltCarapace", 2, 8f), Stack("Vineberry", 1, 8f),
				Stack("CookedAsksvinMeat", 1, 25f), Stack("SpicyMarmalade", 1, 40f), Stack("FierySvinstew", 1, 45f), Stack("ScorchingMedley", 1, 45f), Count("VineberrySeeds", 10, 10f), Count("BarleyWine", 5, 30f),
				Buys("CookedVoltureMeat", 25f), Buys("TrophyAsksvin", 25f), Buys("TrophyBonemawSerpent", 80f), Buys("TrophyFallenValkyrie", 80f), Buys("TrophyCharredArcher", 60f), Buys("TrophyMorgen", 80f),
				Buys("TrophyVolture", 25f), Buys("TrophyCharredMage", 60f), Buys("TrophyCharredMelee", 60f), Buys("Bell", 200f), Buys("AskHide", 10f), Buys("CharredBone", 4f), Buys("CelestialFeather", 15f),
				Buys("SulfurStone", 6f), Buys("ProustitePowder", 10f), Buys("CharcoalResin", 6f), Buys("CeramicPlate", 12f), Buys("Fiddleheadfern", 8f), Buys("MushroomSmokePuff", 8f),
				Buys("GemstoneBlue", 40f), Buys("GemstoneGreen", 40f), Buys("GemstoneRed", 40f), Buys("TrophyBlob_Lava", 25f)),
			For(Reach.AndHarder, Ashlands,
				Stack("Grausten", 1, 3f)),
			For(Reach.Only, DeepNorth,
				Count("Gold", 10, 80f), Stack("ArrowBloodGold", 2, 12f), Stack("BoltBloodGold", 2, 12f), Stack("SmokedMooseMeat", 1, 35f), Stack("Lingonberry", 1, 10f), Stack("Lingondricka", 1, 40f),
				Stack("SealSoup", 1, 50f), Stack("MooseKebab", 1, 50f), Stack("Frostwood", 1, 6f), Count("FirConeFrost", 10, 12f), Count("KaleSeeds", 10, 12f), Count("OatSeeds", 10, 12f), Count("PoteitrSeeds", 10, 12f),
				Stack("CookedSealBlubber", 1, 30f),
				Buys("TrophyBarka", 40f), Buys("TrophyElaking", 80f), Buys("TrophyMole", 60f), Buys("TrophyJotunWarrior", 80f), Buys("TrophyJotunWitch", 80f), Buys("TrophyMoose", 40f), Buys("TrophySeal", 30f),
				Buys("TrophyBlob_Morkhalla", 50f), Buys("BarkaBranch", 8f), Buys("ElakingHairBundle", 12f), Buys("MoleClaws", 12f), Buys("OozeMork", 10f), Buys("NornThread", 15f),
				Buys("MooseHide", 12f), Buys("MooseSinew", 10f), Buys("SealHide", 10f), Buys("BloodGoldKey", 300f)),
			Idols(Meadows),
			Idols(BlackForest),
			Idols(Swamp),
			Idols(Mountains),
			Idols(Plains),
			Idols(Mistlands),
			Idols(Ashlands),
			Idols(DeepNorth)
		};

		/// <summary>
		/// Checks whether a list is for a village's biome
		/// </summary>
		/// <param name="list">The list</param>
		/// <param name="biome">The village's biome</param>
		/// <returns>True when it is</returns>
		internal static bool Applies(StockList list, int biome)
		{
			switch (list.Reach)
			{
				case Reach.Every:
					return(true);
				case Reach.Only:
					return(list.Biome == biome);
				default:
					return(list.Biome <= biome);
			}
		}

		/// <summary>
		/// Gathers what a merchant at a village of a biome trades (see OwnLinesFor), and buys besides everything a
		/// merchant of an easier biome sells, and every trophy and boss item (see BossItems.Sells) one buys, that it doesn't
		/// trade itself - in the same set and at the same price as the nearest easier biome trading it
		/// </summary>
		/// <param name="biome">The village's biome</param>
		/// <param name="zombies">Whether Zombie Apocalypse runs in the world (see ZombieLink.Active)</param>
		/// <returns>The lines - its own in the order the lists give them, then what it buys from the easier biomes, the
		/// nearest first</returns>
		internal static List<Line> LinesFor(int biome, bool zombies)
		{
			List<Line> lines = OwnLinesFor(biome, zombies);
			HashSet<string> traded = new HashSet<string>();
			foreach (Line line in lines)
			{
				traded.Add(line.Prefab);
			}
			for (int easier = biome - 1; easier >= Meadows; easier--)
			{
				foreach (Line line in OwnLinesFor(easier, zombies))
				{
					if ((!line.BuyOnly || IsTrophy(line.Prefab) || BossItems.Sells(line.Prefab)) && traded.Add(line.Prefab))
					{
						Line bought = line.Copy();
						bought.BuyOnly = true;
						lines.Add(bought);
					}
				}
			}
			return(lines);
		}

		/// <summary>
		/// The foods a Plains merchant coming to a city sells twice as much of as one coming to a Plains village, so the
		/// city can stock up - cloudberries, which a Plains merchant only buys, it sells 2 stacks of
		/// </summary>
		internal static readonly string[] CityFood = { "Bread", "CookedLoxMeat", "Cloudberry", "Barley" };

		/// <summary>
		/// Gathers what a merchant trades - at a city, by the wares' biome (see CityLinesFor), or at a village of a biome
		/// </summary>
		/// <param name="biome">The village's biome, or at a city the wares' biome</param>
		/// <param name="zombies">Whether Zombie Apocalypse runs in the world (see ZombieLink.Active)</param>
		/// <param name="city">The kind of city it's at (see CityKind.BaseOf), or null for a village</param>
		/// <returns>The lines</returns>
		internal static List<Line> LinesFor(int biome, bool zombies, CityKind city)
		{
			return((city != null) ? CityLinesFor(biome, zombies, city) : LinesFor(biome, zombies));
		}

		/// <summary>
		/// What a Mistlands merchant brings an Ashlands city, which has no other way to get it, and buys from it, in place
		/// of its usual lines for the same items - 3 days of sap, 5 of magecaps and 12 of jotun puffs, with the merchants
		/// coming every 2 days (see MerchantEvent.SupplierDue), and the healing mead its Brewer has nothing to make of. The
		/// asksvin hides it buys pay for them
		/// </summary>
		internal static readonly Line[] AshlandsSupply =
		{
			Supply(Stack("Sap", 2, 8f), 10), Supply(Stack("MushroomMagecap", 1, 8f), 10), Supply(Stack("MushroomJotunPuffs", 1, 8f), 10), Supply(Count("MeadHealthMajor", 5, 45f), 1),
			Buys("AskHide", 10f)
		};

		/// <summary>
		/// What a Deep North merchant brings a Deep North city on top of its usual lines - 3 days of each crop, for when the
		/// city's farm falls short (see DeepNorthSupplies.ToBuy), the healing mead its Brewer has nothing to make of and the
		/// charred bones its shield generators burn, which only the Ashlands have
		/// </summary>
		internal static readonly Line[] DeepNorthSupply =
		{
			Supply(Count("Poteitr", 100, 8f), 10), Supply(Count("Oat", 80, 8f), 10), Supply(Count("Kale", 60, 8f), 10), Supply(Count("MeadHealthMajor", 5, 45f), 1),
			Supply(Count("CharredBone", 50, 4f), 10)
		};

		/// <summary>
		/// Gathers what a merchant coming to a city trades - one from a biome easier than the Plains, coming through the
		/// city's portal hub, or one from the Mistlands or a harder biome, what its own biome's merchants trade, and
		/// otherwise a Plains merchant's lines, with twice the CityFood - one from the Mistlands coming to an Ashlands city
		/// with AshlandsSupply, one from the Deep North coming to a city there with DeepNorthSupply, and each buying the
		/// city's foods and wood it doesn't trade (see AddCityBought)
		/// </summary>
		/// <param name="biome">The wares' biome - the merchant's own for one easier than the city's, and otherwise the
		/// city's</param>
		/// <param name="zombies">Whether Zombie Apocalypse runs in the world</param>
		/// <param name="city">The kind of city (see CityKind.BaseOf), or null for a Plains city</param>
		/// <returns>The lines</returns>
		internal static List<Line> CityLinesFor(int biome, bool zombies, CityKind city = null)
		{
			bool own = (biome != Plains);
			List<Line> lines = LinesFor(Mathf.Max(Meadows, biome), zombies);
			Line[] supplies = ((biome == Mistlands && city == CityKind.Ashlands) ? AshlandsSupply : ((biome == DeepNorth && city == CityKind.DeepNorth) ? DeepNorthSupply : null));
			if (supplies != null)
			{
				lines.RemoveAll((Line line) => System.Array.Exists(supplies, (Line supply) => supply.Prefab == line.Prefab));
				lines.AddRange(System.Array.ConvertAll(supplies, (Line supply) => supply.Copy()));
			}
			foreach (Line line in lines)
			{
				if (!own && System.Array.IndexOf(CityFood, line.Prefab) >= 0)
				{
					if (line.BuyOnly || (line.Stacks <= 0 && line.Count <= 0))
					{
						line.Stacks = 2;
						line.Count = 0;
					}
					else if (line.Stacks > 0)
					{
						line.Stacks *= 2;
					}
					else
					{
						line.Count *= 2;
					}
					line.BuyOnly = false;
				}
			}
			AddCityBought(lines);
			return(lines);
		}

		/// <summary>
		/// The city's food, which every merchant coming to a city and the Dvergr envoy buy, so the city can sell what it
		/// has spare to any of them (see CityTraderDeal.FoodSale) - the meals it makes, and the barley and onions they're
		/// made from, in the order the envoy buys them. The Dvergr foods aren't on it, since the city buys them from the
		/// envoy only up to well under half of what their chests keep
		/// </summary>
		internal static readonly string[] CityFoodBought = { "OnionSoup", "CookedLoxMeat", "LoxPie", "Barley", "Onion", "Bread" };

		/// <summary>
		/// The city's foods no merchant sells, and what one costs
		/// </summary>
		private static readonly Line[] UnsoldCityFood = { Buys("LoxPie", 30f) };

		/// <summary>
		/// Finds the line one of the city's foods is bought by (see CityFoodBought) - the easiest biome's merchant's that
		/// sells it, or UnsoldCityFood's when none does
		/// </summary>
		/// <param name="food">The food's prefab</param>
		/// <returns>The line, or null for what isn't one of the city's foods</returns>
		internal static Line CityFoodLine(string food)
		{
			if (System.Array.IndexOf(CityFoodBought, food) < 0)
			{
				return(null);
			}
			Line sold = SoldLine(food);
			return((sold != null) ? sold : System.Array.Find(UnsoldCityFood, (Line unsold) => unsold.Prefab == food));
		}

		/// <summary>
		/// The city's fine wood and core wood, which every merchant coming to a city buys, so the city can sell what it
		/// has spare to any of them (see CityTraderDeal.WoodSale) - plain wood every merchant trades anyway
		/// </summary>
		internal static readonly string[] CityWoodBought = { "FineWood", "RoundLog" };

		/// <summary>
		/// Adds to a city merchant's lines each of CityFoodBought and CityWoodBought it doesn't trade, for it only to buy
		/// - food by its CityFoodLine, and wood by the line of the easiest biome's merchant that sells it
		/// </summary>
		/// <param name="lines">The merchant's lines, added to</param>
		private static void AddCityBought(List<Line> lines)
		{
			HashSet<string> traded = new HashSet<string>();
			foreach (Line line in lines)
			{
				traded.Add(line.Prefab);
			}
			foreach (string item in CityFoodBought.Concat(CityWoodBought))
			{
				Line sold = (CityFoodLine(item) ?? SoldLine(item));
				if (sold == null || !traded.Add(item))
				{
					continue;
				}
				Line bought = sold.Copy();
				bought.BuyOnly = true;
				lines.Add(bought);
			}
		}

		/// <summary>
		/// Finds the line of the easiest biome's merchant that sells an item, leaving out what's only traded while Zombie
		/// Apocalypse runs
		/// </summary>
		/// <param name="prefab">The item's prefab</param>
		/// <returns>The line, or null when no merchant sells it</returns>
		private static Line SoldLine(string prefab)
		{
			for (int biome = Meadows; biome <= DeepNorth; biome++)
			{
				Line line = OwnLinesFor(biome, false).Find((Line found) => found.Prefab == prefab && !found.BuyOnly);
				if (line != null)
				{
					return(line);
				}
			}
			return(null);
		}

		/// <summary>
		/// Gathers what a merchant at a village of a biome trades from every list for it - an item on more than one keeps
		/// the most the merchant starts with, and is sold whenever any of them sells it - leaving out what's only traded
		/// while Zombie Apocalypse runs when it doesn't
		/// </summary>
		/// <param name="biome">The village's biome</param>
		/// <param name="zombies">Whether Zombie Apocalypse runs in the world</param>
		/// <returns>The lines, in the order the lists give them</returns>
		private static List<Line> OwnLinesFor(int biome, bool zombies)
		{
			List<Line> lines = new List<Line>();
			Dictionary<string, Line> byPrefab = new Dictionary<string, Line>();
			foreach (StockList list in Lists)
			{
				if (!Applies(list, biome))
				{
					continue;
				}
				foreach (Line line in list.Lines)
				{
					if (line.Zombies && !zombies)
					{
						continue;
					}
					if (!byPrefab.TryGetValue(line.Prefab, out Line kept))
					{
						kept = line.Copy();
						byPrefab[line.Prefab] = kept;
						lines.Add(kept);
						continue;
					}
					// An item on two lists keeps whichever starts with more, counting a stack as more than any count of
					// less than one
					if (line.Stacks > kept.Stacks || (line.Stacks == kept.Stacks && line.Count > kept.Count))
					{
						kept.Stacks = line.Stacks;
						kept.Count = line.Count;
						kept.Price = line.Price;
					}
					kept.BuyOnly = (kept.BuyOnly && line.BuyOnly);
				}
			}
			return(lines);
		}

		/// <summary>
		/// Works out how many of an item one trade is for - one for something that doesn't stack, a trophy or treasure, the
		/// line's own set when it has one, BaitSet for fishing bait, and otherwise a whole stack, or what the merchant
		/// starts with when that's less
		/// </summary>
		/// <param name="line">The line</param>
		/// <param name="maxStack">How many of it a stack holds</param>
		/// <param name="single">Whether it's traded one at a time - it doesn't stack, or it's a trophy or treasure</param>
		/// <param name="bait">Whether it's fishing bait</param>
		/// <returns>How many</returns>
		internal static int SetSize(Line line, int maxStack, bool single, bool bait)
		{
			maxStack = Mathf.Max(1, maxStack);
			if (single || maxStack == 1)
			{
				return(1);
			}
			if (line.Set > 0)
			{
				return(Mathf.Min(line.Set, maxStack));
			}
			if (bait)
			{
				return(Mathf.Min(BaitSet, maxStack));
			}
			if (line.Stacks <= 0 && line.Count > 0)
			{
				return(Mathf.Min(line.Count, maxStack));
			}
			return(maxStack);
		}

		/// <summary>
		/// Works out how many of an item a merchant starts with - none of what it only buys
		/// </summary>
		/// <param name="line">The line</param>
		/// <param name="maxStack">How many of it a stack holds</param>
		/// <returns>How many</returns>
		internal static int StartCount(Line line, int maxStack)
		{
			if (line.BuyOnly)
			{
				return(0);
			}
			return((line.Stacks > 0) ? line.Stacks * Mathf.Max(1, maxStack) : Mathf.Max(0, line.Count));
		}

		/// <summary>
		/// The least share of its full start (see StartCount) a merchant comes with of each item it sells
		/// </summary>
		internal const float StartShareLeast = 0.75f;

		/// <summary>
		/// Works out the least a merchant comes with of an item - StartShareLeast of its full start, rounded up, and at
		/// least one of anything it sells
		/// </summary>
		/// <param name="full">Its full start (see StartCount)</param>
		/// <returns>How many, none when the full start is none</returns>
		internal static int StartLeast(int full)
		{
			if (full <= 0)
			{
				return(0);
			}
			return(Mathf.Clamp(Mathf.CeilToInt(full * StartShareLeast), 1, full));
		}

		/// <summary>
		/// Works out what one trade of an item costs, in coins - what one costs times the set, rounded, and at least one
		/// </summary>
		/// <param name="line">The line</param>
		/// <param name="setSize">How many one trade is for</param>
		/// <returns>The coins</returns>
		internal static int SetPrice(Line line, int setSize)
		{
			return(Mathf.Max(1, Mathf.RoundToInt(line.Price * Mathf.Max(1, setSize))));
		}

		/// <summary>
		/// Writes a merchant's stock as text, for its ZDO - "Prefab=count" a line
		/// </summary>
		/// <param name="stock">How many of each item it holds, by prefab</param>
		/// <returns>The text</returns>
		internal static string Write(Dictionary<string, int> stock)
		{
			StringBuilder text = new StringBuilder();
			foreach (KeyValuePair<string, int> pair in stock)
			{
				if (pair.Key.Length == 0)
				{
					continue;
				}
				text.Append(pair.Key).Append('=').Append(Mathf.Max(0, pair.Value).ToString(CultureInfo.InvariantCulture)).Append('\n');
			}
			return(text.ToString());
		}

		/// <summary>
		/// Reads a merchant's stock written by Write, leaving out lines it can't read
		/// </summary>
		/// <param name="text">The text</param>
		/// <returns>How many of each item it holds, by prefab</returns>
		internal static Dictionary<string, int> Read(string text)
		{
			Dictionary<string, int> stock = new Dictionary<string, int>();
			foreach (string raw in (text ?? "").Split('\n'))
			{
				string line = raw.Trim();
				int split = line.IndexOf('=');
				if (split <= 0)
				{
					continue;
				}
				if (int.TryParse(line.Substring(split + 1), NumberStyles.Integer, CultureInfo.InvariantCulture, out int count))
				{
					stock[line.Substring(0, split)] = Mathf.Max(0, count);
				}
			}
			return(stock);
		}
	}
}
