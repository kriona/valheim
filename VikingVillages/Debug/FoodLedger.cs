using System.Collections.Generic;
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
	/// cauldron turns into it (see VillageCooking.IsRaw) - anything else moved is left out. It counts what moves through
	/// the vikings' hands and the village's chests on this client, so what another player takes from a chest is missed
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
		/// The village chest the local player has open, its village, and the food and raw food it held as they opened
		/// it, by prefab name, with an item of each to note it by
		/// </summary>
		private static Container opened;
		private static Village openedVillage;
		private static Dictionary<string, KeyValuePair<ItemDrop.ItemData, int>> openedHeld;

		/// <summary>
		/// Notes the food and raw food a village chest holds as the local player opens it, to tell what they took or put
		/// in once they close it (see PlayerClosed)
		/// </summary>
		/// <param name="chest">The chest</param>
		public static void PlayerOpened(Container chest)
		{
			opened = null;
			if (!TestLog.On || chest == null)
			{
				return;
			}
			Village village = Village.Find(chest.transform.position);
			if (village == null || !VillageLife.IsVillageChest(village, chest))
			{
				return;
			}
			opened = chest;
			openedVillage = village;
			openedHeld = Held(chest);
		}

		/// <summary>
		/// Notes the food and raw food the local player took from the village chest they had open, or put in it, as they
		/// close it
		/// </summary>
		/// <param name="chest">The chest</param>
		public static void PlayerClosed(Container chest)
		{
			if (chest == null || chest != opened)
			{
				return;
			}
			opened = null;
			Dictionary<string, KeyValuePair<ItemDrop.ItemData, int>> now = Held(chest);
			HashSet<string> names = new HashSet<string>(openedHeld.Keys);
			names.UnionWith(now.Keys);
			foreach (string name in names)
			{
				bool had = openedHeld.TryGetValue(name, out KeyValuePair<ItemDrop.ItemData, int> before);
				bool has = now.TryGetValue(name, out KeyValuePair<ItemDrop.ItemData, int> after);
				int change = (has ? after.Value : 0) - (had ? before.Value : 0);
				ItemDrop.ItemData item = (has ? after.Key : before.Key);
				if (change < 0)
				{
					Out(openedVillage, "taken by players", item, -change);
				}
				else if (change > 0)
				{
					In(openedVillage, "put in by players", item, change);
				}
			}
		}

		/// <summary>
		/// Counts the food and raw food a chest holds
		/// </summary>
		/// <param name="chest">The chest</param>
		/// <returns>How many of each, by prefab name, with an item of each</returns>
		private static Dictionary<string, KeyValuePair<ItemDrop.ItemData, int>> Held(Container chest)
		{
			Dictionary<string, KeyValuePair<ItemDrop.ItemData, int>> held = new Dictionary<string, KeyValuePair<ItemDrop.ItemData, int>>();
			foreach (ItemDrop.ItemData item in chest.GetInventory().GetAllItems())
			{
				if (!VikingFood.IsFood(item) && !VillageCooking.IsRaw(item))
				{
					continue;
				}
				string name = item.m_dropPrefab.name;
				int count = (held.TryGetValue(name, out KeyValuePair<ItemDrop.ItemData, int> had) ? had.Value : 0);
				held[name] = new KeyValuePair<ItemDrop.ItemData, int>(item.Clone(), count + item.m_stack);
			}
			return(held);
		}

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
			bool food = VikingFood.IsFood(item);
			if (!food && !VillageCooking.IsRaw(item))
			{
				return;
			}
			Books found = BooksOf(village);
			found.Snapshot.Add(food, into, flow, amount);
			found.Day.Add(food, into, flow, amount);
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
				found = new Books { Label = "the village at " + village.Farm.ToString("F0") };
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
		/// begins, and counts each village's net food for it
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
			foreach (Books found in books.Values)
			{
				if (found.Day.Empty())
				{
					continue;
				}
				Plugin.Log.LogInfo("Food flow on day " + day + " at " + found.Label + ": " + found.Day.Describe());
				TestLog.Count("Food, net by village and day", found.Label + ", day " + day, found.Day.Net(true));
				found.Day.Clear();
			}
			day = today;
		}

		/// <summary>
		/// Forgets every village's books, as a run starts
		/// </summary>
		public static void Clear()
		{
			books.Clear();
			opened = null;
			day = ((EnvMan.instance != null) ? EnvMan.instance.GetDay() : -1);
		}
	}
}
