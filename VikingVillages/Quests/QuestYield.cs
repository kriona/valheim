using System.Collections.Generic;

namespace VikingVillages
{
	/// <summary>
	/// Works out how many of an item a quest can be expected to bring home, from what the game's creatures drop on
	/// average, and which of several quests brings the most - apart from the game, so it can be tested. A village picks
	/// its quest for resin by it (see VillageQuests.MostResinChoice), and a viking the prey it hunts for resin near home
	/// (see VillageLife.FindPrey). Its quests for coins go by it too (see CoinWorth)
	/// </summary>
	internal static class QuestYield
	{
		/// <summary>
		/// The most drops a table that picks one of each at most can have for its picks to be followed one by one (see
		/// PickedOnce), which takes twice as long for each drop more. A longer one takes each pick as if the drops before
		/// it were still there
		/// </summary>
		private const int MostFollowed = 20;

		/// <summary>
		/// Works out how many of an item a loot table drops on average each time it's rolled (see QuestSim.Roll)
		/// </summary>
		/// <param name="table">The table</param>
		/// <param name="item">The item's prefab name</param>
		/// <returns>How many, or 0 when it never drops it</returns>
		internal static float AverageOf(LootTable table, string item)
		{
			float average = 0f;
			if (table.Drops.Exists((LootDrop drop) => drop.Item == item))
			{
				float[] times = TimesDropped(table);
				for (int i = 0; i < times.Length; i++)
				{
					LootDrop drop = table.Drops[i];
					average += ((drop.Item == item) ? times[i] * (drop.Min + System.Math.Max(drop.Min, drop.Max)) / 2f : 0f);
				}
			}
			return(average * table.Chance + ((table.Also != null) ? AverageOf(table.Also, item) : 0f));
		}

		/// <summary>
		/// Works out how many times each of a loot table's drops drops on average when the table drops anything - by its
		/// chance, or for a table that picks its drops, by their weights and how many it picks
		/// </summary>
		/// <param name="table">The table</param>
		/// <returns>How many times each, in the table's order</returns>
		private static float[] TimesDropped(LootTable table)
		{
			float[] times = new float[table.Drops.Count];
			if (table.Picks && table.OneOfEach && times.Length <= MostFollowed)
			{
				return(PickedOnce(table));
			}
			float weights = 0f;
			foreach (LootDrop drop in table.Drops)
			{
				weights += System.Math.Max(0f, drop.Weight);
			}
			float picks = (table.PicksMin + System.Math.Max(table.PicksMin, table.PicksMax)) / 2f;
			for (int i = 0; i < times.Length; i++)
			{
				LootDrop drop = table.Drops[i];
				times[i] = ((!table.Picks) ? drop.Chance : ((weights > 0f) ? System.Math.Max(0f, drop.Weight) * picks / weights : 0f));
			}
			return(times);
		}

		/// <summary>
		/// Works out how likely a table that picks one of each drop at most is to pick each - following its picks one by
		/// one, with how likely each set of drops is to have been picked by then, a bit for each drop
		/// </summary>
		/// <param name="table">The table</param>
		/// <returns>How likely each is, from 0 to 1, in the table's order</returns>
		private static float[] PickedOnce(LootTable table)
		{
			float[] chances = new float[table.Drops.Count];
			int most = System.Math.Max(table.PicksMin, table.PicksMax);
			Dictionary<int, double> picked = new Dictionary<int, double> { { 0, 1.0 } };
			for (int pick = 1; pick <= System.Math.Min(most, chances.Length); pick++)
			{
				// How likely the table makes this many picks, any number from the least to the most being as likely
				double made = (most - System.Math.Max(pick, table.PicksMin) + 1) / (double)(most - table.PicksMin + 1);
				Dictionary<int, double> next = new Dictionary<int, double>();
				foreach (KeyValuePair<int, double> set in picked)
				{
					double weights = 0.0;
					for (int i = 0; i < chances.Length; i++)
					{
						weights += (((set.Key & (1 << i)) == 0) ? System.Math.Max(0f, table.Drops[i].Weight) : 0f);
					}
					for (int i = 0; i < chances.Length; i++)
					{
						double weight = System.Math.Max(0f, table.Drops[i].Weight);
						if ((set.Key & (1 << i)) != 0 || weight <= 0.0)
						{
							continue;
						}
						double chance = set.Value * weight / weights;
						chances[i] += (float)(chance * made);
						int with = set.Key | (1 << i);
						next[with] = (next.TryGetValue(with, out double before) ? before : 0.0) + chance;
					}
				}
				picked = next;
			}
			return(chances);
		}

		/// <summary>
		/// Works out how many of an item a creature of a level drops on average - twice as many for each star, the way
		/// CharacterDrop.GenerateDropList multiplies a drop that goes by the creature's level, like resin
		/// </summary>
		/// <param name="average">How many it drops on average with no stars (see AverageOf)</param>
		/// <param name="level">Its level, 1 for no stars</param>
		/// <returns>How many</returns>
		internal static float AtLevel(float average, int level)
		{
			return(average * System.Math.Max(1, (int)System.Math.Pow(2, level - 1)));
		}

		/// <summary>
		/// Works out how many of an item a group finds on average in everything a quest kills, opens and picks
		/// </summary>
		/// <param name="sources">What the quest kills, opens and picks (see QuestLoot.Sources)</param>
		/// <param name="vikings">How many go</param>
		/// <param name="tableOf">Gets what each drops, by its prefab name</param>
		/// <param name="item">The item's prefab name</param>
		/// <returns>How many</returns>
		internal static float FoundBy(List<QuestLoot.LootSource> sources, int vikings, System.Func<string, LootTable> tableOf, string item)
		{
			float found = 0f;
			if (vikings <= 0)
			{
				return(found);
			}
			foreach (QuestLoot.LootSource source in sources)
			{
				found += source.CountFor(vikings) * AverageOf(tableOf(source.Prefab), item);
			}
			return(found);
		}

		/// <summary>
		/// Picks what brings home the most
		/// </summary>
		/// <typeparam name="T">What's picked from, like a quest</typeparam>
		/// <param name="yields">Each one and how many it brings home</param>
		/// <returns>The one bringing the most, the first of those that bring as many, or null when none brings any</returns>
		internal static T Most<T>(List<KeyValuePair<T, float>> yields) where T : class
		{
			T best = null;
			float most = 0f;
			foreach (KeyValuePair<T, float> entry in yields)
			{
				if (entry.Value > most)
				{
					best = entry.Key;
					most = entry.Value;
				}
			}
			return(best);
		}
	}
}
