using System;
using System.Collections.Generic;
using Kriona.Shared;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// What each village's food and raw food came in from and went out to during a test run - written with each
	/// snapshot for the time since the last one (see TestLog.Snapshot), and each game day for the day before (see
	/// CheckDay)
	/// </summary>
	/// <remarks>
	/// Food is what a viking eats for health (see VikingFood.IsFood), and raw food what the cooking station, oven or
	/// cauldron turns into it (see VillageCooking.IsRaw) - anything else moved is left out. In a city, food is only its
	/// meals, what its food is counted in (see CityFood.CityMeal), and the rest of what's edible, like the onions the
	/// cauldron makes onion soup from, counts with raw food. A city viking's own food, restocked from home, still counts
	/// as the city's, as CityFood.Of counts it, so it goes out only once it's eaten. It counts what moves through
	/// the vikings' hands and the village's chests on this client, with what the local player moves in and out of a
	/// village chest noted by ResourceLedger, so what another player takes from a chest is missed
	/// </remarks>
	internal static class FoodLedger
	{
		/// <summary>
		/// A village's books - since the last snapshot and since the day began - and how it's named in the log
		/// </summary>
		private class Books
		{
			public readonly FoodLedgerBook Snapshot = new FoodLedgerBook();
			public readonly FoodLedgerBook Day = new FoodLedgerBook();
			public string Label;
		}

		/// <summary>
		/// Each village's books, by where its middle stands on the ground, rounded to the meter
		/// </summary>
		private static readonly Dictionary<Vector2Int, Books> books = new Dictionary<Vector2Int, Books>();

		/// <summary>
		/// The game day the day books are for, or below 0 before it's known
		/// </summary>
		private static int day = -1;

		/// <summary>
		/// Notes food or raw food coming into a village
		/// </summary>
		/// <param name="village">The village</param>
		/// <param name="flow">What brought it, like "cooked"</param>
		/// <param name="item">The item</param>
		/// <param name="amount">How many</param>
		public static void In(Village village, string flow, ItemDrop.ItemData item, int amount)
		{
			Note(village, flow, item, amount, true);
		}

		/// <summary>
		/// Notes food or raw food going out of a village
		/// </summary>
		/// <param name="village">The village</param>
		/// <param name="flow">What took it, like "eaten"</param>
		/// <param name="item">The item</param>
		/// <param name="amount">How many</param>
		public static void Out(Village village, string flow, ItemDrop.ItemData item, int amount)
		{
			Note(village, flow, item, amount, false);
		}

		/// <summary>
		/// Notes food or raw food coming into a village, by the item's prefab name
		/// </summary>
		/// <param name="village">The village</param>
		/// <param name="flow">What brought it</param>
		/// <param name="prefab">The item's prefab name</param>
		/// <param name="amount">How many</param>
		public static void In(Village village, string flow, string prefab, int amount)
		{
			Note(village, flow, ItemNamed(prefab), amount, true);
		}

		/// <summary>
		/// Notes food or raw food going out of a village, by the item's prefab name
		/// </summary>
		/// <param name="village">The village</param>
		/// <param name="flow">What took it</param>
		/// <param name="prefab">The item's prefab name</param>
		/// <param name="amount">How many</param>
		public static void Out(Village village, string flow, string prefab, int amount)
		{
			Note(village, flow, ItemNamed(prefab), amount, false);
		}

		/// <summary>
		/// Notes meals a village's vikings went without for want of food, while a run is going
		/// </summary>
		/// <param name="village">The village</param>
		/// <param name="meals">How many</param>
		public static void GoneWithout(Village village, int meals)
		{
			if (!TestLog.On || village == null || meals <= 0)
			{
				return;
			}
			BooksOf(village).Day.AddGoneWithout(meals);
		}

		/// <summary>
		/// Notes food or raw food moving, while a run is going - leaving out anything else
		/// </summary>
		/// <param name="village">The village</param>
		/// <param name="flow">What moved it</param>
		/// <param name="item">The item, or null</param>
		/// <param name="amount">How many</param>
		/// <param name="into">True for coming in, false for going out</param>
		private static void Note(Village village, string flow, ItemDrop.ItemData item, int amount, bool into)
		{
			if (!TestLog.On || village == null || item == null || amount <= 0)
			{
				return;
			}
			bool city = village.IsCity();
			if (!Sort(VikingFood.IsFood(item), VillageCooking.IsRaw(item), city, (city && CityFood.CityMeal(PrefabNames.Of(item.m_dropPrefab), CityFood.DietOf(village))), out bool food))
			{
				return;
			}
			Books found = BooksOf(village);
			found.Snapshot.Add(food, into, flow, amount);
			found.Day.Add(food, into, flow, amount);
		}

		/// <summary>
		/// Works out whether the ledger notes an item, and as food or raw food - food being what a viking eats for health,
		/// except in a city, where it's only the city's meals and the rest of what's edible counts as raw food
		/// </summary>
		/// <param name="edible">Whether the item is food a viking eats for health</param>
		/// <param name="cooks">Whether the cooking station or oven cooks it</param>
		/// <param name="city">Whether the village is a city</param>
		/// <param name="cityMeal">Whether the item is one of a city's meals</param>
		/// <param name="food">Given true for food, false for raw food</param>
		/// <returns>True when the ledger notes it</returns>
		internal static bool Sort(bool edible, bool cooks, bool city, bool cityMeal, out bool food)
		{
			food = (edible && (!city || cityMeal));
			return(edible || cooks);
		}

		/// <summary>
		/// Finds the item a prefab name stands for
		/// </summary>
		/// <param name="prefab">The prefab name</param>
		/// <returns>The item, or null when there's none</returns>
		private static ItemDrop.ItemData ItemNamed(string prefab)
		{
			GameObject item = ((ObjectDB.instance != null && prefab != null) ? ObjectDB.instance.GetItemPrefab(prefab) : null);
			ItemDrop drop = ((item != null) ? item.GetComponent<ItemDrop>() : null);
			if (drop == null)
			{
				return(null);
			}
			ItemDrop.ItemData data = drop.m_itemData.Clone();
			data.m_dropPrefab = item;
			return(data);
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
				found = new Books { Label = "the village at " + Coords.Of(village.Farm) };
				books[key] = found;
			}
			return(found);
		}

		/// <summary>
		/// Describes what a village's food came in from and went out to since the last snapshot, for this one, and
		/// starts the next
		/// </summary>
		/// <param name="village">The village</param>
		/// <returns>The line, ending in a line break</returns>
		public static string TakeSnapshot(Village village)
		{
			Books found = BooksOf(village);
			string text = "Food flow since the last snapshot: " + (found.Snapshot.Empty() ? "nothing in or out" : found.Snapshot.Describe());
			found.Snapshot.Clear();
			return(text + "\n");
		}

		/// <summary>
		/// Writes what each village's food came in from and went out to over the day just ended, once a new game day
		/// begins, then whether it kept itself fed (see FoodLedgerBook.DescribeSustain) with the meals its vikings went
		/// without and the food it has now (see VillageLife.DescribeFood), and counts each village's net food, meals gone
		/// without and verdict for it. Each day is written once, and a village whose lines throw costs only its own (see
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
				loaded[BooksOf(village)] = village;
			}
			foreach (Books found in books.Values)
			{
				if (found.Day.Empty())
				{
					continue;
				}
				try
				{
					Plugin.Log.LogInfo("Food flow on day " + ended + " at " + found.Label + ": " + found.Day.Describe());
					string stock = (loaded.TryGetValue(found, out Village village) ? TestLog.Flatten(TestLog.Described(() => VillageLife.DescribeFood(village), "food", TestLog.Caught)) : "not loaded");
					Plugin.Log.LogInfo("Food day: " + found.Label + " on day " + ended + " - " + found.Day.DescribeSustain() + " | meals gone without: " + found.Day.GoneWithout + " | food now: " + stock);
					if (found.Day.GoneWithout > 0)
					{
						TestLog.Count("Meals gone without, by village and day", found.Label + ", day " + ended, found.Day.GoneWithout);
					}
					TestLog.Count("Food, net by village and day", found.Label + ", day " + ended, found.Day.Net(true));
					TestLog.Count("Food days, by village and verdict", found.Label + ", " + found.Day.Verdict());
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
