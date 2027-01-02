using System.Collections.Generic;
using Kriona.Vikings;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// What each quest brings back besides what its tools mine or cut - from the creatures it kills, the chests it
	/// opens and the plants it picks, each rolled from the game's own drops for them - and what the quests that trade
	/// with Haldor take along to spend
	/// </summary>
	/// <remarks>
	/// How many of each a quest kills, opens or picks goes by how many vikings went (see Sources). What's found is
	/// raised by the vikings' skill at the work (see QuestSim.SkillBonus) and scaled by the world's resource rate, and
	/// the kills are shared out among them, raising their weapon skills (see QuestGame.OutcomeFor). A quest whose drops
	/// can't be read brings back what it was for, as many as the village wanted
	/// </remarks>
	internal static class QuestLoot
	{
		/// <summary>
		/// How much a viking's weapon skill rises for each enemy it kills on a quest, in hits
		/// </summary>
		public const float HitsPerKill = 4f;

		/// <summary>
		/// How many of each thing a quest's vikings kill, open or pick, each - a creature, a chest or a plant by its
		/// prefab name - and how many it makes at least, whatever the number of vikings
		/// </summary>
		internal struct LootSource
		{
			public string Prefab;
			public float Each;
			public int Least;
			public bool Kill;

			/// <summary>
			/// Names a source
			/// </summary>
			/// <param name="prefab">The creature's, chest's or plant's prefab name</param>
			/// <param name="each">How many for each viking</param>
			/// <param name="least">How many at least</param>
			/// <param name="kill">Whether it's a creature killed</param>
			public LootSource(string prefab, float each, int least, bool kill)
			{
				Prefab = prefab;
				Each = each;
				Least = least;
				Kill = kill;
			}

			/// <summary>
			/// Works out how many of it a group kills, opens or picks
			/// </summary>
			/// <param name="vikings">How many went</param>
			/// <returns>How many</returns>
			public int CountFor(int vikings)
			{
				return(System.Math.Max(Least, (int)System.Math.Round(Each * vikings)));
			}
		}

		/// <summary>
		/// The Mistlands' wild mushrooms, which a harbor's Foragers pick for its cooks (see CityNeeds.Forages)
		/// </summary>
		internal const string JotunPuffs = "MushroomJotunPuffs";
		internal const string Magecap = "MushroomMagecap";

		/// <summary>
		/// The prefab names of what foraging picks, by the biome it grows in, by VikingGear's order - the Swamp's turnip
		/// seeds and the Mountains' onion seeds being no food, and the Mistlands' mushrooms, the Ashlands' plants and the
		/// Deep North's lingonberries picked only by name (see OnlyByName), so only foraging for them goes there
		/// </summary>
		private static readonly string[][] Forage =
		{
			new[] { "Raspberry", "Mushroom", "Dandelion" },
			new[] { "Blueberries", "Thistle" },
			new[] { "TurnipSeeds" },
			new[] { "OnionSeeds" },
			new[] { "Cloudberry" },
			new[] { JotunPuffs, Magecap },
			new[] { CityFood.Fiddlehead, CityFood.SmokePuff },
			new[] { CityFood.Lingonberry }
		};

		/// <summary>
		/// The forage that's no food - foraging for food in the Black Forest still picks thistle as often as blueberries,
		/// but the vikings never talk of either as food, and the seeds make foraging for food pass over their biomes
		/// </summary>
		private static readonly string[] NotFood = { "Dandelion", "Thistle", "TurnipSeeds", "OnionSeeds" };

		/// <summary>
		/// What foraging for food brings home besides the plants it picks, by the biome, by VikingGear's order, as how many
		/// of each for every plant picked - a dandelion with each in the Meadows, where they grow everywhere, and carrot
		/// seeds now and then in the Black Forest, one in a full day's foraging
		/// </summary>
		private static readonly Dictionary<int, Dictionary<string, float>> PickedAlong = new Dictionary<int, Dictionary<string, float>>
		{
			{ ResourceBook.Meadows, new Dictionary<string, float> { { "Dandelion", 1f } } },
			{ ResourceBook.BlackForest, new Dictionary<string, float> { { "CarrotSeeds", 1f / QuestRules.ForagePicksMost } } }
		};

		/// <summary>
		/// What each forager picks up on the way and brings home whatever the foraging is for, by the biome it forages in,
		/// by VikingGear's order, by prefab name - in the Meadows, the Black Forest and the Plains, where foraging for food
		/// goes, the wood and stone a stone axe takes, so a village left with no axe and no wood can make one again (see
		/// VillageLife.Stranded), in the Swamp wood and thistle, and in the Mountains stone and bone fragments
		/// </summary>
		private static readonly Dictionary<int, Dictionary<string, int>> ForagerPicksUp = new Dictionary<int, Dictionary<string, int>>
		{
			{ ResourceBook.Meadows, new Dictionary<string, int> { { "Wood", 5 }, { "Stone", 4 } } },
			{ ResourceBook.BlackForest, new Dictionary<string, int> { { "Wood", 5 }, { "Stone", 4 } } },
			{ ResourceBook.Swamp, new Dictionary<string, int> { { "Wood", 5 }, { "Thistle", 4 } } },
			{ ResourceBook.Mountain, new Dictionary<string, int> { { "Stone", 4 }, { "BoneFragments", 4 } } },
			{ ResourceBook.Plains, new Dictionary<string, int> { { "Wood", 5 }, { "Stone", 4 } } }
		};

		/// <summary>
		/// The treasure chest each forager opens on the way, by the biome it forages in, by VikingGear's order - in the
		/// Mountains, one of those in the abandoned cabins, towers and ruins, with its coins, amber, rubies, obsidian,
		/// frost arrows and onion seeds
		/// </summary>
		private static readonly Dictionary<int, string> ForagerOpens = new Dictionary<int, string>
		{
			{ ResourceBook.Mountain, "TreasureChest_mountains" }
		};

		/// <summary>
		/// The birds a hunt shoots for what they drop, by the biome it hunts in, by VikingGear's order - never for food,
		/// as they drop none. Seagulls fly over the Meadows, the Black Forest and the Plains, as the game's spawn list has
		/// them, crows over the Meadows and the Black Forest, and ash crows over the Ashlands
		/// </summary>
		private static readonly string[][] Birds =
		{
			new[] { "Crow", "Seagal" },
			new[] { "Crow", "Seagal" },
			new string[0],
			new string[0],
			new[] { "Seagal" },
			new string[0],
			new[] { "AshCrow" }
		};

		/// <summary>
		/// The prey that take a hunter more or less time than most, as how many prey's time each takes - the Meadows' boar,
		/// necks and deer two thirds, so half as many again are taken in a day, a lox, which drops a lot, 8/3, so 3 are
		/// taken in 8 prey's time, and the Deep North's moose and seals 2. Those that take longer are come across that much
		/// less often on the road
		/// </summary>
		private static readonly Dictionary<string, float> PreyEffort = new Dictionary<string, float>
		{
			{ "Boar", 2f / 3f },
			{ "Neck", 2f / 3f },
			{ "Deer", 2f / 3f },
			{ "Lox", 8f / 3f },
			{ "Moose", 2f },
			{ "Seal", 2f }
		};

		/// <summary>
		/// The creatures that come at hunters in a biome, by VikingGear's order, which each hunter kills HuntAttackersEach
		/// of on top of the prey it takes, whatever the hunt is for - the Plains' deathsquitos, for their needles
		/// </summary>
		private static readonly Dictionary<int, string> HuntAttackers = new Dictionary<int, string>
		{
			{ ResourceBook.Plains, "Deathsquito" }
		};

		/// <summary>
		/// How many of its biome's HuntAttackers each hunter kills
		/// </summary>
		internal const int HuntAttackersEach = 2;

		/// <summary>
		/// How far short of a whole prey's time a hunter's time can be and still count as it - so three two thirds make 2
		/// whatever the rounding
		/// </summary>
		private const float EffortSlack = 0.01f;

		/// <summary>
		/// How many of its fruit each plant picked foraging gives, least and most, but for those in PatchPicks - how many
		/// plants each viking picks being the daylight's (see QuestRules.ForagePicksBeforeNight)
		/// </summary>
		private const int PerPickLeast = 1;
		private const int PerPickMost = 2;

		/// <summary>
		/// The forage that gives other than PerPickLeast to PerPickMost each pick, with how many least and most -
		/// cloudberries, growing so thickly across the Plains that each pick strips a patch of them, about 200 in a full
		/// day's foraging, the Mistlands' mushrooms and the Ashlands' fiddleheads, 3 from each plant as a player gets
		/// (Pickable's m_amount and m_extraDrops), the Ashlands' smoke puffs, one from each, wood, one from each branch, and
		/// flint, one from each piece lying about
		/// </summary>
		private static readonly Dictionary<string, int[]> PatchPicks = new Dictionary<string, int[]>
		{
			{ "Cloudberry", new[] { 15, 18 } },
			{ JotunPuffs, new[] { 3, 3 } },
			{ Magecap, new[] { 3, 3 } },
			{ CityFood.Fiddlehead, new[] { 3, 3 } },
			{ CityFood.SmokePuff, new[] { 1, 1 } },
			{ BranchWood, new[] { 1, 1 } },
			{ Flint, new[] { 1, 1 } }
		};

		/// <summary>
		/// What foraging picks up from branches - the item of a forage for wood, which a village stranded with no axe goes
		/// on (see VillageLife.Stranded), picking up the branches of its own biome when they lie there and otherwise of
		/// an easier biome's (see BranchGrowth)
		/// </summary>
		internal const string BranchWood = "Wood";

		/// <summary>
		/// What foraging picks up along the Meadows' shores, the only place the game scatters it - the item of a forage a
		/// village goes on when its goal takes flint and there's none left around it (see VillageLife.NoneNear)
		/// </summary>
		internal const string Flint = "Flint";

		/// <summary>
		/// The bosses' trophies, which the vikings never bring home from a quest - Eikthyr's, the Elder's, Bonemass's,
		/// Moder's, Yagluth's, the Queen's and Fader's
		/// </summary>
		internal static readonly string[] BossTrophies = { "TrophyEikthyr", "TrophyTheElder", "TrophyBonemass", "TrophyDragonQueen", "TrophyGoblinKing", "TrophySeekerQueen", "TrophyFader" };

		/// <summary>
		/// The yellow mushroom growing in burial chambers, sunken crypts and troll caves, which a raid on either or a hunt
		/// for trolls picks
		/// </summary>
		private const string YellowMushroom = "Pickable_Mushroom_yellow";

		/// <summary>
		/// The wild barley growing in fuling villages, which a raid on one picks once, for its 2 barley
		/// </summary>
		private const string WildBarley = "Pickable_Barley_Wild";

		/// <summary>
		/// The totem pole standing in fuling villages, which a hunt there gets coins for the fuling totem of (see
		/// BossItems.SellTotems)
		/// </summary>
		private const string TotemPole = "goblin_totempole";

		/// <summary>
		/// The plants a quest picks besides foraging, each of which raises the Farming skill of the viking that picks it,
		/// the way a pick raises a viking's Farming in its village (see VillageLife.PickForage)
		/// </summary>
		private static readonly string[] PickedPlants = { YellowMushroom, WildBarley };

		/// <summary>
		/// What a wild beehive gives when it's found - queen bees and honey
		/// </summary>
		private static readonly LootTable WildHive = new LootTable
		{
			Picks = false,
			Drops = new List<LootDrop>
			{
				new LootDrop { Item = "QueenBee", Min = 1, Max = 2 },
				new LootDrop { Item = "Honey", Min = 3, Max = 6 }
			}
		};

		/// <summary>
		/// Lists what a quest kills, opens and picks besides hunting and foraging - the chests and creatures of the place
		/// it goes to, every creature they meet there, which they fight (see QuestFightGame), and bring home the drops of
		/// </summary>
		/// <param name="kind">The quest</param>
		/// <returns>The sources, empty for a quest with none</returns>
		internal static List<LootSource> Sources(QuestKind kind)
		{
			switch (kind)
			{
				case QuestKind.RaidCrypts:
					return(new List<LootSource> { new LootSource("TreasureChest_sunkencrypt", 1f, 1, false), new LootSource("Draugr", 3f, 3, true), new LootSource("Draugr_Elite", 0.5f, 1, true), new LootSource("Blob", 1f, 1, true), new LootSource(YellowMushroom, 2f, 2, false) });
				case QuestKind.RaidBurialChambers:
					// The least is what 2 vikings find, so one who goes alone clears the whole place
					return(new List<LootSource> { new LootSource("TreasureChest_forestcrypt", 2f, 4, false), new LootSource("Skeleton", 4f, 8, true), new LootSource("Skeleton_Poison", 1f, 2, true), new LootSource("Ghost", 0.5f, 1, true), new LootSource("Pickable_SurtlingCoreStand", 1f, 2, false), new LootSource(YellowMushroom, 10f, 20, false) });
				case QuestKind.RaidFrostCaves:
					return(new List<LootSource> { new LootSource("TreasureChest_mountaincave", 1f, 1, false), new LootSource("Pickable_MountainCaveCrystal", 6.67f, 20, false), new LootSource("hanging_hairstrands", 1.67f, 5, false), new LootSource("Ulv", 3f, 3, true), new LootSource("Fenring_Cultist", 1f, 1, true), new LootSource("Bat", 2f, 2, true) });
				case QuestKind.HuntTrolls:
					return(new List<LootSource> { new LootSource("Troll", 0.5f, 1, true), new LootSource("TreasureChest_trollcave", 0.67f, 2, false), new LootSource(YellowMushroom, 4f, 12, false) });
				case QuestKind.HuntGoblins:
					return(new List<LootSource> { new LootSource("Goblin", 2f, 2, true), new LootSource("GoblinArcher", 1f, 1, true), new LootSource("GoblinBrute", 0.34f, 1, true), new LootSource(WildBarley, 0f, 1, false), new LootSource(TotemPole, 0f, 1, false) });
				case QuestKind.KillEikthyr:
					return(new List<LootSource> { new LootSource("Eikthyr", 0f, 1, true) });
				case QuestKind.KillElder:
					return(new List<LootSource> { new LootSource("gd_king", 0f, 1, true) });
				case QuestKind.KillBonemass:
					return(new List<LootSource> { new LootSource("Bonemass", 0f, 1, true) });
				case QuestKind.KillModer:
					return(new List<LootSource> { new LootSource("Dragon", 0f, 1, true) });
				case QuestKind.KillYagluth:
					return(new List<LootSource> { new LootSource("GoblinKing", 0f, 1, true) });
				case QuestKind.KillQueen:
					return(new List<LootSource> { new LootSource("SeekerQueen", 0f, 1, true) });
				case QuestKind.KillFader:
					return(new List<LootSource> { new LootSource("Fader", 0f, 1, true) });
				case QuestKind.HuntGhosts:
					return(new List<LootSource> { new LootSource("Ghost", 2f, 2, true), new LootSource("Skeleton", 3f, 3, true), new LootSource("Skeleton_Poison", 1f, 1, true) });
				case QuestKind.HuntGreylings:
					return(new List<LootSource> { new LootSource("Greyling", 8f, 8, true) });
				case QuestKind.HuntGreydwarfs:
					return(new List<LootSource> { new LootSource("Greydwarf", 4f, 4, true), new LootSource("Greydwarf_Shaman", 1f, 1, true), new LootSource("Greydwarf_Elite", 0.5f, 1, true) });
				case QuestKind.RaidGreydwarfNests:
					return(new List<LootSource> { new LootSource("Spawner_GreydwarfNest", 2f, 2, false), new LootSource("Greydwarf", 3f, 3, true), new LootSource("Greydwarf_Shaman", 1f, 1, true), new LootSource("Greydwarf_Elite", 0.5f, 1, true) });
				case QuestKind.HuntFenrings:
					return(new List<LootSource> { new LootSource("Fenring", 1f, 1, true) });
				case QuestKind.HuntGolems:
					return(new List<LootSource> { new LootSource("StoneGolem", 0.34f, 1, true) });
				case QuestKind.HuntSeekers:
					return(new List<LootSource> { new LootSource("Seeker", 2f, 2, true), new LootSource("SeekerBrute", 0.5f, 1, true) });
				case QuestKind.RaidPutridHoles:
					return(new List<LootSource> { new LootSource("Morgen", 0.34f, 1, true), new LootSource("Pickable_MoltenCoreStand", 1f, 1, false), new LootSource("TreasureChest_ashland_stone", 1f, 1, false) });
				case QuestKind.RaidInfestedMines:
					// A whole mine's, on average, however many go - with every egg smashed or hatched, half of them into a brood.
					// Its black cores are the 4 on stands and one in place of each of the 2 sealbreaker fragments in the
					// crystals there, which are left for players to find
					return(new List<LootSource> { new LootSource("TreasureChest_dvergrtown", 0f, 2, false), new LootSource("Pickable_DvergrMineTreasure", 0f, 1, false), new LootSource("Pickable_BlackCoreStand", 0f, 6, false), new LootSource("Pickable_RoyalJelly", 0f, 7, false), new LootSource("Seeker", 0f, 16, true), new LootSource("SeekerBrute", 0f, 1, true), new LootSource("Tick", 0f, 22, true), new LootSource("SeekerBrood", 0f, 34, true) });
				case QuestKind.RaidCharredFortresses:
					return(new List<LootSource> { new LootSource("TreasureChest_charredfortress", 1f, 1, false), new LootSource("Pickable_MoltenCoreStand", 2f, 2, false), new LootSource("Charred_Archer", 1.25f, 1, true), new LootSource("Charred_Mage", 0.75f, 1, true), new LootSource("Charred_Melee", 1f, 1, true) });
				case QuestKind.RaidMorkhalla:
					return(new List<LootSource> { new LootSource("Morkhalla_ChestAncient", 1f, 1, false), new LootSource("TreasureChest_morkhalla", 1f, 1, false), new LootSource("Pickable_MorkHallaTreasure", 1f, 1, false), new LootSource("GoblinDeepNorth", 2f, 2, true), new LootSource("JotunWarrior", 0.5f, 1, true), new LootSource("JotunWitch", 0.34f, 1, true), new LootSource("BlobMork", 1f, 1, true) });
				case QuestKind.HuntLavaBlobs:
					return(new List<LootSource> { new LootSource("BlobLava", 4f, 4, true) });
				case QuestKind.HuntJotnar:
					return(new List<LootSource> { new LootSource("JotunWitch", 1f, 1, true), new LootSource("JotunWarrior", 0.5f, 1, true) });
				case QuestKind.HuntMoles:
					return(new List<LootSource> { new LootSource("ElakingMole", 2f, 2, true) });
				case QuestKind.HuntBears:
					return(new List<LootSource> { new LootSource("Bjorn", 1f, 1, true) });
				case QuestKind.HuntViles:
					return(new List<LootSource> { new LootSource("Unbjorn", 1f, 1, true) });
				case QuestKind.HuntAbominations:
					return(new List<LootSource> { new LootSource("Abomination", 0.34f, 1, true) });
				case QuestKind.HuntWrithans:
					return(new List<LootSource> { new LootSource("Writhan", 2f, 2, true) });
				case QuestKind.HuntGjall:
					// The 3 ticks are those hatching from the eggs the gjall drops at once, which it does every 50 seconds
					return(new List<LootSource> { new LootSource("Gjall", 0.34f, 1, true), new LootSource("Tick", 0f, 3, true) });
				case QuestKind.HuntElaking:
					return(new List<LootSource> { new LootSource("Elaking", 1f, 1, true), new LootSource("ElakingLantern", 0.5f, 1, true) });
				case QuestKind.HuntBarka:
					return(new List<LootSource> { new LootSource("Barka", 0.5f, 1, true) });
				case QuestKind.HuntSerpents:
					return(new List<LootSource> { new LootSource("BonemawSerpent", 0.25f, 1, true) });
				case QuestKind.RaidDeepNorthRuins:
					return(new List<LootSource> { new LootSource("TreasureChest_memorial_buried", 2f, 2, false), new LootSource("Spawner_Hole", 1f, 1, false), new LootSource("elaking_trashpile", 1f, 1, false), new LootSource("loot_deepNorth_TimberHall", 0.5f, 1, false), new LootSource("Elaking", 1f, 1, true) });
				case QuestKind.GatherTar:
					return(new List<LootSource> { new LootSource("Pickable_Tar", 2f, 2, false), new LootSource("Pickable_TarBig", 0.34f, 1, false), new LootSource("BlobTar", 1f, 1, true) });
				case QuestKind.FetchHook:
					// What a flight finds on average, as each is rolled spire by spire (see SpireHooks.Search)
					return(new List<LootSource> { new LootSource(SpireHooks.Chest, 0f, 1, false), new LootSource(SpireHooks.Guard, 0f, 1, true) });
				default:
					return(new List<LootSource>());
			}
		}

		/// <summary>
		/// Works out how many kills creatures count for in raising the vikings' weapon skills - one each, taking
		/// HitsPerKill hits, but for the weak ones that swarm, which take one hit each
		/// </summary>
		/// <param name="prefab">The creature's prefab name</param>
		/// <param name="count">How many of it they killed</param>
		/// <returns>How many kills</returns>
		internal static int KillsWorth(string prefab, int count)
		{
			return(QuestFightGame.Swarms(prefab) ? (int)System.Math.Ceiling(count / HitsPerKill) : count);
		}

		/// <summary>
		/// Checks whether a quest fights - kills creatures it meets there (see Sources), which its vikings pack their
		/// strongest food for
		/// </summary>
		/// <param name="kind">The quest</param>
		/// <returns>True when it does</returns>
		internal static bool Fights(QuestKind kind)
		{
			return(Sources(kind).Exists((LootSource source) => source.Kill));
		}

		/// <summary>
		/// Works out how many of an item a quest finds on average in what it kills, opens and picks besides hunting and
		/// foraging (see Sources), from the game's own drops
		/// </summary>
		/// <param name="kind">The quest</param>
		/// <param name="vikings">How many go</param>
		/// <param name="item">The item's prefab name</param>
		/// <returns>How many</returns>
		internal static float Expected(QuestKind kind, int vikings, string item)
		{
			return(QuestYield.FoundBy(Sources(kind), vikings, TableOf, item));
		}

		/// <summary>
		/// Works out how many of an item one creature drops on average, from the game's own drops, more for each star it
		/// has (see QuestYield.AtLevel)
		/// </summary>
		/// <param name="prefab">The creature's prefab name</param>
		/// <param name="level">Its level, 1 for no stars</param>
		/// <param name="item">The item's prefab name</param>
		/// <returns>How many</returns>
		internal static float ExpectedFrom(string prefab, int level, string item)
		{
			return(QuestYield.AtLevel(QuestYield.AverageOf(TableOf(prefab), item), level));
		}

		/// <summary>
		/// Works out how many plants one of a quest's vikings picks besides foraging (see PickedPlants) - each plant's
		/// count shared out among them, the first of them picking one more of what doesn't share out evenly
		/// </summary>
		/// <param name="kind">The quest</param>
		/// <param name="vikings">How many went</param>
		/// <param name="index">The viking's place among them, from 0</param>
		/// <returns>How many it picks</returns>
		internal static int PlantsPicked(QuestKind kind, int vikings, int index)
		{
			if (vikings <= 0 || index < 0 || index >= vikings)
			{
				return(0);
			}
			int picked = 0;
			foreach (LootSource source in Sources(kind))
			{
				if (System.Array.IndexOf(PickedPlants, source.Prefab) < 0)
				{
					continue;
				}
				int count = source.CountFor(vikings);
				picked += count / vikings + ((index < count % vikings) ? 1 : 0);
			}
			return(picked);
		}

		/// <summary>
		/// Gets the skill a quest's finds go by - hunting by the bow, foraging by farming but for wood and flint,
		/// since picking up a branch or flint raises no skill of a player's, and the rest by none, as what they find is
		/// what the place has
		/// </summary>
		/// <param name="kind">The quest</param>
		/// <param name="item">What it's for, or "" for food</param>
		/// <returns>The skill, or None</returns>
		internal static Skills.SkillType FindSkill(QuestKind kind, string item)
		{
			switch (kind)
			{
				case QuestKind.Hunt:
					return(Skills.SkillType.Bows);
				case QuestKind.Forage:
					return((item == BranchWood || item == Flint) ? Skills.SkillType.None : Skills.SkillType.Farming);
				case QuestKind.FindBees:
					return(Skills.SkillType.Farming);
				default:
					return(Skills.SkillType.None);
			}
		}

		/// <summary>
		/// Gets the biome a hunt or foraging goes to - going for an item, the easiest biome no harder than the village's
		/// whose prey or plants give it, but for wood, the village's own when its branches give it (see BranchWood), and
		/// going for food, the hardest no harder than the village's whose prey or plants are food - or the village's own
		/// when none does
		/// </summary>
		/// <param name="item">What it's for, or "" for food</param>
		/// <param name="villageBiome">The village's biome, by VikingGear's order</param>
		/// <param name="gives">Checks whether a biome's prey or plants give an item, or for "", food</param>
		/// <returns>The biome, by VikingGear's order</returns>
		internal static int TargetBiome(string item, int villageBiome, System.Func<int, string, bool> gives)
		{
			if (item == BranchWood && gives(villageBiome, item))
			{
				return(villageBiome);
			}
			if (item.Length > 0)
			{
				for (int biome = 0; biome <= villageBiome; biome++)
				{
					if (gives(biome, item))
					{
						return(biome);
					}
				}
				return(villageBiome);
			}
			for (int biome = villageBiome; biome >= 0; biome--)
			{
				if (gives(biome, item))
				{
					return(biome);
				}
			}
			return(villageBiome);
		}

		/// <summary>
		/// Gets the biome a quest hunting or foraging goes to (see TargetBiome)
		/// </summary>
		/// <param name="kind">The quest, hunting or foraging</param>
		/// <param name="item">What it's for, or "" for food</param>
		/// <param name="villageBiome">The village's biome, by VikingGear's order</param>
		/// <returns>The biome, by VikingGear's order</returns>
		internal static int BiomeFor(QuestKind kind, string item, int villageBiome)
		{
			if (kind == QuestKind.Hunt)
			{
				return(TargetBiome(item, villageBiome, (int biome, string wanted) => PreyFor(biome, wanted).Count > 0));
			}
			return(TargetBiome(item, villageBiome, ForageGives));
		}

		/// <summary>
		/// Lists every biome a hunt or foraging could go to - going for an item, each one no harder than the village's
		/// whose prey or plants give it, like any with birds for feathers, for the road search to pick the one it gets to
		/// soonest, but for wood only the village's own when its branches give it (see BranchWood), and going for food,
		/// the one TargetBiome picks
		/// </summary>
		/// <param name="item">What it's for, or "" for food</param>
		/// <param name="villageBiome">The village's biome, by VikingGear's order</param>
		/// <param name="gives">Checks whether a biome's prey or plants give an item, or for "", food</param>
		/// <returns>The biomes, by VikingGear's order, easiest first, never none</returns>
		internal static List<int> TargetBiomes(string item, int villageBiome, System.Func<int, string, bool> gives)
		{
			List<int> biomes = new List<int>();
			if (item == BranchWood && gives(villageBiome, item))
			{
				biomes.Add(villageBiome);
				return(biomes);
			}
			for (int biome = 0; biome <= villageBiome && item.Length > 0; biome++)
			{
				if (gives(biome, item))
				{
					biomes.Add(biome);
				}
			}
			if (biomes.Count == 0)
			{
				biomes.Add(TargetBiome(item, villageBiome, gives));
			}
			return(biomes);
		}

		/// <summary>
		/// Lists every biome a quest hunting or foraging could go to (see TargetBiomes)
		/// </summary>
		/// <param name="kind">The quest, hunting or foraging</param>
		/// <param name="item">What it's for, or "" for food</param>
		/// <param name="villageBiome">The village's biome, by VikingGear's order</param>
		/// <returns>The biomes, by VikingGear's order, easiest first</returns>
		internal static List<int> BiomesFor(QuestKind kind, string item, int villageBiome)
		{
			if (kind == QuestKind.Hunt)
			{
				return(TargetBiomes(item, villageBiome, (int biome, string wanted) => PreyFor(biome, wanted).Count > 0));
			}
			return(TargetBiomes(item, villageBiome, ForageGives));
		}

		/// <summary>
		/// Checks whether foraging in a biome gives an item - a plant there that's it, or for food, a plant foraging for
		/// food picks there that's food, so the Swamp's and the Mountains' seeds never draw foraging for food
		/// </summary>
		/// <param name="biome">The biome, by VikingGear's order</param>
		/// <param name="item">The item's prefab name, or "" for food</param>
		/// <returns>True when it does</returns>
		internal static bool ForageGives(int biome, string item)
		{
			List<string> plants = PlantsFor(biome, item);
			return((item.Length > 0) ? (plants.Count > 0) : plants.Exists(IsFoodPlant));
		}

		/// <summary>
		/// Gets the biome a quest hunting or foraging works in - the one its road went to, when it's one it could go to,
		/// or else the one BiomeFor picks
		/// </summary>
		/// <param name="kind">The quest, hunting or foraging</param>
		/// <param name="item">What it's for, or "" for food</param>
		/// <param name="villageBiome">The village's biome, by VikingGear's order</param>
		/// <param name="roadBiome">The biome its road went to, by VikingGear's order, or -1 when it isn't known</param>
		/// <returns>The biome, by VikingGear's order</returns>
		internal static int WorksIn(QuestKind kind, string item, int villageBiome, int roadBiome)
		{
			bool known = (roadBiome >= 0 && BiomesFor(kind, item, villageBiome).Contains(roadBiome));
			// A village that grows nothing hunts for food in an easier biome when that brings more home (see
			// QuestTargets.BestHuntGround)
			bool easier = (kind == QuestKind.Hunt && item.Length == 0 && roadBiome >= 0 && roadBiome <= villageBiome && PreyFor(roadBiome, "").Count > 0);
			return((known || easier) ? roadBiome : BiomeFor(kind, item, villageBiome));
		}

		/// <summary>
		/// Lists the plants foraging in a biome picks - the one it's for, wood from the branches lying there (see
		/// BranchGrowth), flint in the Meadows (see Flint), or going for food, every plant growing there but what it
		/// brings home along with them (see PickedAlong) and what's picked only by name (see OnlyByName), thistle among the
		/// Black Forest's blueberries
		/// </summary>
		/// <param name="biome">The biome, by VikingGear's order</param>
		/// <param name="item">What it's for, or "" for food</param>
		/// <returns>The prefab names, none when nothing there gives it</returns>
		internal static List<string> PlantsFor(int biome, string item)
		{
			List<string> plants = new List<string>();
			if (item == BranchWood)
			{
				if (biome >= 0 && BranchGrowth.Grows(biome))
				{
					plants.Add(BranchWood);
				}
				return(plants);
			}
			if (item == Flint)
			{
				if (biome == ResourceBook.Meadows)
				{
					plants.Add(Flint);
				}
				return(plants);
			}
			if (biome < 0 || biome >= Forage.Length)
			{
				return(plants);
			}
			Dictionary<string, float> along = AlongWith(biome, "");
			foreach (string plant in Forage[biome])
			{
				bool wanted = ((item.Length > 0) ? (plant == item) : (!along.ContainsKey(plant) && !OnlyByName(plant)));
				if (wanted)
				{
					plants.Add(plant);
				}
			}
			return(plants);
		}

		/// <summary>
		/// Gets what foraging in a biome brings home besides the plants it picks (see PickedAlong) - only going for food,
		/// since foraging for something the village wants picks only that
		/// </summary>
		/// <param name="biome">The biome, by VikingGear's order</param>
		/// <param name="item">What it's for, or "" for food</param>
		/// <returns>How many of each it brings home for every plant picked, by prefab name, empty for none</returns>
		internal static Dictionary<string, float> AlongWith(int biome, string item)
		{
			if (item.Length > 0 || !PickedAlong.TryGetValue(biome, out Dictionary<string, float> along))
			{
				return(new Dictionary<string, float>());
			}
			return(along);
		}

		/// <summary>
		/// Checks whether foraging picks a plant only when it's for that plant - the Mistlands' mushrooms, the Ashlands'
		/// fiddleheads and smoke puffs and the Deep North's lingonberries, as foraging for food brings home far more from the
		/// Plains' cloudberries
		/// </summary>
		/// <param name="plant">The plant's prefab name</param>
		/// <returns>True when it does</returns>
		internal static bool OnlyByName(string plant)
		{
			return(PickedByName(ResourceBook.Mistlands, plant) || PickedByName(ResourceBook.AshLands, plant) || PickedByName(ResourceBook.DeepNorth, plant));
		}

		/// <summary>
		/// Checks whether a plant is one of those foraging picks only by name in a biome (see OnlyByName)
		/// </summary>
		/// <param name="biome">The biome, by VikingGear's order</param>
		/// <param name="plant">The plant's prefab name</param>
		/// <returns>True when it is</returns>
		internal static bool PickedByName(int biome, string plant)
		{
			return(biome >= ResourceBook.Mistlands && biome < Forage.Length && System.Array.IndexOf(Forage[biome], plant) >= 0);
		}

		/// <summary>
		/// Checks whether a plant foraging picks is food, which the vikings talk of as food growing wild
		/// </summary>
		/// <param name="plant">The plant's prefab name</param>
		/// <returns>True when it's food</returns>
		internal static bool IsFoodPlant(string plant)
		{
			return(System.Array.IndexOf(NotFood, plant) < 0);
		}

		/// <summary>
		/// Lists the prey a hunt in a biome takes - those that drop what it's for, birds among them, or going for food,
		/// those that drop food, or with null, any prey there
		/// </summary>
		/// <param name="biome">The biome, by VikingGear's order</param>
		/// <param name="item">What it's for, "" for food, or null for anything</param>
		/// <returns>The prefab names, none when no prey there gives it or the drops can't be read</returns>
		internal static List<string> PreyFor(int biome, string item)
		{
			List<string> prey = new List<string>();
			if (ZNetScene.instance == null)
			{
				return(prey);
			}
			foreach (PreyKind kind in HuntPrey.Kinds)
			{
				if (HuntPrey.OnHuntQuests(kind.Prefab) && VikingGear.IndexOf(kind.Biome) == biome && Drops(kind.Prefab, item))
				{
					prey.Add(kind.Prefab);
				}
			}
			if (!string.IsNullOrEmpty(item) && biome >= 0 && biome < Birds.Length)
			{
				prey.AddRange(System.Array.FindAll(Birds[biome], (string bird) => Drops(bird, item)));
			}
			return(prey);
		}

		/// <summary>
		/// Checks whether a creature drops food - something cooked or eaten as food, like meat
		/// </summary>
		/// <param name="prefab">The creature's prefab name</param>
		/// <returns>True when it does</returns>
		internal static bool DropsFood(string prefab)
		{
			return(Drops(prefab, ""));
		}

		/// <summary>
		/// Checks whether a creature drops an item, or something cooked or eaten as food
		/// </summary>
		/// <param name="prefab">The creature's prefab name</param>
		/// <param name="item">The item, "" for food, or null for anything</param>
		/// <returns>True when it does</returns>
		private static bool Drops(string prefab, string item)
		{
			foreach (LootDrop drop in TableOf(prefab).Drops)
			{
				bool wanted = ((item == null) || ((item.Length > 0) ? (drop.Item == item) : IsFood(drop.Item)));
				if (wanted)
				{
					return(true);
				}
			}
			return(false);
		}

		/// <summary>
		/// Checks whether an item is food - cooked first, or eaten as it is
		/// </summary>
		/// <param name="item">The item's prefab name</param>
		/// <returns>True when it is</returns>
		private static bool IsFood(string item)
		{
			return(VillageCooking.IsRaw(item) || TripForage.Edible(item));
		}

		/// <summary>
		/// Works out how much food a kill drops on average - each drop that's food by its chance and its average amount
		/// </summary>
		/// <param name="table">What the kill drops</param>
		/// <param name="isFood">Checks whether an item is food</param>
		/// <returns>How much food, 0 for none</returns>
		internal static float FoodOf(LootTable table, System.Func<string, bool> isFood)
		{
			float food = 0f;
			foreach (LootDrop drop in table.Drops)
			{
				if (isFood(drop.Item))
				{
					food += drop.Chance * (drop.Min + System.Math.Max(drop.Min, drop.Max)) / 2f;
				}
			}
			return(food * table.Chance);
		}

		/// <summary>
		/// Works out what a prey is worth to a hunt for food - the food it drops, what its goods trade for (see
		/// FoodTrade.GoodsPrices), and the time it takes
		/// </summary>
		/// <param name="prefab">The prey's prefab name</param>
		/// <returns>What it's worth</returns>
		internal static HungryVillages.Prey PreyWorth(string prefab)
		{
			LootTable table = TableOf(prefab);
			float goods = 0f;
			foreach (KeyValuePair<string, int> good in FoodTrade.GoodsPrices)
			{
				goods += QuestYield.AverageOf(table, good.Key) * good.Value;
			}
			return(new HungryVillages.Prey { Food = FoodOf(table, IsFood), Goods = goods, Effort = EffortOf(prefab) });
		}

		/// <summary>
		/// Works out how often an Ashlands or Deep North city's hunt for meat takes each prey, by the meat the city is short
		/// of (see KillsToFill)
		/// </summary>
		/// <param name="village">The village or city</param>
		/// <param name="prey">The prey it hunts, by prefab name</param>
		/// <returns>Each one's weight, in the order of the prey, or null for any other village or city, or one short of no
		/// meat these drop</returns>
		private static List<float> CityHuntWeights(Village village, List<string> prey)
		{
			CityKind city = CityKind.BaseOf(village);
			if (city != CityKind.Ashlands && city != CityKind.DeepNorth)
			{
				return(null);
			}
			return(KillsToFill(prey.ConvertAll(TableOf), CityNeeds.HuntedShort(CityLedger.Of(village))));
		}

		/// <summary>
		/// Works out how many of each prey it takes on average to fill what a city is short of, so a hunt that takes each
		/// that often fills all of it at about the same time
		/// </summary>
		/// <param name="tables">What each prey drops</param>
		/// <param name="lacking">How much of each meat the city is short of, by prefab name</param>
		/// <returns>How many of each, in the order of the tables, or null when none of them drop anything it's short of</returns>
		internal static List<float> KillsToFill(List<LootTable> tables, Dictionary<string, int> lacking)
		{
			List<float> kills = tables.ConvertAll((LootTable table) =>
			{
				float most = 0f;
				foreach (KeyValuePair<string, int> meat in lacking)
				{
					float each = QuestYield.AverageOf(table, meat.Key);
					most = ((each > 0f) ? System.Math.Max(most, meat.Value / each) : most);
				}
				return(most);
			});
			return(kills.Exists((float count) => count > 0f) ? kills : null);
		}

		/// <summary>
		/// Picks one of several at random by their weights, or evenly when they have none
		/// </summary>
		/// <param name="weights">Each one's weight, or null for even</param>
		/// <param name="count">How many there are</param>
		/// <param name="roll">A random number from 0 to 1</param>
		/// <returns>The index of the one picked</returns>
		internal static int PickWeighted(List<float> weights, int count, double roll)
		{
			float total = 0f;
			for (int i = 0; weights != null && i < weights.Count; i++)
			{
				total += System.Math.Max(0f, weights[i]);
			}
			if (total <= 0f)
			{
				return(System.Math.Min(count - 1, (int)(roll * count)));
			}
			double at = roll * total;
			for (int i = 0; i < weights.Count; i++)
			{
				at -= System.Math.Max(0f, weights[i]);
				if (at < 0.0)
				{
					return(i);
				}
			}
			return(weights.Count - 1);
		}

		/// <summary>
		/// Gets how many prey's time a prey takes a hunter (see PreyEffort)
		/// </summary>
		/// <param name="prefab">The prey's prefab name</param>
		/// <returns>How many, 1 for most</returns>
		internal static float EffortOf(string prefab)
		{
			return(PreyEffort.TryGetValue(prefab, out float effort) ? effort : 1f);
		}

		/// <summary>
		/// Checks whether a hunter has time left for another prey - always for its first, however long it takes
		/// </summary>
		/// <param name="spent">How many prey's time it has spent</param>
		/// <param name="effort">How many prey's time the next takes (see EffortOf)</param>
		/// <param name="most">The most prey's time it spends</param>
		/// <param name="taken">How many it has taken</param>
		/// <returns>True when it has</returns>
		internal static bool HasTimeFor(float spent, float effort, int most, int taken)
		{
			return(taken == 0 || spent + effort <= most + EffortSlack);
		}

		/// <summary>
		/// Rolls what a creature drops when it's killed
		/// </summary>
		/// <param name="prefab">The creature's prefab name</param>
		/// <param name="rng">The random numbers</param>
		/// <param name="rolled">What's found, added to</param>
		internal static void RollKill(string prefab, System.Random rng, Dictionary<string, int> rolled)
		{
			QuestSim.Roll(TableOf(prefab), rng, rolled);
		}

		/// <summary>
		/// Works out what a quest brings back besides what its tools get (see QuestGame.Gather) - hunting the prey of the
		/// biome it goes to, foraging what grows there, finding wild bees, or the chests and creatures of the place it goes
		/// to - each viking's hunting, foraging or finding raised by its own skill, all of it scaled by the world's
		/// resource rate, sharing out the kills, and for the quests trading with Haldor, what the first viking takes along
		/// to spend
		/// </summary>
		/// <param name="village">The village</param>
		/// <param name="record">The quest, its plans made</param>
		/// <param name="members">Its vikings</param>
		/// <param name="spaces">The room each of them has to carry things home, in the order of the members</param>
		/// <param name="most">For a hunt, the most prey each hunter takes, and for foraging, how many plants each forager
		/// picks - as many as there's daylight for</param>
		/// <param name="found">What it brings back, added to</param>
		/// <param name="roadBiome">The biome its road went to, by VikingGear's order, or -1 when it isn't known</param>
		/// <param name="extraLevels">The levels a forsaken power adds to the skill its finds go by, on the whole (see
		/// QuestPowers), or 0</param>
		/// <returns>For a hunt, the most prey's time any hunter spent (see EffortOf), which the hunt takes as long as, for a
		/// flight for a hook, how many rock spires it searches, or else 0</returns>
		public static int Roll(Village village, QuestRecord record, List<Humanoid> members, List<CarrySpace> spaces, int most, Dictionary<string, int> found, int roadBiome, float extraLevels)
		{
			if (ResourceBook.IsTrade(record.Kind))
			{
				PlanSpending(village, record, members, spaces);
				return(0);
			}
			System.Random rng = new System.Random(record.Id.GetHashCode());
			Dictionary<string, int> rolled = new Dictionary<string, int>();
			int kills = 0;
			int mostTaken = 0;
			int[] taken = null;
			Skills.SkillType skill = FindSkill(record.Kind, record.Item);
			if (record.Kind == QuestKind.Hunt || record.Kind == QuestKind.Forage)
			{
				int biome = WorksIn(record.Kind, record.Item, QuestGame.TargetsFrom(record.Kind, record.Item, VillageCooking.VillageBiome(village)), roadBiome);
				if (record.Kind == QuestKind.Hunt)
				{
					List<string> prey = Hunted(biome, record.Item);
					// Hunting for food, the prey that drop more meat are taken more often, or for an Ashlands or Deep
					// North city, those whose meat it's shorter of
					List<float> weights = ((record.Item.Length == 0) ? (CityHuntWeights(village, prey) ?? prey.ConvertAll((string kind) => FoodOf(TableOf(kind), IsFood))) : null);
					taken = RollHunts(prey, weights, biome, members, skill, spaces, most, rng, rolled, out int[] spent);
					for (int i = 0; i < taken.Length; i++)
					{
						kills += taken[i];
						mostTaken = Mathf.Max(mostTaken, spent[i]);
					}
				}
				else
				{
					RollForage(PlantsFor(biome, record.Item), AlongWith(biome, record.Item), members, skill, extraLevels, most, rng, rolled);
					AddAll(PickedUpBy(biome, members.Count), rolled);
					string chest = ForagerChest(biome);
					if (chest != null)
					{
						LootTable opened = TableOf(chest);
						for (int i = 0; i < members.Count; i++)
						{
							QuestSim.Roll(opened, rng, rolled);
						}
					}
				}
			}
			else if (record.Kind == QuestKind.FindBees)
			{
				for (int i = 0; i < members.Count; i++)
				{
					Dictionary<string, int> hive = new Dictionary<string, int>();
					QuestSim.Roll(WildHive, rng, hive);
					QuestSim.ApplyBonus(hive, BonusOf(members, i, skill, extraLevels));
					AddAll(hive, rolled);
				}
			}
			else if (record.Kind == QuestKind.FetchHook)
			{
				mostTaken = SpireHooks.Search(TableOf(SpireHooks.Chest), TableOf(SpireHooks.Guard), rng, rolled, out int guards);
				kills += guards;
			}
			List<LootSource> sources = ((record.Kind == QuestKind.FetchHook) ? new List<LootSource>() : Sources(record.Kind));
			foreach (LootSource source in sources)
			{
				LootTable table = TableOf(source.Prefab);
				int count = source.CountFor(members.Count);
				for (int i = 0; i < count; i++)
				{
					QuestSim.Roll(table, rng, rolled);
				}
				kills += (source.Kill ? KillsWorth(source.Prefab, count) : 0);
			}
			// A boss's trophy is the players' to win, not the vikings'
			foreach (string trophy in BossTrophies)
			{
				rolled.Remove(trophy);
			}
			// What a kill drops that's no item, like the tiny pulps a shapeless pulp splits into, isn't brought home
			if (ObjectDB.instance != null)
			{
				foreach (string name in new List<string>(rolled.Keys))
				{
					if (QuestGame.ItemData(name) == null)
					{
						rolled.Remove(name);
					}
				}
			}
			// What a quest that takes a tool was for comes from the tools, not twice from the place
			bool tooled = (record.Plans.Exists((MemberPlan plan) => plan.Hits > 0));
			if (tooled)
			{
				rolled.Remove(record.Item);
			}
			foreach (KeyValuePair<string, int> entry in rolled)
			{
				QuestSim.Add(found, entry.Key, QuestGame.Scale(entry.Key, entry.Value));
			}
			if (!tooled && record.Kind != QuestKind.FetchHook && record.Item.Length > 0 && !found.ContainsKey(record.Item) && rolled.Count == 0)
			{
				QuestSim.Add(found, record.Item, QuestGame.Scale(record.Item, Mathf.Max(1, record.Amount)));
			}
			// Each hunter counts the prey it took, and the rest share their kills out
			for (int i = 0; i < record.Plans.Count && kills > 0; i++)
			{
				bool own = (taken != null && i < taken.Length);
				record.Plans[i].Kills = (own ? taken[i] : kills / record.Plans.Count + ((i < kills % record.Plans.Count) ? 1 : 0));
			}
			return(mostTaken);
		}

		/// <summary>
		/// Lists the prey a hunt in a biome takes (see PreyFor), or when none there gives what it's for, any prey there
		/// </summary>
		/// <param name="biome">The biome, by VikingGear's order</param>
		/// <param name="item">What it's for, or "" for food</param>
		/// <returns>The prefab names, none when the drops can't be read</returns>
		private static List<string> Hunted(int biome, string item)
		{
			List<string> prey = PreyFor(biome, item);
			return((prey.Count > 0) ? prey : PreyFor(biome, null));
		}

		/// <summary>
		/// Rolls a hunt for each hunter - a prey at a time, each taking as many prey's time as EffortOf says, until it has
		/// spent as long as there's daylight for, or once it has spent QuestRules.HuntKillsLeast, until what the next would
		/// drop is more than it has room left to carry - and the creatures that come at hunters there (see
		/// HuntAttackers), what each takes raised by its own skill
		/// </summary>
		/// <param name="prey">The prey they hunt, by prefab name</param>
		/// <param name="weights">How often each prey is taken, in the order of the prey, or null for evenly</param>
		/// <param name="biome">The biome they hunt in, by VikingGear's order</param>
		/// <param name="members">The hunters</param>
		/// <param name="skill">The skill that raises what they take</param>
		/// <param name="spaces">The room each hunter has to carry things home, in the order of the hunters</param>
		/// <param name="most">The most prey's time each hunter spends</param>
		/// <param name="rng">The random numbers</param>
		/// <param name="rolled">What's found, added to</param>
		/// <param name="spentBy">Set to how many prey's time each hunter spent, in the order of the hunters</param>
		/// <returns>How many prey and attackers each hunter killed, in the order of the hunters</returns>
		private static int[] RollHunts(List<string> prey, List<float> weights, int biome, List<Humanoid> members, Skills.SkillType skill, List<CarrySpace> spaces, int most, System.Random rng, Dictionary<string, int> rolled, out int[] spentBy)
		{
			int[] takenBy = new int[spaces.Count];
			spentBy = new int[spaces.Count];
			if (prey.Count == 0)
			{
				return(takenBy);
			}
			for (int i = 0; i < spaces.Count; i++)
			{
				float bonus = BonusOf(members, i, skill, 0f);
				Dictionary<string, int> haul = new Dictionary<string, int>();
				float carried = 0f;
				int taken = 0;
				float spent = 0f;
				while (spent < most - EffortSlack)
				{
					string kind = prey[PickWeighted(weights, prey.Count, rng.NextDouble())];
					float effort = EffortOf(kind);
					if (!HasTimeFor(spent, effort, most, taken))
					{
						break;
					}
					Dictionary<string, int> kill = new Dictionary<string, int>();
					RollKill(kind, rng, kill);
					float weight = 0f;
					foreach (KeyValuePair<string, int> drop in kill)
					{
						weight += QuestGame.WeightOf(drop.Key) * drop.Value * (1f + bonus);
					}
					if (spent >= QuestRules.HuntKillsLeast - EffortSlack && carried + weight > spaces[i].WeightRoom)
					{
						break;
					}
					AddAll(kill, haul);
					carried += weight;
					spent += effort;
					taken++;
				}
				if (HuntAttackers.TryGetValue(biome, out string attacker))
				{
					for (int fought = 0; fought < HuntAttackersEach; fought++)
					{
						RollKill(attacker, rng, haul);
					}
					taken += HuntAttackersEach;
				}
				QuestSim.ApplyBonus(haul, bonus);
				AddAll(haul, rolled);
				takenBy[i] = taken;
				spentBy[i] = Mathf.CeilToInt(spent - EffortSlack);
			}
			return(takenBy);
		}

		/// <summary>
		/// Rolls foraging for each forager (see ForageHaul), what each picks raised by its own skill
		/// </summary>
		/// <param name="plants">The plants they pick, by prefab name</param>
		/// <param name="along">What they bring home besides for every plant picked (see AlongWith)</param>
		/// <param name="members">The foragers</param>
		/// <param name="skill">The skill that raises what they pick</param>
		/// <param name="extraLevels">The levels a forsaken power adds to the skill, on the whole, or 0</param>
		/// <param name="picks">How many plants each picks</param>
		/// <param name="rng">The random numbers</param>
		/// <param name="rolled">What's found, added to</param>
		private static void RollForage(List<string> plants, Dictionary<string, float> along, List<Humanoid> members, Skills.SkillType skill, float extraLevels, int picks, System.Random rng, Dictionary<string, int> rolled)
		{
			for (int i = 0; i < members.Count; i++)
			{
				Dictionary<string, int> haul = ForageHaul(plants, along, picks, rng);
				QuestSim.ApplyBonus(haul, BonusOf(members, i, skill, extraLevels));
				AddAll(haul, rolled);
			}
		}

		/// <summary>
		/// Works out what a forage's vikings pick up on the way in the biome they forage in (see ForagerPicksUp)
		/// </summary>
		/// <param name="biome">The biome, by VikingGear's order</param>
		/// <param name="foragers">How many went</param>
		/// <returns>How many of each, by prefab name</returns>
		internal static Dictionary<string, int> PickedUpBy(int biome, int foragers)
		{
			Dictionary<string, int> picked = new Dictionary<string, int>();
			if (foragers <= 0 || !ForagerPicksUp.TryGetValue(biome, out Dictionary<string, int> each))
			{
				return(picked);
			}
			foreach (KeyValuePair<string, int> entry in each)
			{
				picked[entry.Key] = entry.Value * foragers;
			}
			return(picked);
		}

		/// <summary>
		/// Gets the treasure chest each forager opens on the way in the biome they forage in (see ForagerOpens)
		/// </summary>
		/// <param name="biome">The biome, by VikingGear's order</param>
		/// <returns>The chest's prefab name, or null for none</returns>
		internal static string ForagerChest(int biome)
		{
			return(ForagerOpens.TryGetValue(biome, out string chest) ? chest : null);
		}

		/// <summary>
		/// Rolls what one forager picks before their skill adds to it - each pick one of the plants they're picking and a
		/// few of its fruit (see FruitPerPick), and with each, what they bring home besides (see AlongWith), a share of
		/// one coming as that chance of one
		/// </summary>
		/// <param name="plants">The plants they pick, by prefab name</param>
		/// <param name="along">What they bring home besides for every plant picked, by prefab name</param>
		/// <param name="picks">How many plants they pick</param>
		/// <param name="rng">The random numbers</param>
		/// <returns>What they pick, by prefab name</returns>
		internal static Dictionary<string, int> ForageHaul(List<string> plants, Dictionary<string, float> along, int picks, System.Random rng)
		{
			Dictionary<string, int> haul = new Dictionary<string, int>();
			if (plants.Count == 0)
			{
				return(haul);
			}
			for (int pick = 0; pick < picks; pick++)
			{
				string plant = plants[rng.Next(plants.Count)];
				int[] fruit = FruitPerPick(plant);
				QuestSim.Add(haul, plant, rng.Next(fruit[0], fruit[1] + 1));
				foreach (KeyValuePair<string, float> extra in along)
				{
					int count = (int)System.Math.Floor(extra.Value);
					if (rng.NextDouble() < extra.Value - count)
					{
						count++;
					}
					if (count > 0)
					{
						QuestSim.Add(haul, extra.Key, count);
					}
				}
			}
			return(haul);
		}

		/// <summary>
		/// Gets how many of its fruit a plant picked foraging gives, least and most (see PerPickLeast and PatchPicks)
		/// </summary>
		/// <param name="plant">The plant's prefab name</param>
		/// <returns>The least and the most</returns>
		internal static int[] FruitPerPick(string plant)
		{
			int[] patch;
			return((PatchPicks.TryGetValue(plant, out patch)) ? patch : new[] { PerPickLeast, PerPickMost });
		}

		/// <summary>
		/// Cuts what a quest finds of an item down to as many as the village wants
		/// </summary>
		/// <param name="found">What it finds, by prefab name, cut down</param>
		/// <param name="item">The item's prefab name</param>
		/// <param name="amount">How many the village wants</param>
		/// <returns>How many were cut</returns>
		internal static int CapHaul(Dictionary<string, int> found, string item, int amount)
		{
			if (!found.TryGetValue(item, out int count) || count <= amount)
			{
				return(0);
			}
			found[item] = amount;
			return(count - amount);
		}

		/// <summary>
		/// Works out how much more one of a quest's vikings finds by its skill (see QuestSim.SkillBonus)
		/// </summary>
		/// <param name="members">The quest's vikings</param>
		/// <param name="index">Which of them</param>
		/// <param name="skill">The skill, or None</param>
		/// <param name="extraLevels">The levels a forsaken power adds to the skill, on the whole, or 0</param>
		/// <returns>The share more</returns>
		private static float BonusOf(List<Humanoid> members, int index, Skills.SkillType skill, float extraLevels)
		{
			bool skilled = (skill != Skills.SkillType.None && index < members.Count && members[index] != null);
			return(skilled ? QuestSim.SkillBonus(members[index].GetSkillFactor(skill) * 100f + extraLevels) : 0f);
		}

		/// <summary>
		/// Adds everything found in one tally to another
		/// </summary>
		/// <param name="from">What's added</param>
		/// <param name="to">What it's added to</param>
		private static void AddAll(Dictionary<string, int> from, Dictionary<string, int> to)
		{
			foreach (KeyValuePair<string, int> entry in from)
			{
				QuestSim.Add(to, entry.Key, entry.Value);
			}
		}

		/// <summary>
		/// Reads what a creature, chest or plant drops from its prefab - a creature's drops, a chest's default items, what
		/// a bird drops when it's shot, a plant's fruit and extra drops, or an item lying to be picked up, like Mörkhalla's
		/// gemstones (see PickedUp)
		/// </summary>
		/// <param name="prefab">The prefab name</param>
		/// <returns>The table, empty when it can't be read</returns>
		internal static LootTable TableOf(string prefab)
		{
			GameObject found = ((ZNetScene.instance != null) ? ZNetScene.instance.GetPrefab(prefab) : null);
			if (found == null)
			{
				return(new LootTable());
			}
			CharacterDrop drops = found.GetComponent<CharacterDrop>();
			if (drops != null)
			{
				return(QuestGame.FromCharacterDrop(drops));
			}
			Container chest = found.GetComponent<Container>();
			if (chest != null)
			{
				return(QuestGame.FromDropTable(chest.m_defaultItems));
			}
			DropOnDestroyed dropped = found.GetComponent<DropOnDestroyed>();
			if (dropped != null)
			{
				return(QuestGame.FromDropTable(dropped.m_dropWhenDestroyed));
			}
			PickableItem item = found.GetComponent<PickableItem>();
			if (item != null)
			{
				return(PickedUp(item));
			}
			Pickable pickable = found.GetComponent<Pickable>();
			LootTable table = new LootTable { Picks = false };
			if (pickable != null && pickable.m_itemPrefab != null)
			{
				table.Drops.Add(new LootDrop { Item = pickable.m_itemPrefab.name, Min = pickable.m_amount, Max = pickable.m_amount });
			}
			// What a pickable drops besides its item when it's picked, like the coins in an infested mine's treasure
			if (pickable != null && pickable.m_extraDrops != null && !pickable.m_extraDrops.IsEmpty())
			{
				table.Also = QuestGame.FromDropTable(pickable.m_extraDrops);
			}
			return(table);
		}

		/// <summary>
		/// Reads what an item lying to be picked up gives - its own item, or one of its random items, each as likely, the
		/// way PickableItem.SetupRandomPrefab picks one
		/// </summary>
		/// <param name="item">The item lying there</param>
		/// <returns>The table, empty when it holds no item</returns>
		private static LootTable PickedUp(PickableItem item)
		{
			LootTable table = new LootTable { Picks = true };
			if (item.m_itemPrefab != null)
			{
				int stack = Mathf.Max(1, item.m_stack);
				table.Drops.Add(new LootDrop { Item = item.m_itemPrefab.name, Min = stack, Max = stack });
				return(table);
			}
			foreach (PickableItem.RandomItem random in item.m_randomItemPrefabs)
			{
				if (random.m_itemPrefab != null)
				{
					table.Drops.Add(new LootDrop { Item = random.m_itemPrefab.name, Min = random.m_stackMin, Max = random.m_stackMax });
				}
			}
			return(table);
		}

		/// <summary>
		/// Has a quest trading with Haldor take along what it spends - the first of them every piece of treasure in the
		/// village's chests to sell, and to buy hoops or Ymir flesh, the coins too, to buy circlets and belts, only the
		/// coins and treasure that pay for them (see HaldorTrade.Payment), or on a trip for pockets, each of them who
		/// lacks them a share of the coins and treasure that pays for theirs (see HaldorTrade.SplitPurse) - or trading
		/// for food, the coins and treasure, and the goods to spare that make up what they don't pay for, the trip going for
		/// no more than the first of them can carry home (see CityFoodTrips.Trim), or from a city,
		/// the Merchant what pays for the meals or a harbor's supplies they can carry home (see CityFoodTrips.PlanPayment),
		/// buying barley, each the coins for as much of it as they can carry home, the trip buying no more than that (see
		/// FoodTrade.BarleyShares), buying spice or bait, the first of them what pays for it, or selling a city's excess, as much of
		/// it as each can carry (see CityExcess.Share). A city's trip for circlets, belts or pockets leaves what the city
		/// keeps back (see GearTrips.Reserve) in its chests, and every other trip but one for spice the coins it keeps for
		/// that (see CitySpice.CoinReserve)
		/// </summary>
		/// <param name="village">The village</param>
		/// <param name="record">The quest, its plans made</param>
		/// <param name="members">Its vikings, in the order of its plans</param>
		/// <param name="spaces">The room each of them has to carry things home, in the order of the members</param>
		private static void PlanSpending(Village village, QuestRecord record, List<Humanoid> members, List<CarrySpace> spaces)
		{
			if (record.Plans.Count == 0)
			{
				return;
			}
			if (record.Kind == QuestKind.BuyBarley)
			{
				List<int> barley = FoodTrade.BarleyShares(FoodTrade.Count(record.Buys), spaces, QuestGame.WeightOf(FoodTrade.Barley), QuestGame.StackOf(FoodTrade.Barley));
				int bought = 0;
				for (int i = 0; i < barley.Count && i < record.Plans.Count; i++)
				{
					if (barley[i] > 0)
					{
						record.Plans[i].Spend = new List<KeyValuePair<string, int>> { new KeyValuePair<string, int>(ResourceBook.Coins, barley[i] * FoodTrade.GoodsPrice(FoodTrade.Barley)) };
						bought += barley[i];
					}
				}
				record.Buys = new List<KeyValuePair<string, int>> { new KeyValuePair<string, int>(FoodTrade.Barley, bought) };
				record.Amount = bought;
				return;
			}
			if (record.Kind == QuestKind.SellExcess)
			{
				List<KeyValuePair<string, int>> goods = CityExcess.Of(village);
				Dictionary<string, float> weights = new Dictionary<string, float>();
				foreach (KeyValuePair<string, int> good in goods)
				{
					ItemDrop.ItemData data = QuestGame.ItemData(good.Key);
					weights[good.Key] = ((data != null) ? data.m_shared.m_weight : 1f);
				}
				List<float> rooms = new List<float>();
				for (int i = 0; i < members.Count && i < record.Plans.Count; i++)
				{
					PlayerLikeVikingBody body = members[i] as PlayerLikeVikingBody;
					rooms.Add((body != null) ? body.GetMaxCarryWeight() - members[i].GetInventory().GetTotalWeight() - CityExcess.PackRoom : 0f);
				}
				List<List<KeyValuePair<string, int>>> loads = CityExcess.Share(goods, weights, rooms);
				for (int i = 0; i < loads.Count; i++)
				{
					record.Plans[i].Spend = loads[i];
				}
				return;
			}
			Dictionary<string, int> spend = new Dictionary<string, int>();
			foreach (Container chest in VillageLife.VillageChests(village))
			{
				foreach (ItemDrop.ItemData item in chest.GetInventory().GetAllItems())
				{
					string name = ((item.m_dropPrefab != null && !VikingItems.IsCarried(item)) ? item.m_dropPrefab.name : null);
					bool treasure = (name != null && System.Array.IndexOf(ResourceBook.Treasure, name) >= 0);
					bool coins = (name == ResourceBook.Coins && (ResourceBook.IsPurchase(record.Kind) || ResourceBook.BuysAtVillage(record.Kind)));
					if (treasure || coins)
					{
						QuestSim.Add(spend, name, item.m_stack);
					}
				}
			}
			// A city sells all but what its Shop keeps of each treasure (see CityTreasury)
			bool gear = GearTrips.BuysGear(record.Kind);
			System.Func<string, int> valueOf = (string treasure) => FoodTrade.PurseValue(new Dictionary<string, int> { { treasure, 1 } });
			if (village.IsCity() && (gear || record.Kind == QuestKind.SellTreasure || ResourceBook.BuysAtVillage(record.Kind) || CitySpice.IsTrip(record.Kind) || record.Kind == QuestKind.BuyBait))
			{
				foreach (string name in new List<string>(spend.Keys))
				{
					int sold = ((name == ResourceBook.Coins) ? spend[name] : CityTreasury.ToSell(name, spend[name]));
					if (sold > 0)
					{
						spend[name] = sold;
					}
					else
					{
						spend.Remove(name);
					}
				}
			}
			if (CitySpice.IsTrip(record.Kind))
			{
				record.Plans[0].Spend = HaldorTrade.Payment(GearTrips.Cost(record.Buys, QuestGame.PriceOfItem), spend, valueOf);
				return;
			}
			// Nothing but spice spends the coins a city keeps for it - a trip for gear leaves them with the rest it keeps back
			// (see GearTrips.Reserve)
			if (village.IsCity() && !gear && record.Kind != QuestKind.SellTreasure)
			{
				spend = CitySpice.PastReserve(spend, valueOf);
			}
			if (village.IsCity() && ResourceBook.BuysAtVillage(record.Kind))
			{
				CityFoodTrips.PlanPayment(record, spend, spaces);
				return;
			}
			if (record.Kind == QuestKind.BuyBait)
			{
				record.Plans[0].Spend = HaldorTrade.Payment(GearTrips.Cost(record.Buys, QuestGame.PriceOfItem), spend, valueOf);
				return;
			}
			int mostBuyers = int.MaxValue;
			if (gear)
			{
				int held = CityLedger.Get(spend, ResourceBook.Coins);
				int cost = Mathf.Min(GearTrips.Cost(record.Buys, QuestGame.PriceOfItem), GearTrips.Budget(village.IsCity(), held, FoodTrade.PurseValue(spend) - held));
				spend[ResourceBook.Coins] = GearTrips.CoinsToTake(village.IsCity(), held);
				if (!ResourceBook.BuysPockets(record.Kind))
				{
					record.Plans[0].Spend = HaldorTrade.Payment(cost, spend, valueOf);
					return;
				}
				mostBuyers = cost / Mathf.Max(1, QuestGame.PriceOf(record.Kind));
			}
			// Trading for food, its goods to spare make up what its coins and treasure don't pay for, and the first of them
			// pays for it all and carries it home
			if (record.Kind == QuestKind.TradeFood)
			{
				record.Buys = CityFoodTrips.Trim(record.Buys, int.MaxValue, spaces[0], FoodTrade.PriceOf, QuestGame.WeightOf, QuestGame.StackOf);
				record.Amount = FoodTrade.Count(record.Buys);
				foreach (KeyValuePair<string, int> goods in FoodTrade.GoodsToSpend(village, FoodTrade.Cost(record.Buys) - FoodTrade.PurseValue(spend)))
				{
					QuestSim.Add(spend, goods.Key, goods.Value);
				}
			}
			if (!ResourceBook.BuysPockets(record.Kind))
			{
				record.Plans[0].Spend = new List<KeyValuePair<string, int>>(spend);
				return;
			}
			List<PurseStack> purse = new List<PurseStack>();
			foreach (KeyValuePair<string, int> stack in spend)
			{
				ItemDrop.ItemData data = QuestGame.ItemData(stack.Key);
				int value = ((stack.Key == ResourceBook.Coins) ? 1 : ((data != null) ? data.m_shared.m_value : 0));
				purse.Add(new PurseStack { Item = stack.Key, Count = stack.Value, Value = value });
			}
			List<int> buyers = new List<int>();
			for (int i = 0; i < members.Count && i < record.Plans.Count; i++)
			{
				if (buyers.Count < mostBuyers && VillageQuests.Lacks(record.Kind, members[i]))
				{
					buyers.Add(i);
				}
			}
			List<List<KeyValuePair<string, int>>> shares = HaldorTrade.SplitPurse(purse, buyers.Count, QuestGame.PriceOf(record.Kind));
			for (int i = 0; i < buyers.Count; i++)
			{
				record.Plans[buyers[i]].Spend = shares[i];
			}
		}

		/// <summary>
		/// Works out what a viking trading with Haldor brings home for what it took along - coins for the treasure or a
		/// city's excess sold, and buying something, what it bought (see ResourceBook.Bought) and the coins left over once
		/// it's paid for, or nothing at all when what it took won't pay for it
		/// </summary>
		/// <param name="kind">The quest</param>
		/// <param name="coins">The coins it took along</param>
		/// <param name="treasureValue">What the treasure or goods it took along sell for</param>
		/// <param name="price">What the quest buys costs</param>
		/// <param name="spends">Set to whether it spends what it took along</param>
		/// <returns>What it brings home, each item and how many</returns>
		internal static List<KeyValuePair<string, int>> Trade(QuestKind kind, int coins, int treasureValue, int price, out bool spends)
		{
			List<KeyValuePair<string, int>> loot = new List<KeyValuePair<string, int>>();
			int purse = coins + treasureValue;
			spends = false;
			if (kind == QuestKind.SellTreasure || kind == QuestKind.SellExcess)
			{
				spends = (treasureValue > 0);
				if (spends)
				{
					loot.Add(new KeyValuePair<string, int>(ResourceBook.Coins, purse));
				}
				return(loot);
			}
			if (!ResourceBook.IsPurchase(kind) || purse < price)
			{
				return(loot);
			}
			spends = true;
			loot.Add(new KeyValuePair<string, int>(ResourceBook.Bought(kind), 1));
			if (purse > price)
			{
				loot.Add(new KeyValuePair<string, int>(ResourceBook.Coins, purse - price));
			}
			return(loot);
		}
	}
}
