using System.Collections.Generic;

namespace VikingVillages
{
	/// <summary>
	/// A city's work orders (see CITYPLANNER.md's Work Orders) - what its food chain needs done and how much, worked out
	/// from its ledger (see CityLedger) each time it's counted, so an order whose need is gone is gone too. Each Viking
	/// still does the work with its own jobs. The orders say when a cook works late, which professions a Viking takes up
	/// for the day, when a delivery can't wait for the end of work, and which runs a Viking claims across games (see
	/// CityOrderClaims)
	/// </summary>
	internal static class CityWorkOrders
	{
		/// <summary>
		/// What an order asks for - making a food, delivering an item to the households, fetching an item from the farm,
		/// stocking a chest that keeps a set count of an item, and planting the fields
		/// </summary>
		internal enum Kind
		{
			Make,
			Deliver,
			Fetch,
			Stock,
			Farm
		}

		/// <summary>
		/// One work order - what it asks for, of which item, how many, the profession that takes it and whether it's
		/// urgent, which puts it first
		/// </summary>
		internal class Order
		{
			public Kind Kind;
			public string Item = "";
			public int Amount;
			public CityProfessions.Profession Profession;
			public bool Urgent;

			/// <summary>
			/// Gets the order's key, which its claim goes by (see CityOrderClaims)
			/// </summary>
			/// <returns>Like "Stock:LoxMeat"</returns>
			public string Key()
			{
				return(Kind + ":" + Item);
			}
		}

		/// <summary>
		/// The professions that deliver to the households, in the order an item's deliverer is looked for
		/// </summary>
		private static readonly CityProfessions.Profession[] Deliverers =
		{
			CityProfessions.Profession.Chef,
			CityProfessions.Profession.Baker,
			CityProfessions.Profession.Brewer
		};

		/// <summary>
		/// The professions that make the city's food
		/// </summary>
		private static readonly CityProfessions.Profession[] Cooks =
		{
			CityProfessions.Profession.Chef,
			CityProfessions.Profession.Baker
		};

		/// <summary>
		/// Works out a city's work orders from its ledger, the urgent first and otherwise in the order of Kind:
		/// - Make: each food the Chef and Baker make whose chest has room, less what's on the way, urgent while food is low
		/// - Deliver: each item the households are short of that its chests hold, urgent while a household has none
		/// - Fetch: each item the Chef fetches from the farm that the Cookhouse has room for and the farm can spare
		/// - Stock: each item a chest keeps a set count of that it's short of and the stores hold
		/// - Farm: the fields' spots that need planting, urgent while food is low
		/// </summary>
		/// <param name="ledger">The city's ledger</param>
		/// <returns>The orders</returns>
		internal static List<Order> Plan(CityLedger ledger)
		{
			List<Order> orders = new List<Order>();
			bool low = (ledger.FoodCounted && ledger.Food != CityFood.Level.Enough);
			foreach (CityProfessions.Profession cook in Cooks)
			{
				foreach (string food in CityFood.Makes(cook))
				{
					if (ledger.Room.TryGetValue(food, out int room))
					{
						Add(orders, Kind.Make, food, room - CityLedger.Get(ledger.OnTheWay, food), cook, low);
					}
				}
			}
			foreach (KeyValuePair<string, int> item in Sorted(ledger.Short))
			{
				CityProfessions.Profession deliverer = Deliverer(item.Key);
				if (deliverer != CityProfessions.Profession.None)
				{
					Add(orders, Kind.Deliver, item.Key, System.Math.Min(item.Value, CityLedger.Get(ledger.AtSource, item.Key)), deliverer, CityLedger.Get(ledger.Out, item.Key) > 0);
				}
			}
			foreach (KeyValuePair<string, int> item in Sorted(ledger.FetchRoom))
			{
				Add(orders, Kind.Fetch, item.Key, System.Math.Min(item.Value, CityLedger.Get(ledger.FarmSpare, item.Key)), CityProfessions.Profession.Chef, false);
			}
			foreach (KeyValuePair<string, int> item in Sorted(ledger.StockShort))
			{
				Add(orders, Kind.Stock, item.Key, System.Math.Min(item.Value, CityLedger.Get(ledger.StockSpare, item.Key)), CityProfessions.Profession.MaintenanceWorker, false);
			}
			Add(orders, Kind.Farm, "", ledger.FieldWork, CityProfessions.Profession.Farmer, low);
			// A stable sort, so orders alike keep their order
			List<Order> sorted = orders.FindAll((Order order) => order.Urgent);
			sorted.AddRange(orders.FindAll((Order order) => !order.Urgent));
			return(sorted);
		}

		/// <summary>
		/// Adds an order when there's anything to do for it
		/// </summary>
		/// <param name="orders">The orders</param>
		/// <param name="kind">What it asks for</param>
		/// <param name="item">The item's prefab name, or "" for the fields</param>
		/// <param name="amount">How many</param>
		/// <param name="profession">The profession that takes it</param>
		/// <param name="urgent">Whether it's urgent</param>
		private static void Add(List<Order> orders, Kind kind, string item, int amount, CityProfessions.Profession profession, bool urgent)
		{
			if (amount > 0)
			{
				orders.Add(new Order { Kind = kind, Item = item, Amount = amount, Profession = profession, Urgent = urgent });
			}
		}

		/// <summary>
		/// Lists a table's entries sorted by item, so every game works out its orders in the same order
		/// </summary>
		/// <param name="table">The table</param>
		/// <returns>The entries</returns>
		private static List<KeyValuePair<string, int>> Sorted(Dictionary<string, int> table)
		{
			List<KeyValuePair<string, int>> entries = new List<KeyValuePair<string, int>>(table);
			entries.Sort((KeyValuePair<string, int> a, KeyValuePair<string, int> b) => string.CompareOrdinal(a.Key, b.Key));
			return(entries);
		}

		/// <summary>
		/// Finds the profession that delivers an item to the households (see CityDeliveries.Delivers)
		/// </summary>
		/// <param name="item">The item's prefab name</param>
		/// <returns>The profession, or None for an item no one delivers</returns>
		internal static CityProfessions.Profession Deliverer(string item)
		{
			foreach (CityProfessions.Profession profession in Deliverers)
			{
				if (System.Array.IndexOf(CityDeliveries.Delivers(profession), item) >= 0)
				{
					return(profession);
				}
			}
			return(CityProfessions.Profession.None);
		}

		/// <summary>
		/// Checks whether a profession has an order open, of a kind or any
		/// </summary>
		/// <param name="orders">The city's orders</param>
		/// <param name="profession">The profession</param>
		/// <param name="kind">The kind, or null for any</param>
		/// <returns>True when it has</returns>
		internal static bool Open(List<Order> orders, CityProfessions.Profession profession, Kind? kind)
		{
			return(orders.Exists((Order order) => order.Profession == profession && (!kind.HasValue || order.Kind == kind.Value)));
		}

		/// <summary>
		/// Finds an order of a kind for an item
		/// </summary>
		/// <param name="orders">The city's orders</param>
		/// <param name="kind">The kind</param>
		/// <param name="item">The item's prefab name</param>
		/// <returns>The order, or null when there's none</returns>
		internal static Order Find(List<Order> orders, Kind kind, string item)
		{
			return(orders.Find((Order order) => order.Kind == kind && order.Item == item));
		}

		/// <summary>
		/// Gets a city's work orders (see CityLedger.Orders)
		/// </summary>
		/// <param name="village">The city</param>
		/// <returns>The orders, none outside a city</returns>
		internal static List<Order> Of(Village village)
		{
			CityLedger ledger = CityLedger.Of(village);
			return((ledger != null) ? ledger.Orders() : new List<Order>());
		}

		/// <summary>
		/// Describes a city's orders for the log
		/// </summary>
		/// <param name="orders">The orders</param>
		/// <returns>Like "Make Bread 40 (Baker, urgent), Farm 12 (Farmer)", or "none"</returns>
		internal static string Describe(List<Order> orders)
		{
			if (orders.Count == 0)
			{
				return("none");
			}
			List<string> parts = new List<string>();
			foreach (Order order in orders)
			{
				parts.Add(order.Kind + ((order.Item.Length > 0) ? " " + order.Item : "") + " " + order.Amount + " (" + CityProfessions.Name(order.Profession) + (order.Urgent ? ", urgent" : "") + ")");
			}
			return(string.Join(", ", parts));
		}
	}
}
