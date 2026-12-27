using System;
using System.Collections.Generic;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// What each village's coins came in from and went out to during a test run, and what for - written with each
	/// snapshot for the time since the last one (see TestLog.Snapshot), and each game day for the day before with the
	/// coins it holds (see CheckDay) - so a city's spending and earning can be followed over a night's run
	/// </summary>
	/// <remarks>
	/// It notes the coins that change hands on this client: trading with traders, the city shop's trades with players,
	/// the Dvergr envoy's deal, the tavern's rent and the Player House's price, what each quest earned or spent once its
	/// vikings are home, coins the vikings pick up outside the village, and what the local player moves in or out of a
	/// village chest or drops and picks up in it (see ResourceLedger). What a city was paid with no room for it in its
	/// coin chests comes in whole and goes out again as "lost with the chests full" (see VillageLife.LoseCoins). The
	/// day's line sets them against the change in the coins the village holds (see VillageLife.HoldingsOf) - what's left
	/// over, "not noted", is coins carried off on quests still under way or brought home from them, coins dropped in the
	/// village by kills, and another player's moves
	/// </remarks>
	internal static class GoldLedger
	{
		/// <summary>
		/// A village's books - since the last snapshot and since the day began - how it's named in the log, the coins it
		/// held at its last day's count, below 0 before the first, and the net coins noted since that count, over the days
		/// it wasn't loaded to count too
		/// </summary>
		private class Books
		{
			public readonly GoldLedgerBook Snapshot = new GoldLedgerBook();
			public readonly GoldLedgerBook Day = new GoldLedgerBook();
			public string Label;
			public int LastCoins = -1;
			public int NetSinceCount;
		}

		/// <summary>
		/// Each village's books, by where its farm stands on the ground, rounded to the meter
		/// </summary>
		private static readonly Dictionary<Vector2Int, Books> books = new Dictionary<Vector2Int, Books>();

		/// <summary>
		/// The game day the day books are for, or below 0 before it's known
		/// </summary>
		private static int day = -1;

		/// <summary>
		/// Notes coins coming into a village
		/// </summary>
		/// <param name="village">The village</param>
		/// <param name="flow">What brought them, like "sold to traders"</param>
		/// <param name="detail">What for, like the item sold, or "" for nothing more to say</param>
		/// <param name="amount">How many</param>
		public static void In(Village village, string flow, string detail, int amount)
		{
			Note(village, true, flow, detail, amount);
		}

		/// <summary>
		/// Notes coins going out of a village
		/// </summary>
		/// <param name="village">The village</param>
		/// <param name="flow">What took them, like "bought from traders"</param>
		/// <param name="detail">What for, like the item bought, or "" for nothing more to say</param>
		/// <param name="amount">How many</param>
		public static void Out(Village village, string flow, string detail, int amount)
		{
			Note(village, false, flow, detail, amount);
		}

		/// <summary>
		/// Checks whether an item is coins
		/// </summary>
		/// <param name="prefab">The item's prefab name, or null</param>
		/// <returns>True when it is</returns>
		public static bool IsCoins(string prefab)
		{
			return(prefab == ResourceBook.Coins);
		}

		/// <summary>
		/// Checks whether an item is coins
		/// </summary>
		/// <param name="item">The item, or null</param>
		/// <returns>True when it is</returns>
		public static bool IsCoins(ItemDrop.ItemData item)
		{
			return(item != null && item.m_dropPrefab != null && IsCoins(item.m_dropPrefab.name));
		}

		/// <summary>
		/// Notes the coins a quest's viking brought home against those it spent out there - what it earned when it came
		/// home with more, or spent when it came home with fewer, named by the quest
		/// </summary>
		/// <param name="village">The village</param>
		/// <param name="quest">The quest, like "SellTreasure"</param>
		/// <param name="spent">The coins it used up out there</param>
		/// <param name="brought">The coins it brought home</param>
		public static void Quest(Village village, string quest, int spent, int brought)
		{
			int net = brought - spent;
			if (net > 0)
			{
				In(village, "earned on quests", quest, net);
			}
			else if (net < 0)
			{
				Out(village, "spent on quests", quest, -net);
			}
		}

		/// <summary>
		/// Notes coins moving, while a run is going, in the village's books and the run's totals
		/// </summary>
		/// <param name="village">The village</param>
		/// <param name="into">True for coming in, false for going out</param>
		/// <param name="flow">What moved them</param>
		/// <param name="detail">What for, or ""</param>
		/// <param name="amount">How many</param>
		private static void Note(Village village, bool into, string flow, string detail, int amount)
		{
			if (!TestLog.On || village == null || amount <= 0)
			{
				return;
			}
			Books found = BooksOf(village);
			found.Snapshot.Add(into, flow, detail, amount);
			found.Day.Add(into, flow, detail, amount);
			TestLog.Count(into ? "Gold in, by village and flow" : "Gold out, by village and flow", found.Label + ", " + flow + ((detail != null && detail.Length > 0) ? ", " + detail : ""), amount);
		}

		/// <summary>
		/// Finds a village's books, making them the first time, and names them as the village is named now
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
			found.Label = TestLog.VillageLabel(village);
			return(found);
		}

		/// <summary>
		/// Describes what a village's coins came in from and went out to since the last snapshot, for this one, and starts
		/// the next
		/// </summary>
		/// <param name="village">The village</param>
		/// <returns>The line, ending in a line break, or "" for a village that isn't a city and moved no coins</returns>
		public static string TakeSnapshot(Village village)
		{
			Books found = BooksOf(village);
			if (found.Snapshot.Empty() && !village.IsCity())
			{
				return("");
			}
			string text = "Gold flow since the last snapshot: " + (found.Snapshot.Empty() ? "nothing in or out" : found.Snapshot.Describe());
			found.Snapshot.Clear();
			return(text + "\n");
		}

		/// <summary>
		/// Writes what each village's coins came in from and went out to over the day just ended, once a new game day
		/// begins, and the coins each holds now against its last count (see GoldLedgerBook.DescribeCount) - for every city
		/// loaded, and every other village that moved coins - and counts each one's net coins for the day. One that isn't
		/// ready to be counted (see VillageCountWait) has its line written without its coins, and what it moved carries
		/// over to its next count. Each day is written once, and a village whose lines throw costs only its own (see
		/// TestLog.Caught)
		/// </summary>
		public static void CheckDay()
		{
			if (EnvMan.instance == null)
			{
				return;
			}
			int today = EnvMan.instance.GetDay();
			if (day < 0)
			{
				day = today;
			}
			if (today == day)
			{
				return;
			}
			int ended = day;
			day = today;
			Dictionary<Books, Village> loaded = new Dictionary<Books, Village>();
			foreach (Village village in Village.Loaded())
			{
				if (village.IsCity() || books.ContainsKey(new Vector2Int(Mathf.RoundToInt(village.Farm.x), Mathf.RoundToInt(village.Farm.z))))
				{
					loaded[BooksOf(village)] = village;
				}
			}
			foreach (Books found in books.Values)
			{
				bool here = loaded.TryGetValue(found, out Village village);
				if (found.Day.Empty() && !here)
				{
					continue;
				}
				try
				{
					int coins = ((here && VillageCountWait.Ready(village)) ? VillageLife.HoldingsOf(village).Count(ResourceBook.Coins) : -1);
					int net = found.Day.Net();
					found.NetSinceCount += net;
					if (!found.Day.Empty())
					{
						Plugin.Log.LogInfo("Gold flow on day " + ended + " at " + found.Label + ": " + found.Day.Describe());
					}
					Plugin.Log.LogInfo("Gold day: " + found.Label + " on day " + ended + " - in " + found.Day.Total(true) + ", out " + found.Day.Total(false) + ", net " + ((net > 0) ? "+" : "") + net + " | " + GoldLedgerBook.DescribeCount(found.NetSinceCount, found.LastCoins, coins));
					TestLog.Count("Gold, net by village and day", found.Label + ", day " + ended, net);
					if (coins >= 0)
					{
						found.LastCoins = coins;
						found.NetSinceCount = 0;
					}
				}
				catch (Exception exception)
				{
					TestLog.Caught(exception);
				}
				finally
				{
					found.Day.Clear();
				}
			}
		}

		/// <summary>
		/// Forgets every village's books, as a run starts
		/// </summary>
		public static void Clear()
		{
			books.Clear();
			day = ((EnvMan.instance != null) ? EnvMan.instance.GetDay() : -1);
		}
	}
}
