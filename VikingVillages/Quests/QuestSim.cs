using System.Collections.Generic;

namespace VikingVillages
{
	/// <summary>
	/// A tool a viking works with on a quest - how much a hit with it does, the viking's skill counted, its durability
	/// left and how much a hit wears it
	/// </summary>
	internal class QuestTool
	{
		public float Damage;
		public float Durability;
		public float Drain;
	}

	/// <summary>
	/// What the vikings' tools got done on a quest - how long it took, in seconds, how many of the item they got, and
	/// each tool's hits and durability left, in the order the tools were given
	/// </summary>
	internal class GatherResult
	{
		public float Seconds;
		public int Units;
		public List<int> Hits = new List<int>();
		public List<float> DurabilityLeft = new List<float>();
	}

	/// <summary>
	/// One thing a loot table can drop - the item, how many at least and at most, how likely it drops each time the
	/// table rolls, and how likely it's picked among the others, for a table that picks
	/// </summary>
	internal class LootDrop
	{
		public string Item;
		public int Min = 1;
		public int Max = 1;
		public float Chance = 1f;
		public float Weight = 1f;
	}

	/// <summary>
	/// A loot table - a creature's drops, each rolled on its own, or a chest's or rock's, which picks a number of its
	/// drops by their weights - with how likely it drops anything at all, and another table rolled along with it, like a
	/// pickable's extra drops, or null
	/// </summary>
	internal class LootTable
	{
		public List<LootDrop> Drops = new List<LootDrop>();
		public bool Picks;
		public int PicksMin = 1;
		public int PicksMax = 1;
		public bool OneOfEach;
		public float Chance = 1f;
		public LootTable Also;
	}

	/// <summary>
	/// How much room a viking has to carry things home - weight left under what it can carry, and empty slots
	/// </summary>
	internal class CarrySpace
	{
		public float WeightRoom;
		public int FreeSlots;
	}

	/// <summary>
	/// A food a viking carries on a quest or trip - the item, the health it adds, how much it heals every
	/// QuestSim.TickSeconds, how long it lasts at the world's food rate, in seconds, what kind of food it is, how many of
	/// it, and how far into the trip it has it, in seconds - 0 for what it set out with, later for what it finds on the
	/// way
	/// </summary>
	internal class QuestFood
	{
		public string Item;
		public float Health;
		public float Regen;
		public float Burn;
		public FoodKind Kind;
		public int Count;
		public float From;
	}

	/// <summary>
	/// A food a viking has eaten - the item, the health it adds, how much it heals every QuestSim.TickSeconds, how long
	/// it lasts at the world's food rate, what kind of food it is and how long it has left, in seconds
	/// </summary>
	internal class QuestMeal
	{
		public string Item;
		public float Health;
		public float Regen;
		public float Burn;
		public FoodKind Kind;
		public float Left;
	}

	/// <summary>
	/// A food a viking eats on a quest or trip, from when it's eaten - before it set out, for one it set out with -
	/// until it wears off, in seconds from when it sets out
	/// </summary>
	internal class QuestBite
	{
		public string Item;
		public float Health;
		public float Regen;
		public float Burn;
		public FoodKind Kind;
		public float Start;
		public float End;
	}

	/// <summary>
	/// What a viking eats on a quest or trip (see QuestSim.Eat) - how many of each food, its max health on average while
	/// it's out and as it gets there, the foods it has eaten that still last then, with the time each has left, and
	/// every food it eats along the way
	/// </summary>
	/// <remarks>
	/// A PC or NPC Dvergr's max health is set whatever it eats (see SetMaxHealth, 0 for a viking whose food sets it), and
	/// it eats only to heal, so what it eats depends on how hurt it gets. It starts out with what it carries in Carried,
	/// how many of each it has left in CarriedLeft, by the same index, and QuestSim.Health fills in what it eats and what
	/// lasts (see QuestSim.EatToHeal)
	/// </remarks>
	internal class QuestMeals
	{
		public Dictionary<string, int> Eaten = new Dictionary<string, int>();
		public float MaxHealth;
		public float EndMaxHealth;
		public List<QuestMeal> Lasting = new List<QuestMeal>();
		public List<QuestBite> Bites = new List<QuestBite>();
		public float SetMaxHealth;
		public List<QuestFood> Carried = new List<QuestFood>();
		public int[] CarriedLeft = new int[0];
	}

	/// <summary>
	/// Works out what happens to vikings out on a quest, where no one can see them - what their tools get done, what
	/// they find, what they can carry home, how hurt they come back, and what they eat and drink - apart from the game,
	/// so it can be tested
	/// </summary>
	/// <remarks>
	/// The numbers follow the game's where it has them: a swing of a tool does its damage times the viking's skill
	/// factor the way a player's does (see Skills.GetRandomSkillFactor, whose average this takes), wears it by its
	/// durability drain each hit, and loot is scaled by the world's resource rate as the caller works it out (see
	/// Game.ScaleDrops)
	/// </remarks>
	internal static class QuestSim
	{
		/// <summary>
		/// How long a swing of a pickaxe or axe takes, in seconds
		/// </summary>
		public const float SwingSeconds = 1.6f;

		/// <summary>
		/// The most rounds of swings a gathering is worked out to, so a tool doing almost nothing ends
		/// </summary>
		private const int MaxRounds = 100000;

		/// <summary>
		/// How dangerous each quest is - the share of a viking's health it would lose in half an hour of it, at the
		/// biome its gear comes from and with the group it takes
		/// </summary>
		private static readonly Dictionary<QuestKind, float> Dangers = new Dictionary<QuestKind, float>
		{
			{ QuestKind.Hunt, 0.2f },
			{ QuestKind.Forage, 0.1f },
			{ QuestKind.ChopTrees, 0.1f },
			{ QuestKind.MineStone, 0.1f },
			{ QuestKind.MineCopper, 0.2f },
			{ QuestKind.MineTin, 0.15f },
			{ QuestKind.MineSilver, 0.5f },
			{ QuestKind.RaidCrypts, 0.6f },
			{ QuestKind.RaidBurialChambers, 0.5f },
			{ QuestKind.HuntTrolls, 0.8f },
			{ QuestKind.HuntGoblins, 0.8f },
			{ QuestKind.SellTreasure, 0.05f },
			{ QuestKind.TradeFood, 0.05f },
			{ QuestKind.BuyBarley, 0.05f },
			{ QuestKind.BuySpice, 0.05f },
			{ QuestKind.BuyMistlandsSpice, 0.05f },
			{ QuestKind.BuyAshlandsSpice, 0.05f },
			{ QuestKind.BuyDeepNorthSpice, 0.05f },
			{ QuestKind.BuyBait, 0.05f },
			{ QuestKind.BuySupplies, 0.05f },
			{ QuestKind.SellExcess, 0.05f },
			{ QuestKind.BuyCirclet, 0.05f },
			{ QuestKind.BuyBelt, 0.05f },
			{ QuestKind.BuyWiderPockets, 0.05f },
			{ QuestKind.BuyDeeperPockets, 0.05f },
			{ QuestKind.KillEikthyr, 0.8f },
			{ QuestKind.FindBees, 0.15f },
			{ QuestKind.HuntGhosts, 0.5f },
			{ QuestKind.RaidFrostCaves, 0.6f },
			{ QuestKind.HuntGreylings, 0.1f },
			{ QuestKind.HuntGreydwarfs, 0.3f },
			{ QuestKind.RaidGreydwarfNests, 0.3f },
			{ QuestKind.HuntFenrings, 0.6f },
			{ QuestKind.HuntGolems, 0.8f },
			{ QuestKind.HuntSeekers, 0.8f },
			{ QuestKind.RaidPutridHoles, 0.9f },
			{ QuestKind.HuntLavaBlobs, 0.5f },
			{ QuestKind.HuntJotnar, 0.9f },
			{ QuestKind.HuntMoles, 0.7f },
			{ QuestKind.RaidInfestedMines, 0.8f },
			{ QuestKind.RaidCharredFortresses, 0.9f },
			{ QuestKind.RaidMorkhalla, 0.9f },
			{ QuestKind.BuyBarrelHoops, 0.05f },
			{ QuestKind.BuyFireworks, 0.05f },
			{ QuestKind.HuntBears, 0.6f },
			{ QuestKind.HuntViles, 0.7f },
			{ QuestKind.HuntAbominations, 0.8f },
			{ QuestKind.HuntWrithans, 0.5f },
			{ QuestKind.HuntGjall, 0.9f },
			{ QuestKind.HuntElaking, 0.8f },
			{ QuestKind.HuntBarka, 0.9f },
			{ QuestKind.MineSoftTissue, 0.5f },
			{ QuestKind.BuyYmirFlesh, 0.05f },
			{ QuestKind.HuntSerpents, 0.9f },
			{ QuestKind.RaidDeepNorthRuins, 0.8f },
			{ QuestKind.BlastGold, 0.6f },
			{ QuestKind.KillElder, 0.8f },
			{ QuestKind.KillBonemass, 0.9f },
			{ QuestKind.KillModer, 0.9f },
			{ QuestKind.KillYagluth, 0.9f },
			{ QuestKind.KillQueen, 1f },
			{ QuestKind.KillFader, 1f },
			{ QuestKind.GatherTar, 0.7f },
			{ QuestKind.CollectSap, 0.1f },
			{ QuestKind.FetchHook, 0.4f }
		};

		/// <summary>
		/// The share of a viking's health it comes home at, at least, when it comes home
		/// </summary>
		public const float HealthFloor = 0.1f;

		/// <summary>
		/// How likely a viking is to die on a quest that harms it as much as all its health - the chance going by the
		/// square of the share of its health the quest harms it by, so it's rare on all but the most dangerous quests (see
		/// DeathChance)
		/// </summary>
		public const float DeathChanceFull = 0.075f;

		/// <summary>
		/// The least chance a viking dies on a quest at all - one less likely than this never dies there
		/// </summary>
		public const float DeathChanceLeast = 0.01f;

		/// <summary>
		/// How many foods a viking keeps up at once, and how often its food heals it, in seconds - the same as at home
		/// (see VikingFood)
		/// </summary>
		public const int FoodsAtOnce = 3;
		public const float TickSeconds = 10f;

		/// <summary>
		/// How often a viking's max health is looked at to work out its average on a quest, in seconds, and the most
		/// times it's looked at, for a long quest
		/// </summary>
		private const float HealthSampleSeconds = 10f;
		private const int HealthSamplesMost = 2000;

		/// <summary>
		/// The most a viking's skill raises what it finds, as a share of it
		/// </summary>
		public const float SkillBonusMax = 0.5f;

		/// <summary>
		/// Gets how dangerous a quest is (see Dangers)
		/// </summary>
		/// <param name="kind">The quest</param>
		/// <returns>The share of health lost in half an hour of it</returns>
		public static float Danger(QuestKind kind)
		{
			return(Dangers.TryGetValue(kind, out float danger) ? danger : 0.2f);
		}

		/// <summary>
		/// Gets the average skill factor a hit is done with at a skill level, the way the game rolls one
		/// </summary>
		/// <param name="level">The skill level, from 0 to 100</param>
		/// <returns>The factor, from 0.4 to 1</returns>
		public static float SkillFactor(float level)
		{
			float share = System.Math.Max(0f, System.Math.Min(1f, level / 100f));
			return(0.4f + 0.6f * share);
		}

		/// <summary>
		/// Gets how much more a viking finds for its skill (see SkillBonusMax)
		/// </summary>
		/// <param name="level">The skill level, from 0 to 100</param>
		/// <returns>The share more</returns>
		public static float SkillBonus(float level)
		{
			return(SkillBonusMax * System.Math.Max(0f, System.Math.Min(1f, level / 100f)));
		}

		/// <summary>
		/// Works out what tools working together get done - every tool swinging each round until enough is broken off for
		/// the units wanted, or every tool has worn out - and how worn each comes back
		/// </summary>
		/// <param name="unitsWanted">How many of the item are wanted</param>
		/// <param name="healthPerUnit">How much damage breaks off one, on average</param>
		/// <param name="tools">The tools</param>
		/// <param name="swingSeconds">How long a swing takes</param>
		/// <param name="durabilityRate">How fast tools wear, as the world sets it (see Game.m_durabilityRate)</param>
		/// <returns>What they got done</returns>
		public static GatherResult Gather(int unitsWanted, float healthPerUnit, List<QuestTool> tools, float swingSeconds, float durabilityRate)
		{
			GatherResult result = new GatherResult();
			int[] left = new int[tools.Count];
			for (int i = 0; i < tools.Count; i++)
			{
				QuestTool tool = tools[i];
				float wear = tool.Drain * durabilityRate;
				left[i] = ((wear > 0f) ? (int)System.Math.Floor(tool.Durability / wear) : int.MaxValue);
				result.Hits.Add(0);
			}
			float need = System.Math.Max(0, unitsWanted) * System.Math.Max(0.01f, healthPerUnit);
			float done = 0f;
			int rounds = 0;
			while (done < need && rounds < MaxRounds)
			{
				bool any = false;
				for (int i = 0; i < tools.Count; i++)
				{
					if (left[i] <= 0 || tools[i].Damage <= 0f)
					{
						continue;
					}
					done += tools[i].Damage;
					left[i]--;
					result.Hits[i]++;
					any = true;
				}
				if (!any)
				{
					break;
				}
				rounds++;
			}
			result.Seconds = rounds * swingSeconds;
			result.Units = System.Math.Min(System.Math.Max(0, unitsWanted), (int)System.Math.Floor(done / System.Math.Max(0.01f, healthPerUnit)));
			for (int i = 0; i < tools.Count; i++)
			{
				result.DurabilityLeft.Add(System.Math.Max(0f, tools[i].Durability - result.Hits[i] * tools[i].Drain * durabilityRate));
			}
			return(result);
		}

		/// <summary>
		/// Works out what tools working together get done in the time they have (see Gather) - when all that's wanted would
		/// take longer, only as much as there's time for, and at least one
		/// </summary>
		/// <param name="unitsWanted">How many of the item are wanted</param>
		/// <param name="healthPerUnit">How much damage breaks off one, on average</param>
		/// <param name="tools">The tools</param>
		/// <param name="swingSeconds">How long a swing takes</param>
		/// <param name="durabilityRate">How fast tools wear, as the world sets it (see Game.m_durabilityRate)</param>
		/// <param name="most">The most time they have, in seconds</param>
		/// <returns>What they got done</returns>
		public static GatherResult GatherWithin(int unitsWanted, float healthPerUnit, List<QuestTool> tools, float swingSeconds, float durabilityRate, float most)
		{
			GatherResult result = Gather(unitsWanted, healthPerUnit, tools, swingSeconds, durabilityRate);
			if (result.Seconds <= most || result.Units <= 1)
			{
				return(result);
			}
			int units = System.Math.Max(1, (int)System.Math.Floor(result.Units * most / result.Seconds));
			return(Gather(units, healthPerUnit, tools, swingSeconds, durabilityRate));
		}

		/// <summary>
		/// Works out how many of an item vikings can carry home between them - by the weight each can still carry and its
		/// empty slots
		/// </summary>
		/// <param name="spaces">Each viking's room</param>
		/// <param name="weight">The item's weight</param>
		/// <param name="maxStack">How many of it make a stack</param>
		/// <returns>How many</returns>
		public static int CarryUnits(List<CarrySpace> spaces, float weight, int maxStack)
		{
			int total = 0;
			foreach (CarrySpace space in spaces)
			{
				total += Fits(space, weight, maxStack);
			}
			return(total);
		}

		/// <summary>
		/// Works out how many of an item fit in a viking's room
		/// </summary>
		/// <param name="space">The room</param>
		/// <param name="weight">The item's weight</param>
		/// <param name="maxStack">How many of it make a stack</param>
		/// <returns>How many</returns>
		private static int Fits(CarrySpace space, float weight, int maxStack)
		{
			int bySlots = System.Math.Max(0, space.FreeSlots) * System.Math.Max(1, maxStack);
			int byWeight = ((weight > 0f) ? (int)System.Math.Floor(System.Math.Max(0f, space.WeightRoom) / weight) : int.MaxValue);
			return(System.Math.Min(bySlots, byWeight));
		}

		/// <summary>
		/// Rolls a loot table once, and the table rolled along with it (see LootTable.Also), adding what they drop to a
		/// tally
		/// </summary>
		/// <param name="table">The table</param>
		/// <param name="rng">The random numbers to roll with</param>
		/// <param name="tally">What has dropped, by item, added to</param>
		public static void Roll(LootTable table, System.Random rng, Dictionary<string, int> tally)
		{
			if (table.Also != null)
			{
				Roll(table.Also, rng, tally);
			}
			if (table.Drops.Count == 0 || rng.NextDouble() >= table.Chance)
			{
				return;
			}
			if (!table.Picks)
			{
				foreach (LootDrop drop in table.Drops)
				{
					if (rng.NextDouble() < drop.Chance)
					{
						Add(tally, drop.Item, rng.Next(drop.Min, System.Math.Max(drop.Min, drop.Max) + 1));
					}
				}
				return;
			}
			List<LootDrop> pool = new List<LootDrop>(table.Drops);
			int picks = rng.Next(table.PicksMin, System.Math.Max(table.PicksMin, table.PicksMax) + 1);
			for (int i = 0; i < picks && pool.Count > 0; i++)
			{
				float total = 0f;
				foreach (LootDrop drop in pool)
				{
					total += System.Math.Max(0f, drop.Weight);
				}
				double roll = rng.NextDouble() * total;
				LootDrop picked = pool[pool.Count - 1];
				foreach (LootDrop drop in pool)
				{
					roll -= System.Math.Max(0f, drop.Weight);
					if (roll < 0.0)
					{
						picked = drop;
						break;
					}
				}
				Add(tally, picked.Item, rng.Next(picked.Min, System.Math.Max(picked.Min, picked.Max) + 1));
				if (table.OneOfEach)
				{
					pool.Remove(picked);
				}
			}
		}

		/// <summary>
		/// Adds to a tally
		/// </summary>
		/// <param name="tally">The tally</param>
		/// <param name="item">The item</param>
		/// <param name="count">How many more</param>
		public static void Add(Dictionary<string, int> tally, string item, int count)
		{
			if (string.IsNullOrEmpty(item) || count <= 0)
			{
				return;
			}
			tally[item] = (tally.TryGetValue(item, out int known) ? known : 0) + count;
		}

		/// <summary>
		/// Raises what was found by a skill bonus, rounding to the nearest
		/// </summary>
		/// <param name="tally">What was found, changed</param>
		/// <param name="bonus">The share more (see SkillBonus)</param>
		public static void ApplyBonus(Dictionary<string, int> tally, float bonus)
		{
			foreach (string item in new List<string>(tally.Keys))
			{
				tally[item] = (int)System.Math.Round(tally[item] * (1f + System.Math.Max(0f, bonus)));
			}
		}

		/// <summary>
		/// Shares what was found out among vikings by the room each has - the items in the order given, so what the quest
		/// was for goes first, and each item spread across the vikings in turn - leaving behind what none has room for
		/// </summary>
		/// <param name="found">What was found, each item and how many, in the order it's wanted</param>
		/// <param name="spaces">Each viking's room, used up as they're given things</param>
		/// <param name="weightOf">Gets an item's weight</param>
		/// <param name="stackOf">Gets how many of an item make a stack</param>
		/// <returns>What each viking carries home, in the order of spaces</returns>
		public static List<Dictionary<string, int>> Share(List<KeyValuePair<string, int>> found, List<CarrySpace> spaces, System.Func<string, float> weightOf, System.Func<string, int> stackOf)
		{
			List<Dictionary<string, int>> shares = new List<Dictionary<string, int>>();
			foreach (CarrySpace space in spaces)
			{
				shares.Add(new Dictionary<string, int>());
			}
			foreach (KeyValuePair<string, int> entry in found)
			{
				float weight = weightOf(entry.Key);
				int maxStack = System.Math.Max(1, stackOf(entry.Key));
				int left = entry.Value;
				bool placed = true;
				// A unit at a time to each viking in turn, so the load is spread out
				while (left > 0 && placed)
				{
					placed = false;
					for (int i = 0; i < spaces.Count && left > 0; i++)
					{
						if (!TakeOne(spaces[i], shares[i], entry.Key, weight, maxStack))
						{
							continue;
						}
						left--;
						placed = true;
					}
				}
			}
			return(shares);
		}

		/// <summary>
		/// Gives a viking one of an item when it has room - on a stack of it it already has, or in an empty slot
		/// </summary>
		/// <param name="space">The viking's room, used up</param>
		/// <param name="share">What it carries, added to</param>
		/// <param name="item">The item</param>
		/// <param name="weight">Its weight</param>
		/// <param name="maxStack">How many make a stack</param>
		/// <returns>True when it had room</returns>
		private static bool TakeOne(CarrySpace space, Dictionary<string, int> share, string item, float weight, int maxStack)
		{
			if (space.WeightRoom < weight)
			{
				return(false);
			}
			int held = (share.TryGetValue(item, out int known) ? known : 0);
			bool newSlot = (held % maxStack == 0);
			if (newSlot && space.FreeSlots <= 0)
			{
				return(false);
			}
			if (newSlot)
			{
				space.FreeSlots--;
			}
			space.WeightRoom -= weight;
			share[item] = held + 1;
			return(true);
		}

		/// <summary>
		/// Works out the harm a viking takes on a quest - the quest's danger for as long as it's at it, twice as much for
		/// each biome the quest is harder than the one its gear comes from and half for each easier, however many, and
		/// less with more of them than the quest takes, more with fewer - rounded down to a whole share in hundredths, so
		/// a quest far easier than its gear does it no harm, of the viking's max health on the quest, what its food gives
		/// it there (see Eat)
		/// </summary>
		/// <param name="kind">The quest</param>
		/// <param name="questBiome">The quest's biome, by VikingGear's order</param>
		/// <param name="gearBiome">The biome the viking's gear comes from</param>
		/// <param name="group">How many went</param>
		/// <param name="wanted">How many the quest takes</param>
		/// <param name="activeSeconds">How long they were at it, in seconds</param>
		/// <param name="maxHealth">The viking's max health on the quest (see QuestMeals.MaxHealth)</param>
		/// <returns>The harm, in health</returns>
		public static float Harm(QuestKind kind, int questBiome, int gearBiome, int group, int wanted, float activeSeconds, float maxHealth)
		{
			return(maxHealth * HarmShare(Danger(kind), questBiome - gearBiome, group, wanted, activeSeconds));
		}

		/// <summary>
		/// Checks whether a viking would be expected to lose all its health on a quest, going with as many as the quest
		/// takes for as long as its work usually takes, which keeps it from going
		/// </summary>
		/// <param name="kind">The quest</param>
		/// <param name="gap">How many biomes the quest is harder than the one the viking's gear comes from, less than 0
		/// for easier</param>
		/// <returns>True when it would</returns>
		public static bool ExpectedToDie(QuestKind kind, int gap)
		{
			return(HarmShare(Danger(kind), gap, 1, 1, QuestRules.ActiveSeconds(kind)) >= 1f);
		}

		/// <summary>
		/// Works out how likely a viking is to die on a quest - DeathChanceFull for the square of the share of its health
		/// the quest harms it by, up to all of it, or none at all when that's less than DeathChanceLeast
		/// </summary>
		/// <param name="harmShare">The share of its health the quest harms it by (see HarmShare)</param>
		/// <returns>The chance, 0 or from DeathChanceLeast to DeathChanceFull</returns>
		public static float DeathChance(float harmShare)
		{
			float share = System.Math.Max(0f, System.Math.Min(1f, harmShare));
			float chance = DeathChanceFull * share * share;
			return((chance >= DeathChanceLeast) ? chance : 0f);
		}

		/// <summary>
		/// Works out the share of its health a viking loses on a quest (see Harm)
		/// </summary>
		/// <param name="danger">The quest's danger (see Danger)</param>
		/// <param name="gap">How many biomes the quest is harder than the one the viking's gear comes from, less than 0
		/// for easier</param>
		/// <param name="group">How many went</param>
		/// <param name="wanted">How many the quest takes</param>
		/// <param name="activeSeconds">How long they were at it, in seconds</param>
		/// <returns>The share, rounded down to hundredths</returns>
		internal static float HarmShare(float danger, int gap, int group, int wanted, float activeSeconds)
		{
			double biome = System.Math.Pow(2.0, gap);
			double company = System.Math.Sqrt(System.Math.Max(1, wanted) / (double)System.Math.Max(1, group));
			double share = danger * biome * company * System.Math.Max(0f, activeSeconds) / 1800.0;
			// A sliver more for the rounding, so a share that's exactly whole isn't rounded down for a float's error
			return((float)(System.Math.Floor(share * 100.0 + 1e-6) / 100.0));
		}

		/// <summary>
		/// Puts foods in the order a viking wants them on a quest - for a fight, the strongest first (see
		/// VikingFood.StrongestOrder), and otherwise the way it keeps its foods up at home (see VikingFood.TopUpOrder), so
		/// it travels on the weakest food and leaves the strongest for the wounded, or for a city's viking on the PC
		/// vikings' diet, on the Dvergr foods first and then the strongest while the city is low on food (see
		/// CityFood.KeepUpOrder) - with foods alike in order of their names.
		/// A mage goes by the strongest first on any quest, since it has only one health food (see MageDiet), and anyone
		/// else has eitr food last
		/// </summary>
		/// <param name="foods">The foods, sorted</param>
		/// <param name="fight">Whether the quest fights (see QuestLoot.Fights)</param>
		/// <param name="dvergrFirst">Whether the viking eats the Dvergr foods first out of a fight (see
		/// CityFood.OnPCDiet)</param>
		/// <param name="mage">Whether the viking is a mage</param>
		/// <param name="strongest">Whether the viking eats the strongest first out of a fight too (see
		/// CityFood.StrongestFirst)</param>
		public static void Rank(List<QuestFood> foods, bool fight, bool dvergrFirst, bool mage = false, bool strongest = false)
		{
			foods.Sort((QuestFood a, QuestFood b) =>
			{
				if (!mage && (a.Kind == FoodKind.Eitr) != (b.Kind == FoodKind.Eitr))
				{
					return((a.Kind == FoodKind.Eitr) ? 1 : -1);
				}
				int order = CityFood.KeepUpOrder(a.Item, a.Health, a.Regen, b.Item, b.Health, b.Regen, fight || mage || strongest, dvergrFirst && !fight);
				return((order != 0) ? order : string.CompareOrdinal(a.Item, b.Item));
			});
		}

		/// <summary>
		/// Puts foods in the order a PC or NPC Dvergr wants them on a quest or trip, where it eats only to heal - those
		/// that heal the most every tick first, and of those alike the ones that last longest, then in order of their names
		/// </summary>
		/// <param name="foods">The foods, sorted</param>
		public static void RankHealing(List<QuestFood> foods)
		{
			foods.Sort((QuestFood a, QuestFood b) =>
			{
				int order = b.Regen.CompareTo(a.Regen);
				order = ((order != 0) ? order : b.Burn.CompareTo(a.Burn));
				return((order != 0) ? order : string.CompareOrdinal(a.Item, b.Item));
			});
		}

		/// <summary>
		/// Works out which foods a PC or NPC Dvergr takes along on a quest, however long it's gone - one each of the
		/// different foods it may take, in the order given, until it has as many as it can eat at once (see FoodsAtOnce),
		/// counting what it already carries for the quest
		/// </summary>
		/// <param name="ranked">The foods it may take and those it already carries for the quest, one of each item, those
		/// that heal most first (see RankHealing)</param>
		/// <param name="carried">How many of each food it already carries for the quest, by item</param>
		/// <returns>How many more of each food it takes, by item</returns>
		public static Dictionary<string, int> PackHealing(List<QuestFood> ranked, Dictionary<string, int> carried)
		{
			Dictionary<string, int> picks = new Dictionary<string, int>();
			int held = 0;
			foreach (int count in carried.Values)
			{
				held += System.Math.Max(0, count);
			}
			foreach (QuestFood food in ranked)
			{
				if (held >= FoodsAtOnce)
				{
					break;
				}
				if (food.Count > 0 && food.Regen > 0f && food.Burn > 0f && !picks.ContainsKey(food.Item) && !(carried.TryGetValue(food.Item, out int has) && has > 0))
				{
					picks[food.Item] = 1;
					held++;
				}
			}
			return(picks);
		}

		/// <summary>
		/// Works out which foods a viking takes along on a quest - what it would eat of the foods it may take, in the order
		/// it wants them, for as long as the quest is gone (see Eat), going on with the foods it has eaten as it sets out,
		/// up to most foods in all - less what it already carries for it
		/// </summary>
		/// <param name="eating">The foods it has eaten as it sets out, with the time each has left</param>
		/// <param name="ranked">The foods it may take and those it already carries for the quest, one of each item, in the
		/// order it wants them, each with how many it may take or carries</param>
		/// <param name="seconds">How long the quest is gone, in seconds</param>
		/// <param name="most">The most foods it takes along</param>
		/// <param name="carried">How many of each food it already carries for the quest, by item</param>
		/// <param name="mage">Whether the viking is a mage, who keeps to its diet (see MageDiet)</param>
		/// <returns>How many more of each food it takes, by item</returns>
		public static Dictionary<string, int> Pack(List<QuestMeal> eating, List<QuestFood> ranked, float seconds, int most, Dictionary<string, int> carried, bool mage = false)
		{
			Dictionary<string, int> picks = new Dictionary<string, int>();
			foreach (KeyValuePair<string, int> eaten in Eat(eating, ranked, seconds, most, mage).Eaten)
			{
				int more = eaten.Value - (carried.TryGetValue(eaten.Key, out int held) ? held : 0);
				if (more > 0)
				{
					picks[eaten.Key] = more;
				}
			}
			return(picks);
		}

		/// <summary>
		/// Works out what a viking eats on a quest or trip - going on with the foods it set out with, and eating what it
		/// carries, in the order given, once it has it, whenever one of its FoodsAtOnce places is free, never two of one
		/// food at once, the way a player's foods work - and its max health from them as they wear off (see
		/// VikingFood.MaxHealth), on average while it's gone and as it gets there
		/// </summary>
		/// <param name="eating">The foods it has eaten as it sets out, with the time each has left</param>
		/// <param name="carried">The foods it carries, in the order it eats them, left as they are</param>
		/// <param name="seconds">How long it's gone, in seconds</param>
		/// <param name="most">The most foods it eats of what it carries</param>
		/// <param name="mage">Whether the viking is a mage, who eats what its diet is short of first (see MageDiet)</param>
		/// <returns>What it eats</returns>
		public static QuestMeals Eat(List<QuestMeal> eating, List<QuestFood> carried, float seconds, int most = int.MaxValue, bool mage = false)
		{
			QuestMeals result = new QuestMeals();
			float length = System.Math.Max(0f, seconds);
			List<QuestBite> bites = result.Bites;
			GoOnEating(bites, eating);
			List<QuestBite> up = new List<QuestBite>(bites);
			int[] counts = CountsOf(carried);
			int eatenCount = 0;
			float now = 0f;
			while (true)
			{
				up.RemoveAll((QuestBite bite) => bite.End <= now);
				while (up.Count < FoodsAtOnce && eatenCount < most)
				{
					int pick = NextFood(carried, counts, up, now, mage);
					if (pick < 0)
					{
						break;
					}
					counts[pick]--;
					eatenCount++;
					up.Add(Bite(result, carried[pick], now));
				}
				// The next moment anything changes - one of its foods wearing off, or with a place free, a food it finds
				float next = float.MaxValue;
				foreach (QuestBite bite in up)
				{
					next = System.Math.Min(next, bite.End);
				}
				if (up.Count < FoodsAtOnce && eatenCount < most)
				{
					for (int i = 0; i < carried.Count; i++)
					{
						if (counts[i] > 0 && carried[i].Burn > 0f && carried[i].From > now)
						{
							next = System.Math.Min(next, carried[i].From);
						}
					}
				}
				if (next >= length)
				{
					break;
				}
				now = next;
			}
			result.EndMaxHealth = MaxHealthAt(bites, length);
			if (length <= 0f)
			{
				result.MaxHealth = result.EndMaxHealth;
			}
			else
			{
				int samples = (int)System.Math.Min(HealthSamplesMost, System.Math.Max(1.0, System.Math.Ceiling(length / HealthSampleSeconds)));
				float total = 0f;
				for (int i = 0; i < samples; i++)
				{
					total += MaxHealthAt(bites, (i + 0.5f) * length / samples);
				}
				result.MaxHealth = total / samples;
			}
			NoteLasting(result, length);
			return(result);
		}

		/// <summary>
		/// Sets a PC or NPC Dvergr out on a quest or trip going on with the foods it has eaten, its max health set
		/// whatever it eats - it eats what it carries only once it's hurt, as its health is worked out (see Health and
		/// EatIfHurt), so nothing of it is eaten yet
		/// </summary>
		/// <param name="eating">The foods it has eaten as it sets out, with the time each has left</param>
		/// <param name="carried">The foods it carries, in the order it eats them (see RankHealing), left as they are</param>
		/// <param name="maxHealth">Its max health (see PCDvergr.MaxHealth)</param>
		/// <returns>What it has eaten and carries, for one Health to fill in</returns>
		public static QuestMeals EatToHeal(List<QuestMeal> eating, List<QuestFood> carried, float maxHealth)
		{
			QuestMeals result = new QuestMeals { MaxHealth = maxHealth, EndMaxHealth = maxHealth, SetMaxHealth = maxHealth };
			GoOnEating(result.Bites, eating);
			result.Carried = carried.FindAll((QuestFood food) => food.Regen > 0f);
			result.CarriedLeft = CountsOf(result.Carried);
			return(result);
		}

		/// <summary>
		/// Has a viking who eats only to heal eat what it carries while it's hurt - below VillageLife.WoundedShare of its
		/// max health, as at home - filling its free places, never with two of one food at once
		/// </summary>
		/// <param name="meals">What it has eaten and carries (see EatToHeal), added to - left alone for a viking whose food
		/// sets its max health</param>
		/// <param name="health">Its health</param>
		/// <param name="now">The time, in seconds from when it set out</param>
		private static void EatIfHurt(QuestMeals meals, float health, float now)
		{
			if (meals.SetMaxHealth <= 0f || health >= meals.SetMaxHealth * VillageLife.WoundedShare)
			{
				return;
			}
			List<QuestBite> up = meals.Bites.FindAll((QuestBite bite) => bite.End > now);
			while (up.Count < FoodsAtOnce)
			{
				int pick = NextFood(meals.Carried, meals.CarriedLeft, up, now, false);
				if (pick < 0)
				{
					return;
				}
				meals.CarriedLeft[pick]--;
				up.Add(Bite(meals, meals.Carried[pick], now));
			}
		}

		/// <summary>
		/// Notes the foods a viking has eaten as it sets out as the first it eats on its way - up to FoodsAtOnce, one of
		/// each item
		/// </summary>
		/// <param name="bites">The foods it eats, added to</param>
		/// <param name="eating">The foods it has eaten as it sets out, with the time each has left</param>
		private static void GoOnEating(List<QuestBite> bites, List<QuestMeal> eating)
		{
			foreach (QuestMeal meal in eating)
			{
				if (meal.Left > 0f && meal.Burn > 0f && bites.Count < FoodsAtOnce && !bites.Exists((QuestBite bite) => bite.Item == meal.Item))
				{
					bites.Add(new QuestBite { Item = meal.Item, Health = meal.Health, Regen = meal.Regen, Burn = meal.Burn, Kind = meal.Kind, Start = meal.Left - meal.Burn, End = meal.Left });
				}
			}
		}

		/// <summary>
		/// Lists how many of each food a viking carries
		/// </summary>
		/// <param name="carried">The foods</param>
		/// <returns>How many of each, by the same index</returns>
		private static int[] CountsOf(List<QuestFood> carried)
		{
			int[] counts = new int[carried.Count];
			for (int i = 0; i < carried.Count; i++)
			{
				counts[i] = System.Math.Max(0, carried[i].Count);
			}
			return(counts);
		}

		/// <summary>
		/// Notes a viking eating one of a food it carries
		/// </summary>
		/// <param name="meals">What it eats, added to</param>
		/// <param name="food">The food</param>
		/// <param name="now">The time, in seconds from when it set out</param>
		/// <returns>The food as it eats it</returns>
		private static QuestBite Bite(QuestMeals meals, QuestFood food, float now)
		{
			QuestBite bite = new QuestBite { Item = food.Item, Health = food.Health, Regen = food.Regen, Burn = food.Burn, Kind = food.Kind, Start = now, End = now + food.Burn };
			meals.Bites.Add(bite);
			Add(meals.Eaten, food.Item, 1);
			return(bite);
		}

		/// <summary>
		/// Notes the foods a viking has eaten that still last as it gets there, with the time each has left
		/// </summary>
		/// <param name="meals">What it eats, its lasting foods set</param>
		/// <param name="length">How long it's gone, in seconds</param>
		private static void NoteLasting(QuestMeals meals, float length)
		{
			meals.Lasting.Clear();
			foreach (QuestBite bite in meals.Bites)
			{
				if (bite.End > length)
				{
					meals.Lasting.Add(new QuestMeal { Item = bite.Item, Health = bite.Health, Regen = bite.Regen, Burn = bite.Burn, Kind = bite.Kind, Left = bite.End - length });
				}
			}
		}

		/// <summary>
		/// Finds the next food a viking eats of what it carries - the first, in the order given, it has by now, has any
		/// of left and isn't eating already, or for a mage the first of those its diet is shortest of (see MageDiet.Rank)
		/// </summary>
		/// <param name="carried">The foods it carries, in the order it eats them</param>
		/// <param name="counts">How many of each it has left, by the same index</param>
		/// <param name="up">The foods it's eating</param>
		/// <param name="now">The time, in seconds from when it set out</param>
		/// <param name="mage">Whether it's a mage</param>
		/// <returns>The food's index, or -1 when there's none</returns>
		private static int NextFood(List<QuestFood> carried, int[] counts, List<QuestBite> up, float now, bool mage)
		{
			int eitr = (mage ? up.FindAll((QuestBite bite) => bite.Kind == FoodKind.Eitr).Count : 0);
			int health = (mage ? up.FindAll((QuestBite bite) => bite.Kind == FoodKind.Health).Count : 0);
			int next = -1;
			int nextRank = int.MaxValue;
			for (int i = 0; i < carried.Count; i++)
			{
				string item = carried[i].Item;
				if (counts[i] <= 0 || carried[i].Burn <= 0f || carried[i].From > now || up.Exists((QuestBite bite) => bite.Item == item))
				{
					continue;
				}
				if (!mage)
				{
					return(i);
				}
				int rank = MageDiet.Rank(carried[i].Kind, eitr, health, false);
				if (rank < nextRank)
				{
					next = i;
					nextRank = rank;
				}
			}
			return(next);
		}

		/// <summary>
		/// Works out a viking's max health at a moment on a quest or trip from the foods it has eaten up then, each fading
		/// as it wears off (see VikingFood.HealthShare)
		/// </summary>
		/// <param name="bites">The foods it eats</param>
		/// <param name="at">The moment, in seconds from when it set out</param>
		/// <returns>The max health</returns>
		internal static float MaxHealthAt(List<QuestBite> bites, float at)
		{
			float food = 0f;
			foreach (QuestBite bite in bites)
			{
				if (bite.Start <= at && at < bite.End)
				{
					food += bite.Health * VikingFood.HealthShare(bite.End - at, bite.Burn);
				}
			}
			return(VikingFood.MaxHealth(food));
		}

		/// <summary>
		/// Works out a viking's max health at a moment on a quest or trip - the one it's set at, for a PC or NPC Dvergr, or
		/// else what its food gives it then
		/// </summary>
		/// <param name="meals">What it eats</param>
		/// <param name="at">The moment, in seconds from when it set out</param>
		/// <returns>The max health</returns>
		private static float MaxHealthAt(QuestMeals meals, float at)
		{
			return((meals.SetMaxHealth > 0f) ? meals.SetMaxHealth : MaxHealthAt(meals.Bites, at));
		}

		/// <summary>
		/// Works out how much a viking's foods heal it at a moment on a quest or trip - the regen of every food it has
		/// eaten up then, the way its food heals it at home (see VikingFood.Update)
		/// </summary>
		/// <param name="bites">The foods it eats</param>
		/// <param name="at">The moment, in seconds from when it set out</param>
		/// <returns>How much they heal it each TickSeconds</returns>
		private static float RegenAt(List<QuestBite> bites, float at)
		{
			float regen = 0f;
			foreach (QuestBite bite in bites)
			{
				if (bite.Start <= at && at < bite.End)
				{
					regen += bite.Regen;
				}
			}
			return(regen);
		}

		/// <summary>
		/// Checks whether a time falls in one of some stretches
		/// </summary>
		/// <param name="windows">The stretches, each its start and end, or null for none</param>
		/// <param name="at">The time</param>
		/// <returns>True when it does</returns>
		internal static bool Within(List<KeyValuePair<float, float>> windows, float at)
		{
			if (windows == null)
			{
				return(false);
			}
			foreach (KeyValuePair<float, float> window in windows)
			{
				if (at > window.Key && at <= window.Value)
				{
					return(true);
				}
			}
			return(false);
		}

		/// <summary>
		/// Works out a viking's health through a quest or trip, a TickSeconds at a time - from its health as it set out,
		/// its foods healing it each TickSeconds while it's below its max health, which follows its food and its health
		/// with it (see VikingFood.Update), its harm spread evenly over the time it's at its work, drinking a healing
		/// mead whenever that leaves it badly hurt (see MeadRules.Hurt), no sooner than the mead's cooldown after the
		/// last, and never below HealthFloor of it. A PC or NPC Dvergr's max health stays as it's set, and it eats along
		/// the way whenever it's hurt (see EatIfHurt), each food healing it from the next tick on
		/// </summary>
		/// <param name="meals">What it eats (see Eat), or for a PC or NPC Dvergr what it carries, filled in with what it
		/// eats (see EatToHeal)</param>
		/// <param name="start">Its health as it set out</param>
		/// <param name="harm">The harm it takes, in health</param>
		/// <param name="harmFrom">When its work starts, in seconds from when it set out</param>
		/// <param name="harmTo">When its work ends, in seconds from when it set out</param>
		/// <param name="seconds">How long it's gone, in seconds</param>
		/// <param name="potions">How many healing meads it carries</param>
		/// <param name="potionHeal">How much one heals</param>
		/// <param name="potionCooldown">How long after drinking one it waits to drink another, in seconds</param>
		/// <param name="drunk">Set to how many it drinks</param>
		/// <param name="healed">Set to the health they heal it by, up to its max health</param>
		/// <returns>Its health as it gets there</returns>
		public static float Health(QuestMeals meals, float start, float harm, float harmFrom, float harmTo, float seconds, int potions, float potionHeal, float potionCooldown, out int drunk, out float healed)
		{
			return(Health(meals, start, harm, harmFrom, harmTo, seconds, potions, potionHeal, potionCooldown, null, 1f, out drunk, out healed, out float _));
		}

		/// <summary>
		/// Works out a viking's health through a quest or trip as the other Health does, its foods healing it faster
		/// through some stretches of it, as the Elder's power has them (see SE_Stats.ModifyHealthRegen)
		/// </summary>
		/// <param name="meals">What it eats (see Eat), or for a PC or NPC Dvergr what it carries, filled in with what it
		/// eats (see EatToHeal)</param>
		/// <param name="start">Its health as it set out</param>
		/// <param name="harm">The harm it takes, in health</param>
		/// <param name="harmFrom">When its work starts, in seconds from when it set out</param>
		/// <param name="harmTo">When its work ends, in seconds from when it set out</param>
		/// <param name="seconds">How long it's gone, in seconds</param>
		/// <param name="potions">How many healing meads it carries</param>
		/// <param name="potionHeal">How much one heals</param>
		/// <param name="potionCooldown">How long after drinking one it waits to drink another, in seconds</param>
		/// <param name="faster">The stretches its foods heal it faster, each its start and end in seconds from when it
		/// set out, or null for none</param>
		/// <param name="regenBoost">How many times as fast they heal it then</param>
		/// <param name="drunk">Set to how many it drinks</param>
		/// <param name="healed">Set to the health they heal it by, up to its max health</param>
		/// <param name="boosted">Set to the health the faster healing heals it by more than its foods would have while
		/// it's harmed, which counts against the harm the way the meads' healing does</param>
		/// <returns>Its health as it gets there</returns>
		public static float Health(QuestMeals meals, float start, float harm, float harmFrom, float harmTo, float seconds, int potions, float potionHeal, float potionCooldown, List<KeyValuePair<float, float>> faster, float regenBoost, out int drunk, out float healed, out float boosted)
		{
			drunk = 0;
			healed = 0f;
			boosted = 0f;
			float ready = 0f;
			float length = System.Math.Max(0f, seconds);
			float health = System.Math.Min(start, MaxHealthAt(meals, 0f));
			float from = System.Math.Max(0f, System.Math.Min(harmFrom, length));
			float to = System.Math.Max(from, System.Math.Min(harmTo, length));
			float prev = 0f;
			bool harmed = (harm <= 0f);
			if (length > 0f)
			{
				EatIfHurt(meals, health, 0f);
			}
			while (true)
			{
				float at = System.Math.Min(prev + TickSeconds, length);
				float max = MaxHealthAt(meals, at);
				health = System.Math.Min(health, max);
				float dealt = 0f;
				if (!harmed && to > from)
				{
					dealt = harm * (System.Math.Min(at, to) - System.Math.Max(prev, from)) / (to - from);
					dealt = System.Math.Max(0f, dealt);
					harmed = (at >= to);
				}
				else if (!harmed && from <= at)
				{
					dealt = harm;
					harmed = true;
				}
				if (dealt > 0f)
				{
					health -= dealt;
					if (drunk < potions && potionHeal > 0f && at >= ready && MeadRules.Hurt(health, max))
					{
						float gain = System.Math.Min(potionHeal, max - health);
						health += gain;
						healed += gain;
						drunk++;
						ready = at + System.Math.Max(0f, potionCooldown);
					}
					health = System.Math.Max(health, max * HealthFloor);
				}
				// Its food heals it only at a whole tick, the way it does at home
				if (at - prev >= TickSeconds && health < max)
				{
					float regen = RegenAt(meals.Bites, at);
					float extra = (Within(faster, at) ? regen * (System.Math.Max(1f, regenBoost) - 1f) : 0f);
					float before = health;
					health = System.Math.Min(max, health + regen + extra);
					if (extra > 0f && at > from && prev < to)
					{
						boosted += System.Math.Max(0f, System.Math.Min(extra, health - before - regen));
					}
				}
				if (at >= length)
				{
					break;
				}
				EatIfHurt(meals, health, at);
				prev = at;
			}
			if (meals.SetMaxHealth > 0f)
			{
				NoteLasting(meals, length);
			}
			float endMax = meals.EndMaxHealth;
			return(System.Math.Max(endMax * HealthFloor, System.Math.Min(endMax, health)));
		}
	}
}
