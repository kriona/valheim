using System;
using System.Collections.Generic;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// For the test log, each city's work orders over a game day (see CityWorkOrders) - the most each order asked for at
	/// once and how much of it its Vikings did - written as the next game day begins, so the daily summary can set what
	/// the planner wanted against what got done
	/// </summary>
	internal static class CityOrderLog
	{
		/// <summary>
		/// An order's day - its kind and item, the most it asked for at once and how much was done
		/// </summary>
		internal class Tally
		{
			public CityWorkOrders.Kind Kind;
			public string Item;
			public int Wanted;
			public int Done;
		}

		/// <summary>
		/// A city's day of orders - how it's named in the log, and each order's tally by its key
		/// </summary>
		private class Books
		{
			public string Label;
			public readonly Dictionary<string, Tally> Orders = new Dictionary<string, Tally>();
		}

		/// <summary>
		/// Each city's books, by where its farm stands on the ground, rounded to the meter
		/// </summary>
		private static readonly Dictionary<Vector2Int, Books> books = new Dictionary<Vector2Int, Books>();

		/// <summary>
		/// The game day the books are for, or below 0 before it's known
		/// </summary>
		private static int day = -1;

		/// <summary>
		/// Notes work done toward a city's order, while the test log is on - only what Makes lists for a Make order, and
		/// only the city's meals for a Buy order, counted under CityWorkOrders.Meals
		/// </summary>
		/// <param name="village">The viking's village</param>
		/// <param name="kind">The order's kind</param>
		/// <param name="item">The item's prefab name, "" for a Farm order</param>
		/// <param name="amount">How much was done</param>
		internal static void Done(Village village, CityWorkOrders.Kind kind, string item, int amount)
		{
			if (!TestLog.On || village == null || !village.IsCity() || amount <= 0 || item == null)
			{
				return;
			}
			if (kind == CityWorkOrders.Kind.Buy)
			{
				if (!CityFood.CityMeal(item))
				{
					return;
				}
				item = CityWorkOrders.Meals;
			}
			if (kind == CityWorkOrders.Kind.Make && !CityWorkOrders.Made(item))
			{
				return;
			}
			TallyOf(BooksOf(village).Orders, kind, item).Done += amount;
		}

		/// <summary>
		/// Notes what each loaded city's orders ask for now, keeping the most each asked for at once, and writes the day
		/// just ended once a new game day begins (see CheckDay) - a city whose orders throw costs only its own sample (see
		/// TestLog.Caught)
		/// </summary>
		internal static void Check()
		{
			if (!TestLog.On)
			{
				return;
			}
			CheckDay();
			foreach (Village village in Village.Loaded())
			{
				try
				{
					if (!village.IsCity() || CityLedger.Of(village) == null)
					{
						continue;
					}
					Sample(BooksOf(village).Orders, CityWorkOrders.Of(village));
				}
				catch (Exception exception)
				{
					TestLog.Caught(exception);
				}
			}
		}

		/// <summary>
		/// Keeps the most each order asks for at once
		/// </summary>
		/// <param name="tallies">A city's tallies by order key, changed</param>
		/// <param name="orders">Its orders now</param>
		internal static void Sample(Dictionary<string, Tally> tallies, List<CityWorkOrders.Order> orders)
		{
			foreach (CityWorkOrders.Order order in orders)
			{
				Tally tally = TallyOf(tallies, order.Kind, order.Item);
				tally.Wanted = Mathf.Max(tally.Wanted, order.Amount);
			}
		}

		/// <summary>
		/// Writes each city's orders over the day just ended, once a new game day begins, and starts the new day's - each
		/// day written once, and a city whose line throws costing only its own (see TestLog.Caught)
		/// </summary>
		private static void CheckDay()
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
			foreach (Books found in books.Values)
			{
				try
				{
					if (found.Orders.Count > 0)
					{
						Plugin.Log.LogInfo("Orders day: " + found.Label + " on day " + ended + " - " + Describe(found.Orders));
					}
				}
				catch (Exception exception)
				{
					TestLog.Caught(exception);
				}
				finally
				{
					found.Orders.Clear();
				}
			}
		}

		/// <summary>
		/// Describes a city's orders over a day for the log, in the order of Kind and then by item
		/// </summary>
		/// <param name="tallies">Its tallies by order key</param>
		/// <returns>Like "Make Bread wanted 120, done 80; Farm wanted 30, done 12"</returns>
		internal static string Describe(Dictionary<string, Tally> tallies)
		{
			List<Tally> sorted = new List<Tally>(tallies.Values);
			sorted.Sort((Tally a, Tally b) => ((a.Kind != b.Kind) ? a.Kind.CompareTo(b.Kind) : string.CompareOrdinal(a.Item, b.Item)));
			List<string> parts = new List<string>();
			foreach (Tally tally in sorted)
			{
				parts.Add(tally.Kind + ((tally.Item.Length > 0) ? " " + tally.Item : "") + " wanted " + tally.Wanted + ", done " + tally.Done);
			}
			return(string.Join("; ", parts));
		}

		/// <summary>
		/// Finds an order's tally, adding it when there's none yet
		/// </summary>
		/// <param name="tallies">A city's tallies by order key, changed</param>
		/// <param name="kind">The order's kind</param>
		/// <param name="item">The order's item</param>
		/// <returns>The tally</returns>
		private static Tally TallyOf(Dictionary<string, Tally> tallies, CityWorkOrders.Kind kind, string item)
		{
			string key = new CityWorkOrders.Order { Kind = kind, Item = item }.Key();
			if (!tallies.TryGetValue(key, out Tally tally))
			{
				tally = new Tally { Kind = kind, Item = item };
				tallies[key] = tally;
			}
			return(tally);
		}

		/// <summary>
		/// Finds a city's books, adding them when there are none yet
		/// </summary>
		/// <param name="village">The city</param>
		/// <returns>Its books</returns>
		private static Books BooksOf(Village village)
		{
			Vector2Int key = new Vector2Int(Mathf.RoundToInt(village.Farm.x), Mathf.RoundToInt(village.Farm.z));
			if (!books.TryGetValue(key, out Books found))
			{
				found = new Books { Label = TestLog.VillageLabel(village) };
				books[key] = found;
			}
			return(found);
		}

		/// <summary>
		/// Forgets every city's books, as a run starts
		/// </summary>
		internal static void Clear()
		{
			books.Clear();
			day = ((EnvMan.instance != null) ? EnvMan.instance.GetDay() : -1);
		}
	}
}
