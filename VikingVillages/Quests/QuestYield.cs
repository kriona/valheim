using System.Collections.Generic;

namespace VikingVillages
{
	/// <summary>
	/// Works out how many of an item a quest can be expected to bring home, from what the game's creatures drop on
	/// average, and which of several quests brings the most - apart from the game, so it can be tested. A village picks
	/// its quest for resin by it (see VillageQuests.MostResinChoice), and a viking the prey it hunts for resin near home
	/// (see VillageLife.FindPrey)
	/// </summary>
	internal static class QuestYield
	{
		/// <summary>
		/// Works out how many of an item a loot table drops on average each time it's rolled (see QuestSim.Roll) - for a
		/// table that picks one of each drop at most, taking each pick as if the drops before it were still there
		/// </summary>
		/// <param name="table">The table</param>
		/// <param name="item">The item's prefab name</param>
		/// <returns>How many, or 0 when it never drops it</returns>
		internal static float AverageOf(LootTable table, string item)
		{
			float average = 0f;
			float weights = 0f;
			foreach (LootDrop drop in table.Drops)
			{
				float weight = System.Math.Max(0f, drop.Weight);
				weights += weight;
				if (drop.Item == item)
				{
					average += (table.Picks ? weight : drop.Chance) * (drop.Min + System.Math.Max(drop.Min, drop.Max)) / 2f;
				}
			}
			if (table.Picks)
			{
				float picks = (table.PicksMin + System.Math.Max(table.PicksMin, table.PicksMax)) / 2f;
				average = ((weights > 0f) ? average * picks / weights : 0f);
			}
			return(average * table.Chance + ((table.Also != null) ? AverageOf(table.Also, item) : 0f));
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
