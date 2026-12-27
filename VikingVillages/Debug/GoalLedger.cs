using System;
using System.Collections.Generic;
using Kriona.Shared;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// Writes how far each loaded village has come toward its goals once each game day during a test run (see GoalTally) -
	/// its wood, its PC vikings' gear not yet at full quality, who still lacks pockets, a belt or a circlet, how long it has
	/// worked toward its goal, and why it passed over trips to Haldor
	/// </summary>
	/// <remarks>
	/// A village is counted as a game day begins, or as soon after as every zone it reaches across has loaded and settled
	/// and, for a new one, its vikings have moved in, like its resources (see ResourceLedger and VillageCountWait). Only
	/// its loaded vikings are counted, so the line also says how many are away on quests
	/// </remarks>
	internal static class GoalLedger
	{
		/// <summary>
		/// What's kept of a village between its lines - the game day of the last one, or below 0 before the first, its goal
		/// and when this game first saw it, in game hours, the pieces upgraded and why trips for gear were passed over
		/// </summary>
		private class Books
		{
			public int Day = -1;
			public string Goal;
			public double GoalSince;
			public int Upgraded;
			public readonly SortedDictionary<string, string> Waits = new SortedDictionary<string, string>(StringComparer.Ordinal);
		}

		/// <summary>
		/// Each village's books, by where its farm stands on the ground, rounded to the meter
		/// </summary>
		private static readonly Dictionary<Vector2Int, Books> books = new Dictionary<Vector2Int, Books>();

		/// <summary>
		/// Notes each loaded village's goal, and writes the line of each that has none for today, once it's ready (see
		/// VillageCountWait) - call it from the test log's checks. A village whose count throws costs only its own (see
		/// TestLog.Caught)
		/// </summary>
		internal static void Check()
		{
			if (EnvMan.instance == null || ZNet.instance == null)
			{
				return;
			}
			int today = EnvMan.instance.GetDay();
			double now = CityOrderLog.WorldHours();
			foreach (Village village in Village.Loaded())
			{
				try
				{
					if (village.Zdo == null)
					{
						continue;
					}
					Books found = BooksOf(village);
					string goal = GoalOf(village);
					if (goal != found.Goal)
					{
						found.Goal = goal;
						found.GoalSince = now;
					}
					if (found.Day == today || !VillageCountWait.Ready(village))
					{
						continue;
					}
					// Noted before counting, so a count that throws isn't tried again until the next day
					found.Day = today;
					GoalTally tally = VillageLife.CountGoals(village);
					tally.Goal = goal;
					tally.Step = village.Zdo.GetString(VillageLife.GoalStepKey, "");
					tally.GoalHours = now - found.GoalSince;
					tally.Upgraded = found.Upgraded;
					Plugin.Log.LogInfo("Goals: " + TestLog.VillageLabel(village) + " on day " + today + " " + TestLog.Clock(DayClock.Now()) + " - " + tally.Describe(found.Waits));
					found.Upgraded = 0;
					found.Waits.Clear();
				}
				catch (Exception exception)
				{
					TestLog.Caught(exception);
				}
			}
		}

		/// <summary>
		/// Notes that a village's viking upgraded a piece of gear, while the test log is on
		/// </summary>
		/// <param name="village">The village, or null</param>
		internal static void Upgraded(Village village)
		{
			if (TestLog.On && village != null)
			{
				BooksOf(village).Upgraded++;
			}
		}

		/// <summary>
		/// Notes why a village passed over a trip to Haldor for circlets, belts or pockets, while the test log is on,
		/// keeping the last reason for each - any other quest is left out
		/// </summary>
		/// <param name="village">The village</param>
		/// <param name="kind">The quest</param>
		/// <param name="why">Why</param>
		internal static void PassedOver(Village village, QuestKind kind, string why)
		{
			if (TestLog.On && GearTrips.BuysGear(kind))
			{
				BooksOf(village).Waits[kind.ToString()] = why;
			}
		}

		/// <summary>
		/// Names what a village works toward
		/// </summary>
		/// <param name="village">The village</param>
		/// <returns>Like "ArmorLoxChest q2", or "" for nothing</returns>
		private static string GoalOf(Village village)
		{
			string prefab = village.Zdo.GetString(VillageLife.GoalKey, "");
			return((prefab.Length > 0) ? prefab + " q" + village.Zdo.GetInt(VillageLife.GoalQualityKey, 1) : "");
		}

		/// <summary>
		/// Finds a village's books, making them the first time
		/// </summary>
		/// <param name="village">The village</param>
		/// <returns>Its books</returns>
		private static Books BooksOf(Village village)
		{
			Vector2Int key = new Vector2Int(Mathf.RoundToInt(village.Farm.x), Mathf.RoundToInt(village.Farm.z));
			if (!books.TryGetValue(key, out Books found))
			{
				found = new Books();
				books[key] = found;
			}
			return(found);
		}

		/// <summary>
		/// Forgets every village's books, as a run starts
		/// </summary>
		internal static void Clear()
		{
			books.Clear();
		}
	}
}
