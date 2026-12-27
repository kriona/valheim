using System.Collections.Generic;
using System.Text;
using Kriona.Shared;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// What the test log (see TestLog) watches of the villages' food - a village's chests running low and what its
	/// vikings do until they're stocked again (see CheckFoodLow), hunts and forages that brought nothing back, and the
	/// food vikings pack for a quest
	/// </summary>
	internal partial class VillageLife
	{
		/// <summary>
		/// A village whose food is low - since when, when it was last checked, the minutes its vikings have spent on each
		/// job since, and whether it was last found not all loaded, so its food couldn't be counted
		/// </summary>
		private class FoodLowSpell
		{
			public float Since;
			public float CheckedAt;
			public readonly Dictionary<string, float> Minutes = new Dictionary<string, float>();
			public bool Unsettled;
		}

		/// <summary>
		/// The villages whose food is low, by where their middles stand on the ground, rounded to the meter
		/// </summary>
		private static readonly Dictionary<Vector2Int, FoodLowSpell> foodLow = new Dictionary<Vector2Int, FoodLowSpell>();

		/// <summary>
		/// Seconds between looks at each village's food, since counting it goes through every chest
		/// </summary>
		private const float FoodLowInterval = 5f;

		/// <summary>
		/// When the villages' food is next looked at, by Time.time
		/// </summary>
		private static float nextFoodLowCheck;

		/// <summary>
		/// Checks each loaded village's food every FoodLowInterval seconds - writing it running low (see FoodLow), with
		/// what each of its vikings is doing, counting the minutes its vikings spend on each job while it's low, and
		/// writing it stocked again with those minutes. A village that isn't all loaded (see VillageRespawn.Settled)
		/// can't have its food counted, so it's passed over, and a spell of low food it's in carries on past it with a
		/// line saying which of its zones it's waiting on. A new village is passed over too until it's stocked and its
		/// vikings have moved in (see VillageCountWait)
		/// </summary>
		internal static void CheckFoodLow()
		{
			if (Time.time < nextFoodLowCheck)
			{
				return;
			}
			nextFoodLowCheck = Time.time + FoodLowInterval;
			HashSet<Vector2Int> seen = new HashSet<Vector2Int>();
			foreach (Village village in Village.Loaded())
			{
				Vector2Int key = new Vector2Int(Mathf.RoundToInt(village.Farm.x), Mathf.RoundToInt(village.Farm.z));
				seen.Add(key);
				bool was = foodLow.TryGetValue(key, out FoodLowSpell spell);
				string label = "the village at " + Coords.Of(village.Farm);
				if (!VillageCountWait.Ready(village))
				{
					if (was)
					{
						if (!spell.Unsettled)
						{
							Plugin.Log.LogInfo("Food low: " + label + " can't have its food counted until all of it has loaded - " + VillageRespawn.DescribeUnsettled(village));
						}
						spell.Unsettled = true;
						spell.CheckedAt = Time.time;
					}
					continue;
				}
				bool low = FoodLow(village);
				if (low && !was)
				{
					foodLow[key] = new FoodLowSpell { Since = Time.time, CheckedAt = Time.time };
					TestLog.Count("Troubles", "village food low");
					Plugin.Log.LogWarning("Food low: " + DescribeFoodLow(village, label) + " - " + DescribeVikingsDoing(village));
				}
				else if (low)
				{
					spell.Unsettled = false;
					float minutes = (Time.time - spell.CheckedAt) / 60f;
					spell.CheckedAt = Time.time;
					foreach (VillageLife life in All)
					{
						if (life == null || !life.active || life.village != village)
						{
							continue;
						}
						string job = life.LogJobName();
						spell.Minutes[job] = (spell.Minutes.TryGetValue(job, out float had) ? had : 0f) + minutes;
						TestLog.Count("Minutes while food was low, by job", job, minutes);
					}
				}
				else if (was)
				{
					foodLow.Remove(key);
					TestLog.Count("Minutes", "village food low", (Time.time - spell.Since) / 60f);
					string meals = ((village.IsCity() && CityFood.LastCount(village, out CityFood.Level _, out CityFood.Count count)) ? ", with " + CityFood.DescribeMeals(count) : "");
					Plugin.Log.LogInfo("Food low: " + label + " has enough food again after " + (Time.time - spell.Since).ToString("F0") + "s" + meals + " - minutes its vikings spent meanwhile, by job: " + DescribeMinutes(spell.Minutes));
				}
			}
			List<Vector2Int> gone = new List<Vector2Int>(foodLow.Keys);
			gone.RemoveAll((Vector2Int key) => seen.Contains(key));
			foreach (Vector2Int key in gone)
			{
				foodLow.Remove(key);
			}
		}

		/// <summary>
		/// Describes a village's food for the line about it running low - for a city, its level and meals against the
		/// days of them it needs for enough food (see CityFood), and for another village, the food in its chests within
		/// reach against what its vikings want (see FoodShort)
		/// </summary>
		/// <param name="village">The village</param>
		/// <param name="label">How the village is named in the log</param>
		/// <returns>The description, starting with what it describes, like "the village at (10, 30, 20) has ..."</returns>
		private static string DescribeFoodLow(Village village, string label)
		{
			if (village.IsCity() && CityFood.LastCount(village, out CityFood.Level level, out CityFood.Count count))
			{
				return("the food of the city at " + Coords.Of(village.Farm) + " is " + CityFood.DescribeCount(level, count) + ", wanting " + CityFood.LowDays.ToString("F1") + " days");
			}
			int food = ChestFoodWithinReach(village, out int outOfReach);
			int vikings = village.Eaters();
			return(label + " has " + food + " food in the chests within reach" + ((outOfReach > 0) ? " (" + outOfReach + " more out of reach)" : "") + " for " + vikings + " vikings, wanting " + Mathf.Max(1, vikings) * SpareMeals);
		}

		/// <summary>
		/// Forgets which villages' food was low, as a run starts
		/// </summary>
		internal static void ForgetFoodLow()
		{
			foodLow.Clear();
			nextFoodLowCheck = 0f;
		}

		/// <summary>
		/// Describes what each of a village's vikings loaded on this client is doing, for the line about its food
		/// running low
		/// </summary>
		/// <param name="village">The village</param>
		/// <returns>The description</returns>
		private static string DescribeVikingsDoing(Village village)
		{
			StringBuilder text = new StringBuilder();
			foreach (VillageLife life in All)
			{
				if (life == null || !life.active || life.village != village)
				{
					continue;
				}
				text.Append(((text.Length > 0) ? "; " : "") + life.LogName() + ": " + life.LogDoing());
			}
			return((text.Length > 0) ? text.ToString() : "no vikings run here");
		}

		/// <summary>
		/// Describes the minutes spent on each job, most first
		/// </summary>
		/// <param name="minutes">The minutes, by job</param>
		/// <returns>Like "Hunt 3.5, Idle 1.0", or "none"</returns>
		private static string DescribeMinutes(Dictionary<string, float> minutes)
		{
			List<KeyValuePair<string, float>> sorted = new List<KeyValuePair<string, float>>(minutes);
			sorted.Sort((KeyValuePair<string, float> a, KeyValuePair<string, float> b) => b.Value.CompareTo(a.Value));
			StringBuilder text = new StringBuilder();
			foreach (KeyValuePair<string, float> entry in sorted)
			{
				text.Append(((text.Length > 0) ? ", " : "") + entry.Key + " " + entry.Value.ToString("F1"));
			}
			return((text.Length > 0) ? text.ToString() : "none");
		}

		/// <summary>
		/// Counts the food and raw food the viking carries, to tell what a hunt or forage brought back
		/// </summary>
		/// <returns>How many</returns>
		private int LogFoodCarried()
		{
			int count = 0;
			foreach (ItemDrop.ItemData item in humanoid.GetInventory().GetAllItems())
			{
				if (VikingFood.IsFood(item) || VillageCooking.IsRaw(item))
				{
					count += item.m_stack;
				}
			}
			return(count);
		}

		/// <summary>
		/// Counts how a hunt or forage ended - what it brought back, or why it brought back nothing - and writes one that
		/// brought back nothing
		/// </summary>
		/// <param name="run">What the run was, like "hunt" or "forage"</param>
		/// <param name="carriedAtStart">The food and raw food the viking carried as it began (see LogFoodCarried)</param>
		/// <param name="whyNothing">Why it brought back nothing, should it have</param>
		/// <param name="detail">What the line adds after why, left out of the count, like the enemy it fled from</param>
		private void LogFoodRun(string run, int carriedAtStart, string whyNothing, string detail = "")
		{
			if (!TestLog.On)
			{
				return;
			}
			int gained = LogFoodCarried() - carriedAtStart;
			if (gained > 0)
			{
				TestLog.Count("Food runs, by how they ended", run + " - brought food back");
				TestLog.Count("Food brought back by runs", run, gained);
				return;
			}
			TestLog.Count("Food runs, by how they ended", run + " - " + whyNothing);
			Plugin.Log.LogInfo("Food run: " + LogName() + "'s " + run + " brought back nothing - " + whyNothing + detail);
		}

		/// <summary>
		/// Writes the food the viking packed from the chests for a quest during a test run, with how much food the chests
		/// have left
		/// </summary>
		/// <param name="quest">The quest's id (see QuestRecord.Id)</param>
		/// <param name="packed">How many of each food it took, by prefab name</param>
		private void LogQuestPacked(string quest, Dictionary<string, int> packed)
		{
			int total = 0;
			StringBuilder text = new StringBuilder();
			foreach (KeyValuePair<string, int> entry in packed)
			{
				total += entry.Value;
				text.Append(((text.Length > 0) ? ", " : "") + entry.Key + " x" + entry.Value);
			}
			if (!TestLog.On || total <= 0)
			{
				return;
			}
			TestLog.Count("Quests", "foods packed from the chests", total);
			Plugin.Log.LogInfo("Quest: " + LogName() + " packed " + total + " foods from the chests for quest " + quest + " (" + text + ") - the chests within reach hold " + ChestFoodWithinReach(village, out int _) + " food now");
		}
	}
}
