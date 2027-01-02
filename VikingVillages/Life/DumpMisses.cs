using System.Collections.Generic;

namespace VikingVillages
{
	/// <summary>
	/// Tallies why a viking's look for somewhere outside the village to drop what no chest takes passed over each spot,
	/// for the log (see VillageLife.FindDumpSpot)
	/// </summary>
	internal class DumpMisses
	{
		/// <summary>
		/// Why a spot was passed over
		/// </summary>
		internal const string InBase = "in or near a player base";
		internal const string NoGround = "nowhere to stand";
		internal const string DeepWater = "in deep water";
		internal const string Enemy = "an enemy near";
		internal const string NoWay = "no way there, or too long a swim";
		internal const string PileNoGround = "the pile has nowhere to stand by it";
		internal const string PileEnemy = "the pile has an enemy near";
		internal const string PileNoWay = "no way to the pile, or too long a swim";

		/// <summary>
		/// How many spots were passed over for each reason, and how many of those with an enemy near had each enemy near
		/// them, by its name
		/// </summary>
		private readonly Dictionary<string, int> reasons = new Dictionary<string, int>();
		private readonly Dictionary<string, int> enemies = new Dictionary<string, int>();

		/// <summary>
		/// Notes a spot passed over
		/// </summary>
		/// <param name="why">Why</param>
		/// <param name="enemy">The name of the enemy near it, or null for none</param>
		internal void Add(string why, string enemy = null)
		{
			Count(reasons, why);
			if (enemy != null)
			{
				Count(enemies, enemy);
			}
		}

		/// <summary>
		/// Gets the reason most spots were passed over for, for the totals
		/// </summary>
		/// <returns>The reason, or "no spots looked at" with none noted</returns>
		internal string Main()
		{
			List<KeyValuePair<string, int>> sorted = Sorted(reasons);
			return((sorted.Count > 0) ? sorted[0].Key : "no spots looked at");
		}

		/// <summary>
		/// Describes why the spots were passed over, the commonest reason first, and the enemies that were near them
		/// </summary>
		/// <returns>The description, like "an enemy near 12, in deep water 3 - enemies near: Leech 8, Draugr 4"</returns>
		internal string Describe()
		{
			List<string> parts = Sorted(reasons).ConvertAll((KeyValuePair<string, int> reason) => reason.Key + " " + reason.Value);
			if (parts.Count == 0)
			{
				return(Main());
			}
			string near = string.Join(", ", Sorted(enemies).ConvertAll((KeyValuePair<string, int> enemy) => enemy.Key + " " + enemy.Value));
			return(string.Join(", ", parts) + ((near.Length > 0) ? " - enemies near: " + near : ""));
		}

		/// <summary>
		/// Adds one to a name's count
		/// </summary>
		/// <param name="counts">The counts</param>
		/// <param name="name">The name</param>
		private static void Count(Dictionary<string, int> counts, string name)
		{
			counts.TryGetValue(name, out int count);
			counts[name] = count + 1;
		}

		/// <summary>
		/// Sorts counts with the highest first, and those the same by name
		/// </summary>
		/// <param name="counts">The counts</param>
		/// <returns>The names and their counts</returns>
		private static List<KeyValuePair<string, int>> Sorted(Dictionary<string, int> counts)
		{
			List<KeyValuePair<string, int>> sorted = new List<KeyValuePair<string, int>>(counts);
			sorted.Sort((KeyValuePair<string, int> a, KeyValuePair<string, int> b) => ((a.Value != b.Value) ? b.Value.CompareTo(a.Value) : string.CompareOrdinal(a.Key, b.Key)));
			return(sorted);
		}
	}
}
