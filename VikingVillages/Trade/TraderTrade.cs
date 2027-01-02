using System.Collections.Generic;
using Kriona.Vikings;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// Trading with a wandering merchant - what of an inventory can be sold, taking a set from it across its stacks,
	/// giving a set and coins to it, and changing the merchant's stock (see TRADER.md)
	/// </summary>
	/// <remarks>
	/// A merchant's stock is changed only on the client that owns it, so a player's buy asks it first and pays once it
	/// says yes, while a sale needs no asking, since a merchant takes all it's offered
	/// </remarks>
	internal static class TraderTrade
	{
		/// <summary>
		/// The coins' prefab
		/// </summary>
		internal const string CoinPrefab = "Coins";

		/// <summary>
		/// One stack of an item in an inventory, for working out which a sale takes
		/// </summary>
		internal struct Held
		{
			public int Stack;
			public float Durability;
			public bool Equipped;
			public int Quality;
		}

		/// <summary>
		/// Works out which stacks a sale of a number of an item takes from - only what isn't equipped and hasn't been
		/// upgraded, the most worn first, then in the order the inventory holds them
		/// </summary>
		/// <param name="held">The stacks of the item</param>
		/// <param name="count">How many are sold</param>
		/// <returns>How many it takes from each stack, by its index - none when there aren't enough</returns>
		internal static List<KeyValuePair<int, int>> SellPlan(IList<Held> held, int count)
		{
			List<int> order = new List<int>();
			for (int i = 0; i < held.Count; i++)
			{
				if (!held[i].Equipped && held[i].Quality <= 1 && held[i].Stack > 0)
				{
					order.Add(i);
				}
			}
			// The sort keeps the inventory's order among stacks as worn as each other
			order.Sort((int a, int b) => (held[a].Durability != held[b].Durability) ? held[a].Durability.CompareTo(held[b].Durability) : a.CompareTo(b));
			List<KeyValuePair<int, int>> plan = new List<KeyValuePair<int, int>>();
			int left = count;
			foreach (int index in order)
			{
				if (left <= 0)
				{
					break;
				}
				int take = Mathf.Min(left, held[index].Stack);
				plan.Add(new KeyValuePair<int, int>(index, take));
				left -= take;
			}
			return((left > 0) ? new List<KeyValuePair<int, int>>() : plan);
		}

		/// <summary>
		/// Checks whether an inventory's item is of a prefab
		/// </summary>
		/// <param name="item">The item</param>
		/// <param name="prefab">The prefab's name</param>
		/// <param name="sharedName">The item's name token, for an item that has lost its prefab</param>
		/// <returns>True when it is</returns>
		private static bool IsOf(ItemDrop.ItemData item, string prefab, string sharedName)
		{
			if (item.m_dropPrefab != null)
			{
				return(item.m_dropPrefab.name == prefab);
			}
			return(item.m_shared.m_name == sharedName);
		}

		/// <summary>
		/// Lists an inventory's stacks of an item, in the order it holds them
		/// </summary>
		/// <param name="inventory">The inventory</param>
		/// <param name="prefab">The item's prefab</param>
		/// <returns>The stacks</returns>
		private static List<ItemDrop.ItemData> StacksOf(Inventory inventory, string prefab)
		{
			ItemDrop.ItemData data = Merchant.ItemData(prefab);
			string sharedName = ((data != null) ? data.m_shared.m_name : "");
			return(inventory.GetAllItems().FindAll((ItemDrop.ItemData item) => IsOf(item, prefab, sharedName)));
		}

		/// <summary>
		/// Describes an inventory's stacks for SellPlan
		/// </summary>
		/// <param name="stacks">The stacks</param>
		/// <returns>The stacks described</returns>
		private static List<Held> Describe(List<ItemDrop.ItemData> stacks)
		{
			return(stacks.ConvertAll((ItemDrop.ItemData item) => new Held { Stack = item.m_stack, Durability = (item.m_shared.m_useDurability ? item.m_durability : float.MaxValue), Equipped = item.m_equipped, Quality = item.m_quality }));
		}

		/// <summary>
		/// Counts how many of an item an inventory can sell - what isn't equipped and hasn't been upgraded
		/// </summary>
		/// <param name="inventory">The inventory</param>
		/// <param name="prefab">The item's prefab</param>
		/// <returns>How many</returns>
		public static int Sellable(Inventory inventory, string prefab)
		{
			int count = 0;
			foreach (ItemDrop.ItemData item in StacksOf(inventory, prefab))
			{
				if (!item.m_equipped && item.m_quality <= 1)
				{
					count += item.m_stack;
				}
			}
			return(count);
		}

		/// <summary>
		/// Takes a number of an item from an inventory for a sale, across its stacks (see SellPlan)
		/// </summary>
		/// <param name="inventory">The inventory</param>
		/// <param name="prefab">The item's prefab</param>
		/// <param name="count">How many</param>
		/// <returns>How many stacks it took from, or 0 when there weren't enough and it took none</returns>
		public static int Take(Inventory inventory, string prefab, int count)
		{
			List<ItemDrop.ItemData> stacks = StacksOf(inventory, prefab);
			List<KeyValuePair<int, int>> plan = SellPlan(Describe(stacks), count);
			foreach (KeyValuePair<int, int> part in plan)
			{
				inventory.RemoveItem(stacks[part.Key], part.Value);
			}
			return(plan.Count);
		}

		/// <summary>
		/// Counts the coins an inventory holds
		/// </summary>
		/// <param name="inventory">The inventory</param>
		/// <returns>How many</returns>
		public static int Coins(Inventory inventory)
		{
			ItemDrop.ItemData coin = Merchant.ItemData(CoinPrefab);
			return((coin != null) ? inventory.CountItems(coin.m_shared.m_name) : 0);
		}

		/// <summary>
		/// Takes coins from an inventory
		/// </summary>
		/// <param name="inventory">The inventory</param>
		/// <param name="count">How many</param>
		/// <returns>False when it doesn't hold that many, and none were taken</returns>
		public static bool Pay(Inventory inventory, int count)
		{
			ItemDrop.ItemData coin = Merchant.ItemData(CoinPrefab);
			if (coin == null || inventory.CountItems(coin.m_shared.m_name) < count)
			{
				return(false);
			}
			inventory.RemoveItem(coin.m_shared.m_name, count);
			return(true);
		}

		/// <summary>
		/// Gives an inventory a number of an item - coins too - across as many stacks as it takes, dropping what doesn't
		/// fit at a spot
		/// </summary>
		/// <param name="inventory">The inventory</param>
		/// <param name="prefab">The item's prefab</param>
		/// <param name="count">How many</param>
		/// <param name="dropAt">Where to drop what doesn't fit</param>
		public static void Give(Inventory inventory, string prefab, int count, Vector3 dropAt)
		{
			GameObject found = ((ObjectDB.instance != null) ? ObjectDB.instance.GetItemPrefab(prefab) : null);
			if (found == null || count <= 0)
			{
				return;
			}
			int maxStack = Mathf.Max(1, found.GetComponent<ItemDrop>().m_itemData.m_shared.m_maxStackSize);
			int left = count;
			while (left > 0)
			{
				int stack = Mathf.Min(left, maxStack);
				if (!inventory.CanAddItem(found, stack) || !inventory.AddItem(found, stack))
				{
					ItemDrop.DropItem(QuestGame.ItemData(prefab), stack, dropAt, Quaternion.identity);
				}
				left -= stack;
			}
		}

		/// <summary>
		/// Checks whether an inventory has room for a number of an item
		/// </summary>
		/// <param name="inventory">The inventory</param>
		/// <param name="prefab">The item's prefab</param>
		/// <param name="count">How many</param>
		/// <returns>True when it does</returns>
		public static bool HasRoom(Inventory inventory, string prefab, int count)
		{
			GameObject found = ((ObjectDB.instance != null) ? ObjectDB.instance.GetItemPrefab(prefab) : null);
			return(found != null && inventory.CanAddItem(found, count));
		}

		/// <summary>
		/// Works out how many of an item an inventory has room for, up to a most
		/// </summary>
		/// <param name="inventory">The inventory</param>
		/// <param name="prefab">The item's prefab</param>
		/// <param name="most">The most asked about</param>
		/// <returns>How many, from 0 to the most</returns>
		public static int Room(Inventory inventory, string prefab, int most)
		{
			int low = 0;
			int high = Mathf.Max(0, most);
			while (low < high)
			{
				int middle = low + (high - low + 1) / 2;
				if (HasRoom(inventory, prefab, middle))
				{
					low = middle;
				}
				else
				{
					high = middle - 1;
				}
			}
			return(low);
		}

		/// <summary>
		/// Reads a merchant's stock
		/// </summary>
		/// <param name="merchant">The merchant's ZDO</param>
		/// <returns>How many of each item it has, by prefab</returns>
		public static Dictionary<string, int> StockOf(ZDO merchant)
		{
			return(TraderStock.Read(merchant.GetString(Merchant.StockKey)));
		}

		/// <summary>
		/// Changes how many of an item a merchant has, on the client that owns it - taking some out only when it has that
		/// many
		/// </summary>
		/// <param name="merchant">The merchant's ZDO, owned by this client</param>
		/// <param name="prefab">The item's prefab</param>
		/// <param name="change">How many it gains, or loses when below zero</param>
		/// <returns>False when it didn't have as many as were taken, and nothing changed</returns>
		public static bool ChangeStock(ZDO merchant, string prefab, int change)
		{
			Dictionary<string, int> stock = StockOf(merchant);
			int has = (stock.TryGetValue(prefab, out int count) ? count : 0);
			if (has + change < 0)
			{
				return(false);
			}
			stock[prefab] = has + change;
			merchant.Set(Merchant.StockKey, TraderStock.Write(stock));
			return(true);
		}

		/// <summary>
		/// Reads what a merchant has bought from the village or city it's visiting, leaving out what players sold it
		/// </summary>
		/// <param name="merchant">The merchant's ZDO</param>
		/// <returns>How many of each item, by prefab</returns>
		public static Dictionary<string, int> VisitBoughtOf(ZDO merchant)
		{
			return(TraderStock.Read(merchant.GetString(Merchant.VisitBoughtKey)));
		}

		/// <summary>
		/// Adds to what a merchant has bought from the village or city it's visiting, on the client that owns it
		/// </summary>
		/// <param name="merchant">The merchant's ZDO, owned by this client</param>
		/// <param name="prefab">The item's prefab</param>
		/// <param name="count">How many more it bought</param>
		public static void AddVisitBought(ZDO merchant, string prefab, int count)
		{
			Dictionary<string, int> bought = VisitBoughtOf(merchant);
			bought[prefab] = (bought.TryGetValue(prefab, out int before) ? before : 0) + count;
			merchant.Set(Merchant.VisitBoughtKey, TraderStock.Write(bought));
		}

		/// <summary>
		/// What one row of a merchant's wares trades - its item, the set one trade is for and its price, worked out from the
		/// lists and the game's item (see TraderStock). The item is a copy with its prefab set, so checks that need the
		/// prefab, like VikingFood.IsFood, work on it
		/// </summary>
		internal class Ware
		{
			public string Prefab;
			public ItemDrop.ItemData Item;
			public int Set;
			public int Price;
			public bool BuyOnly;
		}

		/// <summary>
		/// Lists what a merchant trades, by the wares it was stocked with (see Merchant.Stock)
		/// </summary>
		/// <param name="merchant">The merchant's ZDO</param>
		/// <returns>The wares</returns>
		public static List<Ware> WaresOf(ZDO merchant)
		{
			int city = merchant.GetInt(Merchant.CityWaresKey, 0);
			return(Wares(merchant.GetInt(Merchant.WaresBiomeKey, 0), ((city > 0) ? CityKind.ById(city - 1) : null)));
		}

		/// <summary>
		/// Finds one of a merchant's wares by its item, by the wares it was stocked with
		/// </summary>
		/// <param name="merchant">The merchant's ZDO</param>
		/// <param name="prefab">The item's prefab</param>
		/// <returns>The ware, or null when the merchant doesn't trade it</returns>
		public static Ware WareOf(ZDO merchant, string prefab)
		{
			return(WaresOf(merchant).Find((Ware ware) => ware.Prefab == prefab));
		}

		/// <summary>
		/// Lists what a merchant trades at a village of a biome, or at a city, leaving out anything the game doesn't have
		/// </summary>
		/// <param name="biome">The village's biome, or at a city the wares' biome</param>
		/// <param name="city">The kind of city it's at (see TraderStock.CityLinesFor), or null for a village</param>
		/// <returns>The wares</returns>
		public static List<Ware> Wares(int biome, CityKind city = null)
		{
			List<Ware> wares = new List<Ware>();
			foreach (TraderStock.Line line in TraderStock.LinesFor(biome, ZombieLink.Active(), city))
			{
				ItemDrop.ItemData item = QuestGame.ItemData(line.Prefab);
				if (item == null)
				{
					continue;
				}
				bool single = (item.m_shared.m_itemType == ItemDrop.ItemData.ItemType.Trophy || TraderStock.Treasure.ContainsKey(line.Prefab));
				int set = TraderStock.SetSize(line, item.m_shared.m_maxStackSize, single, line.Prefab.StartsWith("FishingBait"));
				wares.Add(new Ware { Prefab = line.Prefab, Item = item, Set = set, Price = TraderStock.SetPrice(line, set), BuyOnly = line.BuyOnly });
			}
			return(wares);
		}
	}
}
